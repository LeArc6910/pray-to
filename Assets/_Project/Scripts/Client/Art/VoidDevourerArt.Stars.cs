using System;
using Game.Core;

namespace Game.Client
{
    // ---- The void devourer's own ways of doing harm (Docs/BossPersonality.md 1): its tail long enough to lie across an
    // isle, the northern lights its fins draw, its spout of stars, the jaws that shut from both ends of the sky, the
    // night where a line of its constellation has gone out, the star that can be stood on, and the scar it leaves: the
    // floor worn through to the stars. Where they are and when is WorldView.VoidDevourer.Stars.cs's. ----
    static partial class VoidDevourerArt
    {
        // ---- Its tail from over the rim ----

        // As GreatTail, but length pixels long; its end hangs back by bend pixels (up in the picture, or down).
        public const int LongTailWide = 164;
        public static PixelImage LongTail(int length, int bend)
        {
            var image = new PixelImage(length, LongTailWide);
            const float tip = 52, fluke = 74;
            float middle = (LongTailWide - 1) / 2f, root = length - fluke;
            for (int x = 0; x < length; x++)
            {
                float along = x / (float)length, line = middle - bend * along * along, stalk = 21 - 14 * MathF.Min(1, x / root);
                for (int y = 0; y < LongTailWide; y++)
                {
                    float off = y - line, aside = MathF.Abs(off), v = aside / tip;
                    bool body = x < root + 18 && aside < stalk;
                    bool wing = v < 1 && x > root + 52 * MathF.Pow(v, 1.4f) && x < root + 47 + 21 * MathF.Sin(MathF.PI * MathF.Min(1, v * 1.15f)) + 6 * v;
                    if (!body && !wing) continue;
                    float light = body ? -off / stalk : -off / tip * 0.7f + 0.15f, grain = Smooth(x / 9f, y / 4f, 671);
                    var c = light > 0.6f ? HideLit.Mix(Rim, 0.35f) : light > 0 ? grain > 0.5f ? HideLit : Hide : grain > 0.62f ? Hide : HideDeep;
                    // Its underside is grooved; the flukes have ribs fanning out.
                    if (body && off > stalk * 0.35f && (int)(off - stalk * 0.35f) % 4 == 0) c = Groove;
                    if (wing && !body && ((int)(MathF.Atan2(aside + 8, x - root + 14) * 22) & 3) == 0) c = RimDim;
                    int star = (x * 73856093 ^ y * 19349663) & 0x7F;
                    if (star == 3) c = Pale;
                    else if (star == 4 || star == 9) c = Glow;
                    image[x, y] = c;
                }
                // A row of lights along its back, as down its sides.
                if (x % 22 == 11 && x < root) Spark(image, x, (int)MathF.Round(line - stalk * 0.25f), 2, x % 44 == 11 ? Pale : Glow);
            }
            var lit = new System.Collections.Generic.List<(int, int, bool)>();
            for (int y = 1; y < LongTailWide - 1; y++)
                for (int x = 1; x < length - 1; x++)
                    if (image.IsSet(x, y) && (!image.IsSet(x, y - 1) || !image.IsSet(x + 1, y) || !image.IsSet(x, y + 1) || !image.IsSet(x - 1, y))) lit.Add((x, y, y < middle - bend * (x / (float)length) * (x / (float)length)));
            foreach (var (x, y, up) in lit) image[x, y] = up || x > root ? RimBright : Rim;
            Outlined(image);
            return image;
        }

        // The stars such a tail drags after it: a slice of a round as TailTrail's, side pixels long; thin lines of white and
        // of the northern lights, nothing filled.
        public static PixelImage LongTrail(int side, bool down)
        {
            var image = new PixelImage(side, side);
            for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                {
                    float dx = x + 0.5f, dy = down ? y + 0.5f : side - y - 0.5f, r = MathF.Sqrt(dx * dx + dy * dy);
                    if (r > side - 2 || r < 60) continue;
                    float a = MathF.Atan2(dy, dx) / (MathF.PI / 2);
                    int line = (int)(r / 3f);
                    float band = PixelNoise.Value(line, 1, 681), left = 1 - a / (0.12f + 0.38f * PixelNoise.Value(line, 2, 681));
                    if (left <= 0) continue;
                    if (r > side - 7) image[x, y] = Pale.WithAlpha((int)(230 * left));
                    else if (band > 0.62f) image[x, y] = (band > 0.9f ? Pale : band > 0.78f ? RimBright : band > 0.7f ? AuroraA : Rim).WithAlpha((int)((40 + 180 * band) * left));
                }
            return image;
        }

        // Rings going out over the void from where something big moves under it, step 0 to 3; flat, seen from over it.
        public const int RippleWide = 128, RippleHigh = 80, RippleSteps = 4;
        public static PixelImage Ripple(int step)
        {
            var image = new PixelImage(RippleWide, RippleHigh);
            for (int y = 0; y < RippleHigh; y++)
                for (int x = 0; x < RippleWide; x++)
                {
                    float dx = (x - RippleWide / 2f + 0.5f) / (RippleWide / 2f), dy = (y - RippleHigh / 2f + 0.5f) / (RippleHigh / 2f), r = MathF.Sqrt(dx * dx + dy * dy), a = MathF.Atan2(dy, dx);
                    for (int ring = 0; ring < 3; ring++)
                    {
                        float at = (step + 1) / (float)RippleSteps * 0.62f + ring * 0.16f - 0.1f;
                        if (at > 0.98f || at < 0.08f || MathF.Abs(r - at) > 0.022f) continue;
                        if (Smooth(a * 3 + 20, ring * 5, 721) < 0.3f + 0.1f * ring) continue;
                        image[x, y] = (ring == 0 ? Pale : ring == 1 ? Glow : Rim).WithAlpha((int)(230 * (1 - 0.6f * at)));
                    }
                }
            return image;
        }

        // ---- Its fins ----

        // The northern lights a fin draws along its lane, a piece laid end to end along +x: curtains of light standing
        // across the lane, brightest along the hem that is farthest from its body.
        public const int AuroraFrames = 6;
        public static PixelImage Aurora(int wide, int frame, bool lit)
        {
            var image = new PixelImage(RiverLength, wide);
            for (int x = 0; x < RiverLength; x++)
            {
                float turn = x * 2 * MathF.PI / RiverLength, run = frame * 2 * MathF.PI / AuroraFrames;
                float hem = 3.5f + 2.2f * MathF.Sin(turn + run) + 1.3f * MathF.Sin(turn * 3 - run);
                float curtain = 0.5f + 0.5f * MathF.Sin(turn * 4 + 1.6f * MathF.Sin(turn + run)), high = (wide - 8) * (0.55f + 0.4f * curtain);
                for (int y = 0; y < wide; y++)
                {
                    float up = y - hem;
                    if (up < 0 || up > high) continue;
                    float share = up / high;
                    // Bright only while the fin goes by.
                    if (up < 1.4f) image[x, y] = lit ? Pale : AuroraA.WithAlpha(170);
                    else if (up < 3.2f) image[x, y] = lit ? AuroraA.Mix(Pale, 0.45f) : Rim.WithAlpha(150);
                    // The rays of the fin that made it, swept back from its body.
                    else if ((x * 2 + y) % 32 < 2 && share < 0.8f) image[x, y] = (lit ? RimBright : RimDim).WithAlpha((int)((lit ? 230 : 130) * (1 - share)));
                    else if ((x + (y >> 3)) % 2 == 0 || curtain > 0.7f)
                        image[x, y] = (share < 0.35f ? AuroraA : share < 0.65f ? AuroraA.Mix(Rim, 0.6f) : Rim).WithAlpha((int)((lit ? 220 : 120) * (1 - share) * (0.45f + 0.55f * curtain)));
                }
            }
            for (int i = 0; i < 5; i++) image[(i * 23 + frame * 11) % RiverLength, 6 + (i * 17) % (wide - 10)] = Pale;
            return image;
        }

        // The fin itself as it goes down the lane, its leading edge to +x: wide pixels across.
        public static PixelImage FinBlade(int wide)
        {
            int length = wide * 3 / 2;
            var image = new PixelImage(length, wide);
            for (int y = 1; y < wide - 1; y++)
            {
                // The root is where the body is (the low side), the tip far out and swept back.
                float v = (wide - 1 - y) / (float)(wide - 1), front = length - 3 - (length * 0.62f) * v * v, chord = length * 0.36f * (1 - v * 0.82f) + 3;
                for (int x = 1; x < length - 1; x++)
                {
                    float into = (front - x) / chord;
                    if (into < 0 || into > 1) continue;
                    var c = into < 0.1f ? RimBright : into < 0.3f ? HideLit : ((int)(v * 40) + x / 7) % 9 == 0 ? RimDim : into < 0.75f ? Hide : HideDeep;
                    int star = (x * 73856093 ^ y * 19349663) & 0x3F;
                    if (star == 3 && into > 0.15f) c = Pale;
                    if (into > 0.86f) c = AuroraA;
                    image[x, y] = c;
                }
            }
            Outlined(image);
            return image;
        }

        // ---- Its spout ----

        // Stars blown up out of its blowhole, falling over to both sides; 0 and 1 as it goes up, 2 and 3 full, 4 and 5
        // coming apart. Its foot is the middle of the picture's lower end.
        public const int SpoutWide = 144, SpoutHigh = 152, SpoutSteps = 6;
        public static PixelImage Spout(int step)
        {
            var image = new PixelImage(SpoutWide, SpoutHigh);
            float middle = (SpoutWide - 1) / 2f, top = step == 0 ? 0.4f : step == 1 ? 0.75f : 1, thin = step < 4 ? 1 : step == 4 ? 0.55f : 0.2f;
            for (int jet = 0; jet < 46; jet++)
            {
                // Each star's own way: up, out, and over.
                float lean = (jet / 45f - 0.5f) * 2, reach = 66 * lean, high = (SpoutHigh - 16) * (1 - 0.35f * lean * lean) * (0.8f + 0.2f * PixelNoise.Value(jet, 1, 731));
                if (PixelNoise.Value(jet, 5, 731) > thin) continue;
                for (int k = 0; k < 130; k++)
                {
                    float t = k / 129f;
                    if (t > top) break;
                    float x = middle + reach * t * t * 0.95f + 4 * lean, up = high * (2.35f * t - 1.35f * t * t);
                    if (step >= 4 && t < (step - 3) * 0.32f) continue;
                    int px = (int)MathF.Round(x), py = SpoutHigh - 3 - (int)MathF.Round(up);
                    bool heavy = MathF.Abs(lean) < 0.35f && t < 0.75f;
                    var c = t > 0.8f ? Rim : MathF.Abs(lean) < 0.25f || (k + jet * 5) % 17 < 5 ? Pale : (jet & 1) == 0 ? RimBright : Glow;
                    for (int w = 0; w < (heavy ? 3 : 2); w++) if (image.Inside(px + w, py)) image[px + w, py] = c.WithAlpha((int)(240 - 130 * t));
                }
            }
            for (int i = 0; i < 18; i++)
            {
                float lean = (PixelNoise.Value(i, 2, 732) - 0.5f) * 2, t = 0.35f + 0.6f * PixelNoise.Value(i, 3, 732 + step);
                if (t > top || PixelNoise.Value(i, 4, 732) > thin + 0.2f) continue;
                int x = (int)(middle + 62 * lean * t), y = SpoutHigh - 6 - (int)((SpoutHigh - 24) * (2.35f * t - 1.35f * t * t) * (1 - 0.3f * lean * lean));
                Spark(image, x, y, 2 + i % 3, i % 4 == 0 ? AuroraA : Pale);
            }
            return image;
        }

        // ---- A line of the sky going out ----

        // Night laid along a line, a piece laid end to end along +x: black with ragged edges closing in on it, the last of its
        // stars drawn out thin.
        public static PixelImage NightBand(int wide, int frame, bool shut)
        {
            var image = new PixelImage(RiverLength, wide);
            float middle = (wide - 1) / 2f;
            for (int x = 0; x < RiverLength; x++)
                for (int y = 0; y < wide; y++)
                {
                    float turn = x * 2 * MathF.PI / RiverLength, run = frame * MathF.PI / 2, side = y < middle ? 1 : -1;
                    float wave = 2.2f * MathF.Sin(turn * 2 + run * side) + 1.6f * MathF.Sin(turn * 5 - run + side);
                    float into = wide / 2f - 4 - MathF.Abs(y - middle) + wave;
                    if (into < 0) continue;
                    if (into < 1.5f) image[x, y] = shut ? Pale : RimBright;
                    else if (into < 3.5f) image[x, y] = Rim.WithAlpha(230);
                    // Thin claws of it reach in toward the line.
                    else if (into < 13 && MathF.Sin(turn * 8 + side * 2 + run) > 0.35f + into * 0.04f) image[x, y] = RimDim.WithAlpha(230);
                    else image[x, y] = (into > wide * 0.3f ? Edge : HideDeep).WithAlpha(shut ? 235 : 175);
                }
            for (int i = 0; i < 6; i++)
            {
                int x = (int)(PixelNoise.Value(i, 7, 741) * RiverLength), y = 5 + (int)((wide - 10) * ((i * 0.618034f) % 1));
                if ((i + frame) % 4 == 0) continue;
                image[x, y] = i % 2 == 0 ? Pale : Glow;
            }
            return image;
        }

        // A piece of its gullet from inside, what is left open between its shut jaws, laid end to end along +x: grooved
        // walls either side, and folds of it running on to +x (frame 0 to 3) to swallow what stands there.
        public static PixelImage Gullet(int wide, int frame, bool shut)
        {
            var image = new PixelImage(RiverLength, wide);
            float middle = (wide - 1) / 2f;
            for (int y = 0; y < wide; y++)
                for (int x = 0; x < RiverLength; x++)
                {
                    float off = MathF.Abs(y - middle) / middle, fold = ((x + 26 * off * off - frame * 8) % 32 + 64) % 32;
                    if (off > 0.97f) image[x, y] = MawLit.WithAlpha(230);
                    else if (off > 0.72f && ((int)(MathF.Abs(y - middle)) & 3) == 0) image[x, y] = (shut ? Pleat : PleatDeep).WithAlpha(210);
                    else if (fold < 2) image[x, y] = (shut ? Pale : off < 0.6f ? RimBright : Rim).WithAlpha(shut ? 240 : 200);
                    else if (fold < 6) image[x, y] = MawMid.WithAlpha(210);
                    else image[x, y] = (fold < 18 ? MawDeep.Mix(MawMid, 0.35f) : MawDeep).WithAlpha(shut ? 235 : 190);
                }
            return image;
        }

        // ---- Its jaws from both ends of the sky ----

        // A piece of one of its jaws, laid end to end along +x, its teeth pointing down: grooved hide, the light of its lip,
        // the gum and three great teeth.
        public const int JawLength = 96, JawHigh = 150, JawTeeth = 58;
        public static PixelImage Jaw()
        {
            var image = new PixelImage(JawLength, JawHigh);
            int gum = JawHigh - JawTeeth;
            for (int x = 0; x < JawLength; x++)
            {
                float turn = x * 2 * MathF.PI / JawLength;
                // One tooth to every 32 pixels, the gum drawn up between them.
                float tooth = x % 32 - 15.5f, lip = gum - 17 + 2.5f * MathF.Sin(turn * 2), foot = gum + 5 * MathF.Cos(tooth / 16f * MathF.PI);
                for (int y = 0; y < JawHigh; y++)
                {
                    if (y < lip)
                    {
                        // The hide, with grooves running along with the jaw, dark up at its far end.
                        float down = y / lip, groove = MathF.Sin(y * 0.52f + 1.2f * MathF.Sin(turn));
                        var c = groove > 0.8f ? Groove : groove < -0.75f ? HideLit : down < 0.35f ? HideDeep : Hide;
                        int star = (x * 73856093 ^ y * 19349663) & 0xFF;
                        if (star == 7) c = Pale;
                        else if (star == 9 || star == 11) c = Glow;
                        image[x, y] = down < 0.22f && ((x + y) & 1) == 0 && y < 14 ? c.WithAlpha(140) : c;
                    }
                    else if (y < lip + 2) image[x, y] = RimBright;
                    else if (y < lip + 4) image[x, y] = Rim;
                    else if (y < foot) image[x, y] = y > foot - 2 ? RimDim : (y - lip) < 9 ? HideDeep : MathF.Sin(turn * 9) > 0.6f ? SeaLit : SeaMid;
                    else
                    {
                        float along = (y - gum) / (float)JawTeeth, half = 13.5f * MathF.Pow(MathF.Max(0, 1 - along), 0.7f), off = tooth + 2 * MathF.Sin(along * 2.4f);
                        if (along < 0 || MathF.Abs(off) > half) continue;
                        float share = off / Math.Max(1, half);
                        image[x, y] = along < 0.05f ? IvoryDark : MathF.Abs(off) > half - 1.2f ? Edge : share < -0.4f ? Pale : share < 0.25f ? Ivory : share < 0.65f ? IvoryDim : IvoryDark;
                        if (along > 0.08f && along < 0.45f && (int)MathF.Round(off) == 2) image[x, y] = IvoryDim;
                    }
                }
            }
            return image;
        }

        // ---- A star to stand on ----

        // A star it spat out, lying in a hole: a plate of light with a star in it. sinks 0 whole, 1 and 2 going down.
        public const int FootingSide = 62;
        public static PixelImage Footing(int sinks, int frame)
        {
            var image = new PixelImage(FootingSide, FootingSide);
            float middle = (FootingSide - 1) / 2f, full = middle - 2 - sinks * 4;
            for (int y = 0; y < FootingSide; y++)
                for (int x = 0; x < FootingSide; x++)
                {
                    float dx = x - middle, dy = y - middle, r = MathF.Sqrt(dx * dx + dy * dy), a = MathF.Atan2(dy, dx);
                    // Eight blunt points.
                    float rim = full * (0.9f + 0.1f * MathF.Abs(MathF.Cos(a * 4)));
                    if (r > rim) continue;
                    float ax = MathF.Abs(dx) / (full * 0.86f), ay = MathF.Abs(dy) / (full * 0.86f), into = MathF.Pow(ax, 0.6f) + MathF.Pow(ay, 0.6f);
                    int facet = (int)MathF.Floor((a + MathF.PI) / (MathF.PI / 4));
                    var c = r > rim - 1.5f ? Edge : r > rim - 3.5f ? dy < 0 ? Pale : Glow
                        : into < 0.9f ? Pale : into < 1.02f ? Glow
                        : (facet & 1) == 0 ? Rim.Mix(RimBright, 0.35f) : Rim;
                    if (into >= 1.02f && r < rim - 3.5f && ((int)(r - frame * 2) % 11 + 11) % 11 == 0) c = RimBright;
                    // Going down, the void comes over it.
                    if (sinks > 0)
                    {
                        c = c.Mix(SeaMid, 0.25f * sinks);
                        if (Smooth(x / 4f + frame, y / 4f, 751) < 0.22f * sinks) c = SeaDeep;
                    }
                    image[x, y] = c;
                }
            return image;
        }

        // ---- What its blows leave on the floor ----

        // The floor worn through in patches with the stars showing in them, a pale line round each. It is thin and broken
        // where a hole is whole and has teeth marks: only those can be fallen into.
        public static void StarScar(HazardField field, int seed, byte[] buffer, bool flip)
        {
            int w = field.Width, h = field.Height;
            Array.Clear(buffer, 0, w * h * 4);
            for (int y = 0; y < h; y++)
            {
                int row = (flip ? h - 1 - y : y) * w * 4;
                for (int x = 0; x < w; x++)
                {
                    int depth = field.Depth[y * w + x];
                    if (depth < 3) continue;
                    float worn = Smooth(x / 9f + 40, y / 7f + 40, seed) * 0.7f + Smooth(x / 3.5f, y / 3.5f, seed + 5) * 0.3f + (depth < 8 ? 0.05f * (8 - depth) : 0) - 0.60f;
                    if (worn < 0) continue;
                    var c = worn < 0.03f ? Rim : worn < 0.055f ? Edge : worn < 0.12f ? SeaMid : SeaDeep;
                    int star = (int)(PixelNoise.Hash(x, y, seed + 9) & 0x3F);
                    if (worn > 0.06f && star == 5) c = Pale;
                    else if (worn > 0.06f && star == 6) c = Glow;
                    int at = row + x * 4;
                    buffer[at] = c.R;
                    buffer[at + 1] = c.G;
                    buffer[at + 2] = c.B;
                    buffer[at + 3] = (byte)(worn < 0.03f ? 150 : 215);
                }
            }
        }
    }
}
