using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // ---- The royal colossus, a clock (EB3, Docs/EndgameBosses.md 2.2; its own character, Docs/BossPersonality.md) ----
    //
    // It stands in the middle of its clock's face (ArenaKind.Clock) and never walks. Everything of it keeps one beat, the
    // same for its hands and for every blow (ClockBeat): its phases wind it up faster, nothing else changes it.
    //  - its arms are the clock's hands: two lines (three from its last phase) that stand on the face and jump on at each
    //    beat, rows of the attack sheet that are never chosen (weight 0). The minute hand always rests on a number. They
    //    are laid here whenever they are missing, taken up while a finisher is cast and laid again after it;
    //  - every TurnsToMeet beats its two long hands meet, each time an hour on from the last. The hour's bell is chosen just
    //    before and lands on the meeting; a fan bursts over them there;
    //  - its blows begin so that they land as the hands stop, and lie on the face's twelve numbers;
    //  - the hour says which of the twelve is spared: the hour's bell tolls the hour, and its last toll strikes all but that
    //    number and the one facing it (Tolls);
    //  - a number plate stood on holds its hand (World.BossSweep), and jams its cogs when one is about to roll over it;
    //  - winding back turns the hands, the ring and the order of its numbers the other way;
    //  - what it marks may stand still while time does (a beat named still or stray): all of it is shown at once with its
    //    number and let go one after another;
    //  - in its last phase its heart is bare: it takes half as much again, and unless hurt enough in a while it rages, its
    //    hands the faster for it.
    public sealed partial class World
    {
        public const string HourBell = "hour_bell";
        public const string CogShot = "cog_shot";
        const string WindBack = "wind_back";
        // The hour's bell's last toll (boss_beats.csv).
        const string HourBeat = "hour";
        static readonly string[] HandRows = { "hour_hand", "minute_hand", "second_hand" };
        // How far each hand jumps at a beat, in degrees. The minute hand gains on the hour hand so that it catches it up
        // after TurnsToMeet beats, when both have come an hour past where they last met.
        static readonly float[] HandSteps = { 15.6f, 30, 60 };
        public const int TurnsToMeet = 25;
        // How many beats after they are laid they first meet, and how many ticks a jump takes.
        const int FirstMeet = 14, HandJump = 10;
        // The hands' numbers (Hazard.Hand): a plate of the same number holds it.
        public const int HourHand = 1, MinuteHand = 2, SecondHand = 3;
        // Degrees from one number of the face to the next.
        public const float HourWide = 360f / DialPlates;
        // The fewest tolls the hour's bell gives, and how many hours are told apart by them: seven to twelve are struck as
        // one to six are, and one and two as seven and eight, so the number facing the hour is always spared with it.
        public const int LeastTolls = 3, TollHours = 6;
        // The longest the hour's bell winds up past its telegraph to land as the hands meet.
        const float BellWait = 4f;
        // How far its marks reach (the hall's wall).
        public const float ClockReach = 13.5f;
        // Stopped time goes on this long before the first of what it held lands.
        public const float StillEnds = 0.55f;
        // Where its two long hands meet: how wide the fan is, how long before it is marked, and its share of their damage.
        public const float MeetWide = 50, MeetTell = 1.1f, MeetShare = 0.8f;
        // Its bared heart: what it takes, how long it gives them, the share of its health that must go in that time, and how
        // much faster its rage turns its hands.
        public const float HeartShare = 1.5f, HeartSeconds = 12, HeartHurt = 0.06f / HealthGrown, HeartPace = 1.3f;

        internal static bool IsClock(Boss boss) => boss.Definition.Arena?.Kind == ArenaKind.Clock;

        // Seconds from one of its beats to the next. The blows in boss_beats.csv are written to the same.
        public static float ClockBeat(int phase) => phase >= 3 ? 0.6f : phase == 2 ? 0.7f : 0.8f;

        // The number (1 to 12) of the face that way.
        public static int HourAt(Vec2 way)
        {
            int hour = (int)MathF.Round((90 - way.Angle * 180 / MathF.PI) / HourWide) % DialPlates;
            return hour <= 0 ? hour + DialPlates : hour;
        }

        // How many times the bell tolls at an hour.
        public static int Tolls(int hour) => LeastTolls + ((hour - LeastTolls) % TollHours + TollHours) % TollHours;

        // The number a plate lies at: opposite each other, from one rolled (turn in radians), never on twelve or six, where
        // noon's bell gathers its arms.
        static int PlateHour(float turn, int i, int count)
        {
            int first = 1 + (int)(turn / (2 * MathF.PI) * (DialPlates / 2 - 1)) % (DialPlates / 2 - 1);
            return (first + i * DialPlates / Math.Max(1, count)) % DialPlates;
        }

        // Every tick of its fight, before its plates and its attacks.
        void WorkClock(Boss boss)
        {
            if (!IsClock(boss) || boss.State == BossState.Down || boss.State == BossState.Enter) return;
            if (boss.ClockHour == 0) boss.ClockHour = 1 + (int)(new GameRandom(_forageSeed + (ulong)Tick, stream: 4000 + (ulong)boss.Id).NextUInt() % DialPlates);
            KeepBeat(boss);
            if (boss.FinisherOn != null)
            {
                for (int n = 0; n < HandRows.Length; n++) TakeHand(boss, n);
                boss.ClockTick++;
                return;
            }
            // Run down after a finisher nobody was caught by: they are not wound up again until it is.
            if (boss.State != BossState.Stun || SweepsOf(boss).Any())
                for (int n = 0; n < HandRows.Length; n++) KeepHand(boss, n);
            JumpHands(boss);
            MarkMeeting(boss);
            if (boss.Phase >= 3) BeatHeart(boss);
        }

        // ---- Its beat ----

        // Which way its hands go round (1 counterclockwise): against its floor's ring.
        static int ClockWay(Boss boss) => boss.BeltWay < 0 ? 1 : -1;

        static int BeatTicks(Boss boss) => Ticks(ClockBeat(boss.Phase) / (boss.Raging ? HeartPace : 1));

        void KeepBeat(Boss boss)
        {
            if (Tick < boss.ClockNext) return;
            boss.ClockStep = boss.ClockNext == 0 ? Tick : boss.ClockNext;
            boss.ClockNext = Math.Max(Tick, boss.ClockStep) + BeatTicks(boss);
        }

        // As an attack begins: the beat moves by less than half of itself so the hands stop as the blow first lands. Not when
        // their meeting is already marked, and not for the hour's bell, which waits for them instead.
        void MeetTheBeat(Boss boss, BossAttack attack)
        {
            if (attack.Id == HourBell || Tick < boss.MeetTick - Ticks(1)) return;
            int beat = BeatTicks(boss);
            long set = Tick + Ticks(attack.Telegraph) - HandJump, least = Math.Max(Math.Max(Tick + 1, boss.ClockStep + HandJump), boss.ClockNext - beat / 2);
            boss.ClockNext = set - (set - least) / beat * beat;
        }

        // Each hand rests, then jumps on (Hazard.Rate and NextRate carry it, so a client and a bot see the jump coming). One
        // held as the beat comes misses it; the two long steps bring theirs back onto a number.
        void JumpHands(Boss boss)
        {
            foreach (var line in SweepsOf(boss))
            {
                if (line.Rate != 0)
                {
                    if (line.RateTick >= 0) continue;
                    line.RateTick = boss.ClockStep + HandJump;
                    line.NextRate = 0;
                    continue;
                }
                // One about to go is left to (WorkSweep comes after this).
                if (line.RateTick >= 0 && line.RateTick <= Tick || boss.ClockNext < line.LiveTick) continue;
                float from = line.Direction.Angle * 180 / MathF.PI, to = from + ClockWay(boss) * HandSteps[line.Hand - 1];
                if (line.Hand != HourHand) to = MathF.Round(to / HourWide) * HourWide;
                line.RateTick = boss.ClockNext;
                line.NextRate = (to - from) / (HandJump * TickSeconds);
            }
        }

        // A fan over the way its two long hands will lie as they meet, a moment before they do.
        void MarkMeeting(Boss boss)
        {
            if (Tick < boss.MeetTick || HandsMeetIn(boss) is not int left || left > Ticks(MeetTell) || left < Ticks(BossBeatSheet.LeastTell)) return;
            boss.MeetTick = Tick + left + Ticks(1);
            var row = HandRow(boss, 0).ForPhase(boss.Phase);
            var way = MeetingWay(boss);
            boss.ClockHour = HourAt(way);
            AddHazard(boss, Cause(boss, row), HazardShape.Cone, boss.Position, way, ClockReach, MeetWide, (int)MathF.Round(row.Damage * MeetShare), Tick + left);
        }

        // ---- Its attacks on the face ----

        // As an attack of its begins: its marks go round the way the clock does, from the number nearest the one it is
        // aimed at (BeatAim.Any), or for the hour's bell from the hour its hands meet at, tolled as often as the hour says.
        void SetOnFace(Boss boss, BossAttack attack, BeatScore score, List<Player> fighters)
        {
            MeetTheBeat(boss, attack);
            score.Side = ClockWay(boss);
            var target = fighters.FirstOrDefault(p => p.Id == boss.TargetId);
            var way = attack.Id == HourBell ? MeetingWay(boss) : target != null && Vec2.Distance(target.Position, boss.Home) > 0.5f ? target.Position - boss.Home : boss.Facing;
            score.Any = 90 - HourAt(way) * HourWide;
            if (attack.Id != HourBell) return;
            var last = score.Due.First(d => d.Beat.Id == HourBeat);
            long shown = last.Tick + (Tolls(HourAt(way)) - LeastTolls) * Ticks(ClockBeat(boss.Phase));
            score.Ends = shown + Ticks(last.Beat.Tell);
            score.Due.RemoveAll(d => d.Beat.Id == HourBeat || d.Tick + Ticks(d.Beat.Tell) >= score.Ends);
            int at = score.Due.FindIndex(d => d.Tick > shown);
            score.Due.Insert(at < 0 ? score.Due.Count : at, (shown, last.Beat, 0));
        }

        // Its cogs run in one another: when one of the outer ones is about to roll onto a plate someone stands on, it catches
        // there, and all of them stand. The rest of that blow does not come.
        bool CogCaught(Boss boss, BeatScore score, BossBeat beat, int run)
        {
            if (score.Attack.Id != CogShot || beat.Out < DialPlateReach) return false;
            for (int i = 0; i < beat.Count; i++)
            {
                var way = Vec2.FromAngle((score.Any + score.Side * (beat.Turn + beat.Spin * run) + (i - (beat.Count - 1) / 2f) * beat.Fan) * MathF.PI / 180);
                var at = boss.Home + way * beat.Out;
                if (!_props.Any(p => p.Owner == boss.Id && p.Kind == PropKind.Plate && !p.Wakes && Vec2.Distance(p.Position, at) < beat.Size && StoodOn(p))) continue;
                score.Due.Clear();
                return true;
            }
            return false;
        }

        // ---- Stopped time ----

        // A beat whose marks all show as it begins and land one after another, every apart: in turn, or in an order rolled
        // each time. Its count is what lands together, its again how many times.
        internal static bool IsStray(BossBeat beat) => beat.Id.StartsWith("stray", StringComparison.Ordinal);
        public static bool IsStill(BossBeat beat) => beat.Id.StartsWith("still", StringComparison.Ordinal) || IsStray(beat);

        // The places of a still beat in the order they land.
        int[] StillOrder(Boss boss, BossBeat beat)
        {
            var order = Enumerable.Range(0, beat.Again).ToArray();
            if (!IsStray(beat)) return order;
            var roll = new GameRandom(_forageSeed + (ulong)Tick, stream: 4000 + (ulong)boss.Id * 64 + (ulong)beat.Index);
            for (int i = order.Length - 1; i > 0; i--)
            {
                int j = (int)(roll.NextUInt() % (uint)(i + 1));
                (order[i], order[j]) = (order[j], order[i]);
            }
            return order;
        }

        // Its ring stands until the first of what is held is about to land.
        void StopTime(Boss boss, long lands)
        {
            long until = lands - Ticks(StillEnds);
            if (until <= Math.Max(Tick, boss.StillUntil)) return;
            boss.StillUntil = until;
            StopBelt(boss, (until - Tick) / (float)TicksPerSecond);
        }

        internal bool TimeStands(Boss boss) => IsClock(boss) && Tick < boss.StillUntil;

        // The hour's bell waits for the meeting of its hands: how much later than written its beats land.
        internal int BellLate(Boss boss, BossAttack attack) => attack.Id == HourBell ? Math.Max(0, boss.StateTicks - Ticks(attack.Telegraph)) : 0;

        // Winding back: its hands stand a moment, then everything of it goes round the other way.
        void WindTheClock(Boss boss)
        {
            TurnBelt(boss, SweepShake);
            boss.ClockNext = Math.Max(boss.ClockNext, Tick + Ticks(SweepShake));
        }

        static int HourOn(int hour, int hours) => ((hour + hours - 1) % DialPlates + DialPlates) % DialPlates + 1;

        // ---- Its hands ----

        BossAttack HandRow(Boss boss, int n) => boss.Definition.Attacks.FirstOrDefault(a => a.Id == HandRows[n]);

        void TakeHand(Boss boss, int n)
        {
            var row = HandRow(boss, n);
            if (row == null) return;
            int cause = Cause(boss, row);
            _hazards.RemoveAll(h => h.Source == boss.Id && h.Shape == HazardShape.Sweep && h.Cause == cause);
        }

        // One hand: laid where it starts when it is missing, still and harmless for its telegraph. The two long ones start so
        // that they meet an hour past where they last did.
        void KeepHand(Boss boss, int n)
        {
            var row = HandRow(boss, n);
            if (row == null || !row.InPhase(boss.Phase)) return;
            int cause = Cause(boss, row);
            if (_hazards.Any(h => h.Source == boss.Id && h.Shape == HazardShape.Sweep && h.Cause == cause)) return;
            var attack = row.ForPhase(boss.Phase);
            float hour = 90 - HourOn(boss.ClockHour, -ClockWay(boss)) * HourWide;
            var way = Vec2.FromAngle((hour - ClockWay(boss) * FirstMeet * HandSteps[n]) * MathF.PI / 180);
            var line = AddHazard(boss, cause, HazardShape.Sweep, boss.Position, way, attack.Length, attack.Width, attack.Damage, Tick + Ticks(attack.Telegraph) + Ticks(attack.Spread));
            line.LiveTick = Tick + Ticks(attack.Telegraph);
            line.Hand = n + 1;
        }

        // Where a hand rests, or will after the jump it is in.
        float RestsAt(Hazard line) => line.Direction.Angle * 180 / MathF.PI + (line.Rate != 0 ? line.Rate * Math.Max(0, line.RateTick - Tick) * TickSeconds : 0);

        // How many jumps on its two long hands meet, or null when they never will as they stand now (one held or missing).
        int? JumpsToMeet(Boss boss)
        {
            Hazard hour = null, minute = null;
            foreach (var line in SweepsOf(boss))
                if (line.Hand == HourHand) hour = line;
                else if (line.Hand == MinuteHand) minute = line;
            if (hour == null || minute == null || !Turning(hour) || !Turning(minute) || hour.Held || minute.Held) return null;
            float ahead = ((RestsAt(hour) - RestsAt(minute)) * ClockWay(boss) - 0.5f) % 360;
            if (ahead <= 0) ahead += 360;
            return (int)MathF.Ceiling(ahead / (HandSteps[1] - HandSteps[0]));
        }

        // Ticks until they do.
        internal int? HandsMeetIn(Boss boss) => JumpsToMeet(boss) is int jumps ? (int)(boss.ClockNext + (jumps - 1) * BeatTicks(boss) + HandJump - Tick) : (int?)null;

        // Which way they will lie then; the next hour's while that is not to be known.
        Vec2 MeetingWay(Boss boss)
        {
            if (!(JumpsToMeet(boss) is int jumps)) return DialWay(HourOn(boss.ClockHour, -ClockWay(boss)));
            var hour = SweepsOf(boss).First(h => h.Hand == HourHand);
            return Vec2.FromAngle((RestsAt(hour) + ClockWay(boss) * HandSteps[0] * jumps) * MathF.PI / 180);
        }

        // Instead of the attack it would have rolled: the hour's bell, when its hands are about to meet.
        BossAttack HourStrikes(Boss boss)
        {
            if (!IsClock(boss)) return null;
            var bell = boss.Definition.Attacks.FirstOrDefault(a => a.Id == HourBell);
            if (bell == null || !bell.InPhase(boss.Phase) || HandsMeetIn(boss) is not int left) return null;
            int wind = Ticks(bell.ForPhase(boss.Phase).Telegraph);
            return left >= wind && left <= wind + Ticks(BellWait) ? bell : null;
        }

        // ---- Its bared heart (its last phase) ----

        int HeartTakes(Boss boss, int amount)
        {
            if (boss.Phase < 3 || !IsClock(boss)) return amount;
            amount = (int)MathF.Round(amount * HeartShare);
            boss.ClockHeat += amount;
            return amount;
        }

        void RestartHeart(Boss boss)
        {
            boss.ClockTick = Tick;
            boss.ClockHeat = 0;
        }

        // Hurt enough in time, its time starts over; not, it rages. No time runs while it rages, cowers, is groggy or roars.
        void BeatHeart(Boss boss)
        {
            if (boss.Raging || boss.SpendNext || boss.State == BossState.Spent || boss.State == BossState.Groggy || boss.State == BossState.Roar || boss.ClockHeat >= HeartHurt * boss.MaxHealth)
            {
                RestartHeart(boss);
                return;
            }
            if (Tick < boss.ClockTick + Ticks(HeartSeconds)) return;
            RestartHeart(boss);
            Enrage(boss);
        }
    }
}
