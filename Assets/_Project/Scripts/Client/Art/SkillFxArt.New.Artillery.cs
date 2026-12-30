using System;

namespace Game.Client
{
    // The artillerist's great shapes (Docs/PlayerMotion.md 4): an engineer's yard, everything in it larger than whoever
    // works it. Gears and the wrench that turns them, a siege gun put together piece by piece, a mortar stood on its plate, a
    // crane's hook, a chest of shells, plates that come up out of the floor, a plunger, a gauge and the round table a
    // battery is laid by; and what the guns do: a blast that goes three ways out of its brake, and earth thrown up in a
    // column. The gunner's great things are looked at down the barrel; these are seen from the side, as machines.
    static partial class SkillFxArt
    {
        public const int ArtyGear = 0, ArtyWrench = 1, ArtyShell = 2, ArtySiege = 3, ArtyGun = 4, ArtyChest = 5, ArtyPlunger = 6, ArtyPlate = 7,
            ArtyTable = 8, ArtyBlast = 9, ArtyFountain = 10, ArtyCrater = 11, ArtyFan = 12, ArtyMortar = 13, ArtyGauge = 14, ArtyHook = 15, ArtyTent = 16;

        // Step: how far along it is, by kind (0 to 7). Fill: its other state (0 to 7); of what is seen from the side, 1 looks
        // the other way. Worn: 0 whole to 3 in pieces.
        public static int ArtyFrame(int kind, int step = 0, int fill = 0, int worn = 0) => kind * 256 + (step & 7) + 8 * Math.Clamp(fill, 0, 7) + 64 * Math.Clamp(worn, 0, 3);

        static partial void ArtilleryArt(ref PixelImage image, Rgba[] r, int size, int frame)
        {
            int step = frame & 7, fill = frame >> 3 & 7, worn = frame >> 6 & 3;
            switch (frame >> 8)
            {
                case ArtyGear: image = ArtyGearArt(r, size, step, fill, worn); break;
                case ArtyWrench: image = ArtyWrenchArt(r, size, worn); break;
                case ArtyShell: image = ArtyShellArt(r, size, step, fill, worn); break;
                case ArtySiege: image = ArtyMirrored(ArtySiegeArt(r, size, step, worn), fill == 1); break;
                case ArtyGun: image = ArtyMirrored(ArtyGunArt(r, size, step, worn), fill == 1); break;
                case ArtyChest: image = ArtyChestArt(r, size, step, fill, worn); break;
                case ArtyPlunger: image = ArtyPlungerArt(r, size, step, worn); break;
                case ArtyPlate: image = ArtyPlateArt(r, size, step, fill, worn); break;
                case ArtyTable: image = ArtyTableArt(r, size, step, fill); break;
                case ArtyBlast: image = ArtyBlastArt(r, size, step, fill); break;
                case ArtyFountain: image = ArtyFountainArt(r, size, step, fill); break;
                case ArtyCrater: image = ArtyCraterArt(r, size, step, fill); break;
                case ArtyFan: image = ArtyFanArt(r, size, step, fill); break;
                case ArtyMortar: image = ArtyMirrored(ArtyMortarArt(r, size, step, worn), fill == 1); break;
                case ArtyGauge: image = ArtyGaugeArt(r, size, step, worn); break;
                case ArtyHook: image = ArtyHookArt(r, size, worn); break;
                default: image = ArtyTentArt(r, size, step); break;
            }
        }

        static PixelImage ArtyMirrored(PixelImage image, bool turn)
        {
            if (!turn) return image;
            var other = new PixelImage(image.Width, image.Height);
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++) other[x, y] = image[image.Width - 1 - x, y];
            return other;
        }

        static float ArtyCos(double degrees) => (float)Math.Cos(degrees * Math.PI / 180);
        static float ArtySin(double degrees) => (float)Math.Sin(degrees * Math.PI / 180);

        // A toothed wheel seen from its side, on the forge. `slip`: how much of a tooth it has turned (0 to 1).
        static void ArtyWheel(GunnerForge forge, float cx, float cy, float R, int teeth, float slip, float z, byte stuff, int spokes, float dim = 0)
        {
            float tooth = R * 0.13f;
            for (int y = (int)(cy - R); y <= cy + R; y++)
                for (int x = (int)(cx - R); x <= cx + R; x++)
                {
                    float u = x + 0.5f - cx, v = y + 0.5f - cy, far = (float)Math.Sqrt(u * u + v * v);
                    if (far > R || far < R - tooth * 1.2f) continue;
                    double turn = Math.Atan2(v, u) / (2 * Math.PI) * teeth - slip;
                    float off = Math.Abs((float)(turn - Math.Floor(turn)) - 0.5f) * 2, reach = off < 0.46f ? 1 : off < 0.66f ? 1 - (off - 0.46f) / 0.2f : 0;
                    if (far > R - tooth + tooth * reach) continue;
                    float light = 0.5f - 0.34f * (u + v) / R + (far > R - 1.6f ? 0.2f : 0);
                    forge.Set(x, y, z + 1, Math.Clamp(light, 0.05f, 0.95f) * (1 - dim), stuff);
                }
            forge.Rim(cx, cy, R - tooth, R * 0.7f, z + 2, stuff, 0.12f + dim, 0.6f);
            forge.Rim(cx, cy, R * 0.74f, R * 0.68f, z + 3, stuff, dim);
            double lean = slip * 360.0 / teeth;
            for (int i = 0; i < spokes; i++)
            {
                double a = i * 360.0 / spokes + lean;
                forge.Tube(cx + ArtyCos(a) * R * 0.2f, cy + ArtySin(a) * R * 0.2f, cx + ArtyCos(a) * R * 0.72f, cy + ArtySin(a) * R * 0.72f, R * 0.085f, R * 0.06f, z, stuff, 0.1f + dim);
            }
            forge.Rim(cx, cy, R * 0.27f, R * 0.12f, z + 5, stuff, dim, 0.3f);
            forge.Rim(cx, cy, R * 0.12f, 0, z + 6, GunnerForge.Iron, 0.2f + dim, 0.4f);
        }

        // A great gear looked at square on. Step turns it an eighth of a tooth. Fill: 0 brass, 1 iron with a brass hub, 2 a gun's
        // round bed: a flat turning plate with a toothed edge and bolts.
        static PixelImage ArtyGearArt(Rgba[] r, int size, int step, int fill, int worn)
        {
            var forge = new GunnerForge(size, size, fill == 2);
            float R = size / 2f - 1, c = size / 2f, slip = step / 8f;
            if (fill == 2)
            {
                ArtyWheel(forge, c, c, R, 28, slip, 0, GunnerForge.Iron, 0);
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float u = x + 0.5f - c, v = y + 0.5f - c, far = (float)Math.Sqrt(u * u + v * v) / R;
                        if (far > 0.72f) continue;
                        // Plates of tread iron, cut in four.
                        bool seam = Math.Abs(u) < R * 0.016f || Math.Abs(v) < R * 0.016f;
                        int cell = Math.Max(4, size / 26), gx = (int)(u + 4 * size) % cell, gy = (int)(v + 4 * size) % cell;
                        bool stud = Math.Abs(gx - gy) < 1.2f * size / 160 || Math.Abs(gx + gy - cell) < 1.2f * size / 160;
                        forge.Set(x, y, 0, seam ? 0.05f : 0.3f + (stud ? 0.17f : 0) - 0.1f * (u + v) / R, GunnerForge.Iron);
                    }
                for (int i = 0; i < 12; i++)
                {
                    double a = i * 30 + 15 + slip * 360 / 28;
                    forge.Ball(c + ArtyCos(a) * R * 0.795f, c + ArtySin(a) * R * 0.795f, Math.Max(1.6f, R * 0.032f), 6, GunnerForge.Brass);
                }
                forge.Rim(c, c, R * 0.73f, R * 0.68f, 5, GunnerForge.Brass, 0.1f);
                forge.Rim(c, c, R * 0.26f, R * 0.18f, 6, GunnerForge.Brass, 0.05f);
                forge.Rim(c, c, R * 0.17f, 0, 4, GunnerForge.Iron, 0.4f, 0.5f);
            }
            else
            {
                ArtyWheel(forge, c, c, R, 16, slip, 0, fill == 1 ? GunnerForge.Iron : GunnerForge.Brass, 6);
                forge.Rim(c, c, R * 0.27f, R * 0.13f, 12, fill == 1 ? GunnerForge.Brass : GunnerForge.Iron, 0.1f, 0.2f);
            }
            var image = new PixelImage(size, size);
            forge.Draw(image, r, GunWorn(worn));
            return image;
        }

        // The wrench, lying along +x with its open jaw at the far end: forged iron, its grip bound in brass.
        static PixelImage ArtyWrenchArt(Rgba[] r, int size, int worn)
        {
            int high = 2 * (int)(size * 0.19f);
            var forge = new GunnerForge(size, high, true);
            float L = size, mid = high / 2f, w = L * 0.045f;
            forge.Tube(0.08f * L, mid, 0.72f * L, mid, w, w * 1.15f, 0, GunnerForge.Iron);
            forge.Tube(0.12f * L, mid, 0.66f * L, mid, w * 0.45f, w * 0.45f, w, GunnerForge.Iron, 0.45f);
            // The ring at its foot.
            forge.Rim(0.065f * L, mid, 0.064f * L, 0.03f * L, 1, GunnerForge.Iron);
            for (int i = 0; i < 3; i++) forge.Tube((0.16f + 0.06f * i) * L, mid, (0.195f + 0.06f * i) * L, mid, w * 1.25f, w * 1.25f, 1, GunnerForge.Brass);
            // The head, and the jaw cut out of it.
            float hx = 0.83f * L, R = 0.17f * L;
            forge.Rim(hx, mid, R, 0, 1, GunnerForge.Iron, 0.05f, 0.72f);
            forge.Rim(hx, mid, R, R * 0.84f, 3, GunnerForge.Iron, 0);
            float gape = 0.37f * R;
            for (int y = 0; y < high; y++)
                for (int x = (int)(hx - 0.2f * R); x < size; x++)
                {
                    float v = Math.Abs(y + 0.5f - mid), into = x + 0.5f - (hx - 0.05f * R);
                    if (v < gape && (into > gape * 0.7f || v < gape * (0.5f + 0.7f * Math.Max(0, into) / gape) && into > 0)) forge.Cut(x, y);
                }
            forge.Ball(hx - R * 0.5f, mid, R * 0.16f, 4, GunnerForge.Brass);
            var image = new PixelImage(size, high);
            forge.Draw(image, r, GunWorn(worn));
            return image;
        }

        // A shell along +x, nose first. Step: 0 cold, 1 its nose hot, 2 white hot all along. Fill: 0 a siege shell with driving bands, 1
        // a mortar bomb with a tail of fins, 2 one that burns: glowing slots in its waist.
        static PixelImage ArtyShellArt(Rgba[] r, int size, int step, int fill, int worn)
        {
            int high = 2 * (int)(size * 0.2f);
            var forge = new GunnerForge(size, high, true);
            float L = size, mid = high / 2f, w = high * 0.42f;
            if (fill == 0)
            {
                forge.Tube(0, mid, 0.06f * L, mid, w * 0.86f, w * 0.94f, 0, GunnerForge.Iron, 0.4f);
                forge.Tube(0.06f * L, mid, 0.6f * L, mid, w * 0.94f, w * 0.94f, 0, GunnerForge.Iron, 0.05f);
                forge.Tube(0.1f * L, mid, 0.17f * L, mid, w, w, 1, GunnerForge.Brass);
                forge.Tube(0.52f * L, mid, 0.57f * L, mid, w, w, 1, GunnerForge.Brass);
                for (int i = 0; i < 8; i++)
                {
                    float a = 0.6f + 0.036f * i, b = a + 0.037f, na = 1 - (float)Math.Pow(i / 8f, 1.8), nb = 1 - (float)Math.Pow((i + 1) / 8f, 1.8);
                    forge.Tube(a * L, mid, b * L, mid, w * 0.94f * (0.2f + 0.8f * na), w * 0.94f * (0.2f + 0.8f * nb), 0, i > 5 ? GunnerForge.Brass : GunnerForge.Iron, 0);
                }
                forge.Tube(0.88f * L, mid, 0.96f * L, mid, w * 0.2f, w * 0.1f, 1, GunnerForge.Brass);
            }
            else
            {
                // Tail, waist, belly, nose.
                forge.Tube(0.04f * L, mid, 0.34f * L, mid, w * 0.2f, w * 0.26f, 2, GunnerForge.Iron, 0.2f);
                foreach (float side in new[] { -1f, 1f }) forge.Slab(1, 0.42f + 0.12f * side, GunnerForge.Iron, 0.02f * L, mid + side * w, 0.16f * L, mid + side * w, 0.26f * L, mid + side * w * 0.15f, 0.06f * L, mid + side * w * 0.15f);
                forge.Slab(4, 0.8f, GunnerForge.Iron, 0.03f * L, mid - w * 0.08f, 0.24f * L, mid - w * 0.08f, 0.24f * L, mid + w * 0.08f, 0.03f * L, mid + w * 0.08f);
                for (int i = 0; i < 14; i++)
                {
                    float a = 0.3f + 0.045f * i, b = a + 0.046f;
                    float Wide(float at) { float u = Math.Clamp((at - 0.3f) / 0.63f, 0, 1); return w * (float)Math.Pow(Math.Sin(Math.PI * Math.Min(1, 0.09f + 0.91f * u)), 0.55) * (u > 0.94f ? 0.9f : 1); }
                    forge.Tube(a * L, mid, b * L, mid, Wide(a), Wide(b), 0, i > 11 ? GunnerForge.Brass : GunnerForge.Iron, i == 4 ? 0.5f : 0);
                }
                forge.Tube(0.91f * L, mid, 0.99f * L, mid, w * 0.24f, w * 0.12f, 1, GunnerForge.Brass);
                forge.Tube(0.545f * L, mid, 0.585f * L, mid, w, w, 1, GunnerForge.Brass);
                if (fill == 2)
                    for (int i = -1; i <= 1; i++) forge.Slab(40, 0.7f + 0.2f * (i == 0 ? 1 : 0), GunnerForge.Hot, 0.62f * L, mid + i * w * 0.5f - w * 0.13f, 0.78f * L, mid + i * w * 0.42f - w * 0.09f, 0.78f * L, mid + i * w * 0.42f + w * 0.09f, 0.62f * L, mid + i * w * 0.5f + w * 0.13f);
            }
            if (step > 0)
                for (int y = 0; y < high; y++)
                    for (int x = (int)(L * (step == 1 ? 0.74f : 0.1f)); x < size; x++)
                    {
                        float u = x / L, v = Math.Abs(y + 0.5f - mid) / w, heat = (step == 1 ? (u - 0.74f) / 0.26f : 0.35f + 0.65f * u) - 0.3f * v * v;
                        if (heat > 0.12f && forge.Holds(x, y)) forge.Set(x, y, 90, Math.Min(1, heat + 0.1f), GunnerForge.Hot);
                    }
            var image = new PixelImage(size, high);
            forge.Draw(image, r, GunWorn(worn));
            return image;
        }

        // The siege gun from its side, looking right and up. Step says how much of it is there: 0 the bed and its jacks, 1 the wheels
        // and gears, 2 the breech in its cradle, 3 the barrel, 4 all of it with its brake and the crane post, 5 the bore glowing, 6
        // going off and driven back in its cradle, 7 smoking.
        static PixelImage ArtySiegeArt(Rgba[] r, int size, int step, int worn)
        {
            int high = (int)(size * 0.68f);
            var forge = new GunnerForge(size, high);
            float s = size / 256f;
            float X(float x) => x * s;
            float Y(float y) => y * s;
            // The bed: a riveted girder on two jacks, a step up at the back.
            forge.Slab(0, 0.42f, GunnerForge.Iron, X(24), Y(138), X(196), Y(138), X(212), Y(152), X(16), Y(152));
            forge.Slab(1, 0.62f, GunnerForge.Iron, X(24), Y(138), X(196), Y(138), X(198), Y(142), X(22), Y(142));
            forge.Slab(0, 0.26f, GunnerForge.Iron, X(16), Y(152), X(212), Y(152), X(208), Y(158), X(20), Y(158));
            for (int i = 0; i < 12; i++) forge.Ball(X(26 + 15.5f * i), Y(147), 2.2f * s, 4 * s, GunnerForge.Brass);
            foreach (float x in new[] { 34f, 190f })
            {
                forge.Tube(X(x), Y(150), X(x), Y(168), 5 * s, 5 * s, 3 * s, GunnerForge.Iron, 0.1f);
                forge.Slab(4 * s, 0.5f, GunnerForge.Iron, X(x - 12), Y(166), X(x + 12), Y(166), X(x + 16), Y(172), X(x - 16), Y(172));
                forge.Tube(X(x - 7), Y(156), X(x + 7), Y(156), 2.4f * s, 2.4f * s, 8 * s, GunnerForge.Brass);
            }
            if (step >= 1)
            {
                // Two great wheels under it, and the train of gears that lifts the barrel.
                foreach (float x in new[] { 70f, 146f })
                {
                    forge.Rim(X(x), Y(142), 28 * s, 22 * s, 12 * s, GunnerForge.Iron, 0.15f, 0.2f);
                    forge.Rim(X(x), Y(142), 23 * s, 19 * s, 13 * s, GunnerForge.Wood, 0, 0.4f);
                    for (int i = 0; i < 8; i++) forge.Tube(X(x), Y(142), X(x) + ArtyCos(i * 45 + 12) * 20 * s, Y(142) + ArtySin(i * 45 + 12) * 20 * s, 2.6f * s, 2.2f * s, 11 * s, GunnerForge.Wood, 0.1f);
                    forge.Rim(X(x), Y(142), 7 * s, 0, 18 * s, GunnerForge.Brass, 0, 0.3f);
                }
                ArtyWheel(forge, X(108), Y(116), 21 * s, 14, 0.2f, 16 * s, GunnerForge.Brass, 5);
                ArtyWheel(forge, X(82), Y(98), 13 * s, 9, 0.6f, 20 * s, GunnerForge.Brass, 4);
                forge.Slab(2 * s, 0.36f, GunnerForge.Iron, X(66), Y(138), X(88), Y(88), X(124), Y(84), X(150), Y(138));
                forge.Slab(1 * s, 0.55f, GunnerForge.Iron, X(62), Y(138), X(85), Y(84), X(127), Y(80), X(154), Y(138));
            }
            // The barrel's own way: up to the right, and driven back down it when it goes off.
            float ax = ArtyCos(-27), ay = ArtySin(-27), back = step == 6 ? 15 : step == 7 ? 5 : 0, px = 106 - ax * back, py = 82 - ay * back;
            void Along(float a, float b, float ra, float rb, float z, byte stuff, float dim = 0) => forge.Tube(X(px + ax * a), Y(py + ay * a), X(px + ax * b), Y(py + ay * b), ra * s, rb * s, z * s, stuff, dim);
            if (step >= 2)
            {
                Along(-52, -44, 15, 20, 12, GunnerForge.Iron, 0.1f);
                Along(-44, 6, 24, 23, 12, GunnerForge.Iron);
                Along(-40, -33, 26, 26, 13, GunnerForge.Brass);
                Along(-6, 1, 25.5f, 25.5f, 13, GunnerForge.Brass);
                // The breech's own wheel and lever.
                forge.Rim(X(px - ax * 54), Y(py - ay * 54), 10 * s, 6 * s, 30 * s, GunnerForge.Brass);
                forge.Tube(X(px - ax * 54 - 9), Y(py - ay * 54 - 6), X(px - ax * 54 + 9), Y(py - ay * 54 + 6), 1.8f * s, 1.8f * s, 32 * s, GunnerForge.Iron);
                // Two springs' tubes under it: they stay while the barrel goes back.
                for (int k = 0; k < 2; k++) forge.Tube(X(106 - ax * 34 - ay * -(22 + 7 * k)), Y(82 - ay * 34 + ax * (22 + 7 * k)), X(106 + ax * 44 - ay * -(20 + 7 * k)), Y(82 + ay * 44 + ax * (20 + 7 * k)), 4.2f * s, 4.2f * s, (20 - 6 * k) * s, k == 0 ? GunnerForge.Brass : GunnerForge.Iron, 0.05f);
            }
            if (step >= 3)
            {
                Along(6, 60, 20, 17, 11, GunnerForge.Iron);
                Along(60, 116, 16, 14, 10, GunnerForge.Iron);
                Along(30, 36, 20.5f, 20.5f, 12, GunnerForge.Brass);
                Along(58, 65, 19, 19, 12, GunnerForge.Brass);
                Along(90, 95, 17, 17, 12, GunnerForge.Brass);
            }
            if (step >= 4)
            {
                // The brake at the lip: three thick rings with slots between, and the mouth.
                for (int k = 0; k < 3; k++) Along(114 + 9 * k, 120 + 9 * k, 20, 20, 12, k == 2 ? GunnerForge.Brass : GunnerForge.Iron, 0);
                Along(112, 140, 14, 14, 10, GunnerForge.Iron, 0.55f);
                float mx = px + ax * 141, my = py + ay * 141, heat = step == 5 ? 0.6f : step == 6 ? 1 : step == 7 ? 0.35f : 0;
                for (int y = (int)Y(my - 20); y <= Y(my + 20); y++)
                    for (int x = (int)X(mx - 20); x <= X(mx + 20); x++)
                    {
                        float u = (x + 0.5f) / s - mx, v = (y + 0.5f) / s - my, along = u * ax + v * ay, across = -u * ay + v * ax, far = (float)Math.Sqrt(along * along * 7 + across * across);
                        if (far > 19.5f) continue;
                        float into = far / 14;
                        if (into > 1) forge.Set(x, y, 60 * s, 0.75f - 0.3f * across / 20, GunnerForge.Brass);
                        else if (heat > 0) forge.Set(x, y, 61 * s, Math.Clamp(1.35f * heat - into * 0.6f, 0.05f, 1), GunnerForge.Hot);
                        else forge.Set(x, y, 61 * s, 0.03f + 0.12f * Math.Max(0, across / 14), GunnerForge.Iron);
                    }
                // Rings along it lit from within as the charge is gathered.
                if (step == 5 || step == 6)
                    foreach (float at in new[] { -20f, 16f, 46f, 78f }) Along(at, at + 4, 12, 12, 26, GunnerForge.Hot);
                // A crane post behind the breech with its arm and a shell on the chain.
                forge.Tube(X(38), Y(140), X(38), Y(38), 4.6f * s, 3.6f * s, -4 * s, GunnerForge.Iron, 0.15f);
                forge.Tube(X(26), Y(46), X(76), Y(22), 3.4f * s, 2.6f * s, -2 * s, GunnerForge.Iron, 0.05f);
                forge.Tube(X(38), Y(64), X(58), Y(32), 2 * s, 2 * s, -5 * s, GunnerForge.Iron, 0.3f);
                forge.Rim(X(74), Y(24), 6 * s, 2 * s, 2 * s, GunnerForge.Brass);
                forge.Rim(X(38), Y(44), 8 * s, 3 * s, 2 * s, GunnerForge.Brass, 0.1f);
            }
            var image = new PixelImage(size, high);
            forge.Draw(image, r, GunWorn(worn), 1, 4);
            return image;
        }

        // One of the battery's guns from its side, looking right: short, twin-barrelled, behind a shield, on a folding frame. Step: 0
        // folded flat, 1 its legs out, 2 the shield up, 3 stood and laid, 4 going off, 5 smoking.
        static PixelImage ArtyGunArt(Rgba[] r, int size, int step, int worn)
        {
            int high = (int)(size * 0.8f);
            var forge = new GunnerForge(size, high);
            float s = size / 128f, up = step == 0 ? 0 : step == 1 ? 0.45f : step == 2 ? 0.8f : 1, hub = 88 - 34 * up;
            float X(float x) => x * s;
            // Three legs folding out from under the hub, each with a spade.
            foreach (float side in new[] { -1f, 0.25f, 1f })
            {
                float foot = 50 + side * (14 + 26 * up);
                forge.Tube(X(50), X(hub + 6), X(foot), X(92), 4 * s, 3 * s, side == 0.25f ? 10 * s : 0, GunnerForge.Iron, side == 0.25f ? 0 : 0.2f);
                forge.Slab(12 * s, 0.55f, GunnerForge.Iron, X(foot - 7), X(91), X(foot + 7), X(91), X(foot + 9), X(98), X(foot - 9), X(98));
            }
            ArtyWheel(forge, X(50), X(hub + 8), 13 * s, 10, 0.3f, 14 * s, GunnerForge.Brass, 4);
            float lift = step == 0 ? 0 : step == 1 ? -4 : -16, kick = step == 4 ? 9 : step == 5 ? 3 : 0, ax = ArtyCos(lift), ay = ArtySin(lift), length = step == 0 ? 34 : 62;
            for (int k = 0; k < 2; k++)
            {
                float bx = 46 - ax * kick - ay * 9 * (k - 0.5f), by = hub - 6 - ay * kick + ax * 13 * (k - 0.5f);
                forge.Tube(X(bx - 22 * ax), X(by - 22 * ay), X(bx + 12 * ax), X(by + 12 * ay), 7.4f * s, 7 * s, (20 - 8 * k) * s, GunnerForge.Iron, 0.12f * k);
                forge.Tube(X(bx + 12 * ax), X(by + 12 * ay), X(bx + length * ax), X(by + length * ay), 5 * s, 4.4f * s, (20 - 8 * k) * s, GunnerForge.Iron, 0.1f * k);
                forge.Tube(X(bx - 6 * ax), X(by - 6 * ay), X(bx - 1 * ax), X(by - 1 * ay), 8.4f * s, 8.4f * s, (21 - 8 * k) * s, GunnerForge.Brass);
                forge.Tube(X(bx + (length - 8) * ax), X(by + (length - 8) * ay), X(bx + length * ax), X(by + length * ay), 6.6f * s, 6.6f * s, (21 - 8 * k) * s, GunnerForge.Brass);
                if (step >= 4) forge.Ball(X(bx + length * ax), X(by + length * ay), (step == 4 ? 7 : 4) * s, 40 * s, GunnerForge.Hot);
            }
            if (step >= 2)
            {
                // The shield before the breech, leaning back, with its slot.
                forge.Slab(44 * s, 0.6f, GunnerForge.Iron, X(58), X(hub - 32), X(68), X(hub - 28), X(74), X(hub + 16), X(62), X(hub + 20));
                forge.Slab(45 * s, 0.86f, GunnerForge.Iron, X(58), X(hub - 32), X(61), X(hub - 31), X(66), X(hub + 19), X(62), X(hub + 20));
                forge.Slab(46 * s, 0.05f, GunnerForge.Iron, X(63), X(hub - 20), X(68), X(hub - 18), X(68.6f), X(hub - 14), X(63.6f), X(hub - 16));
                for (int i = 0; i < 4; i++) forge.Ball(X(66 + 1.4f * i), X(hub - 26 + 13 * i), 1.8f * s, 48 * s, GunnerForge.Brass);
                // The belt box on its near side.
                forge.Slab(50 * s, 0.6f, GunnerForge.Brass, X(34), X(hub + 2), X(54), X(hub + 2), X(54), X(hub + 16), X(34), X(hub + 16));
                forge.Slab(51 * s, 0.9f, GunnerForge.Brass, X(34), X(hub + 2), X(54), X(hub + 2), X(54), X(hub + 5), X(34), X(hub + 5));
            }
            var image = new PixelImage(size, high);
            forge.Draw(image, r, GunWorn(worn), 1, 4);
            return image;
        }

        // The chest of shells, seen from before and above: iron bound, its lid thrown back as step goes 0 to 3, and the shells in it
        // standing up out of it by then. Fill 1: a red one, its shells banded in fire and a cord burning.
        static PixelImage ArtyChestArt(Rgba[] r, int size, int step, int fill, int worn)
        {
            int high = size;
            var forge = new GunnerForge(size, high);
            float s = size / 160f, open = Math.Min(1, step / 3f), rise = 46 * open;
            float X(float x) => x * s;
            // The lid behind.
            float lid = 74 - 44 * open;
            forge.Slab(-20 * s, 0.4f, GunnerForge.Wood, X(18), X(82), X(142), X(82), X(134), X(lid), X(26), X(lid));
            forge.Slab(-19 * s, 0.7f, GunnerForge.Iron, X(26), X(lid), X(134), X(lid), X(135), X(lid + 6), X(25), X(lid + 6));
            foreach (float x in new[] { 42f, 112f }) forge.Slab(-18 * s, 0.5f, GunnerForge.Iron, X(x), X(lid + 4), X(x + 7), X(lid + 4), X(x + 7), X(82), X(x), X(82));
            // Five shells, nose up, higher in the middle.
            for (int i = 0; i < 5; i++)
            {
                float x = 34 + 23 * i, top = 92 - rise - (i % 2 == 0 ? 0 : 9) * open;
                forge.Tube(X(x), X(top + 26), X(x), X(124), 9.4f * s, 9.4f * s, (i % 2) * 6 * s, GunnerForge.Brass);
                forge.Tube(X(x), X(top + 12), X(x), X(top + 26), 6.4f * s, 9 * s, (i % 2) * 6 * s, fill == 1 ? GunnerForge.Hot : GunnerForge.Iron);
                forge.Tube(X(x), X(top), X(x), X(top + 12), 1.6f * s, 6.4f * s, (i % 2) * 6 * s, fill == 1 ? GunnerForge.Hot : GunnerForge.Iron);
                forge.Tube(X(x), X(top + 30), X(x), X(top + 34), 10 * s, 10 * s, (i % 2) * 6 * s, GunnerForge.Iron);
            }
            // The chest itself: boards, straps, corners, a lock.
            for (int k = 0; k < 3; k++) forge.Slab(24 * s, 0.62f - 0.12f * k, GunnerForge.Wood, X(14), X(84 + 18 * k), X(146), X(84 + 18 * k), X(146), X(101 + 18 * k), X(14), X(101 + 18 * k));
            forge.Slab(23 * s, 0.1f, GunnerForge.Wood, X(14), X(84), X(146), X(84), X(146), X(138), X(14), X(138));
            foreach (float x in new[] { 14f, 38f, 112f, 136f }) forge.Slab(26 * s, 0.58f, GunnerForge.Iron, X(x), X(82), X(x + 10), X(82), X(x + 10), X(140), X(x), X(140));
            forge.Slab(27 * s, 0.75f, GunnerForge.Iron, X(12), X(82), X(148), X(82), X(148), X(88), X(12), X(88));
            forge.Slab(27 * s, 0.35f, GunnerForge.Iron, X(12), X(134), X(148), X(134), X(148), X(141), X(12), X(141));
            foreach (float x in new[] { 19f, 43f, 117f, 141f })
                foreach (float y in new[] { 94f, 111f, 128f }) forge.Ball(X(x), X(y), 2 * s, 30 * s, GunnerForge.Brass);
            forge.Rim(X(80), X(104), 12 * s, 0, 30 * s, GunnerForge.Brass, 0, 0.5f);
            forge.Rim(X(80), X(104), 4 * s, 0, 40 * s, fill == 1 ? GunnerForge.Hot : GunnerForge.Iron, 0.6f);
            var image = new PixelImage(size, high);
            forge.Draw(image, r, GunWorn(worn), 1, 4);
            return image;
        }

        // A plunger as high as a door: its bar up (step 0) and thrust down (3); 4, the sparks at its terminals.
        static PixelImage ArtyPlungerArt(Rgba[] r, int size, int step, int worn)
        {
            var forge = new GunnerForge(size, size);
            float s = size / 128f, bar = 14 + 15 * Math.Min(3, step);
            float X(float x) => x * s;
            for (int k = 0; k < 3; k++) forge.Slab(0, 0.6f - 0.13f * k, GunnerForge.Wood, X(30), X(76 + 14 * k), X(98), X(76 + 14 * k), X(98), X(89 + 14 * k), X(30), X(89 + 14 * k));
            forge.Slab(-1, 0.08f, GunnerForge.Wood, X(30), X(76), X(98), X(76), X(98), X(118), X(30), X(118));
            foreach (float x in new[] { 28f, 91f }) forge.Slab(3, 0.6f, GunnerForge.Iron, X(x), X(74), X(x + 9), X(74), X(x + 9), X(120), X(x), X(120));
            forge.Slab(4, 0.7f, GunnerForge.Brass, X(26), X(70), X(102), X(70), X(102), X(77), X(26), X(77));
            forge.Slab(4, 0.3f, GunnerForge.Iron, X(24), X(116), X(104), X(116), X(108), X(123), X(20), X(123));
            // The rod, a collar where it goes in, and the bar.
            forge.Tube(X(64), X(bar), X(64), X(72), 4.4f * s, 4.4f * s, 0, GunnerForge.Iron);
            for (float y = bar + 8; y < 68; y += 6) forge.Tube(X(64), X(y), X(64), X(y + 2.4f), 5.2f * s, 5.2f * s, 1, GunnerForge.Iron, 0.4f);
            forge.Tube(X(64), X(64), X(64), X(72), 9 * s, 11 * s, 6, GunnerForge.Brass);
            forge.Tube(X(26), X(bar), X(102), X(bar), 6.4f * s, 6.4f * s, 4, GunnerForge.Wood);
            foreach (float x in new[] { 22f, 98f }) forge.Tube(X(x), X(bar), X(x + 8), X(bar), 7.6f * s, 7.6f * s, 6, GunnerForge.Brass);
            // Two posts for the wires, and the plate with its sign: a bursting star.
            foreach (float x in new[] { 42f, 86f })
            {
                forge.Tube(X(x), X(58), X(x), X(70), 2.6f * s, 2.6f * s, 2, GunnerForge.Brass);
                forge.Ball(X(x), X(58), (step >= 3 ? 5 : 3.6f) * s, 6, step >= 3 ? GunnerForge.Hot : GunnerForge.Brass);
            }
            for (int i = 0; i < 8; i++)
            {
                float far = i % 2 == 0 ? 14 : 8;
                forge.Tube(X(64), X(97), X(64) + ArtyCos(i * 45) * far * s, X(97) + ArtySin(i * 45) * far * s, 3 * s, 0.8f * s, 8, step >= 3 ? GunnerForge.Hot : GunnerForge.Brass);
            }
            var image = new PixelImage(size, size);
            forge.Draw(image, r, GunWorn(worn), 1, 4);
            return image;
        }

        // An armour plate stood up out of the ground, seen from before: its top shaped to be looked over, a slot, rivets, two struts.
        // Step 0 to 3: how much of it is up. Fill: 0 iron; 1 live, coils along its top; 2 with a bar of glass set over it.
        static PixelImage ArtyPlateArt(Rgba[] r, int size, int step, int fill, int worn)
        {
            int high = (int)(size * 0.9f);
            var forge = new GunnerForge(size, high);
            float s = size / 128f, sink = (3 - Math.Min(3, step)) * 26;
            float X(float x) => x * s;
            float Y(float y) => (y + sink) * s;
            float floor = 106 * s;
            forge.Slab(0, 0.46f, GunnerForge.Iron, X(14), Y(106), X(10), Y(40), X(26), Y(22), X(46), Y(22), X(52), Y(30), X(76), Y(30), X(82), Y(22), X(102), Y(22), X(118), Y(40), X(114), Y(106));
            // Bent faces: the wings turned from the light and to it.
            forge.Slab(1, 0.66f, GunnerForge.Iron, X(14), Y(106), X(10), Y(40), X(26), Y(22), X(34), Y(24), X(34), Y(106));
            forge.Slab(1, 0.28f, GunnerForge.Iron, X(94), Y(106), X(94), Y(24), X(102), Y(22), X(118), Y(40), X(114), Y(106));
            forge.Slab(3, 0.86f, GunnerForge.Iron, X(26), Y(22), X(46), Y(22), X(52), Y(30), X(76), Y(30), X(82), Y(22), X(102), Y(22), X(102), Y(26), X(83), Y(26), X(77), Y(34), X(51), Y(34), X(45), Y(26), X(26), Y(26));
            forge.Slab(4, 0.03f, GunnerForge.Iron, X(44), Y(46), X(84), Y(46), X(84), Y(53), X(44), Y(53));
            forge.Slab(3, 0.8f, GunnerForge.Brass, X(41), Y(43), X(87), Y(43), X(87), Y(56), X(41), Y(56));
            foreach (float y in new[] { 66f, 90f }) forge.Slab(3, 0.62f, GunnerForge.Iron, X(12), Y(y), X(116), Y(y), X(116), Y(y + 6), X(12), Y(y + 6));
            foreach (float y in new[] { 36f, 69f, 93f })
                foreach (float x in new[] { 20f, 40f, 64f, 88f, 108f }) if (y > 40 || x < 30 || x > 100) forge.Ball(X(x), Y(y), 2.6f * s, 5, GunnerForge.Brass);
            if (fill == 1)
                for (int i = 0; i < 4; i++)
                {
                    float x = 30 + 22.6f * i;
                    forge.Tube(X(x), Y(6), X(x), Y(26), 2 * s, 3 * s, 2, GunnerForge.Iron);
                    for (int k = 0; k < 3; k++) forge.Tube(X(x), Y(10 + 5 * k), X(x), Y(12.6f + 5 * k), 5 * s, 5 * s, 3, GunnerForge.Brass);
                    forge.Ball(X(x), Y(5), 4.6f * s, 6, GunnerForge.Hot);
                }
            if (fill == 2)
            {
                forge.Tube(X(18), Y(8), X(110), Y(8), 4 * s, 4 * s, 4, GunnerForge.Brass);
                foreach (float x in new[] { 20f, 108f }) forge.Tube(X(x), Y(8), X(x), Y(30), 2.4f * s, 2.4f * s, 3, GunnerForge.Iron);
                forge.Tube(X(24), Y(8), X(104), Y(8), 1.8f * s, 1.8f * s, 12, GunnerForge.Hot);
            }
            for (int y = (int)floor; y < high; y++)
                for (int x = 0; x < size; x++) forge.Cut(x, y);
            var image = new PixelImage(size, high);
            forge.Draw(image, r, GunWorn(worn), 1, 4);
            return image;
        }

        // The round table a battery is laid by, drawn on the ground in lines: a ring of degrees, bearings, a second ring, the cross hairs. It
        // is drawn in from the right round as step goes 0 to 5. Fill: 1 with six marks to be hit, 2 a narrow one with one mark in the middle.
        static PixelImage ArtyTableArt(Rgba[] r, int size, int step, int fill)
        {
            var image = new PixelImage(size, size);
            float R = size / 2f - 1, c = size / 2f, line = Math.Max(1, size / 150f), drawn = Math.Min(1, (step + 1) / 6f);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x + 0.5f - c, v = c - y - 0.5f, far = (float)Math.Sqrt(u * u + v * v);
                    if (far > R) continue;
                    double a = Math.Atan2(v, u) * 180 / Math.PI;
                    if (a < 0) a += 360;
                    if (a / 360 > drawn) continue;
                    float arc = far * (float)Math.PI / 180, off5 = (float)Math.Abs(a - 5 * Math.Round(a / 5)) * arc, off15 = (float)Math.Abs(a - 15 * Math.Round(a / 15)) * arc, off45 = (float)Math.Abs(a - 45 * Math.Round(a / 45)) * arc;
                    float light = 0;
                    if (far > R - 2.4f * line) light = 0.9f;
                    else if (Math.Abs(far - R * 0.86f) < line * 0.7f) light = 0.7f;
                    else if (far > R * 0.93f && off5 < line * 0.8f) light = 0.7f;
                    else if (far > R * 0.87f && off15 < line * 1.1f) light = 0.9f;
                    else if (far > R * 0.88f) light = 0.12f;
                    else if (Math.Abs(far - R * 0.5f) < line * 0.7f && ((int)(a / 6) & 1) == 0) light = 0.6f;
                    else if (off45 < line * 0.8f && far > R * 0.16f && ((int)(far / (6 * line)) & 1) == 0) light = 0.42f;
                    else if ((Math.Abs(u) < line || Math.Abs(v) < line) && far > R * 0.08f) light = 0.62f;
                    if (Math.Abs(far - R * 0.12f) < line) light = 0.9f;
                    if (fill == 1)
                        for (int k = 0; k < 6; k++)
                        {
                            float mx = ArtyCos(30 + 60 * k) * R * 0.6f, my = ArtySin(30 + 60 * k) * R * 0.6f, du = Math.Abs(u - mx), dv = Math.Abs(v - my), m = Math.Max(du, dv);
                            if (Math.Abs(m - R * 0.075f) < line && Math.Min(du, dv) > R * 0.03f || m < line * 1.4f) light = 1;
                        }
                    if (light <= 0) continue;
                    // The end of the pen is the brightest.
                    double left = drawn * 360 - a;
                    if (step < 5 && left < 26) light = Math.Min(1, light + 0.5f * (float)(1 - left / 26));
                    Rgba colour = light > 0.86f ? r[0] : light > 0.55f ? r[1] : light > 0.3f ? r[2] : r[3];
                    Soft(image, x, y, colour, light < 0.2f ? 0.28f : 0.55f + 0.45f * light);
                }
            return image;
        }

        // What comes out of a barrel with a brake on it, thrown to +x from the left edge: a ball forward and two wings back and out to the
        // sides. Step 0 to 4: the flash, the fire, torn, soot, wisps. Fill picks its rags.
        static PixelImage ArtyBlastArt(Rgba[] r, int size, int step, int variant)
        {
            var image = new PixelImage(size, size);
            float grown = step == 0 ? 0.7f : step == 1 ? 0.9f : 1, hot = 1.05f - 0.27f * step, c = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size / grown, v = (y + 0.5f - c) / c / grown;
                    float rag = GunLump(x + variant * 73 - step * 7, y + variant * 31, Math.Max(3, size / 26)) - 0.5f;
                    // The ball, driven forward on a neck.
                    float bu = (u - 0.58f) / 0.4f, bv = v / 0.4f, ball = (float)Math.Sqrt(bu * bu + bv * bv), neck = u < 0.62f ? Math.Abs(v) / (0.09f + 0.34f * u) : 9;
                    // The wings: thrown out and back from the lip.
                    float lean = Math.Abs(v) - 0.05f, along = lean / 0.92f, mid = 0.16f - 0.1f * along + 0.05f * (float)Math.Sin(along * 9 + variant), wing = along <= 0 || along > 1 ? 9 : Math.Abs(u - mid) / (0.15f * (float)Math.Sqrt(Math.Sin(Math.PI * Math.Min(1, 0.12f + 0.88f * along))) + 0.012f);
                    float off = Math.Min(ball, Math.Min(neck, wing)) + 0.55f * rag;
                    // (Ragged at the back too, not cut off by the picture's edge.)
                    float lip = (x + 0.5f) / size;
                    if (lip < 0.12f) off += (0.12f - lip) * 9 * Math.Min(1, Math.Abs(v) * 5);
                    if (off > 1) continue;
                    float heat = hot * (1.2f - off * 0.75f) - 0.15f * u + 0.2f * rag;
                    if (step >= 2 && GunLump(x + variant * 41, y + step * 9, Math.Max(4, size / 20)) < 0.14f + 0.17f * (step - 2)) continue;
                    Rgba colour = heat > 0.84f ? r[0] : heat > 0.62f ? r[1] : heat > 0.36f ? Shade5(r, 0.4f + (0.62f - heat), x, y) : heat > 0.16f ? r[3] : r[4];
                    Soft(image, x, y, colour, off > 0.88f ? 0.7f : 1);
                }
            return image;
        }

        // A shell going in: earth and stone thrown up out of one place in spikes, fire at the root of it. Its foot is a fifth above the
        // picture's bottom. Step 0 to 5: the flash low and wide, up, at its height, falling, dust, wisps. Fill: 0 earth, 4 all fire; the rest picks.
        static PixelImage ArtyFountainArt(Rgba[] r, int size, int step, int fill)
        {
            var image = new PixelImage(size, size);
            bool fire = fill >= 4;
            int variant = fill & 3;
            float tall = step == 0 ? 0.42f : step == 1 ? 0.78f : step == 2 ? 0.98f : step == 3 ? 0.9f : 0.78f, wide = step == 0 ? 0.62f : step == 1 ? 0.74f : 0.8f + 0.04f * step, cx = size / 2f, foot = size * 0.8f;
            var earth = new[] { new Rgba(226, 196, 150), new Rgba(168, 132, 98), new Rgba(116, 88, 72), new Rgba(74, 56, 54), new Rgba(40, 32, 38) };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - cx) / (size / 2f), v = (foot - y - 0.5f) / foot;
                    float rag = GunLump(x + variant * 57, y + step * 11 + variant * 23, Math.Max(3, size / 24)) - 0.5f;
                    float off;
                    if (v < 0) off = (float)Math.Sqrt(u * u / (wide * wide * 0.72f) + v * v * 22) + 0.35f * rag;
                    else
                    {
                        // Spikes fanning out of the root: each its own height.
                        double a = Math.Atan2(v, u) * 180 / Math.PI;
                        float far = (float)Math.Sqrt(u * u / (wide * wide) + v * v / (tall * tall));
                        float spikes = 0.68f + 0.32f * Math.Abs((float)Math.Sin((a + variant * 17) * Math.PI / 180 * 5.5)) * (0.6f + 0.8f * PixelNoise.Value((int)((a + variant * 17) / 32.7), variant, 340));
                        float upright = 0.55f + 0.45f * (float)Math.Pow(Math.Sin(a * Math.PI / 180), 1.3);
                        off = far / Math.Max(0.1f, spikes * upright) + 0.42f * rag;
                    }
                    if (off > 1) continue;
                    if (step >= 3 && GunLump(x + variant * 29, y - step * 13, Math.Max(4, size / 18)) < 0.2f + 0.16f * (step - 3) + 0.18f * v) continue;
                    float root = (float)Math.Sqrt(u * u * 2.2f + Math.Max(0, v) * Math.Max(0, v) * (fire ? 1 : 2.6f)), heat = (step == 0 ? 1.3f : step == 1 ? 1.08f : step == 2 ? 0.82f : step == 3 ? 0.46f : 0.1f) - root * (fire ? 0.85f : 1.35f) + 0.25f * rag;
                    Rgba colour;
                    if (heat > 0.16f) colour = heat > 0.86f ? r[0] : heat > 0.64f ? r[1] : heat > 0.38f ? Shade5(r, 0.42f + (0.64f - heat), x, y) : r[3];
                    else if (fire) colour = heat > -0.1f ? r[3] : r[4];
                    else colour = Shade5(earth, 0.3f + 0.5f * off * off + 0.2f * (u + 0.4f) - 0.2f * rag, x, y);
                    Soft(image, x, y, colour, (off > 0.88f ? 0.75f : 1) * (step == 5 ? 0.7f : 1));
                }
            return image;
        }

        // What a shell leaves in the floor: a bowl with a broken rim and cracks out of it. Step: 0 white hot, 1 glowing, 2 dull, 3 cold and grown over.
        static PixelImage ArtyCraterArt(Rgba[] r, int size, int step, int variant)
        {
            int high = (int)(size * 0.8f);
            var image = new PixelImage(size, high);
            var earth = new[] { new Rgba(150, 126, 108), new Rgba(104, 84, 78), new Rgba(70, 56, 58), new Rgba(42, 34, 40), new Rgba(20, 16, 24) };
            for (int y = 0; y < high; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2 - 1, v = (y + 0.5f) / high * 2 - 1, far = (float)Math.Sqrt(u * u + v * v);
                    double a = Math.Atan2(v, u);
                    float edge = 0.56f + 0.05f * (float)Math.Sin(a * 5 + variant) + 0.04f * (float)Math.Sin(a * 11 + 2 * variant), rag = GunLump(x + variant * 37, y, Math.Max(3, size / 22)) - 0.5f;
                    if (far < edge)
                    {
                        float deep = far / edge, heat = (step == 0 ? 1.15f : step == 1 ? 0.8f : step == 2 ? 0.36f : -1) - deep * 0.8f + 0.5f * rag;
                        Rgba colour = heat > 0.7f ? r[0] : heat > 0.48f ? r[1] : heat > 0.26f ? r[2] : heat > 0.08f ? r[3] : earth[deep > 0.8f && v > 0 ? 2 : deep > 0.6f ? 3 : 4];
                        Soft(image, x, y, colour, step == 3 ? 0.75f : 0.95f);
                        continue;
                    }
                    if (far < edge + 0.12f + 0.16f * rag) { Soft(image, x, y, earth[v < -0.1f ? 0 : v < 0.3f ? 1 : 2], step == 3 ? 0.6f : 0.95f); continue; }
                    double ray = a / (2 * Math.PI) * 9 + variant * 0.3 + 0.5f * Math.Sin(far * 7 + variant);
                    float line = Math.Abs((float)(ray - Math.Round(ray))) * far * 0.7f;
                    float reach = 0.74f + 0.26f * PixelNoise.Value((int)Math.Round(ray), variant, 341);
                    if (far < reach && line < 0.022f * (1 - 0.6f * (far - edge) / 0.45f)) Soft(image, x, y, step <= 1 ? r[step == 0 ? 1 : 2] : earth[4], step == 3 ? 0.6f : 0.9f);
                }
            return image;
        }

        // Case shot out of three mouths, to +x from the left edge: a fan of hot strokes each with its ball at the head, further out as
        // step goes 0 to 4. Fill 0: 80 degrees across; 1: 130; 2: 80 and cold, each ball with splinters.
        static PixelImage ArtyFanArt(Rgba[] r, int size, int step, int fill)
        {
            float half = fill == 1 ? 65 : 40;
            int high = Math.Min(2 * size, (int)(2 * size * ArtySin(half)) + 8), count = fill == 1 ? 21 : 15;
            var image = new PixelImage(size, high);
            float cy = high / 2f, line = Math.Max(1, size / 70f);
            // The powder behind them, thick at the mouths.
            for (int y = 0; y < high; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size, v = (y + 0.5f - cy) / size, far = (float)Math.Sqrt(u * u + v * v);
                    double a = Math.Atan2(v, u) * 180 / Math.PI;
                    if (Math.Abs(a) > half) continue;
                    float rag = GunLump(x + step * 9, y + 50, Math.Max(3, size / 20)), front = step == 0 ? 0.45f : step == 1 ? 0.72f : 0.8f, tail = step < 2 ? 0 : 0.2f * (step - 1);
                    if (far > front * (0.75f + 0.4f * rag) || far < tail * rag) continue;
                    float heat = (step == 0 ? 1.1f : step == 1 ? 0.86f : step == 2 ? 0.55f : 0.3f) - far * 0.85f + 0.35f * (rag - 0.5f);
                    if (step >= 2 && rag < 0.3f + 0.12f * (step - 2)) continue;
                    Rgba colour = heat > 0.66f ? r[0] : heat > 0.46f ? r[1] : heat > 0.24f ? r[2] : r[3];
                    Soft(image, x, y, colour, 0.85f - 0.14f * step);
                }
            for (int i = 0; i < count; i++)
            {
                double a = -half * 0.96 + (i + 0.5) * 2 * half * 0.96 / count + 3 * (PixelNoise.Value(i, 3, 342) - 0.5);
                float pace = 0.8f + 0.2f * PixelNoise.Value(i, 5, 342), head = size * Math.Min(0.96f, (0.34f + 0.2f * step) * pace), tail = step >= 3 ? head * 0.72f : step == 2 ? head * 0.5f : size * 0.08f;
                if (step == 4 && i % 3 == 0) continue;
                for (float d = tail; d <= head; d += 0.5f)
                {
                    float u = (d - tail) / Math.Max(1, head - tail), wide = line * (0.3f + 0.9f * u);
                    for (float w = -wide; w <= wide; w += 0.5f) Soft(image, (int)(ArtyCos(a) * d - ArtySin(a) * w), (int)(cy + ArtySin(a) * d + ArtyCos(a) * w), u > 0.86f ? r[0] : u > 0.55f ? r[1] : r[2], 0.35f + 0.65f * u);
                }
                float bx = ArtyCos(a) * head, by = cy + ArtySin(a) * head, R = line * 2.2f;
                for (int y = (int)(by - R); y <= by + R; y++)
                    for (int x = (int)(bx - R); x <= bx + R; x++)
                    {
                        float q = ((x + 0.5f - bx) * (x + 0.5f - bx) + (y + 0.5f - by) * (y + 0.5f - by)) / (R * R);
                        if (q < 1) Soft(image, x, y, q < 0.4f ? r[0] : q < 0.75f ? r[1] : r[3], 1);
                    }
                if (fill == 2)
                    for (int k = 0; k < 6; k++)
                        for (float d = R; d < R * 2.8f; d += 0.5f) Soft(image, (int)(bx + ArtyCos(k * 60 + 17 * i) * d), (int)(by + ArtySin(k * 60 + 17 * i) * d), d < R * 1.9f ? r[0] : r[1], 0.9f);
            }
            return image;
        }

        // A mortar from its side, looking up to the right: a squat tube on a round plate, two legs. Step: 0 tube down, 1 half up, 2 stood, 3
        // its mouth alight, 4 going off and sunk on its plate.
        static PixelImage ArtyMortarArt(Rgba[] r, int size, int step, int worn)
        {
            var forge = new GunnerForge(size, size);
            float s = size / 128f, sunk = step == 4 ? 7 : 0;
            double lift = step == 0 ? -8 : step == 1 ? -34 : -62;
            float ax = ArtyCos(lift), ay = ArtySin(lift), px = 46, py = 98 + sunk * 0.6f;
            float X(float x) => x * s;
            // The plate: a dish on the ground with ribs.
            for (int y = (int)X(94); y <= X(116); y++)
                for (int x = (int)X(8); x <= X(86); x++)
                {
                    float u = ((x + 0.5f) / s - 47) / 38, v = ((y + 0.5f) / s - 105) / 10, far = u * u + v * v;
                    if (far > 1) continue;
                    float rib = Math.Abs((float)Math.Sin(Math.Atan2(v, u) * 5));
                    forge.Set(x, y, 0, far > 0.8f ? 0.78f - 0.3f * v : 0.34f + 0.2f * rib - 0.1f * u, GunnerForge.Iron);
                }
            // Legs from high on the tube to the ground before it.
            if (step >= 1)
                foreach (float side in new[] { 0f, 13f })
                {
                    float tx = px + ax * 46, ty = py + ay * 46;
                    forge.Tube(X(tx), X(ty), X(98 + side), X(110 - side * 0.4f), 3 * s, 2.6f * s, (side > 0 ? -6 : 24) * s, GunnerForge.Iron, side > 0 ? 0.3f : 0);
                    forge.Ball(X(98 + side), X(110 - side * 0.4f), 4.4f * s, (side > 0 ? -6 : 24) * s, GunnerForge.Brass, side > 0 ? 0.3f : 0);
                }
            float back = sunk;
            void Along(float a, float b, float ra, float rb, float z, byte stuff, float dim = 0) => forge.Tube(X(px + ax * (a - back)), X(py + ay * (a - back)), X(px + ax * (b - back)), X(py + ay * (b - back)), ra * s, rb * s, z * s, stuff, dim);
            forge.Ball(X(px - ax * back), X(py - ay * back), 15 * s, 8 * s, GunnerForge.Iron, 0.1f);
            Along(0, 74, 17, 18.5f, 10, GunnerForge.Iron);
            Along(10, 16, 19, 19, 11, GunnerForge.Brass);
            Along(42, 49, 20, 20, 11, GunnerForge.Brass);
            Along(68, 78, 22, 22, 11, GunnerForge.Brass);
            // The mouth.
            float mx = px + ax * (78 - back), my = py + ay * (78 - back), heat = step == 3 ? 0.7f : step == 4 ? 1.1f : 0;
            for (int y = (int)X(my - 24); y <= X(my + 24); y++)
                for (int x = (int)X(mx - 24); x <= X(mx + 24); x++)
                {
                    float u = (x + 0.5f) / s - mx, v = (y + 0.5f) / s - my, along = u * ax + v * ay, across = -u * ay + v * ax, far = (float)Math.Sqrt(along * along * 5 + across * across);
                    if (far > 21.5f) continue;
                    if (far > 15) forge.Set(x, y, 60 * s, 0.82f - 0.3f * across / 22, GunnerForge.Brass);
                    else if (heat > 0) forge.Set(x, y, 61 * s, Math.Clamp(1.25f * heat - far / 15 * 0.6f, 0.05f, 1), GunnerForge.Hot);
                    else forge.Set(x, y, 61 * s, 0.03f + 0.2f * Math.Max(0, across / 15), GunnerForge.Iron);
                }
            // The sight's little wheel at its side.
            ArtyWheel(forge, X(px + ax * 28 - 3), X(py + ay * 28 + 6), 9 * s, 8, 0.4f, 34 * s, GunnerForge.Brass, 3);
            var image = new PixelImage(size, size);
            forge.Draw(image, r, GunWorn(worn), 1, 4);
            return image;
        }

        // A round gauge with a needle: step 0 empty to 6 full, 7 past full and all its glass alight.
        static PixelImage ArtyGaugeArt(Rgba[] r, int size, int step, int worn)
        {
            var forge = new GunnerForge(size, size);
            float R = size / 2f - 1, c = size / 2f;
            forge.Rim(c, c, R, R * 0.8f, 4, GunnerForge.Brass);
            for (int i = 0; i < 8; i++) forge.Ball(c + ArtyCos(i * 45 + 22) * R * 0.9f, c + ArtySin(i * 45 + 22) * R * 0.9f, Math.Max(1.2f, R * 0.05f), 12, GunnerForge.Iron);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - c) / R, v = (y + 0.5f - c) / R, far = (float)Math.Sqrt(u * u + v * v);
                    if (far > 0.8f) continue;
                    // 0 at the lower left, round over the top to the lower right.
                    double turn = (Math.Atan2(v, u) * 180 / Math.PI + 360 - 135 + 360) % 360 / 270;
                    bool dial = turn <= 1 && far > 0.6f;
                    if (dial && turn <= step / 6.0 + 0.01) forge.Set(x, y, 3, step == 7 ? 1 : 0.55f + 0.4f * (float)turn, GunnerForge.Hot);
                    else if (dial) forge.Set(x, y, 2, 0.24f, GunnerForge.Iron);
                    else forge.Set(x, y, 1, step == 7 && far < 0.6f ? 0.62f - 0.2f * far : 0.1f + 0.05f * v, step == 7 && far < 0.6f ? GunnerForge.Brass : GunnerForge.Iron);
                }
            for (int i = 0; i <= 6; i++)
            {
                double a = 135 + 45 * i;
                forge.Tube(c + ArtyCos(a) * R * 0.52f, c + ArtySin(a) * R * 0.52f, c + ArtyCos(a) * R * 0.6f, c + ArtySin(a) * R * 0.6f, R * 0.03f, R * 0.03f, 6, GunnerForge.Brass);
            }
            double needle = 135 + 45 * Math.Min(6.3, step);
            forge.Tube(c - ArtyCos(needle) * R * 0.16f, c - ArtySin(needle) * R * 0.16f, c + ArtyCos(needle) * R * 0.66f, c + ArtySin(needle) * R * 0.66f, R * 0.07f, R * 0.02f, 14, GunnerForge.Iron);
            forge.Rim(c, c, R * 0.12f, 0, 20, GunnerForge.Brass, 0, 0.3f);
            var image = new PixelImage(size, size);
            forge.Draw(image, r, GunWorn(worn), 1, 4);
            return image;
        }

        // A crane's hook on its chain, seen from its side: the block with its two wheels, and the hook as thick as an arm.
        static PixelImage ArtyHookArt(Rgba[] r, int size, int worn)
        {
            int wide = size / 2;
            var forge = new GunnerForge(wide, size);
            float s = size / 160f, c = wide / 2f;
            float X(float x) => x * s;
            for (int i = 0; i < 5; i++)
            {
                float y = X(7 + 13 * i);
                if (i % 2 == 0) forge.Rim(c, y, 8 * s, 4.4f * s, 0, GunnerForge.Iron, 0.05f, 0, 0.62f);
                else forge.Tube(c, y - 7 * s, c, y + 7 * s, 2.6f * s, 2.6f * s, 2, GunnerForge.Iron, 0.1f);
            }
            forge.Slab(4, 0.5f, GunnerForge.Iron, c - X(17), X(66), c + X(17), X(66), c + X(13), X(98), c - X(13), X(98));
            forge.Slab(5, 0.8f, GunnerForge.Iron, c - X(17), X(66), c + X(17), X(66), c + X(16.4f), X(70), c - X(16.4f), X(70));
            forge.Rim(c, X(82), 10 * s, 3 * s, 8, GunnerForge.Brass);
            forge.Rim(c, X(82), 4 * s, 0, 10, GunnerForge.Iron, 0.2f);
            forge.Tube(c, X(96), c, X(108), 5 * s, 5 * s, 3, GunnerForge.Brass);
            // The hook: most of a ring, thickest at the bottom and drawn out to a point.
            for (int i = 0; i < 34; i++)
            {
                double a = -90 + i * 7.2;
                float u = i / 33f, R = 20 * s, thick = (u < 0.5f ? 4.6f + 4.4f * u * 2 : 9 - 6.6f * (u - 0.5f) * 2) * s;
                forge.Ball(c + ArtyCos(a) * R, X(127) + ArtySin(a) * R, thick, 2, GunnerForge.Iron, 0.05f);
            }
            var image = new PixelImage(wide, size);
            forge.Draw(image, r, GunWorn(worn), 1, 4);
            return image;
        }

        // A screen of wire and light let down round a place, looked at from before: arched, a net of links, brightest at the edge. Step 0 to 3
        // it is raised; 4 struck: the links about the middle white.
        static PixelImage ArtyTentArt(Rgba[] r, int size, int step)
        {
            int high = (int)(size * 0.62f);
            var image = new PixelImage(size, high);
            float up = Math.Min(1, (step + 1) / 4f), cell = Math.Max(5, size / 22f);
            for (int y = 0; y < high; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2 - 1, v = 1 - (y + 0.5f) / high, far = (float)Math.Sqrt(u * u + v * v);
                    if (far > 1 || v > up) continue;
                    float edge = 1 - far, a = (x + y) % cell, b = (x - y + 8 * size) % cell;
                    bool wire = a < 1 || b < 1, knot = a < 1.6f && b < 1.6f;
                    float hit = step == 4 ? Math.Max(0, 1 - (float)Math.Sqrt(u * u + (v - 0.45f) * (v - 0.45f)) / 0.5f) : 0;
                    if (edge < 0.035f) Soft(image, x, y, r[0], 0.95f);
                    else if (edge < 0.08f) Soft(image, x, y, r[1], 0.7f);
                    else if (knot) Soft(image, x, y, r[hit > 0.2f ? 0 : 1], 0.6f + 0.4f * hit);
                    else if (wire) Soft(image, x, y, r[hit > 0.3f ? 0 : 2], 0.3f + 0.35f * (1 - edge) + 0.4f * hit);
                    else if (hit > 0.1f || edge < 0.22f) Soft(image, x, y, r[2], 0.12f + 0.4f * hit + 0.3f * Math.Max(0, 0.22f - edge));
                }
            return image;
        }
    }
}
