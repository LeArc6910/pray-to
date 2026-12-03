using System.Collections.Generic;

namespace Game.Client
{
    // The monk's skills (Docs/ClassW2/monk.md) have effects of their own now (SkillFx.W2b.cs), so nothing is borrowed.
    // The dictionary stays for SkillFx.Rogue.cs's Lender, which reads it.
    static partial class SkillFx
    {
        static readonly Dictionary<string, string> MonkBorrowed = new Dictionary<string, string>();
    }
}
