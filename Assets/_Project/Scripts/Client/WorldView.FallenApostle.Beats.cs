using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The apostle on the beats of its attacks (Docs/BossRework.md 4.7): the strokes its body follows as the marks
    // tell them; feathers that fly out and stand where they strike, and fly back to the lamp that burns as their line
    // falls; the light going from lamp to lamp; a dart of it beside every stuck feather, the way that one would go; and
    // the shades that spare you from the judgment. The rules are World.FallenApostle.Quills.cs. ----
    sealed partial class WorldView
    {
        const float ApostleOneBeat = 0.3f;
        const float ThrowSeconds = 0.2f, RecallSeconds = 0.24f;
        const int MostThrown = 150, ApostleShadeOrder = 36, ApostleGlintOrder = 37;

        readonly List<ApostleStroke> _apostleStrokes = new List<ApostleStroke>();
        readonly HashSet<int> _apostleSeen = new HashSet<int>();
        readonly Dictionary<int, float> _apostleStruck = new Dictionary<int, float>();
        // Where lines that come back start from this moment: the feathers they are for are lit.
        readonly List<Vec2> _apostleCalled = new List<Vec2>();
        Vector3? _apostleLampAt;
        // The lamps that burn while light and shade are told from them: one, or the two of the last judgment.
        readonly List<Vector3> _apostleLit = new List<Vector3>();

        // For the playtests: strokes it swung, feathers thrown and called back, times the light moved, white feathers
        // touched, shades on the floor, darts of light beside its feathers, and judgments that fell.
        public int ApostleSwings { get; private set; }
        public int ApostleThrown { get; private set; }
        public int ApostleRecalled { get; private set; }
        public int ApostleLightMoves { get; private set; }
        public int ApostleStills { get; private set; }
        public int ApostleShades { get; private set; }
        public int ApostleGlints { get; private set; }
        public int ApostleJudged { get; private set; }

        // The whole of an attack's beats, to its last landing.
        static float ApostleRuns(BossAttack attack)
        {
            float end = 0;
            foreach (var beat in attack.Beats) end = Mathf.Max(end, beat.At + beat.Tell + (beat.Again - 1) * beat.Every);
            return end;
        }

        // ---- The strokes ----

        void TrackApostleStrokes(Body body)
        {
            float now = Time.time;
            var feet = body.Position;
            _apostleSeen.Clear();
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                var (boss, id) = BlowOf(hazard);
                if (boss != ApostleId || hazard.Warning == AttackWarning.Safe || !(BeatOf(hazard) is BossBeat beat)) continue;
                _apostleSeen.Add(hazard.Cause * 256 + hazard.Beat);
                float lands = now + (1 - view.Progress) * hazard.Duration / World.TicksPerSecond;
                if (_apostleStrokes.Any(s => s.Cause == hazard.Cause && s.Beat == hazard.Beat && Mathf.Abs(s.Lands - lands) < ApostleOneBeat)) continue;
                var at = At3(hazard.Position);
                bool lined = hazard.Shape == HazardShape.Line || hazard.Shape == HazardShape.Cone;
                var way = FallenApostleArt.Returns(beat.Id) && _apostleLampAt is Vector3 lamp ? new Vec2(lamp.x - feet.x, lamp.y - feet.y)
                    : FallenApostleArt.Glares(beat.Id) && !lined && _apostleLampAt is Vector3 over ? new Vec2(at.x - over.x, at.y - over.y)
                    : FallenApostleArt.Runs(beat.Id) || FallenApostleArt.Glares(beat.Id) || lined && Vector3.Distance(at, feet) < 1.5f ? hazard.Direction
                    : new Vec2(at.x - feet.x, at.y - feet.y);
                var (aim, blow) = FallenApostleArt.BlowOfBeat(id, beat.Id);
                if (blow == ApostlePose.Glare) GatherLight(lined || !(_apostleLampAt is Vector3 burns) ? at : burns, lands - now);
                else if (beat.Id.StartsWith("judge")) GatherLight(JudgeLamp(beat, at), lands - now);
                _apostleStrokes.Add(new ApostleStroke(hazard.Cause, hazard.Beat, now, lands, aim, blow, way));
            }
            _apostleStrokes.RemoveAll(s => now > s.Lands + 1 || s.Lands > now + 0.1f && !_apostleSeen.Contains(s.Cause * 256 + s.Beat));
            _apostleStrokes.Sort((a, b) => a.Lands.CompareTo(b.Lands));
        }

        // The lamp a judgment is let go from: the second that burns has its own.
        Vector3 JudgeLamp(BossBeat beat, Vector3 at) => _apostleLit.Count == 0 ? at : _apostleLit[beat.Id.EndsWith("b") ? _apostleLit.Count - 1 : 0];

        // Its pose for the strokes on their way, the way it is to face, and how long it still winds one up (0 in a blow).
        bool ApostleStrokePose(Body body, ref int sector, out ApostlePose pose, out int frame, out float winds)
        {
            winds = 0;
            if (!FallenApostleArt.StrokeFrame(_apostleStrokes, Time.time, out pose, out frame, out var stroke)) return false;
            if (stroke.Way.Length > 0.3f) sector = SectorOf(stroke.Way);
            if (pose != stroke.Blow) winds = Mathf.Max(0.01f, stroke.Lands - Time.time - FallenApostleArt.SwingOf(stroke.Blow));
            if (pose != stroke.Blow || stroke.Swung || Time.time >= stroke.Lands + 0.05f) return true;
            stroke.Swung = true;
            ApostleSwings++;
            HeardSwing(body);
            bool heavy = pose == ApostlePose.SlashDown || pose == ApostlePose.Judge;
            if (pose >= ApostlePose.Slash && pose <= ApostlePose.SlashDown || pose == ApostlePose.Judge) Hear(heavy ? Sound.ApostleBladeHeavy : Sound.ApostleBlade, body.Position, 0.85f);
            else if (pose == ApostlePose.Dash || pose == ApostlePose.Glide) Hear(Sound.ApostleRush, body.Position, 0.7f);
            else Hear(Sound.ApostleWing, body.Position, 0.55f);
            return true;
        }

        // ---- Feathers on the wing ----

        sealed class ThrownPlume
        {
            public SpriteRenderer Renderer;
            public Vector3 From, To;
            public float Since, For;
        }

        readonly List<ThrownPlume> _thrown = new List<ThrownPlume>();

        // A few feathers one behind another, there as the line lands.
        void ThrowPlumes(Vector3 from, Vector3 to, float seconds, int count, float wide, bool pale, bool turned)
        {
            var way = to - from;
            if (way.magnitude < 0.3f) return;
            var across = new Vector3(-way.y, way.x, 0).normalized;
            if (Settings.ReduceMotion) count = 1;
            for (int i = 0; i < count && _thrown.Count < MostThrown; i++)
            {
                bool white = pale && i == 0;
                var plume = Renderer(_root.transform, "Thrown feather", PlumeSprite(i == 0 ? 17 : 11, white), Color.white);
                plume.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
                plume.sortingOrder = 19410;
                plume.enabled = false;
                var off = across * (i == 0 ? 0 : (i % 2 == 0 ? 0.3f : -0.3f) * wide);
                _thrown.Add(new ThrownPlume { Renderer = plume, From = from + off, To = to + (turned ? Vector3.zero : off), Since = Time.time + i * 0.018f, For = seconds });
            }
        }

        void UpdateThrown()
        {
            for (int i = _thrown.Count - 1; i >= 0; i--)
            {
                var plume = _thrown[i];
                float u = (Time.time - plume.Since) / plume.For;
                plume.Renderer.enabled = u >= 0;
                if (u >= 1)
                {
                    Object.Destroy(plume.Renderer.gameObject);
                    _thrown.RemoveAt(i);
                    continue;
                }
                plume.Renderer.transform.localPosition = Vector3.Lerp(plume.From, plume.To, u * u * (3 - 2 * u)) + new Vector3(0, 0.35f, 0);
            }
        }

        // A mark about to fall whose feathers must be on their way: true if this one has them (once each).
        void SendPlumes(HazardState mark, string attack, BossBeat beat)
        {
            float left = mark.TicksLeft / (float)World.TicksPerSecond;
            var at = At3(mark.Position);
            var along = At3(mark.Direction);
            if (FallenApostleArt.Returns(beat.Id))
            {
                if (left > RecallSeconds || !_skyWalls.Add(mark.Id)) return;
                ApostleRecalled++;
                ThrowPlumes(at, at + along * mark.Size, Mathf.Max(0.08f, left), 3, mark.Width, false, true);
                Chips(at, along, FxRamp.Violet, 2, 14, 60);
                return;
            }
            if (beat.Id == "star")
            {
                // Shed to either side of the way it flies, ahead of it (World.FallenApostle.Quills.cs, PinsShed).
                if (left > ThrowSeconds || !_skyWalls.Add(mark.Id)) return;
                ApostleThrown++;
                var aside = new Vector3(-along.y, along.x, 0);
                for (int i = 0; i < World.ShedQuills; i++)
                {
                    var over = at + along * (mark.Size * (i + 1) / (World.ShedQuills + 1));
                    ThrowPlumes(over, over + aside * (i % 2 == 0 ? World.ShedAside : -World.ShedAside), Mathf.Max(0.08f, left), 1, 0.4f, false, false);
                }
                return;
            }
            if (mark.Shape == HazardShape.Circle && (beat.Id.StartsWith("fall") || beat.Id == "slam"))
            {
                if (left <= GreatFalls && _skyWalls.Add(mark.Id)) DropGreatPlume(mark, false);
                return;
            }
            if (Follows(beat.Id))
            {
                // One feather, out of the dark onto the head of whoever it was dropped on.
                if (left <= PlumeFalls && _skyWalls.Add(mark.Id)) FallPlume(at, false, 0.03f, 0);
                return;
            }
            if (!FallenApostleArt.Pins(beat.Id) && attack != "feather_rain") return;
            bool white = beat.Id.StartsWith("white");
            switch (mark.Shape)
            {
                case HazardShape.Line:
                    if (left > ThrowSeconds || !_skyWalls.Add(mark.Id)) return;
                    ApostleThrown++;
                    ThrowPlumes(at, at + along * mark.Size, Mathf.Max(0.08f, left), 2, mark.Width, white, false);
                    return;
                case HazardShape.Ring:
                    if (left > PlumeFalls || !_skyWalls.Add(mark.Id)) return;
                    ApostleThrown++;
                    for (int i = 0; i < 8; i++) FallPlume(at + Quaternion.Euler(0, 0, 45 * i) * along * ((mark.Size + mark.Width) / 2), white && i == 0, 0.03f, 0.05f);
                    return;
                case HazardShape.Circle:
                    if (left > PlumeFalls || !_skyWalls.Add(mark.Id)) return;
                    ApostleThrown++;
                    FallPlume(at, white, 0.03f, 0.05f);
                    for (int i = 0; i < 4; i++) FallPlume(at + Quaternion.Euler(0, 0, 90 * i + 40) * Vector3.right * mark.Size * 0.6f, false, 0.5f, 0.3f);
                    return;
            }
        }

        // A feather dropped on everyone in the middle of the light.
        static bool Follows(string beat) => beat.StartsWith("drop") || beat.StartsWith("chase");

        // ---- The light ----

        // The way to the lamp that burns from each stuck feather, and beside the player while it is far off: known, it is
        // where every one of them will fly.
        readonly Dictionary<int, SpriteRenderer> _apostleDarts = new Dictionary<int, SpriteRenderer>();
        readonly HashSet<int> _dartsKept = new HashSet<int>();

        void LampDart(ProjectileView quill, bool lit)
        {
            if (!(_apostleLampAt is Vector3 lamp)) return;
            var at = At3(quill.Position);
            var way = lamp - at;
            if (way.magnitude < 1) return;
            if (!_apostleDarts.TryGetValue(quill.Id, out var dart))
            {
                dart = _apostleDarts[quill.Id] = Renderer(_root.transform, "The way it would fly", null, Color.white);
                dart.sortingOrder = ApostleGlintOrder;
            }
            _dartsKept.Add(quill.Id);
            ApostleGlints++;
            int step = Settings.ReduceMotion ? 0 : Mathf.FloorToInt(Time.time * (lit ? 22 : 10)) % 9;
            dart.sprite = Sprites.Centered($"fx/lampglint/{step}/{lit}", () => FallenApostleArt.LampGlint(step, lit));
            dart.transform.localPosition = at + way.normalized * 0.95f;
            dart.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
        }

        void SweepDarts()
        {
            foreach (int id in _apostleDarts.Keys.Where(k => !_dartsKept.Contains(k)).ToList())
            {
                Object.Destroy(_apostleDarts[id].gameObject);
                _apostleDarts.Remove(id);
            }
            _dartsKept.Clear();
        }

        // What burns now, and which feathers are called.
        void ReadApostleMarks()
        {
            _apostleCalled.Clear();
            _apostleLampAt = null;
            _apostleLit.Clear();
            ApostleGlints = 0;
            if (_bossInView?.Id != ApostleId) return;
            foreach (var prop in _client.Props())
                if (prop.Kind == PropKind.Lamp && prop.Lit) _apostleLit.Add(At3(prop.Position));
            // Before the fight, or a sheet with none of these rules: all of them burn.
            if (_apostleLit.Count > 2) _apostleLit.Clear();
            if (_apostleLit.Count == 1) _apostleLampAt = _apostleLit[0];
            foreach (var hazard in _client.Hazards())
                if (hazard.State.Warning != AttackWarning.Safe && BeatOf(hazard.State) is BossBeat beat && (FallenApostleArt.Returns(beat.Id) || beat.Id.StartsWith("thread"))) _apostleCalled.Add(hazard.State.Position);
        }

        Vector3 _apostleLampWas;

        void ApostleLightGoes(Vector3 to)
        {
            ApostleLightMoves++;
            var from = _apostleLampWas + new Vector3(0, 1.1f, 0);
            var way = to + new Vector3(0, 1.1f, 0) - from;
            if (_apostleLampWas != default && way.magnitude > 1)
            {
                Hear(Sound.ApostleSnuff, from, 0.35f);
                Chips(from, Vector3.up, FxRamp.Smoke, 4, 16, 60);
                AddBossFx(BossFx.SurgeThread, from, new BossContext { Ramp = FxRamp.Holy, Size = way.magnitude * Ppu, Dir = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg, Progress = 0.3f });
            }
            _apostleLampWas = to;
            CatchCourtLamp(to);
        }

        void ApostleStilled(Vector3 at)
        {
            ApostleStills++;
            Hear(Sound.ApostleStill, at, 1);
            AddFlash(at + new Vector3(0, 0.5f, 0), 1.5f, Color.white, FlashKind.Sparkles);
            AddFlash(at, 2.4f, ApostleLilac, FlashKind.Ring);
            Molt(at + new Vector3(0, 0.6f, 0), 6, 1.4f, false);
            _floating.Add(new Floating { Position = at + new Vector3(0, 1.8f, 0), Text = "깃털이 잠들었다!", Color = Color.white });
        }

        // ---- The shades under the judgment ----

        readonly List<SpriteRenderer> _apostleShades = new List<SpriteRenderer>();

        // Two lamps burning at once: the shades of the first and of the second. Only where one of each lies over the other
        // is anyone safe, so only that is marked; 0 while one lamp burns, else changed whenever they lie anew.
        readonly List<HazardState> _halfShades = new List<HazardState>(), _otherHalf = new List<HazardState>();
        int _halfGround;

        public int ApostleHalfShades => _halfGround == 0 ? 0 : _halfShades.Count + _otherHalf.Count;

        void SortHalfShades()
        {
            _halfShades.Clear();
            _otherHalf.Clear();
            _halfGround = 0;
            if (_apostleLit.Count != 2) return;
            int hash = 17;
            foreach (var hazard in _client.Hazards())
            {
                var mark = hazard.State;
                if (!IsApostleShade(mark)) continue;
                // It lies straight away from the lamp that throws it.
                float Off(Vector3 lamp) => Vector3.Dot((At3(mark.Position) - lamp).normalized, At3(mark.Direction));
                (Off(_apostleLit[0]) >= Off(_apostleLit[1]) ? _halfShades : _otherHalf).Add(mark);
                hash = unchecked(hash * 31 + mark.Id);
            }
            if (_halfShades.Count > 0 && _otherHalf.Count > 0) _halfGround = (hash & 0xFFFF) + 1;
        }

        bool IsApostleShade(HazardState mark) => mark.Warning == AttackWarning.Safe && mark.Shape == HazardShape.Line && BlowOf(mark).Boss == ApostleId;

        int HalfShadeOf(HazardState mark) => _halfGround != 0 && IsApostleShade(mark) ? _halfGround : 0;

        // Leaves of a shade's green only what lies in the other lamp's shade too, with a line round it. The first lamp's
        // marks draw it; the second's would draw the same again.
        void CutHalfShade(ShapeLayer layer, HazardState mark, float progress)
        {
            var field = layer.Field;
            var buffer = layer.Buffer;
            if (_otherHalf.Exists(m => m.Id == mark.Id))
            {
                System.Array.Clear(buffer, 0, buffer.Length);
                return;
            }
            float per = Sprites.PixelsPerUnit / (float)field.Scale;
            for (int row = 0; row < field.Height; row++)
                for (int x = 0; x < field.Width; x++)
                {
                    int at = (row * field.Width + x) * 4;
                    if (buffer[at + 3] == 0) continue;
                    // The picture's rows run upwards, as the world does.
                    var here = mark.Position + new Vec2((x + 0.5f - field.OriginX) / per, (row + 0.5f - field.Height + field.OriginY) / per);
                    float inside = -1;
                    foreach (var other in _otherHalf)
                    {
                        var off = here - other.Position;
                        float along = Vec2.Dot(off, other.Direction), aside = Mathf.Abs(other.Direction.X * off.Y - other.Direction.Y * off.X);
                        inside = Mathf.Max(inside, Mathf.Min(Mathf.Min(along, other.Size - along), other.Width / 2 - aside));
                    }
                    if (inside < 0)
                    {
                        buffer[at + 3] = 0;
                        continue;
                    }
                    // Only what is truly spared is closed round: in from its own line or from the other's, whichever is nearer.
                    int i = (field.Height - 1 - row) * field.Width + x, depth = field.Depth[i];
                    var own = here - mark.Position;
                    FallenApostleArt.Spared(buffer, at, Mathf.Min(depth - 0.5f, inside * per), Vec2.Dot(own, mark.Direction) * Ppu, (mark.Direction.X * own.Y - mark.Direction.Y * own.X) * Ppu, progress, field.Fill[i], field.Front);
                }
        }

        void DrawApostleShades()
        {
            SortHalfShades();
            int before = ApostleShades;
            ApostleShades = 0;
            _shadeMarked.Clear();
            foreach (var hazard in _client.Hazards())
            {
                var mark = hazard.State;
                if (!IsApostleShade(mark)) continue;
                _shadeMarked.Add(mark.Position - mark.Direction * World.ShadeFrom);
                if (ApostleShades == _apostleShades.Count)
                {
                    var made = Renderer(_root.transform, "A feather's shade", null, Color.white);
                    made.sortingOrder = ApostleShadeOrder;
                    _apostleShades.Add(made);
                }
                var shade = _apostleShades[ApostleShades++];
                float since = (mark.Duration - mark.TicksLeft) / (float)World.TicksPerSecond;
                int grown = Mathf.Clamp(Mathf.CeilToInt(since / 0.2f * 6), 1, 6), beat = Settings.ReduceMotion ? 0 : Mathf.FloorToInt(Time.time * 6) % 2;
                shade.enabled = true;
                // Half a shade is thin: dark only where it lies on another.
                shade.color = new Color(1, 1, 1, _halfGround == 0 ? 1 : 0.45f);
                shade.sprite = Sprites.Centered($"fx/apostleshade/{grown}/{beat}", () => FallenApostleArt.ShadeOf(grown / 6f, beat));
                shade.transform.localPosition = At3(mark.Position) + At3(mark.Direction) * mark.Size / 2;
                shade.transform.localRotation = Quaternion.Euler(0, 0, mark.Direction.Angle * Mathf.Rad2Deg);
                shade.transform.localScale = new Vector3(mark.Size * Ppu / FallenApostleArt.ShadeLength, mark.Width * Ppu / FallenApostleArt.ShadeTall, 1);
            }
            for (int i = ApostleShades; i < _apostleShades.Count; i++) _apostleShades[i].enabled = false;
            if (before == 0 && ApostleShades > 0) Hear(Sound.ApostleShade, _self.Position, 0.9f);
        }

        // ---- Its blows landing: the picture is each mark's, the sound and the jolt the beat's, once ----

        bool ApostleLanded(HazardState hazard)
        {
            var (boss, id) = BlowOf(hazard);
            if (boss != ApostleId) return false;
            LetMarkGo(hazard.Id);
            // A feather's shade is no blow.
            if (hazard.Warning == AttackWarning.Safe)
            {
                if (hazard.Shape == HazardShape.Line && HalfShadeOf(hazard) == 0) HoldShade(hazard);
                return true;
            }
            string kind = BeatOf(hazard)?.Id ?? "";
            var at = At3(hazard.Position);
            var along = At3(hazard.Direction);
            bool once = KyleOnce(_apostleStruck, hazard.Cause * 256 + hazard.Beat, 0.2f);
            var form = FieldFormOf(hazard);
            void Jolt(float most, float stop = 0)
            {
                if (!once || !Settings.ScreenShake) return;
                _shake = Mathf.Max(_shake, most);
                if (stop > 0 && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, stop);
            }
            void Say(Sound sound, Vector3 where, float volume = 1)
            {
                if (once) Hear(sound, where, volume);
            }
            void Plain(FxRamp ramp, float strength = 1, bool chunks = false) => BlastLanded(hazard, ramp, sparks: false, chunks: chunks && once, light: false, wave: false, strength: strength * ApostleBlast);

            // Its edge stays until the blow shows, and round a ring while the feathers go round it.
            KeepRim(hazard, id == "feather_ring" && form == HazardForm.Donut || form == HazardForm.Gapped ? 0.38f : 0.16f);
            if (kind.StartsWith("judge"))
            {
                var burns = JudgeLamp(BeatOf(hazard), at);
                Plain(FxRamp.Holy, 0.7f);
                ThrowRays(burns, Vector3.right, 24, 360, JudgeGold);
                AddFlash(burns + new Vector3(0, 1.1f, 0), 2, JudgeGold, FlashKind.Burst);
                _apostleShone = Time.time;
                ApostleJudged++;
                bool first = kind == "judge1";
                ScreenFlash(new Color(0.86f, 0.76f, 1f, first ? 0.2f : 0.13f), 0.22f);
                Hear(Sound.ApostleNameRelease, at, first ? 1 : 0.8f);
                Jolt(first ? 0.6f : 0.4f, first ? 0.12f : 0.06f);
                return true;
            }
            if (Follows(kind))
            {
                // A small thing beside the light: a feather on its point, and dust.
                Plain(FxRamp.Violet, 0.8f);
                Molt(at + new Vector3(0, 0.4f, 0), 1, 1, false);
                Say(Sound.ApostleQuills, at, 0.8f);
                Jolt(0.08f);
                return true;
            }
            if (FallenApostleArt.Glares(kind))
            {
                // Out of the lamp, over everything but what stands behind a feather.
                bool whole = hazard.Shape != HazardShape.Cone;
                var lamp = whole ? _apostleLampAt ?? at : at;
                Plain(FxRamp.Holy, 0.35f);
                ThrowRays(lamp, along, whole ? 24 : hazard.Size, whole ? 360 : hazard.Width);
                AddFlash(lamp + new Vector3(0, 1.1f, 0), 1.7f, GlareGold, FlashKind.Burst);
                ScreenFlash(new Color(1, 0.94f, 0.78f, 0.07f), 0.14f);
                if (id == "snuff_lamp" && once) DrawEmbers(lamp);
                Say(Sound.ApostleNameRelease, lamp, 0.5f);
                Jolt(0.14f);
                return true;
            }
            if (FallenApostleArt.Returns(kind))
            {
                // Through everything on its way, and in at the lamp.
                var end = at + along * hazard.Size;
                Plain(FxRamp.Holy, 0.8f);
                SpendQuill(at, end, hazard.Width * 0.6f, 0.3f);
                ApostleLine(end - along * Mathf.Min(2.4f, hazard.Size * 0.4f), end, 0.5f, ApostleLilac);
                Say(Sound.ApostleRecall, NearestOn(at, along, hazard.Size));
                if (once)
                {
                    AddFlash(end + new Vector3(0, 1, 0), 1.4f, ApostleLilac, FlashKind.Vortex);
                    Molt(end + new Vector3(0, 1, 0), 2, 1.2f, false);
                }
                Jolt(0.12f);
                return true;
            }
            if (FallenApostleArt.Runs(kind))
            {
                var end = at + along * hazard.Size;
                Plain(FxRamp.Violet, 0.6f);
                // Bright at its front alone; what it has passed is ink, torn thin, and gone at once.
                SpendQuill(at, end, kind == "star" ? 1.5f : 1.1f, 0.22f, 0.8f);
                // It ends short of where the body now stands, so nothing white lies over it.
                ApostleLine(end - along * Mathf.Min(4.4f, hazard.Size * 0.6f), end - along * 1.9f, 0.55f, ApostleLilac);
                Chips(end, along, FxRamp.Dust, 5, 22, 80);
                if (kind == "star") TurnWing(end, along);
                else SplitFeather(at + along * hazard.Size * 0.5f, along);
                Hear(Sound.ApostleRush, NearestOn(at, along, hazard.Size), 0.9f);
                once = true;
                Jolt(0.18f, 0.02f);
                return true;
            }
            switch (form)
            {
                case HazardForm.Band when id == "feather_rain" || id == "fallen_rain":
                    // One great feather down on the length of it.
                    Plain(FxRamp.Violet, 0.5f);
                    if (id == "feather_rain")
                    {
                        // Small down shaken loose beside it.
                        var aside = new Vector3(-along.y, along.x, 0);
                        for (int i = -1; i <= 1; i += 2) LayPlume(at + along * hazard.Size * (0.45f + 0.2f * i) + aside * hazard.Width * 0.3f * i, 40 * i + 60, 7, 0.6f, FloorSignOrder + 1, false).Spin = 60 * i;
                    }
                    if (once) ApostleWalls++;
                    Say(Sound.ApostleWall, NearestOn(at, along, hazard.Size));
                    Jolt(id == "fallen_rain" ? 0.24f : 0.15f, id == "fallen_rain" ? 0.03f : 0);
                    return true;
                case HazardForm.Band:
                    // Thrown, and standing in the stone at its end.
                    Plain(FxRamp.Violet, 0.6f);
                    SpendQuill(at + along * 0.8f, at + along * hazard.Size, hazard.Width * 0.5f, 0.42f);
                    ApostleLine(at + along * hazard.Size * 0.7f, at + along * hazard.Size, 0.45f, ApostleLilac);
                    EndNib(at + along * hazard.Size, along);
                    if (id == "chase_dash" && kind == "pin1")
                    {
                        if (Time.time - _roadsAt > 0.3f) _roads.Clear();
                        _roads.Add((at + along * 0.8f, at + along * hazard.Size));
                        _roadsAt = Time.time;
                    }
                    Chips(at + along * hazard.Size, along, FxRamp.Dust, 3, 14, 60);
                    Say(Sound.ApostleFeathers, at, 0.8f);
                    Say(Sound.ApostleQuills, at + along * hazard.Size * 0.6f, 0.8f);
                    Jolt(0.1f);
                    return true;
                case HazardForm.Cone:
                {
                    Plain(FxRamp.Violet, 0.45f);
                    SweepSlash(hazard);
                    Say(Sound.Hit, at + along * 2, 0.5f);
                    Jolt(0.2f, 0.03f);
                    return true;
                }
                case HazardForm.Donut:
                case HazardForm.Gapped:
                {
                    // Both wings round: four sweeps, a feather's edge to each.
                    bool pale = kind.StartsWith("white");
                    float middle = (hazard.Size + hazard.Width) / 2;
                    var lie = GrainOf(hazard, out _);
                    // Round one way, or drawn in, or thrown out: as the grain of its warning told. The gold is soon gone, so
                    // that the next mark's line shows through.
                    Plain(pale ? FxRamp.Holy : FxRamp.Violet, lie == ApostleGrain.Folding ? 0.4f : 0.6f);
                    RingFeathers(at, lie == ApostleGrain.Opening ? hazard.Width + 1 : lie == ApostleGrain.Folding ? hazard.Size - 1.2f : middle, hazard.Size > 9 ? 12 : 9, lie);
                    if (lie == ApostleGrain.Turning)
                        for (int i = 0; i < 4; i++)
                        {
                            var side = Quaternion.Euler(0, 0, 90 * i + 25) * Vector3.right;
                            void Sweep() => ApostleArc(at, side, middle, 70, 0.7f, ApostleInk);
                            if (i == 0) Sweep();
                            else Later(0.04f * i, Sweep);
                        }
                    Say(FallenApostleArt.Pins(kind) ? Sound.ApostleQuills : Sound.ApostleWing, at);
                    Jolt(0.16f);
                    return true;
                }
                default:
                {
                    if (FallenApostleArt.Pins(kind) || id == "feather_rain")
                    {
                        Plain(FxRamp.Violet, 0.6f);
                        if (kind == "wing") RingFeathers(at, 1.4f, 9, ApostleGrain.Opening);
                        Say(Sound.ApostleQuills, at, 0.9f);
                        Jolt(0.1f);
                        return true;
                    }
                    if (kind.StartsWith("fall") || kind == "slam")
                    {
                        // A feather come down on its point, and burst.
                        Plain(FxRamp.Violet, 0.7f, chunks: true);
                        AddFlash(at + new Vector3(0, 0.5f, 0), hazard.Size * 0.4f, ApostleLilac, FlashKind.Impact);
                        Chips(at, Vector3.up, FxRamp.Dust, 5, 24, 150);
                        Say(Sound.ApostleWall, at, 0.9f);
                        Jolt(0.18f, 0.02f);
                        return true;
                    }
                    // Down on it out of the air, or the sword driven into the court.
                    bool great = hazard.Size > 6;
                    Plain(FxRamp.Violet, great ? 0.8f : 0.5f, chunks: true);
                    if (kind == "wing") RingFeathers(at, 1.4f, 9, ApostleGrain.Opening);
                    if (kind == "land1") PressLamp(at);
                    else
                    {
                        // A cross as thin as the blade, short of the hands over it.
                        float reach = hazard.Size * (great ? 0.8f : 0.55f);
                        AddFlash(at, hazard.Size * 0.35f, ApostleViolet, FlashKind.Burst);
                        ApostleLine(at + new Vector3(0, -0.4f, 0), at + new Vector3(0, -reach * 0.8f, 0), 0.6f, ApostleViolet);
                        ApostleLine(at + new Vector3(-reach, 0, 0), at + new Vector3(reach, 0, 0), 0.5f, ApostleViolet);
                    }
                    if (great) Shockwave(at, hazard.Size * 1.15f, ApostleLilac, bold: true);
                    Molt(at + new Vector3(0, 0.8f, 0), great ? 6 : 3, 1.8f, false);
                    once = true;
                    Hear(Sound.ApostleLand, at, great ? 1 : 0.85f);
                    Jolt(great ? 0.34f : 0.22f, great ? 0.06f : 0.03f);
                    return true;
                }
            }
        }
    }
}
