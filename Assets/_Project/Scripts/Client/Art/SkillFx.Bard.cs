using System.Collections.Generic;

namespace Game.Client
{
    // The bard's skills (Docs/ClassW2/bard.md): until the art pass each borrows the effect of a skill that does much the
    // same (a bolt, an aura, a shield, a blast, a frost ring, a blessing, a burst of light, a heal, a guardian, a holy
    // spring). The list is in the bard document's 구현 상태 and the W2b README's 남은 것. SkillFx.Rogue.cs's Lender reads it.
    static partial class SkillFx
    {
        static readonly Dictionary<string, string> BardBorrowed = new Dictionary<string, string>
        {
            ["sound_note"] = "holy_bolt",
            ["war_song"] = "faith_aura",
            ["guard_song"] = "holy_shield",
            ["discord"] = "spirit_blast",
            ["lullaby"] = "rime_ring",
            ["gale_song"] = "faith_aura",
            ["encore"] = "blessing",
            ["echo"] = "purify",
            ["ballad"] = "blessing",
            ["harmony"] = "faith_aura",
            ["calm_song"] = "heal",
            ["grand_chorus"] = "guardian_angel",
            ["requiem"] = "holy_spring",
        };
    }
}
