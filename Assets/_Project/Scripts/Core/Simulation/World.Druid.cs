using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // A druid's timers (World.Druid.cs): the host's alone; the form is sent (PlayerFlags, the mechanic).
    public sealed class DruidState
    {
        // A treant's or a dragon's ticks left (the ultimates' forms), and the treant's mending clock.
        internal int FormTicks;
        internal int AuraBeat;

        internal void Clear()
        {
            FormTicks = 0;
            AuraBeat = 0;
        }
    }

    // The druid's forms (Docs/ClassW2/druid.md): their numbers and their basic attacks.
    public static class DruidForms
    {
        public const byte Person = 0;
        public const byte Wolf = 1;
        public const byte Bear = 2;
        public const byte Treant = 3;
        public const byte Dragon = 4;

        public const int WolfMove = 25;
        public const int WolfAttackSpeed = 30;
        public const int SwiftWolfMove = 15;
        public const int BearHealth = 40;
        public const int CaveBearHealth = 20;
        public const int BearArmor = 50;
        public const int BearMove = -10;
        public const int TreantHealth = 30;
        public const int TreantMove = -20;
        public const int DragonDamage = 60;

        public static string Name(int form) => form switch
        {
            Wolf => "늑대",
            Bear => "곰",
            Treant => "나무 정령",
            Dragon => "용",
            _ => "사람",
        };

        static readonly BasicAttack Claws = new BasicAttack(BasicAttackKind.Swing, "발톱");
        static readonly BasicAttack Paws = new BasicAttack(BasicAttackKind.Swing, "앞발", arc: 150, push: 1.5f);
        static readonly BasicAttack Breath = new BasicAttack(BasicAttackKind.Swing, "불길", reach: 3, arc: 60);

        public static BasicAttack AttackOf(int form) => form switch
        {
            Wolf => Claws,
            Bear => Paws,
            Treant => Paws,
            Dragon => Breath,
            _ => null,
        };

        // What the form adds to the player's numbers (Player.RefreshStats), its forks' with it.
        internal static IEnumerable<Modifier> ModifiersFor(Player player)
        {
            switch (player.Form)
            {
                case Wolf:
                    var wolf = World.KnownSkill(player, SkillRuleNames.WolfForm);
                    bool swift = wolf != null && player.Forked(wolf, SkillForkRules.SwiftWolf);
                    yield return new Modifier(StatType.MoveSpeed, ModifierKind.Increased, WolfMove + (swift ? SwiftWolfMove : 0));
                    yield return new Modifier(StatType.AttackSpeed, ModifierKind.Increased, WolfAttackSpeed);
                    break;
                case Bear:
                    var bear = World.KnownSkill(player, SkillRuleNames.BearForm);
                    bool cave = bear != null && player.Forked(bear, SkillForkRules.CaveBear);
                    yield return new Modifier(StatType.MaxHealth, ModifierKind.Increased, BearHealth + (cave ? CaveBearHealth : 0));
                    yield return new Modifier(StatType.Armor, ModifierKind.Increased, BearArmor);
                    yield return new Modifier(StatType.MoveSpeed, ModifierKind.Increased, BearMove);
                    break;
                case Treant:
                    yield return new Modifier(StatType.MaxHealth, ModifierKind.Increased, TreantHealth);
                    yield return new Modifier(StatType.MoveSpeed, ModifierKind.Increased, TreantMove);
                    break;
                case Dragon:
                    yield return new Modifier(StatType.Damage, ModifierKind.More, DragonDamage);
                    break;
            }
        }

        // The form's own basic attack in place of the weapon's: a beast's strikes melee, a dragon's burns.
        internal static void Strike(Player player, PlayerStats stats)
        {
            var attack = AttackOf(player.Form);
            if (attack == null) return;
            stats.Attack = attack;
            stats.AttackTags = stats.WithEnchant((player.Form == Dragon ? SkillTag.Fire : SkillTag.Melee) | stats.GrantedTags);
        }
    }

    // The druid (W2, Docs/ClassW2/druid.md): a wolf or a bear with their own slots, a treant or a dragon a while.
    public partial class World
    {
        public const float FormSeconds = 1.5f;
        public const float ClawPoisonShare = 1f;
        public const float RootPoisonShare = 1.5f;
        const float MaulBossSlow = 0.4f;
        const float RootBossSlow = 0.5f;
        public const float BloodWolfHeal = 0.03f;
        public const float ThickHideLess = 0.3f;
        public const float SpikedHideShare = 0.3f;
        public const float TreantLess = 0.4f;
        public const float TreantMend = 0.02f;
        public const float TreantTauntSeconds = 3f;

        static bool IsDruid(Player player) => player?.Mechanic?.Id == ClassMechanics.Forms;

        internal static SkillDefinition KnownSkill(Player player, string rule) => KnownRule(player, rule);

        // The druid's form skills of a form, the shift first: what its slots hold (only those known).
        static List<SkillDefinition> FormKit(Player player, SkillDefinition shift, byte form) =>
            new[] { shift }.Concat(ClassRules.AllSkillsFor(player.Classes).Where(s => s.Form == form && player.Knows(s))).Take(ClassRules.SkillSlots).ToList();

        void SetForm(Player player, byte form)
        {
            player.Form = form;
            if (IsDruid(player)) player.MechanicValue = form;
            player.RefreshStats();
        }

        // A form's shift used again in that form: back to a person, free (UseSkill, before the mana).
        bool ShiftBack(Player player, SkillDefinition skill, int slot)
        {
            if (!((skill.Rule == SkillRuleNames.WolfForm && player.Form == DruidForms.Wolf)
                || (skill.Rule == SkillRuleNames.BearForm && player.Form == DruidForms.Bear))) return false;
            player.EndForm();
            int at = player.Skills.ToList().IndexOf(skill);
            if (at >= 0) player.SetCooldown(at, Ticks(FormSeconds));
            _events.Add(new SimEvent(SimEventType.SkillUsed, player.Id, target: skill.Index + 1, amount: Math.Max(0, at), critical: true, direction: player.Facing));
            return true;
        }

        // A treant or a dragon shifts into no wolf or bear; a dragon brings no rain.
        bool CanUseDruid(Player player, SkillDefinition skill)
        {
            if (skill.Class?.Id != "druid") return true;
            if (player.Form >= DruidForms.Treant && (skill.Rule == SkillRuleNames.WolfForm || skill.Rule == SkillRuleNames.BearForm)) return false;
            if (player.Form == DruidForms.Dragon && skill.Rule == SkillRuleNames.RegrowthRain) return false;
            return true;
        }

        bool PerformDruid(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            switch (skill.Rule)
            {
                case SkillRuleNames.WolfForm:
                    Shift(player, skill, DruidForms.Wolf);
                    return true;
                case SkillRuleNames.BearForm:
                    Shift(player, skill, DruidForms.Bear);
                    TauntAround(player, player.RadiusOf(skill), player.DurationFor(skill));
                    return true;
                case SkillRuleNames.RegrowthRain:
                    Rain(player, skill, slot);
                    return true;
                case SkillRuleNames.Claw:
                    Claw(player, skill, slot);
                    return true;
                case SkillRuleNames.Maul:
                    Maul(player, skill, slot);
                    return true;
                case SkillRuleNames.EntanglingRoots:
                    Roots(player, skill, slot, aim);
                    return true;
                case SkillRuleNames.PackHowl:
                    var modifiers = skill.Modifiers.Concat(player.ForkOf(skill)?.Modifiers ?? Array.Empty<Modifier>()).ToList();
                    foreach (var ally in AlliesAround(player, player.Position, player.RadiusOf(skill))) Bless(ally, "pack_howl", modifiers, player.DurationFor(skill), 1);
                    _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
                    return true;
                case SkillRuleNames.AncientTreant:
                case SkillRuleNames.DragonAwakening:
                    if (player.Form != DruidForms.Person) player.EndForm();
                    bool treant = skill.Rule == SkillRuleNames.AncientTreant;
                    SetForm(player, treant ? DruidForms.Treant : DruidForms.Dragon);
                    player.Druid.FormTicks = player.DurationFor(skill);
                    player.Druid.AuraBeat = TicksPerSecond;
                    if (treant) TauntAround(player, player.RadiusOf(skill), Ticks(TreantTauntSeconds));
                    _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
                    return true;
            }
            return false;
        }

        // Into a wolf or a bear: its slots in place of the person's (Player.SwapKit). From the other beast, through a person.
        void Shift(Player player, SkillDefinition shift, byte form)
        {
            if (player.Form != DruidForms.Person) player.EndForm();
            player.Form = form;
            player.SwapKit(FormKit(player, shift, form));
            int at = player.Skills.ToList().IndexOf(shift);
            if (at >= 0) player.SetCooldown(at, Ticks(FormSeconds));
            SetForm(player, form);
        }

        // The monsters around come for the player a while; bosses for half as long.
        void TauntAround(Player player, float reach, int ticks)
        {
            foreach (var enemy in _enemies.Where(e => !e.IsDead && !e.Away && Vec2.Distance(e.Position, player.Position) <= reach + e.Definition.Radius).ToList())
                Taunt(enemy, player.Id, ticks);
            foreach (var boss in _bosses.Where(b => !b.IsDead && Vec2.Distance(b.Meet(player.Position), player.Position) <= reach + b.Definition.Radius).ToList())
                Taunt(boss, player.Id, Math.Max(1, (int)(ticks * BossTauntShare)));
        }

        // 재생의 비: the druid and allies around mend a share of their most health over the skill's seconds.
        void Rain(Player player, SkillDefinition skill, int slot)
        {
            int ticks = player.DurationFor(skill);
            float seconds = Math.Max(1, ticks / (float)TicksPerSecond);
            // The sheet's share over its seconds; 긴 비 (longer) mends as much a second for longer.
            float total = skill.Damage / 100f * seconds / Math.Max(1, skill.Duration);
            foreach (var ally in AlliesAround(player, player.Position, player.RadiusOf(skill)))
            {
                ally.RenewFrom = player.Id;
                ally.RenewTicks = ticks;
                ally.RenewShare = total / seconds;
            }
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
        }

        void Claw(Player player, SkillDefinition skill, int slot)
        {
            float reach = player.RadiusOf(skill);
            var at = player.Position + player.Facing * (reach * 0.5f);
            bool rending = player.Forked(skill, SkillForkRules.RendingClaw);
            int count = Math.Max(1, player.CountOf(skill));
            for (int i = 0; i < count; i++)
            {
                float damage = RollSkill(player, skill, out bool critical);
                var struck = rending && i == 0 ? EnemiesAround(player, at, reach) : null;
                HitArea(player, at, reach, damage, critical, slot + 1, player.ContextFor(skill), knockback: false);
                if (struck != null) foreach (int id in struck) if (TargetAt(id) != null) Poison(player, id, damage * ClawPoisonShare, slot + 1, false);
            }
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: at));
        }

        void Maul(Player player, SkillDefinition skill, int slot)
        {
            float reach = player.RadiusOf(skill);
            float damage = RollSkill(player, skill, out bool critical);
            HitArea(player, player.Position, reach, damage, critical, slot + 1, player.ContextFor(skill));
            Hold(player, player.Position, reach, player.DurationFor(skill), MaulBossSlow);
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
        }

        void Roots(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            Vec2 offset = aim.IsFinite && aim.Length > 1f ? aim : player.Facing * skill.Range * 0.5f;
            if (offset.Length > skill.Range) offset = offset.Normalized * skill.Range;
            var at = player.Position + offset;
            float reach = player.RadiusOf(skill);
            float damage = RollSkill(player, skill, out bool critical);
            var struck = EnemiesAround(player, at, reach);
            HitArea(player, at, reach, damage, critical, slot + 1, player.ContextFor(skill), knockback: false);
            Hold(player, at, reach, player.DurationFor(skill), RootBossSlow);
            if (player.Forked(skill, SkillForkRules.ThornRoots))
                foreach (int id in struck) if (TargetAt(id) != null) Poison(player, id, damage * RootPoisonShare, slot + 1, false);
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: at));
        }

        // Stuns the monsters around a spot; bosses are slowed instead.
        void Hold(Player player, Vec2 at, float reach, int ticks, float bossSlow)
        {
            foreach (var enemy in _enemies.Where(e => !e.IsDead && !e.Away && Vec2.Distance(e.Position, at) <= reach + e.Definition.Radius))
                enemy.Afflictions.StunTicks = Math.Max(enemy.Afflictions.StunTicks, ticks);
            foreach (var boss in _bosses.Where(b => !b.IsDead && Vec2.Distance(b.Meet(at), at) <= reach + b.Definition.Radius).ToList())
                SlowBoss(boss, bossSlow, ticks / (float)TicksPerSecond);
        }

        // A blow on a druid (HurtPlayer, after the berserker's): 두꺼운 가죽 and the treant take less; 가시 가죽 answers.
        int DruidTaken(Player player, int source, int amount)
        {
            if (!IsDruid(player) || amount <= 0) return amount;
            float taken = amount;
            int hide = BuffOn(player, SkillRuleNames.ThickHide);
            if (hide >= 0)
            {
                taken *= 1 - ThickHideLess;
                if (source != 0 && player.Forked(player.Skills[hide], SkillForkRules.SpikedHide)) GiveBack(player, source, amount * SpikedHideShare);
            }
            if (player.Form == DruidForms.Treant) taken *= 1 - TreantLess;
            return Math.Max(1, (int)MathF.Round(taken));
        }

        // A kill by the player: 피 맛 mends a wolf.
        void DruidKill(Player player)
        {
            if (!IsDruid(player) || player.Form != DruidForms.Wolf) return;
            var wolf = KnownRule(player, SkillRuleNames.WolfForm);
            if (wolf != null && player.Forked(wolf, SkillForkRules.BloodWolf)) HealPlayer(player, player.Stats.MaxHealth * BloodWolfHeal);
        }

        // Every tick: a treant mends those around it each second; a treant or a dragon goes back to a person in time.
        void UpdateDruid()
        {
            foreach (var player in _players)
            {
                if (player.Form < DruidForms.Treant || player.IsDead) continue;
                var state = player.Druid;
                if (player.Form == DruidForms.Treant && --state.AuraBeat <= 0)
                {
                    state.AuraBeat = TicksPerSecond;
                    float reach = player.Ultimate != null ? player.RadiusOf(player.Ultimate) : 6;
                    foreach (var ally in AlliesAround(player, player.Position, reach)) HealPlayer(ally, ally.Stats.MaxHealth * TreantMend);
                }
                if (--state.FormTicks <= 0) player.EndForm();
            }
        }

        internal static void ClearDruid(Player player)
        {
            if (player.Form != DruidForms.Person) player.EndForm();
            player.Druid.Clear();
        }
    }
}
