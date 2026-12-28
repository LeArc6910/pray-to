using System;

namespace Game.Core
{
    // How the player's own body and the camera on it are carried over a jump of place (2026-12-28). Walking and rolling
    // are drawn exactly where WorldClient has them, so the view stops the moment they do; a skill that moves its user, or
    // the host setting them right, puts them somewhere else in one step, and that step is shown as a short glide from
    // where they were last seen. Offset is what to add to the true place this frame. A move too far to be a skill (a
    // waystone, a dungeon's door, waking at the bed) is not glided: the view is simply there.
    public sealed class SelfGlide
    {
        // How long a glide takes, and how far one may be, in tiles.
        public const float Seconds = 0.1f;
        public const float Farthest = 16;
        // A frame's move past both of these is a jump though the host sent no word of it: walking and rolling stay under.
        const float LeastJump = 0.75f, FastestPace = 25;

        Vec2 _at, _from;
        float _left;
        int _corrections;
        bool _started;

        public Vec2 Offset { get; private set; }

        public void Step(Vec2 at, int corrections, float seconds, bool held = false)
        {
            float moved = Vec2.Distance(at, _at);
            bool jumped = _started && (held || corrections != _corrections || moved > Math.Max(LeastJump, FastestPace * seconds));
            if (jumped)
            {
                var from = _at + Offset - at;
                bool near = from.LengthSquared <= Farthest * Farthest;
                _from = near ? from : Vec2.Zero;
                _left = near ? Seconds : 0;
            }
            _started = true;
            _corrections = corrections;
            _at = at;
            _left = Math.Max(0, _left - seconds);
            // Quick off and slow at the end.
            float share = _left / Seconds;
            Offset = _from * (share * share);
        }
    }
}
