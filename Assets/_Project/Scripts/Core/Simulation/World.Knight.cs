using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // A knight's timers (World.Knight.cs): the host's alone, nothing of it is sent but the resolve.
    public sealed class KnightState
    {
        // Ticks since the knight last struck or was struck: past ResolveIdleSeconds the resolve falls.
        internal int Idle;
        // Ticks before another blow taken gives resolve (ResolveHurtSeconds).
        internal int HurtGap;
        // 막기 자세: ticks left, its slot, whether 되받아치기 answered already, whether it is 버티기.
        internal int BlockTicks;
        internal int BlockSlot = -1;
        internal bool Riposted;
        internal bool Holding;
        // What the blocks of the last RetributionSeconds turned aside (응징), as (ticks left, amount).
        internal readonly List<(int Ticks, float Amount)> Blocked = new List<(int, float)>();
        // 도전장: the one challenged and the ticks left.
        internal int ChallengeId;
        internal int ChallengeTicks;
        // 수호의 맹세: the allies linked, the share taken for them, the ticks left.
        internal readonly List<int> OathAllies = new List<int>();
        internal float OathShare;
        internal int OathTicks;
        // 회오리: ticks left, the beat clock, a beat's damage, its slot.
        internal int CycloneTicks;
        internal int CycloneBeat;
        internal float CycloneDamage;
        internal bool CycloneCritical;
        internal int CycloneSlot = -1;
        // 철갑: the clock of its resolve.
        internal int IronTicks;
        // 전장의 깃발: where, ticks left, how strong.
        internal Vec2 BannerAt;
        internal int BannerTicks;
        internal float BannerBoost;
        internal IReadOnlyList<Modifier> BannerModifiers;
        // 여진: the slams still to come.
        internal readonly List<Aftershock> Shocks = new List<Aftershock>();

        internal sealed class Aftershock
        {
            internal int Ticks;
            internal Vec2 Centre;
            internal float Radius;
            internal float Damage;
            internal bool Critical;
            internal int Cause;
            internal SkillTag Tags;
        }

        internal void Clear()
        {
            HurtGap = 0;
            BlockTicks = 0;
            BlockSlot = -1;
            Riposted = false;
            Holding = false;
            Blocked.Clear();
            ChallengeId = 0;
            ChallengeTicks = 0;
            OathAllies.Clear();
            OathShare = 0;
            OathTicks = 0;
            CycloneTicks = 0;
            CycloneSlot = -1;
            IronTicks = 0;
            BannerTicks = 0;
            Shocks.Clear();
        }
    }

    // The knight (Docs/ClassW1/knight.md): resolve (ClassMechanics.Resolve, 0 to 10, 12 with 철벽) is 1 a blow taken (once
    // each ResolveHurtSeconds), 2 a block, 1 a shield bash landing; each point is ResolveLess less damage taken, and it
    // falls 1 a second after ResolveIdleSeconds out of a fight. The ultimates spend all of it, 결의의 함성 and 대지 강타
    // some. A shield (weapon kind "shield") in either weapon slot makes the block wider and stronger, held or not.
    public sealed partial class World
    {
        public const string ShieldKind = "shield";
        public const float ResolveIdleSeconds = 5;
        public const float ResolveFallSeconds = 1;
        public const float ResolveHurtSeconds = 0.5f;
        public const float ResolveLess = 0.02f;
        // 방패 밀치기: the arc, how far it pushes (넓은 밀치기: wider, a point a monster up to three), 방패 강타's stun.
        public const float BashArc = 90;
        public const float WideBashArc = 180;
        public const float BashPush = 2;
        public const int WideBashMost = 3;
        public const float ShieldSlamStunSeconds = 0.8f;
        // 막기 자세: the arc and share blocked, with a shield; resolve a block; 되받아치기; 버티기.
        public const float BlockArc = 120;
        public const float BlockShare = 0.6f;
        public const float ShieldBlockArc = 180;
        public const float ShieldBlockShare = 0.8f;
        public const int BlockResolve = 2;
        public const float RiposteReach = 1.6f;
        public const float RiposteDamage = 200;
        public const float HoldSeconds = 3;
        public const float HoldManaPerSecond = 4;
        // 도발: a boss is drawn for half as long; 도전장 and 함성 도발.
        public const float BossTauntShare = 0.5f;
        public const float ChallengeSeconds = 6;
        public const float ChallengeLess = 0.2f;
        public const float RoarArmorLess = 0.15f;
        public const float RoarSeconds = 4;
        // 방패 돌진: the stun of the first met (돌파: all, shorter); 지키러 가기's cone and shields.
        public const float ChargeStunSeconds = 1;
        public const float BreakthroughStunSeconds = 0.5f;
        public const float RushArc = 90;
        public const float RushShieldShare = 0.1f;
        public const float RushShieldSeconds = 3;
        // 수호의 맹세: the share taken (굳은 맹세, 맹세의 사슬), alone.
        public const float OathShare = 0.3f;
        public const float FirmOathShare = 0.5f;
        public const float OathChainShare = 0.2f;
        public const float OathChainReach = 4;
        public const int LoneOathResolve = 3;
        public const float LoneOathLess = 0.1f;
        // 회전베기: 회오리's time, beat and the whole it strikes (300 of 220 before the 2026-11-30 numbers); 결의 베기.
        public const float CycloneSeconds = 1.5f;
        public const float CycloneBeatSeconds = 0.3f;
        public const float CycloneShare = 300f / 220f;
        public const int CleaveResolve = 2;
        public const float CleaveFactor = 2;
        // 반격: more for each point of armour (150% and 25%p each 10 before, kept in proportion), at most; 응징's window; the arc.
        public const float CounterArmorStep = 60;
        public const float CounterArmorMost = 5f / 3f;
        public const float RetributionSeconds = 3;
        public const float CounterArc = 120;
        // 강철 피부: 철갑's resolve every so often; 가시 갑옷's share of the armour.
        public const float IroncladSeconds = 2;
        public const float SpikedArmorShare = 1;
        // 방패 던지기: the cone it seeks the first in, the reach of a bounce, 묵직한 방패's stun.
        public const float ThrowArc = 60;
        public const float BounceReach = 4;
        public const float HeavyShieldStunSeconds = 1.5f;
        // 결의의 함성: resolve spent and how much stronger; 전장의 깃발's reach.
        public const int RallyResolve = 3;
        public const float RallyBoost = 1.5f;
        public const float BannerReach = 4;
        // 대지 강타: resolve spent at most, more a point; 여진's waits and share; 균열's line.
        public const int SlamResolveMost = 5;
        public const float SlamResolveMore = 0.2f;
        public const float AftershockShare = 0.5f;
        public const float FirstShockSeconds = 1;
        public const float SecondShockSeconds = 1.5f;
        public const float FissureLength = 6;
        public const float FissureHalfWidth = 0.75f;
        // 성벽: the shield's share of the most health, more a point, at most.
        public const float BulwarkBase = 0.1f;
        public const float BulwarkPerResolve = 0.04f;
        public const float BulwarkMost = 0.5f;
        // 심판의 검: more a point, at most.
        public const float JudgementPerResolve = 0.1f;
        public const float JudgementMost = 2;

        static readonly IReadOnlyList<Modifier> HoldSlow = KnightModifiers("MoveSpeed-50%");
        static readonly IReadOnlyList<Modifier> CycloneSlow = KnightModifiers("MoveSpeed-30%");
        static readonly IReadOnlyList<Modifier> FirmOathArmor = KnightModifiers("Armor+30%");
        static readonly IReadOnlyList<Modifier> FuryCry = KnightModifiers("Melee:Damage+50%;AttackSpeed+20%");

        // 함성 도발: the monsters and bosses whose armour is down, and the ticks left.
        readonly Dictionary<int, int> _roars = new Dictionary<int, int>();

        static IReadOnlyList<Modifier> KnightModifiers(string cell) =>
            ModifierSyntax.ParseList(cell).Select(range => new Modifier(range.Stat, range.Kind, range.Min, range.Tags)).ToList();

        static bool IsKnight(Player player) => player?.Mechanic?.Id == ClassMechanics.Resolve;

        // The most resolve the knight holds: 10, 12 with 철벽.
        public static int ResolveCapOf(Player player) =>
            Math.Min(ClassMechanics.ResolveCap, ClassMechanics.ResolveMax + Math.Max(0, player?.Stats.Effects.ResolveMore ?? 0));

        // Whether a shield is in either weapon slot (held or carried).
        public static bool HasShield(Player player) =>
            IsShield(player?.Equipment[ItemSlot.Weapon]) || IsShield(player?.Equipment.Spare);

        static bool IsShield(Item item) => item?.Base.Kind?.Id == ShieldKind;

        void AddResolve(Player player, int points)
        {
            if (!IsKnight(player) || player.IsDead || points <= 0) return;
            player.MechanicValue = Math.Min(ResolveCapOf(player), player.MechanicValue + points);
            player.Knight.Idle = 0;
        }

        // Spends up to most resolve; what was spent.
        static int SpendResolve(Player player, int most)
        {
            int spent = Math.Min(most, player.MechanicValue);
            player.MechanicValue -= spent;
            return spent;
        }

        // A knight's blow lands: the fight goes on.
        static void KnightStruck(Player player)
        {
            if (IsKnight(player)) player.Knight.Idle = 0;
        }

        // A monster's or boss's armour after 함성 도발.
        float RoaredArmor(int id, float armor) => armor > 0 && _roars.ContainsKey(id) ? armor * (1 - RoarArmorLess) : armor;

        // What a knight's skill does (Perform calls it); false for one it leaves to the usual.
        bool PerformKnight(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            if (skill.Class?.Id != "warrior" || skill.Rule.Length == 0) return false;
            switch (skill.Rule)
            {
                case SkillRuleNames.ShieldBash: ShieldBash(player, skill, slot); return true;
                case SkillRuleNames.BlockStance: BlockStance(player, skill, slot); return true;
                case SkillRuleNames.KnightTaunt: TauntAround(player, skill, slot, aim); return true;
                case SkillRuleNames.ShieldCharge: ShieldCharge(player, skill, slot, aim); return true;
                case SkillRuleNames.GuardianOath: SwearOath(player, skill, slot, aim); return true;
                case SkillRuleNames.SpinSlash: SpinSlash(player, skill, slot); return true;
                case SkillRuleNames.CounterStrike: CounterStrike(player, skill, slot); return true;
                case SkillRuleNames.IronSkin:
                    if (slot < player.Skills.Count) player.StartBuff(slot);
                    player.Knight.IronTicks = 0;
                    return true;
                case SkillRuleNames.ShieldThrow: ThrowShield(player, skill, slot); return true;
                case SkillRuleNames.RallyingCry: RallyingCry(player, skill, slot); return true;
                case SkillRuleNames.EarthSlam: EarthSlam(player, skill, slot); return true;
                case SkillRuleNames.Bulwark: Bulwark(player, skill, slot); return true;
                case SkillRuleNames.JudgementSword: JudgementSword(player, skill, slot); return true;
            }
            return false;
        }

        void ShieldBash(Player player, SkillDefinition skill, int slot)
        {
            float damage = RollSkill(player, skill, out bool critical);
            bool slam = player.Forked(skill, SkillForkRules.ShieldSlam);
            bool wide = player.Forked(skill, SkillForkRules.WideBash);
            var struck = StrikeArc(player, player.RadiusOf(skill), wide ? WideBashArc : BashArc, damage, critical, slot + 1, player.ContextFor(skill), knockback: false);
            foreach (var (id, _) in struck)
            {
                var enemy = FindEnemy(id);
                if (enemy == null || enemy.IsDead) continue;
                if (slam) enemy.Afflictions.StunTicks = Math.Max(enemy.Afflictions.StunTicks, Ticks(ShieldSlamStunSeconds));
                else
                {
                    var away = enemy.Position - player.Position;
                    enemy.Knockback = Knock(enemy, away.LengthSquared > 1e-6f ? away.Normalized : player.Facing, KnockbackSpeed * BashPush);
                }
            }
            if (struck.Count > 0) AddResolve(player, wide ? Math.Min(WideBashMost, struck.Count) : 1);
        }

        void BlockStance(Player player, SkillDefinition skill, int slot)
        {
            var state = player.Knight;
            bool hold = player.Forked(skill, SkillForkRules.HoldBlock);
            int ticks = hold ? Ticks(HoldSeconds) : player.DurationFor(skill);
            float longer = player.Stats.Effects.BlockLonger;
            if (longer > 0) ticks += Ticks(longer);
            state.BlockTicks = ticks;
            state.BlockSlot = slot;
            state.Riposted = false;
            state.Holding = hold;
            if (slot < player.Skills.Count)
            {
                player.StartBuff(slot);
                player.SetBuffTicks(slot, ticks);
                // Its wait runs once the stance is over (defensive), however long it held.
                player.SetCooldown(slot, player.CooldownFor(skill) + ticks);
            }
            if (hold) Bless(player, SkillForkRules.HoldBlock, HoldSlow, ticks, 1);
        }

        void EndBlock(Player player)
        {
            var state = player.Knight;
            state.BlockTicks = 0;
            if (state.Holding)
            {
                if (player.Graces.RemoveAll(g => g.Key == SkillForkRules.HoldBlock) > 0) player.RefreshStats();
                if (state.BlockSlot >= 0 && state.BlockSlot < player.Skills.Count) player.EndBuff(state.BlockSlot);
            }
            state.Holding = false;
        }

        void TauntAround(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            var state = player.Knight;
            float reach = player.RadiusOf(skill);
            int ticks = player.DurationFor(skill);
            if (player.Forked(skill, SkillForkRules.Challenge))
            {
                // The one nearest where the knight aims, a boss too, for longer.
                var spot = player.Position + (aim.IsFinite && aim.Length > 1f ? aim : player.Facing * Math.Min(2, reach));
                Enemy nearestEnemy = _enemies.Where(e => !e.IsDead && !e.Away && Vec2.Distance(e.Position, player.Position) <= reach + e.Definition.Radius)
                    .OrderBy(e => Vec2.Distance(e.Position, spot)).ThenBy(e => e.Id).FirstOrDefault();
                Boss nearestBoss = _bosses.Where(b => !b.IsDead && Vec2.Distance(b.Meet(player.Position), player.Position) <= reach + b.Definition.Radius)
                    .OrderBy(b => Vec2.Distance(b.Position, spot)).ThenBy(b => b.Id).FirstOrDefault();
                int challenge = Ticks(ChallengeSeconds);
                if (nearestBoss != null && (nearestEnemy == null || Vec2.Distance(nearestBoss.Position, spot) <= Vec2.Distance(nearestEnemy.Position, spot)))
                {
                    Taunt(nearestBoss, player.Id, challenge);
                    state.ChallengeId = nearestBoss.Id;
                }
                else if (nearestEnemy != null)
                {
                    Taunt(nearestEnemy, player.Id, challenge);
                    state.ChallengeId = nearestEnemy.Id;
                }
                else state.ChallengeId = 0;
                state.ChallengeTicks = state.ChallengeId != 0 ? challenge : 0;
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
                return;
            }
            bool roar = player.Forked(skill, SkillForkRules.RoaringTaunt);
            foreach (var enemy in _enemies)
            {
                if (enemy.IsDead || enemy.Away || Vec2.Distance(enemy.Position, player.Position) > reach + enemy.Definition.Radius) continue;
                Taunt(enemy, player.Id, ticks);
                if (roar) _roars[enemy.Id] = Ticks(RoarSeconds);
            }
            foreach (var boss in _bosses)
            {
                if (boss.IsDead || Vec2.Distance(boss.Meet(player.Position), player.Position) > reach + boss.Definition.Radius) continue;
                Taunt(boss, player.Id, Math.Max(1, (int)MathF.Round(ticks * BossTauntShare)));
                if (roar) _roars[boss.Id] = Ticks(RoarSeconds);
            }
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
        }

        void ShieldCharge(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            var start = player.Position;
            var doors = DoorsFor(player);
            if (player.Forked(skill, SkillForkRules.RushToAlly) && RushAlly(player, skill) is Player ally)
            {
                // To the ally's side, then a shield on both.
                var to = ally.Position - player.Position;
                float length = Math.Max(0, to.Length - PlayerRadius * 2 - 0.1f);
                var way = to.Normalized;
                for (float gone = 0; gone < length; gone += DashStep)
                {
                    var next = Collision.Move(Map, player.Position, PlayerRadius, way * Math.Min(DashStep, length - gone), passable: doors);
                    if (Vec2.Distance(next, player.Position) < 1e-4f) break;
                    player.Position = next;
                }
                player.Facing = way;
                int ticks = Ticks(RushShieldSeconds);
                GiveShield(player, player, player.Stats.MaxHealth * RushShieldShare, ticks, 0, slot);
                GiveShield(player, ally, ally.Stats.MaxHealth * RushShieldShare, ticks, 0, slot);
                if (Vec2.Distance(start, player.Position) > 1e-4f) player.Corrections++;
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
                return;
            }
            bool through = player.Forked(skill, SkillForkRules.Breakthrough);
            float damage = RollSkill(player, skill, out bool critical);
            var tags = player.ContextFor(skill);
            float reach = player.RadiusOf(skill);
            var hit = new HashSet<int>();
            bool stopped = false;
            for (float gone = 0; gone < skill.Range && !stopped; gone += DashStep)
            {
                var next = Collision.Move(Map, player.Position, PlayerRadius, player.Facing * Math.Min(DashStep, skill.Range - gone), passable: doors);
                if (Vec2.Distance(next, player.Position) < 1e-4f) break;
                player.Position = next;
                foreach (var enemy in _enemies.ToList())
                {
                    if (enemy.IsDead || enemy.Away || hit.Contains(enemy.Id) || Vec2.Distance(enemy.Position, player.Position) > reach + enemy.Definition.Radius) continue;
                    bool first = hit.Count == 0;
                    hit.Add(enemy.Id);
                    HitEnemy(player, enemy, damage, critical, player.Position, tags, slot + 1, knockback: through);
                    if (!enemy.IsDead && (through || first))
                        enemy.Afflictions.StunTicks = Math.Max(enemy.Afflictions.StunTicks, Ticks(through ? BreakthroughStunSeconds : ChargeStunSeconds));
                    if (first && !through) stopped = true;
                }
                foreach (var boss in _bosses)
                {
                    if (boss.IsDead || hit.Contains(boss.Id) || Vec2.Distance(boss.Meet(player.Position), player.Position) > reach + boss.Definition.Radius) continue;
                    bool first = hit.Count == 0;
                    hit.Add(boss.Id);
                    HitBoss(player, boss, damage, critical, tags, slot + 1);
                    if (first && !through) stopped = true;
                }
            }
            if (Vec2.Distance(start, player.Position) > 1e-4f) player.Corrections++;
        }

        // 지키러 가기: the living ally nearest within the dash's reach in the cone ahead, if any.
        Player RushAlly(Player player, SkillDefinition skill) =>
            _players.Where(p => p != player && !p.IsDead && Vec2.Distance(p.Position, player.Position) <= skill.Range + PlayerRadius * 2
                    && Combat.InArc(player.Position, player.Facing, p.Position, PlayerRadius, skill.Range + PlayerRadius, RushArc))
                .OrderBy(p => Vec2.Distance(p.Position, player.Position)).ThenBy(p => p.Id).FirstOrDefault();

        void SwearOath(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            var state = player.Knight;
            int ticks = player.DurationFor(skill);
            if (slot < player.Skills.Count) player.StartBuff(slot);
            state.OathAllies.Clear();
            if (player.Forked(skill, SkillForkRules.OathChain))
            {
                foreach (var ally in AlliesAround(player, player.Position, OathChainReach))
                    if (ally != player) state.OathAllies.Add(ally.Id);
                state.OathShare = OathChainShare;
            }
            else
            {
                var ally = AllyNear(player, aim, skill.Range);
                if (ally != player) state.OathAllies.Add(ally.Id);
                state.OathShare = player.Forked(skill, SkillForkRules.FirmOath) ? FirmOathShare : OathShare;
            }
            if (state.OathAllies.Count == 0)
            {
                // Alone: resolve and a little less taken.
                state.OathTicks = 0;
                AddResolve(player, LoneOathResolve);
                Lessen(player, LoneOathLess, ticks);
            }
            else
            {
                state.OathTicks = ticks;
                if (player.Forked(skill, SkillForkRules.FirmOath)) Bless(player, SkillForkRules.FirmOath, FirmOathArmor, ticks, 1);
            }
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
        }

        void SpinSlash(Player player, SkillDefinition skill, int slot)
        {
            float damage = RollSkill(player, skill, out bool critical);
            if (player.Forked(skill, SkillForkRules.CycloneSpin))
            {
                var state = player.Knight;
                state.CycloneTicks = Ticks(CycloneSeconds);
                state.CycloneBeat = 0;
                state.CycloneSlot = slot;
                state.CycloneCritical = critical;
                int beats = Math.Max(1, (int)MathF.Round(CycloneSeconds / CycloneBeatSeconds));
                state.CycloneDamage = damage * CycloneShare / beats;
                Bless(player, SkillForkRules.CycloneSpin, CycloneSlow, state.CycloneTicks, 1);
                return;
            }
            if (player.Forked(skill, SkillForkRules.ResolveCleave) && player.MechanicValue >= CleaveResolve)
            {
                SpendResolve(player, CleaveResolve);
                damage *= CleaveFactor;
            }
            HitArea(player, player.Position, player.RadiusOf(skill), damage, critical, slot + 1, player.ContextFor(skill));
        }

        void CounterStrike(Player player, SkillDefinition skill, int slot)
        {
            float damage = RollSkill(player, skill, out bool critical);
            damage *= 1 + Math.Min(CounterArmorMost, Math.Max(0, player.Stats.Armor) / CounterArmorStep);
            if (player.Forked(skill, SkillForkRules.Retribution)) damage += player.Knight.Blocked.Sum(b => b.Amount);
            bool wide = player.Forked(skill, SkillForkRules.WideCounter);
            StrikeArc(player, player.RadiusOf(skill), wide ? 360 : CounterArc, damage, critical, slot + 1, player.ContextFor(skill));
        }

        // 철갑 (강철 피부 ㄱ): while it lasts, a blow's push does not move the knight (World.Affect).
        static bool Steadfast(Player player) =>
            BuffOn(player, SkillRuleNames.IronSkin) is int iron && iron >= 0 && player.Forked(player.Skills[iron], SkillForkRules.Ironclad);

        // 방패 던지기: the shield flies (a friendly projectile the knight's code steers, World.FlyShield) to the first
        // ahead within range, strikes it on arrival, then on to the nearest not yet struck within BounceReach of the
        // last, so many in all; then back by the first, striking it again, to the knight's hand. With none ahead it
        // flies out the range and back striking nothing.
        void ThrowShield(Player player, SkillDefinition skill, int slot)
        {
            float damage = RollSkill(player, skill, out bool critical);
            bool heavy = player.Forked(skill, SkillForkRules.HeavyShield);
            var first = Targets(player.Position).Where(t => Combat.InArc(player.Position, player.Facing, t.Position, t.Radius, skill.Range, ThrowArc))
                .OrderBy(t => Vec2.Distance(t.Position, player.Position)).ThenBy(t => t.Id).FirstOrDefault();
            var flight = new ShieldFlight
            {
                Player = player,
                Damage = damage,
                Critical = critical,
                Heavy = heavy,
                Count = heavy ? 1 : Math.Max(1, player.CountOf(skill)),
                Tags = player.ContextFor(skill),
                Slot = slot,
                First = first.Id,
                Target = first.Id,
                Point = player.Position + player.Facing * skill.Range,
            };
            var shield = new Projectile(_nextId++, player.Id, slot + 1, player.Position, player.Facing * ShieldSpeed, ShieldRadius, 0,
                Ticks(ShieldMostSeconds), friendly: true, tags: flight.Tags, critical: critical)
            {
                Look = ShotLook.Shield,
                Shield = flight,
            };
            _projectiles.Add(shield);
        }

        // 방패 던지기's flight: how fast, how big it is drawn, and how long at most before it is gone.
        public const float ShieldSpeed = 18;
        const float ShieldRadius = 0.3f;
        const float ShieldMostSeconds = 6;

        internal sealed class ShieldFlight
        {
            internal Player Player;
            internal float Damage;
            internal bool Critical;
            internal bool Heavy;
            internal int Count;
            internal SkillTag Tags;
            internal int Slot;
            internal int First;
            // Whom it flies at now (0 for Point, the end of its range when none was ahead), whom it has struck,
            // whether it is coming back by the first and whether it is on its way to the hand.
            internal int Target;
            internal Vec2 Point;
            internal readonly List<int> Struck = new List<int>();
            internal bool Back;
            internal bool Home;
        }

        // One tick of the shield's flight; true once it is back in the hand (or its knight gone).
        bool FlyShield(Projectile shield)
        {
            var flight = shield.Shield;
            var player = flight.Player;
            if (player.IsDead || !_players.Contains(player) || --shield.RemainingTicks <= 0) return true;
            float step = ShieldSpeed * TickSeconds;
            Vec2 to;
            float reach;
            if (flight.Home)
            {
                to = player.Position;
                reach = PlayerRadius;
            }
            else if (flight.Target == 0)
            {
                to = flight.Point;
                reach = 0;
            }
            else
            {
                var target = Targets().FirstOrDefault(t => t.Id == flight.Target);
                if (target.Id == 0)
                {
                    // Felled or gone before the shield came: on to the next, or back.
                    NextShieldTarget(flight, shield.Position);
                    return false;
                }
                to = target.Position;
                reach = target.Radius;
            }
            var way = to - shield.Position;
            float distance = way.Length;
            if (distance > step + reach)
            {
                shield.Velocity = way * (ShieldSpeed / distance);
                shield.Position += shield.Velocity * TickSeconds;
                return false;
            }
            shield.Position = distance > reach ? shield.Position + way * ((distance - reach) / distance) : shield.Position;
            if (flight.Home) return true;
            if (flight.Target == 0)
            {
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: flight.Slot, position: flight.Point));
                flight.Home = true;
                return false;
            }
            StrikeTarget(player, flight.Target, flight.Damage, flight.Critical, flight.Tags, flight.Slot + 1);
            if (flight.Heavy && FindEnemy(flight.Target) is Enemy stunned && !stunned.IsDead)
                stunned.Afflictions.StunTicks = Math.Max(stunned.Afflictions.StunTicks, Ticks(HeavyShieldStunSeconds));
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: flight.Slot, position: to));
            if (flight.Back) flight.Home = true;
            else
            {
                flight.Struck.Add(flight.Target);
                NextShieldTarget(flight, to);
            }
            return false;
        }

        // After a strike on the way out: the nearest not yet struck within BounceReach while there are bounces left,
        // else back by the first (if it still stands), else home.
        void NextShieldTarget(ShieldFlight flight, Vec2 from)
        {
            if (!flight.Back && flight.Struck.Count < flight.Count)
            {
                var next = Targets(from).Where(t => !flight.Struck.Contains(t.Id) && Vec2.Distance(t.Position, from) <= BounceReach + t.Radius)
                    .OrderBy(t => Vec2.Distance(t.Position, from)).ThenBy(t => t.Id).FirstOrDefault();
                if (next.Id != 0)
                {
                    flight.Target = next.Id;
                    return;
                }
            }
            if (!flight.Back && flight.First != 0 && Targets().Any(t => t.Id == flight.First))
            {
                flight.Back = true;
                flight.Target = flight.First;
                return;
            }
            flight.Home = true;
        }

        // Every living monster and boss as (id, where, how big); the default has id 0. A boss of many parts stands where it is
        // met from there (Boss.Meet).
        IEnumerable<(int Id, Vec2 Position, float Radius)> Targets(Vec2? near = null)
        {
            foreach (var enemy in _enemies)
                if (!enemy.IsDead && !enemy.Away) yield return (enemy.Id, enemy.Position, enemy.Definition.Radius);
            foreach (var boss in _bosses)
                if (!boss.IsDead) yield return (boss.Id, near is Vec2 from ? boss.Meet(from) : boss.Position, boss.Definition.Radius);
        }

        void StrikeTarget(Player player, int id, float damage, bool critical, SkillTag tags, int cause)
        {
            var enemy = FindEnemy(id);
            if (enemy != null)
            {
                if (!enemy.IsDead) HitEnemy(player, enemy, damage, critical, player.Position, tags, cause, knockback: false);
                return;
            }
            var boss = FindBoss(id);
            if (boss != null && !boss.IsDead) HitBoss(player, boss, damage, critical, tags, cause);
        }

        void RallyingCry(Player player, SkillDefinition skill, int slot)
        {
            float boost = 1;
            if (player.MechanicValue >= RallyResolve)
            {
                SpendResolve(player, RallyResolve);
                boost = RallyBoost;
            }
            int ticks = player.DurationFor(skill);
            if (player.Forked(skill, SkillForkRules.FuryCry))
                Bless(player, SkillRuleNames.RallyingCry, FuryCry, ticks, boost);
            else if (player.Forked(skill, SkillForkRules.BattleBanner))
            {
                var state = player.Knight;
                state.BannerAt = player.Position;
                state.BannerTicks = ticks;
                state.BannerBoost = boost;
                state.BannerModifiers = skill.Modifiers;
                Banner(player);
            }
            else
                foreach (var ally in AlliesAround(player, player.Position, player.RadiusOf(skill)))
                    Bless(ally, SkillRuleNames.RallyingCry, skill.Modifiers, ticks, boost);
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
        }

        // 전장의 깃발: those inside are blessed a little longer than until the next look.
        void Banner(Player player)
        {
            var state = player.Knight;
            int ticks = Math.Min(state.BannerTicks, Ticks(0.5f) + 1);
            foreach (var ally in _players)
            {
                if (ally.IsDead || Vec2.Distance(ally.Position, state.BannerAt) > BannerReach + PlayerRadius) continue;
                Bless(ally, SkillRuleNames.RallyingCry, state.BannerModifiers, ticks, state.BannerBoost);
            }
        }

        void EarthSlam(Player player, SkillDefinition skill, int slot)
        {
            float damage = RollSkill(player, skill, out bool critical);
            damage *= 1 + SlamResolveMore * SpendResolve(player, SlamResolveMost);
            var tags = player.ContextFor(skill);
            if (player.Forked(skill, SkillForkRules.Fissure))
            {
                StrikeLine(player, player.Position, player.Position + player.Facing * FissureLength, FissureHalfWidth, damage, critical, slot + 1, tags, 0);
                return;
            }
            float radius = player.RadiusOf(skill);
            HitArea(player, player.Position, radius, damage, critical, slot + 1, tags);
            StunAround(player.Position, radius, player.DurationFor(skill));
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
            if (!player.Forked(skill, SkillForkRules.Aftershock)) return;
            foreach (float seconds in new[] { FirstShockSeconds, SecondShockSeconds })
                player.Knight.Shocks.Add(new KnightState.Aftershock
                {
                    Ticks = Ticks(seconds), Centre = player.Position, Radius = radius, Damage = damage * AftershockShare,
                    Critical = critical, Cause = slot + 1, Tags = tags,
                });
        }

        // Stuns the monsters around a spot; a boss is never stunned.
        void StunAround(Vec2 centre, float radius, int ticks)
        {
            foreach (var enemy in _enemies)
            {
                if (enemy.IsDead || enemy.Away || Vec2.Distance(enemy.Position, centre) > radius + enemy.Definition.Radius) continue;
                enemy.Afflictions.StunTicks = Math.Max(enemy.Afflictions.StunTicks, ticks);
            }
        }

        void Bulwark(Player player, SkillDefinition skill, int slot)
        {
            int resolve = SpendResolve(player, player.MechanicValue);
            float share = Math.Min(BulwarkMost, BulwarkBase + BulwarkPerResolve * resolve);
            int ticks = player.DurationFor(skill);
            foreach (var ally in AlliesAround(player, player.Position, player.RadiusOf(skill)))
                GiveShield(player, ally, ally.Stats.MaxHealth * share, ticks, 0, slot);
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
        }

        void JudgementSword(Player player, SkillDefinition skill, int slot)
        {
            float damage = RollSkill(player, skill, out bool critical);
            int resolve = SpendResolve(player, player.MechanicValue);
            damage *= Math.Min(JudgementMost, 1 + JudgementPerResolve * resolve);
            var centre = player.Position + player.Facing * skill.Range;
            float radius = player.RadiusOf(skill);
            HitArea(player, centre, radius, damage, critical, slot + 1, player.ContextFor(skill), knockback: false);
            StunAround(centre, radius, player.DurationFor(skill));
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: centre));
        }

        // A blow on a player, armour already weighed: an ally linked by an oath passes a share to the knight; a knight
        // blocks (막기 자세), takes less for resolve and 도전장, answers (가시 갑옷, 불굴, 되받아치기) and gains resolve.
        int KnightTaken(Player player, int source, int amount)
        {
            if (amount <= 0) return amount;
            amount = OathTaken(player, source, amount);
            if (!IsKnight(player)) return amount;
            var state = player.Knight;
            state.Idle = 0;
            // The resolve held as the blow lands (what this blow gives counts from the next).
            int resolve = player.MechanicValue;
            float taken = amount;
            if (state.ChallengeTicks > 0 && state.ChallengeId == source) taken *= 1 - ChallengeLess;
            if (state.BlockTicks > 0 && FromFront(player, source))
            {
                bool shield = HasShield(player);
                float blocked = taken * (shield ? ShieldBlockShare : BlockShare);
                taken -= blocked;
                state.Blocked.Add((Ticks(RetributionSeconds), blocked));
                AddResolve(player, BlockResolve);
                // 불굴: a share of what was blocked back to the one that struck.
                float reflect = player.Stats.Effects.BlockReflect;
                if (reflect > 0) GiveBack(player, source, blocked * reflect / 100f);
                Riposte(player);
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: state.BlockSlot, position: player.Position + player.Facing * 0.6f));
            }
            taken *= 1 - ResolveLess * resolve;
            // 가시 갑옷: the armour back on the one that struck.
            if (BuffOn(player, SkillRuleNames.IronSkin) is int iron && iron >= 0 && player.Forked(player.Skills[iron], SkillForkRules.SpikedArmor))
                GiveBack(player, source, player.Stats.Armor * SpikedArmorShare);
            if (state.HurtGap <= 0)
            {
                AddResolve(player, 1);
                state.HurtGap = Ticks(ResolveHurtSeconds);
            }
            if (TauntedBy(source, player.Id)) AddResolve(player, 1);
            return Math.Max(0, (int)MathF.Round(taken));
        }

        // Whether the one that struck stands in the block's arc ahead (a shield's is wider); one unknown is not blocked.
        bool FromFront(Player player, int source)
        {
            Vec2 at;
            float radius;
            if (FindEnemy(source) is Enemy enemy)
            {
                at = enemy.Position;
                radius = enemy.Definition.Radius;
            }
            else if (FindBoss(source) is Boss boss)
            {
                at = boss.Position;
                radius = boss.Definition.Radius;
            }
            else return false;
            return Combat.InArc(player.Position, player.Facing, at, radius, float.MaxValue / 4, HasShield(player) ? ShieldBlockArc : BlockArc);
        }

        bool TauntedBy(int source, int playerId)
        {
            if (FindEnemy(source) is Enemy enemy) return enemy.TauntTicks > 0 && enemy.TauntBy == playerId;
            if (FindBoss(source) is Boss boss) return boss.TauntTicks > 0 && boss.TauntBy == playerId;
            return false;
        }

        // 되받아치기: once a stance, the front at 200%.
        void Riposte(Player player)
        {
            var state = player.Knight;
            if (state.Riposted || state.BlockSlot < 0 || state.BlockSlot >= player.Skills.Count) return;
            var skill = player.Skills[state.BlockSlot];
            if (!player.Forked(skill, SkillForkRules.Riposte)) return;
            state.Riposted = true;
            var stats = player.Stats.ForSkill(skill);
            var context = player.ContextFor(skill) | SkillTag.Melee;
            bool critical = _random.Chance(stats.CritChanceFor(context) / 100f);
            float damage = stats.DamageFor(context) * RiposteDamage / 100f * SkillRules.DamageScale(player.PowerOf(skill))
                * (critical ? stats.CritDamageFor(context) / 100f : 1f);
            StrikeArc(player, RiposteReach, BlockArc, damage, critical, state.BlockSlot + 1, context);
        }

        // 수호의 맹세: the first knight linked to this player takes its share, less for its resolve, and gains a point.
        int OathTaken(Player player, int source, int amount)
        {
            foreach (var knight in _players)
            {
                if (knight == player || knight.IsDead || knight.Knight.OathTicks <= 0 || !knight.Knight.OathAllies.Contains(player.Id)) continue;
                float share = amount * knight.Knight.OathShare;
                if (share < 1) return amount;
                HurtPlayer(knight, source, share * (1 - ResolveLess * knight.MechanicValue), armor: false, dodge: false);
                AddResolve(knight, 1);
                return Math.Max(0, amount - (int)MathF.Round(share));
            }
            return amount;
        }

        // Once a tick: resolve falling out of a fight, the stance, the oath, 회오리's beats, 철갑, the banner, the aftershocks.
        void UpdateKnight()
        {
            foreach (var player in _players)
            {
                var state = player.Knight;
                if (!IsKnight(player))
                {
                    if (state.BlockTicks > 0 || state.OathTicks > 0 || state.Shocks.Count > 0 || state.BannerTicks > 0) state.Clear();
                    continue;
                }
                if (player.IsDead) continue;
                int cap = ResolveCapOf(player);
                if (player.MechanicValue > cap) player.MechanicValue = cap;
                int idle = Ticks(ResolveIdleSeconds);
                if (++state.Idle > idle && player.MechanicValue > 0 && (state.Idle - idle) % Ticks(ResolveFallSeconds) == 0) player.MechanicValue--;
                if (state.HurtGap > 0) state.HurtGap--;
                if (state.BlockTicks > 0)
                {
                    if (state.Holding)
                    {
                        player.Mana = Math.Max(0, player.Mana - HoldManaPerSecond * TickSeconds);
                        if (player.Mana <= 0) EndBlock(player);
                    }
                    if (state.BlockTicks > 0 && --state.BlockTicks == 0) EndBlock(player);
                }
                for (int i = state.Blocked.Count - 1; i >= 0; i--)
                {
                    var block = state.Blocked[i];
                    if (--block.Ticks <= 0) state.Blocked.RemoveAt(i);
                    else state.Blocked[i] = block;
                }
                if (state.ChallengeTicks > 0 && --state.ChallengeTicks == 0) state.ChallengeId = 0;
                if (state.OathTicks > 0 && --state.OathTicks == 0) state.OathAllies.Clear();
                Cyclone(player);
                if (Steadfast(player))
                {
                    if (++state.IronTicks >= Ticks(IroncladSeconds))
                    {
                        state.IronTicks = 0;
                        AddResolve(player, 1);
                    }
                }
                if (state.BannerTicks > 0)
                {
                    if (state.BannerTicks % Ticks(0.5f) == 0) Banner(player);
                    state.BannerTicks--;
                }
                for (int i = state.Shocks.Count - 1; i >= 0; i--)
                {
                    var shock = state.Shocks[i];
                    if (--shock.Ticks > 0) continue;
                    state.Shocks.RemoveAt(i);
                    HitArea(player, shock.Centre, shock.Radius, shock.Damage, shock.Critical, shock.Cause, shock.Tags);
                    _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: shock.Cause - 1, position: shock.Centre));
                }
            }
            if (_roars.Count > 0)
                foreach (var id in _roars.Keys.ToList())
                    if (--_roars[id] <= 0) _roars.Remove(id);
        }

        // 회오리: a beat every CycloneBeatSeconds around the knight as they walk.
        void Cyclone(Player player)
        {
            var state = player.Knight;
            if (state.CycloneTicks <= 0) return;
            if (state.CycloneBeat <= 0)
            {
                state.CycloneBeat = Ticks(CycloneBeatSeconds);
                var skill = state.CycloneSlot >= 0 && state.CycloneSlot < player.Skills.Count ? player.Skills[state.CycloneSlot] : null;
                float radius = skill != null ? player.RadiusOf(skill) : 1.8f;
                HitArea(player, player.Position, radius, state.CycloneDamage, state.CycloneCritical, state.CycloneSlot + 1,
                    skill != null ? player.ContextFor(skill) : SkillTag.Melee, knockback: false);
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: state.CycloneSlot, position: player.Position));
            }
            state.CycloneBeat--;
            state.CycloneTicks--;
        }

        static void ClearKnight(Player player) => player.Knight.Clear();
    }
}
