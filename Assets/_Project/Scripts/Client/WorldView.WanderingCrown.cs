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
        const float CrownOnHead = 2f;

        readonly List<WraithStroke> _wraithStrokes = new List<WraithStroke>();
        readonly HashSet<int> _wraithSeen = new HashSet<int>();
        readonly Dictionary<int, float> _wraithStruck = new Dictionary<int, float>();

        Body _wraithBody;

        // What the crown is about: the soonest beat's name, how wide its safe middle is, and when that lands.
        string _crownWay = "";
        float _crownInner, _crownUntil;
        // Where it is drawn, how high over the floor, and when it was last there (for the wraith's fall).
        Vector3 _crownShown;
        float _crownHigh, _crownDrawnAt = -10, _crownTrailAt;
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
            _wraithBody = body;
            _wraithSeen.Clear();
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                var (boss, _) = BlowOf(hazard);
                if (boss != CrownWraithId || !(BeatOf(hazard) is BossBeat beat)) continue;
                string name = CrownWraithArt.WayOf(beat.Id);
                float lands = now + (1 - view.Progress) * hazard.Duration / World.TicksPerSecond;
                if (name != "image" && lands < soonest)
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

        // Its pose for the gestures on their way, turned to its own blow.
        bool WraithStrokePose(ref int sector, ref CrownWraithPose pose, ref int frame)
        {
            if (!CrownWraithArt.StrokeFrame(_wraithStrokes, Time.time, out var struck, out int at, out var stroke)) return false;
            (pose, frame) = (struck, at);
            if (stroke.Way.Length > 0.3f) sector = SectorOf(stroke.Way);
            return true;
        }

        // How high over the floor the crown stands for what it is about.
        static float CrownHeight(string way) => way switch
        {
            "claw" => 0.9f,
            "rod" or "fork" or "twig" => 1.9f,
            "bend" or "link" => 0.8f,
            "brand" or "all" => 1.4f,
            "bow" or "court" => CrownOnHead,
            "seat" or "close" or "hunt" or "hold" => 0,
            _ => 1.2f,
        };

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
            string way = crown.Lit ? _crownWay : "";
            var before = _crownShown;
            _crownShown = Vector3.Lerp(_crownShown, at, 1 - Mathf.Exp(-dt * 18));
            _crownHigh = Mathf.Lerp(_crownHigh, CrownHeight(way) + (way == "" ? 0.12f * Mathf.Sin(now * 2.4f) : 0), 1 - Mathf.Exp(-dt * 12));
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
            bool sunk = there && (way == "hunt" || way == "hold" || way == "close") && _crownHigh < 0.25f;
            int turn = Mathf.FloorToInt(now * (crown.Lit ? 14 : 4)) % CrownWraithArt.CrownFrames;
            bool lit = crown.Lit;
            sprite.sprite = Sprites.Get($"wraith/crown/{turn}/{lit}/{sunk}", () => CrownWraithArt.Loose(turn, lit, sunk), new Vector2(0.5f, CrownWraithArt.CrownPivot));
            sprite.transform.localPosition = lifted;
            sprite.sortingOrder = sunk ? 34 : FootOrder(_crownShown.y) + (way == "bow" || way == "court" ? 2 : 0);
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
                Chips(lifted + new Vector3(0, 0.7f, 0) + (Vector3)(Random.insideUnitCircle * 0.5f), Vector3.up, sunk ? FxRamp.Spirit : FxRamp.Bolt, 1, 16, 90);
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

        // It has run after its crown faster than is seen: its silhouette left all along the way.
        void WraithRan(Vec2 from, Vec2 to)
        {
            var body = _wraithBody;
            if (body?.Glow == null || WhiteOf(body) == null) return;
            for (int k = 0; k < 6; k++)
            {
                var color = k % 2 == 0 ? new Color(0.75f, 1f, 0.92f, 0.55f) : new Color(1f, 0.95f, 0.7f, 0.42f);
                var ghost = Renderer(_root.transform, "Wraith afterimage", body.Glow.sprite, color);
                ghost.transform.localPosition = Vector3.Lerp(At3(from), At3(to), (k + 0.5f) / 6);
                ghost.flipX = to.X < from.X;
                ghost.sortingOrder = FootOrder(ghost.transform.localPosition.y) - 1;
                _bits.Add(new Bit { Renderer = ghost, Velocity = Vector3.up * 0.3f, Color = color, Life = 0.24f + 0.05f * k });
            }
        }

        // Where one of its beats lands. A beat of many marks (from every herald, on every brand) is heard and felt once.
        bool WraithBeatLanded(HazardState hazard, BossBeat beat)
        {
            var at = At3(hazard.Position);
            bool once = KyleOnce(_wraithStruck, hazard.Cause * 256 + hazard.Beat, 0.2f);
            string way = CrownWraithArt.WayOf(beat.Id);
            if (once && !CrownWraithArt.RunsOn(beat.Id)) WraithGestures++;
            // Gold what the crown does (a bow is its wearer's, though it has gone on to the next by then), pale what is the wraith's own or its drowned ones'.
            bool crowns = way == "bow" || _crownDrawnAt > Time.time - 0.5f && ((Vector2)(at - _crownShown)).magnitude < 1.5f;
            var c = new BossContext { Ramp = crowns ? FxRamp.Gold : FxRamp.Spirit, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu, Width = hazard.Width * Ppu, Seed = hazard.Id };
            void Jolt(float stop, float shake)
            {
                if (!once) return;
                if (stop > 0 && Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, stop);
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, shake);
            }
            // The tide outside the seat is the whole hall: burnt as faint as a finisher's, so it does not wash the screen out.
            BlastLanded(hazard, way == "claw" || way == "bow" || way == "court" ? c.Ramp : way == "edge" || way == "miss" || way == "drag" ? FxRamp.Gold : way == "hunt" || way == "hold" || way == "seat" ? FxRamp.Spirit : FxRamp.Bolt,
                sparks: false, chunks: false, light: false, wave: false, strength: way == "seat" ? FinisherBlastStrength : 1);
            switch (way)
            {
                case "claw":
                case "bow":
                case "court":
                    // Its hand's, or the crown's.
                    c.Width = hazard.Width;
                    AddBossFx(BossFx.CrownClaw, at, c);
                    Jolt(way == "court" ? 0.08f : 0.05f, way == "court" ? 0.36f : 0.2f);
                    if (once)
                    {
                        Hear(Sound.Hit, at, 0.8f);
                        Hear(crowns ? Sound.CrownTurns : Sound.Zap, at, 0.7f);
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
                case "link":
                    c.Big = crowns || way == "link";
                    AddBossFx(BossFx.CrownBend, at, c);
                    if (crowns) CrownStrikes++;
                    Jolt(0.04f, 0.22f);
                    if (once) Hear(Sound.Zap, at, 0.9f);
                    if (crowns && KyleOnce(_wraithStruck, -2, 0.2f)) Hear(Sound.CrownTurns, at);
                    return true;
                case "edge":
                {
                    var end = hazard.Position + hazard.Direction * hazard.Size;
                    AddBossFx(BossFx.CrownDash, at, c);
                    WraithRan(hazard.Position, end);
                    Jolt(0.03f, 0.2f);
                    if (once) Hear(Sound.Dash, MiddleOf(hazard), 1);
                    return true;
                }
                case "miss":
                {
                    // Where the crown went on to is where the gold flies.
                    var gone = _crownShown - at;
                    if (((Vector2)gone).magnitude > 1) c.Dir = Mathf.Atan2(gone.y, gone.x) * Mathf.Rad2Deg;
                    AddBossFx(BossFx.CrownMiss, at, c);
                    Jolt(0.03f, 0.24f);
                    if (once)
                    {
                        Hear(Sound.Hit, at, 0.8f);
                        Hear(Sound.CrownTurns, at, 0.8f);
                    }
                    return true;
                }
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
                        Hear(Sound.CrownHand, MiddleOf(hazard), 0.9f);
                        Hear(Sound.CrownTurns, At3(hazard.Position + hazard.Direction * hazard.Size), 1);
                    }
                    return true;
                default:
                    // A brand coming down where the crown rode, or all of them at once.
                    c.Ramp = FxRamp.Bolt;
                    c.Big = true;
                    AddBossFx(BossFx.Thunder, at, c);
                    if (way == "brand") CrownStrikes++;
                    Jolt(way == "all" ? 0.08f : 0.03f, way == "all" ? 0.4f : 0.22f);
                    if (once) Hear(Sound.CrownStruck, at);
                    return true;
            }
        }

        static Vector3 MiddleOf(HazardState hazard) => At3(hazard.Position + hazard.Direction * (hazard.Size / 2));
    }
}
