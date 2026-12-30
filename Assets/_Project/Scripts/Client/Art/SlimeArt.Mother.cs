using System.Collections.Generic;

namespace Game.Client
{
    // The slime mother, her young lying in her (SlimeArt.cs).
    static partial class SlimeArt
    {
        // Her young as they lie in her: the eldest, one half grown, and what has only begun to be one.
        static readonly string[] Eldest =
        {
            "...bbbb..",
            "..bwwbbb.",
            ".bwbbbbbB",
            ".bbbbbbbB",
            "bbebbebBB",
            "bbbbbbBBB",
            "BBBBBBBBB",
        };
        static readonly string[] Younger =
        {
            "..bbb..",
            ".bwbbb.",
            "bbbbbbB",
            "bebbebB",
            "BBBBBBB",
        };
        static readonly string[] Egg =
        {
            ".bbb.",
            "bwbbB",
            "bbykB",
            "bBkkB",
            ".BBB.",
        };

        static PixelImage DrawMother(Jelly j)
        {
            j.Tones = Eight(j.Color, LeafWarm, LeafCold);
            float s = j.Frame == 0 ? 0 : 1;
            var lumps = new[]
            {
                // The heap, slumped a little to one side, her brood's weight low in front, her flanks.
                new Lump(-0.04f, 0.47f, 0.84f, 0.53f, 1.0f),
                new Lump(0.40f, 0.40f, 0.60f, 0.52f, 0.92f),
                new Lump(-0.48f, 0.36f, 0.54f, 0.50f, 0.86f),
                new Lump(0.04f, 0.18f, 0.70f, 0.26f, 1.02f),
                new Lump(0.78f, 0.16f, 0.22f, 0.22f, 0.44f),
                new Lump(-0.82f, 0.13f, 0.18f, 0.18f, 0.38f),
            };
            var runs = j.Back
                ? new[] { new Run(-0.28f, 0.80f, -0.34f, 0.46f - 0.03f * s, 1.2f, 2.5f), new Run(0.18f, 0.84f, 0.24f, 0.62f + 0.03f * s, 1.1f, 2.0f), new Run(0.60f, 0.58f, 0.66f, 0.38f, 0.9f, 1.7f) }
                : new[] { new Run(-0.04f, 0.90f, -0.02f, 0.70f - 0.03f * s, 1.1f, 2.0f), new Run(0.40f, 0.80f, 0.46f, 0.57f + 0.03f * s, 1.2f, 2.2f) };
            var toes = new[]
            {
                new Toe(-0.86f, 3.0f, 3.0f), new Toe(-0.55f - 0.02f * s, 4.0f, 5.0f), new Toe(-0.22f, 3.2f, 3.4f), new Toe(0.12f + 0.02f * s, 4.2f, 5.6f),
                new Toe(0.45f, 3.0f, 3.2f), new Toe(0.78f, 4.2f, 4.4f),
            };
            j.Lay(lumps, runs, toes, 311, 0.20f);

            var young = new Dictionary<char, Rgba>
            {
                ['b'] = Rgba.Hex("#D2F7A8"), ['B'] = Rgba.Hex("#93CE68"), ['k'] = j.Tones[2], ['w'] = Rgba.Hex("#F8FFE4"), ['y'] = Rgba.Hex("#F2F6B0"),
                ['e'] = j.Back ? Rgba.Hex("#A9DE80") : j.EyeInk,
            };
            int bob = j.Frame;
            j.Sunk(Egg, young, j.X(0.80f) - 1, j.Y(0.42f) + bob, 0.45f);
            j.Sunk(Younger, young, j.X(-0.70f), j.Y(0.31f) - bob, 0.30f, j.Back);
            j.Sunk(Eldest, young, j.X(-0.36f) - bob, j.Y(0.13f), 0.12f, j.Back);
            j.Sunk(Younger, young, j.X(0.50f), j.Y(0.20f) - bob, 0.22f, !j.Back);
            j.Bubble(j.X(0.10f), j.Y(0.20f) - bob, 1);
            j.Bubble(j.X(0.20f), j.Y(0.28f) - bob, 0);
            j.Bubble(j.X(0.04f), j.Y(0.34f), 0);
            Face(j, 0.44f, -0.32f, 0.26f, true);
            Gloss(j, true);
            return j.Outlined();
        }
    }
}
