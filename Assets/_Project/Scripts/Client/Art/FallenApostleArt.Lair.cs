using System;
using System.Collections.Generic;

namespace Game.Client
{
    // What goes with the apostle beside his body (Docs/PostEndingBosses.md EB10): his feathers, in the air and standing
    // in the stone; the name with no name that his sword writes on the court; the seal in the middle of the floor; the
    // door the heroes shut, at the back wall; and the court's stone lanterns.
    static partial class FallenApostleArt
    {
        static readonly Rgba[] BlackVane = Tones("0B0912", "221D30", "4A4066", "9C84E0");
        static readonly Rgba[] WhiteVane = Tones("7468A8", "BDB2E6", "ECE8FC", "FFFFFF");

        // A feather lying along +x, its point to the right: the vane fuller toward the quill, two notches in it.
        public static PixelImage Plume(int length, bool pale)
        {
            length = Math.Max(7, length);
            float half = Math.Max(1.6f, length * 0.19f);
            int tall = (int)Math.Ceiling(half) * 2 + 1, mid = tall / 2;
            var c = pale ? WhiteVane : BlackVane;
            var image = new PixelImage(length, tall);
            for (int x = 0; x < length; x++)
            {
                float u = (x + 0.5f) / length, wide = u < 0.2f ? 0 : half * (float)Math.Sin(Math.PI * Math.Pow((u - 0.2f) / 0.8f, 0.62f));
                for (int y = 0; y < tall; y++)
                {
                    int v = y - mid;
                    if (v == 0) { image[x, y] = u < 0.2f ? c[2] : c[3]; continue; }
                    if (Math.Abs(v) > wide + 0.2f) continue;
                    // The barbs run back from the shaft; a notch where two have parted.
                    if (Math.Abs(v) >= 2 && (x + Math.Abs(v)) % 6 == 0) continue;
                    image[x, y] = Math.Abs(v) > wide - 0.8f ? c[0] : v < 0 ? c[2] : c[1];
                }
            }
            return image;
        }

        public const int StandingWidth = 19;
        public const int StandingHeight = 22;
        // The rows under its point, for the light round its foot.
        public const int StandingFoot = 5;

        // One standing where it struck: point in a chip of the paving, leaning back the way it came. lean -2 to 2 is
        // how far its top goes to the right; lit while the rush that follows them is on its way.
        public static PixelImage Standing(int lean, bool pale, bool lit)
        {
            var c = pale ? WhiteVane : BlackVane;
            var image = new PixelImage(StandingWidth, StandingHeight);
            const int foot = StandingHeight - StandingFoot;
            int mid = StandingWidth / 2;
            // A ring of light round its foot, and below a rim round all of it: no other feather has either.
            var rim = pale ? new Rgba(255, 214, 120) : lit ? Rgba.White : Lilac;
            for (int y = -3; y <= 3; y++)
                for (int x = -mid; x <= mid; x++)
                {
                    float r = x * x / 64f + y * y / 9f;
                    if (r <= 1.05f) image[mid + x, foot + 1 + y] = r > 0.55f ? new Rgba(rim.R, rim.G, rim.B, 200) : new Rgba(14, 10, 26, 150);
                }
            var vane = new bool[StandingWidth, StandingHeight];
            for (int i = 0; i <= 15; i++)
            {
                float u = i / 15f, x = mid + lean * 1.7f * u, wide = i < 2 ? 0 : i > 13 ? 0.7f : 2.2f * (float)Math.Sin(Math.PI * (0.18f + 0.72f * u));
                int y = foot - i;
                for (int k = -3; k <= 3; k++)
                {
                    if (Math.Abs(k) > wide) continue;
                    if (Math.Abs(k) == 2 && i % 5 == 1) continue;
                    vane[(int)Math.Round(x) + k, y] = true;
                    image[(int)Math.Round(x) + k, y] = k == 0 ? (lit ? Rgba.White : c[3]) : Math.Abs(k) > wide - 0.9f ? (lit ? Violet : c[0]) : k < 0 ? c[2] : c[1];
                }
            }
            for (int y = 0; y < foot; y++)
                for (int x = 0; x < StandingWidth; x++)
                {
                    if (vane[x, y]) continue;
                    if (x > 0 && vane[x - 1, y] || x < StandingWidth - 1 && vane[x + 1, y] || y > 0 && vane[x, y - 1] || vane[x, y + 1]) image[x, y] = rim;
                }
            image[mid - 1, foot] = new Rgba(150, 146, 176);
            image[mid + 1, foot] = new Rgba(92, 88, 120);
            return image;
        }

        public const int NameSize = 176;
        public const int NameFrames = 24;

        static List<(float X, float Y)> _nameTrack;

        // The way the point goes, a pixel a step: a circle, then the strokes of a name inside it, then the long cut
        // that crosses it out.
        static List<(float X, float Y)> NameTrack()
        {
            if (_nameTrack != null) return _nameTrack;
            var track = new List<(float, float)>();
            const float m = NameSize / 2f;
            void Line(float x0, float y0, float x1, float y1)
            {
                int n = Math.Max(1, (int)Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0)));
                for (int i = 0; i <= n; i++) track.Add((m + x0 + (x1 - x0) * i / n, m + y0 + (y1 - y0) * i / n));
            }
            void Arc(float x, float y, float r, float from, float to)
            {
                int n = Math.Max(2, (int)(Math.Abs(to - from) * Math.PI / 180 * r));
                for (int i = 0; i <= n; i++)
                {
                    double a = (from + (to - from) * i / n) * Math.PI / 180;
                    track.Add((m + x + r * (float)Math.Cos(a), m + y + r * (float)Math.Sin(a)));
                }
            }
            Arc(0, 0, 82, -90, 270);
            Arc(0, 0, 74, 270, -90);
            // Six small signs round it, a lamp each: a flame over a bowl, turned to face the middle.
            for (int i = 0; i < 6; i++)
            {
                double a = i * Math.PI / 3;
                float ux = (float)Math.Cos(a), uy = (float)Math.Sin(a), vx = -uy, vy = ux;
                void Mark(float p0, float q0, float p1, float q1) => Line(ux * p0 + vx * q0, uy * p0 + vy * q0, ux * p1 + vx * q1, uy * p1 + vy * q1);
                Mark(54, -6, 58, 0);
                Mark(58, 0, 54, 6);
                Mark(62, 0, 66, -3);
                Mark(66, -3, 70, 0);
                Mark(70, 0, 66, 3);
                Mark(66, 3, 62, 0);
            }
            // The name, one sign that no tongue reads: an eye with a stem through it, wings to either side, a root of barbs.
            Line(0, -44, 9, -34);
            Line(9, -34, 0, -24);
            Line(0, -24, -9, -34);
            Line(-9, -34, 0, -44);
            Line(0, -24, 0, 42);
            Arc(0, -22, 26, 158, 22);
            Arc(0, -14, 38, 150, 96);
            Arc(0, -14, 38, 84, 30);
            for (int i = 0; i < 3; i++)
            {
                Line(-7 - i * 2, 14 + i * 9, 0, 22 + i * 9);
                Line(7 + i * 2, 14 + i * 9, 0, 22 + i * 9);
            }
            Line(-20, -34, -26, -42);
            Line(20, -34, 26, -42);
            // Crossed out.
            Line(-56, 30, 56, -26);
            return _nameTrack = track;
        }

        // Where the point is at a frame, in pixels from the middle (up is up).
        public static (float X, float Y) NamePoint(int frame)
        {
            var track = NameTrack();
            var (x, y) = track[Math.Clamp(track.Count * (frame + 1) / NameFrames - 1, 0, track.Count - 1)];
            return (x - NameSize / 2f, NameSize / 2f - y);
        }

        // The name as far as it is written: cut into the stone, light standing in the cut, whitest where the point has
        // just been.
        public static PixelImage Name(int frame)
        {
            var track = NameTrack();
            var image = new PixelImage(NameSize, NameSize);
            int upTo = Math.Min(track.Count, track.Count * (frame + 1) / NameFrames);
            for (int i = 0; i < upTo; i++)
            {
                int x = (int)track[i].X, y = (int)track[i].Y;
                for (int dy = -1; dy <= 2; dy++)
                    for (int dx = -1; dx <= 2; dx++)
                        if (image[x + dx, y + dy].A == 0) image[x + dx, y + dy] = Violet.Scale(0.5f).WithAlpha(110);
            }
            for (int i = 0; i < upTo; i++)
            {
                int x = (int)track[i].X, y = (int)track[i].Y;
                float fresh = 1 - Math.Min(1, (upTo - i) / 160f);
                var c = fresh > 0.6f ? Rgba.White : fresh > 0.1f ? Lilac : Violet;
                if (fresh <= 0.1f && (PixelNoise.Hash(i / 5, 3, 83) & 7) == 0) c = Lilac;
                image[x, y] = c.WithAlpha(235);
                image[x + 1, y] = c.WithAlpha(235);
                image[x, y + 1] = c.Scale(0.8f).WithAlpha(235);
            }
            return image;
        }

        public const int PointerTurns = 16;
        const int PointerSize = 21;

        // Beside a player while a lantern is being put out: the way to it, in the gold its circle on the floor has.
        // turn is how far round, anticlockwise from the right.
        public static PixelImage LampPointer(int turn)
        {
            double angle = turn * 2 * Math.PI / PointerTurns;
            float ux = (float)Math.Cos(angle), uy = -(float)Math.Sin(angle);
            var image = new PixelImage(PointerSize, PointerSize);
            const int m = PointerSize / 2;
            bool In(int x, int y, float grow)
            {
                float along = (x - m) * ux + (y - m) * uy, side = Math.Abs((x - m) * -uy + (y - m) * ux);
                return side <= (7.5f - along) * 0.66f + grow && along <= 7.5f + grow && along >= -4.5f + side * 0.1f - grow && side >= (-0.5f - along) * 0.9f - grow * 1.4f;
            }
            for (int y = 0; y < PointerSize; y++)
                for (int x = 0; x < PointerSize; x++)
                {
                    if (In(x, y, 0)) image[x, y] = (x - m) * -uy + (y - m) * ux < 0.1f ? Rgba.Hex("#FFF0A8") : Rgba.Hex("#F2C038");
                    else if (In(x, y, 1.1f)) image[x, y] = Rgba.Hex("#2A1A08");
                }
            return image;
        }

        public const int SealSize = 160;

        // Set in the middle of the court when it was a temple's: a ring of paving round a pair of folded wings, worn,
        // a crack across it. Darker than the stones beside it, so nothing on it is hidden.
        public static PixelImage Seal()
        {
            var image = new PixelImage(SealSize, SealSize);
            const float m = SealSize / 2f;
            Rgba deep = new Rgba(20, 16, 40, 120), edge = new Rgba(146, 134, 190, 90), wing = new Rgba(120, 108, 170, 100);
            for (int y = 0; y < SealSize; y++)
                for (int x = 0; x < SealSize; x++)
                {
                    float dx = x + 0.5f - m, dy = y + 0.5f - m, d = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (d > 78) continue;
                    double turn = (Math.Atan2(dy, dx) / Math.PI + 1) * 12;
                    bool worn = PixelNoise.Value(x / 3, y / 3, 85) > 0.86f;
                    if (d > 76 || d > 61 && d < 62.5f) { if (!worn) image[x, y] = edge; continue; }
                    if (d > 62.5f) { image[x, y] = turn - Math.Floor(turn) < 0.05f ? edge : deep; continue; }
                    // Six marks where the lanterns' lines meet, and the wings.
                    float ax = Math.Abs(dx), fold = 8 + 34 * (float)Math.Sin(Math.Clamp((dy + 46) / 88, 0, 1) * Math.PI * 0.82f);
                    if (dy > -46 && dy < 48 && ax > 3 && ax < fold)
                    {
                        bool barb = ((int)(dy * 1.0f + ax * 0.9f + 400) % 9) < 1;
                        if (ax > fold - 1.6f || barb) { if (!worn) image[x, y] = wing; }
                        else image[x, y] = deep.WithAlpha(90);
                    }
                    else if (d < 58 && Math.Abs(ax) < 1.2f && dy < 50) image[x, y] = wing;
                }
            for (int i = 0; i < 150; i++)
            {
                int x = 6 + i, y = (int)(m + 26 - i * 0.34f + 5 * (PixelNoise.Value(i / 9, 1, 86) - 0.5f));
                if (image.Inside(x, y) && image[x, y].A > 0) image[x, y] = new Rgba(8, 6, 18, 170);
            }
            return image;
        }

        public const int DoorWidth = 96;
        public const int DoorHeight = 78;

        // The door the heroes shut: two leaves of black stone under an arch, wings carved across them, chained over
        // with light. open 0 to 3: how much of the light under it shows (his phase; 0 before he comes).
        public static PixelImage Door(int open)
        {
            var image = new PixelImage(DoorWidth, DoorHeight);
            Rgba[] stone = Tones("1C1930", "322D4E", "4E4774", "7A719F"), leaf = Tones("0C0A18", "181428", "272140", "3D3560");
            const int cx = DoorWidth / 2;
            for (int y = 0; y < DoorHeight; y++)
                for (int x = 0; x < DoorWidth; x++)
                {
                    int ax = x < cx ? cx - 1 - x : x - cx;
                    // The arch: a half circle on two piers.
                    float dy = 46 - y, outer = y < 46 ? (float)Math.Sqrt(ax * ax + dy * dy) : ax;
                    if (outer > 45.5f) continue;
                    if (outer > 33)
                    {
                        double seam = y < 46 ? Math.Atan2(dy, ax) * 9 / Math.PI * 2 : y / 8.0;
                        bool joint = seam - Math.Floor(seam) < 0.1;
                        image[x, y] = joint ? stone[0] : outer > 43.5f ? stone[x < cx ? 3 : 1] : outer < 35 ? stone[0] : (PixelNoise.Hash(x / 3, y / 3, 87) & 7) == 0 ? stone[1] : stone[x < cx ? 2 : 1];
                        continue;
                    }
                    var c = (PixelNoise.Hash(x, y / 4, 88) & 7) == 0 ? leaf[2] : leaf[1];
                    if (outer > 31.5f) c = leaf[0];
                    if (ax < 1) c = open > 0 ? (open > 1 ? Rgba.White : Lilac) : leaf[0];
                    else if (ax < 1 + open) c = Violet.Scale(0.5f + 0.15f * open);
                    // A wing on each leaf, spread up and outward.
                    float wx = ax - 4, wy = y - 26;
                    if (wx > 0 && wx < 25 && wy > -14 + wx * 0.2f - 6 && wy < 34 - wx * 1.1f)
                    {
                        bool barb = (int)(wy + wx * 0.8f + 60) % 6 == 0;
                        c = barb ? leaf[3] : wy < -14 + wx * 0.2f - 3 ? stone[3] : leaf[2];
                    }
                    image[x, y] = c;
                }
            // The chains across it.
            for (int k = 0; k < 2; k++)
                for (int i = -33; i <= 32; i++)
                {
                    int x = cx + i, y = 50 + (k == 0 ? i / 3 : -i / 3) + (33 * 33 - i * i) / 260;
                    if (!image.Inside(x, y)) continue;
                    var c = ((i + 40) & 3) < 2 ? new Rgba(170, 160, 214) : new Rgba(96, 86, 146);
                    image[x, y] = c;
                    image[x, y + 1] = ((i + 40) & 3) == 0 ? c : new Rgba(40, 34, 66);
                }
            // Light on the step before it.
            if (open > 0)
                for (int x = cx - 6 * open; x < cx + 6 * open; x++) image[x, DoorHeight - 1] = Violet.WithAlpha(200);
            return Lined(image, new Rgba(8, 7, 18));
        }

        static PixelImage Lined(PixelImage image, Rgba color)
        {
            var lined = image.Copy();
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    if (image[x, y].A > 0) continue;
                    if (image.IsSet(x - 1, y) || image.IsSet(x + 1, y) || image.IsSet(x, y - 1) || image.IsSet(x, y + 1)) lined[x, y] = color;
                }
            return lined;
        }
    }

    static partial class GroundArt
    {
        static readonly Rgba CourtDark = new Rgba(40, 36, 62, 250);
        static readonly Rgba CourtStone = new Rgba(92, 86, 124, 250);
        static readonly Rgba CourtLight = new Rgba(160, 152, 196, 250);
        static readonly Rgba CourtFlame = new Rgba(196, 160, 255, 250);
        static readonly Rgba CourtFlameDim = new Rgba(126, 88, 214, 250);
        static readonly Rgba CourtCore = new Rgba(255, 252, 255, 250);

        // The court's stone lantern: an open bowl of a lamp between four thin posts under a roof like two folded wings,
        // on a tall fluted column. Its fire is the violet-white of his own light.
        static void CourtLantern(PixelImage image, bool lit, int frame)
        {
            image[11, 0] = image[12, 0] = CourtLight;
            Box(image, 10, 1, 13, 2, CourtLight, CourtStone, CourtDark);
            for (int i = 0; i < 8; i++)
            {
                // The two wings of the roof, their tips turned down.
                int y = 3 + i / 2, drop = i > 5 ? 2 : 1;
                for (int k = 0; k <= drop; k++)
                {
                    image[11 - i, y + k] = k == 0 ? CourtLight : CourtStone;
                    image[12 + i, y + k] = k == 0 ? CourtStone : CourtDark;
                }
            }
            Box(image, 7, 6, 16, 6, CourtLight, CourtStone, CourtDark);
            foreach (int x in new[] { 6, 17 })
                for (int y = 7; y < 14; y++) image[x, y] = x < 12 ? CourtLight : CourtDark;
            Box(image, 5, 14, 18, 15, CourtLight, CourtStone, CourtDark);
            Box(image, 7, 16, 16, 16, CourtStone, CourtDark, CourtDark);
            for (int y = 17; y < 24; y++)
                for (int x = 9; x < 15; x++) image[x, y] = x == 9 ? CourtLight : (x & 1) == 0 ? CourtStone : CourtDark;
            Box(image, 7, 24, 16, 25, CourtLight, CourtStone, CourtDark);
            Box(image, 5, 26, 18, GimmickFoot, CourtLight, CourtStone, CourtDark);
            if (lit)
            {
                Flame(image, 11.5f, 13, 7, 3.2f, frame, CourtCore, CourtFlame, CourtFlameDim);
                Halo(image, 11.5f, 10, 10.5f, CourtFlame);
            }
            else
            {
                image[10, 13] = image[13, 13] = CourtDark;
                image[11, 13] = image[12, 13] = new Rgba(70, 62, 96, 250);
            }
        }
    }
}
