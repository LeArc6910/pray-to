using System;

namespace Game.Client
{
    // The insides of the tide serpent's warnings (Docs/EffectReview/tide_serpent.md, WorldView.TrioReads.cs). The front that
    // tells the time is the shared one and goes the way it always has; what is a blow's own is only laid down where that front
    // has already been, so no mark ever tells a time of its own.
    internal static partial class WarnReadArt
    {
        // Foam, the shine on water, and water too deep to see into.
        static readonly Rgba Foam = new Rgba(222, 248, 240, 255), Shine = new Rgba(120, 214, 214, 255), Abyss = new Rgba(8, 20, 38, 255);
        // Marks besides the shared ones (Draw's 0 to 6): one in its own colour, and ground of its own colour.
        const int Drawn = 7, Ground = 8;

        // The border of a blow that is not the next: broken, whichever way its side lies.
        static bool Dash(float u, float v, float length, float half, float rim, float hole)
        {
            float r = (float)Math.Sqrt(u * u + v * v);
            float way = Round(length, half, rim) || hole > 0 ? (float)Math.Atan2(v, u) * Math.Max(20, r)
                : Math.Abs(Math.Abs(v) - half) < 3 ? u : u < 3 || u > length - 3 ? v : r;
            return Frac(way / 11) < 0.62f;
        }

        // big: it covers so much of the floor that colour over all of it would hide whoever stands there.
        static void PutTrio(byte[] buffer, byte[] top, int at, Rgba[] ramp, int kind, Rgba? own, bool next, bool blink, bool big, int behind, int filled, int x, int y)
        {
            // What the front has long left clears again, so that the next side of it is what is looked at.
            float old = Math.Clamp(behind / (float)Math.Max(60, filled), 0, 1);
            float wash = (next ? blink ? 0.24f : 0.13f : 0.07f) * (big ? 0.7f : 1), hot = (next ? blink ? 0.38f : 0.29f : 0.14f) * (big ? 0.72f : 1) * (1 - 0.45f * old);
            switch (kind)
            {
                case 0: Put(buffer, at, ramp[2], wash); break;
                case 1: Put(buffer, at, ramp[2], hot); break;
                case 2: Put(buffer, at, ramp[1], next ? 0.7f : 0.3f); break;
                case 4: Put(buffer, at, ramp[3], next ? 0.1f : 0.05f); break;
                case 5: Put(buffer, at, own ?? ramp[1], next ? 0.34f : 0.16f); break;
                case 6: Put(buffer, at, own ?? ramp[1], next ? 0.5f : 0.2f); break;
                case Drawn: Put(buffer, at, own ?? Foam, next ? 0.72f : 0.26f); break;
                case Ground: Put(buffer, at, own ?? Abyss, next ? 0.6f : 0.3f); break;
                default:
                    Put(buffer, at, own ?? ramp[0], next ? 0.95f : 0.35f);
                    if (top != null) Put(top, at, own ?? ramp[0], 0.85f);
                    break;
            }
        }

        // A run of smooth heights along a line (0 to 1).
        static float Swells(float along, int seed)
        {
            float at = (float)Math.Floor(along), f = along - at;
            f = f * f * (3 - 2 * f);
            float a = (PixelNoise.Hash((int)at, seed, 401) & 255) / 255f, b = (PixelNoise.Hash((int)at + 1, seed, 401) & 255) / 255f;
            return a + (b - a) * f;
        }

        static int Cell(float a, float b, int salt) => (int)(PixelNoise.Hash((int)Math.Floor(a), (int)Math.Floor(b), salt) & 255);

        static int MarkTrio(HazardField field, WarnFill fill, float p, int i, float wx, float wy, float u, float v, float length, float half, float rim, float hole, float farX, float farY, int plain, out Rgba? own)
        {
            own = null;
            if (plain == 0) return 0;
            if (fill > WarnFill.Cliff) return MarkRock(field, fill, p, wx, wy, u, v, length, half, rim, hole, farX, farY, plain, out own);
            if (fill >= WarnFill.Fangs) return MarkSand(field, fill, p, wx, wy, u, v, rim, hole, farX, farY, plain, out own);
            float r = (float)Math.Sqrt(wx * wx + wy * wy), px = field.Scale;
            switch (fill)
            {
                case WarnFill.Arcs:
                {
                    // Foam turning round the tip, each streak trailing off thin behind its head and bent in as a tail is.
                    float a = (float)Math.Atan2(v, u), lane = (r + 10 * a * a + 4 * a) / 30, n = (float)Math.Floor(lane);
                    float way = Frac(a * 0.55f + (PixelNoise.Hash((int)n, 3, 403) & 255) / 255f - p * 0.5f);
                    float thick = 2.6f * way + px * 0.4f;
                    if (way > 0.3f && Math.Abs(Frac(lane) - 0.5f) * 30 < thick * 0.6f) { own = Foam; return way > 0.72f ? Drawn : 5; }
                    return plain;
                }
                case WarnFill.Crest:
                {
                    // The fronts of a tide, high and low by turns, running the way the water goes (far) and thickest at the first.
                    float side = -farX * field.Sin + farY * field.Cos >= 0 ? 1 : -1, ahead = half - v * side;
                    float along = Math.Abs(farX) + Math.Abs(farY) < 0.01f ? length - u : ahead, over = Math.Abs(farX) + Math.Abs(farY) < 0.01f ? v : u;
                    float high = Swells(over / 34, 5) * 15 + Swells(over / 13, 9) * 5;
                    float gap = 34 + along * 0.12f, back = along - high - p * 26 + 60, at = Frac(back / gap) * gap, n = (float)Math.Floor(back / gap);
                    float first = Math.Clamp(1 - along / 120, 0, 1), thick = 1 + px * 0.5f + 1.4f * first;
                    if (at < thick && Cell(over / 9, n, 405) > 60 - 40 * first) { own = Foam; return first > 0.4f ? Drawn : 6; }
                    // Short foam breaking right behind the crest.
                    if (at < 9 && at > thick + 1 && Cell(over / 3, back / 3, 407) < 26 + 34 * first) { own = Foam; return 5; }
                    return plain;
                }
                case WarnFill.Current:
                {
                    // The way the water goes over it (far): two lines of bubbles to each lane, broken from their tails, and between
                    // them the V a thing leaves in water.
                    const float lane = 92;
                    float side = -farX * field.Sin + farY * field.Cos >= 0 ? 1 : -1, s = half + v * side, dv = Math.Abs(Frac(u / lane) * lane - lane / 2);
                    float run = s - p * 40, w = lane * 0.27f + 2.5f * (float)Math.Sin(s / 15);
                    if (Math.Abs(dv - w) < 1.4f + px * 0.3f && Frac(run / 58) > 0.22f + 0.4f * Swells(run / 29, 11) && Frac(run / 6) < 0.6f) { own = Foam; return Drawn; }
                    float vee = Frac((run + dv * 1.5f) / 46);
                    if (dv < w - 5 && dv > 2 && vee < 0.045f * px + 0.03f) { own = Shine; return 6; }
                    return plain;
                }
                case WarnFill.Jet:
                {
                    // A thin straight core, a quick wave down each side, and drops coming apart where it ends.
                    float dv = Math.Abs(v), end = Math.Clamp((u - length * 0.72f) / (length * 0.28f), 0, 1);
                    if (dv < 1.6f + px * 0.4f && (end < 0.35f || Frac(u / 9) < 0.55f)) { own = Foam; return Drawn; }
                    float wave = half * (0.55f + 0.2f * end) + 3 * (float)Math.Sin(u / 9 - p * 20);
                    if (Math.Abs(dv - wave) < 0.8f + px * 0.3f && Frac((u - p * 60) / 44) < 0.72f) { own = Shine; return 6; }
                    if (end > 0 && Cell(u / 4, v / 4, 409) < 40 * end) { own = Foam; return 6; }
                    // Out of its root the first of it opens up.
                    if (u < 30 && Math.Abs(dv - u * 0.5f) < 1.2f) { own = Foam; return 6; }
                    return plain;
                }
                case WarnFill.Scales:
                {
                    // One body: rows of scales, thinner to its sides, each overlapping the one before it the way it swims.
                    float dv = Math.Abs(v) / Math.Max(1, half), row = (float)Math.Floor(v / 11), cu = Frac((u + ((int)row & 1) * 9) / 18) * 18 - 5, cv = Frac(v / 11) * 11 - 5.5f;
                    float d = (float)Math.Sqrt(cu * cu + cv * cv * 1.5f);
                    if (cu > 0 && Math.Abs(d - 7) < 0.7f + px * 0.25f && dv < 0.82f) { own = Shine; return dv < 0.45f ? 6 : 5; }
                    // Short foam where it bends off into the next length.
                    if (dv > 0.66f && (u < 26 || u > length - 26) && Cell(u / 5, v / 3, 411) < 84) { own = Foam; return 6; }
                    return plain;
                }
                case WarnFill.Spiral:
                {
                    // Arms of foam of unlike lengths, running down into an eye that is dark, and finer the nearer they come to it.
                    float eye = hole > 0 ? hole : rim * 0.2f, sense = farX < 0 ? -1 : 1;
                    if (hole <= 0 && r < eye * (0.85f + 0.3f * p)) return Ground;
                    float a = (float)(Math.Atan2(wy, wx) / (2 * Math.PI)) * sense, turn = a * 5 + 2.1f * (float)Math.Log(Math.Max(1, r / eye)) + p * 1.6f, f = Frac(turn);
                    int arm = ((int)Math.Floor(turn) % 5 + 5) % 5;
                    float to = rim * (0.96f - 0.09f * (arm * 2 % 5)), thick = 0.05f + 0.05f * (1 - r / rim) + 0.6f * px / Math.Max(8, r);
                    if (r < to && f < thick && Frac(r / 13 + arm * 0.37f) < 0.76f) { own = Foam; return r < rim * 0.55f ? Drawn : 6; }
                    if (r < rim * 0.6f && f > 0.5f && f < 0.5f + thick * 0.5f) { own = Abyss; return Ground; }
                    return plain;
                }
                case WarnFill.Knot:
                {
                    // Coils lying round the middle, tighter to it, each a few long arcs. They lie still: which way a warning goes is
                    // for its front alone to tell.
                    float gap = 17, at = Frac(r / gap) * gap, n = (float)Math.Floor(r / gap);
                    float a = (float)(Math.Atan2(wy, wx) / (2 * Math.PI)) + n * 0.21f, near = 1 - r / rim;
                    if (at < 1.2f + 1.6f * near + px * 0.3f && Frac(a * 3 + r / 90) < 0.7f) { own = Foam; return near > 0.4f ? Drawn : 6; }
                    if (r < rim * 0.16f) return Ground;
                    return plain;
                }
                case WarnFill.Bubble:
                {
                    // The filling is the bubble itself blown up: a shine that keeps its place on it as it grows, where depends on
                    // which bubble it is, and small ones going up into it.
                    float skin = Math.Max(4, rim * p), lit = farX, da = (float)Math.Atan2(wy, wx) - lit;
                    da = (float)Math.Abs(Math.IEEERemainder(da, 2 * Math.PI));
                    if (r > skin * 0.66f && r < skin * 0.8f && da < 0.62f * (float)Math.Sqrt(Math.Max(0, 1 - Math.Abs(r / skin - 0.73f) / 0.07f))) { own = Foam; return Drawn; }
                    if (Math.Abs(r - skin * 0.72f) < 1.2f && da > 0.8f && da < 1) { own = Foam; return Drawn; }
                    for (int k = 0; k < 5; k++)
                    {
                        float ka = lit + 1.7f + k * 1.15f, kr = rim * (0.24f + 0.13f * k) * (1 - 0.45f * p), size = 2.5f + (k * 7 % 3);
                        float ex = wx - (float)Math.Cos(ka) * kr, ey = wy - (float)Math.Sin(ka) * kr, e = (float)Math.Sqrt(ex * ex + ey * ey);
                        if (Math.Abs(e - size) < 0.8f) { own = Shine; return Drawn; }
                    }
                    // Just before it goes the skin itself is seen, close in from the rim.
                    if (p > 0.78f && Math.Abs(r - rim * 0.9f) < 1 && Frac((float)Math.Atan2(wy, wx) * 1.9f + lit) < 0.8f) { own = Foam; return 6; }
                    return plain;
                }
                case WarnFill.Deep:
                {
                    // Flat rings over a hole that gets deeper, and ways for the water to run out by.
                    float flat = (float)Math.Sqrt(wx * wx + wy * wy * 2.4f), pit = rim * (0.16f + 0.3f * p);
                    if (flat < pit) return Ground;
                    if (flat < pit + 2.5f) { own = Shine; return Drawn; }
                    float gap = Math.Max(11, rim * 0.24f), at = Frac((flat - pit - p * gap * 2) / gap) * gap, a = (float)Math.Atan2(wy, wx);
                    if (at < 1.4f && Frac(a * 1.1f + (float)Math.Floor((flat - pit - p * gap * 2) / gap) * 0.4f) < 0.66f) { own = Shine; return 6; }
                    if (rim > 40 && r > rim * 0.74f && Math.Abs(Math.IEEERemainder(a, Math.PI / 3)) * r < 5 * (1 - (r - rim * 0.74f) / (rim * 0.26f))) { own = Foam; return 6; }
                    return plain;
                }
                case WarnFill.Sonar:
                {
                    // Its voice: rings out from where it is (far), broken up by bubbles they carry along.
                    float ex = wx - farX, ey = wy - farY, d = (float)Math.Sqrt(ex * ex + ey * ey), gap = 58, ring = (d - p * 74) / gap, at = Frac(ring) * gap, a = (float)Math.Atan2(ey, ex);
                    float n = (float)Math.Floor(ring);
                    if (at < 1.2f + px * 0.5f && Cell(a * d / 8, n, 413) > 70) { own = Shine; return 6; }
                    if (at > 4 && at < 13 && Cell(a * d / 4, at / 4, 415 + (int)n) < 12) { own = Foam; return 6; }
                    return plain;
                }
                case WarnFill.Spill:
                {
                    // Streams out of the tip, weaving, with foam at their heads.
                    float a = (float)Math.Atan2(v, u), lane = a * 7 + 0.35f * (float)Math.Sin(r / 21 + Math.Floor(a * 7) * 2.1f), f = Math.Abs(Frac(lane) - 0.5f), n = (float)Math.Floor(lane);
                    float run = Frac((r - p * 70) / 74 + n * 0.37f);
                    if (f * r / 7 < 0.8f + px * 0.3f + run && run > 0.25f) { own = run > 0.8f ? Foam : Shine; return run > 0.8f ? Drawn : 6; }
                    return plain;
                }
            }
            return plain;
        }

        // The same places lit when the blow comes: only where it has its weight, the rest of it a breath.
        static void StrikeTrio(HazardField field, WarnFill fill, int i, float wx, float wy, float u, float v, float length, float half, float rim, float hole, float farX, float farY, int seed, out float arrives, out float weight)
        {
            float r = (float)Math.Sqrt(wx * wx + wy * wy), dv = Math.Abs(v), across = dv / Math.Max(1, half), along = u / Math.Max(1, length), out_ = r / Math.Max(1, rim);
            if (fill > WarnFill.Cliff)
            {
                StrikeRock(fill, wx, wy, u, v, length, half, rim, hole, farX, farY, out arrives, out weight);
                return;
            }
            if (fill >= WarnFill.Fangs)
            {
                StrikeSand(fill, wx, wy, u, v, rim, hole, farX, farY, out arrives, out weight);
                return;
            }
            switch (fill)
            {
                case WarnFill.Arcs:
                    // Round from one side to the other, all of its weight at the far end of the tail.
                    arrives = 0.5f + (float)Math.Atan2(v, u) / 2.4f;
                    weight = 0.12f + 0.75f * out_ * out_ * out_ * out_;
                    return;
                case WarnFill.Crest:
                {
                    float side = -farX * field.Sin + farY * field.Cos >= 0 ? 1 : -1;
                    bool down = Math.Abs(farX) + Math.Abs(farY) < 0.01f;
                    arrives = down ? along : 0.5f + 0.5f * v * side / Math.Max(1, half);
                    weight = 0.16f + 0.24f * arrives;
                    return;
                }
                case WarnFill.Current:
                    arrives = 0.5f + 0.5f * v * (-farX * field.Sin + farY * field.Cos >= 0 ? 1 : -1) / Math.Max(1, half);
                    weight = 0.14f + 0.16f * across * across;
                    return;
                case WarnFill.Jet:
                    arrives = along;
                    weight = across < 0.2f ? 1 : across > 0.86f ? 0.7f : 0.3f;
                    return;
                case WarnFill.Scales:
                    arrives = along;
                    weight = 0.5f * (1 - 0.7f * across);
                    return;
                case WarnFill.Spiral:
                case WarnFill.Knot:
                    arrives = 1 - out_;
                    weight = 0.16f + 0.5f * (1 - out_);
                    return;
                case WarnFill.Bubble:
                    arrives = 0.5f * out_;
                    weight = 0.1f + 0.5f * out_ * out_ * out_;
                    return;
                case WarnFill.Deep:
                    arrives = out_;
                    weight = 0.62f - 0.4f * out_;
                    return;
                case WarnFill.Sonar:
                {
                    float d = (float)Math.Sqrt((wx - farX) * (wx - farX) + (wy - farY) * (wy - farY));
                    arrives = Math.Min(1, d / 260);
                    weight = 0.14f + (Frac(d / 58) < 0.16f ? 0.26f : 0);
                    return;
                }
                default:
                    arrives = out_;
                    weight = 0.16f + 0.4f * out_ * out_;
                    return;
            }
        }
    }
}
