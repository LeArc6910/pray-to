using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The crown wraith's wandering crown on the screen (Docs/BossRemake.md 4): the crown off its head, going where
    // its blows will come from and burning once it is there, set down as a wall, sunk in the floor or worn by another; the
    // wraith, bare-headed, making a gesture for each thing it has its crown do; and what comes of it. The rules are
    // World.CrownWraith.cs. ----
    sealed partial class WorldView
    {
        const string CrownWraithId = "crown_wraith";
        // Marks of one gesture come within this long of each other; the crown keeps to what it did this long after.
        const float WraithOneBeat = 0.25f, CrownKeeps = 0.35f;
        // How far up its head carries it, in tiles.
        const float CrownOnHead = 2f, CrownOverPair = 1.7f;

        readonly List<WraithStroke> _wraithStrokes = new List<WraithStroke>();
        readonly HashSet<int> _wraithSeen = new HashSet<int>();
        readonly Dictionary<int, float> _wraithStruck = new Dictionary<int, float>();

        // What the crown is about: the soonest beat's name, how wide its safe middle is, and when that lands.
        string _crownWay = "";
        float _crownInner, _crownUntil;
        // Where it is drawn, how high over the floor, and when it was last there (for the wraith's fall).
        Vector3 _crownShown;
        float _crownHigh, _crownDrawnAt = -10, _crownTrailAt;
        // Its king lies spent and it on the floor by him, out.
        bool _wraithDown;
        SpriteRenderer _crownShadow;

        // For the playtests: gestures made on a beat, crowns drawn now, times it was struck or turned a lance, and set down.
        public int WraithGestures { get; private set; }
        public int CrownsShown { get; private set; }
        public int CrownStrikes { get; private set; }
        public int CrownSeats { get; private set; }

        // The marks on the floor made into gestures to come, and into what the crown is about. Ones called off are dropped.
        void TrackWraithStrokes(Body body)
        {
            float now = Time.time, soonest = float.MaxValue;
            string way = null;
            float inner = 0;
            _wraithSeen.Clear();
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                var (boss, _) = BlowOf(hazard);
                if (boss != CrownWraithId || !(BeatOf(hazard) is BossBeat beat)) continue;
                string name = CrownWraithArt.WayOf(beat.Id);
                float lands = now + (1 - view.Progress) * hazard.Duration / World.TicksPerSecond;
                if (name != "image" && name != "core" && name != "rim" && lands < soonest)
                {
                    soonest = lands;
                    (way, inner) = (name, hazard.Width);
                }
                if (CrownWraithArt.RunsOn(beat.Id)) continue;
                _wraithSeen.Add(hazard.Cause * 256 + hazard.Beat);
                // Its own blow turns it that way; one of the crown's does not.
                bool own = Vector2.Distance(new Vector2(hazard.Position.X, hazard.Position.Y), body.Position) < 1.2f && hazard.Shape != HazardShape.Ring;
                var known = _wraithStrokes.FirstOrDefault(s => s.Cause == hazard.Cause && Mathf.Abs(s.Lands - lands) < WraithOneBeat);
                if (known == null)
                {
                    known = new WraithStroke(hazard.Cause, hazard.Beat, now, lands, CrownWraithArt.BlowOfBeat(beat.Id), Vec2.Zero);
                    _wraithStrokes.Add(known);
                }
                if (own) known.Way = hazard.Direction;
            }
            _wraithStrokes.RemoveAll(s => now > s.Lands + 1.2f || s.Lands > now + 0.1f && !_wraithSeen.Contains(s.Cause * 256 + s.Beat));
            _wraithStrokes.Sort((a, b) => a.Lands.CompareTo(b.Lands));
            if (way == null)
            {
                if (now > _crownUntil) _crownWay = "";
                return;
            }
            // It stays with what has just landed a moment before it turns to the next.
            if (way != _crownWay && now < _crownUntil && _crownUntil - now < CrownKeeps) return;
            (_crownWay, _crownInner, _crownUntil) = (way, inner, soonest + CrownKeeps);
        }

        // Its pose for the gestures on their way, turned to its own blow. winds: the seconds left of a wind-up.
        bool WraithStrokePose(BossMotion m, ref int sector, ref CrownWraithPose pose, ref int frame, ref float winds)
        {
            if (!CrownWraithArt.StrokeFrame(_wraithStrokes, Time.time, out var struck, out int at, out var stroke)) return false;
            (pose, frame) = (struck, at);
            if (stroke.Lands > Time.time && pose != stroke.Blow)
                winds = Mathf.Max(0, stroke.Lands - Time.time - Mathf.Max(1, CrownWraithArt.StrikeFrame(stroke.Blow)) * CrownWraithArt.FrameSeconds(stroke.Blow, 0));
            if (stroke.Way.Length > 0.3f) sector = Steady(m, stroke.Way);
            return true;
        }

        // How high over the floor the crown stands for what it is about.
        static float CrownHeight(string way) => way switch
        {
            "claw" => 0.9f,
            "rod" or "fork" or "twig" => 1.9f,
            "bend" or "back" or "fore" => 0.8f,
            "brand" or "eye" => 1.4f,
            "swap" => 1.5f,
            // Over the heads of the pair it has sat down on.
            "waltz" or "cut" => CrownOverPair,
            "meet" => 0.2f,
            "seat" or "close" or "hunt" or "toe" or "hold" => 0,
            _ => 1.2f,
        };

        int _crownTurn;

        void DrawCrown(PropState crown, SpriteRenderer sprite, Vec2 was)
        {
            float now = Time.time, dt = Time.deltaTime;
            var at = At3(crown.Position);
            if (now - _crownDrawnAt > 0.5f)
            {
                // Just off its head.
                (_crownShown, _crownHigh) = (at, CrownOnHead);
                Hear(Sound.CrownLeaves, at, 0.9f);
                AddFlash(at + new Vector3(0, CrownOnHead, 0), 0.8f, WraithBolt, FlashKind.Impact);
            }
            _crownDrawnAt = now;
            CrownsShown++;
            string way = crown.Lit && !_wraithDown ? _crownWay : "";
            var before = _crownShown;
            _crownShown = Vector3.Lerp(_crownShown, at, 1 - Mathf.Exp(-dt * 18));
            _crownHigh = Mathf.Lerp(_crownHigh, _wraithDown ? 0 : CrownHeight(way) + (way == "" ? 0.12f * Mathf.Sin(now * 2.4f) : 0), 1 - Mathf.Exp(-dt * 12));
            bool there = (at - _crownShown).magnitude < 0.5f;
            var lifted = _crownShown + new Vector3(0, _crownHigh, 0);

            if (_crownShadow == null)
                _crownShadow = Renderer(_root.transform, "Crown shadow", Sprites.Centered("shadow/22", () => CreatureArt.Shadow(22)), new Color(1, 1, 1, 0.8f));
            _crownShadow.transform.localPosition = _crownShown;
            _crownShadow.sortingOrder = 33;

            if (there && way == "seat" && _crownHigh < 0.35f)
            {
                // Grown wide round the one safe place, in a few steps of growing.
                int full = Mathf.RoundToInt(_crownInner * Ppu), grown = Mathf.Clamp(Mathf.CeilToInt((0.35f - _crownHigh) / 0.35f * 4), 1, 4);
                int radius = full * grown / 4, step = Mathf.FloorToInt(now * 5) % CrownWraithArt.CrownFrames;
                sprite.sprite = Sprites.Centered($"wraith/seat/{radius}/{step}", () => CrownWraithArt.Seat(radius, step));
                sprite.transform.localPosition = _crownShown;
                sprite.sortingOrder = 34;
                _crownShadow.enabled = false;
                return;
            }
            bool sunk = there && (way == "hunt" || way == "toe" || way == "hold" || way == "close") && _crownHigh < 0.25f;
            bool lit = crown.Lit && !_wraithDown;
            int turn = _wraithDown ? 0 : Mathf.FloorToInt(now * (lit ? 14 : 4)) % CrownWraithArt.CrownFrames;
            _crownTurn = turn;
            sprite.sprite = Sprites.Get($"wraith/crown/{turn}/{lit}/{sunk}", () => CrownWraithArt.Loose(turn, lit, sunk), new Vector2(0.5f, CrownWraithArt.CrownPivot));
            sprite.transform.localPosition = lifted;
            sprite.sortingOrder = sunk ? 34 : FootOrder(_crownShown.y) + (way == "waltz" || way == "cut" ? 2 : 0);
            _crownShadow.enabled = !sunk;

            // Gold left behind it as it is sent somewhere, and sparks off it as it burns.
            if ((_crownShown - before).magnitude > dt * 5 && now >= _crownTrailAt)
            {
                _crownTrailAt = now + 0.035f;
                var color = new Color(1f, 0.85f, 0.4f, 0.45f);
                var ghost = Renderer(_root.transform, "Crown afterimage", sprite.sprite, color);
                ghost.transform.localPosition = lifted;
                ghost.sortingOrder = sprite.sortingOrder - 1;
                _bits.Add(new Bit { Renderer = ghost, Color = color, Life = 0.28f });
            }
            if (lit && KyleOnce(_wraithStruck, -1, 0.09f))
                Chips(lifted + new Vector3(0, 0.7f, 0) + (Vector3)(Random.insideUnitCircle * 0.5f), Vector3.up, sunk ? FxRamp.Spirit : FxRamp.Gold, 1, 16, 90);
        }

        void HideCrown()
        {
            if (_crownShadow != null) Object.Destroy(_crownShadow.gameObject);
            _crownShadow = null;
        }

        // Left on the floor where it hung when the wraith fell, its fire out.
        bool CrownFalls()
        {
            if (Time.time - _crownDrawnAt > 1) return false;
            _crownDrawnAt = -10;
            var crown = Renderer(_root.transform, "Fallen crown", Sprites.Get("wraith/crown/0/False/False", () => CrownWraithArt.Loose(0, false), new Vector2(0.5f, CrownWraithArt.CrownPivot)), Color.white);
            crown.transform.localPosition = _crownShown;
            crown.sortingOrder = FootOrder(_crownShown.y);
            _bits.Add(new Bit { Renderer = crown, Color = Color.white, Life = 3.2f, LateFade = true });
            Bits(_crownShown, Vector3.up, WraithBolt, 3);
            AddFlash(_crownShown, 1.2f, WraithSoul, FlashKind.Ring);
            return true;
        }

        // Where one of its beats lands. A beat of many marks (from every dancer, on every brand) is heard and felt once.
        bool WraithBeatLanded(HazardState hazard, BossBeat beat)
        {
            var at = At3(hazard.Position);
            bool once = KyleOnce(_wraithStruck, hazard.Cause * 256 + hazard.Beat, 0.2f);
            string way = CrownWraithArt.WayOf(beat.Id);
            if (once && !CrownWraithArt.RunsOn(beat.Id)) WraithGestures++;
            // Whether it is the crown's own blow, not one of its dancers'.
            bool crowns = _crownDrawnAt > Time.time - 0.5f && ((Vector2)(at - _crownShown)).magnitude < 1.5f;
            var c = new BossContext { Ramp = way == "image" ? FxRamp.Spirit : FxRamp.Gold, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu, Width = hazard.Width * Ppu, Seed = hazard.Id };
            void Jolt(float stop, float shake)
            {
                if (!once) return;
                if (stop > 0 && Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, stop);
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, shake);
            }
            // The tide outside the seat is the whole hall: burnt as faint as a finisher's, so it does not wash the screen out.
            // The steps of the court and the storm's closing burn nothing: they have a picture of their own, and what is told
            // or seen next lies under it.
            if (way != "waltz" && way != "rim" && way != "eye") BlastLanded(hazard, way == "image" || way == "hunt" || way == "hold" ? FxRamp.Spirit : FxRamp.Gold,
                sparks: false, chunks: false, light: false, wave: false, strength: way == "seat" || way == "core" ? FinisherBlastStrength : 1);
            if (SceneOf(hazard) is CrownStorm storm) storm.Struck(hazard, beat);
            switch (way)
            {
                case "claw":
                    c.Width = hazard.Width;
                    AddBossFx(BossFx.CrownClaw, at, c);
                    Jolt(0.05f, 0.2f);
                    if (once)
                    {
                        Hear(Sound.Hit, at, 0.8f);
                        Hear(Sound.CrownTurns, at, 0.7f);
                    }
                    return true;
                case "image":
                    c.Ramp = FxRamp.Spirit;
                    if (hazard.Shape == HazardShape.Cone)
                    {
                        c.Width = hazard.Width;
                        AddBossFx(BossFx.CrownClaw, at, c);
                    }
                    else AddBossFx(BossFx.CrownDash, at, c);
                    if (once) Hear(Sound.CloneBreak, at, 0.5f);
                    return true;
                case "rod":
                    AddBossFx(BossFx.CrownRod, at, c);
                    CrownStrikes++;
                    Jolt(0.05f, 0.28f);
                    if (once) Hear(Sound.CrownStruck, at);
                    return true;
                case "fork":
                case "twig":
                {
                    // Run along the floor from the crown, or for the further ones from halfway back.
                    var back = _crownShown - at;
                    c.Dir = Mathf.Atan2(back.y, back.x) * Mathf.Rad2Deg;
                    c.Width = back.magnitude * (way == "twig" ? 0.55f : 1) * Ppu;
                    AddBossFx(BossFx.CrownFork, at, c);
                    Jolt(0, 0.18f);
                    if (once) Hear(Sound.Thunder, at, way == "twig" ? 0.55f : 0.75f);
                    return true;
                }
                case "bend":
                case "back":
                case "fore":
                    c.Big = crowns || way != "bend";
                    AddBossFx(BossFx.CrownBend, at, c);
                    if (crowns) CrownStrikes++;
                    Jolt(0.04f, 0.22f);
                    if (once) Hear(Sound.Zap, at, 0.9f);
                    if (crowns && KyleOnce(_wraithStruck, -2, 0.2f)) Hear(Sound.CrownTurns, at);
                    return true;
                // Whoever stood at its start has run down it.
                case "swap":
                case "cut":
                {
                    AddBossFx(BossFx.CrownDash, at, c);
                    DancerRan(hazard.Position, hazard.Position + hazard.Direction * hazard.Size);
                    Jolt(0.03f, 0.2f);
                    if (once) Hear(Sound.Dash, CrownMiddleOf(hazard), 1);
                    return true;
                }
                case "meet":
                    AddBossFx(BossFx.CrownMeet, at, c);
                    Jolt(0.03f, 0.26f);
                    if (once)
                    {
                        Hear(Sound.Hit, at, 0.8f);
                        Hear(Sound.CrownTurns, at, 0.8f);
                    }
                    return true;
                case "toe":
                    AddBossFx(BossFx.CrownToe, at, c);
                    Jolt(0.02f, 0.18f);
                    if (once)
                    {
                        Hear(Sound.Hit, at, 0.6f);
                        Hear(Sound.WaltzShort, at, 1);
                    }
                    return true;
                case "seat":
                    c.Inner = hazard.Width * Ppu;
                    AddBossFx(BossFx.CrownSeat, at, c);
                    CrownSeats++;
                    Jolt(0.06f, 0.36f);
                    if (once) Hear(Sound.CrownSits, at);
                    return true;
                case "close":
                    AddBossFx(BossFx.CrownClose, at, c);
                    Jolt(0.06f, 0.32f);
                    if (once) Hear(Sound.CrownShuts, at);
                    return true;
                case "hunt":
                case "hold":
                    c.Big = way == "hold";
                    AddBossFx(BossFx.CrownHand, at, c);
                    Jolt(c.Big ? 0.06f : 0, c.Big ? 0.34f : 0.14f);
                    if (once)
                    {
                        Hear(Sound.CrownHand, at, c.Big ? 1 : 0.8f);
                        if (c.Big) Hear(Sound.CrownShuts, at, 0.8f);
                    }
                    return true;
                case "drag":
                    AddBossFx(BossFx.CrownDrag, at, c);
                    Jolt(0.06f, 0.36f);
                    if (once)
                    {
                        Hear(Sound.CrownHand, CrownMiddleOf(hazard), 0.9f);
                        Hear(Sound.CrownTurns, At3(hazard.Position + hazard.Direction * hazard.Size), 1);
                    }
                    return true;
                // The court's step, over all of the floor (its picture is CrownBallroom's, WorldView.CrownWraith.Ultimates.cs).
                case "waltz":
                {
                    bool first = beat.Id == "waltz" || beat.Id == "waltz4" || beat.Id == "waltz7";
                    if (SceneOf(hazard) is CrownBallroom hall) hall.Steps(hazard, beat);
                    Jolt(first ? 0.05f : 0.02f, first ? 0.34f : 0.2f);
                    if (once)
                    {
                        Hear(first ? Sound.WaltzLong : Sound.WaltzShort, at, 1);
                        Hear(first ? Sound.CrownTurns : Sound.Hit, at, first ? 0.7f : 0.5f);
                    }
                    return true;
                }
                case "core":
                case "rim":
                    return true;
                // The hall struck but for the storm's own eye (CrownStorm's picture).
                case "eye":
                    CrownStrikes++;
                    Jolt(0.09f, 0.42f);
                    if (once)
                    {
                        Hear(Sound.Thunder, at, 1);
                        Hear(Sound.CrownStruck, at, 0.8f);
                    }
                    return true;
                default:
                    // A brand coming down where the crown rode.
                    c.Plain = way == "brand";
                    AddBossFx(BossFx.CrownRod, at, c);
                    if (way == "brand") CrownStrikes++;
                    Jolt(0.03f, 0.22f);
                    if (once) Hear(Sound.CrownStruck, at);
                    return true;
            }
        }

        static Vector3 CrownMiddleOf(HazardState hazard) => At3(hazard.Position + hazard.Direction * (hazard.Size / 2));
    }
}
