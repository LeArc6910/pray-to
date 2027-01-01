using System;

namespace Game.Client
{
    // The insides of the kingdom colossus's warnings and blows, by the rules of WarnReadArt: what is ahead of the front is the same from the
    // first moment to the front's coming, on the front there is only the front, and what is a blow's own is what it leaves behind it
    // (the external review, Docs/EffectReview/royal_colossus.md).
    internal static partial class WarnReadArt
    {
        // What a warning's pixel is (the numbers: Draw's kinds).
        static int ColossusMark(in Spot s, WarnFill fill, out Rgba? own)
        {
            own = null;
            if (s.Come && s.Behind < s.Field.Front) return 2;
            return s.Come ? 1 : 0;
        }

        // When the blow comes to a place and how much of its light falls there.
        static void ColossusStrike(in Spot s, WarnFill fill, int seed, ref float arrives, ref float weight)
        {
        }
    }
}
