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

        // Breathing, still as a crystal: the abdomen goes up and down slowly, the head a little with it, and the front legs
        // draw in after it, late; its light last.
        static Pose Breath(float cycle)
        {
            float At(float late) => 0.5f - 0.5f * (float)Math.Cos((cycle - late) * 2 * Math.PI);
            float b = At(0), after = At(0.1f), legs = At(0.3f), light = At(0.24f);
            return P(up: 0.9f * b, pitch: 1.2f * b, abUp: 2.4f * after - 0.6f, swell: 0.04f * after, fang: 0.2f * b, crown: 0.12f + 0.2f * light, gem: 0.18f * light,
                p0: (-1.5f * legs, -0.8f * legs, 0));
        }

        // A blow felt: the head jerked back and the tips of the front legs drawn in, on legs that stay where they stand; and
        // once the white has gone out of her, the abdomen swings after it, once.
        static Pose Rung(float t) => Keys(t,
            (0, P(fwd: -2.2f, up: -1, pitch: 5, abUp: 0.4f, fang: 0.4f, crown: 0.6f, p0: (-3, -2, 1.5f))),
            (0.12f, P(fwd: -3, up: -1.6f, pitch: 7, abUp: 1, fang: 0.5f, crown: 0.7f, p0: (-5, -3, 2))),
            (0.36f, P(fwd: -0.8f, up: -0.4f, pitch: 1, abFwd: -1, abUp: 2.4f, abSide: 2.2f, fang: 0.2f, crown: 0.4f, p0: (-2, -1.5f, 0))),
            (0.62f, P(fwd: 0.3f, abUp: -1.6f, abSide: -1.6f, crown: 0.25f)),
            (0.82f, P(abUp: 0.5f, abSide: 0.5f, crown: 0.18f)),
            (1, P(crown: 0.12f)));

        // Coming round on the spot: the legs of the side she turns to stay down as the pivot, those of the other step round,
        // one half and then the other. The head stops first; the abdomen hangs back, swings past and comes in.
        static Pose Rounding(int f, int way)
        {
            float lag = f < TurnSteps ? -1.6f - 0.8f * f : f == TurnSteps ? 0.5f : f == TurnSteps + 1 ? 3 : f == TurnSteps + 2 ? 2.4f : f == TurnSteps + 3 ? 1 : 0.2f;
            var p = P(up: f < TurnSteps ? -0.8f : f == TurnSteps ? -1.4f : -0.4f * (TurnFrames - 1 - f) / TurnSteps, pitch: f < TurnSteps ? -2 : 0, abSide: way * lag, abUp: Math.Abs(lag) * 0.3f, crown: 0.2f);
            for (int leg = 0; leg < 8; leg++)
            {
                bool inner = leg < 4 == way > 0, first = FirstSet(leg);
                // The pivots only shift their weight; the outer ones go up and round in two goes, and once more at the end.
                float up = f < TurnSteps ? (first == f < TurnSteps / 2 ? (f % 2 == 0 ? 4.5f : 3) : 0) : f == TurnSteps + 1 && !first ? 2.6f : 0;
                if (inner) up = up > 3 ? 1.4f : 0;
                p.U[leg] = up;
                p.F[leg] = up > 0 ? inner ? 0.6f : 2.5f : 0;
                p.O[leg] = inner ? -0.8f : up > 0 ? 1.2f : 0;
            }
            return p;
        }

        // Her finisher spent on nobody: thrown back, then the front legs fold in under her, the head comes down to the
        // crystal she sits on, and the abdomen sinks after it.
        static Pose Slumped(float breath, float light) => P(fwd: 3.5f, up: -7.4f + 0.7f * breath, pitch: -13 + 2 * breath, abFwd: -0.5f, abUp: -1.5f + 1.6f * breath, swell: -0.05f + 0.05f * breath, fang: 0.7f - 0.3f * breath,
            crown: light, p0: (-10, -7, 0.5f), p1: (-3, 5, 0), p2: (1, 6.5f, 0), p3: (4, 5, 0));

        static Pose Breaking(float t) => Keys(t,
            (0, Rest),
            (0.25f, P(fwd: -3, up: 1, pitch: 14, swell: 0.02f, fang: 1, crown: 1, flare: 0.3f, p0: (-3, 1, 9), p1: (-2, 1, 4), p3: (1, 0, 0))),
            (0.5f, P(fwd: 2, up: -4, pitch: -7, abUp: 5.5f, fang: 0.8f, crown: 0.3f, p0: (-7, -4, 4), p1: (-2, 3, 1), p2: (0, 3, 0), p3: (2, 2, 0))),
            (0.72f, P(fwd: 4, up: -8, pitch: -15, abUp: 4, fang: 0.8f, crown: 0.05f, p0: (-10, -7, 0.5f), p1: (-3, 5, 0), p2: (1, 6, 0), p3: (4, 4, 0))),
            (0.88f, P(fwd: 3.5f, up: -7.2f, pitch: -12, abUp: -3, swell: 0.05f, fang: 0.7f, crown: 0.05f, p0: (-10, -7, 0.5f), p1: (-3, 5, 0), p2: (1, 6.5f, 0), p3: (4, 5, 0))),
            (1, Slumped(0, 0.05f)));

        // Short breaths, and now and then a light in the crown that does not take.
        static Pose Spent(float cycle) => Slumped(0.5f - 0.5f * (float)Math.Cos(cycle * 2 * Math.PI), Math.Abs(cycle - 0.5f) < 0.05f ? 0.5f : 0.05f);

        // Up again: the front legs come out and are set down, she pushes herself up on them, and the abdomen comes last.
        static Pose Risen(float t) => Keys(t,
            (0, Slumped(0, 0.1f)),
            (0.26f, P(fwd: 2, up: -7, pitch: -6, abUp: -2, fang: 0.4f, crown: 0.15f, p0: (3, 3, 6), p1: (-2, 4, 0), p2: (1, 5, 0), p3: (3, 4, 0))),
            (0.42f, P(fwd: 1.5f, up: -7.4f, pitch: -4, abUp: -2.5f, fang: 0.3f, crown: 0.2f, p0: (4, 3, 0), p1: (-1, 3, 0), p2: (0.5f, 4, 0), p3: (2, 3, 0))),
            (0.74f, P(fwd: -0.5f, up: 1.6f, pitch: 6, abUp: -4, fang: 0.2f, crown: 0.5f, p0: (2, 1.5f, 0), p1: (0, 1, 0), p2: (0, 1, 0), p3: (0, 1, 0))),
            (0.88f, P(up: 0.2f, pitch: 1, abUp: 1.8f, crown: 0.35f, p0: (0.5f, 0.5f, 0))),
            (1, P(crown: 0.12f)));

        // Where she touches what she stands on: a short dark blue shadow under each foot that is down, and one under all of
        // her that spreads once her legs are folded over her. Only where nothing of her is.
        static void Grounded(PixelImage image, Pose p, Skeleton body, Dot[] feet, Dot chest)
        {
            var shade = new Rgba(20, 24, 66);
            void Pool(float cx, float cy, float rx, float ry, int alpha)
            {
                for (int y = Math.Max(0, (int)(cy - ry)); y <= Math.Min(Height - 1, (int)(cy + ry + 1)); y++)
                    for (int x = Math.Max(0, (int)(cx - rx)); x <= Math.Min(Width - 1, (int)(cx + rx + 1)); x++)
                    {
                        float dx = (x - cx) / rx, dy = (y - cy) / ry;
                        if (dx * dx + dy * dy <= 1 && image[x, y].A == 0) image[x, y] = shade.WithAlpha(alpha);
                    }
            }
            if (p.Curl > 0.45f)
            {
                float lies = Math.Min(1, (p.Curl - 0.45f) / 0.5f);
                Pool(chest.X - (chest.X - OriginX) * 0.5f, OriginY + 1, 9 + 11 * lies, 2.5f + 2 * lies, 120);
                return;
            }
            for (int leg = 0; leg < 8; leg++)
                if (body.Foot[leg].U < 1) Pool(feet[leg].X, feet[leg].Y + 1.5f, 3.6f, 1.7f, 150);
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
                // The legs come up over her one pair after another, from behind.
                (0.64f, P(up: -6, swell: -0.06f, fang: 0.35f, crown: 0.45f, curl: 0.04f, p0: (7, 7, 1), p1: (3, 8, 1), p2: (-3, 7.5f, 5), p3: (-6, 5, 13))),
                (0.74f, P(up: -6.3f, swell: -0.08f, fang: 0.3f, crown: 0.4f, curl: 0.12f, p0: (7, 7, 2), p1: (3, 7, 8), p2: (-2, 5, 14), p3: (-3, 2, 16))),
                (0.84f, P(up: -6.4f, swell: -0.09f, fang: 0.3f, crown: 0.3f, curl: 0.4f, p0: (6, 5, 10), p1: (2, 4, 12), p2: (-1, 2, 11), p3: (-1, 1, 10))),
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
            return Math.Min(to is CrystalQueenPose.Idle ? 6 : to is CrystalQueenPose.Turn or CrystalQueenPose.Flinch ? 1 : 4, (int)(most / 3.2f));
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
                or (CrystalQueenPose.Spring, CrystalQueenPose.Rush) or (CrystalQueenPose.Rush, CrystalQueenPose.Skid)
                or (CrystalQueenPose.Broken, CrystalQueenPose.Rise) or (CrystalQueenPose.Rise, CrystalQueenPose.Idle);

        // A wind-up, which she passes through to what comes after.
        public static bool WindsUp(CrystalQueenPose pose) => pose is CrystalQueenPose.Rear or CrystalQueenPose.Crouch or CrystalQueenPose.Prism or CrystalQueenPose.Bristle or CrystalQueenPose.Lift or CrystalQueenPose.Brood;

        // Folded on the floor and coming apart from its edge inwards: what is left of her at each step (1 to GoneSteps - 1).
        public const int GoneSteps = 6;
        public static PixelImage DrawGone(BossView view, int phase, int step)
        {
            var image = Draw(view, CrystalQueenPose.Die, FramesOf(CrystalQueenPose.Die) - 1, phase);
            var far = new int[Width * Height];
            const int most = 14;
            for (int pass = 1; pass <= most; pass++)
                for (int y = 1; y < Height - 1; y++)
                    for (int x = 1; x < Width - 1; x++)
                    {
                        int at = y * Width + x;
                        if (image[x, y].A == 255 && far[at] == pass - 1 && far[at - 1] >= pass - 1 && far[at + 1] >= pass - 1 && far[at - Width] >= pass - 1 && far[at + Width] >= pass - 1
                            && (pass > 1 || image[x - 1, y].A == 255 && image[x + 1, y].A == 255 && image[x, y - 1].A == 255 && image[x, y + 1].A == 255)) far[at] = pass;
                    }
            // In splinters a few pixels across, not in rings.
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int cell = (x + y / 2) / 4 * 73 + (y - x / 3 + 60) / 4 * 151;
                    if (far[y * Width + x] + (cell * 37 & 7) * 0.6f - 2 < step * 2.4f - 1.5f || image[x, y].A < 255) image[x, y] = default;
                }
            return image;
        }
    }
}
