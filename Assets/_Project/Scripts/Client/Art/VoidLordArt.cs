using System.Collections.Generic;

namespace Game.Client
{
    // What the void lord is doing, which picks its frame (WorldView.VoidLord.cs, Docs/Bosses.md 공허의 군주). A dark
    // emperor hovering over the floor, a crown of ice, a cape of night that frays into the void below him, a black orb
    // held up in one hand. Every attack has its own wind-up of the whole body: the empty hand drawn back, then raked
    // ahead to grasp (Reach, Grasp); the orb held out swelling with light, then the rift let loose and the recoil
    // (Gather, Cast); both arms raised high, then thrown down to call the stars (Exalt, Starfall); arms and cape spread
    // wide and trembling, then all of it let go at once (Spread, Burst); dissolving into the void, then gone and come
    // back (Fade, Blink); the empty hand raised and clenching, then torn down (Clench, Crush); the orb raised overhead,
    // then brought down onto the floor (Raise, Smite); a roar with everything spread.
    enum VoidLordPose
    {
        Idle,
        Walk,
        Reach,
        Grasp,
        Gather,
        Cast,
        Exalt,
        Starfall,
        Spread,
        Burst,
        Fade,
        Blink,
        Clench,
        Crush,
        Raise,
        Smite,
        Roar,
        // Its entrance: a rift opening in the floor of the altar, the crown rising out of it, the eyes lit, the whole of
        // him drawn up out of it with the cape spread, a roar, and down to hover.
        Enter,
        // Broken in the middle of a finisher: down out of the air onto the floor, the orb gone out, and there he stays.
        Broken,
        // Looking into his orb while he waits, a blow felt, and the end of him (VoidLordArt.Motion.cs).
        Gaze,
        Flinch,
        Fall,
        // Coming round, the orb before his chest and the hem opening after him (VoidLordArt.Motion.cs).
        Turn,
    }

    // The void lord of the abyss (2026-11-28): one picture of the local image models (Z-Image-Turbo with a pixel-art
    // LoRA, turned eight ways by Qwen-Image-Edit with the multiple-angles LoRA, Docs/ArtSources.md) cut to five views;
    // every pose is made in code: the arms moved apart from the body (each bending from its shoulder), the cape's hem
    // spread, swaying and fraying into motes of the void, the whole of him leaning, hovering higher or lower, squashed,
    // dissolving and sunk into a rift; the orb, the stars round his crown and the light of his eyes and crown are drawn
    // in code. Faces right.
    static partial class VoidLordArt
    {
        public const int Width = 96;
        public const int Height = 100;
        // Rows under him; WorldView stands the picture on this row (Pivot).
        public const int Floor = 4;
        // How tall the body itself stands, for the name and marks over it.
        public const int BodyHeight = 66;

        // Room round the picture for the arms raised and thrown out, and how high he hovers over the floor at rest.
        const int Margin = 16;
        const int Headroom = 26;
        const int Hover = 6;

        enum Part : byte
        {
            None,
            Crown,
            Head,
            Eye,
            Body,
            Arm,
            Off,
            Hem,
        }

        // What it knows about a view: its colours and parts, which way it faces on the screen, the rows of the picture's
        // top, bottom and where the hem begins, the middle, the shoulders of the orb arm and the empty arm, the hand that
        // holds the orb, how long each arm is, the middle of the crown, and whether the orb is behind him.
        sealed class ViewData
        {
            public PixelImage Image;
            public Part[,] Parts;
            public float AheadX, AheadY;
            public int Top, Bottom, HemTop;
            public float MiddleX, HalfWidth;
            public float ShoulderX, ShoulderY, OffShoulderX, OffShoulderY, HandX, HandY;
            public float ArmLength, OffLength;
            public float CrownX, CrownY, HeadX, HeadY;
            public bool OrbBehind;
            // Whether the empty arm shows in this view (where it does not, the orb arm does what it would).
            public bool HasOff;
            // Which side of him the arms are on (+1 right, -1 left), for throwing them out.
            public float ArmSide, OffSide;
        }

        static readonly Dictionary<BossView, ViewData> Views = new Dictionary<BossView, ViewData>();

        static Part PartOf(char c) => c switch
        {
            'K' => Part.Crown,
            'H' => Part.Head,
            'E' => Part.Eye,
            'B' => Part.Body,
            'A' => Part.Arm,
            'L' => Part.Off,
            'T' => Part.Hem,
            _ => Part.None,
        };

        static ViewData ViewOf(BossView view)
        {
            if (Views.TryGetValue(view, out var known)) return known;
            var (rows, parts, rig) = view switch
            {
                BossView.Front => (FrontRows, FrontParts, FrontRig),
                BossView.FrontSide => (FrontSideRows, FrontSideParts, FrontSideRig),
                BossView.Side => (SideRows, SideParts, SideRig),
                BossView.BackSide => (BackSideRows, BackSideParts, BackSideRig),
                _ => (BackRows, BackParts, BackRig),
            };
            var data = new ViewData { Image = PixelImage.FromRows(Palette, rows), Parts = new Part[64, 64] };
            int top = 64, bottom = -1, hemTop = 64, left = 64, right = -1;
            float crownX = 0, crownY = 0, headX = 0, headY = 0;
            int crowns = 0, heads = 0;
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    var part = PartOf(parts[y][x]);
                    data.Parts[x, y] = part;
                    if (part == Part.None) continue;
                    top = System.Math.Min(top, y);
                    bottom = System.Math.Max(bottom, y);
                    if (part == Part.Hem) hemTop = System.Math.Min(hemTop, y);
                    if (part == Part.Body || part == Part.Hem)
                    {
                        left = System.Math.Min(left, x);
                        right = System.Math.Max(right, x);
                    }
                    if (part == Part.Crown)
                    {
                        crownX += x;
                        crownY += y;
                        crowns++;
                    }
                    if (part == Part.Head || part == Part.Eye)
                    {
                        headX += x;
                        headY += y;
                        heads++;
                    }
                }
            data.Top = top;
            data.Bottom = bottom;
            data.HemTop = System.Math.Min(hemTop, bottom - 1);
            data.MiddleX = (left + right) / 2f;
            data.HalfWidth = (right - left) / 2f + 2;
            data.HeadX = heads > 0 ? headX / heads : 32;
            data.HeadY = heads > 0 ? headY / heads : top + 8;
            data.CrownX = crowns > 0 ? crownX / crowns : data.HeadX;
            data.CrownY = crowns > 0 ? crownY / crowns : top + 2;
            (data.ShoulderX, data.ShoulderY, data.OffShoulderX, data.OffShoulderY, data.HandX, data.HandY, data.OrbBehind) = rig;
            float armLength = 1, offLength = 1;
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    if (data.Parts[x, y] == Part.Arm) armLength = System.Math.Max(armLength, Distance(x, y, data.ShoulderX, data.ShoulderY));
                    if (data.Parts[x, y] == Part.Off)
                    {
                        offLength = System.Math.Max(offLength, Distance(x, y, data.OffShoulderX, data.OffShoulderY));
                        data.HasOff = true;
                    }
                }
            data.ArmLength = armLength;
            data.OffLength = offLength;
            data.ArmSide = data.ShoulderX >= data.MiddleX ? 1 : -1;
            data.OffSide = data.OffShoulderX >= data.MiddleX ? 1 : -1;
            if (System.Math.Abs(data.OffShoulderX - data.ShoulderX) < 2) data.OffSide = -data.ArmSide;
            (data.AheadX, data.AheadY) = view switch
            {
                BossView.Front => (0f, 1f),
                BossView.FrontSide => (0.72f, 0.7f),
                BossView.Side => (1f, 0f),
                BossView.BackSide => (0.72f, -0.7f),
                _ => (0f, -1f),
            };
            Views[view] = data;
            return data;
        }

        static float Distance(float x, float y, float x2, float y2) => (float)System.Math.Sqrt((x - x2) * (x - x2) + (y - y2) * (y - y2));

        // ---- A pose: hovering higher (pixels), leaning ahead (pixels at the crown); the orb arm raised, thrust ahead
        // and thrown out; the empty arm likewise; the hem spread (share of its width) and fraying into the void; the orb's
        // size (1 at rest) and how bright his eyes and crown burn (0 to 1); dissolved (0 to 1); sunk into a rift
        // (pixels); shaking; squashed (below 0) or stretched; frost about the orb. ----

        struct Pose
        {
            public float Lift, Lean, ArmUp, ArmAhead, ArmOut, OffUp, OffAhead, OffOut, Spread, Fray, Orb, Glow, Fade, Sink, Shake, Squash, Frost, Claw, Rake;
            // His cloth and his neck, each after its own time: the tips of the hem left behind the way he goes and lifted
            // (pixels), the hem wider to the picture's left and right (shares); the head bent ahead, the shoulders let down,
            // the one on the right lower than the other; the orb's hoop in two pieces open below (above 1 they come away),
            // the crown and the eyes gone out, and a point of light so far under the orb.
            public float Trail, Flop, Left, Right, Bow, Slump, Tilt, Broken, Out, Spark;

            public Pose Cloth(float trail = 0, float flop = 0, float left = 0, float right = 0)
            {
                var p = this;
                (p.Trail, p.Flop, p.Left, p.Right) = (trail, flop, left, right);
                return p;
            }

            public Pose Neck(float bow = 0, float slump = 0, float tilt = 0)
            {
                var p = this;
                (p.Bow, p.Slump, p.Tilt) = (bow, slump, tilt);
                return p;
            }

            public Pose Lights(float broken = 0, float gone = 0, float spark = 0)
            {
                var p = this;
                (p.Broken, p.Out, p.Spark) = (broken, gone, spark);
                return p;
            }
        }

        // On the floor, head hung and hands down, the cape in a heap round him and what lights him all but out.
        static readonly Pose Fallen = P(lift: -Hover, lean: 4, armUp: -7, armAhead: 1, offUp: -5, offAhead: 1, spread: 0.24f, fray: 0.75f, orb: 0, glow: 0, squash: -0.18f).Neck(3.5f, 4).Lights(1);

        static Pose P(float lift = 0, float lean = 0, float armUp = 0, float armAhead = 0, float armOut = 0, float offUp = 0, float offAhead = 0,
            float offOut = 0, float spread = 0, float fray = 0, float orb = 1, float glow = 0.3f, float fade = 0, float sink = 0, float shake = 0,
            float squash = 0, float frost = 0, float claw = 0, float rake = 0) =>
            new Pose
            {
                Lift = lift, Lean = lean, ArmUp = armUp, ArmAhead = armAhead, ArmOut = armOut, OffUp = offUp, OffAhead = offAhead, OffOut = offOut,
                Spread = spread, Fray = fray, Orb = orb, Glow = glow, Fade = fade, Sink = sink, Shake = shake, Squash = squash, Frost = frost, Claw = claw, Rake = rake,
            };

        static readonly Pose Rest = P();

        static Pose Lerp(Pose a, Pose b, float u)
        {
            float L(float x, float y) => x + (y - x) * u;
            var p = P(L(a.Lift, b.Lift), L(a.Lean, b.Lean), L(a.ArmUp, b.ArmUp), L(a.ArmAhead, b.ArmAhead), L(a.ArmOut, b.ArmOut), L(a.OffUp, b.OffUp),
                L(a.OffAhead, b.OffAhead), L(a.OffOut, b.OffOut), L(a.Spread, b.Spread), L(a.Fray, b.Fray), L(a.Orb, b.Orb), L(a.Glow, b.Glow),
                L(a.Fade, b.Fade), L(a.Sink, b.Sink), L(a.Shake, b.Shake), L(a.Squash, b.Squash), L(a.Frost, b.Frost), L(a.Claw, b.Claw), L(a.Rake, b.Rake));
            return p.Cloth(L(a.Trail, b.Trail), L(a.Flop, b.Flop), L(a.Left, b.Left), L(a.Right, b.Right)).Neck(L(a.Bow, b.Bow), L(a.Slump, b.Slump), L(a.Tilt, b.Tilt))
                .Lights(L(a.Broken, b.Broken), L(a.Out, b.Out), L(a.Spark, b.Spark));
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
        // strike, the rebound, held (stooped and open: the opening to hit back), pulled back, back to rest; and the slow
        // parts of the entrance.
        enum Stage : byte
        {
            Swing,
            Strike,
            Rebound,
            Held,
            Pull,
            Recover,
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
            _ => 0.085f,
        };

        // A blow laid out from key poses: each stage moves from the pose before to its own over so many frames.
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
                    frames.Add(stage == Stage.Swing ? Flung(last, to, u) : Lerp(last, to, stage == Stage.Recover ? Settled(u) : Smooth(u)));
                    kinds.Add(stage);
                }
                last = to;
            }
            return (frames.ToArray(), kinds.ToArray());
        }

        // ---- The wind-ups' last poses, and the blows out of them. ----

        // Drawn up tall and leaning back, his cape flaring, the empty hand lifted: and over his shoulder a great hand of
        // the void risen behind him, its claws spread to come down (the tell of the grasp, read without a mark on the
        // floor: Docs/BossRedesign.md 9).
        static readonly Pose Reached = P(lift: 4, lean: -4, armUp: 1, offUp: 4, offAhead: -3, offOut: 2, spread: 0.18f, fray: 0.5f, glow: 0.8f, squash: 0.05f, claw: 1);
        // The orb held out ahead, swelling, frost drawn into it.
        static readonly Pose Gathered = P(lean: -1, armUp: 1, armAhead: 5, orb: 2.1f, glow: 0.9f, frost: 1);
        // Risen higher, both arms raised as high as they go, the orb up with them.
        static readonly Pose Exalted = P(lift: 5, armUp: 10, armAhead: -1, offUp: 8, spread: 0.15f, orb: 1.6f, glow: 1, frost: 0.6f);
        // Arms and cape spread wide, trembling, the hem fraying.
        static readonly Pose Spreaded = P(lift: 3, armUp: 2, armOut: 4, offUp: 2, offOut: 4, spread: 0.35f, fray: 0.8f, orb: 1.4f, glow: 0.9f, shake: 0.4f);
        // Half gone into the void, leaning on, the hem all motes.
        static readonly Pose Faded = P(lift: 2, lean: 2, fray: 1, glow: 0.8f, fade: 0.66f);
        // The empty hand raised ahead and clenching, hunched, the orb drawn small and dark.
        static readonly Pose Clenched = P(lean: 1, offUp: 5, offAhead: 5, squash: -0.04f, orb: 0.7f, glow: 1, shake: 0.3f);
        // The orb raised high over his crown, swelling.
        static readonly Pose Raised = P(lift: 4, armUp: 12, armAhead: 1, orb: 1.8f, glow: 1, squash: 0.04f, frost: 1);
        static readonly Pose RoarTop = P(lift: 4, armUp: 6, armOut: 3, offUp: 6, offOut: 3, spread: 0.3f, fray: 0.6f, orb: 1.5f, glow: 1, shake: 0.6f);

        // The empty hand raked ahead and shut.
        static readonly (Pose[] Frames, Stage[] Stages) GraspBlow = Expand(Reached,
            (Stage.Swing, 5, P(lean: 3, offUp: 1, offAhead: 8, glow: 0.8f, claw: 1, rake: 0.8f)),
            (Stage.Strike, 1, P(lean: 4, offAhead: 10, glow: 1, fray: 0.4f, claw: 1, rake: 1)),
            (Stage.Rebound, 1, P(lean: 3, offAhead: 9, glow: 0.8f, claw: 0.95f, rake: 0.95f)),
            (Stage.Held, 2, P(lean: 3, offAhead: 8, glow: 0.6f, claw: 0.8f, rake: 1)),
            // What is left of the great hand goes where it is.
            (Stage.Pull, 3, P(lean: 1, offAhead: 3, claw: 0, rake: 1)),
            (Stage.Recover, 7, Rest));

        // The orb let loose: a flash out of it and the recoil throwing him back.
        static readonly (Pose[] Frames, Stage[] Stages) CastBlow = Expand(Gathered,
            (Stage.Swing, 3, P(lean: 1.5f, armUp: 1, armAhead: 7, orb: 2.3f, glow: 1, frost: 1)),
            (Stage.Strike, 1, P(lean: -3, armUp: 2, armAhead: 5, orb: 1.2f, glow: 1, frost: 1.5f)),
            (Stage.Strike, 1, P(lean: -3, armUp: 2, armAhead: 5, orb: 1.1f, glow: 1, frost: 1)),
            (Stage.Rebound, 3, P(lean: -2, armUp: 1, armAhead: 4, glow: 0.7f)),
            (Stage.Held, 2, P(lean: -1, armAhead: 3, glow: 0.5f)),
            (Stage.Recover, 8, Rest));

        // The arms thrown down and ahead out of their height: the stars called down.
        static readonly (Pose[] Frames, Stage[] Stages) StarfallBlow = Expand(Exalted,
            (Stage.Swing, 4, P(lift: 3, lean: 1, armUp: 7, armAhead: 3, offUp: 6, offAhead: 3, orb: 1.7f, glow: 1, frost: 0.8f)),
            (Stage.Strike, 1, P(lift: 2, lean: 2, armUp: 3, armAhead: 4, offUp: 2, offAhead: 4, orb: 1.2f, glow: 1, frost: 1.5f)),
            (Stage.Rebound, 2, P(lift: 2, lean: 2, armUp: 2, armAhead: 3, offUp: 1, offAhead: 3, glow: 0.8f)),
            (Stage.Held, 3, P(lift: 1, lean: 2, armAhead: 3, offAhead: 3, glow: 0.6f)),
            (Stage.Recover, 8, Rest));

        // All of it let go at once: the cape thrown wide, the hem burst into motes.
        static readonly (Pose[] Frames, Stage[] Stages) BurstBlow = Expand(Spreaded,
            (Stage.Swing, 3, P(lift: 4, armUp: 3, armOut: 4, offUp: 3, offOut: 4, spread: 0.48f, fray: 1, orb: 1.7f, glow: 1)),
            (Stage.Strike, 1, P(lift: 4, armUp: 4, armOut: 5, offUp: 4, offOut: 5, spread: 0.6f, fray: 1.4f, orb: 2, glow: 1, squash: 0.05f, frost: 2)),
            (Stage.Rebound, 3, P(lift: 3, armUp: 2, armOut: 3, offUp: 2, offOut: 3, spread: 0.3f, fray: 0.8f, orb: 1.3f, glow: 0.8f, frost: 1)),
            (Stage.Held, 2, P(lift: 2, armOut: 2, offOut: 2, spread: 0.15f, fray: 0.4f, glow: 0.6f)),
            (Stage.Recover, 8, Rest));

        // Gone into the void and back: wholly dissolved, then put together again further on.
        static readonly (Pose[] Frames, Stage[] Stages) BlinkBlow = Expand(Faded,
            (Stage.Swing, 3, P(lift: 2, lean: 3, fray: 1.5f, glow: 0.9f, fade: 0.93f)),
            (Stage.Strike, 1, P(lift: 2, lean: 4, fray: 1.5f, glow: 1, fade: 1)),
            (Stage.Rebound, 2, P(lift: 2, lean: 3, fray: 1.2f, glow: 1, fade: 0.55f)),
            (Stage.Held, 2, P(lift: 1, lean: 2, fray: 0.6f, glow: 0.8f, fade: 0.2f)),
            (Stage.Recover, 6, Rest));

        // The clenched hand torn down: whatever it held collapses.
        static readonly (Pose[] Frames, Stage[] Stages) CrushBlow = Expand(Clenched,
            (Stage.Swing, 4, P(lean: 2, offUp: 1, offAhead: 7, squash: -0.03f, orb: 0.7f, glow: 1)),
            (Stage.Strike, 1, P(lift: -2, lean: 3, offUp: -3, offAhead: 6, squash: -0.07f, orb: 0.8f, glow: 1, shake: 0.5f)),
            (Stage.Rebound, 1, P(lift: -1, lean: 3, offUp: -2, offAhead: 6, squash: -0.05f, glow: 0.8f)),
            (Stage.Held, 3, P(lift: -1, lean: 3, offUp: -2, offAhead: 5, squash: -0.05f, glow: 0.6f)),
            (Stage.Pull, 2, P(lean: 1, offAhead: 2, squash: -0.02f)),
            (Stage.Recover, 6, Rest));

        // The orb brought down out of its height onto the floor ahead, held there stooped.
        static readonly (Pose[] Frames, Stage[] Stages) SmiteBlow = Expand(Raised,
            (Stage.Swing, 5, P(lift: 0, lean: 2, armUp: 4, armAhead: 7, orb: 1.8f, glow: 1, squash: -0.03f, frost: 1)),
            (Stage.Strike, 1, P(lift: -3, lean: 3, armUp: -4, armAhead: 8, orb: 1.6f, glow: 1, squash: -0.08f, frost: 1.6f)),
            (Stage.Rebound, 1, P(lift: -2, lean: 3, armUp: -3, armAhead: 7, orb: 1.3f, glow: 0.8f, squash: -0.06f)),
            (Stage.Held, 3, P(lift: -2, lean: 3, armUp: -3, armAhead: 7, orb: 1.1f, glow: 0.6f, squash: -0.05f)),
            (Stage.Pull, 2, P(lean: 1, armUp: 0, armAhead: 3, squash: -0.02f)),
            (Stage.Recover, 8, Rest));

        static (Pose[] Frames, Stage[] Stages)? BlowOf(VoidLordPose pose) => pose switch
        {
            VoidLordPose.Grasp => GraspBlow,
            VoidLordPose.Cast => CastBlow,
            VoidLordPose.Starfall => StarfallBlow,
            VoidLordPose.Burst => BurstBlow,
            VoidLordPose.Blink => BlinkBlow,
            VoidLordPose.Crush => CrushBlow,
            VoidLordPose.Smite => SmiteBlow,
            VoidLordPose.Enter => (EnterFrames, EnterStages),
            _ => null,
        };

        // ---- The entrance: a rift opening in the altar's floor, his crown rising out of it, the eyes lit, the whole
        // of him drawn up out of it with the cape spread, a roar, and down to hover. ----

        static readonly Pose Under = P(sink: 74, glow: 0, orb: 0);
        static readonly (Pose[] Frames, Stage[] Stages) Entrance = Expand(Under,
            (Stage.Slow, 8, P(sink: 72, glow: 0, orb: 0, shake: 0.3f)),
            (Stage.Slow, 6, P(sink: 60, glow: 0, orb: 0)),
            (Stage.Slow, 6, P(sink: 50, glow: 0.1f, orb: 0)),
            (Stage.Slow, 4, P(sink: 48, glow: 1, orb: 0)),
            (Stage.Slow, 4, P(sink: 46, glow: 0.8f, orb: 0.5f, shake: 0.5f).Lights(spark: 9)),
            (Stage.Swing, 9, P(sink: 3, lift: 5, armUp: 2, armOut: 2, offUp: 2, offOut: 2, spread: 0.2f, glow: 1, orb: 1.3f).Cloth(flop: -3).Lights(spark: 5)),
            // The body stops there at once; the hem goes on up past it, and comes down after.
            (Stage.Strike, 1, P(sink: 0, lift: 5, armUp: 4, armOut: 3, offUp: 4, offOut: 3, spread: 0.36f, fray: 1, glow: 1, orb: 1.6f, frost: 1.5f).Cloth(flop: 1).Lights(spark: 3)),
            (Stage.Rebound, 3, P(lift: 5, armUp: 4, armOut: 3, offUp: 4, offOut: 3, spread: 0.42f, fray: 0.8f, glow: 1, orb: 1.4f).Cloth(flop: 7)),
            (Stage.Slow, 4, Lerp(RoarTop, RoarTop, 0).Cloth(flop: -2.5f)),
            (Stage.Slow, 4, RoarTop),
            (Stage.Slow, 5, P(lift: -0.6f, glow: 0.5f, spread: 0.06f).Cloth(flop: 3)),
            (Stage.Slow, 3, Rest));

        static readonly Pose[] EnterFrames = Prepend(Under, Entrance.Frames);
        static readonly Stage[] EnterStages = Prepend(Stage.Slow, Entrance.Stages);

        static T[] Prepend<T>(T first, T[] rest)
        {
            var all = new T[rest.Length + 1];
            all[0] = first;
            System.Array.Copy(rest, 0, all, 1, rest.Length);
            return all;
        }

        // The frames of the entrance: the crown out of the rift, the eyes lit, drawn up out of it, the roar.
        public static int EnterCrown => 1 + 8 + 6;
        public static int EnterEyes => EnterCrown + 6 + 1;
        public static int EnterBurst => 1 + System.Array.IndexOf(Entrance.Stages, Stage.Strike);
        public static int EnterRoar => EnterBurst + 4;
        public static int RoarRise => 12;

        // Falling, and then what goes round while he lies there; how long each of its pictures stays.
        public const int BrokenFall = 12, BrokenBreath = 10, BrokenRise = 16;
        public const float BrokenSeconds = 0.04f, BreathSeconds = 0.064f, RiseSeconds = 0.055f;

        // The frame of the entrance a share of the way through it (a return visit plays only the rise on).
        public static int EnterFrameAt(float progress, bool again)
        {
            int from = again ? EnterBurst - 5 : 0;
            int to = EnterFrames.Length - 1;
            return System.Math.Max(from, System.Math.Min(to, from + (int)(progress * (to - from + 1))));
        }

        static Stage[] StagesOf(VoidLordPose pose) => BlowOf(pose)?.Stages;

        public static int FramesOf(VoidLordPose pose) => pose switch
        {
            VoidLordPose.Idle => 16,
            VoidLordPose.Gaze => 16,
            VoidLordPose.Flinch => 4 * FlinchFrames,
            VoidLordPose.Turn => TurnFrames,
            VoidLordPose.Fall => FallFrames,
            VoidLordPose.Walk => 8,
            VoidLordPose.Reach => 18,
            VoidLordPose.Gather => 12,
            VoidLordPose.Exalt => 16,
            VoidLordPose.Spread => 12,
            VoidLordPose.Fade => 12,
            VoidLordPose.Clench => 12,
            VoidLordPose.Raise => 14,
            VoidLordPose.Roar => RoarRise + 4,
            VoidLordPose.Broken => BrokenFall + BrokenBreath + BrokenRise,
            _ => BlowOf(pose)?.Frames.Length ?? 4,
        };

        // How long a blow's frame is shown (seconds); 0 for anything else.
        public static float FrameSeconds(VoidLordPose pose, int frame)
        {
            var stages = StagesOf(pose);
            return stages == null ? 0 : StageSeconds(stages[System.Math.Max(0, System.Math.Min(stages.Length - 1, frame))]);
        }

        public static bool Swinging(VoidLordPose pose, int frame)
        {
            var stages = StagesOf(pose);
            return stages != null && frame < stages.Length && (stages[frame] == Stage.Swing || stages[frame] == Stage.Strike);
        }

        public static int StrikeFrame(VoidLordPose pose) => System.Array.IndexOf(StagesOf(pose) ?? new Stage[0], Stage.Strike);

        // The wind-up that comes before each blow.
        public static VoidLordPose WindUpOf(VoidLordPose blow) => blow switch
        {
            VoidLordPose.Grasp => VoidLordPose.Reach,
            VoidLordPose.Cast => VoidLordPose.Gather,
            VoidLordPose.Starfall => VoidLordPose.Exalt,
            VoidLordPose.Burst => VoidLordPose.Spread,
            VoidLordPose.Blink => VoidLordPose.Fade,
            VoidLordPose.Crush => VoidLordPose.Clench,
            VoidLordPose.Smite => VoidLordPose.Raise,
            _ => VoidLordPose.Reach,
        };

        static Pose PoseOf(VoidLordPose pose, int frame)
        {
            int count = FramesOf(pose);
            int f = ((frame % count) + count) % count;
            float t = count > 1 ? f / (float)(count - 1) : 0;
            float cycle = f / (float)count * 2 * (float)System.Math.PI;
            float s = (float)System.Math.Sin(cycle), c = (float)System.Math.Cos(cycle);
            switch (pose)
            {
                case VoidLordPose.Idle:
                    return Breath(f / (float)count);
                case VoidLordPose.Gaze:
                    return Gazed(t);
                case VoidLordPose.Flinch:
                    return Flinched(f);
                case VoidLordPose.Fall:
                    return Falling(f);
                case VoidLordPose.Walk:
                    // Gliding: leaning into it, the hem streaming behind.
                    return P(lift: 1 + 0.8f * s, lean: 3, armUp: -0.5f + 0.6f * c, armAhead: -1.5f, offAhead: -1, fray: 0.4f).Cloth(6.5f + 0.9f * c, 1 + 0.7f * s).Neck(1.6f);
                case VoidLordPose.Turn:
                    return Turning(f);
                case VoidLordPose.Reach:
                    // Stooped over the hand that is empty, then up and back from it with the great one behind him.
                    return Wound(f, count, 0.8f, P(lift: -2.5f, lean: 3, offUp: -1, offAhead: 3, spread: -0.04f, glow: 0.4f), Reached,
                        (0.55f, P(lift: 1.5f, lean: -1.5f, offUp: 2, offAhead: -1, offOut: 1, spread: 0.08f, fray: 0.3f, glow: 0.5f, claw: 0.68f)));
                case VoidLordPose.Gather:
                    // The orb taken to his chest before he holds it out.
                    return Wound(f, count, 0.7f, P(lift: -0.6f, lean: 2, armUp: -1, armAhead: -3, orb: 0.7f, glow: 0.5f, squash: -0.02f), Gathered,
                        (0.6f, P(lean: -0.3f, armUp: 1, armAhead: 2, orb: 1.4f, glow: 0.6f, frost: 0.6f)));
                case VoidLordPose.Exalt:
                    return Wound(f, count, 0.8f, P(lift: -2.2f, lean: 2, armUp: -2.5f, offUp: -3, spread: -0.04f, orb: 0.85f, glow: 0.5f, squash: -0.03f), Exalted,
                        (0.55f, P(lift: 0.4f, lean: 1, armUp: 3, offUp: 2, spread: 0.05f, orb: 1.1f, glow: 0.7f, frost: 0.3f)));
                case VoidLordPose.Spread:
                    // The cape drawn close round him before he throws it wide.
                    return Wound(f, count, 0.9f, P(lift: -1.5f, lean: 1, armUp: 1, armOut: -3, offUp: 1, offOut: -3, spread: -0.12f, orb: 0.8f, glow: 0.5f, squash: -0.03f), Spreaded);
                case VoidLordPose.Fade:
                    return Wound(f, count, 0.5f, P(lift: 1, lean: -3, armAhead: -1, fray: 0.3f, glow: 0.5f, fade: 0.08f), Faded,
                        (0.4f, P(lift: 1.3f, lean: -1.5f, fray: 0.5f, glow: 0.6f, fade: 0.26f)), (0.7f, P(lift: 1.7f, lean: 0.5f, fray: 0.8f, glow: 0.7f, fade: 0.48f)));
                case VoidLordPose.Clench:
                    return Wound(f, count, 0.8f, P(lift: 1, lean: -1.5f, offUp: 0, offAhead: -4, orb: 0.9f, glow: 0.5f), Clenched);
                case VoidLordPose.Raise:
                    return Wound(f, count, 0.7f, P(lift: -2.5f, lean: 1.5f, armUp: -4, armAhead: 2, orb: 0.85f, glow: 0.5f, squash: -0.04f), Raised);
                case VoidLordPose.Roar:
                    if (f < RoarRise) return Keys(f / (float)RoarRise, (0, Rest), (0.3f, P(lift: -2.5f, lean: 2.5f, armUp: -2, armOut: -2, offUp: -2, offOut: -2, spread: -0.08f, orb: 0.8f, glow: 0.5f, squash: -0.03f)), (1, RoarTop));
                    return P(lift: 4 + s, armUp: 6, armOut: 3, offUp: 6, offOut: 3, spread: 0.3f + 0.04f * c, fray: 0.6f, orb: 1.5f, glow: 1, shake: 1);
                case VoidLordPose.Broken:
                {
                    return f < BrokenFall ? Breaking(f / (float)(BrokenFall - 1)) : f < BrokenFall + BrokenBreath ? Down((f - BrokenFall) / (float)BrokenBreath) : RisingUp((f - BrokenFall - BrokenBreath) / (float)(BrokenRise - 1));
                }
                default:
                {
                    var blow = BlowOf(pose);
                    return blow == null ? Rest : blow.Value.Frames[f];
                }
            }
        }

        // ---- Drawing. ----

        // Halves always up: rounded to even, a row leaning by half a pixel would leave every other pixel of it empty.
        static int R(float v) => (int)System.Math.Floor(v + 0.5f);

        static readonly Rgba Underlay = new Rgba(20, 14, 36);
        static readonly Rgba VoidDeep = new Rgba(14, 6, 28);
        static readonly Rgba VoidDark = new Rgba(52, 26, 98);
        static readonly Rgba VoidMain = new Rgba(120, 70, 214);
        static readonly Rgba VoidLight = new Rgba(196, 156, 255);
        static readonly Rgba Frost = new Rgba(150, 226, 250);
        static readonly Rgba FrostHot = new Rgba(236, 252, 255);
        static readonly Rgba EyeDim = new Rgba(70, 130, 160);
        static readonly Rgba EyeLit = new Rgba(160, 236, 255);
        // From the second phase the orb's ring of light never goes out and the hem frays more; in the last phase his
        // eyes, crown and orb burn violet-white and five stars turn round his crown.
        static readonly Rgba Rage = new Rgba(226, 180, 255);

        // One frame. Faces right; WorldView flips it for the left.
        public static PixelImage Draw(BossView view, VoidLordPose pose, int frame, int phase) => Render(view, PoseOf(pose, frame), frame, Flow(pose, frame), phase, 0, out _);

        // Where the head and the body are in a frame (picture pixels): for the preview's check that nothing jumps from
        // one frame to the next.
        public struct Joints
        {
            public float HeadX, HeadY;
            public int Top, Bottom, Left, Right;
        }

        public static Joints JointsOf(BossView view, VoidLordPose pose, int frame)
        {
            Render(view, PoseOf(pose, frame), frame, Flow(pose, frame), 1, 0, out var joints);
            return joints;
        }

        static float Smooth(float u)
        {
            u = System.Math.Max(0, System.Math.Min(1, u));
            return u * u * (3 - 2 * u);
        }

        // flow: how far round what turns about him is. kept: how much of him the door he leans out of has (0 to 1).
        static PixelImage Render(BossView view, Pose p, int frame, float flow, int phase, float kept, out Joints joints)
        {
            var woven = Traits != Trait.None ? WovenOf(view) : null;
            var data = woven?.Data ?? ViewOf(view);
            var image = data.Image;
            var canvas = new PixelImage(Width, Height);
            // Which dot of the picture lies where, for lighting it all at once.
            var marks = woven != null ? new Mark[Width, Height] : null;
            Mark at = default;
            joints = new Joints { Top = int.MaxValue, Left = int.MaxValue, Bottom = -1, Right = -1 };
            float ax = data.AheadX, ay = data.AheadY * 0.55f;
            int shake = p.Shake > 0 ? ((frame & 1) == 0 ? 1 : -1) * R(p.Shake) : 0;
            float stretch = 1 + p.Squash;
            // The floor's row on the canvas, and where the picture's bottom row hangs over it.
            int floor = Height - Floor;
            float drop = floor - Hover - (data.Bottom + 1) - p.Lift + p.Sink;
            float height = System.Math.Max(1, data.Bottom - data.Top);
            float fray = p.Fray + (phase >= 2 ? 0.15f : 0) + (phase >= 3 ? 0.15f : 0);
            // Lean: the rows shifted ahead the more the higher they are (the hem stays behind).
            (float X, float Y) LeanAt(float y)
            {
                float h = System.Math.Max(0, System.Math.Min(1, (data.Bottom - y) / height));
                return (p.Lean * ax * h, p.Lean * ay * h * 0.6f + p.Slump * Smooth((h - 0.42f) / 0.36f));
            }
            int bottomRow = R(floor - (floor - (data.Bottom + drop)) * stretch);
            void Put(float x, float y, Rgba c)
            {
                int px = R(x) + Margin + shake, py = R(floor - (floor - (y + drop)) * stretch);
                if (!canvas.Inside(px, py)) return;
                canvas[px, py] = c;
                if (marks != null) marks[px, py] = at;
            }
            // Motes let go of the hem, laid after the body is measured (they drift free of it).
            var motes = new List<(int X, int Y, Rgba C)>();
            // A pixel and the rows down to where the row below it lands, so leaning and stretching open no seams.
            void PutDown(float x, float y, float below, Rgba c)
            {
                int px = R(x) + Margin + shake, py = R(floor - (floor - (y + drop)) * stretch), to = R(floor - (floor - (below + drop)) * stretch);
                for (int row = py; row < System.Math.Max(py + 1, to); row++)
                    if (canvas.Inside(px, row))
                    {
                        canvas[px, row] = c;
                        if (marks != null) marks[px, row] = at;
                    }
            }
            void Along(float x, float y, float byX, float byY, Rgba c)
            {
                int steps = System.Math.Max(2, R(System.Math.Max(System.Math.Abs(byX), System.Math.Abs(byY)) * 0.6f));
                for (int k = 0; k < steps; k++)
                {
                    float w = 0.5f + 0.5f * k / steps;
                    Put(x + byX * w, y + byY * w, c);
                }
            }
            // The hem's rows, the more the further down: left behind the way he goes, and lifted off the floor.
            (float X, float Y) HemAt(float y)
            {
                float v = System.Math.Max(0, (y - data.HemTop) / System.Math.Max(1f, data.Bottom - data.HemTop));
                return (-p.Trail * ax * v * v, -(p.Flop + p.Trail * System.Math.Max(-0.2f, ay) * 0.5f) * v * v);
            }
            // The head bent ahead of the shoulders, the one shoulder under the other.
            float bowX = p.Bow * ax, bowY = System.Math.Abs(p.Bow) * (0.35f + 0.45f * System.Math.Max(0, ay));
            float Tilts(float x, float y) => p.Tilt * System.Math.Max(-1, System.Math.Min(1, (x - data.MiddleX) / data.HalfWidth)) * Smooth(((data.Bottom - y) / height - 0.42f) / 0.36f);
            // Where the head has been laid: a dark line goes round it, so it stands off a bright floor.
            var helm = p.Fade < 0.3f ? new bool[Width, Height] : null;
            // Coming apart in shreds that run down the cloth, or in single dots.
            float Loose(int x, int y) => woven == null || !Is(Trait.Rough) ? PixelNoise.Value(x, y, 91)
                : System.Math.Max(0, System.Math.Min(1, 0.5f + 1.3f * (0.68f * PixelNoise.Value((x + y / 7 % 2) / 2, (y + (int)(PixelNoise.Hash(x / 2, 0, 90) % 5)) / 5, 91) + 0.32f * PixelNoise.Value(x, y, 91) - 0.5f)));
            bool Dissolved(int x, int y) => p.Fade > 0 && Loose(x, y) < p.Fade;
            bool Edge(int x, int y) => p.Fade > 0 && Loose(x, y) < p.Fade + 0.14f;

            // An arm's pixel moved from its shoulder: the further out along it, the more it follows the hand.
            (float X, float Y) ArmShift(float x, float y, float sx, float sy, float length, float up, float ahead, float outward, float side)
            {
                float w = Smooth(Distance(x, y, sx, sy) / length * 1.15f);
                return ((ahead * ax + outward * side) * w, (ahead * ay - up) * w);
            }

            // Where the empty arm is hidden (the side and back views), the orb arm grasps and clenches for it.
            if (!data.HasOff)
            {
                p.ArmUp += p.OffUp;
                p.ArmAhead += p.OffAhead;
                p.ArmOut += p.OffOut;
            }
            // The orb's middle and size, the stars' ring round the crown.
            var hand = ArmShift(data.HandX, data.HandY, data.ShoulderX, data.ShoulderY, data.ArmLength, p.ArmUp, p.ArmAhead, p.ArmOut, data.ArmSide);
            var handLean = LeanAt(data.HandY);
            float orbX = data.HandX + hand.X + handLean.X, orbY = data.HandY + hand.Y + handLean.Y - 2;
            float orbR = p.Orb <= 0.05f ? 0 : 1.9f + 1.6f * p.Orb + (phase >= 3 ? 0.4f : 0);
            var crownLean = LeanAt(data.CrownY);
            float starX = data.CrownX + crownLean.X + bowX, starY = data.CrownY + crownLean.Y + bowY - 1;
            int stars = phase >= 3 ? 5 : 3;
            float starTurn = flow;
            float glow = System.Math.Max(0, System.Math.Min(1, p.Glow + (phase >= 3 ? 0.25f : phase >= 2 ? 0.12f : 0))) * (1 - p.Out);

            // The great hand of the void: a wrist out of nothing behind his back, a palm and four hooked claws. Risen
            // over his shoulder with the claws spread (Rake 0, behind him), or thrown down ahead and shut (Rake 1, over him).
            void Claw()
            {
                if (p.Claw < 0.05f) return;
                float endOn = 1 - System.Math.Abs(ax);
                float offSide = data.HasOff ? data.OffSide : -1;
                float size = 0.15f + 0.85f * p.Claw;
                var back = LeanAt(data.Top + height * 0.3f);
                float fromX = data.MiddleX + back.X - ax * 5 + endOn * offSide * 7, fromY = data.Top + height * 0.34f + back.Y;
                // Out of a door it rises over his shoulder on this side of it.
                float upX = data.MiddleX + back.X - ax * (13 - 20 * kept) + endOn * offSide * 15, upY = data.Top - 6 * p.Claw + height * 0.3f * (1 - p.Claw);
                float downX = data.MiddleX + ax * 17 + endOn * offSide * 4, downY = data.Top + height * 0.5f + ay * 16 - 13 * kept * endOn;
                float hx = upX + (downX - upX) * p.Rake, hy = upY + (downY - upY) * p.Rake;
                // The claws point up and ahead while it is raised, ahead and down as it rakes.
                double aim = System.Math.Atan2(-1 + 1.5f * p.Rake + ay * p.Rake, ax * (0.5f + 0.5f * p.Rake) - endOn * offSide * 0.15f);
                var tip = phase >= 3 ? Rage : VoidLight;
                void Dot(float x, float y, float r, Rgba c)
                {
                    for (int oy = -R(r) - 1; oy <= R(r) + 1; oy++)
                        for (int ox = -R(r) - 1; ox <= R(r) + 1; ox++)
                            if (ox * ox + oy * oy <= r * r + 0.3f) Put(x + ox, y + oy, c);
                }
                if (woven != null && Is(Trait.Grain))
                {
                    var hand = new Hand();
                    float way = Distance(fromX, fromY, hx, hy);
                    for (float d = 0; d <= way; d += 0.5f)
                    {
                        float u = d / System.Math.Max(1, way);
                        float x = fromX + (hx - fromX) * u, y = fromY + (hy - fromY) * u;
                        // Out of nothing in shreds that run along it.
                        if (u < 0.45f && PixelNoise.Value((int)(d / 3) - frame / 2, 0, 97) > 0.35f + u * 1.4f) continue;
                        // Narrow at the joint before the palm.
                        float r = (1.2f + 1.6f * u - (u > 0.72f && u < 0.9f ? 0.7f : 0)) * size;
                        hand.Ball(x, y, r, 0, 0, 0, -0.35f * (1 - u));
                        // A sinew along it.
                        if (u > 0.35f && r > 1.6f) hand.Ball(x, y - r * 0.25f, 0.5f, 0, r, 0, 0.2f);
                    }
                    hand.Ball(hx, hy, 4.2f * size, 1, 0, 0, -0.1f);
                    for (int finger = 0; finger < 4; finger++)
                    {
                        float fan = (finger - 1.5f) * (0.62f - 0.3f * p.Rake);
                        double a = aim + fan;
                        float x = hx + (float)System.Math.Cos(a) * 3.2f * size, y = hy + (float)System.Math.Sin(a) * 3.2f * size;
                        // The bone of it goes on into the palm.
                        for (float into = 0; into <= 3; into += 0.5f)
                            hand.Ball(x - (float)System.Math.Cos(a) * into * size, y - (float)System.Math.Sin(a) * into * size, 0.8f * size, 1, 3.6f * size, 0, 0.1f - into * 0.12f);
                        float reach = (finger == 0 ? 9.5f : finger == 3 ? 10.5f : 13) * size;
                        for (float d = 0; d <= reach; d += 0.5f)
                        {
                            float u = d / reach;
                            double bend = a - fan * 1.5f * u * u + (ax > 0.3f ? 1 : 0) * 0.9f * u * u;
                            x += (float)System.Math.Cos(bend) * 0.5f;
                            y += (float)System.Math.Sin(bend) * 0.5f;
                            // Knuckles stand out, the bone between them is thin.
                            float knuckle = System.Math.Max(0, 1 - System.Math.Abs(u - 0.08f) * 9) + System.Math.Max(0, 1 - System.Math.Abs(u - 0.42f) * 9);
                            float r = (1.55f - 1.15f * u + 0.35f * knuckle) * size;
                            hand.Ball(x, y, r, 2 + finger, (2.4f + (finger == 1 || finger == 2 ? 1.2f : 0)) * size, u > 0.66f ? System.Math.Min(1, 0.7f + (u - 0.66f) * 2) : 0, 0.3f * knuckle - 0.15f);
                        }
                    }
                    hand.Draw(Put, tip, Is(Trait.Light));
                    return;
                }
                // Outline first, then the dark of it, then the lit edges.
                for (int pass = 0; pass < 3; pass++)
                {
                    float grow = pass == 0 ? 1 : 0;
                    // The wrist: wisps near the body, whole toward the palm.
                    float span = Distance(fromX, fromY, hx, hy);
                    for (float d = 0; d <= span; d += 0.5f)
                    {
                        float u = d / System.Math.Max(1, span);
                        float x = fromX + (hx - fromX) * u, y = fromY + (hy - fromY) * u;
                        if (u < 0.45f && PixelNoise.Value(R(x), R(y) + frame / 2, 97) > 0.35f + u) continue;
                        if (pass < 2) Dot(x, y, (1.2f + 1.6f * u) * size + grow, pass == 0 ? VoidDeep : VoidMain);
                        else if (u > 0.3f) Put(x + 1, y + (1.2f + 1.6f * u) * size - 1, VoidDark);
                    }
                    if (pass < 2) Dot(hx, hy, 4.2f * size + grow, pass == 0 ? VoidDeep : VoidMain);
                    else Dot(hx + 0.5f, hy + 0.5f, 2.2f * size, VoidDark);
                    for (int finger = 0; finger < 4; finger++)
                    {
                        // Spread wide while raised, closing as it rakes; each hooked in toward the middle.
                        float fan = (finger - 1.5f) * (0.62f - 0.3f * p.Rake);
                        double a = aim + fan;
                        float x = hx + (float)System.Math.Cos(a) * 3.2f * size, y = hy + (float)System.Math.Sin(a) * 3.2f * size;
                        float reach = (finger == 0 || finger == 3 ? 10 : 13) * size;
                        for (float d = 0; d <= reach; d += 0.5f)
                        {
                            float u = d / reach;
                            double bend = a - fan * 1.5f * u * u + (ax > 0.3f ? 1 : 0) * 0.9f * u * u;
                            x += (float)System.Math.Cos(bend) * 0.5f;
                            y += (float)System.Math.Sin(bend) * 0.5f;
                            float r = (1.7f - 1.1f * u) * size;
                            if (pass < 2) Dot(x, y, r + grow * 0.8f, pass == 0 ? VoidDeep : u > 0.72f ? tip : VoidMain);
                            else if (u < 0.7f && r > 1) Put(x + 1, y + 1, VoidDark);
                        }
                    }
                }
            }

            if (p.Rake < 0.5f) Claw();
            if (data.OrbBehind) Orb(canvas, orbX, orbY, orbR, p, frame, phase, Put);
            Stars(false);

            // Where an arm lay over the body, the body under it (dark) so moving it opens no hole.
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    var part = data.Parts[x, y];
                    if (part != Part.Arm && part != Part.Off) continue;
                    bool left = false, right = false;
                    for (int k = 1; k <= 6; k++)
                    {
                        if (x - k >= 0 && (data.Parts[x - k, y] == Part.Body || data.Parts[x - k, y] == Part.Hem)) left = true;
                        if (x + k < 64 && (data.Parts[x + k, y] == Part.Body || data.Parts[x + k, y] == Part.Hem)) right = true;
                    }
                    // The empty arm hangs at the cape's edge: its place is the cape's wherever there is cape beside it.
                    if (part == Part.Off ? !left && !right : !left || !right) continue;
                    var lean = LeanAt(y);
                    at = new Mark { X = (byte)x, Y = (byte)y, Near = NearBody, Under = true };
                    if (!Dissolved(x, y)) PutDown(x + lean.X, y + lean.Y, y + 1 + lean.Y, Underlay);
                }

            // Bent, the head opens nothing behind it: the hood is there.
            if (p.Bow > 0.6f && p.Fade < 0.3f)
                for (int y = R(data.HeadY); y < 64; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        if (data.Parts[x, y] != Part.Head) continue;
                        var lean = LeanAt(y);
                        at = new Mark { X = (byte)x, Y = (byte)y, Near = NearBody, Under = true };
                        PutDown(x + lean.X, y + lean.Y, y + 1 + lean.Y, Underlay);
                    }

            // The body, then the hem below it, the arms over them, the head and crown on top.
            float hemRows = System.Math.Max(1, data.Bottom - data.HemTop);
            foreach (var layer in new[] { Part.Hem, Part.Body, Part.Off, Part.Arm, Part.Head, Part.Crown, Part.Eye })
            {
                if (layer == Part.Arm && woven != null && Is(Trait.Joined) && p.Fade < 0.3f)
                    Sleeve(canvas, marks, u =>
                    {
                        float x = data.ShoulderX + (data.HandX - data.ShoulderX) * u, y = data.ShoulderY + (data.HandY - data.ShoulderY) * u + 1;
                        var a = ArmShift(x, y, data.ShoulderX, data.ShoulderY, data.ArmLength, p.ArmUp, p.ArmAhead, p.ArmOut, data.ArmSide);
                        var lean = LeanAt(y);
                        return (x + a.X + lean.X + Margin + shake, floor - (floor - (y + a.Y + lean.Y + drop)) * stretch);
                    }, flow);
                byte near = layer == Part.Arm ? NearArm : layer == Part.Head || layer == Part.Crown || layer == Part.Eye ? NearHead : NearBody;
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        var part = data.Parts[x, y];
                        if (part != layer) continue;
                        if (Dissolved(x, y)) continue;
                        var c = image[x, y];
                        at = new Mark { X = (byte)x, Y = (byte)y, Near = near };
                        if (Edge(x, y))
                        {
                            c = VoidLight;
                            at = default;
                        }
                        var lean = LeanAt(y);
                        float px = x + lean.X, py = y + lean.Y;
                        bool heads = part == Part.Head || part == Part.Crown || part == Part.Eye;
                        if (heads) (px, py) = (px + bowX, py + bowY);
                        else if (part != Part.Hem) py += Tilts(x, y);
                        // How far a spread hem's pixel is pushed out from its neighbour toward the middle (filled).
                        float spreadFill = 0;
                        switch (part)
                        {
                            case Part.Hem:
                            {
                                // Spread out the further down, swaying, the last rows fraying into motes.
                                float v = (y - data.HemTop) / hemRows;
                                float sway = (0.6f + fray) * (float)System.Math.Sin(y * 0.5f + flow + x * 0.15f) * v;
                                float spread = p.Spread + (x > data.MiddleX ? p.Right : p.Left);
                                var hem = HemAt(y);
                                px = data.MiddleX + (px - data.MiddleX) * (1 + spread * v) + sway + hem.X;
                                py += hem.Y;
                                spreadFill = (x > data.MiddleX ? -1 : 1) * spread * v;
                                int fromBottom = data.Bottom - y;
                                float band = 1.5f + fray * 6;
                                // Shorter by whole strips, each by its own length, and only some of it still drifting below.
                                bool strips = woven != null && Is(Trait.Rough);
                                if (strips && woven.Ends[x] - y < fray * 7 * PixelNoise.Value(x / 2, data.Top, 92) - 0.8f)
                                {
                                    if (PixelNoise.Value(x, y, 93) > 0.3f) continue;
                                    fromBottom = -1;
                                }
                                if (fromBottom < 0 || !strips && fromBottom < band && PixelNoise.Value(x, y, 92) < (1 - fromBottom / band) * 0.85f)
                                {
                                    // A mote let go, drifting down and away.
                                    float drift = (frame + x * 3) % 4;
                                    motes.Add((R(px + (x > data.MiddleX ? 1 : -1) * drift * 0.5f) + Margin + shake, R(floor - (floor - (py + 1 + drift + drop)) * stretch),
                                        ((x + y) & 1) == 0 ? VoidMain : VoidDark));
                                    continue;
                                }
                                if (v > 0.7f && phase >= 3 && c.R + c.B > 200) c = c.Mix(VoidLight, 0.3f);
                                break;
                            }
                            case Part.Arm:
                            {
                                var a = ArmShift(x, y, data.ShoulderX, data.ShoulderY, data.ArmLength, p.ArmUp, p.ArmAhead, p.ArmOut, data.ArmSide);
                                // Stretched, an arm leaves no gaps: it is put down along the way from its shoulder.
                                Along(px, py, a.X, a.Y, c);
                                px += a.X;
                                py += a.Y;
                                break;
                            }
                            case Part.Off:
                            {
                                var a = ArmShift(x, y, data.OffShoulderX, data.OffShoulderY, data.OffLength, p.OffUp, p.OffAhead, p.OffOut, data.OffSide);
                                Along(px, py, a.X, a.Y, c);
                                px += a.X;
                                py += a.Y;
                                break;
                            }
                            case Part.Crown:
                            {
                                // The ice of the crown lit by his anger; violet in the last phase.
                                float heat = System.Math.Max(0, (glow - 0.45f) * 1.4f);
                                if (c.R + c.G + c.B > 180) c = c.Mix(phase >= 3 ? Rage : FrostHot, heat * 0.6f);
                                c = c.Mix(Underlay, 0.8f * p.Out);
                                break;
                            }
                            case Part.Eye:
                                c = phase >= 3 ? EyeLit.Mix(Rage, 0.6f).Mix(FrostHot, glow * 0.4f) : glow < 0.5f ? EyeDim.Mix(EyeLit, glow * 2) : EyeLit.Mix(FrostHot, (glow - 0.5f) * 2);
                                c = c.Mix(Underlay, 0.9f * p.Out);
                                break;
                        }
                        if (part == Part.Arm || part == Part.Off) PutDown(px, py, py + 1, c);
                        else if (y == 63 || data.Parts[x, y + 1] == Part.None) Put(px, py, c);
                        else
                        {
                            float below = y + 1 + LeanAt(y + 1).Y + (heads ? bowY : part == Part.Hem ? HemAt(y + 1).Y : Tilts(x, y + 1));
                            PutDown(px, py, below, c);
                            if (System.Math.Abs(spreadFill) > 0.25f) PutDown(px + spreadFill * 1.5f, py, below, c);
                        }
                        if (heads && helm != null)
                        {
                            int hx = R(px) + Margin + shake, hy = R(floor - (floor - (py + drop)) * stretch);
                            if (canvas.Inside(hx, hy)) helm[hx, hy] = true;
                        }
                    }
            }
            if (woven != null) Light(canvas, marks, woven, phase);
            at = default;
            if (helm != null)
                for (int y = 0; y < Height; y++)
                    for (int x = 0; x < Width; x++)
                    {
                        if (canvas[x, y].A > 0) continue;
                        // Hung, it is kept off the floor's light by twice as much.
                        int off = p.Broken > 0.5f ? 2 : 1;
                        bool by = false;
                        for (int oy = -off; oy <= off && !by; oy++)
                            for (int ox = -off; ox <= off && !by; ox++)
                                by = System.Math.Abs(ox) + System.Math.Abs(oy) <= off && x + ox >= 0 && x + ox < Width && y + oy >= 0 && y + oy < Height && helm[x + ox, y + oy];
                        if (by) canvas[x, y] = VoidDeep;
                    }

            // Burning eyes light the helm about them.
            if (glow > 0.7f)
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        if (data.Parts[x, y] != Part.Eye || Dissolved(x, y)) continue;
                        var lean = LeanAt(y);
                        foreach (var (ox, oy) in new[] { (1, 0), (-1, 0) })
                        {
                            int nx = x + ox;
                            if (nx < 0 || nx > 63 || data.Parts[nx, y] != Part.Head) continue;
                            int cx = R(nx + lean.X + bowX) + Margin + shake, cy = R(floor - (floor - (y + lean.Y + bowY + drop)) * stretch);
                            if (canvas.Inside(cx, cy) && canvas[cx, cy].A > 0) canvas[cx, cy] = canvas[cx, cy].Mix(phase >= 3 ? Rage : EyeLit, 0.45f);
                        }
                    }

            if (p.Rake >= 0.5f) Claw();
            if (!data.OrbBehind) Orb(canvas, orbX, orbY, orbR, p, frame, phase, Put);
            if (p.Spark > 0.5f)
            {
                // A point of light drawn up after the orb, between it and his hand.
                float sy = orbY + orbR + p.Spark;
                Put(orbX, sy, FrostHot);
                Put(orbX, sy + 1, Frost);
                Put(orbX, sy + 2, VoidMain);
            }
            Stars(true);

            // Sunk into a rift: everything under the floor is gone, the rift's far rim behind, its near rim over.
            var result = new PixelImage(Width, Height);
            bool rift = p.Sink >= 3;
            float middle = data.MiddleX + Margin + shake;
            float half = data.HalfWidth * System.Math.Min(1.1f, 0.5f + p.Sink / 60);
            if (rift) RiftRim(result, middle, floor, half, false, frame);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    var c = canvas[x, y];
                    if (c.A == 0) continue;
                    if (rift && y > floor) continue;
                    // Just above the rift he is lit by it.
                    if (rift && y > floor - 3) c = c.Mix(VoidMain, 0.4f);
                    result[x, y] = c;
                    joints.Top = System.Math.Min(joints.Top, y);
                    joints.Bottom = System.Math.Max(joints.Bottom, y);
                    joints.Left = System.Math.Min(joints.Left, x);
                    joints.Right = System.Math.Max(joints.Right, x);
                }
            foreach (var (mx, my, mc) in motes)
                if (result.Inside(mx, my) && result[mx, my].A == 0 && !(rift && my > floor)) result[mx, my] = mc;
            if (rift) RiftRim(result, middle, floor, half, true, frame);
            var headLean = LeanAt(data.HeadY);
            joints.HeadX = data.HeadX + headLean.X + bowX + Margin;
            joints.HeadY = R(floor - (floor - (data.HeadY + headLean.Y + bowY + drop)) * stretch);
            return result;

            // Stars turning round his crown, behind him on the far side of the ring and over him on the near side.
            void Stars(bool near)
            {
                if (p.Sink > 40 || p.Out > 0.5f) return;
                for (int k = 0; k < stars; k++)
                {
                    float a = starTurn + k * 2 * (float)System.Math.PI / stars;
                    float sin = (float)System.Math.Sin(a);
                    if (near != (sin >= 0)) continue;
                    float sx = starX + 12 * (float)System.Math.Cos(a), sy = starY - 3 + 3.5f * sin;
                    bool big = (int)(flow / (2 * System.Math.PI) * stars) % stars == k;
                    var core = phase >= 3 ? Rage : FrostHot;
                    Put(sx, sy, core);
                    if (big)
                        foreach (var (ox, oy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) Put(sx + ox, sy + oy, phase >= 3 ? VoidLight : Frost);
                }
            }
        }

        // The black orb: a dark core with a violet rim and a pale glint, a ring of light turning round it when it burns,
        // frost turning about it while it gathers.
        static void Orb(PixelImage canvas, float cx, float cy, float r, Pose p, int frame, int phase, System.Action<float, float, Rgba> put)
        {
            if (p.Broken > 0.05f)
            {
                // Its hoop in two pieces, open below, hanging under his hand; coming away from each other and down past 1.
                float wide = 4.4f, away = 0.8f * System.Math.Min(1, p.Broken) + 5 * System.Math.Max(0, p.Broken - 1), falls = 10 * System.Math.Max(0, p.Broken - 1) * System.Math.Max(0, p.Broken - 1);
                for (int side = -1; side <= 1; side += 2)
                    for (int k = 0; k < 9; k++)
                    {
                        // From near the top round to short of the bottom.
                        float a = (-82 + k * (138 - 6) / 8f) * (float)System.Math.PI / 180;
                        put(cx + side * (away + wide * (float)System.Math.Cos(a)), cy + 3 + falls + wide * (float)System.Math.Sin(a), k == 1 || k == 8 ? VoidLight : VoidMain);
                    }
            }
            if (r <= 0) return;
            float glow = System.Math.Max(0, System.Math.Min(1, p.Glow + (phase >= 3 ? 0.25f : phase >= 2 ? 0.12f : 0)));
            int reach = (int)System.Math.Ceiling(r) + 1;
            for (int dy = -reach; dy <= reach; dy++)
                for (int dx = -reach; dx <= reach; dx++)
                {
                    float d = (float)System.Math.Sqrt(dx * dx + dy * dy);
                    if (d > r) continue;
                    var c = d > r - 1.1f ? (phase >= 3 ? VoidLight : VoidMain) : d > r - 2.1f ? VoidDark : VoidDeep;
                    if (dx == -1 && dy == -1 && r >= 2) c = phase >= 3 ? Rage : VoidLight;
                    if (dx == 1 && dy == 1 && r >= 3) c = Frost.Mix(VoidMain, 0.5f);
                    put(cx + dx, cy + dy, c);
                }
            if (glow > 0.5f || phase >= 2)
            {
                // The ring of light round it, turning (always from the second phase on); broken when it burns.
                // Whole while nothing is about to come of it, a light running round it.
                float ring = r + 1.6f;
                bool whole = p.Glow < 0.78f;
                int dots = whole ? 24 : 8;
                for (int k = 0; k < dots; k++)
                {
                    if (!whole && ((k + frame) & 3) == 3) continue;
                    float a = k * 2 * (float)System.Math.PI / dots + (whole ? 0 : frame * (float)System.Math.PI / 8);
                    put(cx + ring * (float)System.Math.Cos(a), cy + ring * 0.8f * (float)System.Math.Sin(a), glow > 0.85f || whole && (k + 24 - frame * 3 % 24) % 24 < 3 ? VoidLight : VoidMain);
                }
            }
            int motes = (int)(p.Frost * 4);
            for (int k = 0; k < motes; k++)
            {
                // Frost drawn round it and in.
                float a = k * 2.4f + frame * 0.7f, far = r + 3 + ((frame + k * 2) % 4);
                put(cx + far * (float)System.Math.Cos(a), cy + far * 0.8f * (float)System.Math.Sin(a), (k & 1) == 0 ? FrostHot : Frost);
            }
        }

        // The rift he rises out of or sinks into: a dark ellipse with specks of stars, a rim of violet light, the far half
        // behind him and the near half over where he goes into it.
        static void RiftRim(PixelImage image, float middle, int line, float half, bool near, int frame)
        {
            float rx = half + 4, ry = 3 + half * 0.25f;
            for (int y = (int)(line - ry - 1); y <= line + ry + 1; y++)
                for (int x = (int)(middle - rx - 1); x <= middle + rx + 1; x++)
                {
                    if (!image.Inside(x, y)) continue;
                    if (near != (y >= line)) continue;
                    float u = (x - middle) / rx, v = (y - line) / ry;
                    float d = (float)System.Math.Sqrt(u * u + v * v);
                    if (d > 1) continue;
                    if (near && image[x, y].A > 0 && d < 0.8f) continue;
                    var c = d > 0.86f ? ((x + frame) % 5 == 0 ? Frost : VoidLight) : d > 0.7f ? VoidMain : VoidDeep;
                    // Stars far down in it, twinkling.
                    if (d < 0.7f && PixelNoise.Value(x, y, 93 + frame / 3) > 0.93f) c = VoidLight;
                    image[x, y] = c.WithAlpha(d > 0.86f ? 230 : 245);
                }
        }
    }
}
