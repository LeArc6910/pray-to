using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace CoreSandbox
{
    // Looks for how a class is best played: starts from every skill used whenever it is ready and changes one thing
    // at a time (the order, what is in the slots, when a skill waits, the ultimate, the ways, the crystals), keeping
    // what deals more. The answer is what the class can do in practised hands, not what most players will do.
    static class BalanceSearch
    {
        // Another number, another search: each is stuck on its own small hill, and the table keeps the best of them.
        public static ulong Seed;

        static readonly float[] Meters = { 0, 0.2f, 0.3f, 0.5f, 0.6f, 0.8f, 1 };
        static readonly float[] Lives = { 1, 0.5f, 0.3f };
        static readonly float[] Fars = { BalanceFight.Near, 3, 5 };

        // Swords are swung at arm's length; bows and staves where they do best.
        static bool Melee(BalanceBuild build) => build.Items.Any(i => i.Base.Slot == ItemSlot.Weapon && i.Base.Kind.Branch == SkillTag.Melee);

        // bare: without crystals, for those that cost more mana than a class has.
        public static BalancePlan Start(BalanceBuild build, bool bare = false)
        {
            var plan = new BalancePlan();
            foreach (var owner in build.Classes)
            {
                foreach (var skill in owner.Skills.Where(s => !s.IsUltimate && !s.IsPassive && s.Level <= build.Level).OrderByDescending(s => s.Kind == SkillKind.Buff))
                {
                    plan.Order.Add(skill.Id);
                    plan.Crystals[skill.Id] = Default(skill, build.Rank);
                }
                foreach (var ultimate in owner.Ultimates.Where(u => u.Level <= build.Level))
                {
                    plan.Ultimate ??= ultimate.Id;
                    plan.Order.Add(ultimate.Id);
                    plan.Crystals[ultimate.Id] = Default(ultimate, build.Rank);
                }
            }
            plan.Order.Add(BalancePlan.ArtId);
            plan.Order.Add(BalancePlan.RollId);
            plan.Off.Add(BalancePlan.RollId);
            if (bare) plan.Crystals.Clear();
            return plan;
        }

        static readonly SupportKind[] Likes = { SupportKind.Power, SupportKind.Multi, SupportKind.Haste, SupportKind.Area, SupportKind.Pierce, SupportKind.Duration, SupportKind.Leech };

        static List<SupportKind> Default(SkillDefinition skill, int rank)
        {
            var held = new List<SupportKind>();
            foreach (var kind in Likes)
            {
                if (held.Count < SkillSupports.SlotsFor(rank) && SkillSupports.CanAdd(skill, rank, held, kind)) held.Add(kind);
            }
            return held;
        }

        static BalancePlan Change(BalancePlan from, BalanceBuild build, GameRandom random)
        {
            var plan = from.Copy();
            var skills = build.Classes.SelectMany(c => c.Skills).Where(s => plan.Order.Contains(s.Id)).ToList();
            string id = plan.Order[random.Next(plan.Order.Count)];
            var skill = skills.Find(s => s.Id == id);
            int kind = random.Next(12);
            if (kind <= 2)
            {
                plan.Order.Remove(id);
                plan.Order.Insert(random.Next(plan.Order.Count + 1), id);
            }
            else if (kind == 3)
            {
                if (!plan.Off.Remove(id)) plan.Off.Add(id);
            }
            else if (kind <= 5)
            {
                var gate = new BalanceGate();
                int which = random.Next(7);
                if (which <= 2) gate.Meter = Meters[random.Next(Meters.Length)];
                else if (which == 3) gate.Incoming = true;
                else if (which == 4) gate.Buffed = true;
                else if (which == 5) gate.Under = Meters[random.Next(1, Meters.Length - 1)];
                else gate.After = random.Next(1, 7);
                plan.Gates[id] = gate;
            }
            else if (kind == 6)
            {
                var ultimates = skills.Where(s => s.IsUltimate).ToList();
                if (ultimates.Count > 1 && random.Next(2) == 0) plan.Ultimate = ultimates[random.Next(ultimates.Count)].Id;
                else if (random.Next(3) == 0 && build.Classes.Any(c => c.Mechanic == ClassMechanics.Rage)) plan.Health = Lives[random.Next(Lives.Length)];
                else if (skill != null && skill.Kind == SkillKind.Buff && !plan.Still.Remove(id)) plan.Still.Add(id);
            }
            else if (kind == 7)
            {
                // Two changes that only pay together: off with one skill and up with another.
                string other = plan.Order[random.Next(plan.Order.Count)];
                plan.Order.Remove(other);
                plan.Order.Insert(0, other);
                plan.Off.Remove(other);
            }
            else if (kind == 8)
            {
                var forked = skills.Where(s => s.ForkOf(1) != null).ToList();
                forked.AddRange(build.Classes.SelectMany(c => c.Skills).Where(s => s.IsPassive && s.Level <= build.Level && s.ForkOf(1) != null));
                if (forked.Count > 0) plan.Forks[forked[random.Next(forked.Count)].Id] = random.Next(3);
            }
            else if (kind == 9)
            {
                if (build.Classes.Any(c => c.Mechanic == ClassMechanics.Forms) && random.Next(2) == 0) plan.Dip = !plan.Dip;
                else if (!Melee(build)) plan.Far = Fars[random.Next(Fars.Length)];
            }
            else if (kind == 11 && skill != null)
            {
                // A build around one skill: first in the order, never waiting, a way and crystals of its own.
                plan.Order.Remove(id);
                plan.Order.Insert(0, id);
                plan.Off.Remove(id);
                plan.Gates.Remove(id);
                if (skill.ForkOf(1) != null) plan.Forks[id] = random.Next(1, 3);
                plan.Crystals[id] = Crystals(skill, build.Rank, random);
            }
            else if (random.Next(5) == 0)
            {
                if (skill == null || random.Next(3) == 0) plan.Crystals.Clear();
                else plan.Crystals.Remove(id);
            }
            else if (skill != null)
            {
                plan.Crystals[id] = Crystals(skill, build.Rank, random);
            }
            return plan;
        }

        static List<SupportKind> Crystals(SkillDefinition skill, int rank, GameRandom random)
        {
            var held = new List<SupportKind>();
            var kinds = Enum.GetValues(typeof(SupportKind)).Cast<SupportKind>().ToList();
            for (int i = 0; i < 12 && held.Count < SkillSupports.SlotsFor(rank); i++)
            {
                var next = kinds[random.Next(kinds.Count)];
                if (SkillSupports.CanAdd(skill, rank, held, next)) held.Add(next);
            }
            return held;
        }

        // Tries changes of the plan; pack: the damage to all thirteen counts, else to the main dummy alone.
        public static (BalancePlan Plan, double Score) Improve(LootData loot, BalanceBuild build, BalancePlan plan, bool pack, float seconds, int tries, ulong seed, bool burst = false)
        {
            var random = new GameRandom(seed + 1000 * Seed, 77);
            double best = Score(loot, build, plan, pack, seconds, burst);
            for (int i = 0; i < tries; i++)
            {
                var next = Change(plan, build, random);
                if (random.Next(3) == 0) next = Change(next, build, random);
                double score = Score(loot, build, next, pack, seconds, burst);
                // Level is kept too, so that a change which does nothing yet can carry the next one.
                if (score < best) continue;
                best = score;
                plan = next;
            }
            return (plan, best);
        }

        public static double Score(LootData loot, BalanceBuild build, BalancePlan plan, bool pack, float seconds, bool burst = false)
        {
            var result = BalanceFight.Run(loot, build, plan, pack, seconds, 1, burst);
            return pack ? result.Pack : result.Main;
        }
    }
}
