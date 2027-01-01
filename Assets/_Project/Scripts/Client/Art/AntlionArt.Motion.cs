using System;
using System.Linq;

namespace Game.Client
{
    // How the antlion moves between and through its poses (Docs/BossMotion.md): it never leaves its pit, so all it does is
    // told by how deep it lies, and by which end of it: the head comes up out of the sand and goes down in it before the
    // rest. Methods only, and no kept poses: which file's fields are made first is not known.
    static partial class AntlionArt
    {
        // The last frames of a wind-up: at its height, straining.
        const int Strains = 2;
        // Lying in wait: a breath, the four frames of it in which the tips of the jaws close on nothing, and sand flicked off
        // the head.
        const int BreathFrames = 12, PinchFrames = 4, PinchFrom = 4, FlickFrames = 14, IdleFrames = BreathFrames + PinchFrames + FlickFrames;
        // Creeping against the sand running down under it, and so getting nowhere: set off with a foreleg, round and round,
        // and stood again (two ways, by which hind leg is behind).
        public const int WalkSets = 4, WalkCycle = 12, HaltFrames = 6, WalkFrames = WalkSets + WalkCycle + 2 * HaltFrames;
        public const float HaltSeconds = 0.06f;
        // Turning where it lies: the head, the four treads the legs of the outer side go round in, and come to rest; to its
        // left, and then to its right.
        public const int TurnTreads = 4, TurnSettles = 6, TurnWay = 1 + TurnTreads + TurnSettles, TurnFrames = 2 * TurnWay;
        public const float SettleSeconds = 0.05f;
        // A blow felt: on its left, and then on its right.
        public const int FlinchFrames = 11;
        static readonly float[] FlinchTimes = { 0.03f, 0.035f, 0.045f, 0.06f, 0.13f, 0.055f, 0.055f, 0.06f, 0.06f, 0.06f, 0.06f };
        // From when on it is drawn in as far as it goes, and how long all of it takes.
        public const float FlinchHeld = 0.11f, FlinchSeconds = 0.65f;
        // Its finisher broken: down, lying there, and up again.
        public const int BrokenFall = 14, BrokenHold = 8, BrokenRise = 14;
        public const float BrokenSeconds = 0.05f, RiseSeconds = 0.84f;
        // Its end: caught on its forelegs, the chest down, rolled over, and the sand closing over it until
        // nothing of it shows.
        public const int DieFrames = 38, DieBraces = 5, DieDrops = 10, DieRolls = 18, DieSinks = 27, DieGone = DieFrames - 1;

        // Whether this frame of its waiting is one of flicking sand off its head.
        public static bool Flicks(int wait) => wait >= BreathFrames + PinchFrames;

        // The frame of a blow felt so many seconds ago.
        public static int FlinchAt(float since)
        {
            for (int f = 0; f < FlinchFrames; f++) if ((since -= FlinchTimes[f]) < 0) return f;
            return FlinchFrames - 1;
        }

        public static bool WindsUp(AntlionPose pose) => pose is AntlionPose.Gape or AntlionPose.Scoop or AntlionPose.Dig or AntlionPose.Plow or AntlionPose.Sink or AntlionPose.Rear or AntlionPose.Spread or AntlionPose.Submerge or AntlionPose.Haul;

        // The poses that go round and round, and so may be come into anywhere.
        public static bool GoesRound(AntlionPose pose) => pose is AntlionPose.Idle or AntlionPose.Walk or AntlionPose.Burrow or AntlionPose.Shuffle or AntlionPose.Flinch;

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
            const float flick = 0.16f, breath = (1 - flick) / 3;
            if (round >= breath && round < breath + flick) return BreathFrames + PinchFrames + Math.Min(FlickFrames - 1, (int)((round - breath) / flick * FlickFrames));
            if (round > breath) round -= flick;
            int f = (int)(round / breath * BreathFrames), at = f % BreathFrames - PinchFrom;
            // Not with every breath: the jaws are still most of the time.
            return at >= 0 && at < PinchFrames && f / BreathFrames != 1 ? BreathFrames + at : f % BreathFrames;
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

        // What its own motions move beside (AntlionArt.Shell.cs), put on a pose.
        static Pose With(this Pose p, params float[] more)
        {
            p.More = null;
            foreach (float v in more) if (v != 0) p.More = more;
            return p;
        }

        static Pose Set(this Pose p, params (int At, float Value)[] more)
        {
            var all = p.More == null ? new float[Extras] : (float[])p.More.Clone();
            foreach (var (at, value) in more) all[at] = value;
            p.More = all;
            return p;
        }

        // One leg: its foot ahead, out and up, and how far it is folded under.
        static Pose Step(this Pose p, int side, int pair, float ahead = 0, float outward = 0, float up = 0, float fold = 0)
        {
            int first = (side * 3 + pair) * 4;
            return p.Set((first, ahead), (first + 1, outward), (first + 2, up), (first + 3, fold));
        }

        static Pose Steps(this Pose p, int pair, float ahead = 0, float outward = 0, float up = 0, float fold = 0) =>
            p.Step(SideA, pair, ahead, outward, up, fold).Step(SideB, pair, ahead, outward, up, fold);

        static float[] Values(Pose p) => new[] { p.HeadAhead, p.HeadUp, p.Open, p.AbdAhead, p.AbdUp, p.Swell, p.StepA, p.StepB, p.Lift, p.Stretch, p.Sink, p.Shake, p.Sand, p.Tip, p.Heap }.Concat(p.More ?? new float[Extras]).ToArray();

        static Pose Posed(float[] v) => P(v[0], v[1], v[2], v[3], v[4], v[5], v[6], v[7], v[8], v[9], v[10], v[11], v[12], v[13], v[14]).With(v.Skip(15).ToArray());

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

        // How it lies in wait: as it rests between its blows, the abdomen lower, the claws on the edge of the hollow and the
        // hind knees bent under the weight. Nothing of it but its breath and the tips of its jaws goes.
        static Pose Lies => Lying(0);

        // b: how far in its breath is (0 to 1). Its weight on its hind legs as the abdomen comes down.
        static Pose Lying(float b) => P(1, 0, 18, abdUp: -1.5f + 0.9f * b, swell: 0.07f * b, sink: IdleSink, tip: 4)
            .Steps(Fore, outward: 1).Steps(Hind, fold: 0.3f - 0.3f * b).Set((Grips, 3));

        static Pose Waiting(int f)
        {
            if (f < BreathFrames + PinchFrames)
            {
                int at = f < BreathFrames ? f : f - BreathFrames + PinchFrom;
                var p = Lying(0.5f - 0.5f * (float)Math.Cos(at / (float)BreathFrames * 2 * Math.PI));
                if (f >= BreathFrames) p.Open = (f - BreathFrames) switch { 0 => 9, 1 => 1, 2 => 4, _ => 13 };
                return p;
            }
            // The head dipped and jerked up to throw off the sand that has run down on it. The forelegs take the ground
            // again first, and the abdomen comes down after them ring by ring.
            return Through((f - BreathFrames - PinchFrames + 1) / (float)FlickFrames, new[]
            {
                (0, Lies),
                (0.28f, P(3, -2, 6, abdUp: 0.5f, sink: 11.5f, tip: -0.5f).Steps(Fore, fold: 0.25f).Set((TailUp, 2), (Grips, 3))),
                (0.45f, P(-1, 4, 26, abdUp: 0.5f, sink: 10.5f, tip: 7.5f, sand: 0.45f).Steps(Fore, outward: 1, up: 3).Steps(Hind, fold: 0.2f).Set((TailUp, 3), (Grips, 3))),
                (0.6f, P(0.5f, 2, 23, sink: 11, tip: 6, sand: 0.1f).Steps(Fore, ahead: 1, outward: 2).Steps(Hind, fold: 0.1f).Set((TailUp, 3), (Grips, 3))),
                (0.8f, P(1, 0.5f, 19, abdUp: -1.2f, sink: 11, tip: 4.5f).Steps(Fore, outward: 1.5f).Steps(Hind, fold: 0.1f).Set((TailUp, 2), (Grips, 3))),
                (1, Lies),
            });
        }

        // ---- Creeping where it lies. ----

        // A leg so far through its step: back along the sand with the weight on it, then up and ahead again.
        static Pose Strides(this Pose p, int side, int pair, float at, float stride, float lift, float ahead = 0, float outward = 1)
        {
            at -= (float)Math.Floor(at);
            if (at < 0.5f) return p.Step(side, pair, ahead + stride - 4 * stride * at, outward);
            float u = (at - 0.5f) * 2;
            return p.Step(side, pair, ahead - stride + 2 * stride * u * u * (3 - 2 * u), outward + 1.5f * (float)Math.Sin(u * Math.PI), lift * (float)Math.Sin(u * Math.PI), 0.25f * (float)Math.Sin(u * Math.PI));
        }

        // A foreleg goes with the hind leg of the other side, and the middle ones carry it between. The head stretched out low
        // ahead; it sinks as a foreleg takes the ground, and the abdomen is driven up after it as a hind leg pushes.
        static Pose Creeping(float at)
        {
            float beat = 2 * at - (float)Math.Floor(2 * at);
            float lands = (float)Math.Pow(Math.Max(0, Math.Cos(beat * 2 * Math.PI)), 1.5), pushes = 0.5f - 0.5f * (float)Math.Cos(Math.Max(0, Math.Min(1, (beat - 0.1f) / 0.9f)) * 2 * Math.PI);
            return P(8 + 0.8f * pushes, -4.5f - 2 * lands, 8 + 5 * lands, abdAhead: -2 + 4.5f * pushes, abdUp: 1 + pushes, stretch: 0, sink: 7, tip: -1, sand: 0.12f)
                .Strides(SideA, Fore, at, 6, 5, 3, 2).Strides(SideB, Hind, at, 5, 4, -3, 2)
                .Strides(SideB, Fore, at + 0.5f, 6, 5, 3, 2).Strides(SideA, Hind, at + 0.5f, 5, 4, -3, 2)
                .Strides(SideA, Mid, at + 0.3f, 3.5f, 3).Strides(SideB, Mid, at + 0.8f, 3.5f, 3).Set((Grips, 3));
        }

        static Pose Walking(int f)
        {
            if (f < WalkSets)
                // The left foreleg first, then the head down after it; the rest of it follows.
                return f switch
                {
                    0 => P(1, 0, 14, abdUp: -1.5f, sink: 10.5f, tip: 4).Step(SideA, Fore, 2, 2, 5).Step(SideB, Fore, 0, 1).Steps(Hind, fold: 0.4f).Set((Grips, 3)),
                    1 => P(3, -1.5f, 12, abdAhead: -1, abdUp: -1, sink: 9.5f, tip: 2.5f).Step(SideA, Fore, 7, 2, 3).Step(SideB, Fore, -1, 1).Steps(Hind, fold: 0.3f).Set((Grips, 3)),
                    2 => P(5.5f, -4, 11, abdAhead: -2, sink: 8.5f, tip: 0.5f).Step(SideA, Fore, 9, 2).Step(SideB, Fore, -2, 1).Steps(Hind, -2, 1).Set((Grips, 3)),
                    _ => Lerp(P(7, -5.5f, 12, abdAhead: -2, abdUp: 0.5f, sink: 7.5f, tip: -0.5f).Step(SideA, Fore, 9, 2).Step(SideB, Fore, -2, 2).Steps(Hind, -3, 2).Set((Grips, 3)), Creeping(0), 0.6f),
                };
            if (f < WalkSets + WalkCycle) return Creeping((f - WalkSets) / (float)WalkCycle);
            // Stood again: the forelegs hold and the head comes back; the hind leg left behind takes one step more, in
            // under the body, and the weight goes down on it.
            int way = (f - WalkSets - WalkCycle) / HaltFrames, behind = way == 0 ? SideA : SideB, other = 1 - behind;
            return ((f - WalkSets - WalkCycle) % HaltFrames) switch
            {
                0 => P(7, -5, 12, abdAhead: -2, abdUp: 0.5f, sink: 8, tip: 0).Steps(Fore, 5, 2).Step(behind, Hind, -7, 2).Step(other, Hind, -1, 1).Set((Grips, 3)),
                1 => P(6, -3, 14, abdAhead: -1, abdUp: 1, sink: 9, tip: 1).Steps(Fore, 4, 2).Step(behind, Hind, -5, 3, 4, 0.2f).Step(other, Hind, 0, 1).Set((Grips, 3), (TailUp, 1)),
                2 => P(4.5f, -2, 15, abdUp: 1, sink: 9.5f, tip: 2).Steps(Fore, 3, 1.5f).Step(behind, Hind, 1, 2, 4, 0.5f).Step(other, Hind, 0, 0, 0, 0.1f).Set((Grips, 3), (TailUp, 2)),
                3 => P(3, -1, 16, abdAhead: 1, sink: 10, tip: 3).Steps(Fore, 1.5f, 1).Step(behind, Hind, 3, 0, 0, 0.3f).Step(other, Hind, 0, 0, 0, 0.2f).Set((Grips, 3), (TailUp, 1)),
                4 => P(2, -0.5f, 17, abdAhead: 0.5f, abdUp: -2.2f, sink: 11, tip: 3.5f).Steps(Fore, 0.5f, 1).Step(behind, Hind, 2, 0, 0, 0.5f).Step(other, Hind, 0, 0, 0, 0.5f).Set((Grips, 3)),
                _ => P(1.3f, 0, 18, abdUp: -2, sink: 11, tip: 4).Steps(Fore, outward: 1).Step(behind, Hind, 1, 0, 0, 0.4f).Step(other, Hind, 0, 0, 0, 0.4f).Set((Grips, 3)),
            };
        }

        // ---- Turning where it lies. ----

        // The head goes first and the jaws spread, low before the forelegs. The legs of the inner side stay where they are,
        // for it to go round on; those of the outer side are carried round in an arc one after another, the foreleg first. The
        // tail is left behind, and swings in after.
        static Pose Turning(int f)
        {
            int inner = f < TurnWay ? SideA : SideB, outer = 1 - inner, step = f % TurnWay;
            float to = inner == SideA ? -1 : 1;
            Pose Body(float head, float tail, float open, float up, float tip = 2.5f) => P(2.5f, up, open, abdAhead: 0.5f, abdUp: -0.5f, sink: 10, tip: tip)
                .Steps(Hind, fold: 0.15f).Step(inner, Fore, -1, 1, 0, 0.35f).Step(inner, Mid, 0, 0, 0, 0.25f).Set((HeadAside, to * head), (TailAside, to * tail), (Grips, 3));
            switch (step)
            {
                case 0: return Body(5.5f, 0, 32, -3).Step(outer, Fore, 0, 2, 3, 0.1f);
                case 1: return Body(6, 3.5f, 36, -4).Step(outer, Fore, 4, 5, 4).Step(outer, Mid, -2, 2).Step(outer, Hind, -2, 2);
                case 2: return Body(6, 4.5f, 36, -4.5f).Step(outer, Fore, 8, 3).Step(outer, Mid, 2, 5, 3).Step(outer, Hind, -4, 3);
                case 3: return Body(5.5f, 5, 36, -4.5f).Step(outer, Fore, 4, 3).Step(outer, Mid, 5, 3).Step(outer, Hind, 0, 5, 3);
                case 4: return Body(5.5f, 4.5f, 36, -4).Step(outer, Fore, 0, 3).Step(outer, Mid, 1, 3).Step(outer, Hind, 4, 3);
                // Come round: the head is there already; the foreleg of the outer side is set down, and once more.
                case 5: return Body(1.5f, 4.5f, 32, -3).Step(outer, Fore, 4, 5, 5).Step(outer, Hind, 2, 2);
                case 6: return Body(-0.5f, 3, 29, -3).Step(outer, Fore, 5, 3).Step(outer, Hind, 1, 1);
                case 7: return Body(-0.5f, 0.5f, 26, -2, 3).Step(outer, Fore, 3, 3, 4, 0.1f);
                case 8: return Body(0, -1.5f, 23, -1.5f, 3).Step(outer, Fore, 2, 1.5f);
                case 9: return Body(0, -0.8f, 21, -1, 3.5f).Step(outer, Fore, 1, 1).Step(inner, Fore, 0, 1, 0, 0.15f).Step(inner, Mid, 0, 0, 0, 0.1f);
                default: return Lerp(Body(0, 0, 19, -0.5f, 4).Step(outer, Fore, 0.5f, 1), Lies, 0.6f);
            }
        }

        // ---- Struck. ----

        // The head flung back and the jaws shut on the instant; drawn in low under its own back, the foreleg on the side it
        // was hit folded up, the abdomen hunched up after it, it stands it on its hind legs. Out of it slowly: the foreleg
        // down first, then the head, the jaws last.
        static Pose Struck(int f)
        {
            int hit = f < FlinchFrames ? SideA : SideB, other = 1 - hit;
            float away = hit == SideA ? 1 : -1;
            Pose Hunch(float ahead, float up, float open, float abd, float hump, float sink, float tip, float fold, float brace, float aside) =>
                P(ahead, up, open, abdAhead: abd, abdUp: hump, swell: -0.02f * abd, sink: sink, tip: tip)
                    .Step(hit, Fore, 2 * fold, 1 + 2 * fold, 2 * fold, fold).Step(other, Fore, -brace, 1 + 2 * brace).Steps(Mid, 0, brace)
                    .Steps(Hind, -2.5f * brace, 2 * brace).Set((HeadAside, away * aside), (TailAside, -0.3f * away * aside), (Grips, 3));
            return (f % FlinchFrames) switch
            {
                0 => Hunch(-4, 3, 2, -1, -1, 10.5f, 7, 0.4f, 0.5f, 1.5f),
                1 => Hunch(-8, 3.5f, -10, -1, -1, 10.5f, 7.5f, 0.9f, 1.2f, 3),
                2 => Hunch(-9, -1, -12, 1.5f, 0.5f, 11.5f, 3, 1, 1.8f, 3),
                3 => Hunch(-9.5f, -5, -12, 4, 2.5f, 12, 0, 1, 2, 2.5f),
                4 => Hunch(-9, -5.5f, -11, 4.5f, 3, 12, -0.5f, 1, 2, 2.5f),
                5 => Hunch(-8.5f, -5, -10, 4, 2.5f, 12, 0, 0.55f, 1.8f, 2),
                6 => Hunch(-7.5f, -4, -9, 3, 1.5f, 12, 1, 0, 1.4f, 1.5f).Step(hit, Fore, 3, 2),
                7 => Hunch(-5, -2.5f, -8, 2, 0.5f, 11.5f, 2, 0, 1, 1).Step(hit, Fore, 2, 1.5f),
                8 => Hunch(-2, -1, -5, 1, -0.5f, 11.5f, 3, 0, 0.6f, 0.5f),
                9 => Hunch(0, 0, 3, 0.5f, -1.2f, 11, 3.5f, 0, 0.3f, 0),
                _ => Lerp(Hunch(1, 0, 12, 0, -1.5f, 11, 4, 0, 0, 0), Lies, 0.5f),
            };
        }

        // ---- Its finisher broken. ----

        // No strength in it: the head on the sand, one jaw hanging open to it, the forelegs fallen out to the sides and the
        // middle ones slid from under it, the abdomen as low as it goes.
        static Pose Slumped(float breath) => P(6, -9, 16 + breath, abdAhead: 1, abdUp: -2, swell: 0.02f + 0.045f * breath, stretch: -0.14f, tip: -1.5f)
            .Steps(Fore, -2, 9).Steps(Mid, -1, 6).Steps(Hind, -3, 3).Set((HangA, 15 + 0.6f * breath), (HangB, 3));

        static Pose Breaking(int f)
        {
            if (f < BrokenFall)
                return Through(f / (float)(BrokenFall - 1), new[]
                {
                    (0, P(-3, 8, 40, abdAhead: -2, lift: 3, stretch: 0.08f, tip: 8, sand: 0.8f).Steps(Fore, 2, 2, 3).Steps(Hind, -2)),
                    (0.2f, P(-1, 6, 46, lift: 4, stretch: 0.05f, tip: 8, sand: 0.3f).Steps(Fore, 3, 1)),
                    // The forelegs give first, and the middle ones slide out.
                    (0.4f, P(3, 1, 36, abdUp: 3, tip: 5).Steps(Fore, 1, 5, 0, 0.6f).Steps(Mid, 0, 3)),
                    // The head falls; the abdomen is still up.
                    (0.6f, P(6, -8, 30, abdAhead: 1, abdUp: 4, tip: -2, sand: 0.5f).Steps(Fore, -1, 8, 0, 0.3f).Steps(Mid, 0, 5).Steps(Hind, -1, 1).Set((TailUp, 3), (HangA, 6))),
                    (0.72f, P(6, -8.5f, 22, abdAhead: 1, abdUp: 2.5f, stretch: -0.05f, tip: -2).Steps(Fore, -2, 9).Steps(Mid, -1, 6).Steps(Hind, -2, 2).Set((TailUp, 3), (HangA, 13), (HangB, 2))),
                    (0.9f, P(6, -9, 15, abdAhead: 1, abdUp: -3, stretch: -0.18f, tip: -1.5f, sand: 0.4f).Steps(Fore, -2, 9.5f).Steps(Mid, -1, 7).Steps(Hind, -3, 4).Set((HangA, 16), (HangB, 3))),
                    (1, Slumped(0)),
                });
            if (f < BrokenFall + BrokenHold) return Slumped((float)Math.Sin((f - BrokenFall) / (double)BrokenHold * 2 * Math.PI));
            // Up again: the ends of its legs drawn in first, then the forelegs push the head up off the sand, the jaws shut
            // and low (nothing like what it winds up with); then it settles back down in its hollow.
            return Through((f - BrokenFall - BrokenHold + 1) / (float)BrokenRise, new[]
            {
                (0, Slumped(0)),
                (0.22f, P(6, -9, 12, abdAhead: 1, abdUp: -2, stretch: -0.14f, tip: -1.5f).Steps(Fore, 1, 2, 0, 0.5f).Steps(Mid, 0, 1, 0, 0.4f).Steps(Hind, 1, 0, 0, 0.4f).Set((HangA, 14), (HangB, 3))),
                (0.4f, P(5, -8, 6, abdAhead: 1.5f, abdUp: -1, stretch: -0.09f, tip: -1.5f).Steps(Fore, 5, 2).Steps(Mid, 1, 1).Steps(Hind, 1, 0, 0, 0.3f).Set((HangA, 10), (HangB, 2))),
                (0.62f, P(2, -1, -6, abdUp: -1.5f, stretch: 0, tip: 5).Steps(Fore, 4, 1).Steps(Hind, 1, 0, 0, 0.4f).Set((HangA, 3))),
                (0.78f, P(0, -0.5f, -8, abdUp: -1, sink: 6, tip: 4, sand: 0.3f).Steps(Fore, 2, 1).Steps(Hind, 0, 0, 0, 0.3f).Set((Grips, 3))),
                (1, Lies),
            });
        }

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

        // Thrown up with the jaws wide, it catches itself high on its forelegs; one of them gives, the chest goes down on the
        // sand and the jaws fall open, the abdomen dragged after. It rolls over with its legs drawn in, and is still. Then the
        // sand it lived in takes it as it lies, tail first and ring after ring, the jaws last.
        static Pose Dying(int f)
        {
            float At(int frame) => frame / (float)(DieFrames - 1);
            static Pose Curled(Pose p, float fold, float rises) => p.Steps(Fore, 1, -1, 0, fold).Steps(Mid, 0, -1, 0, fold).Steps(Hind, -1, -1, 0, fold)
                .Step(SideB, Fore, 1, 0, 6 * rises, fold).Step(SideB, Mid, 0, 0, 7 * rises, fold).Step(SideB, Hind, -1, 0, 6 * rises, fold);
            var still = Curled(P(3, -2, 30, abdUp: -1, stretch: -0.03f, sink: 8, tip: 2), 0.85f, 1).Set((Roll, -32), (HangA, 5), (HangB, 4), (Grips, 3));
            return Through(f / (float)(DieFrames - 1), new[]
            {
                (0, Lies),
                (At(3), P(-3, 9, 52, abdAhead: -2, stretch: 0.08f, lift: 2, sink: 3, tip: 13, sand: 0.8f).Steps(Fore, 3, 3, 5).Set((Grips, 3))),
                (At(DieBraces), P(0, 8, 34, abdAhead: -1, abdUp: -1, stretch: 0.06f, sink: 4, tip: 13, sand: 0.3f).Steps(Fore, 4, 4).Steps(Hind, 0, 1, 0, 0.5f).Set((Grips, 3))),
                (At(DieBraces + 3), P(0.5f, 8, 30, abdAhead: -1, abdUp: -1, stretch: 0.05f, sink: 4.5f, tip: 12).Steps(Fore, 4, 4).Steps(Hind, 0, 1, 0, 0.5f).Set((Grips, 3))),
                // The right foreleg gives under it, and the chest goes down.
                (At(DieDrops), P(4, -4, 26, abdUp: 3, stretch: -0.06f, sink: 8, tip: 0, sand: 0.5f).Step(SideA, Fore, 2, 5, 0, 0.3f).Step(SideB, Fore, -1, 2, 0, 0.9f).Steps(Hind, -2, 2).Set((TailUp, 4), (Roll, -7), (Grips, 3))),
                (At(DieDrops + 2), P(5, -6, 46, abdUp: 2.5f, stretch: -0.07f, sink: 8.5f, tip: -1).Step(SideA, Fore, 0, 6, 0, 0.5f).Step(SideB, Fore, -1, 0, 0, 1).Steps(Hind, -3, 3).Set((TailUp, 4), (Roll, -9), (HangA, 6), (HangB, 5), (Grips, 3))),
                (At(DieDrops + 5), P(5, -6, 42, abdAhead: 2, abdUp: -2, stretch: -0.08f, sink: 9, tip: 0, sand: 0.2f).Step(SideA, Fore, 0, 4, 0, 0.6f).Step(SideB, Fore, -1, 0, 0, 1).Steps(Mid, 0, 1, 0, 0.4f).Steps(Hind, -2, 3, 0, 0.2f).Set((Roll, -12), (HangA, 7), (HangB, 5), (Grips, 3))),
                (At(DieRolls), still),
                (At(DieSinks), still),
                (At(DieSinks + 4), Curled(P(2, -3, 26, abdUp: -3, sink: 21, tip: 3), 0.9f, 1).Set((Roll, -32), (TailUp, -3), (HangA, 4), (HangB, 4), (Grips, 2))),
                (At(DieSinks + 8), Curled(P(1, 0, 18, abdUp: -3, sink: 31, tip: 10), 0.9f, 0.5f).Set((Roll, -28), (TailUp, -2), (HangA, 3), (HangB, 3))),
                (1, Curled(P(1, 2, 6, sink: 44, tip: 18), 0.9f, 0).Set((Roll, -22))),
            });
        }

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

        // How far what its own motions move beside may go between two pictures.
        static float Apart(int extra) => extra < HeadAside ? extra % 4 == 3 ? 0.5f : 5 : extra switch { Roll => 12, HangA or HangB => 6, Grips => 2, _ => 4 };

        // How many frames it takes from one to another: few enough apart that the eye goes with it.
        public static int JointsBetween(int from, int fromFrame, int to, int toFrame)
        {
            float[] a = Values(PoseOf((AntlionPose)from, fromFrame)), b = Values(PoseOf((AntlionPose)to, toFrame));
            float most = 0;
            for (int i = 0; i < a.Length; i++)
            {
                float step = i switch { 2 => 14, 5 => 0.08f, 8 => 2, 9 => 0.06f, 10 => 4.5f, 11 or 12 => 9, 13 => 5, 14 => 0.4f, _ when i >= 15 => Apart(i - 15), _ => 3 };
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
