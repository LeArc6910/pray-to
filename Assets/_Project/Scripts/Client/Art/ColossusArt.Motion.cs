using System;
using System.Collections.Generic;

namespace Game.Client
{
    // How the royal colossus moves (Docs/BossMotion.md): by the tooth. It is a clock, so nothing of it glides: a wind-up is
    // so many clicks, each of them past its notch and back into it; a blow rings through its plates and dies away; and it
    // is wound back to rest a tooth at a time. Standing, it is never still: its spring draws tight through each beat, and
    // lets go with the tick.
    static partial class ColossusArt
    {
        // A movement: how long each frame is shown and the frame the blow lands on; the last few frames held at the end of a
        // wind-up, over and over (Hold); and how many frames after the blow it rings before it goes back (Rings).
        sealed class Motion
        {
            public Pose[] Frames;
            public float Seconds;
            public int Strike, Hold, Rings;
        }

        // Frames laid one stage after another, each from the pose the last one ended in.
        sealed class Reel
        {
            readonly List<Pose> _frames = new List<Pose>();
            Pose _at;

            public Reel(Pose from) => _at = from;

            // Smoothly there; and gathering speed, for what falls or is flung.
            public Reel Ease(int count, Pose to) => Run(count, to, u => u * u * (3 - 2 * u));
            public Reel Fall(int count, Pose to) => Run(count, to, u => u * u);

            Reel Run(int count, Pose to, Func<float, float> way)
            {
                for (int i = 1; i <= count; i++) _frames.Add(Lerp(_at, to, way(i / (float)count)));
                _at = to;
                return this;
            }

            // So many teeth of the way: each a frame past the notch, with one shoulder thrown up, and one or more in it.
            public Reel Teeth(int clicks, Pose to, int waits = 1)
            {
                for (int i = 1; i <= clicks; i++)
                {
                    float notch = i / (float)clicks;
                    var past = Lerp(_at, to, notch + 0.35f / clicks);
                    past.Tilt += i % 2 == 0 ? 1.4f : -1.4f;
                    past.Hat += 1;
                    _frames.Add(past);
                    for (int k = 0; k < waits; k++)
                    {
                        // Leaning back on the tooth that holds it, more with each frame.
                        var held = Lerp(_at, to, notch - 0.1f * k / clicks);
                        held.Tilt += k == 0 ? (i % 2 == 0 ? -0.6f : 0.6f) : 0;
                        _frames.Add(held);
                    }
                }
                _at = to;
                return this;
            }

            // Ringing like a bell that was struck: this way and that, less each time.
            public Reel Ring(int count, float hard, Pose to)
            {
                for (int i = 0; i < count; i++)
                {
                    float left = (float)Math.Exp(-i * 0.32f), way = i % 2 == 0 ? 1 : -1;
                    var p = Lerp(_at, to, (i + 1) / (float)count);
                    p.Lean += way * hard * 0.7f * left;
                    p.Tilt += way * hard * left;
                    p.Bow -= way * hard * 0.6f * left;
                    p.Hat += Math.Max(0, way) * hard * 0.6f * left;
                    _frames.Add(p);
                }
                _at = to;
                return this;
            }

            // Held against its spring: shaking, its teeth grating.
            public Reel Strain(int count, float gear = 0.05f)
            {
                for (int i = 0; i < count; i++)
                {
                    var p = _at;
                    p.Shake = 1;
                    p.Gear += gear * (i % 2 == 0 ? 1 : 0) + gear * 0.5f * (i % 4 / 2);
                    p.Tilt += i % 4 < 2 ? 0.6f : -0.6f;
                    p.Heat = Math.Min(1, p.Heat + (i % 2 == 0 ? 0.12f : 0));
                    _frames.Add(p);
                }
                return this;
            }

            public Reel Each(int count, Func<int, Pose, Pose> make)
            {
                Pose last = _at;
                for (int i = 0; i < count; i++) _frames.Add(last = make(i, _at));
                _at = last;
                return this;
            }

            public Motion Done(float seconds, int strike = 0, int hold = 0, int rings = 0) =>
                new Motion { Frames = _frames.ToArray(), Seconds = seconds, Strike = strike, Hold = hold, Rings = rings };
        }

        // Standing: two beats (a tick and a tock, one shoulder and then the other), each its tick and then the spring drawing
        // tight until the next.
        public const int TickFrames = 4, DrawFrames = 7, BeatFrames = TickFrames + DrawFrames;
        public const float TickSeconds = 0.045f;
        public const int HurtFrames = 8, HoldFrames = 4;
        // From BrokenFall on over and over: hanging, its arms swinging under it.
        public const int BrokenFall = 14;
        // The frame of its end it strikes the floor on.
        public static int DieLands => Motions[ColossusPose.Die].Strike;

        static Dictionary<ColossusPose, Motion> _motions;
        // Made when first asked for: the poses are of more than one file, and not all of them stand before that.
        static Dictionary<ColossusPose, Motion> Motions => _motions ??= MakeMotions();

        static Dictionary<ColossusPose, Motion> MakeMotions()
        {
            var rest = P();
            // The weight sinking into the works before anything goes up.
            Pose Sunk(float by = 1) => P(-2 * by, 0, 2 * by, eyes: 1, pads: -2 * by, gear: -0.05f);
            Pose Hang(float eyes, float dim, float turn = 0, int lift = -30) => P(-5, 0, 9, eyes: eyes, pads: -3, dim: dim, left: Own(262 + turn, lift), right: Own(278 + turn, lift));
            var hung = Hang(0, 0.35f);
            var drawn = P(-3, 0, 4, eyes: 1, heat: 0.6f, gear: 0.5f, pads: 4, left: Own(300, 20, 0.6f), right: Own(240, 20, 0.6f));
            var raised = P(4, -4, -2, eyes: 1, heat: 0.3f, gear: 0.25f, pads: 3, tilt: 1.5f, right: Own(0, 82, 1, true));
            var slammed = P(-6, 4, 6, eyes: 1, heat: 0.3f, gear: 0.25f, steam: 0.4f, pads: -4, right: Own(0, -12, 1, true));
            // Braced on both arms, and thrown back onto them by the shot.
            var aiming = P(2, -5, 2, eyes: 1, heat: 0.9f, gear: 1.5f, pads: 2, left: Own(228, 0), right: Own(312, 0));
            var shot = P(-1, 6, -2, eyes: 1, heat: 1, gear: 1.75f, steam: 0.5f, pads: -2, left: Own(250, -20), right: Own(290, -20));
            // Its arms set against the way the hands go, and carried off the other way with them.
            var strained = P(-3, 0, 5, eyes: 1, heat: 0.4f, key: -0.16f, gear: -0.1f, pads: 4, left: Own(232, 4), right: Own(308, 4));
            var noon = P(5, 0, -4, eyes: 1, heat: 1, gear: 0.75f, pads: 5, left: Own(90, 58), right: Own(90, 66));
            var struck = P(-1, 0, 4, eyes: 1, heat: 1, gear: 0.75f, pads: -1, left: Own(90, 40), right: Own(90, 48));
            var wound = P(-4, 0, 6, eyes: 0.25f, heat: 0.15f, key: -1.5f, gear: -1, pads: 3, dim: 0.4f);
            var burst = P(6, 0, -5, eyes: 1, heat: 1, gear: 0.5f, pads: 6, left: Own(198, 18), right: Own(342, 18));
            var vent = P(-6, 0, 8, eyes: 0.4f, steam: 1, pads: -4, key: 0.5f, gear: 1);
            var slumped = Set(P(-8, 0, 10, eyes: 0.12f, steam: 0.5f, pads: -4, key: 0.5f, gear: 0.5f, dim: 0.2f, left: Own(263, -34), right: Own(250, -28), tilt: 1), tip: -1, cant: -4, spin: 1, dark: 1);

            Pose Swung(Pose p, float turn)
            {
                p.Left.Turn += turn;
                p.Right.Turn += turn;
                return p;
            }

            var motions = new Dictionary<ColossusPose, Motion>
            {
                [ColossusPose.Idle] = new Reel(rest).Each(BeatFrames * 2, (i, _) => Beat(i)).Done(TickSeconds),
                [ColossusPose.Hurt] = Knocked(false),
                [ColossusPose.HurtR] = Knocked(true),
                [ColossusPose.TurnR] = Turning(false),
                [ColossusPose.TurnL] = Turning(true),
                [ColossusPose.StepR] = Stepping(false),
                [ColossusPose.StepL] = Stepping(true),
                [ColossusPose.Chime] = new Reel(P(-3, 0, 3, eyes: 1, heat: 0.5f, pads: -3, key: 0.2f, gear: 0.3f, steam: 0.6f, hat: -1)).Each(1, (_, at) => at)
                    .Fall(1, P(3, 0, -2, eyes: 1, heat: 0.7f, pads: 4, key: 0.4f, gear: 0.27f, steam: 0.4f, hat: 4))
                    .Ring(9, 3, P(0, 0, 0, eyes: 0.9f, pads: 0, key: 0.5f, gear: 0.25f, steam: 0.1f)).Done(TickSeconds),
                // The tick that does not come: it hangs on the tooth, shaking harder.
                [ColossusPose.Jam] = new Reel(P(1, 0, 1, eyes: 0.5f, pads: 2, gear: 0.08f)).Each(12, (i, at) =>
                {
                    at.Shake = i % 3 == 2 ? 0 : 1;
                    at.Eyes = i % 4 < 2 ? 0.35f : 0.8f;
                    at.Gear += i % 2 == 0 ? 0.05f : 0;
                    at.Pads += i / 4;
                    at.Tilt = i % 4 < 2 ? 0.7f : -0.7f;
                    at.Bow += i / 5;
                    return at;
                }).Done(0.06f),
                [ColossusPose.Free] = new Reel(P(-4, 0, 4, eyes: 1, heat: 0.5f, pads: -4, key: 0.3f, gear: 0.4f, steam: 0.7f, hat: 2)).Each(1, (_, at) => at)
                    .Fall(2, P(2, 0, -2, eyes: 1, heat: 0.4f, pads: 3, key: 0.9f, gear: 0.56f, steam: 0.7f, hat: 2)).Ring(7, 2.4f, P(eyes: 0.9f, key: 1, gear: 0.5f)).Done(TickSeconds),
                [ColossusPose.Roar] = new Reel(rest).Ease(2, Sunk(1.4f)).Teeth(3, P(-5, 0, 7, eyes: 1, heat: 0.4f, pads: 3, gear: 0.25f, left: Own(235, 0), right: Own(305, 0)))
                    .Fall(3, P(6, 0, -5, eyes: 1, heat: 1, steam: 0.6f, pads: 6, gear: 0.5f, hat: 3, left: Own(160, 42), right: Own(20, 42)))
                    // Every plate of it rattling, its arms with them.
                    .Each(12, (i, _) => Swung(P(5 - i % 2, i % 4 < 2 ? 1 : -1, -5 + i % 3, eyes: 1, heat: 1, steam: 1, pads: 5, gear: 0.5f + i / 12f, tilt: i % 2 == 0 ? 1.5f : -1.5f, hat: i % 3,
                        left: Own(158, 42 + i % 4 * 3), right: Own(22, 42 + (i + 2) % 4 * 3)), i % 4 < 2 ? 4 : -4)).Done(0.055f, 8),
                // Asleep in its chains: once in a while a tooth tries, does not go, and slips back.
                [ColossusPose.Chained] = new Reel(hung).Each(20, (i, at) =>
                {
                    int tries = i - 8;
                    if (tries >= 0 && tries < 6)
                    {
                        at.Gear += tries < 4 ? 0.05f * (tries + 1) : tries == 4 ? 0.06f : 0;
                        at.Eyes = tries < 4 ? 0.1f * tries : 0.1f;
                        at.Pads += tries == 3 || tries == 2 ? 1 : 0;
                        at.Tilt = tries == 4 ? 1 : 0;
                        at.Bow -= tries == 3 ? 1 : 0;
                    }
                    at.Bow += i % 10 < 5 ? 0 : 0.6f;
                    at.Left.Lift += i % 20 < 10 ? 0 : 6;
                    return at;
                }).Done(0.15f),
                [ColossusPose.Enter] = Entering(hung),

                [ColossusPose.BellGather] = new Reel(rest).Ease(2, Sunk()).Teeth(5, drawn).Strain(HoldFrames).Done(0.1f, hold: HoldFrames),
                [ColossusPose.BellRing] = new Reel(drawn).Fall(2, P(5, 0, -4, eyes: 1, heat: 1, gear: 0.55f, pads: 6, hat: 3, left: Own(200, 10, 0.5f), right: Own(340, 10, 0.5f)))
                    .Ring(8, 4, P(1, 0, 0, eyes: 1, heat: 0.7f, gear: 0.5f, pads: 1, left: Own(200, 0, 0.3f), right: Own(340, 0, 0.3f))).Teeth(4, P(gear: 0.5f)).Done(0.05f, 1, rings: 8),
                [ColossusPose.SlamRaise] = new Reel(rest).Ease(2, Sunk()).Teeth(5, raised).Strain(HoldFrames).Done(0.1f, hold: HoldFrames),
                [ColossusPose.SlamDrop] = new Reel(raised).Fall(3, slammed).Ring(7, 3.5f, P(-3, 2, 3, eyes: 1, gear: 0.25f, steam: 0.7f, pads: -2, right: Own(0, -10, 1, true)))
                    .Teeth(5, P(gear: 0.5f)).Done(0.045f, 2, rings: 7),
                // Its gears raced up while the chest is drawn back.
                [ColossusPose.CogAim] = new Reel(rest).Ease(2, Sunk()).Teeth(5, aiming).Strain(HoldFrames, 0.125f).Done(0.1f, hold: HoldFrames),
                [ColossusPose.CogShoot] = new Reel(aiming).Fall(2, shot).Ring(7, 3, P(-1, 3, 0, eyes: 1, heat: 0.7f, gear: 2.25f, steam: 0.8f)).Teeth(4, P(gear: 2.5f)).Done(0.045f, 1, rings: 7),
                // Forced the wrong way: a tooth back, slipping half of it, and again.
                [ColossusPose.WindTremble] = new Reel(rest).Ease(2, Sunk(1.3f)).Each(12, (i, at) =>
                {
                    float u = (i / 3 + 1) / 4f, slip = i % 3 == 0 ? 0.25f : i % 3 == 1 ? 0 : -0.12f;
                    var p = Lerp(at, strained, u);
                    p.Key = -0.16f * (u + slip);
                    p.Gear = -0.1f * (u + slip * 2);
                    p.Tilt = i % 3 == 0 ? 1.5f : i % 3 == 1 ? -0.8f : 0;
                    p.Shake = i % 3 == 2 ? 1 : 0;
                    return p;
                }).Ease(1, strained).Strain(HoldFrames).Done(0.09f, hold: HoldFrames),
                [ColossusPose.WindTurn] = new Reel(strained).Fall(3, P(4, 0, -3, eyes: 1, heat: 0.8f, key: -1, gear: -0.75f, steam: 0.7f, pads: 4, hat: 2, left: Own(206, 14), right: Own(278, -10)))
                    .Ring(7, 3, P(1, 0, 0, eyes: 1, heat: 0.5f, key: -1.75f, gear: -1.5f, steam: 0.4f, pads: 1)).Teeth(4, P(key: -2, gear: -1.75f)).Done(0.05f, 1, rings: 7),
                // Both hands hauled up to twelve, the weight going under them first.
                [ColossusPose.NoonGather] = new Reel(rest).Ease(2, Sunk(1.6f)).Teeth(2, P(-3, 0, 5, eyes: 1, heat: 0.3f, gear: 0.25f, pads: 1, left: Own(110, 0), right: Own(70, 0))).Teeth(4, noon)
                    // Standing at twelve: each hour that lights under it is a click it bears.
                    .Each(8, (i, at) =>
                    {
                        at.Tilt = i % 4 == 0 ? 1.4f : i % 4 == 1 ? -0.6f : 0;
                        at.Pads += i % 4 == 0 ? 1 : 0;
                        at.Hat = i % 4 == 0 ? 1 : 0;
                        at.Gear += 0.25f * (i / 4) + (i % 4 == 0 ? 0.06f : 0);
                        at.Bow += i % 4 > 1 ? 1 : 0;
                        return at;
                    }).Each(HoldFrames, (i, at) =>
                    {
                        at.Shake = 1;
                        at.Tilt = i % 4 < 2 ? 0.6f : -0.6f;
                        return at;
                    }).Done(0.12f, hold: HoldFrames),
                // One stroke of the bell; WorldView shows it again for each.
                [ColossusPose.NoonToll] = new Reel(noon).Fall(2, struck).Ring(8, 4, P(2, 0, 0, eyes: 1, heat: 0.7f, gear: 0.75f, pads: 2, left: Own(90, 48), right: Own(90, 56)))
                    .Teeth(5, P(gear: 1)).Done(0.05f, 1, rings: 8),
                // Wound back in the grey, each tooth harder than the last.
                [ColossusPose.StopWind] = new Reel(rest).Ease(2, Sunk()).Teeth(8, wound, 2).Strain(HoldFrames).Done(0.1f, hold: HoldFrames),
                [ColossusPose.StopSweep] = new Reel(wound).Fall(2, burst).Ring(7, 4, P(4, 0, -3, eyes: 1, heat: 1, gear: 0.75f, key: 0.5f, pads: 4)).Fall(3, vent).Each(9, (i, at) =>
                {
                    // Let down on its works, and heaving its steam out.
                    at.Rise += i == 0 ? 2 : i == 1 ? -1 : i % 6 < 3 ? 0 : 1;
                    at.Bow += i == 0 ? -2 : i == 1 ? 1 : 0;
                    at.Pads += i % 6 < 3 ? 0 : 1.4f;
                    at.Tilt = i % 3 - 1;
                    at.Gear = 1;
                    return at;
                }).Teeth(5, P(key: 0.5f, gear: 1)).Done(0.06f, 1, rings: 7),
                [ColossusPose.Broken] = Breaking(slumped),
                [ColossusPose.Wake] = Waking(slumped),
                [ColossusPose.Die] = Ending(),
            };
            return motions;
        }

        // A frame of standing there: the tick (the key whirled half round, the gears a tooth on, one shoulder thrown up), then
        // the spring drawing the plates up again, and shaking just before the next.
        static Pose Beat(int frame)
        {
            int beat = frame / BeatFrames, at = frame % BeatFrames;
            float from = beat * 0.25f, way = beat % 2 == 0 ? 1 : -1;
            if (at < TickFrames)
                return at switch
                {
                    0 => P(-1, 0, 1, eyes: 1, pads: -1, key: 0.16f, gear: from + 0.17f, tilt: way * 1.6f, hat: 1),
                    1 => P(1, way, -1, eyes: 1, pads: 1, key: 0.36f, gear: from + 0.31f, tilt: -way * 1.6f, hat: 1),
                    2 => P(0, 0, 0, eyes: 0.95f, key: 0.54f, gear: from + 0.23f, tilt: way * 0.8f),
                    _ => P(0, 0, 0, eyes: 0.9f, key: 0.5f, gear: from + 0.25f, tilt: -way * 0.5f),
                };
            float u = (at - TickFrames + 1) / (float)DrawFrames;
            bool last = at >= BeatFrames - 2;
            return P(u > 0.55f ? 1 : 0, 0, u > 0.75f ? 1 : 0, eyes: 0.9f - 0.15f * u, pads: 2.4f * u, key: 0.5f - 0.03f * u, gear: from + 0.25f + 0.09f * u + (last ? 0.02f * (at % 2) : 0), tilt: last ? way * 0.7f : 0);
        }

        // Its end, .05 s a frame (the arms go by themselves, WorldView; Ending): struck, it runs away backwards; ticks on,
        // slower and slower, its clock stopping before it does; and cannot get over the last tooth.
        public const float DieFrame = 0.05f;
        // When each of its last ticks comes, and when it lets go (seconds in).
        public static readonly float[] LastTicks = { 0.8f, 0.92f, 1.08f, 1.32f, 1.65f };
        public const float RunsBack = 0.25f, LetsGo = 2.05f;

        // How many frames at the end of a wind-up are held, over and over.
        public static int HoldOf(ColossusPose pose) => Motions[pose].Hold;
        // How long after its blow it rings before it goes back (frames).
        public static int RingsOf(ColossusPose pose) => Motions[pose].Rings;

        // A wind-up so far through (0 to 1), of so many seconds: up in most of it, then held straining, for as long as it takes.
        public static int WoundFrame(ColossusPose pose, float progress, float seconds, int from = 0)
        {
            const float Up = 0.8f;
            int hold = HoldOf(pose), up = FramesOf(pose) - hold;
            if (progress < Up) return Math.Min(up - 1, from + (int)(progress / Up * (up - from)));
            return up + (int)((progress - Up) * seconds / 0.05f) % Math.Max(1, hold);
        }

        // How many frames drawn between two of its poses make the way there: by how far the body goes, and its arms.
        public static int JointsBetween(ColossusPose from, int at, ColossusPose to, int then)
        {
            var (a, b) = (PoseOf(from, at), PoseOf(to, then));
            float far = Math.Abs(a.Rise - b.Rise) + Math.Abs(a.Bow - b.Bow) + Math.Abs(a.Pads - b.Pads) + Math.Abs(a.Lean - b.Lean);
            bool arms = Math.Abs(a.Left.Own - b.Left.Own) > 0.2f || Math.Abs(a.Right.Own - b.Right.Own) > 0.2f;
            int joints = far < 4 ? 0 : far < 9 ? 2 : 3;
            return arms ? Math.Max(4, joints) : joints;
        }

        // The body on its way from one pose to another; its works by the shortest way.
        public static Pose Between(Pose from, Pose to, float u)
        {
            float gear = from.Gear - to.Gear, key = from.Key - to.Key;
            from.Gear = to.Gear + gear - (float)Math.Round(gear * 4) / 4;
            from.Key = to.Key + key - (float)Math.Round(key * 2) / 2;
            return Lerp(from, to, u);
        }

        public static bool Hot(Pose pose) => pose.Heat > 0.85f;
    }
}
