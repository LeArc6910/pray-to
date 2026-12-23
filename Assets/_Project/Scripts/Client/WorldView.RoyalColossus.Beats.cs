using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The royal colossus's beats (Docs/BossRework.md 4.4): stopped time. What it holds is laid of ice, a hand of the
    // clock hanging over each with the number it will fall by, and turns red and gold one after another as they are let go;
    // wheels roll over the floor from mark to mark; what is wound back comes again in violet under a face that runs
    // backwards. The pictures are Art/ColossusArt.Beats.cs, played by the list the devourer's are (WhalePut). ----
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
        // Time stands until then; how deep the grey goes.
        float _clockHeldUntil = -1, _clockDepth, _clockHaloAt = -10;
        readonly Dictionary<Sound, float> _clockHeard = new Dictionary<Sound, float>();

        // For the playtests: numbers and hands hung over held marks, wheels rolled, violet blows and meetings of the hands.
        public int NumbersHung => WhaleShown("clock-number");
        public int HandsHung => WhaleShown("clock-hand");
        public int WheelsRolled => WhaleShown("clock-wheel");
        public int WoundBackSeen { get; private set; }
        public int MeetingsSeen { get; private set; }

        BossBeat ColossusBeat(HazardState hazard) => hazard.Beat != 0 && BlowOf(hazard).Boss == ColossusId ? BeatOf(hazard) : null;

        // Laid while time stands, to fall in its turn.
        bool HeldByTime(HazardState hazard) => ColossusBeat(hazard) is BossBeat beat && World.IsStill(beat);

        bool WoundBack(HazardState hazard) => hazard.Beat != 0 && BlowOf(hazard) == (ColossusId, "wind_back");

        static float ReleasedProgress(HazardState hazard, float progress) =>
            Mathf.Clamp01(1 - (1 - progress) * hazard.Duration / World.TicksPerSecond / ReleaseShows);

        void ClockHear(Sound sound, Vector3 at, float volume, float apart = 0.08f)
        {
            if (_clockHeard.TryGetValue(sound, out float last) && Time.time - last < apart && Time.time >= last) return;
            _clockHeard[sound] = Time.time;
            Hear(sound, at, volume);
        }

        // From a point on the face along a way (tiles) to where its wall stands.
        float ToClockWall(Vector3 at, Vector3 way)
        {
            var from = at - new Vector3(_clockMiddle.X, _clockMiddle.Y, 0);
            float along = Vector3.Dot(from, way), off = from.sqrMagnitude - along * along, r = World.ClockReach;
            return off >= r * r ? 0 : Mathf.Sqrt(r * r - off) - along;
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
        // A hand of the clock over a mark: of ice, shivering, until it is let go; then gold, and struck down.
        void HangHand(ClockMark mark, Vector3 root, float degrees, float tiles, bool held, ClockStuff stuff)
        {
            if (tiles < 2) return;
            float shown = Time.time - mark.Lands;
            var fx = WhalePut("clock-hand", 0, mark.Lands, shown, 0.34f, s => NeedleOf(tiles, held && s < -ReleaseShows ? ClockStuff.Ice : stuff), s =>
            {
                // Lifted off the floor while it hangs, and down with the blow.
                float up = s > 0 ? 0 : held && s < -ReleaseShows ? 0.35f : 0.35f + 0.55f * Mathf.Sin(Mathf.Clamp01(-s / ReleaseShows) * Mathf.PI);
                return root + new Vector3(0, up, 0);
            }, ClockHandOrder);
            fx.Turn = s => degrees;
            fx.FadeIn = 0.18f;
            fx.FadeOut = 0.3f;
            fx.Tint = new Color(1, 1, 1, 0.82f);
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
            }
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
                if (Time.time - _clockHaloAt > 6) ClockHalo(ClockStuff.Violet, 0, mark.Lands);
                if (hazard.Shape == HazardShape.Circle) RollWheel(hazard, mark, 0, 0, ClockStuff.Violet);
                else if (hazard.Shape == HazardShape.Line) HandsAlong(hazard, mark, way, degrees, false, ClockStuff.Violet);
                else if (hazard.Shape == HazardShape.Cone) HangHand(mark, mark.At + way * 1.2f, degrees, hazard.Size - 1.5f, false, ClockStuff.Violet);
                return;
            }
            if (World.IsStill(beat))
            {
                float first = beat.Tell;
                int number = 1 + Mathf.RoundToInt(Mathf.Max(0, hazard.Duration / (float)World.TicksPerSecond - first) / Mathf.Max(0.05f, beat.Every));
                bool finisher = AttackOf(hazard)?.Warning == AttackWarning.Strong;
                if (attack != World.HourBell)
                {
                    float until = Time.time + first - World.StillEnds;
                    if (until > _clockHeldUntil)
                    {
                        _clockHeldUntil = until;
                        _clockDepth = finisher ? 1 : 0.6f;
                        if (finisher && Time.time - _clockHaloAt > 3) ClockHalo(ClockStuff.Ice, first, Time.time + first);
                        if (!finisher) ClockHear(Sound.ColossusHeld, mark.At, 0.9f);
                    }
                }
                switch (hazard.Shape)
                {
                    case HazardShape.Cone:
                        HangHand(mark, mark.At + way * 1.2f, degrees, hazard.Size - 1.5f, true, ClockStuff.Gold);
                        HangNumber(mark, mark.At + way * 9.6f, number);
                        break;
                    case HazardShape.Line:
                        var middle = mark.At + way * (hazard.Size / 2);
                        HandsAlong(hazard, mark, way, degrees, true, ClockStuff.Gold);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            float wall = ToClockWall(middle, way * side);
                            if (wall > 2.5f) HangNumber(mark, middle + way * side * Mathf.Min(wall * 0.62f, 7), number);
                        }
                        break;
                    case HazardShape.Ring:
                        for (int k = 0; k < 4; k++) HangNumber(mark, mark.At + WayOf(45 + 90 * k) * (hazard.Size + hazard.Width) / 2, number);
                        break;
                }
                return;
            }
            if (attack == "cog_shot") RollWheel(hazard, mark, beat.Spin, beat.Every, ClockStuff.Gold);
            else if (beat.Id == "fist") FallingFist(hazard, mark);
            else if (hazard.Shape == HazardShape.Line && attack == World.HourBell) HandsAlong(hazard, mark, way, degrees, false, ClockStuff.Gold);
        }

        // Two hands, one to each side of the middle of a line, as far as the wall.
        void HandsAlong(HazardState hazard, ClockMark mark, Vector3 way, float degrees, bool held, ClockStuff stuff)
        {
            var middle = mark.At + way * (hazard.Size / 2);
            if ((middle - new Vector3(_clockMiddle.X, _clockMiddle.Y, 0)).sqrMagnitude > World.ClockReach * World.ClockReach) return;
            HangHand(mark, middle, degrees, ToClockWall(middle, way) - 0.4f, held, stuff);
            HangHand(mark, middle, degrees + 180, ToClockWall(middle, -way) - 0.4f, held, stuff);
        }

        // A wheel as wide as its mark, rolled there round the middle from where the one before it fell; the first thrown
        // out of its chest, the last rolling on until it falls to pieces.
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

        // The face over the hall. Ice: running down to a stop as time is held, and thrown open as it is let go. Violet:
        // turning backwards for as long as it is wound.
        void ClockHalo(ClockStuff stuff, float held, float lands)
        {
            _clockHaloAt = Time.time;
            var at = new Vector3(_clockMiddle.X, _clockMiddle.Y, 0);
            const int half = 108;
            float grown = World.ClockReach * Ppu / half, from = Time.time - lands;
            float last = stuff == ClockStuff.Violet ? 2.6f : 0.35f;
            var fx = WhalePut("clock-halo", 0, lands, from, last, s => Sprites.Centered($"colossus/halo/{stuff}", () => ColossusArt.Halo(half, stuff)), s => at, ClockHaloOrder);
            fx.FadeIn = 0.3f;
            fx.FadeOut = stuff == ClockStuff.Violet ? 0.6f : 0.35f;
            fx.Scale = s => stuff == ClockStuff.Ice && s > 0 ? grown * (1 + s * 0.8f) : grown;
            if (!Settings.ReduceMotion)
                fx.Turn = s =>
                {
                    float t = s - from;
                    if (stuff == ClockStuff.Violet) return 70 * t + 40 * t * t;
                    // Clockwise, slower and slower, still by half way.
                    float run = Mathf.Clamp01(t / Mathf.Max(0.3f, held * 0.45f));
                    return -160 * (1 - (1 - run) * (1 - run));
                };
            var shade = stuff == ClockStuff.Violet ? 1 : 0;
            for (int hand = 0; hand < 2; hand++)
            {
                float reach = hand == 0 ? 7 : 11, start = 40 + 130 * hand, rate = hand == 0 ? 1 : 3.4f;
                var needle = WhalePut("clock-halo-hand", 0, lands, from, last, s => NeedleOf(reach, stuff), s => at, ClockHaloOrder + 1);
                needle.FadeIn = 0.3f;
                needle.FadeOut = 0.35f;
                needle.Tint = new Color(1, 1, 1, 0.55f);
                needle.Turn = s =>
                {
                    float t = s - from;
                    if (Settings.ReduceMotion) return start;
                    if (shade == 1) return start + (90 * t + 60 * t * t) * rate;
                    float run = Mathf.Clamp01(t / Mathf.Max(0.3f, held * 0.45f));
                    return start - 120 * rate * (1 - (1 - run) * (1 - run));
                };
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
            if (id == "wind_back")
            {
                BlastLanded(hazard, FxRamp.Violet, sparks: false, chunks: false, light: false, wave: false);
                var spot = hazard.Shape == HazardShape.Line ? at + way * (hazard.Size / 2) : at;
                if (hazard.Shape == HazardShape.Ring) Shockwave(at, hazard.Size, new Color(0.8f, 0.62f, 1f), bold: true);
                else if (hazard.Shape == HazardShape.Circle) AddBossFx(BossFx.Column, spot, new BossContext { Ramp = FxRamp.Violet, Size = Mathf.Min(2.2f, hazard.Size) * Ppu, Seed = hazard.Id, Big = true });
                else Pillars(at, hazard.Shape == HazardShape.Line ? hazard.Size / 2 - 6 : 4, 4, 3, 1, FxRamp.Violet);
                Shake(0.16f);
                ClockHear(_clockTock ? Sound.ColossusTick : Sound.ColossusTock, spot, 1);
                return true;
            }
            if (beat == null)
            {
                if (hazard.Shape != HazardShape.Cone) return false;
                // The two hands clapped together.
                BlastLanded(hazard, FxRamp.Gold, sparks: false, light: false);
                Pillars(at, 3.5f, 3, 4, 1.4f, FxRamp.Gold);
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
                    Shake(0.22f, 0.05f);
                    ClockHear(Sound.ColossusBell, at, 1);
                    return true;
                case "hour_bell":
                    BlastLanded(hazard, FxRamp.Gold, sparks: false, light: false, wave: false);
                    Pillars(at + way * (hazard.Size / 2), -9, 6, 4, 1, FxRamp.Gold);
                    Shake(0.18f);
                    ClockHear(Sound.ColossusHand, at, 1);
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
                    // The floor split along it, the split running out from where the fist stands.
                    BlastLanded(hazard, FxRamp.Gold, sparks: false, light: false, wave: false);
                    var fist = at + way * (hazard.Size / 2);
                    Cracks(fist + way * 4, 3, 3);
                    Cracks(fist - way * 4, 3, 3);
                    Pillars(fist, -6, 12, 2, 1.1f, FxRamp.Dust);
                    Shake(0.16f);
                    ClockHear(Sound.ColossusHeld, fist, 0.8f);
                    return true;
                case "cog_shot":
                    BlastLanded(hazard, FxRamp.Gold, sparks: false, light: false, wave: false);
                    Chips(at, Vector3.up, FxRamp.Steel, 5, 26, 300);
                    if (hazard.Size > 2.8f) Cracks(at, hazard.Size * 0.8f, 4);
                    Shake(0.14f);
                    ClockHear(Sound.ColossusCogs, at, 0.8f, 0.2f);
                    return true;
                case "noon_bell" when hazard.Shape == HazardShape.Cone:
                    // A slice of the face: gold standing up out of its hour's plate, which stays cracked.
                    BlastLanded(hazard, FxRamp.Gold, sparks: false, chunks: false, light: false, wave: false);
                    var plate = hazard.Position + hazard.Direction * World.DialPlateReach;
                    var spotAt = new Vector3(plate.X, plate.Y, 0);
                    AddBossFx(BossFx.Column, spotAt, new BossContext { Ramp = FxRamp.Gold, Size = 1.9f * Ppu, Seed = hazard.Id, Big = true });
                    Pillars(at, 4.5f, 3.2f, 3, 1.1f, FxRamp.Gold);
                    CrackPlate(plate);
                    Shake(0.2f, 0.04f);
                    ClockHear(Sound.ColossusNoon, spotAt, 0.9f, 0.3f);
                    ClockHear(Sound.ColossusTock, spotAt, 1);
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
                    // A hand of the clock through the whole of the hall.
                    BlastLanded(hazard, FxRamp.Gold, sparks: false, chunks: false, light: false, wave: false);
                    var across = at + way * (hazard.Size / 2);
                    Pillars(across, -10, 4, 6, 1.3f, FxRamp.Gold);
                    Cracks(across, 4, 5);
                    Shake(0.24f, 0.03f);
                    ClockHear(Sound.ColossusSlam, across, 0.7f);
                    ClockHear(Sound.ColossusTock, across, 1);
                    return true;
            }
            return false;
        }
    }
}
