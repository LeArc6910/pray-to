using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // What the crown wraith lays in its own warnings while they fill (Docs/EffectReview/crown_wraith.md): the hand over a
    // grasp, the point of a spear, the pair about to run, the drowned hand under the water. The shapes, the fronts and
    // the edges stay GreatMarks' and HazardArt's; these are only pictures lying in them or over them.
    sealed partial class WorldView
    {
        // Under a warning's filling, in it, and over every effect with the rims.
        const int CrownUnder = DarkOrder + 9, CrownIn = DarkOrder + 11, CrownOver = GreatRimOrder + 1;

        readonly List<SpriteRenderer> _crownSigns = new List<SpriteRenderer>();
        int _crownSignsUsed;
        // Beats whose one sign for all of their marks is laid this frame.
        readonly HashSet<int> _crownSigned = new HashSet<int>();

        // For the playtests: signs laid this frame.
        public int CrownSignsShown => _crownSignsUsed;

        // Before the marks are drawn. What was laid last frame goes; one's own place and the wisps' waves are laid here.
        void ReadyCrownSigns()
        {
            for (int i = 0; i < _crownSignsUsed; i++) if (_crownSigns[i] != null) _crownSigns[i].enabled = false;
            _crownSignsUsed = 0;
            _crownSigned.Clear();
            if (_bossInView?.Id != CrownWraithId)
            {
                if (_wispsLit.Count > 0) _wispsLit.Clear();
                return;
            }
            // A bright point with a dark rim over whatever crosses at one's own feet.
            if (_greatFootShown > 0 && _self != null && _self.Root != null)
                CrownSign("feet", CrownTellArt.Feet, new Vector3(_self.Position.x, _self.Position.y - _self.Feet + 0.12f, 0), 0, GreatFootOrder + 1, _greatFootShown);
            WispSigns();
            ImageSigns();
        }

        SpriteRenderer CrownSign(string key, Func<PixelImage> draw, Vector3 at, float degrees, int order, float alpha, float longer = 1, float px = 0.5f, float py = 0.5f)
        {
            var sprite = Sprites.Get("wraith/tell/" + key, draw, new Vector2(px, py));
            SpriteRenderer sign = _crownSignsUsed < _crownSigns.Count ? _crownSigns[_crownSignsUsed] : null;
            if (sign == null)
            {
                sign = Renderer(_root.transform, "Crown sign", sprite, Color.white);
                if (_crownSignsUsed < _crownSigns.Count) _crownSigns[_crownSignsUsed] = sign;
                else _crownSigns.Add(sign);
            }
            _crownSignsUsed++;
            sign.enabled = true;
            sign.sprite = sprite;
            sign.flipX = sign.flipY = false;
            sign.sortingOrder = order;
            sign.color = new Color(1, 1, 1, alpha);
            sign.transform.localPosition = at;
            sign.transform.localRotation = Quaternion.Euler(0, 0, degrees);
            sign.transform.localScale = new Vector3(longer, 1, 1);
            return sign;
        }

        // A thin line of `kind` (CrownTellArt.Strand) from one place to another.
        void CrownStrand(int kind, Vector3 from, Vector3 to, int order, float alpha)
        {
            var way = to - from;
            if (way.magnitude < 0.2f) return;
            CrownSign("strand" + kind, () => CrownTellArt.Strand(kind), from, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg, order, alpha, way.magnitude * Ppu / 4, 0, 0.5f);
        }

        // The stuff behind the front of one of its own marks.
        GreatStuff CrownStuff(HazardState hazard)
        {
            if (!(BeatOf(hazard) is BossBeat beat)) return GreatStuff.Souls;
            return CrownWraithArt.WayOf(beat.Id) switch
            {
                "claw" => GreatStuff.Nails,
                "bend" or "drag" => GreatStuff.Blade,
                "swap" or "cut" => GreatStuff.Steps,
                "seat" => GreatStuff.Flakes,
                "waltz" => GreatStuff.Hem,
                "hunt" or "toe" or "hold" => GreatStuff.Pool,
                _ => GreatStuff.Souls,
            };
        }

        // What strikes with a picture that is itself where it went, so that nothing more is strewn over it.
        static bool CrownLeavesBare(BossBeat beat) => CrownWraithArt.WayOf(beat.Id) is "rod" or "fork" or "twig" or "brand" or "hunt" or "hold" or "image" or "bend" or "back" or "fore" or "swap" or "cut" or "meet" or "toe";

        // What its blows leave on the floor where that is not the prints of the waltz. False: those, or the shared ones.
        bool CrownScar(HazardState hazard, HazardField field, byte[] buffer)
        {
            string way = CrownWay(hazard), attack = BlowOf(hazard).Attack ?? "";
            // The brands are the storm's own to draw, the water closes over a hand, and nothing broke where an image rose.
            if (way is "brand" or "hunt" or "hold" || attack is "mirror" or "sunken_hands" && way == "")
            {
                Array.Clear(buffer, 0, field.Width * field.Height * 4);
                return true;
            }
            if (attack != "lightning_fall" || hazard.Shape != HazardShape.Circle) return false;
            // Cracks only along the ways its lightning ran (BossEffects.CrownRod, CrownFork).
            int arms = way == "fork" || way == "twig" ? 4 : 5;
            var ways = new float[arms];
            float turn = hazard.Direction.Angle * Mathf.Rad2Deg;
            var back = _crownShown - At3(hazard.Position);
            if (arms == 4) turn = Mathf.Atan2(back.y, back.x) * Mathf.Rad2Deg;
            for (int i = 0; i < arms; i++) ways[i] = arms == 4 ? turn + 180 + 42 * (i - 1.5f) : BossEffects.CrownArm(turn, i, arms, hazard.Id);
            CrownBlastArt.Cracks(field, ways, hazard.Size * Ppu, hazard.Id, buffer, true);
            return true;
        }

        string CrownWay(HazardState hazard) => BlowOf(hazard).Boss == CrownWraithId && BeatOf(hazard) is BossBeat beat ? CrownWraithArt.WayOf(beat.Id) : "";

        // Whether a mark of its is one whose edge shows over the effects before its own turn (they cross where one must
        // stand), and how strongly.
        bool CrownKeepsRim(HazardState hazard, out float strength)
        {
            string way = CrownWay(hazard);
            strength = 0.6f;
            return IsGreatLive(hazard.Id) && (way == "bend" || way == "meet" || way == "swap");
        }

        // How bright the edge that lands next is: of many lines at once, the two by one's own feet.
        float CrownRimStrength(HazardState hazard)
        {
            string way = CrownWay(hazard);
            // The two halls draw the edge of what they spare themselves (CrownBallroom.Spares, CrownStorm.Spared).
            if (way == "waltz" || way == "eye") return 0;
            if (way != "back" && way != "fore" || _self == null) return 1;
            int nearer = 0;
            float own = LineAway(hazard);
            foreach (var other in _greatLive)
                if (other.Id != hazard.Id && other.Shape == HazardShape.Line && Mathf.Abs(other.TicksLeft - hazard.TicksLeft) <= GreatTogether && LineAway(other) < own - 0.001f) nearer++;
            return nearer < 2 ? 1 : 0.4f;
        }

        float LineAway(HazardState line)
        {
            float dx = _self.Position.x - line.Position.X, dy = _self.Position.y - _self.Feet - line.Position.Y;
            return Mathf.Abs(-dx * line.Direction.Y + dy * line.Direction.X);
        }

        // The small circles of its lightning tell their time at the middle, the great ones round their edge.
        bool CrownTellsAtMiddle(HazardState hazard) => hazard.Beat == 0 && BlowOf(hazard).Boss == CrownWraithId && hazard.Shape == HazardShape.Circle && hazard.Harmful;

        void CrownWraithWarns(HazardState hazard, float progress)
        {
            if (hazard.Warning == AttackWarning.Hidden) return;
            var at = At3(hazard.Position);
            string attack = BlowOf(hazard).Attack ?? "";
            if (attack == "mirror" && !hazard.Harmful)
            {
                MirrorSign(hazard, at, progress);
                return;
            }
            if (progress <= 0) return;
            bool next = hazard.TicksLeft <= _greatNext + GreatTogether;
            float turn = hazard.Direction.Angle * Mathf.Rad2Deg, now = Settings.ReduceMotion ? 0 : Time.time, left = hazard.TicksLeft / (float)World.TicksPerSecond;
            var way = new Vector3(hazard.Direction.X, hazard.Direction.Y, 0);
            var side = new Vector3(-way.y, way.x, 0);
            var beat = BeatOf(hazard);
            string name = beat == null ? "" : CrownWraithArt.WayOf(beat.Id);
            switch (name)
            {
                case "claw":
                    ClawSigns(hazard, at, turn, progress, next);
                    return;
                case "rod":
                case "fork":
                case "twig":
                case "":
                    if (attack == "lightning_fall") BoltSigns(hazard, at, progress, left, name, next, now);
                    else if (attack == "sunken_hands") CrownSign("hand22", () => CrownTellArt.Hand(22), at, 0, CrownIn, 0.6f);
                    return;
                case "bend":
                {
                    // One line down its middle from the first, and the spear's point behind the front.
                    float far = hazard.Size;
                    CrownStrand(1, at, at + way * far, CrownIn, next ? 0.85f : 0.4f);
                    float tip = progress * far - 0.35f;
                    if (next && tip > 1.6f) CrownSign("point", CrownTellArt.Point, at + way * tip, turn, CrownIn, 0.95f, 1, 1, 0.5f);
                    return;
                }
                case "drag":
                    CrownStrand(0, at, at + way * hazard.Size, CrownIn, 0.6f);
                    return;
                case "swap":
                {
                    // The two that will run, stood out ahead of their lines and leaning off together.
                    float out_ = 1.5f + 0.5f * progress;
                    bool lady = DancerAt(at), left_ = way.x < 0;
                    var ghost = CrownSign($"runner{lady}", () => CrownWraithArt.Dancer(lady, true, 0, true), at + way * out_, 0, CrownIn, next ? 0.85f : 0.4f, 1, 0.5f, CrownWraithArt.DancerPivot);
                    ghost.flipX = left_;
                    for (int k = 0; k < 3; k++)
                    {
                        float on = 4.2f + 4.6f * k;
                        if (on < hazard.Size - 1 && progress * hazard.Size > on + 1) CrownSign("darts", CrownTellArt.Darts, at + way * on, turn, CrownOver, next ? 0.85f : 0.45f);
                    }
                    return;
                }
                case "meet":
                    CrownTime(at, progress, next);
                    return;
                case "seat":
                {
                    // A dark line inside the one empty round: where to stand has an edge of its own.
                    int inner = Mathf.RoundToInt(hazard.Width * Ppu);
                    if (next) CrownSign($"hem{inner}", () => CrownTellArt.Hem(inner), at, 0, CrownOver, 0.9f);
                    return;
                }
                case "close":
                {
                    // Its points laid down outward round what shuts, as far apart as they stood; its stone over the middle.
                    int radius = Mathf.RoundToInt(hazard.Size * Ppu);
                    CrownSign($"laid{radius}", () => CrownTellArt.Laid(radius), at, 0, CrownUnder, 1);
                    CrownSign("jewel", CrownTellArt.Jewel, at + new Vector3(0, hazard.Size + 0.1f, 0), 0, CrownOver, 1);
                    return;
                }
                case "brand":
                {
                    int kind = Mathf.FloorToInt(now * 11 + hazard.Id) % 3;
                    if (progress > 0.2f) CrownSign($"split{kind}", () => CrownTellArt.Split(kind), at, 0, CrownIn, 0.35f + 0.6f * progress);
                    return;
                }
                case "hunt":
                case "hold":
                case "toe":
                {
                    if (name == "toe")
                    {
                        // A dancer's two feet on the water.
                        for (int k = 0; k < 2; k++) CrownSign("shoe", () => CrownTellArt.Shoe(false), at + new Vector3(k == 0 ? -0.35f : 0.35f, k == 0 ? -0.1f : 0.25f, 0), 80 + 20 * k, CrownIn, 0.85f);
                    }
                    else
                    {
                        int size = name == "hold" ? 74 : 56;
                        CrownSign($"hand{size}", () => CrownTellArt.Hand(size), at, 0, CrownIn, (next ? 0.55f : 0.4f) + 0.35f * progress);
                    }
                    if (!next) return;
                    // Bubbles let go between its fingers, more as it comes up.
                    for (int k = 0; k < 3; k++)
                    {
                        float u = Mathf.Repeat(now * 0.9f + k * 0.37f, 1), high = 0.5f + 1.2f * u;
                        if (progress < 0.15f + 0.2f * k) continue;
                        bool big = k == 1;
                        CrownSign($"bubble{big}", () => CrownTellArt.Bubble(big), at + new Vector3((k - 1) * 0.72f * (0.7f + 0.5f * u), high, 0), 0, CrownIn, 0.95f * Mathf.Clamp01(3 * (1 - u)));
                    }
                    return;
                }
            }
        }

        // The hand over a grasp: the shadow of its palm under the crown, a finger drawn out down the middle of each wedge
        // on a sinew from the crown, and the gaps between them edged dark.
        void ClawSigns(HazardState hazard, Vector3 at, float turn, float progress, bool next)
        {
            float half = hazard.Width / 2;
            if (_crownSigned.Add(hazard.Cause * 256 + hazard.Beat) && next) CrownSign("palm", CrownTellArt.Palm, at, 0, CrownUnder, 0.9f);
            if (!next) return;
            float tip = Mathf.Min(progress * hazard.Size * Ppu - 12, 122), root = tip - 50;
            var way = new Vector3(hazard.Direction.X, hazard.Direction.Y, 0);
            bool bent = (Mathf.RoundToInt(turn / 72 + 10) & 1) == 0;
            if (root > 12)
            {
                CrownStrand(0, at + way * 0.9f, at + way * (root / Ppu), CrownIn, 0.75f);
                CrownSign($"finger{bent}", () => CrownTellArt.Finger(bent), at + way * (root / Ppu), turn, CrownIn, 0.95f, 1, 2 / 58f, bent ? 9 / 24f : 15 / 24f);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                float edge = turn + s * half;
                // Just outside the edge: the dark is the gap's.
                float outer = (edge + s * 90) * Mathf.Deg2Rad;
                var along = new Vector3(Mathf.Cos(edge * Mathf.Deg2Rad), Mathf.Sin(edge * Mathf.Deg2Rad), 0);
                var off = new Vector3(Mathf.Cos(outer), Mathf.Sin(outer), 0) * (1.5f / Ppu);
                CrownSign("side", CrownTellArt.Side, at + along * 1.4f + off, edge, CrownOver, 0.95f, 1, 0, 0.5f);
                // The pair of marks by the way out that shuts next.
                CrownSign("tick", CrownTellArt.Tick, at + along * 4.6f + off, edge, CrownOver, 1);
            }
        }

        void BoltSigns(HazardState hazard, Vector3 at, float progress, float left, string name, bool next, float now)
        {
            if (name == "")
            {
                CrownTime(at, progress, next);
                return;
            }
            // Thin branches feeling their way down to the middle: no other of its attacks has them.
            if (progress > 0.25f)
            {
                int kind = Mathf.FloorToInt(now * 12 + hazard.Id) % 4;
                CrownSign($"branch{kind}", () => CrownTellArt.Branch(kind), at + new Vector3(0, 0.1f, 0), 0, CrownIn, 0.35f + 0.65f * progress, 1, 0.5f, 0);
            }
            // The same lozenge of light on the crown's stone and on the place, a moment before.
            if (left > 0.22f) return;
            float strong = Mathf.Clamp01((0.22f - left) / 0.1f);
            CrownSign("lozenge", CrownTellArt.Lozenge, at, 0, CrownOver, strong);
            if (Time.time - _crownDrawnAt < 0.5f && _crownSigned.Add(hazard.Cause * 256 + hazard.Beat))
                CrownSign("lozenge", CrownTellArt.Lozenge, _crownShown + new Vector3(0, _crownHigh + 0.5f, 0), 0, CrownOver, strong);
        }

        // The four marks round the middle of a circle that burn one after another.
        void CrownTime(Vector3 at, float progress, bool next)
        {
            int lit = Mathf.Clamp(Mathf.FloorToInt(progress * 4 + 0.35f), 0, 4);
            CrownSign($"centre{lit}", () => CrownTellArt.Centre(lit), at, 0, next ? CrownOver : CrownIn, next ? 1 : 0.6f);
        }

        // Whether the dancer nearest a place is the lady.
        bool DancerAt(Vector3 at)
        {
            bool lady = false;
            float nearest = 2;
            foreach (var look in _dancers.Values)
            {
                float apart = (look.Shown - at).magnitude;
                if (apart < nearest) (nearest, lady) = (apart, look.Lady);
            }
            return lady;
        }

        // ---- mirror ----

        // Where one of them will stand (nothing there hurts): its shape shivers in the water first, two flames come
        // together over it, and the round of the mark lies only faintly under that.
        void MirrorSign(HazardState hazard, Vector3 at, float progress)
        {
            float now = Settings.ReduceMotion ? 0 : Time.time;
            if (_marks.TryGetValue(hazard.Id, out var mark) && mark.Warn != null) mark.Warn.Renderer.color = new Color(1, 1, 1, 0.38f);
            int frame = Mathf.FloorToInt(now * 6 + hazard.Id) % 4;
            CrownSign($"shade{frame}", () => CrownTellArt.Shade(frame), at + new Vector3(0, 0.2f, 0), 0, CrownIn, Mathf.Clamp01(progress * 2.5f) * 0.9f, 1, 0.5f, 1);
            int lick = Mathf.FloorToInt(now * 9 + hazard.Id) % 4;
            float apart = 1.5f * (1 - progress);
            for (int s = -1; s <= 1; s += 2)
            {
                var flame = CrownSign($"lick{lick}", () => CrownTellArt.Lick(lick), at + new Vector3(0, 0.5f + s * (0.35f + apart), 0), 0, CrownOver, 1);
                flame.flipY = s > 0;
            }
        }

        // Each image upside down and short in the water under its cloak.
        void ImageSigns()
        {
            foreach (var known in _mirrorProps.Values)
            {
                if (known.Kind != PropKind.Clone || known.Sprite.sprite == null) continue;
                var under = CrownSign("ember", CrownTellArt.Ember, known.Sprite.transform.localPosition + new Vector3(0, 0.75f, 0), 0, ScarOrder - 2, 1);
                under.sprite = known.Sprite.sprite;
                under.flipX = known.Sprite.flipX;
                under.flipY = true;
                under.transform.localScale = new Vector3(1, 0.4f, 1);
                under.color = new Color(0.5f, 0.85f, 0.95f, 0.42f);
            }
        }

        // An image coming up: mist lifts off the ring it stands in, thin enough to see its shoulders through.
        void ImageRises(Vector3 at)
        {
            for (int k = 0; k < 2; k++)
            {
                int frame = k * 2;
                var color = new Color(1, 1, 1, 0.75f);
                var veil = Renderer(_root.transform, "Image mist", Sprites.Get($"wraith/tell/veil{frame}", () => CrownTellArt.Veil(frame), new Vector2(0.5f, 0.1f)), color);
                veil.transform.localPosition = at + new Vector3(k == 0 ? -0.25f : 0.3f, 0.2f * k, 0);
                veil.sortingOrder = FootOrder(at.y) + 1;
                _bits.Add(new Bit { Renderer = veil, Velocity = new Vector3(k == 0 ? -0.3f : 0.3f, 2.2f, 0), Color = color, Life = 0.5f + 0.12f * k, Drag = 1.5f });
            }
        }

        // The ring of a mark splits down its middle and slides apart, faint, into the water.
        void PartWater(Vector3 at)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var color = Color.white;
                var half = Renderer(_root.transform, "Parted ring", Sprites.Get("wraith/tell/half", () => CrownTellArt.HalfRipple(20), new Vector2(0, 0.5f)), color);
                half.flipX = s < 0;
                half.transform.localPosition = at + new Vector3(0.1f * s, 0, 0);
                half.sortingOrder = ScarOrder - 1;
                _bits.Add(new Bit { Renderer = half, Velocity = new Vector3(4f * s, 0, 0), Color = color, Life = 0.7f, Drag = 2.4f, LateFade = true });
            }
        }

        // ---- call_wisps ----

        // The waves of the wisps it called: each wisp's go off one after another from it outward, so only the first to go
        // of each line has its time at the middle, with a flame of its own; a thin tail ties that to the wisp.
        void WispSigns()
        {
            float now = Settings.ReduceMotion ? 0 : Time.time;
            _wispLines.Clear();
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                if (!IsWispWave(hazard)) continue;
                bool known = false;
                for (int i = 0; i < _wispLines.Count && !known; i++)
                {
                    var first = _wispLines[i].State;
                    if (!OnLine(first.Position, first.Direction, hazard)) continue;
                    known = true;
                    if (hazard.TicksLeft < first.TicksLeft) _wispLines[i] = view;
                }
                if (!known) _wispLines.Add(view);
            }
            foreach (var view in _wispLines)
            {
                var at = At3(view.State.Position);
                CrownTime(at, view.Progress, true);
                int lick = Mathf.FloorToInt(now * 9 + view.State.Id) % 4;
                CrownSign($"lick{lick}", () => CrownTellArt.Lick(lick), at + new Vector3(0, 0.06f, 0), 0, CrownOver, 1);
            }
            foreach (var view in _client.Others())
            {
                if (view.Kind == EntityKind.Boss) StonesBlue(view);
                if (view.Kind != EntityKind.Monster || view.IsDead || view.Monster.Id != "tide_wisp" || !_others.TryGetValue(view.Id, out var body)) continue;
                if (_wispsLit.TryGetValue(view.Id, out float since) == false)
                {
                    _wispsLit[view.Id] = since = Time.time;
                    SparksTo(body.Position);
                }
                // It hangs a little over the floor, up and down.
                float high = 0.12f + 0.08f * Mathf.Sin(now * 3 + view.Id);
                body.Shape.transform.localPosition += new Vector3(0, high, 0);
                body.Glow.transform.localPosition = body.Shape.transform.localPosition;
                var middle = body.Position + new Vector3(0, high, 0);
                foreach (var line in _wispLines)
                    if (OnLine(line.State.Position, line.State.Direction, view.Position)) CrownStrand(3, middle - new Vector3(0, 0.1f, 0), At3(line.State.Position), CrownOver, 0.8f);
                // Lit once the sparks have come to it.
                if (Time.time - since < SparkSeconds) continue;
                int wick = Mathf.FloorToInt(now * 8 + view.Id) % 4;
                CrownSign($"wick{wick}", () => CrownTellArt.Wick(wick), middle + new Vector3(0, 0.32f, 0), 0, CrownOver + 1, 1, 1, 0.5f, 0);
            }
        }

        static bool IsWispWave(HazardState hazard) => hazard.FromMonster && hazard.Harmful && hazard.Shape == HazardShape.Circle && hazard.MonsterShape == (int)MonsterAttackShape.Push;

        // Whether a mark is one of the same line as another's; or a wisp is at the near end of it.
        static bool OnLine(Vec2 at, Vec2 way, HazardState other) =>
            other.Direction.X * way.X + other.Direction.Y * way.Y > 0.999f && Mathf.Abs(Aside(at, way, other.Position)) < 0.15f && Vec2.Distance(at, other.Position) < 12;
        static bool OnLine(Vec2 at, Vec2 way, Vec2 wisp) =>
            (at.X - wisp.X) * way.X + (at.Y - wisp.Y) * way.Y > 0 && Mathf.Abs(Aside(at, way, wisp)) < 0.3f && Vec2.Distance(at, wisp) < 9;
        static float Aside(Vec2 at, Vec2 way, Vec2 other) => (other.X - at.X) * way.Y - (other.Y - at.Y) * way.X;

        // One wave gone off: a splash thrown up and at once an empty floor, the next one's mark clear.
        bool WispWaveLanded(HazardState hazard)
        {
            if (_bossInView?.Id != CrownWraithId || !IsWispWave(hazard)) return false;
            var at = At3(hazard.Position);
            MonsterBlowsShown++;
            AddFlash(at, 0.55f, new Color(0.45f, 0.85f, 0.95f), FlashKind.Impact);
            Chips(at, Vector3.up, FxRamp.Spirit, 4, 14, 80);
            Hear(Sound.Splash, at, 0.6f);
            return true;
        }

        const float SparkSeconds = 0.22f;
        float _callSince = -9;
        Vector3 _callAt;

        // The crown's stones turn blue one after another as it calls, and as the ring of the call clears light drops off
        // its edge.
        void StonesBlue(EntityView boss)
        {
            if (boss.Boss?.Id != CrownWraithId || boss.BossState != BossState.Telegraph || boss.BossAttack?.Id != "call_wisps" || !_others.TryGetValue(boss.Id, out var body)) return;
            float since = Time.time - body.BossSince, progress = Mathf.Clamp01(since / TelegraphOf(body, boss.BossAttack));
            bool began = Time.time - _callSince > 0.2f;
            _callSince = Time.time;
            _callAt = body.Position;
            if (began) _callDropped = false;
            if (!_callDropped && since > 0.2f)
            {
                _callDropped = true;
                for (int k = 0; k < 6; k++)
                {
                    float turn = (200 + 28 * k) * Mathf.Deg2Rad;
                    Ember(_callAt + new Vector3(Mathf.Cos(turn), Mathf.Sin(turn), 0) * CallReach(body), new Vector3(0, -1.2f, 0), 0.35f);
                }
            }
            if (Time.time - _crownDrawnAt > 0.5f) return;
            int count = Mathf.Clamp(1 + Mathf.FloorToInt(progress * 5), 1, 4), turned = _crownTurn;
            CrownSign($"stones{turned}/{count}", () => CrownWraithArt.BlueStones(turned, count), _crownShown + new Vector3(0, _crownHigh, 0), 0, CrownOver, 1, 1, 0.5f, CrownWraithArt.CrownPivot);
        }

        bool _callDropped;
        static float CallReach(Body boss) => boss.Diameter * 1.3f;

        // From the edge the ring had, to where one of them has come.
        void SparksTo(Vector3 to)
        {
            if (Time.time - _callSince > 0.6f) return;
            var way = to - _callAt;
            if (way.magnitude < 0.5f) return;
            var from = _callAt + way.normalized * Mathf.Min(3f, way.magnitude * 0.5f);
            var across = new Vector3(-way.normalized.y, way.normalized.x, 0);
            for (int k = -1; k <= 1; k++)
            {
                var start = from + across * (0.35f * k);
                Ember(start, (to - start) / SparkSeconds, SparkSeconds);
            }
        }

        void Ember(Vector3 at, Vector3 speed, float life)
        {
            if (!Feel.Bits) return;
            var bit = Renderer(_root.transform, "Call spark", Sprites.Centered("wraith/tell/ember", CrownTellArt.Ember), Color.white);
            bit.transform.localPosition = at;
            bit.sortingOrder = CrownOver;
            _bits.Add(new Bit { Renderer = bit, Velocity = speed, Color = Color.white, Life = life, Drag = 0, LateFade = true });
        }

        readonly List<HazardView> _wispLines = new List<HazardView>();
        // When each called wisp was first seen.
        readonly Dictionary<int, float> _wispsLit = new Dictionary<int, float>();
    }
}
