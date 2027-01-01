using System;
using Game.Core;

namespace Game.Client
{
    // The hall the royal colossus stands in and what it lays on the floor (EB3, Docs/EndgameBosses.md 4): the clock's
    // face with its twelve plates of old letters, the toothed ring round it, the hands of metal that sweep the floor,
    // the chains that hold it before the fight.
    static partial class ColossusArt
    {
        const int Tile = 16;
        public const int FaceSize = 448;
        public const int PlateSize = 40;
        public const int LinkWidth = 10, LinkHeight = 7;

        static readonly Rgba HallStone = new Rgba(58, 56, 66);

        // The hall's floor: flagstones two tiles wide in rows that break joint, each a shade of its own, lit along its top.
        static Rgba Flagstone(int x, int y)
        {
            const int wide = 32, high = 24;
            int row = y / high, along = x + row % 2 * wide / 2, i = along % wide, j = y % high;
            if (i == 0 || j == 0) return HallStone.Scale(0.52f);
            float shade = 0.9f + 0.2f * PixelNoise.Value(along / wide, row, 61);
            if (i == 1 || j == 1) shade += 0.14f;
            else if (i == wide - 1 || j == high - 1) shade -= 0.12f;
            if (PixelNoise.Hash(x, y, 63) % 23 == 0) shade -= 0.1f;
            return HallStone.Scale(shade);
        }

        // The face, laid on the hall's flagstones: rings inlaid in brass, a mark for each minute and a longer one for
        // each hour, a rose of blades at the middle. Between them the stones show.
        public static PixelImage Face()
        {
            var image = new PixelImage(FaceSize, FaceSize);
            const float c = FaceSize / 2f;
            for (int y = 0; y < FaceSize; y++)
                for (int x = 0; x < FaceSize; x++)
                {
                    float dx = x + 0.5f - c, dy = y + 0.5f - c;
                    float r = (float)Math.Sqrt(dx * dx + dy * dy) / Tile;
                    if (r > World.BeltOuter + 0.35f) continue;
                    double turn = Math.Atan2(-dy, dx);
                    var color = Rgba.Clear;
                    float worn = PixelNoise.Value(x / 3, y / 3, 71);
                    if (r > World.BeltInner - 0.05f)
                    {
                        // The channel the toothed ring runs in.
                        float shade = r < World.BeltInner + 0.2f || r > World.BeltOuter + 0.1f ? 0.75f : 1;
                        image[x, y] = new Rgba(20, 20, 26).Scale(shade);
                        continue;
                    }
                    // A dark enamel laid thinly between the minute track and the letters' ring.
                    if (r > 9.35f) color = new Rgba(22, 26, 36, 190);
                    else if (r > 6.7f && r < 9.35f) color = new Rgba(30, 32, 40, 90);
                    else if (r < 3.3f) color = new Rgba(26, 28, 38, 130);
                    if (Ringed(r, 10.42f, 0.09f) || Ringed(r, 9.35f, 0.07f) || Ringed(r, 6.7f, 0.06f) || Ringed(r, 3.3f, 0.09f)) color = Brass[worn > 0.72f ? 2 : 3].WithAlpha(235);
                    // The minutes round the track, each fifth a lozenge.
                    double minute = turn / (Math.PI / 30);
                    double off = Math.Abs(minute - Math.Round(minute)) * Math.PI / 30 * r * Tile;
                    bool fifth = ((int)Math.Round(minute) % 5 + 5) % 5 == 0;
                    if (r > 9.5f && r < 10.3f)
                    {
                        if (fifth ? off < 4.5f * (1 - Math.Abs(r - 9.9f) / 0.42f) : off < 0.8 && r > 9.75f) color = fifth ? Brass[4] : Brass[2];
                    }
                    // The twelve hours' long rays in from the letters to the rose, a dark line on their shaded side.
                    double hour = turn / (Math.PI / 6);
                    double side = (hour - Math.Round(hour)) * Math.PI / 6 * r * Tile;
                    if (r > 3.45f && r < 6.55f)
                    {
                        double wide = 3.2 * (1 - Math.Abs(r - 4.4f) / (r < 4.4f ? 1.1f : 2.2f));
                        if (Math.Abs(side) < wide) color = side < 0 ? Brass[3].WithAlpha(225) : Brass[1].WithAlpha(225);
                    }
                    // The rose: eight blades, light on one side.
                    if (r < 3.1f)
                    {
                        double blade = turn / (Math.PI / 4), lean = (blade - Math.Round(blade)) * Math.PI / 4 * r * Tile;
                        double wide = (1 - r / 3.1f) * 10;
                        if (Math.Abs(lean) < wide) color = lean < 0 ? Brass[3].WithAlpha(235) : Brass[1].WithAlpha(235);
                    }
                    if (color.A > 200 && worn > 0.8f && PixelNoise.Value(x / 7, y / 7, 73) > 0.5f) color = color.Mix(Patina, 0.5f).WithAlpha(color.A);
                    if (color.A > 0 && PixelNoise.Hash(x, y, 77) % 37 == 0) color = color.Scale(0.8f);
                    image[x, y] = Flagstone(x, y).Mix(color.WithAlpha(255), color.A / 255f);
                }
            return image;
        }

        static bool Ringed(float r, float at, float half) => Math.Abs(r - at) < half;

        // The toothed ring, turned as one piece by who shows it: teeth on both sides, a hole and a rivet by turns, and a
        // bright notch each quarter so that its turning is seen.
        public const int RingTeeth = 48;

        public static PixelImage Ring()
        {
            var image = new PixelImage(FaceSize, FaceSize);
            const float c = FaceSize / 2f;
            const float inner = World.BeltInner + 0.45f, outer = World.BeltOuter - 0.4f;
            for (int y = 0; y < FaceSize; y++)
                for (int x = 0; x < FaceSize; x++)
                {
                    float dx = x + 0.5f - c, dy = y + 0.5f - c;
                    float r = (float)Math.Sqrt(dx * dx + dy * dy) / Tile;
                    if (r < World.BeltInner || r > World.BeltOuter) continue;
                    double turn = (Math.Atan2(-dy, dx) / (Math.PI * 2) + 1) % 1;
                    double tooth = turn * RingTeeth % 1;
                    bool on = tooth > 0.25 && tooth < 0.75;
                    if (!on && (r < inner || r > outer)) continue;
                    double cell = turn * 24 % 1;
                    double across = (cell - 0.5) / 24 * Math.PI * 2 * r;
                    float mid = r - (inner + outer) / 2;
                    int which = (int)(turn * 24);
                    var color = r > outer - 0.12f || r < inner + 0.12f ? Brass[2] : mid > 0 == dy < 0 ? Bronze[3] : Bronze[2];
                    if (r > outer || r < inner) color = tooth < 0.33 ? Brass[3] : tooth > 0.67 ? Brass[0] : Brass[1];
                    double hole = across * across + mid * mid;
                    if (which % 2 == 0)
                    {
                        if (hole < 0.28) color = hole > 0.2 ? Brass[1] : Black;
                    }
                    else if (hole < 0.035) color = hole < 0.012 ? Brass[5] : Brass[3];
                    if (which % 6 == 1 && Math.Abs(mid) > 0.35f && Math.Abs(mid) < 0.75f && Math.Abs(across) < 0.14) color = Gold;
                    if (cell < 0.035) color = Black;
                    else if (cell < 0.07) color = Brass[3];
                    if (PixelNoise.Value(x / 4, y / 4, 81) > 0.8f && color.R > 60) color = color.Mix(Patina, 0.4f);
                    image[x, y] = color;
                }
            return image;
        }

        static readonly string[] Letters = { "XII", "I", "II", "III", "IIII", "V", "VI", "VII", "VIII", "IX", "X", "XI" };

        // An hour's plate set in the floor: a bronze disc with its letters. light 0 to 1: gold through the letters and
        // the rim as its slice is about to burst; cracked: gold left in cracks once it has. blue 0 to 1: one of the two that
        // stop a hand while stood on.
        public static PixelImage Plate(int hour, float light, bool cracked, float blue = 0)
        {
            var image = new PixelImage(PlateSize, PlateSize);
            const float c = PlateSize / 2f;
            for (int y = 0; y < PlateSize; y++)
                for (int x = 0; x < PlateSize; x++)
                {
                    float dx = x + 0.5f - c, dy = y + 0.5f - c;
                    float r = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (r > 19.5f || r > 16 && light <= 0 && blue <= 0) continue;
                    if (r > 16)
                    {
                        image[x, y] = (light > 0 ? Gold : Eye).WithAlpha((int)(150 * Math.Max(light, blue) * (19.5f - r) / 3.5f));
                        continue;
                    }
                    var color = r > 15 ? Black : r > 13.4f ? Brass[dx + dy < 0 ? 4 : 2] : r > 12.4f ? Black : dx + dy < -6 ? Bronze[3] : Bronze[2];
                    if (r < 12.4f) color = color.Mix(Navy, 0.45f);
                    if (light > 0 && r > 12.4f && r <= 15) color = color.Mix(Brass[5], light * 0.8f);
                    else if (light > 0 && r <= 12.4f) color = color.Mix(Gold, light * 0.45f);
                    else if (blue > 0 && r <= 15 && (r > 13.4f || r <= 12.4f)) color = color.Mix(Eye, blue * (r > 12.4f ? 0.7f : 0.4f));
                    image[x, y] = color;
                }
            string word = Letters[(hour % 12 + 12) % 12];
            int wide = -1;
            foreach (char letter in word) wide += (letter == 'I' ? 2 : 5) + 1;
            int at = (PlateSize - wide) / 2;
            var ink = Brass[4].Mix(Rgba.White, Math.Max(light, blue * 0.7f));
            foreach (char letter in word)
            {
                int w = letter == 'I' ? 2 : 5;
                for (int y = 0; y < 9; y++)
                {
                    if (letter == 'I') Two(at, y);
                    else if (letter == 'V') { Two(at + y / 4, y); Two(at + 3 - y / 4, y); }
                    else { Two(at + y * 3 / 8, y); Two(at + 3 - y * 3 / 8, y); }
                }
                at += w + 1;
            }
            void Two(int x, int y)
            {
                image[x, 16 + y] = ink;
                image[x + 1, 16 + y] = ink.Scale(0.75f);
            }
            if (cracked)
                for (int i = 0; i < 5; i++)
                {
                    double a = i * 1.257 + hour;
                    double px = c, py = c;
                    for (int s = 0; s < 15; s++)
                    {
                        a += (PixelNoise.Value(i, s, 91 + hour) - 0.5) * 0.9;
                        px += Math.Cos(a);
                        py += Math.Sin(a);
                        if ((px - c) * (px - c) + (py - c) * (py - c) > 230) break;
                        image[(int)px, (int)py] = s < 6 ? Brass[5] : Gold;
                    }
                }
            return image;
        }

        // A hand of the clock on the floor, a picture as long as it reaches (its root at the left) and as wide as it
        // strikes: metal from edge to edge between two hot lines. kind as Arm's; frame 0 to 3 the light running to its
        // point; held: stopped by a plate, its light gone blue.
        public const int HandFrames = 4;

        public static PixelImage FloorHand(int kind, int length, int wide, int frame, bool held)
        {
            var image = new PixelImage(length, wide);
            var edge = held ? Eye : new Rgba(255, 92, 48);
            var hot = held ? new Rgba(200, 244, 255) : new Rgba(255, 224, 150);
            float mid = (wide - 1) / 2f;
            for (int x = 0; x < length; x++)
            {
                float t = (x + 0.5f) / length, end = length - x - 1;
                // The hour's short and broad, all of it in its spade; the minute's two long thin bars with a ring; the second's a wire.
                float half = mid * (kind == 0 ? t < 0.5f ? 0.34f : t < 0.6f ? 0.34f + (t - 0.5f) * 6 : 0.94f * (float)Math.Pow(1 - (t - 0.6f) / 0.4f, 0.8f) + 0.03f
                    : kind == 1 ? t > 0.6f && t < 0.68f ? 0.72f : t > 0.86f ? 0.52f * (1 - (t - 0.86f) / 0.14f) + 0.05f : 0.5f
                    : t > 0.1f && t < 0.15f ? 0.7f : end < 16 ? 0.62f * end / 16 + 0.08f : 0.16f);
                for (int y = 0; y < wide; y++)
                {
                    float n = y - mid, side = Math.Abs(n);
                    bool line = y == 0 || y == wide - 1 || end < 1;
                    // What it strikes: its edge bright all the way (fainter at the root, under its body), the floor in it nearly bare.
                    Rgba color = line ? edge.Mix(hot, kind == 2 ? 0 : 0.25f).WithAlpha(t < 0.1f ? 120 : 240) : edge.WithAlpha(kind == 0 ? 40 : kind == 1 ? 20 : 26);
                    // The strokes of the minutes run out from the middle between its two sides; the hour's light lies in its joints.
                    if (!line && kind == 1 && (x - frame * 24 / HandFrames + 24) % 24 < 2 && side > mid * 0.5f) color = hot.WithAlpha(150);
                    if (side <= half)
                    {
                        bool rim = side > half - 1;
                        bool hole = kind == 1 && t > 0.615f && t < 0.665f && side < half * 0.5f;
                        color = rim ? Black : n < -half * 0.3f ? Bronze[4] : n < half * 0.3f ? Bronze[3] : Bronze[2];
                        if (kind == 0)
                        {
                            if (t > 0.56f) color = rim ? Black : side > half - 2.5f ? hot : Brass[n < 0 ? 4 : 3];
                            else if (!rim && x % 20 < 4) color = Brass[x % 20 == 0 ? 1 : 5];
                        }
                        else if (kind == 1)
                        {
                            // Two bars of bare steel side by side, a dark slot between them, pinned together every five minutes.
                            bool slot = side < Math.Max(0.6f, half * 0.24f);
                            color = rim ? Black : slot ? x % 24 < 3 ? Brass[4] : Bronze[0] : held ? hot : n < 0 ? new Rgba(214, 228, 238) : new Rgba(168, 188, 204);
                            if (!rim && t > 0.86f) color = Brass[n < 0 ? 5 : 3];
                        }
                        else
                        {
                            // The wire under its light, a broken spark of it near the point; the point itself red.
                            color = rim && half > 1.5f ? Black : end < 16 ? held ? Eye : new Rgba(255, 66, 46) : t > 0.75f && (x + frame * 3) % 9 < 3 ? hot : Brass[3];
                            if (end < 5 && side < 1.6f) color = Rgba.White;
                        }
                        if (hole) color = edge.WithAlpha(40);
                    }
                    image[x, y] = color;
                }
            }
            return image;
        }

        // What a hand leaves behind it as it turns, its root at the left edge: the hour's a short thick piece of its spade, the
        // minute's a long thread, the second's the strokes of where it stood.
        public static PixelImage HandTrail(int kind, int length, int wide)
        {
            var image = new PixelImage(length, wide);
            float mid = (wide - 1) / 2f;
            for (int x = 0; x < length; x++)
                for (int y = 0; y < wide; y++)
                {
                    float t = (x + 0.5f) / length, side = Math.Abs(y - mid) / mid;
                    if (kind == 0 && t > 0.56f && side < 0.95f * (1 - (t - 0.56f) / 0.44f)) image[x, y] = Gold.WithAlpha(150);
                    else if (kind == 1 && Math.Abs(y - mid) < 1.1f && t > 0.15f) image[x, y] = new Rgba(226, 236, 244, (int)(190 * t));
                    else if (kind == 2 && Math.Abs(y - mid) < 1.1f && x % 10 < 3 && t > 0.1f) image[x, y] = new Rgba(255, 110, 76, 210);
                }
            return image;
        }

        // Where a hand comes to stand: its end and a little of both its sides, its point at the right edge.
        public static PixelImage HandGoal(int wide)
        {
            const int length = 30;
            var image = new PixelImage(length, wide + 2);
            for (int y = 0; y < wide + 2; y++)
                for (int x = 0; x < length; x++)
                {
                    bool side = y < 2 || y >= wide, end = x >= length - 2, corner = x > length - 9;
                    if (!(side && (corner || x % 5 < 3) || end)) continue;
                    image[x, y] = (y == 0 || y == wide + 1 || x == length - 1 ? Black : new Rgba(255, 214, 120)).WithAlpha(60 + 190 * x / length);
                }
            return image;
        }

        // A stroke of the arc a hand goes round by, and the light that runs down one before it goes.
        public static PixelImage ArcStroke()
        {
            var image = new PixelImage(9, 4);
            for (int x = 0; x < 9; x++)
                for (int y = 0; y < 4; y++) image[x, y] = y == 0 || y == 3 ? Black.WithAlpha(160) : new Rgba(255, 236, 190);
            return image;
        }

        public static PixelImage HandLight(int kind)
        {
            int half = kind == 0 ? 8 : 6;
            var image = new PixelImage(half * 2 + 1, half * 2 + 1);
            for (int x = -half; x <= half; x++)
                for (int y = -half; y <= half; y++)
                {
                    float far = (Math.Abs(x) * (kind == 0 ? 1 : 0.7f) + Math.Abs(y) * (kind == 0 ? 1 : 1.6f)) / half;
                    if (far <= 1) image[x + half, y + half] = far < 0.4f ? Rgba.White : far < 0.7f ? new Rgba(255, 232, 160) : new Rgba(255, 190, 84, 150);
                }
            return image;
        }

        // Which way a hand goes: a hard chevron, pointing right.
        public static PixelImage HandHead()
        {
            var image = new PixelImage(10, 13);
            for (int y = 0; y < 13; y++)
                for (int x = 0; x < 10; x++)
                {
                    int off = x - (8 - Math.Abs(y - 6));
                    if (off < -4 || off > 1) continue;
                    image[x, y] = off == 1 || off == -4 || y == 0 || y == 12 ? Black : off == 0 ? Rgba.White : new Rgba(255, 206, 104);
                }
            return image;
        }

        // The metal rim of a number's plate, lit by itself (tinted where it is drawn).
        public static PixelImage PlateRim()
        {
            const int radius = 17;
            var image = new PixelImage(radius * 2 + 1, radius * 2 + 1);
            for (int x = -radius; x <= radius; x++)
                for (int y = -radius; y <= radius; y++)
                {
                    float far = (float)Math.Sqrt(x * x + y * y);
                    if (far > radius || far < radius - 3.2f) continue;
                    image[x + radius, y + radius] = far > radius - 1 || far < radius - 2.6f ? new Rgba(255, 255, 255, 130) : Rgba.White;
                }
            return image;
        }

        // One link of the chains that hold it, seen flat (even) or on its edge (odd).
        public static PixelImage Link(bool edge)
        {
            var image = new PixelImage(LinkWidth, LinkHeight);
            for (int y = 0; y < LinkHeight; y++)
                for (int x = 0; x < LinkWidth; x++)
                {
                    float dx = (x - 4.5f) / 4.6f, dy = (y - 3) / (edge ? 1.4f : 3f);
                    float r = dx * dx + dy * dy;
                    if (r > 1.05f || !edge && Math.Abs(dx) < 0.55f && Math.Abs(dy) < 0.4f) continue;
                    image[x, y] = y < 3 ? Steel.Mix(Rgba.White, 0.35f) : y == 3 ? Steel : Navy;
                }
            return image.Outlined(Black);
        }

        // The post a chain is hooked to (GroundArt.Gimmick draws it for the lamp's place): an iron stake with a ring; let
        // go, the ring open and the lock lying by it.
        public static void Stake(PixelImage image, bool open, int frame)
        {
            for (int y = 10; y <= 27; y++)
                for (int x = 9; x <= 14; x++)
                {
                    if (y < 12 && (x == 9 || x == 14)) continue;
                    image[x, y] = x < 11 ? Steel.Mix(Rgba.White, 0.25f) : x < 13 ? Steel : Navy;
                }
            image.Fill(7, 25, 10, 3, Navy);
            image.Fill(7, 25, 10, 1, Steel);
            for (int a = 0; a < 40; a++)
            {
                double w = a / 40.0 * Math.PI * 2;
                if (open && w > 3.4 && w < 5.2) continue;
                image[(int)(11.5 + Math.Cos(w) * 5), (int)(14 + Math.Sin(w) * 5)] = a < 20 ? Brass[2] : Brass[4];
            }
            if (open)
            {
                image.Fill(16, 24, 5, 4, Brass[2]);
                image.Fill(16, 24, 5, 1, Brass[4]);
                return;
            }
            // The lock, its keyhole glinting in turn.
            image.Fill(9, 17, 6, 6, Brass[3]);
            image.Fill(9, 17, 6, 1, Brass[4]);
            image.Fill(9, 22, 6, 1, Brass[1]);
            image.Fill(11, 19, 2, 3, Black);
            if (frame % 4 == 0) image[10, 18] = Brass[5];
        }

        // Whether its arms are lit gold in a frame (as Draw's own light): they are about to strike.
        public static bool Hot(ColossusPose pose, int frame) => PoseOf(pose, frame).Heat > 0.85f;
        // How much steam and how dark a frame is (1 as it lets go), for the specks round it.
        public static float SteamOf(ColossusPose pose, int frame) => PoseOf(pose, frame).Steam;
    }
}
