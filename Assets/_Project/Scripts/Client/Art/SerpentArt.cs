using System.Collections.Generic;

namespace Game.Client
{
    // What the tide serpent is doing, which picks its frame (WorldView.Serpent.cs, Docs/Bosses.md 물살 뱀). A great sea
    // serpent coiled in three loops with its head raised on a tall neck. Every attack has its own wind-up of the whole
    // body: the head drawn back low and the coils wound tight, then the body lashed across ahead (Coil, Lash); the head
    // reared back with the throat swelling, then thrust out spitting a jet (Draw, Spit); swelling all over, then the
    // head thrown up as bubbles burst from it (Puff, Burst); the head dipped to the water ahead and the coils sinking,
    // then a lunge low along the floor (Dive, Surge); the coils winding round and sinking, then churning (Wind,
    // Whirl); towering up, then the head crashing down (Loom, Crash); the fin frills flared wide and the head low, then
    // a blow straight down (Flare, Slam); rearing as high as it goes, the throat full, then a spout thrown at the roof
    // (Rise, Spout); a threat with the frills spread and the head high.
    enum SerpentPose
    {
        Idle,
        Walk,
        Coil,
        Lash,
        Draw,
        Spit,
        Puff,
        Burst,
        Dive,
        Surge,
        Wind,
        Whirl,
        Loom,
        Crash,
        Flare,
        Slam,
        Rise,
        Spout,
        Roar,
        // Its entrance: under the water of its flooded hall with only ripples to show, bubbles rising, the head breaking
        // the surface, the whole body rising out of it with the frills flared, and down to rest.
        Enter,
        // Swimming under the water: its fin and the water parted behind it (SerpentArt.Body.cs).
        Fin,
        // Spent on nobody (UltimateRule): the head come down flat ahead of the coils, breathing there.
        Broken,
        // Head first into the water, a blow felt, and its fall (SerpentArt.Motion.cs).
        Plunge,
        Flinch,
        Fall,
        // Setting off, coming to a stop, and turning where it lies (SerpentArt.Motion.cs).
        Start,
        Halt,
        Turn,
    }

    // The tide serpent of the underground lake (2026-11-28): one picture of the local image models (Z-Image-Turbo with a
    // pixel-art LoRA, turned eight ways by Qwen-Image-Edit with the multiple-angles LoRA, Docs/ArtSources.md) cut to
    // five views; every pose is made in code: the head and the neck above the coils moved apart from them (the neck
    // bending from where it leaves the coils), the fin frills flared, the throat swollen, the coils squashed,
    // swollen and writhing, the whole body sunk into the water behind a ring of ripples, and the eyes lit. Faces right.
    static partial class SerpentArt
    {
        public const int Width = 96;
        public const int Height = 92;
        // Rows under its coils; WorldView stands the picture on this row (Pivot).
        public const int Floor = 4;
        // How tall the body itself stands, for the name and marks over it.
        public const int BodyHeight = 50;

        // Room round the picture for the head thrust out and reared up.
        const int Margin = 16;
        const int Headroom = 26;
        // The row of the picture its coils rest on.
        const int Ground = 61;

        enum Part : byte
        {
            None,
            Head,
            Neck,
            Coils,
            Eye,
        }

        // What it knows about a view: its colours and parts, which way it faces on the screen, where the neck leaves
        // the coils (Base) and meets the head (Joint), the middle of the head, the middle and half width of the coils.
        sealed class ViewData
        {
            public PixelImage Image;
            public Part[,] Parts;
            public float AheadX, AheadY;
            public float Base, Joint;
            public float HeadX, HeadY;
            public float MiddleX, HalfWidth;
            public float[] NeckMiddle;
            // The top row of the coils, the lowest of the neck and of the head, and the coil hidden under the neck.
            public int CoilTop, NeckBottom, HeadBottom;
            public List<(int X, int Y, int From)> Under;
            public HashSet<int> Stubs, Jaw, Beside;
            // The tail's colours, taken from the coils of the picture: its outline, scales, lit back and pale belly.
            public Rgba TailDark, TailMain, TailLight, TailBelly;
        }

        static readonly Dictionary<BossView, ViewData> Views = new Dictionary<BossView, ViewData>();

        static Part PartOf(char c) => c switch
        {
            'H' => Part.Head,
            'N' => Part.Neck,
            'C' => Part.Coils,
            'E' => Part.Eye,
            _ => Part.None,
        };

        static ViewData ViewOf(BossView view)
        {
            if (Views.TryGetValue(view, out var known)) return known;
            var (rows, parts) = view switch
            {
                BossView.Front => (FrontRows, FrontParts),
                BossView.FrontSide => (FrontSideRows, FrontSideParts),
                BossView.Side => (SideRows, SideParts),
                BossView.BackSide => (BackSideRows, BackSideParts),
                _ => (BackRows, BackParts),
            };
            var data = new ViewData { Image = PixelImage.FromRows(Palette, rows), Parts = new Part[64, 64], NeckMiddle = new float[64] };
            float headX = 0, headY = 0;
            int heads = 0, top = 64, bottom = -1, left = 64, right = -1;
            data.CoilTop = 64;
            for (int y = 0; y < 64; y++)
            {
                float neckSum = 0;
                int neckCount = 0;
                for (int x = 0; x < 64; x++)
                {
                    var part = PartOf(parts[y][x]);
                    data.Parts[x, y] = part;
                    if (part == Part.Head || part == Part.Eye)
                    {
                        headX += x;
                        headY += y;
                        heads++;
                        data.HeadBottom = y;
                    }
                    if (part == Part.Neck)
                    {
                        top = System.Math.Min(top, y);
                        bottom = System.Math.Max(bottom, y);
                        neckSum += x;
                        neckCount++;
                    }
                    if (part == Part.Coils)
                    {
                        left = System.Math.Min(left, x);
                        right = System.Math.Max(right, x);
                        data.CoilTop = System.Math.Min(data.CoilTop, y);
                    }
                }
                data.NeckMiddle[y] = neckCount > 0 ? neckSum / neckCount : 32;
            }
            var shades = new List<Rgba>();
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                    if (data.Parts[x, y] == Part.Coils) shades.Add(data.Image[x, y]);
            shades.Sort((a, b) => (a.R + a.G + a.B).CompareTo(b.R + b.G + b.B));
            if (shades.Count > 0)
            {
                data.TailDark = shades[shades.Count / 20];
                data.TailMain = shades[shades.Count * 55 / 100];
                data.TailLight = shades[shades.Count * 80 / 100];
                data.TailBelly = shades[shades.Count * 97 / 100];
            }
            data.HeadX = heads > 0 ? headX / heads : 32;
            data.HeadY = heads > 0 ? headY / heads : 16;
            data.Joint = top;
            data.NeckBottom = bottom;
            data.Under = UnderNeck(data.Parts);
            data.Stubs = Stubs(data.Parts, data.CoilTop);
            data.Jaw = JawOf(data.Parts);
            data.Beside = view == BossView.Side ? CoilBeside(data) : new HashSet<int>();
            data.Under.RemoveAll(u => data.Beside.Contains(u.Y * 64 + u.X));
            // The neck bends from a little above where it goes into the coils.
            data.Base = bottom - (bottom - top) * 0.2f;
            data.MiddleX = (left + right) / 2f;
            data.HalfWidth = (right - left) / 2f + 2;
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

        // ---- A pose: the head thrust ahead (pixels) and raised; the fin frills flared; the throat swollen; the coils
        // swollen, squashed (below 0) or stretched, writhing (pixels of sway); the body sunk into the water (pixels),
        // shaken; how brightly the eyes burn (0 to 1); how much water it throws. ----

        struct Pose
        {
            public float HeadAhead, HeadUp, Flare, Throat, Swell, Squash, Writhe, Deep, Shake, Glow, Spray, Tail, Swing;
            // How far the sway has run from the head to the tail (radians); a swelling so many pixels wide, so far down the
            // body (0 the head, 1 the lowest coil); the coils pushed ahead of where it stands; its fin up out of the water.
            public float Wave, Bulge, Ripple, Shove, Fin;
            // How it bends where it is not striking (SerpentArt.Bend.cs).
            public Bend Bent;
        }

        static Pose P(float headAhead = 0, float headUp = 0, float flare = 0, float throat = 0, float swell = 0, float squash = 0,
            float writhe = 0, float deep = 0, float shake = 0, float glow = 0.25f, float spray = 0, float tail = 0, float swing = 0) =>
            new Pose
            {
                HeadAhead = headAhead, HeadUp = headUp, Flare = flare, Throat = throat, Swell = swell, Squash = squash,
                Writhe = writhe, Deep = deep, Shake = shake, Glow = glow, Spray = spray, Tail = tail, Swing = swing,
            };

        static readonly Pose Rest = P();

        static Pose Lerp(Pose a, Pose b, float u)
        {
            float L(float x, float y) => x + (y - x) * u;
            var p = P(L(a.HeadAhead, b.HeadAhead), L(a.HeadUp, b.HeadUp), L(a.Flare, b.Flare), L(a.Throat, b.Throat), L(a.Swell, b.Swell),
                L(a.Squash, b.Squash), L(a.Writhe, b.Writhe), L(a.Deep, b.Deep), L(a.Shake, b.Shake), L(a.Glow, b.Glow), L(a.Spray, b.Spray),
                L(a.Tail, b.Tail), L(a.Swing, b.Swing));
            (p.Wave, p.Bulge, p.Ripple, p.Shove, p.Fin) = (L(a.Wave, b.Wave), L(a.Bulge, b.Bulge), L(a.Ripple, b.Ripple), L(a.Shove, b.Shove), L(a.Fin, b.Fin));
            p.Bent = Bend.Lerp(a.Bent, b.Bent, u);
            return p;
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
        // strike, the rebound, held (the head down on the floor: the opening to hit back), pulled back, back to rest;
        // and the slow parts of the entrance.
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
            Stage.Strike => 0.05f,
            Stage.Rebound => 0.08f,
            Stage.Held => 0.12f,
            Stage.Pull => 0.07f,
            Stage.Recover => 0.065f,
            _ => 0.085f,
        };

        // A blow laid out from key poses: each stage moves from the pose before to its own over so many frames.
        static (Pose[] Frames, Stage[] Stages) Expand(Pose from, params (Stage Stage, int Frames, Pose To)[] stages)
        {
            var frames = new List<Pose>();
            var kinds = new List<Stage>();
            var last = from;
            bool rests = stages[stages.Length - 1].Stage == Stage.Recover;
            foreach (var (stage, count, to) in stages)
            {
                for (int i = 1; i <= count; i++)
                {
                    float u = i / (float)count;
                    float eased = stage == Stage.Swing ? u * u : u * u * (3 - 2 * u);
                    var pose = Lerp(last, to, eased);
                    // Back to rest the head comes first and the coils are drawn in after it.
                    if (stage == Stage.Pull || stage == Stage.Recover) pose = Led(last, to, Smooth(u * 1.15f), Smooth(u * 1.1f - 0.1f));
                    // Lying where it struck it still heaves.
                    if (stage == Stage.Held)
                    {
                        pose.HeadUp += 0.9f * (float)System.Math.Sin(u * System.Math.PI);
                        pose.Squash += 0.02f * (float)System.Math.Sin(u * System.Math.PI);
                        pose.Writhe += pose.Writhe < 0 ? -1 : 1;
                    }
                    (pose.Wave, pose.Bulge, pose.Ripple) = (0.55f * frames.Count, stage >= Stage.Rebound && stage <= Stage.Recover ? 1.6f * (1 - u * (stage == Stage.Recover ? 1 : 0)) : 0, (0.12f * frames.Count) % 1.1f);
                    frames.Add(pose);
                    kinds.Add(stage);
                }
                // Past where it struck before it stops.
                if (stage == Stage.Strike && rests)
                {
                    var over = Lerp(frames[System.Math.Max(0, frames.Count - 2)], frames[frames.Count - 1], 1.18f);
                    (over.Swell, over.Throat, over.Spray, over.Deep, over.Glow) = (to.Swell, to.Throat, to.Spray, to.Deep, to.Glow);
                    over.Swing = System.Math.Min(1.06f, over.Swing);
                    frames.Add(over);
                    kinds.Add(Stage.Strike);
                }
                last = to;
            }
            return (frames.ToArray(), kinds.ToArray());
        }

        // ---- The wind-ups' last poses, and the blows out of them. ----

        // The tail reared out of the water behind it as tall as the head stood, hooked over to come down (the tell of
        // the sweep, read without a mark on the floor: Docs/BossRedesign.md 9); the head ducked low and back behind
        // its coils, the coils wound tight, flat and wide.
        static readonly Pose Coiled = P(-8, -10, 1, swell: 0.07f, squash: -0.2f, writhe: 3.5f, glow: 0.6f, tail: 1);
        // Reared back with the head high, the frills up, the throat swelling with water.
        static readonly Pose Drawn = P(-6, 7, 2, 3, squash: 0.05f, glow: 0.9f);
        // Swollen all over, the head pulled in, the frills half up.
        static readonly Pose Puffed = P(-2, 2, 1.5f, 2.5f, 0.09f, -0.06f, glow: 0.7f);
        // The head dipped to the floor ahead, the coils going down into the water.
        static readonly Pose Dived = P(6, -11, 0, squash: -0.06f, deep: 6, glow: 0.6f);
        // The coils wound round and sinking, the head up and shaking.
        static readonly Pose Wound = P(0, 4, 2, swell: 0.03f, squash: -0.08f, writhe: 2, deep: 5, shake: 0.5f, glow: 0.8f);
        // Towering up as tall as the neck reaches, the frills spread.
        static readonly Pose Loomed = P(-3, 15, 3, squash: 0.1f, glow: 1);
        // The frills flared wide, the head raised a little between them to come down.
        static readonly Pose Flared = P(1, 3, 5, 1, squash: -0.02f, glow: 1);
        // Reared as high as it goes, the throat full, the frills wide, trembling.
        static readonly Pose Risen = P(-2, 19, 4, 2.5f, squash: 0.14f, shake: 0.4f, glow: 1);
        static readonly Pose RoarTop = P(-3, 10, 5, 1, squash: 0.06f, shake: 0.6f, glow: 1);

        // Partway from the coil into the lash, the tail so far up and so far round.
        static Pose Swung(float along, float tail, float swing)
        {
            var pose = Lerp(Coiled, P(6, -3, 1, squash: 0.02f, writhe: -2, glow: 0.5f), along);
            pose.Tail = tail;
            pose.Swing = swing;
            return pose;
        }

        // Out of the coil: the head and the body lashed across ahead, low, the water thrown off it.
        static readonly (Pose[] Frames, Stage[] Stages) LashBlow = Expand(Coiled,
            // The tail comes down in even steps (a tall thing falling all at once reads as a cut), then round.
            (Stage.Swing, 1, Swung(0.15f, 0.92f, 0.12f)),
            (Stage.Swing, 1, Swung(0.35f, 0.84f, 0.18f)),
            (Stage.Swing, 1, Swung(0.55f, 0.76f, 0.25f)),
            (Stage.Swing, 1, Swung(0.75f, 0.66f, 0.33f)),
            (Stage.Swing, 1, Swung(1, 0.5f, 0.8f)),
            (Stage.Strike, 1, P(10, -5, 2, squash: -0.04f, writhe: -3.5f, glow: 0.6f, spray: 0.7f, tail: 0.5f, swing: 1)),
            (Stage.Rebound, 1, P(9, -5, 1, squash: -0.03f, writhe: -2.5f, glow: 0.5f, tail: 0.48f, swing: 0.95f)),
            (Stage.Held, 3, P(9, -5, 1, squash: -0.03f, writhe: -2, glow: 0.4f, tail: 0.46f, swing: 1)),
            (Stage.Pull, 2, P(4, -2, 0, writhe: -1, tail: 0.25f, swing: 1)),
            (Stage.Recover, 9, Rest));

        // The head thrust out and down: a jet of water out of its jaws, the throat emptying.
        static readonly (Pose[] Frames, Stage[] Stages) SpitBlow = Expand(Drawn,
            (Stage.Swing, 2, P(3, 4, 2, 2, glow: 1)),
            (Stage.Strike, 1, P(9, 0, 3, -0.5f, squash: -0.04f, glow: 1, spray: 1)),
            (Stage.Rebound, 3, P(7, 1, 2, 0, glow: 0.7f, spray: 0.5f)),
            (Stage.Held, 2, P(6, 1, 1, glow: 0.5f)),
            (Stage.Recover, 11, Rest));

        // The head thrown up as it bursts: the swelling let go all at once.
        static readonly (Pose[] Frames, Stage[] Stages) BurstBlow = Expand(Puffed,
            (Stage.Swing, 2, P(-1, 7, 2, 1, 0.04f, 0.04f, glow: 0.9f)),
            (Stage.Strike, 1, P(-2, 11, 4, -0.5f, -0.02f, 0.1f, glow: 1, spray: 1)),
            (Stage.Rebound, 3, P(-1, 7, 3, 0, 0, 0.04f, glow: 0.7f, spray: 0.5f)),
            (Stage.Held, 2, P(0, 4, 1, glow: 0.5f)),
            (Stage.Recover, 11, Rest));

        // A lunge low along the floor out of the water, the coils pushing it on.
        static readonly (Pose[] Frames, Stage[] Stages) SurgeBlow = Expand(Dived,
            (Stage.Swing, 3, P(11, -9, 1, squash: -0.02f, writhe: 2, deep: 4, glow: 0.7f)),
            (Stage.Strike, 1, P(13, -8, 2, squash: -0.06f, writhe: 2.5f, deep: 3, glow: 0.8f, spray: 1)),
            (Stage.Rebound, 2, P(12, -7, 1, squash: -0.04f, writhe: 1.5f, deep: 2, glow: 0.6f)),
            (Stage.Held, 3, P(12, -7, 1, squash: -0.04f, writhe: 1, deep: 2, glow: 0.5f)),
            (Stage.Pull, 2, P(6, -3, 0, deep: 1)),
            (Stage.Recover, 11, Rest));

        // The coils churning round: the water dragged round with them.
        static readonly (Pose[] Frames, Stage[] Stages) WhirlBlow = Expand(Wound,
            (Stage.Swing, 2, P(1, 5, 2, swell: 0.02f, squash: -0.04f, writhe: -3, deep: 4, glow: 1)),
            (Stage.Strike, 1, P(2, 3, 3, swell: 0.04f, squash: -0.08f, writhe: 4, deep: 4, glow: 1, spray: 1)),
            (Stage.Rebound, 3, P(1, 3, 2, squash: -0.05f, writhe: -3, deep: 3, glow: 0.8f, spray: 0.6f)),
            (Stage.Held, 4, P(0, 3, 1, squash: -0.04f, writhe: 2, deep: 2, glow: 0.6f, spray: 0.3f)),
            (Stage.Recover, 11, Rest));

        // Down from its height: the head crashing onto the floor ahead, held there.
        static readonly (Pose[] Frames, Stage[] Stages) CrashBlow = Expand(Loomed,
            (Stage.Swing, 4, P(8, -4, 2, squash: 0.02f, glow: 1)),
            (Stage.Strike, 1, P(10, -11, 2, squash: -0.1f, glow: 1, spray: 1)),
            (Stage.Rebound, 1, P(9, -9, 1, squash: -0.07f, glow: 0.8f)),
            (Stage.Held, 3, P(9, -9, 1, squash: -0.06f, glow: 0.6f)),
            (Stage.Pull, 2, P(4, -3, 0, squash: -0.02f)),
            (Stage.Recover, 11, Rest));

        // The flared head driven straight down: the water thrown out four ways.
        static readonly (Pose[] Frames, Stage[] Stages) SlamBlow = Expand(Flared,
            (Stage.Swing, 3, P(4, -4, 4, 1, squash: -0.05f, glow: 1)),
            (Stage.Strike, 1, P(5, -9, 2, squash: -0.1f, glow: 1, spray: 1)),
            (Stage.Rebound, 1, P(5, -7, 2, squash: -0.07f, glow: 0.8f)),
            (Stage.Held, 3, P(5, -7, 1, squash: -0.06f, glow: 0.6f)),
            (Stage.Pull, 2, P(2, -2, 0, squash: -0.02f)),
            (Stage.Recover, 9, Rest));

        // The spout thrown at the roof: the head jerked up, water pouring out of its jaws, falling back as rain.
        static readonly (Pose[] Frames, Stage[] Stages) SpoutBlow = Expand(Risen,
            (Stage.Swing, 2, P(-3, 21, 4, 2, squash: 0.15f, glow: 1)),
            (Stage.Strike, 1, P(-2, 23, 5, -0.5f, squash: 0.16f, glow: 1, spray: 1.4f)),
            (Stage.Rebound, 3, P(-1, 18, 4, 0, squash: 0.1f, glow: 1, spray: 1)),
            (Stage.Held, 4, P(-1, 15, 3, 0, squash: 0.08f, glow: 0.8f, spray: 0.6f)),
            (Stage.Recover, 13, Rest));

        static (Pose[] Frames, Stage[] Stages)? BlowOf(SerpentPose pose) => pose switch
        {
            SerpentPose.Lash => LashBlow,
            SerpentPose.Spit => SpitBlow,
            SerpentPose.Burst => BurstBlow,
            SerpentPose.Surge => SurgeBlow,
            SerpentPose.Whirl => WhirlBlow,
            SerpentPose.Crash => CrashBlow,
            SerpentPose.Slam => SlamBlow,
            SerpentPose.Spout => SpoutBlow,
            SerpentPose.Enter => (EnterFrames, EnterStages),
            _ => null,
        };

        // ---- The entrance: under the water with only ripples, bubbles rising; the head breaks the surface and looks
        // about, the whole body rises out with the frills flared, a roar, and down to rest. ----

        static readonly Pose Under = P(0, 0, 0, glow: 0, deep: 46);
        static readonly Pose Peek = With(P(2, 2, 1, glow: 0.4f, deep: 25), bow: -3);
        static readonly (Pose[] Frames, Stage[] Stages) Entrance = Uncoiling(Expand(Under,
            (Stage.Slow, 8, P(0, 0, 0, glow: 0, deep: 45, spray: 0.3f)),
            (Stage.Slow, 6, P(0, 0, 0, glow: 0.2f, deep: 38, shake: 0.6f, spray: 0.4f)),
            (Stage.Slow, 6, Peek),
            (Stage.Slow, 4, With(P(4, 3, 1, glow: 0.6f, deep: 23), bow: -5, aside: 2, roll: 0.15f)),
            // Drawn down into the coils, which spread under it, for the push up out of the water.
            (Stage.Slow, 4, With(P(-2, -3, 0.5f, squash: -0.1f, deep: 21, glow: 0.7f), bow: -7, fold: 0.4f, loose: 0.7f)),
            (Stage.Swing, 5, With(P(-1, 10, 3, squash: 0.08f, deep: 7, glow: 0.9f), bow: -6, loose: 0.2f)),
            (Stage.Strike, 1, With(P(-2, 14, 5, squash: 0.12f, deep: 0, glow: 1, spray: 1.2f), bow: -3)),
            (Stage.Rebound, 3, P(-2, 11, 6, squash: 0.08f, glow: 1, spray: 0.6f)),
            (Stage.Slow, 8, P(-3, 10, 5, 1, squash: 0.06f, shake: 1, glow: 1)),
            (Stage.Slow, 8, Rest)));

        // What the entrance does between its key poses: the neck comes up bent and straightens from its foot to the head, the
        // frills are thrown wide once more at the very top, and on the way down the foot of the neck bends first and the head
        // comes after it, a little too low, and back up.
        static (Pose[] Frames, Stage[] Stages) Uncoiling((Pose[] Frames, Stage[] Stages) entrance)
        {
            var frames = entrance.Frames;
            int burst = System.Array.IndexOf(entrance.Stages, Stage.Strike), down = frames.Length - 8;
            for (int i = 0; i < 5; i++)
            {
                // The bend goes up the neck ahead of the head.
                float u = (i + 1) / 6f;
                frames[burst - 5 + i].Bent.Aside = -2.5f * u;
                frames[burst - 5 + i].Bent.Arch = -3 * (1 - u);
            }
            frames[burst + 3].Flare = frames[burst + 4].Flare = 6.5f;
            frames[burst + 5].Flare = 8;
            frames[burst + 6].Flare = 7;
            Pose top = frames[down - 1], low = With(P(2.5f, -4, 0.5f, squash: -0.04f), bow: -1.5f, arch: -1, tilt: -0.12f, round: 1.5f);
            for (int i = 0; i < 8; i++)
            {
                float u = (i + 1) / 8f;
                var (wave, bulge, ripple) = (frames[down + i].Wave, frames[down + i].Bulge, frames[down + i].Ripple);
                var p = u < 0.68f ? Led(top, low, Smooth(u / 0.68f * 1.1f - 0.1f), Smooth(u / 0.68f * 1.5f)) : Lerp(low, Rest, Smooth((u - 0.68f) / 0.32f));
                p.Bent.Bow -= 4.5f * (float)System.Math.Sin(System.Math.PI * Clamp01(u / 0.6f));
                (p.Wave, p.Bulge, p.Ripple) = (wave, bulge, ripple);
                frames[down + i] = p;
            }
            return entrance;
        }

        static readonly Pose[] EnterFrames = Prepend(Under, Entrance.Frames);
        static readonly Stage[] EnterStages = Prepend(Stage.Slow, Entrance.Stages);

        static T[] Prepend<T>(T first, T[] rest)
        {
            var all = new T[rest.Length + 1];
            all[0] = first;
            System.Array.Copy(rest, 0, all, 1, rest.Length);
            return all;
        }

        // The frames of the entrance: the head breaking the surface, the body bursting up out of the water, the roar.
        public static int EnterPeek => 1 + 8 + 6;
        public static int EnterBurst => 1 + System.Array.IndexOf(Entrance.Stages, Stage.Strike);
        public static int EnterRoar => EnterBurst + 4;
        public static int RoarRise => 12;

        // The frame of the entrance a share of the way through it (a return visit plays only the burst on).
        public static int EnterFrameAt(float progress, bool again)
        {
            int from = again ? EnterBurst - 4 : 0;
            int to = EnterFrames.Length - 1;
            return System.Math.Max(from, System.Math.Min(to, from + (int)(progress * (to - from + 1))));
        }

        static Stage[] StagesOf(SerpentPose pose) => BlowOf(pose)?.Stages;

        public static int FramesOf(SerpentPose pose) => pose switch
        {
            SerpentPose.Idle => 16,
            SerpentPose.Walk => 16,
            SerpentPose.Fin => 12,
            SerpentPose.Plunge => 10,
            SerpentPose.Flinch => FlinchTimes.Length,
            SerpentPose.Start => StartFrames,
            SerpentPose.Halt => 2 * HaltFrames,
            SerpentPose.Turn => 2 * TurnWays,
            SerpentPose.Fall => 25,
            SerpentPose.Coil => 18,
            SerpentPose.Draw => 12,
            SerpentPose.Puff => 12,
            SerpentPose.Dive => 12,
            SerpentPose.Wind => 14,
            SerpentPose.Loom => 14,
            SerpentPose.Flare => 12,
            SerpentPose.Rise => 18,
            SerpentPose.Roar => RoarRise + 4,
            SerpentPose.Broken => BrokenFall + BrokenBreath + BrokenRise,
            _ => BlowOf(pose)?.Frames.Length ?? 4,
        };

        // How long a blow's frame is shown (seconds); 0 for anything else.
        public static float FrameSeconds(SerpentPose pose, int frame)
        {
            var stages = StagesOf(pose);
            return stages == null ? 0 : StageSeconds(stages[System.Math.Max(0, System.Math.Min(stages.Length - 1, frame))]);
        }

        public static bool Swinging(SerpentPose pose, int frame)
        {
            var stages = StagesOf(pose);
            return stages != null && frame < stages.Length && (stages[frame] == Stage.Swing || stages[frame] == Stage.Strike);
        }

        public static int StrikeFrame(SerpentPose pose) => System.Array.IndexOf(StagesOf(pose) ?? new Stage[0], Stage.Strike);

        // The wind-up that comes before each blow.
        public static SerpentPose WindUpOf(SerpentPose blow) => blow switch
        {
            SerpentPose.Lash => SerpentPose.Coil,
            SerpentPose.Spit => SerpentPose.Draw,
            SerpentPose.Burst => SerpentPose.Puff,
            SerpentPose.Surge => SerpentPose.Dive,
            SerpentPose.Whirl => SerpentPose.Wind,
            SerpentPose.Crash => SerpentPose.Loom,
            SerpentPose.Slam => SerpentPose.Flare,
            SerpentPose.Spout => SerpentPose.Rise,
            _ => SerpentPose.Coil,
        };

        static Pose PoseOf(SerpentLook look)
        {
            var (pose, frame) = (look.Pose, look.Frame);
            int count = FramesOf(pose);
            if (frame >= count && StrikeFrame(pose) >= 0 && pose != SerpentPose.Enter) return Hold(pose, (frame - count) % HoldFrames);
            int f = ((frame % count) + count) % count;
            switch (pose)
            {
                case SerpentPose.Idle: return Resting(f);
                case SerpentPose.Walk: return Crawling(f);
                case SerpentPose.Fin: return Swims(f);
                case SerpentPose.Plunge: return Plunging(f, look.After != SerpentPose.Enter);
                case SerpentPose.Flinch: return Feeling(f);
                case SerpentPose.Start: return Starting(f);
                case SerpentPose.Halt: return Halting(f);
                case SerpentPose.Turn: return Turning(f);
                case SerpentPose.Fall: return Falling(f);
                case SerpentPose.Coil:
                case SerpentPose.Draw:
                case SerpentPose.Puff:
                case SerpentPose.Dive:
                case SerpentPose.Wind:
                case SerpentPose.Loom:
                case SerpentPose.Flare:
                case SerpentPose.Rise:
                    return WindUpPose(pose, f, look.After);
                case SerpentPose.Broken: return Breaking(f);
                case SerpentPose.Roar:
                    if (f < RoarRise) return Keys(f / (float)RoarRise, (0, Rest), (0.25f, P(1, -3, 0, squash: -0.05f, writhe: 1, glow: 0.5f)), (0.6f, P(-1, 6, 3, squash: 0.03f, writhe: 1.5f, glow: 0.8f)), (1, RoarTop));
                    {
                    float turn = (f - RoarRise) / 4f * Turn;
                    var roars = P(-3, 10 + (float)System.Math.Sin(turn), 5 + (float)System.Math.Cos(turn), 1, squash: 0.06f, writhe: 1.5f, shake: 1, glow: 1);
                    (roars.Wave, roars.Bulge, roars.Ripple) = (turn, 2, 0.9f - (f - RoarRise) / 4f);
                    return roars;
                }
                default:
                {
                    var blow = BlowOf(pose);
                    return blow == null ? Rest : blow.Value.Frames[f];
                }
            }
        }

        // ---- Drawing. ----

        static int R(float v) => (int)System.Math.Round(v);

        static readonly Rgba WaterDark = new Rgba(22, 58, 92);
        static readonly Rgba WaterMain = new Rgba(52, 118, 160);
        static readonly Rgba WaterLight = new Rgba(120, 196, 224);
        static readonly Rgba Foam = new Rgba(214, 244, 250);
        static readonly Rgba EyeDim = new Rgba(70, 150, 160);
        static readonly Rgba EyeLit = new Rgba(168, 240, 255);
        static readonly Rgba EyeHot = new Rgba(240, 255, 255);
        // In the last phase its eyes and the tips of its frills burn a stormy violet.
        static readonly Rgba Outline = new Rgba(10, 20, 31);
        static readonly Rgba Storm = new Rgba(200, 120, 255);

        // One frame. Faces right; WorldView flips it for the left.
        public static PixelImage Draw(BossView view, SerpentPose pose, int frame, int phase) => Draw(view, new SerpentLook(pose, frame), phase);

        // Where the head and the body are in a frame (picture pixels): for the preview's check that nothing jumps from
        // one frame to the next.
        public struct Joints
        {
            public float HeadX, HeadY;
            public int Top, Bottom, Left, Right;
        }

        public static Joints JointsOf(BossView view, SerpentPose pose, int frame)
        {
            Render(view, PoseOf(new SerpentLook(pose, frame)), frame, 1, out var joints);
            return joints;
        }

        static float Smooth(float u)
        {
            u = System.Math.Max(0, System.Math.Min(1, u));
            return u * u * (3 - 2 * u);
        }

        static PixelImage Render(BossView view, Pose p, int frame, int phase, out Joints joints)
        {
            if (p.Fin > 0.98f) return Swimming(view, p.Wave, 1, frame, phase, out joints);
            var data = ViewOf(view);
            var image = Detailed ? SkinOf(view) : data.Image;
            var canvas = new PixelImage(Width, Height);
            joints = new Joints { Top = int.MaxValue, Left = int.MaxValue, Bottom = -1, Right = -1 };
            // Ahead along the way it faces; seen end on, a thrust toward or away from the viewer is foreshortened.
            float ax = data.AheadX, ay = data.AheadY * 0.55f;
            int shake = p.Shake > 0 ? ((frame & 1) == 0 ? 1 : -1) * R(p.Shake) : 0;
            float stretch = 1 + p.Squash;
            int ground = Headroom + Ground;
            // How far up the neck a row is: 0 where it leaves the coils, 1 at the head.
            float Along(float y) => Smooth((data.Base - y) / System.Math.Max(1, data.Base - data.Joint));
            // Seen from behind a ducked head would go down into the coils and be lost: it ducks less far.
            float duck = p.HeadUp < 0 && data.AheadY < 0 ? 0.35f : 1;
            float hx = p.HeadAhead * ax, hy = p.HeadAhead * ay - p.HeadUp * duck;
            var bent = p.Bent;
            bool bends = bent.Any;
            if (bends)
            {
                hx += bent.Aside * data.AheadY;
                hy -= bent.Aside * ax * 0.55f;
                var (overX, overY) = OverAt(data, ax);
                hx += overX * bent.Over;
                hy += overY * bent.Over;
                var (lieX, lieY) = LiesAt(data, ax);
                hx += (lieX - hx) * bent.Drop;
                hy += (lieY - hy) * bent.Drop;
            }
            float cx = data.MiddleX, cy = (data.Base + Ground) / 2f;
            // Writhing: the coils' rows swaying side to side, the sway running down them from the head.
            float Sway(int y) => p.Writhe * (float)System.Math.Sin(y * 0.45f - p.Wave);
            // How much wider the body is at a row, in pixels: the swelling on its way down it.
            float Swollen(float y)
            {
                float down = (y - data.Joint) / (Ground - data.Joint) - p.Ripple;
                return p.Bulge * (float)System.Math.Exp(-down * down * 40);
            }
            float pushX = p.Shove * ax, pushY = p.Shove * ay;
            int deep = R(p.Deep);
            // Put a pixel of the picture on the canvas, the rows scaled toward the floor by the squash.
            void Put(float x, float y, Rgba c)
            {
                int px = R(x) + Margin + shake, py = R(ground - (ground - (y + Headroom)) * stretch) + deep;
                // Stretched, it reaches down to where the row below it lands, so no row is left empty between them.
                int down = stretch > 1 ? R(ground - (ground - (y + 1 + Headroom)) * stretch) + deep : py + 1;
                do
                    if (canvas.Inside(px, py)) canvas[px, py] = c;
                while (++py < down);
            }
            void Column(float x, float y0, float y1, Rgba c)
            {
                // A pixel of the neck reaching down to where the row below it landed, so no gap opens as it stretches.
                Put(x, y0, c);
                for (float y = y0 + 1; y < y1 + 0.99f; y += 1) Put(x, y, c);
            }

            // The tail: out of the water behind the coils, reared up and hooked over toward where it will come down
            // (Swing 0), or thrown round and laid out low ahead (Swing 1). Drawn behind the body while it is up.
            void TailOut()
            {
                if (p.Tail < 0.04f) return;
                float endOn = 1 - System.Math.Abs(ax);
                // Slid out of the back of the coil and laid along the floor in a curve, or up or round for a blow.
                bool laid = bent.Curl > 0.01f;
                float rootX = cx + pushX - ax * data.HalfWidth * (0.72f - 1.0f * p.Swing) + endOn * data.HalfWidth * (0.62f - 0.3f * p.Swing);
                float rootY = Ground + pushY - 6 - endOn * (data.AheadY > 0 ? 6 : 0) * (1 - p.Swing) + (2 + ay * 3) * p.Swing;
                double up = System.Math.Atan2(-1, -ax * (0.22f + 0.9f * endOn * (1 - endOn)) + endOn * 0.28f);
                double low = System.Math.Atan2(-0.04f + ay * 0.12f, ax - endOn);
                if (low < up) low += 2 * System.Math.PI;
                double angle = up + (low - up) * p.Swing;
                // Hooked toward the front: round to the right seen from the side, in over the head seen end on.
                double hook = (ax > 0.3f ? 1 : -1) * 1.9 * (1 - 0.8 * p.Swing);
                float length = 72 * p.Tail * (laid ? 1 - 0.5f * endOn : 1);
                if (laid)
                {
                    var (looseX, looseY) = bends ? LoopAt(data, p, ax, cx - data.HalfWidth * 0.8f, Ground - 12) : (0, 0);
                    (rootX, rootY) = (cx + pushX - data.HalfWidth * 0.72f + looseX, Ground + pushY - 9 + looseY);
                }
                int steps = System.Math.Max(2, R(length));
                var spine = new List<(float X, float Y, float R, float Nx, float Ny)>();
                float x = rootX, y = rootY;
                for (int i = 0; i <= steps; i++)
                {
                    float u = i / 72f;
                    // Straight up most of its length, the last third hooked over.
                    double a = laid ? System.Math.PI * (0.86 + bent.Curl * u * 2.1) : angle + hook * u * u * u;
                    float dx = (float)System.Math.Cos(a), dy = (float)System.Math.Sin(a);
                    // Tapering to the tip, which ends in a small fluke.
                    float r = 4.8f * (1 - i / (float)steps) * (0.6f + 0.4f * p.Tail) + 1.8f;
                    if (i > steps - 5 && i < steps - 1 && p.Tail > 0.4f) r += 1.3f;
                    spine.Add((x + Sway(R(y)) * (1 - System.Math.Min(1, i / 8f)), y, r, -dy, dx));
                    x += dx;
                    y += dy;
                }
                foreach (var (sx, sy, r, _, _) in spine)
                    for (int oy = -R(r) - 1; oy <= R(r) + 1; oy++)
                        for (int ox = -R(r) - 1; ox <= R(r) + 1; ox++)
                            if (ox * ox + oy * oy <= (r + 1) * (r + 1)) Put(sx + ox, sy + oy, Outline);
                for (int i = 0; i < spine.Count; i++)
                {
                    var (sx, sy, r, nx, ny) = spine[i];
                    bool band = i % 4 == 0;
                    for (int oy = -R(r); oy <= R(r); oy++)
                        for (int ox = -R(r); ox <= R(r); ox++)
                        {
                            if (ox * ox + oy * oy > r * r) continue;
                            // Lit along the back, the pale belly along the other side.
                            float across = (ox * nx + oy * ny) / System.Math.Max(1, r);
                            if (hook < 0) across = -across;
                            // The belly's plates show as bands across it; the edge under the outline is in shade.
                            var c = across > 0.4f ? (band ? data.TailDark : data.TailBelly) : across < -0.75f ? data.TailDark : across < -0.3f ? data.TailLight : data.TailMain;
                            if (Detailed) c = TailAt(i + ox * ny - oy * nx, across, hook < 0 ? -nx : nx, hook < 0 ? -ny : ny, r, spine.Count - 1 - i);
                            Put(sx + ox, sy + oy, c);
                        }
                }
            }

            if (p.Swing < 0.5f) TailOut();

            // The coils first, then the neck from the bottom up, then the head over it.
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    if (data.Parts[x, y] != Part.Coils && !(bends && data.Beside.Contains(y * 64 + x))) continue;
                    float swell = p.Swell + Swollen(y) / data.HalfWidth;
                    float px = cx + pushX + (x - cx) * (1 + swell), py = cy + pushY + (y - cy) * (1 + p.Swell * 0.6f);
                    if (bends)
                    {
                        if (!data.Stubs.Contains(y * 64 + x)) Loop(x, y, px - x + Sway(y), py - y, image[x, y]);
                        continue;
                    }
                    Put(px + Sway(y), py, image[x, y]);
                    if (swell > 0.04f) Put(px + Sway(y) + (x > cx ? 1 : -1), py, image[x, y]);
                }
            // A pixel of the coils by its quarters, so that drawn out it leaves no holes.
            void Loop(float x, float y, float dx, float dy, Rgba c)
            {
                for (int q = 0; q < 4; q++)
                {
                    float qx = x + (q % 2 - 0.5f) * 0.5f, qy = y + (q / 2 - 0.5f) * 0.5f;
                    var (lx, ly) = LoopAt(data, p, ax, qx, qy);
                    Put(qx + dx + lx, qy + dy + ly, c);
                }
            }
            if (bends)
            {
                foreach (var (x, y, from) in data.Under) Loop(x, y, pushX + (x - cx) * p.Swell + Sway(y), pushY + (y - cy) * p.Swell * 0.6f, image[from, y]);
                NeckAlong();
            }
            // The neck along a line of its own, each row of it turned the way the line runs there.
            void NeckAlong()
            {
                var (footX, footY) = LoopAt(data, p, ax, NeckAt(data, data.Base), data.Base);
                footX += pushX + bent.Root * data.AheadY;
                footY += pushY - bent.Root * ax * 0.55f;
                (float X, float Y) Spine(float y)
                {
                    float b = Along(y), over = (float)System.Math.Sin(System.Math.PI * b);
                    return (NeckAt(data, y) + hx * b + footX * (1 - b) + bent.Bow * over, y + hy * b + footY * (1 - b) - bent.Arch * over);
                }
                for (int y = data.NeckBottom; y >= 0; y--)
                {
                    float b = Along(y);
                    var (ux, uy) = Spine(y - 1.5f);
                    var (vx, vy) = Spine(y + 1.5f);
                    double turned = System.Math.Atan2(ux - vx, vy - uy) - System.Math.Atan2(NeckAt(data, y - 1.5f) - NeckAt(data, y + 1.5f), 3);
                    turned = System.Math.Max(-2, System.Math.Min(2, turned)) * bent.Limp;
                    float c = (float)System.Math.Cos(turned), s = (float)System.Math.Sin(turned);
                    float throat = p.Throat * (float)System.Math.Sin(System.Math.PI * System.Math.Max(0, System.Math.Min(1, b * 1.3f))) + Swollen(y);
                    var (x0, y0) = Spine(y - 0.5f);
                    var (x1, y1) = Spine(y + 0.5f);
                    int parts = System.Math.Min(6, 2 + (int)System.Math.Ceiling(System.Math.Abs(x1 - x0) + System.Math.Abs(y1 - y0)));
                    for (int x = 0; x < 64; x++)
                    {
                        if (data.Parts[x, y] != Part.Neck || data.Jaw.Contains(y * 64 + x) || data.Beside.Contains(y * 64 + x)) continue;
                        float side = x - NeckAt(data, y);
                        side += System.Math.Sign(side) * throat * System.Math.Min(1, System.Math.Abs(side) / 3);
                        for (int k = 0; k < parts; k++)
                            for (int h = -1; h <= 1; h++)
                            {
                                var (sx, sy) = Spine(y - 0.5f + (k + 0.5f) / parts);
                                Put(sx + (side + h * 0.33f) * c, sy + (side + h * 0.33f) * s, image[x, y]);
                            }
                    }
                }
            }
            for (int y = bends ? -1 : 63; y >= 0; y--)
            {
                float b = Along(y), below = Along(y + 1);
                // The throat swells about the middle of the neck.
                float throat = p.Throat * (float)System.Math.Sin(System.Math.PI * System.Math.Max(0, System.Math.Min(1, b * 1.3f))) + Swollen(y);
                for (int x = 0; x < 64; x++)
                {
                    if (data.Parts[x, y] != Part.Neck) continue;
                    float side = x - data.NeckMiddle[y];
                    float push = side == 0 ? 0 : System.Math.Sign(side) * throat * System.Math.Min(1, System.Math.Abs(side) / 3);
                    float sway = Sway(y) * (1 - b);
                    float dx = hx * b + push + sway + pushX * (1 - b), dy = hy * b + pushY * (1 - b);
                    float dyBelow = hy * below + pushY * (1 - below);
                    Column(x + dx, y + dy, y + 1 + dyBelow - 1, image[x, y]);
                    if (System.Math.Abs(push) >= 1) Put(x + dx - System.Math.Sign(side), y + dy, image[x, y]);
                }
            }
            float glow = System.Math.Max(0, System.Math.Min(1, p.Glow + (phase >= 3 ? 0.3f : 0)));
            var eye = phase >= 3 ? EyeLit.Mix(Storm, 0.6f).Mix(EyeHot, glow * 0.4f) : glow < 0.5f ? EyeDim.Mix(EyeLit, glow * 2) : EyeLit.Mix(EyeHot, (glow - 0.5f) * 2);
            var eyes = new List<(float X, float Y)>();
            // Where a point of the head comes to: flared, folded and turned on the neck.
            (float X, float Y) Turned(float x, float y)
            {
                float far = Far(x, y), spread = p.Flare < 0.5f || far <= 4 ? 0 : p.Flare * System.Math.Max(0, System.Math.Min(1, (far - 4) / 6)) / far;
                var (tx, ty) = HeadAt(data, bent, ax, (x - data.HeadX) * (1 + spread), (y - data.HeadY) * (1 + spread * 0.6f));
                return (data.HeadX + tx + hx, data.HeadY + ty + hy);
            }
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    var part = data.Parts[x, y];
                    if (part != Part.Head && part != Part.Eye && !(bends && data.Jaw.Contains(y * 64 + x))) continue;
                    var c = image[x, y];
                    if (part == Part.Eye)
                    {
                        eyes.Add(bends ? Turned(x, y) : (x + hx, y + hy));
                        c = eye;
                    }
                    else if (phase >= 3 && Far(x, y) > 8 && c.R + c.G + c.B > 120) c = c.Mix(Storm, 0.35f);
                    // The fin frills flare out sideways and up from the middle of the head, each pixel of them by its
                    // quarters, so that spread they stay whole and do not scatter into dots.
                    if (bends)
                        for (int q = 0; q < 4; q++)
                        {
                            var (tx, ty) = Turned(x + (q % 2 - 0.5f) * 0.5f, y + (q / 2 - 0.5f) * 0.5f);
                            Put(tx, ty, c);
                        }
                    else if (p.Flare < 0.5f || Far(x, y) <= 4) Put(x + hx, y + hy, c);
                    else
                        for (int q = 0; q < 4; q++)
                        {
                            float qx = x + (q % 2 - 0.5f) * 0.5f, qy = y + (q / 2 - 0.5f) * 0.5f, far = Far(qx, qy);
                            float spread = p.Flare * System.Math.Max(0, System.Math.Min(1, (far - 4) / 6)) / far;
                            Put(qx + hx + (qx - data.HeadX) * spread, qy + hy + (qy - data.HeadY) * spread * 0.6f, c);
                        }
                }
            if (bends)
                foreach (var (ex, ey) in eyes) Put(ex, ey, eye);
            float Far(float x, float y) => (float)System.Math.Sqrt((x - data.HeadX) * (x - data.HeadX) + (y - data.HeadY) * (y - data.HeadY));
            // A burning eye lights the scales next to it.
            if (glow > 0.75f || phase >= 3)
                foreach (var (ex, ey) in eyes)
                    foreach (var (ox, oy) in new[] { (1, 0), (-1, 0), (0, -1) })
                    {
                        int px = R(ex + ox) + Margin + shake, py = R(ground - (ground - (ey + oy + Headroom)) * stretch) + deep;
                        if (canvas.Inside(px, py) && canvas[px, py].A > 0 && data.Parts[System.Math.Max(0, System.Math.Min(63, R(ex - hx) + ox)), System.Math.Max(0, System.Math.Min(63, R(ey - hy) + oy))] != Part.Eye)
                            canvas[px, py] = canvas[px, py].Mix(eye, 0.45f);
                    }

            if (p.Swing >= 0.5f) TailOut();

            // The neck drawn out or the head thrust ahead can open a narrow gap where the parts met: within where the
            // body stood at rest, a see-through slit with body both sides is closed with the body's own pixels.
            var rest = new bool[canvas.Width, canvas.Height];
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    if (data.Parts[x, y] == Part.None) continue;
                    if (bends)
                    {
                        // Bent, only the coils are where they stood, as far as they have gone with the loop.
                        if (data.Parts[x, y] != Part.Coils) continue;
                        var (lx, ly) = LoopAt(data, p, ax, x, y);
                        int bx = R(x + pushX + lx) + Margin + shake, by = R(ground - (ground - (y + pushY + ly + Headroom)) * stretch) + deep;
                        if (canvas.Inside(bx, by)) rest[bx, by] = true;
                        continue;
                    }
                    int px = x + (data.Parts[x, y] == Part.Coils ? R(pushX) : 0) + Margin + shake, py = R(ground - (ground - (y + Headroom)) * stretch) + deep;
                    for (int oy = -1; oy <= 1; oy++)
                        if (canvas.Inside(px, py + oy)) rest[px, py + oy] = true;
                }
            canvas.CloseGaps(rest, Outline, 4);
            if (bends) DropScraps(canvas);
            joints.HeadX = data.HeadX + hx + Margin;
            joints.HeadY = data.HeadY + hy + Headroom + deep;

            // Down in the water: everything under the waterline is gone, a ring of ripples round where it went down; the dark
            // of it and its fin are seen there as it swims off.
            var result = p.Fin > 0.02f ? Swimming(view, p.Wave, p.Fin, frame, phase, out _) : new PixelImage(Width, Height);
            int waterLine = ground - R(WaterUp * Smooth(p.Deep / 16));
            float middle = data.MiddleX + pushX + Margin + shake;
            bool ripples = p.Deep >= 1.5f && p.Fin < 0.9f;
            float half = data.HalfWidth * System.Math.Min(1, 0.55f + p.Deep / 30) * (1 - 0.6f * p.Fin);
            if (ripples) Ripples(result, middle, waterLine, half, false, frame);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    var c = canvas[x, y];
                    if (c.A == 0) continue;
                    if (p.Deep > 0.5f && y > waterLine) continue;
                    // Just above the water the body is wet and darker.
                    if (ripples && y > waterLine - 2) c = c.Mix(WaterDark, 0.4f);
                    result[x, y] = c;
                    joints.Top = System.Math.Min(joints.Top, y);
                    joints.Bottom = System.Math.Max(joints.Bottom, y);
                    joints.Left = System.Math.Min(joints.Left, x);
                    joints.Right = System.Math.Max(joints.Right, x);
                }
            if (ripples) Ripples(result, middle, waterLine, half, true, frame);
            if (p.Spray > 0.05f) Spray(result, joints.HeadX, joints.HeadY, ax, ay, p.Spray, frame);
            return result;
        }

        // The pool it rose from or sank into: rings of ripples, the far half behind the body, the near half over where
        // the body goes into the water, dark water in the middle.
        static void Ripples(PixelImage image, float middle, int line, float half, bool near, int frame)
        {
            float rx = half + 4, ry = 4 + half * 0.25f;
            int beat = frame % 6;
            for (int y = (int)(line - ry - 2); y <= line + ry + 2; y++)
                for (int x = (int)(middle - rx - 2); x <= middle + rx + 2; x++)
                {
                    if (!image.Inside(x, y)) continue;
                    if (near != (y >= line)) continue;
                    float u = (x - middle) / rx, v = (y - line) / ry;
                    float d = (float)System.Math.Sqrt(u * u + v * v);
                    if (d > 1) continue;
                    if (near && image[x, y].A > 0 && d < 0.8f) continue;
                    // Rings running outward, foam on the outermost.
                    float ring = (d * 6 - beat / 6f * 1.0f) % 1;
                    var c = d > 0.92f ? Foam : ring < 0.22f ? WaterLight : d < 0.55f ? WaterDark : WaterMain;
                    image[x, y] = c.WithAlpha(d > 0.92f ? 220 : 235);
                }
        }

        // Water thrown off its head: drops in a fan ahead and up, more for a bigger throw.
        static void Spray(PixelImage image, float hx, float hy, float ax, float ay, float amount, int frame)
        {
            int drops = (int)(22 * amount);
            for (int i = 0; i < drops; i++)
            {
                float r1 = PixelNoise.Value(i, frame, 81), r2 = PixelNoise.Value(i, frame, 82);
                float spread = (r1 - 0.5f) * 2.2f;
                float c = (float)System.Math.Cos(spread), s = (float)System.Math.Sin(spread);
                float dx = ax * c - ay * s, dy = ax * s + ay * c - 0.8f;
                float far = 3 + 15 * r2 * amount;
                int x = R(hx + dx * far), y = R(hy + dy * far);
                if (!image.Inside(x, y) || image[x, y].A > 0) continue;
                image[x, y] = r2 > 0.55f ? Foam : WaterLight;
                if (r2 > 0.8f && image.Inside(x, y + 1) && image[x, y + 1].A == 0) image[x, y + 1] = WaterMain;
            }
        }
    }
}
