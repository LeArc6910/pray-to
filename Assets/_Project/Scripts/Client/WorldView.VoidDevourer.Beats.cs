using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- What is the void devourer's alone on the floor (Docs/BossRework.md 4.6): the stars that come down on its marks,
    // the river its body leaves, its tail as long as the blow, its teeth from both sides, the isles it lets fall, stars
    // out of its holes, the holes themselves and the lights in its belly; and what its body does for each beat. The
    // shared layers of a beat are WorldView.Surge.cs's, the pictures VoidDevourerArt.Holes.cs. ----
    sealed partial class WorldView
    {
        // ---- Pictures that stand for a mark: everything of one is told by the seconds from when it lands (before it, less than 0) ----

        sealed class WhaleFx
        {
            public SpriteRenderer Renderer;
            // The mark it stands for, when that lands, and from when to when it is seen, counted from then.
            public int Mark;
            public float Lands, From, To, FadeIn, FadeOut;
            public System.Func<float, Sprite> Look;
            public System.Func<float, Vector3> Where;
            // Degrees, and its size; its own when null.
            public System.Func<float, float> Turn, Scale;
            // -1: sorted by its foot.
            public int Order = -1;
            public Color Tint = Color.white;
        }

        readonly List<WhaleFx> _whaleFx = new List<WhaleFx>();
        const int WhaleFxMost = 300;
        // On the floor under the marks, among those standing, and over everyone.
        const int WhaleFloorOrder = 29, WhaleOverOrder = 18450;
        // Farther from the player than this nothing is drawn (tiles).
        const float WhaleFxReach = 20;

        // How many of a picture have been drawn, by its name, for the playtests and the stage.
        readonly Dictionary<string, int> _whaleShown = new Dictionary<string, int>();
        public int WhaleShown(string name) => _whaleShown.TryGetValue(name, out int count) ? count : 0;
        public string WhaleWorksShown => string.Join(" ", _whaleShown.OrderBy(p => p.Key).Select(p => $"{p.Key}:{p.Value}"));

        void CountWhale(string name) => _whaleShown[name] = WhaleShown(name) + 1;

        WhaleFx WhalePut(string name, int mark, float lands, float from, float to, System.Func<float, Sprite> look, System.Func<float, Vector3> where, int order = -1)
        {
            if (_whaleFx.Count >= WhaleFxMost) return new WhaleFx();
            CountWhale(name);
            var renderer = Renderer(_root.transform, "Whale fx", null, Color.white);
            renderer.enabled = false;
            var fx = new WhaleFx { Renderer = renderer, Mark = mark, Lands = lands, From = from, To = to, Look = look, Where = where, Order = order, FadeOut = 0.15f };
            _whaleFx.Add(fx);
            return fx;
        }

        void UpdateWhaleFx()
        {
            for (int i = _whaleFx.Count - 1; i >= 0; i--)
            {
                var fx = _whaleFx[i];
                float s = Time.time - fx.Lands;
                if (s >= fx.To)
                {
                    Object.Destroy(fx.Renderer.gameObject);
                    _whaleFx.RemoveAt(i);
                    continue;
                }
                if (fx.Mark != 0 && s < -0.12f && !_whaleMarks.Contains(fx.Mark))
                {
                    // Called off (it was brought down): gone at once.
                    fx.Mark = 0;
                    fx.To = Mathf.Min(fx.To, s + 0.2f);
                    fx.FadeOut = 0.2f;
                }
                var sprite = s < fx.From ? null : fx.Look(s);
                fx.Renderer.enabled = sprite != null;
                if (sprite == null) continue;
                fx.Renderer.sprite = sprite;
                var at = fx.Where(s);
                var place = fx.Renderer.transform;
                place.localPosition = at;
                if (fx.Turn != null) place.localRotation = Quaternion.Euler(0, 0, fx.Turn(s));
                if (fx.Scale != null)
                {
                    float scale = fx.Scale(s);
                    place.localScale = new Vector3(scale, scale, 1);
                }
                fx.Renderer.sortingOrder = fx.Order >= 0 ? fx.Order : FootOrder(at.y);
                var tint = fx.Tint;
                if (fx.FadeIn > 0) tint.a *= Mathf.Clamp01((s - fx.From) / fx.FadeIn);
                if (fx.FadeOut > 0) tint.a *= Mathf.Clamp01((fx.To - s) / fx.FadeOut);
                fx.Renderer.color = tint;
            }
        }

        static readonly int[] StarReaches = { 3, 5, 8, 13, 20, 28 };

        // A star about so many pixels from heart to tip.
        static Sprite WhaleStarOf(float reach, bool hollow = false)
        {
            int best = StarReaches[0];
            foreach (int one in StarReaches) if (one <= reach + 1) best = one;
            return Sprites.Centered($"whale/star/{best}/{hollow}", () => VoidDevourerArt.Star(best, hollow));
        }

        static Vector3 WayOf(float degrees) => new Vector3(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad), 0);

        // ---- The marks as they are laid ----

        readonly HashSet<int> _whaleMarks = new HashSet<int>(), _whaleTold = new HashSet<int>();

        void WatchWhaleMarks()
        {
            _whaleMarks.Clear();
            if (_bossInView?.Id != WhaleId)
            {
                _whaleTold.Clear();
                _whaleStrokes.Clear();
                return;
            }
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                var beat = BeatOf(hazard);
                var blow = BlowOf(hazard);
                if (blow.Boss != WhaleId || beat == null && blow.Attack != "isle_crash") continue;
                _whaleMarks.Add(hazard.Id);
                if (!_whaleTold.Add(hazard.Id)) continue;
                if (beat == null)
                {
                    // Its own leap has no beat: only the stones that close on its edge.
                    float left = hazard.TicksLeft / (float)World.TicksPerSecond;
                    if (left > 0.1f) LeapCloses(hazard, new Vector3(hazard.Position.X, hazard.Position.Y, 0), Time.time + left, left);
                    continue;
                }
                float lands = Time.time + beat.Tell * (1 - view.Progress);
                AddWhaleStroke(hazard, beat, lands);
                WhaleWarned(hazard, beat, lands);
            }
            if (_whaleTold.Count > 400) _whaleTold.RemoveWhere(id => !_whaleMarks.Contains(id));
        }

        // Without the number that tells it from another of its kind (core2 is a core).
        static string BeatKind(BossBeat beat) => beat.Id.TrimEnd('1', '2', '3', '4');

        void WhaleWarned(HazardState hazard, BossBeat beat, float lands)
        {
            var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
            float near = Vector3.Distance(at, _self.Position) - (hazard.Shape == HazardShape.Circle ? hazard.Size : hazard.Shape == HazardShape.Line ? hazard.Size : hazard.Size * 0.5f);
            if (near > WhaleFxReach) return;
            float degrees = hazard.Direction.Angle * Mathf.Rad2Deg, tell = lands - Time.time;
            var way = WayOf(degrees);
            if (GalaxyWarned(hazard, beat, at, degrees, lands, tell)) return;
            switch (BeatKind(beat))
            {
                case "point":
                case "heart":
                case "core":
                case "shed":
                case "raina":
                case "rainb":
                    if (BlowOf(hazard).Attack == "star_scatter") OrderTail(hazard, at, lands, tell);
                    StarFalls(hazard, at, lands, tell);
                    break;
                case "spout":
                    Spouts(hazard, at, lands, tell);
                    DropsPart(hazard, at, lands);
                    break;
                case "star": SkyStarLights(hazard, at, lands, tell); break;
                case "thread": SkyLineDrawn(hazard, at, degrees, lands, tell); break;
                case "dark": SkyLineOut(hazard, at, way, degrees, lands, tell); break;
                case "jaw": JawShuts(hazard, beat, at, way, lands, tell); break;
                case "gulp":
                    Gulps(hazard, at, way, degrees, lands, tell);
                    LeaveGullet(hazard, at, way, degrees, lands, tell);
                    break;
                case "eat":
                    MouthShuts(hazard, at, lands, tell);
                    LightRunsIn(hazard, at, lands, tell);
                    break;
                case "sink": IsleSinks(hazard, at, lands, tell); break;
                case "fin":
                    FinDraws(hazard, at, way, degrees, lands, tell);
                    LaneStar(hazard, at, way, lands, tell);
                    break;
                case "cross":
                    CallsFrom(hazard, LaneMouth(hazard, at, way), lands, tell, 0.7f);
                    Harbingers(hazard, at, way, degrees, lands, tell);
                    GapEntries(hazard, at, way, degrees, lands, tell);
                    LaneStar(hazard, at, way, lands, tell);
                    break;
                case "wake":
                    River(hazard, at, way, degrees, lands, tell, 0.35f, true);
                    GapCloses(hazard, at, way, degrees, lands, tell);
                    break;
                case "stream":
                    River(hazard, at, way, degrees, lands, tell, 0.1f, false);
                    JawReach(hazard, at, lands, tell);
                    StreamDraws(hazard, at, way, degrees, lands, tell);
                    break;
                case "snap":
                    JawsMeet(hazard, at, degrees, lands, tell);
                    SnapSigns(hazard, at, degrees, lands, tell);
                    break;
                case "fall":
                    IsleFalls(hazard, at, lands, tell);
                    if (BlowOf(hazard).Attack == "swallow") ThroatTurns(hazard, at, lands, tell);
                    else
                    {
                        _isleFalls.RemoveAll(f => f.Lands < Time.time - 8);
                        _isleFalls.Add((hazard.Cause, at, lands));
                    }
                    break;
                case "sweep": TailComesOver(hazard, at, degrees, lands, tell); break;
                case "slam":
                    TailFallsAcross(hazard, at, degrees, lands, tell);
                    SlamCloses(hazard, at, way, degrees, lands, tell);
                    SlamSplash(hazard, at, way, degrees, lands);
                    break;
                case "pillar": StarsRise(hazard, at, lands, tell); break;
                case "burp":
                case "wash":
                    StarsRoll(hazard, at, lands, tell);
                    if (BlowOf(hazard).Attack == "isle_crash") FootingLies(hazard, at, lands);
                    break;
            }
        }

        // A star grows on the spot, then another comes down on it aslant out of the dark and bursts.
        void StarFalls(HazardState hazard, Vector3 at, float lands, float tell)
        {
            // One it spat up comes over from its side.
            var from = WhaleAt(at) - at;
            float full = hazard.Size * Ppu * 0.85f, slant = 90 - Mathf.Clamp(from.x * 7, -38, 38) + 8 * ((hazard.Id * 37 % 11) / 10f - 0.5f);
            var up = WayOf(slant);
            const float falls = 0.42f, high = 11;
            WhalePut("spot", hazard.Id, lands, -tell, 0, s => WhaleStarOf(Mathf.Lerp(3, full * 0.55f, 1 + s / tell) * (Mathf.FloorToInt(Time.time * 9) % 2 == 0 ? 1 : 0.7f), true), _ => at, WhaleFloorOrder);
            var tail = WhalePut("comet", hazard.Id, lands, -falls, 0, s => Sprites.Get($"whale/comet/{Mathf.FloorToInt(-s * 14) % 2}", () => VoidDevourerArt.Comet(Mathf.FloorToInt(-s * 14) % 2), new Vector2(0, 0.5f)), s => at + up * (high * -s / falls), WhaleOverOrder);
            tail.Turn = _ => slant;
            tail.FadeIn = 0.1f;
            tail.FadeOut = 0;
            var head = WhalePut("star", hazard.Id, lands, -falls, 0, _ => WhaleStarOf(hazard.Size > 2 ? 13 : 8), s => at + up * (high * -s / falls), WhaleOverOrder + 1);
            head.FadeOut = 0;
            // Broken on the ground: whole, then hollow and wide.
            // Small ones only as a short spark: many of them at once hid the marks still to come.
            bool small = Small(hazard);
            WhalePut("flare", hazard.Id, lands, 0, small ? 0.16f : 0.34f, s => WhaleStarOf(small ? s < 0.07f ? 13 : 8 : s < 0.1f ? full : full * 1.25f, s > 0.1f), _ => at, WhaleOverOrder);
        }

        // One of its many small falling stars (star_scatter's rain), not one of its big ones.
        static bool Small(HazardState hazard) => hazard.Shape == HazardShape.Circle && hazard.Size < 2.9f;

        // On the floor of a star's mark, the tail it will come down with, as long as it has still to come: many of them
        // laid at once are read as the order they land in.
        void OrderTail(HazardState hazard, Vector3 at, float lands, float tell)
        {
            var from = WhaleAt(at) - at;
            float slant = 90 - Mathf.Clamp(from.x * 7, -38, 38) + 8 * ((hazard.Id * 37 % 11) / 10f - 0.5f);
            var tail = WhalePut("order", hazard.Id, lands, -tell, -0.3f, _ => CometSprite(0), _ => at, WhaleOverOrder - 3);
            tail.Turn = _ => slant;
            tail.Scale = s => 0.3f + 1.2f * Mathf.Clamp01((-s - 0.3f) / 1.2f);
            tail.Tint = new Color(1, 1, 1, 0.8f);
            tail.FadeIn = 0.1f;
        }

        // A line between two stars: thin while it is told, one light running along it, and whole only as its moment comes.
        void Constellation(HazardState hazard, Vector3 at, float degrees, float lands, float tell)
        {
            int length = Mathf.RoundToInt(hazard.Size * Ppu);
            var way = WayOf(degrees);
            var thin = WhalePut("link", hazard.Id, lands, -tell, -0.1f, _ => EdgeLineSprite(length), _ => at, WhaleFloorOrder + 1);
            thin.Turn = _ => degrees;
            thin.Tint = new Color(0.7f, 0.88f, 1, 0.55f);
            thin.FadeIn = 0.15f;
            var light = WhalePut("runner", hazard.Id, lands, -tell * 0.75f, -0.08f, _ => WhaleStarOf(13), s => at + way * (hazard.Size * Mathf.Clamp01((s + tell * 0.75f) / (tell * 0.75f - 0.1f))), WhaleGuideOrder);
            light.FadeIn = 0.06f;
            light.FadeOut = 0.05f;
            var thread = WhalePut("thread", hazard.Id, lands, -0.12f, 0.25f, s => Sprites.Get($"whale/thread/{length}/{Mathf.FloorToInt(Time.time * 12) % 4}", () => VoidDevourerArt.StarThread(length, Mathf.FloorToInt(Time.time * 12) % 4), new Vector2(0, 0.5f)), _ => at, WhaleFloorOrder + 1);
            thread.Turn = _ => degrees;
            thread.FadeIn = 0.06f;
            for (int i = 0; i * 3 + 1.2f < hazard.Size; i++)
            {
                var spot = at + way * (i * 3 + 0.8f);
                float late = i * 0.018f;
                WhalePut("bead", hazard.Id, lands, late, 0.24f + late, s => WhaleStarOf(s < late + 0.1f ? 13 : 8, s > late + 0.1f), _ => spot, WhaleOverOrder);
            }
        }

        // Stars run on ahead along the lane it will come down.
        void Harbingers(HazardState hazard, Vector3 at, Vector3 way, float degrees, float lands, float tell)
        {
            var aside = new Vector3(-way.y, way.x, 0);
            for (int i = 0; i < 7; i++)
            {
                float off = hazard.Width * 0.42f * ((i * 0.618034f % 1) * 2 - 1), from = -tell + i * 0.09f, last = 0.62f;
                var run = WhalePut("runner", hazard.Id, lands, from, Mathf.Min(0, from + last), s => Sprites.Get($"whale/comet/{Mathf.FloorToInt(Time.time * 14) % 2}", () => VoidDevourerArt.Comet(Mathf.FloorToInt(Time.time * 14) % 2), new Vector2(0, 0.5f)), s => at + aside * off + way * (hazard.Size * (s - from) / last), WhaleFloorOrder + 1);
                run.Turn = _ => degrees + 180;
                run.FadeIn = 0.06f;
            }
        }

        // Stars running along a strip: in a bed of their own where it has gone by, or over the bare floor into its mouth.
        void River(HazardState hazard, Vector3 at, Vector3 way, float degrees, float lands, float tell, float stays, bool bed)
        {
            int wide = Mathf.RoundToInt(hazard.Width * Ppu);
            const float piece = VoidDevourerArt.RiverLength / (float)Ppu;
            for (float d = piece / 2; d < hazard.Size + piece / 2 - 0.1f; d += piece)
            {
                var spot = at + way * d;
                if (Vector3.Distance(spot, _self.Position) > WhaleFxReach) continue;
                // What is drawn in comes from farthest off first.
                float late = bed ? 0.25f * tell * d / hazard.Size : 0.5f * tell * (1 - d / hazard.Size);
                var flow = WhalePut(bed ? "river" : "stream", hazard.Id, lands, -tell + late, stays, s =>
                {
                    int frame = Mathf.FloorToInt((bed ? 1 : 1.7f) * Time.time * 9) % VoidDevourerArt.RiverFrames;
                    return Sprites.Centered($"whale/river/{wide}/{frame}/{bed}", () => VoidDevourerArt.StarRiver(wide, frame, bed));
                }, _ => spot, WhaleFloorOrder - 1);
                flow.Turn = _ => bed ? degrees : degrees + 180;
                flow.FadeIn = 0.2f;
                flow.FadeOut = bed ? 0.4f : 0.2f;
                if (bed) WhalePut("bead", hazard.Id, lands, 0, 0.32f, s => WhaleStarOf(s < 0.1f ? 13 : 8, s > 0.18f), _ => spot + new Vector3(-way.y, way.x, 0) * (hazard.Width * 0.3f * Mathf.Sin(d * 2.4f)), WhaleOverOrder);
            }
        }

        static Sprite FangSprite => Sprites.Centered("whale/fang", VoidDevourerArt.Fang);

        // Teeth in an arc or all round, pointing in to the middle or out of it: their tips stand off where they will meet
        // while the mark fills, and close on it as it lands.
        void Teeth(int mark, Vector3 at, float degrees, float spread, float tip, float off, bool inward, float gap, float lands, float tell, float alpha = 1)
        {
            const float half = VoidDevourerArt.FangLength / (float)Ppu / 2;
            int count = Mathf.Clamp(Mathf.RoundToInt((tip + (inward ? half * 2 : 0)) * spread * Mathf.Deg2Rad / gap), 3, 28);
            for (int i = 0; i < count; i++)
            {
                float turn = degrees - spread / 2 + spread * (i + 0.5f) / count;
                var way = WayOf(turn);
                float side = inward ? 1 : -1, shake = i * 1.7f;
                var fang = WhalePut("fang", mark, lands, -tell, 0.42f, _ => FangSprite, s =>
                {
                    float open = s < -0.12f ? Mathf.Lerp(0.72f, 1, Mathf.Clamp01(-s / tell)) : Mathf.Clamp01(-s / 0.12f) * 0.72f;
                    float bitten = s > 0 ? 0.35f * Mathf.Sin(Mathf.Min(1, s / 0.12f) * Mathf.PI) : 0;
                    float trembles = s < 0 && s > -0.35f ? 0.06f * Mathf.Sin(Time.time * 60 + shake) : 0;
                    return at + way * (tip + side * (half + off * open - bitten + trembles));
                }, 18000);
                fang.Turn = _ => inward ? turn + 180 : turn;
                fang.FadeIn = 0.3f;
                fang.FadeOut = 0.2f;
                fang.Tint = new Color(1, 1, 1, alpha);
            }
        }

        // The jaws over what it bites: the far row and the near one meet in the middle of it.
        void JawsMeet(HazardState hazard, Vector3 at, float degrees, float lands, float tell)
        {
            float meet = hazard.Size * 0.6f;
            Teeth(hazard.Id, at, degrees, hazard.Width, meet, hazard.Size - meet, true, 1.35f, lands, tell);
            Teeth(hazard.Id, at, degrees, hazard.Width * 0.85f, meet, meet * 0.55f, false, 1.5f, lands, tell);
        }

        // A piece of an isle comes down on its shadow, stands in the ground and breaks up.
        void IsleFalls(HazardState hazard, Vector3 at, float lands, float tell)
        {
            int wide = Mathf.RoundToInt(hazard.Size * Ppu * 0.92f) * 2, kind = Mathf.Abs(hazard.Id) % 3, flat = Mathf.RoundToInt(hazard.Size * Ppu) * 2;
            const float falls = 0.6f, high = 15;
            var shade = WhalePut("shade", hazard.Id, lands, -tell, 0, _ => Shapes.Circle, _ => at, WhaleFloorOrder);
            shade.Tint = new Color(0.02f, 0.01f, 0.06f, 0.5f);
            shade.Scale = s => hazard.Size * 2 * Mathf.Lerp(0.9f, 0.3f, -s / tell);
            shade.FadeIn = 0.2f;
            shade.FadeOut = 0;
            var isle = WhalePut("isle", hazard.Id, lands, -falls, 0.05f, _ => Sprites.Get($"whale/chunk/{wide}/{kind}", () => VoidDevourerArt.IsleChunk(wide, kind), new Vector2(0.5f, 0.4f)), s =>
            {
                float gone = Mathf.Clamp01(1 + s / falls);
                return at + new Vector3(0, high * (1 - gone * gone), 0);
            }, WhaleOverOrder + 2);
            isle.FadeOut = 0;
            var rubble = WhalePut("rubble", hazard.Id, lands, 0, 1.3f, s =>
            {
                int step = s < 0.18f ? 0 : s < 0.6f ? 1 : s < 1 ? 2 : 3;
                return Sprites.Centered($"whale/rubble/{flat}/{step}", () => VoidDevourerArt.Rubble(flat, step));
            }, _ => at, WhaleFloorOrder);
            rubble.FadeOut = 0.3f;
        }

        // Out of a hole: a glimmer in it, then all the stars it ate go up.
        void StarsRise(HazardState hazard, Vector3 at, float lands, float tell)
        {
            for (int i = 0; i < 5; i++)
            {
                float from = -tell + i * tell * 0.16f, aside = ((i * 0.618034f % 1) - 0.5f) * hazard.Size;
                var spark = WhalePut("spark", hazard.Id, lands, from, Mathf.Min(0, from + 0.6f), s => WhaleStarOf(i % 2 == 0 ? 8 : 5), s => at + new Vector3(aside, (s - from) * 3.5f - 0.5f, 0), WhaleOverOrder);
                spark.FadeIn = 0.1f;
            }
            var pillar = WhalePut("pillar", hazard.Id, lands, -0.1f, 0.55f, s =>
            {
                int step = s < -0.04f ? 0 : s < 0.03f ? 1 : s < 0.32f ? 2 + Mathf.FloorToInt(s * 16) % 2 : s < 0.44f ? 4 : 5;
                return Sprites.Standing($"whale/pillar/{step}", () => VoidDevourerArt.StarPillar(step));
            }, _ => at + new Vector3(0, -hazard.Size * 0.55f, 0));
            pillar.FadeOut = 0.1f;
        }

        // Stars that stand along the inner edge of a ring, then bound over it to the outer one.
        void StarsRoll(HazardState hazard, Vector3 at, float lands, float tell)
        {
            int count = Mathf.Clamp(Mathf.RoundToInt(6.2832f * hazard.Size / 2.1f), 8, 26);
            for (int i = 0; i < count; i++)
            {
                var way = WayOf((i + 0.5f * (hazard.Id & 1)) * 360f / count);
                const float runs = 0.34f;
                int tick = i;
                var star = WhalePut("roll", hazard.Id, lands, -tell * 0.7f, runs, s => s < -0.06f ? WhaleStarOf((Mathf.FloorToInt(Time.time * 8) + tick & 1) == 0 ? 3 : 5) : WhaleStarOf(s < runs * 0.7f ? 13 : 8, s > runs * 0.7f), s =>
                {
                    float run = Mathf.Clamp01((s + 0.06f) / runs);
                    return at + way * Mathf.Lerp(hazard.Width, hazard.Size, run) + new Vector3(0, 0.9f * Mathf.Sin(run * Mathf.PI), 0);
                }, WhaleOverOrder);
                star.FadeIn = 0.2f;
                star.FadeOut = 0.1f;
            }
        }

        // ---- What its body does for them ----

        sealed class WhaleStroke
        {
            public int Cause, Beat;
            public float Lands, Seconds;
            public WhaleMotion Wind, Blow;
        }

        readonly List<WhaleStroke> _whaleStrokes = new List<WhaleStroke>();

        void AddWhaleStroke(HazardState hazard, BossBeat beat, float lands)
        {
            // It rings in the first star of its sky and swims on.
            if (beat.Id == "star" && _whaleStrokes.Any(s => s.Cause == hazard.Cause && s.Beat == hazard.Beat)) return;
            if (!VoidDevourerArt.StrokeOf(BlowOf(hazard).Attack, beat.Id, out var wind, out var blow, out float most)) return;
            if (_whaleStrokes.Any(s => s.Cause == hazard.Cause && s.Beat == hazard.Beat && Mathf.Abs(s.Lands - lands) < 0.12f)) return;
            // The first of an attack is wound up for as long as it is told.
            bool first = !_whaleStrokes.Any(s => s.Lands > Time.time - 0.5f);
            _whaleStrokes.Add(new WhaleStroke { Cause = hazard.Cause, Beat = hazard.Beat, Lands = lands, Wind = wind, Blow = blow, Seconds = first ? Mathf.Max(most, beat.Tell) : most });
            _whaleStrokes.Sort((a, b) => a.Lands.CompareTo(b.Lands));
        }

        // How it stands for the beat it is at; false when none is near.
        bool WhaleStrokePose(out WhaleMotion motion, out float at)
        {
            float now = Time.time;
            _whaleStrokes.RemoveAll(s => now - s.Lands > 2.5f);
            WhaleStroke last = null, next = null;
            foreach (var stroke in _whaleStrokes)
            {
                if (stroke.Lands <= now) last = stroke;
                else if (next == null && stroke.Seconds > 0 && now >= stroke.Lands - stroke.Seconds) next = stroke;
            }
            // A blow is seen before the next is drawn back for.
            float seen = last == null ? 99 : now - last.Lands;
            if (next != null && seen > Mathf.Min(0.24f, 0.5f * (next.Lands - (last?.Lands ?? 0))))
            {
                (motion, at) = (next.Wind, Mathf.Clamp01(1 - (next.Lands - now) / next.Seconds));
                return true;
            }
            (motion, at) = (last?.Blow ?? WhaleMotion.Idle, seen);
            return last != null && seen < VoidDevourerArt.BlowSeconds(last.Blow);
        }

        // ---- The holes ----

        sealed class WhaleHole
        {
            public Vec2 At;
            public float Since, GoneAt = -1;
            public SpriteRenderer Renderer, Footing;
            // BossFloor's word for what lies in it, since when: nothing, a star, or one going down.
            public byte Ground = BossFloor.Swallowed;
            public float GroundSince;
        }

        readonly List<WhaleHole> _whaleHoles = new List<WhaleHole>();
        readonly HashSet<(int X, int Y)> _holeTiles = new HashSet<(int, int)>();
        BossFloor _holesOf;
        int _holesVersion;
        // For the playtests: tiles the host says are gone, and holes drawn there.
        public int HolesTold => _holeTiles.Count;
        public int HolesShown => _whaleHoles.Count(h => h.GoneAt < 0 && h.Renderer.enabled);

        void DrawHoles()
        {
            BossFloor floor = null;
            if (_bossInView?.Id == WhaleId) foreach (var one in _client.BossFloors) floor = one;
            if (floor != _holesOf || floor != null && floor.Version != _holesVersion)
            {
                (_holesOf, _holesVersion) = (floor, floor?.Version ?? 0);
                ReadHoles(floor);
            }
            for (int i = _whaleHoles.Count - 1; i >= 0; i--)
            {
                var hole = _whaleHoles[i];
                float open = Time.time - hole.Since, shut = hole.GoneAt < 0 ? 0 : Time.time - hole.GoneAt;
                if (shut > 0.24f)
                {
                    Object.Destroy(hole.Renderer.gameObject);
                    if (hole.Footing != null) Object.Destroy(hole.Footing.gameObject);
                    _whaleHoles.RemoveAt(i);
                    continue;
                }
                int step = hole.GoneAt >= 0 ? shut < 0.12f ? 1 : 0 : open < 0.05f ? 0 : open < 0.1f ? 1 : open < 0.2f ? 2 : 3;
                int frame = Mathf.FloorToInt(Time.time * 7) % VoidDevourerArt.HoleFrames;
                hole.Renderer.sprite = Sprites.Centered($"whale/hole/{step}/{frame}", () => VoidDevourerArt.Hole(step, frame));
                DrawFooting(hole);
            }
        }

        // The tiles gone, gathered into the round holes they were bitten in.
        void ReadHoles(BossFloor floor)
        {
            _holeTiles.Clear();
            if (floor != null)
                for (int y = floor.Bottom; y < floor.Bottom + floor.Height; y++)
                    for (int x = floor.Left; x < floor.Left + floor.Width; x++)
                        if (floor.At(x, y) is BossFloor.Swallowed or BossFloor.Starry or BossFloor.Sinking) _holeTiles.Add((x, y));
            var left = new HashSet<(int X, int Y)>(_holeTiles);
            var found = new List<(Vec2 At, byte Ground)>();
            while (left.Count > 0)
            {
                var one = new List<(int X, int Y)> { left.First() };
                left.Remove(one[0]);
                byte ground = floor.At(one[0].X, one[0].Y);
                for (int i = 0; i < one.Count; i++)
                    foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                        if (floor.At(one[i].X + dx, one[i].Y + dy) == ground && left.Remove((one[i].X + dx, one[i].Y + dy))) one.Add((one[i].X + dx, one[i].Y + dy));
                found.Add((HoleMiddle(one), ground));
            }
            foreach (var hole in _whaleHoles)
            {
                if (hole.GoneAt >= 0) continue;
                int near = found.FindIndex(f => Vec2.Distance(f.At, hole.At) < 0.6f);
                if (near < 0)
                {
                    hole.GoneAt = Time.time;
                    continue;
                }
                if (hole.Ground != found[near].Ground) (hole.Ground, hole.GroundSince) = (found[near].Ground, Time.time);
                found.RemoveAt(near);
            }
            foreach (var (at, ground) in found)
            {
                var renderer = Renderer(_root.transform, "Hole", null, Color.white);
                // Over the burns the blows leave, or its own bite would hide it.
                renderer.sortingOrder = ScarOrder + 1;
                renderer.transform.localPosition = new Vector3(at.X, at.Y, 0);
                _whaleHoles.Add(new WhaleHole { At = at, Since = Time.time, Renderer = renderer, Ground = ground, GroundSince = Time.time });
                CountWhale("hole");
            }
        }

        // Where the round is that takes in just these tiles (World.PaintHoles): the middle of all the places it could be.
        static Vec2 HoleMiddle(List<(int X, int Y)> tiles)
        {
            float x = tiles.Average(t => t.X + 0.5f), y = tiles.Average(t => t.Y + 0.5f), sumX = 0, sumY = 0;
            var gone = new HashSet<(int, int)>(tiles);
            int left = TileMap.Cell(x) - 3, bottom = TileMap.Cell(y) - 3, fits = 0;
            for (int j = -6; j <= 6; j++)
                for (int i = -6; i <= 6; i++)
                {
                    var at = new Vec2(x + i * 0.1f, y + j * 0.1f);
                    bool same = true;
                    for (int ty = bottom; ty < bottom + 7 && same; ty++)
                        for (int tx = left; tx < left + 7 && same; tx++) same = Vec2.Distance(at, TileMap.Center(tx, ty)) <= World.HoleRadius == gone.Contains((tx, ty));
                    if (!same) continue;
                    fits++;
                    sumX += at.X;
                    sumY += at.Y;
                }
            return fits == 0 ? new Vec2(x, y) : new Vec2(sumX / fits, sumY / fits);
        }

        // ---- The lights in its belly ----

        sealed class WhaleLight
        {
            public SpriteRenderer Renderer;
            public int Seen;
            public float Health = 1, Since, StruckAt = -10;
        }

        readonly Dictionary<int, WhaleLight> _whaleLights = new Dictionary<int, WhaleLight>();
        readonly List<int> _whaleLightsGone = new List<int>();
        int _lightsOut;
        public int BellyLightsShown => _whaleLights.Values.Count(l => l.Seen >= Time.frameCount - 1);
        public int BellyLightsOut => _lightsOut;

        void DrawBellyLight(PropState prop)
        {
            var at = new Vector3(prop.Position.X, prop.Position.Y, 0);
            if (!_whaleLights.TryGetValue(prop.Id, out var light))
            {
                light = new WhaleLight { Renderer = Renderer(_root.transform, "Belly light", null, Color.white), Since = Time.time };
                light.Renderer.sortingOrder = 18550;
                _whaleLights[prop.Id] = light;
                CountWhale("light");
                AddFlash(at, 1, WhaleStar, FlashKind.Vortex);
            }
            // Every light still burning says how many have been put out.
            if (prop.Order != _lightsOut)
            {
                if (prop.Order > _lightsOut) _floating.Add(new Floating { Position = at + Vector3.up, Text = $"배의 빛 {prop.Order}/{World.LightsToFell}", Color = WhaleGlow });
                _lightsOut = prop.Order;
            }
            float health = prop.Health / 255f;
            if (health < light.Health - 0.001f)
            {
                light.StruckAt = Time.time;
                Chips(at, Vector3.up, FxRamp.Cold, 5, 22, 200);
                AddFlash(at, 0.7f, WhaleStar, FlashKind.Impact);
                Hear(Sound.WhaleScale, at, 0.7f);
            }
            light.Health = health;
            light.Seen = Time.frameCount;
            int gone = Mathf.Clamp(_lightsOut, 0, World.LightsToFell), frame = Mathf.FloorToInt(Time.time * 6) % 4;
            light.Renderer.enabled = true;
            light.Renderer.sprite = Sprites.Centered($"whale/light/{gone}/{frame}", () => VoidDevourerArt.BellyLight(gone, frame));
            float struck = Mathf.Clamp01(1 - (Time.time - light.StruckAt) / 0.16f), grown = Mathf.Clamp01((Time.time - light.Since) / 0.2f);
            light.Renderer.transform.localPosition = at + new Vector3(0, 0.12f, 0);
            // It goes down into the void with the rest of it.
            float sunk = 0;
            foreach (var whale in _whales.Values) sunk = whale.Pose.Sunk;
            light.Renderer.transform.localScale = Vector3.one * (grown * (1 + 0.22f * struck) * Mathf.Clamp01(1.3f - 1.6f * sunk));
            light.Renderer.color = Color.Lerp(new Color(1, 0.62f, 0.55f), Color.white, struck > 0 ? 1 : 0.25f + 0.75f * health);
        }

        // Those not seen this frame: down in the void with it, or put out.
        void HideBellyLights()
        {
            _whaleLightsGone.Clear();
            foreach (var pair in _whaleLights)
            {
                if (pair.Value.Seen >= Time.frameCount - 1) continue;
                pair.Value.Renderer.enabled = false;
                if (pair.Value.Seen < Time.frameCount - 200) _whaleLightsGone.Add(pair.Key);
            }
            foreach (int id in _whaleLightsGone)
            {
                Object.Destroy(_whaleLights[id].Renderer.gameObject);
                _whaleLights.Remove(id);
            }
            if (_whaleLights.Count == 0) _lightsOut = 0;
        }
    }
}
