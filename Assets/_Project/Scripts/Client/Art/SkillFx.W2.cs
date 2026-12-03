using System.Collections.Generic;

namespace Game.Client
{
    // The W2 classes' own effects (2026-12-03, Docs/ClassW2/README.md): the rogue's (Shade), the samurai's (Blossom),
    // the necromancer's (Soul) and the druid's (Leaf), each in its own file and its own colours. A skill named in its
    // class's Own set is drawn by that class's Cast, Hit and Loop; one that is not yet still borrows its lender's
    // (the Borrowed tables), so the classes can be drawn one skill at a time.
    static partial class SkillFx
    {
        static bool IsW2(string skill) => skill != null && (ShadeOwn.Contains(skill) || BlossomOwn.Contains(skill) || SoulOwn.Contains(skill) || LeafOwn.Contains(skill));

        static FxRamp W2Ramp(string skill) =>
            ShadeOwn.Contains(skill) ? FxRamp.Shade : BlossomOwn.Contains(skill) ? FxRamp.Blossom : SoulOwn.Contains(skill) ? FxRamp.Soul : FxRamp.Leaf;

        static bool W2Loops(string skill) => IsW2(skill) && (ShadeLoops(skill) || BlossomLoops(skill) || SoulLoops(skill) || LeafLoops(skill));

        static bool W2StrikesElsewhere(string skill) => IsW2(skill) && (ShadeStrikesElsewhere(skill) || BlossomStrikesElsewhere(skill) || SoulStrikesElsewhere(skill) || LeafStrikesElsewhere(skill));

        static float W2Cast(string skill, in FxContext c, float t, List<FxStamp> o) =>
            ShadeOwn.Contains(skill) ? ShadeCast(skill, c, t, o) : BlossomOwn.Contains(skill) ? BlossomCast(skill, c, t, o) : SoulOwn.Contains(skill) ? SoulCast(skill, c, t, o) : LeafCast(skill, c, t, o);

        static float W2Hit(string skill, in FxContext c, float t, List<FxStamp> o) =>
            ShadeOwn.Contains(skill) ? ShadeHit(skill, c, t, o) : BlossomOwn.Contains(skill) ? BlossomHit(skill, c, t, o) : SoulOwn.Contains(skill) ? SoulHit(skill, c, t, o) : LeafHit(skill, c, t, o);

        /// <summary>The skill's own thing in flight. False when its class draws none, and the shared shot is drawn instead.</summary>
        static bool W2Shot(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            if (ShadeOwn.Contains(skill)) { ShadeShot(skill, c, t, o); return true; }
            if (skill == "flying_swallow") { BlossomShot(skill, c, t, o); return true; }
            if (skill == "soul_bolt") { SoulShot(skill, c, t, o); return true; }
            return false;
        }

        static void W2Loop(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            if (ShadeOwn.Contains(skill)) ShadeLoop(skill, c, t, o);
            else if (BlossomOwn.Contains(skill)) BlossomLoop(skill, c, t, o);
            else if (SoulOwn.Contains(skill)) SoulLoop(skill, c, t, o);
            else LeafLoop(skill, c, t, o);
        }
    }
}
