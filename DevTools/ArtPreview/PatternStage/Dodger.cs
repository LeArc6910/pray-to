using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Client
{
    // The player of a film: sees the warning, picks the nearest spot that none of the marks take, walks there, and rolls
    // when something is about to land on them anyway. It reads the same marks the game strikes by (Hazard.Contains), so
    // the spot shown is one the attack really leaves.
    sealed class Dodger
    {
        const float Spare = 0.45f;
        const float Reach = 11;
        readonly World _world;
        readonly Player _player;
        readonly Boss _boss;
        long _seen = -1;

        public Dodger(World world, Player player, Boss boss)
        {
            _world = world;
            _player = player;
            _boss = boss;
        }

        public Vec2? Goal { get; private set; }

        // Where to walk this tick, and whether to roll that way.
        public (Vec2 Move, bool Roll) Step(int reactionTicks)
        {
            var marks = Marks();
            if (marks.Count > 0 && _seen < 0) _seen = _world.Tick;
            if (_seen >= 0 && _world.Tick - _seen >= reactionTicks)
            {
                if (Goal == null ? marks.Count > 0 : marks.Any(h => Strikes(h, Goal.Value, World.PlayerRadius + 0.1f)))
                    Goal = Pick(marks) ?? Goal;
            }
            var move = Vec2.Zero;
            if (Goal is Vec2 goal && Vec2.Distance(goal, _player.Position) > 0.12f) move = (goal - _player.Position).Normalized;
            if (ShotsNear()) move = AmongShots(move);
            bool roll = _player.RollCooldown == 0 && !_player.Rolling && _seen >= 0 && BotRoll.Threatened(_world, _player, out var away) && Way(move, away, out move);
            return (move, roll);
        }

        static bool Way(Vec2 move, Vec2 away, out Vec2 way)
        {
            way = move.LengthSquared > 0 ? move : away;
            return way.LengthSquared > 0;
        }

        // The marks that will hurt whoever stands in them.
        List<Hazard> Marks() => _world.Hazards.Where(h => !h.Safe && h.Shape != HazardShape.Balm && h.Shape != HazardShape.Water && h.Shape != HazardShape.Rock
            && h.Shape != HazardShape.Pull && h.Shape != HazardShape.Push && h.Shape != HazardShape.Belt && h.Shape != HazardShape.Share && h.Shape != HazardShape.Tether
            && (h.Damage > 0 || h.Lingers || _boss.Attack?.Shape is AttackShape.Charge or AttackShape.Pass)).ToList();

        bool Strikes(Hazard mark, Vec2 at, float radius)
        {
            switch (mark.Shape)
            {
                case HazardShape.Wave: return _world.WaveStrikes(mark, at);
                case HazardShape.Sweep: return _world.SweepStrikes(mark, at, radius - World.PlayerRadius);
                case HazardShape.Cord:
                    float along = Math.Clamp(Vec2.Dot(at - mark.Position, mark.Direction), 0, mark.Size);
                    return Vec2.Distance(at, mark.Position + mark.Direction * along) < mark.Width / 2 + radius;
            }
            // In the shade it goes over: behind a pillar, or in the green the attack itself leaves.
            if (mark.Shades && (_world.Hazards.Any(h => h.Safe && h.Contains(at, -0.5f)) || _world.Shaded(mark.Source, mark.Position, at))) return false;
            if (mark.Spares && _world.OnRock(mark.Source, at)) return false;
            return mark.Contains(at, radius);
        }

        // The nearest spot out of every mark; when they leave none, out of those that land first.
        Vec2? Pick(List<Hazard> marks)
        {
            long first = marks.Where(h => !h.Lingers).Select(h => h.ResolveTick).DefaultIfEmpty(0).Min();
            return Nearest(marks) ?? Nearest(marks.Where(h => h.Lingers || h.ResolveTick <= first + World.Ticks(0.25f)).ToList());
        }

        Vec2? Nearest(List<Hazard> marks)
        {
            Vec2? best = null;
            float least = float.MaxValue;
            for (float dy = -Reach; dy <= Reach; dy += 0.5f)
                for (float dx = -Reach; dx <= Reach; dx += 0.5f)
                {
                    var at = _player.Position + new Vec2(dx, dy);
                    float cost = MathF.Sqrt(dx * dx + dy * dy);
                    if (cost >= least || cost > Reach || !_boss.Arena.Holds(at, -0.8f)) continue;
                    // Not on top of a body, where it would hide.
                    if (_world.Bosses.Any(b => !b.IsDead && b.State != BossState.Dormant && Vec2.Distance(b.Position, at) < b.Definition.Radius + 1.2f)) continue;
                    if (marks.Any(h => Strikes(h, at, World.PlayerRadius + Spare)) || !Clear(_player.Position, at) || _world.BadGround(at)) continue;
                    least = cost;
                    best = at;
                }
            return best;
        }

        // Whether one can walk straight from one spot to the other.
        public bool Clear(Vec2 from, Vec2 to)
        {
            float length = Vec2.Distance(from, to);
            for (float t = 0; t <= length + 0.01f; t += 0.25f)
                if (Collision.Overlaps(_world.Map, length < 1e-3f ? to : Vec2.Lerp(from, to, Math.Min(1, t / length)), World.PlayerRadius)) return false;
            return true;
        }

        bool ShotsNear() => _world.Projectiles.Any(p => !p.Friendly && Vec2.Distance(p.Position, _player.Position) < 6);

        // Between shots in flight: the way in which the nearest of them passes widest in the next moment.
        Vec2 AmongShots(Vec2 wish)
        {
            var best = wish;
            float most = float.MinValue;
            for (int i = -1; i < 16; i++)
            {
                var way = i < 0 ? Vec2.Zero : Vec2.FromAngle(i * MathF.PI / 8);
                float gap = 1.2f;
                for (float t = 0.05f; t <= 0.7f; t += 0.05f)
                {
                    var me = _player.Position + way * (_player.MoveSpeed * t);
                    if (Collision.Overlaps(_world.Map, me, World.PlayerRadius)) gap = Math.Min(gap, -1);
                    foreach (var shot in _world.Projectiles)
                        if (!shot.Friendly) gap = Math.Min(gap, Vec2.Distance(shot.Position + shot.Velocity * t, me) - shot.Radius - World.PlayerRadius);
                }
                float score = gap * 3 + (wish.LengthSquared > 0 ? Vec2.Dot(way, wish) * 0.5f : i < 0 ? 0.3f : 0);
                if (score <= most) continue;
                most = score;
                best = way;
            }
            return best;
        }
    }
}
