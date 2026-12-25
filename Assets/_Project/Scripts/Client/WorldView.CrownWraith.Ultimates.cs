using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The crown wraith's two finishers (what every finisher's place does alike is WorldView.Ultimate.cs, the rules
    // World.CrownWraith.Ultimates.cs). One hall twice: as it was on the last night, every candle lit and the court going
    // round in it, and as it is, its roof gone and the storm in it. In both the crown shows where one is spared. ----
    sealed partial class WorldView
    {
        partial void CrownWraithUltimates(UltimateBook book)
        {
            book.Add(new CrownBallroom(this));
            book.Add(new CrownStorm(this));
        }

        static readonly Color HallGold = new Color(1f, 0.83f, 0.35f), HallPale = new Color(1f, 0.97f, 0.8f), StormPale = new Color(0.86f, 0.94f, 1f);
        static Color HallFaint(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
        static Color HallColor(Rgba c) => new Color(c.R / 255f, c.G / 255f, c.B / 255f);

        // Three marks running from the player's own feet toward where they are spared, for a screen too narrow to hold that place.
        sealed class CrownGuide
        {
            const int Count = 3;
            readonly SpriteRenderer[] _bars = new SpriteRenderer[Count * 2];
            readonly WorldView _view;

            public CrownGuide(WorldView view, int order)
            {
                _view = view;
                for (int i = 0; i < _bars.Length; i++)
                {
                    _bars[i] = Renderer(view._root.transform, "Crown guide", Shapes.Square, Color.clear);
                    _bars[i].sortingOrder = order;
                    _bars[i].enabled = false;
                }
            }

            // Which way (a unit), how far there is still to go, and how strongly.
            public void Lay(Vector3 way, float left, Color color, float alpha)
            {
                var from = _view._self.Root.localPosition;
                float angle = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg, px = 1f / Sprites.PixelsPerUnit;
                for (int i = 0; i < Count; i++)
                {
                    float far = 1.3f + 0.6f * i, lit = Settings.ReduceMotion ? 0.8f : 0.35f + 0.65f * Mathf.Max(0, Mathf.Cos(Time.time * 9 - i * 1.3f));
                    for (int side = 0; side < 2; side++)
                    {
                        var bar = _bars[i * 2 + side];
                        float up = side == 0 ? 1 : -1;
                        bar.enabled = left > far - 0.6f && alpha > 0.01f;
                        bar.transform.localPosition = from + way * (far - 0.16f) + new Vector3(-way.y, way.x, 0) * (0.17f * up);
                        bar.transform.localRotation = Quaternion.Euler(0, 0, angle - 45 * up);
                        bar.transform.localScale = new Vector3(8 * px, 3 * px, 1);
                        bar.color = HallFaint(color, alpha * lit);
                    }
                }
            }

            public void Hide()
            {
                foreach (var bar in _bars) bar.enabled = false;
            }
        }

        // What the two halls do alike: the hall is wider than the shared floor and shore reach, and a blow over nearly all
        // of it is drawn as four quarters about a point.
        abstract class CrownHall : UltimateScene
        {
            protected CrownGuide Guide;

            protected CrownHall(WorldView view, string attack) : base(view, "crown_wraith", attack) { }

            // The arena is 27 tiles square.
            protected override float Half => 13;

            protected void LongGround(string key, System.Func<int, int, PixelImage> floor)
            {
                for (int y = -2; y <= 2; y++)
                    for (int x = -2; x <= 2; x++)
                    {
                        int cx = x, cy = y;
                        Piece(key + " ground", () => Sprites.Centered($"fx/{key}/{cx}_{cy}", () => floor(cx, cy)), new Vector3(cx * ChunkTiles, -cy * ChunkTiles, 0), GroundOrder);
                    }
            }

            protected void LongRound(string key, Color color, float alpha)
            {
                for (int side = 0; side < 4; side++)
                {
                    var outward = side == 0 ? Vector3.up : side == 1 ? Vector3.left : side == 2 ? Vector3.down : Vector3.right;
                    for (int k = -2; k <= 2; k++)
                        Piece(key + " shore", () => Sprites.Centered("fx/ultimate/shore", UltimateArt.Shore), outward * (Half + ShoreTiles / 2) + new Vector3(outward.y, -outward.x, 0) * (k * ChunkTiles),
                            RoundOrder, alpha, tint: color, turn: side * 90);
                    Piece(key, () => Shapes.Square, outward * (Half + ShoreTiles + 20), RoundOrder, alpha, tint: color, scale: outward.x != 0 ? new Vector3(40, 2 * (Half + ShoreTiles), 1) : new Vector3(100, 40, 1));
                }
            }

            protected SpriteRenderer Made(string name, Sprite sprite, int order)
            {
                var made = Renderer(View._root.transform, name, sprite, Color.clear);
                made.sortingOrder = order;
                return made;
            }

            // Corners of the quarters, up right first and round.
            static readonly Vector2[] Corners = { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            protected static System.Func<Sprite> Quarter(string key, int quarter, System.Func<int, PixelImage> draw) => () => Sprites.Get($"fx/{key}/{quarter}", () => draw(quarter), Corners[quarter]);

            // A blow over the hall, going: about a point, turned so, whole at first and thrown on round as it fades.
            protected sealed class Blow
            {
                public SpriteRenderer[] Quarters;
                public Vector3 At;
                public float Comes, Turn, Spin, Life;
            }
            readonly List<Blow> _blows = new List<Blow>();

            protected void Strike(System.Func<Sprite>[] quarters, Vector3 at, float turn, float spin, float life)
            {
                var blow = new Blow { Quarters = new SpriteRenderer[4], At = at, Comes = Time.time, Turn = turn, Spin = spin, Life = life };
                for (int i = 0; i < 4; i++) blow.Quarters[i] = Made("Crown blow", quarters[i](), GroundOrder + 14);
                _blows.Add(blow);
                DrawBlow(blow, 1);
            }

            static void DrawBlow(Blow blow, float strength)
            {
                float u = Mathf.Clamp01((Time.time - blow.Comes) / blow.Life);
                foreach (var quarter in blow.Quarters)
                {
                    quarter.transform.localPosition = blow.At;
                    quarter.transform.localRotation = Quaternion.Euler(0, 0, blow.Turn + (Settings.ReduceMotion ? 0 : blow.Spin * u));
                    quarter.color = new Color(1, 1, 1, strength * (u < 0.25f ? 1 : Mathf.Pow(1 - (u - 0.25f) / 0.75f, 1.6f)));
                }
            }

            protected void MoveBlows(float strength)
            {
                for (int i = _blows.Count - 1; i >= 0; i--)
                {
                    var blow = _blows[i];
                    if (Time.time - blow.Comes < blow.Life && strength > 0)
                    {
                        DrawBlow(blow, strength);
                        continue;
                    }
                    foreach (var quarter in blow.Quarters) Object.Destroy(quarter.gameObject);
                    _blows.RemoveAt(i);
                }
            }

            // The marks of one way of its beats that are still to land, the next to land first, and how long until each does.
            readonly List<(HazardState State, float Left, float Since)> _told = new List<(HazardState, float, float)>();
            protected List<(HazardState State, float Left, float Since)> Told(string way)
            {
                _told.Clear();
                foreach (var view in View._client.Hazards())
                    if (View.SceneOf(view.State) == this && View.BeatOf(view.State) is BossBeat beat && CrownWraithArt.WayOf(beat.Id) == way)
                        _told.Add((view.State, (1 - view.Progress) * view.State.Duration / World.TicksPerSecond, view.Progress * view.State.Duration / World.TicksPerSecond));
                _told.Sort((a, b) => a.Left.CompareTo(b.Left));
                return _told;
            }

            // Bits of light in the air of it, one every so often.
            float _rose;
            protected bool Every(float seconds)
            {
                if (Time.time - _rose < seconds) return false;
                _rose = Time.time;
                return true;
            }
        }

        // The last night of the drowned king's court: the floor polished and gold let into it, every candle lit, the court
        // dancing round in it with itself upside down under its feet. All of the floor is swept at every step but the piece
        // the pair under the crown is on, and that is lit. At its end the candles go out, one after another.
        sealed class CrownBallroom : CrownHall
        {
            // How much of the way round is spared at each bar (the sheet's widths, from 360).
            static readonly int[] Gaps = { 55, 44, 36 };
            // Between one candle going out and the next. They stand bright while the hall goes from round them, so that it is
            // seen that they go one by one.
            const float Snuffs = 0.042f, Lingers = 5;

            readonly SpriteRenderer[] _spare = new SpriteRenderer[2];
            readonly List<SpriteRenderer> _under = new List<SpriteRenderer>();
            // The lamps over the floor, seen only upside down in it.
            readonly SpriteRenderer[] _drowned = new SpriteRenderer[8];
            readonly List<(SpriteRenderer Renderer, Vector3 At, bool Lamp)> _lights = new List<(SpriteRenderer, Vector3, bool)>();
            float _outAt = -100, _way;
            int _snuffed;

            public CrownBallroom(WorldView view) : base(view, "procession") { }

            public override Color Edge => HallGold;
            public override int Song => 1;
            public override bool Last(BossBeat beat) => beat.Id == "waltz8";
            public override bool Own(BossBeat beat) => CrownWraithArt.WayOf(beat.Id) is "waltz" or "core" or "rim";

            // In the time of a waltz: a long and two short, then the light across it.
            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "crownballroom", Style = LetterStyle.Serif, MarginX = 26, MarginY = 15, Picture = CrownBallroomArt.Name, Comes = new[] { 0, 0.08f, 0.26f, 0.36f, 0.46f }, Drift = 0.35f,
                Back = new Color(0.17f, 0.03f, 0.07f, 0.94f), Line = HallGold, Streak = HallFaint(HallGold, 0.2f), StreakToo = new Color(0.62f, 0.12f, 0.2f, 0.4f), Sounds = Sound.CrownTurns, SoundsAt = 1,
            };

            protected override void Begins()
            {
                _outAt = -100;
                _snuffed = 0;
            }

            protected override void Ends(bool whole)
            {
                if (!whole) return;
                _outAt = Time.time;
                View.Hear(Sound.CrownLeaves, Middle, 0.9f);
            }

            static System.Func<Sprite> StandOf(int frame) => () => Sprites.Centered($"fx/crownhall/stand{frame}", () => CrownBallroomArt.Stand(frame));
            static System.Func<Sprite> LampOf(int frame) => () => Sprites.Centered($"fx/crownhall/lamp{frame}", () => CrownBallroomArt.Lamp(frame));
            static System.Func<Sprite> SpareOf(int gap) => () => Sprites.Get($"fx/crownhall/spare{gap}", () => CrownBallroomArt.Spare(gap), new Vector2(0, 0.5f));
            static System.Func<Sprite>[] SweepOf(int gap)
            {
                var quarters = new System.Func<Sprite>[4];
                // The left half of it is the same however much is spared.
                for (int i = 0; i < 4; i++)
                {
                    int own = i == 1 || i == 2 ? 0 : gap;
                    quarters[i] = Quarter($"crownhall/sweep{own}", i, q => CrownBallroomArt.Sweep(own, q));
                }
                return quarters;
            }
            static int GapOf(HazardState hazard)
            {
                float gap = 360 - hazard.Width;
                int best = Gaps[0];
                foreach (int one in Gaps) if (Mathf.Abs(one - gap) < Mathf.Abs(best - gap)) best = one;
                return best;
            }

            protected override void Plan()
            {
                LongGround("crownhall", CrownBallroomArt.Floor);
                LongRound("crownhall", HallColor(CrownBallroomArt.Beyond), 0.94f);
                float px = Sprites.PixelsPerUnit, wide = CrownBallroomArt.WallWidth / px, high = CrownBallroomArt.WallHeight / px;
                for (int i = -5; i <= 5; i++)
                {
                    int kind = i & 1;
                    Piece("Hall wall", () => Sprites.Centered($"fx/crownhall/wall{kind}", () => CrownBallroomArt.Wall(kind)), new Vector3(i * wide, Half + 0.3f + high / 2, 0), RoundOrder + 1);
                }
                for (int i = 0; i < 3; i++)
                {
                    int frame = i;
                    Ready(StandOf(frame));
                    Ready(LampOf(frame));
                }
                foreach (int gap in Gaps)
                {
                    Ready(SpareOf(gap));
                    foreach (var quarter in SweepOf(gap)) Ready(quarter);
                }
            }

            void Light()
            {
                float rim = Half + 1.1f;
                // Round the hall, so that they go out one after another round it.
                foreach (var (x, y, lamp) in new[]
                {
                    (0f, Half + 3.9f, true), (8.6f, Half + 3.5f, true), (rim, 9f, false), (rim + 2.4f, 4.4f, true), (rim, 0f, false), (rim, -6f, false), (rim, -12f, false),
                    (8f, -rim - 0.6f, false), (3f, -rim - 0.6f, false), (-3f, -rim - 0.6f, false), (-8f, -rim - 0.6f, false),
                    (-rim, -12f, false), (-rim, -6f, false), (-rim, 0f, false), (-rim - 2.4f, 4.4f, true), (-rim, 9f, false), (-8.6f, Half + 3.5f, true),
                })
                    _lights.Add((Made("Hall light", (lamp ? LampOf(0) : StandOf(0))(), RoundOrder + (lamp ? 3 : 2)), new Vector3(x, y, 0), lamp));
                for (int i = 0; i < _drowned.Length; i++) _drowned[i] = Made("Hall lamp below", LampOf(0)(), GroundOrder + 1);
                for (int i = 0; i < _spare.Length; i++) _spare[i] = Made("Hall spared", SpareOf(Gaps[0])(), DarkOrder + 11);
                Guide = new CrownGuide(View, DarkOrder + 14);
            }

            // A step of the dance lands over the floor.
            public void Steps(HazardState hazard, BossBeat beat)
            {
                int gap = GapOf(hazard);
                float turn = hazard.Direction.Angle * Mathf.Rad2Deg + 180, round = Mathf.DeltaAngle(_way, turn);
                _way = turn;
                bool first = beat.Id is "waltz" or "waltz4" or "waltz7";
                float spin = Mathf.Abs(round) > 1 && Mathf.Abs(round) < 90 ? Mathf.Sign(round) : 1;
                Strike(SweepOf(gap), Middle, turn, spin * (first ? 9 : 5), first ? 0.5f : 0.36f);
                if (!Feel.Bits) return;
                // Who swept it, all along the way they came, and the gold off their skirts.
                foreach (var look in View._dancers.Values)
                {
                    if (look.Lit || look.Picture == null) continue;
                    var from = look.Shown - Middle;
                    for (int k = 1; k <= 3; k++) View.DancerGhost(look.Picture, Middle + Quaternion.Euler(0, 0, -spin * 13 * k) * from, look.Left, 0.3f - 0.05f * k);
                }
                for (int i = 0; i < (first ? 16 : 9); i++)
                {
                    float at = turn + gap / 2f + 8 + Random.value * (344 - gap), far = Random.Range(3f, Half);
                    var outward = Quaternion.Euler(0, 0, at) * Vector3.right;
                    View.Chips(Middle + outward * far, Quaternion.Euler(0, 0, 90 * spin) * outward, FxRamp.Gold, 1, 34, 30);
                }
            }

            protected override void Moves(float strength)
            {
                float now = Time.time;
                bool still = Settings.ReduceMotion;
                if (_lights.Count == 0)
                {
                    if (strength <= 0) return;
                    Light();
                }
                MoveBlows(strength);
                float bright = _outAt > 0 ? Mathf.Min(1, strength * Lingers) : strength;
                for (int i = 0; i < _lights.Count; i++)
                {
                    var (light, at, lamp) = _lights[i];
                    light.enabled = strength > 0;
                    if (strength <= 0) continue;
                    bool gone = _outAt > 0 && now - _outAt > i * Snuffs * (still ? 0 : 1);
                    int frame = gone ? 2 : still ? 0 : Mathf.FloorToInt(now * 6 + i * 0.7f) & 1;
                    light.sprite = (lamp ? LampOf(frame) : StandOf(frame))();
                    light.transform.localPosition = Middle + at + (lamp && !still ? new Vector3(0.05f * Mathf.Sin(now * 1.3f + i), 0, 0) : Vector3.zero);
                    light.color = gone ? new Color(0.6f, 0.55f, 0.6f, bright) : new Color(1, 1, 1, bright);
                    if (!gone || i < _snuffed) continue;
                    _snuffed = i + 1;
                    if (!still && Feel.Bits) Smoke(Middle + at + new Vector3(0, 0.8f, 0));
                }
                for (int i = 0; i < _drowned.Length; i++)
                {
                    _drowned[i].enabled = strength > 0;
                    if (strength <= 0) continue;
                    // Four within the round of the dance, and one outside it past each.
                    float side = (i & 1) == 0 ? -1 : 1, up = (i & 2) == 0 ? -1 : 1, sway = still ? 0 : 0.08f * Mathf.Sin(now * 1.7f + i * 2);
                    bool gone = _outAt > 0 && now - _outAt > i * 2 * Snuffs * (still ? 0 : 1);
                    _drowned[i].sprite = LampOf(gone ? 2 : still ? 0 : Mathf.FloorToInt(now * 5 + i * 0.6f) & 1)();
                    _drowned[i].flipY = true;
                    _drowned[i].transform.localPosition = Middle + new Vector3(side * (i < 4 ? 0.5f : 1.5f) * CrownBallroomArt.LampsApart + sway, up * 0.5f * CrownBallroomArt.LampsApart, 0);
                    _drowned[i].color = new Color(1, 0.94f, 0.82f, gone ? strength * 0.16f : bright * 0.42f);
                }
                Thin();
                Reflect(strength);
                Spares(strength);
                if (strength > 0.6f && !still && Feel.Bits && _outAt < 0 && Every(0.11f)) Mote();
            }

            void Smoke(Vector3 at)
            {
                var bit = Made("Hall smoke", Shapes.Square, RoundOrder + 4);
                bit.transform.localPosition = at;
                bit.transform.localScale = new Vector3(3f / 16, 5f / 16, 1);
                View._bits.Add(new Bit { Renderer = bit, Velocity = new Vector3(0, 1.4f, 0), Color = new Color(0.7f, 0.66f, 0.72f, 0.7f), Life = 0.7f, Drag = 1.5f, Scale = bit.transform.localScale, Sway = 0.5f, Phase = at.x });
            }

            // Gold dust let down out of the light of the lamps.
            void Mote()
            {
                var bit = Made("Hall mote", Shapes.Square, GroundOrder + 6);
                bit.transform.localPosition = Middle + new Vector3(Random.Range(-Half, Half), Random.Range(-Half, Half), 0);
                float size = Random.Range(1, 3) / (float)Sprites.PixelsPerUnit;
                bit.transform.localScale = new Vector3(size, size, 1);
                View._bits.Add(new Bit { Renderer = bit, Velocity = new Vector3(0, -Random.Range(0.3f, 0.8f), 0), Color = HallFaint(Random.value < 0.4f ? HallPale : HallGold, 0.65f), Life = 1.8f, Drag = 0.3f, Scale = bit.transform.localScale, Sway = 0.6f, Phase = Random.value * 6 });
            }

            // Its marks are most of the hall and lie over one another: only the next step's is full, the ones after it and
            // the outside, which is struck at every step alike, are thinner, so that the hall is seen through them.
            void Thin()
            {
                var told = Told("waltz");
                int next = told.Count > 0 ? told[0].State.Id : 0;
                foreach (var mark in View._marks.Values)
                {
                    if (mark.Edge == null || View.SceneOf(mark.State) != this || !(View.BeatOf(mark.State) is BossBeat beat)) continue;
                    string way = CrownWraithArt.WayOf(beat.Id);
                    if (way == "waltz") mark.Edge.color = new Color(1, 1, 1, mark.State.Id == next ? 0.86f : 0.34f);
                    else if (way == "rim") mark.Edge.color = new Color(1, 1, 1, 0.5f);
                }
            }

            // The court upside down in the polish under its own feet.
            void Reflect(float strength)
            {
                int used = 0;
                if (strength > 0)
                    foreach (var look in View._dancers.Values)
                    {
                        if (look.Picture == null) continue;
                        if (used == _under.Count) _under.Add(Made("Hall reflection", look.Picture, GroundOrder + 3));
                        var under = _under[used++];
                        under.enabled = true;
                        under.sprite = look.Picture;
                        (under.flipX, under.flipY) = (look.Left, true);
                        under.transform.localPosition = look.Shown + new Vector3(0, -0.1f, 0);
                        under.color = new Color(1, 0.9f, 0.75f, (look.Lit ? 0.42f : 0.26f) * strength);
                    }
                for (int i = used; i < _under.Count; i++) _under[i].enabled = false;
            }

            // Where the pair under the crown is as the next step lands, and fainter where it is for the one after.
            void Spares(float strength)
            {
                var told = Told("waltz");
                for (int i = 0; i < _spare.Length; i++)
                {
                    bool on = i < told.Count && Runs && strength > 0;
                    _spare[i].enabled = on;
                    if (!on) continue;
                    var (state, left, since) = told[i];
                    float beat = Settings.ReduceMotion ? 0.5f : 0.5f + 0.5f * Mathf.Sin(Time.time * 9), near = Mathf.Clamp01(1 - left / 0.4f);
                    _spare[i].sprite = SpareOf(GapOf(state))();
                    _spare[i].transform.localPosition = At3(state.Position);
                    _spare[i].transform.localRotation = Quaternion.Euler(0, 0, state.Direction.Angle * Mathf.Rad2Deg + 180);
                    _spare[i].color = new Color(1, 1, 1, strength * Mathf.Clamp01(since / 0.15f) * (i > 0 ? 0.3f : 0.72f + 0.12f * beat + 0.16f * near));
                }
                if (told.Count == 0 || !Runs || strength <= 0)
                {
                    Guide.Hide();
                    return;
                }
                var mark = told[0].State;
                var way = At3(mark.Direction) * -1;
                var from = View._self.Root.localPosition - At3(mark.Position);
                float r = from.magnitude;
                if (r > 3.3f && r < 8.1f && (from.x * way.x + from.y * way.y) / r > Mathf.Cos((GapOf(mark) / 2f - 4) * Mathf.Deg2Rad)) Guide.Hide();
                else
                {
                    var toward = way * World.WaltzOut - from;
                    Guide.Lay(toward.normalized, toward.magnitude + 0.6f, HallPale, Mathf.Clamp01(told[0].Since / 0.2f));
                }
            }
        }

        // The same hall as it is: the roof gone, rain on what is left of the floor, and the court seen only as lightning
        // shows it. Each brand let fall on a head stays burnt where it fell with its number, and a current runs between them
        // the way the storm is going to; from the last of them it closes on all of the hall but its own eye. At its end that eye
        // opens over all of it, and there is a sky.
        sealed class CrownStorm : CrownHall
        {
            const int Drops = 46, Beads = 6;
            const float SkyOpens = 0.55f, SkyStays = 1.15f, SkySeconds = 1.75f;
            // The eye's width either way at the first and the second (the sheet's, tiles).
            static readonly float[] Eyes = { 2.6f, 2f };

            readonly List<(Vector3 At, float Since)> _brands = new List<(Vector3, float)>();
            readonly SpriteRenderer[] _marks = new SpriteRenderer[3];
            readonly SpriteRenderer[] _beads = new SpriteRenderer[2 * Beads], _drops = new SpriteRenderer[Drops];
            readonly SpriteRenderer[] _clouds = new SpriteRenderer[6];
            SpriteRenderer _light, _eye, _sky;
            float _flash, _nextFlash, _skyAt = -100;
            bool _onward;

            public CrownStorm(WorldView view) : base(view, "storm_brand") { }

            public override Color Edge => new Color(0.7f, 0.84f, 1f);
            public override int Song => 2;
            public override bool Last(BossBeat beat) => beat.Id == "eye2";
            public override bool Own(BossBeat beat) => CrownWraithArt.WayOf(beat.Id) == "eye";

            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "crownstorm", Style = LetterStyle.Brush, MarginX = 24, MarginY = 17, Picture = CrownStormArt.Name, Comes = new[] { 0, 0.09f, 0.21f, 0.33f, 0.45f }, Drift = 0.5f,
                Back = new Color(0.03f, 0.05f, 0.13f, 0.95f), Line = StormPale, Streak = HallFaint(StormPale, 0.26f), StreakToo = new Color(0.4f, 0.55f, 0.95f, 0.25f), Sounds = Sound.Thunder, SoundsAt = 1,
            };

            // How much of the court is seen: barely, but in a flash.
            public float DancersSeen { get; private set; } = 1;

            protected override void Begins()
            {
                _brands.Clear();
                _skyAt = -100;
                _onward = false;
                _nextFlash = Time.time + 1.2f;
            }

            protected override void Ends(bool whole)
            {
                _brands.Clear();
                if (whole) _skyAt = Time.time;
            }

            static System.Func<Sprite> MarkOf(int number) => () => Sprites.Centered($"fx/crownstorm/mark{number}", () => CrownStormArt.Mark(number));
            static System.Func<Sprite> CloudOf(int kind) => () => Sprites.Centered($"fx/crownstorm/cloud{kind}", () => CrownStormArt.Cloud(kind));
            static int Pixels(float tiles) => Mathf.RoundToInt(tiles * Sprites.PixelsPerUnit);
            static System.Func<Sprite> EyeOf(float half) => () => Sprites.Centered($"fx/crownstorm/eye{Pixels(half)}", () => CrownStormArt.Eye(Pixels(half)));
            static System.Func<Sprite> SkyOf => () => Sprites.Centered("fx/crownstorm/sky", CrownStormArt.Sky);
            static System.Func<Sprite>[] CloseOf(float half)
            {
                var quarters = new System.Func<Sprite>[4];
                for (int i = 0; i < 4; i++) quarters[i] = Quarter($"crownstorm/close{Pixels(half)}", i, q => CrownStormArt.Close(Pixels(half), q));
                return quarters;
            }

            protected override void Plan()
            {
                LongGround("crownstorm", CrownStormArt.Floor);
                LongRound("crownstorm", HallColor(CrownStormArt.Beyond), 0.95f);
                float px = Sprites.PixelsPerUnit, wide = CrownBallroomArt.WallWidth / px, high = CrownBallroomArt.WallHeight / px;
                for (int i = -5; i <= 5; i++)
                {
                    int kind = (i + 5) % 6;
                    Piece("Hall ruin", () => Sprites.Centered($"fx/crownstorm/ruin{kind}", () => CrownStormArt.Ruin(kind)), new Vector3(i * wide, Half + 0.3f + high / 2, 0), RoundOrder + 2);
                }
                for (int i = 0; i < 3; i++)
                {
                    int number = i;
                    Ready(MarkOf(number));
                    Ready(CloudOf(number));
                }
                foreach (float eye in Eyes)
                {
                    Ready(EyeOf(eye));
                    foreach (var quarter in CloseOf(eye)) Ready(quarter);
                }
                Ready(SkyOf);
            }

            void Raise()
            {
                _light = Made("Storm light", Shapes.Square, GroundOrder + 1);
                _light.transform.localScale = new Vector3(2 * Half, 2 * Half, 1);
                _eye = Made("Storm eye", EyeOf(Eyes[0])(), DarkOrder + 11);
                _sky = Made("Storm sky", SkyOf(), GroundOrder + 14);
                for (int i = 0; i < _marks.Length; i++) _marks[i] = Made("Storm brand", MarkOf(i)(), GroundOrder + 15);
                for (int i = 0; i < _beads.Length; i++) _beads[i] = Made("Storm current", Shapes.Square, DarkOrder + 12);
                for (int i = 0; i < _drops.Length; i++) _drops[i] = Made("Storm rain", Shapes.Square, GroundOrder + 12);
                for (int i = 0; i < _clouds.Length; i++) _clouds[i] = Made("Storm cloud", CloudOf(i % 3)(), RoundOrder + (i < 4 ? 1 : 3));
                Guide = new CrownGuide(View, DarkOrder + 14);
            }

            // What has landed: a brand is burnt in, a run of the storm shows the court, and its closing leaves nothing of them.
            public void Struck(HazardState hazard, BossBeat beat)
            {
                string way = CrownWraithArt.WayOf(beat.Id);
                _flash = Mathf.Max(_flash, way == "eye" ? 1 : way == "brand" ? 0.85f : 0.7f);
                switch (way)
                {
                    case "brand":
                        if (_brands.Count >= _marks.Length) _brands.Clear();
                        if (_brands.Count == 0) _onward = false;
                        _brands.Add((At3(hazard.Position), Time.time));
                        break;
                    case "fore":
                        _onward = true;
                        break;
                    case "eye":
                    {
                        var at = At3(hazard.Position);
                        float half = Nearest(hazard.Width);
                        Strike(CloseOf(half), at, 0, 14, 0.55f);
                        _brands.Clear();
                        // Struck all over, but not in it.
                        for (int i = 0; i < 6; i++)
                        {
                            var there = at + Quaternion.Euler(0, 0, i * 60 + Random.Range(-18f, 18f)) * new Vector3(Random.Range(half + 2.5f, 10f), 0, 0);
                            if (Mathf.Abs(there.x - Middle.x) > Half - 1 || Mathf.Abs(there.y - Middle.y) > Half - 1) continue;
                            int seed = hazard.Id + i;
                            View.Later(0.03f * i, () => View.AddBossFx(BossFx.CrownRod, there, new BossContext { Ramp = FxRamp.Gold, Size = 2.2f * Sprites.PixelsPerUnit, Seed = seed }));
                        }
                        break;
                    }
                }
            }

            static float Nearest(float half) => Mathf.Abs(half - Eyes[0]) < Mathf.Abs(half - Eyes[1]) ? Eyes[0] : Eyes[1];

            protected override void Moves(float strength)
            {
                if (_light == null)
                {
                    if (strength <= 0) return;
                    Raise();
                }
                float now = Time.time, sky = _skyAt > 0 ? Mathf.Clamp01((now - _skyAt) / SkyOpens) : 0;
                bool still = Settings.ReduceMotion;
                MoveBlows(strength);
                _flash = Mathf.Max(0, _flash - Time.deltaTime * 2.4f);
                if (strength > 0 && now > _nextFlash)
                {
                    // Far off, between the storm's own.
                    _nextFlash = now + Random.Range(0.9f, 1.7f);
                    _flash = Mathf.Max(_flash, 0.5f);
                }
                DancersSeen = Mathf.Lerp(1, still ? 0.7f : 0.16f + 0.84f * Mathf.Clamp01(_flash * 1.6f), strength);
                _light.enabled = strength > 0 && !still;
                _light.transform.localPosition = Middle;
                _light.color = HallFaint(StormPale, 0.13f * _flash * strength);
                Weather(strength, sky, still);
                Brands(strength, still);
                Spared(strength);
                // It outlasts the storm: the wet floor lies still under it a while.
                float since = now - _skyAt;
                _sky.enabled = _skyAt > 0 && since < SkySeconds;
                if (!_sky.enabled) return;
                float open = still ? 1 : 1 - Mathf.Pow(1 - sky, 3);
                _sky.transform.localPosition = Middle;
                _sky.transform.localScale = new Vector3(0.15f + 2.1f * open, 0.15f + 2.1f * open, 1);
                _sky.color = new Color(1, 1, 1, Mathf.Clamp01((SkySeconds - since) / (SkySeconds - SkyStays)));
            }

            void Weather(float strength, float sky, bool still)
            {
                float now = Time.time, px = 1f / Sprites.PixelsPerUnit, span = 2 * Half;
                for (int i = 0; i < _drops.Length; i++)
                {
                    var drop = _drops[i];
                    drop.enabled = strength > 0 && !still && Feel.Bits;
                    if (!drop.enabled) continue;
                    float own = PixelNoise.Value(i, 1, 641), run = now * (1.5f + 0.7f * own) + PixelNoise.Value(i, 2, 641), round = Mathf.Floor(run), down = run - round;
                    float x = PixelNoise.Value(i, (int)round & 255, 643) * span - Half, y = PixelNoise.Value(i, (int)round & 255, 645) * span - Half;
                    // It comes down on a point of the floor, and is a ring of water there for an instant.
                    bool lands = down > 0.72f;
                    drop.transform.localPosition = Middle + (lands ? new Vector3(x, y, 0) : new Vector3(x + (0.72f - down) * 3.2f, y + (0.72f - down) * 14, 0));
                    drop.transform.localRotation = Quaternion.Euler(0, 0, lands ? 0 : -12.9f);
                    drop.transform.localScale = lands ? new Vector3((3 + Mathf.Floor(16 * (down - 0.72f))) * px, px, 1) : new Vector3(px, (9 + 7 * own) * px, 1);
                    drop.color = new Color(0.72f, 0.84f, 1f, strength * (1 - sky) * (lands ? 0.55f * (1 - down) / 0.28f : 0.34f));
                }
                for (int i = 0; i < _clouds.Length; i++)
                {
                    var cloud = _clouds[i];
                    cloud.enabled = strength > 0;
                    float wide = CrownStormArt.CloudWidth * px, turn = still ? 0 : now * 0.7f;
                    // Over the walls, and one down each side.
                    var at = i < 4 ? new Vector3(Mathf.Repeat(i * 9.5f + turn, 38) - 19, Half + 5.1f + 0.5f * (i & 1), 0)
                        : new Vector3((i == 4 ? -1 : 1) * (Half + 1.4f + wide / 2), Mathf.Repeat(i * 11 + turn * (i == 4 ? 1 : -1), 26) - 13, 0);
                    cloud.transform.localPosition = Middle + at + at.normalized * (4 * sky);
                    float lit = 0.72f + 0.28f * _flash;
                    cloud.color = new Color(lit, lit, Mathf.Min(1, lit + 0.08f), strength * 0.95f);
                }
            }

            // The brands with their numbers, and a current of beads running from each to the next one the storm will go to.
            void Brands(float strength, bool still)
            {
                float now = Time.time, px = 1f / Sprites.PixelsPerUnit;
                for (int i = 0; i < _marks.Length; i++)
                {
                    bool on = i < _brands.Count && strength > 0;
                    _marks[i].enabled = on;
                    if (!on) continue;
                    _marks[i].transform.localPosition = _brands[i].At;
                    _marks[i].color = new Color(1, 1, 1, strength * (0.86f + (still ? 0 : 0.14f * Mathf.Sin(now * 11 + i))));
                }
                // On to the last where it is coming back from it already.
                var onward = Told("fore").Count > 0 || _onward;
                for (int i = 0; i < _beads.Length; i++)
                {
                    int link = i / Beads;
                    bool on = link + 1 < _brands.Count && strength > 0 && Runs;
                    _beads[i].enabled = on;
                    if (!on) continue;
                    var from = _brands[onward ? link : link + 1].At;
                    var to = _brands[onward ? link + 1 : link].At;
                    float u = Mathf.Repeat((i % Beads + (still ? 0.5f : now * 5)) / Beads, 1);
                    var way = to - from;
                    _beads[i].transform.localPosition = from + way * u + new Vector3(-way.y, way.x, 0).normalized * (0.16f * ((i & 1) == 0 ? 1 : -1));
                    _beads[i].transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg + ((i & 1) == 0 ? 24 : -24));
                    _beads[i].transform.localScale = new Vector3(9 * px, 2 * px, 1);
                    _beads[i].color = HallFaint(HallPale, 0.9f * strength * Mathf.Clamp01((now - _brands[link + 1].Since) / 0.2f));
                }
            }

            // Its eye, where the storm will not be.
            void Spared(float strength)
            {
                var told = Told("eye");
                bool on = told.Count > 0 && Runs && strength > 0;
                _eye.enabled = on;
                if (!on)
                {
                    Guide.Hide();
                    return;
                }
                var (state, left, since) = told[0];
                float half = Nearest(state.Width), beat = Settings.ReduceMotion ? 0.5f : 0.5f + 0.5f * Mathf.Sin(Time.time * 9), near = Mathf.Clamp01(1 - left / 0.4f), come = Mathf.Clamp01(since / 0.2f);
                _eye.sprite = EyeOf(half)();
                _eye.transform.localPosition = At3(state.Position);
                _eye.transform.localRotation = Quaternion.Euler(0, 0, Settings.ReduceMotion ? 0 : Time.time * 50 % 360);
                _eye.color = new Color(1, 1, 1, strength * come * (0.78f + 0.1f * beat + 0.12f * near));
                var toward = At3(state.Position) - View._self.Root.localPosition;
                if (toward.magnitude > half - 0.5f) Guide.Lay(toward.normalized, toward.magnitude - half + 1.1f, StormPale, come);
                else Guide.Hide();
            }
        }
    }
}
