using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The cave warden's pillars (Docs/Bosses.md 동굴 수호자): driven up out of the floor, leaning further and further
    // as the mark of their fall fills, and lying there after it: rolled, hauled in, heaved over its head and swung about
    // its foot. The rules are World.CaveWarden.cs; one that stands and one that lies come as props, the rest (the drums
    // broken off a head, a foot kicked back) is told by the marks. ----
    sealed partial class WorldView
    {
        const string WardenId = "cave_warden";
        const float WardenOneBeat = 0.25f, WardenEmerge = 0.16f, WardenLogFades = 0.4f;
        // How far its drums turn over for a tile it is rolled, in steps of its picture.
        const float WardenRollTurns = WardenArt.ColumnTurns / (2 * Mathf.PI * 0.8f);

        readonly List<WardenStroke> _wardenStrokes = new List<WardenStroke>();
        readonly HashSet<int> _wardenSeen = new HashSet<int>();
        readonly Dictionary<int, float> _wardenStruck = new Dictionary<int, float>();
        readonly Dictionary<int, float> _wardenCreaked = new Dictionary<int, float>();

        sealed class WardenColumn
        {
            public SpriteRenderer Renderer, Cracks;
            public Vector3 At;
            public float Born, Hit = -10;
            public int Health = 255;
            public bool Seen;
        }

        // One on its way down, by its mark: where its foot is, which way, how far.
        sealed class WardenLean
        {
            public Vector3 At;
            public Vec2 Way;
            public float Shown, Lands, Told;
        }

        // One that lies there (PropKind.Fallen), as it is drawn: its middle, the way from its foot to its head in degrees,
        // how far it has rolled, and where it was before it was heaved over.
        sealed class WardenLying
        {
            public SpriteRenderer Shaft, Head;
            public Vector3 At, From;
            public float Angle, Half, Turned, Born, Kicked = -1, Strained = -1, Heaved;
            // Which side of itself it last went to, seen along it.
            public int Side = 1;
            public bool Seen, Up;
            // Since when it no longer lies there.
            public float Gone = -1;

            public Vector3 Way => new Vector3(Mathf.Cos(Angle * Mathf.Deg2Rad), Mathf.Sin(Angle * Mathf.Deg2Rad), 0);
            public Vector3 Foot => At - Way * Half;
        }

        // The drums broken off one: how far out along it from its foot (behind it below 0), aside, and since when they fly.
        sealed class WardenLog
        {
            public Vector3 Foot, Way;
            public float Until;
            public readonly List<(SpriteRenderer Renderer, float Out, float Aside, float Since)> Drums = new List<(SpriteRenderer, float, float, float)>();
        }

        readonly Dictionary<int, WardenColumn> _wardenColumns = new Dictionary<int, WardenColumn>();
        readonly Dictionary<int, WardenLean> _wardenLeans = new Dictionary<int, WardenLean>();
        readonly Dictionary<int, WardenLying> _wardenLying = new Dictionary<int, WardenLying>();
        readonly List<WardenLog> _wardenLogs = new List<WardenLog>();
        // Until when the mark of a blow not felt up on one is out, and how far it is; and when they were last broken.
        float _wardenHaven = -1, _wardenHavenProgress, _wardenBroke = -10;

        // For the playtests: pillars standing, lying, and how many blows it made and have fallen, kicked back, been moved
        // and been broken by it.
        public int WardenPillarsUp => _wardenColumns.Count;
        public int WardenPillarsDown => _wardenLying.Count;
        public int WardenSwings { get; private set; }
        public int WardenPillarsFell { get; private set; }
        public int WardenHeels { get; private set; }
        public int WardenRolls { get; private set; }
        public int WardenShatters { get; private set; }

        static bool WardenBeat(BossBeat beat, params string[] names) => names.Any(n => beat.Id.StartsWith(n, System.StringComparison.Ordinal));
        static bool WardenMoves(BossBeat beat) => WardenBeat(beat, "roll", "drag", "flip", "swing");
        static bool WardenTopples(BossBeat beat) => WardenBeat(beat, "fall", "next", "pair", "you", "onto");

        // The marks on the floor made into blows to come. Ones called off are dropped.
        void TrackWardenMarks()
        {
            float now = Time.time;
            _wardenSeen.Clear();
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                var (boss, attack) = BlowOf(hazard);
                if (boss != WardenId || !(BeatOf(hazard) is BossBeat beat) || !(WardenArt.BlowOfBeat(attack, beat.Id) is WardenPose blow)) continue;
                float lands = now + (1 - view.Progress) * hazard.Duration / World.TicksPerSecond;
                _wardenSeen.Add(hazard.Cause * 256 + hazard.Beat);
                bool ran = WardenArt.RunsOn(beat.Id);
                if (_wardenStrokes.Any(s => s.Cause == hazard.Cause && (s.Beat == hazard.Beat && ran || Mathf.Abs(s.Lands - lands) < WardenOneBeat))) continue;
                // Turned to where the pillar comes up; the way it pushes one or its arm goes. What it rolls or swings it stands
                // behind, turned by the rules themselves.
                bool pushes = WardenTopples(beat) || WardenBeat(beat, "drag", "flip", "arm");
                var way = pushes ? hazard.Direction : Vec2.Zero;
                if (!pushes && !WardenMoves(beat) && blow != WardenPose.Pound && blow != WardenPose.Stomp && FindWarden() is Vector3 stands)
                    way = new Vec2(hazard.Position.X - stands.x, hazard.Position.Y - stands.y);
                _wardenStrokes.Add(new WardenStroke(hazard.Cause, hazard.Beat, now, lands, blow, way.Length > 0.3f ? way.Normalized : Vec2.Zero));
            }
            _wardenStrokes.RemoveAll(s => now > s.Lands + 1.4f || s.Lands > now + 0.1f && !_wardenSeen.Contains(s.Cause * 256 + s.Beat));
            _wardenStrokes.Sort((a, b) => a.Lands.CompareTo(b.Lands));

            Vector3? FindWarden()
            {
                foreach (var other in _client.Others())
                    if (other.Kind == EntityKind.Boss) return At3(other.Position);
                return null;
            }
        }

        bool WardenStrokePose(ref int sector, ref int what, ref int frame)
        {
            if (!WardenArt.StrokePose(_wardenStrokes, Time.time, out var struck, out int at, out var stroke)) return false;
            (what, frame) = (struck, at);
            if (stroke.Way.Length > 0.3f) sector = SectorOf(stroke.Way);
            return true;
        }

        static int WardenWay(Vector3 way) => ((Mathf.RoundToInt(Mathf.Atan2(way.y, way.x) / (2 * Mathf.PI) * WardenArt.ColumnWays) % WardenArt.ColumnWays) + WardenArt.ColumnWays) % WardenArt.ColumnWays;

        static Sprite WardenColumnSprite(int way, int lean, int turn = 0, int hot = 0, int up = 4, int drums = WardenArt.ColumnDrums, int from = 0)
        {
            // Upright, it is the same whichever way it will go.
            if (lean == 0) way = 0;
            turn = ((turn % WardenArt.ColumnTurns) + WardenArt.ColumnTurns) % WardenArt.ColumnTurns;
            var (width, height, x, y) = WardenArt.ColumnBox(way, lean, drums);
            return Sprites.Get($"fx/wardenpillar/{way}/{lean}/{turn}/{hot}/{up}/{drums}/{from}", () => WardenArt.Column(way, lean, turn, hot, up, drums, from), new Vector2((x + 0.5f) / width, (y + 0.5f) / height));
        }

        // What its marks bring with them while they fill.
        void WardenWarns(HazardState hazard, float progress)
        {
            if (hazard.Warning == AttackWarning.Safe || !(BeatOf(hazard) is BossBeat beat)) return;
            var at = At3(hazard.Position);
            var c = new BossContext { Ramp = FxRamp.Dust, Size = hazard.Size * Ppu, Width = hazard.Width * Ppu, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Progress = progress, Seed = hazard.Id & 0xFFFF };
            float seconds = hazard.Duration / (float)World.TicksPerSecond, lands = Time.time + (1 - progress) * seconds;
            if (WardenBeat(beat, "rise", "key"))
            {
                _bossDraws.Add((BossFx.WardenRising, c, at));
                if (BlowOf(hazard).Attack == "rock_trail") WardenPegs(hazard, at, c);
            }
            else if (WardenBeat(beat, "you")) _bossDraws.Add((BossFx.WardenLooms, c, at));
            else if (WardenBeat(beat, "butt")) _bossDraws.Add((BossFx.WardenHeel, c, at));
            else if (WardenTopples(beat))
            {
                if (!_wardenLeans.TryGetValue(hazard.Id, out var lean))
                    _wardenLeans[hazard.Id] = lean = new WardenLean { At = at, Way = hazard.Direction, Shown = Time.time - progress * seconds };
                (lean.Lands, lean.Told) = (lands, Time.time);
                if (progress > 0.3f && KyleOnce(_wardenCreaked, hazard.Cause * 256 + hazard.Beat, 0.35f)) Hear(Sound.WardenCreak, at, 0.6f);
            }
            else if (WardenMoves(beat))
            {
                // It has hold of it: the stone grinds where it lies.
                if (progress < 0.35f || !(NearestLying(at + (hazard.Shape == HazardShape.Cone ? Vector3.zero : At3(hazard.Direction) * (hazard.Size / 2))) is WardenLying lying)) return;
                lying.Strained = Time.time;
                if (KyleOnce(_wardenCreaked, hazard.Cause * 256 + hazard.Beat, 0.35f)) Hear(Sound.WardenCreak, at, 0.45f);
            }
            // A cooled core's burst does not get as far as anything that lies there.
            else if (Cooled(hazard, beat)) ShrinkWardenBurst(hazard);
            else if (WardenBeat(beat, "stomp", "shatter")) (_wardenHaven, _wardenHavenProgress) = (lands, progress);
        }

        // Which of the trail this one is, told on the side the next comes up.
        void WardenPegs(HazardState hazard, Vector3 at, BossContext c)
        {
            int before = 0;
            HazardState? next = null;
            foreach (var view in _client.Hazards())
            {
                var other = view.State;
                if (other.Cause != hazard.Cause || other.Id == hazard.Id || !(BeatOf(other) is BossBeat beat) || !WardenBeat(beat, "rise")) continue;
                if (other.TicksLeft < hazard.TicksLeft) before++;
                else if (other.TicksLeft > hazard.TicksLeft && (next == null || other.TicksLeft < next.Value.TicksLeft)) next = other;
            }
            if (next is HazardState after)
            {
                var way = At3(after.Position) - at;
                c.Dir = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
            }
            c.Count = before + 1;
            _bossDraws.Add((BossFx.WardenPeg, c, at));
        }

        // What is left of a burst whose core has been struck. Its size came over in eighths of a tile.
        static bool Cooled(HazardState hazard, BossBeat beat) => WardenBeat(beat, "shatter") && hazard.Size <= World.CooledReach + 0.125f;

        // Its mark was drawn as big as the hall: drawn again as small as it has become.
        void ShrinkWardenBurst(HazardState hazard)
        {
            if (!_marks.TryGetValue(hazard.Id, out var mark) || mark.Warn == null || mark.State.Size <= hazard.Size) return;
            Free(mark.Warn);
            mark.State = hazard;
            mark.Warn = MakeLayer(mark.Root, "Warn", FieldOf(hazard), DarkOrder + 10);
            mark.Edge = mark.Fill = mark.Warn.Renderer;
            _wardenHaven = -1;
        }

        // The one that lies nearest a point, by any part of it; null with none.
        WardenLying NearestLying(Vector3 at)
        {
            WardenLying nearest = null;
            float best = 3;
            foreach (var one in _wardenLying.Values)
            {
                var way = one.Way;
                float far = (one.At + way * Mathf.Clamp(Vector3.Dot(at - one.At, way), -one.Half, one.Half) - at).magnitude;
                if (far < best) (nearest, best) = (one, far);
            }
            return nearest;
        }

        // A blow of the warden's: Impact without the ring and the cloud over it, so that what stands there is still seen.
        void WardenImpact(Vector3 at, float weight)
        {
            if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.1f + 0.06f * weight);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.25f + 0.25f * weight);
            AddFlash(at, 0.4f + 0.3f * weight, DustColor, FlashKind.Burst);
            Chips(at, Vector3.up, FxRamp.MossStone, 8, 20 + 8 * weight, 360);
            Chips(at, Vector3.up, FxRamp.Gold, 3, 16, 120);
            Cracks(at, 1.2f + 0.8f * weight, 5 + Mathf.RoundToInt(weight * 2));
            Hear(Sound.Boom, at, 0.6f + 0.3f * weight);
            Hear(Sound.Thump, at, 1);
        }

        // Where one broke up on its way: the splits round it, and the low one that runs on to where the next will.
        void WardenSeams(HazardState hazard, Vector3 at)
        {
            var c = new BossContext { Ramp = FxRamp.Dust, Size = hazard.Size * Ppu };
            HazardState? next = null;
            foreach (var view in _client.Hazards())
            {
                var other = view.State;
                if (other.Cause != hazard.Cause || other.Id == hazard.Id || !(BeatOf(other) is BossBeat beat) || !WardenBeat(beat, "rise")) continue;
                if (next == null || other.TicksLeft < next.Value.TicksLeft) next = other;
            }
            if (next is HazardState after)
            {
                var way = At3(after.Position) - at;
                (c.Dir, c.Width) = (Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg, Mathf.Max(0, way.magnitude - after.Size) * Ppu);
            }
            AddBossFx(BossFx.WardenSeam, at, c);
        }

        // A thin wave going by under those that lie there: a band of grit off each, as it comes to it.
        void HumOverLying(Vector3 at, float reach)
        {
            foreach (var one in _wardenLying.Values)
            {
                float far = (one.At - at).magnitude;
                if (one.Gone >= 0 || far > reach) continue;
                var (middle, way, half) = (one.At, one.Way, one.Half);
                Later(0.4f * (1 - Mathf.Sqrt(Mathf.Max(0, 1 - far / reach))), () =>
                {
                    for (float along = -half + 0.5f; along < half; along += 0.9f) Bits(middle + way * along, Vector3.up, DustColor, 2);
                });
                // Each of its drums lights as the wave comes to it, and only then.
                for (float along = -half + 0.6f; along < half; along += 1.2f)
                {
                    var drum = middle + way * along;
                    float off = (drum - at).magnitude;
                    if (off <= reach) Later(0.4f * (1 - Mathf.Sqrt(Mathf.Max(0, 1 - off / reach))), () => AddBossFx(BossFx.WardenNode, drum, new BossContext { Dir = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg, Width = 14 }));
                }
            }
        }

        // One of its pillars, standing or lying; false for any other prop.
        bool DrawWardenColumn(PropState prop)
        {
            if (prop.Kind == PropKind.Fallen)
            {
                DrawWardenLying(prop);
                return true;
            }
            if (prop.Kind != PropKind.Pillar || !_wardenColumns.ContainsKey(prop.Id) && _bossInView?.Id != WardenId) return false;
            var at = At3(prop.Position);
            if (!_wardenColumns.TryGetValue(prop.Id, out var column))
                _wardenColumns[prop.Id] = column = new WardenColumn { Renderer = Renderer(_root.transform, "Pillar", null, Color.white), At = at, Born = Time.time };
            column.Seen = true;
            WardenLean lean = null;
            foreach (var one in _wardenLeans.Values)
                if ((one.At - at).sqrMagnitude < 0.1f && (lean == null || one.Lands < lean.Lands)) lean = one;
            int over = 0, way = 0, hot = Mathf.Sin(Time.time * 2.4f + prop.Id) > 0.5f ? 1 : 0, up = Mathf.Clamp(1 + Mathf.FloorToInt((Time.time - column.Born) / WardenEmerge * 4), 1, 4);
            float shake = 0;
            if (lean != null)
            {
                // It shudders, gives, and comes down faster and faster, flat as the mark fills.
                float t = Mathf.Clamp01((Time.time - lean.Shown) / Mathf.Max(0.05f, lean.Lands - lean.Shown));
                over = Mathf.Clamp(Mathf.RoundToInt(WardenArt.ColumnLeans * (0.12f * t + 0.88f * Mathf.Pow(t, 4))), 0, WardenArt.ColumnLeans);
                (way, hot) = (WardenWay(At3(lean.Way)), t > 0.5f ? 2 : 1);
                if (t < 0.5f) shake = Mathf.Sin(Time.time * 70) * 0.045f;
            }
            column.Renderer.sprite = WardenColumnSprite(way, over, 0, hot, up);
            column.Renderer.transform.localPosition = at + new Vector3(shake, -0.25f, 0);
            column.Renderer.sortingOrder = FootOrder(at.y - 0.45f);
            if (prop.Lit) DrawWardenKey(column, prop, over, up);
            return true;
        }

        // The one that can be broken over onto the core: its gold shows through it, further with each blow.
        void DrawWardenKey(WardenColumn column, PropState prop, int over, int up)
        {
            float now = Time.time;
            if (prop.Health < column.Health)
            {
                column.Hit = now;
                Bits(column.At + new Vector3(0, 1.4f, 0), Random.insideUnitCircle, AmberColor, 4);
                Bits(column.At + new Vector3(0, 1.8f, 0), Random.insideUnitCircle, DustColor, 3);
                Hear(prop.Health == 0 ? Sound.CoreExposed : Sound.WardenHeel, column.At, prop.Health == 0 ? 0.9f : 0.5f);
            }
            column.Health = prop.Health;
            if (column.Cracks == null) column.Cracks = Renderer(column.Renderer.transform, "Cracks", null, Color.white);
            column.Cracks.enabled = over == 0 && up == 4;
            if (!column.Cracks.enabled) return;
            int stage = prop.Health == 0 ? 3 : Mathf.Clamp(Mathf.FloorToInt((255 - prop.Health) / 85f), 0, 2);
            bool struck = now - column.Hit < 0.12f, bright = struck || Mathf.Sin(now * (6 + 5 * stage)) > 0;
            column.Cracks.sprite = Sprites.Get($"fx/wardencore/key{stage}{(bright ? "b" : "")}", () => WardenCoreArt.Key(stage, bright), new Vector2(0.5f, 0.05f));
            column.Cracks.sortingOrder = column.Renderer.sortingOrder + 1;
            if (struck) column.Renderer.transform.localPosition += new Vector3(Mathf.Sin(now * 90) * 0.07f, 0, 0);
        }

        void DrawWardenLying(PropState prop)
        {
            float now = Time.time, angle = World.FallenWay(prop.Order).Angle * Mathf.Rad2Deg;
            var at = At3(prop.Position);
            if (!_wardenLying.TryGetValue(prop.Id, out var log))
                _wardenLying[prop.Id] = log = new WardenLying { Shaft = Renderer(_root.transform, "Pillar", null, Color.white), Head = Renderer(_root.transform, "Drum", null, Color.white), At = at, From = at, Angle = angle, Half = prop.Radius, Born = now };
            (log.Seen, log.Half) = (true, prop.Radius);
            var was = log.At;
            float follow = 1 - Mathf.Exp(-22 * Time.deltaTime);
            log.At = Vector3.Lerp(log.At, at, follow);
            log.Angle += Mathf.DeltaAngle(log.Angle, angle) * follow;
            if (!prop.Lit && !log.Up) log.From = log.At;
            var gone = at - log.From;
            Vector3 foot = log.Foot, way = log.Way;
            int over = WardenArt.ColumnLeans, order = 37;
            float jump = 0, fell = now - log.Born, heaved = gone.magnitude / (2 * log.Half);
            if (prop.Lit && heaved > 0.01f || log.Up && (log.At - at).sqrMagnitude > 0.02f)
            {
                // Up on its end and over it: it stands there halfway.
                heaved = log.Heaved = Mathf.Max(log.Heaved, Mathf.Clamp01((log.At - log.From).magnitude / (2 * log.Half)));
                var toward = gone.normalized;
                foot = log.From + toward * log.Half;
                way = heaved < 0.5f ? -toward : toward;
                over = Mathf.RoundToInt(WardenArt.ColumnLeans * Mathf.Abs(1 - 2 * heaved));
                order = FootOrder(foot.y - 0.45f);
                log.Up = true;
                log.Angle = angle;
            }
            else
            {
                if (log.Up) (log.Up, log.From, log.Heaved, log.Born, fell) = (false, at, 0, now, 0);
                float aside = Vector3.Dot(log.At - was, new Vector3(-way.y, way.x, 0));
                log.Turned += aside * WardenRollTurns;
                if (Mathf.Abs(aside) > 0.004f) log.Side = aside > 0 ? 1 : -1;
                // Its foot kicked: it jumps and settles. A moment after it lands it bounces once.
                if (log.Kicked >= 0 && now - log.Kicked < 0.24f) jump = 4 * 0.35f * (now - log.Kicked) / 0.24f * (1 - (now - log.Kicked) / 0.24f);
                if (fell < 0.14f) jump += 4 * 0.12f * fell / 0.14f * (1 - fell / 0.14f);
            }
            bool strained = now - log.Strained < 0.1f, moving = (log.At - was).sqrMagnitude > 1e-6f, haven = now < _wardenHaven;
            float shake = strained && !moving ? Mathf.Sin(now * 62) * 0.035f : 0;
            int hot = haven ? 2 : strained || moving || fell < 0.5f ? 1 : 0, turn = Mathf.RoundToInt(log.Turned);
            log.Shaft.sprite = WardenColumnSprite(WardenWay(way), over, turn, hot);
            log.Shaft.transform.localPosition = foot + new Vector3(shake, jump, 0);
            // Lying, it is under everyone.
            log.Shaft.sortingOrder = order;
            // What of its length is past the drums that held together: the broken head, a little askew.
            float bare = WardenArt.ColumnLies / Ppu, past = 2 * log.Half - bare;
            log.Head.enabled = over == WardenArt.ColumnLeans && past > 0.3f;
            if (log.Head.enabled)
            {
                log.Head.sprite = WardenColumnSprite((WardenWay(way) + 2) % WardenArt.ColumnWays, WardenArt.ColumnLeans, turn + 5, 0, 4, 1, 4);
                log.Head.transform.localPosition = foot + way * (2 * log.Half - 1.25f) + new Vector3(-way.y, way.x, 0) * 0.12f + new Vector3(shake, jump * 0.5f, 0);
                log.Head.sortingOrder = order - 1;
            }
            if (haven && over == WardenArt.ColumnLeans)
                _bossDraws.Add((BossFx.WardenHaven, new BossContext { Dir = log.Angle, Size = 2 * log.Half * Ppu, Width = 2 * World.FallenHalf * Ppu, Progress = _wardenHavenProgress }, log.At));
        }

        // Those no longer standing (fallen where they were told to, or broken), and all that lies.
        void DrawWardenFallen()
        {
            if (_wardenColumns.Count > 0)
            {
                foreach (int id in _wardenColumns.Where(c => !c.Value.Seen).Select(c => c.Key).ToList())
                {
                    var column = _wardenColumns[id];
                    _wardenColumns.Remove(id);
                    Object.Destroy(column.Renderer.gameObject);
                    if (_wardenLeans.Values.Any(l => (l.At - column.At).sqrMagnitude < 0.1f && l.Lands < Time.time + 0.2f)) continue;
                    // Broken: run through by its boss, which stands stunned with its core bare, or crumbled with age.
                    bool stunned = _client.Others().Any(e => e.Kind == EntityKind.Boss && !e.IsDead && e.BossState == BossState.Stun);
                    AddBossFx(BossFx.WardenBurstOut, column.At, new BossContext { Ramp = FxRamp.Dust, Size = 2.4f * Ppu });
                    WardenImpact(column.At, stunned ? 0.9f : 0.5f);
                    Hear(Sound.PillarCrash, column.At, stunned ? 1 : 0.6f);
                    if (stunned) Hear(Sound.CoreExposed, column.At, 0.9f);
                }
                foreach (var column in _wardenColumns.Values) column.Seen = false;
            }
            foreach (int id in _wardenLeans.Where(l => Time.time > l.Value.Told + 0.5f).Select(l => l.Key).ToList()) _wardenLeans.Remove(id);
            foreach (int id in _wardenLying.Where(l => !l.Value.Seen).Select(l => l.Key).ToList())
            {
                // Broken under its fists, or crumbled away in its own time.
                // The blow that broke it is told of only after this is drawn, so what broke it is known a frame later.
                var log = _wardenLying[id];
                if (log.Gone < 0)
                {
                    log.Gone = Time.time;
                    continue;
                }
                _wardenLying.Remove(id);
                Object.Destroy(log.Shaft.gameObject);
                Object.Destroy(log.Head.gameObject);
                bool broken = log.Gone - _wardenBroke < 0.5f;
                AddBossFx(BossFx.WardenShattered, log.At, new BossContext { Dir = log.Angle, Size = 2 * log.Half * Ppu, Big = broken, Seed = id & 0xFFFF });
                if (broken) WardenShatters++;
                if (broken ? KyleOnce(_wardenStruck, -1, 0.2f) : KyleOnce(_wardenStruck, -2, 0.5f)) Hear(Sound.WardenShatter, log.At, broken ? 1 : 0.35f);
            }
            foreach (var log in _wardenLying.Values) log.Seen = false;
            for (int i = _wardenLogs.Count - 1; i >= 0; i--)
                if (!DrawWardenLog(_wardenLogs[i])) _wardenLogs.RemoveAt(i);
        }

        bool DrawWardenLog(WardenLog log)
        {
            float now = Time.time, left = log.Until - now;
            if (left <= 0)
            {
                foreach (var drum in log.Drums) Object.Destroy(drum.Renderer.gameObject);
                return false;
            }
            var tint = new Color(1, 1, 1, Mathf.Clamp01(left / WardenLogFades));
            int way = WardenWay(log.Way);
            var aside = new Vector3(-log.Way.y, log.Way.x, 0);
            foreach (var (renderer, reach, off, since) in log.Drums)
            {
                float t = now - since, p = Mathf.Clamp01(t / 0.34f), eased = 1 - (1 - p) * (1 - p);
                float start = reach < 0 ? 0 : Mathf.Min(reach, WardenArt.ColumnLies / Ppu - 0.4f);
                renderer.enabled = t >= 0;
                renderer.transform.localPosition = log.Foot + log.Way * Mathf.Lerp(start, reach, eased) + aside * (off * eased) + new Vector3(0, 4 * 0.7f * p * (1 - p), 0);
                int lies = (way + Mathf.RoundToInt(off * 5) + WardenArt.ColumnWays) % WardenArt.ColumnWays;
                renderer.sprite = WardenColumnSprite(lies, WardenArt.ColumnLeans, Mathf.RoundToInt(7 * eased), 0, 4, 1, 2 + (Mathf.Abs(Mathf.RoundToInt(reach * 3)) & 3));
                renderer.color = tint;
                renderer.sortingOrder = p < 1 ? FootOrder(renderer.transform.localPosition.y) : 36;
            }
            return true;
        }

        void ScatterDrums(Vector3 foot, Vector3 way, float seconds, params (float Out, float Aside)[] drums)
        {
            if (drums.Length == 0) return;
            var log = new WardenLog { Foot = foot, Way = way, Until = Time.time + seconds };
            for (int i = 0; i < drums.Length; i++)
                log.Drums.Add((Renderer(_root.transform, "Drum", null, Color.white), drums[i].Out, drums[i].Aside, Time.time + 0.02f * i));
            _wardenLogs.Add(log);
        }

        // A pillar has come down on the core itself: the gold bursts out of it, and is out.
        void CoreStruck(HazardState hazard)
        {
            (SceneOf(hazard) as WardenCore)?.Struck();
            var core = At3(hazard.Position + hazard.Direction * hazard.Size) + new Vector3(0, 0.9f, 0);
            AddFlash(core, 2.6f, AmberColor, FlashKind.Impact);
            WardenImpact(core, 1.1f);
            for (int i = 0; i < 8; i++) Bits(core, Quaternion.Euler(0, 0, i * 45) * Vector3.right, i % 2 == 0 ? AmberColor : DustColor, 3);
            Hear(Sound.CoreExposed, core, 1);
        }

        // Where one of its beats lands. A beat of many marks is heard and felt once.
        bool WardenBeatLanded(HazardState hazard, BossBeat beat)
        {
            if (hazard.Warning == AttackWarning.Safe) return true;
            var at = At3(hazard.Position);
            string attack = BlowOf(hazard).Attack;
            bool once = KyleOnce(_wardenStruck, hazard.Cause * 256 + hazard.Beat, 0.2f);
            if (once && WardenArt.BlowOfBeat(attack, beat.Id) != null) WardenSwings++;
            var c = new BossContext { Ramp = FxRamp.Dust, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu, Width = hazard.Width * Ppu };
            void Jolt(float stop, float shake)
            {
                if (!once || !Settings.ScreenShake) return;
                if (Feel.HitStop) _hitStop = Mathf.Max(_hitStop, stop);
                _shake = Mathf.Max(_shake, shake);
            }
            // Those that come down from the temple's roof: a block straight down, a smaller pillar over; both break up.
            if (WardenBeat(beat, "stub", "tip"))
            {
                bool over = WardenBeat(beat, "tip");
                var middle = over ? at + At3(hazard.Direction) * (hazard.Size / 2) : at;
                BlastLanded(hazard, FxRamp.MossStone, sparks: false, chunks: false, light: false, wave: false);
                AddBossFx(over ? BossFx.WardenShattered : BossFx.WardenBurstOut, middle, c);
                if (!over) ScatterDrums(at, Vector3.right, 0.8f, (-1.3f, -0.4f), (1.2f, 0.5f));
                Jolt(over ? 0.04f : 0.02f, over ? 0.28f : 0.2f);
                if (once) Hear(over ? Sound.WardenShatter : Sound.PillarCrash, at, over ? 0.7f : 0.6f);
                return true;
            }
            // The floor torn open along one of the core's own lines.
            if (WardenBeat(beat, "crack"))
            {
                (SceneOf(hazard) as WardenCore)?.Cracked(hazard);
                BlastLanded(hazard, FxRamp.Gold, sparks: true, chunks: false, light: false, wave: false, strength: 0.6f);
                // The stones of it only once the light is out, so that its edges are seen while it burns.
                Later(0.4f, () => { for (float far = 2; far < hazard.Size; far += 2) Bits(at + At3(hazard.Direction) * far, Vector3.up, DustColor, 2); });
                Jolt(0.02f, 0.2f);
                if (once) Hear(Sound.Break, at + At3(hazard.Direction) * 4, 0.9f);
                return true;
            }
            if (WardenBeat(beat, "rise", "key"))
            {
                BlastLanded(hazard, FxRamp.MossStone, sparks: false, chunks: false, light: false, wave: false);
                AddBossFx(BossFx.WardenBurstOut, at, c);
                if (attack == "rock_trail") WardenSeams(hazard, at);
                Jolt(0.03f, 0.22f);
                if (once) Hear(Sound.WardenRise, at);
                return true;
            }
            if (WardenTopples(beat))
            {
                // The whole length it was marked for is felt: what is past the pillar itself, its broken head rolls on over.
                BlastLanded(hazard, FxRamp.MossStone, sparks: false, chunks: false, light: false, wave: false);
                float length = Mathf.Min(hazard.Size, World.FallenLength);
                ScatterDrums(at, At3(hazard.Direction), 1.3f, Enumerable.Range(0, Mathf.Clamp(Mathf.RoundToInt((hazard.Size - length) / 1.1f), 0, 3))
                    .Select(i => (length + 0.6f + 1.1f * i, ((i & 1) == 0 ? 1 : -1) * Random.Range(0.15f, 0.7f))).ToArray());
                AddBossFx(BossFx.WardenFell, at, c);
                WardenPillarsFell++;
                Jolt(0.05f, hazard.Width > 6 ? 0.42f : 0.3f);
                if (once) Hear(Sound.WardenTopple, at);
                if (beat.Id == "fall_key") CoreStruck(hazard);
                return true;
            }
            if (WardenBeat(beat, "butt"))
            {
                AddBossFx(BossFx.WardenKick, at, c);
                if (NearestLying(at) is WardenLying kicked) kicked.Kicked = Time.time;
                ScatterDrums(at, -At3(hazard.Direction), 1.1f, Enumerable.Range(0, 3).Select(i => (-hazard.Size * (0.38f + 0.25f * i), (i - 1) * hazard.Width * 0.27f)).ToArray());
                WardenHeels++;
                Jolt(0.03f, 0.26f);
                if (once) Hear(Sound.WardenHeel, at);
                return true;
            }
            if (WardenMoves(beat))
            {
                // Which side it came from: from its boss, or back to it.
                var one = NearestLying(at + (hazard.Shape == HazardShape.Cone ? Vector3.zero : At3(hazard.Direction) * (hazard.Size / 2)));
                c.Count = one == null || Vector3.Dot(one.Way, At3(hazard.Direction)) * one.Side >= 0 ? 1 : -1;
                bool swung = WardenBeat(beat, "swing"), over = WardenBeat(beat, "flip"), hauled = WardenBeat(beat, "drag");
                if (over || swung) BlastLanded(hazard, FxRamp.MossStone, sparks: false, chunks: false, light: false, wave: false);
                if (swung) (c.Dir, c.Width) = (hazard.Direction.Angle * Mathf.Rad2Deg, hazard.Width);
                AddBossFx(swung ? BossFx.WardenSwung : over ? BossFx.WardenFell : hauled ? BossFx.WardenDragged : BossFx.WardenGrind, at, c);
                WardenRolls++;
                Jolt(over ? 0.05f : 0, over ? 0.42f : 0.28f);
                if (once) Hear(over ? Sound.WardenTopple : hauled || swung ? Sound.WardenDrag : Sound.WardenRoll, at);
                return true;
            }
            if (hazard.Shape == HazardShape.Cone)
            {
                // Its arm, right round: a smear of dust, dust rolling off its arc, stones flung on.
                BlastLanded(hazard, FxRamp.MossStone, sparks: false, chunks: false, light: false, wave: false);
                c.Width = hazard.Width;
                AddBossFx(BossFx.WardenArm, at, c);
                Jolt(0.07f, 0.32f);
                if (once) Hear(Sound.Thump, at, 1);
                return true;
            }
            // Its fists or its foot on the floor, the temple's tiles thrown up by it; the gold of its core in their joints for
            // the ones that break all that lies there.
            bool core = WardenBeat(beat, "shatter");
            if (core) _wardenBroke = Time.time;
            _wardenHaven = -1;
            (SceneOf(hazard) as WardenTemple)?.Shaken();
            if (Cooled(hazard, beat))
            {
                // What is left of a cooled core's: a cough of it about the warden's own feet.
                BlastLanded(hazard, FxRamp.Dust, sparks: false, chunks: false, light: false, wave: false, strength: 0.4f);
                AddBossFx(BossFx.WardenBurstOut, at, c);
                if (once) Hear(Sound.Thump, at, 0.8f);
                return true;
            }
            (SceneOf(hazard) as WardenCore)?.Burst();
            BlastLanded(hazard, FxRamp.MossStone, sparks: false, chunks: false, light: false, wave: false, strength: 0.62f);
            if (core && SceneOf(hazard) != null) ShookWardenFloor();
            (c.Big, c.Plain) = (core, core && attack == "core_burst");
            // What each foot does to the floor is its own: split from the middle, beaten thin and wide, dust let go of the roof,
            // or its tiles tipped up one after another from the middle out.
            AddBossFx(core ? BossFx.WardenQuake : attack switch
            {
                "rock_burst" => BossFx.WardenCleft,
                "shockwave" => BossFx.WardenHum,
                "meteor" => BossFx.WardenSift,
                _ => BossFx.WardenQuake,
            }, at, c);
            if (attack == "shockwave") HumOverLying(at, hazard.Size);
            WardenImpact(at, core ? 1.4f : 1);
            if (core)
            {
                if (attack == "core_burst") AddFlash(at + new Vector3(0, 0.8f, 0), hazard.Size * 0.3f, AmberColor, FlashKind.Impact);
                ScreenFlash(new Color(1, 0.94f, 0.74f, attack == "core_burst" ? 0.3f : 0.2f), 0.08f);
            }
            Jolt(0.07f, core ? 0.5f : 0.36f);
            if (once) Hear(Sound.Boom, at, core ? 1 : 0.75f);
            return true;
        }
    }
}
