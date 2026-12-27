using System;
using System.Collections.Generic;

namespace Game.Client
{
    // One blow of the silk mother's on its way, as its mark tells it (WorldView.SilkMother.cs).
    sealed class SpiderStroke
    {
        public readonly int Cause, Beat;
        // When its mark showed, and when it lands (seconds, the view's clock).
        public readonly float Shown, Lands;
        public readonly SpiderPose Blow;
        // The way she turns for it; none for one all round her. And where it begins and ends, for one she goes by herself.
        public readonly Game.Core.Vec2 From, To;
        public Game.Core.Vec2 Way;

        public SpiderStroke(int cause, int beat, float shown, float lands, SpiderPose blow, Game.Core.Vec2 way, Game.Core.Vec2 from, Game.Core.Vec2 to) =>
            (Cause, Beat, Shown, Lands, Blow, Way, From, To) = (cause, beat, shown, lands, blow, way, from, to);
    }

    // The silk mother on the beats of her attacks (Docs/BossRemake.md 3): silk shot into the floor for every peg, and her
    // front feet hooked in the threads and drawn back again for every time they fall. And the peg itself.
    static partial class SpiderArt
    {
        // Longest a blow is held where it struck before she draws back for the next.
        const float StaysDown = 0.3f;

        public static bool OfThreads(string beat) => Begins(beat, "pull") || Begins(beat, "snap") || Begins(beat, "sway") || Begins(beat, "weave") || Begins(beat, "lace") || Begins(beat, "cell") || Begins(beat, "knot");

        // Those a peg's own thread to someone falls by: it is drawn tight for them.
        public static bool Tautens(string beat) => OfThreads(beat) && !Begins(beat, "weave") && !Begins(beat, "lace") && !Begins(beat, "cell");

        static bool Begins(string beat, string name) => beat.StartsWith(name, StringComparison.Ordinal);

        public static SpiderPose BlowOfBeat(string attack, string beat) =>
            Begins(beat, "glide") ? SpiderPose.Rush
            : Begins(beat, "swing") ? SpiderPose.Rise
            : beat == "crash" || Begins(beat, "fall") ? SpiderPose.Land
            : OfThreads(beat) || Begins(beat, "taut") || Begins(beat, "strum") || Begins(beat, "wave") || Begins(beat, "hunt") || Begins(beat, "flood") ? SpiderPose.Snap
            : Begins(beat, "quake") || Begins(beat, "thud") ? SpiderPose.Slam
            : Begins(beat, "tear") ? SpiderPose.Stab
            // The feet of the eight legs are the pegs: they are driven by the same stamp.
            : Begins(beat, "leg") || attack == "eight_legs" || beat == "under" ? SpiderPose.Slam
            : beat == "bite" ? SpiderPose.Bite
            : beat == "near" || beat == "seep" || Begins(beat, "reel") || Begins(beat, "swell") ? SpiderPose.Spit
            : beat == "arc" || attack == "leg_stab" ? SpiderPose.Stab
            : SpiderPose.Shoot;

        // A beat that runs on by itself after its first blow: she lets the threads go once and it runs down them.
        public static bool RunsOn(string beat) => Begins(beat, "reel");

        // What falls off her without her doing anything for it: the dew where she turns.
        public static bool Idly(string beat) => Begins(beat, "dew");

        // What comes with another blow of hers and is none of its own.
        public static bool Beside(string beat) => beat == "webs" || Begins(beat, "core");

        // The frame of being hauled up in which she hangs clear of the floor, all her legs folded under the thread.
        public static readonly int HangFrame = FramesOf(SpiderPose.Rise) / 3;
        // How long she takes up onto it, and a frame of her braking after a thread.
        const float UpSeconds = 0.18f, SkidFrame = 0.045f;

        static SpiderPose WindUpOf(SpiderPose blow) => blow switch
        {
            SpiderPose.Snap => SpiderPose.Tug,
            SpiderPose.Slam => SpiderPose.Splay,
            SpiderPose.Spit => SpiderPose.Gape,
            SpiderPose.Stab => SpiderPose.Cock,
            SpiderPose.Shoot => SpiderPose.Spin,
            _ => SpiderPose.Rear,
        };

        // Her pose for the strokes (in the order they land), or false when none has her.
        // Hang: how high she is on her thread to the roof, from the floor (0) to where she swings (1).
        public static bool StrokeFrame(IReadOnlyList<SpiderStroke> strokes, float now, out SpiderPose pose, out int frame, out SpiderStroke stroke, out float hang)
        {
            hang = 0;
            int Wound(SpiderPose up, float begins, float ends) => WindFrame(up, (now - begins) / Math.Max(0.01f, ends - begins), ends - begins, now);
            SpiderStroke last = null, next = null;
            foreach (var one in strokes)
            {
                if (one.Lands <= now) last = one;
                else
                {
                    next = one;
                    break;
                }
            }
            if (next != null)
            {
                float from = last == null ? next.Shown : Math.Max(next.Shown, last.Lands + Math.Min(StaysDown, 0.4f * (next.Lands - last.Lands)));
                bool hung = last?.Blow == SpiderPose.Rise;
                if (hung) from = last.Lands;
                if (next.Blow == SpiderPose.Rush && now >= from)
                {
                    // Low over the thread, then off down it with her legs folded.
                    stroke = next;
                    float off = next.Lands - Game.Core.World.GlideSeconds;
                    if (now >= off) (pose, frame) = (SpiderPose.Glide, Along(SpiderPose.Glide, (now - off) / Game.Core.World.GlideSeconds));
                    else (pose, frame) = (SpiderPose.Crouch, Wound(SpiderPose.Crouch, from, off));
                    return true;
                }
                if (next.Blow == SpiderPose.Rise || next.Blow == SpiderPose.Land)
                {
                    float off = next.Lands - (next.Blow == SpiderPose.Rise ? Game.Core.World.SwingSeconds : Game.Core.World.GlideSeconds), up = Math.Max(from, off - UpSeconds);
                    float drop = next.Blow == SpiderPose.Land ? StrikeFrame(SpiderPose.Land) * FrameSeconds(SpiderPose.Land, 0) : 0;
                    if (hung || now >= from)
                    {
                        stroke = next;
                        if (drop > 0 && now >= next.Lands - drop)
                        {
                            // Let go: down with the legs opening.
                            float fallen = (now - next.Lands + drop) / drop;
                            (pose, frame, hang) = (SpiderPose.Land, Math.Clamp((int)(fallen * StrikeFrame(SpiderPose.Land)), 0, StrikeFrame(SpiderPose.Land) - 1), 1 - fallen);
                        }
                        else if (hung || now >= off) (pose, frame, hang) = (SpiderPose.Hang, HangFrameOf(next.Blow == SpiderPose.Rise ? (now - off) / Game.Core.World.SwingSeconds : 0, hung ? now - last.Lands : 9, now), 1);
                        else if (now >= up) (pose, frame, hang) = (SpiderPose.Rise, Math.Min(HangFrame, (int)((now - up) / Math.Max(0.01f, off - up) * (HangFrame + 1))), (now - up) / Math.Max(0.01f, off - up));
                        else (pose, frame) = (SpiderPose.Gather, Wound(SpiderPose.Gather, from, up));
                        return true;
                    }
                }
                int strike = StrikeFrame(next.Blow);
                float swing = Math.Min(strike * FrameSeconds(next.Blow, 0), 0.5f * (next.Lands - from));
                if (strike > 0 && now >= from && next.Lands - swing - from < 0.1f)
                {
                    // Too soon for drawing back: straight on to it.
                    (pose, frame, stroke) = (next.Blow, strike - 1, next);
                    return true;
                }
                if (strike > 0 && swing > 0 && now >= next.Lands - swing)
                {
                    (pose, stroke) = (next.Blow, next);
                    frame = Math.Clamp((int)((now - next.Lands + swing) / swing * strike), 0, strike - 1);
                    return true;
                }
                if (now >= from)
                {
                    (pose, stroke) = (WindUpOf(next.Blow), next);
                    frame = Wound(pose, from, next.Lands - swing);
                    return true;
                }
            }
            if (last != null)
            {
                float left = now - last.Lands;
                if (last.Blow == SpiderPose.Rise && left < StaysDown)
                {
                    // The last of her swings, and nothing after it: let down again, the legs opening for the floor.
                    float down = left / StaysDown;
                    int opens = StrikeFrame(SpiderPose.Land);
                    (pose, frame) = down < 0.6f ? (SpiderPose.Hang, HangFrameOf(0, left, now)) : (SpiderPose.Land, Math.Min(opens - 1, (int)((down - 0.6f) / 0.4f * opens)));
                    (stroke, hang) = (last, 1 - down * down);
                    return true;
                }
                if (last.Blow == SpiderPose.Rush && left < SkidFrame * FramesOf(SpiderPose.Skid))
                {
                    (pose, frame, stroke) = (SpiderPose.Skid, (int)(left / SkidFrame), last);
                    return true;
                }
                var blow = last.Blow;
                if (blow == SpiderPose.Rise) (blow, left) = (SpiderPose.Land, left - StaysDown);
                for (int f = StrikeFrame(blow); blow != SpiderPose.Rush && f < FramesOf(blow); f++)
                {
                    left -= FrameSeconds(blow, f);
                    if (left >= 0) continue;
                    (pose, frame, stroke) = (blow, f, last);
                    return true;
                }
            }
            (pose, frame, stroke) = (SpiderPose.Idle, 0, null);
            return false;
        }

        // A strand lying along the floor, dark under it and beaded with dew; lit, shaken and white.
        public static PixelImage Strand(int lengthPx, bool lit)
        {
            var image = new PixelImage(Math.Max(1, lengthPx), 4);
            Rgba dark = new Rgba(12, 6, 18, 150), silk = new Rgba(190, 198, 204), pale = new Rgba(250, 252, 248), bead = new Rgba(159, 227, 93);
            for (int x = 0; x < image.Width; x++)
            {
                image[x, 1] = lit || x % 7 == 3 ? pale : silk;
                image[x, 2] = lit ? silk : dark;
                if (lit) image[x, 3] = dark;
                if (x % 16 != 8) continue;
                image[x, 0] = image[x, 2] = bead;
                image[x, 1] = pale;
            }
            return image;
        }

        static int Along(SpiderPose pose, float progress) => Math.Clamp((int)(progress * FramesOf(pose)), 0, FramesOf(pose) - 1);

        // ---- The cocoon her web hangs by ----

        public const int CocoonWidth = 30, CocoonHeight = 44, CocoonFoot = 38;

        // Somebody bound up in silk, stood on the floor and tied to the roof: a tall white bundle, wound round and round
        // on the slant, narrow at the neck where the thread goes up, a dark shape in it that stirs now and then; guys of
        // silk from its foot. Cracks: 0 whole, 1 a rent with green in it, 2 torn open down its front, about to give.
        public static PixelImage CocoonTile(int frame, int cracks)
        {
            var image = new PixelImage(CocoonWidth, CocoonHeight);
            Rgba dark = new Rgba(12, 6, 18), dim = new Rgba(104, 110, 128), low = new Rgba(150, 158, 170), silk = new Rgba(206, 214, 212), pale = new Rgba(246, 250, 244), bead = new Rgba(159, 227, 93), hot = new Rgba(214, 255, 150);
            const int cx = CocoonWidth / 2;
            const float top = 5, foot = CocoonFoot;
            int stir = frame % 4 == 1 ? 1 : frame % 4 == 3 ? -1 : 0;
            for (int x = -12; x <= 12; x++)
                for (int y = -3; y <= 3; y++)
                    if (x * x / 144f + y * y / 9f <= 1) image[cx + x, CocoonFoot + y] = dark.WithAlpha(120);
            for (int y = 0; y < top; y++) image[cx, y] = y % 3 == 0 ? pale : silk;
            for (int i = 0; i < 6; i++)
            {
                float way = (20 + i * 28) * MathF.PI / 180, far = 11 + i % 2 * 2;
                for (float d = 4; d < far; d += 0.5f)
                    image[cx + (int)MathF.Round(MathF.Cos(way) * d * 1.05f), CocoonFoot + (int)MathF.Round(MathF.Sin(way) * d * 0.35f)] = d > far - 1.5f ? pale : silk;
            }
            for (int y = (int)top; y <= CocoonFoot; y++)
            {
                float u = (y - top) / (foot - top);
                // A neck, shoulders, and in again to the feet.
                float half = 8.4f * MathF.Pow(MathF.Sin(MathF.PI * MathF.Min(1, 0.06f + 0.86f * MathF.Pow(u, 0.72f))), 0.75f);
                for (int x = -9; x <= 9; x++)
                {
                    if (Math.Abs(x) > half + 0.4f) continue;
                    float side = x / Math.Max(1, half);
                    // Wound round: bands dipping across the front, each with its own lit edge.
                    int band = ((int)MathF.Floor(y + 2.6f * side * side - 0.45f * x) % 5 + 5) % 5;
                    var c = Math.Abs(x) > half - 0.8f ? dim : side < -0.25f ? (band == 0 ? pale : silk) : side < 0.45f ? (band == 0 ? pale : band == 4 ? low : silk) : band == 0 ? silk : low;
                    // Who is in it, dark behind the silk: a head and shoulders, bowed.
                    float hx = (x - stir) / 3.2f, hy = (u - 0.3f) / 0.11f, bx = (x - stir * 0.5f) / 4.6f, by = (u - 0.6f) / 0.24f;
                    if ((hx * hx + hy * hy < 1 || bx * bx + by * by < 1) && band != 0) c = c.Mix(dark, 0.42f);
                    image[cx + x, y] = c;
                }
            }
            // Torn: the rent from the shoulder down, venom's light in it, ends of silk hanging off its lips.
            int torn = cracks == 0 ? 0 : cracks == 1 ? 11 : 22;
            for (int k = 0; k < torn; k++)
            {
                int y = 13 + k, x = cx - 2 + (k / 3 % 3) - (k > 12 ? 1 : 0), wide = cracks == 2 ? 2 + (k % 5 == 2 ? 1 : 0) : 1;
                for (int w = 0; w < wide; w++) image[x + w, y] = w == 0 && k % 4 != 0 ? bead : k % 3 == frame % 3 ? hot : bead;
                image[x - 1, y] = dark;
                if (k % 5 == 1) image[x + wide, y] = pale;
                if (k % 5 == 1) image[x + wide + 1, y + 1] = pale;
            }
            return image;
        }

        // A drop of dew hanging off her thread, green with what is in her.
        public static PixelImage DewDrop()
        {
            var palette = new Dictionary<char, Rgba> { ['o'] = new Rgba(24, 48, 20), ['g'] = new Rgba(96, 168, 62), ['v'] = new Rgba(159, 227, 93), ['h'] = new Rgba(226, 255, 190), ['w'] = Rgba.White };
            return PixelImage.FromRows(palette,
                "....oo....",
                "....vo....",
                "...ovvo...",
                "...ohvo...",
                "..ohhvvo..",
                ".ohwhvvgo.",
                ".ohwhvvgo.",
                "ohhhvvvggo",
                "ohhvvvvggo",
                "ovvvvvgggo",
                ".ovvvgggo.",
                "..oggggo..",
                "...oooo...");
        }

        // ---- The peg a thread runs from ----

        public const int PegWidth = 26, PegHeight = 24;
        // How high over the bottom of its tile its thread is tied (tiles).
        public const float PegTied = 0.95f;

        // A black barb of her own leg driven into the floor and lashed down with silk: strands pegged out round its foot,
        // the lump of silk about it, the sickly bead in the knot winking as its thread hums.
        public static PixelImage PegTile(int variant, int frame)
        {
            var image = new PixelImage(PegWidth, PegHeight);
            Rgba dark = new Rgba(12, 6, 18), shell = new Rgba(48, 32, 58), edge = new Rgba(98, 72, 112), silk = new Rgba(206, 214, 212), pale = new Rgba(244, 248, 240), dim = new Rgba(128, 138, 146), bead = new Rgba(159, 227, 93);
            const int cx = PegWidth / 2, foot = PegHeight - 8;
            for (int x = -7; x <= 7; x++)
                for (int y = -3; y <= 3; y++)
                    if (x * x / 49f + y * y / 9f <= 1) image[cx + x, foot + y] = dark.WithAlpha(120);
            for (int i = 0; i < 8; i++)
            {
                float way = (i + 0.35f * (variant % 3)) * MathF.PI / 4, far = 9 + (i * 5 + variant) % 4;
                for (float d = 2; d < far; d += 0.5f)
                {
                    int x = cx + (int)MathF.Round(MathF.Cos(way) * d), y = foot + (int)MathF.Round(MathF.Sin(way) * d * 0.6f);
                    image[x, y] = d > far - 1.5f ? pale : i % 2 == 0 ? silk : dim;
                }
            }
            int lean = variant % 2 == 0 ? 1 : -1;
            for (int k = 0; k < 15; k++)
            {
                int y = foot - k, x = cx + lean * (k / 5);
                int half = k < 9 ? 1 : 0;
                for (int w = -half - 1; w <= half + 1; w++) image[x + w, y] = Math.Abs(w) > half ? dark : w < 0 ? edge : shell;
            }
            image[cx + lean * 3, foot - 15] = dark;
            // The lump of silk, and the turns of it.
            for (int y = -4; y <= 1; y++)
                for (int x = -4; x <= 4; x++)
                {
                    float r = x * x / 18f + (y + 1.5f) * (y + 1.5f) / 8f;
                    if (r <= 1) image[cx + x, foot + y] = r > 0.72f ? dim : (x + 2 * y + 12) % 3 == 0 ? pale : silk;
                }
            for (int x = -2; x <= 2; x++) image[cx + x + lean * 1, foot - 8 - (x + 2) / 3] = x % 2 == 0 ? pale : silk;
            image[cx, foot - 2] = frame == 1 ? pale : bead;
            image[cx + 1, foot - 2] = frame == 2 ? bead : bead.WithAlpha(170);
            return image;
        }
    }
}
