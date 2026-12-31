using System.Collections.Generic;

namespace Game.Client
{
    // What the lava titan is doing, which picks its frame (WorldView.LavaTitan.cs, Docs/Bosses.md 용암 거인). A hulking
    // giant of black basalt with lava burning in its seams and a molten heart in its chest. Every attack has its own
    // wind-up of the whole body: both fists heaved overhead, then brought down on the floor ahead (Heave, Smash); one arm
    // drawn back and out with its hand ablaze, then swept across (Wind, Sweep); both arms raised in a V with the heart
    // blazing, then thrust at the roof (Call, Hurl); hunched over its swelling heart, then flung open (Swell, Vent); one
    // fist raised high from a crouch, then driven into the floor (Kneel, Punch); stooped with a hand swung back low,
    // then flung forward along the floor (Stoop, Gouge); arms crossed tight before the chest, then thrown wide (Brace,
    // Flare); a foot lifted high, then stamped down (Lift, Stomp); risen tall with its arms spread and everything white
    // hot, then a pillar of fire thrown up (Ignite, Blaze); a rush with the shoulders down; a roar.
    enum LavaTitanPose
    {
        Idle,
        Walk,
        Rush,
        Heave,
        Smash,
        Wind,
        Sweep,
        Call,
        Hurl,
        Swell,
        Vent,
        Kneel,
        Punch,
        Stoop,
        Gouge,
        Brace,
        Flare,
        Lift,
        Stomp,
        Ignite,
        Blaze,
        Roar,
        // Its entrance: under the lava of its caldera with only bubbles showing, a crusted fist breaking the surface,
        // heaving itself up and out, landing with its seams cold and dark, the lava lighting through them from its heart
        // outward, and a roar.
        Enter,
        // Spent: a finisher nobody fell to. Down on its fists, its lava dim, a last glow in its heart.
        Broken,
        // Rocked by a blow; its fall; low with its shoulders down before it charges, and braked out of the run.
        Flinch,
        Fall,
        Crouch,
        Skid,
        // Come round to another side: the head first, the feet under it, the far fist last (its second half the other way
        // round); and up again out of being spent: the heart first, then the knees, then the back.
        Turn,
        Rise,
    }

    // The lava titan of the caldera (2026-11-28): one picture of the local image models (Z-Image-Turbo with a pixel-art
    // LoRA, turned eight ways by Qwen-Image-Edit with the multiple-angles LoRA, Docs/ArtSources.md) cut to five views
    // with a part map; every pose is made in code. The arms turn about the shoulders in three dimensions (raised ahead,
    // out to the side, across the body) and are seen from the view's angle, nearer or further than the trunk; the upper
    // body leans about the hips; a foot lifts; the body squashes and rises. The lava in its seams cools to a dark crust
    // or burns white hot, the heart flares, the hands glow molten, flames lick up off its shoulders and head, and it can
    // stand sunk in a pool of lava. Faces right.
    static partial class LavaTitanArt
    {
        public const int Width = 112;
        public const int Height = 100;
        // Rows under its feet; WorldView stands the picture on this row (Pivot).
        public const int Floor = Height - 1 - Headroom - Ground;
        // How tall the body itself stands, for the name and marks over it.
        public const int BodyHeight = 58;

        // Room round the picture for arms flung out and raised overhead.
        const int Margin = 24;
        const int Headroom = 32;
        // The row of the picture its feet stand on.
        const int Ground = 62;
        // How much a step toward the viewer moves a point down the screen (the views are seen from above).
        const float Toward = 0.35f;
        // The rows of its soles.
        const float Sole = 6;

        enum Part : byte
        {
            None,
            Head,
            ArmA,
            ArmB,
            LegA,
            LegB,
            Trunk,
            Eye,
        }

        // What it knows about a view: its colours and parts, how hot each pixel of lava is, which way the body faces
        // (Yaw: 0 at the viewer, 90 to the right), the shoulders the arms turn about and how long the arms are, the
        // hips the body leans about, the heart.
        sealed class ViewData
        {
            public PixelImage Image;
            public Part[,] Parts;
            public float[,] Hot;
            // The body with its rock as one mass (LavaTitanArt.Rock): the same places, other colours.
            public Skin Rock;
            public float Yaw;
            public float AX, AY, BX, BY, ALength, BLength;
            // Which way each arm hangs from its shoulder at rest (toward its farthest pixel, the hand).
            public float ADirX, ADirY, BDirX, BDirY;
            public float Hip, HipX, MiddleX, HalfWidth;
            public float CoreX, CoreY, CoreReach;
            public float HeadX, HeadY;
        }

        static readonly Dictionary<BossView, ViewData> Views = new Dictionary<BossView, ViewData>();

        static Part PartOf(char c) => c switch
        {
            'H' => Part.Head,
            'A' => Part.ArmA,
            'B' => Part.ArmB,
            'L' => Part.LegA,
            'M' => Part.LegB,
            'T' => Part.Trunk,
            'E' => Part.Eye,
            _ => Part.None,
        };

        // The maps cut the legs down the middle of the picture, through the near one: which part it really is. From the side the
        // two stand as one, and the far one is drawn from it.
        static Part LegOf(BossView view, int x, int y, Part part)
        {
            bool arm = part == Part.ArmA || part == Part.ArmB;
            if (part != Part.LegA && part != Part.LegB && !arm) return part;
            switch (view)
            {
                // The edge of the hips and legs was given to the arms beside them.
                case BossView.Front when arm: return y < 42 || x < 18 || x > 47 ? part : y < 50 ? Part.Trunk : x < 32 ? Part.LegA : Part.LegB;
                case BossView.Back when arm: return y < 41 || x < 17 || x > 42 ? part : y < 46 ? Part.Trunk : Part.LegA;
                case var _ when arm: return part;
                case BossView.FrontSide: return x < 22 && y < 59 ? Part.ArmA : x < (y < 52 ? 33 : 35) || y > 55 ? Part.LegA : Part.LegB;
                case BossView.BackSide: return x >= 30 ? Part.LegA : Part.LegB;
                case BossView.Side: return Part.LegA;
                default: return part;
            }
        }

        // How much a colour is glowing lava (0: rock).
        static float HotOf(Rgba c)
        {
            if (c.R < 100 || c.R - c.B < 70 || c.G > c.R) return 0;
            float lum = 0.3f * c.R + 0.59f * c.G + 0.11f * c.B;
            return System.Math.Max(0.15f, System.Math.Min(1, (lum - 50) / 170f));
        }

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
            var data = new ViewData { Image = PixelImage.FromRows(Palette, rows), Parts = new Part[64, 64], Hot = new float[64, 64] };
            data.Yaw = view switch
            {
                BossView.Front => 0,
                BossView.FrontSide => 45,
                BossView.Side => 90,
                BossView.BackSide => 135,
                _ => 180,
            };
            int aTop = 64, bTop = 64, left = 64, right = -1, legTop = 64;
            float heads = 0, headX = 0, headY = 0;
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    var part = LegOf(view, x, y, PartOf(parts[y][x]));
                    data.Parts[x, y] = part;
                    if (part == Part.None) continue;
                    data.Hot[x, y] = HotOf(data.Image[x, y]);
                    left = System.Math.Min(left, x);
                    right = System.Math.Max(right, x);
                    if (part == Part.ArmA) aTop = System.Math.Min(aTop, y);
                    if (part == Part.ArmB) bTop = System.Math.Min(bTop, y);
                    if (part == Part.LegA || part == Part.LegB) legTop = System.Math.Min(legTop, y);
                    if (part == Part.Head || part == Part.Eye)
                    {
                        heads++;
                        headX += x;
                        headY += y;
                    }
                }
            data.HeadX = heads > 0 ? headX / heads : 32;
            data.HeadY = heads > 0 ? headY / heads : 12;
            data.MiddleX = (left + right) / 2f;
            data.HalfWidth = (right - left) / 2f + 2;
            data.Hip = legTop < 64 ? legTop : 48;
            // The shoulder an arm turns about: the middle of its top few rows, a little down into it.
            (float X, float Y, float Length, float DirX, float DirY) Shoulder(Part arm, int top)
            {
                if (top >= 64) return (data.MiddleX, 16, 0, 0, 1);
                float sum = 0, count = 0;
                for (int y = top; y < System.Math.Min(64, top + 5); y++)
                    for (int x = 0; x < 64; x++)
                        if (data.Parts[x, y] == arm)
                        {
                            sum += x;
                            count++;
                        }
                float sx = count > 0 ? sum / count : data.MiddleX, sy = top + 4;
                float longest = 0, hx = sx, hy = sy + 1;
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                        if (data.Parts[x, y] == arm && Distance(x - sx, y - sy) > longest)
                        {
                            longest = Distance(x - sx, y - sy);
                            (hx, hy) = (x, y);
                        }
                float far = System.Math.Max(0.01f, Distance(hx - sx, hy - sy));
                return (sx, sy, longest, (hx - sx) / far, (hy - sy) / far);
            }
            (data.AX, data.AY, data.ALength, data.ADirX, data.ADirY) = Shoulder(Part.ArmA, aTop);
            (data.BX, data.BY, data.BLength, data.BDirX, data.BDirY) = Shoulder(Part.ArmB, bTop);
            float hips = 0, hipCount = 0;
            for (int x = 0; x < 64; x++)
                if (data.Parts[x, (int)data.Hip] == Part.LegA || data.Parts[x, (int)data.Hip] == Part.LegB)
                {
                    hips += x;
                    hipCount++;
                }
            data.HipX = hipCount > 0 ? hips / hipCount : data.MiddleX;
            // The heart: where the trunk's lava burns brightest; how far its seams reach from it.
            float coreX = 0, coreY = 0, weight = 0;
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    if (data.Parts[x, y] != Part.Trunk) continue;
                    float w = data.Hot[x, y] * data.Hot[x, y];
                    coreX += x * w;
                    coreY += y * w;
                    weight += w;
                }
            data.CoreX = weight > 0 ? coreX / weight : data.MiddleX;
            data.CoreY = weight > 0 ? coreY / weight : 28;
            float reach = 1;
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                    if (data.Hot[x, y] > 0) reach = System.Math.Max(reach, Distance(x - data.CoreX, y - data.CoreY));
            data.CoreReach = reach;
            data.Rock = Skin.Of(view, data);
            Views[view] = data;
            return data;
        }

        static float Distance(float x, float y) => (float)System.Math.Sqrt(x * x + y * y);

        // ---- A pose: each arm raised ahead (Flex, degrees: 0 hanging, 90 straight ahead, 180 overhead, below 0 swung
        // back) and out to its side (Out, degrees; below 0 across the body); the upper body leaned forward (degrees),
        // squashed (below 0) or stretched, lifted off the floor (pixels); a foot raised (pixels); the head dipped
        // (degrees); how hot the lava burns (0 a dark crust, 0.5 as drawn, 1 white hot), the heart's flare, the hands'
        // molten glow, the flames off its shoulders, the eyes; shaking; sunk into lava (pixels); how far out from the
        // heart its seams are lit (1 all of them). Step: how far ahead of where it is drawn each foot stands (pixels); Roll: the
        // upper body tipped to a side (degrees, above 0 to its B side); Drop: the hips let down into the knees, the feet
        // staying where they are; Shove: the whole body ahead of its feet (pixels). ----

        struct Pose
        {
            public float AFlex, AOut, BFlex, BOut, Lean, Squash, Lift, LegA, LegB, Dip, Heat, Core, Fist, Flame, Glow, Shake, Sink, Kindle, StepA, StepB, Roll, Drop, Shove,
                // The head turned ahead of the body (pixels to the picture's right); the lava over it bulging (0 to 1).
                Look, Bulge;
        }

        static Pose P(float aFlex = 0, float aOut = 0, float bFlex = 0, float bOut = 0, float lean = 0, float squash = 0, float lift = 0,
            float legA = 0, float legB = 0, float dip = 0, float heat = 0.5f, float core = 0.3f, float fist = 0, float flame = 0.45f,
            float glow = 0.35f, float shake = 0, float sink = 0, float kindle = 1) =>
            new Pose
            {
                AFlex = aFlex, AOut = aOut, BFlex = bFlex, BOut = bOut, Lean = lean, Squash = squash, Lift = lift, LegA = legA, LegB = legB,
                Dip = dip, Heat = heat, Core = core, Fist = fist, Flame = flame, Glow = glow, Shake = shake, Sink = sink, Kindle = kindle,
            };

        static readonly Pose Rest = P();

        static Pose Lerp(Pose a, Pose b, float u) => Sum((a, 1 - u), (b, u));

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
        // strike, the rebound, held (fists on the floor or arms thrown wide: the opening to hit back), pulled back, back
        // to rest; and the slow parts of the entrance.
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
            Stage.Swing => 0.02f,
            Stage.Strike => 0.05f,
            Stage.Rebound => 0.055f,
            Stage.Held => 0.11f,
            Stage.Pull => 0.08f,
            Stage.Recover => 0.08f,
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
                    float eased = stage == Stage.Swing ? u * u : u * u * (3 - 2 * u);
                    frames.Add(Lerp(last, to, eased));
                    kinds.Add(stage);
                }
                last = to;
            }
            return (frames.ToArray(), kinds.ToArray());
        }

        // ---- The wind-ups' last poses, and the blows out of them. ----

        // Both fists heaved up overhead, leaning back, the hands and seams kindling.
        static readonly Pose Heaved = P(165, 15, 165, 15, -10, 0.04f, dip: -4, heat: 0.8f, core: 0.6f, fist: 0.8f, flame: 0.7f, glow: 0.9f).Stands(shove: -1.5f);
        // One arm drawn back and out with its hand ablaze, the other forward.
        static readonly Pose Wound = P(215, 50, 55, 45, -24, -0.07f, legA: 6, dip: -8, heat: 0.75f, core: 0.5f, fist: 1, flame: 1, glow: 0.8f).Stands(-1, 0, 4);
        // Both arms raised in a V, leaning back, the heart blazing, trembling.
        static readonly Pose Called = P(150, 40, 150, 40, -14, 0.05f, heat: 0.9f, core: 1, fist: 0.6f, flame: 1.1f, glow: 1, shake: 0.3f);
        // Hunched over its swelling heart, the arms hugged round it, shaking.
        static readonly Pose Swollen = P(70, -30, 70, -30, 8, -0.08f, dip: 6, heat: 1, core: 1.1f, flame: 0.8f, glow: 0.9f, shake: 0.5f).Stands(drop: 3);
        // Down on one knee's worth of crouch, a fist raised high.
        static readonly Pose Knelt = P(160, 10, 30, 25, 4, -0.05f, heat: 0.8f, core: 0.6f, fist: 1, flame: 0.7f, glow: 0.9f).Stands(3, -3, 4, 3.5f);
        // Stooped low with a hand swung back behind it.
        static readonly Pose Stooped = P(-45, 15, 15, 10, 14, -0.04f, dip: 4, heat: 0.7f, core: 0.5f, fist: 0.9f, glow: 0.7f).Stands(-2, 3, 4, 4, -1.5f);
        // The arms crossed tight before the chest, hunched.
        static readonly Pose Braced = P(80, -45, 80, -45, 6, -0.05f, dip: 6, heat: 0.9f, core: 1, flame: 0.7f, glow: 0.9f, shake: 0.3f).Stands(drop: 2.5f);
        // A foot lifted high, leaning back, the arms out for balance.
        static readonly Pose Lifted = P(20, 30, 20, 30, -8, 0.03f, legA: 12, heat: 0.8f, core: 0.5f, glow: 0.8f).Stands(0, 0, 5);
        // Risen as tall as it goes, the arms spread up, everything white hot, trembling.
        static readonly Pose Ignited = P(150, 70, 150, 70, -16, 0.1f, 3, heat: 1.3f, core: 1.3f, fist: 1, flame: 1.8f, glow: 1, shake: 0.6f);
        static readonly Pose RoarTop = P(25, 75, 25, 75, -12, 0.05f, heat: 0.9f, core: 1, flame: 1.2f, glow: 1, shake: 0.6f);

        // Every blow of it lands, goes on down a little with all its weight, lies there, and is hauled up slowly: the back
        // first, the arms hanging after it, past upright and back.
        static readonly Pose Hauled = P(16, 5, 16, 5, 9, -0.03f, dip: 5, heat: 0.6f, core: 0.4f, fist: 0.4f, glow: 0.5f).Stands(drop: 2.5f, shove: 0.5f);
        static readonly Pose Upright = P(-7, 7, -7, 7, -4.5f, 0.022f, dip: -3, heat: 0.52f, core: 0.42f, flame: 0.55f, glow: 0.4f).Stands(shove: -0.8f);

        // Both fists down on the floor ahead, held there a moment.
        static readonly (Pose[] Frames, Stage[] Stages) SmashBlow = Expand(Heaved,
            (Stage.Swing, 5, P(62, 10, 62, 10, 12, -0.01f, heat: 0.9f, core: 0.7f, fist: 1, flame: 0.8f, glow: 1).Stands(drop: 1, shove: 2)),
            (Stage.Strike, 1, P(28, 5, 28, 5, 22, -0.05f, dip: 5, heat: 1, core: 0.8f, fist: 1.2f, flame: 0.9f, glow: 1).Stands(drop: 4, shove: 3)),
            (Stage.Strike, 1, P(24, 5, 24, 5, 25, -0.08f, dip: 8, heat: 1, core: 0.8f, fist: 1.2f, flame: 0.7f, glow: 1).Stands(drop: 5.5f, shove: 3)),
            (Stage.Rebound, 2, P(30, 6, 30, 6, 19, -0.04f, dip: 4, heat: 0.9f, core: 0.7f, fist: 1, glow: 0.9f).Stands(drop: 3.5f, shove: 2.5f)),
            (Stage.Held, 3, P(27, 5, 27, 5, 21.5f, -0.055f, dip: 7, heat: 0.75f, core: 0.55f, fist: 0.8f, glow: 0.7f).Stands(drop: 4.5f, shove: 2.5f)),
            (Stage.Pull, 4, Hauled),
            (Stage.Recover, 4, Upright),
            (Stage.Recover, 3, Rest));

        // The burning arm swept across ahead, the raised foot planted under it.
        static readonly (Pose[] Frames, Stage[] Stages) SweepBlow = Expand(Wound,
            (Stage.Swing, 3, P(150, 46, 42, 30, -10, -0.03f, legA: 3, heat: 0.8f, core: 0.6f, fist: 1, flame: 0.9f, glow: 0.8f).Stands(1, -1, 2)),
            (Stage.Swing, 3, P(72, 34, 20, 12, 6, -0.01f, heat: 0.8f, core: 0.6f, fist: 1, flame: 0.8f, glow: 0.8f).Stands(5, -2, -1, 1.5f, 2)),
            (Stage.Strike, 1, P(92, -8, 8, 16, 12, -0.03f, heat: 0.9f, core: 0.7f, fist: 1.2f, flame: 0.9f, glow: 1).Stands(5, -2, -4, 3, 3)),
            (Stage.Strike, 1, P(94, -30, 4, 20, 13, -0.04f, dip: 3, heat: 0.9f, core: 0.7f, fist: 1.2f, flame: 0.8f, glow: 1).Stands(5, -2, -6, 3.5f, 3)),
            (Stage.Rebound, 2, P(86, -24, 9, 15, 10, -0.02f, heat: 0.8f, core: 0.6f, fist: 1, glow: 0.8f).Stands(5, -2, -4, 2.5f, 2.5f)),
            (Stage.Held, 2, P(78, -25, 10, 12, 11, -0.03f, dip: 3, heat: 0.7f, fist: 0.8f, glow: 0.7f).Stands(5, -2, -4.5f, 3, 2.5f)),
            (Stage.Pull, 4, P(34, -4, 8, 6, 7, -0.02f, legA: 1.5f, dip: 3, fist: 0.4f).Stands(2.5f, -1, -1, 2, 1)),
            (Stage.Recover, 4, Upright),
            (Stage.Recover, 3, Rest));

        // Both arms thrust up at the roof, flames leaping off it; they sink again by their own weight.
        static readonly (Pose[] Frames, Stage[] Stages) HurlBlow = Expand(Called,
            (Stage.Swing, 4, P(174, 20, 174, 20, -17, 0.06f, 1, heat: 1, core: 1.1f, fist: 0.8f, flame: 1.3f, glow: 1)),
            (Stage.Strike, 1, P(180, 10, 180, 10, -20, 0.1f, 3, heat: 1.1f, core: 1.2f, fist: 1, flame: 1.6f, glow: 1)),
            (Stage.Strike, 1, P(183, 8, 183, 8, -21, 0.11f, 2, heat: 1.1f, core: 1.2f, fist: 1, flame: 1.7f, glow: 1)),
            (Stage.Rebound, 2, P(170, 18, 170, 18, -15, 0.03f, heat: 1, core: 1, fist: 0.8f, flame: 1.4f, glow: 1).Stands(drop: 2.5f)),
            (Stage.Held, 2, P(160, 25, 160, 25, -12, 0.03f, heat: 0.8f, core: 0.8f, fist: 0.6f, flame: 1, glow: 0.8f).Stands(drop: 1)),
            (Stage.Pull, 5, P(70, 28, 70, 28, 1, -0.02f, dip: 4, heat: 0.65f, core: 0.5f, fist: 0.3f, flame: 0.7f, glow: 0.6f).Stands(drop: 1.5f)),
            (Stage.Recover, 4, P(6, 14, 6, 14, 6, -0.035f, dip: 5, heat: 0.55f, core: 0.4f, glow: 0.45f).Stands(drop: 2.5f)),
            (Stage.Recover, 3, Rest));

        // Flung open: the arms thrown out wide as the lava bursts off it.
        static readonly (Pose[] Frames, Stage[] Stages) VentBlow = Expand(Swollen,
            (Stage.Swing, 4, P(40, 40, 40, 40, 0, 0, heat: 1.1f, core: 1.2f, flame: 1, glow: 1).Stands(drop: 1)),
            (Stage.Strike, 1, P(20, 90, 20, 90, -9, 0.05f, 1, heat: 1.2f, core: 1.3f, fist: 0.6f, flame: 1.3f, glow: 1)),
            (Stage.Strike, 1, P(14, 98, 14, 98, -12, 0.06f, 1, dip: -4, heat: 1.2f, core: 1.3f, fist: 0.6f, flame: 1.4f, glow: 1)),
            (Stage.Rebound, 2, P(20, 84, 20, 84, -8, 0.02f, heat: 1, core: 1.1f, flame: 1.1f, glow: 1).Stands(drop: 1.5f)),
            (Stage.Held, 2, P(18, 74, 18, 74, -6, 0.01f, heat: 0.8f, core: 0.8f, flame: 0.9f, glow: 0.8f).Stands(drop: 1)),
            (Stage.Pull, 4, P(14, 34, 14, 34, 3, -0.03f, dip: 4, heat: 0.62f, core: 0.5f, flame: 0.6f, glow: 0.6f).Stands(drop: 2)),
            (Stage.Recover, 4, P(-4, 4, -4, 4, 5, -0.03f, dip: 5, heat: 0.55f, core: 0.38f, glow: 0.45f).Stands(drop: 2.2f)),
            (Stage.Recover, 3, Rest));

        // The raised fist driven down into the floor ahead.
        static readonly (Pose[] Frames, Stage[] Stages) PunchBlow = Expand(Knelt,
            (Stage.Swing, 5, P(88, 8, 28, 25, 13, -0.05f, heat: 0.9f, core: 0.7f, fist: 1, flame: 0.8f, glow: 1).Stands(3, -3, -2, 3, 2)),
            (Stage.Strike, 1, P(20, 5, 20, 27, 23, -0.07f, dip: 6, heat: 1, core: 0.8f, fist: 1.2f, flame: 0.9f, glow: 1).Stands(3, -3, -5, 5, 3)),
            (Stage.Strike, 1, P(14, 5, 14, 30, 27, -0.09f, dip: 9, heat: 1, core: 0.8f, fist: 1.2f, flame: 0.7f, glow: 1).Stands(3, -3, -6, 6, 3)),
            (Stage.Rebound, 2, P(20, 5, 24, 25, 23, -0.06f, dip: 5, heat: 0.9f, core: 0.7f, fist: 1, glow: 0.9f).Stands(3, -3, -4, 4.5f, 2.5f)),
            (Stage.Held, 3, P(17, 5, 23, 23, 25, -0.075f, dip: 8, heat: 0.8f, core: 0.6f, fist: 0.8f, glow: 0.7f).Stands(3, -3, -5, 5, 2.5f)),
            (Stage.Pull, 5, Hauled.Stands(1.5f, -1.5f, -2, 3, 0.5f)),
            (Stage.Recover, 4, Upright),
            (Stage.Recover, 3, Rest));

        // The low hand flung forward along the floor and up, the whole body going after it.
        static readonly (Pose[] Frames, Stage[] Stages) GougeBlow = Expand(Stooped,
            (Stage.Swing, 4, P(12, 10, 10, 10, 20, -0.05f, heat: 0.8f, core: 0.6f, fist: 1, glow: 0.9f).Stands(-2, 3, -3, 4, 1.5f)),
            (Stage.Strike, 1, P(78, 2, -4, 12, 13, -0.02f, heat: 0.9f, core: 0.7f, fist: 1.2f, flame: 0.8f, glow: 1).Stands(-2, 3, -4, 2, 4)),
            (Stage.Strike, 1, P(102, 0, -10, 14, 8, 0.01f, heat: 0.9f, core: 0.7f, fist: 1.2f, flame: 0.8f, glow: 1).Stands(-2, 3, -4, 1, 4)),
            (Stage.Rebound, 2, P(94, 0, -4, 11, 8, -0.01f, heat: 0.8f, core: 0.6f, fist: 1, glow: 0.8f).Stands(-2, 3, -3, 1.5f, 3)),
            (Stage.Held, 2, P(86, 0, -2, 9, 8, -0.02f, dip: 2, heat: 0.7f, fist: 0.8f, glow: 0.7f).Stands(-2, 3, -3, 2, 2.5f)),
            (Stage.Pull, 4, P(34, 4, 6, 6, 8, -0.03f, dip: 5, legB: 1.5f, heat: 0.6f, fist: 0.4f, glow: 0.5f).Stands(-1, 1.5f, -1, 2.5f, 1)),
            (Stage.Recover, 4, Upright),
            (Stage.Recover, 3, Rest));

        // The crossed arms thrown out wide, the heat bursting off it.
        static readonly (Pose[] Frames, Stage[] Stages) FlareBlow = Expand(Braced,
            (Stage.Swing, 5, P(40, 62, 40, 62, 2, -0.02f, heat: 1, core: 1.1f, flame: 0.9f, glow: 1).Stands(drop: 1.5f)),
            (Stage.Strike, 1, P(30, 108, 30, 108, -8, 0.05f, 1, heat: 1.2f, core: 1.2f, fist: 0.6f, flame: 1.3f, glow: 1)),
            (Stage.Strike, 1, P(26, 116, 26, 116, -11, 0.06f, 1, dip: -5, heat: 1.2f, core: 1.2f, fist: 0.6f, flame: 1.4f, glow: 1)),
            (Stage.Rebound, 2, P(28, 100, 28, 100, -6, 0.02f, heat: 1, core: 1, flame: 1.1f, glow: 1).Stands(drop: 1.5f)),
            (Stage.Held, 2, P(25, 90, 25, 90, -5, 0.01f, heat: 0.8f, core: 0.8f, flame: 0.9f, glow: 0.8f).Stands(drop: 1)),
            (Stage.Pull, 5, P(16, 40, 16, 40, 3, -0.03f, dip: 4, heat: 0.62f, core: 0.5f, flame: 0.6f, glow: 0.6f).Stands(drop: 2)),
            (Stage.Recover, 4, P(-4, 4, -4, 4, 5, -0.03f, dip: 5, heat: 0.55f, core: 0.38f, glow: 0.45f).Stands(drop: 2.2f)),
            (Stage.Recover, 3, Rest));

        // The foot stamped down, all of it coming down after the foot.
        static readonly (Pose[] Frames, Stage[] Stages) StompBlow = Expand(Lifted,
            (Stage.Swing, 3, P(25, 36, 25, 36, 1, 0, legA: 4, heat: 0.9f, core: 0.6f, glow: 0.9f).Stands(2, 0, 1)),
            (Stage.Strike, 1, P(32, 42, 32, 42, 7, -0.05f, dip: 5, heat: 1, core: 0.8f, flame: 0.9f, glow: 1).Stands(3, 0, -3, 4.5f, 1.5f)),
            (Stage.Strike, 1, P(20, 34, 20, 34, 10, -0.08f, dip: 9, heat: 1, core: 0.8f, flame: 0.7f, glow: 1).Stands(3, 0, -5, 6, 1.5f)),
            (Stage.Rebound, 2, P(30, 40, 30, 40, 5, -0.03f, dip: 2, heat: 0.9f, core: 0.7f, glow: 0.9f).Stands(3, 0, -2.5f, 3, 1)),
            (Stage.Held, 3, P(20, 30, 20, 30, 7, -0.05f, dip: 5, heat: 0.75f, core: 0.55f, glow: 0.7f).Stands(3, 0, -3.5f, 4, 1)),
            (Stage.Pull, 4, P(8, 14, 8, 14, 3, -0.01f, dip: 2, heat: 0.6f, core: 0.4f, glow: 0.5f).Stands(1.5f, 0, -1, 2)),
            (Stage.Recover, 4, Upright),
            (Stage.Recover, 3, Rest));

        // A pillar of fire thrown up off it: the arms thrust overhead, then all of it burnt down and sagging.
        static readonly (Pose[] Frames, Stage[] Stages) BlazeBlow = Expand(Ignited,
            (Stage.Swing, 4, P(174, 26, 174, 26, -18, 0.12f, 3, heat: 1.4f, core: 1.4f, fist: 1, flame: 2, glow: 1)),
            (Stage.Strike, 1, P(180, 15, 180, 15, -20, 0.12f, 4, heat: 1.5f, core: 1.5f, fist: 1.2f, flame: 2.2f, glow: 1)),
            (Stage.Strike, 1, P(183, 12, 183, 12, -22, 0.13f, 3, heat: 1.5f, core: 1.5f, fist: 1.2f, flame: 2.3f, glow: 1)),
            (Stage.Rebound, 3, P(170, 24, 170, 24, -14, 0.05f, heat: 1.2f, core: 1.2f, fist: 1, flame: 1.8f, glow: 1).Stands(drop: 2)),
            (Stage.Held, 4, P(150, 35, 150, 35, -10, 0.03f, heat: 1, core: 1, fist: 0.8f, flame: 1.4f, glow: 0.9f).Stands(drop: 1)),
            (Stage.Pull, 7, P(64, 32, 64, 32, 5, -0.04f, dip: 6, heat: 0.6f, core: 0.5f, fist: 0.4f, flame: 0.7f, glow: 0.6f).Stands(drop: 2.5f)),
            (Stage.Recover, 6, P(8, 12, 8, 12, 12, -0.07f, dip: 10, heat: 0.45f, core: 0.3f, flame: 0.35f, glow: 0.35f).Stands(drop: 4)),
            (Stage.Recover, 5, Rest));

        // Out of its charge: the feet dug in ahead, thrown back against its own weight, then sagging over them.
        static readonly (Pose[] Frames, Stage[] Stages) SkidBlow = Expand(P(-38, 20, -38, 20, 24, -0.04f, dip: 14, heat: 0.95f, core: 0.8f, fist: 0.4f, flame: 0.9f, glow: 1).Stands(drop: 3.5f, shove: 2),
            (Stage.Rebound, 6, P(48, 34, 40, 38, -10, -0.05f, dip: -2, heat: 0.95f, core: 0.8f, fist: 0.4f, flame: 1.1f, glow: 0.9f).Stands(8, 3, -3, 5, -2)),
            (Stage.Held, 1, P(38, 30, 32, 34, -8, -0.06f, dip: 2, heat: 0.85f, core: 0.7f, flame: 0.9f, glow: 0.8f).Stands(8, 3, -3, 6, -2)),
            // The near shoulder goes on, down over the foot that holds.
            (Stage.Held, 2, P(46, 22, 12, 30, 15, -0.09f, dip: 10, heat: 0.8f, core: 0.6f, flame: 0.8f, glow: 0.7f).Stands(8, 1, 7, 7, 3)),
            (Stage.Pull, 4, P(24, 10, 24, 10, 12, -0.05f, dip: 7, heat: 0.65f, core: 0.45f, glow: 0.5f).Stands(4, 1.5f, 0, 3.5f, 1)),
            (Stage.Recover, 6, Upright),
            (Stage.Recover, 3, Rest));

        static (Pose[] Frames, Stage[] Stages)? BlowOf(LavaTitanPose pose) => pose switch
        {
            LavaTitanPose.Smash => SmashBlow,
            LavaTitanPose.Sweep => SweepBlow,
            LavaTitanPose.Hurl => HurlBlow,
            LavaTitanPose.Vent => VentBlow,
            LavaTitanPose.Punch => PunchBlow,
            LavaTitanPose.Gouge => GougeBlow,
            LavaTitanPose.Flare => FlareBlow,
            LavaTitanPose.Stomp => StompBlow,
            LavaTitanPose.Blaze => BlazeBlow,
            LavaTitanPose.Skid => SkidBlow,
            LavaTitanPose.Enter => (EnterFrames, EnterStages),
            _ => null,
        };

        // ---- The entrance: under the lava with only bubbles showing; a crusted fist breaks the surface, the other
        // arm and the head follow, it heaves itself up and out and lands, its seams cold, then lit from the heart
        // outward, and roars. ----

        static readonly Pose Under = P(0, 0, 0, 0, sink: 100, heat: 0.2f, core: 0, flame: 0, glow: 0, kindle: 0);
        static readonly (Pose[] Frames, Stage[] Stages) Entrance = Expand(Under,
            // The lava over it swells up in one great blister, and sinks again as the fist comes through.
            (Stage.Slow, 8, P(175, 8, 0, 0, sink: 100, heat: 0.2f, core: 0, flame: 0, glow: 0, shake: 0.6f, kindle: 0).Stares(0, 1)),
            (Stage.Slow, 10, P(175, 8, 40, 10, sink: 64, heat: 0.2f, core: 0, flame: 0, glow: 0, kindle: 0)),
            (Stage.Slow, 5, P(165, 10, 120, 15, sink: 58, heat: 0.2f, core: 0, flame: 0, glow: 0.2f, kindle: 0)),
            (Stage.Slow, 5, P(150, 15, 150, 15, -4, sink: 42, heat: 0.2f, core: 0.1f, flame: 0, glow: 0.5f, shake: 0.5f, kindle: 0)),
            (Stage.Swing, 7, P(110, 45, 110, 45, 4, -0.02f, 1, sink: 5, heat: 0.2f, core: 0.2f, flame: 0, glow: 0.6f, kindle: 0)),
            (Stage.Strike, 1, P(60, 70, 60, 70, -4, 0.05f, 3, heat: 0.3f, core: 0.4f, flame: 0.2f, glow: 0.8f, kindle: 0.1f)),
            (Stage.Rebound, 4, P(35, 45, 35, 45, 6, -0.08f, heat: 0.3f, core: 0.5f, flame: 0.1f, glow: 0.8f, kindle: 0.2f)),
            // The arms sag out of the shoulders, the fists after them.
            (Stage.Slow, 3, P(16, 18, 20, 22, 4, -0.05f, dip: 6, heat: 0.45f, core: 0.8f, flame: 0.3f, glow: 0.9f, kindle: 0.5f).Stands(drop: 2)),
            (Stage.Slow, 5, P(4, 9, 6, 11, 2, -0.02f, dip: 2, heat: 0.8f, core: 1.1f, flame: 0.7f, glow: 1, kindle: 1.05f).Stands(drop: 1)),
            (Stage.Slow, 6, Lerp(RoarTop, P(25, 75, 25, 75, -12, 0.05f, heat: 1, core: 1.1f, flame: 1.5f, glow: 1, shake: 1), 1)),
            // Flung wide only for the roar's first breath; then the elbows give and the hands follow down.
            (Stage.Slow, 3, P(28, 66, 30, 62, -12, 0.05f, dip: -3, heat: 1, core: 1.2f, flame: 1.5f, glow: 1, shake: 1)),
            (Stage.Slow, 4, P(24, 38, 18, 30, -6, 0.02f, heat: 0.9f, core: 1, flame: 1.1f, glow: 0.9f, shake: 0.5f)),
            (Stage.Slow, 7, Rest));

        static readonly Pose[] EnterFrames = Prepend(Under, Entrance.Frames);
        static readonly Stage[] EnterStages = Prepend(Stage.Slow, Entrance.Stages);

        static T[] Prepend<T>(T first, T[] rest)
        {
            var all = new T[rest.Length + 1];
            all[0] = first;
            System.Array.Copy(rest, 0, all, 1, rest.Length);
            return all;
        }

        // The frames of the entrance: the fist breaking the surface, the body heaving out of the lava and landing,
        // the seams lit, the roar.
        public static int EnterHand => 1 + 8 + 3;
        public static int EnterBurst => 1 + System.Array.IndexOf(Entrance.Stages, Stage.Strike);
        public static int EnterKindle => EnterBurst + 3;
        public static int EnterRoar => EnterKindle + 8;
        public static int RoarRise => 12;

        // The frame of the entrance a share of the way through it (a return visit plays only the heave on).
        public static int EnterFrameAt(float progress, bool again)
        {
            int from = again ? EnterBurst - 5 : 0;
            int to = EnterFrames.Length - 1;
            return System.Math.Max(from, System.Math.Min(to, from + (int)(progress * (to - from + 1))));
        }

        static Stage[] StagesOf(LavaTitanPose pose) => BlowOf(pose)?.Stages;

        public static int FramesOf(LavaTitanPose pose) => pose switch
        {
            LavaTitanPose.Idle => 24,
            LavaTitanPose.Walk => WalkFrames,
            LavaTitanPose.Rush => 10,
            LavaTitanPose.Heave => 16,
            LavaTitanPose.Wind => 18,
            LavaTitanPose.Call => 16,
            LavaTitanPose.Swell => 14,
            LavaTitanPose.Kneel => 16,
            LavaTitanPose.Stoop => 14,
            LavaTitanPose.Brace => 14,
            LavaTitanPose.Lift => 16,
            LavaTitanPose.Ignite => 20,
            LavaTitanPose.Crouch => 16,
            LavaTitanPose.Flinch => FlinchFrames,
            LavaTitanPose.Fall => FallFrames,
            LavaTitanPose.Roar => RoarRise + 4,
            LavaTitanPose.Broken => BrokenFall + 12,
            LavaTitanPose.Turn => TurnWay * 2,
            LavaTitanPose.Rise => RiseFrames,
            _ => BlowOf(pose)?.Frames.Length ?? 4,
        };

        // How long a blow's frame is shown (seconds); 0 for anything else.
        public static float FrameSeconds(LavaTitanPose pose, int frame)
        {
            var stages = StagesOf(pose);
            return stages == null ? 0 : StageSeconds(stages[System.Math.Max(0, System.Math.Min(stages.Length - 1, frame))]);
        }

        public static bool Swinging(LavaTitanPose pose, int frame)
        {
            var stages = StagesOf(pose);
            return stages != null && frame < stages.Length && (stages[frame] == Stage.Swing || stages[frame] == Stage.Strike);
        }

        // The frame its blow lands in; -1 for anything that is not one.
        public static int StrikeFrame(LavaTitanPose pose) => pose == LavaTitanPose.Skid ? -1 : System.Array.IndexOf(StagesOf(pose) ?? new Stage[0], Stage.Strike);

        // The wind-up that comes before each blow.
        public static LavaTitanPose WindUpOf(LavaTitanPose blow) => blow switch
        {
            LavaTitanPose.Smash => LavaTitanPose.Heave,
            LavaTitanPose.Sweep => LavaTitanPose.Wind,
            LavaTitanPose.Hurl => LavaTitanPose.Call,
            LavaTitanPose.Vent => LavaTitanPose.Swell,
            LavaTitanPose.Punch => LavaTitanPose.Kneel,
            LavaTitanPose.Gouge => LavaTitanPose.Stoop,
            LavaTitanPose.Flare => LavaTitanPose.Brace,
            LavaTitanPose.Stomp => LavaTitanPose.Lift,
            LavaTitanPose.Blaze => LavaTitanPose.Ignite,
            _ => LavaTitanPose.Heave,
        };

        // Broken's frames: this many going down, the rest over and over.
        public const int BrokenFall = 14, BrokenLands = 7, BrokenSags = 11;
        // One arm planted straight before it, the other hanging: it is propped, not lying.
        static readonly Pose Spent = P(48, 14, 4, 13, 21, -0.08f, dip: 9, heat: 0.12f, core: 0.12f, flame: 0.05f, glow: 0.08f).Stands(5, -3, 4, 6.5f, 1);

        static Pose PoseOf(LavaTitanPose pose, int frame)
        {
            int count = FramesOf(pose);
            int f = ((frame % count) + count) % count;
            float t = count > 1 ? f / (float)(count - 1) : 0;
            float cycle = f / (float)count * 2 * (float)System.Math.PI;
            float s = (float)System.Math.Sin(cycle), c = (float)System.Math.Cos(cycle);
            switch (pose)
            {
                case LavaTitanPose.Idle: return Breathing(f / (float)count);
                case LavaTitanPose.Walk: return Walking(f);
                case LavaTitanPose.Rush: return Rushing(f / (float)count);
                case LavaTitanPose.Flinch: return Flinching(f);
                case LavaTitanPose.Fall: return Falling(f);
                case LavaTitanPose.Heave:
                case LavaTitanPose.Wind:
                case LavaTitanPose.Call:
                case LavaTitanPose.Swell:
                case LavaTitanPose.Kneel:
                case LavaTitanPose.Stoop:
                case LavaTitanPose.Brace:
                case LavaTitanPose.Lift:
                case LavaTitanPose.Ignite:
                case LavaTitanPose.Crouch:
                    return WindUpPose(pose, f);
                case LavaTitanPose.Roar:
                    if (f < RoarRise) return Risen((f + 1) / (float)(RoarRise + 1), (0, Rest), (0.38f, P(18, -8, 18, -8, 9, -0.05f, dip: 7, heat: 0.7f, core: 0.8f, flame: 0.5f, glow: 0.8f).Stands(drop: 3)), (1, RoarTop));
                    return P(25 + 3 * s, 75 + 3 * c, 25 - 3 * s, 75 - 3 * c, -12, 0.05f, heat: 0.9f + 0.1f * s, core: 1, flame: 1.2f + 0.2f * c, glow: 1, shake: 1);
                case LavaTitanPose.Broken:
                {
                    if (f < BrokenFall)
                        // Down onto the one hand, held there, and the shoulders give once more.
                        return Keys(f / (float)(BrokenFall - 1), (0, P(20, 35, 20, 35, -9, 0.03f, heat: 0.9f, core: 0.8f, flame: 0.3f, glow: 0.8f)), (0.26f, P(5, 26, 0, 28, 4, -0.02f, dip: 3, heat: 0.5f, core: 0.4f, flame: 0.15f, glow: 0.4f)),
                            (0.54f, P(52, 10, 14, 16, 20, -0.07f, dip: 8, heat: 0.25f, core: 0.25f, flame: 0.05f, glow: 0.15f).Stands(5, -3, 2, 6, 1)), (0.66f, P(46, 13, 8, 14, 17, -0.05f, dip: 5, heat: 0.2f, core: 0.2f, flame: 0.05f, glow: 0.12f).Stands(5, -3, 3, 5, 1)),
                            (0.85f, P(50, 15, 2, 14, 25, -0.11f, dip: 14, heat: 0.14f, core: 0.12f, flame: 0.05f, glow: 0.08f).Stands(5, -3, 5, 7.5f, 1)), (1, Spent));
                    // Heaving for breath, its heart flickering.
                    float breath = (float)System.Math.Sin((f - BrokenFall) / 12f * 2 * System.Math.PI);
                    return P(48, 14, 4 + breath, 13, 21 - 1.5f * breath, -0.08f + 0.02f * breath, dip: 9 - 2 * breath, heat: 0.12f + 0.05f * breath, core: 0.14f + 0.1f * breath, flame: 0.05f, glow: 0.08f).Stands(5, -3, 4, 6.5f - 0.5f * breath, 1);
                }
                case LavaTitanPose.Turn: return Turning(f % TurnWay, f < TurnWay ? 1 : -1);
                case LavaTitanPose.Rise: return Rising(t);
                default:
                {
                    var blow = BlowOf(pose);
                    return blow == null ? Rest : blow.Value.Frames[f];
                }
            }
        }

        // ---- Drawing. ----

        static int R(float v) => (int)System.Math.Round(v);

        static readonly Rgba Crust = new Rgba(58, 30, 26);
        static readonly Rgba WhiteHot = new Rgba(255, 244, 196);
        static readonly Rgba Molten = new Rgba(255, 128, 32);
        static readonly Rgba Ember = new Rgba(196, 52, 20);
        static readonly Rgba FlameBase = new Rgba(232, 92, 24);
        static readonly Rgba FlameMid = new Rgba(255, 168, 48);
        static readonly Rgba FlameTip = new Rgba(255, 232, 128);
        static readonly Rgba EyeDim = new Rgba(150, 60, 24);
        static readonly Rgba EyeLit = new Rgba(255, 196, 64);
        static readonly Rgba PoolDark = new Rgba(70, 24, 16);
        static readonly Rgba PoolMain = new Rgba(208, 72, 20);
        static readonly Rgba PoolLight = new Rgba(255, 160, 48);

        // One frame. Faces right; WorldView flips it for the left.
        public static PixelImage Draw(BossView view, LavaTitanPose pose, int frame, int phase) => Render(view, PoseOf(pose, frame), frame, NoiseOf(pose, frame), phase, out _);

        // Where the head, the hands and the body are in a frame (picture pixels): for the preview's check that nothing
        // jumps from one frame to the next, and for where WorldView throws fire from.
        public struct Joints
        {
            public float HeadX, HeadY, HandX, HandY, CoreX, CoreY;
            public int Top, Bottom, Left, Right;
        }

        public static Joints JointsOf(BossView view, LavaTitanPose pose, int frame)
        {
            Render(view, PoseOf(pose, frame), frame, NoiseOf(pose, frame), 1, out var joints);
            return joints;
        }

        // A vector turned about a unit axis (Rodrigues), degrees.
        static (float X, float Y, float Z) Turn(float x, float y, float z, float kx, float ky, float kz, float degrees)
        {
            if (degrees == 0) return (x, y, z);
            float a = degrees * (float)System.Math.PI / 180, c = (float)System.Math.Cos(a), s = (float)System.Math.Sin(a);
            float dot = kx * x + ky * y + kz * z;
            float cx = ky * z - kz * y, cy = kz * x - kx * z, cz = kx * y - ky * x;
            return (x * c + cx * s + kx * dot * (1 - c), y * c + cy * s + ky * dot * (1 - c), z * c + cz * s + kz * dot * (1 - c));
        }

        // odd: which way it shakes; frame: how its flames and the heat in its seams flicker.
        static PixelImage Render(BossView view, Pose p, int odd, int frame, int phase, out Joints joints)
        {
            var data = ViewOf(view);
            var skin = Detailed ? data.Rock : null;
            var image = skin?.Image ?? data.Image;
            var burning = skin?.Hot ?? data.Hot;
            var canvas = new PixelImage(Width, Height);
            var depth = new float[Width, Height];
            var owner = new Part[Width, Height];
            int bodyTop = Height;
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    depth[x, y] = float.NegativeInfinity;
            joints = new Joints { Top = int.MaxValue, Left = int.MaxValue, Bottom = -1, Right = -1 };
            float yaw = data.Yaw * (float)System.Math.PI / 180;
            // Ahead (F) and the body's right-to-left (Side) in the view: x right, y down, z toward the viewer.
            float fx = (float)System.Math.Sin(yaw), fz = (float)System.Math.Cos(yaw);
            float sx = (float)System.Math.Cos(yaw), sz = -(float)System.Math.Sin(yaw);
            int shake = p.Shake > 0 ? ((odd & 1) == 0 ? 1 : -1) * R(p.Shake) : 0;
            float stretch = 1 + p.Squash;
            float ground = Headroom + Ground;
            // After the second phase's roar it burns hotter and its flames stand taller, more again in the last phase.
            float hot = p.Heat + (phase >= 3 ? 0.25f : phase >= 2 ? 0.1f : 0);
            float flame = p.Flame + (phase >= 3 ? 0.4f : phase >= 2 ? 0.2f : 0);
            // The near arm in front of the trunk, the far one behind it; seen square on, both beside it.
            float nearness = data.Yaw <= 0.1f || data.Yaw >= 179.9f ? 0.5f : data.Yaw == 90 ? 3 : 1.5f;

            // A point of the picture (x, y, toward the viewer z) to the canvas: the upper body leaned about the hips,
            // squashed toward the floor, lifted, shaken.
            (float X, float Y, float Z) Leaned(float x, float y, float z, float extra)
            {
                if (y >= data.Hip && extra == 0) return (x, y, z);
                var (vx, vy, vz) = Turn(x - data.HipX, y - data.Hip, z, sx, 0, sz, -(p.Lean + extra));
                if (p.Roll != 0) (vx, vy, vz) = Turn(vx, vy, vz, fx, 0, fz, p.Roll);
                return (data.HipX + vx, data.Hip + vy + (vz - z) * Toward, vz);
            }
            // The soles keep their shape however low it crouches: what is above them is squashed and let down into the knees.
            float squeeze = ((BodyHeight * stretch) - Sole) / (BodyHeight - Sole);
            float hips = System.Math.Max(Sole + 1, Ground - data.Hip);
            (float X, float Y) Place(float x, float y)
            {
                float high = Ground - y, share = System.Math.Max(0, System.Math.Min(1, (high - Sole) / (hips - Sole)));
                float up = high <= Sole ? high : Sole + (high - Sole) * squeeze;
                float cx = data.MiddleX + (x - data.MiddleX) * (1 - p.Squash * 0.5f * share) + Margin + shake;
                return (cx, ground - up + p.Drop * share - p.Lift + p.Sink);
            }
            // The same for a part of the body: over the hips all of it goes with the shove; a leg reaches from there to where its
            // foot stands.
            (float X, float Y, float Z) Stood(float x, float y, Part part)
            {
                float ahead = p.Shove, up = 0, front = 0;
                float lx = x, ly = y, lz = 0;
                if (part == Part.LegA || part == Part.LegB)
                {
                    float lift = part == Part.LegA ? p.LegA : p.LegB, step = part == Part.LegA ? p.StepA : p.StepB;
                    float down = System.Math.Max(0, System.Math.Min(1, (y - data.Hip) / System.Math.Max(1, hips - Sole)));
                    // A raised foot: the lower the row, the higher it goes, and a little ahead, the knee further than either.
                    up = lift * (0.3f + 0.7f * down);
                    front = lift * (0.35f * down + 0.3f * (float)System.Math.Sin(System.Math.PI * down));
                    // The toes of a raised foot come up before its heel.
                    if (y > Ground - Sole - 2) up += System.Math.Min(2.4f, lift * 0.5f) * System.Math.Max(0, System.Math.Min(1, ((x - data.MiddleX) * fx + 1) / 7));
                    ahead += (step - p.Shove) * down + front;
                }
                else (lx, ly, lz) = Leaned(x, y, 0, part == Part.Head || part == Part.Eye ? p.Dip : 0);
                var (cx, cy) = Place(lx, ly);
                if (part == Part.Head || part == Part.Eye) cx += p.Look;
                return (cx + fx * ahead, cy - up + fz * ahead * Toward, lz + fz * front);
            }
            void Put(float x, float y, float z, Rgba c, Part part)
            {
                int px = R(x), py = R(y);
                if (!canvas.Inside(px, py) || z < depth[px, py]) return;
                depth[px, py] = z;
                canvas[px, py] = c;
                owner[px, py] = part;
                if (part == Part.Head || part == Part.Trunk) bodyTop = System.Math.Min(bodyTop, py);
            }

            // The colour of a pixel of the body in this pose: lava cooled or burning by how hot it is and how far from
            // the heart the seams are lit, the heart flaring, the hands molten, the eyes.
            float glow = System.Math.Max(0, System.Math.Min(1, p.Glow + (phase >= 3 ? 0.3f : 0)));
            var eye = glow < 0.5f ? EyeDim.Mix(EyeLit, glow * 2) : EyeLit.Mix(WhiteHot, (glow - 0.5f) * 2);
            bool aside = data.Yaw > 40 && data.Yaw < 100;
            int chin = 0;
            if (aside)
                for (int y = 63; y > 0 && chin == 0; y--)
                    for (int x = 0; x < 64; x++)
                        if (data.Parts[x, y] == Part.Head) chin = y;
            Rgba Colour(int x, int y, Part part, float reach)
            {
                var c = image[x, y];
                if (part == Part.Eye) return eye;
                float h = burning[x, y];
                float fromCore = Distance(x - data.CoreX, y - data.CoreY);
                if (h > 0)
                {
                    float heat = hot;
                    if (p.Kindle < 1)
                    {
                        // Lit from the heart outward: past the edge of the light the seams are still a dark crust.
                        float edge = p.Kindle * data.CoreReach * 1.1f;
                        heat = fromCore <= edge - 3 ? heat : fromCore >= edge ? 0.05f : 0.05f + (heat - 0.05f) * (edge - fromCore) / 3;
                    }
                    heat += (PixelNoise.Value(x, y + frame * 7, 51) - 0.5f) * 0.14f;
                    // Seen from the side the shoulder is before the face: the crack under the chin tells where it looks.
                    if (aside && p.Kindle >= 1 && y >= chin - 2 && y <= chin + 5 && (x - data.MiddleX) * fx > 0) heat += 0.4f * System.Math.Min(1, 0.3f + p.Glow);
                    if (part == Part.Trunk && fromCore < 10) heat += p.Core * (1 - fromCore / 10) * 0.6f * System.Math.Min(1, p.Kindle * 3);
                    if (heat < 0.5f) c = c.Mix(Crust.Mix(Ember, h * heat * 1.4f), (0.5f - heat) * 1.8f);
                    // Its cooled rim only reddens as the middle goes white.
                    else if (skin != null && h < 0.5f) c = c.Mix(h < 0.3f ? FlameBase : FlameMid, System.Math.Min(0.6f, (heat - 0.5f) * 0.9f));
                    else c = c.Mix(heat < 0.9f ? FlameTip : WhiteHot, System.Math.Min(0.6f, (heat - 0.5f) * 0.9f * (0.4f + 0.6f * h)));
                }
                else if (skin != null) c = skin.Lit(c, x, y, hot, p.Kindle, fromCore, data.CoreReach);
                // The light of its own heart on the tops of its knees, so that the legs stand off the floor.
                if (h <= 0 && (part == Part.LegA || part == Part.LegB) && y >= data.Hip + 2 && y <= data.Hip + 6)
                    c = c.Mix(Ember, 0.32f * System.Math.Min(1, hot + 0.3f) * System.Math.Min(1, p.Kindle) * (1 - System.Math.Abs(y - data.Hip - 4) / 3f));
                if (skin != null && reach > 0.6f && p.Fist > 0) return skin.Molten(c, x, y, h, reach, p.Fist * System.Math.Min(1, p.Kindle * 2), frame);
                if (reach > 0.7f && p.Fist > 0)
                {
                    // The hands burn molten: the rock reddens and cracks open bright in places.
                    float m = System.Math.Min(1, p.Fist * (reach - 0.7f) / 0.3f) * System.Math.Min(1, p.Kindle * 2);
                    if (h > 0 || PixelNoise.Value(x, y + frame / 2, 53) < m * 0.45f) c = c.Mix(h > 0 ? FlameTip : Molten, System.Math.Min(0.9f, m));
                    else c = c.Mix(Ember, m * 0.35f);
                }
                return c;
            }

            // The trunk, the head and the legs, each pixel in four to leave no holes as it leans and squashes.
            float headX = 0, headY = 0, heads = 0;
            // Seen from the side the far leg is behind the near one.
            float farLeg = data.Yaw <= 0.1f || data.Yaw >= 179.9f ? 0 : -0.1f;
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    var part = data.Parts[x, y];
                    if (part == Part.None || part == Part.ArmA || part == Part.ArmB) continue;
                    var c = Colour(x, y, part, 0);
                    float z = part == Part.Head || part == Part.Eye ? 0.2f : part == Part.LegB ? farLeg : 0;
                    for (int k = 0; k < 4; k++)
                    {
                        var (cx, cy, lz) = Stood(x + ((k & 1) == 0 ? -0.25f : 0.25f), y + (k < 2 ? -0.25f : 0.25f), part);
                        Put(cx, cy, z + lz * 0.2f, c, part);
                        if (k == 0 && (part == Part.Head || part == Part.Eye))
                        {
                            headX += cx;
                            headY += cy;
                            heads++;
                        }
                    }
                    if (view != BossView.Side || part != Part.LegA) continue;
                    // The far leg: the near one's double in the shade behind it.
                    c = c.Scale(0.55f);
                    for (int k = 0; k < 4; k++)
                    {
                        var (cx, cy, lz) = Stood(x + ((k & 1) == 0 ? -0.25f : 0.25f), y + (k < 2 ? -0.25f : 0.25f), Part.LegB);
                        Put(cx, cy, -0.5f + lz * 0.2f, c, Part.LegB);
                    }
                }

            // What an arm hid where it hung in front of the body (the picture has nothing there): the body behind it,
            // filled from the nearest of the body's own pixels in the row, darker, behind everything else, so that an
            // arm raised or swung away leaves rock and not a hole. Seen square on the arms hang beside the body and
            // hide only its edge; seen from an angle one hangs over the hip and leg.
            bool square = data.Yaw <= 0.1f || data.Yaw >= 179.9f;
            for (int y = 0; y < 64; y++)
            {
                // The trunk narrows toward the hips; of a leg only its edge was under the arm.
                int hidden = square ? 3 : R(9 - 6 * System.Math.Max(0, System.Math.Min(1, (y - 20) / (data.Hip - 20))));
                for (int x = 0; x < 64; x++)
                {
                    var part = data.Parts[x, y];
                    if (part != Part.ArmA && part != Part.ArmB) continue;
                    // Where the floor shows between them the arm hid nothing.
                    int near = -1;
                    bool left = true, right = true;
                    for (int k = 1; k <= hidden && near < 0; k++)
                    {
                        foreach (int nx in new[] { x - k, x + k })
                        {
                            if (nx < 0 || nx >= 64 || !(nx < x ? left : right)) continue;
                            var other = data.Parts[nx, y];
                            if (other == Part.None && nx < x) left = false;
                            if (other == Part.None && nx > x) right = false;
                            if (other == Part.None || other == Part.ArmA || other == Part.ArmB || other == Part.Eye) continue;
                            near = nx;
                            break;
                        }
                    }
                    if (near < 0) continue;
                    var c = skin != null ? skin.Under(near, x, y) : data.Hot[near, y] > 0 ? Crust : image[near, y].Scale(0.8f);
                    var (cx, cy, lz) = Stood(x, y, data.Parts[near, y] == Part.Head ? Part.Trunk : data.Parts[near, y]);
                    for (int k = 0; k < 4; k++) Put(cx + ((k & 1) == 0 ? -0.25f : 0.25f), cy + (k < 2 ? -0.25f : 0.25f), -1 + lz * 0.2f, c, Part.Trunk);
                }
            }

            // The arms: each a bone from the shoulder (which leans with the body) with the picture's width round it. The
            // bone is turned out to the side, then raised ahead, in three dimensions and seen from the view's angle
            // (shorter as it points at the viewer or away); the width stays across the bone as it is seen, so an arm
            // never thins to a line. Nearer than the trunk where it comes toward the viewer.
            float handX = 0, handY = 0, handFar = -1;
            void Arm(Part arm, float px, float py, float length, float dirX, float dirY, float flex, float outward, float baseZ, bool record)
            {
                if (length <= 0) return;
                float side = arm == Part.ArmA ? 1 : -1;
                // An arm drawn reaching ahead at rest (the side views) is raised from there as if from hanging.
                float ahead = (float)System.Math.Atan2(dirX * fx, dirY) * 180 / (float)System.Math.PI * System.Math.Abs(fx);
                flex -= ahead * System.Math.Max(0, System.Math.Min(1, flex / 90));
                var (spx, spy, spz) = Leaned(px, py, 0, 0);
                var (shoulderX, shoulderY) = Place(spx, spy);
                shoulderX += fx * p.Shove;
                shoulderY += fz * p.Shove * Toward;
                // The bone and the way across it, turned.
                var bone = Turn(dirX, dirY, 0, side * fx, 0, side * fz, outward);
                bone = Turn(bone.X, bone.Y, bone.Z, sx, 0, sz, flex);
                var across = Turn(-dirY, dirX, 0, side * fx, 0, side * fz, outward);
                across = Turn(across.X, across.Y, across.Z, sx, 0, sz, flex);
                float bx = bone.X, by = bone.Y + bone.Z * Toward;
                // Its hand comes to the floor and no lower: the elbow gives.
                float floor = ground + 1 + System.Math.Max(0, bone.Z) * length * Toward - p.Lift;
                float bends = by > 0.05f && shoulderY + by * length > floor ? System.Math.Max(0.5f, (floor - shoulderY) / (by * length)) : 1;
                float seen = Distance(bx, by);
                float ux = seen > 0.05f ? bx / seen : 0, uy = seen > 0.05f ? by / seen : 1;
                // Across the bone on the screen, on the side the turned width points to.
                float nx = -uy, ny = ux;
                float ax0 = across.X, ay0 = across.Y + across.Z * Toward;
                if (nx * ax0 + ny * ay0 < -0.05f || (System.Math.Abs(nx * ax0 + ny * ay0) <= 0.05f && nx * -dirY + ny * dirX < 0))
                {
                    nx = -nx;
                    ny = -ny;
                }
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        if (data.Parts[x, y] != arm) continue;
                        float reach = Distance(x - px, y - py) / length;
                        var c = Colour(x, y, arm, reach);
                        for (int k = 0; k < 9; k++)
                        {
                            float ox = x + (k % 3 - 1) / 3f - px, oy = y + (k / 3 - 1) / 3f - py;
                            float along = ox * dirX + oy * dirY, wide = ox * -dirY + oy * dirX;
                            float ax = spx + bx * along * bends + nx * wide, ay = spy + by * along * bends + ny * wide;
                            // An arm is as long as it is however low the body goes: the shoulder is let down, not the arm squashed.
                            float cx = shoulderX + ax - spx, cy = shoulderY + ay - spy;
                            Put(cx, cy, baseZ + spz + bone.Z * along, c, arm);
                            if (record && k == 4 && reach > handFar)
                            {
                                handFar = reach;
                                handX = cx;
                                handY = cy;
                            }
                        }
                    }
            }
            Arm(Part.ArmA, data.AX, data.AY, data.ALength, data.ADirX, data.ADirY, p.AFlex, p.AOut, nearness, true);
            Arm(Part.ArmB, data.BX, data.BY, data.BLength, data.BDirX, data.BDirY, p.BFlex, p.BOut, data.Yaw == 0 || data.Yaw == 180 ? nearness : -nearness, data.ALength <= 0);

            // The heart flaring through the chest (seen from the front).
            var (coreLx, coreLy, _) = Leaned(data.CoreX, data.CoreY, 0, 0);
            var (coreX, coreY) = Place(coreLx, coreLy);
            coreX += fx * p.Shove;
            coreY += fz * p.Shove * Toward;
            if (p.Core > 0.55f && data.Yaw < 100 && p.Kindle >= 0.5f)
            {
                float r = 0.8f + (p.Core - 0.55f) * 2.2f;
                for (int y = (int)(coreY - r - 1); y <= coreY + r + 1; y++)
                    for (int x = (int)(coreX - r - 1); x <= coreX + r + 1; x++)
                    {
                        if (!canvas.Inside(x, y) || canvas[x, y].A == 0 || depth[x, y] > 0.5f) continue;
                        float d = Distance(x - coreX, y - coreY);
                        if (d > r + 0.5f) continue;
                        canvas[x, y] = canvas[x, y].Mix(WhiteHot, d < r * 0.5f ? 0.9f : 0.55f);
                    }
            }

            // Flames licking up off its shoulders and head: tongues standing on the top of the body, flickering.
            if (flame > 0.05f)
            {
                // They stand on the body and go with it.
                int moved = R(coreX - data.CoreX - Margin);
                var tongues = new List<(int X, int Y, int Tall)>();
                for (int x = 0; x < Width; x++)
                {
                    int y = 0;
                    while (y < Height && canvas[x, y].A == 0) y++;
                    // Only where the top of the body is a shoulder or the head (not an arm raised over it).
                    if (y >= Height || y > bodyTop + 20 || (owner[x, y] != Part.Head && owner[x, y] != Part.Trunk)) continue;
                    float n = PixelNoise.Value(x - moved, 0, 61);
                    if (n < 0.6f) continue;
                    float flick = PixelNoise.Value(x - moved, frame, 62);
                    int tall = R(flame * (1.5f + 3.5f * n) * (0.7f + 0.6f * flick));
                    if (tall > 0) tongues.Add((x, y, tall));
                }
                foreach (var (x, y, tall) in tongues)
                    for (int k = 1; k <= tall; k++)
                    {
                        float u = k / (float)tall;
                        int lean = R((float)System.Math.Sin(frame * 1.3f + (x - moved) * 0.7f) * u * 1.2f);
                        int px = x + lean, py = y - k;
                        if (!canvas.Inside(px, py) || canvas[px, py].A > 0) continue;
                        canvas[px, py] = u < 0.35f ? FlameBase : u < 0.75f ? FlameMid : FlameTip;
                        depth[px, py] = 0;
                    }
            }

            // Leaning or a raised arm can open a narrow gap where the parts met: within where the body stood at rest, a
            // see-through slit with body both sides is closed with the body's own pixels.
            var rest = new bool[Width, Height];
            bool parted = System.Math.Abs(p.StepA - p.StepB) > 3;
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    var part = data.Parts[x, y];
                    if (part == Part.None) continue;
                    // Between two feet apart there is floor.
                    if (parted && y >= data.Hip) continue;
                    // And between the hips and an arm hanging clear of them.
                    if (square && (part == Part.ArmA || part == Part.ArmB))
                    {
                        int nx = x;
                        while (nx != 32 && data.Parts[nx, y] == part) nx += x < 32 ? 1 : -1;
                        if (data.Parts[nx, y] == Part.None) continue;
                    }
                    var (cx, cy) = Place(x, y);
                    cx += fx * p.Shove;
                    cy += fz * p.Shove * Toward;
                    for (int oy = -1; oy <= 1; oy++)
                        if (canvas.Inside(R(cx), R(cy) + oy)) rest[R(cx), R(cy) + oy] = true;
                }
            canvas.CloseGaps(rest, new Rgba(20, 18, 20), 4);
            // And a slit shut in between an arm and the trunk, where the arm hung against it at rest.
            canvas.FillHoles(40);

            joints.HeadX = heads > 0 ? headX / heads : coreX;
            joints.HeadY = heads > 0 ? headY / heads : coreY - 12;
            joints.HandX = handFar >= 0 ? handX : coreX;
            joints.HandY = handFar >= 0 ? handY : coreY;
            joints.CoreX = coreX;
            joints.CoreY = coreY;

            // Sunk into the lava (the whole body let down into the floor): everything under its surface is gone, a pool
            // round where it went down.
            var result = new PixelImage(Width, Height);
            int line = R(ground);
            float middle = data.MiddleX + Margin + shake;
            bool pool = p.Sink >= 3;
            float half = data.HalfWidth * System.Math.Min(1.1f, 0.7f + p.Sink / 60);
            if (pool) Pool(result, middle, line, half, false, frame);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    var c = canvas[x, y];
                    if (c.A == 0) continue;
                    if (p.Sink > 0.5f && y > line) continue;
                    // Just above the lava the body glows with it.
                    if (pool && y > line - 3) c = c.Mix(Molten, 0.35f + 0.1f * (y - line + 3));
                    result[x, y] = c;
                    joints.Top = System.Math.Min(joints.Top, y);
                    joints.Bottom = System.Math.Max(joints.Bottom, y);
                    joints.Left = System.Math.Min(joints.Left, x);
                    joints.Right = System.Math.Max(joints.Right, x);
                }
            if (pool) Pool(result, middle, line, half, true, frame);
            if (pool && p.Bulge > 0.05f) Blister(result, middle, line, half, p.Bulge, frame);
            return result;
        }

        // The lava over it pushed up in one great blister: dark skin round its foot, stretched thin and bright over its top.
        static void Blister(PixelImage image, float middle, int line, float half, float bulge, int frame)
        {
            float rx = half * (0.55f + 0.25f * bulge), tall = 15 * bulge;
            for (int y = (int)(line - tall - 1); y <= line + 3; y++)
                for (int x = (int)(middle - rx - 1); x <= middle + rx + 1; x++)
                {
                    if (!image.Inside(x, y)) continue;
                    float u = (x - middle) / rx, v = y <= line ? (line - y) / System.Math.Max(1, tall) : (y - line) / 3.5f, d = u * u + v * v;
                    if (d > 1) continue;
                    float lit = v * 0.7f - u * 0.3f + 0.35f * (PixelNoise.Value(x / 2, y / 2 + frame / 3, 66) - 0.5f);
                    bool vein = y <= line && System.Math.Abs(PixelNoise.Value((int)(u * 9 + 20), (int)(v * 5), 67) - 0.5f) < 0.07f;
                    image[x, y] = d > 0.84f ? PoolDark : vein || lit > 0.58f ? FlameTip : lit > 0.3f ? PoolLight : PoolMain;
                }
        }

        // The pool of lava it rose from: a crust broken by bright cracks, slow rings and bubbles, the far half behind
        // the body, the near half over where the body goes into it.
        static void Pool(PixelImage image, float middle, int line, float half, bool near, int frame)
        {
            float rx = half + 5, ry = 4 + half * 0.28f;
            for (int y = (int)(line - ry - 2); y <= line + ry + 2; y++)
                for (int x = (int)(middle - rx - 2); x <= middle + rx + 2; x++)
                {
                    if (!image.Inside(x, y)) continue;
                    if (near != (y >= line)) continue;
                    float u = (x - middle) / rx, v = (y - line) / ry;
                    float d = (float)System.Math.Sqrt(u * u + v * v);
                    if (d > 1) continue;
                    if (near && image[x, y].A > 0 && d < 0.8f) continue;
                    // Rings of bright lava running slowly out under a broken crust, a glowing rim.
                    float ring = (d * 5 - frame / 10f) % 1;
                    if (ring < 0) ring += 1;
                    bool crack = PixelNoise.Value(x / 2, y, 63 + frame / 6) < 0.28f;
                    var c = d > 0.9f ? PoolDark : ring < 0.18f || crack ? PoolLight : d < 0.45f ? PoolMain.Mix(PoolLight, 0.3f) : PoolMain;
                    image[x, y] = c;
                }
            if (!near) return;
            // Bubbles swelling and bursting on the surface.
            for (int i = 0; i < 5; i++)
            {
                int life = 10 + (i * 3) % 7, age = (frame + i * 5) % life;
                float bx = middle + (PixelNoise.Value(i, (frame + i * 5) / life, 64) - 0.5f) * rx * 1.5f;
                float by = line + (PixelNoise.Value(i, (frame + i * 5) / life, 65) - 0.5f) * ry * 1.2f;
                int r = age < life - 2 ? age * 2 / life + 1 : 0;
                for (int y = -r; y <= r; y++)
                    for (int x = -r; x <= r; x++)
                    {
                        int px = R(bx) + x, py = R(by) + y;
                        if (x * x + y * y > r * r + 1 || !image.Inside(px, py) || image[px, py].A == 0) continue;
                        image[px, py] = x * x + y * y >= r * r ? PoolDark : FlameTip;
                    }
                if (r == 0 && image.Inside(R(bx), R(by) - 2)) image[R(bx), R(by) - 2] = FlameMid;
            }
        }
    }
}
