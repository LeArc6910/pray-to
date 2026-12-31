using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- What only a finisher may put on the picture (Docs/BossUltimate.md): the court gone and a place of its own there,
    // its name written large over the top of it (never a picture of the boss: 2026-12-24), and all of it over as the last of its blows lands. The
    // shared frame (WorldView.Finisher.cs: the dark, the view drawn back, the flash as it goes off) goes on under it.
    // Here is what every one of them does alike. What one shows is an UltimateScene in a file of its boss's own
    // (WorldView.<Boss>.Ultimates.cs), told of through the boss's line below, so that all of them can be made side by
    // side: a line nobody has filled in costs nothing. The rules are Core's (World.Ultimate.cs); a place lies under the
    // marks on the floor or off the floor altogether, and hides none of them. ----
    sealed partial class WorldView
    {
        partial void BlackKnightUltimates(UltimateBook book);
        partial void SilkMotherUltimates(UltimateBook book);
        partial void VoidLordUltimates(UltimateBook book);
        partial void ShrineSamuraiUltimates(UltimateBook book);
        partial void VeinEaterUltimates(UltimateBook book);
        partial void LavaTitanUltimates(UltimateBook book);
        partial void CrownWraithUltimates(UltimateBook book);
        partial void TideSerpentUltimates(UltimateBook book);
        partial void MadGeneralUltimates(UltimateBook book);
        partial void CrystalQueenUltimates(UltimateBook book);
        partial void AntlionUltimates(UltimateBook book);
        partial void CaveWardenUltimates(UltimateBook book);
        partial void GateTwinsUltimates(UltimateBook book);
        partial void RoyalColossusUltimates(UltimateBook book);
        partial void PlagueMarshalUltimates(UltimateBook book);
        partial void VoidDevourerUltimates(UltimateBook book);
        partial void FallenApostleUltimates(UltimateBook book);
        partial void OldDemonKingUltimates(UltimateBook book);
        partial void HeroKyleUltimates(UltimateBook book);
        partial void RedDragonUltimates(UltimateBook book);
        partial void BlackHydraUltimates(UltimateBook book);

        sealed class UltimateBook
        {
            internal readonly List<UltimateScene> Scenes = new List<UltimateScene>();
            public void Add(UltimateScene scene) => Scenes.Add(scene);
        }

        List<UltimateScene> _ultimates;

        List<UltimateScene> Ultimates
        {
            get
            {
                if (_ultimates != null) return _ultimates;
                var book = new UltimateBook();
                BlackKnightUltimates(book);
                SilkMotherUltimates(book);
                VoidLordUltimates(book);
                ShrineSamuraiUltimates(book);
                VeinEaterUltimates(book);
                LavaTitanUltimates(book);
                CrownWraithUltimates(book);
                TideSerpentUltimates(book);
                MadGeneralUltimates(book);
                CrystalQueenUltimates(book);
                AntlionUltimates(book);
                CaveWardenUltimates(book);
                GateTwinsUltimates(book);
                RoyalColossusUltimates(book);
                PlagueMarshalUltimates(book);
                VoidDevourerUltimates(book);
                FallenApostleUltimates(book);
                OldDemonKingUltimates(book);
                HeroKyleUltimates(book);
                RedDragonUltimates(book);
                BlackHydraUltimates(book);
                return _ultimates = book.Scenes;
            }
        }

        // A pair's finishers are the first's, whichever of them winds up.
        internal static string WholeOf(string boss) => IsGateTwin(boss) ? "gate_twins" : boss;

        UltimateScene SceneOf(string boss, string attack)
        {
            if (boss == null || attack == null) return null;
            boss = WholeOf(boss);
            foreach (var scene in Ultimates) if (scene.Boss == boss && scene.Attack == attack) return scene;
            return null;
        }

        bool HasScene(string boss)
        {
            if (boss == null) return false;
            boss = WholeOf(boss);
            foreach (var scene in Ultimates) if (scene.Boss == boss) return true;
            return false;
        }

        UltimateScene SceneOf(HazardState hazard)
        {
            var (boss, attack) = BlowOf(hazard);
            return SceneOf(boss, attack);
        }

        // The one under way, and that of the finisher the shared frame is at.
        UltimateScene SceneNow
        {
            get
            {
                foreach (var scene in Ultimates) if (scene.Runs) return scene;
                return null;
            }
        }
        UltimateScene FinisherScene => FinisherStage == FinisherBeat.None || _finisherAttack == null ? null : SceneOf(FinisherBoss, _finisherAttack.Id);

        // For the playtests: which place is there and how much of it, and whether its name is up.
        public string SceneName { get; private set; } = "";
        public float SceneShown { get; private set; }
        public bool NameShown { get; private set; }
        // And where, in Ui points.
        public Rect UltimateNameAt { get; private set; }
        Color _sceneEdge = Color.white;

        // How far an ordinary blow of a boss with places of its own presses on the picture beside a finisher's: its blows
        // are the same, only the shaking, the white of the screen, the scorch and the wide effects are less.
        const float SoftShake = 0.5f, SoftFlash = 0.55f, SoftBurn = 0.65f, SoftFx = 0.62f;
        // 0 for such a boss's ordinary attack, 1 for a finisher (and for every boss that has none).
        float _bossLoud = 1;

        float Press(float softest) => Mathf.Lerp(softest, 1, _bossLoud);

        // Once a frame, before the shared frame looks at the boss.
        void TrackUltimates(EntityView? active)
        {
            _bossLoud = active is EntityView boss && boss.BossAttack != null && !IsFinisher(boss.BossAttack) && HasScene(boss.Boss?.Id) ? 0 : 1;
            foreach (var scene in Ultimates) scene.Track(active);
        }

        // And after it.
        void DrawUltimates()
        {
            (SceneName, SceneShown, NameShown, _sceneEdge) = ("", 0, false, Color.white);
            UltimateNameAt = default;
            foreach (var scene in Ultimates)
            {
                scene.Draw();
                NameShown |= scene.NameUp;
                if (scene.NameUp) UltimateNameAt = scene.NameAt;
                if (scene.Shown <= SceneShown) continue;
                (SceneName, SceneShown, _sceneEdge) = (scene.Attack, scene.Shown, scene.Edge);
            }
        }

        // From a finisher's telegraph to its last landing (seconds); null for one with no place of its own.
        float? SceneSeconds(EntityView view)
        {
            if (view.BossAttack == null || SceneOf(view.Boss?.Id, view.BossAttack.Id) == null) return null;
            float last = view.BossAttack.Telegraph;
            foreach (var beat in view.BossAttack.Beats) if (beat.InPhase(view.Phase)) last = Mathf.Max(last, beat.LastLands);
            return last;
        }

        // A mark of one that is not yet its end: the shared frame does not go off at it.
        bool SceneHolds(HazardState hazard) => SceneOf(hazard) is UltimateScene scene && !(BeatOf(hazard) is BossBeat beat && scene.Last(beat));

        // One picture of a place, about its middle.
        sealed class ScenePiece
        {
            public SpriteRenderer Renderer;
            public Vector3 At;
            // Which side of the last cut it goes to where the place parts: 1 over it, -1 under it, 0 stays and fades.
            public int Side;
            public float Alpha = 1;
            public Color Tint = Color.white;
        }

        // A finisher's name as it is named: the one word in the boss's sheet (boss_attacks.csv), painted a boss's own way in
        // pictures that come one after another over the second the host waits (World.AnnounceSeconds) and no longer. With a
        // band it is a cut open across the whole picture; without, it is only there on what lies behind it. However long or
        // short the name, in one line or two, it is made to fit the picture, wide or upright. No picture of the boss is in it.
        sealed class NameCut
        {
            // Of its pictures, one for each finisher.
            public string Key { get; set; }
            public LetterStyle Style { get; set; }
            // What is left free round the letters for what is painted there (pixels of a picture whose letters are 48 tall).
            public int MarginX = 14, MarginY = 12;
            // The letters laid out, and which picture; as large as the words' own Width and Height.
            public System.Func<NameWords, int, PixelImage> Picture { get; set; }
            // When each of its pictures comes (seconds), the first at 0.
            public float[] Comes = { 0 };
            public bool Band = true;
            public Color Back = new Color(0.07f, 0.03f, 0.09f, 0.94f), Line = Color.white, Streak = new Color(1, 1, 1, 0.3f), StreakToo = new Color(1, 1, 1, 0.2f);
            // Of the picture's height and width at most; where: across from the middle (-1 the left edge, 1 the right), and up.
            public float High = 0.3f, Wide = 0.94f, Up = 0.56f;
            public float Side { get; set; }
            // Tiles it drifts in that second.
            public float Drift = 0.7f;
            // Heard as its last picture comes, or as this one of them does.
            public Sound? Sounds { get; set; }
            public int SoundsAt = -1;
        }

        // A finisher's own place. A boss's says what lies in it (Plan), when it is over (Last), and whatever else is only its.
        abstract class UltimateScene
        {
            // The place comes up behind the name, goes quietly when it is broken off, and at its end parts or fades.
            const float Rises = 0.35f, Fades = 0.8f, PartSeconds = 1.05f, PartsBy = 3.2f;
            const float NameOpens = 0.12f, NameCloses = 0.86f;
            // Longer than any: one nobody saw the end of.
            const float Most = 13;
            // Under the light of the arena's edge (30) and everything laid on the floor, over the ground and its circles.
            const int NameOrder = 29500;
            protected const int GroundOrder = 29, RoundOrder = DarkOrder + 6;
            protected const float ChunkTiles = UltimateArt.ChunkSize / 16f, ShoreTiles = UltimateArt.ShoreHeight / 16f;

            protected readonly WorldView View;
            public readonly string Boss, Attack;

            protected UltimateScene(WorldView view, string boss, string attack) => (View, Boss, Attack) = (view, boss, attack);

            // How much the frame every finisher has still darkens it: the place is the dark.
            public virtual float Dark => 0.06f;
            // What the light round the arena's edge turns to.
            public virtual Color Edge => Color.white;
            // Whether it comes apart along a cut at its end, and how far down that goes for each tile across.
            public virtual bool Parts => false;
            public virtual float Slope => 0.42f;
            // Half the arena's floor, over which nothing of what stands round it may lie.
            protected virtual float Half => 9.6f;
            protected virtual NameCut Cut => null;

            // Whether a landing of this beat is its end.
            public abstract bool Last(BossBeat beat);
            // Whether what lands in this beat has a picture that is all its own: the shared surge is not laid over it.
            public virtual bool Own(BossBeat beat) => false;
            // Its pictures, put in line to be drawn one a frame before they are wanted (Piece, Ground, Round).
            protected abstract void Plan();
            protected virtual void Begins() { }
            // Whole: the last of it landed; otherwise it was broken off.
            protected virtual void Ends(bool whole) { }
            // Once a frame while its boss is there, however much of it is shown.
            protected virtual void Moves(float strength) { }

            // Under way, from its name to its last landing.
            public bool Runs => _live && !_done && Time.time - _at < Most;
            public float Shown { get; private set; }
            public bool NameUp { get; private set; }
            // The middle of the arena.
            public Vector3 Middle { get; private set; }
            protected float Since => Time.time - _at;

            bool _live, _wound, _done, _torn;
            float _at = -100, _nameAt = -100, _lost = -100, _ends = -1, _nameHeard = -100;
            List<ScenePiece> _pieces;
            readonly List<System.Func<ScenePiece>> _toDraw = new List<System.Func<ScenePiece>>();
            SpriteRenderer _cut, _band, _name, _over, _under;
            int _rows;
            SpriteRenderer[] _streaks;

            public void Track(EntityView? active)
            {
                bool mine = active is EntityView boss && WholeOf(boss.Boss?.Id) == Boss && boss.BossAttack?.Id == Attack;
                var state = mine ? active.Value.BossState : BossState.Dormant;
                bool winding = state == BossState.Announce || state == BossState.Telegraph;
                _live = winding || state == BossState.Recover;
                if (winding && !_wound)
                {
                    (_done, _torn, _ends) = (false, false, -1);
                    _at = Time.time;
                    // Come in once it is already wound up, there is no name to see any more.
                    _nameAt = state == BossState.Announce ? Time.time : -100;
                    Middle = View.ArenaFocus(active.Value.Position);
                    Begins();
                }
                _wound = winding;
                // Broken off, or the last landing never told: it goes as it came.
                if (_ends >= 0 || _done || _at <= 0 || Runs) return;
                if (_lost < _at) _lost = Time.time;
                if (Time.time - _lost > 0.35f) End(false);
            }

            public void End(bool whole)
            {
                _done = true;
                if (_ends >= 0) return;
                _ends = Time.time;
                _torn = whole && Parts;
                Ends(whole);
            }

            // ---- what a boss's Plan lays ----

            protected void Piece(string name, System.Func<Sprite> sprite, Vector3 at, int order, float alpha = 1, int side = 0, bool flip = false, Color? tint = null, float turn = 0, Vector3? scale = null,
                System.Action<ScenePiece> laid = null) =>
                _toDraw.Add(() =>
                {
                    var renderer = Renderer(View._root.transform, name, sprite(), Color.clear);
                    renderer.sortingOrder = order;
                    renderer.enabled = false;
                    renderer.flipX = flip;
                    renderer.transform.localRotation = Quaternion.Euler(0, 0, turn);
                    renderer.transform.localScale = scale ?? Vector3.one;
                    var piece = new ScenePiece { Renderer = renderer, At = at, Side = side, Alpha = alpha, Tint = tint ?? Color.white };
                    laid?.Invoke(piece);
                    return piece;
                });

            // A picture it will want later, drawn ahead with the rest.
            protected void Ready(System.Func<Sprite> sprite) => _toDraw.Add(() => { sprite(); return null; });

            // The floor of it: three by three pictures of UltimateArt.ChunkSize about the middle. One that Parts gives its
            // halves (0 over the cut, 1 under it); any other is only asked for half 0.
            protected void Ground(string key, System.Func<int, int, int, PixelImage> floor)
            {
                for (int half = 0; half < (Parts ? 2 : 1); half++)
                    for (int y = 0; y < UltimateArt.Chunks; y++)
                        for (int x = 0; x < UltimateArt.Chunks; x++)
                        {
                            if (Parts && !UltimateArt.Holds(x, y, half, Slope)) continue;
                            int cx = x, cy = y, h = half;
                            Piece(key + " ground", () => Sprites.Centered($"fx/{key}/{cx}{cy}{h}", () => floor(cx, cy, h)),
                                new Vector3((cx - 1) * ChunkTiles, (1 - cy) * ChunkTiles, 0), GroundOrder, side: !Parts ? 0 : h == 0 ? 1 : -1);
                        }
            }

            // Round the arena: a colour let in over the last tile and a half, whole beyond it.
            protected void Round(string key, Color color, float alpha)
            {
                for (int side = 0; side < 4; side++)
                {
                    var outward = side == 0 ? Vector3.up : side == 1 ? Vector3.left : side == 2 ? Vector3.down : Vector3.right;
                    // Between the sides' own: the corners are filled by the sheets beyond.
                    for (int k = 0; k < UltimateArt.Chunks; k++)
                        Piece(key + " shore", () => Sprites.Centered("fx/ultimate/shore", UltimateArt.Shore),
                            outward * (Half + ShoreTiles / 2) + new Vector3(outward.y, -outward.x, 0) * ((k - 1) * ChunkTiles), RoundOrder, alpha, tint: color, turn: side * 90);
                    // Those over and under reach right across; those at the sides only between them.
                    Piece(key, () => Shapes.Square, outward * (Half + ShoreTiles + 20), RoundOrder, alpha, tint: color,
                        scale: outward.x != 0 ? new Vector3(40, 2 * (Half + ShoreTiles), 1) : new Vector3(100, 40, 1));
                }
            }

            // ---- once a frame, after the finisher's own frame is set (UpdateFinisher) ----

            public void Draw()
            {
                bool there = WholeOf(View._bossInView?.Id) == Boss;
                if (_pieces == null && there)
                {
                    _pieces = new List<ScenePiece>();
                    Plan();
                    if (Cut is NameCut cut)
                        for (int i = 0; i < cut.Comes.Length; i++)
                        {
                            int f = i;
                            _toDraw.Add(() => { NameOf(cut, NameWritten, RowsFor(cut, NameWritten), f); return null; });
                        }
                }
                float strength = _at < 0 ? 0 : Mathf.Clamp01((Since - 0.08f) / Rises), parted = 0;
                if (_ends >= 0)
                {
                    float gone = (Time.time - _ends) / (_torn ? PartSeconds : Fades);
                    parted = _torn && !Settings.ReduceMotion ? 1 - Mathf.Pow(1 - Mathf.Clamp01(gone), 3) : 0;
                    // Parting it stays whole a while, so that the cut through it is seen.
                    strength *= 1 - (_torn ? Mathf.Clamp01((gone - 0.3f) / 0.7f) : Mathf.Clamp01(gone));
                }
                // Its boss is gone (won, or everyone fell): nothing of it stays.
                if (!there && _ends < 0) strength = 0;
                Shown = strength;
                // One picture a frame while there is time; all that is left as soon as it is wanted.
                for (int most = strength > 0 ? 6 : there ? 1 : 0; most > 0 && _toDraw.Count > 0; most--)
                {
                    if (_toDraw[0]() is ScenePiece drawn) _pieces.Add(drawn);
                    _toDraw.RemoveAt(0);
                }
                if (_pieces != null)
                {
                    var apart = new Vector3(Slope, 1, 0).normalized * (PartsBy * parted);
                    foreach (var piece in _pieces)
                    {
                        piece.Renderer.enabled = strength > 0;
                        if (strength <= 0) continue;
                        piece.Renderer.transform.localPosition = Middle + piece.At + apart * piece.Side;
                        var color = piece.Tint;
                        color.a = piece.Alpha * strength;
                        piece.Renderer.color = color;
                    }
                }
                DrawCut(strength);
                DrawName();
                if (there || strength > 0) Moves(strength);
            }

            // The light along the cut it parts by: whole for an instant, then closing.
            void DrawCut(float strength)
            {
                float age = Time.time - _ends;
                bool on = _ends >= 0 && _torn && age < 0.5f && strength > 0;
                if (_cut == null)
                {
                    if (!on) return;
                    _cut = Renderer(View._root.transform, "Ultimate cut", Shapes.Square, Color.clear);
                    _cut.sortingOrder = FxOverOrder + 3;
                }
                _cut.enabled = on;
                if (!on) return;
                float u = Mathf.Clamp01(age / 0.5f), px = 1f / Sprites.PixelsPerUnit;
                _cut.transform.localPosition = Middle;
                _cut.transform.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(Slope, 1) * Mathf.Rad2Deg);
                _cut.transform.localScale = new Vector3(44, Mathf.Max(1, Mathf.Round(9 * (1 - u) * (1 - u))) * px, 1);
                _cut.color = new Color(1, 1, 1, 0.95f * (1 - u * u));
            }

            // The name as the sheet has it, wherever its boss stands in that sheet.
            string NameWritten
            {
                get
                {
                    if (View._bossInView != null)
                        foreach (var attack in View._bossInView.Attacks) if (attack.Id == Attack) return attack.Name;
                    return "";
                }
            }

            static NameWords Words(NameCut cut, string name, int rows) => FinisherLetters.Lay(name, cut.Style, rows, cut.MarginX, cut.MarginY);
            static Sprite NameOf(NameCut cut, string name, int rows, int frame) => Sprites.Centered($"fx/{cut.Key}/{name}/{rows}/{frame}", () => cut.Picture(Words(cut, name, rows), frame));

            // Of a view this size, how much a picture so large is drawn out to be as large as it may.
            float SizeOf(NameCut cut, float width, float height)
            {
                float half = View._camera.orthographicSize;
                return Mathf.Min(cut.High * 2 * half * Sprites.PixelsPerUnit / height, cut.Wide * 2 * half * View._camera.aspect * Sprites.PixelsPerUnit / width);
            }

            // In two lines where that leaves the letters a good deal larger: a name of two words on an upright phone.
            string _rowsFor;
            float _rowsAspect;
            int RowsFor(NameCut cut, string name)
            {
                if (_rowsFor == name && Mathf.Abs(_rowsAspect - View._camera.aspect) < 0.01f) return _rows;
                (_rowsFor, _rowsAspect, _rows) = (name, View._camera.aspect, 1);
                if (FinisherLetters.Lines(name, 2).Length < 2) return _rows;
                NameWords one = Words(cut, name, 1), two = Words(cut, name, 2);
                return _rows = SizeOf(cut, two.Width, two.Height) > 1.2f * SizeOf(cut, one.Width, one.Height) ? 2 : 1;
            }

            // Where the name lies on the screen (Ui points, for the playtests too), and how much of its size it kept.
            public Rect NameAt { get; private set; }
            float _nameKeeps = 1, _namePlacedFor = -1;

            // The name is drawn in the world, under the HUD: clear of what covers it (GameRoot.InTheWay), smaller where nothing
            // takes it whole. On a phone held sideways the goal list and the skill keys lay over its first and last letters
            // (2026-12-29). `middle` is from the middle of the view, in tiles.
            void KeepClear(float broad, float high, ref Vector2 middle)
            {
                var view = Ui.FullScreen;
                float point = view.height / (2 * View._camera.orthographicSize);
                var at = new Vector2(view.center.x + middle.x * point, view.center.y - middle.y * point);
                var covering = View.Covering;
                Rect Sized(float keeps) => new Rect(at.x - broad * keeps * point / 2, at.y - high * keeps * point / 2, broad * keeps * point, high * keeps * point);
                // Chosen once as it comes, and again only if something came over it.
                bool stands = _namePlacedFor == _nameAt && !covering.Any(o => o.Overlaps(NameAt));
                if (!stands)
                {
                    _namePlacedFor = _nameAt;
                    (_nameKeeps, NameAt) = (1, Sized(1));
                    var screen = new Rect(0, 0, Ui.Width, Ui.Height);
                    if (covering.Any(o => o.Overlaps(NameAt)))
                        for (float keeps = 1; keeps > 0.35f; keeps -= 0.05f)
                        {
                            if (!(Ui.NearestClear(Sized(keeps), covering, screen) is Rect clear)) continue;
                            (_nameKeeps, NameAt) = (keeps, clear);
                            break;
                        }
                }
                middle = new Vector2((NameAt.center.x - view.center.x) / point, (view.center.y - NameAt.center.y) / point);
            }

            void DrawName()
            {
                var cut = Cut;
                if (cut == null) return;
                float age = Time.time - _nameAt;
                bool on = age >= 0 && age < World.AnnounceSeconds && Runs && FinisherLetters.Knows(NameWritten), band = cut.Band, still = Settings.ReduceMotion;
                NameUp = on;
                if (_name == null)
                {
                    if (!on) return;
                    SpriteRenderer Part(int order)
                    {
                        var part = Renderer(View._root.transform, "Ultimate name", Shapes.Square, Color.clear);
                        part.sortingOrder = NameOrder + order;
                        return part;
                    }
                    _band = Part(0);
                    _streaks = new SpriteRenderer[14];
                    for (int i = 0; i < _streaks.Length; i++) _streaks[i] = Part(1);
                    _name = Part(2);
                    _over = Part(3);
                    _under = Part(3);
                }
                _name.enabled = on;
                _band.enabled = _over.enabled = _under.enabled = on && band;
                foreach (var streak in _streaks) streak.enabled = on && band && !still;
                if (!on) return;
                int frame = 0;
                while (frame + 1 < cut.Comes.Length && age >= cut.Comes[frame + 1]) frame++;
                bool drawn = frame == cut.Comes.Length - 1;
                float half = View._camera.orthographicSize, wide = half * View._camera.aspect;
                string name = NameWritten;
                var picture = NameOf(cut, name, RowsFor(cut, name), frame);
                float width = picture.rect.width, height = picture.rect.height;
                // So much of the picture high, and never wider than it.
                float size = SizeOf(cut, width, height), high = size * height / Sprites.PixelsPerUnit, broad = size * width / Sprites.PixelsPerUnit;
                float open = still || !band ? 1 : Mathf.Min(1 - Mathf.Pow(1 - Mathf.Clamp01(age / NameOpens), 3), 1 - Mathf.Pow(Mathf.Clamp01((age - NameCloses) / (World.AnnounceSeconds - NameCloses)), 2));
                float alpha = still || !band ? Mathf.Min(Mathf.Clamp01(age / NameOpens), Mathf.Clamp01((World.AnnounceSeconds - age) / 0.14f)) : 1;
                var middle = View._camera.transform.position - View._root.transform.position;
                // Under the boss's bar at the top; the small name under that bar waits until this one is gone (GameRoot.DrawFinisherName).
                var from = new Vector2(cut.Side * Mathf.Max(0, wide - broad / 2), half * cut.Up);
                KeepClear(broad, high, ref from);
                (size, high) = (size * _nameKeeps, high * _nameKeeps);
                float across = middle.x;
                middle = new Vector3(middle.x + from.x, middle.y + from.y, 0);
                float px = size / Sprites.PixelsPerUnit;
                _name.sprite = picture;
                // It drifts a little across, and starts as the last of its pictures comes.
                float drift = still ? 0 : (0.5f - age) * cut.Drift * size, start = still || !drawn || cut.Comes.Length < 2 ? 0 : 0.06f * Mathf.Clamp01(1 - (age - cut.Comes[frame]) / 0.16f);
                _name.transform.localPosition = middle + new Vector3(drift, 0, 0);
                _name.transform.localScale = new Vector3(size * (1 + start), size * (1 + start) * open, 1);
                _name.color = new Color(1, 1, 1, alpha);
                if (band)
                {
                    Color Faded(Color color) => new Color(color.r, color.g, color.b, color.a * alpha);
                    var strip = new Vector3(across, middle.y, 0);
                    _band.transform.localPosition = strip;
                    _band.transform.localScale = new Vector3(wide * 2 + 4, high * open, 1);
                    _band.color = Faded(cut.Back);
                    foreach (var (edge, side) in new[] { (_over, 1), (_under, -1) })
                    {
                        edge.transform.localPosition = strip + new Vector3(0, side * high * open / 2, 0);
                        edge.transform.localScale = new Vector3(wide * 2 + 4, (drawn ? 2 : 3) * px, 1);
                        edge.color = Faded(cut.Line);
                    }
                    for (int i = 0; i < _streaks.Length && !still; i++)
                    {
                        float length = 3 + 6 * PixelNoise.Value(i, 1, 101), span = 2 * wide + 14, speed = 26 + 30 * PixelNoise.Value(i, 2, 101);
                        float x = Mathf.Repeat(PixelNoise.Value(i, 3, 101) * span + age * speed, span) - span / 2;
                        _streaks[i].transform.localPosition = strip + new Vector3(-x, (PixelNoise.Value(i, 4, 101) - 0.5f) * high * 0.94f * open, 0);
                        _streaks[i].transform.localScale = new Vector3(length, (i % 4 == 0 ? 2 : 1) * px, 1);
                        _streaks[i].color = i % 3 == 0 ? cut.Streak : cut.StreakToo;
                    }
                }
                if (frame < (cut.SoundsAt < 0 ? cut.Comes.Length - 1 : cut.SoundsAt) || _nameHeard == _nameAt || !(cut.Sounds is Sound sound)) return;
                _nameHeard = _nameAt;
                View.Hear(sound, middle, 1);
            }
        }
    }
}
