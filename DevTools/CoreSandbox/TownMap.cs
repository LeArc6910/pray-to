using System;
using System.Linq;
using System.Text;
using Game.Core;

namespace CoreSandbox
{
    // --town [seed] [version] (Docs/Towns.md, Docs/TownLayout.md): the dawn village and the royal city as text, one letter a tile, and
    // what stands in each: to see the grown towns' layout without the art.
    static class TownMap
    {
        public static void Run(BotSheets sheets, ulong seed, int version)
        {
            var world = WorldGenerator.Generate(seed, WorldGenerator.GameSize, WorldGenerator.GameSize, sheets.Story, sheets.Bosses?.Arenas, version, sheets.Tiles.Terrain);
            ulong hash = 1469598103934665603UL;
            for (int y = 0; y < world.Map.Height; y++)
                for (int x = 0; x < world.Map.Width; x++)
                    hash = (hash ^ (ulong)world.Map[x, y]) * 1099511628211UL;
            Console.WriteLine($"지도 지문 {hash:x16} (시드 {seed}, 생성기 {version}판)");
            foreach (var site in world.Places.Where(p => p.Definition.Style is "village" or "kingdom" or "mine" or "harbor"))
            {
                int r = site.Radius + 2;
                Console.WriteLine($"== {site.Definition.Name} (반지름 {site.Radius}, 생성기 {world.Version}판, 가운데 {site.X},{site.Y})");
                var counts = world.Map.Width > 0 ? new System.Collections.Generic.Dictionary<TileType, int>() : null;
                for (int y = site.Y + r; y >= site.Y - r; y--)
                {
                    var line = new StringBuilder();
                    for (int x = site.X - r; x <= site.X + r; x++)
                    {
                        var t = world.Map.InBounds(x, y) ? world.Map[x, y] : TileType.Wall;
                        if (t != TileType.StructurePart) counts[t] = counts.TryGetValue(t, out int c) ? c + 1 : 1;
                        line.Append(Letter(t));
                    }
                    Console.WriteLine(line.ToString());
                }
                int inside = 0, open = 0;
                for (int y = site.Y - site.Radius; y <= site.Y + site.Radius; y++)
                    for (int x = site.X - site.Radius; x <= site.X + site.Radius; x++)
                        if ((x - site.X) * (x - site.X) + (y - site.Y) * (y - site.Y) <= site.Radius * site.Radius && world.Map.InBounds(x, y))
                        {
                            inside++;
                            if (world.Map[x, y] is var t && t != TileType.Wall && t != TileType.Water && !t.ToString().EndsWith("Ore")) open++;
                        }
                Console.WriteLine($"공터: 원 안 {inside}칸 중 {open}칸 ({open * 100 / System.Math.Max(1, inside)}%), 생물군계 {site.Biome}");
                Console.WriteLine(string.Join(", ", counts.Where(c => Structures.IsDecor(c.Key) || c.Key == TileType.Fence || c.Key == TileType.Scarecrow || c.Key == TileType.Rail || c.Key == TileType.Dock || Structures.IsTownBuilding(c.Key) || c.Key == TileType.MinerHut).OrderByDescending(c => c.Value).Select(c => $"{c.Key} {c.Value}")));
                Console.WriteLine($"사람: {string.Join(", ", site.People.Select(p => p.Character.Name))}");
                Console.WriteLine();
            }
        }

        static char Letter(TileType t) => t switch
        {
            TileType.Wall => '#',
            TileType.Floor or TileType.BrickFloor or TileType.StoneFloor => '.',
            TileType.Road => ',',
            TileType.Water => '~',
            TileType.Dock => '=',
            TileType.RedCarpet => 'r',
            TileType.CastleWall => 'W',
            TileType.TimberWall => 'w',
            TileType.Tower => 'T',
            TileType.Palace => 'P',
            TileType.Inn => 'I',
            TileType.Smithy => 'S',
            TileType.Shop => 'H',
            TileType.Temple => 'M',
            TileType.Barracks => 'B',
            TileType.Stable => 'L',
            TileType.MarketStall => 'm',
            TileType.Cottage or TileType.Cabin or TileType.MinerHut => 'h',
            TileType.Rail => ':',
            TileType.Boat => 'b',
            TileType.Lighthouse => 'O',
            TileType.MineEntrance => 'E',
            TileType.StructurePart => '+',
            TileType.Soil => '_',
            TileType.Fence => 'f',
            TileType.Waypoint => '@',
            _ => Structures.IsDecor(t) ? '*' : '?',
        };
    }
}
