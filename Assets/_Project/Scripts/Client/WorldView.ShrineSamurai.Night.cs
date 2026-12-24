using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The shrine samurai's two finishers (Docs/Bosses.md 연화 삼섬, 오의 천섬; what every finisher's place does alike is
    // WorldView.Ultimate.cs, the rules World.ShrineSamurai.cs). ----
    sealed partial class WorldView
    {
        const string OugiId = "ougi", RenkaId = "renka";

        partial void ShrineSamuraiUltimates(UltimateBook book)
        {
            book.Add(new SamuraiInk(this));
            book.Add(new SamuraiNight(this));
        }

        // In neither does any wind blow or anything fade: it hangs where it was cut.
        bool SamuraiStilled => SceneNow?.Boss == SamuraiId;

        // The renka: a brush paints her on a sheet at one side of the picture, and behind it the court is gone and a pond in
        // its place that is only ink on paper. Each of her flashes is a stroke across it. Where the last of them ran,
        // lotuses come up one after another, the only colour there: on them is the one place to stand (but for where they
        // stay shut, under the mark of the flower's heart), and as they are open all the rest of the pond is struck with ink. At the end nothing tears: the paper pales, petals coming down.
        sealed class SamuraiInk : UltimateScene
        {
            static readonly Color Brush = new Color(0.1f, 0.08f, 0.12f), Blush = new Color(1f, 0.62f, 0.76f);
            // The lotuses, one to so much of the way, and how long before the last instant all of them are open.
            const float Every = 1.15f, OpenBy = 0.72f, BlotSeconds = 0.8f, BlotEvery = 3.1f;

            // A lotus come up on the way, or a blot thrown down off it.
            sealed class Bloomed
            {
                public SpriteRenderer Renderer;
                public Vector3 At;
                public float Comes, Born;
                public bool Blot;
                public int Variant;
            }

            readonly List<Bloomed> _way = new List<Bloomed>(), _blots = new List<Bloomed>();
            SpriteRenderer _bed, _edge, _edgeToo;
            int _bloom = -1;

            public SamuraiInk(WorldView view) : base(view, SamuraiId, RenkaId) { }

            public override Color Edge => new Color(0.93f, 0.82f, 0.84f);
            public override int Song => 1;
            public override bool Last(BossBeat beat) => beat.Id == "lotus3";
            // What falls beside the way is all ink of its own.
            public override bool Own(BossBeat beat) => SamuraiArt.StrokeOf(beat.Id) == SamuraiStroke.Bloom;

            // Its name written on a wet sheet, the lotus at the end of it.
            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "samuraiink", Style = LetterStyle.Brush, MarginX = 34, MarginY = 22, Picture = SamuraiInkArt.Name, Comes = new[] { 0, 0.1f, 0.22f, 0.36f, 0.54f },
                Band = false, Up = 0.5f, High = 0.36f, Drift = 0.25f, Sounds = Sound.SamuraiSlide, SoundsAt = 1,
            };

            protected override void Begins()
            {
                View.LetAllGo();
                Clear();
            }

            protected override void Ends(bool whole)
            {
                if (!whole || !Feel.Bits) return;
                for (int i = 0; i < 16; i++)
                {
                    var from = Middle + new Vector3(UnityEngine.Random.Range(-10f, 10f), UnityEngine.Random.Range(1f, 10f), 0);
                    View.Later(0.1f + 0.1f * i, () => View.Petals(from, Vector3.down, 1, 1.4f, 2.2f, 0.6f));
                }
            }

            protected override void Plan()
            {
                Ground("samuraiink", (x, y, _) => SamuraiInkArt.Floor(x, y));
                var paper = SamuraiInkArt.Shade;
                Round("samuraiink", new Color(paper.R / 255f, paper.G / 255f, paper.B / 255f), 0.94f);
                float px = Sprites.PixelsPerUnit, hills = SamuraiInkArt.HillsWidth / px, high = SamuraiInkArt.HillsHeight / px, reeds = SamuraiInkArt.ReedsWidth / px;
                foreach (int way in new[] { 1, -1 })
                {
                    // (And once more each way, for a wide screen in a corner of it.)
                    foreach (float far in new[] { 0.42f, 1.34f })
                        Piece("Ink hills", () => Sprites.Centered("fx/samuraiink/hills", SamuraiInkArt.Hills), new Vector3(-way * hills * far, Half - 0.4f + high / 2, 0), RoundOrder + 1, flip: way < 0 == far < 1);
                    for (int i = 0; i < 2; i++)
                    {
                        int bank = i;
                        Piece("Ink reeds", () => Sprites.Centered($"fx/samuraiink/reeds{bank}", () => SamuraiInkArt.Reeds(bank)), new Vector3(-way * (Half + 0.4f + reeds / 2), 4.5f - 9.5f * i, 0), RoundOrder + 2 + i, flip: way < 0);
                    }
                }
                for (int f = 0; f < SamuraiInkArt.BloomFrames; f++) Ready(BloomOf(f));
                for (int f = 0; f < SamuraiInkArt.BlotFrames; f++)
                    for (int v = 0; v < 2; v++) Ready(BlotOf(f, v));
            }

            static System.Func<Sprite> BloomOf(int frame) => () => Sprites.Centered($"fx/samuraiink/bloom{frame}", () => SamuraiInkArt.Bloom(frame));
            static System.Func<Sprite> BlotOf(int frame, int variant) => () => Sprites.Centered($"fx/samuraiink/blot{frame}{variant}", () => SamuraiInkArt.Blot(frame, variant));

            // A flash of hers: the brush goes over with her, and the way before this one is gone.
            public void Cuts(HungCut cut)
            {
                for (int i = View._hung.Count - 1; i >= 0; i--) if (View._hung[i] != cut) View.LetGo(View._hung[i]);
                void Band(float wide, Color color, float life, int order)
                {
                    var band = Renderer(View._root.transform, "Ink stroke", Shapes.Square, color);
                    band.transform.localPosition = HeartOf(cut);
                    band.transform.localRotation = Quaternion.Euler(0, 0, cut.Way.Angle * Mathf.Rad2Deg);
                    var scale = new Vector3(cut.Length, wide, 1);
                    band.transform.localScale = scale;
                    band.sortingOrder = order;
                    View._bits.Add(new Bit { Renderer = band, Color = color, Life = life, Thin = true, Scale = scale });
                }
                Band(1.5f, new Color(Brush.r, Brush.g, Brush.b, 0.88f), 0.45f, FxOverOrder + 1);
                Band(0.4f, new Color(1, 1, 1, 0.95f), 0.22f, FxOverOrder + 2);
                var aside = new Vector3(-cut.Way.Y, cut.Way.X, 0);
                for (int i = 0; i < 8; i++) View.Petals(cut.Place((i + 0.5f) / 8).At, aside * (i % 2 * 2 - 1), 1, 3.5f, 0.9f, 0.3f);
            }

            // One of the two marks beside the way: ink over all of it, and once for the pair what is heard and felt.
            public void Falls(HazardState hazard, BossBeat beat, bool once)
            {
                bool last = Last(beat);
                View.BlastLanded(hazard, FxRamp.Blossom, sparks: false, chunks: false, light: false, wave: false, scars: 0);
                // Faint: it is the ink that falls, and a plain slab of light would lie over it.
                if (View._blasts.Count > 0) View._blasts[View._blasts.Count - 1].Strength = last ? 0.32f : 0.25f;
                var along = hazard.Direction;
                var side = new Vec2(-along.Y, along.X);
                var heart = hazard.Position + along * (hazard.Size / 2);
                var ground = View._client.GroundAt(heart);
                // Outward from the way, over in a few frames.
                int hand = View._hung.Count == 0 || Vec2.Dot(heart - View._hung[View._hung.Count - 1].Middle, side) > 0 ? 1 : -1;
                for (float x = BlotEvery / 2; x < hazard.Size; x += BlotEvery)
                    for (float y = -hazard.Width / 2 + BlotEvery / 2; y <= hazard.Width / 2 - BlotEvery / 2 + 0.01f; y += BlotEvery)
                    {
                        var at = hazard.Position + along * (x + UnityEngine.Random.Range(-0.5f, 0.5f)) + side * (y + UnityEngine.Random.Range(-0.3f, 0.3f));
                        if (ground != null && !ground.Holds(at, 0.2f)) continue;
                        var blot = Lotus(true, At3(at), Time.time + 0.014f * (hand > 0 ? y + hazard.Width / 2 : hazard.Width / 2 - y), HungOrder - 3);
                        _blots.Add(blot);
                        if (_blots.Count % 3 == 0) View.Petals(blot.At, Vector3.up, last ? 3 : 2, last ? 5 : 4, 1.2f, 0.6f);
                    }
                if (!once) return;
                // What the way was made of goes with it.
                foreach (var bloom in _way) View.Petals(bloom.At, Vector3.up, 2, 2.4f, 1.3f, 0.3f);
                Clear();
                View.LetAllGo();
                View.SamuraiOpened++;
                View.Hear(Sound.SamuraiOpen, Middle, last ? 1 : 0.85f);
                View.Shockwave(Middle, last ? 11 : 8, new Color(1f, 0.8f, 0.88f, 0.6f), last);
                if (!Settings.ScreenShake) return;
                if (Feel.HitStop) View._hitStop = Mathf.Max(View._hitStop, 0.05f);
                // Under what the ougi does (0.24, 0.32, 0.45).
                View._shake = Mathf.Max(View._shake, last ? 0.3f : beat.Id.EndsWith("2", System.StringComparison.Ordinal) ? 0.24f : 0.18f);
            }

            Bloomed Lotus(bool blot, Vector3 at, float comes, int order)
            {
                var renderer = Renderer(View._root.transform, blot ? "Ink blot" : "Lotus", blot ? BlotOf(0, 0)() : BloomOf(0)(), Color.clear);
                renderer.sortingOrder = order;
                return new Bloomed { Renderer = renderer, At = at, Comes = comes, Born = Time.time, Blot = blot, Variant = UnityEngine.Random.Range(0, 2) };
            }

            void Clear()
            {
                foreach (var bloom in _way) Object.Destroy(bloom.Renderer.gameObject);
                _way.Clear();
                _bloom = -1;
            }

            protected override void Moves(float strength)
            {
                float now = Time.time, px = 1f / Sprites.PixelsPerUnit;
                HazardState? mark = null, heart = null;
                float progress = 0;
                foreach (var view in View._client.Hazards())
                {
                    if (View.SceneOf(view.State) != this || !(View.BeatOf(view.State) is BossBeat beat)) continue;
                    if (view.State.Shape == HazardShape.Circle) heart = view.State;
                    if (SamuraiArt.StrokeOf(beat.Id) != SamuraiStroke.Bloom) continue;
                    (mark, progress) = (view.State, view.Progress);
                }
                // The way itself: as the marks beside it come, a pale bed the width of what they leave, and lotuses along it.
                bool lies = mark.HasValue && View._hung.Count > 0 && Runs;
                if (lies && _bloom != mark.Value.Cause * 256 + mark.Value.Beat)
                {
                    Clear();
                    _bloom = mark.Value.Cause * 256 + mark.Value.Beat;
                    var cut = View._hung[View._hung.Count - 1];
                    float whole = mark.Value.Duration / (float)World.TicksPerSecond, start = now - progress * whole;
                    int count = Mathf.Max(3, Mathf.FloorToInt(cut.Length / Every));
                    var aside = new Vector3(-cut.Way.Y, cut.Way.X, 0);
                    // From where she ran in to where she stands.
                    for (int i = 0; i < count; i++)
                    {
                        float u = (i + 0.5f) / count;
                        var at = cut.Place(u).At + aside * (World.LotusWay * (i % 2 == 0 ? 0.24f : -0.24f) + UnityEngine.Random.Range(-0.2f, 0.2f));
                        _way.Add(Lotus(false, at, start + whole * OpenBy * 0.55f * u, HungOrder - 1));
                    }
                }
                if (_bed == null)
                {
                    if (!lies) return;
                    SpriteRenderer Strip(int order)
                    {
                        var strip = Renderer(View._root.transform, "Lotus way", Shapes.Square, Color.clear);
                        strip.sortingOrder = order;
                        return strip;
                    }
                    _bed = Strip(HungOrder - 3);
                    _edge = Strip(HungOrder - 2);
                    _edgeToo = Strip(HungOrder - 2);
                }
                _bed.enabled = _edge.enabled = _edgeToo.enabled = lies;
                if (lies)
                {
                    var cut = View._hung[View._hung.Count - 1];
                    var turn = Quaternion.Euler(0, 0, cut.Way.Angle * Mathf.Rad2Deg);
                    var aside = new Vector3(-cut.Way.Y, cut.Way.X, 0);
                    float shown = Mathf.Clamp01(progress / 0.2f), beats = Settings.ReduceMotion ? 0 : 0.08f * Mathf.Sin(now * 14);
                    _bed.transform.localPosition = HeartOf(cut);
                    _bed.transform.localRotation = turn;
                    _bed.transform.localScale = new Vector3(cut.Length, World.LotusWay, 1);
                    _bed.color = new Color(1f, 0.95f, 0.96f, (0.5f + beats) * shown);
                    foreach (var (edge, hand) in new[] { (_edge, 1), (_edgeToo, -1) })
                    {
                        edge.transform.localPosition = HeartOf(cut) + aside * (hand * World.LotusWay / 2);
                        edge.transform.localRotation = turn;
                        edge.transform.localScale = new Vector3(cut.Length, 2 * px, 1);
                        edge.color = new Color(Blush.r, Blush.g, Blush.b, 0.95f * shown);
                    }
                }
                foreach (var bloom in _way)
                {
                    int frame = Mathf.Clamp(Mathf.FloorToInt((now - bloom.Comes) / 0.09f), -1, SamuraiInkArt.BloomFrames - 1);
                    // Shut where the heart of it is to burst: what is open is what can be stood on.
                    bool shut = heart is HazardState burst && (bloom.At - At3(burst.Position)).magnitude < burst.Size + 0.3f;
                    if (shut) frame = Mathf.Min(frame, 0);
                    bloom.Renderer.enabled = frame >= 0;
                    if (frame < 0) continue;
                    bloom.Renderer.sprite = BloomOf(frame)();
                    bloom.Renderer.transform.localPosition = bloom.At;
                    bloom.Renderer.color = shut ? new Color(0.6f, 0.4f, 0.5f) : Color.white;
                }
                // Called off with the marks still there.
                if (!lies && _way.Count > 0 && !mark.HasValue) Clear();
                for (int i = _blots.Count - 1; i >= 0; i--)
                {
                    var blot = _blots[i];
                    float age = now - blot.Comes;
                    if (age > BlotSeconds)
                    {
                        Object.Destroy(blot.Renderer.gameObject);
                        _blots.RemoveAt(i);
                        continue;
                    }
                    int frame = age < 0.05f ? 0 : age < 0.28f ? 1 : age < 0.52f ? 2 : 3;
                    blot.Renderer.enabled = age >= 0;
                    blot.Renderer.sprite = BlotOf(frame, blot.Variant)();
                    blot.Renderer.transform.localPosition = blot.At;
                    blot.Renderer.color = new Color(1, 1, 1, Mathf.Clamp01((BlotSeconds - age) / 0.25f));
                }
            }

            // Her lines on the paper are ink.
            public static (Color Line, Color Glow) Ink(float bright) => (new Color(Brush.r, Brush.g, Brush.b, 0.55f + 0.45f * bright), new Color(1f, 0.45f, 0.62f, 0.3f + 0.3f * bright));
        }

        void LetAllGo()
        {
            while (_hung.Count > 0) LetGo(_hung[0]);
        }

        // The ougi: its name cut through before the moon, across the picture for a second, and behind it the court gone, still water under
        // the moon in its place with the old cherry trees standing round in the dark. Six of its lines, then three, then one
        // petal of floor. As the last sheathing opens them all the night itself comes apart along the cut.
        sealed class SamuraiNight : UltimateScene
        {
            public SamuraiNight(WorldView view) : base(view, SamuraiId, OugiId) { }

            public override Color Edge => new Color(0.72f, 0.66f, 0.85f);
            public override int Song => 2;
            public override bool Parts => true;
            public override float Slope => SamuraiNightArt.Slope;
            public override bool Last(BossBeat beat) => LastOpening(beat);
            public override bool Own(BossBeat beat) => SamuraiArt.StrokeOf(beat.Id) == SamuraiStroke.Open && !LastOpening(beat);

            // Its name dark before the moon, then cut through in one line.
            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "samurainight", Style = LetterStyle.Brush, MarginX = 26, MarginY = 18, Picture = SamuraiNightArt.Name, Comes = new[] { 0, 0.38f, 0.45f, 0.6f }, SoundsAt = 1,
                Line = new Color(1f, 0.86f, 0.93f), Streak = new Color(1f, 0.56f, 0.76f, 0.4f), StreakToo = new Color(0.75f, 0.8f, 1f, 0.26f), Sounds = Sound.SamuraiClick,
            };

            // Nothing cut before it is part of it (Core forgets those too).
            protected override void Begins() => View.LetAllGo();

            // The cut the night comes apart along, and the blossom that was over it.
            protected override void Ends(bool whole)
            {
                if (!whole) return;
                var way = new Vector3(1, -Slope, 0).normalized;
                for (int i = -4; i <= 4; i++) View.Petals(Middle + way * (i * 2.6f), Vector3.zero, 5, 3.6f, 2.2f, 1.1f);
                if (!Feel.Bits) return;
                for (int i = 0; i < 26; i++)
                {
                    var from = Middle + new Vector3(UnityEngine.Random.Range(-11f, 11f), UnityEngine.Random.Range(2f, 11f), 0);
                    View.Later(0.1f + 0.08f * i, () => View.Petals(from, Vector3.down, 1, 1.6f, 2.4f, 0.6f));
                }
            }

            protected override void Plan()
            {
                Ground("samurainight", SamuraiNightArt.Floor);
                var night = SamuraiNightArt.Night;
                Round("samurainight", new Color(night.R / 255f, night.G / 255f, night.B / 255f), 0.86f);
                float px = Sprites.PixelsPerUnit, tree = SamuraiNightArt.TreeWidth / px, wide = SamuraiNightArt.BoughWidth / px, high = SamuraiNightArt.BoughHeight / px;
                foreach (int way in new[] { 1, -1 })
                {
                    Piece("Night cherry", () => Sprites.Centered("fx/samurainight/tree", SamuraiNightArt.Tree), new Vector3(-way * (Half + 0.6f + tree / 2), 1.5f, 0), RoundOrder + 1, flip: way < 0);
                    Piece("Night cherry", () => Sprites.Centered("fx/samurainight/bough", SamuraiNightArt.Bough), new Vector3(-way * (wide / 2 - 1), Half + 0.4f + high / 2, 0), RoundOrder + 1, flip: way < 0);
                }
            }
        }

        static bool LastOpening(BossBeat beat) => SamuraiArt.StrokeOf(beat.Id) == SamuraiStroke.Open && beat.Id.EndsWith("3", System.StringComparison.Ordinal);

        // A line come open with every other that hangs there: a band of white closing on it and blossom out of the whole
        // length of it, light enough for eight at once. It hangs on until the last sheathing.
        void OugiOpens(HazardState hazard, BossBeat beat)
        {
            bool last = LastOpening(beat);
            var middle = SceneOf(hazard)?.Middle ?? At3(hazard.Position);
            BlastLanded(hazard, FxRamp.Steel, sparks: false, chunks: false, light: false, wave: false, strength: last ? 1 : 0.8f, scars: last ? 0.9f : 0.45f);
            var cut = HungFor(hazard);
            var heart = HeartOf(cut);
            float turn = cut.Way.Angle * Mathf.Rad2Deg, length = cut.Length + 1;
            void Band(float wide, Color color, float life, int order)
            {
                var band = Renderer(_root.transform, "Ougi", Shapes.Square, color);
                band.transform.localPosition = heart;
                band.transform.localRotation = Quaternion.Euler(0, 0, turn);
                var scale = new Vector3(length, wide, 1);
                band.transform.localScale = scale;
                band.sortingOrder = order;
                _bits.Add(new Bit { Renderer = band, Color = color, Life = life, Thin = true, Scale = scale });
            }
            Band(hazard.Width * 0.62f, new Color(1f, 0.52f, 0.74f, last ? 0.5f : 0.38f), last ? 0.5f : 0.36f, FxOverOrder + 1);
            Band(last ? 0.62f : 0.44f, new Color(1, 1, 1, 0.95f), last ? 0.42f : 0.3f, FxOverOrder + 2);
            for (int i = 0; i < 5; i++) Petals(cut.Place((i + UnityEngine.Random.value) / 5).At, At3(new Vec2(-cut.Way.Y, cut.Way.X)) * (i % 2 * 2 - 1), last ? 3 : 2, last ? 6 : 4.4f, 1.1f, 0.3f);
            SamuraiOpened++;
            // One sheathing opens them all, those through the middle and those across the petals alike.
            if (KyleOnce(_samuraiStruck, hazard.Cause * 256 + 200 + beat.Id[beat.Id.Length - 1] % 8, 0.15f))
            {
                Hear(Sound.SamuraiOpen, middle, 1);
                Shockwave(middle, last ? 15 : 9, new Color(1f, 0.86f, 0.93f, last ? 0.9f : 0.6f), last);
                if (Settings.ScreenShake)
                {
                    if (Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.07f);
                    // Each harder than the one before it.
                    _shake = Mathf.Max(_shake, last ? 0.45f : beat.Id.EndsWith("2", System.StringComparison.Ordinal) ? 0.32f : 0.24f);
                }
            }
            if (last) LetGo(cut);
            else (cut.Opens, cut.Since) = (0, Time.time);
        }
    }
}
