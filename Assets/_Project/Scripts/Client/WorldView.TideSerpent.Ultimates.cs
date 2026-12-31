using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The tide serpent's two finishers (Docs/Bosses.md 심해의 포효, 해일; what every finisher's place does alike is
    // WorldView.Ultimate.cs, the rules World.TideSerpent.Ultimates.cs). ----
    sealed partial class WorldView
    {
        partial void TideSerpentUltimates(UltimateBook book)
        {
            book.Add(new SerpentDeep(this));
            book.Add(new SerpentStorm(this));
        }

        // The standing water is of the hall's own floor (WorldView.PlagueMarshal.Rot.cs): in these places it lies on theirs.
        const int SerpentTideOrder = 28, SerpentTideOver = 30, SerpentBankOrder = 31, SerpentFloorLight = 46;

        void LiftSerpentTide(bool over)
        {
            foreach (var pair in _rot)
                if (pair.Value.Kind == BossFloor.Tide) pair.Value.Renderer.sortingOrder = over ? SerpentTideOver : SerpentTideOrder;
        }

        // What the fight before left on the floor goes as they begin.
        void ClearSerpentFloor()
        {
            foreach (var scar in _scars) Free(scar.Layer);
            _scars.Clear();
        }

        // The great bend of its body lies there until the roar has gone by (boss_beats.csv): the first of it the longest.
        const float SerpentBendStays = 1.75f, SerpentBendStep = 0.14f;
        int _serpentBend, _serpentBends;
        Vector3 _serpentCame;

        // Its lengths run into each other: each is bent by the one before it and the one that is still to come.
        void SerpentBendLies(HazardState hazard, int phase)
        {
            int bend = hazard.Cause * 256 + hazard.Beat;
            Vector3 from = At3(hazard.Position), on = At3(hazard.Direction) * hazard.Size, to = from + on, next = on;
            if (bend != _serpentBend) (_serpentBend, _serpentBends, _serpentCame) = (bend, 0, on);
            foreach (var view in _client.Hazards())
                if (view.State.Cause == hazard.Cause && view.State.Beat == hazard.Beat && view.State.Id != hazard.Id && (At3(view.State.Position) - to).magnitude < 0.3f) next = At3(view.State.Direction) * view.State.Size;
            Vector3 leaves = (_serpentCame + on) * 0.5f, comes = (on + next) * 0.5f;
            Vector3 Bends(float u)
            {
                float v = u * u, w = v * u;
                return from * (2 * w - 3 * v + 1) + leaves * (w - 2 * v + u) + to * (3 * v - 2 * w) + comes * (w - v);
            }
            SerpentBody(from, to, phase, SerpentUp, Mathf.Max(0.5f, SerpentBendStays - SerpentBendStep * _serpentBends++), 0, null, Bends);
            _serpentCame = on;
        }

        // Water that goes up all over a mark of theirs: here and there on it, so that who stands by it is still seen.
        const float SerpentBoilEvery = 3.9f;

        void SerpentBoils(HazardState hazard, Vector3 home, bool high)
        {
            var form = FieldFormOf(hazard);
            Vector3 at = At3(hazard.Position), on = At3(hazard.Direction);
            for (int i = -3; i <= 3; i++)
                for (int j = -2; j <= 2; j++)
                {
                    int salt = hazard.Cause * 7 + hazard.Beat;
                    var spot = home + new Vector3((i + 0.5f * (j & 1) + 0.6f * (PixelNoise.Value(i, j, salt) - 0.5f)) * SerpentBoilEvery, (j + 0.5f * (PixelNoise.Value(i, j, salt + 1) - 0.5f)) * SerpentBoilEvery, 0);
                    var off = spot - at;
                    float along = off.x * on.x + off.y * on.y, aside = Mathf.Abs(off.x * on.y - off.y * on.x), far = off.magnitude;
                    bool within = form == HazardForm.Band ? along > 0.4f && along < hazard.Size - 0.4f && aside < hazard.Width / 2 - 0.4f : form == HazardForm.Donut ? far > hazard.Width + 0.4f && far < hazard.Size : far < hazard.Size - 0.4f;
                    if (within) AddBossFx(high ? BossFx.SerpentBreach : BossFx.SerpentBubble, spot, new BossContext { Weak = high, Ramp = FxRamp.Cold, Form = HazardForm.Circle, Size = (high ? 0.85f : 1.05f) * Ppu, Width = 0, Seed = hazard.Id * 31 + i * 7 + j });
                }
        }

        // The front of a wave that has come as far as it will: over the sand in one long curl, up to the edge of what is
        // left dry, and it is the sea's from then on.
        const float SerpentFrontRuns = 0.26f, SerpentFrontSeconds = 0.62f, SerpentFrontFrom = 5.5f;

        void SerpentFront(HazardState hazard)
        {
            Vector3 on = At3(hazard.Direction), goes = new Vector3(on.y, -on.x, 0), edge = At3(hazard.Position) + on * (hazard.Size / 2) + goes * (hazard.Width / 2);
            float each = SerpentStormArt.CurlWidth / (float)Ppu;
            for (int i = -4; i <= 4; i++)
            {
                int piece = i;
                float late = 0.7f * PixelNoise.Value(i, hazard.Id, 6321);
                var spot = edge + on * (i * each * 0.96f);
                var fx = Plague(Time.time, SerpentFrontSeconds, 0.3f, age => SerpentStorm.CurlOf((Mathf.FloorToInt(age * 12) + piece + 6) % 3), age =>
                {
                    float run = Mathf.Clamp01(age / SerpentFrontRuns);
                    return spot - goes * (SerpentFrontFrom * (1 - run) * (1 - run) + 0.6f + late);
                });
                if (fx == null) continue;
                fx.Order = SerpentFloorLight;
                fx.Renderer.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(goes.y, goes.x) * Mathf.Rad2Deg - 90);
            }
        }

        // When it last roared, and the thin rings of it still to go out.
        const float SerpentVoiceSpeed = 21;
        float _serpentRoared = -9;
        readonly List<(float At, float Radius)> _serpentRings = new List<(float, float)>();

        void SerpentRings()
        {
            for (int i = _serpentRings.Count - 1; i >= 0; i--)
            {
                if (Time.time < _serpentRings[i].At) continue;
                Shockwave(_serpentAt, _serpentRings[i].Radius, new Color(0.6f, 0.94f, 0.9f, 0.75f));
                _serpentRings.RemoveAt(i);
            }
        }

        // How hard its voice shakes a spot now (0 to 1): as the rings go by, and dying away behind them.
        float SerpentShaken(Vector3 at)
        {
            float past = Time.time - _serpentRoared - Vector2.Distance(at, _serpentAt) / SerpentVoiceSpeed;
            return past < 0 || past > 0.7f ? 0 : 1 - past / 0.7f;
        }

        // Where a beat of theirs lands; what of it a plain blow has too is as it is there.
        bool SerpentFinisherLanded(HazardState hazard, string name, Vector3 at, Vector3 middle, BossContext c, int phase, bool once, Vector3 home)
        {
            void Jolt(float stop, float shake)
            {
                if (!once) return;
                if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, stop);
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, shake);
            }
            void Say(Sound sound, Vector3 from, float volume = 1)
            {
                if (once) Hear(sound, from, volume);
            }
            switch (name)
            {
                case "body":
                    SerpentBendLies(hazard, phase);
                    Jolt(0, 0.12f);
                    Say(Sound.SerpentSlide, middle);
                    return true;
                case "roar":
                    SerpentBoils(hazard, home, true);
                    // Not one great ring: thin ones after one another, and all that hangs in the water moves as each goes by.
                    if (once)
                    {
                        _serpentRoared = Time.time;
                        for (int i = 0; i < 4; i++) _serpentRings.Add((Time.time + 0.11f * i, 17 - 2.4f * i));
                    }
                    Jolt(0.08f, 0.42f);
                    Say(Sound.SerpentAbyss, _serpentAt);
                    return true;
                case "bubble":
                    AddBossFx(BossFx.SerpentBubble, at, c);
                    Jolt(0, 0.1f);
                    Say(Sound.SerpentBubble, at, 0.9f);
                    return true;
                case "wet":
                case "dry":
                case "brim":
                case "gape":
                case "sea" when SceneOf(hazard) is SerpentDeep:
                    // Now what is under water goes up, now what is not; and the water comes round.
                    SerpentBoils(hazard, home, name == "brim" || name == "gape");
                    if (name == "sea") SerpentTides++;
                    Jolt(0.03f, 0.24f);
                    Say(name == "brim" || name == "gape" ? Sound.SerpentHeave : Sound.SerpentTide, home);
                    return true;
                case "sea":
                    // All of those that came before are struck again with it, but only the new one is seen to come.
                    if (!once) return true;
                    SerpentFront(hazard);
                    SerpentTides++;
                    Jolt(0.05f, 0.34f);
                    Say(Sound.SerpentTide, home);
                    return true;
                case "well":
                    // Round the last of the sand, so that it is seen standing in the middle of it.
                    for (int i = 0; i < 9; i++)
                    {
                        float way = (i * 40 + 20) * Mathf.Deg2Rad;
                        AddBossFx(BossFx.SerpentBreach, at + new Vector3(Mathf.Cos(way), Mathf.Sin(way), 0) * (hazard.Size * 0.74f), new BossContext { Ramp = FxRamp.Cold, Form = HazardForm.Circle, Size = 1.1f * Ppu, Seed = hazard.Id + i });
                    }
                    Jolt(0.05f, 0.34f);
                    Say(Sound.SerpentHeave, at);
                    return true;
                case "spout":
                case "spire":
                    AddBossFx(BossFx.SerpentBreach, at + new Vector3(0, 0.4f, 0), c);
                    Jolt(0, 0.12f);
                    Say(Sound.Splash, at, name == "spire" ? 0.7f : 1);
                    return true;
                case "spit":
                case "breath":
                    c.Inner = 1;
                    AddBossFx(BossFx.SerpentSwell, at, c);
                    SerpentCrest(hazard, c);
                    Jolt(0.03f, 0.2f);
                    Say(Sound.Splash, at);
                    return true;
                case "drain":
                    // What is seen of it is the place's end.
                    Jolt(0.08f, 0.46f);
                    return true;
            }
            return false;
        }

        // The roar: the bed of the deep, and the ribs of something greater than it that lies there. Light still finds it
        // from far above; at the end that goes away upward and the dark comes up over the bed.
        sealed class SerpentDeep : UltimateScene
        {
            const float AwaySeconds = 0.62f, ShaftTurn = -17;
            const int Shafts = 5, Weeds = 16, Air = 16, Last_ = 26;

            readonly List<SpriteRenderer> _shafts = new List<SpriteRenderer>(), _weeds = new List<SpriteRenderer>(), _air = new List<SpriteRenderer>(), _veil = new List<SpriteRenderer>(), _last = new List<SpriteRenderer>();
            float _gone = -1;

            public SerpentDeep(WorldView view) : base(view, SerpentId, "abyss_roar") { }

            public override Color Edge => new Color(0.6f, 0.94f, 0.9f);
            public override bool Last(BossBeat beat) => beat.Id == "roar2";
            public override bool Own(BossBeat beat) => true;

            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "serpentdeep", Style = LetterStyle.Heavy, MarginX = 44, MarginY = 24, Picture = SerpentDeepArt.Name, Comes = new[] { 0, 0.07f, 0.14f, 0.21f, 0.28f, 0.35f, 0.42f },
                Band = false, High = 0.4f, Up = 0.54f, Drift = 0.12f, Sounds = Sound.SerpentRises, SoundsAt = 0,
            };

            static Sprite ShaftOf(int variant) => Sprites.Centered($"fx/serpentdeep/shaft{variant}", () => SerpentDeepArt.Shaft(variant));
            static Sprite KelpOf(int variant, int frame) => Sprites.Centered($"fx/serpentdeep/kelp{variant}/{frame}", () => SerpentDeepArt.Kelp(variant, frame));
            static Sprite BubbleOf(int size) => Sprites.Centered($"fx/serpentdeep/bubble{size}", () => SerpentDeepArt.Bubble(size));
            static Sprite VeilNow() => Sprites.Centered("fx/serpentdeep/veil", SerpentDeepArt.Veil);

            protected override void Plan()
            {
                Ground("serpentdeep", (x, y, _) => SerpentDeepArt.Floor(x, y));
                var deep = SerpentDeepArt.Deep;
                Round("serpentdeep", new Color(deep.R / 255f, deep.G / 255f, deep.B / 255f), 0.96f);
                // Its ribs, up both sides of the bed.
                for (int i = 0; i < 5; i++)
                    foreach (int side in new[] { -1, 1 })
                    {
                        int variant = i % 2;
                        Piece("Serpent rib", () => Sprites.Centered($"fx/serpentdeep/rib{variant}", () => SerpentDeepArt.Rib(variant)), new Vector3(side * (Half + 1.7f + 0.35f * (i % 2)), -8.2f + i * 4.1f, 0), RoundOrder + 2, 1,
                            flip: side > 0);
                    }
                for (int v = 0; v < SerpentDeepArt.Kelps; v++)
                    for (int f = 0; f < SerpentDeepArt.KelpFrames; f++)
                    {
                        (int variant, int frame) = (v, f);
                        Ready(() => KelpOf(variant, frame));
                    }
                for (int v = 0; v < 3; v++)
                {
                    int variant = v;
                    Ready(() => ShaftOf(variant));
                }
                Ready(VeilNow);
            }

            bool _lifted;

            // The other of the two may be the one that is there.
            void Lift(bool over)
            {
                if (!over && !_lifted) return;
                _lifted = over;
                View.LiftSerpentTide(over);
            }

            protected override void Begins()
            {
                View.ClearSerpentFloor();
                _gone = -1;
            }

            protected override void Ends(bool whole)
            {
                _gone = Time.time;
                View.Hear(Sound.SerpentDrain, Middle, whole ? 0.8f : 0.4f);
            }

            protected override void Moves(float strength)
            {
                float now = Time.time, away = _gone >= 0 ? Mathf.Clamp01((now - _gone) / AwaySeconds) : 0;
                Lift(strength > 0);
                bool calm = Settings.ReduceMotion;
                View.SerpentRings();
                for (int i = 0; i < Shafts; i++)
                {
                    var shaft = View.Part(_shafts, i, DarkOrder + 14);
                    shaft.enabled = away < 1 && (strength > 0 || _gone >= 0);
                    if (!shaft.enabled) continue;
                    shaft.sprite = ShaftOf(i % 3);
                    float wide = 0.7f + 0.35f * (i * 2 % 3), sway = calm ? 0 : 0.35f * Mathf.Sin(now * 0.5f + i * 1.9f);
                    float shaken = calm ? 0 : View.SerpentShaken(Middle + new Vector3(-9.5f + i * 5, 0, 0));
                    sway += 0.42f * shaken * Mathf.Sin(now * 38 + i);
                    shaft.transform.localPosition = Middle + new Vector3(-9.5f + i * 5 + sway - 5 * away * away, 5.5f + 17 * away * away, 0);
                    shaft.transform.localRotation = Quaternion.Euler(0, 0, ShaftTurn);
                    shaft.transform.localScale = new Vector3(wide * (1 - 0.75f * away), 1.1f, 1);
                    float glow = 0.24f + (calm ? 0 : 0.06f * Mathf.Sin(now * 1.1f + i * 2.3f)) + 0.2f * shaken;
                    // Brighter as it goes, and gone.
                    shaft.color = new Color(0.7f, 1, 0.94f, _gone >= 0 ? 0.75f * (1 - away * away) : strength * glow);
                }
                for (int i = 0; i < Weeds; i++)
                {
                    var weed = View.Part(_weeds, i, RoundOrder + 1 + i % 2 * 2);
                    weed.enabled = strength > 0;
                    if (!weed.enabled) continue;
                    // Half of it up the sides, the rest along the foot and the head of the bed.
                    float x, y;
                    if (i < 8) (x, y) = ((i % 2 == 0 ? -1 : 1) * (Half + 3 + 1.1f * (i / 2 % 2)), -7 + 4.6f * (i / 2));
                    else if (i < 12) (x, y) = (-9 + 6 * (i - 8), Half + 5.6f);
                    else (x, y) = (-7.5f + 5 * (i - 12), -Half - 4.4f);
                    weed.sprite = KelpOf(i * 3 % SerpentDeepArt.Kelps, calm ? 0 : Mathf.FloorToInt(now * 2.4f + i * 0.7f) % SerpentDeepArt.KelpFrames);
                    weed.flipX = i % 3 == 0;
                    weed.transform.localPosition = Middle + new Vector3(x, y, 0);
                    weed.color = new Color(1, 1, 1, strength);
                }
                for (int i = 0; i < Air; i++)
                {
                    var bubble = View.Part(_air, i, DarkOrder + 13);
                    bubble.enabled = strength > 0 && !calm;
                    if (!bubble.enabled) continue;
                    float speed = 0.09f + 0.07f * PixelNoise.Value(i, 1, 6301), run = now * speed + PixelNoise.Value(i, 2, 6301), up = run - Mathf.Floor(run);
                    int turn = Mathf.FloorToInt(run);
                    bubble.sprite = BubbleOf(i % SerpentDeepArt.Bubbles);
                    bubble.transform.localPosition = Middle + new Vector3((PixelNoise.Value(i, turn, 6303) - 0.5f) * 26 + 0.25f * Mathf.Sin(now * 2 + i), -13 + 26 * up, 0);
                    // Carried a little way on by the voice as it goes through them.
                    var spot = bubble.transform.localPosition;
                    float pushed = View.SerpentShaken(spot);
                    if (pushed > 0) bubble.transform.localPosition = spot + (spot - View._serpentAt).normalized * (1.5f * pushed * (2 - pushed));
                    bubble.color = new Color(1, 1, 1, strength * 0.55f * Mathf.Min(1, 8 * up * (1 - up)));
                }
                // As the place goes, the last ring of the voice comes apart at the edge of it in small bubbles that go up.
                for (int i = 0; i < Last_; i++)
                {
                    var bubble = View.Part(_last, i, SerpentFloorLight + 1);
                    float late = 0.4f * PixelNoise.Value(i, 4, 6321), up = Mathf.Clamp01((away - late) / 0.6f);
                    bubble.enabled = _gone >= 0 && !calm && up > 0 && up < 1;
                    if (!bubble.enabled) continue;
                    float way = (i + 0.7f * PixelNoise.Value(i, 5, 6321)) * 2 * Mathf.PI / Last_, far = Half - 0.4f + 0.7f * PixelNoise.Value(i, 6, 6321);
                    bubble.sprite = BubbleOf(i % SerpentDeepArt.Bubbles);
                    bubble.transform.localPosition = Middle + new Vector3(Mathf.Cos(way) * far + 0.2f * Mathf.Sin(now * 9 + i), Mathf.Sin(way) * far + 2.6f * up, 0);
                    bubble.color = new Color(1, 1, 1, 0.95f * Mathf.Min(1, 5 * up * (1 - up)));
                }
                var veil = View.Part(_veil, 0, SerpentFloorLight);
                veil.enabled = _gone >= 0 && strength > 0;
                if (!veil.enabled) return;
                veil.sprite = VeilNow();
                float size = UltimateArt.Whole / (float)SerpentDeepArt.VeilSize;
                veil.transform.localScale = new Vector3(size, size, 1);
                veil.transform.localPosition = Middle + new Vector3(0, -UltimateArt.Whole / (float)Sprites.PixelsPerUnit * (1 - Mathf.SmoothStep(0, 1, away)), 0);
                veil.color = new Color(1, 1, 1, strength * 0.8f);
            }
        }

        // The tsunami: a bank of sand in a storm. The sea stands over the far side of it like a wall, higher with every
        // wave, for none of them goes back. At the end the last dry sand shows, all of the water runs out from it at once
        // and the wall falls.
        sealed class SerpentStorm : UltimateScene
        {
            const float OutSeconds = 0.62f;
            const int Walls = 6, Laps = 18, Drops = 16, Crests = 18, Foot = 9, Backs = 14;

            readonly List<SpriteRenderer> _walls = new List<SpriteRenderer>(), _laps = new List<SpriteRenderer>(), _rain = new List<SpriteRenderer>(), _drops = new List<SpriteRenderer>(), _runs = new List<SpriteRenderer>(), _foot = new List<SpriteRenderer>(), _backs = new List<SpriteRenderer>(), _bank = new List<SpriteRenderer>();
            float _gone = -1, _high, _left = -1;
            int _waves, _wave;
            bool _whole;
            Vector3 _last;

            public SerpentStorm(WorldView view) : base(view, SerpentId, "tsunami") { }

            public override Color Edge => new Color(0.86f, 0.94f, 0.92f);
            public override bool Last(BossBeat beat) => beat.Id == "drain";
            public override bool Own(BossBeat beat) => true;

            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "serpentstorm", Style = LetterStyle.Brush, MarginX = 46, MarginY = 22, Picture = SerpentStormArt.Name, Comes = new[] { 0, 0.06f, 0.12f, 0.18f, 0.24f, 0.31f, 0.38f },
                Band = false, High = 0.42f, Up = 0.54f, Drift = 0.12f, Sounds = Sound.SerpentSwash, SoundsAt = 0,
            };

            static Sprite WallOf(int variant, int frame, int level) => Sprites.Centered($"fx/serpentstorm/wall{variant}/{frame}/{level}", () => SerpentStormArt.Wall(variant, frame, level));
            public static Sprite CurlOf(int frame) => Sprites.Centered($"fx/serpentstorm/curl{frame}", () => SerpentStormArt.Curl(frame));
            static Sprite DropOf(int frame) => Sprites.Centered($"fx/serpentstorm/drop{frame}", () => SerpentStormArt.Drop(frame));
            static Sprite RainNow() => Sprites.Centered("fx/serpentstorm/rain", SerpentStormArt.Rain);
            static Sprite BankNow() => Sprites.Centered("fx/serpentstorm/bank", SerpentStormArt.Bank);

            protected override void Plan()
            {
                Ground("serpentstorm", (x, y, _) => SerpentStormArt.Floor(x, y));
                var deep = SerpentStormArt.Deep;
                Round("serpentstorm", new Color(deep.R / 255f, deep.G / 255f, deep.B / 255f), 0.96f);
                // Open sea all round it: over what is still water inside the room, under whoever is there, and outside
                // it on every side.
                float wide = SerpentStormArt.OpenSize / (float)Sprites.PixelsPerUnit;
                for (int i = -2; i < 2; i++)
                    for (int j = -2; j < 2; j++)
                    {
                        (int across, int down) = (i, j);
                        bool within = i is -1 or 0 && j is -1 or 0;
                        Piece("Serpent sea", () => Sprites.Centered($"fx/serpentstorm/open{across}/{down}", () => SerpentStormArt.Open(across, down)), new Vector3((i + 0.5f) * wide, -(j + 0.5f) * wide, 0), within ? SerpentBankOrder : RoundOrder + 1, 1);
                    }
                for (int v = 0; v < SerpentStormArt.Walls; v++)
                    for (int f = 0; f < SerpentStormArt.WallFrames; f++)
                        for (int l = 0; l < SerpentStormArt.WallLevels; l++)
                        {
                            (int variant, int frame, int level) = (v, f, l);
                            Ready(() => WallOf(variant, frame, level));
                        }
                for (int f = 0; f < 3; f++)
                {
                    int frame = f;
                    Ready(() => CurlOf(frame));
                }
                Ready(RainNow);
                Ready(BankNow);
            }

            bool _lifted;

            // The other of the two may be the one that is there.
            void Lift(bool over)
            {
                if (!over && !_lifted) return;
                _lifted = over;
                View.LiftSerpentTide(over);
            }

            protected override void Begins()
            {
                View.ClearSerpentFloor();
                (_gone, _high, _left, _waves, _wave) = (-1, 0, -1, 0, 0);
            }

            protected override void Ends(bool whole)
            {
                (_gone, _whole) = (Time.time, whole);
                View.Hear(whole ? Sound.SerpentEbb : Sound.SerpentDrain, Middle, whole ? 1 : 0.4f);
            }

            // How many waves have come in, and where the last of the dry sand is.
            void Watch(float now)
            {
                foreach (var view in View._client.Hazards())
                {
                    if (View.SceneOf(view.State) != this || !(View.BeatOf(view.State) is BossBeat beat)) continue;
                    string name = SerpentArt.BeatName(beat.Id);
                    if (name == "sea" && view.State.Id > _wave && view.Progress > 0.8f) (_wave, _waves) = (view.State.Id, _waves + 1);
                    if (name != "well") continue;
                    _last = At3(view.State.Position);
                    // Only once that has gone up.
                    if (_left < 0) _left = now + (1 - view.Progress) * view.State.Duration / World.TicksPerSecond;
                }
            }

            protected override void Moves(float strength)
            {
                float now = Time.time, away = _gone >= 0 ? Mathf.Clamp01((now - _gone) / OutSeconds) : 0;
                Lift(strength > 0);
                if (_gone < 0) Watch(now);
                bool calm = Settings.ReduceMotion;
                // There from the first of it: a level line of water at the end of the picture, and it grows from that.
                _high = Mathf.MoveTowards(_high, Mathf.Clamp(0.22f + 0.78f * _waves / 5f, 0.22f, 1), Time.deltaTime * 0.6f);
                int beat = calm ? 0 : Mathf.FloorToInt(now * 5);
                float wide = SerpentStormArt.WallWidth / (float)Sprites.PixelsPerUnit;
                for (int i = 0; i < Walls; i++)
                {
                    var wall = View.Part(_walls, i, RoundOrder + 4);
                    wall.enabled = strength > 0;
                    if (!wall.enabled) continue;
                    // The ends of it stand highest, and the rest follows; at the end it falls.
                    float stand = (_high + 0.12f * Mathf.Abs(i - 2.5f) - 0.12f) * (SerpentStormArt.WallLevels - 1) * (1 - away);
                    int level = Mathf.Clamp(Mathf.RoundToInt(stand), 0, SerpentStormArt.WallLevels - 1);
                    wall.sprite = WallOf(i % SerpentStormArt.Walls, (beat + i) % SerpentStormArt.WallFrames, level);
                    wall.transform.localPosition = Middle + new Vector3((i - (Walls - 1) / 2f) * wide, Half - 0.9f + SerpentStormArt.WallHeight(level) / 2f / Sprites.PixelsPerUnit - 3 * away * away, 0);
                    wall.color = new Color(1, 1, 1, strength);
                }
                for (int i = 0; i < Laps; i++)
                {
                    var lap = View.Part(_laps, i, RoundOrder + 2 + i % 2);
                    lap.enabled = strength > 0;
                    if (!lap.enabled) continue;
                    // All round the bank, each coming in and drawing back in its own time.
                    float way = i * 360f / Laps, reach = 10.35f - 0.5f * _high + (calm ? 0 : 0.35f * Mathf.Sin(now * 1.7f + i * 2.4f)) + 6 * away;
                    lap.sprite = CurlOf((beat / 2 + i) % 3);
                    lap.transform.localPosition = Middle + new Vector3(Mathf.Cos(way * Mathf.Deg2Rad), Mathf.Sin(way * Mathf.Deg2Rad), 0) * reach;
                    lap.transform.localRotation = Quaternion.Euler(0, 0, way + 90);
                    lap.color = new Color(0.86f, 0.92f, 0.94f, strength * 0.95f);
                }
                // Foam only where the wall stands on the bank, and thin lines of water running back to it off the sand.
                for (int i = 0; i < Foot; i++)
                {
                    var foam = View.Part(_foot, i, RoundOrder + 5);
                    foam.enabled = strength > 0 && away < 0.5f;
                    if (!foam.enabled) continue;
                    foam.sprite = CurlOf((beat + i) % 3);
                    foam.transform.localPosition = Middle + new Vector3((i - (Foot - 1) / 2f) * 2.5f, Half - 0.9f + (calm ? 0 : 0.14f * Mathf.Sin(now * 3 + i * 1.8f)), 0);
                    foam.transform.localRotation = Quaternion.Euler(0, 0, 180);
                    foam.transform.localScale = new Vector3(0.66f, 0.5f + 0.2f * (i % 3), 1);
                    foam.color = new Color(1, 1, 1, strength * 0.9f * (1 - 2 * away));
                }
                for (int i = 0; i < Backs; i++)
                {
                    var run = View.Part(_backs, i, SerpentBankOrder);
                    float going = now * 0.55f + i * 0.383f, up = going - Mathf.Floor(going);
                    run.enabled = strength > 0 && !calm && _waves > 0 && _gone < 0;
                    if (!run.enabled) continue;
                    run.sprite = RainNow();
                    run.transform.localPosition = Middle + new Vector3((PixelNoise.Value(i, Mathf.FloorToInt(going), 6319) - 0.5f) * 20, Half - 1 - (0.5f + 5.5f * _high) * (1 - up), 0);
                    run.transform.localRotation = Quaternion.Euler(0, 0, 16);
                    run.color = new Color(0.8f, 0.96f, 0.96f, strength * 0.6f * Mathf.Min(1, 5 * up * (1 - up)));
                }
                int streaks = calm ? 12 : 44;
                for (int i = 0; i < streaks; i++)
                {
                    var rain = View.Part(_rain, i, DarkOrder + 14);
                    rain.enabled = strength > 0;
                    if (!rain.enabled) continue;
                    float run = now * (1.7f + 0.8f * PixelNoise.Value(i, 1, 6311)) + PixelNoise.Value(i, 2, 6311), down = run - Mathf.Floor(run);
                    int turn = Mathf.FloorToInt(run);
                    rain.sprite = RainNow();
                    rain.transform.localPosition = Middle + new Vector3((PixelNoise.Value(i, turn, 6313) - 0.5f) * 36 + 4 - 8 * down, 14 - 28 * down, 0);
                    rain.color = new Color(1, 1, 1, strength * 0.42f * (1 - away));
                }
                for (int i = 0; i < Drops; i++)
                {
                    var drop = View.Part(_drops, i, SerpentBankOrder);
                    drop.enabled = strength > 0 && !calm;
                    if (!drop.enabled) continue;
                    float run = now * 2.4f + i * 0.37f;
                    int turn = Mathf.FloorToInt(run);
                    drop.sprite = DropOf(Mathf.Min(2, Mathf.FloorToInt((run - turn) * 3)));
                    drop.transform.localPosition = Middle + new Vector3((PixelNoise.Value(i, turn, 6315) - 0.5f) * 21, (PixelNoise.Value(i, turn, 6317) - 0.5f) * 20, 0);
                    drop.color = new Color(1, 1, 1, strength * 0.7f);
                }
                var bank = View.Part(_bank, 0, SerpentBankOrder + 1);
                bank.enabled = strength > 0 && _left >= 0 && now >= _left;
                if (bank.enabled)
                {
                    bank.sprite = BankNow();
                    bank.transform.localPosition = _last;
                    bank.color = new Color(1, 1, 1, strength * Mathf.Clamp01((now - _left) / 0.12f));
                }
                // All of it, out from there.
                for (int i = 0; i < Crests; i++)
                {
                    var front = View.Part(_runs, i, SerpentFloorLight);
                    front.enabled = strength > 0 && _whole && _gone >= 0 && away < 1;
                    if (!front.enabled) continue;
                    // And turning as it goes: what is left of the sea runs off round the place.
                    float way = i * 360f / Crests + 70 * away * away, far = Mathf.Lerp(1.6f, 14.5f, 1 - (1 - away) * (1 - away)), scale = Mathf.Max(0.4f, far * 2 * Mathf.PI / Crests / 4 * 1.25f);
                    front.sprite = CurlOf((beat + i) % 3);
                    front.transform.localPosition = _last + new Vector3(Mathf.Cos(way * Mathf.Deg2Rad), Mathf.Sin(way * Mathf.Deg2Rad), 0) * far;
                    front.transform.localRotation = Quaternion.Euler(0, 0, way - 90 + 58 * away);
                    front.transform.localScale = new Vector3(scale, Mathf.Min(1.7f, 0.8f + scale * 0.7f), 1);
                    front.color = new Color(1, 1, 1, 1 - away * away * away);
                }
            }
        }
    }
}
