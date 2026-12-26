namespace Game.Core
{
    // The black hydra's finishers (Docs/BossUltimate.md, World.BlackHydra.cs). The black pillar: a neck that is struck down
    // becomes two, one of which always comes at whoever fled it, and the pillars pour down on all but the newest stumps, then
    // on all but the first. The mother's tide: its necks lie across the lake, the water goes round it, and only right
    // behind a neck, on the side the water does not come from, is there none.
    public sealed partial class World
    {
        static partial void BlackHydraUltimates(UltimateBook book)
        {
            book.Add(BlackHydra, BlackPillar, new UltimateRule { Last = "fall", Anew = new[] { "fierce", "fall" }, DownSeconds = 3 });
            book.Add(BlackHydra, MotherTide, new UltimateRule { Last = "last", Anew = new[] { "fork", "last" }, DownSeconds = 5 });
        }
    }
}
