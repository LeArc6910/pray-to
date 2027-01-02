using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- What tells the apostle's attacks apart, and what is to come from what has been (Docs/EffectReview/fallen_apostle.md):
    // the grain in each warning (Art/FallenApostleArt.Reads.cs), the edge that stays until its blow shows, the signs over
    // the lamps and at the edge of the screen, and what a landed blow leaves. Nothing here is a rule: the marks are the host's. ----
    sealed partial class WorldView
    {
        // ---- The grain ----

        readonly List<HazardState> _apostleNow = new List<HazardState>();

        static string KindOf(BossBeat beat) => beat?.Id ?? "";

        ApostleGrain GrainOf(HazardState hazard, out float hand)
        {
            hand = 1;
            var (boss, id) = BlowOf(hazard);
            if (boss != ApostleId || hazard.Warning == AttackWarning.Safe || !hazard.Harmful) return ApostleGrain.None;
            string kind = KindOf(BeatOf(hazard));
            var form = FieldFormOf(hazard);
            if (kind.StartsWith("judge") || FallenApostleArt.Glares(kind)) return ApostleGrain.Rays;
            if (form == HazardForm.Cone)
            {
                hand = kind == "pin2" ? -1 : 1;
                return ApostleGrain.Slash;
            }
            if (form == HazardForm.Donut || form == HazardForm.Gapped)
                return id == "feather_ring" ? ApostleGrain.Turning : id == "wing_guard" && kind == "pin" ? ApostleGrain.Folding : ApostleGrain.Opening;
            if (form == HazardForm.Circle)
                return kind == "land1" ? ApostleGrain.Lamp : kind == "wing" ? ApostleGrain.Opening : ApostleGrain.Point;
            if (form != HazardForm.Band) return ApostleGrain.None;
            if (kind == "star")
            {
                hand = StarHand(hazard);
                return ApostleGrain.Wing;
            }
            if (kind.StartsWith("thread")) return ApostleGrain.Blade;
            if (kind == "dark1") return ApostleGrain.Snuff;
            if (id == "feather_rain" && !FallenApostleArt.Returns(kind)) return kind == "fall2" || kind == "fall5" || kind == "fall7" ? ApostleGrain.RowOver : ApostleGrain.Row;
            if (id == "fallen_rain" && (kind.StartsWith("left") || kind.StartsWith("right"))) return ApostleGrain.Coverts;
            // Of the three the sword will follow one: that one is a blade already.
            if (id == "chase_dash" && kind == "pin1" && IsMiddleRoad(hazard)) return ApostleGrain.Blade;
            return ApostleGrain.Quill;
        }

        // To the side its next road turns off; the second road's is the other.
        float StarHand(HazardState road)
        {
            foreach (var other in _apostleNow)
            {
                if (other.Id == road.Id || KindOf(BeatOf(other)) != "star") continue;
                float turns = road.Direction.X * other.Direction.Y - road.Direction.Y * other.Direction.X;
                return (turns >= 0 ? 1 : -1) * (other.TicksLeft > road.TicksLeft ? 1 : -1);
            }
            return _starHand;
        }

        float _starHand = 1;

        bool IsMiddleRoad(HazardState road)
        {
            var all = Vec2.Zero;
            foreach (var other in _apostleNow)
                if (other.Cause == road.Cause && other.Beat == road.Beat) all += other.Direction;
            return Vec2.Dot(all.Normalized, road.Direction) > 0.985f;
        }

        void PaintApostleMark(ShapeLayer layer, HazardState hazard, float progress)
        {
            if (BlowOf(hazard).Boss != ApostleId) return;
            if (hazard.Warning == AttackWarning.Safe)
            {
                if (IsApostleShade(hazard) && HalfShadeOf(hazard) == 0) SpareShade(layer, progress);
                return;
            }
            var grain = GrainOf(hazard, out float hand);
            byte[] join = _greatMarks.TryGetValue(hazard.Id, out var great) ? great.Join : null;
            Vector2 lamp = Vector2.zero;
            // A light over the whole court comes out of its lamp, not out of the middle of the mark.
            if (grain == ApostleGrain.Rays && hazard.Shape != HazardShape.Cone && _apostleLampAt is Vector3 burns) lamp = (Vector2)(burns - At3(hazard.Position)) * Ppu;
            FallenApostleArt.Grain(layer.Field, grain, progress, hazard.Size * Ppu, hazard.Width * Ppu, hand, lamp.x, lamp.y, HazardArt.Tone(ToneOf(hazard)), join, layer.Buffer);
        }

        // The ground one feather spares, closed round with a line.
        static void SpareShade(ShapeLayer layer, float progress)
        {
            var field = layer.Field;
            var buffer = layer.Buffer;
            for (int y = 0; y < field.Height; y++)
                for (int x = 0; x < field.Width; x++)
                {
                    int i = y * field.Width + x, at = ((field.Height - 1 - y) * field.Width + x) * 4;
                    if (field.Depth[i] == 0 || buffer[at + 3] == 0) continue;
                    float wx = (x + 0.5f - field.OriginX) * field.Scale, wy = (field.OriginY - y - 0.5f) * field.Scale;
                    FallenApostleArt.Spared(buffer, at, field.Depth[i] - 0.5f, wx * field.Cos + wy * field.Sin, -wx * field.Sin + wy * field.Cos, progress, field.Fill[i], field.Front);
                }
        }

        // ---- The edge that stays: a mark is gone the moment it lands, its blow shows a little after ----

        sealed class KeptRim
        {
            public ShapeLayer Layer;
            public float Until, Over;
        }

        readonly List<KeptRim> _keptRims = new List<KeptRim>();

        void KeepRim(HazardState hazard, float seconds)
        {
            if (_keptRims.Count >= 24) return;
            var layer = MakeLayer(_root.transform, "Edge that stays", FieldOf(hazard), GreatRimOrder);
            layer.Renderer.transform.localPosition = At3(hazard.Position);
            FallenApostleArt.Outline(layer.Field, new Rgba(255, 176, 214), layer.Buffer);
            Upload(layer);
            _keptRims.Add(new KeptRim { Layer = layer, Until = Time.time + seconds, Over = seconds });
        }

        // A mark is out of the world some tenth of a second before its blow is told of: until then its picture stays as it
        // was, so there is never a bare floor between the two. One that ends with time left was called off: it goes at once.
        const float MarkHeld = 0.22f;
        // When each of its warnings is due, as last seen: one that goes well before its time was called off.
        readonly Dictionary<int, float> _marksDue = new Dictionary<int, float>();
        readonly Dictionary<int, KeptRim> _heldMarks = new Dictionary<int, KeptRim>();

        bool HoldApostleMark(Mark mark)
        {
            int id = mark.State.Id;
            bool known = _marksDue.TryGetValue(id, out float due);
            _marksDue.Remove(id);
            if (!known || due - Time.time > 0.25f || mark.Warn == null || _heldMarks.Count >= 40) return false;
            mark.Warn.Renderer.transform.SetParent(_root.transform, true);
            _heldMarks[id] = new KeptRim { Layer = mark.Warn, Until = Time.time + MarkHeld, Over = MarkHeld };
            return true;
        }

        void LetMarkGo(int id)
        {
            if (!_heldMarks.TryGetValue(id, out var held)) return;
            Free(held.Layer);
            _heldMarks.Remove(id);
        }

        void FreeKeptRims()
        {
            foreach (var held in _heldMarks.Values) Free(held.Layer);
            _heldMarks.Clear();
            _marksDue.Clear();
            foreach (var rim in _keptRims) Free(rim.Layer);
            _keptRims.Clear();
        }

        void FadeKeptRims()
        {
            foreach (int id in _heldMarks.Where(h => h.Value.Until <= Time.time).Select(h => h.Key).ToList()) LetMarkGo(id);
            for (int i = _keptRims.Count - 1; i >= 0; i--)
            {
                var rim = _keptRims[i];
                float left = (rim.Until - Time.time) / rim.Over;
                if (left <= 0)
                {
                    Free(rim.Layer);
                    _keptRims.RemoveAt(i);
                }
                else rim.Layer.Renderer.color = new Color(1, 1, 1, Mathf.Clamp01(left * 2) * 0.85f);
            }
        }

        // ---- The signs, drawn anew each frame out of one pile ----

        readonly List<SpriteRenderer> _apostleSigns = new List<SpriteRenderer>();
        int _apostleSigned;

        SpriteRenderer Sign(Sprite sprite, Vector3 at, int order, Color color, float degrees = 0, float scale = 1)
        {
            var sign = Part(_apostleSigns, _apostleSigned++, order);
            sign.sprite = sprite;
            sign.sortingOrder = order;
            sign.color = color;
            sign.flipX = sign.flipY = false;
            sign.transform.localPosition = at;
            sign.transform.localRotation = Quaternion.Euler(0, 0, degrees);
            sign.transform.localScale = new Vector3(scale, scale, 1);
            return sign;
        }

        static float Bearing(Vec2 way) => Mathf.Atan2(way.Y, way.X) * Mathf.Rad2Deg;
        static float Left(HazardState mark) => mark.TicksLeft / (float)World.TicksPerSecond;
        static float Told(HazardState mark) => 1 - mark.TicksLeft / (float)Mathf.Max(1, mark.Duration);

        static Sprite SpentSprite(int pixels, int across) => Sprites.Centered($"fx/apostlespent/{pixels}/{across}", () => FallenApostleArt.SpentQuill(pixels, across));
        static Sprite WingShadeSprite => Sprites.Get("fx/apostlewingshade", FallenApostleArt.WingShade, new Vector2(0.05f, 0.7f));

        const int FloorSignOrder = 37, WarnSignOrder = DarkOrder + 11, OverSignOrder = FxOverOrder + 518;
        static readonly Color SignInk = new Color(0.09f, 0.04f, 0.16f);

        Vector3 _apostleHand, _apostleFeet;

        // For the playtests: edge pointers shown, lamps marked.
        public int ApostleEdges { get; private set; }
        public int ApostleLampSigns { get; private set; }

        void DrawApostleReads()
        {
            _apostleSigned = 0;
            ApostleEdges = ApostleLampSigns = 0;
            FadeKeptRims();
            _apostleNow.Clear();
            if (_bossInView?.Id == ApostleId && ActiveBoss is EntityView boss)
            {
                foreach (var view in _client.Hazards())
                {
                    if (BlowOf(view.State).Boss != ApostleId || view.State.Warning == AttackWarning.Safe || view.State.Warning == AttackWarning.Hidden) continue;
                    _apostleNow.Add(view.State);
                    _marksDue[view.State.Id] = Time.time + (1 - view.Progress) * view.State.Duration / World.TicksPerSecond;
                }
                _apostleNow.Sort((a, b) => a.TicksLeft != b.TicksLeft ? a.TicksLeft.CompareTo(b.TicksLeft) : a.Id.CompareTo(b.Id));
                TellLandings();
                TellSnuffs();
                TellSlashes();
                TellChase();
                TellWingRoads();
                TellFallingWings();
                TellPairs();
                TieShades();
                TellDrop();
            }
            else ForgetApostleReads();
            for (int i = _apostleSigned; i < _apostleSigns.Count; i++) _apostleSigns[i].enabled = false;
        }

        void ForgetApostleReads()
        {
            _slashesLeft = 0;
            _snuffBegan = -99;
            _roads.Clear();
            _pairsBegan = -99;
        }

        HazardState? FirstOf(string attack, System.Func<string, bool> kind)
        {
            foreach (var mark in _apostleNow)
                if (BlowOf(mark).Attack == attack && kind(KindOf(BeatOf(mark)))) return mark;
            return null;
        }

        // ---- At the edge of the screen: what comes from out of sight lies this way. It points at nothing that can be seen. ----

        void PointOffScreen(Vector3 at, Color color, float scale = 1)
        {
            var middle = _camera.transform.position;
            float high = _camera.orthographicSize, wide = high * _camera.aspect;
            var off = at - middle;
            if (Mathf.Abs(off.x) < wide - 0.4f && Mathf.Abs(off.y) < high - 0.4f) return;
            float shrink = Mathf.Min((wide - 1.1f) / Mathf.Max(0.01f, Mathf.Abs(off.x)), (high - 1.5f) / Mathf.Max(0.01f, Mathf.Abs(off.y)));
            var way = new Vector3(off.x, off.y, 0).normalized;
            int turn = (Mathf.RoundToInt(Mathf.Atan2(off.y, off.x) / (2 * Mathf.PI) * FallenApostleArt.PointerTurns) + FallenApostleArt.PointerTurns) % FallenApostleArt.PointerTurns;
            float beat = Settings.ReduceMotion ? 0 : 0.22f * Mathf.Repeat(Time.time * 2.5f, 1);
            Sign(Sprites.Centered($"fx/apostleedge/{turn}", () => FallenApostleArt.EdgePointer(turn)), new Vector3(middle.x + off.x * shrink, middle.y + off.y * shrink, 0) + way * (beat - 0.2f), OverSignOrder, color, 0, scale);
            ApostleEdges++;
        }

        // ---- Down on the lamps: a black feather over the roof of each to come, the next one's large ----

        static Sprite LampFeatherSprite => Sprites.Centered("fx/apostlelampfeather", FallenApostleArt.LampFeather);

        void TellLandings()
        {
            bool first = true;
            foreach (var mark in _apostleNow)
            {
                if (BlowOf(mark).Attack != "lamp_descend" || KindOf(BeatOf(mark)) != "land1") continue;
                float bob = Settings.ReduceMotion ? 0 : 0.08f * Mathf.Sin(Time.time * 7);
                Sign(LampFeatherSprite, At3(mark.Position) + new Vector3(0, (first ? 2.5f : 2.2f) + bob, 0), OverSignOrder, first ? Color.white : new Color(1, 1, 1, 0.6f), 0, first ? 1.35f : 0.8f);
                ApostleLampSigns++;
                if (first) PointOffScreen(At3(mark.Position), Color.white);
                first = false;
            }
        }

        // From its feet to where it comes down next, a few feathers on their points, closer together the nearer they are to it.
        void TellDrop()
        {
            HazardState? next = null;
            foreach (var mark in _apostleNow)
            {
                string kind = KindOf(BeatOf(mark)), id = BlowOf(mark).Attack;
                if (!(id == "lamp_descend" && (kind == "land1" || kind == "slam") || id == "triple_slash" && kind == "hop")) continue;
                next = mark;
                break;
            }
            if (!(next is HazardState to)) return;
            var from = _apostleFeet;
            var way = At3(to.Position) - from;
            if (way.magnitude < 1.6f) return;
            float told = Told(to);
            int many = Mathf.Clamp(Mathf.RoundToInt(way.magnitude / 1.1f), 3, 9);
            for (int i = 1; i <= many; i++)
            {
                float u = 1 - Mathf.Pow(1 - i / (many + 1f), 1.35f);
                // Lit one after another toward the mark.
                float lit = Mathf.Clamp01(1 - Mathf.Abs(Mathf.Repeat(told * 2.4f, 1.3f) - u) * 4);
                if (u < told * 0.5f) continue;
                Sign(PlumeSprite(i % 2 == 0 ? 11 : 9, lit > 0.5f), from + way * u + new Vector3(0, 0.15f, 0), OverSignOrder - 1, new Color(1, 1, 1, 0.6f + 0.4f * lit), Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
            }
        }

        // Under it the roof holds: both wings fold over it, and the flame is pressed down and runs out at both sides.
        void PressLamp(Vector3 lamp)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                var bit = LayPlume(lamp + new Vector3(0.62f * side, 1.55f, 0), side > 0 ? -38 : 218, 24, 0.42f, 19502, false);
                bit.Spin = -90 * side;
                bit.Velocity = new Vector3(0.5f * side, -1.2f, 0);
                // Low and long, out from under the roof.
                var tongue = Renderer(_root.transform, "Flame pressed out", Sprites.Centered("fx/apostleleak", FallenApostleArt.LampLeak), Color.white);
                tongue.transform.localPosition = lamp + new Vector3(0.95f * side, 0.72f, 0);
                tongue.flipX = side < 0;
                tongue.sortingOrder = 19503;
                _bits.Add(new Bit { Renderer = tongue, Velocity = new Vector3(2.6f * side, 0, 0), Color = Color.white, Life = 0.2f, LateFade = true });
            }
        }

        Bit LayPlume(Vector3 at, float degrees, int length, float life, int order, bool pale)
        {
            var feather = Renderer(_root.transform, "Feather", PlumeSprite(length, pale), Color.white);
            feather.transform.localPosition = at;
            feather.transform.localRotation = Quaternion.Euler(0, 0, degrees);
            feather.sortingOrder = order;
            var bit = new Bit { Renderer = feather, Color = Color.white, Life = life, LateFade = true };
            _bits.Add(bit);
            return bit;
        }

        // ---- The lamps to be put out: the flame on each sinks in the order they go ----

        float _snuffBegan = -99;
        readonly List<Vector3> _snuffed = new List<Vector3>();

        // All of the court's lamps in the order of the ring, the one that burns, and which way round the light goes this attack.
        List<Vector3> LampRing(out int lit, out int side)
        {
            var ring = _client.Props().Where(p => p.Kind == PropKind.Lamp).OrderBy(p => p.Id).ToList();
            lit = ring.FindIndex(p => p.Lit);
            side = lit < 0 ? 1 : ring[lit].LampSide;
            return ring.Select(p => At3(p.Position)).ToList();
        }

        /// <summary>The lamps to be put out as they are told now, in order ("turn:x,y" each), for the playtest.</summary>
        public string ApostleSnuffOrder { get; private set; } = "";

        void TellSnuffs()
        {
            ApostleSnuffOrder = "";
            if (FirstOf("snuff_lamp", k => k == "dark1") is HazardState dark)
            {
                float began = Time.time - (dark.Duration - dark.TicksLeft) / (float)World.TicksPerSecond;
                if (Mathf.Abs(began - _snuffBegan) > 0.5f) _snuffed.Clear();
                _snuffBegan = began;
            }
            float since = Time.time - _snuffBegan;
            if (since > 5.5f) return;
            var attack = _bossInView.Attacks.FirstOrDefault(a => a.Id == "snuff_lamp");
            var ring = LampRing(out int lit, out int side);
            if (attack == null || lit < 0 || ring.Count == 0) return;
            var glares = attack.Beats.Where(b => FallenApostleArt.Glares(b.Id) && b.InPhase(_bossPhaseInView)).OrderBy(b => b.At).ToList();
            int laid = glares.Count(b => b.At <= since);
            // Each glare as it is laid comes from the lamp that burns then; those still to come go on from it two by two.
            while (_snuffed.Count < laid) _snuffed.Add(ring[lit]);
            if (laid > 0 && since - glares[laid - 1].At < 0.1f) _snuffed[laid - 1] = ring[lit];
            // The lamps are told a moment before the marks (WorldClient's render clock): a light that is already on the next
            // one's lamp is not counted on from there until its glare is laid.
            int from = lit;
            if (laid > 0 && laid < glares.Count && glares[laid].At - since < 0.3f)
            {
                int last = ring.IndexOf(_snuffed[laid - 1]);
                if (last >= 0 && ((last + 2 * side) % ring.Count + ring.Count) % ring.Count == lit) from = last;
            }
            // Each flame is a step lower than the one that goes after it, from the first moment to the last.
            float Lands(BossBeat b) => b.At + b.Tell;
            float apart = glares.Count > 1 ? (Lands(glares[glares.Count - 1]) - Lands(glares[0])) / (glares.Count - 1) : 1;
            int turn = 0;
            for (int i = 0; i < glares.Count; i++)
            {
                int step = i < laid ? 0 : 2 * (i - Mathf.Max(0, laid - 1)) * side;
                var lamp = i < laid && i < _snuffed.Count ? _snuffed[i] : ring[((from + step) % ring.Count + ring.Count) % ring.Count];
                float left = Lands(glares[i]) - since;
                ApostleLampSigns++;
                if (left <= 0)
                {
                    // Out: one black feather stands in it.
                    Sign(LampFeatherSprite, lamp + new Vector3(0, 1.15f, 0), OverSignOrder, new Color(1, 1, 1, Mathf.Clamp01((5.5f - since) * 2)), 0, 0.8f);
                    continue;
                }
                // Over it, as many sparks as its turn: one goes out next.
                bool next = ++turn == 1;
                int sparks = turn, grown = Mathf.Clamp(Mathf.FloorToInt(left / apart), 0, FallenApostleArt.FlameSteps), beat = Settings.ReduceMotion ? 0 : Mathf.FloorToInt(Time.time * 9) % 2;
                Sign(Sprites.Centered($"fx/apostleflame/{grown}/{beat}", () => FallenApostleArt.LampFlame(grown, beat)), lamp + new Vector3(0, 1.1f, 0), OverSignOrder, next ? Color.white : new Color(1, 1, 1, 0.85f));
                Sign(Sprites.Centered($"fx/apostleturn/{sparks}", () => FallenApostleArt.LampTurn(sparks)), lamp + new Vector3(0, 2f, 0), OverSignOrder, Color.white);
                ApostleSnuffOrder += $"{(sparks > 1 ? " " : "")}{sparks}:{lamp.x:0},{lamp.y:0}";
                if (next) PointOffScreen(lamp, Color.white);
            }
        }

        // Put out: the last of it is drawn in to the wings.
        void DrawEmbers(Vector3 lamp)
        {
            var to = _apostleFeet + (_apostleWingLeft.x < _apostleWingRight.x == lamp.x < _apostleFeet.x ? _apostleWingLeft : _apostleWingRight);
            var from = lamp + new Vector3(0, 1.2f, 0);
            int many = Settings.ReduceMotion ? 3 : 8;
            for (int i = 0; i < many; i++)
            {
                float life = 0.42f + 0.05f * i;
                var start = from + (Vector3)(UnityEngine.Random.insideUnitCircle * 0.35f);
                Later(0.03f * i, () =>
                {
                    var ember = Renderer(_root.transform, "Ember drawn in", Sprites.Centered("fx/apostleslashpoint", FallenApostleArt.SlashPoint), GlareGold);
                    ember.transform.localPosition = start;
                    ember.transform.localScale = Vector3.one * 0.8f;
                    ember.sortingOrder = OverSignOrder;
                    _bits.Add(new Bit { Renderer = ember, Velocity = (to - start) / life, Drag = 0, Color = GlareGold, Life = life, LateFade = true });
                });
            }
        }

        // ---- Three slashes: a point of light over it for each still to come ----

        int _slashesLeft;
        float _slashTold;
        int _slashWound;

        void TellSlashes()
        {
            if (FirstOf("triple_slash", k => k == "pin1").HasValue)
            {
                _slashesLeft = 3;
                _slashTold = Time.time;
            }
            if (_slashesLeft == 0) return;
            if (Time.time - _slashTold > 2.6f)
            {
                _slashesLeft = 0;
                return;
            }
            // Over the halo: at the hilt itself they would lie on its face as the blade is drawn back.
            var over = _apostleFeet + new Vector3(0, 5.7f, 0);
            for (int i = 0; i < _slashesLeft; i++)
                Sign(Sprites.Centered("fx/apostleslashpoint", FallenApostleArt.SlashPoint), over + new Vector3((i - 1) * 0.7f, i == 1 ? 0.16f : 0, 0), OverSignOrder, Color.white, 0, 1.25f);
            // Drawn back first: a short bow on the side the blade comes from.
            if (FirstOf("triple_slash", k => k == "pin1" || k == "pin2" || k == "cut4") is HazardState cut && cut.Id != _slashWound && Told(cut) > 0.12f)
            {
                _slashWound = cut.Id;
                int hand = SlashHand(cut);
                var back = Quaternion.Euler(0, 0, -hand * cut.Width * 0.42f) * At3(cut.Direction);
                ApostleArc(At3(cut.Position) + new Vector3(0, 0.5f, 0), back, 1.9f, 50, 0.9f, ApostleLilac);
            }
        }

        // Which way round each of the three goes, one and then the other.
        int SlashHand(HazardState cut) => KindOf(BeatOf(cut)) == "pin2" ? -1 : 1;

        // The outermost edge alone, drawn on the way it is swung: narrow at the wrist, three feathers' ends torn off it last.
        void SweepSlash(HazardState cut)
        {
            _slashesLeft = Mathf.Max(0, _slashesLeft - 1);
            _slashTold = Time.time;
            int hand = SlashHand(cut);
            var at = At3(cut.Position);
            var along = At3(cut.Direction);
            float wide = cut.Width, size = cut.Size;
            Vector3 On(float u) => Quaternion.Euler(0, 0, hand * wide * (u - 0.5f)) * along;
            // The white edge leaves the hand first.
            ApostleLine(at + On(0.04f) * 0.9f + new Vector3(0, 0.4f, 0), at + On(0.08f) * Mathf.Min(3.2f, size * 0.5f), 0.3f, Color.white);
            const int parts = 4;
            for (int i = 0; i < parts; i++)
            {
                float u = (i + 0.5f) / parts, heavy = 0.5f + 0.9f * u;
                void Edge()
                {
                    ApostleArc(at, On(u), size * (0.88f + 0.08f * u), wide / parts * 1.8f, heavy, ApostleLilac);
                    ApostleArc(at, On(u), size * (0.74f + 0.08f * u), wide / parts * 1.6f, heavy * 0.7f, ApostleInk);
                    if (i == 1 || i == 3) LayPlume(at + On(u) * size * 0.84f, Mathf.Atan2(On(u).y, On(u).x) * Mathf.Rad2Deg + hand * 70, 17, 0.45f, 19498, false).Velocity = On(u + 0.2f) * 1.6f;
                }
                if (i == 0) Edge();
                else Later(0.028f * i, Edge);
            }
            // Short ghosts nearer in, with floor between them.
            for (int i = 0; i < 3; i++) ApostleArc(at, On(0.2f + 0.3f * i), size * 0.52f, 30, 0.45f, ApostleInk);
        }

        // ---- The sword follows a feather: the one it will, kept from the throw to the dash ----

        readonly List<(Vector3 From, Vector3 To)> _roads = new List<(Vector3, Vector3)>();
        float _roadsAt;

        void TellChase()
        {
            if (FirstOf("chase_dash", k => k.StartsWith("thread")) is HazardState dash)
            {
                // On the dash's own line from here on, its blade over the same shaft.
                _roads.Clear();
                Shaft(At3(dash.Position), At3(dash.Position) + At3(dash.Direction) * dash.Size, 0.55f + 0.45f * Told(dash));
                return;
            }
            if (_roads.Count == 0) return;
            if (Time.time - _roadsAt > 1.5f)
            {
                _roads.Clear();
                return;
            }
            var mean = Vector3.zero;
            foreach (var road in _roads) mean += (road.To - road.From).normalized;
            var middle = _roads.OrderByDescending(r => Vector3.Dot((r.To - r.From).normalized, mean.normalized)).First();
            Shaft(middle.From, middle.To, 0.95f);
            if (FirstOf("chase_dash", k => k == "pin2") is HazardState ring)
            {
                // And from it a short bright line, its point where it will stand.
                var to = At3(ring.Position);
                var way = (to - _apostleFeet).normalized;
                float reach = 1.2f + 1.3f * Told(ring);
                Sign(PlumeSprite(25, true), to - way * (0.2f + reach * 0.3f), WarnSignOrder, Color.white, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
            }
        }

        void Shaft(Vector3 from, Vector3 to, float strength)
        {
            var way = to - from;
            int pixels = Mathf.Clamp(Mathf.RoundToInt(way.magnitude * Ppu / 32) * 32, 32, 352);
            var shaft = Sign(SpentSprite(pixels, 13), (from + to) / 2, WarnSignOrder, new Color(1, 1, 1, strength), Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
            shaft.transform.localScale = new Vector3(way.magnitude * Ppu / pixels, 1, 1);
        }

        // ---- A wing down each road: its shadow lies where it starts, and goes over to the other side at the turn ----

        void TellWingRoads()
        {
            bool first = true;
            foreach (var road in _apostleNow)
            {
                if (KindOf(BeatOf(road)) != "star") continue;
                float told = Told(road), hand = StarHand(road);
                if (road.TicksLeft > 0 && first) _starHand = hand;
                var along = At3(road.Direction);
                var wing = Sign(WingShadeSprite, At3(road.Position) + along * 0.4f, WarnSignOrder, new Color(1, 1, 1, (first ? 0.95f : 0.4f) * Mathf.Clamp01(told * 6)), Bearing(road.Direction));
                // The first road's hangs to one side of its way, the next one's to the other: it is turned over between them.
                wing.transform.localScale = new Vector3(0.9f + 0.3f * told, (first ? 1 : 0.75f) * (hand > 0 ? -1.1f : 1.1f), 1);
                if (first) PointOffScreen(At3(road.Position) + along * road.Size, Color.white);
                else PointOffScreen(At3(road.Position) + along * road.Size, new Color(1, 1, 1, 0.55f), 0.8f);
                first = false;
            }
        }

        // ---- The wings fallen from the sky: their shadow over the whole floor, folding in on the one place they meet ----

        void TellFallingWings()
        {
            HazardState? left = null, right = null;
            float outLeft = float.MinValue, outRight = float.MinValue;
            Vec2 mean = Vec2.Zero;
            foreach (var road in _apostleNow)
            {
                string kind = KindOf(BeatOf(road));
                if (BlowOf(road).Attack != "fallen_rain" || !(kind.StartsWith("left") || kind.StartsWith("right"))) continue;
                mean += road.Direction;
            }
            if (mean.Length < 0.01f) return;
            mean = mean.Normalized;
            foreach (var road in _apostleNow)
            {
                string kind = KindOf(BeatOf(road));
                if (BlowOf(road).Attack != "fallen_rain" || !(kind.StartsWith("left") || kind.StartsWith("right"))) continue;
                float side = mean.X * road.Direction.Y - mean.Y * road.Direction.X;
                if (side > outLeft) (outLeft, left) = (side, road);
                if (-side > outRight) (outRight, right) = (-side, road);
            }
            if (!(left is HazardState one) || !(right is HazardState two)) return;
            PointOffScreen(At3(one.Position), Color.white, 1.25f);
            var soonest = one.TicksLeft < two.TicksLeft ? one : two;
            float told = Told(soonest), folds = Settings.ReduceMotion ? 0.5f : Mathf.SmoothStep(0, 1, told), shows = Mathf.Clamp01(told * 7) * Mathf.Clamp01((1 - told) * 5);
            var root = At3(one.Position) + At3(mean) * 1.2f;
            float facing = Bearing(mean);
            // The shadow: one wing to either side of where they meet, opened wide, drawing in.
            for (int side = -1; side <= 1; side += 2)
            {
                var wing = Sign(WingShadeSprite, root, WarnSignOrder - 2, new Color(1, 1, 1, 0.62f * shows), facing + side * Mathf.Lerp(74, 34, folds));
                wing.transform.localScale = new Vector3(3.3f, side * 2.3f, 1);
            }
            // The two outermost feathers lean in from outside onto their own roads.
            void Lean(HazardState road, int side)
            {
                var way = Quaternion.Euler(0, 0, side * 26 * (1 - folds)) * At3(road.Direction);
                float length = 8.5f;
                var feather = Sign(Sprites.Centered("fx/apostlegreatplume/136/23", () => FallenApostleArt.GreatPlume(136, 23)), At3(road.Position) + way * (road.Size * 0.62f), WarnSignOrder, new Color(1, 1, 1, 0.85f * shows), Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
                feather.transform.localScale = new Vector3(length * Ppu / 136, 1, 1);
            }
            Lean(one, 1);
            Lean(two, -1);
        }

        // ---- The judgment begun: the shadows of facing lamps, two and two ----

        float _pairsBegan = -99;
        const float PairsLast = 0.95f;

        void TellPairs()
        {
            if (FirstOf("nameless_judgment", k => k == "pin") is HazardState pin) _pairsBegan = Time.time - (pin.Duration - pin.TicksLeft) / (float)World.TicksPerSecond;
            float since = Time.time - _pairsBegan;
            if (since > PairsLast) return;
            var ring = LampRing(out _, out _);
            int half = ring.Count / 2;
            var sprite = Sprites.Get("fx/apostlepairshade", FallenApostleArt.PairShade, new Vector2(0, 0.5f));
            for (int i = 0; i < half; i++)
            {
                float own = since - 0.13f * i, grown = Mathf.Clamp01(own / 0.16f), fades = Mathf.Clamp01((PairsLast - since) / 0.2f);
                if (own <= 0) continue;
                for (int end = 0; end < 2; end++)
                {
                    Vector3 lamp = ring[i + end * half], other = ring[i + (1 - end) * half];
                    var way = other - lamp;
                    var shade = Sign(sprite, lamp, WarnSignOrder - 2, new Color(1, 1, 1, 0.9f * fades), Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
                    shade.transform.localScale = new Vector3(Mathf.Max(0.05f, grown) * 1.15f, 1.2f, 1);
                }
            }
        }

        // From the foot of a feather (and, faintly, from the lamp that throws it) into the ground it spares: one dark way.
        void TieShades()
        {
            bool halves = _halfGround != 0;
            var sprite = Sprites.Get("fx/apostlepairshade", FallenApostleArt.PairShade, new Vector2(0, 0.5f));
            foreach (var view in _client.Hazards())
            {
                var mark = view.State;
                if (!IsApostleShade(mark)) continue;
                var foot = At3(mark.Position) - At3(mark.Direction) * World.ShadeFrom;
                float degrees = Bearing(mark.Direction);
                var neck = Sign(sprite, foot, SafeOrder - 1, new Color(1, 1, 1, halves ? 0.55f : 1), degrees);
                neck.transform.localScale = new Vector3((World.ShadeFrom + 0.5f) * Ppu / FallenApostleArt.PairShadeLength, 0.8f, 1);
            }
            if (Time.frameCount - _apostleWhiteAt <= 1)
                Sign(Sprites.Centered("fx/apostleinkbow", FallenApostleArt.InkBow), _apostleFeet + _apostleHead + new Vector3(0, 0.34f, 0), OverSignOrder - 2, new Color(1, 1, 1, 0.9f));
        }

        // The white court stands: what is pale on it needs ink.
        int _apostleWhiteAt = -9;

        // ---- What a landed blow leaves ----

        // A spent feather on the floor where one was thrown or fell: the shaft to the end, the barbs breaking off it.
        void SpendQuill(Vector3 from, Vector3 to, float wide, float life, float strength = 0.9f)
        {
            var way = to - from;
            if (way.magnitude < 0.5f) return;
            int pixels = Mathf.Clamp(Mathf.RoundToInt(way.magnitude * Ppu / 32) * 32, 32, 352), across = Mathf.Clamp(Mathf.RoundToInt(wide * Ppu / 6) * 6, 6, 30) | 1;
            var quill = Renderer(_root.transform, "A feather spent", SpentSprite(pixels, across), Faded(Color.white, strength));
            var scale = new Vector3(way.magnitude * Ppu / pixels, 1, 1);
            quill.transform.localPosition = (from + to) / 2;
            quill.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
            quill.transform.localScale = scale;
            quill.sortingOrder = FloorSignOrder;
            _bits.Add(new Bit { Renderer = quill, Color = Faded(Color.white, strength), Life = life, Thin = true, LateFade = true, Scale = scale });
        }

        // Where a thrown one ends, a nib left standing a moment.
        void EndNib(Vector3 at, Vector3 along) => LayPlume(at - along * 0.35f, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg, 13, 0.75f, FloorSignOrder + 1, true);

        // Feathers round a ring as a blow lands on it: lying along it one after another the one way round, or pointing in, or out.
        void RingFeathers(Vector3 at, float radius, int many, ApostleGrain lie)
        {
            for (int i = 0; i < many; i++)
            {
                float way = 360f * i / many + 20;
                var side = Quaternion.Euler(0, 0, way) * Vector3.right;
                var round = new Vector3(-side.y, side.x, 0);
                void One()
                {
                    var bit = LayPlume(at + side * radius, lie == ApostleGrain.Turning ? way + 90 : lie == ApostleGrain.Folding ? way + 180 : way, 29, 0.4f, 19499, false);
                    bit.Velocity = lie == ApostleGrain.Turning ? round * 7 : side * (lie == ApostleGrain.Folding ? -2.4f : 5);
                    bit.Drag = lie == ApostleGrain.Folding ? 9 : 4;
                    if (lie == ApostleGrain.Turning) bit.Spin = 7 / radius * Mathf.Rad2Deg * 0.6f;
                }
                if (lie == ApostleGrain.Turning && i > 0) Later(0.022f * i, One);
                else One();
            }
        }

        // At the end of a road the far wing opens, and throws its feathers back the way it came.
        void TurnWing(Vector3 at, Vector3 along)
        {
            float degrees = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg;
            for (int i = -2; i <= 2; i++)
            {
                var way = Quaternion.Euler(0, 0, 180 + 17 * i) * along;
                var bit = LayPlume(at - along * 0.6f, degrees + 180 + 17 * i, 25, 0.38f, 19498, false);
                bit.Velocity = way * (8 - Mathf.Abs(i));
                bit.Drag = 5;
            }
        }

        // How hard a landed blow burns on the floor, and the shared burst over it: what is to come has to show through.
        const float ApostleBlast = 0.5f, ApostleBurst = 0.3f;

        // One black feather cut in two where the sword went by.
        void SplitFeather(Vector3 at, Vector3 along)
        {
            float degrees = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg;
            var side = new Vector3(-along.y, along.x, 0);
            for (int i = -1; i <= 1; i += 2)
            {
                var half = LayPlume(at + side * 0.25f * i, degrees + 12 * i, 21, 0.55f, 19498, false);
                half.Velocity = (side * 2.2f * i + along * 1.2f);
                half.Spin = 130 * i;
                half.Drag = 3;
            }
        }
    }
}
