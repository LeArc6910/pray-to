using System.Collections.Generic;

namespace Game.Client
{
    // What the plague marshal's body is doing. An aim is wound up over its warning; the blow after it has its own time.
    enum MarshalPose : byte
    {
        Idle,
        Walk,
        Asleep,
        ThrustAim,
        Thrust,
        ChargeAim,
        Charge,
        ChargeEnd,
        CallAim,
        Call,
        BreathAim,
        Breath,
        SwarmAim,
        Scatter,
        Gather,
        BannerAim,
        Banner,
        FloodAim,
        Flood,
        Roar,
        Stun,
        Enter,
        Fall,
        // Thrown back and down on its knees, before Stun goes round.
        Broken,
        // One body again where they have run together: up to the drop that ends it (Gather), or to its feet.
        Build,
        Rise,
        // A rat of its own run over its shoulders, the helm turning after it.
        Tic,
        Flinch,
        // What it sends after a blow: the butt of the spear knocked on the floor; the flood driven on.
        Order,
        Drive,
        // Between two of those, the spear held up over the flood.
        Herd,
    }

    // The plague marshal Morvis (EB4, 2026-12-22), after the picture picked of the image models' (Docs/ArtSources.md):
    // a tall commander's brass plate, a round riveted helm with a long bird's beak, a ragged dark cape with a cowl, a
    // rusted spear taller than it is; what fills the armour is rats, seen at every joint. The body is a small skeleton
    // in the round (ahead, to its right, up; pixels) looked at from five sides, so every blow is the same blow from
    // everywhere (PlagueMarshalArt.Body.cs); its rats, heaps, caps and banner are PlagueMarshalArt.Swarm.cs. Faces
    // right; WorldView flips it for the left.
    static partial class PlagueMarshalArt
    {
        public const int Width = 200;
        public const int Height = 172;
        // Rows under its feet; WorldView stands the picture on this row. The feet are about the middle column.
        public const int Floor = 30;
        // How tall it stands, for the name and marks over it.
        public const int BodyHeight = 78;

        const int GroundRow = Height - Floor - 1;

        // ---- A pose: numbers all, so that one is halfway to the next. The body leant ahead and to its right, risen,
        // sunk at the hips, the chest turned (degrees, above 0 to its right); the feet (ahead, right, up from under
        // it); the spear hand (its left) from its shoulder, the way the spear points, how far down the shaft the other
        // hand holds (Hold, 0 to 1; at 0 that hand is where Free says); the cape streamed back; the head bowed; the
        // beak open; the eyes and the throat alight; how much the rats inside writhe; a shake; the rotten cloth
        // unrolled on the spear; how far it has come apart (0 to 1); the smear the spear leaves; one knee down; the helm
        // turned by itself (degrees); how much of what lies there has run off (0 to 1); the elbows held off its sides; the
        // hem of the cape caught up behind and the heels with it; how far above the spear hand the other one leans on the
        // shaft; the shoulder plates sunk; its right shoulder struck in; the spear out of its hand and going over (0 to 1);
        // the helm rolling (0 to 1); the cape still wound the way it came round (degrees). ----
        enum J : byte
        {
            Lean, Side, Rise, Drop, Twist, RightF, RightR, RightU, LeftF, LeftR, LeftU, HandF, HandR, HandU, BladeF, BladeR, BladeU, Hold, FreeF, FreeR, FreeU,
            Cape, Bow, Jaw, Glow, Writhe, Shake, Flag, Apart, Trail, Knee, Look, Gone, Elbow, Heel, Above, Sag, Fold, Loose, Roll, Wrap, Count,
        }

        sealed class Pose
        {
            public readonly float[] At = new float[(int)J.Count];
            public float this[J j] { get => At[(int)j]; set => At[(int)j] = value; }
        }

        static Pose P(float lean = 2, float side = 0, float rise = 0, float drop = 2, float twist = 6, (float F, float R, float U)? right = null, (float F, float R, float U)? left = null,
            (float F, float R, float U)? hand = null, (float F, float R, float U)? blade = null, float hold = 0, (float F, float R, float U)? free = null, float cape = 1, float bow = 0,
            float jaw = 0, float glow = 0, float writhe = 1, float shake = 0, float flag = 0, float apart = 0, float trail = 0, float knee = 0, float look = 0, float gone = 0,
            float elbow = 0.5f, float heel = 0, float above = 0, float sag = 0, float fold = 0, float loose = 0, float roll = 0)
        {
            var r = right ?? (-3f, 7f, 0f);
            var l = left ?? (3f, -7f, 0f);
            var h = hand ?? (13f, -14f, -9f);
            var b = blade ?? (0.04f, -0.1f, 1f);
            var f = free ?? (1f, 5f, -25f);
            var p = new Pose();
            float[] all = { lean, side, rise, drop, twist, r.F, r.R, r.U, l.F, l.R, l.U, h.F, h.R, h.U, b.F, b.R, b.U, hold, f.F, f.R, f.U, cape, bow, jaw, glow, writhe, shake, flag, apart, trail, knee, look, gone, elbow, heel, above, sag, fold, loose, roll, 0 };
            all.CopyTo(p.At, 0);
            return p;
        }

        static readonly Pose Rest = P();

        static Pose Lerp(Pose a, Pose b, float u)
        {
            var p = new Pose();
            for (int i = 0; i < p.At.Length; i++) p.At[i] = a.At[i] + (b.At[i] - a.At[i]) * u;
            return p;
        }

        static Pose With(Pose pose, params (J At, float More)[] changes)
        {
            var p = Lerp(pose, pose, 0);
            foreach (var (at, more) in changes) p[at] += more;
            return p;
        }

        // A blow's frames come in stages, each frame shown for its stage's time.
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
            Stage.Swing => 0.035f,
            Stage.Strike => 0.1f,
            Stage.Through => 0.07f,
            Stage.Held => 0.13f,
            Stage.Recover => 0.065f,
            Stage.Slow => 0.09f,
            _ => 0.16f,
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
                    frames.Add(stage == Stage.Swing ? Flung(last, to, u) : stage == Stage.Recover ? Settled(last, to, u) : Lerp(last, to, Smooth(u)));
                    kinds.Add(stage);
                }
                last = to;
            }
            return (frames.ToArray(), kinds.ToArray());
        }

        // ---- The wind-ups' last poses, and the blows out of them. ----

        // The long thrust: the spear drawn far back level in both hands; the whole body behind it, the plates sliding.
        static readonly Pose ThrustAimed = P(-6, drop: 6, twist: -42, right: (-13, 8, 0), left: (9, -7, 0), hand: (4, -3, -10), blade: (1, 0, 0.06f), hold: 0.85f, cape: -2, bow: 2, glow: 0.6f, writhe: 1.6f, shake: 0.2f);
        static readonly Pose ThrustOut = P(17, drop: 11, twist: 34, right: (-19, 7, 0), left: (18, -6, 0), hand: (24, 3, -8), blade: (1, 0.02f, -0.02f), hold: 0.6f, cape: 13, bow: -1, glow: 1, writhe: 2.5f, trail: 1);
        static readonly (Pose[] Frames, Stage[] Stages) ThrustBlow = Expand(ThrustAimed,
            (Stage.Swing, 3, P(12, drop: 9, twist: 22, right: (-16, 7, 0), left: (16, -6, 1.5f), hand: (20, 2, -8), blade: (1, 0, 0), hold: 0.7f, cape: 9, glow: 1, writhe: 2.5f, trail: 1)),
            (Stage.Strike, 1, ThrustOut),
            (Stage.Through, 2, With(ThrustOut, (J.Trail, -0.7f), (J.Cape, -5), (J.Lean, 2), (J.HandF, 1), (J.Drop, 1))),
            (Stage.Held, 5, With(ThrustOut, (J.Trail, -1), (J.Cape, -12), (J.Lean, -3), (J.HandF, -3), (J.BladeU, -0.05f), (J.Glow, -0.5f))),
            (Stage.Recover, 15, Rest));

        // The charge: sunk low, the shoulder and the spear out ahead; run as rats run, in a wave.
        static readonly Pose ChargeAimed = P(6, drop: 11, twist: -26, right: (-16, 8, 0), left: (11, -7, 0), hand: (9, -5, -14), blade: (1, 0.04f, -0.05f), hold: 0.8f, cape: 1, bow: 4, glow: 0.7f, writhe: 3, shake: 0.5f);
        static readonly Pose Charging = P(21, drop: 12, twist: -14, hand: (17, -3, -12), blade: (1, 0.03f, 0.02f), hold: 0.7f, cape: 17, bow: 2, jaw: 0.6f, glow: 1, writhe: 4, trail: 0.4f);
        static readonly Pose ChargeHit = With(Charging, (J.RightF, -14), (J.RightR, 1), (J.LeftF, 14), (J.HandF, 5), (J.Trail, 0.6f));
        static readonly (Pose[] Frames, Stage[] Stages) ChargeStop = Expand(ChargeAimed,
            (Stage.Swing, 3, With(ChargeHit, (J.Lean, -5), (J.HandF, -4), (J.LeftU, 2))),
            (Stage.Strike, 1, ChargeHit),
            (Stage.Through, 3, With(ChargeHit, (J.Trail, -1), (J.Cape, -6), (J.Lean, 2), (J.Writhe, 1))),
            // It digs in: the weight goes back over the heels, the cape comes on past it.
            (Stage.Through, 7, P(-5, drop: 9, twist: 10, right: (-10, 8, 0), left: (15, -7, 0), hand: (15, -6, -6), blade: (0.8f, 0, 0.6f), hold: 0.3f, cape: -5, bow: 3, writhe: 5, shake: 0.4f)),
            (Stage.Slow, 5, P(4, drop: 8, twist: 14, right: (-9, 8, 0), left: (13, -7, 0), hand: (14, -7, -8), blade: (0.35f, 0, 0.95f), hold: 0.15f, cape: 1, bow: 5, writhe: 3)),
            (Stage.Recover, 9, Rest));

        // The call: the spear lifted, the beak up to the roof; its butt brought down on the ground.
        static readonly Pose CallAimed = P(-4, rise: 2, drop: 0, twist: -8, hand: (12, -7, 7), blade: (0.02f, -0.05f, 1), free: (6, 12, -8), cape: 3, bow: -4, jaw: 1, glow: 0.6f, writhe: 2, shake: 0.2f);
        static readonly (Pose[] Frames, Stage[] Stages) CallBlow = Expand(CallAimed,
            (Stage.Swing, 2, P(3, drop: 5, hand: (13, -7, -10), free: (8, 13, -6), cape: 7, bow: 1, jaw: 0.6f, glow: 0.8f, writhe: 2, trail: 0.4f)),
            (Stage.Strike, 1, P(6, drop: 8, hand: (13, -7, -14), free: (13, 11, -9), cape: 9, bow: 2, jaw: 1, glow: 1, writhe: 3.5f, shake: 1)),
            (Stage.Through, 2, P(6, drop: 8, hand: (13, -7, -14), free: (17, 9, -6), cape: 4, bow: 1, jaw: 1, glow: 1, writhe: 3)),
            (Stage.Held, 4, P(5, drop: 7, hand: (13, -7, -13), free: (18, 8, -5), cape: 1, jaw: 0.8f, glow: 0.8f, writhe: 2)),
            (Stage.Recover, 9, Rest));

        // The breath: drawn in with the chest swollen and the beak shut; blown out over the ground, doubled up.
        static readonly Pose BreathAimed = P(-8, rise: 1.5f, drop: 2, twist: 0, right: (-9, 8, 0), left: (5, -8, 0), hand: (8, -12, -9), blade: (-0.25f, -0.25f, 1), free: (3, 13, -16), cape: -2, bow: -3, glow: 1, writhe: 2.5f, shake: 0.4f);
        static readonly Pose BreathOut = P(15, drop: 8, twist: 0, right: (-12, 8, 0), left: (12, -8, 0), hand: (2, -15, -12), blade: (-0.35f, -0.3f, 1), free: (-2, 14, -15), cape: 10, bow: 2, jaw: 1.5f, glow: 1, writhe: 3, shake: 0.6f);
        static readonly (Pose[] Frames, Stage[] Stages) BreathBlow = Expand(BreathAimed,
            (Stage.Swing, 3, With(BreathOut, (J.Lean, -4), (J.Jaw, -0.4f))),
            (Stage.Strike, 1, BreathOut),
            (Stage.Through, 6, With(BreathOut, (J.Cape, -6), (J.Lean, 1))),
            (Stage.Held, 3, With(BreathOut, (J.Cape, -9), (J.Lean, -2), (J.Jaw, -0.9f), (J.Glow, -0.7f), (J.Shake, -0.6f))),
            (Stage.Recover, 11, Rest));

        // Falling apart: it stiffens with its arms out, the plates rattle loose; it goes down as one heap. Coming
        // together is the same run backward, shot upright with the spear driven down.
        static readonly Pose SwarmAimed = P(0, rise: 2, drop: 0, twist: 0, right: (-1, 9, 0), left: (1, -9, 0), hand: (5, -17, -4), blade: (0.1f, -0.3f, 1), free: (5, 17, -4), cape: 5, bow: -4, jaw: 1, glow: 1, writhe: 5, shake: 1, apart: 0.1f);
        static readonly Pose Collapsed = P(5, drop: 14, twist: 0, right: (-3, 11, 0), left: (3, -11, 0), hand: (6, -14, -14), blade: (0.3f, -0.9f, 0.3f), free: (6, 14, -14), cape: 0, bow: 6, jaw: 1, writhe: 6, apart: 1);
        static readonly (Pose[] Frames, Stage[] Stages) ScatterBlow = Expand(SwarmAimed, (Stage.Strike, 1, With(SwarmAimed, (J.Apart, 0.08f))), (Stage.Recover, 9, Collapsed),
            // What lies there is rats too: it is eaten through and runs off.
            (Stage.Through, 8, With(Collapsed, (J.Gone, 1), (J.Writhe, -2))));
        static readonly Pose Landed = P(9, drop: 10, twist: 20, right: (-11, 9, 0), left: (13, -8, 0), hand: (16, -6, -12), blade: (0.12f, 0, -1), hold: 0.3f, cape: 12, bow: 3, jaw: 1, glow: 1, writhe: 4, shake: 1);
        // Up on the last of them with the spear over its head, and down.
        static readonly Pose Raised = P(-3, rise: 6, drop: 1, twist: -6, right: (-4, 7, 2), left: (4, -7, 3), hand: (8, -8, 15), blade: (0.12f, 0, -1), hold: 0.3f, free: (7, 9, 2), cape: 4, bow: -3, jaw: 1, glow: 1, writhe: 5, shake: 0.4f);
        static readonly (Pose[] Frames, Stage[] Stages) GatherBlow = Expand(Raised,
            (Stage.Swing, 4, P(6, rise: 3, drop: 4, twist: 10, right: (-8, 8, 2), left: (10, -7, 3), hand: (13, -7, 0), blade: (0.12f, 0, -1), hold: 0.3f, cape: 10, jaw: 1, glow: 1, writhe: 5, trail: 1)),
            (Stage.Strike, 1, Landed),
            (Stage.Held, 4, With(Landed, (J.Shake, -1), (J.Cape, -10), (J.Glow, -0.6f), (J.Jaw, -0.6f))),
            (Stage.Recover, 10, Rest));

        // The banner: the spear up with the rotten cloth unrolling down it; driven into the ground.
        static readonly Pose BannerUp = P(-3, rise: 3, drop: 0, twist: 6, right: (-5, 7, 0), left: (5, -8, 0), hand: (9, -5, 17), blade: (0.04f, -0.04f, 1), hold: 0.35f, cape: 6, bow: -3, jaw: 0.8f, glow: 1, writhe: 3, shake: 0.5f, flag: 1);
        static readonly Pose BannerDown = P(9, drop: 12, twist: 10, right: (-11, 8, 0), left: (12, -8, 0), hand: (15, -5, -6), blade: (0.02f, 0, 1), hold: 0.25f, cape: 13, bow: 4, jaw: 1, glow: 1, writhe: 4, shake: 1, flag: 1, trail: 0.6f);
        static readonly (Pose[] Frames, Stage[] Stages) BannerBlow = Expand(BannerUp,
            (Stage.Swing, 3, With(BannerDown, (J.Drop, -5), (J.HandU, 6))),
            (Stage.Strike, 1, BannerDown),
            (Stage.Through, 3, With(BannerDown, (J.Cape, -7), (J.Trail, -0.6f), (J.Flag, -0.3f))),
            (Stage.Held, 8, With(BannerDown, (J.Cape, -11), (J.Shake, -1), (J.Trail, -0.6f), (J.Flag, -1), (J.Jaw, -0.7f))),
            (Stage.Recover, 10, Rest));

        static readonly Pose HerdUp = P(-1, rise: 1, drop: 3, twist: -10, right: (-7, 8, 0), left: (6, -8, 0), hand: (8, -9, 12), blade: (-0.12f, -0.12f, 1), free: (9, 12, -8), cape: 3, bow: -1, jaw: 0.7f, glow: 1, writhe: 4);

        // The flood: both arms thrown back, the whole of it swelling; swept forward to send them.
        static readonly Pose FloodUp = P(-9, rise: 2, drop: 2, twist: -30, right: (-10, 8, 0), left: (6, -8, 0), hand: (-4, -14, 9), blade: (-0.55f, -0.3f, 0.8f), free: (-6, 15, 8), cape: -3, bow: -4, jaw: 1, glow: 1, writhe: 6, shake: 0.7f);
        static readonly Pose FloodOut = P(13, drop: 9, twist: 26, right: (-13, 8, 0), left: (14, -7, 0), hand: (22, -3, 1), blade: (1, 0.05f, 0.1f), free: (15, 10, -4), cape: 15, jaw: 1.2f, glow: 1, writhe: 6, shake: 1, trail: 1);
        static readonly (Pose[] Frames, Stage[] Stages) FloodBlow = Expand(FloodUp,
            (Stage.Swing, 3, With(FloodOut, (J.Lean, -5), (J.HandU, 8), (J.BladeU, 0.6f))),
            (Stage.Strike, 1, FloodOut),
            (Stage.Through, 3, With(FloodOut, (J.Cape, -5), (J.Trail, -0.7f), (J.Shake, -0.4f))),
            (Stage.Held, 12, With(FloodOut, (J.Cape, -9), (J.Trail, -1), (J.Shake, -0.8f), (J.Jaw, -0.6f), (J.HandU, -4))),
            (Stage.Recover, 10, HerdUp));

        // The butt of the spear lifted and knocked on the floor, the helm nodding after it: go.
        static readonly Pose OrderUp = P(-2, rise: 1, drop: 1, twist: -2, hand: (13, -11, -2), blade: (-0.06f, -0.06f, 1), free: (3, 8, -22), cape: 0, bow: -2, jaw: 0.2f, glow: 0.3f, writhe: 1.6f);
        static readonly Pose OrderDown = P(5, drop: 6, twist: 10, hand: (14, -11, -13), blade: (0.05f, -0.06f, 1), free: (4, 8, -21), cape: 5, bow: 3, jaw: 0.9f, glow: 0.8f, writhe: 3);
        static readonly (Pose[] Frames, Stage[] Stages) OrderBlow = Expand(Rest,
            (Stage.Recover, 4, OrderUp),
            (Stage.Swing, 2, With(OrderDown, (J.HandU, 4), (J.Drop, -2))),
            (Stage.Strike, 1, OrderDown),
            (Stage.Through, 2, With(OrderDown, (J.Lean, 1), (J.Cape, -2), (J.Bow, 1))),
            (Stage.Recover, 8, Rest));

        // The flood driven on: the spear held up over it, thrown forward at each rush, and up again.
        static readonly Pose DriveBack = P(-7, rise: 1, drop: 3, twist: -26, right: (-9, 8, 0), left: (6, -8, 0), hand: (0, -13, 12), blade: (-0.5f, -0.2f, 0.85f), free: (0, 14, 4), cape: -3, bow: -3, jaw: 0.6f, glow: 1, writhe: 5);
        static readonly Pose DriveOut = P(12, drop: 8, twist: 20, right: (-11, 8, 0), left: (13, -7, 0), hand: (20, -5, 3), blade: (1, 0.05f, 0.3f), free: (11, 11, -7), cape: 11, jaw: 1.2f, glow: 1, writhe: 6, shake: 0.6f, trail: 1);
        static readonly (Pose[] Frames, Stage[] Stages) DriveBlow = Expand(HerdUp,
            (Stage.Recover, 4, DriveBack),
            (Stage.Swing, 3, With(DriveOut, (J.Lean, -4), (J.BladeU, 0.4f))),
            (Stage.Strike, 1, DriveOut),
            (Stage.Through, 3, With(DriveOut, (J.Lean, 1), (J.Cape, -6), (J.Trail, -1), (J.Shake, -0.6f))),
            (Stage.Recover, 7, HerdUp));

        // ---- The way in, the end, and what goes on as long as it must. ----

        static readonly Pose Heaped = With(Collapsed, (J.Writhe, -4), (J.Jaw, -1), (J.Loose, 1));
        static readonly Pose Standing = P(-2, rise: 1, drop: 0, twist: 0, hand: (12, -8, 2), free: (3, 9, -20), cape: 5, bow: -3, jaw: 1, glow: 1, writhe: 4, shake: 0.6f);
        static readonly (Pose[] Frames, Stage[] Stages) Entrance = Expand(Heaped,
            (Stage.Long, 5, Heaped),
            // They run in and climb one another; the plates come up with them.
            // The elbows first, over a helm still bowed to the floor, and the helm lifted after them.
            (Stage.Slow, 8, P(13, drop: 15, twist: 0, right: (-4, 9, 0), left: (4, -9, 0), hand: (13, -12, -8), blade: (-0.16f, -0.3f, 1), free: (9, 14, -14), bow: 11, writhe: 6, apart: 0.34f, elbow: 1.5f)),
            (Stage.Slow, 6, P(9, drop: 12, twist: 0, right: (-4, 9, 0), left: (5, -9, 0), hand: (14, -9, -9), blade: (-0.14f, -0.14f, 1), hold: 0.5f, bow: 6, writhe: 6, apart: 0.1f, elbow: 1.3f, sag: 1)),
            // The butt of the spear is on the floor: it pushes itself up on that, the shoulders pressed down as the knees go straight.
            (Stage.Slow, 5, P(3, drop: 4, twist: 0, right: (-3, 8, 0), left: (4, -8, 0), hand: (14, -7, -14), blade: (-0.05f, -0.08f, 1), hold: 0.55f, bow: 5, writhe: 4, elbow: 1.2f, sag: 3.4f)),
            // The helm last: it looks up, and calls.
            (Stage.Slow, 4, Standing),
            (Stage.Held, 5, Standing),
            // Down with it, the knees giving and straightening again.
            (Stage.Strike, 1, P(6, drop: 10, right: (-6, 8, 0), left: (7, -8, 0), hand: (13, -7, -14), free: (8, 10, -14), cape: 9, bow: 1, glow: 1, writhe: 3, shake: 1, elbow: 1)),
            (Stage.Held, 2, P(7, drop: 12, right: (-6, 8, 0), left: (7, -8, 0), hand: (13, -8, -12), free: (4, 9, -17), cape: 2, bow: 2, glow: 0.8f, elbow: 1, sag: 2)),
            (Stage.Held, 2, P(4, drop: 5, right: (-4, 7, 0), left: (5, -7, 0), hand: (13, -11, -11), free: (2, 7, -22), cape: 0, bow: 1, glow: 0.5f, elbow: 0.8f)),
            (Stage.Recover, 6, Rest));

        // The frames of the entrance: the first run in, it stands, it looks up, the spear's butt comes down.
        public static int EnterRises => 5;
        public static int EnterStands => 19;
        public static int EnterCalls => 26;
        public static int EnterStrikes => System.Array.IndexOf(Entrance.Stages, Stage.Strike);

        // Beaten down but not out: one knee, a boot square under the other, both hands on the spear and all its weight on
        // them, the upper palm pressing down on the shaft.
        static readonly Pose Kneeling = P(14, drop: 15, twist: 4, right: (-8, 7, 0), left: (19, -5, 0), hand: (15, -6, -8), blade: (-0.13f, 0.04f, 1), hold: 0.63f, bow: 7, jaw: 0.5f, glow: -1, writhe: 2.5f, apart: 0.07f, knee: 1, elbow: 1.2f, above: 24, sag: 1.5f);
        // The end: both knees, the arms hanging, the spear out of its hand.
        static readonly Pose Sinking = P(12, drop: 18, twist: 0, right: (-13, 7, 0), left: (-9, -7, 0), hand: (10, -13, -20), blade: (0.05f, -0.1f, 1), free: (9, 12, -21), cape: 1, bow: 9, jaw: 0.7f, glow: -1, writhe: 4, apart: 0.03f, knee: 1, elbow: 0.8f, sag: 3, loose: 1);
        static readonly (Pose[] Frames, Stage[] Stages) End = Expand(Rest,
            // The hand flies open at the blow: the spear stands on its butt by itself, and goes over as the knees do.
            (Stage.Strike, 1, P(-9, 2, drop: 5, twist: 22, right: (-12, 8, 0), hand: (9, -18, 1), blade: (0.05f, -0.1f, 1), free: (6, 15, -8), cape: -5, bow: -5, jaw: 1.2f, glow: -1, writhe: 6, shake: 1, elbow: 1, loose: 0.12f)),
            (Stage.Slow, 4, With(Lerp(Rest, Sinking, 0.5f), (J.Loose, 0.05f), (J.Glow, -0.5f), (J.Sag, 0.5f), (J.Lean, -4))),
            (Stage.Slow, 3, Sinking),
            (Stage.Long, 3, With(Sinking, (J.Bow, 4), (J.Lean, 3), (J.HandU, -2), (J.FreeU, -2), (J.Jaw, -0.5f), (J.Writhe, 2), (J.Sag, 2))),
            // The rats leave: the plates they have run through go down one after another, the shoulders first.
            (Stage.Slow, 12, With(Collapsed, (J.Glow, -1), (J.Loose, 1))),
            // The helm rolls over once, and lies.
            (Stage.Slow, 6, With(Collapsed, (J.Glow, -1), (J.Loose, 1), (J.Roll, 1), (J.Writhe, -4))));

        // The frames of the end: down on its knee, the rats leaving, only the plates left.
        public static int FallKneels => 8;
        public static int FallLeaves => 11;
        public static int FallPlates => 19;
        public static int FallEmpty => 23;

        const int RoarRise = 6;
        static readonly Pose RoarTop = P(-5, rise: 2, drop: 3, twist: 0, right: (-8, 10, 0), left: (6, -10, 0), hand: (6, -17, -1), blade: (0.15f, -0.35f, 1), free: (6, 17, -3), cape: 9, bow: -5, jaw: 1.5f, glow: 1, writhe: 5, shake: 0.8f);

        static (Pose[] Frames, Stage[] Stages)? BlowOf(MarshalPose pose) => pose switch
        {
            MarshalPose.Thrust => ThrustBlow,
            MarshalPose.ChargeEnd => ChargeStop,
            MarshalPose.Call => CallBlow,
            MarshalPose.Breath => BreathBlow,
            MarshalPose.Scatter => ScatterBlow,
            MarshalPose.Gather => GatherBlow,
            MarshalPose.Banner => BannerBlow,
            MarshalPose.Flood => FloodBlow,
            MarshalPose.Enter => Entrance,
            MarshalPose.Fall => End,
            MarshalPose.Order => OrderBlow,
            MarshalPose.Drive => DriveBlow,
            _ => null,
        };

        static Pose AimOf(MarshalPose pose) => pose switch
        {
            MarshalPose.ThrustAim => ThrustAimed,
            MarshalPose.ChargeAim => ChargeAimed,
            MarshalPose.CallAim => CallAimed,
            MarshalPose.BreathAim => BreathAimed,
            MarshalPose.SwarmAim => SwarmAimed,
            MarshalPose.BannerAim => BannerUp,
            MarshalPose.FloodAim => FloodUp,
            _ => null,
        };

        const int AimFrames = 18, AimHeld = 4;

        public const int BrokenFrames = 9;
        public const float BrokenSeconds = 0.62f;

        // How many frames a pose has. An aim's are spread over its warning by whoever plays it; Idle, Walk, Asleep,
        // Charge and Stun go round.
        public static int FramesOf(MarshalPose pose) => BlowOf(pose)?.Frames.Length ?? pose switch
        {
            MarshalPose.Roar => RoarRise + 4,
            MarshalPose.Broken => BrokenFrames,
            MarshalPose.Idle => 16,
            MarshalPose.Walk or MarshalPose.Rise => 12,
            MarshalPose.Build or MarshalPose.Tic => 14,
            MarshalPose.Flinch => FlinchFrames,
            MarshalPose.Asleep or MarshalPose.Charge or MarshalPose.Stun or MarshalPose.Herd => 8,
            _ => AimFrames,
        };

        public static int RoarFrom => RoarRise;

        public static float FrameSeconds(MarshalPose pose, int frame) =>
            BlowOf(pose) is var (_, stages) ? StageSeconds(stages[System.Math.Max(0, System.Math.Min(stages.Length - 1, frame))]) : pose switch
            {
                MarshalPose.Charge => 0.055f,
                MarshalPose.Idle => 0.15f,
                MarshalPose.Tic => 0.075f,
                MarshalPose.Rise => 0.045f,
                MarshalPose.Flinch => 0.05f,
                _ => 0.11f,
            };

        public static float Seconds(MarshalPose pose)
        {
            float all = 0;
            for (int f = 0; f < FramesOf(pose); f++) all += FrameSeconds(pose, f);
            return all;
        }

        // The frame a share of the way through a pose.
        public static int FrameAt(MarshalPose pose, float progress)
        {
            int frames = FramesOf(pose);
            float at = Clamp01(progress) * Seconds(pose);
            for (int f = 0; f < frames; f++)
            {
                at -= FrameSeconds(pose, f);
                if (at < 0) return f;
            }
            return frames - 1;
        }

        public static int StrikeFrame(MarshalPose pose) => BlowOf(pose) is var (_, stages) ? System.Array.IndexOf(stages, Stage.Strike) : -1;

        // As the shared poses ask for it (the bestiary, ArtPreview).
        public static PixelImage Portrait(int frame, BossView view, BossPose pose)
        {
            var own = pose switch
            {
                BossPose.Windup => MarshalPose.ThrustAim,
                BossPose.Strike => MarshalPose.Thrust,
                BossPose.Charge => MarshalPose.Charge,
                BossPose.Roar => MarshalPose.Roar,
                _ => MarshalPose.Idle,
            };
            int at = pose switch
            {
                BossPose.Windup => FramesOf(own) - 1,
                BossPose.Strike => StrikeFrame(own),
                BossPose.Roar => RoarFrom + frame % (FramesOf(own) - RoarFrom),
                _ => frame % FramesOf(own),
            };
            return Draw(view, own, at, 1);
        }

        // Which bodies an attack of the sheet has.
        public static bool PosesOf(string attack, out MarshalPose windUp, out MarshalPose blow)
        {
            (windUp, blow) = attack switch
            {
                "spear_thrust" => (MarshalPose.ThrustAim, MarshalPose.Thrust),
                "rat_charge" => (MarshalPose.ChargeAim, MarshalPose.ChargeEnd),
                "call_rats" => (MarshalPose.CallAim, MarshalPose.Call),
                "spore_breath" => (MarshalPose.BreathAim, MarshalPose.Breath),
                "swarm" => (MarshalPose.SwarmAim, MarshalPose.Scatter),
                "plague_banner" => (MarshalPose.BannerAim, MarshalPose.Banner),
                "rat_flood" => (MarshalPose.FloodAim, MarshalPose.Flood),
                _ => (MarshalPose.Idle, MarshalPose.Idle),
            };
            return blow != MarshalPose.Idle;
        }

        static Pose PoseOf(MarshalPose pose, int frame)
        {
            int frames = FramesOf(pose);
            frame = ((frame % frames) + frames) % frames;
            float round = frame / (float)frames * 6.2832f, sin = (float)System.Math.Sin(round), cos = (float)System.Math.Cos(round);
            if (BlowOf(pose) is var (blow, _)) return blow[frame];
            if (AimOf(pose) is Pose aim)
            {
                return Wound(aim, frame);
            }
            switch (pose)
            {
                case MarshalPose.Walk:
                {
                    // A foot on the floor goes back as fast as the body goes on (WalkTiles), its heel coming up at the last; the
                    // one in the air is brought round. The weight goes over onto the foot just set down, and the shoulders sink
                    // after it, once.
                    (float F, float U) Foot(float at)
                    {
                        at -= (float)System.Math.Floor(at);
                        if (at < 0.5f) return (WalkReach * (1 - at * 4), 2.6f * Smooth(Clamp01((at - 0.34f) / 0.16f)));
                        float over = at * 2 - 1;
                        return (WalkReach * (2 * Smooth(over) - 1), 2.6f * (1 - over) + 3.2f * Sin(over * 3.1416f));
                    }
                    var (rf, ru) = Foot(frame / (float)frames + 0.5f);
                    var (lf, lu) = Foot(frame / (float)frames);
                    float Sinks(float late) => (float)System.Math.Pow(Clamp01(0.5f + 0.5f * Cos(round * 2 - late)), 3);
                    return P(5 + 1.2f * Sinks(0.5f), -2.6f * Cos(round - 0.45f), rise: 1.4f - 1.4f * Sinks(0), drop: 3 + 2.2f * Sinks(0.5f), twist: 6 - cos * 9, right: (rf, 7, ru), left: (lf, -7, lu), hand: (13 - cos, -14, -8 - 1.2f * Sinks(1.6f)), blade: (0.12f - 0.03f * Sin(round * 2), -0.05f, 1),
                        free: (1 + cos * 11, 8, -23 + 2.5f * System.Math.Abs(cos)), cape: 5 + 1.2f * Sin(round * 2 - 0.6f), bow: 1 + 1.4f * Sinks(1.9f), writhe: 2.2f, heel: 1, sag: 2.6f * Sinks(1.2f));
                }
                case MarshalPose.Charge:
                {
                    var p = With(Charging, (J.Rise, System.Math.Abs(sin) * 4), (J.Bow, cos * 1.5f), (J.Side, cos));
                    (p[J.RightF], p[J.RightR], p[J.RightU]) = (-4 + sin * 17, 7, System.Math.Max(0, cos) * 7);
                    (p[J.LeftF], p[J.LeftR], p[J.LeftU]) = (-4 - sin * 17, -7, System.Math.Max(0, -cos) * 7);
                    return p;
                }
                case MarshalPose.Asleep: return Heaped;
                case MarshalPose.Broken:
                    // Up and back, held an instant, then down hard and a little past where it comes to rest.
                    return frame < 3 ? Flung(Rest, RoarTop, (frame + 1) / 3f)
                        : frame == 3 ? With(RoarTop, (J.Lean, -7), (J.Shake, 1.2f))
                        // The knee strikes the floor first; the shoulders and the beak come down after it, and sink once more.
                        : frame < 6 ? Buckled(frame == 4 ? 0.62f : 1, frame == 4 ? 0.2f : 0.62f)
                        : frame == 6 ? With(Kneeling, (J.Bow, -2), (J.Sag, -1), (J.Shake, 0.8f))
                        : frame == 7 ? With(Kneeling, (J.Bow, 4), (J.Sag, 3), (J.Lean, 1.5f), (J.Drop, 0.8f))
                        : With(Kneeling, (J.Bow, 1.5f), (J.Sag, 1));
                case MarshalPose.Stun: return With(Kneeling, (J.Side, sin * 1.2f), (J.Bow, cos), (J.Lean, sin), (J.Sag, 0.8f * sin), (J.HandU, -0.6f * sin));
                case MarshalPose.Roar:
                    return frame < RoarRise ? Settled(Rest, RoarTop, (frame + 1) / (float)RoarRise) : With(RoarTop, (J.Jaw, (frame & 1) * 0.3f), (J.HandU, (frame & 1) * 1f), (J.FreeU, (frame & 1) * -1f));
                case MarshalPose.Build: return Stacked((frame + 1) / (float)frames, Raised);
                case MarshalPose.Rise: return Stacked((frame + 1) / (float)frames, Rest);
                case MarshalPose.Tic: return Chased(frame);
                case MarshalPose.Flinch: return Flinched(frame);
                case MarshalPose.Herd:
                    return With(HerdUp, (J.Side, sin * 1.4f), (J.Twist, sin * 6), (J.Lean, cos * 0.8f), (J.HandU, cos * 1.2f), (J.BladeR, sin * 0.09f), (J.FreeF, -sin * 2), (J.Jaw, frame % 4 < 2 ? 0 : -0.45f));
                default: return Breath(round);
            }
        }

        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
    }
}
