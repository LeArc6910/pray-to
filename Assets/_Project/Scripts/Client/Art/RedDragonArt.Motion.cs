using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Client
{
    // Which way from one stance to the next: gathering speed into a blow, losing it out of one, both, or a little past
    // it and back.
    enum Sway { Both, In, Out, Over }

    // How the dragon moves. It is one body all the time: whatever it does next begins where it is now. Its blows are
    // told to it as their marks are (Tell), each is a few stances laid out about the moment it lands, and what it stands
    // in between, walking, breathing and turning, goes on under them. No part of it goes where a stance has it at once:
    // each has its own weight and comes to it a little after the part the blow is led by (Lag), a little past it and back.
    // Seconds are its own clock's; angles are degrees. Its blows are in RedDragonArt.Blows.cs.
    sealed partial class DragonMotion
    {
        struct Key
        {
            public float At;
            public DragonPose Pose;
            public Sway Sway;
            // The blow it belongs to, and whether only its settling after it: another blow may cut that short.
            public int Blow;
            public bool After;
            public Lead Lead;
        }

        readonly List<Key> _keys = new List<Key>();
        DragonPose _now = DragonPose.Guard(), _shown = DragonPose.Guard(), _from = DragonPose.Guard();
        float _clock, _started, _gait, _stride, _spin, _look, _restless = 5, _habit = -9;
        int _blows, _kind;

        public float Clock => _clock;
        // How bright its throat burns, how hot it is all over, and how far off the ground it is.
        public float Fire { get; private set; }
        public float Heat { get; private set; }
        public float High { get; private set; }
        // Which foot came down since last asked, as bits.
        public int Stepped { get; private set; }
        public DragonPose Pose => _shown;

        // ---- Stances ----

        static DragonPose Of(params (Joint, float)[] set)
        {
            var pose = DragonPose.Guard();
            foreach (var (joint, value) in set) pose[joint] = value;
            return pose;
        }

        static DragonPose Wings(DragonPose pose, float up, float back, float open)
        {
            for (int s = 0; s < 2; s++)
            {
                pose[Joint.WingUp0 + s * 3] = up;
                pose[Joint.WingBack0 + s * 3] = back;
                pose[Joint.WingOpen0 + s * 3] = open;
            }
            return pose;
        }

        static DragonPose Foot(DragonPose pose, int foot, float ahead, float aside, float up)
        {
            pose[Joint.FootA0 + foot * 3] = ahead;
            pose[Joint.FootS0 + foot * 3] = aside;
            pose[Joint.FootU0 + foot * 3] = up;
            return pose;
        }

        void Put(float at, DragonPose pose, Sway sway, bool after = false) => _keys.Add(new Key { At = at, Pose = pose, Sway = sway, Blow = _blows, After = after, Lead = _lead });

        // Where its head must look for something that way, from where its body faces.
        static float Aim(float way) => MathF.Max(-70, MathF.Min(70, way));

        // One wing for itself (0 its left), and the other.
        static DragonPose One(DragonPose pose, int wing, float up, float back, float open, float otherUp, float otherBack, float otherOpen)
        {
            Wings(pose, otherUp, otherBack, otherOpen);
            pose[Joint.WingUp0 + wing * 3] = up;
            pose[Joint.WingBack0 + wing * 3] = back;
            pose[Joint.WingOpen0 + wing * 3] = open;
            return pose;
        }

        // Its wings out flat over what is under it, leaning so far.
        static DragonPose Glide(float lean)
        {
            var pose = Flown(4, 5.8f, 3.7f, -18, 30, 12, 6);
            pose[Joint.Roll] = lean;
            return pose;
        }

        static DragonPose Blend(DragonPose a, DragonPose b, float t)
        {
            var into = a.Copy();
            DragonPose.Mix(a, b, t, into);
            return into;
        }

        // In the air: every foot drawn up under it (feet go with the body there), the tail straight out behind.
        static DragonPose Flown(float pitch, float headAhead, float headUp, float headPitch, float wing, float back, float tail)
        {
            var pose = Wings(Of((Joint.Pitch, pitch), (Joint.HeadAhead, headAhead), (Joint.HeadUp, headUp), (Joint.HeadPitch, headPitch), (Joint.TailLift, tail), (Joint.TailOn, 12), (Joint.TailCurl, 14)), wing, back, 1);
            for (int foot = 0; foot < 4; foot++) Foot(pose, foot, foot < 2 ? -0.7f : -0.8f, -0.35f, foot < 2 ? 0.95f : 0.75f);
            return pose;
        }

        float _leaves = -9, _lands = -9;
        // Whether it stays up between the two, not in one leap from the one to the other.
        bool _hangs;

        // The keys of a blow just told, from `before` on, among those already there: what only settled after another one
        // gives way, and it starts from how it stands now.
        void Weave(int before)
        {
            float first = float.MaxValue;
            for (int i = before; i < _keys.Count; i++) first = MathF.Min(first, _keys[i].At);
            int blow = _blows;
            _keys.RemoveAll(k => k.Blow != blow && k.After && k.At > _clock);
            // A blow that lands within another's gathering: the one that gathers waits for it.
            float lands = float.MinValue;
            foreach (var key in _keys) if (key.Blow != blow && !key.After) lands = MathF.Max(lands, key.At);
            if (lands > first) _keys.RemoveAll(k => k.Blow == blow && k.At <= lands + 0.02f);
            // From here, unless a key it is on its way to is still to come.
            bool under = false;
            foreach (var key in _keys) under |= key.Blow != blow && key.At > _clock;
            if (!under)
            {
                _keys.RemoveAll(k => k.At <= _clock);
                _keys.Add(new Key { At = _clock, Pose = _now.Copy(), Blow = blow, Sway = Sway.Both, Lead = _lead });
            }
            _keys.Sort((a, b) => a.At.CompareTo(b.At));
        }

        // Called off: it reels, roars, falls or is somewhere else.
        public void Drop()
        {
            _keys.Clear();
            _blowsAt.Clear();
            _struck = High > 0.3f;
            _leaves = _lands = _pressed = _bursts = -9;
            _hangs = false;
        }

        // ---- What it does apart from its blows: a whole of so many seconds from when it began ----

        public enum Whole { None, Asleep, Enter, Roar, Stun, Tired, Rise, Fall }

        Whole _whole;
        float _wholeFor = 1;

        public void Begin(Whole whole, float seconds)
        {
            if (whole == _whole) return;
            if (whole != Whole.None) Drop();
            // What it was in goes on into what comes: up from the ground after a stun is a stance of its own.
            _from = _now.Copy();
            _whole = whole;
            _wholeFor = MathF.Max(0.1f, seconds);
            _started = _clock;
            if (whole == Whole.None)
            {
                _keys.Clear();
                _keys.Add(new Key { At = _clock, Pose = _from, Sway = Sway.Both });
                _keys.Add(new Key { At = _clock + 0.55f, Pose = DragonPose.Guard(), Sway = Sway.Both, After = true });
            }
        }

        // ---- What the boss is at, and which of these that is: the game and the preview both ask here ----

        public const float RoarSeconds = 1.6f;

        // `again` when it was fought before and only greets, and how long it takes to come in and how long it is stunned
        // or worn out (BossState.Groggy) for.
        public void Do(BossState state, bool again, float enters, float stunned, float tired = World.GroggySeconds)
        {
            switch (state)
            {
                case BossState.Dormant: Begin(Whole.Asleep, 1); break;
                case BossState.Enter: Begin(again ? Whole.Roar : Whole.Enter, enters); break;
                case BossState.Roar: Begin(Whole.Roar, RoarSeconds); break;
                case BossState.Stun: Begin(Whole.Stun, stunned); break;
                case BossState.Groggy:
                    bool lay = _whole == Whole.Stun, begins = _whole != Whole.Tired;
                    Begin(Whole.Tired, tired);
                    // Down already (stunned out of its finisher): it does not sink once more, but gets as far up as it can.
                    if (begins && lay) (_wholeFor, _started) = (_wholeFor * 1.25f, _clock - _wholeFor * 0.25f);
                    break;
                default: Begin(Whole.None, 1); break;
            }
        }

        // Seconds between two pictures of it, when one takes so long to draw: more of them about a blow, where it is fast.
        public float Apart(float took) => Quick ? Math.Clamp(took * 4, 1f / 30, 1f / 6) : Math.Clamp(took * 7, 1f / 16, 1f / 6);

        readonly List<float> _blowsAt = new List<float>();

        bool Quick
        {
            get
            {
                _blowsAt.RemoveAll(at => at < _clock - 0.16f);
                foreach (float at in _blowsAt) if (at < _clock + 0.2f) return true;
                return false;
            }
        }

        public Whole Doing => _whole;
        public float WholeShare => MathF.Min(1, (_clock - _started) / _wholeFor);

        static readonly DragonPose Curled = Lain(Wings(Of((Joint.Up, -1.35f), (Joint.HeadAhead, 3.7f), (Joint.HeadSide, 2.3f), (Joint.HeadUp, 0.75f), (Joint.HeadPitch, -4), (Joint.HeadYaw, 100), (Joint.TailRoot, 34), (Joint.TailOn, 116), (Joint.TailCurl, 60), (Joint.Jaw, 1), (Joint.Bend, 14)), 12, 58, 0.3f));
        static readonly DragonPose Down = Lain(Wings(Of((Joint.Up, -1.3f), (Joint.Roll, -7), (Joint.HeadAhead, 5.6f), (Joint.HeadSide, 0.7f), (Joint.HeadUp, 0.85f), (Joint.HeadPitch, 2), (Joint.HeadYaw, 22), (Joint.HeadRoll, -14), (Joint.Jaw, 14), (Joint.TailOn, 40), (Joint.TailCurl, 30)), -14, 34, 0.8f));
        static readonly DragonPose Dead = Lain(Wings(Of((Joint.Up, -1.45f), (Joint.Roll, -13), (Joint.Pitch, -3), (Joint.HeadAhead, 5.9f), (Joint.HeadSide, 0.7f), (Joint.HeadUp, 0.7f), (Joint.HeadPitch, 2), (Joint.HeadYaw, 24), (Joint.HeadRoll, -38), (Joint.Jaw, 20), (Joint.TailOn, -26), (Joint.TailCurl, -10), (Joint.Bend, -8)), -22, 40, 0.95f));

        static DragonPose Lain(DragonPose pose)
        {
            Foot(pose, 0, 0.7f, 0.45f, 0);
            Foot(pose, 1, 0.7f, 0.45f, 0);
            Foot(pose, 2, 0.35f, 0.5f, 0);
            Foot(pose, 3, 0.35f, 0.5f, 0);
            return pose;
        }

        // Stances over the length of it, for what is not a blow.
        static readonly (float, DragonPose, Sway)[] Enters =
        {
            (0, Curled, Sway.Both),
            // It wakes: a breath goes into it where it lies and its wings draw in, then its head comes up, and looks.
            (0.06f, With(Curled, (Joint.Breath, 1.8f), (Joint.TailCurl, 46), (Joint.WingUp1, 21)), Sway.Both),
            (0.13f, Wings(With(Curled, (Joint.Breath, -0.8f), (Joint.Up, -1.42f), (Joint.HeadUp, 0.9f)), 26, 62, 0.22f), Sway.Both),
            (0.23f, Wings(With(Curled, (Joint.HeadUp, 2.5f), (Joint.HeadYaw, 66), (Joint.HeadSide, 1.7f), (Joint.HeadAhead, 4.3f), (Joint.HeadPitch, 2), (Joint.Breath, 1.2f)), 20, 56, 0.3f), Sway.Both),
            (0.265f, Wings(With(Curled, (Joint.HeadUp, 2.6f), (Joint.HeadYaw, 60), (Joint.HeadSide, 1.6f), (Joint.HeadAhead, 4.4f), (Joint.HeadPitch, 4)), 22, 56, 0.3f), Sway.Both),
            (0.34f, Wings(With(Curled, (Joint.HeadUp, 2.8f), (Joint.HeadYaw, 6), (Joint.HeadSide, 0.3f), (Joint.HeadAhead, 4.9f), (Joint.HeadPitch, -10), (Joint.Bend, 0), (Joint.Breath, 1.6f), (Joint.TailOn, 90)), 34, 50, 0.4f), Sway.Both),
            // Its breast, its neck behind it, then its haunches, and it shakes the ash off.
            (0.42f, With(DragonPose.Guard(), (Joint.Up, -0.8f), (Joint.Pitch, 12), (Joint.HeadUp, 2.9f), (Joint.HeadAhead, 5.1f), (Joint.HeadPitch, -20), (Joint.TailOn, 80), (Joint.Breath, 1.2f)), Sway.Both),
            (0.49f, With(DragonPose.Guard(), (Joint.Up, -0.35f), (Joint.Pitch, 7), (Joint.HeadUp, 4.6f), (Joint.HeadAhead, 4.6f), (Joint.TailOn, 60)), Sway.Both),
            (0.545f, With(DragonPose.Guard(), (Joint.Pitch, -6), (Joint.HeadUp, 3.0f), (Joint.HeadAhead, 5.0f), (Joint.Roll, 5), (Joint.TailOn, 40)), Sway.Both),
            (0.60f, With(DragonPose.Guard(), (Joint.Roll, -9), (Joint.HeadUp, 3.6f), (Joint.HeadRoll, 18), (Joint.HeadSide, -0.7f), (Joint.TailRoot, 18)), Sway.Both),
            (0.65f, With(DragonPose.Guard(), (Joint.Roll, 7), (Joint.HeadUp, 4.2f), (Joint.HeadRoll, -14), (Joint.HeadSide, 0.5f), (Joint.TailRoot, -18)), Sway.Both),
            // It fills, down on its breast; and as tall as it is, its trunk back on its haunches, it roars.
            (0.725f, Wings(With(DragonPose.Stand(), (Joint.Up, -0.4f), (Joint.Ahead, -0.35f), (Joint.HeadAhead, 3.9f), (Joint.HeadUp, 4.2f), (Joint.HeadPitch, -30), (Joint.Breath, 3), (Joint.Pitch, -2)), 30, 44, 0.6f), Sway.Both),
            (0.785f, Wings(With(DragonPose.Stand(), (Joint.Ahead, -0.5f), (Joint.HeadAhead, 4.7f), (Joint.HeadUp, 6.5f), (Joint.HeadPitch, 28), (Joint.Jaw, 48), (Joint.Breath, -0.4f), (Joint.Pitch, 11), (Joint.TailLift, 10)), 62, 4, 1), Sway.In),
            (0.815f, Wings(With(DragonPose.Stand(), (Joint.Ahead, -0.5f), (Joint.HeadAhead, 4.7f), (Joint.HeadUp, 6.6f), (Joint.HeadPitch, 30), (Joint.Jaw, 50), (Joint.Breath, -0.4f), (Joint.Pitch, 11.5f), (Joint.TailLift, 10)), 64, 4, 1), Sway.Both),
            // Down out of it over the length of the roar, its head to the front.
            (0.92f, Wings(With(DragonPose.Stand(), (Joint.Ahead, -0.1f), (Joint.HeadAhead, 5.4f), (Joint.HeadUp, 5.4f), (Joint.HeadPitch, 10), (Joint.Jaw, 40), (Joint.Pitch, 3), (Joint.TailLift, 14)), 44, 8, 1), Sway.Both),
            (0.96f, Wings(With(DragonPose.Guard(), (Joint.HeadAhead, 5.0f), (Joint.HeadUp, 4.6f), (Joint.HeadPitch, -12), (Joint.Pitch, -2), (Joint.Jaw, 14)), 34, 24, 0.85f), Sway.Both),
            (1, DragonPose.Guard(), Sway.Both),
        };

        static readonly (float, DragonPose, Sway)[] Roars =
        {
            // Its breast fills first, its head down and back on it; its chin goes straight up, and stays.
            (0.10f, Wings(With(DragonPose.Guard(), (Joint.Up, -0.3f), (Joint.HeadAhead, 4.3f), (Joint.HeadUp, 4.4f), (Joint.HeadPitch, -24), (Joint.Breath, 2.2f), (Joint.Pitch, 2)), 30, 44, 0.6f), Sway.Both),
            (0.19f, Wings(With(DragonPose.Guard(), (Joint.Up, -0.55f), (Joint.HeadAhead, 4.0f), (Joint.HeadUp, 3.0f), (Joint.HeadPitch, -32), (Joint.Breath, 3.4f), (Joint.Pitch, -2)), 22, 52, 0.5f), Sway.Both),
            (0.29f, Wings(With(DragonPose.Guard(), (Joint.Ahead, -0.42f), (Joint.Up, 0.1f), (Joint.HeadAhead, 4.0f), (Joint.HeadUp, 6.9f), (Joint.HeadPitch, 48), (Joint.Jaw, 50), (Joint.Pitch, 10), (Joint.Breath, -0.4f), (Joint.TailLift, 6)), 56, 10, 0.95f), Sway.In),
            (0.38f, Wings(With(DragonPose.Guard(), (Joint.Ahead, -0.38f), (Joint.Up, 0.1f), (Joint.HeadAhead, 4.0f), (Joint.HeadUp, 7.0f), (Joint.HeadPitch, 50), (Joint.Jaw, 50), (Joint.Pitch, 10.5f), (Joint.Breath, -0.4f), (Joint.TailLift, 6)), 58, 10, 0.95f), Sway.Both),
            (0.70f, Wings(With(DragonPose.Guard(), (Joint.HeadAhead, 4.6f), (Joint.HeadUp, 6.4f), (Joint.HeadPitch, 34), (Joint.Jaw, 44), (Joint.Pitch, 7), (Joint.Breath, -0.9f), (Joint.TailLift, 9)), 48, 14, 0.9f), Sway.Both),
            // Empty: its head falls below its guard, and comes back up to it.
            (0.86f, Wings(With(DragonPose.Guard(), (Joint.Up, -0.2f), (Joint.HeadAhead, 5.2f), (Joint.HeadUp, 3.9f), (Joint.HeadPitch, -16), (Joint.Jaw, 12), (Joint.Pitch, -4), (Joint.Breath, -1)), 30, 34, 0.7f), Sway.Both),
            (1, DragonPose.Guard(), Sway.Both),
        };

        // As it lies stunned: one wing given way further than the other.
        static readonly DragonPose Slack = One(Down.Copy(), 0, -20, 40, 0.72f, 4, 28, 0.86f);

        // Worn out by its finisher: on its feet still, but low on them, its neck hanging out before it with the jaw open, its
        // wings let down till the tips drag and its tail along the ground. It heaves for breath (Live), its head sinks lower,
        // it tries to get it up once, and by the end of it its head and then its wings come back up.
        static readonly DragonPose Worn = Wings(With(DragonPose.Guard(), (Joint.Up, -0.72f), (Joint.Pitch, -8), (Joint.HeadAhead, 5.3f), (Joint.HeadUp, 1.75f), (Joint.HeadPitch, -24), (Joint.Jaw, 20), (Joint.Breath, -0.8f), (Joint.TailLift, -5), (Joint.TailOn, 12), (Joint.TailCurl, 18)), -16, 42, 0.62f);

        static readonly (float, DragonPose, Sway)[] Tireds =
        {
            (0.05f, Wings(With(DragonPose.Guard(), (Joint.HeadUp, 5.2f), (Joint.HeadPitch, 6), (Joint.Jaw, 30), (Joint.Breath, 0.6f)), 34, 26, 0.8f), Sway.Out),
            (0.15f, Wings(With(Worn, (Joint.Up, -0.95f), (Joint.HeadUp, 1.3f), (Joint.HeadPitch, -32)), -22, 44, 0.66f), Sway.In),
            (0.20f, With(Worn, (Joint.Up, -0.62f), (Joint.HeadUp, 2.0f)), Sway.Out),
            (0.42f, Worn, Sway.Both),
            (0.54f, With(Worn, (Joint.Up, -0.55f), (Joint.HeadUp, 2.9f), (Joint.HeadPitch, -8), (Joint.HeadSide, 0.5f), (Joint.HeadRoll, 5)), Sway.Both),
            (0.62f, With(Worn, (Joint.Up, -0.85f), (Joint.HeadUp, 1.4f), (Joint.HeadPitch, -30)), Sway.In),
            (0.84f, With(Worn, (Joint.HeadUp, 1.6f)), Sway.Both),
            (0.93f, Wings(With(DragonPose.Guard(), (Joint.Up, -0.3f), (Joint.HeadUp, 4.6f), (Joint.HeadAhead, 4.9f), (Joint.Jaw, 10)), 4, 38, 0.66f), Sway.Both),
            (1, DragonPose.Guard(), Sway.Both),
        };

        static readonly (float, DragonPose, Sway)[] Stuns =
        {
            // Struck: its head flung aside, its breast goes down under it, and its chin comes after.
            (0.05f, One(With(DragonPose.Guard(), (Joint.HeadUp, 5.0f), (Joint.HeadAhead, 4.4f), (Joint.HeadSide, 1.4f), (Joint.HeadRoll, 28), (Joint.HeadYaw, 32), (Joint.Jaw, 40), (Joint.Pitch, 5), (Joint.Roll, 10), (Joint.Aside, 0.2f)), 0, 40, 26, 0.8f, 70, 4, 1), Sway.Out),
            (0.13f, One(With(Down, (Joint.Up, -0.95f), (Joint.HeadUp, 3.9f), (Joint.HeadAhead, 4.8f), (Joint.Pitch, -10), (Joint.HeadPitch, 16), (Joint.Roll, 4)), 0, 14, 34, 0.75f, 52, 14, 0.95f), Sway.In),
            (0.165f, One(With(Down, (Joint.Up, -1.42f), (Joint.HeadUp, 2.4f), (Joint.HeadAhead, 5.4f), (Joint.Pitch, -5)), 0, -8, 36, 0.75f, 34, 22, 0.9f), Sway.In),
            (0.20f, One(With(Down, (Joint.Up, -1.38f), (Joint.HeadUp, 0.72f)), 0, -20, 38, 0.75f, 14, 26, 0.85f), Sway.In),
            (0.24f, One(With(Down, (Joint.HeadUp, 1.15f)), 0, -16, 38, 0.75f, 2, 30, 0.85f), Sway.Out),
            (0.29f, Slack, Sway.In),
            (0.62f, Slack, Sway.Both),
            // It gets its head up, and drops it; then it comes up for good.
            (0.70f, One(With(Down, (Joint.Up, -1.1f), (Joint.Pitch, 5), (Joint.HeadUp, 2.6f), (Joint.HeadAhead, 5.1f), (Joint.HeadRoll, 6), (Joint.HeadPitch, 10), (Joint.Jaw, 18)), 0, -6, 36, 0.75f, 12, 30, 0.85f), Sway.Both),
            (0.77f, With(Slack, (Joint.Up, -1.36f), (Joint.HeadUp, 0.75f), (Joint.HeadRoll, -4)), Sway.In),
            (0.81f, With(Slack, (Joint.HeadUp, 1.05f), (Joint.HeadRoll, -2)), Sway.Out),
            (0.90f, With(DragonPose.Guard(), (Joint.Up, -0.6f), (Joint.Pitch, 9), (Joint.HeadUp, 2.4f), (Joint.HeadAhead, 5.3f), (Joint.HeadPitch, -20)), Sway.Both),
            (1, DragonPose.Guard(), Sway.Both),
        };

        static readonly (float, DragonPose, Sway)[] Falls =
        {
            // One last breath that does not come; one wing gives, and it goes over to that side.
            (0.07f, Wings(With(DragonPose.Guard(), (Joint.HeadUp, 5.2f), (Joint.HeadAhead, 4.2f), (Joint.HeadPitch, 10), (Joint.Jaw, 36), (Joint.Pitch, 7), (Joint.Roll, 6)), 58, 14, 0.95f), Sway.Out),
            (0.17f, Wings(With(DragonPose.Guard(), (Joint.HeadUp, 6.3f), (Joint.HeadAhead, 4.2f), (Joint.HeadPitch, 38), (Joint.Jaw, 46), (Joint.Pitch, 9), (Joint.Roll, -3), (Joint.Breath, 2.4f)), 64, 8, 1), Sway.Both),
            (0.20f, Wings(With(DragonPose.Guard(), (Joint.HeadUp, 6.3f), (Joint.HeadAhead, 4.2f), (Joint.HeadPitch, 38), (Joint.Jaw, 46), (Joint.Pitch, 9), (Joint.Roll, -4), (Joint.Breath, 2.4f)), 64, 8, 1), Sway.Both),
            (0.28f, One(With(DragonPose.Guard(), (Joint.Up, -0.15f), (Joint.HeadUp, 5.6f), (Joint.HeadAhead, 4.4f), (Joint.HeadPitch, 26), (Joint.Jaw, 34), (Joint.HeadSide, 0.7f), (Joint.HeadRoll, 14), (Joint.Pitch, 3), (Joint.Roll, -12), (Joint.Aside, -0.3f)), 1, 4, 40, 0.7f, 58, 12, 1), Sway.Both),
            // Down, fast; it is pressed into the ground and stays there a moment.
            (0.345f, One(With(Dead, (Joint.Breath, 1.3f), (Joint.TailCurl, 28), (Joint.Up, -1.62f), (Joint.HeadUp, 4.6f), (Joint.HeadAhead, 4.9f), (Joint.HeadPitch, 14), (Joint.HeadRoll, 6), (Joint.HeadYaw, 10), (Joint.Pitch, -5), (Joint.Roll, -15), (Joint.TailLift, 12)), 1, -10, 40, 0.85f, 66, 6, 1), Sway.In),
            (0.37f, One(With(Dead, (Joint.Breath, 1.3f), (Joint.TailCurl, 28), (Joint.Up, -1.62f), (Joint.HeadUp, 3.4f), (Joint.HeadAhead, 5.3f), (Joint.HeadPitch, 6), (Joint.HeadRoll, -8), (Joint.HeadYaw, 18), (Joint.Pitch, -5), (Joint.Roll, -15), (Joint.TailLift, 12)), 1, -18, 40, 0.9f, 64, 8, 1), Sway.In),
            // Its neck and its head come down after it, once more a little off the ground; its tail, and its wings last of all.
            (0.42f, One(With(Dead, (Joint.TailCurl, -24), (Joint.HeadUp, 0.6f), (Joint.Up, -1.36f), (Joint.TailLift, 4)), 1, -22, 40, 0.95f, 52, 16, 1), Sway.In),
            (0.455f, One(With(Dead, (Joint.HeadUp, 1.1f)), 1, -22, 40, 0.95f, 44, 20, 1), Sway.Out),
            (0.50f, One(With(Dead, (Joint.HeadUp, 0.68f)), 1, -22, 40, 0.95f, 36, 24, 1), Sway.In),
            (0.66f, One(Dead.Copy(), 1, -22, 40, 0.95f, -14, 36, 0.95f), Sway.In),
            (0.70f, One(Dead.Copy(), 1, -22, 40, 0.95f, -6, 38, 0.95f), Sway.Out),
            (0.76f, Dead, Sway.In),
            (1, Dead, Sway.Both),
        };

        static DragonPose With(DragonPose pose, params (Joint, float)[] set)
        {
            pose = pose.Copy();
            foreach (var (joint, value) in set) pose[joint] = value;
            return pose;
        }

        static float Eased(float t, Sway sway)
        {
            t = MathF.Max(0, MathF.Min(1, t));
            switch (sway)
            {
                case Sway.In: return t * t * (0.35f + 0.65f * t);
                case Sway.Out: return 1 - (1 - t) * (1 - t);
                case Sway.Over: { float u = t - 1; return 1 + u * u * (2.4f * u + 1.4f); }
                default: return t * t * (3 - 2 * t);
            }
        }

        // One joint of a whole, that share of the way through it.
        float Along((float At, DragonPose Pose, Sway Sway)[] keys, float share, Joint joint)
        {
            float was = 0, value = _from[joint];
            foreach (var key in keys)
            {
                float to = key.Pose[joint];
                if (share <= key.At) return key.At <= was ? to : value + (to - value) * Eased((share - was) / (key.At - was), key.Sway);
                (was, value) = (key.At, to);
            }
            return value;
        }

        // ---- What leads, and what comes after it ----

        // What a blow is led by: everything else of it comes after that.
        enum Lead { Guard, Paw, Tail, Head, Breast, Wings, Body }

        // Parts that move as one.
        enum Part { Trunk, Breath, Neck, Head, Jaw, TailRoot, TailOn, TailTip, WingUp, WingOpen, WingBack, Foot, Count }

        // How many seconds after the stances each part is, by what leads: under nothing, before them.
        static readonly float[][] Lags =
        {
            //          trunk  breath neck   head   jaw   root   on     tip   wing   open   back
            new[] { 0.00f, 0.00f, 0.06f, 0.11f, 0.02f, 0.07f, 0.14f, 0.23f, 0.04f, 0.09f, 0.07f, 0 },
            new[] { -0.05f, 0.00f, 0.05f, 0.10f, 0.03f, 0.05f, 0.12f, 0.20f, 0.03f, 0.08f, 0.06f, 0 },
            new[] { -0.07f, 0.00f, 0.02f, 0.07f, 0.02f, -0.03f, 0.02f, 0.08f, 0.05f, 0.10f, 0.08f, 0 },
            new[] { 0.02f, -0.06f, 0.00f, 0.00f, 0.00f, 0.09f, 0.16f, 0.25f, 0.04f, 0.09f, 0.07f, 0 },
            new[] { -0.02f, -0.04f, 0.06f, 0.11f, 0.05f, 0.09f, 0.16f, 0.25f, 0.01f, 0.06f, 0.04f, 0 },
            new[] { 0.05f, 0.03f, 0.09f, 0.13f, 0.05f, 0.10f, 0.17f, 0.25f, 0.00f, 0.05f, 0.03f, 0 },
            new[] { 0.00f, 0.00f, 0.05f, 0.09f, 0.03f, 0.10f, 0.17f, 0.26f, 0.04f, 0.09f, 0.07f, 0 },
        };

        // How quickly each part comes to where it is wanted, and how much of what carries it past is taken off it.
        static readonly float[] Quickness = { 36, 20, 28, 26, 48, 22, 16, 12, 26, 22, 20, 0 };
        static readonly float[] Damping = { 0.86f, 0.9f, 0.74f, 0.7f, 0.85f, 0.72f, 0.62f, 0.55f, 0.72f, 0.7f, 0.75f, 0 };

        static Part PartOf(Joint joint)
        {
            switch (joint)
            {
                case Joint.Breath: return Part.Breath;
                case Joint.HeadAhead: case Joint.HeadSide: case Joint.HeadUp: return Part.Neck;
                case Joint.HeadPitch: case Joint.HeadYaw: case Joint.HeadRoll: return Part.Head;
                case Joint.Jaw: return Part.Jaw;
                case Joint.TailRoot: case Joint.TailLift: return Part.TailRoot;
                case Joint.TailOn: return Part.TailOn;
                case Joint.TailCurl: return Part.TailTip;
                case Joint.WingUp0: case Joint.WingUp1: return Part.WingUp;
                case Joint.WingOpen0: case Joint.WingOpen1: return Part.WingOpen;
                case Joint.WingBack0: case Joint.WingBack1: return Part.WingBack;
                default: return joint < Joint.HeadAhead ? Part.Trunk : Part.Foot;
            }
        }

        DragonPose _body = DragonPose.Guard(), _speed = DragonPose.Guard();
        readonly float[] _lags = (float[])Lags[0].Clone();
        bool _still = true;
        Lead _lead;

        // Its body after its stances, every joint with its own weight. Its feet are where they are set.
        void Follow(float seconds)
        {
            var lags = Lags[(int)Leads()];
            float into = 1 - MathF.Exp(-seconds * 14);
            for (int part = 0; part < _lags.Length; part++) _lags[part] += (lags[part] - _lags[part]) * into;
            bool cut = _still || seconds > 0.3f || _whole == Whole.Asleep;
            _still = false;
            int steps = Math.Max(1, (int)MathF.Ceiling(seconds * 120));
            float dt = seconds / steps;
            for (var joint = (Joint)0; joint < Joint.Count; joint++)
            {
                var part = PartOf(joint);
                if (cut || part == Part.Foot)
                {
                    _body[joint] = _now[joint];
                    _speed[joint] = 0;
                    continue;
                }
                float quick = Quickness[(int)part], damping = Damping[(int)part];
                // What leads is stiff with it: it is where it must be when its blow lands.
                if (_lags[(int)part] < 0.03f) quick = MathF.Max(quick, 52);
                // The weight of a part keeps it that much behind what it is after; it is sent off as much earlier.
                float want = StanceAt(joint, _clock + 2 * damping / quick - _lags[(int)part]);
                float at = _body[joint], speed = _speed[joint];
                for (int i = 0; i < steps; i++)
                {
                    speed += ((want - at) * quick * quick - speed * 2 * damping * quick) * dt;
                    at += speed * dt;
                }
                _body[joint] = at;
                _speed[joint] = speed;
            }
        }

        // What leads just now: the blow its next stance belongs to.
        Lead Leads()
        {
            if (_whole != Whole.None) return _whole == Whole.Roar ? Lead.Breast : _whole == Whole.Enter ? Lead.Breast : Lead.Body;
            foreach (var key in _keys) if (key.At > _clock) return key.Lead;
            return Lead.Guard;
        }

        // Where a stance has a joint at that time: some parts are ahead of now, and some behind.
        float StanceAt(Joint joint, float at)
        {
            if (_whole != Whole.None)
            {
                var keys = Keys(_whole);
                return keys == null ? Curled[joint] : Along(keys, Math.Clamp((at - _started) / _wholeFor, 0, 1), joint);
            }
            int count = _keys.Count;
            if (count == 0) return Home[joint];
            if (at <= _keys[0].At) return _keys[0].Pose[joint];
            for (int i = 1; i < count; i++)
            {
                Key a = _keys[i - 1], b = _keys[i];
                if (at > b.At) continue;
                float from = a.Pose[joint];
                return b.At <= a.At ? b.Pose[joint] : from + (b.Pose[joint] - from) * Eased((at - a.At) / (b.At - a.At), b.Sway);
            }
            return _keys[count - 1].Pose[joint];
        }

        static (float, DragonPose, Sway)[] Keys(Whole whole) => whole == Whole.Enter ? Enters : whole == Whole.Roar ? Roars : whole == Whole.Stun ? Stuns : whole == Whole.Tired ? Tireds : whole == Whole.Fall ? Falls : null;

        static readonly DragonPose Ready = DragonPose.Guard(), Hovers = Glide(0);

        // What it goes back to with nothing told to it: on its feet, or up on its wings until it is told to come down.
        DragonPose Home => Aloft && _hangs ? Hovers : Ready;

        bool Aloft => _whole == Whole.None && _clock > _leaves && _clock < _lands;

        // ---- A step of time ----

        float _breathPhase, _headLag, _bendLag, _tailLag, _tipLag, _free = 1, _walk, _afoot = 1, _flap, _beats, _drop;
        // Struck out of the air, and not on the ground yet.
        bool _struck;

        static float Near(float value, float to, float rate, float seconds) => value + (to - value) * (1 - MathF.Exp(-seconds * rate));

        // How far it has walked in it (tiles), how far it has turned (degrees, to its left), and which way it wants to
        // look (degrees off from where it faces).
        public void Step(float seconds, float walked, float turned, float look, bool walking)
        {
            _clock += seconds;
            Stepped = 0;
            _spin = Near(_spin, seconds > 0 ? turned / seconds : 0, 7, seconds);
            _stride = Near(_stride, walking ? 1 : MathF.Min(0.6f, MathF.Abs(_spin) / 90), 7, seconds);
            _walk = Near(_walk, walking ? 1 : 0, 5, seconds);
            _look = Near(_look, Aim(look), 4, seconds);
            // Its head goes round before it, its breast with that, and its tail comes after, the tip of it last.
            _headLag = Near(_headLag, _spin * 0.42f, 9, seconds);
            _bendLag = Near(_bendLag, _spin * 0.14f, 6, seconds);
            _tailLag = Near(_tailLag, -_spin * 0.36f, 4, seconds);
            _tipLag = Near(_tipLag, _tailLag, 3, seconds);

            bool on = _whole == Whole.None && Swings();
            for (var joint = (Joint)0; joint < Joint.Count; joint++) _now[joint] = StanceAt(joint, _clock);
            Rise(seconds);
            Follow(seconds);
            var shown = _shown;
            shown.Set(_body);
            Live(shown, seconds, walked, turned, on);
            // Let the last spring motion settle completely, including subpixel tail drift.
            if (_whole == Whole.Fall && WholeShare > 0.8f)
                DragonPose.Mix(shown, Dead, Eased((WholeShare - 0.8f) / 0.1f, Sway.Both), shown);
            Burn(seconds, _now);
        }

        // How high it is off the ground: as its blow has it, or falling out of that if it was struck down.
        void Rise(float seconds)
        {
            if (Aloft)
            {
                _drop = 0;
                _struck = false;
                float u = (_clock - _leaves) / (_lands - _leaves);
                // Up quickly, a while at its height, and down faster than it went.
                if (_hangs) High = 5.2f * Eased((_clock - _leaves) / 0.6f, Sway.Out) * (1 - Eased(1 - (_lands - _clock) / 0.4f, Sway.In));
                else High = 5.2f * (u < 0.5f ? Eased(u / 0.5f, Sway.Out) : u < 0.62f ? 1 : 1 - Eased((u - 0.62f) / 0.38f, Sway.In));
                return;
            }
            if (High <= 0) return;
            // It came down as it was told to.
            if (!_struck) { High = 0; return; }
            _drop += 34 * seconds;
            High -= _drop * seconds;
            if (High > 0) return;
            High = 0;
            _struck = false;
            // It hits the ground: all of it is pressed down into that.
            _speed[Joint.Up] -= _drop * 0.6f;
            _speed[Joint.HeadUp] -= _drop * 1.6f;
            _speed[Joint.WingUp0] -= _drop * 26;
            _speed[Joint.WingUp1] -= _drop * 22;
            _speed[Joint.TailLift] += _drop * 14;
            _drop = 0;
        }

        // The stances behind it are let go, once nothing of it is that far behind; false when it has no more of them.
        bool Swings()
        {
            const float behind = 0.35f;
            while (_keys.Count > 1 && _keys[1].At <= _clock - behind) _keys.RemoveAt(0);
            if (_keys.Count == 0) return false;
            var last = _keys[_keys.Count - 1];
            if (_clock <= last.At) return true;
            if (last.After)
            {
                if (_clock > last.At + behind) _keys.Clear();
                return false;
            }
            // Held at the end of a blow with nothing after it: back to its guard.
            if (_clock > last.At + 0.05f)
            {
                _lead = Lead.Guard;
                _keys.Add(new Key { At = _clock, Pose = last.Pose, Blow = last.Blow });
                _keys.Add(new Key { At = _clock + 0.8f, Pose = Home, After = true, Blow = last.Blow });
            }
            return true;
        }

        static readonly float[] GaitOf = { 0.25f, 0.75f, 0, 0.5f };
        const float Stride = 2.9f, Swing = 0.34f;
        readonly bool[] _off = new bool[4];

        // What never stops: breath, a gaze, the sway of its tail and wings, its walk. A blow takes over from it and gives it back a
        // little at a time.
        void Live(DragonPose pose, float seconds, float walked, float turned, bool busy)
        {
            bool lying = _whole == Whole.Asleep || _whole == Whole.Stun || _whole == Whole.Enter && WholeShare < 0.3f;
            bool dead = _whole == Whole.Fall && WholeShare > 0.3f;
            bool afoot = _whole == Whole.None && !busy && High <= 0;
            _free = Near(_free, _whole == Whole.None && !busy ? 1 : 0, busy ? 9 : 5, seconds);
            _afoot = Near(_afoot, afoot ? 1 : 0, 10, seconds);
            float still = dead ? MathF.Max(0, 1 - (WholeShare - 0.3f) * 8) : 1;
            // Slow, in quicker than out; its trunk is lifted by it, and its neck and its wings go with that a little later.
            // Integrate the rate so a change of gait cannot restart a long breath.
            bool worn = _whole == Whole.Tired && WholeShare < 0.9f;
            _breathPhase += seconds * (lying ? 1.5f : worn ? 4.4f : 1.9f + 0.6f * _walk);
            float t = _breathPhase, rest = still * (0.35f + 0.65f * _free);
            float breath = MathF.Sin(t + 0.35f * MathF.Sin(t));
            pose[Joint.Breath] += breath * (lying ? 1.2f * still : 0.35f * still + 0.75f * rest);
            pose[Joint.Up] += MathF.Sin(t - 0.35f) * (lying ? 0.05f * still : 0.09f * rest);
            pose[Joint.HeadUp] += MathF.Sin(t - 1.1f) * 0.17f * rest;
            pose[Joint.HeadPitch] += MathF.Sin(t - 1.4f) * 2.2f * rest;
            pose[Joint.HeadAhead] += MathF.Sin(t * 0.5f) * 0.07f * rest;
            if (worn)
            {
                // Its whole trunk heaves with it, and its jaw and its wing tips go along.
                pose[Joint.Breath] += breath * 1.3f;
                pose[Joint.Up] += MathF.Sin(t - 0.35f) * 0.13f;
                pose[Joint.HeadUp] += MathF.Sin(t - 1.1f) * 0.24f;
                pose[Joint.Jaw] += MathF.Sin(t - 0.7f) * 7;
                for (int s = 0; s < 2; s++) pose[Joint.WingUp0 + s * 3] += MathF.Sin(t - 0.9f) * 5;
            }
            for (int s = 0; s < 2; s++)
            {
                pose[Joint.WingUp0 + s * 3] += MathF.Sin(t - 0.9f - 0.3f * s) * 3.6f * rest;
                pose[Joint.WingOpen0 + s * 3] += MathF.Sin(t - 1.5f - 0.3f * s) * 0.03f * rest;
            }
            // Its tail is never quite still, at a pace that is not its breath's.
            float sway = still * (lying ? 0.25f : 0.35f + 0.65f * _free);
            pose[Joint.TailRoot] += MathF.Sin(_clock * 1.1f) * 5 * sway + _tailLag;
            pose[Joint.TailOn] += MathF.Sin(_clock * 1.1f - 0.9f) * 12 * sway + _tailLag * 0.6f + _tipLag * 0.4f;
            pose[Joint.TailCurl] += (MathF.Sin(_clock * 1.1f - 1.8f) * 11 + MathF.Sin(_clock * 1.73f) * 6) * sway + _tipLag * 0.9f;
            float gaze = (_look * 0.8f + _headLag) * _free;
            pose[Joint.HeadYaw] += gaze;
            pose[Joint.HeadSide] += 1.6f * MathF.Sin(gaze * MathF.PI / 180);
            Restless(pose, seconds, _free);
            if (_whole == Whole.Stun && WholeShare > 0.3f && WholeShare < 0.7f) Twitch(pose);
            Beat(pose, seconds, busy);
            Press(pose);
            Tremble(pose);

            // It leans into its turn, and holds itself up on the wing that is outside.
            float turns = _bendLag * _afoot;
            pose[Joint.Bend] += turns;
            pose[Joint.Roll] += turns * 0.45f;
            pose[Joint.WingUp0] -= turns * 0.9f;
            pose[Joint.WingUp1] += turns * 0.9f;

            // Walking it is longer and lower than it stands: its weight ahead of it, its head out before it, its tail straight behind.
            float goes = _walk * _afoot;
            pose[Joint.Pitch] -= 5 * goes;
            pose[Joint.Up] -= 0.16f * goes;
            pose[Joint.HeadAhead] += 1.0f * goes;
            pose[Joint.HeadUp] -= 1.35f * goes;
            pose[Joint.HeadPitch] += 2 * goes;
            pose[Joint.TailLift] += 7 * goes;
            pose[Joint.TailOn] -= 12 * goes;
            pose[Joint.TailCurl] -= 22 * goes;
            pose[Joint.WingBack0] += 9 * goes;
            pose[Joint.WingBack1] += 9 * goes;

            // On its feet: one after another, each stays where it is set while the body goes on over it.
            float way = walked + MathF.Abs(turned) * 0.028f;
            if (_whole == Whole.None) _gait += way / Stride;
            float weight = _stride * _afoot;
            if (weight < 0.02f) { Array.Clear(_off, 0, 4); return; }
            float along = 0.25f + 0.75f * _walk;
            // Turn around the planted feet. Offset each paw against the arc of its shoulder.
            float pivot = Math.Clamp(_spin / 90, -1, 1) * (1 - _walk);
            for (int foot = 0; foot < 4; foot++)
            {
                float u = _gait + GaitOf[foot];
                u -= MathF.Floor(u);
                bool air = u < Swing;
                float ahead, up = 0;
                if (air)
                {
                    float v = u / Swing;
                    ahead = -0.5f + Eased(v, Sway.Both);
                    up = MathF.Sin(v * MathF.PI) * (foot < 2 ? 0.75f : 0.6f);
                }
                else ahead = 0.5f - (u - Swing) / (1 - Swing);
                if (_off[foot] && !air && weight > 0.3f) Stepped |= 1 << foot;
                _off[foot] = air;
                pose[Joint.FootA0 + foot * 3] += ahead * Stride * (1 - Swing) * weight * along;
                float side = foot % 2 == 0 ? 1 : -1;
                float arc = ahead * weight * pivot * side;
                pose[Joint.FootA0 + foot * 3] -= arc * 0.65f;
                pose[Joint.FootS0 + foot * 3] += arc * (foot < 2 ? 1.15f : -1.15f);
                pose[Joint.FootU0 + foot * 3] += up * weight;
            }
            // Twice in a stride it is pushed on from behind; the shoulder over the foot it stands on is up.
            float roll = MathF.Sin((_gait + 0.1f) * MathF.PI * 2), push = _gait * MathF.PI * 4;
            // The forefeet touch at gait .09 and .59. Load the shoulder just after contact.
            float load = MathF.Max(0, MathF.Cos(push - 1.75f)) * goes;
            pose[Joint.Up] -= 0.15f * load;
            pose[Joint.Aside] -= 0.13f * roll * goes;
            pose[Joint.HeadPitch] += 3 * load;
            pose[Joint.Roll] += roll * 3.8f * weight;
            pose[Joint.Bend] += MathF.Sin((_gait + 0.3f) * MathF.PI * 2) * 6 * weight;
            pose[Joint.Pitch] += MathF.Sin(push) * 1.6f * weight;
            pose[Joint.Ahead] += MathF.Sin(push - 0.6f) * 0.12f * goes;
            pose[Joint.Up] += MathF.Sin(push + 1) * 0.1f * weight;
            pose[Joint.HeadUp] += MathF.Sin(push + 0.1f) * 0.22f * weight;
            pose[Joint.HeadAhead] += MathF.Sin(push - 1.2f) * 0.14f * goes;
            pose[Joint.HeadSide] -= roll * 0.18f * weight;
            pose[Joint.TailRoot] -= roll * 7 * weight;
            pose[Joint.TailOn] -= MathF.Sin((_gait - 0.02f) * MathF.PI * 2) * 6 * weight;
            pose[Joint.TailCurl] -= MathF.Sin((_gait - 0.16f) * MathF.PI * 2) * 8 * weight;
            pose[Joint.WingUp0] += roll * 3 * weight;
            pose[Joint.WingUp1] -= roll * 3 * weight;
        }

        // Up on its wings: a stroke down that lifts it, quicker than the one back up, its neck and its tail after it. It
        // sinks between them, and more the longer it hangs there; then one is harder and has it up again.
        void Beat(DragonPose pose, float seconds, bool busy)
        {
            _flap = Near(_flap, Aloft && _hangs && _clock > _leaves + 0.5f && _clock < _lands - 0.62f ? busy ? 0.45f : 1 : 0, 6, seconds);
            if (_flap < 0.01f) { _beats = 0.3f; return; }
            _beats += seconds / 0.82f;
            float turn = _beats * MathF.PI * 2, stroke = MathF.Sin(turn + 0.55f * MathF.Sin(turn)), later = MathF.Sin(turn - 1.0f);
            float hard = 0.8f + 0.2f * MathF.Sin(_beats * MathF.PI * 2 / 3), tired = 0.5f - 0.5f * MathF.Cos(_beats * MathF.PI * 2 / 3);
            for (int s = 0; s < 2; s++)
            {
                pose[Joint.WingUp0 + s * 3] += (stroke * 34 * hard + 6) * _flap;
                pose[Joint.WingBack0 + s * 3] += MathF.Sin(turn - 0.7f) * 9 * _flap;
                pose[Joint.WingOpen0 + s * 3] -= MathF.Max(0, MathF.Cos(turn - 0.3f)) * 0.28f * _flap;
            }
            High = MathF.Max(0, High + (-later * 0.22f - 0.3f * tired) * _flap);
            pose[Joint.Pitch] += (MathF.Sin(turn - 1.6f) * 3 + 3 * tired) * _flap;
            pose[Joint.Breath] += MathF.Sin(turn - 0.4f) * 1.2f * _flap;
            pose[Joint.HeadUp] += (MathF.Sin(turn - 2.0f) * 0.3f - 0.35f * tired) * _flap;
            pose[Joint.HeadYaw] += MathF.Sin(_clock * 1.3f) * 16 * _flap;
            pose[Joint.HeadSide] += MathF.Sin(_clock * 1.3f) * 0.45f * _flap;
            pose[Joint.TailLift] += (MathF.Sin(turn - 2.2f) * 7 - 6 * tired) * _flap;
            pose[Joint.TailRoot] += MathF.Sin(_clock * 1.9f) * 9 * _flap;
            pose[Joint.TailOn] += MathF.Sin(_clock * 1.9f - 1.1f) * 16 * _flap;
            for (int foot = 0; foot < 4; foot++) pose[Joint.FootU0 + foot * 3] -= (MathF.Sin(turn - 1.4f - 0.4f * foot) * 0.12f + 0.1f) * _flap;
        }

        // When it began to hold its star shut in, and when it lets it go.
        float _pressed = -9, _bursts = -9;

        // Curled about its star: that beats in its breast quicker and quicker and pushes it open from inside, its tail draws in,
        // and just before it goes all of it is still.
        void Press(DragonPose pose)
        {
            if (_clock < _pressed || _clock > _bursts) return;
            float elapsed = _clock - _pressed;
            float u = elapsed / MathF.Max(0.1f, _bursts - _pressed);
            float on = MathF.Min(1, (_clock - _pressed) * 4) * MathF.Min(1, MathF.Max(0, _bursts - _clock - 0.16f) * 12);
            // From one and a half a second to five of them.
            float turn = MathF.PI * 2 * (_clock - _pressed) * (1.5f + 1.75f * u), beat = MathF.Pow(0.5f + 0.5f * MathF.Sin(turn), 3);
            pose[Joint.Breath] += (beat * 2.4f - 0.6f) * on;
            pose[Joint.Up] += beat * (0.12f + 0.12f * u) * on;
            pose[Joint.HeadUp] += (0.5f + 0.5f * MathF.Sin(turn - 0.9f)) * 0.22f * on;
            pose[Joint.TailCurl] += (22 * u + 7 * MathF.Sin(turn - 1.6f)) * Math.Clamp(pose[Joint.TailOn] / 24, -1, 1) * on;
            for (int s = 0; s < 2; s++)
            {
                pose[Joint.WingOpen0 + s * 3] += beat * (0.08f + 0.14f * u) * on;
                pose[Joint.WingUp0 + s * 3] += (beat * 5 + MathF.Sin(elapsed * (30 + 7 * u) + s) * 1.6f * u) * on;
            }
            pose[Joint.HeadSide] += MathF.Sin(elapsed * (32 + 8 * u)) * 0.06f * u * on;
            pose[Joint.Aside] += MathF.Sin(elapsed * (36 + 7 * u) + 1) * 0.05f * u * on;
        }

        // Where it lies stunned something in it jerks, now one part of it and now another, never at even times.
        void Twitch(DragonPose pose)
        {
            float t = _clock - _started, a = Jerk(t, 1.9f, 0.4f), b = Jerk(t, 1.37f, 1.1f), c = Jerk(t, 2.3f, 0.9f);
            float fade = Eased((0.7f - WholeShare) / 0.08f, Sway.Both);
            float strain = Eased((WholeShare - 0.3f) / 0.3f, Sway.Both) * fade;
            a *= fade;
            b *= fade;
            c *= fade;
            pose[Joint.WingUp1] -= 12 * strain;
            pose[Joint.HeadRoll] -= 9 * strain;
            pose[Joint.WingUp1] += 13 * a;
            pose[Joint.WingOpen1] += 0.08f * a;
            pose[Joint.HeadRoll] += 9 * b;
            pose[Joint.HeadUp] += 0.2f * b;
            pose[Joint.Jaw] += 8 * b;
            pose[Joint.TailCurl] += 24 * c;
            pose[Joint.FootU0] += 0.22f * c;
        }

        static float Jerk(float t, float every, float at)
        {
            float u = t - at;
            u -= MathF.Floor(u / every) * every;
            return u < 0.05f ? u / 0.05f : MathF.Exp(-(u - 0.05f) * 11) * MathF.Cos((u - 0.05f) * 30);
        }

        // Left alone a while: it scrapes the ground, or looks up at the star, or settles its wings.
        void Restless(DragonPose pose, float seconds, float free)
        {
            if (free < 0.02f) { _restless = MathF.Max(_restless, 2); _habit = -9; return; }
            if (_stride > 0.3f || free < 0.6f) _restless = MathF.Max(_restless, 2);
            _restless -= seconds;
            if (_restless <= 0)
            {
                _restless = 6.5f;
                _habit = _clock;
                _kind = (_kind + 1) % 3;
            }
            float u = (_clock - _habit) / 2.2f;
            if (u < 0 || u > 1) return;
            float up = MathF.Sin(MathF.Min(1, MathF.Min(u, 1 - u) * 3.4f) * MathF.PI / 2) * free * (1 - MathF.Min(1, _stride));
            switch (_kind)
            {
                case 0:
                    // A fore foot drawn back over the stone, twice.
                    float rake = MathF.Sin(u * MathF.PI * 4);
                    pose[Joint.FootA0] += 0.6f * rake * up;
                    pose[Joint.FootU0] += MathF.Max(0, MathF.Cos(u * MathF.PI * 4)) * 0.4f * up;
                    pose[Joint.Roll] -= 3 * up;
                    pose[Joint.HeadUp] -= 0.7f * up;
                    pose[Joint.HeadPitch] -= 12 * up;
                    break;
                case 1:
                    pose[Joint.HeadUp] += 2.0f * up;
                    pose[Joint.HeadAhead] -= 1.0f * up;
                    pose[Joint.HeadPitch] += 34 * up;
                    float scan = MathF.Sin((u - 0.5f) * 5) * up;
                    pose[Joint.HeadYaw] += 18 * scan;
                    pose[Joint.HeadSide] += 0.48f * scan;
                    pose[Joint.HeadRoll] -= 9 * scan;
                    pose[Joint.Jaw] += 6 * up;
                    break;
                default:
                    for (int s = 0; s < 2; s++)
                    {
                        pose[Joint.WingUp0 + s * 3] += (24 + 6 * MathF.Sin(u * 26 + s)) * up;
                        pose[Joint.WingOpen0 + s * 3] += 0.25f * up;
                    }
                    pose[Joint.HeadRoll] += 10 * up;
                    break;
            }
        }

        // Roaring, breathing fire, holding a star: it shakes.
        void Tremble(DragonPose pose)
        {
            float jaw = pose[Joint.Jaw], held = pose[Joint.Breath];
            float shake = jaw > 32 ? (jaw - 32) / 14 : 0;
            if (_whole == Whole.None) shake += MathF.Max(0, held - 2.2f) * 0.5f;
            if (shake <= 0 || _whole == Whole.Fall) return;
            shake = MathF.Min(1, shake);
            pose[Joint.HeadUp] += MathF.Sin(_clock * 47) * 0.05f * shake;
            pose[Joint.HeadSide] += MathF.Sin(_clock * 41 + 1) * 0.05f * shake;
            pose[Joint.Jaw] += MathF.Sin(_clock * 38) * 3 * shake;
            pose[Joint.WingUp0] += MathF.Sin(_clock * 34) * 2 * shake;
            pose[Joint.WingUp1] += MathF.Sin(_clock * 36 + 2) * 2 * shake;
        }

        // Its throat glows as it fills, and dims once it has breathed out.
        void Burn(float seconds, DragonPose pose)
        {
            float want = MathF.Max(0, MathF.Min(1, (pose[Joint.Breath] - 0.9f) / 1.6f));
            if (pose[Joint.Jaw] > 30 && _whole != Whole.Stun && _whole != Whole.Tired && _whole != Whole.Fall) want = 1;
            if (_whole == Whole.Asleep) want = 0;
            Fire += (want - Fire) * (1 - MathF.Exp(-seconds * (want > Fire ? 9 : 4)));
            float heat = _whole == Whole.Fall ? 0 : MathF.Max(0, (pose[Joint.Breath] - 2.2f) / 1.4f);
            Heat += (MathF.Min(1, heat) - Heat) * (1 - MathF.Exp(-seconds * 6));
        }
    }
}
