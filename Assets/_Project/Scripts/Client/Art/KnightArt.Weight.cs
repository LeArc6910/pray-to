using System;

namespace Game.Client
{
    // The black knight's own weight (Docs/BossMotion.md): how he stands, breathes, strides, sets off again after a blow,
    // turns on his feet, takes a blow, goes down on one knee and gets up from it, and falls. All of them are folded at his
    // joints (KnightArt.Rig.cs); only the blows themselves are not.
    static partial class KnightArt
    {
        static Pose Bends(float raise, float reach, float angle, Bend bend, float stepA, float stepB, float together = 0.6f, float shove = 0, float liftA = 0, float liftB = 0, float fore = 1)
        {
            var p = P(raise, reach, angle, together: together, stepA: stepA, stepB: stepB, shove: shove, liftA: liftA, liftB: liftB, fore: fore);
            p.Folds = true;
            p.Bend = bend;
            return p;
        }

        static float Ease(float u)
        {
            u = Math.Max(0, Math.Min(1, u));
            return u * u * (3 - 2 * u);
        }

        static float Part01(float t, float from, float to) => Math.Max(0, Math.Min(1, (t - from) / (to - from)));

        // ---- Stood: the right foot a little back with its heel up, so he is seen on two feet. ----

        const float StandA = -5, StandB = 4;

        static Pose StandsAt(float angle) => Bends(0, -2, angle, new Bend { Sink = 1.2f, Bow = 3, HeadX = 1, HeelA = 14 }, StandA, StandB);

        static Pose Stands => StandsAt(RestAngle);

        // ---- Breathing: in, held, out, and resting longest at the foot of it. The hands come after the shoulders, and the
        // hammer's head hardly moves: it is far heavier than his breath. ----

        public const int IdleFrames = 16;

        static float Breathing(float t)
        {
            t -= (float)Math.Floor(t);
            return t < 0.38f ? Ease(t / 0.38f) : t < 0.5f ? 1 : t < 0.8f ? 1 - Ease((t - 0.5f) / 0.3f) : 0;
        }

        static Pose IdlePose(int frame)
        {
            float t = frame / (float)IdleFrames, b = Breathing(t), late = Breathing(t - 0.13f);
            var p = Stands;
            p.Bend.Sink += 0.9f - 2.1f * b;
            p.Bend.Bow += 2.5f - 4.5f * b;
            p.Bend.HeadY = -0.8f * b;
            p.Bend.Nod = 4 - 5 * b;
            // Straight at the foot of the breath, out at the top of it.
            p.Bend.Elbow = 1.3f * late;
            p.Raise = 1.2f - 1.4f * b + 0.5f * late;
            p.Angle += 1.2f * late;
            return p;
        }

        // ---- Walking: bent into it. A foot lands flat (StepsDown), the knee gives under him, then the shoulders come down;
        // the standing foot goes back just as fast as the floor does, its heel comes up, and it is brought through while the
        // hip is carried over the other. The shoulders and the hammer's haft go the other way from the legs. ----

        // How far a foot is ahead (-1 to 1), how high, and its heel; through: since it landed, a whole stride being 1.
        static (float Step, float Lift, float Heel) Foot(float through)
        {
            through -= (float)Math.Floor(through);
            if (through < 0.5f) return (1 - 4 * through, 0, 34 * Ease(Part01(through, 0.34f, 0.5f)));
            float u = (through - 0.5f) * 2;
            return (-1 + 2 * Ease(u), 3.4f * (float)Math.Sin(Math.PI * Math.Min(1, u * 1.05f)), 42 * (1 - Ease(Part01(u, 0.1f, 0.75f))));
        }

        // Half the floor a foot covers stood on it (pixels).
        const float Stride = StrideTiles * 16 / 4;

        static Pose WalkPose(int frame)
        {
            // The right foot lands on frame 3. (His right leg is set a little behind the left in the side views: evened out,
            // so he opens as wide on either.)
            float a = (frame - 3) / 12f, b = a + 0.5f;
            var (stepA, liftA, heelA) = Foot(a);
            var (stepB, liftB, heelB) = Foot(b);
            // Since either foot landed: under the knee first, the shoulders after it.
            float landed = (a * 2 - (float)Math.Floor(a * 2));
            float Give(float t) => t < 0 ? 0 : t < 0.3f ? Ease(t / 0.3f) : 1 - Ease((t - 0.3f) / 0.55f);
            float knee = Give(landed), shoulder = Give(landed - 0.16f);
            // Ahead with the left leg, back with the right.
            float cross = (float)Math.Cos((a - 0.02f) * 2 * Math.PI), after = (float)Math.Cos((a - 0.1f) * 2 * Math.PI);
            // Over the foot he stands on.
            float over = (float)Math.Sin((a + 0.02f) * 2 * Math.PI);
            return Bends(1.5f - 1.2f * shoulder + 1.2f * knee, -3 - 2.6f * cross, RestAngle - 3 + 7 * after, new Bend
            {
                Sink = 0.4f + 3.2f * knee, Hip = 1, Bow = 11 + 5 * shoulder, HeadX = 1.5f, HeadY = 1.2f * shoulder, Nod = -6 + 5 * shoulder,
                Twist = 3.4f * cross, Sway = 2.2f * over, HeelA = heelA, HeelB = heelB, Elbow = 0.4f,
            }, Stride * stepA + 1.8f, Stride * stepB - 1.8f, liftA: liftA, liftB: liftB);
        }

        // ---- Setting off: his weight onto the left foot, the right one brought up from behind and through, into the stride
        // where it lands (frame 3 of the walk). By the floor he covers, as the walk. ----

        public const int SetOffFrames = 6;
        // How far into the stride it runs, in frames of the walk.
        public const int SetOffTo = 3;

        static Pose SetOffPose(int frame)
        {
            float u = (frame + 0.5f) / SetOffFrames;
            var lands = WalkPose(SetOffTo);
            var gathers = Bends(0.5f, -3.5f, RestAngle - 4, new Bend { Sink = 4.2f, Hip = 2.5f, Bow = 13, HeadX = 1.5f, Nod = -2, Twist = -2.5f, Sway = -2.2f, HeelA = 40, Elbow = 0.4f }, StandA - 1, StandB - 1.5f);
            var through = Bends(1.5f, -2.5f, RestAngle + 2, new Bend { Sink = 1.4f, Hip = 2, Bow = 12, HeadX = 1.5f, Nod = -6, Twist = 0, Sway = -2.2f, HeelA = 26, Elbow = 0.4f }, 1, StandB - 5.5f, liftA: 3.6f);
            return Keys(u, (0, Stands), (0.38f, gathers), (0.72f, through), (1, lands));
        }

        // ---- Turning on his feet: first the helm looks round, his shoulders winding after it; then he goes round on the heel
        // of one foot while the other is brought round and set down; and the hammer comes last, low across in front of him,
        // past where it will lie and back. Frames of a view: leaving it, going through it, and come to rest in it. ----

        public const int TurnLeaves = 2, TurnPasses = 3, TurnSettles = 9, TurnFrames = TurnLeaves + TurnPasses + TurnSettles;

        // way: the next view counted on round (1, toward the viewer on the left...) or back (-1), as the picture has it.
        public static int TurnFrame(int way, int frame) => (way > 0 ? 0 : TurnFrames) + frame;

        // The picture's sector (right-facing views 6, 7, 0, 1, 2), and back.
        static int SectorFor(BossView view) => view switch { BossView.Front => 6, BossView.FrontSide => 7, BossView.Side => 0, BossView.BackSide => 1, _ => 2 };

        static (BossView View, bool Flipped) ViewFor(int sector) => ((sector % 8 + 8) % 8) switch
        {
            0 => (BossView.Side, false),
            1 => (BossView.BackSide, false),
            2 => (BossView.Back, false),
            3 => (BossView.BackSide, true),
            4 => (BossView.Side, true),
            5 => (BossView.FrontSide, true),
            6 => (BossView.Front, false),
            _ => (BossView.FrontSide, false),
        };

        // Where the hammer lies at rest in a view, on the screen (degrees, -180 to 0: always under his hands).
        static float LiesAt(int sector)
        {
            var (view, flipped) = ViewFor(sector);
            var (x, y) = Way(view, RestAngle);
            float at = (float)(Math.Atan2(y, flipped ? -x : x) * 180 / Math.PI);
            return at > 90 ? at - 360 : at;
        }

        static (BossView View, bool Flipped)? TurnHelm(BossView view, int frame)
        {
            int way = frame < TurnFrames ? 1 : -1, at = frame % TurnFrames;
            return at < TurnLeaves + TurnPasses ? ViewFor(SectorFor(view) + way) : ((BossView, bool)?)null;
        }

        static Pose TurnPose(BossView view, int frame)
        {
            int way = frame < TurnFrames ? 1 : -1, at = frame % TurnFrames, sector = SectorFor(view);
            float from = LiesAt(sector - way), here = LiesAt(sector);
            var p = Stands;
            // The foot on the outside of the turn is the one brought round.
            bool outerA = way > 0;
            void Feet(float lift, float step, float pivot)
            {
                if (outerA) (p.LiftA, p.StepA, p.Bend.HeelA, p.Bend.HeelB, p.StepB) = (lift, step, lift > 0 ? 22 : 0, pivot, 2);
                else (p.LiftB, p.StepB, p.Bend.HeelB, p.Bend.HeelA, p.StepA) = (lift, step, lift > 0 ? 22 : 0, pivot, -2);
            }
            float u;
            if (at < TurnLeaves)
            {
                // The body still as it stood.
                u = 1;
                from = here;
                p.Bend.Twist = -way * (1.5f + at * 1.5f);
                p.Bend.Sink = 2 + at;
                if (at > 0) Feet(1.5f, outerA ? StandA : StandB, 10);
            }
            else if (at < TurnLeaves + TurnPasses)
            {
                float t = (at - TurnLeaves) / (float)TurnPasses;
                u = 0.75f * t;
                p.Bend.Twist = -way * 3;
                p.Bend.Sink = 2.5f + 0.8f * (float)Math.Sin(t * Math.PI);
                p.Bend.Bow = 5;
                Feet(3.4f - t, outerA ? StandA + 7 * t : StandB - 7 * t, 18);
            }
            else
            {
                // Down on both feet, and then the hammer.
                int s = at - TurnLeaves - TurnPasses;
                u = s switch { 0 => 0.1f, 1 => 0.34f, 2 => 0.68f, 3 => 0.98f, _ => 1 };
                float down = Part01(s, 0, 3);
                p = Lerp(p, Stands, 1);
                p.Bend.Sink = s < 2 ? 3 + s : s < 5 ? 4 - (s - 2) * 0.9f : 1.2f;
                p.Bend.Bow = 3 + (s < 2 ? 2 : s < 6 ? 5 : 2);
                p.Bend.Twist = -way * 3.2f * (1 - down);
                // His chin out the way he has come round to.
                p.Bend.HeadX = s < 2 ? 1 : 3.5f;
                p.Bend.Nod = s < 2 ? 0 : -5;
                if (s < 2) Feet(s == 0 ? 2.2f : 0, outerA ? StandA : StandB, 14);
            }
            // Low across, so short that it never goes into the floor.
            float lies = from + (here - from) * u;
            if (at >= TurnLeaves + TurnPasses + 3) lies += (here >= from ? 1 : -1) * ((at - TurnLeaves - TurnPasses) switch { 3 => 6, 4 => 11, 5 => 5, 6 => -4, 7 => -1.5f, _ => 0 });
            p.Bend.Way = lies;
            p.Bend.Set = 1;
            float under = 1 - Math.Min(1, Math.Abs(lies + 90) / 50);
            if (view != BossView.Back || Math.Abs(here - from) > 1) p.Foreshorten = 1 - 0.3f * under;
            p.Raise += 2 * under;
            return p;
        }

        // ---- A blow felt while he stands: the helm thrown back and the haft snatched in to his breast, his right shoulder
        // driven back and the left elbow ahead; caught on bent knees and borne there; up again, and the hammer's head swings
        // once more after the rest of him is still. ----

        public const int FlinchFrames = 12;
        // From here on he is over it, and only the hammer still swings.
        public const int FlinchOver = 7;
        public const float FlinchSeconds = 0.05f;

        static Pose FlinchPose(int frame)
        {
            Pose Struck(float u) => Bends(6 * u, -2 + u, RestAngle + 16 * u, new Bend
            {
                Sink = 1.2f + 1.5f * u, Hip = -3 * u, Bow = 3 - 15 * u, HeadX = 1 - 3.5f * u, HeadY = 0.5f * u, Nod = -30 * u, Twist = 5.5f * u, Tuck = u, Elbow = 1.2f * u, HeelA = 14 * (1 - u), HeelB = 0,
            }, StandA, StandB, together: 0.6f + 0.3f * u);
            var borne = Bends(3, -1, RestAngle + 5, new Bend
            {
                Sink = 6, Hip = -2.5f, Bow = 9, HeadX = 0, HeadY = 1.5f, Nod = 4, Twist = 4.2f, Tuck = 0.55f, Elbow = 1, HeelA = 4,
            }, StandA, StandB, together: 0.8f);
            var swings = Stands;
            switch (frame)
            {
                case 0: return Struck(0.75f);
                case 1: return Struck(1);
                case 2: return Lerp(Struck(1), borne, 0.55f);
                case 3: return borne;
                case 4: borne.Bend.Sink -= 0.4f; return borne;
                case 5: return Lerp(borne, Stands, 0.25f);
                case 6: return Lerp(borne, Stands, 0.65f);
                case 7: return Lerp(borne, Stands, 0.95f);
                default:
                    swings.Angle += frame == 8 ? -5 : frame == 9 ? -9 : frame == 10 ? -3 : 4;
                    swings.Bend.Nod = frame < 10 ? 3 : 0;
                    return swings;
            }
        }

        // ---- Worn down or stunned: his knees give first, the hip goes back and one knee to the floor, and then his breast
        // and his head sink, one after the other; the hammer's head is on the floor by then and he hangs on its haft. His
        // shoulders settle once more and the helm nods out. There he holds on: the helm comes up, shakes, and drops again. ----

        // The frames he takes to go down, before he hangs there (frames BrokenFall.. loop).
        public const int BrokenFall = 13;
        const int BrokenHangs = 22;
        const float BrokenSeconds = 0.05f, HangSeconds = 0.09f;
        const float StuckAt = -424, StuckX = 25;

        // Down on the right knee over the left foot, holding on to the haft.
        static Pose Kneels(float bow, float nod, float sink = 11.5f, float head = 2) => Bends(0, 2, StuckAt, new Bend
        {
            Sink = sink, Hip = -3, Bow = bow, HeadX = 1, HeadY = head, Nod = nod, HeelA = 62, Elbow = 0.8f, Plant = 1, PlantX = StuckX,
        }, -9, 6, together: 1);

        static Pose BrokenPose(int frame)
        {
            if (frame < BrokenFall)
            {
                var gives = Bends(2, 2, -470, new Bend { Sink = 5, Hip = 0, Bow = 0, HeadX = 0, Nod = -8, HeelA = 30, Elbow = 0.5f }, -6, 5, together: 0.8f, fore: 0.6f);
                var sits = Bends(1, 3, -436, new Bend { Sink = 8.5f, Hip = -4.5f, Bow = 4, Nod = -4, HeelA = 48, Elbow = 0.6f, Plant = 0.8f, PlantX = StuckX }, -8, 6, together: 1);
                return Keys(frame / (float)(BrokenFall - 1),
                    (0, gives),
                    (0.25f, sits),
                    (0.45f, Kneels(8, 0, 11.5f, 0)),
                    (0.66f, Kneels(28, 6, 12, 1)),
                    (0.84f, Kneels(33, 34, 13, 4)),
                    (1, Kneels(27, 20, 11.5f, 2.5f)));
            }
            float t = (frame - BrokenFall) / (float)BrokenHangs;
            float breath = 0.5f - 0.5f * (float)Math.Cos(t * 4 * Math.PI);
            // Up, trembling, and down past where it hung; once soon enough for the shortest stun to show it, and once lower.
            float Lifts(float from) => Ease(Part01(t, from, from + 0.1f)) * (1 - Ease(Part01(t, from + 0.19f, from + 0.25f)));
            float Drops(float from) => (float)Math.Sin(Math.PI * Part01(t, from + 0.22f, from + 0.36f));
            float up = Lifts(0.03f) + 0.6f * Lifts(0.56f), drops = Drops(0.03f) + 0.6f * Drops(0.56f);
            float shakes = up > 0.9f ? ((frame & 1) == 0 ? 2.5f : -2.5f) : 0;
            return Kneels(27 - 2 * breath - 10 * up + 3 * drops, 28 - 42 * up + 10 * drops + shakes, 11.8f - 0.8f * breath - 1.2f * up + 0.8f * drops, 3.2f - 3.5f * up + 1.2f * drops);
        }

        // Up again: a hand's breadth higher on the haft and his head up; the knees straightened, pushing on it; stood, the
        // hammer still before him; and only then the hammer hauled back to where it lies.
        public const int RiseFrames = 16;
        // Stood with the hammer still before him from this frame on: he waits there until he is let go.
        public const int RiseStood = 10;
        public const float RiseSeconds = 0.075f, RiseTakesUp = 0.045f;

        static Pose RisePose(int frame)
        {
            var hangs = Kneels(27, 28, 11.8f, 3.2f);
            var looks = Kneels(10, -12, 11.5f, -0.5f);
            looks.Bend.PlantX = StuckX - 2;
            looks.Angle = -430;
            var pushes = Bends(0, 2, -432, new Bend { Sink = 7, Hip = -4, Bow = 24, HeadX = 2, Nod = -14, HeelA = 30, Elbow = 1.2f, Plant = 1, PlantX = StuckX - 2 }, -7, 6, together: 1);
            var stood = Bends(0, 2, -436, new Bend { Sink = 1.5f, Hip = -1, Bow = 7, HeadX = 2, Nod = -5, HeelA = 14, Elbow = 0.4f, Plant = 1, PlantX = StuckX - 4 }, StandA, StandB, together: 1);
            if (frame <= RiseStood)
                return Keys(frame / (float)RiseStood, (0, hangs), (0.32f, looks), (0.45f, looks), (0.72f, pushes), (1, stood));
            var hauls = Bends(5, 1, -466, new Bend { Sink = 2.5f, Hip = -2, Bow = -3, HeadX = 1, Nod = -3, HeelA = 6, Elbow = 1 }, StandA, StandB, together: 0.8f, fore: 0.6f);
            return Keys((frame - RiseStood) / (float)(RiseFrames - RiseStood), (0, stood), (0.45f, hauls), (1, StandsAt(RestAngle - 360)));
        }

        // Which of these is seen so long after he went down; up: how far he is on the way up (under nothing: not yet).
        // lay: he was down already.
        public static (KnightPose, int) WornAt(float since, float up, bool lay = false)
        {
            if (up >= 0) return (KnightPose.Rise, Math.Min(RiseFrames - 1, (int)(up * RiseFrames)));
            float falls = lay ? 0 : BrokenFall * BrokenSeconds;
            return (KnightPose.Broken, since < falls ? (int)(since / BrokenSeconds) : BrokenFall + (int)((since - falls) / HangSeconds) % BrokenHangs);
        }

        // ---- The end: staggered back with his head thrown up, the hammer flung ahead to catch himself on; the right knee
        // comes down and that shoulder with it, the other hand slips off. The leg goes out from under him and the helm sinks
        // between his shoulders; the elbow gives bit by bit and the haft leans over with him; then all of him at once. The
        // last hand lets go, and the haft comes down after him with the head where it stood. ----

        public const int FallFrames = 34;
        // The frames his knee and then the rest of him come down on.
        public const int FallKneels = 13, FallSlumps = 26;
        // After he is down the haft still comes over: as long as that takes he lies less long after it.
        public const float FallHaft = (FallFrames - 1 - FallSlumps) * 0.05f - 0.05f;

        public static float FallSeconds(int frame) => frame < FallKneels ? 0.07f : frame == FallKneels ? 0.14f : frame < FallSlumps - 2 ? 0.082f : frame < FallSlumps ? 0.04f : 0.05f;

        static Pose FallPose(int frame)
        {
            const float X = 32;
            var knee = Bends(0, 2, -412, new Bend { Sink = 11.5f, Hip = -2, Bow = 16, Roll = 9, HeadY = 1, Nod = 8, Twist = -2, HeelA = 62, Elbow = 0.5f, Plant = 1, PlantX = X, LooseB = 0.25f, BX = 5, BY = 19 }, -9, 6, together: 1);
            if (frame <= FallKneels)
                return Keys(frame / (float)FallKneels,
                    (0, StandsAt(RestAngle - 360)),
                    (0.28f, Bends(5, -1, -500, new Bend { Sink = 2, Hip = -4, Bow = -17, Roll = -3, HeadX = -3, Nod = -30, Twist = 4, Tuck = 0.5f, Elbow = 1.2f, HeelA = 0 }, StandA - 4, StandB)),
                    (0.5f, Bends(5, 4, -450, new Bend { Sink = 4, Hip = 0, Bow = 4, HeadX = 0, Nod = -6, HeelA = 26, Elbow = 0.5f }, StandA - 3, StandB + 2, together: 0.85f, fore: 0.6f)),
                    (0.72f, Bends(0, 3, -410, new Bend { Sink = 6, Hip = 0, Bow = 15, HeadX = 1, HeelA = 44, Elbow = 0.4f, Plant = 1, PlantX = X }, StandA - 3, StandB + 2, together: 1)),
                    (1, knee));
            // The leg gone from under him, one hand on the haft.
            var gives = Bends(0, 2, -408, new Bend { Sink = 14.5f, Hip = -4, Bow = 25, Roll = 15, HeadX = 2, HeadY = 6, Nod = 34, Twist = -3, HeelA = 80, Elbow = 0.3f, Plant = 1, PlantX = X, LooseB = 1, BX = 6, BY = 19 }, -16, 8, together: 1);
            var bends = Bends(0, 2, -396, new Bend { Sink = 15, Hip = -4, Bow = 40, Roll = 25, HeadX = 2.5f, HeadY = 7.5f, Nod = 42, Twist = -3.5f, HeelA = 85, Elbow = 1.6f, Plant = 1, PlantX = X, LooseB = 1, BX = 7, BY = 19 }, -18, 9, together: 1);
            var down = Bends(0, 2, -386, new Bend { Sink = 16, Hip = -5, Bow = 79, Roll = 74, HeadX = 2, HeadY = 6, Nod = 22, Twist = -3, HeelA = 88, Plant = 1, PlantX = X, LooseA = 1, AX = 13, AY = 10, LooseB = 1, BX = 17, BY = 5 }, -20, 9, together: 1);
            var haft = down;
            haft.Angle = -361;
            haft.Bend.Sink = 16.5f;
            haft.Bend.Bow = 82;
            if (frame < FallSlumps - 2)
                return Keys((frame - FallKneels) / (float)(FallSlumps - 2 - FallKneels), (0, knee), (0.42f, gives), (0.55f, gives), (1, bends));
            if (frame <= FallSlumps)
            {
                float u = (frame - (FallSlumps - 3)) / 3f;
                return Lerp(bends, down, u * u);
            }
            // The haft by itself, faster and faster, and a hop where it lands.
            float over = (frame - FallSlumps) / (float)(FallFrames - 1 - FallSlumps - 2);
            var p = Lerp(down, haft, Math.Min(1, over * over));
            if (frame == FallFrames - 2) p.Angle -= 4;
            return p;
        }
    }
}
