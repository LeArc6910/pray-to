using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // ---- The royal colossus, a clock (EB3, Docs/EndgameBosses.md 2.2) ----
    //
    // It stands in the middle of its clock's face (ArenaKind.Clock) and never walks. Its arms are the clock's hands: two
    // lines that turn as long as it is awake (three from its last phase), rows of the attack sheet that are never chosen
    // (weight 0). They are laid here whenever they are missing, taken up while a finisher is cast and laid again after it.
    //  - the hour's bell rings as its two long hands meet: chosen just before, landing on the meeting;
    //  - the arm it slams with stands still while it winds up; a number plate stood on holds its hand (World.BossSweep);
    //  - winding back turns the hands and the floor's ring the other way;
    //  - noon's bell bursts the face's six slices in the order they lit; time's stop sends all three hands round at once,
    //    but for one green slice;
    //  - in its last phase its heart is bare: it takes half as much again, and unless hurt enough in a while it rages, its
    //    hands the faster for it.
    public sealed partial class World
    {
        public const string HourBell = "hour_bell";
        const string ArmSlam = "arm_slam";
        static readonly string[] HandRows = { "hour_hand", "minute_hand", "second_hand" };
        // Where each starts, on the clock's face.
        static readonly int[] HandHours = { 10, 2, 6 };
        // The hands' numbers (Hazard.Hand): a plate of the same number holds it.
        public const int HourHand = 1, MinuteHand = 2, SecondHand = 3;
        // The longest the hour's bell winds up past its telegraph to land as the hands meet.
        const float BellWait = 2.5f;
        // Noon's bell: the slices of the face, and how far they and time's stop reach (the hall's wall).
        public const int NoonSlices = 6;
        public const float ClockReach = 13.5f;
        // Time's stop: the slice its hands leave out, how fast they go round, and how wide its green line is.
        public const float StopGap = 60, StopSpeed = 150, StopWide = 1.4f;
        // How far to either side of its target the green slice may come.
        const float StopTurn = 100;
        // Its bared heart: what it takes, how long it gives them, the share of its health that must go in that time, and how
        // much faster its rage turns its hands.
        public const float HeartShare = 1.5f, HeartSeconds = 12, HeartHurt = 0.06f, HeartPace = 1.3f;

        internal static bool IsClock(Boss boss) => boss.Definition.Arena?.Kind == ArenaKind.Clock;

        internal bool ArmRaised(Boss boss) => IsClock(boss) && boss.State == BossState.Telegraph && boss.Attack?.Id == ArmSlam;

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
            if (boss.FinisherOn != null)
            {
                for (int n = 0; n < HandRows.Length; n++) TakeHand(boss, n);
                boss.ClockTick++;
                return;
            }
            bool fast = boss.Raging;
            for (int n = 0; n < HandRows.Length; n++) KeepHand(boss, n);
            if (fast != boss.ClockFast)
            {
                HurrySweeps(boss, fast ? HeartPace : 1 / HeartPace);
                boss.ClockFast = fast;
            }
            if (boss.Phase >= 3) BeatHeart(boss);
        }

        BossAttack HandRow(Boss boss, int n) => boss.Definition.Attacks.FirstOrDefault(a => a.Id == HandRows[n]);

        void TakeHand(Boss boss, int n)
        {
            var row = HandRow(boss, n);
            if (row == null) return;
            int cause = Cause(boss, row);
            _hazards.RemoveAll(h => h.Source == boss.Id && h.Shape == HazardShape.Sweep && h.Cause == cause);
        }

        // One hand: laid where it starts when it is missing, still and harmless for its telegraph.
        void KeepHand(Boss boss, int n)
        {
            var row = HandRow(boss, n);
            if (row == null || !row.InPhase(boss.Phase)) return;
            int cause = Cause(boss, row);
            if (_hazards.Any(h => h.Source == boss.Id && h.Shape == HazardShape.Sweep && h.Cause == cause)) return;
            var attack = row.ForPhase(boss.Phase);
            long live = Tick + Ticks(attack.Telegraph);
            var line = AddHazard(boss, cause, HazardShape.Sweep, boss.Position, DialWay(HandHours[n]), attack.Length, attack.Width, attack.Damage, live + Ticks(attack.Spread));
            line.LiveTick = live;
            line.RateTick = live;
            // Wound back, the hands and the ring go on the other way after a finisher too.
            line.NextRate = attack.Speed * (boss.BeltWay < 0 ? -1 : 1) * (boss.ClockFast ? HeartPace : 1);
            line.Hand = n + 1;
        }

        // Ticks until its two long hands meet, or null when they never will as they turn now (one held, both the same, or
        // still winding up).
        internal int? HandsMeetIn(Boss boss)
        {
            Hazard hour = null, minute = null;
            foreach (var line in SweepsOf(boss))
                if (line.Hand == HourHand) hour = line;
                else if (line.Hand == MinuteHand) minute = line;
            if (hour == null || minute == null || !Turning(hour) || !Turning(minute) || hour.Held || minute.Held || hour.RateTick >= 0 || minute.RateTick >= 0) return null;
            float gain = minute.Rate - hour.Rate;
            if (MathF.Abs(gain) < 0.01f) return null;
            float behind = (hour.Direction.Angle - minute.Direction.Angle) * 180 / MathF.PI;
            float left = (gain > 0 ? behind : -behind) % 360;
            if (left < 0) left += 360;
            return (int)MathF.Round(left / MathF.Abs(gain) * TicksPerSecond);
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

        // Noon's bell: the face's slices light one by one and burst in that order, OrderBurstGap apart.
        void LayNoon(Boss boss, BossAttack attack, GameRandom roll, long resolve, int cause)
        {
            int slices = Math.Max(2, attack.Count);
            var order = Enumerable.Range(0, slices).ToArray();
            for (int i = slices - 1; i > 0; i--)
            {
                int j = (int)(roll.NextUInt() % (uint)(i + 1));
                (order[i], order[j]) = (order[j], order[i]);
            }
            for (int i = 0; i < slices; i++)
            {
                var way = Vec2.FromAngle(MathF.PI / 2 - order[i] * 2 * MathF.PI / slices);
                AddHazard(boss, cause, HazardShape.Cone, boss.Position, way, ClockReach, 360f / slices, attack.Damage, resolve + Ticks(OrderBurstGap * i)).Order = i + 1;
            }
        }

        // How long its hands take to go round in time's stop.
        internal static int TimeStopTicks(BossAttack attack) => Ticks((360 - StopGap) / Math.Max(1, attack.Count) / MathF.Abs(attack.Speed));

        // Time's stop: its hands stand round the face, a share of it each, and once time goes on sweep it all at once but
        // for one slice, green. The slice comes a way off from its target, never right under them.
        void LayTimeStop(Boss boss, BossAttack attack, Player target, long resolve, int cause)
        {
            float turn = new GameRandom(_forageSeed + (ulong)Tick, stream: 5000 + (ulong)boss.Id).NextFloat() * 2 - 1;
            float middle = (target.Position - boss.Position).Angle * 180 / MathF.PI + turn * StopTurn;
            float share = (360 - StopGap) / attack.Count, way = attack.Speed < 0 ? -1 : 1;
            int turning = TimeStopTicks(attack);
            StopBelt(boss, (resolve - Tick + turning) / (float)TicksPerSecond);
            for (int i = 0; i < attack.Count; i++)
            {
                var from = Vec2.FromAngle((middle + way * (StopGap / 2 + i * share)) * MathF.PI / 180);
                var line = AddHazard(boss, cause, HazardShape.Sweep, boss.Position, from, attack.Length, attack.Width, attack.Damage, resolve + turning);
                line.LiveTick = resolve;
                line.RateTick = resolve;
                line.NextRate = attack.Speed;
                line.Hand = i + 1;
            }
            AddHazard(boss, cause, HazardShape.Line, boss.Position, Vec2.FromAngle(middle * MathF.PI / 180), attack.Length, StopWide, 0, resolve + turning).Safe = true;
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

        // Hurt enough in time, its time starts over; not, it rages. No time runs while it rages, cowers or roars.
        void BeatHeart(Boss boss)
        {
            if (boss.Raging || boss.SpendNext || boss.State == BossState.Spent || boss.State == BossState.Roar || boss.ClockHeat >= HeartHurt * boss.MaxHealth)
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
