using System;
using Game.Core;

namespace Game.Client
{
    // The towns' towers, castle walls and palisades in each biome's look (묶음 T5 of Docs/TownLayout.md). A wall piece
    // is the plain one (Wall: the same size, outlines and joins for the sixteen sides) in the look's stone or timber,
    // with the look's marks laid over it: snow and icicles, plaster and beam ends, iron bands and embers.
    static partial class PropArt
    {
        static PixelImage DrawTownWall(TileType type, int sides, TownLook look)
        {
            bool castle = type == TileType.CastleWall;
            if (!castle && type != TileType.TimberWall) return null;
            switch (look)
            {
                case TownLook.Frost: return castle ? FrostCastleWall(sides) : FrostPalisade(sides);
                case TownLook.Desert: return castle ? DesertCastleWall(sides) : DesertPalisade(sides);
                case TownLook.Ember: return castle ? EmberCastleWall(sides) : EmberPalisade(sides);
                default: return null;
            }
        }

        const int WallFace = 8;

        // Paints over a wall piece: its top face (rows below the merlons) and its front face, by what each brush gives
        // (null keeps the plain pixel). The outlines stay; the foot's and the joined end's shade is laid again.
        static PixelImage OverWall(PixelImage wall, int sides, bool merlons, Func<int, int, Rgba?> top, Func<int, int, Rgba?> face, Func<int, int, Rgba?> merlon = null)
        {
            bool n = (sides & 1) != 0, e = (sides & 2) != 0;
            for (int y = 0; y < T + WallFace; y++)
            {
                for (int x = 0; x < T; x++)
                {
                    if (Same(wall[x, y], Ink)) continue;
                    if (y < T)
                    {
                        bool onMerlon = merlons && !n && y < 3;
                        var c = onMerlon ? merlon?.Invoke(x, y) : top(x, y);
                        if (c is Rgba color) wall[x, y] = color;
                    }
                    else
                    {
                        int row = y - T;
                        if (!(face(x, row) is Rgba color)) continue;
                        bool glow = Same(color, ForgeLight) || Same(color, ForgeDeep) || Same(color, ForgeCore);
                        if (row >= WallFace - 2 && !glow) color = color.Scale(0.8f);
                        if (e && x == T - 1) color = color.Scale(0.92f);
                        wall[x, y] = color;
                    }
                }
            }
            return wall;
        }

        // Cut ice: drifts of snow on the walk's blocks, snow on the merlons, icicles down the face.
        static PixelImage FrostCastleWall(int sides) => OverWall(Wall(sides, IceBlock, castle: true), sides, true,
            (x, y) =>
            {
                int offset = y / 4 % 2 == 0 ? 0 : 4;
                if (y % 4 == 3 || (x + offset) % 8 == 7) return IceBlock.Shade.Mix(IceBlock.Main, 0.4f);
                // Snow lies in drifts on the blocks, the ice showing between.
                float drift = PixelNoise.Value(x / 2, y / 2, 71);
                return drift < 0.3f ? SnowLie.Light : drift < 0.45f ? SnowLie.Main : IceBlock.Main.Mix(IceBlock.Light, 0.4f);
            },
            (x, row) =>
            {
                uint hash = PixelNoise.Hash(x, 3, 73);
                int length = hash % 3 == 0 ? 1 + (int)(hash / 3 % 3) : 0;
                if (row < length) return row == length - 1 ? FrostCore : ClearIce.Light;
                if (row == 0) return IceBlock.Shade;
                bool joint = row == 4 || (x + (row < 4 ? 0 : 4)) % 8 == 7;
                if (joint) return IceBlock.Shade;
                if (row == 1 || row == 5) return IceBlock.Light;
                return (x + row * 3) % 8 == 2 && row == 2 ? FrostCore : IceBlock.Main;
            },
            (x, y) => x % 6 < 4 ? (y == 0 ? SnowLie.Light : y == 1 ? SnowLie.Main : IceBlock.Main) : (y == 2 ? IceBlock.Light : IceBlock.Shade));

        // Rimed logs: snow along their tops, frost down from the top of the face, an icicle here and there.
        static PixelImage FrostPalisade(int sides) => OverWall(Wall(sides, RimedLog, castle: false), sides, false,
            (x, y) => x % 4 == 3 ? RimedLog.Main.Mix(SnowLie.Shade, 0.5f) : PixelNoise.Hash(x, y, 77) % 5 == 0 ? SnowLie.Light : SnowLie.Main,
            (x, row) =>
            {
                uint hash = PixelNoise.Hash(x, 5, 79);
                if (hash % 5 == 0 && row < 2) return row == 1 ? FrostCore : ClearIce.Light;
                bool seam = x % 4 == 3;
                if (row == 0) return seam ? RimedLog.Shade : RimedLog.Light.Mix(FrostGlow, 0.45f);
                if (row == 1 && !seam) return RimedLog.Main.Mix(FrostGlow, 0.25f);
                if (seam) return RimedLog.Dark;
                return x % 4 == 0 ? RimedLog.Light.Mix(RimedLog.Main, 0.5f) : RimedLog.Main;
            });

        // Mud brick: a plastered walk, rounded merlons, the face plastered smooth with beam ends and a patch of brick.
        static PixelImage DesertCastleWall(int sides) => OverWall(Wall(sides, Adobe, castle: true), sides, true,
            (x, y) =>
            {
                if (PixelNoise.Value(x / 3, y / 3, 81) < 0.22f) return Adobe.Main.Mix(Adobe.Light, 0.5f);
                return y % 8 == 7 ? Adobe.Main : Adobe.Light;
            },
            (x, row) =>
            {
                if (row == 0) return Adobe.Shade;
                if ((x == 3 || x == 4 || x == 11 || x == 12) && (row == 2 || row == 3)) return row == 2 ? DarkWood.Light : DarkWood.Main;
                if (row == 5 && x >= 6 && x <= 9) return Sandstone.Shade;
                if (row == 6 && x >= 7 && x <= 9) return Sandstone.Main;
                return PixelNoise.Value(x / 4, row / 3, 83) < 0.3f ? Adobe.Main.Mix(Adobe.Light, 0.35f) : Adobe.Main;
            },
            (x, y) => x % 6 < 4 ? (y == 0 ? (x % 6 == 0 || x % 6 == 3 ? Adobe.Main : Adobe.Light.Mix(Rgba.White, 0.3f)) : y == 1 ? Adobe.Light : Adobe.Main) : (y == 2 ? Adobe.Light : Adobe.Shade));

        // Palm trunks lashed with rope: ringed bark, the trunks' cut tops.
        static PixelImage DesertPalisade(int sides) => OverWall(Wall(sides, PalmLog, castle: false), sides, false,
            (x, y) => x % 4 == 3 ? PalmLog.Shade : (y + x / 4 * 3) % 6 == 5 ? PalmLog.Light.Mix(PalmLog.Main, 0.5f) : PalmLog.Light,
            (x, row) =>
            {
                bool seam = x % 4 == 3;
                if (row == 3) return seam ? AwningCream.Scale(0.7f) : AwningCream;
                if (row == 4) return seam ? PalmLog.Dark : PalmLog.Shade;
                if (seam) return PalmLog.Dark;
                if (row == 0) return PalmLog.Shade;
                if ((row + x / 4) % 3 == 1) return PalmLog.Shade.Mix(PalmLog.Main, 0.4f);
                return x % 4 == 0 ? PalmLog.Light.Mix(PalmLog.Main, 0.5f) : PalmLog.Main;
            });

        // Basalt: dark courses, a band of riveted iron, a seam of fire low in the face.
        static PixelImage EmberCastleWall(int sides) => OverWall(Wall(sides, BasaltBlock, castle: true), sides, true,
            (x, y) =>
            {
                int offset = y / 4 % 2 == 0 ? 0 : 4;
                if (y % 4 == 3 || (x + offset) % 8 == 7) return BasaltBlock.Shade;
                return PixelNoise.Value((x + offset) / 8, y / 4, 85) < 0.4f ? BasaltBlock.Main : BasaltBlock.Light.Mix(BasaltBlock.Main, 0.35f);
            },
            (x, row) =>
            {
                if (row == 0) return BasaltBlock.Dark;
                if (row == 2) return x % 8 == 3 ? Iron.Light : Iron.Shade;
                if (row == 3) return BasaltBlock.Dark;
                if (row == 5 && (x == 5 || x == 6 || x == 12)) return x == 6 ? ForgeLight : ForgeDeep;
                if (row == 6 && x == 6) return ForgeDeep;
                if ((x + 4) % 8 == 7 && row > 3) return BasaltBlock.Dark;
                return row == 1 || row == 4 ? BasaltBlock.Main.Mix(BasaltBlock.Light, 0.4f) : BasaltBlock.Main;
            },
            (x, y) => x % 6 < 4 ? (y == 0 ? Iron.Main : y == 1 ? BasaltBlock.Light : BasaltBlock.Main) : (y == 2 ? BasaltBlock.Main : BasaltBlock.Dark));

        // Charred stakes bound with an iron band, embers still in the cracks.
        static PixelImage EmberPalisade(int sides) => OverWall(Wall(sides, CharLog, castle: false), sides, false,
            (x, y) => x % 4 == 3 ? CharLog.Shade : x == 5 && y == 9 ? ForgeDeep : (y + x / 4 * 2) % 5 == 2 ? CharLog.Main : CharLog.Light,
            (x, row) =>
            {
                bool seam = x % 4 == 3;
                if (row == 3) return x % 4 == 1 ? Iron.Light : Iron.Shade;
                if (row == 4) return CharLog.Dark;
                if (x == 10 && row == 5) return ForgeLight;
                if (x == 10 && row == 6) return ForgeDeep;
                if (seam) return CharLog.Dark;
                if (row == 0) return CharLog.Shade;
                return x % 4 == 0 ? CharLog.Light.Mix(CharLog.Main, 0.5f) : (x + row) % 5 == 0 ? CharLog.Shade : CharLog.Main;
            });

        // ---- The tower (32 by 68): a round tower, a ring of battlement, a roof ----

        // The tower's drum with its courses, by the ramp.
        static void TowerDrum(PixelImage body, Ramp ramp, float joint)
        {
            Column(body, 3, 26, 26, 37, ramp);
            for (int y = 30; y < 62; y += 5)
                for (int x = 4; x < 28; x++)
                    if ((x + (y / 5) * 4) % 8 != 0) body[x, y] = body[x, y].Scale(joint);
                    else Rect(body, x, y - 4, 1, 4, body[x, y].Scale(joint));
        }

        static void TowerRing(PixelImage body, Ramp ramp, Rgba? cap)
        {
            LitOval(body, 16, 24, 15, 5, ramp);
            for (int x = 1; x < 31; x++)
                if (x % 5 < 3)
                {
                    Rect(body, x, 17, 1, 5, x < 10 ? ramp.Light : x > 24 ? ramp.Shade : ramp.Main);
                    if (cap is Rgba c) body[x, 17] = x > 24 ? c.Scale(0.85f) : c;
                }
        }

        static void TowerCone(PixelImage body, Func<int, int, float, Rgba> color)
        {
            for (int y = 2; y < 22; y++)
            {
                float half = (y - 2) * 0.68f;
                for (int x = (int)(16 - half); x <= (int)(16 + half); x++) body[x, y] = color(x, y, (x - (16 - half)) / Math.Max(1, half * 2));
            }
        }

        static PixelImage TowerDone(PixelImage body) => Finish(body, ShadowLayer(32, 68, 18, 64, 14, 4));

        static PixelImage FrostTower()
        {
            var body = new PixelImage(32, 68);
            TowerDrum(body, IceBlock, 0.9f);
            for (int y = 32; y < 60; y += 10) body[7 + y % 7, y] = FrostCore;
            Rect(body, 14, 33, 4, 8, DarkWood.Dark);
            Rect(body, 15, 34, 2, 6, WindowLight);
            body[15, 34] = WindowCore;
            SnowOn(body, 13, 41, 6);
            Rect(body, 15, 47, 2, 6, Ink);
            Rect(body, 14, 54, 4, 8, DarkWood.Main);
            Rect(body, 14, 57, 4, 1, Iron.Main);
            TowerRing(body, IceBlock, SnowLie.Light);
            Icicles(body, 3, 29, 28, 87, 4);
            // The cone under snow, slate showing low on its shaded side.
            TowerCone(body, (x, y, t) => y > 13 && t > 0.5f && PixelNoise.Value(x / 3, y / 3, 89) < 0.45f ? (y % 4 == 3 ? Slate.Dark : Slate.Main) : t < 0.3f || y < 7 ? SnowLie.Light : t < 0.72f ? SnowLie.Main : SnowLie.Shade);
            Rect(body, 16, 0, 1, 3, Iron.Dark);
            Rect(body, 17, 0, 4, 2, Paint.Main);
            Heap(body, 6, 64, 4, 3, SnowLie);
            Heap(body, 25, 64, 4, 2.5f, SnowLie);
            return TowerDone(body);
        }

        static PixelImage DesertTower()
        {
            var body = new PixelImage(32, 68);
            Column(body, 3, 26, 26, 37, Adobe);
            for (int y = 33; y < 60; y += 6)
                for (int x = 5; x < 27; x += 5)
                    if (PixelNoise.Value(x, y, 91) < 0.45f) Rect(body, x, y, 3, 1, body[x, y].Scale(0.9f));
            for (int x = 5; x < 28; x += 5)
            {
                Rect(body, x, 30, 2, 2, DarkWood.Main);
                body[x, 30] = DarkWood.Light;
            }
            Rect(body, 14, 35, 4, 7, Sandstone.Dark);
            Rect(body, 15, 34, 2, 1, Sandstone.Dark);
            Rect(body, 15, 36, 2, 5, WindowLight);
            body[15, 36] = WindowCore;
            Rect(body, 15, 47, 2, 6, Ink);
            Rect(body, 13, 55, 6, 7, Sandstone.Dark);
            Rect(body, 14, 54, 4, 1, Sandstone.Dark);
            Rect(body, 14, 55, 4, 7, TealPaint.Scale(0.9f));
            Rect(body, 3, 61, 26, 2, body[10, 60].Scale(0.85f));
            TowerRing(body, Adobe, Adobe.Light.Mix(Rgba.White, 0.3f));
            // A teal dome with a gold finial.
            Dome(body, 16, 20, 10.5f, 13, TealTile, 4);
            Rect(body, 6, 19, 20, 1, Gold.Shade);
            Rect(body, 15, 3, 2, 5, Gold.Main);
            body[15, 2] = Gold.Light;
            Rect(body, 17, 3, 4, 2, AwningRed.Main);
            return TowerDone(body);
        }

        static PixelImage EmberTower()
        {
            var body = new PixelImage(32, 68);
            TowerDrum(body, BasaltBlock, 0.78f);
            foreach (int y in new[] { 31, 44, 58 })
            {
                Rect(body, 3, y, 26, 2, Iron.Shade);
                Rect(body, 3, y, 20, 1, Iron.Main);
                for (int x = 5; x < 28; x += 5) body[x, y] = Iron.Light;
            }
            // Slits with the fire behind them.
            foreach (int sy in new[] { 35, 48 })
            {
                Rect(body, 14, sy - 1, 4, 8, Iron.Dark);
                Rect(body, 15, sy, 2, 6, ForgeLight);
                Rect(body, 15, sy + 1, 1, 2, ForgeCore);
                Rect(body, 15, sy + 4, 2, 2, ForgeDeep);
            }
            Rect(body, 14, 56, 4, 6, Iron.Shade);
            Rect(body, 14, 56, 4, 1, ForgeLight);
            TowerRing(body, BasaltBlock, Iron.Main);
            // A cone of riveted plate, a beacon fire at its tip.
            TowerCone(body, (x, y, t) =>
            {
                var c = t < 0.3f ? ForgePlate.Light : t < 0.7f ? ForgePlate.Main : ForgePlate.Shade;
                if (y % 6 == 3) return ForgePlate.Dark;
                if (y % 6 == 2) return c.Mix(ForgePlate.Light, 0.35f);
                return (x + y / 6 * 3) % 7 == 0 ? ForgePlate.Dark : c;
            });
            Fire(body, 16.5f, 4, 2.2f, 5);
            return TowerDone(body);
        }
    }
}
