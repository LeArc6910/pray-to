using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The void devourer's own blows (Docs/BossPersonality.md 1), as pictures told by the seconds from when they land
    // (WhalePut in WorldView.VoidDevourer.Beats.cs): where it will come from tells of it first, its fins draw the
    // northern lights, its tail comes over the rim and lies across the isle, it spouts stars, the stars it ate light up and
    // are joined and go out line by line, its jaws shut from both ends of the sky, and stars it spat out can be stood on. ----
    sealed partial class WorldView
    {
        Sprite TailOf(int length, int bend) => Sprites.Get($"whale/tail/{length}/{bend}", () => VoidDevourerArt.LongTail(length, bend * 22), new Vector2(0, 0.5f));

        // Rings going out over the void, and its call, from where it is about to come.
        void CallsFrom(HazardState hazard, Vector3 at, float lands, float tell, float volume)
        {
            for (int i = 0; i < 3; i++)
            {
                float from = -tell + i * tell * 0.27f, last = 0.55f;
                var ring = WhalePut("ripple", hazard.Id, lands, from, from + last, s =>
                {
                    int step = Mathf.Clamp(Mathf.FloorToInt((s - from) / last * VoidDevourerArt.RippleSteps), 0, VoidDevourerArt.RippleSteps - 1);
                    return Sprites.Centered($"whale/ripple/{step}", () => VoidDevourerArt.Ripple(step));
                }, _ => at, WhaleFloorOrder + 2);
                ring.FadeIn = 0.05f;
                ring.FadeOut = 0.2f;
            }
            if (KyleOnce(_whaleStruck, -1 - hazard.Cause * 32 - hazard.Beat, 0.5f)) Hear(Sound.WhaleCall, at, volume);
        }

        // Where a lane comes in over the edge of the isles.
        static Vector3 LaneMouth(HazardState hazard, Vector3 at, Vector3 way) => at + way * Mathf.Max(1, hazard.Size / 2 - 7.5f);

        // Its fin's lane beside its body's: the lights come down along it from where it will come, and as the fin goes by
        // they blaze and hang there.
        void FinDraws(HazardState hazard, Vector3 at, Vector3 way, float degrees, float lands, float tell)
        {
            var aside = new Vector3(-way.y, way.x, 0);
            int side = 1;
            // Its hem on the outer side of both lanes and their grain the same way, so that the two mirror each other.
            foreach (var view in _client.Hazards())
            {
                var other = view.State;
                if (other.Id == hazard.Id || other.Cause != hazard.Cause || other.Beat != hazard.Beat) continue;
                side = Vector3.Dot(at - new Vector3(other.Position.X, other.Position.Y, 0), aside) >= 0 ? 1 : -1;
                break;
            }
            int wide = Mathf.RoundToInt(hazard.Width * Ppu);
            const float piece = VoidDevourerArt.RiverLength / (float)Ppu, passes = 0.3f;
            for (float d = piece / 2; d < hazard.Size + piece / 2 - 0.1f; d += piece)
            {
                var spot = at + way * d;
                if (Vector3.Distance(spot, _self.Position) > WhaleFxReach) continue;
                float late = 0.6f * tell * d / hazard.Size, blaze = passes * (d / hazard.Size - 0.5f);
                var light = WhalePut("aurora", hazard.Id, lands, -tell + late, 0.5f, s =>
                {
                    int frame = Mathf.FloorToInt(Time.time * 9) % VoidDevourerArt.AuroraFrames;
                    bool lit = s > blaze && s < blaze + 0.16f;
                    return Sprites.Centered($"whale/aurora/{wide}/{frame}/{lit}/{side}", () => side > 0 ? VoidDevourerArt.Aurora(wide, frame, lit) : Flipped(VoidDevourerArt.Aurora(wide, frame, lit)));
                }, _ => spot, WhaleFloorOrder + 1);
                light.Turn = _ => degrees;
                light.FadeIn = 0.2f;
                light.FadeOut = 0.3f;
                light.Tint = new Color(1, 1, 1, 0.75f);
            }
            for (int ghost = 2; ghost >= 0; ghost--)
            {
                float late = ghost * 0.03f;
                var fin = WhalePut("fin", hazard.Id, lands, -passes / 2 + late, passes / 2 + late, _ => Sprites.Centered($"whale/fin/{wide}/{side}", () => side > 0 ? VoidDevourerArt.FinBlade(wide) : Flipped(VoidDevourerArt.FinBlade(wide))), s => at + way * (hazard.Size * ((s - late) / passes + 0.5f)), WhaleOverOrder - ghost);
                fin.Turn = _ => degrees;
                fin.Tint = ghost == 0 ? Color.white : new Color(0.5f, 1, 0.9f, 0.4f / ghost);
                fin.FadeOut = 0.04f;
            }
        }

        static PixelImage Flipped(PixelImage image)
        {
            var turned = new PixelImage(image.Width, image.Height);
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++) turned[x, image.Height - 1 - y] = image[x, y];
            return turned;
        }

        (int Cause, float Degrees, float Lands) _lastSweep;

        // Its tail comes over the rim and goes over the isle in one long stroke, a slice of it to each blow; only the first
        // is called ahead of.
        void TailComesOver(HazardState hazard, Vector3 at, float degrees, float lands, float tell)
        {
            bool first = _lastSweep.Cause != hazard.Cause || lands - _lastSweep.Lands > 1.5f;
            float inward = new Vec2(_seaMiddle.X - at.x, _seaMiddle.Y - at.y).Angle * Mathf.Rad2Deg;
            float moved = first ? Mathf.DeltaAngle(degrees, inward) : Mathf.DeltaAngle(_lastSweep.Degrees, degrees);
            int round = moved >= 0 ? 1 : -1;
            float half = first || lands - _lastSweep.Lands > 0.5f ? 0.14f : (lands - _lastSweep.Lands) / 2;
            _lastSweep = (hazard.Cause, degrees, lands);
            if (first)
            {
                CallsFrom(hazard, at, lands, tell, 0.8f);
                // It lies along the first edge under the void before it is lifted.
                TailLies(hazard, at, degrees - round * hazard.Width * 0.5f, lands, -tell, -half, true);
                SweepRuns(hazard, at, degrees, round, lands, tell);
            }
            SweepGrain(hazard, at, degrees, round, lands, tell);
            int length = Mathf.RoundToInt(hazard.Size * Ppu);
            float Angle(float s) => degrees + round * hazard.Width * Mathf.Clamp(s / (half * 2), -0.5f, 0.5f);
            for (int ghost = 2; ghost >= 0; ghost--)
            {
                float late = ghost * 0.03f;
                var tail = WhalePut("tail", hazard.Id, lands, -half + late, half + late + 0.02f, _ => TailOf(length, -round), _ => at, WhaleOverOrder - ghost);
                tail.Turn = s => Angle(s - late);
                tail.Tint = ghost == 0 ? Color.white : new Color(0.55f, 0.75f, 1, 0.4f - 0.12f * ghost);
                tail.FadeOut = ghost == 0 ? 0.02f : 0.06f;
            }
            // Down in the void again after the last of them; the next blow, if there is one, lies over this.
            TailLies(hazard, at, degrees + round * hazard.Width * 0.5f, lands, half, half + 0.3f, false);
            var trail = WhalePut("trail", hazard.Id, lands, -half, half + 0.26f, _ => Sprites.Get($"whale/longtrail/{length}/{round}", () => VoidDevourerArt.LongTrail(length, round > 0), new Vector2(0, round > 0 ? 1 : 0)), _ => at, WhaleOverOrder - 5);
            trail.Turn = Angle;
            trail.Tint = new Color(0.75f, 0.85f, 1, 0.55f);
            trail.FadeIn = 0.04f;
            trail.FadeOut = 0.24f;
        }

        // A dark length of it under the void or over the ground, where it is about to come or has just been.
        void TailLies(HazardState hazard, Vector3 at, float degrees, float lands, float from, float to, bool before)
        {
            int length = Mathf.RoundToInt(hazard.Size * Ppu);
            var shade = WhalePut("shade", hazard.Id, lands, from, to, _ => TailOf(length, 0), _ => at, WhaleFloorOrder);
            shade.Turn = _ => degrees;
            shade.Tint = before ? new Color(0.35f, 0.5f, 0.95f, 0.55f) : new Color(0.3f, 0.45f, 0.9f, 0.4f);
            shade.FadeIn = before ? 0.3f : 0;
            shade.FadeOut = before ? 0 : 0.3f;
        }

        // It is lifted out of the void over the rim, held up over its own shadow, and laid flat across the isle.
        void TailFallsAcross(HazardState hazard, Vector3 at, float degrees, float lands, float tell)
        {
            float rises = Mathf.Min(0.62f, tell - 0.05f);
            int length = Mathf.RoundToInt(hazard.Size * Ppu);
            float Up(float s) => s < -0.1f ? 5.5f * Mathf.SmoothStep(0, 1, (s + rises) / (rises - 0.1f) * 1.3f) : s < 0 ? 5.5f * (s * s / 0.01f) : 0.3f * Mathf.Abs(Mathf.Sin(Mathf.Min(1, s / 0.18f) * Mathf.PI));
            CallsFrom(hazard, at, lands, tell, 0.5f);
            var shade = WhalePut("shade", hazard.Id, lands, -rises, 0, _ => TailOf(length, 0), _ => at, WhaleFloorOrder);
            shade.Turn = _ => degrees;
            shade.Tint = new Color(0.02f, 0.02f, 0.08f, 0.5f);
            shade.FadeIn = 0.15f;
            var tail = WhalePut("slam", hazard.Id, lands, -rises, 0.42f, _ => TailOf(length, 0), s => at + new Vector3(0, Up(s), 0), WhaleOverOrder);
            tail.Turn = _ => degrees;
            tail.FadeIn = 0.15f;
            tail.FadeOut = 0.2f;
        }

        // Where the whale itself is drawn from.
        Vector3 WhaleAt(Vector3 other)
        {
            foreach (var body in _whales.Keys) return body.Position;
            return other;
        }

        // It blows out the stars it ate.
        void Spouts(HazardState hazard, Vector3 at, float lands, float tell)
        {
            for (int i = 0; i < 8; i++)
            {
                float turn = i * 45 + hazard.Id % 40, from = -tell + 0.05f * i;
                var spark = WhalePut("spark", hazard.Id, lands, from, Mathf.Min(0, from + 0.5f), _ => WhaleStarOf(5), s => at + WayOf(turn) * (hazard.Size * (1 - (s - from) / 0.5f)), WhaleOverOrder);
                spark.FadeIn = 0.1f;
            }
            var spout = WhalePut("spout", hazard.Id, lands, -0.16f, 1.25f, s =>
            {
                int step = s < -0.06f ? 0 : s < 0.03f ? 1 : s < 0.75f ? 2 + Mathf.FloorToInt((s + 1) * 12) % 2 : s < 1 ? 4 : 5;
                return Sprites.Standing($"whale/spout/{step}", () => VoidDevourerArt.Spout(step));
            }, _ => at + new Vector3(0, -0.4f, 0), WhaleOverOrder - 1);
            spout.FadeOut = 0.2f;
        }

        // One of the whale among the stars lights up where it stands, bursts, and burns on till its lines go out.
        void SkyStarLights(HazardState hazard, Vector3 at, float lands, float tell)
        {
            float full = hazard.Size * Ppu * 0.7f;
            _skyStars.RemoveAll(star => star.Lands < Time.time - 8);
            if (!_skyStars.Any(star => star.Cause == hazard.Cause)) SkySignLies(hazard, at, lands, tell);
            _skyStars.Add((hazard.Cause, at, lands));
            // Only the next of them swells and beats; those after it stand small.
            WhalePut("sky", hazard.Id, lands, -tell, 0, s => WhaleStarOf(!NextSkyStar(lands) ? 5 : (Mathf.FloorToInt(Time.time * 10) % 2 == 0 ? 1 : 0.7f) * 28), _ => at, WhaleFloorOrder + 2).FadeIn = 0.1f;
            WhalePut("flare", hazard.Id, lands, 0, 0.2f, s => WhaleStarOf(s < 0.08f ? full : full * 0.6f, s > 0.08f), _ => at, WhaleOverOrder);
            for (int i = 0; i < 4; i++)
            {
                float turn = i * 90 + 45;
                var ray = WhalePut("ray", hazard.Id, lands, 0, 0.18f, _ => CometSprite(0), s => at + WayOf(turn) * (hazard.Size * 0.8f * Mathf.Sqrt(s / 0.18f)), WhaleOverOrder);
                ray.Turn = _ => turn + 180;
                ray.Scale = _ => 0.6f;
            }
            // Its place is empty once it has gone off: a faint hollow one for the lines to be drawn between.
            var stays = WhalePut("sky", hazard.Id, lands, 0.2f, 2.7f, _ => WhaleStarOf(8, true), _ => at, WhaleFloorOrder + 2);
            stays.Tint = new Color(0.65f, 0.8f, 1, 0.5f);
            stays.FadeIn = 0.1f;
            stays.FadeOut = 0.4f;
        }

        // A line of it drawn from star to star; it stays as a thin one.
        void SkyLineDrawn(HazardState hazard, Vector3 at, float degrees, float lands, float tell)
        {
            Constellation(hazard, at, degrees, lands, tell);
            int length = Mathf.RoundToInt(hazard.Size * Ppu);
            var stays = WhalePut("thread", hazard.Id, lands, 0.2f, 2.15f, _ => Sprites.Get($"whale/thread/{length}/{Mathf.FloorToInt(Time.time * 5) % 4}", () => VoidDevourerArt.StarThread(length, Mathf.FloorToInt(Time.time * 5) % 4), new Vector2(0, 0.5f)), _ => at, WhaleFloorOrder + 1);
            stays.Turn = _ => degrees;
            stays.Tint = new Color(0.7f, 0.85f, 1, 0.45f);
            stays.FadeOut = 0.2f;
        }

        // A line of it goes out, and night shuts over all it lay along.
        void SkyLineOut(HazardState hazard, Vector3 at, Vector3 way, float degrees, float lands, float tell)
        {
            int wide = Mathf.RoundToInt(hazard.Width * Ppu);
            const float piece = VoidDevourerArt.RiverLength / (float)Ppu;
            for (float d = piece / 2; d < hazard.Size + piece / 2 - 0.1f; d += piece)
            {
                var spot = at + way * d;
                if (Vector3.Distance(spot, _self.Position) > WhaleFxReach) continue;
                // Out from its middle both ways.
                float late = 0.5f * tell * Mathf.Abs(d / hazard.Size - 0.5f);
                var night = WhalePut("night", hazard.Id, lands, -tell + late, 0.3f, s =>
                {
                    int frame = Mathf.FloorToInt(Time.time * 8) % 4;
                    bool shut = s > -0.03f && s < 0.12f;
                    return Sprites.Centered($"whale/night/{wide}/{frame}/{shut}", () => VoidDevourerArt.NightBand(wide, frame, shut));
                }, _ => spot, WhaleFloorOrder + 1);
                night.Turn = _ => degrees;
                night.FadeIn = 0.18f;
                night.FadeOut = 0.2f;
            }
        }

        // One of its jaws, from one end of the sky: far off while the mark fills, shut to the mark's inner edge as it lands.
        void JawShuts(HazardState hazard, BossBeat beat, Vector3 at, Vector3 way, float lands, float tell)
        {
            var aside = new Vector3(-way.y, way.x, 0);
            var middle = new Vector3(_seaMiddle.X, _seaMiddle.Y, 0);
            if (Vector3.Dot(middle - at, aside) < 0) aside = -aside;
            var edge = at + aside * (hazard.Width / 2);
            float turn = Mathf.Atan2(aside.y, aside.x) * Mathf.Rad2Deg + 90;
            const float piece = VoidDevourerArt.JawLength / (float)Ppu;
            float Open(float s) => s < -0.14f ? Mathf.Lerp(3.2f, 8.5f, Mathf.Clamp01(-s / tell)) : s < 0 ? 3.2f * -s / 0.14f : 6 * Mathf.Clamp01((s - 0.2f) / 0.42f) * Mathf.Clamp01((s - 0.2f) / 0.42f);
            JawTips(hazard, beat, edge, way, aside, lands, tell, Open);
            // Laid out from the middle, so that both jaws bite tooth between tooth.
            for (int i = -4; i <= 4; i++)
            {
                float d = hazard.Size / 2 + i * piece;
                if (d < -piece / 2 || d > hazard.Size + piece / 2) continue;
                var spot = edge + way * d;
                if (Vector3.Distance(spot, _self.Position) > WhaleFxReach + 6) continue;
                float shake = i * 1.3f;
                var jaw = WhalePut("jaw", hazard.Id, lands, -tell, 0.62f, _ => Sprites.Standing("whale/jaw", VoidDevourerArt.Jaw), s =>
                {
                    float trembles = s < 0 && s > -0.5f ? 0.05f * Mathf.Sin(Time.time * 55 + shake) : 0;
                    return spot - aside * (Open(s) + trembles);
                }, 18000);
                jaw.Turn = _ => turn;
                jaw.FadeIn = 0.35f;
                jaw.FadeOut = 0.2f;
            }
        }

        // What its jaws left open is its gullet: the folds of it run in from both ends to the middle, stars with them, and
        // it swallows.
        void Gulps(HazardState hazard, Vector3 at, Vector3 way, float degrees, float lands, float tell)
        {
            int wide = Mathf.RoundToInt(hazard.Width * Ppu);
            const float piece = VoidDevourerArt.RiverLength / (float)Ppu;
            for (float d = piece / 2; d < hazard.Size + piece / 2 - 0.1f; d += piece)
            {
                var spot = at + way * d;
                if (Vector3.Distance(spot, _self.Position) > WhaleFxReach) continue;
                bool back = d > hazard.Size / 2;
                // From the ends in, the middle last.
                float late = 0.45f * tell * (1 - Mathf.Abs(d / hazard.Size - 0.5f) * 2);
                var fold = WhalePut("gullet", hazard.Id, lands, -tell + late, 0.3f, s =>
                {
                    int frame = Mathf.FloorToInt((lands + s) * (s < -0.35f ? 8 : 16)) & 3;
                    bool shut = s > -0.03f && s < 0.1f;
                    return Sprites.Centered($"whale/gullet/{wide}/{frame}/{shut}", () => VoidDevourerArt.Gullet(wide, frame, shut));
                }, _ => spot, WhaleFloorOrder + 1);
                fold.Turn = _ => back ? degrees + 180 : degrees;
                fold.FadeIn = 0.2f;
                fold.FadeOut = 0.2f;
            }
            var middle = at + way * (hazard.Size / 2);
            var aside = new Vector3(-way.y, way.x, 0);
            const int stars = 22;
            for (int i = 0; i < stars; i++)
            {
                float from = -tell + i % 11 * tell * 0.06f, last = Mathf.Min(0.45f, -from), far = 6 + 6 * (i * 0.618034f % 1), off = hazard.Width * (0.42f - 0.84f * (i * 0.7549f % 1));
                int end = (i & 1) == 0 ? 1 : -1;
                Vector3 Spot(float s)
                {
                    float into = Mathf.Clamp01((s - from) / last);
                    return middle + way * (end * far * (1 - into * into)) + aside * (off * (1 - into * into * into));
                }
                var star = WhalePut("gulp", hazard.Id, lands, from, from + last, _ => Sprites.Get("whale/comet/0", () => VoidDevourerArt.Comet(0), new Vector2(0, 0.5f)), Spot, WhaleOverOrder);
                star.Turn = s =>
                {
                    var going = Spot(s + 0.02f) - Spot(s - 0.02f);
                    return Mathf.Atan2(-going.y, -going.x) * Mathf.Rad2Deg;
                };
                star.FadeIn = 0.08f;
                star.FadeOut = 0.05f;
            }
        }

        // It shuts on the middle from all round: what is in there is eaten.
        void MouthShuts(HazardState hazard, Vector3 at, float lands, float tell)
        {
            CountWhale("eat");
            Teeth(hazard.Id, at, 0, 360, hazard.Size * 0.3f, hazard.Size * 0.9f, true, 2, lands, tell);
            var dark = WhalePut("throat", hazard.Id, lands, -tell, 0.35f, _ => Shapes.Circle, _ => at, WhaleFloorOrder);
            dark.Tint = new Color(0.02f, 0.03f, 0.12f, 0.7f);
            dark.Scale = s => hazard.Size * 2 * Mathf.Clamp01(1.1f + s / tell);
            dark.FadeIn = 0.15f;
        }

        // The piece that came down last goes on down, and the ground with it.
        void IsleSinks(HazardState hazard, Vector3 at, float lands, float tell)
        {
            if (BlowOf(hazard).Attack == "isle_crash")
            {
                IsleStoneSinks(hazard, at, lands, tell);
                return;
            }
            int flat = Mathf.RoundToInt(hazard.Size * Ppu) * 2;
            var ground = WhalePut("sinks", hazard.Id, lands, -tell, 0.12f, s =>
            {
                int step = s < -tell * 0.6f ? 0 : s < -tell * 0.25f ? 1 : 2;
                return Sprites.Centered($"whale/rubble/{flat}/{step}", () => VoidDevourerArt.Rubble(flat, step));
            }, s => at + new Vector3(0.05f * Mathf.Sin(Time.time * 50), -0.5f * Mathf.Clamp01(1 + s / tell), 0), WhaleFloorOrder);
            ground.Scale = s => Mathf.Lerp(1, 0.7f, 1 + s / tell);
            ground.FadeIn = 0.1f;
            for (int i = 0; i < 6; i++)
            {
                var way = WayOf(i * 60 + hazard.Id % 60);
                var bit = WhalePut("bead", hazard.Id, lands, -tell, 0, _ => WhaleStarOf(3 + i % 2 * 2), s => at + way * (hazard.Size * Mathf.Clamp01(-s / tell)), WhaleFloorOrder + 1);
                bit.FadeOut = 0.05f;
            }
        }

        // ---- A star lying in a hole ----

        void DrawFooting(WhaleHole hole)
        {
            bool lies = hole.Ground != BossFloor.Swallowed && hole.GoneAt < 0;
            if (!lies)
            {
                if (hole.Footing != null) hole.Footing.enabled = false;
                return;
            }
            if (hole.Footing == null)
            {
                hole.Footing = Renderer(_root.transform, "Star footing", null, Color.white);
                hole.Footing.sortingOrder = ScarOrder + 2;
            }
            if (!hole.Footing.enabled || hole.Footing.sprite == null) CountWhale("footing");
            float age = Time.time - hole.GroundSince;
            int sinks = hole.Ground == BossFloor.Sinking ? age < World.FootingSinks * 0.5f ? 1 : 2 : 0, frame = Mathf.FloorToInt(Time.time * 5) % 6;
            hole.Footing.enabled = true;
            hole.Footing.sprite = Sprites.Centered($"whale/footing/{sinks}/{frame}", () => VoidDevourerArt.Footing(sinks, frame));
            // It shakes and blinks as it goes.
            float shakes = sinks == 0 ? 0 : 0.04f * Mathf.Sin(Time.time * 45);
            hole.Footing.transform.localPosition = new Vector3(hole.At.X + shakes, hole.At.Y, 0);
            hole.Footing.transform.localScale = Vector3.one * (sinks == 0 ? Mathf.Clamp01(0.4f + age / 0.12f) : 1);
            hole.Footing.color = sinks > 0 && Mathf.FloorToInt(Time.time * 10) % 2 == 0 ? new Color(0.75f, 0.8f, 1) : Color.white;
        }
    }
}
