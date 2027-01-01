using System.Collections.Generic;

namespace Game.Client
{
    // Kyle's body, drawn (HeroKyleArt has the poses). Every part is put down pixel by pixel with how near the eye it is,
    // so an arm before the chest, a cape behind the legs and a sword round the back sort themselves out from any side;
    // where one part passes before another the farther one is lined dark.
    static partial class HeroKyleArt
    {
        // Where the sword and the head are on a frame: pixels from under his feet, right and up as the picture faces.
        public struct Joints
        {
            public float HandX, HandY, TipX, TipY, HeadX, HeadY, SheathX, SheathY;
        }

        public static PixelImage Draw(BossView view, KylePose pose, int frame, int phase = 1) => Render(view, pose, frame, phase, out _);

        // The frame a share of the way through the pose (0 to 1).
        public static PixelImage Draw(BossView view, KylePose pose, float progress, int phase = 1) => Render(view, pose, FrameAt(pose, progress), phase, out _);

        // His black after-image, a beat behind him in the third phase: the same frame in smoke, only the edge and the
        // eyes lit.
        public static PixelImage DrawShade(BossView view, KylePose pose, int frame) => Shadowed(Render(view, pose, frame, 1, out _));

        public static Joints JointsOf(BossView view, KylePose pose, int frame)
        {
            return JointsKept(view, pose, frame);
        }

        // The way each side looks on the screen: where ahead of him goes (right, and toward the eye).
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
            public float Length => (float)System.Math.Sqrt(F * F + R * R + U * U);
        }

        static V3 Mix(V3 a, V3 b, float t) => a + (b - a) * t;

        // The elbow out and the flat of the blade shown; on his knees, the fist slid down and the sword out of it.
        static Pose Wrist(this Pose p, float elbow, float flat)
        {
            (p.Elbow, p.Flat) = (elbow, flat);
            return p;
        }

        static Pose Knelt(this Pose p, float sunk, float topple)
        {
            (p.Slip, p.Spread, p.Topple) = (sunk, sunk, topple);
            return p;
        }

        static Rgba[] Tones(params string[] hex) => System.Array.ConvertAll(hex, Rgba.Hex);

        // Dark to light.
        static readonly Rgba[] Tunic = Tones("3A0810", "7C1414", "AE2418", "D2462C");
        static readonly Rgba[] CapeOut = Tones("40090A", "7E1E10", "AC3014", "CC4C24");
        static readonly Rgba[] CapeIn = Tones("1C0408", "2E060C", "460C10", "5C1412");
        static readonly Rgba[] Cream = Tones("6A5440", "AA9270", "DCC8A0", "F6ECD0");
        static readonly Rgba[] Trousers = Tones("20272A", "3A4545", "5A6864", "7C8C84");
        static readonly Rgba[] Leather = Tones("2C100A", "5C2814", "8C4622", "B87038");
        static readonly Rgba[] Skin = Tones("7A3A26", "B46C4A", "E6A67E", "FAD0A8");
        static readonly Rgba[] Steel = Tones("606A80", "AEB8CA", "E6ECF4", "FFFFFF");
        static readonly Rgba[] Silver = Tones("10121C", "282C3C", "4C556C", "97A2BA");
        static readonly Rgba Ink = new Rgba(18, 7, 10);

        static Rgba Tone(Rgba[] ramp, float l) => ramp[l < 0.3f ? 0 : l < 0.52f ? 1 : l < 0.82f ? 2 : 3];

        // The picture being made: colour, how near the eye, and which part each pixel is of.
        sealed class Sheet
        {
            public readonly PixelImage Image = new PixelImage(Width, Height);
            public readonly float[] Near = new float[Width * Height];
            public readonly byte[] Part = new byte[Width * Height];
            readonly float _ax, _ay;
            public float ShiftX;
            // Where on its part's skin the pixel being laid lies, kept for the finishing pass (HeroKyleArt.Detail.cs).
            public readonly float[] U = new float[Width * Height], V = new float[Width * Height];
            public float Along, Across;

            public Sheet(BossView view)
            {
                (_ax, _ay) = AheadOf(view);
                for (int i = 0; i < Near.Length; i++) Near[i] = -1000;
            }

            // How far to the right, and how far toward the eye, a point stands.
            public float XOf(V3 p) => p.F * _ax - p.R * _ay;
            public float DeepOf(V3 p) => p.F * _ay + p.R * _ax;
            public (float X, float Y, float Z) At(V3 p)
            {
                float deep = DeepOf(p);
                return (Width / 2 + ShiftX + XOf(p), GroundRow - p.U + deep * 0.5f, deep + p.U * 0.5f);
            }

            public void Put(int x, int y, float z, Rgba color, byte part)
            {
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

        const byte LegFar = 1, LegNear = 2, BodyPart = 3, CapePart = 4, ArmRight = 5, ArmLeft = 6, HeadPart = 7, BladePart = 8, HiltPart = 9, SheathPart = 10;

        // A limb from a to b, round, coloured by how far along it a pixel lies and how the light falls on it.
        static void Limb(Sheet s, V3 a, V3 b, float ra, float rb, byte part, System.Func<float, float, Rgba> color, float lift = 0)
        {
            var (x0, y0, z0) = s.At(a);
            var (x1, y1, z1) = s.At(b);
            float dx = x1 - x0, dy = y1 - y0, len2 = dx * dx + dy * dy;
            float r = System.Math.Max(ra, rb) + 1;
            for (int y = (int)(System.Math.Min(y0, y1) - r); y <= System.Math.Max(y0, y1) + r; y++)
                for (int x = (int)(System.Math.Min(x0, x1) - r); x <= System.Math.Max(x0, x1) + r; x++)
                {
                    float px = x + 0.5f - x0, py = y + 0.5f - y0;
                    float t = len2 < 0.01f ? 1 : Clamp01((px * dx + py * dy) / len2);
                    float ox = px - dx * t, oy = py - dy * t, rad = ra + (rb - ra) * t;
                    float d2 = (ox * ox + oy * oy) / (rad * rad);
                    if (d2 > 1) continue;
                    float bulge = (float)System.Math.Sqrt(1 - d2);
                    float l = 0.36f + 0.34f * bulge + (-ox * 0.5f - oy * 0.62f) / rad * 0.42f;
                    (s.Along, s.Across) = (t, len2 < 0.01f ? ox / rad : (oy * dx - ox * dy) / ((float)System.Math.Sqrt(len2) * rad));
                    s.Put(x, y, z0 + (z1 - z0) * t + bulge * rad + lift, color(t, l), part);
                }
        }

        // The joint between two bones from a to c, bent toward the pole.
        static V3 Bend(V3 a, V3 c, float upper, float lower, V3 pole)
        {
            var line = c - a;
            float d = System.Math.Max(0.5f, line.Length);
            var dir = line * (1 / d);
            float along = (upper * upper - lower * lower + d * d) / (2 * d);
            if (d >= upper + lower) return a + line * (upper / (upper + lower));
            float off = (float)System.Math.Sqrt(System.Math.Max(0, upper * upper - along * along));
            float dot = pole.F * dir.F + pole.R * dir.R + pole.U * dir.U;
            var side = pole - dir * dot;
            float n = side.Length;
            return a + dir * along + (n < 0.01f ? new V3(0, 0, 0) : side * (off / n));
        }

        static void Leg(Sheet s, V3 hip, V3 foot, bool right, float kneel, byte part)
        {
            var ankle = foot + new V3(0, 0, 2.2f);
            var knee = Bend(hip, ankle, 9.4f, 8.6f, new V3(1, right ? 0.35f : -0.35f, 0.1f));
            if (Is(Trait.Stance)) knee = Mix(knee, Mix(hip, ankle, 9.4f / 18), 0.42f * (1 - Clamp01(kneel * 2)));
            if (kneel > 0) knee = Mix(knee, new V3(hip.F - 1, hip.R, 2.6f), kneel);
            Limb(s, hip, knee, 3.3f, 2.6f, part, (t, l) => Tone(Trousers, l - (t < 0.25f ? 0.15f : 0)));
            // The knee pad, over the front of the joint.
            Limb(s, Mix(hip, knee, 0.84f) + new V3(0.9f, 0, 0), Mix(knee, ankle, 0.2f) + new V3(0.9f, 0, 0), 2.3f, 2.1f, part, (t, l) => Tone(Cream, l - (t > 0.45f && t < 0.62f ? 0.3f : 0)), 0.2f);
            // The boot: a turned-down cuff, the shaft, the foot.
            Limb(s, Mix(knee, ankle, 0.28f), ankle, 2.5f, 1.9f, part, (t, l) => Tone(Leather, t < 0.28f ? l + 0.2f : t < 0.4f ? 0.1f : l - 0.12f), 0.3f);
            var toe = kneel > 0.5f ? new V3(-0.5f, 0, -1.4f) : new V3(3.4f, right ? 1.3f : -0.8f, -1.1f);
            Limb(s, ankle + new V3(-0.6f, 0, -0.8f), ankle + toe, 1.7f, 1.4f, part, (t, l) => Tone(Leather, l - 0.2f));
        }

        static void Arm(Sheet s, V3 shoulder, V3 hand, bool right, byte part, float out_ = 0)
        {
            var elbow = Bend(shoulder, hand, 7.6f, 7.6f, Mix(new V3(-0.35f, right ? 0.75f : -0.75f, -0.8f), new V3(-0.1f, right ? 1.6f : -1.6f, 0), out_));
            // The padded sleeve in rings, a band of leather at the shoulder end, then the bracer and the fist.
            Limb(s, shoulder, elbow, 3f, 2.4f, part, (t, l) => t < 0.16f ? Tone(Trousers, l) : t < 0.3f ? Tone(Leather, l) : Tone(Cream, ((int)(t * 8) & 1) == 0 && t > 0.4f ? l - 0.24f : l));
            Limb(s, elbow, hand, 2.4f, 1.9f, part, (t, l) => t < 0.3f ? Tone(Cream, l - 0.05f) : t < 0.4f || t > 0.84f ? Tone(Leather, l + 0.22f) : Tone(Leather, l - 0.05f), 0.1f);
            Limb(s, hand, hand, 1.9f, 1.9f, part, (t, l) => Tone(Skin, l + 0.05f), 0.5f);
        }

        // The trunk: rings from the tunic's hem to the neck, each an oval turned the way the chest faces; a pixel's
        // colour is by where round the body and how high it lies.
        static void Trunk(Sheet s, V3 hip, V3 chest, float twist, float spread)
        {
            for (float h = -7.5f; h <= 17; h += 0.45f)
            {
                float up = h / ShoulderHigh;
                var centre = h < 0 ? hip + new V3(0, 0, h) : Mix(hip, chest, System.Math.Min(1.1f, up));
                float a, b;
                if (h < 0) { a = 5 + -h * 0.24f; b = 3.9f + -h * (0.16f + spread * 0.03f); }
                else if (h < 3) { a = 4.9f; b = 3.8f; }
                else if (h < 12) { a = 4.9f + (h - 3) * 0.17f; b = 3.8f + (h - 3) * 0.05f; }
                else { a = 6.4f - (h - 12) * 0.75f; b = 4.2f - (h - 12) * 0.42f; }
                float turn = twist * (h < 0 ? 0.35f : 0.35f + 0.65f * Clamp01(up));
                float c = (float)System.Math.Cos(turn), n = (float)System.Math.Sin(turn);
                for (float ang = 0; ang < 6.2832f; ang += 0.06f)
                {
                    float ahead = (float)System.Math.Cos(ang) * b, side = (float)System.Math.Sin(ang) * a;
                    var off = new V3(ahead * c - side * n, ahead * n + side * c, 0);
                    if (s.DeepOf(off) < -0.6f) continue;
                    var (x, y, z) = s.At(centre + off);
                    float around = ang > 3.1416f ? ang - 6.2832f : ang;
                    float face = -s.XOf(off) / a;
                    float l = 0.52f + face * 0.3f + (h - 6) * 0.012f;
                    (s.Along, s.Across) = (around, h);
                    s.Put((int)System.Math.Floor(x), (int)System.Math.Floor(y), z, TrunkColor(around, h, l), BodyPart);
                }
            }
        }

        static Rgba TrunkColor(float around, float h, float l)
        {
            float w = System.Math.Abs(around);
            if (h < -6.6f) return Tone(Leather, l + 0.3f);
            if (h < 0)
            {
                // Leather flaps over the hips, the tunic's skirt between them with a slit down the front.
                if (w > 0.85f && w < 1.8f && h > -5) return h < -4.2f || w > 1.7f || w < 0.95f ? Leather[0] : Tone(Leather, l);
                if (w < 0.1f && h < -2) return Tunic[0];
                return Tone(Tunic, l + 0.06f - (System.Math.Abs(w - 0.5f) < 0.12f ? 0.24f : 0));
            }
            if (h < 2.6f)
            {
                if (w < 0.34f) return h > 0.6f && h < 2f && w < 0.16f ? Leather[0] : Steel[1];
                return Tone(Leather, l - 0.22f + (h > 1.9f ? 0.2f : 0));
            }
            // The neck of the tunic open on a dark lacing; a strap from his right shoulder to his left hip.
            float strap = 7.2f + around * 4.4f;
            if (h < 13 && w < 1.7f && System.Math.Abs(h - strap) < 1.1f) return Tone(Leather, h > strap + 0.4f ? l + 0.25f : l - 0.05f);
            if (h > 9 && h < 13.5f && w < 0.14f + (h - 9) * 0.05f) return h > 12 ? Skin[1] : Tunic[0];
            if (h > 13.2f) return w < 0.55f && h > 14.5f ? Skin[1] : Tone(CapeOut, l + (h > 15 ? 0.15f : -0.02f));
            return Tone(Tunic, l + (h > 4 && h < 5 ? -0.2f : 0));
        }

        // The cape: a cloth hung round the shoulders from the left collarbone about the back to the right, streaming.
        static void Cape(Sheet s, V3 chest, in Pose p0, float twist, float flow, int frame, bool torn, float tuck)
        {
            const int Across = 84, Down = 88;
            // (Wound round him as he rolls.)
            float Long = 28 - 15 * tuck;
            var grid = new V3[Across + 1, Down + 1];
            float c = (float)System.Math.Cos(twist), n = (float)System.Math.Sin(twist);
            float fly = System.Math.Max(-6, System.Math.Min(22, flow * 1.35f + 2.2f));
            for (int i = 0; i <= Across; i++)
            {
                float a = i / (float)Across * 2 - 1;
                float back = (float)System.Math.Cos(a * 1.45f), side = (float)System.Math.Sin(a * 1.45f);
                for (int j = 0; j <= Down; j++)
                {
                    float v = j / (float)Down;
                    // Over the shoulders first, then down.
                    float over = System.Math.Min(1, v / 0.16f);
                    float wide = 3.2f + 4.4f * over + 1.6f * v, deep = 2.4f + 2.4f * over + 1.2f * v;
                    float fall = v < 0.16f ? v * 14 : 2.24f + (v - 0.16f) * Long * 0.95f;
                    float ripple = (float)System.Math.Sin(a * 7.5f + frame * 0.75f + v * 2.2f) * v * 1.1f;
                    float ox = -back * deep - ripple * 0.8f, oy = side * wide;
                    if (p0.Wrap != 0)
                    {
                        // Turned, he leaves the end of it where it was.
                        float behind = p0.Wrap * v * (float)System.Math.PI / 180, bc = (float)System.Math.Cos(behind), bn = (float)System.Math.Sin(behind);
                        (ox, oy) = (ox * bc - oy * bn, ox * bn + oy * bc);
                    }
                    float stream = fly * v * v * (1.15f - 0.15f * v) * (0.8f + 0.2f * back);
                    float raise = System.Math.Abs(fly) > 1 ? fall - (float)System.Math.Sqrt(System.Math.Max(4, fall * fall - stream * stream * 0.9f)) : 0;
                    var p = new V3(ox * c - oy * n, ox * n + oy * c, 0) + chest;
                    p.F -= stream;
                    p.R += (float)System.Math.Sin(frame * 0.75f - v * 2.6f) * v * (0.4f + System.Math.Abs(fly) * 0.06f);
                    p.U += 1.4f - fall + raise;
                    // Caught up on the side whose heel is off the ground.
                    float caught = System.Math.Max(0, side * p0.Lift);
                    p.U += 6.5f * caught * v * v;
                    p.R -= 1.6f * caught * v * v * p0.Lift;
                    if (p.U < 1.2f)
                    {
                        // What is too long for where he kneels lies out round him.
                        float lies = (1.2f - p.U) * p0.Spread, far = (float)System.Math.Sqrt(ox * ox + oy * oy);
                        p.F += (ox * c - oy * n) / far * lies;
                        p.R += (ox * n + oy * c) / far * lies;
                        p.U = 1.2f;
                    }
                    grid[i, j] = p;
                }
            }
            for (int i = 0; i < Across; i++)
            {
                float a = i / (float)Across * 2 - 1;
                float hem = torn ? 0.84f + 0.16f * PixelNoise.Value(i / 6, 3, 71) : 0.985f + 0.015f * (float)System.Math.Sin(a * 9);
                if (Is(Trait.Rough)) hem = Worn(hem, i, torn);
                for (int j = 0; j < Down; j++)
                {
                    float v = j / (float)Down;
                    if (v > hem) break;
                    var (x, y, z) = s.At(grid[i, j]);
                    var (xr, yr, _) = s.At(grid[i + 1, j]);
                    var (xd, yd, _) = s.At(grid[i, j + 1]);
                    // Which face of the cloth is toward the eye.
                    bool outside = (xr - x) * (yd - y) - (yr - y) * (xd - x) > 0;
                    float fold = (float)System.Math.Sin(a * 7.5f + 1.1f + frame * 0.75f + v * 2.2f);
                    float across = s.XOf(grid[i, j] - chest) / 9;
                    float l = 0.62f + fold * (0.12f + 0.2f * v) - across * 0.16f - v * 0.06f;
                    var color = outside ? Tone(CapeOut, v < 0.12f ? l + 0.12f : v < 0.18f ? 0.35f : l) : Tone(CapeIn, l - 0.1f);
                    if (v > hem - 0.05f && outside) color = CapeOut[l > 0.5f ? 1 : 0];
                    (s.Along, s.Across) = (a, v);
                    s.Put((int)System.Math.Floor(x), (int)System.Math.Floor(y), z - 0.4f, color, CapePart);
                }
            }
        }

        // ---- The head, a picture for each side: h hair, k skin, e eyes, b brows, m the mouth, s the scar. ----

        static readonly string[][] Heads =
        {
            new[]
            {
                "....2331....",
                "..13322321..",
                ".1233222321.",
                ".1322223221.",
                "122232222211",
                "122121221211",
                "11k1kk1kk111",
                ".1bbbkkbbb1.",
                ".kWeKkkWeK..",
                ".qkkkkkkkS..",
                "..kkkkkkSq..",
                "..qkkmmkk...",
                "...qkkkq....",
            },
            new[]
            {
                "....23321...",
                "..13333221..",
                ".1323322321.",
                ".1222222231.",
                "112222322221",
                "112221222121",
                "11211k12kk1.",
                "1112kbbkkbb.",
                ".11kkWeKkWe.",
                ".1qkkkkkkkk.",
                "..qkkkkkkSk.",
                "...qkkkmmk..",
                "....qqkkk...",
            },
            new[]
            {
                "...23321....",
                ".12333221...",
                ".1333222321.",
                "112322222221",
                "112222222222",
                "11222212121.",
                "1112212kk1..",
                ".11121kbbb..",
                ".112qkkkWe..",
                ".11qqkkkkkk.",
                "..1qkkkkkk..",
                "...qkkkkm...",
                "....qqkk....",
            },
            new[]
            {
                "...233221...",
                ".1233322321.",
                ".1333222222.",
                "112322223221",
                "112222222222",
                "111222322221",
                "111222222221",
                ".11122221211",
                ".1112212qk1.",
                "..1112211kk.",
                "..11111qkk..",
                "...111qqk...",
                "....qqq.....",
            },
            new[]
            {
                "....2331....",
                "..13322221..",
                ".1332222321.",
                "112322322221",
                "112222222221",
                "111222322221",
                "111222222211",
                "11122222221.",
                ".1112212111.",
                ".q11221211q.",
                "..11112111..",
                "...111111...",
                "....qqqq....",
            },
        };

        static void Head(Sheet s, BossView view, V3 at, in Pose p, int phase)
        {
            int side = System.Math.Max(0, System.Math.Min(4, (int)view - Round(p.Turn)));
            if (Is(Trait.Face))
            {
                Face(s, side, at, p, phase);
                return;
            }
            var rows = Heads[side];
            var (cx, cy, cz) = s.At(at);
            int left = Round(cx) - 6, top = Round(cy) - 7;
            bool grit = p.Grit > 0.5f || phase >= 3;
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < 12; x++)
                {
                    char ch = rows[y][x];
                    if (ch == '.') continue;
                    float low = y > 9 ? -1.5f : 0;
                    Rgba color = ch switch
                    {
                        '1' => new Rgba(66, 28, 14),
                        '2' => new Rgba(112, 54, 24),
                        '3' => new Rgba(172, 94, 44),
                        'k' => Skin[2],
                        'q' => Skin[1],
                        'S' => Skin[1],
                        'b' => new Rgba(58, 24, 14),
                        'W' => p.Eye < -0.3f ? Skin[2] : p.Eye > 0.25f ? new Rgba(255, 250, 220) : new Rgba(246, 240, 236),
                        'e' => p.Eye < -0.3f ? Skin[0] : p.Eye > 0.25f ? new Rgba(140, 214, 255) : new Rgba(36, 40, 62),
                        'K' => p.Eye < -0.3f ? Skin[0] : Skin[3],
                        'm' => grit ? new Rgba(250, 244, 236) : Skin[0],
                        _ => Skin[3],
                    };
                    s.Put(left + x, top + y, cz + 4.5f + low, color, HeadPart);
                }
        }

        // ---- The sword and its scabbard. ----

        struct Held
        {
            public V3 Hand, Dir;
        }

        // The blade as the eye has it: from the hand, along the way it points; foreshortened, it keeps a third of itself.
        static (float X0, float Y0, float Z0, float DX, float DY, float DZ) Seen(Sheet s, in Held held, float length)
        {
            var (x0, y0, z0) = s.At(held.Hand);
            var (x1, y1, z1) = s.At(held.Hand + held.Dir * length);
            float dx = x1 - x0, dy = y1 - y0, far = (float)System.Math.Sqrt(dx * dx + dy * dy), least = length * 0.4f;
            if (far < least)
            {
                if (far < 0.5f) { dx = 0; dy = 1; far = 1; }
                dx *= least / far;
                dy *= least / far;
            }
            return (x0, y0, z0, dx, dy, z1 - z0);
        }

        static void Stick(Sheet s, float x0, float y0, float z0, float dx, float dy, float dz, float from, float to, float wide, byte part, System.Func<float, float, Rgba> color, float point = 0, float underX = 0)
        {
            float len = (float)System.Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.01f) return;
            float ux = dx / len, uy = dy / len, a = from * len, b = to * len, r = wide + 2;
            float xa = x0 + ux * a, ya = y0 + uy * a, xb = x0 + ux * b, yb = y0 + uy * b;
            for (int y = (int)(System.Math.Min(ya, yb) - r); y <= System.Math.Max(ya, yb) + r; y++)
                for (int x = (int)(System.Math.Min(xa, xb) - r); x <= System.Math.Max(xa, xb) + r; x++)
                {
                    float px = x + 0.5f - x0, py = y + 0.5f - y0, along = px * ux + py * uy, off = -px * uy + py * ux;
                    if (along < a || along > b) continue;
                    float w = point > 0 ? System.Math.Min(wide, (b - along) / (point * len) * wide + 0.35f) : wide;
                    if (System.Math.Abs(off) > w) continue;
                    float t = along / len;
                    (s.Along, s.Across) = (t, off / System.Math.Max(0.5f, wide));
                    s.Put(x, y, z0 + dz * t + underX, color(t, off / System.Math.Max(0.5f, wide)), part);
                }
        }

        static float BladeWide(KyleTint tint, float glow) => glow < 0.5f ? 1.55f : tint == KyleTint.Knight ? 2.6f : tint == KyleTint.Titan ? 2.1f : 1.55f;

        static void Sword(Sheet s, in Held held, KyleTint tint, float glow, int frame, bool sheathed, float flat = 0)
        {
            var (x0, y0, z0, dx, dy, dz) = Seen(s, held, SwordLength);
            // The grip goes back past the hand to the pommel.
            Stick(s, x0, y0, z0, dx, dy, dz, -0.17f, 0.07f, 0.95f, HiltPart, (t, o) => t < -0.12f ? Steel[1] : Leather[((int)((t + 1) * 40) & 1) == 0 ? 1 : 2], underX: 0.8f);
            float len = (float)System.Math.Sqrt(dx * dx + dy * dy), gx = -dy / len, gy = dx / len;
            for (float g = -3.4f; g <= 3.4f; g += 0.5f)
                for (int k = 0; k < 2; k++)
                {
                    float px = x0 + dx * 0.085f + gx * g + dx / len * k * 0.8f, py = y0 + dy * 0.085f + gy * g + dy / len * k * 0.8f;
                    s.Put((int)System.Math.Floor(px), (int)System.Math.Floor(py), z0 + dz * 0.085f + 0.9f, System.Math.Abs(g) > 2.6f ? Leather[3] : k == 0 ? Leather[2] : Leather[1], HiltPart);
                }
            if (sheathed) return;
            float wide = BladeWide(tint, glow) + 0.9f * flat;
            var bright = Bright(tint);
            var plain = Plain(tint);
            var deep = Deep(tint);
            float floor = held.Dir.U < -0.6f ? (held.Hand.U - 0.4f) / (-held.Dir.U * SwordLength) : 1;
            Stick(s, x0, y0, z0, dx, dy, dz, 0.11f, System.Math.Min(1, floor), wide, BladePart, (t, o) =>
            {
                var steel = o < -0.35f ? Steel[3] : o < 0.3f ? Steel[1] : Steel[2];
                if (glow <= 0.05f) return steel;
                if (tint == KyleTint.Knight || tint == KyleTint.Black)
                    return glow < 0.5f ? steel.Mix(deep, 0.5f) : o < -0.45f ? bright : o > 0.5f ? deep.Scale(0.7f) : plain.Mix(deep, 0.5f);
                var lit = o < -0.35f ? Rgba.White : o < 0.3f ? bright : plain.Mix(bright, 0.4f);
                if (tint == KyleTint.Titan && PixelNoise.Value((int)(t * 13), o > 0 ? 1 : 0, 9) > 0.62f) lit = deep;
                if (tint != KyleTint.Dawn && t > 0.7f) lit = lit.Mix(plain, (t - 0.7f) * 2);
                return steel.Mix(lit, Clamp01(glow));
            }, floor < 1 ? 0 : 0.22f, 0.3f);
        }

        static void Scabbard(Sheet s, V3 mouth, V3 dir)
        {
            var held = new Held { Hand = mouth, Dir = dir };
            var (x0, y0, z0, dx, dy, dz) = Seen(s, held, ScabbardLength);
            Stick(s, x0, y0, z0, dx, dy, dz, 0, 1, 1.6f, SheathPart, (t, o) =>
                t < 0.08f || t > 0.9f || (t > 0.3f && t < 0.36f) || (t > 0.6f && t < 0.66f) ? (o < 0 ? Silver[3] : Silver[2]) : o < -0.3f ? Silver[2] : o < 0.4f ? Silver[1] : Silver[0], 0.06f, 0.2f);
        }

        // ---- All of him. ----

        struct Rig
        {
            public V3 Hip, Chest, Right, Left, Hand, OffHand, Head, Mouth, SheathDir;
            public Held Sword;
            public float Twist;
            public bool Sheathed;
        }

        static Rig RigOf(in Pose p)
        {
            var rig = new Rig { Twist = p.Twist * (float)System.Math.PI / 180, Sheathed = p.Sheath > 0.5f };
            rig.Hip = new V3(0, p.Hips, HipHigh - p.Drop + p.Rise);
            float stoop = System.Math.Abs(p.Lean) * 0.12f;
            // Drawn up: the back round, the shoulders over the knees.
            rig.Chest = rig.Hip + new V3(p.Lean + 5 * p.Tuck, p.Side, ShoulderHigh - stoop - 6 * p.Tuck);
            float c = (float)System.Math.Cos(rig.Twist), n = (float)System.Math.Sin(rig.Twist);
            var across = new V3(-n * ShoulderWide, c * ShoulderWide, -1.6f);
            rig.Right = rig.Chest + across;
            rig.Left = rig.Chest + new V3(-across.F, -across.R, across.U);
            float sc = (float)System.Math.Cos(p.Spin * System.Math.PI / 180), sn = (float)System.Math.Sin(p.Spin * System.Math.PI / 180);
            var reach = new V3(p.HandF * sc - p.HandR * sn, p.HandF * sn + p.HandR * sc, p.HandU);
            if (reach.Length > 15) reach *= 15 / reach.Length;
            rig.Hand = rig.Right + reach;
            var dir = new V3(p.BladeF * sc - p.BladeR * sn, p.BladeF * sn + p.BladeR * sc, p.BladeU);
            rig.Sword = new Held { Hand = rig.Hand, Dir = dir * (1 / System.Math.Max(0.01f, dir.Length)) };
            // The fist slid down the grip to the guard; and the sword over on its point, out of the hand, which comes to rest on
            // the knee it has before it.
            if (p.Slip > 0) rig.Sword.Hand -= rig.Sword.Dir * (4 * p.Slip);
            if (p.Topple > 0 && rig.Sword.Dir.U < -0.3f)
            {
                float stood = (rig.Sword.Hand.U - 1) / -rig.Sword.Dir.U, over = (float)(System.Math.Pow(p.Topple, 1.5) * System.Math.PI / 2);
                var point = rig.Sword.Hand + rig.Sword.Dir * stood;
                float up = (float)System.Math.Cos(over), down = (float)System.Math.Sin(over), from = stood + (SwordLength - stood) * p.Topple;
                rig.Sword.Dir = new V3(0.6f * down, -0.8f * down, -up);
                rig.Sword.Hand = point - rig.Sword.Dir * from;
                rig.Hand = Mix(rig.Hand, new V3(p.RightF + 1.5f, p.RightR + 0.5f, 11.5f), Clamp01(p.Topple * 1.4f));
            }
            // The scabbard at the left hip, its mouth ahead; round the sword when it is home; held out level at the end.
            rig.Mouth = rig.Hip + new V3(3.5f, -5.2f, 2);
            rig.SheathDir = Mix(new V3(-0.86f, -0.2f, -0.46f), new V3(-0.25f, -0.95f, 0.05f), p.Tuck);
            if (rig.Sheathed)
            {
                rig.SheathDir = rig.Sword.Dir * -1;
                rig.Sword.Dir = rig.SheathDir;
                rig.Mouth = rig.Hand + rig.SheathDir * 2.6f;
            }
            var grip = rig.Hand - rig.Sword.Dir * 3.4f;
            var rest = rig.Mouth + rig.SheathDir * 2;
            if (p.Lend > 0)
            {
                rig.Mouth = Mix(rig.Mouth, rig.Left + new V3(11, -5, -6), p.Lend);
                rig.SheathDir = Mix(rig.SheathDir, new V3(0.5f, 0.85f, 0.14f), p.Lend);
                rest = Mix(rest, rig.Left + new V3(11.2f, 3, -5.6f), p.Lend);
            }
            rig.OffHand = Mix(rest, grip, Clamp01(p.Off));
            var span = rig.OffHand - rig.Left;
            if (span.Length > 15.4f) rig.OffHand = rig.Left + span * (15.4f / span.Length);
            if (p.Free > 0) rig.OffHand = Mix(rig.OffHand, rig.Left + new V3(1.5f + 7 * p.Swing, -1.2f, -12 + 2 * System.Math.Abs(p.Swing)), p.Free);
            rig.Head = rig.Chest + new V3(1 + p.Lean * 0.12f + p.Bow * 0.7f, p.Side * 0.2f, 7.8f - System.Math.Max(0, p.Bow) * 0.75f) + new V3(1.5f, 0, -4.5f) * p.Tuck;
            return rig;
        }

        static PixelImage Render(BossView view, KylePose pose, int frame, int phase, out Joints joints) => Render(view, PoseOf(pose, frame), pose, TintOf(pose), frame, phase, out joints);

        // A pose of his drawn. pose and frame: whose it is, for what the blade has just passed through (its smear).
        static PixelImage Render(BossView view, in Pose p, KylePose pose, KyleTint tint, int frame, int phase, out Joints joints)
        {
            var rig = RigOf(p);
            var s = new Sheet(view) { ShiftX = p.Shake > 0.3f ? ((frame & 1) == 0 ? 1 : -1) * (p.Shake > 0.8f ? 1.5f : 0.6f) : 0 };

            float spread = System.Math.Abs(p.RightF - p.LeftF) * 0.5f;
            Leg(s, rig.Hip + new V3(0, 2.5f, -1), new V3(p.RightF, p.RightR, p.RightU), true, 0, LegNear);
            Leg(s, rig.Hip + new V3(0, -2.5f, -1), new V3(p.LeftF, p.LeftR, p.LeftU), false, p.Knee, LegFar);
            Trunk(s, rig.Hip, rig.Chest, rig.Twist, spread);
            Cape(s, rig.Chest, p, rig.Twist, p.Cape, frame, phase >= 3, p.Tuck);
            Arm(s, rig.Right, rig.Hand, true, ArmRight, p.Elbow);
            Arm(s, rig.Left, rig.OffHand, false, ArmLeft);
            Head(s, view, rig.Head, p, phase);
            Scabbard(s, rig.Mouth, rig.SheathDir);
            Sword(s, rig.Sword, tint, p.Glow, frame, rig.Sheathed, p.Flat);

            if (Is(Trait.Light)) Finish(s);
            else Seams(s);
            var whole = p.Over > 1 ? Turned(s.Image, p.Over) : s.Image;
            var image = Is(Trait.Rough) ? BodyFinish.Rimmed(whole, Ink) : whole.Outlined(Ink);
            if (p.Glow > 0.3f && !rig.Sheathed) Lit(image, s, tint, p.Glow);
            if (p.Trail > 0.05f) Smear(image, s, view, pose, frame, p, tint);
            if (p.Pulse > 0.05f) Halo(image, tint == KyleTint.Knight ? Bright(tint) : Plain(tint), 3, p.Pulse);
            float smoke = System.Math.Max(p.Smoke, phase >= 3 ? 0.35f : 0);
            if (smoke > 0.05f) Smoke(image, s, rig, p, smoke, frame);
            if (p.Fade > 0) Thin(image, p.Fade);

            joints = PlacesOf(s, rig);
            return image;
        }

        // The dark line where one part passes before another.
        static void Seams(Sheet s)
        {
            var dark = new List<int>();
            for (int y = 1; y < Height - 1; y++)
                for (int x = 1; x < Width - 1; x++)
                {
                    int i = y * Width + x;
                    if (s.Part[i] == 0 || s.Part[i] == BladePart || s.Part[i] == HeadPart) continue;
                    foreach (int j in new[] { i - 1, i + 1, i - Width, i + Width })
                        if (s.Part[j] != 0 && s.Part[j] != s.Part[i] && s.Near[j] > s.Near[i] + 1.2f)
                        {
                            dark.Add(i);
                            break;
                        }
                }
            foreach (int i in dark) s.Image[i % Width, i / Width] = s.Image[i % Width, i / Width].Scale(0.38f).Mix(Ink, 0.4f);
        }

        // The light round a lit blade: laid only outside him and faintly over him.
        static void Lit(PixelImage image, Sheet s, KyleTint tint, float glow)
        {
            var plain = Plain(tint);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    if (s.Part[y * Width + x] == BladePart) continue;
                    float best = 0;
                    for (int oy = -3; oy <= 3; oy++)
                        for (int ox = -3; ox <= 3; ox++)
                        {
                            int nx = x + ox, ny = y + oy;
                            if (nx < 0 || ny < 0 || nx >= Width || ny >= Height || s.Part[ny * Width + nx] != BladePart) continue;
                            best = System.Math.Max(best, 1 - (float)System.Math.Sqrt(ox * ox + oy * oy) / 3.6f);
                        }
                    if (best > 0) image.Blend(x, y, plain.WithAlpha((int)(best * glow * (image.IsSet(x, y) ? 90 : 150))));
                }
        }

        // The arc the blade has just cut: every place it was between the frame before and this one, brighter the later
        // and the nearer the point; behind him where it went behind.
        static void Smear(PixelImage image, Sheet s, BossView view, KylePose pose, int frame, in Pose now, KyleTint tint)
        {
            if (frame <= 0) return;
            // Two frames back while the blow runs, one after it has landed.
            int back = Swinging(pose, frame) && frame > 1 && Swinging(pose, frame - 1) && now.Trail > 0.5f ? 2 : 1;
            var bright = Bright(tint);
            var plain = Plain(tint);
            var arc = new float[Width * Height];
            const int Steps = 44;
            for (int b = back; b >= 1; b--)
            {
                var from = PoseOf(pose, frame - b);
                var to = b == 1 ? now : PoseOf(pose, frame - b + 1);
                for (int k = 0; k <= Steps; k++)
                {
                    float u = (back - b + k / (float)Steps) / back;
                    var rig = RigOf(Lerp(from, to, k / (float)Steps));
                    if (rig.Sheathed) continue;
                    for (float t = 6; t <= SwordLength + 1; t += 0.45f)
                    {
                        var (px, py, pz) = s.At(rig.Sword.Hand + rig.Sword.Dir * t);
                        int x = (int)System.Math.Floor(px), y = (int)System.Math.Floor(py);
                        if (x < 0 || y < 0 || x >= Width || y >= Height) continue;
                        int i = y * Width + x;
                        if (s.Part[i] != 0 && s.Near[i] > pz) continue;
                        arc[i] = System.Math.Max(arc[i], u * (0.3f + 0.7f * t / SwordLength));
                    }
                }
            }
            // Pin-holes the turning blade left between its places.
            var whole = (float[])arc.Clone();
            for (int y = 1; y < Height - 1; y++)
                for (int x = 1; x < Width - 1; x++)
                {
                    int i = y * Width + x;
                    if (arc[i] > 0 || s.Part[i] != 0) continue;
                    float across = arc[i - 1] > 0 && arc[i + 1] > 0 ? (arc[i - 1] + arc[i + 1]) / 2 : 0, down = arc[i - Width] > 0 && arc[i + Width] > 0 ? (arc[i - Width] + arc[i + Width]) / 2 : 0;
                    whole[i] = System.Math.Max(across, down);
                }
            arc = whole;
            for (int i = 0; i < arc.Length; i++)
            {
                if (arc[i] < 0.12f || s.Part[i] == BladePart) continue;
                float a = arc[i] * now.Trail;
                var color = a > 0.72f ? Rgba.White.Mix(bright, 0.4f) : a > 0.45f ? bright : plain;
                if (tint == KyleTint.Black || tint == KyleTint.Knight) color = a > 0.75f ? bright : a > 0.5f ? plain : Deep(tint);
                image.Blend(i % Width, i / Width, color.WithAlpha((int)(Clamp01(a * 1.25f) * 235)));
            }
        }

        static void Halo(PixelImage image, Rgba color, int reach, float strength)
        {
            var solid = new bool[Width, Height];
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++) solid[x, y] = image[x, y].A > 200;
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    if (solid[x, y]) continue;
                    float best = 99;
                    for (int oy = -reach; oy <= reach; oy++)
                        for (int ox = -reach; ox <= reach; ox++)
                            if (x + ox >= 0 && y + oy >= 0 && x + ox < Width && y + oy < Height && solid[x + ox, y + oy]) best = System.Math.Min(best, ox * ox + oy * oy);
                    if (best > reach * reach) continue;
                    image.Blend(x, y, color.WithAlpha((int)(strength * 130 * (1 - ((float)System.Math.Sqrt(best) - 1) / reach))));
                }
        }

        // Black smoke with a dull red heart: off the blade when it is raised for the last day, a thread of it from the
        // scabbard all through the third phase.
        static void Smoke(PixelImage image, Sheet s, in Rig rig, in Pose p, float strength, int frame)
        {
            bool blade = p.Smoke > 0.3f;
            int puffs = blade ? 26 : 8;
            for (int k = 0; k < puffs; k++)
            {
                float born = PixelNoise.Value(k, 1, 31), age = (born + frame * 0.11f) % 1f;
                bool sheath = !blade || k % 4 == 0;
                var at = sheath ? rig.Mouth + rig.SheathDir * (PixelNoise.Value(k, 2, 31) * 8) : rig.Hand + rig.Sword.Dir * (4 + PixelNoise.Value(k, 2, 31) * (SwordLength - 4));
                var (x, y, _) = s.At(at);
                float sway = (float)System.Math.Sin(age * 5 + k * 1.7f) * 2.4f;
                float r = (1.1f + age * 2.6f) * (sheath ? 0.75f : 1);
                x += sway - age * 3 * (p.Cape > 4 ? 1 : 0);
                y -= age * 15;
                float alpha = strength * (1 - age) * 1.5f;
                for (int oy = -4; oy <= 4; oy++)
                    for (int ox = -4; ox <= 4; ox++)
                    {
                        float d = (float)System.Math.Sqrt(ox * ox + oy * oy);
                        int px = Round(x) + ox, py = Round(y) + oy;
                        if (d > r || px < 0 || py < 0 || px >= Width || py >= Height) continue;
                        image.Blend(px, py, (d < r * 0.4f && age < 0.35f ? new Rgba(96, 22, 34) : new Rgba(22, 12, 24)).WithAlpha((int)(Clamp01(alpha) * 205)));
                    }
            }
        }

        static void Thin(PixelImage image, float fade)
        {
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    var c = image[x, y];
                    if (c.A > 0) image[x, y] = c.WithAlpha((int)(c.A * (1 - fade)));
                }
        }

        static PixelImage Shadowed(PixelImage image)
        {
            var made = new PixelImage(Width, Height);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    var c = image[x, y];
                    if (c.A == 0) continue;
                    bool edge = !(image.IsSet(x - 1, y) && image.IsSet(x + 1, y) && image.IsSet(x, y - 1) && image.IsSet(x, y + 1));
                    float l = (c.R * 0.3f + c.G * 0.59f + c.B * 0.11f) / 255f;
                    var dark = new Rgba(20, 10, 22).Mix(new Rgba(92, 46, 74), l * 0.8f);
                    if (l > 0.93f) dark = new Rgba(214, 84, 92);
                    // A thin red border, brighter about his head and the sword than lower down.
                    if (edge) dark = new Rgba(232, 74, 76).Mix(new Rgba(112, 30, 48), Clamp01((y - (GroundRow - 34)) / 14f));
                    // Smoke eats the lower half of him.
                    float low = Clamp01((y - (GroundRow - 24)) / 26f);
                    int alpha = (int)(c.A * (0.86f - 0.5f * low * PixelNoise.Value(x / 2, y / 2, 5)));
                    made[x, y] = dark.WithAlpha(alpha);
                }
            return made;
        }
    }
}
