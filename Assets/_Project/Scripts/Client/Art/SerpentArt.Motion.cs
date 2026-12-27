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

        // At rest: a breath swelling from the throat down into the loops, the head riding up on it; near the end of it a
        // shiver through the frills.
        static Pose Resting(int f)
        {
            float u = f / (float)FramesOf(SerpentPose.Idle), s = (float)Math.Sin(u * Turn), c = (float)Math.Cos(u * Turn);
            float shiver = f >= 11 && f <= 13 ? (f & 1) == 0 ? 1.8f : 0.7f : 0;
            var p = P(0.6f * (1 - c), 1.3f * s, 0.6f + 0.4f * s + shiver, 0.5f * Math.Max(0, s), 0.012f * (1 - c), writhe: 1);
            (p.Wave, p.Bulge, p.Ripple) = (u * Turn, 1.8f * (float)Math.Sin(u * Math.PI), u * 1.1f);
            return p;
        }

        // Over dry floor: the coils stay where they lie while the head goes on ahead, then are drawn up after it.
        static Pose Crawling(int f)
        {
            float u = f / (float)FramesOf(SerpentPose.Walk), at = (u + Planted / 2) % 1, reach = Crawl * 16 * Planted / 2;
            float shove = at < Planted ? reach * (1 - 2 * at / Planted) : reach * (2 * Smooth((at - Planted) / (1 - Planted)) - 1);
            float drawn = at < Planted ? 0 : (float)Math.Sin(Math.PI * (at - Planted) / (1 - Planted));
            var p = P(3.2f - 1.6f * drawn, 1.6f * drawn - 1.4f * (1 - drawn) * (float)Math.Sin(Math.PI * Clamp01(at / Planted)), 0.5f + 0.5f * drawn, squash: 0.05f * drawn - 0.035f * (1 - drawn), writhe: 2);
            (p.Shove, p.Wave, p.Bulge, p.Ripple) = (shove, u * Turn, 1.8f * drawn, Clamp01((at - Planted) / (1 - Planted)));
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

        static readonly Pose Felt = P(-2, -1.5f, 1.4f, squash: -0.03f, glow: 0.4f);

        // ---- Its fall: thrown up with its frills spread, it sways, the strength goes out of it from the head down; the head
        // strikes the floor and lifts once more, the coils slacken loop by loop, and the last of it runs out at the tail. ----

        public const int FallHead = 10;
        public static float FallSeconds(int frame) => frame < 3 ? 0.05f : frame < 6 ? 0.07f : frame < FallHead ? 0.045f : frame < 16 ? 0.06f : 0.075f;

        static Pose Falling(int f)
        {
            float t = f;
            var p = Keys(t,
                (0, P(-3, 4, 3, 1, squash: 0.02f, glow: 1)),
                (2, P(-6, 14, 5, 1.5f, squash: 0.1f, writhe: 3, glow: 1)),
                (4, P(-3, 12, 3, 0.5f, squash: 0.06f, writhe: 3.5f, glow: 0.7f)),
                (6, P(2, 9, 2, squash: 0.02f, writhe: 3, glow: 0.5f)),
                (8, P(8, 0, 1, squash: -0.04f, writhe: 2.5f, glow: 0.4f)),
                (FallHead, P(12, -14, 0, squash: -0.12f, writhe: 2.5f, glow: 0.25f)),
                (12, P(12, -10, 1, squash: -0.06f, writhe: 2.2f, glow: 0.15f)),
                (14, P(13, -14, 0, squash: -0.12f, swell: 0.03f, writhe: 1.8f, glow: 0.05f)),
                (18, P(13, -14.5f, 0, squash: -0.2f, swell: 0.08f, writhe: 1.2f, glow: 0)),
                (FramesOf(SerpentPose.Fall) - 1, P(13, -15, 0, squash: -0.26f, swell: 0.11f, writhe: 0.8f, glow: 0)));
            p.Wave = t * 0.75f;
            // The swelling that goes down through it as each loop gives way.
            if (f > FallHead) (p.Bulge, p.Ripple) = (3 * Clamp01((FramesOf(SerpentPose.Fall) - 2 - f) / 3f), (f - FallHead) / 11f);
            // Last the tail slides out of the coil along the floor and stays there.
            float slid = Smooth((t - 12) / 8);
            if (slid > 0) (p.Tail, p.Swing) = (0.62f * slid, 1);
            return p;
        }

        // ---- The frames between two poses that do not follow on. ----

        // The frame of a pose the way to another is drawn from and to: few of them, so there are not too many to keep.
        public static SerpentLook Kept(SerpentLook look)
        {
            int count = FramesOf(look.Pose);
            int step = look.Pose == SerpentPose.Fin ? 6 : look.Pose == SerpentPose.Idle || look.Pose == SerpentPose.Walk ? 4 : 3;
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
