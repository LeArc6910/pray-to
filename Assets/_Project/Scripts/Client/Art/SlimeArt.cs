using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The great slimes (Docs/BossLook.md, 2026-12-31): the slime mother, the slime king, the big slime and the void
    // splitter, each a heap of jelly in place of one half circle. A body is a few lumps of different weight run together
    // (Lump), sagging onto a hem of toes, lit as one from the upper left; what light goes in comes out again low on its
    // far side, and what it has swallowed is seen through it. Every pose is drawn at its own size (CreatureArt.Monster
    // made them by doubling or dropping rows, which tore whatever lay there), and that size is the one it always had.
    static partial class SlimeArt
    {
        // Off, each is drawn as it was, dot for dot.
        public static bool Mother = true, Others = true;

        // The picture of one of the four, or null for another kind (or one that is off).
        public static PixelImage Draw(string id, Rgba color, int frame, MonsterView view, MonsterPose pose)
        {
            if (id == "slime_mother" ? !Mother : !Others) return null;
            frame &= 1;
            switch (id)
            {
                case "slime_mother": return DrawMother(new Jelly(46, 32, 0, color, frame, view, pose));
                case "slime_king": return DrawKing(new Jelly(44, 31, 3, color, frame, view, pose));
                case "big_slime": return DrawBig(new Jelly(26, 19, 0, color, frame, view, pose));
                case "void_splitter": return DrawSplitter(new Jelly(26, 22, 0, color, frame, view, pose, false));
                default: return null;
            }
        }

        // A lump of jelly, in halves of the body's width (across, 0 its middle) and in its height (up from the ground).
        readonly struct Lump
        {
            public readonly float X, Y, Rx, Ry, Deep;
            public Lump(float x, float y, float rx, float ry, float deep) { X = x; Y = y; Rx = rx; Ry = ry; Deep = deep; }
        }

        // What runs down its skin: from one place to another, so thick at each end, in dots.
        readonly struct Run
        {
            public readonly float X0, Y0, X1, Y1, R0, R1;
            public Run(float x0, float y0, float x1, float y1, float r0, float r1) { X0 = x0; Y0 = y0; X1 = x1; Y1 = y1; R0 = r0; R1 = r1; }
        }

        // A toe of its hem: where on the ground, half as wide and as high (dots).
        readonly struct Toe
        {
            public readonly float X, Wide, High;
            public Toe(float x, float wide, float high) { X = x; Wide = wide; High = high; }
        }

        // One picture being made.
        sealed class Jelly
        {
            public readonly int W, H, Top, Frame;
            public readonly bool Back;
            public readonly MonsterPose Pose;
            public readonly Rgba Color;
            public readonly PixelImage Image;
            // The body's eight colours, dark to light.
            public Rgba[] Tones;
            // Which colour each dot has, -1 outside it.
            public readonly int[,] Tone;
            float _left, _right, _high, _low;

            // width, height: the body as it stands; over: rows above it (a crown). squats: its second step is two wider
            // and a row lower.
            public Jelly(int width, int height, int over, Rgba color, int frame, MonsterView view, MonsterPose pose, bool squats = true)
            {
                if (frame == 1 && squats) { width += 2; height--; }
                // As CreatureArt.Monster reshapes a big body.
                int step = height + over >= 30 ? 3 : 2;
                switch (pose)
                {
                    case MonsterPose.Windup: width += step + 1; height -= step + 1; break;
                    case MonsterPose.Strike: width -= step; height += step; break;
                    case MonsterPose.Hurt: width += step; height -= step; break;
                }
                W = width; H = height; Top = over; Frame = frame; Color = color; Pose = pose;
                Back = view == MonsterView.Back;
                Image = new PixelImage(W, H + Top);
                Tone = new int[H + Top, W];
            }

            // Which dot a place on the body is at.
            public int X(float x) => (int)MathF.Floor((x + 1) * 0.5f * W);
            public int Y(float y) => Top + (int)MathF.Floor((1 - y) * H);

            public bool In(int x, int y) => x >= 0 && y >= 0 && x < W && y < H + Top && Tone[y, x] >= 0;

            static float Height(Lump[] lumps, float x, float y)
            {
                const float Soft = 0.09f;
                float z = -9;
                foreach (var l in lumps)
                {
                    float dx = (x - l.X) / l.Rx, dy = (y - l.Y) / l.Ry, q = dx * dx + dy * dy;
                    float h = q < 1 ? l.Deep * MathF.Sqrt(1 - q) : (1 - q) * 0.5f * l.Deep;
                    // Where two lumps come near one another the hollow between them fills.
                    float gap = MathF.Abs(h - z);
                    z = MathF.Max(h, z) + (gap < Soft ? (Soft - gap) * (Soft - gap) / (4 * Soft) : 0);
                }
                return z;
            }

            // Lays the body: its lumps fitted to the picture's size, what runs down it, and its light. glow: how much light
            // comes out again low on its far side. toes: what it rests on; between them the ground shows.
            public void Lay(Lump[] lumps, Run[] runs, Toe[] toes, int salt, float glow, float uneven = 0.04f)
            {
                Fit(lumps);
                int rows = H + Top;
                var z = new float[rows + 2, W + 2];
                float round = W * 0.42f;
                for (int y = 0; y < rows; y++)
                {
                    for (int x = 0; x < W; x++)
                    {
                        float u = _left + (_right - _left) * (x + 0.5f) / W, v = _high - (_high - _low) * (y - Top + 0.5f) / H;
                        float h = y < Top ? -1 : Height(lumps, u, v) * round;
                        z[y + 1, x + 1] = h > 0 ? h : -1;
                    }
                }
                if (toes.Length > 0) Part(z, toes);
                for (int y = 0; y < rows; y++)
                {
                    for (int x = 0; x < W; x++)
                    {
                        float at = z[y + 1, x + 1];
                        if (at < 0) { Tone[y, x] = -1; continue; }
                        // Past its edge it falls away.
                        float l = z[y + 1, x], r = z[y + 1, x + 2], a = z[y, x + 1], b = z[y + 2, x + 1];
                        float sx = ((r < 0 ? at - 3.2f : r) - (l < 0 ? at - 3.2f : l)) * 0.5f, sy = ((b < 0 ? at - 1.6f : b) - (a < 0 ? at - 3.2f : a)) * 0.5f;
                        float whole = 1 / MathF.Sqrt(sx * sx + sy * sy + 1);
                        float nx = -sx * whole, ny = sy * whole, nz = whole;
                        float light = nx * -0.52f + ny * 0.62f + nz * 0.59f;
                        float up = 1 - (y - Top + 0.5f) / H, across = (x + 0.5f) / W;
                        float tone = 0.31f + 0.43f * light + 0.07f * (up - 0.5f) - 0.08f * (across - 0.5f);
                        // The light that went in, gathered low on the far side, a little inside the edge.
                        float gx = (across - 0.76f) / 0.2f, gy = (up - 0.2f) / 0.17f, g = gx * gx + gy * gy;
                        if (g < 1 && glow > 0) tone += glow * (1 - g);
                        
                        // A hand's unevenness: the edge of one tone against the next wanders.
                        tone += (Wander(x * 0.23f, y * 0.3f, salt) - 0.5f) * uneven;
                        Tone[y, x] = Math.Clamp((int)(tone * 8), 0, 7);
                    }
                }
                Tidy();
                Rim();
                if (toes.Length > 0) Hem(toes);
                foreach (var run in runs) Drip(run);
                Ink();
            }

            // The size the lumps have together, so that they fill the picture to its edges.
            void Fit(Lump[] lumps)
            {
                const int Wide = 104, High = 52;
                const float Step = 0.025f;
                static float U(int i) => -1.3f + i * Step;
                static float V(int i) => (i + 0.5f) * Step;
                int top = High - 1, left = Wide, right = -1;
                bool Any(int row)
                {
                    for (int i = 0; i <= Wide; i++) if (Height(lumps, U(i), V(row)) > 0) return true;
                    return false;
                }
                while (top > 0 && !Any(top)) top--;
                for (int row = 0; row <= top; row++)
                {
                    // Only what would widen it is looked at.
                    for (int i = 0; i < left; i++) if (Height(lumps, U(i), V(row)) > 0) left = i;
                    for (int i = Wide; i > right; i--) if (Height(lumps, U(i), V(row)) > 0) right = i;
                }
                _left = U(left); _right = U(right); _low = 0; _high = V(top) + Step * 0.5f;
            }

            // Opens the ground between its toes.
            void Part(float[,] z, Toe[] toes)
            {
                for (int up = 0; up < 3; up++)
                {
                    int y = H + Top - 1 - up;
                    for (int x = 0; x < W; x++)
                        if (Nearest(toes, x, out _) > (up == 0 ? 0.80f : up == 1 ? 1.02f : 1.22f)) z[y + 1, x + 1] = -1;
                }
            }

            // How far off the nearest toe's middle a column is, in its half widths.
            float Nearest(Toe[] toes, int x, out int which)
            {
                float best = 99;
                which = 0;
                for (int i = 0; i < toes.Length; i++)
                {
                    float d = MathF.Abs(x + 0.5f - (toes[i].X + 1) * 0.5f * W) / toes[i].Wide;
                    if (d < best) { best = d; which = i; }
                }
                return best;
            }

            // Its hem: each toe round by itself, a crease between one and the next that closes higher up.
            void Hem(Toe[] toes)
            {
                for (int x = 0; x < W; x++)
                {
                    float d = Nearest(toes, x, out int which);
                    var toe = toes[which];
                    float side = (x + 0.5f - (toe.X + 1) * 0.5f * W) / toe.Wide, high = d < 1 ? toe.High * MathF.Sqrt(1 - d * d) + 1 : 0;
                    for (int up = 0; up < toe.High + 2; up++)
                    {
                        int y = H + Top - 1 - up;
                        if (!In(x, y)) continue;
                        int by = up + 0.5f < high
                            ? up + 1.5f >= high ? side < 0.35f ? 2 : 1 : up == 0 ? -1 : side > 0.5f ? 0 : 1
                            : up < 4 ? -1 : 0;
                        Tone[y, x] = Math.Clamp(Tone[y, x] + by, 0, 6);
                    }
                }
            }

            // What runs down it: a bead on a thread, lit on one side, its shadow under it.
            void Drip(Run run)
            {
                float x0 = (run.X0 + 1) * 0.5f * W, y0 = Top + (1 - run.Y0) * H, x1 = (run.X1 + 1) * 0.5f * W, y1 = Top + (1 - run.Y1) * H;
                float ex = x1 - x0, ey = y1 - y0, per = 1 / MathF.Max(0.01f, ex * ex + ey * ey);
                bool On(int x, int y)
                {
                    float px = x + 0.5f - x0, py = y + 0.5f - y0, t = Math.Clamp((px * ex + py * ey) * per, 0, 1);
                    float dx = px - ex * t, dy = py - ey * t, r = run.R0 + (run.R1 - run.R0) * t * t * t;
                    return dx * dx + dy * dy < r * r;
                }
                int wide = (int)MathF.Ceiling(MathF.Max(run.R0, run.R1)) + 1;
                for (int y = (int)y0; y <= (int)y1 + wide + 1; y++)
                {
                    for (int x = (int)MathF.Min(x0, x1) - wide; x <= (int)MathF.Max(x0, x1) + wide; x++)
                    {
                        if (!In(x, y)) continue;
                        int by = On(x, y) ? On(x + 1, y) && On(x, y + 1) ? 1 : 0 : On(x - 1, y) || On(x, y - 1) || On(x - 1, y - 1) ? -1 : 0;
                        Tone[y, x] = Math.Clamp(Tone[y, x] + by, 0, 6);
                    }
                }
                int gx = (int)(x1 - run.R1 * 0.3f), gy = (int)(y1 - run.R1 * 0.4f);
                if (In(gx, gy)) Tone[gy, gx] = 7;
            }

            // Its thin edge on the far side lets the light out.
            void Rim()
            {
                for (int y = Top + H / 4; y < H + Top - 3; y++)
                {
                    int x = W - 1;
                    while (x > 0 && Tone[y, x] < 0) x--;
                    if (x < W / 2) continue;
                    Tone[y, x] = y > Top + H / 2 ? 4 : Math.Max(Tone[y, x], 3);
                }
            }

            // No dot stands alone in another tone.
            void Tidy()
            {
                for (int y = 1; y < H + Top - 1; y++)
                {
                    for (int x = 1; x < W - 1; x++)
                    {
                        int at = Tone[y, x], l = Tone[y, x - 1], r = Tone[y, x + 1], a = Tone[y - 1, x], b = Tone[y + 1, x];
                        if (at < 0 || l == at || r == at || a == at || b == at) continue;
                        Tone[y, x] = l == r && l >= 0 ? l : a == b && a >= 0 ? a : Math.Max(l, 0);
                    }
                }
            }

            void Ink()
            {
                for (int y = 0; y < H + Top; y++)
                    for (int x = 0; x < W; x++)
                        if (Tone[y, x] >= 0) Image[x, y] = Tones[Tone[y, x]];
            }

            // A thing inside it: its middle's foot on that dot, seen through so much jelly (0 none, 1 all of it).
            public void Sunk(string[] rows, IReadOnlyDictionary<char, Rgba> colors, int cx, int foot, float murk, bool mirrored = false)
            {
                for (int y = 0; y < rows.Length; y++)
                {
                    int wide = rows[y].Length;
                    for (int x = 0; x < wide; x++)
                    {
                        char c = rows[y][mirrored ? wide - 1 - x : x];
                        int px = cx - wide / 2 + x, py = foot - rows.Length + 1 + y;
                        if (c == '.' || !In(px, py) || Tone[py, px] == 0) continue;
                        Image[px, py] = c == 'e' ? colors[c] : colors[c].Mix(Tones[Tone[py, px]], murk);
                    }
                }
            }

            // Drawn on its skin; over: past its edge too.
            public void Put(string[] rows, IReadOnlyDictionary<char, Rgba> colors, int left, int top, bool mirrored = false, bool over = false)
            {
                for (int y = 0; y < rows.Length; y++)
                {
                    int wide = rows[y].Length;
                    for (int x = 0; x < wide; x++)
                    {
                        char c = rows[y][mirrored ? wide - 1 - x : x];
                        if (c != '.' && (over || In(left + x, top + y))) Image[left + x, top + y] = colors[c];
                    }
                }
            }

            // One dot of its skin so many tones lighter or darker.
            public void Turn(int x, int y, int by)
            {
                if (In(x, y)) Image[x, y] = Tones[Math.Clamp(Tone[y, x] + by, 0, 7)];
            }

            // A bubble in it: a dark far side, a lit near one, a glint; r 0 is a mere speck.
            public void Bubble(int cx, int cy, int r)
            {
                if (r == 0) { Turn(cx, cy, 2); return; }
                for (int y = -r; y <= r; y++)
                {
                    for (int x = -r; x <= r; x++)
                    {
                        int d = x * x + y * y;
                        if (d > r * r + 1) continue;
                        if (r == 1 && x != 0 && y != 0) continue;
                        bool ring = d > (r - 1) * (r - 1) + (r > 1 ? 1 : 0);
                        // What light it gathers lies opposite the light.
                        Turn(cx + x, cy + y, !ring ? 1 : x + y > 0 ? 2 : x + y < 0 ? -1 : 0);
                    }
                }
                if (In(cx - r / 2, cy - r / 2)) Image[cx - r / 2, cy - r / 2] = Tones[7];
            }

            public PixelImage Outlined() => Image.Outlined(Ramp.Of(Color).Outline);

            // The eyes' own colour in this pose.
            public Rgba EyeInk => Pose == MonsterPose.Windup ? Rgba.Hex("#FF4A3A") : Pose == MonsterPose.Hurt ? Tones[0] : Rgba.Hex("#1C1626");
        }

        static readonly string[] BigEye = { "ke...", "eee..", "keeeg", ".kee.", "..k.." };
        static readonly string[] BigShut = { "ee...", ".eee.", "...ee", ".eee.", "ee..." };
        static readonly string[] SmallEye = { "e..", "eeg", ".e." };
        static readonly string[] SmallShut = { "e..", ".ee", "e.." };

        // Two small eyes under a heavy brow, set in hollows; none from behind.
        static void Face(Jelly j, float up, float left, float right, bool big)
        {
            if (j.Back) return;
            bool shut = j.Pose == MonsterPose.Hurt;
            var eye = big ? shut ? BigShut : BigEye : shut ? SmallShut : SmallEye;
            var ink = new Dictionary<char, Rgba>
            {
                ['e'] = j.EyeInk, ['k'] = j.Tones[2],
                ['g'] = j.Pose == MonsterPose.Windup ? Rgba.Hex("#FFD0A0") : j.Tones[7],
            };
            int wide = eye[0].Length, y = j.Y(up);
            j.Put(eye, ink, j.X(left) - wide / 2, y);
            j.Put(eye, ink, j.X(right) - wide / 2, y, true);
        }

        static readonly string[] BigGloss =
        {
            "....www",
            "..wwwl.",
            ".wwl...",
            ".wl....",
            "wl.....",
            ".......",
            "w......",
        };
        static readonly string[] SmallGloss = { "..ww", ".wl.", "w...", "....", "l..." };

        // The wet of it: one bent window of light on its shoulder.
        static void Gloss(Jelly j, bool big)
        {
            var ink = new Dictionary<char, Rgba> { ['w'] = Rgba.White, ['l'] = j.Tones[7] };
            j.Put(big ? BigGloss : SmallGloss, ink, j.X(big ? -0.62f : -0.60f), j.Top + (int)(j.H * (big ? 0.12f : 0.16f)));
        }

        static float Wander(float x, float y, int salt)
        {
            int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            float a = PixelNoise.Value(ix, iy, salt), b = PixelNoise.Value(ix + 1, iy, salt), c = PixelNoise.Value(ix, iy + 1, salt), d = PixelNoise.Value(ix + 1, iy + 1, salt);
            return (a + (b - a) * fx) * (1 - fy) + (c + (d - c) * fx) * fy;
        }

        // Eight tones of one colour: its lights lean to the lamp's warmth, its darks to the cold of what stands round it.
        static Rgba[] Eight(Rgba color, Rgba warm, Rgba cold) => new[]
        {
            color.Scale(0.40f).Mix(cold, 0.42f),
            color.Scale(0.54f).Mix(cold, 0.30f),
            color.Scale(0.70f).Mix(cold, 0.20f),
            color.Scale(0.86f).Mix(cold, 0.10f),
            color,
            color.Mix(warm, 0.20f),
            color.Mix(warm, 0.44f),
            color.Mix(warm, 0.78f),
        };

        static readonly Rgba LeafWarm = Rgba.Hex("#F6FFB0"), LeafCold = Rgba.Hex("#0C4650");
        static readonly Rgba VoidWarm = Rgba.Hex("#F0B8FF"), VoidCold = Rgba.Hex("#0A0A3C");
    }
}
