using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The royal colossus, Astra (EB3, Docs/Bosses.md 시계 보스): a clock that stands in the middle of its own face.
    // Its two arms are the hour and minute hands, and point where the hands on the floor are; in its last phase a second
    // hand turns behind its back. It hangs in chains until they are cut, and its last blow stops time: the hall goes
    // grey, its spring winds back, and the hands let go all at once. ----
    sealed partial class WorldView
    {
        const string ColossusId = "royal_colossus";

        static readonly Color ColossusGold = new Color(1f, 0.84f, 0.38f);
        static readonly Color ColossusBright = new Color(1f, 0.96f, 0.78f);
        static readonly Color ColossusEye = new Color(0.43f, 0.89f, 1f);

        // Where each hand points (degrees, the hour's, the minute's, the second's), kept while it has none on the floor.
        readonly float[] _colossusHands = { 30, 150, 270 };
        readonly SpriteRenderer[] _colossusArms = new SpriteRenderer[3];
        Body _colossusBody;
        ColossusPose _colossusPose;
        int _colossusFrame;
        // Which act its sounds were last played for (when the state began, and which state).
        (float Since, BossState State) _colossusCued;
        bool _colossusVented;

        // Its wind-up and blow; what the sheet may add later by its shape.
        static void ColossusPoses(BossAttack attack, out ColossusPose windUp, out ColossusPose blow)
        {
            if (!ColossusArt.PosesOf(attack.Id, out windUp, out blow)) (windUp, blow) = (ColossusPose.BellGather, ColossusPose.BellRing);
        }

        // Which hand a line on the floor is (0 the hour's, 1 the minute's, 2 the second's): by its row, and when time
        // stops, when all three are of one row, by the order they were laid.
        int ColossusHandOf(HazardState line)
        {
            switch (AttackOf(line)?.Id)
            {
                case "hour_hand": return 0;
                case "minute_hand": return 1;
                case "second_hand": return 2;
            }
            int hand = 0;
            foreach (var view in _client.Hazards())
                if (view.State.Shape == HazardShape.Sweep && view.State.Cause == line.Cause && view.State.Id < line.Id) hand++;
            return Mathf.Min(2, hand);
        }

        // The arms follow the hands on the floor: at once while those turn, winding round to them while they stand.
        void FollowHands(Body body)
        {
            foreach (var view in _client.Hazards())
            {
                var line = view.State;
                if (line.Shape != HazardShape.Sweep || line.FromMonster) continue;
                int hand = ColossusHandOf(line);
                float to = line.Direction.Angle * Mathf.Rad2Deg;
                _colossusHands[hand] = Mathf.MoveTowardsAngle(_colossusHands[hand], to, (line.Sweep.Live ? 900 : 160) * Time.deltaTime);
            }
        }

        void AnimateColossus(Body body, Vec2 facing, bool dead)
        {
            var attack = body.BossAttack;
            float since = Time.time - body.BossSince;
            var pose = ColossusPose.Idle;
            int frame = Mathf.FloorToInt(Time.time / ColossusArt.FrameSeconds(pose)) % ColossusArt.FramesOf(pose);
            if (dead)
            {
                frame = 0;
            }
            else if (Entering(body))
            {
                if (body.BossState == BossState.Dormant)
                {
                    pose = ColossusPose.Chained;
                    frame = Mathf.FloorToInt(Time.time / ColossusArt.FrameSeconds(pose)) % ColossusArt.FramesOf(pose);
                    body.EnterFrame = -1;
                }
                else
                {
                    pose = ColossusPose.Enter;
                    frame = ColossusArt.FrameAt(pose, Mathf.Clamp01(since / body.EnterSeconds));
                    body.EnterFrame = frame;
                }
            }
            else if (body.BossState == BossState.Roar)
            {
                pose = ColossusPose.Roar;
                int frames = ColossusArt.FramesOf(pose), rise = ColossusArt.StrikeFrame(pose) + 4;
                int f = Mathf.FloorToInt(since / ColossusArt.FrameSeconds(pose));
                frame = f < rise ? f : rise + f % (frames - rise);
            }
            else if (body.BossState == BossState.Telegraph && attack != null)
            {
                ColossusPoses(attack, out var windUp, out var blow);
                float telegraph = TelegraphOf(body, attack);
                float swing = ColossusArt.StrikeFrame(blow) * ColossusArt.FrameSeconds(blow);
                float left = telegraph - since;
                if (left > swing) (pose, frame) = (windUp, ColossusArt.FrameAt(windUp, since / Mathf.Max(0.1f, telegraph - swing)));
                else (pose, frame) = (blow, Mathf.Clamp(Mathf.FloorToInt((swing - left) / ColossusArt.FrameSeconds(blow)), 0, Mathf.Max(0, ColossusArt.StrikeFrame(blow) - 1)));
            }
            else if (body.BossState == BossState.Recover && attack != null)
            {
                ColossusPoses(attack, out _, out var blow);
                int frames = ColossusArt.FramesOf(blow);
                int f = ColossusArt.StrikeFrame(blow) + Mathf.FloorToInt(since / ColossusArt.FrameSeconds(blow));
                if (blow == ColossusPose.NoonToll)
                {
                    // A stroke for each slice of the face as it bursts.
                    float gap = World.OrderBurstGap;
                    int stroke = Mathf.FloorToInt(since / gap);
                    if (stroke < Mathf.Max(1, attack.Count))
                    {
                        f = ColossusArt.StrikeFrame(blow) + Mathf.FloorToInt((since - stroke * gap) / ColossusArt.FrameSeconds(blow));
                        (pose, frame) = (blow, Mathf.Min(frames - 1, f));
                    }
                }
                else if (blow == ColossusPose.StopSweep)
                {
                    // Held in the sweep for as long as its hands go round, then the steam.
                    float sweep = (360 - World.StopGap) / Mathf.Max(1, attack.Count) / Mathf.Max(1, Mathf.Abs(attack.Speed));
                    int turning = 7;
                    f = since < sweep ? ColossusArt.StrikeFrame(blow) + Mathf.FloorToInt(since / sweep * (turning - ColossusArt.StrikeFrame(blow)))
                        : turning + Mathf.FloorToInt((since - sweep) / ColossusArt.FrameSeconds(blow));
                    if (f < frames) (pose, frame) = (blow, f);
                }
                else if (f < frames) (pose, frame) = (blow, f);
            }

            _colossusPose = pose;
            _colossusFrame = frame;
            int phase = Mathf.Clamp(body.BossPhase, 1, 3);
            if (!dead) FollowHands(body);
            PlaceArms(body, pose, frame, phase, facing.Angle * Mathf.Rad2Deg);
            int code = 1300000 + ((int)pose * 64 + frame) * 4 + phase;
            if (code == body.Frame) return;
            body.Frame = code;
            string key = $"colossus/{pose}/{frame}/{phase}";
            System.Func<PixelImage> draw = () => ColossusArt.Draw(pose, frame, phase);
            var pivot = new Vector2(0.5f, ColossusArt.Floor / (float)ColossusArt.Height);
            body.Shape.sprite = Sprites.Get(key, draw, pivot);
            body.Glow.sprite = Sprites.Get(key + "/white", () => draw().Silhouette(), pivot);
            body.Shape.flipX = body.Glow.flipX = false;
            body.Top = -body.Feet + ColossusArt.BodyHeight / (float)Sprites.PixelsPerUnit;
        }

        // The three arms at their shoulders, before or behind the body as they point.
        void PlaceArms(Body body, ColossusPose pose, int frame, int phase, float facing)
        {
            if (_colossusBody != body || _colossusArms[0] == null)
            {
                _colossusBody = body;
                for (int hand = 0; hand < 3; hand++) _colossusArms[hand] = Renderer(body.Shape.transform, "Colossus arm", null, Color.white);
            }
            for (int hand = 0; hand < 3; hand++)
            {
                var arm = _colossusArms[hand];
                arm.enabled = body.Shape.enabled && (hand < 2 || phase >= 3);
                if (!arm.enabled) continue;
                var reach = hand == 2 ? default : ColossusArt.ArmOf(pose, frame, hand == 1);
                var (turn, lift) = ColossusArt.Bins(reach, _colossusHands[hand], facing);
                bool hot = hand < 2 && ColossusArt.Hot(pose, frame);
                int which = hand;
                arm.sprite = Sprites.Centered($"colossus/arm/{hand}/{turn}/{lift}/{(hot ? 1 : 0)}", () => ColossusArt.Arm(which, turn, lift, hot));
                var (x, y) = ColossusArt.Shoulder(pose, frame, hand);
                arm.transform.localPosition = new Vector3(x / (float)Sprites.PixelsPerUnit, y / (float)Sprites.PixelsPerUnit, 0);
                arm.color = body.Shape.color;
                arm.sortingOrder = body.Shape.sortingOrder + (hand < 2 && ColossusArt.InFront(turn, lift) ? 1 : -1);
            }
        }

        // ---- What it gives off: steam, sparks between its teeth, dust shaken off the roof, and its sounds. ----

        void ColossusExtras(Body body, EntityView view)
        {
            float since = Time.time - body.BossSince;
            bool puff = Time.time >= body.DustAt;
            if (puff) body.DustAt = Time.time + 0.1f;
            var feet = body.Position;
            var heart = feet + new Vector3(0, 2.4f, 0);
            var attack = view.BossAttack;
            if (_colossusCued != (body.BossSince, view.BossState))
            {
                _colossusCued = (body.BossSince, view.BossState);
                _colossusVented = false;
                ColossusCue(view, attack, feet, heart);
            }
            float steam = ColossusArt.SteamOf(_colossusPose, _colossusFrame);
            if (steam > 0.3f && !_colossusVented)
            {
                _colossusVented = true;
                Hear(Sound.ColossusSteam, heart, 0.45f + 0.4f * steam);
            }
            if (!puff) return;
            if (steam > 0.3f)
                for (int side = -1; side <= 1; side += 2)
                    Chips(feet + new Vector3(side * 1.9f, 3.4f, 0), new Vector3(side * 0.6f, 1, 0), FxRamp.Mist, steam > 0.7f ? 3 : 1, 26, 40);
            if (view.BossState == BossState.Dormant) return;
            // Its teeth always turning: a spark out of its chest now and then, more as it heats.
            if (Random.value < (view.Phase >= 3 ? 0.4f : 0.1f)) Chips(heart + (Vector3)(Random.insideUnitCircle * 0.5f), Vector3.up, FxRamp.Gold, 1, 14, 160);
            if (view.BossState != BossState.Telegraph || attack == null) return;
            float progress = Mathf.Clamp01(since / TelegraphOf(body, attack));
            switch (attack.Id)
            {
                case "noon_bell":
                    // Dust off the roof as its arms go up, and light running to its heart.
                    var fall = feet + new Vector3(Random.Range(-7f, 7f), Random.Range(1f, 7f), 0);
                    Chips(fall, Vector3.down, FxRamp.Dust, 2, 26, 12);
                    var from = (Vector3)(Random.insideUnitCircle.normalized * 2.6f);
                    Chips(heart + from, -from, FxRamp.Gold, 2, 28, 16);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.02f + 0.05f * progress);
                    break;
                case "wind_back":
                    Chips(heart, Vector3.up, FxRamp.Gold, 2, 12, 360);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.03f + 0.03f * progress);
                    break;
                case "cog_shot":
                    Chips(heart + (Vector3)(Random.insideUnitCircle * 0.9f), Vector3.up * 0.4f, FxRamp.Gold, 1, 10, 120);
                    break;
                case "arm_slam":
                case "hour_bell":
                    Chips(feet + (Vector3)(Random.insideUnitCircle * 2f), Vector3.up, FxRamp.Dust, 1, 10, 60);
                    break;
            }
        }

        // The sound (and burst) an act begins with.
        void ColossusCue(EntityView view, BossAttack attack, Vector3 feet, Vector3 heart)
        {
            if (attack == null) return;
            if (view.BossState == BossState.Telegraph)
            {
                switch (attack.Id)
                {
                    case "noon_bell": Hear(Sound.ColossusNoonCharge, feet, 1); break;
                    case "wind_back": Hear(Sound.ColossusWind, feet, 1); break;
                    case "time_stop": Hear(Sound.ColossusTimeStop, feet, 1); break;
                    case "arm_slam":
                    case "hour_bell":
                    case "cog_shot": Hear(Sound.ColossusHand, feet, 0.7f); break;
                }
            }
            else if (view.BossState == BossState.Recover)
            {
                if (attack.Id == "cog_shot")
                {
                    Hear(Sound.ColossusCogs, feet, 1);
                    var ahead = new Vector3(view.Facing.X, view.Facing.Y, 0);
                    AddFlash(heart + ahead * 0.8f, 1.2f, ColossusBright, FlashKind.Impact);
                    Chips(heart + ahead * 0.8f, ahead, FxRamp.Steel, 8, 28, 60);
                }
                else if (attack.Id == "wind_back")
                {
                    Hear(Sound.ColossusWindBack, feet, 1);
                    AddFlash(heart, 1.8f, ColossusGold, FlashKind.Vortex);
                    Chips(heart, Vector3.up, FxRamp.Gold, 10, 26, 360);
                    Shockwave(feet, 4, ColossusGold);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.16f);
                }
            }
        }

        // Its way in, each new frame: the eyes, the head, the arms torn up out of the chains.
        void ColossusEntrance(Body body, int frame, int last, bool puff)
        {
            var heart = body.Position + new Vector3(0, 2.4f, 0);
            int torn = ColossusArt.StrikeFrame(ColossusPose.Enter);
            if (last < 0)
            {
                Hear(Sound.ColossusEntrance, body.Position, 1);
                AddFlash(body.Position + new Vector3(0, 4.4f, 0), 0.9f, ColossusEye, FlashKind.Sparkles);
            }
            if (frame < torn)
            {
                if (puff) Chips(body.Position + new Vector3(Random.Range(-2f, 2f), Random.Range(1f, 4f), 0), Vector3.down, FxRamp.Dust, 1, 16, 30);
                return;
            }
            if (last >= torn) return;
            for (int side = -1; side <= 1; side += 2) Chips(body.Position + new Vector3(side * 2.2f, 3.2f, 0), new Vector3(side, 1, 0), FxRamp.Steel, 10, 34, 120);
            AddFlash(heart, 2.2f, ColossusGold, FlashKind.Impact);
            Shockwave(body.Position, 6, ColossusGold, bold: true);
            Hear(Sound.ColossusChain, body.Position, 1);
            HearRoar(ColossusId, body.Position, 1);
            Thud(body, 0.35f, 1);
        }

        // ---- Where its blows land; false for anyone else's. ----

        bool ColossusLanded(HazardState hazard)
        {
            var (boss, id) = BlowOf(hazard);
            if (boss != ColossusId) return false;
            var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
            var c = new BossContext { Ramp = FxRamp.Gold, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu, Width = hazard.Width * Ppu, Seed = hazard.Id };
            void Shake(float most, float stop = 0)
            {
                if (!Settings.ScreenShake) return;
                _shake = Mathf.Max(_shake, most);
                if (stop > 0 && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, stop);
            }
            switch (id)
            {
                case "hour_bell":
                    // The bell in its chest: the ring of the floor it shakes, and a ring of gold running over it.
                    BlastLanded(hazard, FxRamp.Gold, sparks: false, chunks: false, light: false, wave: false);
                    c.Inner = hazard.Width * Ppu;
                    c.Ramp = FxRamp.Dust;
                    AddBossFx(BossFx.Rumble, at, c);
                    Shockwave(at, hazard.Size, ColossusGold, bold: true);
                    AddFlash(at + new Vector3(0, 2.4f, 0), 2.4f, ColossusBright, FlashKind.Ring);
                    Shake(0.22f, 0.05f);
                    Hear(Sound.ColossusBell, at, 1);
                    return true;
                case "arm_slam":
                    BlastLanded(hazard, FxRamp.Dust, sparks: false, light: false);
                    c.Ramp = FxRamp.Dust;
                    c.Big = true;
                    AddBossFx(BossFx.Slam, at, c);
                    Cracks(at, hazard.Size, 6);
                    Chips(at, Vector3.up, FxRamp.Steel, 6, 26, 140);
                    Shake(0.3f, 0.08f);
                    Hear(Sound.ColossusSlam, at, 1);
                    return true;
                case "noon_bell":
                    // A slice of the face: gold standing up out of its hour's plate, which stays cracked.
                    BlastLanded(hazard, FxRamp.Gold, sparks: false, chunks: false, light: false, wave: false);
                    var plate = hazard.Position + hazard.Direction * World.DialPlateReach;
                    var spot = new Vector3(plate.X, plate.Y, 0);
                    AddBossFx(BossFx.Column, spot, new BossContext { Ramp = FxRamp.Gold, Size = 1.9f * Ppu, Seed = hazard.Id, Big = true });
                    for (int i = 0; i < 4; i++)
                    {
                        var way = Vec2.FromAngle(hazard.Direction.Angle + (i % 2 == 0 ? -0.3f : 0.3f));
                        var side = hazard.Position + way * (i < 2 ? 5.2f : 10.8f);
                        AddBossFx(BossFx.Column, new Vector3(side.X, side.Y, 0), new BossContext { Ramp = FxRamp.Gold, Size = 1.1f * Ppu, Seed = hazard.Id * 7 + i }, -0.03f * (i + 1));
                    }
                    Shockwave(at, hazard.Size, ColossusGold);
                    CrackPlate(plate);
                    Shake(0.2f, 0.04f);
                    Hear(Sound.ColossusNoon, spot, 0.9f);
                    return true;
                case "time_stop":
                    // The hands going, or coming to rest; the green slice is none of its blows.
                    if (!hazard.Harmful) return true;
                    Chips(at + new Vector3(0, 1, 0), Vector3.up, FxRamp.Steel, 5, 30, 360);
                    Shake(0.2f);
                    return true;
            }
            return false;
        }

        // ---- Its fall: the spring running down, its arms dropping to six o'clock and its eyes going out. ----

        const float ColossusFallLie = 1.2f;
        const float ColossusFallFade = 1f;

        void ColossusFalls(Vector3 at)
        {
            var renderer = Renderer(_root.transform, "Fallen colossus", null, Color.white);
            renderer.transform.localPosition = at;
            renderer.sortingOrder = FootOrder(at.y);
            _falls.Add(new Fall { Renderer = renderer, Since = Time.time, Colossus = true });
            Hear(Sound.ColossusFall, at, 1);
            HearRoar(ColossusId, at, 0.8f);
            AddFlash(at + new Vector3(0, 2.4f, 0), 2.4f, ColossusBright, FlashKind.Impact);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.4f);
            if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.18f);
            ScreenFlash(Faded(ColossusBright, 0.3f), 0.18f);
        }

        // One frame of its fall; false once gone.
        bool UpdateColossusFall(Fall fall)
        {
            float age = Time.time - fall.Since;
            float down = ColossusArt.LengthOf(ColossusPose.Die);
            if (age > down + ColossusFallLie + ColossusFallFade)
            {
                Object.Destroy(fall.Renderer.gameObject);
                return false;
            }
            int frames = ColossusArt.FramesOf(ColossusPose.Die);
            int frame = age >= down ? frames - 1 : ColossusArt.FrameAt(ColossusPose.Die, age / down);
            var at = fall.Renderer.transform.localPosition;
            var heart = at + new Vector3(0, 1.9f, 0);
            if (frame != fall.Frame)
            {
                int last = fall.Frame;
                fall.Frame = frame;
                float second = Mathf.Round(_colossusHands[2] / 7.5f) * 7.5f;
                fall.Renderer.sprite = Sprites.Get($"colossus/fall/{frame}/{second}", () => ColossusArt.Whole(ColossusPose.Die, frame, 3, 200, 340, second),
                    new Vector2(0.5f, ColossusArt.WholeFloor / (float)ColossusArt.WholeHeight));
                if (frame < frames - 5) Chips(heart + (Vector3)(Random.insideUnitCircle * 1.4f), Vector3.up, frame % 2 == 0 ? FxRamp.Steel : FxRamp.Gold, 3, 26, 160);
                if (frame < frames - 8) Chips(at + new Vector3(frame % 2 == 0 ? -1.9f : 1.9f, 3, 0), Vector3.up, FxRamp.Mist, 2, 24, 40);
                int slumped = frames - 5;
                if (last < slumped && frame >= slumped)
                {
                    Hear(Sound.ColossusSlam, at, 0.8f);
                    Cracks(at, 3, 6);
                    AddFlash(at, 3, ColossusGold, FlashKind.Ring);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.3f);
                }
            }
            // Its core, shaking still, throws its sparks all to one side: something calls it.
            else if (age > down && age < down + ColossusFallLie && Random.value < Time.deltaTime * 14)
                Chips(heart + new Vector3(-0.4f, 0, 0), new Vector3(-1, 0.25f, 0), FxRamp.Cold, 1, 30, 12);
            fall.Renderer.color = new Color(1, 1, 1, 1 - Mathf.Clamp01((age - down - ColossusFallLie) / ColossusFallFade));
            return true;
        }

        // ---- Its hall: the great face, the toothed ring that carries (N8), the hours' plates, the chains, the ticking,
        // and the grey of stopped time. ----

        const float PlateCrackSeconds = 5;
        const int ChainLinks = 14;

        SpriteRenderer _clockFace, _clockRing, _clockGrey;
        readonly SpriteRenderer[] _clockPlates = new SpriteRenderer[World.DialPlates];
        readonly float[] _clockCracked = new float[World.DialPlates];
        readonly Dictionary<int, SpriteRenderer[]> _chains = new Dictionary<int, SpriteRenderer[]>();
        readonly List<int> _chainsGone = new List<int>();
        bool _clockShown;
        Vec2 _clockMiddle;
        float _clockTurn, _clockTickAt, _clockStill;
        bool _clockTock;

        // For the playtests.
        public bool ClockHallShown => _clockShown;
        public float ClockRingTurn => _clockTurn;
        public float TimeStillShown => _clockStill;
        public int ChainsShown => _chains.Count;
        public int PlatesCracked => _clockCracked.Count(at => at > 0 && Time.time - at < PlateCrackSeconds);
        public string ColossusPoseShown => _colossusBody == null ? "" : _colossusPose.ToString();

        void CrackPlate(Vec2 at)
        {
            for (int hour = 0; hour < World.DialPlates; hour++)
                if (Vec2.Distance(World.DialSpot(_clockMiddle, hour), at) < 1) _clockCracked[hour] = Time.time;
        }

        void DrawClockHall()
        {
            var shape = _client.DungeonHere?.Gate.Lair?.Id != ColossusId || _client.ArenaShapes.Count == 0 ? null
                : _client.ArenaShapes.OrderBy(a => Vec2.Distance(a.Middle, _client.Position)).First();
            bool here = shape != null && shape.Form == ArenaForm.Dial;
            if (here != _clockShown)
            {
                _clockShown = here;
                _clockStill = 0;
                System.Array.Clear(_clockCracked, 0, _clockCracked.Length);
                if (here) StandClock(shape.Middle);
                else foreach (var part in ClockParts()) if (part != null) part.enabled = false;
            }
            EntityView? boss = null;
            if (here)
                foreach (var other in _client.Others())
                    if (other.Kind == EntityKind.Boss && !other.IsDead && other.Boss?.Id == ColossusId) boss = other;
            DrawChains(here ? boss : null);
            if (!here) return;
            float belt = 0;
            int trodden = 0;
            foreach (var view in _client.Hazards())
                if (view.State.Shape == HazardShape.Belt) belt = view.State.Direction.X < 0 ? -1 : 1;
            foreach (var prop in _client.Props())
                if (prop.Kind == PropKind.Plate)
                    for (int hour = 0; hour < World.DialPlates; hour++)
                        if (Vec2.Distance(World.DialSpot(_clockMiddle, hour), prop.Position) < 0.6f) trodden |= (prop.Lit ? 0x1001 : 1) << hour;
            // As it carries a player standing in the middle of it.
            _clockTurn = Mathf.Repeat(_clockTurn + belt * World.BeltSpeed / ((World.BeltInner + World.BeltOuter) / 2) * Mathf.Rad2Deg * Time.deltaTime, 360);
            _clockRing.transform.localRotation = Quaternion.Euler(0, 0, _clockTurn);
            for (int hour = 0; hour < World.DialPlates; hour++)
            {
                int light = Mathf.CeilToInt(CrystalLight(World.DialSpot(_clockMiddle, hour)) * 3);
                bool cracked = _clockCracked[hour] > 0 && Time.time - _clockCracked[hour] < PlateCrackSeconds;
                // One that stops a hand: blue, breathing, and steady once stood on.
                int blue = (trodden >> hour & 0x1000) != 0 ? 3 : (trodden >> hour & 1) != 0 ? 1 + Mathf.FloorToInt(Mathf.PingPong(Time.time * 3, 1.99f)) : 0;
                int h = hour;
                _clockPlates[hour].sprite = Sprites.Centered($"colossus/plate/{hour}/{light}/{(cracked ? 1 : 0)}/{blue}", () => ColossusArt.Plate(h, light / 3f, cracked, blue / 3f));
            }
            // Time stopped: the grey comes over in half a second, and goes as the hands let go.
            bool stopped = boss is EntityView one && one.BossState == BossState.Telegraph && one.BossAttack?.Id == "time_stop";
            if (!stopped && _clockStill > 0.9f)
            {
                Hear(Sound.ColossusTimeGo, new Vector3(_clockMiddle.X, _clockMiddle.Y, 0), 1);
                ScreenFlash(Faded(ColossusBright, 0.22f), 0.15f);
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.3f);
            }
            _clockStill = Mathf.MoveTowards(_clockStill, stopped ? 1 : 0, Time.deltaTime * (stopped ? 2 : 5));
            _clockGrey.enabled = _clockStill > 0;
            if (_clockGrey.enabled)
            {
                var eye = _camera.transform.position - _root.transform.position;
                _clockGrey.transform.localPosition = new Vector3(eye.x, eye.y, 0);
                _clockGrey.color = new Color(0.42f, 0.44f, 0.48f, 0.55f * _clockStill);
            }
            Tick(boss, stopped);
        }

        // The great clock's ticking: a second apart, quicker with each phase; slower and slower as time stops.
        void Tick(EntityView? boss, bool stopped)
        {
            if (!(boss is EntityView one) || one.BossState == BossState.Dormant || Time.time < _clockTickAt) return;
            float apart = one.Phase >= 3 ? 0.5f : one.Phase == 2 ? 0.72f : 1;
            if (stopped) apart = Mathf.Lerp(apart, 1.4f, _clockStill);
            _clockTickAt = Time.time + apart;
            _clockTock = !_clockTock;
            if (stopped && _clockStill >= 1 && _colossusFrame > 8) return;
            Hear(_clockTock ? Sound.ColossusTock : Sound.ColossusTick, new Vector3(_clockMiddle.X, _clockMiddle.Y, 0), 0.4f);
        }

        IEnumerable<SpriteRenderer> ClockParts()
        {
            yield return _clockFace;
            yield return _clockRing;
            yield return _clockGrey;
            foreach (var plate in _clockPlates) yield return plate;
        }

        void StandClock(Vec2 middle)
        {
            _clockMiddle = middle;
            _clockTurn = 0;
            if (_clockFace == null)
            {
                _clockFace = Renderer(_root.transform, "Clock face", Sprites.Centered("colossus/face", ColossusArt.Face), Color.white);
                _clockFace.sortingOrder = 5;
                _clockRing = Renderer(_root.transform, "Clock ring", Sprites.Centered("colossus/ring", ColossusArt.Ring), Color.white);
                _clockRing.sortingOrder = 6;
                _clockGrey = Renderer(_root.transform, "Stopped time", Shapes.Square, Color.clear);
                _clockGrey.sortingOrder = DarkOrder + 4;
                _clockGrey.transform.localScale = new Vector3(60, 40, 1);
                for (int hour = 0; hour < World.DialPlates; hour++)
                {
                    _clockPlates[hour] = Renderer(_root.transform, "Clock plate", null, Color.white);
                    _clockPlates[hour].sortingOrder = 7;
                }
            }
            foreach (var part in ClockParts()) part.enabled = true;
            _clockGrey.enabled = false;
            _clockFace.transform.localPosition = _clockRing.transform.localPosition = new Vector3(middle.X, middle.Y, 0);
            for (int hour = 0; hour < World.DialPlates; hour++)
            {
                var at = World.DialSpot(middle, hour);
                _clockPlates[hour].transform.localPosition = new Vector3(at.X, at.Y, 0);
            }
        }

        // The chains that hold it asleep: links hanging from its shoulders to each stake, gone to pieces as one is cut.
        void DrawChains(EntityView? boss)
        {
            _chainsGone.Clear();
            _chainsGone.AddRange(_chains.Keys);
            if (boss is EntityView one && one.BossState == BossState.Dormant)
                foreach (var prop in _client.Props())
                {
                    if (prop.Kind != PropKind.Lamp || prop.Lit) continue;
                    _chainsGone.Remove(prop.Id);
                    if (!_chains.TryGetValue(prop.Id, out var links))
                    {
                        _chains[prop.Id] = links = new SpriteRenderer[ChainLinks];
                        for (int i = 0; i < ChainLinks; i++)
                        {
                            bool edge = i % 2 == 1;
                            links[i] = Renderer(_root.transform, "Chain", Sprites.Centered($"colossus/link/{edge}", () => ColossusArt.Link(edge)), Color.white);
                        }
                    }
                    var stake = new Vector3(prop.Position.X, prop.Position.Y, 0);
                    var held = new Vector3(one.Position.X, one.Position.Y, 0);
                    // To the shoulder on its side, or the middle of the back for one straight before or behind it.
                    float out_ = Mathf.Clamp((stake.x - held.x) / 3, -1, 1) * 1.9f;
                    var last = stake + new Vector3(0, 0.7f, 0);
                    for (int i = 0; i < ChainLinks; i++)
                    {
                        float t = (i + 0.5f) / ChainLinks;
                        float sway = Mathf.Sin(Time.time * 1.3f + prop.Id + t * 3) * 0.05f;
                        var at = new Vector3(Mathf.Lerp(stake.x, held.x + out_, t), Mathf.Lerp(stake.y + 0.7f, held.y + 3f, t) - 2.2f * t * (1 - t) + sway, 0);
                        links[i].transform.localPosition = at;
                        links[i].transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(at.y - last.y, at.x - last.x) * Mathf.Rad2Deg);
                        links[i].sortingOrder = FootOrder(Mathf.Lerp(stake.y, held.y - 0.1f, t));
                        // Drawn long enough to meet the next one.
                        links[i].transform.localScale = new Vector3(Mathf.Clamp((at - last).magnitude * Sprites.PixelsPerUnit / ColossusArt.LinkWidth * 1.05f, 0.8f, 1.8f), 1, 1);
                        last = at;
                    }
                }
            foreach (int id in _chainsGone)
            {
                bool cut = boss != null;
                foreach (var link in _chains[id])
                    if (cut) _bits.Add(new Bit { Renderer = link, Velocity = new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(-4f, -1f), 0), Color = Color.white, Life = 0.8f, Drag = 3 });
                    else Object.Destroy(link.gameObject);
                _chains.Remove(id);
                if (cut && Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.15f);
            }
        }
    }
}
