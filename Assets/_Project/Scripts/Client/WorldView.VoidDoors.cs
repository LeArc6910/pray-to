using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The void lord's paired doors on the screen (Docs/BossRemake.md 4): a pair told from the other by its colour and
    // its studs, the door he sends into burning and its pair stirring before it lets the thing out, a gesture of his for
    // each beat, and what comes of it at the doors. The rules are World.VoidLord.cs. ----
    sealed partial class WorldView
    {
        const string VoidLordId = "void_lord";
        // Marks of one gesture come within this long of each other.
        const float VoidOneBeat = 0.25f;

        readonly List<VoidStroke> _voidStrokes = new List<VoidStroke>();
        readonly HashSet<int> _voidSeen = new HashSet<int>();
        readonly Dictionary<int, float> _voidStruck = new Dictionary<int, float>();
        readonly List<int> _voidDoors = new List<int>();
        readonly HashSet<int> _voidLit = new HashSet<int>();

        // For the playtests: gestures made on a beat, things sent into a door, let out of one, and doors gone elsewhere.
        public int VoidGestures { get; private set; }
        public int VoidSwallows { get; private set; }
        public int VoidSpills { get; private set; }
        public int VoidShifts { get; private set; }

        // The doors in the order they pair (two by two), before any is drawn.
        void PairVoidDoors()
        {
            _voidDoors.Clear();
            _voidLit.Clear();
            foreach (var prop in _client.Props())
            {
                if (prop.Kind != PropKind.Gate) continue;
                _voidDoors.Add(prop.Id);
                if (prop.Lit) _voidLit.Add(prop.Id);
            }
            _voidDoors.Sort();
        }

        void DrawVoidDoor(PropState door, SpriteRenderer sprite, Vec2 was)
        {
            int place = Mathf.Max(0, _voidDoors.IndexOf(door.Id)), other = place ^ 1, pair = place / 2 % 2;
            bool stirs = other < _voidDoors.Count && _voidLit.Contains(_voidDoors[other]);
            int turn = Mathf.FloorToInt(Time.time * (stirs || door.Lit ? 16 : 6) + place) % VoidLordArt.DoorFrames;
            bool lit = door.Lit || stirs && Mathf.FloorToInt(Time.time * 12) % 2 == 0;
            sprite.sprite = Sprites.Get($"voidlord/door/{turn}/{pair}/{lit}", () => VoidLordArt.Door(turn, pair, lit), new Vector2(0.5f, VoidLordArt.DoorPivot));
            var ramp = pair == 0 ? FxRamp.Violet : FxRamp.Cold;
            if (Vec2.Distance(was, door.Position) > 0.5f)
            {
                AddBossFx(BossFx.VoidShift, At3(was), new BossContext { Ramp = ramp, Seed = door.Id });
                AddBossFx(BossFx.VoidShift, At3(door.Position), new BossContext { Ramp = ramp, Seed = door.Id, Big = true });
                VoidShifts++;
                if (KyleOnce(_voidStruck, -1, 0.3f)) Hear(Sound.VoidDoorShift, At3(door.Position), 0.8f);
            }
            // Drawn in at the one that burns, spat out at the one that stirs.
            if ((door.Lit || stirs) && KyleOnce(_voidStruck, -2 - place, 0.07f))
            {
                var round = (Vector3)(Random.insideUnitCircle.normalized * 1.6f);
                var middle = At3(door.Position) + new Vector3(0, 1.3f, 0);
                if (door.Lit) Chips(middle + round, -round, ramp, 1, 24, 15);
                else Chips(middle + round * 0.4f, round, ramp, 1, 24, 30);
            }
        }

        // The marks on the floor made into gestures to come. Ones called off (he was thrown off balance) are dropped.
        void TrackVoidStrokes()
        {
            float now = Time.time;
            _voidSeen.Clear();
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                var (boss, attack) = BlowOf(hazard);
                if (boss != VoidLordId || !(BeatOf(hazard) is BossBeat beat) || VoidLordArt.RunsOn(attack, beat.Id)) continue;
                _voidSeen.Add(hazard.Cause * 256 + hazard.Beat);
                float lands = now + (1 - view.Progress) * hazard.Duration / World.TicksPerSecond;
                if (_voidStrokes.Any(s => s.Cause == hazard.Cause && Mathf.Abs(s.Lands - lands) < VoidOneBeat)) continue;
                var blow = VoidLordArt.BlowOfBeat(attack, beat.Id);
                string way = VoidLordArt.WayOf(beat.Id);
                // A hoop goes on rolling from the one gesture that sent it.
                if (way == "hoop" && _voidStrokes.Any(s => s.Cause == hazard.Cause && s.Beat == hazard.Beat)) continue;
                bool aimed = way == "in" || way == "close";
                _voidStrokes.Add(new VoidStroke(hazard.Cause, hazard.Beat, now, lands, blow, aimed ? hazard.Direction : Vec2.Zero));
            }
            _voidStrokes.RemoveAll(s => now > s.Lands + 1.2f || s.Lands > now + 0.1f && !_voidSeen.Contains(s.Cause * 256 + s.Beat));
            _voidStrokes.Sort((a, b) => a.Lands.CompareTo(b.Lands));
        }

        // His pose for the gestures on their way, turned to the door he sends into.
        bool VoidStrokePose(ref int sector, ref VoidLordPose pose, ref int frame)
        {
            if (!VoidLordArt.StrokeFrame(_voidStrokes, Time.time, out var struck, out int at, out var stroke)) return false;
            (pose, frame) = (struck, at);
            if (stroke.Way.Length > 0.3f) sector = SectorOf(stroke.Way);
            return true;
        }

        // Where one of his beats lands. A beat of many marks (from every door) is heard and felt once.
        bool VoidLordBeatLanded(HazardState hazard, BossBeat beat)
        {
            var at = At3(hazard.Position);
            bool once = KyleOnce(_voidStruck, hazard.Cause * 256 + hazard.Beat, 0.2f);
            string way = VoidLordArt.WayOf(beat.Id);
            if (once && way != "out" && way != "hoop") VoidGestures++;
            // Violet what goes in at a door, ice what comes out of one.
            var side = way == "in" || way == "drink" || way == "core" ? FxRamp.Violet : FxRamp.Cold;
            var c = new BossContext { Ramp = side, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu, Width = hazard.Width * Ppu, Seed = hazard.Id };
            void Jolt(float stop, float shake)
            {
                if (!once) return;
                if (stop > 0 && Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, stop);
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, shake);
            }
            // What a door drinks is the whole altar: burnt as faint as a finisher's, so it does not wash the screen out.
            BlastLanded(hazard, side, sparks: false, chunks: false, light: false, wave: false, strength: way == "drink" ? FinisherBlastStrength : 1);
            switch (way)
            {
                case "in":
                    AddBossFx(BossFx.VoidSwallow, at, c);
                    VoidSwallows++;
                    Jolt(0, 0.12f);
                    if (once) Hear(Sound.VoidDoorIn, at + At3(hazard.Direction) * hazard.Size);
                    return true;
                case "drink":
                    c.Inner = hazard.Width * Ppu;
                    AddBossFx(BossFx.VoidDrink, at, c);
                    VoidSwallows++;
                    Jolt(0.05f, 0.35f);
                    if (once)
                    {
                        Hear(Sound.VoidDoorIn, at);
                        Hear(Sound.Nova, at, 0.8f);
                    }
                    return true;
                case "hoop":
                    AddBossFx(BossFx.VoidHoop, at, c);
                    VoidSpills++;
                    Jolt(0, 0.16f);
                    if (once) Hear(Sound.VoidDoorRoad, at, 0.6f);
                    return true;
                case "road":
                    AddBossFx(BossFx.VoidRoad, at, c);
                    Jolt(0.06f, 0.35f);
                    if (once) Hear(Sound.VoidDoorRoad, at + At3(hazard.Direction) * hazard.Size * 0.5f);
                    return true;
                case "close":
                    c.Width = hazard.Width;
                    AddBossFx(BossFx.VoidClaw, at, c);
                    Jolt(0.07f, 0.25f);
                    if (once)
                    {
                        Hear(Sound.Ice, at, 0.8f);
                        Hear(Sound.Heavy, at, 0.6f);
                    }
                    return true;
            }
            switch (hazard.Shape)
            {
                case HazardShape.Cone:
                case HazardShape.Line:
                    // Out of a door over the floor in front of it.
                    c.Big = hazard.Shape == HazardShape.Line;
                    if (!c.Big) c.Width = hazard.Width;
                    AddBossFx(BossFx.VoidSpill, at, c);
                    VoidSpills++;
                    Jolt(0.07f, 0.4f);
                    if (once) Hear(Sound.VoidDoorOut, at);
                    return true;
                case HazardShape.Ring:
                    c.Inner = hazard.Width * Ppu;
                    AddBossFx(BossFx.Horizon, at, c);
                    Jolt(0.05f, 0.35f);
                    if (once) Hear(Sound.Nova, at, 0.9f);
                    return true;
                default:
                    // Drawn into a point and thrown back out, at a door or at his own feet.
                    c.Big = way == "core";
                    AddBossFx(way == "all" ? BossFx.Comet : BossFx.Singularity, at, c);
                    Jolt(0.05f, c.Big ? 0.4f : 0.3f);
                    if (once) Hear(way == "all" ? Sound.Shatter : Sound.Nova, at, 0.9f);
                    return true;
            }
        }
    }
}
