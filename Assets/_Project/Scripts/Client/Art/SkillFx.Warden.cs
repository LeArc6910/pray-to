using System.Collections.Generic;

namespace Game.Client
{
    // The warden's skills (Docs/ClassW2/warden.md) have effects of their own now (SkillFx.W2b.cs), so nothing is
    // borrowed. The wards themselves are drawn by WorldView.Wards.cs. The dictionary stays for SkillFx.Rogue.cs's Lender.
    static partial class SkillFx
    {
        static readonly Dictionary<string, string> WardenBorrowed = new Dictionary<string, string>();
    }
}
