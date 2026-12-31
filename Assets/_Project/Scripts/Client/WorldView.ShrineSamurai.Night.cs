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
                // How large it is, how far open it comes and how slowly: no two alike, or they are a stamp on the paper.
                public float Large = 1, Slow = 1, Turn;
                public int Most = SamuraiInkArt.BloomFrames - 1;
            }

            readonly List<Bloomed> _way = new List<Bloomed>(), _blots = new List<Bloomed>();
            SpriteRenderer _bed, _edge, _edgeToo;
            int _bloom = -1;
            // Her cuts of this one, and the way last marked out: kept until what falls beside it is over.
            int _cuts;
            HungCut _lane;
            float _laneUntil, _laneShown;

            public SamuraiInk(WorldView view) : base(view, SamuraiId, RenkaId) { }

            public override Color Edge => new Color(0.93f, 0.82f, 0.84f);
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
                (_cuts, _lane) = (0, null);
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
                _cuts++;
                _lane = null;
                // Lifted from its middle to both ends: what is clear again can be stood on.
                void Band(float wide, Color color, float life, int order)
                {
                    const int pieces = 12;
                    for (int i = 0; i < pieces; i++)
                    {
                        var (at, turn) = cut.Place((i + 0.5f) / pieces);
                        var band = Renderer(View._root.transform, "Ink stroke", Shapes.Square, color);
                        band.transform.localPosition = at;
                        band.transform.localRotation = Quaternion.Euler(0, 0, turn);
                        var scale = new Vector3(cut.Length / pieces, wide, 1);
                        band.transform.localScale = scale;
                        band.sortingOrder = order;
                        View._bits.Add(new Bit { Renderer = band, Color = color, Life = life * (0.45f + 0.55f * Mathf.Abs(2 * (i + 0.5f) / pieces - 1)), Thin = true, Scale = scale });
                    }
                }
                Band(1.3f, new Color(Brush.r, Brush.g, Brush.b, 0.88f), 0.5f, FxOverOrder + 1);
                Band(0.3f, new Color(1, 1, 1, 0.95f), 0.26f, FxOverOrder + 2);
                var aside = new Vector3(-cut.Way.Y, cut.Way.X, 0);
                for (int i = 0; i < 4; i++) View.Petals(cut.Place((i + 0.5f) / 4).At, aside * (i % 2 * 2 - 1), 1, 3.5f, 0.6f, 0.3f);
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
                        // Out of step with one another and no two the same size, but never over the edge of the way.
                        float large = UnityEngine.Random.Range(0.62f, 1.12f), reach = SamuraiInkArt.BlotSize / 2f / Ppu * large, off = y + UnityEngine.Random.Range(-0.8f, 0.8f);
                        off = hand > 0 ? Mathf.Max(off, reach - hazard.Width / 2) : Mathf.Min(off, hazard.Width / 2 - reach);
                        var at = hazard.Position + along * (x + UnityEngine.Random.Range(-1.3f, 1.3f)) + side * off;
                        if (ground != null && !ground.Holds(at, 0.2f)) continue;
                        var blot = Lotus(true, At3(at), Time.time + 0.014f * (hand > 0 ? off + hazard.Width / 2 : hazard.Width / 2 - off), HungOrder - 3);
                        (blot.Large, blot.Slow, blot.Turn) = (large, UnityEngine.Random.Range(0.75f, 1.3f), UnityEngine.Random.Range(0, 360f));
                        _blots.Add(blot);
                        // (While the ink spreads hardly any blossom on it.)
                        if (_blots.Count % 5 == 0) View.Petals(blot.At, Vector3.up, 1, last ? 5 : 4, 0.9f, 0.6f);
                    }
                if (!once) return;
                // What the way was made of goes with it.
                foreach (var bloom in _way) View.Petals(bloom.At, Vector3.up, 1, 2.4f, 0.8f, 0.2f);
                _laneUntil = Time.time + 0.35f;
                Clear();
                View.LetAllGo();
                View.SamuraiOpened++;
                View.Hear(Sound.SamuraiOpen, Middle, last ? 1 : 0.85f);
                if (last) View.Shockwave(Middle, 11, new Color(1f, 0.8f, 0.88f, 0.6f), true);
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
                if (mark.HasValue && View._hung.Count > 0) (_lane, _laneUntil) = (View._hung[View._hung.Count - 1], now + 0.1f);
                if (lies && _bloom != mark.Value.Cause * 256 + mark.Value.Beat)
                {
                    Clear();
                    _bloom = mark.Value.Cause * 256 + mark.Value.Beat;
                    var cut = View._hung[View._hung.Count - 1];
                    float whole = mark.Value.Duration / (float)World.TicksPerSecond, start = now - progress * whole;
                    int count = Mathf.Max(3, Mathf.FloorToInt(cut.Length / Every));
                    var aside = new Vector3(-cut.Way.Y, cut.Way.X, 0);
                    // From where she ran in to where she stands.
                    // None before the light of the cut has gone out to the ends of it.
                    float clear = Mathf.Min(cut.Since + 0.4f, start + whole * 0.4f);
                    for (int i = 0; i < count; i++)
                    {
                        float u = (i + UnityEngine.Random.Range(0.2f, 0.8f)) / count;
                        var at = cut.Place(u).At + aside * (World.LotusWay * UnityEngine.Random.Range(-0.27f, 0.27f));
                        var bloom = Lotus(false, at, Mathf.Max(clear + 0.1f * u, start + whole * OpenBy * 0.55f * u), HungOrder - 1);
                        (bloom.Large, bloom.Most) = (UnityEngine.Random.Range(0.5f, 0.8f), UnityEngine.Random.Range(0, 3) == 0 ? 2 : 3);
                        _way.Add(bloom);
                    }
                }
                Lane(lies, progress, px);
                foreach (var bloom in _way)
                {
                    int frame = Mathf.Clamp(Mathf.FloorToInt((now - bloom.Comes) / 0.09f), -1, SamuraiInkArt.BloomFrames - 1);
                    // Shut where the heart of it is to burst: what is open is what can be stood on.
                    bool shut = heart is HazardState burst && (bloom.At - At3(burst.Position)).magnitude < burst.Size + 0.3f;
                    if (shut) frame = Mathf.Min(frame, 0);
                    bloom.Renderer.enabled = frame >= 0;
                    if (frame < 0) continue;
                    frame = Mathf.Min(frame, bloom.Most);
                    bloom.Renderer.sprite = BloomOf(frame)();
                    bloom.Renderer.transform.localScale = Vector3.one * bloom.Large;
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
                    int frame = age < 0.05f * blot.Slow ? 0 : age < 0.28f * blot.Slow ? 1 : age < 0.52f * blot.Slow ? 2 : 3;
                    blot.Renderer.enabled = age >= 0;
                    blot.Renderer.sprite = BlotOf(frame, blot.Variant)();
                    blot.Renderer.transform.localPosition = blot.At;
                    blot.Renderer.transform.localRotation = Quaternion.Euler(0, 0, blot.Turn);
                    blot.Renderer.transform.localScale = Vector3.one * blot.Large;
                    blot.Renderer.color = new Color(1, 1, 1, Mathf.Clamp01((BlotSeconds - age) / 0.25f));
                }
            }

            // The floor of the way, and its two edges in unbroken ink over everything beside it, from the first of the marks
            // until what fell has settled, whatever the picture behind is changing into.
            void Lane(bool lies, float progress, float px)
            {
                if (_bed == null)
                {
                    if (_lane == null) return;
                    SpriteRenderer Strip(int order)
                    {
                        var strip = Renderer(View._root.transform, "Lotus way", Shapes.Square, Color.clear);
                        strip.sortingOrder = order;
                        return strip;
                    }
                    _bed = Strip(HungOrder - 3);
                    _edge = Strip(SamuraiSignOrder);
                    _edgeToo = Strip(SamuraiSignOrder);
                }
                float left = Mathf.Clamp01((_laneUntil - Time.time) / 0.1f);
                if (_lane != null && left <= 0) _lane = null;
                _edge.enabled = _edgeToo.enabled = _lane != null;
                _bed.enabled = _lane != null && lies;
                if (_lane == null) return;
                _laneShown = lies ? Mathf.Clamp01(progress / 0.12f) : _laneShown;
                var turn = Quaternion.Euler(0, 0, _lane.Way.Angle * Mathf.Rad2Deg);
                var aside = new Vector3(-_lane.Way.Y, _lane.Way.X, 0);
                float beats = Settings.ReduceMotion ? 0 : 0.08f * Mathf.Sin(Time.time * 14);
                _bed.transform.localPosition = HeartOf(_lane);
                _bed.transform.localRotation = turn;
                _bed.transform.localScale = new Vector3(_lane.Length, World.LotusWay, 1);
                _bed.color = new Color(1f, 0.95f, 0.96f, (0.5f + beats) * _laneShown);
                foreach (var (edge, hand) in new[] { (_edge, 1), (_edgeToo, -1) })
                {
                    // Just inside the marks' own edge, so that both are read.
                    edge.transform.localPosition = HeartOf(_lane) + aside * (hand * (World.LotusWay / 2 - 1.5f * px));
                    edge.transform.localRotation = turn;
                    edge.transform.localScale = new Vector3(_lane.Length, 3 * px, 1);
                    edge.color = new Color(Brush.r, Brush.g, Brush.b, 0.95f * _laneShown * left);
                }
            }

            // Three buds where the next of her cuts is to end, from the first of its warning: one more of them open for each
            // cut that is over.
            // (Well inside the picture, or nobody sees them open.)
            bool Seen(Vector3 at)
            {
                var off = at - (View._camera.transform.position - View._root.transform.position);
                float high = View._camera.orthographicSize;
                return Mathf.Abs(off.x) < high * View._camera.aspect - 2 && Mathf.Abs(off.y) < high - 1.5f;
            }

            public void Buds()
            {
                foreach (var read in View._reads.Values)
                {
                    var state = read.State;
                    if (!read.Seen || state.Shape != HazardShape.Line || View.SceneOf(state) != this || !(View.BeatOf(state) is BossBeat beat) || SamuraiArt.StrokeOf(beat.Id) != SamuraiStroke.Cut) continue;
                    var ground = View._client.GroundAt(state.Position + state.Direction * (state.Size / 2));
                    float far = state.Size - 1.2f;
                    while (far > 2 && (ground != null && !ground.Holds(state.Position + state.Direction * far, 0.6f) || !Seen(At3(state.Position + state.Direction * far)))) far -= 0.5f;
                    var end = At3(state.Position + state.Direction * far);
                    for (int i = 0; i < 3; i++)
                    {
                        int frame = i < _cuts ? 3 : 0;
                        View.Sign("lotus" + frame, () => SamuraiInkArt.Bloom(frame), end + new Vector3(1.15f * (i - 1), i == 1 ? 0.25f : 0, 0), 0, 1, 1.1f);
                    }
                    return;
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
            const int BoughStrips = 16;
            readonly List<ScenePiece> _boughs = new List<ScenePiece>();

            public SamuraiNight(WorldView view) : base(view, SamuraiId, OugiId) { }

            // The blossom overhead is only as thick as it can be with nobody, and no mark's end, behind it.
            protected override void Moves(float strength)
            {
                if (_boughs.Count == 0 || strength <= 0) return;
                bool Under(ScenePiece bough, Vector3 at, float reach)
                {
                    var to = at - Middle - bough.At;
                    return Mathf.Abs(to.x) < reach && Mathf.Abs(to.y) < SamuraiNightArt.BoughHeight / 2f / Ppu + 1;
                }
                foreach (var bough in _boughs)
                {
                    bool under = View._self?.Root != null && Under(bough, View._self.Position, 3) || View._readsBoss?.Root != null && Under(bough, View._readsBoss.Position, 3);
                    foreach (var read in View._reads.Values)
                    {
                        if (under) break;
                        if (!read.Seen || read.State.Shape != HazardShape.Line) continue;
                        for (float far = 0; far <= read.State.Size && !under; far += 1) under = Under(bough, At3(read.State.Position + read.State.Direction * far), read.State.Width / 2 + 0.8f);
                    }
                    bough.Alpha = Mathf.MoveTowards(bough.Alpha, under ? 0.2f : 0.85f, 5 * Time.deltaTime);
                }
            }

            // Where a blade has gone over the water: the moon lying in it slips a little to either side along the cut and comes
            // back, and at both ends of the cut, wherever the moon is, the same blue ripple.
            public void Ripples(HungCut cut)
            {
                void Row(Vector3 at, float wide, Color color, float drift, float life)
                {
                    var row = Renderer(View._root.transform, "Ripple", Shapes.Square, color);
                    row.transform.localPosition = at;
                    row.transform.localScale = new Vector3(wide, 1f / Ppu, 1);
                    row.sortingOrder = HungOrder - 2;
                    View._bits.Add(new Bit { Renderer = row, Velocity = new Vector3(drift, 0, 0), Color = color, Life = life, Drag = 3 });
                }
                const float moon = 4.8f;
                int steps = Mathf.CeilToInt(cut.Length / 0.35f);
                for (int i = 0; i < steps; i++)
                {
                    var at = cut.Place((i + 0.5f) / steps).At;
                    if ((at - Middle).magnitude > moon) continue;
                    int hand = (i & 1) * 2 - 1;
                    Row(at + new Vector3(0.45f * hand, 0, 0), 0.9f, new Color(0.5f, 0.62f, 0.95f, 0.75f), 1.6f * hand, 0.55f);
                    Row(at + new Vector3(-0.35f * hand, 1f / Ppu, 0), 0.7f, new Color(0.05f, 0.07f, 0.16f, 0.8f), 1.6f * hand, 0.55f);
                }
                foreach (float u in new[] { 0.03f, 0.97f })
                    for (int k = -2; k <= 2; k++) Row(cut.Place(u).At + new Vector3(0, 0.22f * k, 0), 1.9f - 0.5f * Mathf.Abs(k), new Color(0.55f, 0.75f, 1f, 0.9f), 0.5f * ((k & 1) * 2 - 1), 0.6f);
            }

            public override Color Edge => new Color(0.72f, 0.66f, 0.85f);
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
                    // In strips, each of which thins where there is someone or something to be seen under it (Moves).
                    for (int k = 0; k < BoughStrips; k++)
                    {
                        int strip = k;
                        float at = wide * ((k + 0.5f) / BoughStrips - 0.5f);
                        Piece("Night cherry", () => Sprites.Centered("fx/samurainight/bough" + strip, () => SamuraiNightArt.BoughStrip(strip, BoughStrips)), new Vector3(-way * (wide / 2 - 1) + (way < 0 ? -at : at), Half + 0.4f + high / 2, 0), RoundOrder + 1, flip: way < 0, laid: _boughs.Add);
                    }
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
            BlastLanded(hazard, FxRamp.Steel, sparks: false, chunks: false, light: false, wave: false, strength: last ? 1 : 0.6f, scars: last ? 0.9f : 0.3f);
            var cut = HungFor(hazard);
            cut.Attack = OugiId;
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
            Band(hazard.Width * 0.62f, new Color(1f, 0.52f, 0.74f, last ? 0.4f : 0.22f), last ? 0.4f : 0.26f, FxOverOrder + 1);
            Band(last ? 0.5f : 0.25f, new Color(1, 1, 1, last ? 0.95f : 0.8f), last ? 0.4f : 0.22f, FxOverOrder + 2);
            (SceneOf(hazard) as SamuraiNight)?.Ripples(cut);
            // Slivers of steel short off both its ends, none over where they all cross.
            CutFx(BossFx.SamuraiOpen, cut, FxRamp.Steel, hazard.Width * 0.8f, hazard.Id, last ? 0.8f : 0.55f);
            for (int i = 0; i < 3; i++) Petals(cut.Place((i + UnityEngine.Random.value) / 5).At, At3(new Vec2(-cut.Way.Y, cut.Way.X)) * (i % 2 * 2 - 1), last ? 3 : 1, last ? 6 : 4.4f, 1.1f, 0.3f);
            SamuraiOpened++;
            // One sheathing opens them all, those through the middle and those across the petals alike.
            if (KyleOnce(_samuraiStruck, hazard.Cause * 256 + 200 + beat.Id[beat.Id.Length - 1] % 8, 0.15f))
            {
                Hear(Sound.SamuraiOpen, middle, 1);
                // The one light where they cross, for all of them together.
                AddFlash(middle, last ? 1.6f : 1, Color.white, FlashKind.Impact);
                if (last) Shockwave(middle, 15, new Color(1f, 0.86f, 0.93f, 0.9f), true);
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
