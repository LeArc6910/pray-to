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
        // Doors a half of the room is to be struck from; with any there, no other stirs (the pairs may be crossed by then).
        readonly HashSet<int> _voidStirs = new HashSet<int>();
        // How far before the edge of such a half its door stands (World.VoidLord.cs Behind).
        const float VoidBehind = 1.3f;

        // For the playtests: gestures made on a beat, things sent into a door, let out of one, and doors gone elsewhere.
        public int VoidGestures { get; private set; }
        public int VoidSwallows { get; private set; }
        public int VoidSpills { get; private set; }
        public int VoidShifts { get; private set; }

        // How near a door he stands for it to be the one he leans out of (World.VoidLord.cs sets him half a tile before it).
        const float VoidHisDoor = 0.9f;
        // Faster than this and he is not walking but gone in at one door and out of another.
        const float VoidSlipSpeed = 18;
        // Where he stands, when he does; whether he is between two doors.
        Vec2? _voidLordAt;
        bool _voidLordSlips;
        // The door he has just gone in at, and until when some of him is still to be seen there.
        Vec2 _voidLordLeft;
        float _voidLordLeaves = -1;

        bool HisDoor(Vec2 door) => _voidLordAt is { } at && Vec2.Distance(at, door) < VoidHisDoor;

        // Which side of a door a beat is on.
        static FxRamp VoidSide(BossBeat beat) => VoidLordArt.WayOf(beat.Id) switch
        {
            "in" or "drink" or "well" or "trail" or "fold" or "road" => FxRamp.Violet,
            _ => FxRamp.Cold,
        };

        // He goes in where he was and comes out where he is: nothing of him is seen on the way between. True while he
        // leans out of a door.
        bool VoidLordSlip(Body body, LordMotion m, bool stands)
        {
            float gone = Vector3.Distance(body.Position, body.LastPosition), speed = Time.deltaTime > 0 ? gone / Time.deltaTime : 0;
            bool slips = stands && _voidLordAt.HasValue && speed > VoidSlipSpeed;
            if (slips && !_voidLordSlips)
            {
                AddBossFx(BossFx.VoidShift, body.LastPosition, new BossContext { Ramp = FxRamp.Violet, Seed = body.GetHashCode() & 0xFFFF });
                Hear(Sound.VoidDoorIn, body.LastPosition, 0.8f);
                LordGoesIn(body, m);
                (_voidLordLeft, _voidLordLeaves) = (new Vec2(body.LastPosition.x, body.LastPosition.y), Time.time + VoidLordArt.DepthSteps * LordGoes);
            }
            if (!slips && _voidLordSlips)
            {
                AddBossFx(BossFx.VoidShift, body.Position, new BossContext { Ramp = FxRamp.Cold, Seed = body.GetHashCode() & 0xFFFF, Big = true });
                Hear(Sound.VoidDoorOut, body.Position, 0.7f);
                m.Came = true;
            }
            _voidLordSlips = slips;
            _voidLordAt = stands ? new Vec2(body.Position.x, body.Position.y) : (Vec2?)null;
            if (slips) body.Shape.color = Color.clear;
            return stands && _client.Props().Any(p => p.Kind == PropKind.Gate && HisDoor(p.Position));
        }

        // His stars leave a door just before their marks land, from the nearest one that is not right beside the mark.
        void VoidStarsOut()
        {
            var marks = _client.Hazards();
            _starsFalling.RemoveWhere(id => marks.All(h => h.State.Id != id));
            foreach (var mark in marks)
            {
                var hazard = mark.State;
                if (_starsFalling.Contains(hazard.Id) || BlowOf(hazard) != (VoidLordId, "star_fall") || BeatOf(hazard) == null) continue;
                if ((1 - mark.Progress) * hazard.Duration / World.TicksPerSecond > BossEffects.VoidStarSeconds) continue;
                _starsFalling.Add(hazard.Id);
                var to = hazard.Position + hazard.Direction * (hazard.Size / 2);
                var doors = _client.Props().Where(p => p.Kind == PropKind.Gate).Select(p => p.Position - to).OrderBy(d => d.Length).ToList();
                if (doors.Count == 0) continue;
                var from = doors.FirstOrDefault(d => d.Length > 3);
                if (from.Length < 0.1f) from = doors[doors.Count - 1];
                AddBossFx(BossFx.VoidStar, At3(to), new BossContext { Ramp = FxRamp.Cold, Dir = from.Angle * Mathf.Rad2Deg, Inner = from.Length * Ppu });
            }
        }

        // Just before a beam comes out of a gap, the gap opening; just before he goes through himself from a door to its pair,
        // the one folding him in and the other letting him out.
        readonly HashSet<int> _voidOpened = new HashSet<int>();

        void VoidOpens()
        {
            var marks = _client.Hazards();
            _voidOpened.RemoveWhere(id => marks.All(h => h.State.Id != id));
            foreach (var mark in marks)
            {
                var hazard = mark.State;
                if (_voidOpened.Contains(hazard.Id) || hazard.Shape != HazardShape.Line || BlowOf(hazard).Boss != VoidLordId || BeatOf(hazard) is not BossBeat beat) continue;
                string attack = BlowOf(hazard).Attack, way = VoidLordArt.WayOf(beat.Id);
                bool gap = attack == "beam" && way != "in", pass = attack == "blink" && way == "road";
                if (!gap && !pass || (1 - mark.Progress) * hazard.Duration / World.TicksPerSecond > (gap ? BossEffects.VoidGapSeconds : BossEffects.VoidPassSeconds)) continue;
                _voidOpened.Add(hazard.Id);
                AddBossFx(gap ? BossFx.VoidGap : BossFx.VoidPass, At3(hazard.Position), new BossContext { Ramp = FxRamp.Cold, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = (gap ? hazard.Width : hazard.Size) * Ppu, Seed = hazard.Id });
            }
        }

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
            _voidStirs.Clear();
            foreach (var view in _client.Hazards())
                if (IsVoidHalf(view.State) && VoidDoorOf(view.State) is PropState door) _voidStirs.Add(door.Id);
        }

        bool IsVoidHalf(HazardState hazard) => BlowOf(hazard).Boss == VoidLordId && BeatOf(hazard) is BossBeat beat && VoidLordArt.WayOf(beat.Id) == "half";

        // The door a half of the room is struck from.
        PropState? VoidDoorOf(HazardState half)
        {
            var at = half.Position + half.Direction * VoidBehind;
            PropState? near = null;
            foreach (var prop in _client.Props())
                if (prop.Kind == PropKind.Gate && Vec2.Distance(prop.Position, at) < (near is PropState one ? Vec2.Distance(one.Position, at) : 2)) near = prop;
            return near;
        }

        void DrawVoidDoor(PropState door, SpriteRenderer sprite, Vec2 was)
        {
            int place = Mathf.Max(0, _voidDoors.IndexOf(door.Id)), other = place ^ 1, pair = place / 2 % 2;
            bool stirs = _voidStirs.Count > 0 ? _voidStirs.Contains(door.Id) : other < _voidDoors.Count && _voidLit.Contains(_voidDoors[other]);
            // His own door, tall enough to lean out of: the one he stands before.
            bool stands = HisDoor(door.Position), his = stands || Time.time < _voidLordLeaves && Vec2.Distance(_voidLordLeft, door.Position) < VoidHisDoor;
            int side = door.Lit ? VoidLordArt.DoorDrinks : stirs ? VoidLordArt.DoorSpills : VoidLordArt.DoorRests;
            int turn = Mathf.FloorToInt(Time.time * (side != VoidLordArt.DoorRests ? 12 : 5) + place) % VoidLordArt.DoorFrames;
            sprite.sprite = Sprites.Get($"voidlord/door/{turn}/{pair}/{side}/{his}", () => VoidLordArt.Door(turn, pair, side, his), new Vector2(0.5f, VoidLordArt.DoorPivot(his)));
            // Behind him while he leans out of it.
            float foot = door.Position.Y - door.Radius * 0.5f;
            sprite.sortingOrder = FootOrder(stands && _voidLordAt is { } lord ? Mathf.Max(foot, lord.Y + 0.4f) : his ? Mathf.Max(foot, _voidLordLeft.Y + 0.4f) : foot);
            var ramp = door.Lit ? FxRamp.Violet : FxRamp.Cold;
            if (Vec2.Distance(was, door.Position) > 0.5f)
            {
                AddBossFx(BossFx.VoidShift, At3(was), new BossContext { Ramp = FxRamp.Violet, Seed = door.Id });
                AddBossFx(BossFx.VoidShift, At3(door.Position), new BossContext { Ramp = FxRamp.Cold, Seed = door.Id, Big = true });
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
        // Of marks that land together he turns to the one nearest the way he looks (faces).
        void TrackVoidStrokes(Vec2 faces)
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
                var blow = VoidLordArt.BlowOfBeat(attack, beat.Id);
                string way = VoidLordArt.WayOf(beat.Id);
                bool aimed = way == "in" || way == "drink" || way == "well" || way == "fold";
                int same = _voidStrokes.FindIndex(s => s.Cause == hazard.Cause && Mathf.Abs(s.Lands - lands) < VoidOneBeat);
                if (same >= 0)
                {
                    var one = _voidStrokes[same];
                    if (aimed && one.Shown == now && one.Beat == hazard.Beat && one.Way.Length > 0.3f && Vec2.Dot(hazard.Direction, faces) > Vec2.Dot(one.Way, faces) + 0.01f)
                        _voidStrokes[same] = new VoidStroke(one.Cause, one.Beat, one.Shown, one.Lands, one.Blow, hazard.Direction);
                    continue;
                }
                // A hoop goes on rolling from the one gesture that sent it.
                if (way == "hoop" && _voidStrokes.Any(s => s.Cause == hazard.Cause && s.Beat == hazard.Beat)) continue;
                _voidStrokes.Add(new VoidStroke(hazard.Cause, hazard.Beat, now, lands, blow, aimed ? hazard.Direction : Vec2.Zero));
            }
            _voidStrokes.RemoveAll(s => now > s.Lands + 1.2f || s.Lands > now + 0.1f && !_voidSeen.Contains(s.Cause * 256 + s.Beat));
            _voidStrokes.Sort((a, b) => a.Lands.CompareTo(b.Lands));
        }

        // His pose for the gestures on their way, turned to the door he sends into.
        bool VoidStrokePose(LordMotion m, ref int sector, ref VoidLordPose pose, ref int frame)
        {
            if (!VoidLordArt.StrokeFrame(_voidStrokes, Time.time, out var struck, out int at, out var stroke)) return false;
            (pose, frame) = (struck, at);
            m.Left = Mathf.Max(0, stroke.Lands - Time.time);
            if (VoidLordArt.WindsUp(struck)) m.Pace = m.Left / Mathf.Max(1, VoidLordArt.FramesOf(struck) - at + VoidLordArt.StrikeFrame(stroke.Blow) * 0.5f);
            // Come out of another door with it, he faces the way that one does.
            bool through = Time.time >= stroke.Lands && (m.Came || m.CameAt > stroke.Lands - 0.1f);
            if (stroke.Way.Length > 0.3f && !through) sector = SectorOf(stroke.Way);
            return true;
        }

        // Where one of his beats lands. A beat of many marks (from every door) is heard and felt once.
        bool VoidLordBeatLanded(HazardState hazard, BossBeat beat)
        {
            var at = At3(hazard.Position);
            bool once = KyleOnce(_voidStruck, hazard.Cause * 256 + hazard.Beat, 0.2f);
            string way = VoidLordArt.WayOf(beat.Id);
            if (once && !VoidLordArt.RunsOn(BlowOf(hazard).Attack, beat.Id) && way != "hoop") VoidGestures++;
            var side = VoidSide(beat);
            var c = new BossContext { Ramp = side, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu, Width = hazard.Width * Ppu, Seed = hazard.Id };
            void Jolt(float stop, float shake)
            {
                if (!once) return;
                if (stop > 0 && Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, stop);
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, shake);
            }
            // What a door drinks is the whole altar: burnt as faint as a finisher's, so it does not wash the screen out.
            // A half of the room or a well is all of it: faint, for its own picture shows it going (WorldView.VoidLord.Ultimates.cs).
            BlastLanded(hazard, side, sparks: false, chunks: false, light: false, wave: false, strength: way == "drink" ? FinisherBlastStrength : BlowOf(hazard).Attack == "rewind" ? 0.6f : 1);
            if (way == "half" || way == "well") _blasts[_blasts.Count - 1].Strength = 0.16f;
            else if (SceneOf(hazard) is UltimateScene scene && scene.Last(beat)) _blasts[_blasts.Count - 1].Strength = 0.4f;
            if (BlowOf(hazard).Attack == "star_fall")
            {
                // A star out of a door comes down on the middle of it.
                AddBossFx(BossFx.VoidStarBreak, at + At3(hazard.Direction) * (hazard.Size / 2), c);
                VoidSpills++;
                Jolt(0.03f, 0.22f);
                if (once) Hear(Sound.Shatter, at, 0.8f);
                return true;
            }
            switch (way)
            {
                case "fold":
                    AddBossFx(BossFx.VoidFold, at, c);
                    VoidSwallows++;
                    Jolt(0.03f, 0.25f);
                    if (once) Hear(Sound.VoidDoorIn, at);
                    return true;
                case "trail":
                case "retrace":
                    // Their steps drawn in, and given back.
                    c.Big = way == "retrace";
                    AddBossFx(BossFx.VoidSteps, at, c);
                    if (c.Big) VoidSpills++;
                    else VoidSwallows++;
                    Jolt(0, c.Big ? 0.22f : 0.08f);
                    if (once) Hear(c.Big ? Sound.VoidDoorRoad : Sound.VoidDoorIn, at, 0.7f);
                    return true;
                case "in":
                    AddBossFx(BossFx.VoidSwallow, at, c);
                    VoidSwallows++;
                    Jolt(0, 0.12f);
                    if (once) Hear(Sound.VoidDoorIn, at + At3(hazard.Direction) * hazard.Size);
                    return true;
                case "half":
                    // From no door: where they hid last, or what opens off the altar. The slabs that fall are the other's.
                    if (!VoidDoorOf(hazard).HasValue)
                    {
                        Cracks(at + At3(hazard.Direction) * 3.5f, 3.5f, 7);
                        return true;
                    }
                    (SceneOf(hazard) as VoidCollapse)?.Falls(hazard, beat);
                    VoidSwallows++;
                    Jolt(0.05f, beat.Id == "half4" ? 0.45f : 0.32f);
                    if (once)
                    {
                        Hear(Sound.VoidDoorOut, at);
                        Hear(Sound.VoidDoorShift, at, 0.9f);
                    }
                    return true;
                case "well":
                    if (!once) return true;
                    (SceneOf(hazard) as VoidHoles)?.Swallows();
                    VoidSwallows++;
                    Jolt(0.05f, 0.4f);
                    Hear(Sound.VoidDoorIn, at);
                    Hear(Sound.Nova, at, 0.8f);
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
                    c.Plain = BlowOf(hazard).Attack == "blink";
                    AddBossFx(BossFx.VoidRoad, at, c);
                    Jolt(0.06f, 0.35f);
                    if (once) Hear(Sound.VoidDoorRoad, at + At3(hazard.Direction) * hazard.Size * 0.5f);
                    return true;
            }
            if (BlowOf(hazard).Attack == "rewind")
            {
                // All of it given back to his hand, three times over.
                c.Width = hazard.Width;
                AddBossFx(BossFx.VoidReturn, at, c);
                VoidSpills++;
                Jolt(0.07f, 0.4f);
                if (once) Hear(Sound.VoidDoorOut, at);
                return true;
            }
            if (BlowOf(hazard).Attack == "gravity_share" && way == "all")
            {
                // Both sides of the floor go over onto the line down its middle, as they did at the doors.
                c.Big = true;
                AddBossFx(BossFx.VoidFold, at, c);
                VoidSpills++;
                Jolt(0.07f, 0.4f);
                if (once) Hear(Sound.VoidDoorOut, at);
                return true;
            }
            // Out of a door over the floor in front of it.
            c.Weak = BlowOf(hazard).Attack == "grasp";
            c.Big = hazard.Shape == HazardShape.Line;
            if (!c.Big) c.Width = hazard.Width;
            AddBossFx(BossFx.VoidSpill, at, c);
            // The hand he put in at the one comes out of the other.
            if (BlowOf(hazard).Attack == "grasp") AddBossFx(BossFx.VoidClaw, at, c);
            VoidSpills++;
            Jolt(0.07f, 0.4f);
            if (once) Hear(Sound.VoidDoorOut, at);
            return true;
        }
    }
}
