namespace Game.Client
{
    // ---- Whose memory it is (WorldView.HeroKyle.Reads.cs): the boss whose blow he borrows, stood behind him in that echo's
    // light with only its edges whole and its feet gone, and the small things his reads are made of. ----
    static partial class HeroKyleArt
    {
        // The echoes that have someone behind them (the titan is only his fist).
        public static bool HasPhantom(string attack) => attack == "echo_general" || attack == "echo_samurai" || attack == "echo_knight" || attack == "echo_void";

        // It moves as the boss it was did: wound up, swung, and back. One picture of it is a frame of the wind-up (blow: false)
        // or of the blow, or one of the frames between two of them: step of steps on the way from the one to the other.
        public readonly struct PhantomFrame
        {
            public readonly bool Blow, ThenBlow;
            public readonly int Frame, Then, Step, Steps;

            public PhantomFrame(bool blow, int frame, bool thenBlow, int then, int step, int steps) =>
                (Blow, Frame, ThenBlow, Then, Step, Steps) = (blow, frame, thenBlow, then, step, steps);

            public override string ToString() => $"{(Blow ? "b" : "w")}{Frame}{(Step == 0 ? "" : $">{(ThenBlow ? "b" : "w")}{Then}:{Step}/{Steps}")}";
        }

        // How far through a run of frames, in halves: every second one is a frame made between two of the boss's own.
        static PhantomFrame Halves(bool blow, int half, int last)
        {
            half = System.Math.Max(0, System.Math.Min(2 * last, half));
            return new PhantomFrame(blow, half / 2, blow, System.Math.Min(last, half / 2 + 1), half % 2, 1);
        }

        static int WindFrames(string attack) => attack switch
        {
            "echo_general" => GeneralArt.FramesOf(GeneralPose.Order),
            "echo_samurai" => SamuraiArt.FramesOf(SamuraiPose.Stance),
            "echo_knight" => KnightArt.FramesOf(KnightPose.Raise),
            _ => VoidLordArt.FramesOf(VoidLordPose.Reach),
        };

        static int BlowFrames(string attack) => attack switch
        {
            "echo_general" => GeneralArt.FramesOf(GeneralPose.Command),
            "echo_samurai" => SamuraiArt.FramesOf(SamuraiPose.Draw),
            "echo_knight" => KnightArt.FramesOf(KnightPose.Smash),
            _ => VoidLordArt.FramesOf(VoidLordPose.Grasp),
        };

        static int BlowStrikes(string attack) => attack switch
        {
            "echo_general" => GeneralArt.StrikeFrame(GeneralPose.Command),
            "echo_samurai" => 1,
            "echo_knight" => KnightArt.StrikeFrame(KnightPose.Smash),
            _ => VoidLordArt.StrikeFrame(VoidLordPose.Grasp),
        };

        static float BlowSeconds(string attack, int frame) => attack switch
        {
            "echo_general" => GeneralArt.FrameSeconds(GeneralPose.Command, frame),
            "echo_samurai" => SamuraiArt.FrameSeconds(SamuraiPose.Draw, frame),
            "echo_knight" => KnightArt.FrameSeconds(KnightPose.Smash, frame),
            _ => VoidLordArt.FrameSeconds(VoidLordPose.Grasp, frame),
        };

        // How long before it lands the swing begins.
        public static float PhantomSwing(string attack)
        {
            float seconds = 0;
            for (int f = 0; f < BlowStrikes(attack); f++) seconds += BlowSeconds(attack, f);
            return seconds;
        }

        // Winding up, 0 to 1; wound, it trembles a little where it is (now).
        public static PhantomFrame PhantomWinds(string attack, float u, float now)
        {
            int last = WindFrames(attack) - 1;
            if (u >= 1)
            {
                int beat = (int)(now * 11) % 4;
                return Halves(false, 2 * last - (beat == 3 ? 1 : beat), last);
            }
            return Halves(false, (int)(u * 2 * last), last);
        }

        // Swinging: so long until it lands. The boss's own frames, each with its streak.
        public static PhantomFrame PhantomSwings(string attack, float left)
        {
            int f = BlowStrikes(attack) - 1;
            for (; f > 0 && left > BlowSeconds(attack, f); f--) left -= BlowSeconds(attack, f);
            return new PhantomFrame(true, f, true, f, 0, 1);
        }

        // Landed so long ago: the blow, and on out of it.
        public static PhantomFrame PhantomLanded(string attack, float since)
        {
            int f = BlowStrikes(attack), last = BlowFrames(attack) - 1;
            for (; f < last && since >= BlowSeconds(attack, f); f++) since -= BlowSeconds(attack, f);
            bool half = f < last && f > BlowStrikes(attack) && since > BlowSeconds(attack, f) / 2;
            return Halves(true, 2 * f + (half ? 1 : 0), last);
        }

        // From where the last blow left it, back to wound up for the next: u of the way, in so many frames.
        public static PhantomFrame PhantomReturns(string attack, int from, float u, int steps)
        {
            int step = System.Math.Min(steps, (int)(u * (steps + 1)));
            return new PhantomFrame(true, from, false, WindFrames(attack) - 1, step, steps);
        }

        public static PixelImage Phantom(string attack, BossView view, PhantomFrame f)
        {
            PixelImage image;
            switch (attack)
            {
                case "echo_general":
                {
                    GeneralPose from = f.Blow ? GeneralPose.Command : GeneralPose.Order, to = f.ThenBlow ? GeneralPose.Command : GeneralPose.Order;
                    image = f.Step == 0 ? GeneralArt.Draw(view, from, f.Frame, 1) : GeneralArt.DrawJoint(view, from, f.Frame, to, f.Then, f.Step, f.Steps, 1);
                    break;
                }
                case "echo_samurai":
                {
                    SamuraiPose from = f.Blow ? SamuraiPose.Draw : SamuraiPose.Stance, to = f.ThenBlow ? SamuraiPose.Draw : SamuraiPose.Stance;
                    image = f.Step == 0 ? SamuraiArt.Draw(view, from, f.Frame, 1) : SamuraiArt.DrawJoint(view, from, f.Frame, to, f.Then, f.Step, f.Steps, 1, 0);
                    break;
                }
                case "echo_knight":
                {
                    KnightPose from = f.Blow ? KnightPose.Smash : KnightPose.Raise, to = f.ThenBlow ? KnightPose.Smash : KnightPose.Raise;
                    image = f.Step == 0 ? KnightArt.Draw(view, from, f.Frame, 1) : KnightArt.DrawJoint(view, from, f.Frame, to, f.Then, f.Step, f.Steps, 1);
                    break;
                }
                default:
                {
                    VoidLordPose from = f.Blow ? VoidLordPose.Grasp : VoidLordPose.Reach, to = f.ThenBlow ? VoidLordPose.Grasp : VoidLordPose.Reach;
                    image = f.Step == 0 ? VoidLordArt.Draw(view, from, f.Frame, 1) : VoidLordArt.DrawJoint(view, from, f.Frame, to, f.Then, f.Step, f.Steps, 1, VoidLordArt.DoorSteps, 0);
                    break;
                }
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

        public const int BowDrawn = 8;

        // The general's bow: from let go (0) to drawn (BowDrawn), and below nothing the string shaking past where it rests.
        // Points right, its grip in the middle; the arrow lies on it while it is being drawn.
        public static PixelImage Bow(int pull, bool nocked)
        {
            const int W = 49, H = 35, Aside = 10;
            var image = new PixelImage(W, H);
            Rgba bright = Bright(KyleTint.General), plain = Plain(KyleTint.General), deep = Deep(KyleTint.General);
            float drawn = pull / (float)BowDrawn;
            int mid = H / 2, belly = 22 + Aside, reach = (int)System.Math.Round(15 - 2 * System.Math.Max(0, drawn));
            float bend = 6 + 3 * drawn;
            int TipX(float s) => (int)System.Math.Round(belly - bend * s * s - (System.Math.Abs(s) > 0.85f ? -1 : 0));
            for (int i = -reach; i <= reach; i++)
            {
                int x = TipX(i / (float)reach);
                image[x, mid + i] = bright;
                image[x - 1, mid + i] = plain;
                if (System.Math.Abs(i) < 4) image[x + 1, mid + i] = plain;
            }
            int tip = TipX(1), hand = (int)System.Math.Round(tip + (5 + Aside - tip) * drawn);
            for (int i = -reach; i <= reach; i++)
            {
                float s = 1 - System.Math.Abs(i) / (float)reach;
                int x = (int)System.Math.Round(tip + (hand - tip) * s);
                if (image[x, mid + i].A == 0) image[x, mid + i] = new Rgba(255, 214, 160, 210);
            }
            if (!nocked) return image;
            int head = hand + 22;
            for (int x = hand; x < head; x++) image[x, mid] = bright;
            for (int k = 0; k < 3; k++)
            {
                image[head - k, mid - k] = image[head - k, mid + k] = new Rgba(255, 250, 220);
                if (k > 0) image[hand + k, mid - k] = image[hand + k, mid + k] = deep;
            }
            return image;
        }

        public const int FistSize = 38, FistHeats = 5, FistClenched = 3;

        // The titan's fist over his own: knuckles of black rock with the melt showing between them, hotter by heat, its
        // fingers closing by clench. Points down.
        public static PixelImage Fist(int heat, int clench)
        {
            var image = new PixelImage(FistSize, FistSize);
            Rgba rock = new Rgba(74, 52, 46), light = new Rgba(122, 88, 70), dark = new Rgba(36, 22, 24);
            Rgba cold = new Rgba(196, 70, 20), hot = new Rgba(255, 130, 34), white = new Rgba(255, 220, 120);
            float warm = heat / (float)(FistHeats - 1) * 2;
            var melt = warm <= 1 ? cold.Mix(hot, warm) : hot.Mix(white, warm - 1);
            void Stone(float cx, float cy, float rx, float ry, int salt)
            {
                (cx, cy) = (cx + 2, cy + 2);
                for (int y = (int)(cy - ry) - 1; y <= cy + ry + 1; y++)
                    for (int x = (int)(cx - rx) - 1; x <= cx + rx + 1; x++)
                    {
                        if (x < 0 || y < 0 || x >= FistSize || y >= FistSize) continue;
                        float u = (x - cx) / rx, v = (y - cy) / ry, r = System.Math.Abs(u) * 0.45f + System.Math.Abs(v) * 0.45f + 0.55f * (float)System.Math.Sqrt(u * u + v * v);
                        r += 0.1f * (PixelNoise.Value((x - 2) / 3, (y - 2) / 3, salt) - 0.5f);
                        if (r > 1.1f) continue;
                        image[x, y] = r > 0.96f ? melt : u + v < -0.5f ? light : u + v > 0.55f ? dark : rock;
                    }
            }
            float open = FistClenched - clench;
            Stone(17, 9, 10, 9, 3);
            Stone(17, 18, 14, 8, 5);
            for (int k = 0; k < 4; k++) Stone(5.5f + 7.6f * k + (k - 1.5f) * 0.35f * open, 25 + (k == 0 || k == 3 ? -1 : 1) + 0.7f * open, 4.2f - 0.2f * open, 5.5f + 0.6f * open, 7 + k);
            Stone(28 + 0.8f * open, 19 + 0.4f * open, 4, 6, 12);
            var made = new PixelImage(FistSize, FistSize);
            for (int y = 0; y < FistSize; y++)
                for (int x = 0; x < FistSize; x++)
                {
                    var c = image[x, y];
                    if (c.A == 0) continue;
                    // The arm it hangs from is only smoke.
                    int alpha = 225 - System.Math.Max(0, 14 - y) * 15;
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
