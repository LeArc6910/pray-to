using System.Collections.Generic;

namespace Game.Client
{
    // The chronomancer's skills (Docs/ClassW2/chronomancer.md): until the art pass each borrows the effect of a skill
    // that does much the same (a bolt, a blessing, a heal, a frost ring, a guardian, a dash, a shield, a blast, a holy
    // spring). The list is in the chronomancer document's 구현 상태 and the W2b README's 남은 것. SkillFx.Rogue.cs's Lender reads it.
    static partial class SkillFx
    {
        static readonly Dictionary<string, string> ChronoBorrowed = new Dictionary<string, string>
        {
            ["time_bolt"] = "holy_bolt",
            ["haste"] = "blessing",
            ["rewind"] = "heal",
            ["slow_field"] = "rime_ring",
            ["afterimage"] = "faith_aura",
            ["stasis"] = "rime_ring",
            ["time_leap"] = "charge",
            ["premonition"] = "holy_shield",
            ["aging"] = "spirit_blast",
            ["hourglass"] = "faith_aura",
            ["haste_field"] = "faith_aura",
            ["time_stop"] = "guardian_angel",
            ["regression"] = "holy_spring",
        };
    }
}
