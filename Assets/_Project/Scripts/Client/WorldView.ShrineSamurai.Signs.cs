using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- What the shrine samurai's marks are told apart by (the external review, Docs/EffectReview/shrine_samurai.md): the grain
    // in each attack's warning (SamuraiFill, Art/WarnReadArt.Samurai.cs), and the small signs laid over the effects: where two
    // blades will meet, where a turn ends, how many draws are left. Only drawn: where and when a cut lands is World's. ----
    sealed partial class WorldView
    {
        const int SamuraiSignOrder = ReadsOrder + 1;

        enum SamuraiMarkKind { Split, Notches, Moon, Shut }

        sealed class SamuraiMark
        {
            public SamuraiMarkKind Kind;
            public Vector3 At;
            public float Degrees, Since, Life;
        }

        readonly List<SpriteRenderer> _samuraiSigns = new List<SpriteRenderer>();
        readonly List<SamuraiMark> _samuraiMarks = new List<SamuraiMark>();
        int _samuraiSignsUsed;
        // Where the drawing cut's fan opens from: her scabbard.
        Vec2 _samuraiFan;
        // The three draws: the marks of its dashes in their order, how many are over, and when one was last seen.
        readonly List<int> _samuraiCharges = new List<int>();
        int _samuraiDrawn;
        float _samuraiChargeAt = -10;
        // The way behind her as she draws, where the scabbard sticks out.
        float _samuraiBack = 180;
        // The line before this one, for where the two meet; the stance that waits for a blow.
        HazardState _samuraiLast;
        // The waning moon last begun, and how far the blossom round the court is dimmed.
        int _samuraiWanes;
        const float SamuraiDimmed = 0.6f;
        float _samuraiDim = 1;
        bool _samuraiWaits;

        // Where along a (in tiles from its beginning) the line of b crosses it, or null where they run side by side.
        static float? SamuraiMeets(HazardState a, HazardState b)
        {
            var (p, d, q, e) = (a.Position, a.Direction, b.Position, b.Direction);
            float cross = d.X * e.Y - d.Y * e.X;
            if (Mathf.Abs(cross) < 0.2f) return null;
            var to = q - p;
            float along = (to.X * e.Y - to.Y * e.X) / cross, other = (to.X * d.Y - to.Y * d.X) / cross;
            return along < -1 || along > a.Size + 1 || other < -1 || other > b.Size + 1 ? (float?)null : along;
        }

        // The lines of the same attack still to land, soonest first.
        IEnumerable<Read> SamuraiLines(int cause) => _reads.Values.Where(r => r.Seen && r.State.Cause == cause && r.State.Shape == HazardShape.Line).OrderBy(r => r.Lands).ThenBy(r => r.State.Id);

        WarnFill SamuraiFill(HazardState hazard, string attack, string beat)
        {
            WarnReadArt.Samurai = default;
            bool line = hazard.Shape == HazardShape.Line, round = hazard.Shape == HazardShape.Circle;
            if (beat.StartsWith("gust", System.StringComparison.Ordinal) && line) return WarnFill.SamuraiWind;
            switch (attack)
            {
                case "iai":
                {
                    if (!line)
                    {
                        _samuraiFan = hazard.Position;
                        return WarnFill.SamuraiFan;
                    }
                    var to = _samuraiFan - hazard.Position;
                    bool lies = Mathf.Abs(to.X * hazard.Direction.Y - to.Y * hazard.Direction.X) < 1;
                    WarnReadArt.Samurai.Across = lies ? Vec2.Dot(to, hazard.Direction) * Ppu : -999;
                    return WarnFill.SamuraiEdge;
                }
                case "issen": return beat.Length == 0 ? WarnFill.SamuraiPoint : WarnFill.SamuraiRail;
                case "juji":
                {
                    if (!line) return WarnFill.SamuraiTurn;
                    float lands = _reads.TryGetValue(hazard.Id, out var read) ? read.Lands : 0, best = float.MaxValue, across = hazard.Size / 2;
                    foreach (var other in SamuraiLines(hazard.Cause))
                    {
                        if (other.State.Id == hazard.Id || Mathf.Abs(other.Lands - lands) >= best || !(SamuraiMeets(hazard, other.State) is float along)) continue;
                        (best, across) = (Mathf.Abs(other.Lands - lands), along);
                    }
                    WarnReadArt.Samurai.Across = across * Ppu;
                    return WarnFill.SamuraiCross;
                }
                case "sanren":
                    if (round) return WarnFill.SamuraiTurn;
                    if (beat.Length > 0) return WarnFill.SamuraiEdge;
                    return WarnFill.SamuraiFirst + Mathf.Clamp(SamuraiChargeOf(hazard), 0, 2);
                case "getsuei": return line ? WarnFill.SamuraiMoonRoad : WarnFill.SamuraiMoon;
                case "kaiten": return round ? WarnFill.SamuraiWhirl : WarnFill.SamuraiWhirlRoad;
                case "noto":
                {
                    if (!line) return WarnFill.SamuraiShut;
                    // The inside of the three is where the rest of them lie.
                    var middle = Vec2.Zero;
                    int others = 0;
                    foreach (var other in SamuraiLines(hazard.Cause))
                    {
                        if (other.State.Id == hazard.Id || other.State.Beat != hazard.Beat) continue;
                        middle += other.State.Position + other.State.Direction * (other.State.Size / 2);
                        others++;
                    }
                    if (others > 0)
                    {
                        var to = middle * (1f / others) - hazard.Position;
                        WarnReadArt.Samurai.Inner = hazard.Direction.X * to.Y - hazard.Direction.Y * to.X > 0 ? 1 : -1;
                    }
                    return WarnFill.SamuraiLens;
                }
                case "sakura":
                {
                    if (line) return WarnFill.SamuraiStamen;
                    if (beat == "heart") return WarnFill.SamuraiFlower;
                    if (beat != "petal") return WarnFill.SamuraiPetal;
                    var middle = Vec2.Zero;
                    int petals = 0;
                    foreach (var other in _reads.Values)
                    {
                        if (other.State.Cause != hazard.Cause || other.State.Beat != hazard.Beat) continue;
                        middle += other.State.Position;
                        petals++;
                    }
                    if (petals > 0)
                    {
                        var to = middle * (1f / petals) - hazard.Position;
                        (WarnReadArt.Samurai.HeartX, WarnReadArt.Samurai.HeartY) = (to.X * Ppu, to.Y * Ppu);
                    }
                    return WarnFill.SamuraiPetal;
                }
                case "shunpo": return line ? WarnFill.SamuraiLoose : WarnFill.SamuraiTwo;
                case "zanzetsu":
                    WarnReadArt.Samurai.First = SamuraiLines(hazard.Cause).FirstOrDefault()?.State.Id == hazard.Id;
                    return WarnFill.SamuraiWane;
                case "ougi": return WarnFill.SamuraiWater;
                case "renka": return line ? WarnFill.SamuraiBrush : WarnFill.SamuraiBlot;
            }
            return WarnFill.Samurai;
        }

        // Which of the three draws a dash's mark is of.
        int SamuraiChargeOf(HazardState hazard)
        {
            if (Time.time - _samuraiChargeAt > 2.5f)
            {
                _samuraiCharges.Clear();
                _samuraiDrawn = 0;
            }
            _samuraiChargeAt = Time.time;
            int at = _samuraiCharges.IndexOf(hazard.Id);
            if (at >= 0) return at;
            _samuraiCharges.Add(hazard.Id);
            return _samuraiCharges.Count - 1;
        }

        // How many short pieces a straight line that hangs is made of, so that it can go from one end or from its middle.
        const int HungPieces = 18;

        // How strongly a piece of a line hanging there shows (u along it, the i-th of those left), and whether it still has its
        // whole breadth. near: about to open, which is of all of it at once.
        (float Shows, float Wide) HungShows(HungCut cut, int piece, float u, int i, float near, float now)
        {
            float age = now - cut.Since, end = Mathf.Abs(2 * u - 1);
            bool night = SceneNow is SamuraiNight, ink = SceneNow is SamuraiInk;
            // The brush is lifted from the middle of the stroke to both its ends, and there is only the way left.
            if (ink) return (Mathf.Max(near * 0.8f, end > (age - 0.12f) / 0.4f ? 1 : 0), 1);
            // The middle dies down first, then both ends come in.
            float glow = 1 - Mathf.Clamp01((age - 0.08f - 0.24f * end) / 0.22f);
            bool newest = i == _hung.Count - 1;
            float wiped = Mathf.Clamp01((age - 0.35f) / 0.5f);
            // The cross goes from where its two arms meet; the rest from their ends.
            bool left = cut.Attack == "juji" ? end > wiped : end < 1 - wiped;
            float thread = night ? 0.3f : i == 0 ? 0.24f : 0.15f, shows = glow + (1 - glow) * (left ? 0.5f : thread);
            // The draw before this one is only a tail of petals; of the waning moon's cuts only the last has any light.
            if (cut.Attack == "sanren" && !newest) shows = (piece & 1) == 0 ? 0.3f : 0;
            if (cut.Attack == "zanzetsu" && !newest) shows = 0.1f;
            float wide = glow;
            if (cut.Solid > 0)
            {
                // Beyond what she ran it only trails off.
                float past = Mathf.Abs(cut.Length * u - cut.Back) - cut.Solid;
                if (past > 0) (shows, wide) = (0.4f * shows * Mathf.Clamp01(1 - past / 3), 0);
            }
            return (Mathf.Max(shows, near), Mathf.Max(wide, near));
        }

        // 1 right over one's own feet, 0 from so far off them.
        float OverMyFeet(Vector3 at, float reach)
        {
            if (_self == null || _self.Root == null) return 0;
            float dx = at.x - _self.Position.x, dy = at.y - (_self.Position.y - _self.Feet + 0.12f);
            return 1 - Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / reach);
        }

        // Which of her attacks an effect of hers is of (BossContext.Count, Art/BossFx.ShrineSamurai.cs).
        static int SamuraiBladeOf(string attack) => System.Array.IndexOf(BossEffects.SamuraiBlades, attack ?? "") + 1;

        // The turn: one lit edge that has come round to where her first line leaves, its tail behind it, the blossom at the rim
        // laid over first and that nearer in a beat after.
        void SamuraiWhirls(Vector3 at, HazardState hazard)
        {
            float ends = 0, soonest = float.MaxValue;
            foreach (var read in _reads.Values)
                if (read.State.Shape == HazardShape.Line && read.State.Cause == hazard.Cause && read.Lands > Time.time - 0.05f && read.Lands < soonest) (ends, soonest) = (read.State.Direction.Angle * Mathf.Rad2Deg, read.Lands);
            CutArc(at, Quaternion.Euler(0, 0, ends - 75) * Vector3.right, hazard.Size * 0.92f, 150, 1, "kaiten");
            void Turned(float radius, int count, float speed)
            {
                for (int i = 0; i < count; i++)
                {
                    float a = ends - 330f * i / count;
                    var outward = Quaternion.Euler(0, 0, a) * Vector3.right;
                    Petals(at + outward * radius, new Vector3(-outward.y, outward.x, 0), 1, speed, 0.7f, 0.1f);
                }
            }
            Turned(hazard.Size * 0.85f, 12, 6);
            Later(0.12f, () => Turned(hazard.Size * 0.45f, 7, 3.5f));
        }

        // Blossom that bursts in a circle: thrown away from its neighbours in the great flower, gathered low elsewhere.
        void SamuraiBlooms(Vector3 at, HazardState hazard, string attack)
        {
            if (attack != "sakura")
            {
                Petals(at, Vector3.zero, attack == "sanren" ? 6 : 9, 3.4f, 1.2f, hazard.Size * 0.4f);
                return;
            }
            // Away from whatever circle still lies beside it.
            var away = Vector3.zero;
            foreach (var read in _reads.Values)
                if (read.State.Shape == HazardShape.Circle && read.State.Cause == hazard.Cause && read.State.Id != hazard.Id && (At3(read.State.Position) - at).magnitude < hazard.Size * 3) away += (at - At3(read.State.Position)).normalized;
            Petals(at, away, 5, 3, 0.8f, hazard.Size * 0.3f);
        }

        // One of the three draws has gone: its petal off the scabbard first, then the blossom of the cut along its way.
        void SamuraiDrawsOne(Body body, Vector3 way)
        {
            var from = body.DashFrom + body.Hip;
            _samuraiDrawn = Mathf.Min(3, _samuraiDrawn + 1);
            Petals(from + new Vector3(0, 0.5f, 0), way, 1, 5, 0.9f, 0.05f);
            for (int i = 1; i < 4; i++)
            {
                var at = from + way * (0.9f * i);
                Later(0.05f * i, () => Petals(at, way, 1, 3, 0.7f, 0.15f));
            }
        }

        // One of the lines of an attack has been cut: what is left where it met the one before it, and where she turns.
        void SamuraiCutAt(HazardState hazard, string attack)
        {
            if (hazard.Shape != HazardShape.Line) return;
            if (attack == "juji" && _samuraiLast.Shape == HazardShape.Line && _samuraiLast.Cause == hazard.Cause && _samuraiLast.Id != hazard.Id && SamuraiMeets(hazard, _samuraiLast) is float along)
                MarkSamurai(SamuraiMarkKind.Split, At3(hazard.Position + hazard.Direction * along), hazard.Direction.Angle * Mathf.Rad2Deg, 0.55f);
            if (attack == "zanzetsu") Later(0.1f, () =>
            {
                if (_readsBoss?.Root != null) MarkSamurai(SamuraiMarkKind.Moon, _readsBoss.Position + new Vector3(0, 0.5f, 0), hazard.Direction.Angle * Mathf.Rad2Deg, 0.5f);
            });
            if (attack == "zanzetsu" || attack == "sanren") SamuraiClears(2, 0.3f);
            _samuraiLast = hazard;
        }

        // The lines before the last one are over: their marks on the floor, their slivers and their dust go together.
        void SamuraiClears(int keep, float over)
        {
            for (int i = 0; i < _scars.Count - keep; i++) _scars[i].Life = Mathf.Min(_scars[i].Life, _scars[i].Age + over);
            while (_ashes.Count > keep) _ashes.RemoveAt(0);
            _bossFx.RemoveAll(f => f.Age > 0.3f && (f.Fx == BossFx.SamuraiOpen || f.Fx == BossFx.SurgeBurst));
        }

        // How brightly the blossom round her court is lit: laid low while a mark of hers lies there to be read against it.
        float SamuraiDims()
        {
            bool hers = _bossInView?.Id == SamuraiId;
            _samuraiDim = Mathf.MoveTowards(_samuraiDim, hers && _reads.Count > 0 ? SamuraiDimmed : 1, Time.deltaTime / 0.5f);
            return hers ? _samuraiDim : 1;
        }

        void MarkSamurai(SamuraiMarkKind kind, Vector3 at, float degrees, float life)
        {
            // Only the last of a kind: an older one is over.
            if (kind != SamuraiMarkKind.Split) _samuraiMarks.RemoveAll(m => m.Kind == kind);
            _samuraiMarks.Add(new SamuraiMark { Kind = kind, At = at, Degrees = degrees, Since = Time.time, Life = life });
        }

        void Sign(string name, System.Func<PixelImage> draw, Vector3 at, float degrees, float alpha, float scale = 1, int order = SamuraiSignOrder)
        {
            if (alpha <= 0.02f) return;
            if (_samuraiSignsUsed == _samuraiSigns.Count) _samuraiSigns.Add(Renderer(_root.transform, "Samurai sign", null, Color.white));
            var sign = _samuraiSigns[_samuraiSignsUsed++];
            sign.enabled = true;
            sign.sprite = Sprites.Centered("fx/samurai-sign/" + name, draw);
            sign.sortingOrder = order;
            sign.color = new Color(1, 1, 1, Mathf.Min(1, alpha));
            sign.transform.localPosition = at;
            sign.transform.localRotation = Quaternion.Euler(0, 0, degrees);
            sign.transform.localScale = Vector3.one * scale;
        }

        void DrawSamuraiSigns()
        {
            _samuraiSignsUsed = 0;
            if (_bossInView != null && _bossInView.Id == SamuraiId)
            {
                SamuraiReadSigns();
                (SceneNow as SamuraiInk)?.Buds();
                SamuraiBodySigns();
                SamuraiLeftSigns();
            }
            else _samuraiMarks.Clear();
            for (int i = _samuraiSignsUsed; i < _samuraiSigns.Count; i++) _samuraiSigns[i].enabled = false;
        }

        // The signs on marks still to land.
        void SamuraiReadSigns()
        {
            float now = Time.time;
            Read first = null, second = null, circle = null, arc = null;
            foreach (var read in _reads.Values)
            {
                if (!read.Seen || BlowOf(read.State).Boss != SamuraiId) continue;
                if (read.State.Shape == HazardShape.Circle && (circle == null || read.Lands < circle.Lands)) circle = read;
                if (read.State.Shape == HazardShape.Arc && (arc == null || read.Lands < arc.Lands)) arc = read;
                if (read.State.Shape != HazardShape.Line) continue;
                if (first == null || read.Lands < first.Lands) (first, second) = (read, first);
                else if (second == null || read.Lands < second.Lands) second = read;
            }
            string attack = first != null ? BlowOf(first.State).Attack : circle != null ? BlowOf(circle.State).Attack : "";
            float LeftOf(Read read) => Mathf.Clamp01((read.Lands - now) / Mathf.Max(0.05f, read.State.Duration / (float)World.TicksPerSecond));
            switch (attack)
            {
                case "sanren":
                    _samuraiBack = first == null ? _samuraiBack : first.State.Direction.Angle * Mathf.Rad2Deg + 180;
                    break;
                case "juji":
                    if (second != null && SamuraiMeets(first.State, second.State) is float at)
                        Sign("nicks", SamuraiSignArt.Nicks, At3(first.State.Position + first.State.Direction * at), first.State.Direction.Angle * Mathf.Rad2Deg - 45, 1);
                    break;
                case "shunpo":
                    // The two notches at the feet it is laid about, over every line; the same are left where she comes to.
                    if (circle != null) Sign("notches", SamuraiSignArt.Notches, At3(circle.State.Position), 0, 1);
                    break;
                case "zanzetsu":
                    // What was left on the floor before it goes as its first line shows.
                    if (first.State.Cause == _samuraiWanes) break;
                    _samuraiWanes = first.State.Cause;
                    SamuraiClears(0, 0.4f);
                    break;
                case "kaiten":
                {
                    if (circle == null) break;
                    var (state, left) = (circle.State, LeftOf(circle));
                    // It comes round to where the first line leaves the circle.
                    float ends = first == null ? 0 : first.State.Direction.Angle * Mathf.Rad2Deg, rim = state.Size - 0.16f;
                    var middle = At3(state.Position);
                    for (int i = 3; i >= 0; i--)
                    {
                        float a = ends - 420 * left - i * 9;
                        Sign("runner", SamuraiSignArt.Runner, middle + Quaternion.Euler(0, 0, a) * new Vector3(rim, 0, 0), a + 90, 1 - 0.26f * i);
                    }
                    if (first != null) Sign("tip", SamuraiSignArt.Tip, middle + Quaternion.Euler(0, 0, ends) * new Vector3(rim + 0.35f, 0, 0), ends, 1);
                    break;
                }
                case "noto":
                {
                    // From its beginning to the corner it turns at, over the last of its time.
                    float run = first == null ? 0 : 1 - LeftOf(first) / 0.5f;
                    if (first == null || run <= 0) break;
                    float to = second != null && SamuraiMeets(first.State, second.State) is float corner && corner > 2 ? corner : first.State.Size;
                    for (int i = 3; i >= 0; i--)
                    {
                        float along = to * run - i * 0.8f;
                        if (along > 0) Sign("runner", SamuraiSignArt.Runner, At3(first.State.Position + first.State.Direction * along), first.State.Direction.Angle * Mathf.Rad2Deg, 1 - 0.26f * i);
                    }
                    break;
                }
                case "getsuei":
                {
                    if (first == null || arc == null) break;
                    // The two corners where the road leaves the arc.
                    var (road, moon) = (first.State, arc.State);
                    var side = new Vec2(-road.Direction.Y, road.Direction.X) * (road.Width / 2);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        var from = road.Position + side * i - moon.Position;
                        float b = Vec2.Dot(from, road.Direction), c = Vec2.Dot(from, from) - moon.Size * moon.Size, root = b * b - c;
                        if (root <= 0) continue;
                        float along = -b + Mathf.Sqrt(root);
                        var point = from + road.Direction * along;
                        if (along < 0 || along > road.Size || Vec2.Dot(point.Normalized, moon.Direction) < Mathf.Cos(World.ArcSpan / 2 * Mathf.Deg2Rad)) continue;
                        Sign("corner", SamuraiSignArt.Corner, At3(moon.Position + point), 0, 1);
                    }
                    break;
                }
            }
        }

        // The signs about herself: the petals still to be cut away, and the counter's flower shut.
        void SamuraiBodySigns()
        {
            var body = _readsBoss;
            if (body?.Root == null || Time.time - _readsBossAt > 0.2f || body.BossAttack == null) return;
            var hip = body.Position + body.Hip;
            if (body.BossAttack.Id == "sanren" && Time.time - _samuraiChargeAt < 1.2f)
                for (int i = _samuraiDrawn; i < 3; i++)
                    Sign("petal", SamuraiSignArt.Petal, hip + Quaternion.Euler(0, 0, _samuraiBack + 38 * (1 - i)) * new Vector3(1.15f, 0, 0), _samuraiBack + 38 * (1 - i) - 90, 1, 1.25f);
            bool waits = body.BossAttack.Shape == AttackShape.Counter && body.BossState == BossState.Telegraph && !body.Countered;
            if (_samuraiWaits && !waits && body.BossAttack.Shape == AttackShape.Counter)
            {
                // The wait is over: its flower shuts, and what it was of goes down to the scabbard.
                var top = body.Position + new Vector3(0, body.Top + 0.55f, 0);
                MarkSamurai(SamuraiMarkKind.Shut, top, 0, 0.35f);
                SamuraiGathers(top, hip, 9);
            }
            // Blade going home over the first lines: the petals round her come in to the scabbard's mouth.
            else if (body.BossAttack.Shape == AttackShape.Counter && UnityEngine.Random.value < 16 * Time.deltaTime
                && _samuraiBlows.Any(b => b.Stroke == SamuraiStroke.Home && b.Lands > Time.time + SamuraiArt.ClickBefore && b.Lands < Time.time + 0.9f))
                SamuraiGathers(hip + (Vector3)(UnityEngine.Random.insideUnitCircle.normalized * 1.6f), hip, 1);
            _samuraiWaits = waits;
        }

        // Petals that come to a stop at a place, close in.
        void SamuraiGathers(Vector3 from, Vector3 to, int count)
        {
            for (int i = 0; i < count && Feel.Bits; i++)
            {
                var petal = Renderer(_root.transform, "Petal", PetalSprites[i % 3], Color.white);
                var at = from + (Vector3)(UnityEngine.Random.insideUnitCircle * 0.3f);
                petal.transform.localPosition = at;
                petal.sortingOrder = SamuraiSignOrder;
                float life = 0.26f + 0.12f * UnityEngine.Random.value;
                _bits.Add(new Bit { Renderer = petal, Velocity = (to - at) / life, Color = Color.white, Life = life, Spin = 300, LateFade = true });
            }
        }

        // What a cut leaves for a moment.
        void SamuraiLeftSigns()
        {
            // The two ends of what a dash really cut.
            foreach (var cut in _hung)
            {
                float age = Time.time - cut.Since;
                if (cut.Solid <= 0 || age > 0.7f || cut.Opens > 0) continue;
                float turn = cut.Way.Angle * Mathf.Rad2Deg, shown = Mathf.Clamp01((0.7f - age) / 0.25f);
                Sign("tip", SamuraiSignArt.Tip, At3(cut.Middle - cut.Way * cut.Solid), turn + 180, 0.8f * shown);
                Sign("tip", SamuraiSignArt.Tip, At3(cut.Middle + cut.Way * cut.Solid), turn, shown);
            }
            for (int i = _samuraiMarks.Count - 1; i >= 0; i--)
            {
                var mark = _samuraiMarks[i];
                float u = (Time.time - mark.Since) / mark.Life;
                if (u >= 1)
                {
                    _samuraiMarks.RemoveAt(i);
                    continue;
                }
                float shown = Mathf.Clamp01(2.4f * (1 - u)), away = 1 - (1 - u) * (1 - u);
                switch (mark.Kind)
                {
                    case SamuraiMarkKind.Split:
                        // Four quarters slip apart along the two cuts.
                        for (int q = 0; q < 4; q++)
                        {
                            int quarter = q;
                            float a = mark.Degrees + 45 + 90 * q;
                            Sign("quarter" + q, () => SamuraiSignArt.Quarter(quarter), mark.At + Quaternion.Euler(0, 0, a) * new Vector3(0.08f + 0.85f * away, 0, 0), mark.Degrees + 40 * away * ((q & 1) == 0 ? 1 : -1), shown);
                        }
                        if (u < 0.2f) Sign("nicks", SamuraiSignArt.Nicks, mark.At, mark.Degrees - 45, 1, 1.4f);
                        break;
                    case SamuraiMarkKind.Notches:
                        Sign("notches", SamuraiSignArt.Notches, mark.At, 0, shown);
                        break;
                    case SamuraiMarkKind.Moon:
                        Sign("moon", SamuraiSignArt.Moon, mark.At, mark.Degrees, shown, 1.5f, FxOverOrder + 512);
                        break;
                    case SamuraiMarkKind.Shut:
                        Sign("shut", SamuraiSignArt.Shut, mark.At, 0, shown);
                        break;
                }
            }
        }
    }
}
