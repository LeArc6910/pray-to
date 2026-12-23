using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // ---- Lines that turn and plates that hold them (N4 and N7, Docs/EndgameBosses.md 4절) ----
    //
    // The royal colossus's clock hands, the devourer's breath of stars, the fallen apostle's lanterns: a line laid from the
    // boss (AttackShape.Sweep) stands still and harmless while the boss winds up, then turns about its start and strikes
    // whoever it touches, again each SweepAgain while they stay in it; a roll goes through it. A plate laid by the props
    // column (plate*2) holds the line of its own number still while someone stands on it: held, it still cuts.
    // What a boss does with them (turning back in its second phase, faster in its rage) it does in its own file, with
    // ReverseSweeps, HurrySweeps and EndSweeps.
    public sealed partial class World
    {
        // The most lines one attack lays, and the fastest they turn (degrees a second).
        public const int MostSweeps = 6;
        public const float FastestSweep = 180;
        // Seconds before the boss's turning lines may strike the same player again.
        public const float SweepAgain = 1f;
        // How long a line shakes in place before it turns back.
        public const float SweepShake = 0.8f;
        // How far ahead along the turn a bot looks.
        const float SweepLook = 0.5f;
        // A plate to stand on, as large as a gimmick's (GroundArt.Plate is drawn to it).
        public const float PlateRadius = 0.7f;

        // Where a line that stood at angle is ticks later, turning at rate until rateTicks (-1: for good), then at next.
        public static float SweepAngle(float angle, float rate, int rateTicks, float next, double ticks)
        {
            double before = rateTicks < 0 ? ticks : Math.Min(ticks, rateTicks);
            return (float)(angle + (rate * before + next * (ticks - before)) * TickSeconds);
        }

        // What the wire carries of it.
        public SweepState SweepOf(Hazard line) => new SweepState(line.Direction.Angle * 180 / MathF.PI, line.Rate,
            line.RateTick < 0 ? -1 : (int)Math.Max(0, line.RateTick - Tick), line.NextRate, Tick >= line.LiveTick, line.Held);

        // Its boss has wound up and it is on its way: the boss goes on to its other blows meanwhile (MarksLeft).
        bool Turning(Hazard line) => line.Shape == HazardShape.Sweep && Tick >= line.LiveTick;

        // The boss's lines that turn, in the order of their numbers.
        internal IEnumerable<Hazard> SweepsOf(Boss boss) => _hazards.Where(h => h.Shape == HazardShape.Sweep && h.Source == boss.Id).OrderBy(h => h.Hand);

        void LaySweeps(Boss boss, BossAttack attack, Vec2 facing, long resolve, int cause)
        {
            // The same attack again starts its lines over.
            _hazards.RemoveAll(h => h.Shape == HazardShape.Sweep && h.Source == boss.Id && h.Cause == cause);
            var taken = new HashSet<int>(SweepsOf(boss).Select(h => h.Hand));
            float apart = attack.Angle > 0 ? attack.Angle : 360f / attack.Count;
            int hand = 1;
            for (int i = 0; i < attack.Count; i++)
            {
                var way = Vec2.FromAngle(facing.Angle + i * apart * MathF.PI / 180);
                var line = AddHazard(boss, cause, HazardShape.Sweep, boss.Position, way, attack.Length, attack.Width, attack.Damage, resolve + Ticks(attack.Spread));
                line.LiveTick = resolve;
                line.RateTick = resolve;
                line.NextRate = attack.Speed;
                while (!taken.Add(hand)) hand++;
                line.Hand = hand;
            }
        }

        void WorkSweep(Hazard line)
        {
            if (line.RateTick >= 0 && Tick >= line.RateTick)
            {
                line.Rate = line.NextRate;
                line.RateTick = -1;
            }
            float from = line.Direction.Angle;
            float turn = line.Held ? 0 : line.Rate * TickSeconds * MathF.PI / 180;
            if (Tick < line.LiveTick) return;
            // Its far end may go farther in a tick than it is wide: looked at along the way, so it jumps over no one.
            int looks = Math.Max(1, (int)MathF.Ceiling(MathF.Abs(turn) * line.Size / Math.Max(0.1f, line.Width)));
            for (int look = 1; look <= looks; look++)
            {
                line.Direction = Vec2.FromAngle(from + turn * look / looks);
                foreach (var player in _players)
                {
                    if (player.IsDead || line.StruckUntil != null && line.StruckUntil.TryGetValue(player.Id, out long until) && Tick < until) continue;
                    if (!line.Contains(player.Position, PlayerRadius) || Dodges(player, line.Source)) continue;
                    // Where two of a boss's lines cross, whoever is there is struck once.
                    foreach (var other in _hazards)
                        if (other.Shape == HazardShape.Sweep && other.Source == line.Source) (other.StruckUntil ??= new Dictionary<int, long>())[player.Id] = Tick + Ticks(SweepAgain);
                    AfflictPlayer(player, line.Source, HurtPlayer(player, line.Source, line.Damage, line.Cause));
                }
            }
        }

        // Whether it is, or within the next half a second comes, over a player at that spot (for the bots). While the boss
        // winds up that is where it lies.
        public bool SweepStrikes(Hazard line, Vec2 at, float spare = 0.1f)
        {
            var state = SweepOf(line);
            const int Looks = 5;
            var offset = at - line.Position;
            for (int i = 0; i <= Looks; i++)
            {
                var way = Vec2.FromAngle(state.AngleAfter(Ticks(SweepLook) * i / (double)Looks) * MathF.PI / 180);
                float along = Vec2.Dot(offset, way), across = MathF.Abs(offset.X * way.Y - offset.Y * way.X);
                float reach = PlayerRadius + spare;
                if (along >= -reach && along <= line.Size + reach && across <= line.Width / 2 + reach) return true;
            }
            return false;
        }

        // The boss's lines shake where they are, then turn the other way round. One still winding up only starts so.
        internal void ReverseSweeps(Boss boss, float shake = SweepShake)
        {
            foreach (var line in SweepsOf(boss))
            {
                if (line.RateTick >= 0)
                {
                    line.NextRate = -line.NextRate;
                    continue;
                }
                line.NextRate = -line.Rate;
                line.Rate = 0;
                line.RateTick = Tick + Ticks(shake);
            }
        }

        // They turn so many times as fast from now on.
        internal void HurrySweeps(Boss boss, float times)
        {
            foreach (var line in SweepsOf(boss))
            {
                line.Rate = Math.Clamp(line.Rate * times, -FastestSweep, FastestSweep);
                line.NextRate = Math.Clamp(line.NextRate * times, -FastestSweep, FastestSweep);
            }
        }

        internal void EndSweeps(Boss boss) => _hazards.RemoveAll(h => h.Shape == HazardShape.Sweep && h.Source == boss.Id);

        // ---- Plates (N7) ----

        // Whether a living player stands on it, or within reach of its edge.
        internal bool StoodOn(BossProp prop, float reach = 0) =>
            _players.Any(p => !p.IsDead && Vec2.Distance(p.Position, prop.Position) <= prop.Radius + reach);

        // The fight's own plates (a sleeping boss's belong to its gimmick): lit while stood on, holding its line.
        void WorkPlates(Boss boss)
        {
            int held = 0;
            bool any = false;
            foreach (var plate in _props)
            {
                if (plate.Owner != boss.Id || plate.Kind != PropKind.Plate || plate.Wakes) continue;
                any = true;
                plate.Pressed = plate.Lit = StoodOn(plate);
                if (plate.Lit && plate.Order > 0) held |= 1 << plate.Order;
            }
            // The arm it strikes with stands while it winds up (EB3).
            if (ArmRaised(boss))
            {
                any = true;
                held |= 1 << HourHand;
            }
            // All of them, while time stands still.
            if (TimeStands(boss))
            {
                any = true;
                held = -1;
            }
            foreach (var hazard in _hazards)
                if (hazard.Shape == HazardShape.Sweep && hazard.Source == boss.Id) hazard.Held = any && (held & 1 << hazard.Hand) != 0;
        }
    }
}
