using System;

namespace Game.Client
{
    // The warrior's painted knight (Docs/FigureArt.md): the one chosen by hand and baked, his great sword stood point down
    // under both his hands, where the knight in SkillFxArt.New.Warrior.cs was. That one still stands in where the file is
    // missing.
    static partial class SkillFxArt
    {
        const string WarKnightFile = "warrior_knight";

        // How far into what he does: guarding and pointing, the sword lifted off the floor between his hands (0 planted, as
        // painted, to 7); raising, it swung up over his shoulder in one hand, the other fist on his breast.
        public const int WarKnightSteps = 8;

        // How much wider and taller than the knight himself the picture of him with his sword up is, and where he stands in
        // it: that much of his width to the left of its middle, and that much below it.
        const float WarRaisedRoom = 1.3f;
        public const float WarRaisedLeft = 0.12f, WarRaisedLow = 0.13f;

        public static bool WarPainted => FigurePictures.Has(WarKnightFile);

        public static int WarKnightFrame(int pose, bool left, int worn, int step) =>
            WarFrame(WarKnight + pose + (left ? 4 : 0), worn, WarPainted ? step : 0);

        public static int WarKnightTall(int width) => FigurePictures.HeightOf(WarKnightFile, width);
        public static int WarKnightRoom(int pose, int width) => pose == KnightRaises ? 2 * (int)(width * WarRaisedRoom / 2) : width;

        static PixelImage WarPaintedKnight(Rgba[] r, int width, int pose, bool left, int worn, int step)
        {
            // His own steel is the painting's own colours; any other ramp is laid over it.
            var ramp = ReferenceEquals(r, Ramp5(FxRamp.Steel)) ? null : r;
            float u = step / (WarKnightSteps - 1f), blown = 1.6f * u;
            PixelImage image;
            if (pose == KnightRaises)
            {
                // The figure's own pixels: its elbow, and the hand on the end of the arm that turns about it.
                float dx = -WarRaisedLeft * 224, dy = WarRaisedLow * 224, turn = 112 * u, a = turn * (float)Math.PI / 180;
                float ex = dx + 9 * u, ey = dy - 15 * u, handX = 50 * (1 - (float)Math.Cos(a)), handY = -50 * (float)Math.Sin(a);
                image = FigurePictures.Draw(WarKnightFile, width, 2 * (int)(WarKnightTall(width) / 2f), ramp, 1 / WarRaisedRoom,
                    new FigurePart(dx, dy, blown), new FigurePart(dx, dy, -blown), FigurePart.Moved(dx, dy), new FigurePart(dx, dy - 1.5f * u, 4 * u),
                    new FigurePart(ex + handX, ey + handY, -138 * u), new FigurePart(dx, dy - 5 * u, -16 * u), new FigurePart(ex, ey, turn));
            }
            else
            {
                float lift = 32 * u;
                image = FigurePictures.Draw(WarKnightFile, width, WarKnightTall(width), ramp, 1,
                    FigurePart.Turned(blown), FigurePart.Turned(-blown), FigurePart.Still, FigurePart.Moved(0, 1.5f - 3 * u),
                    FigurePart.Moved(0, -lift), new FigurePart(0, -0.6f * lift, -14 * u), new FigurePart(0, -0.6f * lift, 14 * u));
            }
            // He is cut off at the knees: there he goes thin, and is gone.
            int foot = image.Height, fade = image.Height / 7;
            for (int y = foot - fade; y < foot; y++)
                for (int x = 0; x < image.Width; x++)
                    if (Noise(x / 2, y / 2, 274) < (y - foot + fade + 1f) / fade) image[x, y] = default;
            Break(image, Ramp5(FxRamp.Gold), worn, 10, 7);
            if (!left) return image;
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width / 2; x++) (image[x, y], image[image.Width - 1 - x, y]) = (image[image.Width - 1 - x, y], image[x, y]);
            return image;
        }
    }
}
