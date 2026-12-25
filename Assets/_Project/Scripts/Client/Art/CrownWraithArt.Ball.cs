using System;

namespace Game.Client
{
    // The crown wraith's ball: the couples who dance for it, a lord and a lady of the drowned court in half masks, pale
    // until the crown comes by and gold while it is near; and the prints its waltz leaves on the floor, shining where it
    // is about to tread and gold dust where it has. (World.CrownWraith.cs has the rules, WorldView.CrownBall.cs draws them.)
    static partial class CrownWraithArt
    {
        public const int DancerFrames = 4;
        const int DancerWide = 46, DancerTall = 44, DancerUnder = 7;
        public static float DancerPivot => DancerUnder / (float)DancerTall;

        static readonly Rgba[] Drowned = { new Rgba(16, 44, 54), new Rgba(44, 92, 104), new Rgba(92, 150, 158), new Rgba(150, 204, 204), new Rgba(222, 248, 242) };
        static readonly Rgba DrownedInk = new Rgba(8, 24, 32);

        // One of a couple, an arm out to the right for the other's hand. Dash: thrown forward to the right, all that hangs
        // on them streaming behind.
        public static PixelImage Dancer(bool lady, bool lit, int frame, bool dash = false)
        {
            var image = new PixelImage(DancerWide, DancerTall);
            var ramp = lit ? CrownGold : Drowned;
            var ink = lit ? CrownInk : DrownedInk;
            byte solid = (byte)(lit ? 250 : 200);
            const int foot = DancerTall - DancerUnder - 1;
            float cx = dash ? DancerWide / 2f + 3 : DancerWide / 2f, sway = MathF.Sin(frame * MathF.PI / 2), swing = MathF.Cos(frame * MathF.PI / 2);
            // How far to the side a row leans: over its feet when it dances, far ahead of them when it runs.
            float Lean(float up) => dash ? 9f * up / 30 - 4 : sway * 1.6f * (up / 30 - 0.4f);
            void Dot(int x, int y, Rgba c)
            {
                if (image.Inside(x, y)) image[x, y] = c.WithAlpha(solid);
            }
            void Row(float up, float middle, float half, float light, float folds)
            {
                int y = R(foot - up), from = R(middle - half), to = R(middle + half);
                for (int x = from; x <= to; x++)
                {
                    float across = to == from ? 0.5f : (x - from) / (float)(to - from);
                    float fold = folds > 0 ? 0.2f * MathF.Sin((across * folds + frame * 0.25f) * 2 * MathF.PI) : 0;
                    Dot(x, y, Along(ramp, light + 0.3f * (1 - across) + fold));
                }
            }
            void Limb(float x0, float up0, float x1, float up1, float half)
            {
                int steps = Math.Max(2, R(MathF.Abs(x1 - x0) + MathF.Abs(up1 - up0)));
                for (int i = 0; i <= steps; i++)
                {
                    float u = i / (float)steps;
                    int x = R(x0 + (x1 - x0) * u), y = R(foot - up0 - (up1 - up0) * u);
                    for (int k = 0; k < half * 2; k++) Dot(x, y + k, Along(ramp, 0.72f - 0.28f * k));
                }
            }

            // What hangs: a gown like a bell, or a coat's two long tails.
            int hang = lady ? 16 : 17;
            for (int up = 0; up <= hang; up++)
            {
                float down = 1 - up / (float)hang, middle = cx + Lean(up) - (dash ? down * down * 10 : swing * 1.5f * down);
                if (lady)
                {
                    float half = 2.4f + 9.5f * MathF.Pow(down, 0.62f) * (dash ? 0.7f : 1);
                    // Its hem in scallops.
                    if (up == 0)
                    {
                        for (int x = R(middle - half); x <= R(middle + half); x++)
                            if ((x + frame) % 4 != 0) Dot(x, foot, Along(ramp, 0.85f));
                        continue;
                    }
                    Row(up, middle, half, up == 3 ? 0.62f : 0.26f, 3);
                }
                else
                {
                    float half = 3.4f + 2.6f * down, split = down > 0.45f ? (down - 0.45f) * 4.5f : 0;
                    if (split <= 0) Row(up, middle, half, 0.22f, 0);
                    else
                        for (int s = -1; s <= 1; s += 2)
                            Row(up, middle + s * (split + half * 0.45f), half * 0.5f * (1.1f - 0.6f * down), 0.2f, 0);
                }
            }
            // The body, with a sash across the lord's.
            for (int up = hang + 1; up <= 24; up++)
            {
                float high = (up - hang) / (float)(24 - hang), half = lady ? 2.2f + 1.2f * high : 3.4f + 1.9f * high, middle = cx + Lean(up);
                Row(up, middle, half, lady ? 0.42f : 0.3f, 0);
                if (!lady) Dot(R(middle + half - high * half * 2), R(foot - up), Along(ramp, 1));
            }
            // Its arms: one out for the other's hand, one bent low behind.
            float shoulder = cx + Lean(23), reach = lady ? 3 : 5;
            Limb(shoulder + reach - 1, 23, shoulder + 12, dash ? 25 : 22 + sway, 1);
            if (dash) Limb(shoulder - reach + 1, 23, shoulder - 12, 18, 1);
            else
            {
                Limb(shoulder - reach + 1, 23, shoulder - reach - 4, 18, 1);
                Limb(shoulder - reach - 4, 18, shoulder - reach, 15, 1);
            }
            // The head, a half mask over the eyes; her hair up, his collar high and a feather in his hat.
            float hx = cx + Lean(29);
            for (int oy = -3; oy <= 3; oy++) Row(28.5f - oy, hx, MathF.Sqrt(12 - oy * oy), 0.5f, 0);
            if (lady)
                for (int oy = 0; oy < 4; oy++) Row(32 + oy, hx - 1.5f, oy == 3 ? 1 : 2.2f, 0.16f, 0);
            else
            {
                for (int s = -1; s <= 1; s += 2)
                    for (int k = 0; k < 3; k++) Dot(R(hx + s * 3.5f), R(foot - 25 - k), Along(ramp, 0.85f));
                // No crown: there is only the one in the hall.
                for (int h = 0; h < 4; h++) Row(31.5f + h, hx - 0.5f, h == 0 ? 5 : 2.6f - 0.3f * h, 0.14f, 0);
                for (int k = 0; k < 7; k++) Dot(R(hx - 1 - k), R(foot - 33 - 2.6f * MathF.Sin(k * 0.55f)), Along(ramp, 0.95f - 0.05f * k));
            }
            for (int k = -2; k <= 3; k++) Dot(R(hx) + k, R(foot - 28.5f), k == 0 || k == 2 ? lit ? EyeHot : new Rgba(196, 250, 236) : ink);

            var inked = image.Silhouette();
            for (int y = 0; y < DancerTall; y++)
                for (int x = 0; x < DancerWide; x++)
                {
                    if (image[x, y].A != 0) continue;
                    bool near = false;
                    foreach (var (ox, oy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) near |= inked.Inside(x + ox, y + oy) && inked[x + ox, y + oy].A != 0;
                    if (near) image[x, y] = ink.WithAlpha((byte)(lit ? 235 : 170));
                }
            // Under them: a pool of the crown's light with its points round it, or only a faint shadow.
            for (int y = foot - 3; y < DancerTall; y++)
                for (int x = 0; x < DancerWide; x++)
                {
                    if (image[x, y].A != 0) continue;
                    float dx = (x - DancerWide / 2f) / 17, dy = (y - foot) / 5f, d = dx * dx + dy * dy;
                    if (d > 1) continue;
                    image[x, y] = !lit ? DrownedInk.WithAlpha(80) : d > 0.72f ? CrownShine.WithAlpha((byte)((x + frame) % 4 == 0 ? 90 : 230)) : CrownGold[1].WithAlpha(110);
                }
            return image;
        }

        // Whether a point is on a shoe's sole: along it from its middle to its toe and across it, for a sole 12 long.
        public static bool OnSole(float along, float across)
        {
            float front = (along - 1.6f) / 4.4f, wide = across / 2.5f;
            return front * front + wide * wide <= 1 || along >= -6 && along <= -3.6f && Math.Abs(across) <= 1.6f;
        }

        // A print of the waltz: one of Ways directions (0 right, counterclockwise). A long step is both feet, a short one a
        // single foot. Lit, it is where the crown comes next, its points standing round it; trodden, gold dust.
        public const int StepWays = 16;
        const int StepSide = 32;

        public static PixelImage Step(int way, bool brief, bool lit)
        {
            var image = new PixelImage(StepSide, StepSide);
            const float middle = (StepSide - 1) / 2f;
            float turn = way * 2 * MathF.PI / StepWays, c = MathF.Cos(turn), s = MathF.Sin(turn);
            for (int y = 0; y < StepSide; y++)
                for (int x = 0; x < StepSide; x++)
                {
                    float dx = x - middle, dy = middle - y, along = dx * c + dy * s, across = dy * c - dx * s;
                    bool on = brief ? OnSole(along, across) : OnSole(along - 2, across - 3.4f) || OnSole(along + 3, across + 3.4f);
                    if (on)
                    {
                        if (lit) image[x, y] = Along(CrownGold, 0.75f + 0.25f * PixelNoise.Value(x >> 1, y >> 1, 171));
                        else if (PixelNoise.Hash(x, y, 172 + way) % 6 > 0) image[x, y] = CrownGold[PixelNoise.Hash(x, y, 173) % 3 == 0 ? 3 : 2].WithAlpha(190);
                        continue;
                    }
                    float d = MathF.Sqrt(dx * dx + dy * dy);
                    if (!lit)
                    {
                        if (d < 13 && PixelNoise.Hash(x, y, 174 + way) % 23 == 0) image[x, y] = CrownGold[3].WithAlpha(150);
                        continue;
                    }
                    // The crown seen from above: a ring with eight teeth out of it.
                    float ring = brief ? 10 : 12, tooth = MathF.Abs(MathF.IEEERemainder(MathF.Atan2(dy, dx) - turn, MathF.PI / 4)) * d;
                    if (Math.Abs(d - ring) < 0.8f) image[x, y] = CrownShine.WithAlpha(220);
                    else if (d > ring && d < ring + 4 && tooth < (ring + 4 - d) * 0.7f) image[x, y] = CrownGold[3].WithAlpha(230);
                    else if (d < ring) image[x, y] = CrownGold[1].WithAlpha(70);
                }
            return image;
        }
    }
}
