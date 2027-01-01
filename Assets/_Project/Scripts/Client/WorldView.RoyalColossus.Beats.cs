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
            float At(float s) => degrees + side * far * Mathf.Sin(Mathf.Clamp(s / half, -1, 1) * Mathf.PI / 2);
            // What it was a moment ago, twice, cold and short-lived.
            for (int ghost = 1; ghost <= 2; ghost++)
            {
                float late = 0.055f * ghost, faint = 0.42f / ghost;
                var behind = WhalePut("clock-pendulum-ghost", 0, mark.Lands, -half + late, half - 0.1f, s => Sprites.Get("colossus/pendulum", () => ColossusArt.Pendulum(length), new Vector2(0, 0.5f)), s => mark.At, ClockHandOrder - 1);
                behind.Turn = s => At(s - late);
                behind.FadeIn = 0.2f;
                behind.FadeOut = 0.2f;
                behind.Tint = new Color(ClockTeal.r, ClockTeal.g, ClockTeal.b, faint);
                mark.Fx.Add(behind);
            }
            // Where its weight went over the floor it leaves a cold mark each tooth, and they go out from the last back to the
            // first: what it knocked loose runs the same way, back to where it lay.
            const int teeth = 7;
            for (int i = 0; i < teeth; i++)
            {
                float turn = -18 + 36f * i / (teeth - 1), went = half * Mathf.Asin(turn / far) / (Mathf.PI / 2), goes = half + 0.5f - 0.07f * i;
                var spot = mark.At + WayOf(degrees + side * turn) * bob;
                var trace = WhalePut("clock-trace", 0, mark.Lands, went, goes, s => Sprites.Centered("colossus/platerim", ColossusArt.PlateRim), s => spot, ClockHaloOrder + 2);
                trace.Scale = s => 1.15f;
                trace.FadeOut = 0.12f;
                trace.Tint = new Color(ClockTeal.r, ClockTeal.g, ClockTeal.b, 0.6f);
                mark.Fx.Add(trace);
                var aside = spot + WayOf(degrees + side * (turn + 90)) * 1.6f + WayOf(degrees) * ((i & 1) == 0 ? 0.9f : -0.9f);
                int kind = i % 3;
                var shard = WhalePut("clock-shard", 0, mark.Lands, went, goes + 0.1f, s => Sprites.Centered($"colossus/shard/{kind}", () => ColossusArt.Shard(kind)), s =>
                {
                    float gone = Mathf.Clamp01((s - went) / 0.16f), home = Mathf.Clamp01((s - went - 0.22f) / 0.3f);
                    return Vector3.Lerp(Vector3.Lerp(spot, aside, 1 - (1 - gone) * (1 - gone)), spot, home * home);
                }, ClockHandOrder);
                shard.FadeOut = 0.1f;
                mark.Fx.Add(shard);
            }
            _swings[mark] = side;
        }

        int _pendulums;
        // Which side each pendulum that has yet to fall comes from.
        readonly Dictionary<ClockMark, float> _swings = new Dictionary<ClockMark, float>();

        // A cog as wide as its mark, held up under the roof while time stands and let down on it when its turn comes.
        void HangCog(ClockMark mark, float size)
        {
            float Fallen(float s) => Mathf.Pow(Mathf.Clamp01(1 + s / ReleaseShows), 2.4f);
            int radius = Mathf.RoundToInt(size * Ppu);
            var fx = WhalePut("clock-cog", 0, mark.Lands, Time.time - mark.Lands, 0.12f, s => s < -ReleaseShows ? Sprites.Centered($"colossus/held/{radius}/0", () => ColossusArt.HeldWheel(radius, 0)) : WheelOf(size, ClockStuff.Gold), s => mark.At + new Vector3(0, 1.6f * (1 - Fallen(s)), 0), ClockHandOrder);
            fx.Scale = s => 0.32f + 0.68f * Fallen(s);
            fx.Turn = s => s < -ReleaseShows ? 0 : -90 * Mathf.Clamp01(1 + s / ReleaseShows);
            fx.FadeIn = 0.25f;
            fx.FadeOut = 0.12f;
            fx.Tint = new Color(1, 1, 1, 0.9f);
            // Let go: the ice it was in splits down the middle and the gold of it comes out of the gap.
            for (int side = -1; side <= 1; side += 2)
            {
                int half = side;
                var shell = WhalePut("clock-shell", 0, mark.Lands, -ReleaseShows, -ReleaseShows + 0.34f, s => Sprites.Centered($"colossus/held/{radius}/{half}", () => ColossusArt.HeldWheel(radius, half)), s =>
                    mark.At + new Vector3(half * 1.1f * Mathf.Clamp01((s + ReleaseShows) / 0.3f), 1.6f - 1.4f * Mathf.Pow(Mathf.Clamp01((s + ReleaseShows) / 0.34f), 2), 0), ClockHandOrder + 1);
                shell.Scale = s => 0.34f;
                shell.Turn = s => -half * 40 * Mathf.Clamp01((s + ReleaseShows) / 0.34f);
                shell.FadeOut = 0.14f;
                mark.Fx.Add(shell);
            }
            // The one light still going in its chest crosses to the axle of the one it lets go.
            var chest = ClockChest;
            var pass = WhalePut("clock-pass", 0, mark.Lands, -ReleaseShows - 0.24f, -ReleaseShows + 0.06f, s => Sprites.Centered("colossus/handlight/0", () => ColossusArt.HandLight(0)), s =>
                Vector3.Lerp(chest, mark.At + new Vector3(0, 1.6f, 0), Mathf.Clamp01((s + ReleaseShows + 0.24f) / 0.24f)), WhaleOverOrder);
            pass.Scale = s => 0.8f;
            pass.FadeOut = 0.06f;
            mark.Fx.Add(pass);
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
            // Its blows burn low: what they strike is light, the floor between is left to be read (ColossusStrike).
            void Lands(FxRamp ramp, bool chunks = false, float scars = 0.9f) => BlastLanded(hazard, ramp, sparks: false, chunks: chunks, light: false, wave: false, strength: ClockBurn, scars: scars);
            // The bell of its chest, one thing after another: a white point, a thin ring over the floor, and brass settling.
            void Rings(float far, bool big)
            {
                var chest = ClockChest;
                AddFlash(chest, big ? 1.6f : 0.8f, Color.white, FlashKind.Impact);
                ClockLater(0.05f, () => Shockwave(at, far, ColossusGold, bold: big));
                ClockLater(0.3f, () =>
                {
                    for (int i = 0; i < (big ? 10 : 6); i++)
                    {
                        var out0 = WayOf(hazard.Id * 17 + i * (big ? 36 : 60));
                        Chips(at + out0 * far * 0.55f + Vector3.up * 0.8f, Vector3.down, FxRamp.Gold, 1, 12, 40);
                    }
                });
            }
            void Tock(float volume) => ClockHear(_clockTock ? Sound.ColossusTick : Sound.ColossusTock, at + way * 6, volume);
            if (id == "wind_back")
            {
                // The weight goes through it: dust off the floor behind it, never over its front nor whoever stands by it.
                Lands(FxRamp.Dust, scars: 0.5f);
                var under = at + way * 17;
                float side = 1;
                foreach (var swing in _swings) if (Mathf.Abs(swing.Key.Lands - Time.time) < 0.3f) side = swing.Value;
                var back = new Vector3(way.y, -way.x, 0) * side;
                for (int i = 0; i < 4; i++) Chips(at + way * (9 + 4 * i) + back * 1.5f, back, FxRamp.Dust, 2, 22, 40);
                Chips(under + back * 1.2f, back, FxRamp.Dust, 4, 26, 50);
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
                Lands(FxRamp.Gold, chunks: true);
                Pillars(at, 3.5f, 3, 3, 0.8f, FxRamp.Gold);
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
                    Lands(FxRamp.Gold);
                    Rings(hazard.Size, false);
                    CountToll();
                    Shake(0.22f, 0.05f);
                    ClockHear(Sound.ColossusBell, at, 1);
                    return true;
                case "hour_bell" when beat.Id == "mark":
                    // The minute's hand onto its number, and the number lit by it: a narrow ring of sound down that one way.
                    Lands(FxRamp.Gold, scars: 0.6f);
                    _clockPassed[HourOf(hazard.Direction)] = Time.time;
                    for (int i = 0; i < 3; i++)
                    {
                        float far = 4 + 3.5f * i;
                        ClockLater(0.05f * i, () => AddFlash(at + way * far, 0.9f, ColossusGold, FlashKind.Ring));
                    }
                    Scraped(3.5f, 4, 2, _clockWay);
                    Shake(0.14f);
                    Tock(0.8f);
                    return true;
                case "hour_bell":
                    // The hour struck: the whole of it rings, and all of the floor but the numbers it spares.
                    Lands(FxRamp.Gold, chunks: true);
                    Pillars(at, 4.5f, 3.5f, 2, 0.8f, FxRamp.Gold);
                    CountToll();
                    Rings(hazard.Size, true);
                    Shake(0.34f, 0.08f);
                    ClockHear(Sound.ColossusNoon, at, 1, 0.3f);
                    ClockHear(Sound.ColossusBell, at, 1);
                    return true;
                case "arm_slam" when beat.Id == "fist":
                    // Under the point a short hard light; then pieces thrown low to either side; then the dust, outwards.
                    Lands(FxRamp.Dust, chunks: true);
                    AddFlash(at, 1.1f, Color.white, FlashKind.Impact);
                    Cracks(at, hazard.Size, 8);
                    for (int side = -1; side <= 1; side += 2) Chips(at + new Vector3(side * 0.4f, 0.2f, 0), new Vector3(side, 0.18f, 0), FxRamp.Steel, 6, 44, 24);
                    ClockLater(0.07f, () =>
                    {
                        Shockwave(at, hazard.Size * 1.3f, ColossusBright);
                        for (int i = 0; i < 10; i++) Chips(at + WayOf(36 * i) * hazard.Size * 0.6f, WayOf(36 * i), FxRamp.Dust, 2, 24, 30);
                    });
                    ArmLinks(at);
                    Shake(0.34f, 0.08f);
                    ClockHear(Sound.ColossusSlam, at, 1);
                    return true;
                case "arm_slam":
                    // A hand brought round onto its number.
                    Lands(FxRamp.Gold, scars: 0.6f);
                    _clockPassed[HourOf(hazard.Direction)] = Time.time;
                    Scraped(3, 3, beat.Id == "hour" ? 3 : 4, _clockWay * Mathf.Sign(beat.Spin));
                    AddFlash(at + way * (beat.Id == "hour" ? 9 : 12.5f), 1, ColossusBright, FlashKind.Impact);
                    Shake(0.16f, 0.02f);
                    Tock(1);
                    return true;
                case "cog_shot":
                    // The wheel bites the floor and bursts: some big teeth off along the way it was turning, then powder
                    // settling; what it cut in the floor is soon gone, for the next one's.
                    Lands(FxRamp.Gold, scars: 0.4f);
                    Teeth(at, hazard.Size, hazard.Id, _clockWay * Mathf.Sign(beat.Spin == 0 ? 1 : beat.Spin), 4);
                    Shake(0.14f);
                    ClockHear(Sound.ColossusCogs, at, 0.8f, 0.2f);
                    return true;
                case "noon_bell" when hazard.Shape == HazardShape.Cone:
                    // A toll that strikes all of the face but one number, whose light goes out with it.
                    bool last = beat.Id == "noon";
                    Lands(FxRamp.Gold, scars: 0.5f);
                    var plate = hazard.Position - hazard.Direction * World.DialPlateReach;
                    var spotAt = new Vector3(plate.X, plate.Y, 0);
                    CountToll();
                    Chips(spotAt, Vector3.up, FxRamp.Gold, last ? 8 : 3, 22, 360);
                    CrackPlate(plate);
                    // One point and one thin ring for each; all there is kept for the twelfth.
                    Rings(last ? hazard.Size : World.ClockReach, last);
                    if (last) NoonStruck(at);
                    Shake(last ? 0.34f : 0.16f, last ? 0.08f : 0.03f);
                    ClockHear(Sound.ColossusNoon, at, 0.9f, 0.3f);
                    Tock(1);
                    return true;
                case "noon_bell" when hazard.Shape == HazardShape.Line:
                case "time_stop" when hazard.Shape == HazardShape.Line:
                    ThrownHandLanded(hazard, at, way);
                    return true;
                case "noon_bell":
                    // The bell itself: struck about its own feet.
                    Lands(FxRamp.Gold);
                    Rings(hazard.Size * 1.2f, false);
                    Shake(0.3f, 0.06f);
                    ClockHear(Sound.ColossusBell, at, 1);
                    return true;
                case "time_stop":
                    // A cog let down on the floor, or the bell in its own chest once time goes on.
                    Lands(FxRamp.Gold, scars: 0.5f);
                    if (beat.Id == "heart")
                    {
                        Rings(hazard.Size * 1.2f, false);
                        CountToll();
                    }
                    else
                    {
                        Teeth(at, hazard.Size, hazard.Id, 1, 5);
                        for (int k = 0; k < 4; k++) Chips(at + WayOf(45 + 90 * k) * hazard.Size * 0.8f, WayOf(45 + 90 * k), FxRamp.Mist, 1, 20, 40);
                    }
                    Shake(0.24f, 0.03f);
                    ClockHear(beat.Id == "heart" ? Sound.ColossusBell : Sound.ColossusSlam, at, 0.8f);
                    Tock(1);
                    return true;
            }
            return false;
        }

        // ---- What its blows throw up, one thing after another. ----

        // The middle of the dial in its chest: so far over the floor its picture stands on.
        Vector3 ClockChest => (_colossusBody?.Shape == null ? new Vector3(_clockMiddle.X, _clockMiddle.Y - 3.6f, 0) : _colossusBody.Shape.transform.position) + new Vector3(0.22f, 1.78f, 0);

        readonly List<(float At, System.Action Do)> _clockLater = new List<(float, System.Action)>();

        void ClockLater(float seconds, System.Action what) => _clockLater.Add((Time.time + seconds, what));

        // Broken off a wheel where it bit: along the way it turned, not outwards; and its powder a moment after, falling.
        void Teeth(Vector3 at, float size, int seed, float spin, int count)
        {
            float first = seed * 47 % 360;
            for (int i = 0; i < count; i++)
            {
                float turn = first + i * 360f / count + PixelNoise.Hash(i, seed, 3) % 40;
                var from = at + WayOf(turn) * size * 0.9f;
                var goes = WayOf(turn + 90 * spin);
                int kind = i % 3;
                float spun = PixelNoise.Hash(i, seed, 4) % 2 == 0 ? 620 : -620;
                var tooth = WhalePut("clock-tooth", 0, Time.time, 0, 0.5f, s => Sprites.Centered($"colossus/shard/{kind}", () => ColossusArt.Shard(kind)), s =>
                    from + goes * (2.6f * (1 - Mathf.Pow(1 - s / 0.5f, 2))) + new Vector3(0, 3.4f * s * (1 - s / 0.5f), 0), ClockHandOrder);
                tooth.Turn = s => turn + spun * s;
                tooth.FadeOut = 0.1f;
            }
            ClockLater(0.14f, () =>
            {
                for (int i = 0; i < 5; i++) Chips(at + WayOf(first + 72 * i) * size * 0.6f + Vector3.up * 0.5f, Vector3.down, FxRamp.Dust, 1, 10, 40);
            });
        }

        // The arm that struck shown from its shoulder to the point it came down on, joint by joint, for the moment it does.
        void ArmLinks(Vector3 at)
        {
            var shoulder = new Vector3(_clockMiddle.X, _clockMiddle.Y, 0) + new Vector3(at.x < _clockMiddle.X ? -1.9f : 1.9f, 3.6f, 0);
            var top = at + new Vector3(0, 5.6f, 0);
            float lands = Time.time;
            for (int i = 0; i < 9; i++)
            {
                float share = (i + 0.5f) / 9;
                // Over and down, as an arm reaches.
                var joint = Vector3.Lerp(shoulder, top, share) + new Vector3(0, 1.4f * Mathf.Sin(share * Mathf.PI), 0);
                float late = 0.012f * i;
                var link = WhalePut("clock-joint", 0, lands, 0, 0.16f + late, s => Sprites.Centered("colossus/joint", ColossusArt.Joint), s => joint, WhaleOverOrder - 1);
                link.FadeOut = 0.08f;
            }
        }

        // Noon: the clock of its chest and the number over it in one line of light.
        void NoonStruck(Vector3 at)
        {
            for (int i = 0; i < 7; i++)
            {
                var spot = at + new Vector3(0, 4.6f + 0.6f * i, 0);
                float from = 0.02f * i;
                var light = WhalePut("clock-noon", 0, Time.time, from, 0.5f + from, s => Sprites.Centered("colossus/handlight/0", () => ColossusArt.HandLight(0)), s => spot, WhaleOverOrder);
                light.FadeOut = 0.3f;
            }
            _clockNoon = Time.time;
            AddFlash(at + new Vector3(0, World.DialPlateReach, 0), 2, ColossusBright, FlashKind.Impact);
        }

        float _clockNoon = -10;

        // A small wheel in the open of its chest, faster and faster until it is thrown.
        void SpinChest(float seconds)
        {
            var fx = WhalePut("clock-chest", 0, Time.time + seconds, -seconds, 0.05f, s => WheelOf(0.6f, ClockStuff.Gold), s => ClockChest, WhaleOverOrder);
            fx.Turn = s => -900 * (1 + s / seconds) * (1 + s / seconds);
            fx.FadeIn = 0.15f;
            fx.FadeOut = 0.05f;
        }

        // The hem of a bell under the dial of its chest while it strikes the hour, its weight going from side to side and
        // touching it at each stroke.
        SpriteRenderer _bellHem, _bellWeight;

        void DrawClockBell()
        {
            float now = Time.time, last = -10, next = 1e9f;
            int struck = 0;
            bool rings = _clockAttack == "hour_bell";
            if (rings)
                foreach (float at in _clockStrikes)
                {
                    if (at <= now) (last, struck) = (at, struck + 1);
                    else next = Mathf.Min(next, at);
                }
            bool shown = rings && (next < now + 2 || now - last < 0.5f);
            if (_bellHem == null)
            {
                if (!shown) return;
                _bellHem = Renderer(_root.transform, "Bell hem", Sprites.Centered("colossus/bellhem", ColossusArt.BellHem), Color.white);
                _bellWeight = Renderer(_root.transform, "Bell weight", Sprites.Get("colossus/bellweight", ColossusArt.Clapper, new Vector2(0.5f, 1)), Color.white);
                _bellHem.sortingOrder = ColossusOverOrder + 3;
                _bellWeight.sortingOrder = ColossusOverOrder + 2;
            }
            _bellHem.enabled = _bellWeight.enabled = shown;
            if (!shown) return;
            var hem = ClockChest + new Vector3(0, -1.05f, 0);
            // On one side as it strikes, at the other by the next; it hangs back first.
            float side = (struck & 1) == 0 ? -1 : 1, left = Mathf.Clamp01((next - now) / 0.35f);
            float swing = next > 1e8f ? side * Mathf.Exp(-(now - last) * 4) : Mathf.Lerp(-side, side, left * left * (3 - 2 * left));
            float shake = now - last < 0.12f ? Mathf.Sin((now - last) * 90) * 1.4f : 0;
            _bellHem.transform.localPosition = hem + new Vector3(Mathf.Round(shake) / Ppu, 0, 0);
            _bellWeight.transform.localPosition = hem + new Vector3(0, 0.3f, 0);
            _bellWeight.transform.localRotation = Quaternion.Euler(0, 0, 32 * swing);
        }

        void DoClockLater()
        {
            for (int i = _clockLater.Count - 1; i >= 0; i--)
            {
                if (_clockLater[i].At > Time.time) continue;
                var what = _clockLater[i].Do;
                _clockLater.RemoveAt(i);
                what();
            }
            if (_swings.Count == 0) return;
            _swingsGone.Clear();
            foreach (var swing in _swings) if (swing.Key.Lands < Time.time - 1) _swingsGone.Add(swing.Key);
            foreach (var mark in _swingsGone) _swings.Remove(mark);
        }

        readonly List<ClockMark> _swingsGone = new List<ClockMark>();
    }
}
