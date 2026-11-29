using System;
using Game.Core;

namespace Game.Client
{
    // The mining town's miners' huts in each biome's look (묶음 T5 of Docs/TownLayout.md): the size of the cave's old
    // miner's hut (PropArt.OldMinerHut, three tiles by two, 48 by 58), its roof rows (LandmarkCanopy, 30) and its door
    // (columns 18 to 28), so each stands, fades and is walked into the same. Lived in, unlike the old one: a light in
    // the window, smoke or fire at the chimney, and a miner's things by the wall (a pick, a sack of ore, pit props).
    static partial class PropArt
    {
        static readonly Ramp HutSack = new Ramp(Rgba.Hex("#D8C294"), Rgba.Hex("#B09A6A"), Rgba.Hex("#80704A"), Rgba.Hex("#564A30"));

        static PixelImage Hut(Action<PixelImage> draw)
        {
            const int w = 48, h = 58;
            var body = new PixelImage(w, h);
            draw(body);
            return Finish(body, ShadowLayer(w, h, w / 2f + 1, h - 3, w / 2f - 1, 3.5f));
        }

        // Upright boards from row y0 to y1 with a post at each end, the right end in shade.
        static void BoardWall(PixelImage b, int y0, int y1, Ramp boards, Ramp posts, int salt)
        {
            for (int y = y0; y < y1; y++)
                for (int x = 4; x < 44; x++)
                    b[x, y] = (x - 4) % 4 == 3 ? boards.Dark : x > 39 ? boards.Shade : PixelNoise.Value((x - 4) / 4, 2, salt) < 0.3f ? boards.Shade.Mix(boards.Main, 0.6f) : boards.Main;
            foreach (int post in new[] { 4, 41 })
            {
                Rect(b, post, y0, 3, y1 - y0, posts.Shade);
                Rect(b, post, y0 + 1, 1, y1 - y0 - 1, posts.Main);
            }
        }

        // A pick leant on the wall, its haft's foot at (x, y).
        static void LeantPick(PixelImage b, int x, int y, Ramp iron)
        {
            Line(b, x, y, x + 4, y - 6, Timber.Light);
            Line(b, x + 2, y - 7, x + 7, y - 7, iron.Light);
            b[x + 1, y - 6] = iron.Main;
            Line(b, x + 7, y - 7, x + 8, y - 5, iron.Main);
        }

        // A sack stood open on the ground at row baseY, lumps of ore heaped in its mouth.
        static void OreSack(PixelImage b, int cx, int baseY, Rgba ore, Rgba glint)
        {
            LitOval(b, cx, baseY - 3, 3.4f, 3.2f, HutSack);
            Rect(b, cx - 2, baseY - 7, 5, 1, HutSack.Shade);
            Rect(b, cx - 2, baseY - 8, 4, 1, ore);
            Rect(b, cx - 1, baseY - 9, 2, 1, ore);
            b[cx - 1, baseY - 9] = glint;
            b[cx + 1, baseY - 8] = glint;
        }

        // Pit props stacked on their sides, ends on: two below and one on top, the stack's foot on row baseY.
        static void PropStack(PixelImage b, int x, int baseY, Ramp wood)
        {
            foreach (var (px, py) in new[] { (x, baseY - 3), (x + 4, baseY - 3), (x + 2, baseY - 6) })
            {
                Rect(b, px, py, 3, 3, wood.Main);
                Rect(b, px, py, 3, 1, wood.Light);
                b[px + 1, py + 1] = wood.Dark;
                b[px + 2, py + 2] = wood.Shade;
            }
        }

        // The plain look's (the dirt cave's mining town, and the forest's, the crystal cave's, the lake's): the cave's old
        // hut as it was when kept. A sound board roof under a ridge pole, a chimney of cave stone smoking, warm boards in a
        // timber frame, the door shut and strapped, a light in the window over a sill, the lantern lit; copper ore in a
        // sack, pit props and a pick at the wall. No moss, no gap in the roof, nothing boarded up.
        static PixelImage PlainMinerHut() => Hut(b =>
        {
            // Warmer than the old hut's grey boards (made here: the ramps they mix are other files' statics).
            var board = new Ramp(PlankWall.Light.Mix(Wood.Light, 0.45f), PlankWall.Light.Mix(Wood.Main, 0.3f), PlankWall.Main, PlankWall.Shade);
            var roof = new Ramp(Plank.Light.Mix(Timber.Light, 0.3f), Plank.Main.Mix(Timber.Main, 0.3f), Plank.Shade.Mix(Timber.Shade, 0.3f), Plank.Dark);
            // The chimney and its smoke.
            Blocks(b, 32, 40, 7, 18, CaveRock, 4, 6, 61);
            Rect(b, 31, 5, 10, 2, CaveRock.Light);
            Rect(b, 33, 5, 6, 1, CaveRock.Dark);
            foreach (var (sx, sy, r, a) in new[] { (35.5f, 3.5f, 1.6f, 190), (38f, 2f, 2f, 150), (41f, 0.8f, 1.7f, 100) })
                Oval(b, sx, sy, r, r * 0.8f, new Rgba(226, 220, 212, (byte)a));
            PlankRoof(b, 48, 8, 30, roof, 9);
            // The ridge pole, its ends past the gables.
            Rect(b, 5, 8, 38, 2, Timber.Main);
            Rect(b, 5, 8, 38, 1, Timber.Light);
            Rect(b, 40, 8, 3, 2, Timber.Shade);
            BoardWall(b, 30, 52, board, Timber, 63);
            // A rail across the boards at the sill's height.
            Rect(b, 7, 44, 34, 1, Timber.Shade);
            EaveShade(b, 4, 44, 30);
            // The door shut under its lintel, two iron straps and a latch.
            Rect(b, 17, 35, 12, 1, Timber.Light);
            Door(b, 18, 36, 10, 16, DarkWood);
            Rect(b, 18, 40, 10, 1, OldIron.Main);
            Rect(b, 18, 47, 10, 1, OldIron.Main);
            foreach (int x in new[] { 19, 26 })
            {
                b[x, 40] = OldIron.Light;
                b[x, 47] = OldIron.Light;
            }
            // The window: a light inside, shutters folded back, a sill.
            LitWindow(b, 32, 36, 9, 8);
            Rect(b, 30, 37, 2, 6, Timber.Main);
            Rect(b, 30, 37, 1, 6, Timber.Light);
            Rect(b, 41, 37, 2, 6, Timber.Shade);
            Rect(b, 31, 44, 11, 1, Timber.Light);
            // The lantern alight on its hook.
            Rect(b, 9, 35, 5, 1, OldIron.Dark);
            HangLantern(b, 9, 37);
            // The footing and the step, swept.
            Rect(b, 3, 52, 42, 3, CaveRock.Shade);
            for (int x = 4; x < 43; x += 6)
            {
                Rect(b, x, 52, 5, 1, CaveRock.Main);
                b[x + 5, 53] = CaveRock.Dark;
            }
            Rect(b, 16, 53, 14, 2, CaveRock.Light);
            Rect(b, 16, 55, 14, 1, CaveRock.Main);
            // The miner's things: pit props by the lantern, the pick and a sack of copper ore under the window.
            PropStack(b, 5, 55, Timber);
            LeantPick(b, 38, 54, Iron);
            OreSack(b, 34, 56, Copper.Main, Copper.Light);
        });

        // The ice cave's: a board shanty under snow, the boards showing where it slid off, icicles along the eave, a
        // chimney of cut ice smoking, frost on the lit window, snow on the step and in drifts at the corners.
        static PixelImage FrostMinerHut() => Hut(b =>
        {
            Blocks(b, 32, 40, 4, 18, IceBlock, 4, 6, 83);
            Rect(b, 31, 3, 10, 2, IceBlock.Light);
            SnowOn(b, 31, 1, 10);
            for (int i = 0; i < 3; i++) Oval(b, 37 + i * 2, 0, 3, 1.5f, new Rgba(214, 226, 236, (byte)(150 - i * 40)));
            PlankRoof(b, 48, 8, 30, new Ramp(Plank.Light.Scale(0.94f), Plank.Main.Scale(0.92f), Plank.Shade, Plank.Dark), 9);
            for (int y = 8; y < 30; y++)
                for (int x = 2; x < 46; x++)
                {
                    if (b[x, y].A == 0) continue;
                    // The snow went off whole boards low on the roof.
                    if (y > 18 + (int)(PixelNoise.Value((x - 2) / 5, 3, 85) * 6) && PixelNoise.Value((x - 2) / 5, 1, 85) < 0.34f) continue;
                    float t = (x - 2f) / 44f, n = PixelNoise.Value(x / 3, y / 3, 86);
                    b[x, y] = t > 0.84f ? SnowLie.Shade : y < 13 ? SnowLie.Light : n > 0.72f ? SnowLie.Light : n < 0.16f ? SnowLie.Shade.Mix(SnowLie.Main, 0.5f) : SnowLie.Main;
                }
            Rect(b, 2, 27, 44, 2, SnowLie.Light);
            Rect(b, 2, 29, 44, 1, SnowLie.Shade);
            BoardWall(b, 30, 52, RimedLog, RimedLog, 87);
            EaveShade(b, 4, 44, 30);
            Icicles(b, 3, 45, 31, 17, 4);
            // The door under a lintel with snow on it, banded in iron.
            Rect(b, 17, 35, 12, 1, DarkWood.Light);
            SnowOn(b, 17, 33, 12);
            Door(b, 18, 36, 10, 16, DarkWood);
            Rect(b, 18, 41, 10, 1, Iron.Main);
            Rect(b, 18, 47, 10, 1, Iron.Main);
            FrostWindow(b, 32, 36, 9, 7);
            FrostLantern(b, 9, 35);
            Rect(b, 3, 52, 42, 3, DarkStone.Shade);
            for (int x = 4; x < 43; x += 6) Rect(b, x, 52, 5, 1, DarkStone.Main);
            Rect(b, 16, 53, 14, 2, SnowLie.Main);
            Rect(b, 16, 53, 14, 1, SnowLie.Light);
            // A sack of blue ore and the pit props under a cap of snow, the pick by the window.
            OreSack(b, 11, 53, ClearIce.Shade, FrostBerry);
            PropStack(b, 30, 53, RimedLog);
            Rect(b, 32, 46, 3, 1, SnowLie.Light);
            Rect(b, 30, 49, 2, 1, SnowLie.Light);
            LeantPick(b, 37, 54, Iron);
            Heap(b, 5, 56, 4, 3.5f, SnowLie);
            Heap(b, 44, 56, 3.5f, 3, SnowLie);
        });

        // The sand cave's: mud brick under a flat roof with a clay smoke pot and a water jar on it, the beam ends
        // showing, a striped cloth for shade over a teal door, picks hung on a rail by it, ore in a sack at the wall.
        static PixelImage DesertMinerHut() => Hut(b =>
        {
            FlatRoof(b, 2, 46, 8, 30, 91);
            // On the roof: the smoke pot (dark at its mouth), a jar, a coil of rope.
            Column(b, 33, 13, 6, 9, ClayPot);
            Rect(b, 32, 12, 8, 2, ClayPot.Light);
            Rect(b, 34, 12, 4, 1, Hollow);
            LitOval(b, 14, 21, 3.2f, 3.6f, ClayPot);
            Rect(b, 13, 16, 3, 2, ClayPot.Shade);
            Oval(b, 24, 22, 3, 2, HutSack.Shade);
            Oval(b, 24, 22, 1.2f, 0.8f, Adobe.Shade);
            Rect(b, 2, 26, 44, 1, Adobe.Light);
            AdobeWall(b, 4, 44, 30, 52, 93);
            BeamEnds(b, 8, 42, 32);
            // The cloth over the door on two poles.
            for (int x = 14; x < 32; x++)
            {
                bool red = (x - 14) / 3 % 2 == 0;
                Rect(b, x, 34, 1, 3, red ? AwningRed.Main : AwningCream);
                b[x, 34] = red ? AwningRed.Light : Rgba.White;
                if ((x - 14) % 3 == 1) b[x, 37] = red ? AwningRed.Shade : AwningCream.Scale(0.8f);
            }
            foreach (int px in new[] { 14, 31 }) Rect(b, px, 37, 1, 15, DarkWood.Main);
            ArchDoor(b, 18, 38, 10, 14);
            ArchWindow(b, 33, 38, 8, 8);
            // The pick rail: two picks hung by their heads.
            Rect(b, 6, 39, 7, 1, DarkWood.Dark);
            foreach (var (px, py) in new[] { (7, 40), (11, 42) })
            {
                Rect(b, px, py + 1, 1, 8, Timber.Light);
                Rect(b, px - 1, py, 3, 1, Iron.Light);
                b[px - 2, py + 1] = Iron.Main;
                b[px + 2, py + 1] = Iron.Main;
            }
            // Where the plaster fell, bricks.
            Rect(b, 36, 48, 5, 2, Sandstone.Shade);
            b[38, 48] = Sandstone.Dark;
            SandFooting(b, 3, 45, 52);
            Rect(b, 16, 53, 14, 2, Sandstone.Light);
            OreSack(b, 37, 55, Copper.Shade, Gold.Main);
            PropStack(b, 5, 55, Timber);
        });

        // The lava zone's: boards burnt black and strapped in iron under a plate roof, an iron stovepipe with fire at
        // its mouth, a barred window with the fire low in it, an iron door, a lantern alight, coal and ore at the wall.
        static PixelImage EmberMinerHut() => Hut(b =>
        {
            Column(b, 33, 2, 5, 16, Iron);
            Rect(b, 32, 1, 7, 2, Iron.Dark);
            Rect(b, 33, 0, 5, 1, ForgeLight);
            Rect(b, 34, 0, 3, 1, ForgeCore);
            PlateRoof(b, 48, 8, 30, 7);
            BoardWall(b, 30, 52, CharLog, CharLog, 97);
            EaveShade(b, 4, 44, 31, 0.7f);
            // The iron bands across the boards, riveted, and the straps up the corners.
            foreach (int band in new[] { 34, 48 })
            {
                Rect(b, 4, band, 40, 1, Iron.Shade);
                for (int x = 6; x < 44; x += 4) b[x, band] = Iron.Light;
            }
            foreach (int x in new[] { 4, 41 }) IronStrap(b, x, 31, 52);
            IronDoor(b, 19, 38, 8, 14);
            EmberWindow(b, 32, 37, 9, 8);
            // The lantern by the door.
            Rect(b, 9, 36, 5, 1, Iron.Dark);
            Rect(b, 9, 37, 5, 1, Iron.Shade);
            Rect(b, 10, 38, 3, 4, ForgeLight);
            b[11, 39] = ForgeCore;
            Rect(b, 9, 42, 5, 1, Iron.Dark);
            BasaltFooting(b, 3, 45, 52);
            Rect(b, 16, 53, 14, 2, BasaltBlock.Light);
            // Coal heaped at the corner, a sack of ore that glows, the props and the pick.
            LitOval(b, 8, 54.5f, 4, 2.6f, Coal);
            b[7, 53] = ForgeLight;
            b[10, 54] = ForgeDeep;
            OreSack(b, 33, 55, Coal.Main, ForgeLight);
            PropStack(b, 38, 55, CharLog);
            LeantPick(b, 7, 52, Iron);
        });
    }
}
