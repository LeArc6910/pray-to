using System;

namespace Game.Client
{
    // The necromancer's great shapes (Docs/PlayerMotion.md 4): the reaper in its cowl, the king of the dead, a hand and a
    // rib of bone as tall as a house, a skull, ranks of the risen, the scythe and the track it leaves, a ring of wailing
    // souls, and the floor broken open over a grave.
    static partial class SkillFxArt
    {
        // Frames: one of these, then which of its poses or variants (0 to 7), how far worn (0 to 3) and how deep it still
        // stands in the earth (0 out, 7 all but in).
        public const int DeathReaper = 0, DeathKing = 256, DeathHand = 512, DeathSkull = 768, DeathRib = 1024, DeathRank = 1280, DeathScythe = 1536, DeathTrack = 1792, DeathSouls = 2048, DeathGrave = 2304;

        // The reaper's poses, and the king's.
        public const int ReaperLifts = 0, ReaperLeft = 1, ReaperRight = 2, ReaperOpen = 3, KingCalls = 0, KingSlams = 1;

        public static int DeathFrame(int kind, int variant, int worn = 0, int sunk = 0) =>
            kind >= PaintReaper ? kind + 32 * (variant & 127) + 4 * Math.Clamp(sunk, 0, 7) + Math.Clamp(worn, 0, 3) : kind + (variant & 7) + 8 * Math.Clamp(worn, 0, 3) + 32 * Math.Clamp(sunk, 0, 7);

        // How tall a piece is that is this wide, all of it out of the earth.
        public static int DeathHeight(int kind, int width) => kind >= PaintReaper ? PaintHeight(kind, width) :
            2 * (int)(width * (kind == DeathReaper ? 0.86f : kind == DeathKing ? 0.8f : kind == DeathHand ? 1.36f : kind == DeathSkull ? 1.3f : kind == DeathRib ? 1.5f : kind == DeathRank ? 0.5f : 1) / 2);

        static partial void NecromancerArt(ref PixelImage image, Rgba[] r, int size, int frame)
        {
            if (frame >= PaintReaper)
            {
                image = PaintedDeath(r, size, frame);
                return;
            }
            int kind = frame & ~255, variant = frame & 7, worn = frame >> 3 & 3, sunk = frame >> 5 & 7, height = DeathHeight(kind, size);
            image = kind == DeathReaper ? Reaper(r, size, height, variant, worn)
                : kind == DeathKing ? King(r, size, height, variant, worn)
                : kind == DeathHand ? GreatHand(r, size, height, variant, worn)
                : kind == DeathSkull ? GreatSkull(r, size, height, variant, worn)
                : kind == DeathRib ? GreatRib(r, size, height, variant, worn)
                : kind == DeathRank ? Rank(r, size, height, variant, worn)
                : kind == DeathScythe ? Scythe(r, size, variant, worn)
                : kind == DeathTrack ? Track(r, size, variant, worn)
                : kind == DeathSouls ? SoulRing(r, size, variant, worn)
                : Grave(r, size, variant, worn);
            image = Sunk(image, sunk);
        }

        // What is still in the earth is not seen.
        static PixelImage Sunk(PixelImage image, int sunk)
        {
            if (sunk == 0) return image;
            var up = new PixelImage(image.Width, Math.Max(2, 2 * (image.Height * (8 - sunk) / 16)));
            for (int y = 0; y < up.Height; y++) for (int x = 0; x < image.Width; x++) up[x, y] = image[x, y];
            return up;
        }

        // Bone is ivory whatever colour burns round it, unless what is asked for is a colour of sickness or a curse.
        static Rgba[] BoneOf() => Ramp5(FxRamp.Dust);

        // A skull with its middle at (m, y), s its half width: pits with a light in them, a nose, teeth, a jaw hung open by `agape`.
        static void Skull(FxSculpture body, Rgba[] bone, Rgba[] fire, float m, float y, float s, float agape, float z)
        {
            body.Of(bone);
            body.Limb(m, y - 0.32f * s, 0.98f * s, m, y - 0.1f * s, 0.9f * s, z, 0.04f);
            body.Pair(m, m - 0.62f * s, y + 0.34f * s, 0.3f * s, m - 0.4f * s, y + 0.66f * s, 0.26f * s, z + 0.32f * s, 0.05f);
            body.Limb(m - 0.2f * s, y + 0.72f * s, 0.34f * s, m + 0.2f * s, y + 0.72f * s, 0.34f * s, z + 0.3f * s, 0.06f);
            // The brow over the pits.
            body.Pair(m, m - 0.72f * s, y - 0.08f * s, 0.17f * s, m - 0.16f * s, y + 0.06f * s, 0.15f * s, z + 0.75f * s, 0.2f);
            body.Pair(m, m - 0.46f * s, y + 0.2f * s, 0.29f * s, m - 0.38f * s, y + 0.27f * s, 0.29f * s, z + 0.7f * s, -1.4f);
            body.Plate(z + 0.95f * s, -0.3f, m, y + 0.36f * s, m - 0.15f * s, y + 0.62f * s, m - 0.03f * s, y + 0.58f * s, m + 0.03f * s, y + 0.58f * s, m + 0.15f * s, y + 0.62f * s);
            body.Of(fire).Pair(m, m - 0.42f * s, y + 0.25f * s, Math.Max(1.2f, 0.09f * s), m - 0.35f * s, y + 0.28f * s, Math.Max(1.1f, 0.08f * s), z + 1.1f * s, 0.7f).Of(bone);
            // The jaw, and what is behind it when it hangs.
            float drop = agape * 0.5f * s, lip = y + 0.98f * s;
            if (agape > 0) body.Plate(z + 0.28f * s, -0.4f, m - 0.44f * s, lip - 0.08f * s, m + 0.44f * s, lip - 0.08f * s, m + 0.4f * s, lip + drop + 0.1f * s, m - 0.4f * s, lip + drop + 0.1f * s);
            body.Pair(m, m - 0.62f * s, y + 0.62f * s, 0.15f * s, m - 0.44f * s, lip + 0.2f * s + drop, 0.17f * s, z + 0.2f * s, -0.05f);
            body.Limb(m - 0.34f * s, lip + 0.26f * s + drop, 0.21f * s, m + 0.34f * s, lip + 0.26f * s + drop, 0.21f * s, z + 0.36f * s, 0.02f);
            for (int i = 0; i < 5; i++)
            {
                float x = m + (i - 2) * 0.17f * s, w = 0.065f * s;
                body.Plate(z + 0.8f * s, 1, x - w, lip - 0.12f * s, x + w, lip - 0.12f * s, x + w * 0.8f, lip + 0.07f * s, x - w * 0.8f, lip + 0.07f * s);
                body.Plate(z + 0.78f * s, 0.85f, x - w * 0.8f, lip + 0.05f * s + drop, x + w * 0.8f, lip + 0.05f * s + drop, x + w, lip + 0.22f * s + drop, x - w, lip + 0.22f * s + drop);
            }
            body.Plate(z + 0.7f * s, -0.3f, m - 0.45f * s, lip - 0.02f * s, m + 0.45f * s, lip - 0.02f * s, m + 0.42f * s, lip + 0.1f * s, m - 0.42f * s, lip + 0.1f * s);
            body.Of(null);
        }

        // A bone with its knuckles.
        static void Long(FxSculpture body, float x0, float y0, float x1, float y1, float thick, float z, float light = 0) =>
            body.Limb(x0, y0, thick * 0.72f, x1, y1, thick * 0.62f, z, light).Ball(x0, y0, thick, z + 1, light + 0.06f).Ball(x1, y1, thick * 0.9f, z + 1, light + 0.06f);

        // Fingers of bone from the wrist at (x, y) along `way` (degrees, down is 90), s the length of a palm; curl closes them.
        static void Claw(FxSculpture body, float x, float y, float way, float s, float curl, int side, float z)
        {
            float Cos(float a) => (float)Math.Cos(a * Math.PI / 180);
            float Sin(float a) => (float)Math.Sin(a * Math.PI / 180);
            for (int i = 0; i < 5; i++)
            {
                bool thumb = i == 4;
                float a = way + (thumb ? side * 58 : (i - 1.5f) * 19), thick = 0.13f * s, length = s * (thumb ? 0.5f : 0.85f - 0.06f * Math.Abs(i - 1.5f)), px = x, py = y;
                for (int k = 0; k < (thumb ? 3 : 4); k++)
                {
                    float qx = px + Cos(a) * length, qy = py + Sin(a) * length;
                    Long(body, px, py, qx, qy, thick, z + k * 2 * curl, 0.05f);
                    px = qx;
                    py = qy;
                    a += side * curl * (thumb ? -34 : 52);
                    length *= k == 0 ? 0.62f : 0.82f;
                    thick *= 0.86f;
                }
            }
        }

        // The scythe about its middle (x, y), its head along `way`, the blade hooked over to `side`.
        static void ScytheOn(FxSculpture body, Rgba[] steel, float x, float y, float way, float length, float blade, int side, float z)
        {
            float cos = (float)Math.Cos(way * Math.PI / 180), sin = (float)Math.Sin(way * Math.PI / 180);
            (float X, float Y) At(float u, float v) => (x + cos * u - sin * v * side, y + sin * u + cos * v * side);
            // The snath: crooked wood, bound with bone.
            var last = At(-0.5f * length, 0.03f * length);
            for (int i = 1; i <= 8; i++)
            {
                float k = i / 8f;
                var to = At((k - 0.5f) * length, 0.03f * length * (float)Math.Cos(k * 7));
                body.Of(steel).Limb(last.X, last.Y, 3, to.X, to.Y, 3, z, i % 3 == 0 ? 0.24f : -0.3f);
                last = to;
            }
            // The blade: a dark back and a pale edge running out to one point.
            (float X, float Y) Back(float k) => At(0.5f * length + 0.2f * blade * (float)Math.Sin(k * 2.4f) - 0.5f * blade * k * k, blade * k - 0.08f * blade);
            (float X, float Y) Edge(float k, float share)
            {
                var b = Back(k);
                float wide = 0.27f * blade * (float)Math.Pow(1 - k, 0.62f) * share;
                return (b.X - cos * wide, b.Y - sin * wide);
            }
            for (int i = 0; i < 12; i++)
            {
                float k = i / 12f, q = (i + 1.02f) / 12;
                var a = Back(k);
                var b = Back(Math.Min(1, q));
                var c = Edge(Math.Min(1, q), 0.5f);
                var d = Edge(k, 0.5f);
                var e = Edge(Math.Min(1, q), 1);
                var f = Edge(k, 1);
                body.Plate(z + 5, 0.34f + 0.2f * k, a.X, a.Y, b.X, b.Y, c.X, c.Y, d.X, d.Y);
                body.Plate(z + 5, 1.1f, d.X, d.Y, c.X, c.Y, e.X, e.Y, f.X, f.Y);
            }
            var head = At(0.5f * length, 0);
            body.Ball(head.X, head.Y, 0.045f * blade + 2, z + 8, 0.2f).Of(null);
        }

        // The reaper from the waist up: a tall cowl with nothing in it but a skull, a cloak in rags, ribs where it hangs open.
        static PixelImage Reaper(Rgba[] r, int width, int height, int pose, int worn)
        {
            const float M = 112;
            var bone = BoneOf();
            var body = new FxSculpture(width / 224f).At(0, 34);
            // The cloak: long folds hanging out from the shoulders, ends torn.
            for (int i = 0; i < 11; i++)
            {
                float a = (i - 5) / 5f, foot = 158 - 22 * Noise(i, 3, 261) - 10 * Math.Abs(a);
                body.Limb(M + a * 40, 66 + 8 * Math.Abs(a), 13, M + a * 70, 112, 13, -22, i % 2 == 0 ? -0.46f : -0.3f);
                body.Limb(M + a * 70, 112, 13, M + a * 84 + 5 * (Noise(i, 5, 261) - 0.5f), foot, 3, -22, i % 2 == 0 ? -0.46f : -0.3f);
            }
            body.Pair(M, 100, 62, 18, 66, 76, 14, -4, -0.3f);
            // What hangs open: the breastbone and the ribs.
            body.Plate(0, -0.4f, M - 22, 66, M + 22, 66, M + 19, 128, M, 146, M - 19, 128);
            body.Of(bone);
            body.Limb(M, 74, 3.6f, M, 112, 2.8f, 12, 0.05f);
            for (int i = 0; i < 5; i++) body.Pair(M, M - 2, 78 + i * 8, 2.2f, M - 19 + i, 83 + i * 9, 2.7f, 10, 0.02f - 0.05f * i);
            for (int i = 0; i < 4; i++) body.Ball(M, 119 + i * 6.5f, 3.8f, 8, -0.05f * i);
            body.Of(null);
            // The cowl: a hollow, a thick lip round it, the peak fallen a little to one side.
            body.Limb(M, 42, 25, M, 54, 23, -2, -0.9f);
            float hx = 0, hy = 0;
            for (int i = 0; i <= 16; i++)
            {
                double a = Math.PI * (1.36 - 1.72 * i / 16);
                float x = M + (float)Math.Cos(a) * 27, y = 40 - (float)Math.Sin(a) * 32;
                if (i > 0) body.Limb(hx, hy, 8.5f, x, y, 8.5f, 16, -0.16f);
                hx = x;
                hy = y;
            }
            body.Limb(M, 12, 14, M + 7, -4, 7, 6, -0.12f).Limb(M + 7, -4, 7, M + 20, -13, 1.4f, 6, -0.05f);
            body.Pair(M, 88, 60, 9, 100, 78, 6, 15, -0.12f);
            Skull(body, bone, r, M, 41, 17.5f, pose == ReaperOpen ? 0.9f : pose == ReaperLifts ? 0 : 0.7f, 4);
            // Sleeves wide as sacks, the arm of bone coming out of each.
            void Arm(float sx, float sy, float ex, float ey, float gx, float gy, float way, float curl, int side)
            {
                body.Limb(sx, sy, 12, ex, ey, 10, 2, -0.26f).Limb(ex, ey, 10, ex + (gx - ex) * 0.42f, ey + (gy - ey) * 0.42f, 14, 6, -0.2f);
                body.Limb(ex, ey + 6, 9, ex + (gx - ex) * 0.3f, ey + (gy - ey) * 0.3f + 27, 1.5f, 3, -0.34f);
                body.Of(bone);
                Long(body, ex + (gx - ex) * 0.3f, ey + (gy - ey) * 0.3f - 3, gx, gy - 1.5f, 3.6f, 20, 0.04f);
                Long(body, ex + (gx - ex) * 0.3f, ey + (gy - ey) * 0.3f + 4, gx, gy + 2, 3.2f, 19, -0.06f);
                Claw(body, gx, gy, way, 15, curl, side, 34);
                body.Of(null);
            }
            switch (pose)
            {
                case ReaperOpen:
                    Arm(64, 76, 36, 92, 24, 58, -112, 0.35f, 1);
                    Arm(160, 76, 188, 92, 200, 58, -68, 0.35f, -1);
                    break;
                case ReaperLifts:
                    // Held upright before one shoulder, the blade over all of it.
                    ScytheOn(body, r, 180, 66, -94, 164, 116, -1, 24);
                    Arm(160, 76, 190, 92, 182, 50, -170, 1, -1);
                    Arm(64, 76, 74, 112, 164, 104, -20, 1, 1);
                    break;
                default:
                {
                    // Swept across: the arms both to one side, the blade out past it and low.
                    bool left = pose == ReaperLeft;
                    float F(float x) => left ? x : 2 * M - x;
                    ScytheOn(body, r, F(104), 82, left ? 164 : 16, 146, 78, left ? -1 : 1, 24);
                    Arm(F(64), 76, F(40), 78, F(70), 93, left ? 60 : 120, 1, left ? 1 : -1);
                    Arm(F(160), 76, F(168), 104, F(126), 77, left ? 170 : 10, 1, left ? -1 : 1);
                    break;
                }
            }
            return body.Draw(r, width, height, 0.72f, 1, worn * 0.27f, 0.95f, r);
        }

        // The king of the dead from the hips up: bare bone, a crown grown out of the skull, a mantle in rags.
        static PixelImage King(Rgba[] r, int width, int height, int pose, int worn)
        {
            const float M = 112;
            var bone = BoneOf();
            var body = new FxSculpture(width / 224f).At(0, 22);
            for (int i = 0; i < 9; i++)
            {
                float a = (i - 4) / 4f;
                body.Limb(M + a * 46, 62, 12, M + a * 62, 104, 13, -30, i % 2 == 0 ? -0.5f : -0.36f).Limb(M + a * 62, 104, 13, M + a * 70, 142 + 10 * Noise(i, 7, 262), 3, -30, i % 2 == 0 ? -0.5f : -0.36f);
            }
            body.Of(bone);
            // The spine, the cage of ribs with the dark between them, the hips.
            for (int i = 0; i < 12; i++) body.Limb(M - 3, 60 + i * 8.4f, 4.6f, M + 3, 60 + i * 8.4f, 4.6f, -8, -0.1f);
            body.Limb(M, 66, 5, M, 98, 3.8f, 26, 0.08f);
            for (int i = 0; i < 6; i++)
            {
                float wide = 34 + 7 * (float)Math.Sin((i + 1) * 0.62f), y = 66 + i * 8.6f, px = M - 3, py = y;
                for (int k = 1; k <= 5; k++)
                {
                    double a = k / 5f * Math.PI * 0.62f;
                    float x = M - 3 - wide * (float)Math.Sin(a), q = y - 5 + 12 * (1 - (float)Math.Cos(a)) + k;
                    body.Pair(M, px, py, 3.2f, x, q, 3.4f, 20 - k * 4, 0.04f - 0.03f * i);
                    px = x;
                    py = q;
                }
            }
            body.Pair(M, M - 5, 141, 7, M - 34, 132, 9, 4, -0.1f);
            // Collar bones and the plates of the shoulders, spiked.
            body.Pair(M, M - 4, 63, 4, 66, 55, 5, 28, 0.1f);
            body.Pair(M, 62, 58, 13, 54, 62, 11, 22, 0.04f);
            for (int i = 0; i < 3; i++) body.Pair(M, 64 - i * 8, 50 + i * 4, 4.4f, 56 - i * 13, 30 + i * 9, 0.8f, 16, 0.12f);
            // The crown.
            for (int i = 0; i < 7; i++)
            {
                float a = (i - 3) / 3f, high = 25 - 8 * Math.Abs(a) + (i % 2 == 0 ? 0 : -8);
                body.Limb(M + a * 17, 14 + 4 * Math.Abs(a), 4, M + a * 27, 12 - high, 0.8f, 18, 0.16f);
            }
            body.Of(r).Limb(M - 18, 18, 3.4f, M + 18, 18, 3.4f, 34, 0.2f).Of(null);
            Skull(body, bone, r, M, 34, 21, pose == KingSlams ? 1 : 0.35f, 18);
            body.Of(bone);
            for (int side = -1; side <= 1; side += 2)
            {
                float F(float x) => side < 0 ? x : 2 * M - x;
                if (pose == KingSlams)
                {
                    Long(body, F(54), 62, F(30), 98, 7, 14);
                    Long(body, F(29), 100, F(35), 134, 5, 30, 0.04f);
                    Long(body, F(36), 98, F(43), 133, 4.2f, 28, -0.08f);
                    Claw(body, F(39), 136, 90, 17, 0.25f, side < 0 ? -1 : 1, 40);
                }
                else
                {
                    Long(body, F(54), 62, F(28), 74, 7, 14);
                    Long(body, F(27), 74, F(26), 36, 5, 22, 0.04f);
                    Long(body, F(34), 72, F(33), 36, 4.2f, 20, -0.08f);
                    Claw(body, F(29), 33, side < 0 ? -98 : -82, 17, 0.3f, side < 0 ? 1 : -1, 26);
                }
            }
            return body.Draw(r, width, height, 0.74f, 1, worn * 0.27f, 0.95f, r);
        }

        // A hand standing up out of the floor on its forearm. Variant 0 open, 1 clawing, 2 a fist; +4 the other hand.
        static PixelImage GreatHand(Rgba[] r, int width, int height, int variant, int worn)
        {
            const float M = 50;
            bool other = (variant & 4) != 0;
            int pose = variant & 3;
            float F(float x) => other ? 100 - x : x;
            int side = other ? -1 : 1;
            var body = new FxSculpture(width / 100f).Of(BoneOf());
            Long(body, F(42), 136, F(43), 99, 6.6f, 0);
            Long(body, F(58), 138, F(56), 100, 5.4f, -2, -0.08f);
            for (int i = 0; i < 6; i++) body.Ball(F(M + (i % 3 - 1) * 9), 94 - (i / 3) * 7, 5.8f, 6, i % 2 == 0 ? -0.06f : 0.06f);
            float[] reach = { 0.86f, 1, 0.96f, 0.78f };
            for (int i = 0; i < 4; i++)
            {
                float a = (i - 1.5f) * (pose == 0 ? 15 : pose == 1 ? 12 : 6) * (float)Math.PI / 180, sin = (float)Math.Sin(a), cos = (float)Math.Cos(a), x = M + (i - 1.5f) * 9, y = 85, l = 27 * reach[i];
                float kx = x + sin * l, ky = y - cos * l;
                Long(body, F(x), y, F(kx), ky, 5, 8, 0.02f);
                if (pose == 2)
                {
                    // Folded down over the palm.
                    Long(body, F(kx), ky, F(kx - sin * 3), ky + 16, 5.4f, 22, 0.12f);
                    Long(body, F(kx - sin * 3), ky + 17, F(M + (kx - M) * 0.72f), ky + 27, 4.2f, 18, -0.08f);
                    continue;
                }
                float bend = pose == 1 ? 0.62f : 0.16f;
                for (int k = 0; k < 3; k++)
                {
                    float len = (19 - 4 * k) * reach[i] * (pose == 1 && k > 0 ? 0.85f : 1);
                    a += (pose == 1 ? (1.5f - i) * 0.1f - 0.42f * bend : (i - 1.5f) * -0.05f) * (k > 0 ? 1.6f : 0.4f);
                    float qx = kx + (float)Math.Sin(a) * len, qy = ky - (float)Math.Cos(a) * len;
                    if (k < 2) Long(body, F(kx), ky, F(qx), qy, 4.6f - 0.6f * k, 12 + k * 2, 0.06f);
                    else body.Limb(F(kx), ky, 3.6f, F(qx), qy, 0.9f, 16, 0.14f);
                    kx = qx;
                    ky = qy;
                }
            }
            // The thumb.
            float tx = M - 15, ty = 88;
            if (pose == 2)
            {
                Long(body, F(tx), ty, F(tx - 4), 72, 5, 12);
                Long(body, F(tx - 4), 72, F(M + 2), 68, 5, 30, 0.12f);
            }
            else
            {
                Long(body, F(tx), ty, F(tx - 17), 73, 5, 10);
                Long(body, F(tx - 17), 73, F(tx - 24 + (pose == 1 ? 9 : 0)), 57, 4.4f, 12, 0.06f);
                body.Limb(F(tx - 24 + (pose == 1 ? 9 : 0)), 57, 3.8f, F(tx - 24 + (pose == 1 ? 20 : -2)), 45, 0.9f, 14, 0.14f);
            }
            return body.Draw(r, width, height, 0.86f, 1, worn * 0.27f, 0.97f, r);
        }

        // A skull from the front. Variant +1 its jaw hung open, +2 horned, +4 of the colour asked for and not of bone.
        static PixelImage GreatSkull(Rgba[] r, int width, int height, int variant, int worn)
        {
            const float M = 50;
            bool horned = (variant & 2) != 0;
            var bone = (variant & 4) != 0 ? r : BoneOf();
            var body = new FxSculpture(width / 100f);
            float s = horned ? 29 : 37.5f, y = horned ? 60 : 50;
            if (horned)
            {
                body.Of(bone);
                float px = 26, py = 38;
                for (int i = 1; i <= 6; i++)
                {
                    double a = i / 6f * 2.2f;
                    float x = 26 - 21 * (float)Math.Sin(a), q = 38 - 17 * (1 - (float)Math.Cos(a)) - i * 1.2f;
                    body.Pair(M, px, py, 7.6f - i * 0.95f, x, q, 6.6f - i * 0.95f, 4, i % 2 == 0 ? -0.2f : 0.08f);
                    px = x;
                    py = q;
                }
                body.Of(null);
            }
            Skull(body, bone, r, M, y, s, (variant & 1) != 0 ? 1 : 0, 0);
            return body.Draw(r, width, height, 1, 1, worn * 0.27f, 0.96f, r);
        }

        // One rib as tall as a tree, bowed over. Variant 0 to the right, 1 to the left.
        static PixelImage GreatRib(Rgba[] r, int width, int height, int variant, int worn)
        {
            var body = new FxSculpture(width / 100f).Of(BoneOf());
            float F(float x) => (variant & 1) != 0 ? 100 - x : x;
            float px = 22, py = 152;
            for (int i = 1; i <= 12; i++)
            {
                double a = i / 12f * Math.PI * 0.78;
                float x = 62 - 48 * (float)Math.Cos(a * 0.98 - 0.52) , y = 152 - 146 * (float)Math.Sin(a * 0.72);
                body.Limb(F(px), py, 11.5f - 0.8f * (i - 1), F(x), y, 11.5f - 0.8f * i, 0, 0.02f);
                px = x;
                py = y;
            }
            return body.Draw(r, width, height, 0.88f, 1, worn * 0.27f, 0.97f, r);
        }

        // A rank of the risen: five of them with spears, shields and lit eyes. Four ways of standing.
        static PixelImage Rank(Rgba[] r, int width, int height, int variant, int worn)
        {
            var bone = BoneOf();
            var body = new FxSculpture(width / 200f);
            for (int i = 0; i < 5; i++)
            {
                float x = 28 + i * 35 + 8 * (Noise(i, variant, 263) - 0.5f), y = 30 + 12 * Noise(i, variant, 264), lean = 5 * (Noise(i, variant, 265) - 0.5f), z = (y - 30) * 4;
                int arm = (i + variant) % 3;
                body.Of(bone);
                body.Limb(x, y + 6, 2.2f, x + lean, y + 46, 2.2f, z - 3, -0.1f);
                for (int k = 0; k < 4; k++) body.Pair(x, x - 1, y + 14 + k * 5.5f, 1.5f, x - 9 + k, y + 17 + k * 5.5f, 1.8f, z, -0.03f * k);
                body.Limb(x - 11, y + 12, 3, x + 11, y + 12, 3, z + 1, 0.06f);
                body.Pair(x, x - 2, y + 45, 3, x - 7, y + 47, 3, z, -0.1f).Pair(x, x - 6, y + 47, 2.2f, x - 7, y + 72, 2, z, -0.12f);
                // What it carries.
                float sx = x + 16;
                body.Limb(x + 11, y + 12, 2.2f, sx, y + 26, 2, z + 4).Limb(x - 11, y + 12, 2.2f, x - 15, y + 28, 2, z + 4);
                if (arm == 2) body.Of(r).Limb(x - 13, y + 30, 9, x - 13, y + 32, 9, z + 8, -0.3f).Ball(x - 13, y + 31, 3, z + 18, 0.3f).Of(bone);
                body.Of(r).Limb(sx - 1.5f, y + 72, 1.4f, sx + 1, y - 18, 1.4f, z + 6, -0.24f);
                body.Plate(z + 8, 0.95f, sx + 1, y - 30, sx + 4.5f, y - 20, sx + 1, y - 14, sx - 2.5f, y - 20).Of(null);
                Skull(body, bone, r, x + lean * -0.4f, y - 1, 9, arm == 0 ? 0.8f : 0, z + 6);
            }
            return body.Draw(r, width, height, 0.7f, 1, worn * 0.27f, 0.96f, r);
        }

        // The scythe by itself, its middle the middle of the picture, its head to the right and the blade hooked down
        // (variant 0) or up (1, the way it goes round counter to the clock).
        static PixelImage Scythe(Rgba[] r, int size, int variant, int worn)
        {
            var body = new FxSculpture(size / 200f);
            ScytheOn(body, r, 88, (variant & 1) != 0 ? 128 : 72, 0, 160, 104, (variant & 1) != 0 ? -1 : 1, 0);
            return body.Draw(r, size, size, 1, 1, worn * 0.27f, 1, r);
        }

        // The track of its blade: three quarters of a turn, sharp and pale where the blade is (to the right, going counter to
        // the clock), wide and torn into faces behind it. Variant 1 goes the other way round.
        static PixelImage Track(Rgba[] r, int size, int variant, int worn)
        {
            var image = new PixelImage(size, size);
            float R = size / 2f - 1;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - R - 1) / R, v = (y + 0.5f - R - 1) / R, far = (float)Math.Sqrt(u * u + v * v);
                    if (far >= 1 || far < 0.4f) continue;
                    if ((variant & 1) != 0) v = -v;
                    // Behind is how far round from the blade, 0 to 1.
                    float behind = (float)(Math.Atan2(v, u) / (2 * Math.PI));
                    if (behind < 0) behind += 1;
                    if (behind > 0.75f) continue;
                    behind /= 0.75f;
                    float inner = 0.55f + 0.38f * behind * behind, lies = (far - inner) / (0.985f - inner);
                    if (lies < 0) continue;
                    float streak = PixelNoise.Value((int)(far * R / 2.5f), (int)(behind * 26), 266 + variant), cut = worn * 0.24f + 0.55f * behind;
                    if (streak < cut * (1.15f - 0.6f * lies)) continue;
                    float shade = 0.98f - 0.95f * lies * lies + 0.45f * behind + worn * 0.1f;
                    if (far > 0.955f) shade = 0.1f + 0.5f * behind;
                    Soft(image, x, y, Shade5(r, shade, x, y), Math.Min(1, (1.25f - behind) * (0.45f + 0.65f * lies)));
                }
            return image;
        }

        // A ring made of the dead: faces wailing one after another, each trailing the smoke it is. Worn it thins and scatters.
        static PixelImage SoulRing(Rgba[] r, int size, int variant, int worn)
        {
            var image = new PixelImage(size, size);
            float R = size / 2f, head = Math.Clamp(size * 0.055f, 3, 13);
            int count = Math.Clamp((int)(size / 22f), 5, 13);
            int way = (variant & 1) == 0 ? 1 : -1;
            void Dot(float x, float y, float rad, float shade, float alpha)
            {
                for (int j = (int)(y - rad); j <= y + rad; j++)
                    for (int i = (int)(x - rad); i <= x + rad; i++)
                    {
                        float dx = i + 0.5f - x, dy = j + 0.5f - y, far = (dx * dx + dy * dy) / (rad * rad);
                        if (far >= 1 || i < 0 || j < 0 || i >= size || j >= size || worn > 0 && PixelNoise.Value(i / 2, j / 2, 267) < worn * 0.2f) continue;
                        Soft(image, i, j, Shade5(r, shade + 0.4f * far + 0.25f * dy / rad, i, j), alpha * (1 - 0.35f * far));
                    }
            }
            for (int n = 0; n < count; n++)
            {
                double at = (n + 0.7f * Noise(n, variant, 268) + variant * 0.27f) / count * 2 * Math.PI;
                float lane = R - head * 1.3f - 0.09f * R * Noise(n, variant, 269), long_ = 5.6f / count * (0.8f + 0.5f * Noise(n, variant, 270));
                // The tail, thinning and winding in behind it.
                for (int k = 26; k >= 1; k--)
                {
                    float q = k / 26f;
                    double a = at - way * q * long_;
                    float far = lane - 0.1f * R * q + (float)Math.Sin(q * 9 + n) * head * 0.35f * q, rad = head * (0.86f - 0.74f * q);
                    if (rad >= 1) Dot(R + (float)Math.Cos(a) * far, R + (float)Math.Sin(a) * far, rad, 0.3f + 0.45f * q + 0.08f * worn, 0.95f - 0.6f * q);
                }
                float x = R + (float)Math.Cos(at) * lane, y = R + (float)Math.Sin(at) * lane;
                Dot(x, y, head, 0.02f + 0.08f * worn, 1);
                // Two pits and a mouth.
                Pit(x - head * 0.36f, y - head * 0.12f, head * 0.23f, head * 0.26f);
                Pit(x + head * 0.36f, y - head * 0.12f, head * 0.23f, head * 0.26f);
                Pit(x, y + head * 0.48f, head * 0.2f, head * 0.34f);
            }
            void Pit(float x, float y, float w, float h)
            {
                for (int j = (int)(y - h); j <= y + h; j++)
                    for (int i = (int)(x - w); i <= x + w; i++)
                        if (i >= 0 && j >= 0 && i < size && j < size && image[i, j].A > 0) image[i, j] = r[4];
            }
            return image;
        }

        // The floor broken open: cracks running out from the middle with light down in them, slabs of earth heaved up beside.
        // Worn 0 burning, to 3 all but closed.
        static PixelImage Grave(Rgba[] r, int size, int variant, int worn)
        {
            var image = new PixelImage(size, size);
            var earth = Ramp5(FxRamp.Shade);
            float R = size / 2f;
            void Crack(float x, float y, double a, float length, float wide, int n, int deep)
            {
                int steps = Math.Max(2, (int)(length / 11));
                for (int k = 0; k < steps; k++)
                {
                    a += (Noise(n * 17 + k, variant, 271) - 0.5f) * 1.5f + (k % 2 == 0 ? 0.28f : -0.28f);
                    float step = length / steps, nx = x + (float)Math.Cos(a) * step, ny = y + (float)Math.Sin(a) * step, w = wide * (1 - k / (float)steps) * (1 - worn * 0.2f);
                    for (int q = 0; q <= (int)step; q++)
                    {
                        float px = x + (nx - x) * q / step, py = y + (ny - y) * q / step;
                        for (int j = -(int)w - 2; j <= (int)w + 2; j++)
                            for (int i = -(int)w - 2; i <= (int)w + 2; i++)
                            {
                                int ix = (int)px + i, iy = (int)py + j;
                                if (ix < 0 || iy < 0 || ix >= size || iy >= size) continue;
                                float far = (float)Math.Sqrt(i * i + j * j) - w;
                                if (far > 1.4f) continue;
                                // A lip of dark earth, then deeper and paler toward the middle.
                                float lit = far > 0 ? 2 : 1 + far / Math.Max(1, w);
                                if (lit > 1.5f) { if (image[ix, iy].A == 0) image[ix, iy] = earth[4]; continue; }
                                Rgba to = r[Math.Clamp((int)(lit * 3.2f) + worn, 0, 4)], was = image[ix, iy];
                                if (was.A == 0 || Same(was, earth[4]) || Pale(to) > Pale(was)) image[ix, iy] = to;
                            }
                    }
                    if (deep > 0 && k > 0 && Noise(n * 13 + k, variant, 272) < 0.6f)
                        Crack(nx, ny, a + (Noise(n + k, variant, 273) < 0.5f ? 0.9 : -0.9), length * (1 - k / (float)steps) * 0.55f, w * 0.6f, n * 5 + k + 40, deep - 1);
                    x = nx;
                    y = ny;
                }
            }
            for (int n = 0; n < 8; n++) Crack(R, R, (n + 0.5 * Noise(n, variant, 274)) * Math.PI / 4, R * (0.66f + 0.26f * Noise(n, variant, 275)), Math.Clamp(size / 90f, 0.8f, 3.4f), n, 2);
            return image;
        }

        static bool Same(Rgba a, Rgba b) => a.R == b.R && a.G == b.G && a.B == b.B;

        static int Pale(Rgba c) => c.R + c.G + c.B;
    }
}
