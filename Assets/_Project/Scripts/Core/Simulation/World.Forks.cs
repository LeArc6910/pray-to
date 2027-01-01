using System;
using System.Linq;

namespace Game.Core
{
    // What a skill's fork does past its numbers (W1, Docs/ClassW1/README.md 갈림길; SkillForkRules): each rule is called
    // from where the skill already works (Fire, FlyFriendly, PlaceZone, UpdateZones, Ignite, Combust, Scorch).
    public sealed partial class World
    {
        // Ground left where a forked skill lands (SkillFork.Zone): this share of the hit, spread over its beats.
        public const float AfterZoneShare = 0.5f;
        // How far shards fly, and how fast a homing projectile turns (radians a second).
        const float ShardRange = 3f;
        const float HomingTurn = 6f;
        const float HomingReach = 8f;

        // 불씨 셋, 얼음 파편: three shards fly out from where the projectile burst, each a share of it.
        void ThrowShards(Player owner, Projectile projectile, Vec2 at)
        {
            var skill = projectile.Skill;
            if (skill == null || !owner.Forked(skill, SkillForkRules.Shards)) return;
            var heading = projectile.Velocity.LengthSquared > 1e-6f ? projectile.Velocity.Normalized : owner.Facing;
            for (int i = 0; i < 3; i++)
            {
                var direction = Rotate(heading, (i - 1) * MathF.PI / 4);
                _projectiles.Add(new Projectile(_nextId++, owner.Id, projectile.Cause, at + direction * 0.3f, direction * skill.Speed,
                    SkillProjectileRadius, projectile.Damage * SkillForkRules.ShardShare, Ticks(ShardRange / Math.Max(1, skill.Speed)),
                    friendly: true, tags: projectile.Tags, critical: projectile.Critical));
            }
        }

        // Ground left where the skill landed (유성 ㄴ, 지옥불 ㄱ): the fork's seconds long, a share of the hit.
        void LeaveZone(Player owner, SkillDefinition skill, int cause, Vec2 at, float damage, bool critical, SkillTag tags)
        {
            var fork = owner.ForkOf(skill);
            if (fork == null || fork.Zone <= 0) return;
            int beats = Math.Max(1, (int)Math.Round(fork.Zone / ZoneBeat));
            _zones.Add(new Zone
            {
                OwnerId = owner.Id,
                Cause = cause,
                Skill = skill,
                Centre = at,
                Damage = damage * AfterZoneShare / beats,
                Critical = critical,
                Tags = tags,
                TicksLeft = Ticks(fork.Zone),
                BeatIn = Ticks(ZoneBeat),
                Lingering = true,
            });
        }

        // 따라가는 불: a player's projectile turns toward the nearest monster ahead.
        void Steer(Projectile projectile)
        {
            if (!projectile.Friendly || projectile.Skill == null) return;
            var owner = FindPlayer(projectile.Source);
            if (owner == null) return;
            if (projectile.Skill.Rule == SkillRuleNames.ChaseArrows)
            {
                Chase(owner, projectile);
                return;
            }
            if (!owner.Forked(projectile.Skill, SkillForkRules.Homing)) return;
            var target = _enemies
                .Where(e => !e.IsDead && !e.Away && !projectile.Pierced.Contains(e.Id) && Vec2.Distance(e.Position, projectile.Position) <= HomingReach)
                .OrderBy(e => Vec2.Distance(e.Position, projectile.Position)).ThenBy(e => e.Id).FirstOrDefault();
            if (target == null) return;
            TurnToward(projectile, target.Position, HomingTurn);
        }

        // 추적 화살 after its quarry; the quarry gone, after whatever is nearest it.
        void Chase(Player owner, Projectile projectile)
        {
            var (found, at, _) = Body(projectile.Quarry, projectile.Position);
            if (!found)
            {
                projectile.Quarry = QuarryOf(owner, projectile.Skill, 0);
                (found, at, _) = Body(projectile.Quarry, projectile.Position);
            }
            if (found) TurnToward(projectile, at, ChaseTurn);
        }

        static void TurnToward(Projectile projectile, Vec2 at, float turn)
        {
            float speed = projectile.Velocity.Length;
            if (speed < 1e-4f) return;
            var want = (at - projectile.Position).Normalized;
            var now = projectile.Velocity / speed;
            float cross = now.X * want.Y - now.Y * want.X;
            float dot = now.X * want.X + now.Y * want.Y;
            float angle = MathF.Atan2(cross, dot);
            float step = Math.Clamp(angle, -turn * TickSeconds, turn * TickSeconds);
            projectile.Velocity = Rotate(now, step) * speed;
        }

        // 나누는 불: allies near get the buff's tags for a while.
        void ShareBuff(Player player, SkillDefinition skill)
        {
            if (!player.Forked(skill, SkillForkRules.Share) || skill.Grants == SkillTag.None) return;
            foreach (var ally in _players)
            {
                if (ally == player || ally.IsDead || Vec2.Distance(ally.Position, player.Position) > SkillForkRules.ShareReach) continue;
                ally.SharedTags |= skill.Grants;
                ally.SharedTicks = Math.Max(ally.SharedTicks, Ticks(SkillForkRules.ShareSeconds));
            }
        }

        // 터지는 방패: a buff about to run out bursts around its caster.
        void EndBuffs(Player player)
        {
            for (int slot = 0; slot < player.Skills.Count; slot++)
            {
                var skill = player.Skills[slot];
                if (player.BuffTicks(slot) != 1 || !player.Forked(skill, SkillForkRules.EndBurst)) continue;
                var context = player.ContextFor(skill);
                var stats = player.Stats.ForSkill(skill);
                bool critical = _random.Chance(stats.CritChanceFor(context) / 100f);
                float damage = stats.SkillDamageFor(context) * SkillForkRules.EndShare / 100f * SkillRules.DamageScale(player.PowerOf(skill))
                    * (critical ? stats.CritDamageFor(context) / 100f : 1f);
                HitArea(player, player.Position, SkillForkRules.EndReach, damage, critical, slot + 1, player.ContextFor(skill, SkillTag.Fire));
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
            }
        }

        // 빨아들이는 기둥: monsters near the middle are drawn in (bosses stand).
        void Pull(Vec2 centre, float reach)
        {
            foreach (var enemy in _enemies)
            {
                if (enemy.IsDead || enemy.Away) continue;
                var away = centre - enemy.Position;
                float distance = away.Length;
                if (distance > reach + enemy.Definition.Radius || distance < 0.6f) continue;
                enemy.Position = Collision.Move(Map, enemy.Position, enemy.Definition.Radius, away.Normalized * (distance - 0.5f), monster: true);
            }
        }

        // Whether a basic attack puts on two stacks (불타는 무기: a buff forked so is on).
        bool HeavyBrandOn(Player player)
        {
            for (int slot = 0; slot < player.Skills.Count; slot++)
                if (player.HasBuff(slot) && player.Forked(player.Skills[slot], SkillForkRules.HeavyBrand)) return true;
            return false;
        }
    }
}
