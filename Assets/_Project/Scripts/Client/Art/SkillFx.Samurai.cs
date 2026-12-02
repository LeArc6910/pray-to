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
    }
}
