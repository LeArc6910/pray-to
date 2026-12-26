using System;

namespace Game.Client
{
    // The rogue's painted figures (Docs/FigureArt.md): the hooded one with a dagger in each hand, and the mask of two eyes,
    // chosen by hand and baked, where the shapes in SkillFxArt.New.Rogue.cs were. Those still stand in where the files are
    // missing. Its cloth never hangs still and its wrists do the talking: it is the same figure whatever it is about to do.
    static partial class SkillFxArt
    {
        const string RogueHoodFile = "rogue_hood", RogueEyesFile = "rogue_eyes";

        public static bool RoguePainted => FigurePictures.Has(RogueHoodFile) && FigurePictures.Has(RogueEyesFile);

        // How far over the middle of the picture its eyes are, for a width of one.
        public const float RogueHoodEyes = 0.29f;

        // The cloth of it, blown out: two of them by turns.
        public const int RogueBlown = 32;

        static PixelImage RoguePaintedHood(int w, int h, int pose, bool blind, int worn, bool blown)
        {
            // The daggers from where they were painted, low and wide: clockwise, the one on the left and the one on the right.
            float left = pose == HoodCrosses ? -84 : pose == HoodFlings ? 52 : pose == HoodStabs ? 128 : 0;
            float right = pose == HoodCrosses ? 84 : pose == HoodFlings ? -50 : pose == HoodStabs ? 38 : 0;
            float breath = blown ? 1 : 0, lift = pose == HoodFlings ? -8 : 0;
            FigurePart one = new FigurePart(0, 0, left), two = new FigurePart(0, 0, right), eyes = blind ? FigurePart.Gone : FigurePart.Still;
            var image = FigurePictures.Draw(RogueHoodFile, w, h, null, 1,
                new FigurePart(0, breath, lift + 7 * breath), new FigurePart(0, 0, lift - 4 * breath), FigurePart.Still, one, one, two, two, eyes, eyes);
            // Below the knees there is nobody: the cloak comes apart into the dark it stands in.
            float hem = h * 0.72f, foot = h * 0.915f;
            for (int y = (int)hem; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var c = image[x, y];
                    // Steel is whole to its point.
                    if (c.A == 0 || c.G > 90) continue;
                    float gone = (y - hem) / (foot - hem);
                    if (PixelNoise.Value(x / 7, y / 2, 271) * 0.7f + PixelNoise.Value(x / 2, y, 272) * 0.3f < gone * 1.05f - 0.1f) image[x, y] = default;
                }
            RogueWear(image, worn, 251);
            return image;
        }

        // One: open, half shut, shut.
        static PixelImage RoguePaintedEyes(int w, int h, int one, int worn)
        {
            var image = FigurePictures.Draw(RogueEyesFile, w, h, null, 1, FigurePart.Still, one == 1 ? FigurePart.Still : FigurePart.Gone, one == 2 ? FigurePart.Still : FigurePart.Gone);
            RogueWear(image, worn, 261);
            return image;
        }

        static void RogueWear(PixelImage image, int worn, int salt)
        {
            if (worn <= 0) return;
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                    if (Worn(x, y, worn, salt)) image[x, y] = default;
        }
    }
}
