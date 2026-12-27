using System;

namespace Game.Client
{
    // The druid's painted wood (Docs/FigureArt.md): the old oak and what it was before, the wolf that howls and the one that
    // snaps, the bear, the great paw, the dragon and its wing, chosen by hand and baked. The shapes in SkillFxArt.New.Druid.cs
    // stand in where the files are missing.
    static partial class SkillFxArt
    {
        // Frames of these: one of them, its pose (0 to 63), whether it is turned round (64), then how it is there: whole,
        // worn (1 to 3), or still so deep in the floor it comes out of (4 to 19).
        public const int WoodOak = 4096, WoodHowl = 8192, WoodBite = 12288, WoodBear = 16384, WoodPaw = 20480, WoodDragon = 24576, WoodWing = 28672;

        // How many depths it comes out of the floor through.
        const int WoodDepths = 15;

        // The oak: a stump, then a young tree, then the old one, the last two with their mouth shut or open; and how it sways.
        public const int OakStump = 0, OakYoung = 1, OakYoungCalls = 2, OakOld = 3, OakOldCalls = 4;

        // The wolf that snaps: growling, open, wide, shut on something.
        public const int BiteGrowl = 0, BiteOpen = 1, BiteWide = 2, BiteShut = 3;

        // The bear's arms: as it stands, drawn up higher, on the way down, down across its front.
        public const int BearHigh = 0, BearHigher = 1, BearFalling = 2, BearDown = 3;

        // The dragon: watching, breathing in, roaring, drawn back, pouring down what it breathes.
        public const int DragonStill = 0, DragonDraws = 1, DragonRoars = 2, DragonBack = 3, DragonPours = 4;

        public static bool WoodPainted => FigurePictures.Has("druid_oak");

        public static int WoodFrame(int kind, int pose, bool turned = false, int worn = 0) => kind | (pose & 63) << 5 | (turned ? 64 << 5 : 0) | Math.Clamp(worn, 0, 3);

        // The same, up out of the floor by a share of its height.
        public static int WoodRising(int kind, int pose, bool turned, float up) => up >= 1 ? WoodFrame(kind, pose, turned) : WoodFrame(kind, pose, turned) | 4 + (int)((1 - Math.Clamp(up, 0, 1)) * WoodDepths);

        public static int OakPose(int grown, int sway) => grown | Math.Clamp(sway + 1, 0, 2) << 3;

        public static int BearPose(int arms, int roar, bool breath = false) => (arms & 3) | Math.Clamp(roar, 0, 2) << 2 | (breath ? 16 : 0);

        static string WoodFile(int kind) => kind == WoodOak ? "druid_oak" : kind == WoodHowl ? "druid_wolf" : kind == WoodBite ? "druid_wolf_bite" : kind == WoodBear ? "druid_bear"
            : kind == WoodPaw ? "druid_paw" : kind == WoodDragon ? "druid_dragon" : "druid_wing";

        // As they were baked, whether the file is there or not.
        static float WoodRatio(int kind) => kind == WoodOak ? 175 / 224f : kind == WoodHowl ? 246 / 192f : kind == WoodBite ? 207 / 224f : kind == WoodBear ? 199 / 224f
            : kind == WoodPaw ? 282 / 192f : kind == WoodDragon ? 201 / 192f : 234 / 224f;

        public static int WoodHeight(int kind, int width) => FigurePictures.Has(WoodFile(kind)) ? FigurePictures.HeightOf(WoodFile(kind), width) : Even(width * WoodRatio(kind));

        // How tall what is up of it is, as WoodRising cuts it.
        public static int WoodTall(int kind, int width, float up)
        {
            int deep = up >= 1 ? 0 : 1 + (int)((1 - Math.Clamp(up, 0, 1)) * WoodDepths);
            return WoodCut(WoodHeight(kind, width), deep);
        }

        static int WoodCut(int height, int deep) => deep <= 0 ? height : Math.Max(2, 2 * (height * (WoodDepths + 1 - deep) / (2 * (WoodDepths + 1))));

        static PixelImage PaintedWood(Rgba[] r, int size, int frame)
        {
            int kind = frame & ~4095, pose = frame >> 5 & 63, there = frame & 31, worn = there < 4 ? there : 0, height = WoodHeight(kind, size);
            string file = WoodFile(kind);
            PixelImage image;
            if (!FigurePictures.Has(file)) image = WoodStandIn(r, size, height, kind, pose);
            else
            {
                // It keeps the colours it was painted in, but where the skill lights all of it at once.
                var ramp = ReferenceEquals(r, Ramp5(FxRamp.Leaf)) || ReferenceEquals(r, Ramp5(FxRamp.Moss)) ? null : r;
                image = kind == WoodOak ? PaintedOak(ramp, size, height, pose & 7, (pose >> 3 & 3) - 1)
                    : kind == WoodHowl ? PaintedHowl(ramp, size, height, pose & 3)
                    : kind == WoodBite ? PaintedBite(ramp, size, height, pose & 3)
                    : kind == WoodBear ? PaintedBear(ramp, size, height, pose)
                    : kind == WoodPaw ? FigurePictures.Draw(file, size, height, ramp, 1)
                    : kind == WoodDragon ? PaintedDragon(ramp, size, height, pose & 7)
                    : FigurePictures.Draw(file, size, height, ramp, 1, FigurePart.Turned((pose & 3) == 1 ? 13 : (pose & 3) == 2 ? -9 : 0), FigurePart.Still);
            }
            if (kind == WoodHowl || kind == WoodBite || kind == WoodBear || kind == WoodDragon) WoodFrays(image);
            if ((frame >> 5 & 64) != 0) image = WildTurned(image);
            WildWear(image, worn, 331);
            if (there < 4) return image;
            var up = new PixelImage(size, WoodCut(height, there - 3));
            for (int y = 0; y < up.Height; y++) for (int x = 0; x < size; x++) up[x, y] = image[x, y];
            return up;
        }

        // Those that are only there down to the chest end in tatters of leaf, not in a straight line.
        static void WoodFrays(PixelImage image)
        {
            int deep = image.Height / 7;
            for (int down = 1; down <= deep; down++)
            {
                int y = image.Height - down;
                float gone = 1 - (down - 1) / (float)deep;
                for (int x = 0; x < image.Width; x++)
                    if (PixelNoise.Value(x / 5, y / 4, 335) * 0.8f + PixelNoise.Value(x, y, 336) * 0.2f < gone) image[x, y] = default;
            }
        }

        // The older shape set on the same floor in the same room.
        static PixelImage WoodStandIn(Rgba[] r, int size, int height, int kind, int pose)
        {
            PixelImage old = null;
            DruidArt(ref old, r, size, kind == WoodOak ? WildFrame(WildOak, 0, (pose & 7) == OakStump ? 0 : (pose & 7) <= OakYoungCalls ? 1 : 3)
                : kind == WoodHowl ? WildFrame(WildWolf, 0, 3, 0, true) : kind == WoodBite ? WildFrame(WildWolf, 1, 3, 0, true)
                : kind == WoodBear ? WildFrame(WildBear, (pose & 3) == BearDown ? 1 : 0) : kind == WoodPaw ? WildFrame(WildPaw, 0)
                : kind == WoodDragon ? WildFrame(WildDragon, (pose & 7) == DragonRoars ? 1 : 0) : WildFrame(WildWing, 1));
            var image = new PixelImage(size, height);
            int right = (size - old.Width) / 2, down = height - old.Height;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < size; x++)
                    if (x - right >= 0 && x - right < old.Width && y - down >= 0 && y - down < old.Height) image[x, y] = old[x - right, y - down];
            return image;
        }

        // A jaw goes where its head goes, and turns by itself besides. x, y: its own joint seen from the head's.
        static FigurePart WoodJaw(float headTurn, float headX, float headY, float x, float y, float open)
        {
            float a = headTurn * (float)Math.PI / 180, cos = (float)Math.Cos(a), sin = (float)Math.Sin(a);
            return new FigurePart(headX + x * cos - y * sin - x, headY + x * sin + y * cos - y, headTurn + open);
        }

        // One tree at a time stands on the roots: the stump, the young one, the old one. Crown and hanging vines sway late.
        static PixelImage PaintedOak(Rgba[] ramp, int size, int height, int grown, int sway)
        {
            FigurePart still = FigurePart.Still, gone = FigurePart.Gone;
            if (grown == OakStump) return FigurePictures.Draw("druid_oak", size, height, ramp, 1, still, gone, gone, gone, gone, gone, gone, gone, gone, gone, gone);
            if (grown <= OakYoungCalls)
            {
                float reach = grown == OakYoung ? 9 : -5;
                return FigurePictures.Draw("druid_oak", size, height, ramp, 1, gone, FigurePart.Turned(-reach), FigurePart.Turned(reach), still, FigurePart.Moved(sway, grown == OakYoung ? 2 : 0),
                    FigurePart.Moved(0, grown == OakYoung ? -4 : 1), gone, gone, gone, gone, gone);
            }
            bool calls = grown == OakOldCalls;
            float lift = calls ? -2.5f : 0;
            return FigurePictures.Draw("druid_oak", size, height, ramp, 1, gone, gone, gone, gone, gone, gone, still, new FigurePart(1.6f * sway, lift, 3.5f * sway), new FigurePart(1.6f * sway, lift, 3.5f * sway),
                FigurePart.Moved(1.6f * sway, lift), FigurePart.Moved(0, calls ? 1.5f : -5));
        }

        // Head level and shut, then further and further back.
        static PixelImage PaintedHowl(Rgba[] ramp, int size, int height, int call)
        {
            float turn = call == 0 ? -15 : call == 1 ? -8 : call == 2 ? -2 : 3, open = call == 0 ? 15 : call == 1 ? 9 : call == 2 ? 2 : -3;
            return FigurePictures.Draw("druid_wolf", size, height, ramp, 1, FigurePart.Still, FigurePart.Turned(turn), WoodJaw(turn, 0, 0, -37.5f, -25, open));
        }

        static PixelImage PaintedBite(Rgba[] ramp, int size, int height, int bite)
        {
            float turn = bite == BiteGrowl ? -5 : bite == BiteOpen ? 0 : bite == BiteWide ? 8 : -9, open = bite == BiteGrowl ? 8 : bite == BiteOpen ? 0 : bite == BiteWide ? -9 : 14;
            float x = bite == BiteShut ? -4 : bite == BiteWide ? 2 : 0;
            return FigurePictures.Draw("druid_wolf_bite", size, height, ramp, 1, FigurePart.Still, new FigurePart(x, 0, turn), WoodJaw(turn, x, 0, -47.5f, 7, open));
        }

        static PixelImage PaintedBear(Rgba[] ramp, int size, int height, int pose)
        {
            int arms = pose & 3, roar = pose >> 2 & 3;
            float breath = (pose & 16) != 0 ? 1.4f : 0;
            float turn = arms == BearHigher ? 13 : arms == BearFalling ? -48 : arms == BearDown ? -98 : 0, near = arms == BearFalling ? 6 : arms == BearDown ? 14 : 0, down = arms == BearFalling ? 4 : arms == BearDown ? 12 : arms == BearHigher ? -3 : breath;
            return FigurePictures.Draw("druid_bear", size, height, ramp, 1, FigurePart.Still, new FigurePart(near, down, turn), new FigurePart(-near, down, -turn), FigurePart.Moved(0, roar == 0 ? -1.6f : roar == 1 ? 0 : 2));
        }

        static PixelImage PaintedDragon(Rgba[] ramp, int size, int height, int pose)
        {
            float turn = pose == DragonDraws ? -4 : pose == DragonRoars ? -9 : pose == DragonBack ? -14 : pose == DragonPours ? 10 : 0;
            float open = pose == DragonRoars ? 21 : pose == DragonPours ? 19 : pose == DragonDraws ? 5 : 0, x = pose == DragonBack ? -5 : pose == DragonPours ? 4 : 0, y = pose == DragonBack ? -3 : pose == DragonPours ? 3 : pose == DragonDraws ? -1 : 0;
            return FigurePictures.Draw("druid_dragon", size, height, ramp, 1, FigurePart.Still, new FigurePart(x, y, turn), WoodJaw(turn, x, y, 13, 28, open));
        }
    }
}
