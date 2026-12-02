using System;
using System.Collections.Generic;

namespace Game.Client
{
    // Pixel effects drawn a frame at a time: the swing of a weapon, bursts, rings, sparkles and the ring of a buff.
    // They are greys and white, so a SpriteRenderer's colour tints them (a fire burst comes out orange with a pale
    // core) and one drawing serves every colour. Each is drawn at the size it shows, at 16 pixels a tile like
    // everything else, so its pixels line up with the world's. See Docs/ArtPipeline.md.
    static class EffectArt
    {
        // Frames in a burst, a ring and a sparkle; the view runs through them over a flash's life.
        public const int Frames = 6;
        // Frames in a swing, from the start of the sweep to the end.
        public const int SwingFrames = 5;
        // Frames in a buff ring's turn.
        public const int AuraFrames = 8;
        // How far each side of the way a swing points it reaches, in degrees.
        public const float SwingHalfAngle = 60;

        static readonly Rgba Core = Rgba.White;
        static readonly Rgba Light = new Rgba(214, 214, 214);
        static readonly Rgba Mid = new Rgba(158, 158, 158);
        static readonly Rgba Dim = new Rgba(108, 108, 108);

        // Sizes come in steps of four pixels, so a few drawings serve every radius.
        public static int Diameter(float tiles) => Math.Clamp((int)Math.Round(tiles * TileArt.Size / 4f) * 4, 8, 160);

        // The frame round the tile a [놓기] would build on (WorldView, 2026-11-09): a tile and a pixel each side, its four
        // corners bracketed in white with a dark edge, tinted by the screen (white open, red blocked).
        public const int TargetSize = TileArt.Size + 2;

        public static PixelImage TargetFrame()
        {
            var image = new PixelImage(TargetSize, TargetSize);
            const int arm = 5;
            for (int i = 0; i < arm; i++)
            {
                foreach (var (x, y) in new[] { (i, 0), (0, i), (TargetSize - 1 - i, 0), (TargetSize - 1, i), (i, TargetSize - 1), (0, TargetSize - 1 - i),
                    (TargetSize - 1 - i, TargetSize - 1), (TargetSize - 1, TargetSize - 1 - i) })
                {
                    image[x, y] = Rgba.White;
                }
            }
            return image.Outlined(new Rgba(20, 16, 24, 200));
        }

        // The warning over a boss winding up one of its strongest blows (2026-11-12, AttackWarning.Strong): a red
        // triangle with a white '!' and a dark edge, drawn in its own colours (not tinted).
        public static PixelImage WarningSign()
        {
            const int size = 13;
            var image = new PixelImage(size, size - 1);
            var red = new Rgba(232, 52, 36);
            var shine = new Rgba(255, 120, 90);
            for (int y = 0; y < size - 1; y++)
            {
                int half = y / 2 + 1;
                for (int x = size / 2 - half + 1; x <= size / 2 + half - 1; x++) image[x, y] = y < 3 ? shine : red;
            }
            for (int y = 3; y <= 7; y++) image[size / 2, y] = Rgba.White;
            image[size / 2, 9] = Rgba.White;
            return image.Outlined(new Rgba(40, 8, 8));
        }

        // The mark over the shrine samurai while it waits sheathed (2026-11-28, Docs/Bosses.md 납도 반격): "do not strike".
        // One whole cherry blossom, five notched petals turning slowly round a gold heart with motes of light coming and
        // going round it; round and pink where the strong blow's warning is a red triangle. Its own colours (not tinted).
        // The petals turn a fifth of the way round over the frames, so the loop has no seam.
        public const int SakuraSignFrames = 8;
        public const int SakuraSignSize = 21;

        public static PixelImage SakuraSign(int frame)
        {
            const int size = SakuraSignSize - 2;
            int f = ((frame % SakuraSignFrames) + SakuraSignFrames) % SakuraSignFrames;
            var image = new PixelImage(size, size);
            float c = (size - 1) / 2f;
            double turn = 72.0 * f / SakuraSignFrames;
            var tip = new Rgba(255, 236, 244);
            var body = new Rgba(255, 176, 204);
            var deep = new Rgba(232, 104, 150);
            var vein = new Rgba(200, 68, 120);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c, dy = c - y;
                    float r = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (r < 0.8f) continue;
                    // The angle from the nearest petal's middle, -36..36.
                    double a = Math.Atan2(dy, dx) * 180 / Math.PI - 90 - turn;
                    a = ((a % 72) + 72) % 72;
                    if (a > 36) a -= 72;
                    double off = Math.Abs(a);
                    // A petal: broad, pinched where it meets its neighbour, notched at its tip.
                    double reach = 7.4 * Math.Pow(Math.Cos(off * 2.5 * Math.PI / 180), 0.45) - (off < 6 ? 1.6 - off * 0.2 : 0);
                    if (r > reach) continue;
                    image[x, y] = r < 2.4f ? deep : off < 3.5 && r < 4.6f ? vein : r > reach - 1.5 ? tip : r < 3.6f ? deep : body;
                }
            }
            var heart = new Rgba(255, 214, 110);
            image[(int)c, (int)c] = heart;
            image[(int)c - 1, (int)c] = heart;
            image[(int)c + 1, (int)c] = heart;
            image[(int)c, (int)c - 1] = heart;
            image[(int)c, (int)c + 1] = new Rgba(232, 160, 70);
            var edged = image.Outlined(new Rgba(90, 24, 48));
            // Motes of light at the corners, two at a time, each a round behind the last.
            (int X, int Y)[] motes = { (2, 2), (18, 3), (17, 18), (3, 17) };
            for (int k = 0; k < motes.Length; k++)
            {
                int age = (f + 2 * k) % SakuraSignFrames;
                if (age > 2) continue;
                var (mx, my) = motes[k];
                edged[mx, my] = Rgba.White;
                if (age != 1) continue;
                foreach (var (ox, oy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    if (!edged.IsSet(mx + ox, my + oy)) edged[mx + ox, my + oy] = new Rgba(255, 220, 236, 200);
            }
            return edged;
        }

        // The marks over the black knight's last phase (2026-11-28, Docs/Bosses.md 색 표지): where to stand for the blow
        // that is coming. Near, red: four arrowheads closing on a full dot ("come in close"); far, blue: four arrowheads
        // flying out from an empty ring ("get away"). The arrows move the way they point over the frames, so the two
        // read apart by shape and movement as well as by colour. Their own colours (not tinted).
        public const int ColorSignFrames = 6;
        public const int ColorSignSize = 25;

        public static PixelImage ColorSign(bool near, int frame)
        {
            const int size = ColorSignSize - 2;
            int f = ((frame % ColorSignFrames) + ColorSignFrames) % ColorSignFrames;
            var image = new PixelImage(size, size);
            int c = size / 2;
            var main = near ? new Rgba(232, 52, 36) : new Rgba(52, 128, 240);
            var shine = near ? new Rgba(255, 150, 110) : new Rgba(150, 204, 255);
            int slide = (int)Math.Round(f * 2f / (ColorSignFrames - 1));
            // An arrowhead on each of the four ways: its point at one distance from the middle, its broad end four
            // pixels behind it.
            int point = near ? 6 - slide : 8 + slide, step = near ? 1 : -1;
            for (int k = 0; k <= 3; k++)
            {
                int d = point + step * k;
                for (int w = -k; w <= k; w++)
                {
                    var color = k == 0 ? Rgba.White : Math.Abs(w) == k ? shine : main;
                    image[c + d, c + w] = color;
                    image[c - d, c + w] = color;
                    image[c + w, c + d] = color;
                    image[c + w, c - d] = color;
                }
            }
            // A short tail behind each, so it reads as an arrow and not a wedge.
            for (int k = 4; k <= 5; k++)
            {
                int d = point + step * k;
                if (!near && d < 4) continue;
                image[c + d, c] = main;
                image[c - d, c] = main;
                image[c, c + d] = main;
                image[c, c - d] = main;
            }
            if (near)
            {
                // The full dot they close on.
                for (int y = -1; y <= 1; y++)
                    for (int x = -1; x <= 1; x++)
                        image[c + x, c + y] = x == 0 && y == 0 ? Rgba.White : Math.Abs(x) + Math.Abs(y) == 1 ? shine : main;
            }
            else
            {
                // The empty ring they leave.
                for (int y = -2; y <= 2; y++)
                    for (int x = -2; x <= 2; x++)
                        if (Math.Max(Math.Abs(x), Math.Abs(y)) == 2 && Math.Abs(x) + Math.Abs(y) < 4) image[c + x, c + y] = slide == 0 ? Rgba.White : shine;
            }
            return image.Outlined(near ? new Rgba(48, 8, 8) : new Rgba(8, 16, 56));
        }

        // Cherry blossom for the shrine samurai's fight (2026-11-12, the person: "make the blossom stand out, more
        // splendid"), drawn in its own colours: a single petal, notched at its broad end, pale or deep (kind 0, 1), or a
        // whole five-petal flower with a gold heart (kind 2). A faint dark edge keeps them on a pale floor.
        public static PixelImage Petal(int kind)
        {
            if (kind == 2)
            {
                const int size = 9;
                var flower = new PixelImage(size, size);
                float c = (size - 1) / 2f;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        for (int k = 0; k < 5; k++)
                        {
                            double a = (90 + 72 * k) * System.Math.PI / 180;
                            float px = c + 2.3f * (float)System.Math.Cos(a), py = c - 2.3f * (float)System.Math.Sin(a);
                            float d = (x - px) * (x - px) + (y - py) * (y - py);
                            if (d > 2.1f) continue;
                            // Paler toward the tip, deeper toward the heart.
                            float out2 = (x - c) * (x - c) + (y - c) * (y - c);
                            flower[x, y] = out2 > 9 ? new Rgba(255, 228, 238) : out2 > 4 ? new Rgba(255, 178, 204) : new Rgba(236, 112, 152);
                        }
                    }
                }
                flower[(int)c, (int)c] = new Rgba(255, 214, 110);
                return flower.Outlined(new Rgba(90, 24, 48, 150));
            }
            // Tilted, broad and notched at the top right, narrowing to its foot at the bottom left.
            string[] rows =
            {
                "...a.a",
                "..abbb",
                ".abbbc",
                "abbbc.",
                ".bcc..",
                ".c....",
            };
            var light = kind == 0 ? new Rgba(255, 238, 244) : new Rgba(255, 196, 214);
            var body = kind == 0 ? new Rgba(255, 178, 204) : new Rgba(240, 120, 160);
            var deep = kind == 0 ? new Rgba(234, 116, 156) : new Rgba(196, 64, 112);
            var image = new PixelImage(6, 6);
            for (int y = 0; y < 6; y++)
                for (int x = 0; x < 6; x++)
                    image[x, y] = rows[y][x] switch { 'a' => light, 'b' => body, 'c' => deep, _ => image[x, y] };
            return image.Outlined(new Rgba(90, 24, 48, 150));
        }

        // The line a cut leaves (2026-11-13, the samurai): not a bar but a blade of light, a point at each end and full in
        // the middle, bowed a little like the katana that made it; a white core, a pale steel-blue body and a blush of
        // blossom pink at its edges, in its own colours (not tinted). Drawn along +x, as long as asked.
        public static PixelImage Slash(int length)
        {
            const int half = 4;
            float bow = Math.Min(3, length / 28f);
            var image = new PixelImage(length, 2 * half + 1 + (int)Math.Ceiling(bow));
            for (int x = 0; x < length; x++)
            {
                float t = (x + 0.5f) / length;
                // Fat through the middle, drawn out to a point at each end.
                float wide = half * (float)Math.Pow(Math.Sin(Math.PI * t), 0.55);
                float middle = half + bow * (1 - (float)Math.Sin(Math.PI * t));
                for (int y = 0; y < image.Height; y++)
                {
                    float off = Math.Abs(y - middle);
                    if (off > wide + 0.35f) continue;
                    image[x, y] = SlashColour(wide < 0.01f ? 0 : off / Math.Max(1, wide), wide, x, y);
                }
            }
            return image;
        }

        // The same blade of light bent round an arc: a sweep across the front (a wedge) or right round (a turn). The arc
        // is centred on +x from the middle of the picture, so many degrees wide, its radius in pixels.
        public static PixelImage SlashArc(int radius, int degrees)
        {
            const int half = 4;
            int size = 2 * (radius + half) + 2;
            var image = new PixelImage(size, size);
            float centre = size / 2f, span = degrees / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x + 0.5f - centre, v = centre - (y + 0.5f);
                    float angle = (float)(Math.Atan2(v, u) * 180 / Math.PI);
                    if (Math.Abs(angle) > span) continue;
                    float wide = half * (float)Math.Pow(Math.Cos(angle / span * Math.PI / 2), 0.55);
                    float off = Math.Abs((float)Math.Sqrt(u * u + v * v) - radius);
                    if (off > wide + 0.35f) continue;
                    image[x, y] = SlashColour(off / Math.Max(1, wide), wide, x, y);
                }
            }
            return image;
        }

        // Across a cut's line: white at its heart, then pale steel, then blossom, the outermost pixels thinned out.
        static Rgba SlashColour(float across, float wide, int x, int y)
        {
            if (across < 0.3f || wide < 1.2f) return Rgba.White;
            if (across < 0.62f) return new Rgba(206, 226, 250);
            if (across < 0.9f) return new Rgba(255, 176, 206, 230);
            return ((x + y) & 1) == 0 ? new Rgba(255, 150, 190, 150) : Rgba.Clear;
        }

        // A rock in flight or falling (the vein eater's throws and cave-in, 2026-11-12), drawn in its own colours.
        public static PixelImage Rock(int size)
        {
            var image = new PixelImage(size, size);
            float r = size / 2f - 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - r) / r, dy = (y - r) / (r * 0.85f);
                    float d = dx * dx + dy * dy;
                    if (d > 1) continue;
                    image[x, y] = dx + dy < -0.6f ? new Rgba(170, 154, 136) : dx + dy > 0.7f ? new Rgba(70, 58, 52) : (x * 5 + y * 3) % 7 == 0 ? new Rgba(92, 78, 70) : new Rgba(124, 108, 96);
                }
            }
            return image.Outlined(new Rgba(24, 16, 14));
        }

        // A web left on the floor (2026-11-13, the silk mother, HazardShape.Web): spokes from its middle, not quite
        // evenly, joined by rings of thread that sag between them. Each of a few kinds is a little different.
        public static PixelImage Web(int diameter, int kind)
        {
            var image = new PixelImage(diameter, diameter);
            float r = diameter / 2f - 1;
            float cx = diameter / 2f - 0.5f, cy = cx;
            var thread = new Rgba(236, 236, 244, 205);
            var faint = new Rgba(222, 222, 236, 120);
            var knot = new Rgba(255, 255, 255, 240);
            const int spokes = 11;
            var angles = new float[spokes];
            for (int i = 0; i < spokes; i++) angles[i] = (i + (PixelNoise.Value(i, kind, 91) - 0.5f) * 0.5f) * 2 * (float)System.Math.PI / spokes;
            void Thread(float x0, float y0, float x1, float y1, Rgba color)
            {
                int steps = (int)(System.Math.Max(System.Math.Abs(x1 - x0), System.Math.Abs(y1 - y0)) * 1.5f) + 1;
                for (int i = 0; i <= steps; i++)
                {
                    int x = (int)System.Math.Round(x0 + (x1 - x0) * i / steps), y = (int)System.Math.Round(y0 + (y1 - y0) * i / steps);
                    if (image.Inside(x, y) && image[x, y].A < color.A) image[x, y] = color;
                }
            }
            // A thin veil under it, so the patch reads as a patch on any floor.
            for (int y = 0; y < diameter; y++)
                for (int x = 0; x < diameter; x++)
                {
                    float d = (float)System.Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / r;
                    if (d <= 0.97f && ((x + y) & 1) == 0) image[x, y] = new Rgba(210, 210, 228, d > 0.8f ? 26 : 44);
                }
            for (int i = 0; i < spokes; i++)
            {
                float reach = r * (0.9f + 0.1f * PixelNoise.Value(i, kind, 92));
                Thread(cx, cy, cx + (float)System.Math.Cos(angles[i]) * reach, cy + (float)System.Math.Sin(angles[i]) * reach, thread);
            }
            foreach (float ring in new[] { 0.24f, 0.46f, 0.68f, 0.88f })
            {
                for (int i = 0; i < spokes; i++)
                {
                    int next = (i + 1) % spokes;
                    float a = r * ring * (0.94f + 0.1f * PixelNoise.Value(i, kind + (int)(ring * 100), 93));
                    float b = r * ring * (0.94f + 0.1f * PixelNoise.Value(next, kind + (int)(ring * 100), 93));
                    float ax = cx + (float)System.Math.Cos(angles[i]) * a, ay = cy + (float)System.Math.Sin(angles[i]) * a;
                    float bx = cx + (float)System.Math.Cos(angles[next]) * b, by = cy + (float)System.Math.Sin(angles[next]) * b;
                    // Sagging toward the middle between two spokes.
                    float mx = (ax + bx) / 2 + (cx - (ax + bx) / 2) * 0.12f, my = (ay + by) / 2 + (cy - (ay + by) / 2) * 0.12f;
                    Thread(ax, ay, mx, my, ring > 0.8f ? thread : faint);
                    Thread(mx, my, bx, by, ring > 0.8f ? thread : faint);
                    int kx = (int)System.Math.Round(ax), ky = (int)System.Math.Round(ay);
                    if (image.Inside(kx, ky)) image[kx, ky] = knot;
                }
            }
            return image;
        }

        public const int VenomFrames = 4;

        // A pool of venom on the floor (HazardShape.Venom): a sickly green puddle with a dark rim and a ragged edge,
        // bubbles rising and bursting on it frame by frame.
        public static PixelImage VenomPool(int diameter, int frame)
        {
            var image = new PixelImage(diameter, diameter);
            float r = diameter / 2f - 1;
            float cx = diameter / 2f - 0.5f, cy = cx;
            for (int y = 0; y < diameter; y++)
                for (int x = 0; x < diameter; x++)
                {
                    float dx = x - cx, dy = y - cy;
                    float d = (float)System.Math.Sqrt(dx * dx + dy * dy) / r;
                    double angle = System.Math.Atan2(dy, dx);
                    float edge = 0.9f + 0.07f * (float)System.Math.Sin(angle * 5 + 1) + 0.04f * (float)System.Math.Sin(angle * 11);
                    if (d > edge) continue;
                    image[x, y] = d > edge - 0.09f ? new Rgba(38, 78, 34, 225)
                        : d > edge - 0.2f ? new Rgba(74, 138, 52, 205)
                        : PixelNoise.Value(x, y, 60 + frame / 2) > 0.965f ? new Rgba(196, 248, 130, 220)
                        : new Rgba(104, 180, 64, 190);
                }
            // Bubbles: each swells over the frames and bursts to a ring.
            for (int i = 0; i < 5; i++)
            {
                float a = PixelNoise.Value(i, diameter, 71) * 6.283f, at = PixelNoise.Value(i, diameter, 72) * 0.6f * r;
                int bx = (int)(cx + System.Math.Cos(a) * at), by = (int)(cy + System.Math.Sin(a) * at);
                int age = (frame + i) % VenomFrames;
                if (age == VenomFrames - 1)
                {
                    foreach (var (ox, oy) in new[] { (-2, 0), (2, 0), (0, -2), (0, 2) })
                        if (image.Inside(bx + ox, by + oy) && image[bx + ox, by + oy].A > 0) image[bx + ox, by + oy] = new Rgba(214, 255, 150, 230);
                    continue;
                }
                for (int oy = -age; oy <= age; oy++)
                    for (int ox = -age; ox <= age; ox++)
                    {
                        if (ox * ox + oy * oy > age * age + 1 || !image.Inside(bx + ox, by + oy) || image[bx + ox, by + oy].A == 0) continue;
                        image[bx + ox, by + oy] = ox + oy < 0 ? new Rgba(214, 255, 150, 235) : new Rgba(150, 226, 92, 225);
                    }
            }
            return image;
        }

        // A gob of venom or of silk in flight.
        public static PixelImage Glob(int size, bool silk)
        {
            var image = new PixelImage(size + 3, size);
            float r = size / 2f - 0.5f;
            var light = silk ? Rgba.White : new Rgba(214, 255, 150);
            var main = silk ? new Rgba(232, 232, 242) : new Rgba(150, 226, 92);
            var dark = silk ? new Rgba(176, 176, 200) : new Rgba(74, 138, 52);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size + 3; x++)
                {
                    // A ball at the front (the right), drawn out into a tail behind it.
                    float dx = (x - 3 - r) / r, dy = (y - r) / r;
                    float d = dx * dx + dy * dy;
                    bool tail = x < 3 + r && System.Math.Abs(y - r) <= r * (x / (3 + r)) * 0.8f;
                    if (d > 1 && !tail) continue;
                    image[x, y] = d <= 1 && dx - dy > 0.5f ? light : d <= 1 && dx - dy < -0.7f ? dark : main;
                }
            return image.Outlined(silk ? new Rgba(120, 120, 150) : new Rgba(24, 48, 22));
        }

        // A shockwave's ring (2026-11-19): a hard white outer edge and, inside it, a band of thickness pixels fading
        // inward, the floor showing through, so it reads as a ripple rather than a solid hoop.
        public static PixelImage Shockwave(int diameter, int thickness)
        {
            var image = new PixelImage(diameter, diameter);
            float centre = diameter / 2f;
            float outer = centre - 0.5f;
            for (int y = 0; y < diameter; y++)
            {
                for (int x = 0; x < diameter; x++)
                {
                    float r = Distance(x, y, centre);
                    if (r > outer || r < outer - thickness - 2) continue;
                    float depth = outer - r;
                    // A thick ring's hard edge is two pixels.
                    image[x, y] = depth < (thickness >= 4 ? 2 : 1) ? Core : depth < thickness ? new Rgba(Light.R, Light.G, Light.B, 200) : new Rgba(Mid.R, Mid.G, Mid.B, 90);
                }
            }
            return image;
        }

        // A ring of light opening out: thick and bright at first, then thinner and dimmer, and broken into bits at
        // the end. For novas, summons and anything that spreads from a spot.
        public static PixelImage Ring(int diameter, int frame)
        {
            var image = new PixelImage(diameter, diameter);
            float t = (frame + 1f) / Frames;
            float centre = diameter / 2f;
            float outer = centre * (0.5f + 0.5f * t);
            float thickness = Math.Max(1.5f, (1 - t) * 0.22f * diameter + 1);
            for (int y = 0; y < diameter; y++)
            {
                for (int x = 0; x < diameter; x++)
                {
                    float r = Distance(x, y, centre);
                    if (r > outer || r < outer - thickness) continue;
                    if (frame >= Frames - 2 && Hash(x, y, frame) % 3 == 0) continue;
                    float depth = (outer - r) / thickness;
                    var color = depth < 0.34f ? Core : depth < 0.67f ? Light : Mid;
                    image[x, y] = frame >= Frames - 2 ? Fade(color) : color;
                }
            }
            return image;
        }

        // A whirl: three blades of light sweeping round the middle, turning further each frame and thinning out at the
        // end, for spinning strikes (whirlwind, blade storm) and storms of ice (blizzard).
        public static PixelImage Vortex(int diameter, int frame)
        {
            var image = new PixelImage(diameter, diameter);
            float t = (frame + 1f) / Frames;
            float centre = diameter / 2f;
            float outer = centre - 1;
            double turn = t * Math.PI * 1.4;
            for (int y = 0; y < diameter; y++)
            {
                for (int x = 0; x < diameter; x++)
                {
                    float r = Distance(x, y, centre);
                    if (r > outer || r < outer * 0.25f) continue;
                    double angle = Math.Atan2(y + 0.5 - centre, x + 0.5 - centre) - turn - r / outer * 1.6;
                    // Three arms: how near this pixel is to the middle of one, 0 at its middle and 1 between arms.
                    double arm = Math.Abs(((angle / (2 * Math.PI / 3)) % 1 + 1) % 1 - 0.5) * 2;
                    double width = 0.35 * (1 - t * 0.5);
                    if (arm > width) continue;
                    if (frame >= Frames - 2 && Hash(x, y, frame) % 3 == 0) continue;
                    float edge = (float)(arm / width);
                    var color = edge < 0.35f ? Core : edge < 0.7f ? Light : Mid;
                    image[x, y] = frame >= Frames - 2 ? Fade(color) : color;
                }
            }
            return image;
        }

        // A blast: a disc that fills out with a white-hot middle, then hollows from the inside and breaks up, with
        // sparks thrown past its edge.
        public static PixelImage Burst(int diameter, int frame)
        {
            var image = new PixelImage(diameter, diameter);
            float t = (frame + 1f) / Frames;
            float centre = diameter / 2f;
            float outer = (centre - 1) * (0.5f + 0.4f * (float)Math.Sqrt(t));
            float hollow = t < 0.45f ? 0 : outer * (t - 0.45f) / 0.55f;
            for (int y = 0; y < diameter; y++)
            {
                for (int x = 0; x < diameter; x++)
                {
                    float r = Distance(x, y, centre);
                    if (r > outer || r < hollow) continue;
                    // The last frames thin out to a checkerboard.
                    if (frame >= Frames - 2 && ((x + y + frame) & 1) == 0) continue;
                    float band = (r - hollow) / Math.Max(1, outer - hollow);
                    var color = frame < 2 ? (band < 0.6f ? Core : Light) : band < 0.3f ? Light : band < 0.7f ? Core : Mid;
                    image[x, y] = color;
                }
            }
            // Sparks: eight short streaks flying out, each at its own angle.
            int sparks = 8;
            for (int i = 0; i < sparks; i++)
            {
                double angle = (i + (Hash(i, diameter, 7) % 100) / 200.0) / sparks * Math.PI * 2;
                float reach = Math.Min(centre - 1, outer + 1 + t * centre * 0.25f);
                for (int step = 0; step < 2; step++)
                {
                    int x = (int)Math.Floor(centre + Math.Cos(angle) * (reach - step));
                    int y = (int)Math.Floor(centre + Math.Sin(angle) * (reach - step));
                    if (image.Inside(x, y)) image[x, y] = step == 0 ? Core : Mid;
                }
            }
            return image;
        }

        // Sparkles rising: little four-pointed stars that twinkle up and away. For healing, food and buffs.
        public static PixelImage Sparkles(int diameter, int frame)
        {
            var image = new PixelImage(diameter, diameter);
            float t = (frame + 1f) / Frames;
            int count = Math.Clamp(diameter / 4, 4, 12);
            for (int i = 0; i < count; i++)
            {
                // Spread round the middle, each a little later than the last.
                double angle = (i + 0.5) / count * Math.PI * 2 + (Hash(i, diameter, 3) % 60) / 100.0;
                float spread = (diameter / 2f - 3) * (0.45f + 0.55f * ((Hash(i, diameter, 5) % 100) / 100f));
                float rise = t * diameter * 0.3f;
                int x = (int)Math.Round(diameter / 2f + Math.Cos(angle) * spread);
                int y = (int)Math.Round(diameter / 2f + Math.Sin(angle) * spread * 0.7f - diameter * 0.12f + rise);
                bool big = (i + frame) % 3 == 0 && frame < Frames - 1;
                var color = frame >= Frames - 2 ? Mid : Core;
                Plot(image, x, y, color);
                Plot(image, x + 1, y, Light);
                Plot(image, x - 1, y, Light);
                Plot(image, x, y + 1, Light);
                Plot(image, x, y - 1, Light);
                if (!big) continue;
                Plot(image, x + 2, y, Dim);
                Plot(image, x - 2, y, Dim);
                Plot(image, x, y + 2, Dim);
                Plot(image, x, y - 2, Dim);
            }
            return image;
        }

        // A blow landing: a white star of eight spikes, long and short in turn, that snaps out to its full reach and
        // then comes away from the middle as it fades.
        public static PixelImage Impact(int diameter, int frame)
        {
            var image = new PixelImage(diameter, diameter);
            float t = (frame + 1f) / Frames;
            float centre = diameter / 2f;
            float reach = (centre - 0.5f) * (t < 0.35f ? 0.6f + t / 0.35f * 0.4f : 1);
            float gap = t < 0.5f ? 0 : reach * (t - 0.5f) / 0.5f * 0.8f;
            for (int k = 0; k < 8; k++)
            {
                double angle = k * Math.PI / 4;
                float length = k % 2 == 0 ? reach : reach * 0.55f;
                for (float r = gap; r <= length; r += 0.5f)
                {
                    int x = (int)Math.Floor(centre + Math.Cos(angle) * r);
                    int y = (int)Math.Floor(centre + Math.Sin(angle) * r);
                    float along = r / Math.Max(1, length);
                    var color = along < 0.35f ? Core : along < 0.7f ? Light : Mid;
                    Plot(image, x, y, frame >= Frames - 2 ? Fade(color) : color);
                }
            }
            if (t < 0.4f)
            {
                int c = (int)Math.Floor(centre);
                Plot(image, c, c, Core);
                Plot(image, c - 1, c, Core);
                Plot(image, c, c - 1, Core);
                Plot(image, c - 1, c - 1, Core);
            }
            return image;
        }

        // A weapon's swing: a crescent pointing along +x, swept from its upper end (+SwingHalfAngle) down to its
        // lower, the way the weapon in hand turns. The newest part of the sweep is white and the trail behind it dims
        // and breaks up; in the last frames the trail catches up, leaving a thin tail.
        public static PixelImage Swing(int diameter, int frame)
        {
            var image = new PixelImage(diameter, diameter);
            float progress = (frame + 1f) / SwingFrames;
            float centre = diameter / 2f;
            float outer = centre - 0.5f;
            float span = SwingHalfAngle * 2;
            float lead = SwingHalfAngle - span * Math.Min(1, progress * 1.25f);
            float tail = progress <= 0.6f ? SwingHalfAngle : SwingHalfAngle - (SwingHalfAngle - lead - 20) * (progress - 0.6f) / 0.4f;
            for (int y = 0; y < diameter; y++)
            {
                for (int x = 0; x < diameter; x++)
                {
                    float u = x + 0.5f - centre;
                    // Row 0 is the top: up is positive here, as in the game.
                    float v = centre - (y + 0.5f);
                    float r = (float)Math.Sqrt(u * u + v * v);
                    float angle = (float)(Math.Atan2(v, u) * 180 / Math.PI);
                    if (angle < lead || angle > tail || r > outer) continue;
                    // Thickest in the middle of the sweep, thin at its ends.
                    float inner = outer * (0.4f + 0.38f * Math.Abs(angle) / SwingHalfAngle);
                    if (r < inner) continue;
                    float age = (angle - lead) / span;
                    bool rim = r > outer - 1.5f;
                    if (age >= 0.6f && ((x + y) & 1) == 0) continue;
                    image[x, y] = age < 0.15f || (rim && age < 0.4f) ? Core : age < 0.35f || rim ? Light : age < 0.6f ? Mid : Dim;
                }
            }
            return image;
        }

        // The ring a buff keeps round its player: a dotted circle whose dashes walk round, a step a frame.
        public static PixelImage Aura(int diameter, int frame)
        {
            var image = new PixelImage(diameter, diameter);
            float centre = diameter / 2f;
            float radius = centre - 1;
            const int dashes = 12;
            for (int y = 0; y < diameter; y++)
            {
                for (int x = 0; x < diameter; x++)
                {
                    float r = Distance(x, y, centre);
                    if (r > radius || r < radius - 1.5f) continue;
                    double angle = Math.Atan2(y + 0.5 - centre, x + 0.5 - centre) / (Math.PI * 2) + 1;
                    int slice = (int)Math.Floor(angle * dashes * 2 + frame * 2.0 / AuraFrames * 2) % 4;
                    if (slice == 3) continue;
                    image[x, y] = slice == 0 ? Core : slice == 1 ? Light : Mid;
                }
            }
            return image;
        }

        static float Distance(int x, int y, float centre)
        {
            float u = x + 0.5f - centre;
            float v = y + 0.5f - centre;
            return (float)Math.Sqrt(u * u + v * v);
        }

        static Rgba Fade(Rgba color) => color.R > Mid.R ? Mid : Dim;

        static void Plot(PixelImage image, int x, int y, Rgba color)
        {
            if (image.Inside(x, y) && (!image.IsSet(x, y) || image[x, y].R < color.R)) image[x, y] = color;
        }

        // A fixed scramble, so the same frame always comes out the same.
        static int Hash(int a, int b, int c)
        {
            unchecked
            {
                uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663) ^ (uint)(c * 83492791);
                h ^= h >> 13;
                h *= 0x5bd1e995;
                h ^= h >> 15;
                return (int)(h & 0x7fffffff);
            }
        }
    
        // The flame under a monster with burn stacks (W1 화염술사): tongues that lick up and down; the view scales it
        // with the stacks.
        public const int BurnFrames = 3;

        public static PixelImage BurnFlame(int frame)
        {
            const int width = 16, height = 12;
            var image = new PixelImage(width, height);
            var hot = Rgba.Hex("#FFE07A");
            var main = Rgba.Hex("#FF8A3C");
            var deep = Rgba.Hex("#C8401E");
            for (int x = 1; x < width - 1; x++)
            {
                // Each tongue rises and falls a step out of time with its neighbours.
                int edge = Math.Min(x, width - 1 - x);
                int reach = Math.Min(height - 2, 3 + edge + ((x * 5 + frame * 3) % 4)) - (x % 3 == 1 ? 2 : 0);
                for (int y = height - 1; y >= height - reach && y >= 0; y--)
                {
                    int up = height - 1 - y;
                    image[x, y] = up >= reach - 1 ? deep.WithAlpha(180) : up < reach / 3 ? deep : (up + x + frame) % 3 == 0 ? hot : main;
                }
            }
            return image;
        }

        // Sparks over a monster that lightning left 감전 or 마비 (W1 전격술사): three short jagged bolts about the
        // body that jump to new places each frame; the view brightens and grows them for paralysis.
        public const int ShockFrames = 4;

        public static PixelImage ShockSpark(int frame)
        {
            const int size = 16;
            var image = new PixelImage(size, size);
            var hot = Rgba.Hex("#FFFBD0");
            var main = Rgba.Hex("#FFE14A");
            var deep = Rgba.Hex("#7FD4FF");
            // Where each of the three bolts starts, by frame: never the same corner twice running.
            int[,] starts = { { 2, 2, 11, 1, 6, 9 }, { 9, 1, 1, 7, 12, 8 }, { 4, 0, 12, 4, 2, 9 }, { 11, 3, 3, 8, 8, 9 } };
            for (int bolt = 0; bolt < 3; bolt++)
            {
                int x = starts[frame % ShockFrames, bolt * 2], y = starts[frame % ShockFrames, bolt * 2 + 1];
                int dx = (bolt + frame) % 2 == 0 ? 1 : -1;
                for (int step = 0; step < 6; step++)
                {
                    if (x < 0 || x >= size || y < 0 || y >= size) break;
                    image[x, y] = step <= 1 ? hot : step == 5 ? deep : main;
                    // A zigzag: down one, then aside one, turning back each time.
                    if (step % 2 == 0) y++;
                    else x += step % 4 == 1 ? dx : -dx;
                }
            }
            return image;
        }

        // Over the head of a monster made afraid (광기의 함성, W1 R4 뒤): a pale face-high "!" between two drops of cold
        // sweat that fly off to the sides and fall, in the dark violet the body flickers in. Four frames.
        public const int FearFrames = 4;

        public static PixelImage FearMark(int frame)
        {
            var image = new PixelImage(11, 9);
            var pale = Rgba.Hex("#F0DCFF");
            var main = Rgba.Hex("#B070E8");
            var deep = Rgba.Hex("#4A1E78");
            frame %= FearFrames;
            // The "!": a bar and a dot, outlined dark so it stands on any ground; it shakes a pixel on odd frames.
            int bx = 5 + (frame % 2 == 1 ? 1 : 0);
            image.Fill(bx - 1, 0, 3, 9, deep);
            image.Fill(bx, 1, 1, 4, pale);
            image[bx, 5] = main;
            image[bx, 7] = pale;
            image[bx, 6] = deep;
            // The drops: out and down a pixel each frame, gone on the last.
            if (frame < 3)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    int x = 5 + side * (3 + frame), y = 2 + frame;
                    if (x < 0 || x > 10) continue;
                    image[x, y] = main;
                    image[x, y + 1] = pale;
                    if (y + 2 < 9) image[x, y + 2] = deep;
                    image[x, y - 1] = deep;
                }
            }
            return image;
        }

        // Over a boss that is slowed or whose blow is put off (W1 R4 뒤): a small hourglass of ice, its sand running
        // down over four frames, in the cold blue the boss is tinted.
        public const int SlowFrames = 4;

        public static PixelImage SlowMark(int frame)
        {
            var colors = new Dictionary<char, Rgba>
            {
                ['d'] = Rgba.Hex("#1E3A5C"),
                ['M'] = Rgba.Hex("#7FC4F0"),
                ['L'] = Rgba.Hex("#E4F6FF"),
                ['g'] = Rgba.Hex("#3E6E9C"),
                ['s'] = Rgba.Hex("#FFFFFF"),
            };
            string[][] frames =
            {
                new[] { "ddddddd", "dLMMMMd", ".dsssd.", ".dsssd.", "..dsd..", "...d...", "..dgd..", ".dgggd.", ".dgggd.", "dLMMMMd", "ddddddd" },
                new[] { "ddddddd", "dLMMMMd", ".dgggd.", ".dsssd.", "..dsd..", "...s...", "..dgd..", ".dgggd.", ".dgssd.", "dLMMMMd", "ddddddd" },
                new[] { "ddddddd", "dLMMMMd", ".dgggd.", ".dgsgd.", "..dsd..", "...d...", "..dsd..", ".dgsgd.", ".dsssd.", "dLMMMMd", "ddddddd" },
                new[] { "ddddddd", "dLMMMMd", ".dgggd.", ".dgggd.", "..dgd..", "...s...", "..dgd..", ".dsssd.", ".dsssd.", "dLMMMMd", "ddddddd" },
            };
            return PixelImage.FromRows(colors, frames[frame % SlowFrames]);
        }

        // The ranger's mark over a monster (W1 레인저): a red sight, a ring broken by four ticks pointing in, a dot at the
        // middle. One frame; the view pulses it.
        public static PixelImage MarkReticle()
        {
            const int size = 16;
            var image = new PixelImage(size, size);
            var main = Rgba.Hex("#FF4A3D");
            var hot = Rgba.Hex("#FFD2C8");
            var deep = Rgba.Hex("#8A1A16");
            float c = (size - 1) / 2f;
            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    float dx = x - c, dy = y - c;
                    float r = MathF.Sqrt(dx * dx + dy * dy);
                    bool gap = Math.Abs(dx) < 1.5f || Math.Abs(dy) < 1.5f;
                    if (r >= 5.6f && r < 6.8f && !gap) image[x, y] = main;
                    else if (r >= 6.8f && r < 7.6f && !gap) image[x, y] = deep.WithAlpha(200);
                }
            }
            // Four ticks across the gaps, pointing in.
            for (int t = 0; t < 4; t++)
            {
                image[7, t] = image[8, t] = t == 3 ? hot : main;
                image[7, size - 1 - t] = image[8, size - 1 - t] = t == 3 ? hot : main;
                image[t, 7] = image[t, 8] = t == 3 ? hot : main;
                image[size - 1 - t, 7] = image[size - 1 - t, 8] = t == 3 ? hot : main;
            }
            image[7, 7] = image[8, 8] = hot;
            image[7, 8] = image[8, 7] = main;
            // A dark edge wherever the red meets nothing (inside the ring, round the ticks and the dot), so the sight
            // still reads over a red or a pale monster.
            var edge = Rgba.Hex("#2A0A0C").WithAlpha(210);
            var rim = new System.Collections.Generic.List<(int X, int Y)>();
            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    if (image[x, y].A != 0) continue;
                    bool beside = (x > 0 && Lit(image[x - 1, y])) || (x < size - 1 && Lit(image[x + 1, y])) || (y > 0 && Lit(image[x, y - 1])) || (y < size - 1 && Lit(image[x, y + 1]));
                    if (beside) rim.Add((x, y));
                }
            }
            foreach (var (x, y) in rim) image[x, y] = edge;
            return image;

            bool Lit(Rgba colour) => colour.A == 255;
        }

        // The priest's holy shield over a player (W1 사제): a pale gold bubble, its rim bright on top and its middle
        // nearly clear, so the body still shows through.
        public static PixelImage HolyBubble()
        {
            const int size = 24;
            var image = new PixelImage(size, size);
            var rim = Rgba.Hex("#FFE9A8");
            var hot = Rgba.Hex("#FFFFFF");
            var deep = Rgba.Hex("#C9962E");
            float c = (size - 1) / 2f;
            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    float dx = x - c, dy = y - c;
                    float r = MathF.Sqrt(dx * dx + dy * dy);
                    if (r > 11.4f) continue;
                    if (r >= 10.3f) image[x, y] = dy < 0 ? rim : deep.WithAlpha(220);
                    else if (r >= 9.2f) image[x, y] = rim.WithAlpha(110);
                    else image[x, y] = rim.WithAlpha(34);
                }
            }
            // A glint on the upper left of the bubble.
            image[6, 5] = image[7, 5] = image[5, 6] = hot;
            image[5, 7] = hot.WithAlpha(180);
            return image;
        }

        // The guardian angel over a player (W1 사제): a gold halo with two small white wings.
        public static PixelImage AngelHalo()
        {
            var image = new PixelImage(16, 8);
            var gold = Rgba.Hex("#FFD54A");
            var hot = Rgba.Hex("#FFF6C8");
            var deep = Rgba.Hex("#9A6A12");
            var wing = Rgba.Hex("#F4F7FF");
            var shade = Rgba.Hex("#A9B6D8");
            // The halo: a flat ring in the middle.
            string[] halo =
            {
                "..DGGGD..",
                ".GH...GG.",
                ".DG...GD.",
                "..DGGGD..",
            };
            for (int y = 0; y < halo.Length; y++)
            for (int x = 0; x < halo[y].Length; x++)
            {
                char ch = halo[y][x];
                if (ch == 'G') image[x + 3, y + 2] = gold;
                else if (ch == 'H') image[x + 3, y + 2] = hot;
                else if (ch == 'D') image[x + 3, y + 2] = deep;
            }
            // Two wings beside it, feathers pointing out and up.
            string[] left =
            {
                "ww...",
                "www..",
                ".wwws",
                "..ss.",
            };
            for (int y = 0; y < left.Length; y++)
            for (int x = 0; x < left[y].Length; x++)
            {
                char ch = left[y][x];
                if (ch == '.') continue;
                var colour = ch == 'w' ? wing : shade;
                image[x, y + 1] = colour;
                image[15 - x, y + 1] = colour;
            }
            return image;
        }

        // A blessing on a player (W1 사제): a small four-pointed gold star that circles them.
        public static PixelImage GraceMote()
        {
            var image = new PixelImage(5, 5);
            var gold = Rgba.Hex("#FFD54A");
            var hot = Rgba.Hex("#FFFFFF");
            image[2, 0] = image[2, 4] = image[0, 2] = image[4, 2] = gold.WithAlpha(200);
            image[2, 1] = image[2, 3] = image[1, 2] = image[3, 2] = gold;
            image[2, 2] = hot;
            return image;
        }
}
}
