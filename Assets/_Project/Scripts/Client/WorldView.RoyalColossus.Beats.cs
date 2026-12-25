using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The royal colossus's beats (Docs/BossRework.md 4.4, Docs/BossPersonality.md): a clock that is never out by a
    // hair. Whatever falls is seen to be drawn there by a part of it: a hand that stands on one number and jumps to the
    // next, wheels that run in one another round it, a great pendulum hung from the wall, a cog let down on a chain. What
    // stopped time holds is of ice with the number it will fall by, and turns gold as it is let go. The numbers a toll
    // spares are lit. The pictures are Art/ColossusArt.Beats.cs, played by the list the devourer's are (WhalePut). ----
    sealed partial class WorldView
    {
        // A held blow fills over its last moments only, once time goes on for it (seconds).
        const float ReleaseShows = 0.75f;
        // Over the marks, and the numbers over everything on them; the face on the floor, under those who stand on it.
        const int ClockHandOrder = DarkOrder + 11, ClockNumberOrder = DarkOrder + 13, ClockHaloOrder = 27, WheelOrder = 29;

        sealed class ClockMark
        {
            public float Lands;
            public Vector3 At;
            // The arm of its body that strikes it (0 the hour's, 1 the minute's), or -1, and where to.
            public int Hand = -1;
            public float Angle;
            public readonly List<WhaleFx> Fx = new List<WhaleFx>();
        }

        // The marks on the floor now, and where each wheel last stood, by its beat.
        readonly Dictionary<int, ClockMark> _clockMarks = new Dictionary<int, ClockMark>();
        readonly HashSet<int> _clockUp = new HashSet<int>();
        readonly List<int> _clockLost = new List<int>();
        readonly List<(int Beat, Vector3 At, float Lands)> _wheels = new List<(int, Vector3, float)>();
        // When its beats land, in order, and of which attack they are: its body strikes with each.
        readonly List<float> _clockStrikes = new List<float>();
        string _clockAttack;
        // Where a hand it swings from number to number last stood, by its beat.
        readonly List<(int Beat, float Angle, float Lands)> _clockStands = new List<(int, float, float)>();
        // Which of its arms swings which: when the next number is struck and where, and how long the arm keeps to it.
        readonly (float Lands, float Angle)[] _clockAims = new (float, float)[2];
        readonly float[] _clockAimed = new float[2];
        // The face over the hall now; it goes with the attack it stands for.
        readonly List<WhaleFx> _clockHalo = new List<WhaleFx>();
        // How often its bell has tolled, and when it last did; how far round its floor's numbers have run back.
        int _clockTolls, _clockShift;
        float _clockTollAt = -10, _clockShiftAt = -10;
        // When a toll that spares a number lands, by the plate.
        readonly float[] _clockSpared = new float[World.DialPlates];
        // A hand's jump from one number to the next (seconds).
        const float HandLeaps = 0.16f;
        // Time stands until then; how deep the grey goes.
        float _clockHeldUntil = -1, _clockDepth, _clockHaloAt = -10;
        readonly Dictionary<Sound, float> _clockHeard = new Dictionary<Sound, float>();

        // For the playtests: numbers hung over held marks, hands swung from number to number, wheels rolled and let down,
        // swings of the pendulum and meetings of the hands.
        public int NumbersHung => WhaleShown("clock-number");
        public int HandsHung => WhaleShown("clock-hand");
        public int WheelsRolled => WhaleShown("clock-wheel");
        public int WoundBackSeen { get; private set; }
        public int MeetingsSeen { get; private set; }

        BossBeat ColossusBeat(HazardState hazard) => hazard.Beat != 0 && BlowOf(hazard).Boss == ColossusId ? BeatOf(hazard) : null;

        // Laid while time stands, to fall in its turn.
        bool HeldByTime(HazardState hazard) => ColossusBeat(hazard) is BossBeat beat && World.IsStill(beat);

        static float ReleasedProgress(HazardState hazard, float progress) =>
            Mathf.Clamp01(1 - (1 - progress) * hazard.Duration / World.TicksPerSecond / ReleaseShows);

        void ClockHear(Sound sound, Vector3 at, float volume, float apart = 0.08f)
        {
            if (_clockHeard.TryGetValue(sound, out float last) && Time.time - last < apart && Time.time >= last) return;
            _clockHeard[sound] = Time.time;
            Hear(sound, at, volume);
        }

        static Sprite NeedleOf(float tiles, ClockStuff stuff)
        {
            int length = Mathf.Clamp(Mathf.RoundToInt(tiles * 2) * (TileArt.Size / 2), 48, 26 * TileArt.Size);
            return Sprites.Get($"colossus/needle/{length}/{stuff}", () => ColossusArt.Needle(length, stuff), new Vector2(0, 0.5f));
        }

        static Sprite WheelOf(float tiles, ClockStuff stuff)
        {
            int radius = Mathf.RoundToInt(tiles * Ppu);
            return Sprites.Centered($"colossus/wheel/{radius}/{stuff}", () => ColossusArt.Wheel(radius, stuff));
        }

        // (The pictures' own mark is 0: they are called off below, not with the devourer's.)
        // A hand of the clock from the middle, standing on the number before a mark's and jumping onto its own as it lands.
        void SwingHand(HazardState hazard, ClockMark mark, BossBeat beat, float degrees, float tiles)
        {
            float every = Mathf.Max(0.3f, beat.Every), step = Mathf.Abs(beat.Spin), spin = _clockWay * beat.Spin;
            foreach (var one in _clockStands)
                if (one.Beat == hazard.Beat && Mathf.Abs(one.Lands + every - mark.Lands) < 0.15f && Mathf.Abs(Mathf.Abs(Mathf.DeltaAngle(one.Angle, degrees)) - step) < 5) spin = Mathf.DeltaAngle(one.Angle, degrees);
            _clockStands.Add((hazard.Beat, degrees, mark.Lands));
            var fx = WhalePut("clock-hand", 0, mark.Lands, -every - 0.02f, 0.12f, s => NeedleOf(tiles, ClockStuff.Gold), s => mark.At + new Vector3(0, 0.25f, 0), ClockHandOrder);
            fx.Turn = s => degrees - spin * (1 - Leap(s));
            fx.FadeIn = 0.1f;
            fx.FadeOut = 0.12f;
            mark.Fx.Add(fx);
        }

        // How far through its jump a hand is that lands at 0: still, then all at once, and a little past and back.
        static float Leap(float s)
        {
            if (s >= 0) return 1 + 0.12f * Mathf.Exp(-s * 30) * Mathf.Sin(s * 60);
            float t = Mathf.Clamp01(1 + s / HandLeaps);
            return t * t;
        }

        // The arms of its body go with the two hands it swings (its hour hand's beat and its minute hand's).
        void AimArms(float now)
        {
            for (int hand = 0; hand < 2; hand++)
            {
                if (_clockAttack != "arm_slam" || _clockAims[hand].Lands < now - 1 || now < _clockAims[hand].Lands - HandLeaps) continue;
                _colossusHands[hand] = Mathf.LerpAngle(_colossusHands[hand], _clockAims[hand].Angle, now >= _clockAims[hand].Lands ? 1 : Leap(now - _clockAims[hand].Lands));
                _clockAimed[hand] = now + 0.7f;
            }
            foreach (var mark in _clockMarks.Values)
                if (mark.Hand >= 0 && mark.Lands > now)
                {
                    ref var aim = ref _clockAims[mark.Hand];
                    // The next to land, and of the two that land together the one nearer the arm.
                    if (aim.Lands <= now || mark.Lands < aim.Lands - 0.05f || mark.Lands < aim.Lands + 0.05f && Mathf.Abs(Mathf.DeltaAngle(_colossusHands[mark.Hand], mark.Angle)) < Mathf.Abs(Mathf.DeltaAngle(_colossusHands[mark.Hand], aim.Angle)) - 1)
                        aim = (mark.Lands, mark.Angle);
                }
        }

        // The great pendulum, hung from the wall where its wedge begins: let go on one side, through the wedge as it
        // lands, up the other side and gone. The next swings the other way.
        void SwingPendulum(ClockMark mark, float degrees)
        {
            const float far = 52, half = 0.62f, bob = 17;
            float side = (_pendulums++ & 1) == 0 ? 1 : -1;
            int length = Mathf.RoundToInt(bob * Ppu) + ColossusArt.BobHalf + 6;
            var fx = WhalePut("clock-pendulum", 0, mark.Lands, -half - 0.12f, half, s => Sprites.Get("colossus/pendulum", () => ColossusArt.Pendulum(length), new Vector2(0, 0.5f)), s => mark.At, ClockHandOrder);
            fx.Turn = s => degrees + side * far * Mathf.Sin(Mathf.Clamp(s / half, -1, 1) * Mathf.PI / 2);
            fx.FadeIn = 0.15f;
            fx.FadeOut = 0.25f;
            mark.Fx.Add(fx);
        }

        int _pendulums;

        // A cog as wide as its mark, held up under the roof while time stands and let down on it when its turn comes.
        void HangCog(ClockMark mark, float size)
        {
            float Fallen(float s) => Mathf.Pow(Mathf.Clamp01(1 + s / ReleaseShows), 2.4f);
            var fx = WhalePut("clock-cog", 0, mark.Lands, Time.time - mark.Lands, 0.3f, s => WheelOf(size, s < -ReleaseShows ? ClockStuff.Ice : ClockStuff.Gold), s => mark.At + new Vector3(0, 1.6f * (1 - Fallen(s)), 0), ClockHandOrder);
            fx.Scale = s => 0.32f + 0.68f * Fallen(s);
            fx.Turn = s => s < -ReleaseShows ? 0 : -90 * Mathf.Clamp01(1 + s / ReleaseShows);
            fx.FadeIn = 0.25f;
            fx.FadeOut = 0.3f;
            fx.Tint = new Color(1, 1, 1, 0.85f);
            mark.Fx.Add(fx);
        }

        // How often its bell has tolled now, over its head.
        void CountToll()
        {
            if (Time.time - _clockTollAt < 0.1f && Time.time >= _clockTollAt) return;
            _clockTolls = Time.time - _clockTollAt > 2.5f || Time.time < _clockTollAt ? 1 : _clockTolls + 1;
            _clockTollAt = Time.time;
            int number = _clockTolls;
            var at = new Vector3(_clockMiddle.X, _clockMiddle.Y + 6.4f, 0);
            var fx = WhalePut("clock-toll", 0, Time.time, 0, 0.6f, s => Sprites.Centered($"colossus/number/{number}/True", () => ColossusArt.Number(number, ClockStuff.Gold)), s => at, WhaleOverOrder);
            fx.Scale = s => 1.5f + 0.9f * Mathf.Exp(-s * 14);
            fx.FadeOut = 0.12f;
            // Every seam of it lets off steam.
            for (int side = -1; side <= 1; side += 2)
                Chips(new Vector3(_clockMiddle.X + side * 1.9f, _clockMiddle.Y + 3.4f, 0), new Vector3(side, 0.8f, 0), FxRamp.Mist, 4, 30, 50);
        }

        // A number a toll will spare: its plate lit until then, and a face closing on it over the last beat.
        void SpareNumber(ClockMark mark, Vector3 way, float every)
        {
            int plate = World.HourAt(new Vec2(way.x, way.y)) % World.DialPlates;
            if (_clockSpared[plate] < Time.time || mark.Lands < _clockSpared[plate]) _clockSpared[plate] = mark.Lands;
            var spot = World.DialSpot(_clockMiddle, plate);
            var at = new Vector3(spot.X, spot.Y, 0);
            var fx = WhalePut("clock-spared", 0, mark.Lands, -Mathf.Max(0.5f, every), 0.1f, s => Sprites.Centered("colossus/spared", () => ColossusArt.Halo(40, ClockStuff.Gold)), s => at, ClockNumberOrder);
            fx.Scale = s => 1 + 0.9f * Mathf.Clamp01(-s / Mathf.Max(0.5f, every));
            fx.FadeIn = 0.1f;
            fx.FadeOut = 0.1f;
            mark.Fx.Add(fx);
        }

        void HangNumber(ClockMark mark, Vector3 at, int number)
        {
            float shown = Time.time - mark.Lands;
            var fx = WhalePut("clock-number", 0, mark.Lands, shown, 0.02f, s => Sprites.Centered($"colossus/number/{number}/{s >= -ReleaseShows}", () => ColossusArt.Number(number, s >= -ReleaseShows ? ClockStuff.Gold : ClockStuff.Ice)), s => at, ClockNumberOrder);
            fx.Scale = s => s < shown + 0.12f ? 1.5f : s >= -ReleaseShows ? 1.4f : 1;
            fx.FadeOut = 0.02f;
            mark.Fx.Add(fx);
        }

        // Each mark of its the first time it is seen, and those called off before they fell.
        void WatchClockMarks()
        {
            _clockUp.Clear();
            if (_clockShown)
                foreach (var view in _client.Hazards())
                {
                    var hazard = view.State;
                    if (hazard.FromMonster || hazard.Shape == HazardShape.Sweep || hazard.Shape == HazardShape.Belt || BlowOf(hazard).Boss != ColossusId) continue;
                    _clockUp.Add(hazard.Id);
                    if (_clockMarks.ContainsKey(hazard.Id)) continue;
                    var mark = new ClockMark { At = new Vector3(hazard.Position.X, hazard.Position.Y, 0), Lands = Time.time + hazard.Duration * (1 - view.Progress) / World.TicksPerSecond };
                    _clockMarks[hazard.Id] = mark;
                    ClockLaid(hazard, mark);
                }
            _clockLost.Clear();
            foreach (var pair in _clockMarks) if (!_clockUp.Contains(pair.Key)) _clockLost.Add(pair.Key);
            foreach (int id in _clockLost)
            {
                var mark = _clockMarks[id];
                _clockMarks.Remove(id);
                if (Time.time > mark.Lands - 0.15f) continue;
                // Called off (it was brought down, or its body broken off): gone at once.
                foreach (var fx in mark.Fx) fx.To = Mathf.Min(fx.To, Time.time - fx.Lands + 0.2f);
                _clockStrikes.RemoveAll(at => at > Time.time);
                _clockHeldUntil = Mathf.Min(_clockHeldUntil, Time.time);
                foreach (var fx in _clockHalo) fx.To = Mathf.Min(fx.To, Time.time - fx.Lands + 0.3f);
                _clockHalo.Clear();
                for (int hour = 0; hour < _clockSpared.Length; hour++) _clockSpared[hour] = Mathf.Min(_clockSpared[hour], Time.time);
            }
            _clockStands.RemoveAll(w => w.Lands < Time.time - 2);
            _wheels.RemoveAll(w => w.Lands < Time.time - 2);
            _clockStrikes.RemoveAll(at => at < Time.time - 3);
        }

        void ClockLaid(HazardState hazard, ClockMark mark)
        {
            var (_, attack) = BlowOf(hazard);
            float degrees = hazard.Direction.Angle * Mathf.Rad2Deg;
            var way = WayOf(degrees);
            var beat = ColossusBeat(hazard);
            if (beat == null)
            {
                // The hour's hand and the minute's meeting: both of them drawn back over the wedge they will clap shut on.
                if (hazard.Shape != HazardShape.Cone) return;
                MeetingsSeen++;
                for (int side = -1; side <= 1; side += 2)
                {
                    float from = degrees + side * hazard.Width / 2, to = degrees;
                    float shown = Time.time - mark.Lands;
                    var fx = WhalePut("clock-meet", 0, mark.Lands, shown, 0.4f, s => NeedleOf(World.ClockReach - 1, ClockStuff.Gold), s => mark.At + new Vector3(0, 0.2f, 0), ClockHandOrder);
                    fx.Turn = s => Mathf.Lerp(from, to, Mathf.Pow(Mathf.Clamp01(1 - s / shown), 4));
                    fx.FadeIn = 0.2f;
                    fx.FadeOut = 0.3f;
                    mark.Fx.Add(fx);
                }
                ClockHear(Sound.ColossusHand, mark.At, 0.8f);
                return;
            }
            if (_clockAttack != attack)
            {
                _clockAttack = attack;
                _clockStrikes.Clear();
            }
            if (!_clockStrikes.Any(at => Mathf.Abs(at - mark.Lands) < 0.06f))
            {
                _clockStrikes.Add(mark.Lands);
                _clockStrikes.Sort();
            }
            if (attack == "wind_back")
            {
                WoundBackSeen++;
                if (Time.time - _clockHaloAt > 9) ClockHalo(ClockStuff.Aged, beat.Every, mark.Lands);
                SwingPendulum(mark, degrees);
                return;
            }
            if (World.IsStill(beat))
            {
                float first = beat.Tell;
                int number = 1 + Mathf.RoundToInt(Mathf.Max(0, hazard.Duration / (float)World.TicksPerSecond - first) / Mathf.Max(0.05f, beat.Every));
                float until = Time.time + first - World.StillEnds;
                if (until > _clockHeldUntil)
                {
                    _clockHeldUntil = until;
                    _clockDepth = 1;
                    if (Time.time - _clockHaloAt > 3) ClockHalo(ClockStuff.Ice, first, Time.time + first);
                }
                HangCog(mark, hazard.Size);
                HangNumber(mark, mark.At + new Vector3(0, 0.2f, 0), number);
                return;
            }
            switch (attack)
            {
                case "cog_shot":
                    RollWheel(hazard, mark, _clockWay * beat.Spin, beat.Every, ClockStuff.Gold);
                    break;
                case "arm_slam" when beat.Id == "fist":
                    FallingFist(hazard, mark);
                    break;
                case "arm_slam":
                    mark.Hand = beat.Id == "hour" ? 0 : 1;
                    mark.Angle = degrees;
                    SwingHand(hazard, mark, beat, degrees, mark.Hand == 0 ? 9 : World.ClockReach - 0.5f);
                    break;
                case "hour_bell" when beat.Id == "mark":
                    SwingHand(hazard, mark, beat, degrees, World.ClockReach - 0.5f);
                    break;
                // Its last toll: all but the numbers to either side of its two wedges.
                case "hour_bell" when hazard.Shape == HazardShape.Cone:
                    SpareNumber(mark, WayOf(degrees + 90), 1);
                    break;
                case "noon_bell" when hazard.Shape == HazardShape.Cone:
                    SpareNumber(mark, -way, beat.Every);
                    break;
                case "noon_bell" when hazard.Shape == HazardShape.Line:
                case "time_stop" when hazard.Shape == HazardShape.Line:
                    ThrowHand(hazard, mark, degrees);
                    break;
            }
        }

        // A wheel as wide as its mark, rolled there round the middle from where the one before it fell; the first thrown
        // out of its chest. Those on the near ring turn against those on the far one, tooth in tooth.
        void RollWheel(HazardState hazard, ClockMark mark, float spin, float every, ClockStuff stuff)
        {
            var hub = new Vector3(_clockMiddle.X, _clockMiddle.Y, 0);
            var arm = mark.At - hub;
            float reach = arm.magnitude, angle = Mathf.Atan2(arm.y, arm.x) * Mathf.Rad2Deg;
            var before = hub + WayOf(angle - spin) * reach;
            bool rolled = spin != 0 && _wheels.Any(w => w.Beat == hazard.Beat && Mathf.Abs(w.Lands + every - mark.Lands) < 0.15f && (w.At - before).sqrMagnitude < 1);
            _wheels.Add((hazard.Beat, mark.At, mark.Lands));
            float come = rolled ? every : 0.5f;
            // As far as a wheel of its size turns going that way.
            float turned = (rolled ? spin * reach : reach * 57) / Mathf.Max(0.5f, hazard.Size);
            float size = hazard.Size;
            var fx = WhalePut("clock-wheel", 0, mark.Lands, -come, rolled ? 0.3f : 0.3f, s => WheelOf(size, stuff), s =>
            {
                float t = Mathf.Clamp01(1 + s / come);
                if (spin == 0) return mark.At + new Vector3(0, 5 * (1 - t) * (1 - t), 0);
                return rolled ? hub + WayOf(angle - spin * (1 - t)) * reach : Vector3.Lerp(hub + new Vector3(0, 2.4f, 0), mark.At, t);
            }, WheelOrder);
            fx.Turn = s => -turned * Mathf.Clamp01(1 + s / come);
            if (!rolled) fx.Scale = s => Mathf.Lerp(0.3f, 1, Mathf.Clamp01(1 + s / come));
            // One that rolls on is taken over by the next: it goes at once.
            fx.FadeOut = 0.25f;
            mark.Fx.Add(fx);
        }

        // The hour's hand come down on end where its fist strikes, standing in the floor a while.
        void FallingFist(HazardState hazard, ClockMark mark)
        {
            var fx = WhalePut("clock-fist", 0, mark.Lands, -0.3f, 1.3f, s => NeedleOf(6.5f, ClockStuff.Gold), s =>
                mark.At + new Vector3(0, 6.2f + (s < 0 ? 60 * s * s : 0), 0), WhaleOverOrder);
            fx.Turn = s => -90 + (s > 0 && s < 0.25f ? Mathf.Sin(s * 70) * 3 * (1 - s * 4) : 0);
            fx.FadeOut = 0.4f;
            mark.Fx.Add(fx);
        }

        // The face over the hall. Ice: running down to a stop as time is held, and thrown open as it is let go. Of old
        // bronze: jumping backwards a number at each of its beats, for as long as it is wound back.
        void ClockHalo(ClockStuff stuff, float held, float lands)
        {
            _clockHaloAt = Time.time;
            _clockHalo.Clear();
            var at = new Vector3(_clockMiddle.X, _clockMiddle.Y, 0);
            const int half = 108;
            bool back = stuff == ClockStuff.Aged;
            float grown = World.ClockReach * Ppu / half, from = Time.time - lands;
            float last = back ? held * 9.5f : 0.35f;
            // How far its hands have run (numbers of the face, counterclockwise).
            float Run(float s)
            {
                if (Settings.ReduceMotion) return 0;
                if (!back)
                {
                    // Clockwise, slower and slower, still by half way.
                    float run = Mathf.Clamp01((s - from) / Mathf.Max(0.3f, held * 0.45f));
                    return -5 * (1 - (1 - run) * (1 - run));
                }
                float beats = s / held, whole = Mathf.Ceil(beats);
                return whole - 1 + Leap((beats - whole) * held);
            }
            var fx = WhalePut("clock-halo", 0, lands, from, last, s => Sprites.Centered($"colossus/halo/{stuff}", () => ColossusArt.Halo(half, stuff)), s => at, ClockHaloOrder);
            fx.FadeIn = 0.3f;
            fx.FadeOut = back ? 0.6f : 0.35f;
            fx.Scale = s => !back && s > 0 ? grown * (1 + s * 0.8f) : grown;
            fx.Turn = s => 30 * Run(s);
            _clockHalo.Add(fx);
            for (int hand = 0; hand < 2; hand++)
            {
                float reach = hand == 0 ? 7 : 11, start = 40 + 130 * hand, rate = hand == 0 ? 30 : back ? 60 : 100;
                var needle = WhalePut("clock-halo-hand", 0, lands, from, last, s => NeedleOf(reach, stuff), s => at, ClockHaloOrder + 1);
                needle.FadeIn = 0.3f;
                needle.FadeOut = 0.35f;
                needle.Tint = new Color(1, 1, 1, 0.55f);
                needle.Turn = s => start + rate * Run(s);
                _clockHalo.Add(needle);
            }
        }

        // The stroke its body is at while its beats fall: the frame of its blow, or -1 with none about.
        int ClockStroke(ColossusPose blow)
        {
            float last = -1;
            bool more = false;
            foreach (float at in _clockStrikes)
                if (at <= Time.time) last = at;
                else more = true;
            if (last < 0 || !more && Time.time - last > ColossusArt.LengthOf(blow)) return -1;
            int frames = ColossusArt.FramesOf(blow), frame = ColossusArt.StrikeFrame(blow) + Mathf.FloorToInt((Time.time - last) / ColossusArt.FrameSeconds(blow));
            // Its last frames bring it to rest: not while another is to come.
            if (more) return Mathf.Min(frame, Mathf.Min(frames - 1, ColossusArt.StrikeFrame(blow) + 5));
            return frame < frames ? frame : -1;
        }

        // ---- Where its blows land; false for anyone else's. ----

        bool ColossusLanded(HazardState hazard)
        {
            var (boss, id) = BlowOf(hazard);
            if (boss != ColossusId) return false;
            var beat = ColossusBeat(hazard);
            var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
            var way = WayOf(hazard.Direction.Angle * Mathf.Rad2Deg);
            var c = new BossContext { Ramp = FxRamp.Gold, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu, Width = hazard.Width * Ppu, Seed = hazard.Id };
            void Shake(float most, float stop = 0)
            {
                if (!Settings.ScreenShake) return;
                _shake = Mathf.Max(_shake, most);
                if (stop > 0 && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, stop);
            }
            // Pillars of its light along a line from the root of a way.
            void Pillars(Vector3 root, float first, float apart, int count, float size, FxRamp ramp)
            {
                for (int i = 0; i < count; i++)
                    AddBossFx(BossFx.Column, root + way * (first + apart * i), new BossContext { Ramp = ramp, Size = size * Ppu, Seed = hazard.Id * 7 + i, Big = i == 0 }, -0.03f * i);
            }
            // Sparks scraped off the floor along a hand of its, thrown the way it was going, and steam at its point.
            void Scraped(float first, float apart, int count, float side)
            {
                var going = new Vector3(-way.y, way.x, 0) * side;
                for (int i = 0; i < count; i++) Chips(at + way * (first + apart * i), going, i == count - 1 ? FxRamp.Mist : FxRamp.Gold, 4, 34, 40);
            }
            void Tock(float volume) => ClockHear(_clockTock ? Sound.ColossusTick : Sound.ColossusTock, at + way * 6, volume);
            if (id == "wind_back")
            {
                // The weight goes through it: dust off the floor under it, thrown to the side it swings to.
                BlastLanded(hazard, FxRamp.Dust, sparks: false, chunks: false, light: false, wave: false);
                var under = at + way * 17;
                float side = (_pendulums & 1) == 0 ? -1 : 1;
                Scraped(7, 3.3f, 5, side);
                Chips(under, new Vector3(-way.y, way.x, 0) * side, FxRamp.Dust, 8, 44, 50);
                Shockwave(under, 3.4f, ColossusGold);
                _clockShift++;
                _clockShiftAt = Time.time;
                Shake(0.18f, 0.03f);
                ClockHear(Sound.ColossusHand, under, 0.7f);
                Tock(1);
                return true;
            }
            if (beat == null)
            {
                if (hazard.Shape != HazardShape.Cone) return false;
                // The two hands clapped together.
                BlastLanded(hazard, FxRamp.Gold, sparks: false, light: false);
                Pillars(at, 3.5f, 3, 3, 1.1f, FxRamp.Gold);
                Cracks(at + way * 6, 4, 6);
                AddFlash(at + way * 7, 2.4f, ColossusBright, FlashKind.Impact);
                Shake(0.28f, 0.05f);
                ClockHear(Sound.ColossusHeld, at, 1);
                return true;
            }
            switch (id)
            {
                case "hour_bell" when hazard.Shape == HazardShape.Ring:
                    // The bell in its chest: the ring of the floor it shakes, and a ring of gold running over it.
                    BlastLanded(hazard, FxRamp.Gold, sparks: false, chunks: false, light: false, wave: false);
                    c.Inner = hazard.Width * Ppu;
                    c.Ramp = FxRamp.Dust;
                    AddBossFx(BossFx.Rumble, at, c);
                    Shockwave(at, hazard.Size, ColossusGold, bold: true);
                    AddFlash(at + new Vector3(0, 2.4f, 0), 2.4f, ColossusBright, FlashKind.Ring);
                    CountToll();
                    Shake(0.22f, 0.05f);
                    ClockHear(Sound.ColossusBell, at, 1);
                    return true;
                case "hour_bell" when beat.Id == "mark":
                    // The minute's hand onto its number.
                    BlastLanded(hazard, FxRamp.Gold, sparks: false, chunks: false, light: false, wave: false);
                    Scraped(3.5f, 3, 4, _clockWay);
                    Shake(0.14f);
                    Tock(0.8f);
                    return true;
                case "hour_bell":
                    // The hour struck: the whole of it rings, and all of the floor but the numbers it spares.
                    BlastLanded(hazard, FxRamp.Gold, sparks: false, light: false);
                    Pillars(at, 3.5f, 3, 3, 1.1f, FxRamp.Gold);
                    CountToll();
                    Shockwave(at, hazard.Size, ColossusGold, bold: true);
                    Shake(0.34f, 0.08f);
                    ClockHear(Sound.ColossusNoon, at, 1, 0.3f);
                    ClockHear(Sound.ColossusBell, at, 1);
                    return true;
                case "arm_slam" when beat.Id == "fist":
                    BlastLanded(hazard, FxRamp.Dust, sparks: false, light: false);
                    c.Ramp = FxRamp.Dust;
                    c.Big = true;
                    AddBossFx(BossFx.Slam, at, c);
                    Cracks(at, hazard.Size, 8);
                    Chips(at, Vector3.up, FxRamp.Steel, 8, 30, 140);
                    Shockwave(at, hazard.Size * 1.6f, ColossusBright, bold: true);
                    Shake(0.34f, 0.08f);
                    ClockHear(Sound.ColossusSlam, at, 1);
                    return true;
                case "arm_slam":
                    // A hand brought round onto its number.
                    BlastLanded(hazard, FxRamp.Gold, sparks: false, chunks: false, light: false, wave: false);
                    Scraped(3, 3, beat.Id == "hour" ? 3 : 4, _clockWay * Mathf.Sign(beat.Spin));
                    AddFlash(at + way * (beat.Id == "hour" ? 9 : 12.5f), 1, ColossusBright, FlashKind.Impact);
                    Shake(0.16f, 0.02f);
                    Tock(1);
                    return true;
                case "cog_shot":
                    BlastLanded(hazard, FxRamp.Gold, sparks: false, light: false, wave: false);
                    Chips(at, Vector3.up, FxRamp.Steel, 5, 26, 300);
                    if (hazard.Size > 2.8f) Cracks(at, hazard.Size * 0.8f, 4);
                    Shake(0.14f);
                    ClockHear(Sound.ColossusCogs, at, 0.8f, 0.2f);
                    return true;
                case "noon_bell" when hazard.Shape == HazardShape.Cone:
                    // A toll that strikes all of the face but one number, whose light goes out with it.
                    BlastLanded(hazard, FxRamp.Gold, sparks: false, chunks: false, light: false, wave: false);
                    var plate = hazard.Position - hazard.Direction * World.DialPlateReach;
                    var spotAt = new Vector3(plate.X, plate.Y, 0);
                    CountToll();
                    Chips(spotAt, Vector3.up, FxRamp.Gold, 8, 26, 360);
                    CrackPlate(plate);
                    Shockwave(at, hazard.Size, ColossusGold, bold: true);
                    Shake(0.24f, 0.04f);
                    ClockHear(Sound.ColossusNoon, at, 0.9f, 0.3f);
                    Tock(1);
                    return true;
                case "noon_bell" when hazard.Shape == HazardShape.Line:
                case "time_stop" when hazard.Shape == HazardShape.Line:
                    ThrownHandLanded(hazard, at, way);
                    return true;
                case "noon_bell":
                    // The bell itself: struck about its own feet.
                    BlastLanded(hazard, FxRamp.Gold, sparks: false, light: false);
                    c.Ramp = FxRamp.Dust;
                    c.Inner = 0;
                    AddBossFx(BossFx.Rumble, at, c);
                    Shockwave(at, hazard.Size * 1.4f, ColossusGold, bold: true);
                    AddFlash(at + new Vector3(0, 2.4f, 0), 3, ColossusBright, FlashKind.Ring);
                    Shake(0.3f, 0.06f);
                    ClockHear(Sound.ColossusBell, at, 1);
                    return true;
                case "time_stop":
                    // A cog let down on the floor, or the bell in its own chest once time goes on.
                    BlastLanded(hazard, FxRamp.Gold, sparks: false, light: false, wave: beat.Id == "heart");
                    if (beat.Id != "heart")
                    {
                        Chips(at, Vector3.up, FxRamp.Steel, 8, 34, 300);
                        for (int k = 0; k < 4; k++) Chips(at + WayOf(45 + 90 * k) * hazard.Size * 0.8f, WayOf(45 + 90 * k), FxRamp.Mist, 2, 26, 40);
                        Cracks(at, hazard.Size * 0.7f, 5);
                    }
                    else CountToll();
                    Shake(0.24f, 0.03f);
                    ClockHear(beat.Id == "heart" ? Sound.ColossusBell : Sound.ColossusSlam, at, 0.8f);
                    Tock(1);
                    return true;
            }
            return false;
        }
    }
}
