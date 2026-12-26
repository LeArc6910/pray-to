using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // A slot layout kept aside (Player.SkillSets): the skills in the slots, in order, and those of them on auto.
    public sealed class SkillSet
    {
        public SkillSet(IEnumerable<SkillDefinition> slots, IEnumerable<SkillDefinition> auto)
        {
            Slots = (slots ?? Enumerable.Empty<SkillDefinition>()).Where(s => s != null).Distinct().Take(ClassRules.SkillSlots).ToList();
            Auto = (auto ?? Enumerable.Empty<SkillDefinition>()).Where(s => Slots.Contains(s) && ClassRules.CanAuto(s)).Distinct().ToList();
        }

        public IReadOnlyList<SkillDefinition> Slots { get; }
        public IReadOnlyList<SkillDefinition> Auto { get; }
    }

    // The eight slots' extras (2026-12-03, Docs/Classes.md 스킬 칸): a summon or a harmless buff may be put on auto and the
    // host uses it whenever it is ready in a fight; the skill window keeps three layouts aside and loads one out of a
    // fight. Which row of four the screen shows is the client's alone: the host keeps and uses all eight.
    public sealed partial class World
    {
        // In a fight: a living monster or boss within ClassRules.CombatRange.
        public bool InCombat(Player player)
        {
            if (player == null) return false;
            float reach = ClassRules.CombatRange * ClassRules.CombatRange;
            foreach (var target in Targets(player.Position))
                if ((target.Position - player.Position).LengthSquared <= reach) return true;
            return false;
        }

        public bool InCombat(int playerId) => InCombat(FindPlayer(playerId));

        // Puts a skill on auto or takes it off. Only a known skill of the player's classes that ClassRules.CanAuto allows
        // goes on; any comes off.
        public bool SetAutoSkill(int playerId, SkillDefinition skill, bool on)
        {
            var player = FindPlayer(playerId);
            if (player == null || skill == null) return false;
            if (on && (!ClassRules.CanAuto(skill) || !player.Knows(skill) || !ClassRules.AllSkillsFor(player.Classes).Contains(skill))) return false;
            player.SetAuto(skill, on);
            return true;
        }

        // Keeps the slots as they are (the person's, for a druid in a form) and their auto skills as layout index.
        public bool SaveSkillSet(int playerId, int index)
        {
            var player = FindPlayer(playerId);
            if (player == null || index < 0 || index >= ClassRules.SkillSets) return false;
            var natural = ClassRules.AllSkillsFor(player.Classes);
            var slots = player.HomeOrder.Where(i => i >= 0 && i < natural.Count).Select(i => natural[i]).ToList();
            player.SetSkillSet(index, new SkillSet(slots, player.AutoSkills));
            return true;
        }

        // Puts a kept layout back: its skills in the slots, those still known (the defaults fill the rest), and its auto
        // skills on auto. Only out of a fight (InCombat); in one the screen flips between the rows only.
        public bool LoadSkillSet(int playerId, int index)
        {
            var player = FindPlayer(playerId);
            if (player == null || player.IsDead || index < 0 || index >= ClassRules.SkillSets) return false;
            var set = player.SkillSets[index];
            if (set == null || InCombat(player)) return false;
            var natural = ClassRules.AllSkillsFor(player.Classes);
            var order = set.Slots.Where(s => player.Knows(s) && !s.IsPassive && !s.IsFormSkill).Select(s => natural.IndexOf(s)).Where(i => i >= 0).Distinct().ToList();
            // A set kept with fewer skills known than now: the defaults fill its empty slots (a short order is not kept).
            var defaults = ClassRules.SkillsFor(player.Classes, player.Knows).Select(s => natural.IndexOf(s)).Where(i => i >= 0 && !order.Contains(i));
            order.AddRange(defaults.Take(Math.Max(0, ClassRules.SkillSlots - order.Count)));
            player.ChangeKit(player.Classes, order);
            foreach (var skill in player.AutoSkills.ToList()) player.SetAuto(skill, false);
            foreach (var skill in set.Auto) SetAutoSkill(player.Id, skill, true);
            return true;
        }

        // Uses each of the player's auto skills in the slots that is ready, not running already and paid for, while they
        // are in a fight: the way they face, as a tap would. A buff switched on and off (저격 자세) is only switched on.
        void UseAutoSkills(Player player)
        {
            if (player.AutoSkills.Count == 0 || player.IsDead || player.Held) return;
            bool? fighting = null;
            for (int slot = 0; slot < player.Skills.Count; slot++)
            {
                var skill = player.Skills[slot];
                if (!player.IsAuto(skill) || player.CooldownTicks(slot) > 0 || player.HasBuff(slot) || player.Mana < player.ManaCost(skill)) continue;
                fighting ??= InCombat(player);
                if (!fighting.Value) return;
                UseSkill(player.Id, slot, default);
            }
        }

        // Puts back the auto skills and the kept layouts a character save had, by skill id; unknown ids are dropped.
        public static void RestoreSkillLayout(Player player, ClassData classes, IEnumerable<string> auto, IReadOnlyList<(IReadOnlyList<string> Slots, IReadOnlyList<string> Auto)> sets)
        {
            if (player == null) return;
            SkillDefinition Find(string id) => classes?.Skills.FirstOrDefault(s => s.Id == id);
            var natural = ClassRules.AllSkillsFor(player.Classes);
            foreach (var skill in (auto ?? Enumerable.Empty<string>()).Select(Find))
                if (skill != null && ClassRules.CanAuto(skill) && player.Knows(skill) && natural.Contains(skill)) player.SetAuto(skill, true);
            for (int i = 0; i < Math.Min(ClassRules.SkillSets, sets?.Count ?? 0); i++)
            {
                if (sets[i].Slots == null || sets[i].Slots.Count == 0) continue;
                player.SetSkillSet(i, new SkillSet(sets[i].Slots.Select(Find), (sets[i].Auto ?? Array.Empty<string>()).Select(Find)));
            }
        }
    }
}
