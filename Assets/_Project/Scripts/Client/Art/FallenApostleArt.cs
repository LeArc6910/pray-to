using System;
using System.Collections.Generic;

namespace Game.Client
{
    // What the black-winged apostle is doing, which picks the frame (Docs/PostEndingBosses.md 2.2, EB10). Every attack
    // is a wind-up of the whole body and both wings (the pose named first), then the blow out of it (named second).
    enum ApostlePose
    {
        Idle,
        Walk,
        Hurt,
        // The entrance: down out of the night on open wings, a knee to the ground, up, the wings shut.
        Enter,
        // The wings thrown wide, a cry; its last frames loop.
        Roar,
        // Spent: the sword's point on the ground, the wings hanging (the opening); a loop.
        Spent,
        // The end: down on the knees, the wings falling about the body.
        Death,
        // The fan of feathers: the wings swept back full, then beaten ahead.
        FanAim,
        Fan,
        // The rush along the feathers: crouched behind the point, then through.
        DashAim,
        Dash,
        // Three cuts (and a fourth): from the right, back from the left, down from overhead.
        SlashAim,
        Slash,
        SlashBackAim,
        SlashBack,
        SlashDownAim,
        SlashDown,
        // The ring: wrapped in the wings, then thrown open.
        RingAim,
        Ring,
        // Down onto a lamp: crouched, wings high; in the air; landed.
        LeapAim,
        LeapAir,
        LeapLand,
        // Behind the crossed wings; the answer to a blow on them.
        GuardStance,
        GuardParry,
        // The rain: the free hand and both wings raised to the sky, brought down.
        RainAim,
        Rain,
        // Off the ground, laid level, and through on the wings.
        GlideAim,
        Glide,
        // The white feathers: the eyes open, the wings pale, thrown one and then the other.
        WhiteAim,
        White,
        // A lamp put out: the free hand held out to it, and shut.
        SnuffAim,
        Snuff,
        // The wings that fall from the sky: gathered, up and gone, and down again.
        SkyGather,
        SkyUp,
        SkyDive,
        // The nameless judgment: the sword raised in both hands over open wings, driven into the ground.
        JudgeGather,
        Judge,
        // The lantern's light let go: folded in its wings with a hand held out the way it will shine, then the wings
        // flung wide out of its path.
        GlareAim,
        Glare,
        // Broken by its own finisher: struck, onto its knees, and flat among its wings; its last frames loop, a breath.
        Broken,
        // A blow felt while it hangs at rest: the wings start and are gathered again.
        Start,
    }

    // The black-winged apostle (EB10, 2026-12-22), after the picture picked of the local image models'
    // (Docs/ArtSources.md): a thin white robe lined in navy, white hair to the shoulders, shut eyes, a thin black ring
    // over the head, two great black wings and a slender sword. The body is a small skeleton in the round (ahead, to
    // the right, up; pixels) looked at from five sides, and each wing is two bones with its feathers set along them,
    // so a beat of the wings is the same beat from everywhere. Faces right; WorldView flips it for the left.
    static partial class FallenApostleArt
    {
        public const int Width = 176;
        public const int Height = 160;
        // Rows under the feet; WorldView stands the picture on this row. The feet are about the middle column.
        public const int Floor = 34;
        // How tall the body stands, for the name and marks over it.
        public const int BodyHeight = 56;

        const int GroundRow = Height - Floor - 1;
        const float HipHigh = 22f, ShoulderHigh = 15.5f, SwordLength = 25;

        // ---- A wing: how far back of straight out to the side it stands (Yaw, degrees; below 0 is before the body),
        // the way of its arm and of its hand (degrees above level), the way of the feathers nearest the back and of the
        // last one at the tip, the hand turned ahead of the arm (Curl), the feathers laid back along the body instead of
        // hanging (Flat, 0 to 1), how long they are, and how far the long feathers are still turned the way they came from
        // (Sway, degrees: they are the last to follow the arm). ----
        struct Wing
        {
            public float Yaw, Lift, Hand, Trail, Fan, Curl, Flat, Long, Sway;
        }

        static Wing W(float yaw, float lift, float hand, float trail, float fan, float curl = 0, float flat = 0, float size = 1)
            => new Wing { Yaw = yaw, Lift = lift, Hand = hand, Trail = trail, Fan = fan, Curl = curl, Flat = flat, Long = size };

        static Wing Mix(Wing a, Wing b, float u)
        {
            float L(float x, float y) => x + (y - x) * u;
            return new Wing { Yaw = L(a.Yaw, b.Yaw), Lift = L(a.Lift, b.Lift), Hand = L(a.Hand, b.Hand), Trail = L(a.Trail, b.Trail), Fan = L(a.Fan, b.Fan), Curl = L(a.Curl, b.Curl), Flat = L(a.Flat, b.Flat), Long = L(a.Long, b.Long), Sway = L(a.Sway, b.Sway) };
        }

        static readonly Wing Shut = W(28, 54, -42, -106, -82, size: 0.92f);
        static readonly Wing Half = W(22, 52, 10, -100, -46);
        static readonly Wing Wide = W(24, 34, 24, -88, 18);
        static readonly Wing High = W(34, 64, 58, -62, 60);
        static readonly Wing Low = W(10, -4, -26, -100, -34);
        static readonly Wing Back = W(66, 40, 26, -90, 12);
        static readonly Wing Ahead = W(-34, 14, -4, -92, -8, curl: 34);
        static readonly Wing Wrapped = W(-20, 28, -22, -98, -88, curl: 128, size: 0.84f);
        static readonly Wing Flying = W(18, 14, 4, -64, 2, flat: 0.92f);
        static readonly Wing Swept = W(56, 8, 2, -58, -8, flat: 0.92f);
        static readonly Wing Limp = W(34, 18, -58, -108, -96);

        // ---- A pose: the body leant ahead and to its right (pixels at the shoulders), risen, sunk at the hips, the
        // chest turned (degrees); the feet (ahead, right, up); the left knee to the ground; the sword hand and the free
        // one from their shoulders and the way the blade points; both hands on the grip; the robe streamed back; the
        // head bowed (pixels) and turned (views); the ring's light, the eyes open, the blade's glow, a halo, how white
        // the feathers have gone, a shake, thinned away, the smear the blade leaves; the ring's tilt (degrees), sunk toward
        // the head (pixels) and broken in two (0 to 1), the wings gone to loose feathers from their ends (Ash), the chin
        // put out and the whole of it pushed (pixels); and the wings. ----
        struct Pose
        {
            public float Lean, Side, Rise, Drop, Twist, RightF, RightR, RightU, LeftF, LeftR, LeftU, Knee, HandF, HandR, HandU, BladeF, BladeR, BladeU, OffF, OffR, OffU, Both, Flow, Bow, Look, Halo,
                Eye, Glow, Pulse, White, Shake, Fade, Trail, Tip, Sunk, Split, Ash, Chin, Push;
            public Wing Right, Left;
        }

        static Pose P(Wing wings, Wing? left = null, float lean = 0.5f, float side = 0, float rise = 0, float drop = 0.6f, float twist = -6, (float F, float R, float U)? r = null, (float F, float R, float U)? l = null,
            float knee = 0, (float F, float R, float U)? hand = null, (float F, float R, float U)? blade = null, (float F, float R, float U)? off = null, float both = 0, float flow = 0.6f, float bow = 0,
            float look = 0, float halo = 0, float eye = 0, float glow = 0, float pulse = 0, float white = 0, float shake = 0, float fade = 0, float trail = 0,
            float tip = 0, float sunk = 0, float split = 0, float ash = 0)
        {
            var rf = r ?? (-1.2f, 2.6f, 0f);
            var lf = l ?? (1.6f, -2.6f, 0f);
            var h = hand ?? (2.5f, 3.4f, -12.4f);
            var b = blade ?? (0.52f, 0.2f, -0.82f);
            var o = off ?? (3f, -1.6f, -12.6f);
            return new Pose
            {
                Right = wings, Left = left ?? wings, Lean = lean, Side = side, Rise = rise, Drop = drop, Twist = twist, RightF = rf.F, RightR = rf.R, RightU = rf.U, LeftF = lf.F, LeftR = lf.R, LeftU = lf.U,
                Knee = knee, HandF = h.F, HandR = h.R, HandU = h.U, BladeF = b.F, BladeR = b.R, BladeU = b.U, OffF = o.F, OffR = o.R, OffU = o.U, Both = both, Flow = flow, Bow = bow, Look = look,
                Halo = halo, Eye = eye, Glow = glow, Pulse = pulse, White = white, Shake = shake, Fade = fade, Trail = trail, Tip = tip, Sunk = sunk, Split = split, Ash = ash,
            };
        }

        static readonly Pose Rest = P(Shut);

        static Pose Lerp(Pose a, Pose b, float u)
        {
            float L(float x, float y) => x + (y - x) * u;
            return new Pose
            {
                Right = Mix(a.Right, b.Right, u), Left = Mix(a.Left, b.Left, u), Lean = L(a.Lean, b.Lean), Side = L(a.Side, b.Side), Rise = L(a.Rise, b.Rise), Drop = L(a.Drop, b.Drop), Twist = L(a.Twist, b.Twist),
                RightF = L(a.RightF, b.RightF), RightR = L(a.RightR, b.RightR), RightU = L(a.RightU, b.RightU), LeftF = L(a.LeftF, b.LeftF), LeftR = L(a.LeftR, b.LeftR), LeftU = L(a.LeftU, b.LeftU),
                Knee = L(a.Knee, b.Knee), HandF = L(a.HandF, b.HandF), HandR = L(a.HandR, b.HandR), HandU = L(a.HandU, b.HandU), BladeF = L(a.BladeF, b.BladeF), BladeR = L(a.BladeR, b.BladeR),
                BladeU = L(a.BladeU, b.BladeU), OffF = L(a.OffF, b.OffF), OffR = L(a.OffR, b.OffR), OffU = L(a.OffU, b.OffU), Both = L(a.Both, b.Both), Flow = L(a.Flow, b.Flow), Bow = L(a.Bow, b.Bow),
                Look = L(a.Look, b.Look), Halo = L(a.Halo, b.Halo), Eye = L(a.Eye, b.Eye), Glow = L(a.Glow, b.Glow), Pulse = L(a.Pulse, b.Pulse), White = L(a.White, b.White), Shake = L(a.Shake, b.Shake),
                Fade = L(a.Fade, b.Fade), Trail = L(a.Trail, b.Trail), Tip = L(a.Tip, b.Tip), Sunk = L(a.Sunk, b.Sunk), Split = L(a.Split, b.Split), Ash = L(a.Ash, b.Ash), Chin = L(a.Chin, b.Chin), Push = L(a.Push, b.Push),
            };
        }

        // Key poses at times 0..1, eased in and out between each pair.
        static Pose Keys(float t, params (float At, Pose Pose)[] keys)
        {
            for (int i = 1; i < keys.Length; i++)
            {
                if (t > keys[i].At && i < keys.Length - 1) continue;
                float u = Clamp01((t - keys[i - 1].At) / Math.Max(0.001f, keys[i].At - keys[i - 1].At));
                return Lerp(keys[i - 1].Pose, keys[i].Pose, u * u * (3 - 2 * u));
            }
            return keys[keys.Length - 1].Pose;
        }

        // A blow's frames come in stages, each frame shown for its stage's time.
        enum Stage : byte { Swing, Strike, Through, Held, Recover, Slow, Long, Settle, Fold, FoldLong }

        static float StageSeconds(Stage stage) => stage switch
        {
            Stage.Swing => 0.03f,
            Stage.Strike => 0.1f,
            Stage.Through => 0.07f,
            Stage.Held => 0.11f,
            Stage.Recover => 0.055f,
            Stage.Slow => 0.085f,
            // What Fine cuts Through and Recover into.
            Stage.Settle => 0.035f,
            Stage.Fold => 0.055f / 1.5f,
            Stage.FoldLong => 0.0385f,
            _ => 0.15f,
        };

        static (Pose[] Frames, Stage[] Stages) Expand(Pose from, params (Stage Stage, int Frames, Pose To)[] stages)
        {
            var frames = new List<Pose>();
            var kinds = new List<Stage>();
            var last = from;
            foreach (var (stage, count, to) in stages)
            {
                for (int i = 1; i <= count; i++)
                {
                    float u = i / (float)count;
                    frames.Add(Lerp(last, to, stage == Stage.Swing ? u * u : u * u * (3 - 2 * u)));
                    kinds.Add(stage);
                }
                last = to;
            }
            return (frames.ToArray(), kinds.ToArray());
        }

        // ---- The wind-ups' last poses, and the blows out of them. ----

        static readonly Pose FanSet = P(Back, lean: -3.5f, drop: 2.5f, twist: 30, r: (-5, 3.5f, 0), l: (5, -3, 0), hand: (-5, 6, -8), blade: (-0.5f, 0.4f, -0.75f), off: (9, -2, -4), flow: -1, glow: 0.3f, pulse: 0.35f);
        static readonly (Pose[] Frames, Stage[] Stages) FanBlow = Fine(Expand(FanSet,
            (Stage.Swing, 3, P(Ahead, lean: 5, drop: 3.5f, twist: -16, r: (-7, 3.5f, 0), l: (7, -3, 0), hand: (-4, 8, -7), blade: (-0.6f, 0.5f, -0.6f), off: (12, -3, 1), flow: 7, glow: 0.4f, pulse: 0.6f)),
            (Stage.Strike, 1, P(Ahead, lean: 6, drop: 4, twist: -20, r: (-7, 3.5f, 0), l: (7, -3, 0), hand: (-4, 8, -7), blade: (-0.6f, 0.5f, -0.6f), off: (13, -3, 1), flow: 9, pulse: 0.5f)),
            (Stage.Through, 2, P(Low, lean: 5, drop: 3.5f, twist: -16, r: (-7, 3.5f, 0), l: (7, -3, 0), hand: (-3, 7, -8), blade: (-0.5f, 0.4f, -0.7f), off: (11, -3, -3), flow: 5)),
            (Stage.Held, 2, P(Low, lean: 4, drop: 3.2f, twist: -14, r: (-7, 3.5f, 0), l: (7, -3, 0), hand: (-2, 6, -9), blade: (-0.4f, 0.4f, -0.8f), off: (9, -3, -6), flow: 2)),
            (Stage.Recover, 6, Rest)));

        static readonly Pose DashSet = P(Swept, lean: 6, drop: 7, twist: 36, r: (-9, 4, 0), l: (7, -3, 0), hand: (-5, 4, -4), blade: (1, -0.12f, 0.02f), off: (12, 2, -3), flow: 2, bow: 1, glow: 0.9f, pulse: 0.3f);
        static readonly (Pose[] Frames, Stage[] Stages) DashBlow = Fine(Expand(DashSet,
            (Stage.Swing, 2, P(Swept, lean: 11, drop: 7, twist: -34, r: (-13, 3, 2), l: (9, -3, 0), hand: (13, -4, -1), blade: (1, 0, 0), off: (-6, -7, -4), flow: 10, glow: 1, trail: 1)),
            (Stage.Strike, 3, P(Swept, lean: 12, drop: 7.5f, twist: -36, r: (-14, 3, 3), l: (8, -3, 0), hand: (14, -4, 0), blade: (1, 0, 0.01f), off: (-7, -7, -3), flow: 10, glow: 1, trail: 0.5f)),
            (Stage.Through, 2, P(Half, lean: 6, drop: 6, twist: -30, r: (-10, 4, 0), l: (9, -3, 0), hand: (12, -3, -4), blade: (0.97f, 0, -0.2f), off: (-3, -7, -7), flow: 5, glow: 0.4f)),
            (Stage.Held, 3, P(Half, lean: 4, drop: 5, twist: -24, r: (-8, 4, 0), l: (8, -3, 0), hand: (9, -1, -8), blade: (0.85f, 0, -0.5f), off: (0, -5, -10), flow: 1.5f)),
            (Stage.Recover, 6, Rest)));

        static readonly Pose SlashSet = P(Half, W(48, 52, 20, -96, -20), lean: -1, side: 1.5f, drop: 3, twist: 58, r: (-6, 4, 0), l: (6, -3, 0), hand: (0, 11, 1), blade: (-0.55f, 0.65f, 0.5f), off: (8, 4, -6), flow: -0.5f, glow: 0.5f);
        static readonly (Pose[] Frames, Stage[] Stages) SlashBlow = Fine(Expand(SlashSet,
            (Stage.Swing, 3, P(Back, Wide, lean: 5, drop: 4, twist: -44, r: (-7, 4, 0), l: (9, -3, 0), hand: (11, -6, -6), blade: (0.35f, -0.92f, -0.1f), off: (-4, -8, -6), flow: 6, glow: 1, trail: 1)),
            (Stage.Strike, 1, P(Back, Wide, lean: 5, drop: 4.3f, twist: -56, r: (-7, 4, 0), l: (9, -3, 0), hand: (8, -9, -7), blade: (-0.1f, -0.98f, -0.15f), off: (-5, -8, -6), flow: 7, glow: 0.9f, trail: 0.7f)),
            (Stage.Through, 2, P(Half, lean: 4, drop: 4, twist: -54, r: (-7, 4, 0), l: (9, -3, 0), hand: (6, -9, -7), blade: (-0.3f, -0.9f, -0.2f), off: (-4, -7, -7), flow: 3, glow: 0.4f)),
            (Stage.Recover, 6, Rest)));
        static readonly Pose SlashBackSet = P(W(48, 52, 20, -96, -20), Half, lean: 1, side: -1.5f, drop: 3.6f, twist: -62, r: (-7, 4, 0), l: (9, -3, 0), hand: (5, -10, -1), blade: (-0.5f, -0.6f, 0.6f), off: (-3, -7, -7), flow: 0.5f, glow: 0.5f);
        static readonly (Pose[] Frames, Stage[] Stages) SlashBackBlow = Fine(Expand(SlashBackSet,
            (Stage.Swing, 3, P(Wide, Back, lean: 6, drop: 4.4f, twist: 24, r: (8, 4, 0), l: (-5, -3, 0), hand: (12, 6, -4), blade: (0.6f, 0.8f, 0), off: (2, -8, -6), flow: 6, glow: 1, trail: 1)),
            (Stage.Strike, 1, P(Wide, Back, lean: 6, drop: 4.6f, twist: 40, r: (9, 4, 0), l: (-5, -3, 0), hand: (8, 11, -4), blade: (0, 1, 0.05f), off: (2, -8, -6), flow: 7, glow: 0.9f, trail: 0.7f)),
            (Stage.Through, 2, P(Half, lean: 5, drop: 4.2f, twist: 40, r: (9, 4, 0), l: (-5, -3, 0), hand: (6, 11, -5), blade: (-0.25f, 0.95f, 0), off: (2, -7, -8), flow: 3, glow: 0.4f)),
            (Stage.Recover, 6, Rest)));
        static readonly Pose SlashDownSet = P(High, lean: -2.5f, rise: 2, drop: 0, twist: 4, r: (-3, 3, -1), l: (4, -3, 0), hand: (1, -5, 13), blade: (-0.5f, 0, 0.87f), both: 1, flow: -1, glow: 0.8f, pulse: 0.3f);
        static readonly (Pose[] Frames, Stage[] Stages) SlashDownBlow = Fine(Expand(SlashDownSet,
            (Stage.Swing, 3, P(Low, lean: 7, drop: 5.5f, twist: -4, r: (-8, 4, 0), l: (9, -3, 0), hand: (13, -5, -5), blade: (0.92f, 0, -0.35f), both: 1, flow: 5, glow: 1, trail: 1)),
            (Stage.Strike, 1, P(Low, lean: 8, drop: 6.5f, twist: -4, r: (-8, 4, 0), l: (9, -3, 0), hand: (11, -5, -9), blade: (0.85f, 0, -0.53f), both: 1, flow: 8, glow: 0.9f, trail: 0.8f)),
            (Stage.Held, 5, P(Low, lean: 7, drop: 6.2f, twist: -4, r: (-8, 4, 0), l: (9, -3, 0), hand: (11, -5, -9), blade: (0.85f, 0, -0.53f), both: 1, flow: 1.5f, bow: 1)),
            (Stage.Recover, 7, Rest)));

        static readonly Pose RingSet = P(Wrapped, lean: 2, drop: 4.5f, twist: 0, r: (-1, 3, 0), l: (2, -3, 0), hand: (6, -4, -8), blade: (0.1f, -0.1f, 1), off: (6, 4, -7), flow: 0.3f, bow: 3, glow: 0.3f, shake: 0.4f, pulse: 0.5f);
        static readonly Pose RingOpen = P(Wide, lean: -2.5f, rise: 2, drop: 0, twist: 0, r: (-2, 4, 0), l: (2, -4, 0), hand: (1, 13, -2), blade: (0.15f, 0.85f, -0.4f), off: (1, -13, -2), flow: 1, bow: -1, glow: 0.8f, pulse: 1);
        static readonly (Pose[] Frames, Stage[] Stages) RingBlow = Fine(Expand(RingSet,
            (Stage.Swing, 3, RingOpen), (Stage.Strike, 1, RingOpen),
            (Stage.Held, 4, P(W(14, 28, 10, -92, 4), lean: -1.5f, rise: 1, drop: 0.6f, twist: 0, r: (-2, 4, 0), l: (2, -4, 0), hand: (1, 11, -6), blade: (0.15f, 0.7f, -0.6f), off: (1, -11, -6), flow: 0.6f)),
            (Stage.Recover, 6, Rest)));

        static readonly Pose LeapSet = P(High, lean: 4, drop: 9, twist: 4, r: (-4, 4, 0), l: (5, -4, 0), hand: (-6, 7, -7), blade: (-0.7f, 0.3f, -0.5f), off: (5, -5, -8), flow: -0.5f, bow: 0.5f, pulse: 0.4f);
        static readonly Pose Down = P(Low, lean: 6, drop: 11, twist: -8, r: (6, 4.5f, 0), l: (-7, -4, 1), knee: 1, hand: (5, 8, -4), blade: (0.4f, 0.75f, -0.35f), off: (5, -4, -12), flow: 2, bow: 1.5f, glow: 0.5f);
        static readonly (Pose[] Frames, Stage[] Stages) LandBlow = Fine(Expand(P(High, lean: 2, rise: 3, drop: 0, r: (-1, 3, 3), l: (1, -3, 2), hand: (2, 9, 4), blade: (0.2f, 0.6f, 0.7f), off: (3, -9, 2), flow: -2, glow: 0.6f),
            (Stage.Swing, 2, Down), (Stage.Strike, 1, Down), (Stage.Through, 2, Down),
            (Stage.Held, 4, P(Half, lean: 5, drop: 10.4f, twist: -8, r: (6, 4.5f, 0), l: (-7, -4, 1), knee: 1, hand: (5, 7, -7), blade: (0.4f, 0.6f, -0.5f), off: (5, -4, -12), flow: 0.8f, bow: 1.5f)),
            (Stage.Recover, 8, Rest)));

        static readonly Pose Guarded = P(Wrapped, lean: 1, drop: 3.2f, twist: 0, r: (-4, 4, 0), l: (4, -3, 0), hand: (4, -2, -8), blade: (0.15f, -0.3f, 0.95f), off: (6, 3, -7), flow: 0.4f, bow: 1.5f);
        static readonly (Pose[] Frames, Stage[] Stages) ParryBlow = Fine(Expand(Guarded,
            (Stage.Swing, 2, P(W(-14, 34, 30, -84, 26, curl: 20), lean: 3, drop: 3, twist: 0, r: (-5, 4, 0), l: (5, -3, 0), hand: (8, 9, 0), blade: (0.5f, 0.8f, 0.3f), off: (8, -10, 0), flow: 4, eye: 1, halo: 1, glow: 1, pulse: 1, trail: 0.5f)),
            (Stage.Strike, 2, P(Wide, lean: 3, drop: 3, twist: 0, r: (-5, 4, 0), l: (5, -3, 0), hand: (6, 11, -1), blade: (0.3f, 0.95f, 0.2f), off: (6, -12, -1), flow: 5, eye: 1, halo: 1, glow: 1, pulse: 0.9f)),
            (Stage.Through, 3, P(Wide, lean: 2, drop: 2.6f, twist: 0, r: (-5, 4, 0), l: (5, -3, 0), hand: (5, 10, -4), blade: (0.3f, 0.8f, -0.3f), off: (5, -10, -5), flow: 2, eye: 0.6f)),
            (Stage.Recover, 6, Rest)));

        static readonly Pose RainSet = P(High, lean: -2.5f, rise: 2.5f, drop: 0, twist: -14, r: (-1, 3, 0), l: (2, -3, 0), hand: (0, 9, -9), blade: (0, 0.55f, -0.8f), off: (3, -1, 14.5f), flow: -0.6f, bow: -2, halo: 0.8f, pulse: 0.5f);
        static readonly (Pose[] Frames, Stage[] Stages) RainBlow = Fine(Expand(RainSet,
            (Stage.Swing, 3, P(Low, lean: 5, drop: 4, twist: -26, r: (-5, 3.5f, 0), l: (6, -3, 0), hand: (-3, 9, -7), blade: (-0.4f, 0.6f, -0.6f), off: (12, -3, -6), flow: 5, halo: 1, pulse: 0.8f)),
            (Stage.Strike, 1, P(Low, lean: 6, drop: 4.4f, twist: -28, r: (-5, 3.5f, 0), l: (6, -3, 0), hand: (-3, 9, -7), blade: (-0.4f, 0.6f, -0.6f), off: (11, -3, -9), flow: 7, halo: 1, pulse: 0.5f)),
            (Stage.Held, 3, P(Low, lean: 5, drop: 4, twist: -24, r: (-5, 3.5f, 0), l: (6, -3, 0), hand: (-2, 8, -8), blade: (-0.3f, 0.5f, -0.75f), off: (10, -3, -9), flow: 1.6f)),
            (Stage.Recover, 6, Rest)));

        static readonly Pose GlideSet = P(W(40, 52, 48, -60, 40, flat: 0.35f), lean: 5, rise: 5, drop: 0, twist: 20, r: (-6, 2, 0), l: (-2, -2, 1), hand: (-3, 6, -6), blade: (0.9f, 0.2f, -0.2f), off: (9, -2, -5), flow: 3, glow: 0.7f, pulse: 0.4f);
        static readonly (Pose[] Frames, Stage[] Stages) GlideBlow = Fine(Expand(GlideSet,
            (Stage.Swing, 2, P(Flying, lean: 14, rise: 6, drop: 3, twist: -20, r: (-19, 2, 9), l: (-17, -2, 7), hand: (13, -3, 2), blade: (1, 0, 0), off: (6, -6, -8), flow: 10, glow: 1, trail: 0.8f)),
            (Stage.Strike, 3, P(W(22, 24, 14, -62, 6, flat: 0.92f), lean: 14.5f, rise: 6, drop: 3, twist: -22, r: (-20, 2, 10), l: (-18, -2, 8), hand: (14, -3, 3), blade: (1, 0, 0), off: (5, -6, -8), flow: 10, glow: 1, trail: 0.4f)),
            (Stage.Through, 4, P(Wide, lean: 0, rise: 3, drop: 2, twist: -14, r: (-3, 3, 1), l: (5, -3, 0), hand: (9, 4, -6), blade: (0.8f, 0.3f, -0.4f), off: (5, -7, -5), flow: -3, glow: 0.3f)),
            (Stage.Held, 2, P(Half, lean: 2, drop: 4, twist: -10, r: (-5, 3.5f, 0), l: (6, -3, 0), hand: (6, 4, -9), blade: (0.7f, 0.2f, -0.6f), off: (4, -4, -11), flow: 0.5f)),
            (Stage.Recover, 6, Rest)));

        static readonly Pose WhiteSet = P(W(40, 58, 52, -70, 48), lean: -2, rise: 3, drop: 0, twist: 0, r: (-1, 2.6f, 0), l: (1, -2.6f, 0), hand: (2, 10, -5), blade: (0.1f, 0.6f, -0.7f), off: (2, -10, -5), flow: 0.4f, bow: -1.5f, halo: 1, eye: 1, glow: 0.8f, pulse: 0.8f, white: 1);
        static readonly (Pose[] Frames, Stage[] Stages) WhiteBlow = Fine(Expand(WhiteSet,
            (Stage.Swing, 3, P(Ahead, Back, lean: 4, rise: 2, drop: 1, twist: -40, r: (-4, 3, 0), l: (4, -3, 0), hand: (12, 1, -2), blade: (0.9f, -0.3f, 0.1f), off: (-3, -10, -4), flow: 5, halo: 1, eye: 1, glow: 1, pulse: 0.9f, white: 1, trail: 0.7f)),
            (Stage.Strike, 1, P(Ahead, Back, lean: 4, rise: 2, drop: 1, twist: -44, r: (-4, 3, 0), l: (4, -3, 0), hand: (11, -2, -3), blade: (0.8f, -0.55f, 0), off: (-3, -10, -4), flow: 6, halo: 1, eye: 1, glow: 1, pulse: 0.8f, white: 1)),
            (Stage.Swing, 4, P(Back, Ahead, lean: 4, rise: 2, drop: 1, twist: 38, r: (-4, 3, 0), l: (4, -3, 0), hand: (3, 12, -3), blade: (0.2f, 0.95f, 0), off: (12, -2, 0), flow: 5, halo: 1, eye: 1, glow: 1, pulse: 0.9f, white: 1, trail: 0.7f)),
            (Stage.Through, 3, P(Half, Low, lean: 3, drop: 1.6f, twist: 20, r: (-4, 3, 0), l: (4, -3, 0), hand: (2, 9, -7), blade: (0.2f, 0.7f, -0.5f), off: (9, -3, -5), flow: 2, halo: 0.5f, eye: 0.7f, white: 0.5f)),
            (Stage.Recover, 7, Rest)));

        static readonly Pose SnuffSet = P(W(30, 56, 34, -92, 4), lean: 1, rise: 1, drop: 0.4f, twist: -34, r: (-4, 3, 0), l: (3, -3, 0), hand: (-3, 8, -10), blade: (-0.3f, 0.35f, -0.88f), off: (13, -3, 4), flow: 1, bow: 0.5f, halo: 1, eye: 0.6f, pulse: 0.5f);
        static readonly (Pose[] Frames, Stage[] Stages) SnuffBlow = Fine(Expand(SnuffSet,
            (Stage.Swing, 2, P(Shut, lean: 2, drop: 1.6f, twist: -20, r: (-4, 3, 0), l: (3, -3, 0), hand: (-2, 7, -11), blade: (-0.2f, 0.35f, -0.9f), off: (6, 1, -3), flow: 2.5f, bow: 1.5f, halo: 1, pulse: 0.9f)),
            (Stage.Strike, 1, P(Shut, lean: 2, drop: 1.8f, twist: -20, r: (-4, 3, 0), l: (3, -3, 0), hand: (-2, 7, -11), blade: (-0.2f, 0.35f, -0.9f), off: (5, 1, -4), flow: 2, bow: 2, halo: 0.6f, pulse: 0.6f)),
            (Stage.Held, 4, P(Shut, lean: 1.6f, drop: 1.6f, twist: -16, r: (-4, 3, 0), l: (3, -3, 0), hand: (-1, 6, -11), blade: (0, 0.3f, -0.9f), off: (5, 1, -5), flow: 0.6f, bow: 2)),
            (Stage.Recover, 6, Rest)));

        static readonly Pose SkySet = P(High, lean: 3, drop: 10, twist: 0, r: (-3, 4, 0), l: (4, -4, 0), hand: (3, 7, -9), blade: (0.3f, 0.5f, -0.6f), off: (4, -6, -10), flow: -0.5f, bow: 3, halo: 1, glow: 0.6f, shake: 0.4f, pulse: 0.7f);
        static readonly (Pose[] Frames, Stage[] Stages) SkyBlow = Fine(Expand(SkySet,
            (Stage.Swing, 2, P(Low, lean: 0, rise: 9, drop: 0, twist: 0, r: (-3, 2, 3), l: (-1, -2, 1), hand: (1, 6, -11), blade: (-0.1f, 0.3f, -0.9f), off: (1, -6, -11), flow: 0, bow: -2, halo: 1, glow: 1, pulse: 1)),
            (Stage.Strike, 2, P(High, lean: 1, rise: 24, drop: 0, twist: 0, r: (-3, 2, 18), l: (-2, -2, 15), hand: (1, 5, -12), blade: (-0.1f, 0.2f, -0.95f), off: (1, -5, -12), flow: 0, bow: -2, halo: 1, glow: 1, pulse: 0.8f, fade: 0.25f)),
            (Stage.Through, 3, P(Low, lean: 1, rise: 42, drop: 0, twist: 0, r: (-3, 2, 36), l: (-2, -2, 33), hand: (1, 5, -12), blade: (-0.1f, 0.2f, -0.95f), off: (1, -5, -12), flow: 0, bow: -2, pulse: 0.4f, fade: 1))));
        static readonly (Pose[] Frames, Stage[] Stages) DiveBlow = Fine(Expand(P(W(40, 66, 66, -80, 60), lean: 7, rise: 38, drop: 0, twist: 0, r: (-5, 2, 40), l: (-3, -2, 36), hand: (7, 4, -11), blade: (0.35f, 0, -0.94f), off: (2, -7, 0), flow: 0, glow: 1, pulse: 0.8f, fade: 0.6f),
            (Stage.Swing, 4, Down), (Stage.Strike, 1, Down), (Stage.Through, 3, Down), (Stage.Recover, 8, Rest)));

        static readonly Pose JudgeSet = P(W(16, 52, 48, -80, 44), lean: -2, rise: 4, drop: 0, twist: 0, r: (-1, 2.4f, 0), l: (1, -2.4f, 0), hand: (2, -5.4f, 13.5f), blade: (0.06f, 0, -1), both: 1, flow: 0.4f, bow: -1.5f, halo: 1, eye: 1, glow: 1, pulse: 1);
        static readonly Pose Judged = P(Wide, lean: 5, drop: 9, twist: 0, r: (6, 4.5f, 0), l: (-6, -4, 1), knee: 1, hand: (8.5f, -5.4f, -4), blade: (0, 0, -1), both: 1, flow: 1.5f, bow: 2, halo: 1, eye: 1, glow: 1, pulse: 1);
        static readonly (Pose[] Frames, Stage[] Stages) JudgeBlow = Fine(Expand(JudgeSet,
            (Stage.Swing, 3, Judged), (Stage.Strike, 2, Judged),
            (Stage.Held, 9, P(Half, lean: 5, drop: 9, twist: 0, r: (6, 4.5f, 0), l: (-6, -4, 1), knee: 1, hand: (8.5f, -5.4f, -4), blade: (0, 0, -1), both: 1, flow: 0.6f, bow: 2.6f)),
            (Stage.Recover, 8, Rest)));

        // The wings before it are what the light is held back by: they shut, one hand past them, and open at once.
        static readonly Pose GlareSet = P(Wrapped, lean: -1, rise: 2, drop: 0.4f, twist: -24, r: (-2, 2.6f, 0), l: (1, -2.6f, 1), hand: (-3, 8, -9), blade: (-0.3f, 0.5f, -0.8f), off: (13.5f, -3, 3), flow: 0.4f, bow: 0.5f, halo: 1, eye: 1, glow: 0.4f, pulse: 0.6f);
        static readonly Pose GlareOpen = P(W(12, 46, 40, -86, 40), lean: -2, rise: 4, drop: 0, twist: -16, r: (-3, 2.6f, 0), l: (0, -2.6f, 1), hand: (-1, 12, -3), blade: (0, 0.85f, -0.5f), off: (14, -4, 5), flow: 5, bow: -1.5f, halo: 1, eye: 1, glow: 0.8f, pulse: 1);
        static readonly (Pose[] Frames, Stage[] Stages) GlareBlow = Fine(Expand(GlareSet,
            (Stage.Swing, 3, GlareOpen), (Stage.Strike, 1, GlareOpen),
            (Stage.Held, 4, P(W(16, 40, 30, -88, 24), lean: -1, rise: 3, drop: 0, twist: -14, r: (-3, 2.6f, 0), l: (0, -2.6f, 1), hand: (0, 11, -5), blade: (0.1f, 0.7f, -0.6f), off: (12, -4, 1), flow: 2, bow: -1, halo: 1, eye: 0.6f, pulse: 0.5f)),
            (Stage.Recover, 6, Rest)));

        static readonly (Pose[] Frames, Stage[] Stages) Flinch = Fine(Expand(Rest,
            (Stage.Swing, 1, P(Half, lean: -4.5f, side: -1, drop: 2.4f, twist: 16, r: (-5, 3, 0), l: (3, -3, 0), hand: (0, 8, -9), blade: (0.5f, 0.6f, -0.5f), off: (5, -5, -6), flow: -3, bow: -1, eye: 0.7f)),
            (Stage.Through, 2, P(Half, lean: -3, drop: 2, twist: 10, r: (-5, 3, 0), l: (3, -3, 0), hand: (1, 6, -10), blade: (0.5f, 0.5f, -0.6f), off: (5, -4, -8), flow: -1)),
            (Stage.Recover, 4, Rest)));

        static readonly Pose Falling = P(Wide, lean: 0, rise: 3, drop: 0, twist: 0, r: (-2, 2, 3), l: (0, -2, 1), hand: (1, 8, -8), blade: (0.1f, 0.5f, -0.8f), off: (1, -8, -8), flow: -0.6f, bow: 1.5f);
        // Hung in the night before it comes down; and gathered for it, lower, its wings drawn in over its back.
        static readonly Pose Hung = P(High, lean: 0, rise: 6, drop: 0, twist: 0, r: (-2, 2, 6), l: (0, -2, 4), hand: (1, 7, -9), blade: (0.1f, 0.4f, -0.85f), off: (1, -7, -9), flow: -0.6f, bow: 1.5f);
        static readonly Pose Poised = P(W(42, 70, 30, -74, 30), lean: 1.5f, rise: 3, drop: 2.6f, twist: 0, r: (-2.6f, 2, 5), l: (-0.6f, -2, 3), hand: (2, 5.5f, -10), blade: (0.15f, 0.3f, -0.9f), off: (2, -5.5f, -10), flow: 0.2f, bow: 3.5f);
        static readonly (Pose[] Frames, Stage[] Stages) Entrance = Trailing(Expand(Poised,
            (Stage.Slow, 3, Falling), (Stage.Slow, 3, P(High, lean: 0, rise: 3, drop: 0, twist: 0, r: (-2, 2, 3), l: (0, -2, 1), hand: (1, 7, -9), blade: (0.1f, 0.4f, -0.85f), off: (1, -7, -9), flow: -0.4f, bow: 1.5f)),
            (Stage.Through, 3, P(Low, lean: 3, drop: 7, twist: 0, r: (3, 3.5f, 0), l: (-4, -3, 1), knee: 0.5f, hand: (3, 7, -9), blade: (0.4f, 0.4f, -0.7f), off: (4, -5, -11), flow: 1.6f, bow: 2)),
            (Stage.Long, 4, P(Half, lean: 3, drop: 7.5f, twist: 0, r: (3, 3.5f, 0), l: (-4, -3, 1), knee: 0.5f, hand: (3, 6, -10), blade: (0.4f, 0.4f, -0.7f), off: (4, -4, -12), flow: 0.6f, bow: 3)),
            // Up off the floor: the body first, the feet and the hem left hanging under it, and opened by the air they come through.
            (Stage.Slow, 3, P(W(18, 30, -4, -98, -40), lean: 1, rise: 1, drop: 1, r: (-0.6f, 4.2f, -1), l: (0.6f, -4.2f, -1.6f), bow: 1.6f, flow: -1.6f)),
            (Stage.Slow, 3, P(Half, lean: 0, drop: 0.6f, r: (-1, 3.6f, 0), l: (1, -3.6f, 0), bow: 0.5f, eye: 0)),
            (Stage.Slow, 3, P(Half, lean: 0, drop: 0.4f, bow: -0.5f, halo: 1, eye: 1)), (Stage.Long, 4, P(Half, lean: 0, drop: 0.4f, bow: -0.5f, halo: 1, eye: 1, glow: 0.6f)),
            // The wrist is kept off the robe while the wings fold, so the blade is seen to its point.
            (Stage.Slow, 3, P(Mix(Half, Shut, 0.6f), hand: (2.2f, 6.2f, -11.4f), blade: (0.4f, 0.46f, -0.8f))), (Stage.Slow, 2, Rest)));

        // The same frames with what hangs on the arms of the wings late: the hand a frame, its feathers two, and the long ones
        // still bent the way they came from.
        static (Pose[] Frames, Stage[] Stages) Trailing((Pose[] Frames, Stage[] Stages) blow)
        {
            var late = (Pose[])blow.Frames.Clone();
            for (int f = 0; f < late.Length; f++)
            {
                Pose one = blow.Frames[Math.Max(0, f - 1)], two = blow.Frames[Math.Max(0, f - 2)];
                Wing Late(Wing now, in Wing was, in Wing before)
                {
                    float came = was.Lift + was.Hand * 0.6f + before.Fan * 0.4f - now.Lift - now.Hand * 0.6f - now.Fan * 0.4f;
                    now.Hand = now.Hand + (was.Hand - now.Hand) * 0.7f;
                    now.Fan = now.Fan + (before.Fan - now.Fan) * 0.6f;
                    now.Trail = now.Trail + (was.Trail - now.Trail) * 0.5f;
                    now.Sway = Math.Max(-20, Math.Min(20, came * 0.35f));
                    return now;
                }
                late[f].Right = Late(late[f].Right, one.Right, two.Right);
                late[f].Left = Late(late[f].Left, one.Left, two.Left);
            }
            return (late, blow.Stages);
        }

        static readonly Pose Knelt = P(Limp, lean: 4.5f, drop: 12.5f, twist: 0, r: (-3, 3, 1), l: (-4, -3, 1), knee: 1, hand: (5, 4, -10), blade: (0.84f, 0.4f, -0.2f), off: (5, -4, -11), flow: 0.4f, bow: 5, tip: 26, sunk: 3);

        // Its end is no stun (Broken): the first wave throws its chest open and its wings back, the knees give, and it goes down
        // over its own sword with its wings folded in a heap behind it, its ring in two.
        static readonly Wing Heaped = W(60, 8, -52, -112, -84, flat: 0.34f, size: 0.88f), Heap = W(62, -8, -66, -118, -92, flat: 0.44f, size: 0.84f);
        static readonly (Pose[] Frames, Stage[] Stages) End = Trailing(Expand(Rest,
            (Stage.Through, 3, P(W(60, 30, 44, -76, 20), lean: -6.5f, side: -1, drop: 1.5f, twist: 12, r: (-5, 3, 0), l: (3, -3, 0), hand: (-3, 10, -5), blade: (-0.2f, 0.7f, -0.5f), off: (-3, -10, -4), flow: -3, bow: -4, tip: -16, eye: 1, shake: 0.6f)),
            (Stage.Slow, 6, P(W(60, 24, -14, -104, -50), lean: 2, side: 1, drop: 8, twist: 6, r: (-4, 3, 0), l: (2, -3, 0), knee: 0.55f, hand: (2, 7, -12), blade: (0.35f, 0.55f, -0.75f), off: (3, -6, -11), flow: 0.6f, bow: 1.5f, tip: 14, split: 0.1f, eye: 0.4f)),
            (Stage.Slow, 4, P(Heaped, lean: 8.5f, side: 2, drop: 13, twist: -6, r: (-4, 3, 1), l: (-5, -3, 1), knee: 1, hand: (6, 6, -12), blade: (0.72f, 0.5f, -0.4f), off: (8, -4, -12), flow: 0.4f, bow: 6.5f, tip: 20, sunk: 1, split: 0.55f)),
            (Stage.Slow, 1, P(Heaped, lean: 9, side: 2.2f, drop: 13, twist: -8, r: (-4, 3, 1), l: (-5, -3, 1), knee: 1, hand: (6, 7, -12.6f), blade: (0.7f, 0.56f, -0.36f), off: (9, -4, -12.6f), flow: 0.4f, bow: 7, tip: 22, sunk: 2, split: 0.8f)),
            (Stage.Long, 4, P(Heap, lean: 9.5f, side: 2.4f, drop: 13.4f, twist: -8, r: (-4, 3, 1), l: (-5, -3, 1), knee: 1, hand: (6, 7.4f, -13), blade: (0.68f, 0.6f, -0.34f), off: (9.5f, -4, -13), flow: 0.4f, bow: 7.5f, tip: 24, sunk: 4, split: 1, ash: 0.12f)),
            (Stage.Long, 5, P(Heap, lean: 10, side: 2.4f, drop: 13.4f, twist: -8, r: (-4, 3, 1), l: (-5, -3, 1), knee: 1, hand: (6, 7.4f, -13), blade: (0.68f, 0.6f, -0.34f), off: (9.5f, -4, -13), flow: 0.4f, bow: 8, tip: 28, sunk: 7, split: 1, ash: 0.6f)),
            (Stage.Long, 7, P(Heap, lean: 10, side: 2.4f, drop: 13.4f, twist: -8, r: (-4, 3, 1), l: (-5, -3, 1), knee: 1, hand: (6, 7.4f, -13), blade: (0.68f, 0.6f, -0.34f), off: (9.5f, -4, -13), flow: 0.4f, bow: 8, tip: 30, sunk: 9, split: 1, ash: 1, pulse: 0.6f, fade: 1))));

        // Flat among its wings, this far into a breath, its ring swinging low over the bowed head.
        static Pose Lain(float breath) => P(W(30, -26 + 3 * breath, -74, -100, -88), lean: 5.5f - breath, drop: 13 - 0.4f * breath, twist: 0, r: (-3, 3, 1), l: (-4, -3, 1), knee: 1, hand: (5, 5, -12.4f), blade: (0.76f, 0.44f, -0.46f), off: (5, -3, -11), flow: 0.4f, bow: 6 - 0.8f * breath, eye: 0, tip: 16 + 18 * breath, sunk: 4.5f - breath);
        // No blow of its own looks like it: nothing is raised and nothing lights. The neck goes, and the ring with it; the
        // shoulders, and the wings come loose; the knees; then the elbow once more, and the point swings down to the floor.
        static readonly (Pose[] Frames, Stage[] Stages) BrokenBlow = Expand(Rest,
            (Stage.Slow, 2, P(W(28, 48, -46, -106, -84, size: 0.94f), lean: 2, side: 0.6f, drop: 1.4f, twist: 2, hand: (2.5f, 4, -12), off: (3, -2.4f, -12), flow: 0.4f, bow: 5.5f, tip: 24, sunk: 1.5f)),
            (Stage.Slow, 3, P(W(32, 30, -54, -106, -90), lean: 4, side: 0.4f, drop: 7, twist: 0, r: (-3, 3, 0), l: (0, -3, 0), knee: 0.45f, hand: (4, 4.4f, -11), blade: (0.7f, 0.4f, -0.5f), off: (4, -3.4f, -12), flow: -0.6f, bow: 6.5f, tip: 34, sunk: 2)),
            (Stage.Slow, 3, Knelt),
            (Stage.Slow, 2, P(W(30, -18, -70, -102, -90), lean: 6, drop: 13.2f, twist: 0, r: (-3, 3, 1), l: (-4, -3, 1), knee: 1, hand: (5, 5.4f, -13.4f), blade: (0.72f, 0.46f, -0.54f), off: (5, -3.4f, -12), flow: 0.4f, bow: 6.8f, tip: 10, sunk: 5)),
            (Stage.Slow, 2, Lain(0)), (Stage.Slow, 8, Lain(1)), (Stage.Slow, 8, Lain(0)));
        public const int BrokenFall = 12;
        public static float BrokenStep => StageSeconds(Stage.Slow);
        // Hung in the night, waiting to come in: from level (0) to gathered for it, numbered after the entrance's own frames.
        public const int EnterWaits = 40, EnterGathers = 8;

        // The frames others go by: it touches the ground, gets up, and its halo lights; it is down on its knees, goes to
        // white, and is gone.
        public const int EnterLand = 8, EnterRise = 13, EnterHalo = 21;
        public const int DeathKneels = 13, DeathWhitens = 18, DeathGone = 25;

        const int RoarRise = 12;
        static readonly Pose RoarTop = P(W(26, 42, 38, -84, 34), lean: -4, rise: 1.5f, drop: 0.6f, twist: 0, r: (-4, 4.5f, 0), l: (4, -4, 0), hand: (0, 13, -4), blade: (0.1f, 0.75f, -0.5f), off: (0, -13, -4), flow: 2, bow: -2.5f, halo: 1, eye: 1, glow: 0.8f, pulse: 1);

        static (Pose[] Frames, Stage[] Stages)? BlowOf(ApostlePose pose) => pose switch
        {
            ApostlePose.Fan => FanBlow,
            ApostlePose.Dash => DashBlow,
            ApostlePose.Slash => SlashBlow,
            ApostlePose.SlashBack => SlashBackBlow,
            ApostlePose.SlashDown => SlashDownBlow,
            ApostlePose.Ring => RingBlow,
            ApostlePose.LeapLand => LandBlow,
            ApostlePose.GuardParry => ParryBlow,
            ApostlePose.Rain => RainBlow,
            ApostlePose.Glide => GlideBlow,
            ApostlePose.White => WhiteBlow,
            ApostlePose.Snuff => SnuffBlow,
            ApostlePose.SkyUp => SkyBlow,
            ApostlePose.SkyDive => DiveBlow,
            ApostlePose.Judge => JudgeBlow,
            ApostlePose.Glare => GlareBlow,
            ApostlePose.Hurt => Flinch,
            ApostlePose.Enter => Entrance,
            ApostlePose.Death => End,
            ApostlePose.Broken => BrokenBlow,
            _ => null,
        };

        static Stage[] StagesOf(ApostlePose pose) => BlowOf(pose)?.Stages;

        // How many frames a pose has. A wind-up's are spread over its warning by whoever plays it; a blow's (and Hurt,
        // Enter, Death) each have their own time (FrameSeconds); Idle, Walk, Spent and LeapAir loop.
        public static int FramesOf(ApostlePose pose) => pose switch
        {
            ApostlePose.Idle => IdleFrames,
            ApostlePose.Walk => FlyFrames,
            ApostlePose.Spent => SpentFrames,
            ApostlePose.Start => FlinchFrames,
            ApostlePose.LeapAir => 8,
            ApostlePose.Roar => RoarRise + RoarLoop,
            ApostlePose.GuardStance => 18,
            ApostlePose.LeapAim or ApostlePose.RainAim => 16,
            ApostlePose.SkyGather or ApostlePose.JudgeGather or ApostlePose.SnuffAim => 24,
            ApostlePose.SlashBackAim or ApostlePose.SlashDownAim => 10,
            _ => BlowOf(pose)?.Frames.Length ?? 14,
        };

        public static int RoarFrom => RoarRise;

        // How long a blow's frame is shown (seconds); 0 for a pose without its own time.
        public static float FrameSeconds(ApostlePose pose, int frame)
        {
            var stages = StagesOf(pose);
            return stages == null ? 0 : StageSeconds(stages[Math.Max(0, Math.Min(stages.Length - 1, frame))]);
        }

        public static float Seconds(ApostlePose pose)
        {
            var stages = StagesOf(pose);
            float sum = 0;
            if (stages != null)
                foreach (var stage in stages) sum += StageSeconds(stage);
            return sum;
        }

        // The frame a share of the way (0 to 1) through a pose: by frame count for a wind-up and a loop, by the frames'
        // own times for a blow.
        public static int FrameAt(ApostlePose pose, float progress)
        {
            int count = FramesOf(pose);
            progress = Clamp01(progress);
            var stages = StagesOf(pose);
            if (stages == null) return Math.Min(count - 1, (int)(progress * count));
            float at = progress * Seconds(pose);
            for (int f = 0; f < stages.Length; f++)
            {
                at -= StageSeconds(stages[f]);
                if (at < 0) return f;
            }
            return stages.Length - 1;
        }

        public static bool Swinging(ApostlePose pose, int frame)
        {
            var stages = StagesOf(pose);
            return stages != null && frame >= 0 && frame < stages.Length && (stages[frame] == Stage.Swing || stages[frame] == Stage.Strike);
        }

        // The frame a blow lands on (-1 for a pose that is no blow).
        public static int StrikeFrame(ApostlePose pose) => Array.IndexOf(StagesOf(pose) ?? new Stage[0], Stage.Strike);

        // The wind-up and the blow of an attack of the sheet; false for an id it does not know.
        public static bool PosesOf(string attack, out ApostlePose windUp, out ApostlePose blow)
        {
            (windUp, blow) = attack switch
            {
                "feather_fan" => (ApostlePose.FanAim, ApostlePose.Fan),
                "chase_dash" => (ApostlePose.DashAim, ApostlePose.Dash),
                "triple_slash" => (ApostlePose.SlashAim, ApostlePose.Slash),
                "feather_ring" => (ApostlePose.RingAim, ApostlePose.Ring),
                "lamp_descend" => (ApostlePose.LeapAim, ApostlePose.LeapLand),
                "wing_guard" => (ApostlePose.GuardStance, ApostlePose.GuardParry),
                "feather_rain" => (ApostlePose.RainAim, ApostlePose.Rain),
                "wing_charge" => (ApostlePose.GlideAim, ApostlePose.Glide),
                "snuff_lamp" => (ApostlePose.SnuffAim, ApostlePose.Snuff),
                "fallen_rain" => (ApostlePose.SkyGather, ApostlePose.Rain),
                "nameless_judgment" => (ApostlePose.JudgeGather, ApostlePose.Judge),
                _ => (ApostlePose.Idle, ApostlePose.Idle),
            };
            return blow != ApostlePose.Idle;
        }

        static Pose AimOf(ApostlePose pose, float t) => pose switch
        {
            ApostlePose.FanAim => Keys(t, (0, Rest), (0.35f, P(Half, lean: 1, drop: 3, twist: 6, hand: (0, 5, -10), off: (5, -2, -9), flow: 0.5f)), (0.8f, FanSet), (1, FanSet)),
            ApostlePose.DashAim => Keys(t, (0, P(Half, drop: 2)), (0.7f, DashSet), (1, DashSet)),
            ApostlePose.SlashAim => Keys(t, (0, Rest), (0.75f, SlashSet), (1, SlashSet)),
            ApostlePose.SlashBackAim => Keys(t, (0, SlashBlow.Frames[7]), (0.8f, SlashBackSet), (1, SlashBackSet)),
            ApostlePose.SlashDownAim => Keys(t, (0, SlashBackBlow.Frames[7]), (0.8f, SlashDownSet), (1, SlashDownSet)),
            ApostlePose.RingAim => Keys(t, (0, Rest), (0.3f, P(Half, lean: -1, drop: 0, twist: 0, hand: (1, 9, -7), off: (1, -9, -7), flow: 0.4f)), (0.7f, RingSet), (1, RingSet)),
            ApostlePose.LeapAim => Keys(t, (0, Rest), (0.35f, P(Half, lean: 0, drop: 1, bow: -2, off: (6, -4, -6))), (0.8f, LeapSet), (1, LeapSet)),
            ApostlePose.RainAim => Keys(t, (0, Rest), (0.3f, P(Half, lean: 2, drop: 3, twist: -4, off: (7, -1, -10), bow: 1.5f)), (0.75f, RainSet), (1, RainSet)),
            ApostlePose.GlideAim => Keys(t, (0, Rest), (0.35f, P(High, lean: 4, drop: 7, twist: 14, r: (-6, 3, 0), l: (4, -3, 0), hand: (-3, 6, -8), blade: (0.7f, 0.3f, -0.5f), off: (7, -3, -8))), (0.8f, GlideSet), (1, GlideSet)),
            ApostlePose.WhiteAim => Keys(t, (0, Rest), (0.3f, P(Shut, lean: 1.5f, drop: 2.5f, bow: 3)), (0.75f, WhiteSet), (1, WhiteSet)),
            ApostlePose.SnuffAim => Keys(t, (0, Rest), (0.4f, P(Half, lean: 0, drop: 0.6f, twist: -18, off: (8, -3, -4), hand: (-1, 6, -11), blade: (0, 0.35f, -0.9f), flow: 0.8f)), (0.75f, SnuffSet), (1, SnuffSet)),
            ApostlePose.SkyGather => Keys(t, (0, Rest), (0.25f, P(Wide, lean: -1, rise: 1, drop: 0, twist: 0, hand: (1, 10, -6), blade: (0.1f, 0.6f, -0.7f), off: (1, -10, -6), bow: -2, halo: 0.6f)), (0.7f, SkySet), (1, SkySet)),
            ApostlePose.GlareAim => Keys(t, (0, P(Half, lean: 0, drop: 0.6f)), (0.45f, P(Wrapped, lean: 1, rise: 1, drop: 1, twist: -10, hand: (0, 6, -10), off: (8, -2, -4), flow: 0.6f, bow: 2)), (0.8f, GlareSet), (1, GlareSet)),
            ApostlePose.JudgeGather => Keys(t, (0, Rest), (0.3f, P(Half, lean: 2, drop: 1.6f, twist: 0, hand: (8, -5, -6), blade: (0.1f, 0, 1), both: 1, bow: 2.5f, halo: 0.4f)), (0.55f, P(Half, lean: 0, drop: 0.6f, twist: 0, hand: (8, -5.4f, 5), blade: (0.6f, 0, -0.5f), both: 1, bow: 0, halo: 1, glow: 0.6f)), (0.8f, JudgeSet), (1, JudgeSet)),
            _ => Rest,
        };

        // How far off the ground it hangs (pixels): it never touches it but where a blow puts it down on a knee, spent, or
        // at its end.
        const float Hover = 7;

        static float LiftOf(ApostlePose pose, int frame, in Pose p)
        {
            float share = pose switch
            {
                ApostlePose.Spent => 0,
                ApostlePose.Enter => Clamp01((frame - EnterRise) / 6f),
                ApostlePose.Death => 1 - Clamp01(frame / 5f),
                ApostlePose.Broken => 1 - Clamp01((frame - 1) / 4f),
                _ => 1,
            };
            return Hover * share * (1 - p.Knee) * (1 - Clamp01((p.Drop - 7) / 4));
        }

        static Pose PoseOf(ApostlePose pose, int frame)
        {
            if (frame >= JointBase) return JointPose(frame);
            var p = GroundPoseOf(pose, frame);
            float lift = LiftOf(pose, frame, p);
            if (lift <= 0) return p;
            p.Rise += lift;
            // One foot hangs under the other, both clear of the floor.
            float hangs = pose == ApostlePose.Enter ? LiftOf(pose, frame - 2, p) : lift;
            p.RightU += hangs;
            p.LeftU += hangs + 1.4f * hangs / Hover;
            return p;
        }

        // The pose as it would be with the floor under it.
        static Pose GroundPoseOf(ApostlePose pose, int frame)
        {
            int count = FramesOf(pose);
            var blow = BlowOf(pose);
            if (pose == ApostlePose.Enter && frame >= EnterWaits) return Lerp(Hung, Poised, (frame - EnterWaits) / (float)EnterGathers);
            if (blow.HasValue) return blow.Value.Frames[Math.Max(0, Math.Min(count - 1, frame))];
            int f = ((frame % count) + count) % count;
            float t = count > 1 ? f / (float)(count - 1) : 0, cycle = f / (float)count * 2 * (float)Math.PI;
            float c = (float)Math.Cos(cycle);
            Pose made;
            switch (pose)
            {
                case ApostlePose.Idle: return Hangs(frame);
                case ApostlePose.Walk: return Flies(frame);
                case ApostlePose.Spent: return Pants(f);
                case ApostlePose.Start: return Starts(f);
                case ApostlePose.LeapAir:
                {
                    var wing = Mix(High, Low, 0.5f - 0.5f * c);
                    return P(wing, lean: 4, rise: 2, drop: 0, r: (-6, 2, 4), l: (-3, -2, 2), hand: (0, 7, -8), blade: (-0.2f, 0.5f, -0.7f), off: (5, -5, -7), flow: 4, glow: 0.4f);
                }
                case ApostlePose.Roar:
                    if (f < RoarRise) return Keys(f / (float)RoarRise, (0, Rest), (0.5f, P(Wrapped, lean: 4, drop: 6, twist: 0, hand: (6, -3, -8), blade: (0.1f, -0.1f, 1), off: (6, 3, -7), bow: 4, pulse: 0.4f)), (1, RoarTop));
                    made = RoarTop;
                    float shook = Sine((f - RoarRise) / (float)RoarLoop), next = Sine((f - RoarRise) / (float)RoarLoop + 0.3f);
                    made.Right.Fan += 6 * shook;
                    made.Left.Fan += 6 * shook;
                    made.Right.Hand += 4 * next;
                    made.Left.Hand += 4 * next;
                    made.Flow += 0.8f * next;
                    return made;
                case ApostlePose.GuardStance:
                    if (t < 0.3f) return Keys(t / 0.3f, (0, Rest), (0.5f, P(Half, drop: 2, twist: 0, hand: (4, 4, -9), blade: (0.3f, 0.1f, 0.5f))), (1, Guarded));
                    made = Guarded;
                    made.Drop += 0.4f * (float)Math.Sin(t * 14);
                    made.Pulse = 0.25f + 0.2f * (float)Math.Sin(t * 20);
                    return made;
                default:
                    made = Winds(pose, t);
                    // Held at the last: the light on it beats, so it never stands quite still.
                    if (t > 0.8f)
                    {
                        float beats = (float)Math.Sin((t - 0.8f) * 5 * Round1);
                        made.Pulse = Math.Max(0, made.Pulse + 0.15f * beats);
                        made.Right.Fan += 1.6f * beats;
                        made.Left.Fan += 1.6f * beats;
                    }
                    return made;
            }
        }
    }
}
