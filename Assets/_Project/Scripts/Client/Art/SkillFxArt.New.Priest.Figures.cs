using System;

namespace Game.Client
{
    // The priest's painted figures (Docs/FigureArt.md): the hooded angel and the wings alone, chosen by hand and baked,
    // where the shapes in SkillFxArt.New.Priest.cs were. Those still stand in where the files are missing.
    static partial class SkillFxArt
    {
        const string PriestAngelFile = "priest_angel", PriestWingsFile = "priest_wings";

        public static bool PriestPainted => FigurePictures.Has(PriestAngelFile) && FigurePictures.Has(PriestWingsFile);

        // The variant for a pose between the four, in quarters of a step; without the painted ones, the nearest of the four.
        public static int PriestPose(float pose)
        {
            int quarters = Math.Clamp((int)Math.Round(pose * 4), 0, 12);
            return PriestPainted ? quarters >> 2 | (quarters & 3) << 4 : quarters + 2 >> 2;
        }

        // Between the four that are given: one for each pose.
        static float PriestAt(float pose, float a, float b, float c, float d) =>
            pose < 1 ? a + (b - a) * pose : pose < 2 ? b + (c - b) * (pose - 1) : c + (d - c) * Math.Min(1, pose - 2);

        // Its arms and wings lifted from hanging down to thrown up; it bows its head while it is shut.
        static PixelImage PriestPaintedAngel(Rgba[] r, int width, float pose, int worn)
        {
            float wing = PriestAt(pose, -32, -15, 0, 13), inward = PriestAt(pose, 9, 4, 0, 0), arm = PriestAt(pose, -34, -20, 0, 52), bow = PriestAt(pose, 5, 2, 0, -2);
            var image = FigurePictures.Draw(PriestAngelFile, width, (int)(width * PriestAngelTall), ReferenceEquals(r, Ramp5(FxRamp.Holy)) ? null : r, 1,
                new FigurePart(inward, 0, wing), new FigurePart(-inward, 0, -wing), FigurePart.Still, FigurePart.Turned(arm), FigurePart.Turned(-arm), FigurePart.Moved(0, bow), FigurePart.Moved(0, bow * 1.4f));
            // Its robe does not end in a line: it runs out in tongues, the longest in the middle, and into dust.
            float middle = width * 0.5f, reach = width * 0.14f;
            int foot = image.Height - 1;
            for (int x = (int)(middle - reach); x <= middle + reach; x++)
            {
                float off = Math.Abs(x - middle) / reach, at = x * 256f / width / 9;
                float tongue = Math.Abs(at - (float)Math.Floor(at) - 0.5f) * 2, deep = Noise((int)at, 3, 263);
                float cut = image.Height * (0.02f + 0.12f * off * off + (0.06f + 0.08f * deep) * tongue);
                for (int y = foot; y >= 0 && y > foot - cut * 1.6f; y--)
                    if (y > foot - cut || Noise(x, y, 264) < 0.4f) image[x, y] = default;
            }
            PriestWear(image, worn);
            return image;
        }

        // From standing up shut, through a full spread, to thrown up; the long feathers at the tips lag behind and fan out.
        static PixelImage PriestPaintedWings(Rgba[] r, int width, float pose, int worn)
        {
            float wing = PriestAt(pose, 30, 13, -17, 5), tips = PriestAt(pose, 4, 0, -10, 1), y = PriestAt(pose, 9, 4, 0, 4);
            // The tips ride on the wing: where its turning takes the place they hang from.
            float a = wing * (float)Math.PI / 180, cos = (float)Math.Cos(a), sin = (float)Math.Sin(a), dx = -205 / 4.883f, dy = -270 / 4.883f;
            float mx = dx * cos - dy * sin - dx, my = dx * sin + dy * cos - dy + y;
            var image = FigurePictures.Draw(PriestWingsFile, width, (int)(width * PriestSpanTall), ReferenceEquals(r, Ramp5(FxRamp.Holy)) ? null : r, 0.88f,
                new FigurePart(mx, my, wing + tips), new FigurePart(-mx, my, -wing - tips), new FigurePart(0, y, wing), new FigurePart(0, y, -wing));
            PriestWear(image, worn);
            return image;
        }

        static void PriestWear(PixelImage image, int worn)
        {
            if (worn <= 0) return;
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                    if (Flaked(x, y, worn)) image[x, y] = default;
        }
    }
}
