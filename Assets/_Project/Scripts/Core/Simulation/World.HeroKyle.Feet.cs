using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // ---- Hero Kyle fights as a man does (Docs/Bosses.md 용사 카일), each a rule any boss that reads habits may use:
    //  - footwork: he closes in with changing feet, not in a straight line, and between two cuts he steps where the way
    //    his target mostly rolls is shut (BeatFrom.Step), so the second cut comes along that way. His black shade stands
    //    there in his stead (BeatFrom.Shade) and he keeps his ground;
    //  - misread: rolled another way than he read while a cut that reads was on its way, and struck by none of it, he has
    //    cut the air and stands open MisreadSeconds longer, once an attack;
    //  - the dummies: the first dummy his plain cut goes through takes the colour of the echo that comes next
    //    (BossProp.Order: its place among his echoes, from 1), until that echo has come or the dummy has fallen. ----
    public sealed partial class World
    {
        // How long a step takes, and how near he then stands: beside the roll's end, before one who steps back, off from
        // one who rolls in.
        public const float StepSeconds = 0.3f;
        const float StepPast = 1.6f, StepIn = 2, StepOff = 6.5f, StepLeast = 0.6f;
        // How much longer he stands open for a cut that read wrong.
        public const float MisreadSeconds = 1;
        // The Cue's Amount when he has.
        public const int CueMisread = 40;
        // Closing in, within this far he goes round as much as in, changing feet every so often.
        const float FenceReach = 9, FenceSide = 0.55f, FenceSeconds = 0.8f;

        internal sealed class KyleRead
        {
            public long Laid, Lands;
            public int Player;
            public Vec2 Way;
            public readonly List<Hazard> Cuts = new List<Hazard>();
        }

        static bool Reads(BossBeat beat) => beat.From == BeatFrom.Habit || beat.From == BeatFrom.Step || beat.From == BeatFrom.Shade || beat.Aim == BeatAim.Habit;

        // Where a step shuts the way its target mostly rolls: a line from there through the target runs along that way.
        Vec2 StepSpot(Boss boss, Player target)
        {
            var toward = boss.Position - target.Position;
            float far = toward.Length;
            toward = far > 1e-2f ? toward / far : boss.Facing * -1;
            var spot = HabitOf(target) switch
            {
                RollHabit.Toward => target.Position + toward * Math.Max(StepOff, Math.Min(far, StepOff + 2)),
                RollHabit.Left => target.Position + new Vec2(-toward.Y, toward.X) * (RollDistance + StepPast) + toward,
                RollHabit.Right => target.Position + new Vec2(toward.Y, -toward.X) * (RollDistance + StepPast) + toward,
                _ => target.Position + toward * StepIn,
            };
            return OutOfPillars(boss, KeepOnFloor(boss, spot, boss.Definition.Radius));
        }

        // Steps there from now: he is there before the cut he makes from it has landed.
        Vec2 StepTo(Boss boss, BeatScore score, Player target)
        {
            var spot = StepSpot(boss, target);
            if (Vec2.Distance(spot, boss.Position) < StepLeast) return boss.Position;
            score.Step = new TwinRide { From = boss.Position, To = spot, Starts = Tick, Lands = Tick + Ticks(StepSeconds) };
            return spot;
        }

        void KeepRead(Boss boss, BeatScore score, BossBeat beat, Player target, Hazard cut)
        {
            if (score.Attack.Warning == AttackWarning.Strong) return;
            var read = score.Reading.LastOrDefault();
            if (read == null || read.Laid != Tick || read.Lands != cut.ResolveTick)
                score.Reading.Add(read = new KyleRead { Laid = Tick, Lands = cut.ResolveTick, Player = target.Id, Way = HabitWay(boss, target) });
            read.Cuts.Add(cut);
        }

        // Each tick of a fight, before its beats are laid.
        void WorkKyle(Boss boss)
        {
            if (!boss.Definition.ReadsHabits || !(boss.Score is BeatScore score)) return;
            if (boss.State != BossState.Telegraph && boss.State != BossState.Recover) return;
            if (score.Step is TwinRide step)
            {
                float done = Math.Min(1, (Tick - step.Starts + 1) / (float)Math.Max(1, step.Lands - step.Starts));
                boss.Position = step.From + (step.To - step.From) * done;
                if (FindPlayer(boss.TargetId) is Player at && (at.Position - boss.Position).LengthSquared > 1e-4f) boss.Facing = (at.Position - boss.Position).Normalized;
                if (done >= 1) score.Step = null;
            }
            for (int i = score.Reading.Count - 1; i >= 0; i--)
            {
                var read = score.Reading[i];
                if (Tick < read.Lands) continue;
                score.Reading.RemoveAt(i);
                if (score.Misread || !(FindPlayer(read.Player) is Player player) || player.IsDead || player.ReadTick <= read.Laid) continue;
                if (Vec2.Dot(player.RollDirection, read.Way) >= HabitCone) continue;
                if (read.Cuts.Any(c => c.Contains(player.Position, PlayerRadius))) continue;
                score.Misread = score.Opens = true;
                _events.Add(new SimEvent(SimEventType.Cue, boss.Id, amount: CueMisread, direction: boss.Facing));
            }
            if (!score.Opens || boss.State != BossState.Recover) return;
            score.Opens = false;
            boss.StateTicks += Ticks(MisreadSeconds);
            boss.RestsUntil += Ticks(MisreadSeconds);
        }

        // Which way he walks at his target: in, and round to one side and then the other.
        Vec2 Fencing(Boss boss, Player target)
        {
            var toward = (target.Position - boss.Position).Normalized;
            if (!boss.Definition.ReadsHabits || Vec2.Distance(target.Position, boss.Position) > FenceReach) return toward;
            float side = Tick / Ticks(FenceSeconds) % 2 == 0 ? FenceSide : -FenceSide;
            return (toward + new Vec2(-toward.Y, toward.X) * side).Normalized;
        }

        // ---- The dummies ----

        static List<BossAttack> EchoesOf(Boss boss) => boss.Definition.Attacks.Where(a => a.EchoOf != null).ToList();

        // The echo a cut dummy shows, or null with none cut.
        BossAttack ShownEcho(Boss boss)
        {
            int order = PropsOf(boss, PropKind.Pillar).Select(p => p.Order).DefaultIfEmpty(0).Max();
            return order > 0 ? EchoesOf(boss)[order - 1] : null;
        }

        // His plain cut has landed: the first dummy it went through shows which echo comes next.
        void CutDummy(Hazard cut)
        {
            if (cut.Fells || cut.Damage <= 0 || !(FindBoss(cut.Source) is Boss boss) || !boss.Definition.ReadsHabits) return;
            if (boss.Attack == null || boss.Attack.Base.EchoOf != null || boss.Attack.Warning == AttackWarning.Strong || ShownEcho(boss) != null) return;
            var dummy = PropsOf(boss, PropKind.Pillar).Where(p => cut.Contains(p.Position, p.Radius)).OrderBy(p => Vec2.Distance(p.Position, boss.Position)).FirstOrDefault();
            if (dummy == null) return;
            var echoes = EchoesOf(boss);
            var next = echoes.Where(a => boss.Uses(a) && a.Weight > 0 && CanEcho(a)).ToList();
            if (next.Count > 0) dummy.Order = echoes.IndexOf(_random.PickWeighted(next, a => PhaseWeight(a, boss.Phase))) + 1;
        }

        // An echo chosen is the one a dummy shows.
        BossAttack AsShown(Boss boss, BossAttack chosen) =>
            boss.Definition.ReadsHabits && chosen.Base.EchoOf != null && ShownEcho(boss) is BossAttack shown && boss.Uses(shown) && CanEcho(shown) ? shown : chosen;

        // The echo comes: the dummy that showed it is plain straw again.
        void ClearDummies(Boss boss)
        {
            if (!boss.Definition.ReadsHabits) return;
            foreach (var dummy in PropsOf(boss, PropKind.Pillar)) dummy.Order = 0;
        }
    }
}
