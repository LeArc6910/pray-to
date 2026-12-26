using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Client
{
    // What a shifted druid's body does (Docs/PlayerMotion.md 2 "변신한 몸"): the wolf is quick and low and shakes itself,
    // the bear rears up and comes down with its whole weight, the treant is slow and lets its crown follow late, the dragon
    // leads with its neck and answers with its wings. Every blow is over within a tenth of a second of its use and is held;
    // each motion begins and ends in the body's own way of standing.
    static partial class DruidFormArt
    {
        public enum Move
        {
            Rest,
            Walk,
            Blow1,
            Blow2,
            Blow3,
            Hurt,
            Roll,
            // Out of the husk of leaves, and curled up again before a person stands there.
            Open,
            Close,
            // The skills used in the form: claw, pack_howl, pack_hunt; maul, thick_hide.
            Claw,
            Howl,
            Hunt,
            Maul,
            Hide,
        }

        enum Pace
        {
            Even,
            // Slow to start, quick at the end: a blow.
            In,
            // Quick at once and settling: an answer to one.
            Out,
            Both,
        }

        sealed class Motion
        {
            // The pictures, each once, and which one every step of it shows until its end.
            public readonly List<float[]> Poses = new List<float[]>();
            public readonly List<int> Frames = new List<int>();
            public readonly List<float> Ends = new List<float>();
            public bool Loops;
            // When the blow lands; below nought without one.
            public float Blow = -1;
            public float Seconds => Ends[Ends.Count - 1];

            // On to a pose over some time in so many frames, by a pace.
            public Motion To(float seconds, int frames, float[] pose, Pace pace = Pace.Both, bool blow = false)
            {
                float from = Ends.Count == 0 ? 0 : Seconds;
                var last = Frames.Count == 0 ? pose : Poses[Frames[Frames.Count - 1]];
                for (int i = 1; i <= frames; i++)
                {
                    float t = i / (float)frames;
                    float share = pace == Pace.In ? t * t : pace == Pace.Out ? 1 - (1 - t) * (1 - t) : pace == Pace.Both ? t * t * (3 - 2 * t) : t;
                    Frames.Add(Known(Between(last, pose, share)));
                    Ends.Add(from + seconds * t);
                }
                if (blow) Blow = Seconds;
                return this;
            }

            int Known(float[] pose)
            {
                for (int f = 0; f < Poses.Count; f++)
                {
                    float most = 0;
                    for (int i = 0; i < Joints; i++) most = MathF.Max(most, MathF.Abs(Poses[f][i] - pose[i]));
                    if (most < 0.05f) return f;
                }
                Poses.Add(pose);
                return Poses.Count - 1;
            }

            public int At(float elapsed)
            {
                if (Loops) elapsed %= Seconds;
                for (int i = 0; i < Ends.Count; i++) if (elapsed < Ends[i]) return Frames[i];
                return Frames[Frames.Count - 1];
            }
        }

        static readonly Dictionary<int, Motion> Motions = new Dictionary<int, Motion>();

        static Motion Of(int form, Move move)
        {
            int key = form * 32 + (int)move;
            if (!Motions.TryGetValue(key, out var motion))
            {
                motion = form == DruidForms.Wolf ? Wolf(move) : form == DruidForms.Bear ? Bear(move) : form == DruidForms.Treant ? Treant(move) : Dragon(move);
                Motions[key] = motion;
            }
            return motion;
        }

        public static float SecondsOf(int form, Move move) => Of(form, move).Seconds;
        public static int FramesOf(int form, Move move) => Of(form, move).Poses.Count;
        public static int FrameAt(int form, Move move, float elapsed) => Of(form, move).At(elapsed);
        public static float BlowOf(int form, Move move) => Of(form, move).Blow;

        // The motion a skill is in its form; Rest when it has none.
        public static Move MoveOf(int form, string skill) => (form, skill) switch
        {
            (DruidForms.Wolf, "claw") => Move.Claw,
            (DruidForms.Wolf, "pack_howl") => Move.Howl,
            (DruidForms.Wolf, "pack_hunt") => Move.Hunt,
            (DruidForms.Bear, "maul") => Move.Maul,
            (DruidForms.Bear, "thick_hide") => Move.Hide,
            _ => Move.Rest,
        };

        // How many steps a motion takes to go over into the walk.
        public const int SettleSteps = 3;

        // A motion's frame; with a walk's frame its paws are that one's (settled 0) or all of it that far over into it.
        public static PixelImage Picture(int form, Look look, Move move, int frame, int walk = -1, int settled = 0)
        {
            var pose = Of(form, move).Poses[frame];
            if (walk >= 0)
            {
                var step = Of(form, Move.Walk).Poses[walk];
                if (settled > 0) pose = Between(pose, step, settled / (float)(SettleSteps + 1));
                else
                {
                    pose = (float[])pose.Clone();
                    for (int paw = form == DruidForms.Treant ? NearHind : NearFore; paw <= FarHind; paw += 2)
                    {
                        // Forepaws up in a rake or a rear stay up.
                        if (paw < NearHind && pose[paw + 1] > 2) continue;
                        pose[paw] = step[paw];
                        pose[paw + 1] = step[paw + 1];
                    }
                }
            }
            return form == DruidForms.Treant ? Wood(look, pose) : Beast(form, look, pose);
        }

        static float[] Start(string pose) => Pose(new float[Joints], pose);

        // Steps for four legs: each paw's place in the stride by its phase, forward along the ground and back up through the air.
        static Motion Stride(float[] stand, float seconds, int frames, float reach, float high, float near, float far, float nearHind, float farHind, Func<float, string> body)
        {
            var motion = new Motion { Loops = true };
            for (int i = 0; i < frames; i++)
            {
                float phase = i / (float)frames;
                var pose = Pose(stand, body(phase));
                foreach (var (paw, at) in new[] { (NearFore, near), (FarFore, far), (NearHind, nearHind), (FarHind, farHind) })
                {
                    float t = (phase + at) % 1;
                    // On the ground it goes back as the body goes on; in the air it swings forward.
                    if (t < 0.5f) pose[paw] = stand[paw] + reach * (1 - 4 * t);
                    else
                    {
                        float s = (t - 0.5f) * 2;
                        pose[paw] = stand[paw] - reach * MathF.Cos(s * MathF.PI);
                        pose[paw + 1] = stand[paw + 1] + high * MathF.Sin(s * MathF.PI);
                    }
                }
                motion.To(seconds / frames, 1, pose);
            }
            return motion;
        }

        static string N(float number) => number.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        static float Wave(float phase, float times = 1) => MathF.Sin(phase * times * 2 * MathF.PI);

        // ---- The wolf ----
        static readonly float[] WolfStand = Start("hip -5.5 6.4, chest 3 6.8, head 3 3.6, nf 1.8 0, ff 4 0, nh -6.8 0, fh -4.4 0, tail -10.5 8.4");
        static readonly float[] WolfLow = Pose(WolfStand, "hip -6 4.4, chest 2 3.6, head 4 2, nf 3.4 0, ff 5.4 0, tail -11 5.4");
        // Rolled up small: nose to paws, the tail round.
        static readonly float[] WolfCurl = Pose(WolfStand, "hip -3.4 3.4, chest 1.6 3.6, head 2.6 0.8, nod -1, shut 1, nf 2.6 0, ff 3.6 0, nh -3.4 0, fh -1.6 0, tail -6 2.4, puff 1");

        static Motion Wolf(Move move)
        {
            var stand = WolfStand;
            var low = WolfLow;
            switch (move)
            {
                case Move.Walk:
                    // A trot: the two paws across from each other together, the back rising twice a stride.
                    return Stride(stand, 0.44f, 8, 3.2f, 2.4f, 0, 0.5f, 0.5f, 0, f =>
                        $"lift {N(0.5f + 0.5f * Wave(f + 0.06f, 2))}, chest 3.2 {N(5.7f + 0.4f * Wave(f, 2))}, head 3.4 {N(3.2f + 0.4f * Wave(f + 0.2f, 2))}, tail {N(-10.8f)} {N(7.6f + 0.8f * Wave(f + 0.4f, 2))}, sway {N(0.5f * Wave(f))}");
                case Move.Blow1:
                case Move.Blow2:
                {
                    // One rake after another: the far paw, then the near one.
                    string paw = move == Move.Blow1 ? "ff" : "nf", other = move == Move.Blow1 ? "nf" : "ff";
                    string way = move == Move.Blow1 ? "-1" : "1", back = move == Move.Blow1 ? "0.8" : "-0.8";
                    var up = Pose(low, $"go -0.6, hip -5.6 4.6, chest 1.8 8.6, head 2.8 3.4, {paw} 7.4 10.6, claw 1, sway {back}");
                    var raked = Pose(low, $"go 2.4, chest 3.4 4.2, head 3.8 2, {paw} 10.4 2.6, {other} 2.4 0, nh -8.4 0, fh -6.6 0, claw 1, jaw 1, sway {way}, tail -11.5 7");
                    return new Motion().To(0.03f, 1, up).To(0.05f, 2, raked, Pace.In, true).To(0.09f, 1, Pose(raked, $"go 2.8, {paw} 9 0.8")).To(0.13f, 3, stand);
                }
                case Move.Blow3:
                {
                    // The leap and the bite.
                    var up = Pose(low, "go -1, hip -6.4 4, chest 1.4 4.6, head 2.4 2.8");
                    var leap = Pose(stand, "go 5, lift 2.6, hip -6.2 5.6, chest 3.4 5.4, head 4.4 1.8, jaw 1, nf 9 2.4, ff 10.4 3.4, nh -11 0.4, fh -10 1.6, claw 1, tail -12.5 6.4, puff 1");
                    var bite = Pose(low, "go 5.4, hip -5.6 6, chest 3 3.8, head 4 1, nod -1, nf 5 0, ff 7 0, nh -7 0, fh -5 0, sway 1.4, tail -10 9.4, puff 1");
                    return new Motion().To(0.03f, 1, up).To(0.06f, 2, leap, Pace.Out, true).To(0.06f, 1, Pose(leap, "go 5.8, lift 1.4, head 4.6 0.6")).To(0.05f, 2, bite, Pace.In)
                        .To(0.05f, 1, Pose(bite, "sway -1.4")).To(0.05f, 1, Pose(bite, "sway 1")).To(0.17f, 4, stand);
                }
                case Move.Hurt:
                    return new Motion().To(0.04f, 1, Pose(low, "go -2, hip -5 4, chest 2.4 4.4, head 2 3.6, shut 1, tail -8 2.4, sway -1, puff 1, nf 4 0, ff 6 0"))
                        .To(0.08f, 1, Pose(low, "go -2.4, head 2 2.4, shut 1, tail -8 2, sway -0.6, nf 4.4 0, ff 6.4 0")).To(0.13f, 3, stand);
                case Move.Roll:
                    // A long low bound.
                    return new Motion().To(0.05f, 2, Pose(low, "go 1, hip -5 5, nh -4 0, fh -2 0"), Pace.Out)
                        .To(0.05f, 2, Pose(stand, "lift 3, chest 3.6 5.6, head 4 2.8, nf 9 1.6, ff 10.4 2.6, nh -10.6 0.6, fh -9.6 1.6, tail -13 6.4"), Pace.Out)
                        .To(0.08f, 2, Pose(stand, "lift 3.4, hip -4.4 5.8, head 3.8 2.4, nf 0.6 1.6, ff 2 1, nh -0.6 1, fh 0.8 1.8, tail -10 8.8"))
                        .To(0.06f, 2, Pose(low, "nf 4.4 0, ff 6.4 0, nh -3.6 0, fh -1.6 0, hip -5 5.6"), Pace.In).To(0.06f, 2, stand);
                case Move.Open:
                {
                    // Uncurled with a spring, the coat shaken out from the head to the tail, and the head up.
                    var burst = Pose(stand, "lift 1.6, hip -5.8 6, chest 3.6 6.4, head 3.6 3.6, jaw 1, nf 5.4 1, ff 7.4 1.6, nh -9 0, fh -7.4 0.4, tail -11 11, puff 2");
                    var landed = Pose(low, "nf 4.4 0, ff 6.4 0, puff 2, tail -10.4 9, jaw 1");
                    float[] Shaken(float way) => Pose(stand, $"chest 2.6 5, head 3.2 2.6, shut 1, puff 2, sway {N(way)}, tail -10 {N(7 + way)}, nf 3 0, ff 5 0");
                    return new Motion().To(0.02f, 1, WolfCurl).To(0.07f, 2, burst, Pace.Out).To(0.06f, 2, landed, Pace.In).To(0.06f, 1, landed)
                        .To(0.05f, 1, Shaken(1.8f)).To(0.05f, 1, Shaken(-1.8f)).To(0.05f, 1, Shaken(1.6f)).To(0.05f, 1, Shaken(-1.2f)).To(0.05f, 1, Shaken(0.6f))
                        .To(0.09f, 2, Pose(stand, "chest 3 6.4, head 2.6 4.6, tail -10 10, puff 1"), Pace.Out).To(0.14f, 1, Pose(stand, "chest 3 6.4, head 2.6 4.6, tail -10 10")).To(0.14f, 3, stand);
                }
                case Move.Close: return new Motion().To(0.05f, 2, Pose(WolfCurl, "hip -4.4 4, chest 2 4.2, head 2.8 2.2, puff 0"), Pace.Out).To(0.07f, 2, WolfCurl, Pace.In);
                case Move.Claw:
                {
                    // Three rakes: the near paw across, the far one back over it, and up on the hind legs with both.
                    var first = Pose(low, "go 2.6, chest 3.2 4.6, head 3.6 2.2, nf 9 2, ff 3 0, nh -8.6 0, fh -6.6 0, claw 1, jaw 1, sway -1.6, tail -11.5 8, puff 1");
                    var cross = Pose(low, "go 2.6, hip -5.6 5, chest 2.8 6.2, head 3.2 3, nf 3 0, ff 6.4 8, claw 1, sway 1.2, puff 1");
                    var second = Pose(low, "go 4.4, chest 3.4 4.4, head 3.8 2, nf 2.6 0, ff 9.4 1.8, nh -9 0, fh -7 0, claw 1, jaw 1, sway 1.6, tail -11.5 6, puff 1");
                    var rear = Pose(stand, "go 4, hip -4.6 5, chest 0.4 10.4, head 2.2 3.8, nf 7.4 12, ff 8.6 14.6, nh -6.4 0, fh -3.6 0, claw 1, jaw 1, tail -9.6 3, puff 2");
                    var both = Pose(low, "go 6.4, hip -5.6 6.4, chest 3 4, head 3.6 1.6, nf 8.4 1.8, ff 10.2 2, nh -7.6 0, fh -5.4 0, claw 1, jaw 1, tail -10 11, puff 2");
                    return new Motion().To(0.01f, 1, Pose(low, "chest 2.4 6.4, nf 6 7.6, claw 1, sway 1")).To(0.05f, 2, first, Pace.In, true).To(0.05f, 1, Pose(first, "nf 8 0.8"))
                        .To(0.03f, 1, cross).To(0.05f, 2, second, Pace.In).To(0.05f, 1, Pose(second, "ff 8.4 0.8")).To(0.05f, 2, rear, Pace.Out).To(0.04f, 2, both, Pace.In)
                        .To(0.13f, 1, Pose(both, "chest 3 3.6, nf 8 0, ff 9.8 0")).To(0.21f, 5, stand);
                }
                case Move.Howl:
                {
                    // Sat back, the breath drawn down low, and the muzzle thrown up; the note held with the throat trembling.
                    var sat = "hip -5 3.4, chest 1.6 7.4, nf 2.6 0, ff 4.6 0, nh -4.6 0, fh -2.4 0, tail -10.5 2.4";
                    var drawn = Pose(stand, "hip -5.4 4.4, chest 2.6 5, head 4 1, nod -1, shut 1, nf 3 0, ff 5 0, tail -10.6 5");
                    var howl = Pose(stand, sat + ", head 2.8 5.4, nod 1, shut 1, puff 1.6");
                    var held = Pose(howl, "head 3.2 5.8, chest 1.8 7.8");
                    return new Motion().To(0.04f, 1, drawn).To(0.07f, 2, howl, Pace.Out, true).To(0.14f, 1, held).To(0.1f, 1, Pose(held, "head 2.8 5.6, puff 1")).To(0.12f, 1, held)
                        .To(0.1f, 1, Pose(held, "head 2.8 5.6, puff 1")).To(0.14f, 1, held).To(0.12f, 2, Pose(stand, sat + ", head 3 4.2"), Pace.Both).To(0.12f, 1, Pose(stand, sat + ", head 3 4.2")).To(0.2f, 4, stand);
                }
                case Move.Hunt:
                {
                    // A bark over each shoulder where the pack comes from, then down with the nose at the quarry and off.
                    var bark = Pose(stand, "hip -5.6 5, chest 2.6 6.8, head 2.6 4.4, jaw 1, sway -1.6, tail -10 10.4, puff 1.4");
                    var again = Pose(bark, "sway 1.6, chest 2.8 7");
                    var stalk = Pose(low, "hip -6.4 5.2, chest 1.6 3.2, head 4.6 1.6, nf 4 0, ff 6.4 0, tail -12 6, puff 1.4");
                    var spring = Pose(stand, "go 3.4, lift 1.6, chest 3.6 5.6, head 4.2 2.6, jaw 1, nf 7.6 1.4, ff 9.4 2.4, nh -10 0, fh -8.6 0.8, tail -12.4 7, puff 1.4");
                    return new Motion().To(0.06f, 2, bark, Pace.Out, true).To(0.08f, 1, Pose(bark, "chest 2.6 6.4")).To(0.05f, 1, Pose(stand, "jaw 0, puff 1")).To(0.05f, 1, again, Pace.Out).To(0.1f, 1, Pose(again, "chest 2.8 6.6"))
                        .To(0.1f, 2, stalk).To(0.18f, 1, Pose(stalk, "sway 0.4")).To(0.05f, 2, spring, Pace.Out).To(0.06f, 1, Pose(low, "go 3.6, nf 5 0, ff 7 0, jaw 1"), Pace.In).To(0.18f, 4, stand);
                }
                default:
                    // Breathing, an ear to the wind now and then: the head turned aside a moment.
                    return Resting(stand, "chest 3 6.2, head 3 3.8, tail -10.7 8", "chest 3 6, head 2.8 4, sway 0.8, tail -10.2 9", 0.5f);
            }
        }

        // Standing: in and out with the breath, and every third time something of its own; a blink between.
        static Motion Resting(float[] stand, string breath, string own, float seconds)
        {
            var full = Pose(stand, breath);
            return new Motion { Loops = true }.To(seconds, 1, stand).To(0.12f, 1, Pose(stand, breath), Pace.Even).To(seconds, 1, full).To(0.12f, 1, stand)
                .To(seconds, 1, stand).To(0.1f, 1, Pose(stand, "shut 1")).To(0.12f, 1, full).To(seconds, 1, full).To(0.12f, 2, Pose(stand, own)).To(seconds * 1.6f, 1, Pose(stand, own)).To(0.12f, 2, stand);
        }

        // ---- The bear ----
        static readonly float[] BearStand = Start("hip -5.4 8.4, chest 2.4 8.6, head 4.4 3.4, nf 1.8 0, ff 5 0, nh -7.4 0, fh -3.8 0");
        static readonly float[] BearCurl = Pose(BearStand, "hip -3.4 5.4, chest 2 5.4, head 3.2 0.6, nod -1, shut 1, nf 3.6 0, ff 5.4 0, nh -5 0, fh -2 0, puff 1");
        // Up on the hind legs, the forepaws over the head.
        static readonly float[] BearTall = Pose(BearStand, "hip -3.4 8.4, chest 0.4 15.4, head 2.6 5, nf 8.4 16.4, ff 9 20, nh -5 0, fh -1.4 0, claw 1, jaw 1, puff 1");
        static readonly float[] BearDown = Pose(BearStand, "go 3, hip -5 10, chest 3.4 6, head 4.6 1.6, nf 8 0, ff 10 0, nh -7 0, fh -4 0, jaw 1, puff 1.6");

        static Motion Bear(Move move)
        {
            var stand = BearStand;
            switch (move)
            {
                case Move.Walk:
                    // An amble: the two legs of a side nearly together, the shoulders rolling over them, the head swinging low.
                    return Stride(stand, 0.64f, 8, 3, 2, 0, 0.5f, 0.22f, 0.72f, f =>
                        $"lift {N(0.4f + 0.4f * Wave(f, 2))}, hip -5.4 {N(8.2f + 0.5f * Wave(f + 0.25f, 2))}, chest 2.6 {N(8.4f + 0.6f * Wave(f, 2))}, head 4.6 {N(2.6f + 0.5f * Wave(f + 0.35f, 2))}, sway {N(1.1f * Wave(f))}");
                case Move.Blow1:
                case Move.Blow2:
                {
                    // A cuff with one paw, the weight going over with it; then the other.
                    string paw = move == Move.Blow1 ? "nf" : "ff", way = move == Move.Blow1 ? "-1.8" : "1.8", back = move == Move.Blow1 ? "1.4" : "-1.4";
                    var up = Pose(stand, $"go -0.6, hip -5.4 7.6, chest 1.8 10, head 4 3.4, {paw} 8.6 13.4, claw 1, sway {back}");
                    var hit = Pose(stand, $"go 2.6, hip -5 8.4, chest 3.4 7.4, head 4.4 2.4, {paw} 9.8 3.4, claw 1, jaw 1, sway {way}, nh -8.4 0, puff 1");
                    return new Motion().To(0.03f, 1, up).To(0.06f, 2, hit, Pace.In, true).To(0.11f, 1, Pose(hit, $"go 3, {paw} 9 1.8, chest 3.4 7")).To(0.18f, 4, stand);
                }
                case Move.Blow3:
                    // Half up and both paws down.
                    return new Motion().To(0.03f, 1, Pose(BearTall, "chest 0.8 13.4, hip -3.8 8")).To(0.06f, 2, BearDown, Pace.In, true).To(0.13f, 1, Pose(BearDown, "hip -5 9.2, chest 3.4 5.4")).To(0.22f, 5, stand);
                case Move.Hurt:
                    return new Motion().To(0.05f, 1, Pose(stand, "go -1.6, hip -5.6 7.6, chest 2 8.4, head 3.4 3, shut 1, jaw 1, sway -1.4, puff 1"))
                        .To(0.08f, 1, Pose(stand, "go -1.8, hip -5.6 7.4, chest 2 8, head 3.4 2, shut 1, sway -1")).To(0.12f, 3, stand);
                case Move.Roll:
                    // Its whole bulk thrown forward, down on the forepaws and the hind ones after.
                    return new Motion().To(0.06f, 2, Pose(stand, "hip -4.6 7, chest 2 7, head 4 1.6, nod -1, nh -5 0, fh -2 0"), Pace.Out)
                        .To(0.08f, 2, Pose(stand, "lift 2, hip -5.4 8, chest 3.4 8.4, head 4.8 1.8, nf 9 1, ff 10.6 2.4, nh -9.4 0.4, fh -7 1.4"), Pace.Out)
                        .To(0.08f, 2, Pose(stand, "lift 1, hip -4.4 9.6, chest 2.8 6.6, head 4.4 0.8, nod -1, nf 5.4 -1, ff 7.4 -1, nh -3 1, fh -0.6 2"), Pace.In).To(0.08f, 2, stand);
                case Move.Open:
                {
                    // Up out of the husk to its full height, down on the forepaws so the ground jumps, and the roar.
                    var up = Pose(BearTall, "jaw 0, nf 7 11, ff 8.4 13");
                    var roar = Pose(BearDown, "go 1.6, hip -5.4 7.6, chest 2.8 9.4, head 4.8 4, nf 5 0, ff 7.6 0, jaw 1, puff 2");
                    return new Motion().To(0.02f, 1, BearCurl).To(0.1f, 3, up, Pace.Out).To(0.09f, 1, BearTall).To(0.06f, 2, BearDown, Pace.In, true).To(0.07f, 1, Pose(BearDown, "hip -5 9.2, chest 3.4 5.2"))
                        .To(0.07f, 2, roar, Pace.Out).To(0.09f, 1, Pose(roar, "head 5.2 4.4")).To(0.07f, 1, Pose(roar, "head 4.8 3.8, sway 0.8")).To(0.09f, 1, Pose(roar, "head 5.2 4.4, sway -0.8")).To(0.24f, 5, stand);
                }
                case Move.Close: return new Motion().To(0.05f, 2, Pose(BearCurl, "hip -4.6 7, chest 2.2 6.8, head 3.8 1.6, puff 0"), Pace.Out).To(0.08f, 2, BearCurl, Pace.In);
                case Move.Maul:
                {
                    // Already over its head as it is used: both paws and all of it down into the earth, and held there.
                    var pressed = Pose(BearDown, "go 4, hip -4.4 11, chest 3.4 5.4, head 4 0.8, nod -1, jaw 0, nf 7.6 0, ff 9.8 0, puff 2");
                    return new Motion().To(0.02f, 1, BearTall).To(0.05f, 2, pressed, Pace.In, true).To(0.06f, 1, Pose(pressed, "hip -4.6 9.6, chest 3.4 4.8")).To(0.16f, 1, Pose(pressed, "hip -4.8 9, chest 3.4 5"))
                        .To(0.08f, 2, Pose(BearDown, "go 2.6, hip -5 8.4, chest 3 7.4, head 4.8 3, nf 5.4 0, ff 8 0"), Pace.Out).To(0.12f, 1, Pose(BearDown, "go 2.6, hip -5 8.4, chest 3 7.6, head 5 3.2, nf 5.4 0, ff 8 0")).To(0.22f, 5, stand);
                }
                case Move.Hide:
                {
                    // Down into itself while the leaves close on it, then up and wide with the hide on end, and one shake.
                    var tight = Pose(stand, "hip -4.4 6.4, chest 2 6.2, head 3.4 1, nod -1, shut 1, nf 3 0, ff 5.4 0, nh -6 0, fh -3 0");
                    var broad = Pose(stand, "hip -5 8.8, chest 1.6 11.4, head 3.8 4.4, nf 3.4 0, ff 6.2 0, nh -7 0, fh -3 0, jaw 1, puff 2");
                    return new Motion().To(0.07f, 2, tight, Pace.Out).To(0.12f, 1, Pose(tight, "chest 2 5.8, puff 0.6")).To(0.12f, 1, Pose(tight, "chest 2 5.6, puff 1.2")).To(0.09f, 2, broad, Pace.Out).To(0.14f, 1, Pose(broad, "chest 1.6 11.8"))
                        .To(0.06f, 1, Pose(broad, "sway 1.6, jaw 0, shut 1")).To(0.06f, 1, Pose(broad, "sway -1.6, jaw 0, shut 1")).To(0.06f, 1, Pose(broad, "sway 1, jaw 0, shut 1")).To(0.24f, 5, stand);
                }
                default: return Resting(stand, "chest 2.4 9.2, hip -5.4 8.6, head 4.4 3.2", "head 4.6 1.4, sway 0.9", 0.62f);
            }
        }

        // ---- The treant ----
        static readonly float[] TreantStand = Start("nf 9 11, ff 8.6 12");
        static readonly float[] TreantRaised = Pose(TreantStand, "nf 9.4 19.4, ff 8.6 20.4, chest 0 1, head 0 0.8, jaw 1, puff 2");

        static Motion Treant(Move move)
        {
            var stand = TreantStand;
            switch (move)
            {
                case Move.Walk:
                {
                    // Root by root, the trunk going over the one that stands and the crown coming after.
                    var walk = new Motion { Loops = true };
                    const int steps = 8;
                    for (int i = 0; i < steps; i++)
                    {
                        float f = i / (float)steps, near = MathF.Max(0, Wave(f)), far = MathF.Max(0, -Wave(f));
                        walk.To(0.1f, 1, Pose(stand, $"nh {N(1.4f * near)} {N(2 * near)}, fh {N(1.4f * far)} {N(2 * far)}, sway {N(1.4f * Wave(f + 0.5f))}, head {N(-1.2f * Wave(f + 0.36f))} 0, nf {N(9 + Wave(f))} {N(10.6f + 1.4f * Wave(f + 0.4f))}, ff {N(8.6f - Wave(f))} {N(11.4f - 1.4f * Wave(f + 0.4f))}"));
                    }
                    return walk;
                }
                case Move.Blow1:
                case Move.Blow2:
                {
                    string hand = move == Move.Blow1 ? "nf" : "ff", way = move == Move.Blow1 ? "1.8" : "-1.8", back = move == Move.Blow1 ? "-1" : "1";
                    var hit = Pose(stand, $"go 1, sway {way}, {hand} 11 3, head {back} 0, jaw 1");
                    return new Motion().To(0.03f, 1, Pose(stand, $"sway {back}, {hand} 6 20")).To(0.07f, 2, hit, Pace.In, true).To(0.12f, 1, Pose(hit, $"head {way} 0, {hand} 10.4 2.4")).To(0.22f, 4, stand);
                }
                case Move.Blow3:
                {
                    var hit = Pose(stand, "go 1.6, chest 0 -2, nf 9.4 1.6, ff 8.4 2, head 0 -1.4, jaw 1");
                    return new Motion().To(0.03f, 1, Pose(TreantRaised, "nf 5 21, ff 4 22")).To(0.07f, 2, hit, Pace.In, true).To(0.14f, 1, Pose(hit, "head 0 0.4, puff 1")).To(0.24f, 5, stand);
                }
                case Move.Hurt:
                    return new Motion().To(0.05f, 1, Pose(stand, "go -1, sway -1.6, head -1.4 0, shut 1, puff 1")).To(0.08f, 1, Pose(stand, "go -1, sway -1, head 1.4 0, shut 1, puff 1")).To(0.12f, 3, stand);
                case Move.Roll:
                    return new Motion().To(0.08f, 2, Pose(stand, "lift -5, sway 1, nf 8 4, ff 7 5"), Pace.In).To(0.12f, 2, Pose(stand, "lift -8, nf 7 3, ff 6 4, head 0 -1")).To(0.1f, 3, stand, Pace.Out);
                case Move.Open:
                {
                    // Out of the ground with its eyes shut, the boughs lifted one after the other, the crown out, the eyes open;
                    // stood swaying under it while the great tree stands, and let down with it.
                    var under = Pose(stand, "lift -19, nf 3 16, ff 3 17, shut 1");
                    var grown = Pose(stand, "nf 6 5, ff 5.4 6, shut 1, head 0 -1.4");
                    var one = Pose(grown, "nf 9.4 18, sway -1.2, head 0.6 -0.6");
                    var swayed = "nf 9.4 19.4, ff 8.6 20.4";
                    return new Motion().To(0.02f, 1, under).To(0.22f, 6, grown, Pace.Out).To(0.03f, 1, Pose(grown, "head 0 0.4")).To(0.09f, 3, one, Pace.Both).To(0.09f, 3, TreantRaised, Pace.Out, true)
                        .To(0.2f, 1, Pose(TreantRaised, "puff 1")).To(0.24f, 2, Pose(TreantRaised, "sway 1, head -0.8 0.6, puff 0, jaw 0, " + swayed)).To(0.18f, 1, Pose(TreantRaised, "sway 1, head 0.4 0.6, puff 0, jaw 0"))
                        .To(0.3f, 2, Pose(TreantRaised, "sway -1, head 0.8 0.6, puff 0, jaw 0")).To(0.18f, 1, Pose(TreantRaised, "sway -1, head -0.4 0.6, puff 0, jaw 0")).To(0.3f, 2, Pose(TreantRaised, "puff 0, jaw 0"))
                        .To(0.14f, 2, Pose(stand, "nf 9.4 4, ff 8.6 5, chest 0 -1, head 0 -1, puff 2"), Pace.In).To(0.16f, 1, Pose(stand, "nf 9.4 4.6, ff 8.6 5.6, chest 0 -1, head 0 0.6, puff 1")).To(0.3f, 5, stand);
                }
                case Move.Close: return new Motion().To(0.06f, 2, Pose(stand, "nf 6 16, ff 5 17, shut 1, lift -4"), Pace.Out).To(0.1f, 2, Pose(stand, "lift -17, nf 3 15, ff 3 16, shut 1"), Pace.In);
                default: return Resting(stand, "nf 9.2 11.8, ff 8.8 12.8, head 0.6 0.4", "sway 0.8, head -0.8 0, nf 9 12.4", 0.7f);
            }
        }

        // ---- The dragon ----
        static readonly float[] DragonStand = Start("hip -4 5.6, chest 2.4 7.8, head 6 7.4, nf 2 0, ff 4.6 0, nh -4 0, fh -1.4 0, tail -14.5 5.4, wing 104, spread 0.55");
        // Shut up in its own wings.
        static readonly float[] DragonShut = Pose(DragonStand, "hip -2.4 5.4, chest 2 6, head 3.4 1.6, nod -1, shut 1, nf 3.4 0, ff 5 0, nh -4 0, fh -1.4 0, tail -9 1.6, wing 222, spread 0.5");
        static readonly float[] DragonWide = Pose(DragonStand, "hip -3.4 7.4, chest 2.6 10.6, head 3 9, wing 84, spread 1, tail -14 9.4");

        static Motion Dragon(Move move)
        {
            var stand = DragonStand;
            switch (move)
            {
                case Move.Walk:
                    // Heavy on its feet, the neck reaching out and drawn in, the wings half open for balance.
                    return Stride(stand, 0.56f, 8, 3, 2.2f, 0, 0.5f, 0.5f, 0, f =>
                        $"lift {N(0.4f + 0.4f * Wave(f, 2))}, chest 3 {N(9.2f + 0.5f * Wave(f, 2))}, head {N(6 + 0.7f * Wave(f + 0.2f, 2))} {N(7.4f + 0.4f * Wave(f + 0.4f, 2))}, tail -14 {N(6.4f + 1.4f * Wave(f))}, wing {N(106 + 6 * Wave(f, 2))}, sway {N(0.7f * Wave(f))}");
                case Move.Blow1:
                case Move.Blow2:
                {
                    // The neck drawn back and let go: a breath of fire to one side, then the other.
                    string way = move == Move.Blow1 ? "-1.6" : "1.6", back = move == Move.Blow1 ? "1" : "-1";
                    var breath = Pose(stand, $"go 1.6, hip -3 7, chest 4 8.4, head 8 3.6, jaw 1, sway {way}, wing 116, spread 0.8, tail -14 9.6, nh -6 0");
                    return new Motion().To(0.03f, 1, Pose(stand, $"go -1, chest 2 9.8, head 3 8.6, wing 92, spread 0.4, sway {back}")).To(0.07f, 2, breath, Pace.In, true).To(0.13f, 1, Pose(breath, "head 8.4 3.2, wing 122")).To(0.18f, 4, stand);
                }
                case Move.Blow3:
                {
                    var beat = Pose(stand, "go 3, hip -3 7.6, chest 4.2 8, head 8.4 3, jaw 1, wing 178, spread 1, tail -14 11, nh -6.6 0, fh -3.6 0");
                    return new Motion().To(0.03f, 1, Pose(DragonWide, "go -1, wing 70")).To(0.07f, 3, beat, Pace.In, true).To(0.16f, 1, Pose(beat, "head 8.8 2.8, wing 170")).To(0.24f, 5, stand);
                }
                case Move.Hurt:
                    return new Motion().To(0.05f, 1, Pose(stand, "go -1.6, chest 2.4 8.4, head 4 7, shut 1, sway -1.4, wing 140, spread 0.35, tail -12 3")).To(0.08f, 1, Pose(stand, "go -1.8, chest 2.4 8.2, head 4 6, shut 1, sway -0.8, wing 84, spread 0.4, tail -12 3")).To(0.12f, 3, stand);
                case Move.Roll:
                    return new Motion().To(0.05f, 2, Pose(stand, "chest 3 7.6, head 6 5, wing 76, spread 1"), Pace.Out).To(0.09f, 3, Pose(stand, "lift 4, chest 4 8, head 8 4.4, wing 176, spread 1, nf 2 2, ff 4 2, nh -7 1, fh -5 1, tail -15 8"), Pace.In)
                        .To(0.08f, 2, Pose(stand, "lift 3, head 7 5, wing 120, spread 0.9, nf 5 1, ff 7 1")).To(0.08f, 2, stand, Pace.In);
                case Move.Open:
                {
                    // Shut in its wings, thrown open; the neck drawn all the way back and the roar; held over the field; and one
                    // beat of the wings that puts it on its own feet.
                    var back = Pose(DragonWide, "hip -3.8 7, chest 1.6 11.4, head 1.2 9.6, nod 1, wing 72");
                    var roar = Pose(DragonWide, "go 2.6, hip -3 7.6, chest 4 8.8, head 8 4.6, jaw 1, wing 92, tail -14 11, nf 4 0, ff 7 0, nh -6.6 0, fh -3.6 0");
                    var held = Pose(DragonWide, "head 5.4 8.6, wing 88");
                    var beat = Pose(stand, "lift 3, chest 3.4 9, head 6 7.4, wing 180, spread 1, nf 3 -1, ff 5.6 0, nh -6 0, fh -3 0, tail -14 4");
                    return new Motion().To(0.02f, 1, DragonShut).To(0.1f, 1, Pose(DragonShut, "chest 2 6.4")).To(0.03f, 1, Pose(DragonShut, "chest 2 5.6")).To(0.12f, 4, DragonWide, Pace.Out).To(0.09f, 1, Pose(DragonWide, "wing 90")).To(0.12f, 3, back)
                        .To(0.03f, 1, back).To(0.07f, 2, roar, Pace.In, true).To(0.1f, 1, Pose(roar, "head 8.4 4.8")).To(0.08f, 1, Pose(roar, "sway 0.8, wing 97")).To(0.1f, 1, Pose(roar, "head 8.4 4.8, sway -0.8")).To(0.08f, 1, Pose(roar, "sway 0.4, wing 97")).To(0.14f, 1, roar)
                        .To(0.22f, 4, held).To(0.3f, 1, Pose(held, "chest 2.6 11, wing 84")).To(0.16f, 1, held).To(0.16f, 2, Pose(held, "wing 66, chest 2.8 9")).To(0.1f, 3, beat, Pace.In).To(0.14f, 2, Pose(stand, "chest 3 8.6, wing 122, spread 0.8"), Pace.In).To(0.24f, 4, stand);
                }
                case Move.Close: return new Motion().To(0.07f, 3, Pose(DragonShut, "wing 170, spread 0.8"), Pace.Out).To(0.07f, 2, DragonShut, Pace.In);
                default: return Resting(stand, "chest 3 10, head 5.4 8, wing 101, spread 0.6", "head 5.8 7, wing 98, spread 0.7, sway 0.8, tail -14 8.4", 0.6f);
            }
        }
    }
}
