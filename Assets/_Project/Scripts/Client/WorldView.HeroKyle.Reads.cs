using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- What the hero Kyle's warnings are drawn as and what is laid over the floor beside them (Art/WarnReadArt.Kyle.cs; the
    // external review, Docs/EffectReview/hero_kyle.md). Nothing here changes where or when a blow lands, nor the way its front
    // grows. ----
    sealed partial class WorldView
    {
        WarnFill KyleFill(HazardState hazard, string attack, string beat) => WarnFill.Kyle;

        // What comes down on, or stands over, one warning while it fills (BossWarnExtras).
        void KyleWarns(HazardState hazard, float progress)
        {
        }

        // Once a frame, after all warnings have been read.
        void KyleReads()
        {
        }
    }
}
