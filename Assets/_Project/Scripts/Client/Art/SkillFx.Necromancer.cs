using System.Collections.Generic;

namespace Game.Client
{
    // The necromancer's skills (Docs/ClassW2/necromancer.md): until the art pass each borrows the effect of a skill that
    // does much the same (a bolt, a heal, a call, a burst, a shield). The list is in the necromancer document's 구현 상태
    // and the W2 README's 남은 것. SkillFx.Rogue.cs's Lender reads it.
    static partial class SkillFx
    {
        static readonly Dictionary<string, string> NecromancerBorrowed = new Dictionary<string, string>
        {
            ["soul_bolt"] = "holy_bolt",
            ["soul_drink"] = "heal",
            ["raise_skeleton"] = "guardian",
            ["bone_prison"] = "thunderclap",
            ["curse"] = "frost_ring",
            ["corpse_explosion"] = "spirit_blast",
            ["bone_armor"] = "holy_shield",
            ["life_drain"] = "blood_slash",
            ["skeleton_mage"] = "phantom_call",
            ["plague"] = "holy_nova",
            ["lord_of_dead"] = "frenzy",
            ["army_of_dead"] = "spirit_legion",
            ["soul_harvest"] = "blizzard",
        };

        // ---- this class's own effects (SkillFx.W2.cs): a skill named here is drawn below and no longer borrows ----

        static readonly HashSet<string> SoulOwn = new HashSet<string>
        {
        };

        // Buffs and stances whose cue stays while they run.
        static bool SoulLoops(string skill) => false;

        // Skills that are no projectile and still strike away from the caster (the host says where).
        static bool SoulStrikesElsewhere(string skill) => false;

        static float SoulCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            switch (skill)
            {
                default: return 0;
            }
        }

        static float SoulHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            switch (skill)
            {
                default: return 0;
            }
        }

        static void SoulLoop(string skill, in FxContext c, float t, List<FxStamp> o)
        {
        }
    }
}
