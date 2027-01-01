using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- What a boss's body does just after something (Docs/BossMotion.md): the walk stopped, the turn come round, a blow
    // on top of another, the last of a stun. Each only says how long ago, or how far; the frames are the boss's own. A boss
    // that uses these keeps a class of its own made from AfterMotion. ----
    sealed partial class WorldView
    {
        // The head goes round before the body does: how long it has for that when there is no blow to hurry for.
        const float HeadFirst = 0.09f;

        class AfterMotion : BossMotion
        {
            // Whether it walked when drawn last, when it stopped, and how far into its step (floor covered) it was then.
            public bool Walked;
            public float HaltedAt = -99, HaltedRan;
            // Which way round it turns (1 to its left), and when it came round.
            public int Way;
            public float SettledAt = -99;
            // The blow felt last, as the time it left on the body; how often one was felt on top of another.
            public float Hurt;
            public int Shoved;
        }

        // How long ago its walk ended (long ago while it walks). Asked every frame, with what Walks said.
        static float SinceHalt(AfterMotion m, bool walks)
        {
            if (walks) (m.Walked, m.HaltedRan, m.HaltedAt) = (true, m.Ran, -99);
            else if (m.Walked) (m.Walked, m.HaltedAt) = (false, Time.time);
            return Time.time - m.HaltedAt;
        }

        // Before TurnTo: a turn on the spot starts with the head. The body is kept where it is for a moment, and the way
        // it is about to go round is known. Returns whether it is turning, head first or already on its way.
        static bool TurnsHeadFirst(AfterMotion m, int goal)
        {
            int by = m.Shown < 0 ? 0 : ViewsBetween(m.Shown, goal);
            if (by == 0) return false;
            if (m.TurningSince < 0) (m.Way, m.TurnsOn) = (by > 0 ? 1 : -1, Mathf.Max(m.TurnsOn, Time.time + HeadFirst));
            return true;
        }

        // After TurnTo: how long ago it came round (the last view drawn has had its time), or under nothing while it turns.
        static float SinceTurn(AfterMotion m, bool turning)
        {
            if (turning || Time.time < m.TurnsOn) m.SettledAt = Mathf.Max(Time.time, m.TurnsOn);
            return Time.time - m.SettledAt;
        }

        // How far into feeling a blow it is. At most one from the start every so often; one that lands while it is still held
        // back or on its way up (from `held` on) throws it back to there again, no more than twice.
        static float SinceBlow(AfterMotion m, Body body, float every, float held, float whole)
        {
            bool struck = body.HurtTime > m.Hurt + 0.01f;
            m.Hurt = body.HurtTime;
            float since = Time.time - m.FlinchAt;
            if (struck && since > every) (m.FlinchAt, m.Shoved) = (Time.time, 0);
            else if (struck && m.Shoved < 2 && since > held && since < whole) (m.FlinchAt, m.Shoved) = (Time.time - held, m.Shoved + 1);
            return Time.time - m.FlinchAt;
        }

        // How far into getting up at the end of a stun it is (0 to 1), or under nothing: not yet, or it stays down because
        // it is worn out as well. broken: how long the stun of the finisher it was in lasts, 0 for any other.
        static float GetsUp(Body body, float since, float takes, float broken)
        {
            float lasts = broken > 0 ? broken : World.StunSeconds;
            return StaysDown(body, lasts) ? -1 : Mathf.Min(1, (since - (lasts - takes)) / takes);
        }
    }
}
