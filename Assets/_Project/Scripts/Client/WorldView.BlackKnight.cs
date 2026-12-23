using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The black knight on the beats of his attacks (Docs/BossRemake.md 4.1): the hammer up and down again for each,
    // the floor he splits, the flagstones he drops, and the splits torn open. The rules are World.BlackKnight.cs, the
    // split tiles come as the boss's floor (WorldView.PlagueMarshal.Rot.cs draws them). ----
    sealed partial class WorldView
    {
        const string KnightId = "black_knight";
        const float KnightOneBeat = 0.25f;

        readonly List<KnightStroke> _knightStrokes = new List<KnightStroke>();
        readonly HashSet<int> _knightSeen = new HashSet<int>();
        readonly Dictionary<int, float> _knightStruck = new Dictionary<int, float>();

        // For the playtests: tiles of floor split now, blows he swung on a beat, splits torn open and slabs dropped.
        public int CrackedTiles { get; private set; }
        public int KnightSwings { get; private set; }
        public int KnightFaults { get; private set; }
        public int KnightSlabs { get; private set; }

        // The marks on the floor made into blows to come. Ones called off (he was thrown off balance) are dropped.
        void TrackKnightStrokes()
        {
            float now = Time.time;
            _knightSeen.Clear();
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                var (boss, attack) = BlowOf(hazard);
                if (boss != KnightId || !(BeatOf(hazard) is BossBeat beat)) continue;
                _knightSeen.Add(hazard.Cause * 256 + hazard.Beat);
                float lands = now + (1 - view.Progress) * hazard.Duration / World.TicksPerSecond;
                bool ran = KnightArt.RunsOn(beat.Id);
                if (_knightStrokes.Any(s => s.Cause == hazard.Cause && (s.Beat == hazard.Beat && ran || Mathf.Abs(s.Lands - lands) < KnightOneBeat))) continue;
                var blow = KnightArt.BlowOfBeat(attack, beat.Id);
                _knightStrokes.Add(new KnightStroke(hazard.Cause, hazard.Beat, now, lands, blow, blow == KnightPose.Pound ? Vec2.Zero : hazard.Direction));
            }
            _knightStrokes.RemoveAll(s => now > s.Lands + 1.2f || s.Lands > now + 0.1f && !_knightSeen.Contains(s.Cause * 256 + s.Beat));
            _knightStrokes.Sort((a, b) => a.Lands.CompareTo(b.Lands));
        }

        // His pose for the blows on their way, turned to the one he swings.
        bool KnightStrokePose(ref int sector, ref KnightPose pose, ref int frame)
        {
            if (!KnightArt.StrokeFrame(_knightStrokes, Time.time, out var struck, out int at, out var stroke)) return false;
            (pose, frame) = (struck, at);
            if (stroke.Way.Length > 0.3f) sector = SectorOf(stroke.Way);
            return true;
        }

        // Where one of his beats lands. A beat of many marks (a star of splits) is heard and felt once.
        bool KnightBeatLanded(HazardState hazard, BossBeat beat)
        {
            var at = At3(hazard.Position);
            var along = At3(hazard.Direction);
            bool once = KyleOnce(_knightStruck, hazard.Cause * 256 + hazard.Beat, 0.2f);
            if (once) KnightSwings++;
            var c = new BossContext { Ramp = FxRamp.Dust, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu, Width = hazard.Width };
            string id = beat.Id;
            bool Named(string name) => id.StartsWith(name, System.StringComparison.Ordinal);
            void Jolt(float stop, float shake)
            {
                if (!once) return;
                if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, stop);
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, shake);
            }
            if (Named("crack"))
            {
                // The hammer's own hole once; from it each split runs off, a black line jagged from end to end.
                BlastLanded(hazard, FxRamp.Dust, sparks: false, light: false, wave: false);
                if (once)
                {
                    Impact(at, 1.1f);
                    Hear(Sound.KnightCrack, at);
                }
                for (float d = 1; d < hazard.Size; d += 2.2f) Chips(at + along * d, Vector3.up, FxRamp.Dust, 1, 14, 120);
                Splinter(at, along, hazard.Size);
                return true;
            }
            if (Named("fault"))
            {
                BlastLanded(hazard, FxRamp.Dust, sparks: false, light: false, wave: false);
                c.Width = hazard.Width * Ppu;
                AddBossFx(BossFx.KnightFault, at, c);
                KnightFaults++;
                Jolt(0.13f, 0.6f);
                if (once) Hear(Sound.KnightFault, at);
                return true;
            }
            if (Named("slab"))
            {
                BlastLanded(hazard, FxRamp.Dust, sparks: false, light: false, wave: false);
                AddBossFx(BossFx.KnightSlab, at, c);
                KnightSlabs++;
                Jolt(0.08f, 0.42f);
                if (once) Hear(Sound.KnightSlab, at + along * hazard.Size * 0.3f);
                return true;
            }
            if (Named("lip") || Named("plate"))
            {
                // The stones thrown up by themselves (the layers every beat gets, in stone): only felt and heard here.
                BlastLanded(hazard, FxRamp.Dust, sparks: false, light: false, wave: false);
                if (hazard.Shape == HazardShape.Cone) AddBossFx(BossFx.KnightSlab, at, c);
                KnightSlabs++;
                Jolt(0.08f, 0.45f);
                if (once) Hear(Sound.KnightSlab, at + along * hazard.Size * 0.3f);
                return true;
            }
            if (hazard.Shape == HazardShape.Ring && !Named("wave"))
            {
                // The floor falling in round the middle of the hall, a ring at a time.
                BlastLanded(hazard, FxRamp.Dust, sparks: false, light: false, wave: false);
                KnightSlabs++;
                Jolt(0.08f, 0.45f);
                if (once) Hear(Sound.KnightSlab, at);
                return true;
            }
            switch (id)
            {
                case "cut":
                case "back":
                    BlastLanded(hazard, FxRamp.Dust, sparks: false, light: false);
                    AddBossFx(BossFx.Sweep, at, c);
                    Jolt(0.09f, 0.35f);
                    if (once) Hear(Sound.Thump, at, 1);
                    return true;
                case "wave" when hazard.Shape == HazardShape.Circle:
                    BlastLanded(hazard, FxRamp.Dust, sparks: false, light: false, wave: false);
                    AddBossFx(BossFx.Spike, at, c);
                    Jolt(0, 0.2f);
                    if (once) Hear(Sound.Thump, at, 0.8f);
                    return true;
                case "fall":
                    BlastLanded(hazard, FxRamp.Dust, sparks: false, light: false, wave: false);
                    AddBossFx(BossFx.Slam, at, c);
                    Jolt(0, 0.2f);
                    if (once) Hear(Sound.Break, at, 0.8f);
                    return true;
                default:
                    // The hammer into the floor at his feet: all of the mark breaks.
                    BlastLanded(hazard, FxRamp.Dust, sparks: false, light: false, wave: false);
                    if (once) Impact(at, 1.5f);
                    if (hazard.Shape == HazardShape.Circle)
                    {
                        Cracks(at, hazard.Size * 0.9f, 7);
                        c.Plain = true;
                        AddBossFx(BossFx.Slam, at, c);
                    }
                    return true;
            }
        }

        // The split as it runs out from the hammer, before the floor's own tiles take its place.
        void Splinter(Vector3 from, Vector3 along, float length)
        {
            float px = 1f / Sprites.PixelsPerUnit;
            var across = new Vector3(-along.y, along.x, 0);
            var last = from;
            for (float d = 0.7f; d < length; d += 0.7f)
            {
                var to = from + along * d + across * Random.Range(-0.18f, 0.18f);
                if (_client.Map.IsSolid(Mathf.FloorToInt(to.x), Mathf.FloorToInt(to.y))) break;
                var way = to - last;
                var line = Renderer(_root.transform, "Split", Shapes.Square, CrackColor);
                line.transform.localPosition = (last + to) / 2;
                line.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
                line.transform.localScale = new Vector3(way.magnitude + px, (d < length * 0.5f ? 3 : 2) * px, 1);
                line.sortingOrder = 32;
                _bits.Add(new Bit { Renderer = line, Velocity = Vector3.zero, Color = CrackColor, Life = 0.7f, Drag = 0, LateFade = true });
                last = to;
            }
        }
    }
}
