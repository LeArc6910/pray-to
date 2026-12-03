using System.Collections.Generic;

namespace Game.Client
{
    // The warden's skills (Docs/ClassW2/warden.md): until the art pass each borrows the effect of a skill that does much
    // the same (a bolt, a shield, a wall, a burst of light, a guard, a frost ring, a taunt, an aura, a blast, a holy
    // spring, a guardian, a great freeze). The wards themselves are drawn by WorldView.Wards.cs. The list is in the
    // warden document's 구현 상태 and the W2b README's 남은 것. SkillFx.Rogue.cs's Lender reads it.
    static partial class SkillFx
    {
        static readonly Dictionary<string, string> WardenBorrowed = new Dictionary<string, string>
        {
            ["ward_bolt"] = "holy_bolt",
            ["protect_sign"] = "holy_shield",
            ["raise_barrier"] = "ice_wall",
            ["recall_wards"] = "holy_nova",
            ["reflect_veil"] = "block_stance",
            ["seal_circle"] = "rime_ring",
            ["drawing_ward"] = "taunt",
            ["resonance"] = "faith_aura",
            ["ward_burst"] = "spirit_blast",
            ["guardian_circle"] = "holy_spring",
            ["sanctuary"] = "guardian_angel",
            ["net_of_heaven"] = "absolute_zero",
            ["dual_ward"] = "faith_aura",
        };
    }
}
