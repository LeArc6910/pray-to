using System;
using System.Collections.Generic;

namespace Game.Client
{
    // How the apostle goes from one thing to the next (Docs/BossMotion.md): it never stands on the ground, and its wings
    // go before the rest of it. They tilt toward where it will turn before it turns, they are on their way in a wind-up
    // while the body still sinks the other way, and they are the last to fold after a blow. The frames between two poses
    // that do not follow on are pictures of their own, numbered from JointBase up, so whatever draws it by pose and
    // frame draws them as well.
    static partial class FallenApostleArt
    {
        // Two breaths, the second with its wing seen to; one beat of the wings in flight and the floor it carries it over
        // (tiles); a breath when spent; a blow felt.
        public const int BreathFrames = 16, IdleFrames = 2 * BreathFrames, BeatFrames = 12, SpentFrames = 16, RoarLoop = 8, FlinchFrames = 9;
        // Two beats of it: the one it sets off on, leant far into it with its robe drawn out behind, and the ones after.
        public const int FlyFrames = 2 * BeatFrames;
        public const float BeatTiles = 2.4f, FlinchStep = 0.04f;

        const float Round1 = 2 * (float)Math.PI;

        static float Smooth(float u)
        {
            u = Clamp01(u);
            return u * u * (3 - 2 * u);
        }

        static float Sine(float turns) => (float)Math.Sin(turns * Round1);

        // ---- Resting and flying, level or with the wings tilted into a turn. bank: -2 (all the way to its right) to 2 (to
        // its left); a tilted frame is numbered by the tilt and then the frame it would be level. ----

        const int Tilted = 100;

        // (Three and four either way: turned and come to rest, its outer wing's ends still swung on, and then let droop.)
        public static int Bank(int frame, int bank)
            => bank == 0 ? frame : Tilted * (Math.Abs(bank) > 2 ? 2 * Math.Abs(bank) - (bank < 0 ? 1 : 0) : bank < 0 ? bank + 3 : bank + 2) + frame;

        // A frame of rest or flight as it would be level.
        public static int Level(int frame) => frame < JointBase ? frame % Tilted : frame;

        static int BankOf(int frame)
        {
            int code = frame / Tilted;
            return code == 0 ? 0 : code <= 2 ? code - 3 : code <= 4 ? code - 2 : (code & 1) == 1 ? -(code + 1) / 2 : code / 2;
        }

        static Pose Tilt(Pose p, int bank)
        {
            if (bank == 0) return p;
            if (Math.Abs(bank) > 2)
            {
                bool on = Math.Abs(bank) == 3;
                float left = (on ? 0.4f : 0.12f) * Math.Sign(bank), swung = on ? 15 : -7;
                p = Leant(p, left);
                if (bank > 0) (p.Right.Sway, p.Right.Fan, p.Right.Yaw) = (swung, p.Right.Fan + swung * 0.5f, p.Right.Yaw - swung * 0.6f);
                else (p.Left.Sway, p.Left.Fan, p.Left.Yaw) = (swung, p.Left.Fan + swung * 0.5f, p.Left.Yaw - swung * 0.6f);
                return p;
            }
            return Leant(p, bank / 2f);
        }

        static Pose Leant(Pose p, float by)
        {
            // The chin and the shoulders go first. The wing on the side it turns to dips and is drawn in to the chest, the other
            // lifts and comes round over the back, so both go round with the one body.
            p.Right.Lift += 15 * by;
            p.Right.Hand += 12 * by;
            p.Left.Lift -= 15 * by;
            p.Left.Hand -= 12 * by;
            p.Right.Fan += 7 * by;
            p.Left.Fan -= 7 * by;
            p.Right.Yaw += 20 * by;
            p.Left.Yaw -= 20 * by;
            p.Side -= 1.8f * by;
            p.Twist -= 20 * by;
            p.Look -= 1.1f * by;
            p.Chin += 0.8f * Math.Abs(by);
            return p;
        }

        // Where the arm of a wing is in its beat (1 up to -1 down): down quickly, up again more slowly.
        static float Beat(float u)
        {
            u -= (float)Math.Floor(u);
            const float Down = 0.4f;
            return u < Down ? (float)Math.Cos(Math.PI * u / Down) : -(float)Math.Cos(Math.PI * (u - Down) / (1 - Down));
        }

        // On its way: carried by the wings, lifted by every beat of them, the feet trailing.
        static Pose Flies(int frame)
        {
            int level = frame % Tilted % FlyFrames;
            float u = level % BeatFrames / (float)BeatFrames;
            // How much of the start is left in it: all of it as it sets off (its first beat begins at 8 of 12), none by the end.
            float sets = level >= BeatFrames ? 0 : 1 - Smooth((level + BeatFrames - StartsAt) % BeatFrames / (float)(BeatFrames - 1));
            float arm = Beat(u), hand = Beat(u - 0.1f), tips = Beat(u - 0.18f), ends = Beat(u - 0.3f), carried = -Beat(u - 0.14f);
            var wing = Half;
            float wide = 0.82f + 0.3f * sets;
            wing.Lift += 13 * wide * arm - 3;
            wing.Hand += 17 * wide * hand;
            wing.Fan += 15 * wide * tips;
            wing.Yaw += 5 * arm + 8 * sets;
            wing.Sway = 7 * wide * (ends - tips);
            var p = P(wing, lean: 3.4f + 2.6f * sets - 0.5f * carried, rise: 0.6f + 1.5f * carried, drop: 0, twist: -6, r: (-4.2f - 2 * sets - 0.8f * tips, 2.2f, 1.6f + 0.6f * tips), l: (-6 - 2.6f * sets + 0.8f * tips, -2.1f, 1 - 0.6f * tips),
                flow: 3 + 4.6f * sets + 1.1f * ends, hand: (-0.4f - 1.8f * sets, 5, -11.5f + 0.3f * carried), blade: (-0.24f - 0.34f * sets - 0.07f * ends, 0.25f, -0.88f + 0.12f * sets), off: (2.6f - 2 * sets, -3, -11.6f + 0.4f * carried), bow: 0.4f);
            p.Chin = 1.2f * sets;
            return Tilt(p, BankOf(frame));
        }

        // The frame of its beat it sets off on.
        public const int StartsAt = 8;

        // Where its breath carries it (1 highest, -1 lowest): up quickly, held there a moment, and slowly down. It starts from
        // the middle, on its way up.
        static float Borne(float u)
        {
            u += 0.17f;
            bool second = ((int)Math.Floor(u) & 1) == 1;
            u -= (float)Math.Floor(u);
            float h = u < 0.34f ? Smooth(u / 0.34f) : u < 0.5f ? 1 : 1 - Smooth((u - 0.5f) / 0.5f);
            return (second ? 1.45f : 2) * h - 1;
        }

        // At rest: hung in the air, up and down with its breath, every second one shallower; and in that one the left wing is
        // opened, looked over and its feathers smoothed with the free hand.
        static Pose Hangs(int frame)
        {
            int f = frame % Tilted % IdleFrames;
            float u = f / (float)BreathFrames, s = Borne(u), behind = Borne(u + 2 - 0.16f), full = (1 - (float)Math.Cos(u * Round1)) / 2, first = (1 - (float)Math.Cos((u + 0.09f) * Round1)) / 2;
            var wing = Shut;
            // The wings press down as it rises, and are let up as it sinks; the bend goes down them into the long feathers.
            wing.Lift += 5 * full - 3 * s;
            wing.Hand += 7 * full - 3 * behind;
            wing.Fan += 6 * first;
            wing.Sway = 6.5f * (s - behind);
            var p = P(wing, rise: 1.9f * s, drop: 0.6f - 0.4f * full, flow: 0.6f + 0.7f * full, hand: (2.5f, 3.4f, -12.4f + 0.5f * full), off: (3, -1.6f, -12.6f + 0.5f * full));
            // Sinking, the point of the sword comes down after the hand.
            p.BladeF -= 0.15f * (s - behind);
            p.BladeU -= 0.1f * (s - behind);
            if (f >= BreathFrames)
            {
                float v = (f - BreathFrames) / (float)BreathFrames;
                float open = Smooth(v / 0.3f) * (1 - Smooth((v - 0.66f) / 0.34f)), hand = Smooth((v - 0.12f) / 0.24f) * (1 - Smooth((v - 0.62f) / 0.3f));
                p.Left = Mix(p.Left, W(46, 26, -30, -98, -40), open);
                // A stroke along the feathers, which give under it.
                float along = Smooth((v - 0.3f) / 0.36f);
                p.Left.Fan += 9 * hand * (float)Math.Sin(along * Math.PI);
                p.OffF += (4 - p.OffF) * hand;
                p.OffR += (-7 - 3.5f * along - p.OffR) * hand;
                p.OffU += (-5 - 3 * along - p.OffU) * hand;
                p.Bow += 1.3f * open;
                p.Side -= 0.9f * open;
                p.Twist -= 10 * open;
            }
            return Tilt(p, BankOf(frame));
        }

        // A blow felt: the whole of it is pushed back at once with the head down and the near shoulder behind, its wings parted
        // there; the sword and the long feathers swing after it, past where they rest; and the arms are held in a moment
        // before it opens again.
        static readonly float[] StruckBody = { 1, 1, 0.8f, 0.6f, 0.45f, 0.3f, 0.16f, 0.06f, 0 }, StruckTail = { -0.1f, 0.55f, 1, 0.85f, 0.4f, -0.15f, -0.45f, -0.3f, -0.1f },
            StruckArms = { 0.4f, 0.85f, 1, 1, 1, 0.85f, 0.55f, 0.25f, 0.06f }, StruckHead = { 1, 1, 1, 0.9f, 0.8f, 0.62f, 0.4f, 0.2f, 0.05f };

        static Pose Starts(int frame)
        {
            int f = Math.Max(0, Math.Min(FlinchFrames - 1, frame));
            float body = StruckBody[f], tail = StruckTail[f], arms = StruckArms[f], head = StruckHead[f];
            var p = Rest;
            p.Push = -2.6f * body;
            p.Lean -= 2.8f * body;
            p.Side -= 2.2f * body;
            p.Rise -= 1.4f * body;
            p.Twist += 26 * body;
            p.Bow += 3.4f * head;
            p.Tip = -13 * tail;
            p.Right.Lift += 20 * body + 6 * arms;
            p.Right.Yaw += 22 * body + 6 * arms;
            p.Right.Hand += 24 * body;
            p.Right.Fan += 14 * arms;
            p.Right.Sway = -16 * body + 20 * tail;
            p.Left.Lift += 7 * body + 2 * arms;
            p.Left.Hand += 9 * body;
            p.Left.Fan += 5 * arms;
            p.Left.Sway = -9 * body + 13 * tail;
            p.HandF += 1.6f * arms;
            p.HandR -= 1.4f * arms;
            p.HandU += 3.2f * arms;
            p.OffF += 1.5f * arms;
            p.OffR += 1.4f * arms;
            p.OffU += 4.4f * arms;
            p.BladeF += 0.42f * tail;
            p.BladeR += 0.24f * tail;
            p.BladeU += 0.26f * Math.Max(0, tail);
            p.Flow += 2.2f * tail;
            return p;
        }

        // Spent, on the ground: leant on the sword and breathing hard; once in a breath the wings try to rise, and drop.
        static Pose Pants(int frame)
        {
            float u = frame % SpentFrames / (float)SpentFrames, s = Sine(u);
            var p = P(Limp, lean: 5, drop: 5, twist: 0, r: (-4, 3.5f, 0), l: (4, -3, 0), hand: (8, -4, -8), blade: (0.12f, 0, -1), both: 1, flow: 0.4f, bow: 3.5f);
            p.Drop += 0.9f * s;
            p.Bow += 0.8f * Sine(u - 0.08f);
            p.Lean += 0.5f * Sine(u + 0.05f);
            float tries = Smooth((u - 0.42f) / 0.2f) * (1 - Smooth((u - 0.66f) / 0.16f));
            foreach (bool right in new[] { true, false })
            {
                var wing = right ? p.Right : p.Left;
                float by = right ? tries : tries * 0.7f;
                wing.Lift += 3 * s + 12 * by;
                wing.Hand += 18 * by;
                wing.Fan += 12 * by;
                if (right) p.Right = wing;
                else p.Left = wing;
            }
            return p;
        }

        // ---- A wind-up: the wings go first, and the weight the other way before it goes where it is wanted. ----

        static Pose Winds(ApostlePose pose, float t)
        {
            var p = AimOf(pose, t);
            var wings = AimOf(pose, Math.Min(1, t + 0.1f * (float)Math.Sin(Math.PI * Clamp01(t / 0.8f))));
            (p.Right, p.Left) = (wings.Right, wings.Left);
            if (t < 0.3f)
            {
                Pose from = AimOf(pose, 0), to = AimOf(pose, 1);
                float back = 0.17f * (float)Math.Sin(Math.PI * t / 0.3f);
                p.Lean += (from.Lean - to.Lean) * back;
                p.Side += (from.Side - to.Side) * back;
                p.Twist += (from.Twist - to.Twist) * back;
                p.Drop += (from.Drop - to.Drop) * back;
                p.Rise += (from.Rise - to.Rise) * back;
                p.HandF += (from.HandF - to.HandF) * back;
                p.HandR += (from.HandR - to.HandR) * back;
                p.HandU += (from.HandU - to.HandU) * back;
            }
            return p;
        }

        // ---- After a blow: twice the frames through it and half as many again back to rest, in the same time; the wings, the
        // robe and the head come after the body. ----

        static (Pose[] Frames, Stage[] Stages) Fine((Pose[] Frames, Stage[] Stages) blow)
        {
            var frames = new List<Pose>();
            var stages = new List<Stage>();
            int count = blow.Frames.Length;
            for (int f = 0; f < count; f++)
            {
                var stage = blow.Stages[f];
                if (stage == Stage.Through && f > 0)
                {
                    frames.Add(Lerp(blow.Frames[f - 1], blow.Frames[f], 0.5f));
                    frames.Add(blow.Frames[f]);
                    stages.Add(Stage.Settle);
                    stages.Add(Stage.Settle);
                    continue;
                }
                if (stage != Stage.Recover || f == 0)
                {
                    frames.Add(blow.Frames[f]);
                    stages.Add(stage);
                    continue;
                }
                int end = f;
                while (end + 1 < count && blow.Stages[end + 1] == Stage.Recover) end++;
                Pose from = blow.Frames[f - 1], to = blow.Frames[end];
                int many = (end - f + 1) * 3 / 2;
                float each = (end - f + 1) * StageSeconds(Stage.Recover) / many;
                for (int k = 1; k <= many; k++)
                {
                    float u = k / (float)many, late = Smooth((u - 0.16f) / 0.84f);
                    var p = Lerp(from, to, Smooth(u));
                    p.Right = Mix(from.Right, to.Right, late);
                    p.Left = Mix(from.Left, to.Left, late);
                    p.Flow = from.Flow + (to.Flow - from.Flow) * late - 0.9f * (float)Math.Sin(Math.PI * u) * Math.Sign(from.Flow - to.Flow);
                    p.Bow = from.Bow + (to.Bow - from.Bow) * late;
                    frames.Add(p);
                    stages.Add(each < 0.038f ? Stage.Fold : Stage.FoldLong);
                }
                f = end;
            }
            return (frames.ToArray(), stages.ToArray());
        }

        // ---- The frames between two poses that do not follow on. ----

        public const int JointBase = 1000;

        static readonly Dictionary<(ApostlePose, int, ApostlePose, int, int, int), int> JointFrames = new Dictionary<(ApostlePose, int, ApostlePose, int, int, int), int>();
        static readonly List<(ApostlePose From, int At, ApostlePose To, int Then, int Step, int Steps)> JointList = new List<(ApostlePose, int, ApostlePose, int, int, int)>();

        // The number of the frame a step of the way from one pose's frame to another's.
        public static int JointFrame(ApostlePose from, int at, ApostlePose to, int then, int step, int steps)
        {
            var key = (from, at, to, then, step, steps);
            if (JointFrames.TryGetValue(key, out int frame)) return frame;
            JointFrames[key] = frame = JointBase + JointList.Count;
            JointList.Add(key);
            return frame;
        }

        // How many frames the way between takes: the further the wings, the hands and the blade have to go, the more.
        public static int JointsBetween(ApostlePose from, int at, ApostlePose to, int then)
        {
            var (a, b) = (PoseOf(from, at), PoseOf(to, then));
            float far = 0;
            void Far(float x, float y, float step) => far = Math.Max(far, Math.Abs(x - y) / step);
            void Wings(in Wing x, in Wing y)
            {
                Far(x.Lift, y.Lift, 10);
                Far(x.Hand, y.Hand, 14);
                Far(x.Yaw, y.Yaw, 14);
                Far(x.Fan, y.Fan, 22);
                Far(x.Curl, y.Curl, 30);
            }
            Wings(a.Right, b.Right);
            Wings(a.Left, b.Left);
            Far(new V3(a.HandF - b.HandF, a.HandR - b.HandR, a.HandU - b.HandU).Length, 0, 3);
            Far(new V3(a.BladeF - b.BladeF, a.BladeR - b.BladeR, a.BladeU - b.BladeU).Length, 0, 0.28f);
            Far(a.Lean, b.Lean, 2.5f);
            Far(a.Rise, b.Rise, 2.5f);
            Far(a.Drop, b.Drop, 2.5f);
            Far(a.Twist, b.Twist, 24);
            // Setting off and stopping have a way of their own to go (JointPose), and so has getting up.
            if (from == ApostlePose.Broken && at > 2) return 12;
            if (from == ApostlePose.Idle && to == ApostlePose.Walk || from == ApostlePose.Walk && to == ApostlePose.Idle) return 8;
            return far <= 1 ? 0 : Math.Min(to == ApostlePose.Spent || from == ApostlePose.Spent || from == ApostlePose.Broken ? 8 : 7, (int)Math.Ceiling(far) - 1);
        }

        static Pose JointPose(int frame)
        {
            if (frame - JointBase >= JointList.Count) return Rest;
            var (from, at, to, then, step, steps) = JointList[frame - JointBase];
            var (a, b) = (PoseOf(from, at), PoseOf(to, then));
            float u = step / (float)(steps + 1);
            var p = Lerp(a, b, Smooth(u));
            // The wings first, the robe and the head last.
            float first = Smooth(u * 1.2f), late = Smooth((u - 0.2f) / 0.8f);
            p.Right = Mix(a.Right, b.Right, first);
            p.Left = Mix(a.Left, b.Left, first);
            p.Flow = a.Flow + (b.Flow - a.Flow) * late;
            p.Bow = a.Bow + (b.Bow - a.Bow) * late;
            p.Shake = p.Trail = 0;
            float through = (float)Math.Sin(Math.PI * u);
            void Hand(float share)
            {
                share = Smooth(share);
                (p.HandF, p.HandR, p.HandU) = (a.HandF + (b.HandF - a.HandF) * share, a.HandR + (b.HandR - a.HandR) * share, a.HandU + (b.HandU - a.HandU) * share);
            }
            void Blade(float share)
            {
                share = Smooth(share);
                (p.BladeF, p.BladeR, p.BladeU) = (a.BladeF + (b.BladeF - a.BladeF) * share, a.BladeR + (b.BladeR - a.BladeR) * share, a.BladeU + (b.BladeU - a.BladeU) * share);
            }
            if (from == ApostlePose.Idle && to == ApostlePose.Walk)
            {
                // The chin first, then the elbow; the blade follows its hand, its point under the hem, straight down as it passes.
                p.Chin += 1.8f * through;
                Hand(u * 1.7f);
                Blade((u - 0.3f) / 0.7f);
                p.HandU += 1.2f * through;
                p.Lean = a.Lean + (b.Lean - a.Lean) * Smooth(u * 1.3f) + 0.8f * through;
            }
            else if (from == ApostlePose.Walk && to == ApostlePose.Idle)
            {
                // The shoulders run on ahead, the wings come after and open against the air, and the blade swings up last.
                p.Lean += 3 * through;
                p.Push += 0.8f * through;
                p.Flow -= 2.4f * through;
                foreach (bool right in new[] { true, false })
                {
                    var wing = right ? p.Right : p.Left;
                    wing.Lift += 12 * through;
                    wing.Hand += 30 * through;
                    wing.Fan += 34 * through;
                    wing.Yaw -= 16 * through;
                    wing.Sway = 10 * (float)Math.Sin(2 * Math.PI * u);
                    if (right) p.Right = wing;
                    else p.Left = wing;
                }
                Hand((u - 0.1f) / 0.9f);
                Blade((u - 0.4f) / 0.6f);
            }
            else if (from == ApostlePose.Broken && steps > 8)
            {
                // Getting up: the ring is straight again first, then the chin comes up, and only then the shoulders and the wings.
                float ring = Smooth(u * 2.6f), chin = Smooth((u - 0.22f) / 0.34f), up = Smooth((u - 0.42f) / 0.58f), wings = Smooth((u - 0.5f) / 0.5f);
                p = Lerp(a, b, up);
                (p.Tip, p.Sunk) = (a.Tip + (b.Tip - a.Tip) * ring, a.Sunk + (b.Sunk - a.Sunk) * ring);
                p.Halo = Math.Max(p.Halo, 0.9f * (float)Math.Sin(Math.PI * Clamp01(u * 1.6f)));
                p.Bow = a.Bow + (b.Bow - a.Bow) * chin;
                p.Right = Mix(a.Right, b.Right, wings);
                p.Left = Mix(a.Left, b.Left, Smooth((u - 0.56f) / 0.44f));
                p.Shake = p.Trail = 0;
            }
            return p;
        }

        // How far the feathers' stir has come (radians): by time, whatever the frames' own pace, and round once in a loop.
        static float Stirs(ApostlePose pose, int frame)
        {
            if (frame >= JointBase)
            {
                if (frame - JointBase >= JointList.Count) return 0;
                var joint = JointList[frame - JointBase];
                return Stirs(joint.From, joint.At) + 0.2f * joint.Step;
            }
            switch (pose)
            {
                case ApostlePose.Idle: return Round1 * (frame % Tilted) / BreathFrames;
                case ApostlePose.Walk: return Round1 * (frame % Tilted) / BeatFrames;
                case ApostlePose.Spent: return Round1 * frame / SpentFrames;
                case ApostlePose.Roar when frame >= RoarRise: return Round1 * (frame - RoarRise) / RoarLoop;
            }
            var stages = StagesOf(pose);
            if (stages == null) return 0.35f * frame;
            float at = 0;
            for (int f = 0; f < frame && f < stages.Length; f++) at += StageSeconds(stages[f]);
            return 5 * at;
        }
    }
}
