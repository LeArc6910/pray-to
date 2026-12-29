using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // 전격술사 (Docs/ClassW1/electromancer.md): lightning that jumps from one monster to the next, harder each jump,
    // paralysing now and then; 전하 gathered by each jump that makes the next lightning skill jump twice more; 감전 on
    // what the lightning struck, which turns an ally's blow into a jump. Its skills' own rules and forks are here too.
    // Shocks, paralysis and the storms are the host's alone: the client sees them through Hit, Chained and Burst events.
    public sealed partial class World
    {
        // 뇌신 강림: the player moves this much faster while it lasts.
        public const float ThunderGodSpeed = 0.3f;
        public const float ShockSeconds = 3f;
        public const float ParalyzeSeconds = 0.4f;
        // The same monster is paralysed once in this long at most (a sure paralysis still takes, and starts it again).
        public const float ParalyzeGuardSeconds = 3f;
        // A jump paralyses with this chance, and this much more for each jump before it.
        public const float ParalyzeChance = 0.10f;
        public const float ParalyzeStep = 0.05f;
        // Each jump strikes this much harder than the one before it.
        public const float JumpGrowth = 0.1f;
        // The class's passive: its lightning jumps this much farther.
        public const float ChainReachMore = 1f;
        // A full 전하 is spent on the next lightning skill; its jumps stay two more for this long.
        public const float ChargedSeconds = 3f;
        public const int ChargedJumps = 2;
        // An ally's blow on a shocked monster jumps on to one other for this share.
        public const float ShockJumpShare = 0.2f;
        // A basic attack's lightning (전하's buff grants it) jumps once for this share.
        public const float BasicJumpShare = 0.3f;
        public const int BasicJumps = 1;
        // 정전기장: a struck monster in it is paralysed with this chance.
        public const float StaticFieldParalyze = 0.15f;
        // 과부하: each shocked or paralysed monster bursts this far around it.
        public const float OverloadReach = 2f;
        // 번개 구: strikes around it this often, for this share of its damage each, and bursts for that share at the end.
        public const float OrbBeat = 0.4f;
        public const float OrbTickShare = 50f / 400f;
        public const float OrbBurstShare = 150f / 400f;
        // 낙뢰: the bolts fall this far apart in time.
        public const float ThunderfallGap = 0.3f;
        // 폭풍 구름 finds its monster this far from its player, and lets a bolt fall this often.
        public const float StormCloudReach = 4f;
        public const float StormCloudGap = 1f;
        // 뇌신 강림 strikes this many times over its duration (0.25 s apart for 8 s), and its lightning jumps this often.
        public const int ThunderGodBeats = 32;
        public const int ThunderGodJumps = 3;
        // 천둥 폭풍: this many bolts over its duration (0.1 s apart for 5 s).
        public const int ThunderStormBeats = 50;
        // 피뢰침: one bolt this often; 끌어오는 침 strikes around it this often; 폭풍의 눈 too.
        public const float RodGap = 1f;
        public const float DrawGap = 0.5f;
        public const float EyeGap = 0.5f;
        public const float TrailGap = 0.5f;
        // 번개 걸음: a rolling player shocks what is this near.
        public const float WalkReach = 1.2f;

        enum StormKind { Rod, Area, Bolts, Cloud, ThunderGod, ThunderStorm }

        // Lightning that stays a while: a rod, a cloud, a field of bolts, the ground 남는 전하 leaves.
        sealed class Storm
        {
            public int OwnerId;
            public int Cause;
            public SkillDefinition Skill;
            public StormKind Kind;
            public Vec2 Centre;
            public bool Follow;
            public float Damage;
            public bool Critical;
            public SkillTag Tags;
            public float Radius;
            // Where the bolts fall around the centre (Bolts, ThunderStorm).
            public float Spread;
            public int BeatIn;
            public int Spacing;
            public int BeatsLeft;
            // Goes with this one (끌어오는 침 with its rod).
            public Storm Tied;
        }

        // 연쇄 과부하: a monster the burst shocked bursts again a moment later.
        sealed class Aftershock
        {
            public int OwnerId;
            public int EnemyId;
            public Vec2 At;
            public float Damage;
            public bool Critical;
            public int Cause;
            public SkillTag Tags;
            public int TicksLeft;
        }

        readonly List<Storm> _storms = new List<Storm>();
        readonly List<Aftershock> _aftershocks = new List<Aftershock>();

        public int StormCount => _storms.Count;

        static bool IsElectromancer(Player player) => player?.Mechanic?.Id == ClassMechanics.Charge;
        bool ElectromancerAbout => _players.Any(IsElectromancer);

        // A share of the weapon's damage for the skill, as RollSkill without the skill's own damage.
        float WeaponShare(Player player, SkillDefinition skill, float percent, out bool critical)
        {
            var stats = player.Stats.ForSkill(skill);
            var context = player.ContextFor(skill);
            critical = _random.Chance(stats.CritChanceFor(context) / 100f);
            return stats.SkillDamageFor(context) * percent / 100f * SkillRules.DamageScale(player.PowerOf(skill)) * SkillSupports.DamageFactor(skill, player.SupportsOf(skill))
                * (critical ? stats.CritDamageFor(context) / 100f : 1f);
        }

        static void AddCharge(Player player, int amount)
        {
            if (!IsElectromancer(player) || amount <= 0) return;
            player.MechanicValue = Math.Min(ClassMechanics.MaxCharge, player.MechanicValue + amount);
            player.MechanicIdle = 0;
        }

        // A sure paralysis (천둥 충격, 전류 사슬): it takes even inside the guard, and starts the guard again.
        static void Paralyze(Enemy enemy, int ticks)
        {
            if (enemy.IsDead || ticks <= 0) return;
            var afflictions = enemy.Afflictions;
            afflictions.ParalyzedTicks = Math.Max(afflictions.ParalyzedTicks, ticks);
            afflictions.ParalyzeGuard = Ticks(ParalyzeGuardSeconds);
        }

        // A chance of paralysis, more with 천둥의 사슬; never twice in the guard's time.
        bool TryParalyze(Player player, Enemy enemy, float chance)
        {
            if (enemy.IsDead || enemy.Afflictions.ParalyzeGuard > 0 || enemy.Definition.Resist(SkillTag.Lightning) >= Immune) return false;
            float more = player.Stats.Effects.ParalyzeMore;
            if (!_random.Chance(chance * (1 + more / 100f))) return false;
            Paralyze(enemy, Ticks(ParalyzeSeconds));
            return true;
        }

        static void Shock(Afflictions afflictions) => afflictions.ShockTicks = Math.Max(afflictions.ShockTicks, Ticks(ShockSeconds));

        // The electromancer's lightning jumps one after another: from what it hit to the nearest monster not yet struck,
        // then on from there, each jump harder, each with a chance to paralyse and a 전하 for its player.
        void ElectroChain(Player player, int fromId, Vec2 from, float damage, bool critical, SkillTag tags, int cause)
        {
            int jumps = ChainTargets;
            float share = ChainShare;
            var skill = SkillOfCause(player, cause);
            if (cause == 0)
            {
                jumps = BasicJumps;
                share = BasicJumpShare;
            }
            else if (skill != null)
            {
                if (player.Forked(skill, SkillForkRules.HeavyBolt)) jumps = 0;
                else if (player.Forked(skill, SkillForkRules.LongChain))
                {
                    jumps = SkillForkRules.LongChainJumps;
                    share = SkillForkRules.LongChainShare;
                }
                else if (skill.Rule == SkillRuleNames.ThunderGod) jumps = ThunderGodJumps;
            }
            if (jumps > 0 && player.ChargedTicks > 0 && player.ChargedCause == cause) jumps += ChargedJumps;
            var struck = new HashSet<int> { fromId };
            int lastId = fromId;
            var at = from;
            float reach = ChainRange + ChainReachMore;
            for (int i = 0; i < jumps; i++)
            {
                Enemy next = null;
                float nearest = float.MaxValue;
                foreach (var enemy in _enemies)
                {
                    if (enemy.IsDead || enemy.Away || struck.Contains(enemy.Id)) continue;
                    float distance = Vec2.Distance(enemy.Position, at);
                    if (distance > reach + enemy.Definition.Radius || distance >= nearest) continue;
                    nearest = distance;
                    next = enemy;
                }
                if (next == null) break;
                struck.Add(next.Id);
                _events.Add(new SimEvent(SimEventType.Chained, lastId, next.Id));
                HitEnemy(player, next, damage * share * (1 + JumpGrowth * i), critical, at, tags, cause, knockback: false, chained: true);
                TryParalyze(player, next, ParalyzeChance + ParalyzeStep * i);
                AddCharge(player, 1);
                lastId = next.Id;
                at = next.Position;
            }
        }

        // After a blow landed on a monster (HitEnemy): the electromancer's lightning shocks it; an ally's blow on a
        // shocked monster jumps on; 정전기장 shocks and paralyses what is struck in it; 굵은 번개 may paralyse.
        void Electrify(Player player, Enemy enemy, float damage, bool critical, SkillTag tags, int cause, bool chained)
        {
            if (!ElectromancerAbout) return;
            var afflictions = enemy.Afflictions;
            bool wasShocked = afflictions.Shocked;
            bool lightning = (tags & SkillTag.Lightning) != 0;
            if (IsElectromancer(player) && lightning && !enemy.IsDead) Shock(afflictions);
            if (!lightning && !chained && wasShocked) JumpOnce(player, enemy, damage * ShockJumpShare, critical, cause);
            if (enemy.IsDead) return;
            foreach (var owner in _players)
            {
                var field = StaticFieldOf(owner);
                if (field == null || Vec2.Distance(owner.Position, enemy.Position) > owner.RadiusOf(field) + enemy.Definition.Radius) continue;
                Shock(afflictions);
                if (owner.Forked(field, SkillForkRules.Backflow))
                {
                    if (!chained) JumpOnce(player, enemy, damage * SkillForkRules.BackflowShare, critical, cause);
                }
                else TryParalyze(owner, enemy, StaticFieldParalyze);
            }
            if (!chained && IsElectromancer(player) && lightning)
            {
                var skill = SkillOfCause(player, cause);
                if (skill != null && player.Forked(skill, SkillForkRules.HeavyBolt)) TryParalyze(player, enemy, SkillForkRules.HeavyBoltParalyze);
            }
        }

        // A boss is shocked too, but never paralysed: by the same chance its next wind-up is put off BossHoldSeconds
        // instead, no more than once in World.BossHoldGuardSeconds (Docs/ClassW1/electromancer.md, R4 뒤 구현).
        public const float BossHoldSeconds = 0.2f;
        public const float ChainBindBossSeconds = 0.3f;

        void ElectrifyBoss(Player player, Boss boss, SkillTag tags)
        {
            if (!IsElectromancer(player) || (tags & SkillTag.Lightning) == 0 || boss.IsDead) return;
            Shock(boss.Afflictions);
            if (boss.Afflictions.HoldGuard > 0 || boss.Invulnerable) return;
            float more = player.Stats.Effects.ParalyzeMore;
            if (_random.Chance(ParalyzeChance * (1 + more / 100f))) HoldBoss(boss, BossHoldSeconds);
        }

        // Lightning from what was struck to the one nearest monster in reach.
        void JumpOnce(Player player, Enemy from, float damage, bool critical, int cause)
        {
            if (damage <= 0) return;
            Enemy next = null;
            float nearest = float.MaxValue;
            foreach (var enemy in _enemies)
            {
                if (enemy.IsDead || enemy.Away || enemy.Id == from.Id) continue;
                float distance = Vec2.Distance(enemy.Position, from.Position);
                if (distance > ChainRange + enemy.Definition.Radius || distance >= nearest) continue;
                nearest = distance;
                next = enemy;
            }
            if (next == null) return;
            _events.Add(new SimEvent(SimEventType.Chained, from.Id, next.Id));
            HitEnemy(player, next, damage, critical, from.Position, SkillTag.Lightning, cause, knockback: false, chained: true);
        }

        static SkillDefinition StaticFieldOf(Player player)
        {
            if (player.IsDead) return null;
            for (int slot = 0; slot < player.Skills.Count; slot++)
                if (player.HasBuff(slot) && player.Skills[slot].Rule == SkillRuleNames.StaticField) return player.Skills[slot];
            return null;
        }

        static SkillDefinition BuffForked(Player player, string fork)
        {
            for (int slot = 0; slot < player.Skills.Count; slot++)
                if (player.HasBuff(slot) && player.Forked(player.Skills[slot], fork)) return player.Skills[slot];
            return null;
        }

        // A full 전하 goes into the lightning skill just used: its jumps are two more for a moment.
        static void SpendCharge(Player player, SkillDefinition skill, int slot)
        {
            if (!IsElectromancer(player) || player.MechanicValue < ClassMechanics.MaxCharge) return;
            if ((skill.Tags & SkillTag.Lightning) == 0 || skill.Damage <= 0) return;
            if (player.Forked(skill, SkillForkRules.StoredCharge)) return;
            player.MechanicValue = 0;
            player.ChargedCause = slot + 1;
            player.ChargedTicks = Ticks(ChargedSeconds);
        }

        // A basic attack's swing while 충전 완드 runs: every few gather a 전하.
        static void ChargeSwing(Player player)
        {
            if (!IsElectromancer(player) || BuffForked(player, SkillForkRules.ChargeWand) == null) return;
            if (++player.WandSwings % SkillForkRules.WandSwings == 0) AddCharge(player, 1);
        }

        // The electromancer's own novas; false for one that is not.
        bool ElectroNova(Player player, SkillDefinition skill, float damage, bool critical, int cause, Vec2 aim)
        {
            if (skill.Rule == SkillRuleNames.Overload)
            {
                Overload(player, skill, damage, critical, cause);
                return true;
            }
            if (skill.Rule == SkillRuleNames.ChainBind)
            {
                ChainBind(player, skill, damage, critical, cause, aim);
                return true;
            }
            var tags = player.ContextFor(skill);
            float radius = player.RadiusOf(skill);
            if (player.Forked(skill, SkillForkRules.ThreeBolts))
            {
                for (int i = 0; i < 3; i++)
                {
                    var at = player.Position + RandomIn(radius);
                    _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: cause - 1, position: at));
                    HitArea(player, at, SkillForkRules.ThreeBoltsReach, damage * SkillForkRules.ThreeBoltsShare, critical, cause, tags);
                }
                return true;
            }
            if (player.Forked(skill, SkillForkRules.ThunderShock))
            {
                HitArea(player, player.Position, radius, damage, critical, cause, tags);
                foreach (var enemy in _enemies)
                    if (!enemy.IsDead && !enemy.Away && Vec2.Distance(enemy.Position, player.Position) <= radius + enemy.Definition.Radius)
                        Paralyze(enemy, Ticks(SkillForkRules.ThunderShockSeconds));
                return true;
            }
            return false;
        }

        // A point evenly inside a circle of this radius about the origin.
        Vec2 RandomIn(float radius)
        {
            float angle = _random.NextFloat() * MathF.PI * 2;
            float distance = MathF.Sqrt(_random.NextFloat()) * radius;
            return new Vec2(MathF.Cos(angle), MathF.Sin(angle)) * distance;
        }

        // 과부하: every shocked or paralysed monster near bursts around it.
        void Overload(Player player, SkillDefinition skill, float damage, bool critical, int cause)
        {
            float radius = player.RadiusOf(skill);
            var tags = player.ContextFor(skill);
            if (player.Forked(skill, SkillForkRules.StoredCharge) && IsElectromancer(player))
            {
                damage *= 1 + SkillForkRules.StoredChargeShare * player.MechanicValue;
                player.MechanicValue = 0;
            }
            var points = new List<Vec2>();
            var bursting = new HashSet<int>();
            foreach (var enemy in _enemies)
            {
                if (enemy.IsDead || enemy.Away || Vec2.Distance(enemy.Position, player.Position) > radius + enemy.Definition.Radius) continue;
                if (!enemy.Afflictions.Shocked && !enemy.Afflictions.Paralyzed) continue;
                points.Add(enemy.Position);
                bursting.Add(enemy.Id);
            }
            foreach (var boss in _bosses)
                if (!boss.IsDead && boss.Afflictions.Shocked && Vec2.Distance(boss.Meet(player.Position), player.Position) <= radius + boss.Definition.Radius)
                    points.Add(boss.Position);
            var shockedBefore = new HashSet<int>(_enemies.Where(e => e.Afflictions.Shocked).Select(e => e.Id));
            foreach (var at in points)
            {
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: cause - 1, position: at));
                HitArea(player, at, OverloadReach, damage, critical, cause, tags);
            }
            if (!player.Forked(skill, SkillForkRules.ChainOverload)) return;
            foreach (var enemy in _enemies)
            {
                if (enemy.IsDead || !enemy.Afflictions.Shocked || shockedBefore.Contains(enemy.Id) || bursting.Contains(enemy.Id)) continue;
                _aftershocks.Add(new Aftershock
                {
                    OwnerId = player.Id,
                    EnemyId = enemy.Id,
                    At = enemy.Position,
                    Damage = damage * 0.5f,
                    Critical = critical,
                    Cause = cause,
                    Tags = tags,
                    TicksLeft = Ticks(SkillForkRules.OverloadAgainSeconds),
                });
            }
        }

        // 전류 사슬: the monster nearest the aim and the four nearest it, each struck and surely paralysed.
        void ChainBind(Player player, SkillDefinition skill, float damage, bool critical, int cause, Vec2 aim)
        {
            float radius = player.RadiusOf(skill);
            var centre = player.Position + AimWithin(player, skill, aim);
            // A boss in it is not bound: its next wind-up is put off a moment (World.BossControl.cs).
            foreach (var boss in BossesNear(centre, radius))
            {
                _events.Add(new SimEvent(SimEventType.Chained, player.Id, boss.Id));
                HoldBoss(boss, ChainBindBossSeconds);
            }
            var first = _enemies.Where(e => !e.IsDead && !e.Away && Vec2.Distance(e.Position, centre) <= radius + e.Definition.Radius)
                .OrderBy(e => Vec2.Distance(e.Position, centre)).FirstOrDefault();
            if (first == null) return;
            var bound = new List<Enemy> { first };
            bound.AddRange(_enemies.Where(e => e != first && !e.IsDead && !e.Away && Vec2.Distance(e.Position, first.Position) <= radius + e.Definition.Radius)
                .OrderBy(e => Vec2.Distance(e.Position, first.Position)).Take(4));
            var tags = player.ContextFor(skill);
            int ticks = player.DurationFor(skill) + (player.Forked(skill, SkillForkRules.LongBind) ? Ticks(SkillForkRules.LongBindSeconds) : 0);
            var middle = first.Position;
            foreach (var enemy in bound)
            {
                _events.Add(new SimEvent(SimEventType.Chained, enemy == first ? player.Id : first.Id, enemy.Id));
                if (damage > 0) HitEnemy(player, enemy, damage, critical, middle, tags, cause, knockback: false);
                Paralyze(enemy, ticks);
            }
            if (player.Forked(skill, SkillForkRules.PullChain)) Pull(middle, radius);
        }

        // Where an aimed skill lands from its player: the aim up to its range, or ahead when there is none.
        static Vec2 AimWithin(Player player, SkillDefinition skill, Vec2 aim)
        {
            Vec2 offset = aim.IsFinite && aim.Length > 1f ? aim : player.Facing * skill.Range * ZoneNearShare;
            if (offset.Length > skill.Range) offset = offset.Normalized * skill.Range;
            return offset;
        }

        // 번개 구: slow orbs that strike around them as they go and burst at the end.
        void LaunchOrbs(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            float damage = RollSkill(player, skill, out bool critical);
            int count = player.CountOf(skill);
            bool still = player.Forked(skill, SkillForkRules.StillOrb);
            var ahead = aim.IsFinite && aim.Length > 1f ? aim.Normalized : player.Facing;
            float stopAt = still ? Math.Min(skill.Range, aim.IsFinite && aim.Length > 1f ? aim.Length : skill.Range) : 0;
            for (int i = 0; i < count; i++)
            {
                float degrees = (i - (count - 1) / 2f) * VolleySpread;
                var direction = Rotate(ahead, degrees * MathF.PI / 180f);
                _projectiles.Add(new Projectile(
                    _nextId++,
                    player.Id,
                    slot,
                    player.Position + direction * PlayerRadius,
                    direction * skill.Speed,
                    SkillProjectileRadius,
                    damage,
                    Ticks(skill.Range / skill.Speed) + (still ? Ticks(SkillForkRules.StillOrbSeconds) : 0),
                    friendly: true,
                    tags: player.ContextFor(skill),
                    skill: skill,
                    critical: critical)
                {
                    Beat = Ticks(OrbBeat),
                    StopIn = still ? Ticks(stopAt / skill.Speed) : 0,
                });
            }
        }

        // An orb flies through everything, striking around it every beat, and bursts where it ends.
        bool FlyOrb(Projectile projectile, bool ended)
        {
            var owner = FindPlayer(projectile.Source);
            if (owner == null) return true;
            var skill = projectile.Skill;
            float radius = owner.RadiusOf(skill);
            if (projectile.StopIn > 0 && --projectile.StopIn == 0)
            {
                projectile.Velocity = new Vec2(0, 0);
                projectile.RemainingTicks = Ticks(SkillForkRules.StillOrbSeconds);
                ended = false;
            }
            if (--projectile.Beat <= 0)
            {
                projectile.Beat = Ticks(OrbBeat);
                HitArea(owner, projectile.Position, radius, projectile.Damage * OrbTickShare, projectile.Critical, projectile.Cause + 1, projectile.Tags);
            }
            if (!ended) return false;
            _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: projectile.Cause, position: projectile.Position));
            HitArea(owner, projectile.Position, radius, projectile.Damage * OrbBurstShare, projectile.Critical, projectile.Cause + 1, projectile.Tags);
            return true;
        }

        // 번개 도약: the player is gone from one place and stands at the other, lightning bursting at both.
        void Blink(Player player, SkillDefinition skill, int slot)
        {
            var start = player.Position;
            var doors = DoorsFor(player);
            for (float gone = 0; gone < skill.Range; gone += DashStep)
            {
                var next = Collision.Move(Map, player.Position, PlayerRadius, player.Facing * Math.Min(DashStep, skill.Range - gone), passable: doors);
                if (Vec2.Distance(next, player.Position) < 1e-4f) break;
                player.Position = next;
            }
            if (Vec2.Distance(start, player.Position) > 1e-4f) player.Corrections++;
            float damage = RollSkill(player, skill, out bool critical);
            float radius = player.RadiusOf(skill);
            var tags = player.ContextFor(skill);
            foreach (var at in new[] { start, player.Position })
            {
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: at));
                HitArea(player, at, radius, damage, critical, slot + 1, tags);
            }
            if (player.Forked(skill, SkillForkRules.StaticTrail))
            {
                int beats = Math.Max(1, (int)Math.Round(SkillForkRules.StaticTrailSeconds / TrailGap));
                _storms.Add(new Storm
                {
                    OwnerId = player.Id,
                    Cause = slot + 1,
                    Skill = skill,
                    Kind = StormKind.Area,
                    Centre = start,
                    Damage = WeaponShare(player, skill, SkillForkRules.TrailShare, out bool trailCritical),
                    Critical = trailCritical,
                    Tags = tags,
                    Radius = radius,
                    BeatIn = Ticks(TrailGap),
                    Spacing = Ticks(TrailGap),
                    BeatsLeft = beats,
                });
            }
            if (player.Forked(skill, SkillForkRules.DoubleBlink) && slot < player.Skills.Count)
            {
                if (player.BlinkAgainTicks > 0)
                {
                    // The second: the wait UseSkill started stands.
                    player.BlinkAgainTicks = 0;
                    player.BlinkSlot = -1;
                }
                else
                {
                    player.ClearCooldown(skill);
                    player.BlinkAgainTicks = Ticks(SkillForkRules.BlinkAgainSeconds);
                    player.BlinkSlot = slot;
                }
            }
        }

        // The electromancer's grounds (PlaceZone): false for a skill that is not one.
        bool PlaceStorm(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            var rule = skill.Rule;
            if (rule != SkillRuleNames.Rod && rule != SkillRuleNames.Thunderfall && rule != SkillRuleNames.ThunderGod && rule != SkillRuleNames.ThunderStorm)
                return false;
            float damage = RollSkill(player, skill, out bool critical);
            var tags = player.ContextFor(skill);
            float radius = player.RadiusOf(skill);
            int duration = player.DurationFor(skill);
            var centre = player.Position + AimWithin(player, skill, aim);
            var storm = new Storm
            {
                OwnerId = player.Id,
                Cause = slot + 1,
                Skill = skill,
                Centre = centre,
                Critical = critical,
                Tags = tags,
                Radius = radius,
            };
            if (rule == SkillRuleNames.Rod)
            {
                int beats = Math.Max(1, (int)Math.Round(skill.Duration / RodGap));
                var rods = _storms.Where(s => s.OwnerId == player.Id && s.Kind == StormKind.Rod && s.Skill == skill).ToList();
                int keep = player.Forked(skill, SkillForkRules.TwoRods) ? 1 : 0;
                for (int i = 0; i < rods.Count - keep; i++) RemoveStorm(rods[i]);
                storm.Kind = StormKind.Rod;
                storm.Damage = damage / beats;
                storm.Spacing = Ticks(RodGap);
                storm.BeatIn = storm.Spacing;
                storm.BeatsLeft = beats;
                _storms.Add(storm);
                if (player.Forked(skill, SkillForkRules.DrawingRod))
                {
                    _storms.Add(new Storm
                    {
                        OwnerId = player.Id,
                        Cause = slot + 1,
                        Skill = skill,
                        Kind = StormKind.Area,
                        Centre = centre,
                        Damage = WeaponShare(player, skill, SkillForkRules.RodDrawShare, out bool drawCritical),
                        Critical = drawCritical,
                        Tags = tags,
                        Radius = radius,
                        Spacing = Ticks(DrawGap),
                        BeatIn = Ticks(DrawGap),
                        BeatsLeft = Math.Max(1, (int)Math.Round(skill.Duration / DrawGap)),
                        Tied = storm,
                    });
                }
                return true;
            }
            if (rule == SkillRuleNames.Thunderfall)
            {
                if (player.Forked(skill, SkillForkRules.StormCloud))
                {
                    storm.Kind = StormKind.Cloud;
                    storm.Follow = true;
                    storm.Centre = player.Position;
                    storm.Spacing = Ticks(StormCloudGap);
                    storm.BeatsLeft = Math.Max(1, (int)Math.Round(SkillForkRules.StormCloudSeconds / StormCloudGap));
                }
                else
                {
                    storm.Kind = StormKind.Bolts;
                    storm.Spacing = Ticks(ThunderfallGap);
                    storm.BeatsLeft = player.CountOf(skill);
                    bool gathered = player.Forked(skill, SkillForkRules.Gathered);
                    if (gathered) storm.Radius = SkillForkRules.GatheredRadius;
                    storm.Spread = gathered ? 0 : Math.Max(0, skill.Area - radius);
                }
                storm.Damage = damage;
                storm.BeatIn = storm.Kind == StormKind.Cloud ? storm.Spacing : 1;
                _storms.Add(storm);
                return true;
            }
            if (rule == SkillRuleNames.ThunderGod)
            {
                storm.Kind = StormKind.ThunderGod;
                storm.Follow = true;
                storm.Centre = player.Position;
                storm.BeatsLeft = ThunderGodBeats;
                storm.Spacing = Math.Max(1, duration / ThunderGodBeats);
                storm.BeatIn = storm.Spacing;
                storm.Damage = damage / ThunderGodBeats;
                player.ThunderGodTicks = storm.Spacing * ThunderGodBeats;
                _storms.Add(storm);
                return true;
            }
            storm.Kind = StormKind.ThunderStorm;
            storm.BeatsLeft = ThunderStormBeats;
            storm.Spacing = Math.Max(1, duration / ThunderStormBeats);
            storm.BeatIn = 1;
            storm.Damage = damage / ThunderStormBeats;
            storm.Spread = skill.Area;
            _storms.Add(storm);
            return true;
        }

        void RemoveStorm(Storm storm)
        {
            _storms.Remove(storm);
            _storms.RemoveAll(s => s.Tied == storm);
        }

        // Every tick: the electromancer's timers, 폭풍의 눈, 번개 걸음, the storms and 연쇄 과부하's second bursts.
        void UpdateElectromancy()
        {
            foreach (var player in _players)
            {
                if (player.ChargedTicks > 0 && --player.ChargedTicks == 0) player.ChargedCause = 0;
                if (player.ThunderGodTicks > 0) player.ThunderGodTicks--;
                if (player.BlinkAgainTicks > 0 && --player.BlinkAgainTicks == 0)
                {
                    if (player.BlinkSlot >= 0 && player.BlinkSlot < player.Skills.Count) player.StartCooldown(player.BlinkSlot);
                    player.BlinkSlot = -1;
                }
                if (player.IsDead || !IsElectromancer(player)) continue;
                var eye = BuffForked(player, SkillForkRules.StormEye);
                if (eye != null && ++player.EyeBeat >= Ticks(EyeGap))
                {
                    player.EyeBeat = 0;
                    float damage = WeaponShare(player, eye, SkillForkRules.StormEyeShare, out bool critical);
                    HitArea(player, player.Position, SkillForkRules.StormEyeReach, damage, critical, SlotOf(player, eye) + 1, player.ContextFor(eye));
                }
                if (player.Rolling && BuffForked(player, SkillForkRules.LightningWalk) != null)
                    foreach (var enemy in _enemies)
                        if (!enemy.IsDead && !enemy.Away && Vec2.Distance(enemy.Position, player.Position) <= WalkReach + enemy.Definition.Radius) Shock(enemy.Afflictions);
            }
            for (int i = _storms.Count - 1; i >= 0; i--)
            {
                if (i >= _storms.Count) continue;
                var storm = _storms[i];
                var owner = FindPlayer(storm.OwnerId);
                if (owner == null || owner.IsDead)
                {
                    RemoveStorm(storm);
                    continue;
                }
                if (storm.Follow) storm.Centre = owner.Position;
                if (--storm.BeatIn > 0) continue;
                storm.BeatIn = storm.Spacing;
                StormBeat(owner, storm);
                if (--storm.BeatsLeft <= 0) RemoveStorm(storm);
            }
            for (int i = _aftershocks.Count - 1; i >= 0; i--)
            {
                var after = _aftershocks[i];
                if (--after.TicksLeft > 0) continue;
                _aftershocks.RemoveAt(i);
                var owner = FindPlayer(after.OwnerId);
                if (owner == null || owner.IsDead) continue;
                var enemy = FindEnemy(after.EnemyId);
                var at = enemy != null && !enemy.IsDead ? enemy.Position : after.At;
                _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: after.Cause - 1, position: at));
                HitArea(owner, at, OverloadReach, after.Damage, after.Critical, after.Cause, after.Tags);
            }
        }

        static int SlotOf(Player player, SkillDefinition skill)
        {
            for (int slot = 0; slot < player.Skills.Count; slot++)
                if (player.Skills[slot] == skill) return slot;
            return 0;
        }

        void StormBeat(Player owner, Storm storm)
        {
            switch (storm.Kind)
            {
                case StormKind.Rod:
                {
                    // One bolt on a monster near it, two when any there is shocked.
                    var near = _enemies.Where(e => !e.IsDead && !e.Away && Vec2.Distance(e.Position, storm.Centre) <= storm.Radius + e.Definition.Radius).ToList();
                    int bolts = near.Any(e => e.Afflictions.Shocked) ? 2 : 1;
                    for (int b = 0; b < bolts && near.Count > 0; b++)
                    {
                        var target = near[_random.Next(near.Count)];
                        near.Remove(target);
                        _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: storm.Cause - 1, position: target.Position));
                        HitEnemy(owner, target, storm.Damage, storm.Critical, storm.Centre, storm.Tags, storm.Cause, knockback: false);
                    }
                    break;
                }
                case StormKind.Cloud:
                {
                    var target = _enemies.Where(e => !e.IsDead && !e.Away && Vec2.Distance(e.Position, storm.Centre) <= StormCloudReach + e.Definition.Radius)
                        .OrderBy(e => Vec2.Distance(e.Position, storm.Centre)).FirstOrDefault();
                    if (target == null) break;
                    _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: storm.Cause - 1, position: target.Position));
                    HitArea(owner, target.Position, storm.Radius, storm.Damage, storm.Critical, storm.Cause, storm.Tags);
                    break;
                }
                case StormKind.Bolts:
                case StormKind.ThunderStorm:
                {
                    var at = storm.Centre + (storm.Spread > 0 ? RandomIn(storm.Spread) : new Vec2(0, 0));
                    _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: storm.Cause - 1, position: at));
                    HitArea(owner, at, storm.Radius, storm.Damage, storm.Critical, storm.Cause, storm.Tags);
                    break;
                }
                default:
                    if (storm.Kind == StormKind.ThunderGod || storm.BeatsLeft % 2 == 0)
                        _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: storm.Cause - 1, position: storm.Centre));
                    HitArea(owner, storm.Centre, storm.Radius, storm.Damage, storm.Critical, storm.Cause, storm.Tags);
                    break;
            }
        }
    }
}
