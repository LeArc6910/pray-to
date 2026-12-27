using System;

namespace Game.Client
{
    // The samurai's painted figures (Docs/FigureArt.md): the old warrior seated in full armour with the blade across the
    // knees, and the swallow, chosen by hand and baked. Where the files are missing the shapes in SkillFxArt.New.Samurai.cs
    // still stand in. The warrior never rises: the arm and the blade do all of it, and on the click the blade is home again.
    static partial class SkillFxArt
    {
        const string SamWarriorFile = "samurai_warrior", SamSwallowFile = "samurai_swallow";

        public static bool SamPainted => FigurePictures.Has(SamWarriorFile) && FigurePictures.Has(SamSwallowFile);

        // The painted warrior, a kind of its own (SamFrame's `left` is its sash swung the other way): the blade at rest across
        // the knees, swept across the breast, held up, and drawn back behind the shoulder.
        public const int SamArmour = 640;
        public const int SamRests = 0, SamSweeps = 1, SamLifts = 2, SamDrawsBack = 3;

        // The picture's own pixels to the baked figure's, and from the elbow to the fist.
        const float SamBaked = 264f / 1530, SamFistX = -50, SamFistY = 133;

        static PixelImage SamuraiArmour(Rgba[] r, int w, int h, int pose, int worn, bool lit, bool swung)
        {
            float bend = pose == SamLifts ? 34 : pose == SamDrawsBack ? 74 : 0, turn = pose == SamSweeps ? -27 : pose == SamLifts ? -104 : pose == SamDrawsBack ? -130 : 0;
            FigurePart blade = FigurePart.Still, end = FigurePart.Still;
            if (pose != SamRests)
            {
                // The hilt goes where the fist is: the elbow at (365, 512), the hilt's middle at (205, 622).
                float cos = (float)Math.Cos(bend * Math.PI / 180), sin = (float)Math.Sin(bend * Math.PI / 180);
                blade = new FigurePart((160 + SamFistX * cos - SamFistY * sin) * SamBaked, (-110 + SamFistX * sin + SamFistY * cos) * SamBaked, turn);
                end = FigurePart.Gone;
            }
            var image = FigurePictures.Draw(SamWarriorFile, w, h, null, 1, FigurePart.Still, FigurePart.Turned(swung ? 5 : -2), end, blade, FigurePart.Turned(bend));
            if (lit)
            {
                // Awake: two thin lights in the dark under the helmet.
                int long_ = Math.Max(3, w / 56), y = (int)(h / 2f - 0.122f * w);
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < long_; i++)
                    {
                        int x = (int)(w / 2f + 0.001f * w) + side * (int)(0.009f * w + 1 + i);
                        image[x, y - (i * 2 >= long_ ? 1 : 0)] = r[i == long_ - 1 ? 2 : 0];
                    }
            }
            SamWear(image, worn);
            return image;
        }

        // Wings: spread, half drawn in, swept back.
        static PixelImage SamuraiPaintedSwallow(int w, int h, int variant, int worn)
        {
            float back = variant == 0 ? 0 : variant == 1 ? 20 : 44;
            var image = FigurePictures.Draw(SamSwallowFile, w, h, null, 1, FigurePart.Turned(-back), FigurePart.Still, FigurePart.Turned(back * 0.8f));
            SamWear(image, worn);
            return image;
        }

        static void SamWear(PixelImage image, int worn)
        {
            if (worn <= 0) return;
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                    if (SamGone(x, y, worn)) image[x, y] = default;
        }
    }
}
