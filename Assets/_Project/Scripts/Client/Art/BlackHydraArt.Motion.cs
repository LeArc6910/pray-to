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
        public enum Whole { None, Asleep, Enter, Roar, Stun, Tired, Regrow, Fall }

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
                    if (next < float.MaxValue) late = MathF.Max(0, lands + 0.2f - next);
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
                if (Now.Length == HeadParts) Round(_a, _b, t, Comes, Now);
            }

            // Which side of the breast this neck comes out of, in tiles.
            public float Comes;
        }

        // A neck swings round its root, it is not pulled through it: from one side to another its head goes along an arc,
        // as far from the breast as it was and is to be, and over the others if it is held up.
        static void Round(float[] a, float[] b, float t, float side, float[] into)
        {
            const float From = 1.75f;
            float ax = a[Ahead] - From, ay = a[Side] - side, bx = b[Ahead] - From, by = b[Side] - side;
            float ar = MathF.Sqrt(ax * ax + ay * ay), br = MathF.Sqrt(bx * bx + by * by);
            float way = MathF.Atan2(ay, ax), on = MathF.Atan2(by, bx) - way;
            // Round by the front, unless that is by far the longer way.
            if (on > 3.5f) on -= 2 * MathF.PI;
            else if (on < -3.5f) on += 2 * MathF.PI;
            float much = MathF.Min(1, MathF.Max(0, MathF.Abs(on) - 0.35f) / 0.6f) * MathF.Min(1, MathF.Min(ar, br) / 1.2f);
            float turned = b[Yaw] - a[Yaw];
            if (MathF.Abs(turned) > 200) into[Yaw] = a[Yaw] + (turned - 360 * MathF.Sign(turned)) * t;
            if (much <= 0) return;
            float r = ar + (br - ar) * t, at = way + on * t;
            into[Ahead] += (From + MathF.Cos(at) * r - into[Ahead]) * much;
            into[Side] += (side + MathF.Sin(at) * r - into[Side]) * much;
            float high = MathF.Min(1, MathF.Max(0, MathF.Min(a[Up], b[Up]) - 2) / 2);
            into[Up] += MathF.Sin(MathF.PI * MathF.Max(0, MathF.Min(1, t))) * 1.3f * much * high * MathF.Min(1, MathF.Abs(on) / 2);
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
        readonly Track[] _heads = { new Track(Rests[0]) { Comes = 0.72f }, new Track(Rests[1]), new Track(Rests[2]) { Comes = -0.72f } };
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
            _shoves.Clear();
            _kicks.Clear();
            _moodTill = -99;
            _blows++;
            Start(_body);
            foreach (var head in _heads) Start(head);
            switch (whole)
            {
                case Whole.None: Settles(0.55f); break;
                case Whole.Asleep: Sleeps(); break;
                case Whole.Enter: Enters(); break;
                case Whole.Roar: Roars(); break;
                case Whole.Stun:
                    // Which is told first, that a neck is off it or that it is stunned for it, is as may be.
                    int cut = -1;
                    for (int i = 0; i < 3; i++) if (_gone[i] && Clock - _cut[i] < 0.15f) cut = i;
                    if (cut >= 0) Severed(cut);
                    else Reels();
                    break;
                case Whole.Tired: Droops(); break;
                case Whole.Regrow: Cowers(); break;
                case Whole.Fall: Falls(); break;
            }
            // Out of the middle of a blow a neck may be far from where this has it first.
            if (whole != Whole.Stun && whole != Whole.Roar && whole != Whole.Tired && whole != Whole.Regrow && whole != Whole.Fall) return;
            foreach (var head in _heads) Carries(head, Ahead, Side, Up, whole == Whole.Stun ? 47 : 26);
            Carries(_body, (int)HydraJoint.Ahead, (int)HydraJoint.Aside, (int)HydraJoint.Up, 13);
        }

        // From how it stands now.
        void Start(Track track)
        {
            track.Keys.Clear();
            track.Keys.Add(new Key { At = Clock, Set = (float[])track.Now.Clone(), Blow = _blows, After = true });
        }

        // Struck while it was reaching for something: it goes no faster than so many tiles a second, and has only gone part of
        // the way when the first stances are due.
        void Carries(Track track, int ahead, int aside, int up, float fast)
        {
            var from = track.Keys[0].Set;
            for (int i = 1; i < track.Keys.Count; i++)
            {
                var key = track.Keys[i];
                float x = key.Set[ahead] - from[ahead], y = key.Set[aside] - from[aside], z = key.Set[up] - from[up];
                float far = MathF.Sqrt(x * x + y * y + z * z), can = (key.At - Clock) * fast;
                if (can >= far) continue;
                key.Set = Mix(from, key.Set, MathF.Max(0, can) / far);
                track.Keys[i] = key;
            }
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
            var deep = Sunken(B((HydraJoint.Up, -4.9f), (HydraJoint.TailOn, 50)));
            At(0.1f, deep);
            At(0.49f, deep);
            // The ridge of its back swells out of the lake before the rest of it, and its tail hangs in the water till the last;
            // out of it at last, all that weight comes down on its legs, and it shakes itself.
            At(0.555f, Sunken(B((HydraJoint.Up, -2.5f), (HydraJoint.Pitch, 3), (HydraJoint.Breath, 4), (HydraJoint.TailLift, -26), (HydraJoint.TailOn, 60))));
            At(0.61f, Sunken(B((HydraJoint.Up, -0.8f), (HydraJoint.Pitch, 14), (HydraJoint.Breath, 3), (HydraJoint.TailLift, -34), (HydraJoint.TailOn, 60))), Ease.In);
            At(0.645f, B((HydraJoint.Up, 0.45f), (HydraJoint.Pitch, 6), (HydraJoint.TailLift, -14)), Ease.Out);
            At(0.68f, B((HydraJoint.Up, -0.85f), (HydraJoint.Pitch, -6), (HydraJoint.TailLift, 22)), Ease.In);
            At(0.705f, B((HydraJoint.Up, -0.05f), (HydraJoint.Roll, 10), (HydraJoint.TailRoot, 22), (HydraJoint.TailOn, 60)), Ease.Out);
            At(0.735f, B((HydraJoint.Roll, -9), (HydraJoint.TailRoot, -22), (HydraJoint.TailOn, -10)));
            At(0.765f, B((HydraJoint.Roll, 5), (HydraJoint.TailRoot, 12)));
            At(0.815f, B((HydraJoint.Up, -0.75f), (HydraJoint.Pitch, -7), (HydraJoint.Ahead, -0.8f), (HydraJoint.Breath, 4), (HydraJoint.TailLift, 2)), Ease.Out);
            At(0.838f, B((HydraJoint.Up, -0.85f), (HydraJoint.Pitch, -8), (HydraJoint.Ahead, -0.9f), (HydraJoint.Breath, 4.5f), (HydraJoint.TailLift, 0)));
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
                At(i, 0.79f + 0.008f * i, H(3.2f + (i == 1 ? -0.4f : 0.5f), side * 1.8f, i == 1 ? 6.2f : 4.8f, -14, side * 8, 8, roll: side * -5), Ease.Out);
                At(i, 0.838f + 0.006f * i, H(2.6f + (i == 1 ? -0.4f : 0.5f), side * 1.6f, i == 1 ? 5.6f : 4.2f, -22, side * 6, 4, roll: side * -8));
                At(i, 0.86f + 0.008f * i, H(i == 1 ? 5.2f : 5.5f, side * 3.5f, i == 1 ? 6.6f : 4.6f, 4, side * 24, 50), Ease.In);
                At(i, 0.94f + 0.01f * i, H(i == 1 ? 5.4f : 5.6f, side * 3.7f, i == 1 ? 6.4f : 4.4f, 1, side * 22, 46));
                // Two of them have seen enough; the drowsy one has a look round of its own, after them.
                At(i, 1, i == Drowsy ? With(Rests[i], (Yaw, -58), (Up, Rests[i][Up] + 0.8f), (Jaw, 8)) : Rests[i]);
            }
        }

        // How much later than the first of them each head roars, as a share of the whole: the sly one gives the note, the fierce
        // one is on it at once and the drowsy one after them (WorldView.HydraCue goes by it).
        public static float RoarsAt(int head) => 0.27f + (head == Sly ? 0 : head == Fierce ? 0.04f : 0.08f);

        void Roars()
        {
            // All of it goes down behind its folded necks and is held there, shaking; the necks open like a hood, sway in it, and
            // the weight comes down again at the end.
            At(0.11f, B((HydraJoint.Up, -0.6f), (HydraJoint.Pitch, -7), (HydraJoint.Ahead, -0.7f), (HydraJoint.Breath, 2), (HydraJoint.TailRoot, 20)), Ease.Out);
            At(0.215f, B((HydraJoint.Up, -0.95f), (HydraJoint.Pitch, -9), (HydraJoint.Ahead, -0.95f), (HydraJoint.Breath, 4.5f), (HydraJoint.TailRoot, 26), (HydraJoint.TailLift, -6)));
            At(0.3f, B((HydraJoint.Up, 0.4f), (HydraJoint.Pitch, 13), (HydraJoint.Ahead, 0.55f), (HydraJoint.Breath, 1), (HydraJoint.TailLift, 30), (HydraJoint.TailCurl, 80)), Ease.In);
            At(0.38f, B((HydraJoint.Up, 0.05f), (HydraJoint.Pitch, 8), (HydraJoint.Ahead, 0.25f), (HydraJoint.TailLift, 22), (HydraJoint.TailCurl, 80)));
            At(0.6f, B((HydraJoint.Pitch, 9), (HydraJoint.Roll, 3), (HydraJoint.TailLift, 24), (HydraJoint.TailRoot, 12), (HydraJoint.TailCurl, 70)));
            At(0.8f, B((HydraJoint.Pitch, 6), (HydraJoint.Roll, -2), (HydraJoint.Breath, -1.5f), (HydraJoint.TailLift, 18), (HydraJoint.TailRoot, -10), (HydraJoint.TailCurl, 60)));
            At(0.9f, B((HydraJoint.Up, -0.55f), (HydraJoint.Pitch, -3), (HydraJoint.Breath, -1), (HydraJoint.TailLift, 2)), Ease.In);
            At(1, B((HydraJoint.Up, 0.05f), (HydraJoint.Breath, 1)), Ease.Out);
            for (int i = 0; i < 3; i++)
            {
                float side = 1 - i, at = RoarsAt(i), late = at - 0.27f, wide = i == Drowsy ? 1.12f : 1;
                bool sly = i == Sly;
                At(i, 0.13f + late * 0.5f, H(sly ? 2.7f : 3.5f, side * 1.5f, sly ? 5.2f : 3.5f, -28, side * -8, 3), Ease.Out);
                At(i, 0.225f + late * 0.8f, H(sly ? 2.3f : 3.0f, side * 1.3f, sly ? 4.7f : 3.1f, -36, side * -12, 0));
                At(i, at + 0.01f, H(sly ? 3.7f : 4.7f, side * 4.3f * wide, sly ? 9.4f : 6.8f * wide, sly ? 36 : 28, side * 34, 57), Ease.In);
                At(i, at + 0.08f, H(sly ? 3.3f : 4.3f, side * 3.8f * wide, sly ? 8.6f : 6.1f, sly ? 26 : 18, side * 27, 50));
                At(i, 0.52f + late, H(sly ? 3.8f : 4.8f, side * 4.2f + (sly ? 0.7f : 0), sly ? 8.7f : 6.0f, 17, side * 24, 51));
                At(i, 0.7f + late, H(sly ? 3.5f : 4.6f, side * 4.0f - (sly ? 0.6f : 0), sly ? 8.3f : 5.7f, 20, side * 31, 46));
                At(i, 0.8f + late, H(sly ? 3.9f : 4.9f, side * 3.4f, sly ? 7.6f : 5.0f, 8, side * 20, 26));
                At(i, 0.92f + late * 0.6f, With(Rests[i], (Up, Rests[i][Up] - 1.0f), (Ahead, Rests[i][Ahead] + 0.4f), (Pitch, -16), (Jaw, 6)), Ease.In);
                At(i, 1 + late * 0.2f, Rests[i], Ease.Out);
            }
        }

        // On its belly with its heads on the ground, as low as the rules have them (World.BlackHydra.cs, Move).
        static readonly float[] Lain = Feet(Feet(Feet(Feet(B((HydraJoint.Up, -1.15f), (HydraJoint.Roll, -5), (HydraJoint.TailOn, 30), (HydraJoint.TailCurl, 20)), 0, 0.5f, 0.55f, 0), 1, 0.35f, 0.6f, 0), 2, 0.1f, 0.5f, 0), 3, 0.3f, 0.5f, 0);
        static readonly float[][] Hung = { H(4.8f, 3.4f, 0.85f, -2, 34, 16, pin: 1, roll: 22), H(4.5f, 0.2f, 0.85f, 2, -6, 10, pin: 1, roll: -10), H(4.8f, -3.4f, 0.82f, 0, -38, 6, pin: 1, roll: -30) };

        // The one that still has its wits, and is the first to have them again.
        const int Tough = Fierce;

        void Reels()
        {
            // Long or short, it is down after the same while and up in the last of it.
            float s = 1 / _wholeFor, end = 1 - MathF.Min(0.3f, 0.75f * s);
            At(0.12f * s, B((HydraJoint.Pitch, 8), (HydraJoint.Roll, 9), (HydraJoint.Ahead, -0.6f), (HydraJoint.Up, 0.15f), (HydraJoint.TailLift, 20)), Ease.Out);
            At(0.44f * s, With(Lain, ((int)HydraJoint.Up, -1.35f), ((int)HydraJoint.Pitch, -5), ((int)HydraJoint.TailLift, 16)), Ease.In);
            At(0.56f * s, With(Lain, ((int)HydraJoint.Up, -0.85f), ((int)HydraJoint.Roll, 3), ((int)HydraJoint.TailLift, 6)), Ease.Out);
            At(0.72f * s, With(Lain, ((int)HydraJoint.Up, -1.25f), ((int)HydraJoint.Breath, -1)), Ease.In);
            At(end * 0.72f, With(Lain, ((int)HydraJoint.Roll, -8), ((int)HydraJoint.Breath, 1.5f)));
            At(end, With(Lain, ((int)HydraJoint.Up, -1.3f), ((int)HydraJoint.Roll, -4)));
            Wakes(end);
            for (int i = 0; i < 3; i++)
            {
                // The sly one goes out first, then the fierce one, and the drowsy one hangs on a while and falls the hardest.
                float side = 1 - i, late = i == Sly ? 0 : i == Fierce ? 0.08f : 0.2f;
                At(i, 0.1f * s, H(3.4f, side * 3.2f + 0.6f, i == Sly ? 8.2f : 6.2f, 24, side * 40 + 14, 46, roll: 26), Ease.Out);
                At(i, (0.17f + late) * s, H(3.9f, side * 3.4f - 0.3f, i == Sly ? 7.4f : 5.8f, -6, side * 34 - 8, 26, roll: -14));
                Drops(i, (0.36f + late) * s, s, i == Drowsy ? 1.9f : 1.5f);
                if (_wholeFor > 1.8f)
                {
                    float from = (0.64f + late) * s, span = end - from;
                    if (i == Tough)
                    {
                        // It will not lie still: up it comes, shivering, and down it goes, and is up before the rest of them.
                        At(i, from + span * 0.15f, Hung[i]);
                        At(i, from + span * 0.45f, With(Hung[i], (Up, 1.9f), (Roll, -8), (Jaw, 34), (Pitch, 16)));
                        At(i, from + span * 0.58f, With(Hung[i], (Up, 0.75f), (Jaw, 18)), Ease.In);
                        At(i, from + span * 0.86f, With(Hung[i], (Up, 1.3f), (Roll, 6), (Pitch, 8)));
                    }
                    else if (i == Sly)
                    {
                        At(i, from + span * 0.4f, With(Hung[i], (Side, -0.6f), (Yaw, 14)));
                        At(i, from + span * 0.85f, With(Hung[i], (Side, 0.7f), (Yaw, -18)));
                    }
                }
                Rouses(i, end);
            }
        }

        // Its neck gives: the head falls as low as the rules have it, comes up off the mud once, and lies.
        void Drops(int i, float at, float s, float bounce)
        {
            At(i, at, With(Hung[i], (Up, 0.7f), (Jaw, 32)), Ease.In);
            At(i, at + 0.12f * s, With(Hung[i], (Up, bounce), (Roll, Hung[i][Roll] * 0.3f), (Pitch, 10)), Ease.Out);
            At(i, at + 0.24f * s, With(Hung[i], (Jaw, 22)), Ease.In);
        }

        // Its forelegs first, then all of it; and it is a little too high before it stands.
        void Wakes(float end)
        {
            At(end + (1 - end) * 0.45f, B((HydraJoint.Up, -0.7f), (HydraJoint.Pitch, 11), (HydraJoint.Ahead, -0.2f), (HydraJoint.TailLift, -4)));
            At(end + (1 - end) * 0.85f, B((HydraJoint.Up, 0.15f), (HydraJoint.Pitch, -3), (HydraJoint.Roll, 4)));
            At(1, BodyRest);
        }

        // The tough one is up with the trunk, the drowsy one is quite content there and comes last.
        void Rouses(int i, float end)
        {
            float late = i == Tough ? 0 : i == Sly ? 0.12f : 0.3f;
            At(i, end + (1 - end) * late, Hung[i]);
            At(i, end + (1 - end) * (0.5f + late), With(Mix(Hung[i], Rests[i], 0.85f), (Roll, i == Sly ? -14 : 14), (Up, Rests[i][Up] + (i == Tough ? 0.6f : 0))));
            At(i, 1 + (1 - end) * late * 0.6f, Rests[i]);
        }

        // One neck is cut through: all of it is thrown the other way and hangs there for a moment, one of the heads left shrinks
        // back from it and the other stares at what is left of the third; then their strength goes too, not at once.
        void Severed(int cut)
        {
            Start(_body);
            foreach (var head in _heads) Start(head);
            float s = 1 / _wholeFor, end = 1 - MathF.Min(0.3f, 0.75f * s), from = 1 - cut;
            // Out of the middle it goes to its right.
            if (from == 0) from = 1;
            At(0.11f * s, B((HydraJoint.Up, 0.2f), (HydraJoint.Pitch, 9), (HydraJoint.Roll, from * 19), (HydraJoint.Aside, from * -0.8f), (HydraJoint.Ahead, -0.7f), (HydraJoint.Bend, from * -10), (HydraJoint.TailRoot, from * 34), (HydraJoint.TailLift, 24)), Ease.Out);
            At(0.24f * s, B((HydraJoint.Up, 0.1f), (HydraJoint.Pitch, 8), (HydraJoint.Roll, from * 17), (HydraJoint.Aside, from * -0.9f), (HydraJoint.Ahead, -0.75f), (HydraJoint.Bend, from * -12), (HydraJoint.TailRoot, from * 40), (HydraJoint.TailLift, 20)));
            At(0.44f * s, With(Lain, ((int)HydraJoint.Up, -1.4f), ((int)HydraJoint.Roll, from * -11), ((int)HydraJoint.Aside, from * 0.25f), ((int)HydraJoint.Pitch, -6), ((int)HydraJoint.TailRoot, from * -20)), Ease.In);
            At(0.56f * s, With(Lain, ((int)HydraJoint.Up, -0.95f), ((int)HydraJoint.Roll, from * -4), ((int)HydraJoint.TailRoot, from * -8)), Ease.Out);
            At(0.72f * s, With(Lain, ((int)HydraJoint.Up, -1.25f), ((int)HydraJoint.Roll, from * -10)), Ease.In);
            At(end * 0.75f, With(Lain, ((int)HydraJoint.Roll, from * -13), ((int)HydraJoint.Breath, 2)));
            At(end, With(Lain, ((int)HydraJoint.Roll, from * -8)));
            Wakes(end);
            // The sly one stares, if it is there to; else the fierce one does.
            int stares = cut == Sly ? Fierce : Sly;
            for (int i = 0; i < 3; i++)
            {
                if (i == cut || _gone[i]) continue;
                float side = 1 - i, to = (1 - cut) - side, way = to == 0 ? from : MathF.Sign(to);
                if (i == stares)
                {
                    // Round to where the third one was, chin down, its mouth open: down last.
                    At(i, 0.13f * s, H(4.4f, side * 2.6f - way * 1.6f, i == Sly ? 7.8f : 6.6f, 10, way * -10, 40, roll: way * -16), Ease.Out);
                    At(i, 0.29f * s, H(4.0f, side * 2.4f - way * 1.1f, i == Sly ? 7.0f : 6.0f, -26, way * 78, 24, roll: way * 10));
                    At(i, 0.45f * s, H(4.1f, side * 2.5f - way * 0.7f, i == Sly ? 6.5f : 5.6f, -34, way * 86, 14, roll: way * 14));
                    Drops(i, 0.66f * s, s, 1.35f);
                }
                else
                {
                    // As far from it as its neck will go.
                    At(i, 0.12f * s, P(way * -74, 5.4f, 7.2f, 26, 54, roll: way * 24), Ease.Out);
                    At(i, 0.26f * s, P(way * -80, 5.2f, 6.8f, 20, 44, roll: way * 18));
                    Drops(i, 0.45f * s, s, 1.9f);
                }
                if (i != Sly && _wholeFor > 1.8f)
                {
                    // It shudders where it lies.
                    float rest = 0.95f * s, span = end - rest;
                    At(i, rest + span * 0.4f, With(Hung[i], (Up, 1.2f), (Roll, 0), (Jaw, 28)));
                    At(i, rest + span * 0.6f, With(Hung[i], (Up, 0.75f), (Jaw, 14)), Ease.In);
                }
                Rouses(i, end);
            }
        }

        // Worn out by its finisher (BossState.Groggy): still on its feet, squat on them, its three necks hanging out over the mud
        // with their mouths open, heaving for breath one after another. They come up again in the last of it, the tough one first.
        void Droops()
        {
            float s = 1 / _wholeFor, end = 1 - MathF.Min(0.3f, 0.7f * s);
            At(0.2f * s, B((HydraJoint.Up, 0.1f), (HydraJoint.Pitch, 4), (HydraJoint.Breath, 3)), Ease.Out);
            At(0.55f * s, B((HydraJoint.Up, -1.0f), (HydraJoint.Pitch, -7), (HydraJoint.Breath, -2), (HydraJoint.TailLift, -3)), Ease.In);
            // One breath after another, half of it in and half of it out.
            const float Half = 0.7f;
            bool full = true;
            for (float at = 0.55f + Half; at * s < end; at += Half, full = !full)
                At(at * s, B((HydraJoint.Up, full ? -0.6f : -0.92f), (HydraJoint.Pitch, full ? -4 : -7), (HydraJoint.Breath, full ? 5 : -2), (HydraJoint.TailLift, -3)));
            At(1, BodyRest);
            for (int i = 0; i < 3; i++)
            {
                float late = i == Sly ? 0 : i == Fierce ? 0.1f : 0.22f, low = i == Drowsy ? 1.25f : i == Sly ? 2.5f : 1.9f, side = 1 - i;
                var worn = With(Rests[i], (Ahead, 5.4f), (Side, side * 2.7f), (Up, low), (Pitch, -30), (Yaw, side * 10), (Roll, side * 8), (Jaw, 22));
                At(i, (0.22f + late) * s, With(Rests[i], (Up, Rests[i][Up] + 0.5f), (Pitch, 12), (Jaw, 34)), Ease.Out);
                At(i, (0.62f + late) * s, With(worn, (Up, low - 0.45f), (Pitch, -38)), Ease.In);
                full = true;
                for (float at = 0.62f + late + Half; at * s < end - 0.12f * s; at += Half, full = !full)
                    At(i, at * s, full ? With(worn, (Up, low + 0.55f), (Pitch, -20), (Jaw, 32)) : With(worn, (Up, low - 0.1f), (Pitch, -34), (Jaw, 14)));
                At(i, MathF.Min(1, end + (i == Fierce ? 0.4f : 0.62f) * s), With(Rests[i], (Up, Rests[i][Up] + 0.3f)), Ease.Both);
            }
        }

        void Cowers()
        {
            // It draws in all its breath and squats over the stump, away from it; as the neck shoots out it is pushed down and
            // back by it, and comes up again with three.
            float from = 0;
            for (int i = 0; i < 3; i++) if (_gone[i] || Clock - _grows[i] < 0.3f) from += 1 - i;
            from = Clamp(from, 1);
            At(0.16f, B((HydraJoint.Up, -0.55f), (HydraJoint.Pitch, -4), (HydraJoint.Roll, from * 6), (HydraJoint.Breath, 3), (HydraJoint.TailOn, 90)), Ease.Out);
            At(0.42f, B((HydraJoint.Up, -0.9f), (HydraJoint.Pitch, -7), (HydraJoint.Roll, from * 9), (HydraJoint.Aside, from * -0.25f), (HydraJoint.Breath, 6), (HydraJoint.TailOn, 110)));
            At(0.58f, B((HydraJoint.Up, -0.15f), (HydraJoint.Pitch, 8), (HydraJoint.Roll, from * -7), (HydraJoint.Ahead, -0.6f), (HydraJoint.Breath, -2), (HydraJoint.TailOn, 40), (HydraJoint.TailLift, 14)), Ease.Out);
            At(0.78f, B((HydraJoint.Up, -0.45f), (HydraJoint.Pitch, 0), (HydraJoint.Roll, from * 4), (HydraJoint.Breath, -1), (HydraJoint.TailOn, 60)));
            At(1, BodyRest);
            for (int i = 0; i < 3; i++)
            {
                // The others make room for it, looking at it, and get out of its way when it comes.
                float side = 1 - i, way = from == side || from == 0 ? -side : MathF.Sign(from - side), late = 0.05f * i;
                if (i == Sly && from == 0) way = 0;
                At(i, 0.22f + late, With(Rests[i], (Side, Rests[i][Side] - way * 1.1f), (Up, Rests[i][Up] - 0.7f), (Pitch, -18), (Yaw, way * 34)));
                At(i, 0.44f + late, With(Rests[i], (Side, Rests[i][Side] - way * 1.5f), (Up, Rests[i][Up] - 0.9f), (Pitch, -22), (Yaw, way * 46)));
                At(i, 0.6f + late, With(Rests[i], (Side, Rests[i][Side] - way * 2.4f), (Ahead, Rests[i][Ahead] - 0.7f), (Up, Rests[i][Up] + 0.5f), (Pitch, 12), (Yaw, way * 20), (Jaw, 26)), Ease.Out);
                At(i, 0.8f + late, With(Rests[i], (Side, Rests[i][Side] - way * 0.6f), (Yaw, way * 24), (Pitch, -4)));
                At(i, 1 + late, Rests[i]);
            }
        }

        void Falls()
        {
            // One head after another has no strength left; the body goes down under the last of them, which looks round once
            // more, and the water closes over it, its eyes at the end.
            At(0.05f, B((HydraJoint.Pitch, 8), (HydraJoint.Roll, 8), (HydraJoint.Ahead, -0.4f), (HydraJoint.TailLift, 20)), Ease.Out);
            // It never gets up again after that: it goes over to one side, a leg at a time.
            At(0.11f, B((HydraJoint.Roll, -5), (HydraJoint.Up, -0.35f), (HydraJoint.Pitch, 2), (HydraJoint.Ahead, 0.1f), (HydraJoint.TailRoot, -22)));
            At(0.2f, B((HydraJoint.Roll, -9), (HydraJoint.Up, -0.5f), (HydraJoint.Aside, 0.2f), (HydraJoint.Breath, 3), (HydraJoint.TailRoot, -30)));
            At(0.27f, B((HydraJoint.Up, -0.95f), (HydraJoint.Pitch, -9), (HydraJoint.Roll, -14), (HydraJoint.Aside, 0.3f), (HydraJoint.TailLift, 12)), Ease.In);
            At(0.31f, B((HydraJoint.Up, -0.8f), (HydraJoint.Pitch, -4), (HydraJoint.Roll, -9), (HydraJoint.Aside, 0.3f)), Ease.Out);
            At(0.38f, B((HydraJoint.Up, -0.9f), (HydraJoint.Pitch, -2), (HydraJoint.Roll, -12), (HydraJoint.Aside, 0.35f), (HydraJoint.Breath, 3)));
            At(0.45f, With(Lain, ((int)HydraJoint.Up, -1.35f), ((int)HydraJoint.Roll, -16), ((int)HydraJoint.Aside, 0.4f)), Ease.In);
            At(0.475f, With(Lain, ((int)HydraJoint.Up, -1.1f), ((int)HydraJoint.Roll, -11), ((int)HydraJoint.Aside, 0.4f)), Ease.Out);
            At(0.55f, With(Lain, ((int)HydraJoint.Up, -1.4f), ((int)HydraJoint.Roll, -14), ((int)HydraJoint.Aside, 0.4f), ((int)HydraJoint.Breath, -2)));
            At(0.57f, Sunken(With(Lain, ((int)HydraJoint.Up, -1.4f), ((int)HydraJoint.Roll, -14), ((int)HydraJoint.Aside, 0.4f), ((int)HydraJoint.Breath, -2))));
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
                // Lower and lower, a nod at a time.
                if (!last && goes > 0.2f) At(i, goes * 0.5f, H(4.0f, side * 2.9f, i == Sly ? 6.0f : 5.0f, -14, side * 26, 20, roll: 8));
                At(i, goes - 0.06f, H(3.9f, side * 2.8f, last ? 4.8f : 4.4f, last ? -4 : 6, side * 30, 24, roll: -6));
                At(i, goes, With(Hung[i], (Up, 0.72f), (Jaw, 28), (Roll, side * 30 + 14)), Ease.In);
                At(i, goes + 0.025f, With(Hung[i], (Up, 1.25f), (Roll, side * 26 + 10)), Ease.Out);
                At(i, goes + 0.05f, With(Hung[i], (Roll, side * 38 + 16), (Jaw, 20)), Ease.In);
                if (!last)
                {
                    // What is left in the neck runs out of it.
                    At(i, 0.5f + 0.03f * n, With(Hung[i], (Roll, side * 48 + 18), (Jaw, 14), (Ahead, Hung[i][Ahead] + 0.35f)));
                    At(i, 0.6f + 0.03f * n, With(Hung[i], (Roll, side * 52 + 18), (Jaw, 11), (Ahead, Hung[i][Ahead] + 0.45f)));
                    At(i, 0.8f + 0.03f * n, With(Hung[i], (Up, -2.4f), (Roll, side * 60 + 16), (Jaw, 12), (Pitch, 14)), Ease.In);
                    At(i, 1, With(Hung[i], (Up, -3), (Roll, side * 60 + 16)));
                    continue;
                }
                // Once more, not so high; and it goes under with its nose to the sky.
                At(i, 0.6f, H(4.3f, side * 2.2f, 3.4f, 12, side * 16, 14, pin: 1, roll: 6));
                At(i, 0.68f, H(4.4f, side * 1.6f, 3.2f, -6, side * 8 - 22, 8, pin: 1, roll: -6));
                At(i, 0.78f, H(4.5f, side * 1.6f, 1.5f, 24, side * 8 - 10, 12, pin: 1));
                At(i, 0.83f, H(4.4f, side * 1.6f, 0.5f, 40, side * 8 - 4, 14, pin: 1, roll: 8));
                // The last breath of the last of them.
                At(i, 0.875f, H(4.2f, side * 1.5f, 1.3f, 58, side * 8 + 8, 44, pin: 1, roll: -10), Ease.Out);
                At(i, 0.945f, H(4.2f, side * 1.6f, -3.2f, 62, side * 8, 10, pin: 1, roll: 18), Ease.In);
                At(i, 0.975f, H(4.2f, side * 1.6f, -4.8f, 62, side * 8, 6, pin: 1), Ease.Line);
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
            // Thrown away from it as the neck gives.
            _pull[3].Speed += (head == 0 ? 1 : head == 2 ? -1 : 0.4f) * 60;
            _pull[0].Speed -= 2.4f;
            if (Doing == Whole.Stun && Clock - _started < 0.1f) Severed(head);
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

        int _lit;
        float _anger;

        // Heads lit, as bits; how angry it is, 0 to 1.
        public void Heads(int lit, float glow) => (_lit, _anger) = (lit, glow);

        // How a stump writhes: flung back as it is cut, thrashing, and then a twitch now and again.
        void Stump(int head, float[] pose)
        {
            float t = Clock - _cut[head], wild = MathF.Exp(-t * 1.5f), side = 1 - head;
            float twitch = MathF.Max(0, MathF.Sin(Clock * 1.7f + head * 2.1f) - 0.6f) * 2.5f * (Doing == Whole.Fall ? MathF.Max(0, 1 - WholeShare * 2.5f) : 1);
            float lash = MathF.Sin(t * 17 + head) * wild + 0.35f * MathF.Sin(Clock * 9 + head) * twitch;
            float back = MathF.Exp(-t * 5);
            // It shrinks into itself first, and then springs out of there.
            float shrunk = MathF.Exp(-(t - 0.09f) * (t - 0.09f) * 180), spring = t < 0.09f ? 0 : MathF.Sin((t - 0.09f) * 15) * MathF.Exp(-(t - 0.09f) * 4.5f);
            pose[Ahead] = 5.0f - 3.8f * back - 0.5f * twitch;
            pose[Side] = side * 3.0f + lash * 3.2f;
            pose[Up] = 5.6f + 2.6f * back + MathF.Cos(t * 13) * 1.8f * wild + 0.7f * twitch;
            pose[Up] += 1.9f * spring - 2.6f * shrunk;
            pose[Ahead] += 0.9f * spring - 0.5f * shrunk;
            pose[Bow] = lash * 2.6f;
            if (Doing == Whole.Stun || Doing == Whole.Tired || Doing == Whole.Fall) pose[Up] -= 2.2f * MathF.Min(1, WholeShare * 3);
            pose[Pin] = 0;
        }

        readonly float[] _stump = new float[HeadParts];
        float _span;

        // A neck on its way out again: thin, blind and winding, its new head hanging, then flung up and shaken.
        float Sprout(int head, float[] pose)
        {
            float t = (Clock - _grows[head]) / _growsFor[head];
            if (t < 0) { Stump(head, pose); return 0.3f; }
            float after = Clock - _grows[head] - _growsFor[head];
            if (after > 0.9f) return 1;
            // The stump swells and heaves; then out it shoots, all of it at once and too high; then it hangs there, limp and heavy,
            // swings itself to where it belongs, and shakes itself awake.
            float shot = Eased((t - 0.4f) / 0.24f, Ease.Out), left = 1 - Eased((t - 0.36f) / 0.3f, Ease.In);
            if (left > 0)
            {
                Stump(head, _stump);
                float heave = MathF.Sin(MathF.Min(1, t / 0.38f) * MathF.PI * 3) * 0.5f;
                _stump[Up] += heave - 0.8f * Clamp01(t / 0.38f);
                for (int i = 0; i < HeadParts; i++) if (i <= Up || i == Bow || i == Pin) pose[i] += (_stump[i] - pose[i]) * left;
            }
            float was = t - _span / _growsFor[head];
            if (was < 0.44f && t >= 0.44f)
            {
                // It pushes the others over, and all of it down.
                _pull[5].Speed -= 6;
                _pull[1].Speed -= (1 - head) * 2.2f;
                for (int n = 0; n < 3; n++) if (n != head) _even[n * 3 + 1].Speed += (n > head ? -1 : 1) * 9;
            }
            // How far over where it rests: at its height as it comes out, under it after, and over it a little.
            float over = MathF.Max(0, t - 0.6f) * _growsFor[head], hang = MathF.Exp(-over * 3.2f) * MathF.Cos(over * 8.5f) * shot * Clamp01((0.9f - after) * 4);
            pose[Up] += (head == Sly ? 2.0f : 2.7f) * hang;
            pose[Ahead] -= 1.0f * hang;
            pose[Side] += MathF.Sin(over * 8.5f) * MathF.Exp(-over * 2.6f) * 1.5f * (head == Drowsy ? -1 : 1) * Clamp01((0.9f - after) * 4);
            pose[Pitch] += (hang > 0 ? 38 : 26) * hang;
            pose[Jaw] = pose[Jaw] * MathF.Min(1, t) + 30 * MathF.Max(0, hang);
            if (after > -0.15f)
            {
                float u = (after + 0.15f) / 1.05f, shake = MathF.Exp(-u * 2.4f) * MathF.Min(1, u * 8) * MathF.Min(1, (1 - u) * 5);
                pose[Jaw] += 12 * shake * (1 + MathF.Sin(Clock * 43));
                pose[Roll] += 26 * shake * MathF.Sin(Clock * 31);
                pose[Yaw] += 12 * shake * MathF.Sin(Clock * 31 + 1);
            }
            return MathF.Min(1, 0.3f + 0.1f * Eased(t / 0.4f, Ease.Both) + 0.5f * shot + 0.1f * Clamp01((t - 0.6f) / 0.4f));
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
            _span = seconds;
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
                else if (Doing == Whole.Stun || Doing == Whole.Tired && WholeShare < 0.85f) want = Doing == Whole.Stun ? 0.65f : 0.5f;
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
            for (int i = _kicks.Count - 1; i >= 0; i--)
            {
                if (_kicks[i].At > Clock) continue;
                _pull[0].Speed -= _kicks[i].Ahead;
                _pull[1].Speed -= _kicks[i].Side;
                _pull[2].Speed += _kicks[i].Ahead * 9;
                _kicks.RemoveAt(i);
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
            Balance(seconds);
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
            Trails(seconds);
            if (Doing == Whole.Asleep) pose[HydraJoint.Breath] += 4.5f * Slumber(Clock) - 1.5f;
            else pose[HydraJoint.Breath] += MathF.Sin(Clock * 1.9f) * 0.8f * (Doing == Whole.Fall ? MathF.Max(0, 1 - WholeShare * 2) : 1);
            if (shake > 0 && Doing != Whole.Fall && Doing != Whole.Stun) pose[HydraJoint.Up] += MathF.Sin(Clock * 51) * 0.02f * MathF.Min(1, shake);

            _look.Gone = (_gone[0] ? 1 : 0) | (_gone[1] ? 2 : 0) | (_gone[2] ? 4 : 0);
            _look.Lit = _lit;
            _look.Glow += (_anger - _look.Glow) * (1 - MathF.Exp(-seconds * 3));
            _look.Water0 = Clamp01(_poses[0][Water]);
            _look.Water1 = Clamp01(_poses[1][Water]);
            _look.Water2 = Clamp01(_poses[2][Water]);
        }

        static float Clamp(float v, float most) => MathF.Max(-most, MathF.Min(most, v));
        static float Clamp01(float v) => MathF.Max(0, MathF.Min(1, v));
    }
}
