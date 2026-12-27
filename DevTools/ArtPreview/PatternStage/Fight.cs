using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Game.Core;
using UnityEngine;

// A whole fight of the star whale, the dragon of the red star or the mother of the black lake from its waking to its fall, with a folder's pictures laid over
// its body (Docs/BossMotion.md 5): how the motions filmed one at a time by --clip run into one another. For comparing only: the
// game itself never reads them.
//
//   ... -- void_devourer --fight --frames <pick folder> [--portrait] --out folder
//
// The fight is the game's own (World): the boss comes up to the player, names its finishers, warns, strikes and recovers as it
// does there, and the player walks, strikes and dodges by itself. Only the order of the attacks is set here, so that every
// motion is seen (FightPlan), and so are the blows that bring the next phase, the stun and the fall.
// What fills the body, in this order: the pictures of what it does; when those are over and it is back in its standing pose, or it
// does nothing, the standing or the walking pictures round and round; the game's own drawing while it is under the ground, and
// where a motion has no pictures at all (the dragon's roar). The pictures look to the right only: mirrored while it faces left, and
// the side is changed only between motions. A motion made from the front (the dragon's entrance, the hydra's) is shown as it is.
// The hydra's pictures of what it does under the water are empty where it is gone: its necks out of their holes are the game's, and
// so is its coming up out of the lake before its entrance's first picture.
// fight.mp4 is the game's picture, fight_body.mp4 the body alone, fight.csv what was shown from when.
namespace Game.Client
{
    sealed partial class WorldView
    {
        // The body's shadow and which way its head points (radians), for its pictures to be laid over both.
        internal (SpriteRenderer Shape, SpriteRenderer Glow, SpriteRenderer Shade, float Faces, float Sunk)? LiveParts(int id)
        {
            var body = Find(id);
            if (body != null && _dragons.TryGetValue(body, out var dragon)) return (body.Shape, body.Glow, dragon.Shade, dragon.Yaw, 0);
            // Not until it is wholly gone: its pictures go under by themselves.
            if (body != null && _hydras.TryGetValue(body, out var hydra)) return (body.Shape, body.Glow, hydra.Shade, hydra.Yaw, hydra.Motion.High < -4 ? 1 : 0);
            return body != null && _whales.TryGetValue(body, out var whale) ? (body.Shape, body.Glow, whale.Shade, whale.Faces, whale.Pose.Sunk) : ((SpriteRenderer, SpriteRenderer, SpriteRenderer, float, float)?)null;
        }

        // How high over the ground the dragon is, in tiles.
        internal float DragonHigh(int id) => Find(id) is Body body && _dragons.TryGetValue(body, out var dragon) ? dragon.Motion.High : 0;
    }

    sealed partial class LiveFrames
    {
        // The pictures of one clip told by its clock, kept as they are read, for a film that goes from one clip to another.
        public (int From, int To)? Turn(string clip)
        {
            (_clip, _way) = (clip, "Side");
            if (SpanOf(clip) == null) _way = "Front";
            if (SpanOf(clip) == null) _way = "Side";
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
        // How one boss's fight is told. Order: one phase's motions in turn; "stun" is no attack, and what follows the last of a phase
        // is the next one's roar. IdleRound, WalkRound: how many pictures until they are back where they began.
        // Land, Port: the screen in tiles. Length, Tall: how far from the middle of that screen the body may stand and be seen whole.
        // BareSide, BareLow: the frame of the body alone and how high in it the body stands.
        sealed class FightPlan
        {
            public string[][] Order;
            public int IdleRound, WalkRound;
            public (int Wide, int High) Land, Port;
            public float Length, Tall;
            // How far over its feet the middle of its body is, in tiles; and the attacks that lay a floor over the whole arena.
            public float Rise;
            public string[] Floors = new string[0];
            public int BareSide, BareLow;
            // It turns through every angle, its pictures do not: the player stays to its left or right between the blows.
            public bool Beside;
            // How long its fall is filmed, in seconds.
            public float Falls = 4;
        }

        static readonly Dictionary<string, FightPlan> Fights = new Dictionary<string, FightPlan>
        {
            // Some eleven tiles long and six high.
            ["void_devourer"] = new FightPlan
            {
                Order = new[]
                {
                    new[] { "star_passage", "star_scatter", "tail_lash", "swallow" },
                    new[] { "star_ring", "isle_crash", "star_breath", "stun" },
                    new[] { "star_passage", "world_swallow", "tail_lash" },
                },
                IdleRound = 59, WalkRound = 48, Land = (32, 18), Port = (18, 32), Length = 6.5f, Tall = 4, BareSide = 400, BareLow = 170,
            },
            // Nineteen tiles long and sixteen high with its wings up, and five more over the ground as it flies.
            [DragonFight] = new FightPlan
            {
                Order = new[]
                {
                    new[] { "dragon_claw", "dragon_breath", "stun", "dragon_tail", "star_draw" },
                    new[] { "dragon_meteor", "dragon_dive", "star_chain", "star_rain" },
                    new[] { "dragon_heart", "dragon_breath", "red_nova" },
                },
                IdleRound = 50, WalkRound = 23, Land = (48, 27), Port = (27, 48), Length = 11, Tall = 11, Rise = 6, Floors = new[] { "star_rain", "red_nova" }, BareSide = 440, BareLow = 80, Beside = true,
            },
            // Seventeen tiles long and fourteen high. A head is cut off it right after its health was set for the second phase, with
            // enough blows after it for the head to be there again before the finisher.
            [HydraFight] = new FightPlan
            {
                Order = new[]
                {
                    new[] { "hydra_bite", "hydra_jets", "black_rain", "hydra_sweep" },
                    new[] { "hydra_dive", "stun", "hydra_rope", "hydra_jets", "black_pillar" },
                    new[] { "hydra_quarrel", "hydra_sweep", "mother_tide" },
                },
                IdleRound = 41, WalkRound = 23, Land = (44, 25), Port = (25, 44), Length = 10, Tall = 8.5f, Rise = 5, Floors = new[] { "black_pillar", "mother_tide" }, BareSide = 352, BareLow = 60, Beside = true, Falls = 6.5f,
            },
        };

        const string DragonFight = "red_dragon", HydraFight = "black_hydra";
        // How long an attack may stay unseen.
        const int FightMost = 260;
        const float BesideFar = 6;

        public static bool Fightable(string boss) => Fights.ContainsKey(boss);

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

        public bool Fight(string folder, bool portrait)
        {
            var inv = CultureInfo.InvariantCulture;
            var plan = Fights[_definition.Id];
            var FightTiles = portrait ? plan.Port : plan.Land;
            bool dragon = _definition.Id == DragonFight, hydra = _definition.Id == HydraFight;
            if (Live == null || _boss.State != BossState.Dormant) return false;
            _width = FightTiles.Wide * PixelsPerTile;
            _height = FightTiles.High * PixelsPerTile;
            _camera.aspect = _width / (float)_height;
            (BareSide, BareLow) = (plan.BareSide, plan.BareLow);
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
                    var order = plan.Order[Math.Min(chapter, plan.Order.Length - 1)];
                    if (scene < order.Length)
                    {
                        string next = order[scene++];
                        // A spine broken off the dragon, which is what stuns it.
                        if (next == "stun" && dragon) World.ForcePart(body, (int)World.DragonPart.Rump);
                        // The middle head cut off the hydra: it writhes, and the head grows back when its time is over.
                        // (Not with a finisher in mind, which a head cut off does not stop.)
                        else if (next == "stun" && hydra)
                        {
                            body.Attack = null;
                            World.ForcePart(body, (int)World.HydraHead.Sly);
                        }
                        else if (next == "stun") (body.State, body.StateTicks) = (BossState.Stun, World.Ticks(2.4f));
                        else body.Attack = body.Definition.Attacks.First(a => a.Id == next).ForPhase(body.Phase);
                    }
                    else if (chapter < _definition.Thresholds.Count)
                    {
                        float line = _definition.Thresholds[chapter++] / 100f - 0.02f;
                        // A blow takes no more than the one part of the dragon it lands on: its health set, the parts go with it.
                        if (dragon)
                        {
                            body.Health = Math.Min(body.Health, (int)(body.MaxHealth * line));
                            World.Hurt(body, 1);
                        }
                        else BringTo(body, line);
                        scene = 0;
                    }
                    else if (!fell)
                    {
                        fell = true;
                        if (dragon) World.Hurt(body, (int)Math.Ceiling((double)body.MaxHealth));
                        else Fell(body);
                        Begin("fall");
                    }
                    state = body.State;
                }
                if (state != before)
                {
                    if (state == BossState.Enter)
                    {
                        Begin("enter");
                        reel.Left = false;
                    }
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

            // Between the blows round the boss at a stroke's length, the other way where the ground ends; out of the marks in one.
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
                if (plan.Beside)
                {
                    // To the side of it stood on.
                    var beside = body.Position + new Vec2(from.X < 0 ? -BesideFar : BesideFar, 0);
                    var over = beside - _player.Position;
                    return (over.Length < 0.3f ? Vec2.Zero : over.Normalized, false, over.Length < 1 && World.Tick % World.Ticks(0.6f) == 0);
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
                // Between the two of them, the boss a little more, and never so far that the player is lost.
                if (shot != null) was = new Vec2(shot.At.x, shot.At.y);
                var heart = was + new Vec2(0, plan.Rise + _view.DragonHigh(body.Id));
                var wish = heart * 0.5f + _player.Position * 0.5f + new Vec2(0, 0.8f);
                // That floor ends with the arena: no more of the dark past it than there has to be.
                if (body.Attack != null && Array.IndexOf(plan.Floors, body.Attack.Id) >= 0) wish = body.Home;
                float wide = FightTiles.Wide / 2f - 2.5f, high = FightTiles.High / 2f - 2.5f;
                // The whole of the body where there is room for it.
                float length = Math.Max(0, FightTiles.Wide / 2f - plan.Length), tall = Math.Max(0, FightTiles.High / 2f - plan.Tall);
                wish = new Vec2(Math.Clamp(wish.X, heart.X - length, heart.X + length), Math.Clamp(wish.Y, heart.Y - tall, heart.Y + tall));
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
                int Round(string clip) => clip == "walk" ? plan.WalkRound : plan.IdleRound;
                var parts = _view.LiveParts(body.Id);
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
                // It does not come down to stand in the air: its last picture until it lands, turned as it crosses over.
                bool flies = _view.DragonHigh(body.Id) > 0.3f;
                if (!reel.Round)
                {
                    var span = Live.Turn(reel.Clip);
                    bool acts = body.IsDead || flies || body.State != BossState.Approach && body.State != BossState.Recover;
                    // Nothing of it was made: the game's own body through it, and then the standing one.
                    if (span == null && acts) return "game";
                    over = span is not (int _, int to) || n > to && !flies && reel.Again.Count == 0 && (Settles(reel.Clip, own) && !body.IsDead || !acts);
                }
                if (over) Begin(swims > 0.7f ? "walk" : "idle", 0, true);
                else if (reel.Round)
                {
                    string wants = swims > 0.7f ? "walk" : "idle";
                    int length = Round(reel.Clip), at = n % length;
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
                var (from, lasts) = Live.Turn(reel.Clip) ?? (0, 0);
                bool first = !reel.Round && n <= from;
                if (parts != null && (reel.Round || first || sunk || flies && n > lasts))
                {
                    float x = MathF.Cos(parts.Value.Faces);
                    if (reel.Left ? x > 0.2f : x < -0.2f) reel.Left = !reel.Left;
                }
                // The hydra's own pictures are cut by the water and empty under it; only standing and walking ones would lie on it.
                if (sunk && (!hydra || reel.Round) || hydra && (body.State == BossState.Dormant || reel.Clip == "enter" && n < from)) return "game";
                if (reel.Round) n %= Round(reel.Clip);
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

            // It sleeps out there (the whale unseen), and the player waits before it.
            Put(body.Home + new Vec2(0, -5));
            middle = body.Home + new Vec2(0, -2);
            // (The dragon and the hydra wake by themselves as the player steps in: filmed from there on.)
            for (int t = 0; !dragon && !hydra && t < World.Ticks(1); t++) Idle();
            for (int i = 0; i < (dragon || hydra ? 0.6f : 1) * FramesPerSecond && body.State == BossState.Dormant; i++) Shoot();
            World.WakeNow(body);
            while (!fell && Now() < FightMost) Shoot();
            for (int i = 0; fell && i < plan.Falls * FramesPerSecond; i++) Shoot();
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
