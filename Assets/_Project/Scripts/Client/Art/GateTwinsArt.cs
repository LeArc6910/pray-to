using System.Collections.Generic;

namespace Game.Client
{
    // What a gate twin is doing, which picks its frame (Docs/EndgameBosses.md 2.3, Docs/EndgameBossConcepts.md E3).
    // Frost and Ember are the twin guards of the black castle's gate: the same black plate, horned helm, high cape and
    // straight sword, Frost under rime with a blade of blue cold, Ember with red-hot seams and a blade of fire. Every
    // attack is a wind-up of the whole body (the pose named first), then the blow out of it (named second):
    // Frost's own: the sword drawn back level at the shoulder, then the long thrust that grows an ice lance
    // (LanceAim, LanceThrust); sunk low with the sword trailing, then the slide (RushCrouch, RushSlide); the sword
    // raised point down, then driven into the floor to raise ice mirrors (ShardRaise, ShardPlant); the sword levelled
    // and gathering light, then the beam let go, the body pushed back by it (MirrorAim, MirrorBeam).
    // Ember's own: the sword lifted flat overhead, then whirled round and round (SpiralLift, SpiralWhirl); wound far
    // back, then the wide swing that pushes a wall of fire (WallBack, WallSwing); the sword held straight up, then
    // the ash called down (CinderLift, CinderFall).
    // Either's: twisted back with the sword out behind, then the cut across the fan ahead (SweepBack, SweepCut).
    // Together: the sword point held out at the other, then the cord caught between the points (CordAim, CordBind);
    // the sword upright before the helm and the body thinning, then stepping out of the air where the other stood
    // (StepFade, StepAppear); the sword hauled up and back, then cleft down (HalfRaise, HalfCleave); the swords
    // crossed high and shaking, then the two beats of the vow, freeze and burn (VowCross, VowRelease).
    // A finisher of theirs dodged by most: fallen in on itself (Broken).
    enum GateTwinsPose
    {
        Idle,
        Walk,
        Hurt,
        Roar,
        // Before the fight: standing frozen over its planted sword, under ice (Frost) or a crust of ash (Ember).
        Asleep,
        // The entrance: the shell cracks, bursts, the sword is pulled free and raised.
        Enter,
        // Fallen in the last phase: on one knee, leaning on the planted sword, the light gone out; its frames are
        // the whole wait for the other's reviving, the pulse of light growing and quickening to the end.
        Downed,
        // Raised again: a flash, up off the knee, the sword lifted.
        Revive,
        // The fall of both: thrown back, down on a knee with the sword point held out to the other's, the light
        // going out, the body gone to ice or ash and crumbling.
        Die,
        LanceAim,
        LanceThrust,
        RushCrouch,
        RushSlide,
        SweepBack,
        SweepCut,
        ShardRaise,
        ShardPlant,
        MirrorAim,
        MirrorBeam,
        SpiralLift,
        SpiralWhirl,
        WallBack,
        WallSwing,
        CinderLift,
        CinderFall,
        CordAim,
        CordBind,
        StepFade,
        StepAppear,
        HalfRaise,
        HalfCleave,
        VowCross,
        VowRelease,
        // A finisher of theirs got through: down on both hands' weight, the sword let sag, breathing hard.
        Broken,
        // In a rush, over and over while it lasts; the vow's guard while the two turn back to back; a blow just felt
        // (GateTwinsArt.Motion.cs).
        Slide,
        VowTurn,
        Wince,
        // Turning on the spot (GateTwinsArt.Motion.cs).
        Turn,
    }

    // The gate twins (2026-12-22): one picture of the local image models (Docs/ArtSources.md 로컬 AI로 보스 그림) cut to
    // five views, painted two ways (ember: false Frost, true Ember). Every pose is made in code: the whole body leant
    // over its feet, risen, sunk on a knee, the helm bowed, the legs striding, the cape streaming; the sword and the
    // arm that holds it are drawn by the code from where the hand is and where the blade points, so the same blow
    // reads the same from every side. Faces right; WorldView flips it for the left. In the front and back views Ember
    // is Frost mirrored (the sword in the other hand), so the two stand like a mirror side by side.
    static partial class GateTwinsArt
    {
        public const int Width = 96;
        public const int Height = 96;
        // Rows under its feet; WorldView stands the picture on this row (Pivot). The feet are at the middle column.
        public const int Floor = 4;
        // How tall the body stands (to the horns' tips), for the name and marks over it.
        public const int BodyHeight = 56;

        const int GroundRow = Height - Floor - 1;
        // How long the arm and the sword are (pixels).
        const float ArmReach = 13;
        const float SwordLength = 21;

        enum Part : byte
        {
            None,
            Head,
            Eye,
            Cape,
            LegA,
            LegB,
            Body,
        }

        static Part PartOf(char c) => c switch
        {
            'H' => Part.Head,
            'E' => Part.Eye,
            'C' => Part.Cape,
            'l' => Part.LegA,
            'r' => Part.LegB,
            'B' => Part.Body,
            _ => Part.None,
        };

        // What it knows about a view: its picture and parts, which way it faces on the screen, the column over the
        // feet, the rows of the helm's top, the hips and the feet, the cape's rows and its hem by column, the seams
        // of the plate (Ember's glow), the helm's middle and the sword arm's shoulder.
        sealed class ViewData
        {
            public PixelImage Image;
            public Part[,] Parts;
            public bool[,] Seam;
            public int[] Hem = new int[64];
            public float AheadX, AheadY, RightX, RightY;
            public int Middle;
            public float Top, Hip, Foot;
            public float CapeTop, CapeBottom;
            public float HeadX, HeadY;
            public float ShoulderX, ShoulderY;
            public float CapeShade;
        }

        static readonly Dictionary<BossView, ViewData> Views = new Dictionary<BossView, ViewData>();

        static float Lum(Rgba c) => (c.R * 0.299f + c.G * 0.587f + c.B * 0.114f) / 235f;

        static ViewData ViewOf(BossView view)
        {
            if (Views.TryGetValue(view, out var known)) return known;
            var (rows, parts, marks) = view switch
            {
                BossView.Front => (FrontRows, FrontParts, FrontMarks),
                BossView.FrontSide => (FrontSideRows, FrontSideParts, FrontSideMarks),
                BossView.Side => (SideRows, SideParts, SideMarks),
                BossView.BackSide => (BackSideRows, BackSideParts, BackSideMarks),
                _ => (BackRows, BackParts, BackMarks),
            };
            var data = new ViewData { Image = PixelImage.FromRows(Palette, rows), Parts = new Part[64, 64], Seam = new bool[64, 64] };
            float headX = 0, headY = 0;
            int heads = 0, top = 64, bottom = -1, hip = 64, capeTop = 64, capeBottom = -1;
            for (int x = 0; x < 64; x++) data.Hem[x] = -1;
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    var part = PartOf(parts[y][x]);
                    // From the side one leg covers the other: all that is seen is the near one, and the far one is drawn after it.
                    if (view == BossView.Side && part == Part.LegB) part = Part.LegA;
                    data.Parts[x, y] = part;
                    if (part == Part.None) continue;
                    top = System.Math.Min(top, y);
                    bottom = System.Math.Max(bottom, y);
                    if (part == Part.Head || part == Part.Eye)
                    {
                        headX += x;
                        headY += y;
                        heads++;
                    }
                    if (part == Part.LegA || part == Part.LegB) hip = System.Math.Min(hip, y);
                    if (part == Part.Cape)
                    {
                        capeTop = System.Math.Min(capeTop, y);
                        capeBottom = System.Math.Max(capeBottom, y);
                        data.Hem[x] = y;
                    }
                }
            data.Top = top;
            data.Foot = bottom;
            data.Hip = System.Math.Min(hip, bottom - 14);
            data.CapeTop = capeTop;
            data.CapeBottom = System.Math.Max(capeTop + 1, capeBottom);
            data.HeadX = heads > 0 ? headX / heads : 32;
            data.HeadY = heads > 0 ? headY / heads : 14;
            data.Middle = marks.Middle;
            data.ShoulderX = marks.ShoulderX;
            data.ShoulderY = marks.ShoulderY;
            // The models drew the cape from behind much paler than from the side: brought down to the others.
            data.CapeShade = view == BossView.Back ? 0.62f : 1f;
            for (int y = 1; y < 63; y++)
                for (int x = 1; x < 63; x++)
                {
                    var part = data.Parts[x, y];
                    if (part != Part.Body && part != Part.LegA && part != Part.LegB && part != Part.Head) continue;
                    if (Lum(data.Image[x, y]) > 0.2f) continue;
                    bool inside = true, lit = false;
                    foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        if (data.Parts[x + dx, y + dy] == Part.None) inside = false;
                        else if (Lum(data.Image[x + dx, y + dy]) > 0.36f) lit = true;
                    }
                    data.Seam[x, y] = inside && lit;
                }
            (data.AheadX, data.AheadY) = view switch
            {
                BossView.Front => (0f, 1f),
                BossView.FrontSide => (0.72f, 0.7f),
                BossView.Side => (1f, 0f),
                BossView.BackSide => (0.72f, -0.7f),
                _ => (0f, -1f),
            };
            // Its own right is toward the eye when it faces right.
            (data.RightX, data.RightY) = (-data.AheadY, data.AheadX);
            Views[view] = data;
            return data;
        }

        // ---- A pose: the body leant ahead over its feet (pixels at the helm, below 0 back), risen (pixels), squashed
        // (below 0) or stretched, sunk on a knee (0 to 1), the helm bowed (pixels); the sword hand from the shoulder
        // (pixels ahead, out to its own right, up) and the way the blade points (ahead, right, up; any length), turned
        // about the upright by Spin (degrees); the cape streamed back (pixels at the hem), the legs' stride (-1 to 1);
        // the blade's glow, the light in the eye slit and the seams (0 to 1), cold mist or sparks about it, how thin
        // it has gone, how much of the ice or ash shell is on it, how far the shell has cracked, a shake, a halo of
        // light round the body, how far it has crumbled, the smear the blade leaves, and the shell's burst (0 whole,
        // toward 1 the shards flown; 1 none); the whole of it off the floor (pixels), and the foot ahead kept down on it
        // (0 to 1) instead of lifted. ----

        struct Pose
        {
            public float Lean, Rise, Squash, Kneel, Bow, HandF, HandR, HandU, BladeF, BladeR, BladeU, Spin, Cape, Stride, Glow, Light, Aura, Fade, Frozen, Crack,
                Shake, Pulse, Crumble, Trail, Burst, Lift, Plant;
            // Its joints, for the poses between its blows (GateTwinsArt.Rig.cs); all nothing in a blow.
            public Joint Bones;
        }

        static Pose P(float lean = 0, float rise = 0, float squash = 0, float kneel = 0, float bow = 0, (float F, float R, float U)? hand = null,
            (float F, float R, float U)? blade = null, float spin = 0, float cape = 0, float stride = 0, float glow = 0.4f, float light = 0.6f, float aura = 0,
            float fade = 0, float frozen = 0, float crack = 0, float shake = 0, float pulse = 0, float crumble = 0, float trail = 0, float burst = 1, float lift = 0, float plant = 0)
        {
            var h = hand ?? (3f, 2f, -12f);
            var b = blade ?? (0.85f, 0.15f, -0.5f);
            return new Pose
            {
                Lean = lean, Rise = rise, Squash = squash, Kneel = kneel, Bow = bow, HandF = h.F, HandR = h.R, HandU = h.U, BladeF = b.F, BladeR = b.R, BladeU = b.U,
                Spin = spin, Cape = cape, Stride = stride, Glow = glow, Light = light, Aura = aura, Fade = fade, Frozen = frozen, Crack = crack, Shake = shake,
                Pulse = pulse, Crumble = crumble, Trail = trail, Burst = burst, Lift = lift, Plant = plant,
            };
        }

        static readonly Pose Rest = P();

        static Pose Lerp(Pose a, Pose b, float u)
        {
            float L(float x, float y) => x + (y - x) * u;
            return new Pose
            {
                Lean = L(a.Lean, b.Lean), Rise = L(a.Rise, b.Rise), Squash = L(a.Squash, b.Squash), Kneel = L(a.Kneel, b.Kneel), Bow = L(a.Bow, b.Bow),
                HandF = L(a.HandF, b.HandF), HandR = L(a.HandR, b.HandR), HandU = L(a.HandU, b.HandU), BladeF = L(a.BladeF, b.BladeF), BladeR = L(a.BladeR, b.BladeR),
                BladeU = L(a.BladeU, b.BladeU), Spin = L(a.Spin, b.Spin), Cape = L(a.Cape, b.Cape), Stride = L(a.Stride, b.Stride), Glow = L(a.Glow, b.Glow),
                Light = L(a.Light, b.Light), Aura = L(a.Aura, b.Aura), Fade = L(a.Fade, b.Fade), Frozen = L(a.Frozen, b.Frozen), Crack = L(a.Crack, b.Crack),
                Shake = L(a.Shake, b.Shake), Pulse = L(a.Pulse, b.Pulse), Crumble = L(a.Crumble, b.Crumble), Trail = L(a.Trail, b.Trail), Burst = L(a.Burst, b.Burst),
                Lift = L(a.Lift, b.Lift), Plant = L(a.Plant, b.Plant), Bones = Joint.Lerp(a.Bones, b.Bones, u),
            };
        }

        // Key poses at times 0..1, eased in and out between each pair.
        static Pose Keys(float t, params (float At, Pose Pose)[] keys)
        {
            for (int i = 1; i < keys.Length; i++)
            {
                if (t > keys[i].At && i < keys.Length - 1) continue;
                float u = System.Math.Max(0, System.Math.Min(1, (t - keys[i - 1].At) / System.Math.Max(0.001f, keys[i].At - keys[i - 1].At)));
                return Lerp(keys[i - 1].Pose, keys[i].Pose, u * u * (3 - 2 * u));
            }
            return keys[keys.Length - 1].Pose;
        }

        // A blow's frames come in stages, each frame shown for its stage's time: the lunge (too fast to see), the
        // strike, the rebound, held (the opening to hit back), pulled back, back to rest; a whirl's turns; and the
        // slow parts of the entrance, the reviving and the fall.
        enum Stage : byte
        {
            Swing,
            Strike,
            Rebound,
            Held,
            Pull,
            Recover,
            Whirl,
            Slow,
        }

        static float StageSeconds(Stage stage) => stage switch
        {
            Stage.Swing => 0.03f,
            Stage.Strike => 0.1f,
            Stage.Rebound => 0.08f,
            Stage.Held => 0.12f,
            Stage.Pull => 0.08f,
            Stage.Recover => 0.06f,
            Stage.Whirl => 0.05f,
            _ => 0.085f,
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
                    float eased = stage == Stage.Swing ? u * u : stage == Stage.Whirl ? u : u * u * (3 - 2 * u);
                    frames.Add(Lerp(last, to, eased));
                    kinds.Add(stage);
                }
                last = to;
            }
            return (frames.ToArray(), kinds.ToArray());
        }

        // ---- The wind-ups' last poses, and the blows out of them. ----

        // Ice lance: leant back, the sword drawn back level at the shoulder, its point at the mark.
        static readonly Pose LanceAimed = P(-5, 0, 0.02f, hand: (-6, 3, 1), blade: (1, 0, 0.04f), cape: -2, stride: -0.6f, glow: 1, light: 0.9f, aura: 0.6f);
        static readonly (Pose[] Frames, Stage[] Stages) LanceBlow = Expand(LanceAimed,
            (Stage.Swing, 3, P(6, -1, -0.02f, 0.12f, hand: (10, 1, 0), blade: (1, 0, 0), cape: 6, stride: 1, glow: 1, light: 1, aura: 0.6f, trail: 0.8f)),
            (Stage.Strike, 1, P(9, -2, -0.03f, 0.2f, hand: (13, 0, 0), blade: (1, 0, 0), cape: 8, stride: 1, glow: 1, light: 1, aura: 0.8f, trail: 0.5f)),
            (Stage.Rebound, 1, P(8, -2, -0.03f, 0.2f, hand: (12, 0, 0), blade: (1, 0, 0), cape: 5, stride: 1, glow: 0.9f, light: 1, aura: 0.5f)),
            (Stage.Held, 3, P(8, -2, -0.03f, 0.2f, hand: (12, 0, 0), blade: (1, 0, -0.03f), cape: 2, stride: 1, glow: 0.6f, light: 0.8f, aura: 0.3f)),
            (Stage.Pull, 2, P(3, -1, 0, 0.08f, hand: (7, 1, -5), blade: (0.95f, 0.1f, -0.25f), stride: 0.4f, glow: 0.3f)),
            (Stage.Recover, 5, Rest));

        // Frost rush: sunk low over the leading knee, the sword trailing behind and low, the cape gathered.
        static readonly Pose RushCrouched = P(5, -1, -0.05f, 0.4f, 1, hand: (-5, 3, -5), blade: (-0.9f, 0.2f, -0.25f), cape: -2, stride: 0.5f, glow: 0.8f, light: 1, aura: 0.8f);
        static readonly (Pose[] Frames, Stage[] Stages) RushBlow = Expand(RushCrouched,
            (Stage.Swing, 3, P(10, -1, -0.04f, 0.3f, 1, hand: (-8, 3, -3), blade: (-1, 0.1f, 0.05f), cape: 10, stride: 1, glow: 1, light: 1, aura: 1)),
            (Stage.Strike, 1, P(12, -1, -0.04f, 0.28f, 1, hand: (-9, 3, -2), blade: (-1, 0.1f, 0.1f), cape: 13, stride: 1, glow: 1, light: 1, aura: 1)),
            (Stage.Rebound, 2, P(11, -1, -0.04f, 0.28f, 1, hand: (-8, 3, -2), blade: (-1, 0.1f, 0.08f), cape: 11, stride: 1, glow: 1, light: 1, aura: 1)),
            (Stage.Held, 3, P(4, -1, -0.03f, 0.35f, hand: (-2, 5, -7), blade: (-0.5f, 0.6f, -0.5f), cape: 3, stride: 0.6f, glow: 0.5f, light: 0.8f, aura: 0.4f)),
            (Stage.Pull, 2, P(2, 0, 0, 0.12f, hand: (1, 4, -10), blade: (0.3f, 0.5f, -0.6f), stride: 0.2f, glow: 0.3f)),
            (Stage.Recover, 5, Rest));

        // The sweep (either twin): twisted back, the sword out behind at its own side.
        static readonly Pose SweepWound = P(-3, 0, 0.02f, hand: (-5, 9, 1), blade: (-0.55f, 0.8f, 0.15f), cape: -3, stride: -0.4f, glow: 0.9f, light: 0.9f, aura: 0.4f);
        static readonly (Pose[] Frames, Stage[] Stages) SweepBlow = Expand(SweepWound,
            (Stage.Swing, 2, P(3, -1, -0.02f, 0.1f, hand: (8, 8, -1), blade: (0.55f, 0.82f, 0), cape: 3, stride: 0.6f, glow: 1, light: 1, trail: 1)),
            (Stage.Swing, 2, P(6, -1, -0.03f, 0.15f, hand: (12, 0, -2), blade: (1, 0, -0.05f), cape: 5, stride: 1, glow: 1, light: 1, trail: 1)),
            (Stage.Strike, 1, P(6, -1, -0.03f, 0.18f, hand: (8, -8, -2), blade: (0.5f, -0.85f, -0.05f), cape: 6, stride: 1, glow: 1, light: 1, trail: 1)),
            (Stage.Rebound, 1, P(5, -1, -0.03f, 0.18f, hand: (6, -9, -2), blade: (0.3f, -0.95f, -0.08f), cape: 3, stride: 1, glow: 0.8f, light: 1, trail: 0.4f)),
            (Stage.Held, 3, P(5, -1, -0.03f, 0.18f, hand: (5, -9, -3), blade: (0.25f, -0.95f, -0.15f), cape: 1, stride: 1, glow: 0.5f, light: 0.8f)),
            (Stage.Pull, 2, P(2, 0, 0, 0.06f, hand: (6, -3, -8), blade: (0.7f, -0.4f, -0.4f), stride: 0.4f, glow: 0.3f)),
            (Stage.Recover, 5, Rest));

        // Ice shard: risen tall, the sword lifted point down over the floor ahead.
        static readonly Pose ShardRaised = P(-2, 2, 0.05f, hand: (5, -3, 10), blade: (0.05f, 0, -1), cape: 2, glow: 1, light: 0.9f, aura: 0.7f);
        static readonly (Pose[] Frames, Stage[] Stages) ShardBlow = Expand(ShardRaised,
            (Stage.Swing, 3, P(4, -1, -0.04f, 0.45f, 2, hand: (6, -3, -6), blade: (0.03f, 0, -1), cape: 6, glow: 1, light: 1, aura: 0.8f, trail: 0.6f)),
            (Stage.Strike, 1, P(5, -2, -0.06f, 0.5f, 3, hand: (6, -3, -8), blade: (0, 0, -1), cape: 8, glow: 1, light: 1, aura: 1, shake: 1, pulse: 0.8f)),
            (Stage.Rebound, 1, P(5, -1, -0.05f, 0.5f, 3, hand: (6, -3, -8), blade: (0, 0, -1), cape: 4, glow: 1, light: 1, aura: 0.8f, pulse: 0.5f)),
            (Stage.Held, 4, P(5, -1, -0.05f, 0.5f, 2, hand: (6, -3, -8), blade: (0, 0, -1), cape: 1, glow: 0.6f, light: 0.8f, aura: 0.4f)),
            (Stage.Pull, 3, P(2, 0, 0, 0.15f, hand: (5, -1, -9), blade: (0.4f, 0, -0.9f), glow: 0.3f)),
            (Stage.Recover, 5, Rest));

        // Frost mirror: standing square, the sword levelled at the mirrors, light gathered white along the blade.
        static readonly Pose MirrorAimed = P(-2, 1, 0.03f, hand: (6, 0, 3), blade: (1, 0, 0.06f), cape: 3, stride: -0.3f, glow: 1, light: 1, aura: 1, shake: 0.6f, pulse: 0.9f);
        static readonly (Pose[] Frames, Stage[] Stages) MirrorBlow = Expand(MirrorAimed,
            (Stage.Swing, 2, P(2, 0, -0.02f, 0.1f, hand: (11, 0, 3), blade: (1, 0, 0.02f), cape: 6, stride: 0.5f, glow: 1, light: 1, aura: 1, pulse: 1)),
            (Stage.Strike, 1, P(-3, 0, -0.02f, 0.12f, hand: (10, 0, 3), blade: (1, 0, 0.05f), cape: 10, stride: -0.6f, glow: 1, light: 1, aura: 1, shake: 1, pulse: 1)),
            (Stage.Held, 6, P(-4, 0, -0.02f, 0.12f, hand: (9, 0, 3), blade: (1, 0, 0.06f), cape: 9, stride: -0.7f, glow: 1, light: 1, aura: 1, shake: 0.6f, pulse: 0.7f)),
            (Stage.Rebound, 2, P(-2, -1, -0.03f, 0.2f, 2, hand: (7, 1, -2), blade: (0.9f, 0, -0.3f), cape: 3, stride: -0.4f, glow: 0.5f, light: 0.6f, aura: 0.4f)),
            (Stage.Held, 4, P(1, -1, -0.03f, 0.25f, 3, hand: (6, 1, -6), blade: (0.6f, 0, -0.8f), glow: 0.2f, light: 0.4f)),
            (Stage.Pull, 2, P(1, 0, 0, 0.1f, 1, hand: (4, 2, -10), glow: 0.2f)),
            (Stage.Recover, 5, Rest));

        // Ember spiral: the sword lifted flat over the helm.
        static readonly Pose SpiralLifted = P(-1, 1, 0.03f, hand: (1, -1, 12), blade: (1, 0, 0.12f), cape: 2, glow: 1, light: 1, aura: 0.7f);
        static readonly (Pose[] Frames, Stage[] Stages) SpiralBlow = Expand(SpiralLifted,
            (Stage.Swing, 1, P(0, 1, 0.03f, hand: (1, -1, 12), blade: (1, 0, 0.1f), spin: 45, cape: 4, glow: 1, light: 1, aura: 1, trail: 1)),
            (Stage.Strike, 1, P(0, 1, 0.03f, hand: (1, -1, 12), blade: (1, 0, 0.1f), spin: 90, cape: 5, glow: 1, light: 1, aura: 1, trail: 1)),
            (Stage.Whirl, 14, P(0, 1, 0.03f, hand: (1, -1, 12), blade: (1, 0, 0.1f), spin: 720, cape: 5, glow: 1, light: 1, aura: 1, trail: 1)),
            (Stage.Held, 3, P(1, 0, 0, hand: (4, 0, 9), blade: (1, 0, 0.3f), spin: 720, cape: 2, glow: 0.6f, light: 0.8f, aura: 0.4f)),
            (Stage.Pull, 2, P(1, 0, 0, hand: (5, 1, -2), blade: (0.9f, 0.1f, -0.2f), spin: 720, glow: 0.3f)),
            (Stage.Recover, 5, P(spin: 720)));

        // Fire wall: wound far back over its own shoulder, leant away.
        static readonly Pose WallWound = P(-5, 1, 0.03f, hand: (-7, 6, 5), blade: (-0.7f, 0.5f, 0.5f), cape: -3, stride: -0.7f, glow: 1, light: 1, aura: 0.7f);
        static readonly (Pose[] Frames, Stage[] Stages) WallBlow = Expand(WallWound,
            (Stage.Swing, 2, P(2, 0, -0.02f, 0.08f, hand: (6, 9, 2), blade: (0.5f, 0.85f, 0.1f), cape: 4, stride: 0.5f, glow: 1, light: 1, aura: 1, trail: 1)),
            (Stage.Swing, 2, P(7, -1, -0.03f, 0.15f, hand: (12, 1, 0), blade: (1, 0.05f, -0.05f), cape: 7, stride: 1, glow: 1, light: 1, aura: 1, trail: 1)),
            (Stage.Strike, 1, P(8, -1, -0.04f, 0.2f, hand: (10, -6, -1), blade: (0.7f, -0.7f, -0.1f), cape: 9, stride: 1, glow: 1, light: 1, aura: 1, trail: 1, shake: 0.5f)),
            (Stage.Rebound, 1, P(7, -1, -0.04f, 0.2f, hand: (9, -7, -1), blade: (0.6f, -0.8f, -0.1f), cape: 5, stride: 1, glow: 0.9f, light: 1, aura: 0.7f, trail: 0.4f)),
            (Stage.Held, 3, P(7, -1, -0.04f, 0.2f, hand: (8, -7, -2), blade: (0.55f, -0.8f, -0.15f), cape: 2, stride: 1, glow: 0.5f, light: 0.8f, aura: 0.3f)),
            (Stage.Pull, 2, P(3, 0, 0, 0.08f, hand: (6, -2, -8), blade: (0.8f, -0.3f, -0.4f), stride: 0.4f, glow: 0.3f)),
            (Stage.Recover, 5, Rest));

        // Cinder fall: the sword held straight up at the dark overhead, the helm tipped back.
        static readonly Pose CinderLifted = P(-2, 2, 0.05f, bow: -1, hand: (2, 0, 12), blade: (0.03f, 0, 1), cape: 3, glow: 1, light: 1, aura: 1, shake: 0.4f, pulse: 0.5f);
        static readonly (Pose[] Frames, Stage[] Stages) CinderBlow = Expand(CinderLifted,
            (Stage.Swing, 2, P(-1, 3, 0.07f, bow: -1, hand: (2, 0, 13), blade: (0, 0, 1), cape: 5, glow: 1, light: 1, aura: 1, pulse: 0.8f)),
            (Stage.Strike, 1, P(-1, 3, 0.08f, bow: -1, hand: (2, 0, 13), blade: (0, 0, 1), cape: 7, glow: 1, light: 1, aura: 1, shake: 1, pulse: 1)),
            (Stage.Rebound, 1, P(-1, 2, 0.05f, bow: -1, hand: (2, 0, 12), blade: (0, 0, 1), cape: 5, glow: 1, light: 1, aura: 1, pulse: 0.7f)),
            (Stage.Held, 4, P(-1, 2, 0.04f, hand: (2, 0, 12), blade: (0.05f, 0, 1), cape: 2, glow: 0.7f, light: 0.9f, aura: 0.6f, pulse: 0.3f)),
            (Stage.Pull, 3, P(1, 0, 0, hand: (6, 1, 0), blade: (0.8f, 0.1f, 0.3f), glow: 0.3f)),
            (Stage.Recover, 5, Rest));

        // Bound cord: side on, the sword point held out level at the other twin.
        static readonly Pose CordAimed = P(-1, 0, 0.01f, hand: (8, 0, 1), blade: (1, 0, 0.02f), cape: 1, stride: 0.5f, glow: 0.9f, light: 0.9f, aura: 0.6f);
        static readonly (Pose[] Frames, Stage[] Stages) CordBlow = Expand(CordAimed,
            (Stage.Swing, 2, P(2, 0, -0.01f, hand: (12, 0, 1), blade: (1, 0, 0), cape: 3, stride: 0.8f, glow: 1, light: 1, aura: 0.8f)),
            (Stage.Strike, 1, P(3, 0, -0.01f, hand: (13, 0, 1), blade: (1, 0, 0), cape: 5, stride: 0.8f, glow: 1, light: 1, aura: 1, shake: 0.6f, pulse: 0.8f)),
            (Stage.Rebound, 1, P(1, 0, 0, hand: (11, 0, 1), blade: (1, 0, 0.04f), cape: 2, stride: 0.6f, glow: 1, light: 1, aura: 0.7f, pulse: 0.4f)),
            (Stage.Held, 3, P(0, 0, 0, hand: (9, 1, 0), blade: (1, 0.05f, 0.05f), stride: 0.5f, glow: 0.8f, light: 0.9f, aura: 0.4f)),
            (Stage.Pull, 2, P(0, 0, 0, hand: (6, 2, -7), blade: (0.9f, 0.1f, -0.3f), stride: 0.2f, glow: 0.4f)),
            (Stage.Recover, 5, Rest));

        // Mirror step: the sword upright before the helm (both twins the same, like a mirror), gone thin.
        static readonly Pose StepFaded = P(0, 1, 0.03f, hand: (6, -3, 1), blade: (0, 0, 1), cape: 2, glow: 1, light: 1, aura: 1, fade: 0.85f, pulse: 0.5f);
        static readonly (Pose[] Frames, Stage[] Stages) StepBlow = Expand(StepFaded,
            (Stage.Swing, 2, P(0, 2, 0.05f, hand: (6, -3, 2), blade: (0, 0, 1), cape: 4, glow: 1, light: 1, aura: 1, fade: 0.5f, pulse: 0.8f)),
            (Stage.Strike, 1, P(3, -1, -0.04f, 0.2f, hand: (8, 0, -5), blade: (0.6f, 0, -0.8f), cape: 7, glow: 1, light: 1, aura: 1, shake: 0.6f, pulse: 1, trail: 1)),
            (Stage.Rebound, 1, P(3, -1, -0.04f, 0.2f, hand: (8, 0, -6), blade: (0.55f, 0, -0.85f), cape: 4, glow: 0.9f, light: 1, aura: 0.6f, pulse: 0.5f)),
            (Stage.Held, 3, P(3, -1, -0.03f, 0.2f, hand: (8, 0, -6), blade: (0.55f, 0, -0.85f), cape: 1, glow: 0.5f, light: 0.8f, aura: 0.3f)),
            (Stage.Pull, 2, P(1, 0, 0, 0.06f, hand: (5, 1, -9), blade: (0.8f, 0.1f, -0.6f), glow: 0.3f)),
            (Stage.Recover, 5, Rest));

        // Ice and ash: the sword hauled up and back over the helm, the body arched.
        static readonly Pose HalfRaised = P(-5, 2, 0.05f, bow: -1, hand: (-3, 0, 12), blade: (-0.45f, 0, 0.9f), cape: -2, stride: -0.5f, glow: 1, light: 1, aura: 0.9f, shake: 0.3f);
        static readonly (Pose[] Frames, Stage[] Stages) HalfBlow = Expand(HalfRaised,
            (Stage.Swing, 2, P(1, 1, 0, hand: (6, 0, 11), blade: (0.6f, 0, 0.8f), cape: 4, stride: 0.4f, glow: 1, light: 1, aura: 1, trail: 1)),
            (Stage.Swing, 2, P(7, -1, -0.04f, 0.2f, 1, hand: (12, 0, 1), blade: (1, 0, -0.1f), cape: 8, stride: 1, glow: 1, light: 1, aura: 1, trail: 1)),
            (Stage.Strike, 1, P(9, -2, -0.06f, 0.35f, 2, hand: (10, 0, -6), blade: (0.85f, 0, -0.52f), cape: 10, stride: 1, glow: 1, light: 1, aura: 1, shake: 1, pulse: 0.8f, trail: 1)),
            (Stage.Rebound, 1, P(8, -2, -0.05f, 0.35f, 2, hand: (10, 0, -6), blade: (0.85f, 0, -0.5f), cape: 5, stride: 1, glow: 0.9f, light: 1, aura: 0.6f, pulse: 0.4f)),
            (Stage.Held, 4, P(8, -2, -0.05f, 0.35f, 2, hand: (10, 0, -6), blade: (0.85f, 0, -0.5f), cape: 1, stride: 1, glow: 0.5f, light: 0.8f, aura: 0.3f)),
            (Stage.Pull, 3, P(3, 0, 0, 0.1f, hand: (6, 1, -8), blade: (0.85f, 0.1f, -0.45f), stride: 0.4f, glow: 0.3f)),
            (Stage.Recover, 5, Rest));

        // Door vow: the sword crossed high against the other's, everything shaking with the light held in.
        static readonly Pose VowCrossed = P(1, 1, 0.03f, hand: (7, -2, 8), blade: (0.6f, -0.1f, 0.78f), cape: 4, stride: 0.4f, glow: 1, light: 1, aura: 1, shake: 0.8f, pulse: 1);
        static readonly Pose VowHeld = P(1, 1, 0.03f, hand: (7, -2, 8), blade: (0.6f, -0.1f, 0.78f), cape: 3, stride: 0.4f, glow: 1, light: 1, aura: 0.8f, pulse: 0.5f);
        static readonly (Pose[] Frames, Stage[] Stages) VowBlow = Expand(VowCrossed,
            (Stage.Swing, 2, P(2, 2, 0.06f, hand: (8, -2, 9), blade: (0.6f, -0.1f, 0.78f), cape: 7, stride: 0.4f, glow: 1, light: 1, aura: 1, pulse: 1)),
            // The first beat: the hall freezes.
            (Stage.Strike, 1, P(2, 2, 0.07f, hand: (8, -2, 9), blade: (0.6f, -0.1f, 0.78f), cape: 10, stride: 0.4f, glow: 1, light: 1, aura: 1, shake: 1, pulse: 1)),
            (Stage.Rebound, 3, VowHeld),
            // The second beat: it burns.
            (Stage.Rebound, 1, P(2, 2, 0.07f, hand: (8, -2, 9), blade: (0.6f, -0.1f, 0.78f), cape: 10, stride: 0.4f, glow: 1, light: 1, aura: 1, shake: 1, pulse: 1)),
            (Stage.Rebound, 2, VowHeld),
            // Spent: the swords still crossed but sagging, the breath heaving (the opening).
            (Stage.Held, 3, P(4, -1, -0.04f, 0.2f, 3, hand: (7, -2, 5), blade: (0.65f, -0.1f, 0.7f), stride: 0.4f, glow: 0.3f, light: 0.4f)),
            (Stage.Held, 3, P(3, 0, -0.01f, 0.15f, 2, hand: (7, -2, 6), blade: (0.65f, -0.1f, 0.7f), stride: 0.4f, glow: 0.3f, light: 0.4f)),
            (Stage.Held, 3, P(4, -1, -0.04f, 0.2f, 3, hand: (7, -2, 5), blade: (0.65f, -0.1f, 0.7f), stride: 0.4f, glow: 0.2f, light: 0.4f)),
            (Stage.Pull, 3, P(2, 0, 0, 0.08f, 1, hand: (6, 0, -4), blade: (0.9f, 0, -0.2f), stride: 0.2f, glow: 0.2f)),
            (Stage.Recover, 5, Rest));

        // The frame of the vow's second beat (the burn), after StrikeFrame (the freeze).
        public static int VowSecondBeat => StrikeFrame(GateTwinsPose.VowRelease) + 4;

        static readonly Pose RoarTop = P(-4, 2, 0.06f, bow: -2, hand: (2, 2, 12), blade: (0.1f, 0.1f, 1), cape: 8, glow: 1, light: 1, aura: 1, shake: 1, pulse: 0.8f);
        public static int RoarRise => 12;

        // ---- Struck. ----

        static readonly (Pose[] Frames, Stage[] Stages) Flinch = Expand(Rest,
            (Stage.Strike, 1, P(-4, 0, -0.03f, hand: (0, 5, -9), blade: (0.6f, 0.5f, -0.3f), cape: -3, stride: -0.6f, light: 1, shake: 1)),
            (Stage.Rebound, 2, P(-3, 0, -0.02f, hand: (1, 4, -10), blade: (0.7f, 0.4f, -0.4f), cape: -1, stride: -0.4f, light: 0.9f)),
            (Stage.Recover, 3, Rest));

        // ---- Asleep, and the entrance out of it. ----

        static readonly Pose Sleeping = P(0, 0, 0, bow: 1, hand: (5, -4, -11), blade: (0, 0, -1), glow: 0, light: 0, frozen: 1);
        static readonly (Pose[] Frames, Stage[] Stages) Entrance = Wakes(false), EmberEntrance = Wakes(true);

        // The weight of Ember: deeper in the legs, further over, the cape wider.
        static Pose Heavy(Pose p, bool ember)
        {
            if (!ember) return p;
            p.Kneel *= 1.4f;
            p.Bones.Fold *= 1.5f;
            p.Bones.Roll *= 1.5f;
            p.Cape *= 1.25f;
            p.Rise -= 0.5f;
            return Legs(p, (3, 0, 0, 1 + 3 * p.Kneel, 0), (-3, 0, 0, 2 * p.Kneel, 0));
        }

        static (Pose[], Stage[]) Wakes(bool ember)
        {
            Pose H(Pose p) => Heavy(p, ember);
            return Expand(Sleeping,
                (Stage.Slow, 8, P(0, 0, 0, bow: 1, hand: (5, -4, -11), blade: (0, 0, -1), glow: 0, light: 0.2f, frozen: 1, crack: 0.5f, shake: 0.4f)),
                (Stage.Slow, 6, P(0, 0, 0, bow: 0, hand: (5, -4, -11), blade: (0, 0, -1), glow: 0.3f, light: 0.7f, frozen: 1, crack: 1, shake: 1)),
                // The shell bursts.
                (Stage.Strike, 1, H(With(P(-1, 0, 0.02f, 0.14f, hand: (4.5f, -2.5f, -8.5f), blade: (0.05f, 0, -1), cape: 6, glow: 1, light: 1, aura: 1, frozen: 0, crack: 0, shake: 1, pulse: 1, burst: 0.08f), nod: -6,
                    elbow: (-1, 4, 0)))),
                // Down into its knees with the hand on the hilt; the legs pushed straight, the elbow coming up and out first,
                // the blade past the shoulder aslant behind it, and the hand and the blade up last.
                (Stage.Slow, 1, H(With(P(1.5f, -1, -0.02f, 0.44f, 1, hand: (4, -0.5f, -9.5f), blade: (0.15f, 0.1f, -1), cape: 3, glow: 1, light: 1, aura: 1, pulse: 0.8f, burst: 0.22f), fold: 11, nod: 4, elbow: (-3, 6, 1)))),
                (Stage.Slow, 1, H(With(P(0, -0.5f, 0, 0.2f, hand: (4, 4, -6), blade: (0.72f, 0.7f, -0.25f), cape: 4, glow: 1, light: 1, aura: 1, pulse: 0.7f, burst: 0.36f), fold: 4, roll: 5, elbow: (-3.5f, 5, 4)))),
                (Stage.Slow, 1, H(With(P(-1, 1, 0.03f, 0.02f, hand: (3.5f, 4.5f, 1), blade: (0.5f, 0.75f, 0.5f), cape: 6, glow: 1, light: 1, aura: 1, pulse: 0.6f, burst: 0.5f), fold: -3, roll: 2, elbow: (-2, 6, 4)))),
                (Stage.Slow, 1, H(With(P(-2, 2, 0.045f, hand: (3, 3, 7), blade: (0.3f, 0.42f, 0.86f), cape: 7, glow: 1, light: 1, aura: 1, pulse: 0.5f, burst: 0.66f), elbow: (-1, 5, 1)))),
                (Stage.Slow, 1, With(P(-3, 2.6f, 0.06f, bow: -0.6f, hand: (2, 1.4f, 11.5f), blade: (0.1f, 0.12f, 1), cape: 6, glow: 1, light: 1, aura: 1, pulse: 0.4f, burst: 0.82f), elbow: (0, 3, 0))),
                (Stage.Slow, 1, P(-3, 2, 0.05f, bow: -1, hand: (2, 1, 12), blade: (0.15f, 0.05f, 1), cape: 5, glow: 1, light: 1, aura: 1, pulse: 0.4f, burst: 0.99f)),
                (Stage.Held, 2, P(-3, 2, 0.05f, bow: -1, hand: (2, 1, 12), blade: (0.15f, 0.05f, 1), cape: 4, glow: 1, light: 1, aura: 0.9f, shake: 0.3f)),
                // Its chin up, once, its eyes on what has come; Ember throws the last of the ash off its horns.
                (Stage.Held, 1, With(P(-3.5f, 2, 0.05f, bow: -2.6f, hand: (2, 1.4f, 11.6f), blade: (0.12f, 0.1f, 1), cape: 3, glow: 1, light: 1, aura: 0.8f), nod: ember ? -10 : -16, tilt: ember ? -12 : 0, elbow: (0, 2, 0))),
                (Stage.Held, 1, With(P(-3, 2, 0.05f, bow: -2.6f, hand: (2, 2, 11), blade: (0.08f, 0.12f, 1), cape: 3, glow: 1, light: 1, aura: 0.7f), nod: ember ? -6 : -16, tilt: ember ? 10 : 0, elbow: (-1, 4, -1))),
                // Brought down to the guard: the elbow first, then the hand, and the point over and down after them.
                (Stage.Pull, 1, H(With(P(-1, 1, 0.02f, bow: -1, hand: (4.5f, 4.5f, 5), blade: (0.25f, 0.3f, 0.92f), cape: 2, glow: 0.9f, light: 1, aura: 0.4f), nod: -4, elbow: (-1, 5, -4)))),
                (Stage.Pull, 1, H(With(P(1, 0, 0, 0.06f, hand: (8, 3, -3), blade: (0.9f, 0.3f, 0.2f), cape: 4, glow: 0.7f, light: 0.9f, trail: 1), fold: 5, roll: 4, elbow: (-2, 4, -3)))),
                (Stage.Pull, 1, H(With(P(1.5f, -0.6f, -0.01f, 0.2f, hand: (6.5f, 3, -10), blade: (0.66f, 0.2f, -0.72f), cape: 5, glow: 0.5f, light: 0.8f, trail: 0.7f), fold: 10, roll: 9, nod: -3, elbow: (-3, 3, -1)))),
                // The weight of it goes on into the shoulder that carries it, and that comes back up last.
                (Stage.Recover, 1, H(With(P(0.8f, -1.2f, -0.02f, 0.27f, hand: (4.5f, 3, -11.5f), blade: (0.4f, 0.12f, -0.92f), cape: 3, glow: 0.4f, light: 0.7f), fold: 10, roll: 14, nod: -2, tilt: -6, elbow: (-3, 2, 0)))),
                (Stage.Recover, 1, H(With(P(0.4f, -0.8f, -0.015f, 0.22f, hand: (4, 3, -11), blade: (0.38f, 0.12f, -0.92f), cape: 1, glow: 0.35f, light: 0.65f), fold: 7, roll: 12, tilt: -6, elbow: (-3.5f, 1.5f, 0)))),
                (Stage.Recover, 1, H(With(P(0, 0, 0, 0.1f, hand: (4, 3, -10), blade: (0.5f, 0.12f, -0.85f), cape: -0.5f, glow: 0.3f, light: 0.6f), fold: 4, roll: 7, tilt: -3, elbow: (-4, 1, 0)))),
                (Stage.Recover, 2, IdlePose(0, ember)));
        }

        // The frames of the entrance: the shell bursting, the sword at its highest.
        public static int EnterBurst => System.Array.IndexOf(Entrance.Stages, Stage.Strike);
        public static int EnterRaised => EnterBurst + 6;

        // ---- Down on a knee, raised again, and the fall of both. ----

        const int DownedFrames = 64;

        // Down on the knee behind, both its weight and its breath on the sword it has stuck in the floor. given: how far the
        // arm has given way under it (0 to 1).
        static Pose Knelt(float given, bool ember)
        {
            var p = Legs(With(P(1, 0, 0, 1.02f + 0.16f * given, 1, cape: -1, glow: 0, light: 0), fold: (ember ? 20 : 14) + 20 * given, roll: (ember ? 6 : 3) + 7 * given, hips: -1.5f - 1.5f * given, nod: 10 + 16 * given,
                tilt: 4 * given, elbow: (-1 - 3 * given, 3 + 4 * given, -1 - 2 * given)), (6, 0, 0, 4, 0), (-6, 0, 3, 2, 1));
            return Planted(p, ember ? 11 : 10, ember ? 3 : 0.5f, 0);
        }

        // Hanging over its own knees: both feet flat where they stood, the arm loose beside the leg, the helm at the floor.
        // Frost's sword trails behind it; Ember's has sunk down before its feet.
        static Pose Spent(bool ember) => ember
            ? Legs(With(P(0, 0, 0, 0.92f, 0, hand: (1, 4.5f, -11.5f), blade: (0.9f, 0.25f, -0.32f), cape: -1.5f, glow: 0.05f, light: 0.15f), fold: 52, roll: 8, hips: -3.5f, nod: 46, tilt: 8, elbow: (-1, 2, 0)),
                (6, 0, 0, 5, 0), (-5.5f, 0, 0, 5, 0))
            : Legs(With(P(0, 0, 0, 0.74f, 0, hand: (-0.5f, 3.5f, -12), blade: (-0.88f, 0.3f, -0.36f), cape: -2, glow: 0.05f, light: 0.15f), fold: 56, roll: 4, hips: -3, nod: 42, elbow: (0, 1.5f, 0)),
                (5, 0, 0, 5, 0), (-4.5f, 0, 0, 5, 0));
        // Broken: so many frames of going down, then so many of a breath, over and over.
        public const int BrokenFall = 8, BrokenBreath = 10;
        // And so many of getting up again before it is over, each shown so long.
        public const int BrokenRise = 7;
        public const float BrokenRiseSeconds = 0.08f;

        // The knees go first, then the breast comes down, and the helm drops once more after it.
        static Pose Breaks(int f, bool ember)
        {
            var spent = Spent(ember);
            Pose At(float kneel, float fold, float nod, float tilt, float hips, float step, (float, float, float) hand, (float, float, float) blade, float cape, float light, float shake = 0, float shove = 0) =>
                Legs(With(P(0, 0, 0, kneel * (ember ? 1.2f : 1), hand: hand, blade: blade, cape: cape, glow: light * 0.7f, light: light, shake: shake), fold, ember ? 6 : 2, shove, hips, nod, tilt, (-1, 3, 0)),
                    (5 * step, 0, 0, 1 + 5 * kneel, 0), (-4.5f * step, 0, 0, 5 * kneel, 0));
            return f switch
            {
                0 => At(0.05f, -12, -16, 0, 1, 0.8f, (-1, 6, -6), (0.5f, 0.8f, 0.1f), -4, 1, 1, -3),
                1 => At(0.34f, -6, -4, 0, -1, 1, (1, 6, -8.5f), (0.5f, 0.75f, -0.3f), -2, 0.8f),
                2 => At(0.66f, 4, 4, 0, -3, 1, (2, 5, -10), (0.3f, 0.7f, -0.55f), 2, 0.6f),
                3 => At(0.8f, 24, 4, 0, -3.5f, 1, (2, 4.5f, -11), ember ? (0.7f, 0.5f, -0.5f) : (-0.1f, 0.8f, -0.6f), 3, 0.45f),
                4 => At(0.78f, 44, 2, 0, -3.2f, 1, (1, 4, -12), ember ? (0.85f, 0.35f, -0.4f) : (-0.6f, 0.6f, -0.45f), 1, 0.35f),
                5 => At(0.76f, 55, 8, 2, -3, 1, (0, 4, -12), ember ? (0.9f, 0.25f, -0.34f) : (-0.85f, 0.35f, -0.38f), -1, 0.25f),
                6 => Mix(At(0.76f, 57, 30, 4, -3, 1, (0, 4, -12), ember ? (0.9f, 0.25f, -0.34f) : (-0.88f, 0.3f, -0.36f), -2, 0.2f), spent, 0.3f),
                _ => Nods(spent, 8),
            };
        }

        static Pose Nods(Pose p, float more)
        {
            p.Bones.Nod += more;
            return p;
        }

        // Its eyes up first, a foot braced, the back straightened over it, and the sword taken up again last.
        static Pose GetsUp(int f, bool ember)
        {
            var spent = Spent(ember);
            Pose At(float kneel, float fold, float nod, float hips, (float, float, float) hand, (float, float, float) blade, float cape, float light, float stepA, float kneeA) =>
                Legs(With(P(0, 0, 0, kneel * (ember ? 1.2f : 1), hand: hand, blade: blade, cape: cape, glow: light * 0.6f, light: light), fold, ember ? 5 : 2, 0, hips, nod, 0, (-2, 2.5f, 0)),
                    (stepA, 0, 0, kneeA, 0), (-4.5f, 0, 0, 5 * kneel, 0));
            var hangs = (spent.HandF, spent.HandR, spent.HandU);
            var trails = (spent.BladeF, spent.BladeR, spent.BladeU);
            return f switch
            {
                0 => At(0.76f, 52, 8, -3, hangs, trails, -1.5f, 0.35f, 5, 5),
                1 => At(0.76f, 48, -22, -3, hangs, trails, -1, 0.6f, 5, 5),
                2 => At(0.84f, 40, -24, -1, (1, 4, -12), trails, 0, 0.7f, 7.5f, 5.5f),
                3 => At(0.6f, 26, -14, 1, (1.5f, 4, -12), trails, 1, 0.75f, 7, 5),
                4 => At(0.3f, 10, -6, 0.5f, (2, 4, -12), (trails.BladeF * 0.8f, 0.4f, -0.6f), 2, 0.75f, 5.5f, 3),
                5 => At(0.08f, -3, -2, 0, (2.5f, 4, -11.5f), ember ? (0.7f, 0.4f, -0.6f) : (-0.2f, 0.6f, -0.8f), 1.5f, 0.7f, 4, 1),
                _ => At(0.02f, -4, 0, 0, (4, 4, -9), ember ? (0.8f, 0.3f, -0.3f) : (0.55f, 0.45f, -0.65f), 0.5f, 0.65f, 3, 0),
            };
        }

        static readonly (Pose[] Frames, Stage[] Stages) Rising = Raised(false), EmberRising = Raised(true);

        static (Pose[], Stage[]) Raised(bool ember)
        {
            var lit = Knelt(0.5f, ember);
            (lit.Glow, lit.Light, lit.Aura, lit.Shake, lit.Pulse, lit.Bones.Nod) = (1, 1, 1, 0.6f, 1, -12);
            return Expand(Knelt(1, ember),
                (Stage.Slow, 3, lit),
                (Stage.Slow, 5, With(P(-1, 1, 0.04f, 0.2f, hand: (4, 1, 4), blade: (0.2f, 0, 0.95f), cape: 4, stride: 0.2f, glow: 1, light: 1, aura: 1, pulse: 0.8f, trail: 0.5f), elbow: (-1, 4, 2))),
                (Stage.Slow, 3, P(-2, 2, 0.05f, bow: -1, hand: (2, 1, 12), blade: (0.1f, 0.05f, 1), cape: 5, glow: 1, light: 1, aura: 1, pulse: 0.5f)),
                (Stage.Held, 3, P(-2, 2, 0.05f, bow: -1, hand: (2, 1, 12), blade: (0.1f, 0.05f, 1), cape: 3, glow: 1, light: 1, aura: 0.6f, shake: 0.4f)),
                (Stage.Pull, 3, P(1, 0, 0, hand: (8, 2, 0), blade: (0.95f, 0.15f, -0.15f), cape: 2, glow: 0.6f, light: 0.8f, trail: 0.8f)),
                (Stage.Recover, 4, Rest));
        }

        public static int ReviveStand => 3 + 5;

        static readonly (Pose[] Frames, Stage[] Stages) Fall = Falls(false), EmberFall = Falls(true);

        // Its knees go and it is caught on the sword it drives into the floor; the arm gives way; down on its haunches, the
        // breast after them, the hand off the hilt and the sword gone over from where its point stands; the helm down under
        // one shoulder; then the light out, the body gone to ice or ash and crumbling from the horns down.
        static (Pose[], Stage[]) Falls(bool ember)
        {
            float far = ember ? 11 : 10, aside = ember ? 3 : 0.5f;
            Pose Lit(Pose p, float glow, float light, float shake = 0, float cape = 0, float pool = 0)
            {
                (p.Glow, p.Light, p.Shake, p.Cape, p.Bones.Pool) = (glow, light, shake, cape, pool);
                return p;
            }
            var hit = Legs(With(P(-3, 0.5f, 0.02f, 0.1f, hand: (0, 5, -8), blade: (0.6f, 0.6f, -0.3f), cape: -4, glow: 1, light: 1, shake: 1), fold: -9, roll: -8, shove: -2, nod: -14, elbow: (-2, 4, 0)), (4, 0, 0, 1, 0), (-4, 0, 0, 2, 0));
            var buckled = Planted(Legs(With(P(0, 0, 0, 0.62f, cape: 2, glow: 0.7f, light: 0.8f, shake: 0.4f), fold: 6, hips: -2, nod: 4, elbow: (-1, 4, 1)), (6, 0, 0, 5, 0), (-5, 0, 2, 6, 0.2f)), far, aside, 0);
            var gives = Knelt(1, ember);
            gives.Kneel = 1.32f;
            (gives.Bones.Fold, gives.Bones.Nod, gives.Bones.Hips) = (38, 24, -4);
            // Sat back on its heels: the haunches on the floor.
            Pose Sat(float fold, float roll, float nod, float tilt, float over, float loose, (float, float, float) hand) =>
                Planted(Legs(With(P(0, 0, 0, 1.72f, 0, hand: hand, blade: (0, 0, -1)), fold, roll, 0, ember ? -5 : -4, nod, tilt, (1, 3, 0)), (7, 0, 0, 5, 0.9f), (-5, 0, 3, 3, 1)), far, aside, over, loose);
            var down = Sat(46, 9, 22, 4, 0.12f, 0.15f, (9, 2, -6));
            var chest = Sat(ember ? 70 : 66, ember ? 20 : 14, 22, 8, 1, 1, (7, 5, -9));
            var still = Sat(ember ? 76 : 72, ember ? 26 : 20, 34, ember ? 34 : 30, 1, 1, (6, 6, -10));
            var gone = Lit(still, 0, 0, pool: 1);
            gone.Frozen = 1;
            var heap = gone;
            heap.Crumble = 0.85f;
            return Expand(Rest,
                (Stage.Strike, 1, hit),
                (Stage.Slow, 3, buckled),
                (Stage.Slow, 3, Lit(Knelt(0.1f, ember), 0.6f, 0.7f, 0.2f, -1)),
                (Stage.Slow, 2, Lit(Knelt(0.35f, ember), 0.6f, 0.6f, 0.4f, -1)),
                (Stage.Slow, 4, Lit(gives, 0.5f, 0.5f, 0, 1)),
                (Stage.Slow, 1, Lit(down, 0.5f, 0.45f, 0.5f, 2, 0.35f)),
                (Stage.Slow, 5, Lit(chest, 0.35f, 0.25f, 0, 1, 0.8f)),
                (Stage.Slow, 3, Lit(still, 0.15f, 0.1f, 0, 0, 1)),
                (Stage.Slow, 3, gone),
                (Stage.Slow, 12, heap));
        }

        // The frames of the fall: its haunches on the floor, the light gone out.
        public static int FallKnelt => 1 + 4 + 8;
        public static int FallDark => FallKnelt + 6 + 6;

        static (Pose[] Frames, Stage[] Stages)? BlowOf(GateTwinsPose pose) => pose switch
        {
            GateTwinsPose.LanceThrust => LanceBlow,
            GateTwinsPose.RushSlide => RushBlow,
            GateTwinsPose.SweepCut => SweepBlow,
            GateTwinsPose.ShardPlant => ShardBlow,
            GateTwinsPose.MirrorBeam => MirrorBlow,
            GateTwinsPose.SpiralWhirl => SpiralBlow,
            GateTwinsPose.WallSwing => WallBlow,
            GateTwinsPose.CinderFall => CinderBlow,
            GateTwinsPose.CordBind => CordBlow,
            GateTwinsPose.StepAppear => StepBlow,
            GateTwinsPose.HalfCleave => HalfBlow,
            GateTwinsPose.VowRelease => VowBlow,
            GateTwinsPose.Hurt => Flinch,
            GateTwinsPose.Enter => Entrance,
            GateTwinsPose.Revive => Rising,
            GateTwinsPose.Die => Fall,
            _ => null,
        };

        static Stage[] StagesOf(GateTwinsPose pose) => BlowOf(pose)?.Stages;

        // How many frames a pose has. A wind-up's frames are spread over its warning's time by whoever plays it; a
        // blow's (and Hurt, Enter, Revive, Die) each have their own time (FrameSeconds); Idle and Walk loop; Downed's
        // are the whole wait to be revived (FrameAt with the share of the wait that has passed).
        public static int FramesOf(GateTwinsPose pose) => pose switch
        {
            GateTwinsPose.Idle => IdleFrames,
            GateTwinsPose.Walk => WalkFrames,
            GateTwinsPose.Slide => 4,
            GateTwinsPose.VowTurn => 8,
            GateTwinsPose.Wince => WinceFrames,
            GateTwinsPose.Asleep => 8,
            GateTwinsPose.Downed => DownedFrames,
            GateTwinsPose.Broken => BrokenFall + BrokenBreath + BrokenRise,
            GateTwinsPose.Turn => TurnFrames,
            GateTwinsPose.Roar => RoarRise + 4,
            GateTwinsPose.LanceAim => 12,
            GateTwinsPose.RushCrouch => 12,
            GateTwinsPose.SweepBack => 10,
            GateTwinsPose.ShardRaise => 14,
            GateTwinsPose.MirrorAim => 30,
            GateTwinsPose.SpiralLift => 12,
            GateTwinsPose.WallBack => 14,
            GateTwinsPose.CinderLift => 14,
            GateTwinsPose.CordAim => 12,
            GateTwinsPose.StepFade => 12,
            GateTwinsPose.HalfRaise => 14,
            GateTwinsPose.VowCross => 34,
            _ => BlowOf(pose)?.Frames.Length ?? 4,
        };

        // How long a blow's frame is shown (seconds); 0 for a pose without its own time.
        public static float FrameSeconds(GateTwinsPose pose, int frame)
        {
            var stages = StagesOf(pose);
            return stages == null ? 0 : StageSeconds(stages[System.Math.Max(0, System.Math.Min(stages.Length - 1, frame))]);
        }

        // How long a blow takes from its first frame to its last (seconds); 0 for a pose without its own time.
        public static float Seconds(GateTwinsPose pose)
        {
            var stages = StagesOf(pose);
            float sum = 0;
            if (stages != null)
                foreach (var stage in stages) sum += StageSeconds(stage);
            return sum;
        }

        // The frame a share of the way (0 to 1) through a pose: by frame count for a wind-up, a loop and Downed, by
        // the frames' own times for a blow.
        public static int FrameAt(GateTwinsPose pose, float progress)
        {
            int count = FramesOf(pose);
            progress = System.Math.Max(0, System.Math.Min(1, progress));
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

        public static bool Swinging(GateTwinsPose pose, int frame)
        {
            var stages = StagesOf(pose);
            return stages != null && frame >= 0 && frame < stages.Length && (stages[frame] == Stage.Swing || stages[frame] == Stage.Strike || stages[frame] == Stage.Whirl);
        }

        // The blow landing and thrown back off what it hit.
        public static bool Landing(GateTwinsPose pose, int frame)
        {
            var stages = StagesOf(pose);
            return stages != null && frame >= 0 && frame < stages.Length && (stages[frame] == Stage.Swing || stages[frame] == Stage.Strike || stages[frame] == Stage.Rebound || stages[frame] == Stage.Whirl);
        }

        // The frame a blow lands on (-1 for a pose that is no blow).
        public static int StrikeFrame(GateTwinsPose pose) => System.Array.IndexOf(StagesOf(pose) ?? new Stage[0], Stage.Strike);

        // The wind-up that comes before each blow.
        public static GateTwinsPose WindUpOf(GateTwinsPose blow) => blow switch
        {
            GateTwinsPose.LanceThrust => GateTwinsPose.LanceAim,
            GateTwinsPose.RushSlide => GateTwinsPose.RushCrouch,
            GateTwinsPose.SweepCut => GateTwinsPose.SweepBack,
            GateTwinsPose.ShardPlant => GateTwinsPose.ShardRaise,
            GateTwinsPose.MirrorBeam => GateTwinsPose.MirrorAim,
            GateTwinsPose.SpiralWhirl => GateTwinsPose.SpiralLift,
            GateTwinsPose.WallSwing => GateTwinsPose.WallBack,
            GateTwinsPose.CinderFall => GateTwinsPose.CinderLift,
            GateTwinsPose.CordBind => GateTwinsPose.CordAim,
            GateTwinsPose.StepAppear => GateTwinsPose.StepFade,
            GateTwinsPose.HalfCleave => GateTwinsPose.HalfRaise,
            GateTwinsPose.VowRelease => GateTwinsPose.VowCross,
            _ => GateTwinsPose.SweepBack,
        };

        // The wind-up and the blow of an attack of the sheet (gate_twins and gate_twins_ember); false for an id it
        // does not know.
        public static bool PosesOf(string attack, out GateTwinsPose windUp, out GateTwinsPose blow)
        {
            blow = attack switch
            {
                "ice_lance" => GateTwinsPose.LanceThrust,
                "frost_rush" => GateTwinsPose.RushSlide,
                "frost_sweep" => GateTwinsPose.SweepCut,
                "ember_sweep" => GateTwinsPose.SweepCut,
                "ice_shard" => GateTwinsPose.ShardPlant,
                "frost_mirror" => GateTwinsPose.MirrorBeam,
                "ember_spiral" => GateTwinsPose.SpiralWhirl,
                "fire_wall" => GateTwinsPose.WallSwing,
                "cinder_fall" => GateTwinsPose.CinderFall,
                "bound_cord" => GateTwinsPose.CordBind,
                "mirror_step" => GateTwinsPose.StepAppear,
                "ice_and_ash" => GateTwinsPose.HalfCleave,
                "door_vow" => GateTwinsPose.VowRelease,
                _ => GateTwinsPose.Idle,
            };
            windUp = WindUpOf(blow);
            return blow != GateTwinsPose.Idle;
        }

        static Pose PoseOf(GateTwinsPose pose, int frame, bool ember)
        {
            if (frame >= JointBase) return JointPose(frame, ember);
            int count = FramesOf(pose);
            int f = ((frame % count) + count) % count;
            float t = count > 1 ? f / (float)(count - 1) : 0;
            float cycle = f / (float)count * 2 * (float)System.Math.PI;
            float s = (float)System.Math.Sin(cycle), c = (float)System.Math.Cos(cycle);
            switch (pose)
            {
                case GateTwinsPose.Idle:
                    return IdlePose(f, ember);
                case GateTwinsPose.Walk:
                {
                    // The helm a view on, where it has seen it has to go while this step is not yet over.
                    var step = WalkPose(f, ember);
                    step.Bones.Look = frame / WalkFrames == 1 ? 1 : frame / WalkFrames == 2 ? -1 : 0;
                    return step;
                }
                case GateTwinsPose.Turn:
                    return TurnPose(f, ember);
                case GateTwinsPose.Slide:
                    return SlidePose(f);
                case GateTwinsPose.VowTurn:
                    return VowTurnPose(f, ember);
                case GateTwinsPose.Wince:
                    return WincePose(f, ember);
                case GateTwinsPose.Roar:
                    if (f < RoarRise)
                        return Keys(f / (float)RoarRise, (0, Rest), (0.45f, P(3, -1, -0.04f, 0.2f, 2, hand: (4, 3, -8), blade: (0.7f, 0.3f, -0.6f), glow: 0.6f, light: 0.9f, aura: 0.4f)),
                            (1, RoarTop));
                    return P(-4, 2 + 0.5f * s, 0.06f, bow: -2, hand: (2, 2, 12), blade: (0.1f + 0.05f * c, 0.1f, 1), cape: 8 + 2 * s, glow: 1, light: 1, aura: 1, shake: 1, pulse: 0.8f);
                case GateTwinsPose.Asleep:
                    return Sleeping;
                case GateTwinsPose.Downed:
                {
                    // The wait to be raised: the beats come quicker and the light of each reaches further.
                    float beats = t * (5 + 9 * t);
                    float beat = (float)System.Math.Pow(System.Math.Max(0, System.Math.Sin(beats * 2 * System.Math.PI - 1.2f)), 2);
                    // And all that while the arm it leans on gives.
                    var down = Knelt(Smooth(t) * 0.9f + 0.05f * (float)System.Math.Sin(t * 60), ember);
                    down.Pulse = (0.12f + 0.88f * t) * beat;
                    down.Light = (0.1f + 0.6f * t) * beat;
                    down.Glow = 0.7f * t * beat;
                    down.Rise = 0.8f * t * beat;
                    down.Bow = 1 - 1.5f * t * beat;
                    return down;
                }
                case GateTwinsPose.Broken:
                {
                    if (f < BrokenFall) return Breaks(f, ember);
                    if (f >= BrokenFall + BrokenBreath) return GetsUp(f - BrokenFall - BrokenBreath, ember);
                    // Shoulders heaving, slower going out than coming in; the helm swings with them, late.
                    float round = (f - BrokenFall) / (float)BrokenBreath * 2 * (float)System.Math.PI, breath = 0.5f - 0.5f * (float)System.Math.Cos(round);
                    var spent = Spent(ember);
                    spent.Bones.Fold -= (ember ? 9 : 6) * breath;
                    spent.Kneel -= (ember ? 0.06f : 0.03f) * breath;
                    spent.Bones.Nod += 4 * (float)System.Math.Cos(round - 0.9f);
                    spent.Light += 0.12f * breath;
                    return spent;
                }
                case GateTwinsPose.LanceAim:
                    return Tense(Keys(t, (0, Rest), (0.18f, Gathers(2.5f, ember)), (0.45f, P(-2, 0, 0, hand: (-1, 4, -4), blade: (1, 0.1f, -0.2f), stride: -0.3f, glow: 0.5f, light: 0.8f, aura: 0.3f)), (0.85f, LanceAimed), (1, LanceAimed)), t, f, ember);
                case GateTwinsPose.RushCrouch:
                    return Tense(Keys(t, (0, Rest), (0.18f, Gathers(-2f, ember)), (0.45f, P(2, 0, -0.02f, 0.2f, hand: (0, 4, -9), blade: (0.1f, 0.5f, -0.6f), stride: 0.3f, glow: 0.4f, light: 0.8f, aura: 0.4f)), (0.85f, RushCrouched), (1, RushCrouched)), t, f, ember);
                case GateTwinsPose.SweepBack:
                    return Tense(Keys(t, (0, Rest), (0.18f, Gathers(1.5f, ember)), (0.52f, P(-1, 0, 0, hand: (1, 8, -5), blade: (0.3f, 0.9f, -0.25f), stride: -0.2f, glow: 0.5f, light: 0.8f)), (0.85f, SweepWound), (1, SweepWound)), t, f, ember);
                case GateTwinsPose.ShardRaise:
                    return Tense(Keys(t, (0, Rest), (0.18f, Gathers(2f, ember)), (0.5f, P(0, 1, 0.02f, hand: (7, 0, 0), blade: (0.7f, 0, -0.7f), glow: 0.5f, light: 0.8f, aura: 0.3f)), (0.85f, ShardRaised), (1, ShardRaised)), t, f, ember);
                case GateTwinsPose.MirrorAim:
                {
                    // The sword brought up level, then held while the light gathers: the shake and the halo grow.
                    var aimed = MirrorAimed;
                    aimed.Shake = 0.8f * t;
                    aimed.Pulse = 0.3f + 0.7f * t * (0.7f + 0.3f * (f & 1));
                    return Tense(Keys(t, (0, Rest), (0.08f, Gathers(2f, ember)), (0.2f, P(0, 0, 0, hand: (7, 1, -3), blade: (0.95f, 0, -0.2f), glow: 0.4f, light: 0.8f, aura: 0.3f)),
                        (0.4f, P(-2, 1, 0.03f, hand: (6, 0, 3), blade: (1, 0, 0.06f), cape: 2, stride: -0.3f, glow: 0.7f, light: 1, aura: 0.6f, pulse: 0.3f)), (1, aimed)), t, f, ember);
                }
                case GateTwinsPose.SpiralLift:
                    return Tense(Keys(t, (0, Rest), (0.18f, Gathers(1.5f, ember)), (0.54f, P(0, 0, 0, hand: (6, 1, 2), blade: (0.9f, 0.1f, 0.3f), glow: 0.5f, light: 0.8f, aura: 0.3f)), (0.85f, SpiralLifted), (1, SpiralLifted)), t, f, ember);
                case GateTwinsPose.WallBack:
                    return Tense(Keys(t, (0, Rest), (0.18f, Gathers(2.5f, ember)), (0.45f, P(-2, 0, 0, hand: (0, 8, -2), blade: (0.1f, 0.95f, 0.1f), stride: -0.3f, glow: 0.5f, light: 0.8f, aura: 0.3f)), (0.85f, WallWound), (1, WallWound)), t, f, ember);
                case GateTwinsPose.CinderLift:
                    return Tense(Keys(t, (0, Rest), (0.18f, Gathers(2f, ember)), (0.54f, P(0, 1, 0.02f, hand: (6, 0, 3), blade: (0.6f, 0, 0.7f), glow: 0.5f, light: 0.8f, aura: 0.4f)), (0.85f, CinderLifted), (1, CinderLifted)), t, f, ember);
                case GateTwinsPose.CordAim:
                    return Tense(Keys(t, (0, Rest), (0.18f, Gathers(-1.5f, ember)), (0.5f, P(0, 0, 0, hand: (6, 1, -4), blade: (0.95f, 0.05f, -0.2f), stride: 0.3f, glow: 0.5f, light: 0.8f, aura: 0.3f)), (0.85f, CordAimed), (1, CordAimed)), t, f, ember);
                case GateTwinsPose.StepFade:
                    return Tense(Keys(t, (0, Rest), (0.18f, Gathers(1f, ember)), (0.5f, P(0, 1, 0.02f, hand: (6, -2, -3), blade: (0.3f, 0, 0.95f), glow: 0.7f, light: 1, aura: 0.5f)),
                        (0.7f, P(0, 1, 0.03f, hand: (6, -3, 1), blade: (0, 0, 1), cape: 2, glow: 1, light: 1, aura: 1, pulse: 0.4f)), (1, StepFaded)), t, f, ember);
                case GateTwinsPose.HalfRaise:
                    return Tense(Keys(t, (0, Rest), (0.18f, Gathers(2.5f, ember)), (0.58f, P(-1, 1, 0.02f, hand: (5, 0, 6), blade: (0.5f, 0, 0.85f), glow: 0.5f, light: 0.8f, aura: 0.4f)), (0.85f, HalfRaised), (1, HalfRaised)), t, f, ember);
                case GateTwinsPose.VowCross:
                {
                    var crossed = VowCrossed;
                    crossed.Shake = 0.2f + 0.8f * t;
                    crossed.Pulse = 0.3f + 0.7f * t * (0.6f + 0.4f * (f & 1));
                    return Tense(Keys(t, (0, Rest), (0.08f, Gathers(-1.5f, ember)), (0.2f, P(1, 0, 0, hand: (7, 0, -2), blade: (0.9f, 0, 0.3f), stride: 0.4f, glow: 0.4f, light: 0.8f, aura: 0.3f)),
                        (0.4f, P(1, 1, 0.03f, hand: (7, -2, 8), blade: (0.6f, -0.1f, 0.78f), cape: 2, stride: 0.4f, glow: 0.7f, light: 1, aura: 0.6f, pulse: 0.3f)), (1, crossed)), t, f, ember);
                }
                default:
                {
                    var blow = BlowOf(pose);
                    if (ember && pose == GateTwinsPose.Enter) blow = EmberEntrance;
                    else if (ember && pose == GateTwinsPose.Revive) blow = EmberRising;
                    else if (ember && pose == GateTwinsPose.Die) blow = EmberFall;
                    return blow == null ? Rest : blow.Value.Frames[f];
                }
            }
        }

        // ---- Drawing. ----

        // A frame of a pose, facing right (ember: false Frost, true Ember). 96 by 96; the feet stand at the middle
        // column (x 48) on the row Height - Floor - 1. From the second phase the eye slit and the seams burn brighter
        // and cold mist or sparks never leave it.
        public static PixelImage Draw(BossView view, GateTwinsPose pose, int frame, bool ember, int phase = 1) => Render(view, pose, frame, ember, phase, out _);

        // The same by a share of the way (0 to 1) through the pose (FrameAt).
        public static PixelImage Draw(BossView view, GateTwinsPose pose, float progress, bool ember, int phase = 1) => Render(view, pose, FrameAt(pose, progress), ember, phase, out _);

        // Where the helm, the sword hand, the sword's point and the body's edges are in a frame (picture pixels, facing
        // right): for hanging the cord, the lance and the beam on the sword's point, and for the preview's check that
        // nothing jumps from one frame to the next.
        public struct Joints
        {
            public float HeadX, HeadY, HandX, HandY, TipX, TipY;
            public int Top, Bottom, Left, Right;
        }

        public static Joints JointsOf(BossView view, GateTwinsPose pose, int frame, bool ember)
        {
            Render(view, pose, frame, ember, 1, out var joints);
            return joints;
        }

        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

        static readonly Rgba[] FrostPlate = { new Rgba(10, 16, 30), new Rgba(36, 56, 92), new Rgba(88, 124, 168), new Rgba(158, 194, 224), new Rgba(234, 245, 252) };
        static readonly Rgba[] FrostCape = { new Rgba(8, 14, 32), new Rgba(20, 38, 78), new Rgba(46, 82, 132), new Rgba(104, 150, 194), new Rgba(178, 212, 236) };
        static readonly Rgba[] EmberPlate = { new Rgba(8, 5, 7), new Rgba(24, 17, 21), new Rgba(48, 36, 40), new Rgba(88, 68, 68), new Rgba(160, 130, 116) };
        static readonly Rgba[] EmberCape = { new Rgba(16, 4, 6), new Rgba(56, 12, 10), new Rgba(112, 26, 14), new Rgba(176, 58, 22), new Rgba(232, 122, 44) };

        // The colours of each twin's cold or fire: the brightest, the plain and the deep.
        public static Rgba Bright(bool ember) => ember ? new Rgba(255, 238, 156) : new Rgba(228, 248, 255);
        public static Rgba Plain(bool ember) => ember ? new Rgba(255, 138, 34) : new Rgba(110, 196, 240);
        public static Rgba Deep(bool ember) => ember ? new Rgba(170, 44, 14) : new Rgba(40, 96, 170);

        static Rgba Shade(Rgba[] ramp, float l)
        {
            l = Clamp01(l) * (ramp.Length - 1);
            int i = System.Math.Min(ramp.Length - 2, (int)l);
            return ramp[i].Mix(ramp[i + 1], l - i);
        }

        // Where a pixel of the view's picture goes in a pose (canvas pixels). The cape's own drift is given apart
        // (capeShift), so the cape can be drawn stretched over the gap it leaves.
        static void Map(ViewData d, in Pose p, int frame, Part part, float x, float y, out float cx, out float cy, out float capeShift)
        {
            if (p.Bones.Any)
            {
                MapJointed(d, p, frame, part, x, y, d.HeadX, d.HeadY, out cx, out cy, out capeShift);
                return;
            }
            float h = d.Foot - y, full = d.Foot - d.Top, w = Clamp01(h / full);
            float hip = d.Foot - d.Hip;
            float legs = 1 - 0.5f * p.Kneel;
            float up = h <= hip ? h * legs * (1 + p.Squash) + p.Rise * (h / hip) : hip * legs * (1 + p.Squash) + (h - hip) * (1 + p.Squash) + p.Rise;
            up += p.Lift;
            float dx = p.Lean * 1.6f * (float)System.Math.Pow(w, 1.3) * d.AheadX;
            up -= p.Lean * w * d.AheadY * 0.45f;
            capeShift = 0;
            if (part == Part.LegA || part == Part.LegB)
            {
                float low = 1 - Clamp01(h / hip);
                float s = part == Part.LegA ? p.Stride : -p.Stride;
                dx += s * 5f * low * d.AheadX;
                up += System.Math.Max(0, s) * low * (1.2f + System.Math.Abs(d.AheadY)) * (1 - p.Plant);
            }
            else if (part == Part.Head || part == Part.Eye)
            {
                dx += p.Bow * 0.6f * d.AheadX;
                up -= p.Bow * (0.5f + 0.5f * System.Math.Abs(d.AheadY));
            }
            else if (part == Part.Cape)
            {
                float low = Clamp01((y - d.CapeTop) / (d.CapeBottom - d.CapeTop));
                float still = 1 - Clamp01(p.Frozen * 2);
                capeShift = -p.Cape * (float)System.Math.Pow(low, 1.5) * d.AheadX
                    + still * (float)System.Math.Sin(frame * 0.9f + y * 0.45f) * low * (0.5f + System.Math.Abs(p.Cape) * 0.12f);
                up += p.Cape * 0.25f * low * d.AheadY;
            }
            // Shaken from the feet up: they stay where they stand.
            if (p.Shake > 0.3f) dx += ((int)(PixelNoise.Hash(frame, 3, 91) % 3) - 1) * System.Math.Min(1, w * 3);
            cx = Width / 2 + (x - d.Middle) + dx;
            cy = GroundRow - up;
        }

        static int Round(float v) => (int)System.Math.Floor(v + 0.5f);

        static void Line(PixelImage image, float x0, float y0, float x1, float y1, Rgba color, int thick = 1, float nx = 0, float ny = 0)
        {
            int steps = (int)System.Math.Ceiling(System.Math.Max(System.Math.Abs(x1 - x0), System.Math.Abs(y1 - y0))) * 2 + 1;
            for (int i = 0; i <= steps; i++)
            {
                float u = i / (float)steps;
                float x = x0 + (x1 - x0) * u, y = y0 + (y1 - y0) * u;
                for (int k = 0; k < thick; k++)
                {
                    float o = k - (thick - 1) * 0.5f;
                    int px = Round(x + nx * o), py = Round(y + ny * o);
                    if (!image.Inside(px, py)) continue;
                    if (color.A == 255) image[px, py] = color;
                    else image.Blend(px, py, color);
                }
            }
        }

        // A ring of the colour round everything drawn, in place.
        static void Outline(PixelImage image, Rgba color)
        {
            var set = new bool[image.Width, image.Height];
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++) set[x, y] = image[x, y].A > 0;
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    if (set[x, y]) continue;
                    if (x > 0 && set[x - 1, y] || x < image.Width - 1 && set[x + 1, y] || y > 0 && set[x, y - 1] || y < image.Height - 1 && set[x, y + 1]) image[x, y] = color;
                }
        }

        static void Over(PixelImage under, PixelImage top)
        {
            for (int y = 0; y < top.Height; y++)
                for (int x = 0; x < top.Width; x++)
                {
                    var c = top[x, y];
                    if (c.A == 255) under[x, y] = c;
                    else if (c.A > 0) under.Blend(x, y, c);
                }
        }

        // The sword hand and the blade's point in a pose (canvas pixels), and whether the sword is behind the body.
        static void Sword(ViewData d, in Pose p, int frame, out float sx, out float sy, out float hx, out float hy, out float tx, out float ty, out bool behind)
        {
            InHand(d, p, frame, out sx, out sy, out hx, out hy, out tx, out ty, out behind);
            if (p.Bones.Stood > 0) Stands(d, p, ref hx, ref hy, ref tx, ref ty, ref behind);
        }

        static void InHand(ViewData d, in Pose p, int frame, out float sx, out float sy, out float hx, out float hy, out float tx, out float ty, out bool behind)
        {
            Map(d, p, frame, Part.Body, d.ShoulderX, d.ShoulderY, out sx, out sy, out _);
            double spin = p.Spin * System.Math.PI / 180;
            float cs = (float)System.Math.Cos(spin), sn = (float)System.Math.Sin(spin);
            float hf = p.HandF * cs - p.HandR * sn, hr = p.HandF * sn + p.HandR * cs, hu = p.HandU;
            float length = (float)System.Math.Sqrt(hf * hf + hr * hr + hu * hu);
            if (length > ArmReach)
            {
                hf *= ArmReach / length;
                hr *= ArmReach / length;
                hu *= ArmReach / length;
            }
            float bf = p.BladeF * cs - p.BladeR * sn, br = p.BladeF * sn + p.BladeR * cs, bu = p.BladeU;
            float bl = (float)System.Math.Sqrt(bf * bf + br * br + bu * bu);
            if (bl < 0.001f) bl = 1;
            bf /= bl;
            br /= bl;
            bu /= bl;
            hx = sx + hf * d.AheadX + hr * d.RightX;
            float handDeep = hf * d.AheadY + hr * d.RightY;
            hy = sy + handDeep * 0.5f - hu;
            float bx = bf * d.AheadX + br * d.RightX, bladeDeep = bf * d.AheadY + br * d.RightY, by = bladeDeep * 0.5f - bu;
            // A blade pointed at the eye or away would all but vanish: it keeps a third of its length.
            float seen = (float)System.Math.Sqrt(bx * bx + by * by);
            if (seen < 0.34f)
            {
                float k = 0.34f / System.Math.Max(0.01f, seen);
                if (seen < 0.01f)
                {
                    bx = 0;
                    by = bladeDeep >= 0 ? 0.34f : -0.34f;
                }
                else
                {
                    bx *= k;
                    by *= k;
                }
            }
            tx = hx + bx * SwordLength;
            ty = hy + by * SwordLength;
            behind = handDeep + bladeDeep * 6 < -3;
            // Let go as the body crumbles: the sword comes down to lie on the heap.
            if (p.Crumble > 0 && p.Bones.Stood <= 0)
            {
                float fall = System.Math.Min(p.Crumble * 26, System.Math.Max(0, GroundRow - 2 - hy));
                hy += fall;
                ty = System.Math.Min(GroundRow - 1, ty + fall);
            }
        }

        static void DrawSword(PixelImage layer, ViewData d, in Pose p, in Pose before, int frame, bool ember, Rgba[] plate, bool flip)
        {
            Sword(d, p, frame, out float sx, out float sy, out float hx, out float hy, out float tx, out float ty, out _);
            float dx = tx - hx, dy = ty - hy, len = System.Math.Max(0.01f, (float)System.Math.Sqrt(dx * dx + dy * dy));
            float ux = dx / len, uy = dy / len, nx = -uy, ny = ux;
            float lit = Clamp01(p.Glow);
            var dull = ember ? new Rgba(96, 74, 70) : new Rgba(126, 146, 166);
            var dullEdge = ember ? new Rgba(52, 38, 38) : new Rgba(62, 78, 100);
            var core = dull.Mix(Bright(ember), lit);
            var edge = dullEdge.Mix(Plain(ember), lit);
            if (p.Frozen > 0.5f)
            {
                core = ember ? new Rgba(120, 112, 108) : new Rgba(196, 226, 244);
                edge = ember ? new Rgba(70, 64, 62) : new Rgba(120, 168, 206);
            }
            float keep = p.Crumble > 0.15f ? 0.3f : 1;
            // The smear the blade leaves behind a cut: from where it was a frame before.
            if (p.Trail > 0.05f)
            {
                Sword(d, before, frame - 1, out _, out _, out float ohx, out float ohy, out float otx, out float oty, out _);
                for (int i = 1; i <= 7; i++)
                {
                    float u = i / 8f;
                    float ax = ohx + (hx - ohx) * u, ay = ohy + (hy - ohy) * u, bx = otx + (tx - otx) * u, by = oty + (ty - oty) * u;
                    Line(layer, ax + (bx - ax) * 0.45f, ay + (by - ay) * 0.45f, bx, by, Plain(ember).Mix(Bright(ember), u).WithAlpha((int)(190 * p.Trail * u)), 2, nx, ny);
                }
            }
            // The arm: from the shoulder to the hand, in the plate's colours, the gauntlet at its end.
            bool jointed = p.Bones.Any;
            float palmX = hx, palmY = hy;
            if (jointed) Palm(d, p, frame, ref palmX, ref palmY);
            float armX = palmX - sx, armY = palmY - sy, armLength = System.Math.Max(0.01f, (float)System.Math.Sqrt(armX * armX + armY * armY));
            float anx = -armY / armLength, any = armX / armLength;
            var arm = Shade(plate, 0.42f);
            var armDark = Shade(plate, 0.22f);
            if (p.Frozen > 0.5f) (arm, armDark) = ember ? (new Rgba(104, 98, 96), new Rgba(66, 60, 60)) : (new Rgba(150, 190, 220), new Rgba(96, 140, 184));
            bool plated = Traits != PlateWork.Trait.None, shelled = p.Frozen > 0.5f;
            if (keep > 0.4f)
            {
                if (jointed) BentArm(layer, d, p, sx, sy, palmX, palmY, arm, armDark, plated, ember, flip, shelled);
                else
                {
                    Line(layer, sx, sy, hx, hy, armDark, 4, anx, any);
                    Line(layer, sx - anx * 0.5f, sy - any * 0.5f - 0.5f, hx - anx * 0.5f, hy - any * 0.5f - 0.5f, arm, 2, anx, any);
                    if (plated)
                    {
                        // Finished: the same pixels, each by where it lies in the arm (GateTwinsArt.Plate.cs).
                        float aux = armX / armLength, auy = armY / armLength;
                        LineBy(layer, sx, sy, hx, hy, 4, anx, any, (at, across) => ArmAt(at, armLength, System.Math.Max(-1, System.Math.Min(1, across / 1.8f)), aux, auy, ember, flip, shelled));
                        LineBy(layer, sx - anx * 0.5f, sy - any * 0.5f - 0.5f, hx - anx * 0.5f, hy - any * 0.5f - 0.5f, 2, anx, any, (at, across) => ArmAt(at, armLength, System.Math.Max(-1, System.Math.Min(1, (across - 0.5f) / 1.8f)), aux, auy, ember, flip, shelled));
                    }
                }
                var glove = Shade(plate, 0.62f);
                for (int gy = -1; gy <= 1; gy++)
                    for (int gx = -1; gx <= 1; gx++)
                        if (layer.Inside(Round(palmX) + gx, Round(palmY) + gy)) layer[Round(palmX) + gx, Round(palmY) + gy] = plated && gy == 1 ? armDark : plated && gy == 0 && gx == 0 ? arm.Mix(armDark, 0.5f) : (plated && flip ? gy - gx : gx + gy) < 0 ? glove : arm;
            }
            // The blade, two wide, its point one; the guard across it by the hand, the pommel behind.
            float tipKeep = len;
            if (tipKeep > 4)
            {
                Line(layer, hx + ux * 2, hy + uy * 2, hx + ux * (tipKeep - 2), hy + uy * (tipKeep - 2), edge, 3, nx, ny);
                Line(layer, hx + ux * 2, hy + uy * 2, hx + ux * tipKeep, hy + uy * tipKeep, core, 1);
                Line(layer, hx + ux * (tipKeep - 2), hy + uy * (tipKeep - 2), hx + ux * tipKeep, hy + uy * tipKeep, edge.Mix(core, 0.5f), 1);
                Line(layer, hx + ux * 3, hy + uy * 3, hx + ux * (tipKeep - 3), hy + uy * (tipKeep - 3), core, 1);
                if (plated)
                {
                    float gx = hx + ux * 2, gy = hy + uy * 2;
                    Rgba Colour(float at, float across) => EdgeAt(at, tipKeep - 2, across, ux, uy, core, edge, shelled ? 0 : lit, ember, flip);
                    LineBy(layer, gx, gy, hx + ux * (tipKeep - 2), hy + uy * (tipKeep - 2), 3, nx, ny, Colour);
                    LineBy(layer, gx, gy, hx + ux * tipKeep, hy + uy * tipKeep, 1, 0, 0, (at, across) => Colour(at, 0));
                }
            }
            var guard = Shade(plate, 0.8f);
            Line(layer, hx + ux * 2 - nx * 3, hy + uy * 2 - ny * 3, hx + ux * 2 + nx * 3, hy + uy * 2 + ny * 3, guard, 1);
            int pommelX = Round(hx - ux * 2), pommelY = Round(hy - uy * 2);
            if (layer.Inside(pommelX, pommelY)) layer[pommelX, pommelY] = guard;
            if (plated)
            {
                // The guard's middle and its far end are in shade; a stone in the pommel in the twin's own light.
                int midX = Round(hx + ux * 2), midY = Round(hy + uy * 2), endX = Round(hx + ux * 2 + nx * 3), endY = Round(hy + uy * 2 + ny * 3);
                if (layer.Inside(midX, midY)) layer[midX, midY] = Shade(plate, 0.45f);
                if (layer.Inside(endX, endY)) layer[endX, endY] = Shade(plate, 0.6f);
                if (!shelled && layer.Inside(pommelX, pommelY)) layer[pommelX, pommelY] = Shade(plate, 0.6f).Mix(Plain(ember), 0.35f + 0.45f * lit);
            }
        }

        static void Halo(PixelImage image, Rgba color, int reach, float strength)
        {
            var near = new int[image.Width, image.Height];
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++) near[x, y] = image[x, y].A > 0 ? 0 : 99;
            for (int ring = 1; ring <= reach; ring++)
                for (int y = 1; y < image.Height - 1; y++)
                    for (int x = 1; x < image.Width - 1; x++)
                    {
                        if (near[x, y] != 99) continue;
                        if (near[x - 1, y] == ring - 1 || near[x + 1, y] == ring - 1 || near[x, y - 1] == ring - 1 || near[x, y + 1] == ring - 1) near[x, y] = ring;
                    }
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    int ring = near[x, y];
                    if (ring < 1 || ring > reach) continue;
                    image[x, y] = color.WithAlpha((int)(230 * strength * (1 - (ring - 1) / (float)reach)));
                }
        }

        static PixelImage Render(BossView view, GateTwinsPose pose, int frame, bool ember, int phase, out Joints joints)
        {
            var d = ViewOf(view);
            var p = PoseOf(pose, frame, ember);
            var before = frame > 0 && frame < JointBase ? PoseOf(pose, frame - 1, ember) : p;
            // From here on the frame only tells how the light, the cape and what flies about it stir.
            frame = JointTick(frame);
            bool lifeless = pose == GateTwinsPose.Asleep || pose == GateTwinsPose.Downed || pose == GateTwinsPose.Broken || pose == GateTwinsPose.Die;
            if (phase > 1 && !lifeless)
            {
                p.Light = System.Math.Min(1, p.Light + 0.15f * (phase - 1));
                p.Aura = System.Math.Max(p.Aura, 0.22f * (phase - 1));
            }
            var plate = ember ? EmberPlate : FrostPlate;
            var cloth = ember ? EmberCape : FrostCape;
            var shell = ember ? new Rgba(124, 116, 112) : new Rgba(186, 222, 244);
            float frozen = Clamp01(p.Frozen);
            float light = Clamp01(p.Light);
            float flicker = 0.85f + 0.15f * (float)System.Math.Sin(frame * 1.7f);

            // The view finished in the twin's own colours (GateTwinsArt.Plate.cs), or the picture as it was.
            bool plated = Traits != PlateWork.Trait.None, flip = plated && Mirrored(view, ember);
            var finish = plated ? FinishedView(view, ember) : null;
            var body = new PixelImage(Width, Height);
            var order = view == BossView.Back || view == BossView.BackSide
                ? new[] { Part.LegB, Part.LegA, Part.Body, Part.Cape, Part.Head, Part.Eye }
                : new[] { Part.Cape, Part.LegB, Part.LegA, Part.Body, Part.Head, Part.Eye };
            float full = d.Foot - d.Top;
            // Jointed, each part is laid by its bones; and the helm may already look where the body only turns to.
            bool jointed = p.Bones.Any;
            var (looks, looksBack) = LooksTo(view, p.Bones.Look);
            foreach (var part in order)
            {
                bool far = view == BossView.Side && part == Part.LegB;
                bool turned = looks != view && (part == Part.Head || part == Part.Eye);
                var of = turned ? ViewOf(looks) : d;
                var done = turned && plated ? FinishedView(looks, ember) : finish;
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        if (of.Parts[x, y] != (far ? Part.LegA : part)) continue;
                        float w = (of.Foot - y) / full;
                        if (p.Crumble > 0 && w > 1 - p.Crumble * 0.85f + (PixelNoise.Value(x, y, 7) - 0.5f) * 0.3f) continue;
                        var src = of.Image[x, y];
                        float l = Lum(src);
                        Rgba c;
                        if (plated && part != Part.Eye)
                        {
                            c = FinishedAt(of, done, part, x, y, frame, ember, far, light, flicker, frozen);
                            l = done.Lit[x, y];
                        }
                        else if (part == Part.Cape)
                        {
                            c = Shade(cloth, l * d.CapeShade * 1.05f);
                            int hem = d.Hem[x];
                            if (ember && hem >= 0 && hem - y < 3 && frozen < 0.5f)
                            {
                                // The hem burns: coals that come and go.
                                float coal = PixelNoise.Value(x, y + frame / 2, 31);
                                c = c.Mix(coal > 0.6f ? new Rgba(255, 214, 110) : new Rgba(255, 120, 30), (0.45f + 0.5f * coal) * (0.5f + 0.5f * light));
                            }
                        }
                        else if (part == Part.Eye)
                        {
                            c = new Rgba(14, 18, 26).Mix(ember ? new Rgba(255, 170, 60) : new Rgba(160, 234, 255), light);
                        }
                        else
                        {
                            c = Shade(plate, l * (far ? 0.6f : 1.08f));
                            if (ember && of.Seam[x, y]) c = c.Mix(new Rgba(150, 36, 12).Mix(new Rgba(255, 156, 44), light * flicker), 0.35f + 0.6f * light);
                            // Rime on what faces up.
                            if (!ember && y > 0 && of.Parts[x, y - 1] == Part.None && PixelNoise.Value(x, y, 5) > 0.35f) c = c.Mix(new Rgba(236, 246, 252), 0.6f);
                        }
                        if (frozen > 0)
                        {
                            float shade = 0.55f + 0.6f * l + (PixelNoise.Value(x, y, 3) - 0.5f) * 0.12f;
                            c = c.Mix(part == Part.Eye && light > 0.1f ? c : shell.Scale(System.Math.Min(1.25f, shade)), frozen * (ember ? 0.82f : 0.7f));
                        }
                        if (jointed)
                        {
                            Stamp(body, d, of, looksBack && turned, p, frame, part, x, y, c);
                            continue;
                        }
                        Map(d, p, frame, part, x, y, out float cx, out float cy, out float capeShift);
                        Map(d, p, frame, part, x, y - 1, out _, out float above, out _);
                        int px = Round(cx + capeShift), py = Round(cy);
                        int top = System.Math.Min(py, Round(above) + 1);
                        int bottom = py;
                        bool headEdge = (part == Part.Head || part == Part.Eye) && p.Bow < 0 && y < 63 && d.Parts[x, y + 1] != Part.Head && d.Parts[x, y + 1] != Part.Eye;
                        if (headEdge) bottom += 2;
                        int from = px, to = px;
                        if (part == Part.Cape)
                        {
                            int plainX = Round(cx);
                            from = System.Math.Min(px, plainX);
                            to = System.Math.Max(px, plainX);
                        }
                        for (int yy = top; yy <= bottom; yy++)
                            for (int xx = from; xx <= to; xx++)
                                if (body.Inside(xx, yy)) body[xx, yy] = c;
                        // Icicles hang from Frost's hem.
                        if (!ember && part == Part.Cape && d.Hem[x] == y && PixelNoise.Hash(x, 0, 17) % 3 == 0)
                        {
                            int drip = 1 + (int)(PixelNoise.Hash(x, 1, 17) % 3);
                            for (int k = 1; k <= drip; k++)
                                if (body.Inside(px, py + k) && py + k <= GroundRow) body[px, py + k] = k == drip ? new Rgba(236, 248, 255) : new Rgba(150, 206, 238);
                        }
                    }
            }

            // Cracks through the shell, from the chest outward; under Ember's ash they show the fire.
            if (frozen > 0.3f && p.Crack > 0.02f)
            {
                var crack = ember ? new Rgba(255, 150, 40) : new Rgba(24, 52, 96);
                var crackLight = ember ? new Rgba(255, 226, 130) : new Rgba(240, 250, 255);
                Map(d, p, 0, Part.Body, d.Middle, d.Foot - full * 0.6f, out float ox, out float oy, out _);
                for (int i = 0; i < 7; i++)
                {
                    double angle = i * 0.9 + PixelNoise.Value(i, 0, 23) * 0.6;
                    float x = ox, y = oy;
                    int steps = (int)(p.Crack * (14 + PixelNoise.Value(i, 1, 23) * 16));
                    for (int s = 0; s < steps; s++)
                    {
                        angle += (PixelNoise.Value(i, s, 29) - 0.5) * 1.1;
                        x += (float)System.Math.Cos(angle);
                        y += (float)System.Math.Sin(angle) * 1.3f;
                        int px = Round(x), py = Round(y);
                        if (!body.Inside(px, py) || body[px, py].A == 0) continue;
                        body[px, py] = s % 5 == 4 ? crackLight : crack;
                    }
                }
            }

            int left = Width, right = -1, topRow = Height, bottomRow = -1;
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    if (body[x, y].A == 0) continue;
                    left = System.Math.Min(left, x);
                    right = System.Math.Max(right, x);
                    topRow = System.Math.Min(topRow, y);
                    bottomRow = System.Math.Max(bottomRow, y);
                }

            var dark = ember ? new Rgba(8, 3, 4) : new Rgba(5, 9, 20);
            var blade = new PixelImage(Width, Height);
            DrawSword(blade, d, p, before, frame, ember, plate, flip);
            Sword(d, p, frame, out _, out _, out float handX, out float handY, out float tipX, out float tipY, out bool behind);
            // The shell itself: a skin of ice or ash over everything.
            if (frozen > 0.5f && p.Crumble <= 0) Outline(body, shell.Scale(1.1f));
            if (plated) FinishedOutline(body, dark, flip);
            else Outline(body, dark);
            // The smear is not outlined: only what is solid.
            var solid = new PixelImage(Width, Height);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    if (blade[x, y].A == 255) solid[x, y] = blade[x, y];
            if (plated) FinishedOutline(solid, dark, flip);
            else Outline(solid, dark);
            Over(blade, solid);

            var image = new PixelImage(Width, Height);
            if (behind)
            {
                Over(image, blade);
                Over(image, body);
            }
            else
            {
                Over(image, body);
                if (plated)
                {
                    // The arm and the sword before it throw their shadow on the body.
                    var laid = new bool[Width, Height];
                    for (int y = 0; y < Height; y++)
                        for (int x = 0; x < Width; x++) laid[x, y] = solid[x, y].A == 255;
                    PlateWork.Cast(image, laid, dark, 0.45f, flip);
                }
                Over(image, blade);
            }

            // The blade's own light, when it is lit.
            if (p.Glow > 0.5f && frozen < 0.5f)
            {
                var lightLayer = new PixelImage(Width, Height);
                Line(lightLayer, handX + (tipX - handX) * 0.15f, handY + (tipY - handY) * 0.15f, tipX, tipY, Rgba.White, 3, 0, 1);
                var halo = new PixelImage(Width, Height);
                Over(halo, lightLayer);
                Halo(halo, Plain(ember), 2, (p.Glow - 0.5f) * 1.3f);
                for (int y = 0; y < Height; y++)
                    for (int x = 0; x < Width; x++)
                        if (lightLayer[x, y].A == 0 && halo[x, y].A > 0 && image[x, y].A == 0) image[x, y] = halo[x, y];
            }

            // A beat of light round the whole body.
            if (p.Pulse > 0.04f)
            {
                var halo = image.Copy();
                int reach = 1 + (int)(p.Pulse * 4.5f);
                Halo(halo, Plain(ember).Mix(Bright(ember), p.Pulse * 0.6f), reach, 0.35f + 0.65f * p.Pulse);
                image = halo;
            }

            // The shell bursting: shards of ice or flakes of ash thrown out from the chest.
            if (p.Burst < 0.98f)
            {
                float cx0 = Width / 2, cy0 = GroundRow - full * 0.55f;
                for (int i = 0; i < 26; i++)
                {
                    double angle = i * 2.4 + PixelNoise.Value(i, 2, 41) * 0.8;
                    float far = (6 + p.Burst * (22 + 26 * PixelNoise.Value(i, 3, 41)));
                    int x = Round(cx0 + (float)System.Math.Cos(angle) * far), y = Round(cy0 + (float)System.Math.Sin(angle) * far * 0.9f + p.Burst * p.Burst * 14);
                    var c = (i % 3 == 0 ? Bright(ember) : shell).WithAlpha((int)(255 * (1 - p.Burst * 0.85f)));
                    for (int k = 0; k < (i % 2 == 0 ? 3 : 2); k++)
                    {
                        int px = x + (k == 1 ? 1 : 0), py = y + (k == 2 ? 1 : 0);
                        if (image.Inside(px, py) && py <= GroundRow + 2) image.Blend(px, py, c);
                    }
                }
            }

            // Cold mist creeping low and motes of ice (Frost); sparks climbing (Ember).
            if (p.Aura > 0.05f)
            {
                int count = (int)(p.Aura * 16);
                for (int i = 0; i < count; i++)
                {
                    float a = PixelNoise.Value(i, 0, 53), b = PixelNoise.Value(i, 1, 53);
                    if (ember)
                    {
                        float climb = (b * 52 + frame * (2 + a * 2)) % 52;
                        int x = Round(Width / 2 + (a - 0.5f) * 44 + (float)System.Math.Sin(frame * 0.6f + i) * 2), y = Round(GroundRow - 4 - climb);
                        var c = (climb < 26 ? new Rgba(255, 226, 120) : new Rgba(255, 120, 34)).WithAlpha((int)(255 * (1 - climb / 60)));
                        if (image.Inside(x, y) && image[x, y].A == 0) image[x, y] = c;
                    }
                    else
                    {
                        if (i % 2 == 0)
                        {
                            int x = Round(Width / 2 + (a - 0.5f) * 52 + (float)System.Math.Sin(frame * 0.35f + i * 2) * 3), y = GroundRow - (int)(b * 5);
                            for (int k = 0; k < 4; k++)
                                if (image.Inside(x + k, y) && image[x + k, y].A == 0) image[x + k, y] = new Rgba(190, 228, 250, 120);
                        }
                        else
                        {
                            float drift = (b * 50 + frame * 0.8f) % 50;
                            int x = Round(Width / 2 + (a - 0.5f) * 46 + (float)System.Math.Sin(frame * 0.4f + i) * 2), y = Round(GroundRow - 50 + drift);
                            if (image.Inside(x, y) && image[x, y].A == 0) image[x, y] = new Rgba(226, 246, 255, 220);
                        }
                    }
                }
            }

            // Gone thin for the step: every other column let through, the rest pale.
            if (p.Fade > 0.02f)
            {
                for (int y = 0; y < Height; y++)
                    for (int x = 0; x < Width; x++)
                    {
                        var c = image[x, y];
                        if (c.A == 0) continue;
                        float gone = p.Fade * (0.75f + 0.5f * PixelNoise.Value(x, y / 3 + frame, 61));
                        image[x, y] = gone > 0.8f && (x + y) % 2 == 0 ? Rgba.Clear : c.Mix(Plain(ember), p.Fade * 0.5f).WithAlpha((int)(c.A * (1 - 0.7f * Clamp01(gone))));
                    }
            }

            Map(d, p, frame, Part.Head, d.HeadX, d.HeadY, out float headX, out float headY, out _);
            joints = new Joints { HeadX = headX, HeadY = headY, HandX = handX, HandY = handY, TipX = tipX, TipY = tipY, Top = topRow, Bottom = bottomRow, Left = left, Right = right };

            // Frost holds its sword in the left hand: from the front and from behind it is Ember's mirror.
            if (!ember && (view == BossView.Front || view == BossView.Back))
            {
                var mirrored = new PixelImage(Width, Height);
                for (int y = 0; y < Height; y++)
                    for (int x = 1; x < Width; x++) mirrored[Width - x, y] = image[x, y];
                image = mirrored;
                joints.HeadX = Width - joints.HeadX;
                joints.HandX = Width - joints.HandX;
                joints.TipX = Width - joints.TipX;
                (joints.Left, joints.Right) = (Width - joints.Right, Width - joints.Left);
            }
            return image;
        }
    }
}
