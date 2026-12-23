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
    //  - what it marks may stand still while time does (a beat named still or stray, Docs/BossRework.md 4.4): all of it is
    //    shown at once with its number and let go one after another, its hands and its ring standing meanwhile;
    //  - where its two long hands are about to meet, a fan bursts;
    //  - winding back brings the marks of its last blow again, the last of them first;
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
        const float BellWait = 4f;
        // How far its marks reach (the hall's wall).
        public const float ClockReach = 13.5f;
        // Stopped time goes on this long before the first of what it held lands.
        public const float StillEnds = 0.55f;
        // Where its two long hands meet: how wide the fan is, how long before it is marked, and its share of their damage.
        public const float MeetWide = 50, MeetTell = 1.1f, MeetShare = 0.8f;
        // Winding back: how long before it lands each mark is shown again, how much quicker they come than they went, the
        // most of its last blow's kept (the latest), and of them shown together.
        public const float WoundTell = 0.9f, WoundPace = 0.8f;
        const int WoundAtOnce = 11;
        internal const int MostWound = 60;
        const string WindBack = "wind_back";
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
            MarkMeeting(boss);
            if (boss.Phase >= 3) BeatHeart(boss);
        }

        // A fan over the way its two long hands will lie as they meet, a moment before they do.
        void MarkMeeting(Boss boss)
        {
            if (Tick < boss.MeetTick || HandsMeetIn(boss) is not int left || left > Ticks(MeetTell) || left < Ticks(BossBeatSheet.LeastTell)) return;
            boss.MeetTick = Tick + left + Ticks(1);
            var row = HandRow(boss, 0).ForPhase(boss.Phase);
            var hour = SweepsOf(boss).First(h => h.Hand == HourHand);
            var way = Vec2.FromAngle(hour.Direction.Angle + hour.Rate * left * TickSeconds * MathF.PI / 180);
            AddHazard(boss, Cause(boss, row), HazardShape.Cone, boss.Position, way, ClockReach, MeetWide, (int)MathF.Round(row.Damage * MeetShare), Tick + left);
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

        // Its hands and its ring stand until the first of what is held is about to land. Not for the hour's bell: that one
        // waits for its hands.
        void StopTime(Boss boss, BossAttack attack, long lands)
        {
            long until = lands - Ticks(StillEnds);
            if (attack.Id == HourBell || until <= Math.Max(Tick, boss.StillUntil)) return;
            boss.StillUntil = until;
            StopBelt(boss, (until - Tick) / (float)TicksPerSecond);
        }

        internal bool TimeStands(Boss boss) => IsClock(boss) && Tick < boss.StillUntil;

        // The hour's bell waits for the meeting of its hands: how much later than written its beats land.
        internal int BellLate(Boss boss, BossAttack attack) => attack.Id == HourBell ? Math.Max(0, boss.StateTicks - Ticks(attack.Telegraph)) : 0;

        // ---- Winding back ----

        // One mark of its last blow, or of what it brings back: when it landed or will.
        internal readonly struct WoundMark
        {
            public WoundMark(long lands, HazardShape shape, Vec2 at, Vec2 way, float size, float width, float share)
            {
                Lands = lands;
                Shape = shape;
                At = at;
                Way = way;
                Size = size;
                Width = width;
                Share = share;
            }

            public readonly long Lands;
            public readonly HazardShape Shape;
            public readonly Vec2 At, Way;
            public readonly float Size, Width, Share;
        }

        static bool Winds(BossAttack attack) => attack.Id == WindBack;

        // As a beat of its is laid: kept, for the next time it winds back.
        void KeepForWinding(Boss boss, BossAttack attack, BossBeat beat, Hazard hazard)
        {
            if (Winds(attack) || attack.Warning == AttackWarning.Strong) return;
            if (boss.Wound.Count >= MostWound) boss.Wound.RemoveAt(0);
            boss.Wound.Add(new WoundMark(hazard.ResolveTick, hazard.Shape, hazard.Position, hazard.Direction, hazard.Size, hazard.Width, beat.Share));
        }

        // As an attack of its begins: a plain one starts the memory over; winding back takes what is in it, the last mark
        // first, in place of the sheet's own beats (those are for when there is nothing to bring back).
        void BeginWinding(Boss boss, BossAttack attack, BeatScore score)
        {
            boss.Winding.Clear();
            if (!Winds(attack))
            {
                if (attack.Warning != AttackWarning.Strong) boss.Wound.Clear();
                return;
            }
            if (boss.Wound.Count == 0) return;
            long last = boss.Wound.Max(m => m.Lands), first = Tick + Ticks(attack.Telegraph);
            foreach (var mark in boss.Wound.OrderByDescending(m => m.Lands))
                boss.Winding.Add(new WoundMark(first + (long)MathF.Round((last - mark.Lands) * WoundPace), mark.Shape, mark.At, mark.Way, mark.Size, mark.Width, mark.Share));
            score.Due.Clear();
            score.Ends = boss.Winding[^1].Lands;
        }

        // Each is shown its moment before it lands, no more at once than a snapshot carries.
        void WorkWinding(Boss boss, BeatScore score)
        {
            while (boss.Winding.Count > 0)
            {
                var mark = boss.Winding[0];
                if (Tick < mark.Lands - Ticks(WoundTell)) return;
                int cause = Cause(boss, score.Attack);
                var together = boss.Winding.TakeWhile(m => m.Lands == mark.Lands).ToList();
                int up = _hazards.Count(h => h.Source == boss.Id && h.Cause == cause && h.ResolveTick > Tick);
                if (up > 0 && up + together.Count > WoundAtOnce && Tick < mark.Lands - Ticks(BossBeatSheet.LeastTell)) return;
                int group = 0;
                foreach (var one in together)
                {
                    var hazard = AddHazard(boss, cause, one.Shape, one.At, one.Way, one.Size, one.Width, Math.Max(1, (int)MathF.Round(score.Attack.Damage * one.Share)), one.Lands);
                    hazard.Beat = 1;
                    hazard.Group = group = group == 0 ? hazard.Id : group;
                }
                boss.Winding.RemoveRange(0, together.Count);
            }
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
