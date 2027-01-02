using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // A necromancer's timers (World.Necromancer.cs): the host's alone; only the souls are sent (the mechanic).
    public sealed class NecromancerState
    {
        // 영혼 수확: ticks left, the beat clock, a beat's damage, its critical.
        internal int HarvestTicks;
        internal int HarvestBeat;
        internal float HarvestDamage;
        internal bool HarvestCritical;
        internal float HarvestReach;

        internal void Clear()
        {
            HarvestTicks = 0;
            HarvestBeat = 0;
            HarvestDamage = 0;
            HarvestCritical = false;
        }
    }

    // The necromancer (W2, Docs/ClassW2/necromancer.md): souls from the dead around, corpses that rise or burst, curses.
    public partial class World
    {
        public const float SoulReach = 8f;
        public const int BossSouls = 3;
        public const float CorpseSeconds = 10f;
        public const int CorpseCap = 16;
        public const float CorpseReach = 8f;
        public const int SkeletonCap = 3;
        public const int LordSkeletonCap = 5;
        public const float SkeletonHealthShare = 0.4f;
        public const float LordShare = 0.3f;
        public const float UndeadLordShare = 0.6f;
        public const float EndlessDeadSeconds = 40f;
        public const float BoneWarrior = 1.5f;
        public const float SkeletonMageReach = 5f;
        const float SoulHealth = 0.04f;
        const float RichSoulHealth = 0.06f;
        const float SoulMana = 0.03f;
        const float SharedSoulReach = 6f;
        const float PrisonBossSlow = 0.4f;
        const float WidePrisonReach = 2f;
        public const float CurseShare = 0.2f;
        const float EnfeebleBossSlow = 0.3f;
        const float EnfeebleBossSeconds = 2f;
        const float CurseReach = 8f;
        const float CorpseBlastReach = 6f;
        const float PlagueCorpseShare = 1f;
        public const float ArmorShare = 0.2f;
        public const float ArmorSoulShare = 0.03f;
        public const float SoulArmorShare = 0.06f;
        const float DrainWidth = 0.8f;
        public const float DrainShare = 0.15f;
        public const float HungryDrainShare = 0.3f;
        const float PlagueShare = 3f;
        const float ThickPlagueShare = 5f;
        const int SoulPlagueMost = 3;
        public const int ArmySkeletonMost = 12;
        public const int ArmySkeletonLeast = 4;
        const float ArmyReach = 10f;
        const float HarvestBeatSeconds = 0.5f;
        const float HarvestHeal = 0.2f;

        // Where monsters fell lately (the host's alone; no picture yet): skeletons rise from them and they burst.
        readonly List<(Vec2 At, int Ticks)> _corpses = new List<(Vec2, int)>();
        // 저주: the cursed, by id.
        readonly Dictionary<int, (int Owner, int Ticks, bool Souls)> _curses = new Dictionary<int, (int, int, bool)>();

        static bool IsNecromancer(Player player) => player?.Mechanic?.Id == ClassMechanics.Souls;

        public IReadOnlyList<Vec2> Corpses => _corpses.Select(c => c.At).ToList();
        public IEnumerable<int> Cursed => _curses.Keys;

        void AddSouls(Player player, int souls)
        {
            if (!IsNecromancer(player) || player.IsDead || souls <= 0) return;
            player.MechanicValue = Math.Min(ClassMechanics.SoulsMax, player.MechanicValue + souls);
        }

        // A monster fell (DropFrom): a corpse where it lay, and souls to the necromancers near it or who killed it.
        void NecromancerDeath(Enemy enemy, Player killer)
        {
            _corpses.Add((enemy.Position, Ticks(CorpseSeconds)));
            if (_corpses.Count > CorpseCap) _corpses.RemoveRange(0, _corpses.Count - CorpseCap);
            foreach (var player in _players)
            {
                if (!IsNecromancer(player) || player.IsDead) continue;
                if (player == killer || Vec2.Distance(player.Position, enemy.Position) <= SoulReach) SoulFrom(player, enemy.Position, 1);
            }
            if (_curses.TryGetValue(enemy.Id, out var curse))
            {
                if (curse.Souls) SoulFrom(FindPlayer(curse.Owner), enemy.Position, 1);
                _curses.Remove(enemy.Id);
            }
        }

        // A boss fell: three souls to each necromancer who fought it or stood near.
        void NecromancerDeath(Boss boss)
        {
            _corpses.Add((boss.Position, Ticks(CorpseSeconds)));
            if (_corpses.Count > CorpseCap) _corpses.RemoveRange(0, _corpses.Count - CorpseCap);
            foreach (var player in _players)
                if (IsNecromancer(player) && (boss.CountedFor.Contains(player.Id) || Vec2.Distance(player.Position, boss.Position) <= SoulReach))
                    SoulFrom(player, boss.Position, BossSouls);
            _curses.Remove(boss.Id);
        }

        // Souls from a death: given, and shown flying to the necromancer (display only).
        void SoulFrom(Player player, Vec2 at, int souls)
        {
            if (!IsNecromancer(player) || player.IsDead) return;
            AddSouls(player, souls);
            Pass(ShownKind.Soul, player.Id, at, player.Position, ticks: Ticks(SoulSeconds), value: (byte)souls);
        }

        // A kill by one of the player's blows (HitEnemy, HitBoss): 영혼 사냥 and 영혼 수확 give one more.
        void NecromancerKill(Player player, int cause)
        {
            if (!IsNecromancer(player) || cause <= 0) return;
            var skill = SkillOfCause(player, cause);
            if (skill == null) return;
            if (player.Forked(skill, SkillForkRules.SoulHunt) || skill.Rule == SkillRuleNames.SoulHarvest) AddSouls(player, 1);
        }

        // 저주 for anyone's blow.
        float CurseFactor(int targetId) => _curses.ContainsKey(targetId) ? 1 + CurseShare : 1;

        // What the skill costs in souls; a corpse near pays a skeleton's.
        int SoulCost(Player player, SkillDefinition skill) => skill.Rule switch
        {
            SkillRuleNames.SoulDrink => 1,
            SkillRuleNames.RaiseSkeleton => NearCorpses(player, player.Position, CorpseReach).Count > 0 ? 0 : 1,
            SkillRuleNames.SkeletonMage => 2,
            SkillRuleNames.CorpseExplosion => NearCorpses(player, player.Position, CorpseReach).Count > 0 ? 0 : 1,
            _ => 0,
        };

        // A skill that needs souls is not used without them: nothing comes out and nothing is spent.
        bool CanUseNecromancer(Player player, SkillDefinition skill) =>
            skill.Class?.Id != "necromancer" || !IsNecromancer(player) || player.MechanicValue >= SoulCost(player, skill);

        List<int> NearCorpses(Player player, Vec2 spot, float reach)
        {
            var near = new List<int>();
            for (int i = 0; i < _corpses.Count; i++)
                if (Vec2.Distance(_corpses[i].At, player.Position) <= reach) near.Add(i);
            return near.OrderBy(i => Vec2.Distance(_corpses[i].At, spot)).ThenBy(i => i).ToList();
        }

        // Takes the corpses at those indices away and gives where they lay.
        List<Vec2> TakeCorpses(IEnumerable<int> which)
        {
            var taken = which.OrderByDescending(i => i).ToList();
            var spots = taken.Select(i => _corpses[i].At).ToList();
            foreach (int i in taken) _corpses.RemoveAt(i);
            spots.Reverse();
            return spots;
        }

        Vec2 AimSpot(Player player, Vec2 aim, float reach)
        {
            if (!aim.IsFinite || aim.LengthSquared < 1e-6f) return player.Position + player.Facing * Math.Min(3, reach);
            return player.Position + (aim.Length > reach ? aim.Normalized * reach : aim);
        }

        // What a necromancer's skill does (Perform calls it); false for one it leaves to the usual (영혼 화살's shot).
        bool PerformNecromancer(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            if (skill.Class?.Id != "necromancer" || skill.Rule.Length == 0) return false;
            switch (skill.Rule)
            {
                case SkillRuleNames.SoulDrink: SoulDrink(player, skill, slot); return true;
                case SkillRuleNames.RaiseSkeleton: RaiseSkeletons(player, skill, slot, aim); return true;
                case SkillRuleNames.BonePrison: BonePrison(player, skill, slot, aim); return true;
                case SkillRuleNames.Curse: Curse(player, skill, slot, aim); return true;
                case SkillRuleNames.CorpseExplosion: CorpseExplosion(player, skill, slot, aim); return true;
                case SkillRuleNames.BoneArmor:
                    if (slot < player.Skills.Count) player.StartBuff(slot);
                    float per = player.Forked(skill, SkillForkRules.SoulArmor) ? SoulArmorShare : ArmorSoulShare;
                    GiveShield(player, player, player.Stats.MaxHealth * (ArmorShare + per * PointsOf(player, ClassMechanics.Souls)), player.DurationFor(skill), 0, slot);
                    _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
                    return true;
                case SkillRuleNames.LifeDrain: LifeDrain(player, skill, slot); return true;
                case SkillRuleNames.SkeletonMage:
                    SpendPoints(player, ClassMechanics.Souls, 2);
                    Summon(player, skill, slot, aim);
                    return true;
                case SkillRuleNames.Plague: Plague(player, skill, slot); return true;
                case SkillRuleNames.ArmyOfDead: ArmyOfDead(player, skill, slot); return true;
                case SkillRuleNames.SoulHarvest:
                    var state = player.Necromancer;
                    int beats = Math.Max(1, (int)MathF.Round(player.DurationFor(skill) / (float)Ticks(HarvestBeatSeconds)));
                    state.HarvestDamage = RollSkill(player, skill, out bool critical) / beats;
                    state.HarvestCritical = critical;
                    state.HarvestTicks = beats * Ticks(HarvestBeatSeconds);
                    state.HarvestBeat = 1;
                    state.HarvestReach = player.RadiusOf(skill);
                    return true;
            }
            return false;
        }

        void SoulDrink(Player player, SkillDefinition skill, int slot)
        {
            int souls = SpendPoints(player, ClassMechanics.Souls, PointsOf(player, ClassMechanics.Souls, 1));
            float share = player.Forked(skill, SkillForkRules.RichSouls) ? RichSoulHealth : SoulHealth;
            float healed = HealPlayer(player, player.Stats.MaxHealth * share * souls);
            player.Mana = Math.Min(player.Stats.MaxMana, player.Mana + player.Stats.MaxMana * SoulMana * souls);
            if (player.Forked(skill, SkillForkRules.SharedSouls))
                foreach (var ally in _players)
                    if (ally != player && !ally.IsDead && Vec2.Distance(ally.Position, player.Position) <= SharedSoulReach)
                        HealPlayer(ally, player.Stats.MaxHealth * share * souls / 2);
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
        }

        // 해골 일으키기: from the nearest corpses (a soul each where there are none), up to the cap; the oldest crumble.
        void RaiseSkeletons(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            int count = Math.Max(1, player.CountOf(skill));
            var spots = TakeCorpses(NearCorpses(player, player.Position, CorpseReach).Take(count));
            // A second class's holds no souls: the one it needs where no corpse lies.
            int souls = PointsOf(player, ClassMechanics.Souls, spots.Count == 0 ? 1 : 0);
            while (spots.Count < count && souls-- > 0)
            {
                SpendPoints(player, ClassMechanics.Souls, 1);
                spots.Add(player.Position + WaitOffset(spots.Count, count));
            }
            var lord = KnownRule(player, SkillRuleNames.LordOfDead);
            int ticks = lord != null && player.Forked(lord, SkillForkRules.EndlessDead) ? Ticks(EndlessDeadSeconds) : player.DurationFor(skill);
            for (int i = 0; i < spots.Count; i++) RaiseOne(player, skill, slot, spots[i], i, ticks);
            int cap = lord != null ? LordSkeletonCap : SkeletonCap;
            var skeletons = _minions.Where(m => m.OwnerId == player.Id && m.Skill.Rule == SkillRuleNames.RaiseSkeleton).OrderBy(m => m.Id).ToList();
            if (skeletons.Count > cap)
            {
                var gone = new HashSet<int>(skeletons.Take(skeletons.Count - cap).Select(m => m.Id));
                DismissMinions(m => gone.Contains(m.Id));
            }
            GainLifeExperience(player, LifeSkill.Puppetry, SummonExperience);
        }

        Minion RaiseOne(Player player, SkillDefinition skill, int slot, Vec2 at, int index, int ticks)
        {
            var minion = new Minion(_nextId++, player.Id, slot, skill, index, at)
            {
                Facing = player.Facing,
                TicksLeft = ticks,
                WanderPoint = at,
            };
            float health = SkeletonHealthShare * (KnownRule(player, SkillRuleNames.LordOfDead) != null ? 1 + LordShare : 1);
            minion.MaxHealth = player.Stats.MaxHealth * health * (100 + LifeBonus(player, LifeEffect.MinionHealth)) / 100f * (1 + player.Stats.Effects.SummonHealth / 100f);
            minion.Health = minion.MaxHealth;
            _minions.Add(minion);
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: at));
            return minion;
        }

        // 망자의 왕: how much more the necromancer's summons strike.
        float NecromancerMinionFactor(Player owner)
        {
            if (!IsNecromancer(owner)) return 1;
            float factor = 1;
            var lord = KnownRule(owner, SkillRuleNames.LordOfDead);
            if (lord != null) factor *= 1 + (owner.Forked(lord, SkillForkRules.UndeadLord) ? UndeadLordShare : LordShare);
            return factor;
        }

        void BonePrison(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            var (enemy, boss) = NearestToward(player, aim, skill.Range);
            if (enemy == null && boss == null)
            {
                player.Mana += player.ManaCost(skill);
                player.SetCooldown(slot, 0);
                return;
            }
            float damage = RollSkill(player, skill, out bool critical);
            int stun = player.DurationFor(skill);
            var tags = player.ContextFor(skill);
            if (enemy != null)
            {
                var at = enemy.Position;
                var caught = new List<Enemy> { enemy };
                if (player.Forked(skill, SkillForkRules.WidePrison))
                    caught.AddRange(_enemies.Where(e => e != enemy && !e.IsDead && !e.Away && Vec2.Distance(e.Position, at) <= WidePrisonReach + e.Definition.Radius));
                foreach (var one in caught)
                {
                    HitEnemy(player, one, damage, critical, player.Position, tags, slot + 1, knockback: false);
                    if (!one.IsDead) one.Afflictions.StunTicks = Math.Max(one.Afflictions.StunTicks, stun);
                }
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: at));
                return;
            }
            HitBoss(player, boss, damage, critical, tags, slot + 1);
            SlowBoss(boss, PrisonBossSlow, stun / (float)TicksPerSecond);
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: boss.Position));
        }

        void Curse(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            var spot = AimSpot(player, aim, CurseReach);
            float reach = player.RadiusOf(skill);
            int ticks = player.DurationFor(skill);
            bool souls = player.Forked(skill, SkillForkRules.SoulCurse);
            bool enfeeble = player.Forked(skill, SkillForkRules.Enfeeble);
            foreach (var enemy in _enemies)
            {
                if (enemy.IsDead || enemy.Away || Vec2.Distance(enemy.Position, spot) > reach + enemy.Definition.Radius) continue;
                _curses[enemy.Id] = (player.Id, ticks, souls);
                if (enfeeble) enemy.Afflictions.ChillTicks = Math.Max(enemy.Afflictions.ChillTicks, ticks);
            }
            foreach (var boss in _bosses)
            {
                if (boss.IsDead || !boss.CountedFor.Contains(player.Id) || Vec2.Distance(boss.Meet(spot), spot) > reach + boss.Definition.Radius) continue;
                _curses[boss.Id] = (player.Id, ticks, souls);
                if (enfeeble) SlowBoss(boss, EnfeebleBossSlow, EnfeebleBossSeconds);
            }
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: spot));
        }

        void CorpseExplosion(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            var spot = AimSpot(player, aim, CorpseReach);
            int count = Math.Max(1, player.CountOf(skill));
            var blasts = TakeCorpses(NearCorpses(player, spot, CorpseReach).Take(count));
            if (blasts.Count == 0)
            {
                SpendPoints(player, ClassMechanics.Souls, 1);
                blasts.Add(AimSpot(player, aim, CorpseBlastReach));
            }
            float damage = RollSkill(player, skill, out bool critical);
            float reach = player.RadiusOf(skill);
            var tags = player.ContextFor(skill);
            bool plague = player.Forked(skill, SkillForkRules.PlagueCorpse);
            foreach (var at in blasts)
            {
                var struck = EnemiesAround(player, at, reach);
                HitArea(player, at, reach, damage, critical, slot + 1, tags);
                if (plague) foreach (int id in struck) if (TargetAt(id) != null) Poison(player, id, damage * PlagueCorpseShare, slot + 1, false);
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: at));
            }
        }

        // The monsters and bosses (this player fights) within reach of the spot.
        List<int> EnemiesAround(Player player, Vec2 at, float reach)
        {
            var ids = _enemies.Where(e => !e.IsDead && !e.Away && Vec2.Distance(e.Position, at) <= reach + e.Definition.Radius).Select(e => e.Id).ToList();
            ids.AddRange(_bosses.Where(b => !b.IsDead && b.CountedFor.Contains(player.Id) && Vec2.Distance(b.Meet(at), at) <= reach + b.Definition.Radius).Select(b => b.Id));
            return ids;
        }

        // What the monsters and bosses have between them, for what a blow took.
        float HealthOf(IEnumerable<int> ids)
        {
            float total = 0;
            foreach (int id in ids)
            {
                var enemy = FindEnemy(id);
                if (enemy != null) { total += Math.Max(0, enemy.Health); continue; }
                var boss = FindBoss(id);
                if (boss != null) total += Math.Max(0, boss.Health);
            }
            return total;
        }

        void LifeDrain(Player player, SkillDefinition skill, int slot)
        {
            float length = player.RadiusOf(skill);
            var facing = player.Facing.LengthSquared > 1e-6f ? player.Facing.Normalized : new Vec2(0, -1);
            var ids = _enemies.Where(e => !e.IsDead).Select(e => e.Id).Concat(_bosses.Where(b => !b.IsDead).Select(b => b.Id)).ToList();
            float before = HealthOf(ids);
            float damage = RollSkill(player, skill, out bool critical);
            StrikeLine(player, player.Position, facing, length, DrainWidth, damage, critical, player.ContextFor(skill), slot + 1);
            float took = before - HealthOf(ids);
            float share = player.Forked(skill, SkillForkRules.HungryDrain) ? HungryDrainShare : DrainShare;
            if (took > 0) HealPlayer(player, took * share);
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position + facing * length));
        }

        void Plague(Player player, SkillDefinition skill, int slot)
        {
            float reach = player.RadiusOf(skill);
            var struck = EnemiesAround(player, player.Position, reach);
            float damage = RollSkill(player, skill, out bool critical);
            HitArea(player, player.Position, reach, damage, critical, slot + 1, player.ContextFor(skill));
            float poison = damage * (player.Forked(skill, SkillForkRules.ThickPlague) ? ThickPlagueShare : PlagueShare);
            foreach (int id in struck) if (TargetAt(id) != null) Poison(player, id, poison, slot + 1, true);
            if (player.Forked(skill, SkillForkRules.SoulPlague)) AddSouls(player, Math.Min(SoulPlagueMost, struck.Count));
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
        }

        // 망자의 군단: a skeleton from every corpse within reach and one for every soul, at least four, twelve at most.
        void ArmyOfDead(Player player, SkillDefinition skill, int slot)
        {
            var spots = TakeCorpses(NearCorpses(player, player.Position, ArmyReach).Take(ArmySkeletonMost));
            int souls = Math.Min(PointsOf(player, ClassMechanics.Souls), ArmySkeletonMost - spots.Count);
            SpendPoints(player, ClassMechanics.Souls, ClassMechanics.SoulsMax);
            int total = Math.Min(ArmySkeletonMost, Math.Max(ArmySkeletonLeast, spots.Count + souls));
            while (spots.Count < total) spots.Add(player.Position + WaitOffset(spots.Count, total) * 1.5f);
            DismissMinions(m => m.OwnerId == player.Id && m.Slot == slot);
            for (int i = 0; i < spots.Count; i++) RaiseOne(player, skill, slot, spots[i], i, player.DurationFor(skill));
        }

        void UpdateNecromancer()
        {
            for (int i = _corpses.Count - 1; i >= 0; i--)
            {
                var corpse = _corpses[i];
                if (--corpse.Ticks <= 0) _corpses.RemoveAt(i);
                else _corpses[i] = corpse;
            }
            if (_curses.Count > 0)
                foreach (int id in _curses.Keys.ToList())
                {
                    var curse = _curses[id];
                    if (TargetAt(id) == null || --curse.Ticks <= 0) _curses.Remove(id);
                    else _curses[id] = curse;
                }
            foreach (var player in _players)
            {
                var state = player.Necromancer;
                if (state.HarvestTicks <= 0) continue;
                if (player.IsDead)
                {
                    state.Clear();
                    continue;
                }
                state.HarvestTicks--;
                if (--state.HarvestBeat > 0) continue;
                state.HarvestBeat = Ticks(HarvestBeatSeconds);
                var ids = EnemiesAround(player, player.Position, state.HarvestReach);
                float before = HealthOf(ids);
                var cause = ClassRules.UltimateSlot + 1;
                HitArea(player, player.Position, state.HarvestReach, state.HarvestDamage, state.HarvestCritical, cause,
                    player.Ultimate != null ? player.ContextFor(player.Ultimate) : SkillTag.Magic, knockback: false);
                float took = before - HealthOf(ids);
                if (took > 0) HealPlayer(player, took * HarvestHeal);
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: ClassRules.UltimateSlot, position: player.Position));
            }
        }

        internal static void ClearNecromancer(Player player)
        {
            player.Necromancer.Clear();
            if (IsNecromancer(player)) player.MechanicValue = 0;
        }
    }
}
