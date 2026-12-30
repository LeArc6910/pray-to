using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The black hydra's blows (HydraMotion.Tell): each beat of boss_beats.csv is told by the body first, comes down on its mark
    // at the time the rules have it land, and is let go of. A biting head is on its spot at that time and stays there for as
    // long as a sword reaches it (World.BlackHydra.cs, Dart).
    sealed partial class HydraMotion
    {
        int _blows;
        string _beat;
        int _run, _nth;
        float _landsAt = -99;
        readonly List<Key> _toldBody = new List<Key>();
        readonly List<Key>[] _told = { new List<Key>(), new List<Key>(), new List<Key>() };
        // Of a dive: when its heads come up out of the holes, when the body does, and which of them bites next out there.
        readonly float[] _holes = { -99, -99, -99 }, _snaps = { -99, -99, -99 };
        float _rises = -99, _rose = -99;

        // A stance at a time from now on; laid: it stays where it is on the ground though the body turns.
        void K(int head, float at, float[] set, Ease ease = Ease.Both, bool after = false, bool laid = true, bool spot = false) =>
            _told[head].Add(new Key { At = at, Set = set, Ease = ease, Blow = _blows, After = after, Laid = laid, Spot = spot, Heading = _heading, X = _goneX, Y = _goneY });
        void K(float at, float[] set, Ease ease = Ease.Both, bool after = false) => _toldBody.Add(new Key { At = at, Set = set, Ease = ease, Blow = _blows, After = after });
        // And back to how it rests, the drowsy one last.
        void Back(int head, float at) => K(head, at + 0.12f * head, Rests[head], Ease.Both, true, false);

        // The nth head there still is.
        int Standing(int nth)
        {
            int n = 0;
            for (int i = 0; i < 3; i++) if (!_gone[i]) n++;
            if (n == 0) return -1;
            nth %= n;
            for (int i = 0; i < 3; i++) if (!_gone[i] && nth-- == 0) return i;
            return -1;
        }

        // So much of the way from now to when it lands: what is only getting ready starts as soon as it is told.
        float Soon(float land, float share) => Clock + (land - Clock) * share;

        // How it carries itself through all of a pattern, whatever each head is about: aiming, watching the sky, quarrelling.
        enum Mood { None, Aim, Sky, Quarrel }
        Mood _mood;
        float _moodTill = -99;

        static Mood MoodOf(string beat)
        {
            switch (beat)
            {
                case "jet_l": case "jet_r": case "jet_mid": case "splash": return Mood.Aim;
                case "drop": case "channel": case "fill": case "fill2": case "flood": case "geyser": return Mood.Sky;
                case "fierce_q": case "sly_q": case "drowsy_q": case "yank": case "spit": return Mood.Quarrel;
                default: return Mood.None;
            }
        }

        // What is thrown by a blow when it lands, a head aside and up: the ones beside it are shoved.
        readonly List<(float At, int Head, float Ahead, float Side, float Up)> _shoves = new List<(float, int, float, float, float)>();
        void Shove(float at, int head, float ahead, float side, float up) => _shoves.Add((at, head, ahead, side, up));

        // What it lets go of kicks its trunk back the other way.
        readonly List<(float At, float Ahead, float Side)> _kicks = new List<(float, float, float)>();
        void Shoot(float at, float back, float way) => _kicks.Add((at, back * MathF.Cos(way * Rad), back * MathF.Sin(way * Rad)));

        static float Around(float degrees) => degrees - 360 * MathF.Round(degrees / 360);

        // The head whose third of the ground round it that way is in: ahead the sly one's, left the fierce one's, right the drowsy one's.
        static int Third(float way) => MathF.Abs(Around(way)) < 60 ? Sly : Around(way) > 0 ? Fierce : Drowsy;

        // A beat's mark has been shown: which (its id in boss_beats.csv), the how manieth of its run, in how many seconds it
        // lands, and where from the middle of its body (tiles ahead, to its left, up). Of a beat with several marks at once it
        // may be told of each: every one goes to a head of its own.
        public void Tell(string beat, int run, float lands, Bone3 at)
        {
            if (Doing != Whole.None) return;
            float land = Clock + MathF.Max(0.05f, lands), far = MathF.Sqrt(at.X * at.X + at.Y * at.Y);
            bool aimed = far > 1.5f;
            float way = aimed ? MathF.Atan2(at.Y, at.X) / Rad : 0;
            if (beat == _beat && run == _run && MathF.Abs(land - _landsAt) < 0.05f) _nth++;
            else
            {
                _nth = 0;
                _blows++;
            }
            (_beat, _run, _landsAt) = (beat, run, land);
            var mood = MoodOf(beat);
            _moodTill = mood == _mood ? MathF.Max(_moodTill, land + 0.7f) : land + 0.7f;
            _mood = mood;
            _toldBody.Clear();
            foreach (var told in _told) told.Clear();
            bool diving = _under >= 0;
            // As long as it is told of anything it stays down.
            if (diving) _under = Clock;
            switch (beat)
            {
                case "fierce": case "fierce2": case "fierce_q": Bites(Fierce, land, way, far, at.Z, run, beat == "fierce_q"); break;
                case "sly": case "sly_q": Bites(Sly, land, way, far, at.Z, run, false); break;
                case "drowsy": case "drowsy_q": Bites(Drowsy, land, way, far, at.Z, run, false, beat == "drowsy_q"); break;
                case "necks": Lashes(land, aimed, way); break;
                case "snap": if (_nth == 0) Snaps(land, way); break;
                case "jet_l": Spits(Fierce, land, aimed ? way : 52 - 21 * run, 8, run); break;
                case "jet_r": Spits(Drowsy, land, aimed ? way : 21 * run - 52, 8, run); break;
                case "jet_mid": Spits(Sly, land, way, aimed ? far : 6, run); break;
                case "splash": case "spit": if (_nth == 0) Spews(land, way, aimed ? far : 7, beat == "spit"); break;
                case "drop": if (_nth == 0) Calls(land); break;
                case "channel": Pours(land, aimed, way, MathF.Max(4.5f, far)); break;
                case "fill": case "fill2": if (_nth == 0) Stamps(land, beat == "fill2"); break;
                case "flood": if (_nth == 0) Floods(land); break;
                case "geyser": if (_nth == 0) Slaps(land); break;
                case "left": case "left2": if (_nth == 0) Sweeps(Fierce, land, aimed ? way : 68, beat == "left2"); break;
                case "right": if (_nth == 0) Sweeps(Drowsy, land, aimed ? way : -68); break;
                case "rim": if (_nth == 0) Rims(land); break;
                case "coil": if (_nth == 0) Coils(land); break;
                case "hole": Dives(land); return;
                case "chase": Chases(land, run); return;
                case "body": if (_nth == 0) { if (diving) Rises(land); else Slams(land, 1); } break;
                case "rope": case "rope2": if (_nth == 0) Ropes(land, way); break;
                case "untwist": case "untwist2": if (_nth == 0) Untwists(land); break;
                case "whip": if (_nth == 0) Whips(land); break;
                case "yank": Yanks(land, aimed ? way : 120 * _nth); break;
                // 검은 물기둥: it goes down, and what comes up out of the lake is told to each head as it does (Grows).
                case "stem": if (_nth == 0) Sinks(); return;
                case "twin": case "four": case "eight": case "split": case "pour": break;
                case "fall": if (_nth == 0) Rises(land, true); break;
                // 어미의 해일
                case "neck": LiesDown(Standing(_nth), land, way); break;
                case "drag": Drags(Standing(_nth), land, way); break;
                case "fork": if (_nth % 2 == 0) LiesDown(Standing(_nth / 2), land, way); break;
                case "alone": if (_nth == 0) Alone(land, way); break;
                case "whirl": case "whirl2": case "whirl3": if (_nth == 0) Whirls(land, run); break;
                case "last": if (_nth == 0) Ends(land); break;
                case "drip": case "drip2": case "drip3": case "drip4": if (_nth == 0) Drips(land, run); break;
                case "wave": if (_nth == 0) Slams(land, 0.7f); break;
                default: if (_nth == 0) Slams(land, 0.6f); break;
            }
            if (_look.Sunk && beat != "body" && beat != "fall") return;
            _body.Weave(Clock, _blows, _toldBody);
            for (int i = 0; i < 3; i++) if (!_gone[i]) _heads[i].Weave(Clock, _blows, _told[i], beat == "yank");
        }

        // ---- Bites ----

        void Bites(int head, float land, float way, float far, float high, int run, bool quick, bool lets = false)
        {
            if (_gone[head]) return;
            // The spot is between its eyes and its nose, not under its neck.
            float side = 1 - head, to = MathF.Max(3, MathF.Min(9.4f, far - 0.7f)), low = 0.95f + MathF.Max(0, high);
            var there = P(way, to, low, -16, 7, pin: 1);
            var wide = P(way, to, low, -16, 52, pin: 1);
            float[] back, held;
            float cocked = land - 0.32f, goes = land - 0.2f;
            switch (head)
            {
                case Fierce:
                    // Straight back over its shoulders with its jaws open already, trembling to be let go.
                    back = P(way * 0.7f + 12, 2.5f, 6.8f, -16, 26, turn: way * 0.3f - 12);
                    held = P(way * 0.7f + 14, 1.9f, 7.2f, -22, 40, turn: way * 0.3f - 14);
                    break;
                case Sly:
                    // Down and to one side first, as if it were looking elsewhere; it comes round from there.
                    float aside = way >= 0 ? -1 : 1;
                    back = P(way + aside * 44, 3.8f, 4.4f, -4, 3, roll: aside * 12, turn: aside * -20);
                    held = P(way + aside * 52, 3.3f, 3.6f, -6, 12, roll: aside * 22, turn: aside * -46);
                    break;
                default:
                    // Up, up, as for a yawn, and then all its weight lets go.
                    back = P(way * 0.8f - 6, 3.4f, 8.2f, 26, 34, turn: way * 0.2f + 6);
                    held = P(way * 0.8f - 6, 3.0f, 8.9f, 34, 54, turn: way * 0.2f + 6);
                    break;
            }
            // Half way back as soon as it knows, all the way and still there for a moment, and then it goes.
            if (!_beat.EndsWith("_q", StringComparison.Ordinal)) K(head, Soon(land, 0.36f), Mix(Rests[head], back, 0.55f));
            if (_beat.EndsWith("_q", StringComparison.Ordinal) && run == 0 && !(head == Fierce && _gone[Sly]))
            {
                // Who began it: the fierce one bares its teeth at the middle one, which looks round late and down its nose; and
                // at last the drowsy one shoulders in between.
                var first = Rests[head];
                if (head == Fierce)
                {
                    K(head, Soon(land, 0.24f), With(first, (Ahead, first[Ahead] - 0.7f), (Side, first[Side] - 0.5f), (Up, first[Up] + 1.5f), (Yaw, -92), (Pitch, 16), (Jaw, 44), (Roll, 14)), Ease.Out);
                    Shove(Soon(land, 0.2f), Sly, -1, -6, 5);
                }
                else if (head == Sly) K(head, Soon(land, 0.3f), With(first, (Side, first[Side] - 0.9f), (Up, first[Up] + 0.9f), (Yaw, 84), (Pitch, -26), (Jaw, 22), (Roll, -10)));
                else
                {
                    K(head, Soon(land, 0.4f), With(first, (Ahead, first[Ahead] - 0.2f), (Side, first[Side] + 1.7f), (Up, first[Up] + 1.7f), (Yaw, 78), (Pitch, 6), (Jaw, 40), (Roll, -16)), Ease.In);
                    Shove(Soon(land, 0.36f), Sly, -2, 13, 4);
                    Shove(Soon(land, 0.44f), Fierce, -1, 7, 2);
                }
            }
            K(head, quick ? land - 0.4f : cocked - 0.1f, back);
            K(head, goes - 0.07f, held);
            K(head, goes, With(held, (Ahead, held[Ahead] - 0.12f * MathF.Cos(way * Rad)), (Side, held[Side] - 0.12f * MathF.Sin(way * Rad)), (Up, held[Up] + 0.1f)));
            K(head, land - 0.05f, With(Mix(held, wide, 0.68f), (Jaw, 54)), Ease.In, spot: false);
            K(head, land, there, Ease.Line, spot: true);
            K(head, land + 0.12f, With(there, (Jaw, 3), (Up, low - 0.12f)), spot: true);
            // It has hold of the ground, or of nothing, and that is when a sword reaches it: what comes next waits for it.
            if (head == Fierce)
            {
                K(head, land + 0.24f, With(there, (Roll, 24), (Yaw, way + 9), (Jaw, 12)), after: quick, spot: true);
                K(head, land + 0.37f, With(there, (Roll, -24), (Yaw, way - 9), (Jaw, 5)), after: quick, spot: true);
                K(head, land + 0.5f, With(there, (Roll, 14), (Yaw, way + 5), (Jaw, 14)), after: quick, spot: true);
            }
            else if (head == Sly) K(head, land + 0.45f, With(there, (Yaw, way - 16), (Jaw, 9), (Roll, -12)), spot: true);
            // Quarrelling it lets go of that at once: the others are already pulling (Yanks lands half a second after).
            else K(head, land + 0.45f, With(there, (Jaw, 20), (Roll, 12), (Pitch, -8)), Ease.Out, after: lets, spot: true);
            K(head, land + 0.64f, With(there, (Jaw, 16), (Up, low + 0.1f)), after: true, spot: true);
            // Drawn back low along the ground first, then up: the neck comes home in an S.
            K(head, land + 0.86f, P(way * 0.8f, MathF.Max(3.6f, to * 0.62f), 2.5f + 0.4f * head, 4, 9, roll: side * 8, turn: way * 0.2f), after: true, laid: false);
            Back(head, land + 1.3f);
            for (int i = 0; i < 3; i++)
                if (i != head)
                {
                    // Pulled about by it when it goes, thrown back when it stops.
                    float close = (MathF.Abs(i - head) == 1 ? 1 : 0.6f) * (_mood == Mood.Quarrel ? 1.9f : 1);
                    Shove(land - 0.06f, i, -3.5f * close, MathF.Sign(i - head) * -4.5f * close, 3 * close);
                    Shove(land + 0.12f + 0.05f * i, i, 3 * close, 0, -5 * close);
                }

            float s = MathF.Sin(way * Rad), c = MathF.Cos(way * Rad), reach = MathF.Max(0, to - 5) / 4.4f;
            K(cocked, B((HydraJoint.Ahead, -0.3f * c), (HydraJoint.Aside, -0.2f * s), (HydraJoint.Up, -0.2f), (HydraJoint.Pitch, 3 * c), (HydraJoint.Breath, 1.5f), (HydraJoint.TailRoot, -14 * s)));
            // The head is there first, and the trunk comes after it.
            K(land + 0.07f, B((HydraJoint.Ahead, (0.3f + 0.55f * reach) * c), (HydraJoint.Aside, (0.2f + 0.4f * reach) * s), (HydraJoint.Up, -0.3f), (HydraJoint.Pitch, -5 * c), (HydraJoint.Roll, -4 * s), (HydraJoint.Bend, 14 * s), (HydraJoint.TailLift, 12), (HydraJoint.TailRoot, 16 * s)), Ease.In);
            K(land + 0.6f, B((HydraJoint.Ahead, (0.2f + 0.4f * reach) * c), (HydraJoint.Aside, (0.15f + 0.3f * reach) * s), (HydraJoint.Up, -0.25f), (HydraJoint.Pitch, -3 * c), (HydraJoint.Bend, 10 * s)), after: true);
            K(land + 0.95f, B((HydraJoint.Ahead, -0.18f * c), (HydraJoint.Up, 0.08f), (HydraJoint.Pitch, 2 * c), (HydraJoint.Bend, -4 * s)), after: true);
            K(land + 1.35f, BodyRest, after: true);
            _shocks.Add((land, head == Drowsy ? 2.4f : 1.4f));
        }

        // A neck laid along the ground like a whip: up it goes, all of it, and down along the line. One head to each line.
        void Lashes(float land, bool aimed, float way)
        {
            int head = Standing(_nth);
            if (head < 0) return;
            float side = 1 - head;
            if (!aimed) way = side * 34;
            K(head, Soon(land, 0.35f), P(way * 0.7f, 4.2f, 6.6f + 0.5f * head, 6, 10, roll: side * 8));
            K(head, land - 0.34f, P(way, 3.6f, 8.6f + 0.3f * head, 20, 6, roll: side * 14));
            K(head, land - 0.18f, P(way, 2.4f, 9.2f + 0.3f * head, 34, 14, roll: side * -10));
            K(head, land, P(way, 8.6f, 1.0f, -4, 24, pin: 1), Ease.In);
            K(head, land + 0.1f, P(way, 8.4f, 1.7f, 4, 30, pin: 1), Ease.Out, after: true);
            K(head, land + 0.22f, P(way, 8.0f, 1.1f, -4, 14, pin: 1), Ease.In, after: true);
            Back(head, land + 0.75f);
            if (_nth > 0) return;
            K(land - 0.22f, B((HydraJoint.Up, 0.05f), (HydraJoint.Pitch, 9), (HydraJoint.Ahead, -0.35f), (HydraJoint.TailLift, -6)));
            K(land, B((HydraJoint.Up, -0.5f), (HydraJoint.Pitch, -7), (HydraJoint.Ahead, 0.4f), (HydraJoint.TailLift, 24)), Ease.In);
            K(land + 0.3f, B((HydraJoint.Up, 0.1f), (HydraJoint.Pitch, 2)), Ease.Out, true);
            K(land + 0.8f, BodyRest, after: true);
            _shocks.Add((land, 3));
        }

        // The three of them at once, from close together to wide apart, one jaw after another within a wink.
        void Snaps(float land, float way)
        {
            for (int i = 0; i < 3; i++)
            {
                float side = 1 - i, off = way + side * 52, when = land + (i == Fierce ? -0.05f : i == Sly ? 0 : 0.05f);
                K(i, Soon(land, 0.3f) + 0.07f * i, P(way + side * 34, 3.6f, i == Sly ? 6.8f : 5.0f, -8, 12, turn: side * -20));
                K(i, land - 0.36f, P(way + side * 22, 2.9f, i == Sly ? 7.4f : 5.6f, -14, 6, turn: side * -14));
                K(i, land - 0.19f, P(way + side * 16, 2.2f, i == Sly ? 7.8f : 5.8f, -20, 42, turn: side * -8));
                K(i, when - 0.05f, P(way + side * 42, 5.0f, 3.0f, -14, 56), Ease.In);
                K(i, when, P(off, i == Sly ? 7.4f : 6.8f, 1.7f, -10, 2), Ease.Line);
                K(i, when + 0.12f, P(off, i == Sly ? 7.3f : 6.7f, 1.75f, -8, 2), after: true);
                K(i, when + 0.34f, P(off - side * 8, i == Sly ? 6.4f : 5.8f, 2.6f, 2, 14, roll: side * 14), after: true);
                Back(i, land + 0.8f);
            }
            K(land - 0.2f, B((HydraJoint.Ahead, -0.6f), (HydraJoint.Up, -0.45f), (HydraJoint.Pitch, 3), (HydraJoint.Breath, 2)));
            K(land, B((HydraJoint.Ahead, 0.7f), (HydraJoint.Up, -0.2f), (HydraJoint.Pitch, -3), (HydraJoint.TailLift, 20)), Ease.In);
            K(land + 0.75f, BodyRest, after: true);
        }

        // ---- Water ----

        // One head spits a jet that way; run after run it only swings on, its throat never quite empty.
        void Spits(int head, float land, float way, float far, int run)
        {
            if (_gone[head]) return;
            // The three stand apart, each on its own side, and all of them look down their noses at the one place.
            float side = 1 - head, c = MathF.Cos(way * Rad), n = MathF.Sin(way * Rad), apart = side * 1.7f;
            float down = -MathF.Max(10, MathF.Min(38, MathF.Atan2(3.4f, MathF.Max(1.5f, far - 4)) / Rad));
            float reach = head == Sly ? 4.4f : 4.9f, up = head == Sly ? 6.4f : head == Fierce ? 3.7f : 4.5f;
            float[] Aims(float to, float high, float pitch, float jaw, float water, float roll = 0)
            {
                float x = c * to - n * apart, y = n * to + c * apart;
                return H(x, y, high, pitch, MathF.Atan2(n * far - y, c * far - x) / Rad, jaw, water, roll);
            }
            var spit = Aims(reach, up, down, 48, 1);
            float when = 0.06f * (head == Sly ? 0 : head == Fierce ? 1 : 2);
            if (run == 0)
            {
                // Drawn right down into itself, chin on its throat, its eyes on where it is to go; there it shakes.
                K(head, Soon(land, 0.3f) + when, Aims(3.3f, up + 0.6f, -12, 6, 0.3f));
                K(head, land - 0.4f + when * 0.5f, Aims(2.1f, up + 0.5f, -36, 3, 0.75f, side * 9));
                K(head, land - 0.1f, Aims(1.6f, up + 0.75f, -40, 7, 1, side * 12));
                K(land - 0.4f, B((HydraJoint.Up, -0.5f), (HydraJoint.Ahead, -0.25f), (HydraJoint.Pitch, 3), (HydraJoint.Breath, 3), (HydraJoint.TailOn, 60)));
                K(land - 0.08f, B((HydraJoint.Up, -0.62f), (HydraJoint.Ahead, -0.35f), (HydraJoint.Pitch, 4), (HydraJoint.Breath, 4), (HydraJoint.TailOn, 66)));
                K(land, B((HydraJoint.Up, -0.45f), (HydraJoint.Ahead, 0.2f), (HydraJoint.Pitch, 1), (HydraJoint.TailLift, 8)), Ease.In);
                // Braced against it with its hind legs.
                K(land + 0.16f, B((HydraJoint.Up, -0.55f), (HydraJoint.Ahead, -0.45f), (HydraJoint.Pitch, 5), (HydraJoint.TailLift, -4)), Ease.Out);
            }
            else K(head, land - 0.12f, Aims(reach - 0.9f, up + 0.4f, down - 6, 26, 0.85f));
            K(head, land - 0.02f, spit, Ease.In);
            // It kicks: the head is driven back on its neck, and leans into it again.
            K(head, land + 0.07f, Aims(reach - 0.75f, up + 0.35f, down + 7, 54, 1), Ease.Out);
            K(head, land + 0.18f, Aims(reach - 0.3f, up + 0.1f, down + 2, 42, 0.9f));
            K(head, land + 0.36f, Aims(reach - 0.5f, up + 0.2f, down + 6, 22, 0.25f), after: true);
            // Empty, it falls forward over where the push was, and is drawn up again.
            K(head, land + 0.58f, Aims(reach + 0.7f, up - 1.0f, down - 6, 12, 0), after: true);
            Back(head, land + 1.05f);
            Shoot(land, 2.6f, way);
            K(land + 0.38f, B((HydraJoint.Up, -0.4f), (HydraJoint.Ahead, -0.2f)), after: true);
            K(land + 0.62f, B((HydraJoint.Up, -0.25f), (HydraJoint.Ahead, 0.25f), (HydraJoint.Pitch, -3)), after: true);
            K(land + 1.1f, BodyRest, after: true);
        }

        // All of them at one spot. When they quarrel over it, each shoves to be the nearest.
        void Spews(float land, float way, float far, bool cross)
        {
            float x = MathF.Cos(way * Rad) * far, y = MathF.Sin(way * Rad) * far;
            for (int i = 0; i < 3; i++)
            {
                float side = 1 - i, up = i == Sly ? 8.0f : i == Fierce ? 3.7f : 4.4f, a = MathF.Cos(way * Rad) * (i == Sly ? 3.9f : 4.7f) - MathF.Sin(way * Rad) * side * 2.3f, s = MathF.Sin(way * Rad) * 4.4f + MathF.Cos(way * Rad) * side * 2.3f;
                float yaw = MathF.Atan2(y - s, x - a) / Rad, off = MathF.Max(1.5f, MathF.Sqrt((x - a) * (x - a) + (y - s) * (y - s))), down = -MathF.Min(50, MathF.Atan2(up - 0.5f, off) / Rad);
                float late = 0.05f * i;
                if (!cross) K(i, Soon(land, 0.22f) + late, H(a * 0.8f, s * 0.95f, up + 0.3f, -16, yaw, 8, 0.3f));
                K(i, land - 0.52f + late, H(a * 0.65f, s * 0.8f, up + (i == Sly ? 0.7f : 0.2f), -30, yaw, 2, 0.5f, roll: cross ? side * -20 : 0));
                if (cross) K(i, land - 0.34f + late, H(a * 0.6f, s * 0.8f - side * 1.1f, up + 1.0f, -14, yaw - side * 50, 30, 0.7f));
                K(i, land - 0.16f, H(a * 0.5f, s * 0.8f, up + (i == Sly ? 1.2f : 0.5f), -36, yaw, 8, 1));
                K(i, land - 0.02f, H(a, s, up, down, yaw, 50, 1), Ease.In);
                K(i, land + 0.08f, H(a * 0.8f, s * 0.95f, up + 0.4f, down + 8, yaw, 56, 1), Ease.Out);
                K(i, land + 0.3f + late, H(a * 0.94f, s, up, down + 3, yaw, 42, 0.9f), after: true);
                K(i, land + 0.5f + late, H(a * 0.9f, s, up, down + 10, yaw, 16, 0), after: true);
                Back(i, land + 1.0f);
            }
            K(land - 0.2f, B((HydraJoint.Up, -0.5f), (HydraJoint.Ahead, -0.5f), (HydraJoint.Pitch, 7), (HydraJoint.Breath, 4)));
            K(land, B((HydraJoint.Up, -0.2f), (HydraJoint.Ahead, 0.35f), (HydraJoint.Pitch, -2), (HydraJoint.TailLift, 14)), Ease.In);
            K(land + 0.15f, B((HydraJoint.Up, -0.45f), (HydraJoint.Ahead, -0.5f), (HydraJoint.Pitch, 5)), Ease.Out, true);
            K(land + 0.4f, B((HydraJoint.Up, -0.4f), (HydraJoint.Ahead, -0.3f), (HydraJoint.Pitch, 3)), after: true);
            K(land + 0.65f, B((HydraJoint.Up, -0.2f), (HydraJoint.Ahead, 0.2f), (HydraJoint.Pitch, -3)), after: true);
            K(land + 1.1f, BodyRest, after: true);
            Shoot(land, 4, way);
        }

        // Rain: the middle one looks up first, then the one beside it, then the other; close to the ground, their necks
        // straight up, they spout at the sky one after another and let their heads fall apart.
        void Calls(float land)
        {
            for (int i = 0; i < 3; i++)
            {
                int nth = i == Sly ? 0 : i == Fierce ? 1 : 2;
                float side = 1 - i, goes = land - 0.6f + 0.08f * i, first = MathF.Max(Clock + 0.02f, goes - 0.38f + 0.07f * nth);
                K(i, first, H(3.0f, side * 2.1f, i == Sly ? 7.4f : 5.0f, i == Sly ? 44 : 20, side * 10, 8, 0.6f), laid: false);
                K(i, goes - 0.06f, H(2.4f, side * 1.5f, i == Sly ? 7.0f : 5.2f, 50, side * 6, 5, 1), laid: false);
                K(i, goes + 0.1f, H(i == Sly ? 2.2f : 2.7f, side * 1.9f, i == Sly ? 10.0f : 8.2f, 72, side * 10, 56, 1), Ease.Out, laid: false);
                K(i, goes + 0.3f, H(i == Sly ? 2.3f : 2.8f, side * 2.3f, i == Sly ? 9.7f : 7.9f, 66, side * 14, 52, 0.9f), laid: false);
                K(i, land + 0.02f + 0.1f * nth, H(i == Sly ? 2.9f : 3.9f, side * 3.6f, i == Sly ? 8.9f : 6.6f, 44, side * 40, 20, 0), after: true, laid: false);
                K(i, land + 0.36f + 0.13f * nth, With(Rests[i], (Up, Rests[i][Up] - 0.9f), (Pitch, -6)), after: true, laid: false);
                Back(i, land + 0.75f + 0.06f * nth);
            }
            K(land - 0.72f, B((HydraJoint.Up, -0.75f), (HydraJoint.Pitch, 2), (HydraJoint.Breath, 4)));
            K(land - 0.45f, B((HydraJoint.Up, -0.5f), (HydraJoint.Pitch, 11), (HydraJoint.Breath, 1), (HydraJoint.TailLift, 14)), Ease.In);
            K(land - 0.1f, B((HydraJoint.Up, -0.6f), (HydraJoint.Pitch, 9)));
            K(land + 0.25f, B((HydraJoint.Up, -0.75f), (HydraJoint.Pitch, 2)), after: true);
            K(land + 0.8f, BodyRest, after: true);
        }

        // A head bent to the ground lets its water run out along it.
        void Pours(float land, bool aimed, float way, float far)
        {
            int head = _nth == 0 && aimed ? Third(way) : Standing(_nth);
            if (head < 0 || _gone[head]) head = Standing(_nth);
            if (head < 0) return;
            if (!aimed) way = (1 - head) * 70;
            far = MathF.Min(6.4f, far);
            K(head, Soon(land, 0.3f), P(way * 0.6f, 3.4f, 7.0f, 34, 8, 0.4f, turn: way * 0.1f));
            K(head, land - 0.38f, P(way * 0.8f, 3.4f, 6.8f, -22, 2, 0.8f, turn: way * 0.2f));
            K(head, land - 0.2f, P(way * 0.9f, 3.2f, 6.8f, -34, 6, 1, turn: way * 0.1f));
            K(head, land, P(way, far, 2.3f, -30, 46, 1), Ease.In);
            K(head, land + 0.3f, P(way, far + 0.6f, 2.2f, -24, 44, 1, turn: 12), after: true);
            K(head, land + 0.45f, P(way, far, 2.6f, -14, 16, 0), after: true);
            Back(head, land + 0.95f);
            if (_nth > 0) return;
            float s = MathF.Sin(way * Rad);
            K(land - 0.2f, B((HydraJoint.Up, -0.2f), (HydraJoint.Pitch, 4), (HydraJoint.Breath, 2.5f), (HydraJoint.Roll, 4 * s)));
            K(land, B((HydraJoint.Up, -0.4f), (HydraJoint.Roll, -6 * s), (HydraJoint.Bend, 12 * s), (HydraJoint.Aside, 0.3f * s)), Ease.In);
            K(land + 0.8f, BodyRest, after: true);
        }

        // Up on its hind legs and down with both fore feet, so that the water jumps.
        void Stamps(float land, bool hard)
        {
            float s = hard ? 1.25f : 1;
            var up = Feet(Feet(B((HydraJoint.Up, 0.35f * s), (HydraJoint.Pitch, 19 * s), (HydraJoint.Ahead, -0.5f), (HydraJoint.TailLift, -8), (HydraJoint.TailOn, 60)), 0, -0.1f, 0.1f, 1.6f * s), 1, -0.1f, -0.1f, 1.3f * s);
            K(land - 0.5f, B((HydraJoint.Up, -0.7f), (HydraJoint.Pitch, -4)));
            K(land - 0.26f, up, Ease.Out);
            K(land - 0.17f, With(up, ((int)HydraJoint.Pitch, 21 * s)));
            K(land, B((HydraJoint.Up, -0.55f), (HydraJoint.Pitch, -7), (HydraJoint.Ahead, 0.3f), (HydraJoint.TailLift, 24)), Ease.In);
            K(land + 0.2f, B((HydraJoint.Up, -0.15f), (HydraJoint.Pitch, 1)), Ease.Out, after: true);
            K(land + 0.7f, BodyRest, after: true);
            for (int i = 0; i < 3; i++)
            {
                float side = 1 - i;
                K(i, land - 0.52f + 0.06f * i, H(3.6f, side * 2.4f, i == Sly ? 6.6f : 4.4f, 24, side * 14, 6), laid: false);
                K(i, land - 0.24f + 0.05f * i, H(2.4f, side * 2.6f, i == Sly ? 9.0f : 7.2f, 38, side * 18, 12), laid: false);
                // The necks come down after the feet do, whipped by it.
                K(i, land + 0.04f + 0.05f * i, H(i == Sly ? 5.4f : 5.9f, side * 3.3f, i == Sly ? 5.8f : 3.4f, -20, side * 22, 44), Ease.In, laid: false);
                K(i, land + 0.26f + 0.06f * i, With(Rests[i], (Up, Rests[i][Up] + 0.9f), (Pitch, 8)), Ease.Out, true, false);
                Back(i, land + 0.7f);
            }
            _shocks.Add((land, 4 * s));
        }

        // The three pour out all they have, low and round about.
        void Floods(float land)
        {
            for (int i = 0; i < 3; i++)
            {
                float side = 1 - i, way = side * 72, late = 0.04f * i;
                K(i, Soon(land, 0.2f) + late, P(way * 0.45f, 3.2f, i == Sly ? 8.4f : 6.6f, 38, 8, 0.4f), laid: false);
                K(i, land - 0.4f + late, P(way * 0.5f, 2.9f, i == Sly ? 7.6f : 6.0f, -34, 2, 0.8f));
                K(i, land - 0.18f + late, P(way * 0.5f, 2.4f, i == Sly ? 8.2f : 6.6f, -38, 6, 1));
                K(i, land, P(way - 26, 5.6f, 2.6f, -28, 50, 1), Ease.In);
                K(i, land + 0.4f, P(way + 26, 5.8f, 2.4f, -26, 46, 1), Ease.Both, true);
                K(i, land + 0.55f, P(way + 26, 5.2f, 3.0f, -10, 14, 0), after: true);
                Back(i, land + 1.05f);
            }
            K(land - 0.2f, B((HydraJoint.Up, 0.05f), (HydraJoint.Pitch, 9), (HydraJoint.Breath, 4)));
            K(land, B((HydraJoint.Up, -0.6f), (HydraJoint.Pitch, -4), (HydraJoint.Bend, -10)), Ease.In);
            K(land + 0.4f, B((HydraJoint.Up, -0.6f), (HydraJoint.Pitch, -4), (HydraJoint.Bend, 10)), after: true);
            K(land + 1.0f, BodyRest, after: true);
        }

        // Its tail goes up and comes down flat; its heads are drawn in for it and look back.
        void Slaps(float land)
        {
            K(land - 0.48f, B((HydraJoint.Up, -0.45f), (HydraJoint.Pitch, 3), (HydraJoint.TailLift, -8), (HydraJoint.TailOn, 14)));
            K(land - 0.2f, B((HydraJoint.Up, -0.15f), (HydraJoint.Pitch, -8), (HydraJoint.TailLift, 74), (HydraJoint.TailOn, 0), (HydraJoint.TailCurl, 10), (HydraJoint.Ahead, 0.3f)), Ease.Out);
            K(land, B((HydraJoint.Up, -0.4f), (HydraJoint.Pitch, 5), (HydraJoint.TailLift, -4), (HydraJoint.TailOn, 0), (HydraJoint.TailCurl, 0)), Ease.In);
            K(land + 0.12f, B((HydraJoint.Up, -0.2f), (HydraJoint.TailLift, 12), (HydraJoint.TailOn, 10)), Ease.Out, true);
            K(land + 0.7f, BodyRest, after: true);
            for (int i = 0; i < 3; i++)
            {
                float side = 1 - i;
                K(i, land - 0.3f + 0.07f * i, H(3.6f, side * 3.4f, i == Sly ? 7.2f : 4.2f, -10, i == Sly ? 70 : side * 96, 6), laid: false);
                K(i, land + 0.05f + 0.05f * i, H(3.4f, side * 3.6f, i == Sly ? 7.8f : 5.0f, 12, i == Sly ? 78 : side * 104, 40), Ease.Over, laid: false);
                Back(i, land + 0.6f);
            }
            _shocks.Add((land, 3));
        }

        // ---- Swings ----

        // A neck swung low across its side of the ground, from behind it to before it. The other two get out of the way.
        // The first goes low and wide, the second (high) comes down from above and hits the harder.
        void Sweeps(int head, float land, float way, bool high = false)
        {
            float side = MathF.Sign(Around(way)) >= 0 ? 1 : -1, up = high ? 2.6f : 0, hard = high ? 1.35f : 1;
            if (_gone[head]) head = Standing(0);
            if (head < 0) return;
            float from = way + side * 64, to = way - side * 74;
            K(head, Soon(land, 0.35f), P(way + side * 36, 4.0f, 5.0f + up, 2, 8, roll: side * -10));
            K(head, land - 0.32f, P(from, 4.4f, 4.4f + up * 1.2f, -6, 6, roll: side * -16));
            K(head, land - 0.19f, P(from + side * 9, 4.8f, 2.8f + up * 1.5f, -8, 20, roll: side * -26));
            K(head, land - 0.09f, P(way + side * 34, 7.0f, 1.5f + up * 0.6f, -6, 34, roll: side * -20, turn: side * -30), Ease.In);
            K(head, land, P(way, 7.8f, 1.2f, -4, 40, roll: side * -16, turn: side * -36), Ease.Line);
            K(head, land + 0.09f, P(way - side * 38, 7.6f, 1.3f, -4, 40, roll: side * -10, turn: side * -36), Ease.Line);
            K(head, land + 0.22f, P(to, 6.8f, 1.9f + up * 0.4f, 0, 28, roll: side * 6, turn: side * -30), Ease.Out, true);
            // The end of the neck is the last thing to stop: past where it was to stop, and back.
            K(head, land + 0.38f, P(to - side * 17 * hard, 5.8f, 3.0f + up * 0.7f, 6, 16, roll: side * 14, turn: side * -14), Ease.Out, true);
            K(head, land + 0.58f, P(to + side * 6, 5.2f, 3.6f + up * 0.4f, 0, 10, roll: side * 4), after: true, laid: false);
            Back(head, land + 1.05f);
            for (int i = 0; i < 3; i++)
            {
                if (i == head) continue;
                // The one beside it ducks back out of its way and is drawn along after it; the far one only turns, and late.
                bool near = MathF.Abs(i - head) == 1;
                float late = near ? 0 : 0.08f, part = near ? 1 : 0.55f;
                K(i, land - 0.14f + late, With(Rests[i], (Up, Rests[i][Up] + 1.7f * part), (Ahead, Rests[i][Ahead] - 1.4f * part), (Side, Rests[i][Side] - side * 0.7f * part), (Yaw, side * 46 * part), (Pitch, -18), (Jaw, 8)), after: true, laid: false);
                K(i, land + 0.24f + late, With(Rests[i], (Up, Rests[i][Up] + 0.9f * part), (Side, Rests[i][Side] - side * 1.5f * part), (Yaw, side * -44 * part), (Pitch, -20), (Jaw, 26)), after: true, laid: false);
                K(i, land + 0.5f + late, With(Rests[i], (Side, Rests[i][Side] + side * 0.4f * part), (Yaw, side * -10 * part), (Pitch, -8)), after: true, laid: false);
                Back(i, land + 0.9f);
            }
            K(Soon(land, 0.4f), B((HydraJoint.Bend, 9 * side), (HydraJoint.Up, high ? 0.05f : -0.35f), (HydraJoint.Pitch, high ? 6 : -1), (HydraJoint.TailRoot, 10 * side)));
            K(land - 0.18f, B((HydraJoint.Bend, 20 * side * hard), (HydraJoint.Roll, 6 * side), (HydraJoint.Up, high ? 0.15f : -0.35f), (HydraJoint.Pitch, high ? 10 : 0), (HydraJoint.TailRoot, 24 * side), (HydraJoint.Ahead, -0.3f)));
            K(land, B((HydraJoint.Bend, 0), (HydraJoint.Roll, -8 * side * hard), (HydraJoint.Up, -0.45f * hard), (HydraJoint.Pitch, high ? -5 : 0), (HydraJoint.Aside, 0.35f * side), (HydraJoint.TailRoot, -20 * side)), Ease.In);
            K(land + 0.18f, B((HydraJoint.Bend, -17 * side * hard), (HydraJoint.Up, -0.3f), (HydraJoint.TailRoot, -34 * side)), Ease.Out, true);
            // Its feet are down and it stops; what is thrown on past it twists it back.
            K(land + 0.44f, B((HydraJoint.Bend, 9 * side * hard), (HydraJoint.Roll, 4 * side), (HydraJoint.Up, -0.2f), (HydraJoint.TailRoot, 16 * side)), after: true);
            K(land + 0.95f, BodyRest, after: true);
            if (high) _shocks.Add((land, 2));
        }

        // All round the edge: its tail lashes from one side to the other while the necks lean away over it.
        void Rims(float land)
        {
            K(Soon(land, 0.35f), B((HydraJoint.TailRoot, 24), (HydraJoint.TailOn, 36), (HydraJoint.Bend, 6), (HydraJoint.Up, -0.2f)));
            K(land - 0.22f, B((HydraJoint.TailRoot, 58), (HydraJoint.TailOn, 90), (HydraJoint.TailLift, 14), (HydraJoint.Bend, 14), (HydraJoint.Up, -0.4f)));
            K(land, B((HydraJoint.TailRoot, -10), (HydraJoint.TailOn, 10), (HydraJoint.TailLift, 4), (HydraJoint.TailCurl, -20), (HydraJoint.Bend, -4), (HydraJoint.Up, -0.3f), (HydraJoint.Roll, 6)), Ease.In);
            K(land + 0.16f, B((HydraJoint.TailRoot, -62), (HydraJoint.TailOn, -80), (HydraJoint.TailCurl, -40), (HydraJoint.Bend, -14)), Ease.Out, true);
            K(land + 0.9f, BodyRest, after: true);
            for (int i = 0; i < 3; i++)
            {
                float side = 1 - i;
                K(i, land - 0.22f + 0.06f * i, P(side * 40 - 34, 4.4f, i == Sly ? 7.8f : 5.4f, -12, 10), laid: false);
                K(i, land + 0.05f + 0.06f * i, P(side * 40 + 28, 6.4f, i == Sly ? 5.4f : 3.6f, -14, 46), Ease.In, laid: false);
                Back(i, land + 0.8f);
            }
        }

        // The necks are laid round its own body and drawn tight.
        void Coils(float land)
        {
            for (int i = 0; i < 3; i++)
            {
                float side = i == Sly ? (_run % 2 == 0 ? 1 : -1) : 1 - i, late = 0.05f * i;
                float way = i == Sly ? 0 : side * 128;
                K(i, Soon(land, 0.3f), P(i == Sly ? 14 : side * 46, 4.6f, i == Sly ? 8.0f : 6.0f, 14, 14, roll: side * -10));
                K(i, land - 0.42f + late, P(i == Sly ? 20 : side * 60, 6.0f, i == Sly ? 6.4f : 4.6f, 4, 30));
                K(i, land - 0.16f, P(i == Sly ? 30 : side * 88, 6.6f, 3.0f, -4, 44, turn: side * 20), Ease.Both);
                K(i, land, P(way, i == Sly ? 4.6f : 4.4f, i == Sly ? 2.6f : 1.5f, -8, 4, roll: side * 16, turn: side * 46), Ease.In);
                // Tight, and a little tighter yet.
                K(i, land + 0.12f, P(way + side * 4, 4.6f, i == Sly ? 3.0f : 1.9f, -6, 10, roll: side * 14, turn: side * 46), after: true);
                K(i, land + 0.28f + late, P(way + side * 12, 3.9f, i == Sly ? 2.6f : 1.6f, -8, 8, roll: side * 10, turn: side * 54), after: true);
                Back(i, land + 0.85f + late);
            }
            K(land - 0.18f, B((HydraJoint.Up, 0.1f), (HydraJoint.Pitch, 6), (HydraJoint.TailRoot, 40), (HydraJoint.TailOn, 20)));
            K(land, B((HydraJoint.Up, -0.7f), (HydraJoint.Pitch, 0), (HydraJoint.TailRoot, 40), (HydraJoint.TailOn, 170), (HydraJoint.TailCurl, 60), (HydraJoint.Breath, -1)), Ease.In);
            K(land + 0.9f, BodyRest, after: true);
        }

        // ---- The dive ----

        const float Deep = -7.6f;

        // Down it goes, noses first, a third of a second after the holes show; the body is told of only once.
        void Dives(float land)
        {
            _holes[_nth % 3] = land;
            _snaps[_nth % 3] = _sinksAt[_nth % 3] = -99;
            if (_nth == 0) Dives();
        }

        // When a head that came up out of the lake goes down again; never if below nought.
        readonly float[] _sinksAt = { -99, -99, -99 };

        // While its body is under: that head comes up in so many seconds and stays for so many.
        public void Grows(int head, float comes, float stays)
        {
            _holes[head] = Clock + comes;
            _sinksAt[head] = _holes[head] + stays;
            _snaps[head] = -99;
        }

        void Dives()
        {
            _under = Clock;
            _rises = -99;
            if (_beat != "hole") for (int i = 0; i < 3; i++) _holes[i] = -99;
            for (int i = 0; i < 3; i++)
            {
                // Thrown at the water one after another, each from a height of its own: the fierce one at once and flat, the
                // sly one over the top of it, the drowsy one last and like a stone.
                float side = 1 - i, late = i == Fierce ? 0 : i == Sly ? 0.09f : 0.17f;
                K(i, Clock + 0.17f + late * 0.6f, i == Fierce ? H(1.9f, 2.6f, 5.0f, 14, 18, 40) : i == Sly ? H(1.6f, -0.3f, 9.2f, 34, -4, 26) : H(2.2f, -2.9f, 7.4f, 26, -20, 48), Ease.Out, laid: false);
                K(i, Clock + 0.3f + late, H(i == Fierce ? 6.8f : 5.8f, side * 2.3f, i == Fierce ? 3.4f : i == Sly ? 7.2f : 5.2f, i == Fierce ? -18 : -32, side * 8, 22), Ease.In, laid: false);
                K(i, Clock + 0.42f + late, H(i == Fierce ? 8.8f : i == Sly ? 7.9f : 7.0f, side * 2.0f, i == Fierce ? 0.9f : 1.6f, i == Fierce ? -34 : -58, side * 5, 4), Ease.Line, laid: false);
                K(i, Clock + 0.64f + late, H(i == Fierce ? 8.2f : 7.0f, side * 1.7f, -0.8f, -62, side * 4, 0), Ease.Out, laid: false);
            }
            K(Clock + 0.18f, B((HydraJoint.Up, 0), (HydraJoint.Pitch, 13), (HydraJoint.Ahead, -0.7f), (HydraJoint.TailLift, -8)), Ease.Out);
            K(Clock + 0.36f, B((HydraJoint.Up, -0.2f), (HydraJoint.Pitch, -7), (HydraJoint.Ahead, 0.8f), (HydraJoint.TailLift, 16)), Ease.In);
            K(Clock + 0.37f, Sunken(B((HydraJoint.Up, -0.24f), (HydraJoint.Pitch, -8), (HydraJoint.Ahead, 0.82f), (HydraJoint.TailLift, 18))));
            // Its breast goes in after its heads, its haunches after that, and its tail stands up out of the lake last of all.
            K(Clock + 0.62f, Sunken(B((HydraJoint.Up, -2.6f), (HydraJoint.Pitch, -24), (HydraJoint.Ahead, 1.3f), (HydraJoint.TailLift, 50))), Ease.In);
            K(Clock + 0.95f, Sunken(B((HydraJoint.Up, Deep), (HydraJoint.Pitch, -20), (HydraJoint.Ahead, 1.3f), (HydraJoint.TailLift, 74))), Ease.In);
            K(Clock + 1.12f, Sunken(B((HydraJoint.Up, Deep), (HydraJoint.Pitch, -6), (HydraJoint.Ahead, 1.3f), (HydraJoint.TailLift, 12))), Ease.In);
            GoesUnder();
        }

        // Before the pillars it does not dive: its three necks go up as straight as pillars themselves, the middle one first,
        // and it goes down where it stands with its heads the last of it to be seen.
        void Sinks()
        {
            _under = Clock;
            _rises = -99;
            for (int i = 0; i < 3; i++) _holes[i] = -99;
            for (int i = 0; i < 3; i++)
            {
                float side = 1 - i, late = i == Sly ? 0 : i == Fierce ? 0.05f : 0.1f, up = i == Sly ? 10.6f : i == Fierce ? 8.6f : 8.2f;
                K(i, Clock + 0.24f + late, H(2.2f, side * 1.7f, up, 56, side * 8, 40, 0.6f), Ease.Out, laid: false);
                K(i, Clock + 0.4f, H(2.0f, side * 1.5f, up + 0.3f, 66, side * 5, 20, 0.6f), laid: false);
                K(i, Clock + 0.72f + late, H(2.0f, side * 1.3f, up - 0.4f, 72, side * 3, 6), laid: false);
                K(i, Clock + 0.95f, H(2.0f, side * 1.2f, i == Sly ? 5.2f : 4.6f, 76, 0, 0), Ease.In, laid: false);
                K(i, Clock + 1.1f, H(2.6f, side * 1.2f, 2.6f, 20, 0, 0), laid: false);
            }
            K(Clock + 0.22f, B((HydraJoint.Up, 0.3f), (HydraJoint.Pitch, 5), (HydraJoint.Breath, 3), (HydraJoint.TailOn, 60)), Ease.Out);
            K(Clock + 0.36f, B((HydraJoint.Up, 0.2f), (HydraJoint.Pitch, 4), (HydraJoint.Breath, 3), (HydraJoint.TailOn, 90)));
            K(Clock + 0.37f, Sunken(B((HydraJoint.Up, 0.18f), (HydraJoint.Pitch, 4), (HydraJoint.Breath, 3), (HydraJoint.TailOn, 90))));
            K(Clock + 0.95f, Sunken(B((HydraJoint.Up, Deep), (HydraJoint.Pitch, 2), (HydraJoint.TailOn, 140), (HydraJoint.TailCurl, 60))), Ease.In);
            K(Clock + 1.12f, Sunken(B((HydraJoint.Up, Deep), (HydraJoint.TailOn, 40))));
            GoesUnder();
        }

        void GoesUnder()
        {
            _body.Weave(Clock + 0.001f, _blows, _toldBody);
            for (int i = 0; i < 3; i++) if (!_gone[i]) _heads[i].Weave(Clock + 0.001f, _blows, _told[i]);
            for (int i = 0; i < 3; i++) Hold(_heads[i]);
            Hold(_body);
        }

        // What it comes to is kept until it is told to come up.
        static void Hold(Track track)
        {
            if (track.Keys.Count == 0) return;
            var last = track.Keys[track.Keys.Count - 1];
            last.At += 60;
            last.Ease = Ease.Line;
            track.Keys.Add(last);
        }

        // Out there the heads bite one after another.
        void Chases(float land, int run)
        {
            int head = Standing(run + _nth);
            if (head >= 0) _snaps[head] = land;
        }

        // The body bursts out from under, higher than it stands, and comes down on its feet.
        void Rises(float land, bool high = false)
        {
            _under = -9;
            _rises = land;
            _rose = land;
            _blows++;
            _body.Keys.Clear();
            var deep = Sunken(B((HydraJoint.Up, Deep), (HydraJoint.Pitch, 12)));
            K(Clock, deep);
            // Three snouts break the water first, one before the others; then all that is under them at once.
            float shows = MathF.Max(Clock + 0.01f, land - (high ? 0.46f : 0.38f));
            K(shows, deep);
            K(MathF.Max(shows + 0.01f, land - 0.14f), Sunken(B((HydraJoint.Up, -4.3f), (HydraJoint.Pitch, 16), (HydraJoint.TailLift, -20))));
            K(land - 0.02f, Sunken(B((HydraJoint.Up, -0.3f), (HydraJoint.Pitch, 20), (HydraJoint.TailLift, -26))), Ease.In);
            K(land, Splayed(0.2f, 18), Ease.Line);
            // Heads, necks, back, and its tail hanging out of the water after it; then all its weight, and up again a little.
            float up = high ? 1.9f : 1.2f, on = high ? 0.1f : 0;
            K(land + 0.15f, With(Splayed(up, 13), ((int)HydraJoint.TailLift, -22)), Ease.Out);
            K(land + 0.22f + on, With(Splayed(up * 0.92f, 4), ((int)HydraJoint.TailLift, -6)));
            K(land + 0.38f + on, B((HydraJoint.Up, high ? -1.05f : -0.85f), (HydraJoint.Pitch, -7), (HydraJoint.TailLift, 34)), Ease.In);
            K(land + 0.56f + on, B((HydraJoint.Up, 0.12f), (HydraJoint.Pitch, 2), (HydraJoint.Roll, 6), (HydraJoint.TailRoot, 20), (HydraJoint.TailLift, 8)), Ease.Out, true);
            K(land + 0.74f + on, B((HydraJoint.Up, -0.3f), (HydraJoint.Roll, -6), (HydraJoint.TailRoot, -20)), after: true);
            K(land + 1.15f + on, BodyRest, after: true);
            _body.Keys.AddRange(_toldBody);
            _toldBody.Clear();
            for (int i = 0; i < 3; i++)
            {
                _told[i].Clear();
                if (_gone[i]) continue;
                float side = 1 - i, late = high ? (i == Sly ? 0 : i == Fierce ? 0.07f : 0.13f) : 0.05f * i, tall = high ? 1.3f : 0;
                _heads[i].Keys.Clear();
                var folded = H(3.0f, side * 1.2f, 4.4f, 50, side * 6, 0);
                K(i, Clock, folded, laid: false);
                K(i, shows, With(folded, (Up, 5.6f), (Pitch, 62)), laid: false);
                K(i, MathF.Max(shows + 0.01f, land - 0.14f), H(2.7f, side * 1.4f, (i == Sly ? 6.8f : i == Fierce ? 5.9f : 5.2f) + tall * 0.4f, 70, side * 8, 12), laid: false);
                K(i, land + 0.05f + late, H(3.4f, side * 2.6f, (i == Sly ? 8.8f : 6.6f) + tall, 46, side * 18, 54), Ease.In, laid: false);
                K(i, land + 0.24f + late, H(3.8f, side * 3.4f, (i == Sly ? 8.4f : 6.0f) + tall, 18, side * 26, 46), laid: false);
                K(i, land + 0.42f + on + late, H(5.6f, side * 3.6f, i == Sly ? 5.0f : 2.7f, -24, side * 26, 18), Ease.In, true, false);
                K(i, land + 0.6f + on + late, With(Rests[i], (Up, Rests[i][Up] + 0.7f), (Roll, 24 * (i == Sly ? -1 : 1))), after: true, laid: false);
                K(i, land + 0.76f + on + late, With(Rests[i], (Up, Rests[i][Up] - 0.3f), (Roll, -20 * (i == Sly ? -1 : 1))), after: true, laid: false);
                Back(i, land + 1.12f + on);
                _heads[i].Keys.AddRange(_told[i]);
                _told[i].Clear();
            }
        }

        static float[] Splayed(float up, float pitch)
        {
            var set = B((HydraJoint.Up, up), (HydraJoint.Pitch, pitch), (HydraJoint.TailLift, 8));
            for (int i = 0; i < 4; i++) Feet(set, i, i < 2 ? 0.3f : -0.4f, i % 2 == 0 ? 0.35f : -0.35f, 0);
            return set;
        }

        // A head out of its hole while the body is down there (BlackHydraArt.DrawRiser): the first hole told of has the first
        // head, and so on. Up is nought before it comes and after it has gone back.
        public HydraRiser Riser(int head)
        {
            var riser = new HydraRiser();
            float hole = _holes[head];
            if (hole < 0 || _gone[head] || Clock < hole - 0.2f || _rises > 0 && Clock > _rises) return riser;
            float t = Clock - hole;
            // Up through the water, past where it stays and back.
            riser.Up = t < 0 ? 1.06f * Eased(t / 0.2f + 1, Ease.In) : 1 + 0.06f * MathF.Exp(-t * 7) * MathF.Cos(t * 16);
            riser.Jaw = t < 0.35f ? 52 * MathF.Max(0, 1 - MathF.Max(0, t - 0.1f) * 4) : 0;
            // Each looks about in its own way.
            float calm = Clamp01(t * 2 - 0.6f);
            if (head == Fierce) { riser.Turn = 0.55f * Snap(Clock * 0.9f) * calm; riser.Jaw += (22 + 6 * MathF.Sin(Clock * 5)) * calm; }
            else if (head == Sly) { riser.Turn = 0.4f * MathF.Sin(Clock * 2.3f) * calm; riser.Up -= 0.16f * calm * (0.5f + 0.5f * MathF.Sin(Clock * 1.7f)); riser.Jaw += 6 * calm; }
            else { riser.Turn = 0.2f * MathF.Sin(Clock * 1.1f) * calm; riser.Up -= 0.12f * calm * MathF.Max(0, MathF.Sin(Clock * 1.9f)); riser.Jaw += 12 * calm; }
            float snap = Clock - _snaps[head];
            if (_snaps[head] > 0 && snap > -0.6f && snap < 0.5f)
            {
                // Its throat fills, it draws down, and lets go.
                float fill = Clamp01((snap + 0.6f) / 0.5f);
                riser.Turn *= 1 - fill;
                riser.Water = snap < 0.15f ? fill : MathF.Max(0, 1 - (snap - 0.15f) * 5);
                riser.Up -= snap < -0.06f ? 0.16f * fill : 0;
                riser.Jaw = snap < -0.06f ? 6 : snap < 0.2f ? 52 : 52 * MathF.Max(0, 1 - (snap - 0.2f) * 4);
            }
            if (_sinksAt[head] > 0) { float gone = Clamp01((Clock - _sinksAt[head]) / 0.22f); riser.Up *= 1 - gone * gone; riser.Jaw *= 1 - gone; }
            if (_rises > 0) { float gone = Clamp01((Clock - _rises + 0.42f) / 0.3f); riser.Up *= 1 - gone * gone; riser.Jaw *= 1 - gone; }
            riser.Up = Clamp01(riser.Up);
            return riser;
        }

        // Here and there and here, with a jerk in between, -1 to 1.
        static float Snap(float t)
        {
            float i = MathF.Floor(t), u = t - i, a = PixelNoise.Value((int)i, 3, 11) * 2 - 1, b = PixelNoise.Value((int)i + 1, 3, 11) * 2 - 1;
            return a + (b - a) * Eased(u * 7, Ease.Over);
        }

        // Its belly comes down on the water.
        void Slams(float land, float hard)
        {
            K(land - 0.22f, B((HydraJoint.Up, 0.3f * hard), (HydraJoint.Pitch, 8 * hard), (HydraJoint.TailLift, -4)), Ease.Out);
            K(land, B((HydraJoint.Up, -0.95f * hard), (HydraJoint.Pitch, -4 * hard), (HydraJoint.TailLift, 26 * hard)), Ease.In);
            K(land + 0.3f, B((HydraJoint.Up, -0.6f * hard)), after: true);
            K(land + 0.85f, BodyRest, after: true);
            for (int i = 0; i < 3; i++)
            {
                float side = 1 - i;
                K(i, land - 0.2f + 0.03f * i, H(3.6f, side * 3.2f, i == Sly ? 8.6f : 6.4f, 20, side * 26, 16), laid: false);
                K(i, land + 0.06f + 0.03f * i, H(5.4f, side * 3.8f, i == Sly ? 5.6f : 3.2f, -10, side * 34, 48), Ease.In, laid: false);
                Back(i, land + 0.8f);
            }
            _shocks.Add((land, 3 * hard));
        }

        // ---- The rope ----

        // The necks wind about one another as they are drawn up, and come down as one; they lie there for as long as a sword
        // takes to reach them.
        void Ropes(float land, float way)
        {
            float c = MathF.Cos(way * Rad), s = MathF.Sin(way * Rad);
            float[] Wound(int i, float far, float apart, float up, float pitch, float jaw, float pin = 0) =>
                H(c * far - s * (1 - i) * apart, s * far + c * (1 - i) * apart, up, pitch, way + (1 - i) * 8, jaw, 0, (1 - i) * 14, 0, pin);
            for (int i = 0; i < 3; i++)
            {
                // The sly one winds first and pulls the other two along. Long and tall they are wound, not in a knot.
                float late = i == Sly ? 0 : i == Fierce ? 0.07f : 0.14f;
                K(i, Soon(land, 0.22f) + late, Wound(i, 4.4f, 1.5f, i == Sly ? 7.4f : 5.6f, 4, 16));
                K(i, land - 0.48f + late, Wound(i, 3.7f, 1.25f, i == Sly ? 8.8f : 7.6f, 4, 12));
                K(i, land - 0.26f + late * 0.4f, Wound(i, 3.0f, 1.1f, i == Sly ? 10.0f : 9.3f, 16, 8));
                // Wound right up, for a moment.
                K(i, land - 0.15f, Wound(i, 2.7f, 1.05f, i == Sly ? 10.3f : 9.6f, 22, 12));
                K(i, land - 0.05f, Wound(i, 6.4f, 1.15f, 4.4f, -6, 40), Ease.In);
                K(i, land, Wound(i, 7.4f, 1.2f, 0.95f, -10, 40, 1), Ease.Line);
                K(i, land + 0.1f, Wound(i, 7.2f, 1.25f, 1.6f, -4, 26, 1), Ease.Out);
                K(i, land + 0.2f, Wound(i, 7.3f, 1.2f, 0.95f, -10, 14, 1), Ease.In, true);
                K(i, land + 0.6f, Wound(i, 7.3f, 1.2f + 0.15f * i, 1.0f, -8, 18, 1), after: true);
                K(i, land + 0.95f + late, Wound(i, 5.6f, 1.9f, i == Sly ? 5.2f : 3.6f, 0, 12), after: true);
                Back(i, land + 1.35f);
            }
            int twist = (int)HydraJoint.Twist;
            K(Soon(land, 0.2f), With(B((HydraJoint.Up, -0.3f), (HydraJoint.Ahead, -0.2f), (HydraJoint.Breath, 2)), (twist, 0.08f)));
            K(land - 0.5f, With(B((HydraJoint.Up, -0.45f), (HydraJoint.Ahead, -0.3f), (HydraJoint.Breath, 3)), (twist, 0.55f)));
            K(land - 0.26f, With(B((HydraJoint.Up, 0.05f), (HydraJoint.Pitch, 11), (HydraJoint.Ahead, -0.45f), (HydraJoint.TailLift, -6)), (twist, 1)));
            K(land - 0.14f, With(B((HydraJoint.Up, 0.12f), (HydraJoint.Pitch, 13), (HydraJoint.Ahead, -0.55f), (HydraJoint.TailLift, -8)), (twist, 1)));
            K(land + 0.02f, With(B((HydraJoint.Up, -0.6f), (HydraJoint.Pitch, -8), (HydraJoint.Ahead, 0.6f * c), (HydraJoint.Aside, 0.5f * s), (HydraJoint.TailLift, 26)), (twist, 1)), Ease.In);
            K(land + 0.6f, With(B((HydraJoint.Up, -0.5f), (HydraJoint.Pitch, -5), (HydraJoint.Ahead, 0.5f * c), (HydraJoint.Aside, 0.4f * s)), (twist, 0.95f)), after: true);
            K(land + 1.25f, BodyRest, after: true);
            _shocks.Add((land, 4.5f));
        }

        // It comes undone all at once and the necks are flung to both sides.
        void Untwists(float land)
        {
            for (int i = 0; i < 3; i++)
            {
                float side = 1 - i, way = i == Sly ? (_gone[Fierce] ? 80 : _gone[Drowsy] ? -80 : 0) : side * 88;
                bool out_ = i != Sly || way != 0;
                // Drawn in tight first, still wound; then the outer two go, and the middle one shoots up out of what is left.
                K(i, Soon(land, 0.45f), H(5.6f, side * 1.1f, i == Sly ? 4.6f : 3.4f, -10, side * -4, 6, roll: side * 22), laid: false);
                K(i, land - 0.2f, H(4.2f, side * 1.0f, i == Sly ? 5.8f : 4.6f, -16, side * -10, 4, roll: side * 30), laid: false);
                K(i, land - 0.1f, H(4.4f, side * 1.5f, i == Sly ? 6.0f : 4.4f, -14, side * 10, 16, roll: side * 14), laid: false);
                K(i, land, out_ ? P(way, 7.6f, 1.8f, -4, 48, roll: side * -26) : H(3.2f, 0, 7.8f, 26, 0, 50), Ease.In, laid: false);
                K(i, land + (out_ ? 0.15f : 0.1f), out_ ? P(way * 1.2f, 6.9f, 2.6f, 6, 40, roll: side * -10) : H(2.6f, 0, 9.6f, 44, 0, 54), Ease.Out, true, false);
                K(i, land + 0.36f, out_ ? P(way * 1.02f, 5.4f, 4.2f, 2, 18, roll: side * 6) : H(3.4f, 0, 8.2f, 6, 10, 20), after: true, laid: false);
                Back(i, land + 0.85f);
            }
            int twist = (int)HydraJoint.Twist;
            K(land - 0.2f, With(B((HydraJoint.Up, -0.65f), (HydraJoint.Ahead, -0.25f), (HydraJoint.Breath, -1)), (twist, 0.95f)));
            K(land - 0.02f, With(B((HydraJoint.Up, -0.1f), (HydraJoint.Pitch, 6), (HydraJoint.Breath, 3), (HydraJoint.TailLift, 14)), (twist, 0.12f)), Ease.In);
            K(land + 0.08f, B((HydraJoint.Up, 0.1f), (HydraJoint.Pitch, 7), (HydraJoint.Breath, 3), (HydraJoint.TailLift, 14)));
            K(land + 0.34f, B((HydraJoint.Up, -0.3f), (HydraJoint.Pitch, -2)), after: true);
            K(land + 0.9f, BodyRest, after: true);
        }

        // Round it all goes, three necks and a tail, like the lashes of one whip.
        void Whips(float land)
        {
            for (int i = 0; i < 3; i++)
            {
                float side = 1 - i, way = side * 74, late = 0.05f * i;
                K(i, Soon(land, 0.3f) + late, P(way - 30, 4.2f, i == Sly ? 7.6f : 5.8f, 4, 8, roll: 8));
                K(i, land - 0.36f, P(way - 54, 4.2f, i == Sly ? 7.0f : 5.4f, 0, 10, roll: 16));
                K(i, land - 0.2f, P(way - 66, 4.4f, i == Sly ? 6.0f : 4.4f, -6, 20, roll: 24));
                K(i, land, P(way, 8.4f, 1.9f, -4, 46, roll: 20, turn: 34), Ease.In);
                K(i, land + 0.12f, P(way + 44, 7.8f, 2.2f, 0, 44, roll: 14, turn: 34), Ease.Line, true);
                K(i, land + 0.28f + late, P(way + 72, 6.6f, 3.4f, 6, 24, roll: -6, turn: 10), Ease.Out, true);
                K(i, land + 0.5f + late, P(way + 50, 5.2f, i == Sly ? 6.0f : 4.6f, 0, 12), after: true, laid: false);
                Back(i, land + 1.0f + late);
            }
            K(land - 0.2f, B((HydraJoint.Bend, -20), (HydraJoint.TailRoot, -50), (HydraJoint.TailOn, -70), (HydraJoint.Up, -0.4f), (HydraJoint.Roll, -5)));
            K(land, B((HydraJoint.Bend, 6), (HydraJoint.TailRoot, 10), (HydraJoint.TailOn, -10), (HydraJoint.Up, -0.2f), (HydraJoint.Roll, 6)), Ease.In);
            K(land + 0.2f, B((HydraJoint.Bend, 20), (HydraJoint.TailRoot, 56), (HydraJoint.TailOn, 80), (HydraJoint.Up, -0.3f)), Ease.Out, true);
            K(land + 1.0f, BodyRest, after: true);
        }

        // Each wants to go its own way, and the body is pulled between them.
        void Yanks(float land, float way)
        {
            // The world lays a road for each head there still is, in their order: the first of them has the one ahead.
            int head = Standing(_nth);
            if (head < 0) return;
            way = Around(way);
            float side = MathF.Abs(way) < 60 ? 0 : MathF.Sign(way);
            // First each looks at the one that has hold of the other end of it.
            K(head, Soon(land, 0.28f), With(Rests[head], (Up, Rests[head][Up] + 1.1f), (Ahead, Rests[head][Ahead] - 0.5f), (Yaw, head == Fierce ? -80 : head == Sly ? (_nth == 0 ? 70 : -70) : 82), (Jaw, 34), (Pitch, -6)));
            for (int i = 0; i < 3; i++) if (i != head) Shove(land - 0.02f, i, 0, side * -3.5f, 1.5f);
            K(head, land - 0.42f, P(way * 0.45f, 3.6f, side == 0 ? 6.4f : 4.6f, 0, 34, turn: side == 0 ? 60 : side * -120));
            K(head, land - 0.18f, P(way * 0.4f, 2.7f, side == 0 ? 7.2f : 5.4f, -10, 6, roll: side * 18, turn: side * 20));
            K(head, land, P(way, 8.4f, 1.9f, 4, 50), Ease.In);
            K(head, land + 0.14f, P(way + 8, 8.0f, 2.3f, 8, 36), after: true);
            K(head, land + 0.26f, P(way - 6, 8.2f, 2.0f, 2, 44), after: true);
            // Let go of, it flies back.
            K(head, land + 0.44f, P(way * 0.7f, 3.8f, side == 0 ? 7.6f : 5.8f, 8, 24, roll: side * -10), Ease.Out, true, false);
            Back(head, land + 0.95f);
            if (_nth > 0) return;
            K(land - 0.2f, B((HydraJoint.Up, -0.4f), (HydraJoint.Breath, -1), (HydraJoint.Roll, 6)));
            K(land, B((HydraJoint.Up, 0.05f), (HydraJoint.Roll, -8), (HydraJoint.Bend, 10), (HydraJoint.Breath, 2)), Ease.In);
            K(land + 0.14f, B((HydraJoint.Up, -0.1f), (HydraJoint.Roll, 8), (HydraJoint.Bend, -10)), after: true);
            K(land + 0.9f, BodyRest, after: true);
        }

        // ---- What it does at its angriest ----

        // Which way each neck lies across the lake, by the lake and not by its body (degrees), and until when.
        readonly float[] _lies = new float[3], _liesTill = { -99, -99, -99 };
        const float LiesFar = 9.4f, LiesUp = 0.95f, LiesFor = 2.75f;

        // Reared as high as it goes and brought down whole along the lake; it stays where it fell.
        void LiesDown(int head, float land, float way)
        {
            if (head < 0) return;
            Held(head, land - 0.62f);
            float up = head == Sly ? 1.4f : 0, turn = Around(way * 0.5f);
            // The roots of the necks spread first, then they bow, then the heads go up, the middle one before the others.
            float late = head == Sly ? 0 : head == Fierce ? 0.06f : 0.11f, side = 1 - head, held = Clock < _liesTill[head] ? land - 0.6f : Clock;
            if (land - held > 0.8f)
            {
                K(head, held + (land - held) * 0.28f, P(turn + side * 14, 3.0f, 4.6f + up, -14, 4, roll: side * 10, turn: turn), laid: false);
                K(head, land - 0.62f + late, P(turn + side * 10, 3.4f, 6.4f + up, 6, 8, turn: turn), laid: false);
            }
            K(head, land - 0.4f + late, P(turn, 2.6f, 7.9f + up, 26, 18, turn: turn), Ease.Out, laid: false);
            K(head, land - 0.17f, P(turn, 1.7f, 8.8f + up, 46, 36, turn: turn), laid: false);
            K(head, land - 0.06f, P(way * 0.85f, 6.6f, 5.2f, 10, 46, turn: way * 0.1f), Ease.In);
            K(head, land, P(way, LiesFar, LiesUp, -6, 40, pin: 1), Ease.Line);
            // As far as it goes, and back by a little.
            K(head, land + 0.09f, P(way, LiesFar - 0.45f, LiesUp + 0.65f, 0, 22, pin: 1), Ease.Out);
            K(head, land + 0.2f, P(way, LiesFar, LiesUp + 0.05f, -4, 12, pin: 1), Ease.In);
            Settles(head, land, way);
            _shocks.Add((land, 1.6f));
            if (_nth > 0) return;
            if (land - Clock > 0.9f) K(Soon(land, 0.35f), B((HydraJoint.Up, -0.7f), (HydraJoint.Pitch, -2), (HydraJoint.Breath, 4)));
            K(land - 0.3f, B((HydraJoint.Up, 0.2f), (HydraJoint.Pitch, 9), (HydraJoint.Breath, 3), (HydraJoint.TailLift, -6)), Ease.Out);
            K(land, B((HydraJoint.Up, -0.8f), (HydraJoint.Pitch, -3), (HydraJoint.TailLift, 24)), Ease.In);
            K(land + 0.5f, B((HydraJoint.Up, -0.5f)), after: true);
            K(land + 1.2f, BodyRest, after: true);
        }

        // It lies there, breathing, till it is told of something else; then up.
        void Settles(int head, float land, float way)
        {
            _lies[head] = way + _heading;
            _liesTill[head] = land + LiesFor;
            K(head, land + 0.9f, P(way, LiesFar, LiesUp + 0.1f, -5, 6, pin: 1), after: true);
            K(head, land + LiesFor, P(way, LiesFar, LiesUp, -3, 10, pin: 1), after: true);
            Back(head, land + LiesFor + 0.6f);
        }

        // Where a neck lies it stays up to that moment, whatever it is told of next.
        void Held(int head, float till)
        {
            if (Clock < _liesTill[head] && till > Clock + 0.02f) K(head, till, P(Around(_lies[head] - _heading), LiesFar, LiesUp, -4, 8, pin: 1));
        }

        // Dragged round over the lake as it lies, by as much again as the middle of what it passes over is off from it.
        void Drags(int head, float land, float way)
        {
            if (head < 0) return;
            float from = Clock < _liesTill[head] ? Around(_lies[head] - _heading) : way, by = Around(way - from);
            // They go one after another; the last of them has it all to do at once.
            float late = 0.05f * _nth;
            Held(head, land - 0.34f + late);
            K(head, land - 0.14f + late, P(from - 0.24f * by, LiesFar - 0.6f, LiesUp + 0.5f, -10, 4, turn: -by, pin: 1), Ease.Out);
            K(head, land + 0.1f + late, P(from + 2 * by, LiesFar, LiesUp, -8, 34, turn: 0.6f * by, pin: 1), Ease.In);
            K(head, land + 0.2f + late, P(from + 2.14f * by, LiesFar - 0.2f, LiesUp + 0.35f, -6, 20, turn: 0.2f * by, pin: 1), Ease.Out);
            K(head, land + 0.38f + late, P(from + 2 * by, LiesFar, LiesUp + 0.1f, -4, 10, pin: 1));
            Settles(head, land, from + 2 * by);
            if (_nth > 0) return;
            float side = MathF.Sign(by);
            K(land - 0.2f, B((HydraJoint.Up, -0.5f), (HydraJoint.Roll, 7 * side), (HydraJoint.Bend, -10 * side), (HydraJoint.TailRoot, -26 * side)));
            K(land + 0.1f, B((HydraJoint.Up, -0.7f), (HydraJoint.Roll, -8 * side), (HydraJoint.Bend, 14 * side), (HydraJoint.TailRoot, 34 * side)), Ease.In);
            K(land + 0.9f, BodyRest, after: true);
        }

        // One neck is let fall; the others are drawn up as high as they go and wait there, their throats filling.
        void Alone(float land, float way)
        {
            int lone = Standing(0);
            LiesDown(lone, land, way);
            for (int i = 0; i < 3; i++)
            {
                if (i == lone || _gone[i]) continue;
                float side = 1 - i;
                Held(i, land - 0.75f);
                K(i, land - 0.3f + 0.1f * i, H(2.6f, side * 2.8f, i == Sly ? 9.4f : 7.8f, 20, side * 22, 8, 0.3f), Ease.Out, laid: false);
                K(i, land + 0.6f + 0.1f * i, H(2.4f, side * 2.9f, i == Sly ? 9.0f : 7.4f, 28, side * 24, 14, 0.6f), laid: false);
                K(i, land + 1.4f, H(2.0f, side * 2.9f, i == Sly ? 9.8f : 8.3f, 40, side * 26, 40, 1), laid: false);
            }
        }

        // Low on the lake, its tail drives the water round.
        void Whirls(float land, int run)
        {
            float side = run % 2 == 0 ? 1 : -1;
            K(land - 0.6f, B((HydraJoint.Up, -0.6f), (HydraJoint.Breath, 4), (HydraJoint.TailRoot, -34 * side), (HydraJoint.TailCurl, 50 * side), (HydraJoint.Roll, 4 * side)));
            K(land - 0.12f, B((HydraJoint.Up, -0.8f), (HydraJoint.Breath, 5), (HydraJoint.TailRoot, -40 * side), (HydraJoint.TailCurl, 60 * side), (HydraJoint.Roll, 5 * side)));
            K(land + 0.1f, B((HydraJoint.Up, -0.3f), (HydraJoint.TailRoot, 40 * side), (HydraJoint.TailLift, 10), (HydraJoint.Bend, 10 * side), (HydraJoint.Roll, -6 * side)), Ease.In);
            K(land + 0.8f, BodyRest, after: true);
        }

        // Between the great blows one head shakes the water from its jaws: it is only a little of what it does.
        void Drips(float land, int run)
        {
            int head = Standing(run + 1);
            if (head < 0 || _heads[head].Busy && _heads[head].Keys[_heads[head].Keys.Count - 1].At > land + 0.4f) return;
            float side = 1 - head;
            var from = Rests[head];
            K(head, land - 0.16f, With(from, (Up, from[Up] + 0.9f), (Ahead, from[Ahead] - 0.6f), (Pitch, 14), (Jaw, 10), (Water, 0.7f), (Yaw, side * 40 + 20)), after: true, laid: false);
            K(head, land, With(from, (Up, from[Up] - 0.6f), (Ahead, from[Ahead] + 0.9f), (Pitch, -22), (Jaw, 44), (Water, 1), (Yaw, side * 40 - 24)), Ease.In, true, false);
            Back(head, land + 0.6f);
        }

        // The end of the tide: up on its hind legs with every neck but the one that lies there thrown back, and down.
        void Ends(float land)
        {
            var up = Feet(Feet(B((HydraJoint.Up, 0.5f), (HydraJoint.Pitch, 25), (HydraJoint.Ahead, -0.7f), (HydraJoint.TailLift, -10), (HydraJoint.TailOn, 50), (HydraJoint.Breath, 4)), 0, -0.2f, 0.15f, 2.0f), 1, -0.2f, -0.15f, 1.7f);
            K(Soon(land, 0.45f), B((HydraJoint.Up, -0.6f), (HydraJoint.Breath, 3)));
            // Lower than ever, all of it drawn in; then up.
            K(land - 0.62f, B((HydraJoint.Up, -1.0f), (HydraJoint.Pitch, -5), (HydraJoint.Breath, 5), (HydraJoint.TailOn, 70)));
            K(land - 0.36f, up, Ease.Out);
            K(land - 0.18f, With(up, ((int)HydraJoint.Pitch, 28)));
            K(land, B((HydraJoint.Up, -0.8f), (HydraJoint.Pitch, -8), (HydraJoint.Ahead, 0.4f), (HydraJoint.TailLift, 30)), Ease.In);
            K(land + 0.14f, B((HydraJoint.Up, -0.7f), (HydraJoint.Pitch, -6), (HydraJoint.Ahead, 0.4f), (HydraJoint.TailLift, 22)));
            // It has nothing left.
            K(land + 0.7f, B((HydraJoint.Up, -0.85f), (HydraJoint.Pitch, -5), (HydraJoint.Roll, 3)), after: true);
            K(land + 1.2f, B((HydraJoint.Up, -0.5f), (HydraJoint.Pitch, -2)), after: true);
            K(land + 1.8f, BodyRest, after: true);
            int lone = Standing(0);
            for (int i = 0; i < 3; i++)
            {
                if (i == lone) continue;
                float side = 1 - i, late = 0.05f * i, way = side * 74;
                K(i, land - 0.58f, H(2.9f, side * 2.3f, i == Sly ? 7.0f : 5.4f, -18, side * 14, 6, 0.8f), laid: false);
                K(i, land - 0.32f + late * 0.6f, H(1.7f, side * 2.8f, i == Sly ? 9.6f : 8.0f, 40, side * 24, 46, 1), laid: false);
                K(i, land - 0.17f, H(1.4f, side * 2.9f, i == Sly ? 9.9f : 8.3f, 48, side * 26, 54, 1), laid: false);
                K(i, land, P(way, 7.0f, i == Sly ? 2.4f : 1.9f, -18, 54, 1), Ease.In, laid: false);
                K(i, land + 0.14f, P(way + side * 3, 7.2f, i == Sly ? 2.3f : 1.8f, -16, 54, 1), laid: false);
                K(i, land + 0.45f + late, P(way + side * 8, 6.8f, i == Sly ? 2.6f : 2.0f, -12, 40, 0.6f), after: true, laid: false);
                K(i, land + 1.0f + late, With(Rests[i], (Up, Rests[i][Up] - 2.6f), (Ahead, Rests[i][Ahead] + 0.6f), (Pitch, -20), (Jaw, 22), (Roll, side * 8)), after: true, laid: false);
                // The middle one is the last to find itself.
                Back(i, land + (i == Sly ? 2.0f : 1.6f));
            }
            _shocks.Add((land, 5));
        }
    }
}
