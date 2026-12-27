namespace Game.Client
{
    // The berserker's painted beast (Docs/FigureArt.md): a head and a lower jaw, chosen by hand and baked, where the shapes
    // in SkillFxArt.New.Berserker.cs were. Those still stand in where the file is missing.
    static partial class SkillFxArt
    {
        const string BersBeastFile = "bers_beast";
        // How many steps the mouth opens in, and how far the jaw drops in all, as a share of the width.
        public const int BersGapes = 5;
        public const float BersDrop = 0.27f;
        // The edge of the upper teeth under the middle of the picture, as a share of the width.
        public const float BersTeeth = 0.126f;

        public static bool BersPainted => FigurePictures.Has(BersBeastFile);

        static PixelImage BersPaintedBeast(Rgba[] r, int width, int gape, int worn)
        {
            float drop = 192 * BersDrop * gape / BersGapes;
            var image = FigurePictures.Draw(BersBeastFile, width, FigurePictures.HeightOf(BersBeastFile, width), null, 1,
                FigurePart.Still, FigurePart.Still, FigurePart.Moved(0, drop));
            BersRun(image, r, worn);
            return image;
        }
    }
}
