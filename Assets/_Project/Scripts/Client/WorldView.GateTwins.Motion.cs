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
        }

        // A slide of Frost and a leap of Ember last as long as the ones the rules move them by (World.BossTwin.Glass.cs).
        const float TwinFrostStep = 0.32f, TwinEmberStep = 0.4f, TwinStepTiles = 2.2f;
        const float TwinPants = 2.5f, TwinFlinchEvery = 1.6f;

        // The frame of its walk to draw now, or -1 when it stands: a step begun as it sets off, one foot and then the other
        // while it goes on, and once it stops the frames it comes to rest in.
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
                m.Step += dt * (inTime ? whole : Mathf.Clamp(speed / TwinStepTiles, whole * 0.55f, whole * 1.15f));
                if (m.Step >= 1) (m.Foot, m.Step) = (1 - m.Foot, m.Step - 1);
            }
            else if (m.Going) m.StoppedAt = now;
            m.Going = going;
            int first = m.Foot * GateTwinsArt.StepFrames;
            if (going) return first + Mathf.Min(GateTwinsArt.StepGoes - 1, Mathf.FloorToInt(m.Step * GateTwinsArt.StepGoes));
            int rest = GateTwinsArt.StepGoes + Mathf.FloorToInt((now - m.StoppedAt) / GateTwinsArt.SettleSeconds);
            return rest < GateTwinsArt.StepFrames ? first + rest : -1;
        }

        // Whether a frame of its walk comes after another by itself.
        static bool TwinStepsOn(int last, int frame)
        {
            const int step = GateTwinsArt.StepFrames, goes = GateTwinsArt.StepGoes;
            if (last / step != frame / step) return last % step >= goes - 2 && last % step < goes && frame % step < 2;
            return frame >= last && (frame % step < goes || last % step >= goes - 2);
        }

        // The frame between two poses it is on its way through, or the pose's own. winds: seconds left of a wind-up.
        static int TwinJoint(TwinMotion m, GateTwinsPose pose, int frame, float winds, bool ember)
        {
            var last = (GateTwinsPose)Mathf.Max(0, m.Pose);
            int count = GateTwinsArt.FramesOf(pose), strike = GateTwinsArt.StrikeFrame(pose);
            bool loops = pose == GateTwinsPose.Idle || pose == GateTwinsPose.Slide || pose == GateTwinsPose.VowTurn || pose == GateTwinsPose.Broken || pose == GateTwinsPose.Roar
                || pose == GateTwinsPose.Asleep || pose == GateTwinsPose.Enter || pose == GateTwinsPose.Downed;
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
                    case GateTwinsPose.Idle: return f / 5 * 5;
                    case GateTwinsPose.Slide: return 0;
                    case GateTwinsPose.VowTurn: return f / 4 * 4;
                    case GateTwinsPose.Walk: return f % GateTwinsArt.StepFrames < GateTwinsArt.StepGoes ? f / GateTwinsArt.StepFrames * GateTwinsArt.StepFrames + f % GateTwinsArt.StepFrames / 3 * 3 : f;
                    case GateTwinsPose.Roar: return f < GateTwinsArt.RoarRise ? f / 3 * 3 : GateTwinsArt.RoarRise;
                    case GateTwinsPose.Broken: return f < GateTwinsArt.BrokenFall ? f : GateTwinsArt.BrokenFall;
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
