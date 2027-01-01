using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The apostle's body, drawn (FallenApostleArt has the poses): every part put down pixel by pixel with how near the
    // eye it is, so a wing before the robe and a sword round the back sort themselves out from any side.
    static partial class FallenApostleArt
    {
        // Where the sword, the head and the wings' tips are on a frame: pixels from under the feet, right and up as the
        // picture faces.
        public struct Joints
        {
            public float HandX, HandY, TipX, TipY, HeadX, HeadY, WingRightX, WingRightY, WingLeftX, WingLeftY;
        }

        public static PixelImage Draw(BossView view, ApostlePose pose, int frame) => Render(view, pose, frame, out _);
        public static PixelImage Draw(BossView view, ApostlePose pose, int frame, out Joints joints) => Render(view, pose, frame, out joints);

        public static Joints JointsOf(BossView view, ApostlePose pose, int frame)
        {
            Render(view, pose, frame, out var joints);
            return joints;
        }

        // The way each side looks on the screen: where ahead goes (right, and toward the eye).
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
            public V3 Unit { get { float n = Length; return n < 0.001f ? new V3(1, 0, 0) : this * (1 / n); } }
        }

        static V3 Mix(V3 a, V3 b, float t) => a + (b - a) * t;
        static Rgba[] Tones(params string[] hex) => Array.ConvertAll(hex, Rgba.Hex);

        // Dark to light.
        static readonly Rgba[] Robe = Tones("4A4A92", "9494CC", "D2D2F0", "FFFFFF");
        static readonly Rgba[] Skin = Tones("8C7CA8", "C4B2CE", "EEDDE4", "FFF4F0");
        static readonly Rgba[] Hair = Tones("5C5CA4", "A6A6D8", "E2E2F8", "FFFFFF");
        static readonly Rgba[] Grip = Tones("0E0E38", "20205C", "3C3C8C", "7474C0");
        static readonly Rgba[] Steel = Tones("5C5C94", "A8A8D0", "E8E8FA", "FFFFFF");
        static readonly Rgba[] Feather = Tones("08070E", "14121D", "24212F", "3A3548");
        static readonly Rgba FeatherEdge = new Rgba(116, 100, 168);
        static readonly Rgba FeatherRim = new Rgba(74, 64, 112);
        static readonly Rgba Ink = new Rgba(16, 14, 52);
        static readonly Rgba WingInk = new Rgba(48, 41, 74);

        static Rgba Tone(Rgba[] ramp, float l) => ramp[l < 0.26f ? 0 : l < 0.46f ? 1 : l < 0.66f ? 2 : 3];

        sealed class Sheet
        {
            public readonly PixelImage Image = new PixelImage(Width, Height);
            public readonly float[] Near = new float[Width * Height];
            public readonly byte[] Part = new byte[Width * Height];
            readonly float _ax, _ay;
            public float ShiftX;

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

            public void Put(int x, int y, float z, Rgba color, byte part)
            {
                if (x < 0 || y < 0 || x >= Width || y >= Height) return;
                int i = y * Width + x;
                if (z <= Near[i]) return;
                Near[i] = z;
                Part[i] = part;
                Image[x, y] = color;
            }
        }

        const byte LegPart = 1, BodyPart = 2, ArmRight = 3, ArmLeft = 4, HeadPart = 5, BladePart = 6, HiltPart = 7, WingRight = 8, WingLeft = 9;

        static void Limb(Sheet s, V3 a, V3 b, float ra, float rb, byte part, Func<float, float, Rgba> color, float lift = 0)
        {
            var (x0, y0, z0) = s.At(a);
            var (x1, y1, z1) = s.At(b);
            float dx = x1 - x0, dy = y1 - y0, len2 = dx * dx + dy * dy, r = Math.Max(ra, rb) + 1;
            for (int y = (int)(Math.Min(y0, y1) - r); y <= Math.Max(y0, y1) + r; y++)
                for (int x = (int)(Math.Min(x0, x1) - r); x <= Math.Max(x0, x1) + r; x++)
                {
                    float px = x + 0.5f - x0, py = y + 0.5f - y0;
                    float t = len2 < 0.01f ? 1 : Clamp01((px * dx + py * dy) / len2);
                    float ox = px - dx * t, oy = py - dy * t, rad = ra + (rb - ra) * t;
                    float d2 = (ox * ox + oy * oy) / (rad * rad);
                    if (d2 > 1) continue;
                    float bulge = (float)Math.Sqrt(1 - d2);
                    float l = 0.5f + 0.3f * bulge + (-ox * 0.5f - oy * 0.5f) / rad * 0.4f;
                    s.Put(x, y, z0 + (z1 - z0) * t + bulge * rad + lift, color(t, l), part);
                }
        }

        static V3 Bend(V3 a, V3 c, float upper, float lower, V3 pole)
        {
            var line = c - a;
            float d = Math.Max(0.5f, line.Length);
            var dir = line * (1 / d);
            if (d >= upper + lower) return a + line * (upper / (upper + lower));
            float along = (upper * upper - lower * lower + d * d) / (2 * d);
            float off = (float)Math.Sqrt(Math.Max(0, upper * upper - along * along));
            var side = pole - dir * (pole.F * dir.F + pole.R * dir.R + pole.U * dir.U);
            float n = side.Length;
            return a + dir * along + (n < 0.01f ? new V3(0, 0, 0) : side * (off / n));
        }

        // Bare feet and shins, seen only where the robe opens.
        static void Leg(Sheet s, V3 hip, V3 foot, bool right, float kneel)
        {
            var ankle = foot + new V3(0, 0, 1.8f);
            var knee = Bend(hip, ankle, 10f, 9.4f, new V3(1, right ? 0.3f : -0.3f, 0.1f));
            if (kneel > 0) knee = Mix(knee, new V3(hip.F + 2, hip.R, 2.4f), kneel);
            Limb(s, knee, ankle, 2f, 1.5f, LegPart, (t, l) => Tone(Skin, l - 0.14f));
            var toe = kneel > 0.5f ? new V3(-0.6f, 0, -1.2f) : new V3(3.1f, right ? 0.9f : -0.7f, -1f);
            Limb(s, ankle + new V3(-0.4f, 0, -0.7f), ankle + toe, 1.5f, 1.35f, LegPart, (t, l) => Tone(Skin, l + 0.02f));
        }

        // The robe: rings from the hem to the neck; it hangs from the hips to about the feet and streams behind.
        static void Gown(Sheet s, in Rig rig, in Pose p, float stirs)
        {
            float back = Math.Max(-4, Math.Min(10, p.Flow)), stride = Math.Abs(p.RightF - p.LeftF) * 0.5f, apart = Math.Abs(p.RightR - p.LeftR) * 0.5f;
            var hem = new V3((p.RightF + p.LeftF) * 0.5f - back * 0.7f, (p.RightR + p.LeftR) * 0.5f, Math.Min(p.RightU, p.LeftU) + 2.1f + Math.Abs(back) * 0.22f);
            hem.U = Math.Min(hem.U, rig.Hip.U - 5);
            const float Skirt = 40, All = 72;
            for (float k = 0; k <= All; k += 0.7f)
            {
                bool skirt = k < Skirt;
                float v = skirt ? k / Skirt : (k - Skirt) / (All - Skirt);
                V3 centre;
                float a, b, turn;
                if (skirt)
                {
                    centre = Mix(hem, rig.Hip, v);
                    centre.F += back * 0.28f * (float)Math.Sin(v * 3.14f);
                    float open = 1 - v;
                    a = 4.9f + 1.5f * open + Math.Max(0, apart - 3) * open * 0.7f;
                    b = 3.8f + 1.2f * open + Math.Max(0, stride - 1.5f) * open * 0.85f;
                    turn = rig.Twist * 0.4f * v;
                }
                else
                {
                    centre = Mix(rig.Hip, rig.Chest, v * 1.16f);
                    a = v < 0.75f ? 4.7f + v * 2 : 6.2f - (v - 0.75f) * 15;
                    b = v < 0.75f ? 3.7f + v * 0.8f : 4.3f - (v - 0.75f) * 7;
                    turn = rig.Twist * (0.4f + 0.6f * v);
                }
                float c = (float)Math.Cos(turn), n = (float)Math.Sin(turn);
                for (float ang = -3.1416f; ang < 3.1416f; ang += 0.05f)
                {
                    float ripple = skirt ? (float)Math.Sin(ang * 5 + stirs + v * 2) * (1 - v) * (0.25f + Math.Abs(back) * 0.09f) : 0;
                    float ahead = (float)Math.Cos(ang) * (b + ripple), side = (float)Math.Sin(ang) * (a + ripple);
                    var off = new V3(ahead * c - side * n, ahead * n + side * c, 0);
                    if (s.DeepOf(off) < -0.6f) continue;
                    var (x, y, z) = s.At(centre + off);
                    float across = s.XOf(off) / a, w = Math.Abs(ang);
                    float l = 0.86f - Math.Max(0, across + 0.15f) * 0.58f - Math.Max(0, w - 1.7f) * 0.18f;
                    // The folds: long creases down the front, the back and the hips.
                    float crease = Math.Abs((float)Math.Sin(ang * 2.5f + 0.3f + (skirt ? (1 - v) * 0.12f : 0)));
                    var color = Tone(Robe, l);
                    if (crease < 0.1f && (skirt ? v < 0.94f : v < 0.55f)) color = Robe[l > 0.6f ? 1 : 0];
                    else if (crease < 0.3f && skirt && v < 0.6f) color = Tone(Robe, l - 0.2f);
                    if (skirt && k < 1.5f) color = Robe[l > 0.55f ? 1 : 0];
                    if (!skirt && v < 0.1f) color = Tone(Robe, l - 0.22f);
                    if (!skirt && v > 0.93f) color = w < 0.9f ? Skin[1] : Robe[1];
                    s.Put((int)Math.Floor(x), (int)Math.Floor(y), z, color, BodyPart);
                }
            }
        }

        // A long sleeve that opens to a bell at the wrist, and the hand.
        static void Arm(Sheet s, V3 shoulder, V3 hand, bool right, byte part)
        {
            var elbow = Bend(shoulder, hand, 7.8f, 7.8f, new V3(-0.35f, right ? 0.8f : -0.8f, -0.7f));
            Limb(s, shoulder, elbow, 2.9f, 2.8f, part, (t, l) => Tone(Robe, l + 0.04f - (t > 0.6f && t < 0.7f ? 0.24f : 0)));
            var cuff = Mix(elbow, hand, 0.8f);
            Limb(s, elbow, cuff + new V3(0, 0, -0.8f), 2.7f, 3.6f, part, (t, l) => t > 0.96f ? Robe[l > 0.5f ? 1 : 0] : Tone(Robe, l + 0.02f - (t > 0.8f ? 0.18f : 0)), 0.1f);
            Limb(s, hand, hand, 1.6f, 1.6f, part, (t, l) => Tone(Skin, l + 0.05f), 1.6f);
        }

        // ---- The wings: an arm of two bones, long feathers off it and two rows of short ones over them. ----

        struct WingBones
        {
            public V3 Root, Wrist, Tip, Out, OutHand, Up;
        }

        static WingBones BonesOf(Rig rig, Wing w, bool right)
        {
            float side = right ? 1 : -1;
            V3 Way(float yaw)
            {
                double a = yaw * Math.PI / 180 + (right ? -rig.Twist : rig.Twist) * 0.6f;
                return new V3(-(float)Math.Sin(a), side * (float)Math.Cos(a), 0);
            }
            var up = new V3(w.Flat, 0, 1 - w.Flat).Unit;
            var bones = new WingBones { Out = Way(w.Yaw), OutHand = Way(w.Yaw - w.Curl), Up = up, Root = rig.Chest + rig.Turned(new V3(-2.6f, side * 2f, -1f)) };
            bones.Wrist = bones.Root + InPlane(bones.Out, up, w.Lift) * 17f;
            bones.Tip = bones.Wrist + InPlane(bones.OutHand, up, w.Hand) * 13f;
            return bones;
        }

        static V3 InPlane(V3 across, V3 up, float degrees)
        {
            double a = degrees * Math.PI / 180;
            return across * (float)Math.Cos(a) + up * (float)Math.Sin(a);
        }

        static void WingOf(Sheet s, Rig rig, Wing w, bool right, float stirs, float white)
        {
            var b = BonesOf(rig, w, right);
            byte part = right ? WingRight : WingLeft;
            // Which face of it is toward the eye: the feathers' pale edges are on the inner (front) one.
            float front = s.DeepOf(new V3(b.OutHand.R * (right ? 1 : -1), -b.OutHand.F * (right ? 1 : -1), 0));
            bool inner = front > 0.05f;
            var edge = FeatherEdge.Mix(Rgba.White, white * 0.8f);
            void Row(int count, float from, float shortest, float longest, float half, float near, int row)
            {
                for (int k = 0; k < count; k++)
                {
                    float at = from + (1 - from) * k / (count - 1);
                    var root = at < 0.5f ? Mix(b.Root, b.Wrist, at * 2) : Mix(b.Wrist, b.Tip, at * 2 - 1);
                    var across = Mix(b.Out, b.OutHand, Clamp01(at * 2 - 0.5f)).Unit;
                    float shape = at * at * (3 - 2 * at);
                    float turn = w.Trail + (w.Fan - w.Trail) * (float)Math.Pow(at, 1.35f) + (float)Math.Sin(stirs + k * 0.9f) * 1.2f;
                    float length = (shortest + (longest - shortest) * shape) * w.Long * (0.95f + 0.1f * PixelNoise.Value(k, row, 17));
                    Quill(s, root, root + InPlane(across, b.Up, turn) * length, half, near + k * 0.04f, part, row, inner, edge, k, white);
                }
            }
            Row(14, 0.06f, 14, 39, 2.15f, 0, 0);
            Row(11, 0.1f, 9, 20, 2f, 0.9f, 1);
            Row(9, 0.14f, 5, 11, 1.9f, 1.8f, 2);
            Func<float, float, Rgba> bone = (t, l) => Tone(Feather, l * 0.62f + 0.24f);
            Limb(s, b.Root, b.Wrist, 2.2f, 2.7f, part, bone, 1.6f);
            Limb(s, b.Wrist, b.Tip, 2.7f, 1.6f, part, bone, 1.6f);
        }

        // One feather: a leaf from a to b, its rounded end pale at one edge.
        static void Quill(Sheet s, V3 a, V3 b, float half, float near, byte part, int row, bool inner, Rgba edge, int seed, float white)
        {
            var (x0, y0, z0) = s.At(a);
            var (x1, y1, z1) = s.At(b);
            float dx = x1 - x0, dy = y1 - y0, len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 1) return;
            float ux = dx / len, uy = dy / len, r = half + 1;
            bool odd = (seed & 1) == 0;
            for (int y = (int)(Math.Min(y0, y1) - r); y <= Math.Max(y0, y1) + r; y++)
                for (int x = (int)(Math.Min(x0, x1) - r); x <= Math.Max(x0, x1) + r; x++)
                {
                    float px = x + 0.5f - x0, py = y + 0.5f - y0, along = px * ux + py * uy, off = -px * uy + py * ux;
                    if (along < -0.5f || along > len) continue;
                    float t = along / len, left = len - along;
                    float wide = left < half * 1.6f ? half * (float)Math.Sqrt(Clamp01(left / (half * 1.6f))) + 0.25f : half;
                    if (Math.Abs(off) > wide) continue;
                    Rgba color = row == 0 ? Feather[t > 0.55f && odd ? 1 : 0] : row == 1 ? Feather[odd ? 2 : 1] : Feather[odd ? 3 : 2];
                    bool rim = off < -wide + 1f && t > (row == 0 ? 0.74f : 0.5f);
                    if (white > 0.05f && t > 0.45f) color = color.Mix(Lilac, white * (t - 0.45f) * 1.3f);
                    if (rim) color = inner ? (row == 0 ? FeatherRim.Mix(edge, 0.25f) : edge) : FeatherRim.Mix(Feather[2], row == 0 ? 0.35f : 0.55f);
                    s.Put(x, y, z0 + (z1 - z0) * t + near, color, part);
                }
        }

        // ---- The head, a picture for each side: h hair, l its shade, d its lines, f face, q its shade, e eyes, m mouth. ----

        static readonly string[][] Heads =
        {
            new[]
            {
                "....hhh....",
                "..hhhhhhh..",
                ".hhhhhhhhh.",
                ".hhhhhhlhh.",
                "hhhhlhhlhhl",
                "hhhlhhlhhhl",
                "hhhlhhlhlhl",
                "hhdfhffhdhl",
                "hhdeefeedhl",
                "hhdfffffdhl",
                "hhdffmffdhl",
                "hhldfffdlhl",
                "hhl.qqq.lhl",
                "hhl.....lhl",
                "lhl.....lhl",
                ".l.......l.",
            },
            new[]
            {
                "....hhhh...",
                "..hhhhhhh..",
                ".hhhhhhhhh.",
                ".hhhhhhhlhh",
                "hhhhhhlhhlh",
                "hhhhhlhhlhh",
                "lhhhhlhlhlh",
                "lhhhdhffhfd",
                "lhhhdfeefed",
                "lhhhdfffffd",
                "lhhhldffmf.",
                "lhhhhldfff.",
                "llhhhl.qq..",
                ".lhhhl.....",
                ".llhlh.....",
                "..l.l......",
            },
            new[]
            {
                "...hhhhh...",
                ".hhhhhhhh..",
                "hhhhhhhhhh.",
                "hhhhhhhhlh.",
                "hhhhhhhlhhh",
                "lhhhhhlhhlh",
                "lhhhhhlhlhf",
                "lhhhhhldhff",
                "lhhhhhldfee",
                "lhhhhhldfff",
                "lhhhhhhldfm",
                "llhhhhhldf.",
                ".lhhhhhlq..",
                ".lhhhhhl...",
                ".llhlhl....",
                "..l.l.l....",
            },
            new[]
            {
                "...hhhhh...",
                "..hhhhhhhh.",
                ".hhhhhhhhh.",
                "hhhhhhhhhhh",
                "hhhhhhhhhhh",
                "lhhhhhhhlhh",
                "lhhhhhhhhlh",
                "lhhhhhhlhlh",
                "llhhhhhlhhd",
                "llhhlhhhlhd",
                "llhhlhhhlh.",
                "llhhlhhhlh.",
                ".lhhhhlhlh.",
                ".lhhlhlhh..",
                ".llhlhhlh..",
                "..l.lh.l...",
            },
            new[]
            {
                "....hhh....",
                "..hhhhhhh..",
                ".hhhhhhhhh.",
                "hhhhhhhhhhh",
                "hhhhhhhhhhl",
                "hhhhhhhhhhl",
                "hhhhlhhhhhl",
                "hhhhlhhhhhl",
                "hhhhlhhlhhl",
                "hhhhhhhlhhl",
                "hlhhhhhlhhl",
                "hlhhlhhhhll",
                "hlhhlhhhhll",
                ".hlhlhhlhl.",
                ".hlhhlhlhl.",
                "..h.hl.l...",
            },
        };

        static void Head(Sheet s, BossView view, V3 at, in Pose p)
        {
            int side = Math.Max(0, Math.Min(4, (int)view - Round(p.Look)));
            var rows = Heads[side];
            var (cx, cy, cz) = s.At(at);
            int left = Round(cx) - 5, top = Round(cy) - 7;
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < 11; x++)
                {
                    char ch = rows[y][x];
                    if (ch == '.') continue;
                    Rgba color = ch switch
                    {
                        'h' => y < 2 ? Hair[3] : Hair[y > 11 ? 2 : 3],
                        'l' => Hair[1],
                        'd' => Hair[0],
                        'f' => Skin[3],
                        'q' => Skin[1],
                        'e' => p.Eye > 0.3f ? new Rgba(196, 120, 255) : new Rgba(44, 38, 92),
                        _ => new Rgba(170, 128, 164),
                    };
                    // The hair falls before the shoulders, but under a hand held up to them.
                    s.Put(left + x, top + y, cz + 4.5f - (y > 11 ? 1.5f : 0), color, HeadPart);
                }
        }

        // The thin black ring over the head, its upper edge lit: laid last, so nothing lines it.
        static void Ring(PixelImage image, Sheet s, V3 head, in Pose p, float stirs)
        {
            float bob = (float)Math.Sin(stirs) * 0.5f, crack = p.Halo, tip = p.Tip * (float)Math.PI / 180, sin = (float)Math.Sin(tip), cos = (float)Math.Cos(tip);
            var centre = head + new V3(-1.2f + 2.4f * sin, 3.2f * sin, 10.5f + bob - p.Sunk);
            for (float a = 0; a < 6.2832f; a += 0.07f)
            {
                float f = (float)Math.Cos(a) * 6.4f, r = (float)Math.Sin(a) * 6.4f, u = f * -0.19f - (r * 0.85f + f * 0.5f) * sin;
                if (p.Split > 0.02f)
                {
                    // In two at its sides: one half slides down ahead, the other back, and a little is lost at both breaks.
                    float off = Math.Min(Math.Abs(a - 1.15f), Math.Abs(a - 4.35f));
                    if (off < 0.1f + 0.22f * p.Split) continue;
                    bool near = a < 1.15f || a > 4.35f;
                    r += (near ? 2.6f : -2.6f) * p.Split;
                    u += (near ? -3.4f : 0.6f) * p.Split + (near ? -0.28f : 0.2f) * r * p.Split;
                }
                var at = centre + new V3(f, r * cos, u);
                var (x, y, z) = s.At(at);
                int px = (int)Math.Floor(x), py = (int)Math.Floor(y);
                if (px < 1 || py < 2 || px >= Width - 1 || py >= Height - 1 || s.Near[py * Width + px] > z) continue;
                image[px, py] = new Rgba(12, 10, 20);
                if (!image.IsSet(px, py - 1)) image[px, py - 1] = crack > 0.4f ? new Rgba(206, 150, 255) : new Rgba(126, 112, 184);
            }
        }

        // The wings gone to loose feathers, from their ends in (gone: 0 whole, 1 nothing left): a ragged edge comes up them, and
        // flecks of what it has passed hang over it.
        static void Scatter(PixelImage image, Sheet s, in Rig rig, float gone)
        {
            var (rx, ry, _) = s.At(rig.Right);
            var (lx, ly, _) = s.At(rig.Left);
            const float Far = 62;
            var was = new PixelImage(Width, Height);
            Array.Copy(image.Pixels, was.Pixels, was.Pixels.Length);
            for (int y = 1; y < Height - 1; y++)
                for (int x = 1; x < Width - 1; x++)
                {
                    int i = y * Width + x;
                    byte part = s.Part[i];
                    if (part == 0)
                        foreach (int j in new[] { i - 1, i + 1, i - Width, i + Width })
                            if (s.Part[j] != 0) { part = s.Part[j]; if (!IsWing(part)) break; }
                    if (!IsWing(part)) continue;
                    float dx = x - (part == WingRight ? rx : lx), dy = y - (part == WingRight ? ry : ly);
                    // (Ragged along the feathers, not across them.)
                    float far = (float)Math.Sqrt(dx * dx + dy * dy) / Far + 0.34f * PixelNoise.Value(x / 2, y / 5, 7) - 0.1f, left = 1.28f * (1 - gone);
                    if (far < left) continue;
                    image[x, y] = new Rgba(0, 0, 0, 0);
                    if (far > left + 0.42f || PixelNoise.Value(x / 2, y / 3, 23) < 0.8f) continue;
                    int up = y - 3 - (int)((far - left) * 22);
                    if (up > 0 && !image.IsSet(x, up)) image[x, up] = was[x, y];
                }
        }

        // Where a blow came from: a thin light along the ends of what is on that side (1: the right of the picture), a pixel in, so
        // its dark line and all the rest of it stay as they are.
        public static PixelImage Struck(BossView view, ApostlePose pose, int frame, int side)
        {
            var image = Draw(view, pose, frame);
            var made = new PixelImage(Width, Height);
            for (int y = 1; y < Height - 1; y++)
                for (int x = 5; x < Width - 5; x++)
                {
                    if (!image.IsSet(x, y) || !image.IsSet(x + side, y) || (x - Width / 2) * side < -2) continue;
                    bool near = !image.IsSet(x + 2 * side, y), next = !image.IsSet(x + 3 * side, y), over = !image.IsSet(x, y - 2);
                    if (near || over) made[x, y] = new Rgba(255, 255, 255);
                    else if (next || !image.IsSet(x + 4 * side, y) && ((x + y) & 1) == 0) made[x, y] = new Rgba(226, 206, 255);
                }
            return made;
        }

        // ---- The sword. ----

        static (float X0, float Y0, float Z0, float DX, float DY, float DZ) Seen(Sheet s, V3 hand, V3 dir)
        {
            var (x0, y0, z0) = s.At(hand);
            var (x1, y1, z1) = s.At(hand + dir * SwordLength);
            float dx = x1 - x0, dy = y1 - y0, far = (float)Math.Sqrt(dx * dx + dy * dy), least = SwordLength * 0.4f;
            if (far < least)
            {
                if (far < 0.5f) { dx = 0; dy = 1; far = 1; }
                dx *= least / far;
                dy *= least / far;
            }
            return (x0, y0, z0, dx, dy, z1 - z0);
        }

        static void Stick(Sheet s, float x0, float y0, float z0, float dx, float dy, float dz, float from, float to, float wide, byte part, Func<float, float, Rgba> color, float point, float near)
        {
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.01f) return;
            float ux = dx / len, uy = dy / len, a = from * len, b = to * len, r = wide + 2;
            float xa = x0 + ux * a, ya = y0 + uy * a, xb = x0 + ux * b, yb = y0 + uy * b;
            for (int y = (int)(Math.Min(ya, yb) - r); y <= Math.Max(ya, yb) + r; y++)
                for (int x = (int)(Math.Min(xa, xb) - r); x <= Math.Max(xa, xb) + r; x++)
                {
                    float px = x + 0.5f - x0, py = y + 0.5f - y0, along = px * ux + py * uy, off = -px * uy + py * ux;
                    if (along < a || along > b) continue;
                    float w = point > 0 ? Math.Min(wide, (b - along) / (point * len) * wide + 0.35f) : wide;
                    if (Math.Abs(off) > w) continue;
                    float t = along / len;
                    s.Put(x, y, z0 + dz * t + near, color(t, off / Math.Max(0.5f, wide)), part);
                }
        }

        static void Sword(Sheet s, in Rig rig, in Pose p)
        {
            var (x0, y0, z0, dx, dy, dz) = Seen(s, rig.Hand, rig.Blade);
            Stick(s, x0, y0, z0, dx, dy, dz, -0.2f, 0.08f, 0.95f, HiltPart, (t, o) => ((int)((t + 1) * 36) & 1) == 0 ? Grip[1] : Grip[2], 0, 1.8f);
            float len = (float)Math.Sqrt(dx * dx + dy * dy), gx = -dy / len, gy = dx / len;
            for (float g = -2.6f; g <= 2.6f; g += 0.5f)
                for (int k = 0; k < 2; k++)
                    s.Put((int)Math.Floor(x0 + dx * 0.09f + gx * g + dx / len * k * 0.8f), (int)Math.Floor(y0 + dy * 0.09f + gy * g + dy / len * k * 0.8f), z0 + dz * 0.09f + 1.9f,
                        Math.Abs(g) > 1.9f ? Grip[3] : Grip[2 - k], HiltPart);
            float floor = rig.Blade.U < -0.6f ? (rig.Hand.U - 0.2f) / (-rig.Blade.U * SwordLength) : 1, glow = p.Glow;
            var lit = p.White > 0.5f ? Rgba.White : Violet;
            Stick(s, x0, y0, z0, dx, dy, dz, 0.12f, Math.Min(1, floor), 1.15f, BladePart, (t, o) =>
            {
                var steel = o < -0.2f ? Steel[3] : o < 0.45f ? Steel[2] : Steel[1];
                return glow <= 0.05f ? steel : steel.Mix(o < 0 ? lit.Mix(Rgba.White, 0.5f) : lit, Clamp01(glow) * 0.85f);
            }, floor < 1 ? 0 : 0.2f, 0.4f);
        }

        public static readonly Rgba Violet = new Rgba(172, 112, 255);
        public static readonly Rgba Lilac = new Rgba(214, 192, 255);

        // ---- All of it. ----

        struct Rig
        {
            public V3 Hip, Chest, Right, Left, Hand, Off, Head, Blade;
            public float Twist;
            public V3 Turned(V3 v)
            {
                float c = (float)Math.Cos(Twist), n = (float)Math.Sin(Twist);
                return new V3(v.F * c - v.R * n, v.F * n + v.R * c, v.U);
            }
        }

        static Rig RigOf(in Pose p)
        {
            var rig = new Rig { Twist = p.Twist * (float)Math.PI / 180 };
            rig.Hip = new V3(p.Lean * 0.25f + p.Push, p.Side * 0.3f, HipHigh - p.Drop + p.Rise);
            float over = (float)Math.Sqrt(Math.Max(9, ShoulderHigh * ShoulderHigh - p.Lean * p.Lean - p.Side * p.Side));
            rig.Chest = rig.Hip + new V3(p.Lean, p.Side, over);
            rig.Right = rig.Chest + rig.Turned(new V3(0, 5.4f, -1.2f));
            rig.Left = rig.Chest + rig.Turned(new V3(0, -5.4f, -1.2f));
            V3 Reach(V3 from, V3 v)
            {
                float n = v.Length;
                return from + rig.Turned(n > 15.2f ? v * (15.2f / n) : v);
            }
            rig.Hand = Reach(rig.Right, new V3(p.HandF, p.HandR, p.HandU));
            rig.Off = p.Both > 0.5f ? rig.Hand + rig.Turned(new V3(p.BladeF, p.BladeR, p.BladeU).Unit * -3.2f) : Reach(rig.Left, new V3(p.OffF, p.OffR, p.OffU));
            rig.Blade = rig.Turned(new V3(p.BladeF, p.BladeR, p.BladeU).Unit);
            rig.Head = rig.Chest + new V3(p.Lean * 0.2f + 0.4f + p.Bow * 0.8f + p.Chin, p.Side * 0.2f, 7.6f - p.Bow);
            return rig;
        }

        // The look before the trial (Traits, FallenApostleArt.Cloth.cs): each part painted by itself, a line where they meet.
        static Sheet Pieced(BossView view, in Rig rig, in Pose p, float stirs, float shift)
        {
            var s = new Sheet(view) { ShiftX = shift };
            Leg(s, rig.Hip + new V3(0, 2.2f, -1), new V3(p.RightF, p.RightR, p.RightU), true, 0);
            Leg(s, rig.Hip + new V3(0, -2.2f, -1), new V3(p.LeftF, p.LeftR, p.LeftU), false, p.Knee);
            Gown(s, rig, p, stirs);
            Arm(s, rig.Right, rig.Hand, true, ArmRight);
            Arm(s, rig.Left, rig.Off, false, ArmLeft);
            Head(s, view, rig.Head, p);
            Sword(s, rig, p);
            WingOf(s, rig, p.Right, true, stirs, p.White);
            WingOf(s, rig, p.Left, false, stirs, p.White);
            Seams(s);
            return s;
        }

        static PixelImage Render(BossView view, ApostlePose pose, int frame, out Joints joints)
        {
            var p = PoseOf(pose, frame);
            float stirs = Stirs(pose, frame);
            var rig = RigOf(p);
            float shift = p.Shake > 0.3f ? ((frame & 1) == 0 ? 1 : -1) * p.Shake : 0;
            var s = Traits == Trait.None ? Pieced(view, rig, p, stirs, shift) : Woven(view, rig, p, stirs, shift);
            var image = Lined(s);
            if (p.Ash > 0.01f) Scatter(image, s, rig, p.Ash);
            Ring(image, s, rig.Head, p, stirs);
            var tint = p.White > 0.5f ? Rgba.White : Violet;
            if (p.Glow > 0.3f) Lit(image, s, tint, p.Glow);
            if (p.Trail > 0.05f) Smear(image, s, pose, frame, p, tint);
            if (p.Pulse > 0.05f) Halo(image, tint, 3, p.Pulse);
            if (p.Fade > 0) Thin(image, p.Fade);

            var seen = Seen(s, rig.Hand, rig.Blade);
            var (ex, ey, _) = s.At(rig.Head);
            var (rx, ry, _) = s.At(BonesOf(rig, p.Right, true).Tip);
            var (lx, ly, _) = s.At(BonesOf(rig, p.Left, false).Tip);
            joints = new Joints
            {
                HandX = seen.X0 - Width / 2, HandY = GroundRow - seen.Y0, TipX = seen.X0 + seen.DX - Width / 2, TipY = GroundRow - (seen.Y0 + seen.DY),
                HeadX = ex - Width / 2, HeadY = GroundRow - ey, WingRightX = rx - Width / 2, WingRightY = GroundRow - ry, WingLeftX = lx - Width / 2, WingLeftY = GroundRow - ly,
            };
            return image;
        }

        static bool IsWing(byte part) => part == WingRight || part == WingLeft;

        static void Seams(Sheet s)
        {
            var dark = new List<int>();
            for (int y = 1; y < Height - 1; y++)
                for (int x = 1; x < Width - 1; x++)
                {
                    int i = y * Width + x;
                    if (s.Part[i] == 0 || s.Part[i] == BladePart) continue;
                    foreach (int j in new[] { i - 1, i + 1, i - Width, i + Width })
                        if (s.Part[j] != 0 && s.Part[j] != s.Part[i] && s.Near[j] > s.Near[i] + 1f)
                        {
                            dark.Add(i);
                            break;
                        }
                }
            foreach (int i in dark) s.Image[i % Width, i / Width] = IsWing(s.Part[i]) ? Feather[0] : Ink.Mix(s.Image[i % Width, i / Width], s.Part[i] == HeadPart ? 0.4f : 0.18f);
        }

        // The line round everything: navy about the robe, a lighter violet about the wings so they show at night.
        static PixelImage Lined(Sheet s)
        {
            var made = new PixelImage(Width, Height);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    if (s.Image.IsSet(x, y)) { made[x, y] = s.Image[x, y]; continue; }
                    bool any = false, wing = true;
                    foreach (var (ox, oy) in new[] { (-1, 0), (1, 0), (0, -1), (0, 1) })
                    {
                        int nx = x + ox, ny = y + oy;
                        if (nx < 0 || ny < 0 || nx >= Width || ny >= Height || s.Part[ny * Width + nx] == 0) continue;
                        any = true;
                        if (!IsWing(s.Part[ny * Width + nx])) wing = false;
                    }
                    if (any) made[x, y] = wing ? WingInk : Ink;
                }
            return made;
        }

        static void Lit(PixelImage image, Sheet s, Rgba tint, float glow)
        {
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
                            best = Math.Max(best, 1 - (float)Math.Sqrt(ox * ox + oy * oy) / 3.6f);
                        }
                    if (best > 0) image.Blend(x, y, tint.WithAlpha((int)(best * glow * (image.IsSet(x, y) ? 80 : 150))));
                }
        }

        // The arc the blade has just cut, brighter the later and the nearer the point.
        static void Smear(PixelImage image, Sheet s, ApostlePose pose, int frame, in Pose now, Rgba tint)
        {
            if (frame <= 0) return;
            int back = Swinging(pose, frame) && frame > 1 && Swinging(pose, frame - 1) && now.Trail > 0.5f ? 2 : 1;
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
                    for (float t = 6; t <= SwordLength + 1; t += 0.45f)
                    {
                        var (px, py, pz) = s.At(rig.Hand + rig.Blade * t);
                        int x = (int)Math.Floor(px), y = (int)Math.Floor(py);
                        if (x < 0 || y < 0 || x >= Width || y >= Height) continue;
                        int i = y * Width + x;
                        if (s.Part[i] != 0 && s.Near[i] > pz) continue;
                        arc[i] = Math.Max(arc[i], u * (0.3f + 0.7f * t / SwordLength));
                    }
                }
            }
            var whole = (float[])arc.Clone();
            for (int y = 1; y < Height - 1; y++)
                for (int x = 1; x < Width - 1; x++)
                {
                    int i = y * Width + x;
                    if (arc[i] > 0 || s.Part[i] != 0) continue;
                    float across = arc[i - 1] > 0 && arc[i + 1] > 0 ? (arc[i - 1] + arc[i + 1]) / 2 : 0, down = arc[i - Width] > 0 && arc[i + Width] > 0 ? (arc[i - Width] + arc[i + Width]) / 2 : 0;
                    whole[i] = Math.Max(across, down);
                }
            for (int i = 0; i < whole.Length; i++)
            {
                if (whole[i] < 0.12f || s.Part[i] == BladePart) continue;
                float a = whole[i] * now.Trail;
                var color = a > 0.72f ? Rgba.White : a > 0.42f ? tint.Mix(Rgba.White, 0.5f) : new Rgba(74, 56, 128);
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
                            if (x + ox >= 0 && y + oy >= 0 && x + ox < Width && y + oy < Height && solid[x + ox, y + oy]) best = Math.Min(best, ox * ox + oy * oy);
                    if (best > reach * reach) continue;
                    image.Blend(x, y, color.WithAlpha((int)(strength * 130 * (1 - ((float)Math.Sqrt(best) - 1) / reach))));
                }
        }

        // A fleck of white come loose from a wing.
        public static PixelImage Fleck()
        {
            var image = new PixelImage(3, 3);
            for (int j = 0; j < 3; j++) image[j, 2 - j] = j == 1 ? Rgba.White : Lilac;
            return image;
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

        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        static int Round(float v) => (int)Math.Floor(v + 0.5f);
    }
}
