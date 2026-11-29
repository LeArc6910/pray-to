using Game.Core;

namespace Game.Client
{
    // A place's waypoint (2026-11-29): a magic circle two tiles across laid over the ground, not a tile of its own. The
    // waypoint's tile is paved as the street or plaza round it is (Under), and the circle is drawn over it and half of
    // each tile beside it (WorldView's circles layer, ArtPreview's scene), so no bare floor shows round a small stone.
    static partial class WaypointArt
    {
        // The circle's side in pixels: two tiles.
        public const int Size = TileArt.Size * 2;

        static PixelImage _circle;

        // The circle, centred on the waypoint's tile.
        public static PixelImage Circle => _circle ??= DrawCircle();

        // What is laid under the circle: the street (Road) or the paving (StoneFloor, BrickFloor) most of the tiles beside
        // it are, or null for bare ground.
        public static TileType? Under(TileMap map, int x, int y)
        {
            int roads = 0, stone = 0, brick = 0;
            foreach (var (nx, ny) in new[] { (x, y + 1), (x + 1, y), (x, y - 1), (x - 1, y) })
            {
                if (!map.InBounds(nx, ny)) continue;
                var type = map[nx, ny];
                if (Structures.IsWay(type)) roads++;
                else if (type == TileType.StoneFloor) stone++;
                else if (type == TileType.BrickFloor) brick++;
            }
            if (roads == 0 && stone == 0 && brick == 0) return null;
            return roads >= stone && roads >= brick ? TileType.Road : stone >= brick ? TileType.StoneFloor : TileType.BrickFloor;
        }
    }
}
