using System;
using Game.Core;

namespace Game.Client
{
    // The places of Kyle's two finishers and the pictures of their names (WorldView.HeroKyle.Ultimates.cs): the yard he
    // trained in, before the sun; and the forecourt of the demon king's castle on its last evening.
    static partial class HeroKyleArt
    {
        const int PlaceMiddle = UltimateArt.Whole / 2;

        // ---- the yard before the sun ----

        // Grass with the dew on it round a floor he has worn bare. Lying: the same grass after the last cut, all of it down
        // toward the right (turned in quarters to where the cut went), pale along its backs, the dew gone from it.
        public static PixelImage YardFloor(int cx, int cy, bool lying)
        {
            const int size = UltimateArt.ChunkSize;
            var image = new PixelImage(size, size);
            Rgba deep = Rgba.Hex("#15262C"), grass = Rgba.Hex("#1D353A"), blade = Rgba.Hex("#2B4B4C"), tip = Rgba.Hex("#3E6462"), earth = Rgba.Hex("#2F2C30"), worn = Rgba.Hex("#3A3538"), dew = Rgba.Hex("#A8D4E4"), pale = Rgba.Hex("#86B3A6");
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int px = cx * size + x, py = cy * size + y;
                    float dx = px + 0.5f - PlaceMiddle, dy = py + 0.5f - PlaceMiddle, d = MathF.Sqrt(dx * dx + dy * dy);
                    float rim = 62 + 16 * UltimateArt.Smooth(px / 13f, py / 13f, 811) + 5 * PixelNoise.Value(px / 2, py / 2, 812);
                    float patch = UltimateArt.Smooth(px / 30f, py / 30f, 813);
                    if (d < rim)
                    {
                        // Trodden earth, a lighter ring where his feet go round.
                        var ground = earth.Mix(worn, 0.6f * patch + (d > 34 && d < 50 ? 0.4f : 0));
                        uint pebble = PixelNoise.Hash(px / 2, py / 2, 814) % 97;
                        if (pebble == 0) ground = ground.Mix(tip, 0.35f);
                        else if (pebble < 4) ground = ground.Scale(0.82f);
                        if (d > rim - 3) ground = ground.Mix(deep, 0.5f);
                        image[x, y] = ground;
                        continue;
                    }
                    var c = deep.Mix(grass, 0.35f + 0.65f * patch);
                    if (lying)
                    {
                        // Long strokes, row over row, with the pale of their undersides running through in waves.
                        int row = py / 2, along = px + (int)(PixelNoise.Hash(row, 0, 815) % 16);
                        uint grain = PixelNoise.Hash(along / 11, row, 816) & 7;
                        float wave = MathF.Sin(px * 0.055f + 2.4f * UltimateArt.Smooth(px / 50f, py / 22f, 817) + py * 0.02f);
                        if (grain < 3) c = blade;
                        else if (grain < 5) c = c.Mix(blade, 0.5f);
                        if (wave > 0.2f && grain < 6) c = c.Mix(pale, wave > 0.75f ? 0.95f : wave > 0.5f ? 0.6f : 0.3f);
                        if (along % 11 == 10 && grain < 4) c = deep;
                        image[x, y] = c;
                        continue;
                    }
                    // Tufts standing, each a few blades with a lit tip.
                    int ty = py / 6, tx = (px + (ty & 1) * 3) / 6;
                    uint tuft = PixelNoise.Hash(tx, ty, 818);
                    int ix = (px + (ty & 1) * 3) % 6, iy = py % 6, tall = 2 + (int)(tuft >> 4 & 3);
                    if ((tuft & 3) != 0 && (ix == 1 + (int)(tuft >> 8 & 1) || ix == 4) && iy >= 5 - tall) c = iy == 5 - tall ? c.Mix(tip, 0.75f) : blade;
                    if (tuft % 41 == 0 && ix == 3 && iy == 1) c = dew;
                    else if (tuft % 41 == 0 && (ix == 3 && iy == 2 || ix == 2 && iy == 1)) c = c.Mix(dew, 0.4f);
                    image[x, y] = c;
                }
            // Where his sword has gone into the bare floor, year after year.
            for (int k = 0; k < 9; k++)
            {
                float a = PixelNoise.Value(k, 1, 821) * MathF.PI, bx = PlaceMiddle + (PixelNoise.Value(k, 2, 821) - 0.5f) * 80, by = PlaceMiddle + (PixelNoise.Value(k, 3, 821) - 0.5f) * 80;
                int half = 7 + (int)(PixelNoise.Hash(k, 4, 821) % 11);
                for (int i = -half; i <= half; i++)
                {
                    int x = (int)MathF.Round(bx + MathF.Cos(a) * i) - cx * size, y = (int)MathF.Round(by + MathF.Sin(a) * i) - cy * size;
                    if (x < 0 || y < 1 || x >= size || y >= size) continue;
                    image[x, y] = Rgba.Hex("#1B1A20");
                    image[x, y - 1] = image[x, y - 1].Mix(Rgba.Hex("#5A5358"), 0.5f);
                }
            }
            return image;
        }

        public const int PreDawnWidth = 480, PreDawnHeight = 88;

        // Behind the yard: the last of the night, one pale line over far hills, and no sun in it.
        public static PixelImage PreDawn()
        {
            var image = new PixelImage(PreDawnWidth, PreDawnHeight);
            Rgba night = Rgba.Hex("#0B1420"), blue = Rgba.Hex("#1C3350"), pale = Rgba.Hex("#6F93AE"), hill = Rgba.Hex("#0D1B22"), near = Rgba.Hex("#0A151A");
            for (int x = 0; x < image.Width; x++)
            {
                float far = 60 + 7 * MathF.Sin(x * 0.021f + 1) + 4 * MathF.Sin(x * 0.053f), wood = 72 + 5 * MathF.Sin(x * 0.034f + 2) + 5 * PixelNoise.Value(x / 3, 0, 823);
                for (int y = 0; y < image.Height; y++)
                {
                    float down = MathF.Floor(y / 4f) * 4 / 60;
                    var sky = down < 0.55f ? night.Mix(blue, down / 0.55f) : blue.Mix(pale, Math.Clamp((down - 0.55f) / 0.45f, 0, 1));
                    if (y < 34 && PixelNoise.Hash(x, y, 824) % 331 == 0) sky = Rgba.Hex("#9DB6C8");
                    image[x, y] = y > wood ? near : y > far ? hill : sky;
                }
            }
            return image;
        }

        // One of those that stand round the yard: a straw man with a wooden sword bound to his one arm, held out toward the
        // way-th of sixteen (0 right, then round to the left as the angle grows). lit: the last cut is drawn that way.
        public const int PointerWidth = 62, PointerHeight = 66, PointerFoot = 5;

        public static PixelImage Pointer(int way, int variant, bool lit)
        {
            var image = new PixelImage(PointerWidth, PointerHeight);
            var straw = Dummy(variant);
            const int middle = PointerWidth / 2;
            int left = middle - DummyWidth / 2, top = PointerHeight - DummyHeight - PointerFoot + 1;
            for (int y = 0; y < DummyHeight; y++)
                for (int x = 0; x < DummyWidth; x++)
                {
                    // Without the cross-arm he was made with.
                    if (y is > 11 and < 20 && Math.Abs(x - DummyWidth / 2) > 6) continue;
                    var c = straw[x, y];
                    if (c.A > 0) image[left + x, top + y] = c.Scale(0.62f).Mix(Rgba.Hex("#3A5A78"), 0.2f);
                }
            float a = way * MathF.PI / 8, ux = MathF.Cos(a), uy = -MathF.Sin(a);
            float sx = middle - 0.5f, sy = top + 15;
            Rgba dark = Rgba.Hex("#0C1218"), wood = lit ? Rgba.Hex("#FFF3D0") : Rgba.Hex("#B99A6A"), under = lit ? Rgba.Hex("#E8B860") : Rgba.Hex("#6E5538");
            for (int y = 0; y < PointerHeight; y++)
                for (int x = 0; x < PointerWidth; x++)
                {
                    float dx = x - sx, dy = y - sy, along = dx * ux + dy * uy, off = dx * -uy + dy * ux, wide = MathF.Abs(off);
                    if (along < 2) continue;
                    if (along < 13)
                    {
                        if (wide < 3.2f) image[x, y] = wide > 2.2f ? dark : along is > 9 and < 11 ? Rgba.Hex("#5C4630") : ((int)along + (int)(off + 9)) % 3 == 0 ? Rgba.Hex("#8A7040") : Rgba.Hex("#A98C50");
                    }
                    else if (along < 15) { if (wide < 3.4f) image[x, y] = under; }
                    else if (along < 29) { if (wide < 2.4f) image[x, y] = wide > 1.5f ? dark : off < 0 ? wood : under; }
                }
            return image;
        }

        public const int FlashNameFrames = 7;

        // The name of it (boss_attacks.csv) in the black: one light of a blade goes across it (1 to 4) and there is only as
        // much of it as that light is on; all of it for as long as it takes to read (5); then its lower edges only (6).
        public static PixelImage FlashName(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            if (frame == 0) return image;
            float front = (w + h * 0.5f) * frame / 4.4f;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float behind = front - (x + (h - y) * 0.5f);
                    bool sweeping = frame < 5;
                    if (sweeping && behind is > -1.6f and < 1.2f) { image[x, y] = Rgba.White; continue; }
                    if (sweeping && behind is >= 1.2f and < 5 && y % 2 == 0) { image[x, y] = new Rgba(150, 190, 230); continue; }
                    if (!words[x, y])
                    {
                        if (frame == 5 && words.Out(x, y) <= 1.6f) image[x, y] = new Rgba(38, 62, 96);
                        continue;
                    }
                    float down = words.Down(y);
                    if (frame == 6)
                    {
                        if (words.In(x, y) <= 1.5f && down > 0.4f) image[x, y] = new Rgba(108, 146, 184);
                        continue;
                    }
                    if (sweeping && behind < 0) continue;
                    var steel = down < 0.42f ? new Rgba(250, 253, 255) : down < 0.52f ? new Rgba(120, 156, 196) : new Rgba(206, 226, 242);
                    if (words.In(x, y) <= 1) steel = down > 0.5f ? new Rgba(104, 138, 182) : Rgba.White;
                    image[x, y] = sweeping ? steel.Mix(new Rgba(30, 44, 70), Math.Clamp(behind / (w * 0.9f), 0, 0.7f)) : steel;
                }
            return image;
        }

        // ---- the last evening of the castle ----

        // The forecourt: big worn flags, dull, so that what is laid on them is read; a road of longer ones up from the south
        // to the gate.
        public static PixelImage CourtFloor(int cx, int cy)
        {
            const int size = UltimateArt.ChunkSize;
            var image = new PixelImage(size, size);
            Rgba low = Rgba.Hex("#2A2029"), stone = Rgba.Hex("#3A2C34"), high = Rgba.Hex("#46363B"), joint = Rgba.Hex("#1A131B"), edge = Rgba.Hex("#574148");
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int px = cx * size + x, py = cy * size + y;
                    bool road = Math.Abs(px + 0.5f - PlaceMiddle) < 40;
                    int tall = road ? 32 : 24, wide = road ? 40 : 34, row = py / tall;
                    int fromLeft = road ? px - (PlaceMiddle - 40) : px + (row & 1) * 17 + (int)(PixelNoise.Hash(row, 0, 831) % 9), col = fromLeft / wide;
                    int ix = fromLeft % wide, iy = py % tall;
                    float tone = PixelNoise.Value(col + (road ? 90 : 0), row, 832);
                    var c = tone < 0.5f ? low.Mix(stone, tone * 2) : stone.Mix(high, tone * 2 - 1);
                    if (road) c = c.Mix(high, 0.25f);
                    if (UltimateArt.Smooth(px / 9f, py / 7f, 833) > 0.68f) c = c.Scale(0.92f);
                    if (ix == 0 || iy == 0) c = joint;
                    else if (iy == 1 || ix == 1) c = c.Mix(edge, 0.55f);
                    else if (iy == tall - 1) c = c.Scale(0.85f);
                    // Some are split through.
                    uint split = PixelNoise.Hash(col, row, 834) % 6;
                    if (split == 0 && Math.Abs(ix - wide / 2 - (iy - tall / 2) * 0.6f - 2 * MathF.Sin(iy * 0.9f)) < 0.8f) c = joint;
                    image[x, y] = c;
                }
            return image;
        }

        // How far the evening is: 0 nothing cut yet, 7 the sun gone and the whole court dark.
        public const int EveningSteps = 8;

        // How long the castle's shadow lies over the court by then, in pixels from the wall.
        static readonly int[] ShadowLong = { 116, 144, 172, 202, 232, 262, 292 };

        // The castle's shadow on the court, its towers pointing at whoever stands there, white for the colour it is given:
        // longer with every cut. The light still comes through the gate in the middle of it, less each time.
        public static PixelImage CastleShadow(int step)
        {
            int height = ShadowLong[step];
            var image = new PixelImage(EveningWidth, height);
            var castle = Castle(0);
            var tall = new float[CastleWidth];
            for (int x = 0; x < CastleWidth; x++)
                for (int y = 0; y < CastleHeight; y++)
                    if (castle.IsSet(x, y))
                    {
                        tall[x] = (CastleHeight - y) / (float)CastleHeight;
                        break;
                    }
            float gate = 11 - 1.2f * step, shines = height * 0.52f;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    // It spreads a little the farther it falls. Beside the castle only the wall throws one.
                    float off = (x + 0.5f - image.Width / 2f) / (1 + y * 0.0012f);
                    int at = (int)MathF.Floor(off / 1.9f + CastleWidth / 2f);
                    float wall = 0.13f + (((int)MathF.Abs(off) / 12 & 1) == 0 ? 0.035f : 0);
                    float reach = height * MathF.Max(wall, at >= 0 && at < CastleWidth ? tall[at] : 0);
                    if (y >= reach || y > reach - 2 && (x + y & 1) == 0) continue;
                    float lit = gate * (1 + 0.4f * y / shines) - MathF.Abs(off);
                    if (y < shines && lit > 0 && (lit > 1.5f || (x + y & 1) == 0)) continue;
                    image[x, y] = Rgba.White;
                }
            return image;
        }

        public const int EveningWidth = 480, EveningHeight = 144;

        public static PixelImage EveningSky()
        {
            var image = new PixelImage(EveningWidth, EveningHeight);
            Rgba top = Rgba.Hex("#1E0C22"), plum = Rgba.Hex("#571732"), red = Rgba.Hex("#B2342E"), gold = Rgba.Hex("#F28A3C");
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    // Flat bands, each frayed into the next, and long clouds lit from below.
                    float down = (MathF.Floor((y + ((x + y & 1) == 0 ? 0 : 3)) / 9f) * 9) / image.Height;
                    var c = down < 0.35f ? top.Mix(plum, down / 0.35f) : down < 0.7f ? plum.Mix(red, (down - 0.35f) / 0.35f) : red.Mix(gold, (down - 0.7f) / 0.3f);
                    float cloud = UltimateArt.Smooth(x / 46f, y / 6f, 841), next = UltimateArt.Smooth(x / 46f, (y + 2) / 6f, 841);
                    if (y > 14 && cloud > 0.66f) c = next <= 0.66f ? c.Mix(Rgba.Hex("#FFC27A"), 0.7f) : c.Mix(top, 0.45f);
                    image[x, y] = c;
                }
            return image;
        }

        public const int SunSide = 60;

        public static PixelImage EveningSun()
        {
            var image = new PixelImage(SunSide, SunSide);
            for (int y = 0; y < SunSide; y++)
                for (int x = 0; x < SunSide; x++)
                {
                    float dx = x + 0.5f - SunSide / 2f, dy = y + 0.5f - SunSide / 2f, d = MathF.Sqrt(dx * dx + dy * dy);
                    if (d < 21) image[x, y] = d > 19.5f ? new Rgba(255, 246, 208) : new Rgba(255, 232, 160).Mix(new Rgba(255, 150, 70), Math.Clamp((dy + 10) / 30, 0, 1));
                    else if (d < 25 && (x + y & 1) == 0 || d < 29 && (x & 1) == 0 && (y & 1) == 0) image[x, y] = new Rgba(255, 168, 84);
                }
            return image;
        }

        // The castle as it stands against the evening, with a crack for every stroke: it has feet here, and darkens as the
        // sun goes (its windows last).
        public static PixelImage EveningCastle(int cracks)
        {
            var image = Castle(cracks);
            for (int x = 0; x < CastleWidth; x++)
                for (int y = CastleHeight - 27; y < CastleHeight; y++)
                    if (image.IsSet(x, CastleHeight - 27) && !image.IsSet(x, y)) image[x, y] = Rgba.Hex("#3A0E1A");
            return image;
        }

        public const int CourtWallHeight = 34, CourtGate = 20;

        // The wall between the court and the castle, broken in the middle for the road.
        public static PixelImage CourtWall()
        {
            var image = new PixelImage(EveningWidth, CourtWallHeight);
            Rgba body = Rgba.Hex("#241019"), brick = Rgba.Hex("#321722"), light = Rgba.Hex("#E0643C"), joint = Rgba.Hex("#170A12");
            for (int x = 0; x < image.Width; x++)
            {
                int off = Math.Abs(x - image.Width / 2);
                if (off < CourtGate) continue;
                bool post = off < CourtGate + 11;
                int top = post ? 0 : 9 + (off / 7 % 2 == 0 ? 0 : 5);
                for (int y = top; y < image.Height; y++)
                {
                    int row = y / 6;
                    image[x, y] = y < top + 1 || off == CourtGate ? light : y % 6 == 5 || (x + row * 5) % 13 == 0 ? joint : (PixelNoise.Hash((x + row * 5) / 13, row, 843) & 1) == 0 ? body : brick;
                }
            }
            return image;
        }

        public const int LastDayNameFrames = 6;

        // The name of it (boss_attacks.csv) black against an evening sun, its edge alight like the rim of the sun itself:
        // the fire goes out from the middle to both ends (1 to 4), the sun sinking behind it, and it all burns (5).
        public static PixelImage LastDayName(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            float cx = w / 2f, cy = h * (0.30f + 0.075f * frame), round = h * 0.44f, lit = frame >= LastDayNameFrames - 1 ? 9 : frame * 0.3f;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float out_ = words.Out(x, y), far = MathF.Abs(x - cx) / cx;
                    bool burns = far < lit - 0.1f * PixelNoise.Value(x / 5, y / 5, 851);
                    if (words[x, y])
                    {
                        image[x, y] = words.In(x, y) <= 1 && !burns ? new Rgba(96, 24, 30) : words.In(x, y) <= 2 && burns ? new Rgba(74, 14, 20) : new Rgba(16, 4, 10);
                        continue;
                    }
                    if (burns)
                    {
                        // Tongues of it, longer upward.
                        float reach = 5.5f + 5 * UltimateArt.Smooth(x / 4f, y / 6f, 852);
                        if (out_ <= 1.6f) { image[x, y] = new Rgba(255, 250, 224); continue; }
                        if (out_ <= 3) { image[x, y] = new Rgba(255, 208, 110); continue; }
                        if (out_ <= reach * 0.72f) { image[x, y] = new Rgba(250, 126, 52); continue; }
                        if (out_ <= reach && (x + y & 1) == 0) { image[x, y] = new Rgba(196, 48, 40); continue; }
                    }
                    else if (out_ <= 1.6f) { image[x, y] = new Rgba(150, 44, 40); continue; }
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy, d = MathF.Sqrt(dx * dx + dy * dy);
                    if (d < round) image[x, y] = d > round - 1.6f ? new Rgba(255, 176, 96) : new Rgba(214, 78, 48).Mix(new Rgba(150, 34, 44), Math.Clamp((dy + round) / (2 * round), 0, 1));
                }
            return image;
        }
    }
}
