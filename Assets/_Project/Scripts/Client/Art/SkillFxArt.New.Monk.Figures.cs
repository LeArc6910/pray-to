using System;

namespace Game.Client
{
    // The monk's painted figures (Docs/FigureArt.md): the six armed guardian, the fist, the open palm and the monk's own shape
    // in six stances, chosen by hand and baked, where the shapes in SkillFxArt.New.Monk.cs were. Those still stand in where
    // the files are missing.
    static partial class SkillFxArt
    {
        const string MonkGodFile = "monk_guardian", MonkFistFile = "monk_fist", MonkPalmFile = "monk_palm", MonkStanceFile = "monk_stance";

        public static bool MonkPainted => FigurePictures.Has(MonkGodFile) && FigurePictures.Has(MonkFistFile) && FigurePictures.Has(MonkPalmFile) && FigurePictures.Has(MonkStanceFile);

        static bool MonkFigureArt(ref PixelImage image, int size, int frame)
        {
            if (!MonkPainted) return false;
            int kind = frame & ~63, spent = frame & 3;
            if (kind == MonkGod) image = MonkPaintedGuardian(size, frame & 3, (frame & 4) != 0, frame >> 3 & 3);
            else if (kind == MonkFist)
            {
                // Painted with its thumb to the right.
                image = FigurePictures.Draw(MonkFistFile, size, size * 9 / 10, null, 1);
                if ((frame & 4) == 0) image = MonkTurnedOver(image);
                MonkWear(image, spent, 271);
            }
            else if (kind == MonkPalm)
            {
                image = FigurePictures.Draw(MonkPalmFile, size * 86 / 100, size, null, 1);
                MonkWear(image, spent, 273);
            }
            else if (kind == MonkStance)
            {
                // One stance out of the six in the file, all of them painted facing right.
                var stand = new FigurePart[6];
                for (int i = 0; i < stand.Length; i++) stand[i] = i == Math.Min(frame >> 2 & 7, 5) ? FigurePart.Still : FigurePart.Gone;
                image = FigurePictures.Draw(MonkStanceFile, size * 110 / 100, size, null, 1, stand);
                if ((frame & 32) != 0) image = MonkTurnedOver(image);
                MonkWear(image, spent, 275);
            }
            else return false;
            return true;
        }

        // The arms do it: gathered in, or one side's three driven out while the other's draw back, or all six. Alight, the ring
        // of fire leaps and the eyes burn.
        static PixelImage MonkPaintedGuardian(int width, int pose, bool burning, int worn)
        {
            int height = width * 74 / 100;
            var stand = new FigurePart[8];
            stand[0] = burning ? new FigurePart(0, -4, 5) : new FigurePart(0, 0, pose == 1 ? -4 : pose == 2 ? 4 : 0);
            for (int side = 0; side < 2; side++)
            {
                bool driven = (pose & (side == 0 ? 1 : 2)) != 0;
                int way = side == 0 ? 1 : -1;
                stand[1 + side] = driven ? new FigurePart(-5 * way, -3, -20 * way) : FigurePart.Turned((pose == 0 ? 8 : 16) * way);
                stand[3 + side] = driven ? new FigurePart(-9 * way, -2, 12 * way) : FigurePart.Turned((pose == 0 ? -20 : -12) * way);
                stand[5 + side] = driven ? new FigurePart(-8 * way, -2, 24 * way) : FigurePart.Turned((pose == 0 ? -24 : -12) * way);
            }
            var image = FigurePictures.Draw(MonkGodFile, width, height, null, 1, stand);
            if (burning)
            {
                float k = width / 240f;
                var light = new Rgba(255, 250, 200);
                for (int eye = 0; eye < 2; eye++)
                    for (int i = 0; i < 5; i++)
                        for (int j = 0; j < 2; j++)
                        {
                            int x = (int)(((eye == 0 ? 110.5f : 124) + i) * k), y = (int)((62.5f + j) * k);
                            if (x >= 0 && y >= 0 && x < image.Width && y < image.Height) image[x, y] = light;
                        }
            }
            // It has no feet: it stands out of the air, going to nothing below the knees.
            int fade = Math.Max(4, height / 7);
            for (int y = height - fade; y < height; y++)
                for (int x = 0; x < width; x++)
                    if (PixelNoise.Value(x / 5, y / 3, 277) * 0.7f + PixelNoise.Value(x, y, 278) * 0.3f < (y - height + fade + 1) / (float)fade * 0.95f) image[x, y] = default;
            MonkWear(image, worn, 269);
            return image;
        }

        static PixelImage MonkTurnedOver(PixelImage image)
        {
            var other = new PixelImage(image.Width, image.Height);
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++) other[x, y] = image[image.Width - 1 - x, y];
            return other;
        }

        static void MonkWear(PixelImage image, int worn, int seed)
        {
            if (worn <= 0) return;
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                    if (PixelNoise.Value(x / 4, y / 4, seed) * 0.75f + PixelNoise.Value(x, y, seed + 1) * 0.25f < worn * 0.26f) image[x, y] = default;
        }
    }
}
