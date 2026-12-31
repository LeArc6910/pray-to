using System;

namespace Game.Client
{
    // ---- The void devourer's effects after the outside review (Docs/EffectReview/void_devourer.md): how its blows burn out,
    // the small signs that say where to go and when, and the grain its marks are filled with. All of it lies along +x
    // unless it says otherwise. ----
    static partial class VoidDevourerArt
    {
        // ---- A blow of its ----

        const float StarCross = 0.18f, StarBurn = 0.2f, StarRim = 0.12f, StarCut = 0.26f;

        // Its blow at an age in seconds: a thin bright front runs through the shape and breaks up into loose dots, fewer
        // toward the edge. No white over the whole of it: that hid the next mark and the player. A line's edges are drawn
        // back to its middle as it stops hurting. False once it is over.
        public static bool StarBlast(HazardField field, Rgba[] ramp, float age, int seed, byte[] buffer, bool flip, float strength)
        {
            int w = field.Width, h = field.Height;
            bool any = false, line = field.Form == HazardForm.Band;
            // A small star of its rain only sparks: no ring goes out from it.
            bool ring = field.Form != HazardForm.Circle || strength >= 0.4f;
            float rim = MathF.Min(0.9f, strength * 1.5f), front = MathF.Min(0.9f, strength * 1.6f);
            // The front as wide in a small ring as along a lane as long as the isle, so by pixels, not by time.
            float runs = line ? MathF.Max(w, h) : MathF.Max(w, h) / 2f, thin = StarCross * (line ? 11 : 7) / MathF.Max(runs, 1);
            for (int y = 0; y < h; y++)
            {
                int row = (flip ? h - 1 - y : y) * w * 4;
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x, at = row + x * 4, depth = field.Depth[i];
                    buffer[at + 3] = 0;
                    if (depth == 0) continue;
                    if (ring && depth <= 2)
                    {
                        bool stays = line ? MathF.Abs(field.Fill[i] / 255f - 0.5f) * 2 < 1 - age / StarCut : age < StarRim;
                        if (!stays) continue;
                        any = true;
                        Lay(buffer, at, depth == 1 ? ramp[0] : ramp[1], rim);
                        continue;
                    }
                    float s = field.Sweep[i] / 255f, tau = age - StarCross * (field.Form == HazardForm.Circle ? s * s : s);
                    if (tau < 0)
                    {
                        any = true;
                        Lay(buffer, at, ramp[2], 0.3f * strength);
                        continue;
                    }
                    float heat = 1 - tau / StarBurn;
                    if (heat <= 0) continue;
                    any = true;
                    float loose = PixelNoise.Value(x >> 1, y >> 1, seed), core = field.Core[i] / 255f;
                    if (ring && tau < thin && loose > tau / thin) Lay(buffer, at, tau < thin * 0.4f ? ramp[0] : ramp[1], front);
                    else if (loose < heat * heat * (0.5f - 0.32f * core)) Lay(buffer, at, heat > 0.75f && loose < 0.12f ? ramp[1] : heat > 0.4f ? ramp[2] : ramp[3], strength * (1 - 0.45f * core));
                }
            }
            return any;
        }

        static void Lay(byte[] buffer, int at, Rgba c, float alpha)
        {
            (buffer[at], buffer[at + 1], buffer[at + 2]) = (c.R, c.G, c.B);
            buffer[at + 3] = (byte)(Math.Clamp(alpha, 0, 1) * 255);
        }

        // ---- Signs ----

        static PixelImage Sign(int wide, int high, Func<float, float, bool> lit, Rgba c)
        {
            var image = new PixelImage(wide, high);
            for (int y = 1; y < high - 1; y++)
                for (int x = 1; x < wide - 1; x++)
                    if (lit(x - (wide - 1) / 2f, y - (high - 1) / 2f)) image[x, y] = c;
            Outlined(image);
            return image;
        }

        // An arrowhead: go this way, or it comes this way.
        public static PixelImage Chevron() => Sign(11, 15, (x, y) => { float at = x + MathF.Abs(y) - 3; return at <= 0.5f && at > -3.5f; }, Pale);
        // A short bar.
        public static PixelImage Tick() => Sign(11, 5, (x, y) => true, Pale);
        // The tip of one of its teeth.
        public static PixelImage ToothTick() => Sign(11, 9, (x, y) => MathF.Abs(y) <= (4.5f - x) * 0.42f, Ivory);
        // The crest of a small wave going to +x: thick in its middle, thin at its horns.
        public static PixelImage Crest() => Sign(9, 19, (x, y) => { float bow = 3 - y * y * 0.075f; return x <= bow + 0.5f && x > bow - 0.6f - 2 * (1 - MathF.Abs(y) / 9); }, Pale);
        // A current drawn in to +x, its tail hooked over.
        public static PixelImage Hook() => Sign(19, 11, (x, y) => MathF.Abs(y - (x > -2 ? 1.5f : 1.5f - (x + 2) * (x + 2) * 0.13f)) < 1.1f || x > 3 && x < 8.6f && MathF.Abs(y - 1.5f) < 8.6f - x && MathF.Abs(y - 1.5f) > 6 - x, Glow);
        // The dark between two dashes of an edge.
        public static PixelImage Gap() => Sign(12, 6, (x, y) => true, Edge);

        // Water off its tail: a drop, its tail behind it.
        public static PixelImage Drop()
        {
            var image = Sign(13, 7, (x, y) => x > 0 ? (x - 2) * (x - 2) + y * y < 6.5f : MathF.Abs(y) < (x + 6) * 0.4f, Glow);
            image[8, 2] = Pale;
            image[7, 2] = Pale;
            return image;
        }

        // Foam thrown aside to +x, thinning: 0 to 2.
        public const int FoamSteps = 3;
        public static PixelImage Foam(int step)
        {
            var image = new PixelImage(16, 16);
            for (int i = 0; i < 9 - step * 2; i++)
            {
                float a = i * 2.4f, far = 1.5f + 0.75f * i;
                int cx = 8 + (int)(MathF.Cos(a) * far * 0.8f), cy = 8 + (int)(MathF.Sin(a) * far), reach = Math.Max(0, 2 - step - i % 2);
                for (int y = -reach; y <= reach; y++)
                    for (int x = -reach; x <= reach; x++)
                        if (x * x + y * y <= reach * reach + 1 && image.Inside(cx + x, cy + y)) image[cx + x, cy + y] = y < 0 ? Pale : i % 3 == 0 ? RimBright : Glow;
            }
            return image;
        }

        // A stone the size of a fist.
        public static PixelImage Pebble(int kind)
        {
            var image = new PixelImage(9, 9);
            for (int y = 1; y < 8; y++)
                for (int x = 1; x < 8; x++)
                {
                    float dx = x - 4, dy = y - 4, a = MathF.Atan2(dy, dx);
                    if (MathF.Sqrt(dx * dx + dy * dy) > 2.3f + kind % 2 + 0.6f * MathF.Cos(a * 3 + kind * 2)) continue;
                    image[x, y] = dy < -0.5f ? CliffTop : dx < 1 ? CliffLit : Cliff;
                }
            Outlined(image);
            return image;
        }

        // A thin bright line that runs out to nothing at both ends.
        public static PixelImage EdgeLine(int length)
        {
            var image = new PixelImage(length, 5);
            for (int x = 0; x < length; x++)
            {
                float left = MathF.Min(1, MathF.Min(x + 1, length - x) / 26f);
                image[x, 2] = Pale.WithAlpha((int)(255 * left));
                if (left > 0.5f) image[x, 1] = image[x, 3] = Glow.WithAlpha((int)(200 * left));
                if (left >= 1 && x % 3 != 0) image[x, 0] = image[x, 4] = AuroraB.WithAlpha(110);
            }
            return image;
        }

        // ---- What its marks are filled with ----

        // A slab of an isle's stone about a point of a piece of it, the same whether it is still falling or lies broken:
        // which one, and how far to the crack beside it.
        const int SlabCell = 9;
        static float Slab(float x, float y, out int own)
        {
            float near = 99, next = 99;
            own = 0;
            int row = (int)MathF.Floor(y / SlabCell), column = (int)MathF.Floor(x / SlabCell);
            for (int cy = row - 1; cy <= row + 1; cy++)
                for (int cx = column - 1; cx <= column + 1; cx++)
                {
                    float px = (cx + PixelNoise.Value(cx, cy, 661)) * SlabCell - x, py = (cy + PixelNoise.Value(cx, cy, 662)) * SlabCell - y, d = MathF.Sqrt(px * px + py * py);
                    if (d < near) (next, near, own) = (near, d, cx * 31 + cy);
                    else if (d < next) next = d;
                }
            return next - near;
        }

        // The piece that can still be stood on: whole slabs with a bright rim and chips lying round it. Its edge breaks away
        // with each step (0 whole, 1 to 3), and the broken stone shows under what is left.
        public const int StoneSteps = 4;
        public static PixelImage StoneFoot(int wide, int step)
        {
            const int room = 6;
            var image = new PixelImage(wide + room * 2, wide + room * 2 + 6);
            float middle = (wide - 1) / 2f;
            bool Stands(int x, int y)
            {
                float dx = x - middle, dy = y - middle, r = MathF.Sqrt(dx * dx + dy * dy) / (wide / 2f);
                if (r > 0.97f) return false;
                Slab(x, y, out int own);
                return step == 0 || PixelNoise.Value(own, 3, 663) * 0.55f + (1 - r) * 0.75f > step * 0.2f;
            }
            for (int y = -room; y < wide + room + 6; y++)
                for (int x = -room; x < wide + room; x++)
                {
                    int px = x + room, py = y + room;
                    if (!image.Inside(px, py)) continue;
                    if (!Stands(x, y))
                    {
                        // The side of what stands above it, dark and broken.
                        int up = 1;
                        while (up < 7 && !Stands(x, y - up)) up++;
                        if (up < 4 + (PixelNoise.Hash(x >> 1, step, 667) & 3)) image[px, py] = up == 1 ? CliffDark : up < 4 ? MawLit : MawDeep;
                        continue;
                    }
                    bool rim = !Stands(x - 1, y) || !Stands(x + 1, y) || !Stands(x, y - 1) || !Stands(x, y + 1), inner = !Stands(x - 2, y) || !Stands(x + 2, y) || !Stands(x, y - 2) || !Stands(x, y + 2);
                    float seam = Slab(x, y, out int own);
                    image[px, py] = rim ? Pale : inner ? RimBright : seam < 1f ? CliffDark : seam < 1.9f ? CliffLit.Mix(CliffTop, 0.5f) : PixelNoise.Value(own, 4, 665) > 0.5f ? CliffLit : Cliff.Mix(CliffLit, 0.4f);
                }
            for (int i = 0; i < 12; i++)
            {
                float a = i * MathF.PI / 6 + 0.3f * PixelNoise.Value(i, 1, 668), far = wide / 2f + 1 + 3 * PixelNoise.Value(i, 2, 668);
                int x = (int)(middle + MathF.Cos(a) * far) + room, y = (int)(middle + MathF.Sin(a) * far) + room, side = 2 + i % 2;
                for (int by = 0; by < side; by++)
                    for (int bx = 0; bx < side; bx++)
                        if (image.Inside(x + bx, y + by)) image[x + bx, y + by] = by == 0 ? CliffTop : by == side - 1 ? CliffDark : CliffLit;
            }
            return image;
        }

        // The water of the void bent the way its tail will go through it, in a wedge from its root: bowed lines, wider apart
        // farther out. Turning the other way it is the same upside down.
        public static PixelImage Grain(int length, float degrees)
        {
            float half = degrees / 2 * MathF.PI / 180;
            int high = (int)(length * MathF.Sin(half) * 2) + 2;
            var image = new PixelImage(length, high);
            for (int y = 0; y < high; y++)
                for (int x = 0; x < length; x++)
                {
                    float dx = x + 0.5f, dy = y + 0.5f - high / 2f, far = MathF.Sqrt(dx * dx + dy * dy), turn = MathF.Atan2(dy, dx) / half;
                    if (MathF.Abs(turn) > 0.94f || far > length - 4 || far < 24) continue;
                    float wave = turn * 3 + 1.1f * MathF.Sin(far / 34f) + far / 160f, line = wave - MathF.Floor(wave), thick = 0.1f + 0.03f * MathF.Sin(far / 17f);
                    if (line > thick || PixelNoise.Value((int)(far / 13), (int)MathF.Floor(wave), 671) < 0.24f) continue;
                    image[x, y] = (line < thick * 0.4f ? Glow : AuroraB).WithAlpha(150);
                }
            return image;
        }

        // Cloud of the galaxy in an eighth of a turn, bent back against the way it goes round: thin arms of it, low.
        public const int NebulaLong = 224, NebulaFrames = 2;
        public static PixelImage Nebula(int frame)
        {
            const int high = 176;
            var image = new PixelImage(NebulaLong, high);
            for (int y = 0; y < high; y++)
                for (int x = 0; x < NebulaLong; x++)
                {
                    float dx = x + 0.5f, dy = y + 0.5f - high / 2f, far = MathF.Sqrt(dx * dx + dy * dy), turn = MathF.Atan2(dy, dx) * 180 / MathF.PI;
                    if (MathF.Abs(turn) > 22.5f || far > NebulaLong - 6 || far < 20) continue;
                    // Meets the next eighth at its sides: the arms are a whole number to an eighth.
                    float arm = turn / 22.5f + 1.5f * MathF.Log(far / 20) - frame * 0.5f, line = arm - MathF.Floor(arm), cloud = Smooth(x / 7f, y / 7f, 681 + frame);
                    if (line > 0.3f || cloud < 0.42f) continue;
                    image[x, y] = (line < 0.07f ? Glow : cloud > 0.62f ? AuroraB : SeaCloud).WithAlpha(line < 0.07f ? 150 : 110);
                }
            return image;
        }

        // Three short arms going down into a throat.
        public const int SpiralFrames = 6;
        public static PixelImage Spiral(int wide, int frame)
        {
            var image = new PixelImage(wide, wide);
            float middle = (wide - 1) / 2f;
            for (int y = 0; y < wide; y++)
                for (int x = 0; x < wide; x++)
                {
                    float dx = x - middle, dy = y - middle, r = MathF.Sqrt(dx * dx + dy * dy) / (wide / 2f);
                    if (r > 0.92f || r < 0.1f) continue;
                    float arm = (MathF.Atan2(dy, dx) / (2 * MathF.PI) + 0.85f * MathF.Log(r + 0.12f)) * 3 + frame / (float)SpiralFrames, line = arm - MathF.Floor(arm);
                    if (line > 0.24f * (1.1f - r)) continue;
                    image[x, y] = (line < 0.05f ? Glow : AuroraB).WithAlpha((int)(210 * MathF.Min(1, (0.95f - r) * 4)));
                }
            return image;
        }

        // The whale among the stars, small: the stars that have gone off so far lit, and the lines between them.
        static readonly (float X, float Y)[] SignStars = { (-5.6f, -1.4f), (-2.9f, 3.9f), (0.8f, 0.3f), (-0.7f, -4.6f), (4.6f, -2.6f), (3.0f, 2.4f) };
        public static PixelImage SkySign(int lit)
        {
            const float per = 6;
            var image = new PixelImage(82, 70);
            (int X, int Y) At(int i) => ((int)(41 + SignStars[i].X * per), (int)(35 - SignStars[i].Y * per));
            for (int i = 1; i < SignStars.Length; i++)
            {
                var (from, to) = (At(i - 1), At(i));
                int steps = Math.Max(Math.Abs(to.X - from.X), Math.Abs(to.Y - from.Y));
                for (int k = 5; k < steps - 4; k++)
                    if (i < lit || k % 4 < 2) image[from.X + (to.X - from.X) * k / steps, from.Y + (to.Y - from.Y) * k / steps] = (i < lit ? Pale : Glow).WithAlpha(i < lit ? 230 : 120);
            }
            for (int i = 0; i < SignStars.Length; i++) Spark(image, At(i).X, At(i).Y, i < lit ? 3 : 1, i < lit ? Pale : Glow.WithAlpha(150));
            return image;
        }

        // ---- From inside it ----

        // A blow on its wall going out through the flesh from where one stands: a broken ring, wider and thinner each step.
        public const int RippleBellySteps = 4;
        public static PixelImage BellyRipple(int step)
        {
            const int side = 128;
            var image = new PixelImage(side, side);
            float middle = (side - 1) / 2f, r = 18 + 14 * step, thick = 3.6f - 0.7f * step;
            for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                {
                    float dx = x - middle, dy = y - middle, a = MathF.Atan2(dy, dx), off = MathF.Sqrt(dx * dx + dy * dy) - r - 1.6f * MathF.Sin(a * 7 + step);
                    if (MathF.Abs(off) > thick || MathF.Sin(a * 5 + step * 2) < -0.55f) continue;
                    image[x, y] = (off < -thick * 0.2f ? FleshLit.Mix(Pale, 0.55f) : FleshLit).WithAlpha(230 - 40 * step);
                }
            return image;
        }
    }
}
