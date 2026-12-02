using System.Collections.Generic;

namespace Game.Client
{
    // The monk's skills (Docs/ClassW2/monk.md): until the art pass each borrows the effect of a skill that does much the
    // same (a quick swing, a guard, a taunt, a blink, a counter, a rush, a whirl, a slam, a line, a stance, a blast).
    // The list is in the monk document's 구현 상태 and the W2b README's 남은 것. SkillFx.Rogue.cs's Lender reads it.
    static partial class SkillFx
    {
        static readonly Dictionary<string, string> MonkBorrowed = new Dictionary<string, string>
        {
            ["flurry_fist"] = "counter_strike",
            ["deflect"] = "iron_skin",
            ["beckon"] = "taunt",
            ["afterimage_step"] = "charge",
            ["redirect"] = "frenzy",
            ["iron_mountain"] = "leap_strike",
            ["whirlwind_kick"] = "berserk_whirl",
            ["collapse_fist"] = "crush",
            ["ki_wave"] = "power_shot",
            ["flow_stance"] = "war_cry",
            ["ki_burst"] = "ground_slam",
            ["hundred_fists"] = "blade_storm",
            ["shadowless_step"] = "thunderclap",
        };
    }
}
