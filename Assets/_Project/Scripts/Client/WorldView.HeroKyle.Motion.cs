using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- How Kyle moves from one picture to the next (Docs/BossMotion.md): a man, light on his feet and upright. He turns
    // to a stroke while he winds it up and not as it falls, steps on planted feet ahead, back and to the side, rolls as
    // far as he has come and no farther, and while he waits changes his grip. The pictures between two poses are
    // HeroKyleArt.Motion.cs; what he does when is WorldView.HeroKyle.cs. ----
    sealed partial class WorldView
    {
        const float KyleBreath = 1.9f;
        // The least between two changes of his grip.
        const float KyleHabitEvery = 4.5f;

        sealed class KyleMotion : BossMotion
        {
            // How far round his two feet are in a walk (one a whole round, less when he goes back), and whether it is to the side.
            public float Round = 0.5f;
            public bool Aside;
            // The way he turns on the spot, and since when.
            public bool TurnsRight;
            public float StepsAt;
            public float Ahead, Across;
            public float GripAt = -99;
            // Since when he has been walking and since when he has stood again, when bits last flew off him, and where the mark of
            // the way you roll is (from his feet).
            public float WalksAt = -99, HaltAt = -99, SparkedAt = -99, MarkedAt = -99;
            public Vector3? Mark;
            // The roll: since when, from where to where, how far through it he is (0 to 1), and since when he is there.
            public bool Rolls, RollLeft;
            public float RollAt, RollShare, ThereAt;
            public Vector3 RollFrom, RollTo;
        }

        // What he does now, before it is known how he comes to it.
        struct KyleAct
        {
            public KylePose Pose;
            public int Frame;
            // The view to come to, and how long he has for it (seconds).
            public int Goal;
            public float Left;
            // Faced at once: the stroke falls where its mark is, whatever way he looked before.
            public bool Snaps;
            // Shown as it is, with no frame drawn on the way: the swing of a blow and what follows it.
            public bool Held;
            // Its frames go round.
            public bool Loops;
        }

        // The floor he covers told to his feet: ahead or back, or to the side when that is more of it.
        static void KyleWalks(Body body, KyleMotion m, ref KyleAct act)
        {
            var by = body.Position - body.LastPosition;
            float looks = Mathf.Max(0, m.Shown) * Mathf.PI / 4;
            var (view, turned) = BossSectors[Mathf.Max(0, m.Shown)];
            float ahead = by.x * Mathf.Cos(looks) + by.y * Mathf.Sin(looks), across = by.x * Mathf.Sin(looks) - by.y * Mathf.Cos(looks);
            // The picture is turned over, and his right with it.
            if (turned) across = -across;
            bool begins = m.Pose != (int)KylePose.Walk && m.Pose != (int)KylePose.Sidle;
            if (begins) (m.Round, m.Ahead, m.Across, m.WalksAt) = (0.5f, 0, 0, Time.time);
            float fade = Mathf.Clamp01(Time.deltaTime / 0.12f);
            m.Ahead += (ahead - m.Ahead) * (begins ? 1 : fade);
            m.Across += (across - m.Across) * (begins ? 1 : fade);
            float a = Mathf.Abs(m.Ahead), s = Mathf.Abs(m.Across);
            m.Aside = begins ? s > a : m.Aside ? s * 1.35f > a : s > a * 1.35f;
            m.Round += (m.Aside ? across : ahead) / HeroKyleArt.StrideTiles(view, m.Aside);
            act.Pose = m.Aside ? KylePose.Sidle : KylePose.Walk;
            int frames = m.Aside ? HeroKyleArt.FramesOf(act.Pose) : HeroKyleArt.WalkFrames;
            act.Frame = Mathf.FloorToInt(Mathf.Repeat(m.Round, 1) * frames) % frames;
            // He sets off chest first and is upright again within two steps.
            float off = Time.time - m.WalksAt;
            if (!m.Aside && m.Ahead > 0) act.Frame += off < 0.24f ? 2 * frames : off < 0.36f ? frames : 0;
            act.Loops = true;
        }

        // Waiting: his breath, a blow felt, and now and then his grip changed.
        static void KyleWaits(Body body, KyleMotion m, bool atEase, ref KyleAct act)
        {
            act.Pose = KylePose.Idle;
            act.Loops = true;
            float now = Time.time, breath = Breathes(m, true, KyleBreath);
            if (atEase && now - m.GripAt > KyleHabitEvery && breath % 1 > 0.35f && breath % 1 < 0.6f) m.GripAt = now;
            float grip = (now - m.GripAt) / HeroKyleArt.HabitSeconds;
            if (atEase && grip < 1)
            {
                act.Pose = KylePose.Regrip;
                act.Frame = Mathf.Min(HeroKyleArt.HabitFrames - 1, Mathf.FloorToInt(grip * HeroKyleArt.HabitFrames));
                act.Loops = false;
            }
            else act.Frame = Mathf.FloorToInt(breath * HeroKyleArt.BreathFrames) % HeroKyleArt.FramesOf(KylePose.Idle);
            // Out of a walk: caught on the front knee, the rear foot drawn up after it.
            if (m.Pose == (int)KylePose.Walk && m.Ahead > 0 && now - m.WalksAt > 0.2f) m.HaltAt = now;
            int halt = Mathf.FloorToInt((now - m.HaltAt) / HeroKyleArt.HaltSeconds);
            if (halt < HeroKyleArt.HaltFrames) (act.Pose, act.Frame, act.Loops) = (KylePose.Halt, halt, false);
            int jolt = Mathf.FloorToInt(SinceFlinch(m, body, 0.9f) / HeroKyleArt.JoltSeconds);
            if (jolt < HeroKyleArt.JoltFrames) (act.Pose, act.Frame, act.Loops) = (KylePose.Jolt, jolt, false);
        }

        // The view he is drawn in, turned to the one meant through those between.
        static int KyleTurns(KyleMotion m, ref KyleAct act)
        {
            if (act.Snaps)
            {
                m.Shown = act.Goal;
                m.TurningSince = -1;
                return m.Shown;
            }
            int shown = TurnTo(m, act.Goal, act.Left);
            // On the spot he turns on his feet.
            if ((act.Pose == KylePose.Idle || act.Pose == KylePose.Regrip) && (m.TurningSince >= 0 || Time.time < m.TurnsOn))
            {
                // To his right or his left (a picture turned over, the other way about), and whether his head can be seen to lead.
                var (view, turned) = BossSectors[shown];
                float round = Mathf.Repeat(act.Goal - shown + 4, 8) - 4;
                if (Mathf.Abs(round) > 0.5f) m.TurnsRight = round < 0 != turned;
                bool leads = view == BossView.Front ? !m.TurnsRight : view != BossView.Back || m.TurnsRight;
                int kind = (m.TurnsRight ? 0 : 1) + (leads ? 0 : 2);
                (act.Pose, act.Frame, act.Loops) = (KylePose.Step, kind * HeroKyleArt.StepFrames + Mathf.FloorToInt((Time.time - m.StepsAt) / (TurnSeconds / 2)) % HeroKyleArt.StepFrames, true);
            }
            else m.StepsAt = Time.time;
            return shown;
        }

        // The frame between the last pose and this one to draw now; 0: this one's own.
        static int KyleJoint(KyleMotion m, in KyleAct act)
        {
            bool same = m.Pose == (int)act.Pose;
            if (act.Held)
            {
                m.Joints = 0;
                (m.Pose, m.Frame) = ((int)act.Pose, act.Frame);
                return 0;
            }
            bool runsOn = same && (act.Loops || act.Frame >= m.Frame);
            float left = act.Left;
            int Many(int from, int at, int to, int there) =>
                Mathf.Min(HeroKyleArt.JointsBetween((KylePose)from, at, (KylePose)to, there), Mathf.Max(0, Mathf.FloorToInt(left / JointSeconds * 0.6f)));
            int leaves = m.Frame, comes = act.Frame;
            if (!runsOn && m.Pose >= 0)
            {
                // Few to keep: a breath is much like another.
                leaves = (KylePose)m.Pose switch
                {
                    KylePose.Idle => 0,
                    KylePose.Roar => HeroKyleArt.RoarFrom,
                    KylePose.Walk or KylePose.Sidle or KylePose.Spent or KylePose.Broken => m.Frame / 2 * 2,
                    _ => m.Frame,
                };
                int frames = HeroKyleArt.FramesOf(act.Pose);
                if (act.Pose == KylePose.Idle) comes = 0;
                // (Already on his way down.)
                else if (act.Pose == KylePose.Roll) comes = Mathf.Max(comes, HeroKyleArt.RollGoes - 1);
                else if (!act.Loops && left < 2)
                {
                    // A wind-up goes on meanwhile: to where it will be by then.
                    int many = Many(m.Pose, leaves, (int)act.Pose, comes);
                    comes = Mathf.Min(frames - 1, (comes + Mathf.RoundToInt((frames - 1 - comes) * Mathf.Clamp01((many + 1) * JointSeconds / Mathf.Max(0.05f, left))) + 1) / 2 * 2);
                }
            }
            return JointStep(m, (int)act.Pose, act.Frame, runsOn, leaves, comes, Many);
        }

        // ---- The roll ----

        // Off to a spot: over his shoulder to the side it is on; one straight up or down the screen, to the side he looks.
        void KyleSteps(Body body, Vector3 spot)
        {
            var way = spot - body.Position;
            if (way.magnitude < 0.6f) return;
            var m = MotionOf<KyleMotion>(body);
            (m.Rolls, m.RollAt, m.RollShare, m.ThereAt) = (true, Time.time, 0, -1);
            (m.RollFrom, m.RollTo) = (body.Position, spot);
            m.RollLeft = way.x < 0;
            if (Mathf.Abs(way.x) < 0.35f * Mathf.Abs(way.y) && m.Shown >= 0 && m.Shown != 2 && m.Shown != 6) m.RollLeft = m.Shown >= 3 && m.Shown <= 5;
            KyleRolls++;
            Hear(Sound.Roll, body.Position, 0.8f);
            Kick(body.Position, -way.normalized + new Vector3(0, 0.4f, 0), new Color(0.62f, 0.76f, 0.46f), 5);
        }

        // How much of the roll is the crouch before he leaves and the rise once he is there (of the whole), and how long the rise takes.
        const float KyleCrouch = 0.16f, KyleRises = 0.84f, KyleRiseSeconds = 0.13f;

        // Rolling, as far as he has come (the body on the screen leaves a little after the word of it, and arrives after
        // it); not while a stroke is on its landing.
        bool KyleRollPose(Body body, KyleMotion m, ref KyleAct act)
        {
            if (!m.Rolls) return false;
            float now = Time.time;
            foreach (var stroke in _kyleStrokes)
            {
                if (stroke.Lands <= now && now - stroke.Lands < 0.1f) return false;
                if (stroke.Lands > now && stroke.Lands - now < 0.13f) m.Rolls = false;
            }
            if (!m.Rolls) return false;
            float since = now - m.RollAt;
            var way = m.RollTo - m.RollFrom;
            float come = Mathf.Clamp01(Vector3.Dot(body.Position - m.RollFrom, way) / Mathf.Max(0.01f, way.sqrMagnitude));
            if (m.ThereAt < 0 && (come > 0.96f || since > 0.65f)) m.ThereAt = now;
            float share = come < 0.02f ? KyleCrouch * Mathf.Clamp01(since / 0.14f) : KyleCrouch + (KyleRises - KyleCrouch) * come;
            if (m.ThereAt >= 0) share = KyleRises + (1 - KyleRises) * (now - m.ThereAt) / KyleRiseSeconds;
            // No faster than he can turn over.
            m.RollShare = Mathf.Max(m.RollShare, Mathf.Min(share, m.RollShare + Time.deltaTime / 0.24f));
            if (m.RollShare >= 1)
            {
                m.Rolls = false;
                return false;
            }
            act.Pose = KylePose.Roll;
            act.Frame = Mathf.Min(HeroKyleArt.RollFrames - 1, Mathf.FloorToInt(m.RollShare * HeroKyleArt.RollFrames));
            act.Goal = m.RollLeft ? 4 : 0;
            act.Left = 0.1f;
            // Only the side view shows him turn over.
            act.Snaps = act.Frame >= HeroKyleArt.RollGoes;
            act.Held = act.Snaps;
            return true;
        }

        // ---- He yields: from whatever he was at into the end of it ----

        KylePose _kyleFellFrom;
        int _kyleFellFrame, _kyleFellJoints;
        // How far under his middle his feet stand.
        float _kyleFeet;

        void KyleYieldsFrom(int id)
        {
            var m = MotionLeft<KyleMotion>(id);
            _kyleFellJoints = 0;
            if (m == null || m.Pose < 0) return;
            (_kyleFellFrom, _kyleFellFrame) = ((KylePose)m.Pose, m.Frame);
            _kyleFellJoints = Mathf.Min(3, HeroKyleArt.JointsBetween(_kyleFellFrom, _kyleFellFrame, KylePose.Yield, 0));
            _bossMotions.Remove(id);
        }

        // Drawn on the way into it; false once he is there.
        bool KyleFallJoint(Fall fall)
        {
            int step = 1 + Mathf.FloorToInt((Time.time - fall.Since) / JointSeconds);
            if (step > _kyleFellJoints) return false;
            var (view, from, at, joints) = (fall.View, _kyleFellFrom, _kyleFellFrame, _kyleFellJoints);
            fall.Renderer.sprite = Sprites.Get($"kyle/{view}/J/{from}/{at}/{KylePose.Yield}/0/{step}of{joints}/1", () => HeroKyleArt.DrawBetween(view, from, at, KylePose.Yield, 0, step, joints, 1), KylePivot);
            return true;
        }

        static readonly Vector2 KylePivot = new Vector2(0.5f, HeroKyleArt.Floor / (float)HeroKyleArt.Height);
    }
}
