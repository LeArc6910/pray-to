using System;

namespace Game.Client
{
    // The ranger's painted figures (Docs/FigureArt.md): the hawk and its face, chosen by hand and baked, where the shapes in
    // SkillFxArt.New.Archer.cs were. Those still stand in where the files are missing.
    static partial class SkillFxArt
    {
        // Between the hawk's poses: its wings half way up, and at the bottom of a beat.
        public const int ArcHalf = 3, ArcBeats = 4;

        // The face's eyes, over the face: they are not dimmed with it.
        public const int ArcGaze = 4;

        public static bool ArcPainted => FigurePictures.Has(ArcEyeFile);

        const string ArcHawkFile = "archer_hawk", ArcEyeFile = "archer_eye", ArcDiveFile = "archer_hawk_dive";

        // The pose of a hawk so long after a beat of its wings, one beat each so many seconds.
        public static int ArcBeating(float age, float every)
        {
            float u = age / every;
            u -= (float)Math.Floor(u);
            return u < 0.16f ? ArcBeats : u < 0.52f ? ArcGlides : u < 0.68f ? ArcHalf : u < 0.9f ? ArcRears : ArcHalf;
        }

        static PixelImage ArcherPaintedHawk(Rgba[] r, int size, int pose, int worn)
        {
            if (pose == ArcStoops && FigurePictures.Has(ArcDiveFile))
            {
                // Head down on the prey, a picture of its own.
                var dive = FigurePictures.Draw(ArcDiveFile, size, FigurePictures.HeightOf(ArcDiveFile, size), ReferenceEquals(r, Ramp5(FxRamp.Gold)) ? null : r, 1);
                ArcherWear(dive, worn, 241);
                return dive;
            }
            // How far the wings are down from where they were painted, high, and how far the feet are drawn up.
            float down = pose == ArcGlides ? 24 : pose == ArcHalf ? 9 : pose == ArcBeats ? 48 : pose == ArcStoops ? -34 : 0;
            float feet = pose == ArcRears ? 3 : pose == ArcStoops ? 6 : pose == ArcHalf ? -7 : -14;
            float bob = pose == ArcBeats ? -7 : pose == ArcGlides ? -2 : 0;
            var image = FigurePictures.Draw(ArcHawkFile, size, ArcHawkHeight(pose, size), ReferenceEquals(r, Ramp5(FxRamp.Gold)) ? null : r, pose == ArcStoops ? 0.86f : 1,
                FigurePart.Moved(0, bob), new FigurePart(0, bob, -down), new FigurePart(0, bob, down), FigurePart.Moved(0, feet + bob), FigurePart.Moved(0, bob));
            ArcherWear(image, worn, 241);
            return image;
        }

        // One: how far open its eyes are, 0 shut to 3; ArcGaze is the eyes alone, alight.
        static PixelImage ArcherPaintedEye(Rgba[] r, int size, int one, int worn)
        {
            if (one == ArcGaze) return FigurePictures.Draw(ArcEyeFile, size, FigurePictures.HeightOf(ArcEyeFile, size), null, 1, FigurePart.Gone, FigurePart.Gone, FigurePart.Gone, FigurePart.Gone, FigurePart.Still);
            FigurePart Lid(int of) => one == of ? FigurePart.Still : FigurePart.Gone;
            var image = FigurePictures.Draw(ArcEyeFile, size, FigurePictures.HeightOf(ArcEyeFile, size), ReferenceEquals(r, Ramp5(FxRamp.Gold)) ? null : r, 1, FigurePart.Still, Lid(2), Lid(1), Lid(0), FigurePart.Gone);
            ArcherWear(image, worn, 261);
            return image;
        }

        static void ArcherWear(PixelImage image, int worn, int seed)
        {
            if (worn <= 0) return;
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                    if (PixelNoise.Value(x / 4, y / 4, seed) * 0.75f + PixelNoise.Value(x, y, seed + 1) * 0.25f < worn * 0.27f) image[x, y] = default;
        }
    }
}
