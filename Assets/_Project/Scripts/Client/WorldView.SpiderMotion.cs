using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- How the silk mother goes from one thing to the next when no attack of hers asks for it (SpiderArt.Living.cs): she
    // sets off and comes to a stop, turns on the spot from the head back, flinches from the side a blow came from, and is
    // on her feet again as her stun ends. ----
    sealed partial class WorldView
    {
        // What she was doing a frame ago (Docs/BossMotion.md).
        sealed class SpiderMotion : BossMotion
        {
            public int Id, Phase = 1;
            public float StruckAt = -99, Feet, Strode, Walked;
            // When she last came to a stop out of a walk.
            public float HaltedAt = -99;
            // A turn on the spot: setting out (1), a view further (2) and coming to rest (3); which way, since when, which
            // half of her legs steps, and whether the next view is already shown.
            public int Turning, TurnsBy;
            public float TurnSince;
            public bool TurnSecond, TurnShown;
            // The side a blow was last taken on (1: her right, -1: her left), and when that was.
            public int HurtSide = 1;
            public float HurtSideAt = -99;
            // How long she is stunned for, how far up again she has come since, and when she was last down.
            public float StunFor = World.StunSeconds, DownAt = -99;
            public int Up = -1;
        }

        // How long each frame of these is shown.
        const float SpiderTurnSeconds = 0.03f, SpiderTurnStops = 0.04f, SpiderHaltSeconds = 0.04f, SpiderFlinchSeconds = 0.038f, SpiderRiseSeconds = 0.05f;
        // A view of a turn made while walking, whose steps are her walk's own.
        const float SpiderWalkTurns = 0.1f;

        // Turning where she stands: the frame of it, and m.Shown gone on to the next view as it comes to it; false when she
        // stands as she means to.
        static bool SpiderTurns(SpiderMotion m, int goal, ref SpiderPose pose, ref int frame)
        {
            float now = Time.time;
            int by = ViewsBetween(m.Shown, goal);
            if (m.Turning == 0)
            {
                if (by == 0) return false;
                (m.Turning, m.TurnsBy, m.TurnSince) = (1, by > 0 ? 1 : -1, now);
            }
            m.TurningSince = -1;
            int at = 0;
            while (true)
            {
                float since = now - m.TurnSince;
                if (m.Turning == 1)
                {
                    at = Mathf.FloorToInt(since / SpiderTurnSeconds);
                    if (at < SpiderArt.TurnSets) break;
                    NextView(SpiderArt.TurnSets * SpiderTurnSeconds);
                }
                else if (m.Turning == 2)
                {
                    at = Mathf.FloorToInt(since / SpiderTurnSeconds);
                    if (at >= SpiderArt.TurnSteps / 2 && !m.TurnShown) (m.Shown, m.TurnShown) = ((m.Shown + m.TurnsBy + 8) % 8, true);
                    if (at < SpiderArt.TurnSteps)
                    {
                        at += SpiderArt.TurnSets + (m.TurnSecond ? SpiderArt.TurnSteps : 0);
                        break;
                    }
                    by = ViewsBetween(m.Shown, goal);
                    if (by * m.TurnsBy > 0) NextView(SpiderArt.TurnSteps * SpiderTurnSeconds);
                    else (m.Turning, m.TurnSince) = (3, m.TurnSince + SpiderArt.TurnSteps * SpiderTurnSeconds);
                }
                else
                {
                    at = Mathf.FloorToInt(since / SpiderTurnStops);
                    if (at >= SpiderArt.TurnStops)
                    {
                        m.Turning = 0;
                        return ViewsBetween(m.Shown, goal) != 0 && SpiderTurns(m, goal, ref pose, ref frame);
                    }
                    at += SpiderArt.TurnSets + SpiderArt.TurnSteps * 2;
                    break;
                }
            }
            // Drawn for a turn to the right of the picture's own, and the other way after it.
            bool right = m.TurnsBy > 0 == BossSectors[m.Shown].Left;
            (pose, frame) = (SpiderPose.Turn, at + (right ? 0 : SpiderArt.TurnFrames));
            return true;

            // The halves of her legs in turn, so that the last view is always come to by the same.
            void NextView(float after) => (m.Turning, m.TurnSince, m.TurnShown, m.TurnSecond) = (2, m.TurnSince + after, false, Mathf.Abs(ViewsBetween(m.Shown, goal)) % 2 == 0);
        }

        // The frame of her walk for the floor she has covered, set off from where she stood.
        static (SpiderPose, int) SpiderStrides(SpiderMotion m)
        {
            bool walking = m.Pose == (int)SpiderPose.Walk || m.Pose == (int)SpiderPose.SetOff;
            if (!walking) m.Strode = 0;
            int frames = SpiderArt.FramesOf(SpiderPose.Walk), at = Mathf.FloorToInt(m.Strode * frames);
            return at < SpiderArt.SetOffFrames ? (SpiderPose.SetOff, at) : (SpiderPose.Walk, at % frames);
        }

        // The frame of a flinch: kept to the side it was taken on.
        int SpiderFlinches(SpiderMotion m, Body body, bool turned)
        {
            int at = Mathf.FloorToInt(SinceFlinch(m, body, 1.7f) / SpiderFlinchSeconds);
            if (at < 0 || at >= SpiderArt.FlinchFrames) return -1;
            if (m.HurtSideAt != m.FlinchAt) (m.HurtSide, m.HurtSideAt) = (SpiderStruckFrom(m, body), m.FlinchAt);
            return at + (m.HurtSide > 0 != turned ? 0 : SpiderArt.FlinchFrames);
        }

        // Which side of her the nearest player is on; from straight ahead or behind, the other than the last time.
        int SpiderStruckFrom(SpiderMotion m, Body body)
        {
            // This player's own body is kept apart from the others'.
            var near = _self == null ? new Vector3(99, 0, 0) : _self.Position - body.Position;
            foreach (var other in _others.Values)
                if (other.Kind == BodyKind.Player && (other.Position - body.Position).sqrMagnitude < near.sqrMagnitude) near = other.Position - body.Position;
            if (near.sqrMagnitude > 400) return -m.HurtSide;
            float faces = m.Shown * Mathf.PI / 4, right = near.x * Mathf.Sin(faces) - near.y * Mathf.Cos(faces);
            return Mathf.Abs(right) < 0.35f * near.magnitude ? -m.HurtSide : right > 0 ? 1 : -1;
        }

        // Stunned: down, trembling, and up again in the last of it; the rest of the getting up afterwards, if it was cut short.
        static bool SpiderStunned(SpiderMotion m, Body body, float since, ref SpiderPose pose, ref int frame)
        {
            const int lies = SpiderArt.BrokenDown + SpiderArt.BrokenLies;
            int rises = SpiderArt.FramesOf(SpiderPose.Broken) - lies;
            if (body.BossState != BossState.Stun)
            {
                // Which of her finishers was broken says how long she is down for.
                m.StunFor = body.BossAttack?.Id == "thread_drop" ? World.DropBrokenSeconds : body.BossAttack?.Id == "web_burst" ? World.WebBrokenSeconds : World.StunSeconds;
                if (m.DownAt < 0) return false;
                int up = m.Up + 1 + Mathf.FloorToInt((Time.time - m.DownAt) / SpiderRiseSeconds);
                if (body.BossState == BossState.Telegraph || up >= rises)
                {
                    m.DownAt = -99;
                    return false;
                }
                (pose, frame) = (SpiderPose.Broken, lies + up);
                return true;
            }
            float left = StaysDown(body, m.StunFor) ? -1 : since - (m.StunFor - rises * SpiderRiseSeconds);
            m.Up = left < 0 ? -1 : Mathf.Min(rises - 1, Mathf.FloorToInt(left / SpiderRiseSeconds));
            m.DownAt = Time.time;
            int down = Mathf.FloorToInt(since / 0.045f);
            (pose, frame) = (SpiderPose.Broken, m.Up >= 0 ? lies + m.Up : down < SpiderArt.BrokenDown ? down : SpiderArt.BrokenDown + Mathf.FloorToInt(Time.time * 8) % SpiderArt.BrokenLies);
            return true;
        }
    }
}
