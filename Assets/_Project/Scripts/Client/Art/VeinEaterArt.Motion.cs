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

        // At rest, his weight even on both feet: two slow breaths, each drawn in for longer than it is let out. The chest swells
        // and the head comes up after it; going out, the jaw sinks first and the chest after it, and at the bottom he lets his
        // weight down on his hips for a moment. In the one he scrapes the floor with a drill, in the other he chews what he
        // found there.
        public const int RestFrames = 32;

        static VPose Resting(int f)
        {
            float at = f / (float)RestFrames * 2 % 1;
            bool second = f >= RestFrames / 2;
            // Up over the first half, held, out by five sixths; the chest, and what hangs from it, a little behind.
            float Air(float u, float from, float full, float ebbs, float empty) => u < full ? Eased((u - from) / (full - from)) : 1 - Eased((u - ebbs) / (empty - ebbs));
            float chest = Air(at, 0.02f, 0.5f, 0.62f, 0.84f), head = Air(at, 0.14f, 0.58f, 0.58f, 0.78f), drills = Air(at, 0.1f, 0.6f, 0.68f, 0.92f);
            float settles = (float)Math.Sin(Math.PI * Math.Max(0, Math.Min(1, (at - 0.76f) / 0.24f)));
            float sighs = at > 0.58f && at < 0.8f ? 1 : 0, scrapes = 0, chews = 0, crumbs = 0;
            int k = f % (RestFrames / 2);
            if (!second && k >= 11) scrapes = (float)Math.Sin((k - 10.5f) / 5.5f * Math.PI);
            if (second && k >= 2 && k <= 12)
            {
                chews = k % 3 == 2 ? 2 : k % 3 == 0 ? 1 : 0;
                crumbs = k >= 5 ? (k - 5) % 4 / 4f + 0.05f : 0;
            }
            var p = B(raise: drills - chest, raiseB: drills - chest - 3 * scrapes, reachB: scrapes * (k % 2 == 0 ? 3 : 0), squat: 1.6f * settles + 0.7f * scrapes, bow: -2.1f * chest + 1.5f * scrapes,
                nod: -1.7f * head + 1.2f * settles + (chews == 2 ? 0.8f : 0), jaw: Math.Max(chews, sighs));
            p.Bend.Crumbs = crumbs;
            if (scrapes > 0.5f) (p.MoundHalf, p.MoundHeight, p.Ahead) = (5, 1, true);
            return p;
        }

        // How far a whole turn of his walk takes him (tiles): the foot on the floor stays where it was put.
        public const float Stride = 1.2f;
        public const int StrideFrames = 12;
        // How much of a turn each foot is on the floor: longer than it is off it, so that both are for a moment.
        const float Treads = 0.58f;
        // How far before and behind him a foot is put down and left.
        const float Pace = Stride * 16 * Treads / 2;

        static float FootAt(float at, out float lift)
        {
            at -= (float)Math.Floor(at);
            if (at < Treads)
            {
                lift = 0;
                return Pace - 2 * Pace * at / Treads;
            }
            float u = (at - Treads) / (1 - Treads);
            lift = 3.2f * (float)Math.Sin(u * Math.PI);
            return -Pace + 2 * Pace * Eased(u);
        }

        // On foot: his neck stretched out before him, each foot put down well ahead and left there until the other is down. The
        // hips give as it lands, the shoulders and the drills come down after them, and each drill swings with the foot of the
        // other side.
        static VPose Striding(int f)
        {
            float t = f / (float)StrideFrames;
            float stepA = FootAt(t, out float liftA), stepB = FootAt(t + 0.5f, out float liftB);
            // How hard he comes down, so long after a foot has landed (twice a turn).
            float Lands(float late)
            {
                float u = (t - late + 1) % 0.5f * 2;
                return u < 0.25f ? Eased(u / 0.25f) : 1 - Eased((u - 0.25f) / 0.6f);
            }
            float hips = Lands(0), chest = Lands(0.08f), drills = Lands(0.15f), swing = (float)Math.Cos((t - 0.06f) * 2 * Math.PI), sways = (float)Math.Sin((t + 0.04f) * 2 * Math.PI);
            return B(raise: 1.5f * Math.Max(0, -swing) - 1.6f * drills + 1.2f, reach: -4.5f * swing, raiseB: 1.5f * Math.Max(0, swing) - 1.6f * drills + 1.2f, reachB: 4.5f * swing,
                squat: 2.6f * hips, bow: 1.7f * chest - 0.5f, chest: 1, head: 3.2f, nod: 1 + 1.3f * Lands(0.12f), tip: 1.3f * sways,
                stepA: stepA, stepB: stepB, liftA: liftA, liftB: liftB, tread: Pace);
        }

        // The walk stopped: the last foot put out ahead, all of him running on over it and down; the hips drawn back to take
        // it, the drills still swinging on; then the foot behind is brought up and he stands. Once for each foot in front.
        public const int HaltFrames = 7;
        public const float HaltSeconds = 0.07f;

        // So far through a turn of the walk (0 to 1): the foot that is, or is about to be, in front.
        public static int HaltOf(float turn) => turn < 0.25f || turn >= 0.75f ? 0 : HaltFrames;

        static VPose Halting(int f)
        {
            var ahead = B(reach: -4, reachB: 4, raise: 1, raiseB: 1, squat: 1, chest: 2, head: 3, nod: 1, stepA: Pace, stepB: -Pace + 1, tread: Pace);
            var p = (f % HaltFrames) switch
            {
                0 => ahead,
                1 => B(reach: -2, reachB: 5, raise: 0.4f, raiseB: 0.6f, squat: 2.8f, hips: 1, chest: 3, bow: 0.6f, head: 3.4f, nod: 1.8f, stepA: Pace, stepB: -Pace + 1, tread: Pace),
                2 => B(reach: 2, reachB: 5, raise: -1.5f, raiseB: -1, squat: 4, hips: -1.5f, chest: 2, bow: 2, head: 2.4f, nod: 2.6f, stepA: Pace, stepB: -Pace + 1, tread: Pace),
                3 => B(reach: 4, reachB: 3, raise: -1, raiseB: -1, squat: 2.6f, hips: -2, chest: 0, bow: 1.4f, head: 1.4f, nod: 2, stepA: 3.6f, stepB: -3, liftB: 1.6f, tread: 3.6f),
                4 => B(reach: 2.4f, reachB: 0, raise: 0.6f, raiseB: 0.6f, squat: 1.2f, hips: -1, chest: -1, bow: 0.4f, head: 0.6f, nod: 1, stepA: 2, stepB: 0, liftB: 1.4f, tread: 2),
                5 => B(reach: -1, reachB: -1, squat: 1.6f, chest: -0.6f, bow: 0.6f, nod: 0.4f, stepA: 1, tread: 1),
                _ => B(reach: -0.6f, reachB: -0.6f, squat: 0.7f),
            };
            return f < HaltFrames ? p : Swapped(p);
        }

        // The other foot and the other drill.
        static VPose Swapped(VPose p)
        {
            (p.RaiseA, p.RaiseB, p.ReachA, p.ReachB) = (p.RaiseB, p.RaiseA, p.ReachB, p.ReachA);
            (p.StepA, p.StepB, p.LiftA, p.LiftB) = (p.StepB, p.StepA, p.LiftB, p.LiftA);
            return p;
        }

        // Turned on the spot, once to the right of the picture and once to its left: the head goes first (one frame), then one
        // foot stays as the pivot while the other is carried round, and the other way about, the hips after the head and the
        // heavy drills after the hips (TurnSteps). Come round, he leans out over the foot just put down and the drills swing
        // past, and it all comes back to the middle (TurnSettles).
        public const int TurnSteps = 2, TurnWays = 1 + TurnSteps, TurnSettles = 4;
        public const float SettleSeconds = 0.07f;

        static VPose Turning(int f)
        {
            bool settles = f >= 2 * TurnWays;
            int k = settles ? (f - 2 * TurnWays) % TurnSettles : f % TurnWays, way = settles ? f - 2 * TurnWays < TurnSettles ? 1 : -1 : f < TurnWays ? 1 : -1;
            VPose W(float headAside, float aside, float drills, float tip, float nod, float squat, float liftA = 0, float liftB = 0, float bow = 0, float raiseA = 0, float raiseB = 0) =>
                B(raise: raiseA, raiseB: raiseB, headAside: headAside * way, aside: aside * way, drillsAside: drills * way, tip: tip * way, nod: nod, squat: squat, bow: bow, liftA: liftA, liftB: liftB);
            if (!settles)
                return k switch
                {
                    // The chin up, so that his face is seen as it comes round.
                    0 => W(3.4f, 0, -0.6f, 0, -1.6f, 0.8f),
                    1 => W(3.6f, 1, -3, -1.2f, -1.2f, 1.6f, liftA: 3.4f, raiseA: 1),
                    _ => W(3.6f, 1.4f, -3.4f, 1.2f, -1.2f, 2, liftB: 3.4f, raiseB: 1),
                };
            return k switch
            {
                0 => W(1.4f, 2.4f, -1, 2.2f, -0.4f, 3, bow: 1, raiseA: -1, raiseB: -1),
                1 => W(0.6f, 2, 2.6f, 1.6f, 0.6f, 2.4f, bow: 1.2f),
                2 => W(0, 0.6f, 2, 0.5f, 0.6f, 1.2f, bow: 0.5f),
                _ => W(-0.4f, -0.4f, -0.8f, -0.3f, 0, 0.5f),
            };
        }

        // A blow felt: the near shoulder and the chest driven back over feet that hold; the heavy head comes after them, chin
        // in and the back rounded, elbows drawn against him; then the hips straighten, the chest, and last the shoulder and
        // the drills fall back to where they hung.
        public const int FlinchFrames = 9;
        static readonly float[] FlinchTimes = { 0.035f, 0.045f, 0.05f, 0.075f, 0.075f, 0.065f, 0.065f, 0.065f, 0.065f };
        // When he is as far back as he goes, and the whole of it.
        public const float FlinchBack = 0.13f, FlinchSeconds = 0.54f;

        public static int FlinchAt(float since)
        {
            int f = 0;
            for (; f < FlinchFrames - 1 && since >= FlinchTimes[f]; f++) since -= FlinchTimes[f];
            return f;
        }

        static VPose Flinching(int f) => f switch
        {
            0 => B(raise: 1, reach: -3, raiseB: 0, reachB: 0, squat: 0.6f, hips: -0.8f, chest: -3.2f, head: 2.6f, nod: -0.6f, jaw: 1),
            1 => B(raise: 2.4f, reach: -4.6f, raiseB: 1, reachB: -1.5f, spread: -2, squat: 1.4f, hips: -2, chest: -4.6f, bow: 0.4f, head: 1.6f, nod: 0.4f, jaw: 1),
            2 => B(raise: 3, reach: -4.6f, raiseB: 2.6f, reachB: -3, spread: -3, squat: 2.2f, hips: -2.4f, chest: -4.4f, bow: 2.2f, head: -2.6f, nod: 2.4f),
            3 => B(raise: 3.2f, reach: -4, raiseB: 3, reachB: -3.4f, spread: -3, squat: 2.8f, hips: -2.4f, chest: -3.8f, bow: 3.2f, head: -4.6f, nod: 4),
            4 => B(raise: 3, reach: -3.6f, raiseB: 2.8f, reachB: -3, spread: -3, squat: 2.6f, hips: -1.8f, chest: -3.4f, bow: 3, head: -3.8f, nod: 3.2f),
            5 => B(raise: 2.6f, reach: -3, raiseB: 2.4f, reachB: -2.4f, spread: -2, squat: 1, hips: -0.5f, chest: -2.6f, bow: 2.6f, head: -2.4f, nod: 2.8f),
            6 => B(raise: 2, reach: -2, raiseB: 1.4f, reachB: -1.4f, spread: -1, squat: 0.4f, chest: -0.4f, bow: 1, head: -1, nod: 1.4f),
            7 => B(raise: 0.4f, reach: -0.6f, raiseB: -0.4f, reachB: 0, squat: 0.6f, nod: 0.2f, bow: -0.4f),
            _ => B(raise: -1, reach: 0.8f, raiseB: -0.6f, reachB: 0.6f, squat: 0.8f, bow: 0.4f, nod: 0.4f),
        };

        // Broken: the knees go first, under a body still upright; both drills are put down to catch it; then the neck gives and
        // the head swings down between them. Down there on feet and drills, low, his breath shallow and his jaw hanging,
        // swinging from side to side. Up again the head first, then the drills push the floor away, and the knees straighten.
        public const int BrokenFall = 10, BrokenHold = 16, BrokenRise = 11;
        public const float BrokenSeconds = 0.05f, BrokenBreath = 0.13f, RiseSeconds = 0.75f;
        // The frame of it in which the drills hit the floor.
        public const int BrokenLands = 5;

        static VPose Slumped(float breath = 0, float sway = 0, float jaw = 2) => B(raise: -5, reach: 3.4f, spread: 2, squat: 7.5f - 0.6f * breath, hips: -1, chest: 2, bow: 4.6f - 1.3f * breath, head: 1,
            nod: 7 - 0.5f * breath, headAside: sway, jaw: jaw, plant: 1, slideA: 1.5f, slideB: 1.5f, mound: 9, moundHeight: 1, ahead: true);

        static VPose Breaking(int f)
        {
            if (f < BrokenFall)
                return f switch
                {
                    0 => B(raise: 1, reach: -1, squat: 2, hips: -1, chest: -1, nod: -1, jaw: 1),
                    1 => B(raise: 2, squat: 5.5f, hips: -2, chest: -0.6f, nod: -1, jaw: 1, slideA: 0.5f, slideB: 0.5f),
                    2 => B(raise: 2.6f, reach: 1.5f, squat: 7.5f, hips: -2, bow: 0.5f, chest: 1, nod: -0.5f, jaw: 1, slideA: 1, slideB: 1),
                    3 => B(raise: 1, reach: 4, spread: 2, squat: 7, hips: -1.6f, chest: 3, bow: 2, nod: 0, jaw: 1, slideA: 1.5f, slideB: 1.5f),
                    4 => B(raise: 1, reach: 4, spread: 2, squat: 7, hips: -1, chest: 3.6f, bow: 3.4f, nod: 0.6f, jaw: 1, slideA: 1.5f, slideB: 1.5f),
                    5 => B(raise: -6, reach: 4, spread: 2.6f, squat: 8.6f, hips: -1, chest: 3, bow: 5.4f, head: 1, nod: 1.4f, jaw: 2, plant: 1, slideA: 1.5f, slideB: 1.5f, mound: 12, moundHeight: 3, ahead: true),
                    6 => B(raise: -5.6f, reach: 3.6f, spread: 2.4f, squat: 9, hips: -1, chest: 2.4f, bow: 5.6f, head: 1.4f, nod: 4.4f, jaw: 2, plant: 1, slideA: 1.5f, slideB: 1.5f, mound: 12, moundHeight: 2, ahead: true),
                    7 => B(raise: -5, reach: 3.4f, spread: 2, squat: 8.4f, hips: -1, chest: 2, bow: 5, head: 1.4f, nod: 7.6f, jaw: 3, plant: 1, slideA: 1.5f, slideB: 1.5f, mound: 11, moundHeight: 2, ahead: true),
                    8 => B(raise: -5, reach: 3.4f, spread: 2, squat: 8, hips: -1, chest: 2, bow: 4.6f, head: 1, nod: 8.4f, jaw: 2, plant: 1, slideA: 1.5f, slideB: 1.5f, mound: 10, moundHeight: 1, ahead: true),
                    _ => Slumped(0, 0),
                };
            if (f < BrokenFall + BrokenHold)
            {
                float turn = (f - BrokenFall) / (float)BrokenHold * 2 * (float)Math.PI;
                return Slumped(0.5f - 0.5f * (float)Math.Cos(turn), 2.3f * (float)Math.Sin(turn), 2 + (float)Math.Cos(2 * turn));
            }
            var down = Slumped();
            return Keys((f - BrokenFall - BrokenHold + 1) / (float)BrokenRise,
                (0, down),
                // The head.
                (0.27f, B(raise: -5, reach: 3.4f, spread: 2, squat: 7.6f, hips: -1, chest: 1.6f, bow: 4.4f, head: 1, nod: -0.5f, plant: 1, slideA: 1.5f, slideB: 1.5f, mound: 9, moundHeight: 1, ahead: true)),
                // The arms: the chest off the floor while the knees are still bent.
                (0.55f, B(raise: -5.6f, reach: 3, spread: 2.4f, squat: 6.4f, hips: -1.6f, chest: -0.6f, bow: -0.5f, nod: 0, plant: 1, slideA: 1.5f, slideB: 1.5f, mound: 10, moundHeight: 2, ahead: true)),
                // The knees, and the drills come away from the floor.
                (0.78f, B(raise: -3, reach: 1, spread: 1, squat: 2, hips: -0.5f, chest: -1, bow: -0.6f, nod: 0.6f, plant: 0.5f, slideA: 0.6f, slideB: 0.6f)),
                (0.9f, B(raise: -1, squat: 0, bow: -0.6f, nod: 0.5f)),
                (1, B(squat: 0.9f)));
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

        // His end: the head goes first, and he falls after it; both drills put out to catch him, and for a moment they do,
        // shaking, while his hind legs slide out from under him. Then the one elbow gives: that shoulder drops to the floor,
        // the chest and the chin after it. He lies there; and the earth, which has gone before him all his life, heaves up
        // round him and takes him in.
        public const int FallFrames = 34;
        // The frames of it in which the drills meet the floor, the elbow gives, the shoulder is down, the chin is, and the earth
        // begins to move.
        public const int FallStabs = 5, FallGives = 12, FallDrops = 14, FallSinks = 20;
        static readonly float[] FallTimes =
        {
            0.05f, 0.06f, 0.06f, 0.05f, 0.05f, 0.05f, 0.07f, 0.08f, 0.08f, 0.08f, 0.08f, 0.07f, 0.04f, 0.035f, 0.045f, 0.05f, 0.06f, 0.07f, 0.1f, 0.14f,
        };

        static VPose Falling(int f)
        {
            // What he lies like: one shoulder on the floor, that arm flung out, the hind legs apart, the chin down.
            VPose Lies(float high = 0, float chin = 0, float mound = 0, float moundHeight = 0, float sink = 0) => B(raise: -6, reach: 6, spread: 8, raiseB: -8, reachB: 4, squat: 9, hips: 1, chest: 2, bow: 6.3f - high,
                head: 2, nod: 4 - chin, jaw: 2, tip: 2.6f, plant: 1, plantB: 1, slideA: 6, slideB: 5, stretch: -0.12f, sink: sink, mound: mound, moundHeight: moundHeight);
            // Held up on his drills, lower and lower.
            VPose Held(float by, float shakes) => B(raise: -5, reach: 5, spread: 3, squat: 4 + 2.6f * by, hips: -1, chest: 3 + shakes, bow: 3 + 1.4f * by, head: 1, nod: 5 + by, jaw: 2, headAside: -1.5f * shakes, plant: 1,
                slideA: 1 + 4 * by, slideB: 0.5f + 2.5f * by, stretch: -0.04f * by, mound: 10, moundHeight: 1, ahead: true);
            VPose p;
            if (f < FallStabs)
                p = f switch
                {
                    0 => B(raise: 1, reach: -2, squat: 1, chest: -2, nod: 2, jaw: 1),
                    1 => B(reach: -1, squat: 2, chest: -1.6f, bow: 1, nod: 4.6f, jaw: 2),
                    2 => B(raise: -1, reach: 1, squat: 2.6f, hips: 0.5f, chest: 1, bow: 2, head: 1, nod: 5.6f, jaw: 2, slideA: 0.4f),
                    3 => B(raise: 0, reach: 4, spread: 1.5f, squat: 3, hips: 1, chest: 3.4f, bow: 2.6f, head: 1, nod: 5.4f, jaw: 2, slideA: 0.8f),
                    _ => B(raise: -2, reach: 6, spread: 3, squat: 3, hips: 1, chest: 4.4f, bow: 3, head: 1, nod: 5, jaw: 2, slideA: 1),
                };
            else if (f < FallGives)
            {
                int k = f - FallStabs;
                p = Held(k / (float)(FallGives - FallStabs - 1), k == 0 ? 1.4f : (k & 1) == 0 ? 0.7f : -0.7f);
                if (k < 2) (p.MoundHalf, p.MoundHeight) = (13, 3 - k);
            }
            else if (f < FallSinks)
                p = (f - FallGives) switch
                {
                    // The elbow bends out and the drill slides away over the floor; the head is still up there.
                    0 => B(raise: -4, reach: 6, spread: 6, raiseB: -5, reachB: 5, squat: 7, chest: 4, bow: 5, head: 1, nod: 4, jaw: 2, tip: 2, plant: 1, slideA: 5.4f, slideB: 3.4f, stretch: -0.04f),
                    1 => B(raise: -3, reach: 7, spread: 8, raiseB: -6, reachB: 4.6f, squat: 8, hips: 1, chest: 3, bow: 5, head: 1.4f, nod: 1.6f, jaw: 2, tip: 4, plant: 1, slideA: 6, slideB: 4.4f, stretch: -0.08f),
                    // The shoulder; then the chin, later and harder.
                    2 => Lies(-0.2f, 4, 20, 2),
                    3 => Lies(-0.2f, -0.4f, 22, 2),
                    4 => Lies(1.2f, 2, 20, 1),
                    5 => Lies(0, 0.4f),
                    _ => Lies(),
                };
            else
            {
                // The earth first; then he goes down in it.
                float u = (f - FallSinks) / (float)(FallFrames - 1 - FallSinks);
                float swells = Eased(u / 0.45f), goes = Eased((u - 0.28f) / 0.72f);
                p = Lies(0.6f * (float)Math.Sin(u * 9) * (1 - u), 0, 17 + 8 * swells, 2 + 6 * swells - 1.5f * goes, 13 * goes);
            }
            p.Wave = Math.Min(f, FallFrames - 3) * 0.14f;
            return p;
        }

        public static float FallSeconds(int frame) => frame < FallTimes.Length ? FallTimes[Math.Max(0, frame)] : 0.06f;

        // ---- up out of the floor ----

        public const int EmergeFrames = 48;
        // The frames of the entrance in which the earth over him stirs, it breaks open (dust, a shake), he has his feet on the
        // floor, and he roars. Seen before, it begins just before it breaks.
        public const int EmergeStirs = 3, EmergeStirsAgain = 12, EmergeBreak = 21, EmergeStands = 33, EmergeRoars = 39, EmergeAgain = 18;

        // Asleep under a low mound; it heaves, twice, and swells; it breaks over his snout and both drills. He puts the drills on
        // the edge of the hole and heaves his shoulders out between them, hangs there, and pushes the rest of himself up after
        // them. He stands bent under his own weight for a while; the hips straighten, then the chest, and only then the drills
        // are thrown wide and the jaw with them. The elbows come down first, the points of the drills last.
        static VPose Emerging(float t)
        {
            // Sunk so deep with the drills on the floor beside the hole.
            VPose Out(float sink, float wide, float bow, float nod, float jaw, float mound, float high, float squat = 0) => B(raise: sink - 5, reach: 2, spread: wide, squat: squat, bow: bow, nod: nod, jaw: jaw,
                sink: sink, mound: mound, moundHeight: high, plant: 1);
            const float last = EmergeFrames - 1;
            return Keys(t * last,
                (0, B(raise: 2, reach: 3, sink: 39, mound: 11, moundHeight: 3)),
                (6, B(raise: 2, reach: 3, sink: 39, mound: 16, moundHeight: 6)),
                (10, B(raise: 2, reach: 3, sink: 39, mound: 13, moundHeight: 4)),
                (17, B(raise: 8, reach: 2, sink: 39, mound: 18, moundHeight: 8)),
                (20, B(raise: 16, reach: 2, spread: 2, sink: 36, nod: -2, mound: 19, moundHeight: 12)),
                // The points of the drills and the snout through it.
                (EmergeBreak, B(raise: 24, reach: 2, spread: 3, sink: 29, nod: -3, mound: 20, moundHeight: 8)),
                (23, B(raise: 25, reach: 2, spread: 6, sink: 25, nod: -3, jaw: 1, mound: 20, moundHeight: 6)),
                // Down on the edge of the hole, and the shoulders up between them.
                (25, Out(25, 7, 2, 0, 1, 20, 6)),
                (27, Out(17, 6.4f, -1, 1, 0, 20, 5)),
                (29, Out(15, 6, 1.4f, 2, 0, 19, 5)),
                // The push.
                (32, Out(4, 4.4f, 1, 1, 0, 18, 4, 4)),
                (EmergeStands, B(raise: -5, reach: 3, spread: 3, squat: 8, chest: 2, bow: 3, nod: 3, plant: 1, mound: 18, moundHeight: 3)),
                (35, B(raise: -5, reach: 3, spread: 3, squat: 7, chest: 2, bow: 3.4f, nod: 3.4f, plant: 1, mound: 17, moundHeight: 2)),
                // The hips, the chest, and the roar.
                (37, B(raise: -2.6f, reach: 2, spread: 2, squat: 1.6f, hips: -0.5f, chest: 1.4f, bow: 3, nod: 2.4f, plant: 0.6f, mound: 16, moundHeight: 1)),
                (38, B(raise: 2, reach: 0, spread: 4, squat: 0.4f, hips: -1, chest: -0.6f, bow: -0.6f, nod: -0.6f, jaw: 1, mound: 15, moundHeight: 1)),
                (EmergeRoars, B(raise: 7, reach: -1, spread: 8, squat: 0, hips: -1, chest: -2, bow: -2.4f, head: 0.5f, nod: -3.2f, jaw: 3, stretch: 0.05f)),
                (40, B(raise: 6, reach: 0, spread: 7, squat: 0.6f, hips: -1, chest: -2, bow: -2, head: 1, nod: -3.6f, jaw: 3, stretch: 0.05f)),
                (41, B(raise: 7, reach: -1, spread: 8, squat: 0, hips: -1, chest: -1.6f, bow: -2.4f, head: 0.5f, nod: -3, jaw: 3, stretch: 0.05f)),
                (42, B(raise: 6.4f, reach: 0, spread: 7.4f, squat: 0.5f, hips: -1, chest: -1.8f, bow: -2, head: 1, nod: -3.2f, jaw: 3, stretch: 0.04f)),
                // The elbows in, the drills still up; then the drills, past where they hang and back.
                (43, B(raise: 4, reach: 1, spread: 2.4f, squat: 0.6f, chest: -0.6f, bow: -0.8f, nod: -1, jaw: 1)),
                (45, B(raise: -1.6f, reach: 0.6f, spread: 0.6f, squat: 1.2f, bow: 0.5f, nod: 0.5f)),
                (last, Rest));
        }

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
                case VeinPose.Emerge: return most * Math.Max(0, frame < EmergeRoars + 2 ? 1 : 1 - (frame - EmergeRoars - 1) / 6f);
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
            Take(a.Bend.Squat + a.Bend.ChestY + a.Bend.HeadY, b.Bend.Squat + b.Bend.ChestY + b.Bend.HeadY);
            Take(a.Bend.ChestX + a.Bend.HeadX, b.Bend.ChestX + b.Bend.HeadX);
            Take(a.Bend.HeadAside + a.Bend.Aside, b.Bend.HeadAside + b.Bend.Aside);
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
                case VeinPose.Broken: return new VeinLook(look.Pose, look.Frame < BrokenFall + BrokenHold ? Math.Min(look.Frame, BrokenFall) : look.Frame);
                case VeinPose.Halt:
                case VeinPose.Turn:
                    // Nearly stood: as at rest.
                    return look.Pose == VeinPose.Halt ? look.Frame % HaltFrames >= HaltFrames - 2 ? new VeinLook(VeinPose.Idle, 0) : new VeinLook(look.Pose, look.Frame / HaltFrames * HaltFrames + look.Frame % HaltFrames / 2 * 2)
                        : look.Frame >= 2 * TurnWays ? new VeinLook(VeinPose.Idle, 0) : new VeinLook(look.Pose, look.Frame / TurnWays * TurnWays);
                case VeinPose.Flinch: return look.Frame >= FlinchFrames - 3 ? new VeinLook(VeinPose.Idle, 0) : new VeinLook(look.Pose, Math.Max(1, look.Frame / 2 * 2));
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
