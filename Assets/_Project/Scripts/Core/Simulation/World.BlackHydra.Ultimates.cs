namespace Game.Core
{
    // The black hydra's finishers (Docs/BossUltimate.md, World.BlackHydra.cs): a pillar as wide as the lake whose calm walks,
    // and the mother's tide from two mouths of three.
    public sealed partial class World
    {
        static partial void BlackHydraUltimates(UltimateBook book)
        {
            book.Add(BlackHydra, BlackPillar, new UltimateRule { Last = "fall", Anew = new[] { "eye2", "fall" }, DownSeconds = 3 });
            book.Add(BlackHydra, MotherTide, new UltimateRule { Last = "last", Anew = new[] { "wave2", "last" }, DownSeconds = 5 });
        }
    }
}
