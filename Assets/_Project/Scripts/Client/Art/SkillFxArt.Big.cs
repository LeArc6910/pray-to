using System;

namespace Game.Client
{
    // The large pieces the reworked class effects are built from (Docs/PlayerMotion.md 5), for every class: one of these
    // fills what a dozen small pieces would, so a skill can be large without going over its count of pieces.
    static partial class SkillFxArt
    {
        // A sweep's frame: how many degrees, how far it has worn (0 whole to 3 a few last lines), and turned the other way.
        public static int ArcFrame(int degrees, int worn, bool clockwise = false) => (Math.Clamp(degrees, 10, 360) & 511) + 512 * Math.Clamp(worn, 0, 3) + (clockwise ? 2048 : 0);

        // A blade's whole sweep round +x, broad as half its radius: white along its outer edge, darkening inward, combed
        // into lines along its length where it starts and as it wears. Its head is counterclockwise unless turned.
        static PixelImage Arc(Rgba[] r, int radius, int frame)
        {
            int degrees = frame & 511, worn = frame >> 9 & 3;
            bool clockwise = (frame & 2048) != 0;
            int size = 2 * (radius + 1) + 2;
            var image = new PixelImage(size, size);
            float centre = size / 2f, span = degrees / 2f, thick = Math.Clamp(radius * 0.5f, 5, 26);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x + 0.5f - centre, v = centre - (y + 0.5f), far = (float)Math.Sqrt(u * u + v * v), depth = radius - far;
                    if (depth < -0.5f || depth > thick) continue;
                    float angle = (float)(Math.Atan2(v, u) * 180 / Math.PI);
                    if (clockwise) angle = -angle;
                    float along = (angle + span) / (2 * span);
                    if (along < 0 || along > 1) continue;
                    // Swelling to three quarters of the way and coming to a point at the head.
                    float wide = thick * (along < 0.78f ? (float)Math.Pow(along / 0.78f, 0.8) : (float)Math.Sqrt(Math.Max(0, 1 - (along - 0.78f) / 0.22f)));
                    float across = depth / Math.Max(1, wide);
                    if (across > 1) continue;
                    // Each line round the middle starts somewhere of its own, further on toward the inside and as it wears.
                    int line = (int)Math.Floor(depth + 0.5f);
                    float starts = Noise(line, radius, 71) * (0.22f + 0.2f * across) + worn * (0.1f + 0.34f * Noise(line, radius, 72)) + (worn > 0 ? 0.12f * across : 0);
                    if (along < starts) continue;
                    if (worn >= 2 && line > 0 && Noise(line, radius, 73) < (worn == 2 ? 0.45f : 0.72f)) continue;
                    if (across > 0.8f && worn == 0 && ((x + y) & 1) == 0) continue;
                    float dim = across + 0.35f * (1 - along) + 0.17f * worn + 0.14f * (Noise(line, radius, 74) - 0.5f);
                    image[x, y] = r[dim < 0.24f ? 0 : dim < 0.44f ? 1 : dim < 0.68f ? 2 : dim < 0.92f ? 3 : 4];
                }
            }
            return image;
        }

        // The light gone from the floor: a dark round, whole in its middle and thinned out to its rim.
        static PixelImage Dusk(Rgba[] r, int diameter)
        {
            var image = new PixelImage(diameter, diameter);
            float centre = diameter / 2f;
            var dark = new Rgba((byte)(r[4].R * 0.3f), (byte)(r[4].G * 0.22f), (byte)(r[4].B * 0.42f));
            for (int y = 0; y < diameter; y++)
            {
                for (int x = 0; x < diameter; x++)
                {
                    float u = x + 0.5f - centre, v = y + 0.5f - centre, far = (float)Math.Sqrt(u * u + v * v) / centre;
                    if (far >= 1) continue;
                    int alpha = (int)(255 * Math.Min(1, (1 - far) * 2.2f));
                    // In four steps, each run into the next by a pattern, not a smooth fade.
                    int step = Math.Min(4, alpha * 4 / 255 + (Thin(x, y, alpha * 4 / 255f % 1) ? 1 : 0));
                    if (step > 0) image[x, y] = A(dark, step * 255 / 4);
                }
            }
            return image;
        }

        // A cherry flower seen from above, five notched petals: 0 opening, 1 half, 2 open, 3 coming apart. Its turn is the stamp's.
        static PixelImage Bloom(Rgba[] r, int diameter, int frame)
        {
            frame &= 3;
            var image = new PixelImage(diameter, diameter);
            float centre = diameter / 2f, full = centre * (frame == 0 ? 0.62f : frame == 1 ? 0.84f : 0.98f);
            for (int y = 0; y < diameter; y++)
            {
                for (int x = 0; x < diameter; x++)
                {
                    float u = x + 0.5f - centre, v = centre - (y + 0.5f), far = (float)Math.Sqrt(u * u + v * v);
                    float turn = (float)(Math.Atan2(v, u) / (Math.PI * 2)) * 5;
                    turn -= (float)Math.Floor(turn);
                    float off = Math.Abs(turn - 0.5f) * 2;
                    // A petal's outline: round shouldered, nipped at its tip, narrow at the middle of the flower.
                    float reach = full * (float)Math.Sqrt(Math.Max(0, 1 - off * off * off * 0.72f)) * (off < 0.16f ? 0.84f + off : 1);
                    if (far > reach) continue;
                    float deep = far / reach;
                    if (frame == 3 && (Noise(x / 2, y / 2, 75) < 0.35f + 0.25f * (1 - deep) || off > 0.8f)) continue;
                    if (off > 0.93f && deep > 0.22f) { if (diameter > 20) image[x, y] = r[3]; continue; }
                    int shade = deep > 0.9f ? 0 : deep > 0.62f ? 1 : deep > 0.3f ? (off < 0.12f ? 1 : 2) : 3;
                    if (deep > 0.3f && deep < 0.62f && ((x + y) & 1) == 0 && deep > 0.5f) shade = 1;
                    image[x, y] = r[shade];
                }
            }
            // The stamens: a pale heart with its dots.
            if (diameter >= 16 && frame > 0 && frame < 3)
            {
                for (int i = 0; i < 5; i++)
                {
                    double a = (i + 0.5) / 5 * Math.PI * 2;
                    int px = (int)(centre + Math.Cos(a) * full * 0.3), py = (int)(centre - Math.Sin(a) * full * 0.3);
                    if (px >= 0 && py >= 0 && px < diameter && py < diameter) image[px, py] = r[0];
                }
                int c = (int)centre;
                image[c, c] = r[0];
                image[c - 1, c] = r[0];
            }
            return image;
        }

        // Petals adrift round +x between a quarter of the radius and all of it, a sixth of a turn each way, thinner at the ends.
        static PixelImage Swarm(Rgba[] r, int radius, int frame)
        {
            var image = new PixelImage(2 * radius, 2 * radius);
            int count = 10 + radius / 3;
            for (int i = 0; i < count; i++)
            {
                float side = Noise(i, frame & 3, 81) - 0.5f + 0.5f * (Noise(i, frame & 3, 82) - 0.5f);
                double turn = side / 0.75 * Math.PI / 3;
                float far = radius * (0.25f + 0.73f * (float)Math.Sqrt(Noise(i, frame & 3, 83)));
                int px = radius + (int)(Math.Cos(turn) * far), py = radius - (int)(Math.Sin(turn) * far);
                var rows = (i % 3 == 0 ? Petals : SmallPetals)[(i + frame) & 3];
                for (int y = 0; y < rows.Length; y++)
                {
                    for (int x = 0; x < rows[y].Length; x++)
                    {
                        char c = rows[y][x];
                        int at = px + x - 2, to = py + y - 2;
                        if (c == ' ' || at < 0 || to < 0 || at >= 2 * radius || to >= 2 * radius) continue;
                        image[at, to] = c == 'C' ? r[3] : c == 'L' ? r[2] : c == 'M' ? r[1] : r[0];
                    }
                }
            }
            return image;
        }

        // A swallow in flight along +x, size its length: swept wings, a pale throat, two long tail feathers. Frames: wings
        // wide, drawn in, folded back.
        static PixelImage Bird(Rgba[] r, int size, int frame)
        {
            frame %= 3;
            var image = new PixelImage(size, size | 1);
            float middle = (size | 1) / 2f, spread = frame == 0 ? 0.46f : frame == 1 ? 0.32f : 0.16f, swept = frame == 0 ? 0.24f : frame == 1 ? 0.36f : 0.46f;
            for (int y = 0; y < image.Height; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size, off = (y + 0.5f - middle) / size, v = Math.Abs(off);
                    // The body: a drop, blunt at the head.
                    float body = u > 0.45f ? 0.075f * (float)Math.Sqrt(Math.Max(0, (0.98f - u) / 0.53f)) * (u > 0.88f ? 0.8f : 1.15f) : 0.075f * Math.Max(0, (u - 0.18f) / 0.27f);
                    // A wing: from the shoulder out and back, a crescent.
                    float w = v / Math.Max(0.01f, spread), lead = 0.76f - swept * w * w, trail = 0.5f - (swept - 0.12f) * w;
                    bool wing = w <= 1 && u < lead && u > trail;
                    // The tail: two streamers parting behind.
                    bool tail = u < 0.32f && Math.Abs(v - (0.32f - u) * 0.32f) < 0.026f;
                    if (v <= body) image[x, y] = u > 0.78f && v < body * 0.6f ? r[0] : v < 0.03f ? r[4] : r[3];
                    else if (wing) image[x, y] = lead - u < 0.06f ? r[0] : lead - u < 0.14f ? r[2] : r[3];
                    else if (tail) image[x, y] = r[2];
                }
            }
            return image;
        }

        // The moon: frame 0 full, 1 to 5 the shadow come further over it from +x, a thinner crescent each time; 8 and up
        // only its rim (a halo).
        static PixelImage Luna(Rgba[] r, int diameter, int frame)
        {
            var image = new PixelImage(diameter, diameter);
            float centre = diameter / 2f, R = centre - 0.5f;
            for (int y = 0; y < diameter; y++)
            {
                for (int x = 0; x < diameter; x++)
                {
                    float u = x + 0.5f - centre, v = y + 0.5f - centre, far = (float)Math.Sqrt(u * u + v * v);
                    if (far > R) continue;
                    if (frame >= 8)
                    {
                        if (far > R - 1.2f) image[x, y] = r[0];
                        else if (far > R - 2.4f) image[x, y] = r[2];
                        else if (far > R - 6 && Thin(x, y, 0.5f * (1 - (R - 2.4f - far) / 3.6f))) image[x, y] = r[2];
                        continue;
                    }
                    if (frame > 0)
                    {
                        float shift = R * (1.5f - 0.24f * frame), su = u - shift;
                        if (su * su + v * v < R * R) continue;
                    }
                    // Its seas, blotches a shade down.
                    float sea = Noise((int)(u / R * 3 + 9), (int)(v / R * 3 + 9), 76) * 0.6f + Noise(x / 2, y / 2, 77) * 0.4f;
                    image[x, y] = r[far > R - 1.2f ? 0 : sea > 0.62f ? 2 : sea > 0.5f && ((x + y) & 1) == 0 ? 2 : 1];
                }
            }
            return image;
        }

        // A rent's frame: half how wide it stands open (0 to 15) and which of four.
        public static int RentFrame(int half, int variant) => Math.Clamp(half, 0, 15) + 16 * (variant & 3);

        // Space cut and come open along +x, size its length: night within, its two lips jagged and alight.
        static PixelImage Rent(Rgba[] r, int length, int frame)
        {
            int half = frame & 15, variant = frame >> 4 & 3;
            length = Math.Max(8, length);
            var image = new PixelImage(length, 2 * half + 5);
            int middle = half + 2;
            var night = new Rgba((byte)(r[4].R * 0.35f), (byte)(r[4].G * 0.25f), (byte)(r[4].B * 0.5f));
            for (int x = 0; x < length; x++)
            {
                float u = (x + 0.5f) / length, open = half * Math.Min(1, (float)Math.Sin(u * Math.PI) * 1.5f);
                for (int side = -1; side <= 1; side += 2)
                {
                    float jag = (Noise(x / 5, side + 5, 78 + variant) - 0.5f) * half * 0.55f + (Noise(x / 2, side + 9, 82 + variant) - 0.5f) * 1.2f;
                    int lip = Math.Clamp((int)Math.Round(open + jag * Math.Min(1, open / 2)), 0, half + 1);
                    for (int d = 0; d < lip; d++) image[x, middle + side * d] = d > lip - 2 ? r[3] : night;
                    image[x, middle + side * lip] = r[0];
                    if (lip + 1 <= half + 2 && open > 1) image[x, middle + side * (lip + 1)] = r[1];
                }
            }
            return image;
        }
    }
}
