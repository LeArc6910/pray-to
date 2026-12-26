using System;
using System.Collections.Generic;

namespace Game.Client
{
    // A neck that has come up through the water by itself (BlackHydraArt.DrawRiser): how far, how far round to its left from
    // where it looks (radians), how open its jaws are, how far the water has come up its throat.
    struct HydraRiser
    {
        public float Up, Turn, Jaw, Water;
    }

    // How the black hydra moves: one body all the time, three heads each with its own temper. The view tells it of a beat
    // when its mark is shown (Tell), of a neck cut or grown again (Cut, Grow), and of the states that take all of it (Begin).
    // The trunk has a line of stances of its own and so has each head, so that one can be drawing back while another bites
    // and the third yawns; the trunk is dragged about by whatever its heads do. The blows are in BlackHydraArt.Blows.cs.
    // Seconds are its own clock's, angles are degrees, places are tiles from the middle of its body as it faces.
    sealed partial class HydraMotion
    {
        public enum Whole { None, Asleep, Enter, Roar, Stun, Regrow, Fall }

        // From one stance to the next: gathering speed, losing it, both, a little past it and back, or all at one pace.
        enum Ease { Both, In, Out, Over, Line }

        // What a head's stance is made of. Pin is how far it stays over its spot on the ground whatever the trunk does.
        const int Ahead = 0, Side = 1, Up = 2, Pitch = 3, Yaw = 4, Roll = 5, Jaw = 6, Bow = 7, Water = 8, Pin = 9, HeadParts = 10;
        // The trunk's: HydraJoint's own, and whether it is in the water.
        const int Wet = (int)HydraJoint.Count, BodyParts = Wet + 1;
        const int Fierce = 0, Sly = 1, Drowsy = 2;

        struct Key
        {
            public float At;
            public float[] Set;
            public Ease Ease;
            // The blow it belongs to, and whether only its settling after it: another blow may cut that short.
            public int Blow;
            public bool After;
            // Laid out on the ground as it lay then: as the body turns or goes on, the stance does not come with it.
            public bool Laid, Spot;
            public float Heading, X, Y;
        }

        sealed class Track
        {
            public readonly List<Key> Keys = new List<Key>();
            public readonly float[] Rest, Now;
            readonly float[] _a, _b;

            public Track(float[] rest)
            {
                Rest = rest;
                Now = (float[])rest.Clone();
                _a = new float[rest.Length];
                _b = new float[rest.Length];
            }

            public bool Busy => Keys.Count > 0;

            // The keys of one blow among those already there: what only settled after another gives way, what is still to
            // land there is waited for, and it starts from how it stands now.
            public void Weave(float clock, int blow, List<Key> told, bool canWait = false)
            {
                if (told.Count == 0) return;
                float first = float.MaxValue, lands = float.MinValue;
                foreach (var key in told) first = MathF.Min(first, key.At);
                Keys.RemoveAll(k => k.Blow != blow && k.After && k.At > clock);
                foreach (var key in Keys) if (key.Blow != blow && !key.After) lands = MathF.Max(lands, key.At);
                bool under = false;
                foreach (var key in Keys) under |= key.At > clock;
                if (!under)
                {
                    Keys.Clear();
                    Keys.Add(new Key { At = clock, Set = (float[])Now.Clone(), Blow = blow, After = true });
                }
                // What had to wait may have no time left to draw back: if it can, it strikes a little late, not all at once.
                float from = MathF.Max(clock, lands + 0.02f), late = 0;
                if (canWait && first < lands)
                {
                    float next = float.MaxValue;
                    foreach (var key in told) if (key.At > from) next = MathF.Min(next, key.At);
                    if (next < float.MaxValue) late = MathF.Max(0, lands + 0.22f - next);
                }
                foreach (var key in told)
                {
                    if (key.At <= from) continue;
                    var kept = key;
                    kept.At += late;
                    Keys.Add(kept);
                }
                Keys.Sort((a, b) => a.At.CompareTo(b.At));
            }

            // Where it is on its way through them.
            public void Read(HydraMotion of)
            {
                float clock = of.Clock;
                while (Keys.Count > 1 && Keys[1].At <= clock) Keys.RemoveAt(0);
                if (Keys.Count == 0)
                {
                    Array.Copy(Rest, Now, Rest.Length);
                    return;
                }
                of.Resolve(Keys[0], _a);
                if (Keys.Count == 1)
                {
                    Array.Copy(_a, Now, Now.Length);
                    if (of.Doing != Whole.None) return;
                    if (Keys[0].After) Keys.Clear();
                    // Held at the end of a blow with nothing after it: back to where it rests.
                    else if (clock > Keys[0].At + 0.05f)
                    {
                        Keys[0] = new Key { At = clock, Set = (float[])Now.Clone(), Blow = Keys[0].Blow };
                        Keys.Add(new Key { At = clock + 0.8f, Set = Rest, After = true, Blow = Keys[0].Blow });
                    }
                    return;
                }
                of.Resolve(Keys[1], _b);
                float t = Keys[1].At <= Keys[0].At ? 1 : Eased((clock - Keys[0].At) / (Keys[1].At - Keys[0].At), Keys[1].Ease);
                for (int i = 0; i < Now.Length; i++) Now[i] = _a[i] + (_b[i] - _a[i]) * t;
            }
        }

        static float Eased(float t, Ease ease)
        {
            t = MathF.Max(0, MathF.Min(1, t));
            switch (ease)
            {
                case Ease.In: return t * t * (0.35f + 0.65f * t);
                case Ease.Out: return 1 - (1 - t) * (1 - t);
                case Ease.Over: { float u = t - 1; return 1 + u * u * (2.4f * u + 1.4f); }
                case Ease.Line: return t;
                default: return t * t * (3 - 2 * t);
            }
        }

        // A stance as it is from where the body has come to since.
        void Resolve(Key key, float[] into)
        {
            Array.Copy(key.Set, into, into.Length);
            if (!key.Laid) return;
            float by = -(_heading - key.Heading), c = MathF.Cos(by * Rad), s = MathF.Sin(by * Rad), x = into[Ahead], y = into[Side];
            if (key.Spot)
            {
                // From the middle of the body as it was to the spot, less how far it has gone since.
                float h = key.Heading * Rad, gx = _goneX - key.X, gy = _goneY - key.Y;
                x -= gx * MathF.Cos(h) + gy * MathF.Sin(h);
                y -= -gx * MathF.Sin(h) + gy * MathF.Cos(h);
            }
            into[Ahead] = x * c - y * s;
            into[Side] = x * s + y * c;
            into[Yaw] += by;
        }

        const float Rad = MathF.PI / 180;

        static readonly float[][] Rests = { RestOf(0), RestOf(1), RestOf(2) };
        static readonly float[] BodyRest = RestOfBody();

        static float[] RestOf(int head)
        {
            var stand = HydraPose.Stand();
            var set = new float[HeadParts];
            for (int i = 0; i < HydraPose.HeadJoints; i++) set[i] = stand[HydraJoint.HeadAhead + i, head];
            return set;
        }

        static float[] RestOfBody()
        {
            var stand = HydraPose.Stand();
            var set = new float[BodyParts];
            for (int i = 0; i < (int)HydraJoint.Count; i++) if (i < (int)HydraJoint.HeadAhead || i >= (int)HydraJoint.TailRoot) set[i] = stand[(HydraJoint)i];
            return set;
        }

        readonly Track _body = new Track(BodyRest);
        readonly Track[] _heads = { new Track(Rests[0]), new Track(Rests[1]), new Track(Rests[2]) };
        readonly HydraPose _shown = HydraPose.Stand();
        HydraLook _look = HydraLook.Whole;

        // How it has turned and gone since it was first drawn, for what is laid out on the ground.
        float _heading, _goneX, _goneY;
        float _started, _wholeFor = 1, _under = -9;

        public float Clock { get; private set; }
        public Whole Doing { get; private set; }
        // How far through what takes all of it, 0 to 1.
        public float WholeShare => MathF.Min(1, (Clock - _started) / _wholeFor);
        public HydraPose Pose => _shown;
        // Throats, stumps and whether it is in the water, for the picture.
        public HydraLook Look => _look;
        // How far down in the water its body is, in tiles, below nought: the picture is drawn sunk already (Look.Sunk), it is
        // not to be moved by it.
        public float High { get; private set; }
        // Nothing of the body is over the water: its picture is empty and need not be drawn.
        public bool Under => High < Deep + 0.5f && _look.Sunk;
        // Which foot came down since last asked, as bits.
        public int Stepped { get; private set; }

        // ---- Stances ----

        static float[] H(float ahead, float side, float up, float pitch, float yaw, float jaw, float water = 0, float roll = 0, float bow = 0, float pin = 0) =>
            new[] { ahead, side, up, pitch, yaw, roll, jaw, bow, water, pin };

        // That way (degrees to its left) and so far off, looking the same way. Laid out to its side or behind it, a neck goes
        // round the trunk, not through it.
        static float[] P(float way, float far, float up, float pitch, float jaw, float water = 0, float roll = 0, float turn = 0, float pin = 0)
        {
            float off = MathF.Abs(way), round = MathF.Max(0, off - 80) / 100;
            return H(MathF.Cos(way * Rad) * far, MathF.Sin(way * Rad) * far, up, pitch, way + turn, jaw, water, roll, MathF.Sign(way) * 3.4f * MathF.Min(1, round), pin);
        }

        static float[] With(float[] set, params (int, float)[] parts)
        {
            set = (float[])set.Clone();
            foreach (var (part, value) in parts) set[part] = value;
            return set;
        }

        static float[] B(params (HydraJoint, float)[] parts)
        {
            var set = (float[])BodyRest.Clone();
            foreach (var (joint, value) in parts) set[(int)joint] = value;
            return set;
        }

        static float[] Sunken(float[] body) { body[Wet] = 1; return body; }

        static float[] Feet(float[] set, int foot, float ahead, float aside, float up)
        {
            set[(int)HydraJoint.FootA0 + foot * 3] = ahead;
            set[(int)HydraJoint.FootS0 + foot * 3] = aside;
            set[(int)HydraJoint.FootU0 + foot * 3] = up;
            return set;
        }

        static float[] Mix(float[] a, float[] b, float t)
        {
            var set = new float[a.Length];
            for (int i = 0; i < set.Length; i++) set[i] = a[i] + (b[i] - a[i]) * t;
            return set;
        }

        // ---- What takes all of it ----

        public void Begin(Whole whole, float seconds)
        {
            if (whole == Doing) return;
            Doing = whole;
            _wholeFor = MathF.Max(0.1f, seconds);
            _started = Clock;
            _under = -9;
            _shocks.Clear();
            _blows++;
            Start(_body);
            foreach (var head in _heads) Start(head);
            switch (whole)
            {
                case Whole.None: Settles(0.55f); break;
                case Whole.Asleep: Sleeps(); break;
                case Whole.Enter: Enters(); break;
                case Whole.Roar: Roars(); break;
                case Whole.Stun: Reels(); break;
                case Whole.Regrow: Cowers(); break;
                case Whole.Fall: Falls(); break;
            }
        }

        // From how it stands now.
        void Start(Track track)
        {
            track.Keys.Clear();
            track.Keys.Add(new Key { At = Clock, Set = (float[])track.Now.Clone(), Blow = _blows, After = true });
        }

        void Settles(float seconds)
        {
            // Not at once: the fierce one is up first, the drowsy one last.
            _body.Keys.Add(new Key { At = Clock + seconds, Set = BodyRest, After = true, Blow = _blows });
            for (int i = 0; i < 3; i++) _heads[i].Keys.Add(new Key { At = Clock + seconds * (0.8f + 0.25f * i), Set = Rests[i], After = true, Blow = _blows });
        }

        // A stance at that share of the whole, of the trunk or of a head.
        void At(float share, float[] body, Ease ease = Ease.Both) => _body.Keys.Add(new Key { At = _started + share * _wholeFor, Set = body, Ease = ease, Blow = _blows });
        void At(int head, float share, float[] set, Ease ease = Ease.Both) => _heads[head].Keys.Add(new Key { At = _started + share * _wholeFor, Set = set, Ease = ease, Blow = _blows });

        // In the water to its eyes, as a crocodile lies: the spines of its back and three pairs of horns.
        static readonly float[] Lies = Sunken(B((HydraJoint.Up, -2.9f), (HydraJoint.TailLift, 6), (HydraJoint.TailOn, 60)));
        static readonly float[][] Dozes = { H(5.3f, 2.7f, 0.1f, 3, 34, 1, pin: 1), H(6.3f, -0.2f, -0.05f, 5, -8, 0, pin: 1), H(4.9f, -2.8f, -0.1f, 1, -40, 0, pin: 1, roll: -10) };

        void Sleeps()
        {
            // Put to sleep it is there already.
            _body.Keys.Clear();
            At(0, Lies);
            for (int i = 0; i < 3; i++)
            {
                _heads[i].Keys.Clear();
                At(i, 0, Dozes[i]);
                Array.Copy(Dozes[i], _heads[i].Now, HeadParts);
                _lids[i] = 1;
            }
            Array.Copy(Lies, _body.Now, BodyParts);
        }

        void Enters()
        {
            // The three pairs of eyes go under. Then one head after another breaks the water, each in its own way; then the
            // body heaves up under them, shakes itself, and all three hiss at once.
            var deep = Sunken(B((HydraJoint.Up, -3.7f), (HydraJoint.TailOn, 50)));
            At(0.1f, deep);
            At(0.5f, deep);
            At(0.6f, Sunken(B((HydraJoint.Up, -1.0f), (HydraJoint.Pitch, 13), (HydraJoint.TailOn, 60))), Ease.In);
            At(0.655f, B((HydraJoint.Pitch, -4), (HydraJoint.TailLift, 10)), Ease.Out);
            At(0.69f, B((HydraJoint.Roll, 9), (HydraJoint.TailRoot, 22), (HydraJoint.TailOn, 60)));
            At(0.725f, B((HydraJoint.Roll, -9), (HydraJoint.TailRoot, -22), (HydraJoint.TailOn, -10)));
            At(0.76f, B((HydraJoint.Roll, 5), (HydraJoint.TailRoot, 12)));
            At(0.82f, B((HydraJoint.Up, -0.45f), (HydraJoint.Pitch, -5), (HydraJoint.Ahead, -0.5f), (HydraJoint.Breath, 2.5f), (HydraJoint.TailLift, 4)));
            At(0.86f, B((HydraJoint.Up, 0.1f), (HydraJoint.Pitch, 7), (HydraJoint.Ahead, 0.3f), (HydraJoint.TailLift, 20), (HydraJoint.TailCurl, 70)), Ease.In);
            At(0.95f, B((HydraJoint.Pitch, 5), (HydraJoint.TailLift, 18), (HydraJoint.TailCurl, 70)));
            At(1, BodyRest);
            for (int i = 0; i < 3; i++) At(i, 0.08f + 0.02f * i, With(Dozes[i], (Up, -2.2f), (Pitch, -14)), Ease.In);
            // The fierce one bursts out of it, flings the water off and looks about for whom to bite.
            At(Fierce, 0.13f, H(4.2f, 1.8f, -2.2f, 50, 20, 10, pin: 1));
            At(Fierce, 0.17f, H(3.6f, 2.2f, 6.2f, 38, 24, 46, pin: 1), Ease.Out);
            At(Fierce, 0.2f, H(3.9f, 2.5f, 5.0f, -8, 40, 20, pin: 1, roll: 26));
            At(Fierce, 0.225f, H(4.1f, 2.2f, 5.2f, -8, 6, 14, pin: 1, roll: -26));
            At(Fierce, 0.25f, H(4.2f, 2.5f, 5.1f, -6, 30, 18, pin: 1, roll: 12));
            At(Fierce, 0.31f, H(4.6f, 2.8f, 4.6f, -8, 62, 26, pin: 1));
            At(Fierce, 0.38f, H(4.6f, 2.8f, 4.6f, -8, 60, 14, pin: 1));
            At(Fierce, 0.41f, H(4.9f, 2.4f, 4.8f, -10, -14, 34, pin: 1), Ease.Out);
            At(Fierce, 0.6f, Rests[Fierce]);
            // The sly one: only its eyes at first, and round, and up.
            At(Sly, 0.25f, H(5.6f, 0.9f, -1.6f, 0, 20, 0, pin: 1));
            At(Sly, 0.31f, H(5.8f, 0.6f, 0.25f, 6, 24, 0, pin: 1));
            At(Sly, 0.38f, H(5.9f, -0.8f, 0.3f, 6, -26, 0, pin: 1));
            At(Sly, 0.43f, H(5.2f, -0.4f, 3.2f, 0, 12, 4, pin: 1));
            At(Sly, 0.5f, H(3.6f, 0.4f, 7.2f, -8, -10, 10, pin: 1));
            At(Sly, 0.62f, Rests[Sly]);
            // The drowsy one, last, with a yawn.
            At(Drowsy, 0.41f, H(4.3f, -2.4f, -2.0f, 10, -30, 0, pin: 1));
            At(Drowsy, 0.5f, H(4.6f, -2.6f, 3.0f, -16, -30, 4, pin: 1));
            At(Drowsy, 0.58f, H(4.0f, -2.6f, 5.8f, 34, -24, 54, pin: 1));
            At(Drowsy, 0.64f, H(4.1f, -2.6f, 5.6f, 30, -24, 50, pin: 0.5f));
            At(Drowsy, 0.7f, With(Rests[Drowsy], (Jaw, 2), (Roll, -16)));
            for (int i = 0; i < 3; i++)
            {
                float side = 1 - i;
                At(i, 0.815f + 0.01f * i, H(2.9f + (i == 1 ? -0.4f : 0.5f), side * 1.6f, i == 1 ? 5.6f : 4.2f, -22, side * 6, 4, roll: side * -8));
                At(i, 0.86f + 0.008f * i, H(i == 1 ? 5.2f : 5.5f, side * 3.5f, i == 1 ? 6.6f : 4.6f, 4, side * 24, 50), Ease.In);
                At(i, 0.95f, H(i == 1 ? 5.4f : 5.6f, side * 3.7f, i == 1 ? 6.4f : 4.4f, 1, side * 22, 46));
                At(i, 1, Rests[i]);
            }
        }

        void Roars()
        {
            At(0.17f, B((HydraJoint.Up, -0.55f), (HydraJoint.Pitch, -6), (HydraJoint.Ahead, -0.5f), (HydraJoint.Breath, 3), (HydraJoint.TailRoot, 20)));
            At(0.3f, B((HydraJoint.Up, 0.1f), (HydraJoint.Pitch, 9), (HydraJoint.Ahead, 0.3f), (HydraJoint.TailLift, 24), (HydraJoint.TailCurl, 80)), Ease.In);
            At(0.84f, B((HydraJoint.Pitch, 6), (HydraJoint.TailLift, 20), (HydraJoint.TailRoot, -10), (HydraJoint.TailCurl, 70)));
            At(1, BodyRest);
            // The necks close, and open like a hood; the fierce one is the first to roar and the drowsy one the last to stop.
            for (int i = 0; i < 3; i++)
            {
                float side = 1 - i, late = i == Fierce ? 0 : i == Sly ? 0.05f : 0.12f;
                At(i, 0.15f + late * 0.5f, H(i == 1 ? 3.0f : 3.7f, side * 1.5f, i == 1 ? 5.4f : 3.6f, -28, side * -8, 3));
                At(i, 0.27f + late, H(i == 1 ? 3.4f : 4.4f, side * 4.0f, i == 1 ? 8.8f : 6.4f, i == 1 ? 30 : 22, side * 30, 54), Ease.In);
                At(i, 0.5f + late, H(i == 1 ? 3.8f : 4.8f, side * 4.2f + (i == 1 ? 0.7f : 0), i == 1 ? 8.5f : 5.9f, 16, side * 26, 48));
                At(i, 0.78f + late, H(i == 1 ? 3.6f : 4.7f, side * 4.0f - (i == 1 ? 0.6f : 0), i == 1 ? 8.4f : 5.8f, 18, side * 30, 46));
                At(i, 1, Rests[i]);
            }
        }

        // On its belly with its heads on the ground, as low as the rules have them (World.BlackHydra.cs, Move).
        static readonly float[] Lain = Feet(Feet(Feet(Feet(B((HydraJoint.Up, -1.15f), (HydraJoint.Roll, -5), (HydraJoint.TailOn, 30), (HydraJoint.TailCurl, 20)), 0, 0.5f, 0.55f, 0), 1, 0.35f, 0.6f, 0), 2, 0.1f, 0.5f, 0), 3, 0.3f, 0.5f, 0);
        static readonly float[][] Hung = { H(4.8f, 3.4f, 0.85f, -2, 34, 16, pin: 1, roll: 22), H(4.5f, 0.2f, 0.85f, 2, -6, 10, pin: 1, roll: -10), H(4.8f, -3.4f, 0.82f, 0, -38, 6, pin: 1, roll: -30) };

        void Reels()
        {
            // Long or short, it is down after the same while and up in the last of it.
            float s = 1 / _wholeFor, end = 1 - MathF.Min(0.3f, 0.75f * s);
            At(0.12f * s, B((HydraJoint.Pitch, 7), (HydraJoint.Roll, 9), (HydraJoint.Ahead, -0.5f), (HydraJoint.TailLift, 18)), Ease.Out);
            At(0.44f * s, With(Lain, ((int)HydraJoint.Up, -1.28f), ((int)HydraJoint.Pitch, -4)), Ease.In);
            At(0.58f * s, With(Lain, ((int)HydraJoint.Up, -1.0f)), Ease.Out);
            At(0.72f * s, Lain, Ease.In);
            At(end, Lain);
            At(end + (1 - end) * 0.5f, B((HydraJoint.Up, -0.6f), (HydraJoint.Pitch, 8)));
            At(1, BodyRest);
            for (int i = 0; i < 3; i++)
            {
                float side = 1 - i, late = 0.05f * i;
                At(i, 0.1f * s, H(3.4f, side * 3.2f + 0.6f, i == 1 ? 8.2f : 6.2f, 24, side * 40 + 14, 46, roll: 26), Ease.Out);
                At(i, (0.36f + late) * s, With(Hung[i], (Up, 0.72f), (Jaw, 30)), Ease.In);
                At(i, (0.48f + late) * s, With(Hung[i], (Up, 1.4f), (Roll, Hung[i][Roll] * 0.4f)), Ease.Out);
                At(i, (0.6f + late) * s, Hung[i], Ease.In);
                if (_wholeFor > 1.8f)
                {
                    float from = 0.9f * s, span = end - from;
                    if (i == Fierce)
                    {
                        // It will not lie still: up it comes, and down it goes.
                        At(i, from + span * 0.2f, Hung[i]);
                        At(i, from + span * 0.45f, With(Hung[i], (Up, 1.5f), (Roll, -8), (Jaw, 34), (Pitch, 14)));
                        At(i, from + span * 0.6f, With(Hung[i], (Up, 0.75f), (Jaw, 18)), Ease.In);
                    }
                    else if (i == Sly)
                    {
                        At(i, from + span * 0.4f, With(Hung[i], (Side, -0.6f), (Yaw, 14)));
                        At(i, from + span * 0.85f, With(Hung[i], (Side, 0.7f), (Yaw, -18)));
                    }
                }
                // The drowsy one is quite content there, and the last to be up.
                At(i, end + (1 - end) * 0.06f * i, With(Hung[i]));
                At(i, end + (1 - end) * (0.6f + 0.08f * i), Mix(Hung[i], Rests[i], 0.7f));
                At(i, 1, Rests[i]);
            }
        }

        void Cowers()
        {
            // Bent over what grows out of it.
            At(0.2f, B((HydraJoint.Up, -0.5f), (HydraJoint.Pitch, -5), (HydraJoint.Breath, 2.5f), (HydraJoint.TailOn, 90)));
            At(0.75f, B((HydraJoint.Up, -0.4f), (HydraJoint.Pitch, 3), (HydraJoint.Breath, -1), (HydraJoint.TailOn, 90)));
            At(1, BodyRest);
            for (int i = 0; i < 3; i++)
            {
                At(i, 0.25f, With(Rests[i], (Up, Rests[i][Up] - 0.8f), (Pitch, -20), (Yaw, i == 0 ? -30 : i == 2 ? 30 : 0)));
                At(i, 0.75f, With(Rests[i], (Up, Rests[i][Up] - 0.6f), (Pitch, -14), (Yaw, i == 0 ? -24 : i == 2 ? 24 : 10)));
                At(i, 1, Rests[i]);
            }
        }

        void Falls()
        {
            // One head after another has no strength left; the body goes down under the last of them, which looks round once
            // more, and the water closes over it, its eyes at the end.
            At(0.05f, B((HydraJoint.Pitch, 8), (HydraJoint.Roll, 8), (HydraJoint.Ahead, -0.4f), (HydraJoint.TailLift, 20)), Ease.Out);
            At(0.16f, B((HydraJoint.Roll, -7), (HydraJoint.Up, -0.2f), (HydraJoint.TailRoot, -30)));
            At(0.27f, B((HydraJoint.Up, -0.7f), (HydraJoint.Pitch, -8), (HydraJoint.Roll, 4)), Ease.In);
            At(0.36f, B((HydraJoint.Up, -0.6f), (HydraJoint.Pitch, 3), (HydraJoint.Roll, -4)));
            At(0.45f, With(Lain, ((int)HydraJoint.Roll, -10)), Ease.In);
            At(0.55f, With(Lain, ((int)HydraJoint.Roll, -12)));
            At(0.57f, Sunken(With(Lain, ((int)HydraJoint.Roll, -12))));
            At(0.93f, Sunken(B((HydraJoint.Up, -5.4f), (HydraJoint.Pitch, 7), (HydraJoint.Roll, -14), (HydraJoint.TailLift, 24))), Ease.Both);
            At(1, Sunken(B((HydraJoint.Up, -6.6f), (HydraJoint.Pitch, 7), (HydraJoint.Roll, -14), (HydraJoint.TailLift, 24))), Ease.Line);
            // The drowsy one goes as it would to sleep, the sly one tries to slip off, the fierce one will not have it.
            var order = new List<int> { Drowsy, Sly, Fierce };
            order.RemoveAll(i => _gone[i] || i == _last);
            if (_last >= 0) order.Add(_last);
            for (int n = 0; n < order.Count; n++)
            {
                int i = order[n];
                float side = 1 - i, goes = 0.44f - 0.15f * (order.Count - 1 - n);
                bool last = n == order.Count - 1;
                At(i, 0.045f, H(3.2f, side * 3 + 0.5f, i == 1 ? 8.4f : 6.4f, 34, side * 30 + 10, 54, roll: 16), Ease.Out);
                if (last)
                {
                    At(i, goes * 0.4f, H(3.4f, side * 1.8f - 0.8f, 6.4f, 8, side * 10 - 34, 30, roll: -14));
                    At(i, goes * 0.7f, H(3.7f, side * 2.2f + 0.7f, 5.6f, 22, side * 20 + 26, 48, roll: 12));
                }
                At(i, goes - 0.07f, H(3.9f, side * 2.8f, 4.8f, -4, side * 30, 24, roll: -6));
                At(i, goes, With(Hung[i], (Up, 0.72f), (Jaw, 28), (Roll, side * 30 + 14)), Ease.In);
                At(i, goes + 0.025f, With(Hung[i], (Up, 1.25f), (Roll, side * 26 + 10)), Ease.Out);
                At(i, goes + 0.05f, With(Hung[i], (Roll, side * 38 + 16), (Jaw, 20)), Ease.In);
                if (!last)
                {
                    At(i, 0.6f + 0.03f * n, With(Hung[i], (Roll, side * 38 + 16), (Jaw, 20)));
                    At(i, 0.8f + 0.03f * n, With(Hung[i], (Up, -2.4f), (Roll, side * 60 + 16), (Jaw, 12), (Pitch, 14)), Ease.In);
                    At(i, 1, With(Hung[i], (Up, -3), (Roll, side * 60 + 16)));
                    continue;
                }
                // Once more, not so high; and it goes under with its nose to the sky.
                At(i, 0.6f, H(4.3f, side * 2.2f, 3.4f, 12, side * 16, 14, pin: 1, roll: 6));
                At(i, 0.68f, H(4.4f, side * 1.6f, 3.2f, -6, side * 8 - 22, 8, pin: 1, roll: -6));
                At(i, 0.78f, H(4.5f, side * 1.6f, 1.5f, 24, side * 8 - 10, 12, pin: 1));
                At(i, 0.86f, H(4.4f, side * 1.6f, 0.2f, 48, side * 8 - 4, 22, pin: 1, roll: 8));
                At(i, 0.97f, H(4.2f, side * 1.6f, -2.8f, 62, side * 8, 10, pin: 1, roll: 18), Ease.In);
                At(i, 1, H(4.2f, side * 1.6f, -3.4f, 62, side * 8, 6, pin: 1));
            }
        }

        // ---- Its necks ----

        readonly bool[] _gone = new bool[3];
        readonly float[] _cut = { -99, -99, -99 }, _grows = { -99, -99, -99 }, _growsFor = { 1, 1, 1 };
        // The one cut last of all: it falls with its head on.
        int _last = -1;

        public void Cut(int head)
        {
            if (head < 0 || head > 2 || _gone[head]) return;
            bool all = true;
            for (int i = 0; i < 3; i++) all &= i == head || _gone[i];
            if (all)
            {
                _last = head;
                return;
            }
            _gone[head] = true;
            _cut[head] = Clock;
            _heads[head].Keys.Clear();
            // It is wrung round as the neck gives.
            _pull[3].Speed += (head == 0 ? -1 : head == 2 ? 1 : 0.4f) * 60;
            _pull[0].Speed -= 2.4f;
        }

        // Every cut neck grows again, in so many seconds.
        public void Grow(float seconds)
        {
            int n = 0;
            _last = -1;
            for (int i = 0; i < 3; i++)
            {
                if (!_gone[i]) continue;
                _gone[i] = false;
                _cut[i] = -99;
                _grows[i] = Clock + 0.16f * n++;
                _growsFor[i] = MathF.Max(0.2f, seconds);
                Array.Copy(Rests[i], _heads[i].Now, HeadParts);
                _heads[i].Keys.Clear();
            }
        }

        int _shut, _lit;
        float _anger;
        readonly float[] _shutting = new float[3];

        // Heads shut fast for the next wave, and lit, as bits; how angry it is, 0 to 1.
        public void Heads(int shut, int lit, float glow) => (_shut, _lit, _anger) = (shut, lit, glow);

        // How a stump writhes: flung back as it is cut, thrashing, and then a twitch now and again.
        void Stump(int head, float[] pose)
        {
            float t = Clock - _cut[head], wild = MathF.Exp(-t * 1.5f), side = 1 - head;
            float twitch = MathF.Max(0, MathF.Sin(Clock * 1.7f + head * 2.1f) - 0.6f) * 2.5f * (Doing == Whole.Fall ? MathF.Max(0, 1 - WholeShare * 2.5f) : 1);
            float lash = MathF.Sin(t * 17 + head) * wild + 0.35f * MathF.Sin(Clock * 9 + head) * twitch;
            float back = MathF.Exp(-t * 5);
            pose[Ahead] = 5.0f - 3.8f * back - 0.5f * twitch;
            pose[Side] = side * 3.0f + lash * 3.2f;
            pose[Up] = 5.6f + 2.6f * back + MathF.Cos(t * 13) * 1.8f * wild + 0.7f * twitch;
            pose[Bow] = lash * 2.6f;
            if (Doing == Whole.Stun || Doing == Whole.Fall) pose[Up] -= 2.2f * MathF.Min(1, WholeShare * 3);
            pose[Pin] = 0;
        }

        readonly float[] _stump = new float[HeadParts];

        // A neck on its way out again: thin, blind and winding, its new head hanging, then flung up and shaken.
        float Sprout(int head, float[] pose)
        {
            float t = (Clock - _grows[head]) / _growsFor[head];
            if (t < 0) { Stump(head, pose); return 0.3f; }
            float after = Clock - _grows[head] - _growsFor[head];
            if (after > 0.9f) return 1;
            // It starts out of the stump, from where that was held and as long as it was.
            float left = 1 - Eased(t / 0.5f, Ease.Both);
            if (left > 0)
            {
                Stump(head, _stump);
                for (int i = 0; i < HeadParts; i++) if (i <= Up || i == Bow || i == Pin) pose[i] += (_stump[i] - pose[i]) * left;
            }
            float raw = MathF.Max(0, 1 - t), wind = MathF.Sin(Clock * 11 + head * 2) * MathF.Min(1, raw * 2);
            pose[Side] += wind * 1.4f;
            pose[Bow] += wind * 1.6f;
            pose[Pitch] -= 26 * MathF.Min(1, raw * 2.5f);
            pose[Jaw] *= MathF.Min(1, t);
            if (after > -0.15f)
            {
                float u = (after + 0.15f) / 1.05f, up = MathF.Sin(MathF.Min(1, u * 2.4f) * MathF.PI) * (u < 0.42f ? 1 : 0), shake = MathF.Exp(-u * 2.4f) * MathF.Min(1, u * 8) * MathF.Min(1, (1 - u) * 5);
                pose[Pitch] += 34 * up;
                pose[Up] += 0.8f * up;
                pose[Jaw] += 34 * up + 12 * shake * (1 + MathF.Sin(Clock * 43));
                pose[Roll] += 26 * shake * MathF.Sin(Clock * 31);
                pose[Yaw] += 12 * shake * MathF.Sin(Clock * 31 + 1);
            }
            return MathF.Min(1, 0.3f + 0.7f * Eased(t, Ease.Out));
        }

        // ---- A step of time ----

        // Something that is pulled and comes after, a little past and back.
        struct Spring
        {
            public float At, Speed;
            public void Go(float to, float stiff, float drag, float seconds)
            {
                Speed += ((to - At) * stiff - Speed * drag) * seconds;
                At += Speed * seconds;
            }
        }

        // What its heads do to the trunk: ahead, aside, pitch, roll, bend, up.
        readonly Spring[] _pull = new Spring[6];
        readonly List<(float At, float Down)> _shocks = new List<(float, float)>();
        readonly float[][] _poses = { new float[HeadParts], new float[HeadParts], new float[HeadParts] };

        // How far it has walked in it (tiles), how far it has turned (degrees, to its left), and which way it wants to look
        // (degrees off from where it faces).
        public void Step(float seconds, float walked, float turned, float look, bool walking)
        {
            Clock += seconds;
            Stepped = 0;
            _heading += turned;
            // What it is carried under the water is not walked, and its spots are not told from there.
            bool sunk = _look.Sunk;
            if (sunk) walked = 0;
            _goneX += walked * MathF.Cos(_heading * Rad);
            _goneY += walked * MathF.Sin(_heading * Rad);
            // Whatever was told of a dive, it comes up again.
            if (_under >= 0 && Clock > _under + 9) { _under = -9; Rises(Clock + 0.7f); }

            _body.Read(this);
            for (int i = 0; i < 3; i++)
            {
                _heads[i].Read(this);
                Array.Copy(_heads[i].Now, _poses[i], HeadParts);
            }
            Live(seconds, turned, look, walking);
            Shut(seconds);
            _look.Grown0 = _look.Grown1 = _look.Grown2 = 1;
            for (int i = 0; i < 3; i++)
            {
                if (_gone[i]) Stump(i, _poses[i]);
                else
                {
                    float grown = Sprout(i, _poses[i]);
                    if (i == 0) _look.Grown0 = grown;
                    else if (i == 1) _look.Grown1 = grown;
                    else _look.Grown2 = grown;
                }
            }
            Lids(seconds);
            Show(seconds, walked, turned, walking);
        }

        // For the mother's tide: the mouth that stays shut is drawn back and up, its chin on its throat, whatever the others do.
        void Shut(float seconds)
        {
            for (int i = 0; i < 3; i++)
            {
                float want = (_shut >> i & 1) != 0 && Doing == Whole.None ? 1 : 0;
                _shutting[i] += (want - _shutting[i]) * (1 - MathF.Exp(-seconds * 8));
                float t = _shutting[i];
                if (t < 0.01f) continue;
                var pose = _poses[i];
                float side = 1 - i;
                pose[Ahead] += ((i == 1 ? 2.7f : 1.2f) - pose[Ahead]) * t;
                pose[Side] += (side * 2.6f - pose[Side]) * t;
                pose[Up] += ((i == 1 ? 7.6f : 6.8f) - pose[Up]) * t;
                pose[Pitch] += (-34 - pose[Pitch]) * t;
                pose[Yaw] += (side * 60 - pose[Yaw]) * t;
                pose[Jaw] *= 1 - t;
                pose[Water] *= 1 - t;
                pose[Pin] *= 1 - t;
            }
        }

        readonly float[] _lids = new float[3];

        // Asleep they are shut, but for one head at a time that keeps watch through a slit; awake each blinks when it likes, and
        // the drowsy one's are never all the way up. A dead head's fall to.
        void Lids(float seconds)
        {
            float watch = (Clock / 3.7f + 0.3f) % 3;
            for (int i = 0; i < 3; i++)
            {
                float want = i == Drowsy ? 0.4f : 0;
                if (Doing == Whole.Asleep) want = watch >= i && watch < i + 0.35f ? 0.5f : 1;
                else if (Doing == Whole.Stun) want = 0.65f;
                else if (Doing == Whole.Fall && _poses[i][Up] < 1.4f && WholeShare > 0.2f) want = 1;
                else if ((Clock + i * 1.3f) % (i == Fierce ? 4.3f : i == Sly ? 6.1f : 2.9f) < (i == Drowsy ? 0.3f : 0.12f)) want = 1;
                _lids[i] += (want - _lids[i]) * (1 - MathF.Exp(-seconds * (Doing == Whole.Asleep || i == Drowsy ? 9 : 30)));
            }
            (_look.Lid0, _look.Lid1, _look.Lid2) = (_lids[0], _lids[1], _lids[2]);
        }

        // All of it put together into the picture's pose.
        void Show(float seconds, float walked, float turned, bool walking)
        {
            var pose = _shown;
            var body = _body.Now;
            for (int i = 0; i < (int)HydraJoint.Count; i++) if (i < (int)HydraJoint.HeadAhead || i >= (int)HydraJoint.TailRoot) pose[(HydraJoint)i] = body[i];
            // Two tons of neck: where the heads go the trunk is dragged after them, and it rocks when they stop.
            float dx = 0, dy = 0, dz = 0, shake = 0;
            for (int i = 0; i < 3; i++)
            {
                var head = _poses[i];
                if (_gone[i] || _look.Grown(i) < 0.9f) continue;
                dx += head[Ahead] - Rests[i][Ahead];
                dy += head[Side] - Rests[i][Side];
                dz += head[Up] - Rests[i][Up];
                shake = MathF.Max(shake, MathF.Max((head[Jaw] - 36) / 14, (head[Water] - 0.8f) * 2.4f));
            }
            for (int i = _shocks.Count - 1; i >= 0; i--)
            {
                if (_shocks[i].At > Clock) continue;
                _pull[5].Speed -= _shocks[i].Down;
                _shocks.RemoveAt(i);
            }
            float whole = body[Wet] > 0.01f || Doing == Whole.Asleep ? 0 : Doing == Whole.None ? 1 : 0.4f;
            float left = MathF.Min(0.1f, seconds);
            while (left > 1e-5f)
            {
                float s = MathF.Min(left, 1 / 90f);
                left -= s;
                _pull[0].Go(Clamp(dx * 0.055f, 0.55f) * whole, 90, 13, s);
                _pull[1].Go(Clamp(dy * 0.05f, 0.4f) * whole, 80, 12, s);
                _pull[2].Go(Clamp(dz * 0.75f - dx * 0.35f, 9) * whole, 90, 12, s);
                _pull[3].Go(Clamp(dy * -1.1f, 9) * whole, 70, 9, s);
                _pull[4].Go(Clamp(dy * 1.3f, 12) * whole, 60, 11, s);
                _pull[5].Go(0, 160, 14, s);
            }
            pose[HydraJoint.Ahead] += _pull[0].At;
            pose[HydraJoint.Aside] += _pull[1].At;
            pose[HydraJoint.Pitch] += _pull[2].At;
            pose[HydraJoint.Roll] += _pull[3].At;
            pose[HydraJoint.Bend] += _pull[4].At;
            pose[HydraJoint.Up] += _pull[5].At;
            _look.Sunk = body[Wet] > 0.01f;
            High = _look.Sunk ? MathF.Min(0, body[(int)HydraJoint.Up]) : 0;

            Tail(seconds, turned);
            if (Doing == Whole.None && !_look.Sunk) Walk(seconds, walked, turned, walking);

            for (int i = 0; i < 3; i++)
            {
                var head = _poses[i];
                float pin = head[Pin];
                // Straining, it shakes, no two of them alike.
                float own = MathF.Min(1, MathF.Max(0, MathF.Max((head[Jaw] - 36) / 14, (head[Water] - 0.75f) * 3)));
                if (Doing == Whole.Fall || Doing == Whole.Stun) own = 0;
                head[Up] += MathF.Sin(Clock * (45 + 3 * i)) * 0.05f * own;
                head[Side] += MathF.Sin(Clock * (40 - 3 * i) + i) * 0.06f * own;
                head[Jaw] += MathF.Sin(Clock * (37 + 2 * i) + i) * 2.6f * own;
                pose[HydraJoint.HeadAhead, i] = head[Ahead] - pose[HydraJoint.Ahead] * pin;
                pose[HydraJoint.HeadSide, i] = head[Side] - pose[HydraJoint.Aside] * pin;
                float up = head[Up] - pose[HydraJoint.Up] * pin;
                if (!_look.Sunk) up = MathF.Max(up, 0.7f - pose[HydraJoint.Up]);
                pose[HydraJoint.HeadUp, i] = up;
                pose[HydraJoint.HeadPitch, i] = head[Pitch];
                pose[HydraJoint.HeadYaw, i] = head[Yaw];
                pose[HydraJoint.HeadRoll, i] = head[Roll];
                pose[HydraJoint.Jaw, i] = MathF.Max(0, MathF.Min(58, head[Jaw]));
                pose[HydraJoint.Bow, i] = head[Bow];
            }
            pose[HydraJoint.Breath] += MathF.Sin(Clock * 1.9f) * 0.8f * (Doing == Whole.Fall ? MathF.Max(0, 1 - WholeShare * 2) : 1);
            if (shake > 0 && Doing != Whole.Fall && Doing != Whole.Stun) pose[HydraJoint.Up] += MathF.Sin(Clock * 51) * 0.02f * MathF.Min(1, shake);

            _look.Gone = (_gone[0] ? 1 : 0) | (_gone[1] ? 2 : 0) | (_gone[2] ? 4 : 0);
            _look.Lit = _lit | _shut;
            _look.Glow += (_anger - _look.Glow) * (1 - MathF.Exp(-seconds * 3));
            _look.Water0 = Clamp01(_poses[0][Water]);
            _look.Water1 = Clamp01(_poses[1][Water]);
            _look.Water2 = Clamp01(_poses[2][Water]);
        }

        static float Clamp(float v, float most) => MathF.Max(-most, MathF.Min(most, v));
        static float Clamp01(float v) => MathF.Max(0, MathF.Min(1, v));
    }
}
