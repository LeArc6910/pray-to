using System.Collections.Generic;

namespace Game.Client
{
    // What hero Kyle is doing, which picks his frame (Docs/EndgameBosses.md 2.4, Docs/EndgameBossConcepts.md E2). Every
    // attack is a wind-up of the whole body (the pose named first), then the blow out of it (named second).
    enum KylePose
    {
        Idle,
        Walk,
        Hurt,
        Roar,
        // Before the fight: standing over his planted sword, both hands on the pommel, looking down at it.
        Asleep,
        // The entrance: he looks up, draws the sword out of the ground, turns it over once and levels it.
        Enter,
        // The end: he does not die. The sword planted, down on a knee, then the scabbard held out.
        Yield,
        // Spent: leaning on the sword, whose point keeps to its spot on the floor, breathing (the opening); a loop.
        Spent,
        // Broken by the end of his own finisher: bent double over the sword stuck in ahead of him, but on his feet (only when
        // he yields does a knee touch the ground); a loop.
        Broken,
        ThrustAim,
        Thrust,
        // The first of the two cuts, from his right to his left, and the second back the other way.
        CutAim,
        Cut,
        CutBackAim,
        CutBack,
        // The sword home in its scabbard, the thumb on the guard: struck now, he answers.
        NotoStance,
        NotoCut,
        // The eyes flash, the head turns after where one has rolled; then the step in and the cut down.
        ReadGaze,
        ReadCut,
        // The echoes: the fire general's call to loose, the samurai's draw, the black knight's hammer, the lava titan's
        // fists, the void lord's turning back of time.
        GeneralRaise,
        GeneralCall,
        SamuraiDraw,
        SamuraiCut,
        KnightRaise,
        KnightSmash,
        TitanRaise,
        TitanPlant,
        VoidTurn,
        VoidRewind,
        // The hero's flash: sunk low, the sword behind his back; one stroke across everything.
        FlashGather,
        FlashCut,
        // The last day of the demon castle: the sword raised in both hands, black smoke pouring over it; seven strokes.
        LastRaise,
        LastCuts,
        // His footwork: tucked over his shoulder, the sword home, and up again on the way you mostly roll (from the side
        // whichever way he goes).
        Roll,
        // Round you with his front to you, the small steps he turns on, the grip changed while he waits, and a blow felt.
        Sidle,
        Step,
        Regrip,
        Jolt,
        // Into being stunned (the point finds the floor, then the wrist gives and the elbow) and out of it (the head first,
        // the rear foot pushes, the sword comes up); and the walk stopped on the front knee.
        Reel,
        Rally,
        Halt,
    }

    // Whose light is on his sword.
    enum KyleTint
    {
        Dawn,
        General,
        Samurai,
        Knight,
        Titan,
        Void,
        Black,
    }

    // Hero Kyle (EB2, 2026-12-22), after the picture the person picked of the local image models' (Docs/ArtSources.md):
    // brown hair, a red-brown cape and tunic, padded cream sleeves, leather bracers and boots, a plain straight sword
    // held in two hands; the dark silver scabbard at his hip is the story's. The body is a small skeleton in the round
    // (ahead, to his right, up; pixels) looked at from five sides, so every blow is the same blow from everywhere: the
    // trunk is a round drawn by where on it a pixel lies, the limbs are bent at knee and elbow to where the feet and
    // hands are, the cape is a cloth hung from the shoulders, and only the head is a picture for each side. Faces
    // right; WorldView flips it for the left.
    static partial class HeroKyleArt
    {
        public const int Width = 128;
        public const int Height = 114;
        // Rows under his feet; WorldView stands the picture on this row (Pivot). The feet are about the middle column.
        public const int Floor = 18;
        // How tall he stands, for the name and marks over him.
        public const int BodyHeight = 49;

        const int GroundRow = Height - Floor - 1;
        const float HipHigh = 18.5f, ShoulderHigh = 15, ShoulderWide = 6;
        const float SwordLength = 25;
        const float ScabbardLength = 21;

        // ---- A pose. The body: leant ahead (pixels at the shoulders), leant to his right, risen, sunk at the hips, the
        // chest turned (degrees, above 0 to his right); the right foot and the left (ahead, right, up from under him),
        // how far the left knee goes to the ground; the sword hand from its shoulder and the way the blade points,
        // both turned about the upright by Spin (degrees); the other hand on the grip (1) or on the scabbard (0); the
        // cape streamed back (pixels at the hem); the head bowed (pixels) and turned (views, above 0 toward the eye);
        // the sword in its scabbard (above a half), the scabbard held out ahead (0 to 1); the blade's glow, the eyes'
        // flash (0 to 1), shut below 0; teeth clenched; black smoke; a shake, a halo, how thin he has gone, the smear
        // the blade leaves, and how far he is turned over (degrees, head first) and drawn up into a ball: the roll. ----
        struct Pose
        {
            public float Lean, Side, Rise, Drop, Twist, RightF, RightR, RightU, LeftF, LeftR, LeftU, Knee, HandF, HandR, HandU, BladeF, BladeR, BladeU, Spin, Off, Cape, Bow, Turn, Sheath,
                Lend, Glow, Eye, Grit, Smoke, Shake, Pulse, Fade, Trail, Over, Tuck;
            // Set after P: the hips over to one foot (pixels, above 0 to his right); the right elbow out to the side and the
            // flat of the blade shown (0 to 1); the fist slid down the grip, and the sword fallen out of it (0 to 1); the
            // cape's hem spread on the floor, lifted at one side (above 0 his right) and left behind in a turn (degrees);
            // the empty hand let go (0 to 1) and how far ahead it swings (-1 to 1).
            public float Hips, Elbow, Flat, Slip, Topple, Spread, Lift, Wrap, Free, Swing;
        }

        static Pose P(float lean = 1, float side = 0, float rise = 0, float drop = 2f, float twist = -12, (float F, float R, float U)? right = null, (float F, float R, float U)? left = null,
            float knee = 0, (float F, float R, float U)? hand = null, (float F, float R, float U)? blade = null, float spin = 0, float off = 1, float cape = 1, float bow = 0, float turn = 0,
            float sheath = 0, float lend = 0, float glow = 0, float eye = 0, float grit = 0, float smoke = 0, float shake = 0, float pulse = 0, float fade = 0, float trail = 0)
        {
            var r = right ?? (-6f, 4.5f, 0f);
            var l = left ?? (6.5f, -4f, 0f);
            var h = hand ?? (7f, -5f, -9f);
            var b = blade ?? (0.78f, -0.12f, 0.6f);
            return new Pose
            {
                Lean = lean, Side = side, Rise = rise, Drop = drop, Twist = twist, RightF = r.F, RightR = r.R, RightU = r.U, LeftF = l.F, LeftR = l.R, LeftU = l.U, Knee = knee,
                HandF = h.F, HandR = h.R, HandU = h.U, BladeF = b.F, BladeR = b.R, BladeU = b.U, Spin = spin, Off = off, Cape = cape, Bow = bow, Turn = turn, Sheath = sheath, Lend = lend,
                Glow = glow, Eye = eye, Grit = grit, Smoke = smoke, Shake = shake, Pulse = pulse, Fade = fade, Trail = trail,
            };
        }

        static readonly Pose Rest = P();

        static Pose Lerp(Pose a, Pose b, float u)
        {
            float L(float x, float y) => x + (y - x) * u;
            return new Pose
            {
                Lean = L(a.Lean, b.Lean), Side = L(a.Side, b.Side), Rise = L(a.Rise, b.Rise), Drop = L(a.Drop, b.Drop), Twist = L(a.Twist, b.Twist), RightF = L(a.RightF, b.RightF),
                RightR = L(a.RightR, b.RightR), RightU = L(a.RightU, b.RightU), LeftF = L(a.LeftF, b.LeftF), LeftR = L(a.LeftR, b.LeftR), LeftU = L(a.LeftU, b.LeftU), Knee = L(a.Knee, b.Knee),
                HandF = L(a.HandF, b.HandF), HandR = L(a.HandR, b.HandR), HandU = L(a.HandU, b.HandU), BladeF = L(a.BladeF, b.BladeF), BladeR = L(a.BladeR, b.BladeR), BladeU = L(a.BladeU, b.BladeU),
                Spin = L(a.Spin, b.Spin), Off = L(a.Off, b.Off), Cape = L(a.Cape, b.Cape), Bow = L(a.Bow, b.Bow), Turn = L(a.Turn, b.Turn), Sheath = L(a.Sheath, b.Sheath), Lend = L(a.Lend, b.Lend),
                Glow = L(a.Glow, b.Glow), Eye = L(a.Eye, b.Eye), Grit = L(a.Grit, b.Grit), Smoke = L(a.Smoke, b.Smoke), Shake = L(a.Shake, b.Shake), Pulse = L(a.Pulse, b.Pulse), Fade = L(a.Fade, b.Fade),
                Trail = L(a.Trail, b.Trail), Over = L(a.Over, b.Over), Tuck = L(a.Tuck, b.Tuck),
                Hips = L(a.Hips, b.Hips), Elbow = L(a.Elbow, b.Elbow), Flat = L(a.Flat, b.Flat), Slip = L(a.Slip, b.Slip), Topple = L(a.Topple, b.Topple), Spread = L(a.Spread, b.Spread),
                Lift = L(a.Lift, b.Lift), Wrap = L(a.Wrap, b.Wrap), Free = L(a.Free, b.Free), Swing = L(a.Swing, b.Swing),
            };
        }

        // Key poses at times 0..1, eased in and out between each pair.
        static Pose Keys(float t, params (float At, Pose Pose)[] keys)
        {
            for (int i = 1; i < keys.Length; i++)
            {
                if (t > keys[i].At && i < keys.Length - 1) continue;
                float u = Clamp01((t - keys[i - 1].At) / System.Math.Max(0.001f, keys[i].At - keys[i - 1].At));
                return Lerp(keys[i - 1].Pose, keys[i].Pose, u * u * (3 - 2 * u));
            }
            return keys[keys.Length - 1].Pose;
        }

        // A blow's frames come in stages, each frame shown for its stage's time: the swing (too fast to see), the strike,
        // the follow through, held (the opening to hit back), back to the guard; the pause between two of the seven
        // strokes; and the slow parts of the entrance and the end.
        enum Stage : byte
        {
            Swing,
            Strike,
            Through,
            Held,
            Recover,
            Pause,
            Slow,
            Long,
        }

        static float StageSeconds(Stage stage) => stage switch
        {
            Stage.Swing => 0.03f,
            Stage.Strike => 0.1f,
            Stage.Through => 0.07f,
            // (Twice the frames of the tables below: Expand.)
            Stage.Held => 0.06f,
            Stage.Recover => 0.05f,
            Stage.Pause => 0.105f,
            Stage.Slow => 0.085f,
            _ => 0.16f,
        };

        static (Pose[] Frames, Stage[] Stages) Expand(Pose from, params (Stage Stage, int Frames, Pose To)[] stages)
        {
            var frames = new List<Pose>();
            var kinds = new List<Stage>();
            var last = from;
            foreach (var (stage, frameCount, to) in stages)
            {
                // Held: twice the frames for the same time, breathing. Back to his guard: HeroKyleArt.Motion.cs.
                bool held = stage == Stage.Held, home = stage == Stage.Recover && to.Equals(Rest);
                int count = held ? frameCount * 2 : home ? frameCount + 2 : frameCount;
                for (int i = 1; i <= count; i++)
                {
                    float u = i / (float)count;
                    if (held || home)
                    {
                        frames.Add(home ? Settled(last, u) : Let(Lerp(last, to, Eased(Clamp01(u * 2))), u));
                        kinds.Add(stage);
                        continue;
                    }
                    frames.Add(Lerp(last, to, stage == Stage.Swing ? u * u : u * u * (3 - 2 * u)));
                    kinds.Add(stage);
                }
                last = to;
            }
            return (frames.ToArray(), kinds.ToArray());
        }

        // ---- The wind-ups' last poses, and the blows out of them. ----

        // Straight thrust: back on the rear leg, the sword drawn back level by the right hip; the long lunge.
        static readonly Pose ThrustAimed = P(-3, drop: 3.5f, twist: 42, right: (-7, 5, 0), left: (6, -2.5f, 0), hand: (-4, 4, -5), blade: (1, -0.06f, 0.05f), cape: -1, glow: 0.5f);
        static readonly (Pose[] Frames, Stage[] Stages) ThrustBlow = Expand(ThrustAimed,
            (Stage.Swing, 3, P(6, drop: 5, twist: -28, right: (-9, 4, 0), left: (10, -3, 0), hand: (12, -5, -3), blade: (1, -0.02f, 0), off: 0.3f, cape: 8, glow: 1, trail: 1)),
            (Stage.Strike, 1, P(9, drop: 6.5f, twist: -40, right: (-11, 4, 0), left: (12, -3, 0), hand: (13, -4, -2), blade: (1, 0, 0), off: 0, cape: 11, glow: 1, trail: 0.7f)),
            (Stage.Through, 2, P(9, drop: 6.5f, twist: -40, right: (-11, 4, 0), left: (12, -3, 0), hand: (13, -4, -2), blade: (1, 0, 0.02f), off: 0, cape: 6, glow: 0.6f)),
            (Stage.Held, 3, P(8, drop: 6.3f, twist: -38, right: (-11, 4, 0), left: (12, -3, 0), hand: (12, -4, -3), blade: (1, 0, -0.04f), off: 0, cape: 2)),
            (Stage.Recover, 6, Rest));

        // The first cut: wound up to his right, the blade out behind the shoulder; through to his left.
        static readonly Pose CutWound = P(-1, 1, drop: 3, twist: 58, right: (-6, 5, 0), left: (5, -4, 0), hand: (-3, 6, 3), blade: (-0.7f, 0.5f, 0.5f), cape: -1, glow: 0.4f);
        static readonly Pose CutThrough = P(6, -1, drop: 5, twist: -58, right: (-7, 5, 0), left: (9, -4, 0), hand: (6, -13, -8), blade: (0.15f, -0.95f, -0.25f), cape: 8, glow: 1, trail: 1);
        static readonly (Pose[] Frames, Stage[] Stages) CutBlow = Expand(CutWound,
            (Stage.Swing, 1, P(1, drop: 3.5f, twist: 35, left: (7, -4, 0), hand: (4, 9, 1), blade: (0.35f, 0.9f, 0.2f), cape: 3, glow: 1, trail: 1)),
            (Stage.Swing, 2, P(5, drop: 4.5f, twist: -15, right: (-7, 5, 0), left: (9, -4, 0), hand: (12, -3, -3), blade: (1, 0, 0), cape: 6, glow: 1, trail: 1)),
            (Stage.Strike, 1, CutThrough),
            (Stage.Through, 2, P(5, -1, drop: 5, twist: -62, right: (-7, 5, 0), left: (9, -4, 0), hand: (3, -14, -8), blade: (-0.2f, -0.95f, -0.25f), cape: 4, glow: 0.4f, trail: 0.3f)),
            (Stage.Held, 3, P(4, -1, drop: 4.8f, twist: -60, right: (-7, 5, 0), left: (9, -4, 0), hand: (3, -14, -9), blade: (-0.2f, -0.9f, -0.35f), cape: 1)),
            (Stage.Recover, 6, Rest));

        // The second: out of where the first ended, back up and across to his right with a step.
        static readonly Pose CutBackWound = P(3, -1, drop: 4.5f, twist: -64, right: (-5, 5, 0), left: (7, -4, 0), hand: (0, -14, -6), blade: (-0.6f, -0.75f, 0.1f), cape: 1, glow: 0.5f);
        // Where the wind-up for it starts: the first cut's end without its light.
        static readonly Pose CutOpen = P(5, -1, drop: 5, twist: -60, right: (-7, 5, 0), left: (9, -4, 0), hand: (4, -13.5f, -8), blade: (0, -0.95f, -0.25f), cape: 3, glow: 0.3f);
        static readonly (Pose[] Frames, Stage[] Stages) CutBackBlow = Expand(CutBackWound,
            (Stage.Swing, 1, P(5, drop: 4.5f, twist: -30, right: (2, 5, 1.5f), left: (5, -5, 0), hand: (8, -11, -4), blade: (0.6f, -0.8f, 0), cape: 4, glow: 1, trail: 1)),
            (Stage.Swing, 2, P(7, drop: 4, twist: 20, right: (9, 4, 0), left: (-4, -5, 0), hand: (13, 0, 0), blade: (1, 0.15f, 0.12f), off: 0.6f, cape: 8, glow: 1, trail: 1)),
            (Stage.Strike, 1, P(6, 1, drop: 4, twist: 58, right: (10, 4, 0), left: (-6, -5, 0), hand: (7, 11, 4), blade: (0.35f, 0.85f, 0.45f), off: 0, cape: 9, glow: 1, trail: 1)),
            (Stage.Through, 2, P(5, 1, drop: 4, twist: 64, right: (10, 4, 0), left: (-6, -5, 0), hand: (2, 12, 5), blade: (-0.1f, 0.85f, 0.55f), off: 0, cape: 4, glow: 0.4f, trail: 0.3f)),
            (Stage.Held, 3, P(4, 1, drop: 4, twist: 60, right: (10, 4, 0), left: (-6, -5, 0), hand: (3, 12, 2), blade: (0.1f, 0.85f, 0.4f), off: 0, cape: 1)),
            (Stage.Recover, 6, Rest));

        // Received and cut: the sword home, sunk over the front knee, utterly still; the draw is the answer.
        static readonly Pose NotoSet = P(5, drop: 5.5f, twist: -36, right: (7, 4, 0), left: (-8, -5, 0), hand: (4, -9, -14), blade: (0.8f, 0.3f, 0.2f), off: 0, cape: 0.5f, bow: 1.5f, sheath: 1, eye: 0.4f);
        static readonly Pose DrawnOut = P(9, 1, drop: 6.5f, twist: 52, right: (12, 4, 0), left: (-10, -5, 0), hand: (9, 9, 2), blade: (0.5f, 0.85f, 0.15f), off: 0, cape: 11, glow: 1, trail: 1);
        static readonly Pose DrawnThrough = P(8, 1, drop: 6.5f, twist: 62, right: (12, 4, 0), left: (-10, -5, 0), hand: (3, 13, 3), blade: (0, 0.98f, 0.2f), off: 0, cape: 6, glow: 0.7f, trail: 0.4f);
        static readonly Pose DrawnHeld = P(7, 1, drop: 6.2f, twist: 60, right: (12, 4, 0), left: (-10, -5, 0), hand: (3, 13, 2), blade: (0, 0.98f, 0.15f), off: 0, cape: 1);
        static readonly (Pose[] Frames, Stage[] Stages) NotoBlow = Expand(NotoSet,
            (Stage.Swing, 1, P(7, drop: 6, twist: -20, right: (10, 4, 0), left: (-9, -5, 0), hand: (8, -9, -8), blade: (0.75f, -0.65f, 0.1f), off: 0, cape: 5, glow: 1, eye: 1, trail: 0.6f)),
            (Stage.Swing, 1, P(9, drop: 6.5f, twist: 15, right: (12, 4, 0), left: (-10, -5, 0), hand: (13, 0, -1), blade: (1, 0.1f, 0.05f), off: 0, cape: 9, glow: 1, eye: 1, trail: 1)),
            (Stage.Strike, 1, DrawnOut), (Stage.Through, 2, DrawnThrough), (Stage.Held, 3, DrawnHeld), (Stage.Recover, 7, Rest));

        // Read and cut: upright, the point lowered, the head turned after the roller with the eyes alight; a long step
        // and the cut straight down on where they will be.
        static readonly Pose ReadSet = P(-1, rise: 0.5f, drop: 0.5f, twist: 18, right: (-4, 4, 0), left: (3, -4, 0), hand: (3, 3, -11), blade: (0.45f, 0.5f, -0.6f), off: 0, cape: 1, turn: 1, eye: 1);
        // (His head goes on after you while the rest of him is still.)
        static readonly Pose ReadStill = P(-1.4f, 0.4f, rise: 0.5f, drop: 0.9f, twist: 21, right: (-4, 4, 0), left: (3, -4, 0), hand: (3, 3.4f, -11.5f), blade: (0.4f, 0.56f, -0.62f), off: 0, cape: 1.8f, turn: 1, eye: 1);
        static readonly Pose ReadLifted = P(-2, rise: 1, drop: 1, twist: 26, right: (-5, 4, 0), left: (6, -4, 1.5f), hand: (-1, -2, 11), blade: (-0.6f, 0.2f, 0.7f), cape: 2, turn: 1, glow: 0.7f, eye: 1);
        static readonly (Pose[] Frames, Stage[] Stages) ReadBlow = Expand(ReadLifted,
            (Stage.Swing, 1, P(3, drop: 3, twist: 10, right: (-7, 4, 0), left: (9, -4, 2), hand: (6, -4, 11), blade: (0.5f, 0, 0.85f), cape: 6, glow: 1, eye: 1, trail: 1)),
            (Stage.Swing, 2, P(8, drop: 5.5f, twist: -10, right: (-10, 4, 0), left: (12, -4, 0), hand: (12, -5, 0), blade: (1, 0, 0), cape: 10, glow: 1, eye: 0.6f, trail: 1)),
            (Stage.Strike, 1, P(10, drop: 7, twist: -18, right: (-11, 4, 0), left: (12, -4, 0), hand: (10, -6, -9), blade: (0.85f, 0, -0.5f), cape: 12, bow: 1, glow: 1, shake: 0.5f, trail: 1)),
            (Stage.Through, 2, P(10, drop: 7, twist: -18, right: (-11, 4, 0), left: (12, -4, 0), hand: (9, -6, -10), blade: (0.8f, 0, -0.55f), cape: 6, bow: 1, glow: 0.4f)),
            (Stage.Held, 3, P(9, drop: 6.8f, twist: -18, right: (-11, 4, 0), left: (12, -4, 0), hand: (9, -6, -10), blade: (0.8f, 0, -0.55f), cape: 2, bow: 1)),
            (Stage.Recover, 6, Rest));

        // The fire general's volley: the sword straight up like a standard, the other hand back at the scabbard; brought
        // down level to loose.
        static readonly Pose GeneralUp = P(-2, rise: 1.5f, drop: 0, twist: 12, right: (-4, 4, 0), left: (4, -4, 0), hand: (1, 0, 13), blade: (0.05f, 0, 1), off: 0, cape: 4, bow: -0.6f, glow: 1, pulse: 0.3f);
        static readonly (Pose[] Frames, Stage[] Stages) GeneralBlow = Expand(GeneralUp,
            (Stage.Swing, 2, P(3, drop: 2, twist: -10, left: (8, -4, 0), hand: (9, -2, 9), blade: (0.7f, 0, 0.7f), off: 0, cape: 6, glow: 1, trail: 1)),
            (Stage.Strike, 1, P(6, drop: 4, twist: -26, right: (-6, 4, 0), left: (10, -4, 0), hand: (13, -2, 1), blade: (1, 0, 0.04f), off: 0, cape: 10, glow: 1, trail: 1, shake: 0.5f)),
            (Stage.Through, 2, P(6, drop: 4, twist: -26, right: (-6, 4, 0), left: (10, -4, 0), hand: (13, -2, 1), blade: (1, 0, 0.06f), off: 0, cape: 7, glow: 0.9f)),
            (Stage.Held, 5, P(5, drop: 3.8f, twist: -24, right: (-6, 4, 0), left: (10, -4, 0), hand: (12, -2, 0), blade: (1, 0, 0.04f), off: 0, cape: 3, glow: 0.4f)),
            (Stage.Recover, 6, Rest));

        // The samurai's draw: lower and further round than his own, petals on the edge.
        static readonly Pose SamuraiSet = P(6, drop: 7, twist: -52, right: (9, 4, 0), left: (-10, -5, 0), hand: (2, -10, -14), blade: (0.8f, 0.3f, 0.2f), off: 0, cape: 1, bow: 2, sheath: 1, glow: 1, eye: 0.3f);
        static readonly (Pose[] Frames, Stage[] Stages) SamuraiBlow = Expand(SamuraiSet,
            (Stage.Swing, 1, P(8, drop: 7, twist: -30, right: (11, 4, 0), left: (-11, -5, 0), hand: (6, -11, -7), blade: (0.5f, -0.85f, 0), off: 0, cape: 6, glow: 1, trail: 0.7f)),
            (Stage.Swing, 1, P(10, drop: 7.5f, twist: 12, right: (13, 4, 0), left: (-11, -5, 0), hand: (13, -1, -1), blade: (1, 0, 0), off: 0, cape: 11, glow: 1, trail: 1)),
            (Stage.Strike, 1, P(10, 1, drop: 7.5f, twist: 60, right: (13, 4, 0), left: (-11, -5, 0), hand: (8, 10, 1), blade: (0.4f, 0.9f, 0.1f), off: 0, cape: 13, glow: 1, trail: 1)),
            (Stage.Through, 3, P(9, 1, drop: 7.5f, twist: 72, right: (13, 4, 0), left: (-11, -5, 0), hand: (0, 13, 3), blade: (-0.3f, 0.95f, 0.15f), off: 0, cape: 7, glow: 0.8f, trail: 0.4f)),
            (Stage.Held, 3, P(8, 1, drop: 7.2f, twist: 70, right: (13, 4, 0), left: (-11, -5, 0), hand: (0, 13, 2), blade: (-0.3f, 0.95f, 0.1f), off: 0, cape: 1, glow: 0.3f)),
            (Stage.Recover, 7, Rest));

        // The black knight's hammer: hauled far back over the head, the weight of iron on it; crashed down.
        static readonly Pose KnightUp = P(-6, rise: 1, drop: 1.5f, twist: 8, right: (-7, 5, 0), left: (6, -5, 0), hand: (-5, -5, 11), blade: (-0.85f, 0, 0.3f), cape: -1, bow: -1, glow: 1, grit: 1, shake: 0.35f);
        static readonly (Pose[] Frames, Stage[] Stages) KnightBlow = Expand(KnightUp,
            (Stage.Swing, 2, P(0, rise: 2, drop: 1, twist: 0, right: (-6, 5, 0), left: (8, -5, 2), hand: (5, -5, 12), blade: (0.45f, 0, 0.9f), cape: 5, glow: 1, grit: 1, trail: 1)),
            (Stage.Swing, 2, P(8, drop: 5, twist: -6, right: (-8, 5, 0), left: (11, -5, 0), hand: (12, -6, 0), blade: (1, 0, -0.1f), cape: 10, glow: 1, grit: 1, trail: 1)),
            (Stage.Strike, 1, P(12, drop: 9, twist: -8, right: (-10, 5, 0), left: (11, -5, 0), hand: (9, -6, -11), blade: (0.85f, 0, -0.45f), cape: 13, bow: 2, glow: 1, grit: 1, shake: 1, pulse: 0.5f, trail: 1)),
            (Stage.Through, 2, P(12, drop: 9, twist: -8, right: (-10, 5, 0), left: (11, -5, 0), hand: (9, -6, -11), blade: (0.85f, 0, -0.42f), cape: 5, bow: 2, glow: 0.8f, grit: 1, shake: 0.6f)),
            (Stage.Held, 5, P(11, drop: 8.6f, twist: -8, right: (-10, 5, 0), left: (11, -5, 0), hand: (9, -6, -11), blade: (0.85f, 0, -0.42f), cape: 1, bow: 2, glow: 0.3f)),
            (Stage.Recover, 7, Rest));

        // The lava titan's fists: the sword lifted point down in both hands, driven into the ground.
        static readonly Pose TitanUp = P(-3, rise: 2, drop: 0, twist: 0, right: (-3, 5.5f, 0), left: (3, -5.5f, 0), hand: (3, 1, 11), blade: (0.25f, 0.12f, -0.95f), cape: 3, bow: -1, glow: 1, grit: 1, shake: 0.35f, pulse: 0.3f);
        static readonly (Pose[] Frames, Stage[] Stages) TitanBlow = Expand(TitanUp,
            (Stage.Swing, 3, P(5, drop: 6, twist: 0, right: (-5, 6, 0), left: (6, -6, 0), hand: (8, -6, -7), blade: (0.03f, 0, -1), cape: 9, bow: 1, glow: 1, grit: 1, trail: 1)),
            (Stage.Strike, 1, P(7, drop: 9, twist: 0, right: (-6, 6, 0), left: (7, -6, 0), hand: (7, -6, -10), blade: (0, 0, -1), cape: 12, bow: 2, glow: 1, grit: 1, shake: 1, pulse: 0.8f)),
            (Stage.Through, 2, P(7, drop: 9, twist: 0, right: (-6, 6, 0), left: (7, -6, 0), hand: (7, -6, -10), blade: (0, 0, -1), cape: 6, bow: 2, glow: 1, grit: 1, shake: 0.6f, pulse: 0.5f)),
            (Stage.Held, 5, P(6, drop: 8.6f, twist: 0, right: (-6, 6, 0), left: (7, -6, 0), hand: (7, -6, -10), blade: (0, 0, -1), cape: 1, bow: 2, glow: 0.4f)),
            (Stage.Recover, 7, Rest));

        // The void lord's turning back: the sword upright before him, turned round like the hand of a clock, backward.
        static readonly Pose VoidUp = P(-1, rise: 1, drop: 0.5f, twist: -10, right: (-3, 4, 0), left: (3, -4, 0), hand: (9, -5, 1), blade: (0.05f, 0, 1), off: 0, cape: 4, glow: 1, eye: 0.5f, pulse: 0.4f);
        static readonly (Pose[] Frames, Stage[] Stages) VoidBlow = Expand(VoidUp,
            (Stage.Swing, 3, P(1, drop: 1.5f, twist: -24, hand: (10, -8, 0), blade: (0.1f, -0.9f, 0.45f), off: 0, cape: 7, glow: 1, eye: 0.6f, trail: 1)),
            (Stage.Swing, 3, P(1, drop: 2, twist: -6, hand: (11, -5, -2), blade: (0.2f, 0.1f, -1), off: 0, cape: 7, glow: 1, eye: 0.6f, trail: 1)),
            (Stage.Strike, 1, P(1, 1, drop: 2, twist: 24, hand: (9, 5, 0), blade: (0.15f, 0.95f, 0.1f), off: 0, cape: 8, glow: 1, eye: 1, pulse: 1, trail: 1)),
            (Stage.Through, 2, P(1, 1, drop: 2, twist: 20, hand: (8, 4, 2), blade: (0.2f, 0.7f, 0.7f), off: 0, cape: 5, glow: 0.8f, eye: 0.6f, pulse: 0.5f)),
            (Stage.Held, 4, P(1, drop: 1.5f, twist: 10, hand: (8, 1, -1), blade: (0.5f, 0.3f, 0.7f), off: 0, cape: 2, glow: 0.4f)),
            (Stage.Recover, 6, Rest));

        // The hero's flash: sunk to the knee, the chest turned right away, the sword low behind his back, the mist drawn
        // in; the stroke, and the stillness after it with the sword out the far side.
        static readonly Pose FlashSet = P(4, drop: 8.5f, twist: 78, right: (-10, 5, 0), left: (9, -4, 0), hand: (-9, 1, -9), blade: (-0.95f, -0.15f, -0.1f), cape: 3, bow: 1.5f, glow: 1, eye: 0.7f, grit: 1, shake: 0.35f, pulse: 0.6f);
        static readonly (Pose[] Frames, Stage[] Stages) FlashBlow = Expand(FlashSet,
            (Stage.Swing, 1, P(6, drop: 7.5f, twist: 40, right: (-10, 5, 0), left: (10, -4, 0), hand: (2, 11, -4), blade: (0.1f, 1, 0.05f), off: 0.5f, cape: 9, glow: 1, eye: 1, grit: 1, trail: 1)),
            (Stage.Swing, 1, P(9, drop: 7.5f, twist: -15, right: (-10, 5, 0), left: (12, -4, 0), hand: (13, -3, 0), blade: (1, 0, 0.05f), off: 0.5f, cape: 13, glow: 1, eye: 1, grit: 1, trail: 1)),
            (Stage.Strike, 1, P(10, -1, drop: 8, twist: -70, right: (-11, 5, 0), left: (13, -4, 0), hand: (5, -14, 1), blade: (0.1f, -0.98f, 0.15f), off: 0.4f, cape: 15, glow: 1, eye: 1, grit: 1, pulse: 1, trail: 1)),
            (Stage.Held, 2, P(10, -1, drop: 8, twist: -76, right: (-11, 5, 0), left: (13, -4, 0), hand: (1, -14, 2), blade: (-0.35f, -0.9f, 0.25f), off: 0.4f, cape: 13, glow: 1, pulse: 0.5f, trail: 0.5f)),
            (Stage.Held, 8, P(9, -1, drop: 7.6f, twist: -74, right: (-11, 5, 0), left: (13, -4, 0), hand: (1, -14, 1), blade: (-0.35f, -0.9f, 0.2f), off: 0.4f, cape: 2, bow: 1, glow: 0.2f)),
            (Stage.Recover, 9, Rest));

        // The last day of the demon castle: the sword up in both hands, smoke running over it; seven strokes, each out
        // of the last, quicker than the eye, then nothing left.
        static readonly Pose LastUp = P(-3, rise: 2, drop: 1, twist: 0, right: (-6, 5, 0), left: (5, -5, 0), hand: (0, -6, 13), blade: (-0.15f, 0, 1), cape: 6, bow: 1, glow: 1, grit: 1, smoke: 1, shake: 0.5f, pulse: 0.7f);

        static (Pose[] Frames, Stage[] Stages) LastStrokes()
        {
            Pose Black(float lean, float side, float drop, float twist, bool step, (float, float, float) hand, (float, float, float) blade, float trail) => P(lean, side, drop: drop, twist: twist,
                right: step ? (9, 4, 0) : (-9, 5, 0), left: step ? (-9, -5, 0) : (10, -4, 0), hand: hand, blade: blade, cape: 10, glow: 1, grit: 1, smoke: 1, shake: trail > 0.9f ? 1 : 0, trail: trail);
            // Each stroke: where the blade passes ahead, where it ends.
            var strokes = new (Pose Mid, Pose End)[]
            {
                (Black(6, 0, 5, 0, false, (12, -5, 2), (1, 0, 0.1f), 1), Black(8, -1, 6, -56, false, (6, -13, -9), (0.2f, -0.85f, -0.5f), 1)),
                (Black(7, 0, 5, 0, true, (13, -4, 0), (1, 0, 0), 1), Black(7, 1, 5, 58, true, (6, 11, 4), (0.3f, 0.85f, 0.45f), 1)),
                (Black(7, 0, 5, 0, false, (12, -3, 2), (1, 0.1f, 0), 1), Black(7, -1, 6, -60, false, (3, -14, -4), (-0.1f, -1, -0.05f), 1)),
                (Black(5, 0, 4, 0, true, (11, -6, -4), (0.95f, 0, -0.3f), 1), Black(2, 0, 2, 10, true, (4, -5, 13), (0.2f, 0, 1), 1)),
                (Black(7, 0, 5, -5, false, (12, -6, 3), (1, 0, 0.1f), 1), Black(10, 0, 8, -10, false, (9, -6, -10), (0.85f, 0, -0.45f), 1)),
                (Black(8, 0, 6, 10, true, (12, 0, -2), (1, 0.2f, 0), 1), Black(8, 1, 6, 66, true, (1, 13, 3), (-0.2f, 0.95f, 0.2f), 1)),
                (Black(8, 0, 6, 0, false, (13, -4, 4), (1, 0, 0.2f), 1), Black(12, 0, 9, -20, false, (9, -8, -10), (0.8f, -0.25f, -0.5f), 1)),
            };
            var stages = new List<(Stage, int, Pose)>();
            foreach (var (mid, end) in strokes)
            {
                stages.Add((Stage.Swing, 2, mid));
                stages.Add((Stage.Swing, 1, Lerp(mid, end, 0.6f)));
                stages.Add((Stage.Strike, 1, end));
                var set = end;
                set.Trail = 0.25f;
                set.Shake = 0;
                set.Cape = 5;
                if (stages.Count < strokes.Length * 4 - 1) stages.Add((Stage.Pause, 2, set));
            }
            // The smoke tears; he sways, and catches himself on the sword.
            stages.Add((Stage.Held, 3, P(11, drop: 8.5f, twist: -18, right: (-9, 5, 0), left: (10, -4, 0), hand: (9, -7, -10), blade: (0.6f, -0.2f, -0.75f), cape: 2, bow: 2, grit: 1, smoke: 0.4f)));
            stages.Add((Stage.Slow, 6, SpentPose));
            return Expand(LastUp, stages.ToArray());
        }

        // The sword stood on one spot of the floor (ahead, to his right), whatever he does over it.
        static Pose Planted(Pose p, float ahead, float right)
        {
            p.Spin = 0;
            var way = new V3(ahead, right, 0) - RigOf(p).Hand;
            way *= 1 / System.Math.Max(0.01f, way.Length);
            (p.BladeF, p.BladeR, p.BladeU) = (way.F, way.R, way.U);
            return p;
        }

        // Where the sword stands while he leans on it, and where it is stuck in when he is bent double over it.
        const float SpentAhead = 15, SpentRight = 0, BrokenAhead = 27, BrokenRight = 1;
        static readonly Pose SpentPose = Planted(P(5, drop: 4, twist: -4, right: (-7, 6, 0), left: (6, -6, 0), hand: (9, -5.5f, -5), cape: 0, bow: 3, eye: -1), SpentAhead, SpentRight);

        // (After the pose it ends in: fields are set from the top down.)
        static readonly (Pose[] Frames, Stage[] Stages) LastBlow = LastStrokes();

        static readonly Pose BrokenPose = Planted(P(10, drop: 6.5f, twist: -8, right: (-7, 6.5f, 0), left: (6, -6.5f, 0), hand: (10, -5, -8), cape: -1.5f, bow: 5, eye: -1), BrokenAhead, BrokenRight);

        static readonly (Pose[] Frames, Stage[] Stages) Flinch = Expand(Rest,
            (Stage.Strike, 1, P(-4, 1, drop: 2.5f, twist: 24, right: (-7, 5, 0), hand: (4, 0, -8), blade: (0.6f, 0.4f, 0.65f), off: 0.3f, cape: -2, bow: -1, eye: -1, grit: 1, shake: 1)),
            (Stage.Through, 2, P(-3, 1, drop: 2.5f, twist: 16, right: (-7, 5, 0), hand: (5, -2, -9), blade: (0.7f, 0.2f, 0.6f), off: 0.6f, cape: 0, grit: 1)),
            (Stage.Recover, 3, Rest));

        // ---- Before the fight and the way in; the end. ----

        static readonly Pose Waiting = P(1, drop: 0, twist: 0, right: (-1, 4, 0), left: (1, -4, 0), hand: (7, -6, -8), blade: (0, 0, -1), cape: 0.5f, bow: 2.5f, eye: -1);
        static readonly (Pose[] Frames, Stage[] Stages) Entrance = Expand(Waiting,
            (Stage.Long, 5, P(1, drop: 0, twist: 0, right: (-1, 4, 0), left: (1, -4, 0), hand: (7, -6, -8), blade: (0, 0, -1), cape: 0.8f, bow: 2.5f, eye: -1)),
            // He looks up.
            (Stage.Slow, 5, P(0, drop: 0, twist: 0, right: (-1, 4, 0), left: (1, -4, 0), hand: (7, -6, -8), blade: (0, 0, -1), cape: 1.5f, bow: 0)),
            // The sword out of the ground.
            (Stage.Slow, 3, P(-1, rise: 1, drop: 0, twist: 8, right: (-3, 4, 0), left: (3, -4, 0), hand: (7, -3, 4), blade: (0.05f, 0, -1), off: 0, cape: 3)),
            (Stage.Strike, 1, P(-1, rise: 1, drop: 0, twist: 14, right: (-3, 4, 0), left: (3, -4, 0), hand: (8, 1, 6), blade: (0.8f, 0.2f, -0.6f), off: 0, cape: 4, glow: 0.8f, trail: 1).Wrist(1, 0.6f)),
            // Turned over once and up: the first light on it.
            (Stage.Slow, 2, P(-2, rise: 1, drop: 0, twist: 16, right: (-4, 4, 0), left: (4, -4, 0), hand: (5, 3, 8), blade: (0.6f, 0.25f, 0.8f), off: 0, cape: 5, glow: 1, trail: 1).Wrist(1, 1)),
            (Stage.Slow, 2, P(-2, rise: 1.5f, drop: 0, twist: 14, right: (-4, 4, 0), left: (4, -4, 0), hand: (2, 0, 13), blade: (0.12f, 0, 1), off: 0, cape: 5, glow: 1, pulse: 0.3f, trail: 0.4f).Wrist(0.5f, 0.4f)),
            (Stage.Held, 5, P(-2, rise: 1.5f, drop: 0, twist: 14, right: (-4, 4, 0), left: (4, -4, 0), hand: (2, 0, 13), blade: (0.12f, 0, 1), off: 0, cape: 3, glow: 1)),
            // His eyes go to whoever came and the front foot after them, before the sword does.
            (Stage.Slow, 2, P(-1, rise: 1, drop: 0.6f, twist: 8, right: (-4.5f, 4, 0), left: (6, -4.5f, 3), hand: (2, 0, 13), blade: (0.2f, 0, 1), off: 0, cape: 3.5f, glow: 1).Wrist(0.5f, 0.2f)),
            (Stage.Slow, 2, P(0.5f, drop: 2, twist: 2, right: (-5, 4, 0), left: (7, -4.5f, 0), hand: (3.5f, 0, 11.5f), blade: (0.35f, 0, 0.95f), off: 0, cape: 4, glow: 1).Wrist(0.7f, 0.3f)),
            // Down past his chest: the knees take it, and the cape comes down after them.
            (Stage.Recover, 2, P(2.5f, drop: 4.2f, twist: -8, right: (-5, 4, 0), left: (7, -4.5f, 0), hand: (9, -2, 4), blade: (0.85f, -0.05f, 0.5f), off: 0, cape: 8, glow: 0.9f, trail: 0.6f).Wrist(0.8f, 0.5f)),
            // Levelled at whoever came: raise your sword.
            (Stage.Recover, 2, P(3, drop: 2.6f, twist: -20, right: (-5, 4, 0), left: (6, -4, 0), hand: (13, -3, 1), blade: (1, 0, 0.08f), off: 0, cape: 6, glow: 0.8f, trail: 0.8f)),
            (Stage.Long, 5, P(3, drop: 2, twist: -20, right: (-5, 4, 0), left: (6, -4, 0), hand: (13, -3, 1), blade: (1, 0, 0.08f), off: 0, cape: 2, glow: 0.3f)),
            (Stage.Recover, 6, Rest));

        // The frames of the entrance: he has looked up, the sword comes free, it is at its highest, he turns to whoever came,
        // it is levelled.
        public static int EnterLook => 9;
        public static int EnterDraw => System.Array.IndexOf(Entrance.Stages, Stage.Strike);
        public static int EnterRaised => EnterDraw + 5;
        public static int EnterTurns => EnterRaised + 10;
        public static int EnterLevel => EnterTurns + 8;

        // He does not fall: the sword is planted, one knee goes down, the shoulders after it with the fist slipping down the
        // grip; the sword tips out of his hand, and only then does he look up and hold the scabbard out.
        const float YieldAhead = 13, YieldRight = 2;
        static readonly Pose YieldKnee = Planted(P(4, drop: 8.5f, twist: 2, right: (7, 5, 0), left: (-9, -4.5f, 1), knee: 1, hand: (8, -3, -4), off: 0.3f, cape: 2.5f, bow: 2, eye: -1), YieldAhead, YieldRight);
        static readonly Pose YieldSunk = Planted(P(6.5f, drop: 9.3f, twist: 8, right: (7, 5, 0), left: (-9, -4.5f, 1), knee: 1, hand: (7, -2.5f, -6), off: 0, cape: -1, bow: 4, eye: -1).Knelt(1, 0), YieldAhead, YieldRight);
        static readonly Pose YieldDropped = YieldSunk.Knelt(1, 1);
        static readonly Pose YieldUp = Planted(P(3, drop: 8.7f, twist: 2, right: (7, 5, 0), left: (-9, -4.5f, 1), knee: 1, hand: (7, -2.5f, -6), off: 0, cape: 0, bow: -0.5f).Knelt(1, 1), YieldAhead, YieldRight);
        static readonly Pose YieldLent = Planted(P(6, drop: 8.7f, twist: 14, right: (7, 5, 0), left: (-9, -4.5f, 1), knee: 1, hand: (7, -2.5f, -6), off: 0, cape: 0.4f, bow: 0, lend: 1).Knelt(1, 1), YieldAhead, YieldRight);
        static readonly (Pose[] Frames, Stage[] Stages) End = Expand(Rest,
            (Stage.Strike, 1, P(-6, 1, drop: 3, twist: 30, right: (-9, 5, 0), hand: (3, 2, -6), blade: (0.5f, 0.6f, 0.4f), off: 0, cape: -3, bow: -2, eye: -1, grit: 1, shake: 1)),
            // The sword planted, still on his feet; down on a knee behind it; and lower yet.
            (Stage.Slow, 4, Planted(P(1, drop: 3.5f, twist: 10, right: (-4, 5, 0), left: (-3, -4.5f, 0), hand: (9, -3, -4), off: 0.3f, cape: 0, bow: 1, grit: 1), YieldAhead, YieldRight)),
            (Stage.Slow, 4, YieldKnee),
            (Stage.Slow, 3, YieldSunk),
            (Stage.Long, 2, YieldSunk),
            // It tips over, out of his hand.
            (Stage.Slow, 4, YieldDropped),
            (Stage.Long, 2, YieldDropped),
            // He looks up. "...됐어. 너라면 돼."
            (Stage.Slow, 5, YieldUp),
            (Stage.Long, 4, YieldUp),
            // The scabbard held out.
            (Stage.Slow, 6, YieldLent),
            (Stage.Long, 8, Breathed(YieldLent)));

        static Pose Breathed(Pose p)
        {
            (p.Cape, p.Bow) = (p.Cape + 0.2f, p.Bow + 1);
            return p;
        }

        // The frames of the end: the knee down, the sword on the floor, looking up, the scabbard out.
        public static int YieldKneeling => 1 + 4 + 3;
        public static int YieldDrops => YieldKneeling + 1 + 3 + 2 + 3;
        public static int YieldLooks => YieldDrops + 1 + 2 + 4;
        public static int YieldLends => YieldLooks + 1 + 4 + 5;

        // How long until his knee is down (seconds).
        public static float YieldKneels()
        {
            float sum = 0;
            for (int f = 0; f <= YieldKneeling; f++) sum += FrameSeconds(KylePose.Yield, f);
            return sum;
        }

        const int RoarRise = 8;
        static readonly Pose RoarTop = P(2, rise: 0.5f, drop: 3, twist: 20, right: (-6, 6, 0), left: (6, -5, 0), hand: (3, 7, -4), blade: (0.5f, 0.75f, 0.2f), off: 0, cape: 9, bow: -1, glow: 1, eye: 0.8f, grit: 1, shake: 0.6f, pulse: 0.6f);

        static (Pose[] Frames, Stage[] Stages)? BlowOf(KylePose pose) => pose switch
        {
            KylePose.Thrust => ThrustBlow,
            KylePose.Cut => CutBlow,
            KylePose.CutBack => CutBackBlow,
            KylePose.NotoCut => NotoBlow,
            KylePose.ReadCut => ReadBlow,
            KylePose.GeneralCall => GeneralBlow,
            KylePose.SamuraiCut => SamuraiBlow,
            KylePose.KnightSmash => KnightBlow,
            KylePose.TitanPlant => TitanBlow,
            KylePose.VoidRewind => VoidBlow,
            KylePose.FlashCut => FlashBlow,
            KylePose.LastCuts => LastBlow,
            KylePose.Hurt => Flinch,
            KylePose.Enter => Entrance,
            KylePose.Yield => End,
            _ => null,
        };

        static Stage[] StagesOf(KylePose pose) => BlowOf(pose)?.Stages;

        // How many frames a pose has. A wind-up's frames are spread over its warning's time by whoever plays it; a
        // blow's (and Hurt, Enter, Yield) each have their own time (FrameSeconds); Idle, Walk, Asleep, Spent and Broken loop.
        public static int FramesOf(KylePose pose) => pose switch
        {
            KylePose.Idle => BreathFrames * 2,
            KylePose.Walk => WalkFrames * 3,
            KylePose.Sidle => 10,
            KylePose.Step => StepFrames * 4,
            KylePose.Regrip => HabitFrames,
            KylePose.Jolt => JoltFrames,
            KylePose.Reel => ReelFrames,
            KylePose.Rally => RallyFrames,
            KylePose.Halt => HaltFrames,
            KylePose.Roll => RollFrames,
            KylePose.Asleep => 8,
            KylePose.Spent => 8,
            KylePose.Broken => 8,
            KylePose.Roar => RoarRise + 4,
            KylePose.NotoStance => 20,
            KylePose.FlashGather => 26,
            KylePose.LastRaise => 30,
            KylePose.KnightRaise => 18,
            KylePose.TitanRaise => 18,
            KylePose.VoidTurn => 16,
            _ => BlowOf(pose)?.Frames.Length ?? 14,
        };

        public static int RoarFrom => RoarRise;

        // How long a blow's frame is shown (seconds); 0 for a pose without its own time.
        public static float FrameSeconds(KylePose pose, int frame)
        {
            var stages = StagesOf(pose);
            return stages == null ? 0 : StageSeconds(stages[System.Math.Max(0, System.Math.Min(stages.Length - 1, frame))]);
        }

        // How long a blow takes from its first frame to its last (seconds); 0 for a pose without its own time.
        public static float Seconds(KylePose pose)
        {
            var stages = StagesOf(pose);
            float sum = 0;
            if (stages != null)
                foreach (var stage in stages) sum += StageSeconds(stage);
            return sum;
        }

        // The frame a share of the way (0 to 1) through a pose: by frame count for a wind-up and a loop, by the frames'
        // own times for a blow.
        public static int FrameAt(KylePose pose, float progress)
        {
            int count = FramesOf(pose);
            progress = Clamp01(progress);
            var stages = StagesOf(pose);
            if (stages == null) return System.Math.Min(count - 1, (int)(progress * count));
            float at = progress * Seconds(pose);
            for (int f = 0; f < stages.Length; f++)
            {
                at -= StageSeconds(stages[f]);
                if (at < 0) return f;
            }
            return stages.Length - 1;
        }

        public static bool Swinging(KylePose pose, int frame)
        {
            var stages = StagesOf(pose);
            return stages != null && frame >= 0 && frame < stages.Length && (stages[frame] == Stage.Swing || stages[frame] == Stage.Strike);
        }

        // The frame a blow lands on (-1 for a pose that is no blow).
        public static int StrikeFrame(KylePose pose) => System.Array.IndexOf(StagesOf(pose) ?? new Stage[0], Stage.Strike);

        // The wind-up that comes before each blow.
        public static KylePose WindUpOf(KylePose blow) => blow switch
        {
            KylePose.Thrust => KylePose.ThrustAim,
            KylePose.CutBack => KylePose.CutBackAim,
            KylePose.NotoCut => KylePose.NotoStance,
            KylePose.ReadCut => KylePose.ReadGaze,
            KylePose.GeneralCall => KylePose.GeneralRaise,
            KylePose.SamuraiCut => KylePose.SamuraiDraw,
            KylePose.KnightSmash => KylePose.KnightRaise,
            KylePose.TitanPlant => KylePose.TitanRaise,
            KylePose.VoidRewind => KylePose.VoidTurn,
            KylePose.FlashCut => KylePose.FlashGather,
            KylePose.LastCuts => KylePose.LastRaise,
            _ => KylePose.CutAim,
        };

        // The wind-up and the blow of an attack of the sheet; false for an id it does not know.
        public static bool PosesOf(string attack, out KylePose windUp, out KylePose blow)
        {
            blow = attack switch
            {
                "thrust" or "shade_thrust" => KylePose.Thrust,
                "cuts" or "shade_cut" => KylePose.Cut,
                "noto" or "noto_answer" => KylePose.NotoCut,
                "read" => KylePose.ReadCut,
                "echo_general" => KylePose.GeneralCall,
                "echo_samurai" => KylePose.SamuraiCut,
                "echo_knight" => KylePose.KnightSmash,
                "echo_titan" => KylePose.TitanPlant,
                "echo_void" => KylePose.VoidRewind,
                "flash" => KylePose.FlashCut,
                "last_day" => KylePose.LastCuts,
                _ => KylePose.Idle,
            };
            windUp = WindUpOf(blow);
            return blow != KylePose.Idle;
        }

        public static KyleTint TintOf(KylePose pose) => pose switch
        {
            KylePose.GeneralRaise or KylePose.GeneralCall => KyleTint.General,
            KylePose.SamuraiDraw or KylePose.SamuraiCut => KyleTint.Samurai,
            KylePose.KnightRaise or KylePose.KnightSmash => KyleTint.Knight,
            KylePose.TitanRaise or KylePose.TitanPlant => KyleTint.Titan,
            KylePose.VoidTurn or KylePose.VoidRewind => KyleTint.Void,
            KylePose.LastRaise or KylePose.LastCuts => KyleTint.Black,
            _ => KyleTint.Dawn,
        };

        // The light on the sword: the brightest, the plain and the deep.
        public static Rgba Bright(KyleTint tint) => tint switch
        {
            KyleTint.General => new Rgba(255, 224, 150),
            KyleTint.Samurai => new Rgba(255, 226, 238),
            KyleTint.Knight => new Rgba(176, 184, 200),
            KyleTint.Titan => new Rgba(255, 240, 160),
            KyleTint.Void => new Rgba(230, 200, 255),
            KyleTint.Black => new Rgba(236, 88, 78),
            _ => new Rgba(250, 252, 255),
        };

        public static Rgba Plain(KyleTint tint) => tint switch
        {
            KyleTint.General => new Rgba(240, 74, 34),
            KyleTint.Samurai => new Rgba(250, 142, 184),
            KyleTint.Knight => new Rgba(74, 78, 94),
            KyleTint.Titan => new Rgba(255, 140, 30),
            KyleTint.Void => new Rgba(152, 84, 232),
            KyleTint.Black => new Rgba(66, 24, 48),
            _ => new Rgba(156, 190, 240),
        };

        public static Rgba Deep(KyleTint tint) => tint switch
        {
            KyleTint.General => new Rgba(132, 20, 16),
            KyleTint.Samurai => new Rgba(160, 58, 108),
            KyleTint.Knight => new Rgba(26, 27, 36),
            KyleTint.Titan => new Rgba(166, 60, 10),
            KyleTint.Void => new Rgba(66, 28, 120),
            KyleTint.Black => new Rgba(14, 6, 16),
            _ => new Rgba(58, 84, 148),
        };

        static Pose PoseOf(KylePose pose, int frame)
        {
            int count = FramesOf(pose);
            int f = ((frame % count) + count) % count;
            float t = count > 1 ? f / (float)(count - 1) : 0;
            float cycle = f / (float)count * 2 * (float)System.Math.PI;
            float s = (float)System.Math.Sin(cycle), c = (float)System.Math.Cos(cycle);
            switch (pose)
            {
                case KylePose.Idle:
                {
                    // The second breath of the two is on the other foot.
                    var waits = Waits(f % BreathFrames);
                    if (f >= BreathFrames)
                    {
                        waits.Side = -waits.Side * 0.8f;
                        waits.Twist = -24 - waits.Twist;
                    }
                    return waits;
                }
                case KylePose.Walk: return Walking(f % WalkFrames / (float)WalkFrames, f / WalkFrames / 2f);
                case KylePose.Sidle: return Sidling(f / (float)count);
                case KylePose.Step: return Stepping(f);
                case KylePose.Regrip: return Regrips(f);
                case KylePose.Jolt: return Jolted(f);
                case KylePose.Reel: return Reeling(f);
                case KylePose.Rally: return Rallying(f);
                case KylePose.Halt: return Halting(f);
                case KylePose.Roll: return Rolling(f);
                case KylePose.Asleep:
                    return P(1, drop: 0.2f + 0.2f * s, twist: 0, right: (-1, 4, 0), left: (1, -4, 0), hand: (7, -6, -8), blade: (0, 0, -1), cape: 0.8f + 0.7f * c, bow: 2.5f, eye: -1);
                case KylePose.Spent:
                {
                    var spent = SpentPose;
                    spent.Drop += 0.9f * s;
                    spent.Bow += 0.6f * s;
                    spent.Lean += 0.5f * s;
                    spent.Side = 0.9f * c;
                    spent.Cape = 0.4f * c;
                    spent.Elbow = 0.8f;
                    return Planted(spent, SpentAhead, SpentRight);
                }
                case KylePose.Broken:
                {
                    var broken = BrokenPose;
                    broken.Drop += 0.6f * s;
                    broken.Bow += 0.9f * s;
                    broken.Lean += 0.7f * s;
                    broken.Side = 0.7f * c;
                    return Planted(broken, BrokenAhead, BrokenRight);
                }
                case KylePose.Roar:
                    if (f < RoarRise)
                        return Keys(f / (float)RoarRise, (0, Rest), (0.5f, P(5, drop: 5, twist: -16, hand: (6, -6, -11), blade: (0.8f, 0, 0.3f), bow: 2.5f, cape: 0, eye: -1, grit: 1)), (1, RoarTop));
                {
                    var roar = RoarTop;
                    roar.Cape += 2.5f * s;
                    roar.Drop += 0.4f * c;
                    return roar;
                }
                case KylePose.ThrustAim:
                    return Strung(Keys(t, (0, Rest), (0.75f, ThrustAimed), (1, ThrustAimed)), t, f);
                case KylePose.CutAim:
                    return Strung(Keys(t, (0, Rest), (0.75f, CutWound), (1, CutWound)), t, f);
                case KylePose.CutBackAim:
                    // Straight out of the first cut's end.
                    return Strung(Keys(t, (0, CutOpen), (0.6f, CutBackWound), (1, CutBackWound)), t, f);
                case KylePose.NotoStance:
                {
                    // The sword lowered, slid home, and then nothing moves but the cape.
                    var set = NotoSet;
                    set.Cape += 0.8f * (float)System.Math.Sin(f * 0.8f);
                    var near = NotoSet;
                    near.Sheath = 0;
                    near.HandF = 7;
                    near.HandU = -9;
                    near.BladeF = -0.75f;
                    near.BladeR = -0.2f;
                    near.BladeU = -0.45f;
                    near.Drop = 4;
                    near.Eye = 0;
                    return Sheathes(t, near, set);
                }
                case KylePose.ReadGaze:
                    return Strung(Keys(t, (0, Rest), (0.2f, ReadSet), (0.55f, ReadStill), (0.88f, ReadLifted), (1, ReadLifted)), t - 0.1f, f);
                case KylePose.GeneralRaise:
                    return Strung(Keys(t, (0, Rest), (0.4f, P(0, drop: 0.5f, twist: 6, hand: (7, -1, 2), blade: (0.5f, 0, 0.85f), off: 0, cape: 2, glow: 0.6f)), (0.7f, GeneralUp), (1, GeneralUp)), t, f);
                case KylePose.SamuraiDraw:
                {
                    var near = SamuraiSet;
                    near.Sheath = 0;
                    near.HandF = 6;
                    near.HandU = -9;
                    near.BladeF = -0.75f;
                    near.BladeR = -0.2f;
                    near.BladeU = -0.45f;
                    near.Drop = 5;
                    near.Glow = 0.4f;
                    return Sheathes(t, near, SamuraiSet);
                }
                case KylePose.KnightRaise:
                    return Strung(Keys(t, (0, Rest), (0.35f, P(2, drop: 3, twist: 20, hand: (5, 0, -8), blade: (0.5f, 0.4f, -0.3f), glow: 0.6f, grit: 1)), (0.8f, KnightUp), (1, KnightUp)), t, f);
                case KylePose.TitanRaise:
                    return Strung(Keys(t, (0, Rest), (0.4f, P(1, drop: 2, twist: 0, right: (-3, 5.5f, 0), left: (3, -5.5f, 0), hand: (8, -5, -1), blade: (0.6f, 0, -0.75f), glow: 0.6f, grit: 1)), (0.8f, TitanUp), (1, TitanUp)), t, f);
                case KylePose.VoidTurn:
                {
                    var up = VoidUp;
                    up.Pulse = 0.2f + 0.5f * t;
                    return Keys(t, (0, Rest), (0.4f, P(0, drop: 1, twist: -10, hand: (8, -5, -4), blade: (0.4f, 0, 0.9f), off: 0.3f, cape: 2, glow: 0.6f, eye: 0.3f)), (1, up));
                }
                case KylePose.FlashGather:
                {
                    // Sunk down slowly, then held while the light gathers: the shake and the halo grow.
                    var set = FlashSet;
                    set.Shake = t > 0.6f ? 0.4f : 0;
                    set.Pulse = 0.15f + 0.75f * t * (0.7f + 0.3f * (f & 1));
                    set.Cape = 2 + 5 * t;
                    return Keys(t, (0, Rest), (0.15f, P(-1, drop: 2, twist: 20, hand: (3, 3, -7), blade: (0.3f, 0.6f, 0.4f), glow: 0.4f)),
                        (0.4f, P(4, drop: 7.5f, twist: 74, right: (-9, 5, 0), left: (8, -4, 0), hand: (-8, 2, -9), blade: (-0.95f, -0.1f, -0.1f), cape: 2, bow: 1.5f, glow: 0.8f, eye: 0.3f, grit: 1)), (1, set));
                }
                case KylePose.LastRaise:
                {
                    var up = LastUp;
                    up.Shake = t > 0.5f ? 0.5f : 0;
                    up.Pulse = 0.2f + 0.7f * t * (0.6f + 0.4f * (f & 1));
                    up.Cape = 5 + 1.5f * (float)System.Math.Sin(f * 0.9f);
                    return Keys(t, (0, Rest), (0.25f, P(3, drop: 3, twist: 0, right: (-5, 5, 0), left: (5, -5, 0), hand: (7, -6, -9), blade: (0.5f, 0, 0.85f), bow: 3, eye: -1, grit: 1, smoke: 0.4f, glow: 0.4f)),
                        (0.5f, LastUp), (1, up));
                }
                default:
                {
                    var blow = BlowOf(pose);
                    return blow == null ? Rest : blow.Value.Frames[f];
                }
            }
        }

        // The sword lowered past his hip, its point found the scabbard's mouth, and slid home as he sinks.
        static Pose Sheathes(float t, in Pose near, in Pose home)
        {
            if (t < 0.28f) return Keys(t / 0.28f, (0, Rest), (1, near));
            var p = Lerp(near, home, Eased(Clamp01((t - 0.28f) / 0.16f)));
            p.Sheath = 1;
            (p.BladeF, p.BladeR, p.BladeU) = (home.BladeF, home.BladeR, home.BladeU);
            return p;
        }

        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        static int Round(float v) => (int)System.Math.Floor(v + 0.5f);
    }
}
