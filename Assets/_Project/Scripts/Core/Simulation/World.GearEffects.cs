using System;

namespace Game.Core
{
    // What gear does besides its stats (Docs/Gear.md, 특이 기능; the effects are GearEffects, summed in PlayerStats):
    // a ward when rolling, heals and mana for kills, blows given back, more damage at low health, on a full or burning
    // or chilled target and while warded, and burns from critical hits. What only cores give (GearCore) is here too. Only the host's simulation runs them.
    public sealed partial class World
    {
        // Gear has one ward (the biggest worn) and one way to raise it.
        void RaiseWard(Player player, WardTrigger trigger)
        {
            var effects = player.Stats.Effects;
            if (effects.WardShare <= 0 || effects.WardOn != trigger || player.WardCooldown > 0) return;
            player.Ward = player.Stats.MaxHealth * effects.WardShare / 100f;
            player.WardTicks = Ticks(Math.Max(0.1f, effects.WardSeconds));
            player.WardCooldown = Ticks(effects.WardCooldown);
        }

        static void UpdateWard(Player player)
        {
            if (player.WardCooldown > 0) player.WardCooldown--;
            if (player.WardTicks > 0 && --player.WardTicks == 0) player.Ward = 0;
            if (player.SwapWardTicks > 0 && --player.SwapWardTicks == 0) player.SwapWard = 0;
        }

        // How long after the last blow given or taken a fight still goes on.
        const float FightGap = 5;
        const float StillTime = 1;

        void UpdateGear(Player player)
        {
            if (Vec2.Distance(player.StillAt, player.Position) > 1e-3f) player.StillSince = Tick;
            player.StillAt = player.Position;
            if (player.RollHasteTicks > 0) player.RollHasteTicks--;
            if (player.SteadyTicks > 0 && --player.SteadyTicks == 0) player.SteadyHits = 0;
        }

        // A basic attack of the player's landed, on however many.
        void GearStruck(Player player)
        {
            var effects = player.Stats.Effects;
            if (effects.HitGuard > 0)
            {
                player.SteadyHits++;
                player.SteadyTicks = Ticks(effects.HitGuardSeconds);
            }
            if (effects.WardShare > 0 && effects.WardOn == WardTrigger.Hits && ++player.WardHits >= effects.WardAt)
            {
                player.WardHits = 0;
                RaiseWard(player, WardTrigger.Hits);
            }
        }

        // A blow took this much of the player's health: a heavy one raises the ward, and its striker is slowed.
        void GearHurt(Player player, int source, int amount)
        {
            var effects = player.Stats.Effects;
            if (!effects.Any) return;
            Fought(player);
            if (amount > player.Stats.MaxHealth * effects.WardAt / 100f) RaiseWard(player, WardTrigger.Hurt);
            if (effects.HurtChill <= 0 || source == 0) return;
            var slowed = FindEnemy(source)?.Afflictions ?? FindBoss(source)?.Afflictions;
            if (slowed != null) slowed.ChillTicks = Math.Max(slowed.ChillTicks, Ticks(effects.HurtChill));
        }

        void Fought(Player player)
        {
            if (Tick - player.FightLast > Ticks(FightGap)) player.FightSince = Tick;
            player.FightLast = Tick;
        }

        // The monsters within GearEffects.NearTiles of the player, a boss being one; counted once a tick.
        int NearOf(Player player)
        {
            if (player.NearTick == Tick) return player.NearCount;
            int count = 0;
            foreach (var enemy in _enemies)
                if (!enemy.IsDead && !enemy.Away && Vec2.Distance(enemy.Position, player.Position) <= GearEffects.NearTiles + enemy.Definition.Radius) count++;
            foreach (var boss in _bosses)
                if (!boss.IsDead && boss.State != BossState.Dormant && Vec2.Distance(boss.Meet(player.Position), player.Position) <= GearEffects.NearTiles + boss.Definition.Radius) count++;
            player.NearTick = Tick;
            return player.NearCount = count;
        }

        // Percent more damage for what the player is in the middle of.
        float GearMoment(Player player, GearEffects effects, SkillTag tags)
        {
            float more = 0;
            if (effects.NearMore > 0) more += Math.Min(effects.NearMoreMost, effects.NearMore * NearOf(player));
            if (effects.ManaMore > 0 && player.Mana > player.Stats.MaxMana * effects.ManaMoreAbove / 100f) more += effects.ManaMore;
            if (effects.RollMore > 0 && player.RolledTick >= 0 && Tick - player.RolledTick <= Ticks(effects.RollMoreSeconds)) more += effects.RollMore;
            if (effects.FightMore > 0) more += Math.Min(effects.FightMoreMost, effects.FightMore * ((Tick - player.FightSince) / Ticks(effects.FightMoreSeconds)));
            if (effects.SummonMore > 0 && (tags & SkillTag.Summon) != 0) more += effects.SummonMore;
            return more;
        }

        // Percent less of a blow for what the player is in the middle of.
        float GearGuard(Player player, GearEffects effects)
        {
            float less = 0;
            if (effects.StillGuard > 0 && Tick - player.StillSince >= Ticks(StillTime)) less += effects.StillGuard;
            if (effects.NearGuard > 0) less += Math.Min(effects.NearGuardMost, effects.NearGuard * NearOf(player));
            if (effects.LowGuard > 0 && player.Health < player.Stats.MaxHealth * effects.LowGuardBelow / 100f) less += effects.LowGuard;
            if (effects.HitGuard > 0) less += Math.Min(effects.HitGuardMost, effects.HitGuard * player.SteadyHits);
            return less;
        }

        // What of a blow the ward takes, as it was struck: neither armor nor any lessening helps it (Docs/CraftingCombos.md 3.5).
        static float WardHolds(Player player, float damage)
        {
            if (player.Ward <= 0 || damage <= 0) return 0;
            float held = Math.Min(player.Ward, damage);
            player.Ward -= held;
            if (player.Ward <= 0)
            {
                player.Ward = 0;
                player.WardTicks = 0;
            }
            return held;
        }

        // What got past the ward and the armor as gear changes it: less at low health. Gives part of the whole blow (with
        // what the ward took) back to the monster or boss that struck (thorns). bare: what a core lessens does not count,
        // against an ultimate or behind a ward (Docs/CraftingCombos.md 3.5).
        int GearTaken(Player player, int source, int amount, int whole, bool bare)
        {
            var effects = player.Stats.Effects;
            if (!effects.Any) return amount;
            float factor = effects.TakenFactor(player.Health, player.Stats.MaxHealth);
            if (effects.Thorns > 0 && source != 0) GiveBack(player, source, whole * factor * effects.Thorns / 100f);
            if (!bare) factor *= 1 - GearGuard(player, effects) / 100f;
            return Math.Max(0, (int)MathF.Round(amount * factor));
        }

        void GiveBack(Player player, int source, float damage)
        {
            if (damage < 1) return;
            var enemy = FindEnemy(source);
            if (enemy != null && !enemy.IsDead)
            {
                HitEnemy(player, enemy, damage, false, player.Position, SkillTag.None, knockback: false, thorns: true);
                return;
            }
            var boss = FindBoss(source);
            if (boss != null && !boss.IsDead) HitBoss(player, boss, damage, false, SkillTag.None, thorns: true);
        }

        // How much more a blow of the player's deals on this target for their gear.
        float GearDealt(Player player, float health, float maxHealth, Afflictions afflictions, SkillTag tags)
        {
            var effects = player.Stats.Effects;
            if (!effects.Any) return 1;
            Fought(player);
            // Stacked as 업화의 군주 asks: enough stacks, or a burn that has none (no pyromancer lit it).
            bool stacked = effects.VsStacked > 0 && afflictions.Burning
                && (afflictions.BurnStacks >= effects.VsStackedAt || afflictions.BurnStacks == 0);
            return effects.DealtFactor(player.Health, player.Stats.MaxHealth, player.Ward > 0 || player.SwapWard > 0, health >= maxHealth, afflictions.Burning, afflictions.Chilled, stacked,
                afflictions.Paralyzed, afflictions.Burning && afflictions.Chilled && afflictions.Shocked, afflictions.MarkStacks >= Afflictions.MaxMark,
                IsBerserker(player), IsBerserker(player) && player.MechanicValue >= ClassMechanics.RageMax, GearMoment(player, effects, tags));
        }

        // 업화의 군주's crit stacks with no pyromancer about: each stack a burn of this share of the hit.
        const float CritStackBurn = 0.1f;

        // After a blow of the player's landed: a critical hit's burn and chill.
        void GearAfterHit(Player player, Afflictions afflictions, int dealt, bool critical)
        {
            var effects = player.Stats.Effects;
            if (critical && effects.CritBurn > 0 && dealt > 0) afflictions.Burn(dealt * effects.CritBurn / 100f, Ticks(BurnSeconds), player.Id);
            if (critical && effects.CritStacks > 0 && dealt > 0)
            {
                if (PyromancerAbout)
                {
                    afflictions.Stack(effects.CritStacks, StackBiteOf(player), Ticks(StackSeconds), player.Id);
                    ShowStacks(player, afflictions.BurnStacks);
                }
                else afflictions.Burn(dealt * effects.CritStacks * CritStackBurn, Ticks(BurnSeconds), player.Id);
            }
            // 영구 동토: with a cryomancer about the crit adds a frost stack instead (World.CritFrost), else it chills.
            if (critical && effects.CritChill > 0 && dealt > 0 && !CryomancerAbout)
                afflictions.ChillTicks = Math.Max(afflictions.ChillTicks, Ticks(effects.CritChill));
        }

        // The player felled something: heals and mana for the kill.
        static void GearKill(Player player)
        {
            var effects = player.Stats.Effects;
            if (player.IsDead || !effects.Any) return;
            if (effects.KillHeal > 0) player.Health = Math.Min(player.Stats.MaxHealth, player.Health + Healed(player, player.Stats.MaxHealth * effects.KillHeal / 100f));
            if (effects.KillMana > 0) player.Mana = Math.Min(player.Stats.MaxMana, player.Mana + effects.KillMana);
        }
    }
}
