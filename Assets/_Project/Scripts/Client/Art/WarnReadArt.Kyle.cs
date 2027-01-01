using System;

namespace Game.Client
{
    // The insides of the hero Kyle's warnings and blows, by the rules of WarnReadArt: what is ahead of the front is the same from the
    // first moment to the front's coming, on the front there is only the front, and what is a blow's own is what it leaves behind it
    // (the external review, Docs/EffectReview/hero_kyle.md). His own cuts are bare floor within an edge; each echo has the matter of
    // the boss it is of (arrows, petals, the hammer's iron, melt, sand of the glass), and the two finishers their own.
    internal static partial class WarnReadArt
    {
        public const WarnFill KyleFlash = WarnFill.Kyle + 1, KyleArrows = WarnFill.Kyle + 2, KyleFeather = WarnFill.Kyle + 3, KylePetals = WarnFill.Kyle + 4, KyleIron = WarnFill.Kyle + 5,
            KyleRays = WarnFill.Kyle + 6, KyleMelt = WarnFill.Kyle + 7, KyleSand = WarnFill.Kyle + 8, KyleStar = WarnFill.Kyle + 9, KyleAim = WarnFill.Kyle + 10, KyleSlabs = WarnFill.Kyle + 11,
            KyleEight = WarnFill.Kyle + 12, KyleJaw = WarnFill.Kyle + 13, KyleQuill = WarnFill.Kyle + 14, KyleTwin = WarnFill.Kyle + 15, KyleRoad = WarnFill.Kyle + 16;

        static readonly Rgba KyleSilver = new Rgba(236, 242, 255, 255), KyleGold = new Rgba(255, 220, 128, 255), KylePink = new Rgba(255, 176, 206, 255), KyleLilac = new Rgba(208, 168, 255, 255),
            KyleSoot = new Rgba(30, 12, 18, 255), KyleGrit = new Rgba(196, 190, 196, 255), KyleGap = new Rgba(24, 14, 20, 255), KyleBlood = new Rgba(232, 92, 96, 255);

        // Where a vein of melt runs across a band, so far along it: round a rock, in two, and together again behind it.
        static float KyleVein(float u, int seed, out float apart)
        {
            float round = u / 46f + seed * 0.37f, part = Frac(round);
            apart = part is > 0.25f and < 0.8f ? (float)Math.Sin((part - 0.25f) / 0.55f * Math.PI) : 0;
            return (float)(Math.Sin(u * 0.045 + seed) + 0.5 * Math.Sin(u * 0.11 + 2 * seed));
        }

        // The edge of a slab of the castle's floor: how far a place is from it, and which slab.
        static float KyleSlab(float x, float y, out int slab)
        {
            int row = (int)Math.Floor(y / 22);
            float across = x + (row & 1) * 17;
            int column = (int)Math.Floor(across / 34);
            slab = (int)(PixelNoise.Hash(column, row, 83) & 0xFF);
            float fx = Frac(across / 34) * 34, fy = Frac(y / 22) * 22;
            return Math.Min(Math.Min(fx, 34 - fx), Math.Min(fy, 22 - fy));
        }

        // What a warning's pixel is (the numbers: Draw's kinds).
        static int KyleMark(in Spot s, WarnFill fill, out Rgba? own)
        {
            own = null;
            if (s.Come && s.Behind < s.Field.Front) return 2;
            int plain = s.Come ? 1 : 0;
            bool round = Round(s.Length, s.Half, s.Rim);
            float gone = s.Behind / 255f * (round ? s.Rim : s.Length), left = s.Length - s.U;
            switch (fill)
            {
                case KyleFlash:
                {
                    // Lines of speed, long where the sword is drawn back and closing on it.
                    if (s.Come)
                    {
                        float fan = s.V * (1 + 0.5f * s.U / s.Length);
                        int lane = (int)Math.Floor(fan / 7);
                        float from = s.Length * 0.5f * PixelNoise.Value(lane, 2, 84), dash = s.Length * (0.12f + 0.24f * PixelNoise.Value(lane, 3, 84));
                        if (Math.Abs(Frac(fan / 7) * 7 - 3.5f) < 0.6f && s.U > from && s.U < from + dash) return 6;
                        return gone < 34 ? 1 : 0;
                    }
                    return 0;
                }
                case KyleArrows:
                {
                    // A rank of arrows: the heads at the far end of the row whose turn it is, and behind the front their tails, no two as long.
                    LaneOf(s.V, s.Half, Lanes(s.Half, 11, 3, 9), out float off);
                    int lane = (int)((s.V + s.Half) / 11);
                    if (Head(-(left - 4), off, 9, 4f) is int tip && tip > 0) { own = s.Next ? Flame : Coal; return s.Next ? 3 : 5; }
                    float deep = 18 + 30 * PixelNoise.Value(lane, (int)(s.U / 52), 85), part = Frac(s.U / 52 + lane * 0.43f) * 52;
                    if (s.Come && Math.Abs(off) < 0.8f && part < deep) { own = Coal; return 6; }
                    if (s.Come && part < 6 && Math.Abs(Math.Abs(off) - (6 - part) * 0.45f) < 0.7f) { own = Flame; return 7; }
                    return s.Come && gone < 26 ? 1 : 0;
                }
                case KyleFeather:
                {
                    // The arrows' feathers carried round by the cut, smouldering.
                    if (!s.Come) return 0;
                    float around = (float)Math.Atan2(s.Y, s.X) * s.R / 19, out_ = s.R / 21 + 0.5f * ((int)Math.Floor(around) & 1);
                    if (PixelNoise.Hash((int)Math.Floor(around), (int)Math.Floor(out_), 86) % 3 == 0)
                    {
                        float a = Frac(around) * 19 - 9.5f, o = Frac(out_) * 21 - 10.5f;
                        if (Math.Abs(o) < 0.7f && Math.Abs(a) < 7) { own = Coal; return 7; }
                        if (a < -1 && a > -7 && Math.Abs(Math.Abs(o) - 0.5f * (-1 - a)) < 0.6f) { own = Flame; return 7; }
                    }
                    return plain;
                }
                case KylePetals:
                {
                    if (!s.Come) return 0;
                    int cx = (int)Math.Floor(s.X / 17), cy = (int)Math.Floor(s.Y / 13);
                    if (PixelNoise.Hash(cx, cy, 87) % 5 == 0)
                    {
                        float dx = s.X - cx * 17 - 8, dy = s.Y - cy * 13 - 6;
                        if (dx * dx / 9 + (dy - 0.4f * dx) * (dy - 0.4f * dx) / 2.5f < 1) { own = KylePink; return 7; }
                    }
                    return plain;
                }
                case KyleIron:
                    // The hammer's head pressed into the middle of its own mark: a square within a square.
                    if (Math.Max(Math.Abs(s.X), Math.Abs(s.Y)) is float square && square < 15 && (square > 12.5f || square is > 6 and < 7.2f)) { own = KyleGrit; return s.Come ? 3 : 5; }
                    return plain;
                case KyleRays:
                {
                    // A crack driven out from under the hammer: widest by it and closing, its start lit.
                    float open = 5.5f * (1 - s.U / s.Length) + 0.6f, bend = 2.2f * (float)Math.Sin(s.U * 0.14) * Math.Min(1, s.U / 20), d = Math.Abs(s.V - bend);
                    if (s.U < 24 && d < open + 1.5f && d > open - 0.3f) { own = KyleGrit; return s.Next ? 3 : 5; }
                    if (d < open) { own = KyleGap; return s.Come ? 7 : 5; }
                    return s.Come && gone < 26 ? 1 : 0;
                }
                case KyleMelt:
                {
                    // Rock with the melt between it: a vein that is stopped by a stone, parts, and closes again.
                    float at = s.Half * 0.28f * KyleVein(s.U, 3, out float apart), rock = s.Half * 0.42f * apart, d = Math.Min(Math.Abs(s.V - at - rock), Math.Abs(s.V - at + rock));
                    float ends = Math.Min(1, Math.Min(s.U, left) / 20);
                    if (d < 1.1f * ends) { own = s.Come ? Flame : Coal; return s.Come && s.Next ? 3 : 5; }
                    if (d < 2.6f * ends) { own = KyleGap; return s.Come ? 7 : 5; }
                    // Cracks that come to the vein from the sides.
                    float rib = Frac(s.U / 31f) * 31 - 15 + 0.5f * s.Dv;
                    if (Math.Abs(rib) < 0.8f && s.Dv < s.Half * (0.5f + 0.4f * PixelNoise.Value((int)(s.U / 31), s.V > 0 ? 1 : 2, 88))) { own = KyleGap; return s.Come ? 7 : 5; }
                    return s.Come && gone < 24 ? 1 : 0;
                }
                case KyleSand:
                {
                    // The bar of time keeps its front; what it has passed runs out as grains, fewer the longer ago.
                    if (!s.Come) return 0;
                    float thick = 0.5f - 0.44f * Math.Min(1, gone / (s.Length * 0.6f));
                    if (PixelNoise.Value((int)s.X >> 1, ((int)s.Y >> 1) + (int)(s.P * 18), 89) < thick * 0.55f) { own = KyleLilac; return 7; }
                    return gone < 10 ? 1 : 0;
                }
                case KyleStar:
                {
                    // The glass's star at the middle, over anything that passes.
                    float ax = Math.Abs(s.X), ay = Math.Abs(s.Y);
                    if (Math.Min(ax, ay) < 1 && Math.Max(ax, ay) < 9 || ax + ay < 4) { own = KyleSilver; return 3; }
                    if (s.Come && PixelNoise.Value((int)s.X >> 1, (int)s.Y >> 1, 90) < 0.1f) { own = KyleLilac; return 7; }
                    return plain;
                }
                case KyleAim:
                {
                    // Where he has read you to be: two short strokes under your feet that the cross will be cut through.
                    if (Math.Abs(Math.Abs(s.X) - 8) < 1.2f && Math.Abs(s.Y + 0.35f * s.X) < 5) { own = KyleSilver; return 3; }
                    return plain;
                }
                case KyleSlabs:
                {
                    // The castle's slabs stirring between the two bounds of a round one: some of their edges up, and dark under them.
                    float edge = KyleSlab(s.X, s.Y, out int slab);
                    if (edge < 0.8f && slab % 4 == 0) { own = KyleGap; return s.Come ? 7 : 5; }
                    return s.Come && gone < 30 ? 1 : 0;
                }
                case KyleEight:
                    // One way of the eight: a hair down its middle to count it by, and the floor clear beside it.
                    if (s.Dv < 1 && Frac(s.U / 16f) < 0.6f) { own = s.Next ? KyleSilver : KyleBlood; return s.Next ? 3 : 5; }
                    return s.Come && gone < 24 ? 1 : 0;
                case KyleJaw:
                    // The two halves of the field: nothing within but by the front.
                    return s.Come && gone < 40 ? 1 : 0;
                case KyleQuill:
                {
                    // A point set on each axis, its way plain and the gap between two left empty.
                    if (Head(-(left - 6), s.V, 13, 4.5f) is int point && point > 0) { own = KyleSilver; return s.Next || point == 1 ? 3 : 5; }
                    if (s.Dv < 0.8f && s.U > 20) { own = KyleSilver; return s.Next && s.Come ? 3 : 5; }
                    return s.Come && gone < 20 ? 1 : 0;
                }
                case KyleTwin:
                {
                    // His shade's: the start of it lit, and smoke lying behind the front.
                    if (s.U < 16 && Math.Abs(s.Dv - s.Half * 0.55f) < 1.1f) { own = KyleBlood; return s.Next ? 3 : 5; }
                    if (s.Come && Fog(s.X * 1.3f, s.Y * 1.3f, -0.1f)) { own = KyleSoot; return 7; }
                    return s.Come && gone < 24 ? 1 : 0;
                }
                case KyleRoad:
                    // The draw's road, laid while the light runs up his blade: a hair down the middle from his hand.
                    if (s.Dv < 0.8f && s.Come) { own = KyleGold; return 7; }
                    return plain;
            }
            return plain;
        }

        // When the blow comes to a place and how much of its light falls there. The light is in the edge that cuts: the far rim of a
        // wide cut, a line down a straight one that thins to its point; the floor it has passed over is clear at once.
        static void KyleStrike(in Spot s, WarnFill fill, int seed, ref float arrives, ref float weight)
        {
            bool round = Round(s.Length, s.Half, s.Rim);
            float side = Side(s.U, s.Dv, s.R, s.Length, s.Half, s.Rim, s.Hole);
            bool band = s.Field.Form == HazardForm.Band;
            float u = Math.Clamp(s.U / s.Length, 0, 1);
            if (!band && !round)
            {
                // A cone: swept from one side to the other, the light only in its last rim.
                float rim = s.Rim - s.R;
                arrives = 0.55f * Math.Clamp((s.Half + s.V) / (2 * s.Half), 0, 1);
                weight = rim < 5 ? 0.6f : rim < 12 ? 0.3f : rim < 20 ? 0.1f : side < 2 ? 0.2f : 0;
                return;
            }
            switch (fill)
            {
                case KyleArrows:
                    // It comes down on the far end, and what stands on the floor behind it is ankle high and in tufts.
                    arrives = 0.3f * (1 - u);
                    weight = side < 2.5f ? 0.4f : PixelNoise.Value((int)s.U >> 3, (int)s.V >> 2, seed) > 0.74f ? 0.34f : 0.02f;
                    return;
                case KyleMelt:
                {
                    float at = s.Half * 0.28f * KyleVein(s.U, 3, out float apart), rock = s.Half * 0.42f * apart, d = Math.Min(Math.Abs(s.V - at - rock), Math.Abs(s.V - at + rock));
                    arrives = 0.8f * u;
                    weight = d < 1.3f ? 0.6f : d < 3.2f ? 0.3f : side < 2.5f ? 0.34f : 0.03f;
                    return;
                }
                case KyleRays:
                    arrives = 0.7f * u;
                    weight = s.Dv < 4.5f * (1 - u) + 0.8f ? 0.56f - 0.3f * u : side < 2 ? 0.3f : 0.02f;
                    return;
                case KyleSand:
                    arrives = 0.7f * u;
                    weight = s.Dv < 1.2f ? 0.64f : side < 2 ? 0.34f : PixelNoise.Value((int)s.X >> 1, (int)s.Y >> 1, seed) > 0.9f ? 0.25f : 0.02f;
                    return;
            }
            if (band)
            {
                // Silver, narrowing to the point it ended in.
                float core = Math.Min(s.Half * 0.16f, 5) * (1 - 0.8f * u) + 0.6f;
                arrives = 0.6f * u;
                weight = s.Dv < core ? 0.5f : s.Dv < core + 3 ? 0.18f : side < 2 ? 0.36f : 0;
                return;
            }
            arrives = 0.5f * s.R / s.Rim;
            weight = side < 3 ? 0.58f : side < 7 ? 0.24f : 0.02f;
            if (fill == KyleIron) weight = side < 3 ? 0.58f : Math.Abs(Frac(s.R / 26) - 0.5f) < 0.07f ? 0.3f : 0.04f;
        }
    }
}
