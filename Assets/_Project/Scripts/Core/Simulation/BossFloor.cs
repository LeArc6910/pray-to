using System;
using System.Collections.Generic;

namespace Game.Core
{
    // What a boss's fight does to the ground itself, tile by tile (Docs/BossRework.md 4.5): kept apart from the marks, which
    // are few and round, and sent as it is (BossFloorMessage), four bits a tile. A tile has one thing the matter with it.
    public sealed class BossFloor
    {
        public const byte Clean = 0;
        // Rotten (the plague marshal): walked through slowly, and it bites (World.PlagueMarshal.cs).
        public const byte Rotten = 1;
        // Swallowed (the void devourer): a hole over the void (World.VoidDevourer.Holes.cs).
        public const byte Swallowed = 2;
        // The pair of the gate's colours (World.BossTwin.Marks.cs): they cool by themselves, and take the other's brand off.
        public const byte Frost = 3;
        public const byte Embers = 4;
        // Split by the black knight's hammer (World.BlackKnight.cs): harmless to walk on till a later blow tears it open.
        public const byte Cracked = 5;
        // A split of his that has been run along already: it lies there, dark, for the rest of the fight.
        public const byte Riven = 7;
        // A peg of the silk mother's, a thread running from it to whoever is nearest (World.SilkMother.cs).
        public const byte Silk = 6;
        // Cut through and not yet come apart (the shrine samurai): nothing by itself (World.ShrineSamurai.cs).
        public const byte Severed = 8;
        // Dug (the vein eater): the furrow of a tunnel of his that stands open (World.VeinEater.cs).
        public const byte Dug = 9;
        // Never on the floor itself: a mark spared behind the lava titan's stones (World.LavaTitan.cs, Hazard.SparedOn).
        public const byte Shaded = 10;
        // Under the tide serpent's water (World.TideSerpent.cs): harmless by itself, it tells where the next blow comes from.
        public const byte Tide = 11;
        // A star the void devourer spat lies in a hole to be stood on, and begins to sink (World.VoidDevourer.Stars.cs).
        public const byte Starry = 12;
        public const byte Sinking = 13;

        readonly byte[] _cells;
        // The tiles that are ground of the arena at all.
        readonly bool[] _ground;

        internal BossFloor(int boss, int left, int bottom, int width, int height, Func<int, int, bool> ground)
        {
            Boss = boss;
            Left = left;
            Bottom = bottom;
            Width = width;
            Height = height;
            _cells = new byte[width * height];
            _ground = new bool[width * height];
            for (int i = 0; i < _ground.Length; i++)
                if (_ground[i] = ground(left + i % width, bottom + i / width)) Ground++;
        }

        // As the network brings it.
        internal BossFloor(int boss, int left, int bottom, int width, int height, byte[] packed)
        {
            Boss = boss;
            Left = left;
            Bottom = bottom;
            Width = width;
            Height = height;
            _cells = new byte[width * height];
            for (int i = 0; i < _cells.Length; i++)
            {
                _cells[i] = (byte)(packed[i / 2] >> i % 2 * 4 & 15);
                if (_cells[i] != Clean) Spoilt++;
            }
        }

        public int Boss { get; }
        public int Left { get; }
        public int Bottom { get; }
        public int Width { get; }
        public int Height { get; }
        // How many tiles are ground, and how many of those are not clean.
        public int Ground { get; }
        public int Spoilt { get; private set; }
        // Goes up with every tile that changes.
        public int Version { get; private set; }
        internal int Sent { get; set; }

        public byte At(int x, int y) => x < Left || y < Bottom || x >= Left + Width || y >= Bottom + Height ? Clean : _cells[(y - Bottom) * Width + x - Left];

        public byte At(Vec2 at) => At((int)MathF.Floor(at.X), (int)MathF.Floor(at.Y));

        // Whether it is ground that can be spoilt at all.
        internal bool Holds(int x, int y) => x >= Left && y >= Bottom && x < Left + Width && y < Bottom + Height && _ground[(y - Bottom) * Width + x - Left];

        internal bool Set(int x, int y, byte value)
        {
            if (x < Left || y < Bottom || x >= Left + Width || y >= Bottom + Height) return false;
            int i = (y - Bottom) * Width + x - Left;
            if (!_ground[i] || _cells[i] == value) return false;
            if (_cells[i] == Clean) Spoilt++;
            if (value == Clean) Spoilt--;
            _cells[i] = value;
            Version++;
            return true;
        }

        // The tiles whose middles are held by something, in order.
        internal List<(int X, int Y)> Within(Func<Vec2, bool> held)
        {
            var tiles = new List<(int, int)>();
            for (int i = 0; i < _ground.Length; i++)
                if (_ground[i] && held(TileMap.Center(Left + i % Width, Bottom + i / Width))) tiles.Add((Left + i % Width, Bottom + i / Width));
            return tiles;
        }

        // Four bits a tile: in two, embers (4) spilled over into the next tile as rot.
        internal static int PackedLength(int tiles) => (tiles + 1) / 2;

        public byte[] Pack()
        {
            var packed = new byte[PackedLength(_cells.Length)];
            for (int i = 0; i < _cells.Length; i++) packed[i / 2] |= (byte)(_cells[i] << i % 2 * 4);
            return packed;
        }
    }
}
