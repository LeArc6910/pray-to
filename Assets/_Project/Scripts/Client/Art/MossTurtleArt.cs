using System;

namespace Game.Client
{
    // The moss-lamp turtle redrawn (the look trial, Docs/BossLook.md): an old snapping turtle under a shell of great and
    // small plates, moss run down over them, reeds and three lamps on bent stems. The same size, stance, step, nod,
    // squash and swelling lamps as the letters it stands in for (CreatureArt.MossTurtle), and everything they told: angry
    // when it winds up, its eye shut when it is hit, an island of moss with its lamps out while it sleeps.
    static class MossTurtleArt
    {
        // The new look; off, the letters are drawn as they were.
        public static bool On = true;

        // The second frame is a row higher: its lamps swell.
        public const int Width = 54, Height = 39;

        const byte Skin = 0, Shell = 1, Moss = 2, Reed = 3, Lamp = 4, Horn = 5, Tail = 6;

        static readonly BeastCoat[] Living =
        {
            new BeastCoat("0b1514", 0.1f, 1f, "14221f", "1e342f", "2c4a3a", "406242", "597d4c", "76975c", "97b072", "bac992", "dde0ba"),
            new BeastCoat("150f14", 0.05f, 1f, "221923", "35272f", "4c393b", "66514a", "836b57", "a18a69", "bfac86", "ddcea8"),
            new BeastCoat("0c1a16", 0.04f, 0.95f, "15302b", "1f4635", "2f603b", "47803d", "67a041", "8dc04b", "b5dc63", "def49b"),
            new BeastCoat("0c1a16", 0.1f, 0.9f, "1a2e22", "2c4a2c", "456a32", "668c3c", "92b44e"),
            new BeastCoat("2c5220", 0.12f, 0.8f, "78a838", "a4d04a", "caee6e", "e8ff9a", "fbffdc"),
            new BeastCoat("1a1210", 0.14f, 1f, "3c2e28", "665240", "94805e", "c0ae84", "e6dab2"),
            new BeastCoat("170e10", 0.06f, 0.9f, "2c1a1a", "4a2c22", "6e442c", "946440", "b48a5c"),
        };

        // Asleep: moss over all of it, its lamps out.
        static readonly BeastCoat[] Mossed =
        {
            new BeastCoat("16281e", 0.02f, 0.9f, "1e3a2c", "2a4c33", "385f39", "4a733f", "5e8748", "749a54", "8dac66", "a8be80"),
            new BeastCoat("16281e", 0.02f, 0.9f, "22362a", "2f4833", "3f5a3b", "516d44", "66804f", "7c935e", "95a672", "b0ba8c"),
            new BeastCoat("16281e", 0.05f, 0.95f, "1f3f2c", "2c5534", "3d6c3a", "538441", "6d9b49", "8ab258", "a8c86e", "c8dc92"),
            new BeastCoat("16281e", 0.06f, 0.9f, "22382a", "324e32", "46653a", "5e7c44", "7c9454"),
            new BeastCoat("16281e", 0f, 0.9f, "34523a", "4a6a44", "62804e", "7c965c", "98ac72"),
            new BeastCoat("16281e", 0.06f, 0.9f, "33452f", "4c5f3d", "68794d", "879464", "a8ae82"),
            new BeastCoat("16281e", 0.02f, 0.9f, "2c3626", "42492f", "5a5e3a", "747448"),
        };

        // As CreatureArt.Monster asks for it: its step, whether its eye shows, its pose's squash.
        public static PixelImage Draw(int frame, MonsterView view, MonsterPose pose) => Draw(frame, view == MonsterView.Back, pose, false);

        // Asleep (World.IsDormant): an island of moss.
        public static PixelImage Asleep() => Draw(0, true, MonsterPose.Idle, true);

        static PixelImage Draw(int frame, bool blind, MonsterPose pose, bool asleep)
        {
            bool second = frame % 2 == 1;
            var (columns, rows) = BeastCanvas.Posed(pose);
            var c = new BeastCanvas(Width, Height, columns, rows, (10, 34), (23, 36), asleep ? Mossed : Living, second ? 1 : 0) { FallFrom = 9, FallTo = 36 };
            float a = second ? 0 : 1, b = second ? 1 : 0, nod = second ? 1 : 0;

            // The far legs, in the shadow of the shell.
            c.Flesh = 2;
            c.Coat = Skin;
            c.Tone = -0.16f;
            c.Chain((16, 27, 4.4f, -8), (18, 32, 3.8f, -8), (18.4f, 36.4f - a, 3.6f, -8));
            c.Chain((37, 27, 4.4f, -8), (39.4f, 32, 3.8f, -8), (40, 36.4f - b, 3.6f, -8));
            c.Tone = 0;

            // Its neck, coming out from under the shell in folds, and its near legs.
            c.Flesh = 1;
            c.Chain((33, 25, 6, 0), (39, 24, 5.4f, 2), (45, 21.6f + nod * 0.6f, 4.6f, 4));
            c.Tone = 0.12f;
            c.Chain((12.4f, 25, 6.4f, 5), (10.8f, 31, 5, 10), (9.6f, 35.4f - b, 4.8f, 11));
            c.Chain((31, 25, 6.4f, 6), (33.2f, 31, 5.2f, 11), (32.8f, 35.4f - a, 5, 12));
            c.Ball(11.4f, 37.4f - b, 4.8f, 1.8f, 12, 4.4f);
            c.Ball(34.8f, 37.4f - a, 5, 1.8f, 13, 4.4f);
            c.Tone = 0.07f;
            Head(c, nod);
            Scales(c, a, b);

            // The shell, standing over all of it.
            c.Flesh = 5;
            c.Coat = Shell;
            c.Hull(new[] { (0.6f, 27.5f), (3, 21.4f), (7, 16.4f), (12.6f, 12.4f), (19, 10), (24, 9.8f), (29.6f, 12), (34.6f, 15.8f), (38.6f, 20.4f), (41.4f, 26.4f) },
                new[] { (0.6f, 31f), (6, 38), (14, 43), (22, 44), (30, 42), (37, 36), (41.4f, 29) }, 5, 13, 2,
                new[] { (0.6f, 28.5f), (6, 29.6f), (14, 30.4f), (22, 29.8f), (30, 30.2f), (37, 28.8f), (41.4f, 27.4f) });
            Plates(c);
            Rim(c);
            Mossy(c, asleep);
            Garden(c, second);

            var image = c.Render();
            Look(c, image, nod > 0 ? 1 : 0, blind || pose == MonsterPose.Hurt, pose == MonsterPose.Windup, asleep);
            return image;
        }

        // A snapping turtle's head: a flat hard brow, a hooked beak, a heavy jaw.
        static void Head(BeastCanvas c, float nod)
        {
            c.Melt = 3;
            c.Coat = Skin;
            c.Ball(45.6f, 20.4f + nod, 5.8f, 5, 7, 7.4f, 8);
            c.Ball(49.6f, 21.6f + nod, 3.8f, 3.6f, 8, 6, 16);
            // Its jaw, under the line of its mouth.
            c.Tone += 0.02f;
            c.Melt = 1;
            c.Ball(46.6f, 25.4f + nod, 4.8f, 2, 10.5f, 5, -8);
            c.Melt = 3;
            c.Tone -= 0.02f;
            // The brow, running out over its eye.
            c.Ball(47.2f, 17.6f + nod, 4.6f, 1.8f, 12, 3.4f, 14);
            c.Flesh = 0;
            c.Coat = Horn;
            c.Chain((50.4f, 20.4f + nod, 1.8f, 12), (52.2f, 21.8f + nod, 1.7f, 12), (52.8f, 24 + nod, 1.1f, 12), (52.4f, 25.6f + nod, 0.6f, 12));
            c.Flesh = 1;
            c.Coat = Skin;
            // Barbels under its chin.
            c.Skin();
            c.Lock(44.6f, 26 + nod, -0.6f, 3.6f, 0.9f, 0.3f, 1);
            c.Lock(47.4f, 26 + nod, 0.2f, 2.8f, 0.8f, -0.2f, 1);
        }

        // Hard scales down its shins, great and small, and its claws; the folds of its neck.
        static void Scales(BeastCanvas c, float a, float b)
        {
            c.Melt = 0.6f;
            c.Tone = 0.1f;
            foreach (var (x, y, rx, ry) in new[]
            {
                (8.2f, 31f, 1.7f, 1.4f), (11, 32.6f, 2, 1.6f), (8.4f, 34, 1.6f, 1.3f), (12.4f, 35.4f, 1.6f, 1.2f), (13.6f, 30.8f, 1.3f, 1.2f),
                (31.6f, 31.6f, 2, 1.6f), (34.8f, 32.6f, 1.8f, 1.5f), (31.8f, 34.6f, 1.6f, 1.3f), (36.2f, 30.4f, 1.3f, 1.2f), (35.4f, 35.4f, 1.6f, 1.2f),
            })
            {
                float up = x < 20 ? b : a;
                c.Skin();
                c.Ball(x, y - up, rx, ry, c.On(x, y - up) - 0.2f, 1.1f);
            }
            c.Melt = 3;
            c.Tone = 0;
            c.Flesh = 0;
            c.Coat = Horn;
            foreach (var (x, y, z) in new[] { (9.8f, 37.2f - b, 17f), (12.6f, 37.4f - b, 17), (15, 37.2f - b, 16), (33, 37.2f - a, 18), (36, 37.4f - a, 18), (38.4f, 37.2f - a, 17) })
                c.Shard(x, y - 0.9f, x + 1.1f, y + 1.7f, 1.1f, z, 1.2f);
        }

        // The middles of its plates and how high (and so how broad) each stands: five down the ridge, great ones on its side, none alike.
        static readonly (float X, float Y, float High)[] Middles =
        {
            (5.4f, 19.6f, 2f), (11.6f, 14.4f, 2.6f), (19.4f, 11.6f, 2.8f), (27.4f, 12.4f, 2.6f), (34, 17, 2.2f),
            (8.6f, 24, 2.5f), (16.4f, 21.6f, 3.4f), (26, 22, 3.6f), (34, 24, 2.6f), (39, 24, 1.6f), (2.8f, 25.8f, 1.4f),
        };

        static void Plates(BeastCanvas c) => c.Each(Shell, (float x, float y, ref float depth, ref byte coat, ref float tone) =>
        {
            float near = 99, next = 99, high = 0;
            // The grooves are not ruled: they wander.
            float wx = x + (Mottle(x * 0.45f, y * 0.45f) - 0.5f) * 1.5f, wy = y + (Mottle(x * 0.45f + 40, y * 0.45f) - 0.5f) * 1.5f;
            foreach (var (mx, my, mh) in Middles)
            {
                float dx = wx - mx, dy = (wy - my) * 1.15f, d = MathF.Sqrt(dx * dx + dy * dy) - (mh - 2) * 1.6f;
                if (d < near) { next = near; near = d; high = mh; }
                else if (d < next) next = d;
            }
            float groove = Math.Clamp((next - near) / 1.9f, 0, 1);
            // Rising to a worn knob a little above its middle, the rings it grew in round it.
            depth += high * 0.8f * Math.Clamp(1 - near / 7, 0, 1.2f) + 1.9f * MathF.Sqrt(groove) - 1.9f;
            tone += -0.34f * (1 - groove) * (1 - groove) + 0.05f * MathF.Sin(near * 2.6f) + (Mottle(x * 0.8f, y * 0.8f + 70) - 0.5f) * 0.06f;
        });

        // The small plates of its rim, their points outward, no two the same length.
        static void Rim(BeastCanvas c)
        {
            c.Flesh = 6;
            c.Melt = 0.8f;
            foreach (var (x, y, rx, ry, turned) in new[]
            {
                (2.4f, 27.6f, 2.6f, 1.7f, 26f), (6.4f, 29, 2.6f, 2.1f, 16), (11.6f, 30, 3.6f, 1.9f, 6), (16.4f, 30.4f, 2.1f, 2.3f, 0), (21.2f, 30, 3.5f, 1.8f, -4),
                (25.8f, 30.2f, 2.2f, 2.3f, 4), (30.4f, 30, 3.2f, 1.9f, -4), (35, 28.8f, 2.5f, 2.2f, -14), (39.2f, 27.2f, 2.6f, 1.7f, -24),
            })
            {
                c.Tone = (Mottle(x * 3.1f, 5) - 0.6f) * 0.3f;
                c.Ball(x, y, rx, ry, x < 5 || x > 37 ? 11 : 15.5f, 3.4f, turned);
            }
            c.Tone = 0;
            c.Melt = 3;
        }

        // Moss: a thick cap over the ridge, run down between the plates in tongues, bare where a plate has shed it.
        static void Mossy(BeastCanvas c, bool asleep)
        {
            float more = asleep ? 13 : 0;
            c.Each(Shell, (float x, float y, ref float depth, ref byte coat, ref float tone) =>
            {
                float down = BeastCanvas.Along(Hang, x) + more + (Mottle(x * 0.7f, y * 0.35f + 20) - 0.5f) * 5;
                if (y > down) return;
                coat = Moss;
                depth += MathF.Min(1.2f, (down - y) * 0.7f) + (Mottle(x * 0.9f, y * 0.9f + 9) - 0.5f) * 1.5f;
                tone = (Mottle(x * 0.5f + 90, y * 0.5f) - 0.5f) * 0.24f;
            });
            c.Flesh = 7;
            c.Coat = Moss;
            c.Skin();
            foreach (var (x, y, dx, dy, w, bend) in new[]
            {
                (3.4f, 20f, -1.2f, 7.6f, 1.7f, -0.4f), (5.8f, 18, -0.4f, 5, 1.4f, 0.4f), (12.8f, 16, -0.6f, 10.6f, 2.1f, 0.6f), (15.2f, 13.4f, 0.2f, 5.6f, 1.5f, -0.4f), (21.2f, 13, 0.6f, 8, 1.7f, 0.5f),
                (23, 12.4f, 0.2f, 4.4f, 1.3f, -0.3f), (30, 15, 1, 11, 2.2f, -0.6f), (33.4f, 16, 0.8f, 5, 1.4f, 0.4f), (37.6f, 19.6f, 1.4f, 7, 1.6f, 0.5f),
            }) c.Lock(x, y, dx, dy, w, bend, 1.5f);
            if (!asleep) return;
            foreach (var (x, y, dx, dy, w, bend) in new[]
            {
                (8f, 22f, -0.4f, 10f, 2.2f, 0.5f), (17.4f, 21, 0.4f, 10.6f, 2, -0.5f), (25.6f, 20, 0, 12, 2.2f, 0.5f), (35, 22, 0.6f, 10, 2, 0.4f),
                (43.4f, 16.4f, -0.8f, 8, 2, 0.4f), (46.6f, 16, 0.4f, 5.4f, 1.8f, -0.4f), (50, 17.6f, 0.8f, 5.6f, 1.5f, 0.3f), (45.6f, 25, -0.2f, 6, 1.4f, 0.3f),
            }) c.Lock(x, y, dx, dy, w, bend, 1.7f);
        }

        // How far down the moss cap comes, along the shell.
        static readonly (float X, float Y)[] Hang = { (0, 25), (4, 22), (8, 17.4f), (12.6f, 19), (17, 14.4f), (22, 17), (27, 13.4f), (31, 18), (36, 19.6f), (42, 26) };

        // What grows on it: reeds in two clumps, a brown head among them, and three lamps on bent stems.
        static void Garden(BeastCanvas c, bool second)
        {
            c.Flesh = 0;
            c.Coat = Reed;
            foreach (var (x, y, mx, my, tx, ty, r) in new[]
            {
                (7.4f, 17.6f, 6f, 12f, 3.6f, 7.4f, 0.75f), (9.2f, 16, 9, 10, 8.2f, 4.4f, 0.8f), (11, 15.6f, 11.6f, 12, 12.6f, 9.6f, 0.6f),
                (28.6f, 13.4f, 28.2f, 8, 26.8f, 5, 0.75f), (30.4f, 13.8f, 31, 8, 31, 3, 0.8f), (32.4f, 15.4f, 33.4f, 11.4f, 34, 9.4f, 0.65f),
            }) c.Chain((x, y, r, 17), (mx, my, r, 17), (tx, ty, 0.42f, 17));
            c.Coat = Tail;
            c.Limb(8.7f, 8.6f, 8.3f, 5.6f, 1.15f, 1.05f, 17.6f, 17.6f);
            c.Limb(31, 7.4f, 31, 4.4f, 1.15f, 1.05f, 17.6f, 17.6f);
            foreach (var (x, y, mx, my, tx, ty, r) in new[] { (17.4f, 12.6f, 16.6f, 8.6f, 14f, 5.8f, 2f), (22.4f, 11.6f, 23.2f, 7, 21.8f, 2.6f, 2.5f), (35, 17, 37, 13, 37.6f, 8.8f, 1.8f) })
            {
                c.Coat = Reed;
                c.Chain((x, y, 1, 17), (mx, my, 0.8f, 17.5f), (tx, ty, 0.7f, 18));
                c.Coat = Lamp;
                float swell = second ? r + 0.75f : r;
                c.Ball(tx, ty, swell, swell * 1.05f, 18, 2.4f);
            }
        }

        // Its eye: a small hard slit under the brow; shut, only the line of its lid.
        static void Look(BeastCanvas c, PixelImage image, int nod, bool shut, bool angry, bool asleep)
        {
            var (x, y) = c.Of(47, 20 + nod);
            var dark = Rgba.Hex(asleep ? "1e3a2c" : "0b1514");
            image[x - 1, y] = image[x, y] = image[x + 1, y] = dark;
            // The line of its mouth, run back from the beak.
            for (int i = 0; i < 5; i++) image[x + i - 1, y + (i < 1 ? 2 : 3)] = dark;
            if (shut) return;
            image[x - 1, y - 1] = image[x, y - 1] = image[x + 1, y - 1] = dark;
            image[x, y] = Rgba.Hex(angry ? "ff4a3a" : "e8c24a");
            image[x + 1, y] = Rgba.Hex(angry ? "ffb090" : "fff0b0");
        }

        // Soft blotches, 0 to 1, a unit across; the same every time.
        static float Mottle(float x, float y)
        {
            int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3 - 2 * fx);
            fy = fy * fy * (3 - 2 * fy);
            float top = Speck(ix, iy) * (1 - fx) + Speck(ix + 1, iy) * fx, low = Speck(ix, iy + 1) * (1 - fx) + Speck(ix + 1, iy + 1) * fx;
            return top * (1 - fy) + low * fy;
        }

        static float Speck(int x, int y)
        {
            uint h = unchecked((uint)(x * 374761393 + y * 668265263));
            h = unchecked((h ^ (h >> 13)) * 1274126177u);
            return ((h ^ (h >> 16)) & 1023) / 1023f;
        }
    }
}
