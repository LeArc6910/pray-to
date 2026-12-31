using System;

namespace Game.Client
{
    // The insides of the shrine samurai's warnings and blows (a blade, petals and lanterns), by the rules of WarnReadArt: what is ahead of the front is
    // the same from the first moment to the front's coming, on the front there is only the front, and what is a blow's own is
    // what it leaves behind it. Each attack has a grain of its own, so that one is told from the other before it lands.
    internal static partial class WarnReadArt
    {
        // What a mark's own picture cannot tell, given just before it is drawn (WorldView.SamuraiFill), in pixels from where the
        // mark begins: where along it the other arm crosses it, or its scabbard is (Across), which side of it is the inner
        // one (Inner: 1 left, -1 right, 0 none), and which way a petal's flower lies (HeartX, HeartY).
        // (Given by WorldView, which is no part of the art previews.)
#pragma warning disable 0649
        internal struct SamuraiGround
        {
            public float Across, HeartX, HeartY;
            public int Inner;
            // The first of its attack's lines.
            public bool First;
        }

        internal static SamuraiGround Samurai;
#pragma warning restore 0649

        static readonly Rgba Blush = new Rgba(255, 176, 206, 255), Moonlit = new Rgba(150, 208, 255, 255), Pistil = new Rgba(255, 220, 96, 255), Ink = new Rgba(34, 26, 40, 255);

        // A mark that is there from the first: bright and over the effects on what lands next, a breath on the others.
        static int Fixed(in Spot s) => s.Next ? 3 : 5;

        // Whether a place is on the outline of a flower of five, each petal nicked at its tip.
        static bool OnFlower(float r, double angle, float rim)
        {
            double petal = angle / (2 * Math.PI) * 5, a = 2 * (petal - Math.Round(petal));
            double edge = rim * (1 - 0.5 * a * a * a * a) * (1 - 0.16 * Math.Max(0, 1 - Math.Abs(a) * 4));
            return Math.Abs(r - edge) < 0.9 || r > rim * 0.24f && r < edge && (1 - Math.Abs(a)) * r * Math.PI / 5 < 0.7;
        }

        // How far inside a petal whose tip lies toward its flower's heart a place is: 0 at its middle, 1 on its outline.
        static float InPetal(in Spot s)
        {
            float far = (float)Math.Sqrt(Samurai.HeartX * Samurai.HeartX + Samurai.HeartY * Samurai.HeartY);
            float cx = far < 1 ? -1 : Samurai.HeartX / far, cy = far < 1 ? 0 : Samurai.HeartY / far, R = s.Rim * 0.86f;
            float along = (s.X * cx + s.Y * cy) / R, off = Math.Abs(-s.X * cy + s.Y * cx) / R;
            if (along > 1) return 9;
            // Round behind and drawn in toward the heart; nicked at the back.
            float wide = (float)Math.Sqrt(Math.Max(0, 1 - along * along)) * (along > 0 ? 1 - 0.72f * along : 1);
            float back = -1 + 0.24f * Math.Max(0, 1 - off * 4);
            return along < back ? 9 : off / Math.Max(0.05f, wide);
        }

        // What a warning's pixel is (the numbers: Draw's kinds).
        static int SamuraiMark(in Spot s, WarnFill fill, out Rgba? own)
        {
            own = null;
            if (s.Come && s.Behind < s.Field.Front) return 2;
            int plain = s.Come ? 1 : 0;
            float edge = s.Half - s.Dv, end = s.Length - s.U;
            double angle = Math.Atan2(s.Y, s.X), turn = angle / (2 * Math.PI);
            switch (fill)
            {
                case WarnFill.SamuraiFan:
                {
                    // The bend of the first blade, opening from the scabbard: there from the first, clear once it is reached.
                    double a = Math.Atan2(s.V, s.U) + 0.5 * s.R * s.R / (s.Rim * s.Rim);
                    double off = Math.Abs(a / 0.32 - Math.Round(a / 0.32)) * 0.32 * s.R;
                    if (s.R > 12 && s.R < s.Rim - 5 && off < 0.7) return s.Come ? 6 : 1;
                    return plain;
                }
                case WarnFill.SamuraiEdge:
                {
                    // Its time on its two long sides, a notch lit as the front goes by; by the scabbard a grain opens as a fan does.
                    if (edge > 2 && edge < 7 && Frac(s.U / 16) < 0.13f) return s.Come ? Fixed(s) : plain;
                    float from = s.U - Samurai.Across, far = (float)Math.Sqrt(from * from + s.V * s.V);
                    if (!s.Come || from < 6 || far > 62) return plain;
                    double a = Math.Atan2(s.V, from) / 0.3;
                    return Math.Abs(a - Math.Round(a)) * 0.3 * far < 0.7 ? 6 : plain;
                }
                case WarnFill.SamuraiPoint:
                {
                    // Where it comes to rest: one long light. Behind the front thin lines drawn together on it.
                    float to = Math.Abs(end - 17) / 14;
                    if (to < 1 && s.Dv < 2.4f * (1 - to) * (1 - to) + 0.5f) return Fixed(s);
                    if (!s.Come) return 0;
                    float close = Math.Max(0.05f, 1 - s.U / s.Length), lane = s.V / close / 5;
                    return Math.Abs(lane - (float)Math.Round(lane)) * 5 * close < 0.55f && s.Dv < s.Half * close + 1 ? 6 : 1;
                }
                case WarnFill.SamuraiRail:
                    // The side of the gap between two of them kept bright; long thin lines with the blade.
                    if (edge > 2 && edge < 4 && Frac(s.U / 24) < 0.6f) return s.Come ? Fixed(s) : 1;
                    return s.Come && Math.Abs(Frac(s.V / 7) - 0.5f) < 0.08f && Frac(s.U / 58 + 0.37f * (float)Math.Floor(s.V / 7)) < 0.7f ? 6 : plain;
                case WarnFill.SamuraiCross:
                {
                    // A pair of heads on both sides pointing to where the two blades meet; the slant grain thins out as it passes there.
                    float from = s.U - Samurai.Across, off = Math.Abs(from);
                    float head = Frac((off - edge) / 26);
                    if (off > 20 && edge > 2 && edge < 8 && (head < 0.06f || head > 0.14f && head < 0.2f)) return Fixed(s);
                    float thick = 0.3f + 1.3f * Math.Min(1, off / 44);
                    return s.Come && off > 9 && Math.Abs(Frac((s.U + s.V) / 11) - 0.5f) * 11 < thick * 0.6f ? 6 : plain;
                }
                case WarnFill.SamuraiFirst:
                case WarnFill.SamuraiSecond:
                case WarnFill.SamuraiThird:
                {
                    // As many petals by the scabbard as cuts are still to come.
                    int petals = WarnFill.SamuraiThird - fill + 1;
                    for (int i = 0; i < petals; i++)
                    {
                        float pu = s.U - 12 - i * 11, pv = s.V;
                        // A petal: round in front, nicked behind.
                        if (pu * pu / 20 + pv * pv / 9 > 1 || pu < -2.5f && Math.Abs(pv) < 0.8f) continue;
                        own = pu > 1.5f ? (Rgba?)null : Blush;
                        return Fixed(s);
                    }
                    return s.Come && s.U > 12 + petals * 11 && Math.Abs(s.Dv - s.Half * 0.45f) < 0.6f && Frac(s.U / 20) < 0.55f ? 6 : plain;
                }
                case WarnFill.SamuraiTurn:
                {
                    // Its own beginning in the middle, and slivers bent the way the blade comes round.
                    if (s.R < 1.6f || s.R > 4 && s.R < 5.4f) return Fixed(s);
                    float lane = s.R / s.Rim;
                    return s.Come && s.R > 14 && Frac((float)turn * 8 + 1.1f * lane) < 8 * 1.3f / (2 * (float)Math.PI * s.R) && Frac(lane * 3 + 0.4f * (float)Math.Floor(turn * 8 + 1.1f * lane)) < 0.7f ? 6 : plain;
                }
                case WarnFill.SamuraiMoon:
                {
                    // Moonlight on its inner side from the first, a halo bent with the arc behind the front; notches only on the arc
                    // that comes next.
                    float inner = s.R - Math.Max(s.Hole, 10);
                    if (inner > 2.5f && inner < 4.2f)
                    {
                        own = Moonlit;
                        return Fixed(s);
                    }
                    if (s.Next && s.Rim - s.R > 2 && s.Rim - s.R < 8 && Math.Abs(Frac((float)turn * 36) - 0.5f) * 2 * Math.PI * s.R / 36 < 0.8) return 3;
                    if (!s.Come || inner < 7 || Frac(s.R / 7) > 0.15f || Frac((float)turn * 9 + 0.39f * (float)Math.Floor(s.R / 7)) > 0.72f) return plain;
                    own = Moonlit;
                    return 5;
                }
                case WarnFill.SamuraiMoonRoad:
                    // New moons lying one behind the other on the road.
                    if (!s.Come || Frac((s.U + 0.9f * s.V * s.V / s.Half) / 19) > 0.1f || edge < 5) return plain;
                    own = Moonlit;
                    return 5;
                case WarnFill.SamuraiWhirl:
                {
                    // One whirl from the middle to the rim, not many slivers.
                    float arm = Frac((float)turn - 2.4f * (float)Math.Sqrt(s.R / s.Rim));
                    return s.Come && s.R > 6 && arm * s.Rim / 2.4f * 2 * Math.Sqrt(s.R / s.Rim) < 1.7f ? 6 : plain;
                }
                case WarnFill.SamuraiWhirlRoad:
                    // Where she comes out of the turn: a point of steel. Her blade's slant after it, all to one hand.
                    if (s.U > 5 && s.U < 17 && s.Dv < (17 - s.U) * 0.35f) return Fixed(s);
                    return s.Come && s.U > 20 && edge > 3 && Frac((s.U + 0.5f * s.V + 0.03f * s.V * s.V) / 21) < 0.08f ? 6 : plain;
                case WarnFill.SamuraiLens:
                {
                    // The light within it thin at both corners, wide between; the side toward the inside of the three kept bright.
                    if (Samurai.Inner != 0 && s.V * Samurai.Inner > 0 && edge > 2 && edge < 4) return Fixed(s);
                    float bow = s.Half * 0.68f * (float)Math.Sin(Math.PI * Math.Min(1, s.U / s.Length));
                    return s.Come && (Math.Abs(s.Dv - bow) < 0.7f || Math.Abs(s.Dv - bow * 0.4f) < 0.5f) ? 6 : plain;
                }
                case WarnFill.SamuraiShut:
                {
                    // Petals drawn in on the scabbard: short strokes, all of them toward the middle.
                    double a = turn * 10, off = Math.Abs(a - Math.Round(a)) / 10 * 2 * Math.PI * s.R;
                    return s.Come && off < 0.4 + 1.6 * Frac(s.R / 15) && Frac(s.R / 15) < 0.6f && s.R > 6 ? 6 : plain;
                }
                case WarnFill.SamuraiPetal:
                {
                    // One petal of the flower, its tip toward the heart.
                    float at = InPetal(s);
                    if (at > 1.2f) return plain;
                    if (at > 0.88f && at <= 1.08f) return s.Come ? 6 : 1;
                    // The stamen's light only in those that burst next.
                    if (s.Next && s.R < 2.2f) return 3;
                    return plain;
                }
                case WarnFill.SamuraiFlower:
                    // The heart of it: five nicked petals about a yellow pistil, which no other circle has.
                    // (Its pollen stands round whoever is on it.)
                    if (s.R < 3.6f || s.R > 14.5f && s.R < 17.5f && Math.Abs(Math.IEEERemainder(angle + Math.PI / 2, 2 * Math.PI / 5)) * s.R < 1.6)
                    {
                        own = Pistil;
                        return Fixed(s);
                    }
                    return OnFlower(s.R, angle - Math.PI / 2, s.Rim * 0.88f) ? s.Come ? 6 : 1 : plain;
                case WarnFill.SamuraiStamen:
                    // A thread with pollen along it.
                    if (!s.Come) return 0;
                    if (s.Dv < 0.7f) return 6;
                    if (Frac(s.U / 26) * 26 > 3.2f || Math.Abs(s.Dv - 4) > 1.6f) return 1;
                    own = Pistil;
                    return 5;
                case WarnFill.SamuraiTwo:
                    // (The two notches at its feet lie over every line that crosses it: WorldView.ShrineSamurai.Signs.cs.)
                    return s.Come && Math.Abs(s.X) > Math.Abs(s.Y) * 1.7f && Frac(s.R / 7) < 0.16f && s.R > 9 ? 6 : plain;
                case WarnFill.SamuraiLoose:
                {
                    // A light on its own beginning; petals close together there and drawn out long toward where it goes.
                    if (s.Next && s.U > 4 && s.U < 8 && edge > 4) return 3;
                    if (!s.Come || s.U < 9) return plain;
                    float way = 11 * (float)Math.Pow(s.U / s.Length, 0.55), row = (float)Math.Floor(s.V / 6);
                    way += 0.41f * row;
                    float lie = (PixelNoise.Hash((int)Math.Floor(way), (int)row, 311) % 5 - 2) * 0.6f;
                    return Frac(way) < 0.62f && Math.Abs(Frac(s.V / 6) * 6 - 3 - lie) < 0.4f + 0.9f * (float)Math.Sin(Math.PI * Frac(way) / 0.62) ? 6 : plain;
                }
                case WarnFill.SamuraiWane:
                {
                    // The waning moon at the end of it, a pair of notches at either end, and slivers that bend toward where the blade turns,
                    // shorter the nearer.
                    float mu = s.U - (s.Length - 17);
                    if (mu * mu + s.V * s.V < 49 && (mu + 3.4f) * (mu + 3.4f) + (s.V - 1.5f) * (s.V - 1.5f) > 42)
                    {
                        own = Moonlit;
                        return s.Next || Samurai.First ? 3 : 5;
                    }
                    float near = Math.Min(s.U, end);
                    if (s.Next && edge > 2 && edge < s.Half * 0.55f && (near > 4 && near < 5.6f || near > 7.5f && near < 9)) return 3;
                    float reach = 3 + s.Half * 0.75f * (1 - s.U / s.Length);
                    return s.Come && s.U > 12 && end > 26 && edge < reach && Frac((s.U - 0.4f * edge - 0.075f * edge * edge) / 13) < 0.1f ? 6 : plain;
                }
                case WarnFill.SamuraiWater:
                {
                    // Notches on the sides of the next; the light behind the front lies in short level strips, as the moon does on water.
                    if (s.Next && !Round(s.Length, s.Half, s.Rim) && edge > 2 && edge < 8 && Frac(s.U / 24) < 0.1f) return 3;
                    float row = (float)Math.Floor(s.Y / 5);
                    if (!s.Come || Frac(s.Y / 5) > 0.24f || Frac(s.X / 23 + 0.37f * row) > 0.5f) return plain;
                    own = Moonlit;
                    return 5;
                }
                case WarnFill.SamuraiBrush:
                {
                    // Edged in thick ink from end to end; behind the front the dry streaks of a brush.
                    if (edge > 2 && edge < 4.4f)
                    {
                        own = Ink;
                        return s.Next ? 3 : 5;
                    }
                    int hair = (int)Math.Floor(s.V / 2);
                    if (!s.Come || PixelNoise.Hash(hair, 0, 53) % 3 != 0 || Frac(s.U / 90 + PixelNoise.Hash(hair, 1, 53) % 90 / 90f) > 0.55f) return plain;
                    own = Ink;
                    return 5;
                }
                case WarnFill.SamuraiBlot:
                {
                    // Ink run out from the middle, no two runs as long.
                    double a = turn * 22;
                    float run = s.Rim * (0.4f + 0.5f * (PixelNoise.Hash((int)Math.Floor(a + 0.5), 3, 59) % 10) / 10f);
                    if (!s.Come || s.R > run || s.R < 5 || Math.Abs(a - Math.Round(a)) / 22 * 2 * Math.PI * s.R > 1.3 * (1 - s.R / run) + 0.3) return plain;
                    own = Ink;
                    return 5;
                }
                case WarnFill.SamuraiWind:
                {
                    // Air going over in waves, never straight as a blade.
                    float lie = s.V + 2.6f * (float)Math.Sin(s.U * 0.085f), row = (float)Math.Floor(lie / 8);
                    return s.Come && Math.Abs(Frac(lie / 8) - 0.5f) < 0.07f && Frac(s.U / 38 + 0.43f * row) < 0.5f ? 6 : plain;
                }
            }
            return plain;
        }

        // When its blow comes to a place (0 to 1) and how much of its light falls there; given as any other's.
        static void SamuraiStrike(in Spot s, WarnFill fill, int seed, ref float arrives, ref float weight)
        {
            float along = s.U / s.Length, across = s.Dv / s.Half, far = s.R / s.Rim;
            double angle = Math.Atan2(s.Y, s.X), turn = angle / (2 * Math.PI);
            switch (fill)
            {
                case WarnFill.SamuraiFan:
                    // Round with the blade; its outermost edge the brightest, so far as it reaches.
                    arrives = 0.5f + 0.5f * (float)(Math.Atan2(s.V, s.U) / 1.4);
                    weight = s.Rim - s.R < 6 ? 1 : 0.1f + 0.35f * far * far;
                    break;
                case WarnFill.SamuraiPoint:
                    // One thread of it, and the light where she stops.
                    arrives = along;
                    weight = s.Dv < 1.3f || Math.Abs(s.Length - s.U - 17) / 14 + s.Dv / 3 < 1 ? 1 : 0.24f * (1 - across);
                    break;
                case WarnFill.SamuraiEdge:
                case WarnFill.SamuraiRail:
                    arrives = along;
                    weight = across > 0.84f ? 0.62f : 0.14f + 0.2f * along;
                    break;
                case WarnFill.SamuraiCross:
                    // From the crossing out: there it is over first.
                    arrives = Math.Min(1, s.Du * 2 / s.Length);
                    weight = 0.16f + 0.3f * (1 - across);
                    break;
                case WarnFill.SamuraiFirst:
                case WarnFill.SamuraiSecond:
                case WarnFill.SamuraiThird:
                    // From the scabbard: a burst there and little farther on.
                    arrives = along;
                    weight = s.U < 26 ? 0.9f - 0.02f * s.U : 0.22f;
                    break;
                case WarnFill.SamuraiTurn:
                case WarnFill.SamuraiWhirl:
                    arrives = Frac((float)turn + 0.5f * far);
                    weight = 0.12f + 0.5f * far * far * far;
                    break;
                case WarnFill.SamuraiMoon:
                {
                    // Its forward edge white, thinner toward both horns.
                    float band = s.Rim - Math.Max(s.Hole, 0), ahead = (s.Rim - s.R) / Math.Max(1, band);
                    arrives = 0.5f + 0.5f * (s.V / s.Half);
                    weight = ahead < 0.2f ? 0.95f - ahead : 0.3f * (1 - ahead);
                    break;
                }
                case WarnFill.SamuraiMoonRoad:
                    arrives = along + 0.2f * across * across;
                    weight = 0.36f * (1 - across * across) + 0.08f;
                    break;
                case WarnFill.SamuraiWhirlRoad:
                    arrives = along;
                    weight = 0.12f + 0.4f * Math.Clamp(0.5f + 0.5f * s.V / s.Half, 0, 1);
                    break;
                case WarnFill.SamuraiLens:
                {
                    float bow = (float)Math.Sin(Math.PI * Math.Clamp(along, 0, 1));
                    arrives = along;
                    weight = across < bow * 0.8f ? 0.42f * (1 - across) + 0.1f : 0.06f;
                    break;
                }
                case WarnFill.SamuraiShut:
                    arrives = 1 - far;
                    weight = 0.5f * (1 - far) + 0.1f;
                    break;
                case WarnFill.SamuraiPetal:
                    arrives = far;
                    weight = far < 0.12f ? 0.95f : 0.16f + 0.2f * (1 - far);
                    break;
                case WarnFill.SamuraiFlower:
                    arrives = far;
                    weight = far < 0.12f || OnFlower(s.R, angle - Math.PI / 2, s.Rim * 0.88f) ? 0.9f : 0.2f;
                    break;
                case WarnFill.SamuraiStamen:
                    arrives = along;
                    weight = 0.5f * (1 - across) * (1 - across) + 0.06f;
                    break;
                case WarnFill.SamuraiTwo:
                    arrives = far;
                    weight = 0.34f * far;
                    break;
                case WarnFill.SamuraiLoose:
                    arrives = along;
                    weight = 0.5f * (1 - along) * (1 - across) + 0.1f;
                    break;
                case WarnFill.SamuraiWane:
                {
                    // A moon's side: one long edge of it full, the other all but dark.
                    float lean = 0.5f + 0.5f * s.V / s.Half;
                    arrives = along;
                    weight = 0.08f + 0.5f * lean * lean * (float)Math.Sin(Math.PI * Math.Clamp(along, 0.05f, 0.95f));
                    break;
                }
                case WarnFill.SamuraiWater:
                    arrives = along;
                    weight = Frac(s.Y / 5) < 0.4f && Frac(s.X / 23 + 0.37f * (float)Math.Floor(s.Y / 5)) < 0.6f ? 0.5f : 0.14f;
                    break;
                case WarnFill.SamuraiBrush:
                    arrives = along;
                    weight = 0.1f + 0.24f * (PixelNoise.Hash((int)Math.Floor(s.V / 2), 0, 53) % 3 == 0 ? 1 : 0.3f);
                    break;
                case WarnFill.SamuraiBlot:
                    arrives = far;
                    weight = 0.3f * (1 - far);
                    break;
                case WarnFill.SamuraiWind:
                    arrives = along;
                    weight = 0.16f + 0.16f * (float)Math.Sin(s.V * 0.7f + 2.6f * Math.Sin(s.U * 0.085f));
                    break;
            }
        }
    }
}
