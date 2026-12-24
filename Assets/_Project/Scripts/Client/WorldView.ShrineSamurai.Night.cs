using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- What only the shrine samurai's ougi has (Docs/Bosses.md 오의 천섬): as it is named her face over the top of the
    // picture for a second, and behind it the court gone, still water under the moon in its place with the old cherry
    // trees standing round in the dark. Six of its lines, then three, then one petal of floor. As the last sheathing opens
    // them all the night itself comes apart along the cut and the court is there again. The rules are Core's
    // (World.ShrineSamurai.cs); all of this lies under the marks on the floor or off it. ----
    sealed partial class WorldView
    {
        const string OugiId = "ougi";
        // How much the frame every finisher has still darkens: the night is the dark.
        const float OugiDark = 0.06f;
        // How far a mark of an ordinary attack of hers presses on the picture beside a finisher's: its blows are the same,
        // only the shaking, the white of the screen, the scorch and the wide effects are less.
        const float SoftShake = 0.5f, SoftFlash = 0.55f, SoftBurn = 0.65f, SoftFx = 0.62f;
        // 0 for an ordinary attack of hers, 1 for a finisher (and for every other boss).
        float _samuraiLoud = 1;

        float Press(float softest) => Mathf.Lerp(softest, 1, _samuraiLoud);

        // Longer than any ougi: one nobody saw the end of.
        const float OugiMost = 13;
        // The night comes up behind her face, goes quietly when the ougi is broken off, and parts at its end.
        const float NightRises = 0.35f, NightFades = 0.8f, NightParts = 1.05f, PartsBy = 3.2f;
        // Her face: how long it is there (the second the host waits, World.AnnounceSeconds, and no longer).
        const float FaceOpens = 0.12f, FaceDraws = 0.42f, FaceCloses = 0.86f;
        // Under the light of the arena's edge (30) and everything laid on the floor, over the ground and its circles.
        const int NightFloorOrder = 29, FaceOrder = 29500;
        // Half the court's floor, over which nothing of the dark round it may lie.
        const float CourtHalf = 9.6f;

        bool _ougiLive, _ougiWound, _ougiDone;
        float _ougiAt = -100, _nightEnds = -1;
        bool _nightTorn;
        Vector3 _nightMiddle;
        float _nightShown;

        sealed class NightPiece
        {
            public SpriteRenderer Renderer;
            public Vector3 At;
            // Which side of the last cut it goes to: 1 over it, -1 under it, 0 stays and fades.
            public int Side;
            public float Alpha;
            public Color Tint = Color.white;
        }

        List<NightPiece> _night;
        readonly List<System.Func<NightPiece>> _nightToDraw = new List<System.Func<NightPiece>>();
        SpriteRenderer _nightCut;
        SpriteRenderer _faceBand, _face, _faceOver, _faceUnder;
        SpriteRenderer[] _faceStreaks;

        // The ougi is under way, from its name to the last sheathing.
        public bool OugiRuns => _ougiLive && !_ougiDone && Time.time - _ougiAt < OugiMost;
        // For the playtests: how much of the night is there, and whether her face is.
        public float NightShown => _nightShown;
        public bool FaceShown { get; private set; }

        void TrackOugi(EntityView? active)
        {
            bool hers = active is EntityView boss && boss.Boss?.Id == SamuraiId && boss.BossAttack?.Id == OugiId;
            var state = hers ? active.Value.BossState : BossState.Dormant;
            bool winding = state == BossState.Announce || state == BossState.Telegraph;
            _ougiLive = winding || state == BossState.Recover;
            if (winding && !_ougiWound)
            {
                _ougiDone = false;
                _ougiAt = Time.time;
                // Come in once it is already wound up, there is no face to see any more.
                _faceAt = state == BossState.Announce ? Time.time : -100;
                _nightEnds = -1;
                _nightTorn = false;
                _nightMiddle = ArenaFocus(active.Value.Position);
                // No wind blows in it, and nothing cut before it is part of it (Core forgets those too).
                while (_hung.Count > 0) LetGo(_hung[0]);
            }
            _ougiWound = winding;
            // Broken off, or the last landing never told: the night goes as it came.
            if (_nightEnds < 0 && !_ougiDone && _ougiAt > 0 && !OugiRuns)
            {
                if (_ougiLost < _ougiAt) _ougiLost = Time.time;
                if (Time.time - _ougiLost > 0.35f) OugiEnds(false);
            }
        }

        float _faceAt = -100, _ougiLost = -100;

        void OugiEnds(bool torn)
        {
            _ougiDone = true;
            if (_nightEnds >= 0) return;
            _nightEnds = Time.time;
            _nightTorn = torn;
            if (!torn) return;
            // The cut the night comes apart along, and the blossom that was over it.
            var way = new Vector3(1, -SamuraiNightArt.Slope, 0).normalized;
            for (int i = -4; i <= 4; i++) Petals(_nightMiddle + way * (i * 2.6f), Vector3.zero, 5, 3.6f, 2.2f, 1.1f);
            if (Feel.Bits)
                for (int i = 0; i < 26; i++)
                {
                    var from = _nightMiddle + new Vector3(UnityEngine.Random.Range(-11f, 11f), UnityEngine.Random.Range(2f, 11f), 0);
                    Later(0.1f + 0.08f * i, () => Petals(from, Vector3.down, 1, 1.6f, 2.4f, 0.6f));
                }
        }

        // From its telegraph to the last sheathing (seconds); null for any other attack.
        static float? OugiSeconds(BossAttack attack)
        {
            if (attack == null || attack.Id != OugiId) return null;
            float last = attack.Telegraph;
            foreach (var beat in attack.Beats) last = Mathf.Max(last, beat.At + beat.Tell);
            return last;
        }

        // A mark of the ougi's that is not yet its end.
        bool OugiHolds(HazardState hazard)
        {
            var (boss, attack) = BlowOf(hazard);
            return boss == SamuraiId && attack == OugiId && !(BeatOf(hazard) is BossBeat beat && LastOpening(beat));
        }

        static bool LastOpening(BossBeat beat) => SamuraiArt.StrokeOf(beat.Id) == SamuraiStroke.Open && beat.Id.EndsWith("3", System.StringComparison.Ordinal);

        // A line come open with every other that hangs there: a band of white closing on it and blossom out of the whole
        // length of it, light enough for eight at once. It hangs on until the last sheathing.
        void OugiOpens(HazardState hazard, BossBeat beat)
        {
            bool last = LastOpening(beat);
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
                Hear(Sound.SamuraiOpen, _nightMiddle, 1);
                Shockwave(_nightMiddle, last ? 15 : 9, new Color(1f, 0.86f, 0.93f, last ? 0.9f : 0.6f), last);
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

        // The pictures the night is made of, drawn one a frame before it is wanted.
        void PlanNight()
        {
            _night = new List<NightPiece>();
            NightPiece Piece(string name, Sprite sprite, Vector3 at, int order, float alpha, int side = 0)
            {
                var renderer = Renderer(_root.transform, name, sprite, Color.clear);
                renderer.sortingOrder = order;
                renderer.enabled = false;
                return new NightPiece { Renderer = renderer, At = at, Side = side, Alpha = alpha };
            }
            float chunk = SamuraiNightArt.ChunkSize / Sprites.PixelsPerUnit;
            for (int half = 0; half < 2; half++)
                for (int y = 0; y < SamuraiNightArt.Chunks; y++)
                    for (int x = 0; x < SamuraiNightArt.Chunks; x++)
                    {
                        if (!SamuraiNightArt.Holds(x, y, half)) continue;
                        int cx = x, cy = y, h = half;
                        _nightToDraw.Add(() => Piece("Night water", Sprites.Centered($"fx/samurainight/{cx}{cy}{h}", () => SamuraiNightArt.Floor(cx, cy, h)),
                            new Vector3((cx - 1) * chunk, (1 - cy) * chunk, 0), NightFloorOrder, 1, h == 0 ? 1 : -1));
                    }
            // Round the court: the dark let in over the last tile and a half, whole beyond it.
            const float dark = 0.86f;
            var night = SamuraiNightArt.Night;
            for (int side = 0; side < 4; side++)
            {
                int turn = side;
                var outward = side == 0 ? Vector3.up : side == 1 ? Vector3.left : side == 2 ? Vector3.down : Vector3.right;
                float shore = 28f / Sprites.PixelsPerUnit;
                for (int k = 0; k < 3; k++)
                {
                    int part = k;
                    _nightToDraw.Add(() =>
                    {
                        var along = new Vector3(outward.y, -outward.x, 0) * ((part - 1) * chunk);
                        // Between the sides' own: the corners are filled by the sheets beyond.
                        var piece = Piece("Night shore", Sprites.Centered("fx/samurainight/shore", SamuraiNightArt.Shore), outward * (CourtHalf + shore / 2) + along, DarkOrder + 6, dark);
                        piece.Renderer.transform.localRotation = Quaternion.Euler(0, 0, turn * 90);
                        return piece;
                    });
                }
                _nightToDraw.Add(() =>
                {
                    bool flat = outward.x != 0;
                    // Those over and under reach right across; those at the sides only between them.
                    var piece = Piece("Night", Shapes.Square, outward * (CourtHalf + shore + 20), DarkOrder + 6, dark);
                    piece.Renderer.transform.localScale = flat ? new Vector3(40, 2 * (CourtHalf + shore), 1) : new Vector3(100, 40, 1);
                    piece.Tint = new Color(night.R / 255f, night.G / 255f, night.B / 255f);
                    return piece;
                });
            }
            foreach (int hand in new[] { 1, -1 })
            {
                int way = hand;
                float treeWide = SamuraiNightArt.TreeWidth / (float)Sprites.PixelsPerUnit, boughWide = SamuraiNightArt.BoughWidth / (float)Sprites.PixelsPerUnit, boughHigh = SamuraiNightArt.BoughHeight / (float)Sprites.PixelsPerUnit;
                _nightToDraw.Add(() =>
                {
                    var piece = Piece("Night cherry", Sprites.Centered("fx/samurainight/tree", SamuraiNightArt.Tree), new Vector3(-way * (CourtHalf + 0.6f + treeWide / 2), 1.5f, 0), DarkOrder + 7, 1);
                    piece.Renderer.flipX = way < 0;
                    return piece;
                });
                _nightToDraw.Add(() =>
                {
                    var piece = Piece("Night cherry", Sprites.Centered("fx/samurainight/bough", SamuraiNightArt.Bough), new Vector3(-way * (boughWide / 2 - 1), CourtHalf + 0.4f + boughHigh / 2, 0), DarkOrder + 7, 1);
                    piece.Renderer.flipX = way < 0;
                    return piece;
                });
            }
        }

        // Once a frame, after the finisher's own frame is set (UpdateFinisher).
        void DrawOugiNight(float deltaTime)
        {
            bool there = _bossInView?.Id == SamuraiId;
            if (_night == null && there) PlanNight();
            float since = Time.time - _ougiAt, strength = _ougiAt < 0 ? 0 : Mathf.Clamp01((since - 0.08f) / NightRises), parted = 0;
            if (_nightEnds >= 0)
            {
                float gone = (Time.time - _nightEnds) / (_nightTorn ? NightParts : NightFades);
                parted = _nightTorn && !Settings.ReduceMotion ? 1 - Mathf.Pow(1 - Mathf.Clamp01(gone), 3) : 0;
                // Parting it stays whole a while, so that the cut through it is seen.
                strength *= 1 - (_nightTorn ? Mathf.Clamp01((gone - 0.3f) / 0.7f) : Mathf.Clamp01(gone));
            }
            // She is gone (won, or everyone fell): nothing of it stays.
            if (!there && _nightEnds < 0) strength = 0;
            _nightShown = strength;
            // One picture a frame while there is time; all that is left as soon as the night falls.
            for (int most = strength > 0 ? 6 : there ? 1 : 0; most > 0 && _nightToDraw.Count > 0; most--)
            {
                _night.Add(_nightToDraw[0]());
                _nightToDraw.RemoveAt(0);
            }
            if (_night != null)
            {
                var apart = new Vector3(SamuraiNightArt.Slope, 1, 0).normalized * (PartsBy * parted);
                foreach (var piece in _night)
                {
                    piece.Renderer.enabled = strength > 0;
                    if (strength <= 0) continue;
                    piece.Renderer.transform.localPosition = _nightMiddle + piece.At + apart * piece.Side;
                    var color = piece.Tint;
                    color.a = piece.Alpha * strength;
                    piece.Renderer.color = color;
                }
            }
            DrawNightCut(strength);
            DrawFace();
        }

        // The light along the cut the night parts by: whole for an instant, then closing.
        void DrawNightCut(float strength)
        {
            float age = Time.time - _nightEnds;
            bool on = _nightEnds >= 0 && _nightTorn && age < 0.5f && strength > 0;
            if (_nightCut == null)
            {
                if (!on) return;
                _nightCut = Renderer(_root.transform, "Night cut", Shapes.Square, Color.clear);
                _nightCut.sortingOrder = FxOverOrder + 3;
            }
            _nightCut.enabled = on;
            if (!on) return;
            float u = Mathf.Clamp01(age / 0.5f), px = 1f / Sprites.PixelsPerUnit;
            _nightCut.transform.localPosition = _nightMiddle;
            _nightCut.transform.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(SamuraiNightArt.Slope, 1) * Mathf.Rad2Deg);
            _nightCut.transform.localScale = new Vector3(44, Mathf.Max(1, Mathf.Round(9 * (1 - u) * (1 - u))) * px, 1);
            _nightCut.color = new Color(1, 1, 1, 0.95f * (1 - u * u));
        }

        // Her face as the ougi is named: the picture cut open across its upper third, she looks out of it from under the
        // hat, the guard goes up under her thumb, and it closes before the first mark is on the floor.
        void DrawFace()
        {
            float age = Time.time - _faceAt;
            bool on = age >= 0 && age < World.AnnounceSeconds && OugiRuns;
            FaceShown = on;
            if (_faceBand == null)
            {
                if (!on) return;
                SpriteRenderer Part(string name, Sprite sprite, int order)
                {
                    var part = Renderer(_root.transform, name, sprite, Color.clear);
                    part.sortingOrder = FaceOrder + order;
                    return part;
                }
                _faceBand = Part("Ougi face", Shapes.Square, 0);
                _faceStreaks = new SpriteRenderer[14];
                for (int i = 0; i < _faceStreaks.Length; i++) _faceStreaks[i] = Part("Ougi face", Shapes.Square, 1);
                _face = Part("Ougi face", Sprites.Centered("fx/samurainight/face0", () => SamuraiNightArt.Face(false)), 2);
                _faceOver = Part("Ougi face", Shapes.Square, 3);
                _faceUnder = Part("Ougi face", Shapes.Square, 3);
            }
            _faceBand.enabled = _face.enabled = _faceOver.enabled = _faceUnder.enabled = on;
            foreach (var streak in _faceStreaks) streak.enabled = on && !Settings.ReduceMotion;
            if (!on) return;
            bool still = Settings.ReduceMotion, drawn = age >= FaceDraws;
            float half = _camera.orthographicSize, wide = half * _camera.aspect;
            float tall = SamuraiNightArt.FaceHeight / (float)Sprites.PixelsPerUnit, broad = SamuraiNightArt.FaceWidth / (float)Sprites.PixelsPerUnit;
            // A third of the picture high, and no wider than most of an upright phone.
            float size = Mathf.Min(0.34f * 2 * half / tall, 0.86f * 2 * wide / broad), high = size * tall;
            float open = still ? 1 : Mathf.Min(1 - Mathf.Pow(1 - Mathf.Clamp01(age / FaceOpens), 3), 1 - Mathf.Pow(Mathf.Clamp01((age - FaceCloses) / (World.AnnounceSeconds - FaceCloses)), 2));
            float alpha = still ? Mathf.Min(Mathf.Clamp01(age / FaceOpens), Mathf.Clamp01((World.AnnounceSeconds - age) / 0.14f)) : 1;
            var middle = _camera.transform.position - _root.transform.position;
            // Under the boss's bar at the top, the finisher's name lying over its lower edge (GameRoot.DrawFinisherName).
            middle = new Vector3(middle.x, middle.y + half * 0.6f, 0);
            float px = size / Sprites.PixelsPerUnit;
            _faceBand.transform.localPosition = middle;
            _faceBand.transform.localScale = new Vector3(wide * 2 + 4, high * open, 1);
            _faceBand.color = new Color(0.07f, 0.03f, 0.09f, 0.94f * alpha);
            _face.sprite = drawn ? Sprites.Centered("fx/samurainight/face1", () => SamuraiNightArt.Face(true)) : _face.sprite;
            if (!drawn) _face.sprite = Sprites.Centered("fx/samurainight/face0", () => SamuraiNightArt.Face(false));
            // She drifts a little across it, and starts as the guard goes up.
            float drift = still ? 0 : (0.5f - age) * 0.7f * size, start = still || !drawn ? 0 : 0.06f * Mathf.Clamp01(1 - (age - FaceDraws) / 0.16f);
            _face.transform.localPosition = middle + new Vector3(drift, 0, 0);
            _face.transform.localScale = new Vector3(size * (1 + start), size * (1 + start) * open, 1);
            _face.color = new Color(1, 1, 1, alpha);
            foreach (var (edge, side) in new[] { (_faceOver, 1), (_faceUnder, -1) })
            {
                edge.transform.localPosition = middle + new Vector3(0, side * high * open / 2, 0);
                edge.transform.localScale = new Vector3(wide * 2 + 4, (drawn ? 2 : 3) * px, 1);
                edge.color = new Color(1f, 0.86f, 0.93f, alpha);
            }
            for (int i = 0; i < _faceStreaks.Length && !still; i++)
            {
                float length = 3 + 6 * PixelNoise.Value(i, 1, 101), span = 2 * wide + 14, speed = 26 + 30 * PixelNoise.Value(i, 2, 101);
                float x = Mathf.Repeat(PixelNoise.Value(i, 3, 101) * span + age * speed, span) - span / 2;
                _faceStreaks[i].transform.localPosition = middle + new Vector3(-x, (PixelNoise.Value(i, 4, 101) - 0.5f) * high * 0.94f * open, 0);
                _faceStreaks[i].transform.localScale = new Vector3(length, (i % 4 == 0 ? 2 : 1) * px, 1);
                _faceStreaks[i].color = i % 3 == 0 ? new Color(1f, 0.56f, 0.76f, 0.4f) : new Color(0.75f, 0.8f, 1f, 0.26f);
            }
            if (!drawn || _faceClicked == _faceAt) return;
            _faceClicked = _faceAt;
            Hear(Sound.SamuraiClick, middle, 1);
        }

        float _faceClicked = -100;
    }
}
