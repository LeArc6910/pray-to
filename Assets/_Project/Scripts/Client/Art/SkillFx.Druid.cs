using System.Collections.Generic;

namespace Game.Client
{
    // The druid's skills (Docs/ClassW2/druid.md): until the art pass each borrows the effect of a skill that does much
    // the same (a field, a shout, a heal, a swing, a slam, a call, a skin). The list is in the druid document's 구현 상태
    // and the W2 README's 남은 것. SkillFx.Rogue.cs's Lender reads it.
    static partial class SkillFx
    {
        static readonly Dictionary<string, string> DruidBorrowed = new Dictionary<string, string>
        {
            ["thorn_vine"] = "ice_field",
            ["wolf_form"] = "berserk_whirl",
            ["bear_form"] = "taunt",
            ["regrowth_rain"] = "life_spring",
            ["claw"] = "counter_strike",
            ["maul"] = "ground_slam",
            ["entangling_roots"] = "rime_ring",
            ["pack_howl"] = "war_cry",
            ["pack_hunt"] = "beast_call",
            ["thick_hide"] = "iron_skin",
            ["nature_wrath"] = "thunderfall",
            ["ancient_treant"] = "bulwark",
            ["dragon_awakening"] = "phoenix_descent",
        };
    }
}
