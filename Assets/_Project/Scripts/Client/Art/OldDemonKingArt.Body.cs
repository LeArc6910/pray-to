using System.Collections.Generic;

namespace Game.Client
{
    // The old demon king's body, drawn (OldDemonKingArt has the poses). Every part is put down pixel by pixel with how
    // near the eye it is, so an arm before the chest, a cloak behind the gown and a horn round the back sort themselves
    // out from any side; where one part passes before another the farther one is lined dark. The fires are laid last.
    static partial class OldDemonKingArt
    {
        // Where his hands and head are on a frame: pixels from under him, right and up as the picture faces.
        public struct Joints
        {
            public float RightX, RightY, LeftX, LeftY, HeadX, HeadY;
        }

        public static PixelImage Draw(BossView view, DemonKingPose pose, int frame) => Render(view, PoseOf(pose, frame), frame, frame, pose == DemonKingPose.Fall);

        public static PixelImage Draw(BossView view, DemonKingPose pose, float progress) => Draw(view, pose, FrameAt(pose, progress));

        public static Joints JointsOf(BossView view, DemonKingPose pose, int frame)
        {
            var p = PoseOf(pose, frame);
            var rig = RigOf(p);
            var (ax, ay) = AheadOf(view);
            (float X, float Y) At(V3 v) => ((v.F * ax - v.R * ay) * p.Size, (v.U - (v.F * ay + v.R * ax) * 0.5f) * p.Size);
            var (rx, ry) = At(rig.HandR);
            var (lx, ly) = At(rig.HandL);
            var (hx, hy) = At(rig.Head);
            return new Joints { RightX = rx, RightY = ry, LeftX = lx, LeftY = ly, HeadX = hx, HeadY = hy };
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

        static Rgba[] Tones(params string[] hex) => System.Array.ConvertAll(hex, Rgba.Hex);

        // Dark to light.
        static readonly Rgba[] CloakOut = Tones("0C0812", "181022", "281A38", "42305A");
        static readonly Rgba[] CloakIn = Tones("1A0614", "300A1E", "4C1228", "701C34");
        static readonly Rgba[] Gown = Tones("1C0E28", "2E1840", "46265E", "684088");
        static readonly Rgba[] Front = Tones("0E0914", "17101F", "241A30", "382A48");
        static readonly Rgba[] Copper = Tones("3A140C", "742E16", "B65A26", "F0A458");
        static readonly Rgba[] HornTone = Tones("241010", "4C2418", "8A4C2C", "CC8A54");
        static readonly Rgba[] Fur = Tones("08060C", "120E1A", "221C30", "3C3450");
        static readonly Rgba[] Hair = Tones("484264", "8480A4", "C2C2DA", "F4F4FF");
        static readonly Rgba[] Skin = Tones("6C4654", "AC7C80", "E2B8AC", "FAE0D0");
        static readonly Rgba Ink = new Rgba(10, 5, 14);
        static readonly Rgba Gold = new Rgba(255, 206, 84);

        static Rgba Tone(Rgba[] ramp, float l) => ramp[l < 0.3f ? 0 : l < 0.52f ? 1 : l < 0.82f ? 2 : 3];

        // The picture being made: colour, how near the eye, and which part each pixel is of.
        sealed class Sheet
        {
            public readonly PixelImage Image = new PixelImage(Width, Height);
            public readonly float[] Near = new float[Width * Height];
            public readonly byte[] Part = new byte[Width * Height];
            readonly float _ax, _ay;
            public float ShiftX;
            // Where on its part's skin the pixel being laid lies, kept for the finishing pass (OldDemonKingArt.Detail.cs).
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

            public void Put(V3 p, float lift, Rgba color, byte part)
            {
                var (x, y, z) = At(p);
                Put((int)System.Math.Floor(x), (int)System.Math.Floor(y), z + lift, color, part);
            }
        }

        const byte GownPart = 1, BodyPart = 2, CloakPart = 3, ArmRight = 4, ArmLeft = 5, HeadPart = 6, HornPart = 7, CrownPart = 8, CollarPart = 9, PlateRight = 10, PlateLeft = 11, HairPart = 12, FurPart = 13;

        // A limb from a to b, round, coloured by how far along it a pixel lies and how the light falls on it.
        static void Limb(Sheet s, V3 a, V3 b, float ra, float rb, byte part, System.Func<float, float, Rgba> color, float lift = 0, float from = 0, float to = 1)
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
                    (s.Along, s.Across) = (from + (to - from) * t, len2 < 0.01f ? ox / rad : (oy * dx - ox * dy) / ((float)System.Math.Sqrt(len2) * rad));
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

        static void Arm(Sheet s, V3 shoulder, V3 hand, float outward, bool right, float wrist)
        {
            byte part = right ? ArmRight : ArmLeft;
            var elbow = ElbowOf(shoulder, hand, outward);
            // A violet sleeve with a copper band, the long bracer in rings, the bare hand.
            Limb(s, shoulder, elbow, 3.4f, 2.9f, part, (t, l) => t > 0.8f ? Tone(Copper, l) : Tone(Gown, l - ((int)(t * 7) % 3 == 2 ? 0.2f : 0)));
            Limb(s, elbow, hand, 2.8f, 2f, part, (t, l) => t > 0.9f ? Tone(Copper, l + 0.25f) : Tone(Copper, (int)(t * 9) % 3 == 0 ? l - 0.34f : l - 0.1f), 0.15f, 2, 3);
            var dir = HandWay(elbow, hand, wrist);
            // Bent, it is seen to be a hand and not the end of the arm.
            Limb(s, hand + dir * 0.6f, hand + dir * (2.4f + 1.2f * System.Math.Min(1, System.Math.Abs(wrist) / 50)), 1.9f, 1.5f, part, (t, l) => Tone(Skin, l + 0.04f), 0.6f, 4, 5);
        }

        static V3 ElbowOf(V3 shoulder, V3 hand, float outward) => Bend(shoulder, hand, UpperArm, LowerArm, new V3(-0.5f, outward * 0.8f, -0.7f));

        // The way the hand points: on from the arm, bent up or down at the wrist (degrees).
        static V3 HandWay(V3 elbow, V3 hand, float wrist)
        {
            var dir = hand - elbow;
            dir *= 1 / System.Math.Max(0.5f, dir.Length);
            // Up as it is seen from the arm; for an arm straight up or down, ahead.
            var up = new V3(0.35f, 0, 1) - dir * (dir.U + 0.35f * dir.F);
            up *= 1 / System.Math.Max(0.2f, up.Length);
            float a = wrist * (float)System.Math.PI / 180;
            return dir * (float)System.Math.Cos(a) + up * (float)System.Math.Sin(a);
        }

        // Where the fire burns: over the palm, wherever the wrist has turned it.
        static V3 PalmOf(V3 shoulder, V3 hand, float outward, float wrist)
        {
            var elbow = ElbowOf(shoulder, hand, outward);
            return hand + new V3(0.6f, 0, 2.6f) + (HandWay(elbow, hand, wrist) - HandWay(elbow, hand, 0)) * 2.2f;
        }

        // The plate over a shoulder: three lames, each edged bright, the outermost turned up in a point.
        static void Plate(Sheet s, V3 at, V3 outward, bool right)
        {
            byte part = right ? PlateRight : PlateLeft;
            for (int k = 2; k >= 0; k--)
            {
                float down = k * 2.1f, wide = k * 1.1f;
                var a = at + outward * (-0.12f + wide * 0.09f) + new V3(0, 0, 2.6f - down);
                var b = at + outward * (0.42f + wide * 0.11f) + new V3(0, 0, 1.1f - down);
                int lame = k;
                if (Is(Trait.Grain))
                {
                    // Each lame clear of the one below it, so that their edges are three clean lines.
                    Limb(s, a, b, 4.3f, 3.7f, part, (t, l) => Tone(Copper, l - 0.06f - lame * 0.05f), 3.4f - k * 1.5f, k * 2, k * 2 + 1);
                    continue;
                }
                Limb(s, a, b, 4.3f, 3.7f, part, (t, l) => l > 0.86f ? Copper[3] : t > 0.86f ? Tone(Copper, l + 0.14f) : Tone(Copper, l - 0.1f - lame * 0.05f), 1.6f - k * 0.7f);
            }
            var tip = at + outward * 0.68f + new V3(0, 0, 2f);
            Limb(s, tip, tip + outward * 0.5f + new V3(0, 0, 5f), 2.2f, 0.5f, part, (t, l) => Tone(Copper, l + 0.2f * t), 1.4f, 6, 7);
        }

        // The gown from his waist to the floor, wider as it falls, drawn back by the way he goes: a dark front with a
        // gold edge and the mark on it, violet folds round the rest.
        static void Skirt(Sheet s, V3 hip, float twist, in Pose p, float frame)
        {
            float high = System.Math.Max(4, hip.U);
            // Seen from behind, the gown stays under the cloak however he bends.
            float stream = p.Stream, calm = Calm(p);
            float under = Is(Trait.Rough) && s.DeepOf(new V3(-1, 0, 0)) > 0.3f ? -6 : 0;
            for (float h = 0.6f; h <= high + 0.5f; h += 0.42f)
            {
                float v = 1 - System.Math.Min(1, h / high), wide = System.Math.Min(1.35f, 0.75f + 0.25f * HipHigh / high);
                float a = 5.4f + 5.6f * (float)System.Math.Pow(v, 1.25) * wide, b = 4.3f + 5f * (float)System.Math.Pow(v, 1.25) * wide;
                float press = 1 + 0.55f * p.Hem * v * v * v;
                (a, b) = (a * press, b * press);
                var centre = new V3(hip.F * (1 - v * 0.7f) - stream * 0.62f * v * v - p.Train * 0.45f * v * v * v, hip.R * (1 - v * 0.7f) + p.Swing * 0.4f * v * v, h);
                float turn = twist * 0.3f * (1 - v), c = (float)System.Math.Cos(turn), n = (float)System.Math.Sin(turn);
                for (float ang = -3.1416f; ang < 3.1416f; ang += 0.05f)
                {
                    float fold = (float)System.Math.Sin(ang * 9 + frame * 0.62f + v * 2.4f) * v;
                    float k = 1 + 0.05f * fold;
                    float ahead = (float)System.Math.Cos(ang) * b * k, side = (float)System.Math.Sin(ang) * a * k;
                    var off = new V3(ahead * c - side * n, ahead * n + side * c, 0);
                    if (s.DeepOf(off) < -0.6f) continue;
                    // The hem lifts and falls a little, like smoke at the edge.
                    if (h < 1.2f + 1.3f * PixelNoise.Value(Round(ang * 6) + 40, calm > 0.5f ? 0 : (int)frame / 2 & 3, 17)) continue;
                    float face = -s.XOf(off) / a, l = 0.5f + face * 0.26f + fold * 0.2f - v * 0.04f;
                    (s.Along, s.Across) = (ang, v);
                    s.Put(centre + off, under, SkirtColor(ang, v, l), GownPart);
                }
            }
        }

        static Rgba SkirtColor(float ang, float v, float l)
        {
            float w = System.Math.Abs(ang), edge = 0.52f - 0.12f * v;
            if (w < edge)
            {
                if (w > edge - 0.13f) return Tone(Copper, l + 0.12f);
                if (v > 0.9f) return Tone(Copper, l + 0.12f);
                // The wedge and the eye of the old throne down the front.
                float mid = w / edge;
                if (v > 0.42f && v < 0.66f && System.Math.Abs(mid - (0.6f - System.Math.Abs(v - 0.54f) * 5)) < 0.17f) return Copper[2];
                if (v > 0.5f && v < 0.58f && mid < 0.2f) return new Rgba(226, 52, 44);
                if (mid < 0.16f && ((int)(v * 36) & 1) == 0 && (v < 0.36f || v > 0.7f)) return Copper[1];
                return Tone(Front, l);
            }
            if (v > 0.93f) return Tone(Copper, l - 0.12f);
            return Tone(Gown, l - (w > 1.5f ? 0.1f : 0));
        }

        // The trunk: rings from the belt to the neck, each an oval turned the way the chest faces.
        static void Trunk(Sheet s, V3 hip, V3 chest, float twist)
        {
            for (float h = -1; h <= 20; h += 0.42f)
            {
                float up = h / ShoulderHigh;
                var centre = Mix(hip, chest, System.Math.Max(0, System.Math.Min(1.15f, up)));
                centre.U = System.Math.Max(centre.U, hip.U + h * (chest.U - hip.U) / ShoulderHigh);
                float a, b;
                if (h < 3) { a = 5.5f; b = 4.4f; }
                else if (h < 14) { a = 5.5f + (h - 3) * 0.21f; b = 4.4f + (h - 3) * 0.06f; }
                else { a = 7.8f - (h - 14) * 0.85f; b = 5f - (h - 14) * 0.4f; }
                float turn = twist * (0.3f + 0.7f * Clamp01(up)), c = (float)System.Math.Cos(turn), n = (float)System.Math.Sin(turn);
                for (float ang = -3.1416f; ang < 3.1416f; ang += 0.055f)
                {
                    float ahead = (float)System.Math.Cos(ang) * b, side = (float)System.Math.Sin(ang) * a;
                    var off = new V3(ahead * c - side * n, ahead * n + side * c, 0);
                    if (s.DeepOf(off) < -0.6f) continue;
                    float l = 0.52f - s.XOf(off) / a * 0.3f + (h - 8) * 0.012f;
                    (s.Along, s.Across) = (ang, h);
                    s.Put(centre + off, 0, TrunkColor(ang, h, l), BodyPart);
                }
            }
        }

        static Rgba TrunkColor(float ang, float h, float l)
        {
            float w = System.Math.Abs(ang);
            if (h < 2.6f)
            {
                // The belt and its square buckle.
                if (w < 0.42f) return w < 0.18f && h > 0.2f && h < 1.7f ? Ink : Copper[3];
                return Tone(Copper, l - 0.12f);
            }
            if (h > 17.5f) return Tone(Skin, l - 0.1f);
            // The breastplate: ribs of copper either side, and the wedge down from the collar with a red stone in it.
            float wedge = (h - 4.5f) * 0.062f;
            if (h > 11.6f && h < 14 && w < 0.17f) return new Rgba(255, 92, 60);
            if (h > 4.5f && w < wedge) return w > wedge - 0.15f ? Copper[3] : Tone(Front, l + 0.1f);
            if (w < 1.15f) return Tone(Copper, (int)(h * 1.1f) % 3 == 0 ? l - 0.32f : l - 0.14f);
            return Tone(Gown, l);
        }

        // A dark fur round the neck of the cloak, under the collar.
        static void FurRing(Sheet s, V3 chest, float twist, float frame)
        {
            float c = (float)System.Math.Cos(twist), n = (float)System.Math.Sin(twist);
            for (float ang = 0.5f; ang < 5.78f; ang += 0.045f)
            {
                float tuft = PixelNoise.Value(Round(ang * 9), 2, 53);
                if (Is(Trait.Rough)) tuft = Tuft(ang, tuft);
                for (float h = -2.2f - tuft * 2; h < 2.4f; h += 0.5f)
                {
                    float a = 7.6f + 1.6f * (1 - h * h * 0.12f), b = 5.6f + 1.4f * (1 - h * h * 0.12f);
                    float ahead = (float)System.Math.Cos(ang) * b, side = (float)System.Math.Sin(ang) * a;
                    var off = new V3(ahead * c - side * n, ahead * n + side * c, h + 1.4f);
                    float l = 0.32f + 0.2f * h * 0.4f + 0.4f * (PixelNoise.Value(Round(ang * 12), Round(h * 1.2f), 54) - 0.4f);
                    (s.Along, s.Across) = (ang, h);
                    s.Put(chest + off, 1.2f, Tone(Fur, l), FurPart);
                }
            }
        }

        // The collar: stood up behind the head and open before it, black without, red within, edged in copper.
        static void Collar(Sheet s, V3 chest, float twist)
        {
            float c = (float)System.Math.Cos(twist), n = (float)System.Math.Sin(twist);
            for (float ang = 1.1f; ang < 5.18f; ang += 0.035f)
            {
                float back = (1 - (float)System.Math.Cos(ang)) * 0.5f;
                float top = 3f + 7f * back;
                for (float h = 0; h <= top; h += 0.4f)
                {
                    float a = 5.4f + h * 0.52f, b = 4.8f + h * 0.4f;
                    float ahead = (float)System.Math.Cos(ang) * b, side = (float)System.Math.Sin(ang) * a;
                    var off = new V3(ahead * c - side * n - h * 0.12f, ahead * n + side * c, h + 1.6f);
                    bool outside = s.DeepOf(new V3(ahead * c - side * n, ahead * n + side * c, 0)) > 0;
                    float l = 0.55f - s.XOf(off) * 0.03f + (outside ? 0 : -0.05f);
                    var color = h > top - 1.1f || ang < 1.18f || ang > 5.1f ? Tone(Copper, l + 0.12f) : outside ? Tone(CloakOut, l) : Tone(CloakIn, l - h * 0.02f);
                    (s.Along, s.Across) = (ang, h / top);
                    s.Put(chest + off, outside ? 0.6f : 0, color, CollarPart);
                }
            }
        }

        // The cloak: a cloth hung round the shoulders, longer than he is tall, so the end of it lies along the floor
        // behind him; streamed back by the way he goes and thrown wide by his arms.
        // How still his cloth lies: 1 while he stands, 0 when it streams.
        static float Calm(in Pose p) => 1 - Clamp01(System.Math.Abs(p.Stream) / 4);

        static void Cloak(Sheet s, V3 chest, float twist, in Pose p, float frame)
        {
            const int Across = 132, Down = 122;
            const float Long = 62;
            var grid = new V3[Across + 1, Down + 1];
            float stream = p.Stream, spread = p.Spread, calm = Calm(p);
            float c = (float)System.Math.Cos(twist * 0.7f), n = (float)System.Math.Sin(twist * 0.7f);
            float high = chest.U + 1.5f, lean = System.Math.Max(-0.3f, System.Math.Min(0.75f, stream * 0.05f));
            float open = 1.72f - System.Math.Min(0.35f, spread * 0.12f);
            for (int i = 0; i <= Across; i++)
            {
                float a = i / (float)Across * 2 - 1;
                float back = (float)System.Math.Cos(a * open), side = (float)System.Math.Sin(a * open);
                float fall = high, out0 = 0;
                for (int j = 0; j <= Down; j++)
                {
                    float v = j / (float)Down;
                    float over = System.Math.Min(1, v / 0.13f);
                    float wide = 5.6f + 4.6f * over + (7.4f + 9 * spread) * v * (1.25f - 0.25f * v), deep = 3.6f + 3f * over + (3.6f + 2.4f * spread) * v;
                    float end = v * v * v;
                    wide += p.Hem * 10 * end + p.Broad * 7 * over * (1 - v);
                    deep += p.Hem * 6 * end;
                    // Where he stands the end of it lies still on the floor; only what hangs stirs.
                    float still = 1 - 0.9f * calm * Clamp01((v - 0.55f) / 0.3f);
                    float ripple = (float)System.Math.Sin(a * 10 + frame * 0.62f * still + v * 2.2f) * v * 1.1f;
                    float step = Long / Down;
                    if (j > 0)
                    {
                        // Down until the floor, and then back along it.
                        float tilt = lean * v * 1.5f;
                        float down = v < 0.13f ? 0.35f : (float)System.Math.Cos(tilt);
                        fall -= step * down;
                        out0 += step * (float)System.Math.Sin(tilt);
                        if (fall < 0.6f) { out0 += (0.6f - fall) * 0.8f * (0.35f + 0.65f * System.Math.Max(0, back)); fall = 0.6f; }
                    }
                    float ox = -back * deep - ripple * 0.7f, oy = side * wide + ripple * 0.3f;
                    grid[i, j] = new V3(chest.F * (1 - 0.5f * v) + ox * c - oy * n - out0 - p.Train * 1.7f * end, chest.R * (1 - 0.5f * v) + ox * n + oy * c + p.Swing * 1.3f * v * v + (float)System.Math.Sin(frame * 0.62f - v * 2.4f) * v * 0.5f * still, fall + ripple * (fall < 1 ? 0.3f : 0));
                }
            }
            for (int i = 0; i < Across; i++)
            {
                float a = i / (float)Across * 2 - 1;
                float hem = 0.93f + 0.05f * (float)System.Math.Sin(a * 10 + 1) + 0.02f * PixelNoise.Value(i / 3, 3, 71);
                if (Is(Trait.Rough)) hem -= 0.035f * PixelNoise.Value(i / 6, 4, 73);
                for (int j = 0; j < Down; j++)
                {
                    float v = j / (float)Down;
                    if (v > hem) break;
                    var (x, y, z) = s.At(grid[i, j]);
                    var (xr, yr, _) = s.At(grid[i + 1, j]);
                    var (xd, yd, _) = s.At(grid[i, j + 1]);
                    bool outside = (xr - x) * (yd - y) - (yr - y) * (xd - x) > 0;
                    float fold = (float)System.Math.Sin(a * 10 + 1.1f + frame * 0.62f * (1 - 0.9f * calm * Clamp01((v - 0.55f) / 0.3f)) + v * 2.2f);
                    float across = s.XOf(grid[i, j] - chest) / 12;
                    float l = 0.52f + fold * (0.1f + 0.22f * v) - across * 0.12f - v * 0.04f;
                    var color = outside ? Tone(CloakOut, l) : Tone(CloakIn, l - 0.16f);
                    if (System.Math.Abs(a) > 0.955f || v > hem - 0.028f) color = Tone(Copper, l - 0.02f);
                    (s.Along, s.Across) = (a, v);
                    s.Put((int)System.Math.Floor(x), (int)System.Math.Floor(y), z - 0.6f, color, CloakPart);
                }
            }
        }

        // ---- The head: a picture for each side (h hair dark to light 1 2 3, k and q skin, b brow, G gold eye, g its
        // edge, m mouth), the long hair behind, the crown and the horns. ----

        static readonly string[][] Heads =
        {
            new[]
            {
                "...2333332...",
                "..233323332..",
                ".23332323332.",
                ".23321213332.",
                "2332k212k2332",
                "232kkk2kkk232",
                "232bbkkkbb232",
                "232kGgkgGk232",
                "232kkkkkkk232",
                "2321kkqkk1232",
                "2321kkkkk1232",
                "23321kmmk1232",
                "2.321qkkq12.2",
                "..2.1.qq1.2..",
            },
            new[]
            {
                "....233332...",
                "..2333323332.",
                ".233332321332",
                ".233323212132",
                "233322k21k232",
                "23322kkk2k132",
                "2332kbbkkbb32",
                "2332kkGgkGg2.",
                "23321kkkkkk2.",
                "233211kkkkq2.",
                "233211kkkkk..",
                "2332.1kkmm2..",
                "233.2.1qkk2..",
                ".2..2...qq...",
            },
            new[]
            {
                "...233332....",
                ".2333323332..",
                "233332332332.",
                "2333233232332",
                "2332332321232",
                "2323322321k2.",
                "2332322kkbb..",
                "2323321kkGg..",
                "2332321kkkkk.",
                "233232k1kkkq.",
                "2332322kkkk..",
                "2.323221kkm..",
                "2.32322.qkk..",
                "..2.32...q...",
            },
            new[]
            {
                "...2333332...",
                ".23333233332.",
                "2333323323332",
                "2333233332332",
                "2332333233232",
                "2332333233231",
                "2323323323322",
                "2323323323k2.",
                "2332332323kk.",
                "2323323321qk.",
                "233233233.1k.",
                "232332332....",
                "2323323.2....",
                "2.2332.......",
            },
            new[]
            {
                "...2333332...",
                "..233323332..",
                ".23332323332.",
                "2333233323332",
                "2332333233232",
                "2332333233232",
                "2323323323232",
                "2323323323232",
                "2332332332332",
                "2323323323232",
                "2332332332332",
                "2323323323232",
                "2323323323232",
                ".23.232.23.2.",
            },
        };

        // A point of his head tipped with it: ahead by nod and to his right by tilt (radians), about the middle of it.
        static V3 Tipped(V3 v, float nod, float tilt)
        {
            float c = (float)System.Math.Cos(nod), n = (float)System.Math.Sin(nod);
            v = new V3(v.F * c + v.U * n, v.R, v.U * c - v.F * n);
            (c, n) = ((float)System.Math.Cos(tilt), (float)System.Math.Sin(tilt));
            return new V3(v.F, v.R * c + v.U * n, v.U * c - v.R * n);
        }

        static void Head(Sheet s, BossView view, V3 at, in Pose p)
        {
            // Turned past his front or his back it is the next side's picture, seen in a mirror.
            int side = (int)view - Round(p.Turn);
            bool mirrored = side < 0 || side > 4;
            side = System.Math.Max(0, System.Math.Min(4, side < 0 ? -side : side > 4 ? 8 - side : side));
            var rows = Is(Trait.Face) ? Faces[side] : Heads[side];
            var (cx, cy, cz) = s.At(at);
            int left = (int)System.Math.Floor(cx) - (side == 2 || side == 1 ? 5 : 6), top = Round(cy) - 7;
            var (ax, ay) = AheadOf(view);
            float lean = p.Nod * ax - p.Tilt * ay;
            if (mirrored || System.Math.Abs(lean) >= 7) rows = Leaning(rows, lean, mirrored, ref left, ref top);
            // Bowed toward the eye the face goes down under the crown; thrown back, up.
            top += Round(p.Nod * ay * 0.05f);
            bool shut = p.Eye < -0.3f;
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                {
                    char ch = rows[y][x];
                    if (ch == '.') continue;
                    Rgba color = ch switch
                    {
                        '1' => Hair[0],
                        '2' => Hair[1],
                        '3' => x < 5 && y < 5 && System.Math.Abs(lean) < 7 ? Hair[3] : Hair[2],
                        'q' => Skin[1],
                        'b' => new Rgba(66, 58, 92),
                        'e' => shut ? Skin[1] : new Rgba(66, 34, 48),
                        'G' => shut ? Skin[0] : p.Eye > 0.35f ? new Rgba(255, 246, 170) : Is(Trait.Face) ? new Rgba(232, 172, 62) : Gold,
                        'g' => shut ? Skin[0] : new Rgba(96, 40, 20),
                        'm' => new Rgba(150, 78, 86),
                        _ => Skin[2],
                    };
                    (s.Along, s.Across) = (x, y);
                    s.Put(left + x, top + y, cz + 4.6f - (y > 10 && System.Math.Abs(lean) < 7 ? 1 : 0), color, HeadPart);
                }
        }

        // A head's picture leant over on the screen (degrees, above 0 to the right) about the middle of its jaw.
        static string[] Leaning(string[] rows, float degrees, bool mirrored, ref int left, ref int top)
        {
            const int Edge = 4;
            int high = rows.Length + Edge * 2, wide = rows[0].Length + Edge * 2;
            float a = degrees * (float)System.Math.PI / 180, c = (float)System.Math.Cos(a), n = (float)System.Math.Sin(a), mx = (rows[0].Length - 1) / 2f, my = 7;
            var made = new string[high];
            for (int y = 0; y < high; y++)
            {
                var row = new char[wide];
                for (int x = 0; x < wide; x++)
                {
                    float dx = x - Edge - mx, dy = y - Edge - my;
                    int fx = Round(mx + dx * c + dy * n), fy = Round(my - dx * n + dy * c);
                    if (mirrored) fx = rows[0].Length - 1 - fx;
                    row[x] = fy < 0 || fy >= rows.Length || fx < 0 || fx >= rows[fy].Length ? '.' : rows[fy][fx];
                }
                made[y] = new string(row);
            }
            left -= Edge;
            top -= Edge;
            return made;
        }

        // The long hair: down the back outside the collar, and a lock down each side of the chest.
        static void LongHair(Sheet s, V3 head, V3 chest, float twist, in Pose p, float frame)
        {
            float c = (float)System.Math.Cos(twist * 0.6f), n = (float)System.Math.Sin(twist * 0.6f);
            const float Long = 25;
            float stream = p.Stream + p.Tress, nod = p.Nod * (float)System.Math.PI / 180, tilt = p.Tilt * (float)System.Math.PI / 180;
            // Bowed low, it leaves his back and hangs from the head.
            float hangs = Clamp01((System.Math.Abs(p.Nod) - 14) / 30);
            for (float a = -1; a <= 1; a += 0.02f)
            {
                float back = (float)System.Math.Cos(a * 1.15f), side = (float)System.Math.Sin(a * 1.15f);
                float end = 1 - 0.18f * PixelNoise.Value(Round(a * 9) + 20, 4, 61) - 0.18f * a * a;
                if (Is(Trait.Rough)) end -= 0.13f * System.Math.Abs((float)System.Math.Sin(a * 11.5f + 0.7f)) - 0.05f;
                for (float v = 0; v <= end; v += 0.012f)
                {
                    float over = Clamp01(v / 0.36f), deep = 5 + 5.4f * (float)System.Math.Sin(System.Math.Min(1, over) * 1.5708f), wide = 5.6f + 4.2f * over - 2.4f * System.Math.Max(0, v - 0.5f);
                    float sway = (float)System.Math.Sin(frame * 0.62f - v * 3) * v * 0.8f;
                    float ox = -back * deep - (stream > 0 ? stream * 0.5f : stream * 0.8f) * v * v, oy = side * wide + sway + p.Swing * 0.9f * v * v;
                    // The roots go with the head, the length of it with its own weight.
                    var root = Tipped(new V3(ox * c - oy * n, ox * n + oy * c, 4), nod * (1 - v), tilt * (1 - v));
                    var at = Mix(head, new V3(chest.F, chest.R, head.U), Clamp01(v * 2) * (1 - 0.75f * hangs)) + root + new V3(0, 0, -v * Long + System.Math.Max(0, stream) * 0.35f * v * v);
                    if (at.U < 0.8f) at.U = 0.8f;
                    float strand = (float)System.Math.Sin(a * 17 + v * 1.4f);
                    (s.Along, s.Across) = (a, v);
                    s.Put(at, 0.9f, Tone(Hair, 0.58f + 0.26f * strand - s.XOf(at - head) * 0.018f - v * 0.14f), HairPart);
                }
            }
            for (int side = -1; side <= 1; side += 2)
            {
                var a = head + Tipped(new V3(-1.5f * c - side * 5.6f * n, -1.5f * n + side * 5.6f * c, -3), nod, tilt);
                var b = chest + new V3(5.4f * c - side * 6 * n, 5.4f * n + side * 6 * c, -5 + 0.4f * (float)System.Math.Sin(frame * 0.62f + side));
                b = Mix(b, a + new V3(1 + System.Math.Max(0, -stream) * 0.5f, 0, -11), hangs);
                Limb(s, a, b, 1.7f, 0.9f, HairPart, (t, l) => Tone(Hair, l + 0.1f - t * 0.2f), 2.4f);
            }
        }

        // The crown: a band set with a red stone, spikes round it, the tallest in front.
        static void Crown(Sheet s, V3 head, float twist, float nod, float tilt)
        {
            float c = (float)System.Math.Cos(twist), n = (float)System.Math.Sin(twist);
            for (float ang = -3.1416f; ang < 3.1416f; ang += 0.05f)
            {
                float w = System.Math.Abs(ang);
                // Seven spikes: each a triangle about its own angle.
                float to = 99, best = 0;
                for (int k = 0; k < 8; k++)
                {
                    float d = ang - (k * 0.7854f - 3.1416f);
                    d = System.Math.Abs(d > 3.1416f ? d - 6.2832f : d);
                    if (d < to) { to = d; best = k == 4 ? 7.6f : (k & 1) == 0 ? 5.4f : 4; }
                }
                float top = 2 + System.Math.Max(0, best * (1 - to / 0.36f));
                for (float h = 0; h <= top; h += 0.4f)
                {
                    float r = 4.7f + h * 0.2f;
                    float ahead = (float)System.Math.Cos(ang) * r, side = (float)System.Math.Sin(ang) * r;
                    var off = Tipped(new V3(ahead * c - side * n, ahead * n + side * c, 7.6f + h), nod, tilt);
                    float deep = s.DeepOf(off), l = 0.62f - s.XOf(off) * 0.05f + (deep < 0 ? -0.35f : 0);
                    var color = deep > 0 && w < 0.2f && h > 0.6f && h < 2.4f ? new Rgba(255, 82, 60) : h < 0.5f || h > 1.7f && h < 2.1f ? Tone(Copper, l + 0.25f) : Tone(Copper, l);
                    (s.Along, s.Across) = (ang, h);
                    s.Put(head + off, 4.2f, color, CrownPart);
                }
            }
        }

        // A horn: out of the crown's side, out and round and up, the point turned out; ringed.
        static V3 HornAt(float t, float side)
        {
            // Out, up; a quarter circle out, a long sweep in, a flick out.
            float o, u;
            if (t < 0.45f)
            {
                float a = t / 0.45f * 1.75f;
                o = 5 + 8.6f * (float)System.Math.Sin(a);
                u = 7.4f - 4.4f * (float)System.Math.Sin(a * 1.6f) * 0.55f + 7 * (1 - (float)System.Math.Cos(a));
            }
            else
            {
                float a = (t - 0.45f) / 0.55f;
                float o0 = 5 + 8.6f * (float)System.Math.Sin(1.75f), u0 = 7.4f - 4.4f * (float)System.Math.Sin(2.8f) * 0.55f + 7 * (1 - (float)System.Math.Cos(1.75f));
                o = o0 - 4.6f * (float)System.Math.Sin(a * 2.3f) + 1.6f * a * a;
                u = u0 + 11f * a;
            }
            return new V3(-2 - 4.5f * (float)System.Math.Sin(t * 2.7f), side * o, u);
        }

        static void Horn(Sheet s, V3 head, float twist, float side, float nod, float tilt)
        {
            float c = (float)System.Math.Cos(twist), n = (float)System.Math.Sin(twist);
            V3 At(float t)
            {
                var p = HornAt(t, side);
                return head + Tipped(new V3(p.F * c - p.R * n, p.F * n + p.R * c, p.U), nod, tilt);
            }
            const int Steps = 26;
            for (int i = 0; i < Steps; i++)
            {
                float t = i / (float)Steps, u = (i + 1) / (float)Steps;
                float ring = (i & 1) == 0 ? 0 : -0.24f;
                Limb(s, At(t), At(u), 2.7f * (1 - t * 0.82f) + 0.25f, 2.7f * (1 - u * 0.82f) + 0.25f, HornPart, (k, l) => Tone(HornTone, l + ring + 0.1f + t * 0.12f), 2.2f, t, u);
            }
        }

        // ---- The black fire. ----

        // How much of a flame (0 to 1, the heart 1) lies at a place: right and up from its root, its width there about r.
        static float FlameAt(float x, float y, float r, float frame, int salt, float sway = 1)
        {
            float high = r * 3.6f, v = (y + r * 0.8f) / high;
            if (v < 0 || v > 1.1f) return 0;
            x -= (float)System.Math.Sin(v * 5.5f - frame * 0.9f + salt) * v * r * 0.42f * sway;
            float wide = r * (v < 0.25f ? (float)System.Math.Sqrt(v / 0.25f) : (float)System.Math.Pow(1 - (v - 0.25f) / 0.85f, 0.9));
            // The upper half splits into tongues.
            wide *= 1 - System.Math.Max(0, v - 0.35f) * 0.9f * (0.5f + 0.5f * (float)System.Math.Sin(x * 2.4f / r * 2 + frame * 1.3f + salt * 2));
            if (wide <= 0.1f) return 0;
            float d = System.Math.Abs(x) / wide;
            return d >= 1 ? 0 : (1 - d) * (1 - v * 0.75f);
        }

        static readonly Rgba[] FlameTones = { new Rgba(12, 6, 18), new Rgba(44, 14, 66), new Rgba(132, 26, 78), new Rgba(230, 58, 46), new Rgba(255, 150, 70), new Rgba(255, 236, 176) };

        public static Rgba FlameTone(float heat) => FlameTones[System.Math.Max(0, System.Math.Min(5, (int)(heat * 7.4f)))];

        static void Flame(PixelImage image, Sheet s, V3 at, float size, float r, float frame, int salt, float lift, float sway = 1, float bent = 0)
        {
            if (size < 0.08f) return;
            var (cx, cy, cz) = s.At(at);
            r *= 0.35f + 0.65f * System.Math.Min(1.7f, size);
            int reach = (int)(r * 4) + 2;
            for (int y = -reach; y <= (int)r + 1; y++)
                for (int x = -(int)(r * 1.8f) - 1; x <= (int)(r * 1.8f) + 1; x++)
                {
                    float f = FlameAt(x + bent * System.Math.Max(0, -y), -y, r, frame, salt, sway);
                    if (f < 0.06f) continue;
                    int px = (int)System.Math.Floor(cx) + x, py = (int)System.Math.Floor(cy) + y;
                    if (px < 0 || py < 0 || px >= Width || py >= Height) continue;
                    int i = py * Width + px;
                    if (s.Part[i] != 0 && s.Near[i] > cz + lift) continue;
                    image[px, py] = FlameTone(f);
                }
        }

        // ---- All of him. ----

        struct Rig
        {
            public V3 Hip, Chest, Right, Left, HandR, HandL, Head;
            public float Twist;
        }

        static Rig RigOf(in Pose p)
        {
            var rig = new Rig { Twist = p.Twist * (float)System.Math.PI / 180 };
            rig.Hip = new V3(p.Lean * 0.15f, p.Side * 0.2f, HipHigh - p.Drop + p.Rise);
            rig.Chest = rig.Hip + new V3(p.Lean * 0.85f, p.Side * 0.8f, ShoulderHigh - System.Math.Abs(p.Lean) * 0.1f - System.Math.Max(0, p.Bow - 3) * 0.3f + p.Shrug * 0.4f);
            float c = (float)System.Math.Cos(rig.Twist), n = (float)System.Math.Sin(rig.Twist);
            V3 Turned(float f, float r, float u) => new V3(f * c - r * n, f * n + r * c, u);
            float wide = ShoulderWide * (1 + p.Broad);
            rig.Right = rig.Chest + Turned(0, wide, -1 + p.Shrug * 0.6f - p.Slump);
            rig.Left = rig.Chest + Turned(0, -wide, -1 + p.Shrug * 0.6f + p.Slump * 0.35f);
            // The hands go by where he looks, half turned with the chest.
            float hc = (float)System.Math.Cos(rig.Twist * 0.35f), hn = (float)System.Math.Sin(rig.Twist * 0.35f);
            V3 Hand(float f, float r, float u)
            {
                var v = new V3(f * hc - r * hn, f * hn + r * hc, u);
                float most = UpperArm + LowerArm - 0.4f, len = v.Length;
                return len > most ? v * (most / len) : v;
            }
            rig.HandR = rig.Right + Hand(p.RF, p.RO, p.RU);
            rig.HandL = rig.Left + Hand(p.LF, -p.LO, p.LU);
            rig.Head = rig.Chest + new V3(0.8f + p.Bow * 0.7f, p.Side * 0.2f, 9.4f - System.Math.Max(0, p.Bow) * 0.7f);
            // It tips about the neck, not about its own middle.
            rig.Head += Tipped(new V3(0, 0, 6), p.Nod * (float)System.Math.PI / 180, p.Tilt * (float)System.Math.PI / 180) - new V3(0, 0, 6);
            return rig;
        }

        // One pose, with the cloth and the fires as far round as beat says; end: he comes apart for good.
        static PixelImage Render(BossView view, in Pose p, float beat, int frame, bool end)
        {
            var rig = RigOf(p);
            var s = new Sheet(view) { ShiftX = p.Shake > 0.3f ? ((frame & 1) == 0 ? 1 : -1) * 0.7f : 0 };
            float headTurn = rig.Twist * 0.15f + p.Turn * 0.6f, nod = p.Nod * (float)System.Math.PI / 180, tilt = p.Tilt * (float)System.Math.PI / 180;

            Skirt(s, rig.Hip, rig.Twist, p, beat);
            Trunk(s, rig.Hip, rig.Chest, rig.Twist);
            Cloak(s, rig.Chest, rig.Twist, p, beat);
            FurRing(s, rig.Chest, rig.Twist, beat);
            Collar(s, rig.Chest, rig.Twist);
            Arm(s, rig.Right, rig.HandR, 1, true, p.WristR);
            Arm(s, rig.Left, rig.HandL, -1, false, p.WristL);
            Plate(s, rig.Right, (rig.Right - rig.Chest) * 1, true);
            Plate(s, rig.Left, (rig.Left - rig.Chest) * 1, false);
            LongHair(s, rig.Head, rig.Chest, rig.Twist, p, beat);
            Head(s, view, rig.Head, p);
            Crown(s, rig.Head, headTurn, nod, tilt);
            Horn(s, rig.Head, headTurn, 1, nod, tilt);
            Horn(s, rig.Head, headTurn, -1, nod, tilt);

            if (Is(Trait.Light)) Finish(s);
            else Seams(s);
            var image = Is(Trait.Rough) ? BodyFinish.Rimmed(s.Image, Ink, 0.34f) : s.Image.Outlined(Ink);
            // The fires: one over each palm, a small one on each horn's point; upright while he stands, blown back as he goes.
            float sway = 1 - 0.65f * Calm(p), bent = AheadOf(view).X * Clamp01((p.Stream - 2) / 8) * 0.55f;
            Flame(image, s, PalmOf(rig.Right, rig.HandR, 1, p.WristR), p.FireR, 4.6f, beat, 1, 6, sway, bent);
            Flame(image, s, PalmOf(rig.Left, rig.HandL, -1, p.WristL), p.FireL, 4.6f, beat, 4, 6, sway, bent);
            float tc = (float)System.Math.Cos(headTurn), tn = (float)System.Math.Sin(headTurn);
            for (int side = -1; side <= 1; side += 2)
            {
                var tip = HornAt(1, side);
                Flame(image, s, rig.Head + Tipped(new V3(tip.F * tc - tip.R * tn, tip.F * tn + tip.R * tc, tip.U + 0.4f), nod, tilt), p.Crown, 2f, beat, 7 + side, 8, sway, bent);
            }
            if (p.Pulse > 0.05f) Halo(image, new Rgba(168, 60, 150), 3, p.Pulse);
            if (p.Dark > 0.01f) Darkened(image, p.Dark);
            if (p.Gone > 0.01f) image = ComeApart(image, p.Gone, frame, end);
            if (p.Smoke > 0.05f) Smoke(image, rig, p.Smoke, beat);
            if (p.Size < 0.99f) image = Shrunk(image, p.Size);
            if (p.Dark > 0.5f) HornEmbers(image, s, rig.Head, p, headTurn, nod, tilt);
            if (p.Lou > 0.02f) LouOver(image, p.Lou, beat);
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
                    if (s.Part[i] == 0 || s.Part[i] == HeadPart) continue;
                    foreach (int j in new[] { i - 1, i + 1, i - Width, i + Width })
                        if (s.Part[j] != 0 && s.Part[j] != s.Part[i] && s.Near[j] > s.Near[i] + 1.4f)
                        {
                            dark.Add(i);
                            break;
                        }
                }
            foreach (int i in dark) s.Image[i % Width, i / Width] = s.Image[i % Width, i / Width].Scale(0.36f).Mix(Ink, 0.4f);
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

        // Only a shadow of himself: black, a violet edge where the light is behind him.
        static void Darkened(PixelImage image, float amount)
        {
            var from = image.Copy();
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    var c = from[x, y];
                    if (c.A == 0) continue;
                    bool edge = !(from.IsSet(x - 1, y) && from.IsSet(x + 1, y) && from.IsSet(x, y - 1) && from.IsSet(x, y + 1));
                    float l = (c.R * 0.3f + c.G * 0.59f + c.B * 0.11f) / 255f;
                    var dark = edge ? new Rgba(74, 40, 104) : new Rgba(14, 8, 22).Mix(new Rgba(52, 32, 76), l);
                    // The colour comes into him from the feet up.
                    float height = (GroundRow - y) / 70f, part = Clamp01((amount * 1.4f - (1 - height)) * 4 + 0.2f);
                    image[x, y] = c.Mix(dark, amount >= 0.99f ? 1 : part).WithAlpha(c.A);
                }
        }

        // While he is only a shadow: a spark on each horn's point, so that the small dark shape is seen before the lamps.
        static void HornEmbers(PixelImage image, Sheet s, V3 head, in Pose p, float turn, float nod, float tilt)
        {
            float c = (float)System.Math.Cos(turn), n = (float)System.Math.Sin(turn), lit = Clamp01((p.Dark - 0.5f) * 4);
            for (int side = -1; side <= 1; side += 2)
            {
                var tip = HornAt(1, side);
                var (x, y, _) = s.At(head + Tipped(new V3(tip.F * c - tip.R * n, tip.F * n + tip.R * c, tip.U), nod, tilt));
                int px = (int)System.Math.Floor((x - Width / 2) * p.Size + Width / 2), py = (int)System.Math.Floor((y - GroundRow) * p.Size + GroundRow);
                for (int oy = -2; oy <= 2; oy++)
                    for (int ox = -2; ox <= 2; ox++)
                    {
                        int d = System.Math.Abs(ox) + System.Math.Abs(oy);
                        if (d > 2 || !image.Inside(px + ox, py + oy)) continue;
                        image.Blend(px + ox, py + oy, (d == 0 ? new Rgba(255, 240, 190) : d == 1 ? new Rgba(255, 150, 70) : new Rgba(200, 50, 60)).WithAlpha((int)(lit * (d == 2 ? 120 : 255))));
                    }
            }
        }

        // Struck, his edges go to smoke and are back; at the end he comes apart into threads that rise off him.
        static PixelImage ComeApart(PixelImage image, float gone, int frame, bool end)
        {
            var made = new PixelImage(Width, Height);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    var c = image[x, y];
                    if (c.A == 0) continue;
                    if (!end)
                    {
                        float at = PixelNoise.Value(x / 2, y / 2, 5 + frame);
                        int slide = at < gone ? (int)((at - gone * 0.5f) * 14) : 0;
                        if (at < gone * 0.5f) made.Blend(x + slide - 3, y - 1, new Rgba(26, 14, 38).WithAlpha(170));
                        else made[x + slide / 2, y] = c;
                        continue;
                    }
                    // From the head down: each column a thread with its own time.
                    float own = PixelNoise.Value(x, 1, 91) * 0.35f, height = Clamp01((GroundRow + 8 - y) / 78f);
                    float left = Clamp01((gone * 1.55f - own - (1 - height) * 0.75f) * 2.6f);
                    if (left <= 0) { made[x, y] = c; continue; }
                    if (left >= 1 || PixelNoise.Value(x, 2, 92) < 0.45f) continue;
                    int up = (int)(left * left * 34);
                    float sway = (float)System.Math.Sin(y * 0.16f + frame * 0.5f + x) * left * 3;
                    var thread = new Rgba(24, 12, 36).Mix(new Rgba(196, 120, 220), PixelNoise.Value(x, 3, 93) * 0.7f);
                    made.Blend(x + Round(sway), y - up, c.Mix(thread, Clamp01(left * 2)).WithAlpha((int)(235 * (1 - left))));
                }
            return made;
        }

        // Black smoke off the floor about him, violet where it thins.
        static void Smoke(PixelImage image, in Rig rig, float strength, float frame)
        {
            for (int k = 0; k < 30; k++)
            {
                float age = (PixelNoise.Value(k, 1, 31) + frame * 0.07f) % 1f, side = PixelNoise.Value(k, 2, 31) * 2 - 1;
                float x = Width / 2 + side * (13 + 6 * age) + (float)System.Math.Sin(age * 6 + k) * 2, y = GroundRow + 3 - age * (14 + 26 * PixelNoise.Value(k, 3, 31)) + (1 - side * side) * 3;
                float r = 1.6f + 2.8f * age, alpha = strength * (1 - age) * 0.95f;
                for (int oy = -5; oy <= 5; oy++)
                    for (int ox = -5; ox <= 5; ox++)
                    {
                        float d = (float)System.Math.Sqrt(ox * ox + oy * oy) / r;
                        int px = Round(x) + ox, py = Round(y) + oy;
                        if (d > 1 || px < 0 || py < 0 || px >= Width || py >= Height) continue;
                        image.Blend(px, py, new Rgba(16, 9, 24).Mix(new Rgba(70, 36, 98), age * 0.7f).WithAlpha((int)(alpha * (1 - d * d) * 220)));
                    }
            }
        }

        // The whole picture smaller, about where he stands.
        static PixelImage Shrunk(PixelImage image, float size)
        {
            var made = new PixelImage(Width, Height);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int fx = (int)System.Math.Floor((x + 0.5f - Width / 2) / size + Width / 2), fy = (int)System.Math.Floor((y + 0.5f - GroundRow) / size + GroundRow);
                    if (image.Inside(fx, fy)) made[x, y] = image[fx, fy];
                }
            return made;
        }

        // ---- Lou, asleep inside him, and her shadow on the throne. ----

        // The girl of the hut herself (PeopleArt), in her nightdress, her eyes shut.
        static readonly PixelImage LouSleeping = PeopleArt.Look("girl", new Rgba(222, 214, 236), 10);

        static void LouOver(PixelImage image, float strength, float frame)
        {
            int left = Width / 2 - LouSleeping.Width / 2, top = GroundRow - LouSleeping.Height - 6 + Round((float)System.Math.Sin(frame * 0.4f) * 1.2f);
            // A pale light round her, then she herself.
            for (int y = -18; y <= 18; y++)
                for (int x = -15; x <= 15; x++)
                {
                    float d = (float)System.Math.Sqrt(x * x / 225f + y * y / 324f);
                    if (d < 1) image.Blend(Width / 2 + x, top + LouSleeping.Height / 2 + y, new Rgba(238, 226, 255).WithAlpha((int)(strength * 150 * (1 - d))));
                }
            for (int y = 0; y < LouSleeping.Height; y++)
                for (int x = 0; x < LouSleeping.Width; x++)
                {
                    var c = LouSleeping[x, y];
                    if (c.A > 0) image.Blend(left + x, top + y, c.WithAlpha((int)(c.A * strength * 0.9f)));
                }
        }

        // The shadow of a child: the same girl, black, gold eyes when they are open.
        // The body as the bestiary and the previews ask for it (CreatureArt.BossFrame).
        public static PixelImage Portrait(int frame, BossView view, BossPose pose)
        {
            var own = pose switch
            {
                BossPose.Windup => DemonKingPose.GestureAim,
                BossPose.Strike => DemonKingPose.Gesture,
                BossPose.Charge => DemonKingPose.Glide,
                BossPose.Roar => DemonKingPose.Roar,
                _ => DemonKingPose.Idle,
            };
            int at = pose switch
            {
                BossPose.Windup => FramesOf(own) - 1,
                BossPose.Strike => StrikeFrame(own),
                BossPose.Roar => RoarFrom + frame % (FramesOf(own) - RoarFrom),
                _ => frame % FramesOf(own),
            };
            return Draw(view, own, at);
        }

        public static PixelImage ShadowChild(bool open)
        {
            var girl = PeopleArt.Look("girl", new Rgba(70, 50, 96), 0);
            var made = new PixelImage(girl.Width, girl.Height);
            var eye = Rgba.Hex("#1C1626");
            for (int y = 0; y < girl.Height; y++)
                for (int x = 0; x < girl.Width; x++)
                {
                    var c = girl[x, y];
                    if (c.A == 0) continue;
                    float l = (c.R * 0.3f + c.G * 0.59f + c.B * 0.11f) / 255f;
                    made[x, y] = open && y > 6 && y < 11 && c.R == eye.R && c.G == eye.G && c.B == eye.B ? Gold : new Rgba(12, 7, 20).Mix(new Rgba(66, 42, 96), l * 0.75f);
                }
            return made;
        }
    }
}
