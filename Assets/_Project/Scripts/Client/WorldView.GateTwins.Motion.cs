using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // How the twins get from one place, side and pose to the next (Docs/BossMotion.md 4절; the poses are in
    // Art/GateTwinsArt.Motion.cs).
    sealed partial class WorldView
    {
        sealed class TwinMotion : BossMotion
        {
            // On its way over the floor; which foot is ahead, how far through its step it is (0 to 1), when it last moved
            // and when it stopped.
            public bool Going;
            public int Foot;
            public float Step, WentAt = -99, StoppedAt = -99;
            // When it last struck (it breathes faster after), and the frame drawn last, one between two poses too.
            public float StruckAt = -99;
            public int Drawn;
            // A turn on the spot: the stage of it (GateTwinsArt.TurnFrame) or -1, and since when.
            public int Stage = -1;
            public float StageAt;
            // Where it means to face, and since when.
            public int Goal = -1;
            public float GoalAt;
        }

        // A slide of Frost and a leap of Ember last as long as the ones the rules move them by (World.BossTwin.Glass.cs).
        const float TwinFrostStep = 0.32f, TwinEmberStep = 0.4f, TwinStepTiles = 2.4f;
        const float TwinPants = 2.5f, TwinFlinchEvery = 1.6f, TwinMeans = 0.12f;

        // The frame of its walk to draw now, or -1 when it stands: a step begun as it sets off, one foot and then the other
        // while it goes on (a slide of Frost has both of them in it, so it goes on with the same), and once it stops the frames it comes to rest in.
        static int TwinWalks(Body body, TwinMotion m, bool ember, bool inTime)
        {
            float now = Time.time, dt = Time.deltaTime;
            float speed = dt > 0 ? Vector3.Distance(body.Position, body.LastPosition) / dt : 0;
            // Set down somewhere else at once: that was no step.
            if (speed > 40) speed = 0;
            if (m.Going ? speed > 0.4f : speed > 1.2f) m.WentAt = now;
            bool going = now - m.WentAt < 0.05f;
            if (going)
            {
                if (!m.Going) (m.Foot, m.Step) = (1 - m.Foot, 0);
                float whole = 1 / (ember ? TwinEmberStep : TwinFrostStep);
                m.Step += dt * (inTime ? whole : Mathf.Clamp(speed / TwinStepTiles, whole * 0.45f, whole * 1.15f));
                if (m.Step >= 1) (m.Foot, m.Step) = (ember ? 1 - m.Foot : m.Foot, m.Step - 1);
            }
            else if (m.Going) m.StoppedAt = now;
            m.Going = going;
            int first = m.Foot * GateTwinsArt.StepFrames;
            if (going) return first + Mathf.Min(GateTwinsArt.StepGoes - 1, Mathf.FloorToInt(m.Step * GateTwinsArt.StepGoes));
            int rest = GateTwinsArt.StepGoes + Mathf.FloorToInt((now - m.StoppedAt) / GateTwinsArt.SettleSeconds);
            return rest < GateTwinsArt.StepFrames ? first + rest : -1;
        }

        // In its stride a knight keeps the way its body faces until a foot comes down (one view for each moment it is down);
        // only for the other way round altogether does it not wait, and for what it means but a moment it does not turn at
        // all. Until then it is the helm that looks there.
        static int TwinStrides(TwinMotion m, int goal, int walk, bool ember)
        {
            m.Stage = -1;
            int k = walk % GateTwinsArt.StepFrames;
            if (goal != m.Goal) (m.Goal, m.GoalAt) = (goal, Time.time);
            bool plants = (ember ? k < 2 || k == 4 : k < 3) && Time.time - m.GoalAt > TwinMeans;
            return plants || ViewsApart(m.Shown < 0 ? goal : m.Shown, goal) > 2 ? TurnTo(m, goal, 1) : m.Shown;
        }

        // Where the helm looks from the body drawn: a view further from the eye (1), nearer (-1), or the way the body does.
        static int TwinLooksAside(TwinMotion m, int goal)
        {
            int by = m.Shown < 0 ? 0 : ViewsBetween(m.Shown, goal);
            return by == 0 ? 0 : by > 0 != BossSectors[m.Shown].Item2 ? 1 : -1;
        }

        // The frame of its turn on the spot, or -1 when it faces where it means to: the helm first, then a heel, the foot
        // round through each view between, and down; the sword and the cape last. What only flickered to the side turns
        // the helm and no more.
        static int TwinTurns(TwinMotion m, int goal, bool ember)
        {
            float now = Time.time, heavy = ember ? 1.3f : 1;
            if (m.Shown < 0) m.Shown = goal;
            int by = ViewsBetween(m.Shown, goal);
            if (m.Stage < 0)
            {
                if (by == 0) return -1;
                (m.Stage, m.StageAt) = (0, now);
            }
            float spent = now - m.StageAt;
            void Next(int stage) => (m.Stage, m.StageAt) = (stage, now);
            void Round()
            {
                if (by != 0) m.Shown = (m.Shown + (by > 0 ? 1 : 7)) % 8;
                Next(m.Shown == goal ? 3 : 2);
            }
            switch (m.Stage)
            {
                case 0:
                    if (by == 0) m.Stage = -1;
                    else if (spent >= 0.1f * heavy) Next(1);
                    break;
                case 1:
                    if (spent >= 0.05f * heavy) Round();
                    break;
                case 2:
                    if (spent >= 0.065f * heavy) Round();
                    break;
                case 3:
                    if (by != 0 && spent >= 0.04f) Round();
                    else if (spent >= 0.06f * heavy) Next(4);
                    break;
                case 4:
                    if (by != 0 && spent >= 0.04f) Round();
                    else if (spent >= 0.09f * heavy) Next(5);
                    break;
                default:
                    if (by != 0) Next(0);
                    else if (spent >= 0.11f * heavy) m.Stage = -1;
                    break;
            }
            return m.Stage < 0 ? -1 : GateTwinsArt.TurnFrame(m.Stage < 3 ? TwinLooksAside(m, goal) : 0, m.Stage);
        }

        // Whether a frame of its walk comes after another by itself.
        static bool TwinStepsOn(int last, int frame)
        {
            const int step = GateTwinsArt.StepFrames, goes = GateTwinsArt.StepGoes;
            if (last / step != frame / step || frame < last) return last % step >= goes - 2 && last % step < goes && frame % step < 2;
            return (frame % step < goes || last % step >= goes - 2);
        }

        // The light of the third phase is the second's in the frames that go by at once, so there are not so many to keep.
        static int TwinPhase(GateTwinsPose pose, int frame, int phase)
        {
            if (frame >= GateTwinsArt.JointBase) return phase;
            if (pose == GateTwinsPose.Broken && frame >= GateTwinsArt.BrokenFall + GateTwinsArt.BrokenBreath) return 2;
            return pose == GateTwinsPose.Turn || pose == GateTwinsPose.Wince || pose == GateTwinsPose.Walk && frame >= GateTwinsArt.WalkFrames ? Mathf.Min(2, phase) : phase;
        }

        // The two over each other: Frost, the slighter, is drawn before Ember, or there is only Ember's cape to be seen.
        // Called for each of them every frame, so it holds whichever was placed last.
        void TwinsOverlap(Body body, bool ember)
        {
            Body other = null;
            foreach (var b in _others.Values)
                if (b.Kind == BodyKind.Boss && b.Id == (ember ? FrostId : EmberId)) other = b;
            if (other == null) return;
            var (frost, fire) = ember ? (other, body) : (body, other);
            float aside = Mathf.Abs(frost.Position.x - fire.Position.x), up = frost.Position.y - fire.Position.y;
            if (aside > 1.8f || up < 0 || up > 1) return;
            int order = FootOrder(fire.Position.y) + 2;
            frost.Shape.sortingOrder = order;
            frost.Glow.sortingOrder = order + 1;
        }

        // The frame between two poses it is on its way through, or the pose's own. winds: seconds left of a wind-up.
        static int TwinJoint(TwinMotion m, GateTwinsPose pose, int frame, float winds, bool ember)
        {
            var last = (GateTwinsPose)Mathf.Max(0, m.Pose);
            int count = GateTwinsArt.FramesOf(pose), strike = GateTwinsArt.StrikeFrame(pose);
            bool loops = pose == GateTwinsPose.Idle || pose == GateTwinsPose.Slide || pose == GateTwinsPose.VowTurn || pose == GateTwinsPose.Broken || pose == GateTwinsPose.Roar
                || pose == GateTwinsPose.Asleep || pose == GateTwinsPose.Enter || pose == GateTwinsPose.Downed || pose == GateTwinsPose.Turn;
            bool own = pose == GateTwinsPose.Enter || pose == GateTwinsPose.Revive || pose == GateTwinsPose.Asleep;
            bool swings = !own && strike > 0 && frame <= strike;
            bool runsOn = m.Pose < 0 || own || swings
                || last == pose && (pose == GateTwinsPose.Walk ? TwinStepsOn(m.Frame, frame) : loops || frame >= m.Frame)
                || last == GateTwinsPose.Slide && pose == GateTwinsPose.RushSlide && frame <= strike + 1
                || pose == GateTwinsPose.Slide && last == GateTwinsPose.RushSlide
                || pose == GateTwinsPose.VowTurn && last == GateTwinsPose.VowCross && m.Frame > GateTwinsArt.FramesOf(last) * 3 / 4;
            // What it leaves and comes to is told in a few frames only, so there are not too many pictures to keep.
            int Near(GateTwinsPose p, int f)
            {
                switch (p)
                {
                    case GateTwinsPose.Idle: return f < GateTwinsArt.BreathFrames ? f / 4 * 4 : GateTwinsArt.BreathFrames + (f - GateTwinsArt.BreathFrames) / 3 * 3;
                    case GateTwinsPose.Slide: return 0;
                    case GateTwinsPose.VowTurn: return f / 4 * 4;
                    case GateTwinsPose.Walk: return f % GateTwinsArt.StepFrames < GateTwinsArt.StepGoes ? f / GateTwinsArt.StepFrames * GateTwinsArt.StepFrames + f % GateTwinsArt.StepFrames / 3 * 3 : f;
                    case GateTwinsPose.Roar: return f < GateTwinsArt.RoarRise ? f / 3 * 3 : GateTwinsArt.RoarRise;
                    case GateTwinsPose.Broken: return f < GateTwinsArt.BrokenFall ? f : f < GateTwinsArt.BrokenFall + GateTwinsArt.BrokenBreath ? GateTwinsArt.BrokenFall : f;
                    case GateTwinsPose.Downed: return f / 16 * 16;
                    default: return f;
                }
            }
            int at = m.Joints > 0 ? m.Drawn : Near(last, m.Frame), to = frame;
            if (!runsOn)
            {
                // By the time it is through it is a little further on.
                if (pose == GateTwinsPose.Idle) to = Near(pose, (frame + 1) % count);
                else if (pose == GateTwinsPose.Walk)
                {
                    int first = frame / GateTwinsArt.StepFrames * GateTwinsArt.StepFrames, k = frame - first;
                    to = first + (k < GateTwinsArt.StepGoes - 1 ? Mathf.Min(GateTwinsArt.StepGoes - 1, k / 2 * 2 + 2) : Mathf.Min(GateTwinsArt.StepFrames - 1, Mathf.Max(k, GateTwinsArt.StepGoes) + 1));
                }
                else if (loops) to = Near(pose, frame);
                else if (winds > 0)
                {
                    // A wind-up goes on meanwhile: to where that will be when the last of the frames between is over.
                    int half = frame + (count - frame) / 2;
                    float takes = Mathf.Min(GateTwinsArt.JointsBetween(last, at, pose, half, ember) * JointSeconds, winds * 0.6f);
                    to = Mathf.Min(count - 1, (frame + Mathf.RoundToInt((count - frame) * takes / winds)) / 2 * 2);
                }
            }
            int step = JointStep(m, (int)pose, frame, runsOn, at, to, (a, b, c, d) => GateTwinsArt.JointsBetween((GateTwinsPose)a, b, (GateTwinsPose)c, d, ember));
            if (!runsOn && m.Joints > 0)
            {
                // Struck, it is thrown at once; and a blow never waits for it.
                if (pose == GateTwinsPose.Wince || pose == GateTwinsPose.Broken) m.Joints = Mathf.Min(m.Joints, 1);
                if (winds > 0) m.Joints = Mathf.Min(m.Joints, Mathf.FloorToInt(winds * 0.6f / JointSeconds));
                if (m.Joints == 0) step = 0;
            }
            if (swings) m.Joints = step = 0;
            return m.Drawn = step == 0 ? frame : GateTwinsArt.JointFrame((GateTwinsPose)m.From, m.FromFrame, (GateTwinsPose)m.To, m.ToFrame, step, m.Joints);
        }
    }
}
