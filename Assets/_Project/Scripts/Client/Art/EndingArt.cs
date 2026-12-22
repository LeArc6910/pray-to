using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The pictures behind the endings' scenes (EB7, story.csv scene, StoryScreen.Ending.cs): the great door shut again with
    // its wedge, the dawn village's morning, the hut at night, the queen's hall and the top of the wall. A talk box covers
    // the foot of the picture, so what matters stands above Foot. People are PeopleArt's own drawings, a pixel a pixel.
    static class EndingArt
    {
        public const int Width = 160, Height = 90;
        // Where the people's feet are.
        const int Foot = 55;

        public static readonly string[] Scenes = { "gate", "dawn", "hut", "castle", "wall" };

        static readonly Dictionary<string, PixelImage> Drawn = new Dictionary<string, PixelImage>();

        // A scene by its name in the sheet; kept and shared. One not drawn here is the door.
        public static PixelImage Scene(string name)
        {
            if (!Drawn.TryGetValue(name ?? "", out var image))
            {
                Drawn[name ?? ""] = image = name switch
                {
                    "dawn" => Dawn(),
                    "hut" => Hut(),
                    "castle" => Castle(),
                    "wall" => Wall(),
                    _ => Gate(),
                };
            }
            return image;
        }

        static readonly Rgba Ink = Rgba.Hex("#140E10");
        const string Lu = "#B84AC8", Kyle = "#4A7AD8", Queen = "#E8C860", Elder = "#6A3A8A", Captain = "#5A7AB8", Mina = "#C85A6A", Chief = "#8A6A4A";

        // ---- Parts ----

        // The sky (or a wall's light) from top to bottom in steps, their edges broken up by a checker.
        static void Bands(PixelImage g, int top, int bottom, params string[] colors)
        {
            float each = (bottom - top) / (float)colors.Length;
            for (int y = top; y < bottom; y++)
            {
                float at = (y - top) / each;
                int band = Math.Min(colors.Length - 1, (int)at);
                bool edge = at - band > 1 - 1.5f / each && band + 1 < colors.Length;
                for (int x = 0; x < g.Width; x++) g[x, y] = Rgba.Hex(colors[edge && (x + y) % 2 == 0 ? band + 1 : band]);
            }
        }

        // A soft round light: rings of a colour mixed over what is there, their edges checkered.
        static void Glow(PixelImage g, int cx, int cy, int radius, Rgba color, float strength)
        {
            for (int y = Math.Max(0, cy - radius); y <= Math.Min(g.Height - 1, cy + radius); y++)
            {
                for (int x = Math.Max(0, cx - radius); x <= Math.Min(g.Width - 1, cx + radius); x++)
                {
                    float d = (float)Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / radius;
                    if (d >= 1) continue;
                    float ring = (1 - d) * 10 + ((x + y) % 2 == 0 ? 0.5f : 0);
                    int step = Math.Max(0, Math.Min(10, (int)ring));
                    if (step > 0) g[x, y] = g[x, y].Mix(color, strength * step / 10f);
                }
            }
        }

        // Someone standing, their feet at the point, with a flat shadow.
        static void Person(PixelImage g, string look, string color, int x, int foot, PersonView view = PersonView.Front, bool left = false, int step = 0, float light = 1)
        {
            var figure = PeopleArt.Look(look, Rgba.Hex(color), 0, view, step);
            if (left) figure = figure.FlippedX();
            for (int dx = -6; dx <= 6; dx++)
                for (int dy = 0; dy < 2; dy++)
                    if (Math.Abs(dx) + dy * 2 <= 6 && g.Inside(x + dx, foot + dy)) g[x + dx, foot + dy] = g[x + dx, foot + dy].Scale(0.6f);
            int x0 = x - figure.Width / 2, y0 = foot - figure.Height + 1;
            for (int y = 0; y < figure.Height; y++)
                for (int px = 0; px < figure.Width; px++)
                    if (figure.IsSet(px, y) && g.Inside(x0 + px, y0 + y)) g[x0 + px, y0 + y] = light == 1 ? figure[px, y] : figure[px, y].Scale(light).WithAlpha(255);
        }

        static void Sheet(PixelImage g, int x0, int y0, int x1, int y1, Rgba main, int salt, float speck = 0.08f)
        {
            for (int y = Math.Max(0, y0); y <= Math.Min(g.Height - 1, y1); y++)
                for (int x = Math.Max(0, x0); x <= Math.Min(g.Width - 1, x1); x++)
                {
                    float v = PixelNoise.Value(x, y, salt);
                    g[x, y] = v < speck ? main.Scale(0.86f) : v > 1 - speck / 2 ? main.Scale(1.14f) : main;
                }
        }

        // Courses of stone, every other one shifted half a block, lit along the top and dark in the seams.
        static void Blocks(PixelImage g, int x0, int y0, int x1, int y1, Rgba main, int wide, int tall, int salt)
        {
            for (int y = y0; y <= y1; y++)
            {
                int row = (y - y0) / tall, inRow = (y - y0) % tall;
                for (int x = Math.Max(0, x0); x <= Math.Min(g.Width - 1, x1); x++)
                {
                    int shifted = x + (row % 2) * (wide / 2) + 400;
                    int column = shifted / wide, inColumn = shifted % wide;
                    float tone = 0.94f + 0.12f * PixelNoise.Value(column, row, salt);
                    var c = main.Scale(tone);
                    if (inRow == tall - 1 || inColumn == wide - 1) c = main.Scale(0.62f);
                    else if (inRow == 0 || inColumn == 0) c = main.Scale(tone * 1.16f);
                    if (g.Inside(x, y)) g[x, y] = c;
                }
            }
        }

        // The lower ground, darker toward the foot of the picture (the talk box lies there).
        static void Floor(PixelImage g, int top, Rgba main, int salt)
        {
            Sheet(g, 0, top, g.Width - 1, g.Height - 1, main, salt);
            for (int y = top; y < g.Height; y++)
            {
                float dim = 1 - 0.5f * (y - top) / (g.Height - top);
                for (int x = 0; x < g.Width; x++) g[x, y] = g[x, y].Scale(((int)(dim * 8) + ((x + y) % 2 == 0 ? 0.25f : 0)) / 8f).WithAlpha(255);
            }
        }

        // ---- The great door, shut: two leaves with the watchers' rings, the wedge glowing where they meet. ----

        static PixelImage Gate()
        {
            var g = new PixelImage(Width, Height);
            var stone = Rgba.Hex("#3A3450");
            Blocks(g, 0, 0, Width - 1, 48, stone.Scale(0.7f), 14, 7, 11);
            Floor(g, 48, Rgba.Hex("#2E2A42"), 12);
            // Steps up to the door.
            for (int i = 0; i < 3; i++)
            {
                g.Fill(42 - i * 5, 46 + i * 2, 76 + i * 10, 1, stone.Scale(1.5f));
                g.Fill(42 - i * 5, 47 + i * 2, 76 + i * 10, 1, stone.Scale(0.9f));
            }
            // The arch.
            for (int y = 2; y <= 46; y++)
            {
                for (int x = 44; x <= 115; x++)
                {
                    float dx = Math.Abs(x - 79.5f);
                    float half = y < 26 ? (float)Math.Sqrt(Math.Max(0, 1 - (26 - y) * (26 - y) / (24f * 24f))) * 36 : 36;
                    if (dx > half) continue;
                    if (dx > half - 5 || y < 26 && Math.Sqrt(dx * dx * 24 * 24 / (36 * 36f) + (26 - y) * (26 - y)) > 20.5f)
                    {
                        // The frame's stones.
                        bool seam = (y < 26 ? (int)(Math.Atan2(26 - y, x - 79.5f) * 9) : y / 6) % 2 == 0;
                        g[x, y] = stone.Scale(seam ? 1.55f : 1.3f).WithAlpha(255);
                        continue;
                    }
                    var leaf = Rgba.Hex("#241C36");
                    int inside = (int)dx;
                    if (inside == 0) leaf = Rgba.Hex("#0E0A18");
                    else if (inside % 10 == 9) leaf = leaf.Scale(0.6f);
                    else if (inside % 10 == 0) leaf = leaf.Scale(1.5f);
                    else if (PixelNoise.Value(x, y, 5) < 0.06f) leaf = leaf.Scale(1.25f);
                    if (y == 18 || y == 38) leaf = Rgba.Hex("#6A6080");
                    if (y == 19 || y == 39) leaf = Rgba.Hex("#3E3654");
                    g[x, y] = leaf.WithAlpha(255);
                }
            }
            // The watchers' ring over both leaves, the light of the oath in it.
            var line = Rgba.Hex("#8A6AD8");
            for (int a = 0; a < 200; a++)
            {
                double t = a * Math.PI / 100;
                int x = (int)Math.Round(79.5 + Math.Cos(t) * 15), y = (int)Math.Round(28 + Math.Sin(t) * 12);
                g[x, y] = a % 25 < 3 ? Rgba.Hex("#D8C8FF") : line;
            }
            for (int i = 0; i < 8; i++)
            {
                double t = i * Math.PI / 4 + Math.PI / 8;
                int x = (int)Math.Round(79.5 + Math.Cos(t) * 19), y = (int)Math.Round(28 + Math.Sin(t) * 15);
                g[x, y] = line;
                g[x, y - 1] = Rgba.Hex("#B49AF0");
            }
            Glow(g, 80, 28, 34, Rgba.Hex("#C8A0FF"), 0.35f);
            // The wedge, driven in where the leaves meet: long, bright on the left, its head gold.
            for (int y = 17; y <= 40; y++)
            {
                int half = y < 22 ? 3 : Math.Max(0, 3 - (y - 22) / 6);
                for (int dx = -half; dx <= half; dx++)
                {
                    var c = dx < 0 ? Rgba.Hex("#FFF4D8") : dx == 0 ? Rgba.Hex("#F0D8FF") : Rgba.Hex("#A878E0");
                    if (y < 20) c = dx < 0 ? Rgba.Hex("#FFE9A0") : dx == half ? Rgba.Hex("#B8862A") : Rgba.Hex("#F0C850");
                    g[80 + dx, y] = c;
                }
                g[80 - half - 1, y] = Ink;
                g[80 + half + 1, y] = Ink;
            }
            // Torches either side.
            foreach (int x in new[] { 26, 133 })
            {
                g.Fill(x, 28, 2, 8, Rgba.Hex("#6A4424"));
                g.Fill(x - 1, 27, 4, 2, Rgba.Hex("#5A5E6A"));
                Glow(g, x + 1, 23, 20, Rgba.Hex("#F0A050"), 0.35f);
                g.Fill(x - 1, 23, 4, 4, Rgba.Hex("#F08A2A"));
                g.Fill(x, 21, 2, 5, Rgba.Hex("#FFE07A"));
                g[x, 19] = Rgba.Hex("#F08A2A");
            }
            Person(g, "queen", Queen, 40, Foot + 3, PersonView.Side);
            Person(g, "guard", Captain, 22, Foot + 5, PersonView.Side);
            Person(g, "hero", Kyle, 70, Foot + 3, PersonView.Back);
            Person(g, "girl", Lu, 88, Foot + 3, PersonView.Back);
            Person(g, "demon", Elder, 119, Foot + 3, PersonView.Side, left: true);
            Person(g, "demon", "#8A3A3A", 137, Foot + 5, PersonView.Side, left: true);
            return g;
        }

        // ---- The dawn village in the morning. ----

        static void House(PixelImage g, int x, int y, int wide, int tall, string roof, string wall)
        {
            var w = Ramp.Of(wall);
            var r = Ramp.Of(roof);
            g.Fill(x, y, wide, tall, w.Main);
            g.Fill(x + wide - 3, y, 3, tall, w.Shade);
            for (int i = 4; i < wide - 2; i += 7) g.Fill(x + i, y, 1, tall, w.Shade);
            g.Fill(x, y + tall - 2, wide, 2, w.Dark);
            // The roof: a slope of shingles, its lit edge toward the sun.
            int rows = wide / 3;
            for (int i = 0; i < rows; i++)
            {
                int inset = (rows - 1 - i);
                int left = x - 2 + inset, width = wide + 4 - inset * 2;
                for (int px = left; px < left + width; px++)
                    if (g.Inside(px, y - rows + i)) g[px, y - rows + i] = i % 3 == 2 ? r.Shade : (px + i / 3 * 2) % 5 == 0 ? r.Shade : r.Main;
                if (g.Inside(left, y - rows + i)) g[left, y - rows + i] = r.Light;
                if (g.Inside(left + width - 1, y - rows + i)) g[left + width - 1, y - rows + i] = r.Dark;
            }
            g.Fill(x - 2, y, wide + 4, 1, r.Dark);
            // A door and a window lit from the side.
            g.Fill(x + 3, y + tall - 9, 5, 9, Rgba.Hex("#5A3A24"));
            g.Fill(x + 3, y + tall - 9, 1, 9, Rgba.Hex("#8A5632"));
            g[x + 6, y + tall - 5] = Rgba.Hex("#F0C850");
            g.Fill(x + wide - 9, y + 3, 5, 5, Rgba.Hex("#5A3A24"));
            g.Fill(x + wide - 8, y + 4, 3, 3, Rgba.Hex("#FFE9A0"));
            g[x + wide - 7, y + 5] = Rgba.Hex("#F0C850");
        }

        static PixelImage Dawn()
        {
            var g = new PixelImage(Width, Height);
            Bands(g, 0, 38, "#5A5A9A", "#8A6AA8", "#C87AA0", "#F09A80", "#FFBE78", "#FFDFA0");
            Glow(g, 52, 32, 40, Rgba.Hex("#FFF4D0"), 0.6f);
            for (int y = 24; y < 38; y++)
                for (int x = 42; x <= 62; x++)
                    if ((x - 52) * (x - 52) + (y - 33) * (y - 33) <= 81) g[x, y] = Rgba.Hex("#FFF8E0");
            // Clouds lit from below.
            foreach (var (cx, cy, half) in new[] { (22, 12, 13), (98, 8, 17), (134, 18, 12), (74, 17, 8) })
            {
                for (int dx = -half; dx <= half; dx++)
                {
                    int thick = (int)((1 - Math.Abs(dx) / (float)half) * 3 + PixelNoise.Value(cx + dx, cy, 3) * 1.5f);
                    for (int dy = -thick / 2; dy <= thick / 2; dy++)
                        if (g.Inside(cx + dx, cy + dy)) g[cx + dx, cy + dy] = dy == thick / 2 ? Rgba.Hex("#FFD8A8") : Rgba.Hex("#E8A8B0");
                }
            }
            // Hills one behind another.
            for (int x = 0; x < Width; x++)
            {
                int far = 32 - (int)(4 * Math.Sin(x * 0.05) + 2 * Math.Sin(x * 0.13 + 1));
                int near = 38 - (int)(3 * Math.Sin(x * 0.04 + 2) + 1.5 * Math.Sin(x * 0.11));
                for (int y = far; y < 48; y++) g[x, y] = y == far ? Rgba.Hex("#C89090") : Rgba.Hex("#8A7090");
                for (int y = near; y < 48; y++) g[x, y] = y == near ? Rgba.Hex("#A8B868") : Rgba.Hex("#6A8A58");
            }
            Floor(g, 43, Rgba.Hex("#7AA850"), 21);
            // The path, winding down to the foot.
            for (int y = 44; y < Height; y++)
            {
                int middle = 78 + (int)(6 * Math.Sin(y * 0.09)), half = 5 + (y - 44) / 3;
                for (int x = middle - half; x <= middle + half; x++)
                {
                    bool rim = x == middle - half || x == middle + half;
                    g[x, y] = Rgba.Hex(rim ? "#A88850" : PixelNoise.Value(x, y, 8) < 0.1f ? "#B89860" : "#D0B078").Scale(1 - 0.4f * (y - 44) / 46f).WithAlpha(255);
                }
            }
            House(g, 8, 33, 27, 15, "#B85A48", "#E0C090");
            House(g, 124, 32, 28, 16, "#5A78A8", "#D8B888");
            House(g, 100, 34, 18, 11, "#8A6A9A", "#D0B080");
            // Smoke from the first hearth.
            for (int i = 0; i < 12; i++) g[29 + (int)(1.6 * Math.Sin(i * 0.7)), 22 - i] = Rgba.Hex(i < 6 ? "#F0E0D8" : "#D8B0B0");
            // A fence, and flowers in the grass.
            for (int x = 36; x < 66; x += 5)
            {
                g.Fill(x, 42, 2, 6, Rgba.Hex("#9A6A3A"));
                g[x, 42] = Rgba.Hex("#D09A58");
            }
            g.Fill(36, 44, 27, 1, Rgba.Hex("#B07A44"));
            for (int i = 0; i < 46; i++)
            {
                int x = (int)(PixelNoise.Hash(i, 1, 40) % Width), y = 50 + (int)(PixelNoise.Hash(i, 2, 40) % 38);
                if (Math.Abs(x - 78) < 24) continue;
                g[x, y] = Rgba.Hex(i % 3 == 0 ? "#FFE9A0" : i % 3 == 1 ? "#F0A0B0" : "#F6F2E8").Scale(1 - 0.3f * (y - 50) / 38f).WithAlpha(255);
                g[x, Math.Min(Height - 1, y + 1)] = Rgba.Hex("#4A7038");
            }
            // Tag: Mina runs, Lu after her; the chief looks on.
            Person(g, "elder", Chief, 45, Foot - 2);
            Person(g, "girl", Lu, 74, Foot + 3, PersonView.Side, step: 1);
            Person(g, "villager", Mina, 96, Foot + 1, PersonView.Side, step: 2);
            return g;
        }

        // ---- Kyle's hut at night: the fire, mushrooms over it, the letter on the table. ----

        static PixelImage Hut()
        {
            var g = new PixelImage(Width, Height);
            // Plank walls, the seams dark.
            for (int y = 0; y < 46; y++)
                for (int x = 0; x < Width; x++)
                {
                    int plank = x / 11;
                    var c = Rgba.Hex("#4A3226").Scale(0.92f + 0.14f * PixelNoise.Value(plank, 0, 4));
                    if (x % 11 == 10) c = Rgba.Hex("#241610");
                    else if (x % 11 == 0) c = c.Scale(1.18f);
                    else if (PixelNoise.Value(x, y / 5, 9) < 0.07f) c = c.Scale(0.85f);
                    g[x, y] = c.WithAlpha(255);
                }
            g.Fill(0, 0, Width, 5, Rgba.Hex("#2A1A12"));
            g.Fill(0, 5, Width, 1, Rgba.Hex("#6A4630"));
            g.Fill(0, 44, Width, 2, Rgba.Hex("#2A1A12"));
            Floor(g, 46, Rgba.Hex("#5A3C2A"), 31);
            for (int y = 52; y < Height; y += 8) for (int x = 0; x < Width; x++) g[x, y] = g[x, y].Scale(0.65f).WithAlpha(255);
            // The window: night, the moon, the far door's light on the hills.
            g.Fill(18, 11, 32, 24, Rgba.Hex("#2A1A12"));
            for (int y = 13; y < 33; y++)
                for (int x = 20; x < 48; x++)
                {
                    bool hill = y > 28 - 2.5 * Math.Sin(x * 0.25);
                    g[x, y] = Rgba.Hex(hill ? "#141828" : y < 20 ? "#1C2448" : "#2A3260");
                }
            foreach (var (x, y) in new[] { (23, 15), (30, 18), (35, 15), (45, 21), (26, 23), (38, 22) }) g[x, y] = Rgba.Hex("#D8E0FF");
            for (int y = 14; y < 21; y++) for (int x = 39; x < 46; x++) if ((x - 42) * (x - 42) + (y - 17) * (y - 17) <= 9 && (x - 44) * (x - 44) + (y - 16) * (y - 16) > 6) g[x, y] = Rgba.Hex("#FFF4D0");
            g.Fill(33, 13, 2, 20, Rgba.Hex("#6A4630"));
            g.Fill(20, 22, 28, 1, Rgba.Hex("#6A4630"));
            g.Fill(16, 34, 36, 2, Rgba.Hex("#8A5C3C"));
            // The sword hung up on the wall.
            for (int i = 0; i < 26; i++)
            {
                g[60 + i, 15] = Rgba.Hex("#E4E8F0");
                g[60 + i, 16] = Rgba.Hex("#8A90A0");
            }
            g.Fill(86, 12, 2, 8, Rgba.Hex("#F0C850"));
            g.Fill(88, 15, 6, 2, Rgba.Hex("#4A7AD8"));
            g.Fill(64, 17, 2, 2, Rgba.Hex("#6A4630"));
            g.Fill(82, 17, 2, 2, Rgba.Hex("#6A4630"));
            // The hearth.
            Blocks(g, 112, 14, 149, 48, Rgba.Hex("#6A6470"), 9, 6, 17);
            g.Fill(108, 12, 46, 3, Rgba.Hex("#8A5C3C"));
            g.Fill(108, 14, 46, 1, Rgba.Hex("#4A2C1C"));
            for (int y = 24; y < 47; y++) for (int x = 119; x < 143; x++) if (y > 28 || Math.Abs(x - 130.5f) < 12 - (28 - y) * 1.5f) g[x, y] = Rgba.Hex("#1A0E0C");
            Glow(g, 131, 40, 60, Rgba.Hex("#F09040"), 0.45f);
            for (int x = 122; x < 140; x++)
            {
                int tall = 4 + (int)(PixelNoise.Value(x, 1, 6) * 5 + 5 * Math.Sin((x - 122) * Math.PI / 17));
                for (int i = 0; i < tall; i++) g[x, 45 - i] = Rgba.Hex(i > tall * 0.75f ? "#D8502A" : i > tall * 0.4f ? "#F08A2A" : "#FFE07A");
            }
            g.Fill(121, 45, 20, 2, Rgba.Hex("#5A3420"));
            // Three mushrooms on a spit, one burnt.
            g.Fill(117, 33, 28, 1, Rgba.Hex("#B8BEC8"));
            for (int i = 0; i < 3; i++)
            {
                int x = 123 + i * 6;
                g.Fill(x - 1, 31, 5, 2, Rgba.Hex(i == 2 ? "#3A2A24" : "#C86A4A"));
                g.Fill(x, 30, 3, 1, Rgba.Hex(i == 2 ? "#5A4438" : "#E89A70"));
                g.Fill(x, 33, 3, 2, Rgba.Hex(i == 2 ? "#6A5648" : "#F0DEC0"));
            }
            // The table with the letter and a cup, and a small empty chair.
            g.Fill(52, 43, 32, 3, Rgba.Hex("#A87048"));
            g.Fill(52, 43, 32, 1, Rgba.Hex("#D09A68"));
            g.Fill(52, 46, 32, 1, Rgba.Hex("#4A2C1C"));
            g.Fill(54, 47, 3, 9, Rgba.Hex("#6A4424"));
            g.Fill(79, 47, 3, 9, Rgba.Hex("#6A4424"));
            g.Fill(62, 40, 11, 3, Rgba.Hex("#F6F2E8"));
            g.Fill(62, 42, 11, 1, Rgba.Hex("#C8C2B8"));
            g.Fill(64, 41, 6, 1, Rgba.Hex("#8A90A0"));
            g.Fill(71, 40, 2, 2, Rgba.Hex("#B84AC8"));
            g.Fill(77, 39, 4, 4, Rgba.Hex("#8AB0C8"));
            g.Fill(78, 39, 2, 1, Rgba.Hex("#3C2216"));
            g.Fill(38, 38, 2, 18, Rgba.Hex("#6A4424"));
            g.Fill(38, 48, 10, 2, Rgba.Hex("#8A5C3C"));
            g.Fill(46, 50, 2, 6, Rgba.Hex("#6A4424"));
            Person(g, "hero", Kyle, 101, Foot + 2, PersonView.Side);
            return g;
        }

        // ---- The queen's hall: she and the elder sit down facing each other at last. ----

        static PixelImage Castle()
        {
            var g = new PixelImage(Width, Height);
            Blocks(g, 0, 0, Width - 1, 45, Rgba.Hex("#8A8498"), 16, 7, 23);
            for (int x = 0; x < Width; x++) for (int y = 0; y < 6; y++) g[x, y] = Rgba.Hex(y == 5 ? "#D8B048" : "#4A4058");
            Floor(g, 45, Rgba.Hex("#B8B0C0"), 24);
            for (int y = 46; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int depth = y - 40;
                    int column = (int)Math.Floor((x - 80) * 22f / depth / 12f);
                    int row = (int)(60 / (float)depth * 4);
                    if (((column + row) & 1) == 0) g[x, y] = g[x, y].Scale(0.8f).WithAlpha(255);
                }
            // Three tall windows, the evening through them.
            foreach (int x in new[] { 22, 72, 122 })
            {
                g.Fill(x - 1, 12, 18, 28, Rgba.Hex("#4A4058"));
                for (int y = 9; y < 39; y++)
                    for (int dx = 0; dx < 16; dx++)
                    {
                        if (y < 14 && Math.Abs(dx - 7.5f) > (y - 8) * 1.6f) continue;
                        var c = Rgba.Hex(y < 18 ? "#6A6AB0" : y < 26 ? "#A880B0" : y < 33 ? "#E8A088" : "#FFD098");
                        if (dx % 5 == 0 || (y - 9) % 9 == 0) c = Rgba.Hex("#4A4058");
                        g[x + dx, y] = c;
                    }
            }
            // Banners of both between them: the kingdom's gold, the watchers' violet.
            foreach (var (x, main, mark) in new[] { (50, "#A83232", "#F0C850"), (104, "#4A2A6A", "#D8C8FF") })
            {
                var cloth = Ramp.Of(main);
                g.Fill(x - 1, 8, 14, 2, Rgba.Hex("#D8B048"));
                for (int y = 10; y < 34; y++)
                    for (int dx = 0; dx < 12; dx++)
                    {
                        if (y > 29 && Math.Abs(dx - 5.5f) < y - 29) continue;
                        g[x + dx, y] = dx < 2 ? cloth.Light : dx > 9 ? cloth.Shade : cloth.Main;
                    }
                foreach (var (dx, dy) in new[] { (5, 0), (6, 0), (4, 1), (7, 1), (3, 2), (8, 2), (4, 3), (7, 3), (5, 4), (6, 4), (5, 2), (6, 2) }) g[x + dx, 17 + dy] = Rgba.Hex(mark);
            }
            Person(g, "guard", Captain, 14, Foot - 1, light: 0.9f);
            Person(g, "demon", "#8A3A3A", 145, Foot - 1, light: 0.9f);
            // The long table with the treaty on it.
            Person(g, "queen", Queen, 55, Foot + 1, PersonView.Side);
            Person(g, "demon", Elder, 105, Foot + 1, PersonView.Side, left: true);
            g.Fill(64, 46, 32, 4, Rgba.Hex("#8A5632"));
            g.Fill(64, 46, 32, 1, Rgba.Hex("#C88A54"));
            g.Fill(64, 50, 32, 1, Rgba.Hex("#3C2216"));
            g.Fill(67, 51, 3, 7, Rgba.Hex("#5A3420"));
            g.Fill(90, 51, 3, 7, Rgba.Hex("#5A3420"));
            g.Fill(73, 45, 14, 3, Rgba.Hex("#F6F2E8"));
            g.Fill(75, 46, 9, 1, Rgba.Hex("#8A90A0"));
            g.Fill(84, 47, 2, 1, Rgba.Hex("#E05A4A"));
            // One candle: the third chair is empty.
            g.Fill(79, 40, 2, 5, Rgba.Hex("#F6F2E8"));
            g.Fill(79, 37, 2, 3, Rgba.Hex("#FFE07A"));
            Glow(g, 80, 38, 16, Rgba.Hex("#FFE0A0"), 0.4f);
            return g;
        }

        // ---- The top of the wall at dusk: the child and the captain, looking toward the nest. ----

        static PixelImage Wall()
        {
            var g = new PixelImage(Width, Height);
            Bands(g, 0, 42, "#20264A", "#343A68", "#584A80", "#8A5A84", "#B8707A", "#D89078");
            foreach (var (x, y) in new[] { (12, 5), (30, 11), (48, 4), (66, 9), (92, 5), (110, 12), (128, 4), (148, 9), (82, 14), (20, 17), (138, 17) }) g[x, y] = Rgba.Hex("#D8E0FF");
            // The far mountains with the nest's mouths lit violet, and the door's light on the clouds above.
            Glow(g, 116, 28, 26, Rgba.Hex("#B07AE0"), 0.4f);
            for (int x = 0; x < Width; x++)
            {
                int far = 34 - (int)(Math.Max(0, 15 - Math.Abs(x - 116) * 0.55) + Math.Max(0, 9 - Math.Abs(x - 92) * 0.5) + Math.Max(0, 8 - Math.Abs(x - 144) * 0.5) + 2 * PixelNoise.Value(x / 2, 0, 7));
                for (int y = far; y < 46; y++) g[x, y] = Rgba.Hex(y == far ? "#6A5A88" : "#3A3258");
                int near = 38 - (int)(2.5 * Math.Sin(x * 0.07) + 1.5 * Math.Sin(x * 0.17));
                for (int y = near; y < 46; y++) g[x, y] = Rgba.Hex(y == near ? "#4A4A60" : "#2A2C42");
            }
            foreach (var (x, y) in new[] { (112, 29), (118, 26), (121, 31), (107, 32), (125, 34) })
            {
                g.Fill(x, y, 2, 2, Rgba.Hex("#D8A8FF"));
                g[x, y + 1] = Rgba.Hex("#8A5AC8");
            }
            // The battlements, then the walk behind them.
            for (int x = 0; x < Width; x += 20)
            {
                Blocks(g, x, 38, x + 11, 46, Rgba.Hex("#6A6A80"), 12, 5, 27);
                g.Fill(x, 37, 12, 1, Rgba.Hex("#A8A0A8"));
            }
            Blocks(g, 0, 45, Width - 1, 51, Rgba.Hex("#5E5E74"), 16, 6, 28);
            g.Fill(0, 44, Width, 1, Rgba.Hex("#9A94A4"));
            Floor(g, 51, Rgba.Hex("#54546A"), 29);
            for (int y = 57; y < Height; y += 7) for (int x = 0; x < Width; x++) g[x, y] = g[x, y].Scale(0.7f).WithAlpha(255);
            // The kingdom's flag, and a brazier.
            g.Fill(26, 6, 2, 46, Rgba.Hex("#6A4424"));
            g[26, 5] = Rgba.Hex("#F0C850");
            g[27, 5] = Rgba.Hex("#F0C850");
            for (int x = 0; x < 24; x++)
            {
                int wave = (int)Math.Round(1.5 * Math.Sin(x * 0.45));
                for (int y = 0; y < 13; y++)
                {
                    if (x > 17 && Math.Abs(y - 6) < x - 17) continue;
                    g[28 + x, 8 + y + wave] = Rgba.Hex(y == 0 ? "#D85048" : Math.Cos(x * 0.45) < -0.3 ? "#7A2028" : "#A83232");
                }
            }
            for (int i = 0; i < 5; i++) g.Fill(38 - i % 3, 12 + i, 3, 1, Rgba.Hex("#F0C850"));
            g.Fill(136, 44, 10, 3, Rgba.Hex("#3A3A48"));
            g.Fill(138, 47, 2, 9, Rgba.Hex("#3A3A48"));
            g.Fill(142, 47, 2, 9, Rgba.Hex("#3A3A48"));
            Glow(g, 141, 40, 24, Rgba.Hex("#F0A050"), 0.4f);
            for (int x = 137; x < 145; x++)
            {
                int tall = 3 + (int)(PixelNoise.Value(x, 3, 6) * 3 + 2 * Math.Sin((x - 137) * Math.PI / 7));
                for (int i = 0; i < tall; i++) g[x, 43 - i] = Rgba.Hex(i > tall * 0.6f ? "#F08A2A" : "#FFE07A");
            }
            Person(g, "girl", Lu, 76, Foot + 2, PersonView.Back);
            Person(g, "guard", Captain, 96, Foot + 2, PersonView.Back);
            return g;
        }
    }
}
