using System;

namespace Game.Client
{
    // The fire mage's painted firebirds (Docs/FigureArt.md): one standing with its wings out and one seen from above in
    // flight, chosen by hand and baked, where the shapes in SkillFxArt.New.FireMage.cs were. Those still stand in where a
    // file is missing.
    static partial class SkillFxArt
    {
        const string FirePhoenixFile = "fire_phoenix", FireSoarFile = "fire_soar";

        // How the wings are held, in steps: the standing bird's from raised (0) over spread (4) and struck down (10) to
        // folded about it (15), the flying one's from reaching forward (0) to swept back (15).
        public const int FireWingSteps = 16;

        public static int FireWing(int kind, int step, int spent)
        {
            step = Math.Clamp(step, 0, FireWingSteps - 1);
            return kind + (step & 3) + 16 * (step >> 2) + 4 * Math.Clamp(spent, 0, 3);
        }

        // The class's own fire is the painting's own colours; any other ramp is laid over it.
        static Rgba[] FirePaint(Rgba[] r) => ReferenceEquals(r, Ramp5(FxRamp.Fire)) ? null : r;

        // Square, so that raised and folded wings have room above and below.
        static PixelImage FireStanding(Rgba[] r, int width, int step, int spent)
        {
            if (!FigurePictures.Has(FirePhoenixFile)) return Firebird(r, width, step < 3 ? 0 : step < 7 ? 1 : step < 12 ? 2 : 3, spent);
            float down = -26 + 7.3f * step, lift = step <= 10 ? -1.1f * (step - 4) : -6.6f + 2 * (step - 10);
            // The body rises as the wings press down, the tail trailing after it.
            var image = FigurePictures.Draw(FirePhoenixFile, width, width, FirePaint(r), 0.94f,
                new FigurePart(0, 0.4f * lift, 1.1f * (step - 4)), new FigurePart(0, lift, -down), new FigurePart(0, lift, down), FigurePart.Moved(0, lift));
            Eaten(image, spent, 0);
            return image;
        }

        // Its head to the right; smaller in its room, which a wing held straight out overreaches.
        static PixelImage FireFlying(Rgba[] r, int size, int step, int spent)
        {
            if (!FigurePictures.Has(FireSoarFile)) return Soaring(r, size, step < 5 ? 0 : step < 10 ? 1 : 2, spent);
            float back = -9 + 4.2f * step;
            var image = FigurePictures.Draw(FireSoarFile, size, size, FirePaint(r), 0.86f,
                new FigurePart(-0.5f * step, 0, step < 8 ? step - 4 : 12 - step), FigurePart.Turned(-back), FigurePart.Turned(back), FigurePart.Still);
            Eaten(image, spent, 1);
            return image;
        }
    }
}
