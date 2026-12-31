using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Client
{
    sealed class Film
    {
        public int Width, Height, Hits;
        // When each blow struck it, and what.
        public readonly List<string> When = new List<string>();
        public List<(Rgba[] Pixels, int Centiseconds)> Frames = new List<(Rgba[], int)>();

        // Every sixth frame side by side, to look a film over at a glance.
        public void SaveSheet(string path)
        {
            const int columns = 4;
            var shown = Frames.Where((_, i) => i % 6 == 0).ToList();
            int rows = (shown.Count + columns - 1) / columns;
            var sheet = new PixelImage(Width * columns, Height * rows);
            for (int i = 0; i < shown.Count; i++)
                for (int y = 0; y < Height; y++)
                    for (int x = 0; x < Width; x++) sheet[i % columns * Width + x, i / columns * Height + y] = shown[i].Pixels[y * Width + x];
            Png.Save(sheet, path);
        }
    }

    // A game of one player before one boss, played and drawn without Unity.
    sealed partial class Stage
    {
        // 20 shows a dash of a tick or two in one picture or none: --fps 50 for those.
        public static int FramesPerSecond = 20;
        const float ReactionSeconds = 0.35f;
        const float LeadSeconds = 0.4f;
        const float TailSeconds = 0.7f;
        const float MostSeconds = 13;
        const int Tries = 10;
        static readonly float[] Fades = { 0.5f, 1, 0 };
        const float PairApart = 5;
        // A blow broken: how long the boss is seen down from it (its rows go on longer than any other's too).
        const float DownSeconds = 2.2f;
        // From this order on a sprite is laid on the picture, not in the world (WorldView: a finisher's cut-in).
        const int OnPicture = 29000;
        const int PixelsPerTile = 16;
        // The world of the test ground (Client/TestGround.Seed): every boss has its place in it.
        const ulong Seed = 20261126;

        readonly BossDefinition _definition;
        readonly WorldHost _host;
        readonly WorldClient _client;
        readonly Camera _camera;
        readonly WorldView _view;
        readonly Player _player;
        readonly Boss _boss;
        float _tickClock;
        Vec2 _middle;
        int _width, _height;

        World World => _host.World;

        public Stage(GameData data, BossDefinition definition)
        {
            _definition = definition;
            var config = new HostConfig { MapSize = WorldGenerator.GameSize, MapVersion = WorldGenerator.NewWorldVersion, ViewRange = 30, MaxHazardsPerSnapshot = 64, MaxProjectilesPerSnapshot = 120, MaxSnapshotBytes = 60000 };
            _host = new WorldHost(Seed, data.Monsters, data.Loot, config, new WorldConfig { EnemyTarget = 0 }, data.Bosses, data.Classes, data.Tiles, npcs: data.Npcs, story: data.Story);
            _client = new WorldClient("film", "film", data.Monsters, data.Bosses, data.Loot, data.Classes, null, data.Tiles) { Npcs = data.Npcs, Story = data.Story };
            _host.Receive(1, _client.JoinMessage());
            for (int i = 0; i < 20 && _client.Status != ClientStatus.Playing; i++) Tick(Vec2.Zero, Vec2.Zero, false);
            if (_client.Status != ClientStatus.Playing) throw new InvalidOperationException("the player never got in");
            World.TestGround = true;
            _player = World.Players[0];
            World.SetUndying(_player.Id, true);
            _boss = World.Bosses.FirstOrDefault(b => b.Definition.Id == definition.Id) ?? World.OpenLairOf(definition.Id)
                ?? throw new InvalidOperationException($"{definition.Id} has no place in this world");
            _camera = new GameObject("Camera").AddComponent<Camera>();
            _camera.orthographic = true;
            _camera.orthographicSize = 12;
            FinisherLetters.Read = style => File.ReadAllBytes(Path.Combine(PatternStage.Root(), "Assets", "_Project", "Resources", "Letters", style + ".bytes"));
            _view = new WorldView(_client, _camera);
        }

        // Whether a wall ran that the game's screen never drew, or an edge bit that it did not show: a warning the player
        // is not given (WorldView.DrawWave and DrawEdge once knew only the field's arenas, not a lair).
        public bool Unseen => _walls && !_wallsDrawn || _edges && !_edgesDrawn;
        bool _walls, _wallsDrawn, _edges, _edgesDrawn;

        void Render(float alpha, float seconds)
        {
            _view.Render(alpha, seconds);
            _walls |= _client.Hazards().Any(h => h.State.Shape == HazardShape.Wave && h.Progress > 0.3f);
            _wallsDrawn |= _view.WavesShown > 0;
            _edges |= World.EdgeUp(_boss);
            _edgesDrawn |= _view.EdgeShown;
        }

        // A clock's floor (EB3): lines turn over it for good, and the whole of it is filmed, for they reach its wall.
        bool Dial => _boss.Arena.Form == ArenaForm.Dial;

        // What its floor does with no attack: shown for a while by itself.
        public static readonly (string Id, string Name, int Phase)[] DialShows = { ("hands", "시침과 분침", 1), ("ring", "도는 바깥 고리", 1), ("held", "판을 밟아 바늘 멈추기", 2), ("second_hand", "초침", 3) };
        // The ring's ride ends before the long hand comes round to it again.
        const float ShowSeconds = 6.5f, RideSeconds = 5;

        void WideDial()
        {
            _width = 30 * PixelsPerTile;
            _height = 28 * PixelsPerTile;
            _middle = _boss.Home;
        }

        // A finisher is over once its body chooses again, and a body held still never does: said here, so its hands come
        // back, and waited out until they turn.
        void TurnAgain()
        {
            _boss.FinisherOn = null;
            for (int t = 0; t < World.Ticks(6) && (t < 5 || World.Hazards.Any(h => h.Shape == HazardShape.Sweep && h.Source == _boss.Id && h.RateTick >= 0)); t++) Idle();
        }

        public Film Show(string id, int phase)
        {
            Film best = null;
            for (int nth = 0; nth < Tries; nth++)
            {
                Prepare(_definition.Id, null, phase, nth);
                WideDial();
                TurnAgain();
                // Each try a moment later, with the hands elsewhere.
                for (int t = 0; t < nth * World.Ticks(0.7f); t++) Idle();
                var film = new Film { Width = _width, Height = _height };
                var dodger = new Dodger(World, _player, _boss);
                BossProp plate = null;
                // Carried from where its long hand has just gone by.
                if (id == "ring" && World.Hazards.FirstOrDefault(h => h.Shape == HazardShape.Sweep && h.Source == _boss.Id && h.Hand == World.MinuteHand) is Hazard hand)
                    Put(_boss.Home + Vec2.FromAngle(hand.Direction.Angle - MathF.Sign(hand.Rate) * (25 + nth * 5) * MathF.PI / 180) * ((World.BeltInner + World.BeltOuter) / 2));
                if (id == "held")
                {
                    plate = World.Props.Where(p => p.Owner == _boss.Id && p.Kind == PropKind.Plate && !p.Wakes && p.Order > 0).OrderBy(p => p.Id).Skip(nth % 2).FirstOrDefault();
                    if (plate == null) return best;
                    Put(plate.Position + (_boss.Home - plate.Position).Normalized * 2.5f);
                }
                World.ClearHits(_player.Id);
                int reaction = World.Ticks(ReactionSeconds);
                for (int i = 0; i < (id == "ring" ? RideSeconds : ShowSeconds) * FramesPerSecond; i++)
                {
                    if (_boss.Phase >= 3) _boss.ClockTick = World.Tick;
                    // Onto the plate, a while there, and off it again.
                    if (plate != null) dodger.Bound = i > FramesPerSecond && i < 5 * FramesPerSecond ? plate.Position : (Vec2?)null;
                    Frame(film, id == "ring" ? null : dodger, (_boss.Position - _player.Position).Normalized, _boss, reaction);
                }
                film.Hits = World.HitCount(_player.Id);
                if (best == null || film.Hits < best.Hits) best = film;
                if (best.Hits == 0) break;
            }
            return best;
        }

        // What bites for less than this is no blow (the attack being filmed): the ground under the player.
        float _least;

        IEnumerable<Boss> Bodies => _boss.Twin == null ? new[] { _boss } : new[] { _boss, _boss.Twin };

        public Film Film(string bodyId, BossAttack attack, int phase, string before = null)
        {
            Film best = null;
            _walls = _wallsDrawn = _edges = _edgesDrawn = false;
            // From each place looking mostly at the next landing, then weighing them all alike, then only at where the marks are.
            for (int i = Math.Max(0, Only); i < (Only < 0 ? Tries * Fades.Length : Only + 1); i++)
            {
                var film = Take(bodyId, attack, phase, i / Fades.Length, before, Fades[i % Fades.Length]);
                if (film == null) return best;
                if (best == null || film.Hits < best.Hits) best = film;
                if (best.Hits == 0) break;
            }
            return best;
        }

        // Every attack in the wide picture, so an old pattern and its new one can be laid side by side (--wide).
        public bool Wide;
        // As an upright phone shows it: the player in the middle and the sides cut off (--portrait).
        public bool Portrait;
        // A finisher from its name on, the second before its warning too (--announce).
        public bool Announce;

        // What the vein eater has in him for the take (World.VeinEater.cs); none leaves it to the phase.
        public VeinOre Ore;
        // The vein broken first in his finisher (World.ForceCrack), this long after its name; and which try to film, if only one.
        public VeinOre Crack;
        public int Only = -1;
        const float CrackSeconds = 3.6f;

        Film Take(string bodyId, BossAttack attack, int phase, int nth, string before, float fade)
        {
            var actor = Prepare(bodyId, attack, phase, nth);
            if (Ore != VeinOre.None) World.ForceOre(actor, Ore);
            if (before != null) Play(before);
            bool wide = Wide || attack.Warning == AttackWarning.Strong || attack.Joint || attack.Shape == AttackShape.Wave || attack.Shape == AttackShape.Swarm || attack.Shape == AttackShape.Close || attack.Shape == AttackShape.Half;
            _width = (wide ? 32 : 24) * PixelsPerTile;
            _height = (wide ? 24 : 18) * PixelsPerTile;
            // Two bodies' blow, and one the boss leaps back to the arena's edge for: the whole arena in the picture.
            if (Portrait) _width = 11 * PixelsPerTile;
            // The picture a cut-in fits itself to.
            _camera.aspect = _width / (float)_height;
            // What a finisher's beats play out over is the court, not the ground between the two.
            float whole = attack.Beats.Count == 0 ? 0 : attack.Beats.Max(b => b.At + b.Tell);
            _middle = attack.Warning == AttackWarning.Strong && whole > 6 || Bodies.Count() > 1 && attack.Joint || attack.Shape == AttackShape.Flash ? _boss.Home : (actor.Position + _player.Position) / 2;
            if (Dial && !Portrait) WideDial();
            var film = new Film { Width = _width, Height = _height };
            var dodger = new Dodger(World, _player, actor, fade);
            // What only turns the floor about is seen by how it goes on turning.
            float tail = attack.Shape == AttackShape.Wind ? 3 : TailSeconds;
            if (Dial)
            {
                TurnAgain();
                for (int t = 0; t < nth * World.Ticks(0.7f); t++) Idle();
                // The hour's bell lands as the two hands meet: begun a little before they do, as its body would.
                int wind = World.Ticks(attack.ForPhase(_boss.Phase).Telegraph + LeadSeconds);
                if (attack.Id == World.HourBell) for (int t = 0; t < World.Ticks(20) && !(World.HandsMeetIn(_boss) is int left && left >= wind && left <= wind + World.Ticks(0.5f)); t++) Idle();
            }
            World.ClearHits(_player.Id);
            _least = attack.Damage / 8f;
            for (int i = 0; i < LeadSeconds * FramesPerSecond; i++) Frame(film, Dial ? dodger : null, Vec2.Zero, actor);
            if (!World.ForceAttack(actor, attack.Id, announce: Announce && attack.Warning == AttackWarning.Strong)) return null;
            bool begun = false;
            int quiet = 0, down = 0;
            int reaction = World.Ticks(ReactionSeconds);
            for (int i = 0; i < ((attack.Shape == AttackShape.Swarm ? MostSeconds + 4 : Math.Max(MostSeconds, whole + 2)) + DownSeconds) * FramesPerSecond && quiet < tail * FramesPerSecond; i++)
            {
                if (Dial && _boss.Phase >= 3) _boss.ClockTick = World.Tick;
                if (Crack != VeinOre.None && i == (int)(CrackSeconds * FramesPerSecond)) World.ForceCrack(actor, Crack);
                Frame(film, dodger, (actor.Position - _player.Position).Normalized, actor, reaction, attack.Joint && begun ? null : attack);
                // With the iron broken nothing is marked for a moment in the middle of it: it is not over yet.
                bool busy = Busy(actor) || actor.State == BossState.Stun && down++ < DownSeconds * FramesPerSecond || Crack != VeinOre.None && actor.Attack?.Id == attack.Id && i < (whole + 1) * FramesPerSecond;
                // Its name and its wind-up are still to be played out before the two are held.
                begun |= busy && actor.State != BossState.Announce && actor.State != BossState.Telegraph;
                quiet = busy ? 0 : quiet + 1;
            }
            return film;
        }

        // The last blow and what follows it, the whole of the boss in the picture. The stage has no boss after it.
        public Film Fall()
        {
            Prepare(_boss.Definition.Id, _definition.Attacks[0], 1, 0);
            _width = 32 * PixelsPerTile;
            _height = 24 * PixelsPerTile;
            _middle = (_boss.Position + _player.Position) / 2;
            var film = new Film { Width = _width, Height = _height };
            for (int i = 0; i < LeadSeconds * FramesPerSecond; i++) Frame(film, null, Vec2.Zero, _boss);
            foreach (var body in Bodies.ToList()) Fell(body);
            for (int i = 0; i < 5 * FramesPerSecond; i++) Frame(film, null, Vec2.Zero, _boss);
            return film;
        }

        // Beats still to come count too: a rest between two of them is not the end of the attack.
        bool Busy(Boss actor) => actor.State == BossState.Telegraph || actor.State == BossState.Charge || actor.State == BossState.Announce || actor.State == BossState.Scatter || actor.VolleysLeft > 0 || actor.RepeatNext || actor.Score?.Due.Count > 0
            || World.Hazards.Any(h => !h.Lingers && !h.Safe && (h.Shape != HazardShape.Sweep && h.Shape != HazardShape.Belt || !Dial || actor.FinisherOn != null && h.Shape == HazardShape.Sweep) && Bodies.Any(b => b.Id == h.Source)) || World.Projectiles.Any(p => !p.Friendly && Seen(p.Position));

        // An attack played out off the film, for what it leaves standing (the pillars that bend a beam).
        void Play(string id)
        {
            var actor = Bodies.First(b => b.Definition.Attacks.Any(a => a.Id == id));
            var attack = actor.Definition.Attacks.First(a => a.Id == id);
            var stood = _player.Position;
            if (!World.ForceAttack(actor, id)) return;
            for (int t = 0; t < World.Ticks(MostSeconds) && (t < 5 || Busy(actor)); t++) Idle(actor, attack);
            foreach (var body in Bodies) body.Position = body.Start;
            Put(stood);
        }

        // Down to that share of its health. A blow on the hydra falls on one head (World.BlackHydra.cs): the last of it is a
        // blow, the rest is set, and the three heads go down together instead of one of them being cut off.
        void BringTo(Boss body, float share)
        {
            if (body.Device is World.HydraBody) body.Health = Math.Min(body.Health, body.MaxHealth * share + 1);
            World.Hurt(body, (int)Math.Max(1, body.Health - body.MaxHealth * share));
        }

        // Dead in one blow, all the heads of the hydra at once.
        void Fell(Boss body) => World.Hurt(body, (int)Math.Ceiling(body.Device is World.HydraBody ? body.MaxHealth : body.Health));

        // Woken in the phase asked for, everything of the take before gone, the player in the way of what is to come.
        Boss Prepare(string bodyId, BossAttack attack, int phase, int nth)
        {
            var near = _boss.Home + new Vec2(0, -4);
            Put(near);
            if (_boss.State == BossState.Dormant) World.WakeNow(_boss);
            for (int i = 0; i < World.Ticks(14) && Bodies.Any(b => b.State == BossState.Enter || b.State == BossState.Roar || b.State == BossState.Dormant); i++) Idle();
            for (int i = 0; i < 4 && _boss.Phase < phase; i++)
            {
                float line = _definition.Thresholds[_boss.Phase - 1] / 100f;
                foreach (var body in Bodies) BringTo(body, line - 0.02f);
                Put(near);
                for (int t = 0; t < World.Ticks(14) && (t < 10 || Bodies.Any(b => b.State == BossState.Roar || b.State == BossState.Interlude)); t++) Idle();
            }
            // What the take before left on the floor goes first.
            for (int t = 0; t < World.Ticks(12) && (t < World.Ticks(0.6f) || World.Hazards.Any(h => h.Lingers && h.Damage > 0) || World.Projectiles.Any(p => !p.Friendly)); t++) Idle();
            var actor = Bodies.First(b => b.Definition.Id == bodyId);
            foreach (var body in Bodies) body.Position = body.Start;
            // What passes between the two is seen with room between them, and the player in it (or by one of them).
            if (_boss.Twin != null && attack != null && (attack.Shape == AttackShape.Cord || attack.Shape == AttackShape.Swap))
            {
                _boss.Position = _boss.Home + new Vec2(-PairApart, 0.5f);
                _boss.Twin.Position = _boss.Home + new Vec2(PairApart, 0.5f);
                Put(_boss.Home + new Vec2(attack.Shape == AttackShape.Swap ? PairApart - 1.9f : -0.8f, attack.Shape == AttackShape.Swap ? -0.6f : 0.3f));
            }
            else if (attack == null) Put(_boss.Home + new Vec2(0, -5));
            else Put(StandBefore(actor, attack, nth));
            for (int t = 0; t < World.Ticks(0.5f); t++) Idle();
            return actor;
        }

        // Before the boss, at the reach of its blow, where there is open floor all about: below it when it can be.
        Vec2 StandBefore(Boss actor, BossAttack attack, int nth)
        {
            float reach = attack.Shape == AttackShape.Cone ? attack.Radius * 0.7f : 5;
            reach = Math.Clamp(reach, actor.Definition.Radius + 1.2f, 5) + nth * 0.3f;
            var walker = new Dodger(World, _player, actor);
            Vec2 best = actor.Position + new Vec2(0, -reach);
            float most = float.MinValue;
            for (int i = 0; i < 16; i++)
            {
                var way = Vec2.FromAngle(-MathF.PI / 2 + (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * MathF.PI / 8);
                var at = actor.Position + way * reach;
                if (!_boss.Arena.Holds(at, -1) || !walker.Clear(at, at)) continue;
                float room = walker.Clear(at, actor.Position) ? 6 : 0;
                for (int j = 0; j < 8; j++) room += walker.Clear(at, at + Vec2.FromAngle(j * MathF.PI / 4) * 3) ? 1 : 0;
                float score = room - i * 0.2f;
                if (score <= most) continue;
                most = score;
                best = at;
            }
            return best;
        }

        void Put(Vec2 at)
        {
            _player.Position = Collision.Resolve(World.Map, at, World.PlayerRadius);
            _player.Corrections++;
        }

        // No body begins anything of its own accord.
        void Hold(Boss actor, BossAttack attack)
        {
            foreach (var body in Bodies)
            {
                bool acts = attack != null && (body == actor || attack.Joint) && body.Attack != null && body.Attack.Id == attack.Id;
                if (body.IsDead || body.State == BossState.Dormant || body.State == BossState.Enter || body.State == BossState.Roar || body.State == BossState.Interlude || body.State == BossState.Down || body.State == BossState.Stun && attack != null) continue;
                if (acts && body.State != BossState.Approach && body.State != BossState.Recover) continue;
                if (acts && body.State == BossState.Recover && (body.VolleysLeft > 0 || body.RepeatNext)) continue;
                body.State = BossState.Recover;
                body.StateTicks = 1000;
            }
        }

        void Idle(Boss actor = null, BossAttack attack = null)
        {
            Hold(actor, attack);
            Tick(Vec2.Zero, new Vec2(0, 1), false);
            _view.UpdateTiles(_client.TakeChangedTiles());
            var slots = _client.TakeRebuiltSlots();
            if (slots.Count > 0) _view.RelaySlots(slots);
            _client.AdvanceRenderClock(World.TickSeconds);
            Time.deltaTime = World.TickSeconds;
            Time.time += World.TickSeconds;
            Time.frameCount++;
            Render(1, World.TickSeconds);
        }

        void Tick(Vec2 move, Vec2 aim, bool roll, bool strike = false)
        {
            if (_player != null) _player.Health = _player.Stats.MaxHealth;
            byte[] input = _client.Step(move, aim, strike, roll);
            if (input != null) _host.Receive(1, input);
            _host.Tick();
            foreach (var sent in _host.TakeOutgoing())
                if (sent.Connection == 1) _client.Receive(sent.Data);
        }

        bool Seen(Vec2 at) => MathF.Abs(at.X - _middle.X) < _width / 2f / PixelsPerTile && MathF.Abs(at.Y - _middle.Y) < _height / 2f / PixelsPerTile;

        void Frame(Film film, Dodger dodger, Vec2 aim, Boss actor, int reaction = 0, BossAttack attack = null)
        {
            float seconds = 1f / FramesPerSecond;
            _tickClock += seconds;
            while (_tickClock >= World.TickSeconds)
            {
                _tickClock -= World.TickSeconds;
                Hold(actor, attack);
                var (move, roll) = dodger?.Step(reaction) ?? (Vec2.Zero, false);
                int before = World.HitCount(_player.Id);
                Tick(move, dodger?.Strike ?? aim, roll, dodger?.Strike != null);
                // The stage's player has a beginner's blade: at a banner it does what one of this boss's level would.
                if (dodger?.Strike != null && dodger.Banner is BossProp banner && World.Tick % World.Ticks(0.4f) == 0) World.ForceStrike(banner, banner.MaxHealth / 5);
                // Bad ground biting at who walks it (the plague marshal's rot) is not a blow it failed to get out of.
                foreach (var hit in World.HitsOn(_player.Id).TakeLast(World.HitCount(_player.Id) - before).Where(h => h.Raw > _least))
                {
                    film.Hits++;
                    film.When.Add($"{film.Frames.Count / (float)FramesPerSecond:0.0}초 {hit.What} {hit.Kind}");
                }
            }
            Time.deltaTime = seconds;
            Time.time += seconds;
            Time.frameCount++;
            _client.AdvanceRenderClock(seconds);
            _view.UpdateTiles(_client.TakeChangedTiles());
            Render(_tickClock / World.TickSeconds, seconds);
            var kept = _camera.transform.position;
            if (Portrait) _middle = new Vec2(kept.x, kept.y);
            _camera.transform.position = new Vector3(_middle.X, _middle.Y, kept.z);
            var drawn = Scene.Draw(_camera, _width, _height, PixelsPerTile, OnPicture, kept - _camera.transform.position);
            _camera.transform.position = kept;
            var pixels = new Rgba[drawn.Length];
            for (int i = 0; i < drawn.Length; i++) pixels[i] = new Rgba(drawn[i].r, drawn[i].g, drawn[i].b, 255);
            float beat = film.Frames.Count / (float)FramesPerSecond;
            if (dodger?.Goal is Vec2 goal) Marks.Goal(pixels, _width, _height, At(goal), beat);
            Marks.Me(pixels, _width, _height, At(_client.Position), beat);
            film.Frames.Add((pixels, 100 / FramesPerSecond));
        }

        (float X, float Y) At(Vec2 world) => ((world.X - _middle.X) * PixelsPerTile + _width / 2f, _height / 2f - (world.Y - _middle.Y) * PixelsPerTile);
    }

    // What the film adds over the game's picture: a white ring and arrow for the player, a green one for where to go.
    static class Marks
    {
        static readonly Rgba White = new Rgba(255, 255, 255, 255), Green = new Rgba(96, 255, 128, 255), Edge = new Rgba(16, 20, 28, 255);

        public static void Me(Rgba[] into, int w, int h, (float X, float Y) at, float beat)
        {
            Ring(into, w, h, at.X, at.Y, 9, White, false, beat);
            Arrow(into, w, h, at.X, at.Y - 26 + MathF.Round(MathF.Sin(beat * 6)), White);
        }

        public static void Goal(Rgba[] into, int w, int h, (float X, float Y) at, float beat)
        {
            Ring(into, w, h, at.X, at.Y, 13, Green, true, beat);
            Ring(into, w, h, at.X, at.Y, 12, Green, true, beat);
        }

        static void Ring(Rgba[] into, int w, int h, float x, float y, float radius, Rgba color, bool dashed, float beat)
        {
            int steps = (int)(radius * 8);
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < steps; i++)
                {
                    float angle = i * 2 * MathF.PI / steps;
                    if (dashed && MathF.Sin(angle * 6 + beat * 3) < -0.2f) continue;
                    float r = pass == 0 ? radius + 1 : radius;
                    Dot(into, w, h, x + MathF.Cos(angle) * r, y + MathF.Sin(angle) * r * 0.8f, pass == 0 ? Edge : color);
                }
        }

        static void Arrow(Rgba[] into, int w, int h, float x, float y, Rgba color)
        {
            for (int j = -1; j <= 5; j++)
                for (int i = -5; i <= 5; i++)
                {
                    int half = 4 - j;
                    bool inside = j >= 0 && j <= 4 && Math.Abs(i) <= half;
                    if (inside || Math.Abs(i) <= half + 1) Dot(into, w, h, x + i, y + j, inside ? color : Edge);
                }
        }

        static void Dot(Rgba[] into, int w, int h, float x, float y, Rgba color)
        {
            int px = (int)MathF.Floor(x), py = (int)MathF.Floor(y);
            if (px >= 0 && py >= 0 && px < w && py < h) into[py * w + px] = color;
        }
    }
}
