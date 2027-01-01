using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // An ally's boon from another player's skill (축복, 신앙의 오라): modifiers on their stats a while. One of a key is
    // kept at a time; given again it is replaced.
    public sealed class Grace
    {
        internal Grace(string key, IReadOnlyList<Modifier> modifiers, int ticks)
        {
            Key = key;
            Modifiers = modifiers;
            TicksLeft = ticks;
        }

        public string Key { get; }
        public IReadOnlyList<Modifier> Modifiers { get; }
        internal int TicksLeft { get; set; }
    }

    // The priest (Docs/ClassW1/priest.md): the first skills aimed at allies. Faith (ClassMechanics.Faith) fills with
    // what they mend, a tenth of the mended one's most health a point, and with each buff or shield they cast; at five
    // the next heal, shield or buff is FaithBoost times as much and it empties. Each point is HolyPerFaith more holy
    // damage. The class heals and shields PriestHealBonus more (its passive, priest.md 패시브).
    public sealed partial class World
    {
        // 빛의 사슬 on a boss: slowed this much for this long (priest.md, R4 뒤 구현).
        public const float PriestBossSlowShare = 0.25f;
        public const float PriestBossSlowSeconds = 0.5f;
        public const float PriestHealBonus = 1.15f;
        public const float FaithBoost = 1.6f;
        public const float HolyPerFaith = 0.03f;
        // A tenth of the mended one's most health for each point of faith.
        public const float FaithPerHealed = 0.1f;
        // 빛의 화살: what an ally it passes through regains; 빛의 구's burst, allies.
        public const float BoltHealShare = 0.09f;
        public const float OrbHealShare = 0.06f;
        // 지속 치유: so much more than one heal, spread over RenewSeconds.
        public const float RenewFactor = 60f / 37f;
        public const float RenewSeconds = 6;
        // 넘치는 치유: the most of what spills over that becomes a shield, and for how long.
        public const float OverflowWardMost = 0.3f;
        public const float OverflowWardSeconds = 6;
        // 축복 on one: Damage+35% (한 사람 축복).
        public const int LoneBlessing = 35;
        // 되쏘는 막: the burst a broken shield gives, its reach and its share of the weapon's damage.
        public const float WardBurstReach = 2;
        public const float WardBurstPercent = 200;
        // 정화의 빛: so much more health for each effect cleared.
        public const float CleanseShare = 0.08f;
        // 샘과 빛: what the monsters in the spring take each second.
        public const float SearingPercent = 40;
        // 신성 폭발: how far it pushes, its allies' heal, 심판's stun and 빛의 고리's second ring.
        public const float NovaPush = 2;
        public const float NovaHealShare = 0.12f;
        public const float JudgementSeconds = 1;
        public const float RingSeconds = 2;
        public const float RingShare = 0.5f;
        // 수호 천사: what the saved one is left with, and 천사의 손길's guard.
        public const float AngelShare = 0.3f;
        public const float AngelTouchSeconds = 2;
        // 신앙의 오라: mana a second while on, the heal a second and mana regeneration it gives, 전투 오라's armor,
        // and 넓은 오라's weaker share.
        public const float AuraDrain = 2;
        public const float AuraHealShare = 0.015f;
        public const int AuraManaRegen = 3;
        public const int BattleAuraArmor = 25;
        public const float WideAuraShare = 0.7f;
        // 생명 사슬: the share of a blow on a bound monster its striker regains.
        public const float LifeChainShare = 0.03f;
        // 대치유: less taken a while; 빛의 장막's heal and shield; 되살리는 숨's revive.
        public const float GreatHealLess = 0.2f;
        public const float VeilHealFactor = 45f / 75f;
        public const float VeilShare = 0.37f;
        public const float VeilSeconds = 6;
        public const float BreathShare = 0.25f;
        // 부활의 빛: the raised come back with this much, the team is guarded so long; alone, less taken a while.
        public const float ResurrectShare = 0.6f;
        public const float ResurrectGuardSeconds = 2;
        public const float AloneLess = 0.3f;
        public const float AloneLessSeconds = 6;
        // 천상의 은총: allies inside regain this much a second.
        public const float GraceFieldShare = 0.06f;
        // The keystone 끈질긴 생명 (passives.csv grd_k2): a priest's heal that spills over gives them this share.
        public const string TenaciousLife = "grd_k2";
        public const float TenaciousShare = 0.3f;

        // A spring (치유의 샘) or a field of light (천상의 은총) on the ground.
        sealed class HolyField
        {
            public int Id;
            public int OwnerId;
            public int Slot;
            public Vec2 Centre;
            public float Radius;
            public int TicksLeft;
            public int BeatIn;
            public float Share;
            public float Damage;
            public bool Critical;
            public bool Follow;
        }

        // 빛의 고리: the second ring of a 신성 폭발.
        sealed class LightRing
        {
            public int OwnerId;
            public int Slot;
            public Vec2 Centre;
            public float Radius;
            public float Damage;
            public bool Critical;
            public int TicksLeft;
        }

        readonly List<HolyField> _holyFields = new List<HolyField>();
        readonly List<LightRing> _lightRings = new List<LightRing>();
        // Monsters bound by 생명 사슬, and the ticks left.
        readonly Dictionary<int, int> _lifeChains = new Dictionary<int, int>();

        public int HolyFieldCount => _holyFields.Count;

        static bool IsPriest(Player player) => player?.Mechanic?.Id == ClassMechanics.Faith;

        // Holy damage grows with faith.
        static float HolyFactor(Player player, SkillDefinition skill) =>
            (skill.Tags & SkillTag.Holy) != 0 && IsPriest(player) ? 1 + HolyPerFaith * player.MechanicValue : 1;

        static void AddFaith(Player player, int amount)
        {
            if (!IsPriest(player) || player.IsDead) return;
            player.MechanicValue = Math.Min(ClassMechanics.FaithMax, player.MechanicValue + amount);
        }

        // Full faith spent on the heal, shield or buff being cast: FaithBoost for it, and empty again.
        static float SpendFaith(Player player)
        {
            if (!IsPriest(player) || player.MechanicValue < ClassMechanics.FaithMax) return 1;
            player.MechanicValue = 0;
            player.FaithHealed = 0;
            return FaithBoost;
        }

        static float HealBonus(Player caster) => IsPriest(caster) ? PriestHealBonus : 1;

        // A support skill's share of the most health, as HealSkill's.
        static float SupportShare(Player player, SkillDefinition skill) =>
            skill.Damage / 100f * SkillRules.DamageScale(player.PowerOf(skill)) * SkillSupports.DamageFactor(skill, player.SupportsOf(skill));

        // The caster mends the target share of their most health: faith from what it filled, 끈질긴 생명 from what
        // spilled over, and (넘치는 치유) a shield of it.
        float PriestHeal(Player caster, Player target, float share, bool overflowWard = false)
        {
            if (target.IsDead) return 0;
            float amount = target.Stats.MaxHealth * share * HealBonus(caster);
            float healed = HealPlayer(target, amount);
            // What 쇠약 kept out is lost, not spilled over.
            float over = Healed(target, amount) - healed;
            if (over > 0 && overflowWard)
                GiveShield(caster, target, Math.Min(over, target.Stats.MaxHealth * OverflowWardMost), Ticks(OverflowWardSeconds), 0, -1);
            if (over > 0 && caster != target && caster.Passives.Any(p => p.Id == TenaciousLife)) HealPlayer(caster, over * TenaciousShare);
            if (IsPriest(caster) && healed > 0)
            {
                caster.FaithHealed += healed / target.Stats.MaxHealth;
                while (caster.FaithHealed >= FaithPerHealed)
                {
                    caster.FaithHealed -= FaithPerHealed;
                    AddFaith(caster, 1);
                }
            }
            return healed;
        }

        void GiveShield(Player caster, Player target, float amount, int ticks, float burst, int slot)
        {
            if (target.IsDead || amount <= 0) return;
            // 심판: light on them makes a new shield thinner (Docs/ElementRework.md 2.2).
            if (target.Afflictions.Lit) amount *= 1 - JudgedShield;
            target.HolyShield = Math.Max(target.HolyShield, amount);
            target.HolyShieldTicks = Math.Max(target.HolyShieldTicks, ticks);
            target.ShieldFrom = caster.Id;
            target.ShieldBurst = burst;
            target.ShieldSlot = slot;
        }

        // The living ally nearest the aim within reach of the caster, or the caster with none.
        Player AllyNear(Player player, Vec2 aim, float reach)
        {
            var spot = player.Position + (aim.IsFinite && aim.Length > 1f ? aim : player.Facing * Math.Min(4, reach));
            return _players.Where(p => p != player && !p.IsDead && Vec2.Distance(p.Position, player.Position) <= reach + PlayerRadius)
                .OrderBy(p => Vec2.Distance(p.Position, spot)).ThenBy(p => p.Id).FirstOrDefault() ?? player;
        }

        IEnumerable<Player> AlliesAround(Player player, Vec2 centre, float reach) =>
            _players.Where(p => !p.IsDead && (p == player || Vec2.Distance(p.Position, centre) <= reach + PlayerRadius)).ToList();

        void Bless(Player player, string key, IEnumerable<Modifier> modifiers, int ticks, float boost)
        {
            var scaled = modifiers.Select(m => new Modifier(m.Stat, m.Kind, (int)MathF.Round(m.Value * boost), m.Tags)).ToList();
            if (scaled.Count == 0) return;
            player.Graces.RemoveAll(g => g.Key == key);
            player.Graces.Add(new Grace(key, scaled, ticks));
            player.RefreshStats();
        }

        // What a priest's skill does (Perform calls it first); false for one it leaves to the usual (빛의 화살's shot).
        bool PerformPriest(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            switch (skill.Rule)
            {
                case SkillRuleNames.Mend: Mend(player, skill, slot, aim); return true;
                case SkillRuleNames.Bless: BlessAround(player, skill, slot, aim); return true;
                case SkillRuleNames.HolyWard: Ward(player, skill, slot, aim); return true;
                case SkillRuleNames.Purify: Purify(player, skill, slot); return true;
                case SkillRuleNames.HolySpring:
                case SkillRuleNames.HeavensGrace: LayField(player, skill, slot, aim); return true;
                case SkillRuleNames.HolyNova: HolyNova(player, skill, slot); return true;
                case SkillRuleNames.Angel: SendAngel(player, skill, slot, aim); return true;
                case SkillRuleNames.FaithAura:
                    if (slot < player.Skills.Count) player.StartBuff(slot);
                    AddFaith(player, 1);
                    return true;
                case SkillRuleNames.LightChain: LightChain(player, skill, slot, aim); return true;
                case SkillRuleNames.GreatHeal: GreatHeal(player, skill, slot); return true;
                case SkillRuleNames.Resurrection: Resurrect(player, skill, slot); return true;
                default: return false;
            }
        }

        void Mend(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            float share = SupportShare(player, skill) * SpendFaith(player);
            var target = AllyNear(player, aim, skill.Range);
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: target.Position));
            if (player.Forked(skill, SkillForkRules.Renew))
            {
                target.RenewFrom = player.Id;
                target.RenewTicks = Ticks(RenewSeconds);
                target.RenewShare = share * RenewFactor / RenewSeconds;
                return;
            }
            PriestHeal(player, target, share, player.Forked(skill, SkillForkRules.OverflowWard));
        }

        void BlessAround(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            float boost = SpendFaith(player);
            int ticks = player.DurationFor(skill);
            if (player.Forked(skill, SkillForkRules.LoneBlessing))
            {
                var target = AllyNear(player, aim, Math.Max(skill.Radius, 6));
                Bless(target, "bless", new[] { new Modifier(StatType.Damage, ModifierKind.Increased, LoneBlessing) }, ticks, boost);
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: target.Position));
            }
            else
            {
                var modifiers = skill.Modifiers.Concat(player.ForkOf(skill)?.Modifiers ?? Array.Empty<Modifier>()).ToList();
                foreach (var ally in AlliesAround(player, player.Position, player.RadiusOf(skill))) Bless(ally, "bless", modifiers, ticks, boost);
            }
            AddFaith(player, 1);
        }

        void Ward(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            float boost = SpendFaith(player);
            var first = AllyNear(player, aim, skill.Range);
            var targets = new List<Player> { first };
            if (player.Forked(skill, SkillForkRules.DoubleWard))
            {
                var second = _players.Where(p => p != first && !p.IsDead && Vec2.Distance(p.Position, player.Position) <= skill.Range + PlayerRadius)
                    .OrderBy(p => Vec2.Distance(p.Position, first.Position)).ThenBy(p => p.Id).FirstOrDefault();
                if (second != null) targets.Add(second);
            }
            float share = SupportShare(player, skill) * boost * HealBonus(player);
            float burst = player.Forked(skill, SkillForkRules.ReflectWard) ? RollSkill(player, skill, out _) * WardBurstPercent / skill.Damage : 0;
            foreach (var target in targets)
            {
                GiveShield(player, target, target.Stats.MaxHealth * share, player.DurationFor(skill), burst, slot);
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: target.Position));
            }
            if (slot < player.Skills.Count) player.StartBuff(slot);
            AddFaith(player, 1);
        }

        // Clears burning, chill, snares, roots, poison, shock, weakness and judgement; how many of them there were.
        static int Cleanse(Afflictions afflictions)
        {
            int cleared = (afflictions.BurnTicks > 0 ? 1 : 0) + (afflictions.ChillTicks > 0 || afflictions.FrostStacks > 0 ? 1 : 0)
                + (afflictions.SnareTicks > 0 ? 1 : 0) + (afflictions.RootTicks > 0 ? 1 : 0) + (afflictions.PoisonTicks > 0 ? 1 : 0)
                + (afflictions.ShockTicks > 0 ? 1 : 0) + (afflictions.WeakTicks > 0 ? 1 : 0) + (afflictions.LitTicks > 0 ? 1 : 0);
            afflictions.BurnTicks = 0;
            afflictions.BurnStacks = 0;
            afflictions.ChillTicks = 0;
            afflictions.FrostStacks = 0;
            afflictions.SnareTicks = 0;
            afflictions.RootTicks = 0;
            afflictions.PoisonTicks = 0;
            afflictions.ShockTicks = 0;
            afflictions.WeakTicks = 0;
            afflictions.LitTicks = 0;
            return cleared;
        }

        void Purify(Player player, SkillDefinition skill, int slot)
        {
            float share = SupportShare(player, skill) * SpendFaith(player);
            bool more = player.Forked(skill, SkillForkRules.CleansingLight);
            foreach (var ally in AlliesAround(player, player.Position, player.RadiusOf(skill)))
            {
                int cleared = Cleanse(ally.Afflictions);
                ally.ImmuneTicks = Math.Max(ally.ImmuneTicks, player.DurationFor(skill));
                PriestHeal(player, ally, share + (more ? cleared * CleanseShare : 0));
            }
            if (slot < player.Skills.Count) player.StartBuff(slot);
            AddFaith(player, 1);
        }

        void LayField(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            bool grace = skill.Rule == SkillRuleNames.HeavensGrace;
            float boost = grace ? 1 : SpendFaith(player);
            var field = new HolyField
            {
                Id = _nextId++,
                OwnerId = player.Id,
                Slot = slot,
                Centre = player.Position + AimWithin(player, skill, aim),
                Radius = player.RadiusOf(skill),
                TicksLeft = player.DurationFor(skill),
                BeatIn = 1,
                Share = (grace ? GraceFieldShare : SupportShare(player, skill)) * boost,
                Follow = player.Forked(skill, SkillForkRules.FollowingSpring),
            };
            if (field.Follow) field.Centre = player.Position;
            if (grace) field.Damage = RollSkill(player, skill, out field.Critical);
            else if (player.Forked(skill, SkillForkRules.SearingSpring)) field.Damage = RollSkill(player, skill, out field.Critical) * SearingPercent / skill.Damage;
            _holyFields.Add(field);
            AddFaith(player, 1);
        }

        void HolyNova(Player player, SkillDefinition skill, int slot)
        {
            float damage = RollSkill(player, skill, out bool critical);
            float radius = player.RadiusOf(skill);
            StrikeHoly(player, player.Position, radius, damage, critical, slot + 1, player.ContextFor(skill), player.Forked(skill, SkillForkRules.Judgement));
            foreach (var ally in AlliesAround(player, player.Position, radius)) PriestHeal(player, ally, NovaHealShare);
            if (player.Forked(skill, SkillForkRules.RingOfLight))
                _lightRings.Add(new LightRing
                {
                    OwnerId = player.Id, Slot = slot, Centre = player.Position, Radius = radius, Damage = damage * RingShare, Critical = critical,
                    TicksLeft = Ticks(RingSeconds),
                });
        }

        // Every monster and boss in the circle takes the hit; monsters are pushed NovaPush off, or (심판) stunned.
        void StrikeHoly(Player player, Vec2 centre, float radius, float damage, bool critical, int cause, SkillTag tags, bool stun)
        {
            foreach (var enemy in _enemies.ToList())
            {
                if (enemy.IsDead || enemy.Away || Vec2.Distance(enemy.Position, centre) > radius + enemy.Definition.Radius) continue;
                HitEnemy(player, enemy, damage, critical, centre, tags, cause, knockback: !stun, push: NovaPush);
                if (stun && !enemy.IsDead) enemy.Afflictions.StunTicks = Math.Max(enemy.Afflictions.StunTicks, Ticks(JudgementSeconds));
            }
            foreach (var boss in _bosses)
            {
                if (boss.IsDead || Vec2.Distance(boss.Meet(centre), centre) > radius + boss.Definition.Radius) continue;
                HitBoss(player, boss, damage, critical, tags, cause);
            }
            HitProps(centre, radius, damage);
        }

        void SendAngel(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            SpendFaith(player);
            var targets = player.Forked(skill, SkillForkRules.ManyAngels)
                ? AlliesAround(player, player.Position, Math.Max(skill.Range, 6)).ToList()
                : new List<Player> { AllyNear(player, aim, skill.Range) };
            bool touch = player.Forked(skill, SkillForkRules.AngelTouch);
            foreach (var target in targets)
            {
                target.AngelTicks = Math.Max(target.AngelTicks, player.DurationFor(skill));
                target.AngelTouch = touch;
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: target.Position));
            }
            if (slot < player.Skills.Count) player.StartBuff(slot);
            AddFaith(player, 1);
        }

        // The Amount of a Chained event from 빛의 사슬 (lightning's chains say 0), so a client draws a chain of light.
        public const int LightChainMark = 1;

        void LightChain(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            float damage = RollSkill(player, skill, out bool critical);
            float radius = player.RadiusOf(skill);
            var centre = player.Position + AimWithin(player, skill, aim);
            var tags = player.ContextFor(skill);
            int ticks = player.DurationFor(skill);
            bool life = player.Forked(skill, SkillForkRules.LifeChain);
            var first = _enemies.Where(e => !e.IsDead && !e.Away && Vec2.Distance(e.Position, centre) <= radius + e.Definition.Radius)
                .OrderBy(e => Vec2.Distance(e.Position, centre)).ThenBy(e => e.Id).FirstOrDefault();
            if (first != null)
            {
                var bound = new List<Enemy> { first };
                bound.AddRange(_enemies.Where(e => e != first && !e.IsDead && !e.Away && Vec2.Distance(e.Position, first.Position) <= radius + e.Definition.Radius)
                    .OrderBy(e => Vec2.Distance(e.Position, first.Position)).ThenBy(e => e.Id).Take(Math.Max(0, player.CountOf(skill) - 1)));
                foreach (var enemy in bound)
                {
                    _events.Add(new SimEvent(SimEventType.Chained, enemy == first ? player.Id : first.Id, enemy.Id, amount: LightChainMark));
                    HitEnemy(player, enemy, damage, critical, first.Position, tags, slot + 1, knockback: false);
                    if (enemy.IsDead) continue;
                    Paralyze(enemy, ticks);
                    if (life) _lifeChains[enemy.Id] = ticks;
                }
            }
            // A boss is not bound, only slowed PriestBossSlowSeconds (priest.md: 보스는 느려짐; World.BossControl.cs).
            foreach (var boss in _bosses)
            {
                if (boss.IsDead || boss.State == BossState.Dormant || Vec2.Distance(boss.Meet(centre), centre) > radius + boss.Definition.Radius) continue;
                _events.Add(new SimEvent(SimEventType.Chained, player.Id, boss.Id, amount: LightChainMark));
                HitBoss(player, boss, damage, critical, tags, slot + 1);
                SlowBoss(boss, PriestBossSlowShare, PriestBossSlowSeconds);
                if (life) _lifeChains[boss.Id] = ticks;
            }
        }

        // 생명 사슬: a blow on a bound monster mends its striker a little.
        void LifeChained(Player player, int id, int amount)
        {
            if (_lifeChains.Count == 0 || amount <= 0 || player == null || player.IsDead || !_lifeChains.ContainsKey(id)) return;
            HealPlayer(player, amount * LifeChainShare);
        }

        void GreatHeal(Player player, SkillDefinition skill, int slot)
        {
            float share = SupportShare(player, skill) * SpendFaith(player);
            bool veil = player.Forked(skill, SkillForkRules.VeilOfLight);
            foreach (var ally in AlliesAround(player, player.Position, player.RadiusOf(skill)))
            {
                PriestHeal(player, ally, veil ? share * VeilHealFactor : share);
                if (veil) GiveShield(player, ally, ally.Stats.MaxHealth * VeilShare * HealBonus(player), Ticks(VeilSeconds), 0, slot);
                Lessen(ally, GreatHealLess, player.DurationFor(skill));
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: ally.Position));
            }
            if (player.Forked(skill, SkillForkRules.BreathOfLife))
            {
                var fallen = _players.Where(p => p != player && p.IsDead && Vec2.Distance(p.Position, player.Position) <= player.RadiusOf(skill))
                    .OrderBy(p => Vec2.Distance(p.Position, player.Position)).ThenBy(p => p.Id).FirstOrDefault();
                if (fallen != null) RaiseUp(player, fallen, BreathShare);
            }
        }

        static void Lessen(Player player, float less, int ticks)
        {
            player.TakenLess = Math.Max(player.TakenLessTicks > 0 ? player.TakenLess : 0, less);
            player.TakenLessTicks = Math.Max(player.TakenLessTicks, ticks);
        }

        void RaiseUp(Player reviver, Player fallen, float share)
        {
            fallen.ReviveTicks = 0;
            fallen.RespawnTicks = 0;
            fallen.Health = Math.Max(1, fallen.Stats.MaxHealth * share);
            fallen.Mana = fallen.Stats.MaxMana / 2;
            _events.Add(new SimEvent(SimEventType.Revived, reviver.Id, fallen.Id));
        }

        void Resurrect(Player player, SkillDefinition skill, int slot)
        {
            float reach = player.RadiusOf(skill);
            if (_players.Count(p => p != player) == 0)
            {
                PriestHeal(player, player, 1);
                Lessen(player, AloneLess, Ticks(AloneLessSeconds));
                return;
            }
            foreach (var fallen in _players.Where(p => p != player && p.IsDead && Vec2.Distance(p.Position, player.Position) <= reach).ToList())
                RaiseUp(player, fallen, ResurrectShare);
            foreach (var ally in AlliesAround(player, player.Position, reach))
            {
                ally.GuardTicks = Math.Max(ally.GuardTicks, Ticks(ResurrectGuardSeconds));
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: ally.Position));
            }
        }

        // 빛의 구: the bolt's end bursts on the allies around too.
        void HolyBoltEnded(Player owner, Projectile projectile, Vec2 at)
        {
            if (projectile.Skill?.Rule != SkillRuleNames.HolyBolt || !owner.Forked(projectile.Skill, SkillForkRules.LightOrb)) return;
            float reach = owner.RadiusOf(projectile.Skill);
            _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: projectile.Cause, position: at));
            foreach (var ally in _players)
                if (!ally.IsDead && Vec2.Distance(ally.Position, at) <= reach + PlayerRadius) PriestHeal(owner, ally, OrbHealShare);
        }

        // A blow on a player under a priest's care: less of it (대치유, 부활의 빛 alone), then the shield takes what it
        // can, bursting (되쏘는 막) as it breaks.
        int HolyTaken(Player player, int amount)
        {
            if (amount <= 0) return amount;
            if (player.TakenLessTicks > 0) amount = Math.Max(1, (int)MathF.Round(amount * (1 - player.TakenLess)));
            if (player.HolyShield <= 0) return amount;
            float held = Math.Min(player.HolyShield, amount);
            player.HolyShield -= held;
            amount -= (int)MathF.Round(held);
            if (player.HolyShield <= 0.01f) BreakShield(player);
            return Math.Max(0, amount);
        }

        void BreakShield(Player player)
        {
            player.HolyShield = 0;
            player.HolyShieldTicks = 0;
            var caster = FindPlayer(player.ShieldFrom);
            if (player.ShieldBurst > 0 && caster != null)
            {
                HitArea(caster, player.Position, WardBurstReach, player.ShieldBurst, false, player.ShieldSlot + 1, SkillTag.Magic | SkillTag.Holy);
                _events.Add(new SimEvent(SimEventType.Burst, caster.Id, amount: player.ShieldSlot, position: player.Position));
            }
            player.ShieldBurst = 0;
        }

        // A deadly blow on one an angel keeps: they stand with AngelShare, guarded a while with 천사의 손길.
        void SaveByAngel(Player player)
        {
            if (player.Health > 0 || player.AngelTicks <= 0) return;
            player.AngelTicks = 0;
            player.Health = Math.Max(1, player.Stats.MaxHealth * AngelShare);
            if (player.AngelTouch) player.GuardTicks = Math.Max(player.GuardTicks, Ticks(AngelTouchSeconds));
            _events.Add(new SimEvent(SimEventType.Healed, player.Id, amount: (int)MathF.Round(player.Health)));
        }

        // A fallen player loses every boon of a priest.
        static void ClearHoly(Player player)
        {
            bool graces = player.Graces.Count > 0;
            player.Graces.Clear();
            player.HolyShield = 0;
            player.HolyShieldTicks = 0;
            player.TakenLessTicks = 0;
            player.AngelTicks = 0;
            player.ImmuneTicks = 0;
            player.RenewTicks = 0;
            if (graces) player.RefreshStats();
        }

        // Once a tick: the boons running out, 지속 치유's beats, the aura, the springs and fields, the second rings,
        // the bolts passing through allies and the life chains.
        void UpdatePriest()
        {
            foreach (var player in _players)
            {
                if (player.Graces.Count > 0)
                {
                    foreach (var grace in player.Graces) grace.TicksLeft--;
                    if (player.Graces.RemoveAll(g => g.TicksLeft <= 0) > 0) player.RefreshStats();
                }
                if (player.HolyShieldTicks > 0 && --player.HolyShieldTicks == 0) player.HolyShield = 0;
                if (player.TakenLessTicks > 0) player.TakenLessTicks--;
                if (player.AngelTicks > 0) player.AngelTicks--;
                if (player.ImmuneTicks > 0)
                {
                    player.ImmuneTicks--;
                    Cleanse(player.Afflictions);
                }
                if (player.RenewTicks > 0)
                {
                    player.RenewTicks--;
                    if (player.RenewTicks % TicksPerSecond == 0 && !player.IsDead)
                        PriestHeal(FindPlayer(player.RenewFrom) ?? player, player, player.RenewShare);
                }
                Aura(player);
            }
            UpdateHolyFields();
            UpdateLightRings();
            HealingBolts();
            if (_lifeChains.Count > 0)
                foreach (var id in _lifeChains.Keys.ToList())
                    if (--_lifeChains[id] <= 0) _lifeChains.Remove(id);
        }

        void Aura(Player player)
        {
            for (int slot = 0; slot < player.Skills.Count; slot++)
            {
                var skill = player.Skills[slot];
                if (skill.Rule != SkillRuleNames.FaithAura || !player.HasBuff(slot)) continue;
                player.Mana -= AuraDrain / TicksPerSecond;
                if (player.Mana <= 0 || player.IsDead)
                {
                    player.Mana = Math.Max(0, player.Mana);
                    player.EndBuff(slot);
                    continue;
                }
                float share = player.Forked(skill, SkillForkRules.WideAura) ? WideAuraShare : 1;
                bool battle = player.Forked(skill, SkillForkRules.BattleAura);
                var modifiers = battle
                    ? new[] { new Modifier(StatType.Armor, ModifierKind.Increased, (int)MathF.Round(BattleAuraArmor * share)) }
                    : new[] { new Modifier(StatType.ManaRegen, ModifierKind.Flat, (int)MathF.Round(AuraManaRegen * share)) };
                bool beat = Tick % TicksPerSecond == 0;
                string key = "aura" + player.Id;
                foreach (var ally in AlliesAround(player, player.Position, player.RadiusOf(skill)))
                {
                    var grace = ally.Graces.FirstOrDefault(g => g.Key == key);
                    if (grace != null) grace.TicksLeft = Ticks(0.5f);
                    else Bless(ally, key, modifiers, Ticks(0.5f), 1);
                    if (beat && !battle) PriestHeal(player, ally, AuraHealShare * share);
                }
            }
        }

        void UpdateHolyFields()
        {
            foreach (var field in _holyFields)
            {
                field.TicksLeft--;
                var owner = FindPlayer(field.OwnerId);
                if (owner == null) continue;
                if (field.Follow && !owner.IsDead) field.Centre = owner.Position;
                if (--field.BeatIn > 0) continue;
                field.BeatIn = Ticks(1);
                foreach (var ally in _players)
                    if (!ally.IsDead && Vec2.Distance(ally.Position, field.Centre) <= field.Radius + PlayerRadius) PriestHeal(owner, ally, field.Share);
                if (field.Damage > 0)
                    StrikeHoly(owner, field.Centre, field.Radius, field.Damage, field.Critical, field.Slot + 1, SkillTag.Magic | SkillTag.Holy, false);
                _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: field.Slot, position: field.Centre));
            }
            _holyFields.RemoveAll(f => f.TicksLeft <= 0);
        }

        void UpdateLightRings()
        {
            foreach (var ring in _lightRings)
            {
                if (--ring.TicksLeft > 0) continue;
                var owner = FindPlayer(ring.OwnerId);
                if (owner == null) continue;
                StrikeHoly(owner, ring.Centre, ring.Radius, ring.Damage, ring.Critical, ring.Slot + 1, SkillTag.Magic | SkillTag.Holy, false);
                _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: ring.Slot, position: ring.Centre));
            }
            _lightRings.RemoveAll(r => r.TicksLeft <= 0);
        }

        // 빛의 화살 mends each ally it passes through, once.
        void HealingBolts()
        {
            foreach (var projectile in _projectiles)
            {
                if (!projectile.Friendly || projectile.Skill?.Rule != SkillRuleNames.HolyBolt) continue;
                var owner = FindPlayer(projectile.Source);
                if (owner == null) continue;
                foreach (var ally in _players)
                {
                    if (ally == owner || ally.IsDead || projectile.Pierced.Contains(ally.Id)) continue;
                    if (Vec2.Distance(ally.Position, projectile.Position) > projectile.Radius + PlayerRadius) continue;
                    projectile.Pierced.Add(ally.Id);
                    PriestHeal(owner, ally, BoltHealShare);
                }
            }
        }

        // The ground marks the screens draw (WorldHost.Snapshot's props): the summoner's and the
        // priest's springs, and the fields of light.
        public IEnumerable<(int Id, PropKind Kind, Vec2 At, float Radius, byte Mark)> GroundMarks()
        {
            foreach (var spring in _springs) yield return (spring.Id, PropKind.Spring, spring.Centre, SpringReach, (byte)0);
            foreach (var field in _holyFields) yield return (field.Id, PropKind.Spring, field.Centre, field.Radius, (byte)1);
        }
    }
}
