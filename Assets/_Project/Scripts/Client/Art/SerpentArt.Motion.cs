using System;

namespace Game.Client
{
    // One picture of the serpent's body: the pose, how far into it, and for a wind-up the blow it gathers itself out of
    // (Idle: from rest). For Plunge, After is Enter when there is no deep water for its fin to run through.
    readonly struct SerpentLook : IEquatable<SerpentLook>
    {
        public readonly SerpentPose Pose, After;
        public readonly int Frame;
        public SerpentLook(SerpentPose pose, int frame, SerpentPose after = SerpentPose.Idle) => (Pose, Frame, After) = (pose, frame, after);
        public bool Equals(SerpentLook other) => Pose == other.Pose && Frame == other.Frame && After == other.After;
        public override bool Equals(object other) => other is SerpentLook look && Equals(look);
        public override int GetHashCode() => ((int)Pose * 64 + (int)After) * 256 + Frame;
        public override string ToString() => After == SerpentPose.Idle ? $"{Pose}/{Frame}" : $"{Pose}.{After}/{Frame}";
    }

    // How the tide serpent moves from one picture to the next (Docs/BossMotion.md). Everything goes through it from the
    // head to the tail: the head leads and the coils come after, a swelling runs down the neck into the loops as it
    // breathes and as it holds a blow, and into the water it goes head first until only the fin is left.
    static partial class SerpentArt
    {
        // Frames a blow is held in while it goes on, drawn after the last of its own.
        public const int HoldFrames = 8;
        // How deep it has to go (pixels) for nothing to be left of it over the water, and how far over the row its coils
        // rest on the water lies then: the middle of the body as it swims.
        const float Gone = 46, WaterUp = 11;
        // How far it goes in one crawl, in tiles: the head reaches out, the coils are drawn up after it.
        public const float Crawl = 2f;
        const float Planted = 0.55f, Turn = 2 * (float)Math.PI;

        static float Clamp01(float u) => Math.Max(0, Math.Min(1, u));

        // Between two poses with the head so far along and the coils so far.
        static Pose Led(Pose a, Pose b, float head, float coils)
        {
            Pose first = Lerp(a, b, head), then = Lerp(a, b, coils);
            (then.HeadAhead, then.HeadUp, then.Flare, then.Throat, then.Glow, then.Spray) = (first.HeadAhead, first.HeadUp, first.Flare, first.Throat, first.Glow, first.Spray);
            then.Bent = Bend.Led(first.Bent, then.Bent);
            return then;
        }

        static Pose KeyOf(SerpentPose windUp) => windUp switch
        {
            SerpentPose.Coil => Coiled,
            SerpentPose.Draw => Drawn,
            SerpentPose.Puff => Puffed,
            SerpentPose.Dive => Dived,
            SerpentPose.Wind => Wound,
            SerpentPose.Loom => Loomed,
            SerpentPose.Flare => Flared,
            _ => Risen,
        };

        // A wind-up: its weight goes the other way first, then the head leads and the coils are drawn after it; the last
        // of it is held at its tightest, trembling.
        static Pose WindUpPose(SerpentPose pose, int f, SerpentPose after)
        {
            int count = FramesOf(pose);
            float t = f / (count - 1f);
            Pose key = KeyOf(pose), from = after == SerpentPose.Idle ? Rest : HeldAfter(after);
            // The tail is high early and held there: it is the tell.
            var p = Led(from, key, Smooth((t - 0.04f) / 0.6f), Smooth((t - 0.14f) / 0.56f));
            float gather = (float)Math.Sin(Math.PI * Clamp01(t / 0.34f)), low = key.HeadUp < 0 ? 1 : -1;
            p.HeadUp += 2.6f * low * gather;
            p.Squash += 0.05f * low * gather;
            p.Shove -= 2.5f * gather;
            p.Writhe = Math.Max(p.Writhe, 1.2f);
            p.Wave = t * Turn * (pose == SerpentPose.Wind ? 2.4f : 1.4f);
            (p.Bulge, p.Ripple) = (1.6f * Clamp01(t * 6), t * 1.25f);
            if (t >= 0.8f)
            {
                float quiver = (f & 1) == 0 ? 1 : -1;
                p.HeadUp += 0.7f * quiver;
                p.HeadAhead -= 0.6f + 0.5f * quiver;
                p.Flare += 0.4f * quiver;
            }
            return p;
        }

        static Pose HeldAfter(SerpentPose blow)
        {
            var known = BlowOf(blow);
            if (known == null) return Rest;
            var p = known.Value.Frames[Math.Min(StrikeFrame(blow) + 3, known.Value.Frames.Length - 1)];
            p.Spray = 0;
            return p;
        }

        // At full stretch while the blow goes on: what it throws comes up through its neck in swells, the coils working.
        static Pose Hold(SerpentPose blow, int k)
        {
            var p = BlowOf(blow).Value.Frames[StrikeFrame(blow) + 1];
            float u = k / (float)HoldFrames, s = (float)Math.Sin(u * Turn), c = (float)Math.Cos(u * Turn);
            p.HeadAhead += 0.7f * c;
            p.HeadUp += 0.9f * s;
            p.Flare += 0.6f * s;
            p.Squash += 0.015f * c;
            p.Writhe = Math.Max(2, Math.Abs(p.Writhe));
            p.Wave = u * Turn;
            // From the coils up into the jaws when it is spitting, from the head down the body otherwise.
            (p.Bulge, p.Ripple) = (2, blow == SerpentPose.Spit || blow == SerpentPose.Spout ? 0.9f - u : u);
            return p;
        }

        // At rest, its head high: a slow breath lifts the neck and swells from the throat down it, then goes on round the
        // coil as one broad swelling; the neck leans a little and the head comes after it. The lowest loop lies still, and
        // so does the hollow the coil lies round. Near the end of a breath a shiver goes through the frills.
        static Pose Resting(int f)
        {
            float u = f / (float)FramesOf(SerpentPose.Idle), s = (float)Math.Sin(u * Turn), late = (float)Math.Sin(u * Turn - 0.9f);
            float shiver = f >= 11 && f <= 13 ? (f & 1) == 0 ? 1.8f : 0.7f : 0;
            var p = With(P(0.3f + 1.1f * late, 1.6f + 1.4f * s, 0.6f + 0.4f * s + shiver, 0.5f * Math.Max(0, s)), bow: 0.8f + 1.2f * (float)Math.Sin(u * Turn + 0.3f), aside: 1.3f * late, limp: 0.6f, tilt: 0.05f * late, roll: 0.05f * late, round: 1.2f);
            p.Wave = u * Turn;
            if (u < 0.5f) (p.Bulge, p.Ripple) = (1.7f * (float)Math.Sin(u * Turn), u * 0.5f);
            return p;
        }

        // The pose the rest begins and ends in: what the others come back to.
        static Pose Rested => Resting(0);

        // Where the back of the coil is in a crawl, from where the body stands (pixels): left lying on the floor as the body
        // goes on over it, then drawn up.
        static float Left(float at)
        {
            const float reach = Crawl * 16 * Planted / 2;
            return at < Planted ? reach * (1 - 2 * at / Planted) : reach * (2 * Smooth((at - Planted) / (1 - Planted)) - 1);
        }

        // Over dry floor, slowly, loop after loop: the back of the coil stays where it lies while the head and the front of the
        // loop go on ahead and the coil is drawn out long, then the back is drawn up into the place they made.
        static Pose Crawling(int f)
        {
            float u = f / (float)FramesOf(SerpentPose.Walk), at = (u + Planted / 2) % 1, back = Left(at);
            float drawn = at < Planted ? 0 : (float)Math.Sin(Math.PI * (at - Planted) / (1 - Planted));
            float front = 6.5f - 0.35f * back, s = (float)Math.Sin(u * Turn);
            var p = Stretched(back, front, 2.2f * s);
            p.HeadUp += 2.2f * drawn;
            p.Squash += 0.05f * drawn;
            p.Bent.Round = 2.2f * drawn;
            (p.Wave, p.Bulge, p.Ripple) = (Math.Max(0, at - Planted) / (1 - Planted) * Turn * 0.8f, 1.6f * drawn, 0.3f * Clamp01((at - Planted) / (1 - Planted)));
            return p;
        }

        // Drawn out along the floor: the back of the coil here, the front of it there, the neck leaning out over the front.
        static Pose Stretched(float back, float front, float sway)
        {
            float longer = Clamp01((front - back + 5) / 23);
            return With(P(12.5f + 4 * longer, -1.5f - 4 * longer, 0.5f, squash: -0.04f * longer), bow: 0.8f * sway - 1.5f, aside: sway, limp: 0.7f, tilt: 0.04f - 0.12f * longer, roll: 0.06f * sway,
                reach: front - back, flat: 0.14f * longer, shove: back);
        }

        // Setting off: the head goes out ahead first, low, while the coils lie where they lay; then as it crawls (Crawling 4).
        public const int StartFrames = 4;
        public const float StartTiles = Crawl / 4;

        static Pose Starting(int f)
        {
            float k = (f + 1f) / StartFrames, head = Smooth(k * 1.7f);
            float back = -16 * StartTiles * (f + 0.5f) / StartFrames;
            var p = Lerp(Rested, Stretched(back, 9 * Smooth(k), 1.5f * k), head);
            (p.Shove, p.Bent.Reach) = (back, 9 * Smooth(k) - back);
            p.HeadAhead += 2.5f * (float)Math.Sin(Math.PI * k);
            return p;
        }

        // Coming to a stop: the head draws back up over the coil, and the back of the coil comes round after it, a little too
        // far, and lies still. From where it was left behind, and from where it was drawn up already.
        public const int HaltFrames = 7;
        public const float HaltSeconds = 0.05f;
        public static int HaltOf(float crawl) => Left((crawl + Planted / 2) % 1) < 0 ? 0 : HaltFrames;

        static Pose Halting(int f)
        {
            float from = f < HaltFrames ? -7 : 5, k = (f % HaltFrames + 1f) / (HaltFrames + 1);
            float back = from * (1 - Smooth((k - 0.12f) * 1.5f)) + 2 * (float)Math.Sin(Math.PI * Clamp01((k - 0.55f) / 0.45f)), front = (6.5f - 0.35f * from) * (1 - Smooth(k * 1.35f));
            var p = Lerp(Stretched(back, front, 0), Rested, Smooth(k * 1.4f));
            float over = (float)Math.Sin(Math.PI * Clamp01((k - 0.4f) / 0.6f));
            p.HeadAhead -= 2.4f * over;
            p.HeadUp += 0.8f * over;
            (p.Shove, p.Bent.Reach, p.Bent.Flat) = (back, front - back, 0);
            p.Bent.Bow += 1.5f * over;
            (p.Bent.Round, p.Wave) = (2.4f * (float)Math.Sin(Math.PI * k), Turn * (0.25f + 0.75f * k));
            return p;
        }

        // Turning where it lies: the head goes round first, its snout down toward the way it goes; then view by view, the
        // foot of the neck coming after in a short arc inside the coil; and the coil last of all. The first half to its
        // left, the second to its right; in each, two with the head gone ahead, two in a view just come to, and the end of it.
        public const int TurnLeads = 2, TurnPasses = 2, TurnSettles = 5, TurnWays = TurnLeads + TurnPasses + TurnSettles;
        public const float SettleSeconds = 0.05f;

        static Pose Turning(int f)
        {
            float way = f < TurnWays ? 1 : -1;
            f %= TurnWays;
            var p = Rested;
            void Set(float ahead, float aside, float root, float roll, float loose, float round, float wave)
            {
                p.HeadAhead += ahead;
                (p.Bent.Aside, p.Bent.Root, p.Bent.Roll, p.Bent.Loose, p.Bent.Round, p.Wave, p.Bent.Limp) = (p.Bent.Aside + aside * way, root * way, roll * way, loose, round, wave * way, 0.8f);
            }
            switch (f)
            {
                case 0: Set(1, 3, 0, 0.16f, 0, 1, 0); break;
                case 1: Set(2, 5.5f, 0.5f, 0.28f, 0.1f, 1.5f, 0.6f); break;
                case 2: Set(1, 2.5f, -7, 0.24f, 0.25f, 2.4f, 1.4f); break;
                case 3: Set(1, 2.5f, -3.5f, 0.2f, 0.3f, 2.6f, 2.4f); break;
                case 4: Set(0.5f, 1.5f, -2, 0.1f, 0.25f, 2.6f, 3.3f); break;
                case 5: Set(0, 0, 0.5f, 0, 0.15f, 2.4f, 4.2f); break;
                case 6: Set(-0.5f, -1.2f, 1.2f, -0.05f, 0.05f, 2, 5); break;
                case 7: Set(0, -0.5f, 0.5f, 0, 0, 1.8f, 5.7f); break;
                default: Set(0, 0, 0, 0, 0, 1.6f, 6.1f); break;
            }
            return p;
        }

        static Pose Swims(int f)
        {
            var p = P(5, -9, 0, glow: 0.4f);
            (p.Deep, p.Fin, p.Wave) = (Gone, 1, f / (float)FramesOf(SerpentPose.Fin) * Turn);
            return p;
        }

        // Head first into the water: up a little, over, and the rest of it drawn down after.
        static Pose Plunging(int f, bool fin)
        {
            float t = (f + 1f) / FramesOf(SerpentPose.Plunge);
            var p = Keys(t, (0, Rest), (0.25f, P(-1, 6, 1.5f, squash: 0.05f, glow: 0.5f)), (0.5f, Sunk(P(8, -8, 0, squash: -0.03f, writhe: 2.5f, glow: 0.5f), 7)), (1, Sunk(P(7, -11, 0, writhe: 2.5f), Gone)));
            p.Fin = fin ? Smooth((t - 0.5f) / 0.5f) : 0;
            p.Wave = t * Turn;
            return p;
        }

        static Pose Sunk(Pose p, float deep)
        {
            p.Deep = deep;
            return p;
        }

        // A blow felt at rest: the top of the neck snaps back with the chin up and the frills laid flat, the foot of it gives
        // and the coils draw tight; held so a moment, let go slowly, the head a little past where it was, still there, and up.
        static readonly float[] FlinchTimes = { 0.03f, 0.04f, 0.06f, 0.09f, 0.055f, 0.055f, 0.055f, 0.055f, 0.06f, 0.09f, 0.06f };
        // Where it is at its farthest back, and the whole of it.
        public const float FlinchBack = 0.07f, FlinchSeconds = 0.65f;
        public static int FlinchAt(float since)
        {
            int f = 0;
            while (f < FlinchTimes.Length - 1 && since >= FlinchTimes[f]) since -= FlinchTimes[f++];
            return f;
        }

        static Pose Feeling(int f) => Keys(f,
            (0, With(P(-5, 2.5f, 1.5f, squash: -0.02f, glow: 0.5f), bow: 2.5f, tilt: 0.5f, fold: 0.5f)),
            (1, With(P(-9, 3, 0, squash: -0.04f, glow: 0.6f), bow: 5, tilt: 1, fold: 1, reach: -1.5f, loose: -0.08f)),
            (2, With(P(-9.5f, 1, 0, squash: -0.06f, glow: 0.5f), bow: 2, arch: -1, tilt: 0.92f, fold: 1, reach: -2.6f, loose: -0.17f, shove: -1)),
            (3, With(P(-9, 0.5f, 0, squash: -0.07f, glow: 0.4f), bow: 1, arch: -1.5f, tilt: 0.85f, fold: 1, reach: -3, loose: -0.2f, shove: -1.5f)),
            (7, With(P(0, 0.5f, 0, squash: -0.02f), bow: -1.5f, tilt: 0.12f, fold: 0.3f, reach: -1, loose: -0.06f)),
            (8, With(P(3.2f, -0.8f, 0.8f), bow: -2, tilt: -0.16f, round: 1)),
            (9, With(P(3, -0.6f, 0.8f), bow: -1.8f, tilt: -0.14f, round: 1.3f)),
            (10, With(P(1.2f, 0.8f, 0.7f), bow: -0.5f, limp: 0.7f, tilt: -0.05f, round: 1.5f)));

        // ---- Stunned, and worn out: its coils stay wound tight, and the neck lies bent over them with the chin out past the
        // edge. It comes down, the loop under it gives, it bounces once; the end of the neck stirs and now and then the chin
        // lifts; and at the end the chin is up first, then the neck straight, then the head back where it was. ----

        public const int BrokenFall = 8, BrokenBreath = 10, BrokenRise = 10;
        public const float BrokenSeconds = 0.055f, RiseSeconds = 0.75f;

        static Pose Slumped(float headAhead = 0, float headUp = 0, float tilt = 0, float flat = 0, float squash = 0, float arch = 0) =>
            With(P(headAhead, headUp, 0, squash: -0.05f + squash, glow: 0.05f), bow: -8, arch: 5.5f + arch, limp: 0.85f, tilt: -0.12f + tilt, roll: -0.35f, fold: 0.6f, reach: -3, flat: 0.08f + flat, loose: -0.4f, over: 1);

        static Pose Breaking(int f)
        {
            if (f < BrokenFall)
                return Keys(f,
                    (0, With(P(-5, 4, 2, glow: 0.8f), bow: 3, tilt: 0.45f)),
                    (1, With(P(-3, 6, 1.5f, squash: 0.03f, glow: 0.5f), bow: 4, tilt: 0.25f)),
                    (2, With(P(4, 4, 1, glow: 0.3f), bow: 0, arch: 2, aside: 2, tilt: -0.15f, fold: 0.2f)),
                    (3, With(P(0, 5, 0, glow: 0.15f), bow: 0, arch: 4, tilt: -0.35f, roll: -0.3f, fold: 0.2f, loose: -0.2f, over: 0.6f)),
                    (4, Slumped(tilt: -0.2f, flat: 0.34f, squash: -0.05f)),
                    (5, Slumped(0.5f, 4, 0.18f, 0.12f, arch: 1)),
                    (6, Slumped(tilt: -0.1f, flat: 0.2f, squash: -0.02f)),
                    (7, Slumped()));
            f -= BrokenFall;
            if (f < BrokenBreath)
            {
                float u = f / (float)BrokenBreath, s = (float)Math.Sin(u * Turn), lifts = f == 5 || f == 6 ? 1 : f == 4 || f == 7 ? 0.5f : 0;
                var p = Slumped(1.2f * s, 1.6f * lifts, 0.3f * lifts, squash: 0.012f * (1 - (float)Math.Cos(u * Turn)), arch: -0.8f * s);
                p.Bent.Aside += 0.8f * s;
                (p.Bent.Round, p.Wave) = (1.3f, u * Turn);
                return p;
            }
            return Keys((f - BrokenBreath + 1f) / BrokenRise,
                (0, Slumped()),
                (0.18f, Slumped(0, 2, 0.6f)),
                (0.4f, With(P(-1, 7, 0, squash: -0.04f, glow: 0.1f), bow: -1, arch: 6, limp: 0.3f, tilt: 0.5f, roll: -0.2f, fold: 0.3f, loose: -0.35f, over: 0.7f)),
                (0.62f, With(P(-5, 6, 0, squash: -0.03f, glow: 0.15f), bow: 2, arch: 1, tilt: 0.45f, roll: -0.1f, fold: 0.1f, loose: -0.3f, over: 0.5f)),
                (0.8f, With(P(-3, 4, 0.5f, glow: 0.3f), bow: 1, tilt: 0.3f, fold: 0.15f, loose: -0.1f, over: 0.18f)),
                (0.91f, With(P(-1.5f, 4, 1.2f, glow: 0.4f), bow: 1.5f, tilt: 0.1f, round: 1)),
                (1, Rested));
        }

        // ---- Its fall: thrown up with its frills spread, it sways; the head comes down first, past the coils onto the floor,
        // and the neck and the coils after it. The coil is pulled the way it falls and comes loose from the outermost loop
        // in, its tail sliding out of the back of it in a curve along the floor; and the chin never leaves the floor again. ----

        public const int FallHead = 10;
        public static float FallSeconds(int frame) => frame < 3 ? 0.05f : frame < 6 ? 0.065f : frame < FallHead ? 0.045f : frame < 16 ? 0.06f : 0.07f;

        static Pose Falling(int f)
        {
            float t = f;
            int last = FramesOf(SerpentPose.Fall) - 1;
            var p = Keys(t,
                (0, With(P(-6, 5, 2, 1, glow: 1), bow: 3, tilt: 0.7f, fold: 0.4f)),
                (2, With(P(-8, 14, 5, 1.5f, squash: 0.07f, glow: 1), bow: 4, tilt: 0.8f)),
                (4, With(P(-4, 13, 3, 0.5f, squash: 0.05f, glow: 0.7f), bow: -2, tilt: 0.4f, loose: 0.05f)),
                (6, With(P(4, 9, 2, glow: 0.5f), bow: -5, arch: 1, tilt: -0.1f, reach: 2, loose: 0.1f, shove: 0.5f)),
                (8, With(P(16, 0, 1, squash: -0.02f, glow: 0.4f), bow: -2, arch: 7, tilt: -0.5f, roll: 0.2f, reach: 4, loose: 0.18f, drop: 0.3f, shove: 1.5f)),
                (FallHead, With(P(16, -14, 0, squash: -0.05f, glow: 0.25f), bow: 1, arch: 8, tilt: -0.3f, roll: 0.3f, fold: 0.3f, reach: 5, flat: 0.3f, loose: 0.3f, drop: 1, shove: 1)),
                (12, With(P(16, -14, 0, squash: -0.06f, glow: 0.15f), bow: 1, arch: 9, tilt: 0.05f, roll: 0.25f, fold: 0.5f, reach: 5, flat: 0.16f, loose: 0.55f, drop: 0.88f, shove: 1)),
                (14, With(P(16, -14, 0, squash: -0.1f, glow: 0.05f), bow: 1, arch: 6, tilt: -0.16f, roll: 0.3f, fold: 0.7f, reach: 5, flat: 0.28f, loose: 0.8f, drop: 1, shove: 1)),
                (18, With(P(16, -14, 0, squash: -0.17f, swell: 0.04f, glow: 0), bow: 1, arch: 4, tilt: -0.1f, roll: 0.3f, fold: 0.9f, reach: 5, flat: 0.3f, loose: 1, drop: 1, shove: 1)),
                (last, With(P(16, -14, 0, squash: -0.22f, swell: 0.08f, glow: 0), bow: 1, arch: 2.5f, tilt: -0.08f, roll: 0.3f, fold: 1, reach: 5, flat: 0.34f, loose: 1.1f, drop: 1, shove: 1)));
            // The swelling that goes down through it as each loop gives way.
            (p.Bent.Round, p.Wave) = (3 * (float)Math.Sin(Math.PI * Clamp01((t - 4) / (last - 5))), (t - 4) * 0.5f);
            // The tail, from while the neck is still on its way down.
            float slid = Smooth((t - 5) / 15);
            if (slid > 0) (p.Tail, p.Bent.Curl) = (0.14f + 0.45f * slid, 0.55f + 0.45f * slid);
            return p;
        }

        // ---- The frames between two poses that do not follow on. ----

        // The frame of a pose the way to another is drawn from and to: few of them, so there are not too many to keep.
        public static SerpentLook Kept(SerpentLook look)
        {
            int count = FramesOf(look.Pose);
            int step = look.Pose == SerpentPose.Fin ? 6 : look.Pose == SerpentPose.Idle || look.Pose == SerpentPose.Walk ? 4 : look.Pose == SerpentPose.Turn || look.Pose == SerpentPose.Start ? 2 : 3;
            if (StrikeFrame(look.Pose) > 0 && look.Pose != SerpentPose.Enter)
            {
                if (look.Frame >= count) return new SerpentLook(look.Pose, count + (look.Frame - count) / 4 * 4);
                if (look.Frame <= StrikeFrame(look.Pose)) return look;
            }
            return new SerpentLook(look.Pose, look.Frame / step * step, look.After);
        }

        public static int JointsBetween(SerpentLook from, SerpentLook to)
        {
            Pose a = PoseOf(from), b = PoseOf(to);
            float most = 0;
            void Of(float x, float y, float each) => most = Math.Max(most, Math.Abs(y - x) / each);
            Of(a.HeadAhead, b.HeadAhead, 3.5f);
            Of(a.HeadUp, b.HeadUp, 3.5f);
            Of(a.Flare, b.Flare, 2);
            Of(a.Throat, b.Throat, 1.5f);
            Of(a.Swell, b.Swell, 0.04f);
            Of(a.Squash, b.Squash, 0.045f);
            Of(a.Shove, b.Shove, 3);
            Of(a.Deep, b.Deep, 7);
            Of(a.Tail, b.Tail, 0.16f);
            if (a.Tail > 0.05f && b.Tail > 0.05f) Of(a.Swing, b.Swing, 0.2f);
            Bend c = a.Bent, d = b.Bent;
            Of(c.Bow, d.Bow, 3.5f);
            Of(c.Arch, d.Arch, 4);
            Of(c.Aside, d.Aside, 3.5f);
            Of(c.Root, d.Root, 3.5f);
            Of(c.Tilt, d.Tilt, 0.3f);
            Of(c.Roll, d.Roll, 0.3f);
            Of(c.Fold, d.Fold, 0.4f);
            Of(c.Reach, d.Reach, 5);
            Of(c.Flat, d.Flat, 0.12f);
            Of(c.Loose, d.Loose, 0.3f);
            Of(c.Drop, d.Drop, 0.25f);
            Of(c.Over, d.Over, 0.25f);
            return Math.Min(6, (int)Math.Ceiling(most) - 1);
        }

        static Pose Between(SerpentLook from, SerpentLook to, int step, int joints)
        {
            Pose a = PoseOf(from), b = PoseOf(to);
            float u = step / (joints + 1f);
            // A sway goes on from where it was the shorter way round.
            float round = (b.Wave - a.Wave) % Turn;
            b.Wave = a.Wave + (round > Turn / 2 ? round - Turn : round < -Turn / 2 ? round + Turn : round);
            if (Math.Abs(b.Ripple - a.Ripple) > 0.4f) (a.Bulge, b.Bulge) = (0, 0);
            var p = Led(a, b, Smooth(u * 1.2f), Smooth(u));
            // Into the water the body goes before the fin is seen, and out of it after.
            if (a.Fin != b.Fin) p.Fin = Smooth(((b.Fin > a.Fin ? u : 1 - u) - 0.35f) / 0.65f);
            return p;
        }

        public static PixelImage Draw(BossView view, SerpentLook look, int phase) => Render(view, PoseOf(look), look.Frame, phase, out _);

        public static PixelImage DrawJoint(BossView view, SerpentLook from, SerpentLook to, int step, int joints, int phase) => Render(view, Between(from, to, step, joints), step, phase, out _);
    }
}
