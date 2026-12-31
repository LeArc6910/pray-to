using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The mad general's two finishers (Docs/Bosses.md 유령 기병대, 불화살 일제 사격; what every finisher's place does
    // alike is WorldView.Ultimate.cs, the rules World.MadGeneral.cs, the men themselves WorldView.GhostCompany.cs). He does
    // neither himself: he stands and points, and an army that is no longer there obeys. ----
    sealed partial class WorldView
    {
        const string CavalryId = "ghost_cavalry", VolleyId = "meteors";

        partial void MadGeneralUltimates(UltimateBook book)
        {
            book.Add(new GeneralField(this));
            book.Add(new GeneralCamp(this));
        }

        // A way through the ranks of horse: where a horse has no rider there is no lance either.
        struct LooseLane
        {
            public Vector3 Middle, Way;
            // The part of it over the ground.
            public (Vector3 Middle, float Long) Over;
            public float Deep, Born, Lands;
        }

        readonly List<LooseLane> _looseLanes = new List<LooseLane>();
        const float LooseWide = 3.4f;

        // The files left free beside the ranks that are marked now, each of them once.
        void TrackLooseLanes()
        {
            _looseLanes.Clear();
            if (!(SceneNow is GeneralField)) return;
            foreach (var squad in _ghostSquads.Values)
            {
                if (!HasLoose(squad.Kind) || squad.LostAt >= 0) continue;
                var across = new Vector3(-squad.Way.y, squad.Way.x, 0);
                for (int side = -1; side <= 1; side += 2)
                {
                    var at = squad.Middle + across * (side * (squad.Front / 2 + LooseWide / 2));
                    bool known = false;
                    foreach (var lane in _looseLanes) known |= Mathf.Abs(lane.Lands - squad.Lands) < 0.1f && (lane.Middle - at).sqrMagnitude < 0.3f;
                    if (!known) _looseLanes.Add(new LooseLane { Middle = at, Way = squad.Way, Deep = squad.Deep, Born = squad.Born, Lands = squad.Lands, Over = GroundAlong(at, squad.Way) });
                }
            }
        }

        // The horse with an empty saddle, down its file while the ranks beside it are still gathering.
        int DrawLoose(int men)
        {
            float now = Time.time;
            _ghostsStrike = true;
            foreach (var lane in _looseLanes)
            {
                if (lane.Over.Long <= 0) continue;
                float u = (now - lane.Born) / Mathf.Max(0.1f, lane.Lands - lane.Born);
                float s = Mathf.LerpUnclamped(0.17f, 0.8f, u);
                if (s > 1) continue;
                float alpha = Mathf.Clamp01(u / 0.12f) * Mathf.Clamp01((1 - s) / 0.1f);
                var at = lane.Middle + lane.Way * ((s - 0.5f) * lane.Deep);
                float bob = Mathf.Abs(Mathf.Sin(now * 17)) * 0.16f;
                men = DrawGhost(at, SectorOf(new Vec2(lane.Way.x, lane.Way.y)), GhostSoldierArt.Pose.StepA, alpha, men, bob, (int)(now / 0.09f) % 2 == 0 ? 4 : 3);
                if (UnityEngine.Random.value < 0.25f) Bits(at, lane.Way * -1, DustColor, 1);
                // Blue fire in its hoof marks, for the ranks to follow.
                if ((int)(now / HoofEvery) != (int)((now - Time.deltaTime) / HoofEvery))
                    AddBossFx(BossFx.GhostOrder, at - lane.Way * 0.5f + new Vector3(0, -0.4f, 0), new BossContext { Count = (int)GeneralOrder.Hoof, Dir = Mathf.Atan2(lane.Way.y, lane.Way.x) * Mathf.Rad2Deg });
            }
            _ghostsStrike = false;
            return men;
        }

        // A volley he has called: the squad that way off looses, over the ground at its own feet.
        sealed class GeneralVolleyCall
        {
            public int Id, Cause, Beat;
            // Which way off its archers stand, and where its near mark and the camp's begin.
            public Vector3 Off, Far, Near;
            public float Born, Lands;
            public bool Shot;
        }

        readonly List<GeneralVolleyCall> _volleyCalls = new List<GeneralVolleyCall>();

        // Of the two marks a squad's volley lays, back to back, the one its arrows come down on; false for the camp's.
        bool ArrowsOf(HazardState hazard, out Vector3 near)
        {
            near = default;
            foreach (var view in _client.Hazards())
            {
                var other = view.State;
                if (other.Id == hazard.Id || other.Cause != hazard.Cause || other.Beat != hazard.Beat || Vec2.Dot(other.Direction, hazard.Direction) > -0.9f) continue;
                var apart = other.Position - hazard.Position;
                if (Mathf.Abs(Vec2.Dot(apart, hazard.Direction) + 4.6f) > 0.6f) continue;
                near = At3(other.Position);
                return hazard.Id < other.Id;
            }
            return false;
        }

        void TrackVolleyCall(HazardState hazard, float lands)
        {
            foreach (var known in _volleyCalls) if (known.Id == hazard.Id) return;
            if (!ArrowsOf(hazard, out var near)) return;
            _volleyCalls.Add(new GeneralVolleyCall
            {
                Id = hazard.Id, Cause = hazard.Cause, Beat = hazard.Beat, Off = -At3(hazard.Direction), Far = At3(hazard.Position), Near = near, Born = Time.time, Lands = lands,
            });
        }

        // Between the squads he calls at once, so that he is seen to point at both.
        Vec2? PointedAt(int cause, int beat)
        {
            var sum = Vector3.zero;
            foreach (var call in _volleyCalls) if (call.Cause == cause && call.Beat == beat) sum += call.Off;
            return sum.sqrMagnitude < 0.1f ? (Vec2?)null : new Vec2(sum.x, sum.y).Normalized;
        }

        // A box of light on the floor, its rim two pixels wide.
        sealed class FloorBox
        {
            readonly SpriteRenderer _fill;
            readonly SpriteRenderer[] _rim = new SpriteRenderer[4];

            // rims: over what its rim is drawn.
            public FloorBox(WorldView view, string name, int rims = 47)
            {
                SpriteRenderer Part(int order)
                {
                    var part = Renderer(view._root.transform, name, Shapes.Square, Color.clear);
                    part.sortingOrder = order;
                    return part;
                }
                _fill = Part(46);
                for (int i = 0; i < 4; i++) _rim[i] = Part(rims);
            }

            public void Hide()
            {
                _fill.enabled = false;
                foreach (var rim in _rim) rim.enabled = false;
            }

            public void Lay(Vector3 middle, Vector3 along, float length, float wide, Color fill, Color rim, bool ends)
            {
                float px = 2f / Sprites.PixelsPerUnit;
                var turn = Quaternion.Euler(0, 0, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg);
                var across = new Vector3(-along.y, along.x, 0);
                void Set(SpriteRenderer part, Vector3 at, float x, float y, Color color)
                {
                    part.enabled = true;
                    part.transform.localPosition = at;
                    part.transform.localRotation = turn;
                    part.transform.localScale = new Vector3(x, y, 1);
                    part.color = color;
                }
                Set(_fill, middle, length, wide, fill);
                Set(_rim[0], middle + across * (wide / 2), length, px, rim);
                Set(_rim[1], middle - across * (wide / 2), length, px, rim);
                if (ends)
                {
                    Set(_rim[2], middle + along * (length / 2), px, wide, rim);
                    Set(_rim[3], middle - along * (length / 2), px, wide, rim);
                }
                else _rim[2].enabled = _rim[3].enabled = false;
            }
        }

        // The part of a line that is on the arena's ground, whatever its shape (his is a long one: Docs/BossArenaGuide.md):
        // its middle and how long, nought where it never comes over any.
        (Vector3 Middle, float Long) GroundAlong(Vector3 at, Vector3 way)
        {
            var ground = _client.GroundAt(new Vec2(at.x, at.y));
            if (ground == null) return (at, 24);
            float from = float.MaxValue, to = float.MinValue;
            for (float s = -34; s <= 34; s += 0.5f)
            {
                var spot = at + way * s;
                if (!ground.Holds(new Vec2(spot.x, spot.y), 0)) continue;
                from = Mathf.Min(from, s);
                to = Mathf.Max(to, s);
            }
            return from > to ? (at, 0) : (at + way * ((from + to) / 2), to - from + 0.5f);
        }

        bool OnGround(Vector3 at, float margin)
        {
            var ground = _client.GroundAt(new Vec2(at.x, at.y));
            return ground == null || ground.Holds(new Vec2(at.x, at.y), margin);
        }

        // A place as long as his ground: the frame's square drawn out north and south.
        abstract class GeneralScene : UltimateScene
        {
            protected const float Longer = 7;
            protected GeneralScene(WorldView view, string boss, string attack) : base(view, boss, attack) { }

            protected float Tall => Half + Longer;

            protected void LongGround(string key, System.Func<int, int, PixelImage> floor)
            {
                for (int y = -1; y <= UltimateArt.Chunks; y++)
                    for (int x = 0; x < UltimateArt.Chunks; x++)
                    {
                        int cx = x, cy = y;
                        Piece(key + " ground", () => Sprites.Centered($"fx/{key}/{cx}{cy}", () => floor(cx, cy)), new Vector3((cx - 1) * ChunkTiles, (1 - cy) * ChunkTiles, 0), GroundOrder);
                    }
            }

            protected void LongRound(string key, Color color, float alpha)
            {
                for (int side = 0; side < 4; side++)
                {
                    var outward = side == 0 ? Vector3.up : side == 1 ? Vector3.left : side == 2 ? Vector3.down : Vector3.right;
                    bool ends = outward.x == 0;
                    float rim = ends ? Tall : Half;
                    for (int k = ends ? -1 : -2; k <= (ends ? 1 : 2); k++)
                        Piece(key + " shore", () => Sprites.Centered("fx/ultimate/shore", UltimateArt.Shore), outward * (rim + ShoreTiles / 2) + new Vector3(outward.y, -outward.x, 0) * (k * ChunkTiles),
                            RoundOrder, alpha, tint: color, turn: side * 90);
                    Piece(key, () => Shapes.Square, outward * (rim + ShoreTiles + 20), RoundOrder, alpha, tint: color, scale: ends ? new Vector3(100, 40, 1) : new Vector3(40, 2 * (Tall + ShoreTiles), 1));
                }
            }
        }

        // The ghost cavalry: the fight has gone out to an open field before sunrise, mist on it and a rank of lancers along
        // the skyline. The ranks ride over all of it; one file of each has a horse in it that has lost its rider, and only
        // where that horse runs is there no lance. At the end the mist is blown apart by what has ridden through.
        sealed class GeneralField : GeneralScene
        {
            const int Wisps = 17;
            readonly List<FloorBox> _lanes = new List<FloorBox>();
            readonly SpriteRenderer[] _wisps = new SpriteRenderer[Wisps];
            readonly Vector3[] _at = new Vector3[Wisps], _drift = new Vector3[Wisps];
            float _blown = -100;

            public GeneralField(WorldView view) : base(view, GeneralId, CavalryId) { }

            public override Color Edge => new Color(0.72f, 0.86f, 0.84f);
            public override bool Last(BossBeat beat) => beat.Id == "rank4";
            public override bool Own(BossBeat beat) => HasLoose(GhostBeat(beat).Kind);

            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "generalfield", Style = LetterStyle.Heavy, MarginX = 30, MarginY = 16, Picture = GeneralFieldArt.Name, Comes = new[] { 0, 0.11f, 0.22f, 0.34f, 0.5f },
                Back = new Color(0.05f, 0.13f, 0.14f, 0.92f), Line = new Color(0.78f, 0.9f, 0.84f), Streak = new Color(0.72f, 0.7f, 0.6f, 0.45f), StreakToo = new Color(0.6f, 0.78f, 0.74f, 0.3f),
                Drift = 0.9f, Sounds = Sound.GhostOrder, SoundsAt = 1,
            };

            protected override void Begins() => _blown = -100;

            protected override void Ends(bool whole)
            {
                if (!whole) return;
                _blown = Time.time;
                View.Shockwave(Middle, 12, new Color(0.86f, 0.95f, 0.92f, 0.7f), true);
                if (!Feel.Bits) return;
                for (int i = 0; i < 26; i++)
                {
                    float turn = (i + UnityEngine.Random.value) * 2 * Mathf.PI / 26;
                    var out_ = new Vector3(Mathf.Cos(turn), Mathf.Sin(turn), 0);
                    int which = i % 2;
                    var color = new Color(1, 1, 1, 0.75f);
                    var bit = Renderer(View._root.transform, "Mist", WispOf(which)(), color);
                    bit.transform.localPosition = Middle + new Vector3(out_.x * UnityEngine.Random.Range(1f, 7f), out_.y * UnityEngine.Random.Range(1f, 14f), 0);
                    bit.sortingOrder = FxOverOrder + 1;
                    bit.flipX = i % 4 < 2;
                    View._bits.Add(new Bit { Renderer = bit, Color = color, Velocity = out_ * UnityEngine.Random.Range(9f, 16f), Drag = 2.2f, Life = UnityEngine.Random.Range(0.6f, 1f) });
                }
            }

            static System.Func<Sprite> WispOf(int which) => () => Sprites.Centered($"fx/generalfield/wisp{which}", () => GeneralFieldArt.Wisp(which));

            protected override void Plan()
            {
                LongGround("generalfield", GeneralFieldArt.Floor);
                var mist = GeneralFieldArt.Mist;
                LongRound("generalfield", new Color(mist.R / 255f, mist.G / 255f, mist.B / 255f), 0.96f);
                float px = Sprites.PixelsPerUnit, wide = GeneralFieldArt.SkylineWidth / px, high = GeneralFieldArt.SkylineHeight / px, stand = GeneralFieldArt.StandWidth / px;
                foreach (int way in new[] { 1, -1 })
                {
                    foreach (float far in new[] { 0.5f, 1.5f })
                        Piece("Skyline", () => Sprites.Centered("fx/generalfield/skyline", GeneralFieldArt.Skyline), new Vector3(-way * wide * far, Tall - 0.4f + high / 2, 0), RoundOrder + 1, flip: way < 0 == far < 1);
                    int which = way > 0 ? 0 : 1;
                    for (int k = 1; k >= -1; k--)
                    {
                        int one = (which + k + 2) % 2;
                        Piece("Stood spears", () => Sprites.Centered($"fx/generalfield/stand{one}", () => GeneralFieldArt.Stand(one)), new Vector3(-way * (Half + 0.4f + stand / 2), 0.5f + 11 * k, 0), RoundOrder + 2, flip: way < 0);
                    }
                }
                for (int i = 0; i < 2; i++) Ready(WispOf(i));
            }

            protected override void Moves(float strength)
            {
                float now = Time.time;
                // The first ranks to come are told plainly, those behind them still faintly.
                float first = float.MaxValue;
                foreach (var lane in View._looseLanes) if (lane.Lands > now) first = Mathf.Min(first, lane.Lands);
                int laid = 0;
                foreach (var lane in View._looseLanes)
                {
                    float shown = Mathf.Clamp01((now - lane.Born) / 0.2f) * (now < lane.Lands ? 1 : 1 - Mathf.Clamp01((now - lane.Lands - 0.12f) / 0.15f));
                    if (lane.Lands > first + 0.1f) shown *= 0.35f;
                    if (shown <= 0.01f || lane.Over.Long <= 0) continue;
                    if (laid == _lanes.Count) _lanes.Add(new FloorBox(View, "Loose lane", GeneralRims));
                    float beats = Settings.ReduceMotion ? 0 : 0.05f * Mathf.Sin(now * 15);
                    _lanes[laid++].Lay(lane.Over.Middle, lane.Way, lane.Over.Long, LooseWide,
                        new Color(0.86f, 0.96f, 1f, (0.3f + beats) * shown), new Color(0.95f, 1f, 1f, 0.95f * shown), false);
                }
                for (int i = laid; i < _lanes.Count; i++) _lanes[i].Hide();

                for (int i = 0; i < Wisps; i++)
                {
                    if (_wisps[i] == null)
                    {
                        if (strength <= 0) return;
                        _wisps[i] = Renderer(View._root.transform, "Mist", WispOf(i % 2)(), Color.clear);
                        _wisps[i].sortingOrder = 45;
                        _wisps[i].flipX = i % 3 == 0;
                        _at[i] = new Vector3(-12 + 24f * ((i * 0.618f) % 1), -16 + 32f * (i + 0.5f) / Wisps, 0);
                        _drift[i] = new Vector3(0.7f + 0.25f * (i % 4), 0, 0);
                    }
                    _wisps[i].enabled = strength > 0;
                    if (strength <= 0) continue;
                    if (!Settings.ReduceMotion) _at[i] += _drift[i] * Time.deltaTime;
                    if (_at[i].x > 12) _at[i].x -= 24;
                    float gone = Mathf.Clamp01((now - _blown) / 0.35f);
                    // Thin where the empty file goes: that is where to stand.
                    float clear = 1;
                    foreach (var lane in View._looseLanes)
                    {
                        var off = Middle + _at[i] - lane.Middle;
                        if (now < lane.Lands + 0.2f && Mathf.Abs(off.x * lane.Way.y - off.y * lane.Way.x) < LooseWide / 2 + 1.2f) clear = 0.35f;
                    }
                    var away = _blown > 0 ? _at[i].normalized * (7 * gone) : Vector3.zero;
                    _wisps[i].transform.localPosition = Middle + _at[i] + away;
                    _wisps[i].color = new Color(1, 1, 1, 0.42f * clear * strength * Mathf.Clamp01((12 - Mathf.Abs(_at[i].x)) / 3) * (_blown > 0 ? 1 - gone : 1));
                }
            }
        }

        // The volley of fire arrows: the camp he burned, by night. A squad of his archers stands at each side of it; those he
        // points at draw and loose, and as they shoot far, over the ground at their own feet, that is where to be. The
        // army's great standard burns down with every volley, and comes down with the last.
        sealed class GeneralCamp : GeneralScene
        {
            sealed class Arrow
            {
                public SpriteRenderer Renderer;
                public Vector3 From, To;
                public float Leaves, Lands, Out, Tall;
                public bool Fire;
                public int Variant;
            }

            const int Flames = 26;
            readonly List<Arrow> _arrows = new List<Arrow>();
            readonly Stack<SpriteRenderer> _spare = new Stack<SpriteRenderer>();
            readonly SpriteRenderer[] _flames = new SpriteRenderer[Flames];
            FloorBox _safe;
            // The band before the one squad, as far as there is ground.
            (GeneralVolleyCall Of, (Vector3 Middle, float Long) Ground) _along;
            SpriteRenderer _standard;
            int _volleys;
            float _fell = -100;

            public GeneralCamp(WorldView view) : base(view, GeneralId, VolleyId) { }

            public override Color Edge => new Color(1f, 0.6f, 0.3f);
            public override bool Last(BossBeat beat) => beat.Id == "aimc";
            // The picture clears as the arrows come down: the light is theirs.
            public override float Dark => _arrows.Count > 0 ? 0.01f : base.Dark;
            public override bool Own(BossBeat beat) => beat.Id.StartsWith("aim", System.StringComparison.Ordinal);

            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "generalcamp", Style = LetterStyle.Serif, MarginX = 26, MarginY = 18, Picture = GeneralCampArt.Name, Comes = new[] { 0, 0.14f, 0.28f, 0.42f, 0.55f },
                Band = false, Up = 0.5f, High = 0.34f, Drift = 0.15f, Sounds = Sound.GhostVolley, SoundsAt = 3,
            };

            protected override void Begins()
            {
                Clear();
                (_volleys, _fell) = (0, -100);
            }

            // The standard comes down, and its ash and sparks all over the picture.
            protected override void Ends(bool whole)
            {
                if (!whole) return;
                _fell = Time.time;
                View.Later(0.3f, () => View.Hear(Sound.BannerFall, Middle + StandardAt, 0.9f));
                if (!Feel.Bits) return;
                for (int i = 0; i < 90; i++)
                {
                    bool spark = i % 3 != 0;
                    var color = spark ? i % 2 == 0 ? new Color(1f, 0.72f, 0.3f) : new Color(0.95f, 0.4f, 0.18f) : new Color(0.42f, 0.14f, 0.18f);
                    var bit = Renderer(View._root.transform, "Ash", Shapes.Square, color);
                    bit.transform.localPosition = Middle + new Vector3(UnityEngine.Random.Range(-14f, 14f), UnityEngine.Random.Range(-3f, 13f), 0);
                    float size = (spark ? 1 : UnityEngine.Random.Range(2, 4)) / (float)Sprites.PixelsPerUnit;
                    bit.transform.localScale = new Vector3(size, size, 1);
                    bit.sortingOrder = FxOverOrder + 2;
                    View._bits.Add(new Bit
                    {
                        Renderer = bit, Color = color, Velocity = new Vector3(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-0.5f, 1.5f), 0), Drag = 0.8f, Fall = new Vector3(0.3f, -2.4f, 0),
                        Sway = 1.2f, Phase = UnityEngine.Random.value * 6, Life = UnityEngine.Random.Range(1f, 2.1f), LateFade = true,
                    });
                }
            }

            static System.Func<Sprite> FlameOf(int frame) => () => Sprites.Centered($"fx/generalcamp/flame{frame}", () => GeneralCampArt.Flame(frame));
            static System.Func<Sprite> StuckOf(int frame, int variant) => () => Sprites.Centered($"fx/generalcamp/stuck{frame}{variant}", () => GeneralCampArt.Stuck(frame, variant));
            static System.Func<Sprite> StandardOf(int frame) => () => Sprites.Centered($"fx/generalcamp/standard{frame}", () => GeneralCampArt.Standard(frame));
            static Sprite Shaft() => Sprites.Centered("fx/generalcamp/shaft", GeneralCampArt.Shaft);
            // Behind him on the field itself, and under whoever walks there.
            static Vector3 StandardAt => new Vector3(0, 9.6f, 0);

            protected override void Plan()
            {
                LongGround("generalcamp", GeneralCampArt.Floor);
                var night = GeneralCampArt.Night;
                LongRound("generalcamp", new Color(night.R / 255f, night.G / 255f, night.B / 255f), 0.96f);
                float px = Sprites.PixelsPerUnit, wide = GeneralCampArt.TentsWidth / px, high = GeneralCampArt.TentsHeight / px, wreck = GeneralCampArt.WreckWidth / px;
                foreach (int way in new[] { 1, -1 })
                {
                    foreach (float far in new[] { 0.5f, 1.5f })
                        Piece("Burning tents", () => Sprites.Centered("fx/generalcamp/tents", GeneralCampArt.Tents), new Vector3(-way * wide * far, Tall - 0.4f + high / 2, 0), RoundOrder + 1, flip: way < 0 == far < 1);
                    int which = way > 0 ? 0 : 1;
                    for (int k = 1; k >= -1; k--)
                    {
                        int one = (which + k + 2) % 2;
                        Piece("Burning wreck", () => Sprites.Centered($"fx/generalcamp/wreck{one}", () => GeneralCampArt.Wreck(one)), new Vector3(-way * (Half + 0.4f + wreck / 2), -1 + 12 * k, 0), RoundOrder + 2, flip: way < 0);
                    }
                }
                for (int f = 0; f < GeneralCampArt.StandardFrames; f++) Ready(StandardOf(f));
                for (int f = 0; f < GeneralCampArt.FlameFrames; f++) Ready(FlameOf(f));
                for (int f = 0; f < GeneralCampArt.StuckFrames; f++)
                    for (int v = 0; v < 2; v++) Ready(StuckOf(f, v));
                Ready(Shaft);
            }

            void Clear()
            {
                foreach (var arrow in _arrows) Spare(arrow.Renderer);
                _arrows.Clear();
            }

            void Spare(SpriteRenderer renderer)
            {
                renderer.enabled = false;
                _spare.Push(renderer);
            }

            // One squad's arrows on their way, and behind it the camp going up: each comes down somewhere on its own mark, so
            // that none ever lies where it is safe.
            void Shoots(GeneralVolleyCall call)
            {
                var over = new Vector3(-call.Off.y, call.Off.x, 0);
                void One(Vector3 to, bool fire)
                {
                    if (!View.OnGround(to, 0.2f)) return;
                    var renderer = _spare.Count > 0 ? _spare.Pop() : Renderer(View._root.transform, "Fire arrow", null, Color.white);
                    renderer.enabled = false;
                    float late = UnityEngine.Random.Range(-0.02f, 0.1f), lands = call.Lands + late;
                    var bow = call.Near + call.Off * 0.8f + over * Mathf.Clamp(Vector3.Dot(to - call.Near, over) + UnityEngine.Random.Range(-1f, 1f), -8, 8);
                    _arrows.Add(new Arrow
                    {
                        Renderer = renderer, From = bow, To = to, Lands = lands, Leaves = lands - UnityEngine.Random.Range(0.36f, 0.44f), Out = lands + 0.22f + 0.4f * Mathf.Clamp01((to - call.Near).magnitude / 24) + UnityEngine.Random.Range(0, 0.14f), Fire = fire,
                        Tall = UnityEngine.Random.Range(13, 28) / 20f,
                        Variant = UnityEngine.Random.Range(0, 2),
                    });
                }
                const float Every = 1.9f;
                for (float x = -32.3f; x <= 32.3f; x += Every)
                {
                    for (float y = 0.7f; y < 30; y += Every)
                        One(call.Far - call.Off * (y + UnityEngine.Random.Range(-0.3f, 0.6f)) + over * (x + UnityEngine.Random.Range(-0.7f, 0.7f)), false);
                    for (float y = 0.9f; y < 6; y += Every * 1.2f)
                        One(call.Near + call.Off * (y + UnityEngine.Random.Range(-0.2f, 0.6f)) + over * (x + UnityEngine.Random.Range(-0.7f, 0.7f)), true);
                }
            }

            // The marks of one call come down: the standard burns on.
            public void Falls() => _volleys++;

            // The four squads: at ease at the four sides, and those that are called at the front of their own mark, drawing.
            public int DrawArchers(int men)
            {
                if (Shown <= 0.05f) return men;
                float now = Time.time;
                for (int side = 0; side < 4; side++)
                {
                    var off = side == 0 ? Vector3.up : side == 1 ? Vector3.left : side == 2 ? Vector3.down : Vector3.right;
                    bool called = false;
                    foreach (var call in View._volleyCalls) called |= Vector3.Dot(call.Off, off) > 0.7f && now < call.Lands + 0.4f;
                    if (called) continue;
                    // Before the first volley a fire is lit at each bow, one after another round the field.
                    if (_volleys == 0)
                        for (int i = 0; i < 7; i++)
                        {
                            float lit = Since - 0.15f - 0.035f * (side * 7 + i);
                            if (lit <= 0) continue;
                            var row = new Vector3(-off.y, off.x, 0);
                            View.Sign(FlameOf(((int)(now / 0.11f) + i) % GeneralCampArt.FlameFrames)(), Middle + off * (off.y != 0 ? 9.7f + Longer : 9.7f) + row * ((i - 3) * 1.35f) + new Vector3(0, 0.5f, 0), new Color(1, 1, 1, Mathf.Min(1, lit / 0.1f) * Shown), GhostStrikeOrder + 1, 0, lit < 0.12f ? 1 : 0.6f);
                        }
                    var over = new Vector3(-off.y, off.x, 0);
                    for (int i = 0; i < 7; i++)
                        men = View.DrawGhost(Middle + off * (off.y != 0 ? 10.3f + Longer : 10.3f) + over * ((i - 3) * 1.35f), SectorOf(new Vec2(-off.x, -off.y)), i == 3 ? (int)(now / 0.4f) % 2 == 0 ? GhostSoldierArt.Pose.ColoursA : GhostSoldierArt.Pose.ColoursB : GhostSoldierArt.Pose.StepA, 0.62f * Shown, men);
                }
                foreach (var call in View._volleyCalls)
                {
                    if (now > call.Lands + 0.4f) continue;
                    var over = new Vector3(-call.Off.y, call.Off.x, 0);
                    float u = Mathf.Clamp01((now - call.Born) / 0.35f), alpha = Mathf.Min(u * 2, 1) * (1 - Mathf.Clamp01((now - call.Lands - 0.15f) / 0.25f));
                    float leaves = call.Lands - 0.4f;
                    var pose = now >= leaves ? GhostSoldierArt.Pose.Loosed : u >= 1 ? GhostSoldierArt.Pose.Drawn : (int)(now / 0.09f) % 2 == 0 ? GhostSoldierArt.Pose.StepA : GhostSoldierArt.Pose.StepB;
                    int faces = SectorOf(new Vec2(-call.Off.x, -call.Off.y));
                    View._ghostsStrike = true;
                    for (int row = 0; row < 2; row++)
                        for (int i = 0; i < 14; i++)
                        {
                            var at = call.Near + call.Off * (0.8f + row * 1.4f + 2.5f * (1 - Smooth(u))) + over * ((i - 6.5f + 0.5f * row) * 1.5f);
                            if (!View.OnGround(at, 1.5f)) continue;
                            men = View.DrawGhost(at, faces, pose, alpha * (row == 0 ? 1 : 0.8f), men);
                        }
                    View._ghostsStrike = false;
                }
                return men;
            }

            protected override void Moves(float strength)
            {
                float now = Time.time;
                if (!Runs && _fell < 0 && _arrows.Count > 0) Clear();
                if (Runs)
                    foreach (var call in View._volleyCalls)
                        if (!call.Shot && now >= call.Lands - 0.5f)
                        {
                            call.Shot = true;
                            if (now < call.Lands) Shoots(call);
                        }
                for (int i = _arrows.Count - 1; i >= 0; i--)
                {
                    var arrow = _arrows[i];
                    if (now >= arrow.Out)
                    {
                        Spare(arrow.Renderer);
                        _arrows.RemoveAt(i);
                        continue;
                    }
                    bool down = now >= arrow.Lands;
                    arrow.Renderer.enabled = down || !arrow.Fire && now >= arrow.Leaves;
                    if (!arrow.Renderer.enabled) continue;
                    if (!down)
                    {
                        float u = (now - arrow.Leaves) / (arrow.Lands - arrow.Leaves);
                        const float High = 3.6f;
                        arrow.Renderer.sprite = Shaft();
                        var to = arrow.To + new Vector3(0, 0.3f, 0);
                        arrow.Renderer.transform.localPosition = Vector3.Lerp(arrow.From, to, u) + new Vector3(0, 4 * High * u * (1 - u), 0);
                        var goes = to - arrow.From + new Vector3(0, 4 * High * (1 - 2 * u), 0);
                        arrow.Renderer.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(goes.y, goes.x) * Mathf.Rad2Deg);
                        arrow.Renderer.transform.localScale = Vector3.one;
                        arrow.Renderer.sortingOrder = FxOverOrder + 2;
                        arrow.Renderer.color = Color.white;
                        continue;
                    }
                    int frame = (int)(now / 0.09f + i);
                    arrow.Renderer.sprite = arrow.Fire ? FlameOf(frame % GeneralCampArt.FlameFrames)() : StuckOf(frame % GeneralCampArt.StuckFrames, arrow.Variant)();
                    // No two the same height, and each lower as it goes out.
                    float tall = arrow.Tall * (0.55f + 0.45f * Mathf.Clamp01((arrow.Out - now) / 0.35f));
                    arrow.Renderer.transform.localScale = new Vector3(1, tall, 1);
                    arrow.Renderer.transform.localPosition = arrow.To + new Vector3(0, (arrow.Fire ? 0.8f : 0.55f) * tall, 0);
                    arrow.Renderer.transform.localRotation = Quaternion.identity;
                    arrow.Renderer.sortingOrder = DarkOrder + 11;
                    arrow.Renderer.color = new Color(1, 1, 1, Mathf.Clamp01((arrow.Out - now) / 0.18f));
                }
                DrawSafe(now);
                DrawFires(now, strength);
            }

            // The ground the next volley goes over: a band before the one squad, the corner between two.
            const float SafeStays = 0.55f;

            void DrawSafe(float now)
            {
                GeneralVolleyCall one = null, two = null, last = null;
                foreach (var call in View._volleyCalls)
                {
                    if (call.Lands < now)
                    {
                        // Its edges stay while the fire beside it burns, until the next is called.
                        if (now < call.Lands + SafeStays && (last == null || call.Lands > last.Lands)) last = call;
                        continue;
                    }
                    if (one == null || call.Lands < one.Lands - 0.1f) (one, two) = (call, null);
                    else if (Mathf.Abs(call.Lands - one.Lands) <= 0.1f) two = call;
                }
                float stays = 1;
                if (one == null && last != null)
                {
                    one = last;
                    stays = Mathf.Clamp01((last.Lands + SafeStays - now) / 0.2f);
                    foreach (var call in View._volleyCalls) if (call != one && Mathf.Abs(call.Lands - one.Lands) <= 0.1f) two = call;
                }
                if (one == null || !Runs)
                {
                    _safe?.Hide();
                    return;
                }
                _safe ??= new FloorBox(View, "Archers' feet", GeneralRims);
                float wide = Vector3.Dot(one.Near - one.Far, one.Off), shown = Mathf.Clamp01((now - one.Born) / 0.08f) * stays, beats = Settings.ReduceMotion ? 0 : 0.06f * Mathf.Sin(now * 15);
                Color fill = new Color(0.4f, 0.86f, 1f, (now < one.Lands ? 0.26f + beats : 0.1f) * shown), rim = new Color(0.62f, 0.97f, 1f, shown);
                float Reach(GeneralVolleyCall call) => Vector3.Dot((call.Near + call.Far) / 2 - Middle, call.Off);
                if (two == null)
                {
                    var over = new Vector3(-one.Off.y, one.Off.x, 0);
                    if (_along.Of != one) _along = (one, View.GroundAlong(Middle + one.Off * Reach(one), over));
                    if (_along.Ground.Long <= 0) _safe.Hide();
                    else _safe.Lay(_along.Ground.Middle, over, _along.Ground.Long, wide, fill, rim, false);
                }
                else _safe.Lay(Middle + one.Off * Reach(one) + two.Off * Reach(two), one.Off, wide, wide, fill, rim, true);
            }

            void DrawFires(float now, float strength)
            {
                if (_standard == null)
                {
                    if (strength <= 0) return;
                    _standard = Renderer(View._root.transform, "Great standard", null, Color.clear);
                    _standard.sortingOrder = 48;
                    for (int i = 0; i < Flames; i++)
                    {
                        _flames[i] = Renderer(View._root.transform, "Camp fire", null, Color.clear);
                        _flames[i].sortingOrder = RoundOrder + 3;
                    }
                }
                _standard.enabled = strength > 0;
                foreach (var flame in _flames) flame.enabled = strength > 0;
                if (strength <= 0) return;
                float fell = _fell > 0 ? Mathf.Clamp01((now - _fell) / 0.45f) : 0;
                // Down the pole into its own fire.
                _standard.sprite = StandardOf(fell >= 1 ? GeneralCampArt.StandardFrames - 1 : Mathf.Min(_volleys, GeneralCampArt.StandardFrames - 2))();
                _standard.transform.localPosition = Middle + StandardAt + new Vector3(0, fell < 1 ? -3.4f * fell * fell : 0, 0);
                _standard.transform.localScale = new Vector3(1, fell < 1 ? 1 - 0.55f * fell * fell : 1, 1);
                _standard.color = new Color(1, 1, 1, strength);
                for (int i = 0; i < Flames; i++)
                {
                    float turn = (i + 0.35f) * 2 * Mathf.PI / Flames, far = 12.6f + 0.6f * (i % 3);
                    _flames[i].sprite = FlameOf(((Settings.ReduceMotion ? 0 : (int)(now / 0.11f)) + i) % GeneralCampArt.FlameFrames)();
                    _flames[i].transform.localPosition = Middle + new Vector3(Mathf.Cos(turn) * far, Mathf.Sin(turn) * (far * 0.92f + Longer), 0);
                    _flames[i].color = new Color(1, 1, 1, 0.95f * strength);
                }
            }
        }
    }
}
