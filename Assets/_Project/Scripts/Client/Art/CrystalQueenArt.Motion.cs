using System;

namespace Game.Client
{
    // How the crystal queen goes from one pose to the next (Docs/BossMotion.md): she springs from crystal to crystal,
    // comes down on it feet first and sits there still as a statue; every wind-up starts with her weight the other way
    // and ends held, trembling; and whatever she turns to next, she passes through the frames between.
    static partial class CrystalQueenArt
    {
        // Her weight the other way (dip), through the keys between, a little past the goal, and held there, trembling.
        static Pose Wound(int f, int count, float tremble, Pose dip, Pose goal, params (float At, Pose Pose)[] between)
        {
            int held = Math.Max(3, (int)Math.Round(count * 0.24f)), last = count - held;
            if (f >= last) return Tremble(f == last ? Lerp(Rest, goal, 1.03f) : goal, (f - last) % 2 == 0 ? tremble : -tremble);
            var keys = new (float At, Pose Pose)[between.Length + 3];
            keys[0] = (0, Lerp(Rest, dip, 0.45f));
            keys[1] = (0.16f, dip);
            between.CopyTo(keys, 2);
            keys[keys.Length - 1] = (1, Lerp(Rest, goal, 1.05f));
            return Keys(f / (float)last, keys);
        }

        static Pose Tremble(Pose of, float by)
        {
            var pose = Lerp(of, of, 0);
            pose.Up += by;
            pose.AbUp -= by * 0.6f;
            for (int leg = 0; leg < 8; leg++)
                if (pose.U[leg] > 1) pose.U[leg] += (leg < 4 ? by : -by) * 1.6f;
            return pose;
        }

        // Breathing, still as a crystal: the head rises first and the abdomen after it, its light last.
        static Pose Breath(float cycle)
        {
            float At(float late) => 0.5f - 0.5f * (float)Math.Cos((cycle - late) * 2 * Math.PI);
            float b = At(0), after = At(0.12f), light = At(0.24f);
            return P(up: 1.1f * b, pitch: 1.2f * b, abUp: 1.2f * after - 0.2f, swell: 0.035f * after, fang: 0.2f * b, crown: 0.12f + 0.2f * light, gem: 0.18f * light);
        }

        // The habit of hers: one front leg lifted, and the crystal under her rapped twice; the crown rings with it.
        static Pose Rap(float t) => Keys(t,
            (0, Rest),
            (0.2f, P(fwd: -0.5f, up: 0.6f, pitch: 2, crown: 0.2f, l0: (1, -1, 9))),
            (0.34f, P(fwd: 0.4f, up: 0.2f, pitch: -2.5f, crown: 0.7f, l0: (3, -2, 0))),
            (0.52f, P(pitch: -1, up: 0.4f, crown: 0.35f, l0: (3, -2, 7))),
            (0.66f, P(fwd: 0.6f, pitch: -3, crown: 1, flare: 0.25f, l0: (4, -2, 0))),
            (0.8f, P(fwd: 0.4f, pitch: -2, crown: 0.5f, l0: (4, -2, 0))),
            (0.9f, P(fwd: 0.1f, crown: 0.3f, l0: (2, -1, 3))),
            (1, Rest));

        // In the air: thrown off with the hind legs, gathered in as she flies, and every leg held out for the crystal.
        static Pose Flown(float t)
        {
            var thrown = P(fwd: 5, up: 5, pitch: 13, abUp: -2, fang: 0.4f, crown: 0.35f, p0: (5, -1, 7), p1: (2, -2, 2), p2: (-4, -2, 0), p3: (-7, -3, 0));
            var reaching = P(fwd: 1, up: 5, pitch: -6, abUp: 4, fang: 0.2f, crown: 0.4f, p0: (5, 2, 0), p1: (2, 2, 0), p2: (0, 2, 0), p3: (-3, 2, 0));
            return Keys(t,
                (0, Lerp(Crouched, thrown, 0.4f)),
                (0.14f, thrown),
                (0.42f, P(fwd: 3, up: 3, pitch: 5, abUp: 1, fang: 0.3f, crown: 0.4f, tuck: 0.6f, p0: (2, 0, 3))),
                (0.62f, P(fwd: 2, up: 3.5f, pitch: -2, abUp: 3, fang: 0.2f, crown: 0.4f, tuck: 0.5f)),
                (0.88f, reaching),
                (1, Lerp(Rest, reaching, 0.8f)));
        }

        // Down on it: the legs give under her, the abdomen comes down after, she rises a little past and is still.
        static Pose Perched(float t) => Keys(t,
            (0, P(fwd: 1, up: -2.6f, pitch: -5, abUp: 3, crown: 0.4f, p0: (3, 2, 0), p1: (1, 2, 0), p2: (0, 2, 0), p3: (-2, 2, 0))),
            (0.22f, P(fwd: 0.5f, up: -6, pitch: -6, abUp: -1, crown: 0.5f, p0: (3, 2.5f, 0), p1: (1, 2.5f, 0), p2: (0, 2.5f, 0), p3: (-2, 2.5f, 0))),
            (0.6f, P(fwd: -0.5f, up: 1.4f, pitch: 3, abUp: -1, crown: 0.3f, p0: (1, 1, 0), p1: (0, 1, 0), p2: (0, 1, 0), p3: (-1, 1, 0))),
            (0.82f, P(up: -0.5f, abUp: 0.8f, crown: 0.2f)),
            (1, Rest));

        // Her fall: thrown up by the blow with the crown blazing, one side gives way, then the other, and what is left of
        // her folds in on itself on the floor.
        static Pose Fallen(float t)
        {
            var leans = P(fwd: -1, up: -3, pitch: 5, swell: -0.03f, fang: 0.8f, crown: 0.7f, p0: (0, 3, 2), p1: (-1, 4, 1), p2: (1, 4, 0), p3: (3, 3, 0));
            for (int leg = 0; leg < 4; leg++) (leans.O[leg], leans.U[leg]) = (leans.O[leg] - 7, leans.U[leg] + 6);
            var curled = P(up: -6.5f, swell: -0.1f, curl: 1);
            return Keys(t,
                (0, P(fwd: -1.5f, up: 1, pitch: 6, fang: 0.6f, crown: 0.8f, p0: (-2, 2, 5))),
                (0.1f, P(fwd: -4, up: 3, pitch: 17, swell: 0.02f, fang: 1, crown: 1, flare: 0.8f, p0: (-6, 4, 14), p1: (-2, 3, 5), p3: (1, 1, 0))),
                (0.28f, leans),
                // Down flat with the legs thrown out all round her, before they fold up over her.
                (0.44f, P(fwd: 1, up: -6.5f, pitch: -5, abUp: 1, swell: -0.05f, fang: 0.5f, crown: 0.4f, p0: (6, 6, 1), p1: (3, 7, 0), p2: (-3, 7, 0), p3: (-6, 6, 1))),
                (0.54f, P(fwd: 0.5f, up: -5.6f, pitch: -1, abUp: -1, swell: -0.05f, fang: 0.4f, crown: 0.55f, p0: (7, 7, 3), p1: (3, 8, 2), p2: (-3, 8, 2), p3: (-7, 7, 3))),
                (0.7f, P(up: -6.3f, swell: -0.08f, fang: 0.3f, crown: 0.4f, curl: 0.2f, p0: (7, 6, 9), p1: (3, 7, 9), p2: (-3, 7, 9), p3: (-7, 6, 9))),
                (0.93f, Lerp(Rest, curled, 1.03f)),
                (1, curled));
        }

        // How far apart two frames are, in frames of the game: the most any joint of hers has to go.
        public static int JointsBetween(CrystalQueenPose from, int fromFrame, CrystalQueenPose to, int toFrame)
        {
            var (a, b) = (Solve(PoseOf(from, fromFrame)), Solve(PoseOf(to, toFrame)));
            float Far((float F, float R, float U) p, (float F, float R, float U) q) => (float)Math.Sqrt((p.F - q.F) * (p.F - q.F) + (p.R - q.R) * (p.R - q.R) + (p.U - q.U) * (p.U - q.U));
            float most = Math.Max(Far(a.Chest, b.Chest) * 1.5f, Far(a.Abdomen, b.Abdomen) * 1.5f);
            for (int leg = 0; leg < 8; leg++) most = Math.Max(most, Math.Max(Far(a.Foot[leg], b.Foot[leg]), Far(a.Knee[leg], b.Knee[leg])));
            // Nothing hurries her back to rest.
            return Math.Min(to == CrystalQueenPose.Idle ? 6 : 4, (int)(most / 3.2f));
        }

        // One of the frames between two poses: eased out of the one and into the other.
        public static PixelImage DrawJoint(BossView view, CrystalQueenPose from, int fromFrame, CrystalQueenPose to, int toFrame, int step, int joints, int phase)
        {
            float u = step / (float)(joints + 1);
            return Render(view, Lerp(PoseOf(from, fromFrame), PoseOf(to, toFrame), u * u * (3 - 2 * u)), toFrame, phase, out _);
        }

        // Which frames follow on by themselves, so nothing is drawn between.
        public static bool Follows(CrystalQueenPose from, CrystalQueenPose to) => from == to || WindUpOf(to) == from && from != CrystalQueenPose.Idle
            || (from, to) is (CrystalQueenPose.Crouch, CrystalQueenPose.Aloft) or (CrystalQueenPose.Aloft, CrystalQueenPose.Perch) or (CrystalQueenPose.Crouch, CrystalQueenPose.Spring)
                or (CrystalQueenPose.Spring, CrystalQueenPose.Rush) or (CrystalQueenPose.Rush, CrystalQueenPose.Skid);

        // A wind-up, which she passes through to what comes after.
        public static bool WindsUp(CrystalQueenPose pose) => pose is CrystalQueenPose.Rear or CrystalQueenPose.Crouch or CrystalQueenPose.Prism or CrystalQueenPose.Bristle or CrystalQueenPose.Lift or CrystalQueenPose.Brood;
    }
}
