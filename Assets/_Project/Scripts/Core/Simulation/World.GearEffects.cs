using System;
using System.Linq;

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
            if (player.AgainTicks > 0 && --player.AgainTicks == 0) player.AgainHits = 0;
            player.SignNear = player.Stats.Effects.SignHaste > 0 && SignNear(player);
            if (player.StoodFor != 0 && FightOver(player.StoodFor)) player.StoodFor = 0;
        }

        // How near a monster winding up a blow has to be for its sign to quicken the player; a boss they fight, anywhere.
        const float SignTiles = 8;

        bool SignNear(Player player)
        {
            foreach (var boss in _bosses)
                if (!boss.IsDead && boss.CountedFor.Contains(player.Id) && WindingUp(boss)) return true;
            foreach (var enemy in _enemies)
                if (!enemy.IsDead && !enemy.Away && WindingUp(enemy) && Vec2.Distance(enemy.Position, player.Position) <= SignTiles) return true;
            return false;
        }

        // Another player standing within so many tiles; what anyone called does not count.
        bool FellowNear(Player player, float tiles)
        {
            foreach (var other in _players)
                if (other.Id != player.Id && !other.IsDead && Vec2.Distance(other.Position, player.Position) <= tiles) return true;
            return false;
        }

        // Skills in a row on one target are apart by this at the most.
        const float SkillRowGap = 6;

        // A skill begins: what its mana gives a ward, which hits are this use's, and what the next blows gain.
        void GearSkill(Player player, SkillDefinition skill, int slot)
        {
            var effects = player.Stats.Effects;
            if (!effects.Any) return;
            player.UseOfCause[slot + 1] = ++player.SkillUses;
            if (effects.SkillStrike > 0) player.StrikeReady = true;
            if (effects.ThreeSkills <= 0) return;
            if (player.LastSkill >= 0 && player.SkillBefore >= 0 && skill.Index != player.LastSkill && skill.Index != player.SkillBefore && player.LastSkill != player.SkillBefore)
            {
                // Three different ones: the next three begin anew.
                player.ThreeUntil = Tick + Ticks(effects.ThreeSkillsSeconds);
                player.LastSkill = player.SkillBefore = -1;
                return;
            }
            player.SkillBefore = player.LastSkill;
            player.LastSkill = skill.Index;
        }

        // A skill's mana is paid: part of it stands before the player (spend_ward), up to a share of their health.
        static void GearSpend(Player player, float mana)
        {
            var effects = player.Stats.Effects;
            if (effects.WardShare <= 0 || effects.WardOn != WardTrigger.Spend || mana <= 0) return;
            player.Ward = Math.Min(player.Stats.MaxHealth * effects.WardShare / 100f, player.Ward + mana * effects.WardAt / 100f);
            player.WardTicks = Ticks(effects.WardSeconds);
        }

        // The first basic attack after a skill (skill_strike); spent by the attack that strikes or flies.
        static float StrikeMore(Player player) => player.StrikeReady ? 1 + player.Stats.Effects.SkillStrike / 100f : 1;

        // Percent more for skills in a row on one target: each use counts once, however often it strikes.
        float SkillsInRow(Player player, GearEffects effects, int target, int cause)
        {
            if (target == 0 || cause < 1 || cause > ClassRules.UltimateSlot + 1 || !player.UseOfCause.TryGetValue(cause, out int use)) return 0;
            bool known = player.SkillRow.TryGetValue(target, out var row);
            if (!known || row.Use != use)
            {
                if (!known && player.SkillRow.Count > 40) player.SkillRow.Clear();
                row = (known && Tick - row.At <= Ticks(SkillRowGap) ? row.Count + 1 : 0, use, Tick);
            }
            else row.At = Tick;
            player.SkillRow[target] = row;
            return Math.Min(effects.SameMoreMost, effects.SameMore * row.Count);
        }

        // Health back for what the player is in the middle of: monsters crowding them, or what they have lost.
        float GearMend(Player player)
        {
            var effects = player.Stats.Effects;
            float amount = 0;
            if (effects.NearHeal > 0 && NearOf(player) >= effects.NearHealAt) amount += player.Stats.MaxHealth * effects.NearHeal / 100f * TickSeconds;
            if (effects.LostHeal > 0 && ++player.LostHealTicks >= Ticks(effects.LostHealSeconds))
            {
                player.LostHealTicks = 0;
                amount += (player.Stats.MaxHealth - player.Health) * effects.LostHeal / 100f;
            }
            return amount;
        }

        // How long nothing harms one who just stood their last: a flurry's next blow would fell them at once.
        const float LastStandGuard = 0.5f;

        // A deadly blow in a boss fight leaves the player at 1, so many times a fight (last_stand).
        void StandLast(Player player)
        {
            var effects = player.Stats.Effects;
            if (player.Health > 0 || effects.LastStand <= 0) return;
            var boss = _bosses.FirstOrDefault(b => !b.IsDead && b.State != BossState.Dormant && b.CountedFor.Contains(player.Id));
            if (boss == null) return;
            int fight = boss.IsSecond && boss.Twin != null ? boss.Twin.Id : boss.Id;
            if (player.StoodFor != fight)
            {
                player.StoodFor = fight;
                player.Stands = 0;
            }
            if (player.Stands >= effects.LastStand) return;
            player.Stands++;
            player.Health = 1;
            player.GuardTicks = Math.Max(player.GuardTicks, Ticks(LastStandGuard));
            TraitEvent(player, GearEffectKind.TraitLastStand, TraitPhase.Strike, player.Position, player.Facing, 1.2f, player.Id);
        }

        // A boss fight is over once the boss (and its twin) fell, or went back to sleep.
        bool FightOver(int id)
        {
            var boss = FindBoss(id);
            return boss == null || boss.State == BossState.Dormant || boss.IsDead && (boss.Twin == null || boss.Twin.IsDead);
        }

        const float SilkBeat = 0.25f;

        // Threads where the player rolled from: what walks on them is slowed. Not twice on one spot.
        void LaySilk(Player player, GearEffect silk)
        {
            if (_traitBlows.Any(b => b.Kind == GearEffectKind.TraitSilk && b.Player == player.Id && Vec2.Distance(b.Position, player.Position) <= b.Radius)) return;
            TraitEvent(player, GearEffectKind.TraitSilk, TraitPhase.Strike, player.Position, player.RollDirection, silk.A);
            Later(player, GearEffectKind.TraitSilk, 0, player.Position, player.RollDirection, silk.A, 0, false, Math.Max(1, (int)MathF.Round(silk.C / SilkBeat)), SilkBeat, silk.B);
        }

        // blow.Length: how many seconds the threads slow for.
        void SlowIn(TraitBlow blow)
        {
            int ticks = Ticks(blow.Length);
            foreach (var enemy in _enemies)
                if (!enemy.IsDead && !enemy.Away && Vec2.Distance(enemy.Position, blow.Position) <= blow.Radius + enemy.Definition.Radius)
                    enemy.Afflictions.ChillTicks = Math.Max(enemy.Afflictions.ChillTicks, ticks);
            foreach (var boss in _bosses)
                if (!boss.IsDead && !boss.Invulnerable && boss.State != BossState.Dormant && Vec2.Distance(boss.Meet(blow.Position), blow.Position) <= blow.Radius + boss.Definition.Radius)
                    boss.Afflictions.ChillTicks = Math.Max(boss.Afflictions.ChillTicks, ticks);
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
        void GearHurt(Player player, int source, int cause, int amount)
        {
            var effects = player.Stats.Effects;
            if (!effects.Any) return;
            Fought(player);
            player.LastHurt = Tick;
            if (effects.UltimateMore > 0 && HitKindOf(source, cause) is HitKind.Ultimate or HitKind.Doom) player.LastUltimate = Tick;
            if (effects.AgainGuard > 0)
            {
                player.AgainHits++;
                player.AgainTicks = Ticks(effects.AgainGuardSeconds);
            }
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

        // Percent more damage for what the player, and the one they strike (health: its share left), is in the middle of.
        float GearMoment(Player player, GearEffects effects, SkillTag tags, object target, float health, Afflictions afflictions, int cause)
        {
            float more = 0;
            if (effects.NearMore > 0) more += Math.Min(effects.NearMoreMost, effects.NearMore * NearOf(player));
            if (effects.ManaMore > 0 && player.Mana > player.Stats.MaxMana * effects.ManaMoreAbove / 100f) more += effects.ManaMore;
            if (effects.RollMore > 0 && player.RolledTick >= 0 && Tick - player.RolledTick <= Ticks(effects.RollMoreSeconds)) more += effects.RollMore;
            if (effects.FightMore > 0) more += Math.Min(effects.FightMoreMost, effects.FightMore * ((Tick - player.FightSince) / Ticks(effects.FightMoreSeconds)));
            if (effects.SummonMore > 0 && (tags & SkillTag.Summon) != 0) more += effects.SummonMore;
            if (effects.HurtMore > 0 && Tick - player.LastHurt <= Ticks(effects.HurtMoreSeconds)) more += effects.HurtMore;
            if (effects.CalmMore > 0 && Tick - player.LastHurt >= Ticks(effects.CalmMoreSeconds)) more += effects.CalmMore;
            if (effects.UltimateMore > 0 && Tick - player.LastUltimate <= Ticks(effects.UltimateMoreSeconds)) more += effects.UltimateMore;
            if (effects.HighMore > 0 && player.Health > player.Stats.MaxHealth * effects.HighMoreAbove / 100f) more += effects.HighMore;
            if (effects.ThreeSkills > 0 && Tick < player.ThreeUntil) more += effects.ThreeSkills;
            if (effects.AllyMore > 0 && FellowNear(player, effects.AllyMoreTiles)) more += effects.AllyMore;
            if (effects.AloneMore > 0 && !FellowNear(player, effects.AloneMoreTiles)) more += effects.AloneMore;
            if (effects.VsWinding > 0 && WindingUp(target)) more += effects.VsWinding;
            if (effects.VsHeld > 0 && Hindered(afflictions)) more += effects.VsHeld;
            if (effects.VsGroggy > 0 && target is Boss boss && boss.State == BossState.Groggy) more += effects.VsGroggy;
            if (effects.VsLow > 0 && health < effects.VsLowBelow / 100f) more += effects.VsLow;
            if (effects.SameMore > 0) more += SkillsInRow(player, effects, IdOf(target), cause);
            return more;
        }

        // Slowed or bound, whatever did it.
        static bool Hindered(Afflictions on) => on.Chilled || on.Snared || on.Rooted || on.Frozen || on.Stunned || on.Paralyzed || on.Slowed || on.Held;

        // Percent less of a blow for what the player is in the middle of.
        float GearGuard(Player player, GearEffects effects, int source)
        {
            float less = 0;
            if (effects.StillGuard > 0 && Tick - player.StillSince >= Ticks(StillTime)) less += effects.StillGuard;
            if (effects.NearGuard > 0) less += Math.Min(effects.NearGuardMost, effects.NearGuard * NearOf(player));
            if (effects.LowGuard > 0 && player.Health < player.Stats.MaxHealth * effects.LowGuardBelow / 100f) less += effects.LowGuard;
            if (effects.HitGuard > 0) less += Math.Min(effects.HitGuardMost, effects.HitGuard * player.SteadyHits);
            if (effects.AgainGuard > 0) less += Math.Min(effects.AgainGuardMost, effects.AgainGuard * player.AgainHits);
            if (effects.AllyGuard > 0 && FellowNear(player, effects.AllyGuardTiles)) less += effects.AllyGuard;
            if (effects.AloneGuard > 0 && !FellowNear(player, effects.AloneGuardTiles)) less += effects.AloneGuard;
            if (effects.NearTake > 0 && StrikerNear(player, source)) less += effects.NearTake;
            if (effects.NextGuard > 0 && Tick >= player.NextGuardAt)
            {
                player.NextGuardAt = Tick + Ticks(effects.NextGuardSeconds);
                less += effects.NextGuard;
            }
            return less;
        }

        bool StrikerNear(Player player, int source)
        {
            if (source == 0) return false;
            if (FindEnemy(source) is Enemy enemy) return Vec2.Distance(enemy.Position, player.Position) <= GearEffects.NearTiles + enemy.Definition.Radius;
            return FindBoss(source) is Boss boss && Vec2.Distance(boss.Meet(player.Position), player.Position) <= GearEffects.NearTiles + boss.Definition.Radius;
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
            if (!bare && amount > 0) factor *= 1 - GearGuard(player, effects, source) / 100f;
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
        float GearDealt(Player player, object target, float health, float maxHealth, Afflictions afflictions, SkillTag tags, int cause)
        {
            var effects = player.Stats.Effects;
            if (!effects.Any) return 1;
            Fought(player);
            // Stacked as 업화의 군주 asks: enough stacks, or a burn that has none (no pyromancer lit it).
            bool stacked = effects.VsStacked > 0 && afflictions.Burning
                && (afflictions.BurnStacks >= effects.VsStackedAt || afflictions.BurnStacks == 0);
            return effects.DealtFactor(player.Health, player.Stats.MaxHealth, player.Ward > 0 || player.SwapWard > 0, health >= maxHealth, afflictions.Burning, afflictions.Chilled, stacked,
                afflictions.Paralyzed, afflictions.Burning && afflictions.Chilled && afflictions.Shocked, afflictions.MarkStacks >= Afflictions.MaxMark,
                IsBerserker(player), IsBerserker(player) && player.MechanicValue >= ClassMechanics.RageMax, GearMoment(player, effects, tags, target, maxHealth > 0 ? health / maxHealth : 1, afflictions, cause));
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
            if (effects.KillCool > 0) player.ShortenCooldowns(Ticks(effects.KillCool));
        }
    }
}
