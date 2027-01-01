using System;

namespace Game.Client
{
    // The plague marshal's body, put together from its skeleton for one of five sides.
    static partial class PlagueMarshalArt
    {
        // Where things of a frame are, in pixels from the feet (right and up), for what WorldView hangs on them.
        public struct Joints
        {
            public float HeadX, HeadY, BeakX, BeakY, TipX, TipY, ButtX, ButtY, HandX, HandY;
        }

        public static PixelImage Draw(BossView view, MarshalPose pose, int frame, int phase = 1) => Render(view, pose, frame, phase, out _);
        public static PixelImage Draw(BossView view, MarshalPose pose, float progress, int phase = 1) => Render(view, pose, FrameAt(pose, progress), phase, out _);

        public static Joints JointsOf(BossView view, MarshalPose pose, int frame)
        {
            var s = new Sheet(view);
            Bones(s, PoseOf(pose, frame), out var joints);
            return joints;
        }

        // The way each side looks on the screen: where ahead of it goes (right, and toward the eye).
        static (float X, float Y) AheadOf(BossView view) => view switch
        {
            BossView.Front => (0f, 1f),
            BossView.FrontSide => (0.72f, 0.7f),
            BossView.Side => (1f, 0f),
            BossView.BackSide => (0.72f, -0.7f),
            _ => (0f, -1f),
        };

        struct V3
        {
            public float F, R, U;
            public V3(float f, float r, float u) { F = f; R = r; U = u; }
            public static V3 operator +(V3 a, V3 b) => new V3(a.F + b.F, a.R + b.R, a.U + b.U);
            public static V3 operator -(V3 a, V3 b) => new V3(a.F - b.F, a.R - b.R, a.U - b.U);
            public static V3 operator *(V3 a, float s) => new V3(a.F * s, a.R * s, a.U * s);
            public float Length => (float)Math.Sqrt(F * F + R * R + U * U);
            public V3 One => this * (1 / Math.Max(0.001f, Length));
        }

        static V3 Mix(V3 a, V3 b, float t) => a + (b - a) * t;
        static float Sin(float v) => (float)Math.Sin(v);
        static float Cos(float v) => (float)Math.Cos(v);

        static Rgba[] Tones(params string[] hex) => Array.ConvertAll(hex, Rgba.Hex);

        // Dark to light.
        static readonly Rgba[] Brass = Tones("1D1922", "403840", "6E5F4C", "A98F58", "E8D498");
        static readonly Rgba[] Rust = Tones("2A0E08", "662A10", "9C4A1A", "CC7A30", "EFB25E");
        static readonly Rgba[] Horn = Tones("2C180C", "6E4620", "A87632", "D2A250", "F2D68E");
        static readonly Rgba[] Cloth = Tones("131019", "231E2C", "343040", "484250", "7C6C54");
        static readonly Rgba[] Fur = Tones("190D0A", "3A2016", "5E3A22", "86583A", "AE8058");
        static readonly Rgba[] Hide = Tones("20100A", "4A2210", "7A3E1A", "A8602C", "D08A48");
        static readonly Rgba[] Rot = Tones("1E3210", "3E6418", "6E9A26", "A6D436", "E2FF86");
        static readonly Rgba Ink = new Rgba(12, 8, 12);

        static Rgba Tone(Rgba[] ramp, float l) => ramp[l < 0.22f ? 0 : l < 0.42f ? 1 : l < 0.64f ? 2 : l < 0.86f ? 3 : 4];

        const byte LegFar = 1, LegNear = 2, BodyPart = 3, CapePart = 4, ArmRight = 5, ArmLeft = 6, HeadPart = 7, SpearPart = 8, CowlPart = 9, PadRight = 10, PadLeft = 11, BeakPart = 12, FlagPart = 13, EyePart = 14;

        // The picture being made: colour, how near the eye, and which part each pixel is of.
        sealed class Sheet
        {
            public readonly PixelImage Image = new PixelImage(Width, Height);
            public readonly float[] Near = new float[Width * Height];
            public readonly byte[] Part = new byte[Width * Height];
            // Where on its part's skin the pixel being laid lies, kept for the finishing pass (PlagueMarshalArt.Detail.cs).
            public readonly float[] U = new float[Width * Height], V = new float[Width * Height];
            public float Along, Across;
            // How far his trunk and legs are held back, so that a cape seen from behind lies over them.
            public float Under;
            readonly float _ax, _ay;
            // The whole of it swaying, a wave going up through the body.
            public float ShiftX, Wave, Beat;

            public Sheet(BossView view)
            {
                (_ax, _ay) = AheadOf(view);
                for (int i = 0; i < Near.Length; i++) Near[i] = -1000;
            }

            public float XOf(V3 p) => p.F * _ax - p.R * _ay;
            public float DeepOf(V3 p) => p.F * _ay + p.R * _ax;
            public (float X, float Y, float Z) At(V3 p)
            {
                float deep = DeepOf(p);
                return (Width / 2 + ShiftX + XOf(p), GroundRow - p.U + deep * 0.5f, deep + p.U * 0.5f);
            }

            public (float X, float Y) Ahead => (_ax, _ay);

            public V3 ToEye => new V3(_ay, _ax, 0.5f);

            public void Put(int x, int y, float z, Rgba color, byte part)
            {
                if (Under > 0 && part <= BodyPart) z -= Under;
                if (part != SpearPart && Wave > 0) x += (int)Math.Floor(Sin(y * 0.21f + Beat) * Wave * Clamp01((GroundRow - y) / 30f) + 0.5f);
                if (x < 0 || y < 0 || x >= Width || y >= Height) return;
                int i = y * Width + x;
                if (z <= Near[i]) return;
                Near[i] = z;
                Part[i] = part;
                U[i] = Along;
                V[i] = Across;
                Image[x, y] = color;
            }
        }

        // A limb from a to b, round, coloured by how far along it a pixel lies, how far across (-1 to 1) and the light.
        static void Limb(Sheet s, V3 a, V3 b, float ra, float rb, byte part, Func<float, float, float, Rgba> color, float lift = 0)
        {
            var (x0, y0, z0) = s.At(a);
            var (x1, y1, z1) = s.At(b);
            float dx = x1 - x0, dy = y1 - y0, len2 = dx * dx + dy * dy, len = (float)Math.Sqrt(Math.Max(0.01f, len2));
            float r = Math.Max(ra, rb) + 1;
            for (int y = (int)(Math.Min(y0, y1) - r); y <= Math.Max(y0, y1) + r; y++)
                for (int x = (int)(Math.Min(x0, x1) - r); x <= Math.Max(x0, x1) + r; x++)
                {
                    float px = x + 0.5f - x0, py = y + 0.5f - y0;
                    float t = len2 < 0.01f ? 1 : Clamp01((px * dx + py * dy) / len2);
                    float ox = px - dx * t, oy = py - dy * t, rad = Math.Max(0.3f, ra + (rb - ra) * t);
                    float d2 = (ox * ox + oy * oy) / (rad * rad);
                    if (d2 > 1) continue;
                    float bulge = (float)Math.Sqrt(1 - d2);
                    float l = 0.34f + 0.3f * bulge + (-ox * 0.5f - oy * 0.66f) / rad * 0.44f;
                    (s.Along, s.Across) = (t, (px * dy - py * dx) / len / rad);
                    s.Put(x, y, z0 + (z1 - z0) * t + bulge * rad + lift, color(t, s.Across, l), part);
                }
        }

        // The joint between two bones from a to c, bent toward the pole.
        static V3 Bend(V3 a, V3 c, float upper, float lower, V3 pole)
        {
            var line = c - a;
            float d = Math.Max(0.5f, line.Length);
            var dir = line * (1 / d);
            float along = (upper * upper - lower * lower + d * d) / (2 * d);
            if (d >= upper + lower) return a + line * (upper / (upper + lower));
            float off = (float)Math.Sqrt(Math.Max(0, upper * upper - along * along));
            float dot = pole.F * dir.F + pole.R * dir.R + pole.U * dir.U;
            return a + dir * along + (pole - dir * dot).One * off;
        }

        // Rats packed together: fur in clumps that shift from frame to frame.
        static Rgba FurAt(float u, float v, float l, int salt)
        {
            int cx = (int)Math.Floor(u * 1.7f), cy = (int)Math.Floor(v * 3.2f);
            float n = PixelNoise.Value(cx, cy, salt);
            return n > 0.93f ? Eye(salt + cx) : Tone(Fur, l + (n - 0.55f) * 0.5f);
        }

        static Rgba Eye(int salt) => (salt & 3) == 0 ? Rot[3] : new Rgba(230, 70, 40);

        // Plate: bright along the top edge of each band, dark in the seam under it, a rivet here and there, rot in it.
        static Rgba PlateAt(float t, float across, float l, float bands, float rot, int salt)
        {
            if (Is(Trait.Grain)) return Worked(t, across, l, bands, rot, salt);
            float at = t * bands, part = at - (float)Math.Floor(at);
            float n = PixelNoise.Value((int)(t * 26), (int)(across * 5 + 9), salt);
            if (rot > 0 && PixelNoise.Value((int)(t * 9), (int)(across * 2.4f + 9), salt + 7) < rot) return Tone(Rot, l - 0.02f + n * 0.12f);
            if (part < 0.17f) return Tone(Brass, 0.12f);
            if (part < 0.36f) return Tone(Brass, l + 0.24f);
            if (n > 0.94f) return Brass[l > 0.5f ? 4 : 2];
            return n < 0.08f ? Tone(Rust, l) : Tone(Brass, l - 0.02f + (n - 0.5f) * 0.1f);
        }

        static void Leg(Sheet s, V3 hip, V3 foot, bool right, byte part, float rot, int salt, float peel = 0)
        {
            var ankle = foot + new V3(0, 0, 3.5f);
            var knee = Bend(hip, ankle, 16, 14.5f, new V3(1, right ? 0.3f : -0.3f, 0.1f));
            if (Is(Trait.Stance)) knee = Eased(hip, knee, ankle);
            float closer = Is(Trait.Stance) ? 0.8f : 0;
            Limb(s, hip, knee, 6.2f, 4.6f, part, (t, c, l) => t < 0.2f ? FurAt(c * 3, t * 8, l - 0.1f, salt) : PlateAt(t, c, l - 0.06f, 3.2f, rot, 11));
            Limb(s, Mix(hip, knee, 0.93f) + new V3(1.6f - closer, 0, 0.6f), Mix(knee, ankle, 0.08f) + new V3(1.8f - closer, 0, 0), 4.3f, 3.9f, part, (t, c, l) => Tone(Brass, l + (Math.Abs(c) < 0.14f ? 0.24f : 0.04f)), 0.8f);
            Limb(s, Mix(knee, ankle, 0.16f), ankle, 4.5f, 3.1f, part, (t, c, l) => Math.Abs(c + 0.1f) < 0.16f ? Tone(Brass, l + 0.26f) : PlateAt(t, c, l, 2, rot, 13));
            Limb(s, ankle + new V3(-1, 0, -1.4f), ankle + new V3(5.6f - peel * 0.25f, right ? 1.6f : -1.6f, -1.8f - peel), 2.9f, 2.1f, part, (t, c, l) => t > 0.2f && t < 0.34f || t > 0.6f && t < 0.72f ? Brass[0] : Tone(Brass, l - 0.04f), 0.3f);
        }

        static void Arm(Sheet s, V3 shoulder, V3 hand, bool right, byte part, float rot, int salt, float wide = 0)
        {
            var elbow = Bend(shoulder, hand, 13.5f, 13, new V3(-0.45f, (right ? 0.75f : -0.75f) * (1 + wide), -0.7f + 0.3f * wide));
            Limb(s, shoulder, elbow, 4.6f, 3.9f, part, (t, c, l) => t < 0.3f ? FurAt(c * 3, t * 7, l - 0.1f, salt) : PlateAt(t, c, l - 0.04f, 4.4f, rot, 17));
            Limb(s, Mix(shoulder, elbow, 0.95f), Mix(elbow, hand, 0.07f), 4.2f, 4, part, (t, c, l) => Tone(Brass, l + 0.08f), 0.7f);
            Limb(s, Mix(elbow, hand, 0.18f), Mix(elbow, hand, 0.86f), 3.7f, 3.5f, part, (t, c, l) => t > 0.86f ? Tone(Brass, l + 0.25f) : PlateAt(t, c, l, 2.1f, rot, 19));
            Limb(s, Mix(elbow, hand, 0.9f), hand, 2.9f, 3.3f, part, (t, c, l) => Tone(Hide, l + (t > 0.95f ? 0.08f : -0.1f)), 1);
        }

        // The trunk: rings from the hem of its plates to the neck, each an oval turned the way the chest faces; a
        // pixel's colour is by where round the body and how high it lies.
        static void Trunk(Sheet s, V3 hip, V3 chest, float twist, float rot, int frame)
        {
            const float High = 27;
            for (float h = -17; h <= High; h += 0.45f)
            {
                float up = h / High;
                var centre = h < 0 ? hip + new V3(0, 0, h) : Mix(hip, chest, Math.Min(1.05f, up));
                float a, b;
                if (h < 0) { a = 8.6f - h * 0.2f; b = 6.4f - h * 0.14f; }
                else if (h < 7) { a = 8.4f; b = 6.2f; }
                else if (h < 20) { a = 8.8f + (h - 7) * 0.32f; b = 6.4f + (h - 7) * 0.17f; }
                else { a = 13 - (h - 20) * 0.62f; b = 8.6f - (h - 20) * 0.4f; }
                float turn = twist * (h < 0 ? 0.3f : 0.3f + 0.7f * Clamp01(up));
                float c = Cos(turn), n = Sin(turn);
                for (float ang = 0; ang < 6.2832f; ang += 0.035f)
                {
                    float ahead = Cos(ang) * b, side = Sin(ang) * a;
                    float around = ang > 3.1416f ? ang - 6.2832f : ang;
                    // The front cloth and the plates over the hips hang to different lengths.
                    if (h < 0 && h < -Hem(around)) continue;
                    var off = new V3(ahead * c - side * n, ahead * n + side * c, 0);
                    if (s.DeepOf(off) < -1.2f) continue;
                    var (x, y, z) = s.At(centre + off);
                    float face = -s.XOf(off) / a;
                    float l = 0.48f + face * 0.3f + (h - 8) * 0.009f;
                    (s.Along, s.Across) = (around, h);
                    s.Put((int)Math.Floor(x), (int)Math.Floor(y), z, TrunkColor(around, h, l, rot, frame), BodyPart);
                }
            }
        }

        static float Hem(float around)
        {
            float w = Math.Abs(around);
            return w < 0.55f ? 14.5f + 2 * PixelNoise.Value((int)(around * 7 + 20), 2, 5) : w < 1.75f ? 10.5f : 8;
        }

        static Rgba TrunkColor(float around, float h, float l, float rot, int frame)
        {
            float w = Math.Abs(around), n = PixelNoise.Value((int)(around * 7 + 40), (int)(h * 1.1f + 30), 23);
            // The speckle is gone from worked plate; what is laid on it instead is in PlagueMarshalArt.Detail.cs.
            if (Is(Trait.Grain) && h >= 8.6f && w < 1.9f) { n = 0.5f; l += Breast(around, h); }
            if (h < 0)
            {
                // A rust-edged front cloth between banded plates.
                if (w < 0.55f) return w > 0.44f ? Tone(Rust, l - 0.05f) : h < -8 && n < 0.3f ? Tone(Rot, l - 0.2f) : Tone(Cloth, l + (Math.Abs(around + 0.12f) < 0.08f ? 0.36f : -0.04f));
                if (w < 0.64f) return Brass[0];
                return PlateAt(-h / 10.5f, around, l + 0.02f, 3, rot, 29);
            }
            if (h < 3.2f) return w < 0.22f ? Tone(Brass, l + 0.35f) : Tone(Hide, h > 2.4f ? l + 0.2f : l - 0.06f);
            // Between the belt and the breastplate there is nothing but rats.
            if (h < 7.4f) return FurAt(around * 4, h * 0.7f, l - 0.12f, 31 + frame / 2);
            if (h < 8.6f) return Tone(Brass, l + 0.28f);
            // The breastplate: a keel down the middle, two seams across, rivets, a rust-red crest with a rat's skull.
            if (w < 1.9f)
            {
                float cx = around * 9, cy = h - 17;
                if (Math.Abs(cx) < 3.6f && Math.Abs(cy) < 2.7f - Math.Abs(cx) * 0.45f) return Math.Abs(Math.Abs(cx) - 1.3f) < 0.6f && Math.Abs(cy - 0.4f) < 0.7f ? Ink : Tone(Rust, l + 0.3f - (cy < -1 ? 0.25f : 0));
                if (rot > 0 && PixelNoise.Value((int)(around * 3 + 20), (int)(h / 2.6f), 41) < rot + 0.05f) return Tone(Rot, l + n * 0.14f - 0.04f);
                if (w < 0.07f) return Tone(Brass, l + 0.3f);
                if (around > 0 && w < 0.17f) return Tone(Brass, l - 0.3f);
                if (Math.Abs(h - 12.6f) < 0.5f || Math.Abs(h - 22) < 0.5f) return Brass[0];
                if (Math.Abs(h - 11.7f) < 0.45f && ((int)(around * 8 + 30) & 1) == 0) return Tone(Brass, l + 0.4f);
                if (w > 1.05f && w < 1.16f) return Tone(Brass, 0.15f);
                if (Is(Trait.Grain)) return Stained(around, h, l);
                return n < 0.07f ? Tone(Rust, l) : Tone(Brass, l + 0.05f + (n - 0.5f) * 0.12f);
            }
            return Tone(Cloth, l - 0.1f);
        }

        // The shoulder: a low dome with a rolled, riveted rim, and two narrow plates out from under it down the arm.
        static void Pad(Sheet s, V3 shoulder, bool right, byte part, float rot)
        {
            float side = right ? 1 : -1;
            for (int ring = 2; ring >= 0; ring--)
            {
                var at = shoulder + new V3(0, side * (0.6f + ring * 1.1f), 1.4f - ring * 3.1f);
                var (cx, cy, cz) = s.At(at);
                float wide = 6.9f - ring * 0.8f, high = ring == 0 ? 6.2f : 4.6f, near = 3.4f - ring * 1.6f;
                for (int y = (int)(cy - high); y <= cy + high; y++)
                    for (int x = (int)(cx - wide); x <= cx + wide; x++)
                    {
                        float dx = (x + 0.5f - cx) / wide, dy = (y + 0.5f - cy) / high;
                        // The rim sags in the middle; under it the dome is cut away.
                        float rim = 0.52f - dx * dx * 0.34f;
                        if (dx * dx + dy * dy > (Is(Trait.Rough) ? Beaten(dx, dy, ring, right) : 1) || dy > rim + 0.02f) continue;
                        float l = 0.62f - dx * 0.24f - dy * 0.34f, from = (rim - dy) * high;
                        Rgba color = from < 1 ? Tone(Brass, l - 0.34f) : from < 2 ? Tone(Brass, ((int)(x + 40) % 3 == 0 ? 0.95f : l + 0.2f)) : from < 2.9f && ring == 0 ? Tone(Brass, l - 0.3f)
                            : rot > 0 && dy > -0.5f && PixelNoise.Value((int)(dx * 3 + 9), (int)(dy * 3 + 9), 47 + (right ? 1 : 0)) < rot * 0.7f ? Tone(Rot, l - 0.16f) : Tone(Brass, l + (PixelNoise.Value(x, y, 48) - 0.5f) * 0.12f);
                        if (Is(Trait.Grain)) color = PadAt(color, dx, dy, l, from, ring, right);
                        (s.Along, s.Across) = (ring + dx * 0.4f, dy);
                        s.Put(x, y, cz + (float)Math.Sqrt(1 - dx * dx - Math.Min(1 - dx * dx, dy * dy)) * wide * 0.6f + near, color, part);
                    }
            }
        }

        // The cape: a cloth hung round the shoulders from collarbone about the back to collarbone, long and in rags.
        static void Cape(Sheet s, V3 chest, float twist, float flow, float beat, float caught = 0, float wrap = 0, float back = 0, float waist = 0)
        {
            const int Across = 130, Down = 130;
            const float Long = 53;
            var grid = new V3[Across + 1, Down + 1];
            float c = Cos(twist), n = Sin(twist);
            float fly = Math.Max(-8, Math.Min(34, flow * 2 + 3));
            for (int i = 0; i <= Across; i++)
            {
                float a = i / (float)Across * 2 - 1;
                float behind = Cos(a * 1.5f), side = Sin(a * 1.5f);
                for (int j = 0; j <= Down; j++)
                {
                    float v = j / (float)Down;
                    float over = Math.Min(1, v / 0.14f);
                    float wide = 6 + 7.5f * over + 3.4f * v, deep = 4.5f + 4.6f * over + 2.4f * v;
                    float fall = v < 0.14f ? v * 22 : 3.1f + (v - 0.14f) * Long;
                    // Only its hem stirs much.
                    float ripple = Sin(a * 9 + beat + v * 2.2f) * v * (0.4f + 1.4f * v);
                    float ox = -behind * deep - ripple * 0.8f, oy = side * wide;
                    float stream = fly * v * v * (1.15f - 0.15f * v) * (0.8f + 0.2f * behind);
                    float raise = Math.Abs(fly) > 1 ? fall - (float)Math.Sqrt(Math.Max(6, fall * fall - stream * stream * 0.9f)) : 0;
                    // Wound round it, more the lower it hangs.
                    if (wrap != 0) (c, n) = (Cos(twist + wrap * v), Sin(twist + wrap * v));
                    var p = new V3(ox * c - oy * n, ox * n + oy * c, 0) + chest;
                    p.F -= stream;
                    p.R += Sin(beat - v * 2.6f) * v * (0.5f + Math.Abs(fly) * 0.06f);
                    p.U += 2 - fall + raise + caught * v * v * (4 + 9 * behind);
                    // Bent over, it lies along the back instead of hanging before the legs.
                    if (back > 0) p.F -= back * Clamp01((chest.U - p.U) / Math.Max(8, chest.U - waist));
                    if (p.U < 1.4f) p.U = 1.4f + PixelNoise.Value(i, j, 3) * 0.4f;
                    grid[i, j] = p;
                }
            }
            for (int i = 0; i < Across; i++)
            {
                float a = i / (float)Across * 2 - 1;
                float hem = 0.86f + 0.14f * PixelNoise.Value(i / 5, 3, 71) - (i % 5 == 0 ? 0.05f : 0);
                if (Is(Trait.Rough)) hem = Frayed(hem, i);
                for (int j = 0; j < Down; j++)
                {
                    float v = j / (float)Down;
                    if (v > hem) break;
                    // Holes gnawed in it.
                    if (v > 0.45f && PixelNoise.Value(i / 4, j / 6, 73) > 0.955f) continue;
                    var (x, y, z) = s.At(grid[i, j]);
                    var (xr, yr, _) = s.At(grid[i + 1, j]);
                    var (xd, yd, _) = s.At(grid[i, j + 1]);
                    bool outside = (xr - x) * (yd - y) - (yr - y) * (xd - x) > 0;
                    float fold = Sin(a * 9 + 1.1f + beat + v * 2.2f), fine = Sin(a * 23 + v * 3);
                    float l = 0.44f + fold * (0.1f + 0.14f * v) - s.XOf(grid[i, j] - chest) / 15 * 0.14f - v * 0.05f;
                    // The worn, pale edges of the folds.
                    if (outside && v > 0.1f && fine > 0.93f && fold > -0.2f && PixelNoise.Value(i / 3, j / 13, 79) > 0.3f) l = 0.95f;
                    var color = outside ? Tone(Cloth, l) : Tone(Cloth, l - 0.3f);
                    if (outside && v > hem - 0.1f && PixelNoise.Value(i / 3, j / 3, 83) > 0.72f) color = Tone(Rot, 0.3f);
                    (s.Along, s.Across) = (a, v);
                    s.Put((int)Math.Floor(x), (int)Math.Floor(y), z - 0.6f, color, CapePart);
                }
            }
        }

        // The cowl lying round its neck, two rolls of cloth.
        static void Cowl(Sheet s, V3 neck, float twist)
        {
            for (int roll = 0; roll < 2; roll++)
                for (float ang = 0; ang < 6.2832f; ang += 0.16f)
                {
                    float c = Cos(ang + twist), n = Sin(ang + twist), back = (1 - Cos(ang)) / 2;
                    int r = roll;
                    float at = ang;
                    var p = neck + new V3(c * (6.4f - roll) - 1.2f, n * (8.8f - roll * 1.2f), -1.6f + roll * 2.4f + back * 5.2f);
                    Limb(s, p, p, 2.9f, 2.9f, CowlPart, (t, across, l) => Tone(Cloth, l + (Sin(at * 5 + r * 2) > 0.7f && l > 0.5f ? 0.4f : -0.02f)));
                }
        }

        // The helm: a round of riveted plates; the beak a long curved cone out of it, its lower half on a hinge.
        static void Head(Sheet s, V3 head, V3 ahead, float jaw, float glow, int phase, float rot)
        {
            var side = new V3(-ahead.R, ahead.F, 0).One;
            const float R = 7.2f;
            for (float pitch = -1.45f; pitch <= 1.571f; pitch += 0.055f)
                for (float ang = 0; ang < 6.2832f; ang += 0.055f)
                {
                    float f = Cos(ang) * Cos(pitch), r = Sin(ang) * Cos(pitch), u = Sin(pitch);
                    float ridge = Is(Trait.Rough) ? Ridge(r, u, ang) : 1;
                    var off = ahead * (f * R * 1.06f * ridge) + side * (r * R * 0.94f) + new V3(0, 0, u * R * 1.1f * ridge);
                    float z0 = s.DeepOf(off) + off.U * 0.5f;
                    if (z0 < -1.5f) continue;
                    var (x, y, z) = s.At(head + off);
                    float l = 0.5f - s.XOf(off) / R * 0.26f + u * 0.24f;
                    float around = ang > 3.1416f ? ang - 6.2832f : ang, w = Math.Abs(around);
                    Rgba color;
                    // A crest down the middle, seams beside it, a brow band with rivets, dark sockets.
                    if (u > 0 && Math.Abs(r) < 0.12f) color = Tone(Brass, l + 0.26f);
                    else if (u > 0.1f && Math.Abs(r) < 0.26f) color = Tone(Brass, l - 0.3f);
                    else if (Math.Abs(u - 0.2f) < 0.09f) color = Tone(Brass, l + (((int)(w * 5.5f)) % 2 == 0 ? 0.32f : 0.1f));
                    else if (u < 0.14f && u > -0.34f && w > 0.2f && w < 1f) color = Ink;
                    else if (w > 1.5f && w < 1.64f) color = Tone(Brass, l - 0.32f);
                    else color = rot > 0.1f && PixelNoise.Value((int)(around * 3 + 9), (int)(u * 4 + 9), 53) < rot ? Tone(Rot, l) : Tone(Brass, l + 0.04f);
                    (s.Along, s.Across) = (around, u);
                    s.Put((int)Math.Floor(x), (int)Math.Floor(y), z, color, HeadPart);
                }
            if (phase >= 3)
            {
                // Its helm split from the crown to the eye, green in the crack.
                for (float t = 0; t <= 1; t += 0.05f)
                {
                    float r = -0.25f - t * 0.35f - (((int)(t * 6)) & 1) * 0.1f, u = 0.95f - t * 0.85f, f = (float)Math.Sqrt(Math.Max(0.02f, 1 - r * r - u * u));
                    Dot(s, head + ahead * (f * R * 1.06f) + side * (r * R * 0.94f) + new V3(0, 0, u * R * 1.1f), Rot[3], HeadPart, 0.6f);
                }
            }

            // Eyes.
            var eye = glow < -0.5f ? Brass[1] : phase >= 3 ? Rot[4] : phase == 2 ? new Rgba(240, 246, 170) : new Rgba(248, 246, 236);
            for (int e = -1; e <= 1; e += 2)
                for (int k = 0; k < (Is(Trait.Face) ? 3 : 4); k++)
                    Dot(s, head + ahead * (6.8f - k * 0.9f) + side * (e * (2.4f + k * 1)) + new V3(0, 0, -0.2f + k * 0.5f), Is(Trait.Face) && k != 1 ? eye.Mix(Ink, 0.5f) : eye, EyePart, 2.6f);

            // The beak.
            var root = head + ahead * 5 + new V3(0, 0, -2.2f);
            float drop = 0.34f;
            Beak(s, root, ahead + new V3(0, 0, -drop + jaw * 0.16f), 4.2f, 15.5f, true);
            Beak(s, root + new V3(0, 0, -1.6f), ahead * (1 - jaw * 0.25f) + new V3(0, 0, -drop - 0.12f - jaw * 0.62f), 2.6f, 11.5f, false);
            if (jaw > 0.25f)
            {
                // The throat lit, and the teeth.
                for (float t = 0.15f; t < 0.62f; t += 0.07f)
                {
                    var upper = root + (ahead + new V3(0, 0, -drop + jaw * 0.16f)) * (t * 15) + new V3(0, 0, -1.8f);
                    Limb(s, upper, upper + new V3(0, 0, -jaw * t * 7), 1.2f, 1, BeakPart, (u, c, l) => glow > 0.2f ? Tone(Rot, 0.5f + 0.5f * l) : Rust[0], -1.6f);
                    if (((int)(t * 14) & 1) == 0) Dot(s, upper, Brass[4], BeakPart, 1.6f);
                }
            }
        }

        static void Beak(Sheet s, V3 root, V3 along, float thick, float length, bool upper)
        {
            const int Parts = 7;
            V3 At(float t) => root + along * (t * length) + new V3(0, 0, -t * t * (upper ? 2.8f : 1));
            for (int i = 0; i < Parts; i++)
            {
                float t0 = i / (float)Parts, t1 = (i + 1) / (float)Parts;
                Limb(s, At(t0), At(t1), thick * (1 - t0 * 0.86f), thick * (1 - t1 * 0.86f), BeakPart, (t, c, l) =>
                    upper ? Math.Abs(c) > 0.74f && ((int)((t0 + t / Parts) * 15) & 1) == 0 ? Horn[0] : Tone(Horn, l + (c < -0.1f && c > -0.6f ? 0.26f : 0.08f) - (t0 > 0.7f ? 0.16f : 0)) : Tone(Horn, l - 0.24f), upper ? 0.6f : 0);
            }
        }

        static void Dot(Sheet s, V3 p, Rgba color, byte part, float lift = 0)
        {
            var (x, y, z) = s.At(p);
            s.Put((int)Math.Floor(x), (int)Math.Floor(y), z + lift, color, part);
        }

        const float SpearBehind = 27, SpearAhead = 40;

        // The spear: a rough shaft, an iron collar, a broad leaf of a blade over two hooks, rust on all of it.
        static void Spear(Sheet s, V3 hand, V3 dir, float glow, float trail, float flag, float beat)
        {
            var butt = hand - dir * SpearBehind;
            if (butt.U < 0.5f && dir.U > 0.3f) butt = hand - dir * Math.Max(4, (hand.U - 0.5f) / dir.U);
            var neck = hand + dir * SpearAhead;
            Limb(s, butt, neck, 1.1f, 1.05f, SpearPart, (t, c, l) => Tone(Hide, l - 0.12f + (((int)(t * 23)) % 7 == 0 ? 0.3f : 0)));
            Limb(s, neck - dir * 4, neck, 2.1f, 2.2f, SpearPart, (t, c, l) => Tone(Rust, l + (((int)(t * 4)) % 2 == 0 ? 0.1f : -0.25f)), 0.4f);
            var eye = s.ToEye;
            var wide = new V3(dir.R * eye.U - dir.U * eye.R, dir.U * eye.F - dir.F * eye.U, dir.F * eye.R - dir.R * eye.F).One;
            for (int k = -1; k <= 1; k += 2)
            {
                Limb(s, neck, neck + wide * (k * 6), 1.4f, 1.2f, SpearPart, (t, c, l) => Tone(Rust, l), 0.4f);
                Limb(s, neck + wide * (k * 6), neck + wide * (k * 7.4f) + dir * 4, 1.2f, 0.4f, SpearPart, (t, c, l) => Tone(Rust, l + 0.3f), 0.5f);
            }
            const float Blade = 17;
            for (float t = 0; t <= 1; t += 0.03f)
            {
                float half = t < 0.3f ? 1.4f + t / 0.3f * 2.6f : 4 * (1 - (t - 0.3f) / 0.7f);
                var mid = neck + dir * (t * Blade);
                for (float w = -half; w <= half; w += 0.45f)
                {
                    float edge = Math.Abs(w) / Math.Max(0.4f, half), l = 0.5f + (w < 0 ? 0.16f : -0.12f) + (edge > 0.75f ? 0.24f : 0);
                    var color = Math.Abs(w) < 0.5f ? Rust[1] : glow > 0.3f && edge > 0.55f ? Tone(Rot, 0.5f + glow * 0.5f) : PixelNoise.Value((int)(t * 9), (int)(w + 9), 61) < 0.2f ? Tone(Brass, l + 0.2f) : Tone(Rust, l);
                    Dot(s, mid + wide * w, color, SpearPart, 1.2f);
                }
            }
            if (flag > 0.05f)
            {
                // The rotten cloth, unrolling down from the collar.
                float down = 31 * flag;
                for (float v = 0; v < down; v += 0.45f)
                    for (float u = 0; u < 21; u += 0.45f)
                    {
                        float torn = 21 - 4 * PixelNoise.Value((int)(v / 3), 1, 67);
                        if (u > torn || v > down - 5 * PixelNoise.Value((int)(u / 3), 2, 67)) continue;
                        float wave = Sin(u * 0.32f - beat * 1.4f + v * 0.06f);
                        var p = neck - dir * (2 + v) + new V3(-u * 0.92f, wave * (0.6f + u * 0.12f), -u * 0.12f + wave * 0.8f);
                        Dot(s, p, FlagAt(u, v, 0.5f + wave * 0.22f), FlagPart, -0.5f);
                    }
            }
        }

        // The company's sign, a rat's skull over two crossed bones, on cloth gone green and brown.
        static Rgba FlagAt(float u, float v, float l)
        {
            float x = u - 10, y = v - 11;
            bool skull = x * x / 26 + y * y / 17 < 1 && !(Math.Abs(Math.Abs(x) - 2) < 1.1f && Math.Abs(y + 0.3f) < 1.2f) || Math.Abs(x) < 2.4f && y > 2 && y < 7;
            bool bones = y > 6 && y < 15 && Math.Abs(Math.Abs(x) - Math.Abs(y - 10.5f) * 1.5f) < 1.1f;
            if (skull || bones) return Tone(Brass, l + 0.3f);
            if (u < 1.4f || v < 1.4f) return Tone(Rust, l + 0.1f);
            return PixelNoise.Value((int)(u / 3), (int)(v / 3), 69) < 0.28f ? Tone(Rot, l - 0.12f) : Tone(Hide, l - 0.24f);
        }

        // The skeleton of a pose: where the hips, chest, hands, head and spear are.
        struct Frame
        {
            public V3 Hip, Chest, Neck, Head, Ahead, HandL, HandR, Dir, Grip;
            public float Twist;
        }

        static Frame Bones(Sheet s, Pose p, out Joints joints)
        {
            var f = new Frame { Twist = p[J.Twist] * 0.01745f };
            f.Hip = new V3(p[J.Lean] * 0.25f, p[J.Side] * 0.4f, 31 + p[J.Rise] - p[J.Drop]);
            float lean = p[J.Lean], high = (float)Math.Sqrt(Math.Max(80, 27 * 27 - lean * lean * 0.8f));
            f.Chest = f.Hip + new V3(lean, p[J.Side], high);
            f.Neck = f.Chest + new V3(2.2f + lean * 0.06f, p[J.Side] * 0.1f, 1.5f);
            float bow = p[J.Bow];
            float turn = f.Twist * 0.35f + p[J.Look] * 0.01745f;
            f.Ahead = new V3(Cos(turn), Sin(turn), -bow * 0.07f).One;
            f.Head = f.Neck + new V3(3.4f + bow * 0.5f + lean * 0.08f, 0, 7.6f - Math.Max(0, bow) * 0.5f);
            f.HandL = f.Chest + new V3(p[J.HandF], p[J.HandR], p[J.HandU]);
            f.Dir = new V3(p[J.BladeF], p[J.BladeR], p[J.BladeU]).One;
            var free = f.Chest + new V3(p[J.FreeF], p[J.FreeR], p[J.FreeU]);
            f.HandR = Mix(free, f.HandL - f.Dir * (15 - p[J.Above]), Clamp01(p[J.Hold] * 1.6f));
            f.Grip = f.HandL;
            // All its weight on the spear: the butt is on the floor, and the hand higher up the shaft for that.
            float planted = Clamp01(p[J.Hold] * 1.6f) * Clamp01(p[J.Sag] / 1.5f);
            if (planted > 0 && f.Dir.U > 0.5f) f.Grip -= f.Dir * (planted * Math.Max(0, (f.HandL.U - 0.8f) / f.Dir.U - SpearBehind));
            float loose = Clamp01(p[J.Loose]);
            if (loose > 0)
            {
                // Out of its hand: it stands on its butt an instant, and goes over to the side its hand was on, whole.
                float over = loose * loose;
                var (ax, ay) = s.Ahead;
                var side = new V3(ax, -ay, 0);
                f.Dir = Mix(f.Dir, side + new V3(0, 0, 0.1f), over).One;
                if (loose < 1) f.Dir = (Mix(new V3(0.05f, -0.1f, 1), side, Sin(over * 1.5f)) + new V3(0, 0, 0.1f)).One;
                f.Grip = new V3(14, -14, 1) - side * (26 * over) + f.Dir * SpearBehind;
            }
            joints = default;
            (float, float) From(V3 at) => (s.XOf(at), at.U - s.DeepOf(at) * 0.5f);
            (joints.HeadX, joints.HeadY) = From(f.Head);
            (joints.BeakX, joints.BeakY) = From(f.Head + f.Ahead * 20 + new V3(0, 0, -9));
            (joints.TipX, joints.TipY) = From(f.Grip + f.Dir * (SpearAhead + 15));
            (joints.ButtX, joints.ButtY) = From(f.Grip - f.Dir * SpearBehind);
            (joints.HandX, joints.HandY) = From(f.HandL);
            return f;
        }

        static PixelImage Render(BossView view, MarshalPose pose, int frame, int phase, out Joints joints) =>
            Paint(view, Level(view, pose, frame), BeatOf(pose, frame), pose, frame, phase, pose == MarshalPose.Walk ? 1 : 0, out joints);

        static Pose Level(BossView view, MarshalPose pose, int frame)
        {
            if (view != BossView.Front || !Easy(pose)) return PoseOf(pose, frame);
            var p = With(PoseOf(pose, frame));
            Levels(p, view, 1);
            return p;
        }

        // walks: how much of the hem of its cape is rats. bare: without the arm that holds the spear, and nobody in the plates.
        static PixelImage Paint(BossView view, Pose p, float beat, MarshalPose pose, int frame, int phase, float walks, out Joints joints, bool bare = false)
        {
            var s = new Sheet(view) { Wave = Math.Min(2.2f, p[J.Writhe] * 0.42f), Beat = beat };
            if (p[J.Shake] > 0.05f) s.ShiftX = (frame & 1) == 0 ? p[J.Shake] : -p[J.Shake];
            var b = Bones(s, p, out joints);
            float rot = phase >= 3 ? 0.2f : phase == 2 ? 0.11f : 0.05f;
            int salt = 101 + frame / 2;
            float c = Cos(b.Twist), n = Sin(b.Twist);
            V3 Turned(float f, float r, float u) => new V3(f * c - r * n, f * n + r * c, u);
            float hipTurn = b.Twist * 0.3f;
            V3 HipAt(float r) => b.Hip + new V3(-r * Sin(hipTurn), r * Cos(hipTurn), -2);
            float fold = p[J.Fold], sag = p[J.Sag];
            var right = b.Chest + Turned(-0.5f + 5 * fold, 13 - 4.5f * fold, -3.5f - sag * 0.6f - 1.5f * fold);
            var left = b.Chest + Turned(-0.5f, -13, -3.5f - sag * 0.6f);
            float knee = p[J.Knee];
            var footR = new V3(p[J.RightF], p[J.RightR], p[J.RightU]);
            var footL = new V3(p[J.LeftF], p[J.LeftR], p[J.LeftU]);
            if (knee > 0) footR.F -= 4 * knee;

            if (Is(Trait.Rough) && s.DeepOf(new V3(-1, 0, 0)) > 0.3f) s.Under = 14;
            // The toe stays down as the heel comes up.
            float Peel(V3 foot) => p[J.Heel] * foot.U * Clamp01((3 - foot.F) / 8);
            Leg(s, HipAt(5), footR, true, LegFar, rot, salt, Peel(footR));
            Leg(s, HipAt(-5), footL, false, LegNear, rot, salt + 1, Peel(footL));
            Trunk(s, b.Hip, b.Chest, b.Twist, rot, frame);
            Cape(s, b.Chest, b.Twist, p[J.Cape], beat, p[J.Heel], p[J.Wrap] * 0.01745f, knee * Math.Max(0, b.Chest.F - b.Hip.F + 3), b.Hip.U);
            Arm(s, right, b.HandR, true, ArmRight, rot, salt + 2, p[J.Elbow]);
            if (!bare) Arm(s, left, b.HandL, false, ArmLeft, rot, salt + 3, p[J.Elbow]);
            Pad(s, right + new V3(0, 0, 2.5f - sag * 0.4f), true, PadRight, rot);
            Pad(s, left + new V3(0, 0, 2.5f - sag * 0.4f), false, PadLeft, rot);
            Cowl(s, b.Neck, b.Twist);
            Head(s, b.Head, b.Ahead, p[J.Jaw], p[J.Glow], phase, rot);
            if (!bare) Spear(s, b.Grip, b.Dir, p[J.Glow], p[J.Trail], p[J.Flag], beat);

            PixelImage image;
            if (Is(Trait.Light))
            {
                Finish(s);
                image = Is(Trait.Rough) ? BodyFinish.Rimmed(s.Image, Ink) : s.Image.Outlined(Ink);
            }
            else image = Inked(s);
            Parted(image, s);
            if (bare) Nobody(image, s);
            if (p[J.Trail] > 0.5f && pose != MarshalPose.Gather && pose != MarshalPose.Build) Smear(image, s, b, pose);
            if (walks > 0.2f) Unravel(image, s, frame, walks);
            if (pose == MarshalPose.Tic) Climber(image, s, b, frame);
            if (p[J.Apart] > 0.01f) image = CameApart(image, s, p[J.Apart], p[J.Gone], frame, pose, p[J.Roll]);
            return image;
        }

        // Its own swarm runs for it: the arm with the spear reaches out (the first steps), goes to rats from the hand up, and what is
        // left standing are plates with nobody in them.
        public const int Empties = 6;
        const int EmptyReaches = 2;

        public static PixelImage DrawEmptied(BossView view, int step, int frame, int phase)
        {
            float reach = Math.Min(1, step / (float)EmptyReaches), gone = Clamp01((step - EmptyReaches) / (float)(Empties - EmptyReaches));
            var p = With(Level(view, MarshalPose.Idle, frame), (J.HandF, 7 * reach), (J.HandU, 3 * reach), (J.BladeF, 0.35f * reach), (J.Lean, 2 * reach));
            float beat = BeatOf(MarshalPose.Idle, frame);
            var bare = gone > 0 ? Paint(view, p, beat, MarshalPose.Idle, frame, phase, 0, out _, true) : null;
            if (gone >= 1) return bare;
            var whole = Paint(view, p, beat, MarshalPose.Idle, frame, phase, 0, out _);
            if (bare == null) return whole;
            // In clumps the size of a rat, fur where it is just going.
            var image = new PixelImage(Width, Height);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    bool had = whole.IsSet(x, y), has = bare.IsSet(x, y), same = had == has && (!had || whole[x, y].Equals(bare[x, y]));
                    float late = 0.7f * PixelNoise.Value(x / 4, y / 3, 641) + 0.3f * PixelNoise.Value(x, y, 642);
                    if (!same && late > gone) image[x, y] = late < gone + 0.22f && had ? FurAt(x * 0.5f, y * 0.5f, 0.45f, 99 + step) : whole[x, y];
                    else if (has) image[x, y] = bare[x, y];
                }
            return image;
        }

        // The dark inside its plates: in the breastplate, behind the eyes, under the helm, and where the other arm should join its plates.
        static void Nobody(PixelImage image, Sheet s)
        {
            int left = Width, right = 0, top = Height, low = 0;
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    byte part = s.Part[y * Width + x];
                    if (part == EyePart) image[x, y] = Ink;
                    if (part != BodyPart) continue;
                    (left, right, top, low) = (Math.Min(left, x), Math.Max(right, x), Math.Min(top, y), Math.Max(low, y));
                }
            int above = Height, below = 0;
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    if (s.Part[y * Width + x] == ArmRight) (above, below) = (Math.Min(above, y), Math.Max(below, y));
            for (int y = 6; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    byte part = s.Part[y * Width + x];
                    if (part == CowlPart)
                    {
                        bool under = false;
                        for (int k = 1; k <= 5 && !under; k++) under = s.Part[(y - k) * Width + x] is HeadPart or BeakPart;
                        if (under) image[x, y] = Ink;
                    }
                    else if (part == ArmRight)
                    {
                        float down = (y - above) / (float)Math.Max(1, below - above);
                        if (Math.Abs(down - 0.3f) < 0.07f || Math.Abs(down - 0.68f) < 0.06f) image[x, y] = Ink;
                    }
                }
            if (right <= left) return;
            float cx = (left + right) / 2f, cy = top + (low - top) * 0.45f, w = (right - left) * 0.36f, h = (low - top) * 0.34f;
            for (int y = top; y <= low; y++)
                for (int x = left; x <= right; x++)
                {
                    if (s.Part[y * Width + x] != BodyPart) continue;
                    float dx = (x - cx) / w, dy = (y - cy) / h, far = dx * dx + dy * dy + 0.5f * (PixelNoise.Value(x / 2, y / 2, 643) - 0.5f);
                    if (far < 1) image[x, y] = far > 0.72f && dy > 0 ? Brass[3] : far > 0.72f ? Brass[0] : Ink;
                }
        }

        // Dark lines where one part passes before another, and round the whole.
        static PixelImage Inked(Sheet s)
        {
            var image = s.Image.Copy();
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int i = y * Width + x;
                    if (s.Part[i] == 0 || s.Part[i] == EyePart) continue;
                    for (int k = 0; k < 4; k++)
                    {
                        int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), ny = y + (k == 2 ? 1 : k == 3 ? -1 : 0);
                        if (nx < 0 || ny < 0 || nx >= Width || ny >= Height) continue;
                        int o = ny * Width + nx;
                        if (s.Part[o] == 0 || s.Part[o] == s.Part[i] || s.Part[o] == EyePart) continue;
                        // The one behind takes the line.
                        if (s.Near[o] > s.Near[i] + 1.2f && s.Part[i] != SpearPart) { image[x, y] = Ink; break; }
                    }
                }
            return image.Outlined(Ink);
        }

        // A thin dark gap where an arm hangs before its side, and round the end of the beak where it lies on the breastplate.
        static void Parted(PixelImage image, Sheet s)
        {
            for (int y = 1; y < Height - 1; y++)
                for (int x = 1; x < Width - 1; x++)
                {
                    int i = y * Width + x;
                    byte part = s.Part[i];
                    if (part != BodyPart && part != CapePart) continue;
                    byte l = s.Part[i - 1], r = s.Part[i + 1], above = s.Part[i - Width], under = s.Part[i + Width];
                    bool arm = l == ArmLeft || l == ArmRight || r == ArmLeft || r == ArmRight;
                    bool beak = part == BodyPart && (l == BeakPart || r == BeakPart || above == BeakPart || under == BeakPart);
                    if (arm || beak) image[x, y] = Ink;
                }
        }

        // The spear's point leaving a pale green stripe behind it.
        static void Smear(PixelImage image, Sheet s, Frame b, MarshalPose pose)
        {
            var tip = b.HandL + b.Dir * (SpearAhead + 14);
            var from = tip - (pose == MarshalPose.Banner ? new V3(0, 0, -1) : b.Dir) * 58;
            for (int k = -1; k <= 1; k++)
                for (float t = 0.25f * Math.Abs(k); t < 1; t += 0.008f)
                {
                    var (x, y, _) = s.At(Mix(from, tip, t) + new V3(0, 0, k * 2.6f));
                    int px = (int)x, py = (int)y;
                    if (px < 0 || py < 0 || px >= Width || py >= Height || image.IsSet(px, py)) continue;
                    image[px, py] = (k == 0 ? Rot[4] : Rot[3]).WithAlpha((int)(200 * t * (k == 0 ? 1 : 0.6f)));
                }
        }

        // Walking, the hem of the cape is not cloth but rats: it frays, and they run out of it behind, over where its boots
        // have been; never over the boots.
        static void Unravel(PixelImage image, Sheet s, int frame, float walks)
        {
            const int Deep = 11;
            float behind = -s.Ahead.X;
            bool Boot(int x, int y) => s.Part[y * Width + x] is LegFar or LegNear;
            for (int x = 0; x < Width; x++)
            {
                int low = -1;
                for (int y = Height - 1; y > 0 && low < 0; y--) if (s.Part[y * Width + x] == CapePart) low = y;
                if (low < GroundRow - 30) continue;
                int gnawed = 1 + (int)(Deep * walks * (0.35f + 0.65f * PixelNoise.Value(x / 3, frame / 2, 93)));
                for (int y = low + 1; y > low - gnawed; y--)
                {
                    if (!image.Inside(x, y) || y <= low && s.Part[y * Width + x] != CapePart || Boot(x, y)) continue;
                    float u = (low - y) / (float)gnawed, n = PixelNoise.Value(x, y + frame * 3, 94);
                    if (n > 0.35f + u) image[x, y] = new Rgba(0, 0, 0, 0);
                    else image[x, y] = n < 0.06f ? new Rgba(255, 84, 48) : FurAt(x * 0.5f, y * 0.6f, 0.3f + 0.4f * n, 95 + frame);
                }
            }
            if (walks < 0.6f) return;
            for (int k = 0; k < 4; k++)
            {
                // Each from where a boot has just left the floor, and back from there.
                float run = ((frame + k * 3) % 12) / 12f, far = 9 + run * 24;
                float across = (k & 1) == 0 ? 6 : -6;
                int x = (int)(Width / 2 + behind * far + across * s.Ahead.Y), y = (int)(GroundRow + 2 - s.Ahead.Y * far * 0.5f + across * s.Ahead.X * 0.5f);
                var rat = SmallRat(frame + k, behind > 0);
                for (int ry = 0; ry < rat.Height; ry++)
                    for (int rx = 0; rx < rat.Width; rx++)
                    {
                        int px = x - rat.Width / 2 + rx, py = y - rat.Height + ry - (((frame + k) & 1) == 0 ? 1 : 0);
                        if (!rat.IsSet(rx, ry) || !image.Inside(px, py) || Boot(px, py) || s.Ahead.Y > 0 && s.Part[py * Width + px] != 0) continue;
                        image[px, py] = rat[rx, ry];
                    }
            }
        }

        // How soon each part drops as it comes apart (the helm last), and how far aside it lands.
        static (float After, float Aside) DropOf(byte part) => part switch
        {
            ArmLeft => (0.02f, 21),
            ArmRight => (0.06f, -19),
            SpearPart or FlagPart => (0.1f, 26),
            PadLeft => (0, 15),
            PadRight => (0.04f, -14),
            BodyPart => (0.16f, 3),
            LegFar => (0.26f, -6),
            LegNear => (0.22f, 7),
            CapePart => (0.14f, -4),
            CowlPart => (0.24f, 0),
            _ => (0.3f, 1),
        };

        // The body come apart: every plate falls where it was and lies there, and what was in it pours out as rats.
        static PixelImage CameApart(PixelImage whole, Sheet s, float apart, float gone, int frame, MarshalPose pose, float roll = 0)
        {
            // The middle of its helm.
            (int X, int Y) mid = (0, 0);
            int of = 0;
            for (int i = 0; i < s.Part.Length; i++) if (s.Part[i] == HeadPart) { mid = (mid.X + i % Width, mid.Y + i / Width); of++; }
            if (of > 0) mid = (mid.X / of, mid.Y / of);
            // How far it has to tip for its beak to lie along the floor.
            (float X, float Y) beak = (0, 0);
            int snout = 0;
            for (int i = 0; i < s.Part.Length; i++) if (s.Part[i] == BeakPart) { beak = (beak.X + i % Width - mid.X, beak.Y + i / Width - mid.Y); snout++; }
            float tips = snout == 0 ? 0 : (beak.X < -snout ? 3 : 0.14f) - (float)Math.Atan2(beak.Y, beak.X);
            if (tips > 3.1416f) tips -= 6.2832f;
            var image = new PixelImage(Width, Height);
            int heap = apart > 0.5f ? 1 : 0;
            Rats(image, apart, gone, frame, back: true, pose);
            bool stacks = Stacks(pose);
            if (stacks) Climbs(image, s, apart, frame);
            // The lowest first, so what falls later lies on top.
            byte[] order = { 0, CapePart, LegFar, LegNear, BodyPart, ArmRight, ArmLeft, SpearPart, FlagPart, PadRight, PadLeft, CowlPart, HeadPart, BeakPart, EyePart };
            var lowest = new int[16];
            for (int i = 0; i < s.Part.Length; i++) if (s.Part[i] > 0) lowest[s.Part[i]] = Math.Max(lowest[s.Part[i]], i / Width);
            lowest[HeadPart] = lowest[BeakPart] = lowest[EyePart] = Math.Max(lowest[HeadPart], lowest[BeakPart] - 3);
            foreach (byte part in order)
            {
                if (part == 0) continue;
                var (after, aside) = DropOf(part);
                if (stacks) after = StackOf(part, pose == MarshalPose.Enter);
                bool head = part == HeadPart || part == BeakPart || part == EyePart, ends = pose == MarshalPose.Fall, lies = ends || pose == MarshalPose.Enter || pose == MarshalPose.Asleep;
                // Its spear lies where it fell by itself.
                if (lies && (part == SpearPart || part == FlagPart)) aside = 0;
                float u = Clamp01((apart - after) / (stacks ? 0.5f : 0.6f)), fall = u * u;
                // It comes to lie flat: the higher it hung over its own foot, the more it is squashed.
                int rest = GroundRow - (part >= HeadPart && part != SpearPart && part != PadRight && part != PadLeft ? 8 : part == BodyPart ? 1 : 0) - (int)(PixelNoise.Value(part, 1, 9) * 3);
                float flat = part == HeadPart || part == BeakPart || part == EyePart || part == PadLeft || part == PadRight ? 1 : part == SpearPart ? 1 - fall * 0.35f : part == CapePart ? 1 - fall * 0.82f : 1 - fall * 0.62f;
                if (lies && part == SpearPart) flat = 1;
                int drop = (int)((rest - lowest[part]) * fall);
                // The helm comes to lie on its cheek by the plates, and goes over once along the floor before it lies still.
                if (lies && head && (fall > 0 || roll > 0))
                {
                    float rolled = 1 - (1 - roll) * (1 - roll), turn = rolled * 6.2832f + tips * fall, tc = Cos(turn), tn = Sin(turn);
                    int cx = mid.X + (int)(aside * u), cy = (int)(mid.Y + (GroundRow - 9 - mid.Y) * fall), to = (int)(rolled * 20 - 7 * fall);
                    for (int y = -24; y <= 24; y++)
                        for (int x = -24; x <= 24; x++)
                        {
                            int fx = mid.X + (int)Math.Round(x * tc + y * tn), fy = mid.Y + (int)Math.Round(y * tc - x * tn);
                            if (fx < 0 || fy < 0 || fx >= Width || fy >= Height || s.Part[fy * Width + fx] != part || !whole.IsSet(fx, fy)) continue;
                            int nx = cx + x + to, ny = cy + y - (int)(Math.Abs(Sin(rolled * 6.2832f)) * 2);
                            if (image.Inside(nx, ny)) image[nx, ny] = whole[fx, fy];
                        }
                    continue;
                }
                // The rats have run through it before it lets go.
                float eaten = ends && u < 0.5f && part != SpearPart ? 0.55f * Clamp01((apart - after + 0.12f) / 0.12f) * (1 - u * 2) : 0;
                for (int y = 0; y < Height; y++)
                    for (int x = 0; x < Width; x++)
                    {
                        int i = y * Width + x;
                        if (s.Part[i] != part || !whole.IsSet(x, y)) continue;
                        // Gnawed away from inside while the rats run out.
                        if (part == CapePart && fall > 0.3f && PixelNoise.Value(x / 2, y / 2, 91) < fall * 0.3f) continue;
                        int ny = lowest[part] + drop - (int)((lowest[part] - y) * flat), nx = x + (int)(aside * u);
                        if (image.Inside(nx, ny)) image[nx, ny] = eaten > 0 && PixelNoise.Value(x / 2, y / 2 + frame, 92) < eaten ? FurAt(x * 0.5f, y * 0.5f, 0.45f, 99 + frame) : whole[x, y];
                    }
            }
            if (gone > 0.01f) Eaten(image, gone, frame);
            Rats(image, apart, gone, frame, back: false, pose);
            return heap > 0 ? image.Outlined(Ink) : image;
        }

        // Rats pouring out from under it (or, coming together, in): on both sides, behind and before.
        static void Rats(PixelImage image, float apart, float gone, int frame, bool back, MarshalPose pose)
        {
            if (pose == MarshalPose.Asleep || pose == MarshalPose.Enter && frame < EnterRises) return;
            // On one knee, none before it: the boot it holds itself up on is seen.
            if (!back && (pose == MarshalPose.Stun || pose == MarshalPose.Broken && apart < 0.2f)) return;
            int count = (int)(Math.Min(1, apart * 4) * 10 * Math.Min(1, (1 - gone) * 2.5f));
            for (int k = back ? 0 : 1; k < count; k += 2)
            {
                float speed = 0.6f + PixelNoise.Value(k, 1, 17) * 0.6f;
                int side = PixelNoise.Value(k, 2, 17) < 0.5f ? -1 : 1;
                float far = (6 + apart * 62 * speed + gone * 34 * speed) * side;
                int y = GroundRow - 6 + (back ? -5 : 5) + (int)(PixelNoise.Value(k, 3, 17) * 5 - 2);
                bool home = Stacks(pose);
                var rat = SmallRat((frame + k) % 4, side > 0 == home);
                image.Draw(rat, Width / 2 + (int)far - rat.Width / 2, y - (((frame + k) & 1) == 0 ? 1 : 0));
            }
        }
    }
}
