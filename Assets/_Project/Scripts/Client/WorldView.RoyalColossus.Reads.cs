using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- What the kingdom colossus's warnings are drawn as and what is laid over the floor beside them (Art/WarnReadArt.Colossus.cs; the
    // external review, Docs/EffectReview/royal_colossus.md). Nothing here changes where or when a blow lands, nor the way its front
    // grows. ----
    sealed partial class WorldView
    {
        // A hand of the clock on the floor: where it stood before, and since when it stands or goes.
        sealed class FloorHandPast
        {
            public float Rest, Was, Before, Since = -10, Seen;
            public bool Goes;
            public HazardState Line;
        }

        // Whether a hand of the floor lies over whoever stands there, warned of or not: they are kept to be seen over it
        // (EffectsOver).
        bool UnderFloorHand(Body body)
        {
            foreach (var hand in _floorHands.Values)
            {
                if (Time.time - hand.Seen > 0.1f) continue;
                Vector2 off = body.Position - new Vector3(hand.Line.Position.X, hand.Line.Position.Y, 0), way = new Vector2(hand.Line.Direction.X, hand.Line.Direction.Y).normalized;
                float along = Mathf.Clamp(Vector2.Dot(off, way), 0, hand.Line.Size);
                if ((off - way * along).magnitude < hand.Line.Width / 2 + 1) return true;
            }
            return false;
        }

        static readonly Color ClockDanger = new Color(1, 0.42f, 0.2f), ClockTeal = new Color(0.36f, 0.94f, 0.84f);

        // How long a hand of the floor takes over its jump (World.RoyalColossus.cs, HandJump).
        const float FloorHandJumps = 10f / World.TicksPerSecond;

        readonly Dictionary<int, FloorHandPast> _floorHands = new Dictionary<int, FloorHandPast>();
        readonly List<int> _floorHandsGone = new List<int>();
        readonly SpriteRenderer[] _clockRims = new SpriteRenderer[World.DialPlates];
        readonly Color[] _clockRimColor = new Color[World.DialPlates];
        // When a hand last went over a number.
        readonly float[] _clockPassed = new float[World.DialPlates];
        // How strongly the floor burns where a blow of its lands (less than others' do: twelve fall on one floor).
        const float ClockBurn = 0.3f;

        WarnFill ColossusFill(HazardState hazard, string attack, string beat)
        {
            if (beat == null) return hazard.Shape == HazardShape.Cone ? WarnReadArt.ColossusMeet : WarnFill.Colossus;
            switch (attack)
            {
                case "hour_bell": return hazard.Shape == HazardShape.Ring ? WarnReadArt.ColossusBell : WarnReadArt.ColossusToll;
                case "arm_slam": return beat == "fist" ? WarnReadArt.ColossusFist : WarnReadArt.ColossusSplit;
                case "cog_shot": return WarnReadArt.ColossusWheel;
                case "wind_back": return WarnReadArt.ColossusRoad;
                case "noon_bell": return hazard.Shape == HazardShape.Line ? WarnReadArt.ColossusThrown : hazard.Shape == HazardShape.Cone ? WarnReadArt.ColossusNoon : WarnReadArt.ColossusBell;
                case "time_stop": return hazard.Shape == HazardShape.Line ? WarnReadArt.ColossusThrown : beat == "heart" ? WarnReadArt.ColossusBell : WarnReadArt.ColossusWheel;
            }
            return WarnFill.Colossus;
        }

        // What comes down on, or stands over, one warning while it fills (BossWarnExtras).
        void ColossusWarns(HazardState hazard, float progress)
        {
        }

        // Once a frame, after all warnings have been read: the border of the next blow where it passes one's own feet, and
        // the rims of the numbers it will strike.
        void ColossusReads()
        {
            DoClockLater();
            DrawClockBell();
            if (!_clockShown)
            {
                if (_clockRims[0] != null) foreach (var rim in _clockRims) rim.enabled = false;
                return;
            }
            for (int hour = 0; hour < World.DialPlates; hour++) _clockRimColor[hour] = Color.clear;
            if (_bossInView?.Id == ColossusId && _self != null)
                foreach (var read in _reads.Values)
                {
                    if (!read.Seen || !read.Next || read.Safe || read.GoneAt >= 0 || BlowOf(read.State).Boss != ColossusId) continue;
                    NearBorder(read.State, 1);
                    RimsStruck(read.State);
                }
            RimsOfIts();
            for (int hour = 0; hour < World.DialPlates; hour++)
            {
                float passed = Time.time - _clockPassed[hour];
                if (passed >= 0 && passed < 0.25f) Rim(hour, ColossusBright, 1 - passed / 0.25f);
                if (_clockRims[hour] == null)
                {
                    _clockRims[hour] = Renderer(_root.transform, "Clock rim", Sprites.Centered("colossus/platerim", ColossusArt.PlateRim), Color.clear);
                    _clockRims[hour].sortingOrder = DarkOrder + 12;
                }
                var spot = World.DialSpot(_clockMiddle, hour);
                _clockRims[hour].transform.localPosition = new Vector3(spot.X, spot.Y, 0);
                _clockRims[hour].color = _clockRimColor[hour];
                _clockRims[hour].enabled = _clockRimColor[hour].a > 0.02f;
            }
        }

        void Rim(int hour, Color color, float alpha)
        {
            hour = (hour % World.DialPlates + World.DialPlates) % World.DialPlates;
            if (alpha > _clockRimColor[hour].a) _clockRimColor[hour] = new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha));
        }

        static int HourOf(Vec2 way) => World.HourAt(way) % World.DialPlates;

        // The numbers under the blow that lands next. Where nearly all of them are, the ones it spares are lit instead
        // (SpareNumber).
        void RimsStruck(HazardState hazard)
        {
            if (hazard.Shape == HazardShape.Cone && hazard.Width > 100 || hazard.Shape == HazardShape.Ring) return;
            for (int hour = 0; hour < World.DialPlates; hour++)
            {
                var spot = World.DialSpot(_clockMiddle, hour);
                if (Within(hazard, new Vector3(spot.X, spot.Y, 0), 0.1f)) Rim(hour, ClockDanger, 0.9f);
            }
        }

        // What its own clock says: the twelve lit one after another as noon comes, run back as it is wound back, and its last
        // number with its chest and both arms when noon strikes.
        void RimsOfIts()
        {
            if (Time.time - _clockNoon < 0.6f) Rim(0, ColossusBright, 1 - (Time.time - _clockNoon) / 0.6f);
            foreach (var other in _client.Others())
            {
                if (other.Kind != EntityKind.Boss || other.IsDead || other.Boss?.Id != ColossusId || other.BossState != BossState.Telegraph) continue;
                var body = _colossusBody;
                if (body == null || other.BossAttack == null) return;
                float through = Mathf.Clamp01((Time.time - body.BossSince) / TelegraphOf(body, other.BossAttack));
                int on = Mathf.FloorToInt(through * 12.99f);
                if (other.BossAttack.Id == "noon_bell")
                    for (int n = 1; n <= on; n++) Rim(n, ColossusGold, n == on ? 1 : 0.5f);
                else if (other.BossAttack.Id == "wind_back")
                    for (int n = 0; n < 3; n++) Rim(12 - on + n, ClockTeal, 1 - n * 0.33f);
                return;
            }
        }

        // ---- The three hands on the floor: each its own look, its own trail, and the numbers it stands on and goes to. ----

        void ColossusHandExtras(List<SpriteRenderer> parts, HazardState line, int kind, Vec2 way)
        {
            const int trails = DarkOrder + 11;
            var sweep = line.Sweep;
            float now = Time.time, angle = line.Direction.Angle * Mathf.Rad2Deg;
            if (!_floorHands.TryGetValue(line.Id, out var past))
            {
                _floorHandsGone.Clear();
                foreach (var pair in _floorHands) if (now - pair.Value.Seen > 1) _floorHandsGone.Add(pair.Key);
                foreach (int id in _floorHandsGone) _floorHands.Remove(id);
                _floorHands[line.Id] = past = new FloorHandPast { Rest = angle, Was = angle, Before = angle };
            }
            past.Seen = now;
            past.Line = line;
            // The second's, the thinnest, over the others.
            parts[0].sortingOrder = DarkOrder + 12 + (kind == 2 ? 1 : 0);
            bool goes = sweep.Live && !sweep.Held && sweep.Rate != 0;
            var middle = new Vector3(line.Position.X, line.Position.Y, 0);
            var ahead = new Vector3(way.X, way.Y, 0);
            float spin = Mathf.Sign(sweep.Rate != 0 ? sweep.Rate : sweep.NextRate), waits = sweep.RateTicks / (float)World.TicksPerSecond;
            if (goes != past.Goes)
            {
                past.Goes = goes;
                past.Since = now;
                if (goes) Chips(middle + ahead * 1.2f, new Vector3(-way.Y, way.X, 0) * -spin, FxRamp.Gold, kind == 2 ? 4 : 2, 18, 50);
                else
                {
                    (past.Before, past.Was, past.Rest) = (past.Was, past.Rest, angle);
                    // Caught on its number: the point touches the floor there.
                    var tip = middle + ahead * (line.Size - 0.4f);
                    if (kind == 2) AddFlash(tip, 0.55f, ColossusBright, FlashKind.Impact);
                    Chips(tip, new Vector3(-way.Y, way.X, 0) * spin, kind == 1 ? FxRamp.Steel : FxRamp.Gold, kind == 0 ? 4 : 2, kind == 0 ? 26 : 16, 40);
                }
            }
            if (sweep.Live)
            {
                int over = HourOf(way);
                if (Mathf.Abs(Mathf.DeltaAngle(World.DialWay(over).Angle * Mathf.Rad2Deg, angle)) < 6 && (goes || now - past.Since < 0.05f)) _clockPassed[over] = now;
            }
            int broad = Mathf.Max(3, Mathf.RoundToInt(line.Width * Sprites.PixelsPerUnit)), length = Mathf.RoundToInt(line.Size * 2) * 8;

            // What it leaves behind it while it goes, and for a moment after.
            float fresh = goes ? 1 : 1 - Mathf.Clamp01((now - past.Since) / 0.2f);
            void Trail(int part, float at, float reach, float alpha)
            {
                var trail = Part(parts, part, trails);
                trail.sprite = Sprites.Get($"colossus/handtrail/{kind}/{length}/{broad}", () => ColossusArt.HandTrail(kind, length, broad), new Vector2(0, 0.5f));
                trail.transform.localPosition = middle;
                trail.transform.localRotation = Quaternion.Euler(0, 0, at);
                trail.transform.localScale = new Vector3(reach, 1, 1);
                trail.color = new Color(1, 1, 1, alpha);
            }
            if (sweep.Live && !sweep.Held)
            {
                if (kind == 0 && fresh > 0) Trail(4, angle - spin * 6, 0.97f, 0.7f * fresh);
                if (kind == 1 && fresh > 0)
                {
                    Trail(4, angle - spin * 3.5f, 0.9f, 0.75f * fresh);
                    Trail(5, angle - spin * 7, 0.7f, 0.45f * fresh);
                }
                if (kind == 2)
                {
                    // Dots where it stood at its last two numbers.
                    if (Mathf.Abs(Mathf.DeltaAngle(past.Was, angle)) > 2) Trail(4, past.Was, 1, 0.75f);
                    if (Mathf.Abs(Mathf.DeltaAngle(past.Before, angle)) > 2 && past.Before != past.Was) Trail(5, past.Before, 1, 0.35f);
                }
            }

            // Where it will stand next: its two sides and its end cut short on the floor there; and where it stands now.
            float jump = sweep.Rate != 0 ? sweep.Rate * Mathf.Max(0, waits) : sweep.NextRate * FloorHandJumps;
            if (sweep.Held || sweep.Rate == 0 && sweep.NextRate == 0) return;
            void Goal(int part, float at, float alpha)
            {
                var goal = Part(parts, part, DarkOrder + 13);
                goal.sprite = Sprites.Get($"colossus/handgoal/{broad}", () => ColossusArt.HandGoal(broad), new Vector2(1, 0.5f));
                goal.transform.localPosition = middle + WayOf(at) * line.Size;
                goal.transform.localRotation = Quaternion.Euler(0, 0, at);
                goal.transform.localScale = Vector3.one;
                goal.color = new Color(1, 1, 1, alpha);
            }
            Goal(6, angle + jump, 1);
            Goal(7, past.Rest, 0.5f);

            // The way it goes round: for the minute's a thin arc from it to there; for the second's a head fixed at its point.
            if (kind == 1)
                for (int i = 0; i < 9; i++)
                {
                    float share = (i + 1) / 10f;
                    var dot = Part(parts, 8 + i, DarkOrder + 13);
                    dot.sprite = Sprites.Centered(i == 8 ? "colossus/archead" : "colossus/arcstroke", () => i == 8 ? ColossusArt.HandHead() : ColossusArt.ArcStroke());
                    dot.transform.localPosition = middle + WayOf(angle + jump * share) * (line.Size * 0.62f);
                    dot.transform.localRotation = Quaternion.Euler(0, 0, angle + jump * share + 90 * spin);
                    dot.transform.localScale = Vector3.one;
                    dot.color = new Color(1, 0.94f, 0.8f, 0.35f + 0.6f * share);
                }
            else if (kind == 2)
            {
                var head = Part(parts, 8, DarkOrder + 13);
                var beside = new Vector3(-way.Y, way.X, 0) * spin;
                head.sprite = Sprites.Centered("colossus/handhead", ColossusArt.HandHead);
                head.transform.localPosition = middle + ahead * (line.Size - 0.5f) + beside * (line.Width / 2 + 0.3f);
                head.transform.localRotation = Quaternion.Euler(0, 0, angle + 90 * spin);
                head.transform.localScale = Vector3.one;
                head.color = Color.white;
            }

            // Before the hour's and the minute's go, light runs down them from the shoulder to the point, joint by joint.
            const float runs = 0.45f;
            if (kind < 2 && sweep.Rate == 0 && waits < runs)
            {
                float far = Mathf.Floor((1 - waits / runs) * 7) / 7;
                var light = Part(parts, 17, DarkOrder + 13);
                light.sprite = Sprites.Centered($"colossus/handlight/{kind}", () => ColossusArt.HandLight(kind));
                light.transform.localPosition = middle + ahead * (line.Size * (0.12f + 0.84f * far));
                light.transform.localRotation = Quaternion.Euler(0, 0, angle);
                light.transform.localScale = Vector3.one;
                light.color = Color.white;
            }
        }
    }
}
