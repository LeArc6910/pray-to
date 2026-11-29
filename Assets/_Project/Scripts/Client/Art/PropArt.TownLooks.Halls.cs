using System;
using Game.Core;

namespace Game.Client
{
    // The rest of the towns' buildings in each biome's look (묶음 T5 of Docs/TownLayout.md): the smithy, the temple, the
    // barracks, the stable, the market stall and the palace, in frost, desert and ember, with the brushes and colours of
    // the inn and the shop (PropArt.TownLooks.cs). Each is the plain one's size, roof rows and door.
    static partial class PropArt
    {
        static readonly Ramp TealTile = new Ramp(Rgba.Hex("#7CCCC4"), Rgba.Hex("#3E8E8E"), Rgba.Hex("#2C6A6C"), Rgba.Hex("#1C4648"));
        static readonly Ramp PalmLog = new Ramp(Rgba.Hex("#C8A070"), Rgba.Hex("#96703E"), Rgba.Hex("#6E4E2A"), Rgba.Hex("#46301A"));
        static readonly Ramp CharLog = new Ramp(Rgba.Hex("#6A5248"), Rgba.Hex("#44322C"), Rgba.Hex("#2C201C"), Rgba.Hex("#1A1210"));
        static readonly Rgba StallDark = Rgba.Hex("#2A1E18");

        // ---- Brushes ----

        // SnowRoof between two columns (a roof that does not span the picture).
        static void SnowRoofSpan(PixelImage image, int x0, int x1, int top, int bottom, int salt)
        {
            for (int y = top; y < bottom; y++)
            {
                int inset = Math.Max(0, (14 - (y - top)) / 4);
                for (int x = x0 + inset; x < x1 - inset; x++)
                {
                    float t = (x - x0) / (float)(x1 - x0);
                    bool bare = y > top + 12 && PixelNoise.Value((x + (y - top) / 6 * 3) / 6, (y - top) / 6, salt) < 0.24f && PixelNoise.Value(x / 2, y / 2, salt + 3) < 0.85f;
                    Rgba color;
                    if (bare) color = (y - top) % 6 == 5 ? Slate.Dark : (x + (y - top) / 6 * 3) % 7 == 0 ? Slate.Shade : t > 0.82f ? Slate.Shade : Slate.Main;
                    else
                    {
                        float n = PixelNoise.Value(x / 3, y / 3, salt + 1);
                        color = t > 0.84f ? SnowLie.Shade : y < top + 5 ? SnowLie.Light : n > 0.72f ? SnowLie.Light : n < 0.16f ? SnowLie.Shade.Mix(SnowLie.Main, 0.5f) : SnowLie.Main;
                    }
                    image[x, y] = color;
                }
            }
            Rect(image, x0, bottom - 3, x1 - x0, 2, SnowLie.Light);
            Rect(image, x0, bottom - 1, x1 - x0, 1, SnowLie.Shade);
            Rect(image, x1 - 7, bottom - 3, 7, 2, SnowLie.Main);
            Rect(image, x0, bottom, x1 - x0, 1, Slate.Dark);
            for (int x = x0 + 6; x < x1 - 6; x += 9) Heap(image, x + PixelNoise.Hash(x, salt, 5) % 3, top + 1, 5, 2.4f, SnowLie);
        }

        // PlateRoof between two columns.
        static void PlateRoofSpan(PixelImage image, int x0, int x1, int top, int bottom, int salt)
        {
            int tall = bottom - top;
            for (int y = top; y < bottom; y++)
            {
                int inset = Math.Max(0, (12 - (y - top)) / 3);
                int course = (y - top) * 3 / tall, row = (y - top) - course * tall / 3;
                for (int x = x0 + inset; x < x1 - inset; x++)
                {
                    int along = (x + course % 2 * 7) / 14, edge = (x + course % 2 * 7) % 14;
                    float t = (x - x0) / (float)(x1 - x0);
                    float tone = PixelNoise.Value(along, course, salt);
                    var color = t > 0.84f ? ForgePlate.Shade : y < top + 3 ? ForgePlate.Light : tone > 0.7f ? ForgePlate.Main.Mix(ForgePlate.Light, 0.35f) : tone < 0.2f ? ForgePlate.Shade : ForgePlate.Main;
                    if (row == tall / 3 - 1) color = ForgePlate.Dark;
                    else if (edge == 0) color = ForgePlate.Dark;
                    else if (row == tall / 3 - 2) color = color.Mix(ForgePlate.Light, 0.35f);
                    else if ((edge == 2 || edge == 12) && row == 1) color = ForgePlate.Light.Mix(Rgba.White, 0.2f);
                    else if (tone < 0.16f && PixelNoise.Hash(x, y, salt + 3) % 6 == 0) color = Rgba.Hex("#7A4A34");
                    image[x, y] = color;
                }
            }
            Rect(image, x0, bottom - 1, x1 - x0, 2, ForgePlate.Dark);
        }

        // A gable seen from the front (a triangle widening down from its peak), each row coloured by where it is.
        static void Gable(PixelImage b, int cx, int top, int bottom, int spread, int first, int widest, Func<int, int, float, Rgba> color)
        {
            for (int y = top; y < bottom; y++)
            {
                int half = Math.Min(widest, (y - top) * spread + first);
                for (int x = cx - half; x < cx + half; x++) b[x, y] = color(x, y, (x - (cx - half)) / (float)Math.Max(1, half * 2));
            }
        }

        // A dome: the upper half of an oval, lit from the upper left, banded down its ribs.
        static void Dome(PixelImage b, float cx, int baseY, float rx, float ry, Ramp ramp, int ribs = 0)
        {
            Cap(b, cx, baseY, rx, ry, ramp);
            if (ribs <= 0) return;
            for (int y = (int)(baseY - ry); y < baseY; y++)
                for (int x = (int)(cx - rx); x <= (int)(cx + rx); x++)
                {
                    if (b[x, y].A == 0) continue;
                    float dy = (baseY - y) / ry, wide = rx * MathF.Sqrt(Math.Max(0, 1 - dy * dy));
                    if (wide < 2) continue;
                    float u = (x + 0.5f - cx) / wide;
                    int band = (int)MathF.Floor((u + 1) * ribs / 2f);
                    float edge = (u + 1) * ribs / 2f - band;
                    if (edge < 0.18f && band > 0) b[x, y] = b[x, y].Scale(0.82f);
                }
        }

        // A gold finial: a stem and a ball on top of a dome.
        static void Finial(PixelImage b, int x, int top, int bottom)
        {
            Rect(b, x, top + 2, 2, bottom - top - 2, Gold.Main);
            Rect(b, x - 1, top + 1, 4, 3, Gold.Main);
            Rect(b, x, top, 2, 1, Gold.Light);
            b[x - 1, top + 1] = Gold.Light;
            b[x + 2, top + 3] = Gold.Shade;
        }

        // A hanging banner with an emblem.
        static void Banner(PixelImage b, int x, int y, int w, int h, Ramp cloth, Rgba bar, Rgba emblem)
        {
            Rect(b, x, y, w, h, cloth.Main);
            Rect(b, x + w - 2, y, 2, h, cloth.Shade);
            Rect(b, x, y, w, 2, bar);
            Rect(b, x + w / 2 - 1, y + h / 3, 3, 4, emblem);
            b[x, y + h - 1] = Rgba.Clear;
            b[x + w - 1, y + h - 1] = Rgba.Clear;
            b[x + w / 2, y + h - 1] = Rgba.Clear;
        }

        // A plank door banded with iron under a lintel with snow on it.
        static void FrostDoor(PixelImage b, int x, int y, int w, int h)
        {
            Rect(b, x - 2, y - 2, w + 4, 2, DarkWood.Light);
            SnowOn(b, x - 2, y - 4, w + 4);
            Door(b, x, y, w, h, DarkWood);
            Rect(b, x, y + 5, w, 1, Iron.Main);
            Rect(b, x, y + h - 6, w, 1, Iron.Main);
        }

        // A forge under a lean-to: the dark inside, the hearth alight, an anvil before it.
        static void ForgeNook(PixelImage b, int x, int y0, int y1, Ramp hearth, Rgba fire, Rgba core)
        {
            Rect(b, x, y0, 15, y1 - y0, StallDark);
            Rect(b, x + 2, y1 - 14, 11, 8, hearth.Main);
            Rect(b, x + 2, y1 - 14, 11, 1, hearth.Light);
            Rect(b, x + 3, y1 - 13, 9, 4, fire);
            Rect(b, x + 5, y1 - 12, 5, 2, core);
            Rect(b, x + 2, y1 - 6, 10, 3, Iron.Main);
            Rect(b, x + 4, y1 - 7, 6, 1, Iron.Light);
            Rect(b, x + 5, y1 - 3, 4, 3, Iron.Shade);
        }

        // ---- The smithy (80 by 82, roof 38): the house on the left, the forge under a lean-to on the right ----

        static PixelImage FrostSmithy() => Building(80, 82, b =>
        {
            Column(b, 12, 2, 10, 30, DarkStone);
            Rect(b, 11, 1, 12, 2, DarkStone.Light);
            SnowOn(b, 11, -1, 12);
            Rect(b, 11, 0, 12, 1, SnowLie.Light);
            for (int i = 0; i < 3; i++) Oval(b, 19 + i * 2, 0, 3, 1.5f, new Rgba(214, 226, 236, 150 - i * 40));
            IceCourses(b, 5, 57, 38, 76, 83);
            SnowRoofSpan(b, 2, 60, 14, 38, 17);
            // The chimney's foot comes through the snow, the snow melted back round it.
            Column(b, 12, 14, 10, 10, DarkStone);
            Rect(b, 10, 23, 14, 2, Slate.Main);
            Rect(b, 11, 24, 12, 1, Slate.Shade);
            EaveShade(b, 5, 57, 39);
            Icicles(b, 4, 58, 39, 21);
            FrostWindow(b, 12, 46, 9, 8);
            FrostDoor(b, 32, 58, 12, 18);
            FrostLantern(b, 47, 58);
            // The lean-to: rimed posts, a plank roof under snow, the forge the one warm thing.
            ForgeNook(b, 60, 50, 76, DarkStone, Flame, FlameCore);
            Rect(b, 60, 38, 15, 12, Slate.Dark);
            Rect(b, 60, 38, 15, 2, Slate.Dark.Scale(0.8f));
            Rect(b, 57, 34, 21, 4, RimedLog.Main);
            Rect(b, 57, 37, 21, 1, RimedLog.Dark);
            SnowOn(b, 57, 32, 21);
            Rect(b, 57, 34, 21, 1, SnowLie.Main);
            foreach (int x in new[] { 58, 75 })
            {
                Rect(b, x, 38, 2, 38, RimedLog.Shade);
                Rect(b, x, 38, 1, 38, RimedLog.Main);
            }
            Icicles(b, 58, 77, 38, 29, 4);
            Rect(b, 4, 76, 74, 3, DarkStone.Shade);
            for (int x = 5; x < 76; x += 6) Rect(b, x, 76, 5, 1, DarkStone.Main);
            Rect(b, 30, 76, 16, 2, SnowLie.Main);
            Rect(b, 30, 76, 16, 1, SnowLie.Light);
            Heap(b, 9, 79, 7, 5, SnowLie);
            Heap(b, 53, 79, 4, 3, SnowLie);
            Heap(b, 24, 79, 4, 2.5f, SnowLie);
        });

        static PixelImage DesertSmithy() => Building(80, 82, b =>
        {
            FlatRoof(b, 3, 59, 14, 38, 87);
            // The chimney: mud brick, a dark mouth, smoke; an anvil's worth of scrap and a jar on the roof.
            Column(b, 12, 4, 10, 22, Adobe);
            Rect(b, 11, 3, 12, 3, Adobe.Light);
            Rect(b, 13, 3, 8, 1, Sandstone.Dark);
            Rect(b, 11, 6, 12, 1, Adobe.Shade);
            for (int i = 0; i < 3; i++) Oval(b, 18 + i * 2, 1 - i % 2, 3, 1.5f, new Rgba(120, 104, 92, 140 - i * 36));
            LitOval(b, 32, 28, 3.2f, 3.6f, ClayPot);
            Rect(b, 31, 23, 3, 2, ClayPot.Shade);
            Rect(b, 40, 27, 9, 2, Iron.Main);
            Rect(b, 40, 27, 9, 1, Iron.Light);
            Rect(b, 42, 29, 5, 2, Iron.Shade);
            AdobeWall(b, 5, 57, 38, 76, 89);
            BeamEnds(b, 9, 54, 40);
            ArchWindow(b, 12, 47, 9, 9);
            ArchDoor(b, 32, 59, 12, 17);
            Rect(b, 48, 66, 5, 2, Sandstone.Shade);
            Rect(b, 49, 68, 4, 2, Sandstone.Main);
            // The lean-to: a striped cloth on poles, a sandstone hearth.
            Rect(b, 60, 38, 15, 12, Adobe.Shade);
            Rect(b, 60, 49, 15, 1, Adobe.Dark);
            ForgeNook(b, 60, 50, 76, Sandstone, Flame, FlameCore);
            StripedCloth(b, 57, 78, 32, 38, 3);
            for (int x = 57; x < 78; x += 3) b[x + 1, 38] = (x - 57) / 3 % 2 == 0 ? AwningRed.Shade : AwningCream.Scale(0.8f);
            foreach (int x in new[] { 58, 75 }) Rect(b, x, 39, 2, 37, DarkWood.Main);
            SandFooting(b, 4, 78, 76);
            Rect(b, 30, 76, 16, 2, Sandstone.Light);
            LitOval(b, 51, 73.5f, 3, 4, ClayPot);
            Rect(b, 50, 68, 3, 2, ClayPot.Shade);
            // A trough of water to quench in.
            Rect(b, 8, 71, 12, 5, Sandstone.Main);
            Rect(b, 8, 71, 12, 1, Sandstone.Light);
            Rect(b, 9, 72, 10, 2, Water.Main);
            Rect(b, 9, 72, 4, 1, Water.Light);
        });

        static PixelImage EmberSmithy() => Building(80, 82, b =>
        {
            Blocks(b, 5, 57, 38, 76, BasaltBlock, 6, 10, 91);
            PlateRoofSpan(b, 2, 60, 14, 38, 23);
            // The great chimney: brick, banded, alight.
            Blocks(b, 10, 24, 3, 30, ForgeBrick, 3, 5, 31);
            Rect(b, 9, 2, 16, 2, BasaltBlock.Main);
            Rect(b, 9, 2, 16, 1, BasaltBlock.Light);
            Fire(b, 17, 2, 4, 6);
            Rect(b, 10, 11, 14, 1, Iron.Shade);
            Rect(b, 10, 30, 14, 1, ForgePlate.Dark);
            Rect(b, 28, 14, 30, 2, Iron.Main);
            Rect(b, 28, 14, 30, 1, Iron.Light);
            EaveShade(b, 5, 57, 39, 0.7f);
            foreach (int x in new[] { 5, 54 }) IronStrap(b, x, 39, 76);
            EmberWindow(b, 12, 46, 9, 9);
            IronDoor(b, 32, 58, 12, 18);
            // The lean-to: iron posts and a plate roof, a hearth like a furnace mouth, slag running from it.
            Rect(b, 60, 38, 15, 12, BasaltBlock.Shade);
            Rect(b, 60, 49, 15, 1, BasaltBlock.Dark);
            ForgeNook(b, 60, 50, 76, BasaltBlock, ForgeLight, ForgeCore);
            Rect(b, 63, 67, 9, 1, ForgeDeep);
            b[67, 64] = ForgeHot;
            Rect(b, 57, 34, 21, 4, ForgePlate.Main);
            Rect(b, 57, 34, 21, 1, ForgePlate.Light);
            Rect(b, 57, 37, 21, 1, ForgePlate.Dark);
            foreach (int x in new[] { 59, 67, 75 }) b[x, 35] = ForgePlate.Light.Mix(Rgba.White, 0.2f);
            foreach (int x in new[] { 58, 75 })
            {
                Rect(b, x, 38, 2, 38, Iron.Shade);
                Rect(b, x, 38, 1, 38, Iron.Main);
            }
            BasaltFooting(b, 4, 78, 76);
            Rect(b, 30, 76, 16, 2, BasaltBlock.Light);
            LitOval(b, 13, 76, 6, 3.5f, Coal);
            b[11, 75] = ForgeLight;
            b[15, 76] = ForgeDeep;
            // Ingots stacked by the door.
            Rect(b, 47, 73, 6, 3, Iron.Main);
            Rect(b, 47, 73, 6, 1, Iron.Light);
            Rect(b, 48, 70, 4, 3, Iron.Shade);
            Rect(b, 48, 70, 4, 1, Iron.Main);
        });

        // ---- The temple (96 by 100, roof 31): a pediment (or a dome) on four columns, a round window over the door ----

        static void TempleSteps(PixelImage b, Rgba first, Rgba second)
        {
            for (int s = 0; s < 3; s++) Rect(b, 6 + s * 2, 88 + s * 2, 84 - s * 4, 2, s % 2 == 0 ? first : second);
        }

        static PixelImage FrostTemple() => Building(96, 100, b =>
        {
            // The pediment: ice, snow lying down both slopes, the gold disc.
            Gable(b, 48, 8, 30, 2, 2, 44, (x, y, t) => t < 0.1f || t > 0.9f || y < 12 ? SnowLie.Light : t > 0.72f ? IceBlock.Shade : (y - 8) % 6 == 5 ? IceBlock.Shade : IceBlock.Main);
            for (int y = 9; y < 30; y++)
            {
                int half = (y - 8) * 2 + 2;
                Rect(b, 48 - half, y, 4, 1, SnowLie.Light);
                Rect(b, 48 + half - 4, y, 4, 1, SnowLie.Main);
                b[48 + half - 1, y] = SnowLie.Shade;
            }
            Rect(b, 4, 28, 88, 3, IceBlock.Shade);
            SnowOn(b, 4, 27, 88);
            Rect(b, 44, 15, 8, 7, Gold.Main);
            Rect(b, 45, 16, 3, 2, Gold.Light);
            Rect(b, 44, 21, 8, 1, Gold.Shade);
            Heap(b, 48, 9, 5, 3, SnowLie);
            IceCourses(b, 8, 88, 31, 88, 97);
            EaveShade(b, 8, 88, 31);
            Icicles(b, 5, 91, 31, 33, 6);
            // The round window: pale blue glass that glows, leaded in gold.
            Rect(b, 41, 36, 14, 14, Slate.Shade);
            Rect(b, 43, 38, 10, 10, FrostGlow);
            Rect(b, 44, 39, 3, 3, FrostCore);
            Rect(b, 47, 38, 2, 10, Gold.Main);
            Rect(b, 43, 42, 10, 2, Gold.Main);
            SnowOn(b, 40, 50, 16);
            foreach (int x in new[] { 19, 71 })
            {
                LitWindow(b, x, 46, 7, 11);
                SnowOn(b, x - 1, 57, 9);
            }
            FrostDoor(b, 41, 62, 14, 26);
            FrostLantern(b, 34, 62);
            FrostLantern(b, 58, 62);
            // The columns: clear ice, snow on their capitals.
            foreach (int x in new[] { 12, 26, 64, 78 })
            {
                Column(b, x, 32, 6, 56, ClearIce);
                for (int y = 40; y < 86; y += 9) b[x + 1 + y / 9 % 3, y] = FrostCore;
                Rect(b, x - 1, 31, 8, 2, SnowLie.Light);
                Rect(b, x - 1, 33, 8, 1, ClearIce.Shade);
                Rect(b, x - 1, 86, 8, 2, ClearIce.Shade);
            }
            TempleSteps(b, SnowLie.Main, DarkStone.Main);
            Rect(b, 6, 88, 84, 1, SnowLie.Light);
            Heap(b, 8, 94, 6, 4, SnowLie);
            Heap(b, 89, 94, 5, 3.5f, SnowLie);
        });

        static PixelImage DesertTemple() => Building(96, 100, b =>
        {
            // The dome over the hall, teal tile, a gold finial; a small turret at each end of the parapet.
            Dome(b, 48, 28, 27, 20, TealTile, 8);
            Finial(b, 47, 2, 9);
            foreach (int x in new[] { 6, 80 })
            {
                Rect(b, x, 18, 10, 10, Adobe.Main);
                Rect(b, x, 18, 2, 10, Adobe.Light);
                Rect(b, x + 7, 18, 3, 10, Adobe.Shade);
                Cap(b, x + 5, 18, 5.5f, 5, TealTile);
                Rect(b, x + 4, 11, 2, 2, Gold.Main);
                Rect(b, x + 4, 22, 2, 4, Sandstone.Dark);
            }
            Rect(b, 4, 26, 88, 5, Adobe.Main);
            Rect(b, 4, 26, 88, 2, Adobe.Light);
            Rect(b, 4, 30, 88, 1, Adobe.Shade);
            for (int x = 6; x < 90; x += 6) Rect(b, x, 28, 3, 1, TealTile.Main);
            AdobeWall(b, 8, 88, 31, 88, 101);
            // The round window: a star of teal and gold in a sandstone ring.
            Rect(b, 41, 37, 14, 12, Sandstone.Dark);
            Rect(b, 43, 36, 10, 14, Sandstone.Dark);
            Rect(b, 43, 38, 10, 10, WindowLight);
            Rect(b, 44, 39, 3, 2, WindowCore);
            Rect(b, 47, 38, 2, 10, TealTile.Main);
            Rect(b, 43, 42, 10, 2, TealTile.Main);
            Rect(b, 47, 42, 2, 2, Gold.Main);
            foreach (int x in new[] { 19, 71 }) ArchWindow(b, x, 46, 7, 11);
            // A band of tile over the door and the door in its arch.
            Rect(b, 36, 55, 24, 3, TealTile.Shade);
            for (int x = 37; x < 59; x += 3) b[x, 56] = Gold.Main;
            ArchDoor(b, 41, 62, 14, 26);
            foreach (int x in new[] { 12, 26, 64, 78 })
            {
                Column(b, x, 32, 6, 56, Sandstone);
                Rect(b, x - 1, 31, 8, 2, Adobe.Light);
                Rect(b, x - 1, 33, 8, 1, Sandstone.Shade);
                Rect(b, x, 40, 6, 1, TealTile.Main);
                Rect(b, x - 1, 86, 8, 2, Sandstone.Shade);
            }
            TempleSteps(b, Sandstone.Light, Sandstone.Main);
            LitOval(b, 36, 85, 2.6f, 3.2f, ClayPot);
            LitOval(b, 60, 85, 2.6f, 3.2f, ClayPot);
        });

        static PixelImage EmberTemple() => Building(96, 100, b =>
        {
            // The pediment: basalt edged in iron, a disc of fire.
            Gable(b, 48, 8, 30, 2, 2, 44, (x, y, t) => t < 0.06f || t > 0.94f ? Iron.Main : y < 12 ? BasaltBlock.Light : t > 0.72f ? BasaltBlock.Shade : (y - 8) % 6 == 5 ? BasaltBlock.Dark : BasaltBlock.Main);
            Rect(b, 4, 28, 88, 3, BasaltBlock.Shade);
            Rect(b, 4, 28, 88, 1, Iron.Main);
            for (int x = 7; x < 90; x += 8) b[x, 29] = Iron.Light;
            Rect(b, 43, 14, 10, 9, Iron.Dark);
            Rect(b, 44, 15, 8, 7, ForgeLight);
            Rect(b, 45, 16, 6, 5, ForgeCore);
            Rect(b, 46, 17, 3, 2, ForgeHot);
            Fire(b, 48, 8, 2.5f, 6);
            Blocks(b, 8, 88, 31, 88, BasaltBlock, 6, 10, 103);
            EaveShade(b, 8, 88, 31, 0.7f);
            // The round window: fire behind an iron grate.
            Rect(b, 41, 36, 14, 14, Iron.Dark);
            Rect(b, 43, 38, 10, 10, ForgeLight);
            Rect(b, 44, 39, 4, 3, ForgeCore);
            Rect(b, 43, 45, 10, 3, ForgeDeep);
            Rect(b, 47, 38, 2, 10, Iron.Shade);
            Rect(b, 43, 42, 10, 2, Iron.Shade);
            foreach (int x in new[] { 19, 71 }) EmberWindow(b, x, 46, 7, 11);
            IronDoor(b, 41, 62, 14, 26);
            Rect(b, 41, 74, 14, 1, Iron.Main);
            Brazier(b, 33, 74, 88);
            Brazier(b, 56, 74, 88);
            // The columns: basalt drums banded with iron.
            foreach (int x in new[] { 12, 26, 64, 78 })
            {
                Column(b, x, 32, 6, 56, BasaltBlock);
                for (int y = 44; y < 86; y += 14) Rect(b, x, y, 6, 1, Iron.Main);
                Rect(b, x - 1, 31, 8, 2, BasaltBlock.Light);
                Rect(b, x - 1, 33, 8, 1, BasaltBlock.Dark);
                Rect(b, x - 1, 86, 8, 2, BasaltBlock.Shade);
            }
            TempleSteps(b, BasaltBlock.Light, BasaltBlock.Main);
            Rect(b, 30, 90, 36, 1, ForgeDeep);
            Rect(b, 36, 90, 24, 1, ForgeLight);
        });

        // ---- The barracks (112 by 82, roof 38): a long hall, two pennants, narrow windows, a double door, a shield ----

        static readonly int[] BarracksWindows = { 12, 26, 72, 86, 98 };

        static PixelImage FrostBarracks() => Building(112, 82, b =>
        {
            Pennant(b, 10, 2, Paint);
            Pennant(b, 96, 2, Paint);
            IceCourses(b, 5, 107, 38, 76, 107);
            SnowRoof(b, 112, 14, 38, 27);
            EaveShade(b, 5, 107, 39);
            Icicles(b, 4, 108, 39, 37);
            foreach (int x in BarracksWindows)
            {
                LitWindow(b, x, 46, 6, 10);
                SnowOn(b, x - 1, 56, 8);
            }
            Rect(b, 42, 54, 25, 2, DarkWood.Light);
            SnowOn(b, 42, 52, 25);
            foreach (int x in new[] { 44, 55 })
            {
                Door(b, x, 56, 10, 20, DarkWood);
                Rect(b, x, 61, 10, 1, Iron.Main);
                Rect(b, x, 70, 10, 1, Iron.Main);
            }
            // The shield: blue, a pale star.
            Rect(b, 49, 43, 12, 8, Paint.Main);
            Rect(b, 49, 43, 12, 1, Paint.Light);
            Rect(b, 54, 43, 2, 8, FrostCore);
            Rect(b, 52, 46, 6, 2, FrostCore);
            FrostLantern(b, 36, 58);
            FrostLantern(b, 69, 58);
            // Spears stacked against the wall, rime on them.
            foreach (int x in new[] { 19, 21, 23 }) Rect(b, x, 60, 1, 16, RimedLog.Main);
            foreach (int x in new[] { 19, 21, 23 }) b[x, 59] = Iron.Light;
            Rect(b, 4, 76, 104, 3, DarkStone.Shade);
            for (int x = 5; x < 106; x += 6) Rect(b, x, 76, 5, 1, DarkStone.Main);
            Rect(b, 42, 76, 25, 2, SnowLie.Main);
            Rect(b, 42, 76, 25, 1, SnowLie.Light);
            Heap(b, 10, 79, 8, 5, SnowLie);
            Heap(b, 102, 79, 6, 4, SnowLie);
            Heap(b, 82, 79, 4, 2.5f, SnowLie);
            Heap(b, 30, 79, 4, 2.5f, SnowLie);
        });

        static PixelImage DesertBarracks() => Building(112, 82, b =>
        {
            Pennant(b, 10, 2, AwningRed);
            Pennant(b, 96, 2, AwningRed);
            FlatRoof(b, 3, 109, 14, 38, 109);
            // On the roof: a watch awning, a rack of spears, jars.
            StripedCloth(b, 60, 92, 20, 31);
            for (int x = 60; x < 92; x += 4) b[x + 1, 31] = (x - 60) / 4 % 2 == 0 ? AwningRed.Shade : AwningCream.Scale(0.8f);
            foreach (int px in new[] { 60, 91 }) Rect(b, px, 31, 1, 3, DarkWood.Main);
            Rect(b, 22, 27, 16, 1, DarkWood.Main);
            foreach (int x in new[] { 24, 28, 32, 36 })
            {
                Rect(b, x, 19, 1, 12, Wood.Main);
                b[x, 18] = Iron.Light;
            }
            LitOval(b, 46, 28, 3.2f, 3.6f, ClayPot);
            Rect(b, 45, 23, 3, 2, ClayPot.Shade);
            AdobeWall(b, 5, 107, 38, 76, 111);
            BeamEnds(b, 9, 104, 40);
            foreach (int x in BarracksWindows) ArchWindow(b, x, 47, 6, 10);
            // The gate: one wide arch, two leaves.
            ArchDoor(b, 44, 57, 21, 19);
            Rect(b, 54, 59, 1, 17, Sandstone.Dark);
            b[52, 67] = Gold.Main;
            b[56, 67] = Gold.Main;
            // The shield: teal, a gold sun.
            Rect(b, 49, 45, 12, 8, TealTile.Main);
            Rect(b, 49, 45, 12, 1, TealTile.Light);
            Rect(b, 53, 47, 4, 4, Gold.Main);
            Rect(b, 54, 48, 2, 2, Gold.Light);
            SandFooting(b, 4, 108, 76);
            Rect(b, 42, 76, 25, 2, Sandstone.Light);
            LitOval(b, 101, 73.5f, 3.5f, 4.5f, ClayPot);
            Rect(b, 100, 68, 3, 2, ClayPot.Shade);
            // Shields leaning on the wall.
            LitOval(b, 22, 71, 4, 5, AwningRed);
            b[22, 71] = Gold.Main;
            LitOval(b, 31, 72, 3.5f, 4, TealTile);
        });

        static PixelImage EmberBarracks() => Building(112, 82, b =>
        {
            foreach (int x in new[] { 10, 96 })
            {
                Rect(b, x, 2, 1, 14, Iron.Shade);
                Rect(b, x + 1, 3, 6, 4, Royal.Shade);
                Rect(b, x + 1, 3, 6, 1, Royal.Main);
                b[x + 7, 4] = Royal.Shade;
                b[x + 3, 5] = ForgeLight;
                b[x, 1] = Iron.Light;
            }
            Blocks(b, 5, 107, 38, 76, BasaltBlock, 6, 10, 113);
            PlateRoof(b, 112, 14, 38, 33);
            Rect(b, 20, 14, 72, 2, Iron.Main);
            Rect(b, 20, 14, 72, 1, Iron.Light);
            EaveShade(b, 5, 107, 39, 0.7f);
            foreach (int x in new[] { 5, 36, 68, 104 }) IronStrap(b, x, 39, x == 36 || x == 68 ? 54 : 76);
            foreach (int x in BarracksWindows) EmberWindow(b, x, 46, 6, 10);
            IronDoor(b, 44, 56, 21, 20);
            // The shield: iron, a flame.
            Rect(b, 49, 43, 12, 8, Iron.Shade);
            Rect(b, 49, 43, 12, 1, Iron.Light);
            Rect(b, 53, 45, 4, 5, ForgeLight);
            Rect(b, 54, 46, 2, 3, ForgeCore);
            Brazier(b, 35, 66, 76);
            Brazier(b, 68, 66, 76);
            // A rack of halberds.
            Rect(b, 16, 66, 12, 1, Iron.Shade);
            foreach (int x in new[] { 18, 22, 26 })
            {
                Rect(b, x, 60, 1, 16, DarkWood.Shade);
                Rect(b, x - 1, 59, 3, 2, Iron.Light);
            }
            BasaltFooting(b, 4, 108, 76);
            Rect(b, 42, 76, 25, 2, BasaltBlock.Light);
            LitOval(b, 100, 77, 5, 3, Coal);
            b[99, 76] = ForgeLight;
            b[102, 77] = ForgeDeep;
        });

        // ---- The stable (96 by 76, roof 34): three open stalls under a long low roof ----

        static readonly int[] Stalls = { 9, 37, 65 };

        static void StallInside(PixelImage b, int x, Ramp bedding, Rgba rail)
        {
            Rect(b, x, 44, 23, 26, StallDark);
            Rect(b, x, 62, 23, 8, bedding.Main);
            Rect(b, x, 62, 23, 1, bedding.Light);
            for (int i = x + 2; i < x + 22; i += 5) b[i, 65 + i % 3] = bedding.Shade;
            Rect(b, x, 52, 23, 2, rail);
        }

        // A horse's head and neck looking out over the rail.
        static void HorseHead(PixelImage b, int x, int y, Rgba coat, Rgba muzzle, Rgba mane, Rgba eye)
        {
            Rect(b, x, y, 7, 10, coat);
            Rect(b, x + 1, y + 8, 5, 4, muzzle);
            b[x + 2, y + 2] = eye;
            Rect(b, x, y - 2, 2, 3, mane);
            Rect(b, x + 5, y - 2, 2, 3, mane);
            Rect(b, x + 6, y + 1, 1, 6, mane);
        }

        static PixelImage FrostStable() => Building(96, 76, b =>
        {
            // Walls of rimed logs.
            for (int y = 34; y < 70; y++)
                for (int x = 5; x < 91; x++)
                    b[x, y] = (y - 34) % 5 == 4 ? RimedLog.Dark : (y - 34) % 5 == 0 ? RimedLog.Light : x > 86 ? RimedLog.Shade : RimedLog.Main;
            SnowRoof(b, 96, 14, 34, 39);
            EaveShade(b, 5, 91, 35);
            foreach (int x in new[] { 5, 33, 61, 88 })
            {
                Rect(b, x, 34, 3, 36, RimedLog.Shade);
                Rect(b, x, 34, 1, 36, RimedLog.Main);
            }
            foreach (int x in Stalls)
            {
                StallInside(b, x, Straw, RimedLog.Light);
                Rect(b, x, 51, 23, 1, SnowLie.Light);
            }
            // A shaggy grey horse under a blanket in the middle stall.
            HorseHead(b, 45, 46, Rgba.Hex("#B4B8C0"), Rgba.Hex("#8A8E98"), Rgba.Hex("#E8EEF4"), Ink);
            Rect(b, 52, 54, 6, 6, Paint.Main);
            Rect(b, 52, 54, 6, 1, Paint.Light);
            Icicles(b, 4, 92, 35, 41, 5);
            FrostLantern(b, 33, 38);
            // Hay under snow in the first stall, a bucket iced over.
            Rect(b, 12, 58, 9, 4, Straw.Main);
            Rect(b, 12, 57, 9, 1, SnowLie.Light);
            Rect(b, 80, 64, 6, 6, RimedLog.Shade);
            Rect(b, 80, 64, 6, 1, ClearIce.Light);
            Rect(b, 4, 70, 88, 3, DarkStone.Shade);
            for (int x = 5; x < 90; x += 6) Rect(b, x, 70, 5, 1, DarkStone.Main);
            Heap(b, 8, 73, 6, 4, SnowLie);
            Heap(b, 90, 73, 5, 3.5f, SnowLie);
            Heap(b, 62, 73, 4, 2.5f, SnowLie);
        });

        static PixelImage DesertStable() => Building(96, 76, b =>
        {
            FlatRoof(b, 3, 93, 14, 34, 117);
            // On the roof: bundles of fodder, a jar.
            foreach (int x in new[] { 12, 24 })
            {
                Rect(b, x, 22, 10, 6, Straw.Main);
                Rect(b, x, 22, 10, 1, Straw.Light);
                Rect(b, x, 27, 10, 1, Straw.Shade);
                Rect(b, x + 4, 22, 1, 6, DarkWood.Main);
            }
            LitOval(b, 74, 25, 3.2f, 3.6f, ClayPot);
            Rect(b, 73, 20, 3, 2, ClayPot.Shade);
            AdobeWall(b, 5, 91, 34, 70, 119);
            BeamEnds(b, 9, 88, 36);
            foreach (int x in new[] { 5, 33, 61, 88 })
            {
                Rect(b, x, 40, 3, 30, Sandstone.Main);
                Rect(b, x, 40, 1, 30, Sandstone.Light);
            }
            foreach (int x in Stalls)
            {
                StallInside(b, x, Straw, Wood.Light);
                // The stall's mouth arched in mud brick.
                Rect(b, x, 44, 2, 2, Adobe.Shade);
                b[x, 46] = Adobe.Shade;
                Rect(b, x + 21, 44, 2, 2, Adobe.Shade);
                b[x + 22, 46] = Adobe.Shade;
            }
            // A camel looking out of the middle stall.
            var camel = Rgba.Hex("#D2A86A");
            var camelShade = Rgba.Hex("#A47C46");
            Rect(b, 46, 48, 4, 10, camel);
            Rect(b, 49, 49, 1, 9, camelShade);
            Rect(b, 43, 45, 7, 5, camel);
            Rect(b, 42, 47, 3, 3, camelShade);
            b[46, 46] = Ink;
            b[48, 44] = camelShade;
            Rect(b, 44, 51, 5, 1, AwningRed.Main);
            // A water trough, a cloth over the last stall's rail.
            Rect(b, 12, 64, 12, 6, Sandstone.Main);
            Rect(b, 12, 64, 12, 1, Sandstone.Light);
            Rect(b, 13, 65, 10, 2, Water.Main);
            Rect(b, 13, 65, 4, 1, Water.Light);
            StripedCloth(b, 70, 80, 51, 58, 3);
            SandFooting(b, 4, 92, 70);
        });

        static PixelImage EmberStable() => Building(96, 76, b =>
        {
            Blocks(b, 5, 91, 34, 70, BasaltBlock, 6, 10, 121);
            PlateRoof(b, 96, 14, 34, 43);
            EaveShade(b, 5, 91, 35, 0.7f);
            foreach (int x in new[] { 5, 33, 61, 88 }) IronStrap(b, x, 35, 70);
            var ash = new Ramp(Rgba.Hex("#A89A8C"), Rgba.Hex("#7C6E64"), Rgba.Hex("#584C46"), Rgba.Hex("#3A302C"));
            foreach (int x in Stalls) StallInside(b, x, ash, Iron.Main);
            // A black horse, its eye an ember.
            HorseHead(b, 45, 46, Rgba.Hex("#3A3238"), Rgba.Hex("#28222A"), Rgba.Hex("#8E3228"), ForgeLight);
            // A lantern on the post, a rack of shoes, coal for the farrier.
            Rect(b, 62, 40, 3, 1, Iron.Dark);
            Rect(b, 62, 41, 3, 4, ForgeLight);
            b[63, 42] = ForgeCore;
            Rect(b, 62, 45, 3, 1, Iron.Dark);
            foreach (int x in new[] { 70, 75, 80 })
            {
                Rect(b, x, 47, 3, 1, Iron.Light);
                b[x, 48] = Iron.Main;
                b[x + 2, 48] = Iron.Main;
            }
            Rect(b, 12, 64, 10, 6, Iron.Shade);
            Rect(b, 12, 64, 10, 1, Iron.Light);
            Rect(b, 13, 65, 8, 1, Water.Shade);
            BasaltFooting(b, 4, 92, 70);
            LitOval(b, 85, 71, 4.5f, 3, Coal);
            b[84, 70] = ForgeLight;
        });

        // ---- The market stall (32 by 40, roof 13): a trestle under a cloth on poles ----

        static PixelImage FrostStall() => Building(32, 40, b =>
        {
            foreach (int x in new[] { 3, 27 }) Rect(b, x, 8, 2, 28, RimedLog.Shade);
            for (int x = 1; x < 31; x++)
            {
                bool blue = (x / 3) % 2 == 0;
                Rect(b, x, 6, 1, 7, blue ? Paint.Main : SnowLie.Main);
                b[x, 12] = blue ? Paint.Shade : SnowLie.Shade;
            }
            Rect(b, 1, 5, 30, 2, SnowLie.Light);
            for (int x = 1; x < 31; x++)
                if (PixelNoise.Value(x / 2, 3, 57) < 0.55f) b[x, 7] = SnowLie.Light;
            Icicles(b, 2, 30, 13, 59, 3);
            Rect(b, 4, 24, 24, 4, RimedLog.Main);
            Rect(b, 4, 24, 24, 1, SnowLie.Main);
            // Wares: fish on ice, a fur, frost berries, a jar.
            Rect(b, 6, 22, 5, 2, ClearIce.Light);
            Rect(b, 7, 21, 3, 1, Iron.Light);
            Rect(b, 12, 21, 5, 3, Bone.Main);
            Rect(b, 12, 21, 5, 1, Bone.Light);
            Rect(b, 19, 22, 2, 2, FrostBerry);
            Rect(b, 22, 21, 3, 3, ClearIce.Main);
            b[23, 22] = FrostCore;
            Rect(b, 6, 28, 20, 8, RimedLog.Shade);
            Rect(b, 6, 31, 20, 1, RimedLog.Dark);
            Heap(b, 5, 37, 3, 2.5f, SnowLie);
            Heap(b, 28, 37, 3, 2, SnowLie);
        });

        static PixelImage DesertStall() => Building(32, 40, b =>
        {
            foreach (int x in new[] { 3, 27 }) Rect(b, x, 8, 2, 28, DarkWood.Main);
            for (int x = 1; x < 31; x++)
            {
                bool red = (x - 1) / 3 % 2 == 0;
                Rect(b, x, 6, 1, 6, red ? AwningRed.Main : AwningCream);
                b[x, 6] = red ? AwningRed.Light : Rgba.White;
                b[x, 11] = red ? AwningRed.Shade : AwningCream.Scale(0.8f);
                if ((x - 1) % 3 == 1) b[x, 12] = red ? AwningRed.Shade : AwningCream.Scale(0.8f);
                if ((x - 1) % 6 == 4) b[x, 13] = GoldLight;
            }
            // A sandstone slab; a pot, heaps of spice, a bolt of cloth.
            Rect(b, 4, 24, 24, 4, Sandstone.Light);
            Rect(b, 4, 27, 24, 1, Sandstone.Shade);
            LitOval(b, 8, 21.5f, 2.2f, 2.6f, ClayPot);
            Heap(b, 13.5f, 24, 2.2f, 2.6f, Gold);
            Heap(b, 18, 24, 2.2f, 2.6f, AwningRed);
            Rect(b, 21, 21, 5, 3, TealPaint);
            Rect(b, 21, 21, 5, 1, TealPaint.Scale(1.25f));
            Rect(b, 6, 28, 20, 8, Sandstone.Main);
            Rect(b, 23, 28, 3, 8, Sandstone.Shade);
            Rect(b, 9, 30, 12, 4, AwningRed.Main);
            Rect(b, 9, 30, 12, 1, GoldLight);
        });

        static PixelImage EmberStall() => Building(32, 40, b =>
        {
            foreach (int x in new[] { 3, 27 })
            {
                Rect(b, x, 8, 2, 28, Iron.Shade);
                Rect(b, x, 8, 1, 28, Iron.Main);
            }
            Rect(b, 1, 5, 30, 1, Iron.Main);
            for (int x = 1; x < 31; x++)
            {
                bool red = (x / 3) % 2 == 0;
                Rect(b, x, 6, 1, 6, red ? Royal.Shade : Coal.Main);
                b[x, 6] = red ? Royal.Main : Coal.Light;
                if (x % 3 != 0) b[x, 12] = red ? Royal.Dark : Coal.Shade;
            }
            // A basalt slab; a jar of fire, ingots of iron, copper and gold.
            Rect(b, 4, 24, 24, 4, BasaltBlock.Light);
            Rect(b, 4, 27, 24, 1, BasaltBlock.Dark);
            Rect(b, 6, 20, 3, 4, ForgeLight);
            Rect(b, 6, 19, 3, 1, Iron.Main);
            b[7, 21] = ForgeCore;
            Rect(b, 11, 22, 4, 2, Iron.Light);
            Rect(b, 12, 21, 3, 1, Iron.Main);
            Rect(b, 16, 22, 4, 2, Copper.Main);
            Rect(b, 16, 22, 4, 1, Copper.Light);
            Rect(b, 21, 22, 4, 2, Gold.Main);
            Rect(b, 21, 22, 4, 1, Gold.Light);
            Rect(b, 6, 28, 20, 8, BasaltBlock.Main);
            Rect(b, 23, 28, 3, 8, BasaltBlock.Shade);
            Rect(b, 6, 31, 20, 1, Iron.Shade);
            foreach (int x in new[] { 8, 15, 22 }) b[x, 31] = Iron.Light;
        });

        // ---- The palace (224 by 150, roof 64): a tower with a dome at each end, a long body, a higher middle with the
        // great door and a balcony, banners down the front ----

        static readonly int[] PalaceTowers = { 4, 196 }, PalaceWindows = { 36, 54, 72, 140, 158, 176 }, PalaceBanners = { 30, 64, 156, 186 };

        static void PalaceSteps(PixelImage b, Rgba first, Rgba second)
        {
            for (int s = 0; s < 3; s++) Rect(b, 80 - s * 4, 142 + s * 2, 64 + s * 8, 2, s % 2 == 0 ? first : second);
        }

        // The balcony over the door: a floor, a cloth hung from it, gold balusters.
        static void PalaceBalcony(PixelImage b, Rgba floor, Ramp cloth, Rgba baluster)
        {
            Rect(b, 90, 82, 44, 3, floor);
            Rect(b, 92, 85, 40, 8, cloth.Main);
            Rect(b, 92, 85, 40, 1, cloth.Light);
            Rect(b, 92, 92, 40, 1, cloth.Shade);
            for (int x = 94; x < 132; x += 6) Rect(b, x, 86, 2, 6, baluster);
        }

        static PixelImage FrostPalace() => Building(224, 150, b =>
        {
            foreach (int tx in PalaceTowers)
            {
                Column(b, tx, 30, 24, 112, IceBlock);
                for (int y = 36; y < 140; y += 6)
                    for (int x = tx + 1; x < tx + 23; x++)
                        if ((x + y / 6 % 2 * 5) % 10 == 0) Rect(b, x, y - 5, 1, 5, b[x, y].Scale(0.88f));
                        else b[x, y] = b[x, y].Scale(0.88f);
                // The dome under snow, the slate showing low on its shaded side.
                Dome(b, tx + 12, 30, 12, 22, SnowLie);
                Rect(b, tx + 16, 22, 4, 2, Slate.Main);
                Rect(b, tx + 14, 25, 3, 1, Slate.Shade);
                Rect(b, tx + 18, 26, 3, 2, Slate.Main);
                Finial(b, tx + 11, 1, 9);
                Rect(b, tx - 1, 28, 26, 3, Gold.Main);
                Rect(b, tx - 1, 28, 26, 1, SnowLie.Light);
                Icicles(b, tx, tx + 24, 31, 61 + tx, 6);
                foreach (int y in new[] { 44, 68, 92 })
                {
                    LitWindow(b, tx + 8, y, 8, 11);
                    SnowOn(b, tx + 7, y + 11, 10);
                }
                Rect(b, tx - 1, 140, 26, 2, IceBlock.Shade);
            }
            IceCourses(b, 28, 196, 64, 142, 123);
            SnowRoofSpan(b, 26, 198, 34, 64, 47);
            Rect(b, 28, 65, 168, 2, Gold.Main);
            EaveShade(b, 28, 196, 67);
            Icicles(b, 28, 196, 67, 63, 7);
            Rect(b, 28, 100, 168, 2, Gold.Shade);
            Rect(b, 28, 99, 168, 1, SnowLie.Light);
            foreach (int x in PalaceWindows)
            {
                LitWindow(b, x, 73, 9, 14);
                SnowOn(b, x - 1, 87, 11);
                LitWindow(b, x, 108, 9, 14);
                SnowOn(b, x - 1, 122, 11);
                b[x + 1, 120] = FrostCore;
                b[x + 7, 120] = FrostGlow;
            }
            // The middle: a gable deep in snow, the gold sun, the balcony hung with blue, the great door.
            IceCourses(b, 74, 150, 46, 142, 127);
            Gable(b, 112, 16, 46, 2, 4, 40, (x, y, t) =>
            {
                float n = PixelNoise.Value(x / 3, y / 3, 49);
                return t > 0.84f ? SnowLie.Shade : y < 22 ? SnowLie.Light : y > 34 && PixelNoise.Value(x / 6, y / 6, 51) < 0.2f ? ((y - 16) % 6 == 5 ? Slate.Dark : Slate.Main) : n > 0.7f ? SnowLie.Light : SnowLie.Main;
            });
            Rect(b, 72, 43, 80, 2, SnowLie.Light);
            Rect(b, 72, 45, 80, 2, Gold.Main);
            Icicles(b, 73, 151, 47, 67, 6);
            Heap(b, 112, 17, 6, 3, SnowLie);
            Rect(b, 105, 52, 14, 14, Gold.Main);
            Rect(b, 108, 55, 8, 8, Gold.Light);
            Rect(b, 105, 65, 14, 1, Gold.Shade);
            foreach (int x in new[] { 80, 140 })
            {
                LitWindow(b, x, 60, 9, 14);
                SnowOn(b, x - 1, 74, 11);
            }
            PalaceBalcony(b, IceBlock.Dark, Paint, Gold.Main);
            SnowOn(b, 90, 80, 44);
            Icicles(b, 91, 133, 93, 69, 4);
            Rect(b, 98, 104, 28, 38, Slate.Dark);
            for (int y = 104; y < 112; y++)
            {
                int half = 14 - Math.Max(0, 112 - y - 1);
                Rect(b, 112 - half, y, half * 2, 1, Gold.Shade);
            }
            SnowOn(b, 104, 102, 16);
            Rect(b, 100, 110, 24, 32, DarkWood.Shade);
            for (int x = 102; x < 123; x += 4) Rect(b, x, 111, 1, 31, DarkWood.Dark);
            Rect(b, 100, 118, 24, 1, Iron.Main);
            Rect(b, 100, 134, 24, 1, Iron.Main);
            Rect(b, 111, 110, 2, 32, Gold.Main);
            foreach (int x in PalaceBanners)
            {
                Banner(b, x, 102, 7, 26, Paint, Gold.Main, FrostCore);
                Rect(b, x, 101, 7, 1, SnowLie.Light);
            }
            foreach (int x in new[] { 88, 130 })
            {
                Column(b, x, 96, 6, 46, ClearIce);
                Rect(b, x - 1, 95, 8, 2, SnowLie.Light);
            }
            FrostLantern(b, 82, 112);
            FrostLantern(b, 138, 112);
            PalaceSteps(b, SnowLie.Main, DarkStone.Main);
            Rect(b, 80, 142, 64, 1, SnowLie.Light);
            foreach (var (x, r) in new[] { (36, 9f), (62, 5f), (160, 6f), (188, 8f), (10, 7f), (212, 7f) }) Heap(b, x, 144, r, r * 0.6f, SnowLie);
        });

        static PixelImage DesertPalace() => Building(224, 150, b =>
        {
            foreach (int tx in PalaceTowers)
            {
                Column(b, tx, 30, 24, 112, Adobe);
                for (int y = 36; y < 140; y += 9)
                    for (int x = tx + 2; x < tx + 22; x += 6)
                        if (PixelNoise.Value(x, y, 131) < 0.4f) Rect(b, x, y, 4, 1, b[x, y].Scale(0.9f));
                Dome(b, tx + 12, 30, 12, 22, TealTile, 6);
                Finial(b, tx + 11, 1, 9);
                Rect(b, tx - 1, 28, 26, 3, Gold.Main);
                Rect(b, tx - 1, 28, 26, 1, Gold.Light);
                // A band of tile under the dome and beam ends below it.
                Rect(b, tx, 33, 24, 3, TealTile.Shade);
                for (int x = tx + 2; x < tx + 23; x += 4) b[x, 34] = Gold.Main;
                foreach (int y in new[] { 44, 68, 92 }) ArchWindow(b, tx + 8, y, 8, 11);
                Rect(b, tx - 1, 140, 26, 2, Sandstone.Shade);
            }
            FlatRoof(b, 26, 198, 34, 64, 133);
            // On the roof either side: an awning, jars, a small dome.
            foreach (int x0 in new[] { 34, 158 })
            {
                StripedCloth(b, x0, x0 + 32, 44, 56);
                for (int x = x0; x < x0 + 32; x += 4) b[x + 1, 56] = (x - x0) / 4 % 2 == 0 ? AwningRed.Shade : AwningCream.Scale(0.8f);
                Rect(b, x0, 56, 1, 4, DarkWood.Main);
                Rect(b, x0 + 31, 56, 1, 4, DarkWood.Main);
            }
            LitOval(b, 62, 53, 3.5f, 4, ClayPot);
            Rect(b, 61, 48, 3, 2, ClayPot.Shade);
            LitOval(b, 154, 54, 2.6f, 3, ClayPot);
            AdobeWall(b, 28, 196, 64, 142, 137);
            Rect(b, 28, 64, 168, 2, Gold.Main);
            BeamEnds(b, 32, 194, 68);
            Rect(b, 28, 100, 168, 2, TealTile.Shade);
            for (int x = 30; x < 196; x += 4) b[x, 100] = Gold.Main;
            foreach (int x in PalaceWindows)
            {
                ArchWindow(b, x, 74, 9, 14);
                ArchWindow(b, x, 108, 9, 14);
            }
            // The middle: a great teal dome with a gold finial over a sandstone front, the door in a tall tiled arch.
            AdobeWall(b, 74, 150, 46, 142, 139);
            Dome(b, 112, 45, 39, 31, TealTile, 10);
            Finial(b, 111, 6, 16);
            Rect(b, 72, 43, 80, 4, Adobe.Light);
            Rect(b, 72, 44, 80, 2, Gold.Main);
            for (int x = 74; x < 152; x += 6) Rect(b, x, 44, 3, 2, TealTile.Main);
            Rect(b, 74, 47, 76, 1, Adobe.Shade);
            Rect(b, 105, 52, 14, 14, Gold.Main);
            Rect(b, 108, 55, 8, 8, Gold.Light);
            Rect(b, 105, 65, 14, 1, Gold.Shade);
            foreach (int x in new[] { 80, 140 }) ArchWindow(b, x, 60, 9, 14);
            PalaceBalcony(b, Sandstone.Dark, AwningRed, Gold.Main);
            StripedCloth(b, 100, 124, 85, 94, 3);
            Rect(b, 100, 89, 24, 1, GoldLight);
            // The arch: a tiled frame, pointed, the door teal within.
            for (int y = 98; y < 142; y++)
            {
                int inset = y < 104 ? (104 - y) * 2 : 0;
                Rect(b, 96 + inset, y, 32 - inset * 2, 1, TealTile.Shade);
                if (y % 4 == 0 && inset == 0)
                {
                    b[97, y] = Gold.Main;
                    b[126, y] = Gold.Main;
                }
            }
            ArchDoor(b, 100, 106, 24, 36);
            Rect(b, 111, 110, 2, 32, Sandstone.Dark);
            b[109, 126] = Gold.Main;
            b[114, 126] = Gold.Main;
            foreach (int x in PalaceBanners) Banner(b, x, 102, 7, 26, AwningRed, Gold.Main, GoldLight);
            foreach (int x in new[] { 88, 130 })
            {
                Column(b, x, 96, 6, 46, Sandstone);
                Rect(b, x - 1, 95, 8, 2, Adobe.Light);
                Rect(b, x, 104, 6, 1, TealTile.Main);
            }
            Rect(b, 28, 139, 46, 3, Sandstone.Shade);
            Rect(b, 150, 139, 46, 3, Sandstone.Shade);
            for (int x = 29; x < 190; x += 7)
                if (x < 68 || x > 150) Rect(b, x, 139, 6, 1, Sandstone.Main);
            PalaceSteps(b, Sandstone.Light, Sandstone.Main);
            foreach (int x in new[] { 46, 178 })
            {
                LitOval(b, x, 137, 4, 5, ClayPot);
                Rect(b, x - 2, 131, 4, 2, ClayPot.Shade);
            }
            // A palm in a pot either side of the steps.
            foreach (int x in new[] { 78, 145 })
            {
                Rect(b, x, 126, 2, 12, PalmLog.Main);
                for (int y = 128; y < 138; y += 3) b[x, y] = PalmLog.Shade;
                for (int i = 0; i < 5; i++)
                {
                    b[x - i, 125 - (i < 3 ? i : 4 - i) / 1] = CactusGreen.Main;
                    b[x + 1 + i, 125 - (i < 3 ? i : 4 - i)] = CactusGreen.Shade;
                    b[x - i, 127 - i / 2] = CactusGreen.Light;
                    b[x + 1 + i, 127 - i / 2] = CactusGreen.Main;
                }
                LitOval(b, x + 1, 139.5f, 3.2f, 2.8f, ClayPot);
            }
        });

        static PixelImage EmberPalace() => Building(224, 150, b =>
        {
            foreach (int tx in PalaceTowers)
            {
                Column(b, tx, 30, 24, 112, BasaltBlock);
                for (int y = 36; y < 140; y += 6)
                    for (int x = tx + 1; x < tx + 23; x++)
                        if ((x + y / 6 % 2 * 5) % 10 == 0) Rect(b, x, y - 5, 1, 5, b[x, y].Scale(0.8f));
                        else b[x, y] = b[x, y].Scale(0.8f);
                // A dome of riveted plate, a fire in its crown.
                Dome(b, tx + 12, 30, 12, 20, ForgePlate, 6);
                for (int x = tx + 3; x < tx + 22; x += 4) b[x, 26] = ForgePlate.Light.Mix(Rgba.White, 0.2f);
                Fire(b, tx + 12, 10, 3, 8);
                Rect(b, tx + 9, 10, 6, 2, Iron.Main);
                Rect(b, tx + 9, 10, 6, 1, Iron.Light);
                Rect(b, tx - 1, 28, 26, 3, Iron.Shade);
                Rect(b, tx - 1, 28, 26, 1, Iron.Light);
                foreach (int y in new[] { 60, 84, 110 })
                {
                    Rect(b, tx, y, 24, 2, Iron.Shade);
                    Rect(b, tx, y, 24, 1, Iron.Main);
                    for (int x = tx + 2; x < tx + 23; x += 5) b[x, y] = Iron.Light;
                }
                foreach (int y in new[] { 44, 68, 92 }) EmberWindow(b, tx + 8, y, 8, 11);
                Rect(b, tx - 1, 140, 26, 2, BasaltBlock.Dark);
            }
            Blocks(b, 28, 196, 64, 142, BasaltBlock, 6, 10, 141);
            PlateRoofSpan(b, 26, 198, 34, 64, 53);
            // A brick chimney alight on each wing.
            foreach (int x in new[] { 44, 168 })
            {
                Blocks(b, x, x + 12, 22, 50, ForgeBrick, 3, 5, 31);
                Rect(b, x - 1, 21, 14, 2, BasaltBlock.Main);
                Rect(b, x - 1, 21, 14, 1, BasaltBlock.Light);
                Fire(b, x + 6, 21, 3.5f, 7);
                Rect(b, x, 30, 12, 1, Iron.Shade);
                Rect(b, x, 50, 12, 1, ForgePlate.Dark);
            }
            Rect(b, 28, 64, 168, 2, Iron.Main);
            Rect(b, 28, 64, 168, 1, Iron.Light);
            EaveShade(b, 28, 196, 66, 0.7f);
            Rect(b, 28, 100, 168, 2, Iron.Shade);
            for (int x = 31; x < 196; x += 6) b[x, 100] = Iron.Light;
            foreach (int x in PalaceWindows)
            {
                EmberWindow(b, x, 73, 9, 14);
                EmberWindow(b, x, 108, 9, 14);
            }
            // The middle: a gable of plate edged in iron, an eye of fire, an iron balcony hung with dark red, the great
            // iron door with the forge's light round it.
            Blocks(b, 74, 150, 46, 142, BasaltBlock, 6, 10, 143);
            Gable(b, 112, 16, 46, 2, 4, 40, (x, y, t) =>
            {
                int row = (y - 16) % 10;
                var c = t > 0.8f ? ForgePlate.Shade : y < 20 ? ForgePlate.Light : ForgePlate.Main;
                if (row == 9) c = ForgePlate.Dark;
                else if (row == 8) c = c.Mix(ForgePlate.Light, 0.35f);
                else if ((x + (y - 16) / 10 % 2 * 7) % 14 == 0) c = ForgePlate.Dark;
                return t < 0.04f || t > 0.96f ? Iron.Main : c;
            });
            Fire(b, 112, 16, 3.5f, 9);
            Rect(b, 72, 44, 80, 3, Iron.Shade);
            Rect(b, 72, 44, 80, 1, Iron.Light);
            for (int x = 75; x < 152; x += 7) b[x, 45] = Iron.Light;
            Rect(b, 104, 51, 16, 16, Iron.Dark);
            Rect(b, 105, 52, 14, 14, ForgeLight);
            Rect(b, 107, 54, 10, 10, ForgeCore);
            Rect(b, 109, 56, 5, 4, ForgeHot);
            Rect(b, 105, 63, 14, 3, ForgeDeep);
            Rect(b, 111, 52, 2, 14, Iron.Shade);
            Rect(b, 105, 58, 14, 2, Iron.Shade);
            foreach (int x in new[] { 80, 140 }) EmberWindow(b, x, 60, 9, 14);
            PalaceBalcony(b, Iron.Dark, new Ramp(Royal.Main, Royal.Shade, Royal.Dark, Royal.Dark), Iron.Main);
            Rect(b, 90, 82, 44, 1, Iron.Light);
            Rect(b, 98, 104, 28, 38, BasaltBlock.Dark);
            for (int y = 104; y < 112; y++)
            {
                int half = 14 - Math.Max(0, 112 - y - 1);
                Rect(b, 112 - half, y, half * 2, 1, Iron.Main);
            }
            IronDoor(b, 100, 112, 24, 30);
            Rect(b, 100, 127, 24, 1, Iron.Main);
            foreach (int x in new[] { 103, 108, 115, 120 }) b[x, 125] = Iron.Light;
            foreach (int x in PalaceBanners) Banner(b, x, 102, 7, 26, new Ramp(Royal.Main, Royal.Shade, Royal.Dark, Royal.Dark), Iron.Main, ForgeLight);
            foreach (int x in new[] { 88, 130 })
            {
                Column(b, x, 96, 6, 46, BasaltBlock);
                Rect(b, x - 1, 95, 8, 2, BasaltBlock.Light);
                for (int y = 106; y < 140; y += 12) Rect(b, x, y, 6, 1, Iron.Main);
            }
            Brazier(b, 78, 128, 142);
            Brazier(b, 139, 128, 142);
            BasaltFooting(b, 28, 74, 139);
            BasaltFooting(b, 150, 196, 139);
            // Slag glowing in a channel along each wing's foot.
            Rect(b, 34, 141, 36, 1, ForgeDeep);
            Rect(b, 40, 141, 22, 1, ForgeLight);
            Rect(b, 154, 141, 36, 1, ForgeDeep);
            Rect(b, 162, 141, 22, 1, ForgeLight);
            PalaceSteps(b, BasaltBlock.Light, BasaltBlock.Main);
            LitOval(b, 190, 144, 6, 3.5f, Coal);
            b[188, 143] = ForgeLight;
            b[192, 144] = ForgeDeep;
        });
    }
}
