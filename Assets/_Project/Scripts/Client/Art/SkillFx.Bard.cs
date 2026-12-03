using System.Collections.Generic;

namespace Game.Client
{
    // The bard's skills (Docs/ClassW2/bard.md) have effects of their own now (SkillFx.W2b.cs), so nothing is borrowed.
    // The dictionary stays for SkillFx.Rogue.cs's Lender, which reads it.
    static partial class SkillFx
    {
        static readonly Dictionary<string, string> BardBorrowed = new Dictionary<string, string>();
    }
}
