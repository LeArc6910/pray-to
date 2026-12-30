using System;

namespace Game.Client
{
    // What the void devourer is doing. The winding up of a blow and the blow are motions of their own.
    enum WhaleMotion : byte
    {
        Asleep, Enter, Idle,
        // Worn out after an attack: its open side.
        Spent,
        Roar, Stun, PartLost, Die,
        // Gone into the void to come back from its edge, and crossing.
        PassWind, Pass,
        ScatterWind, Scatter,
        TailWind, Tail,
        InhaleWind, Inhale,
        SwallowWind, Swallow,
        RingWind, Ring,
        BreathWind, Breath,
        CrashWind, Crash,
        WorldWind, World,
    }

    // ---- Its motions (2026-12-22, EB6): each a pose for a moment of it, so the game and the previews draw the same. A
    // wind-up, the way in, a roar and the fall go by how far they are (0 to 1); a blow by the seconds since it struck. ----
    static partial class VoidDevourerArt
    {
        // How far through its way in it breaks the surface, falls back on it, and calls; how far through its fall it
        // starts to come apart.
        public const float EnterBreach = 0.32f, EnterFall = 0.62f, EnterCall = 0.72f, FallApart = 0.42f;
        public const float DieSeconds = 3.6f;
        // How much smaller it looks out of sight down in the void.
        public const float SunkShrink = 0.45f;
        // Of a wind-up it goes away in: how far through it is out of sight, and is seen again under where it comes up.
        public const float AwayGone = 0.22f, AwaySeen = 0.45f;
        // The third awakening on: its mouth splits in two (World.TwoMouthsAwakening).
        const int SplitAwakening = 3;

        // The wind-up and the blow of an attack; false for one that is not its own.
        public static bool MotionsOf(string attack, out WhaleMotion wind, out WhaleMotion blow)
        {
            switch (attack)
            {
                case "star_passage": (wind, blow) = (WhaleMotion.PassWind, WhaleMotion.Pass); return true;
                case "star_scatter": (wind, blow) = (WhaleMotion.ScatterWind, WhaleMotion.Scatter); return true;
                case "tail_lash": (wind, blow) = (WhaleMotion.TailWind, WhaleMotion.Tail); return true;
                case "swallow": (wind, blow) = (WhaleMotion.SwallowWind, WhaleMotion.Swallow); return true;
                case "star_ring": (wind, blow) = (WhaleMotion.RingWind, WhaleMotion.Ring); return true;
                case "star_breath": (wind, blow) = (WhaleMotion.BreathWind, WhaleMotion.Breath); return true;
                case "isle_crash": (wind, blow) = (WhaleMotion.CrashWind, WhaleMotion.Crash); return true;
                case "world_swallow": (wind, blow) = (WhaleMotion.WorldWind, WhaleMotion.World); return true;
                default: (wind, blow) = (WhaleMotion.ScatterWind, WhaleMotion.Scatter); return false;
            }
        }

        // What it does for a beat of an attack (boss_beats.csv): the wind-up and the blow, and how long before it lands it
        // winds up at most (0: it only strikes again). False for one its body has no part in, or shows by itself.
        public static bool StrokeOf(string attack, string beat, out WhaleMotion wind, out WhaleMotion blow, out float most)
        {
            most = 0.6f;
            switch (attack + "/" + beat)
            {
                case "tail_lash/sweep":
                case "tail_lash/slam":
                case "tail_lash/slam2": (wind, blow) = (WhaleMotion.TailWind, WhaleMotion.Tail); return true;
                case "star_ring/star":
                case "star_ring/point": (wind, blow) = (WhaleMotion.RingWind, WhaleMotion.Ring); return true;
                case "swallow/stream": (wind, blow) = (WhaleMotion.InhaleWind, WhaleMotion.Inhale); return true;
                case "swallow/snap": (wind, blow, most) = (WhaleMotion.SwallowWind, WhaleMotion.Swallow, 0.8f); return true;
                case "star_scatter/spout":
                case "star_scatter/core":
                case "star_scatter/core2": (wind, blow) = (WhaleMotion.ScatterWind, WhaleMotion.Scatter); return true;
                case "star_breath/breath1": (wind, blow, most) = (WhaleMotion.BreathWind, WhaleMotion.Breath, 1.2f); return true;
                case "star_breath/breath2":
                case "star_breath/breath3": (wind, blow) = (WhaleMotion.BreathWind, WhaleMotion.Breath); return true;
                case "world_swallow/jaw": (wind, blow) = (WhaleMotion.WorldWind, WhaleMotion.World); return true;
                case "world_swallow/jaw2":
                case "world_swallow/jaw3":
                case "world_swallow/eat": (wind, blow, most) = (WhaleMotion.WorldWind, WhaleMotion.World, 0); return true;
                default: (wind, blow) = (WhaleMotion.Idle, WhaleMotion.Idle); return false;
            }
        }

        // How long a blow shows before it is back at rest (seconds).
        public static float BlowSeconds(WhaleMotion blow) => blow switch
        {
            WhaleMotion.Scatter => 0.7f,
            WhaleMotion.Tail => 0.85f,
            WhaleMotion.Inhale => 0.6f,
            WhaleMotion.Swallow => 1.1f,
            WhaleMotion.Ring => 0.9f,
            WhaleMotion.Breath => 1.2f,
            WhaleMotion.Crash => 1.2f,
            WhaleMotion.World => 1.8f,
            _ => 0.6f,
        };

        static float Mix(float a, float b, float t) => a + (b - a) * Math.Clamp(t, 0, 1);

        static float Turned(float from, float to, float t)
        {
            float off = to - from;
            while (off > MathF.PI) off -= 2 * MathF.PI;
            while (off < -MathF.PI) off += 2 * MathF.PI;
            return from + off * t;
        }

        // Its pose: how far a motion is (0 to 1), or for a blow how many seconds ago it struck; the clock its body beats
        // by; which way its head points and its body lies; the phase and the awakening of the fight; which side its tail is
        // wound to, or it lies over on (WhaleGait).
        public static WhalePose Pose(WhaleMotion motion, float at, float time, float facing, float body, int phase = 1, int awakening = 0, int side = 1)
        {
            var p = WhalePose.Rest(facing, body);
            p.Swim = time * 1.7f;
            p.Height += 0.12f * MathF.Sin(time * 0.9f);
            p.FinRaise = 0.16f * MathF.Sin(time * 1.2f);
            p.Stars = 0.25f + 0.15f * phase;
            p.Red = Math.Clamp(awakening / 10f, 0, 1);
            p.Roll = 0.05f * MathF.Sin(time * 0.55f);
            var rest = p;
            float t = Math.Clamp(at, 0, 1);
            switch (motion)
            {
                case WhaleMotion.Asleep:
                    // Far down in the void, a slow shape.
                    p.Sunk = 0.86f + 0.04f * MathF.Sin(time * 0.6f);
                    p.Stars = 0.15f;
                    p.Throat = 0;
                    return p;

                case WhaleMotion.Enter:
                    // The shape rises, breaks through mouth first, hangs, falls back with all its weight, and calls.
                    if (t < EnterBreach)
                    {
                        float k = t / EnterBreach;
                        p.Sunk = Mix(0.86f, 0.2f, k * k);
                        p.Swim = time * 1.7f + 6 * k * k;
                        p.FinSweep = 0.5f + 0.4f * k;
                        return p;
                    }
                    if (t < EnterFall)
                    {
                        float k = (t - EnterBreach) / (EnterFall - EnterBreach);
                        float up = MathF.Sin(MathF.PI * MathF.Min(1, k * 0.96f + 0.04f));
                        p.Lift = 3.2f * up;
                        p.HeadLift = 1.8f * (1 - k) - 0.4f * k;
                        p.TailLift = -0.6f * (1 - k) + 1.6f * k;
                        p.Mouth = 0.85f * Smooth(0, 0.3f, k) * (1 - Smooth(0.6f, 1, k));
                        p.Maw = p.Mouth;
                        p.FinRaise = 0.9f * up;
                        p.FinSweep = 0.2f;
                        p.Stars = 1;
                        return p;
                    }
                    if (t < EnterCall)
                    {
                        float k = (t - EnterFall) / (EnterCall - EnterFall);
                        float bounce = MathF.Sin(MathF.PI * k);
                        p.Height -= 0.5f * bounce;
                        p.TailLift = 1.6f * (1 - k);
                        p.HeadLift = -0.4f * (1 - k);
                        p.FinRaise = 0.7f * bounce;
                        return p;
                    }
                    return Calling(p, (t - EnterCall) / (1 - EnterCall));

                case WhaleMotion.Roar:
                    return Calling(p, t);

                case WhaleMotion.Idle:
                {
                    // Left alone a while (at: for how many seconds) it goes over on one side, all of it at once, a fin in
                    // the air and an eye on what is above, then on the other.
                    p.Blink = Every(time, 3.4f, 0.15f) > 0;
                    if (at < 1.4f) return p;
                    float over = Every(at - 1.4f, 5.2f, 2.4f), way = (int)((at - 1.4f) / 5.2f) % 2 == 0 ? 1 : -1;
                    p.Roll += 0.62f * over * way;
                    p.FinTilt = 0.18f * over * way;
                    p.FinRaise += 0.4f * over;
                    p.HeadLift += 0.25f * over;
                    p.Beat = 1 - 0.4f * over;
                    return p;
                }

                case WhaleMotion.Spent:
                {
                    // Worn out, but awake: its head hangs before it, both fins hang by their own weight, its tail has all but
                    // stopped, and the whole of it goes up and down with one great slow breath after another. Level, so that
                    // it is never taken for stunned.
                    float breath = MathF.Sin(at * 1.9f), full = 0.5f + 0.5f * breath;
                    p.Height = 0.62f + 0.32f * breath;
                    p.Swell = 0.95f * full;
                    p.HeadLift = -1.45f + 0.28f * MathF.Sin(at * 1.9f - 0.8f);
                    p.Mouth = 0.13f * (1 - full);
                    p.Throat = 0.12f + 0.4f * full;
                    p.Stars = 0.6f * rest.Stars;
                    p.Beat = 0.1f;
                    p.FinSweep = 0.2f;
                    p.FinRaise = -0.85f + 0.16f * MathF.Sin(at * 1.9f - 1.1f);
                    p.TailLift = -1.5f + 0.15f * MathF.Sin(at * 1.9f - 1.9f);
                    p.Roll = 0;
                    p.Blink = Every(at, 2.3f, 0.45f) > 0;
                    return p;
                }

                case WhaleMotion.Stun:
                {
                    // Knocked over on its side, its belly to whoever looks (side), and limp: one fin in the air and the other under it, its jaw hanging, its light
                    // out. Nothing of it moves but a twitch that runs from its head to its flukes every so often.
                    const float every = 1.7f, over = 0.3f;
                    float gasp = MathF.Sin(time * 1.3f);
                    float head = Every(time, every, over), chest = Every(time - 0.06f, every, over), tail = Every(time - 0.16f, every, over), tip = Every(time - 0.26f, every, over);
                    p.Height = 0.42f + 0.04f * gasp + 0.16f * chest;
                    p.HeadLift = -0.25f + 0.6f * head;
                    p.Beat = 0.12f;
                    p.Bend = side * (0.6f - 0.5f * tail);
                    p.Tip = side * (0.45f - 0.9f * tip);
                    p.TailLift = -0.2f + 1.1f * tail;
                    p.Roll = side * (0.95f - 0.03f * gasp - 0.2f * chest);
                    p.Twist = -side * (0.35f - 0.4f * tail);
                    p.FinSweep = 0.62f - 0.2f * chest;
                    p.FinSkew = -side * 0.3f;
                    p.FinRaise = 0.05f + 0.3f * chest;
                    p.FinTilt = -side * (0.35f - 0.3f * chest);
                    p.Stars = 0.1f;
                    p.Throat = 0;
                    p.Mouth = 0.26f + 0.03f * gasp + 0.12f * head;
                    p.Blink = head < 0.2f;
                    return p;
                }

                case WhaleMotion.PartLost:
                {
                    // Something struck off it, or everyone spat out: it bucks, the jolt running down it to its flukes.
                    float k = 1 - t;
                    p.HeadLift = 1.3f * k * MathF.Cos(t * 9);
                    p.Bend = 1.1f * k * MathF.Sin(t * 13 - 0.7f);
                    p.Tip = 1.1f * k * MathF.Sin(t * 13 - 1.8f);
                    p.Mouth = 0.8f * k;
                    p.Maw = 0.7f * k;
                    p.TailLift = 1.5f * k * MathF.Cos(t * 9 - 1.4f);
                    p.Roll = -0.55f * k * MathF.Cos(t * 7);
                    p.Twist = 0.5f * k * MathF.Sin(t * 9);
                    p.FinRaise = 0.6f * k;
                    p.FinTilt = 0.35f * k * MathF.Sin(t * 11);
                    p.FinSweep = 0.25f;
                    p.Squash = 0.16f * k * MathF.Sin(MathF.PI * MathF.Min(1, t * 3));
                    p.Hurt = t < 0.35f;
                    return p;
                }

                case WhaleMotion.Die:
                {
                    // Its head goes up in a last long call; the stars in it burn through its hide; it rolls over and what
                    // is left of it drifts apart into them.
                    float call = Smooth(0, 0.16f, t) * (1 - Smooth(0.36f, 0.6f, t));
                    float limp = Smooth(0.36f, 0.75f, t);
                    p.HeadLift = 1.7f * call - 0.3f * limp;
                    p.Mouth = 0.9f * call + 0.25f * limp;
                    p.Maw = call;
                    p.Stars = Mix(0.5f, 1, t * 3);
                    p.Throat = 1 - limp;
                    p.Beat = 1 - 0.8f * limp;
                    p.Bend = 0.6f * MathF.Sin(t * 12 - 0.6f) * (1 - limp) + 0.55f * limp;
                    p.Tip = 0.5f * MathF.Sin(t * 12 - 1.7f) * (1 - limp) + 0.6f * Smooth(0.45f, 0.9f, t);
                    p.Twist = -0.4f * MathF.Sin(MathF.PI * Smooth(0.36f, 0.9f, t));
                    p.FinTilt = 0.4f * limp;
                    p.FinRaise = 0.8f * call - 0.3f * limp;
                    p.FinSweep = 0.4f + 0.5f * limp;
                    p.TailLift = 0.8f * call;
                    p.Height = Mix(1.1f, 0.5f, limp);
                    p.Red *= 1 - Smooth(0.1f, 0.5f, t);
                    // Over on its side with all its weight at once, and slowly down.
                    p.Roll = 0.22f * MathF.Sin(t * 14) * call + 1.15f * limp + 0.08f * MathF.Sin(t * 16) * limp;
                    p.Sunk = 0.28f * Smooth(0.5f, 1, t);
                    p.Gone = Smooth(FallApart, 0.97f, t);
                    return p;
                }

                case WhaleMotion.PassWind:
                {
                    // It lays its fins flat to its sides, draws itself out into one straight line, back a little, and is off
                    // down into the void along it, to come out of its edge.
                    float laid = Smooth(0, 0.3f, t), off = Smooth(0.34f, 0.92f, t);
                    p.Body = Turned(body, facing + MathF.PI, Smooth(0, 0.42f, t));
                    p.FinSweep = Mix(0.5f, 1.32f, laid);
                    p.FinRaise = Mix(rest.FinRaise, 0.1f, laid);
                    p.HeadLift = -0.35f * off;
                    p.Surge = -1.1f * Smooth(0, 0.32f, t) * (1 - off) + 5.5f * off * off;
                    p.Squash = 0.14f * Smooth(0.05f, 0.32f, t) * (1 - Smooth(0.34f, 0.5f, t)) - 0.12f * off;
                    p.Sunk = Smooth(0.42f, 0.95f, t);
                    p.Stars = Mix(rest.Stars, 1, laid);
                    p.Swim += 9 * off;
                    p.Beat = Mix(1, 0.25f, laid) + 1.4f * off;
                    p.Height = Mix(p.Height, 1, laid);
                    p.Roll = Mix(p.Roll, 0, laid) + 0.4f * off;
                    return p;
                }

                case WhaleMotion.Pass:
                    // A straight dark flight, its mouth a crack, its fins laid back.
                    p.Body = facing + MathF.PI;
                    p.FinSweep = 1.32f;
                    p.Squash = -0.12f;
                    p.FinRaise = -0.1f + 0.12f * MathF.Sin(time * 9);
                    p.Swim = time * 9;
                    p.Beat = 1.5f;
                    p.Stars = 1;
                    p.Mouth = 0.22f;
                    p.Maw = 0.8f;
                    // Leaning over the lane as it goes.
                    p.Roll = 0.42f * Smooth(0.05f, 0.35f, at) + 0.06f * MathF.Sin(time * 5);
                    p.Sunk = 0.6f * (1 - Smooth(0, 0.12f, at));
                    return p;

                case WhaleMotion.ScatterWind:
                {
                    // It hugs itself: both fins folded in under it and its head tucked down, the stars running up its throat to
                    // its shut mouth, its chest filling with them.
                    float k = Drawn(t, 0.42f), full = Smooth(0.15f, 0.95f, t);
                    p.HeadLift = -0.75f * k;
                    p.Surge = -0.8f * full;
                    p.FinSweep = Mix(0.5f, 1.2f, k);
                    p.FinRaise = Mix(rest.FinRaise, -0.62f, k);
                    p.Swell = full;
                    p.Squash = 0.12f * k;
                    p.Throat = Mix(0.25f, 1, full);
                    p.Stars = Mix(p.Stars, 1, full);
                    p.Mouth = 0.12f * Smooth(0.5f, 1, t);
                    p.Maw = full;
                    p.TailLift = -0.5f * k;
                    return Strained(p, t, time);
                }

                case WhaleMotion.Scatter:
                {
                    // Thrown open: the head up, then the fins out to both sides, then the tail.
                    float k = Smooth(0, 0.09f, at), wings = Smooth(0.01f, 0.13f, at), back = Smooth(0.34f, 0.7f, at);
                    p.HeadLift = Mix(Mix(-0.75f, 0.85f, k), 0, back);
                    p.Surge = Mix(Mix(-0.8f, 0.6f, k), 0, back);
                    p.Mouth = Mix(Mix(0.12f, 0.85f, k), 0, Smooth(0.26f, 0.6f, at));
                    p.Maw = 1 - back;
                    p.Swell = 1 - Smooth(0, 0.3f, at);
                    p.Squash = 0.12f * (1 - k);
                    p.Throat = Mix(1, 0.25f, back);
                    p.FinSweep = Mix(Mix(1.2f, -0.12f, wings), 0.5f, back);
                    p.FinRaise = Mix(Mix(-0.62f, 0.75f, wings), 0, back);
                    p.TailLift = Mix(Mix(-0.5f, 1.1f, Smooth(0.05f, 0.24f, at)), 0, back);
                    p.Stars = Mix(1, rest.Stars, back);
                    return Opened(Settling(p, at, 0.12f, 0.6f), awakening);
                }

                case WhaleMotion.TailWind:
                case WhaleMotion.Tail:
                {
                    // The whip: its head stays on the one it wants while its body is wrung the other way and its tail wound up
                    // high behind that; then it is let go from its root, each part of it later and faster than the one before,
                    // so the flukes come by the fastest of all as it lands. They go a little past, and come back to rest.
                    bool wound = motion == WhaleMotion.TailWind;
                    float s = wound ? (t - 1) * 0.8f : at;
                    float root = Lashed(s, -0.21f, 0.08f, 0.1f, 0.6f, wound ? Smooth(0, 0.5f, t) : 1);
                    float mid = Lashed(s, -0.15f, 0.12f, 0.15f, 0.7f, wound ? Smooth(0.08f, 0.62f, t) : 1);
                    float end = Lashed(s, -0.1f, 0.14f, 0.18f, 0.78f, wound ? Smooth(0.2f, 0.72f, t) : 1);
                    // As far as it is off its rest it goes by its own way, not by where its body lay.
                    float held = wound ? Smooth(0, 0.4f, t) : 1 - Smooth(0.3f, 0.75f, at);
                    p.Body = Turned(body, facing + MathF.PI, held) + side * (root > 0 ? 0.6f : 0.42f) * root;
                    p.Bend = side * (mid > 0 ? 0.85f : 0.58f) * mid;
                    p.Tip = side * (end > 0 ? 0.75f : 0.55f) * end;
                    // Up while it is wound, and down with it.
                    float up = (wound ? Smooth(0.1f, 0.65f, t) : 1) * (1 - Smooth(-0.14f, 0.05f, s));
                    p.TailLift = 2.3f * up - 0.55f * Smooth(-0.08f, 0.07f, s) * (1 - Smooth(0.2f, 0.6f, s));
                    // The chest braces against it, its head only a little; its fins hold it where it is.
                    float brace = wound ? Smooth(0, 0.45f, t) : 1 - Smooth(0.4f, 0.85f, at);
                    p.Facing = facing - side * 0.16f * root;
                    p.HeadLift = -0.3f * brace;
                    p.Surge = 0.5f * brace * -root;
                    p.Roll = -side * 0.42f * root;
                    p.Twist = -side * 0.5f * mid;
                    p.FinRaise = Mix(rest.FinRaise, 0.2f, brace);
                    p.FinSweep = Mix(0.5f, 0.1f, brace);
                    p.FinTilt = -side * 0.4f * root;
                    p.Beat = 1 - 0.85f * brace;
                    p.Height -= 0.15f * brace;
                    p.Stars = Mix(rest.Stars, 0.9f, brace);
                    return p;
                }

                case WhaleMotion.InhaleWind:
                {
                    // Set against it: low and level, both fins spread and dug in, and its mouth wide open at once and all the
                    // while. Everything before it is drawn in; its throat and the stars along it run with it.
                    float k = Smooth(0, 0.26f, t);
                    p.Mouth = k * (0.96f + 0.04f * MathF.Sin(time * 22));
                    p.Maw = Mix(0, 1, t * 1.8f);
                    p.HeadLift = 0.12f * k;
                    p.Height -= 0.35f * k;
                    p.Throat = Mix(0.25f, 0.7f + 0.3f * MathF.Sin(time * 14), k);
                    p.FinSweep = Mix(0.5f, -0.18f, k);
                    p.FinRaise = Mix(rest.FinRaise, -0.12f, k) + 0.05f * MathF.Sin(time * 17) * k;
                    p.Surge = -0.35f * k;
                    p.Swell = Smooth(0.2f, 1, t);
                    p.Beat = 1.5f;
                    p.Swim += 4 * t;
                    p.Roll = 0.04f * MathF.Sin(time * 11) * k;
                    return Opened(p, awakening);
                }

                case WhaleMotion.Inhale:
                {
                    // Shut with a snap.
                    float k = Smooth(0, 0.08f, at), back = Smooth(0.2f, 0.6f, at);
                    p.Mouth = 1 - k;
                    p.Maw = 1 - k;
                    p.Surge = Mix(Mix(-0.35f, 0.7f, k), 0, back);
                    p.HeadLift = Mix(Mix(0.12f, -0.2f, k), 0, back);
                    p.Height -= 0.35f * (1 - back);
                    p.Throat = Mix(1, 0.25f, back);
                    p.Swell = 1 - Smooth(0.1f, 0.55f, at);
                    p.FinSweep = Mix(Mix(-0.18f, 0.7f, k), 0.5f, back);
                    p.FinRaise = Mix(-0.12f, 0, back);
                    return Opened(Settling(p, at, 0.08f, 0.8f), awakening);
                }

                case WhaleMotion.SwallowWind:
                {
                    // Its jaws come apart first and it leans back from them, further and further, its chest up and its tail
                    // down, to its widest, trembling.
                    float jaws = Drawn(t, 0.4f), k = Smooth(0.06f, 0.7f, t), held = Smooth(0.72f, 0.9f, t);
                    p.Mouth = jaws * (0.98f + 0.02f * MathF.Sin(time * 26) * held);
                    p.Maw = Smooth(0.05f, 0.6f, t);
                    p.HeadLift = 1.15f * k;
                    p.Height += 0.35f * k;
                    p.Surge = -1.9f * k;
                    p.TailLift = -1.1f * k;
                    p.FinRaise = Mix(rest.FinRaise, 0.35f, k);
                    p.FinSweep = Mix(0.5f, 0.75f, k);
                    p.Bend = 0.07f * MathF.Sin(time * 26) * held;
                    return Opened(Strained(p, t, time), awakening);
                }

                case WhaleMotion.Swallow:
                {
                    // A lunge over them, shut; the body comes after it, the head goes up and it goes down its throat.
                    float k = Smooth(0, 0.12f, at), shut = Smooth(0.08f, 0.2f, at), gulp = MathF.Sin(MathF.PI * Math.Clamp((at - 0.32f) / 0.6f, 0, 1)), back = Smooth(0.5f, 1.1f, at);
                    p.Mouth = 1 - shut;
                    p.Maw = 1 - shut;
                    p.Surge = Mix(Mix(-1.9f, 2.3f, k), 0, back);
                    p.HeadLift = Mix(1.15f, -0.4f, k) * (1 - back) + 0.95f * gulp;
                    p.Height += 0.35f * (1 - k) - 0.1f * k * (1 - back);
                    p.Squash = Keys(at, stackalloc[] { 0, -0.05f, 0.06f, -0.14f, 0.24f, 0.16f, 0.5f, 0 });
                    p.TailLift = Keys(at, stackalloc[] { 0, -1.1f, 0.1f, -0.9f, 0.28f, 1.2f, 0.55f, -0.15f, 0.9f, 0 });
                    p.Throat = 0.25f + 0.75f * gulp;
                    p.Swell = 0.8f * MathF.Sin(MathF.PI * Math.Clamp((at - 0.42f) / 0.6f, 0, 1));
                    p.FinRaise = Keys(at, stackalloc[] { 0, 0.35f, 0.16f, -0.35f, 0.4f, 0.25f, 0.9f, 0 });
                    p.FinSweep = Mix(1.1f, 0.5f, back);
                    return Opened(p, awakening);
                }

                case WhaleMotion.RingWind:
                {
                    // It curls up on itself from the chest back into one ring, its flukes last, the lights along it running
                    // together.
                    float k = Drawn(t, 0.75f), late = Smooth(0.05f, 0.85f, t), last = Smooth(0.15f, 0.95f, t);
                    p.Facing = facing - 0.9f * k;
                    p.Body = Turned(body, facing + MathF.PI + 0.25f, Smooth(0, 0.6f, t));
                    p.Bend = 0.85f * late;
                    p.Tip = 0.5f * last;
                    p.Stars = Mix(p.Stars, 1, k);
                    p.TailLift = 0.4f * last;
                    p.Height -= 0.3f * k;
                    p.HeadLift = -0.2f * k;
                    p.Roll = -0.38f * k;
                    p.Twist = 0.3f * last;
                    p.FinSweep = Mix(0.5f, 0.85f, k);
                    return Strained(p, t, time);
                }

                case WhaleMotion.Ring:
                {
                    // Round once, head first and its tail drawn after it in the same curve, which opens as it goes and is only
                    // straight when it has stopped.
                    float turn = -2 * MathF.PI * Whirled(at / 0.86f);
                    float open = Smooth(0.05f, 0.8f, at), back = Smooth(0.35f, 0.9f, at);
                    p.Facing = facing - 0.9f * (1 - open) + turn;
                    p.Body = Turned(facing + MathF.PI + 0.25f, body, open) + turn;
                    p.Bend = 0.85f * (1 - open);
                    p.Tip = 0.5f * (1 - Smooth(0.15f, 0.88f, at));
                    p.TailLift = 0.4f * (1 - back);
                    p.Height -= 0.3f * (1 - Smooth(0, 0.2f, at));
                    p.HeadLift = -0.2f + 0.2f * open;
                    p.Stars = Mix(1, rest.Stars, back);
                    p.FinRaise = 0.35f * (1 - back);
                    p.FinSweep = Mix(0.85f, 0.5f, back);
                    // It leans into the turn, its tail after it.
                    p.Roll = -0.38f - 0.3f * MathF.Sin(MathF.PI * Math.Clamp(at / 0.86f, 0, 1)) + 0.38f * back;
                    p.Twist = 0.3f * (1 - back);
                    return p;
                }

                case WhaleMotion.BreathWind:
                {
                    // Every star in it goes to its throat; its chest swells, the head goes up and back on it, light leaking
                    // between the teeth. Its fins stay down: it is no call.
                    float k = Drawn(t, 0.6f);
                    p.Swell = 1.2f * Smooth(0, 0.8f, t);
                    p.HeadLift = 1.3f * k;
                    p.Surge = -1f * k;
                    p.Throat = Mix(0.25f, 1, k);
                    p.Stars = Mix(1, 0.3f, k);
                    p.Mouth = 0.26f * k + 0.04f * MathF.Sin(time * 30) * k;
                    p.Maw = Mix(0.3f, 1, t);
                    p.FinRaise = Mix(rest.FinRaise, -0.35f, k);
                    p.FinSweep = Mix(0.5f, 0.3f, k);
                    p.TailLift = 0.6f * k;
                    return Opened(Strained(p, t, time), awakening);
                }

                case WhaleMotion.Breath:
                {
                    // Held wide while it pours out (as long as the caller stays at a moment under half a second).
                    float k = Smooth(0, 0.1f, at), back = Smooth(0.6f, 1.2f, at);
                    p.HeadLift = Mix(Mix(1.3f, 0.1f, k), 0, back);
                    p.Surge = Mix(Mix(-1, 0.3f, k), 0, back) + (1 - back) * 0.06f * MathF.Sin(time * 40);
                    p.Mouth = Mix(Mix(0.26f, 0.85f, k), 0, back);
                    p.Swell = 1.2f * (1 - Smooth(0.05f, 0.9f, at));
                    p.Maw = 1 - back;
                    p.Throat = 1 - 0.75f * back;
                    p.FinRaise = Mix(Mix(-0.35f, 0.4f, Smooth(0.02f, 0.18f, at)), 0, back);
                    p.FinSweep = Mix(Mix(0.3f, 0, k), 0.5f, back);
                    p.TailLift = Mix(Mix(0.6f, -0.3f, Smooth(0.04f, 0.2f, at)), 0, back);
                    p.Roll = 0.05f * MathF.Sin(time * 27) * (1 - back);
                    return Opened(p, awakening);
                }

                case WhaleMotion.CrashWind:
                {
                    // Down into the void and up out of it over the isle, to fall: a shape against the dark, growing.
                    if (t < AwaySeen)
                    {
                        // Its mouth shut and its head down on its chest, its back humped, it goes over nose first and down,
                        // the tail standing up last of all.
                        float bow = Smooth(0, 0.13f, t), off = Smooth(0.18f, 0.4f, t);
                        p.HeadLift = -2.2f * bow;
                        p.TailLift = 3.6f * Smooth(0.02f, 0.2f, t);
                        p.Lift = 0.5f * MathF.Sin(MathF.PI * Math.Clamp(t / 0.26f, 0, 1));
                        p.Surge = 2.4f * Smooth(0.06f, 0.34f, t);
                        p.FinSweep = Mix(0.5f, 1.2f, bow);
                        p.FinRaise = Mix(rest.FinRaise, -0.3f, bow);
                        p.Beat = 1 - 0.8f * bow;
                        p.Sunk = off;
                        return p;
                    }
                    float k = (t - AwaySeen) / (1 - AwaySeen);
                    p.Lift = 9f * (1 - k * k);
                    p.Sunk = (1 - 0.25f * Smooth(0, 0.08f, k)) * (1 - Smooth(0, 0.7f, k));
                    p.Roll = 0.5f * (1 - Smooth(0.3f, 0.9f, k));
                    p.HeadLift = -0.9f * k;
                    p.TailLift = 1.8f * k;
                    p.FinRaise = 1f;
                    p.FinSweep = 0.05f;
                    p.Stars = 1;
                    return p;
                }

                case WhaleMotion.Crash:
                {
                    // Its head stops; the rest of it does not: it runs up against it and is pressed together, its tail thrown
                    // up over it and down; a bounce and a smaller one; then it lies as it fell, spent.
                    float hit = Smooth(0, 0.06f, at), rests = Smooth(0.45f, 1.1f, at);
                    p.Height = Keys(at, stackalloc[] { 0, 1.1f, 0.06f, 0.1f, 0.24f, 0.5f, 0.42f, 0.16f, 0.72f, 0.5f, 1.2f, 0.5f });
                    p.HeadLift = Keys(at, stackalloc[] { 0, -0.9f, 0.06f, -0.45f, 0.2f, 0.1f, 0.4f, -0.95f, 0.8f, -0.75f, 1.2f, -1.4f });
                    p.Squash = Keys(at, stackalloc[] { 0, -0.06f, 0.04f, 0, 0.17f, 0.34f, 0.36f, -0.07f, 0.55f, 0.08f, 0.8f, 0 });
                    p.TailLift = Keys(at, stackalloc[] { 0, 1.8f, 0.14f, 2.9f, 0.36f, -0.7f, 0.54f, 0.65f, 0.76f, -0.8f, 1.2f, -1.4f });
                    p.Bend = Keys(at, stackalloc[] { 0, 0, 0.05f, 0, 0.2f, 0.5f, 0.44f, -0.22f, 0.75f, 0.08f, 1.1f, 0 });
                    p.Tip = Keys(at, stackalloc[] { 0, 0, 0.1f, 0, 0.3f, 0.6f, 0.55f, -0.35f, 0.9f, 0 });
                    p.FinRaise = Keys(at, stackalloc[] { 0, 1, 0.12f, -0.5f, 0.3f, 0.5f, 0.52f, -0.45f, 1.2f, -0.85f });
                    p.FinSweep = Mix(Mix(0.05f, 0, hit), 0.2f, rests);
                    p.Roll = Keys(at, stackalloc[] { 0, 0, 0.1f, 0, 0.26f, 0.2f, 0.5f, -0.1f, 0.85f, 0 });
                    p.Beat = 0.1f;
                    p.Stars = Mix(1, 0.6f * rest.Stars, rests);
                    p.Throat = Mix(1, 0.15f, rests);
                    p.Blink = at < 0.3f;
                    return p;
                }

                case WhaleMotion.WorldWind:
                {
                    // Under the middle isle, its open mouth coming up at it.
                    if (t < AwaySeen)
                    {
                        // It stands up out of the void as tall as it can, its fins spread wide and its tail straight down, and
                        // sinks back under as it stands.
                        float tall = Smooth(0, 0.17f, t), off = Smooth(0.21f, 0.4f, t);
                        p.HeadLift = 3.3f * tall;
                        p.Height += 0.5f * tall;
                        p.Lift = 1.7f * tall * (1 - off);
                        p.TailLift = -2.6f * tall;
                        p.FinRaise = Mix(rest.FinRaise, 0.75f, Smooth(0.02f, 0.2f, t)) + 0.4f * off;
                        p.FinSweep = Mix(0.5f, 0, tall);
                        p.Swell = 0.8f * tall;
                        p.Mouth = 0.2f * Smooth(0.08f, 0.2f, t);
                        p.Maw = tall;
                        p.Stars = Mix(rest.Stars, 1, tall);
                        p.Sunk = off;
                        return p;
                    }
                    float k = (t - AwaySeen) / (1 - AwaySeen);
                    p.Sunk = Mix(0.95f, 0.35f, k * k);
                    // Open to its widest long before it is up, and until it has all of it.
                    p.Mouth = Smooth(0, 0.3f, k);
                    p.Maw = Mix(0.2f, 1, k);
                    p.HeadLift = 1.2f * k;
                    p.Stars = 1;
                    p.Throat = k;
                    p.FinSweep = 0.9f;
                    return Opened(p, awakening);
                }

                case WhaleMotion.World:
                {
                    // Up through it with its mouth as wide as it goes, shut on all of it late, hanging a moment, and down with
                    // the weight of what it ate: that goes down its throat and it sags over it.
                    float k = Smooth(0, 0.14f, at), shut = Smooth(0.3f, 0.45f, at);
                    float air = MathF.Sin(MathF.PI * Math.Clamp(at / 1.15f, 0, 1)), land = Smooth(0.98f, 1.2f, at);
                    float gulp = MathF.Sin(MathF.PI * Math.Clamp((at - 0.5f) / 0.7f, 0, 1));
                    p.Sunk = 0.35f * (1 - k);
                    p.Lift = 3.6f * air;
                    p.Mouth = 1 - shut;
                    p.Maw = 1 - shut;
                    p.HeadLift = Keys(at, stackalloc[] { 0, 1.2f, 0.16f, 2f, 0.4f, 1.7f, 1.05f, -0.5f, 1.22f, -1.7f, 1.5f, -1.1f, 1.8f, -1.45f });
                    p.TailLift = Keys(at, stackalloc[] { 0, 0, 0.2f, -0.8f, 1.05f, 1.8f, 1.3f, -1.3f, 1.5f, -0.8f, 1.8f, -1.4f });
                    p.FinRaise = Keys(at, stackalloc[] { 0, 0, 0.45f, 0.9f, 1, 0.75f, 1.26f, -0.9f, 1.5f, -0.6f, 1.8f, -0.85f });
                    p.FinSweep = Mix(0.9f, 0.3f, Smooth(0.1f, 0.5f, at));
                    p.Height += Keys(at, stackalloc[] { 0.95f, 0, 1.2f, -0.95f, 1.45f, -0.55f, 1.8f, -0.6f });
                    p.Squash = Keys(at, stackalloc[] { 0, -0.05f, 0.3f, -0.12f, 0.5f, 0.05f, 1.05f, 0, 1.24f, 0.22f, 1.5f, 0 });
                    p.Swell = MathF.Max(1.3f * gulp, 0.7f * Smooth(0.8f, 1.1f, at) * (1 - Smooth(1.5f, 1.8f, at)));
                    p.Roll = 0.4f * MathF.Sin(MathF.PI * Math.Clamp((at - 0.4f) / 0.7f, 0, 1));
                    p.Stars = Mix(1, 0.6f * rest.Stars, Smooth(1.2f, 1.8f, at));
                    p.Throat = Mix(1, 0.3f, land);
                    p.Beat = 1 - 0.9f * land;
                    return Opened(p, awakening);
                }
            }
            return p;
        }

        // Up and down once (0 to 1 to 0) over the first so many seconds of every so many.
        static float Every(float time, float every, float over)
        {
            float t = time - MathF.Floor(time / every) * every;
            return t >= over ? 0 : MathF.Pow(MathF.Sin(MathF.PI * t / over), 2);
        }

        // How far a wind-up is drawn: off at once, slower to its end, which it comes to so far through it, and held.
        static float Drawn(float t, float end) => 1 - MathF.Pow(1 - Math.Clamp(t / end, 0, 1), 2.2f);

        // At the end of a wind-up it strains to be let go.
        static WhalePose Strained(WhalePose p, float t, float time)
        {
            float held = Smooth(0.76f, 0.92f, t);
            p.Height += 0.04f * MathF.Sin(time * 31) * held;
            p.Roll += 0.04f * MathF.Sin(time * 23) * held;
            p.FinRaise += 0.07f * MathF.Sin(time * 19) * held;
            return p;
        }

        // Where a value is at a moment that goes from one key to the next (moment, value, moment, value, ...), at rest at
        // each of them.
        static float Keys(float at, ReadOnlySpan<float> keys)
        {
            if (at <= keys[0]) return keys[1];
            for (int i = 2; i < keys.Length; i += 2)
                if (at < keys[i]) return keys[i - 1] + (keys[i + 1] - keys[i - 1]) * Smooth(keys[i - 2], keys[i], at);
            return keys[keys.Length - 1];
        }

        // A part of its tail in a lash: wound (as far as said, up to 1), let go from one moment to the next to the other side
        // (-1), and back to rest between two more.
        static float Lashed(float s, float from, float over, float back, float still, float wound)
        {
            float gone = Math.Clamp((s - from) / (over - from), 0, 1);
            // Faster and faster, and stopped short.
            gone = gone * gone * (2.6f - 1.6f * gone);
            return (wound * (1 - gone) - gone) * (1 - Smooth(back, still, s));
        }

        // Once round, off within a moment and slower and slower to its end.
        static float Whirled(float t)
        {
            t = Math.Clamp(t, 0, 1);
            const float off = 0.16f;
            float speed = t < off ? t * t / (2 * off) : off / 2 + (t - off) - (t - off) * (t - off) / (2 * (1 - off));
            return speed / (off / 2 + (1 - off) / 2);
        }

        // What a blow leaves in so great a body: past where it meant to stop and back, the tail later than the head.
        static WhalePose Settling(WhalePose p, float at, float from, float much)
        {
            static float Ring(float s) => s <= 0 ? 0 : MathF.Exp(-5 * s) * MathF.Sin(15 * s);
            p.HeadLift -= 0.3f * much * Ring(at - from);
            p.Roll += 0.2f * much * Ring(at - from - 0.03f);
            p.TailLift += 0.7f * much * Ring(at - from - 0.07f);
            p.FinRaise += 0.4f * much * Ring(at - from - 0.04f);
            return p;
        }

        // From the third awakening its lower jaw comes apart as it opens.
        static WhalePose Opened(WhalePose p, int awakening)
        {
            if (awakening >= SplitAwakening) p.Split = p.Mouth;
            return p;
        }

        // A long call: the head thrown up as high as it goes at once and the fins spread and lifted, then the mouth open and
        // the throat swelling in waves, every star lit.
        static WhalePose Calling(WhalePose p, float t)
        {
            float k = Smooth(0, 0.2f, t), down = 1 - Smooth(0.82f, 1, t), call = Smooth(0.12f, 0.3f, t) * (1 - Smooth(0.78f, 0.95f, t));
            float wings = Smooth(0.03f, 0.25f, t) * (1 - Smooth(0.86f, 1, t));
            p.HeadLift = 2.1f * k * down;
            p.Height += 0.3f * k * down;
            p.Mouth = (0.66f + 0.07f * MathF.Sin(t * 60)) * call;
            p.Maw = call;
            p.Swell = 0.9f * k * (1 - Smooth(0.3f, 0.9f, t));
            p.Throat = Mix(0.25f, 0.65f + 0.35f * MathF.Sin(t * 26), k * down);
            p.Stars = Mix(p.Stars, 1, k * down);
            p.FinRaise = Mix(p.FinRaise, 0.95f + 0.06f * MathF.Sin(t * 40) * call, wings);
            p.FinSweep = Mix(0.5f, -0.05f, wings);
            p.TailLift = 0.5f * Smooth(0.1f, 0.4f, t) * down;
            p.Roll = 0.06f * MathF.Sin(t * 34) * call;
            return p;
        }
    }

    // ---- From one motion into the next (Docs/BossMotion.md). Each motion begins in a pose of its own; what is shown goes
    // into it from the pose it was in and at the speed it was going, so nothing of it is ever somewhere else at once. The
    // difference is let go of like a weight on a spring: at once for a blow, so it stands as it should where it lands. ----
    sealed class WhaleFlow
    {
        const int Parts = 26, Turning = 3;
        // How stiff: into a blow, into a wind-up, back to rest.
        const float Struck = 60, Wound = 20, Rested = 11;
        // Its head and its chest are the first of it to go into the next, then its body, its fins, the root of its tail and
        // the end of it: how stiff each part is held to it (as Read has them).
        static readonly float[] Held =
        {
            1.1f, 0.8f, 1, 0.8f, 1.3f, 1.3f, 1.15f, 0.9f, 0.62f, 0.58f, 0.85f, 0.7f, 0.75f, 1, 1,
            1, 1.2f, 1.2f, 1, 1, 0.48f, 0.55f, 1, 0.9f, 0.62f, 0.7f,
        };
        // Coming to itself from worn out or stunned it gathers itself in the same order: how long each part lies before it
        // is taken up again (seconds).
        static readonly float[] Lies =
        {
            0, 0.12f, 0, 0.34f, 0, 0, 0, 0.12f, 0.36f, 0.42f, 0.2f, 0.3f, 0.3f, 0.1f, 0.1f,
            0, 0, 0, 0, 0, 0.48f, 0.4f, 0, 0.12f, 0.24f, 0.28f,
        };
        readonly float[] _goal = new float[Parts], _shown = new float[Parts], _speed = new float[Parts], _off = new float[Parts], _fall = new float[Parts];
        WhaleMotion _motion;
        int _part;
        float _at, _stiff = Rested, _since;
        bool _met, _gathers;

        // How much of the last motion is still to be let go of, for how often it is worth drawing.
        public bool Flowing { get; private set; }

        // The pose to show for the one it should be in: which motion, how far it is, and the seconds since the last.
        public WhalePose Next(WhaleMotion motion, float at, in WhalePose goal, float seconds)
        {
            Read(goal, _goal);
            int part = PartOf(motion, at);
            bool again = Strikes(motion) && at < _at - 0.05f;
            // Out of sight it is somewhere else (gone for the edge of the void, or under where it comes up).
            bool cut = !_met || motion == WhaleMotion.Pass && _motion != motion || motion == WhaleMotion.Asleep
                || motion == _motion && part != _part && (motion == WhaleMotion.CrashWind || motion == WhaleMotion.WorldWind);
            if (cut)
            {
                Array.Clear(_off, 0, Parts);
                Array.Clear(_fall, 0, Parts);
            }
            else if (motion != _motion || part != _part || again)
            {
                for (int i = 0; i < Parts; i++)
                {
                    float off = _shown[i] - _goal[i];
                    if (i < Turning) off -= 2 * MathF.PI * MathF.Round(off / (2 * MathF.PI));
                    (_off[i], _fall[i]) = (off, Math.Clamp(_speed[i], -14, 14));
                }
                _gathers = (_motion == WhaleMotion.Spent || _motion == WhaleMotion.Stun) && motion == WhaleMotion.Idle;
                _since = 0;
                _stiff = Blow(motion) ? Struck : motion == WhaleMotion.PartLost || motion == WhaleMotion.Enter ? 32 : Winds(motion) || motion == WhaleMotion.Roar ? Wound : Rested;
            }
            (_motion, _part, _at, _met) = (motion, part, at, true);
            _since += seconds;
            // Into a blow all of it goes nearly at once: it is where it should be when it lands.
            float loose = _stiff >= Struck ? 0.35f : 1, most = 0;
            for (int i = 0; i < Parts; i++)
            {
                float stiff = _stiff * (1 + (Held[i] - 1) * loose);
                if (_gathers && _since < Lies[i]) stiff *= 0.1f + 0.9f * (_since / Lies[i]) * (_since / Lies[i]);
                float keep = MathF.Exp(-stiff * seconds), pull = _fall[i] + stiff * _off[i];
                _off[i] = (_off[i] + pull * seconds) * keep;
                _fall[i] = (_fall[i] - stiff * pull * seconds) * keep;
                float shown = _goal[i] + _off[i];
                float moved = shown - _shown[i];
                if (i < Turning) moved -= 2 * MathF.PI * MathF.Round(moved / (2 * MathF.PI));
                if (seconds > 1e-4f) _speed[i] = cut ? 0 : moved / seconds;
                _shown[i] = shown;
                most = MathF.Max(most, MathF.Abs(_off[i]));
            }
            var pose = Trailed(Written(goal, _shown), motion, seconds, cut);
            Flowing = most > 0.04f || _drags > 0.12f;
            return pose;
        }

        // ---- What trails: its bend, the end of its tail, how high that is and how it is wrung, and each fin hang on what
        // carries them like weights on springs. They come after it, go past where it stops and swing back. ----

        const int Trails = 6;
        readonly float[] _hangs = new float[Trails], _swings = new float[Trails];
        float _spring = 12, _drags;

        // How hard they are held: in a lash the tail is what is swung, so it is where it is swung to.
        static float Springs(WhaleMotion motion) => motion switch
        {
            WhaleMotion.Tail or WhaleMotion.TailWind => 48,
            WhaleMotion.Crash => 34,
            WhaleMotion.Ring or WhaleMotion.RingWind => 20,
            WhaleMotion.Spent => 9,
            _ => Blow(motion) ? 19 : 14,
        };

        WhalePose Trailed(WhalePose p, WhaleMotion motion, float seconds, bool cut)
        {
            float soft = motion is WhaleMotion.Tail or WhaleMotion.TailWind ? 0 : motion is WhaleMotion.Crash or WhaleMotion.Pass ? 0.4f : 1;
            // Its tail stays behind as its body comes round, and as it goes over; its fins as it goes up or down.
            float round = Math.Clamp(_speed[1], -9, 9), over = Math.Clamp(_speed[10], -6, 6), rises = Math.Clamp(_speed[7] + 0.5f * _speed[18], -6, 6);
            Span<float> goal = stackalloc float[Trails];
            goal[0] = p.Bend - soft * Math.Clamp(round * 0.13f, -0.5f, 0.5f);
            goal[1] = p.Tip - soft * Math.Clamp(round * 0.05f + _swings[0] * 0.07f, -0.7f, 0.7f);
            goal[2] = p.TailLift - soft * Math.Clamp(rises * 0.22f + _speed[6] * 0.05f, -0.9f, 0.9f);
            goal[3] = p.Twist - soft * Math.Clamp(over * 0.12f, -0.5f, 0.5f);
            goal[4] = p.FinRaise - p.FinTilt - soft * Math.Clamp(rises * 0.16f - over * 0.06f, -0.6f, 0.6f);
            goal[5] = p.FinRaise + p.FinTilt - soft * Math.Clamp(rises * 0.16f + over * 0.06f, -0.6f, 0.6f);
            _spring += (Springs(motion) - _spring) * (1 - MathF.Exp(-14 * seconds));
            _drags = 0;
            int steps = cut ? 0 : Math.Max(1, (int)MathF.Ceiling(seconds / 0.006f));
            for (int i = 0; i < Trails; i++)
            {
                if (cut) (_hangs[i], _swings[i]) = (goal[i], 0);
                // The end of its tail the loosest; the one fin a little after the other.
                float hold = _spring * (i == 1 ? 0.8f : i == 4 ? 1.12f : i == 5 ? 0.96f : 1), step = seconds / Math.Max(1, steps);
                for (int k = 0; k < steps; k++)
                {
                    _swings[i] += (hold * hold * (goal[i] - _hangs[i]) - 1.25f * hold * _swings[i]) * step;
                    _hangs[i] += _swings[i] * step;
                }
                _drags = MathF.Max(_drags, MathF.Abs(goal[i] - _hangs[i]));
            }
            (p.Bend, p.Tip, p.TailLift, p.Twist) = (_hangs[0], _hangs[1], _hangs[2], _hangs[3]);
            (p.FinRaise, p.FinTilt) = ((_hangs[4] + _hangs[5]) / 2, (_hangs[5] - _hangs[4]) / 2);
            p.FlexLeft = Math.Clamp(-_swings[4] * 0.05f, -0.4f, 0.4f);
            p.FlexRight = Math.Clamp(-_swings[5] * 0.05f, -0.4f, 0.4f);
            p.Fluke = Math.Clamp(-_swings[2] * 0.07f, -0.7f, 0.7f);
            return p;
        }

        // A motion that goes on in a new pose of its own counts as another.
        static int PartOf(WhaleMotion motion, float at) => motion switch
        {
            WhaleMotion.Enter => at < VoidDevourerArt.EnterBreach ? 0 : at < VoidDevourerArt.EnterFall ? 1 : at < VoidDevourerArt.EnterCall ? 2 : 3,
            WhaleMotion.CrashWind => at < VoidDevourerArt.AwaySeen ? 0 : 1,
            WhaleMotion.WorldWind => at < VoidDevourerArt.AwaySeen ? 0 : 1,
            _ => 0,
        };

        static bool Blow(WhaleMotion motion) => motion is WhaleMotion.Pass or WhaleMotion.Scatter or WhaleMotion.Tail or WhaleMotion.Inhale or WhaleMotion.Swallow
            or WhaleMotion.Ring or WhaleMotion.Breath or WhaleMotion.Crash or WhaleMotion.World;

        static bool Winds(WhaleMotion motion) => motion is WhaleMotion.PassWind or WhaleMotion.ScatterWind or WhaleMotion.TailWind or WhaleMotion.InhaleWind
            or WhaleMotion.SwallowWind or WhaleMotion.RingWind or WhaleMotion.BreathWind or WhaleMotion.CrashWind or WhaleMotion.WorldWind;

        public static bool Strikes(WhaleMotion motion) => Blow(motion) || Winds(motion);

        // A heavy head turned toward a way (radians): off slowly, never faster than most a second, and to rest without
        // going past it. turn: how fast it turns.
        public static float Turned(float from, float to, ref float turn, float stiff, float most, float seconds)
        {
            float off = from - to;
            off -= 2 * MathF.PI * MathF.Round(off / (2 * MathF.PI));
            // Further away than it can turn at its fastest, it is drawn as by a nearer one.
            float near = Math.Clamp(off, -2 * most / stiff, 2 * most / stiff), keep = MathF.Exp(-stiff * seconds);
            float pull = turn + stiff * near, at = (near + pull * seconds) * keep;
            turn = Math.Clamp((turn - stiff * pull * seconds) * keep, -most, most);
            float by = Math.Clamp(at - near, -most * seconds, most * seconds);
            return from + by;
        }

        static void Read(in WhalePose p, float[] into)
        {
            (into[0], into[1], into[2]) = (p.Facing, p.Body, p.Swim);
            (into[3], into[4], into[5], into[6]) = (p.Beat, p.Mouth, p.Split, p.HeadLift);
            (into[7], into[8], into[9], into[10]) = (p.Height, p.Bend, p.TailLift, p.Roll);
            (into[11], into[12], into[13], into[14]) = (p.FinRaise, p.FinSweep, p.Throat, p.Stars);
            (into[15], into[16], into[17], into[18]) = (p.Red, p.Maw, p.Sunk, p.Lift);
            (into[19], into[20], into[21]) = (p.Surge, p.Tip, p.Twist);
            (into[22], into[23], into[24], into[25]) = (p.Squash, p.Swell, p.FinTilt, p.FinSkew);
        }

        static WhalePose Written(WhalePose p, float[] from)
        {
            (p.Facing, p.Body, p.Swim) = (from[0], from[1], from[2]);
            // All but shut, it is shut: its teeth show over its lip again.
            (p.Beat, p.Mouth, p.Split, p.HeadLift) = (from[3], from[4] < 0.05f ? 0 : Math.Min(from[4], 1), Math.Clamp(from[5], 0, 1), from[6]);
            (p.Height, p.Bend, p.TailLift, p.Roll) = (from[7], from[8], from[9], Math.Clamp(from[10], -1.35f, 1.35f));
            (p.FinRaise, p.FinSweep, p.Throat, p.Stars) = (from[11], Math.Clamp(from[12], -0.25f, 1.35f), Math.Clamp(from[13], 0, 1), Math.Clamp(from[14], 0, 1));
            (p.Red, p.Maw, p.Sunk, p.Lift) = (Math.Clamp(from[15], 0, 1), Math.Clamp(from[16], 0, 1), Math.Clamp(from[17], 0, 1), MathF.Max(0, from[18]));
            (p.Surge, p.Tip, p.Twist) = (from[19], from[20], from[21]);
            (p.Squash, p.Swell, p.FinTilt, p.FinSkew) = (Math.Clamp(from[22], -0.2f, 0.45f), Math.Clamp(from[23], 0, 1.4f), from[24], from[25]);
            return p;
        }
    }
}
