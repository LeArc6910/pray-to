using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The vein eater's two finishers (Docs/Bosses.md 땅속 습격, 갱도 붕괴; what every finisher's place does alike is
    // WorldView.Ultimate.cs, the rules World.VeinEater.Ultimates.cs, the pictures VeinSectionArt.cs and VeinMineArt.cs).
    // His hall is rooms and tunnels: which of it is rock is read off the map, so its walls stay where they are. ----
    sealed partial class WorldView
    {
        partial void VeinEaterUltimates(UltimateBook book)
        {
            book.Add(new VeinSection(this));
            book.Add(new VeinWorking(this));
        }

        // For the playtests: layers slipped, beams come down, lamps still lit and tiles of fallen tunnel shown as safe.
        public int VeinLayersSlipped { get; private set; }
        public int VeinBeams { get; private set; }
        public int VeinLampsLit { get; private set; }
        public int VeinHavens { get; private set; }

        // What both places have: the floor, painted as the map is, and nothing beyond.
        abstract class VeinPlace : UltimateScene
        {
            protected const int Low = GroundOrder - 1, Over = ScarOrder + 2;
            const float Painted = VeinSectionArt.Across * ChunkTiles / 2 - 0.4f;
            const int Tiles = VeinSectionArt.Across * 8 + 8;

            readonly SpriteRenderer[] _ground = new SpriteRenderer[VeinSectionArt.Across * VeinSectionArt.Across], _beyond = new SpriteRenderer[4];
            readonly int[] _hash = new int[VeinSectionArt.Across * VeinSectionArt.Across];
            bool[,] _rock;
            // The corner of the tile the middle is in: the pictures are laid by whole tiles.
            Vector3 _corner;
            float _readAt = -100;
            // They outlast the place: its earth lies over the hall as it comes back.
            protected VeinHeaps Heaps;
            bool _laid, _made;

            protected VeinPlace(WorldView view, string attack) : base(view, VeinId, attack) { }

            public override bool Own(BossBeat beat) => true;
            protected abstract Rgba Beyond { get; }
            protected abstract PixelImage Floor(int cx, int cy, System.Func<int, int, bool> rock);

            // A beat landing; true when all there is to see of it is its own.
            public abstract bool Landed(HazardState hazard, BossBeat beat, bool once);
            protected abstract void Lays(float strength);

            // Tiles from the corner, y down as the pictures have it.
            protected bool Rock(int x, int y)
            {
                int i = x + Tiles / 2, j = y + Tiles / 2;
                return _rock == null || i < 0 || j < 0 || i >= Tiles || j >= Tiles || _rock[i, j];
            }

            protected bool RockAt(Vector3 at) => Rock(Mathf.FloorToInt(at.x - _corner.x), -1 - Mathf.FloorToInt(at.y - _corner.y));

            Sprite Chunk(int i)
            {
                int x = i % VeinSectionArt.Across, y = i / VeinSectionArt.Across;
                return Sprites.Centered($"fx/{Attack}/floor/{x}{y}/{_hash[i]}", () => Floor(x, y, Rock));
            }

            protected override void Plan() => Read();

            void Read()
            {
                _readAt = Time.time;
                var map = View._client.Map;
                if (map == null) return;
                var middle = Middle;
                foreach (var body in View._others.Values)
                    if (body.Kind == BodyKind.Boss && body.Id == VeinId) middle = View.ArenaFocus(new Vec2(body.Position.x, body.Position.y));
                _corner = new Vector3(Mathf.Floor(middle.x), Mathf.Floor(middle.y), 0);
                var rock = new bool[Tiles, Tiles];
                for (int y = 0; y < Tiles; y++)
                    for (int x = 0; x < Tiles; x++)
                    {
                        int mx = (int)_corner.x + x - Tiles / 2, my = (int)_corner.y - 1 - (y - Tiles / 2);
                        rock[x, y] = !map.InBounds(mx, my) || map.IsSolid(mx, my);
                    }
                _rock = rock;
                for (int i = 0; i < _hash.Length; i++)
                {
                    int hash = 17, left = i % VeinSectionArt.Across * 8 + 4, up = i / VeinSectionArt.Across * 8 + 4;
                    for (int y = up - 2; y < up + 10; y++)
                        for (int x = left - 2; x < left + 10; x++) hash = unchecked(hash * 31 + (rock[x, y] ? 1 : 0));
                    if (_hash[i] == hash) continue;
                    _hash[i] = hash;
                    int chunk = i;
                    Ready(() => Chunk(chunk));
                }
            }

            protected override void Begins()
            {
                Read();
                Opens();
            }

            protected virtual void Opens() { }

            protected sealed override void Moves(float strength)
            {
                // A wall taken down before it begins.
                if (strength <= 0 && Time.time - _readAt > 1.5f) Read();
                if (strength > 0 || _laid) LaysAll(strength);
            }

            // Every frame, on or off (DrawTrenches): what goes on after it, and nothing left of it with its boss gone.
            public virtual void Rests()
            {
                if (Shown <= 0 && _laid) LaysAll(0);
                Heaps?.Show();
            }

            void LaysAll(float strength)
            {
                if (!_made)
                {
                    _made = true;
                    for (int i = 0; i < _ground.Length; i++)
                    {
                        _ground[i] = Renderer(View._root.transform, Attack + " ground", null, Color.clear);
                        _ground[i].sortingOrder = Low;
                    }
                    for (int i = 0; i < _beyond.Length; i++)
                    {
                        _beyond[i] = Renderer(View._root.transform, Attack + " beyond", Shapes.Square, Color.clear);
                        _beyond[i].sortingOrder = RoundOrder;
                        _beyond[i].transform.localScale = i < 2 ? new Vector3(100, 40, 1) : new Vector3(40, 2 * Painted, 1);
                    }
                }
                _laid = strength > 0;
                for (int i = 0; i < _ground.Length; i++)
                {
                    _ground[i].enabled = _laid;
                    if (!_laid) continue;
                    _ground[i].sprite = Chunk(i);
                    _ground[i].color = new Color(1, 1, 1, strength);
                    _ground[i].transform.localPosition = _corner + new Vector3((i % VeinSectionArt.Across - 2) * ChunkTiles, (2 - i / VeinSectionArt.Across) * ChunkTiles, 0);
                }
                var far = Beyond;
                for (int i = 0; i < _beyond.Length; i++)
                {
                    var way = i == 0 ? Vector3.up : i == 1 ? Vector3.down : i == 2 ? Vector3.left : Vector3.right;
                    _beyond[i].enabled = _laid;
                    _beyond[i].transform.localPosition = _corner + way * (Painted + 20);
                    _beyond[i].color = new Color(far.R / 255f, far.G / 255f, far.B / 255f, strength);
                }
                Lays(strength);
            }

            protected SpriteRenderer Made(string name, int order)
            {
                var made = Renderer(View._root.transform, Attack + " " + name, null, Color.clear);
                made.sortingOrder = order;
                made.enabled = false;
                return made;
            }

            protected static float Eased(float t) => 1 - (1 - Mathf.Clamp01(t)) * (1 - Mathf.Clamp01(t));
        }

        // Heaps of earth standing up out of the floor and going down again, each at its own moment.
        sealed class VeinHeaps
        {
            const float Up = 0.16f;
            readonly WorldView _view;
            readonly bool _mine;
            readonly List<SpriteRenderer> _renderers = new List<SpriteRenderer>();
            readonly List<(Vector3 At, float From, int Kind)> _heaps = new List<(Vector3, float, int)>();
            float _stands = 0.3f;

            public VeinHeaps(WorldView view, bool mine) => (_view, _mine) = (view, mine);

            public static Sprite Picture(int kind, int step, bool mine) => Sprites.Centered($"fx/veinheap/{(mine ? 1 : 0)}/{kind}/{step}", () => VeinSectionArt.Heap(kind, step, mine));

            // Over all of the floor but where it may not, wait seconds later for each tile from the middle.
            public void Rise(Vector3 middle, float reach, System.Func<Vector3, bool> bare, System.Func<float, float> wait, float stands)
            {
                _heaps.Clear();
                _stands = stands;
                const float apart = 2.1f;
                int rows = Mathf.CeilToInt(reach / apart);
                for (int y = rows; y >= -rows; y--)
                    for (int x = -rows; x <= rows; x++)
                    {
                        int seed = x * 31 + y * 17;
                        var at = middle + new Vector3((x + (y & 1) * 0.5f) * apart + 0.35f * Mathf.Sin(seed * 2.4f), y * apart + 0.35f * Mathf.Cos(seed * 1.7f), 0);
                        float far = Vector3.Distance(at, middle);
                        if (far < reach && bare(at)) _heaps.Add((at, Time.time + wait(far), (seed & 0x7FFFFFFF) % 3));
                    }
                while (_renderers.Count < _heaps.Count)
                {
                    var made = Renderer(_view._root.transform, "Vein heap", null, Color.clear);
                    _renderers.Add(made);
                }
                // The nearer over the farther.
                for (int i = 0; i < _heaps.Count; i++) _renderers[i].sortingOrder = ScarOrder + 2 + Mathf.Min(8, i * 9 / _heaps.Count);
            }

            public void Show()
            {
                for (int i = 0; i < _renderers.Count; i++)
                {
                    float age = i < _heaps.Count ? Time.time - _heaps[i].From : -1, gone = Mathf.Clamp01((age - Up - _stands) / 0.35f);
                    bool on = _renderers[i].enabled = age >= 0 && gone < 1;
                    if (!on) continue;
                    var (at, _, kind) = _heaps[i];
                    int most = VeinSectionArt.HeapSteps - 1, step = gone > 0.5f ? 1 : gone > 0 ? 2 : Mathf.Min(most, Mathf.FloorToInt(age / Up * most));
                    _renderers[i].sprite = Picture(kind, step, _mine);
                    _renderers[i].flipX = (i & 1) == 0;
                    _renderers[i].color = new Color(1, 1, 1, 1 - gone);
                    _renderers[i].transform.localPosition = at + new Vector3(0, 0.55f, 0);
                }
            }

            public void Stop() => _heaps.Clear();
        }

        // 땅속 습격: the ground cut open, its layers in waves, the ore shining in the rock. The layers slip past each other;
        // at the last the floor splits the eight ways the rocks will fly, and earth falls in over all of it.
        sealed class VeinSection : VeinPlace
        {
            const int SlabParts = 5, Glints = 26;
            const float SlipSeconds = 0.6f, SlipsBy = 3.4f;
            readonly List<SpriteRenderer> _slabs = new List<SpriteRenderer>(), _glints = new List<SpriteRenderer>();
            readonly List<(float Y, float Wide, float Since, int Side)> _slips = new List<(float, float, float, int)>();
            SpriteRenderer _split;
            int _slipped;

            public VeinSection(WorldView view) : base(view, "burrow") { }

            public override Color Edge => new Color(0.86f, 0.66f, 0.42f);
            public override bool Last(BossBeat beat) => beat.Id == "rise";
            protected override Rgba Beyond => VeinSectionArt.Beyond;
            protected override PixelImage Floor(int cx, int cy, System.Func<int, int, bool> rock) => VeinSectionArt.Floor(cx, cy, rock);

            // A wall of earth with the name dug out of it, and the vein lit in what is dug.
            protected override NameCut Cut => new NameCut
            {
                Key = "veinearth", Style = LetterStyle.Heavy, MarginX = 18, MarginY = 13, Picture = VeinSectionArt.Name, Comes = new[] { 0, 0.07f, 0.14f, 0.21f, 0.28f, 0.37f },
                Back = new Color(0.12f, 0.08f, 0.065f, 0.95f), Line = new Color(0.62f, 0.46f, 0.3f), Streak = new Color(0.55f, 0.4f, 0.27f, 0.32f), StreakToo = new Color(0.36f, 0.26f, 0.19f, 0.42f),
                Drift = 0.2f, Sounds = Sound.VeinSlab, SoundsAt = 1,
            };

            static Sprite Slab(int part, int tall) => Sprites.Centered($"fx/veinslab/{part}/{tall}", () => VeinSectionArt.Slab(part, tall));
            static Sprite Split(int step) => Sprites.Centered($"fx/veinsplit/{step}", () => VeinSectionArt.Split(step));
            static Sprite Glint(int kind, int frame) => Sprites.Centered($"fx/veinglint/{kind}/{frame}", () => VeinSectionArt.Glint(kind, frame));

            protected override void Plan()
            {
                base.Plan();
                foreach (var beat in new[] { 3.6f, 3.8f, 4.4f })
                    for (int i = 0; i < SlabParts; i++)
                    {
                        int part = i, tall = Mathf.RoundToInt(beat * 16);
                        Ready(() => Slab(part, tall));
                    }
                for (int i = 0; i < 3; i++)
                {
                    int step = i;
                    Ready(() => Split(step));
                    for (int k = 0; k < VeinSectionArt.HeapSteps; k++)
                    {
                        int height = k;
                        Ready(() => VeinHeaps.Picture(step, height, false));
                    }
                }
            }

            protected override void Opens()
            {
                _slips.Clear();
                Heaps?.Stop();
                _slipped = 0;
            }

            public override bool Landed(HazardState hazard, BossBeat beat, bool once)
            {
                if (!beat.Id.EndsWith("strata", System.StringComparison.Ordinal)) return false;
                // Every other layer the other way: that is what tears between them.
                _slips.Add((hazard.Position.Y, hazard.Width, Time.time, (_slipped++ & 1) == 0 ? 1 : -1));
                View.VeinLayersSlipped++;
                float seam = hazard.Position.Y + hazard.Width / 2;
                View.AddBossFx(BossFx.VeinTeeth, new Vector3(Middle.x, seam, 0), new BossContext { Ramp = FxRamp.Spirit, Size = 10 * Ppu, Seed = hazard.Id & 0xFFFF });
                if (!once) return true;
                if (Settings.ScreenShake)
                {
                    if (Feel.HitStop) View._hitStop = Mathf.Max(View._hitStop, 0.05f);
                    View._shake = Mathf.Max(View._shake, 0.45f);
                }
                View.Hear(Sound.VeinSlab, Middle, 1);
                return true;
            }

            protected override void Ends(bool whole)
            {
                if (!whole) return;
                // Earth in from the rim to where he stands.
                Heaps ??= new VeinHeaps(View, false);
                Heaps.Rise(Middle, 15, at => !RockAt(at), far => 0.1f + 0.35f * (1 - far / 15), 0.35f);
                View.Hear(Sound.VeinFall, Middle, 0.9f);
            }

            protected override void Lays(float strength)
            {
                int shown = 0;
                _slips.RemoveAll(s => Time.time - s.Since > SlipSeconds);
                foreach (var (y, wide, since, side) in _slips)
                {
                    float u = (Time.time - since) / SlipSeconds, by = Settings.ReduceMotion ? 0 : SlipsBy * Eased(u) * side;
                    int tall = Mathf.RoundToInt(wide * 16);
                    for (int i = 0; i < SlabParts; i++, shown++)
                    {
                        if (shown == _slabs.Count) _slabs.Add(Made("slab", Over));
                        _slabs[shown].enabled = true;
                        _slabs[shown].sprite = Slab(i, tall);
                        _slabs[shown].color = new Color(1, 1, 1, strength * (1 - Mathf.Clamp01((u - 0.35f) / 0.65f)));
                        _slabs[shown].transform.localPosition = new Vector3(Middle.x + (i - SlabParts / 2) * ChunkTiles + by, y, 0);
                    }
                }
                for (; shown < _slabs.Count; shown++) _slabs[shown].enabled = false;
                Glitters(strength);
                Splits(strength);
            }

            // The ore in the rock catches the light, a piece at a time.
            void Glitters(float strength)
            {
                int shown = 0;
                for (int gy = -7; gy <= 7 && strength > 0; gy++)
                    for (int gx = -6; gx <= 6 && shown < Glints; gx++)
                    {
                        if (!(VeinSectionArt.OreIn(gx, gy) is (float x, float y, int kind))) continue;
                        if (!Rock(Mathf.FloorToInt(x / 16), Mathf.FloorToInt(y / 16))) continue;
                        float beat = Mathf.Repeat(Time.time * 0.55f + PixelNoise.Value(gx, gy, 7136), 1);
                        if (shown == _glints.Count) _glints.Add(Made("glint", Low + 1));
                        var one = _glints[shown++];
                        one.enabled = Settings.ReduceMotion || beat < 0.4f;
                        if (!one.enabled) continue;
                        one.sprite = Glint(kind, Settings.ReduceMotion ? 1 : beat < 0.1f || beat > 0.3f ? 0 : 1);
                        one.color = new Color(1, 1, 1, strength);
                        one.transform.localPosition = new Vector3(Mathf.Floor(Middle.x) + x / 16, Mathf.Floor(Middle.y) - y / 16, 0);
                    }
                for (; shown < _glints.Count; shown++) _glints[shown].enabled = false;
            }

            void Splits(float strength)
            {
                HazardView? coming = null;
                if (strength > 0)
                    foreach (var view in View._client.Hazards())
                        if (view.State.Beat != 0 && View.SceneOf(view.State) == this && View.BeatOf(view.State)?.Id == "rise") coming = view;
                if (_split == null)
                {
                    if (coming == null) return;
                    _split = Made("split", DarkOrder + 11);
                }
                _split.enabled = coming != null;
                if (!(coming is HazardView up)) return;
                _split.sprite = Split(Mathf.Clamp(Mathf.FloorToInt(up.Progress * 3.6f), 0, 2));
                _split.transform.localPosition = new Vector3(up.State.Position.X, up.State.Position.Y, 0);
                _split.color = new Color(1, 1, 1, strength * (Settings.ReduceMotion ? 0.9f : 0.78f + 0.22f * Mathf.Sin(Time.time * 18)));
            }
        }

        // 갱도 붕괴: the working, its lamps going out one by one as it comes down, the last of them as all that was never dug
        // heaves up. When it is over there is daylight at the end of it.
        sealed class VeinWorking : VeinPlace
        {
            const int BeamsKept = 12;
            // Where the lamps hang (tiles from the middle, y up): each goes up to the rock over it. The last to go out is last.
            static readonly Vector2[] Hooks = { new Vector2(-3, -12), new Vector2(3, -12), new Vector2(-11, 4), new Vector2(11, 4), new Vector2(0, 11), new Vector2(-4.5f, 2), new Vector2(4.5f, 2) };
            readonly SpriteRenderer[] _lamps = new SpriteRenderer[Hooks.Length], _glows = new SpriteRenderer[Hooks.Length];
            readonly Vector3[] _hung = new Vector3[Hooks.Length];
            readonly float[] _out = new float[Hooks.Length];
            readonly List<(SpriteRenderer Renderer, float Since)> _beams = new List<(SpriteRenderer, float)>();
            SpriteRenderer _day;
            int _fallen, _dark;
            float _dayAt = -100;

            public VeinWorking(WorldView view) : base(view, "cave_in") { }

            public override Color Edge => new Color(0.95f, 0.68f, 0.34f);
            // Darker with every lamp that goes out.
            public override float Dark => 0.05f + 0.02f * _dark;
            // The ground heaves up twice: it is over with the second.
            public override bool Last(BossBeat beat) => IsStorm(beat) && Since > World.AnnounceSeconds + beat.At + beat.Tell + beat.Every * 0.5f;
            protected override Rgba Beyond => VeinMineArt.Beyond;
            protected override PixelImage Floor(int cx, int cy, System.Func<int, int, bool> rock) => VeinMineArt.Floor(cx, cy, rock);

            // In the dark, a lamp carried past the letters; at the last all of them are lit.
            protected override NameCut Cut => new NameCut
            {
                Key = "veinmine", Style = LetterStyle.Heavy, MarginX = 16, MarginY = 15, Picture = VeinMineArt.Name, Comes = new[] { 0, 0.08f, 0.16f, 0.24f, 0.32f, 0.4f },
                Back = new Color(0.035f, 0.03f, 0.05f, 0.97f), Line = new Color(0.55f, 0.36f, 0.16f), Streak = new Color(0.3f, 0.2f, 0.12f, 0.35f), StreakToo = new Color(0.18f, 0.16f, 0.2f, 0.5f),
                Drift = 0, Sounds = Sound.VeinLamp, SoundsAt = 5,
            };

            static Sprite Lamp(int frame) => Sprites.Centered($"fx/veinlamp/{frame}", () => VeinMineArt.Lamp(frame));
            static Sprite Glow() => Sprites.Centered("fx/veinlampglow", VeinMineArt.Glow);
            static Sprite Beam(int frame) => Sprites.Centered($"fx/veinbeam/{frame}", () => VeinMineArt.Beam(frame));
            static Sprite Day() => Sprites.Centered("fx/veinday", VeinMineArt.Day);

            protected override void Plan()
            {
                base.Plan();
                for (int i = 0; i < 3; i++)
                {
                    int one = i;
                    Ready(() => Lamp(one));
                    Ready(() => Beam(one));
                    for (int k = 0; k < VeinSectionArt.HeapSteps; k++)
                    {
                        int height = k;
                        Ready(() => VeinHeaps.Picture(one, height, true));
                    }
                }
                Ready(Glow);
                Ready(Day);
            }

            protected override void Opens()
            {
                (_fallen, _dark, _dayAt) = (0, 0, -100);
                Heaps?.Stop();
                for (int i = 0; i < Hooks.Length; i++)
                {
                    _out[i] = -1;
                    var at = Middle + (Vector3)Hooks[i];
                    for (int up = 0; up < 14 && !RockAt(at); up++) at.y += 1;
                    _hung[i] = new Vector3(at.x, Mathf.Floor(at.y), 0);
                }
            }

            public override bool Landed(HazardState hazard, BossBeat beat, bool once)
            {
                bool storm = IsStorm(beat);
                if (once && beat.Id != "dig" && !storm && ++_fallen % 2 == 0 && _dark < Hooks.Length - 1) PutOut();
                if (beat.Id == "timber")
                {
                    Falls(hazard);
                    return true;
                }
                if (!storm) return false;
                if (_dark < Hooks.Length) PutOut();
                var spared = View.VeinSparedBy(hazard);
                Heaps ??= new VeinHeaps(View, true);
                Heaps.Rise(Middle, 17, at => !RockAt(at) && !Near(spared, at), far => far / 34, 0.28f);
                if (Settings.ScreenShake)
                {
                    if (Feel.HitStop) View._hitStop = Mathf.Max(View._hitStop, 0.07f);
                    View._shake = Mathf.Max(View._shake, 0.6f);
                }
                View.Hear(Sound.VeinFall, Middle, 1);
                View.Hear(Sound.Boom, Middle, 0.7f);
                return true;
            }

            static bool Near(HashSet<(int X, int Y)> spared, Vector3 at)
            {
                int x = Mathf.FloorToInt(at.x), y = Mathf.FloorToInt(at.y);
                return spared.Contains((x, y)) || spared.Contains((x + 1, y)) || spared.Contains((x - 1, y)) || spared.Contains((x, y + 1)) || spared.Contains((x, y - 1));
            }

            void PutOut()
            {
                _out[_dark] = Time.time;
                View.Chips(_hung[_dark] + new Vector3(0, 0.5f, 0), Vector3.up, FxRamp.Dust, 3, 12, 60);
                View.Hear(Sound.VeinLamp, _hung[_dark], 0.6f);
                _dark++;
            }

            // A beam of the roof along its mark.
            void Falls(HazardState hazard)
            {
                View.VeinBeams++;
                var along = new Vector3(hazard.Direction.X, hazard.Direction.Y, 0);
                var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
                var beam = _beams.Count < BeamsKept ? Made("beam", Over) : _beams[0].Renderer;
                if (_beams.Count >= BeamsKept) _beams.RemoveAt(0);
                _beams.Add((beam, Time.time));
                beam.transform.localPosition = at + along * (hazard.Size / 2);
                beam.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg);
                // Splinters along its grain, from where the two props stood and from where it broke.
                for (int i = 0; i < 3; i++)
                    View.AddBossFx(BossFx.VeinSplint, at + along * (hazard.Size * (0.06f + 0.44f * i)), new BossContext { Ramp = FxRamp.Dust, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = 2 * Ppu, Seed = hazard.Id + i & 0xFFFF });
                if (Settings.ScreenShake)
                {
                    if (Feel.HitStop) View._hitStop = Mathf.Max(View._hitStop, 0.04f);
                    View._shake = Mathf.Max(View._shake, 0.4f);
                }
                View.Hear(Sound.VeinTimber, at + along * (hazard.Size / 2), 1);
            }

            protected override void Ends(bool whole)
            {
                if (whole) _dayAt = Time.time;
            }

            protected override void Lays(float strength)
            {
                int lit = 0;
                for (int i = 0; i < Hooks.Length; i++)
                {
                    if (_lamps[i] == null)
                    {
                        _glows[i] = Made("glow", Low + 1);
                        _lamps[i] = Made("lamp", Low + 2);
                    }
                    _lamps[i].enabled = _glows[i].enabled = strength > 0;
                    if (strength <= 0) continue;
                    float age = _out[i] < 0 ? -1 : Time.time - _out[i];
                    // It gutters before it goes.
                    bool burns = age < 0 || age < 0.24f && Mathf.FloorToInt(age * 25) % 2 == 0;
                    if (age < 0) lit++;
                    _lamps[i].sprite = Lamp(burns ? Settings.ReduceMotion ? 0 : Mathf.FloorToInt(Time.time * 6 + i * 1.7f) & 1 : 2);
                    _lamps[i].color = new Color(1, 1, 1, strength);
                    _lamps[i].transform.localPosition = _hung[i] + new Vector3(0, 0.55f, 0);
                    _glows[i].sprite = Glow();
                    _glows[i].enabled = burns;
                    _glows[i].color = new Color(1, 0.72f, 0.36f, strength * (Settings.ReduceMotion ? 0.85f : 0.82f + 0.08f * Mathf.Sin(Time.time * 7 + i * 2)));
                    _glows[i].transform.localPosition = _hung[i] + new Vector3(0, -1.1f, 0);
                }
                View.VeinLampsLit = lit;
                foreach (var (beam, since) in _beams)
                {
                    float age = Time.time - since;
                    beam.enabled = strength > 0 && age < 1.5f;
                    beam.sprite = Beam(age < 0.07f ? 0 : age < 0.15f ? 1 : 2);
                    beam.color = new Color(1, 1, 1, strength * (1 - Mathf.Clamp01((age - 0.55f) / 0.95f)));
                }
            }

            public override void Rests()
            {
                base.Rests();
                float day = Time.time - _dayAt;
                if (_day == null && day < 1) _day = Made("daylight", Over + 9);
                if (_day == null) return;
                _day.enabled = day < 1.5f;
                _day.sprite = Day();
                _day.color = new Color(1, 1, 1, Mathf.Clamp01(day / 0.2f) * (1 - Mathf.Clamp01((day - 0.6f) / 0.9f)));
                _day.transform.localPosition = Middle + new Vector3(0, -5, 0);
            }
        }

        // ---- the ground that has fallen in, all that is safe as the rest heaves up (World.VeinEater.Ultimates.cs) ----

        readonly List<SpriteRenderer> _havens = new List<SpriteRenderer>();
        readonly HashSet<(int X, int Y)> _veinSparedLast = new HashSet<(int X, int Y)>();
        int _veinHeave, _veinTaught, _veinSparedHash;
        const int HavenBanners = 2;
        // Over what lands, under whoever stands there.
        const int HavenEdgeOrder = ReadsOrder + 1;
        readonly List<SpriteRenderer> _havenEdges = new List<SpriteRenderer>();

        // What was safe from that one: by the time it has landed the next may be on the floor, with less left.
        HashSet<(int X, int Y)> VeinSparedBy(HazardState hazard) => hazard.Id == _veinHeave ? _stormSpared : _veinSparedLast;

        // The same cut in the warning's red as the gate twins' storm has (CutShelters), and a bright edge round it.
        void DrawHavens()
        {
            HazardState? heave = null;
            foreach (var view in _client.Hazards())
                if (view.State.Beat != 0 && IsStorm(BeatOf(view.State)) && SceneOf(view.State) is VeinWorking && (heave is null || view.State.TicksLeft > heave.Value.TicksLeft)) heave = view.State;
            foreach (var scene in Ultimates) if (scene is VeinPlace place) place.Rests();
            int shown = 0, edges = 0;
            if (heave is HazardState coming)
            {
                if (coming.Id != _veinHeave)
                {
                    _veinSparedLast.Clear();
                    _veinSparedLast.UnionWith(_stormSpared);
                    _veinHeave = coming.Id;
                    if (_veinTaught++ < HavenBanners) ShowBanner("안 판 땅이 솟는다! 무너진 길 위만 안전하다");
                }
                _stormSpared.Clear();
                foreach (var pair in _trenches) if (pair.Value.GoneAt < 0) _stormSpared.Add(pair.Key);
                int hash = coming.Id;
                foreach (var (x, y) in _stormSpared) hash = unchecked(hash + (x * 73856093 ^ y * 19349663));
                if (hash != _veinSparedHash)
                {
                    _veinSparedHash = hash;
                    _stormGround = (_stormGround + 1) & 0xFFFF;
                }
                float left = coming.TicksLeft / (float)World.TicksPerSecond;
                int frame = Settings.ReduceMotion ? 0 : Mathf.FloorToInt(Time.time * (left < 0.5f ? 14 : 7)) & 1;
                foreach (var (x, y) in _stormSpared)
                {
                    if (shown == _havens.Count)
                    {
                        var made = Renderer(_root.transform, "Vein haven", null, Color.white);
                        made.sortingOrder = ShelterOrder;
                        _havens.Add(made);
                    }
                    int mask = (_stormSpared.Contains((x + 1, y)) ? 1 : 0) | (_stormSpared.Contains((x, y + 1)) ? 2 : 0)
                        | (_stormSpared.Contains((x - 1, y)) ? 4 : 0) | (_stormSpared.Contains((x, y - 1)) ? 8 : 0)
                        // Corners, for where the way narrows and round a tile that is not of it.
                        | (_stormSpared.Contains((x + 1, y + 1)) ? 16 : 0) | (_stormSpared.Contains((x - 1, y + 1)) ? 32 : 0)
                        | (_stormSpared.Contains((x - 1, y - 1)) ? 64 : 0) | (_stormSpared.Contains((x + 1, y - 1)) ? 128 : 0);
                    var tile = _havens[shown++];
                    tile.enabled = true;
                    tile.sprite = Sprites.Centered($"fx/veinhaven/{mask}/{frame}", () => VeinMineArt.Haven(mask, frame));
                    tile.transform.localPosition = new Vector3(x + 0.5f, y + 0.5f, 0);
                    if (mask == 255) continue;
                    // Its edge again over whatever falls there, so that it is never broken.
                    if (edges == _havenEdges.Count)
                    {
                        var made = Renderer(_root.transform, "Vein haven edge", null, Color.white);
                        made.sortingOrder = HavenEdgeOrder;
                        _havenEdges.Add(made);
                    }
                    var rim = _havenEdges[edges++];
                    rim.enabled = true;
                    rim.sprite = Sprites.Centered($"fx/veinhavenedge/{mask}/{frame}", () => VeinMineArt.Haven(mask, frame, true));
                    rim.transform.localPosition = tile.transform.localPosition;
                }
            }
            for (int i = shown; i < _havens.Count; i++) _havens[i].enabled = false;
            for (int i = edges; i < _havenEdges.Count; i++) _havenEdges[i].enabled = false;
            VeinHavens = shown;
        }
    }
}
