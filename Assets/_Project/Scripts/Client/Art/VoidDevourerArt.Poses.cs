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
        // by; which way its head points and its body lies; the phase and the awakening of the fight.
        public static WhalePose Pose(WhaleMotion motion, float at, float time, float facing, float body, int phase = 1, int awakening = 0)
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
                    float over = Every(at - 1.4f, 5.2f, 2.4f), side = (int)((at - 1.4f) / 5.2f) % 2 == 0 ? 1 : -1;
                    p.Roll += 0.62f * over * side;
                    p.FinRaise += 0.4f * over;
                    p.HeadLift += 0.25f * over;
                    p.Beat = 1 - 0.4f * over;
                    return p;
                }

                case WhaleMotion.Spent:
                {
                    // Low in the void and heavy, its throat heaving, its lights down; now and then its tail tries.
                    float heave = MathF.Sin(at * 3.1f), try_ = Every(at + 0.9f, 1.9f, 0.7f);
                    p.Height = 0.78f + 0.13f * heave;
                    p.HeadLift = -0.3f + 0.14f * MathF.Sin(at * 3.1f - 0.7f);
                    p.Throat = 0.3f + 0.25f * heave;
                    p.Stars = 0.7f * rest.Stars;
                    p.Beat = 0.55f;
                    p.FinSweep = 0.72f;
                    p.FinRaise = -0.16f + 0.12f * MathF.Sin(at * 3.1f - 1.3f) + 0.25f * try_;
                    p.TailLift = 0.55f * try_;
                    p.Roll = 0.08f + 0.07f * MathF.Sin(at * 1.55f) - 0.1f * try_;
                    p.Blink = Every(at, 2.3f, 0.25f) > 0;
                    return p;
                }

                case WhaleMotion.Stun:
                {
                    // Listing to one side, its head low, its light nearly out. It breathes as it can, and heaves to be
                    // up again, and goes back over.
                    float gasp = MathF.Sin(time * 2.2f), heaves = Every(time, 2.3f, 0.85f);
                    p.Height = 0.5f + 0.08f * gasp + 0.12f * heaves;
                    p.HeadLift = -0.35f + 0.07f * MathF.Sin(time * 2.2f - 0.6f) + 0.4f * Every(time - 0.12f, 2.3f, 0.85f);
                    p.Beat = 0.35f + 0.3f * heaves;
                    p.Bend = 0.35f - 0.2f * heaves;
                    p.TailLift = 0.6f * Every(time + 0.1f, 2.3f, 0.85f);
                    p.FinSweep = 0.9f - 0.35f * heaves;
                    p.FinRaise = -0.2f + 0.05f * gasp + 0.45f * heaves;
                    p.Roll = 0.6f + 0.04f * gasp - 0.3f * heaves;
                    p.Stars = 0.12f;
                    p.Mouth = 0.18f + 0.06f * gasp;
                    return p;
                }

                case WhaleMotion.PartLost:
                {
                    // Something struck off it, or everyone spat out: it bucks.
                    float k = 1 - t;
                    p.HeadLift = 1.1f * k * MathF.Cos(t * 9);
                    p.Bend = 0.7f * k * MathF.Sin(t * 14);
                    p.Mouth = 0.8f * k;
                    p.Maw = 0.7f * k;
                    p.TailLift = 0.9f * k;
                    p.Roll = -0.5f * k * MathF.Cos(t * 7);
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
                    p.Bend = 0.5f * MathF.Sin(t * 12) * (1 - limp) + 0.3f * limp;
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
                    return Leaving(p, t);

                case WhaleMotion.Pass:
                    // A straight dark flight, its mouth a crack, its fins laid back.
                    p.Body = facing + MathF.PI;
                    p.FinSweep = 1;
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
                    // It draws itself up, the stars running up its throat to its shut mouth.
                    float k = Drawn(t, 0.8f);
                    p.HeadLift = 1.25f * k;
                    p.Surge = -0.7f * k;
                    p.Throat = Mix(0.25f, 1, k);
                    p.Stars = Mix(p.Stars, 1, k);
                    p.Mouth = 0.16f * k;
                    p.Maw = k;
                    p.FinRaise = 0.35f * k;
                    return Gathered(p, t, time);
                }

                case WhaleMotion.Scatter:
                {
                    float k = Smooth(0, 0.09f, at), back = Smooth(0.28f, 0.7f, at);
                    p.HeadLift = Mix(Mix(1.25f, -0.35f, k), 0, back);
                    p.Surge = Mix(Mix(-0.7f, 0.6f, k), 0, back);
                    p.Mouth = Mix(Mix(0.16f, 0.8f, k), 0, back);
                    p.Maw = 1 - back;
                    p.Throat = Mix(1, 0.25f, back);
                    p.FinRaise = Mix(0.35f, 0, back);
                    p.Stars = Mix(1, rest.Stars, back);
                    return Opened(Settling(p, at, 0.09f, 1), awakening);
                }

                case WhaleMotion.TailWind:
                {
                    // It turns about, tail toward the one it wants, and lifts it high.
                    float k = Smooth(0, 0.72f, t);
                    p.Facing = facing + MathF.PI * k;
                    p.Body = Turned(body, facing + MathF.PI, Smooth(0, 0.3f, t)) + MathF.PI * Smooth(0.05f, 0.8f, t);
                    p.TailLift = 3.4f * Smooth(0.35f, 0.95f, t);
                    p.HeadLift = -0.4f * k;
                    p.FinRaise = 0.3f * k;
                    p.Beat = 1 - 0.8f * k;
                    // It leans into the turn, all of it.
                    p.Roll = 0.7f * MathF.Sin(MathF.PI * k);
                    return Gathered(p, t, time);
                }

                case WhaleMotion.Tail:
                {
                    // Down with it, a slap that shakes; then about again.
                    float hit = Smooth(0, 0.07f, at), back = Smooth(0.32f, 0.85f, at);
                    p.Facing = facing + MathF.PI * (1 + back);
                    p.Body = facing + MathF.PI * back;
                    p.TailLift = Mix(3.4f, -0.8f, hit) * (1 - back) + 0.25f * MathF.Sin(at * 40) * hit * (1 - Smooth(0.07f, 0.3f, at));
                    p.HeadLift = Mix(-0.4f, 0.7f, hit) * (1 - back);
                    p.Beat = 0.2f + 0.8f * back;
                    p.Roll = 0.6f * MathF.Sin(MathF.PI * back);
                    p.Height -= 0.2f * hit * (1 - back);
                    return p;
                }

                case WhaleMotion.InhaleWind:
                {
                    // Wide open all the while: everything before it is drawn in.
                    float k = Smooth(0, 0.25f, t);
                    p.Mouth = k * (0.94f + 0.06f * MathF.Sin(time * 22));
                    p.Maw = Mix(0, 1, t * 1.4f);
                    p.HeadLift = 0.35f * k;
                    p.Throat = Mix(0.25f, 0.7f + 0.3f * MathF.Sin(time * 14), k);
                    p.FinSweep = 0.15f;
                    p.FinRaise = 0.5f * k;
                    p.Surge = -0.3f * k;
                    p.Roll = 0.05f * MathF.Sin(time * 11) * k;
                    return Opened(p, awakening);
                }

                case WhaleMotion.Inhale:
                {
                    // Shut with a snap.
                    float k = Smooth(0, 0.08f, at), back = Smooth(0.2f, 0.6f, at);
                    p.Mouth = 1 - k;
                    p.Maw = 1 - k;
                    p.Surge = Mix(Mix(-0.3f, 0.7f, k), 0, back);
                    p.HeadLift = Mix(Mix(0.35f, -0.15f, k), 0, back);
                    p.Throat = Mix(1, 0.25f, back);
                    return Opened(Settling(p, at, 0.08f, 0.8f), awakening);
                }

                case WhaleMotion.SwallowWind:
                {
                    // Back, its jaws opening slowly to their widest, trembling.
                    float k = Drawn(t, 0.85f);
                    p.Mouth = k;
                    p.Maw = k;
                    p.HeadLift = 0.9f * k;
                    p.Surge = -1.3f * k;
                    p.FinRaise = 0.6f * k;
                    p.FinSweep = 0.1f;
                    p.Bend = 0.06f * MathF.Sin(time * 26) * k;
                    p.TailLift = 0.5f * k;
                    return Opened(Gathered(p, t, time), awakening);
                }

                case WhaleMotion.Swallow:
                {
                    // A lunge over them, shut; the head goes up and it goes down its throat.
                    float k = Smooth(0, 0.12f, at), shut = Smooth(0.08f, 0.2f, at), gulp = MathF.Sin(MathF.PI * Math.Clamp((at - 0.3f) / 0.6f, 0, 1)), back = Smooth(0.45f, 1.1f, at);
                    p.Mouth = 1 - shut;
                    p.Maw = 1 - shut;
                    p.Surge = Mix(Mix(-1.3f, 2.3f, k), 0, back);
                    p.HeadLift = Mix(0.9f, -0.2f, k) * (1 - back) + 0.9f * gulp;
                    p.Throat = 0.25f + 0.75f * gulp;
                    p.FinSweep = Mix(1, 0.5f, back);
                    return Opened(Settling(p, at, 0.14f, 1.1f), awakening);
                }

                case WhaleMotion.RingWind:
                {
                    // It curls up on itself, the lights along it running together.
                    float k = Drawn(t, 0.85f);
                    p.Bend = 2.1f * k;
                    p.Facing = facing - 0.9f * k;
                    p.Stars = Mix(p.Stars, 1, k);
                    p.TailLift = 0.5f * k;
                    p.Height -= 0.3f * k;
                    p.HeadLift = -0.2f * k;
                    p.Roll = -0.4f * k;
                    return Gathered(p, t, time);
                }

                case WhaleMotion.Ring:
                {
                    // Uncurled in one whirl, tail and stars flung round it.
                    float k = 1 - MathF.Pow(1 - Math.Clamp(at / 0.75f, 0, 1), 3), back = Smooth(0.3f, 0.9f, at);
                    float turn = 2 * MathF.PI * k;
                    p.Facing = facing - 0.9f * (1 - back) + turn;
                    p.Body = body + turn;
                    p.Bend = Mix(2.1f, 0, Smooth(0, 0.2f, at)) - 0.7f * MathF.Sin(MathF.PI * k);
                    p.TailLift = 0.5f * (1 - back);
                    p.Stars = Mix(1, rest.Stars, back);
                    p.FinRaise = 0.7f * (1 - back);
                    p.Roll = -0.4f * (1 - Smooth(0, 0.12f, at)) + 0.75f * MathF.Sin(MathF.PI * k);
                    return p;
                }

                case WhaleMotion.BreathWind:
                {
                    // Every star in it goes to its throat; the head goes up and back, light leaking between the teeth.
                    float k = Drawn(t, 0.85f);
                    p.HeadLift = 1.5f * k;
                    p.Surge = -1f * k;
                    p.Throat = Mix(0.25f, 1, k);
                    p.Stars = Mix(1, 0.3f, k);
                    p.Mouth = 0.3f * k + 0.04f * MathF.Sin(time * 30) * k;
                    p.Maw = Mix(0.3f, 1, t);
                    p.FinRaise = 0.9f * k;
                    p.FinSweep = 0.05f;
                    p.TailLift = 0.6f * k;
                    return Opened(Gathered(p, t, time), awakening);
                }

                case WhaleMotion.Breath:
                {
                    // Held wide while it pours out (as long as the caller stays at a moment under half a second).
                    float k = Smooth(0, 0.1f, at), back = Smooth(0.6f, 1.2f, at);
                    p.HeadLift = Mix(Mix(1.5f, 0.1f, k), 0, back);
                    p.Surge = Mix(Mix(-1, 0.3f, k), 0, back) + (1 - back) * 0.06f * MathF.Sin(time * 40);
                    p.Mouth = Mix(Mix(0.3f, 0.85f, k), 0, back);
                    p.Maw = 1 - back;
                    p.Throat = 1 - 0.75f * back;
                    p.FinRaise = 0.5f * (1 - back);
                    p.FinSweep = Mix(0.05f, 0.5f, back);
                    p.Roll = 0.05f * MathF.Sin(time * 27) * (1 - back);
                    return Opened(p, awakening);
                }

                case WhaleMotion.CrashWind:
                {
                    // Down into the void and up out of it over the isle, to fall: a shape against the dark, growing.
                    if (t < AwaySeen) return Leaving(p, t);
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
                    float k = Smooth(0, 0.1f, at), back = Smooth(0.35f, 1.2f, at);
                    p.Height = Mix(Mix(1.1f, 0.15f, k), 1.1f, back) + 0.2f * MathF.Sin(at * 30) * (1 - Smooth(0, 0.4f, at));
                    p.HeadLift = Mix(-0.9f, 0, back);
                    p.TailLift = Mix(Mix(1.8f, -0.4f, Smooth(0, 0.2f, at)), 0, back);
                    p.FinRaise = Mix(Mix(1, -0.35f, k), 0, back);
                    p.FinSweep = Mix(0.05f, 0.5f, back);
                    p.Stars = Mix(1, rest.Stars, back);
                    return Settling(p, at, 0.1f, 0.7f);
                }

                case WhaleMotion.WorldWind:
                {
                    // Under the middle isle, its open mouth coming up at it.
                    if (t < AwaySeen) return Leaving(p, t);
                    float k = (t - AwaySeen) / (1 - AwaySeen);
                    p.Sunk = Mix(0.95f, 0.35f, k * k);
                    p.Mouth = Smooth(0.1f, 0.7f, k);
                    p.Maw = Mix(0.2f, 1, k);
                    p.HeadLift = 1.2f * k;
                    p.Stars = 1;
                    p.Throat = k;
                    p.FinSweep = 0.9f;
                    return Opened(p, awakening);
                }

                case WhaleMotion.World:
                {
                    // Up through it, shut on all of it, hanging a moment, and down.
                    float k = Smooth(0, 0.14f, at), shut = Smooth(0.16f, 0.34f, at);
                    float air = MathF.Sin(MathF.PI * Math.Clamp(at / 1.15f, 0, 1)), land = Smooth(1.05f, 1.2f, at), back = Smooth(1.2f, 1.8f, at);
                    p.Sunk = 0.35f * (1 - k);
                    p.Lift = 3.6f * air;
                    p.Mouth = 1 - shut;
                    p.Maw = 1 - shut;
                    p.HeadLift = Mix(1.9f, -0.5f, Smooth(0.3f, 1.05f, at)) * (1 - back);
                    p.TailLift = Mix(-0.6f, 1.8f, Smooth(0.3f, 1.05f, at)) * (1 - land);
                    p.FinRaise = 0.9f * air;
                    p.Height -= 0.6f * land * (1 - back);
                    p.Roll = 0.5f * MathF.Sin(MathF.PI * Math.Clamp((at - 0.35f) / 0.8f, 0, 1));
                    p.Stars = 1;
                    p.Throat = 1 - 0.75f * back;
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

        // The weight of a wind-up: down on its fins first; at the end of it straining to be let go.
        static WhalePose Gathered(WhalePose p, float t, float time)
        {
            float down = MathF.Sin(MathF.PI * Math.Clamp(t / 0.3f, 0, 1)), held = Smooth(0.76f, 0.92f, t);
            p.Height -= 0.28f * down;
            p.FinRaise -= 0.3f * down;
            p.Height += 0.04f * MathF.Sin(time * 31) * held;
            p.Roll += 0.04f * MathF.Sin(time * 23) * held;
            p.FinRaise += 0.07f * MathF.Sin(time * 19) * held;
            return p;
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

        // A long call: head up, throat swelling in waves, every star lit.
        static WhalePose Calling(WhalePose p, float t)
        {
            float k = Smooth(0, 0.2f, t) * (1 - Smooth(0.85f, 1, t));
            p.HeadLift = 1.45f * k;
            p.Mouth = (0.62f + 0.07f * MathF.Sin(t * 60)) * k;
            p.Maw = k;
            p.Throat = Mix(0.25f, 0.65f + 0.35f * MathF.Sin(t * 26), k);
            p.Stars = Mix(p.Stars, 1, k);
            p.FinRaise = 0.8f * k;
            p.FinSweep = Mix(0.5f, 0.1f, k);
            p.TailLift = 0.7f * k;
            p.Roll = 0.06f * MathF.Sin(t * 34) * k;
            // It drops its weight before the head goes up.
            p.Height -= 0.35f * MathF.Sin(MathF.PI * Math.Clamp(t / 0.16f, 0, 1));
            return p;
        }

        // Nose down and off into the void; out of sight from AwayGone on.
        static WhalePose Leaving(WhalePose p, float t)
        {
            float k = Math.Clamp(t / AwayGone, 0, 1);
            p.HeadLift = -1.1f * k;
            p.TailLift = 2f * MathF.Sin(MathF.PI * MathF.Min(1, k * 1.1f));
            p.Surge = 2.2f * k * k;
            p.FinSweep = 0.5f + 0.5f * k;
            p.Sunk = k * k;
            p.Swim += 5 * k;
            // Over on its side as it goes.
            p.Roll = 0.75f * Smooth(0, 1, k);
            return p;
        }
    }

    // ---- From one motion into the next (Docs/BossMotion.md). Each motion begins in a pose of its own; what is shown goes
    // into it from the pose it was in and at the speed it was going, so nothing of it is ever somewhere else at once. The
    // difference is let go of like a weight on a spring: at once for a blow, so it stands as it should where it lands. ----
    sealed class WhaleFlow
    {
        const int Parts = 20, Turning = 3;
        // How stiff: into a blow, into a wind-up, back to rest.
        const float Struck = 60, Wound = 20, Rested = 11;
        readonly float[] _goal = new float[Parts], _shown = new float[Parts], _speed = new float[Parts], _off = new float[Parts], _fall = new float[Parts];
        WhaleMotion _motion;
        int _part;
        float _at, _stiff = Rested;
        bool _met;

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
                _stiff = Blow(motion) ? Struck : motion == WhaleMotion.PartLost || motion == WhaleMotion.Enter ? 32 : Winds(motion) || motion == WhaleMotion.Roar ? Wound : Rested;
            }
            (_motion, _part, _at, _met) = (motion, part, at, true);
            float keep = MathF.Exp(-_stiff * seconds), most = 0;
            for (int i = 0; i < Parts; i++)
            {
                float pull = _fall[i] + _stiff * _off[i];
                _off[i] = (_off[i] + pull * seconds) * keep;
                _fall[i] = (_fall[i] - _stiff * pull * seconds) * keep;
                float shown = _goal[i] + _off[i];
                float moved = shown - _shown[i];
                if (i < Turning) moved -= 2 * MathF.PI * MathF.Round(moved / (2 * MathF.PI));
                if (seconds > 1e-4f) _speed[i] = cut ? 0 : moved / seconds;
                _shown[i] = shown;
                most = MathF.Max(most, MathF.Abs(_off[i]));
            }
            Flowing = most > 0.04f;
            return Written(goal, _shown);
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
            into[19] = p.Surge;
        }

        static WhalePose Written(WhalePose p, float[] from)
        {
            (p.Facing, p.Body, p.Swim) = (from[0], from[1], from[2]);
            // All but shut, it is shut: its teeth show over its lip again.
            (p.Beat, p.Mouth, p.Split, p.HeadLift) = (from[3], from[4] < 0.05f ? 0 : Math.Min(from[4], 1), Math.Clamp(from[5], 0, 1), from[6]);
            (p.Height, p.Bend, p.TailLift, p.Roll) = (from[7], from[8], from[9], Math.Clamp(from[10], -1.35f, 1.35f));
            (p.FinRaise, p.FinSweep, p.Throat, p.Stars) = (from[11], Math.Clamp(from[12], 0, 1), Math.Clamp(from[13], 0, 1), Math.Clamp(from[14], 0, 1));
            (p.Red, p.Maw, p.Sunk, p.Lift) = (Math.Clamp(from[15], 0, 1), Math.Clamp(from[16], 0, 1), Math.Clamp(from[17], 0, 1), MathF.Max(0, from[18]));
            p.Surge = from[19];
            return p;
        }
    }
}
