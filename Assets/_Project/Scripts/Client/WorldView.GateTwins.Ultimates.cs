using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The gate twins' two finishers (what every finisher's place does alike is WorldView.Ultimate.cs, the rules
    // World.GateTwins.Ultimates.cs). Everything in both is in two halves, the left the frost's and the right the ash's. ----
    sealed partial class WorldView
    {
        partial void GateTwinsUltimates(UltimateBook book)
        {
            book.Add(new MirrorScene(this));
            book.Add(new VowScene(this));
        }

        // What of the vow is under the doors themselves: the sill they shut on, which falls with each.
        static bool IsVowSill(string beat) => beat != null && beat.StartsWith("sill");
        static bool IsVowDoor(string beat) => beat != null && beat.StartsWith("door");
        static bool IsGlassCrack(string beat) => beat != null && (beat.StartsWith("crack") || beat == "break");

        int _vowDrawn = -10;
        // Whether the vow's place draws this mark itself. (Without that place, as when a mark is laid by hand, it is a mark
        // like any other.)
        bool VowDraws(HazardState hazard)
        {
            if (hazard.Beat == 0 || Time.frameCount - _vowDrawn > 2) return false;
            string beat = BeatOf(hazard)?.Id;
            return (IsVowDoor(beat) || IsVowSill(beat)) && SceneOf(hazard) is VowScene;
        }

        // The marks under the glass: edged in the colour of the night they come out of, over the warning's own red. Only the
        // next has both its sides whole, those after it broken lines; the glass's own axis is but a thin one, and none runs
        // through one's own ring on the floor.
        void RimeEdge(ShapeLayer layer, HazardState hazard)
        {
            if (hazard.Beat == 0 || !(SceneOf(hazard) is MirrorScene)) return;
            string beat = BeatOf(hazard)?.Id;
            if (beat == "rim") return;
            bool glass = IsGlassCrack(beat), next = IsNextMark(hazard), ember = IsEmber(BlowOf(hazard).Boss);
            Color bright = glass ? Color.white : TwinBright(ember), deep = glass ? new Color(0.8f, 0.86f, 0.95f) : TwinColor(ember);
            var field = layer.Field;
            float per = Sprites.PixelsPerUnit / (float)field.Scale;
            for (int y = 0; y < field.Height; y++)
                for (int x = 0; x < field.Width; x++)
                {
                    int depth = field.Depth[y * field.Width + x];
                    if (depth < 1 || depth > 3) continue;
                    var color = depth == 1 ? bright : deep;
                    int at = ((field.Height - 1 - y) * field.Width + x) * 4;
                    (layer.Buffer[at], layer.Buffer[at + 1], layer.Buffer[at + 2]) = ((byte)(color.r * 255), (byte)(color.g * 255), (byte)(color.b * 255));
                    bool gap = glass || !next && (field.Fill[y * field.Width + x] / 7 & 1) == 1;
                    bool feet = _self != null && AtOwnFeet(hazard.Position.X + (x + 0.5f - field.OriginX) / per, hazard.Position.Y + (field.OriginY - y - 0.5f) / per);
                    layer.Buffer[at + 3] = (byte)(feet ? 0 : gap ? depth == 1 ? 110 : 60 : depth == 3 ? 150 : 242);
                }
        }

        // And what is not the next to fall is held back a little, so the next is read first.
        void DimGlassMark(ShapeLayer layer, HazardState hazard)
        {
            if (hazard.Beat == 0 || !(SceneOf(hazard) is MirrorScene)) return;
            float left = hazard.TicksLeft * World.TickSeconds, first = left;
            foreach (var view in _client.Hazards())
                if (view.State.Beat != 0 && SceneOf(view.State) is MirrorScene) first = Mathf.Min(first, view.State.TicksLeft * World.TickSeconds);
            layer.Renderer.color = new Color(1, 1, 1, left - first < 0.3f ? 1 : 0.5f);
        }

        // What both have: a floor as wide as the hall, a dark round it whose two sides are the two nights', and when the last
        // of it fell (the bodies come down with it, AnimateGateTwin).
        abstract class TwinScene : UltimateScene
        {
            protected const float HallWide = 14.5f, HallHigh = 10;
            public float StruckAt { get; protected set; } = -100;

            protected TwinScene(WorldView view, string attack) : base(view, "gate_twins", attack) { }

            protected static Color Of(Rgba c, float alpha = 1) => new Color(c.R / 255f, c.G / 255f, c.B / 255f, alpha);

            protected void Hall(string key, int across, int down, System.Func<int, int, PixelImage> floor)
            {
                for (int y = 0; y < down; y++)
                    for (int x = 0; x < across; x++)
                    {
                        int cx = x, cy = y;
                        Piece(key + " ground", () => Sprites.Centered($"fx/{key}/{cx}{cy}", () => floor(cx, cy)), new Vector3((cx - (across - 1) / 2f) * ChunkTiles, ((down - 1) / 2f - cy) * ChunkTiles, 0), GroundOrder);
                    }
            }

            protected void Nights(string key, Color left, Color right, float alpha)
            {
                System.Func<Sprite> shore = () => Sprites.Centered("fx/ultimate/shore", UltimateArt.Shore);
                float beyond = ShoreTiles + 20;
                foreach (int up in new[] { 1, -1 })
                {
                    for (int k = 0; k < 4; k++)
                        Piece(key + " shore", shore, new Vector3((k - 1.5f) * ChunkTiles, up * (HallHigh + ShoreTiles / 2), 0), RoundOrder, alpha, tint: k < 2 ? left : right, turn: up > 0 ? 0 : 180);
                    foreach (int side in new[] { -1, 1 })
                        Piece(key, () => Shapes.Square, new Vector3(side * 25, up * (HallHigh + beyond), 0), RoundOrder, alpha, tint: side < 0 ? left : right, scale: new Vector3(50, 40, 1));
                }
                foreach (int side in new[] { -1, 1 })
                {
                    // Cut to the hall's own height, so that no corner is laid over twice.
                    for (int k = 0; k < 5; k++)
                        Piece(key + " shore", shore, new Vector3(side * (HallWide + ShoreTiles / 2), (k - 2) * 4, 0), RoundOrder, alpha, tint: side < 0 ? left : right, turn: side < 0 ? 90 : 270, scale: new Vector3(4 / ChunkTiles, 1, 1));
                    Piece(key, () => Shapes.Square, new Vector3(side * (HallWide + beyond), 0, 0), RoundOrder, alpha, tint: side < 0 ? left : right, scale: new Vector3(40, 2 * HallHigh, 1));
                }
            }

            // Its own marks still to land.
            protected IEnumerable<(HazardState Hazard, string Beat, float Left)> Marks()
            {
                foreach (var view in View._client.Hazards())
                    if (view.State.Beat != 0 && View.SceneOf(view.State) == this && View.BeatOf(view.State) is BossBeat beat)
                        yield return (view.State, beat.Id, beat.Tell * (1 - view.Progress));
            }

            // Three grains running from the player's feet to a place out of the picture that is safe; none to one in it.
            readonly SpriteRenderer[] _grains = new SpriteRenderer[3];
            protected void Lead(Vector3? to, Color color)
            {
                var from = View._self.Root.localPosition;
                var way = (to ?? from) - from;
                float high = View._camera.orthographicSize - 1, wide = View._camera.orthographicSize * View._camera.aspect - 1;
                bool on = to.HasValue && (Mathf.Abs(way.x) > wide || Mathf.Abs(way.y) > high);
                for (int i = 0; i < _grains.Length; i++)
                {
                    if (_grains[i] == null)
                    {
                        if (!on) return;
                        _grains[i] = Renderer(View._root.transform, "Twin guide", Shapes.Square, Color.clear);
                        _grains[i].sortingOrder = DarkOrder + 14;
                    }
                    _grains[i].enabled = on;
                    if (!on) continue;
                    float run = Settings.ReduceMotion ? 0.5f : Mathf.Repeat(Time.time * 1.6f - i * 0.33f, 1), size = (7 - 3 * run) / Sprites.PixelsPerUnit;
                    _grains[i].transform.localPosition = from + way.normalized * (Settings.ReduceMotion ? 1.3f + 0.6f * i : 1 + 2.2f * run);
                    _grains[i].transform.localRotation = Quaternion.Euler(0, 0, 45);
                    _grains[i].transform.localScale = new Vector3(size, size, 1);
                    _grains[i].color = Faded(color, 1 - run * run * 0.8f);
                }
            }
        }

        // The night of snow and the night of ash with a cracked glass between them (frost_mirror). It snows on one side; on the
        // other the ash goes up. Each time the crack is struck it opens further, and at the last the glass goes: the pieces
        // of either night are thrown into the other.
        sealed partial class MirrorScene : TwinScene
        {
            const int Flakes = 44, Shards = 30;
            const float BreakSeconds = 0.9f;

            readonly SpriteRenderer[] _flakes = new SpriteRenderer[Flakes], _shards = new SpriteRenderer[Shards];
            SpriteRenderer _crack, _light;
            int _struck;
            float _brokeAt = -100;

            public MirrorScene(WorldView view) : base(view, World.FrostMirror) { }

            public override Color Edge => new Color(0.72f, 0.86f, 1f);
            public override bool Last(BossBeat beat) => beat.Id == "break";
            public override bool Own(BossBeat beat) => IsGlassCrack(beat.Id);

            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "twinmirror", Style = LetterStyle.Serif, MarginX = 30, MarginY = 14, Picture = GateMirrorArt.Name, Comes = new[] { 0, 0.16f, 0.32f, 0.4f }, Drift = 0,
                Back = new Color(0.03f, 0.04f, 0.09f, 0.94f), Line = TwinFrostBright, Streak = Faded(TwinFrost, 0.26f), StreakToo = Faded(TwinEmber, 0.22f), Sounds = Sound.GateIceCrack, SoundsAt = 2,
            };

            protected override void Plan()
            {
                Hall("twinmirror", GateMirrorArt.Across, GateMirrorArt.Down, GateMirrorArt.Floor);
                Nights("Twin mirror", Of(GateMirrorArt.SnowNight), Of(GateMirrorArt.AshNight), 1);
                for (int i = 0; i <= GateMirrorArt.CrackSteps; i++)
                {
                    int step = i;
                    Ready(() => CrackAt(step));
                }
                for (int i = 0; i < GateMirrorArt.ShardKinds * 2; i++)
                {
                    int kind = i;
                    Ready(() => ShardOf(kind));
                }
            }

            static Sprite CrackAt(int step) => Sprites.Centered($"fx/twinmirror/crack{step}", () => GateMirrorArt.Crack(step));
            static Sprite ShardOf(int i) => Sprites.Centered($"fx/twinmirror/shard{i % 2}{i / 2}", () => GateMirrorArt.Shard(i % 2 == 1, i / 2));

            protected override void Begins() => (_struck, StruckAt, _brokeAt) = (0, -100, -100);

            // The crack has been struck again.
            public void Strike()
            {
                if (Time.time - StruckAt < 0.05f) return;
                _struck = Mathf.Min(GateMirrorArt.CrackSteps, _struck + 1);
                StruckAt = Time.time;
            }

            protected override void Ends(bool whole)
            {
                if (!whole) return;
                _brokeAt = Time.time;
                View.ScreenFlash(new Color(0.9f, 0.96f, 1f, 0.2f), 0.14f);
                View.Hear(Sound.IceBreak, Middle, 1);
                View.Hear(Sound.GateEmbers, Middle, 0.8f);
            }

            protected override void Moves(float strength)
            {
                Snow(strength);
                Glass(strength);
                Whole();
                Break();
                Bend();
                Lead(ToCrack(), Color.white);
            }

            // Where the last leaves room, if it is the last that is next.
            Vector3? ToCrack()
            {
                if (!Runs) return null;
                foreach (var (_, beat, _) in Marks())
                    if (beat == "last" || beat.EndsWith("_last")) return new Vector3(Middle.x, View._self.Root.localPosition.y, 0);
                return null;
            }

            // Four marks fall together at the last, and red over red says little: what is under none of them is glass still
            // whole, and shines. One drawn pixel is two of the world's.
            const int Per = Sprites.PixelsPerUnit / 2, Wide = 29 * Per, High = 20 * Per;
            readonly List<HazardState> _over = new List<HazardState>();
            Texture2D _wholeTexture;
            SpriteRenderer _whole;
            int _wholeOf = -1;

            void Whole()
            {
                _over.Clear();
                // Known by when they land and not by name: the other's half of them comes as marks of its own.
                int lands = -1;
                foreach (var (hazard, beat, _) in Marks()) if (beat == "rim") lands = hazard.TicksLeft;
                if (lands >= 0) foreach (var (hazard, _, _) in Marks()) if (Mathf.Abs(hazard.TicksLeft - lands) <= 1) _over.Add(hazard);
                bool on = Runs && _over.Count > 0;
                if (_whole != null) _whole.enabled = on;
                if (!on)
                {
                    _wholeOf = -1;
                    return;
                }
                if (_whole == null)
                {
                    _wholeTexture = new Texture2D(Wide, High, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                    _whole = Renderer(View._root.transform, "Twin glass", Sprite.Create(_wholeTexture, new Rect(0, 0, Wide, High), new Vector2(0.5f, 0.5f), Per, 0, SpriteMeshType.FullRect), Color.white);
                    _whole.sortingOrder = DarkOrder + 9;
                }
                _whole.transform.localPosition = Middle;
                _whole.color = new Color(1, 1, 1, Settings.ReduceMotion ? 0.9f : 0.8f + 0.2f * Mathf.Sin(Time.time * 12));
                // Again when another of them is laid.
                if (_wholeOf == _over.Count) return;
                _wholeOf = _over.Count;
                var buffer = new byte[Wide * High * 4];
                for (int row = 0; row < High; row++)
                    for (int col = 0; col < Wide; col++)
                    {
                        float x = (col + 0.5f) / Per - HallWide, y = (row + 0.5f) / Per - HallHigh, clear = 100;
                        foreach (var hazard in _over) clear = Mathf.Min(clear, Clear(hazard, Middle.x + x, Middle.y + y) - World.PlayerRadius);
                        if (clear <= 0) continue;
                        int at = (row * Wide + col) * 4, band = ((col - row) % 24 + 24) % 24;
                        bool glint = band < 3 || band == 5;
                        var color = clear < 0.26f || glint ? Color.white : TwinBright(x > 0);
                        (buffer[at], buffer[at + 1], buffer[at + 2]) = ((byte)(color.r * 255), (byte)(color.g * 255), (byte)(color.b * 255));
                        buffer[at + 3] = (byte)(clear < 0.26f ? 245 : glint ? 215 : 170);
                    }
                _wholeTexture.LoadRawTextureData(buffer);
                _wholeTexture.Apply(false);
            }

            // How much room a body standing there has from a mark (Hazard.Contains); none if it is struck.
            static float Clear(HazardState hazard, float x, float y)
            {
                float dx = x - hazard.Position.X, dy = y - hazard.Position.Y;
                if (hazard.Shape == HazardShape.Ring) return hazard.Width - Mathf.Sqrt(dx * dx + dy * dy);
                return Mathf.Abs(dx * hazard.Direction.Y - dy * hazard.Direction.X) - hazard.Width / 2;
            }

            void Glass(float strength)
            {
                if (_crack == null)
                {
                    if (strength <= 0) return;
                    _crack = Renderer(View._root.transform, "Twin crack", null, Color.clear);
                    _crack.sortingOrder = GroundOrder + 3;
                    _light = Renderer(View._root.transform, "Twin crack light", Shapes.Square, Color.clear);
                    _light.sortingOrder = GroundOrder + 2;
                }
                float hit = Mathf.Clamp01(1 - (Time.time - StruckAt) / 0.4f);
                _crack.enabled = _light.enabled = strength > 0;
                if (strength <= 0) return;
                _crack.sprite = CrackAt(_struck);
                _crack.transform.localPosition = _light.transform.localPosition = Middle;
                _crack.color = new Color(1, 1, 1, strength * (0.75f + 0.25f * hit));
                _light.transform.localScale = new Vector3(0.4f + 0.12f * _struck + 4 * hit * hit, 2 * HallHigh, 1);
                _light.color = new Color(0.9f, 0.96f, 1, strength * (0.06f + 0.4f * hit * hit));
            }

            // Down on the left, up on the right, each the other's likeness.
            void Snow(float strength)
            {
                bool on = strength > 0 && !Settings.ReduceMotion;
                for (int i = 0; i < Flakes; i++)
                {
                    if (_flakes[i] == null)
                    {
                        if (!on) return;
                        _flakes[i] = Renderer(View._root.transform, "Twin flake", Shapes.Square, Color.clear);
                        _flakes[i].sortingOrder = GroundOrder + 4;
                    }
                    _flakes[i].enabled = on;
                    if (!on) continue;
                    int pair = i / 2;
                    bool ember = i % 2 == 1;
                    float pace = 1.6f + 2.4f * PixelNoise.Value(pair, 1, 801), x = 0.8f + 13.2f * PixelNoise.Value(pair, 2, 801);
                    float fallen = Mathf.Repeat(Time.time * pace + 20 * PixelNoise.Value(pair, 3, 801), 2 * HallHigh);
                    x += 0.5f * Mathf.Sin(Time.time * 1.7f + pair);
                    float px = (pace > 3 ? 3 : 2) / (float)Sprites.PixelsPerUnit;
                    _flakes[i].transform.localPosition = Middle + new Vector3(ember ? x : -x, ember ? fallen - HallHigh : HallHigh - fallen, 0);
                    _flakes[i].transform.localScale = new Vector3(px, px, 1);
                    _flakes[i].color = Faded(ember ? TwinEmber : TwinFrostBright, strength * (ember ? 0.55f + 0.3f * Mathf.Sin(Time.time * 6 + i) : 0.75f));
                }
            }

            // Its pieces, each thrown over into the other night.
            void Break()
            {
                float t = (Time.time - _brokeAt) / BreakSeconds;
                bool on = t < 1 && !Settings.ReduceMotion;
                for (int i = 0; i < Shards; i++)
                {
                    if (_shards[i] == null)
                    {
                        if (!on) return;
                        _shards[i] = Renderer(View._root.transform, "Twin shard", null, Color.clear);
                        _shards[i].sortingOrder = FxOverOrder + 4;
                    }
                    _shards[i].enabled = on;
                    if (!on) continue;
                    bool ember = i % 2 == 1;
                    float side = ember ? 1 : -1, y = HallHigh * (2 * PixelNoise.Value(i, 1, 811) - 1), far = 3 + 11 * PixelNoise.Value(i, 2, 811), ease = 1 - (1 - t) * (1 - t);
                    _shards[i].sprite = ShardOf(i % (GateMirrorArt.ShardKinds * 2));
                    _shards[i].transform.localPosition = Middle + new Vector3(side * (0.6f + 1.5f * PixelNoise.Value(i, 3, 811) - far * ease), y + 1.6f * Mathf.Sin(t * Mathf.PI) - 1.2f * t, 0);
                    _shards[i].transform.localRotation = Quaternion.Euler(0, 0, Mathf.Round((PixelNoise.Value(i, 4, 811) - 0.5f) * 540 * ease / 15) * 15);
                    // Seen from where it has come through the glass, on the side it was only a likeness on.
                    float through = -side * (_shards[i].transform.localPosition.x - Middle.x);
                    _shards[i].color = new Color(1, 1, 1, Mathf.Clamp01((1 - t) * 2.5f) * Mathf.Clamp01(through / 0.6f));
                }
            }
        }

        // Before the black gate as it shuts (door_vow). Two leaves as high as the hall slam to on every door and swing back
        // a little less far each time; after the last they stay shut a moment, and it is dark. The red is all the hall but the
        // light through the cracks, and only the next door is drawn whole: its light in the colour that spares this player
        // bright and edged in white with the sign on it, that in the other colour red as the rest and only edged.
        sealed partial class VowScene : TwinScene
        {
            // One drawn pixel is two of the world's; as wide as the hall and the room before it.
            const int Per = Sprites.PixelsPerUnit / 2, Wide = 36 * Per, High = 34 * Per;
            const int Steps = 20, Motes = 40, Doors = 9;
            const float SlamSeconds = 0.2f, ShutSeconds = 0.13f, SwingSeconds = 0.42f, LitSeconds = 0.32f, NextWithin = 2.3f, DarkSeconds = 0.85f, DarkHold = 0.42f;
            const byte Red = 0, Ice = 1, Fire = 2, Off = 255;

            // A door's light over the floor: what falls there, how many pixels in from its edge, and when the red reaches it.
            sealed class Light
            {
                public Texture2D Texture;
                public SpriteRenderer Renderer;
                public readonly byte[] Buffer = new byte[Wide * High * 4], Kind = new byte[Wide * High], Edge = new byte[Wide * High], Fill = new byte[Wide * High];
                // The grain of the doors' wood in its cells, from the disc outward.
                public readonly bool[] Grain = new bool[Wide * High];
                public int Of = -1, Shown = -1;
            }

            readonly Light[] _lights = new Light[2];
            Light _lit;
            readonly SpriteRenderer[] _leaves = new SpriteRenderer[2], _motes = new SpriteRenderer[Motes], _seals = new SpriteRenderer[VowSeals];
            const int VowSeals = World.VowShafts;
            SpriteRenderer _gate, _shade;
            int _shut, _shutOf = -1;
            BrandKind _bore;
            HazardState? _waits;
            float _waitsLeft;
            float _darkAt = -100;

            public VowScene(WorldView view) : base(view, World.DoorVow) { }

            public override Color Edge => new Color(0.6f, 0.6f, 0.7f);
            public override bool Last(BossBeat beat) => beat.Id == "door9";
            public override bool Own(BossBeat beat) => IsVowDoor(beat.Id) || IsVowSill(beat.Id);

            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "twinvow", Style = LetterStyle.Heavy, MarginX = 38, MarginY = 16, Picture = GateVowArt.Name, Comes = new[] { 0, 0.16f, 0.32f, 0.4f }, Drift = 0,
                Back = new Color(0.02f, 0.02f, 0.035f, 0.95f), Line = new Color(0.62f, 0.62f, 0.7f), Streak = Faded(TwinFrost, 0.2f), StreakToo = Faded(TwinEmber, 0.2f), Sounds = Sound.GateDoorSlam, SoundsAt = 2,
            };

            protected override void Plan()
            {
                Hall("twinvow", GateVowArt.Across, GateVowArt.Down, GateVowArt.Floor);
                Nights("Twin vow", Of(GateVowArt.Night), Of(GateVowArt.Night), 1);
                Ready(() => LeafOf(0));
                Ready(() => LeafOf(1));
            }

            static Sprite LeafOf(int side) => Sprites.Centered($"fx/twinvow/leaf{side}", () => GateVowArt.Leaf(side == 1));

            protected override void Begins() => (_shut, StruckAt, _darkAt, _waits, _bore) = (0, -100, -100, null, BrandKind.None);

            // A door has shut. The place sees that for itself, as its mark runs out: the word of the blow comes with the next
            // news of the world, by when the leaves would have begun to open.
            public void Shut(HazardState door, string beat)
            {
                if (_shutOf == door.Id) return;
                (_shutOf, _bore, StruckAt) = (door.Id, View.BrandWorn, Time.time);
                if (int.TryParse(beat.Substring(4), out int n)) _shut = n;
                else _shut = 1;
                // The last is shut on them all: the light through it, and then none.
                if (_shut == Doors)
                {
                    _darkAt = Time.time + ShutSeconds;
                    View.Hear(Sound.Boom, Middle, 1);
                }
                _lit ??= Make("Vow lit", GroundOrder + 5);
                Map(_lit, door);
                PaintLit(_lit);
                Driven(door);
            }

            protected override void Moves(float strength)
            {
                // Whether or not the place is up yet, its doors are always drawn here.
                View._vowDrawn = Time.frameCount;
                HazardState? next = null, after = null;
                float left = 100, then = 100;
                foreach (var (hazard, beat, at) in Marks())
                {
                    if (!IsVowDoor(beat)) continue;
                    if (at < left) (after, then, next, left) = (next, left, hazard, at);
                    else if (at < then) (after, then) = (hazard, at);
                }
                if (_waits.HasValue && _waits.Value.Id != next?.Id && _waitsLeft < 0.12f) Shut(_waits.Value, View.BeatOf(_waits.Value).Id);
                (_waits, _waitsLeft) = (next, left);
                var bears = View.BrandWorn;
                // The door that shut turned this player's mark, though the news of that is still to come.
                if (bears != BrandKind.None && bears == _bore && Time.time - StruckAt < 0.4f) bears = bears == BrandKind.Cold ? BrandKind.Fire : BrandKind.Cold;
                var spares = bears == BrandKind.None ? Off : bears == BrandKind.Cold ? Fire : Ice;
                DrawDoor(0, next, left, spares, true);
                DrawDoor(1, then < NextWithin ? after : null, then, spares == Off ? Off : spares == Ice ? Fire : Ice, false);
                DrawSeals(next, spares);
                Mouths(next, spares);
                DrawLit();
                DrawLeaves(strength, next.HasValue ? left : 100);
                DrawGate(strength);
                Drift(strength);
                Lead(next.HasValue && spares != Off ? NearestLight(next.Value, spares) : null, spares == Fire ? TwinEmberBright : TwinFrostBright);
            }

            Light Make(string name, int order)
            {
                var light = new Light
                {
                    Texture = new Texture2D(Wide, High, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp },
                };
                light.Texture.LoadRawTextureData(light.Buffer);
                light.Texture.Apply(false);
                light.Renderer = Renderer(View._root.transform, name, Sprite.Create(light.Texture, new Rect(0, 0, Wide, High), new Vector2(0.5f, 0.5f), Per, 0, SpriteMeshType.FullRect), Color.white);
                light.Renderer.sortingOrder = order;
                light.Renderer.enabled = false;
                return light;
            }

            // Which light falls where, worked out once for each door as the rules do (World.VowLight).
            void Map(Light light, HazardState door)
            {
                if (light.Of == door.Id) return;
                (light.Of, light.Shown) = (door.Id, -1);
                float wide = View.BeatOf(door)?.Fan ?? 0, apart = 180f / World.VowShafts, way = door.Direction.Angle * Mathf.Rad2Deg, half = wide / 2;
                light.Renderer.transform.localPosition = new Vector3(door.Position.X, door.Position.Y, 0);
                for (int row = 0; row < High; row++)
                {
                    float y = (row + 0.5f - High / 2f) / Per;
                    for (int col = 0; col < Wide; col++)
                    {
                        int i = row * Wide + col;
                        float x = (col + 0.5f - Wide / 2f) / Per;
                        if (View.Buried(new Vector3(door.Position.X + x, door.Position.Y + y, 0)))
                        {
                            light.Kind[i] = Off;
                            continue;
                        }
                        light.Grain[i] = false;
                        float far = Mathf.Sqrt(x * x + y * y);
                        if (far < door.Width)
                        {
                            // The sill, which comes up with the door.
                            light.Kind[i] = Red;
                            light.Edge[i] = 255;
                            light.Fill[i] = (byte)(255 * far / door.Width);
                            continue;
                        }
                        float turn = Mathf.Atan2(y, x) * Mathf.Rad2Deg - way;
                        int nearest = Mathf.RoundToInt(turn / apart);
                        float off = Mathf.Abs(turn - nearest * apart), rim = Mathf.Min(255, Mathf.Abs(off - half) * Mathf.Deg2Rad * far * Per), inner = (far - door.Width) * Per;
                        bool lit = World.VowLight(new Vec2(x, y), door.Direction, wide) != BrandKind.None;
                        light.Kind[i] = !lit ? Red : nearest % 2 == 0 ? Ice : Fire;
                        float board = (turn - nearest * apart) / 5.5f, off_ = Mathf.Abs(board - Mathf.Round(board)) * 5.5f * Mathf.Deg2Rad * far * Per;
                        light.Grain[i] = lit && off_ < 0.55f && PixelNoise.Value(Mathf.RoundToInt(board) + 40 * nearest, (int)(far * 0.9f), 733) > 0.22f;
                        light.Edge[i] = (byte)(lit ? Mathf.Min(rim, inner) : rim);
                        // The dark comes in from between two lights to the edges of both; the light that does not spare, last.
                        light.Fill[i] = lit ? (byte)Mathf.Min(255, 128 + 127 * (1 - off / half)) : (byte)(255 * (1 - (off - half) / (apart / 2 - half)));
                    }
                }
            }

            void DrawDoor(int which, HazardState? door, float left, byte spares, bool whole)
            {
                var light = _lights[which];
                if (light == null)
                {
                    if (!door.HasValue) return;
                    light = _lights[which] = Make(whole ? "Vow door" : "Vow door after", DarkOrder + (whole ? 10 : 9));
                }
                light.Renderer.enabled = door.HasValue;
                if (!door.HasValue) return;
                Map(light, door.Value);
                float progress = 1 - left / Mathf.Max(0.1f, View.BeatOf(door.Value)?.Tell ?? 1);
                bool blink = left < 0.3f && (Settings.ReduceMotion || (int)(Time.time * 25) % 2 == 0);
                int step = whole ? Mathf.Clamp(Mathf.FloorToInt(progress * Steps), 0, Steps) : 0, shown = step | (blink ? 64 : 0) | spares << 8;
                if (shown == light.Shown) return;
                light.Shown = shown;
                if (whole) Paint(light, step / (float)Steps, blink, spares);
                else PaintAfter(light, spares);
                light.Texture.LoadRawTextureData(light.Buffer);
                light.Texture.Apply(false);
            }

            static void Put(byte[] buffer, int at, Color color, float alpha)
            {
                buffer[at] = (byte)(color.r * 255);
                buffer[at + 1] = (byte)(color.g * 255);
                buffer[at + 2] = (byte)(color.b * 255);
                buffer[at + 3] = (byte)(alpha * 255);
            }

            static Color LightOf(byte kind) => kind == Ice ? TwinFrost : new Color(1f, 0.72f, 0.22f);

            void Paint(Light light, float progress, bool blink, byte spares)
            {
                var tone = HazardArt.Tone(WarnTone.Danger);
                Color bright = Of(tone[1]), red = Of(tone[2]), dark = Of(tone[3]);
                int filled = (int)(255 * progress);
                for (int i = 0; i < light.Kind.Length; i++)
                {
                    int at = i * 4, edge = light.Edge[i], x = i % Wide, y = i / Wide;
                    byte kind = light.Kind[i];
                    if (kind == Off) light.Buffer[at + 3] = 0;
                    else if (kind == spares)
                    {
                        // Where to stand: edged in white, its colour deepest at the edge.
                        if (edge < 2) Put(light.Buffer, at, Color.white, 0.95f);
                        else if (edge < 4) Put(light.Buffer, at, LightOf(kind), 0.95f);
                        else Put(light.Buffer, at, LightOf(kind), edge < 8 ? 0.55f : light.Grain[i] ? 0.62f : 0.34f);
                    }
                    else if (kind != Red && edge < 2) Put(light.Buffer, at, LightOf(kind), 0.85f);
                    else
                    {
                        bool full = light.Fill[i] <= filled, front = full && light.Fill[i] > filled - 13 && progress > 0;
                        if (front) Put(light.Buffer, at, bright, 0.6f);
                        else if (full) Put(light.Buffer, at, blink ? bright : red, blink ? 0.5f : ((x + y) & 3) == 0 ? 0.52f : 0.34f);
                        else if (kind != Red) Put(light.Buffer, at, light.Grain[i] ? LightOf(kind) : dark, light.Grain[i] ? 0.5f : 0.34f);
                        else Put(light.Buffer, at, dark, 0.3f);
                    }
                }
            }

            // Only where to be for the one after: a broken line round that light.
            void PaintAfter(Light light, byte spares)
            {
                for (int i = 0; i < light.Kind.Length; i++)
                {
                    int edge = light.Edge[i], x = i % Wide, y = i / Wide;
                    light.Buffer[i * 4 + 3] = 0;
                    if (light.Kind[i] != spares || spares == Off) continue;
                    if (edge < 2 && ((x + y) / 4 & 1) == 0) Put(light.Buffer, i * 4, LightOf(spares), 0.9f);
                    else if (((x + y) & 7) == 0) Put(light.Buffer, i * 4, LightOf(spares), 0.28f);
                }
            }

            // Shut: dark, and both lights blazing in through the cracks.
            void PaintLit(Light light)
            {
                for (int i = 0; i < light.Kind.Length; i++)
                {
                    byte kind = light.Kind[i];
                    if (kind == Off) light.Buffer[i * 4 + 3] = 0;
                    else if (kind == Red) Put(light.Buffer, i * 4, Color.black, 0.55f);
                    else Put(light.Buffer, i * 4, light.Edge[i] < 3 ? Color.white : light.Edge[i] < 9 ? TwinBright(kind == Fire) : LightOf(kind), light.Edge[i] < 3 ? 0.92f : Mathf.Lerp(0.3f, 0.92f, Mathf.Clamp01((Out(i) - 5) / 4)));
                }
                light.Texture.LoadRawTextureData(light.Buffer);
                light.Texture.Apply(false);
            }

            // How far from the disc's middle a drawn pixel is (tiles).
            static float Out(int i)
            {
                float x = (i % Wide + 0.5f - Wide / 2f) / Per, y = (i / Wide + 0.5f - High / 2f) / Per;
                return Mathf.Sqrt(x * x + y * y);
            }

            void DrawLit()
            {
                if (_lit == null) return;
                float t = (Time.time - StruckAt) / LitSeconds;
                _lit.Renderer.enabled = t < 1;
                // Held back while another door is already coming, whose own lights are to be read.
                _lit.Renderer.color = new Color(1, 1, 1, (_waits.HasValue ? 0.6f : 1) * (1 - t * t));
            }

            void DrawSeals(HazardState? door, byte spares)
            {
                bool ember = spares == Fire;
                for (int i = 0; i < VowSeals; i++)
                {
                    if (_seals[i] == null)
                    {
                        if (!door.HasValue) return;
                        _seals[i] = Renderer(View._root.transform, "Vow seal", null, Color.white);
                        _seals[i].sortingOrder = DarkOrder + 11;
                    }
                    _seals[i].enabled = door.HasValue && spares != Off;
                    if (!_seals[i].enabled) continue;
                    float angle = door.Value.Direction.Angle + (2 * i + (ember ? 1 : 0)) * Mathf.PI / World.VowShafts;
                    int frame = Mathf.FloorToInt(Time.time * 6) % 4;
                    _seals[i].sprite = Sprites.Centered($"fx/twinseal/{ember}/{frame}", () => GateTwinsArt.FloorSeal(ember, frame));
                    _seals[i].transform.localPosition = new Vector3(door.Value.Position.X + Mathf.Cos(angle) * 7.4f, door.Value.Position.Y + Mathf.Sin(angle) * 7.4f, 0);
                }
            }

            // The nearest place in a light that spares, for a picture too narrow to hold it; none if already in one.
            Vector3? NearestLight(HazardState door, byte spares)
            {
                var from = View._self.Root.localPosition;
                var off = new Vec2(from.x - door.Position.X, from.y - door.Position.Y);
                float best = 1e9f, apart = 2 * Mathf.PI / World.VowShafts;
                Vector3? found = null;
                for (int i = 0; i < World.VowShafts; i++)
                {
                    float angle = door.Direction.Angle + (spares == Fire ? apart / 2 : 0) + i * apart, out_ = Mathf.Max(door.Width + 1.2f, off.X * Mathf.Cos(angle) + off.Y * Mathf.Sin(angle));
                    var at = new Vector3(door.Position.X + Mathf.Cos(angle) * out_, door.Position.Y + Mathf.Sin(angle) * out_, 0);
                    float far = Vector3.Distance(at, from);
                    if (far >= best || View.Buried(at)) continue;
                    (best, found) = (far, at);
                }
                return found;
            }

            void DrawLeaves(float strength, float left)
            {
                // How far each stands from shut (tiles): back against the wall at first, nearer the middle after every door.
                float rest = Mathf.Lerp(13.2f, 7, _shut / (float)Doors);
                float since = Time.time - StruckAt, open = rest;
                if (since < ShutSeconds) open = 0;
                else if (since < ShutSeconds + SwingSeconds)
                {
                    float u = (since - ShutSeconds) / SwingSeconds;
                    open = Settings.ReduceMotion ? rest : rest * (1 - (1 - u) * (1 - u));
                }
                if (left < SlamSeconds && !Settings.ReduceMotion)
                {
                    float u = left / SlamSeconds;
                    open = Mathf.Min(open, rest * u * (2 - u));
                }
                float dark = Time.time - _darkAt;
                bool black = dark >= 0 && dark < DarkSeconds;
                // Dark, and then thrown open.
                float opens = black ? Mathf.Clamp01((dark - DarkHold) / (DarkSeconds - DarkHold)) : 0;
                if (black) open = Settings.ReduceMotion ? 0 : HallWide * opens * opens;
                if (strength > 0 && !black) Handles(open);
                for (int i = 0; i < 2; i++)
                {
                    if (_leaves[i] == null)
                    {
                        if (strength <= 0) return;
                        _leaves[i] = Renderer(View._root.transform, "Vow leaf", LeafOf(i), Color.clear);
                    }
                    _leaves[i].enabled = strength > 0;
                    // Over everyone at the very end, under them and every mark until then.
                    _leaves[i].sortingOrder = black ? FxOverOrder + 6 : GroundOrder + 2;
                    float px = Mathf.Round((GateVowArt.LeafWidth / 2f / Sprites.PixelsPerUnit + open) * Sprites.PixelsPerUnit) / Sprites.PixelsPerUnit;
                    _leaves[i].transform.localPosition = Middle + new Vector3(i == 0 ? -px : px, 0, 0);
                    // What it is swung back into is the dark round the hall, which lies over it.
                    _leaves[i].color = new Color(1, 1, 1, black ? 0.92f * Mathf.Sqrt(1 - opens) : strength);
                }
                if (_shade == null)
                {
                    if (strength <= 0) return;
                    _shade = Renderer(View._root.transform, "Vow shade", Shapes.Square, Color.clear);
                    _shade.sortingOrder = FxOverOrder + 5;
                }
                _shade.enabled = black;
                _shade.transform.localPosition = Middle;
                _shade.transform.localScale = new Vector3(100, 80, 1);
                _shade.color = new Color(0, 0, 0, 0.7f * (1 - opens));
            }

            // The gate they swear before stands in the wall, over the dark laid there.
            void DrawGate(float strength)
            {
                bool on = strength > 0 && View._blackGate != null && View._blackGate.enabled;
                if (_gate == null)
                {
                    if (!on) return;
                    _gate = Renderer(View._root.transform, "Vow gate", null, Color.clear);
                    _gate.sortingOrder = RoundOrder + 2;
                }
                _gate.enabled = on;
                if (!on) return;
                _gate.sprite = View._blackGate.sprite;
                _gate.transform.localPosition = View._blackGate.transform.localPosition;
                _gate.color = new Color(1, 1, 1, strength);
            }

            // Snow and ash wound in toward the sill.
            void Drift(float strength)
            {
                bool on = strength > 0 && !Settings.ReduceMotion;
                for (int i = 0; i < Motes; i++)
                {
                    if (_motes[i] == null)
                    {
                        if (!on) return;
                        _motes[i] = Renderer(View._root.transform, "Vow mote", Shapes.Square, Color.clear);
                        _motes[i].sortingOrder = GroundOrder + 3;
                    }
                    _motes[i].enabled = on;
                    if (!on) continue;
                    float pace = 0.12f + 0.1f * PixelNoise.Value(i, 1, 821), t = Mathf.Repeat(Time.time * pace + PixelNoise.Value(i, 2, 821), 1), far = Mathf.Lerp(15, 1.5f, t);
                    float angle = 2 * Mathf.PI * PixelNoise.Value(i, 3, 821) + 22 / (far + 2), px = (i % 3 == 0 ? 3 : 2) / (float)Sprites.PixelsPerUnit;
                    _motes[i].transform.localPosition = Middle + new Vector3(Mathf.Cos(angle) * far, Mathf.Clamp(Mathf.Sin(angle) * far, -HallHigh, HallHigh), 0);
                    _motes[i].transform.localScale = new Vector3(px, px, 1);
                    _motes[i].color = i % 2 == 0 ? new Color(0.72f, 0.77f, 0.84f, 0.7f * strength * Mathf.Min(1, 4 * t)) : new Color(0.62f, 0.55f, 0.52f, 0.7f * strength * Mathf.Min(1, 4 * t));
                }
            }
        }
    }
}
