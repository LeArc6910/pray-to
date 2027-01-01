using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- What the hero Kyle's warnings are drawn as and what is laid over the floor beside them (Art/WarnReadArt.Kyle.cs; the
    // external review, Docs/EffectReview/hero_kyle.md). Nothing here changes where or when a blow lands, nor the way its front
    // grows. ----
    sealed partial class WorldView
    {
        WarnFill KyleFill(HazardState hazard, string attack, string beat)
        {
            bool band = hazard.Shape == HazardShape.Line;
            var form = FieldFormOf(hazard);
            bool disc = form == HazardForm.Circle;
            return attack switch
            {
                "noto_answer" when band => WarnReadArt.KyleRoad,
                "read" when disc => WarnReadArt.KyleAim,
                "echo_general" => band ? WarnReadArt.KyleArrows : WarnReadArt.KyleFeather,
                "echo_samurai" => WarnReadArt.KylePetals,
                "echo_knight" => band ? WarnReadArt.KyleRays : disc || form == HazardForm.Cone ? WarnReadArt.KyleIron : WarnReadArt.KyleSlabs,
                "echo_titan" when band => WarnReadArt.KyleMelt,
                "echo_void" => band ? WarnReadArt.KyleSand : WarnReadArt.KyleStar,
                "flash" when !disc => WarnReadArt.KyleFlash,
                "last_day" => band ? WarnReadArt.KyleEight : form == HazardForm.Cone ? WarnReadArt.KyleJaw : WarnReadArt.KyleSlabs,
                "shade_thrust" when beat == "last" => WarnReadArt.KyleQuill,
                "shade_thrust" when beat == "shade" || beat == "cross" => WarnReadArt.KyleTwin,
                _ => WarnFill.Kyle,
            };
        }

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
