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

        readonly float[] _calm = { 1, 1, 1 }, _hush = { 1, 1, 1 }, _heeding = new float[3];
        // How far each head and the tail are behind the body in its turning. They come after it, past it, and back.
        readonly Spring[] _lag = new Spring[3];
        Spring _tailLag, _lean;
        // What a head is about of itself: what, since when, for how long, and when it will be next.
        readonly int[] _habit = { -1, -1, -1 }, _habits = new int[3];
        readonly float[] _since = new float[3], _lasts = { 1, 1, 1 }, _next = { 1.2f, 2.4f, 3.6f };
        float _gait, _stride, _wagged, _after;
        // How far the fierce one's teeth are shown to the sly one, which leans out of it and looks down its nose.
        float _snubs;

        // A sleeper's breath, 0 to 1: in slowly, held, and out with a sigh, once in under three seconds.
        static float Slumber(float at)
        {
            float t = at / 2.8f;
            t -= MathF.Floor(t);
            return t < 0.42f ? Eased(t / 0.42f, Ease.Both) : t < 0.5f ? 1 : 1 - Eased((t - 0.5f) / 0.5f, Ease.Both);
        }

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
                bool other = false;
                for (int n = 0; n < 3; n++) other |= n != i && _habit[n] >= 0;
                _hush[i] += ((other ? 0.4f : 1) - _hush[i]) * (1 - MathF.Exp(-seconds * 4));
                float quiet = _hush[i];
                float breath = Clock * Breathes[i] + i * 1.9f, sway = Clock * Sways[i] + i * 2.6f;
                if (asleep)
                {
                    // One breath for all of it, as deep as the lake; the necks lift on it one after another, the drowsy one last.
                    float drawn = Slumber(Clock - 0.25f - 0.22f * i);
                    pose[Up] += (0.05f + 0.75f * drawn) * (i == Drowsy ? 1.3f : 1);
                    pose[Pitch] += 9 * drawn;
                    pose[Ahead] -= 0.25f * drawn;
                    // Now and again the drowsy one lets its mouth fall open, and the fierce one bites at something in its sleep.
                    float at = Clock % 9.5f - (i == Drowsy ? 2.6f : 6.4f);
                    if (i != Sly && at > 0 && at < 1.3f) pose[Jaw] += i == Drowsy ? 13 * MathF.Sin(at / 1.3f * MathF.PI) : 11 * MathF.Max(0, MathF.Sin(at * 15)) * (1 - at / 1.3f);
                    if (i == Fierce && at > 0 && at < 1.3f) pose[Yaw] += 7 * MathF.Sin(at * 11) * (1 - at / 1.3f);
                }
                if (down)
                {
                    pose[Up] += MathF.Sin(Clock * (0.9f + 0.17f * i) + i * 2) * 0.05f;
                    pose[Jaw] += MathF.Max(0, MathF.Sin(Clock * (0.9f + 0.17f * i) + i * 2 + 1)) * 5;
                }
                if (asleep)
                {
                    // One eye open: now and again the sly one's head turns a little in its sleep.
                    if (i == Sly) pose[Yaw] += 22 * MathF.Max(0, MathF.Sin(Clock * 0.43f)) * MathF.Sin(Clock * 0.9f);
                }
                else if (!dead && !down)
                {
                    // Even with something to do it breathes.
                    float part = 0.35f + 0.65f * calm;
                    pose[Up] += MathF.Sin(breath) * (i == Drowsy ? 0.24f : 0.15f) * part * (pose[Pin] > 0.5f ? 0 : 1);
                    pose[Ahead] += MathF.Sin(breath * 0.5f + 1) * 0.12f * calm;
                    pose[Jaw] += MathF.Sin(breath - 0.6f) * (i == Fierce ? 5 : 2.5f) * calm;
                }
                // It sees where it is to look before the body has come round to it, the drowsy one after.
                // The one on the inside goes first, the middle one after it, the one that has furthest to go last of all.
                float inner = Clamp(look * side / 30, 1);
                _heeding[i] += (look - _heeding[i]) * (1 - MathF.Exp(-seconds * Heeds[i] * (inner > 0 ? 1 + 0.8f * inner : 1 + 0.6f * inner)));
                _lag[i].At -= turned * (i == Drowsy ? 0.8f : 0.5f);
                for (float left = MathF.Min(0.1f, seconds); left > 1e-5f; left -= 1 / 90f) _lag[i].Go(0, i == Fierce ? 62 : i == Sly ? 40 : 21, i == Fierce ? 9 : i == Sly ? 8.6f : 5, MathF.Min(left, 1 / 90f));
                float to = Clamp(_heeding[i], 80) * (i == Drowsy ? 0.55f : 0.75f) + Clamp(_lag[i].At, 38);
                pose[Yaw] += to * calm;
                // Round its own root in a wide arc, never folded over the breast; the outer one keeps out in front of the others.
                float ox = pose[Ahead] - 1.75f, oy = pose[Side] - side * 0.72f, by = Clamp(to, 95) * (to * side < 0 ? 0.42f : i == Sly ? 0.55f : 0.6f) * Rad;
                float much = MathF.Abs(MathF.Sin(by)), wide = 1 + (i == Sly ? 0.35f : to * side < 0 ? 0.3f : 0.1f) * much, c = MathF.Cos(by), n1 = MathF.Sin(by);
                pose[Ahead] += ((ox * c - oy * n1) * wide - ox) * calm;
                pose[Side] += ((ox * n1 + oy * c) * wide - oy) * calm;
                pose[Up] += (i == Sly ? 0.8f : to * side < 0 ? 0.7f : -0.2f) * much * calm;
                if (calm < 0.01f) continue;
                float moody = Moody(i, pose, calm, seconds);
                calm *= 1 - 0.7f * moody;
                float all = calm;
                calm *= quiet * (i == Sly ? 1 - 0.65f * _stride : 1);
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
                        pose[Side] += 0.9f * s * calm;
                        pose[Bow] -= 1.1f * late * calm;
                        pose[Yaw] -= 9.5f * s * calm;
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
                Restless(i, pose, all, seconds, walking);
            }
        }

        // How far each head is in what the pattern has them all in: aiming, looking at the sky, quarrelling.
        readonly float[] _moods = new float[9];

        // What a head without a blow of its own does in the middle of a pattern. Says how much of it is in that.
        float Moody(int head, float[] pose, float calm, float seconds)
        {
            float side = 1 - head, all = 0;
            for (int n = 0; n < 3; n++)
            {
                bool on = (int)_mood == n + 1 && Clock < _moodTill;
                // The sky: the middle one first, the drowsy one last. A quarrel: the fierce one first. Aiming: nearly as one.
                float soon = n == 0 ? 7 - head : n == 1 ? (head == Sly ? 7 : head == Fierce ? 4 : 2.6f) : head == Fierce ? 9 : head == Sly ? 5 : 3;
                ref float at = ref _moods[head * 3 + n];
                at += ((on ? 1 : 0) - at) * (1 - MathF.Exp(-seconds * (on ? soon : 3)));
                float m = at * calm;
                if (m < 0.004f) continue;
                all = MathF.Max(all, m);
                switch (n)
                {
                    case 0:
                        // Drawn into itself, its chin down, its eyes on you: loaded.
                        pose[Ahead] -= 1.3f * m;
                        pose[Up] += (head == Sly ? -0.5f : 0.7f) * m;
                        pose[Side] += side * 0.5f * m;
                        pose[Pitch] -= (17 + 1.5f * MathF.Sin(Clock * 27 + head)) * m;
                        pose[Yaw] -= side * 12 * m;
                        pose[Jaw] -= 5 * m;
                        break;
                    case 1:
                        pose[Pitch] += (head == Sly ? 46 : 36) * m;
                        pose[Up] += (head == Sly ? 0.7f : 1.1f) * m;
                        pose[Ahead] -= 0.9f * m;
                        pose[Jaw] += (8 + 5 * MathF.Sin(Clock * 1.7f + head * 2)) * m;
                        pose[Yaw] += 9 * MathF.Sin(Clock * 0.9f + head * 2.1f) * m;
                        break;
                    default:
                        // At whichever of the others is about something; if none is, at the one it cannot stand.
                        int foe = head == Sly ? Fierce : Sly;
                        for (int i = 0; i < 3; i++) if (i != head && !_gone[i] && _heads[i].Busy) foe = i;
                        if (_gone[foe]) break;
                        float to = foe < head ? 1 : -1;
                        pose[Yaw] += to * (head == Drowsy ? 52 : 64) * m;
                        pose[Side] += (head == Sly ? -0.5f : 0.35f) * to * m;
                        pose[Up] += (head == Fierce ? 0.9f : head == Sly ? 0.6f : 0.4f) * m;
                        pose[Pitch] += (head == Fierce ? 10 : head == Sly ? -18 : 2) * m;
                        pose[Jaw] += (head == Fierce ? 24 + 5 * MathF.Sin(Clock * 31) : head == Drowsy ? 14 : 2) * m;
                        pose[Roll] += (head == Fierce ? 10 : 0) * m;
                        break;
                }
            }
            return all;
        }

        // How far a lying neck is in the wave that goes through them, the middle one first, then the left, then the right;
        // and how low all that lying has brought the trunk.
        readonly float[] _waves = new float[3];
        float _pressed;

        void Lying(float seconds)
        {
            int lie = 0;
            for (int i = 0; i < 3; i++)
            {
                bool lies = !_gone[i] && Doing == Whole.None && Clock < _liesTill[i] && _poses[i][Pin] > 0.5f;
                float wave = 0;
                if (lies)
                {
                    lie++;
                    int nth = i == Sly ? 0 : i == Fierce ? 1 : 2;
                    float u = Clock / 1.5f - nth * 0.24f;
                    u -= MathF.Floor(u);
                    wave = u < 0.5f ? MathF.Sin(u * 2 * MathF.PI) : 0;
                    // Each reaches a little further as it comes by, and shivers with the strain.
                    var head = _poses[i];
                    float way = head[Yaw] * Rad;
                    head[Ahead] += MathF.Cos(way) * (0.3f * wave - 0.1f);
                    head[Side] += MathF.Sin(way) * (0.3f * wave - 0.1f);
                    head[Up] += 0.3f * wave * wave;
                    head[Jaw] += 14 * wave;
                    head[Bow] += (1.1f * MathF.Sin(Clock * 1.9f + i * 2.2f) + 0.12f * MathF.Sin(Clock * 29 + i)) * (i == Sly ? 0.7f : 1);
                    head[Roll] += 5 * MathF.Sin(Clock * 1.9f + i * 2.2f - 0.6f);
                }
                _waves[i] += (wave - _waves[i]) * (1 - MathF.Exp(-seconds * 12));
            }
            _pressed += ((lie > 0 ? 1 : 0) - _pressed) * (1 - MathF.Exp(-seconds * (lie > 0 ? 0.7f : 3)));
            if (_pressed < 0.004f) return;
            var pose = _shown;
            pose[HydraJoint.Up] -= 0.6f * _pressed;
            pose[HydraJoint.Breath] += (1.5f + 1.5f * MathF.Sin(Clock * 2.6f)) * _pressed;
        }

        // Where the middle of each neck has come to, dragged after its head, and how far each head without anything to do is
        // swung the other way by what the others do.
        readonly Spring[] _trail = new Spring[9], _even = new Spring[9];
        readonly bool[] _trails = new bool[3];

        // A neck is not a stick: its head goes first and stops first, the middle of it comes after and swings on.
        void Trails(float seconds)
        {
            Span<float> at = stackalloc float[3], by = stackalloc float[3];
            for (int i = 0; i < 3; i++)
            {
                float hard = i == Drowsy ? 95 : i == Fierce ? 170 : 135, slow = i == Drowsy ? 11 : i == Fierce ? 15 : 14, up = _shown[HydraJoint.HeadUp, i];
                (at[0], at[1], at[2]) = (_shown[HydraJoint.HeadAhead, i], _shown[HydraJoint.HeadSide, i], up);
                for (int n = 0; n < 3; n++)
                {
                    ref var one = ref _trail[i * 3 + n];
                    if (!_trails[i]) (one.At, one.Speed) = (at[n], 0);
                    for (float left = MathF.Min(0.1f, seconds); left > 1e-5f; left -= 1 / 90f) one.Go(at[n], hard, slow, MathF.Min(left, 1 / 90f));
                    // No further behind than its neck will bend.
                    one.At = at[n] + Clamp(one.At - at[n], 2.2f);
                    by[n] = one.At - at[n];
                }
                _trails[i] = true;
                _shown.Trail(i, new Bone3(by[0] * 0.75f, by[1] * 0.85f, MathF.Max(by[2] * 0.75f, -0.35f * MathF.Max(0, up)) + 0.9f * _waves[i]));
            }
        }

        // One goes out to one side, and those with nothing to do go a little to the other: three necks on one trunk.
        void Balance(float seconds)
        {
            for (int i = _shoves.Count - 1; i >= 0; i--)
            {
                var shove = _shoves[i];
                if (shove.At > Clock) continue;
                _even[shove.Head * 3].Speed += shove.Ahead;
                _even[shove.Head * 3 + 1].Speed += shove.Side;
                _even[shove.Head * 3 + 2].Speed += shove.Up;
                _shoves.RemoveAt(i);
            }
            Lying(seconds);
            for (int i = 0; i < 3; i++)
            {
                float x = 0, y = 0, z = 0, calm = Doing == Whole.None && !_look.Sunk ? _calm[i] : 0;
                for (int n = 0; n < 3; n++)
                {
                    if (n == i || _gone[n] || _look.Grown(n) < 0.9f || !_heads[n].Busy) continue;
                    x += _heads[n].Now[Ahead] - Rests[n][Ahead];
                    y += _heads[n].Now[Side] - Rests[n][Side];
                    z += _heads[n].Now[Up] - Rests[n][Up];
                }
                float hard = i == Drowsy ? 34 : i == Fierce ? 110 : 75, slow = i == Drowsy ? 5.5f : i == Fierce ? 10 : 11;
                for (float left = MathF.Min(0.1f, seconds); left > 1e-5f; left -= 1 / 90f)
                {
                    float s = MathF.Min(left, 1 / 90f);
                    _even[i * 3].Go(Clamp(x * -0.16f, 1.1f), hard, slow, s);
                    _even[i * 3 + 1].Go(Clamp(y * -0.15f, 1.2f), hard, slow, s);
                    _even[i * 3 + 2].Go(Clamp(z * -0.12f, 0.8f), hard, slow, s);
                }
                var head = _poses[i];
                head[Ahead] += _even[i * 3].At * calm;
                head[Side] += _even[i * 3 + 1].At * calm;
                head[Up] += _even[i * 3 + 2].At * calm;
                head[Yaw] += Clamp(_even[i * 3 + 1].At * -9, 14) * calm;
                head[Pitch] += Clamp(_even[i * 3].At * 7, 8) * calm;
            }
        }

        // What a head does of itself now and then. They take turns at it: while one is, the others keep quiet.
        void Restless(int head, float[] pose, float calm, float seconds, bool walking)
        {
            float side = 1 - head;
            if (_habit[head] < 0)
            {
                _next[head] -= seconds * (walking ? 0.5f : 1);
                if (_next[head] > 0 || calm < 0.9f) return;
                for (int i = 0; i < 3; i++) if (_habit[i] >= 0 || Clock - _since[i] < _lasts[i] + 0.35f) return;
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
            _tailLag.At = Clamp(_tailLag.At - turned * 0.7f, 46);
            float per = seconds > 1e-5f ? Clamp(turned / seconds, 160) : 0;
            for (float left = MathF.Min(0.1f, seconds); left > 1e-5f; left -= 1 / 90f)
            {
                float s = MathF.Min(left, 1 / 90f);
                _tailLag.Go(0, 15, 4.3f, s);
                _lean.Go(per, 40, 9, s);
            }
            // What the trunk is thrown to one side by, the tail is thrown to the other to hold it, a moment after.
            _after += (Clamp(_pull[4].At * -1.5f - _pull[3].At, 26) - _after) * (1 - MathF.Exp(-seconds * 7));
            _wagged += (_tailLag.At + _after - _wagged) * (1 - MathF.Exp(-seconds * 6));
            if (Doing == Whole.None && !_look.Sunk)
            {
                // Its breast goes into the turn before its haunches do.
                pose[HydraJoint.Bend] += _lean.At * 0.13f;
                pose[HydraJoint.Roll] -= _lean.At * 0.045f;
            }
            bool dead = Doing == Whole.Fall, quiet = Doing == Whole.Asleep || Doing == Whole.Stun;
            float sway = dead ? 0 : quiet ? 0.2f : _body.Busy ? 0.35f : 1;
            pose[HydraJoint.TailRoot] += MathF.Sin(Clock * 0.97f) * 7 * sway + _tailLag.At + _after;
            pose[HydraJoint.TailOn] += MathF.Sin(Clock * 0.97f - 1.0f) * 17 * sway + _wagged * 1.2f;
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
            // Twice a stride it gathers itself and pushes off: down and back, then up and forward.
            float push = MathF.Sin(turn * 2 + 1);
            pose[HydraJoint.Up] += (push * 0.13f - 0.12f) * s;
            pose[HydraJoint.Ahead] += MathF.Sin(turn * 2 + 0.2f) * 0.13f * s;
            pose[HydraJoint.Pitch] += MathF.Sin(turn * 2) * 2.3f * s;
            pose[HydraJoint.TailRoot] += MathF.Sin(turn + 0.7f) * 19 * s;
            pose[HydraJoint.TailOn] += (MathF.Sin(turn - 0.9f) * 34 - 18) * s;
            pose[HydraJoint.TailCurl] += (MathF.Sin(turn - 2.5f) * 40 - 20) * s;
            for (int i = 0; i < 3; i++)
            {
                float calm = _calm[i] * s, side = 1 - i;
                var head = _poses[i];
                if (i == Sly)
                {
                    // The middle one hangs where it was in the air, on you, whatever the body does under it.
                    head[Side] -= MathF.Sin(turn + 0.4f) * 0.16f * calm;
                    head[Ahead] += (0.3f - MathF.Sin(turn * 2 + 0.2f) * 0.13f) * calm;
                    head[Up] -= (push * 0.13f - 0.12f) * calm;
                    continue;
                }
                // The other two are thrown about by it, the drowsy one the more and the later.
                float later = i == Drowsy ? 1.5f : 0.7f;
                head[Side] -= MathF.Sin(turn + 0.4f - later) * (i == Drowsy ? 0.62f : 0.42f) * calm;
                head[Up] += MathF.Sin(turn * 2 + 1 - later) * (i == Drowsy ? 0.42f : 0.26f) * calm;
                head[Pitch] += MathF.Sin(turn * 2 - later) * (i == Drowsy ? 7 : 4) * calm;
                head[Ahead] += (i == Fierce ? 0.6f : 0) * calm;
            }
        }
    }
}
