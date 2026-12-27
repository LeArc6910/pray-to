using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Client
{
    // One picture of the vein eater's: a pose and its frame.
    readonly struct VeinLook : IEquatable<VeinLook>
    {
        public readonly VeinPose Pose;
        public readonly int Frame;

        public VeinLook(VeinPose pose, int frame) => (Pose, Frame) = (pose, frame);

        public bool Equals(VeinLook other) => Pose == other.Pose && Frame == other.Frame;
        public override bool Equals(object other) => other is VeinLook look && Equals(look);
        public override int GetHashCode() => (int)Pose * 64 + Frame;
        public override string ToString() => $"{Pose}/{Frame}";
    }

    // How the vein eater moves (Docs/BossMotion.md): a heavy digger that hardly walks. The earth always moves first: it stirs
    // round his feet before he draws back, swells before he breaks out of it and runs in waves over his back as he goes along
    // under it, coming up and going down like something swimming. Between two poses that do not follow on, the numbers of the
    // one run into the other's.
    static partial class VeinEaterArt
    {
        // The frames of a leap until he is out of the picture; after them he comes down.
        public const int LeapGone = 18;
        // The last two frames of a wind-up: drawn as far back as he goes, shaking there.
        const int HoldAt = 10;
        // The plunge: how many frames it draws back in, and the one with the drills in the floor.
        const int PlungeDrawn = 9, PlungeDeep = 11;

        // At rest: two breaths, and between them he bends and scrapes the floor with one drill, feeling for what is in it.
        static VPose Resting(int f)
        {
            float turn = f / 16f * 2 * (float)Math.PI;
            float breath = 0.5f - 0.5f * (float)Math.Cos(2 * turn), late = 0.5f - 0.5f * (float)Math.Cos(2 * turn - 0.9f);
            float feels = f >= 8 ? (float)Math.Sin((f - 8) / 8f * Math.PI) : 0, scrape = f >= 8 ? (float)Math.Sin((f - 8) / 8f * 4 * Math.PI) : 0;
            var p = V(1.4f * late, 0.4f * late, lean: 2.5f * feels, stretch: 0.05f * breath - 0.01f - 0.05f * feels,
                raiseB: 1.4f * late - 2.4f * feels, reachB: 2 * feels + 2.5f * scrape * feels);
            if (feels > 0.5f) (p.MoundHalf, p.MoundHeight, p.Ahead) = (5, 1, true);
            return p;
        }

        // How far a whole turn of his walk takes him (tiles): the foot on the floor stays where it was put.
        public const float Stride = 0.94f;

        // A shuffle on short legs: one foot carries him while the other comes forward, the drills swinging against them and
        // his weight falling from side to side.
        static VPose Striding(int f)
        {
            float Foot(float at, out float lift)
            {
                at -= (float)Math.Floor(at);
                lift = at < 0.5f ? 0 : 2.4f * (float)Math.Sin((at - 0.5f) * 2 * Math.PI);
                return at < 0.5f ? 3.75f - 15 * at : -3.75f + 15 * (at - 0.5f);
            }
            float t = f / 8f, turn = t * 2 * (float)Math.PI, s = (float)Math.Sin(turn), c = (float)Math.Cos(turn);
            float stepA = Foot(t, out float liftA), stepB = Foot(t + 0.5f, out float liftB);
            return V(raise: Math.Max(0, -c), reach: -2.4f * c, raiseB: Math.Max(0, c), reachB: 2.4f * c, lean: 2 + s * (float)Math.Cos(turn),
                stretch: -0.05f * Math.Abs(c), stepA: stepA, stepB: stepB, liftA: liftA, liftB: liftB);
        }

        // Along under the ground: one drill, then the other, tearing at the earth in front, and once in every four strokes his
        // back comes up out of it and goes down again.
        static VPose Digging(int f)
        {
            float turn = f / 16f * 2 * (float)Math.PI, s = (float)Math.Sin(2 * turn), c = (float)Math.Cos(2 * turn);
            float swims = (float)Math.Cos(turn);
            var p = V(5 + 5 * s, 4 + 2 * c, spread: 2, lean: 5 - 3 * (float)Math.Sin(turn), sink: 18.5f + 3.5f * swims, raiseB: 5 - 5 * s, reachB: 4 - 2 * c,
                mound: 21, moundHeight: 9 - 1.5f * swims);
            (p.Wave, p.Trails) = (f / 8f, 1);
            return p;
        }

        // The way in: his weight down and the earth round his feet stirring, then drill after drill, going down as it opens.
        static VPose Delving(float t)
        {
            float dig = (float)Math.Sin(t * Math.PI * 4) * Math.Min(1, 3 * t);
            var p = Keys(t, (0, V(-1, 1, lean: 1, stretch: -0.04f, mound: 11, moundHeight: 1)), (0.2f, V(-2, 2, lean: 3, stretch: -0.12f, mound: 16, moundHeight: 3)),
                (0.45f, V(4, 4, spread: 2, lean: 6, stretch: -0.05f, sink: 4, mound: 19, moundHeight: 6)), (1, Delved));
            p.RaiseA += 4 * dig;
            p.RaiseB -= 4 * dig;
            p.Trails = Math.Max(0, 2 * t - 1);
            return p;
        }

        // Out of breath: the back heaves, and the drills hanging from it follow a little late.
        static VPose Panting(int f)
        {
            float turn = f / 12f * 2 * (float)Math.PI;
            float breath = 0.5f - 0.5f * (float)Math.Cos(turn), late = 0.5f - 0.5f * (float)Math.Cos(turn - 1), later = 0.5f - 0.5f * (float)Math.Cos(turn - 1.6f);
            return V(-3.4f + 2.6f * late, 2, lean: 4 - 3 * breath, stretch: -0.1f + 0.11f * breath, raiseB: -3.4f + 2.6f * later, reachB: 2.6f - late);
        }

        // Biting the ore out: one drill in and the other drawn back, his whole weight going with them.
        static VPose Gnawing(int f)
        {
            float turn = f / 8f * 2 * (float)Math.PI, s = (float)Math.Sin(turn), c = (float)Math.Cos(turn);
            return V(3 + 4 * s, 5 - 3 * c, spread: 1, lean: 5 + 2 * (float)Math.Sin(2 * turn), stretch: -0.08f - 0.04f * (float)Math.Cos(2 * turn), stepA: 1,
                raiseB: 3 - 4 * s, reachB: 5 + 3 * c, mound: 9, moundHeight: 2 + s, ahead: true);
        }

        // Drawn up high and held, then driven down into the floor ahead in two frames; earth heaped where they go in.
        static VPose Plunging(int f)
        {
            var drawn = V(11, 1, spread: 2, lean: -3, stretch: 0.06f, stepA: 1);
            if (f < PlungeDrawn)
            {
                var p = Keys(f / (float)(PlungeDrawn - 2), (0, V(-1, 1, lean: 1, stretch: -0.03f)), (0.3f, V(-2, 2, lean: 3, stretch: -0.09f, mound: 8, moundHeight: 1, ahead: true)), (1, drawn));
                if (f == PlungeDrawn - 1) (p.RaiseA, p.RaiseB, p.Lean) = (p.RaiseA + 1, p.RaiseB - 1, p.Lean + 0.7f);
                return p;
            }
            return f == PlungeDrawn ? V(6, 5, spread: 1, lean: 2, stretch: -0.04f, stepA: 1)
                : f < PlungeDeep ? V(-1, 5, lean: 5, stretch: -0.12f, stepA: 1, mound: 6, moundHeight: 1, ahead: true)
                : V(-6, 4, lean: 7, stretch: -0.18f, stepA: 1, mound: 9, moundHeight: 3, ahead: true);
        }

        // The end of a wind-up: as far back as it goes, and shaking.
        static VPose Held(int f, VPose p)
        {
            if (f < HoldAt) return p;
            float by = f == HoldAt ? 1 : -1;
            (p.RaiseA, p.RaiseB, p.Lean) = (p.RaiseA + 0.6f * by, p.RaiseB - 0.6f * by, p.Lean + 0.5f * by);
            return p;
        }

        // Thrown back; he stabs the floor to hold himself up; it opens under him; one last reach out of it, and he lies in it.
        static VPose Falling(int f)
        {
            var p = Keys(f / 21f,
                (0, V(6, -4, spread: 5, lean: -6, stretch: 0.06f)),
                (0.12f, V(9, -5, spread: 8, lean: -8, stretch: 0.1f)),
                (0.28f, V(-5, 6, lean: 9, stretch: -0.16f, stepA: 1, mound: 8, moundHeight: 2, ahead: true)),
                (0.36f, V(-4, 6, lean: 7, stretch: -0.12f, stepA: 1, mound: 11, moundHeight: 3, ahead: true)),
                (0.46f, V(-5, 6, lean: 8, stretch: -0.15f, stepA: 1, mound: 15, moundHeight: 4)),
                (0.64f, V(3, 4, spread: 3, lean: 6, stretch: -0.05f, sink: 13, mound: 20, moundHeight: 8)),
                (0.8f, V(11, 1, spread: 5, lean: 0, stretch: 0.02f, sink: 21, mound: 22, moundHeight: 9)),
                (1, V(-3, 5, spread: 6, lean: 9, stretch: -0.1f, sink: 22, mound: 24, moundHeight: 7)));
            p.Wave = Math.Min(f, 19) * 0.14f;
            return p;
        }

        // The frame of it in which his drills are in the floor, and the one he begins to go down in.
        public const int FallStabs = 6, FallSinks = 11;

        public static float FallSeconds(int frame) => frame >= 6 && frame <= 9 ? 0.1f : 0.06f;

        // How hot the ore on his back is lit: with his fists over his head, in a leap, and as he breaks out of the ground.
        static float HeatOf(VeinPose pose, int frame)
        {
            const float most = 0.35f;
            switch (pose)
            {
                case VeinPose.Slam: return most * Math.Min(1, frame / 8f);
                case VeinPose.Leap: return most * Math.Min(1, frame / 6f);
                case VeinPose.Pound: return most * Math.Max(0, 1 - frame / 8f);
                case VeinPose.Rise: return most * Math.Max(0, frame < 10 ? 1 : 1 - (frame - 9) / 6f);
                case VeinPose.Emerge: return most * Math.Max(0, frame < 26 ? 1 : 1 - (frame - 25) / 6f);
                case VeinPose.Gnaw: return most * 0.5f;
                default: return 0;
            }
        }

        // A wind-up's frame so far through it: drawn back over the first four fifths of it, then held, shaking.
        public static int WindFrame(VeinPose wind, float through, float now)
        {
            if (wind == VeinPose.Plunge) return through < 0.8f ? Math.Max(0, (int)(through / 0.8f * (PlungeDrawn - 2))) : PlungeDrawn - 2 + ((int)(now * 20) & 1);
            return through < 0.8f ? Math.Max(0, (int)(through / 0.8f * HoldAt)) : HoldAt + ((int)(now * 20) & 1);
        }

        // ---- between two poses ----

        // How far apart two pictures are: how many pixels the part of him that moves the furthest has to go.
        static float Apart(VPose a, VPose b)
        {
            float far = 0;
            void Take(float x, float y, float by = 1) => far = Math.Max(far, Math.Abs(x - y) * by);
            Take(a.RaiseA + a.Sink, b.RaiseA + b.Sink);
            Take(a.RaiseB, b.RaiseB);
            Take(a.ReachA + a.Lean * 0.5f, b.ReachA + b.Lean * 0.5f);
            Take(a.ReachB, b.ReachB);
            Take(a.Spread, b.Spread);
            Take(a.Lean, b.Lean);
            Take(a.Stretch, b.Stretch, BodyHeight);
            Take(a.Sink, b.Sink);
            Take(a.Lift, b.Lift);
            Take(a.MoundHeight, b.MoundHeight);
            return far;
        }

        // Few of the frames of what goes round and round, so that there are not too many pictures between them to keep.
        public static VeinLook Kept(VeinLook look)
        {
            switch (look.Pose)
            {
                case VeinPose.Idle: return new VeinLook(look.Pose, 0);
                case VeinPose.Dig: return new VeinLook(look.Pose, look.Frame / 4 * 4);
                case VeinPose.Pant:
                case VeinPose.Gnaw:
                case VeinPose.Rush:
                case VeinPose.Walk: return new VeinLook(look.Pose, look.Frame / 4 * 4);
                case VeinPose.Roar: return new VeinLook(look.Pose, Math.Min(look.Frame, RoarRise) / 2 * 2);
                case VeinPose.Broken: return new VeinLook(look.Pose, Math.Min(look.Frame, BrokenFall));
                case VeinPose.Flinch: return new VeinLook(VeinPose.Idle, 0);
                case VeinPose.Slam:
                case VeinPose.Rear:
                case VeinPose.Lift:
                case VeinPose.Sink: return new VeinLook(look.Pose, Math.Min(look.Frame, HoldAt) / 2 * 2);
                case VeinPose.Plunge: return new VeinLook(look.Pose, look.Frame >= PlungeDrawn ? look.Frame : Math.Min(look.Frame, PlungeDrawn - 2) / 2 * 2);
                default: return look;
            }
        }

        // How many frames to draw between two pictures: none when they are near enough to follow on.
        public static int JointsBetween(VeinLook from, VeinLook to)
        {
            float far = Apart(PoseOf(from.Pose, from.Frame), PoseOf(to.Pose, to.Frame));
            return far < 3.5f ? 0 : Math.Min(6, Math.Max(1, (int)Math.Ceiling(far / 4) - 1));
        }

        // The numbers of one picture run into another's. The earth goes first when he goes into it, and is the last to
        // settle once he is out; and it swells as he comes up through it.
        static VPose Between(VPose a, VPose b, float u)
        {
            float e = u * u * (3 - 2 * u);
            var p = Lerp(a, b, e);
            if (b.MoundHeight > a.MoundHeight)
            {
                float first = Math.Min(1, 1.8f * u);
                p.MoundHeight = a.MoundHeight + (b.MoundHeight - a.MoundHeight) * first;
                p.MoundHalf = a.MoundHeight < 0.5f ? b.MoundHalf * (0.55f + 0.45f * first) : a.MoundHalf + (b.MoundHalf - a.MoundHalf) * first;
            }
            else if (a.MoundHeight > b.MoundHeight)
            {
                float last = u * u;
                p.MoundHeight = a.MoundHeight + (b.MoundHeight - a.MoundHeight) * last;
                if (b.MoundHeight < 0.5f) p.MoundHalf = a.MoundHalf;
            }
            float through = (float)Math.Sin(u * Math.PI);
            // Down into it with his weight; up out of it stretched.
            if (Math.Abs(b.Sink - a.Sink) > 8) (p.MoundHeight, p.Stretch) = (p.MoundHeight + 2 * through, p.Stretch + (b.Sink > a.Sink ? -0.06f : 0.07f) * through);
            p.Wave = a.Wave + u * 0.5f;
            return p;
        }

        public static PixelImage DrawJoint(BossView view, VeinLook from, VeinLook to, int step, int joints, int phase, bool rage, VeinOre ore) =>
            Render(view, Between(PoseOf(from.Pose, from.Frame), PoseOf(to.Pose, to.Frame), step / (float)(joints + 1)), step * 2, phase, rage, out _, ore);

        // ---- the earth ----

        const float WaveLength = 11;

        // Earth heaped up where he digs: steep, uneven, with waves running back through it, crumbs thrown off their tops and,
        // as he goes along, heaves of it left behind him.
        static void Mound(PixelImage image, int cx, int bottom, float half, float height, float wave, float trails)
        {
            int to = (int)Math.Round(half), from = to + (int)Math.Round(trails * 9);
            float swell = Math.Min(2.2f, height * 0.24f);
            float Wave(int x) => (float)Math.Sin((x / WaveLength + wave) * 2 * Math.PI);
            int High(int x)
            {
                float u = x / Math.Max(1, half), high = Math.Abs(u) >= 1 ? 0 : height * (float)Math.Sqrt(1 - u * u) + swell * Wave(x) * (1 - u * u);
                // What he leaves behind him.
                if (trails > 0 && x < -half * 0.5f) high = Math.Max(high, trails * (2.6f + 2.2f * Wave(x)) * Math.Min(1, (x + from) / 7f));
                return (int)Math.Round(Math.Max(0, high));
            }
            int moved = (int)Math.Round(wave * WaveLength);
            for (int x = -from; x <= to; x++)
            {
                int column = High(x), px = cx + x;
                if (column == 0 && height < 1.5f) continue;
                bool falls = High(x + 1) < column;
                for (int y = 0; y <= column; y++)
                {
                    int py = bottom - y;
                    if (!image.Inside(px, py)) continue;
                    // The lumps in it stay where they are in the ground while he goes on under them.
                    int lump = ((x + moved) * 5 + y * 3) % 11;
                    image[px, py] = y == column ? Outline : y == column - 1 ? falls ? Dirt : DirtLight : lump == 0 || lump == -11 ? RockDark : lump == 4 ? DirtLight : y < column / 3 ? Dirt.Scale(0.8f) : Dirt;
                }
            }
            if (height < 3) return;
            // Crumbs off the top of it, each up and down again by the waves.
            for (int k = 0; k < 3; k++)
            {
                float at = wave + k * 0.37f;
                at -= (float)Math.Floor(at);
                int x = (int)(half * (0.75f - 0.62f * k) - 5 * at), y = bottom - High(x) - 1 - (int)(18 * at * (1 - at));
                if (!image.Inside(cx + x, y) || !image.Inside(cx + x + 1, y)) continue;
                image[cx + x, y] = Outline;
                image[cx + x + 1, y] = k == 1 ? RockLight : DirtLight;
            }
        }

        // One of the heaves the ground is left in where he has gone along under it: up, and slowly down.
        public const int HeaveFrames = 9;

        public static PixelImage Heave(int frame)
        {
            float t = (frame + 1) / (float)(HeaveFrames + 1), high = t < 0.3f ? t / 0.3f : 1 - (t - 0.3f) / 0.7f;
            var image = new PixelImage(23, 9);
            Mound(image, 11, 8, 7 + 3 * t, 0.6f + 5 * high, 0.2f + t * 0.5f, 0);
            return image;
        }
    }
}
