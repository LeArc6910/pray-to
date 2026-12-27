using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Game.Core;
using UnityEngine;

// A whole fight of the star whale from its waking to its fall, with a folder's pictures laid over its body (Docs/BossMotion.md 5):
// how the motions filmed one at a time by --clip run into one another. For comparing only: the game itself never reads them.
//
//   ... -- void_devourer --fight --frames <pick folder> [--portrait] --out folder
//
// The fight is the game's own (World): the whale comes up to the player, names its finishers, warns, strikes and recovers as it
// does there, and the player walks, strikes and dodges by itself. Only the order of the attacks is set here, so that every
// motion is seen (FightOrder), and so are the blows that bring the next phase, the stun and the fall.
// What fills the body, in this order: the pictures of what it does; when those are over and it is back in its standing pose, or it
// does nothing, the standing or the walking pictures round and round; the game's own drawing while it is under the ground. The
// pictures look to the right only: mirrored while it faces left, and the side is changed only between motions.
// fight.mp4 is the game's picture, fight_body.mp4 the body alone, fight.csv what was shown from when.
namespace Game.Client
{
    sealed partial class WorldView
    {
        // The whale's shadow and which way its head points (radians), for its pictures to be laid over both.
        internal (SpriteRenderer Shape, SpriteRenderer Glow, SpriteRenderer Shade, float Faces, float Sunk)? WhaleParts(int id)
        {
            var body = Find(id);
            return body != null && _whales.TryGetValue(body, out var whale) ? (body.Shape, body.Glow, whale.Shade, whale.Faces, whale.Pose.Sunk) : ((SpriteRenderer, SpriteRenderer, SpriteRenderer, float, float)?)null;
        }
    }

    sealed partial class LiveFrames
    {
        // The pictures of one clip told by its clock, kept as they are read, for a film that goes from one clip to another.
        public (int From, int To)? Turn(string clip)
        {
            (_clip, _way) = (clip, "Side");
            return _span = SpanOf(clip);
        }

        public Sprite Picture(string clip, int n, Sprite own)
        {
            Turn(clip);
            return Find(n, own);
        }
    }

    sealed partial class Stage
    {
        // One phase's motions in turn; "stun" is no attack, and what follows the last of a phase is the next one's roar.
        static readonly string[][] FightOrder =
        {
            new[] { "star_passage", "star_scatter", "tail_lash", "swallow" },
            new[] { "star_ring", "isle_crash", "star_breath", "stun" },
            new[] { "star_passage", "world_swallow", "tail_lash" },
        };

        // Rounds of pictures that come back to where they began (the clip's own numbers), and how long an attack may stay unseen.
        const int IdleRound = 59, WalkRound = 48, FightMost = 260;

        // What the body is being filled with, and since when.
        sealed class Reeling
        {
            public string Clip = "idle";
            public float Since;
            public bool Round = true;
            public bool Left;
            // When in the film its pictures are begun again, for the later beats of the same attack.
            public Queue<float> Again = new Queue<float>();
        }

        public (int Wide, int High) FightTiles = (32, 18);

        public bool Fight(string folder)
        {
            var inv = CultureInfo.InvariantCulture;
            if (Live == null || _boss.State != BossState.Dormant) return false;
            _width = FightTiles.Wide * PixelsPerTile;
            _height = FightTiles.High * PixelsPerTile;
            _camera.aspect = _width / (float)_height;
            (BareSide, BareLow) = (400, 170);
            using var movie = new Movie(Path.Combine(folder, "fight.mp4"), _width, _height, FramesPerSecond, 2);
            using var bare = new Movie(Path.Combine(folder, "fight_body.mp4"), BareSide, BareSide, FramesPerSecond, 2);
            var log = new StringBuilder("t,phase,state,attack,filled,flip\n");
            var body = _boss;
            var reel = new Reeling();
            var kept = new List<(SpriteRenderer Of, Sprite Sprite, bool Flip)>();
            var settles = new Dictionary<string, bool>();
            var dodger = new Dodger(World, _player, body);
            int filmed = 0, scene = 0, chapter = 0, laid = 0, seen = 0;
            float swims = 0, turned = 1;
            Vec2 middle = body.Position, was = body.Position;
            string line = "";
            BossState before = body.State;
            BossAttack attack = null;
            bool fell = false;
            Vector3? wasAt = null;
            float wanted = 0;
            float Now() => filmed / (float)FramesPerSecond;

            // The screen is a moment behind the world: the body still stands there when it has just died.
            BodyShot Seen() => (body.IsDead ? _view.ShotOfFall() : null) ?? _view.ShotOf(body.Id);

            void Begin(string clip, float lead = ClipLead, bool round = false)
            {
                reel.Again.Clear();
                (reel.Clip, reel.Since, reel.Round, reel.Left) = (clip, Now() - lead, round, reel.Left);
            }

            // Whether a motion ends in the pose it stands in, so that standing can follow it at once.
            bool Settles(string clip, Sprite own)
            {
                if (settles.TryGetValue(clip, out bool known)) return known;
                if (Live.Turn(clip) is not (int _, int to)) return settles[clip] = true;
                var last = Live.Picture(clip, to, own);
                var stands = Live.Picture("idle", 0, own);
                return settles[clip] = Apart(last, stands) < 0.3f;
            }

            // After every tick: what it has just begun, and the script's hand on what it would do next.
            void Follows()
            {
                var state = body.State;
                if (state == before && body.Attack == attack) return;
                bool chose = state == BossState.Approach && before != BossState.Approach;
                if (chose && body.Attack != null)
                {
                    var order = FightOrder[Math.Min(chapter, FightOrder.Length - 1)];
                    if (scene < order.Length)
                    {
                        string next = order[scene++];
                        if (next == "stun") (body.State, body.StateTicks) = (BossState.Stun, World.Ticks(2.4f));
                        else body.Attack = body.Definition.Attacks.First(a => a.Id == next).ForPhase(body.Phase);
                    }
                    else if (chapter < _definition.Thresholds.Count)
                    {
                        BringTo(body, _definition.Thresholds[chapter++] / 100f - 0.02f);
                        scene = 0;
                    }
                    else if (!fell)
                    {
                        fell = true;
                        Fell(body);
                        Begin("fall");
                    }
                    state = body.State;
                }
                if (state != before)
                {
                    if (state == BossState.Enter) Begin("enter");
                    else if (state == BossState.Roar) Begin("roar");
                    else if (state == BossState.Stun) Begin("stun");
                    else if (state == BossState.Telegraph && before != BossState.Telegraph && (before == BossState.Approach || before == BossState.Announce))
                    {
                        Begin(body.Attack.Id);
                        // The breath's pictures hold one breath, and it breathes two or three times: once more for each after the first.
                        if (body.Attack.Id == "star_breath")
                        {
                            var breaths = body.Attack.Beats.Where(b => b.InPhase(body.Phase) && b.Shape == HazardShape.Cone).Select(b => b.At).OrderBy(a => a).ToList();
                            foreach (float at in breaths.Skip(1)) reel.Again.Enqueue(Now() + at - breaths[0]);
                        }
                        dodger = new Dodger(World, _player, body);
                    }
                }
                (before, attack) = (state, body.Attack);
            }

            // Between the blows round the whale at a stroke's length, the other way where the ground ends; out of the marks in one.
            (Vec2 Move, bool Roll, bool Strike) Plays()
            {
                if (fell || body.State == BossState.Dormant || body.State == BossState.Enter) return (Vec2.Zero, false, false);
                var from = _player.Position - body.Position;
                bool marked = World.Hazards.Any(h => !h.Lingers && !h.Safe && h.Source == body.Id);
                if (marked || Busy(body))
                {
                    var (away, roll) = dodger.Step(World.Ticks(ReactionSeconds));
                    return (away, roll, away.LengthSquared < 1e-4f && from.Length < 4);
                }
                var round = new Vec2(-from.Y, from.X).Normalized * turned;
                var move = round * 0.8f + from.Normalized * Math.Clamp(5 - from.Length, -1, 1);
                move = move.LengthSquared > 1 ? move.Normalized : move;
                if (!dodger.Clear(_player.Position, _player.Position + move * 1.2f))
                {
                    turned = -turned;
                    move = from.Normalized * -0.6f;
                }
                return (move, false, World.Tick % World.Ticks(0.6f) == 0);
            }

            void Shoot()
            {
                float seconds = 1f / FramesPerSecond;
                _tickClock += seconds;
                while (_tickClock >= World.TickSeconds)
                {
                    _tickClock -= World.TickSeconds;
                    var (move, roll, strike) = Plays();
                    Tick(move, (body.Position - _player.Position).Normalized, roll, strike);
                    Follows();
                }
                Time.deltaTime = seconds;
                Time.time += seconds;
                _client.AdvanceRenderClock(seconds);
                _view.UpdateTiles(_client.TakeChangedTiles());
                var slots = _client.TakeRebuiltSlots();
                if (slots.Count > 0) _view.RelaySlots(slots);
                foreach (var (of, sprite, flip) in kept) (of.sprite, of.flipX) = (sprite, flip);
                kept.Clear();
                Render(_tickClock / World.TickSeconds, seconds);
                string filled = Lay();
                string now = string.Join(",", body.Phase, body.IsDead ? "Dead" : body.State.ToString(), body.IsDead ? "" : body.Attack?.Id ?? "", filled, reel.Left ? 1 : 0);
                if (now != line) log.AppendLine($"{Now().ToString("0.00", inv)},{line = now}");
                var shot = Seen();
                // Between the two of them, the whale a little more, and never so far that the player is lost.
                if (shot != null) was = new Vec2(shot.At.x, shot.At.y);
                var wish = was * 0.5f + _player.Position * 0.5f + new Vec2(0, 0.8f);
                float wide = FightTiles.Wide / 2f - 2.5f, high = FightTiles.High / 2f - 2.5f;
                // The whole of the whale where there is room for it: it is some eleven tiles long and six high.
                float length = FightTiles.Wide / 2f - 6.5f, tall = FightTiles.High / 2f - 4;
                wish = new Vec2(Math.Clamp(wish.X, was.X - length, was.X + length), Math.Clamp(wish.Y, was.Y - tall, was.Y + tall));
                middle += (wish - middle) * Math.Min(1, seconds * 3);
                middle = new Vec2(Math.Clamp(middle.X, _player.Position.X - wide, _player.Position.X + wide), Math.Clamp(middle.Y, _player.Position.Y - high, _player.Position.Y + high));
                var held = _camera.transform.position;
                _middle = middle;
                _camera.transform.position = new Vector3(middle.X, middle.Y, held.z);
                movie.Add(Scene.Draw(_camera, _width, _height, PixelsPerTile, OnPicture, held - _camera.transform.position));
                _camera.transform.position = held;
                if (shot != null) bare.Add(Bare(shot));
                else bare.Add(Bare(new BodyShot { At = new Vector3(was.X, was.Y, 0), Feet = new Vector3(was.X, was.Y, 0), Scale = Vector3.one }));
                filmed++;
            }

            // The pictures over the body, its flash and its shadow; what they were is set back before the game draws again.
            string Lay()
            {
                var parts = _view.WhaleParts(body.Id);
                var shot = Seen();
                if (shot?.Sprite == null || shot.Hidden) return "none";
                seen++;
                var own = shot.Sprite;
                float speed = 0;
                if (wasAt is Vector3 last) speed = (shot.At - last).magnitude * FramesPerSecond;
                wasAt = shot.At;
                swims += (Math.Min(speed, 12) - swims) * Math.Min(1, 6f / FramesPerSecond);
                if (reel.Again.Count > 0 && Now() >= reel.Again.Peek()) reel.Since = reel.Again.Dequeue() - ClipLead;
                float t = Now() - reel.Since;
                int n = (int)MathF.Floor(t * LiveFrames.PerSecond + 1e-3f);
                bool over = false;
                if (!reel.Round)
                {
                    var span = Live.Turn(reel.Clip);
                    bool acts = body.IsDead || body.State != BossState.Approach && body.State != BossState.Recover;
                    over = span is not (int _, int to) || n > to && reel.Again.Count == 0 && (Settles(reel.Clip, own) && !body.IsDead || !acts);
                }
                if (over) Begin(swims > 0.7f ? "walk" : "idle", 0, true);
                else if (reel.Round)
                {
                    string wants = swims > 0.7f ? "walk" : "idle";
                    int length = (reel.Clip == "walk" ? WalkRound : IdleRound), at = n % length;
                    // One round into the other where they look alike, or after a second whatever they look like; not back and forth at once.
                    if (wants == reel.Clip) wanted = 0;
                    else if ((wanted += 1f / FramesPerSecond) > 1 || wanted > 0.2f && (at <= 2 || at >= length - 3))
                    {
                        Begin(wants, 0, true);
                        wanted = 0;
                    }
                }
                bool sunk = parts?.Sunk > 0.3f;
                n = (int)MathF.Floor((Now() - reel.Since) * LiveFrames.PerSecond + 1e-3f);
                bool first = !reel.Round && Live.Turn(reel.Clip) is (int from, int _) && n <= from;
                if (parts != null && (reel.Round || first || sunk))
                {
                    float x = MathF.Cos(parts.Value.Faces);
                    if (reel.Left ? x > 0.2f : x < -0.2f) reel.Left = !reel.Left;
                }
                if (sunk) return "game";
                if (reel.Round) n %= reel.Clip == "walk" ? WalkRound : IdleRound;
                if (Live.Picture(reel.Clip, n, own) is not Sprite picture) return "game";
                void Put(SpriteRenderer of)
                {
                    if (of is null || of.sprite == null) return;
                    kept.Add((of, of.sprite, of.flipX));
                    (of.sprite, of.flipX) = (picture, reel.Left);
                }
                Put(shot.Shape);
                if (parts != null)
                {
                    Put(parts.Value.Glow);
                    Put(parts.Value.Shade);
                }
                laid++;
                return reel.Clip;
            }

            // It sleeps out there, unseen, and the player waits before it.
            Put(body.Home + new Vec2(0, -5));
            middle = body.Home + new Vec2(0, -2);
            for (int t = 0; t < World.Ticks(1); t++) Idle();
            for (int i = 0; i < FramesPerSecond; i++) Shoot();
            World.WakeNow(body);
            while (!fell && Now() < FightMost) Shoot();
            for (int i = 0; fell && i < 4 * FramesPerSecond; i++) Shoot();
            File.WriteAllText(Path.Combine(folder, "fight.csv"), log.ToString());
            Console.WriteLine($"보스전 {Now():0.0}초: 몸이 보인 {seen}장 가운데 {laid}장({100f * laid / Math.Max(1, seen):0.0}%)에 넣은 장, 나머지는 게임이 그린 몸{(fell ? "" : ". 쓰러지기 전에 끝났다")}");
            return fell;
        }

        // How much of the two pictures is not shared, against the second.
        static float Apart(Sprite a, Sprite b)
        {
            if (a == null || b == null) return 1;
            HashSet<(int, int)> Of(Sprite s)
            {
                var filled = new HashSet<(int, int)>();
                int w = s.texture.width, h = s.texture.height;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        if (s.texture.Data[y * w + x].a > 0) filled.Add((x - w / 2, y - h / 2));
                return filled;
            }
            var (one, two) = (Of(a), Of(b));
            return (one.Count + two.Count - 2 * one.Count(two.Contains)) / (float)Math.Max(1, two.Count);
        }
    }
}
