namespace Game.Core
{
    // Hero Kyle's two finishers (Docs/BossUltimate.md). Both are beats of the sheet; what they ask:
    //
    // flash: the straw men on the training ground hold out an arm the way one mostly rolls (Boss.Habit) for as long as it
    // lasts, and the last cut always falls that way. The one before it takes the other half of the ground (away), so one
    // cannot wait there: one goes over once that has landed. The two halves together are a blow of their own.
    //
    // last_day: seven cuts, each sooner after the last. Twice he rolls first (b, g) and cuts before him and behind
    // him at once, and only beside where he stands is the floor left alone. The last three are a blow of their own.
    public sealed partial class World
    {
        const string KyleFlash = "flash", KyleLastDay = "last_day";
        public const float FlashBrokenSeconds = 3, LastDayBrokenSeconds = 5;

        static partial void HeroKyleUltimates(UltimateBook book)
        {
            book.Add("hero_kyle", KyleFlash, new UltimateRule { Last = "last", Anew = new[] { "away" }, DownSeconds = FlashBrokenSeconds });
            book.Add("hero_kyle", KyleLastDay, new UltimateRule { Last = "g", Anew = new[] { "e" }, DownSeconds = LastDayBrokenSeconds });
        }
    }
}
