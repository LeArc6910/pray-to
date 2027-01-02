using System;

namespace Game.Client
{
    // The insides of the kingdom colossus's warnings and blows, by the rules of WarnReadArt: what is ahead of the front is the same from the
    // first moment to the front's coming, on the front there is only the front, and what is a blow's own is what it leaves behind it
    // (the external review, Docs/EffectReview/royal_colossus.md). All of it is clockwork: strokes, teeth and joints of a dial.
    internal static partial class WarnReadArt
    {
        // The bell heard round its feet; a way it tolls; the floor of noon between its numbers; the two hands meeting; the
        // fist; a way the floor splits from it; a wheel; the pendulum's road; a hand thrown through the middle.
        internal const WarnFill ColossusBell = WarnFill.Colossus + 1, ColossusToll = WarnFill.Colossus + 2, ColossusNoon = WarnFill.Colossus + 3, ColossusMeet = WarnFill.Colossus + 4,
            ColossusFist = WarnFill.Colossus + 5, ColossusSplit = WarnFill.Colossus + 6, ColossusWheel = WarnFill.Colossus + 7, ColossusRoad = WarnFill.Colossus + 8, ColossusThrown = WarnFill.Colossus + 9;

        static readonly Rgba ClockGilt = new Rgba(255, 226, 150), ClockRed = new Rgba(255, 120, 74), ClockShade = new Rgba(26, 14, 20), ClockFrost = new Rgba(150, 220, 250);

        // How far round a place is, in turns (0 to 1); how far the numbers of the hall stand from its middle, in pixels.
        static float Round(in Spot s) => (float)(Math.Atan2(s.Y, s.X) / (2 * Math.PI)) + 0.5f;
        const float ClockNumbers = 128;

        // A split of hard metal from the middle out: straight, and bent at each joint; lanes of them to a whole turn.
        static bool MetalSplit(in Spot s, int lanes, int salt)
        {
            float turn = Round(s) * lanes;
            int lane = (int)turn, joint = (int)(s.R / 22);
            if (PixelNoise.Hash(lane, 5, salt) % 3 == 0 && s.R > s.Rim * 0.6f) return false;
            float bent = (PixelNoise.Hash(lane, joint, salt) % 7 - 3) * 0.07f;
            return s.R > 10 && Math.Abs(turn - lane - 0.5f - bent) / lanes * 2 * (float)Math.PI * s.R < 1.1f + 1.4f * (1 - s.R / s.Rim);
        }

        // The seams of the plates the hall is laid of, as they glow at noon: between two numbers, and inside and outside them.
        static bool NoonSeam(in Spot s, float wide = 1.2f)
        {
            float turn = Round(s) * 24, off = Math.Abs(turn - (float)Math.Round(turn)) / 24 * 2 * (float)Math.PI * s.R;
            bool odd = ((int)Math.Round(turn) & 1) == 1;
            return odd && s.R > 40 && off < wide || Math.Abs(s.R - ClockNumbers + 26) < wide || Math.Abs(s.R - ClockNumbers - 26) < wide;
        }

        // The teeth on a wheel's rim, in step with its pitch whatever its size.
        static bool Tooth(in Spot s)
        {
            int teeth = Math.Max(10, (int)(s.Rim / 3.2f));
            return Frac(Round(s) * teeth) < 0.5f;
        }

        // What a warning's pixel is (the numbers: Draw's kinds).
        static int ColossusMark(in Spot s, WarnFill fill, out Rgba? own)
        {
            own = null;
            int deep = s.Field.Depth[s.I], bright = s.Next ? 3 : 5;
            // Held by stopped time: no red of it, only short frozen strokes round its rim; whole and red once it is let go.
            if (fill == ColossusWheel && s.P <= 0 && !s.Next)
            {
                own = ClockFrost;
                return deep < 7 && Frac(Round(s) * 24) < 0.16f ? 5 : 4;
            }
            if (s.Come && s.Behind < s.Field.Front) return 2;
            int plain = s.Come ? 1 : 0;
            // Two or three of the bell's lie on one floor at once: only the one that tolls next is filled, the others keep
            // their border and their broken strokes.
            if (s.Come && !s.Next && deep > 9 && (fill == ColossusBell || fill == ColossusToll)) plain = 4;
            switch (fill)
            {
                case ColossusBell:
                    // The sound of it: thin broken rings, one in another.
                    return s.Come && Frac(s.R / 20) < 0.09f && Frac(Round(s) * 24 + (int)(s.R / 20) * 0.5f) < 0.6f ? 6 : plain;
                case ColossusToll:
                    // Short strokes across the way it tolls, trembling as the bell does, closer together at the number.
                    if (Math.Abs(s.R - ClockNumbers) < 1.6f && deep < 16) { own = ClockGilt; return bright; }
                    return s.Come && Frac(s.R / 18) < 0.12f && Frac(Round(s) * 36 + (int)(s.R / 18) * 0.37f) < 0.42f ? 6 : plain;
                case ColossusNoon:
                    // The plates of the floor stay as they are; what is between them glows.
                    if (NoonSeam(s)) return s.Come ? 6 : 5;
                    return s.Come && (NoonSeam(s, 9) || deep < 10) ? 1 : 4;
                case ColossusMeet:
                    // Both hands coming: strokes along either side, running in to the line they meet on.
                    return s.Come && deep > 6 && deep % 16 < 2 && Frac(s.R / 24) < 0.6f ? 6 : plain;
                case ColossusFist:
                    // The shadow of what comes down, and the metal of the floor split away from it.
                    if (Math.Abs(s.X) + Math.Abs(s.Y) * 0.55f < 9) { own = ClockShade; return 7; }
                    // A toothed ring of brass closes from the rim on the middle and arrives as the fist does. The warning itself still fills from the middle.
                    float shuts = s.Rim * (1 - s.P) + 4 * s.P, off = s.R - shuts, tooth = Frac((float)(Math.Atan2(s.Y, s.X) / (2 * Math.PI)) * 24);
                    if (s.P > 0.02f && Math.Abs(off) < 1.1f) { own = ClockGilt; return s.Next ? 3 : 7; }
                    if (s.P > 0.02f && off > 0 && off < 4 && tooth < 0.45f) { own = ClockGilt; return 7; }
                    return s.Come && MetalSplit(s, 11, 7) ? 6 : plain;
                case ColossusSplit:
                    return s.Come && MetalSplit(s, 30, 11) ? 6 : plain;
                case ColossusWheel:
                    // Only the one about to come down has its axle lit, and its teeth standing on the line.
                    if (s.R < 5) { own = s.Next ? ClockGilt : ClockRed; return bright; }
                    if (deep < 5 && Tooth(s)) return bright;
                    return s.Come && Math.Abs(s.R - s.Rim * 0.55f) < 1 && Frac(Round(s) * 12) < 0.4f ? 6 : plain;
                case ColossusRoad:
                    // Where the weight hangs from and where it comes out light up (not the middle: its own body stands there); a
                    // stroke for each tooth down the line between.
                    if (deep > 3 && deep < 40 && (s.R > 20 && s.R < 24 || Math.Abs(s.R - s.Rim + 8) < 2 && s.Dv < 60)) { own = ClockGilt; return bright; }
                    return s.Come && s.Dv < 5 && Frac(s.R / 20) < 0.12f ? 6 : plain;
                case ColossusThrown:
                    if (s.Dv < 1.2f) { own = ClockGilt; return bright; }
                    return s.Come && s.Dv < s.Half * 0.6f && Frac(s.U / 16) < 0.12f ? 6 : plain;
            }
            return plain;
        }

        // Its blow: when of its time (0 to 1) the light comes to a place and how much of it lies there. The light lies where the
        // metal is struck; the floor between is left to be read.
        static void ColossusStrike(in Spot s, WarnFill fill, int seed, ref float arrives, ref float weight)
        {
            int deep = s.Field.Depth[s.I];
            float far = s.R / s.Rim;
            switch (fill)
            {
                case ColossusBell:
                case ColossusToll:
                    arrives = far;
                    weight = Frac(s.R / 30) < 0.12f ? 0.85f : deep < 5 ? 0.5f : 0.07f;
                    break;
                case ColossusNoon:
                    arrives = far;
                    weight = NoonSeam(s) ? 0.8f : deep < 5 ? 0.45f : 0.06f;
                    break;
                case ColossusMeet:
                    // Shut from both sides: the line they meet on last and brightest.
                    arrives = 0.9f * Math.Min(1, deep / (s.Rim * 0.35f));
                    weight = deep > s.R * 0.34f && s.R > 20 ? 0.95f : deep % 16 < 3 ? 0.5f : 0.12f;
                    break;
                case ColossusFist:
                    arrives = far;
                    weight = s.R < s.Rim * 0.3f ? 1 : MetalSplit(s, 11, 7) ? 0.9f : 0.1f;
                    break;
                case ColossusSplit:
                    arrives = far;
                    weight = MetalSplit(s, 30, 11) ? 0.95f : deep < 4 ? 0.4f : 0.1f;
                    break;
                case ColossusWheel:
                    // Some of its teeth broken off: not a whole ring.
                    arrives = 0.5f * (1 - far);
                    weight = deep < 9 && Tooth(s) && PixelNoise.Hash((int)(Round(s) * 14), seed, 31) % 4 != 0 ? 0.95f : s.R < 9 ? 0.8f : Math.Abs(s.R - s.Rim * 0.55f) < 2 ? 0.35f : 0.07f;
                    break;
                case ColossusRoad:
                    // Across it with the weight, its two sides lit.
                    arrives = Math.Max(0, Math.Min(1, (s.V / Math.Max(1, s.R * 0.287f) + 1) / 2));
                    weight = deep < 5 ? 0.6f : s.Dv < 5 && Frac(s.R / 20) < 0.2f ? 0.5f : 0.05f;
                    break;
                case ColossusThrown:
                    arrives = s.U / s.Length;
                    weight = s.Dv < 2.5f ? 1 : 0.3f * (1 - s.Dv / s.Half);
                    break;
            }
        }
    }
}
