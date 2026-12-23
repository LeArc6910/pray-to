using System;
using Game.Core;

namespace Game.Client
{
    // ---- What the void devourer does to the floor and what comes down on it (Docs/BossRework.md 4.6): the holes it bites,
    // pieces of isles it brings up, fangs, its tail as it comes over the ground, stars that fall, stars that rise out of
    // a hole, the river of them its body leaves, and a light in its belly. Where they are and when is
    // WorldView.VoidDevourer.Beats.cs's. ----
    static partial class VoidDevourerArt
    {
        public const int HoleFrames = 6, HoleSteps = 4;
        const int HoleSide = 72, Bites = 9;

        static readonly Rgba Ivory = Rgba.Hex("#E9E4D8"), IvoryDim = Rgba.Hex("#A79FB4"), IvoryDark = Rgba.Hex("#5F5478");

        // A hole bitten out of the floor: teeth marks round it, the rock's face hanging under its far edge, and the void
        // turning in it. step 0 to 2 as it opens, 3 open.
        public static PixelImage Hole(int step, int frame)
        {
            var image = new PixelImage(HoleSide, HoleSide);
            float full = World.HoleRadius * Ppu * (step == 0 ? 0.35f : step == 1 ? 0.75f : step == 2 ? 1.1f : 1.02f), middle = (HoleSide - 1) / 2f;
            float Rim(float a) => full * (0.86f + 0.15f * MathF.Abs(MathF.Sin(a * Bites / 2 + 0.4f)));
            bool In(int x, int y)
            {
                float dx = x - middle, dy = y - middle;
                return MathF.Sqrt(dx * dx + dy * dy) < Rim(MathF.Atan2(dy, dx));
            }
            for (int y = 0; y < HoleSide; y++)
                for (int x = 0; x < HoleSide; x++)
                {
                    float dx = x - middle, dy = y - middle, r = MathF.Sqrt(dx * dx + dy * dy), a = MathF.Atan2(dy, dx), rim = Rim(a);
                    if (r >= rim)
                    {
                        // The lip, lit from below, then splits running off from between the teeth marks.
                        float off = r - rim;
                        if (off < 1.2f) image[x, y] = step < 3 ? MawLit : dy > 0 ? MawLit : MawMid;
                        else if (off < 2.2f) image[x, y] = Edge.WithAlpha(210);
                        else
                        {
                            float between = MathF.Abs(MathF.Sin(a * Bites / 2 + 0.4f)), run = 4 + 7 * PixelNoise.Value((int)MathF.Round((a + 3.2f) * Bites / 6.2832f), 1, 641);
                            if (between < 1.6f / r * 2 && off < run) image[x, y] = Edge.WithAlpha(190);
                        }
                        continue;
                    }
                    // The rock's face under the far edge.
                    int under = 0;
                    while (under < 12 && y - under - 1 >= 0 && In(x, y - under - 1)) under++;
                    float ragged = 6 + 5 * Smooth(x / 3.5f, 0, 642);
                    if (under < ragged)
                    {
                        image[x, y] = under < 1 ? CliffTop : under < 3 ? CliffLit : under < ragged * 0.65f ? Cliff : CliffDark;
                        continue;
                    }
                    // Three arms of dim light winding into it.
                    float wound = MathF.Sin(3 * (a + 2.4f * MathF.Log(Math.Max(1, r) / 4) - frame * 2 * MathF.PI / (3 * HoleFrames)));
                    float cloud = wound * 0.6f + 0.6f * Smooth(x / 5f, y / 5f, 643);
                    var c = r < 3.5f ? Edge : cloud > 0.75f ? AuroraB.Mix(SeaCloud, 0.35f) : cloud > 0.4f ? SeaCloud : cloud > 0.05f ? SeaLit : cloud > -0.3f ? SeaMid : SeaDeep;
                    int star = (x * 73856093 ^ y * 19349663) & 0x7F;
                    if (star == 5 && (frame + x) % 3 != 0) c = Pale;
                    else if (star == 6) c = Glow;
                    // The lip's light on the near side.
                    if (r > rim - 1.6f && dy > 0) c = MawLit.Mix(Glow, 0.3f);
                    image[x, y] = c;
                }
            return image;
        }

        // A piece of an isle, wide pixels across: its floor on top, the rock hanging under it.
        public static PixelImage IsleChunk(int wide, int variant)
        {
            int flat = (int)(wide * 0.56f), deep = (int)(wide * 0.5f);
            var image = new PixelImage(wide + 2, flat + deep + 2);
            float cx = (wide + 1) / 2f, cy = flat / 2f + 0.5f, rx = wide / 2f, ry = flat / 2f;
            float Edge1(float a) => 0.88f + 0.12f * Smooth(MathF.Cos(a) * 3 + 9, MathF.Sin(a) * 3 + 9, 650 + variant);
            bool Top(int x, int y)
            {
                float dx = (x - cx) / rx, dy = (y - cy) / ry;
                return MathF.Sqrt(dx * dx + dy * dy) < Edge1(MathF.Atan2(dy, dx));
            }
            for (int x = 0; x < image.Width; x++)
            {
                int foot = -1;
                for (int y = 0; y < flat + 1; y++) if (Top(x, y)) foot = y;
                if (foot < 0) continue;
                float across = (x - cx) / rx, hang = deep * (1 - across * across) * (0.55f + 0.45f * Smooth(x / 5f, variant * 7, 654)) + 2;
                for (int y = 0; y < image.Height; y++)
                {
                    if (Top(x, y))
                    {
                        bool rim = !Top(x, y - 1) || !Top(x - 1, y);
                        int row = y / 9, seam = (x + row % 2 * 9) % 18;
                        var c = rim ? CliffTop : y % 9 == 0 || seam == 0 ? Cliff : Smooth(x / 6f, y / 4f, 655) > 0.55f ? CliffLit.Mix(CliffTop, 0.3f) : CliffLit;
                        image[x, y] = c;
                    }
                    else if (y > foot && y - foot < hang)
                    {
                        float down = (y - foot) / hang, grain = Smooth(x / 4f, y / 7f, 656);
                        image[x, y] = down > 0.86f ? MawLit : y - foot < 2 ? CliffDark : grain > 0.6f && down < 0.6f ? CliffLit : down < 0.5f ? Cliff : CliffDark;
                    }
                }
            }
            Outlined(image);
            return image;
        }

        // What it is once it has struck: its floor sunk into the ground and splitting, fewer slabs of it with each step (0 to 3).
        public static PixelImage Rubble(int wide, int step)
        {
            var image = new PixelImage(wide, wide);
            float middle = (wide - 1) / 2f;
            const int cell = 9;
            for (int y = 0; y < wide; y++)
                for (int x = 0; x < wide; x++)
                {
                    float dx = x - middle, dy = y - middle, r = MathF.Sqrt(dx * dx + dy * dy) / (wide / 2f);
                    if (r > 0.96f) continue;
                    // The nearest of the shaken corners is the slab, the next nearest its edge.
                    float near = 99, next = 99;
                    int own = 0;
                    for (int cy = y / cell - 1; cy <= y / cell + 1; cy++)
                        for (int cx = x / cell - 1; cx <= x / cell + 1; cx++)
                        {
                            float px = (cx + PixelNoise.Value(cx, cy, 661)) * cell - x, py = (cy + PixelNoise.Value(cx, cy, 662)) * cell - y, d = MathF.Sqrt(px * px + py * py);
                            if (d < near) (next, near, own) = (near, d, cx * 31 + cy);
                            else if (d < next) next = d;
                        }
                    float stays = PixelNoise.Value(own, 3, 663) * 0.7f + (1 - r) * 0.3f;
                    if (stays < step * 0.26f - 0.02f || r > 0.7f && PixelNoise.Value(own, 5, 664) > 0.7f) continue;
                    float seam = next - near;
                    image[x, y] = seam < 1.3f ? step == 0 ? MawLit : Edge : seam < 2.4f && dy < 0 ? CliffTop : PixelNoise.Value(own, 4, 665) > 0.5f ? CliffLit : Cliff.Mix(CliffLit, 0.4f);
                }
            return image;
        }

        // A fang pointing along +x, out of the gum it stands in.
        public const int FangLength = 46, FangWide = 20;
        public static PixelImage Fang()
        {
            var image = new PixelImage(FangLength, FangWide);
            for (int x = 1; x < FangLength - 1; x++)
            {
                float along = (x - 1) / (float)(FangLength - 3), middle = FangWide / 2f - 0.5f + 2.5f * MathF.Sin(along * 2.2f) - 1;
                float half = 7.6f * MathF.Pow(1 - along, 0.75f) + 0.4f;
                for (int y = 0; y < FangWide; y++)
                {
                    float off = y - middle;
                    if (MathF.Abs(off) > half) continue;
                    float share = off / Math.Max(1, half);
                    image[x, y] = along < 0.18f ? share < -0.3f ? FleshLit : share > 0.5f ? FleshDeep : Flesh
                        : along < 0.23f ? IvoryDark
                        : share < -0.45f ? Pale : share < 0.3f ? Ivory : share < 0.7f ? IvoryDim : IvoryDark;
                    // Grooves down its root.
                    if (along > 0.23f && along < 0.5f && (int)MathF.Round(off) == 1) image[x, y] = IvoryDim;
                }
            }
            Outlined(image);
            return image;
        }

        // Its tail seen from over it, along +x from where it leaves the body to its flukes: as long as the blow reaches.
        public const int TailLength = 212, TailWide = 104;
        public static PixelImage GreatTail()
        {
            var image = new PixelImage(TailLength, TailWide);
            const float root = 142, tip = 48;
            float middle = (TailWide - 1) / 2f;
            for (int y = 0; y < TailWide; y++)
                for (int x = 0; x < TailLength; x++)
                {
                    float off = y - middle, aside = MathF.Abs(off);
                    float stalk = 15 - 9 * MathF.Min(1, x / 150f);
                    bool body = x < root + 18 && aside < stalk;
                    // The flukes: out and back from the root, a notch between them.
                    float v = aside / tip;
                    bool fluke = v < 1 && x > root + 50 * MathF.Pow(v, 1.4f) && x < root + 44 + 20 * MathF.Sin(MathF.PI * MathF.Min(1, v * 1.15f)) + 6 * v;
                    if (!body && !fluke) continue;
                    float light = body ? -off / stalk : -off / tip * 0.7f + 0.15f;
                    float grain = Smooth(x / 9f, y / 4f, 671);
                    var c = light > 0.55f ? HideLit.Mix(Rim, 0.35f) : light > 0 ? grain > 0.5f ? HideLit : Hide : grain > 0.62f ? Hide : HideDeep;
                    // Ribs of the flukes, fanning out.
                    if (fluke && !body && ((int)(MathF.Atan2(aside + 8, x - root + 14) * 22) & 3) == 0) c = RimDim;
                    int star = (x * 73856093 ^ y * 19349663) & 0x7F;
                    if (star == 3) c = Pale;
                    else if (star == 4 || star == 9) c = Glow;
                    image[x, y] = c;
                }
            // A light all along its outline, then the dark line round it.
            var lit = new System.Collections.Generic.List<(int, int, bool)>();
            for (int y = 1; y < TailWide - 1; y++)
                for (int x = 1; x < TailLength - 1; x++)
                    if (image.IsSet(x, y) && (!image.IsSet(x, y - 1) || !image.IsSet(x + 1, y) || !image.IsSet(x, y + 1) || !image.IsSet(x - 1, y))) lit.Add((x, y, y < middle));
            foreach (var (x, y, up) in lit) image[x, y] = up || x > root ? RimBright : Rim;
            Outlined(image);
            return image;
        }

        // The stars it drags after it: a slice of a round, from +x turned up (counterclockwise) and thinning out, or down;
        // its middle is the picture's lower left corner, or the upper one.
        public const int TrailSide = 212;
        public static PixelImage TailTrail(bool down)
        {
            var image = new PixelImage(TrailSide, TrailSide);
            for (int y = 0; y < TrailSide; y++)
                for (int x = 0; x < TrailSide; x++)
                {
                    float dx = x + 0.5f, dy = down ? y + 0.5f : TrailSide - y - 0.5f, r = MathF.Sqrt(dx * dx + dy * dy), a = MathF.Atan2(dy, dx) / (MathF.PI / 2);
                    if (r > TrailSide - 2 || r < 46) continue;
                    float band = PixelNoise.Value((int)(r / 2.5f), 1, 681), ends = 0.25f + 0.75f * PixelNoise.Value((int)(r / 2.5f), 2, 681);
                    float left = 1 - a / ends;
                    if (left <= 0) continue;
                    if (r > TrailSide - 8) image[x, y] = Pale.WithAlpha((int)(235 * left));
                    else if (band > 0.45f) image[x, y] = (band > 0.88f ? Pale : band > 0.7f ? Glow : AuroraB).WithAlpha((int)((60 + 170 * band) * left));
                }
            return image;
        }

        // A star with four points, reach pixels from its heart; hollow as it goes out.
        public static PixelImage Star(int reach, bool hollow)
        {
            int side = reach * 2 + 1;
            var image = new PixelImage(side, side);
            for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                {
                    float dx = MathF.Abs(x - reach) / (reach * 0.8f + 0.5f), dy = MathF.Abs(y - reach) / (reach + 0.5f);
                    float into = MathF.Pow(dx, 0.56f) + MathF.Pow(dy, 0.56f), r = MathF.Sqrt(dx * dx + dy * dy);
                    if (into < 1)
                    {
                        if (hollow && into < 0.72f) continue;
                        image[x, y] = into < 0.74f ? Pale : into < 0.88f ? RimBright.Mix(Glow, 0.5f) : Glow;
                    }
                    // Its light round the heart.
                    else if (!hollow && r < 0.42f && ((x + y) & 1) == 0) image[x, y] = (r < 0.3f ? Glow : AuroraB).WithAlpha(170);
                }
            return image;
        }

        // The streak behind one that falls, along +x from its head.
        public const int CometLength = 60;
        public static PixelImage Comet(int frame)
        {
            var image = new PixelImage(CometLength, 11);
            for (int x = 0; x < CometLength; x++)
            {
                float left = 1 - x / (float)CometLength, half = 4.6f * left * left + 0.4f;
                for (int y = 0; y < 11; y++)
                {
                    float off = MathF.Abs(y - 5), share = off / half;
                    if (share > 1 || PixelNoise.Value((x + frame * 7) / 4, y, 691) > left + 0.35f) continue;
                    image[x, y] = (share < 0.35f && left > 0.45f ? Pale : share < 0.7f ? Glow : AuroraB).WithAlpha((int)(90 + 165 * left));
                }
            }
            return image;
        }

        // The line of a constellation, along +x: a thread with beads running along it and a star at every third tile.
        public static PixelImage StarThread(int length, int frame)
        {
            var image = new PixelImage(length, 13);
            for (int x = 0; x < length; x++)
            {
                if (x % 4 != 3) image[x, 6] = Glow.WithAlpha(200);
                if (((x - frame * 4) % 16 + 16) % 16 < 3) image[x, 6] = Pale;
            }
            for (int x = 12; x < length - 6; x += 48) Spark(image, x, 6, 4 + ((x / 48 + frame) & 1), Pale);
            return image;
        }

        // Stars going up out of a hole in a pillar: 0 and 1 as it comes, 2 and 3 full, 4 and 5 thinning. Its foot is
        // the middle of the picture's lower end.
        public const int PillarWide = 88, PillarHigh = 176, PillarSteps = 6;
        public static PixelImage StarPillar(int step)
        {
            var image = new PixelImage(PillarWide, PillarHigh);
            float middle = (PillarWide - 1) / 2f, top = step == 0 ? 0.45f : step == 1 ? 0.8f : 1, thin = step < 4 ? 1 : step == 4 ? 0.6f : 0.3f;
            for (int y = 0; y < PillarHigh; y++)
            {
                // From its foot up.
                float up = (PillarHigh - 1 - y) / (float)PillarHigh;
                if (up > top) continue;
                float half = 38 * thin * (up < 0.06f ? MathF.Sqrt(up / 0.06f) : 1 - 0.35f * up) * (0.88f + 0.24f * Smooth(y / 9f + step * 3, 0, 701));
                float end = MathF.Min(1, (top - up) / 0.25f);
                half *= MathF.Sqrt(end);
                for (int x = 0; x < PillarWide; x++)
                {
                    float share = MathF.Abs(x - middle) / Math.Max(0.5f, half);
                    if (share > 1) continue;
                    float flow = Smooth(x / 3f, (y + step * 23) / 16f, 702);
                    if (share > 0.75f && flow < 0.45f) continue;
                    var c = share < 0.28f + 0.2f * flow ? Pale : share < 0.6f ? flow > 0.5f ? RimBright : Glow : flow > 0.55f ? Glow : AuroraB;
                    image[x, y] = c.WithAlpha((int)((share < 0.6f ? 235 : 180) * (0.5f + 0.5f * end)));
                }
            }
            for (int i = 0; i < 16; i++)
            {
                int x = (int)(middle + (PixelNoise.Value(i, 1, 703) - 0.5f) * 80), y = (int)(((PixelNoise.Value(i, 2, 703) - step * 0.21f) % 1 + 1) % 1 * PillarHigh);
                if (1 - y / (float)PillarHigh < top) Spark(image, x, y, 2 + (i & 1), i % 3 == 0 ? AuroraA : Pale);
            }
            return image;
        }

        // The river of stars its body leaves, wide pixels across, running along +x; laid end to end. Without a bed only
        // the stars run.
        public const int RiverLength = 64, RiverFrames = 4;
        public static PixelImage StarRiver(int wide, int frame, bool bed)
        {
            var image = new PixelImage(RiverLength, wide);
            float middle = (wide - 1) / 2f;
            if (bed)
                for (int y = 0; y < wide; y++)
                    for (int x = 0; x < RiverLength; x++)
                    {
                        // It has to meet itself at the ends.
                        float turn = x * 2 * MathF.PI / RiverLength, wave = 1.6f * MathF.Sin(turn) + 1.1f * MathF.Sin(turn * 3 + 1);
                        float off = MathF.Abs(y - middle) - wave, share = off / (wide / 2f - 3);
                        if (share > 1) continue;
                        if (share > 1 - 3f / wide) image[x, y] = Glow.WithAlpha(230);
                        else if (share > 1 - 7f / wide) image[x, y] = AuroraB.WithAlpha(200);
                        else
                        {
                            float flow = MathF.Sin(y * 0.55f + 2.2f * MathF.Sin(turn - frame * MathF.PI / 2 + y * 0.12f));
                            image[x, y] = (flow > 0.72f ? AuroraB : flow > 0.2f ? SeaCloud : SeaLit).WithAlpha(flow > 0.72f ? 190 : 150);
                        }
                    }
            int stars = Math.Max(5, wide / 5);
            for (int i = 0; i < stars; i++)
            {
                int y = 3 + (int)((wide - 6) * ((i * 0.618034f) % 1)), at = (int)(PixelNoise.Value(i, 1, 711) * RiverLength) + frame * RiverLength / RiverFrames, tail = 5 + (int)(9 * PixelNoise.Value(i, 2, 711));
                var c = i % 4 == 0 ? AuroraA : i % 3 == 0 ? RimBright : Pale;
                for (int k = 0; k < tail; k++) image[((at - k) % RiverLength + RiverLength) % RiverLength, y] = c.WithAlpha(240 - 200 * k / tail);
                if (i % 3 != 0) continue;
                int head = at % RiverLength;
                for (int k = -1; k <= 1; k++) if (image.Inside(head, y + k)) image[head, y + k] = c;
                if (head < RiverLength - 1) image[head + 1, y] = c;
            }
            return image;
        }

        // A light in its belly, burning through the hide for a hole it has bitten; over it how many are out already.
        public const int BellyLightSide = 34;
        public static PixelImage BellyLight(int gone, int frame)
        {
            var image = new PixelImage(BellyLightSide, BellyLightSide);
            const float cx = 16.5f, cy = 19.5f;
            float beat = frame switch { 0 => 0, 1 => 0.6f, 2 => 1, _ => 0.5f };
            for (int y = 0; y < BellyLightSide; y++)
                for (int x = 0; x < BellyLightSide; x++)
                {
                    float dx = x - cx, dy = y - cy, r = MathF.Sqrt(dx * dx + dy * dy), a = MathF.Atan2(dy, dx);
                    float skin = 11.6f + 0.9f * MathF.Sin(a * 6);
                    if (r > skin + 1) continue;
                    if (r > skin) image[x, y] = Edge;
                    else if (r > skin - 2) image[x, y] = dy < 0 ? RimBright : Glow;
                    else if (r > skin - 3.2f) image[x, y] = GlowDeep;
                    else
                    {
                        // The star it ate, burning.
                        float ax = MathF.Abs(dx) / 8.6f, ay = MathF.Abs(dy) / 8.6f, into = MathF.Pow(ax, 0.6f) + MathF.Pow(ay, 0.6f);
                        image[x, y] = r < 2.4f + beat || into < 0.82f ? Pale : into < 1.02f + 0.1f * beat ? Glow : r < 5.4f + 1.6f * beat ? GlowDeep : MawMid;
                    }
                }
            for (int i = 0; i < World.LightsToFell; i++)
                for (int y = 0; y < 5; y++)
                    for (int x = 0; x < 5; x++)
                    {
                        int from = Math.Abs(x - 2) + Math.Abs(y - 2);
                        if (from > 2) continue;
                        image[(int)cx - 9 + i * 7 + x, 1 + y] = from == 2 ? Edge : i < gone ? RedStar : RimDim;
                    }
            return image;
        }

        // A dark line round everything drawn, where there is room for it.
        static void Outlined(PixelImage image)
        {
            var round = new System.Collections.Generic.List<(int, int)>();
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    if (image.IsSet(x, y)) continue;
                    if (image.IsSetIn(x - 1, y) || image.IsSetIn(x + 1, y) || image.IsSetIn(x, y - 1) || image.IsSetIn(x, y + 1)) round.Add((x, y));
                }
            foreach (var (x, y) in round) image[x, y] = Edge;
        }

        static bool IsSetIn(this PixelImage image, int x, int y) => image.Inside(x, y) && image.IsSet(x, y);
    }
}
