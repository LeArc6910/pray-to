using System;

namespace Game.Client
{
    // The storm caller's painted figure (Docs/FigureArt.md): the thunder god with its two sticks, chosen by hand and baked,
    // where the shape in SkillFxArt.New.StormCaller.cs was. That one still stands in where the file is missing.
    static partial class SkillFxArt
    {
        const string StormGodFile = "storm_god";

        // Added to a pose of the god: its arm only half way down, or half way up again. The other shape has no such thing.
        public const int StormHalf = 32;

        public static bool StormPainted => FigurePictures.Has(StormGodFile);

        // Both sticks high (0), the arm on the left down (1), the one on the right (2), or both (3): the upper arm sinks from the
        // shoulder, the fist swings out from the elbow, and the head and the sash go with it.
        static PixelImage StormPaintedGod(Rgba[] r, int width, int pose, bool half, bool burning, int worn)
        {
            float down = half ? 0.5f : 1, left = (pose & 1) != 0 ? down : 0, right = (pose & 2) != 0 ? down : 0, bow = 3 * Math.Max(left, right), lean = 2 * (left - right);
            var image = FigurePictures.Draw(StormGodFile, width, FigurePictures.HeightOf(StormGodFile, width), burning ? r : null, 0.78f,
                new FigurePart(0, bow, -3 + 7 * left), new FigurePart(0, bow, 3 - 7 * right), FigurePart.Still,
                FigurePart.Turned(StormUpper(left)), FigurePart.Turned(-StormUpper(right)), StormFist(left, 1), StormFist(right, -1), new FigurePart(-lean, bow, -lean));
            // It has no waist to end in: from the belt down it is cloud.
            for (int y = image.Height * 74 / 100; y < image.Height; y++)
            {
                float deep = (y - image.Height * 0.74f) / (image.Height * 0.16f);
                for (int x = 0; x < image.Width; x++)
                    if (0.6f * Noise(x / 5, y / 3, 271) + 0.4f * Noise(x, y, 272) < deep) image[x, y] = default;
            }
            if (worn > 0)
                for (int y = 0; y < image.Height; y++)
                    for (int x = 0; x < image.Width; x++)
                        if (0.7f * Noise(x / 4, y / 4, 273) + 0.3f * Noise(x, y, 274) < 0.26f * worn) image[x, y] = default;
            return image;
        }

        // How far the upper arm is turned at the shoulder: thrown back a little when it is high.
        static float StormUpper(float down) => 5 - 25 * down;

        // The fist rides on the elbow, and turns about it further than the arm does.
        static FigurePart StormFist(float down, int side)
        {
            const float ex = -203 / 5.469f, ey = 82 / 5.469f;
            float a = StormUpper(down) * (float)Math.PI / 180, cos = (float)Math.Cos(a), sin = (float)Math.Sin(a);
            return new FigurePart(side * (ex * cos - ey * sin - ex), ex * sin + ey * cos - ey, side * (8 - 98 * down));
        }
    }
}
