using System.Collections.Generic;

namespace Game.Client
{
    // The samurai's skills (Docs/ClassW2/samurai.md): until the art pass each borrows the effect of a skill that does
    // much the same (a cut, a stance, a dash, a storm). The list is in the samurai document's 구현 상태 and the W2
    // README's 남은 것. SkillFx.Rogue.cs's Lender reads it with the rogue's and the necromancer's.
    static partial class SkillFx
    {
        static readonly Dictionary<string, string> SamuraiBorrowed = new Dictionary<string, string>
        {
            ["iaido"] = "blood_slash",
            ["sheathe"] = "iron_skin",
            ["waning_moon"] = "crush",
            ["retreat_slash"] = "charge",
            ["foresight"] = "war_cry",
            ["gale_slash"] = "leap_strike",
            ["blossom_cut"] = "frost_ring",
            ["still_water"] = "frenzy",
            ["flying_swallow"] = "volley",
            ["triple_draw"] = "blade_storm",
            ["no_mind"] = "flame_brand",
            ["issen"] = "thunderclap",
            ["senbonzakura"] = "blizzard",
        };

        // ---- this class's own effects (SkillFx.W2.cs): a skill named here is drawn below and no longer borrows ----

        static readonly HashSet<string> BlossomOwn = new HashSet<string>
        {
        };

        // Buffs and stances whose cue stays while they run.
        static bool BlossomLoops(string skill) => false;

        // Skills that are no projectile and still strike away from the caster (the host says where).
        static bool BlossomStrikesElsewhere(string skill) => false;

        static float BlossomCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            switch (skill)
            {
                default: return 0;
            }
        }

        static float BlossomHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            switch (skill)
            {
                default: return 0;
            }
        }

        static void BlossomLoop(string skill, in FxContext c, float t, List<FxStamp> o)
        {
        }
    }
}
