using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- What the plague marshal's warnings are drawn as and what is laid over the floor beside them (Art/WarnReadArt.Plague.cs; the
    // external review, Docs/EffectReview/plague_marshal.md). Nothing here changes where or when a blow lands, nor the way its front
    // grows. ----
    sealed partial class WorldView
    {
        WarnFill PlagueFill(HazardState hazard, string attack, string beat) => WarnFill.Plague;

        // What comes down on, or stands over, one warning while it fills (BossWarnExtras).
        void PlagueWarns(HazardState hazard, float progress)
        {
        }

        // Once a frame, after all warnings have been read.
        void PlagueReads()
        {
        }
    }
}
