namespace Game.Client
{
    // ---- Whose memory it is (WorldView.HeroKyle.Reads.cs): the boss whose blow he borrows, stood behind him in that echo's
    // light with only its edges whole and its feet gone, and the small things his reads are made of. ----
    static partial class HeroKyleArt
    {
        // The echoes that have someone behind them (the lord of the void's is the hourglass over his head).
        public static bool HasPhantom(string attack) => attack == "echo_general" || attack == "echo_samurai" || attack == "echo_knight" || attack == "echo_void";

        public static PixelImage Phantom(string attack, BossView view, bool struck)
        {
            PixelImage image;
            switch (attack)
            {
                case "echo_general":
                    image = GeneralArt.Draw(view, struck ? GeneralPose.Command : GeneralPose.Order, struck ? 1 : GeneralArt.FramesOf(GeneralPose.Order) - 1, 1);
                    break;
                case "echo_samurai":
                    image = SamuraiArt.Draw(view, struck ? SamuraiPose.Draw : SamuraiPose.Stance, struck ? 2 : SamuraiArt.FramesOf(SamuraiPose.Stance) - 1, 1);
                    break;
                case "echo_knight":
                    image = KnightArt.Draw(view, struck ? KnightPose.Smash : KnightPose.Raise, struck ? KnightArt.StrikeFrame(KnightPose.Smash) : KnightArt.FramesOf(KnightPose.Raise) - 1, 1);
                    break;
                default:
                    image = VoidLordArt.Draw(view, struck ? VoidLordPose.Grasp : VoidLordPose.Reach, struck ? System.Math.Max(0, VoidLordArt.StrikeFrame(VoidLordPose.Grasp)) : VoidLordArt.FramesOf(VoidLordPose.Reach) - 1, 1);
                    break;
            }
            return Remembered(image, attack);
        }

        // Where its feet are, from the bottom of its picture, as a share of it.
        public static float PhantomFoot(string attack) => attack switch
        {
            "echo_general" => GeneralArt.Floor / (float)GeneralArt.Height,
            "echo_samurai" => SamuraiArt.Foot / (float)SamuraiArt.Height,
            "echo_knight" => KnightArt.Floor / (float)KnightArt.Height,
            _ => VoidLordArt.Floor / (float)VoidLordArt.Height,
        };

        static KyleTint TintOfEcho(string attack) => PosesOf(attack, out _, out var blow) ? TintOf(blow) : KyleTint.Dawn;

        static PixelImage Remembered(PixelImage image, string attack)
        {
            var tint = TintOfEcho(attack);
            Rgba deep = Deep(tint), plain = Plain(tint), bright = Bright(tint);
            // Iron is dark: its edges are what is seen of it.
            if (tint == KyleTint.Knight) (plain, bright) = (new Rgba(108, 116, 138), new Rgba(206, 214, 230));
            int low = 0;
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                    if (image[x, y].A > 0) low = y;
            var made = new PixelImage(image.Width, image.Height);
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    var c = image[x, y];
                    if (c.A < 40) continue;
                    bool edge = !(image.IsSet(x - 1, y) && image.IsSet(x + 1, y) && image.IsSet(x, y - 1) && image.IsSet(x, y + 1));
                    float l = (c.R * 0.3f + c.G * 0.59f + c.B * 0.11f) / 255f;
                    var tone = l < 0.5f ? deep.Mix(plain, l * 2) : plain.Mix(bright, l * 2 - 1);
                    if (edge) tone = bright;
                    // It comes apart toward the ground: a memory has no feet.
                    float down = Clamp01((y - (low - 26)) / 26f);
                    if (down > 0.25f && PixelNoise.Value(x / 2, y, 23) < down) continue;
                    made[x, y] = tone.WithAlpha((int)((edge ? 235 : 150) * (1 - 0.6f * down)));
                }
            return made;
        }

        // The general's bow, drawn or let go. Points right, its grip in the middle.
        public static PixelImage Bow(bool drawn)
        {
            const int W = 29, H = 35;
            var image = new PixelImage(W, H);
            Rgba bright = Bright(KyleTint.General), plain = Plain(KyleTint.General), deep = Deep(KyleTint.General);
            int mid = H / 2, belly = 22, reach = drawn ? 13 : 15;
            float bend = drawn ? 9 : 6;
            int TipX(float s) => (int)System.Math.Round(belly - bend * s * s - (System.Math.Abs(s) > 0.85f ? -1 : 0));
            for (int i = -reach; i <= reach; i++)
            {
                int x = TipX(i / (float)reach);
                image[x, mid + i] = bright;
                image[x - 1, mid + i] = plain;
                if (System.Math.Abs(i) < 4) image[x + 1, mid + i] = plain;
            }
            int tip = TipX(1), hand = drawn ? 5 : tip;
            for (int i = -reach; i <= reach; i++)
            {
                float s = 1 - System.Math.Abs(i) / (float)reach;
                int x = (int)System.Math.Round(tip + (hand - tip) * s);
                if (image[x, mid + i].A == 0) image[x, mid + i] = new Rgba(255, 214, 160, 210);
            }
            if (drawn)
            {
                for (int x = hand; x < W - 2; x++) image[x, mid] = bright;
                for (int k = 0; k < 3; k++)
                {
                    image[W - 2 - k, mid - k] = image[W - 2 - k, mid + k] = new Rgba(255, 250, 220);
                    if (k > 0) image[hand + k, mid - k] = image[hand + k, mid + k] = deep;
                }
            }
            return image;
        }

        public const int FistSize = 34;

        // The titan's fist over his own: knuckles of black rock with the melt showing between them. Points down.
        public static PixelImage Fist(int heat)
        {
            var image = new PixelImage(FistSize, FistSize);
            Rgba rock = new Rgba(74, 52, 46), light = new Rgba(122, 88, 70), dark = new Rgba(36, 22, 24);
            var melt = heat == 0 ? new Rgba(196, 70, 20) : heat == 1 ? new Rgba(255, 130, 34) : new Rgba(255, 220, 120);
            void Stone(float cx, float cy, float rx, float ry, int salt)
            {
                for (int y = (int)(cy - ry) - 1; y <= cy + ry + 1; y++)
                    for (int x = (int)(cx - rx) - 1; x <= cx + rx + 1; x++)
                    {
                        if (x < 0 || y < 0 || x >= FistSize || y >= FistSize) continue;
                        float u = (x - cx) / rx, v = (y - cy) / ry, r = System.Math.Abs(u) * 0.45f + System.Math.Abs(v) * 0.45f + 0.55f * (float)System.Math.Sqrt(u * u + v * v);
                        r += 0.1f * (PixelNoise.Value(x / 3, y / 3, salt) - 0.5f);
                        if (r > 1.1f) continue;
                        image[x, y] = r > 0.96f ? melt : u + v < -0.5f ? light : u + v > 0.55f ? dark : rock;
                    }
            }
            Stone(17, 9, 10, 9, 3);
            Stone(17, 18, 14, 8, 5);
            for (int k = 0; k < 4; k++) Stone(5.5f + 7.6f * k, 25 + (k == 0 || k == 3 ? -1 : 1), 4.2f, 5.5f, 7 + k);
            Stone(28, 19, 4, 6, 12);
            var made = new PixelImage(FistSize, FistSize);
            for (int y = 0; y < FistSize; y++)
                for (int x = 0; x < FistSize; x++)
                {
                    var c = image[x, y];
                    if (c.A == 0) continue;
                    // The arm it hangs from is only smoke.
                    int alpha = 225 - System.Math.Max(0, 12 - y) * 15;
                    made[x, y] = c.WithAlpha(alpha);
                }
            return made.Outlined(new Rgba(24, 12, 14, 200));
        }

        // A stretch of light that is thin where it began and whole at its head. Points right.
        public static PixelImage Sliver(bool both)
        {
            var image = new PixelImage(64, 5);
            for (int x = 0; x < 64; x++)
            {
                float u = x / 63f, wide = both ? 1 - System.Math.Abs(2 * u - 1) : u;
                int half = wide > 0.72f ? 2 : wide > 0.35f ? 1 : 0;
                for (int k = -half; k <= half; k++) image[x, 2 + k] = new Rgba(255, 255, 255, (int)(255 * Clamp01(wide * 2.2f) * (k == 0 ? 1 : 0.6f)));
            }
            return image;
        }

        // A short flame, licking up.
        public static PixelImage Lick(int step)
        {
            var image = new PixelImage(9, 13);
            for (int y = 0; y < 13; y++)
            {
                float u = (12 - y) / 12f, sway = 1.6f * u * (float)System.Math.Sin(step * 1.57f + u * 3);
                float half = 3.6f * (1 - u) * (0.55f + 0.9f * u);
                for (int x = 0; x < 9; x++)
                {
                    float d = System.Math.Abs(x - 4 - sway);
                    if (d > half + 0.3f) continue;
                    image[x, y] = d < half * 0.4f ? new Rgba(255, 246, 214) : d < half * 0.75f ? new Rgba(196, 222, 255) : new Rgba(104, 150, 236, 220);
                }
            }
            return image;
        }

        // A little four pointed star, big or small by the step.
        public static PixelImage Spark(int step)
        {
            var image = new PixelImage(9, 9);
            int arm = step == 0 ? 2 : step == 1 ? 3 : 4;
            for (int k = -arm; k <= arm; k++) image[4 + k, 4] = image[4, 4 + k] = new Rgba(255, 255, 255, k == 0 ? 255 : 255 - 40 * System.Math.Abs(k));
            image[3, 3] = image[5, 3] = image[3, 5] = image[5, 5] = new Rgba(255, 255, 255, 110);
            return image;
        }

        // What goes round over his head while he is stunned.
        public static PixelImage Star() => PixelImage.FromRows(new System.Collections.Generic.Dictionary<char, Rgba> { ['k'] = new Rgba(92, 52, 14), ['y'] = new Rgba(255, 206, 74), ['w'] = new Rgba(255, 246, 190) },
            new[] { "....k....", "...kyk...", "kkkkykkkk", "kyywwwyyk", ".kywwwyk.", "..kywyk..", ".kyykyyk.", ".kyk.kyk.", ".kk...kk." });

        public static PixelImage Petal(int look)
        {
            string[] rows = look == 0 ? new[] { ".a..", "aba.", ".bba", "..b." } : look == 1 ? new[] { "aab.", ".bbb", "..c." } : new[] { ".ab", "abc", "bc." };
            return PixelImage.FromRows(new System.Collections.Generic.Dictionary<char, Rgba> { ['a'] = new Rgba(255, 240, 246), ['b'] = new Rgba(250, 158, 194), ['c'] = new Rgba(186, 78, 126) }, rows);
        }

        // A corner of his cape, left where he was.
        public static PixelImage CapeEnd(bool black)
        {
            string[] rows = { "..aab......", ".aabbbb....", "aabbbbbbc..", ".abbbbbbbcc", "..bb.bbbbc.", "...b..bbc..", "......c...." };
            return PixelImage.FromRows(new System.Collections.Generic.Dictionary<char, Rgba>
            {
                ['a'] = black ? new Rgba(150, 40, 58) : new Rgba(226, 78, 66), ['b'] = black ? new Rgba(40, 18, 34) : new Rgba(168, 38, 44), ['c'] = black ? new Rgba(20, 8, 18) : new Rgba(98, 20, 34),
            }, rows);
        }
    }
}
