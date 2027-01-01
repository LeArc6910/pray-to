using System.Collections.Generic;

namespace Game.Client
{
    // What the old demon king is doing, which picks his frame (Docs/EndgameBosses.md 2.5, Docs/EndgameBossConcepts.md
    // E6). Every attack is a slow, wide sign of the hands (the pose named first), then what comes of it (second).
    enum DemonKingPose
    {
        Idle,
        Glide,
        // Struck, he comes apart a little in black smoke and gathers again.
        Hurt,
        Roar,
        // Before the fight: the shadow of a child sitting on the throne. A loop.
        Asleep,
        // The entrance: the child's shadow stands up, grows into the king, and the crown takes fire.
        Enter,
        // The end: the crown's fires go out, he kneels, and comes apart into threads of black light.
        Fall,
        // The morning light on him after the third dawn: an arm over his eyes (the opening); a loop.
        Dazzled,
        FireAim,
        Fire,
        GestureAim,
        Gesture,
        SpearAim,
        Spear,
        SpiralAim,
        Spiral,
        ShadeAim,
        Shade,
        CrownRaise,
        CrownCall,
        LouAim,
        LouBreak,
        StepsAim,
        Steps,
        DawnRaise,
        DawnCall,
        // Down on his knees after a finisher of his was got through.
        Broken,
        // At rest now and then: he turns up a palm, looks at the fire in it, and shuts his hand on it.
        Tic,
        // The end of a glide: he is still at once, the cloak comes on past him and settles.
        Halt,
        // Before a glide: a palm turned to the floor sends his shadow ahead, and he sinks back to follow it.
        Beckon,
        // Stunned: the strength goes out of him, his hands hang and the crown leans; round and round so, and up again.
        Stunned,
    }

    // The old demon king (EB5, 2026-12-22), after the picture the person picked of the local image models'
    // (Docs/ArtSources.md): great ringed horns either side of a spiked crown, a high collar, broad plated shoulders, a
    // black cloak that lies along the floor behind him, black fire with a red heart in both hands. The face under it is
    // the story's: Lou grown up, long silver hair and cold gold eyes. He has no feet to see and never steps. The body is
    // a small skeleton in the round (ahead, to his right, up; pixels) looked at from five sides, as Kyle's is
    // (HeroKyleArt): the gown and the trunk are rings, the cloak and the hair cloths, only the face a picture for each
    // side. Faces right; WorldView flips it for the left.
    static partial class OldDemonKingArt
    {
        public const int Width = 144;
        public const int Height = 124;
        // Rows under him; WorldView stands the picture on this row (Pivot).
        public const int Floor = 22;
        // How tall he stands, crown and all, for the name and marks over him.
        public const int BodyHeight = 66;

        const int GroundRow = Height - Floor - 1;
        const float HipHigh = 24, ShoulderHigh = 17, ShoulderWide = 7.5f;
        const float UpperArm = 9.5f, LowerArm = 9.5f;

        // ---- A pose. The body: leant ahead and to his right (pixels at the shoulders), risen off the floor, sunk
        // (kneeling), the chest turned (degrees, above 0 to his right); each hand from its own shoulder (ahead, out from
        // the body, up); the cloak and the gown streamed back, the cloak spread wide; the head bowed (pixels) and turned
        // (views, above 0 toward the eye); the fire in each hand and on the horns (0 to 1.6); the eyes (above 0 blazing,
        // below 0 shut); the crown's fires; a shake, a halo; black smoke about him; how much of him has come apart (0 to
        // 1); how small he has become (1 full size) and how far Lou shows through him (0 to 1); how much he is only a
        // shadow (0 to 1); how far each wrist is bent (above 0 the palm turned up, below 0 let hang).
        // The weight of him: the head tipped ahead and to his right (degrees, crown and horns and all); the hair and the
        // ends of the cloak and the gown streamed further than the rest of the cloth; all three swung to his right; the
        // hem pressed out over the floor (0 to 1); the right shoulder let down; both lifted; and how much wider than his
        // own the shoulders are. ----
        struct Pose
        {
            public float Lean, Side, Rise, Drop, Twist, RF, RO, RU, LF, LO, LU, Stream, Spread, Bow, Turn, FireR, FireL, Crown, Eye, Shake, Pulse, Smoke, Gone, Size, Lou, Dark, WristR, WristL;
            public float Nod, Tilt, Tress, Train, Swing, Hem, Slump, Shrug, Broad;
        }

        static Pose P(float lean = 0, float side = 0, float rise = 0, float drop = 0, float twist = 0, (float F, float O, float U)? right = null, (float F, float O, float U)? left = null,
            float stream = 0, float spread = 0, float bow = 0, float turn = 0, float fireR = 0.8f, float fireL = 0.8f, float crown = 0.7f, float eye = 0, float shake = 0, float pulse = 0,
            float smoke = 0, float gone = 0, float size = 1, float lou = 0, float dark = 0, float wristR = 0, float wristL = 0,
            float nod = 0, float tilt = 0, float tress = 0, float train = 0, float swing = 0, float hem = 0, float slump = 0, float shrug = 0, float broad = 0)
        {
            var r = right ?? (6f, 6.5f, -11f);
            var l = left ?? (6f, 6.5f, -11f);
            return new Pose
            {
                Lean = lean, Side = side, Rise = rise, Drop = drop, Twist = twist, RF = r.F, RO = r.O, RU = r.U, LF = l.F, LO = l.O, LU = l.U, Stream = stream, Spread = spread, Bow = bow,
                Turn = turn, FireR = fireR, FireL = fireL, Crown = crown, Eye = eye, Shake = shake, Pulse = pulse, Smoke = smoke, Gone = gone, Size = size, Lou = lou, Dark = dark, WristR = wristR, WristL = wristL,
                Nod = nod, Tilt = tilt, Tress = tress, Train = train, Swing = swing, Hem = hem, Slump = slump, Shrug = shrug, Broad = broad,
            };
        }

        // Between two breaths: a finger's breadth over the floor.
        static readonly Pose Rest = P(rise: 1);

        static Pose Lerp(Pose a, Pose b, float u)
        {
            float L(float x, float y) => x + (y - x) * u;
            return new Pose
            {
                Lean = L(a.Lean, b.Lean), Side = L(a.Side, b.Side), Rise = L(a.Rise, b.Rise), Drop = L(a.Drop, b.Drop), Twist = L(a.Twist, b.Twist), RF = L(a.RF, b.RF), RO = L(a.RO, b.RO),
                RU = L(a.RU, b.RU), LF = L(a.LF, b.LF), LO = L(a.LO, b.LO), LU = L(a.LU, b.LU), Stream = L(a.Stream, b.Stream), Spread = L(a.Spread, b.Spread), Bow = L(a.Bow, b.Bow),
                Turn = L(a.Turn, b.Turn), FireR = L(a.FireR, b.FireR), FireL = L(a.FireL, b.FireL), Crown = L(a.Crown, b.Crown), Eye = L(a.Eye, b.Eye), Shake = L(a.Shake, b.Shake),
                Pulse = L(a.Pulse, b.Pulse), Smoke = L(a.Smoke, b.Smoke), Gone = L(a.Gone, b.Gone), Size = L(a.Size, b.Size), Lou = L(a.Lou, b.Lou), Dark = L(a.Dark, b.Dark),
                WristR = L(a.WristR, b.WristR), WristL = L(a.WristL, b.WristL),
                Nod = L(a.Nod, b.Nod), Tilt = L(a.Tilt, b.Tilt), Tress = L(a.Tress, b.Tress), Train = L(a.Train, b.Train), Swing = L(a.Swing, b.Swing),
                Hem = L(a.Hem, b.Hem), Slump = L(a.Slump, b.Slump), Shrug = L(a.Shrug, b.Shrug), Broad = L(a.Broad, b.Broad),
            };
        }

        // What follows a sign comes in stages, each frame shown for its stage's time: the swing, the strike, the follow
        // through, held (the opening to hit back), back to rest; and the slow parts of the entrance and the end.
        enum Stage : byte
        {
            Swing,
            Strike,
            Through,
            Held,
            Recover,
            Slow,
            Long,
        }

        static float StageSeconds(Stage stage) => stage switch
        {
            Stage.Swing => 0.04f,
            Stage.Strike => 0.1f,
            Stage.Through => 0.075f,
            Stage.Held => 0.12f,
            Stage.Recover => 0.065f,
            Stage.Slow => 0.085f,
            _ => 0.14f,
        };

        static (Pose[] Frames, Stage[] Stages) Expand(Pose from, params (Stage Stage, int Frames, Pose To)[] stages)
        {
            var frames = new List<Pose>();
            var kinds = new List<Stage>();
            var last = from;
            for (int k = 0; k < stages.Length; k++)
            {
                var (stage, count, to) = stages[k];
                // The swing is not there yet when it is over: that is the strike's own frame.
                bool lands = stage == Stage.Swing && k + 1 < stages.Length && stages[k + 1].Stage == Stage.Strike && to.Equals(stages[k + 1].To);
                for (int i = 1; i <= count; i++)
                {
                    float u = i / (lands ? count + 1f : count);
                    frames.Add(stage switch
                    {
                        // The body, then the hands, then the cloak; carried on past the mark; back to rest and a little over.
                        Stage.Swing => Parts(last, to, (float)System.Math.Pow(u, 1.3), u * u, (float)System.Math.Pow(u, 2.3)),
                        Stage.Strike => to,
                        Stage.Through => Beyond(Lerp(last, to, Smooth(u)), from, last, 0.2f * (1 - u)),
                        Stage.Recover => Parts(last, to, Settle(u), Settle(u * 1.1f - 0.1f), Smooth(u)),
                        _ => Lerp(last, to, Smooth(u)),
                    });
                    kinds.Add(stage);
                }
                last = to;
            }
            return (frames.ToArray(), kinds.ToArray());
        }

        // ---- The signs' last poses, and what comes of them. ----

        // Black fire: the right hand held out, closed round a spark; opened flat, and the ground at the target burns.
        static readonly Pose FireClosed = P(-1, twist: 16, right: (4, 5, 3), left: (2, 6, -13), spread: 0.2f, fireR: 1.3f, fireL: 0.2f, crown: 1, eye: 0.4f, wristR: 62);
        static readonly Pose FireOpen = P(4, twist: -17, right: (17, 0, 0), left: (0, 7, -12), stream: 5, spread: 0.5f, fireR: 1.6f, fireL: 0, crown: 1.2f, eye: 1, wristR: 40);
        static readonly (Pose[] Frames, Stage[] Stages) FireBlow = Expand(FireClosed,
            (Stage.Swing, 3, FireOpen), (Stage.Strike, 1, FireOpen),
            (Stage.Through, 2, P(4, twist: -18, right: (17, 0, -2), left: (0, 7, -12), stream: 2, spread: 0.4f, fireR: 0.8f, fireL: 0, crown: 0.9f, eye: 0.6f)),
            (Stage.Held, 3, P(3, twist: -15, wristR: -30, right: (16, 1, -4), left: (1, 7, -12), spread: 0.2f, fireR: 0.4f, fireL: 0)), (Stage.Recover, 6, Rest));

        // The king's gesture: the right arm wound back across him, wide as a wall; thrown out from left to right, and
        // back the other way for the second.
        static readonly Pose GestureWound = P(-2, 2, twist: 40, right: (-7, 14, 4), left: (8, 3, -6), stream: -2, spread: 0.6f, fireR: 1.4f, fireL: 0.3f, crown: 1, eye: 0.5f, wristR: -55);
        static readonly Pose GestureThrown = P(4, -1.5f, twist: -38, right: (12, -8, 0), left: (-3, 9, -10), stream: 7, spread: 1, fireR: 1.6f, fireL: 0, crown: 1.2f, eye: 1, wristR: 60);
        static readonly (Pose[] Frames, Stage[] Stages) GestureBlow = Expand(GestureWound,
            (Stage.Swing, 1, P(1, twist: 18, wristR: -60, right: (8, 14, 3), left: (4, 6, -8), stream: 2, spread: 0.8f, fireR: 1.6f, fireL: 0, crown: 1.2f, eye: 1)),
            (Stage.Swing, 2, P(4, twist: -14, wristR: -20, right: (17, 3, 1), left: (0, 8, -10), stream: 5, spread: 1, fireR: 1.6f, fireL: 0, crown: 1.2f, eye: 1)),
            (Stage.Strike, 1, GestureThrown),
            (Stage.Through, 2, P(4, -1.5f, twist: -41, wristR: 40, right: (9, -10, -2), left: (-4, 9, -10), stream: 4, spread: 0.8f, fireR: 0.8f, fireL: 0, crown: 1, eye: 0.6f)),
            (Stage.Held, 3, P(3, -1.5f, twist: -36, wristR: -25, right: (8, -9, -5), left: (-3, 9, -10), stream: 1, spread: 0.4f, fireR: 0.3f, fireL: 0)),
            (Stage.Recover, 6, Rest));

        // The king's spear: both hands low over his own shadow, drawing; flung up, and the spear is out of the ground.
        static readonly Pose SpearDrawn = P(6, drop: 3, right: (9, 3, -16), left: (9, 3, -16), spread: 0.2f, bow: 3, fireR: 0.5f, fireL: 0.5f, crown: 1, eye: 0.4f, smoke: 0.3f, wristR: -50, wristL: -50);
        static readonly Pose SpearFlung = P(-2, rise: 3, right: (9, 5, 13), left: (9, 5, 13), stream: 3, spread: 1, bow: -1, fireR: 1.4f, fireL: 1.4f, crown: 1.3f, eye: 1, smoke: 0.3f, wristR: 45, wristL: 45);
        static readonly (Pose[] Frames, Stage[] Stages) SpearBlow = Expand(SpearDrawn,
            (Stage.Swing, 3, SpearFlung), (Stage.Strike, 1, SpearFlung),
            (Stage.Through, 2, P(0, rise: 2, right: (10, 7, 11), left: (10, 7, 11), stream: 1, spread: 0.8f, fireR: 0.9f, fireL: 0.9f, crown: 1, eye: 0.5f)),
            (Stage.Held, 3, P(1, right: (9, 8, 3), left: (9, 8, 3), spread: 0.3f, fireR: 0.4f, fireL: 0.4f)), (Stage.Recover, 6, Rest));

        // Spiral of fire: both arms folded in over the embers, sunk; opened wide, and the ring of embers goes round and out.
        static readonly Pose SpiralFolded = P(2, drop: 3, twist: 20, right: (9, -4, -5), left: (9, -4, -5), bow: 2, fireR: 1.2f, fireL: 1.2f, crown: 1, eye: 0.3f, pulse: 0.4f, wristR: 40, wristL: 40);
        static readonly Pose SpiralWide = P(-1, rise: 3, twist: -20, right: (3, 18, 1), left: (3, 18, 1), spread: 1.3f, bow: -1, fireR: 1.6f, fireL: 1.6f, crown: 1.3f, eye: 1, pulse: 0.8f, wristR: 50, wristL: 50);
        static readonly (Pose[] Frames, Stage[] Stages) SpiralBlow = Expand(SpiralFolded,
            (Stage.Swing, 3, SpiralWide), (Stage.Strike, 1, SpiralWide),
            (Stage.Through, 3, P(0, rise: 3, twist: 24, right: (3, 18, -1), left: (3, 18, -1), spread: 1.2f, fireR: 0.8f, fireL: 0.8f, crown: 1, eye: 0.6f, pulse: 0.3f)),
            (Stage.Held, 3, P(0, rise: 1, right: (4, 14, -6), left: (4, 14, -6), spread: 0.6f, fireR: 0.4f, fireL: 0.4f)), (Stage.Recover, 6, Rest));

        // My own shadow: the left hand let down, palm to the floor, and slowly lifted; whoever it is meant for sees their
        // shadow lift with it.
        static readonly Pose ShadeLow = P(5, -1, drop: 4, twist: 16, right: (-2, 7, -12), left: (12, 2, -15), bow: 3, fireR: 0.2f, fireL: 1, eye: 0.2f, smoke: 0.4f, wristL: -45);
        static readonly Pose ShadeLifting = P(1, twist: 28, right: (-3, 8, -10), left: (13, 3, -2), spread: 0.4f, bow: 1, fireR: 0.2f, fireL: 1.2f, crown: 1, eye: 0.6f, smoke: 0.7f, wristL: -20);
        static readonly Pose ShadeUp = P(-2, rise: 2, twist: 36, right: (-4, 9, -9), left: (12, 4, 11), stream: 1, spread: 0.8f, bow: -1, fireR: 0, fireL: 1.6f, crown: 1.2f, eye: 1, smoke: 1, wristL: 60);
        static readonly (Pose[] Frames, Stage[] Stages) ShadeBlow = Expand(ShadeLifting,
            (Stage.Swing, 3, ShadeUp), (Stage.Strike, 1, ShadeUp), (Stage.Through, 3, P(-1, rise: 1, twist: 34, right: (-3, 8, -10), left: (12, 5, 9), spread: 0.6f, fireR: 0, fireL: 0.8f, crown: 1, eye: 0.5f, smoke: 0.5f)),
            (Stage.Held, 3, P(0, twist: 24, right: (0, 7, -11), left: (11, 6, 2), spread: 0.3f, fireR: 0.2f, fireL: 0.3f, smoke: 0.2f)), (Stage.Recover, 6, Rest));

        // The mirror crown (the finisher): the hand lifted over his own crown, held while the crowns choose; closed and
        // brought down.
        static readonly Pose CrownHigh = P(-3, rise: 4, twist: 14, right: (3, 2, 17), left: (5, 9, -9), stream: 1, spread: 1, bow: -2, fireR: 1.6f, fireL: 0.5f, crown: 1.6f, eye: 1, wristR: 40);
        static readonly Pose CrownDown = P(7, drop: 2, twist: -30, right: (15, -1, -6), left: (-4, 9, -9), stream: 7, spread: 1.3f, bow: 2, fireR: 1.2f, fireL: 0, crown: 1.6f, eye: 1, pulse: 0.6f, wristR: -55);
        static readonly (Pose[] Frames, Stage[] Stages) CrownBlow = Expand(CrownHigh,
            (Stage.Swing, 3, CrownDown), (Stage.Strike, 1, CrownDown), (Stage.Through, 2, P(7, drop: 2, twist: -32, right: (14, -1, -8), left: (-4, 9, -9), stream: 3, spread: 1, bow: 2, fireR: 0.5f, fireL: 0, crown: 1.2f, eye: 0.6f)),
            (Stage.Held, 3, P(5, drop: 1.5f, twist: -26, right: (13, 0, -10), left: (-3, 8, -10), stream: 0, spread: 0.5f, bow: 2, fireR: 0.2f, fireL: 0)), (Stage.Recover, 6, Rest));

        // Lou's face: he folds in on himself and shrinks, and a sleeping child shows through; whoever strikes her now
        // only makes him stronger. Then he throws himself open again.
        static readonly Pose LouFolded = P(4, drop: 7, right: (9, -6, -7), left: (9, -6, -7), bow: 5, fireR: 0, fireL: 0, crown: 0, eye: -1, size: 0.6f, lou: 1, smoke: 0.2f);
        static readonly Pose LouThrown = P(-2, rise: 3, right: (4, 15, 8), left: (4, 15, 8), spread: 1.6f, bow: -2, fireR: 1.6f, fireL: 1.6f, crown: 1.6f, eye: 1, pulse: 1, smoke: 0.6f);
        static readonly (Pose[] Frames, Stage[] Stages) LouBlow = Expand(LouFolded,
            (Stage.Swing, 4, LouThrown), (Stage.Strike, 1, LouThrown), (Stage.Through, 3, P(-1, rise: 2, right: (5, 14, 5), left: (5, 14, 5), spread: 1.2f, fireR: 0.8f, fireL: 0.8f, crown: 1, eye: 0.6f, smoke: 0.3f)),
            (Stage.Held, 3, P(0, right: (5, 11, -4), left: (5, 11, -4), spread: 0.5f, fireR: 0.4f, fireL: 0.4f)), (Stage.Recover, 6, Rest));

        // The steps just gone: a hand drawn slowly back along the floor, as if winding a thread; let go.
        static readonly Pose StepsReach = P(5, 1, twist: -24, right: (16, 1, -9), left: (-2, 7, -11), bow: 2, fireR: 0.9f, fireL: 0.1f, crown: 0.8f, eye: 0.3f, smoke: 0.4f, wristR: -40);
        static readonly Pose StepsWound = P(-3, 1, twist: 32, right: (-6, 11, -5), left: (6, 5, -8), stream: -3, spread: 0.6f, fireR: 1.4f, fireL: 0.2f, crown: 1.2f, eye: 0.8f, smoke: 0.8f, wristR: 40);
        static readonly Pose StepsLoosed = P(4, -1, twist: -22, right: (16, -2, -3), left: (-3, 8, -10), stream: 6, spread: 0.9f, bow: 1, fireR: 1.6f, fireL: 0, crown: 1.2f, eye: 1, smoke: 0.6f, wristR: 50);
        static readonly (Pose[] Frames, Stage[] Stages) StepsBlow = Expand(StepsWound,
            (Stage.Swing, 3, StepsLoosed), (Stage.Strike, 1, StepsLoosed), (Stage.Through, 3, P(4, -1, twist: -30, right: (16, -2, -6), left: (-3, 8, -10), stream: 2, spread: 0.6f, bow: 1, fireR: 0.7f, fireL: 0, eye: 0.5f, smoke: 0.3f)),
            (Stage.Held, 3, P(3, twist: -22, right: (14, 0, -9), left: (-1, 7, -11), spread: 0.2f, fireR: 0.3f, fireL: 0)), (Stage.Recover, 6, Rest));

        // When the dawn comes (the last finisher): both arms lifted from his sides to the full, the cloak filling half the
        // sky; let fall for each wave of the dark.
        static readonly Pose DawnHigh = P(-3, rise: 7, right: (3, 12, 13), left: (3, 12, 13), spread: 2.2f, bow: -2, fireR: 1.6f, fireL: 1.6f, crown: 1.6f, eye: 1, pulse: 0.8f, smoke: 0.6f, wristR: 45, wristL: 45);
        static readonly Pose DawnLow = P(5, rise: 2, right: (13, 9, -5), left: (13, 9, -5), stream: 6, spread: 1.8f, bow: 1, fireR: 1.6f, fireL: 1.6f, crown: 1.6f, eye: 1, pulse: 1, smoke: 0.8f, wristR: -45, wristL: -45);
        static readonly (Pose[] Frames, Stage[] Stages) DawnBlow = Expand(DawnHigh,
            (Stage.Swing, 3, DawnLow), (Stage.Strike, 1, DawnLow), (Stage.Through, 3, P(4, rise: 2, right: (12, 11, -7), left: (12, 11, -7), stream: 3, spread: 1.6f, fireR: 1, fireL: 1, crown: 1.3f, eye: 0.8f, smoke: 0.5f)),
            (Stage.Held, 2, P(3, rise: 2, right: (11, 11, -7), left: (11, 11, -7), stream: 1, spread: 1.3f, fireR: 0.7f, fireL: 0.7f, crown: 1, eye: 0.5f, smoke: 0.3f)), (Stage.Recover, 5, Rest));

        // The light on his eyes: an arm across them, turned from it, the fires blown low.
        static readonly Pose DazzledPose = P(-5, 2, drop: 5, twist: -26, right: (8, -8, 6), left: (10, 10, -2), stream: -3, spread: 0.2f, bow: 2, fireR: 0, fireL: 0.15f, crown: 0.15f, eye: -1, smoke: 0.4f);

        // A blow felt: the near shoulder driven back and the chin up, the great horns thrown back with it; then the hair
        // after them, the shoulder round again, and the hands, drawn in low, back up to where he keeps them. His feet stay.
        static readonly (Pose[] Frames, Stage[] Stages) Flinch = (new[]
        {
            P(-1.6f, rise: 1.2f, twist: 11, right: (3.6f, 6.5f, -11.6f), left: (6, 7, -11), bow: -0.6f, fireR: 0.35f, fireL: 0.4f, crown: 0.5f, eye: -0.4f, nod: -9, tress: 1, smoke: 0.1f),
            P(-2.6f, rise: 0.8f, twist: 18, right: (2.4f, 6, -12.6f), left: (5.6f, 6.8f, -12), stream: -0.6f, bow: -1, fireR: 0.15f, fireL: 0.25f, crown: 0.4f, eye: -0.6f, nod: -18, tress: -1.5f, slump: 1, smoke: 0.1f),
            P(-2.4f, rise: 0.7f, twist: 17, right: (2.6f, 5.6f, -13), left: (5.2f, 6.5f, -12.6f), stream: -1.2f, bow: -0.9f, fireR: 0.12f, fireL: 0.2f, crown: 0.4f, eye: -0.5f, nod: -16, tress: 2.5f, slump: 1.2f),
            P(-1.6f, rise: 0.7f, twist: 11, right: (3.4f, 5.6f, -13.2f), left: (5.2f, 6.2f, -13), stream: -0.9f, bow: -0.4f, fireR: 0.2f, fireL: 0.28f, crown: 0.5f, nod: -9, tress: 3.6f, slump: 0.8f),
            P(-0.8f, rise: 0.8f, twist: 5, right: (4.4f, 6, -13), left: (5.4f, 6.3f, -12.8f), stream: -0.4f, bow: 0.3f, fireR: 0.32f, fireL: 0.4f, crown: 0.56f, nod: -1, tress: 2.4f, slump: 0.4f),
            P(-0.3f, rise: 0.9f, twist: 1, right: (5.2f, 6.3f, -12.4f), left: (5.7f, 6.4f, -12.2f), bow: 0.6f, fireR: 0.48f, fireL: 0.54f, crown: 0.62f, nod: 3, tress: 0.6f),
            P(0, rise: 1, right: (5.7f, 6.4f, -11.7f), left: (5.9f, 6.5f, -11.6f), bow: 0.4f, fireR: 0.64f, fireL: 0.66f, crown: 0.66f, nod: 2, tress: -0.8f),
            P(0, rise: 1, right: (5.9f, 6.5f, -11.2f), left: (6, 6.5f, -11.2f), bow: 0.1f, fireR: 0.74f, fireL: 0.74f, crown: 0.68f, nod: 0.6f, tress: -0.3f),
        }, new[] { Stage.Swing, Stage.Swing, Stage.Swing, Stage.Swing, Stage.Swing, Stage.Swing, Stage.Swing, Stage.Swing });

        // The entrance. The child's shadow (a separate picture, under half size) is up off the throne by a third; then the
        // shoulders go out to a king's before the rest of him has grown, the cloak unfolds after them, and as the colour
        // comes into him from the feet he takes his own weight: down once, the hem pressed out over the floor. The eyes
        // open and stay lit, the crown takes fire, and the hands open.
        static readonly Pose Shadowed = P(2, drop: 5, right: (7, -2, -13), left: (7, -2, -13), bow: 4, fireR: 0, fireL: 0, crown: 0, eye: -1, size: 0.34f, dark: 1, smoke: 0.5f);
        static readonly (Pose[] Frames, Stage[] Stages) Entrance = Expand(Shadowed,
            (Stage.Long, 8, P(1, drop: 2, right: (7, 0, -14), left: (7, 0, -14), spread: -0.2f, bow: 3, fireR: 0, fireL: 0, crown: 0, eye: -1, size: 0.4f, dark: 1, smoke: 0.8f)),
            (Stage.Slow, 7, P(0, drop: 1, right: (5, 2, -14), left: (5, 2, -14), spread: -0.45f, bow: 4, fireR: 0, fireL: 0, crown: 0, eye: -1, size: 0.72f, dark: 1, smoke: 1, shrug: 1.5f, broad: 0.55f)),
            (Stage.Slow, 9, P(-1, rise: 3, right: (4, 4, -14), left: (4, 4, -14), spread: 0.35f, bow: 2, fireR: 0, fireL: 0, crown: 0, eye: -1, dark: 1, smoke: 1, shrug: 1, broad: 0.12f)),
            (Stage.Slow, 3, P(1, drop: 3, right: (5, 5, -13), left: (5, 5, -13), spread: 1, bow: 3.4f, fireR: 0, fireL: 0, crown: 0, eye: -1, dark: 0.62f, smoke: 0.6f, hem: 0.75f, shrug: -2.2f, nod: 7)),
            (Stage.Slow, 5, P(0, right: (4, 4, -14), left: (4, 4, -14), spread: 0.4f, bow: 2, fireR: 0, fireL: 0, crown: 0, eye: 0.6f, smoke: 0.3f, hem: 0.3f)),
            (Stage.Long, 3, P(0, right: (4, 4, -14), left: (4, 4, -14), bow: 0, fireR: 0, fireL: 0, crown: 0.2f, eye: 0.7f, hem: 0.1f)),
            (Stage.Slow, 5, P(-2, rise: 2, right: (5, 12, 2), left: (5, 12, 2), spread: 1.4f, bow: -2, fireR: 1.4f, fireL: 1.4f, crown: 1.6f, eye: 1, pulse: 0.8f)),
            (Stage.Held, 5, P(-2, rise: 2, right: (5, 12, 1), left: (5, 12, 1), spread: 1.2f, bow: -2, fireR: 1.4f, fireL: 1.4f, crown: 1.4f, eye: 1, pulse: 0.4f)),
            (Stage.Slow, 8, Rest));

        // The end: struck back off his line, the hands thrown up from his sides; down on his knees, a little too far, and
        // held there. (Kept in this file: what End is made of has to be there before it.)
        static readonly Pose Falling = P(-3.5f, rise: 0.5f, twist: -12, right: (4, 8.5f, -8.5f), left: (4, 8.5f, -8.5f), stream: -2, spread: 0.4f, bow: -1, fireR: 0.6f, fireL: 0.6f, crown: 0.6f, eye: 0.4f, smoke: 0.4f);
        static readonly Pose Pressed = P(6, drop: 14.6f, right: (7.5f, 3, -14), left: (6.5f, 0, -13), stream: 1.5f, spread: 0.3f, bow: 7, fireR: 0, fireL: 0, crown: 0, eye: -1, smoke: 0.3f);
        static readonly Pose KneltPose = P(5, drop: 13, right: (7, 3, -14), left: (6, 0, -13), spread: 0.2f, bow: 6, fireR: 0, fireL: 0, crown: 0, eye: -1, smoke: 0.2f);
        // He does not kneel here as a finisher broken puts him down (Broken): one shoulder goes, that hand finds the floor
        // and he folds over it, his crown over past his shoulder; the cloth and the hair come down after him.
        static readonly Pose EndDown = P(10.5f, 3.2f, drop: 15.5f, twist: 16, right: (9, 4, -14), left: (1, 5, -15), stream: -1.5f, spread: 0.5f, bow: 7.5f, fireR: 0, fireL: 0, crown: 0, eye: -1, smoke: 0.3f,
            wristR: -20, wristL: -40, nod: 46, tilt: 14, tress: -2, train: 2, hem: 0.65f, slump: 6);
        static readonly Pose EndSpilt = P(11, 3.4f, drop: 16, twist: 17, right: (9, 4.5f, -14), left: (0, 5, -15), stream: -1.5f, spread: 0.75f, bow: 8, fireR: 0, fireL: 0, crown: 0, eye: -1, smoke: 0.2f,
            wristR: -20, wristL: -45, nod: 56, tilt: 16, tress: -5, train: 6, hem: 1, slump: 6.5f);
        static readonly (Pose[] Frames, Stage[] Stages) End = Expand(Falling,
            (Stage.Slow, 6, P(-1, 1, drop: 3, twist: 4, right: (5, 6, -12), left: (4, 6.5f, -11), bow: 1, fireR: 0, fireL: 0.1f, crown: 0.3f, eye: -0.2f, smoke: 0.4f, wristR: -40, nod: 8, tilt: 12, tress: 1, slump: 4.5f)),
            (Stage.Slow, 7, P(7.5f, 2.6f, drop: 11.5f, twist: 13, right: (9, 4, -14.5f), left: (3, 5.5f, -14), stream: 1, spread: 0.3f, bow: 5, fireR: 0, fireL: 0, crown: 0, eye: -1, smoke: 0.4f, wristR: -10, wristL: -40, nod: 26, tilt: 14, tress: 2, slump: 5.5f)),
            (Stage.Slow, 5, EndDown), (Stage.Slow, 5, EndSpilt),
            (Stage.Long, 6, P(10.6f, 3.3f, drop: 15.6f, twist: 16, right: (9, 4.5f, -14), left: (0, 5, -15), stream: -1.5f, spread: 0.65f, bow: 8, fireR: 0, fireL: 0, crown: 0, eye: -1, smoke: 0.2f,
                wristR: -20, wristL: -45, nod: 52, tilt: 15, tress: -4, train: 5, hem: 0.85f, slump: 6)),
            (Stage.Slow, 20, P(11, 3.4f, drop: 16, twist: 17, right: (9, 4.5f, -14), left: (0, 5, -15), stream: -1.5f, spread: 0.65f, bow: 8, fireR: 0, fireL: 0, crown: 0, eye: -1, smoke: 0.3f,
                wristR: -20, wristL: -45, nod: 56, tilt: 16, tress: -4, train: 5, hem: 0.85f, slump: 6, gone: 1)));

        static readonly Pose RoarTop = P(-3, rise: 3, right: (4, 15, 4), left: (4, 15, 4), stream: 2, spread: 1.4f, bow: -2.5f, fireR: 1.6f, fireL: 1.6f, crown: 1.6f, eye: 1, shake: 0.5f, pulse: 0.7f);
        const int RoarRise = 15;

        static (Pose[] Frames, Stage[] Stages)? BlowOf(DemonKingPose pose) => pose switch
        {
            DemonKingPose.Fire => FireBlow,
            DemonKingPose.Gesture => GestureBlow,
            DemonKingPose.Spear => SpearBlow,
            DemonKingPose.Spiral => SpiralBlow,
            DemonKingPose.Shade => ShadeBlow,
            DemonKingPose.CrownCall => CrownBlow,
            DemonKingPose.LouBreak => LouBlow,
            DemonKingPose.Steps => StepsBlow,
            DemonKingPose.DawnCall => DawnBlow,
            DemonKingPose.Hurt => Flinch,
            DemonKingPose.Enter => Entrance,
            DemonKingPose.Fall => End,
            _ => null,
        };

        // Broken: how many of its frames are the fall, and how long each of those is; the rest go round at half that.
        public const int BrokenFall = 9;
        public const float BrokenSeconds = 0.08f;

        static Stage[] StagesOf(DemonKingPose pose) => BlowOf(pose)?.Stages;

        // How many frames a pose has. A sign's frames are spread over its warning's time by whoever plays it; what comes
        // of it (and Hurt, Enter, Fall) each have their own time (FrameSeconds); Idle, Glide, Asleep and Dazzled loop.
        public static int FramesOf(DemonKingPose pose) => pose switch
        {
            DemonKingPose.Idle => IdleFrames,
            DemonKingPose.Tic => TicFrames,
            DemonKingPose.Halt => Halting.Length,
            DemonKingPose.Beckon => BeckonFrames,
            DemonKingPose.Glide => 10,
            DemonKingPose.Asleep => 10,
            DemonKingPose.Dazzled => 10,
            DemonKingPose.Stunned => StunFall + StunLoop + StunRise,
            DemonKingPose.Broken => BrokenFall + 10,
            DemonKingPose.Roar => RoarRise + 4,
            DemonKingPose.CrownRaise => 26,
            DemonKingPose.LouAim => 30,
            DemonKingPose.DawnRaise => 26,
            DemonKingPose.ShadeAim => 20,
            DemonKingPose.StepsAim => 22,
            _ => BlowOf(pose)?.Frames.Length ?? 16,
        };

        public static int RoarFrom => RoarRise;

        // Whether a frame is of the fast part of a blow.
        public static bool Swinging(DemonKingPose pose, int frame)
        {
            var stages = StagesOf(pose);
            return stages != null && frame < stages.Length && (stages[frame] == Stage.Swing || stages[frame] == Stage.Strike || stages[frame] == Stage.Through);
        }

        // How long a frame is shown (seconds); 0 for a pose without its own time.
        public static float FrameSeconds(DemonKingPose pose, int frame)
        {
            var stages = StagesOf(pose);
            return stages == null ? 0 : StageSeconds(stages[System.Math.Max(0, System.Math.Min(stages.Length - 1, frame))]);
        }

        public static float Seconds(DemonKingPose pose)
        {
            var stages = StagesOf(pose);
            float sum = 0;
            if (stages != null)
                foreach (var stage in stages) sum += StageSeconds(stage);
            return sum;
        }

        // The frame a share of the way (0 to 1) through a pose: by frame count for a sign and a loop, by the frames' own
        // times for the rest.
        public static int FrameAt(DemonKingPose pose, float progress)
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

        // The frame a blow lands on (-1 for a pose that is no blow).
        public static int StrikeFrame(DemonKingPose pose) => System.Array.IndexOf(StagesOf(pose) ?? new Stage[0], Stage.Strike);

        // The sign that comes before each blow.
        public static DemonKingPose WindUpOf(DemonKingPose blow) => blow switch
        {
            DemonKingPose.Gesture => DemonKingPose.GestureAim,
            DemonKingPose.Spear => DemonKingPose.SpearAim,
            DemonKingPose.Spiral => DemonKingPose.SpiralAim,
            DemonKingPose.Shade => DemonKingPose.ShadeAim,
            DemonKingPose.CrownCall => DemonKingPose.CrownRaise,
            DemonKingPose.LouBreak => DemonKingPose.LouAim,
            DemonKingPose.Steps => DemonKingPose.StepsAim,
            DemonKingPose.DawnCall => DemonKingPose.DawnRaise,
            _ => DemonKingPose.FireAim,
        };

        // The sign and the blow of an attack of the sheet; false for an id it does not know.
        public static bool PosesOf(string attack, out DemonKingPose windUp, out DemonKingPose blow)
        {
            blow = attack switch
            {
                "black_fire" => DemonKingPose.Fire,
                "gesture" => DemonKingPose.Gesture,
                "echo_tide" => DemonKingPose.Gesture,
                "spear" => DemonKingPose.Spear,
                "spiral" => DemonKingPose.Spiral,
                "my_shade" => DemonKingPose.Shade,
                "mirror_crown" => DemonKingPose.CrownCall,
                "lou_face" => DemonKingPose.LouBreak,
                "past_steps" => DemonKingPose.Steps,
                "dawn" => DemonKingPose.DawnCall,
                _ => DemonKingPose.Idle,
            };
            windUp = WindUpOf(blow);
            return blow != DemonKingPose.Idle;
        }

        static Pose PoseOf(DemonKingPose pose, int frame)
        {
            int count = FramesOf(pose);
            int f = ((frame % count) + count) % count;
            float t = count > 1 ? f / (float)(count - 1) : 0;
            float cycle = f / (float)count * 2 * (float)System.Math.PI;
            float s = (float)System.Math.Sin(cycle), c = (float)System.Math.Cos(cycle);
            switch (pose)
            {
                case DemonKingPose.Idle:
                    return Breathing(f);
                case DemonKingPose.Tic:
                    return Tic(f);
                case DemonKingPose.Halt:
                    return Halting[f];
                case DemonKingPose.Beckon:
                    return Stepped((f + 1) / (float)count, (0, Rest), (0.84f, Beckoning), (1, Beckoning));
                case DemonKingPose.Glide:
                {
                    // Leant into it, the cloak and the gown drawn out behind: one shoulder leads and then the other, and
                    // as his weight comes onto it the crown sinks a little after the chest; the hair runs out last.
                    float dip = (float)System.Math.Sin(cycle * 2 - 0.9f), late = (float)System.Math.Sin(cycle * 2 - 1.9f);
                    return P(4.4f + 0.6f * dip, rise: 2.2f - 1.3f * dip, twist: 9 * s, right: (3 + 1.4f * s, 7.5f, -11 - 0.6f * dip), left: (3 - 1.4f * s, 7.5f, -11 - 0.6f * dip), stream: 9 + 1.2f * c, spread: 0.3f, bow: 0.8f + 0.8f * late,
                        fireR: 0.9f, fireL: 0.9f, crown: 0.9f, nod: 5 + 5 * late, tress: 1.5f - 1.5f * late, train: 1.5f + 1.2f * (float)System.Math.Sin(cycle - 1.4f), slump: 1.1f * s);
                }
                case DemonKingPose.Asleep:
                {
                    var set = Shadowed;
                    set.Smoke = 0.3f + 0.1f * s;
                    return set;
                }
                case DemonKingPose.Dazzled:
                {
                    var set = DazzledPose;
                    set.Drop += 0.9f * s;
                    set.Lean += 0.6f * c;
                    set.Bow += 0.5f * s;
                    set.Stream += 0.8f * c;
                    return set;
                }
                case DemonKingPose.Stunned:
                    return Dazed(f);
                case DemonKingPose.Broken:
                {
                    if (f < BrokenFall)
                        return Stepped((f + 1) / (float)BrokenFall, (0, Falling), (0.42f, P(-2, drop: 6, twist: 8, right: (7, 9, -6), left: (8, 8, -6), stream: -2, spread: 0.6f, bow: -1, fireR: 0, fireL: 0, crown: 0.4f, eye: -0.4f, smoke: 1)), (0.8f, Pressed), (1, KneltPose));
                    var knelt = KneltPose;
                    knelt.Drop += 0.8f * s;
                    knelt.Bow += 0.7f * s;
                    knelt.Smoke = 0.3f + 0.1f * c;
                    return knelt;
                }
                case DemonKingPose.Roar:
                    if (f < RoarRise)
                        return Stepped((f + 1) / (float)RoarRise, (0, Rest), (0.55f, P(5, drop: 5, right: (8, -3, -8), left: (8, -3, -8), bow: 4, fireR: 0.4f, fireL: 0.4f, crown: 0.4f, eye: -1)), (1, RoarTop));
                {
                    var roar = RoarTop;
                    roar.Stream += 2 * s;
                    roar.Rise += 0.6f * c;
                    return roar;
                }
                case DemonKingPose.FireAim:
                    return Wind(pose, f, (0, Rest), (0.8f, FireClosed));
                case DemonKingPose.GestureAim:
                    return Wind(pose, f, (0, Rest), (0.8f, GestureWound));
                case DemonKingPose.SpearAim:
                    return Wind(pose, f, (0, Rest), (0.8f, SpearDrawn));
                case DemonKingPose.SpiralAim:
                    return Wind(pose, f, (0, Rest), (0.8f, SpiralFolded));
                case DemonKingPose.ShadeAim:
                    return Wind(pose, f, (0, Rest), (0.32f, ShadeLow), (0.4f, ShadeLow), (0.82f, ShadeLifting));
                case DemonKingPose.CrownRaise:
                {
                    var up = Wind(pose, f, (0, Rest), (0.2f, P(2, drop: 2, right: (9, 0, -8), left: (6, 6, -11), bow: 3, fireR: 1, crown: 0.6f, eye: -0.5f)), (0.7f, CrownHigh));
                    up.Shake = t > 0.78f ? 0.4f : 0;
                    up.Pulse = (0.15f + 0.7f * t) * (0.85f + 0.15f * (f & 1));
                    return up;
                }
                case DemonKingPose.LouAim:
                    return Wind(pose, f, (0, Rest), (0.22f, P(3, drop: 4, right: (8, -4, -7), left: (8, -4, -7), bow: 4, fireR: 0.2f, fireL: 0.2f, crown: 0.2f, eye: -1, size: 0.85f, lou: 0.3f, smoke: 0.4f)), (0.5f, LouFolded));
                case DemonKingPose.StepsAim:
                    return Wind(pose, f, (0, Rest), (0.28f, StepsReach), (0.38f, StepsReach), (0.82f, StepsWound));
                case DemonKingPose.DawnRaise:
                {
                    var up = Wind(pose, f, (0, Rest), (0.15f, P(3, drop: 3, right: (6, 3, -14), left: (6, 3, -14), bow: 4, fireR: 0.4f, fireL: 0.4f, crown: 0.5f, eye: -1)), (0.75f, DawnHigh));
                    up.Shake = t > 0.8f ? 0.5f : 0;
                    up.Pulse = (0.2f + 0.8f * t) * (0.85f + 0.15f * (f & 1));
                    return up;
                }
                default:
                {
                    var blow = BlowOf(pose);
                    return blow == null ? Rest : blow.Value.Frames[f];
                }
            }
        }

        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        static int Round(float v) => (int)System.Math.Floor(v + 0.5f);
    }
}
