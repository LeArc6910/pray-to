using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- What tells the old demon king's blows apart (Docs/EffectReview/old_demon_king.md): what is inked inside each of
    // his warnings, small pieces laid over them while they run, what a blow leaves for a moment, and the view that keeps
    // the lantern of his last night in sight. Only how it is drawn: every edge stays the judged one, and the way a warning
    // fills is the shared one. The pictures are GreatMarkArt.OldDemonKing.cs and OldDemonKingArt.Reads.cs. ----
    sealed partial class WorldView
    {
        // Over the next mark's rim, under safe ground; and under everything that hurts.
        const int DemonReadOrder = GreatRimOrder + 1, DemonUnderOrder = DemonFloorOrder + 2;
        // The shared burst of a beat under his own.
        const float DemonBurst = 0.25f;

        static readonly Color DemonGold = new Color(0.94f, 0.72f, 0.34f), DemonSlit = new Color(0.07f, 0.03f, 0.12f);

        // ---- Pieces drawn anew every frame: each has a key, and one nobody drew this frame is gone. ----

        sealed class DemonInkPiece
        {
            public SpriteRenderer Renderer;
            public int Frame;
        }

        readonly Dictionary<long, DemonInkPiece> _demonInks = new Dictionary<long, DemonInkPiece>();
        static readonly List<long> _demonInksGone = new List<long>();
        int _demonInkFrame;

        void DemonPiece(long key, Sprite sprite, Vector3 at, float turn = 0, float alpha = 1, int order = DemonReadOrder, Vector3? scale = null, Color? tint = null, bool flip = false)
        {
            if (alpha <= 0.01f) return;
            if (!_demonInks.TryGetValue(key, out var ink)) _demonInks[key] = ink = new DemonInkPiece { Renderer = Renderer(_root.transform, "Demon read", null, Color.white) };
            ink.Frame = _demonInkFrame;
            var r = ink.Renderer;
            r.sprite = sprite;
            r.flipX = flip;
            r.transform.localPosition = at;
            r.transform.localRotation = Quaternion.Euler(0, 0, turn);
            r.transform.localScale = scale ?? Vector3.one;
            r.sortingOrder = order;
            r.color = Faded(tint ?? Color.white, alpha);
        }

        void DemonLine(long key, Vector3 from, Vector3 to, float pixels, Color color, float alpha, int order = DemonReadOrder)
        {
            var along = to - from;
            if (along.sqrMagnitude < 1e-4f) return;
            DemonPiece(key, Shapes.Square, (from + to) / 2, TurnOf(along), alpha, order, new Vector3(along.magnitude, pixels / Ppu, 1), color);
        }

        void SweepDemonInks()
        {
            _demonInksGone.Clear();
            foreach (var pair in _demonInks)
            {
                if (pair.Value.Frame == _demonInkFrame) continue;
                Object.Destroy(pair.Value.Renderer.gameObject);
                _demonInksGone.Add(pair.Key);
            }
            foreach (long key in _demonInksGone) _demonInks.Remove(key);
            _demonInkFrame++;
        }

        static Sprite DemonSpark(bool gold) => Sprites.Centered($"fx/dream/spark/{gold}", () => OldDemonKingArt.Spark(gold));
        static Sprite DemonCrownSmall(int frame) => Sprites.Centered($"fx/dream/crown/{frame}", () => OldDemonKingArt.CrownMark(frame));

        // ---- The warnings ----

        // What is inked inside one of his marks, made once for it.
        byte[] DemonInkOf(HazardState hazard, HazardField field)
        {
            var (boss, attack) = BlowOf(hazard);
            if (boss != DemonKingId || hazard.Warning == AttackWarning.Safe || IsDemonNight(hazard)) return null;
            var beat = BeatOf(hazard);
            string id = beat?.Of ?? beat?.Id;
            float way = hazard.Direction.Angle, px = 0, py = 0;
            var kind = DemonInk.Plain;
            switch (attack)
            {
                case "black_fire":
                    kind = DemonInk.Fire;
                    break;
                case "gesture":
                    kind = IsHand(hazard, beat) ? DemonInk.Hand : DemonInk.Cracks;
                    // The wrist is where the hand came out of the floor (HandOf): at the near side of the mark.
                    (px, py) = (-hazard.Direction.X * hazard.Size * Ppu * 0.9f, -hazard.Direction.Y * hazard.Size * Ppu * 0.9f);
                    break;
                case "spear":
                    kind = DemonInk.Blade;
                    break;
                case "spiral":
                    kind = id == "home" ? DemonInk.CurlBack : DemonInk.Curl;
                    break;
                case "my_shade":
                    kind = DemonInk.Cracks;
                    break;
                case "mirror_crown":
                    kind = DemonInk.Glass;
                    break;
                case "past_steps":
                    kind = hazard.Shape != HazardShape.Ring ? DemonInk.Steps : id == "back" ? DemonInk.StepsIn : DemonInk.StepsOut;
                    way = PrintWay(hazard, way);
                    break;
                case "dawn":
                    kind = DemonInk.Ash;
                    if (_demonLampAt is Vec2 lamp) (px, py) = ((lamp.X - hazard.Position.X) * Ppu, (lamp.Y - hazard.Position.Y) * Ppu);
                    break;
                case "echo_tide":
                    kind = DemonInk.Foam;
                    break;
                case "lou_face":
                    kind = DemonInk.Glass;
                    break;
            }
            return GreatMarkArt.DemonInked(field, kind, way, px, py, hazard.Id % 7);
        }

        // Which way whoever left the print nearest to a mark was going, in radians.
        float PrintWay(HazardState hazard, float otherwise)
        {
            float near = 2.2f * 2.2f, way = otherwise;
            foreach (var print in _prints)
            {
                float far = (print.At - new Vector3(hazard.Position.X, hazard.Position.Y, 0)).sqrMagnitude;
                if (far >= near) continue;
                near = far;
                way = (print.Renderer.transform.localEulerAngles.z + 90) * Mathf.Deg2Rad;
            }
            return way;
        }

        // Whether it breaks a half of the hall.
        bool IsHalfHall(HazardState hazard) => BlowOf(hazard) == (DemonKingId, "mirror_crown") && BeatOf(hazard)?.Id is "split" or "other";

        // How strongly a mark of his stands, in tenths: the next to land whole, those after it low, and each comes up over
        // the quarter second before its last half second, whatever lands before it. A half of the hall is the widest there
        // is and stands from the moment it is laid, the one that breaks later a little lower.
        bool DemonStands(HazardState hazard, out float now)
        {
            now = 0;
            if (BlowOf(hazard).Boss != DemonKingId) return false;
            float left = hazard.TicksLeft * World.TickSeconds;
            if (IsHalfHall(hazard))
            {
                bool second = false;
                foreach (var other in _greatLive) second |= other.Id != hazard.Id && other.TicksLeft < hazard.TicksLeft && IsHalfHall(other);
                now = second ? 0.7f : Mathf.Lerp(0.8f, 1, Mathf.InverseLerp(0.6f, 0.3f, left));
            }
            else now = hazard.TicksLeft <= _greatNext + GreatTogether ? 1 : 0.7f * Mathf.InverseLerp(0.75f, 0.5f, left);
            now = Mathf.Round(now * 10) / 10;
            return true;
        }

        // Whether a mark of his stands otherwise than it was drawn.
        bool TurnDemonMark(GreatMark great, HazardState hazard)
        {
            if (!DemonStands(hazard, out float now) || great.Inked && now == great.Now) return false;
            great.Now = now;
            return true;
        }

        bool PaintDemonMark(ShapeLayer layer, HazardState hazard, GreatMark great, float progress, bool blink)
        {
            var (boss, attack) = BlowOf(hazard);
            if (boss != DemonKingId) return false;
            var field = layer.Field;
            if (!great.Inked)
            {
                great.Ink = DemonInkOf(hazard, field);
                great.Inked = true;
            }
            float per = Ppu / (float)field.Scale, fx = (_self.Position.x - hazard.Position.X) * per + field.OriginX, fy = field.OriginY - (_self.Position.y - _self.Feet - hazard.Position.Y) * per;
            GreatMarkArt.Demon(field, HazardArt.Tone(ToneOf(hazard)), progress, blink, great.Now, IsHalfHall(hazard), hazard.Shape == HazardShape.Line, great.Ink, fx, fy, great.Join, layer.Buffer);
            return true;
        }

        // A long road of his has its front and the two lines of it: notches of its size would be blocks lying in it.
        bool IsDemonLine(HazardState hazard) => hazard.Shape == HazardShape.Line && BlowOf(hazard).Boss == DemonKingId;

        // The ground under the child he plays hurts nobody and keeps nobody from harm (AttackShape.Lou lays it with no harm in
        // it, and the rule is only not to strike her). It is laid as safe ground, but a green circle would say "stand here": in
        // its place petals of the "do not strike" blossom open out from her, with the floor seen between them and no edge.
        bool PaintLouMark(ShapeLayer layer, HazardState hazard)
        {
            if (hazard.Warning != AttackWarning.Safe || BlowOf(hazard) != (DemonKingId, "lou_face")) return false;
            // By the clock of his body and of the sign over her, so that all three turn together.
            float since = DemonBody(out _) is Body king ? Time.time - king.BossSince : 0;
            GreatMarkArt.LouPetals(layer.Field, Settings.ReduceMotion && LouIsChild(since) ? 1 : Mathf.Clamp01((since - World.LouFlicker) / 0.5f), layer.Buffer);
            return true;
        }

        // Over her head, where the sign of it stands: she is far smaller than he.
        const float LouHead = 2.35f;

        // Struck in the first flicker he is still the king and is hurt (World.LouShown).
        static bool LouIsChild(float since) => since >= World.LouFlicker;

        // ---- Whoever fights, over his effects ----

        bool DemonFights => ActiveBoss != null && _bossInView?.Id == DemonKingId;

        void KeepDemonPeopleOver()
        {
            if (!DemonFights) return;
            bool marked = _greatLive.Count > 0;
            Keep(_self);
            foreach (var other in _others.Values) if (other.Kind == BodyKind.Player) Keep(other);

            void Keep(Body body)
            {
                KeepOver(body, marked ? 1 : EffectsOver(body), true);
                if (body == null || !_overs.TryGetValue(body, out var over) || over.Rim == null) return;
                // In his violet dark an outline of ink is lost: the top of the head and the soles are lined pale.
                for (int i = 2; i < 4; i++) over.Rim[i].color = new Color(0.86f, 0.78f, 1, over.Rim[i].color.a * 0.85f);
            }
        }

        // ---- The view: the lantern of his last night and whoever must reach it, in one picture ----

        const float DemonBackMost = 1.5f;
        float _demonLean, _demonBack = 1;

        bool LampMatters => _demonLampAt != null && _demonNight >= 0 && _demonMorning < 0 && _self != null && _self.Root != null;

        float DemonFit(float deltaTime)
        {
            bool on = LampMatters;
            _demonLean = Mathf.MoveTowards(_demonLean, on ? 1 : 0, Settings.ReduceMotion ? 1 : deltaTime * 1.6f);
            float wanted = 1;
            if (on)
            {
                var lamp = _demonLampAt.Value;
                float half = _camera.orthographicSize / Mathf.Max(0.01f, ViewScale), dx = Mathf.Abs(lamp.X - _self.Position.x), dy = Mathf.Abs(lamp.Y - _self.Position.y), lit = _demonLampLit + 0.6f;
                wanted = Mathf.Clamp(Mathf.Max((dx / 2 + lit) / (half * _camera.aspect), (dy / 2 + lit) / half), 1, DemonBackMost);
            }
            _demonBack = Mathf.MoveTowards(_demonBack, wanted, Settings.ReduceMotion ? 1 : deltaTime * 0.7f);
            return _demonBack;
        }

        // Half way between the two, and never so far that the one who plays is at the edge.
        Vector3 LeanToLamp(Vector3 focus)
        {
            if (_demonLean <= 0 || !(_demonLampAt is Vec2 lamp) || _self == null) return focus;
            var off = new Vector3(lamp.X - _self.Position.x, lamp.Y - _self.Position.y, 0) / 2;
            if (off.magnitude > 6) off *= 6 / off.magnitude;
            return Vector3.Lerp(focus, new Vector3(_self.Position.x + off.x, _self.Position.y + off.y, focus.z), Mathf.SmoothStep(0, 1, _demonLean));
        }

        BossContext DemonNightContext(Vector3 at, int seed)
        {
            var c = new BossContext { Ramp = FxRamp.Blackfire, Size = World.DreamHalf * Ppu, Width = 999, Seed = seed };
            if (!(_demonLampAt is Vec2 lamp)) return c;
            var to = new Vector3(lamp.X, lamp.Y, 0) - at;
            (c.Dir, c.Width, c.Inner) = (TurnOf(to), to.magnitude * Ppu, _demonLampLit * Ppu);
            return c;
        }

        // ---- What a blow leaves to be seen for a moment ----

        enum DemonSignKind
        {
            // The prongs and the gold at the root of the first lance, and the two roads' crossing.
            LanceCrown,
            // Embers running from a burnt turn of the spiral to the next.
            Tail,
            // A print burnt black where someone trod.
            Burnt,
            // The edge a half of the hall broke along, from a corner.
            Edge,
            // A strand of pale hair, from where the crown was to her face.
            Hair,
            // The morning's warmth left on the floor.
            Warm,
            // Where the fingertips of a closed hand went out.
            Tips,
        }

        sealed class DemonSign
        {
            public DemonSignKind Kind;
            public Vector3 At, To;
            public float Turn, Born, Life;
            public int Id;
        }

        readonly List<DemonSign> _demonSigns = new List<DemonSign>();
        int _demonSignId;
        float _demonCrossed = -9;

        void AddDemonSign(DemonSignKind kind, Vector3 at, float life, float turn = 0, Vector3? to = null)
        {
            if (_demonSigns.Count >= 40) _demonSigns.RemoveAt(0);
            _demonSigns.Add(new DemonSign { Kind = kind, At = at, To = to ?? at, Turn = turn, Born = Time.time, Life = life, Id = _demonSignId++ & 1023 });
        }

        void DemonSigns(HazardState hazard, string attack, Vector3 at, Vector3 along)
        {
            if (hazard.Warning == AttackWarning.Safe) return;
            switch (attack)
            {
                case "spear":
                    // Once for each pair that comes at the same time: they cross on a print of the shade's.
                    if (Time.time - _demonCrossed < 0.2f) return;
                    _demonCrossed = Time.time;
                    AddDemonSign(DemonSignKind.LanceCrown, at + along * hazard.Size / 2, 0.55f, TurnOf(along));
                    return;
                case "gesture" when IsHand(hazard, BeatOf(hazard)):
                    AddDemonSign(DemonSignKind.Tips, at, 0.62f, TurnOf(along), at + along * hazard.Size);
                    return;
                case "spiral":
                    HazardState? next = null;
                    foreach (var view in _client.Hazards())
                    {
                        var other = view.State;
                        if (other.Id == hazard.Id || other.TicksLeft <= 2 || BlowOf(other) != (DemonKingId, "spiral")) continue;
                        float far = (new Vector3(other.Position.X, other.Position.Y, 0) - at).magnitude;
                        if (far < 0.4f || far > 4.6f || next is HazardState known && known.TicksLeft <= other.TicksLeft) continue;
                        next = other;
                    }
                    if (next is HazardState to) AddDemonSign(DemonSignKind.Tail, at, 0.34f, 0, new Vector3(to.Position.X, to.Position.Y, 0));
                    return;
                case "past_steps" when hazard.Shape == HazardShape.Circle:
                    AddDemonSign(DemonSignKind.Burnt, at, 2.2f, PrintWay(hazard, hazard.Direction.Angle) * Mathf.Rad2Deg);
                    return;
                case "mirror_crown" when IsHalfHall(hazard):
                    AddDemonSign(DemonSignKind.Edge, at, 0.75f, TurnOf(new Vector3(-along.y, along.x, 0)));
                    return;
            }
        }

        void DrawDemonSigns()
        {
            for (int i = _demonSigns.Count - 1; i >= 0; i--)
            {
                var sign = _demonSigns[i];
                float age = Time.time - sign.Born, u = age / sign.Life;
                if (u >= 1 || u < 0)
                {
                    _demonSigns.RemoveAt(i);
                    continue;
                }
                long key = 1_000_000L + sign.Id * 64L;
                switch (sign.Kind)
                {
                    case DemonSignKind.LanceCrown:
                    {
                        float up = Mathf.Clamp01(age / 0.05f), left = 1 - Mathf.Clamp01((u - 0.5f) / 0.5f);
                        DemonPiece(key, Sprites.Standing("fx/dream/lancecrown", OldDemonKingArt.LanceCrown), sign.At + new Vector3(0, -0.1f, 0), 0, left, ShadeOrder - 2, new Vector3(1, up, 1));
                        // Where the two roads meet takes the strain: a short cross of light, and a shard thrown off each arm.
                        float strain = 1 - Mathf.Clamp01(age / 0.22f);
                        for (int k = 0; k < 4; k++)
                        {
                            var way = WayOf(sign.Turn + 45 + 90 * k);
                            DemonLine(key + 1 + k, sign.At + way * (0.25f + 1.1f * (1 - strain)), sign.At + way * (0.7f + 1.5f * (1 - strain)), 1, DemonPale, strain);
                        }
                        DemonPiece(key + 6, DemonSpark(true), sign.At, 0, strain);
                        break;
                    }
                    case DemonSignKind.Tail:
                        for (int k = 0; k < 7; k++)
                        {
                            float p = u * 1.25f - k * 0.09f;
                            if (p < 0 || p > 1) continue;
                            DemonPiece(key + k, k == 0 ? DemonSpark(false) : Shapes.Square, Vector3.Lerp(sign.At, sign.To, p), 0, 1 - 0.13f * k, DemonReadOrder, k == 0 ? (Vector3?)null : Vector3.one * ((k < 3 ? 3f : 2f) / Ppu), k == 0 ? Color.white : k < 3 ? DemonPale : DemonViolet);
                        }
                        break;
                    case DemonSignKind.Burnt:
                        if (age < 0.16f) DemonPiece(key, DemonSpark(false), sign.At, 0, 1 - age / 0.16f, DemonReadOrder, Vector3.one * (1.4f - 3 * age));
                        for (int k = 0; k < 2; k++)
                            DemonPiece(key + 1 + k, Sprites.Centered("fx/dream/print/lit", () => OldDemonKingArt.Footprint(true)), sign.At + Quaternion.Euler(0, 0, sign.Turn) * new Vector3(k == 0 ? 0.28f : -0.2f, k == 0 ? 0.24f : -0.24f, 0), sign.Turn - 90,
                                (1 - u) * Mathf.Clamp01((age - 0.06f) / 0.1f), ScarOrder + 1, Vector3.one * 1.35f, age < 0.5f ? DemonPale : new Color(0.36f, 0.2f, 0.5f), k == 1);
                        break;
                    case DemonSignKind.Edge:
                    {
                        // Dark with a pale line in it, held until the pieces have come down.
                        var way = WayOf(sign.Turn);
                        float left = 1 - Mathf.Clamp01((u - 0.7f) / 0.3f), half = World.DreamHalf;
                        DemonLine(key, sign.At - way * half, sign.At + way * half, 3, DemonSlit, 0.9f * left);
                        DemonLine(key + 1, sign.At - way * half, sign.At + way * half, 1, DemonPale, left);
                        if (age < 0.3f) DemonPiece(key + 2, DemonSpark(false), sign.At + way * Mathf.Lerp(-Mathf.Min(half, 9), Mathf.Min(half, 9), age / 0.3f), 0, 1, DemonReadOrder, Vector3.one * 1.3f);
                        break;
                    }
                    case DemonSignKind.Hair:
                        for (int k = 0; k < 6; k++)
                        {
                            float p = Mathf.Clamp01(u * 1.3f) - 0.07f * k;
                            if (p < 0) continue;
                            var at = Vector3.Lerp(sign.At, sign.To, p) + new Vector3(0.35f * Mathf.Sin(p * Mathf.PI), 0, 0);
                            DemonPiece(key + k, Shapes.Square, at, 0, (1 - u) * (1 - 0.14f * k), DemonReadOrder, new Vector3(2f / Ppu, (5f - 0.5f * k) / Ppu, 1), new Color(0.94f, 0.9f, 1));
                        }
                        break;
                    case DemonSignKind.Tips:
                    {
                        float lit = (age - 0.3f) / 0.3f, size = (sign.To - sign.At).magnitude;
                        if (lit <= 0 || lit >= 1) break;
                        for (int k = 0; k < 5; k++)
                        {
                            var tip = sign.At - WayOf(sign.Turn) * size * 0.86f + WayOf(sign.Turn + (k - 2) * 17) * size * (1.62f - 0.1f * Mathf.Abs(k - 2));
                            DemonPiece(key + k, DemonSpark(false), tip + new Vector3(0, 0.25f * lit, 0), 0, 1 - lit, DemonReadOrder, Vector3.one * (0.75f - 0.4f * lit));
                        }
                        break;
                    }
                    case DemonSignKind.Warm:
                        _demonLights.Add(new LightSource(new Vec2(sign.At.x, sign.At.y), 3.2f, 0.8f * (1 - u), new Rgba(255, 206, 120), tints: true));
                        break;
                }
            }
        }

        // ---- While they run ----

        Body DemonBody(out EntityView king)
        {
            king = default;
            if (!DemonFights || !(ActiveBoss is EntityView view) || !_others.TryGetValue(view.Id, out var body) || body.Shape == null) return null;
            king = view;
            return body;
        }

        // Once a frame, before the warnings are drawn (DrawDreamHall).
        void DemonReads()
        {
            DrawDemonSigns();
            var king = DemonBody(out var view);
            if (king != null)
            {
                string attack = view.BossState == BossState.Telegraph ? view.BossAttack?.Id : null;
                float since = Time.time - king.BossSince;
                var feet = king.Position;
                switch (attack)
                {
                    case "black_fire":
                        // The palm catches the light of what it calls, just before.
                        Blip(20_000, feet + _demonHand, since, 0.1f, 0.3f, false);
                        break;
                    case "gesture":
                        // First his own wrist, then the wrist of the hand that answers it (below).
                        Blip(20_000, feet + _demonHand + new Vector3(0, 0.12f, 0), since, 0, 0.22f, true);
                        break;
                    case "spiral":
                        SpiralStrand(feet + _demonHand, since);
                        break;
                    case "mirror_crown":
                        CrownsAnswer(feet + _demonHead, since);
                        break;
                    case "lou_face":
                        LouReads(king, feet, since, view.BossAttack.Telegraph);
                        break;
                }
            }
            // A dark breath behind every crown that follows a fighter: what the mirror throws back stays off its points.
            for (int i = 0; i < _crownMarks.Count; i++)
                if (_crownMarks[i].enabled) DemonPiece(20_230 + i, Sprites.Centered("fx/dream/cloth", OldDemonKingArt.DarkCloth), _crownMarks[i].transform.localPosition, 0, 0.6f, DemonReadOrder, new Vector3(0.62f, 0.5f, 1));
            DemonMarkReads(king);
            LampReads();
            SweepDemonInks();
        }

        void Blip(long key, Vector3 at, float since, float from, float over, bool gold)
        {
            float u = (since - from) / over;
            if (u < 0 || u > 1) return;
            float s = Mathf.Sin(u * Mathf.PI);
            DemonPiece(key, DemonSpark(gold), at, 0, s, DemonReadOrder, Vector3.one * (0.6f + 0.6f * s));
        }

        // A strand of the fire in his hand comes undone into the first turns of the spiral.
        void SpiralStrand(Vector3 hand, float since)
        {
            int arm = 0;
            foreach (var view in _client.Hazards())
            {
                if (BlowOf(view.State) != (DemonKingId, "spiral") || view.State.TicksLeft > _greatNext + GreatTogether || arm >= 4 || since > 1.1f) continue;
                var to = new Vector3(view.State.Position.X, view.State.Position.Y, 0);
                float p = Mathf.Clamp01(view.Progress * 1.6f);
                var side = new Vector3(-(to - hand).y, (to - hand).x, 0) * 0.35f;
                var last = hand;
                const int Parts = 7;
                for (int i = 1; i <= Parts; i++)
                {
                    float u = p * i / Parts;
                    var at = Vector3.Lerp(hand, to, u) + side * Mathf.Sin(u * Mathf.PI);
                    DemonLine(20_100 + arm * 16 + i, last, at, i < 4 ? 2 : 1, i < 4 ? DemonViolet : DemonPale, (0.35f + 0.5f * i / Parts) * (1 - 0.6f * view.Progress));
                    last = at;
                }
                arm++;
            }
        }

        // The gold of the king's crown, the crown upside down in the glass between them, and the crown over whoever it is for:
        // one after another, so that it is read whose crown falls.
        void CrownsAnswer(Vector3 crown, float since)
        {
            var mark = _self.Position + new Vector3(0, 2.1f, 0);
            Blip(20_200, crown + new Vector3(0, 0.4f, 0), since, 0.05f, 0.3f, true);
            float u = (since - 0.3f) / 0.4f;
            if (u > 0 && u < 1) DemonPiece(20_201, DemonCrownSmall(0), (crown + mark) / 2, 180, 0.75f * Mathf.Sin(u * Mathf.PI), DemonReadOrder, null, new Color(0.8f, 0.76f, 1));
            Blip(20_202, mark + new Vector3(0, 0.45f, 0), since, 0.65f, 0.35f, true);
            if (since > 1.8f) return;
            for (int i = 0; i < 5; i++)
            {
                float p = (since * 1.4f + i * 0.2f) % 1;
                DemonPiece(20_210 + i, Shapes.Square, Vector3.Lerp(crown, mark, p) + new Vector3(0, 0.8f * Mathf.Sin(p * Mathf.PI), 0), 0, 0.7f * Mathf.Sin(p * Mathf.PI), DemonReadOrder, Vector3.one * (2f / Ppu), DemonGold);
            }
        }

        // The child: dark cloth behind a pale face, the time left told by light that runs down her hair and in to it.
        void LouReads(Body king, Vector3 feet, float since, float whole)
        {
            Vector3 stand = feet + new Vector3(0, 0.3f - king.Feet, 0), face = stand + new Vector3(0, 0.95f, 0);
            float p = Mathf.Clamp01(since / Mathf.Max(0.1f, whole)), shown = Mathf.Clamp01((since - 0.45f) / 0.25f);
            // Before she is there, a face seen from the side goes through his shadow.
            if (since < 0.75f)
            {
                float u = since / 0.75f;
                DemonPiece(20_300, Sprites.Get("fx/dream/lou/True", () => OldDemonKingArt.LouAwake(true), new Vector2(0.5f, 0)), stand + new Vector3(1 + 0.3f * u, -0.5f, 0), 0, 0.9f * Mathf.Sin(u * Mathf.PI), ScarOrder + 2, null, new Color(0.7f, 0.6f, 0.95f), king.Shape.flipX);
            }
            if (since > 0.5f && _demonHairAt != king.BossSince)
            {
                _demonHairAt = king.BossSince;
                AddDemonSign(DemonSignKind.Hair, feet + _demonHead + new Vector3(0.2f, 0.3f, 0), 0.5f, 0, face);
            }
            DemonPiece(20_301, Sprites.Centered("fx/dream/cloth", OldDemonKingArt.DarkCloth), stand + new Vector3(0, 0.6f, 0), 0, 0.9f * shown, ScarOrder + 1);
            // She herself, over the red he winds up in: first to the front, then turned the way he was looking, and she stays
            // clear until the crown is back.
            bool turned = p > 0.55f;
            DemonPiece(20_302, Sprites.Get($"fx/dream/lou/{turned}", () => OldDemonKingArt.LouAwake(turned), new Vector2(0.5f, 0)), stand, 0, shown, DemonReadOrder, null, null, king.Shape.flipX);
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 7; i++)
                {
                    // Down the hair and round the feet: it comes undone as the time goes.
                    float q = i / 6f, lit = Mathf.Clamp01(p * 7 - i);
                    var at = face + new Vector3(side * (0.5f + 0.1f * Mathf.Sin(q * 5) + 0.6f * q * q), 0.3f - 1.3f * q, 0);
                    DemonPiece(20_310 + (side + 1) * 8 + i, Shapes.Square, at, 0, 0.9f * lit * shown, DemonReadOrder, new Vector3(1f / Ppu, 3f / Ppu, 1), new Color(1, 0.97f, 0.9f));
                }
            // Light gathers to her from the edge of the ground she stands on: nearer as less is left.
            float ring = 2.6f * (1 - p);
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30 + 50 * p, flow = (since * 0.9f + i * 0.37f) % 1;
                var at = face + WayOf(a) * (0.5f + ring * (1 - 0.35f * flow));
                DemonPiece(20_340 + i, i % 3 == 0 ? DemonSpark(true) : Shapes.Square, at, 0, 0.85f * shown * (1 - 0.5f * flow), DemonReadOrder, i % 3 == 0 ? Vector3.one * 0.6f : Vector3.one * (2f / Ppu), i % 3 == 0 ? Color.white : DemonLamp);
            }
        }

        float _demonHairAt = -1;

        float ShadeThin(Vector3 at)
        {
            var off = at - _self.Position;
            return Mathf.Lerp(0.3f, 1, Mathf.Clamp01((Mathf.Sqrt(off.x * off.x + off.y * off.y * 0.6f) - 0.6f) / 1.2f));
        }

        // What lies on single marks: wrists, toes, the shade that left, the half of the hall, the crown that is to come again.
        void DemonMarkReads(Body king)
        {
            int trodden = 0;
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                if (hazard.Warning == AttackWarning.Safe) continue;
                var (boss, attack) = BlowOf(hazard);
                if (boss != DemonKingId) continue;
                long key = 2_000_000L + (hazard.Id & 0xFFFF) * 16L;
                var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
                var along = new Vector3(hazard.Direction.X, hazard.Direction.Y, 0);
                var across = new Vector3(-along.y, along.x, 0);
                float p = view.Progress;
                bool next = hazard.TicksLeft <= _greatNext + GreatTogether;
                var beat = BeatOf(hazard);
                switch (attack)
                {
                    case "gesture" when IsHand(hazard, beat):
                    {
                        var wrist = at - along * hazard.Size * 0.86f;
                        float u = (p - 0.18f) / 0.3f;
                        if (u > 0 && u < 1) DemonPiece(key, DemonSpark(true), wrist, 0, Mathf.Sin(u * Mathf.PI));
                        // Its root: thin dark lines that run from the wrist into the cracks of the floor.
                        for (int i = -1; i <= 1; i++)
                            DemonLine(key + 2 + i, wrist + across * (i * 0.22f), wrist - along * (0.9f - 0.2f * Mathf.Abs(i)) * Mathf.Clamp01(p * 3) + across * (i * 0.55f), 2 - Mathf.Abs(i), DemonSlit, 0.85f, HandOrder - 1);
                        break;
                    }
                    case "my_shade" when hazard.Shape == HazardShape.Line:
                    {
                        // It left from here: the blot under its feet, and the face of whose it is for a moment.
                        var root = at + along * hazard.Size / 2;
                        int pool = Mathf.FloorToInt(Time.time * 7) % 8;
                        DemonPiece(key, Sprites.Centered($"fx/dream/pool/{pool}", () => OldDemonKingArt.ShadePool(pool)), root, 0, next ? 0.9f : 0.5f, ScarOrder + 1, Vector3.one * (0.7f + 0.5f * p), DemonSlit);
                        float u = p / 0.6f;
                        if (u >= 1) break;
                        foreach (var (_, _, shade) in _shadesWalking)
                        {
                            // The one on this road, were it still on the near end of it or already past.
                            var off = shade - root;
                            if (Mathf.Abs(off.x * across.x + off.y * across.y) > 1.3f || ShadeThin(shade) < 0.95f) continue; // never over a fighter
                            DemonPiece(key + 1, Sprites.Centered("fx/dream/profile/self", () => OldDemonKingArt.Profile()), shade + new Vector3(0, 0.75f, 0), 0, 0.95f * Mathf.Sin(u * Mathf.PI), DemonReadOrder, Vector3.one * 1.2f, null, along.x > 0);
                            break;
                        }
                        break;
                    }
                    case "past_steps" when hazard.Shape == HazardShape.Circle:
                    {
                        // They get up again in the order they were trodden, each in the place it was.
                        float rise = Mathf.Clamp01((p - 0.1f) / 0.5f);
                        if (rise <= 0 || trodden++ > 8 || _self.Shape.sprite == null) break;
                        DemonPiece(key, _self.Shape.sprite, at + new Vector3(0, _self.Feet, 0) + _self.Shape.transform.localPosition, 0, (next ? 0.6f : 0.28f) * rise, HandOrder - 2, new Vector3(1, 0.4f + 0.6f * rise, 1), new Color(0.3f, 0.16f, 0.5f), _self.Shape.flipX);
                        break;
                    }
                    case "mirror_crown" when beat?.Id is "split" or "other":
                    {
                        // Its edge from wall to wall stands from the first; how long is left is told inside it only.
                        float half = World.DreamHalf, strong = DemonStands(hazard, out float stands) ? stands : 1;
                        DemonLine(key, at - across * half, at + across * half, 3, DemonSlit, 0.85f * strong);
                        DemonLine(key + 1, at - across * half, at + across * half, 1, DemonPale, strong);
                        float u = (p - 0.55f) / 0.45f;
                        if (u > 0) DemonPiece(key + 2, DemonSpark(false), at - across * Mathf.Min(half, 8) + along * 0.2f, 45 * u, u);
                        break;
                    }
                    case "mirror_crown" when hazard.Shape == HazardShape.Circle:
                    {
                        // What comes again hangs upside down in the glass where it will fall, and the mirror across from it
                        // shows the crown first.
                        float u = p / 0.6f;
                        if (u >= 1 || !next && beat?.Repeats != true) break;
                        float shine = 0.8f * Mathf.Sin(u * Mathf.PI);
                        if (beat?.Repeats == true) DemonPiece(key, DemonCrownSmall(0), at, 180, shine, DemonReadOrder, null, new Color(0.78f, 0.72f, 1));
                        var middle = new Vector3(_dreamMiddle.X, _dreamMiddle.Y, 0);
                        var off = at - middle;
                        if (off.sqrMagnitude < 1) break;
                        float turn = Mathf.Floor(Mathf.Repeat(TurnOf(-off), 360) / 45) * 45 + 22.5f;
                        DemonPiece(key + 1, DemonCrownSmall(0), middle + WayOf(turn) * 14.6f + new Vector3(0, 0.2f, 0), 0, shine, DemonReadOrder, null, DemonGold);
                        break;
                    }
                    case "echo_tide" when next && beat?.Repeats != true:
                    {
                        // Whoever said it looks up as it goes out.
                        foreach (var prop in _dreamProps.Values)
                            if (prop.Eyes != null && (prop.Body.transform.localPosition - at).sqrMagnitude < 9) prop.Eyes.color = Color.Lerp(DemonShadeDim, Color.white, p);
                        break;
                    }
                }
            }
        }

        static readonly Color DemonShadeDim = new Color(0.7f, 0.55f, 0.9f);

        float _demonGlow = 1;
        int _demonGlowFrame = -1;

        // How much of the lantern burns: all of it while a night is to come, and it is out soon after the last has fallen.
        float LampGlow()
        {
            if (_demonGlowFrame == Time.frameCount) return _demonGlow;
            _demonGlowFrame = Time.frameCount;
            bool keeps = _demonNightFell < 0 || Time.time - _demonNightFell < 0.45f;
            if (!keeps) foreach (var view in _client.Hazards()) keeps |= IsDemonNight(view.State);
            return _demonGlow = Mathf.MoveTowards(_demonGlow, keeps ? 1 : 0, Time.deltaTime / (keeps ? 0.1f : 0.4f));
        }

        // The edge of the lantern's light over the fire, its likeness in the floor, and the way to it when it is off the view.
        void LampReads()
        {
            if (!(_demonLampAt is Vec2 lamp) || _demonNight < 0) return;
            float left = LampGlow() * (_demonMorning < 0 ? 1 : 1 - Mathf.Clamp01((Time.time - _demonMorning) / 0.9f));
            if (left <= 0) return;
            var at = new Vector3(lamp.X, lamp.Y, 0);
            int r = Mathf.RoundToInt(_demonLampLit * Ppu);
            DemonPiece(30_000, Sprites.Centered($"fx/dream/lamprim/{r}", () => OldDemonKingArt.LampRim(r)), at, 0, left * (0.85f + 0.15f * Mathf.Sin(Time.time * 7)));
            for (int i = 0; i < 4; i++)
                DemonPiece(30_001 + i, Shapes.Square, at + new Vector3(0.06f * Mathf.Sin(Time.time * 5 + i * 2), -0.2f - 0.28f * i, 0), 0, left * (0.5f - 0.1f * i), ScarOrder + 2, new Vector3((7f - i * 1.5f) / Ppu, 2f / Ppu, 1), DemonLamp);
            if (_demonMorning >= 0) return;
            var eye = _camera.transform.position - _root.transform.position;
            float half = _camera.orthographicSize - 0.7f, wide = half * _camera.aspect;
            var off = at - new Vector3(eye.x, eye.y, 0);
            float over = Mathf.Max(Mathf.Abs(off.x) / wide, Mathf.Abs(off.y) / half);
            if (over <= 1) return;
            DemonPiece(30_010, Sprites.Centered("fx/dream/lampway", OldDemonKingArt.LampWay), new Vector3(eye.x, eye.y, 0) + off / over, TurnOf(off), 0.7f + 0.3f * Mathf.Sin(Time.time * 9));
        }

        // The morning stays a while on what it touched first: his hair and the edge of the floor.
        void DemonWarmth(Vector3 middle)
        {
            if (DemonBody(out _) is Body king) AddDemonSign(DemonSignKind.Warm, king.Position + _demonHead, 2.6f);
            for (int i = 0; i < 6; i++) AddDemonSign(DemonSignKind.Warm, middle + new Vector3(-7.5f + 3 * i, 6.5f, 0), 2 + 0.15f * i);
        }
    }
}
