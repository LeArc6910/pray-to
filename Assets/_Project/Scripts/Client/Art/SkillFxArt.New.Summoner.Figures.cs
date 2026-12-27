using System;

namespace Game.Client
{
    // The summoner's painted beasts (Docs/FigureArt.md): the king, the guardian, the wolf, the one that runs and the spirit
    // that flies, chosen by hand and baked. The shapes in SkillFxArt.New.Summoner.cs stand in where the files are missing.
    static partial class SkillFxArt
    {
        // Frames of these: one of them, its pose (0 to 127), then how it is there: whole, worn (1 to 3), or still so deep in
        // the door it climbs out of (4 to 22).
        public const int PaintBeastKing = 4096, PaintBeastGuard = 8192, PaintBeastWolf = 12288, PaintBeastRun = 16384, PaintBeastWraith = 20480;

        // How many depths a beast climbs out of the floor through.
        const int BeastDepths = 18;

        // A paw: down, lifted, lifted high, struck across.
        public const int PawDown = 0, PawUp = 1, PawHigh = 2, PawStruck = 3;

        public static int BeastFrame(int kind, int pose, int worn = 0) => kind | (pose & 127) << 5 | Math.Clamp(worn, 0, 3);

        // The same, up out of the floor by a share of its height.
        public static int BeastRising(int kind, int pose, float up) => up >= 1 ? BeastFrame(kind, pose) : kind | (pose & 127) << 5 | 4 + (int)((1 - Math.Clamp(up, 0, 1)) * BeastDepths);

        // Facing us: a paw each, how loud the roar (0 to 3), and the breath.
        public static int BeastPose(int left, int right, int roar, bool breath = false) => (left & 3) | (right & 3) << 2 | Math.Clamp(roar, 0, 3) << 4 | (breath ? 64 : 0);

        // From the side: which of four steps, and which way.
        public static int BeastStep(int step, bool left) => (step & 3) | (left ? 4 : 0);

        public static bool BeastsPainted => FigurePictures.Has("summoner_king");

        static string BeastFile(int kind) => kind == PaintBeastKing ? "summoner_king" : kind == PaintBeastGuard ? "summoner_guard" : kind == PaintBeastWolf ? "summoner_wolf"
            : kind == PaintBeastRun ? "summoner_run" : "summoner_wraith";

        static int BeastInstead(int kind) => kind == PaintBeastKing ? CallKing : kind == PaintBeastGuard ? CallGuard : kind == PaintBeastWolf ? CallWolf : kind == PaintBeastRun ? CallRun : CallWraith;

        public static int BeastHeight(int kind, int width) => FigurePictures.Has(BeastFile(kind)) ? FigurePictures.HeightOf(BeastFile(kind), width)
            : kind == PaintBeastRun ? 2 * (width * 3 / 10) : kind == PaintBeastWraith ? width : 2 * (width * 3 / 8);

        // How tall what is up of it is, as BeastRising cuts it.
        public static int BeastTall(int kind, int width, float up)
        {
            int height = BeastHeight(kind, width), deep = up >= 1 ? 0 : 1 + (int)((1 - Math.Clamp(up, 0, 1)) * BeastDepths);
            return Math.Max(2, 2 * (height * (BeastDepths + 1 - deep) / (2 * (BeastDepths + 1))));
        }

        // The eyes from the middle of the picture (y up), and half of what is between them, in parts of its width.
        public static (float X, float Y, float Apart) BeastEyes(int kind) =>
            kind == PaintBeastKing ? (0.0165f, 0.1406f, 0.039f) : kind == PaintBeastGuard ? (0.003f, 0.161f, 0.071f) : (0.003f, 0.185f, 0.065f);

        static PixelImage PaintedBeast(Rgba[] r, int size, int frame)
        {
            int kind = frame & ~4095, pose = frame >> 5 & 127, there = frame & 31, worn = there < 4 ? there : 0, height = BeastHeight(kind, size);
            string file = BeastFile(kind);
            if (!FigurePictures.Has(file)) return Climbed(BeastStandIn(r, size, kind, pose, worn), there);
            // Each keeps the colours it was painted in where the skill burns in its own colour. The king and the runner do always.
            var own = Ramp5(kind == PaintBeastGuard ? FxRamp.Gold : kind == PaintBeastWolf ? FxRamp.Fire : FxRamp.Spirit);
            bool always = (kind == PaintBeastKing || kind == PaintBeastRun) && !ReferenceEquals(r, Ramp5(FxRamp.Plain));
            var ramp = always || ReferenceEquals(r, own) ? null : r;
            var image = kind == PaintBeastRun ? PaintedRun(ramp, size, height, pose & 3)
                : kind == PaintBeastWraith ? PaintedWraith(ramp, size, height, pose & 3)
                : PaintedFacing(file, ramp, size, height, kind, pose);
            // The runner turns round. The flier is turned by its heading, so what goes left is laid on its back first.
            if ((kind == PaintBeastRun || kind == PaintBeastWraith) && (pose & 4) != 0) image = kind == PaintBeastRun ? Mirrored(image, true) : Mirrored(image, false);
            if (worn > 0)
                for (int y = 0; y < image.Height; y++)
                    for (int x = 0; x < image.Width; x++)
                        if (PixelNoise.Value(x / 4, y / 4, 273) * 0.75f + PixelNoise.Value(x, y, 274) * 0.25f < worn * 0.25f) image[x, y] = default;
            return Climbed(image, there);
        }

        static PixelImage BeastStandIn(Rgba[] r, int size, int kind, int pose, int worn)
        {
            int left = pose & 3, right = pose >> 2 & 3, roar = pose >> 4 & 3;
            PixelImage image = null;
            SummonerArt(ref image, r, size, kind == PaintBeastRun ? CallFrame(CallRun, pose, worn) + ((pose & 4) != 0 ? 16 : 0)
                : kind == PaintBeastWraith ? CallFrame(CallWraith, (pose & 1) + ((pose & 4) != 0 ? 2 : 0), worn)
                : KingFrame(BeastInstead(kind), roar > 0 ? 3 : left == PawUp || left == PawHigh ? 1 : right == PawUp || right == PawHigh ? 2 : 0, worn));
            return image;
        }

        // What of it is above the floor.
        static PixelImage Climbed(PixelImage image, int there)
        {
            if (there < 4) return image;
            int deep = there - 3;
            var up = new PixelImage(image.Width, Math.Max(2, 2 * (image.Height * (BeastDepths + 1 - deep) / (2 * (BeastDepths + 1)))));
            for (int y = 0; y < up.Height; y++) for (int x = 0; x < image.Width; x++) up[x, y] = image[x, y];
            return up;
        }

        static PixelImage Mirrored(PixelImage image, bool across)
        {
            var other = new PixelImage(image.Width, image.Height);
            for (int y = 0; y < image.Height; y++) for (int x = 0; x < image.Width; x++) other[x, y] = across ? image[image.Width - 1 - x, y] : image[x, image.Height - 1 - y];
            return other;
        }

        // Out and up from the shoulder, or in across the chest. side: which way out is for it (1 the paw on the left).
        static FigurePart BeastPaw(int paw, int side, float bob, bool heavy)
        {
            float turn = paw == PawUp ? 26 : paw == PawHigh ? (heavy ? 48 : 62) : paw == PawStruck ? (heavy ? -20 : -26) : 0;
            float lift = paw == PawUp ? -5 : paw == PawHigh ? -11 : paw == PawStruck ? -4 : 0, near = paw == PawStruck ? 6 : paw == PawHigh ? -3 : 0;
            return new FigurePart(side * near, lift + (paw == PawDown ? 0 : bob), side * turn);
        }

        static PixelImage PaintedFacing(string file, Rgba[] ramp, int size, int height, int kind, int pose)
        {
            int roar = pose >> 4 & 3;
            bool heavy = kind == PaintBeastGuard;
            float breath = (pose & 64) != 0 ? 1.4f : 0, head = breath - (roar == 0 ? 0 : 1.5f * roar);
            FigurePart left = BeastPaw(pose & 3, 1, breath, heavy), right = BeastPaw(pose >> 2 & 3, -1, breath, heavy);
            // The king has a face for it. The others let the jaw down.
            if (kind == PaintBeastKing)
                return FigurePictures.Draw(file, size, height, ramp, 1, FigurePart.Turned(roar > 0 ? 5 * roar - 4 : 2.5f * breath), FigurePart.Still, left, right,
                    roar > 0 ? FigurePart.Gone : FigurePart.Moved(0, head), roar > 0 ? FigurePart.Moved(0, head) : FigurePart.Gone);
            float jaw = (heavy ? 2.4f : 3.2f) * roar;
            return FigurePictures.Draw(file, size, height, ramp, 1, FigurePart.Still, left, right, FigurePart.Moved(0, head), FigurePart.Moved(0, head + jaw));
        }

        // Gathered, pushed off, stretched, landing. The tail streams after what the back does.
        static PixelImage PaintedRun(Rgba[] ramp, int size, int height, int step)
        {
            FigurePart still = FigurePart.Still, gone = FigurePart.Gone;
            var tail = step == 0 ? new FigurePart(3, 5, 9) : step == 1 ? FigurePart.Turned(-4) : step == 2 ? FigurePart.Turned(-9) : FigurePart.Turned(3);
            return FigurePictures.Draw("summoner_run", size, height, ramp, 1, tail, step == 3 ? still : gone, step == 0 ? still : gone, step == 1 ? still : gone, step == 2 ? still : gone);
        }

        // Its hind end streams out behind it, the flames on its back beat, and it snaps.
        static PixelImage PaintedWraith(Rgba[] ramp, int size, int height, int step)
        {
            float beat = step == 0 ? -1 : step == 2 ? 1 : 0, late = step == 1 ? -1 : step == 3 ? 1 : 0;
            return FigurePictures.Draw("summoner_wraith", size, height, ramp, 1, new FigurePart(-1.5f * beat, beat, 2.6f * beat), FigurePart.Turned(24 + 11 * late), FigurePart.Still,
                FigurePart.Turned(step == 3 ? -20 : step == 2 ? -9 : 4 * late));
        }
    }
}
