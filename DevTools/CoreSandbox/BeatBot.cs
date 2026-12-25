using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace CoreSandbox
{
    // How the bots walk through a beaten attack (AttackShape.Beats, Docs/BossRework.md 3): of the ground within reach,
    // the nearest spot the walk to which, and standing there, is struck by the fewest of the next landings it has
    // noticed. A person reads the mark about to land and the one after it, so it looks no further than two landings on.
    static class BeatBot
    {
        const int Landings = 2;
        const float Slack = 0.15f, Farthest = 7;

        // Where to step now; Zero to stay; null when there is no beat to read.
        public static Vec2? Way(World world, Player player, int reactionTicks)
        {
            var noticed = world.Hazards.Where(h => h.Beat != 0 && !h.Safe && h.Shape != HazardShape.Wave && h.Damage > 0 && h.ResolveTick > world.Tick && world.Tick - h.StartTick >= reactionTicks)
                .OrderBy(h => h.ResolveTick).ToList();
            if (noticed.Count == 0) return null;
            var ends = noticed.Select(h => h.ResolveTick).Distinct().Take(Landings).ToList();
            var marks = noticed.Where(h => h.ResolveTick <= ends[ends.Count - 1]).ToList();
            var boss = world.FindBoss(marks[0].Source);
            float speed = player.Stats.MoveSpeed * World.TickSeconds;
            float Cost(Vec2 to)
            {
                var way = to - player.Position;
                float far = way.Length;
                float cost = far * 0.1f + (boss == null ? 0 : MathF.Max(0, Vec2.Distance(to, boss.Position) - boss.Definition.Radius - 1.2f) * 0.05f);
                foreach (var mark in marks)
                {
                    float gone = MathF.Min(far, speed * (mark.ResolveTick - world.Tick));
                    var at = far > 1e-3f ? player.Position + way * (gone / far) : to;
                    // The one about to land counts for more than the one after.
                    if (mark.Contains(at, World.PlayerRadius + Slack) && !world.TintSpares(mark, at, player) && !world.CapSpares(mark, at)) cost += mark.ResolveTick == ends[0] ? 20 : 8;
                }
                return cost;
            }
            var best = player.Position;
            float least = Cost(best);
            for (int ring = 1; ring * 0.5f <= Farthest; ring++)
                for (int i = 0; i < 24; i++)
                {
                    var to = player.Position + Vec2.FromAngle(i * MathF.PI / 12) * (ring * 0.5f);
                    if (boss != null && !boss.Arena.Holds(to, World.PlayerRadius) || !Open(world.Map, player.Position, to)) continue;
                    float cost = Cost(to);
                    if (cost < least - 0.01f) (best, least) = (to, cost);
                }
            return Vec2.Distance(best, player.Position) < 0.2f ? Vec2.Zero : (best - player.Position).Normalized;
        }

        static bool Open(TileMap map, Vec2 from, Vec2 to)
        {
            var way = to - from;
            int steps = Math.Max(1, (int)(way.Length / 0.4f));
            for (int i = 1; i <= steps; i++)
            {
                var at = from + way * (i / (float)steps);
                if (map.IsSolid(TileMap.Cell(at.X), TileMap.Cell(at.Y))) return false;
            }
            return true;
        }
    }
}
