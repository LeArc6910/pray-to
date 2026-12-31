using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The void lord's two finishers (what every finisher's place does alike is WorldView.Ultimate.cs, the rules
    // World.VoidLord.cs). In both everything is cut square, as his doors are, and behind a door there is never anything. ----
    sealed partial class WorldView
    {
        partial void VoidLordUltimates(UltimateBook book)
        {
            book.Add(new VoidCollapse(this));
            book.Add(new VoidHoles(this));
        }

        static readonly Color VoidIce = new Color(0.7f, 0.87f, 1f), VoidViolet = new Color(0.68f, 0.44f, 1f), VoidPale = new Color(0.93f, 0.9f, 1f);

        // Four straight sides of a square, kept to be drawn again somewhere else.
        sealed class SquareLine
        {
            readonly SpriteRenderer[] _sides = new SpriteRenderer[4];

            public SquareLine(WorldView view, int order)
            {
                for (int i = 0; i < 4; i++)
                {
                    _sides[i] = Renderer(view._root.transform, "Void square", Shapes.Square, Color.clear);
                    _sides[i].sortingOrder = order;
                    _sides[i].enabled = false;
                }
            }

            // Its middle, half its side (tiles), and how thick (pixels).
            public void Lay(Vector3 at, float half, float thick, Color color, float turn = 0)
            {
                float px = thick / Sprites.PixelsPerUnit;
                var turned = Quaternion.Euler(0, 0, turn);
                for (int i = 0; i < 4; i++)
                {
                    _sides[i].enabled = color.a > 0.01f && half > 0.05f;
                    var way = i == 0 ? Vector3.up : i == 1 ? Vector3.left : i == 2 ? Vector3.down : Vector3.right;
                    _sides[i].transform.localPosition = at + turned * (way * half);
                    _sides[i].transform.localRotation = turned;
                    _sides[i].transform.localScale = i % 2 == 0 ? new Vector3(2 * half + px, px, 1) : new Vector3(px, 2 * half + px, 1);
                    _sides[i].color = color;
                }
            }

            public void Hide()
            {
                foreach (var side in _sides) side.enabled = false;
            }
        }

        // Three marks running from the player's own feet toward where it is safe, for a screen too narrow to hold that place.
        sealed class SquareGuide
        {
            const int Count = 3;
            readonly SpriteRenderer[] _bars = new SpriteRenderer[Count * 2];
            readonly WorldView _view;

            public SquareGuide(WorldView view, int order)
            {
                _view = view;
                for (int i = 0; i < _bars.Length; i++)
                {
                    _bars[i] = Renderer(view._root.transform, "Void guide", Shapes.Square, Color.clear);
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
                        bar.color = Faint(color, alpha * lit);
                    }
                }
            }

            public void Hide()
            {
                foreach (var bar in _bars) bar.enabled = false;
            }
        }

        static Color Faint(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
        static Color ColorOf(Rgba c) => new Color(c.R / 255f, c.G / 255f, c.B / 255f);

        // The room come to pieces (사건 붕괴): the altar gone and its floor square slabs over nothing, none in its place, with
        // frames of doors standing about. Half of it after half is struck out from under whoever stands there, out of
        // the door that stirs; behind that door the floor holds, and it is shown holding: pale squares and a line of frost.
        // At its end every slab is back where it was, all at once.
        sealed class VoidCollapse : UltimateScene
        {
            // Slabs struck out come in squares so large, are gone in so long, and what they leave stays open so long.
            const float Every = 3, GoneSeconds = 0.62f, OpenSeconds = 1.05f, WholeSeconds = 1.5f;
            const int Kinds = 3;

            sealed class Slab
            {
                public SpriteRenderer Loose, Hole;
                public Vector3 At, Way;
                public float Comes, Turn;
            }

            readonly List<Slab> _slabs = new List<Slab>();
            readonly List<SpriteRenderer> _safe = new List<SpriteRenderer>(), _whole = new List<SpriteRenderer>();
            readonly List<(Vector3 At, float Far)> _cells = new List<(Vector3, float)>();
            SpriteRenderer _line, _glow;
            SquareGuide _guide;
            SquareLine[] _shuts;
            int _half = -1;
            // What else goes with the half: where they hid last, and what opens off the altar.
            readonly List<HazardState> _others = new List<HazardState>();
            float _wholeAt = -100, _firstAt = -100;
            // Where the last half was struck from: the door they came through goes back into its place last.
            Vector3 _from;
            readonly int[] _turn = new int[9];
            Slab _first;

            public VoidCollapse(WorldView view) : base(view, VoidLordId, "event_collapse") { }

            public override Color Edge => new Color(0.6f, 0.52f, 0.86f);
            // (In the second phase the third half is left out, not the last.)
            public override bool Last(BossBeat beat) => beat.Id == "half4";
            public override bool Own(BossBeat beat) => VoidLordArt.WayOf(beat.Id) == "half";

            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "voidcollapse", Style = LetterStyle.Heavy, MarginX = 22, MarginY = 16, Picture = VoidCollapseArt.Name, Comes = new[] { 0, 0.17f, 0.34f, 0.42f }, Drift = 0.2f,
                Back = new Color(0.05f, 0.03f, 0.1f, 0.94f), Line = VoidIce, Streak = Faint(VoidViolet, 0.32f), StreakToo = Faint(VoidIce, 0.22f), Sounds = Sound.VoidDoorShift, SoundsAt = 2,
            };

            protected override void Begins()
            {
                _wholeAt = -100;
                _half = -1;
                _from = Middle;
                NoFirst();
                _firstAt = Time.time;
            }

            void NoFirst()
            {
                _firstAt = -100;
                if (_first == null) return;
                Object.Destroy(_first.Loose.gameObject);
                Object.Destroy(_first.Hole.gameObject);
                _first = null;
            }

            // As it begins one slab gives under the door nearest him, a hand's breadth down and askew: what is to come of them all.
            void DrawFirst(float now, float strength)
            {
                if (_firstAt < 0) return;
                if (strength <= 0 && now - _firstAt > 0.5f)
                {
                    NoFirst();
                    return;
                }
                if (_first == null)
                {
                    var him = View._voidLordAt ?? new Vec2(Middle.x, Middle.y);
                    Vec2? near = null;
                    foreach (var prop in View._client.Props())
                        if (prop.Kind == PropKind.Gate && (!near.HasValue || Vec2.Distance(prop.Position, him) < Vec2.Distance(near.Value, him))) near = prop.Position;
                    if (!near.HasValue) return;
                    SpriteRenderer Made(string name, Sprite sprite, int order)
                    {
                        var made = Renderer(View._root.transform, name, sprite, Color.clear);
                        made.sortingOrder = order;
                        made.transform.localPosition = At3(near.Value);
                        return made;
                    }
                    _first = new Slab { Hole = Made("Void first hole", HoleOf(1)(), GroundOrder + 1), Loose = Made("Void first slab", LooseOf(1)(), GroundOrder + 2), At = At3(near.Value) };
                }
                float down = Settings.ReduceMotion ? 1 : Mathf.Clamp01((now - _firstAt) / 0.6f);
                down *= down;
                _first.Hole.color = new Color(1, 1, 1, Mathf.Clamp01((now - _firstAt) / 0.15f));
                _first.Loose.color = Color.Lerp(Color.white, new Color(0.7f, 0.7f, 0.76f), down);
                _first.Loose.transform.localPosition = _first.At + new Vector3(0.05f * down, -0.3f * down, 0);
                _first.Loose.transform.localRotation = Quaternion.Euler(0, 0, -9 * down);
            }

            protected override void Ends(bool whole)
            {
                if (!whole) return;
                _wholeAt = Time.time;
                // The farthest from that door first.
                float Far(int i) => (WholeAt(i) - _from).sqrMagnitude;
                for (int i = 0; i < 9; i++)
                {
                    _turn[i] = 0;
                    for (int k = 0; k < 9; k++) if (Far(k) > Far(i) || Far(k) == Far(i) && k < i) _turn[i]++;
                }
                View.Hear(Sound.VoidDoorShift, Middle, 1);
            }

            Vector3 WholeAt(int i) => Middle + new Vector3((i % 3 - 1) * ChunkTiles, (1 - i / 3) * ChunkTiles, 0);

            static System.Func<Sprite> LooseOf(int kind) => () => Sprites.Centered($"fx/voidcollapse/loose{kind}", () => VoidCollapseArt.Loose(kind));
            static System.Func<Sprite> HoleOf(int kind) => () => Sprites.Centered($"fx/voidcollapse/hole{kind}", () => VoidCollapseArt.Hole(kind));
            static System.Func<Sprite> WholeOf(int x, int y) => () => Sprites.Centered($"fx/voidwhole/{x}{y}", () => VoidCollapseArt.Floor(x, y, true));

            protected override void Plan()
            {
                Ground("voidcollapse", (x, y, _) => VoidCollapseArt.Floor(x, y, false));
                Round("voidcollapse", ColorOf(VoidCollapseArt.Night), 0.8f);
                float px = Sprites.PixelsPerUnit, wide = VoidCollapseArt.FrameWidth / px, high = VoidCollapseArt.FrameHeight / px;
                // Doors to nowhere: upright, on their sides, on their heads, near and far.
                var frames = new[]
                {
                    (-1f, 5.6f, 0, 0), (-1f, -3.4f, 1, 180), (1f, 3.2f, 2, 0), (1f, -5.8f, 0, 90), (-2.05f, 1f, 2, 90), (2.1f, 0.4f, 1, 180), (-2.2f, 7.4f, 1, 180), (2.2f, 7f, 0, 0),
                    (-2.1f, -7f, 0, 0), (2.15f, -6.6f, 2, 90),
                };
                foreach (var (x, y, kind, turn) in frames)
                {
                    float half = turn == 90 ? high / 2 : wide / 2;
                    Piece("Void frame", () => Sprites.Centered($"fx/voidcollapse/frame{kind}", () => VoidCollapseArt.Frame(kind)),
                        new Vector3(Mathf.Sign(x) * (Half + 0.5f + half + 4.4f * (Mathf.Abs(x) - 1)), y, 0), RoundOrder + 1, turn: turn, tint: Mathf.Abs(x) > 1.5f ? new Color(0.62f, 0.6f, 0.76f) : Color.white);
                }
                foreach (var (x, up, kind, turn) in new[] { (-5.5f, 1, 2, 90), (0.8f, 1, 0, 0), (6.8f, 1, 1, 180), (-6.4f, -1, 0, 0), (-0.6f, -1, 1, 90), (5.6f, -1, 2, 180) })
                {
                    float half = turn == 90 ? wide / 2 : high / 2;
                    Piece("Void frame", () => Sprites.Centered($"fx/voidcollapse/frame{kind}", () => VoidCollapseArt.Frame(kind)), new Vector3(x, up * (Half + 0.5f + half), 0), RoundOrder + 1, turn: turn);
                }
                for (int k = 0; k < Kinds; k++)
                {
                    int kind = k;
                    Ready(LooseOf(kind));
                    Ready(HoleOf(kind));
                }
                for (int i = 0; i < 9; i++)
                {
                    int x = i % 3, y = i / 3;
                    Ready(WholeOf(x, y));
                }
            }

            // Half of the room goes: slab after slab from the door outward, each down into the dark, and what it leaves is open.
            public void Falls(HazardState hazard, BossBeat beat)
            {
                Clear();
                NoFirst();
                _from = At3(hazard.Position);
                var ground = View._client.GroundAt(hazard.Position + hazard.Direction * 3);
                var away = hazard.Direction;
                for (float y = -9; y <= 9.01f; y += Every)
                    for (float x = -9; x <= 9.01f; x += Every)
                    {
                        var at = new Vec2(Middle.x + x, Middle.y + y);
                        float far = Vec2.Dot(at - hazard.Position, away);
                        if (far < 0.6f || ground != null && !ground.Holds(at, -0.9f)) continue;
                        int kind = Mathf.FloorToInt(PixelNoise.Value((int)x + 20, (int)y + 20, hazard.Id & 0xFF) * Kinds) % Kinds;
                        SpriteRenderer Made(string name, Sprite sprite, int order)
                        {
                            var made = Renderer(View._root.transform, name, sprite, Color.clear);
                            made.sortingOrder = order;
                            made.transform.localPosition = At3(at);
                            return made;
                        }
                        _slabs.Add(new Slab
                        {
                            Hole = Made("Void hole", HoleOf(kind)(), GroundOrder + 3), Loose = Made("Void slab", LooseOf(kind)(), GroundOrder + 4), At = At3(at), Way = At3(away),
                            Comes = Time.time + 0.012f * far, Turn = (kind - 1) * 26,
                        });
                    }
                View.Chips(At3(hazard.Position + away * VoidBehind), At3(away), FxRamp.Cold, 8, 90, 80);
            }

            void Clear()
            {
                foreach (var slab in _slabs)
                {
                    Object.Destroy(slab.Loose.gameObject);
                    Object.Destroy(slab.Hole.gameObject);
                }
                _slabs.Clear();
            }

            protected override void Moves(float strength)
            {
                float now = Time.time;
                bool still = Settings.ReduceMotion;
                for (int i = _slabs.Count - 1; i >= 0; i--)
                {
                    var slab = _slabs[i];
                    float age = now - slab.Comes, gone = Mathf.Clamp01(age / GoneSeconds);
                    if (age > OpenSeconds || strength <= 0)
                    {
                        Object.Destroy(slab.Loose.gameObject);
                        Object.Destroy(slab.Hole.gameObject);
                        _slabs.RemoveAt(i);
                        continue;
                    }
                    // Struck off its place first, then smaller and darker as it goes down.
                    slab.Hole.color = new Color(1, 1, 1, age < 0 ? 0 : 0.92f * Mathf.Clamp01((OpenSeconds - age) / 0.3f));
                    float size = age < 0.06f ? 1.08f : 1.08f * (1 - gone * gone);
                    slab.Loose.enabled = age >= 0 && gone < 1;
                    slab.Loose.transform.localPosition = slab.At + (still ? Vector3.zero : slab.Way * (0.5f * gone));
                    slab.Loose.transform.localRotation = Quaternion.Euler(0, 0, still ? 0 : slab.Turn * gone);
                    slab.Loose.transform.localScale = new Vector3(size, size, 1);
                    float dim = 1 - 0.75f * gone;
                    slab.Loose.color = new Color(dim, dim, dim, 1);
                }
                DrawFirst(now, strength);
                DrawHolds(now);
                DrawWhole(now);
                if (strength > 0.6f && !still && Feel.Bits && RisesNow(now)) Rise();
            }

            float _rose;
            bool RisesNow(float now)
            {
                if (now - _rose < 0.14f) return false;
                _rose = now;
                return true;
            }

            // Crumbs of the floor going up out of the gaps, square.
            void Rise()
            {
                var bit = Renderer(View._root.transform, "Void crumb", Shapes.Square, Color.clear);
                bit.sortingOrder = GroundOrder + 5;
                bit.transform.localPosition = Middle + new Vector3(Random.Range(-Half, Half), Random.Range(-Half, Half), 0);
                float size = Random.Range(2, 5) / (float)Sprites.PixelsPerUnit;
                bit.transform.localScale = new Vector3(size, size, 1);
                View._bits.Add(new Bit { Renderer = bit, Velocity = new Vector3(0, Random.Range(0.7f, 1.6f), 0), Color = Random.value < 0.5f ? Faint(VoidViolet, 0.6f) : Faint(VoidIce, 0.5f), Life = 1.6f, Drag = 0.4f, Scale = bit.transform.localScale });
            }

            // Where the floor holds while a half is marked: behind the door it is to be struck from.
            void DrawHolds(float now)
            {
                HazardState? half = null;
                float progress = 0;
                _others.Clear();
                foreach (var view in View._client.Hazards())
                {
                    if (View.SceneOf(view.State) != this || !View.IsVoidHalf(view.State)) continue;
                    if (View.VoidDoorOf(view.State).HasValue) (half, progress) = (view.State, view.Progress);
                    else _others.Add(view.State);
                }
                if (_line == null)
                {
                    if (!half.HasValue) return;
                    SpriteRenderer Bar(int order)
                    {
                        var bar = Renderer(View._root.transform, "Void edge", Shapes.Square, Color.clear);
                        bar.sortingOrder = order;
                        return bar;
                    }
                    _glow = Bar(DarkOrder + 11);
                    _line = Bar(DarkOrder + 12);
                    _guide = new SquareGuide(View, DarkOrder + 14);
                }
                bool on = half.HasValue && Runs;
                _line.enabled = _glow.enabled = on;
                if (!on)
                {
                    foreach (var tile in _safe) tile.enabled = false;
                    _guide.Hide();
                    return;
                }
                var mark = half.Value;
                if (_half != mark.Id)
                {
                    _half = mark.Id;
                    _cells.Clear();
                    var ground = View._client.GroundAt(mark.Position + mark.Direction * 3);
                    // A tile at a time over the arena, whatever its shape.
                    for (float y = -11.5f; y <= 11.5f; y++)
                        for (float x = -11.5f; x <= 11.5f; x++)
                        {
                            var at = new Vec2(Middle.x + x, Middle.y + y);
                            float far = -Vec2.Dot(at - mark.Position, mark.Direction);
                            if (far > 0.35f && (ground == null || ground.Holds(at, 0.1f)) && !_others.Exists(o => Vec2.Dot(at - o.Position, o.Direction) > -0.35f)) _cells.Add((At3(at), far));
                        }
                    while (_safe.Count < _cells.Count)
                    {
                        var tile = Renderer(View._root.transform, "Void safe", Shapes.Square, Color.clear);
                        tile.sortingOrder = DarkOrder + 9;
                        _safe.Add(tile);
                    }
                }
                float since = progress * mark.Duration / World.TicksPerSecond, beat = Settings.ReduceMotion ? 0.5f : 0.5f + 0.5f * Mathf.Sin(now * 9), near = Mathf.Clamp01((progress - 0.75f) / 0.25f);
                for (int i = 0; i < _safe.Count; i++)
                {
                    bool used = i < _cells.Count;
                    _safe[i].enabled = used;
                    if (!used) continue;
                    // Out from the edge, one row and then the next.
                    float come = Mathf.Clamp01((since - 0.03f * _cells[i].Far) / 0.14f);
                    _safe[i].transform.localPosition = _cells[i].At;
                    float size = 0.86f * (0.5f + 0.5f * come);
                    _safe[i].transform.localScale = new Vector3(size, size, 1);
                    _safe[i].color = Faint(VoidIce, come * (0.3f + 0.1f * beat + 0.12f * near));
                }
                float left = Vec2.Dot(View._client.Position - mark.Position, mark.Direction) + 0.4f;
                // Behind this door and behind the last one too: out of there along the edge.
                var last = _others.Find(o => Vec2.Dot(View._client.Position - o.Position, o.Direction) > -0.4f);
                if (left > 0) _guide.Lay(-At3(mark.Direction), left, VoidIce, Mathf.Clamp01(since / 0.2f));
                else if (last.Id != 0) _guide.Lay(-At3(last.Direction), Vec2.Dot(View._client.Position - last.Position, last.Direction) + 0.4f, VoidIce, Mathf.Clamp01(since / 0.2f));
                else _guide.Hide();
                var along = new Vector3(-mark.Direction.Y, mark.Direction.X, 0);
                float grow = Mathf.Clamp01(since / 0.18f), px = 1f / Sprites.PixelsPerUnit;
                foreach (var (bar, wide, color) in new[] { (_glow, 8f, Faint(VoidIce, 0.3f + 0.2f * beat)), (_line, 2f, new Color(0.95f, 0.98f, 1f, 0.95f)) })
                {
                    bar.transform.localPosition = At3(mark.Position);
                    bar.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg);
                    bar.transform.localScale = new Vector3(2 * EdgeReach(mark) * grow, wide * px, 1);
                    bar.color = color;
                }
            }

            // How far the edge of a half runs either way before the arena ends.
            float EdgeReach(HazardState mark)
            {
                var ground = View._client.GroundAt(mark.Position + mark.Direction * 3);
                var along = new Vec2(-mark.Direction.Y, mark.Direction.X);
                float reach = 1;
                for (float far = 1; far < 11; far += 0.5f)
                    if (ground == null || ground.Holds(mark.Position + along * far, 0) || ground.Holds(mark.Position - along * far, 0)) reach = far;
                return reach;
            }

            // Every slab back in its place: there whole and lit, squares shutting on the middle of it, and then the altar again.
            void DrawWhole(float now)
            {
                float age = now - _wholeAt;
                bool on = age < WholeSeconds;
                if (_whole.Count == 0)
                {
                    if (!on) return;
                    for (int i = 0; i < 9; i++)
                    {
                        var part = Renderer(View._root.transform, "Void whole", WholeOf(i % 3, i / 3)(), Color.clear);
                        part.sortingOrder = GroundOrder + 6;
                        _whole.Add(part);
                    }
                    _shuts = new SquareLine[4];
                    for (int i = 0; i < 4; i++) _shuts[i] = new SquareLine(View, FxOverOrder + 2);
                }
                for (int i = 0; i < _whole.Count; i++)
                {
                    _whole[i].enabled = on;
                    if (!on) continue;
                    // The last of the shift run out in three steps, one of them after another: the way it went, backwards.
                    float own = age - (Settings.ReduceMotion ? 0 : 0.035f * _turn[i]), off = own < 0.05f ? 0.5f : own < 0.1f ? 0.2f : 0;
                    _whole[i].transform.localPosition = WholeAt(i) + new Vector3(i % 2 == 0 ? off : -off, i % 3 == 0 ? off : -off, 0);
                    _whole[i].color = new Color(1, 1, 1, Mathf.Clamp01(own / 0.05f) * Mathf.Clamp01((WholeSeconds - age) / 0.6f));
                }
                for (int i = 0; i < _shuts.Length; i++)
                {
                    float u = Mathf.Clamp01((age - 0.05f * i) / 0.42f);
                    if (!on || u <= 0 || u >= 1 || Settings.ReduceMotion) _shuts[i].Hide();
                    else _shuts[i].Lay(Middle, 13 * (1 - u) * (1 - u) + 0.3f, 4 - 2 * u, Faint(i % 2 == 0 ? Color.white : VoidIce, 0.95f * (1 - u * u)));
                }
            }
        }

        // The altar upside down (검은 구멍): its floor is stuck to the sky at the end of a square shaft, and steps, pillars
        // and candles hang round. Doors are holes in it. The one that burns is the way through: a square of light round it,
        // squares shutting on it, and a cold one opening where whoever goes in comes out. The altar's floor, folded in four,
        // is opened out over everything at its end.
        sealed class VoidHoles : UltimateScene
        {
            const float ShutSeconds = 0.5f, OpensSeconds = 1.5f;

            SquareLine _frame, _exit;
            SquareGuide _guide;
            SquareLine[] _calls, _outs, _shuts;
            SpriteRenderer _light, _dark, _dim, _coreEdge, _core;
            SpriteRenderer[] _drawn;
            SpriteRenderer[] _quarters;
            Vector3 _well;
            float _shutAt = -100, _openAt = -100;

            public VoidHoles(WorldView view) : base(view, VoidLordId, "black_holes") { }

            public override Color Edge => new Color(0.5f, 0.46f, 0.92f);
            public override bool Last(BossBeat beat) => beat.Id == "all2";
            public override bool Own(BossBeat beat) => VoidLordArt.WayOf(beat.Id) == "well";

            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "voidholes", Style = LetterStyle.Serif, MarginX = 26, MarginY = 14, Picture = VoidHolesArt.Name, Comes = new[] { 0, 0.22f, 0.27f, 0.32f, 0.37f, 0.42f, 0.5f }, Drift = 0,
                Back = new Color(0.03f, 0.03f, 0.1f, 0.94f), Line = VoidViolet, Streak = Faint(VoidViolet, 0.18f), StreakToo = Faint(VoidPale, 0.1f), Sounds = Sound.VoidDoorOut, SoundsAt = 3,
            };

            protected override void Begins() => (_shutAt, _openAt) = (-100, -100);

            protected override void Ends(bool whole)
            {
                if (!whole) return;
                _openAt = Time.time;
                View.Hear(Sound.VoidDoorOut, Middle, 1);
            }

            static Sprite QuarterOf() => Sprites.Centered("fx/voidholes/quarter", VoidHolesArt.Quarter);

            protected override void Plan()
            {
                Ground("voidholes", (x, y, _) => VoidHolesArt.Floor(x, y));
                Round("voidholes", ColorOf(VoidHolesArt.Night), 0.86f);
                float px = Sprites.PixelsPerUnit, wide = VoidHolesArt.StepsWidth / px, high = VoidHolesArt.StepsHeight / px, post = VoidHolesArt.PillarWidth / px, tall = VoidHolesArt.PillarHeight / px;
                Sprite Pillar(int kind) => Sprites.Centered($"fx/voidholes/pillar{kind}", () => VoidHolesArt.Pillar(kind));
                Sprite Candle() => Sprites.Centered("fx/voidholes/candle", VoidHolesArt.Candle);
                foreach (int way in new[] { 1, -1 })
                {
                    // Hung from over the picture, the altar's stairs on their heads.
                    Piece("Void steps", () => Sprites.Centered("fx/voidholes/steps", VoidHolesArt.Steps), new Vector3(way * (wide / 2 + 0.6f), Half + 2.2f + high / 2, 0), RoundOrder + 2, flip: way < 0);
                    for (int i = 0; i < 3; i++)
                    {
                        int kind = (i + (way > 0 ? 0 : 1)) % 2;
                        float x = way * (Half + 0.7f + post / 2 + 3.6f * i);
                        Piece("Void pillar", () => Pillar(kind), new Vector3(x, Half - tall / 2 + 1.2f + 1.2f * i, 0), RoundOrder + 1, tint: i == 0 ? Color.white : new Color(0.62f, 0.62f, 0.78f));
                        Piece("Void pillar", () => Pillar(1 - kind), new Vector3(x + way * 0.5f, -Half + tall / 2 - 0.4f - 1.6f * i, 0), RoundOrder + 1, tint: i == 0 ? new Color(0.85f, 0.85f, 0.95f) : new Color(0.55f, 0.55f, 0.7f));
                        Piece("Void candle", Candle, new Vector3(way * (Half + 3.2f + 3.6f * i), 1.8f - 2.4f * i, 0), RoundOrder + 2);
                        Piece("Void candle", Candle, new Vector3(way * (1.2f + 3.1f * i), -Half - 1.8f - 0.5f * (i % 2), 0), RoundOrder + 2);
                    }
                }
                Ready(QuarterOf);
            }

            // All of it but the way through is swallowed: squares shut on the door, dark behind them.
            public void Swallows() => (_shutAt, _well) = (Time.time, LitDoor() is Vec2 at ? At3(at) : Middle);

            Vec2? LitDoor()
            {
                foreach (var prop in View._client.Props()) if (prop.Kind == PropKind.Gate && prop.Lit) return prop.Position;
                return null;
            }

            // Its pair, where whoever goes in comes out.
            Vec2? OtherDoor()
            {
                int lit = -1;
                for (int i = 0; i < View._voidDoors.Count; i++) if (View._voidLit.Contains(View._voidDoors[i])) lit = i;
                if (lit < 0 || (lit ^ 1) >= View._voidDoors.Count) return null;
                foreach (var prop in View._client.Props()) if (prop.Id == View._voidDoors[lit ^ 1]) return prop.Position;
                return null;
            }

            protected override void Moves(float strength)
            {
                if (_frame == null)
                {
                    if (strength <= 0) return;
                    SquareLine[] Lines(int count, int order)
                    {
                        var lines = new SquareLine[count];
                        for (int i = 0; i < count; i++) lines[i] = new SquareLine(View, order);
                        return lines;
                    }
                    SpriteRenderer Sheet(int order)
                    {
                        var sheet = Renderer(View._root.transform, "Void sheet", Shapes.Square, Color.clear);
                        sheet.sortingOrder = order;
                        return sheet;
                    }
                    _light = Sheet(DarkOrder + 9);
                    _dark = Sheet(FxOverOrder - 4);
                    (_dim, _coreEdge, _core) = (Sheet(GroundOrder + 3), Sheet(GroundOrder + 4), Sheet(GroundOrder + 5));
                    _drawn = new SpriteRenderer[14];
                    for (int i = 0; i < _drawn.Length; i++) _drawn[i] = Sheet(GroundOrder + 2);
                    (_frame, _exit) = (new SquareLine(View, DarkOrder + 13), new SquareLine(View, DarkOrder + 13));
                    (_calls, _outs, _shuts) = (Lines(3, DarkOrder + 12), Lines(2, DarkOrder + 12), Lines(5, FxOverOrder + 1));
                    _guide = new SquareGuide(View, DarkOrder + 14);
                    _quarters = new SpriteRenderer[4];
                    for (int i = 0; i < 4; i++)
                    {
                        _quarters[i] = Renderer(View._root.transform, "Void unfolds", QuarterOf(), Color.clear);
                        _quarters[i].sortingOrder = GroundOrder + 6;
                    }
                }
                float now = Time.time;
                DrawCore(now, strength);
                DrawWay(now);
                DrawShut(now);
                DrawOpens(now);
            }

            // Where the shaft ends: a small square of nothing that is never gone while the floor hangs over it, and what is loose
            // drawn in to it along the lines of its walls, the longer the nearer; thrown out again as the altar comes back.
            // What lies on the floor goes darker just before a blow, so that its mark is what is seen.
            void DrawCore(float now, float strength)
            {
                float back = now - _openAt, near = 0;
                bool gives = back >= 0 && back < 0.7f, on = strength > 0 || gives;
                foreach (var view in View._client.Hazards())
                    if (View.SceneOf(view.State) == this && view.State.Harmful) near = Mathf.Max(near, view.Progress);
                near = Mathf.Clamp01((near - 0.55f) / 0.3f) * strength;
                float shown = gives ? 1 - back / 0.7f : strength, px = 1f / Sprites.PixelsPerUnit;
                void Lay(SpriteRenderer sheet, Vector3 at, float wide, float high, float turn, Color color)
                {
                    sheet.enabled = on && color.a > 0.01f;
                    sheet.transform.localPosition = at;
                    sheet.transform.localRotation = Quaternion.Euler(0, 0, turn);
                    sheet.transform.localScale = new Vector3(wide * px, high * px, 1);
                    sheet.color = color;
                }
                Lay(_dim, Middle, 2 * Half / px, 2 * Half / px, 0, new Color(0.02f, 0.01f, 0.06f, 0.38f * near));
                float beats = Settings.ReduceMotion ? 0 : Mathf.Sin(now * 5) > 0 ? 1 : 0;
                Lay(_coreEdge, Middle, 19 + 2 * beats, 19 + 2 * beats, 0, Faint(VoidPale, 0.85f * shown));
                Lay(_core, Middle, 15, 15, 0, new Color(0.01f, 0, 0.03f, shown));
                for (int i = 0; i < _drawn.Length; i++)
                {
                    float at = SkillFx.Frac(i * 0.618034f), u = Settings.ReduceMotion ? at : Mathf.Repeat(now * 0.45f + at, 1), way = (i * 360f / _drawn.Length + 9 * (i % 3)) * Mathf.Deg2Rad;
                    float far = gives ? 0.8f + 9 * back / 0.7f * (0.5f + at) : 9 * (1 - u * u) + 0.6f, long_ = gives ? 9 : 3 + 13 * u * u;
                    Lay(_drawn[i], Middle + new Vector3(Mathf.Cos(way), Mathf.Sin(way), 0) * far, long_, 2, way * Mathf.Rad2Deg, Faint(i % 3 == 0 ? VoidIce : VoidViolet, shown * Mathf.Min(1, 5 * u) * (0.8f - 0.4f * near)));
                }
            }

            // The way through while a well is marked.
            void DrawWay(float now)
            {
                HazardState? well = null;
                float progress = 0, size = 0;
                foreach (var view in View._client.Hazards())
                    if (View.SceneOf(view.State) == this && View.BeatOf(view.State) is BossBeat beat && VoidLordArt.WayOf(beat.Id) == "well") (well, progress, size) = (view.State, view.Progress, beat.Size);
                bool on = well.HasValue && Runs && LitDoor() is Vec2;
                _light.enabled = on;
                if (!on)
                {
                    _frame.Hide();
                    _exit.Hide();
                    _guide.Hide();
                    foreach (var line in _calls) line.Hide();
                    foreach (var line in _outs) line.Hide();
                    return;
                }
                bool still = Settings.ReduceMotion;
                var at = At3(LitDoor().Value);
                float since = progress * well.Value.Duration / World.TicksPerSecond, come = Mathf.Clamp01(since / 0.16f), half = size / 2, beats = still ? 0.5f : 0.5f + 0.5f * Mathf.Sin(now * 10);
                // Along with the sides of what is marked round it.
                float turn = well.Value.Direction.Angle * Mathf.Rad2Deg;
                _light.transform.localPosition = at;
                _light.transform.localRotation = Quaternion.Euler(0, 0, turn);
                _light.transform.localScale = new Vector3(size * come, size * come, 1);
                _light.color = new Color(0.8f, 0.66f, 1f, 0.2f + 0.08f * beats);
                _frame.Lay(at, half * (1.5f - 0.5f * come), 3, Faint(VoidPale, 0.95f * come), turn);
                for (int i = 0; i < _calls.Length; i++)
                {
                    // One after another shut on the door.
                    float u = still ? (i + 1) / 4f : Mathf.Repeat(since / 0.8f + i / (float)_calls.Length, 1);
                    _calls[i].Lay(at, half * (1 - u), 2, Faint(i == 0 ? VoidPale : VoidViolet, come * 0.85f * Mathf.Sin(Mathf.PI * u)), turn);
                }
                var toward = LitDoor().Value - View._client.Position;
                if (toward.Length > half) _guide.Lay(At3(toward.Normalized), toward.Length - half + 0.6f, VoidPale, come);
                else _guide.Hide();
                if (OtherDoor() is Vec2 other)
                {
                    var there = At3(other);
                    _exit.Lay(there, 1.05f, 2, Faint(VoidIce, 0.9f * come), 0);
                    for (int i = 0; i < _outs.Length; i++)
                    {
                        float u = still ? 0.5f : Mathf.Repeat(since / 0.8f + i * 0.5f, 1);
                        _outs[i].Lay(there, 1.05f + 1.1f * u, 2, Faint(VoidIce, 0.7f * come * (1 - u)), 0);
                    }
                }
            }

            void DrawShut(float now)
            {
                float age = now - _shutAt;
                bool on = age < ShutSeconds;
                _dark.enabled = on;
                if (on)
                {
                    _dark.transform.localPosition = Middle;
                    _dark.transform.localScale = new Vector3(60, 60, 1);
                    _dark.color = new Color(0.02f, 0.01f, 0.06f, 0.5f * (1 - age / ShutSeconds));
                }
                for (int i = 0; i < _shuts.Length; i++)
                {
                    float u = Mathf.Clamp01((age - 0.035f * i) / 0.32f);
                    if (!on || u <= 0 || u >= 1) _shuts[i].Hide();
                    else _shuts[i].Lay(_well, 15 * (1 - u * u), 5 - 3 * u, Faint(i % 2 == 0 ? VoidPale : VoidViolet, 0.9f), Settings.ReduceMotion ? 0 : 20 * (1 - u));
                }
            }

            // The altar's floor unfolded: a quarter of it, then half, then the whole, the right way up again.
            void DrawOpens(float now)
            {
                float age = now - _openAt, quarter = VoidHolesArt.QuarterSize / (float)Sprites.PixelsPerUnit;
                bool on = age < OpensSeconds;
                float aside = Settings.ReduceMotion ? 1 : Fold(age - 0.08f), down = Settings.ReduceMotion ? 1 : Fold(age - 0.24f);
                for (int i = 0; i < 4; i++)
                {
                    var part = _quarters[i];
                    bool left = i % 2 == 1, top = i >= 2;
                    float x = left ? aside : 1, y = top ? down : 1;
                    part.enabled = on && x > 0.02f && y > 0.02f;
                    if (!part.enabled) continue;
                    part.flipX = left;
                    part.flipY = top;
                    part.transform.localScale = new Vector3(x, y, 1);
                    part.transform.localPosition = Middle + new Vector3((left ? -1 : 1) * quarter / 2 * x, (top ? 1 : -1) * quarter / 2 * y, 0);
                    // Darker while it is on its way over.
                    float lit = 0.55f + 0.45f * Mathf.Min(x, y);
                    part.color = new Color(lit, lit, lit, Mathf.Clamp01(age / 0.05f) * Mathf.Clamp01((OpensSeconds - age) / 0.6f));
                }
            }

            static float Fold(float age) => Mathf.Sin(Mathf.Clamp01(age / 0.16f) * Mathf.PI / 2);
        }
    }
}
