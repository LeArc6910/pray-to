using System;

namespace Game.Client
{
    // The insides of the plague marshal's warnings and blows, by the rules of WarnReadArt: what is ahead of the front is the same from the
    // first moment to the front's coming, on the front there is only the front, and what is a blow's own is what it leaves behind it
    // (the external review, Docs/EffectReview/plague_marshal.md).
    internal static partial class WarnReadArt
    {
        // Poison spat down the spear's line; the feet and dragged tails of a herd; earth pushed up at a nest's mouth; powder off caps, great
        // near where it is breathed and small far out; the marks of two jaws; tails turning in to one spot; black damp along the joints of
        // boards; the floor lifting under what is below it.
        internal const WarnFill PlagueSpit = WarnFill.Plague + 1, PlagueTrack = WarnFill.Plague + 2, PlagueMound = WarnFill.Plague + 3, PlagueColony = WarnFill.Plague + 4,
            PlagueBite = WarnFill.Plague + 5, PlagueGather = WarnFill.Plague + 6, PlagueStain = WarnFill.Plague + 7, PlagueHeave = WarnFill.Plague + 8;

        static readonly Rgba Venom = new Rgba(206, 236, 84, 255), Damp = new Rgba(16, 12, 10, 255), Soil = new Rgba(196, 132, 78, 255);

        // Where the nearer of a herd's two streams runs, off the middle line, and how wide half of one is (PlagueShapes, in pixels).
        static float StreamAt(in Spot s) => 0.66f * s.Half * (float)Math.Abs(Math.Sin(Math.PI * s.U / (2.1f * s.Half)));

        // Whether anything grows or is heaped up at one cell: in clumps with bare floor between them.
        static bool Clumped(int cx, int cy, int salt) => 0.6f * PixelNoise.Value((cx + 64) / 3, (cy + 64) / 3, salt) + 0.4f * PixelNoise.Value(cx, cy, salt + 1) > 0.52f;

        // What a warning's pixel is (the numbers: Draw's kinds).
        static int PlagueMark(in Spot s, WarnFill fill, out Rgba? own)
        {
            own = null;
            if (s.Come && s.Behind < s.Field.Front) return 2;
            if (!s.Come) return 0;
            switch (fill)
            {
                case PlagueSpit:
                {
                    // Drops with a tail behind them, flung the way the spear goes, and short scratches between.
                    int lane = (int)Math.Floor(s.V / 6);
                    float across = Math.Abs(Frac(s.V / 6) - 0.5f), run = s.U / 30 + lane * 0.37f, at = Frac(run);
                    if (at < 0.3f && PixelNoise.Value((int)Math.Floor(run), lane + 40, 611) < 0.34f && across < 0.06f + 0.22f * at / 0.3f) { own = Venom; return 7; }
                    return across > 0.36f && Frac(s.U / 21 + lane * 0.61f) < 0.24f ? 6 : 1;
                }
                case PlagueTrack:
                {
                    // Tails dragged long down the straight of each stream; round its bends the feet crowd to the outside of them.
                    float half = 0.34f * s.Half, middle = StreamAt(s), off = (s.Dv - middle) / Math.Max(1, half), bend = Math.Min(1, middle / (0.66f * s.Half));
                    float tail = off + 0.16f * (float)Math.Sin(s.U / 9 + (s.V > 0 ? 1 : 3)), strand = Math.Abs(Frac(tail * 1.5f) - 0.5f) * half / 1.5f;
                    int lane = (int)Math.Floor(tail * 1.5f) + (s.V > 0 ? 8 : 0);
                    if (strand < 0.8f && Frac(s.U / 52 + lane * 0.31f) < 0.62f - 0.34f * bend) return 6;
                    int cu = (int)Math.Floor(s.U / 7), cv = (int)Math.Floor(s.V / 6);
                    float fu = s.U - cu * 7 - 1.5f - 3 * PixelNoise.Value(cu, cv, 612), fv = s.V - cv * 6 - 1.2f - 2.5f * PixelNoise.Value(cu, cv, 613);
                    // Three toes and the heel.
                    bool foot = fu >= 0 && fu < 1 && fv >= 0 && fv < 3 || fu >= 1 && fu < 2.2f && fv >= 1 && fv < 2;
                    if (foot && PixelNoise.Value(cu, cv, 614) < 0.2f + 0.45f * bend * Math.Clamp(0.5f + off, 0, 1)) { own = Soil; return 7; }
                    return 1;
                }
                case PlagueMound:
                {
                    // Little heaps of earth, smaller the farther from the mouth they were pushed up out of.
                    int cx = (int)Math.Floor(s.X / 13 + 0.5f * ((int)Math.Floor(s.Y / 10) & 1)), cy = (int)Math.Floor(s.Y / 10);
                    float dx = s.X - (cx - 0.5f * (cy & 1) + 0.5f) * 13 - 7 * (PixelNoise.Value(cx, cy, 615) - 0.5f), dy = s.Y - (cy + 0.25f) * 10 - 3 * PixelNoise.Value(cx, cy, 616);
                    float size = 5.2f - 2.6f * Math.Min(1, s.R / s.Rim), far = (float)Math.Sqrt(dx * dx + 2.4f * dy * dy);
                    size *= 0.7f + 0.6f * PixelNoise.Value(cx, cy, 630);
                    if (dy < -0.5f || far > size || !Clumped(cx, cy, 631)) return 1;
                    if (far > size - 1.3f) { own = Soil; return 7; }
                    own = Damp;
                    return 5;
                }
                case PlagueColony:
                {
                    // Caps from above and the powder off them, each row of it smaller than the last.
                    float out1 = Math.Min(1, s.R / s.Rim), cell = 15;
                    int cy = (int)Math.Floor(s.Y / 11), cx = (int)Math.Floor(s.X / cell + 0.5f * (cy & 1));
                    float dx = s.X - (cx - 0.5f * (cy & 1) + 0.5f) * cell - 8 * (PixelNoise.Value(cx, cy, 617) - 0.5f), dy = s.Y - (cy + 0.4f) * 11 - 4 * (PixelNoise.Value(cx, cy, 618) - 0.5f);
                    float size = 5.6f - 3.6f * out1, far = (float)Math.Sqrt(dx * dx + 1.7f * dy * dy);
                    size *= 0.7f + 0.55f * PixelNoise.Value(cx, cy, 632);
                    bool grows = Clumped(cx, cy, 633);
                    if (grows && far < size && dy > -1) { if (far < size - 1.4f && dy > 0.5f) { own = Damp; return 5; } own = Venom; return 7; }
                    if (grows && Math.Abs(dx) < 0.8f && dy <= -1 && dy > -1 - size * 0.7f) return 6;
                    if (PixelNoise.Hash((int)Math.Floor(s.X / 2), (int)Math.Floor(s.Y / 2), 619) % 31 == 0) { own = Venom; return 7; }
                    return 1;
                }
                case PlagueBite:
                {
                    // Where the upper and the lower row of teeth will lie, bent as jaws are; as they shut the marks brighten from the two
                    // corners of the mouth to its middle.
                    float wide = 0.86f * s.Rim, x = Math.Abs(s.X) / wide;
                    if (x >= 1) return 1;
                    float gum = 0.56f * s.Rim * (float)Math.Sqrt(1 - x * x), into = gum - Math.Abs(s.Y), tooth = (x < 0.24f ? 11 : 7) * (1 - 0.4f * x);
                    float point = 1 - Math.Abs(2 * Frac(s.X / 8 + 0.5f) - 1);
                    bool lit = s.P > 0.84f && x > 1 - (s.P - 0.84f) / 0.14f;
                    if (into > -2 && into <= 0) return lit ? 3 : 6;
                    if (into > 0 && into < tooth * point) { if (!lit) { own = Damp; return 5; } own = Tick; return s.Next ? 3 : 6; }
                    return 1;
                }
                case PlagueGather:
                {
                    // Tails that go round and then turn in, each with its own start.
                    float turn = (float)(Math.Atan2(s.Y, s.X) / (2 * Math.PI)), u = Math.Min(1, s.R / s.Rim);
                    float arm = turn * 9 + 1.7f * u * u;
                    int one = (((int)Math.Floor(arm) % 9) + 9) % 9;
                    float gap = Math.Abs(Frac(arm) - 0.5f) / 9 * 2 * (float)Math.PI * s.R, from = 0.2f + 0.25f * PixelNoise.Value(one, 3, 620);
                    return u > from && gap < 0.5f + 1.3f * (u - from) ? 6 : 1;
                }
                case PlagueStain:
                {
                    // Black along the joints of the boards, thick by the pole and breaking up out along them, soaking into the boards where it
                    // has stood.
                    int board = (int)Math.Floor(s.Y / 11);
                    float at = s.Y - board * 11, out1 = Math.Min(1, s.R / Math.Max(s.Rim, 40)), run = s.X / 26 + board * 0.37f, part = Frac(run), long1 = PixelNoise.Value((int)Math.Floor(run) + 40, board, 621);
                    float soaks = (1 - part / (0.25f + 0.75f * long1)) * (7.5f - 5 * out1) * (0.55f + 0.45f * PixelNoise.Value((int)Math.Floor(s.X / 2), board, 622));
                    if (long1 > 0.2f + 0.35f * out1 && at < soaks) { own = Damp; return 7; }
                    return at < 1 && long1 > 0.5f ? 6 : 1;
                }
                case PlagueHeave:
                {
                    // Flags lifting at their joints, no two alike, and most of them not yet.
                    int cy = (int)Math.Floor(s.Y / 16), cx = (int)Math.Floor(s.X / 32 + 0.5f * (cy & 1));
                    float ax = s.X - (cx - 0.5f * (cy & 1)) * 32, ay = s.Y - cy * 16, up = PixelNoise.Value(cx, cy, 623);
                    if (!Clumped(cx, cy, 634)) return 1;
                    if (ay < 4.5f * up * (1 - Math.Abs(ax / 16 - 1)) + 0.4f) { own = Damp; return 7; }
                    return ax < 1 && ay < 10 * up ? 6 : 1;
                }
                default:
                    return 1;
            }
        }

        // When the blow comes to a place and how much of its light falls there.
        static void PlagueStrike(in Spot s, WarnFill fill, int seed, ref float arrives, ref float weight)
        {
            switch (fill)
            {
                case PlagueSpit:
                    // Hand to point, and only on the line itself.
                    arrives = Math.Clamp(s.U / s.Length, 0, 1);
                    weight = s.Dv < 2.5f ? 0.85f : s.Dv < 6 ? 0.34f : 0.12f;
                    return;
                case PlagueTrack:
                    arrives = Math.Clamp(s.U / s.Length, 0, 1);
                    weight = Math.Abs(s.Dv - StreamAt(s)) > 0.34f * s.Half - 2 ? 0.4f : 0.14f;
                    return;
                case PlagueBite:
                    // Both rows at once from above and below, meeting along the middle.
                    arrives = Math.Clamp(1 - Math.Abs(s.Y) / s.Rim, 0, 1);
                    weight = Math.Abs(s.Y) < 2.5f ? 0.9f : 0.26f;
                    return;
                case PlagueGather:
                    arrives = Math.Clamp(1 - s.R / s.Rim, 0, 1);
                    weight = s.R < s.Rim * 0.25f ? 0.5f : 0.22f;
                    return;
                case PlagueStain:
                case PlagueColony:
                case PlagueMound:
                case PlagueHeave:
                    // Out from where it stands, and in its own pattern more than over all of it.
                    arrives = Math.Clamp(s.R / s.Rim, 0, 1);
                    weight = PixelNoise.Value((int)Math.Floor(s.X / 4), (int)Math.Floor(s.Y / 4), 624 + seed % 7) > 0.6f ? 0.5f : 0.2f;
                    return;
            }
        }
    }
}
