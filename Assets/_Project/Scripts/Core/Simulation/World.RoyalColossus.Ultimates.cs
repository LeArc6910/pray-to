namespace Game.Core
{
    // The royal colossus's two finishers (Docs/BossUltimate.md), both read off its face. Their marks are the sheet's
    // (boss_beats.csv); neither needs anything its other blows left behind.
    //
    // noon_bell: it tolls from one to twelve and each toll spares one number, the next each time, over the whole of its
    // hall and the way in. In three acts (tolls, second, third) what is spared narrows, and noon itself spares the least.
    // Its second hand comes down at each of them just before noon.
    //
    // time_stop: what it holds hangs in the air with its number (World.StillOrder): first in turn, then in an order
    // rolled, then in one rolled and three at a time. In each act a second hand that has not stopped comes down at each of them.
    public sealed partial class World
    {
        public const string NoonBell = "noon_bell", StopsTime = "time_stop";
        // How long it stands run down once nobody, or no more than half of them, was struck.
        public const float NoonBrokenSeconds = 3, StopBrokenSeconds = 5;

        static partial void RoyalColossusUltimates(UltimateBook book)
        {
            book.Add("royal_colossus", NoonBell, new UltimateRule { Last = "noon", Anew = new[] { "second", "third" }, DownSeconds = NoonBrokenSeconds });
            book.Add("royal_colossus", StopsTime, new UltimateRule { Last = "stray_c", Anew = new[] { "stray", "stray_c" }, DownSeconds = StopBrokenSeconds });
        }
    }
}
