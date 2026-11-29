using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Client
{
    // The towns' buildings in each biome's look (묶음 T5 of Docs/TownLayout.md, TownLooks): frost, desert and ember
    // drawings of the inn, the smithy, the shop, the temple, the barracks, the stable, the palace and the market stall
    // (the inn and the shop here, the rest in PropArt.TownLooks.Halls.cs; the miners' huts in PropArt.TownLooks.Huts.cs), and of the tower, the castle wall and the
    // palisade (PropArt.TownLooks.Walls.cs). Each is the plain one's size, its door and its roof rows (TownCanopy) where
    // the plain one has them, so it stands, lights and fades the same. A drawing not made is null, and the plain one is
    // drawn instead.
    static partial class PropArt
    {
        static readonly Dictionary<(TileType, TownLook), PixelImage> TownLooksMade = new Dictionary<(TileType, TownLook), PixelImage>();

        // The things besides the town buildings drawn in their town's look: its walls (castle wall, palisade) and towers.
        public static bool HasTownLook(TileType type) => type == TileType.CastleWall || type == TileType.TimberWall || type == TileType.Tower
            // The mining town's miners' huts (묶음 T4) too, drawn as the cave's old miner's hut (PropArt.OldMinerHut) is.
            || type == TileType.MinerHut;

        static readonly Dictionary<(TileType, int, TownLook), PixelImage> TownWallsMade = new Dictionary<(TileType, int, TownLook), PixelImage>();

        // A wall or palisade in the look, by which of its four sides (N 1, E 2, S 4, W 8) meet the same wall (as Prop),
        // or null (the plain look, or not drawn yet: the plain one is drawn).
        public static PixelImage TownWallLook(TileType type, int sides, TownLook look)
        {
            if (look == TownLook.Plain) return null;
            if (TownWallsMade.TryGetValue((type, sides, look), out var made)) return made;
            var drawn = DrawTownWall(type, sides, look);
            TownWallsMade[(type, sides, look)] = drawn;
            return drawn;
        }

        static PixelImage _livedMinerHut;

        // A town's miner's hut in its look: the plain look's a lived-in one (PlainMinerHut), the cave's old abandoned one
        // being the landmark's; or null where not drawn yet.
        public static PixelImage TownMinerHut(TownLook look) =>
            look == TownLook.Plain ? _livedMinerHut ??= PlainMinerHut() : TownBuildingLook(TileType.MinerHut, look);

        // The building in the look, or null (the plain look, or not drawn yet).
        public static PixelImage TownBuildingLook(TileType type, TownLook look)
        {
            if (look == TownLook.Plain) return null;
            if (TownLooksMade.TryGetValue((type, look), out var made)) return made;
            var drawn = DrawTownLook(type, look);
            TownLooksMade[(type, look)] = drawn;
            return drawn;
        }

        static PixelImage DrawTownLook(TileType type, TownLook look) => (type, look) switch
        {
            (TileType.Inn, TownLook.Frost) => FrostInn(),
            (TileType.Inn, TownLook.Desert) => DesertInn(),
            (TileType.Inn, TownLook.Ember) => EmberInn(),
            (TileType.Shop, TownLook.Frost) => FrostShop(),
            (TileType.Shop, TownLook.Desert) => DesertShop(),
            (TileType.Shop, TownLook.Ember) => EmberShop(),
            (TileType.Smithy, TownLook.Frost) => FrostSmithy(),
            (TileType.Smithy, TownLook.Desert) => DesertSmithy(),
            (TileType.Smithy, TownLook.Ember) => EmberSmithy(),
            (TileType.Temple, TownLook.Frost) => FrostTemple(),
            (TileType.Temple, TownLook.Desert) => DesertTemple(),
            (TileType.Temple, TownLook.Ember) => EmberTemple(),
            (TileType.Barracks, TownLook.Frost) => FrostBarracks(),
            (TileType.Barracks, TownLook.Desert) => DesertBarracks(),
            (TileType.Barracks, TownLook.Ember) => EmberBarracks(),
            (TileType.Stable, TownLook.Frost) => FrostStable(),
            (TileType.Stable, TownLook.Desert) => DesertStable(),
            (TileType.Stable, TownLook.Ember) => EmberStable(),
            (TileType.MarketStall, TownLook.Frost) => FrostStall(),
            (TileType.MarketStall, TownLook.Desert) => DesertStall(),
            (TileType.MarketStall, TownLook.Ember) => EmberStall(),
            (TileType.Palace, TownLook.Frost) => FrostPalace(),
            (TileType.Palace, TownLook.Desert) => DesertPalace(),
            (TileType.Palace, TownLook.Ember) => EmberPalace(),
            (TileType.Tower, TownLook.Frost) => FrostTower(),
            (TileType.Tower, TownLook.Desert) => DesertTower(),
            (TileType.Tower, TownLook.Ember) => EmberTower(),
            (TileType.MinerHut, TownLook.Frost) => FrostMinerHut(),
            (TileType.MinerHut, TownLook.Desert) => DesertMinerHut(),
            (TileType.MinerHut, TownLook.Ember) => EmberMinerHut(),
            _ => null,
        };

        // ---- Brushes ----

        // Courses of cut ice between two columns (the snow house's wall): each block lit along its top, a glint in some.
        static void IceCourses(PixelImage b, int x0, int x1, int y0, int y1, int salt)
        {
            for (int y = y0; y < y1; y++)
            {
                int course = (y - y0) / 6, row = (y - y0) % 6;
                for (int x = x0; x < x1; x++)
                {
                    int along = (x - x0 + course % 2 * 5) % 10;
                    var color = row == 5 || along == 9 ? IceBlock.Shade : row == 0 ? IceBlock.Light : IceBlock.Main;
                    if (x > x1 - 5) color = row == 5 ? IceBlock.Dark : IceBlock.Shade;
                    if (row == 2 && along == 2 && PixelNoise.Value(x, course, salt) < 0.5f) color = FrostCore;
                    b[x, y] = color;
                }
            }
        }

        // The eave's shade on the top rows of a wall.
        static void EaveShade(PixelImage b, int x0, int x1, int y, float first = 0.72f)
        {
            for (int x = x0; x < x1; x++)
            {
                b[x, y] = b[x, y].Scale(first);
                b[x, y + 1] = b[x, y + 1].Scale(0.88f);
            }
        }

        // A warm window with snow on its sill and frost in the corners of the glass.
        static void FrostWindow(PixelImage b, int x, int y, int w, int h)
        {
            LitWindow(b, x, y, w, h);
            SnowOn(b, x - 1, y + h, w + 2);
            b[x + 1, y + h - 2] = FrostCore;
            b[x + w - 2, y + h - 2] = FrostGlow;
        }

        // The frosted lantern on its bracket (the snow house's).
        static void FrostLantern(PixelImage b, int x, int y)
        {
            Rect(b, x, y, 5, 1, Iron.Dark);
            Rect(b, x, y + 2, 4, 1, Iron.Shade);
            Rect(b, x, y + 3, 4, 4, FrostGlow);
            Rect(b, x + 1, y + 3, 2, 2, FrostCore);
            Rect(b, x, y + 7, 4, 1, Iron.Dark);
            b[x + 1, y + 8] = ClearIce.Light;
        }

        // A mud-plastered wall (the adobe house's): patches paler, its foot darker, the right end in shade.
        static void AdobeWall(PixelImage b, int x0, int x1, int y0, int y1, int salt)
        {
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    float t = (x - x0) / (float)(x1 - x0);
                    var color = t > 0.94f ? Adobe.Shade : Adobe.Main;
                    if (PixelNoise.Value(x / 5, y / 4, salt) < 0.14f) color = color.Mix(Adobe.Light, 0.4f);
                    if (y > y1 - 4) color = color.Mix(Adobe.Shade, 0.5f);
                    b[x, y] = color;
                }
            for (int y = y0; y < y0 + 3; y++) Rect(b, x0, y, x1 - x0, 1, Adobe.Shade.Scale(y == y0 ? 0.72f : 0.9f));
        }

        // The ends of the roof beams in a row along a wall.
        static void BeamEnds(PixelImage b, int x0, int x1, int y)
        {
            for (int x = x0; x < x1; x += 8)
            {
                Rect(b, x, y, 3, 3, DarkWood.Main);
                Rect(b, x, y, 3, 1, DarkWood.Light);
                b[x + 2, y + 2] = DarkWood.Dark;
            }
        }

        // A flat roof seen from above (the adobe house's): crenels on the back wall, the parapet round its floor, the
        // front parapet down to the eave.
        static void FlatRoof(PixelImage b, int x0, int x1, int top, int eave, int salt)
        {
            int w = x1 - x0;
            Rect(b, x0, top + 4, w, eave - top - 4, Adobe.Main);
            for (int y = top + 6; y < eave - 4; y++)
                for (int x = x0 + 3; x < x1 - 3; x++)
                    b[x, y] = PixelNoise.Value(x / 4, y / 3, salt) < 0.2f ? Adobe.Shade.Mix(Adobe.Main, 0.6f) : Adobe.Main.Mix(Adobe.Shade, 0.25f);
            Rect(b, x0, top + 2, w, 4, Adobe.Light);
            Rect(b, x0, top + 6, w, 1, Adobe.Shade);
            for (int x = x0 + 2; x < x1 - 5; x += 8)
            {
                Rect(b, x, top - 1, 5, 3, Adobe.Light);
                Rect(b, x + 4, top, 1, 2, Adobe.Main);
            }
            Rect(b, x0, top + 6, 3, eave - top - 6, Adobe.Light);
            Rect(b, x1 - 3, top + 6, 3, eave - top - 6, Adobe.Shade);
            Rect(b, x0, eave - 4, w, 4, Adobe.Main);
            Rect(b, x0, eave - 4, w, 1, Adobe.Light);
            Rect(b, x1 - 6, eave - 3, 6, 3, Adobe.Shade);
        }

        // Striped cloth stretched flat (an awning seen from above, a carpet over a rail): lit along its top, shaded at
        // its lower edge.
        static void StripedCloth(PixelImage b, int x0, int x1, int y0, int y1, int stripe = 4)
        {
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    bool red = (x - x0) / stripe % 2 == 0;
                    b[x, y] = y >= y1 - 2 ? (red ? AwningRed.Shade : AwningCream.Scale(0.8f)) : y < y0 + 2 ? (red ? AwningRed.Light : Rgba.White) : red ? AwningRed.Main : AwningCream;
                }
        }

        // An arched window in a sandstone frame, lit warm, a turned bar across it.
        static void ArchWindow(PixelImage b, int x, int y, int w, int h)
        {
            Rect(b, x, y + 1, w, h - 1, Sandstone.Dark);
            Rect(b, x + 1, y, w - 2, 1, Sandstone.Dark);
            Rect(b, x + 1, y + 2, w - 2, h - 3, WindowLight);
            Rect(b, x + 2, y + 1, w - 4, 1, WindowLight);
            Rect(b, x + 2, y + 2, 2, 2, WindowCore);
            Rect(b, x + w / 2, y + 1, 1, h - 2, Sandstone.Dark);
            Rect(b, x - 1, y + h, w + 2, 1, Adobe.Light);
        }

        // An arched door painted teal in a sandstone frame.
        static void ArchDoor(PixelImage b, int x, int y, int w, int h)
        {
            for (int j = 0; j < h; j++)
            {
                int inset = j < 2 ? 3 - j : j < 4 ? 1 : 0;
                Rect(b, x - 1 + inset, y + j, w + 2 - inset * 2, 1, Sandstone.Dark);
                if (j > 0) Rect(b, x + inset, y + j, w - inset * 2, 1, TealPaint.Scale(j < 4 ? 1.1f : 0.9f));
            }
            for (int i = x + 3; i < x + w - 1; i += 3) Rect(b, i, y + 3, 1, h - 3, TealPaint.Scale(0.62f));
            b[x + w - 3, y + h / 2 + 1] = Gold.Main;
        }

        // A small barred window, the fire inside low in it (lit glass above, so it darkens by day; the embers stay).
        static void EmberWindow(PixelImage b, int x, int y, int w, int h)
        {
            Rect(b, x, y, w, h, Iron.Dark);
            Rect(b, x + 1, y + 1, w - 2, h - 2, WindowLight);
            Rect(b, x + 1, y + 1, 3, 2, WindowCore);
            Rect(b, x + 1, y + h - 4, w - 2, 1, ForgeCore);
            Rect(b, x + 1, y + h - 3, w - 2, 2, ForgeLight);
            b[x + 2, y + h - 2] = ForgeDeep;
            b[x + w - 3, y + h - 2] = ForgeDeep;
            for (int i = x + 3; i < x + w - 1; i += 3) Rect(b, i, y + 1, 1, h - 2, Iron.Dark);
            Rect(b, x - 1, y + h, w + 2, 1, BasaltBlock.Light);
        }

        // An iron door, riveted, the forge's light round its edges (the forge house's).
        static void IronDoor(PixelImage b, int x, int y, int w, int h)
        {
            Rect(b, x - 2, y - 2, w + 4, 2, BasaltBlock.Light);
            Rect(b, x - 2, y - 1, w + 4, 1, BasaltBlock.Shade);
            Rect(b, x - 1, y, w + 2, h, ForgeLight);
            Rect(b, x, y, w, h, Iron.Shade);
            Rect(b, x, y, w, 1, ForgeCore);
            Rect(b, x + w / 2, y + 1, 1, h - 1, Iron.Dark);
            foreach (int band in new[] { y + 5, y + h - 6 })
            {
                Rect(b, x, band, w, 1, Iron.Main);
                b[x + 1, band - 2] = Iron.Light;
                b[x + w - 2, band - 2] = Iron.Light;
            }
        }

        // Iron straps up a wall.
        static void IronStrap(PixelImage b, int x, int y0, int y1)
        {
            Rect(b, x, y0, 3, y1 - y0, Iron.Shade);
            Rect(b, x, y0, 1, y1 - y0, Iron.Main);
            for (int y = y0 + 3; y < y1; y += 6) b[x + 1, y] = Iron.Light;
        }

        // A brazier on a stem, alight, its bowl's rim on row y.
        static void Brazier(PixelImage b, int x, int y, int foot)
        {
            Fire(b, x + 3.5f, y, 2.6f, 7);
            Rect(b, x, y, 7, 2, Iron.Main);
            Rect(b, x, y, 7, 1, Iron.Light);
            Rect(b, x + 1, y + 2, 5, 1, Iron.Shade);
            Rect(b, x + 3, y + 3, 1, foot - y - 4, Iron.Shade);
            Rect(b, x + 2, foot - 1, 3, 1, Iron.Dark);
        }

        static void BasaltFooting(PixelImage b, int x0, int x1, int y)
        {
            Rect(b, x0, y, x1 - x0, 3, BasaltBlock.Shade);
            for (int x = x0 + 1; x < x1 - 6; x += 7) Rect(b, x, y, 6, 1, BasaltBlock.Main);
        }

        static void SandFooting(PixelImage b, int x0, int x1, int y)
        {
            Rect(b, x0, y, x1 - x0, 3, Sandstone.Shade);
            for (int x = x0 + 1; x < x1 - 6; x += 7) Rect(b, x, y, 6, 1, Sandstone.Main);
        }

        // ---- The ice cave: snow on the roof, cut ice for walls, frost on the glass ----

        // The inn: the roof deep in snow, a smoking stone chimney, walls of cut ice, icicles under the eave and the
        // balcony, snow along the rail and the sills, a frosted lantern by the door, drifts at its foot.
        static PixelImage FrostInn() => Building(96, 92, b =>
        {
            Column(b, 74, 4, 8, 18, DarkStone);
            Rect(b, 73, 3, 10, 2, DarkStone.Light);
            SnowOn(b, 73, 1, 10);
            for (int i = 0; i < 3; i++) Oval(b, 79 + i * 2, 0, 3, 1.5f, new Rgba(214, 226, 236, 150 - i * 40));
            IceCourses(b, 5, 91, 40, 86, 43);
            SnowRoof(b, 96, 12, 40, 11);
            EaveShade(b, 5, 91, 41);
            Icicles(b, 4, 92, 41, 5);
            // The balcony: rimed timber, snow along the rail, icicles under its floor.
            Rect(b, 5, 60, 86, 2, RimedLog.Main);
            Rect(b, 5, 61, 86, 1, RimedLog.Dark);
            for (int x = 7; x < 90; x += 4) Rect(b, x, 56, 1, 4, RimedLog.Shade);
            SnowOn(b, 5, 54, 86);
            Icicles(b, 6, 90, 62, 9, 3);
            foreach (int x in new[] { 10, 31, 56, 77 }) LitWindow(b, x, 44, 9, 8);
            foreach (int x in new[] { 10, 31, 56, 77 })
            {
                b[x + 1, 50] = FrostCore;
                b[x + 7, 50] = FrostGlow;
            }
            foreach (int x in new[] { 10, 68, 77 }) FrostWindow(b, x, 66, 9, 9);
            // The door: dark planks banded with iron under a lintel with snow on it.
            Rect(b, 38, 66, 18, 2, DarkWood.Light);
            SnowOn(b, 38, 64, 18);
            Door(b, 40, 68, 14, 18, DarkWood);
            Rect(b, 40, 73, 14, 1, Iron.Main);
            Rect(b, 40, 81, 14, 1, Iron.Main);
            FrostLantern(b, 32, 67);
            // The sign: the mug on its board, snow on the arm.
            Rect(b, 58, 65, 10, 1, DarkWood.Dark);
            Rect(b, 58, 64, 10, 1, SnowLie.Light);
            Rect(b, 59, 66, 8, 7, Wood.Light);
            Rect(b, 61, 68, 3, 4, Gold.Main);
            b[64, 69] = Gold.Shade;
            Rect(b, 4, 86, 88, 3, DarkStone.Shade);
            for (int x = 5; x < 90; x += 6) Rect(b, x, 86, 5, 1, DarkStone.Main);
            Rect(b, 37, 86, 20, 2, SnowLie.Main);
            Rect(b, 37, 86, 20, 1, SnowLie.Light);
            Heap(b, 10, 89, 8, 6, SnowLie);
            Heap(b, 86, 89, 6, 4, SnowLie);
            Heap(b, 64, 89, 4, 2.5f, SnowLie);
            Heap(b, 26, 89, 4, 2.5f, SnowLie);
        });

        // The shop: snow on the roof and thick on the awning, icicles from both, ice walls, the counter's wares under
        // a dusting of snow.
        static PixelImage FrostShop() => Building(64, 78, b =>
        {
            IceCourses(b, 5, 59, 34, 72, 47);
            SnowRoof(b, 64, 10, 34, 13);
            EaveShade(b, 5, 59, 35);
            Icicles(b, 4, 60, 35, 7, 4);
            FrostWindow(b, 10, 38, 9, 8);
            FrostWindow(b, 44, 38, 9, 8);
            // The awning: blue and pale stripes, snow lying on its top, icicles off its edge.
            for (int x = 4; x < 60; x++)
            {
                bool blue = (x / 4) % 2 == 0;
                Rect(b, x, 50, 1, 6, blue ? Paint.Main : SnowLie.Main);
                if (x % 4 != 3) b[x, 56] = blue ? Paint.Shade : SnowLie.Shade;
            }
            Rect(b, 4, 49, 56, 1, SnowLie.Light);
            for (int x = 4; x < 60; x++)
                if (PixelNoise.Value(x / 3, 2, 53) < 0.6f) b[x, 50] = SnowLie.Light;
            Rect(b, 3, 48, 30, 1, SnowLie.Light);
            Rect(b, 40, 48, 16, 1, SnowLie.Light);
            Icicles(b, 5, 59, 57, 15, 2);
            // The counter with wares: a jar, frost berries, a fur, snow along its edge.
            Rect(b, 8, 61, 22, 4, RimedLog.Main);
            Rect(b, 8, 61, 22, 1, SnowLie.Main);
            Rect(b, 8, 65, 22, 7, RimedLog.Shade);
            Rect(b, 10, 57, 3, 4, ClearIce.Light);
            b[11, 58] = FrostCore;
            Rect(b, 15, 59, 2, 2, FrostBerry);
            Rect(b, 18, 59, 2, 2, Royal.Main);
            Rect(b, 22, 58, 6, 3, Bone.Main);
            Rect(b, 22, 58, 6, 1, Bone.Light);
            Door(b, 38, 56, 11, 16, DarkWood);
            Rect(b, 38, 61, 11, 1, Iron.Main);
            Rect(b, 38, 67, 11, 1, Iron.Main);
            FrostLantern(b, 52, 58);
            Rect(b, 4, 72, 56, 3, DarkStone.Shade);
            for (int x = 5; x < 58; x += 6) Rect(b, x, 72, 5, 1, DarkStone.Main);
            Heap(b, 56, 75, 6, 5, SnowLie);
            Heap(b, 6, 75, 4, 3, SnowLie);
            Heap(b, 33, 75, 4, 2.5f, SnowLie);
        });

        // ---- The sand cave: mud brick, flat roofs, cloth for shade ----

        // The inn: a flat roof with an awning, jars and a small domed room on it, mud walls with the beam ends
        // showing, arched windows, a carpet over the balcony rail, a teal door under a striped awning.
        static PixelImage DesertInn() => Building(96, 92, b =>
        {
            FlatRoof(b, 3, 93, 12, 40, 61);
            // The awning over the roof's west half, on poles.
            StripedCloth(b, 9, 45, 18, 32);
            for (int x = 9; x < 45; x += 4) b[x + 1, 32] = (x - 9) / 4 % 2 == 0 ? AwningRed.Shade : AwningCream.Scale(0.8f);
            foreach (int px in new[] { 9, 44 }) Rect(b, px, 32, 1, 4, DarkWood.Main);
            // Jars, and the domed room over the stair with its finial.
            LitOval(b, 53, 26, 3.5f, 4, ClayPot);
            Rect(b, 52, 21, 3, 2, ClayPot.Shade);
            LitOval(b, 60, 30, 2.6f, 3, ClayPot);
            Cap(b, 78, 36, 11, 17, Adobe);
            for (int y = 24; y < 36; y += 5)
                for (int x = 66; x < 90; x++)
                    if (y > 12 && b[x, y].A > 0 && PixelNoise.Value(x, y, 3) < 0.8f && x > 67 && x < 89) b[x, y] = b[x, y].Scale(0.92f);
            Rect(b, 77, 14, 2, 5, Gold.Main);
            Oval(b, 78, 14, 2, 2, Gold.Light);
            Rect(b, 75, 29, 6, 7, Sandstone.Dark);
            Rect(b, 76, 28, 4, 1, Sandstone.Dark);
            Rect(b, 3, 36, 90, 1, Adobe.Light);
            AdobeWall(b, 5, 91, 40, 86, 67);
            BeamEnds(b, 9, 88, 42);
            // The balcony: its floor's beam ends, a wooden rail, a carpet hung over it.
            Rect(b, 5, 60, 86, 2, Wood.Main);
            Rect(b, 5, 61, 86, 1, Wood.Shade);
            for (int x = 7; x < 90; x += 4) Rect(b, x, 56, 1, 4, Wood.Shade);
            Rect(b, 5, 55, 86, 1, Wood.Light);
            StripedCloth(b, 20, 32, 55, 63, 3);
            Rect(b, 20, 58, 12, 1, GoldLight);
            foreach (int x in new[] { 10, 31, 56, 77 }) ArchWindow(b, x, 45, 9, 8);
            foreach (int x in new[] { 10, 22, 77 }) ArchWindow(b, x, 66, 9, 10);
            // The door and the awning over it.
            ArchDoor(b, 40, 69, 14, 17);
            for (int x = 36; x < 58; x++)
            {
                bool red = (x - 36) / 3 % 2 == 0;
                Rect(b, x, 65, 1, 3, red ? AwningRed.Main : AwningCream);
                b[x, 65] = red ? AwningRed.Light : Rgba.White;
                if ((x - 36) % 3 == 1) b[x, 68] = red ? AwningRed.Shade : AwningCream.Scale(0.8f);
            }
            // The sign: a mug on a board hung from an arm.
            Rect(b, 60, 65, 10, 1, DarkWood.Dark);
            Rect(b, 61, 66, 8, 7, Wood.Light);
            Rect(b, 61, 66, 8, 1, DarkWood.Main);
            Rect(b, 63, 68, 3, 4, Gold.Main);
            b[66, 69] = Gold.Shade;
            // Where the plaster fell, bricks.
            Rect(b, 70, 78, 6, 2, Sandstone.Shade);
            Rect(b, 71, 80, 5, 2, Sandstone.Main);
            b[73, 79] = Sandstone.Dark;
            SandFooting(b, 4, 92, 86);
            Rect(b, 37, 86, 20, 2, Sandstone.Light);
            LitOval(b, 85, 83.5f, 3.5f, 4.5f, ClayPot);
            Rect(b, 84, 78, 3, 2, ClayPot.Shade);
            LitOval(b, 34, 85, 2.5f, 3, ClayPot);
        });

        // The shop: a flat roof with rolled carpets and jars, mud walls, a wide cloth awning on poles over a counter
        // of pots, spices and cloth, a teal door.
        static PixelImage DesertShop() => Building(64, 78, b =>
        {
            FlatRoof(b, 3, 61, 10, 34, 71);
            // On the roof: rolled carpets, jars, the ladder's top.
            Rect(b, 9, 20, 18, 4, AwningRed.Main);
            Rect(b, 9, 20, 18, 1, AwningRed.Light);
            Rect(b, 9, 23, 18, 1, AwningRed.Shade);
            Oval(b, 9.5f, 22, 1.5f, 2, AwningCream);
            Rect(b, 12, 25, 16, 3, TealPaint);
            Rect(b, 12, 25, 16, 1, TealPaint.Scale(1.25f));
            Oval(b, 12.5f, 26.5f, 1.5f, 1.5f, AwningCream);
            LitOval(b, 38, 23, 3.2f, 3.6f, ClayPot);
            Rect(b, 37, 18, 3, 2, ClayPot.Shade);
            LitOval(b, 45, 25, 2.4f, 2.6f, ClayPot);
            Rect(b, 51, 24, 1, 8, Wood.Main);
            Rect(b, 55, 24, 1, 8, Wood.Shade);
            for (int y = 25; y < 31; y += 3) Rect(b, 51, y, 5, 1, Wood.Light);
            AdobeWall(b, 5, 59, 34, 72, 73);
            BeamEnds(b, 9, 56, 36);
            ArchWindow(b, 10, 40, 9, 8);
            ArchWindow(b, 44, 40, 9, 8);
            // The awning: red and cream cloth, its edge scalloped, tassels, a pole at each end.
            for (int x = 3; x < 61; x++)
            {
                bool red = (x - 3) / 4 % 2 == 0;
                int sag = Math.Abs(x - 32) < 16 ? 1 : 0;
                Rect(b, x, 49 + sag, 1, 7, red ? AwningRed.Main : AwningCream);
                b[x, 49 + sag] = red ? AwningRed.Light : Rgba.White;
                b[x, 55 + sag] = red ? AwningRed.Shade : AwningCream.Scale(0.8f);
                if ((x - 3) % 4 == 1) b[x, 56 + sag] = red ? AwningRed.Shade : AwningCream.Scale(0.8f);
                if ((x - 3) % 8 == 5) b[x, 57 + sag] = GoldLight;
            }
            foreach (int px in new[] { 4, 33 }) Rect(b, px, 57, 1, 15, DarkWood.Main);
            // The counter: a sandstone slab; pots, heaps of spice, a bolt of cloth.
            Rect(b, 8, 62, 23, 3, Sandstone.Light);
            Rect(b, 8, 65, 23, 7, Sandstone.Main);
            Rect(b, 8, 65, 23, 1, Sandstone.Shade);
            Rect(b, 28, 65, 3, 7, Sandstone.Shade);
            LitOval(b, 11.5f, 59.5f, 2.2f, 2.6f, ClayPot);
            Heap(b, 17, 62, 2.2f, 2.6f, Gold);
            Heap(b, 21.5f, 62, 2.2f, 2.6f, AwningRed);
            Rect(b, 25, 59, 5, 3, TealPaint);
            Rect(b, 25, 59, 5, 1, TealPaint.Scale(1.25f));
            ArchDoor(b, 38, 57, 11, 15);
            SandFooting(b, 4, 60, 72);
            LitOval(b, 55, 69.5f, 3, 4, ClayPot);
            Rect(b, 54, 64, 3, 2, ClayPot.Shade);
        });

        // ---- The lava zone: black stone, iron roofs, the fire's light ----

        // The inn: a roof of riveted plate with a brick chimney alight, basalt walls strapped in iron, an iron
        // balcony, barred windows with the fire low in them, an iron door, a brazier by it, coal at the corner.
        static PixelImage EmberInn() => Building(96, 92, b =>
        {
            Blocks(b, 5, 91, 40, 86, BasaltBlock, 6, 10, 35);
            PlateRoof(b, 96, 12, 40, 6);
            Blocks(b, 72, 84, 2, 27, ForgeBrick, 3, 5, 31);
            Rect(b, 71, 1, 14, 2, BasaltBlock.Main);
            Rect(b, 71, 1, 14, 1, BasaltBlock.Light);
            Rect(b, 73, 0, 10, 1, ForgeLight);
            Rect(b, 75, 0, 6, 1, ForgeCore);
            Rect(b, 72, 9, 12, 1, Iron.Shade);
            Rect(b, 72, 27, 12, 1, ForgePlate.Dark);
            Rect(b, 8, 12, 64, 2, Iron.Main);
            Rect(b, 8, 12, 64, 1, Iron.Light);
            EaveShade(b, 5, 91, 41, 0.7f);
            foreach (int x in new[] { 5, 88 }) IronStrap(b, x, 41, 86);
            foreach (int x in new[] { 26, 67 }) IronStrap(b, x, 41, 55);
            // The balcony: an iron floor and rail.
            Rect(b, 5, 60, 86, 2, Iron.Shade);
            Rect(b, 5, 60, 86, 1, Iron.Main);
            for (int x = 7; x < 90; x += 4) Rect(b, x, 56, 1, 4, Iron.Dark);
            Rect(b, 5, 55, 86, 1, Iron.Light);
            foreach (int x in new[] { 10, 31, 56, 77 }) EmberWindow(b, x, 44, 9, 8);
            foreach (int x in new[] { 10, 68, 77 }) EmberWindow(b, x, 66, 9, 9);
            IronDoor(b, 40, 68, 14, 18);
            Brazier(b, 29, 76, 86);
            // The sign: an iron plate on chains, the mug in gold.
            Rect(b, 58, 64, 10, 1, Iron.Dark);
            b[60, 65] = Iron.Main;
            b[65, 65] = Iron.Main;
            Rect(b, 59, 66, 8, 7, Iron.Shade);
            Rect(b, 59, 66, 8, 1, Iron.Main);
            Rect(b, 61, 68, 3, 4, Gold.Main);
            b[64, 69] = Gold.Shade;
            BasaltFooting(b, 4, 92, 86);
            Rect(b, 37, 86, 20, 2, BasaltBlock.Light);
            LitOval(b, 84, 87, 5, 3, Coal);
            b[83, 86] = ForgeLight;
            b[86, 87] = ForgeDeep;
            // Barrels by the wall, hooped in iron.
            Column(b, 20, 77, 7, 9, DarkWood);
            Rect(b, 20, 79, 7, 1, Iron.Main);
            Rect(b, 20, 83, 7, 1, Iron.Main);
            Rect(b, 20, 76, 7, 1, DarkWood.Light);
        });

        // The shop: a plate roof, basalt walls, an awning of dark red hide on an iron bar, a counter of ingots and a
        // jar of fire, an iron door, a lantern alight.
        static PixelImage EmberShop() => Building(64, 78, b =>
        {
            Blocks(b, 5, 59, 34, 72, BasaltBlock, 6, 10, 37);
            PlateRoof(b, 64, 10, 34, 9);
            Blocks(b, 44, 54, 2, 23, ForgeBrick, 3, 5, 31);
            Rect(b, 43, 1, 12, 2, BasaltBlock.Main);
            Rect(b, 43, 1, 12, 1, BasaltBlock.Light);
            Rect(b, 46, 0, 6, 1, ForgeLight);
            Rect(b, 44, 23, 10, 1, ForgePlate.Dark);
            Rect(b, 7, 10, 36, 2, Iron.Main);
            Rect(b, 7, 10, 36, 1, Iron.Light);
            EaveShade(b, 5, 59, 35, 0.7f);
            foreach (int x in new[] { 5, 56 }) IronStrap(b, x, 35, 72);
            EmberWindow(b, 10, 38, 9, 8);
            EmberWindow(b, 44, 38, 9, 8);
            // The awning: dark red and charcoal stripes under an iron bar, its edge cut in points.
            Rect(b, 3, 48, 58, 1, Iron.Main);
            for (int x = 4; x < 60; x++)
            {
                bool red = (x / 4) % 2 == 0;
                Rect(b, x, 49, 1, 6, red ? Royal.Shade : Coal.Main);
                b[x, 49] = red ? Royal.Main : Coal.Light;
                if (x % 4 == 1 || x % 4 == 2) b[x, 55] = red ? Royal.Dark : Coal.Shade;
                if (x % 4 == 1) b[x, 56] = red ? Royal.Dark : Coal.Shade;
            }
            // The counter: a basalt slab; ingots of iron, copper and gold, a jar of fire.
            Rect(b, 8, 60, 22, 3, BasaltBlock.Light);
            Rect(b, 8, 63, 22, 9, BasaltBlock.Main);
            Rect(b, 8, 63, 22, 1, BasaltBlock.Dark);
            Rect(b, 27, 63, 3, 9, BasaltBlock.Shade);
            Rect(b, 10, 56, 3, 4, ForgeLight);
            Rect(b, 10, 55, 3, 1, Iron.Main);
            b[11, 57] = ForgeCore;
            Rect(b, 15, 58, 4, 2, Iron.Light);
            Rect(b, 16, 57, 3, 1, Iron.Main);
            Rect(b, 20, 58, 4, 2, Copper.Main);
            Rect(b, 20, 58, 4, 1, Copper.Light);
            Rect(b, 25, 58, 4, 2, Gold.Main);
            Rect(b, 25, 58, 4, 1, Gold.Light);
            IronDoor(b, 38, 58, 11, 14);
            // The lantern by the door.
            Rect(b, 52, 58, 5, 1, Iron.Dark);
            Rect(b, 53, 60, 3, 4, ForgeLight);
            b[54, 61] = ForgeCore;
            Rect(b, 52, 59, 5, 1, Iron.Shade);
            Rect(b, 52, 64, 5, 1, Iron.Dark);
            BasaltFooting(b, 4, 60, 72);
            LitOval(b, 54, 72.5f, 4, 2.6f, Coal);
            b[53, 71] = ForgeLight;
        });
    }
}
