using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The signs over the void devourer's marks (Docs/EffectReview/void_devourer.md): small and white, over every effect
    // and under safe ground, near the player only. They say what the judged shapes already do: which way a mark goes next,
    // where its edge is left soonest, when a gap shuts. Pictures in VoidDevourerArt.Guides.cs. ----
    sealed partial class WorldView
    {
        const int WhaleGuideOrder = GreatRimOrder + 1;

        // The stone of an isle: over the burns the falls left on that spot and the void it sinks into, or it would be hidden by them.
        const int IsleStoneOrder = ScarOrder + 2;

        static Sprite WhaleChevron => Sprites.Centered("whale/sign/chevron", VoidDevourerArt.Chevron);
        static Sprite TickSprite => Sprites.Centered("whale/sign/tick", VoidDevourerArt.Tick);
        static Sprite ToothTickSprite => Sprites.Centered("whale/sign/tooth", VoidDevourerArt.ToothTick);
        static Sprite CrestSprite => Sprites.Centered("whale/sign/crest", VoidDevourerArt.Crest);
        static Sprite HookSprite => Sprites.Centered("whale/sign/hook", VoidDevourerArt.Hook);
        static Sprite GapSprite => Sprites.Centered("whale/sign/gap", VoidDevourerArt.Gap);
        static Sprite DropSprite => Sprites.Centered("whale/sign/drop", VoidDevourerArt.Drop);
        static Sprite PebbleSprite(int kind) => Sprites.Centered($"whale/sign/pebble/{kind & 3}", () => VoidDevourerArt.Pebble(kind & 3));
        static Sprite FoamSprite(int step) => Sprites.Centered($"whale/sign/foam/{step}", () => VoidDevourerArt.Foam(step));
        static Sprite EdgeLineSprite(int length) => Sprites.Get($"whale/sign/edge/{length}", () => VoidDevourerArt.EdgeLine(length), new Vector2(0, 0.5f));
        static Sprite CometSprite(int frame) => Sprites.Get($"whale/comet/{frame & 1}", () => VoidDevourerArt.Comet(frame & 1), new Vector2(0, 0.5f));

        WhaleFx Sign(HazardState hazard, float lands, float from, float to, Sprite look, System.Func<float, Vector3> where, float degrees, int order = WhaleGuideOrder)
        {
            var sign = WhalePut("sign", hazard.Id, lands, from, to, _ => look, where, order);
            sign.Turn = _ => degrees;
            sign.FadeIn = 0.1f;
            sign.FadeOut = 0.08f;
            return sign;
        }

        // How far along a line from at the player is, kept inside it.
        float AlongPlayer(Vector3 at, Vector3 way, float length, float inside = 0) => Mathf.Clamp(Vector3.Dot(_self.Position - at, way), inside, length - inside);

        // 0 to 1 over and over, for signs that push the way they point; still where the player asked for no moving.
        static float Pushes(float s, float every = 0.4f) => Settings.ReduceMotion ? 0 : (s / every % 1 + 1) % 1;

        // ---- star_passage ----

        // The ways in to the two gaps between its body's lane and its fins': arrowheads at both ends of what is seen of them.
        void GapEntries(HazardState hazard, Vector3 at, Vector3 way, float degrees, float lands, float tell)
        {
            var aside = new Vector3(-way.y, way.x, 0);
            float near = AlongPlayer(at, way, hazard.Size, 6), off = hazard.Width / 2 + 0.75f;
            for (int end = -1; end <= 1; end += 2)
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < 2; i++)
                    {
                        var spot = at + way * (near + end * (5.2f - i * 0.7f)) + aside * (side * off);
                        var push = way * (-end * 0.35f);
                        Sign(hazard, lands, -tell + 0.08f * i, 0.05f, WhaleChevron, s => spot + push * Pushes(s), end > 0 ? degrees + 180 : degrees);
                    }
        }

        // A star at the head of each lane, all of them lit on the same beat, the last as they come.
        void LaneStar(HazardState hazard, Vector3 at, Vector3 way, float lands, float tell)
        {
            float mouth = Mathf.Max(1, hazard.Size / 2 - 7.5f), near = AlongPlayer(at, way, hazard.Size) - 6.6f;
            var spot = at + way * Mathf.Max(mouth, near);
            const float beat = 0.3f;
            var star = WhalePut("lanestar", hazard.Id, lands, -tell, 0.12f, s => WhaleStarOf(((s + 3 * beat) % beat + beat) % beat < 0.12f ? 20 : 8), _ => spot, WhaleGuideOrder);
            star.FadeIn = 0.05f;
        }

        // The gaps shut: what spreads into them has a front of its own, which comes to their far edge as it lands.
        void GapCloses(HazardState hazard, Vector3 at, Vector3 way, float degrees, float lands, float tell)
        {
            var aside = new Vector3(-way.y, way.x, 0);
            float near = AlongPlayer(at, way, hazard.Size, 6), half = hazard.Width / 2, from = half * 0.55f;
            for (int i = -4; i <= 4; i++)
                for (int side = -1; side <= 1; side += 2)
                {
                    var spot = at + way * (near + i * 1.5f + (side > 0 ? 0.4f : -0.4f));
                    int to = side;
                    float late = 0.05f * Mathf.Abs(i);
                    Sign(hazard, lands, -tell + late, 0.06f, CrestSprite, s => spot + aside * (to * Mathf.Lerp(from, half - 0.25f, Mathf.Clamp01(1 + s / (tell - late)))), side > 0 ? degrees + 90 : degrees - 90);
                }
        }

        // ---- star_scatter ----

        // The spout's drops come apart at the top of it, each into a star of four points that flies on.
        void DropsPart(HazardState hazard, Vector3 at, float lands)
        {
            for (int i = 0; i < 6; i++)
            {
                float lean = (i - 2.5f) / 2.5f, from = 0.05f + 0.04f * (i * 5 % 6), last = 0.62f;
                Vector3 Spot(float s)
                {
                    float gone = Mathf.Clamp01((s - from) / last);
                    return at + new Vector3(lean * (0.6f + 4.4f * gone), 4.6f + 5.4f * gone - 4.6f * gone * gone - 0.8f * Mathf.Abs(lean), 0);
                }
                var drop = WhalePut("drop", hazard.Id, lands, from, from + last, s => s - from < 0.16f ? DropSprite : WhaleStarOf(s - from < 0.24f ? 20 : s - from < 0.45f ? 13 : 8, s - from > 0.5f), Spot, WhaleOverOrder);
                drop.Turn = s =>
                {
                    if (s - from >= 0.16f) return 0;
                    var going = Spot(s + 0.02f) - Spot(s - 0.02f);
                    return Mathf.Atan2(going.y, going.x) * Mathf.Rad2Deg;
                };
            }
        }

        // ---- tail_lash ----

        // Before the first stroke: arrowheads run round past the player the way the tail will go, before any of it is on the
        // screen.
        void SweepRuns(HazardState hazard, Vector3 at, float degrees, int round, float lands, float tell)
        {
            var to = _self.Position - at;
            float far = Mathf.Clamp(new Vector2(to.x, to.y).magnitude, 6, hazard.Size - 2), toward = Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg;
            // Only over ground it will come to: from the first edge on.
            float ahead = Mathf.Repeat((toward - degrees) * round + 40, 360) - 40;
            if (ahead > 215) toward = degrees;
            float step = 1.6f / far * Mathf.Rad2Deg, runs = step * 8;
            for (int i = 0; i < 12; i++)
            {
                float off = i % 2 == 0 ? 1.5f : -1.5f, start = i / 2 / 6f;
                float Along(float s) => ((Settings.ReduceMotion ? 0 : (s + tell) / 0.9f) + start) % 1;
                var sign = WhalePut("sign", hazard.Id, lands, -tell, 0.1f, s => Along(s) is > 0.06f and < 0.94f ? WhaleChevron : null, s => at + WayOf(toward + round * runs * (Along(s) - 0.5f)) * (far + off), WhaleGuideOrder);
                sign.Turn = s => toward + round * (runs * (Along(s) - 0.5f) + 90);
                sign.FadeIn = 0.1f;
                sign.FadeOut = 0.12f;
            }
        }

        // Its wake in the water under the mark, bent the way it goes.
        void SweepGrain(HazardState hazard, Vector3 at, float degrees, int round, float lands, float tell)
        {
            int length = Mathf.RoundToInt(hazard.Size * Ppu), wide = Mathf.RoundToInt(hazard.Width);
            var grain = WhalePut("grain", hazard.Id, lands, -tell, 0.05f, _ => Sprites.Get($"whale/grain/{length}/{wide}/{round}", () => round > 0 ? VoidDevourerArt.Grain(length, wide) : Flipped(VoidDevourerArt.Grain(length, wide)), new Vector2(0, 0.5f)), _ => at, WhaleFloorOrder + 1);
            grain.Turn = s => degrees + round * 2.5f * Mathf.Clamp01(1 + s / tell);
            grain.FadeIn = 0.25f;
        }

        // The tail is about to be laid along a line: arrowheads close in on it from both sides and are at its
        // edges as it lands. The filling still grows along the line as every mark's does.
        // Both this and the order of the hooks below were chosen by the owner from samples (2026-12-31).
        void SlamPoints(HazardState hazard, Vector3 at, Vector3 way, float degrees, float lands, float tell)
        {
            var aside = new Vector3(-way.y, way.x, 0);
            float near = AlongPlayer(at, way, hazard.Size, 4), half = hazard.Width / 2;
            for (int i = -1; i <= 1; i++)
                for (int side = -1; side <= 1; side += 2)
                {
                    var spot = at + way * (near + i * 3.2f);
                    int to = side;
                    Sign(hazard, lands, -tell, 0.02f, WhaleChevron, s => spot + aside * (to * (half + 0.5f + (Settings.ReduceMotion ? 0 : 2.3f * Mathf.Clamp01(-s / tell)))), side > 0 ? degrees - 90 : degrees + 90);
                }
        }

        // It is down: one thin line where it struck, foam to both sides of it and drops of water off it.
        void SlamSplash(HazardState hazard, Vector3 at, Vector3 way, float degrees, float lands)
        {
            var aside = new Vector3(-way.y, way.x, 0);
            float near = AlongPlayer(at, way, hazard.Size, 6), half = hazard.Width / 2;
            var line = Sign(hazard, lands, -0.05f, 0.22f, EdgeLineSprite(Mathf.RoundToInt(hazard.Size * Ppu)), _ => at, degrees, WhaleOverOrder + 3);
            line.FadeIn = 0;
            line.FadeOut = 0.12f;
            for (int i = 0; i < 12; i++)
            {
                int side = i % 2 == 0 ? 1 : -1;
                float along = near + (i - 5.5f) * 1.15f, late = 0.012f * i, last = 0.42f, far = 1.1f + 0.9f * (i * 0.618034f % 1);
                var foam = WhalePut("foam", hazard.Id, lands, late, late + last, s => FoamSprite(Mathf.Clamp(Mathf.FloorToInt((s - late) / last * VoidDevourerArt.FoamSteps), 0, VoidDevourerArt.FoamSteps - 1)), s =>
                {
                    float gone = Mathf.Clamp01((s - late) / last);
                    return at + way * along + aside * (side * (half - 0.4f + far * (1 - (1 - gone) * (1 - gone))));
                }, WhaleOverOrder - 2);
                foam.Turn = _ => side > 0 ? degrees + 90 : degrees - 90;
                foam.FadeOut = 0.15f;
            }
            for (int i = 0; i < 8; i++) WaterDrop(hazard, at + way * (near + (i - 3.5f) * 1.8f), aside * (i % 2 == 0 ? 1 : -1) + way * 0.3f, lands, 0.02f * i, 2 + 1.4f * (i * 0.7549f % 1));
        }

        // A drop of water thrown up and over.
        void WaterDrop(HazardState hazard, Vector3 at, Vector3 way, float lands, float from, float far)
        {
            const float last = 0.45f;
            Vector3 Spot(float s)
            {
                float gone = (s - from) / last;
                return at + way * (far * gone) + new Vector3(0, 6 * gone * (1 - gone), 0);
            }
            var drop = WhalePut("drop", hazard.Id, lands, from, from + last, _ => DropSprite, Spot, WhaleOverOrder + 1);
            drop.Turn = s =>
            {
                var going = Spot(s + 0.02f) - Spot(s - 0.02f);
                return Mathf.Atan2(going.y, going.x) * Mathf.Rad2Deg;
            };
        }

        // ---- swallow ----

        int _mouthDotted;

        // As it starts to draw in: all of what its jaws will shut on, its reach and both its sides dotted. They shut the way it
        // faced as it began, and it does not turn till then.
        void JawReach(HazardState hazard, Vector3 at, float lands, float tell)
        {
            if (_mouthDotted == hazard.Cause) return;
            var jaws = AttackOf(hazard)?.Beats.FirstOrDefault(b => b.Id == "snap");
            if (jaws == null) return;
            _mouthDotted = hazard.Cause;
            // Asked again each frame: the marks may come a moment before the turn they are laid with.
            var last = hazard.Direction;
            float Faces()
            {
                if (ActiveBoss is EntityView boss) last = boss.Facing;
                return last.Angle * Mathf.Rad2Deg;
            }
            void Dot(float off, float far, float out_, Sprite look, float after)
            {
                var dot = Sign(hazard, lands, -tell + after, 0, look, _ => at + WayOf(Faces() + off) * far, 0);
                dot.Turn = _ => Faces() + off + out_;
            }
            float half = jaws.Width / 2, size = jaws.Size;
            int teeth = Mathf.RoundToInt(size * jaws.Width * Mathf.Deg2Rad / 1.2f);
            for (int i = 0; i <= teeth; i++)
            {
                float off = jaws.Width * i / teeth - half;
                Dot(off, size, 180, ToothTickSprite, 0.12f * Mathf.Abs(off) / half);
            }
            for (float far = 1.6f; far < size - 0.6f; far += 0.9f)
                for (int side = -1; side <= 1; side += 2)
                    Dot(side * half, far, 0, TickSprite, 0.12f + 0.12f * (1 - far / size));
        }

        // What each stream has drawn in so far: hooks along it, which point to its mouth, light from its far end in to the mouth, the way it pulls; comets on it are pulled
        // together and long as they near, and as it lands its end folds into the mouth in a few waves.
        void StreamDraws(HazardState hazard, Vector3 at, Vector3 way, float degrees, float lands, float tell)
        {
            var aside = new Vector3(-way.y, way.x, 0);
            for (int i = 0; i < 4; i++)
            {
                float d = Mathf.Min(hazard.Size, 12) * (0.92f - 0.22f * i), from = -tell + tell * 0.22f * i;
                var hook = Sign(hazard, lands, from, 0, HookSprite, s => at + way * (d - 0.25f * Pushes(s)), degrees + 180);
                hook.Tint = new Color(1, 1, 1, 0.9f);
            }
            for (int i = 0; i < 4; i++)
            {
                float from = -tell + 0.18f * tell * i, last = Mathf.Min(0.6f, -from), off = hazard.Width * 0.4f * ((i * 0.618034f + 0.2f) % 1 * 2 - 1), far = Mathf.Min(hazard.Size, 13);
                float Into(float s) => Mathf.Clamp01((s - from) / last);
                Vector3 Spot(float s) => at + way * Mathf.Lerp(far, 1.4f, Into(s) * Into(s)) + aside * (off * (1 - Into(s) * Into(s)));
                var run = WhalePut("runner", hazard.Id, lands, from, from + last, _ => CometSprite(0), Spot, WhaleOverOrder);
                run.Turn = s =>
                {
                    var going = Spot(s + 0.02f) - Spot(s - 0.02f);
                    return Mathf.Atan2(-going.y, -going.x) * Mathf.Rad2Deg;
                };
                run.Scale = s => 0.45f + 0.75f * Into(s);
                run.FadeIn = 0.08f;
                run.FadeOut = 0.05f;
            }
            for (int i = 0; i < 3; i++)
            {
                float from = 0.05f * i, last = 0.26f, far = 5.5f - 1.2f * i;
                var wave = WhalePut("wave", hazard.Id, lands, from, from + last, _ => CrestSprite, s => at + way * Mathf.Lerp(far, 1, (s - from) / last), WhaleFloorOrder + 1);
                wave.Turn = _ => degrees + 180;
                wave.Scale = s => Mathf.Lerp(hazard.Width / 1.2f, 0.7f, (s - from) / last);
                wave.FadeOut = 0.06f;
            }
        }

        // Its jaws: teeth marked along their reach and their two sides, the nearest way out pointed at, and the stars between
        // them going out a row at a time into the teeth.
        void SnapSigns(HazardState hazard, Vector3 at, float degrees, float lands, float tell)
        {
            float half = hazard.Width / 2, size = hazard.Size;
            int teeth = Mathf.RoundToInt(size * hazard.Width * Mathf.Deg2Rad / 1.7f);
            for (int i = 0; i <= teeth; i++)
            {
                float turn = degrees - half + hazard.Width * i / teeth;
                Sign(hazard, lands, -tell, 0, ToothTickSprite, _ => at + WayOf(turn) * (size - 0.35f), turn + 180);
            }
            var to = _self.Position - at;
            float far = Mathf.Clamp(new Vector2(to.x, to.y).magnitude, 2, size), off = Mathf.DeltaAngle(degrees, Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg);
            int side = off >= 0 ? 1 : -1;
            for (int i = 0; i < 4; i++)
            {
                float d = size * (0.25f + 0.2f * i);
                for (int each = -1; each <= 1; each += 2)
                {
                    float turn = degrees + each * half;
                    Sign(hazard, lands, -tell, 0, TickSprite, _ => at + WayOf(turn) * d, turn + 90);
                }
            }
            // Out over the nearer of its side and its reach.
            bool sideways = far * Mathf.Sin(Mathf.Max(0, half - Mathf.Abs(off)) * Mathf.Deg2Rad) < size - far;
            float edge = degrees + side * half, way = sideways ? edge + side * 90 : degrees + off;
            var from = sideways ? at + WayOf(edge) * far : at + WayOf(degrees + off) * size;
            for (int i = -1; i <= 1; i++)
            {
                var spot = from + WayOf(way + 90) * (i * 0.95f);
                Sign(hazard, lands, -tell, 0, WhaleChevron, s => spot + WayOf(way) * (0.15f + 0.5f * Pushes(s)), way);
            }
            const float meet = 0.6f;
            for (int row = 0; row < 4; row++)
                for (int i = 0; i < 5; i++)
                {
                    float gone = -0.4f + 0.1f * row, turn = degrees + hazard.Width * ((i + 0.5f + (row & 1) * 0.3f) / 5.3f - 0.5f), start = size * (0.94f - 0.17f * row);
                    int tick = i + row;
                    var star = WhalePut("row", hazard.Id, lands, -tell, gone, s => WhaleStarOf(s > gone - 0.12f ? 13 : (Mathf.FloorToInt(Time.time * 8) + tick & 1) == 0 ? 5 : 3), s =>
                    {
                        float into = Mathf.Clamp01((s - gone + 0.12f) / 0.12f);
                        return at + WayOf(turn) * Mathf.Lerp(start, size * meet, into * into);
                    }, WhaleOverOrder);
                    star.FadeIn = 0.15f;
                    star.FadeOut = 0.04f;
                }
        }

        // Down its throat: a few short arms turning under a mark, not rings of the same.
        void ThroatTurns(HazardState hazard, Vector3 at, float lands, float tell)
        {
            int wide = Mathf.RoundToInt(hazard.Size * 2 * Ppu * 0.9f);
            var turns = WhalePut("throatturn", hazard.Id, lands, -tell, 0.35f, s =>
            {
                int frame = Settings.ReduceMotion ? 0 : Mathf.FloorToInt((lands + s) * 12) % VoidDevourerArt.SpiralFrames;
                return Sprites.Centered($"whale/spiral/{wide}/{frame}", () => VoidDevourerArt.Spiral(wide, frame));
            }, _ => at, WhaleFloorOrder + 1);
            turns.Scale = s => s < 0 ? 1 : 1 - 0.8f * s / 0.35f;
            turns.FadeIn = 0.15f;
        }

        // ---- star_ring ----

        readonly List<(int Cause, Vector3 At, float Lands)> _skyStars = new List<(int, Vector3, float)>();

        // Whether a star of its sky is the next to go off: that one alone swells.
        bool NextSkyStar(float lands)
        {
            foreach (var star in _skyStars) if (star.Lands > Time.time && star.Lands < lands - 0.02f) return false;
            return true;
        }

        // The first of them: what is about to be drawn, small on the floor, and lit star by star as it is.
        void SkySignLies(HazardState hazard, Vector3 at, float lands, float tell)
        {
            int cause = hazard.Cause;
            var from = _self.Position - at;
            var spot = _self.Position + (from.sqrMagnitude < 0.5f ? Vector3.down : from.normalized) * 3.4f;
            var sign = WhalePut("skysign", hazard.Id, lands, -tell, 2.6f, _ =>
            {
                int lit = 0;
                foreach (var star in _skyStars) if (star.Cause == cause && star.Lands <= Time.time) lit++;
                return Sprites.Centered($"whale/skysign/{lit}", () => VoidDevourerArt.SkySign(lit));
            }, _ => spot, WhaleFloorOrder + 1);
            sign.FadeIn = 0.15f;
            sign.FadeOut = 0.4f;
        }

        // ---- isle_crash ----

        readonly List<(int Cause, Vector3 At, float Lands)> _isleFalls = new List<(int, Vector3, float)>();

        // The great circle it comes down in itself: stones pushed out from its middle by the front of its filling, at the edge
        // as it lands, so that its time is not taken for that of the pieces round it.
        void LeapPushes(HazardState hazard, Vector3 at, float lands, float tell)
        {
            for (int i = 0; i < 16; i++)
            {
                float turn = i * 22.5f + 11.25f;
                int kind = i;
                Sign(hazard, lands, -tell, 0, PebbleSprite(kind), s => at + WayOf(turn) * (hazard.Size * Mathf.Clamp(1 + s / tell, 0.1f, 1)), 0, WhaleGuideOrder);
            }
        }

        // The ring that will go over the isle leaves only the piece that came down last: from when it lies there it is
        // drawn whole with a bright rim, till it sinks.
        void FootingLies(HazardState hazard, Vector3 at, float lands)
        {
            float down = Time.time;
            foreach (var fall in _isleFalls)
                if (fall.Cause == hazard.Cause && Vector3.Distance(fall.At, at) < 0.5f) down = Mathf.Max(down, fall.Lands);
            int wide = Mathf.RoundToInt(hazard.Width * Ppu) * 2;
            int cause = hazard.Cause;
            // Till its sinking is told, which has a picture of its own (IsleStoneSinks).
            var stone = WhalePut("stonefoot", 0, down, 0, lands - down + 0.6f, _ => _stoneSinking == cause ? null : StoneFootSprite(wide, 0), _ => at + StoneDown, IsleStoneOrder);
            stone.FadeOut = 0;
        }

        int _stoneSinking;

        // How far the middle of its picture stands off the stone's: it has the broken side under it.
        static readonly Vector3 StoneDown = new Vector3(0, -3f / Ppu, 0);

        // It goes down: the same stone, its slabs parting and its edge gone first, pieces of it falling into the void from
        // before it does.
        void IsleStoneSinks(HazardState hazard, Vector3 at, float lands, float tell)
        {
            _stoneSinking = hazard.Cause;
            // As big as it lay there, though what goes down with it is wider.
            int wide = Mathf.RoundToInt(FootingWide * Ppu) * 2;
            var stone = WhalePut("sinks", hazard.Id, lands, -tell, 0.12f, s => StoneFootSprite(wide, s < -tell * 0.7f ? 0 : s < -tell * 0.4f ? 1 : s < -tell * 0.12f ? 2 : 3),
                s => at + StoneDown + new Vector3(Settings.ReduceMotion ? 0 : 0.05f * Mathf.Sin(Time.time * 50), -0.6f * Mathf.Clamp01(1 + s / tell) * Mathf.Clamp01(1 + s / tell), 0), IsleStoneOrder);
            stone.Scale = s => Mathf.Lerp(1, 0.86f, Mathf.Clamp01(1 + s / tell));
            stone.FadeOut = 0.12f;
            for (int i = 0; i < 12; i++)
            {
                float turn = i * 137.508f, from = -tell * 0.7f + 0.05f * i;
                var edge = at + WayOf(turn) * (FootingWide * (0.75f + 0.2f * (i % 2)));
                int kind = i;
                var bit = WhalePut("pebble", hazard.Id, lands, from, from + 0.4f, _ => PebbleSprite(kind), s => edge + new Vector3(0, -7 * (s - from) * (s - from), 0), IsleStoneOrder + 1);
                bit.Scale = s => 1 - 0.6f * Mathf.Clamp01((s - from) / 0.4f);
                bit.FadeOut = 0.12f;
            }
        }

        // The piece of an isle that falls last (boss_beats.csv isle_crash fall).
        const float FootingWide = 2.4f;

        static Sprite StoneFootSprite(int wide, int step) => Sprites.Centered($"whale/stonefoot/{wide}/{step}", () => VoidDevourerArt.StoneFoot(wide, step));

        // ---- star_breath ----

        (int Cause, float Lands) _lastBreath;

        // Which way the breath turns and where its front is, near the player: arrowheads on the side that goes first, that side
        // and the last in dashes while it is told, and in one bright line as it is there.
        void BreathTurns(HazardState hazard, BossBeat beat, Vector3 at, float degrees, float lands, float tell)
        {
            bool first = _lastBreath.Cause != hazard.Cause || lands - _lastBreath.Lands > 1.5f;
            float shows = first ? tell : Mathf.Min(tell, lands - _lastBreath.Lands);
            _lastBreath = (hazard.Cause, lands);
            int round = beat.Spin >= 0 ? 1 : -1, length = Mathf.RoundToInt(hazard.Size * Ppu);
            float far = Mathf.Clamp(Vector3.Distance(at, _self.Position), 4, hazard.Size - 3), lead = degrees + round * hazard.Width / 2;
            for (int i = -1; i <= 1; i++)
            {
                float d = far + i * 1.7f;
                Sign(hazard, lands, -shows, 0, WhaleChevron, s => at + WayOf(lead) * d + WayOf(lead + round * 90) * (0.2f + 0.55f * Pushes(s)), lead + round * 90);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                float turn = degrees + side * hazard.Width / 2;
                bool leads = side == round;
                for (float d = Mathf.Max(1.6f, far - 6); d < Mathf.Min(hazard.Size, far + 6); d += 1.3f)
                {
                    float place = d;
                    Sign(hazard, lands, -shows, -0.03f, GapSprite, _ => at + WayOf(turn) * place, turn);
                }
                var line = Sign(hazard, lands, -0.03f, leads ? 0.26f : 0.16f, EdgeLineSprite(length), _ => at, turn, WhaleGuideOrder);
                line.FadeIn = 0;
                line.FadeOut = 0.12f;
                if (!leads) line.Tint = new Color(0.6f, 0.75f, 1, 0.55f);
            }
        }

        // The wind of it from the warning on: a few faint stars out along it, and cloud in the mark bent back from the way it
        // turns.
        void BreathBlows(HazardState hazard, BossBeat beat, Vector3 at, float degrees, float lands, float tell)
        {
            int fans = Mathf.CeilToInt(hazard.Width / 45), round = beat.Spin >= 0 ? 1 : -1;
            float each = hazard.Width / fans, scale = hazard.Size * Ppu / VoidDevourerArt.NebulaLong;
            for (int i = 0; i < fans; i++)
            {
                float turn = degrees + (i - (fans - 1) / 2f) * each;
                var cloud = WhalePut("nebula", hazard.Id, lands, -tell, 0.1f, s =>
                {
                    int frame = Settings.ReduceMotion ? 0 : Mathf.FloorToInt((lands + s) * 5) % VoidDevourerArt.NebulaFrames;
                    return Sprites.Get($"whale/nebula/{frame}/{round}", () => round > 0 ? VoidDevourerArt.Nebula(frame) : Flipped(VoidDevourerArt.Nebula(frame)), new Vector2(0, 0.5f));
                }, _ => at, WhaleFloorOrder + 1);
                cloud.Turn = _ => turn;
                cloud.Scale = _ => scale;
                cloud.FadeIn = 0.3f;
                cloud.Tint = new Color(1, 1, 1, 0.75f);
            }
            for (int i = 0; i < 6; i++)
            {
                float turn = degrees + hazard.Width * ((i * 0.618034f + 0.1f) % 1 - 0.5f), from = -tell + 0.12f * i, last = Mathf.Min(0.75f, -from);
                var wind = WhalePut("wind", hazard.Id, lands, from, from + last, _ => CometSprite(1), s => at + WayOf(turn) * Mathf.Lerp(1.5f, 14, (s - from) / last), WhaleFloorOrder + 1);
                wind.Turn = _ => turn + 180;
                wind.Tint = new Color(0.8f, 0.92f, 1, 0.55f);
                wind.FadeIn = 0.1f;
            }
        }

        // ---- world_swallow ----

        // Its jaws have shut, and what they left open is next: out, to where they have been.
        void LeaveGullet(HazardState hazard, Vector3 at, Vector3 way, float degrees, float lands, float tell)
        {
            var aside = new Vector3(-way.y, way.x, 0);
            float near = AlongPlayer(at, way, hazard.Size, 3), half = hazard.Width / 2;
            for (int i = -1; i <= 1; i++)
                for (int side = -1; side <= 1; side += 2)
                {
                    var spot = at + way * (near + i * 2.2f) + aside * (side * (half - 0.35f));
                    var push = aside * (side * 0.7f);
                    Sign(hazard, lands, -tell, -0.05f, WhaleChevron, s => spot + push * Pushes(s), side > 0 ? degrees + 90 : degrees - 90);
                }
        }

        // Where the teeth of a jaw come down: a short shock along their tips, and the stars that ride on its lip, one more
        // for each time it has shut.
        void JawTips(HazardState hazard, BossBeat beat, Vector3 edge, Vector3 way, Vector3 aside, float lands, float tell, System.Func<float, float> open)
        {
            float near = AlongPlayer(edge, way, hazard.Size, 5), turn = Mathf.Atan2(aside.y, aside.x) * Mathf.Rad2Deg;
            for (int i = -4; i <= 4; i++)
            {
                float d = near + i * 2, late = 0.02f * Mathf.Abs(i);
                var crest = WhalePut("tipshock", hazard.Id, lands, late, late + 0.26f, _ => CrestSprite, s => edge + way * d + aside * (0.15f + 1.3f * Mathf.Sqrt(Mathf.Max(0, s - late) / 0.26f)), WhaleGuideOrder);
                crest.Turn = _ => turn;
                crest.FadeOut = 0.12f;
            }
            int turns = beat.Id.EndsWith("3") ? 3 : beat.Id.EndsWith("2") ? 2 : 1;
            for (int i = 0; i < turns; i++)
            {
                float d = near + (i - (turns - 1) / 2f) * 1.6f;
                int tick = i;
                var star = WhalePut("jawstar", hazard.Id, lands, -tell, 0.45f, _ => WhaleStarOf((Mathf.FloorToInt(Time.time * 6) + tick & 1) == 0 ? 13 : 8), s => edge + way * d - aside * (open(s) + 0.9f), WhaleGuideOrder);
                star.FadeIn = 0.2f;
            }
        }

        // The light left round about runs into the last circle.
        void LightRunsIn(HazardState hazard, Vector3 at, float lands, float tell)
        {
            for (int i = 0; i < 18; i++)
            {
                float turn = i * 137.508f, from = -tell + i % 6 * tell * 0.1f, last = Mathf.Min(0.5f, -from), far = 8 + 5 * (i * 0.618034f % 1);
                var star = WhalePut("runsin", hazard.Id, lands, from, from + last, _ => CometSprite(0), s => at + WayOf(turn) * Mathf.Lerp(far, 0.8f, (s - from) / last * (s - from) / last), WhaleOverOrder);
                star.Turn = _ => turn;
                star.FadeIn = 0.08f;
                star.FadeOut = 0.05f;
            }
        }
    }
}
