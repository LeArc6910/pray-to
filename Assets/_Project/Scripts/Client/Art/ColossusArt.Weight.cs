using System;

namespace Game.Client
{
    // Where the royal colossus's weight goes (Docs/BossMotion.md): what it does between its attacks and at its ends. All of it
    // still by the tooth: each way is so many clicks, and only what is loose (an arm run down, the crown, the shoulders that
    // come after) goes past and back.
    static partial class ColossusArt
    {
        // Turned about: so many frames till it stands that way, then these over the time it holds there, then back.
        public const int TurnedFrom = 24, TurnedFrames = 5;
        // The frame its collar bites the floor on, and the one it comes down on its shaft again.
        public const int StepBites = 3, StepLands = 6;
        // When the steam is off and its eyes are on again.
        const int WakeLight = 3;

        // The hand of the clock in its chest, lit: the second's red, gold, white gold for noon, and the cold green of time going back.
        static readonly Rgba[] ChestHands = { new Rgba(255, 92, 70), new Rgba(255, 214, 96), new Rgba(255, 244, 198), new Rgba(104, 240, 208) };

        public static PixelImage ChestHand(int kind, int bin)
        {
            var image = new PixelImage(27, 27);
            double a = bin * Math.PI * 2 / Turns;
            var color = ChestHands[kind];
            for (int y = 0; y < 27; y++)
                for (int x = 0; x < 27; x++)
                {
                    double dx = x - 13, dy = 13 - y, along = dx * Math.Cos(a) + dy * Math.Sin(a), side = Math.Abs(-dx * Math.Sin(a) + dy * Math.Cos(a));
                    if (along < -4 || along > 11.5) continue;
                    double half = along < 0 ? 1.1 : along < 7 ? 0.9 : 1.9 * (11.5 - along) / 4.5;
                    if (side <= half) image[x, y] = along > 6 || side < 0.5 ? color.Mix(Rgba.White, 0.35f) : color;
                    else if (side <= half + 1.1) image[x, y] = Rim;
                }
            return image;
        }

        // A short scratch a tooth of the collar left on the floor.
        public static PixelImage Dragged(int length)
        {
            var image = new PixelImage(length + 2, 3);
            for (int x = 0; x < length; x++)
            {
                if (x % 4 == 3) continue;
                image[x + 1, 1] = new Rgba(20, 17, 22, 210);
                if (x % 4 < 2) image[x + 1, 2] = new Rgba(150, 128, 112, 150);
            }
            return image;
        }

        static Motion Made(Pose[] frames, bool over, float seconds, int strike = 0)
        {
            if (over) frames = Array.ConvertAll(frames, Mirrored);
            return new Motion { Frames = frames, Seconds = seconds, Strike = strike };
        }

        // To the right of the screen (over: to the left).
        static Motion Turning(bool over)
        {
            Reach inL = Own(262, 0), inR = Own(278, 0), outR = Own(306, 4), outL = Own(244, 0);
            var frames = new Pose[TurnedFrom + TurnedFrames + 11];
            Pose T(float look, float yaw, float swing, float pads = 0, float tilt = 0, float gear = 0, float bow = 0, float rise = 0, Reach? left = null, Reach? right = null, float hat = 0, float tip = 0) =>
                Set(P(rise, 0, bow, eyes: 1, pads: pads, tilt: tilt, gear: gear, hat: hat, left: left ?? inL, right: right ?? inR), look: look, yaw: yaw, swing: swing, tip: tip);
            int i = 0;
            // Both arms in against the body, a tooth each.
            frames[i++] = T(0, 0, 0, -1, 1, left: Own(254, 0), right: Own(270, 0));
            frames[i++] = T(0, 0, 0, -2, -0.5f, rise: -1, left: Own(257, 0), right: Own(273, 0));
            frames[i++] = T(0, 0, 0, -3, 1, rise: -2, bow: 1, left: Own(266, 0), right: Own(276, 0));
            frames[i++] = T(0, 0, 0, -3, 0, rise: -2, bow: 1);
            // The head.
            frames[i++] = T(0.5f, 0, -0.05f, -3, rise: -2, hat: 1);
            frames[i++] = T(1.1f, 0, -0.1f, -3, rise: -2, hat: 1);
            frames[i++] = T(0.95f, 0, -0.1f, -3, rise: -2);
            frames[i++] = T(0.95f, 0, -0.1f, -3, rise: -2);
            // The trunk on its shaft, three teeth.
            frames[i++] = T(0.95f, 0.45f, 0, -2, 1, 0.1f, rise: -1);
            frames[i++] = T(0.95f, 0.32f, 0, -2, -0.5f, 0.08f, rise: -1);
            frames[i++] = T(0.95f, 0.32f, 0, -2, 0, 0.08f, rise: -1);
            frames[i++] = T(1, 0.8f, 0.15f, -1, -1, 0.19f);
            frames[i++] = T(1, 0.66f, 0.15f, -1, 0.5f, 0.17f);
            frames[i++] = T(1, 0.66f, 0.15f, -1, 0, 0.17f);
            frames[i++] = T(1, 1.1f, 0.4f, 0, 1, 0.27f, rise: 1);
            frames[i++] = T(1, 1, 0.55f, 0, -0.5f, 0.25f, rise: 1);
            // The shoulders late, past it and stopped.
            frames[i++] = T(1, 1, 0.9f, 1, -1, 0.25f);
            frames[i++] = T(1, 1, 1.3f, -1, 2, 0.25f, rise: -1, hat: 1, tip: 2);
            frames[i++] = T(1, 1, 0.9f, -2, -1, 0.25f, rise: -1, tip: 1);
            frames[i++] = T(1, 1, 1, -1, 0, 0.25f);
            // The arm on that side out first, the other after it.
            frames[i++] = T(1, 1, 1, 0, 1, 0.25f, right: Own(311, 4));
            frames[i++] = T(1, 1, 1, 0, 0, 0.25f, right: outR);
            frames[i++] = T(1, 1, 1, 0, -1, 0.25f, right: outR, left: Own(241, 0));
            frames[i++] = T(1, 1, 1, 0, 0, 0.25f, right: outR, left: outL);
            for (int k = 0; k < TurnedFrames; k++) frames[i++] = T(1, 1, 1, 0.5f * k, k == 4 ? 0.7f : 0, 0.25f + 0.02f * k, right: outR, left: outL);
            // And back: the eyes, the trunk, the shoulders.
            frames[i++] = T(0.5f, 1, 1, 0, -1, 0.25f, right: Own(290, 0), left: outL);
            frames[i++] = T(0.05f, 1, 1, -1, 0, 0.25f, right: inR);
            frames[i++] = T(0, 0.58f, 0.95f, -1, 1, 0.14f);
            frames[i++] = T(0, 0.68f, 0.9f, -1, -0.5f, 0.17f);
            frames[i++] = T(0, 0.24f, 0.7f, -1, -1, 0.06f);
            frames[i++] = T(0, 0.34f, 0.6f, -1, 0.5f, 0.08f);
            frames[i++] = T(0, -0.08f, 0.35f, 0, 1, -0.02f);
            frames[i++] = T(0, 0, 0.1f, 0, -0.5f, 0);
            frames[i++] = T(0, 0, -0.3f, -1, 1.2f, 0, rise: -1);
            frames[i++] = T(0, 0, 0.1f, 0, -0.5f);
            frames[i] = P(eyes: 0.9f);
            return Made(frames, over, TickSeconds);
        }

        // To the right of the screen (over: to the left): the collar up off its shaft, its near teeth set in the floor, the
        // ring dragged after them, the trunk left behind and then coming over it; pressed down, and let slip back.
        static Motion Stepping(bool over)
        {
            Reach l = Own(250, 0), r = Own(286, 0), held = Own(300, 0), lag = Own(240, 0);
            Pose S(float rise, float lean, float tip, float stand, float bite, float drag, float gear, float pads = 0, float tilt = 0, float bow = 0, float look = 0.6f, Reach? left = null, Reach? right = null, float steam = 0) =>
                Set(P(rise, lean, bow, eyes: 1, pads: pads, tilt: tilt, gear: gear, steam: steam, left: left ?? l, right: right ?? r), look: look, stand: stand, bite: bite, drag: drag, tip: tip, swing: 0.25f * Math.Sign(tip));
            return Made(new[]
            {
                S(-3, 0, 0, -1, 0, 0, 0, -3, bow: 1, look: 0.3f),
                S(0, -1, -2, 3, 0, 1, 0.06f, -1, 1),
                S(2, -2, -4, 4, -1, 2, 0.14f, 0, -1, left: lag),
                S(2, -3, -5, 3, 4, 3, 0.29f, 1, 1.5f, left: lag),
                S(1, -1, -2, 2, 5, 3, 0.25f, 1, -0.5f, look: 0.8f),
                S(0, 2, 4, 1, 3, 3, 0.25f, 0, 1, look: 0.8f, right: held),
                S(-4, 3, 7, -1, 1, 3, 0.27f, -4, -2, 2, 0.8f, right: held, steam: 0.5f),
                S(-3, 2, 6, -1, 0, 3, 0.25f, -3, 1, 1, 0.8f, right: held, steam: 0.4f),
                S(1, 2, 5, 0, 0, 3, 0.25f, 1, -0.5f, look: 0.8f, right: held, steam: 0.3f),
                S(0, 2, 5, 0, 0, 3, 0.25f, 0, look: 0.8f, right: held, steam: 0.2f),
                S(0, 2, 5, 0, 0, 3, 0.25f, 0.5f, look: 0.8f, right: held),
                S(0, 2, 5, 0, 0, 3, 0.25f, 1, 0.7f, look: 0.8f, right: held),
                S(0, 1, 3, 1, 0, 1, 0.14f, 0, -1, look: 0.5f),
                S(0, 1, 3, 0, 0, 2, 0.17f, 0, 0.5f, look: 0.5f),
                S(0, 0, 1, 1, 0, 0, 0.05f, -1, 1, look: 0.2f),
                S(-1, 0, -1, 0, 0, 1, 0.08f, -1, -0.5f, look: 0),
                P(eyes: 0.9f, tilt: 0.5f),
                P(eyes: 0.9f),
            }, over, 0.05f);
        }

        // Hit on the left of the screen (over: on the right): that shoulder and the neck thrown back, the collar fast; the
        // crown rocks once, the works catch on a tooth and run on; the shoulder home by one pose more than it needs.
        static Motion Knocked(bool over)
        {
            Pose K(float swing, float tip, float look, float cant, float gear, float hat = 0, float pads = 0, float tilt = 0, float eyes = 0.6f, float shake = 0, float rise = 0) =>
                Set(P(rise, 0, 0, eyes: eyes, pads: pads, tilt: tilt, gear: gear, hat: hat, shake: shake), look: look, swing: swing, tip: tip, cant: cant);
            return Made(new[]
            {
                K(-0.9f, 7, 0.6f, 8, 0, 1, -1, -2.5f, 0.35f, rise: -1),
                K(-1.35f, 9, 0.9f, 15, 0, 2, -1, -3, 0.4f, rise: -1),
                K(-1, 5, 0.5f, -10, 0.05f, 1, 0, -1, 0.6f),
                K(-0.55f, 2, 0.2f, 7, 0.02f, 0, 0, 1, 0.7f, 1),
                K(-0.4f, -1, 0, -3, 0.06f, 0, 1, 0.5f, 0.8f, 1),
                K(0.3f, -2, -0.1f, 2, 0.33f, 1, -1, 1.5f, 1),
                K(-0.15f, 1, 0, 0, 0.23f, 0, 0, -0.8f, 0.9f),
                K(0, 0, 0, 0, 0.25f, 0, 0, 0.3f, 0.85f),
            }, over, 0.042f);
        }

        // The entrance, over and over the same length: the chains let go of it (0) and its shoulders drop, the chest comes up
        // first; the clock's first tick and its eyes together; the head and the arms by the tooth; down hard on its collar;
        // the arms torn up (Strike), rocking at the elbows; and set on the clock, the left one first.
        static Motion Entering(Pose hung)
        {
            Pose Chest(float rise, float pads, float bow, float eyes, float dim, float gear, float tilt = 0, float sway = 0, float dark = 0.6f) =>
                Set(P(rise, 0, bow, eyes: eyes, dim: dim, gear: gear, pads: pads, tilt: tilt, left: Own(262 - sway, -30), right: Own(-82 + sway, -30)), dark: dark);
            var set = P(-1, 0, 1, eyes: 1, heat: 0.3f, key: 0.3f, gear: 0.5f, pads: 1, left: Own(230, -5), right: Own(-50, -5));
            var pressed = Set(P(-8, 0, 5, eyes: 1, heat: 0.5f, key: 0.4f, gear: 0.5f, pads: -6, left: Own(244, -16), right: Own(-64, -16)), stand: -1);
            var top = P(6, 0, -5, eyes: 1, heat: 1, key: 1, gear: 0.75f, steam: 0.8f, pads: 6, hat: 3, left: Own(165, 45), right: Own(15, 45));
            return new Reel(hung).Each(5, (i, _) => i switch
                {
                    0 => Chest(-6, -7, 9, 0, 0.35f, 0, 1.5f, -5),
                    1 => Chest(-7, -9, 10, 0, 0.35f, 0, -1, 6),
                    2 => Chest(-3, -6, 10, 0.1f, 0.3f, 0, 0, 3),
                    3 => Chest(-2, -3, 8, 1, 0.12f, 0.3f, 1.4f, -2, 0),
                    _ => Chest(-2, -3, 9, 0.9f, 0.12f, 0.25f, -0.6f, 0, 0),
                })
                .Teeth(4, set).Each(4, (i, at) =>
                {
                    var p = Lerp(at, pressed, i == 0 ? 0.35f : i == 1 ? 0.8f : 1);
                    p.Shake = i > 1 ? 1 : 0;
                    p.Tilt = i % 2 == 0 ? 0.8f : -0.8f;
                    return p;
                })
                .Fall(2, top)
                // At the top the forearms go on and come back: once more at the elbow.
                .Each(8, (i, at) =>
                {
                    float left = (float)Math.Exp(-i * 0.34f), way = i % 4 < 2 ? 1 : -1, ring = i % 2 == 0 ? 1 : -1;
                    var p = Lerp(at, P(3, 0, -3, eyes: 1, heat: 0.7f, key: 1.5f, gear: 1.25f, steam: 0.6f, pads: 3, left: Own(163, 40), right: Own(17, 40)), (i + 1) / 8f);
                    p.Lean += ring * 2 * left;
                    p.Tilt += ring * 3 * left;
                    p.Left.Turn -= way * 13 * left;
                    p.Right.Turn += way * 10 * left;
                    p.Left.Lift += way * 9 * left;
                    p.Right.Lift += way * 9 * left;
                    return p;
                })
                .Each(8, (i, at) =>
                {
                    // The left down by four teeth; the right waits for it, then the same.
                    float Down(int k) => Math.Max(0, Math.Min(1, (k / 2 + (k % 2 == 0 ? 1.15f : 1)) / 3f));
                    float l = i < 6 ? Down(i) : 1, r = i < 2 ? 0 : Down(i - 2), all = (i + 1) / 8f;
                    var p = Lerp(at, P(key: 2, gear: 1.5f), all);
                    p.Left = Own(163 + 82 * l, 40 - 42 * l);
                    p.Right = Own(17 - 97 * r, 40 - 42 * r);
                    p.Tilt = i % 2 == 0 ? -1.5f : 0.6f;
                    return p;
                }).Done(0.08f, 18);
        }

        // Stunned: the left elbow gives first and that shoulder goes with it, then the right; the shoulders lock, and the heavy
        // ends swing on past and back, less each time, the right a little behind the left.
        static Motion Breaking(Pose slumped)
        {
            var hit = P(2, -4, -3, eyes: 1, heat: 0.8f, tilt: 2, hat: 2, left: Own(200, 15), right: Own(340, 15));
            var limp = Lerp(hit, slumped, 0.45f);
            limp.Left = Own(250, -24);
            limp.Right = Own(332, 8);
            (limp.Tilt, limp.Tip, limp.Cant, limp.Dark, limp.Spin) = (4, -5, -9, 0.4f, 0);
            Pose Sway(Pose p, int i)
            {
                float Way(float at) => at < 0 ? 0 : 24 * (float)Math.Exp(-at * 0.17f) * (float)Math.Cos((at + 1) * 0.8f);
                p.Left.Turn += Way(i + 2);
                p.Right.Turn += Way(i) * 0.9f;
                return p;
            }
            return new Reel(hit).Each(1, (_, at) => at).Fall(2, limp).Fall(2, slumped)
                .Each(BrokenFall - 5, (i, at) =>
                {
                    var p = Sway(at, i);
                    float left = (float)Math.Exp(-i * 0.7f), way = i % 2 == 0 ? 1 : -1;
                    p.Tilt += way * 3 * left;
                    p.Rise -= i == 0 ? 2 : 0;
                    p.Cant += i < 6 ? (i % 4 < 2 ? 7 : -5) * (float)Math.Exp(-i * 0.3f) : 0;
                    p.Spin = 1 + (i + 1) / 3f;
                    return p;
                })
                // Hanging there: a breath of steam, its arms still swinging under it, the loose cog going round for nothing.
                .Each(24, (i, _) =>
                {
                    float breath = 0.5f - 0.5f * (float)Math.Cos((i + 1) * Math.PI / 6);
                    var p = slumped;
                    p.Left.Turn -= 7 * (float)Math.Sin((i + 1) * Math.PI / 12);
                    p.Right.Turn -= 6 * (float)Math.Sin((i - 1) * Math.PI / 12);
                    p.Rise += 2 * breath;
                    p.Bow -= 2 * breath;
                    p.Pads += 2.4f * breath;
                    p.Steam = 0.3f + 0.7f * breath;
                    p.Eyes = 0.08f + 0.1f * breath;
                    p.Spin = 1 + (i + 1) / 3f;
                    return p;
                }).Done(0.06f);
        }

        // Out of it: the steam stops and the eyes light; the head up by two teeth; then one arm, then the other.
        static Motion Waking(Pose slumped)
        {
            var dark = slumped;
            (dark.Steam, dark.Spin) = (0, 0);
            var lit = dark;
            (lit.Eyes, lit.Dark, lit.Dim, lit.Cant, lit.Gear) = (1, 0, 0, 0, 0.5f);
            var headed = Set(P(-4, 0, 1, eyes: 1, pads: -3, key: 0.7f, gear: 0.75f, left: slumped.Left, right: slumped.Right, tilt: 1));
            var armed = P(-2, 0, 0, eyes: 1, pads: 0, key: 0.9f, gear: 0.75f, left: Own(247, 0), right: slumped.Right, tilt: -1);
            return new Reel(dark).Each(WakeLight, (i, at) => i < 2 ? at : lit).Each(1, (_, at) => lit).Teeth(2, headed).Teeth(2, armed).Teeth(2, P(key: 1, gear: 1, left: Own(247, 0), right: Own(278, 0)))
                .Each(1, (_, at) => P(key: 1, gear: 1)).Done(0.05f);
        }

        // Its end. Struck, it is pressed down on its shaft and everything in it runs backwards; then it ticks on, a step lower
        // with each, the left shoulder out of its socket and the trunk going over after it. The clock in its chest goes out by
        // steps and has stopped by the third, before the crown slides off; it hangs on the last tooth, and lets go.
        static Motion Ending()
        {
            int lands = (int)Math.Round(LetsGo / DieFrame) + 4;
            return new Reel(P()).Each(lands + 20, (i, _) =>
            {
                float s = i * DieFrame;
                if (s < RunsBack)
                {
                    float left = 1 - s / RunsBack, way = i % 2 == 0 ? 1 : -1;
                    bool down = i < 2;
                    return Set(P(down ? -6 : 2, way * 3 * left, down ? 4 : -2 - 3 * left, eyes: 1, heat: down ? 1 : 0.8f, tilt: way * 3 * left, hat: down ? 0 : 5 * left, pads: down ? -6 : 4 * left), stand: down ? -1 : 0);
                }
                if (s < LastTicks[0])
                {
                    float u = (s - RunsBack) / (LastTicks[0] - RunsBack);
                    return Set(P(1 - 3 * u, i % 4 < 2 ? 1 : -1, -2 + 4 * u, eyes: i % 3 == 0 ? 0.4f : 0.9f, heat: 0.6f - 0.5f * u, shake: 1, key: -3 * u * (2 - u), gear: -4 * u * (2 - u), steam: 0.9f, pads: 1 - 2 * u + i % 2, tilt: (i % 2 == 0 ? 1 : -1) + 2 * u, hat: i % 3),
                        tip: -2 * u, cant: (i % 4 < 2 ? 4 : -5) * u, dark: u < 0.5f ? 0.15f : 0.3f);
                }
                int ticks = 0;
                while (ticks < LastTicks.Length && s >= LastTicks[ticks] - 0.001f) ticks++;
                float Of(params float[] steps) => steps[Math.Min(steps.Length, ticks) - 1];
                // The crown: askew, over the brow, and down the side that has gone until the horn there holds it.
                float cant = Of(-8, -17, -28, -40, -54), slid = Of(0, -1, -3, -7, -12), tip = Of(-3, -4, -6, -7, -9), out_ = Of(3, 4, 5, 5.5f, 6), dark = Of(0.5f, 0.7f, 0.85f, 0.95f, 1), sunk = Of(-3, -4, -6, -7, -9);
                // Its hands stop for good on the third.
                float gear = 0.25f * Math.Min(3, ticks);
                if (s < LetsGo)
                {
                    float since = s - LastTicks[ticks - 1];
                    bool kick = since < DieFrame * 0.9f, stuck = ticks == LastTicks.Length && since > 0.12f;
                    return Set(P(sunk + (kick ? 1.5f : 0), 0, 2 + 1.2f * ticks - (kick ? 2 : 0), eyes: (0.8f - 0.14f * ticks) * (stuck && i % 5 < 2 ? 0.3f : 1), heat: 0, shake: stuck && i % 3 == 0 ? 1 : 0, gear: gear + (kick && ticks <= 3 ? 0.06f : 0),
                            steam: 0.6f - 0.1f * ticks, pads: -1 - (stuck ? i % 2 : 0), tilt: out_ + (kick ? -2 : 0), dim: 0.05f * ticks),
                        tip: tip + (kick ? 2 : 0), cant: cant + (kick ? 8 : 0), crownX: slid, dark: dark);
                }
                // Down into its works, bouncing once; the crown caught on its horn, and the last of its light gone.
                float fell = (i - lands + 4) / 4f, after = (i - lands) * DieFrame;
                if (fell < 1) return Set(P(-9 - 5 * fell * fell, 0, 8 + 2 * fell, eyes: 0.2f, gear: gear, pads: -2 - 3 * fell, tilt: 6, steam: 0.2f, dim: 0.25f, hat: -5 * fell), tip: -9 - 3 * fell, cant: -54 - 10 * fell, crownX: -12 - 8 * fell, dark: 1);
                int k = i - lands;
                float ring = k < 8 ? (float)Math.Exp(-k * 0.4f) * (k % 2 == 0 ? 1 : -1) : 0, drop = Math.Min(1, after / 0.35f);
                return Set(P(-14 + (k == 1 || k == 2 ? 2 : 0), ring, 10 + 3 * drop * drop, eyes: k == 1 || k == 5 ? 0.2f : 0, gear: gear, pads: -5 + (k == 1 ? 2 : 0), tilt: 6 + ring * 2, steam: Math.Max(0, 0.8f - after), dim: 0.25f + 0.2f * Math.Min(1, after / 0.6f), hat: -5 + (k == 1 ? 4 : k == 2 ? 2 : 0) + 3 * drop * drop),
                    tip: -12 + ring * 1.5f, cant: -64 + ring * 9, crownX: -20, dark: 1);
            }).Done(DieFrame, lands);
        }
    }
}
