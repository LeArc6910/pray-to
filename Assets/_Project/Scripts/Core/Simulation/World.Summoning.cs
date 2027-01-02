using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // Summons (Minion) and the summoner's rules (Docs/ClassW1/summoner.md).
    //
    // Each summon moves on its own: it has a velocity it steers, looks for monsters near itself, goes after them and
    // strikes, and with nothing to fight wanders loosely around its leader (its caster, or the ally a guardian keeps).
    // Strayed past the skill's range (+ StrayMargin) it turns back until close again; farther than MinionTeleport it
    // appears beside the leader. Only the host's World moves them; clients get their places in the snapshot and draw
    // them between snapshots. Summons fly over walls.
    public sealed partial class World
    {
        public const float MinionRadius = 0.25f;
        // How far past its edge a summon reaches, and how often an ordinary one strikes.
        const float MinionReach = 0.35f;
        const float MinionAttackSeconds = 0.8f;
        // Where it appears around its player.
        const float MinionWaitDistance = 0.9f;
        // How quickly it turns its velocity toward what it wants (a share a second), where it wanders around its
        // leader, how fast (a share of its speed) and how long it holds a wander spot.
        const float MinionSteer = 9f;
        public const float WanderNear = 0.8f;
        public const float WanderFar = 2.5f;
        const float GuardianWander = 1.2f;
        const float MinionWanderPace = 0.45f;
        const float WanderLeast = 1f;
        const float WanderMost = 2.5f;
        // Farther than this from its leader with nothing to fight, it hurries.
        const float HurryDistance = 4f;
        const float HurryPace = 1.8f;
        // Past the skill's range and this much from its leader it gives up a fight and comes back until within
        // ReturnedDistance; past MinionTeleport it appears beside the leader.
        public const float StrayMargin = 2f;
        public const float ReturnedDistance = 2.5f;
        public const float MinionTeleport = 12f;
        // How close two summons of one player stand before they push apart.
        const float MinionSpacing = 0.7f;

        // The summoner (Docs/ClassW1/summoner.md).
        public const int SpiritCap = 6;
        public const int LegionSpirits = 30;
        public const float LegionBeat = 0.3f;
        const float BeastSeconds = 1f;
        const float PhantomSeconds = 1.5f;
        const float GuardianSeconds = 1f;
        const float KingSeconds = 1f;
        public const float WingReach = 6f;
        public const float KingOpening = 700f / 230f;
        public const float KingOpeningReach = 4f;
        public const float KingStunSeconds = 1f;
        public const float ResonanceAll = 1.2f;
        public const float ResonancePair = 1.08f;
        public const float PackInstinct = 1.2f;
        public const int PackInstinctAt = 3;
        public const float PactShare = 1.4f;
        public const float PactReach = 5f;
        public const float BondShare = 0.02f;
        public const float SpiritWaterSeconds = 3f;
        public const float ThornShare = 50f;
        const float ThornTouch = 0.3f;
        public const float HowlReach = 4f;
        public const float HowlSeconds = 3f;
        // The beast and the ice giant are struck (W1 R4 뒤): health a share of their caster's, and the monsters their
        // blows land on go for them this long.
        public const float StruckHealthShare = 0.6f;
        public const float BeastHoldSeconds = 1.5f;
        // 얼음 거인 (냉기 정령's fork): one giant striking all within IceGiantReach every IceGiantSeconds, drawing them.
        public const float IceGiantReach = 2f;
        public const float IceGiantSeconds = 1.5f;
        public const float IceGiantHoldSeconds = 2f;
        // The least time between a taunted monster's blows on a summon.
        const float TauntStrikeLeast = 0.5f;
        public const float ScatterReach = 1.5f;
        public const float ScatterShare = 100f;
        public const float BlastReach = 1.6f;
        public const float SacrificeFactor = 2f;
        public const float HealingBlastShare = 0.075f;
        public const float SpringReach = 2.5f;
        public const float SpringSeconds = 6f;
        public const float SpringShare = 0.09f;
        public const float SwapChillSeconds = 1f;
        public const float SpiritPathShare = 120f;
        const float SpiritPathWidth = 0.8f;
        public const float GuardSwapShare = 0.225f;
        public const float GuardSwapSeconds = 1.5f;
        public const float GuardTakenFactor = 0.85f;
        public const float InterposeAt = 0.3f;
        public const float WildAttack = 1.4f;
        public const float FrenzyAttack = 1.6f;
        public const float WildMove = 1.3f;
        public const int CommandMost = 6;
        const float CommandRush = 2.5f;
        const float CommandSeconds = 2.5f;
        public const float ExecuteBelow = 0.3f;
        public const float ExecuteFactor = 2f;
        const float WardPick = 3f;

        readonly List<Minion> _minions = new List<Minion>();
        readonly List<Spring> _springs = new List<Spring>();

        public IReadOnlyList<Minion> Minions => _minions;

        // 샘터: ground that heals players in it a while (생명의 샘 ㄱ).
        sealed class Spring
        {
            public int Id;
            public int OwnerId;
            public int Slot;
            public Vec2 Centre;
            public int TicksLeft;
            public int BeatIn;
        }

        // Which branch a summon is of (1 spirits, 2 the beast, 4 the phantom), 0 for none (another class's).
        public static int BranchOf(SkillDefinition skill)
        {
            switch (skill?.Rule)
            {
                case SkillRuleNames.Spirit:
                case SkillRuleNames.Legion:
                    return 1;
                case SkillRuleNames.Beast:
                    return 2;
                case SkillRuleNames.Phantom:
                case SkillRuleNames.PhantomKing:
                    return 4;
                default:
                    return 0;
            }
        }

        // The skill's summons appear around the player (정령 군세: thirty across the half-disc before them). Calling
        // them again sends the old ones of that slot away first.
        void Summon(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            DismissMinions(m => m.OwnerId == player.Id && m.Slot == slot);
            GainLifeExperience(player, LifeSkill.Puppetry, SummonExperience);
            if (skill.Rule == SkillRuleNames.Legion)
            {
                SummonLegion(player, skill, slot);
                return;
            }
            var mark = aim.Length > 1 ? player.Position + aim : player.Position;
            var warded = new List<int>();
            int count = player.CountOf(skill);
            for (int i = 0; i < count; i++)
            {
                var offset = WaitOffset(i, count);
                var minion = new Minion(_nextId++, player.Id, slot, skill, i, player.Position + offset)
                {
                    Facing = player.Facing,
                    TicksLeft = player.DurationFor(skill),
                    Velocity = offset.Normalized * skill.Speed * 0.5f,
                    WanderPoint = player.Position + offset,
                };
                if (skill.Rule == SkillRuleNames.Guardian)
                {
                    minion.WardId = WardFor(player, mark, warded);
                    warded.Add(minion.WardId);
                    var ward = FindPlayer(minion.WardId);
                    if (ward != null) minion.Position = ward.Position + offset;
                }
                if (DrawsMonsters(player, skill))
                {
                    minion.MaxHealth = player.Stats.MaxHealth * StruckHealthShare * (100 + LifeBonus(player, LifeEffect.MinionHealth)) / 100f * (1 + player.Stats.Effects.SummonHealth / 100f);
                    minion.Health = minion.MaxHealth;
                }
                _minions.Add(minion);
                if (skill.Rule == SkillRuleNames.PhantomKing) OpenKing(player, skill, slot, minion);
                if (skill.Rule == SkillRuleNames.Beast && player.Forked(skill, SkillForkRules.Howl)) Howl(minion);
            }
            CapSpirits(player);
        }

        // Where a summon appears: spread evenly on a ring around its player, the first one behind them on the left.
        static Vec2 WaitOffset(int index, int count)
        {
            float angle = MathF.PI * 0.75f + index * MathF.PI * 2 / Math.Max(1, count);
            return new Vec2(MathF.Cos(angle), MathF.Sin(angle)) * MinionWaitDistance;
        }

        // The player a guardian keeps: the ally nearest the mark (within WardPick of it) not kept already, else the caster.
        int WardFor(Player player, Vec2 mark, List<int> taken)
        {
            var ally = _players
                .Where(p => p != player && !p.IsDead && !taken.Contains(p.Id) && Vec2.Distance(p.Position, mark) <= WardPick)
                .OrderBy(p => Vec2.Distance(p.Position, mark)).ThenBy(p => p.Id).FirstOrDefault();
            if (ally == null && taken.Contains(player.Id))
                ally = _players.Where(p => p != player && !p.IsDead && !taken.Contains(p.Id))
                    .OrderBy(p => Vec2.Distance(p.Position, player.Position)).ThenBy(p => p.Id).FirstOrDefault();
            return ally?.Id ?? player.Id;
        }

        // No more than SpiritCap spirits of a player at once: the oldest go.
        void CapSpirits(Player player)
        {
            var spirits = _minions.Where(m => m.OwnerId == player.Id && m.Skill.Rule == SkillRuleNames.Spirit).OrderBy(m => m.Id).ToList();
            if (spirits.Count <= SpiritCap) return;
            var gone = new HashSet<int>(spirits.Take(spirits.Count - SpiritCap).Select(m => m.Id));
            DismissMinions(m => gone.Contains(m.Id));
        }

        void SummonLegion(Player player, SkillDefinition skill, int slot)
        {
            float reach = player.RadiusOf(skill);
            var facing = player.Facing.LengthSquared > 1e-6f ? player.Facing.Normalized : new Vec2(0, -1);
            for (int i = 0; i < LegionSpirits; i++)
            {
                float angle = (_random.NextFloat() - 0.5f) * MathF.PI;
                float distance = 0.6f + _random.NextFloat() * (reach * 0.5f);
                var direction = Rotate(facing, angle);
                _minions.Add(new Minion(_nextId++, player.Id, slot, skill, i, player.Position + direction * distance)
                {
                    Facing = direction,
                    TicksLeft = player.DurationFor(skill),
                    Velocity = direction * skill.Speed,
                    Anchor = player.Position,
                    AnchorFacing = facing,
                });
            }
        }

        // 환수왕's opening blow: KingOpening times its hit around where it appears, and monsters there stunned a moment.
        void OpenKing(Player player, SkillDefinition skill, int slot, Minion king)
        {
            float damage = RollSkill(player, skill, out bool critical) * KingOpening;
            var at = king.Position;
            HitArea(player, at, KingOpeningReach, damage, critical, slot + 1, MinionTags(player, skill));
            foreach (var enemy in _enemies)
                if (!enemy.IsDead && !enemy.Away && Vec2.Distance(enemy.Position, at) <= KingOpeningReach + enemy.Definition.Radius)
                    enemy.Afflictions.StunTicks = Math.Max(enemy.Afflictions.StunTicks, Ticks(KingStunSeconds));
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: at));
        }

        // The summons monsters go for and strike: the beast, the rogue's shadow clone, and 냉기 정령 forked 얼음 거인.
        static bool DrawsMonsters(Player owner, SkillDefinition skill) =>
            skill.Rule == SkillRuleNames.Beast || skill.Rule == SkillRuleNames.ShadowClone || owner.Forked(skill, SkillForkRules.IceGiant)
            || skill.Rule == SkillRuleNames.RaiseSkeleton || skill.Rule == SkillRuleNames.ArmyOfDead;

        // 울부짖음: monsters near the beast go for it a while (bosses do not heed it).
        void Howl(Minion beast)
        {
            foreach (var enemy in _enemies)
            {
                if (enemy.IsDead || enemy.Away || Vec2.Distance(enemy.Position, beast.Position) > HowlReach + enemy.Definition.Radius) continue;
                Taunt(enemy, beast.Id, Ticks(HowlSeconds));
            }
        }

        // The taunt: the monster goes for byId (a summon, or a player: 기사 도발) for ticks, renewing a shorter one, and does nothing
        // else (World.Taunted). Never a boss: bosses are not Enemy. One afraid heeds nothing.
        internal void Taunt(Enemy enemy, int byId, int ticks)
        {
            if (enemy == null || enemy.IsDead || enemy.Afflictions.Feared) return;
            if (enemy.TauntBy != byId) enemy.TauntStrikeTicks = 0;
            enemy.TauntTicks = enemy.TauntBy == byId ? Math.Max(enemy.TauntTicks, ticks) : ticks;
            enemy.TauntBy = byId;
        }

        // A taunted monster walks to the summon that drew it and, once there, strikes it as often as it would strike
        // a player (its wind-up, then its wind-up and rest); drawn by a player, it goes for them as for anyone it
        // noticed and fights them the usual way. Returns whether a summon holds it (and so moved it here).
        bool Taunted(Enemy enemy)
        {
            if (enemy.TauntTicks <= 0) return false;
            enemy.TauntTicks--;
            var beast = _minions.FirstOrDefault(m => m.Id == enemy.TauntBy);
            var decoy = beast == null ? DecoyOf(enemy.TauntBy) : null;
            if (beast == null && decoy == null)
            {
                var player = FindPlayer(enemy.TauntBy);
                if (player != null && !player.IsDead)
                {
                    enemy.TargetId = player.Id;
                    if (enemy.State == EnemyState.Idle) enemy.State = EnemyState.Chase;
                    return false;
                }
                enemy.TauntTicks = 0;
                return false;
            }
            var definition = enemy.Definition;
            var to = (beast?.Position ?? decoy.At) - enemy.Position;
            if (to.LengthSquared > 1e-6f) enemy.Facing = to.Normalized;
            float gap = to.Length - definition.Radius - MinionRadius;
            int windup = Ticks(definition.Windup);
            if (gap > Math.Max(0.1f, definition.Reach))
            {
                enemy.Position = Collision.Move(Map, enemy.Position, definition.Radius, to.Normalized * Math.Min(gap, enemy.Speed * TickSeconds), monster: true);
                enemy.TauntStrikeTicks = Math.Max(enemy.TauntStrikeTicks, windup);
                return true;
            }
            if (beast?.Struck == false) return true;
            if (enemy.TauntStrikeTicks == 0) enemy.TauntStrikeTicks = windup;
            if (--enemy.TauntStrikeTicks > 0) return true;
            enemy.TauntStrikeTicks = Ticks(Math.Max(definition.Windup + definition.Cooldown, TauntStrikeLeast));
            _events.Add(new SimEvent(SimEventType.Attack, enemy.Id, direction: enemy.Facing));
            if (beast != null) HurtMinion(beast, enemy);
            else HurtDecoy(decoy, enemy);
            return true;
        }

        // Draws a boss to a player for these ticks: its next blows that pick one person pick them (PickTarget).
        internal static void Taunt(Boss boss, int playerId, int ticks)
        {
            if (boss.TauntTicks > ticks && boss.TauntBy != playerId) return;
            boss.TauntTicks = ticks;
            boss.TauntBy = playerId;
        }

        // A monster's blow on a summon: its damage less its caster's armour; spent, the summon goes.
        void HurtMinion(Minion minion, Enemy enemy)
        {
            var owner = FindPlayer(minion.OwnerId);
            float armor = owner?.Stats.Armor ?? 0;
            int amount = DamageBands.Taken(enemy.Damage, armor, enemy.Band);
            minion.Health -= amount;
            _events.Add(new SimEvent(SimEventType.Hit, enemy.Id, minion.Id, amount));
            if (minion.Health <= 0) DismissMinions(m => m.Id == minion.Id);
        }

        // The beast's and the giant's blows draw the monsters they land on for a while.
        void DrawStruck(Minion minion, Vec2 centre, float radius, int ticks)
        {
            foreach (var enemy in _enemies)
                if (!enemy.IsDead && !enemy.Away && Vec2.Distance(enemy.Position, centre) <= radius + enemy.Definition.Radius) Taunt(enemy, minion.Id, ticks);
        }

        void DismissMinions(Predicate<Minion> which)
        {
            foreach (var minion in _minions)
            {
                if (which(minion)) _events.Add(new SimEvent(SimEventType.Died, minion.Id));
            }
            _minions.RemoveAll(which);
        }

        // Summons are gone when their time runs out or their player falls or leaves (흩어지는 무리 bursts as it goes).
        // Then each moves and fights on its own.
        void UpdateMinions()
        {
            foreach (var minion in _minions) minion.TicksLeft--;
            foreach (var minion in _minions)
            {
                if (minion.TicksLeft > 0) continue;
                var owner = FindPlayer(minion.OwnerId);
                if (owner != null && !owner.IsDead && owner.Forked(minion.Skill, SkillForkRules.Scatter)) ScatterBurst(owner, minion);
            }
            DismissMinions(m =>
            {
                var owner = FindPlayer(m.OwnerId);
                return owner == null || owner.IsDead || m.TicksLeft <= 0;
            });
            UpdateSprings();

            foreach (var player in _players) player.SummonBranches = 0;
            foreach (var minion in _minions)
            {
                var owner = FindPlayer(minion.OwnerId);
                owner.SummonBranches |= BranchOf(minion.Skill);
            }
            foreach (var player in _players)
                if (player.Mechanic?.Id == ClassMechanics.SummonBranches) player.MechanicValue = player.SummonBranches;

            foreach (var minion in _minions.ToList())
            {
                if (!_minions.Contains(minion)) continue;
                var owner = FindPlayer(minion.OwnerId);
                if (minion.Skill.Rule == SkillRuleNames.Legion) SweepLegion(minion, owner);
                else MoveMinion(minion, owner);
            }
        }

        // The player a summon stays by: a guardian's ward while they stand, else its caster.
        Player LeaderOf(Minion minion, Player owner)
        {
            if (minion.WardId == 0 || minion.WardId == owner.Id) return owner;
            var ward = FindPlayer(minion.WardId);
            if (ward != null && !ward.IsDead) return ward;
            minion.WardId = owner.Id;
            return owner;
        }

        void MoveMinion(Minion minion, Player owner)
        {
            var skill = minion.Skill;
            var leader = LeaderOf(minion, owner);
            if (minion.AttackCooldown > 0) minion.AttackCooldown--;
            float speed = skill.Speed * MovePace(owner);
            float fromLeader = Vec2.Distance(minion.Position, leader.Position);

            if (fromLeader > MinionTeleport)
            {
                minion.Position = leader.Position + WaitOffset(minion.Index, owner.CountOf(skill));
                minion.Velocity = default;
                minion.Returning = false;
                minion.TargetId = 0;
                minion.OrderTicks = 0;
                minion.WanderTicks = 0;
                return;
            }
            if (!minion.Returning && minion.OrderTicks <= 0 && fromLeader > skill.Range + StrayMargin)
            {
                minion.Returning = true;
                minion.TargetId = 0;
            }
            if (minion.Returning && fromLeader < ReturnedDistance) minion.Returning = false;

            Vec2 want = default;
            Vec2 face = default;
            if (minion.OrderTicks > 0)
            {
                minion.OrderTicks--;
                var (found, at, radius) = Body(minion.OrderTarget, minion.Position);
                if (!found || minion.OrderTicks == 0) minion.OrderTicks = 0;
                else
                {
                    var to = at - minion.Position;
                    face = to;
                    if (to.Length - radius - MinionRadius > MinionReach) want = to.Normalized * speed * CommandRush;
                    else Obey(minion, owner);
                }
            }
            else if (minion.Returning)
            {
                var to = leader.Position - minion.Position;
                want = to.Normalized * speed * HurryPace;
                face = to;
            }
            else
            {
                var (target, at, radius) = MinionTarget(minion, leader);
                minion.TargetId = target;
                if (target != 0)
                {
                    var to = at - minion.Position;
                    face = to;
                    float reach = minion.Skill.Rule == SkillRuleNames.Phantom && owner.Forked(skill, SkillForkRules.Winged) ? WingReach - 1
                        : minion.Skill.Rule == SkillRuleNames.SkeletonMage ? SkeletonMageReach : MinionReach;
                    float gap = to.Length - radius - MinionRadius;
                    if (gap > reach) want = to.Normalized * speed;
                    else if (minion.AttackCooldown == 0) Strike(minion, owner, target, at);
                }
                else want = Wander(minion, leader, fromLeader, speed);
            }
            if (minion.Skill.Rule == SkillRuleNames.Beast && owner.Forked(skill, SkillForkRules.ThornHide)) Thorns(minion, owner);

            // Summons of one player push apart, so they do not stack into one.
            foreach (var other in _minions)
            {
                if (other == minion || other.OwnerId != minion.OwnerId || other.Skill.Rule == SkillRuleNames.Legion) continue;
                var away = minion.Position - other.Position;
                float distance = away.Length;
                if (distance >= MinionSpacing) continue;
                var push = distance > 1e-4f ? away / distance : Rotate(new Vec2(1, 0), minion.Index);
                want += push * (MinionSpacing - distance) / MinionSpacing * skill.Speed;
            }

            float blend = Math.Min(1f, MinionSteer * TickSeconds);
            minion.Velocity += (want - minion.Velocity) * blend;
            // 얼음 거인 walks: walls stop it as they stop a player (the owner's doors open to it). Other summons float.
            if (Walks(minion, owner)) minion.Position = Collision.Move(Map, minion.Position, MinionRadius, minion.Velocity * TickSeconds, passable: DoorsFor(owner));
            else minion.Position += minion.Velocity * TickSeconds;
            if (face.LengthSquared > 1e-6f) minion.Facing = face.Normalized;
            else if (minion.Velocity.LengthSquared > 0.04f) minion.Facing = minion.Velocity.Normalized;
        }

        static bool Walks(Minion minion, Player owner) => owner.Forked(minion.Skill, SkillForkRules.IceGiant);

        // A loose drift around the leader: a spot picked at random near them, held a moment, then another. One left far
        // behind hurries.
        Vec2 Wander(Minion minion, Player leader, float fromLeader, float speed)
        {
            float far = minion.Skill.Rule == SkillRuleNames.Guardian ? GuardianWander : WanderFar;
            if (--minion.WanderTicks <= 0 || Vec2.Distance(minion.WanderPoint, leader.Position) > far + 0.8f)
            {
                float angle = _random.NextFloat() * MathF.PI * 2;
                float distance = Math.Min(WanderNear, far * 0.6f) + _random.NextFloat() * (far - Math.Min(WanderNear, far * 0.6f));
                minion.WanderPoint = leader.Position + new Vec2(MathF.Cos(angle), MathF.Sin(angle)) * distance;
                minion.WanderTicks = Ticks(WanderLeast + _random.NextFloat() * (WanderMost - WanderLeast));
            }
            var to = minion.WanderPoint - minion.Position;
            float length = to.Length;
            if (length < 0.15f) return default;
            float pace = fromLeader > HurryDistance ? HurryPace : MinionWanderPace;
            return to / length * speed * pace * Math.Min(1f, length);
        }

        // The monster or boss the summon goes after: the one it already has while it stays near enough, else the one
        // nearest the summon itself. Only those within the skill's range of its leader and within reach of the summon
        // count; dormant bosses are left alone, so summons never wake one.
        (int id, Vec2 position, float radius) MinionTarget(Minion minion, Player leader)
        {
            float range = minion.Skill.Range;
            bool Near(Vec2 position, float radius) =>
                Vec2.Distance(position, leader.Position) <= range + radius && Vec2.Distance(position, minion.Position) <= range + StrayMargin + radius;
            // 사냥 매 goes for its owner's marks first (World.Ranger.cs).
            var marked = HawkTarget(minion, FindPlayer(minion.OwnerId), Near);
            if (marked != null) return marked.Value;

            (int, Vec2, float) best = (0, default, 0);
            float bestDistance = float.MaxValue;
            foreach (var enemy in _enemies)
            {
                if (enemy.IsDead || enemy.Away || !Near(enemy.Position, enemy.Definition.Radius)) continue;
                if (enemy.Id == minion.TargetId) return (enemy.Id, enemy.Position, enemy.Definition.Radius);
                float distance = Vec2.Distance(enemy.Position, minion.Position) - enemy.Definition.Radius;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = (enemy.Id, enemy.Position, enemy.Definition.Radius);
                }
            }
            foreach (var boss in _bosses)
            {
                if (boss.IsDead || boss.State == BossState.Dormant || !Near(boss.Meet(minion.Position), boss.Definition.Radius)) continue;
                if (boss.Id == minion.TargetId) return (boss.Id, boss.Meet(minion.Position), boss.Definition.Radius);
                float distance = Vec2.Distance(boss.Meet(minion.Position), minion.Position) - boss.Definition.Radius;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = (boss.Id, boss.Meet(minion.Position), boss.Definition.Radius);
                }
            }
            return best;
        }

        // Where a live monster or awake boss of this id stands.
        (bool found, Vec2 position, float radius) Body(int id, Vec2? near = null)
        {
            var enemy = FindEnemy(id);
            if (enemy != null && !enemy.IsDead && !enemy.Away) return (true, enemy.Position, enemy.Definition.Radius);
            var boss = FindBoss(id);
            if (boss != null && !boss.IsDead && boss.State != BossState.Dormant) return (true, near is Vec2 from ? boss.Meet(from) : boss.Position, boss.Definition.Radius);
            return (false, default, 0);
        }

        // How fast summons of the player move and strike (야성: the buff on).
        float MovePace(Player owner) => WildOn(owner) != null ? WildMove : 1f;

        float AttackPace(Player owner)
        {
            var wild = WildOn(owner);
            if (wild == null) return 1f;
            return owner.Forked(wild, SkillForkRules.Frenzy) ? FrenzyAttack : WildAttack;
        }

        SkillDefinition WildOn(Player owner)
        {
            for (int slot = 0; slot < owner.Skills.Count; slot++)
                if (owner.HasBuff(slot) && owner.Skills[slot].Rule == SkillRuleNames.Wild) return owner.Skills[slot];
            return null;
        }

        // A summon's health on the wire (0.139.0, EntityState.State): 0 for one monsters cannot strike, else its share
        // of its most in 255ths, at least 1 while it stands (WorldClient.EntityView.MinionHealth).
        public static byte MinionHealthByte(Minion minion) =>
            !minion.Struck ? (byte)0 : (byte)Math.Clamp((int)MathF.Ceiling(minion.Health / minion.MaxHealth * 255f), 1, 255);

        // How much more a summon's blow deals: the summoner's resonance (all three branches out, or two with 군주의
        // 명령), 무리 본능 with enough out, and an ally's shared 영혼 결속.
        internal float MinionFactor(Player owner)
        {
            float factor = 1f;
            if (owner.Mechanic?.Id == ClassMechanics.SummonBranches)
            {
                int branches = Bits(owner.SummonBranches);
                float pair = owner.Stats.Effects.PairResonance;
                if (branches >= 3) factor *= ResonanceAll;
                else if (branches == 2) factor *= pair > 0 ? 1 + pair / 100f : ResonancePair;
            }
            var wild = WildOn(owner);
            if (wild != null && owner.Forked(wild, SkillForkRules.PackInstinct) && _minions.Count(m => m.OwnerId == owner.Id) >= PackInstinctAt)
                factor *= PackInstinct;
            if (owner.PactTicks > 0) factor *= PactShare;
            factor *= NecromancerMinionFactor(owner);
            return factor * LifeMinionFactor(owner);
        }

        // The puppeteer's minion_damage, for summons and pets.
        internal float LifeMinionFactor(Player owner) => (100 + LifeBonus(owner, LifeEffect.MinionDamage)) / 100f;

        // Puppetry experience for each calling of summons (Docs/LifeSkills.md).
        public const int SummonExperience = 3;

        static int Bits(int value)
        {
            int count = 0;
            for (; value != 0; value &= value - 1) count++;
            return count;
        }

        SkillTag MinionTags(Player owner, SkillDefinition skill) =>
            owner.ContextFor(skill) | (owner.Forked(skill, SkillForkRules.FireSpirits) ? SkillTag.Fire : SkillTag.None)
            | (owner.Forked(skill, SkillForkRules.FrostMage) || owner.Forked(skill, SkillForkRules.FrostSpirits) ? SkillTag.Cold : SkillTag.None);

        // A summon's blow: the skill's share of its player's damage for the skill's tags (and any a buff grants), as
        // the player has it now. The beast and the phantoms strike all around where they hit; the rest one target.
        void Strike(Minion minion, Player owner, int targetId, Vec2 at)
        {
            var skill = minion.Skill;
            float seconds = skill.Rule switch
            {
                SkillRuleNames.Beast => BeastSeconds,
                SkillRuleNames.Phantom => owner.Forked(skill, SkillForkRules.Winged) ? MinionAttackSeconds : PhantomSeconds,
                SkillRuleNames.Guardian => GuardianSeconds,
                SkillRuleNames.PhantomKing => KingSeconds,
                SkillRuleNames.Hawk => HawkSeconds,
                _ => owner.Forked(skill, SkillForkRules.IceGiant) ? IceGiantSeconds : MinionAttackSeconds,
            };
            minion.AttackCooldown = Math.Max(1, Ticks(seconds / AttackPace(owner)));
            _events.Add(new SimEvent(SimEventType.Attack, minion.Id, direction: minion.Facing));
            float damage = RollSkill(owner, skill, out bool critical) * MinionFactor(owner);
            if (owner.Forked(skill, SkillForkRules.BoneWarrior)) damage *= BoneWarrior;
            var tags = MinionTags(owner, skill);
            int cause = minion.Slot + 1;
            bool area = skill.Rule == SkillRuleNames.Beast || skill.Rule == SkillRuleNames.PhantomKing
                || (skill.Rule == SkillRuleNames.Phantom && !owner.Forked(skill, SkillForkRules.Winged));
            if (area)
            {
                var centre = skill.Rule == SkillRuleNames.Phantom ? at : minion.Position;
                HitArea(owner, centre, owner.RadiusOf(skill), damage, critical, cause, tags);
                if (skill.Rule == SkillRuleNames.Beast) DrawStruck(minion, centre, owner.RadiusOf(skill), Ticks(BeastHoldSeconds));
                return;
            }
            if (owner.Forked(skill, SkillForkRules.IceGiant))
            {
                HitArea(owner, minion.Position, IceGiantReach, damage, critical, cause, tags);
                DrawStruck(minion, minion.Position, IceGiantReach, Ticks(IceGiantHoldSeconds));
                return;
            }
            if (skill.Rule == SkillRuleNames.Hawk) damage *= HawkDive(minion, owner, targetId, at);
            HitOne(owner, targetId, damage, critical, minion.Position, tags, cause);
        }

        // One blow on a monster or boss by id; 생명 결속 gives back a share of what it took.
        void HitOne(Player owner, int targetId, float damage, bool critical, Vec2 from, SkillTag tags, int cause)
        {
            var enemy = FindEnemy(targetId);
            if (enemy != null && !enemy.IsDead)
            {
                float before = enemy.Health;
                HitEnemy(owner, enemy, damage, critical, from, tags, cause, knockback: false);
                Bond(owner, before - Math.Max(0, enemy.Health));
                return;
            }
            var boss = FindBoss(targetId);
            if (boss != null && !boss.IsDead)
            {
                float before = boss.Health;
                HitBoss(owner, boss, damage, critical, tags, cause);
                Bond(owner, before - Math.Max(0, boss.Health));
            }
        }

        // 생명 결속: while the pact so forked is on, a share of what summons deal comes back as health.
        void Bond(Player owner, float dealt)
        {
            if (dealt <= 0 || owner.IsDead) return;
            for (int slot = 0; slot < owner.Skills.Count; slot++)
            {
                if (!owner.HasBuff(slot) || !owner.Forked(owner.Skills[slot], SkillForkRules.LifeBond)) continue;
                owner.Health = Math.Min(owner.Stats.MaxHealth, owner.Health + Healed(owner, dealt * BondShare));
                return;
            }
        }

        // A share of the player's weapon hit for the skill, rolled now (the forks' extra blows).
        float ShareOf(Player player, SkillDefinition skill, float share, out bool critical)
        {
            var context = player.ContextFor(skill);
            var stats = player.Stats.ForSkill(skill);
            critical = _random.Chance(stats.CritChanceFor(context) / 100f);
            return stats.SkillDamageFor(context) * share / 100f * SkillRules.DamageScale(player.PowerOf(skill))
                * (critical ? stats.CritDamageFor(context) / 100f : 1f);
        }

        // 가시 가죽: monsters pressed against the beast take a share each second.
        void Thorns(Minion beast, Player owner)
        {
            if (beast.ThornTicks > 0)
            {
                beast.ThornTicks--;
                return;
            }
            beast.ThornTicks = Ticks(1);
            float damage = ShareOf(owner, beast.Skill, ThornShare, out bool critical) * MinionFactor(owner);
            foreach (var enemy in _enemies.ToList())
            {
                if (enemy.IsDead || enemy.Away || Vec2.Distance(enemy.Position, beast.Position) > MinionRadius + enemy.Definition.Radius + ThornTouch) continue;
                HitEnemy(owner, enemy, damage, critical, beast.Position, MinionTags(owner, beast.Skill), beast.Slot + 1, knockback: false);
            }
        }

        // 흩어지는 무리: each spirit bursts around itself as it goes.
        void ScatterBurst(Player owner, Minion minion)
        {
            float damage = ShareOf(owner, minion.Skill, ScatterShare, out bool critical) * MinionFactor(owner);
            HitArea(owner, minion.Position, ScatterReach, damage, critical, minion.Slot + 1, MinionTags(owner, minion.Skill));
            _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: minion.Slot, position: minion.Position));
        }

        // 정령 군세: the spirits sweep on through the half-disc before where they were called, and every LegionBeat the
        // first of them strikes everything in it.
        void SweepLegion(Minion minion, Player owner)
        {
            var drift = minion.AnchorFacing * minion.Skill.Speed * 0.3f + Rotate(minion.AnchorFacing, MathF.PI / 2) * MathF.Sin((minion.TicksLeft + minion.Index * 7) * 0.2f) * 0.8f;
            minion.Velocity = drift;
            minion.Position += drift * TickSeconds;
            if (minion != _minions.First(m => m.OwnerId == minion.OwnerId && m.Slot == minion.Slot)) return;
            if (minion.PulseTicks > 0)
            {
                minion.PulseTicks--;
                return;
            }
            minion.PulseTicks = Ticks(LegionBeat) - 1;
            var skill = minion.Skill;
            float reach = owner.RadiusOf(skill);
            float damage = RollSkill(owner, skill, out bool critical) * MinionFactor(owner);
            var tags = MinionTags(owner, skill);
            int cause = minion.Slot + 1;
            foreach (var enemy in _enemies.ToList())
            {
                if (enemy.IsDead || enemy.Away || Vec2.Distance(enemy.Position, minion.Anchor) > reach + enemy.Definition.Radius
                    || !InFront(minion.Anchor, minion.AnchorFacing, enemy.Position)) continue;
                HitEnemy(owner, enemy, damage, critical, minion.Anchor, tags, cause, knockback: false);
            }
            foreach (var boss in _bosses.ToList())
            {
                if (boss.IsDead || boss.State == BossState.Dormant || Vec2.Distance(boss.Meet(minion.Anchor), minion.Anchor) > reach + boss.Definition.Radius
                    || !InFront(minion.Anchor, minion.AnchorFacing, boss.Position)) continue;
                HitBoss(owner, boss, damage, critical, tags, cause);
            }
        }

        // 군주의 명령: up to CommandMost of the player's summons nearest them rush the monster nearest the mark (흩어지는
        // 명령: each the one nearest itself) and strike it with the command's own hit.
        void Command(Player player, SkillDefinition skill, int slot, Vec2 aim, float damage, bool critical)
        {
            var mark = aim.Length > 1 ? player.Position + aim : player.Position + player.Facing * 3;
            bool scatter = player.Forked(skill, SkillForkRules.ScatterCommand);
            var sent = _minions.Where(m => m.OwnerId == player.Id && m.Skill.Rule != SkillRuleNames.Legion)
                .OrderBy(m => Vec2.Distance(m.Position, player.Position)).ThenBy(m => m.Id).Take(CommandMost).ToList();
            int shared = scatter ? 0 : NearestBody(mark, player.Position, skill.Range);
            foreach (var minion in sent)
            {
                int target = scatter ? NearestBody(minion.Position, player.Position, skill.Range) : shared;
                if (target == 0) continue;
                minion.OrderTarget = target;
                minion.OrderDamage = damage * MinionFactor(player);
                minion.OrderCritical = critical;
                minion.OrderSkill = skill;
                minion.OrderCause = slot + 1;
                minion.OrderTicks = Ticks(CommandSeconds);
                minion.Returning = false;
            }
        }

        // The live monster or awake boss nearest a spot, within reach of the player, or 0.
        int NearestBody(Vec2 spot, Vec2 from, float reach)
        {
            int best = 0;
            float bestDistance = float.MaxValue;
            foreach (var enemy in _enemies)
            {
                if (enemy.IsDead || enemy.Away || Vec2.Distance(enemy.Position, from) > reach + enemy.Definition.Radius) continue;
                float distance = Vec2.Distance(enemy.Position, spot);
                if (distance < bestDistance) (best, bestDistance) = (enemy.Id, distance);
            }
            foreach (var boss in _bosses)
            {
                if (boss.IsDead || boss.State == BossState.Dormant || Vec2.Distance(boss.Meet(from), from) > reach + boss.Definition.Radius) continue;
                float distance = Vec2.Distance(boss.Meet(spot), spot) - boss.Definition.Radius;
                if (distance < bestDistance) (best, bestDistance) = (boss.Id, distance);
            }
            return best;
        }

        // A commanded summon has reached its monster: the command's blow (처형 명령: twice on one low on health).
        void Obey(Minion minion, Player owner)
        {
            var skill = minion.OrderSkill;
            minion.OrderTicks = 0;
            if (skill == null) return;
            float damage = minion.OrderDamage;
            var tags = owner.ContextFor(skill);
            _events.Add(new SimEvent(SimEventType.Attack, minion.Id, direction: minion.Facing));
            if (owner.Forked(skill, SkillForkRules.ScatterCommand))
            {
                var (_, at, _) = Body(minion.OrderTarget, minion.Position);
                HitArea(owner, at, owner.RadiusOf(skill), damage, minion.OrderCritical, minion.OrderCause, tags);
                return;
            }
            if (owner.Forked(skill, SkillForkRules.Execute))
            {
                var enemy = FindEnemy(minion.OrderTarget);
                var boss = FindBoss(minion.OrderTarget);
                float health = enemy?.Health ?? boss?.Health ?? 0;
                float most = enemy?.MaxHealth ?? boss?.MaxHealth ?? 1;
                if (health < most * ExecuteBelow) damage *= ExecuteFactor;
            }
            HitOne(owner, minion.OrderTarget, damage, minion.OrderCritical, minion.Position, tags, minion.OrderCause);
        }

        // 정령 폭발: the player's summons burst where they are, each monster struck once at the most it would take; with
        // none out the burst is round the player. 희생: the spirits go into it, twice as hard. 치유 폭발: players in a
        // burst are healed.
        void SpiritBlast(Player player, SkillDefinition skill, int slot, float damage, bool critical)
        {
            var tags = player.ContextFor(skill);
            int cause = slot + 1;
            var mine = _minions.Where(m => m.OwnerId == player.Id && m.Skill.Rule != SkillRuleNames.Legion).ToList();
            bool sacrifice = player.Forked(skill, SkillForkRules.Sacrifice);
            var bursts = new List<(Vec2 At, float Reach, float Factor)>();
            if (mine.Count == 0) bursts.Add((player.Position, player.RadiusOf(skill), 1f));
            else
            {
                float reach = BlastReach * player.RadiusOf(skill) / Math.Max(0.01f, skill.Radius);
                foreach (var minion in mine)
                    bursts.Add((minion.Position, reach, sacrifice && minion.Skill.Rule == SkillRuleNames.Spirit ? SacrificeFactor : 1f));
            }
            var best = new Dictionary<int, (float Damage, Vec2 From)>();
            void Take(int id, float amount, Vec2 from)
            {
                if (!best.TryGetValue(id, out var had) || had.Damage < amount) best[id] = (amount, from);
            }
            foreach (var burst in bursts)
            {
                foreach (var enemy in _enemies)
                    if (!enemy.IsDead && !enemy.Away && Vec2.Distance(enemy.Position, burst.At) <= burst.Reach + enemy.Definition.Radius)
                        Take(enemy.Id, damage * burst.Factor, burst.At);
                foreach (var boss in _bosses)
                    if (!boss.IsDead && Vec2.Distance(boss.Meet(burst.At), burst.At) <= burst.Reach + boss.Definition.Radius)
                        Take(boss.Id, damage * burst.Factor, burst.At);
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: burst.At));
            }
            foreach (var hit in best.OrderBy(h => h.Key))
            {
                var enemy = FindEnemy(hit.Key);
                if (enemy != null)
                {
                    if (!enemy.IsDead) HitEnemy(player, enemy, hit.Value.Damage, critical, hit.Value.From, tags, cause);
                    continue;
                }
                var boss = FindBoss(hit.Key);
                if (boss != null && !boss.IsDead) HitBoss(player, boss, hit.Value.Damage, critical, tags, cause);
            }
            if (player.Forked(skill, SkillForkRules.HealingBlast))
            {
                foreach (var ally in _players)
                {
                    if (ally.IsDead || !bursts.Any(b => Vec2.Distance(ally.Position, b.At) <= b.Reach + PlayerRadius)) continue;
                    HealPlayer(ally, ally.Stats.MaxHealth * HealingBlastShare);
                }
            }
            if (sacrifice) DismissMinions(m => m.OwnerId == player.Id && m.Skill.Rule == SkillRuleNames.Spirit);
        }

        // 자리 바꾸기: the player and their summon nearest the mark (지키는 바꾸기: or an ally) trade places, and monsters
        // round both spots are slowed. 정령 길: the way between is struck. Nothing happens where the player would not fit.
        void Swap(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            var mark = aim.Length > 1 ? player.Position + aim : player.Position + player.Facing * 3;
            bool guard = player.Forked(skill, SkillForkRules.GuardSwap);
            var doors = DoorsFor(player);
            bool Fits(Vec2 at) => !Collision.Overlaps(Map, at, PlayerRadius, passable: doors);
            var minion = _minions
                .Where(m => m.OwnerId == player.Id && m.Skill.Rule != SkillRuleNames.Legion
                    && Vec2.Distance(m.Position, player.Position) <= skill.Range && Fits(m.Position))
                .OrderBy(m => Vec2.Distance(m.Position, mark)).ThenBy(m => m.Id).FirstOrDefault();
            var ally = guard
                ? _players.Where(p => p != player && !p.IsDead && Vec2.Distance(p.Position, player.Position) <= skill.Range)
                    .OrderBy(p => Vec2.Distance(p.Position, mark)).ThenBy(p => p.Id).FirstOrDefault()
                : null;
            if (ally != null && minion != null && Vec2.Distance(minion.Position, mark) < Vec2.Distance(ally.Position, mark)) ally = null;
            var from = player.Position;
            Vec2 to;
            if (ally != null)
            {
                to = ally.Position;
                ally.Position = from;
                ally.Corrections++;
                Shield(ally);
            }
            else if (minion != null)
            {
                to = minion.Position;
                minion.Position = from;
                minion.Velocity = default;
            }
            else return;
            player.Position = to;
            player.Corrections++;
            if (guard) Shield(player);

            float reach = player.RadiusOf(skill);
            foreach (var enemy in _enemies)
            {
                if (enemy.IsDead || enemy.Away) continue;
                if (Vec2.Distance(enemy.Position, from) <= reach + enemy.Definition.Radius || Vec2.Distance(enemy.Position, to) <= reach + enemy.Definition.Radius)
                    enemy.Afflictions.ChillTicks = Math.Max(enemy.Afflictions.ChillTicks, Ticks(SwapChillSeconds));
            }
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: from));
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: to));
            if (!player.Forked(skill, SkillForkRules.SpiritPath)) return;
            float damage = ShareOf(player, skill, SpiritPathShare, out bool critical);
            foreach (var enemy in _enemies.ToList())
            {
                if (enemy.IsDead || enemy.Away || SegmentDistance(enemy.Position, from, to) > SpiritPathWidth + enemy.Definition.Radius) continue;
                HitEnemy(player, enemy, damage, critical, from, player.ContextFor(skill), slot + 1);
            }
            foreach (var boss in _bosses.ToList())
            {
                if (boss.IsDead || boss.State == BossState.Dormant || SegmentDistance(boss.MeetLine(from, to), from, to) > SpiritPathWidth + boss.Definition.Radius) continue;
                HitBoss(player, boss, damage, critical, player.ContextFor(skill), slot + 1);
            }
        }

        void Shield(Player player)
        {
            player.SwapWard = player.Stats.MaxHealth * GuardSwapShare;
            player.SwapWardTicks = Ticks(GuardSwapSeconds);
        }

        static float SegmentDistance(Vec2 point, Vec2 a, Vec2 b)
        {
            var ab = b - a;
            float length = ab.LengthSquared;
            if (length < 1e-6f) return Vec2.Distance(point, a);
            var ap = point - a;
            float t = Math.Clamp((ap.X * ab.X + ap.Y * ab.Y) / length, 0, 1);
            return Vec2.Distance(point, a + ab * t);
        }

        // A heal skill: the player, and with a radius every player within it (생명의 샘). 샘터 leaves healing ground;
        // 정령의 물 lengthens the summons out.
        void HealSkill(Player player, SkillDefinition skill, int slot)
        {
            float share = skill.Damage / 100f * SkillRules.DamageScale(player.PowerOf(skill)) * SkillSupports.DamageFactor(skill, player.SupportsOf(skill));
            float reach = skill.Radius > 0 ? player.RadiusOf(skill) : 0;
            foreach (var ally in _players)
            {
                if (ally.IsDead || (ally != player && (reach <= 0 || Vec2.Distance(ally.Position, player.Position) > reach))) continue;
                HealPlayer(ally, ally.Stats.MaxHealth * share);
            }
            if (player.Forked(skill, SkillForkRules.SpringPool))
                _springs.Add(new Spring { Id = _nextId++, OwnerId = player.Id, Slot = slot, Centre = player.Position, TicksLeft = Ticks(SpringSeconds), BeatIn = Ticks(1) });
            if (player.Forked(skill, SkillForkRules.SpiritWater))
                foreach (var minion in _minions)
                    if (minion.OwnerId == player.Id) minion.TicksLeft += Ticks(SpiritWaterSeconds);
        }

        // How much it filled.
        float HealPlayer(Player player, float amount)
        {
            float healed = Math.Max(0, Math.Min(player.Stats.MaxHealth - player.Health, Healed(player, amount)));
            player.Health += healed;
            _events.Add(new SimEvent(SimEventType.Healed, player.Id, amount: (int)Math.Round(healed)));
            return healed;
        }

        void UpdateSprings()
        {
            foreach (var spring in _springs)
            {
                spring.TicksLeft--;
                if (--spring.BeatIn > 0) continue;
                spring.BeatIn = Ticks(1);
                foreach (var player in _players)
                    if (!player.IsDead && Vec2.Distance(player.Position, spring.Centre) <= SpringReach + PlayerRadius)
                        HealPlayer(player, player.Stats.MaxHealth * SpringShare);
                _events.Add(new SimEvent(SimEventType.Burst, spring.OwnerId, amount: spring.Slot, position: spring.Centre));
            }
            _springs.RemoveAll(s => s.TicksLeft <= 0);
        }

        // 나누는 결속: players near share the pact (their summons strike harder a while).
        void SharePact(Player player, SkillDefinition skill)
        {
            if (!player.Forked(skill, SkillForkRules.SharePact)) return;
            foreach (var ally in _players)
            {
                if (ally == player || ally.IsDead || Vec2.Distance(ally.Position, player.Position) > PactReach) continue;
                ally.PactTicks = Math.Max(ally.PactTicks, player.DurationFor(skill));
            }
        }

        // A blow on a player a guardian keeps: less of it, or (막아서는 정령) none of a big one, the guardian gone for
        // it. Then a ward from 지키는 바꾸기 takes what it can (a skill's, so what armor let through; gear's ward stood before, WardHolds).
        int GuardTaken(Player player, int amount)
        {
            if (amount <= 0) return amount;
            var guardian = _minions.FirstOrDefault(m => m.Skill.Rule == SkillRuleNames.Guardian && LeaderIs(m, player));
            if (guardian != null)
            {
                var owner = FindPlayer(guardian.OwnerId);
                if (owner != null && owner.Forked(guardian.Skill, SkillForkRules.Interpose) && amount > player.Stats.MaxHealth * InterposeAt)
                {
                    DismissMinions(m => m.Id == guardian.Id);
                    return 0;
                }
                amount = Math.Max(1, (int)MathF.Round(amount * GuardTakenFactor));
            }
            if (player.SwapWard > 0)
            {
                float held = Math.Min(player.SwapWard, amount);
                player.SwapWard -= held;
                amount -= (int)MathF.Round(held);
                if (player.SwapWard <= 0)
                {
                    player.SwapWard = 0;
                    player.SwapWardTicks = 0;
                }
            }
            return Math.Max(0, amount);
        }

        bool LeaderIs(Minion minion, Player player) =>
            minion.WardId == player.Id || (minion.WardId == 0 && minion.OwnerId == player.Id)
            || (minion.OwnerId == player.Id && FindPlayer(minion.WardId) == null);
    }
}
