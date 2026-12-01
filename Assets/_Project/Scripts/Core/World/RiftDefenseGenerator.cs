using System;
using System.Collections.Generic;

namespace Game.Core
{
    // The rift defense's map (Docs/RiftDefense.md 8절, D1): a slot of the pocket laid as a cross. The tower stands on a
    // square in the middle; four ways (four to six wide, 40 to 55 tiles from their mouth to the tower, each with a jog)
    // run out to a mouth room each, where the waves come in. Laid from the seed alone, the same on the host and on every
    // client; the stage only chooses how many mouths the host uses (World.RiftMouthsFor).
    public static class RiftDefenseGenerator
    {
        public const int PlazaHalf = 8;
        public const int MinLength = 40;
        public const int MaxLength = 55;
        const ulong LayoutStream = 61;

        // The order the mouths open in: north and south first (two at stages 1-3), then east, then west.
        static readonly (int X, int Y)[] Ways = { (0, 1), (0, -1), (1, 0), (-1, 0) };

        public static DungeonLayout Lay(TileMap map, int slot, ulong seed)
        {
            DungeonPocket.Clear(map, slot);
            var random = new GameRandom(seed, LayoutStream);
            var (ix, iy) = DungeonPocket.Inside(map, slot);
            int cx = ix + DungeonPocket.Inner / 2, cy = iy + DungeonPocket.Inner / 2;
            void Floor(int x, int y)
            {
                if (x > ix && y > iy && x < ix + DungeonPocket.Inner - 1 && y < iy + DungeonPocket.Inner - 1) map[x, y] = TileType.Floor;
            }
            void Box(int left, int bottom, int w, int h)
            {
                for (int y = bottom; y < bottom + h; y++)
                    for (int x = left; x < left + w; x++)
                        Floor(x, y);
            }

            var rooms = new List<(int Left, int Bottom, int W, int H)> { (cx - PlazaHalf, cy - PlazaHalf, 2 * PlazaHalf + 1, 2 * PlazaHalf + 1) };
            Box(cx - PlazaHalf, cy - PlazaHalf, 2 * PlazaHalf + 1, 2 * PlazaHalf + 1);
            var mouths = new List<(int X, int Y)>();
            foreach (var (dx, dy) in Ways)
            {
                int length = random.Next(MinLength, MaxLength + 1);
                int width = random.Next(4, 7);
                int jogAt = random.Next(PlazaHalf + 6, length - 10);
                int jog = random.Next(-4, 5);
                // Along the way, from the tower out: straight to jogAt, sideways by jog, then straight on to the mouth.
                (int X, int Y) At(int along, int side) => (cx + dx * along - dy * side, cy + dy * along + dx * side);
                for (int along = 0; along <= length; along++)
                {
                    int shift = along < jogAt ? 0 : jog;
                    for (int s = 0; s < width; s++)
                    {
                        var (x, y) = At(along, shift + s - width / 2);
                        Floor(x, y);
                    }
                }
                for (int s = Math.Min(0, jog); s <= Math.Max(0, jog); s++)
                    for (int w = 0; w < width; w++)
                    {
                        var (x, y) = At(jogAt + w - width / 2, s - width / 2);
                        Floor(x, y);
                    }
                // The mouth: a room of seven at the far end, a dark crack in its middle where the monsters come out.
                var mouth = At(length, jog);
                Box(mouth.X - 3, mouth.Y - 3, 7, 7);
                rooms.Add((mouth.X - 3, mouth.Y - 3, 7, 7));
                mouths.Add(mouth);
            }
            // The tower: two by two in the middle. A pillar of rock now and then by the ways, for cover.
            var tower = (X: cx - 1, Y: cy - 1);
            for (int y = 0; y < 2; y++)
                for (int x = 0; x < 2; x++)
                    map[tower.X + x, tower.Y + y] = TileType.RiftAltar;
            foreach (var (px, py) in new[] { (cx - 5, cy - 5), (cx + 5, cy - 5), (cx - 5, cy + 5), (cx + 5, cy + 5) })
                map[px, py] = TileType.Torch;
            // The door out, low on the square's left, between two gate posts.
            int doorX = cx - PlazaHalf + 2, doorY = cy - PlazaHalf + 1;
            map[doorX - 1, doorY] = TileType.Torii;
            map[doorX + 1, doorY] = TileType.Torii;
            map[doorX, doorY] = TileType.RuneFloor;
            var layout = new DungeonLayout(TileMap.Center(cx, cy - 4), new List<(int, int)> { (doorX, doorY) }, rooms)
            {
                Biome = Biome.Abyss,
                RiftTower = tower,
                RiftMouths = mouths,
            };
            return layout;
        }
    }
}
