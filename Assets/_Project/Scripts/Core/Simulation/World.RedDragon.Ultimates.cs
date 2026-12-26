namespace Game.Core
{
    // The two great blows of the dragon of the red star (EB8, Docs/BossUltimate.md): the star's rain in lanes shown together
    // that come down in no order anyone knows, and the red star it draws in and lets burst, unless its chest is cut open first.
    public sealed partial class World
    {
        static partial void RedDragonUltimates(UltimateBook book)
        {
            book.Add(RedDragon, StarRain, new UltimateRule { Last = "last", Anew = new[] { "stray2", "last" }, DownSeconds = 3 });
            book.Add(RedDragon, RedNova, new UltimateRule { Last = "nova3", Anew = new[] { "nova1", "nova2", "nova3" }, DownSeconds = 5 });
        }
    }
}
