using System;

namespace Game.Client
{
    // The necromancer's painted figures (Docs/FigureArt.md): the reaper, the king of the dead, the ranks and the skull, chosen
    // by hand and baked. The shapes in SkillFxArt.New.Necromancer.cs still stand in where the files are missing.
    static partial class SkillFxArt
    {
        // Frames of these: one of them, then its pose (0 to 127), how deep it still stands in the earth and how far it is worn.
        public const int PaintReaper = 4096, PaintKing = 8192, PaintRank = 12288, PaintSkull = 16384;

        const string DeathReaperFile = "necro_reaper", DeathKingFile = "necro_king", DeathRankFile = "necro_ranks", DeathSkullFile = "necro_skull";

        // How finely an arm swings from one end to the other, and how far a jaw opens.
        const int DeathSwings = 14, DeathJaws = 4;

        // The eyes alone, alight: they are laid over a figure that is dimmed (DeathEyesAt says where).
        public const int DeathEyes = 127;

        // A skull all of the colour that burns round it.
        const int DeathGhost = 16;

        // The reaper with its scythe between up over its shoulder (-1) and down across the field (1).
        public static int ReaperPose(float swing) => (int)((Math.Clamp(swing, -1, 1) + 1) * 0.5f * DeathSwings + 0.5f);

        // The king with his arms between down on the floor (-1), spread (0) and hauled up (1); his mouth opens with either.
        public static int KingPose(float lift) => ReaperPose(lift);

        public static int SkullPose(float agape, bool ghost = false) => (int)(Math.Clamp(agape, 0, 1) * DeathJaws + 0.5f) + (ghost ? DeathGhost : 0);

        // The ranks at a step of their marching on the spot, their spears so far up (0 to 1).
        public static int RankPose(int step, float up) => (step & 3) + 4 * (int)(Math.Clamp(up, 0, 1) * 3 + 0.5f);

        static string PaintFile(int kind) => kind == PaintReaper ? DeathReaperFile : kind == PaintKing ? DeathKingFile : kind == PaintRank ? DeathRankFile : DeathSkullFile;

        // What stands in for a painted figure whose file is missing.
        static int PaintInstead(int kind) => kind == PaintReaper ? DeathReaper : kind == PaintKing ? DeathKing : kind == PaintRank ? DeathRank : DeathSkull;

        static int PaintHeight(int kind, int width) => FigurePictures.Has(PaintFile(kind)) ? FigurePictures.HeightOf(PaintFile(kind), width) : DeathHeight(PaintInstead(kind), width);

        // The middle of a figure's eyes from its own middle (y up), and the room they are cut out in, in parts of its width.
        static (float X, float Y, float Wide, float Tall) EyesOf(int kind) =>
            kind == PaintReaper ? (0.0354f, 0.1340f, 0.12f, 0.06f) : kind == PaintKing ? (0.0348f, 0.1763f, 0.12f, 0.06f) : (0.0037f, 0.1765f, 0.75f, 0.16f);

        public static (float X, float Y) DeathEyesAt(int kind, int width) => (EyesOf(kind).X * width, EyesOf(kind).Y * width);

        static PixelImage PaintedDeath(Rgba[] r, int size, int frame)
        {
            int kind = frame & ~4095, pose = frame >> 5 & 127, sunk = frame >> 2 & 7, worn = frame & 3, height = PaintHeight(kind, size);
            if (!FigurePictures.Has(PaintFile(kind))) return PaintedInstead(r, size, height, kind, pose, sunk, worn);
            if (pose == DeathEyes) return PaintedEyes(r, size, height, kind);
            // As it was painted for the colour of souls; for another its cloth and its shadows take that colour, its bones do not.
            bool whole = ReferenceEquals(r, Ramp5(FxRamp.Plain)) || kind == PaintSkull && pose >= DeathGhost;
            var ramp = whole ? r : null;
            var image = kind == PaintReaper ? PaintedReaper(ramp, size, height, pose)
                : kind == PaintKing ? PaintedKing(ramp, size, height, pose)
                : kind == PaintRank ? PaintedRanks(ramp, size, height, pose)
                : PaintedSkull(ramp, size, height, pose & (DeathGhost - 1));
            if (!whole && !ReferenceEquals(r, Ramp5(FxRamp.Soul))) Dye(image, r);
            if (kind == PaintReaper || kind == PaintKing) Unhem(image, size / 9);
            if (worn > 0)
                for (int y = 0; y < image.Height; y++)
                    for (int x = 0; x < image.Width; x++)
                        if (PixelNoise.Value(x / 4, y / 4, 271) * 0.75f + PixelNoise.Value(x, y, 272) * 0.25f < worn * 0.27f) image[x, y] = default;
            return Sunk(image, sunk);
        }

        static PixelImage PaintedInstead(Rgba[] r, int size, int height, int kind, int pose, int sunk, int worn)
        {
            if (pose == DeathEyes) return new PixelImage(2, 2);
            float swing = pose * 2f / DeathSwings - 1;
            var image = kind == PaintReaper ? Reaper(r, size, height, swing < -0.4f ? ReaperLifts : swing > 0.4f ? ReaperRight : ReaperLeft, worn)
                : kind == PaintKing ? King(r, size, height, swing < -0.4f ? KingSlams : KingCalls, worn)
                : kind == PaintRank ? Rank(r, size, height, pose & 3, worn)
                : GreatSkull(r, size, height, ((pose & 15) >= 2 ? 1 : 0) + (pose >= DeathGhost ? 4 : 0), worn);
            return Sunk(image, sunk);
        }

        // Where a joint at (x, y) from the one it hangs on goes as that turns.
        static (float X, float Y) Swung(float x, float y, float degrees)
        {
            float cos = (float)Math.Cos(degrees * Math.PI / 180), sin = (float)Math.Sin(degrees * Math.PI / 180);
            return (x * cos - y * sin - x, x * sin + y * cos - y);
        }

        static PixelImage PaintedReaper(Rgba[] ramp, int size, int height, int pose)
        {
            float swing = pose * 2f / DeathSwings - 1, raised = Math.Max(0, -swing), cut = Math.Max(0, swing);
            // The fist goes with the arm, the scythe with the fist, and turns in it; the other hand goes against them.
            float arm = 17 * raised - 13 * cut, bob = 1.5f * cut - 1.5f * raised, jaw = 3 * Math.Max(raised, cut);
            var fist = Swung(-19.6f, -11.6f, arm);
            return FigurePictures.Draw(DeathReaperFile, size, height, ramp, 1,
                FigurePart.Moved(0, bob), FigurePart.Moved(0, bob), FigurePart.Moved(0, bob + jaw), FigurePart.Moved(0, bob), new FigurePart(0, bob, 9 * cut - 26 * raised),
                new FigurePart(fist.X, fist.Y + bob, 36 * cut - 21 * raised), new FigurePart(0, bob, arm));
        }

        static PixelImage PaintedKing(Rgba[] ramp, int size, int height, int pose)
        {
            float lift = pose * 2f / DeathSwings - 1, up = Math.Max(0, lift), down = Math.Max(0, -lift);
            float arm = 17 * up - 46 * down, hand = 12 * up - 74 * down, bob = 3 * down - 2 * up, jaw = 4.5f * Math.Max(up, down);
            var left = Swung(-31.5f, 5.7f, arm);
            var right = Swung(24.6f, 5.5f, -arm);
            return FigurePictures.Draw(DeathKingFile, size, height, ramp, 1,
                FigurePart.Moved(0, bob), new FigurePart(left.X, left.Y + bob, arm + hand), new FigurePart(right.X, right.Y + bob, -arm - hand),
                new FigurePart(0, bob, arm), new FigurePart(0, bob, -arm), FigurePart.Moved(0, bob), FigurePart.Moved(0, bob + jaw), FigurePart.Moved(0, bob));
        }

        // One after another they come down on their heels; all their spears go up together.
        static PixelImage PaintedRanks(Rgba[] ramp, int size, int height, int pose)
        {
            var stand = new FigurePart[10];
            for (int i = 0; i < 5; i++)
            {
                float step = ((pose & 3) + i) % 4 == 0 ? -1 : 0;
                stand[2 * i] = FigurePart.Moved(0, step);
                stand[2 * i + 1] = FigurePart.Moved(0, step - 1.6f * (pose >> 2) + ((i + pose) % 3 == 0 ? 0.5f : 0));
            }
            return FigurePictures.Draw(DeathRankFile, size, height, ramp, 1, stand);
        }

        static PixelImage PaintedSkull(Rgba[] ramp, int size, int height, int agape)
        {
            float open = agape / (float)DeathJaws;
            return FigurePictures.Draw(DeathSkullFile, size, height, ramp, 1, open > 0 ? FigurePart.Moved(0, 5 * open) : FigurePart.Still, FigurePart.Moved(0, 13 * open), FigurePart.Moved(0, -1.5f * open), FigurePart.Moved(0, -1.5f * open));
        }

        static PixelImage PaintedEyes(Rgba[] r, int size, int height, int kind)
        {
            FigurePart gone = FigurePart.Gone, still = FigurePart.Still;
            var all = kind == PaintReaper ? FigurePictures.Draw(DeathReaperFile, size, height, null, 1, gone, gone, gone, still, gone, gone, gone)
                : kind == PaintKing ? FigurePictures.Draw(DeathKingFile, size, height, null, 1, gone, gone, gone, gone, gone, gone, gone, still)
                : FigurePictures.Draw(DeathSkullFile, size, height, null, 1, gone, gone, gone, still);
            var at = EyesOf(kind);
            int wide = 2 * (int)(at.Wide * size / 2 + 1), tall = 2 * (int)(at.Tall * size / 2 + 1), left = (int)Math.Round(size / 2f + at.X * size - wide / 2f), top = (int)Math.Round(height / 2f - at.Y * size - tall / 2f);
            var image = new PixelImage(wide, tall);
            for (int y = 0; y < tall; y++)
                for (int x = 0; x < wide; x++)
                {
                    int px = left + x, py = top + y;
                    if (px < 0 || py < 0 || px >= size || py >= height || all[px, py].A == 0) continue;
                    // Brightest in the middle of what is lit.
                    bool edge = px == 0 || py == 0 || px == size - 1 || py == height - 1 || all[px - 1, py].A == 0 || all[px + 1, py].A == 0 || all[px, py - 1].A == 0 || all[px, py + 1].A == 0;
                    image[x, y] = r[edge ? 1 : 0];
                }
            return image;
        }

        // What is blue or green in it goes over to the ramp at the lightness it had; what is ivory stays bone.
        static void Dye(PixelImage image, Rgba[] ramp)
        {
            static float Light(Rgba c) => c.R * 0.3f + c.G * 0.59f + c.B * 0.11f;
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    var c = image[x, y];
                    if (c.A == 0 || c.R >= c.G || c.B + 40 < c.R) continue;
                    float light = Light(c);
                    int k = ramp.Length - 1;
                    while (k > 0 && Light(ramp[k - 1]) <= light) k--;
                    var to = k == 0 ? ramp[0] : k == ramp.Length - 1 && light < Light(ramp[k]) ? ramp[k].Scale(light / Math.Max(1, Light(ramp[k])))
                        : ramp[k].Mix(ramp[k - 1], (light - Light(ramp[k])) / Math.Max(1, Light(ramp[k - 1]) - Light(ramp[k])));
                    image[x, y] = c.Mix(to, 0.85f);
                }
        }

        // The straight edge a figure was cut off along at the bottom comes apart in tatters.
        static void Unhem(PixelImage image, int rows)
        {
            for (int y = Math.Max(0, image.Height - rows); y < image.Height; y++)
            {
                float down = (y - image.Height + rows + 1f) / rows;
                for (int x = 0; x < image.Width; x++)
                    if (PixelNoise.Value(x / 5, 0, 281) * 0.7f + PixelNoise.Value(x / 2, y / 6, 282) * 0.3f < down * 0.95f) image[x, y] = default;
            }
        }
    }
}
