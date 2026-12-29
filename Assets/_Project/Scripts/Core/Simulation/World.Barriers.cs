using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // What stands on the ground and keeps monsters back besides a warden's walls (World.Ward.cs): a gunner's cover, which
    // stops shots too and can be broken, and a hunter's fence, which pricks what touches it and cannot. Bosses go through
    // both. Only the host's simulation runs it; screens see World.Shown.
    public sealed partial class World
    {
        public const float BarrierBeatSeconds = 1;
        // How many of each a player has standing; one more takes the oldest down.
        public const int BarriersMost = 2;

        internal sealed class Barrier
        {
            internal int Owner;
            internal int Slot;
            internal SkillDefinition Skill;
            internal bool Fence;
            internal Vec2 At;
            internal Vec2 End;
            internal float Health;
            internal float Full;
            internal int Ticks;
            internal int Span;
            // A fence's prick, rolled as it was put up.
            internal float Damage;
            internal bool Critical;
            internal readonly Dictionary<int, int> Clocks = new Dictionary<int, int>();

            internal float Gap(Vec2 at) => Combat.DistanceToSegment(at, At, End);
        }

        readonly List<Barrier> _barriers = new List<Barrier>();

        // The covers and fences standing (tests, playtests).
        internal IReadOnlyList<Barrier> Barriers => _barriers;

        Barrier RaiseBarrier(Player player, SkillDefinition skill, int slot, bool fence, Vec2 centre, float length, float health)
        {
            var across = new Vec2(-player.Facing.Y, player.Facing.X) * (length / 2);
            var barrier = new Barrier
            {
                Owner = player.Id, Slot = slot, Skill = skill, Fence = fence, At = centre - across, End = centre + across, Health = health, Full = health,
                Ticks = player.DurationFor(skill), Span = player.DurationFor(skill),
            };
            _barriers.Add(barrier);
            var mine = _barriers.Where(b => b.Owner == player.Id && b.Fence == fence).ToList();
            for (int i = 0; i < mine.Count - BarriersMost; i++) _barriers.Remove(mine[i]);
            return barrier;
        }

        void EndBarrier(Barrier barrier)
        {
            _barriers.Remove(barrier);
            if (!barrier.Fence) CoverGone(barrier);
        }

        // A monster's or a boss's shot stops at a cover, which takes it; nothing stops at a fence.
        bool BarrierStops(Projectile projectile, Vec2 from)
        {
            if (projectile.Friendly || _barriers.Count == 0) return false;
            foreach (var barrier in _barriers)
            {
                if (barrier.Fence) continue;
                if (!SegmentsCross(from, projectile.Position, barrier.At, barrier.End) && barrier.Gap(projectile.Position) > WallThickness / 2 + projectile.Radius * 0.5f) continue;
                barrier.Health -= BossBlow(projectile.Source, projectile.Damage);
                _events.Add(new SimEvent(SimEventType.Burst, barrier.Owner, amount: WardStoppedBurst, position: projectile.Position));
                if (barrier.Health <= 0) EndBarrier(barrier);
                return true;
            }
            return false;
        }

        // After monsters move: one inside is put back on its side. One pressed against a cover strikes it once a second; one
        // against a fence is pricked as often, a boss that touches it too.
        void KeepOffBarriers()
        {
            foreach (var barrier in _barriers.ToList())
            {
                var owner = FindPlayer(barrier.Owner);
                foreach (int id in barrier.Clocks.Keys.ToList())
                    if (--barrier.Clocks[id] <= 0) barrier.Clocks.Remove(id);
                foreach (var enemy in _enemies.ToList())
                {
                    if (enemy.IsDead || enemy.Away) continue;
                    float keep = WallThickness / 2 + enemy.Definition.Radius;
                    var closest = ClosestOnSegment(enemy.Position, barrier.At, barrier.End);
                    var away = enemy.Position - closest;
                    float gap = away.Length;
                    if (gap > keep + 0.1f) continue;
                    if (gap < keep)
                    {
                        var along = barrier.End - barrier.At;
                        var spot = closest + (gap > 1e-3f ? away / gap : new Vec2(-along.Y, along.X).Normalized) * keep;
                        if (!Collision.Overlaps(Map, spot, enemy.Definition.Radius)) enemy.Position = spot;
                    }
                    if (barrier.Clocks.ContainsKey(enemy.Id)) continue;
                    barrier.Clocks[enemy.Id] = Ticks(BarrierBeatSeconds);
                    if (barrier.Fence) FencePricks(owner, barrier, enemy.Id, closest);
                    else barrier.Health -= enemy.Damage;
                    if (!barrier.Fence && barrier.Health <= 0) break;
                }
                if (barrier.Fence)
                    foreach (var boss in _bosses)
                    {
                        if (boss.IsDead || boss.State == BossState.Dormant || barrier.Clocks.ContainsKey(boss.Id)) continue;
                        var closest = ClosestOnSegment(boss.Meet((barrier.At + barrier.End) * 0.5f), barrier.At, barrier.End);
                        if (Vec2.Distance(boss.Meet(closest), closest) > WallThickness / 2 + boss.Definition.Radius) continue;
                        barrier.Clocks[boss.Id] = Ticks(BarrierBeatSeconds);
                        FencePricks(owner, barrier, boss.Id, closest);
                    }
                if (--barrier.Ticks <= 0 || !barrier.Fence && barrier.Health <= 0 || owner == null) EndBarrier(barrier);
            }
        }

        // Where a thing thrown or put down toward the aim lands: short of a wall in the way.
        Vec2 GroundSpot(Player player, Vec2 aim, float reach)
        {
            var offset = AimedSpot(player, aim, reach) - player.Position;
            for (float share = 1; share > 0.05f; share -= 0.1f)
            {
                var spot = player.Position + offset * share;
                if (!Collision.Overlaps(Map, spot, 0.2f) && ClearLine(player.Position, spot, ThinLine)) return spot;
            }
            return player.Position;
        }

        // Another blow of a skill at a share of the weapon's damage other than its own row's (percent, 100 the weapon's).
        float RollShare(Player player, SkillDefinition skill, float percent, out bool critical)
        {
            var stats = player.Stats.ForSkill(skill);
            var context = player.ContextFor(skill);
            critical = _random.Chance(stats.CritChanceFor(context) / 100f);
            return stats.SkillDamageFor(context) * percent / 100f * SkillRules.DamageScale(player.PowerOf(skill)) * SkillSupports.DamageFactor(skill, player.SupportsOf(skill))
                * player.ForkDamage(skill) * player.Bard.Boost * (critical ? stats.CritDamageFor(context) / 100f : 1f);
        }
    }
}
