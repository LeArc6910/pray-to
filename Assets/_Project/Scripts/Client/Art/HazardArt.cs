using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Client
{
    // What a warning on the floor says: red for harm, yellow for a charge's path, gold for a place to gather.
    enum WarnTone : byte
    {
        Danger,
        Rush,
        Gather,
        // Blue (R1b, AttackWarning.Far): the black knight's blow that is worst close in.
        Cold,
        // Green (2026-11-28, AttackWarning.Safe): where to stand, the shadow behind the cave warden's pillars.
        Safe,
        // Faint violet (R4b, the void lord's rewind): a blast that landed a moment ago, coming again.
        Echo,
        // Ice (EB3, the colossus's stopped time): laid and held, it falls when its turn comes (WorldView.RoyalColossus.Beats.cs).
        Still,
    }

    enum HazardForm : byte
    {
        Circle,
        Donut,
        Cone,
        Band,
        // A ring with a gap (R4b, the void lord's star maze, World.MazeGap degrees round the angle).
        Gapped,
        // A crescent: World.ArcSpan degrees of a ring round the angle (the shrine samurai's cuts).
        Arc,
        // The plague marshal's (Game.Core.PlagueShapes): a pack that parts and runs together, and a stain that creeps.
        Herd,
        Blot,
    }

    // What the floor a blow lands on throws up.
    enum FloorStuff : byte
    {
        Stone,
        Ice,
        Crystal,
        Ember,
        Sand,
        Spore,
        Void,
    }

    // A warning's shape laid on the pixel grid at the size and angle it is judged at: how deep inside its edge each
    // pixel lies, how far along the filling and along the blow, and how near its core. Made once for a size and kept
    // (HazardArt.Field); the pictures of a warning filling and of the blow landing are drawn from it.
    sealed class HazardField
    {
        public int Width, Height;
        // Where the hazard's own position falls, in pixels from the left and from the top.
        public float OriginX, OriginY;
        // One drawn pixel is this many of the world's (1, or more for a shape too large to draw pixel for pixel).
        public int Scale = 1;
        public HazardForm Form;
        // 0 outside, 1 the outer line, 2 the line inside it, then how many pixels in from the edge (to 255).
        public byte[] Depth;
        // How far along the filling (0 to 255), along the blow that lands, and from the shape's core out to its edge.
        public byte[] Fill, Sweep, Core;
        // How wide the filling's bright front is, in the same units as Fill.
        public int Front;
        // The way the shape points (y up), for the arrowheads along a rush's path.
        public float Cos = 1, Sin;
        // How wide a cone is, in radians.
        public float Turn;
        // Where the floor cracks: a point, how far its cracks reach and how many there are.
        public readonly List<(float X, float Y, float Reach, int Count)> Spine = new List<(float, float, float, int)>();

        public byte[] Buffer() => new byte[Width * Height * 4];
    }

    // How a blow's shape is lit as it lands: all of it, its edge with a quiet middle, or a wave running out over it.
    enum BlastLook : byte
    {
        Full,
        Rim,
        Ripple,
        Tiles,
        Drains,
    }

    // The boss's warnings on the floor and the blow that lands in the same shape (E1 of Docs/EffectsRework.md).
    // A warning is a two-pixel edge that is there from the start (a bright line and a dark one), a faint wash inside,
    // stripes over the part that has filled with a brighter line at their front, and the whole shape blinking for
    // the last of its time. The blow is a white flash, then fire that runs through the shape the way the shape reads
    // (out from the middle of a circle, round a ring's band, across a wedge, along a line), and what it leaves on the
    // floor. Everything is written as RGBA bytes into a buffer the caller keeps, so a picture a step costs no memory.
    static class HazardArt
    {
        // Bright to dark, five steps.
        static readonly Rgba[][] Tones =
        {
            Ramp("#FFE0D0", "#FF8A6A", "#FF4033", "#B8201E", "#5A1014"),
            Ramp("#FFF8D0", "#FFE880", "#FFD94D", "#C89A20", "#6A4A10"),
            Ramp("#FFF6D8", "#FFD060", "#FFB21E", "#C07A10", "#5E3A08"),
            Ramp("#E0F4FF", "#8AD0FF", "#3A8CFF", "#1E4AB8", "#101E5A"),
            Ramp("#E8FFE0", "#9CFF8A", "#3FE05A", "#1E9A3A", "#0E4A1E"),
            Ramp("#F2E6FF", "#CDA8FF", "#9A6AE0", "#5A3A9A", "#2A1A4A"),
            Ramp("#FFFFFF", "#C4F0FF", "#78C4E6", "#2E6A94", "#122A44"),
        };

        // Light, middle and dark of what flies up, then the soot or frost left behind.
        static readonly Rgba[][] Stuffs =
        {
            Ramp("#D8B880", "#A8845A", "#3A2A20", "#1C1416"),
            Ramp("#FFFFFF", "#C8F4FF", "#3F86D6", "#24406E"),
            Ramp("#FFFFFF", "#FF9ADF", "#B04AC8", "#3A2260"),
            Ramp("#FF9A2E", "#7A1E1E", "#2A1414", "#140C0C"),
            Ramp("#F4E4C0", "#D8B880", "#A8845A", "#4A3826"),
            Ramp("#D9A8FF", "#A86CE0", "#33204F", "#1E1430"),
            Ramp("#C77DFF", "#3A1C8C", "#150A33", "#0C0620"),
        };

        // How long the white flash lasts, how long a pixel burns once the blow reaches it, and the blow in all.
        public const float FlashSeconds = 0.05f;
        public const float BurnSeconds = 0.26f;
        // A warning blinks over this last part of its time.
        public const float BlinkFrom = 0.86f;
        // Steps a warning fills in: a picture is drawn again only when the step changes.
        public const int FillSteps = 32;

        static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        static readonly Dictionary<long, HazardField> Fields = new Dictionary<long, HazardField>();
        const int MostFields = 48;
        // Past this many pixels across, a shape is drawn at half size (and half again) and shown larger.
        const int MostPixels = 384;
        // A wedge of a right angle or less is a quarter of its circle: drawn finer for the bosses that ask (WorldView.WarnReads.cs),
        // it is still no more pixels than a whole circle of the limit.
        internal static bool FineWedges = false;

        static Rgba[] Ramp(params string[] hex)
        {
            var ramp = new Rgba[hex.Length];
            for (int i = 0; i < hex.Length; i++) ramp[i] = Rgba.Hex(hex[i]);
            return ramp;
        }

        public static Rgba[] Tone(WarnTone tone) => Tones[(int)tone];

        public static Rgba[] Stuff(FloorStuff stuff) => Stuffs[(int)stuff];

        // Whether dust rolls off this floor when it is struck.
        public static bool Dusty(FloorStuff stuff) => stuff == FloorStuff.Stone || stuff == FloorStuff.Sand;

        static bool Thin(int x, int y, float level) => level * 16 > Bayer[(y & 3) * 4 + (x & 3)];

        // How long the blow takes to cross the shape.
        public static float SweepSeconds(HazardForm form) => form switch
        {
            HazardForm.Circle => 0.12f,
            HazardForm.Donut => 0.16f,
            // The pack is seen to run through it, the stain to creep.
            HazardForm.Herd => 0.3f,
            HazardForm.Blot => 0.2f,
            _ => 0.1f,
        };

        public static float BlastSeconds(HazardForm form) => FlashSeconds + SweepSeconds(form) + BurnSeconds;

        // The field of a shape: size and width in tiles (a ring's width is its hole's radius, a cone's its degrees),
        // the angle in radians (y up). Sizes go in steps of four pixels across and angles in whole degrees, so a few
        // fields serve every warning.
        public static HazardField Field(HazardForm form, float size, float width, float angle)
        {
            int degrees = (int)Math.Round(angle * 180 / Math.PI);
            degrees = ((degrees % 360) + 360) % 360;
            int across = Math.Max(8, (int)Math.Round(size * 2 * TileArt.Size / 4f) * 4);
            int length = Math.Max(4, (int)Math.Round(size * TileArt.Size / 4f) * 4);
            int second;
            switch (form)
            {
                case HazardForm.Circle:
                    degrees = 0;
                    second = 0;
                    break;
                case HazardForm.Donut:
                    // Only where the fire starts round the band turns with it.
                    degrees = degrees / 45 * 45;
                    second = Math.Min(across / 2 - 3, Math.Max(0, (int)Math.Round(width * TileArt.Size / 2f) * 2));
                    break;
                case HazardForm.Gapped:
                case HazardForm.Arc:
                case HazardForm.Blot:
                    // Its gap (and a crescent's ends) must be where the host has it: whole degrees. So must a stain's bays,
                    // which the angle is the seed of.
                    second = Math.Min(across / 2 - 3, Math.Max(0, (int)Math.Round(width * TileArt.Size / 2f) * 2));
                    break;
                case HazardForm.Cone:
                    second = Math.Clamp((int)Math.Round(width), 1, 360);
                    if (second >= 360)
                    {
                        form = HazardForm.Circle;
                        degrees = 0;
                        second = 0;
                    }
                    break;
                default:
                    // Band and Herd.
                    across = length;
                    second = Math.Max(2, (int)Math.Round(width * TileArt.Size / 2f) * 2);
                    break;
            }
            bool fine = FineWedges && form == HazardForm.Cone && second <= 90;
            long key = (long)form | (long)across << 4 | (long)second << 24 | (long)degrees << 44 | (fine ? 1L << 60 : 0);
            if (Fields.TryGetValue(key, out var field)) return field;
            if (Fields.Count >= MostFields) Fields.Clear();
            field = Make(form, across, second, degrees, fine ? MostPixels * 3 / 2 : MostPixels);
            Fields[key] = field;
            return field;
        }

        static HazardField Make(HazardForm form, int across, int second, int degrees, int most)
        {
            int scale = 1;
            while (across / scale > most) scale *= 2;
            float r = across / 2f / scale, inner = second / (float)scale, wide = second / (float)scale, length = across / (float)scale;
            float turn = degrees * (float)Math.PI / 180, cos = (float)Math.Cos(turn), sin = (float)Math.Sin(turn);
            float half = second * (float)Math.PI / 360;
            bool runs = form == HazardForm.Band || form == HazardForm.Herd;
            // Pixels to a tile, as this is drawn.
            float tile = TileArt.Size / (float)scale;
            int reach = runs ? (int)Math.Ceiling(Math.Sqrt(length * length + wide * wide / 4)) + 1 : (int)Math.Ceiling(r) + 1;
            int side = reach * 2;
            var depth = new byte[side * side];
            var fill = new byte[side * side];
            var sweep = new byte[side * side];
            var core = new byte[side * side];
            int minX = side, minY = side, maxX = -1, maxY = -1;
            for (int y = 0; y < side; y++)
            {
                for (int x = 0; x < side; x++)
                {
                    float wx = x + 0.5f - reach, wy = reach - (y + 0.5f);
                    float d = (float)Math.Sqrt(wx * wx + wy * wy);
                    float inside, along, blow, mid;
                    switch (form)
                    {
                        case HazardForm.Circle:
                            inside = d - r;
                            along = blow = mid = d / r;
                            break;
                        case HazardForm.Gapped:
                        {
                            float band = Math.Max(1, r - inner);
                            float off = Math.Abs(Off((float)Math.Atan2(wy, wx) - turn));
                            float gap = World.MazeGap * (float)Math.PI / 360;
                            inside = Math.Max(Math.Max(d - r, inner - d), (gap - off) * d);
                            along = (d - inner) / band;
                            blow = off / (float)Math.PI;
                            mid = Math.Abs(2 * along - 1);
                            break;
                        }
                        case HazardForm.Arc:
                        {
                            // Filled and struck from one end to the other, as the sword goes.
                            float off = Off((float)Math.Atan2(wy, wx) - turn), span = World.ArcSpan * (float)Math.PI / 360;
                            inside = Math.Max(Math.Max(d - r, inner - d), (Math.Abs(off) - span) * d);
                            along = blow = (off + span) / (2 * span);
                            mid = Math.Abs(2 * (d - inner) / Math.Max(1, r - inner) - 1);
                            break;
                        }
                        case HazardForm.Donut:
                        {
                            float band = Math.Max(1, r - inner);
                            inside = Math.Max(d - r, inner - d);
                            along = (d - inner) / band;
                            blow = Math.Abs(Off((float)Math.Atan2(wy, wx) - turn)) / (float)Math.PI;
                            mid = Math.Abs(2 * along - 1);
                            break;
                        }
                        case HazardForm.Cone:
                        {
                            float off = Off((float)Math.Atan2(wy, wx) - turn);
                            // Past a right angle from the wedge's side the nearest edge is its tip.
                            float away = Math.Abs(off) - half;
                            inside = Math.Max(d - r, away > Math.PI / 2 ? d : (float)Math.Sin(away) * d);
                            along = d / r;
                            blow = (off + half) / (2 * half);
                            mid = 1 - 0.9f * along;
                            break;
                        }
                        case HazardForm.Herd:
                        {
                            float u = wx * cos + wy * sin, v = -wx * sin + wy * cos;
                            if (u < 0 || u > length || Math.Abs(v) > wide / 2 + tile) continue;
                            inside = tile * PlagueShapes.OffHerd(u / tile, v / tile, length / tile, wide / tile);
                            along = blow = u / length;
                            mid = 2 * Math.Abs(Math.Abs(v) - PlagueShapes.Swung(u, wide)) / PlagueShapes.StreamOf(wide);
                            break;
                        }
                        case HazardForm.Blot:
                        {
                            float edge = PlagueShapes.BlotReach((float)Math.Atan2(wy, wx), turn, r, wide);
                            inside = d - edge;
                            along = blow = mid = d / edge;
                            break;
                        }
                        default:
                        {
                            float u = wx * cos + wy * sin, v = -wx * sin + wy * cos;
                            inside = Math.Max(Math.Max(-u, u - length), Math.Abs(v) - wide / 2);
                            along = blow = u / length;
                            mid = Math.Abs(v) / (wide / 2);
                            break;
                        }
                    }
                    if (inside >= 0) continue;
                    int i = y * side + x;
                    depth[i] = (byte)Math.Min(255, (int)Math.Ceiling(-inside));
                    fill[i] = Unit(along);
                    sweep[i] = Unit(blow);
                    core[i] = Unit(mid);
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }
            if (maxX < 0) minX = minY = maxX = maxY = reach;
            int w = maxX - minX + 1, h = maxY - minY + 1;
            float extent = form == HazardForm.Donut || form == HazardForm.Gapped ? r - inner : runs ? length
                : form == HazardForm.Arc ? (r + inner) / 2 * World.ArcSpan * (float)Math.PI / 180 : r;
            var field = new HazardField
            {
                Width = w,
                Height = h,
                OriginX = reach - minX,
                OriginY = reach - minY,
                Scale = scale,
                Form = form,
                Depth = Crop(depth, side, minX, minY, w, h),
                Fill = Crop(fill, side, minX, minY, w, h),
                Sweep = Crop(sweep, side, minX, minY, w, h),
                Core = Crop(core, side, minX, minY, w, h),
                Front = (int)Math.Max(9, 255 * 1.6f / Math.Max(1, extent)),
                Cos = cos,
                Sin = sin,
                Turn = 2 * half,
            };
            float ox = field.OriginX, oy = field.OriginY;
            switch (form)
            {
                case HazardForm.Circle:
                    field.Spine.Add((ox, oy, r * 0.9f, r < 14 ? 6 : 11));
                    break;
                case HazardForm.Donut:
                case HazardForm.Gapped:
                {
                    float at = (r + inner) / 2;
                    int n = Math.Clamp((int)Math.Round(2 * Math.PI * at / 28), 6, 14);
                    for (int i = 0; i < n; i++)
                    {
                        float a = i * 2 * (float)Math.PI / n;
                        if (form == HazardForm.Gapped && Math.Abs(Off(a - turn)) < World.MazeGap * (float)Math.PI / 360) continue;
                        field.Spine.Add((ox + (float)Math.Cos(a) * at, oy - (float)Math.Sin(a) * at, (r - inner) * 0.55f, 3));
                    }
                    break;
                }
                case HazardForm.Arc:
                {
                    float at = (r + inner) / 2, span = World.ArcSpan * (float)Math.PI / 180;
                    int n = Math.Clamp((int)Math.Round(span * at / 24), 3, 12);
                    for (int i = 0; i < n; i++)
                    {
                        float a = turn + span * ((i + 0.5f) / n - 0.5f);
                        field.Spine.Add((ox + (float)Math.Cos(a) * at, oy - (float)Math.Sin(a) * at, (r - inner) * 0.55f + 2, 3));
                    }
                    break;
                }
                case HazardForm.Cone:
                    foreach (float part in new[] { 0.35f, 0.7f })
                    {
                        float spread = Math.Min(r * 0.4f, r * part * (float)Math.Tan(Math.Min(half, 1.0f)));
                        field.Spine.Add((ox + cos * r * part, oy - sin * r * part, Math.Max(4, spread), 5));
                    }
                    break;
                case HazardForm.Herd:
                {
                    // Trampled along both its streams, and never in the eyes between them.
                    int n = 0;
                    for (float u = Math.Min(10, length / 2); u < length; u += 15, n++)
                    {
                        float v = PlagueShapes.Swung(u, wide) * (n % 2 == 0 ? 1 : -1);
                        field.Spine.Add((ox + cos * u - sin * v, oy - sin * u - cos * v, PlagueShapes.StreamOf(wide) * 0.5f, 3));
                    }
                    break;
                }
                case HazardForm.Blot:
                    field.Spine.Add((ox, oy, wide * 0.9f, 8));
                    break;
                default:
                    for (float u = Math.Min(10, length / 2); u < length; u += 22)
                        field.Spine.Add((ox + cos * u, oy - sin * u, wide * 0.6f + 3, 3));
                    break;
            }
            return field;
        }

        static float Off(float angle)
        {
            while (angle > Math.PI) angle -= 2 * (float)Math.PI;
            while (angle < -Math.PI) angle += 2 * (float)Math.PI;
            return angle;
        }

        static byte Unit(float v) => (byte)(v <= 0 ? 0 : v >= 1 ? 255 : (int)(v * 255));

        static byte[] Crop(byte[] from, int side, int left, int top, int w, int h)
        {
            var to = new byte[w * h];
            for (int y = 0; y < h; y++) Array.Copy(from, (top + y) * side + left, to, y * w, w);
            return to;
        }

        // What a blow of the apostle's leaves instead of soot: small black feathers shed over it, every one lying down (one
        // that stands is one of his rules), thick in a feather's length of floor and few under a wide light.
        public static void FeatherScar(HazardField field, int seed, byte[] buffer, bool flip)
        {
            int w = field.Width, h = field.Height;
            Array.Clear(buffer, 0, w * h * 4);
            // The light over half the floor sheds nothing (and is drawn too coarsely for a feather to look like one).
            if (field.Scale > 1) return;
            Rgba dark = new Rgba(16, 12, 30, 255), vane = new Rgba(44, 34, 74, 255), shaft = new Rgba(150, 124, 214, 255);
            const int Cell = 13;
            float odds = w * h < 24000 ? 0.62f : w * h < 90000 ? 0.36f : 0.16f;
            for (int cy = 0; cy < h; cy += Cell)
                for (int cx = 0; cx < w; cx += Cell)
                {
                    if (PixelNoise.Value(cx, cy, seed + 19) > odds) continue;
                    float x0 = cx + 2 + PixelNoise.Hash(cx, cy, seed + 11) % (Cell - 4), y0 = cy + 2 + PixelNoise.Hash(cx, cy, seed + 13) % (Cell - 4);
                    double way = PixelNoise.Value(cx, cy, seed + 17) * 2 * Math.PI;
                    float ux = (float)Math.Cos(way), uy = (float)Math.Sin(way);
                    int half = 4 + (int)(PixelNoise.Hash(cx, cy, seed + 23) % 3);
                    for (int dy = -half; dy <= half; dy++)
                        for (int dx = -half; dx <= half; dx++)
                        {
                            float along = dx * ux + dy * uy, off = dx * -uy + dy * ux, u = (along + half) / (2f * half);
                            if (u < 0 || u > 1) continue;
                            float wide = u < 0.2f ? 0.5f : 2.1f * (float)Math.Sqrt(Math.Max(0, 1 - Math.Pow((u - 0.55f) / 0.46f, 2)));
                            if (Math.Abs(off) > Math.Max(0.5f, wide)) continue;
                            int x = (int)x0 + dx, y = (int)y0 + dy;
                            if (x < 0 || y < 0 || x >= w || y >= h || field.Depth[y * w + x] < 2) continue;
                            Put(buffer, ((flip ? h - 1 - y : y) * w + x) * 4, Math.Abs(off) <= 0.5f ? shaft : off > 0 ? vane : dark, 0.9f);
                        }
                }
        }

        internal static void Put(byte[] buffer, int at, Rgba c, float alpha)
        {
            buffer[at] = c.R;
            buffer[at + 1] = c.G;
            buffer[at + 2] = c.B;
            buffer[at + 3] = (byte)(alpha >= 1 ? 255 : alpha <= 0 ? 0 : (int)(alpha * 255));
        }

        // A warning at a moment of its filling (0 to 1). blink: the bright half of its last blinking; lit: its edge
        // at its brightest (a place to gather pulses). flip: rows from the bottom up, as a texture wants them.
        // light: an ordinary monster's, fainter inside. arrows: for a rush's path, arrowheads marching the way it will
        // run, this many pixels along (under 0 for none).
        public static void Warn(HazardField field, WarnTone tone, float progress, bool blink, bool lit, byte[] buffer, bool flip, bool light = false, int arrows = -1, float arrowWide = 5.5f)
        {
            var ramp = Tones[(int)tone];
            // An ordinary monster's (E5): the same edge, a fainter inside, since several lie on one screen.
            float wash = light ? 0.07f : 0.14f, stripe = light ? 0.3f : 0.42f, between = light ? 0.15f : 0.26f, head = light ? 0.55f : 0.7f, flare = light ? 0.36f : 0.5f;
            int w = field.Width, h = field.Height, filled = (int)(progress * 255), front = filled - field.Front;
            for (int y = 0; y < h; y++)
            {
                int row = (flip ? h - 1 - y : y) * w * 4;
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x, at = row + x * 4;
                    int depth = field.Depth[i];
                    if (depth == 0) buffer[at + 3] = 0;
                    else if (depth == 1) Put(buffer, at, blink || lit ? ramp[0] : ramp[1], 0.95f);
                    else if (depth == 2) Put(buffer, at, ramp[3], 0.75f);
                    else if (arrows >= 0 && Arrow(field, x, y, arrows, arrowWide, out bool bright)) Put(buffer, at, bright ? ramp[0] : ramp[3], bright ? 0.9f : 0.75f);
                    else if (field.Fill[i] <= filled && progress > 0)
                    {
                        // The filling's own front is a brighter line; behind it, stripes of the warning's colour.
                        if (field.Fill[i] > front) Put(buffer, at, ramp[1], head);
                        else Put(buffer, at, ramp[2], blink ? flare : ((x + y) & 3) == 0 ? stripe : between);
                    }
                    else Put(buffer, at, ramp[2], wash);
                }
            }
        }

        // Whether a pixel lies on one of the arrowheads along a band: one every 22 pixels, five pixels to each side
        // of the middle line, a bright line with a dark one behind it.
        static bool Arrow(HazardField field, int x, int y, int march, float wide, out bool bright)
        {
            float wx = x + 0.5f - field.OriginX, wy = field.OriginY - (y + 0.5f);
            float u = wx * field.Cos + wy * field.Sin, v = Math.Abs(-wx * field.Sin + wy * field.Cos);
            bright = false;
            if (v > wide) return false;
            int along = (int)Math.Floor(u + v - march);
            along = ((along % 22) + 22) % 22;
            bright = along >= 2;
            return along < 4;
        }

        // How far in from its edge a blast with a quiet middle is lit.
        const int RimPixels = 5;
        const float CrestSeconds = 0.4f;

        // A wave running out over a round blow and nothing else of it (the cave warden's): two thin crests one behind the
        // other with a little dust low behind the first, or, over a tiled floor, each tile's edge as the wave goes under it.
        // The whole circle is struck at once, so its edge is lit from the first moment and stays until the wave is there.
        static bool Crest(HazardField field, Rgba[] ramp, float age, bool tiles, byte[] buffer, bool flip)
        {
            int w = field.Width, h = field.Height;
            float p = age / CrestSeconds, left = 1 - System.Math.Max(0, p - 1) / 0.35f;
            if (left <= 0) return false;
            float eased = p >= 1 ? 1 : 1 - (1 - p) * (1 - p), extent = System.Math.Max(w, h) / 2f, front = eased * extent + (p > 1 ? (p - 1) * 60 : 0);
            float tile = TileArt.Size / (float)field.Scale;
            for (int y = 0; y < h; y++)
            {
                int row = (flip ? h - 1 - y : y) * w * 4;
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x, at = row + x * 4, depth = field.Depth[i];
                    buffer[at + 3] = 0;
                    if (depth == 0) continue;
                    if (depth <= 2)
                    {
                        Put(buffer, at, ramp[depth == 1 ? 0 : 1], (depth == 1 ? 0.95f : 0.7f) * left);
                        continue;
                    }
                    float wx = x + 0.5f - w / 2f, wy = y + 0.5f - h / 2f;
                    if (tiles)
                    {
                        float tx = wx / tile, ty = wy / tile;
                        int cx = (int)System.Math.Floor(tx), cy = (int)System.Math.Floor(ty);
                        float mx = (cx + 0.5f) * tile, my = (cy + 0.5f) * tile;
                        float own = front - (float)System.Math.Sqrt(mx * mx + my * my) - 7 * PixelNoise.Value(cx, cy, 61);
                        if (own < 0 || own > 34) continue;
                        float ex = System.Math.Min(tx - cx, 1 - tx + cx) * tile, ey = System.Math.Min(ty - cy, 1 - ty + cy) * tile;
                        float heat = 1 - own / 34;
                        // Tipped up from the middle: its near side dark, its far side catching the light.
                        if (System.Math.Min(ex, ey) < 1) Put(buffer, at, ramp[heat > 0.6f ? 0 : heat > 0.3f ? 1 : 2], (0.35f + 0.6f * heat) * left);
                        else if (heat > 0.55f && Thin(x, y, 0.5f)) Put(buffer, at, ramp[2], 0.3f * left);
                        continue;
                    }
                    float behind = front - (float)System.Math.Sqrt(wx * wx + wy * wy);
                    if (behind < 0) continue;
                    if (behind < 2) Put(buffer, at, ramp[0], 0.95f * left);
                    else if (behind < 3) Put(buffer, at, ramp[1], 0.7f * left);
                    else if (behind >= 15 && behind < 16.2f) Put(buffer, at, ramp[1], 0.65f * left);
                    else if (behind >= 30 && behind < 31) Put(buffer, at, ramp[2], 0.5f * left);
                    else if (behind < 13 && PixelNoise.Value(x >> 1, y >> 1, 62) > 0.55f + behind * 0.035f) Put(buffer, at, ramp[2], 0.42f * left);
                }
            }
            return true;
        }

        // The blow at an age in seconds, in the colours given (bright to dark, five). False once it is over. An
        // ordinary monster's is fainter (strength under 1, MonsterFx.BlowStrength).
        public static bool Blast(HazardField field, Rgba[] ramp, float age, int seed, byte[] buffer, bool flip, float strength = 1, BlastLook look = BlastLook.Full)
        {
            if (look == BlastLook.Drains) return CrownBlastArt.Drain(field, ramp, age, buffer, flip, strength);
            if (look == BlastLook.Ripple || look == BlastLook.Tiles) return Crest(field, ramp, age, look == BlastLook.Tiles, buffer, flip);
            // Lit along its edge only: who stands in the middle of it is still to be seen.
            float strong = strength;
            int w = field.Width, h = field.Height;
            float cross = SweepSeconds(field.Form);
            bool flash = age < FlashSeconds, any = false;
            int flicker = seed * 31 + (int)(age * 20);
            for (int y = 0; y < h; y++)
            {
                int row = (flip ? h - 1 - y : y) * w * 4;
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x, at = row + x * 4;
                    int depth = field.Depth[i];
                    buffer[at + 3] = 0;
                    if (depth == 0) continue;
                    if (look == BlastLook.Rim) strength = strong * (depth <= RimPixels ? 1 : flash ? 0.42f : 0.3f);
                    if (flash)
                    {
                        Put(buffer, at, Rgba.White, (depth <= 2 ? 1 : 0.85f) * strength);
                        any = true;
                        continue;
                    }
                    float s = field.Sweep[i] / 255f;
                    // A circle's blast swells fast from its middle; the others cross their shape at one pace.
                    float tau = age - FlashSeconds - (field.Form == HazardForm.Circle || field.Form == HazardForm.Blot ? cross * s * s : cross * s);
                    if (tau < 0)
                    {
                        // The whole shape is lit while the blow crosses it.
                        Put(buffer, at, ramp[1], (depth == 1 ? 0.9f : 0.3f) * strength);
                        any = true;
                        continue;
                    }
                    float heat = 1 - tau / BurnSeconds;
                    if (heat <= 0) continue;
                    any = true;
                    if (depth == 1 && tau < 0.09f)
                    {
                        // The edge of what it hits, crisp for a moment.
                        Put(buffer, at, ramp[1], 0.9f * strength);
                        continue;
                    }
                    float level = heat * (1 - 0.62f * field.Core[i] / 255f) + (PixelNoise.Value(x >> 1, y >> 1, flicker) - 0.5f) * 0.1f;
                    if (level > 0.72f) Put(buffer, at, ramp[0], strength);
                    else if (level > 0.54f) Put(buffer, at, ramp[1], strength);
                    else if (level > 0.36f) Put(buffer, at, ramp[2], strength);
                    else if (level > 0.2f) Put(buffer, at, ramp[3], 0.95f * strength);
                    else if (level > 0.1f && Thin(x, y, 0.5f)) Put(buffer, at, ramp[4], 0.85f * strength);
                }
            }
            return any;
        }

        // What the blow leaves on the floor: soot (or frost) with a ragged edge inside the shape, and cracks.
        // A crust's plates, worked out once and tiled: pixels to the nearest seam between two, and which plate it is.
        const int CrustTile = 128, CrustCell = 16;
        static float[] _crustSeams;
        static byte[] _crustPlates;

        static float CrustSeam(int x, int y, out int plate)
        {
            if (_crustSeams == null)
            {
                const int cells = CrustTile / CrustCell;
                _crustPlates = new byte[CrustTile * CrustTile];
                var seams = new float[CrustTile * CrustTile];
                for (int i = 0; i < seams.Length; i++)
                {
                    int px = i % CrustTile, py = i / CrustTile;
                    float first = 99, second = 99;
                    for (int j = 0; j < 25; j++)
                    {
                        int cx = px / CrustCell + j % 5 - 2, cy = py / CrustCell + j / 5 - 2;
                        uint h = PixelNoise.Hash((cx + cells) % cells, (cy + cells) % cells, 733);
                        float dx = px - cx * CrustCell - h % CrustCell, dy = py - cy * CrustCell - (h >> 8) % CrustCell;
                        float away = (float)Math.Sqrt(dx * dx + dy * dy);
                        if (away < first) { second = first; first = away; _crustPlates[i] = (byte)(h >> 16); }
                        else if (away < second) second = away;
                    }
                    seams[i] = second - first;
                }
                _crustSeams = seams;
            }
            int at = (y & CrustTile - 1) * CrustTile + (x & CrustTile - 1);
            plate = _crustPlates[at];
            return _crustSeams[at];
        }

        public static void CrustScar(HazardField field, int seed, byte[] buffer, bool flip)
        {
            Rgba dark = new Rgba(26, 18, 20), slab = new Rgba(52, 42, 44), ember = new Rgba(196, 62, 22), hot = new Rgba(255, 138, 40);
            int w = field.Width, h = field.Height;
            for (int y = 0; y < h; y++)
            {
                int row = (flip ? h - 1 - y : y) * w * 4;
                for (int x = 0; x < w; x++)
                {
                    int at = row + x * 4, depth = field.Depth[y * w + x];
                    buffer[at + 3] = 0;
                    // Set in clots, thinning out to its rim.
                    float clot = PixelNoise.Value(x >> 3, y >> 3, seed) * 0.6f + PixelNoise.Value(x >> 2, y >> 2, seed + 1) * 0.4f;
                    if (depth <= 1 + 9 * clot || clot < 0.3f) continue;
                    float seam = CrustSeam(x + seed * 37, y + seed * 53, out int plate);
                    if (seam < 1.3f && clot > 0.4f) Put(buffer, at, clot > 0.68f && seam < 0.7f ? hot : ember, 0.8f);
                    else Put(buffer, at, seam < 2.2f || plate % 3 == 0 ? dark : slab, 0.6f);
                }
            }
        }

        public static void Scar(HazardField field, FloorStuff stuff, int seed, byte[] buffer, bool flip)
        {
            var colors = Stuffs[(int)stuff];
            Rgba soot = colors[3], crack = stuff == FloorStuff.Ice || stuff == FloorStuff.Crystal ? colors[1] : colors[3].Scale(0.6f);
            int w = field.Width, h = field.Height;
            for (int y = 0; y < h; y++)
            {
                int row = (flip ? h - 1 - y : y) * w * 4;
                for (int x = 0; x < w; x++)
                {
                    int at = row + x * 4, depth = field.Depth[y * w + x];
                    buffer[at + 3] = 0;
                    float ragged = 3 + 6 * PixelNoise.Value(x >> 2, y >> 2, seed);
                    if (depth <= ragged) continue;
                    Put(buffer, at, soot, depth > ragged + 4 || Thin(x, y, 0.6f) ? 0.42f : 0.2f);
                }
            }
            int n = 0;
            foreach (var (sx, sy, reach, count) in field.Spine)
            {
                for (int i = 0; i < count; i++, n++)
                {
                    float dir = (i + 0.4f * Rnd(seed + 1, n)) * 2 * (float)Math.PI / count, far = reach * (0.6f + 0.35f * Rnd(seed + 2, n));
                    float bend = dir + (Rnd(seed + 3, n) - 0.5f) * 0.8f;
                    float midX = sx + (float)Math.Cos(dir) * far * 0.55f, midY = sy - (float)Math.Sin(dir) * far * 0.55f;
                    Line(field, buffer, flip, sx, sy, midX, midY, crack, far > 12 ? 2 : 1);
                    Line(field, buffer, flip, midX, midY, midX + (float)Math.Cos(bend) * far * 0.45f, midY - (float)Math.Sin(bend) * far * 0.45f, crack, 1);
                }
            }
        }

        // What a blow of the silk mother's leaves instead of soot: a web laid flat on the floor. A few long threads out from
        // where it struck to its edge and shorter ones across from each to the next, sagging inward, some broken; along a
        // line, two threads down its length with the rungs of a ladder. Thin and greyer than the threads that
        // matter, with nothing filled in, so the next warning and the strands read over it.
        public static void WebScar(HazardField field, int seed, byte[] buffer, bool flip)
        {
            int w = field.Width, h = field.Height;
            Array.Clear(buffer, 0, w * h * 4);
            Rgba silk = new Rgba(150, 160, 168), dim = new Rgba(98, 106, 118), bead = new Rgba(104, 146, 74);
            if (field.Form == HazardForm.Band)
            {
                float length = Math.Abs(field.Cos) * w + Math.Abs(field.Sin) * h, dx = field.Cos, dy = -field.Sin;
                float broad = 1;
                foreach (int depth in field.Depth) broad = Math.Max(broad, depth);
                float off = broad * 0.62f, wave = 5;
                for (float d = 0; d < length; d += 2)
                {
                    float near = PixelNoise.Value((int)d / 22, 1, seed), far = PixelNoise.Value((int)d / 22, 2, seed);
                    float a = off + wave * (near - 0.5f), b = -off + wave * (far - 0.5f);
                    if (near > 0.14f) Thread(d, a, d + 2, a, silk);
                    if (far > 0.14f) Thread(d, b, d + 2, b, dim);
                    if ((int)d / 2 % 11 != 0 || PixelNoise.Value((int)d, 3, seed) < 0.2f) continue;
                    // A rung, bellied one way.
                    float sag = 4 + 4 * PixelNoise.Value((int)d, 4, seed);
                    Thread(d, a, d + sag, 0, dim);
                    Thread(d + sag, 0, d, b, dim);
                }

                void Thread(float d0, float s0, float d1, float s1, Rgba c) =>
                    Line(field, buffer, flip, field.OriginX + dx * d0 + dy * s0, field.OriginY + dy * d0 - dx * s0, field.OriginX + dx * d1 + dy * s1, field.OriginY + dy * d1 - dx * s1, c, 1);
                return;
            }
            // One web from the middle for a ring or a sweep, not one for each of the many points along it.
            bool one = field.Spine.Count > 3;
            for (int web = 0; web < (one ? 1 : field.Spine.Count); web++)
            {
                float sx = one ? field.OriginX : field.Spine[web].X, sy = one ? field.OriginY : field.Spine[web].Y;
                int ways = one ? 15 : 9;
                // How far it is from here to where it is burnt each way and to its edge, and the web spun between them.
                var ends = new (float X, float Y, float Near, float Far)[ways];
                float lie = Rnd(seed, 5 + web) * 2 * (float)Math.PI;
                for (int i = 0; i < ways; i++)
                {
                    float way = lie + (i + 0.45f * (Rnd(seed + 1, web * 31 + i) - 0.5f)) * 2 * (float)Math.PI / ways, x = (float)Math.Cos(way), y = (float)Math.Sin(way), near = 0;
                    while (near < 400 && !Inside(sx + x * near, sy + y * near)) near += 2;
                    if (near >= 400) continue;
                    float far = near;
                    while (far < 400 && Inside(sx + x * far, sy + y * far)) far += 2;
                    far = near + (far - near) * (0.72f + 0.26f * Rnd(seed + 2, web * 31 + i));
                    ends[i] = (x, y, near, far);
                    Line(field, buffer, flip, sx + x * near, sy + y * near, sx + x * far, sy + y * far, i % 3 == 0 ? silk : dim, 1);
                }
                for (int turn = 1; turn <= 5; turn++)
                    for (int i = 0; i < ways; i++)
                    {
                        if (Rnd(seed + 3 + turn, i) < 0.22f) continue;
                        var a = ends[i];
                        var b = ends[(i + 1) % ways];
                        if (a.Far == 0 || b.Far == 0) continue;
                        float u = (turn - 0.35f * Rnd(seed + 9, turn)) / 5.4f, ra = a.Near + (a.Far - a.Near) * u, rb = b.Near + (b.Far - b.Near) * u;
                        float ax = sx + a.X * ra, ay = sy + a.Y * ra, bx = sx + b.X * rb, by = sy + b.Y * rb;
                        float mx = (ax + bx) / 2 + (sx - (ax + bx) / 2) * 0.1f, my = (ay + by) / 2 + (sy - (ay + by) / 2) * 0.1f;
                        if (!Inside(mx, my)) continue;
                        Line(field, buffer, flip, ax, ay, mx, my, turn % 2 == 0 ? silk : dim, 1);
                        Line(field, buffer, flip, mx, my, bx, by, turn % 2 == 0 ? silk : dim, 1);
                        if (Rnd(seed + 20 + turn, i) < 0.12f) Line(field, buffer, flip, mx, my, mx + 1, my, bead, 2);
                    }
            }

            bool Inside(float x, float y)
            {
                int px = (int)Math.Floor(x), py = (int)Math.Floor(y);
                return px >= 0 && py >= 0 && px < w && py < h && field.Depth[py * w + px] > 1;
            }
        }

        // What a blow out of the void lord's doors leaves: tiles of the floor gone, each a square hole on its own with the
        // dark seen down it, a star in some, light along the sill nearest. Few enough that the next warning reads over them.
        public static void VoidScar(HazardField field, int seed, byte[] buffer, bool flip)
        {
            const int Cell = 12;
            int w = field.Width, h = field.Height;
            Array.Clear(buffer, 0, w * h * 4);
            Rgba dark = new Rgba(10, 5, 26, 255), wall = new Rgba(74, 42, 146, 255), sill = new Rgba(138, 96, 226, 255), star = new Rgba(214, 244, 255, 255);
            for (int cy = 0; (cy + 1) * Cell <= h; cy++)
            {
                for (int cx = 0; cx < w / Cell; cx++)
                {
                    int size = PixelNoise.Hash(cx, cy, seed + 41) % 3 == 0 ? 10 : 6, x0 = cx * Cell + 1, y0 = cy * Cell + 1;
                    int depth = Math.Min(Math.Min(At(x0, y0), At(x0 + size, y0)), Math.Min(At(x0, y0 + size), At(x0 + size, y0 + size)));
                    // More of them along the edge of the blow than in the middle of it.
                    if (depth < 2 || PixelNoise.Value(cx, cy, seed + 37) > (depth < 14 ? 0.3f : 0.13f)) continue;
                    int sx = 2 + (int)(PixelNoise.Hash(cx, cy, seed + 43) % (uint)(size - 3)), sy = 3 + (int)(PixelNoise.Hash(cx, cy, seed + 47) % (uint)(size - 4));
                    bool starred = PixelNoise.Hash(cx, cy, seed + 53) % 2 == 0;
                    for (int y = 0; y < size; y++)
                    {
                        for (int x = 0; x < size; x++)
                        {
                            // The far wall of the hole is lit, two pixels of it; the near sill catches the light.
                            var c = y < 2 ? wall : y == size - 1 ? sill : starred && x == sx && y == sy ? star : dark;
                            Put(buffer, ((flip ? h - 1 - y0 - y : y0 + y) * w + x0 + x) * 4, c, 0.9f);
                        }
                    }
                }
            }

            int At(int x, int y) => x < w && y < h ? field.Depth[y * w + x] : 0;
        }

        // What a stroke of Shigure's leaves instead of soot: the blossom on the floor blown clear of the middle of it and
        // lying in a drift along both its edges, thinning inward. No black, so a floor she has cut all over stays light and
        // the next warning reads on it.
        public static void PetalScar(HazardField field, int seed, byte[] buffer, bool flip)
        {
            int w = field.Width, h = field.Height;
            Array.Clear(buffer, 0, w * h * 4);
            Rgba shade = new Rgba(24, 12, 22, 255), deep = new Rgba(196, 92, 136, 255), petal = new Rgba(244, 164, 196, 255), pale = new Rgba(255, 224, 234, 255);
            // A petal is two or three pixels, one at most in each cell of three.
            for (int cy = 0; cy + 3 <= h; cy += 3)
            {
                for (int cx = 0; cx + 3 <= w; cx += 3)
                {
                    int x = cx + (int)(PixelNoise.Hash(cx, cy, seed + 11) % 2), y = cy + (int)(PixelNoise.Hash(cx, cy, seed + 13) % 2);
                    int depth = field.Depth[y * w + x];
                    if (depth < 2) continue;
                    float drift = PixelNoise.Value(cx / 12, cy / 12, seed + 17), odds = depth < 9 ? 0.25f + 0.5f * drift : depth < 18 ? 0.05f + 0.22f * drift : 0.05f;
                    if (PixelNoise.Value(cx, cy, seed + 19) > odds) continue;
                    bool lying = PixelNoise.Hash(cx, cy, seed + 23) % 2 == 0;
                    var body = PixelNoise.Hash(cx, cy, seed + 29) % 4 == 0 ? pale : petal;
                    Dot(x, y + 1, shade, 0.35f);
                    Dot(x + 1, y + 1, lying ? shade : deep, lying ? 0.35f : 0.85f);
                    Dot(x, y, body, 0.9f);
                    if (lying) Dot(x + 1, y, deep, 0.85f);
                }
            }

            void Dot(int x, int y, Rgba c, float alpha)
            {
                if (x < w && y < h && field.Depth[y * w + x] > 0) Put(buffer, ((flip ? h - 1 - y : y) * w + x) * 4, c, alpha);
            }
        }

        // What the crown wraith's blows leave: no soot, only gold dust and the prints of a waltz going round in it, a pair and
        // a single foot by turns.
        public static void WaltzScar(HazardField field, int seed, byte[] buffer, bool flip)
        {
            int w = field.Width, h = field.Height;
            const int cell = 26;
            Array.Clear(buffer, 0, w * h * 4);
            // However wide the blow, no more prints than a couple leaves: the floor and the next mark show through.
            int area = 0;
            for (int i = 0; i < w * h; i++) if (field.Depth[i] >= 3) area++;
            float share = Math.Min(0.3f, 7f * cell * cell / Math.Max(1, area));
            uint sparse = (uint)Math.Max(97, area / 110);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int depth = field.Depth[y * w + x];
                    if (depth < 3) continue;
                    uint grain = PixelNoise.Hash(x, y, seed);
                    int at = ((flip ? h - 1 - y : y) * w + x) * 4;
                    int cx = x / cell, cy = y / cell, n = cy * 97 + cx;
                    if (Rnd(seed + 5, n) < share)
                    {
                        float mx = (cx + 0.35f + 0.3f * Rnd(seed + 6, n)) * cell, my = (cy + 0.35f + 0.3f * Rnd(seed + 7, n)) * cell;
                        // Round the middle of the blow, now in, now out.
                        float turn = (float)Math.Atan2(field.OriginY - my, mx - field.OriginX) + (float)Math.PI / 2 + (Rnd(seed + 8, n) - 0.5f) * 1.2f;
                        float c = (float)Math.Cos(turn), s = (float)Math.Sin(turn), dx = x - mx, dy = my - y, along = dx * c + dy * s, across = dy * c - dx * s;
                        bool on = (cx + cy) % 3 != 0 ? CrownWraithArt.OnSole(along, across) : CrownWraithArt.OnSole(along - 2, across - 3.4f) || CrownWraithArt.OnSole(along + 3, across + 3.4f);
                        if (on)
                        {
                            if (grain % 6 != 0) Put(buffer, at, grain % 4 == 0 ? new Rgba(255, 220, 96) : new Rgba(214, 156, 34), 0.6f);
                            continue;
                        }
                    }
                    if (grain % sparse == 0) Put(buffer, at, grain % 2 == 0 ? new Rgba(255, 228, 120) : new Rgba(214, 156, 34), 0.5f);
                }
        }

        // What a company leaves on the floor in place of soot: the prints of its boots or its hooves, file by file, all one
        // way (the mad general's, WorldView.GhostCompany.cs).
        public enum Tread : byte
        {
            Boots,
            Hooves,
        }

        public static void TreadScar(HazardField field, Tread tread, int seed, byte[] buffer, bool flip)
        {
            int w = field.Width, h = field.Height;
            bool boots = tread == Tread.Boots;
            // From file to file, from one print of a foot to its next, how far out each foot falls, half a print's length.
            float file = boots ? 31 : 36, pace = boots ? 30 : 33, feet = boots ? 5f : 6f, half = boots ? 6.2f : 4.6f;
            Rgba print = new Rgba(16, 26, 30), lit = new Rgba(120, 214, 178), dust = new Rgba(38, 34, 40);
            for (int y = 0; y < h; y++)
            {
                int row = (flip ? h - 1 - y : y) * w * 4;
                for (int x = 0; x < w; x++)
                {
                    int at = row + x * 4, depth = field.Depth[y * w + x];
                    buffer[at + 3] = 0;
                    if (depth < 3) continue;
                    if (depth > 6 + 6 * PixelNoise.Value(x >> 2, y >> 2, seed) && Thin(x, y, 0.5f)) Put(buffer, at, dust, 0.3f);
                    float px = (x - field.OriginX) * field.Scale, py = (field.OriginY - y) * field.Scale;
                    float along = px * field.Cos + py * field.Sin, across = py * field.Cos - px * field.Sin;
                    int man = (int)Math.Floor(across / file);
                    float off = across - (man + 0.5f) * file;
                    int foot = off < 0 ? 0 : 1;
                    off -= (foot == 0 ? -feet : feet);
                    float run = along / pace + 0.5f * foot + 0.12f * Rnd(seed, man);
                    int step = (int)Math.Floor(run);
                    // One in so many has been trodden out by the man behind.
                    if (Rnd(seed + man * 31, step * 2 + foot) < 0.2f) continue;
                    float a = (run - step - 0.5f) * pace;
                    // Out to the side of each foot, for its outline.
                    float o = foot == 0 ? -off : off;
                    float inside;
                    if (boots)
                    {
                        // The sole, and the heel apart from it.
                        float sole = 1 - ((a - 1.8f) * (a - 1.8f) / 20f + (o - 0.3f) * (o - 0.3f) / 7f);
                        float heel = 1 - ((a + 4.9f) * (a + 4.9f) / 4.4f + o * o / 4.6f);
                        inside = Math.Max(sole, heel);
                    }
                    else
                    {
                        // A shoe open at the back.
                        float r = (float)Math.Sqrt(a * a + off * off);
                        inside = a < -2.2f && Math.Abs(off) < 2 ? -1 : 1 - Math.Abs(r - half + 0.9f) / 1.5f;
                    }
                    if (inside > 0.22f) Put(buffer, at, print, 0.62f);
                    else if (inside > 0) Put(buffer, at, lit, 0.4f);
                }
            }
        }

        static readonly Rgba[] Glitter = { new Rgba(140, 214, 250), new Rgba(248, 156, 212), new Rgba(250, 214, 116), new Rgba(140, 230, 168) };

        // What the crystal queen's light leaves in place of soot: the dust of crystal strewn thin inside the shape, a grain
        // here and there in one of her four colours and a few big enough to throw a cross of light. Nothing is filled in, so
        // the next mark reads over it.
        public static void GlitterScar(HazardField field, int seed, byte[] buffer, bool flip)
        {
            int w = field.Width, h = field.Height;
            Array.Clear(buffer, 0, w * h * 4);
            const int cell = 7;
            for (int cy = 0; cy * cell < h; cy++)
                for (int cx = 0; cx * cell < w; cx++)
                {
                    float roll = PixelNoise.Value(cx, cy, seed);
                    if (roll > 0.6f) continue;
                    int x = cx * cell + (int)(cell * PixelNoise.Value(cx, cy, seed + 1)), y = cy * cell + (int)(cell * PixelNoise.Value(cx, cy, seed + 2));
                    var colour = Glitter[(int)(PixelNoise.Value(cx, cy, seed + 3) * 3.99f)];
                    if (roll < 0.07f)
                    {
                        // A grain that shines: white with four arms.
                        for (int i = 1; i <= 2; i++)
                        {
                            float faint = i == 1 ? 0.8f : 0.35f;
                            Grain(x - i, y, colour, faint);
                            Grain(x + i, y, colour, faint);
                            Grain(x, y - i, colour, faint);
                            Grain(x, y + i, colour, faint);
                        }
                        Grain(x, y, new Rgba(255, 255, 255), 1);
                    }
                    else if (roll < 0.24f)
                    {
                        // A splinter lying: two pixels and its dark foot.
                        Grain(x, y, colour, 0.85f);
                        Grain(x + 1, y - 1, colour.Mix(new Rgba(255, 255, 255), 0.5f), 0.85f);
                        Grain(x + 1, y, new Rgba(30, 42, 74), 0.5f);
                    }
                    else Grain(x, y, colour, 0.45f + 0.4f * PixelNoise.Value(cx, cy, seed + 4));
                }

            void Grain(int x, int y, Rgba c, float alpha)
            {
                if (x < 0 || y < 0 || x >= w || y >= h || field.Depth[y * w + x] < 3) return;
                Put(buffer, ((flip ? h - 1 - y : y) * w + x) * 4, c, alpha);
            }
        }

        // What the antlion's sand leaves: no soot and no cracks, a hollow in the sand with a lit lip, combed by the
        // courses it ran down in and filling again from the edge in.
        public static void SandScar(HazardField field, int seed, byte[] buffer, bool flip)
        {
            var colors = Stuffs[(int)FloorStuff.Sand];
            Rgba lit = colors[0], main = colors[1], shade = colors[2], dark = new Rgba(118, 80, 50, 255);
            int w = field.Width, h = field.Height;
            System.Array.Clear(buffer, 0, w * h * 4);
            for (int y = 0; y < h; y++)
            {
                int row = (flip ? h - 1 - y : y) * w * 4;
                for (int x = 0; x < w; x++)
                {
                    int depth = field.Depth[y * w + x];
                    if (depth == 0) continue;
                    // Slumped in over the edge here and there.
                    float in1 = depth - 2 - 9 * PixelNoise.Value(x / 9, y / 9, seed);
                    if (in1 <= 0) continue;
                    int at = row + x * 4;
                    if (in1 < 2) { Put(buffer, at, main, 0.32f); continue; }
                    // Courses: bands by how deep in, their lower lip dark, broken up.
                    float band = (in1 + 3 * PixelNoise.Value(x / 6, y / 6, seed + 7)) / 9;
                    band -= (float)Math.Floor(band);
                    bool broken = PixelNoise.Value(x / 12, y / 12, seed + 3) > 0.62f;
                    if (!broken && band < 0.18f) Put(buffer, at, dark, 0.5f);
                    else if (!broken && band > 0.86f) Put(buffer, at, main, 0.34f);
                    else if (PixelNoise.Hash(x, y, seed) % 19 == 0) Put(buffer, at, main, 0.6f);
                    else Put(buffer, at, shade, Thin(x, y, 0.5f) ? 0.4f : 0.28f);
                }
            }
        }

        // What a stroke of Kyle's leaves instead of soot: one thin slit where the blade went and the grass parted along both
        // its sides. The rest of the shape stays the floor it was. A straight cut is a line down its middle, a wide one a
        // bow near its rim and a shorter one inside, a round one two lines crossing, a ring the blade gone round.
        public static void CutScar(HazardField field, int seed, byte[] buffer, bool flip)
        {
            int w = field.Width, h = field.Height;
            Array.Clear(buffer, 0, w * h * 4);
            Rgba slit = new Rgba(22, 30, 30, 255), shade = new Rgba(44, 66, 44, 255), blade = new Rgba(150, 196, 108, 255), tip = new Rgba(222, 240, 176, 255);
            float reach = Math.Max(w, h), cos = field.Cos, sin = field.Sin;
            switch (field.Form)
            {
                case HazardForm.Band:
                    Slit(t => (field.OriginX + cos * reach * t, field.OriginY - sin * reach * t), reach, 0);
                    break;
                case HazardForm.Cone:
                    Bow(0.86f, 0, 360);
                    Bow(0.52f, 1, 360);
                    break;
                case HazardForm.Donut:
                case HazardForm.Gapped:
                {
                    int most = w / 2;
                    Bow(0.94f * most, 0, 360);
                    Bow(0.8f * most, 1, 360);
                    break;
                }
                default:
                {
                    float a = (PixelNoise.Value(seed, 5, 61) - 0.5f) * 0.6f + 0.6f;
                    for (int i = 0; i < 2; i++)
                    {
                        float ca = (float)Math.Cos(i == 0 ? a : Math.PI - a), sa = (float)Math.Sin(i == 0 ? a : Math.PI - a), far = w * 0.44f;
                        Slit(t => (field.OriginX + ca * far * (2 * t - 1), field.OriginY - sa * far * (2 * t - 1)), far * 2, i);
                    }
                    break;
                }
            }

            // Round the origin at a share of the cone's reach (or so many pixels off); what is not in the shape is not drawn.
            void Bow(float at, int salt, float degrees)
            {
                float far = at > 1 ? at : at * Reach();
                Slit(t => (field.OriginX + (float)Math.Cos(t * degrees * Math.PI / 180) * far, field.OriginY - (float)Math.Sin(t * degrees * Math.PI / 180) * far), 2 * (float)Math.PI * far, salt);
            }

            // How far the shape goes from its origin.
            float Reach()
            {
                float most = 0;
                for (int y = 0; y < h; y += 2)
                    for (int x = 0; x < w; x += 2)
                        if (field.Depth[y * w + x] > 0) most = Math.Max(most, (x - field.OriginX) * (x - field.OriginX) + (y - field.OriginY) * (y - field.OriginY));
                return (float)Math.Sqrt(most);
            }

            void Slit(Func<float, (float X, float Y)> way, float length, int salt)
            {
                int steps = Math.Max(1, (int)length);
                // The grass first, the slit over it.
                for (int pass = 0; pass < 2; pass++)
                    for (int i = 0; i <= steps; i++)
                    {
                        var (x, y) = way(i / (float)steps);
                        var (nx, ny) = way(Math.Min(1, (i + 2) / (float)steps));
                        var (bx, by) = way(Math.Max(0, (i - 2) / (float)steps));
                        float dx = nx - bx, dy = ny - by, long_ = Math.Max(0.01f, (float)Math.Sqrt(dx * dx + dy * dy));
                        float ox = -dy / long_, oy = dx / long_;
                        if (pass == 1)
                        {
                            Dot(x, y, slit, 0.85f);
                            Dot(x + ox, y + oy, slit, 0.6f);
                            continue;
                        }
                        Dot(x - ox, y - oy, shade, 0.5f);
                        Dot(x + 2 * ox, y + 2 * oy, shade, 0.5f);
                        // A blade of grass laid aside every few pixels, now on this side and now on that.
                        if (PixelNoise.Hash(i / 3, salt, seed + 41) % 3 != 0 || i % 3 != 0) continue;
                        int side = PixelNoise.Hash(i, salt, seed + 43) % 2 == 0 ? 1 : -1, tall = 3 + (int)(PixelNoise.Hash(i, salt, seed + 47) % 4);
                        for (int k = 0; k < tall; k++)
                            Dot(x + side * ox * (2 + k) + dx / long_ * k * 0.7f, y + side * oy * (2 + k) + dy / long_ * k * 0.7f, k == tall - 1 ? tip : blade, 0.85f);
                    }
            }

            void Dot(float fx, float fy, Rgba c, float alpha)
            {
                int x = (int)Math.Floor(fx), y = (int)Math.Floor(fy);
                if (x >= 0 && y >= 0 && x < w && y < h && field.Depth[y * w + x] > 1) Put(buffer, ((flip ? h - 1 - y : y) * w + x) * 4, c, alpha);
            }
        }

        static float Rnd(int a, int b) => PixelNoise.Value(a, b, 977);

        // A crack, kept inside the shape.
        static void Line(HazardField field, byte[] buffer, bool flip, float x0, float y0, float x1, float y1, Rgba c, int thick)
        {
            int steps = (int)Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0)) + 1;
            for (int i = 0; i <= steps; i++)
            {
                int x = (int)Math.Floor(x0 + (x1 - x0) * i / steps), y = (int)Math.Floor(y0 + (y1 - y0) * i / steps);
                for (int o = 0; o < thick; o++)
                {
                    int px = x + o, py = y;
                    if (px < 0 || py < 0 || px >= field.Width || py >= field.Height || field.Depth[py * field.Width + px] < 2) continue;
                    Put(buffer, ((flip ? field.Height - 1 - py : py) * field.Width + px) * 4, c, 0.9f);
                }
            }
        }

        // A buffer written top down, as a picture (the preview's).
        public static PixelImage Image(HazardField field, byte[] buffer)
        {
            var image = new PixelImage(field.Width, field.Height);
            for (int y = 0; y < field.Height; y++)
            {
                for (int x = 0; x < field.Width; x++)
                {
                    int at = (y * field.Width + x) * 4;
                    if (buffer[at + 3] > 0) image[x, y] = new Rgba(buffer[at], buffer[at + 1], buffer[at + 2], buffer[at + 3]);
                }
            }
            return image;
        }

        // A spark with the streak it leaves, flying to the right: its head bright, its tail thinning out.
        public static PixelImage Spark(Rgba head, Rgba tail)
        {
            var image = new PixelImage(6, 1);
            image[5, 0] = head;
            image[4, 0] = head.Mix(tail, 0.5f);
            image[3, 0] = tail;
            image[2, 0] = tail.WithAlpha(190);
            image[1, 0] = tail.WithAlpha(120);
            image[0, 0] = tail.WithAlpha(60);
            return image;
        }

        public const int Chunks = 3;

        // A bit of the floor thrown up: lit from above, dark beneath.
        public static PixelImage Chunk(FloorStuff stuff, int variant)
        {
            var c = Stuffs[(int)stuff];
            var palette = new Dictionary<char, Rgba> { ['L'] = c[0], ['M'] = c[1], ['D'] = c[2] };
            return (variant % Chunks) switch
            {
                0 => PixelImage.FromRows(palette, ".LM.", "LMMD", "MMDD", ".DD."),
                1 => PixelImage.FromRows(palette, "LM.", "MMD", ".DD"),
                _ => PixelImage.FromRows(palette, "LM", "MD"),
            };
        }

        // A puff of dust, white for the view to tint: thinned at its rim.
        public static PixelImage Puff(int size)
        {
            var image = new PixelImage(size, size);
            float r = size / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - r, dy = y + 0.5f - r, d = (float)Math.Sqrt(dx * dx + dy * dy) / r;
                    if (d > 1 || d > 0.6f && !Thin(x, y, 0.5f)) continue;
                    image[x, y] = dy < -r * 0.2f ? Rgba.White : new Rgba(214, 214, 214);
                }
            }
            return image;
        }
    }
}
