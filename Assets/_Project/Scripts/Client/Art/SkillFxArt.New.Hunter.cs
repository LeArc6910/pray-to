using System;

namespace Game.Client
{
    // The hunter's great shapes (Docs/PlayerMotion.md 4): what is laid on the ground for something to walk into, made as
    // large as the ground itself. A noose, a sprung hoop of iron teeth, a net with its weights, stakes, chain, a wheel of
    // teeth let into the floor, two iron claws on one hinge, a horn and the hounds it calls. Rope and hide are of the
    // colours given; iron is always iron. Whatever is thrown or lies along a line points right as drawn.
    static partial class SkillFxArt
    {
        // Frames: which shape and which of its kind (0 to 7), + how far worn away (0 whole to 3) * 8. Size is the picture's
        // width, except of a stake, where it is the height.
        public const int HunterNoose = 0, HunterHoop = 256, HunterNet = 512, HunterStake = 768, HunterChain = 1024, HunterWheel = 1280, HunterHound = 1536, HunterHorn = 1792, HunterPaw = 2048, HunterScrap = 2304, HunterClaw = 2560, HunterStraw = 2816;

        // How far a net has opened.
        public const int NetRolled = 0, NetFlies = 1, NetOpen = 2, NetFallen = 3;

        // Scraps: a tooth, a link, an end of rope, a tuft of fur.
        public const int ScrapTooth = 0, ScrapLink = 1, ScrapRope = 2, ScrapFur = 3;

        public static int HunterFrame(int kind, int worn) => kind + 8 * Math.Clamp(worn, 0, 3);

        // How far below the middle of its picture the thing touches the ground, as a share of its size.
        public static float HunterFoot(int kind) => (kind & ~255) == HunterHoop ? 16f / 224 : (kind & ~255) == HunterClaw ? 100f / 448 : (kind & ~255) == HunterStake ? 0.45f : (kind & ~255) == HunterStraw ? 98f / 160 : (kind & ~255) == HunterHound ? 38f / 136 : 0;

        static partial void HunterArt(ref PixelImage image, Rgba[] r, int size, int frame)
        {
            int kind = frame & ~255, one = frame & 7, worn = frame >> 3 & 3;
            image = kind == HunterNoose ? HunterDrawNoose(r, size, one, worn)
                : kind == HunterHoop ? HunterDrawHoop(r, size, one, worn)
                : kind == HunterNet ? HunterDrawNet(r, size, one, worn)
                : kind == HunterStake ? HunterDrawStake(r, size, one, worn)
                : kind == HunterChain ? HunterDrawChain(r, size, one, worn)
                : kind == HunterWheel ? HunterDrawWheel(r, size, one, worn)
                : kind == HunterHound ? HunterDrawHound(r, size, one, worn)
                : kind == HunterHorn ? HunterDrawHorn(r, size, one, worn)
                : kind == HunterPaw ? HunterDrawPaw(r, size, worn)
                : kind == HunterScrap ? HunterDrawScrap(r, size, one, worn)
                : kind == HunterClaw ? HunterDrawClaw(r, size, one, worn)
                : HunterDrawStraw(r, size, one, worn);
        }

        static Rgba[] HunterIronWork => Ramp5(FxRamp.Steel);

        // Twisted rope from one place to another: thick strands, every other one paler, laid across it.
        static void HunterCord(FxSculpture s, float x0, float y0, float x1, float y1, float thick, float z)
        {
            float dx = x1 - x0, dy = y1 - y0, long_ = (float)Math.Sqrt(dx * dx + dy * dy);
            if (long_ < 0.5f) return;
            dx /= long_;
            dy /= long_;
            s.Limb(x0, y0, thick * 0.85f, x1, y1, thick * 0.85f, z, -0.08f);
            for (float at = 0; at < long_; at += thick * 1.7f)
            {
                float x = x0 + dx * at, y = y0 + dy * at;
                s.Limb(x - dy * thick * 0.7f - dx * thick * 0.5f, y + dx * thick * 0.7f - dy * thick * 0.5f, thick * 0.42f, x + dy * thick * 0.7f + dx * thick * 0.5f, y - dx * thick * 0.7f + dy * thick * 0.5f, thick * 0.42f, z + thick * 0.7f, 0.28f);
            }
        }

        // One tooth: broad at its root, square in the flank, sharp.
        static void HunterTooth(FxSculpture s, float x0, float y0, float x1, float y1, float thick, float z)
        {
            float mx = x0 + (x1 - x0) * 0.45f, my = y0 + (y1 - y0) * 0.45f;
            s.Limb(x0, y0, thick, mx, my, thick * 0.78f, z, 0.12f).Limb(mx, my, thick * 0.78f, x1, y1, 0.5f, z + 1, 0.4f);
        }

        // ---- rope ----

        // The noose seen from above, its tail out to the right. One: 0 open to 3 drawn tight.
        static PixelImage HunterDrawNoose(Rgba[] r, int size, int one, int worn)
        {
            var rope = new FxSculpture(size / 208f);
            float R = one <= 0 ? 88 : one == 1 ? 66 : one == 2 ? 44 : 25, thick = one >= 3 ? 7f : 5.6f;
            const float M = 104;
            float cx = M - 6, px = 0, py = 0;
            int steps = one >= 3 ? 14 : 26;
            for (int i = 0; i <= steps; i++)
            {
                double a = Math.PI * 2 * i / steps;
                // A loop laid by hand is never quite round.
                float own = R * (1 + 0.05f * (float)Math.Sin(a * 3 + one)), x = cx + (float)Math.Cos(a) * own, y = M + (float)Math.Sin(a) * own;
                if (i > 0) HunterCord(rope, px, py, x, y, thick, 0);
                px = x;
                py = y;
            }
            HunterCord(rope, cx + R, M, 200, M + 3, thick, 4);
            // The running knot: three turns of it, and its short end.
            for (int k = -1; k < 2; k++) rope.Limb(cx + R + k * 8.5f + 3, M - 11, 4.6f, cx + R + k * 8.5f - 1, M + 11, 4.6f, 14, k == 0 ? 0.3f : 0.12f);
            HunterCord(rope, cx + R - 4, M + 9, cx + R + 10, M + 27, thick * 0.7f, 6);
            return rope.Draw(r, size, size, 1.1f, 1, worn * 0.27f);
        }

        // ---- iron ----

        // The hoops of a trap on a hinge each side, seen from above and before. One: 0 lying open to 3 sprung shut.
        static PixelImage HunterDrawHoop(Rgba[] r, int size, int one, int worn)
        {
            var trap = new FxSculpture(size / 224f);
            var iron = HunterIronWork;
            const float M = 112, Base = 96, R = 90;
            double tilt = (one <= 0 ? 6 : one == 1 ? 34 : one == 2 ? 60 : 80) * Math.PI / 180;
            float flat = (float)Math.Cos(tilt), stands = (float)Math.Sin(tilt);
            trap.Of(iron);
            for (int near = 0; near < 2; near++)
            {
                float way = near == 1 ? 1 : -1, z = way * (22 - 14 * stands), px = 0, py = 0;
                const int Steps = 16;
                for (int i = 0; i <= Steps; i++)
                {
                    double a = Math.PI * i / Steps;
                    float c = (float)Math.Cos(a), s = (float)Math.Sin(a), x = M - c * R, y = Base + way * 0.56f * R * s * flat - (near == 1 ? one == 3 ? 0.46f : 0.3f : 0.84f) * R * s * stands;
                    if (i > 0) trap.Limb(px, py, 6.4f, x, y, 6.4f, z, i % 2 == 0 ? 0.06f : -0.06f);
                    if (i > 0 && i < Steps && i % 2 == near)
                    {
                        // Up out of the open hoop; as it shuts the far one's turn down between the near one's.
                        float tall = 16 + 20 * s, rise = near == 1 ? -0.9f * tall : one <= 0 ? -0.9f * tall : one == 1 ? 0.45f * tall : 0.95f * tall;
                        HunterTooth(trap, x, y, x + c * 5, y + rise, 6.8f, z + (near == 1 ? 6 : 12));
                    }
                    px = x;
                    py = y;
                }
            }
            // The springs, folded steel to either side, and the pan between.
            trap.Pair(M, M - R, Base, 9, M - R, Base - 4, 7, 30, 0.2f).Pair(M, M - R - 2, Base + 2, 5.5f, 4, Base + 14, 4.5f, 26, 0.1f).Pair(M, M - R - 2, Base - 3, 5.5f, 4, Base - 10, 4.5f, 24, 0.25f);
            if (one < 2)
            {
                trap.Limb(M - R + 8, Base, 3.4f, M + R - 8, Base, 3.4f, -30, -0.05f);
                trap.Of(null).Plate(-22, 0.55f, M - 22, Base - 9, M + 22, Base - 9, M + 28, Base, M + 22, Base + 10, M - 22, Base + 10, M - 28, Base).Of(iron);
                trap.Pair(M, M - 18, Base, 2.6f, M - 18, Base, 2.6f, -8, 0.4f);
            }
            return trap.Draw(r, size, size * 160 / 224, 1.1f, 1, worn * 0.27f);
        }

        // Links in a line. One: 0 to 2 how heavy, + 4 moved on by a link.
        static PixelImage HunterDrawChain(Rgba[] r, int size, int one, int worn)
        {
            int heavy = Math.Min(2, one & 3), high = heavy == 0 ? 8 : heavy == 1 ? 12 : 20;
            float link = heavy == 0 ? 7f : heavy == 1 ? 11f : 19f, thick = high * 0.13f, M = high / 2f;
            var chain = new FxSculpture(1);
            chain.Of(HunterIronWork);
            int at = (one & 4) != 0 ? 1 : 0;
            for (float x = -link; x < size + link; x += link, at++)
            {
                float a = x - link * 0.72f, b = x + link * 0.72f, up = high * 0.33f;
                if (at % 2 == 0)
                {
                    chain.Limb(a + up, M - up, thick, b - up, M - up, thick, 0, 0.2f).Limb(a + up, M + up, thick, b - up, M + up, thick, 0, -0.05f);
                    chain.Limb(a + up, M - up, thick, a, M, thick, 0, 0.1f).Limb(a, M, thick, a + up, M + up, thick, 0, 0).Limb(b - up, M - up, thick, b, M, thick, 0, 0.1f).Limb(b, M, thick, b - up, M + up, thick, 0, 0);
                }
                else chain.Limb(a + thick, M, thick * 1.35f, b - thick, M, thick * 1.35f, 4, 0.16f);
            }
            return chain.Draw(r, size, high, 1.1f, 0.8f, worn * 0.27f);
        }

        // The floor made into a trap: a round of iron let into it, teeth standing all along it, chains drawn in to the pan
        // in its middle. One: 0 the seam, 1 the teeth half out, 2 all the way, 3 the pan lit too.
        static PixelImage HunterDrawWheel(Rgba[] r, int size, int one, int worn)
        {
            var wheel = new FxSculpture(size / 256f);
            var iron = HunterIronWork;
            const float M = 128, Down = 138, R = 104;
            float tall = one <= 0 ? 5 : one == 1 ? 20 : 38;
            const int Steps = 40;
            wheel.Of(iron);
            float px = 0, py = 0, qx = 0, qy = 0;
            for (int i = 0; i <= Steps; i++)
            {
                double a = Math.PI * 2 * i / Steps;
                float c = (float)Math.Cos(a), s = (float)Math.Sin(a), x = M + c * R, y = Down + s * R, ix = M + c * (R - 17), iy = Down + s * (R - 17);
                if (i > 0) wheel.Limb(px, py, 5.6f, x, y, 5.6f, y * 0.4f, i % 4 < 2 ? 0.05f : -0.08f).Limb(qx, qy, 2.6f, ix, iy, 2.6f, y * 0.4f - 6, -0.12f);
                if (i < Steps && i % 2 == 0)
                {
                    // Every other tooth is a great one, leaning in over what is in the round.
                    float own = i % 4 == 0 ? tall : tall * 0.62f;
                    HunterTooth(wheel, x, y, x - c * own * 0.3f, y - own, i % 4 == 0 ? 6.4f : 4.8f, y * 0.4f + 4);
                }
                px = x;
                py = y;
                qx = ix;
                qy = iy;
            }
            if (one > 0)
            {
                for (int i = 0; i < 8; i++)
                {
                    double a = Math.PI * (i + 0.5) / 4;
                    float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
                    for (int k = 0; k < 6; k++)
                    {
                        float from = 25 + k * 10.4f, to = from + 9;
                        if (k % 2 == 0) wheel.Limb(M + c * from, Down + s * from, 2f, M + c * to, Down + s * to, 2f, 10, 0.2f);
                        else wheel.Limb(M + c * from, Down + s * from, 3.6f, M + c * to, Down + s * to, 3.6f, 4, -0.1f);
                    }
                }
                var pan = new float[16];
                for (int i = 0; i < 8; i++)
                {
                    pan[2 * i] = M + 23 * (float)Math.Cos(Math.PI * (i + 0.5) / 4);
                    pan[2 * i + 1] = Down + 23 * (float)Math.Sin(Math.PI * (i + 0.5) / 4);
                }
                wheel.Of(null).Plate(16, one == 3 ? 1.05f : 0.5f, pan).Of(iron);
                for (int i = 0; i < 4; i++) wheel.Ball(M + 14 * (float)Math.Cos(Math.PI * (i + 0.5) / 2), Down + 14 * (float)Math.Sin(Math.PI * (i + 0.5) / 2), 2.6f, 22, 0.2f);
            }
            return wheel.Draw(r, size, size, 1.1f, 1, worn * 0.27f);
        }

        // Two iron claws on one hinge, each a half hoop as high as a house with teeth to its middle: they come up out of the
        // ground spread and shut on each other. One: 0 spread wide to 3 shut.
        static PixelImage HunterDrawClaw(Rgba[] r, int size, int one, int worn)
        {
            var claw = new FxSculpture(size / 448f);
            var iron = HunterIronWork;
            const float M = 224, Hinge = 234;
            double turn = (one <= 0 ? 74 : one == 1 ? 50 : one == 2 ? 24 : 0) * Math.PI / 180;
            float c = (float)Math.Cos(turn), s = (float)Math.Sin(turn);
            var way = new (float X, float Y, float R)[] { (14, -8, 12), (46, -20, 15), (74, -48, 17), (86, -84, 17), (84, -120, 16), (72, -154, 14), (50, -184, 11), (24, -204, 7), (4, -214, 2) };
            claw.Of(iron);
            for (int side = -1; side < 2; side += 2)
            {
                (float X, float Y) At(float x, float y) => (M + side * (x * c - y * s), Hinge + x * s + y * c);
                for (int i = 1; i < way.Length; i++)
                {
                    var (ax, ay) = At(way[i - 1].X, way[i - 1].Y);
                    var (bx, by) = At(way[i].X, way[i].Y);
                    claw.Limb(ax, ay, way[i - 1].R, bx, by, way[i].R, side * 2, i % 2 == 0 ? 0.02f : -0.06f);
                    // The ridge along its back, and a rivet at each joint.
                    var (ex, ey) = At(way[i - 1].X + 5, way[i - 1].Y);
                    var (fx, fy) = At(way[i].X + 5, way[i].Y);
                    if (i > 1) claw.Limb(ex, ey, 3.4f, fx, fy, 3.4f, 14 + side * 2, 0.3f);
                    if (i > 1 && i < way.Length - 1) claw.Ball(ax, ay, 4.4f, 18, 0.35f);
                }
                // Teeth across to the other's, each side's between the other side's.
                for (int k = 0; k < 6; k++)
                {
                    float up = -34 - 29 * k - (side > 0 ? 0 : 14.5f), root = 0;
                    for (int i = 1; i < way.Length; i++) if (way[i - 1].Y >= up && way[i].Y < up) root = way[i - 1].X + (way[i].X - way[i - 1].X) * (up - way[i - 1].Y) / (way[i].Y - way[i - 1].Y);
                    if (root < 16) continue;
                    var (ax, ay) = At(root - 6, up);
                    var (bx, by) = At(-10, up + 7);
                    HunterTooth(claw, ax, ay, bx, by, 9.5f, 8 + side * 3);
                }
                // The folded spring that throws it, out along the ground.
                claw.Limb(M + side * 14, Hinge - 2, 9, M + side * 96, Hinge + 8, 6, 20, 0).Limb(M + side * 14, Hinge - 10, 8, M + side * 96, Hinge + 1, 5, 12, 0.22f).Ball(M + side * 97, Hinge + 5, 8, 24, 0.2f);
            }
            claw.Ball(M, Hinge - 4, 17, 30, 0.1f).Ball(M, Hinge - 5, 7, 40, 0.42f);
            // Rope wound round the hinge, in the hunter's own colours.
            claw.Of(null);
            for (int k = -1; k < 2; k += 2) claw.Limb(M + k * 24, Hinge - 17, 4.4f, M + k * 20, Hinge + 10, 4.4f, 36, 0.2f).Limb(M + k * 33, Hinge - 15, 4.4f, M + k * 29, Hinge + 10, 4.4f, 34, 0.05f);
            return claw.Draw(r, size, size * 256 / 448, 1.1f, 1, worn * 0.27f);
        }

        // ---- net, stakes ----

        // A cast net, weights along its rim. It flies to the right.
        static PixelImage HunterDrawNet(Rgba[] r, int size, int one, int worn)
        {
            float scale = size / 208f;
            var net = new FxSculpture(scale);
            var iron = HunterIronWork;
            const float M = 104, R = 92;
            float thin = Math.Max(1.9f, 0.72f / scale), cord = Math.Max(3.6f, 0.9f / scale), lead = Math.Max(7.5f, 1.4f / scale);
            if (one == NetRolled)
            {
                net.Limb(84, M, 30, 124, M, 26, 0, -0.05f);
                for (int k = -3; k < 4; k++) net.Limb(M + k * 15 - 12, M - 24, thin, M + k * 15 + 12, M + 24, thin, 34, 0.35f).Limb(M + k * 15 + 12, M - 24, thin, M + k * 15 - 12, M + 24, thin, 33, 0.2f);
                HunterCord(net, 60, M, 6, M + 10, cord, 0);
                net.Of(iron);
                for (int k = 0; k < 5; k++) net.Ball(146 + 6 * (k & 1), M - 26 + 13 * k, lead, 40, 0.15f);
                return net.Draw(r, size, size, 1.1f, 1, worn * 0.27f);
            }
            // In the air its mouth is open the way it goes and the rest streams after; down, its rim lies as it fell.
            (float X, float Y) At(float u, float v)
            {
                float far = Math.Min(1, (float)Math.Sqrt(u * u + v * v)), k = far < 0.001f ? 0 : (float)Math.Sin(far * Math.PI / 2) / far;
                u *= k;
                v *= k;
                if (one == NetFlies) return (M - 10 + 62 * u + 34 * (u * u + v * v), M + 74 * v);
                float ragged = one == NetFallen ? 1 + 0.06f * far * (float)Math.Sin(Math.Atan2(v, u) * 5) - 0.06f * far : 1;
                return (M + R * u * ragged, M + R * v * ragged);
            }
            const int Half = 5;
            for (int i = -2 * Half; i <= 2 * Half; i++)
                for (int j = -2 * Half; j <= 2 * Half; j++)
                {
                    if ((i + j & 1) != 0) continue;
                    float u = i / 8f, v = j / 8f;
                    if (u * u + v * v > 1) continue;
                    var (ax, ay) = At(u, v);
                    for (int k = -1; k < 2; k += 2)
                    {
                        float u2 = (i + 1) / 8f, v2 = (j + k) / 8f, far = (float)Math.Sqrt(u2 * u2 + v2 * v2);
                        if (far > 1) { u2 /= far; v2 /= far; }
                        var (bx, by) = At(u2, v2);
                        net.Limb(ax, ay, thin, bx, by, thin, 0, 0.16f);
                    }
                    if (i <= 0 && u * u + v * v > 0.7f)
                    {
                        float far = (float)Math.Sqrt(u * u + v * v);
                        var (bx, by) = At(u / far, v / far);
                        net.Limb(ax, ay, thin, bx, by, thin, 0, 0.1f);
                    }
                    if (scale > 0.4f) net.Ball(ax, ay, thin * 1.7f, 3, 0.35f);
                }
            const int Rim = 24;
            for (int i = 0; i < Rim; i++)
            {
                double a = Math.PI * 2 * i / Rim, b = Math.PI * 2 * (i + 1) / Rim;
                var (ax, ay) = At((float)Math.Cos(a), (float)Math.Sin(a));
                var (bx, by) = At((float)Math.Cos(b), (float)Math.Sin(b));
                net.Limb(ax, ay, cord, bx, by, cord, 8, i % 2 == 0 ? 0.16f : -0.04f);
                if (i % 2 == 0) net.Of(iron).Ball(ax, ay, lead, 14, 0.12f).Of(null);
            }
            if (one == NetFlies) HunterCord(net, 24, M, 4, M + 6, cord, 0);
            return net.Draw(r, size, size, 1.1f, 1, worn * 0.27f);
        }

        // A stake cut to a point, briar wound up it. One: 0 to 3 which; + 4 shod with iron.
        static PixelImage HunterDrawStake(Rgba[] r, int size, int one, int worn)
        {
            var stake = new FxSculpture(size / 208f);
            int look = one & 3, wide = Math.Max(4, 2 * (size * 44 / 208));
            const float M = 44;
            float lean = look == 0 ? 2 : look == 1 ? -4 : look == 2 ? 5 : -1;
            stake.Limb(M, 200, 14, M + lean, 52, 11.5f, 0, -0.06f);
            // Bark left on it in strips, and the pale cut faces of the point.
            for (int k = 0; k < 4; k++) stake.Limb(M - 6 + 4 * k, 190 - 9 * k, 1.8f, M - 6 + 4 * k + lean * 0.7f, 76 + 8 * k, 1.4f, 14, k % 2 == 0 ? 0.24f : -0.2f);
            if ((one & 4) != 0)
            {
                stake.Of(HunterIronWork).Limb(M + lean, 60, 14, M + lean, 46, 13, 6, 0).Limb(M + lean, 48, 12, M + lean, 4, 0.6f, 6, 0.28f).Of(null);
            }
            else stake.Limb(M + lean, 54, 11.5f, M + lean, 4, 0.6f, 6, 0.42f).Plate(18, 0.5f, M + lean + 1, 10, M + lean + 10, 54, M + lean + 2, 60);
            float px = 0, py = 0;
            for (int i = 0; i <= 18; i++)
            {
                float a = i * 0.85f + look, x = M + lean * i / 18f + (float)Math.Sin(a) * 15, y = 188 - i * 6.6f, z = (float)Math.Cos(a) * 16;
                if (i > 0 && z > -8) stake.Limb(px, py, 3.2f, x, y, 3.2f, z + 6, -0.12f);
                if (i % 2 == 1 && z > -4) HunterTooth(stake, x, y, x + ((i & 2) == 0 ? 15 : -15), y - 9, 3.6f, z + 8);
                px = x;
                py = y;
            }
            for (int k = 0; k < 3; k++) stake.Limb(M - 13, 138 + k * 7, 3.6f, M + 13, 136 + k * 7, 3.6f, 22, k == 1 ? 0.3f : 0.12f);
            return stake.Draw(r, wide, size, 0.86f, 1, worn * 0.27f);
        }

        // ---- the hunt ----

        // A hound at full stretch, giving tongue, iron at its throat. One: 0 to 3 of its stride; + 4 running left.
        static PixelImage HunterDrawHound(Rgba[] r, int size, int one, int worn)
        {
            var hound = new FxSculpture(size / 136f);
            var iron = HunterIronWork;
            int step = one & 3;
            bool left = (one & 4) != 0;
            float bob = step == 0 ? 3 : step == 2 ? -3 : 0;
            void L(float x0, float y0, float r0, float x1, float y1, float r1, float z, float light) => hound.Limb(left ? 136 - x0 : x0, y0, r0, left ? 136 - x1 : x1, y1, r1, z, light);
            // Feet: the near front, the far front, the near hind, the far hind.
            var feet = step == 0 ? new[] { (70f, 78f), (80f, 80f), (62f, 80f), (52f, 78f) }
                : step == 1 ? new[] { (112f, 62f), (106f, 70f), (32f, 82f), (24f, 80f) }
                : step == 2 ? new[] { (124f, 66f), (117f, 74f), (8f, 66f), (14f, 75f) }
                : new[] { (100f, 82f), (90f, 82f), (34f, 66f), (26f, 60f) };
            for (int k = 0; k < 4; k++)
            {
                bool front = k < 2, far = (k & 1) == 1;
                float fx = feet[k].Item1, fy = feet[k].Item2, hx = front ? 86 : 38, hy = (front ? 50 : 46) + bob, kx = (hx + fx) / 2 + (front ? 4 : -7), ky = (hy + fy) / 2 + (front ? 2 : -2);
                L(hx, hy, front ? 7.5f : 9, kx, ky, 4.4f, far ? -20 : 16, far ? -0.3f : 0);
                L(kx, ky, 4.2f, fx, fy, 2.6f, far ? -20 : 16, far ? -0.3f : 0.05f);
                L(fx, fy, 3, fx + 5, fy + 0.5f, 2.2f, far ? -20 : 16, far ? -0.2f : 0.12f);
            }
            L(84, 42 + bob, 14, 58, 38 + bob, 10, 0, 0);
            L(58, 38 + bob, 10, 38, 40 + bob, 12, 0, 0.02f);
            L(28, 36 + bob, 4, 10, 20 + bob, 1.4f, -4, 0.14f);
            L(90, 36 + bob, 9.5f, 104, 24 + bob, 7.5f, 4, 0.04f);
            // The head up, the jaws wide.
            L(107, 20 + bob, 9.5f, 107, 20 + bob, 9.5f, 10, 0.06f);
            L(112, 19 + bob, 6.4f, 128, 14 + bob, 3.8f, 12, 0.12f);
            L(110, 27 + bob, 4.4f, 124, 28 + bob, 2.4f, 8, -0.1f);
            L(103, 16 + bob, 4, 93, 24 + bob + 2 * step, 6.4f, 22, -0.18f);
            hound.Of(iron);
            for (int k = 0; k < 4; k++) L(92 + k * 3.4f, 24 + bob + 4.6f * k, 3, 92 + k * 3.4f, 24 + bob + 4.6f * k, 3, 24, 0.15f);
            L(90, 22 + bob, 2.4f, 85, 16 + bob, 0.4f, 20, 0.4f);
            L(103, 40 + bob, 2.4f, 106, 47 + bob, 0.4f, 24, 0.4f);
            L(112, 16 + bob, 2.2f, 112, 16 + bob, 2.2f, 34, 1);
            for (int k = 0; k < 3; k++) L(117 + 4 * k, 20 + bob - k, 1.5f, 117.5f + 4 * k, 24 + bob - k, 0.3f, 24, 0.7f);
            return hound.Draw(r, size, 2 * (size * 44 / 136), 1.1f, 1, worn * 0.27f);
        }

        // The horn, its bell up to the right. One: 1 as it is blown; + 4 the other way about.
        static PixelImage HunterDrawHorn(Rgba[] r, int size, int one, int worn)
        {
            var horn = new FxSculpture(size / 208f);
            var iron = HunterIronWork;
            bool left = (one & 4) != 0, blown = (one & 1) != 0;
            float X(float x) => left ? 208 - x : x;
            var way = new (float X, float Y, float R)[] { (18, 40, 3.4f), (24, 62, 5.4f), (40, 86, 8.4f), (64, 104, 12), (94, 110, 16), (124, 100, 20.5f), (148, 78, 25), (164, 48, 30) };
            for (int i = 1; i < way.Length; i++)
            {
                horn.Limb(X(way[i - 1].X), way[i - 1].Y, way[i - 1].R, X(way[i].X), way[i].Y, way[i].R, i, i % 2 == 0 ? 0.04f : -0.04f);
                if (i > 1 && i % 2 == 0)
                {
                    // Iron bands across it.
                    float dx = way[i].X - way[i - 1].X, dy = way[i].Y - way[i - 1].Y, n = (float)Math.Sqrt(dx * dx + dy * dy), w = way[i].R * 1.02f;
                    horn.Of(iron).Limb(X(way[i].X - dy / n * w), way[i].Y + dx / n * w, 4.2f, X(way[i].X + dy / n * w), way[i].Y - dx / n * w, 4.2f, way[i].R * 0.6f + 6, 0.12f).Of(null);
                }
            }
            horn.Of(iron).Limb(X(18), 40, 5, X(16), 28, 6.4f, 8, 0.2f).Of(null);
            // The mouth of it, dark, or full of what it sounds; and the lip round it.
            var mouth = new float[24];
            float mx = 171, my = 33;
            for (int i = 0; i < 12; i++)
            {
                double a = Math.PI * i / 6;
                float a1 = (float)Math.Cos(a) * 33, b1 = (float)Math.Sin(a) * 15;
                mouth[2 * i] = X(mx + a1 * 0.86f + b1 * 0.5f);
                mouth[2 * i + 1] = my + a1 * 0.5f - b1 * 0.86f;
            }
            horn.Plate(40, blown ? 1.08f : 0.08f, mouth);
            horn.Of(iron);
            for (int i = 0; i < 12; i++) horn.Limb(mouth[2 * i], mouth[2 * i + 1], 3.6f, mouth[(2 * i + 2) % 24], mouth[(2 * i + 3) % 24], 3.6f, 44, 0.2f);
            horn.Of(null);
            // The cord it hangs by.
            float px = X(30), py = 72;
            for (int i = 1; i <= 8; i++)
            {
                float u = i / 8f, x = X(30 + 112 * u), y = 72 + 20 * u + 44 * (float)Math.Sin(u * Math.PI);
                HunterCord(horn, px, py, x, y, 3.4f, -20);
                px = x;
                py = y;
            }
            return horn.Draw(r, size, size * 152 / 208, 1.1f, 1, worn * 0.27f);
        }

        // The print of something large: a pad, four toes and their claws.
        static PixelImage HunterDrawPaw(Rgba[] r, int size, int worn)
        {
            var paw = new FxSculpture(size / 208f);
            const float M = 104;
            paw.Pair(M, 84, 138, 27, 66, 156, 20, 0, 0.14f).Limb(M, 124, 27, M, 150, 30, 1, 0.16f);
            paw.Pair(M, 84, 72, 15, 82, 56, 13, 0, 0.22f).Pair(M, 46, 98, 14, 40, 82, 12, 0, 0.2f);
            paw.PlatePair(M, 4, 0.9f, 75, 36, 79, 6, 89, 36).PlatePair(M, 4, 0.9f, 27, 66, 20, 38, 40, 60);
            return paw.Draw(r, size, size, 1.1f, 1, worn * 0.27f, 0.8f);
        }

        static PixelImage HunterDrawScrap(Rgba[] r, int size, int one, int worn)
        {
            var bit = new FxSculpture(size / 32f);
            if (one == ScrapTooth) HunterTooth(bit.Of(HunterIronWork), 7, 16, 31, 16, 7, 0);
            else if (one == ScrapLink)
            {
                bit.Of(HunterIronWork);
                for (int i = 0; i < 10; i++)
                {
                    double a = Math.PI * i / 5, b = Math.PI * (i + 1) / 5;
                    bit.Limb(16 + 12 * (float)Math.Cos(a), 16 + 7 * (float)Math.Sin(a), 3, 16 + 12 * (float)Math.Cos(b), 16 + 7 * (float)Math.Sin(b), 3, 0, 0.1f);
                }
            }
            else if (one == ScrapRope)
            {
                HunterCord(bit, 5, 18, 22, 14, 4, 0);
                for (int k = -1; k < 2; k++) bit.Limb(22, 14, 1.6f, 30, 12 + 6 * k, 0.8f, 2, 0.35f);
            }
            else for (int k = -2; k < 3; k++) bit.Limb(6, 16 + k, 2.6f, 27, 16 + 4.5f * k, 0.7f, k, 0.05f + 0.12f * (k & 1));
            return bit.Draw(r, size, size, 1.1f, 0.8f, worn * 0.27f);
        }

        // The straw man that is dressed as its maker, a bell at its neck. One: 0 to 2 where the bell hangs.
        static PixelImage HunterDrawStraw(Rgba[] r, int size, int one, int worn)
        {
            var man = new FxSculpture(size / 160f);
            var iron = HunterIronWork;
            var straw = Ramp5(FxRamp.Gold);
            const float M = 80;
            man.Limb(M, 100, 4.6f, M, 204, 5.4f, -20, -0.1f).Limb(8, 82, 4, 152, 78, 4, -14, 0);
            // Straw out of the sleeves, the neck and the hem.
            man.Of(straw);
            for (int k = -2; k < 3; k++)
            {
                man.Pair(M, 32, 82 + k, 2.4f, 10, 86 + 6 * k, 0.7f, -6 + k, 0.12f * (k & 1));
                man.Limb(M + 9 * k, 146, 3, M + 14 * k, 172 - 3 * Math.Abs(k), 0.8f, -6 + k, 0.12f * (k & 1));
                man.Limb(M + 5 * k, 60, 2.2f, M + 11 * k, 70, 0.7f, 18, 0.1f);
            }
            man.Of(null);
            man.Limb(M, 82, 20, M, 142, 22, 0, -0.08f).Pair(M, 62, 82, 12, 34, 82, 10, -2, 0);
            man.PlatePair(M, 14, 0.62f, 58, 150, 66, 168, 74, 150).PlatePair(M, 14, 0.4f, 74, 150, 79, 164, 80, 150);
            man.Limb(58, 120, 3.4f, 102, 120, 3.4f, 22, 0.3f);
            // The sack of its head, two crosses and a row of stitches, and the eared pelt over it.
            man.Limb(M, 42, 19, M, 50, 17, 8, 0.18f);
            man.Limb(M - 22, 30, 9, M + 22, 30, 9, 16, -0.1f).Limb(M, 24, 20, M, 24, 20, 10, -0.06f);
            man.PlatePair(M, 20, 0.5f, 56, 24, 56, 0, 73, 14).PlatePair(M, 24, 0.18f, 60, 20, 60, 8, 69, 15);
            man.Of(iron);
            for (int side = -1; side < 2; side += 2) man.Limb(M + side * 8 - 3, 43, 1.2f, M + side * 8 + 3, 49, 1.2f, 32, -0.5f).Limb(M + side * 8 + 3, 43, 1.2f, M + side * 8 - 3, 49, 1.2f, 32, -0.5f);
            man.Limb(M - 8, 57, 1, M + 8, 57, 1, 32, -0.5f).Of(straw);
            float swing = one == 1 ? -13 : one == 2 ? 13 : 0;
            man.Of(straw).Limb(M, 74, 3, M + swing * 0.5f, 82, 4, 34, 0.1f).Limb(M + swing * 0.5f, 84, 7, M + swing, 102, 13, 30, 0.12f).Limb(M + swing - 14, 105, 3.4f, M + swing + 14, 105, 3.4f, 38, 0.35f).Ball(M + swing * 1.4f, 110, 4.6f, 28, -0.2f);
            return man.Draw(r, size, size * 208 / 160, 0.94f, 1, worn * 0.27f);
        }
    }
}
