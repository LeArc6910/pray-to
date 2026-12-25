using System;

namespace Game.Client
{
    // What the void devourer is doing. The winding up of a blow and the blow are motions of their own.
    enum WhaleMotion : byte
    {
        Asleep, Enter, Idle, Roar, Stun, PartLost, Die,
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

                case WhaleMotion.Stun:
                    // Listing to one side, its head low, its light nearly out.
                    p.Height = 0.5f;
                    p.HeadLift = -0.35f;
                    p.Beat = 0.35f;
                    p.Bend = 0.35f;
                    p.FinSweep = 0.9f;
                    p.FinRaise = -0.2f;
                    p.Stars = 0.12f;
                    p.Mouth = 0.18f;
                    return p;

                case WhaleMotion.PartLost:
                {
                    // Something struck off it, or everyone spat out: it bucks.
                    float k = 1 - t;
                    p.HeadLift = 1.1f * k * MathF.Cos(t * 9);
                    p.Bend = 0.7f * k * MathF.Sin(t * 14);
                    p.Mouth = 0.8f * k;
                    p.Maw = 0.7f * k;
                    p.TailLift = 0.9f * k;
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
                    p.Sunk = 0.6f * (1 - Smooth(0, 0.12f, at));
                    return p;

                case WhaleMotion.ScatterWind:
                {
                    // It draws itself up, the stars running up its throat to its shut mouth.
                    float k = Smooth(0, 0.8f, t);
                    p.HeadLift = 1.25f * k;
                    p.Surge = -0.7f * k;
                    p.Throat = Mix(0.25f, 1, k);
                    p.Stars = Mix(p.Stars, 1, k);
                    p.Mouth = 0.16f * k;
                    p.Maw = k;
                    p.FinRaise = 0.35f * k;
                    return p;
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
                    return Opened(p, awakening);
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
                    return p;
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
                    return Opened(p, awakening);
                }

                case WhaleMotion.SwallowWind:
                {
                    // Back, its jaws opening slowly to their widest, trembling.
                    float k = Smooth(0, 0.85f, t);
                    p.Mouth = k;
                    p.Maw = k;
                    p.HeadLift = 0.9f * k;
                    p.Surge = -1.3f * k;
                    p.FinRaise = 0.6f * k;
                    p.FinSweep = 0.1f;
                    p.Bend = 0.06f * MathF.Sin(time * 26) * k;
                    p.TailLift = 0.5f * k;
                    return Opened(p, awakening);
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
                    return Opened(p, awakening);
                }

                case WhaleMotion.RingWind:
                {
                    // It curls up on itself, the lights along it running together.
                    float k = Smooth(0, 0.85f, t);
                    p.Bend = 2.1f * k;
                    p.Facing = facing - 0.9f * k;
                    p.Stars = Mix(p.Stars, 1, k);
                    p.TailLift = 0.5f * k;
                    p.Height -= 0.3f * k;
                    p.HeadLift = -0.2f * k;
                    return p;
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
                    return p;
                }

                case WhaleMotion.BreathWind:
                {
                    // Every star in it goes to its throat; the head goes up and back, light leaking between the teeth.
                    float k = Smooth(0, 0.9f, t);
                    p.HeadLift = 1.5f * k;
                    p.Surge = -1f * k;
                    p.Throat = Mix(0.25f, 1, k);
                    p.Stars = Mix(1, 0.3f, k);
                    p.Mouth = 0.3f * k + 0.04f * MathF.Sin(time * 30) * k;
                    p.Maw = Mix(0.3f, 1, t);
                    p.FinRaise = 0.9f * k;
                    p.FinSweep = 0.05f;
                    p.TailLift = 0.6f * k;
                    return Opened(p, awakening);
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
                    return Opened(p, awakening);
                }

                case WhaleMotion.CrashWind:
                {
                    // Down into the void and up out of it over the isle, to fall: a shape against the dark, growing.
                    if (t < AwaySeen) return Leaving(p, t);
                    float k = (t - AwaySeen) / (1 - AwaySeen);
                    p.Lift = 9f * (1 - k * k);
                    p.Sunk = 0.75f * (1 - Smooth(0, 0.7f, k));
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
                    return p;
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
                    p.Stars = 1;
                    p.Throat = 1 - 0.75f * back;
                    return Opened(p, awakening);
                }
            }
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
            return p;
        }
    }
}
