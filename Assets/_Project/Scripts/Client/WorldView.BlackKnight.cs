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
        // Time a blow must still be off for him to turn round to it before he hauls the hammer up.
        const float KnightTurnTime = 0.75f;

        readonly List<KnightStroke> _knightStrokes = new List<KnightStroke>();
        readonly HashSet<int> _knightSeen = new HashSet<int>();
        readonly Dictionary<int, float> _knightStruck = new Dictionary<int, float>();

        // For the playtests: tiles of floor split now, blows he swung on a beat, splits torn open and slabs dropped.
        public int CrackedTiles { get; private set; }
        public int KnightSwings { get; private set; }
        public int KnightFaults { get; private set; }
        public int KnightSlabs { get; private set; }

        // The marks on the floor made into blows to come. Ones called off (he was thrown off balance) are dropped.
        void TrackKnightStrokes(Vec2 facing)
        {
            float now = Time.time;
            _knightSeen.Clear();
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                var (boss, attack) = BlowOf(hazard);
                if (boss != KnightId || !(BeatOf(hazard) is BossBeat beat) || KnightArt.ByItself(beat.Id)) continue;
                _knightSeen.Add(hazard.Cause * 256 + hazard.Beat);
                float lands = now + (1 - view.Progress) * hazard.Duration / World.TicksPerSecond;
                bool ran = KnightArt.RunsOn(beat.Id);
                // A mark the host holds back lands later than it first said.
                if (_knightStrokes.Find(s => s.Mark == hazard.Id && s.Cause == hazard.Cause) is KnightStroke known && known.Lands > now && lands > known.Lands + 0.05f) known.Lands = lands;
                // A beat that splits the floor both ways has a mark for each: he strikes on the side he faces, not with his
                // back to it.
                if (_knightStrokes.Find(s => s.Cause == hazard.Cause && s.Beat == hazard.Beat && Mathf.Abs(s.Shown - now) < 0.02f) is KnightStroke pair && pair.Way.Length > 0.3f
                    && Vec2.Dot(hazard.Direction, facing) > Vec2.Dot(pair.Way, facing) + 0.1f) pair.Way = hazard.Direction;
                if (_knightStrokes.Any(s => s.Cause == hazard.Cause && (s.Beat == hazard.Beat && ran || Mathf.Abs(s.Lands - lands) < KnightOneBeat))) continue;
                var blow = KnightArt.BlowOfBeat(attack, beat.Id);
                _knightStrokes.Add(new KnightStroke(hazard.Cause, hazard.Beat, now, lands, blow, blow == KnightPose.Pound ? Vec2.Zero : hazard.Direction, KnightArt.Leaps(beat.Id)) { Mark = hazard.Id });
            }
            _knightStrokes.RemoveAll(s => now > s.Lands + 1.8f || s.Cause >= 0 && s.Lands > now + 0.1f && !_knightSeen.Contains(s.Cause * 256 + s.Beat));
            _knightStrokes.Sort((a, b) => a.Lands.CompareTo(b.Lands));
        }

        // His pose for the blows on their way, turned to the one he swings.
        bool KnightStrokePose(KnightMotion m, ref int sector, ref KnightPose pose, ref int frame)
        {
            // Facing well away from where the next one goes, with time to spare: he turns on his feet first, then hauls
            // the hammer up in what is left (the blow itself is never late).
            float now = Time.time;
            var next = _knightStrokes.Find(s => s.Lands > now);
            if (next != null && !next.Leaps && !((KnightPose)m.Pose is KnightPose.Raise or KnightPose.Wind or KnightPose.Haul) && next.Lands - now > KnightTurnTime
                && !_knightStrokes.Exists(s => s.Lands <= now && s.Lands > now - 0.8f)
                && ViewsApart(m.Shown, next.Way.Length > 0.3f ? SectorOf(next.Way) : sector) >= 2) m.Free = now + 0.02f;
            if (!KnightArt.StrokeFrame(_knightStrokes, now, m.Free, out var struck, out int at, out var stroke)) return false;
            // The next one called off with the hammer already on its way up: it does not go back into the floor.
            if (m.Stroke != null && m.Stroke.Lands > stroke.Lands + 0.01f) return false;
            m.Stroke = stroke;
            (pose, frame) = (struck, at);
            if (stroke.Lands <= now) m.StruckAt = now;
            // In a row of blows one at his own feet comes down the way he already stands, wherever his mark has gone.
            if (stroke.Way.Length > 0.3f) sector = SectorOf(stroke.Way);
            else if (_knightStrokes.Exists(s => s.Lands <= now) && m.Struck >= 0) sector = m.Struck;
            m.Struck = sector;
            return true;
        }

        // Where one of his beats lands. A beat of many marks (a star of splits) is heard and felt once.
        bool KnightBeatLanded(HazardState hazard, BossBeat beat)
        {
            // His blue blow lights the splits cold, all the others red.
            bool cold = BlowOf(hazard).Attack == "azure";
            var glow = cold ? FxRamp.Cold : FxRamp.Blood;
            var gap = cold ? KnightArt.StoneGap.Cold : KnightArt.StoneGap.Red;
            var at = At3(hazard.Position);
            var along = At3(hazard.Direction);
            bool once = KyleOnce(_knightStruck, hazard.Cause * 256 + hazard.Beat, 0.2f);
            if (once) KnightSwings++;
            var c = new BossContext { Ramp = glow, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu, Width = hazard.Shape == HazardShape.Cone ? hazard.Width : hazard.Width * Ppu };
            string attack = BlowOf(hazard).Attack;
            c.Count = attack switch { "shockwave" => BossEffects.KnightWaveLook, "azure" => BossEffects.KnightTideLook, "crimson" => BossEffects.KnightIronLook, "fissure" => BossEffects.KnightSplitLook, "rubble" => BossEffects.KnightRoofLook, _ => BossEffects.KnightPlainLook };
            string id = beat.Id;
            bool Named(string name) => id.StartsWith(name, System.StringComparison.Ordinal);
            // Burnt faintly in iron grey: what the eye should follow is the stones and the red in the splits.
            void Lands(FxRamp ramp = FxRamp.Smoke, float strength = 0.45f) => BlastLanded(hazard, ramp, sparks: false, chunks: false, light: false, wave: false, strength: strength);
            void Jolt(float stop, float shake)
            {
                if (!once) return;
                if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, stop);
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, shake);
            }
            if (KnightUltimateLanded(hazard, beat, once, c)) return true;
            if (Named("crack"))
            {
                // The hammer's own hole once; from it each split runs off, jagged from end to end, red showing in it.
                Lands();
                if (once)
                {
                    // One hole, however many splits he strikes out of it: dust at every one would hide him the whole while.
                    if (KyleOnce(_knightStruck, ~(hazard.Cause * 256 + hazard.Beat), 4)) HammerIn(at, along, 1.1f);
                    else Jolt(0.04f, 0.3f);
                    Hear(Sound.KnightCrack, at);
                }
                if (c.Count == BossEffects.KnightPlainLook) for (float d = 1; d < hazard.Size - 1; d += 3.2f) Chips(at + along * d, Vector3.up, FxRamp.Smoke, 1, 12, 120);
                AddBossFx(BossFx.KnightRide, at, c);
                if (c.Count == BossEffects.KnightWaveLook) RaiseHeave(hazard, gap, 0.16f);
                if (c.Count == BossEffects.KnightSplitLook) CarpetShifts(at, along, hazard.Size);
                Splinter(at, along, hazard.Size);
                return true;
            }
            if (Named("ride"))
            {
                Lands(glow, 0.35f);
                AddBossFx(BossFx.KnightRide, at, c);
                Jolt(0.06f, 0.35f);
                if (once) Hear(Sound.KnightCrack, at, 0.8f);
                return true;
            }
            if (Named("red"))
            {
                Lands(glow, 0.5f);
                AddBossFx(BossFx.KnightDraw, at, c);
                Jolt(0.07f, 0.4f);
                if (once) Hear(Sound.KnightFault, at, 0.8f);
                return true;
            }
            if (Named("fault"))
            {
                Lands(glow, 0.55f);
                AddBossFx(BossFx.KnightFault, at, c);
                RaiseLips(hazard, gap, 0.16f);
                KnightFaults++;
                Jolt(0.13f, 0.6f);
                if (once) Hear(Sound.KnightFault, at);
                return true;
            }
            if (Named("topple"))
            {
                // It comes down flat along the lane and breaks up as it lies.
                Lands();
                _slabsFell.Add((at, Time.time));
                AddBossFx(BossFx.KnightTopple, at, c);
                RaiseRow(hazard, 4, KnightArt.StoneGap.Dark, 0.14f, 0.55f);
                KnightSlabs++;
                Jolt(0.12f, 0.6f);
                if (once) Hear(Sound.Boom, at, 0.8f);
                return true;
            }
            if (hazard.Shape == HazardShape.Line)
            {
                // Flagstones up out of the floor: along a split one after another, or each square its own block.
                bool wave = Named("wave");
                Lands(cold ? FxRamp.Cold : FxRamp.Smoke, cold ? 0.4f : 0.45f);
                c.Ramp = cold ? FxRamp.Cold : wave ? glow : FxRamp.Smoke;
                AddBossFx(BossFx.KnightSlab, at, c);
                bool fell = Named("stone");
                if (!Named("stand")) RaiseRow(hazard, wave ? 20 : 16, fell ? KnightArt.StoneGap.Dark : gap, fell ? 0 : 0.16f, fell: fell);
                KnightSlabs++;
                Jolt(0.08f, 0.42f);
                if (once) Hear(Sound.KnightSlab, at + along * hazard.Size * 0.3f);
                return true;
            }
            switch (id)
            {
                case "cut":
                case "back":
                    Lands(strength: 0.3f);
                    AddBossFx(BossFx.KnightReap, at, c);
                    Jolt(0.09f, 0.35f);
                    if (once) Hear(Sound.Thump, at, 1);
                    return true;
                default:
                    // The hammer into the floor at his feet: all of the mark breaks, and a ring of stones jumps round it.
                    Lands(id == "core" ? glow : FxRamp.Smoke, 0.5f);
                    if (once) HammerIn(at, Vector3.down, 1.5f);
                    if (hazard.Shape != HazardShape.Circle) return true;
                    AddBossFx(BossFx.KnightPound, at, c);
                    _knightRims.Add((hazard, Time.time));
                    RaiseRing(hazard, id == "core" ? gap : KnightArt.StoneGap.Dark);
                    return true;
            }
        }

        // The gold woven in his carpet no longer meets across a split: a piece of the pattern each side of it, one pushed
        // on and one held back, and the dark of the gap between.
        void CarpetShifts(Vector3 from, Vector3 along, float length)
        {
            float px = 1f / Sprites.PixelsPerUnit;
            var across = new Vector3(-along.y, along.x, 0);
            for (float d = 0.5f; d < length; d += 0.55f)
            {
                var at = from + along * d;
                int x = Mathf.FloorToInt(at.x), y = Mathf.FloorToInt(at.y);
                if (!_client.Map.InBounds(x, y) || _client.Map[x, y] != TileType.ArenaCarpet) continue;
                for (int side = -1; side <= 1; side++)
                {
                    var color = side == 0 ? CrackColor : new Color(0.84f, 0.62f, 0.24f);
                    var piece = Renderer(_root.transform, "Carpet", Shapes.Square, color);
                    piece.transform.localPosition = at + across * (4 * px * side) + along * (3 * px * side);
                    piece.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg + 38 * side);
                    piece.transform.localScale = side == 0 ? new Vector3(0.55f + px, 2 * px, 1) : new Vector3(5 * px, 2 * px, 1);
                    piece.sortingOrder = 32;
                    _bits.Add(new Bit { Renderer = piece, Velocity = Vector3.zero, Color = color, Life = 2.6f, Drag = 0, LateFade = true });
                }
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
