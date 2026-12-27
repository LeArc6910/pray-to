using System;

namespace Game.Client
{
    // The cryomancer's painted figures (Docs/FigureArt.md): the queen of ice and the hand that shuts, chosen by hand and baked,
    // where the shapes in SkillFxArt.New.Cryomancer.cs were. Those still stand in where the files are missing.
    static partial class SkillFxArt
    {
        const string IceQueenFile = "cryo_queen", IceHandFile = "cryo_hand";

        public static bool CryomancerPainted => FigurePictures.Has(IceQueenFile) && FigurePictures.Has(IceHandFile);

        static bool CryomancerFigureArt(ref PixelImage image, int size, int frame)
        {
            if (!CryomancerPainted) return false;
            int kind = frame & ~63, variant = frame & 3;
            if (kind == IceQueen) image = CryomancerPaintedQueen(size, variant, (frame & 4) != 0, frame >> 3 & 3);
            else if (kind == IceHand)
            {
                // Four pictures of one hand, open to shut.
                var stand = new FigurePart[4];
                for (int i = 0; i < stand.Length; i++) stand[i] = i == variant ? FigurePart.Still : FigurePart.Gone;
                image = FigurePictures.Draw(IceHandFile, size, size, null, 1, stand);
                if (variant == 3) CryomancerCracks(image);
                CryomancerWear(image, frame >> 2 & 3, 285);
            }
            else return false;
            return true;
        }

        // Bowed with her arms let down; arms lifted and the fan of blades thrown wide; palms pressed down on the hall; and one
        // side held high for the last of it. Alight, her eyes are. The sleeves hang from the arms, so the arms turn only a little.
        static PixelImage CryomancerPaintedQueen(int width, int pose, bool burning, int worn)
        {
            float fan = pose == 0 ? 16 : pose == 1 ? -9 : pose == 3 ? -14 : 0, left = pose == 0 ? -15 : pose == 1 ? 9 : pose == 2 ? -11 : -7, right = pose == 3 ? 17 : left, nod = pose == 0 ? 3 : pose == 1 ? -1 : 0;
            int height = width * 4 / 5;
            var image = FigurePictures.Draw(IceQueenFile, width, height, null, 1, FigurePart.Turned(fan), FigurePart.Turned(-fan), FigurePart.Still, FigurePart.Turned(left), FigurePart.Turned(-right), FigurePart.Moved(0, nod));
            if (burning)
            {
                float k = width / 208f;
                var light = new Rgba(255, 255, 255);
                for (int eye = 0; eye < 2; eye++)
                    for (int i = 0; i < 3; i++)
                    {
                        int x = (int)(((eye == 0 ? 99.5f : 106.5f) + i) * k), y = (int)((42 + nod) * k);
                        if (x >= 0 && y >= 0 && x < image.Width && y < image.Height) image[x, y] = light;
                    }
            }
            CryomancerWear(image, worn, 283);
            return image;
        }

        // Shut so hard that it splits: white lines down over the fingers and the wrist, dark along one side.
        static void CryomancerCracks(PixelImage image)
        {
            var white = new Rgba(255, 255, 255);
            var dark = new Rgba(0, 24, 120);
            for (int i = 0; i < 4; i++)
            {
                float x = image.Width * (0.4f + 0.09f * i), y = image.Height * (0.2f + 0.08f * (i & 1));
                int steps = image.Height * (i % 2 == 0 ? 44 : 32) / 100;
                for (int s = 0; s < steps; s++)
                {
                    x += PixelNoise.Value(s / 4, i, 287) < 0.5f ? -0.7f : 0.7f;
                    y += 1;
                    int px = (int)x, py = (int)y;
                    if (px < 0 || py < 0 || px + 1 >= image.Width || py >= image.Height || image[px, py].A == 0) continue;
                    image[px, py] = white;
                    if (image[px + 1, py].A != 0) image[px + 1, py] = dark;
                }
            }
        }

        static void CryomancerWear(PixelImage image, int worn, int seed)
        {
            if (worn <= 0) return;
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                    if (PixelNoise.Value(x / 4, y / 4, seed) * 0.75f + PixelNoise.Value(x, y, seed + 1) * 0.25f < worn * 0.26f) image[x, y] = default;
        }
    }
}
