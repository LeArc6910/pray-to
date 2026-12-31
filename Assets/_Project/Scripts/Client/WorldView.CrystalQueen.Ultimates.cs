using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The crystal queen's two finishers (Docs/Bosses.md 수정 감옥, 왕관의 별자리; what every finisher's place does alike
    // is WorldView.Ultimate.cs, the rules World.CrystalQueen.Ultimates.cs). ----
    sealed partial class WorldView
    {
        partial void CrystalQueenUltimates(UltimateBook book)
        {
            book.Add(new QueenGem(this));
            book.Add(new QueenSky(this));
        }

        // What lies on the floor of them: over the marks, under everyone.
        const int QueenLightOrder = 46;

        // What the fight before left on the floor goes as they begin.
        void ClearQueenFloor()
        {
            foreach (var scar in _scars) Free(scar.Layer);
            _scars.Clear();
        }

        // Whether a crystal stands there.
        bool QueenCrystalAt(Vec2 at)
        {
            foreach (int id in _propSprites.Keys)
                if (_propsKnown.TryGetValue(id, out var prop) && prop.Kind == PropKind.Crystal && Vec2.Distance(prop.At, at) < 0.4f) return true;
            return false;
        }

        // When a mark showed (the view's clock).
        static float ShownAt(HazardState state, float progress) => Time.time - progress * state.Duration / World.TicksPerSecond;

        // The prison: the inside of one great stone, and she in every side of it. Where light has run from crystal to crystal
        // it stays, two threads of it, and is the wall; about to flash it brightens, and those that will not are dark. One
        // whose crystal is broken is gone. At the end the light goes out of them and they fall to dust.
        sealed class QueenGem : UltimateScene
        {
            const float DustSeconds = 0.62f, FaceOut = 8.4f, DarkFor = 1.2f;
            const int Faces = 6, Dusts = 5;

            sealed class Wall
            {
                public Vec2 From, To;
                public float Lit, Blazes, BlazedAt = -100, Struck = -100;
                public bool Broken;
            }

            readonly List<Wall> _walls = new List<Wall>();
            readonly List<(ScenePiece Piece, Vector3 At, float Way)> _spires = new List<(ScenePiece, Vector3, float)>();
            readonly List<Vec2> _knots = new List<Vec2>();
            float _lean;
            readonly List<SpriteRenderer> _lights = new List<SpriteRenderer>(), _faces = new List<SpriteRenderer>();
            float _gone = -1;
            int _dusted;

            public QueenGem(WorldView view) : base(view, CrystalQueenId, "prison") { }

            public override Color Edge => new Color(0.52f, 0.86f, 0.98f);
            protected override float Half => 11.3f;
            public override bool Last(BossBeat beat) => beat.Id == "beyond3";
            public override bool Own(BossBeat beat) => CrystalQueenArt.Plain(beat.Id) is "rim" or "blaze" or "glint";

            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "queengem", Style = LetterStyle.Serif, MarginX = 38, MarginY = 20, Picture = QueenGemArt.Name, Comes = new[] { 0, 0.07f, 0.14f, 0.2f, 0.26f, 0.32f, 0.4f },
                Band = false, High = 0.4f, Up = 0.54f, Drift = 0.12f, Sounds = Sound.QueenPrism, SoundsAt = 4,
            };

            protected override void Plan()
            {
                Ground("queengem", (x, y, _) => QueenGemArt.Floor(x, y));
                var deep = QueenGemArt.Deep;
                Round("queengem", new Color(deep.R / 255f, deep.G / 255f, deep.B / 255f), 0.96f);
                // The points of the crystal that closes in, all looking to the middle.
                const int spires = 22;
                for (int i = 0; i < spires; i++)
                {
                    int variant = i * 2 % QueenGemArt.Spires;
                    float way = (i + 0.5f) * 360f / spires, cos = Mathf.Cos(way * Mathf.Deg2Rad), sin = Mathf.Sin(way * Mathf.Deg2Rad);
                    // Round a square with its corners off, so that none of them comes in over the floor.
                    float far = Mathf.Min(12.3f / Mathf.Max(Mathf.Abs(cos), Mathf.Abs(sin)), 14.2f) + QueenGemArt.SpireHeight / 32f + 0.5f * (i % 3);
                    Piece("Queen spire", SpireOf(variant), new Vector3(cos * far, sin * far, 0), RoundOrder + 1 + i % 2, 0.95f, flip: i % 2 != 0, turn: way + 90,
                        laid: piece => _spires.Add((piece, piece.At, way)));
                }
            }

            static System.Func<Sprite> SpireOf(int variant) => () => Sprites.Centered($"fx/queengem/spire{variant}", () => QueenGemArt.Spire(variant));

            protected override void Begins()
            {
                View.ClearQueenFloor();
                _walls.Clear();
                (_gone, _dusted) = (-1, 0);
            }

            protected override void Ends(bool whole)
            {
                _gone = Time.time;
                View.Hear(Sound.QueenShatter, Middle, 0.8f);
            }

            Wall WallOf(HazardState state)
            {
                Vec2 from = state.Position, to = from + state.Direction * state.Size;
                foreach (var wall in _walls)
                    if (Vec2.Distance(wall.From, from) < 0.4f && Vec2.Distance(wall.To, to) < 0.4f || Vec2.Distance(wall.From, to) < 0.4f && Vec2.Distance(wall.To, from) < 0.4f) return wall;
                return null;
            }

            // All the points round it lean at once just before the danger goes over from inside to outside or back: in over
            // the hall when it is out there that will burst, back from it when it is in here.
            void Leans(float to)
            {
                _lean = Settings.ReduceMotion ? 0 : Mathf.MoveTowards(_lean, to, Time.deltaTime * (Mathf.Abs(to) > 0.01f ? 4 : 7));
                foreach (var (piece, at, way) in _spires)
                {
                    piece.At = at - Quaternion.Euler(0, 0, way) * Vector3.right * (0.7f * _lean);
                    piece.Renderer.transform.localRotation = Quaternion.Euler(0, 0, way + 90 + 7 * _lean);
                }
            }

            // Where the silk of two walls is tied to a crystal: drawn tight as they are about to blaze.
            void Knot(Vec2 at, float tight)
            {
                foreach (var had in _knots) if (Vec2.Distance(had, at) < 0.4f) return;
                _knots.Add(at);
                View._bossDraws.Add((BossFx.QueenKnot, new BossContext { Progress = tight, Seed = _knots.Count }, At3(at)));
            }

            protected override void Moves(float strength)
            {
                Mirror(strength);
                float now = Time.time, blazing = -100, lean = 0, soonest = float.MaxValue;
                _knots.Clear();
                foreach (var wall in _walls) wall.Blazes = 0;
                foreach (var view in View._client.Hazards())
                {
                    if (View.SceneOf(view.State) != this || !(View.BeatOf(view.State) is BossBeat beat)) continue;
                    string id = CrystalQueenArt.Plain(beat.Id);
                    float lands = ShownAt(view.State, view.Progress) + view.State.Duration / (float)World.TicksPerSecond;
                    if (id is "within" or "beyond" && lands < soonest) (soonest, lean) = (lands, lands - now < 0.45f ? id == "beyond" ? 1 : -0.7f : 0);
                    if (id != "rim" && id != "blaze") continue;
                    var wall = WallOf(view.State);
                    if (wall == null)
                    {
                        if (id != "rim") continue;
                        _walls.Add(wall = new Wall { From = view.State.Position, To = view.State.Position + view.State.Direction * view.State.Size, Lit = lands });
                    }
                    if (id != "blaze") continue;
                    wall.Blazes = Mathf.Max(0.01f, view.Progress);
                    (wall.BlazedAt, wall.Struck) = (now, lands);
                }
                Leans(lean);
                foreach (var wall in _walls) blazing = Mathf.Max(blazing, wall.BlazedAt);
                bool some = now - blazing < DarkFor;
                float gone = _gone >= 0 ? (now - _gone) / DustSeconds : 0;
                if (_gone >= 0) Crumble(gone);
                for (int i = 0; i < _walls.Count; i++)
                {
                    var wall = _walls[i];
                    var part = View.Part(_lights, i, QueenLightOrder);
                    if (_gone < 0 && !wall.Broken && now > wall.Lit + 0.1f && !(View.QueenCrystalAt(wall.From) && View.QueenCrystalAt(wall.To))) Break(wall);
                    part.enabled = !wall.Broken && now >= wall.Lit && gone < 1 && (strength > 0 || _gone >= 0);
                    if (!part.enabled) continue;
                    // It flashes as it is made and as it strikes.
                    float rung = 1 - Mathf.Clamp01((now - Mathf.Max(wall.Lit, wall.Struck <= now ? wall.Struck : -100)) / 0.35f);
                    bool hot = _gone < 0 && (wall.Blazes > 0.45f || rung > 0.4f), dark = some && now - wall.BlazedAt > DarkFor;
                    int frame = Mathf.FloorToInt(now * (hot ? 16 : 8) + i) % QueenGemArt.WallFrames;
                    Lay(part, wall.From, wall.To, $"fx/queengem/wall{frame}{(hot ? "h" : "")}", 8, px => QueenGemArt.Wall(px, frame, hot));
                    float alpha = _gone >= 0 ? 1 - gone : dark ? 0.28f : hot ? 1 : wall.Blazes > 0 ? 0.6f + 0.4f * wall.Blazes : 0.52f + 0.06f * Mathf.Sin(now * 5 + i);
                    if (_gone < 0 && !dark && strength > 0.5f)
                    {
                        Knot(wall.From, wall.Blazes);
                        Knot(wall.To, wall.Blazes);
                    }
                    // The light goes out of it first, and what is left is grey.
                    var color = _gone >= 0 ? Color.Lerp(Color.white, new Color(0.42f, 0.46f, 0.58f), gone * 4) : dark ? new Color(0.55f, 0.6f, 0.8f) : Color.white;
                    color.a = alpha * (_gone >= 0 ? 1 : strength);
                    part.color = color;
                }
                for (int i = _walls.Count; i < _lights.Count; i++) _lights[i].enabled = false;
            }

            void Break(Wall wall)
            {
                wall.Broken = true;
                for (int k = 0; k < Dusts; k++) Dust(wall, (k + 0.5f) / Dusts, 26);
            }

            void Dust(Wall wall, float along, float size)
            {
                var at = At3(wall.From + (wall.To - wall.From) * along);
                // Out from the middle, so that where the player stands is left clear.
                var away = at - Middle;
                View.QueenFx(BossFx.QueenDust, at, new BossContext { Ramp = FxRamp.Cold, Size = size, Dir = Mathf.Atan2(away.y, away.x) * Mathf.Rad2Deg });
            }

            // From the middle of each to its ends.
            void Crumble(float gone)
            {
                int due = Mathf.Min(Dusts, Mathf.FloorToInt(gone * Dusts * 1.4f) + 1);
                for (; _dusted < due; _dusted++)
                    foreach (var wall in _walls)
                        if (!wall.Broken) Dust(wall, 0.5f + (_dusted % 2 == 0 ? 0.5f : -0.5f) * _dusted / Dusts, 30);
            }

            // She, in each of its sides, turned about by turns; what she does they do.
            void Mirror(float strength)
            {
                Body body = null;
                if (View.ActiveBoss is EntityView boss) View._others.TryGetValue(boss.Id, out body);
                for (int i = 0; i < Faces; i++)
                {
                    var face = View.Part(_faces, i, GroundOrder + 1);
                    face.enabled = strength > 0 && body?.Shape != null && body.Shape.sprite != null;
                    if (!face.enabled) continue;
                    float way = (i + 0.5f) * 60 * Mathf.Deg2Rad, sway = 0.12f * Mathf.Sin(Time.time * 1.3f + i * 2);
                    face.sprite = body.Shape.sprite;
                    face.flipX = body.Shape.flipX ^ i % 2 == 0;
                    face.transform.localPosition = Middle + new Vector3(Mathf.Cos(way) * (FaceOut + sway), Mathf.Sin(way) * (FaceOut + sway) - 1.2f, 0);
                    face.color = new Color(0.6f, 0.82f, 1, strength * (0.3f + 0.04f * Mathf.Sin(Time.time * 2 + i)));
                }
            }
        }

        // The shard_hail: a chart of the night, and her own figure drawn over it with one thread of light. Each star of it is
        // lit as the thread gets there, and from its colour (and the circles round it) is read how long it has: sky, pink,
        // gold, green, and it bursts. One that has burst is dark until it takes light again. At the end every colour runs
        // together into one point in the middle, and that goes out.
        sealed class QueenSky : UltimateScene
        {
            // The last burst is let open first.
            const float WaitSeconds = 0.18f, GatherSeconds = 0.4f, PointSeconds = 0.24f;
            // The strokes of a figure come so long after each other (boss_beats.csv).
            float _gap = 0.16f;

            sealed class Star
            {
                public Vec2 At, From;
                public int Lit, Burst;
                public float Drawn, Ripe, RipeAt = -100, BurstAt = -100;
            }

            readonly List<Star> _stars = new List<Star>();
            readonly List<SpriteRenderer> _lines = new List<SpriteRenderer>(), _halos = new List<SpriteRenderer>(), _glints = new List<SpriteRenderer>();
            SpriteRenderer _point;
            int _figure = -1, _act;
            float _signed, _gone = -1, _quiet;

            public QueenSky(WorldView view) : base(view, CrystalQueenId, "shard_hail") { }

            public override Color Edge => new Color(0.74f, 0.7f, 1);
            protected override float Half => 11.3f;
            public override bool Last(BossBeat beat) => beat.Id == "lone3";
            public override bool Own(BossBeat beat) => CrystalQueenArt.Plain(beat.Id) == "sign";

            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "queensky", Style = LetterStyle.Serif, MarginX = 30, MarginY = 26, Picture = QueenSkyArt.Name, Comes = new[] { 0, 0.07f, 0.14f, 0.21f, 0.27f, 0.33f, 0.4f },
                Band = false, High = 0.42f, Up = 0.54f, Drift = 0.12f, Sounds = Sound.QueenChord, SoundsAt = 5,
            };

            protected override void Plan()
            {
                Ground("queensky", (x, y, _) => QueenSkyArt.Floor(x, y));
                var deep = QueenSkyArt.Deep;
                Round("queensky", new Color(deep.R / 255f, deep.G / 255f, deep.B / 255f), 0.96f);
                float wide = QueenSkyArt.FarSize / (float)Sprites.PixelsPerUnit, off = Half + 1 + wide / 2;
                int k = 0;
                foreach (int side in new[] { -1, 1 })
                {
                    for (int i = -2; i <= 2; i++) Piece("Queen sky", FarOf(k++ % QueenSkyArt.Fars), new Vector3(i * wide, side * off, 0), RoundOrder + 1, 0.85f, flip: i % 2 != 0);
                    for (int i = -1; i <= 1; i++) Piece("Queen sky", FarOf(k++ % QueenSkyArt.Fars), new Vector3(side * off, i * wide, 0), RoundOrder + 1, 0.85f, flip: i % 2 != 0);
                }
                for (int stage = 0; stage <= QueenSkyArt.Out; stage++)
                {
                    int s = stage;
                    Ready(() => HaloOf(s, 0));
                    Ready(() => GlintOf(s, 0));
                }
            }

            static System.Func<Sprite> FarOf(int variant) => () => Sprites.Centered($"fx/queensky/far{variant}", () => QueenSkyArt.Far(variant));
            static Sprite HaloOf(int stage, int frame) => Sprites.Centered($"fx/queensky/star{stage}/{frame}", () => QueenSkyArt.Star(stage, frame));
            static Sprite GlintOf(int stage, int frame) => Sprites.Centered($"fx/queensky/glint{stage}/{frame}", () => QueenSkyArt.Glint(stage, frame));

            protected override void Begins()
            {
                View.ClearQueenFloor();
                _stars.Clear();
                (_figure, _gone) = (-1, -1);
            }

            protected override void Ends(bool whole)
            {
                _gone = Time.time;
                View.Hear(Sound.QueenTone4, Middle, 0.7f);
            }

            // Of the colours, the one it shows now.
            int StageOf(Star star, int burst, float now)
            {
                if (star.Ripe > 0) return star.Ripe < 0.5f ? 2 : 3;
                if (star.BurstAt > star.Drawn && now >= star.BurstAt) return QueenSkyArt.Out;
                return star.Burst - burst <= 1 ? 1 : 0;
            }

            void Watch(float now)
            {
                foreach (var star in _stars) star.Ripe = 0;
                foreach (var view in View._client.Hazards())
                {
                    if (View.SceneOf(view.State) != this || !(View.BeatOf(view.State) is BossBeat beat)) continue;
                    string id = CrystalQueenArt.Plain(beat.Id);
                    float shown = ShownAt(view.State, view.Progress), lands = shown + view.State.Duration / (float)World.TicksPerSecond;
                    if (id == "sign")
                    {
                        int figure = view.State.Cause * 256 + view.State.Beat;
                        if (figure != _figure)
                        {
                            _stars.Clear();
                            (_figure, _act, _signed) = (figure, beat.Id[beat.Id.Length - 1] - '1', shown);
                        }
                        var to = view.State.Position + view.State.Direction * view.State.Size;
                        if (_stars.Exists(s => Vec2.Distance(s.At, to) < 0.4f)) continue;
                        // By when it came: one whose crystal is broken leaves its place in the count.
                        int lit = Mathf.Clamp(Mathf.RoundToInt((shown - _signed) / _gap), _stars.Count, 5);
                        _stars.Add(new Star { At = to, From = view.State.Position, Lit = lit, Burst = World.CrownBurst(_act, lit), Drawn = lands });
                    }
                    else if (id is "ripe" or "full" or "lone")
                    {
                        Star of = null;
                        foreach (var star in _stars)
                            if ((star.At - view.State.Position).Length > 0.5f && Vec2.Distance((star.At - view.State.Position).Normalized, view.State.Direction) < 0.2f) of = star;
                        if (of == null) continue;
                        (of.Ripe, of.RipeAt, of.BurstAt) = (Mathf.Max(0.01f, view.Progress), now, lands);
                    }
                }
            }

            protected override void Moves(float strength)
            {
                float now = Time.time;
                if (_gone < 0) Watch(now);
                float drawn = _gone >= 0 ? Mathf.Clamp01((now - _gone - WaitSeconds) / GatherSeconds) : 0, pull = drawn * drawn;
                bool on = strength > 0 || _gone >= 0 && drawn < 1;
                var middle = new Vec2(Middle.x, Middle.y);
                Vec2 In(Vec2 at) => at + (middle - at) * pull;
                int burst = -1;
                foreach (var star in _stars) if (star.RipeAt > star.Drawn) burst = Mathf.Max(burst, star.Burst);
                int tick = Mathf.FloorToInt(now * 10);
                // While stars burst their threads and glints stand back: what is seen then is where the splinters go.
                bool bursts = false;
                foreach (var star in _stars) bursts |= star.Ripe > 0.5f || now - star.BurstAt is >= 0 and < 0.5f;
                _quiet = Mathf.MoveTowards(_quiet, bursts ? 1 : 0, Time.deltaTime * 6);
                for (int i = 0; i < _stars.Count; i++)
                {
                    var star = _stars[i];
                    var line = View.Part(_lines, i, QueenLightOrder);
                    var halo = View.Part(_halos, i, QueenLightOrder + 1);
                    var glint = View.Part(_glints, i, DarkOrder + 14);
                    // The thread is there from its stroke on, each star once it has got there.
                    line.enabled = halo.enabled = glint.enabled = on && now >= star.Drawn && drawn < 1;
                    if (!line.enabled) continue;
                    float fresh = 1 - Mathf.Clamp01((now - star.Drawn) / 0.3f), alpha = _gone >= 0 ? 1 : strength;
                    int stage = StageOf(star, burst, now), frame = (tick + i) % QueenSkyArt.ThreadFrames;
                    if (_gone >= 0 && stage == QueenSkyArt.Out) stage = star.Lit % 4;
                    bool dead = stage == QueenSkyArt.Out;
                    Vec2 at = In(star.At), from = In(star.From);
                    if (Vec2.Distance(at, from) > 0.3f) Lay(line, from, at, $"fx/queensky/thread{frame}", 8, px => QueenSkyArt.Thread(px, frame));
                    else line.enabled = false;
                    line.color = new Color(1, 1, 1, alpha * Mathf.Lerp(0.72f + 0.28f * fresh, 0.36f, _quiet));
                    halo.sprite = HaloOf(stage, (tick / 2 + i) % QueenSkyArt.StarFrames);
                    halo.transform.localPosition = At3(at);
                    float size = (1 + 0.5f * fresh + (stage == 3 && !Settings.ReduceMotion ? 0.08f * Mathf.Sin(now * 24) : 0)) * (1 - 0.7f * pull);
                    halo.transform.localScale = new Vector3(size, size, 1);
                    halo.color = new Color(1, 1, 1, alpha * (dead ? 0.8f : 0.95f));
                    glint.sprite = GlintOf(stage, tick / 2 % 2);
                    glint.transform.localPosition = At3(at) + new Vector3(0, 1.75f * (1 - pull), 0);
                    glint.color = new Color(1, 1, 1, alpha * (dead ? 0.6f - 0.4f * _quiet : star.Ripe > 0 ? 1 : 1 - 0.45f * _quiet));
                }
                for (int i = _stars.Count; i < _lines.Count; i++) _lines[i].enabled = _halos[i].enabled = _glints[i].enabled = false;
                Point(now);
            }

            // Where all of them have come together: a white star that grows as they reach it, and shuts.
            void Point(float now)
            {
                float age = _gone >= 0 ? now - _gone - WaitSeconds - GatherSeconds * 0.6f : -1;
                bool there = age >= 0 && age < GatherSeconds * 0.4f + PointSeconds;
                if (_point == null)
                {
                    if (!there) return;
                    _point = Renderer(View._root.transform, "Queen point", GlintOf(3, 0), Color.clear);
                    _point.sortingOrder = DarkOrder + 16;
                }
                _point.enabled = there;
                if (!there) return;
                float grown = age / (GatherSeconds * 0.4f), size = grown < 1 ? 1 + 3 * grown : 4 * (1 - (grown - 1) * GatherSeconds * 0.4f / PointSeconds);
                _point.sprite = GlintOf(3 - Mathf.FloorToInt(now * 20) % 4, 0);
                _point.transform.localPosition = Middle + new Vector3(0, 0.4f, 0);
                _point.transform.localScale = new Vector3(size, size, 1);
                _point.color = Color.white;
            }
        }
    }
}
