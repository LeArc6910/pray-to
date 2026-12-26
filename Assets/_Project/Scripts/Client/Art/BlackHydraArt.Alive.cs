using System;

namespace Game.Client
{
    // The black hydra when nothing is asked of it (HydraMotion.Live): it breathes, each neck to a time of its own, looks about
    // as each head's temper is, walks on its four feet and drags its tail.
    sealed partial class HydraMotion
    {
        // Breath and sway of each head: how often, how far; none is a multiple of another, so they never fall in step.
        static readonly float[] Breathes = { 2.7f, 1.63f, 1.05f }, Sways = { 0.83f, 1.31f, 0.47f };
        // How fast each turns to look: at once, sliding, by and by.
        static readonly float[] Heeds = { 11, 4.2f, 1.7f };

        readonly float[] _calm = { 1, 1, 1 }, _heeding = new float[3], _lag = new float[3];
        // What a head is about of itself: what, since when, for how long, and when it will be next.
        readonly int[] _habit = { -1, -1, -1 }, _habits = new int[3];
        readonly float[] _since = new float[3], _lasts = { 1, 1, 1 }, _next = { 1.2f, 2.4f, 3.6f };
        float _tailLag, _gait, _stride, _wagged;
        // How far the fierce one's teeth are shown to the sly one, which leans out of it and looks down its nose.
        float _snubs;

        void Live(float seconds, float turned, float look, bool walking)
        {
            bool dead = Doing == Whole.Fall, down = Doing == Whole.Stun, asleep = Doing == Whole.Asleep;
            _snubs *= MathF.Exp(-seconds * 6);
            for (int i = 0; i < 3; i++)
            {
                bool free = Doing == Whole.None && !_heads[i].Busy && !_look.Sunk;
                _calm[i] += ((free ? 1 : 0) - _calm[i]) * (1 - MathF.Exp(-seconds * (free ? 3 : 12)));
                float calm = _calm[i], side = 1 - i;
                var pose = _poses[i];
                float breath = Clock * Breathes[i] + i * 1.9f, sway = Clock * Sways[i] + i * 2.6f;
                if (asleep || down)
                {
                    pose[Up] += MathF.Sin(Clock * (0.9f + 0.17f * i) + i * 2) * (asleep ? 0.1f : 0.05f);
                    pose[Jaw] += MathF.Max(0, MathF.Sin(Clock * (0.9f + 0.17f * i) + i * 2 + 1)) * (down ? 5 : 1.5f);
                    // One eye open: now and again the sly one's head turns a little in its sleep.
                    if (asleep && i == Sly) pose[Yaw] += 22 * MathF.Max(0, MathF.Sin(Clock * 0.43f)) * MathF.Sin(Clock * 0.9f);
                }
                else if (!dead)
                {
                    // Even with something to do it breathes.
                    float part = 0.35f + 0.65f * calm;
                    pose[Up] += MathF.Sin(breath) * (i == Drowsy ? 0.24f : 0.15f) * part * (pose[Pin] > 0.5f ? 0 : 1);
                    pose[Ahead] += MathF.Sin(breath * 0.5f + 1) * 0.12f * calm;
                    pose[Jaw] += MathF.Sin(breath - 0.6f) * (i == Fierce ? 5 : 2.5f) * calm;
                }
                // It sees where it is to look before the body has come round to it, the drowsy one after.
                _heeding[i] += (look - _heeding[i]) * (1 - MathF.Exp(-seconds * Heeds[i]));
                _lag[i] += -turned * (i == Drowsy ? 0.8f : 0.45f);
                _lag[i] *= MathF.Exp(-seconds * (i == Fierce ? 7 : i == Sly ? 4.5f : 2.4f));
                float to = Clamp(_heeding[i], 80) * (i == Drowsy ? 0.55f : 0.75f) + Clamp(_lag[i], 38);
                pose[Yaw] += to * calm;
                pose[Side] += 2.2f * MathF.Sin(to * Rad) * calm;
                pose[Ahead] -= 0.5f * MathF.Abs(MathF.Sin(to * Rad)) * calm;
                if (calm < 0.01f) continue;
                switch (i)
                {
                    case Fierce:
                        // Never still: small jerks, its nose always at something.
                        pose[Yaw] += 7 * Snap(Clock * 0.8f + 7) * calm;
                        pose[Pitch] += 5 * Snap(Clock * 0.63f + 31) * calm;
                        pose[Side] += 0.22f * MathF.Sin(sway) * calm;
                        break;
                    case Sly:
                        // Like a snake before it strikes: from side to side, its head always level and on you.
                        float s = MathF.Sin(sway), late = MathF.Sin(sway - 0.9f);
                        pose[Side] += 1.25f * s * calm;
                        pose[Bow] -= 1.3f * late * calm;
                        pose[Yaw] -= 13 * s * calm;
                        pose[Up] += (0.8f * _snubs - 0.45f * (0.5f + 0.5f * MathF.Cos(sway * 2))) * calm;
                        pose[Side] -= 0.9f * _snubs * calm;
                        pose[Yaw] += 48 * _snubs * calm;
                        pose[Pitch] -= 20 * _snubs * calm;
                        break;
                    default:
                        // Down by little and little, and up again with a start.
                        float n = Clock * 0.21f, u = n - MathF.Floor(n), nod = u < 0.86f ? u / 0.86f * (u / 0.86f) : 1 - Eased((u - 0.86f) / 0.14f, Ease.Over);
                        if (_habit[i] >= 0) nod = MathF.Min(nod, 0.3f);
                        pose[Up] -= 1.3f * nod * calm;
                        pose[Pitch] -= 17 * nod * calm;
                        pose[Roll] -= 9 * nod * calm;
                        pose[Jaw] -= 8 * nod * calm;
                        pose[Side] += 0.3f * MathF.Sin(sway) * calm;
                        break;
                }
                Restless(i, pose, calm, seconds, walking);
            }
        }

        // What a head does of itself now and then. Two that are neighbours may be at it together.
        void Restless(int head, float[] pose, float calm, float seconds, bool walking)
        {
            float side = 1 - head;
            if (_habit[head] < 0)
            {
                _next[head] -= seconds * (walking ? 0.5f : 1);
                if (_next[head] > 0 || calm < 0.9f) return;
                int n = _habits[head]++;
                float some = PixelNoise.Value(n, head, 23);
                _habit[head] = n % 3;
                _since[head] = Clock;
                switch (head)
                {
                    case Fierce: (_lasts[head], _next[head]) = (_habit[head] == 2 ? 1.7f : 1.1f, 1.3f + 1.6f * some); break;
                    case Sly: (_lasts[head], _next[head]) = (2.8f, 2.6f + 2.4f * some); break;
                    default: (_lasts[head], _next[head]) = (_habit[head] == 0 ? 2.6f : 1.8f, 3.2f + 3 * some); break;
                }
            }
            float u = (Clock - _since[head]) / _lasts[head];
            if (u >= 1)
            {
                _habit[head] = -1;
                return;
            }
            // Quickly there and quickly back, or by and by.
            float t = Eased(MathF.Min(u, 1 - u) * (head == Fierce ? 9 : head == Sly ? 3.2f : 3.6f), head == Fierce ? Ease.Out : Ease.Both) * calm;
            switch (head * 3 + _habit[head])
            {
                case 0:
                    // Round to its left: what was that?
                    pose[Yaw] += 72 * t;
                    pose[Ahead] -= 0.7f * t;
                    pose[Side] += 0.7f * t;
                    pose[Up] += 0.6f * t;
                    pose[Jaw] -= 14 * t;
                    break;
                case 1:
                    // A snap at nothing, forward.
                    float bite = MathF.Max(0, MathF.Sin(MathF.Min(1, MathF.Max(0, u - 0.25f) * 3) * MathF.PI));
                    pose[Ahead] += (1.5f * bite - 0.9f) * t;
                    pose[Up] += (0.5f - 1.2f * bite) * t;
                    pose[Jaw] += (u < 0.42f ? 24 : -26) * t;
                    break;
                case 2:
                    // Its teeth, to the one beside it.
                    if (_gone[Sly]) goto case 0;
                    pose[Yaw] -= 104 * t;
                    pose[Pitch] += 20 * t;
                    pose[Up] += 1.1f * t;
                    pose[Ahead] -= 0.7f * t;
                    pose[Jaw] += (20 + 5 * MathF.Sin(Clock * 34)) * t;
                    pose[Roll] += 12 * t;
                    _snubs = t;
                    break;
                case 3:
                    // Low, almost along the ground, it peers up from under.
                    pose[Up] -= 4.6f * t;
                    pose[Ahead] += 2.9f * t;
                    pose[Pitch] += 13 * t;
                    pose[Jaw] -= 18 * t;
                    pose[Side] += 0.8f * MathF.Sin(Clock * 2.2f) * t;
                    break;
                case 4:
                    // It leans over to the drowsy one, close, as if to tell it something.
                    if (_gone[Drowsy]) goto case 3;
                    pose[Side] -= 1.9f * t;
                    pose[Ahead] += 0.3f * t;
                    pose[Up] -= 2.0f * t;
                    pose[Yaw] -= 58 * t;
                    pose[Pitch] -= 16 * t;
                    pose[Jaw] += (-10 + 9 * MathF.Max(0, MathF.Sin(Clock * 9))) * t;
                    break;
                case 5:
                    // Up, and its head on one side.
                    pose[Up] += 1.0f * t;
                    pose[Roll] += 24 * t;
                    pose[Yaw] += 34 * t;
                    pose[Jaw] -= 14 * t;
                    break;
                case 6:
                    // A yawn from the bottom of its neck.
                    float wide = MathF.Sin(MathF.Min(1, MathF.Max(0, u - 0.12f) * 1.25f) * MathF.PI);
                    pose[Pitch] += 40 * wide * t;
                    pose[Up] += 1.7f * wide * t;
                    pose[Ahead] -= 0.8f * wide * t;
                    pose[Jaw] += 44 * wide * t;
                    pose[Roll] += 10 * MathF.Sin(u * 9) * wide * t;
                    break;
                case 7:
                    // Shakes a drop off its nose.
                    pose[Roll] += 20 * MathF.Sin(Clock * 21) * t * (1 - u);
                    pose[Yaw] += 10 * MathF.Sin(Clock * 21 + 1) * t * (1 - u);
                    pose[Up] += 0.4f * t;
                    break;
                default:
                    // Looks after something over there, long gone.
                    pose[Yaw] -= 52 * t;
                    pose[Side] -= 0.6f * t;
                    pose[Up] += 0.3f * t;
                    pose[Pitch] += 6 * t;
                    break;
            }
        }

        void Tail(float seconds, float turned)
        {
            var pose = _shown;
            // The tail comes round after the body, its tip after its root.
            _tailLag -= turned * 0.7f;
            _tailLag *= MathF.Exp(-seconds * 3.2f);
            _tailLag = Clamp(_tailLag, 46);
            _wagged += (_tailLag - _wagged) * (1 - MathF.Exp(-seconds * 6));
            bool dead = Doing == Whole.Fall, quiet = Doing == Whole.Asleep || Doing == Whole.Stun;
            float sway = dead ? 0 : quiet ? 0.2f : _body.Busy ? 0.35f : 1;
            pose[HydraJoint.TailRoot] += MathF.Sin(Clock * 0.97f) * 7 * sway + _tailLag;
            pose[HydraJoint.TailOn] += MathF.Sin(Clock * 0.97f - 1.0f) * 17 * sway + _wagged;
            pose[HydraJoint.TailCurl] += MathF.Sin(Clock * 0.97f - 2.0f) * 22 * sway;
        }

        // Fore left, hind right, fore right, hind left: as a lizard goes, two that are across from each other almost together.
        static readonly float[] GaitOf = { 0.06f, 0.56f, 0.5f, 0 };
        const float Stride = 2.7f, Swing = 0.36f;
        readonly bool[] _off = new bool[4];

        void Walk(float seconds, float walked, float turned, bool walking)
        {
            var pose = _shown;
            float way = walked + MathF.Abs(turned) * 0.03f;
            bool goes = walking || way > seconds * 0.35f;
            _stride += ((goes ? 1 : 0) - _stride) * (1 - MathF.Exp(-seconds * (goes ? 9 : 6)));
            _gait += way / Stride;
            float s = _stride * Clamp01(1 + pose[HydraJoint.Up] * 0.6f) * (pose[HydraJoint.Up] > 0.35f ? 0 : 1);
            if (s < 0.02f)
            {
                Array.Clear(_off, 0, 4);
                return;
            }
            float along = walked >= way * 0.4f ? 1 : 0.25f;
            for (int foot = 0; foot < 4; foot++)
            {
                float u = _gait + GaitOf[foot];
                u -= MathF.Floor(u);
                bool air = u < Swing;
                float ahead = air ? -0.5f + Eased(u / Swing, Ease.Both) : 0.5f - (u - Swing) / (1 - Swing), up = air ? MathF.Sin(u / Swing * MathF.PI) * 0.7f : 0;
                if (_off[foot] && !air) Stepped |= 1 << foot;
                _off[foot] = air;
                pose[HydraJoint.FootA0 + foot * 3] += ahead * Stride * (1 - Swing) * s * along;
                // Swung out round the side, not under it.
                pose[HydraJoint.FootS0 + foot * 3] += up * 0.4f * (foot % 2 == 0 ? 1 : -1) * s;
                pose[HydraJoint.FootU0 + foot * 3] += up * s;
            }
            // The whole of it goes in an S: the breast to one side, the haunches to the other, the tail after them.
            float turn = _gait * MathF.PI * 2;
            pose[HydraJoint.Bend] += MathF.Sin(turn + 1.9f) * 15 * s;
            pose[HydraJoint.Aside] += MathF.Sin(turn + 0.4f) * 0.16f * s;
            pose[HydraJoint.Roll] += MathF.Sin(turn + 0.6f) * 4 * s;
            pose[HydraJoint.Up] += (MathF.Sin(turn * 2 + 1) * 0.07f - 0.12f) * s;
            pose[HydraJoint.Pitch] += MathF.Sin(turn * 2) * 1.2f * s;
            pose[HydraJoint.TailRoot] += MathF.Sin(turn + 0.7f) * 19 * s;
            pose[HydraJoint.TailOn] += (MathF.Sin(turn - 0.7f) * 34 - 18) * s;
            pose[HydraJoint.TailCurl] += (MathF.Sin(turn - 1.9f) * 34 - 20) * s;
            for (int i = 0; i < 3; i++)
            {
                float calm = _calm[i] * s, side = 1 - i;
                var head = _poses[i];
                // The heads are carried against the swing of the body, each a little later than the last.
                head[Side] -= MathF.Sin(turn + 0.2f - 0.7f * i) * (i == Sly ? 0.5f : 0.34f) * calm;
                head[Up] += MathF.Sin(turn * 2 + 1.1f - 0.9f * i) * (i == Drowsy ? 0.32f : 0.2f) * calm;
                head[Pitch] += MathF.Sin(turn * 2 + 0.3f - 0.9f * i) * (i == Drowsy ? 5 : 2.5f) * calm;
                head[Ahead] += (i == Fierce ? 0.6f : i == Sly ? 0.3f : 0) * calm;
            }
        }
    }
}
