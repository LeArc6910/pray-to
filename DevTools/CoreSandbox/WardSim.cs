using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace CoreSandbox
{
    // --wards: what a boss's blows take off one in the best gear of the boss's band, with no ward and with gear's wards
    // (Docs/CraftingCombos.md 3.5). Each blow is landed by a real World, so it says what the game does: the median of
    // every boss's ordinary attacks and of their great ones, band by band.
    static class WardSim
    {
        public static void Run(LootData loot, MonsterData monsters, BossData bosses)
        {
            Console.WriteLine("보스의 한 대가 최대 생명력에서 가져가는 몫(가운데 값). 그 구간 보스 장비까지 갖춘 사람, 보통 공격 / 필살기");
            int[] shares = { 0, 6, 8, 10, 12, 15, 18, 20 };
            Console.WriteLine($"{"구간",-10}" + string.Concat(shares.Select(s => $"{(s == 0 ? "없음" : "보호막 " + s + "%"),14}")));
            for (int band = 1; band <= DamageBands.Bands; band++)
            {
                var gear = HitTable.WearingBetter(loot, band, 3) ?? HitTable.WearingBetter(loot, band, 2) ?? HitTable.Wearing(loot, band);
                string line = $"{DamageBands.BandNames[band - 1],-10}";
                bool any = false;
                foreach (int share in shares)
                {
                    var quick = new List<float>();
                    var great = new List<float>();
                    foreach (var definition in bosses.Bosses.Where(b => DamageBands.BandOfLevel(b.Level) == band && !b.IsSecond))
                    {
                        for (int i = 0; i < definition.Attacks.Count; i++)
                        {
                            var kind = DamageBands.KindOf(definition.Attacks[i]);
                            if (kind == HitKind.None) continue;
                            any = true;
                            (kind == HitKind.Ultimate ? great : quick).Add(Blow(loot, monsters, definition, gear, i + 1, share));
                        }
                    }
                    line += any ? $"{Middle(quick),7:0}/{Middle(great),5:0} " : "";
                }
                if (any) Console.WriteLine(line);
            }
        }

        static float Blow(LootData loot, MonsterData monsters, BossDefinition definition, Equipment gear, int attack, int share)
        {
            const int Size = 41;
            var map = new TileMap(Size, Size, TileType.Floor);
            var world = new World(map, TileMap.Center(20, 20), monsters, 1, new WorldConfig { EnemyTarget = 0 }, loot);
            var player = world.AddPlayer("a", gear);
            player.Experience = Leveling.TotalFor(definition.Level + 1);
            player.RefreshStats();
            var boss = world.PlaceBoss(definition, player.Position + new Vec2(3, 0), 15);
            player.Health = player.Stats.MaxHealth;
            player.Ward = player.Stats.MaxHealth * share / 100f;
            player.WardTicks = 1000;
            float before = player.Health;
            world.Hurt(player, boss, attack, definition.Attacks[attack - 1].Damage);
            return (before - Math.Max(0, player.Health)) / player.Stats.MaxHealth * 100;
        }

        static float Middle(List<float> values)
        {
            if (values.Count == 0) return float.NaN;
            values.Sort();
            return values[values.Count / 2];
        }
    }
}
