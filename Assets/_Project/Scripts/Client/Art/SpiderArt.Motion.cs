using System;

namespace Game.Client
{
    // How the silk mother moves between and through her poses (Docs/BossMotion.md): hung from a thread by her weight, gone
    // along one with her legs folded, and still but for one leg feeling the floor. Methods only, and no kept poses: which
    // file's fields are made first is not known.
    static partial class SpiderArt
    {
        // The last frames of a wind-up: at its height, straining.
        const int Strains = 2;
        // How far behind her swing her legs hang, in so many steps from one side to the other.
        public const int HangSways = 9;

        public static bool WindsUp(SpiderPose pose) => pose is SpiderPose.Rear or SpiderPose.Cock or SpiderPose.Spin or SpiderPose.Crouch or SpiderPose.Gape or SpiderPose.Gather or SpiderPose.Splay or SpiderPose.Tug;

        // The poses that go round and round, and so may be come into anywhere.
        public static bool GoesRound(SpiderPose pose) => pose is SpiderPose.Idle or SpiderPose.Walk or SpiderPose.Rush or SpiderPose.Hang;

        // The frame of a wind-up this far through: her weight gone back at once, slower towards the height, and there held
        // straining until the blow. A short pull at the threads after another begins where the last let go.
        public static int WindFrame(SpiderPose pose, float progress, float seconds, float now)
        {
            int rises = FramesOf(pose) - Strains;
            if (progress >= 0.8f) return rises + (int)(now * 22) % Strains;
            double u = Math.Max(0, progress) / 0.8, eased = 1 - Math.Pow(1 - u, 1.6);
            int first = pose == SpiderPose.Tug && seconds < 0.9f ? (int)((TwangAt[1] + 0.03f) * (rises - 1)) : 0;
            return Math.Clamp(first + (int)(eased * (rises - first)), first, rises - 1);
        }

        // How far across the floor one stride each way takes her, looked at from this way: less where it runs into the
        // picture, as the picture does.
        public static float StrideTiles(float x, float y)
        {
            float length = (float)Math.Sqrt(x * x + y * y);
            if (length < 0.001f) return 1.25f;
            (x, y) = (x / length, y / length * Deep);
            return 1.25f * (float)Math.Sqrt(x * x + y * y);
        }

        // ---- The poses. ----

        static float[] Values(Pose p)
        {
            var v = new float[58];
            (v[0], v[1], v[2], v[3], v[4], v[5], v[6]) = (p.Fwd, p.Up, p.Pitch, p.AbFwd, p.AbUp, p.Swell, p.Fang);
            (v[7], v[8], v[9], v[10], v[11], v[12]) = (p.Glow, p.Spin, p.Thread, p.Tuck, p.Curl, p.Strand);
            for (int i = 0; i < 8; i++) (v[13 + i], v[21 + i], v[29 + i], v[37 + i], v[45 + i]) = (p.F[i], p.O[i], p.U[i], p.T[i], p.C[i]);
            (v[53], v[54], v[55], v[56], v[57]) = (p.Side, p.Roll, p.Yaw, p.AbTurn, p.AbRoll);
            return v;
        }

        static Pose Posed(float[] v)
        {
            var p = P(v[0], v[1], v[2], v[3], v[4], v[5], v[6], v[7], v[8], v[9], v[10], v[11], v[12]);
            for (int i = 0; i < 8; i++) (p.F[i], p.O[i], p.U[i], p.T[i], p.C[i]) = (v[13 + i], v[21 + i], v[29 + i], v[37 + i], v[45 + i]);
            (p.Side, p.Roll, p.Yaw, p.AbTurn, p.AbRoll) = (v[53], v[54], v[55], v[56], v[57]);
            return p;
        }

        // Along the key poses in one flowing go: at rest at the first and the last, and in between only what turns back
        // there; never past a key (Fritsch and Carlson's slopes).
        static Pose Through(float t, (float At, Pose Pose)[] keys)
        {
            int last = keys.Length - 1;
            if (t <= keys[0].At) return Lerp(keys[0].Pose, keys[0].Pose, 0);
            if (t >= keys[last].At) return Lerp(keys[last].Pose, keys[last].Pose, 0);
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

        // A little past rest, on the side away from where she comes back from.
        static Pose Settling(Pose from)
        {
            var p = P(fwd: Bound(-0.12f * from.Fwd, 1.2f), up: Bound(-0.12f * from.Up, 1), pitch: Bound(-0.1f * from.Pitch, 3), abFwd: Bound(-0.12f * from.AbFwd, 1), abUp: Bound(-0.15f * from.AbUp, 1.6f));
            for (int i = 0; i < 8; i++) (p.F[i], p.O[i]) = (Bound(-0.06f * from.F[i], 0.8f), Bound(-0.06f * from.O[i], 0.6f));
            return p;
        }

        static float Bound(float value, float most) => Math.Clamp(value, -most, most);

        // Held at its height by main force.
        static Pose Strained(Pose p, bool back)
        {
            float shake = back ? -1 : 1;
            p.Up += 0.3f * shake;
            p.AbUp -= 0.5f * shake;
            p.Swell += 0.015f * shake;
            for (int i = 0; i < 8; i++)
                if (p.U[i] > 2) p.U[i] += (i < 4 ? 0.7f : -0.7f) * shake;
                else if (p.Strand > 0.5f && i % 4 == 0) p.F[i] += 0.6f * shake;
            return p;
        }

        // Down a thread: the legs in under her, the front feet on it ahead of her and the hind ones dragged, her weight
        // slung from it; and near its end the front pair put out to stop her.
        static Pose Gliding(float t) => Through(t, new[]
        {
            (0, Crouched),
            (0.3f, P(fwd: 5, up: 1.5f, pitch: -9, abUp: 3.5f, abFwd: -1, fang: 0.4f, strand: 0.9f, tuck: 0.5f, p0: (15, -5, 5), p1: (4, -3, 3), p2: (-6, -4, 3), p3: (-15, -2, 5))),
            (0.55f, P(fwd: 6, up: 2.2f, pitch: -11, abUp: 4.5f, abFwd: -1.5f, fang: 0.5f, strand: 1, tuck: 0.56f, p0: (17, -5, 6), p1: (4, -3, 4), p2: (-7, -4, 4), p3: (-18, -2, 7))),
            (0.75f, P(fwd: 6, up: 1.4f, pitch: -8, abUp: 3.5f, abFwd: -1, fang: 0.5f, strand: 1, tuck: 0.45f, p0: (15, -4, 6), p1: (5, -2, 3), p2: (-5, -3, 3), p3: (-14, -1, 5))),
            (1, P(fwd: 6, up: 0, pitch: 3, abUp: 1, fang: 0.4f, strand: 0.5f, tuck: 0.14f, p0: (10, 0, 5), p1: (6, 1, 2), p2: (-2, 0, 0), p3: (-6, 0, 1))),
        });

        // Her feet set against it, the weight run on over them, back, and still: one leg tried on the floor.
        static Pose Braking(int frame)
        {
            const int stops = 9;
            if (frame < stops) return Through(frame / (stops - 1f), new[] { (0, Gliding(1)), (0.3f, Braked), (0.75f, Settling(Braked)), (1, Rest) });
            var p = P();
            (p.F[4], p.U[4]) = frame == stops ? (0.8f, 2.4f) : frame == stops + 1 ? (1.4f, 3) : (0.8f, 0.6f);
            return p;
        }

        // Hung head down by the abdomen, the legs folded and slack: they and the abdomen come after her swing.
        static Pose Hanging(int sway, bool twitches)
        {
            var p = Lagging(PoseOf(SpiderPose.Rise, HangFrame), sway / (HangSways / 2f));
            if (twitches) (p.F[1], p.U[1]) = (p.F[1] + 5, p.U[1] + 9);
            return p;
        }

        // lag: how far they are left behind ahead of her (1) or behind her (-1).
        static Pose Lagging(Pose p, float lag)
        {
            float free = p.Tuck <= 0 ? 0 : 1 / Math.Max(0.25f, 1 - p.Tuck);
            for (int i = 0; i < 8; i++)
            {
                p.F[i] += 3.2f * lag * free;
                p.O[i] += (i < 4 ? -1.4f : 1.4f) * lag * free;
            }
            p.AbFwd += 1.6f * lag;
            p.Pitch += 7 * lag;
            return p;
        }

        // Coming down her thread she turns on it a little, less the nearer the floor.
        static Pose Swayed(int frame, Pose p) => p.Tuck <= 0.05f || p.Thread <= 0 ? p : Lagging(p, 0.8f * p.Tuck * (float)Math.Sin(frame * 0.55f));

        // The hang of her legs for a stroke she is on her thread for. gone: how far through the swing (0 before it), since:
        // seconds since the one before it ended (big for none).
        public static int HangFrameOf(float gone, float since, float now)
        {
            float lag = gone > 0 && gone < 1 ? -(float)Math.Sin(gone * Math.PI)
                : 0.42f * (float)Math.Sin(now * 3.1f) + (since < 1.5f ? 0.9f * (float)(Math.Exp(-2.6 * since) * Math.Sin(since * 8.5)) : 0);
            int sway = Math.Clamp((int)Math.Round((lag + 1) * (HangSways / 2)), 0, HangSways - 1);
            bool still = gone <= 0 && since > 0.6f;
            return sway * 2 + (still && now % 1.7f < 0.12f ? 1 : 0);
        }

        // ---- Between two poses. ----

        // How many frames it takes from one to another: few enough apart that the eye goes with it.
        public static int JointsBetween(int from, int fromFrame, int to, int toFrame)
        {
            float[] a = Values(PoseOf((SpiderPose)from, fromFrame)), b = Values(PoseOf((SpiderPose)to, toFrame));
            float most = 0;
            for (int i = 0; i < a.Length; i++)
            {
                float step = i switch { 0 or 1 => 2.8f, 2 => 8, 3 or 4 => 3, 5 => 0.08f, 6 or 7 or 12 => 0.5f, 8 => 0.3f, 9 => 0.5f, 10 => 0.2f, 11 => 0.25f, < 29 => 3.6f, < 37 => 6, < 45 => 0.2f, < 53 => 0.25f, 53 => 2.8f, _ => 12 };
                most = Math.Max(most, Math.Abs(a[i] - b[i]) / step);
            }
            return most <= 1 ? 0 : Math.Min(5, (int)Math.Ceiling(most) - 1);
        }

        static Pose Joining(SpiderPose from, int fromFrame, SpiderPose to, int toFrame, int step, int joints)
        {
            float u = step / (joints + 1f);
            return Lerp(PoseOf(from, fromFrame), PoseOf(to, toFrame), u * u * (3 - 2 * u));
        }

        public static PixelImage DrawJoint(BossView view, SpiderPose from, int fromFrame, SpiderPose to, int toFrame, int step, int joints, int phase) =>
            Render(view, Joining(from, fromFrame, to, toFrame, step, joints), phase, out _);

        public static Joints JointsOfJoint(BossView view, SpiderPose from, int fromFrame, SpiderPose to, int toFrame, int step, int joints)
        {
            Render(view, Joining(from, fromFrame, to, toFrame, step, joints), 1, out var points);
            return points;
        }
    }
}
