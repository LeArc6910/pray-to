using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // The plague marshal's two finishers and where they take one (Docs/BossUltimate.md; World.PlagueMarshal.Ultimates.cs
    // has their rules): the sick-camp of his army, rotting further with every stain, and the sewers the rats came up out
    // of. The frame of it is WorldView.Ultimate.cs, the pictures Art/PlagueCampArt.cs and Art/PlagueSewerArt.cs.
    sealed partial class WorldView
    {
        partial void PlagueMarshalUltimates(UltimateBook book)
        {
            book.Add(new PlagueCampScene(this));
            book.Add(new PlagueSewerScene(this));
        }

        PlagueCampScene CampScene => SceneOf(MarshalId, "plague_banner") as PlagueCampScene;
        PlagueSewerScene SewerScene => SceneOf(MarshalId, "rat_flood") as PlagueSewerScene;

        static Color PlagueColor(Rgba c, float alpha = 1) => new Color(c.R / 255f, c.G / 255f, c.B / 255f, alpha);

        // What earlier blows burnt into the floor is not on that of another place.
        void ClearPlagueScars()
        {
            foreach (var scar in _scars) Free(scar.Layer);
            _scars.Clear();
        }

        // Where the pieces of a wall round the arena stand: side 0 over it, 1 left, 2 under, 3 right, each turned so that
        // its foot is to the floor.
        static IEnumerable<(Vector3 At, float Turn, Vector3 In, int Number)> RoundWall(float half, float wide, float high, int across, int down)
        {
            int number = 0;
            for (int side = 0; side < 4; side++)
            {
                int count = side % 2 == 0 ? across : down;
                float a = side * 90 * Mathf.Deg2Rad, far = half + 0.35f + high / 2;
                var outward = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0);
                for (int k = 0; k < count; k++)
                {
                    float along = (k - (count - 1) / 2f) * wide;
                    yield return (outward * far + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * along, side * 90, -outward, number++);
                }
            }
        }

        // ---- The banner of plague: a camp of rotten tents and rusted lamps. ----

        // How far open a finisher's last burst already is as it lands: the picture stands still for a moment then.
        const float Opened = 0.12f;

        sealed class PlagueCampScene : UltimateScene
        {
            // A stain that has come up; what the mould on the tents grows by.
            const int StainsAStage = 4;
            const float ClothFalls = 0.75f;

            readonly List<SpriteRenderer> _parts = new List<SpriteRenderer>(), _lights = new List<SpriteRenderer>();
            readonly List<(Vector3 At, float Turn, Vector3 In, int Number)> _cloths;
            readonly List<(Vector3 At, float Since)> _clean = new List<(Vector3, float)>();
            // The feet of the poles, about the middle: none under the arena, where they would stand in front of it.
            static readonly Vector2[] Poles = { new Vector2(-8, 10.1f), new Vector2(-2.7f, 10.1f), new Vector2(2.7f, 10.1f), new Vector2(8, 10.1f),
                new Vector2(-10.9f, 4.5f), new Vector2(-10.9f, -3), new Vector2(10.9f, 4.5f), new Vector2(10.9f, -3) };
            int _stains;
            float _grownAt, _burst, _gone;

            public PlagueCampScene(WorldView view) : base(view, MarshalId, "plague_banner")
            {
                _cloths = new List<(Vector3, float, Vector3, int)>(RoundWall(9.6f, PlagueCampArt.ClothWide / 16f, PlagueCampArt.ClothHigh / 16f, 9, 5));
            }

            public override Color Edge => new Color(0.74f, 0.86f, 0.3f);
            public override bool Last(BossBeat beat) => beat.Id == "bloom";
            public override bool Own(BossBeat beat) => beat.Id == "bloom";

            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "plaguebanner", Style = LetterStyle.Brush, MarginX = 30, MarginY = 16, Picture = PlagueCampArt.Name,
                Comes = new[] { 0, 0.09f, 0.18f, 0.27f, 0.36f, 0.46f, 0.64f, 0.82f }, Band = false, High = 0.36f, Up = 0.55f, Drift = 0,
                Sounds = Sound.MarshalSpores, SoundsAt = 1,
            };

            static Sprite ClothOf(int variant) => Sprites.Centered($"fx/plaguecamp/cloth/{variant}", () => PlagueCampArt.Cloth(variant));
            static Sprite MouldOf(int variant, int stage) => Sprites.Centered($"fx/plaguecamp/mould/{variant}/{stage}", () => PlagueCampArt.Mould(variant, stage));
            static Sprite RottenOf(int variant, int step) => Sprites.Centered($"fx/plaguecamp/rotten/{variant}/{step}", () => PlagueCampArt.Rotten(variant, step));
            static Sprite LampOf(int frame) => Sprites.Centered($"fx/plaguecamp/lamp/{frame}", () => PlagueCampArt.Lamp(frame));
            static Sprite Glow => Sprites.Centered("fx/plaguecamp/glow", PlagueCampArt.Glow);
            internal static Sprite PuffOf(int variant, int frame) => Sprites.Centered($"fx/plaguecamp/puff/{variant}/{frame}", () => PlagueCampArt.Puff(variant, frame));

            protected override void Plan()
            {
                Ground("plaguecamp", (x, y, _) => PlagueCampArt.Floor(x, y));
                Round("plaguecamp", PlagueColor(PlagueCampArt.Deep), 0.95f);
                foreach (var foot in Poles)
                    Piece("Camp pole", () => Sprites.Centered("fx/plaguecamp/pole", PlagueCampArt.Pole), new Vector3(foot.x, foot.y + PlagueCampArt.PoleHigh / 32f, 0), RoundOrder + 4);
                Ready(() => Glow);
                for (int f = 0; f < PlagueCampArt.LampFrames; f++) { int frame = f; Ready(() => LampOf(frame)); }
                for (int v = 0; v < PlagueCampArt.Cloths; v++)
                {
                    int variant = v;
                    Ready(() => ClothOf(variant));
                    for (int s = 0; s < PlagueCampArt.Stages; s++) { int stage = s; Ready(() => MouldOf(variant, stage)); }
                    for (int f = 0; f < PlagueCampArt.PuffFrames; f++) { int frame = f; Ready(() => PuffOf(variant, frame)); }
                    for (int f = 0; f < PlagueCampArt.Falls; f++) { int step = f; Ready(() => RottenOf(variant, step)); }
                }
            }

            protected override void Begins()
            {
                View.ClearPlagueScars();
                _clean.Clear();
                (_stains, _grownAt, _burst, _gone) = (0, -10, -10, -1);
            }

            protected override void Ends(bool whole)
            {
                if (whole) _gone = Time.time;
            }

            // A stain has burst: the mould on the cloth is that much further on.
            public void Stained()
            {
                if (_stains++ % StainsAStage == 0) _grownAt = Time.time;
            }

            // A banner is down before its time: lamplight falls there, and stays.
            public void Cleaned(Vector3 at)
            {
                if (Runs && _burst < 0) _clean.Add((at, Time.time));
            }

            public bool Clean(Vector3 at, float apart)
            {
                foreach (var (spot, _) in _clean) if (Vector3.Distance(spot, at) < apart) return true;
                return false;
            }

            // The whole camp in flower at once, but for where the ground was cleaned: out from the banners that stand.
            public void Burst(List<Vector3> banners)
            {
                _burst = Time.time;
                const float apart = 2.9f;
                for (int y = -3; y <= 3; y++)
                    for (int x = -3; x <= 3; x++)
                    {
                        var at = Middle + new Vector3((x + (y & 1) * 0.5f - 0.25f) * apart + Random.Range(-0.4f, 0.4f), y * apart + Random.Range(-0.4f, 0.4f), 0);
                        if (Clean(at, World.CleanReach + 1.5f)) continue;
                        float late = 9;
                        foreach (var banner in banners) late = Mathf.Min(late, Vector3.Distance(banner, at) * 0.022f);
                        if (banners.Count == 0) late = 0;
                        int variant = Random.Range(0, PlagueCampArt.Cloths);
                        // Only out of every other gap that has come open in the boards.
                        var gap = View.Plague(Time.time + late - Opened, 1.6f, 0.4f, _ => Sprites.Centered($"fx/boardgap/{variant & 1}", () => PlagueMarshalArt.BoardGap(variant & 1)), _ => at);
                        if (gap == null) return;
                        gap.Order = 31;
                        if ((x + y * 3 & 1) != 0) continue;
                        var fx = View.Plague(Time.time + late - Opened, 0.7f, 0.15f, age => PuffOf(variant, Mathf.Min(PlagueCampArt.PuffFrames - 1, Mathf.FloorToInt(age / 0.1f))), age => at + new Vector3(0, age * 0.7f, 0));
                        if (fx == null) return;
                        fx.Order = DarkOrder + 8;
                    }
            }

            protected override void Moves(float strength)
            {
                bool still = Settings.ReduceMotion;
                float gone = _gone < 0 ? -1 : (Time.time - _gone) / ClothFalls;
                int stage = Mathf.Min(PlagueCampArt.Stages, (_stains + StainsAStage - 1) / StainsAStage) - 1, n = 0;
                foreach (var (at, turn, inward, number) in _cloths)
                {
                    int variant = number * 7 % PlagueCampArt.Cloths;
                    var cloth = View.Part(_parts, n++, RoundOrder + 1);
                    var mould = View.Part(_parts, n++, RoundOrder + 2);
                    cloth.enabled = strength > 0;
                    mould.enabled = strength > 0 && gone < 0 && stage >= 0;
                    if (strength <= 0) continue;
                    // Each a little after the one beside it.
                    float down = gone < 0 ? -1 : gone * 1.3f - 0.3f * PixelNoise.Value(number, 3, 763);
                    cloth.sprite = down < 0 ? ClothOf(variant) : RottenOf(variant, Mathf.Clamp(Mathf.FloorToInt(down * PlagueCampArt.Falls), 0, PlagueCampArt.Falls - 1));
                    float sway = still || down >= 0 ? 0 : 0.06f * Mathf.Sin(Time.time * 1.3f + number * 1.9f);
                    var place = Middle + at + inward * (Mathf.Max(0, down) * Mathf.Max(0, down) * 1.4f + sway);
                    cloth.transform.localPosition = mould.transform.localPosition = place;
                    cloth.transform.localRotation = mould.transform.localRotation = Quaternion.Euler(0, 0, turn);
                    cloth.color = new Color(1, 1, 1, strength);
                    if (!mould.enabled) continue;
                    mould.sprite = MouldOf(variant, stage);
                    mould.color = new Color(1, 1, 1, strength * (stage > 0 ? 1 : Mathf.Clamp01((Time.time - _grownAt) / 0.4f)));
                }

                int l = 0;
                void Light(Vector3 at, float scale, Color color, int order)
                {
                    var light = View.Part(_lights, l++, order);
                    light.enabled = color.a > 0;
                    if (!light.enabled) return;
                    light.sprite = Glow;
                    light.transform.localPosition = at;
                    light.transform.localScale = new Vector3(scale, scale, 1);
                    light.sortingOrder = order;
                    light.color = color;
                }
                void Lamp(Vector3 at, int number, int order, float alpha)
                {
                    var lamp = View.Part(_lights, l++, order);
                    lamp.enabled = alpha > 0;
                    if (!lamp.enabled) return;
                    lamp.sprite = LampOf(((still ? 0 : Mathf.FloorToInt(Time.time * 7)) + number) % PlagueCampArt.LampFrames);
                    lamp.transform.localPosition = at;
                    lamp.transform.localScale = Vector3.one;
                    lamp.sortingOrder = order;
                    lamp.color = new Color(1, 1, 1, alpha);
                }
                foreach (var part in _lights) part.enabled = false;
                if (strength <= 0) return;
                for (int k = 0; k < Poles.Length; k++)
                {
                    float flicker = still ? 1 : 0.86f + 0.14f * PixelNoise.Value(Mathf.FloorToInt(Time.time * 9), k, 764);
                    var at = Middle + new Vector3(Poles[k].x, Poles[k].y + 3.9f, 0);
                    Light(at, 1.1f, new Color(1, 0.58f, 0.2f, 0.4f * flicker * strength), RoundOrder + 3);
                    Lamp(at, k, RoundOrder + 5, strength);
                }
                foreach (var (at, since) in _clean)
                {
                    float up = Mathf.Clamp01((Time.time - since) / 0.35f);
                    // The light of it is as wide as the ground it keeps (Glow is five tiles from its middle, faint at its edge).
                    Light(at, World.CleanReach / 5 * 1.7f * up, new Color(1, 0.74f, 0.36f, 0.8f * strength), 36);
                    Lamp(at + new Vector3(0, 0.75f, 0), 1, View.FootOrder(at.y), strength * up);
                }
            }
        }

        // ---- The flood of rats: a sewer, and all the eyes in it. ----

        sealed class PlagueSewerScene : UltimateScene
        {
            const float WideAtLast = 0.28f;

            readonly List<SpriteRenderer> _eyes = new List<SpriteRenderer>(), _roots = new List<SpriteRenderer>(), _floor = new List<SpriteRenderer>();
            readonly List<Vector3> _where = new List<Vector3>();
            float _gone;

            public PlagueSewerScene(WorldView view) : base(view, MarshalId, "rat_flood")
            {
                // All round the arena, in the dark past it and along the ledges.
                for (int y = -4; y <= 4; y++)
                    for (int x = -4; x <= 4; x++)
                    {
                        if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) < 3) continue;
                        _where.Add(new Vector3(x * 4 + 1.6f * PixelNoise.Value(x + 9, y + 9, 765) - 0.8f, y * 4 + 1.6f * PixelNoise.Value(x + 9, y + 9, 766) - 0.8f, 0));
                    }
            }

            public override Color Edge => new Color(0.95f, 0.42f, 0.16f);
            public override bool Last(BossBeat beat) => beat.Id == "boil3";
            public override bool Own(BossBeat beat) => Boils(beat);
            public static bool Boils(BossBeat beat) => beat?.Id != null && beat.Id.StartsWith("boil");

            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "ratflood", Style = LetterStyle.Heavy, MarginX = 34, MarginY = 16, Picture = PlagueSewerArt.Name,
                Comes = new[] { 0, 0.1f, 0.2f, 0.3f, 0.4f, 0.48f, 0.64f, 0.8f }, Band = false, High = 0.36f, Up = 0.55f, Drift = 0,
                Sounds = Sound.MarshalBite, SoundsAt = 1,
            };

            static Sprite EyesOf(int kind, int frame) => Sprites.Centered($"fx/plaguesewer/eyes/{kind}/{frame}", () => PlagueSewerArt.Eyes(kind, frame));
            static Sprite Roots => Sprites.Centered("fx/plaguesewer/roots", () => PlagueSewerArt.Roots(Mathf.RoundToInt(World.CapKeeps * Ppu)));

            protected override void Plan()
            {
                Ground("plaguesewer", (x, y, _) => PlagueSewerArt.Floor(x, y));
                Round("plaguesewer", PlagueColor(PlagueSewerArt.Deep), 0.97f);
                foreach (var (at, turn, _, number) in RoundWall(Half, PlagueSewerArt.WallWide / 16f, PlagueSewerArt.WallHigh / 16f, 5, 3))
                {
                    int variant = number & 1;
                    Piece("Sewer wall", () => Sprites.Centered($"fx/plaguesewer/wall/{variant}", () => PlagueSewerArt.Wall(variant)), at, RoundOrder + 1, turn: turn);
                }
                for (int k = 0; k < PlagueSewerArt.EyesKinds; k++)
                    for (int f = 0; f <= PlagueSewerArt.EyesFrames; f++)
                    {
                        int kind = k, frame = f;
                        Ready(() => EyesOf(kind, frame));
                    }
                Ready(() => Roots);
            }

            protected override void Begins()
            {
                View.ClearPlagueScars();
                _gone = -1;
            }

            protected override void Ends(bool whole)
            {
                if (whole) _gone = Time.time;
            }

            // They come up through every joint of the floor, but where a sound cap's roots hold it shut.
            public void Boil(List<Vector3> caps)
            {
                const float apart = 3.1f;
                for (int y = -3; y <= 3; y++)
                    for (int x = -3; x <= 3; x++)
                    {
                        var at = Middle + new Vector3((x + (y & 1) * 0.5f - 0.25f) * apart + Random.Range(-0.8f, 0.8f), y * apart + Random.Range(-0.8f, 0.8f) - 0.5f, 0);
                        if (Kept(caps, at, World.CapKeeps + 1.1f)) continue;
                        int number = Random.Range(0, 3), shift = Random.Range(0, PlagueMarshalArt.HeapFrames);
                        var fx = View.Plague(Time.time - Random.Range(0.5f, 1) * Opened, 0.65f, 0.12f, age =>
                        {
                            int frame = (Mathf.FloorToInt(age * 16) + shift) % PlagueMarshalArt.HeapFrames;
                            return Sprites.Get($"fx/ratheap/{number}/{false}/{false}/{frame}", () => PlagueMarshalArt.Heap(number, false, frame, false), new Vector2(0.5f, 5 / 46f));
                        }, age => at + new Vector3(0, 1.1f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(age / 0.5f)), 0));
                        if (fx == null) break;
                        if ((x + y & 1) == 0) View.LooseRats(at, 2, 5, 0.6f, 0.9f);
                    }
            }

            static bool Kept(List<Vector3> caps, Vector3 at, float apart)
            {
                foreach (var cap in caps) if (Vector3.Distance(cap, at) < apart) return true;
                return false;
            }

            protected override void Moves(float strength)
            {
                float gone = _gone < 0 ? -1 : Time.time - _gone;
                bool still = Settings.ReduceMotion;
                // Where the next wall of them will come from, how near its start is, and how near the floor is to boiling.
                var from = Vector3.zero;
                float soon = 0, boil = -1;
                if (strength > 0 && gone < 0)
                    foreach (var view in View._client.Hazards())
                    {
                        if (View.SceneOf(view.State) != this || !(View.BeatOf(view.State) is BossBeat beat)) continue;
                        if (Boils(beat)) boil = Mathf.Max(boil, view.Progress);
                        if (view.State.Shape != HazardShape.Wave || view.Progress > 0) continue;
                        float ready = 1 - Mathf.Clamp01(view.State.TicksLeft / Mathf.Max(1f, view.State.Duration) - 0) * 0.6f;
                        if (ready > soon) (soon, from) = (ready, new Vector3(-view.State.Direction.X, -view.State.Direction.Y, 0));
                    }
                for (int i = 0; i < _where.Count; i++)
                {
                    var eyes = View.Part(_eyes, i, RoundOrder + 3);
                    // All of them wide open, and then all of them out together.
                    eyes.enabled = strength > 0 && gone < WideAtLast;
                    if (!eyes.enabled) continue;
                    var at = _where[i];
                    float toward = soon > 0 ? Mathf.Clamp01((Vector3.Dot(at, from) - 8) / 3) * soon : 0;
                    bool wide = gone >= 0 || toward > 0.4f || boil > 0.75f;
                    eyes.sprite = EyesOf(i % PlagueSewerArt.EyesKinds, wide ? PlagueSewerArt.EyesFrames : Mathf.FloorToInt((still ? 0 : Time.time * 1.7f) + i * 0.37f) % PlagueSewerArt.EyesFrames);
                    // They crowd up to the edge before they come over it.
                    eyes.transform.localPosition = Middle + at - (still ? Vector3.zero : from * (toward * 0.8f)) + new Vector3(still || toward <= 0 ? 0 : 0.04f * Mathf.Sin(Time.time * 40 + i), 0, 0);
                    eyes.color = new Color(1, 1, 1, strength * (wide ? 1 : 0.6f));
                }

                // The roots under each cap that is whole: what they hold, nothing comes up through.
                var caps = View.SoundCaps();
                foreach (var part in _roots) part.enabled = false;
                if (strength > 0 && gone < 0)
                    for (int i = 0; i < caps.Count; i++)
                    {
                        var roots = View.Part(_roots, i, 38);
                        roots.enabled = true;
                        roots.sprite = Roots;
                        roots.sortingOrder = boil >= 0 ? SafeOrder : 38;
                        roots.transform.localPosition = caps[i];
                        roots.color = new Color(1, 1, 1, strength * (boil >= 0 ? 0.8f + (still ? 0 : 0.2f * Mathf.Sin(Time.time * 14)) : 0.75f));
                    }

                // And everywhere else they look up out of the joints before it gives.
                foreach (var part in _floor) part.enabled = false;
                if (boil < 0 || strength <= 0) return;
                for (int y = -2, n = 0; y <= 2; y++)
                    for (int x = -2; x <= 2; x++, n++)
                    {
                        var at = Middle + new Vector3(x * 3.8f, y * 3.8f, 0);
                        var eyes = View.Part(_floor, n, DarkOrder + 11);
                        eyes.enabled = !Kept(caps, at, World.CapKeeps + 0.8f);
                        if (!eyes.enabled) continue;
                        eyes.sprite = EyesOf((n * 3 + 1) % PlagueSewerArt.EyesKinds, boil > 0.7f ? PlagueSewerArt.EyesFrames : Mathf.FloorToInt((still ? 0 : Time.time * 5) + n) % PlagueSewerArt.EyesFrames);
                        eyes.transform.localPosition = at;
                        eyes.color = new Color(1, 1, 1, strength * Mathf.Clamp01(0.3f + boil * 1.4f));
                    }
            }
        }

        readonly List<Vector3> _soundCaps = new List<Vector3>();

        // The caps nothing gnaws at yet (BossProp.Lit: one the rats are at).
        List<Vector3> SoundCaps()
        {
            _soundCaps.Clear();
            foreach (var thing in _plagueThings.Values) if (thing.Kind == PropKind.Cap && !thing.Lit) _soundCaps.Add(thing.At);
            return _soundCaps;
        }

        List<Vector3> StandingBanners()
        {
            var banners = new List<Vector3>();
            foreach (var thing in _plagueThings.Values) if (thing.Kind == PropKind.Banner) banners.Add(thing.At);
            return banners;
        }

        // Mushrooms up over the whole floor of the camp before it blooms, but on the clean ground.
        void BloomSprouts(int mark, float lands)
        {
            const float apart = 2.3f;
            for (int y = -4; y <= 4; y++)
                for (int x = -4; x <= 4; x++)
                {
                    var at = CampScene.Middle + new Vector3((x + (y & 1) * 0.5f - 0.25f) * apart + Random.Range(-0.4f, 0.4f), y * apart + Random.Range(-0.4f, 0.4f), 0);
                    if (!CampScene.Clean(at, World.CleanReach + 0.3f)) Sprout(at, mark, lands);
                }
        }
    }
}
