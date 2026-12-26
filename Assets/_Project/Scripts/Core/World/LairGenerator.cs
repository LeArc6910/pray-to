using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // ---- A boss's lair (A4, Docs/BossArenas.md 5절·6절): a boss of arenas.csv lair is not met in the field. From
    // WorldGenerator.LairVersion its field arena is an antechamber with a door in its middle (DungeonGate.Lair), and
    // the door leads, as a dungeon's gate does, into a slot of the pocket above the world where this lays its arena in
    // the boss's form: a ring of lava round an island, three tiers, a ring round a shrine, a pillared chapel with its
    // corners flooded, a long throne hall, dens. Nothing in the pocket is saved; the host and a client lay the same from
    // the seed. The forms that change in the fight (A5) change only here, where nothing is kept. ----
    public static class LairGenerator
    {
        const ulong LairStream = 61;
        const ulong DressStream = 62;

        // The form a lair is laid in: the row's, or the round room.
        public static ArenaForm FormOf(BossDefinition boss) => boss?.Arena?.Shape ?? ArenaForm.Round;

        // How the ground changes with the boss's phase (A5): the moat's floor goes under the lava, the outer ring at the
        // second phase and the island's edge at the third (the way in stays stone); the void lord's ring of rock and its
        // walls go at the third, the shrine laid open.
        static List<(int Phase, int X, int Y, TileType Type, TileType From)> Shifts(TileMap map, ArenaForm form, int cx, int cy,
            Dictionary<(int X, int Y), TileType> ground, Dictionary<(int X, int Y), TileType> solid)
        {
            var shifts = new List<(int Phase, int X, int Y, TileType Type, TileType From)>();
            if (form == ArenaForm.Moat)
            {
                foreach (var (x, y) in ground.Keys.OrderBy(k => k.Y).ThenBy(k => k.X))
                {
                    if (map[x, y] == TileType.Lava || map[x, y] == TileType.StoneFloor || map.IsSolid(x, y)) continue;
                    int dx = x - cx, dy = y - cy;
                    float d = MathF.Sqrt(dx * dx + dy * dy);
                    if (Math.Abs(dx) <= 1 && dy < 0) continue;
                    if (d > 15.5f) shifts.Add((2, x, y, TileType.Lava, map[x, y]));
                    else if (d > 8.5f) shifts.Add((3, x, y, TileType.Lava, map[x, y]));
                }
            }
            else if (form == ArenaForm.Ring)
            {
                foreach (var pair in solid.OrderBy(p => p.Key.Y).ThenBy(p => p.Key.X))
                    if (pair.Value == TileType.VoidWall) shifts.Add((3, pair.Key.X, pair.Key.Y, TileType.RuneFloor, pair.Value));
            }
            else if (form == ArenaForm.Split)
            {
                // The wall between the two breaks at the second phase and leaves its ice on the floor.
                foreach (var pair in solid.OrderBy(p => p.Key.Y).ThenBy(p => p.Key.X))
                    if (pair.Value == TileType.IceColumn) shifts.Add((2, pair.Key.X, pair.Key.Y, TileType.IceFloor, pair.Value));
            }
            else if (form == ArenaForm.Isles)
            {
                // An isle with its bridge falls into the void at the last phase (World.BreakIsles), and one more from the
                // ninth awakening.
                foreach (var (x, y) in ground.Keys.OrderBy(k => k.Y).ThenBy(k => k.X))
                {
                    int dx = x - cx, dy = y - cy;
                    if (map[x, y] == TileType.BrokenPlate || dx * dx + dy * dy <= World.MiddleIsle * World.MiddleIsle) continue;
                    foreach (var (phase, isle) in new[] { (3, World.FirstToFall), (4, World.SecondToFall) })
                    {
                        var way = World.IsleOffset(isle);
                        if (Math.Abs(dx - way.X) <= World.OuterIsle + 0.5f && Math.Abs(dy - way.Y) <= World.OuterIsle + 0.5f
                            || Math.Abs(dy) <= 1 && dx * way.X > 0) shifts.Add((phase, x, y, TileType.BrokenPlate, map[x, y]));
                    }
                }
            }
            else if (form == ArenaForm.Dream)
            {
                // Both sides fall at the second phase and leave the corridor; at the third they come back a mirror with their
                // corners gone, and a ring breaks out of the middle but for four ways over (World.BreakDream).
                var all = ground.Keys.Concat(solid.Keys).OrderBy(k => k.Y).ThenBy(k => k.X).ToList();
                foreach (var (x, y) in all)
                    if (Math.Abs(x - cx) > World.DreamCorridor) shifts.Add((2, x, y, TileType.BrokenPlate, map[x, y]));
                foreach (var (x, y) in all)
                {
                    int dx = x - cx, dy = y - cy;
                    float d = MathF.Sqrt(dx * dx + dy * dy);
                    float off = (MathF.Atan2(dy, dx) * 180 / MathF.PI + 360) % 90;
                    bool hole = d >= World.DreamHoleIn && d <= World.DreamHoleOut && Math.Min(off, 90 - off) > World.DreamBridge;
                    if (hole) shifts.Add((3, x, y, TileType.BrokenPlate, map[x, y]));
                    else if (Math.Abs(dx) > World.DreamCorridor ? d <= World.DreamHalf + 0.5f : map[x, y] == TileType.Pillar)
                        shifts.Add((3, x, y, TileType.RuneFloor, Math.Abs(dx) > World.DreamCorridor ? TileType.BrokenPlate : map[x, y]));
                }
            }
            return shifts;
        }

        public static (DungeonLayout Layout, ArenaShape Shape) Lay(TileMap map, int slot, ulong seed, BossDefinition boss)
        {
            DungeonPocket.Clear(map, slot);
            var random = new GameRandom(seed, LairStream);
            var (ix, iy) = DungeonPocket.Inside(map, slot);
            int inner = DungeonPocket.Inner;
            int cx = ix + inner / 2, cy = iy + inner / 2 + 6;
            var ground = new Dictionary<(int X, int Y), TileType>();
            var solid = new Dictionary<(int X, int Y), TileType>();
            void Put(int dx, int dy, TileType type) => ground[(cx + dx, cy + dy)] = type;
            void Block(int dx, int dy, TileType type)
            {
                ground.Remove((cx + dx, cy + dy));
                solid[(cx + dx, cy + dy)] = type;
            }
            void Disc(int x, int y, float radius, TileType type)
            {
                int r = (int)MathF.Ceiling(radius);
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                        if (dx * dx + dy * dy <= radius * radius) Put(x + dx, y + dy, type);
            }
            var kind = boss?.Arena?.Kind ?? ArenaKind.Plain;
            var form = FormOf(boss);
            // Where the way in meets the arena (its lowest open tile on the middle's column) and the middle it sleeps at.
            int middleY = 0;
            switch (form)
            {
                case ArenaForm.Moat:
                {
                    // An island, a ring of lava round it and a ring of floor round that; four bridges of stone over the
                    // lava, one of them from the way in.
                    for (int dy = -19; dy <= 19; dy++)
                        for (int dx = -19; dx <= 19; dx++)
                        {
                            float d = MathF.Sqrt(dx * dx + dy * dy);
                            if (d <= 11.5f) Put(dx, dy, TileType.Floor);
                            else if (d <= 15.5f) Put(dx, dy, TileType.Lava);
                            else if (d <= 18.5f) Put(dx, dy, TileType.Floor);
                        }
                    float turn = random.Next(8) * MathF.PI / 16;
                    for (int k = 0; k < 4; k++)
                    {
                        var way = k == 0 ? new Vec2(0, -1) : Vec2.FromAngle(turn + k * MathF.PI / 2);
                        for (float s = 11; s <= 16; s += 0.5f)
                            for (int o = -1; o <= 0; o++)
                            {
                                var at = way * s + new Vec2(-way.Y, way.X) * (o + 0.5f);
                                int x = (int)MathF.Round(at.X), y = (int)MathF.Round(at.Y);
                                if (ground.TryGetValue((cx + x, cy + y), out var was) && was == TileType.Lava) Put(x, y, TileType.StoneFloor);
                            }
                    }
                    break;
                }
                case ArenaForm.Tiers:
                {
                    // Three tiers one above another, ledges of rock between them with stairs at their ends and a bridge of
                    // web across their middles.
                    int half = 11 + random.Next(2);
                    for (int dy = -12; dy <= 12; dy++)
                        for (int dx = -half; dx <= half; dx++) Put(dx, dy, TileType.Floor);
                    foreach (int ledge in new[] { -4, 4 })
                        for (int dx = -half; dx <= half; dx++)
                        {
                            // Stairs four wide at both ends, a bridge of web five wide in the middle, rock between.
                            if (Math.Abs(dx) > half - 4) continue;
                            if (Math.Abs(dx) <= 2)
                            {
                                Put(dx, ledge, TileType.Cobweb);
                                continue;
                            }
                            Block(dx, ledge, TileType.Wall);
                        }
                    middleY = 0;
                    break;
                }
                case ArenaForm.Ring:
                {
                    // A round hall with a broken ring of rock round a shrine in its middle, and three walls running in
                    // from the edge, so the way round is never seen whole.
                    Disc(0, 0, 15.5f, TileType.Floor);
                    for (int dy = -6; dy <= 6; dy++)
                        for (int dx = -6; dx <= 6; dx++)
                        {
                            float d = MathF.Sqrt(dx * dx + dy * dy);
                            if (d < 4.2f || d > 5.8f) continue;
                            float a = MathF.Atan2(dy, dx) * 180 / MathF.PI;
                            float off = ((a + 360) % 90) - 45;
                            if (MathF.Abs(off) > 12) Block(dx, dy, TileType.VoidWall);
                        }
                    foreach (float a in new[] { 30f, 150f, 210f, 330f })
                    {
                        var way = Vec2.FromAngle(a * MathF.PI / 180);
                        for (float s = 9.5f; s <= 15.5f; s += 0.5f) Block((int)MathF.Round(way.X * s), (int)MathF.Round(way.Y * s), TileType.VoidWall);
                    }
                    Disc(0, 0, 2.2f, TileType.RuneFloor);
                    break;
                }
                case ArenaForm.Gorge:
                {
                    // A long throne hall from the way in to the throne, a row of pillars down either side.
                    for (int dy = -15; dy <= 15; dy++)
                        for (int dx = -6; dx <= 6; dx++) Put(dx, dy, Math.Abs(dx) <= 1 ? TileType.ArenaCarpet : TileType.Floor);
                    for (int dy = -12; dy <= 12; dy += 4)
                    {
                        Block(-4, dy, TileType.Pillar);
                        Block(4, dy, TileType.Pillar);
                    }
                    Block(0, 15, TileType.Throne);
                    break;
                }
                case ArenaForm.Warren:
                {
                    // A middle room and three dens, joined by tunnels three wide.
                    Disc(0, 0, 6.6f, TileType.Floor);
                    var dens = new[] { (0, 11), (10, 3 + random.Next(3)), (-10, 3 + random.Next(3)) };
                    foreach (var (x, y) in dens)
                    {
                        Disc(x, y, 4.6f, TileType.Floor);
                        int steps = Math.Max(Math.Abs(x), Math.Abs(y));
                        for (int i = 0; i <= steps; i++)
                        {
                            int px = x * i / steps, py = y * i / steps;
                            for (int oy = -1; oy <= 1; oy++)
                                for (int ox = -1; ox <= 1; ox++) Put(px + ox, py + oy, TileType.Floor);
                        }
                    }
                    foreach (var (x, y) in dens) Block(x + 2, y + 2, TileType.OrePile);
                    break;
                }
                case ArenaForm.Pillars:
                {
                    // A square chapel, pillars round its middle, its four corners flooded.
                    int h = 13;
                    for (int dy = -h; dy <= h; dy++)
                        for (int dx = -h; dx <= h; dx++) Put(dx, dy, TileType.Floor);
                    foreach (int sx in new[] { -1, 1 })
                        foreach (int sy in new[] { -1, 1 })
                            for (int dy = 0; dy <= 5; dy++)
                                for (int dx = 0; dx <= 5; dx++)
                                    if (dx * dx + dy * dy <= 22) Put(sx * (h - dx), sy * (h - dy), TileType.ShallowWater);
                    int step = 7;
                    for (int i = -1; i <= 1; i++)
                        for (int j = -1; j <= 1; j++)
                        {
                            if (i == 0 && j == 0) continue;
                            for (int o = 0; o <= 1; o++)
                                for (int p = 0; p <= 1; p++) Block(i * step + o - (i < 0 ? 1 : 0), j * step + p - (j < 0 ? 1 : 0), TileType.Pillar);
                        }
                    Block(0, h, TileType.Throne);
                    break;
                }
                case ArenaForm.Split:
                {
                    // A wide hall before the black castle's gate, a wall of ice down its middle that shots go through
                    // (World.IceBetween): open below, where the way comes in, and above, before the gate.
                    for (int dy = -SplitHalfH; dy < SplitHalfH; dy++)
                        for (int dx = -SplitHalfW; dx <= SplitHalfW; dx++) Put(dx, dy, TileType.Floor);
                    for (int dy = -SplitHalfH + SplitGap; dy < SplitHalfH - SplitGap - 2; dy++) Block(0, dy, TileType.IceColumn);
                    break;
                }
                case ArenaForm.Dial:
                {
                    // A clock's face: a round hall, its twelve number plates let into the floor, the outermost
                    // three tiles the moving ring of teeth (World.BossBelt.cs), kept clear.
                    Disc(0, 0, World.BeltOuter, TileType.Floor);
                    for (int hour = 0; hour < World.DialPlates; hour++)
                    {
                        var at = World.DialSpot(new Vec2(0.5f, 0.5f), hour);
                        Put(TileMap.Cell(at.X), TileMap.Cell(at.Y), TileType.ArenaInlay);
                    }
                    break;
                }
                case ArenaForm.Isles:
                {
                    // A middle isle and four round it over the void, joined by bridges three wide; the way in comes over
                    // the lowest.
                    Disc(0, 0, World.IslesSpan - 0.5f, TileType.BrokenPlate);
                    Disc(0, 0, World.MiddleIsle, TileType.Floor);
                    for (int isle = 0; isle < 4; isle++)
                    {
                        var at = World.IsleOffset(isle);
                        int x = (int)MathF.Round(at.X), y = (int)MathF.Round(at.Y);
                        Disc(x, y, World.OuterIsle, TileType.Floor);
                        for (int s = 0; s <= (int)World.IsleReach; s++)
                            for (int o = -1; o <= 1; o++) Put(Math.Sign(x) * s + (x == 0 ? o : 0), Math.Sign(y) * s + (y == 0 ? o : 0), TileType.Floor);
                    }
                    for (int dy = -(int)World.IslesSpan; dy <= -(int)World.IsleReach; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                            if (ground.ContainsKey((cx + dx, cy + dy))) Put(dx, dy, TileType.Floor);
                    break;
                }
                case ArenaForm.Dream:
                {
                    // A square throne hall, a carpet from the way in to the throne, eight pillars round its middle.
                    int h = World.DreamHalf;
                    for (int dy = -h; dy <= h; dy++)
                        for (int dx = -h; dx <= h; dx++) Put(dx, dy, Math.Abs(dx) <= 1 ? TileType.ArenaCarpet : TileType.Floor);
                    for (int i = -1; i <= 1; i++)
                        for (int j = -1; j <= 1; j++)
                        {
                            if (i == 0) continue;
                            for (int o = 0; o <= 1; o++)
                                for (int p = 0; p <= 1; p++) Block(i * (9 + o), j * 7 + p - (j < 0 ? 1 : 0), TileType.Pillar);
                        }
                    Block(0, h, TileType.Throne);
                    break;
                }
                default:
                    // The crater is the widest of the round ones (EB8): what lies in it is ten tiles long.
                    Disc(0, 0, kind == ArenaKind.Crater || kind == ArenaKind.Lakebed ? World.CraterReach + 0.5f : 10.5f, TileType.Floor);
                    if (kind == ArenaKind.Sanctum)
                    {
                        // The court's circle of inlaid stone, within the lamps. The seal in its middle is the screen's.
                        for (int dy = -6; dy <= 6; dy++)
                            for (int dx = -6; dx <= 6; dx++)
                                if (MathF.Abs(MathF.Sqrt(dx * dx + dy * dy) - 5) < 0.5f) Put(dx, dy, TileType.ArenaInlay);
                    }
                    break;
            }

            // The arena on the map.
            foreach (var pair in ground) map[pair.Key.X, pair.Key.Y] = pair.Value;
            foreach (var pair in solid) map[pair.Key.X, pair.Key.Y] = pair.Value;
            // A little of its idea on the floor (the isles bare: a rune stone there read as a sign over the warnings).
            foreach (var key in ground.Keys.ToList())
            {
                if (kind == ArenaKind.Clock || kind == ArenaKind.Clearing || kind == ArenaKind.Rot || kind == ArenaKind.Sanctum || kind == ArenaKind.Isles || kind == ArenaKind.Dream || kind == ArenaKind.Crater || kind == ArenaKind.Lakebed || map[key.X, key.Y] != TileType.Floor || !random.Chance(kind == ArenaKind.Gate ? 0.2f : 0.09f)) continue;
                var pattern = kind switch
                {
                    ArenaKind.Web => TileType.Cobweb,
                    ArenaKind.Altar => TileType.RuneFloor,
                    ArenaKind.Caldera => TileType.Fissure,
                    ArenaKind.Dojo => TileType.Petals,
                    // The twins' halves: rimed on Frost's side, cracked and glowing on Ember's.
                    ArenaKind.Gate => key.X < cx ? TileType.IceFloor : key.X > cx ? TileType.Fissure : TileType.ArenaInlay,
                    _ => TileType.ArenaInlay,
                };
                map[key.X, key.Y] = pattern;
            }

            Dress(map, kind, cx, cy, ground, new GameRandom(seed, DressStream));

            // The way in: from a room low in the slot, a tunnel three wide straight up to the arena.
            int lowest = ground.Keys.Where(k => Math.Abs(k.X - cx) <= 1).Min(k => k.Y);
            // Close under the arena, so one who falls and gets up at the way in is soon back in the fight.
            int roomTop = Math.Max(iy + 12, lowest - 4), roomBottom = roomTop - 8;
            var entryRoom = (Left: cx - 5, Bottom: roomBottom, W: 11, H: roomTop - roomBottom + 1);
            for (int y = roomBottom; y <= roomTop; y++)
                for (int x = cx - 5; x <= cx + 5; x++) map[x, y] = TileType.Floor;
            for (int y = roomTop; y < lowest; y++)
                for (int x = cx - 1; x <= cx + 1; x++)
                    if (!ground.ContainsKey((x, y))) map[x, y] = TileType.Floor;
            // Its door out, between two posts, and torches.
            int doorY = roomBottom + 1;
            map[cx - 1, doorY] = TileType.Torii;
            map[cx + 1, doorY] = TileType.Torii;
            map[cx, doorY] = TileType.RuneFloor;
            map[cx - 5, roomTop] = TileType.Torch;
            map[cx + 5, roomTop] = TileType.Torch;

            // The wall of ice is part of the arena: it breaks. So is the void between the isles: the devourer swims over it.
            var tiles = ground.Keys.Where(k => !map.IsSolid(k.X, k.Y) || map[k.X, k.Y] == TileType.Lava || map[k.X, k.Y] == TileType.BrokenPlate)
                .Concat(solid.Where(p => p.Value == TileType.IceColumn).Select(p => p.Key)).ToList();
            var middle = TileMap.Center(cx, cy + middleY);
            var shape = ArenaShape.Mask(form == ArenaForm.Round ? ArenaForm.Round : form, middle, tiles);
            int minX = ground.Keys.Min(k => k.X), maxX = ground.Keys.Max(k => k.X), minY = ground.Keys.Min(k => k.Y), maxY = ground.Keys.Max(k => k.Y);
            var rooms = new List<(int Left, int Bottom, int W, int H)> { entryRoom, (minX, minY, maxX - minX + 1, maxY - minY + 1) };
            var layout = new DungeonLayout(TileMap.Center(cx, roomBottom + 4), new List<(int X, int Y)> { (cx, doorY) }, rooms);
            layout.Shifts = Shifts(map, form, cx, cy, ground, solid);
            return (layout, shape);
        }

        // The split hall's size each way from its middle, and the openings below and above its wall (the upper two more).
        const int SplitHalfW = 14, SplitHalfH = 10, SplitGap = 4;

        static readonly (int X, int Y)[] Round8 = { (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1), (0, -1), (1, -1) };

        // What its gimmick tells of (BE4, Docs/BossEncounters.md 4절), stood along the lair's edge: on floor with rock,
        // lava or water beside it, away from the way in and the middle, never two close, and only where the open tiles
        // round it stay one run (so nothing is shut off).
        static void Dress(TileMap map, ArenaKind kind, int cx, int cy, Dictionary<(int X, int Y), TileType> ground, GameRandom random)
        {
            bool Open(int x, int y) => ground.ContainsKey((x, y)) && !map.IsSolid(x, y) && map[x, y] != TileType.Lava && map[x, y] != TileType.BrokenPlate;
            bool Edge(int x, int y)
            {
                if (!Open(x, y) || map[x, y] == TileType.StoneFloor || map[x, y] == TileType.ShallowWater) return false;
                int dx = x - cx, dy = y - cy;
                if (dx * dx + dy * dy < 36 || Math.Abs(dx) <= 3 && dy < -4) return false;
                bool beside = false;
                foreach (var (ax, ay) in Round8)
                {
                    var t = map[x + ax, y + ay];
                    if (t == TileType.StoneFloor) return false;
                    if (ax != 0 && ay != 0) continue;
                    if (map.IsSolid(x + ax, y + ay) || t == TileType.Lava || t == TileType.BrokenPlate || t == TileType.Water || t == TileType.ShallowWater) beside = true;
                }
                if (!beside) return false;
                int runs = 0;
                for (int i = 0; i < 8; i++)
                {
                    var (ax, ay) = Round8[i];
                    if (ax != 0 && ay != 0 || !Open(x + ax, y + ay)) continue;
                    var (bx, by) = Round8[(i + 6) % 8];
                    var (px, py) = Round8[(i + 7) % 8];
                    // The run reaches round from the side before unless that side is shut, or the corner between is.
                    if (!Open(x + bx, y + by) || !Open(x + px, y + py)) runs++;
                }
                return runs <= 1;
            }
            var placed = new List<(int X, int Y)>();
            void Stand(int count, TileType type)
            {
                var spots = ground.Keys.Where(k => Edge(k.X, k.Y)).OrderBy(k => k.Y).ThenBy(k => k.X).ToList();
                for (int tries = 0; tries < count * 20 && count > 0 && spots.Count > 0; tries++)
                {
                    var at = spots[random.Next(spots.Count)];
                    if (placed.Any(p => Math.Abs(p.X - at.X) <= 2 && Math.Abs(p.Y - at.Y) <= 2) || !Edge(at.X, at.Y)) continue;
                    map[at.X, at.Y] = type;
                    placed.Add(at);
                    count--;
                }
            }
            switch (kind)
            {
                case ArenaKind.Chapel:
                    // The wraith's candlesticks: the lanterns it lights in their order stand among these.
                    Stand(6, TileType.Lantern);
                    break;
                case ArenaKind.Caldera:
                    // The chains that held the titan, their posts left in the floor.
                    Stand(6, TileType.ChainPost);
                    break;
                case ArenaKind.Mine:
                    // The miners' props holding up the dens, a cart left on its side.
                    Stand(5, TileType.PitProp);
                    Stand(1, TileType.TippedCart);
                    break;
                case ArenaKind.Altar:
                    // Unlit lamps round the hall, as the three it is called with.
                    Stand(5, TileType.UnlitLamp);
                    break;
                case ArenaKind.Hall:
                    // The empty armour the black knight's men left.
                    Stand(6, TileType.ArmorStand);
                    break;
                case ArenaKind.Web:
                    // The silk mother's urns along the walls, and those she wrapped.
                    Stand(5, TileType.BrokenUrn);
                    Stand(3, TileType.Cocoon);
                    break;
                case ArenaKind.Gate:
                    Stand(6, TileType.IceSpike);
                    Stand(4, TileType.IceCrystals);
                    break;
                case ArenaKind.Isles:
                    // What is left of the ones who built the door.
                    Stand(3, TileType.Statue);
                    Stand(3, TileType.VoidCrystal);
                    break;
                case ArenaKind.Dream:
                    // The empty armour of a guard that is long gone, and candles nobody lit.
                    Stand(6, TileType.ArmorStand);
                    Stand(6, TileType.Lantern);
                    break;
                case ArenaKind.Clearing:
                    // Behind the hero's hut (EB2): his fence, the wood he splits, the rack his practice swords stand on.
                    Stand(6, TileType.Fence);
                    Stand(3, TileType.Woodpile);
                    Stand(1, TileType.WeaponRack);
                    break;
                case ArenaKind.Rot:
                    // What his rats have left of the forest (EB4): tall caps, shelved stumps, the banners of his host.
                    Stand(5, TileType.PillarCap);
                    Stand(4, TileType.ShelfStump);
                    Stand(2, TileType.DemonBanner);
                    Stand(3, TileType.Bones);
                    break;
                case ArenaKind.Sanctum:
                    // What is left of the ones who wrote its god's name (EB10).
                    Stand(4, TileType.Statue);
                    Stand(4, TileType.BrokenUrn);
                    break;
                case ArenaKind.Crater:
                    // What the falling star threw up about the hole it made (EB8).
                    Stand(6, TileType.Boulder);
                    Stand(4, TileType.VoidCrystal);
                    Stand(3, TileType.Bones);
                    break;
                case ArenaKind.Lakebed:
                    // What the lake took down with it (EB9).
                    Stand(5, TileType.Boulder);
                    Stand(4, TileType.Bones);
                    Stand(3, TileType.BrokenUrn);
                    break;
            }
        }
    }
}
