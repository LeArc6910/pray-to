using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The void devourer's two finishers (Docs/Bosses.md 별의 숨, 세계 삼키기; what every finisher's place does alike is
    // WorldView.Ultimate.cs, the rules World.VoidDevourer.Ultimates.cs). ----
    sealed partial class WorldView
    {
        partial void VoidDevourerUltimates(UltimateBook book)
        {
            book.Add(new DevourerGalaxy(this));
            book.Add(new DevourerJaws(this));
        }

        // What both have: a floor wider than the frame's, for the isles lie far out, and over it what of the arena still
        // stands, laid again when some of it falls.
        abstract class DevourerPlace : UltimateScene
        {
            // Over the floor and what moves on it, under the marks and the holes.
            protected const int IslesOrder = 31;

            SpriteRenderer _isles;
            Texture2D _page;
            float _checkAt;
            int _open = -1;

            protected DevourerPlace(WorldView view, string attack) : base(view, WhaleId, attack) { }

            protected override float Half => 18.2f;

            protected abstract PixelImage IslesOf(bool[,] open);

            protected void Floor(string key, int chunks, System.Func<int, int, PixelImage> floor)
            {
                for (int y = 0; y < chunks; y++)
                    for (int x = 0; x < chunks; x++)
                    {
                        int cx = x, cy = y;
                        Piece(key + " ground", () => Sprites.Centered($"fx/{key}/{cx}{cy}", () => floor(cx, cy)), new Vector3((cx - chunks / 2) * ChunkTiles, (chunks / 2 - cy) * ChunkTiles, 0), GroundOrder);
                    }
            }

            protected void Around(string key, Rgba deep) => Round(key, new Color(deep.R / 255f, deep.G / 255f, deep.B / 255f), 0.96f);

            protected override void Moves(float strength)
            {
                // Its marks are as wide as the arena: what they, and the fight before, leave on the floor would hide the place
                // and the edges of the isles.
                if (strength > 0)
                {
                    foreach (var scar in View._scars) Free(scar.Layer);
                    View._scars.Clear();
                }
                if (Time.time >= _checkAt) LayIsles();
                if (_isles == null) return;
                _isles.enabled = strength > 0 && _open > 0;
                _isles.color = new Color(1, 1, 1, strength);
            }

            void LayIsles()
            {
                _checkAt = Time.time + 0.25f;
                var map = View._client.Map;
                if (map == null || !View._seaShown) return;
                const int reach = VoidDevourerArt.SeaReach, wide = reach * 2 + 1;
                int left = TileMap.Cell(View._seaMiddle.X) - reach, bottom = TileMap.Cell(View._seaMiddle.Y) - reach, tiles = 0;
                var open = new bool[wide, wide];
                for (int y = 0; y < wide; y++)
                    for (int x = 0; x < wide; x++)
                        if (map.InBounds(left + x, bottom + y) && map[left + x, bottom + y] == TileType.BrokenPlate)
                        {
                            open[x, y] = true;
                            tiles++;
                        }
                if (tiles == _open) return;
                _open = tiles;
                var image = IslesOf(open);
                if (_isles == null)
                {
                    _page = Sprites.Page(image.Width, image.Height);
                    _isles = Renderer(View._root.transform, "Finisher isles", Sprites.OfPage(_page), Color.clear);
                    _isles.sortingOrder = IslesOrder;
                }
                _page.SetPixels32(Sprites.Pixels(image));
                _page.Apply(false, false);
                _isles.transform.localPosition = new Vector3(left + wide / 2f, bottom + wide / 2f, 0);
            }
        }

        // The star_breath: a whole galaxy lies about the middle, and its breath turns it. Its loose stars go round with the
        // breath, whichever way that goes. At the end the wheel is drawn into a black mouth in the middle, and that shuts.
        sealed class DevourerGalaxy : DevourerPlace
        {
            const float DrawnIn = 0.72f;
            const int MouthOrder = 47;

            readonly List<SpriteRenderer> _drift = new List<SpriteRenderer>();
            SpriteRenderer _mouth;
            // The star the breath turns about, and how far it is lit.
            SpriteRenderer _heart;
            float _heartIn;
            float _near, _far, _speed = 9, _gone = -1;

            public DevourerGalaxy(WorldView view) : base(view, "star_breath") { }

            public override Color Edge => new Color(0.55f, 0.84f, 1);
            public override bool Last(BossBeat beat) => beat.Id == "sink";
            public override bool Own(BossBeat beat) => BeatKind(beat) is "breath" or "flare" or "wane" or "eat";

            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "devourergalaxy", Style = LetterStyle.Serif, MarginX = 44, MarginY = 30, Picture = DevourerGalaxyArt.Name, Comes = new[] { 0, 0.07f, 0.14f, 0.21f, 0.27f, 0.33f, 0.4f },
                Band = false, High = 0.46f, Up = 0.54f, Drift = 0.5f, Sounds = Sound.WhaleStars, SoundsAt = 5,
            };

            protected override PixelImage IslesOf(bool[,] open) => DevourerGalaxyArt.Isles(open);

            static Sprite DriftOf(bool near) => Sprites.Get($"fx/devourergalaxy/drift{near}", () => DevourerGalaxyArt.Drift(near), Vector2.zero);
            static Sprite MouthOf(int frame) => Sprites.Centered($"fx/devourergalaxy/mouth{frame}", () => DevourerGalaxyArt.Mouth(frame));

            protected override void Plan()
            {
                Floor("devourergalaxy", DevourerGalaxyArt.Chunks, DevourerGalaxyArt.Floor);
                Around("devourergalaxy", DevourerGalaxyArt.Deep);
                Ready(() => DriftOf(true));
                Ready(() => DriftOf(false));
                for (int i = 0; i < DevourerGalaxyArt.MouthFrames; i++)
                {
                    int frame = i;
                    Ready(() => MouthOf(frame));
                }
                for (int i = 0; i < DevourerGalaxyArt.NovaSteps; i++)
                {
                    int step = i;
                    Ready(() => GalaxyNova(step));
                }
                for (int i = 0; i < DevourerGalaxyArt.FanFrames; i++)
                {
                    int frame = i;
                    Ready(() => GalaxyFan(frame, true));
                    Ready(() => GalaxyFan(frame, false));
                }
            }

            protected override void Begins()
            {
                (_gone, _speed) = (-1, 9);
            }

            protected override void Ends(bool whole)
            {
                _gone = Time.time;
                View.Hear(Sound.WhaleGulp, Middle, 1);
            }

            protected override void Moves(float strength)
            {
                base.Moves(strength);
                float ended = _gone >= 0 ? (Time.time - _gone) / DrawnIn : 0;
                // As its breath goes round the stars go with it.
                float going = _speed > 0 ? 9 : -9;
                bool turning = false;
                if (strength > 0)
                    foreach (var view in View._client.Hazards())
                        if (View.SceneOf(view.State) == this && View.BeatOf(view.State) is BossBeat beat && BeatKind(beat) == "breath" && beat.Spin != 0) (going, turning) = (Mathf.Sign(beat.Spin) * 34, true);
                // What it turns about: one star, the same all through it, over the breath itself.
                if (_heart == null)
                {
                    _heart = Renderer(View._root.transform, "Galaxy heart", Shapes.Square, Color.clear);
                    _heart.sortingOrder = WhaleGuideOrder;
                }
                _heartIn = Mathf.MoveTowards(_heartIn, turning && _gone < 0 ? 1 : 0, Time.deltaTime * 4);
                _heart.enabled = _heartIn > 0;
                if (_heart.enabled)
                {
                    _heart.sprite = WhaleStarOf(13);
                    _heart.transform.localPosition = Middle;
                    _heart.color = new Color(1, 1, 1, _heartIn);
                }
                _speed = Mathf.MoveTowards(_speed, _gone >= 0 ? Mathf.Sign(_speed) * 420 : going, Time.deltaTime * (_gone >= 0 ? 900 : 90));
                float step = Settings.ReduceMotion ? 0 : _speed * Time.deltaTime;
                (_near, _far) = (_near + step, _far + step * 0.55f);
                float left = _gone >= 0 ? Mathf.Clamp01(1 - ended * ended) : 1;
                for (int i = 0; i < 8; i++)
                {
                    bool near = i < 4;
                    var part = View.Part(_drift, i, _gone >= 0 ? MouthOrder - 1 : GroundOrder + 1);
                    part.sortingOrder = _gone >= 0 ? MouthOrder - 1 : GroundOrder + 1;
                    part.enabled = strength > 0 && left > 0.02f;
                    if (!part.enabled) continue;
                    part.sprite = DriftOf(near);
                    part.transform.localPosition = Middle;
                    part.transform.localRotation = Quaternion.Euler(0, 0, (near ? _near : _far) + i % 4 * 90);
                    part.transform.localScale = new Vector3(left, left, 1);
                    part.color = new Color(1, 1, 1, _gone >= 0 ? 1 : strength * (near ? 0.95f : 0.8f));
                }
                if (_mouth == null)
                {
                    _mouth = Renderer(View._root.transform, "Galaxy mouth", Shapes.Square, Color.clear);
                    _mouth.sortingOrder = MouthOrder;
                }
                _mouth.enabled = _gone >= 0 && ended < 1.1f;
                if (!_mouth.enabled) return;
                _mouth.sprite = MouthOf(Mathf.FloorToInt(Time.time * 20) % DevourerGalaxyArt.MouthFrames);
                _mouth.transform.localPosition = Middle;
                // Open at once, and shut on the last of it.
                float wide = 1.25f * (ended < 0.25f ? ended / 0.25f : ended < 0.72f ? 1 : Mathf.Clamp01((1.1f - ended) / 0.38f));
                _mouth.transform.localScale = new Vector3(wide, wide, 1);
                _mouth.color = Color.white;
            }
        }

        static Sprite GalaxyNova(int step) => Sprites.Centered($"fx/devourergalaxy/nova{step}", () => DevourerGalaxyArt.Nova(step));
        static Sprite GalaxyFan(int frame, bool lead) => Sprites.Get($"fx/devourergalaxy/fan{frame}/{lead}", () => DevourerGalaxyArt.Fan(frame, lead), new Vector2(0, 0.5f));

        // The world_swallow: inside its jaws. The teeth stand where the sky met the ground, above and below; they draw back
        // as it opens and come in as it shuts. At the end they part for good, and every star it ate pours out.
        sealed class DevourerJaws : DevourerPlace
        {
            const float Parting = 0.6f, Shuts = 0.14f;
            const int Row = 18;

            readonly List<SpriteRenderer> _teeth = new List<SpriteRenderer>();
            float _lands = -100, _gone = -1;

            public DevourerJaws(WorldView view) : base(view, "world_swallow") { }

            public override Color Edge => new Color(0.86f, 0.74f, 1);
            public override bool Last(BossBeat beat) => beat.Id == "eat";

            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "devourerjaws", Style = LetterStyle.Heavy, MarginX = 14, MarginY = 34, Picture = DevourerJawsArt.Name, Comes = new[] { 0, 0.08f, 0.16f, 0.23f, 0.29f, 0.35f, 0.42f },
                Band = false, High = 0.5f, Up = 0.52f, Drift = 0.2f, Sounds = Sound.WhaleSnap, SoundsAt = 4,
            };

            protected override PixelImage IslesOf(bool[,] open) => DevourerJawsArt.Isles(open);

            static Sprite ToothOf(int variant) => Sprites.Get($"fx/devourerjaws/tooth{variant}", () => DevourerJawsArt.Tooth(variant), new Vector2(0.5f, 1));

            protected override void Plan()
            {
                Floor("devourerjaws", DevourerJawsArt.Chunks, DevourerJawsArt.Floor);
                Around("devourerjaws", DevourerJawsArt.Deep);
                for (int i = 0; i < DevourerJawsArt.Teeth; i++)
                {
                    int variant = i;
                    Ready(() => ToothOf(variant));
                }
            }

            protected override void Begins()
            {
                (_gone, _lands) = (-1, -100);
            }

            protected override void Ends(bool whole)
            {
                _gone = Time.time;
                View.Hear(Sound.WhaleSpit, Middle, 1);
                View.Hear(Sound.WhaleStars, Middle, 0.9f);
                const int stars = 44;
                for (int i = 0; i < stars; i++)
                {
                    float turn = i * 137.508f, late = 0.32f * (i * 0.618034f % 1), runs = 0.5f + 0.25f * (i * 0.7549f % 1), far = 12 + 5 * (i * 0.5698f % 1);
                    var way = WayOf(turn);
                    var middle = Middle;
                    int frame = i % 2;
                    var star = View.WhalePut("poured", 0, Time.time, late, late + runs, _ => Sprites.Get($"whale/comet/{frame}", () => VoidDevourerArt.Comet(frame), new Vector2(0, 0.5f)), s =>
                    {
                        float gone = (s - late) / runs;
                        return middle + way * (far * (1 - (1 - gone) * (1 - gone)));
                    }, WhaleOverOrder);
                    // Its tail behind it.
                    star.Turn = _ => turn + 180;
                    star.FadeOut = 0.2f;
                }
            }

            protected override void Moves(float strength)
            {
                base.Moves(strength);
                float now = Time.time, told = 0;
                if (strength > 0)
                    foreach (var view in View._client.Hazards())
                        if (View.SceneOf(view.State) == this && View.BeatOf(view.State) is BossBeat beat && BeatKind(beat) == "jaw")
                        {
                            told = view.Progress;
                            _lands = now + (1 - told) * view.State.Duration / World.TicksPerSecond;
                        }
                // How far they stand back from where they are at rest: drawn back while the bite is told, through it as it
                // lands, and slowly out again.
                float open = 0.12f * Mathf.Sin(now * 1.7f), left = _lands - now, since = -left;
                if (left > Shuts) open += 1.2f * Mathf.SmoothStep(0, 1, told * 1.4f);
                else if (left > 0) open = Mathf.Lerp(-1.9f, 1.2f, left / Shuts);
                else if (since < 0.6f) open = Mathf.Lerp(-1.9f, open, Mathf.SmoothStep(0, 1, (since - 0.15f) / 0.45f));
                float gone = _gone >= 0 ? Mathf.Clamp01((now - _gone) / Parting) : 0;
                open += 8 * gone * gone;
                for (int i = 0; i < Row * 2; i++)
                {
                    var tooth = View.Part(_teeth, i, GroundOrder + 1);
                    tooth.enabled = strength > 0;
                    if (!tooth.enabled) continue;
                    bool upper = i < Row;
                    int k = i % Row;
                    float across = (k - (Row - 1) / 2f) * 2.1f + (upper ? 0 : 1.05f), aside = Mathf.Abs(across);
                    // Not the same one beside itself, and the short ones in the corners.
                    int variant = aside > 13.5f ? DevourerJawsArt.Corner + k % 2 : (k * 5 + (upper ? 0 : 2)) % DevourerJawsArt.Corner;
                    tooth.sprite = ToothOf(variant);
                    tooth.flipX = (k * 7 + i) % 3 == 0;
                    tooth.transform.localPosition = Middle + new Vector3(across, (upper ? 1 : -1) * (DevourerJawsArt.Gumline(across) + 0.7f + open), 0);
                    // Those below stand on their heads.
                    tooth.transform.localRotation = Quaternion.Euler(0, 0, upper ? 0 : 180);
                    tooth.color = new Color(1, 1, 1, strength);
                }
            }
        }

        // ---- What the beats of star_breath show that no other attack of its does. ----

        // True: its picture is made here (WhaleWarned).
        bool GalaxyWarned(HazardState hazard, BossBeat beat, Vector3 at, float degrees, float lands, float tell)
        {
            if (BlowOf(hazard).Attack != "star_breath") return false;
            switch (BeatKind(beat))
            {
                case "breath":
                    // Out of the middle, the whole width of it at once.
                    int fans = Mathf.CeilToInt(hazard.Width / DevourerGalaxyArt.FanDegrees);
                    float each = hazard.Width / fans;
                    BreathBlows(hazard, beat, at, degrees, lands, tell);
                    BreathTurns(hazard, beat, at, degrees, lands, tell);
                    for (int i = 0; i < fans; i++)
                    {
                        // Long and white only at the front of the way it turns.
                        bool lead = beat.Spin >= 0 ? i >= fans - 2 : i < 2;
                        float turn = degrees + (i - (fans - 1) / 2f) * each;
                        var fan = WhalePut("fan", hazard.Id, lands, -0.03f, 0.3f, s => GalaxyFan(s < 0.07f ? 0 : s < 0.16f ? 1 : 2, lead), _ => at, WhaleOverOrder);
                        fan.Turn = _ => turn;
                        fan.Scale = s => 0.8f + 1.1f * Mathf.Clamp01(s / 0.3f);
                        fan.FadeOut = 0.14f;
                    }
                    return true;
                case "wane":
                    // The stars there go out, one after another.
                    for (int i = 0; i < 6; i++)
                    {
                        var spot = at + WayOf(i * 137.5f + hazard.Id * 40) * (hazard.Size * (0.25f + 0.55f * (i * 0.618034f % 1)));
                        float ends = -tell * 0.55f * (1 - i / 5f), full = i % 2 == 0 ? 8 : 5;
                        int tick = i;
                        var star = WhalePut("waning", hazard.Id, lands, -tell, ends, s => WhaleStarOf(s > ends - 0.12f ? 3 : (Mathf.FloorToInt(Time.time * 10) + tick & 1) == 0 ? full : full - 3), _ => spot, WhaleOverOrder);
                        star.FadeIn = 0.1f;
                        star.FadeOut = 0.05f;
                    }
                    return true;
                case "eat":
                    IsleSinks(hazard, at, lands, tell);
                    return true;
                case "flare":
                    var nova = WhalePut("nova", hazard.Id, lands, -tell, 0.34f, s => GalaxyNova(s < -tell * 0.6f ? 0 : s < -tell * 0.25f ? 1 : s < 0 ? 2 : s < 0.12f ? 3 : 4), _ => at, WhaleOverOrder);
                    nova.Scale = s => s < 0 ? 1 + 0.08f * Mathf.Sin(Time.time * 40) : hazard.Size / 5.2f * (s < 0.12f ? 1 : 1 + (s - 0.12f) * 1.6f);
                    nova.FadeIn = 0.15f;
                    return true;
                case "sink":
                    // All of it runs in to the middle, going round.
                    for (int i = 0; i < 30; i++)
                    {
                        float from = -tell + i % 10 * tell * 0.055f, last = Mathf.Min(0.5f, -from), far = 8 + 6 * (i * 0.618034f % 1), start = i * 137.508f;
                        int frame = i % 2;
                        Vector3 Spot(float s)
                        {
                            float into = Mathf.Clamp01((s - from) / last);
                            return at + WayOf(start + 95 * into) * Mathf.Lerp(far, hazard.Width, into * into);
                        }
                        var star = WhalePut("drawn", hazard.Id, lands, from, from + last, _ => Sprites.Get($"whale/comet/{frame}", () => VoidDevourerArt.Comet(frame), new Vector2(0, 0.5f)), Spot, WhaleOverOrder);
                        star.Turn = s =>
                        {
                            var going = Spot(s + 0.02f) - Spot(s - 0.02f);
                            return Mathf.Atan2(-going.y, -going.x) * Mathf.Rad2Deg;
                        };
                        star.FadeIn = 0.08f;
                        star.FadeOut = 0.05f;
                    }
                    return true;
            }
            return false;
        }

        // A finisher's mark burnt fainter than the frame's own: half the arena at once in pale blue hid the next warning.
        void FaintBlast(HazardState hazard, FxRamp ramp, float strength, bool light = false)
        {
            BlastLanded(hazard, ramp, sparks: false, chunks: false, light: light, wave: false);
            var blast = _blasts[_blasts.Count - 1];
            (blast.Strength, blast.Frame) = (strength, -1);
            UpdateBlast(blast, 0);
        }

        // True: how it lands is told here (VoidDevourerLanded).
        bool GalaxyLanded(HazardState hazard, BossBeat beat, Vector3 at, bool once)
        {
            void Shake(float most, float stop = 0)
            {
                if (!Settings.ScreenShake) return;
                _shake = Mathf.Max(_shake, most);
                if (stop > 0 && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, stop);
            }
            switch (BeatKind(beat))
            {
                case "breath":
                    FaintBlast(hazard, FxRamp.Cold, 0.22f);
                    Shake(0.3f, 0.05f);
                    Hear(Sound.WhaleBreath, at, 0.9f);
                    return true;
                case "wane":
                    FaintBlast(hazard, FxRamp.Night, 0.3f);
                    Chips(at, Vector3.up, FxRamp.Cold, 4, 20, 200);
                    if (once) Hear(Sound.WhaleScatter, at, 0.5f);
                    return true;
                case "eat":
                    FaintBlast(hazard, FxRamp.Night, 0.3f);
                    AddFlash(at, 2, WhaleDeep, FlashKind.Vortex);
                    Shake(0.16f, 0.03f);
                    Hear(Sound.WhaleGape, at, 0.8f);
                    return true;
                case "sink":
                    FaintBlast(hazard, FxRamp.Night, 0.2f);
                    AddFlash(at, 2.4f, WhaleDeep, FlashKind.Vortex);
                    Shake(0.45f, 0.1f);
                    Hear(Sound.WhaleGape, at, 0.9f);
                    return true;
                case "flare":
                    FaintBlast(hazard, FxRamp.Cold, 0.35f, light: true);
                    Shockwave(at, hazard.Size + 2, WhaleStar, bold: true);
                    ScreenFlash(Faded(WhaleStar, 0.3f), 0.18f);
                    Shake(0.42f, 0.09f);
                    Hear(Sound.WhaleSpit, at, 1);
                    return true;
            }
            return false;
        }
    }
}
