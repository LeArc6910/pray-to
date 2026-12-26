namespace Game.Core
{
    // The black hydra's finishers (Docs/BossUltimate.md, World.BlackHydra.cs): a pillar as wide as the lake whose calm walks,
    // falls in on itself, is drunk back and walks again, and the mother's tide: from two mouths of three, then one after the
    // other all round, then along the roads between.
    public sealed partial class World
    {
        static partial void BlackHydraUltimates(UltimateBook book)
        {
            book.Add(BlackHydra, BlackPillar, new UltimateRule { Last = "fall", Anew = new[] { "fierce", "fall" }, DownSeconds = 3 });
            book.Add(BlackHydra, MotherTide, new UltimateRule { Last = "last", Anew = new[] { "round", "last" }, DownSeconds = 5 });
        }
    }
}
