using System;

namespace Game.Client
{
    // The frost mammoth redrawn (the look trial, Docs/BossLook.md): one body under a long coat, a high crowned head, an ice
    // crust on its back, great tusks. The same size, stance, step, sway and squash as the letters it stands in for
    // (CreatureArt.FrostMammoth), and everything they told: angry when it winds up, its eye shut when it is hit, under ice
    // while it sleeps.
    static class FrostMammothArt
    {
        // The new look; off, the letters are drawn as they were.
        public static bool On = true;

        public const int Width = 54, Height = 37;

        const byte Fur = 0, Hide = 1, Ivory = 2, Ice = 3, Snow = 4, Nail = 5, Face = 6;

        static readonly BeastCoat[] Living =
        {
            new BeastCoat("0b0d1c", 0.07f, 0.95f, "191c36", "262c52", "34426c", "465c86", "5b779c", "708fae", "90adc4", "b6cddb", "e2eef2"),
            new BeastCoat("0d0b1a", 0.06f, 1f, "17152c", "242241", "343257", "474a6c", "5f6483", "7c849c", "9ea8b8", "c4cdd4"),
            new BeastCoat("1e1220", 0.12f, 1.1f, "35222e", "5e4140", "8e6d55", "bb9c74", "dcc89c", "f3e9cb", "fffdf0"),
            new BeastCoat("10264a", 0.02f, 1.3f, "1b3c6c", "2b69a0", "4298c8", "72c6e6", "aeeaf8", "e6fcff", "ffffff"),
            new BeastCoat("22365c", 0.16f, 0.9f, "5b78a6", "84a5cb", "b0cee6", "daedf8", "f8feff"),
            new BeastCoat("0b0d1c", 0.1f, 1f, "2b2c3c", "4b4e5c", "75787e", "a3a49e", "cdcab8"),
            new BeastCoat("0b0d1c", 0.08f, 1f, "171930", "25284b", "343d64", "465879", "5e7795", "7995af", "9ab3c6", "c0d3de"),
        };

        // Under ice: the same coats gone pale and blue.
        static readonly BeastCoat[] Iced =
        {
            new BeastCoat("173055", 0.02f, 0.9f, "27497a", "355f92", "4a7dae", "6699c4", "84b3d6", "a2cbe4", "bfdff0", "d9f0fa", "f6fdff"),
            new BeastCoat("173055", -0.02f, 0.9f, "27457a", "34588c", "4872a6", "638ebc", "80a8ce", "9ec2de", "bad8ea", "d8edf6"),
            new BeastCoat("1f3c64", 0.1f, 1f, "4a6c98", "7094b8", "98b8d2", "bcd6e6", "dcedf4", "f2fafc", "ffffff"),
            new BeastCoat("173a68", 0.04f, 1.2f, "2b62a0", "4390cc", "66b8e6", "92d8f6", "c2f0fc", "ecfcff", "ffffff"),
            new BeastCoat("33598c", 0.2f, 0.9f, "88b0d8", "acd0ec", "cfe8f8", "ecf8fe", "ffffff"),
            new BeastCoat("173055", 0.1f, 1f, "41659a", "6388b4", "8caccc", "b4cee2", "d8eaf4"),
            new BeastCoat("173055", 0.03f, 0.95f, "27497a", "355f92", "4a7dae", "6699c4", "84b3d6", "a2cbe4", "bfdff0", "dcf2fa"),
        };

        // As CreatureArt.Monster asks for it: its step, whether its eye shows, its pose's squash.
        public static PixelImage Draw(int frame, MonsterView view, MonsterPose pose) => Draw(frame, view == MonsterView.Back, pose, false);

        // Asleep in ice (World.IsDormant): grown over, frozen to the ground, its eye shut.
        public static PixelImage Asleep() => Draw(0, true, MonsterPose.Idle, true);

        static PixelImage Draw(int frame, bool blind, MonsterPose pose, bool asleep)
        {
            var (columns, rows) = BeastCanvas.Posed(pose);
            bool second = frame % 2 == 1;
            var c = new BeastCanvas(Width, Height, columns, rows, (12, 34), (21, 34), asleep ? Iced : Living) { FallFrom = 2, FallTo = 33 };
            // Its near fore foot and far hind foot are up in the first frame, the others in the second.
            float a = second ? 0 : 1, b = second ? 1 : 0;

            // The far legs, in the body's shadow.
            c.Flesh = 2;
            c.Coat = Hide;
            c.Tone = -0.16f;
            c.Chain((17, 22, 4, -9), (17.6f, 29, 3, -9), (17.2f, 34.6f - a, 3, -9));
            c.Chain((36.5f, 22, 4, -9), (37, 29, 3, -9), (37, 34.6f - b, 3, -9));
            c.Ball(17.8f, 35.2f - a, 3.7f, 2, -9, 4);
            c.Ball(37.6f, 35.2f - b, 3.7f, 2, -9, 4);
            c.Tone = 0;

            // The trunk of the body: highest over its shoulders, falling away to its rump.
            c.Flesh = 1;
            c.Coat = Fur;
            c.Hull(new[] { (1.5f, 18f), (3, 13), (6, 9.6f), (11, 7.4f), (17, 5.8f), (22, 4.2f), (26.5f, 3), (30.5f, 3.6f), (35, 6), (42, 10) },
                new[] { (1.5f, 22f), (4, 26), (10, 27.5f), (20, 27), (30, 28), (37, 26), (42, 21) }, 0, 10, 2.4f);
            c.Melt = 5;
            c.Ball(10, 16, 8, 10, 3, 9.5f, 12);
            c.Ball(29.5f, 14, 7.5f, 12, 3, 11, 8);
            // The near legs grow out of its haunch and shoulder, thick to the ground, a little broader at the foot.
            c.Coat = Hide;
            c.Tone = 0.06f;
            c.Chain((9.6f, 20, 5.6f, 5), (11.4f, 27, 4, 6), (10.6f, 31.5f - b, 3.7f, 6), (10.9f, 34.4f - b, 4.1f, 6));
            c.Chain((30.2f, 20, 5.6f, 6), (31.4f, 27, 4.2f, 7), (30.6f, 31.5f - a, 3.8f, 7), (31, 34.4f - a, 4.3f, 7));
            c.Ball(12.2f, 35.6f - b, 4, 1.5f, 7, 4);
            c.Ball(32.4f, 35.6f - a, 4.2f, 1.5f, 8, 4);
            c.Flesh = 0;
            c.Coat = Nail;
            c.Tone = 0.25f;
            foreach (var (x, y, z) in new[] { (10.6f, 35.9f - b, 11f), (13.1f, 35.9f - b, 11), (15.3f, 35.6f - b, 10), (30.7f, 35.9f - a, 12), (33.3f, 35.9f - a, 12), (35.6f, 35.6f - a, 11) })
                c.Ball(x, y, 0.95f, 1.2f, z, 1);
            c.Tone = 0;

            // The head: a high crown, a hollow before the brow, a heavy cheek.
            c.Flesh = 1;
            c.Coat = Face;
            c.Melt = 4;
            c.Ball(39.6f, 9, 7.2f, 8, 6, 9, -14);
            c.Ball(38.2f, 4, 4.8f, 4, 7, 7, -10);
            c.Ball(42.6f, 14.5f, 5.4f, 5, 7, 8.5f, 20);
            float sway = second ? 1 : 0;
            c.Coat = Hide;
            c.Melt = 3;
            c.Tone = 0.1f;
            c.Chain((45, 10.6f, 4, 10), (47.4f, 15, 3.4f, 11), (48.6f, 19.6f, 2.8f, 11), (48.9f + sway * 0.4f, 24.4f, 2.3f, 11), (48.4f + sway, 28.4f, 1.9f, 11), (46.2f + sway, 30.4f, 1.5f, 11), (44.2f + sway, 29.6f, 1.15f, 11), (43.8f + sway, 28.2f, 0.9f, 11));
            c.Tone = 0;
            c.Coat = Face;
            // The brow over its eye.
            c.Ball(44.2f, 9.4f, 3.4f, 1.7f, 12.5f, 4, 24);

            Coat(c);

            Frost(c);

            // The ear, over the lock of its cheek.
            c.Flesh = 3;
            c.Coat = Hide;
            c.Skin();
            c.Ball(36.4f, 12, 2.5f, 4.2f, 14, 2.6f, 14);

            // The tusks: the far one behind the trunk, the near one before it.
            c.Flesh = 0;
            c.Coat = Ivory;
            c.Tone = -0.2f;
            c.Chain((47, 18, 1.2f, 4), (50.4f, 20, 1.1f, 4), (52, 17.4f, 0.85f, 4), (51.8f, 14.2f, 0.5f, 4));
            c.Tone = 0;
            c.Flesh = 4;
            c.Chain((42.4f, 16.6f, 1.7f, 13), (42.6f, 20.4f, 1.8f, 13.5f), (44.2f, 23.8f, 1.7f, 13.5f), (47.4f, 25.6f, 1.5f, 13.5f), (50.8f, 24.4f, 1.2f, 13.5f), (52.8f, 21, 0.85f, 13.5f), (53, 18, 0.5f, 13.5f));

            if (asleep) Overgrow(c);
            var image = c.Render();
            Look(c, image, blind || pose == MonsterPose.Hurt, pose == MonsterPose.Windup, asleep);
            return image;
        }

        // Its hair: great locks from the shoulders and the haunch, a ragged hem, a mane under the chin; bare between them.
        static void Coat(BeastCanvas c)
        {
            c.Flesh = 1;
            c.Coat = Fur;
            c.Skin();
            // Root, way, how wide, bend, how far off the body.
            foreach (var (x, y, dx, dy, w, bend, lift) in new[]
            {
                // The hem, from behind: some hang long and heavy, some short.
                (3.4f, 15f, -1.4f, 9.6f, 1.7f, -0.6f, 1.6f), (4.6f, 19, -0.6f, 9.6f, 2, 0.5f, 1.8f), (8, 22, -0.8f, 5.6f, 1.6f, -0.4f, 1.5f), (12.6f, 17, 1, 12.4f, 2.4f, 0.8f, 2),
                (16.4f, 22, -0.6f, 6, 1.7f, -0.4f, 1.5f), (19.4f, 18.6f, -0.8f, 12.4f, 2.5f, -0.7f, 2), (22.8f, 23, -0.4f, 5.4f, 1.5f, 0.4f, 1.5f), (25.6f, 20, -0.6f, 9.4f, 2, -0.6f, 1.7f),
                (29, 22.6f, -0.4f, 5, 1.6f, 0.4f, 1.5f), (33.8f, 18.4f, 0.8f, 11, 2.4f, 0.8f, 2), (36.6f, 20, 0.6f, 6.4f, 1.7f, -0.4f, 1.6f), (38.8f, 18, 0.2f, 8.8f, 1.7f, 0.5f, 1.6f),
                // Loose small ones on its flank.
                (17.6f, 12.4f, -1, 5, 1.2f, -0.5f, 0.9f), (20.6f, 15, 0.4f, 4.4f, 1, 0.4f, 0.9f),
                // The haunch.
                (5.4f, 10.5f, -2.2f, 9, 2, -0.9f, 1.5f), (9, 11, -1.6f, 10.6f, 2.5f, -0.8f, 1.7f), (13, 12.5f, -0.6f, 9.6f, 2.2f, 0.7f, 1.5f),
                // The shoulder's mane.
                (22.6f, 9, -2.2f, 10, 2.1f, -0.8f, 1.6f), (25.8f, 6, -1.8f, 13, 2.8f, -1, 2), (30, 6.5f, -0.8f, 13.4f, 2.9f, 0.9f, 2), (33.4f, 8, 0.2f, 12, 2.5f, 0.8f, 1.9f),
                // Under the chin.
                (38, 15.5f, 0, 9, 2, 0.6f, 1.7f), (40.4f, 17, 0.6f, 7.6f, 1.7f, 0.5f, 1.5f),
                // The crown.
                (37.6f, 1.4f, -2.6f, 6, 1.7f, -0.7f, 1.3f), (40.6f, 1.6f, 0.4f, 5, 1.5f, 0.6f, 1.1f),
            }) c.Lock(x, y, dx, dy, w, bend, lift);
        }

        // Ice grown through the coat along its back, in clumps, and frozen drips at its hem.
        static void Frost(BeastCanvas c)
        {
            c.Flesh = 0;
            c.Skin();
            c.Coat = Snow;
            foreach (var (x, y, dx, dy, w) in new[] { (8f, 9f, 1.6f, 4.6f, 1.6f), (11, 7.6f, -0.8f, 3.6f, 1.5f), (18, 5.6f, 0.6f, 5.6f, 1.9f), (21, 4.6f, -0.6f, 3.6f, 1.7f), (24, 3.8f, 0.8f, 5, 1.7f), (39, 0.8f, 0.4f, 3, 1.4f) })
                c.Lock(x, y - 0.6f, dx, dy, w, 0.3f, 1.4f);
            c.Coat = Ice;
            foreach (var (x, y, tx, ty, w, z, high) in new[]
            {
                (7f, 11f, 3.4f, 6.4f, 1.3f, 9f, 2f), (9.6f, 10, 8.2f, 3, 1.7f, 10, 2.6f), (12, 9, 12.6f, 5.2f, 1.2f, 10, 2),
                (17.6f, 8.4f, 15.6f, 2.8f, 1.5f, 11, 2.4f), (20.4f, 7.6f, 20.6f, -0.4f, 2, 11.5f, 3), (23.4f, 6.8f, 25, 1.2f, 1.3f, 11.5f, 2),
                (5.6f, 26, 5.2f, 31, 0.9f, 10, 1.5f), (17, 26, 17.2f, 32.6f, 1, 10, 1.5f), (22.4f, 26.6f, 22.4f, 31, 0.8f, 11, 1.4f), (24.4f, 26, 24.3f, 29.4f, 0.7f, 11, 1.5f), (37.2f, 25, 37.4f, 29.6f, 0.9f, 14, 1.5f),
            }) c.Shard(x, y, tx, ty, w, z, high);
        }

        // The ice it sleeps in: snow lying on it, great shards over its back and up from the ground about its feet.
        static void Overgrow(BeastCanvas c)
        {
            c.Flesh = 0;
            c.Skin();
            c.Coat = Snow;
            foreach (var (x, y, dx, dy, w) in new[] { (13.6f, 7f, -0.6f, 5, 2f), (15.6f, 6.4f, 0.4f, 3.4f, 1.8f), (26.4f, 3, -0.6f, 6.4f, 2.4f), (29.4f, 3.2f, 0.8f, 4.2f, 2f), (32.6f, 4.6f, 0.6f, 5.4f, 1.8f), (37, 1, -0.8f, 4.6f, 1.8f), (41.6f, 2, 1, 3.6f, 1.6f), (44.6f, 5.6f, 1, 3, 1.3f) })
                c.Lock(x, y - 0.6f, dx, dy, w, 0.3f, 1.5f);
            c.Coat = Ice;
            foreach (var (x, y, tx, ty, w, z, high) in new[]
            {
                (4.4f, 37.5f, 2.4f, 28.6f, 2.1f, 16f, 3f), (7.6f, 37.5f, 7.4f, 31.6f, 1.7f, 17, 2.4f), (19.4f, 37.5f, 21, 30.4f, 1.9f, 16, 2.6f), (23.4f, 37.5f, 24, 33.4f, 1.5f, 17, 2),
                (38.6f, 37.5f, 40.4f, 27.6f, 2.3f, 17, 3), (42.4f, 37.5f, 44.8f, 32.6f, 1.7f, 18, 2.4f), (47, 37.5f, 48.6f, 34.4f, 1.3f, 17, 2),
                (45, 27, 45, 31.4f, 0.8f, 18, 1.4f), (49.6f, 26, 49.6f, 30.6f, 0.8f, 18, 1.4f),
            }) c.Shard(x, y, tx, ty, w, z, high);
        }

        // Its eye, small and sharp under the brow; shut, only the line of its lid.
        static void Look(BeastCanvas c, PixelImage image, bool shut, bool angry, bool asleep)
        {
            var (x, y) = c.Of(43, 11);
            var dark = Rgba.Hex(asleep ? "27497a" : "0b0d1c");
            image[x - 1, y] = image[x, y] = image[x + 1, y] = image[x + 2, y] = dark;
            if (shut) return;
            image[x, y - 1] = image[x + 1, y - 1] = dark;
            image[x, y] = Rgba.Hex(angry ? "ff4a3a" : "8fe4ff");
            image[x + 1, y] = Rgba.Hex(angry ? "ffb090" : "f0ffff");
        }
    }
}
