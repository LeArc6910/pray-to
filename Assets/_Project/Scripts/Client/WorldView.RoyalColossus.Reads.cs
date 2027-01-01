using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- What the kingdom colossus's warnings are drawn as and what is laid over the floor beside them (Art/WarnReadArt.Colossus.cs; the
    // external review, Docs/EffectReview/royal_colossus.md). Nothing here changes where or when a blow lands, nor the way its front
    // grows. ----
    sealed partial class WorldView
    {
        WarnFill ColossusFill(HazardState hazard, string attack, string beat) => WarnFill.Colossus;

        // What comes down on, or stands over, one warning while it fills (BossWarnExtras).
        void ColossusWarns(HazardState hazard, float progress)
        {
        }

        // Once a frame, after all warnings have been read.
        void ColossusReads()
        {
        }
    }
}
