using System;

namespace Game.Client
{
    // How the antlion moves between and through its poses (Docs/BossMotion.md): it never leaves its pit, so all it does is
    // told by how deep it lies, and by which end of it: the head comes up out of the sand and goes down in it before the
    // rest. Methods only, and no kept poses: which file's fields are made first is not known.
    static partial class AntlionArt
    {
        // The last frames of a wind-up: at its height, straining.
        const int Strains = 2;
        // Lying in wait: a breath, and then sand flicked off the head.
        const int BreathFrames = 12, FlickFrames = 8, IdleFrames = BreathFrames + FlickFrames;

        public static bool WindsUp(AntlionPose pose) => pose is AntlionPose.Gape or AntlionPose.Scoop or AntlionPose.Dig or AntlionPose.Plow or AntlionPose.Sink or AntlionPose.Rear or AntlionPose.Spread or AntlionPose.Submerge or AntlionPose.Haul;

        // The poses that go round and round, and so may be come into anywhere.
        public static bool GoesRound(AntlionPose pose) => pose is AntlionPose.Idle or AntlionPose.Walk or AntlionPose.Burrow or AntlionPose.Shuffle;

        // The frame of a wind-up this far through: its weight gone at once, slower towards the height, and there held
        // straining until the blow. Raking goes on evenly instead.
        public static int WindFrame(AntlionPose pose, float progress, float now)
        {
            int rises = FramesOf(pose) - Strains;
            bool rakes = pose is AntlionPose.Dig or AntlionPose.Haul;
            float height = rakes ? 0.88f : 0.8f;
            if (progress >= height) return rises + (int)(now * 22) % Strains;
            double u = Math.Max(0, progress) / height;
            return Math.Clamp((int)((rakes ? u : 1 - Math.Pow(1 - u, 1.6)) * rises), 0, rises - 1);
        }

        // The frame it lies waiting in, so far through a round of it: a breath, sand flicked off, and two breaths more.
        public static int WaitFrame(float round)
        {
            round -= (float)Math.Floor(round);
            const float breath = 0.3f, flick = 0.1f;
            if (round >= breath && round < breath + flick) return BreathFrames + Math.Min(FlickFrames - 1, (int)((round - breath) / flick * FlickFrames));
            if (round > breath) round -= flick;
            return (int)(round / breath * BreathFrames) % BreathFrames;
        }

        // How much of its tipping each part of it goes through, down the screen.
        static float Tipped(Part part) => part switch
        {
            Part.Abdomen => 0.9f,
            Part.Head or Part.JawA or Part.JawB => -0.5f,
            Part.Thorax => 0.1f,
            _ => 0.3f,
        };

        // ---- The poses. ----

        static float[] Values(Pose p) => new[] { p.HeadAhead, p.HeadUp, p.Open, p.AbdAhead, p.AbdUp, p.Swell, p.StepA, p.StepB, p.Lift, p.Stretch, p.Sink, p.Shake, p.Sand, p.Tip, p.Heap };

        static Pose Posed(float[] v) => P(v[0], v[1], v[2], v[3], v[4], v[5], v[6], v[7], v[8], v[9], v[10], v[11], v[12], v[13], v[14]);

        // Along the key poses in one flowing go: at rest at the first and the last, and in between only what turns back
        // there; never past a key (Fritsch and Carlson's slopes).
        static Pose Through(float t, (float At, Pose Pose)[] keys)
        {
            int last = keys.Length - 1;
            if (t <= keys[0].At) return keys[0].Pose;
            if (t >= keys[last].At) return keys[last].Pose;
            int k = 1;
            while (k < last && t >= keys[k].At) k++;
            float[] a = Values(keys[k - 1].Pose), b = Values(keys[k].Pose), before = k > 1 ? Values(keys[k - 2].Pose) : null, after = k < last ? Values(keys[k + 1].Pose) : null;
            float h = keys[k].At - keys[k - 1].At, u = (t - keys[k - 1].At) / h;
            float into = k > 1 ? keys[k - 1].At - keys[k - 2].At : 1, on = k < last ? keys[k + 1].At - keys[k].At : 1;
            static float Slope(float d0, float d1, float h0, float h1) => d0 * d1 <= 0 ? 0 : 3 * (h0 + h1) / ((2 * h1 + h0) / d0 + (h1 + 2 * h0) / d1);
            var v = new float[a.Length];
            for (int i = 0; i < v.Length; i++)
            {
                float d = (b[i] - a[i]) / h;
                float m0 = before == null ? 0 : Slope((a[i] - before[i]) / into, d, into, h);
                float m1 = after == null ? 0 : Slope(d, (after[i] - b[i]) / on, h, on);
                float u2 = u * u, u3 = u2 * u;
                v[i] = (2 * u3 - 3 * u2 + 1) * a[i] + (u3 - 2 * u2 + u) * h * m0 + (3 * u2 - 2 * u3) * b[i] + (u3 - u2) * h * m1;
            }
            return Posed(v);
        }

        // Breathing through the abdomen, the jaws set wide and twitching; and now and then the head dipped and jerked up to
        // throw off the sand that has run down on it.
        static Pose Waiting(int f)
        {
            var p = Rest;
            if (f < BreathFrames)
            {
                float b = 0.5f - 0.5f * (float)Math.Cos(f / (float)BreathFrames * 2 * Math.PI);
                (p.Swell, p.HeadUp, p.Sink, p.Tip) = (0.07f * b, 0.8f * b, IdleSink - 0.9f * b, 4 - 0.8f * b);
                p.Open += f switch { 3 => 5, 4 => 8, 5 => 2, 8 => -5, 9 => -2, _ => 2 * b };
                return p;
            }
            return Through((f - BreathFrames + 1) / (float)FlickFrames, new[]
            {
                (0, p),
                (0.36f, P(3, -2, 4, abdUp: 1, sink: 12, tip: -2)),
                (0.6f, P(-1, 4, 26, sink: 10, tip: 9, sand: 0.45f)),
                (0.76f, P(0, 2, 24, sink: 10.5f, tip: 6, sand: 0.2f)),
                (1, p),
            });
        }

        // Struck: the head jerked in and the jaws shut, and out again.
        static Pose Struck(int f) => f switch
        {
            0 => P(-1.5f, 0.5f, 4, abdAhead: 1, swell: -0.04f, sink: 12, tip: 1.5f),
            1 => P(-2.5f, 1, -2, abdAhead: 1.5f, swell: -0.05f, sink: 12.5f, tip: 1),
            2 => P(-1.2f, 0.5f, 6, abdAhead: 0.7f, sink: 12, tip: 2),
            _ => P(0, 0, 13, sink: 11.5f, tip: 3),
        };

        // Head first into the sand, the abdomen last; the sand closes over it in a hill.
        static Pose Going(float t) => Through(t, new[]
        {
            (0, Rest),
            (0.3f, P(4, -3, 0, abdUp: 3, stretch: -0.04f, sink: 15, tip: -8, sand: 0.3f)),
            (0.65f, P(3, -2, -4, abdUp: 2, stepA: 2, stepB: -2, sink: 27, tip: -4, sand: 0.4f, heap: 0.4f)),
            (1, Running(0)),
        });

        // Running under the sand: a hill of it goes across the floor, the tips of the jaws cutting through ahead.
        static Pose Running(float cycle)
        {
            float s = (float)Math.Sin(cycle), c = (float)Math.Cos(cycle);
            return P(4 + s, 1 + 0.5f * s, 8 + 5 * c, sink: 34 + s, shake: 0.4f, sand: 0.4f, tip: 16, heap: 0.92f + 0.08f * c);
        }

        // Its wind-ups, each from where it lies: the weight goes the other way first.
        static Pose Winding(AntlionPose pose, int f)
        {
            int rises = FramesOf(pose) - Strains;
            var keys = pose switch
            {
                AntlionPose.Gape => new[] { (0, Rest), (0.3f, P(2, -1, 10, abdAhead: 1, stretch: -0.03f, sink: 12, tip: 0)), (1, Gaped) },
                AntlionPose.Scoop => new[] { (0, Rest), (0.3f, P(-1, 2, 22, sink: 10, tip: 7)), (1, Scooped) },
                AntlionPose.Dig => new[] { (0, Rest), (0.2f, Rocked(1)), (0.4f, Rocked(-1)), (0.6f, Rocked(1)), (0.8f, Rocked(-1)), (1, Dug) },
                AntlionPose.Plow => new[] { (0, Rest), (0.3f, P(-2, 2, 20, abdAhead: -2, sink: 10, tip: 6)), (1, Plowed) },
                AntlionPose.Sink => new[] { (0, Rest), (0.3f, P(0, 2, 8, stepA: 2, stepB: -2, sink: 10, tip: 5)), (0.65f, P(0, 0, 20, stepA: -2, stepB: 2, sink: 15, tip: 4, shake: 0.4f)), (1, Sunk) },
                AntlionPose.Rear => new[] { (0, Rest), (0.32f, P(3, -2, 8, abdAhead: 1, stretch: -0.05f, sink: 13, tip: -2)), (1, Reared) },
                AntlionPose.Spread => new[] { (0, Rest), (0.3f, P(1, 0, 4, sink: 12, tip: 2)), (1, Spreaded) },
                AntlionPose.Submerge => new[] { (0, Rest), (0.35f, P(4, -3, 0, abdUp: 2, stretch: -0.04f, sink: 18, tip: -8)), (1, Submerged) },
                // Two rakes, the second further and slower, ending stretched out for the haul.
                _ => new[] { (0, Rest), (0.24f, Lerp(Rest, Reached, 0.85f)), (0.48f, Raked), (0.86f, Reached), (1, P(9.5f, -1.5f, 38, abdAhead: 2, stepA: 2, stepB: 3, stretch: -0.07f, sink: 11, tip: 1)) },
            };
            if (f < rises) return Through((f + 1f) / rises, keys);
            return Strained(keys[keys.Length - 1].Item2, f == rises);
        }

        // Raking, its weight on the legs of one side and then of the other, and deeper each time.
        static Pose Rocked(int side) => P(1.5f - side, -1 - side, 10 + 4 * side, swell: 0.04f + 0.03f * side, stepA: 3 * side, stepB: -3 * side, stretch: -0.04f, sink: 13 - side, tip: -2 + side, sand: 0.15f);

        // Held at its height by main force.
        static Pose Strained(Pose p, bool back)
        {
            float shake = back ? -1 : 1;
            p.HeadUp += 0.9f * shake;
            p.Open += 2.5f * shake;
            p.Swell += 0.02f * shake;
            return p;
        }

        // Thrown up with the jaws wide, thrashing to one side and the other; then the sand it lived in takes it, tail first,
        // the jaws clawing at the air and shutting slowly as they go under last.
        static Pose Dying(float t) => Through(t, new[]
        {
            (0, Rest),
            (0.1f, P(-3, 9, 52, abdAhead: -2, stretch: 0.08f, lift: 2, sink: 3, tip: 13, sand: 0.8f)),
            (0.19f, P(4, -2, -8, abdAhead: 2, stepA: 3, stepB: -3, stretch: -0.08f, sink: 7, tip: 0, sand: 0.4f)),
            (0.29f, P(-2, 8, 48, abdAhead: -2, stepA: -3, stepB: 3, stretch: 0.05f, sink: 5, tip: 13, sand: 0.6f)),
            (0.4f, P(4, 0, 30, stepA: 2, stepB: -1, stretch: -0.05f, sink: 11, tip: 5)),
            (0.52f, P(0, 5, 50, sink: 16, tip: 13)),
            (0.62f, P(2, 3, 12, sink: 20, tip: 15)),
            (0.72f, P(0, 5, 46, sink: 26, tip: 18)),
            (0.86f, P(1, 5, 30, sink: 32, tip: 22)),
            (1, P(1, 4, -8, sink: 47, tip: 22)),
        });

        // ---- The sand heaped over it as it runs beneath. ----

        static void Heaped(PixelImage image, float middle, int line, float half, float heap)
        {
            float rx = half * (1.05f - 0.15f * heap) + 3, ry = 5 + half * 0.2f, tall = 10 * heap;
            for (int x = (int)(middle - rx); x <= middle + rx + 1; x++)
            {
                float u = (x - middle) / rx;
                if (u * u >= 1) continue;
                float round = (float)Math.Sqrt(1 - u * u);
                int top = R(line - (ry * 0.35f + tall) * round * round), foot = R(line + ry * round);
                for (int y = top; y <= foot; y++)
                {
                    if (!image.Inside(x, y)) continue;
                    float v = (y - top) / (float)Math.Max(1, foot - top), light = v + 0.35f * u;
                    // Loose sand running off its back in ripples.
                    bool ripple = (y * 2 + R(3 * u * u * rx / 6)) % 7 == 0 && v > 0.25f && v < 0.85f;
                    var c = light < 0.25f ? SandLight : light < 0.72f ? SandMain : SandShade;
                    image[x, y] = ripple ? c.Mix(SandShade, 0.5f) : v > 0.94f ? SandShade.Mix(SandDark, 0.3f) : c;
                }
            }
        }

        // ---- Between two poses. ----

        // How many frames it takes from one to another: few enough apart that the eye goes with it.
        public static int JointsBetween(int from, int fromFrame, int to, int toFrame)
        {
            float[] a = Values(PoseOf((AntlionPose)from, fromFrame)), b = Values(PoseOf((AntlionPose)to, toFrame));
            float most = 0;
            for (int i = 0; i < a.Length; i++)
            {
                float step = i switch { 2 => 14, 5 => 0.08f, 8 => 2, 9 => 0.06f, 10 => 4.5f, 11 or 12 => 9, 13 => 5, 14 => 0.4f, _ => 3 };
                most = Math.Max(most, Math.Abs(a[i] - b[i]) / step);
            }
            return most <= 1 ? 0 : Math.Min(5, (int)Math.Ceiling(most) - 1);
        }

        public static PixelImage DrawJoint(BossView view, AntlionPose from, int fromFrame, AntlionPose to, int toFrame, int step, int joints, int phase)
        {
            float u = step / (joints + 1f);
            return Render(view, Lerp(PoseOf(from, fromFrame), PoseOf(to, toFrame), u * u * (3 - 2 * u)), step, phase, out _);
        }
    }
}
