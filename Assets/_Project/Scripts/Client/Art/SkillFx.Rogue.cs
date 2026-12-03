using System.Collections.Generic;

namespace Game.Client
{
    // The rogue's skills (Docs/ClassW2/rogue.md): until the art pass each borrows the effect of a skill that does much
    // the same (a stab, a dash, a cloud, a volley). The list is in the rogue document's 구현 상태 and the W2 README's 남은 것.
    static partial class SkillFx
    {
        static readonly Dictionary<string, string> Borrowed = new Dictionary<string, string>
        {
            ["vital_stab"] = "blood_slash",
            ["stealth"] = "iron_skin",
            ["poison_coat"] = "flame_brand",
            ["shadow_step"] = "charge",
            ["smoke_bomb"] = "frost_ring",
            ["fan_of_knives"] = "volley",
            ["rend"] = "crush",
            ["shadow_clone"] = "guardian",
            ["assassinate"] = "leap_strike",
            ["evasion_mastery"] = "frenzy",
            ["death_mark"] = "thunderclap",
            ["shadow_execution"] = "blade_storm",
            ["smoke_storm"] = "blizzard",
        };

        // The skill whose effect is drawn for this one.
        static string Lender(string skill) =>
            skill != null && !IsW2(skill) && (Borrowed.TryGetValue(skill, out string lender) || SamuraiBorrowed.TryGetValue(skill, out lender)
                || NecromancerBorrowed.TryGetValue(skill, out lender) || DruidBorrowed.TryGetValue(skill, out lender)
                || MonkBorrowed.TryGetValue(skill, out lender) || WardenBorrowed.TryGetValue(skill, out lender) || BardBorrowed.TryGetValue(skill, out lender)
                || ChronoBorrowed.TryGetValue(skill, out lender)) ? lender : skill;

        // ---- this class's own effects (SkillFx.W2.cs): a skill named here is drawn below and no longer borrows ----

        static readonly HashSet<string> ShadeOwn = new HashSet<string>
        {
        };

        // Buffs and stances whose cue stays while they run.
        static bool ShadeLoops(string skill) => false;

        // Skills that are no projectile and still strike away from the caster (the host says where).
        static bool ShadeStrikesElsewhere(string skill) => false;

        static float ShadeCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            switch (skill)
            {
                default: return 0;
            }
        }

        static float ShadeHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            switch (skill)
            {
                default: return 0;
            }
        }

        static void ShadeLoop(string skill, in FxContext c, float t, List<FxStamp> o)
        {
        }
    }
}
