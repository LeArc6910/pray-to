using System;
using System.Collections.Generic;

namespace Game.Core
{
    // The four maps of a rift defense (Docs/RiftDefense.md 7절).
    public enum RiftShape : byte
    {
        // Four ways out from the tower's square, each with a jog (D1).
        Cross,
        // Two winding canyons, each fed by two mouths that meet on the way in.
        Canyon,
        // The tower on an island in a lake, three bridges out to the mouths' islands.
        Islands,
        // The tower inside a round wall with four gates, the ways coming in between them.
        Ring,
    }

    // The rift defense's map (Docs/RiftDefense.md 7절, D1·D4): a slot of the pocket laid in one of four shapes, chosen by
    // the seed. The tower stands two by two in the middle; the waves come out of mouths 40 to 55 tiles out. Laid from the
    // seed (and the level, for its look) alone, the same on the host and on every client; the stage only chooses how many
    // mouths the host uses (World.RiftMouthsFor).
    public static class RiftDefenseGenerator
    {
        public const int PlazaHalf = 8;
        public const int MinLength = 40;
        public const int MaxLength = 55;
        const ulong LayoutStream = 61;
        // The shape is rolled on its own stream, so a cross lays the same as before shapes were rolled.
        const ulong ShapeStream = 62;

        // The order the mouths open in: north and south first (two at stages 1-3), then east, then west.
        static readonly (int X, int Y)[] Ways = { (0, 1), (0, -1), (1, 0), (-1, 0) };

        public static RiftShape ShapeFor(ulong seed) => (RiftShape)new GameRandom(seed, ShapeStream).Next(4);

        // The look of a level's rift (7절): the band's biome. Iron 10~25 the plain cave, mithril 30~35 the ice, obsidian 40
        // the lava fields, void 45 the abyss, stardust 50~60 the crystal where the stars fell.
        public static Biome BiomeFor(int level) =>
            level < 30 ? Biome.Cave : level < 40 ? Biome.Ice : level < 45 ? Biome.Lava : level < 50 ? Biome.Abyss : Biome.Crystal;

        public static DungeonLayout Lay(TileMap map, int slot, ulong seed, int level = 45) => Lay(map, slot, seed, level, ShapeFor(seed));

        public static DungeonLayout Lay(TileMap map, int slot, ulong seed, int level, RiftShape shape)
        {
            DungeonPocket.Clear(map, slot);
            var random = new GameRandom(seed, LayoutStream);
            var (ix, iy) = DungeonPocket.Inside(map, slot);
            int cx = ix + DungeonPocket.Inner / 2, cy = iy + DungeonPocket.Inner / 2;
            bool Inside(int x, int y) => x > ix && y > iy && x < ix + DungeonPocket.Inner - 1 && y < iy + DungeonPocket.Inner - 1;
            void Put(int x, int y, TileType tile)
            {
                if (Inside(x, y)) map[x, y] = tile;
            }
            void Floor(int x, int y) => Put(x, y, TileType.Floor);
            void Box(int left, int bottom, int w, int h)
            {
                for (int y = bottom; y < bottom + h; y++)
                    for (int x = left; x < left + w; x++)
                        Floor(x, y);
            }
            void Disc(int x0, int y0, float radius, TileType tile)
            {
                int r = (int)Math.Ceiling(radius);
                for (int y = y0 - r; y <= y0 + r; y++)
                    for (int x = x0 - r; x <= x0 + r; x++)
                        if ((x - x0) * (x - x0) + (y - y0) * (y - y0) <= radius * radius) Put(x, y, tile);
            }
            // A way of floor width wide from one point to another.
            void Way((int X, int Y) a, (int X, int Y) b, int width)
            {
                int steps = Math.Max(Math.Abs(b.X - a.X), Math.Abs(b.Y - a.Y));
                for (int i = 0; i <= steps; i++)
                {
                    int x = a.X + (int)Math.Round((b.X - a.X) * (double)i / Math.Max(1, steps));
                    int y = a.Y + (int)Math.Round((b.Y - a.Y) * (double)i / Math.Max(1, steps));
                    Box(x - width / 2, y - width / 2, width, width);
                }
            }

            var rooms = new List<(int Left, int Bottom, int W, int H)> { (cx - PlazaHalf, cy - PlazaHalf, 2 * PlazaHalf + 1, 2 * PlazaHalf + 1) };
            var mouths = new List<(int X, int Y)>();
            // The mouth: a room of seven, a dark crack in its middle where the monsters come out.
            void Mouth((int X, int Y) at)
            {
                Box(at.X - 3, at.Y - 3, 7, 7);
                rooms.Add((at.X - 3, at.Y - 3, 7, 7));
                mouths.Add(at);
            }

            switch (shape)
            {
                case RiftShape.Cross:
                    Box(cx - PlazaHalf, cy - PlazaHalf, 2 * PlazaHalf + 1, 2 * PlazaHalf + 1);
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
                        Mouth(At(length, jog));
                    }
                    break;

                case RiftShape.Canyon:
                {
                    // Two canyons, north and south; each forks halfway out into two arms that wind to a mouth. The mouths
                    // open one in each canyon first (north-west, south-east), then the other arms.
                    Box(cx - PlazaHalf, cy - PlazaHalf, 2 * PlazaHalf + 1, 2 * PlazaHalf + 1);
                    var arms = new List<((int X, int Y) Mouth, (int X, int Y) Fork)>();
                    var forks = new (int X, int Y)[2];
                    for (int side = 0; side < 2; side++)
                    {
                        int sy = side == 0 ? 1 : -1;
                        int width = random.Next(4, 7);
                        var fork = (cx + random.Next(-6, 7), cy + sy * random.Next(22, 27));
                        forks[side] = fork;
                        // In from the fork to the square, with a bend.
                        var bend = (cx + random.Next(-8, 9), cy + sy * (PlazaHalf + 6));
                        Way(fork, bend, width);
                        Way(bend, (cx, cy + sy * PlazaHalf), width);
                        foreach (int sx in new[] { -1, 1 })
                        {
                            var mouth = (cx + sx * random.Next(20, 27), cy + sy * random.Next(42, 48));
                            // Out from the fork to the mouth by two winding legs.
                            var mid = ((fork.Item1 + mouth.Item1) / 2 + random.Next(-7, 8), (fork.Item2 + mouth.Item2) / 2 + random.Next(-4, 5));
                            int armWidth = random.Next(4, 6);
                            Way(fork, mid, armWidth);
                            Way(mid, mouth, armWidth);
                            arms.Add((mouth, fork));
                        }
                    }
                    // arms: [north west, north east, south west, south east] → open NW, SE, NE, SW.
                    foreach (int i in new[] { 0, 3, 1, 2 }) Mouth(arms[i].Mouth);
                    break;
                }

                case RiftShape.Islands:
                {
                    // A lake fills the slot; the tower's island in the middle, three bridges out to the mouths' islands,
                    // each bridge with a landing halfway to build on.
                    int lake = DungeonPocket.Inner / 2 - 3;
                    Disc(cx, cy, lake, TileType.Water);
                    Disc(cx, cy, PlazaHalf + 4, TileType.Floor);
                    int turn = random.Next(0, 360);
                    for (int i = 0; i < 3; i++)
                    {
                        // In whole numbers (WholeTrig), so that the islands lie the same on every device.
                        int angle = turn + i * 120 + random.Next(-15, 16);
                        int length = random.Next(MinLength + 2, MaxLength - 3);
                        var mouth = (cx + WholeTrig.Cos(angle, length), cy + WholeTrig.Sin(angle, length));
                        var landing = (cx + WholeTrig.Cos(angle, length, 55), cy + WholeTrig.Sin(angle, length, 55));
                        int width = random.Next(4, 6);
                        Way((cx, cy), mouth, width);
                        Disc(landing.Item1, landing.Item2, random.Next(4, 6), TileType.Floor);
                        Disc(mouth.Item1, mouth.Item2, 6, TileType.Floor);
                        Mouth(mouth);
                    }
                    break;
                }

                case RiftShape.Ring:
                {
                    // A court round the tower inside a round castle wall; four gates on the diagonals. The ways come in
                    // from the four sides to a yard outside the wall and walk round it to a gate.
                    int inner = PlazaHalf + 5, wall = inner + 2, yard = wall + 6;
                    Disc(cx, cy, yard, TileType.Floor);
                    for (int y = cy - wall; y <= cy + wall; y++)
                        for (int x = cx - wall; x <= cx + wall; x++)
                        {
                            int d2 = (x - cx) * (x - cx) + (y - cy) * (y - cy);
                            if (d2 > inner * inner && d2 <= wall * wall) Put(x, y, TileType.CastleWall);
                        }
                    for (int g = 0; g < 4; g++)
                    {
                        int gx = g == 0 || g == 3 ? 1 : -1, gy = g < 2 ? 1 : -1;
                        Way((cx + gx * (inner * 6 / 10), cy + gy * (inner * 6 / 10)), (cx + gx * ((wall + 2) * 7 / 10), cy + gy * ((wall + 2) * 7 / 10)), 4);
                    }
                    foreach (var (dx, dy) in Ways)
                    {
                        int length = random.Next(MinLength, MaxLength + 1);
                        int width = random.Next(4, 7);
                        int side = random.Next(-5, 6);
                        var mouth = (cx + dx * length - dy * side, cy + dy * length + dx * side);
                        var mid = (cx + dx * (yard + (length - yard) / 2) - dy * random.Next(-6, 7), cy + dy * (yard + (length - yard) / 2) + dx * random.Next(-6, 7));
                        Way((cx + dx * (yard - 2), cy + dy * (yard - 2)), mid, width);
                        Way(mid, mouth, width);
                        Mouth(mouth);
                    }
                    break;
                }
            }

            // The tower: two by two in the middle. Torches round it.
            var tower = (X: cx - 1, Y: cy - 1);
            for (int y = -PlazaHalf + 2; y <= PlazaHalf - 2; y++)
                for (int x = -PlazaHalf + 2; x <= PlazaHalf - 2; x++)
                    Floor(cx + x, cy + y);
            for (int y = 0; y < 2; y++)
                for (int x = 0; x < 2; x++)
                    map[tower.X + x, tower.Y + y] = TileType.RiftAltar;
            foreach (var (px, py) in new[] { (cx - 5, cy - 5), (cx + 5, cy - 5), (cx - 5, cy + 5), (cx + 5, cy + 5) })
                map[px, py] = TileType.Torch;
            // The door out, low on the square's left, between two gate posts.
            int doorX = cx - PlazaHalf + 2, doorY = cy - PlazaHalf + 1;
            if (shape == RiftShape.Ring || shape == RiftShape.Islands) (doorX, doorY) = (cx - 4, cy - 3);
            map[doorX - 1, doorY] = TileType.Torii;
            map[doorX + 1, doorY] = TileType.Torii;
            map[doorX, doorY] = TileType.RuneFloor;
            var layout = new DungeonLayout(TileMap.Center(cx, cy - 4), new List<(int, int)> { (doorX, doorY) }, rooms)
            {
                Biome = BiomeFor(level),
                RiftTower = tower,
                RiftMouths = mouths,
                RiftShape = shape,
            };
            return layout;
        }
    }
}
