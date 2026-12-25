using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The royal colossus's two finishers (Docs/Bosses.md 정오의 종, 시간 정지; what every finisher's place does alike is
    // WorldView.Ultimate.cs, the rules World.RoyalColossus.Ultimates.cs, its beats WorldView.RoyalColossus.Beats.cs). ----
    sealed partial class WorldView
    {
        partial void RoyalColossusUltimates(UltimateBook book)
        {
            book.Add(new ColossusNoon(this));
            book.Add(new ColossusStop(this));
        }

        // The numbers of its floor stay to be seen in both: lifted over the new floor, and laid back after.
        bool _clockLifted;

        void LiftPlates(bool up)
        {
            if (up == _clockLifted) return;
            _clockLifted = up;
            foreach (var plate in _clockPlates) if (plate != null) plate.sortingOrder = up ? ColossusPlateOrder : -40;
        }

        const int ColossusPlateOrder = 33;

        // What the hall's floor was marked with before is not on these.
        void ClearClockFloor()
        {
            foreach (var scar in _scars) Free(scar.Layer);
            _scars.Clear();
        }

        // Twelve blows on one floor: each keeps its mark a beat only, or the floor could not be read.
        void HurryClockScars()
        {
            foreach (var scar in _scars) scar.Life = Mathf.Min(scar.Life, 0.8f);
        }

        // Inside the clock: a great wheel under everyone and six lesser ones about it, tooth in tooth, a number on for each
        // toll. The nearer noon, the more gold its light. At the end they slip a number back.
        sealed class ColossusNoon : UltimateScene
        {
            const int Lessers = 6;
            const float Step = 360f / World.DialPlates, NameTicks = 0.07f;

            readonly List<SpriteRenderer> _wheels = new List<SpriteRenderer>(), _under = new List<SpriteRenderer>();
            // How many numbers it has gone on, since when, and the toll that was last counted.
            int _steps, _ticked;
            float _stepped = -100, _tolled = -100, _gone = -100;
            bool _lifts;

            public ColossusNoon(WorldView view) : base(view, ColossusId, "noon_bell") { }

            public override Color Edge => new Color(1, 0.8f, 0.34f);
            public override int Song => 1;
            public override bool Last(BossBeat beat) => beat.Id == "noon";
            protected override float Half => 11.6f;

            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "colossusnoon", Style = LetterStyle.Serif, MarginX = 20, MarginY = 18, Picture = ColossusArt.NoonName,
                Comes = new[] { 0, NameTicks, NameTicks * 2, NameTicks * 3, NameTicks * 4, NameTicks * 5, NameTicks * 6, NameTicks * 7, NameTicks * 8 },
                Band = false, High = 0.36f, Up = 0.55f, Drift = 0, Sounds = Sound.ColossusBell, SoundsAt = 7,
            };

            static Sprite Great() => Sprites.Centered("fx/colossusnoon/great", ColossusArt.GreatWheel);
            static Sprite Lesser(int kind) => Sprites.Centered($"fx/colossusnoon/lesser{kind}", () => ColossusArt.LesserWheel(kind));

            protected override void Plan()
            {
                Piece("colossusnoon under", () => Shapes.Square, Vector3.zero, GroundOrder, tint: new Color(0.039f, 0.035f, 0.067f), scale: new Vector3(32, 32, 1));
                Ground("colossusnoon", (x, y, _) => ColossusArt.Works(x, y));
                Round("colossusnoon", new Color(0.039f, 0.035f, 0.067f), 1);
                Ready(Great);
                for (int i = 0; i < ColossusArt.Lessers; i++)
                {
                    int kind = i;
                    Ready(() => Lesser(kind));
                }
            }

            protected override void Begins()
            {
                View.ClearClockFloor();
                (_steps, _ticked, _stepped, _tolled, _gone) = (0, 0, -100, Time.time, -100);
            }

            protected override void Ends(bool whole)
            {
                if (!whole) return;
                _gone = _stepped = Time.time;
                Sparks(-1);
                View.ClockHear(Sound.ColossusWindBack, Middle, 0.7f);
            }

            // Off the teeth where the great wheel drives the others.
            void Sparks(int way)
            {
                for (int i = 0; i < Lessers; i++)
                {
                    var out0 = WayOf(i * 60);
                    View.Chips(Middle + out0 * ColossusArt.GreatReach, new Vector3(out0.y, -out0.x, 0) * way * View._clockWay, FxRamp.Gold, 2, 22, 50);
                }
            }

            protected override void Moves(float strength)
            {
                float now = Time.time;
                if (strength > 0 || _lifts) View.LiftPlates(_lifts = strength > 0);
                if (strength > 0) View.HurryClockScars();
                // The wheels of its name tick as they turn.
                if (NameUp && _ticked < 7 && Since >= _ticked * NameTicks)
                {
                    View.ClockHear((_ticked++ & 1) == 0 ? Sound.ColossusTick : Sound.ColossusTock, Middle, 0.7f, 0.03f);
                }
                if (Runs && View._clockTollAt > _tolled)
                {
                    _tolled = View._clockTollAt;
                    _steps++;
                    _stepped = now;
                    Sparks(1);
                }
                // On with a jerk, a little past its number and back onto it; at the end back the same way.
                float s = now - _stepped, jump = s > 5 ? 1 : Leap(s - 0.11f), turn = _gone > 0 ? _steps - jump : _steps - 1 + jump;
                if (_steps == 0 && _gone < 0) turn = 0;
                float degrees = -View._clockWay * Step * turn, warm = Mathf.Clamp01(_steps / 11f), rung = Mathf.Exp(-Mathf.Max(0, s) * 5) * (_gone > 0 ? 0 : 1);
                for (int i = 0; i <= Lessers; i++)
                {
                    var wheel = View.Part(_wheels, i, GroundOrder + (i == 0 ? 2 : 1));
                    var shade = View.Part(_under, i, GroundOrder + 1);
                    wheel.enabled = shade.enabled = strength > 0;
                    if (strength <= 0) continue;
                    wheel.sprite = shade.sprite = i == 0 ? Great() : Lesser(i % ColossusArt.Lessers);
                    var at = i == 0 ? Middle : Middle + WayOf(i * 60) * (ColossusArt.GreatReach + ColossusArt.LesserReach);
                    // The great one is twice the size of the others, and they turn twice as far, the other way.
                    var round = Quaternion.Euler(0, 0, i == 0 ? degrees : i * 60 + 180 - 2 * degrees - i * 60);
                    wheel.transform.localPosition = at;
                    shade.transform.localPosition = at + new Vector3(0.16f, -0.3f, 0);
                    wheel.transform.localRotation = shade.transform.localRotation = round;
                    float lit = 0.74f + 0.2f * warm + 0.3f * rung;
                    wheel.color = new Color(lit, lit * (0.94f + 0.04f * warm), lit * (0.92f - 0.16f * warm), strength);
                    shade.color = new Color(0.02f, 0.015f, 0.04f, 0.6f * strength);
                    shade.sortingOrder = i == 0 ? GroundOrder + 1 : GroundOrder;
                }
            }
        }

        // Time stands: no colour left in the hall, the shadow of the pendulum halted on its floor, and all that flew up
        // hanging where it was. While time runs again between its holds that sinks; held, it hangs without a tremble. At
        // the end the colour comes back from the middle outward.
        sealed class ColossusStop : UltimateScene
        {
            const float HomeSeconds = 0.7f;
            const int Hangs = 34;

            readonly List<SpriteRenderer> _floor = new List<SpriteRenderer>(), _hanging = new List<SpriteRenderer>(), _past = new List<SpriteRenderer>(), _shades = new List<SpriteRenderer>();
            // How long time has run for what hangs there, and since when it is over.
            float _ran, _gone = -100;
            bool _lifts;

            public ColossusStop(WorldView view) : base(view, ColossusId, "time_stop") { }

            public override Color Edge => new Color(0.78f, 0.88f, 1);
            public override int Song => 2;
            // The last of them: they are all on the floor well before the first is let go.
            public override bool Last(BossBeat beat)
            {
                if (beat.Id != "stray_c") return false;
                foreach (var view in View._client.Hazards())
                    if (view.State.TicksLeft > 4 && View.SceneOf(view.State) == this && View.BeatOf(view.State) is BossBeat other && other.Id == beat.Id) return false;
                return true;
            }
            protected override float Half => 11.6f;

            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "colossusstop", Style = LetterStyle.Heavy, MarginX = 34, MarginY = 26, Picture = ColossusArt.StopName, Comes = new[] { 0, 0.05f, 0.1f, 0.15f, 0.34f, 0.4f, 0.45f, 0.5f },
                Back = new Color(0.09f, 0.11f, 0.16f, 0.94f), Line = new Color(0.8f, 0.88f, 0.96f), Streak = new Color(0.8f, 0.88f, 1, 0.16f), StreakToo = new Color(1, 0.84f, 0.4f, 0.2f),
                High = 0.36f, Up = 0.55f, Drift = 0, Sounds = Sound.ColossusHeld, SoundsAt = 6,
            };

            static Sprite FloorOf(int ring, int side) => Sprites.Centered($"fx/colossusstop/{ring}{side}", () => ColossusArt.Still(ring, side));
            static Sprite HangingOf(int kind) => Sprites.Centered($"fx/colossusstop/hangs{kind}", () => ColossusArt.Hanging(kind));

            protected override void Plan()
            {
                Round("colossusstop", new Color(0.102f, 0.122f, 0.169f), 1);
                for (int i = 0; i < ColossusArt.StillRings * 4; i++)
                {
                    int ring = i / 4, side = i % 4;
                    Ready(() => FloorOf(ring, side));
                }
                for (int i = 0; i < ColossusArt.Halted; i++)
                {
                    int kind = i;
                    Ready(() => HangingOf(kind));
                }
            }

            protected override void Begins()
            {
                View.ClearClockFloor();
                (_ran, _gone) = (0, -100);
            }

            protected override void Ends(bool whole)
            {
                if (!whole) return;
                _gone = Time.time;
                View.Shockwave(Middle, World.ClockReach, ColossusGold, bold: true);
                View.ClockHear(Sound.ColossusTimeGo, Middle, 0.8f);
            }

            protected override void Moves(float strength)
            {
                float now = Time.time;
                if (strength > 0 || _lifts) View.LiftPlates(_lifts = strength > 0);
                if (strength > 0) View.HurryClockScars();
                // The grey of the held hall goes over what lies past the floor too.
                if (View._clockGrey != null) View._clockGrey.sortingOrder = strength > 0 ? RoundOrder + 1 : DarkOrder + 4;
                bool held = now < View._clockHeldUntil;
                if (Runs && !held) _ran += Time.deltaTime;
                // How far out the colour has come back (tiles).
                float back = _gone > 0 ? Mathf.Clamp01((now - _gone) / HomeSeconds) * 16 : -1, whole = _gone > 0 ? Mathf.Clamp01(strength * 6) : strength;
                for (int i = 0; i < ColossusArt.StillRings * 4; i++)
                {
                    int ring = i / 4, side = i % 4;
                    var part = View.Part(_floor, i, GroundOrder);
                    part.enabled = strength > 0;
                    if (!part.enabled) continue;
                    part.sprite = FloorOf(ring, side);
                    float half = ColossusArt.StillQuarter / Ppu / 2;
                    part.transform.localPosition = Middle + new Vector3(side is 0 or 3 ? half : -half, side < 2 ? half : -half, 0);
                    float left = back < 0 ? 1 : 1 - Mathf.Clamp01((back - ring * ColossusArt.StillRingWide) / ColossusArt.StillRingWide);
                    // Gold runs along the edge of what comes back.
                    var tint = Color.Lerp(ColossusGold, Color.white, left);
                    part.color = new Color(tint.r, tint.g, tint.b, left * whole);
                }
                // Past its floor nothing is seen of the hall, and it comes back with the outermost ring.
                for (int side = 0; side < 4; side++)
                {
                    var part = View.Part(_past, side, GroundOrder);
                    part.enabled = strength > 0;
                    if (!part.enabled) continue;
                    part.sprite = Shapes.Square;
                    part.transform.localPosition = Middle + new Vector3(side == 0 ? 15 : side == 1 ? -15 : 0, side == 2 ? 15 : side == 3 ? -15 : 0, 0);
                    part.transform.localScale = side < 2 ? new Vector3(6, 36, 1) : new Vector3(24, 6, 1);
                    float left = back < 0 ? 1 : 1 - Mathf.Clamp01((back - (ColossusArt.StillRings - 1) * ColossusArt.StillRingWide) / ColossusArt.StillRingWide);
                    part.color = new Color(0.102f, 0.122f, 0.169f, left * whole);
                }
                for (int i = 0; i < Hangs; i++) Hang(i, strength, back, held);
            }

            // One of what hangs there: in a ring about the middle, as a blow to the floor threw it up.
            void Hang(int i, float strength, float back, bool held)
            {
                var part = View.Part(_hanging, i, WhaleOverOrder - 40);
                var shade = View.Part(_shades, i, ColossusPlateOrder + 1);
                part.enabled = shade.enabled = strength > 0;
                if (strength <= 0) return;
                int kind = i < 5 ? 0 : i < 10 ? 1 : i < 15 ? 2 : i < 18 ? 3 : i < 23 ? 4 : i < 29 ? 5 : 6;
                float a = PixelNoise.Value(i, 1, 791), b = PixelNoise.Value(i, 2, 791), c = PixelNoise.Value(i, 3, 791);
                float far = 4.4f + 6.8f * (i * 0.618f % 1), way = i * 137.5f + 20 * a;
                // It sinks as time runs, and comes off the floor anew.
                float life = Mathf.Repeat(b + _ran * (kind < 4 ? 0.16f : 0.1f), 1), high = 2.6f * (1 - life * life) + (kind < 4 ? 0.2f : 0.5f), seen = Mathf.Clamp01(Mathf.Min(life * 12, (1 - life) * 8));
                float left = back < 0 ? 1 : Mathf.Clamp01((far - back) / 2 + 1);
                var foot = Middle + WayOf(way) * far;
                // Let go at the end it drops.
                if (back > far) high = Mathf.Max(0, high - (back - far) * 0.7f);
                part.sprite = HangingOf(kind);
                part.flipX = c > 0.5f;
                part.transform.localPosition = foot + new Vector3(0, high, 0);
                part.transform.localRotation = Quaternion.Euler(0, 0, kind < 4 ? Mathf.Round((c * 80 - 40 + _ran * 30 * (a - 0.5f)) / 6) * 6 : 0);
                part.color = new Color(1, 1, 1, strength * left * seen * (kind < 4 ? 0.95f : held ? 1 : 0.7f));
                shade.enabled = kind < 4;
                shade.sprite = Sprites.Centered("fx/colossusstop/shade", ColossusArt.HangingShade);
                shade.transform.localPosition = foot;
                shade.transform.localScale = Vector3.one * (kind == 0 ? 1 : kind == 1 || kind == 3 ? 0.8f : 0.55f) * (1.1f - high * 0.12f);
                shade.color = new Color(1, 1, 1, 0.42f * strength * left * seen);
            }
        }

        // The minute's hand thrown at someone right through the middle (both finishers): two numbers short of its line, a
        // number nearer at each beat, and onto it as it lands. Its tail reaches out behind the middle.
        void ThrowHand(HazardState hazard, ClockMark mark, float degrees)
        {
            float every = Mathf.Max(0.3f, World.ClockBeat(_clockPhase)), along = Vector3.Dot(new Vector3(_clockMiddle.X, _clockMiddle.Y, 0) - mark.At, WayOf(degrees));
            var hub = new Vector3(_clockMiddle.X, _clockMiddle.Y + 0.25f, 0);
            float from = Time.time - mark.Lands;
            int way = _clockWay < 0 ? -1 : 1;
            for (int end = 0; end < 2; end++)
            {
                float tiles = end == 0 ? hazard.Size - along : along;
                if (tiles < 2) continue;
                float flip = end * 180;
                var fx = WhalePut("clock-throw", 0, mark.Lands, from, 0.22f, s => NeedleOf(tiles, ClockStuff.Gold), s => hub, ClockHandOrder);
                fx.Turn = s =>
                {
                    float whole = Mathf.Ceil(s / every);
                    return degrees + flip - way * 30 * (s > 0 ? 1 - Leap(s) : 1 - whole - Leap(s - whole * every));
                };
                fx.FadeIn = 0.12f;
                fx.FadeOut = 0.18f;
                mark.Fx.Add(fx);
            }
            ClockHear(Sound.ColossusHand, hub, 0.7f);
        }

        // It has struck: a scar the length of it, sparks thrown to the side it came round to, a flash at its point.
        void ThrownHandLanded(HazardState hazard, Vector3 at, Vector3 way)
        {
            BlastLanded(hazard, FxRamp.Gold, sparks: false, chunks: false, light: false, wave: false);
            var going = new Vector3(-way.y, way.x, 0) * _clockWay;
            for (int i = 0; i < 6; i++) Chips(at + way * (1.5f + 3.2f * i), going, i % 5 == 0 ? FxRamp.Mist : FxRamp.Gold, 4, 38, 40);
            AddFlash(at + way * (hazard.Size - 1), 1.2f, ColossusBright, FlashKind.Impact);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.2f);
            ClockHear(Sound.ColossusHand, at + way * 9, 1);
            ClockHear(_clockTock ? Sound.ColossusTick : Sound.ColossusTock, at + way * 9, 1);
        }
    }
}
