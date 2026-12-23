using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The light and the stuck feathers (EB10 rework, Docs/BossRework.md 4.7절), for any boss whose beats start from its
    // feathers (BeatFrom.Feathers). One of its lamps burns at a time. Feathers stay where they fall and fly straight back
    // to the lamp that burns when their line is marked, so whoever sees the light knows the way they will go. The light
    // moves on by itself with each attack, and whoever strikes a lamp brings it there (or, striking the lit one, sends it
    // on). What a beat does with the feathers is in its name:
    //  - pin*: a feather sticks where it lands (a line's far end, a circle's middle, eight round a ring); white*: the same,
    //    some of them white: touched, a white one and those beside it fall still and their lines are gone;
    //  - dark*: a pin that moves the light on as it is marked;
    //  - back*: each stuck feather flies back; half*: every other one of them;
    //  - thread*: it cuts its way from feather to feather; star*: from lamp to lamp; land*: it comes down there;
    //  - judge*: it spares whoever stands in a feather's shade from the lamp that burns; the light goes round between them;
    //  - hop*: it flits beside its target first; cut4*, plume*: awakened only.
    public sealed partial class World
    {
        // As many as fit on the wire beside a finisher's shots (HostConfig.MaxProjectilesPerSnapshot).
        public const int MostQuills = 12;
        const float QuillSeconds = 12, QuillInset = 0.8f;
        // How many stick round a ring, and how many of those are white.
        const int RingQuills = 8;
        // How many stick along a wing's cut, and how far out.
        const int CutQuills = 5;
        const float CutReach = 6.5f;
        public const int LoneWhiteAwakening = 6;
        const float WhiteTouch = 0.8f;
        // A feather's shade under the judgment, from it away from the lamp.
        public const float ShadeFrom = 0.6f, ShadeLong = 2.6f, ShadeWide = 1.7f;
        // The light struck to a lamp stays there this long before it moves by itself, and a lamp struck again sooner than
        // this does nothing.
        public const float LampHold = 5, LampRest = 0.6f;
        // How far past what it flies or runs to a line reaches.
        const float PastLamp = 0.8f, PastQuill = 1.4f;
        const float PlumeRide = 0.2f;
        // Feathers a blow on its folded wings leaves, at most.
        const int GuardQuills = 5;

        public const int CueLight = 25;
        public const int CueStill = 24;

        internal static bool Plumes(BossDefinition boss) => boss.Attacks.Any(a => a.Beats.Any(b => b.From == BeatFrom.Feathers));

        static bool Is(BossBeat beat, string kind) => beat.Id.StartsWith(kind, StringComparison.Ordinal);

        static bool Pins(BossBeat beat) => Is(beat, "pin") || Is(beat, "white") || Is(beat, "dark");

        // Whether a beat comes yet, awakened as it is.
        static bool Awake(Boss boss, BossBeat beat) => !boss.Plumes
            || !(Is(beat, "cut4") && boss.Awakening < FourthCutAwakening) && !(Is(beat, "plume") && boss.Awakening < PlumeAwakening);

        // ---- The light ----

        // Its lamps in order round the ring.
        List<BossProp> LampsOf(Boss boss) => PropsOf(boss, PropKind.Lamp).Where(p => !p.Wakes).OrderBy(p => p.Id).ToList();

        // The lamp that burns, or null.
        public BossProp BurningLamp(Boss boss) => LampsOf(boss).FirstOrDefault(p => p.Lit);

        void LightLamp(Boss boss, List<BossProp> lamps, int index)
        {
            var lamp = lamps[(index % lamps.Count + lamps.Count) % lamps.Count];
            if (lamp.Lit && lamps.Count(l => l.Lit) == 1) return;
            foreach (var other in lamps) other.Lit = other == lamp;
            _events.Add(new SimEvent(SimEventType.Cue, boss.Id, amount: CueLight, position: lamp.Position));
        }

        void MoveLight(Boss boss, int by)
        {
            var lamps = LampsOf(boss);
            if (lamps.Count > 0) LightLamp(boss, lamps, Math.Max(0, lamps.FindIndex(l => l.Lit)) + by);
        }

        // A blow on a lamp of the fight (StrikeProp): the light comes to it, or goes on from it.
        void LampStruck(BossProp lamp)
        {
            if (lamp.Wakes || FindBoss(lamp.Owner) is not Boss boss || boss.IsDead || Tick < boss.LampReady) return;
            boss.LampReady = Tick + Ticks(LampRest);
            boss.LampHeld = Tick + Ticks(LampHold);
            var lamps = LampsOf(boss);
            LightLamp(boss, lamps, lamps.IndexOf(lamp) + (lamp.Lit ? boss.LampSide : 0));
        }

        // ---- An attack's feathers ----

        // As its beats are written out: the last attack's feathers are gone, and the light moves on.
        void ReadyPlumes(Boss boss, BossAttack attack, BeatScore score)
        {
            if (!boss.Plumes) return;
            ForgetQuills(boss);
            boss.LampSide = score.Side;
            boss.GuardPins = 0;
            if (Tick >= boss.LampHeld && attack.Beats.Any(b => b.From == BeatFrom.Lamps || b.Aim == BeatAim.Lamp || Is(b, "judge"))) MoveLight(boss, score.Side);
        }

        void ForgetQuills(Boss boss)
        {
            foreach (var quill in boss.Quills) _projectiles.Remove(quill.Shot);
            boss.Quills.Clear();
        }

        internal sealed class Quill
        {
            public Projectile Shot;
            public bool White;
            // Its line back is marked, or its boss has marked its way through it.
            public bool Called, Threaded;
            public Vec2 At => Shot.Position;
        }

        void Pin(Boss boss, Vec2 at, Vec2 way, bool white = false)
        {
            if (boss.Quills.Count >= MostQuills) return;
            at = boss.Arena.Keep(at, QuillInset);
            var shot = new Projectile(_nextId++, boss.Id, 0, at, way.Normalized * QuillCreep, FeatherRadius, 0, Ticks(QuillSeconds))
                { Look = white ? ShotLook.WhiteQuill : ShotLook.Quill, Stuck = true };
            _projectiles.Add(shot);
            boss.Quills.Add(new Quill { Shot = shot, White = white });
        }

        // Where a mark of its has landed (UpdateHazards): feathers stick, or the one it was for has flown.
        void PlumeUnder(Hazard hazard)
        {
            if (hazard.Pins == 0 && hazard.Draws == 0 || FindBoss(hazard.Source) is not Boss boss || boss.IsDead) return;
            if (hazard.Draws != 0)
            {
                var flown = boss.Quills.FirstOrDefault(q => q.Shot.Id == hazard.Draws);
                if (flown == null) return;
                _projectiles.Remove(flown.Shot);
                boss.Quills.Remove(flown);
                return;
            }
            bool white = hazard.Pins == 2;
            switch (hazard.Shape)
            {
                case HazardShape.Ring:
                    for (int i = 0; i < RingQuills; i++)
                    {
                        var way = Vec2.FromAngle(hazard.Direction.Angle + i * 2 * MathF.PI / RingQuills);
                        Pin(boss, hazard.Position + way * ((hazard.Size + hazard.Width) / 2), way, white && (i == 0 || i == RingQuills / 2 && boss.Awakening < LoneWhiteAwakening));
                    }
                    break;
                // Where a wing has cut, along its edge.
                case HazardShape.Cone:
                    for (int i = 0; i < CutQuills; i++)
                    {
                        var way = Vec2.FromAngle(hazard.Direction.Angle + (i - (CutQuills - 1) / 2f) * hazard.Width / CutQuills * MathF.PI / 180);
                        Pin(boss, hazard.Position + way * CutReach, way, white && i == CutQuills / 2);
                    }
                    break;
                case HazardShape.Line:
                    Pin(boss, hazard.Position + hazard.Direction * hazard.Size, hazard.Direction, white);
                    break;
                default:
                    Pin(boss, hazard.Position, hazard.Direction, white);
                    break;
            }
        }

        // Every tick of the fight: one lamp burns, it rides where it strikes, and a white feather touched falls still.
        void WorkPlumes(Boss boss, List<Player> fighters)
        {
            if (!boss.Plumes) return;
            var lamps = LampsOf(boss);
            if (lamps.Count > 0 && lamps.Count(l => l.Lit) != 1) LightLamp(boss, lamps, boss.Id % lamps.Count);
            Ride(boss);
            boss.Quills.RemoveAll(q => q.Shot.RemainingTicks <= 1);
            foreach (var white in boss.Quills.Where(q => q.White).ToList())
                if (fighters.Any(p => !p.IsDead && Vec2.Distance(p.Position, white.At) <= WhiteTouch)) Still(boss, white);
        }

        // It and the feather on each side of it lie still: they are gone, and the lines marked for them with them.
        void Still(Boss boss, Quill white)
        {
            int at = boss.Quills.IndexOf(white), count = boss.Quills.Count;
            if (at < 0) return;
            var gone = new HashSet<Quill> { white, boss.Quills[(at + 1) % count], boss.Quills[(at + count - 1) % count] };
            foreach (var quill in gone)
            {
                _hazards.RemoveAll(h => h.Draws == quill.Shot.Id && h.Source == boss.Id && h.ResolveTick > Tick);
                _projectiles.Remove(quill.Shot);
                boss.Quills.Remove(quill);
            }
            _events.Add(new SimEvent(SimEventType.Cue, boss.Id, amount: CueStill, position: white.At));
        }

        // ---- Beats from and to them (LayBeat) ----

        // Before a beat is placed: the light goes round, or it flits beside its target.
        void BeforePlume(Boss boss, BeatScore score, BossBeat beat, int run, List<Player> fighters)
        {
            if (!boss.Plumes) return;
            if (Is(beat, "dark")) MoveLight(boss, 2 * boss.LampSide);
            if (Is(beat, "judge") && score.Laid.Keys.Any(k => k.Item1.StartsWith("judge", StringComparison.Ordinal))) MoveLight(boss, 2 * boss.LampSide);
            if (Is(beat, "hop")) HopToFarthest(boss, fighters);
        }

        // The feathers a beat is laid from (BeatFrom.Feathers), each called only once.
        Vec2[] QuillSpots(Boss boss, BossBeat beat)
        {
            var free = boss.Quills.Where(q => !q.Called).ToList();
            if (Is(beat, "half")) free = free.Where((q, i) => i % 2 == 0).ToList();
            foreach (var quill in free) quill.Called = true;
            return free.Select(q => q.At).ToArray();
        }

        // From lamp to lamp as a six-pointed star is drawn, in steps from the one that burns: a triangle, then two sides of
        // the other.
        static readonly (int From, int To)[] StarWays = { (0, 2), (2, 4), (4, 0), (5, 3), (3, 1) };

        // The lamp a beat is laid from (BeatFrom.Lamps): the next round the ring each run, the burning one last.
        Vec2[] LampSpots(Boss boss, BossBeat beat, int run)
        {
            var lamps = LampsOf(boss);
            if (lamps.Count == 0) return Array.Empty<Vec2>();
            int step = Is(beat, "star") ? StarWays[run % StarWays.Length].From : run == beat.Again - 1 ? 0 : run + 1;
            return new[] { LampAt(boss, lamps, step) };
        }

        static Vec2 LampAt(Boss boss, List<BossProp> lamps, int step)
        {
            int at = Math.Max(0, lamps.FindIndex(l => l.Lit)) + step * boss.LampSide;
            return lamps[(at % lamps.Count + lamps.Count) % lamps.Count].Position;
        }

        // It cuts next to the farthest feather it has not been to.
        static Quill NextQuill(Boss boss, Vec2 from) => boss.Quills.Where(q => !q.Threaded).OrderByDescending(q => Vec2.Distance(q.At, from)).FirstOrDefault();

        // What a beat laid there is aimed at (BeatAim.Lamp, BeatAim.Feathers), or null when it is neither.
        Vec2? PlumeGoal(Boss boss, BeatScore score, BossBeat beat, int run)
        {
            if (beat.Aim == BeatAim.Feathers) return NextQuill(boss, score.End)?.At;
            if (beat.Aim != BeatAim.Lamp) return null;
            var lamps = LampsOf(boss);
            if (lamps.Count == 0) return null;
            return beat.From == BeatFrom.Lamps && Is(beat, "star") ? LampAt(boss, lamps, StarWays[run % StarWays.Length].To) : LampAt(boss, lamps, 0);
        }

        // As a beat of its is laid (LayBeat): what the mark will do to the feathers, and its body's way.
        void MarkPlume(Boss boss, BeatScore score, BossBeat beat, int run, Hazard hazard)
        {
            if (Pins(beat)) hazard.Pins = (byte)(Is(beat, "white") ? 2 : 1);
            if (beat.From == BeatFrom.Feathers) hazard.Draws = boss.Quills.FirstOrDefault(q => q.Called && Vec2.Distance(q.At, hazard.Position) < 0.05f)?.Shot.Id ?? 0;
            bool thread = Is(beat, "thread");
            if (thread || Is(beat, "star"))
            {
                var to = boss.Arena.Keep(hazard.Position + hazard.Direction * hazard.Size, boss.Definition.Radius);
                // To where the first of them starts it flits as the mark shows.
                if (boss.Rides.Count == 0 && Vec2.Distance(boss.Position, hazard.Position) > 0.5f) Rides(boss, boss.Position, hazard.Position, Tick, Tick + Ticks(PlumeRide));
                Rides(boss, hazard.Position, to, hazard.ResolveTick - Ticks(PlumeRide), hazard.ResolveTick);
                if (thread && NextQuill(boss, hazard.Position) is Quill met) met.Threaded = true;
                score.End = to;
            }
            else if (Is(beat, "land"))
            {
                var to = LandingFor(boss, hazard.Position + (boss.Home - hazard.Position).Normalized * 1.2f);
                Rides(boss, boss.Rides.Count > 0 ? boss.Rides[boss.Rides.Count - 1].To : boss.Position, to, hazard.ResolveTick - Ticks(PlumeRide), hazard.ResolveTick);
            }
            else if (Is(beat, "judge") && BurningLamp(boss) is BossProp lamp)
            {
                hazard.LightAt = lamp.Position;
                hazard.LampReach = ShadeWide;
                hazard.InShade = true;
                foreach (var quill in boss.Quills)
                    AddHazard(boss, hazard.Cause, HazardShape.Line, quill.At + ShadeWay(quill.At, lamp.Position) * ShadeFrom, ShadeWay(quill.At, lamp.Position), ShadeLong, ShadeWide, 0, hazard.ResolveTick).Safe = true;
            }
        }

        static void Rides(Boss boss, Vec2 from, Vec2 to, long starts, long lands) => boss.Rides.Add(new TwinRide { From = from, To = to, Starts = starts, Lands = lands });

        static Vec2 ShadeWay(Vec2 quill, Vec2 lamp)
        {
            var way = quill - lamp;
            return way.LengthSquared > 1e-4f ? way.Normalized : new Vec2(0, 1);
        }

        // Whether a feather shades someone there from the lamp a judgment is made by.
        bool InShade(Boss boss, Hazard judgment, Vec2 at)
        {
            foreach (var quill in boss.Quills)
            {
                var way = ShadeWay(quill.At, judgment.LightAt);
                var off = at - quill.At - way * ShadeFrom;
                float along = Vec2.Dot(off, way);
                if (along >= 0 && along <= ShadeLong && Math.Abs(way.X * off.Y - way.Y * off.X) <= ShadeWide / 2) return true;
            }
            return false;
        }

        // For the bots: the middle of the nearest shade.
        Vec2? ShadeFor(Boss boss, Hazard judgment, Vec2 at) => boss.Quills.Count == 0 ? (Vec2?)null
            : boss.Quills.Select(q => q.At + ShadeWay(q.At, judgment.LightAt) * (ShadeFrom + ShadeLong / 2)).OrderBy(p => Vec2.Distance(p, at)).First();

        // A blow on its folded wings leaves a feather in the ground before it, fanned out one after another.
        void PinParried(Boss boss)
        {
            if (boss.GuardPins >= GuardQuills) return;
            int k = boss.GuardPins++;
            float turn = (k % 2 == 0 ? 1 : -1) * ((k + 1) / 2) * 0.6f;
            var way = Vec2.FromAngle(boss.Facing.Angle + turn);
            Pin(boss, boss.Position + way * (3 + k % 3), way);
        }
    }
}
