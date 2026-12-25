using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The lava titan's two finishers (Docs/Bosses.md 대지 균열, 화산 폭발; what every finisher's place does alike is
    // WorldView.Ultimate.cs, the rules World.LavaTitan.cs, the pictures TitanCanyonArt.cs and TitanCraterArt.cs). The hall
    // it is fought in is a disc with nothing square about it, so its places are made of pictures of their own, five by
    // five of them, the canyon again for the smaller island of the third phase. ----
    sealed partial class WorldView
    {
        partial void LavaTitanUltimates(UltimateBook book)
        {
            book.Add(new TitanCanyon(this));
            book.Add(new TitanCrater(this));
        }

        // The flood to come (0 none to 1 now), and when one last came over the floor (TitanWarms, TitanFloods).
        float _titanFlood, _titanFloodAt = -99;
        const float TitanFloodSeconds = 1.05f;

        // A sheet of pictures side by side that can turn from one state to the next.
        sealed class TitanLayer
        {
            readonly SpriteRenderer[] _parts;
            readonly Vector3[] _at;
            readonly int _across;

            public TitanLayer(WorldView view, string name, int across, int order)
            {
                _across = across;
                _parts = new SpriteRenderer[across * across];
                _at = new Vector3[across * across];
                for (int i = 0; i < _parts.Length; i++)
                {
                    _parts[i] = Renderer(view._root.transform, name, null, Color.clear);
                    _parts[i].sortingOrder = order;
                    float half = (across - 1) / 2f, wide = UltimateArt.ChunkSize / Sprites.PixelsPerUnit;
                    _at[i] = new Vector3((i % across - half) * wide, (half - i / across) * wide, 0);
                }
            }

            public void Show(Vector3 middle, System.Func<int, int, Sprite> picture, Color color)
            {
                for (int i = 0; i < _parts.Length; i++)
                {
                    _parts[i].enabled = color.a > 0;
                    if (color.a <= 0) continue;
                    _parts[i].sprite = picture(i % _across, i / _across);
                    _parts[i].color = color;
                    _parts[i].transform.localPosition = middle + _at[i];
                }
            }
        }

        // What both places have: the ground, the bridges as far as they still stand, and nothing beyond.
        abstract class TitanPlace : UltimateScene
        {
            // Everything of the ground lies under the light of the arena's edge and the marks.
            protected const int Low = GroundOrder - 1;
            const int MostBridge = 72;
            // Up to here it is painted, beyond it only its darkest colour.
            const float Painted = 19.6f;
            TitanLayer _ground;
            readonly SpriteRenderer[] _beyond = new SpriteRenderer[4];
            readonly List<(SpriteRenderer Renderer, Vector3 At)> _bridges = new List<(SpriteRenderer, Vector3)>();
            int _bridge;

            protected TitanPlace(WorldView view, string attack) : base(view, TitanId, attack) { }

            protected bool Third { get; private set; }
            protected float Island => Third ? 8.5f : 11.5f;
            protected abstract bool Ashen { get; }
            protected abstract Rgba Beyond { get; }
            protected abstract Sprite Floor(int x, int y, bool third);

            protected static bool Corner(int x, int y) => (x == 0 || x == TitanCanyonArt.Across - 1) && (y == 0 || y == TitanCanyonArt.Across - 1);

            // Wound up again while it is still there (the canyon's cross comes twice, boost repeat), the frame takes it for
            // another beginning. The place stays as it is instead: _since is when it first came.
            float _since;
            bool _there, _over, _laid;

            protected float There => Time.time - _since;

            protected override void Begins()
            {
                if (_there && !_over) return;
                (_since, _there, _over) = (Time.time, false, false);
                Third = View._bossPhaseInView >= 3;
                LayBridges();
                Opens();
            }

            protected sealed override void Ends(bool whole)
            {
                _over = true;
                if (whole) Closes();
            }

            // As it comes, and as the last of it lands.
            protected abstract void Opens();
            protected abstract void Closes();

            // Its boss gone out of it there is nothing to draw it any more: told every frame (ClearTitanStones).
            public void Rests()
            {
                if (Shown > 0 || !_laid || !_over && View._bossInView?.Id == Boss) return;
                (_there, _over, _laid) = (false, true, false);
                Lays(0);
            }

            // The tiles over the lava that can still be walked on, in the place's own rock.
            void LayBridges()
            {
                _bridge = 0;
                var map = View._client.Map;
                if (map == null) return;
                int cx = Mathf.FloorToInt(Middle.x), cy = Mathf.FloorToInt(Middle.y);
                bool Stands(int x, int y)
                {
                    float dx = x + 0.5f - Middle.x, dy = y + 0.5f - Middle.y, d = Mathf.Sqrt(dx * dx + dy * dy);
                    return d > Island - 0.2f && d < 16.2f && map.InBounds(x, y) && map[x, y] != TileType.Lava && !map.IsSolid(x, y);
                }
                for (int y = cy + 17; y >= cy - 17; y--)
                    for (int x = cx - 17; x <= cx + 17; x++)
                    {
                        if (!Stands(x, y) || _bridge >= MostBridge) continue;
                        int kind = ((x * 7 + y * 13) & 0x7FFFFFFF) % 3;
                        bool face = !Stands(x, y - 1) && new Vector2(x + 0.5f - Middle.x, y - 0.5f - Middle.y).magnitude > Island;
                        var sprite = Sprites.Centered($"fx/titanbridge/{(Ashen ? 1 : 0)}/{kind}/{(face ? 1 : 0)}", () => TitanCanyonArt.Bridge(kind, face, Ashen));
                        var at = new Vector3(x + 0.5f, y + 0.5f - TitanCanyonArt.BridgeFace / 2f / Sprites.PixelsPerUnit, 0);
                        if (_bridge == _bridges.Count) _bridges.Add((Renderer(View._root.transform, "Titan bridge", sprite, Color.clear), at));
                        else
                        {
                            _bridges[_bridge].Renderer.sprite = sprite;
                            _bridges[_bridge] = (_bridges[_bridge].Renderer, at);
                        }
                        _bridges[_bridge].Renderer.sortingOrder = Low + 1;
                        _bridge++;
                    }
            }

            protected sealed override void Moves(float strength)
            {
                if (_there && !_over) strength = 1;
                else if (strength >= 1) _there = true;
                _laid = strength > 0;
                Lays(strength);
            }

            // All of it so strongly.
            protected virtual void Lays(float strength)
            {
                if (_ground == null)
                {
                    if (strength <= 0) return;
                    _ground = new TitanLayer(View, Attack + " ground", TitanCanyonArt.Across, Low);
                    for (int i = 0; i < _beyond.Length; i++)
                    {
                        _beyond[i] = Renderer(View._root.transform, Attack + " beyond", Shapes.Square, Color.clear);
                        _beyond[i].sortingOrder = RoundOrder;
                        _beyond[i].transform.localScale = i < 2 ? new Vector3(100, 40, 1) : new Vector3(40, 2 * Painted, 1);
                    }
                }
                var color = new Color(1, 1, 1, strength);
                for (int i = 0; i < _beyond.Length; i++)
                {
                    var far = Beyond;
                    var way = i == 0 ? Vector3.up : i == 1 ? Vector3.down : i == 2 ? Vector3.left : Vector3.right;
                    _beyond[i].enabled = strength > 0;
                    _beyond[i].transform.localPosition = Middle + way * (Painted + 20);
                    _beyond[i].color = new Color(far.R / 255f, far.G / 255f, far.B / 255f, strength);
                }
                _ground.Show(Middle, (x, y) => Floor(x, y, Third), color);
                for (int i = 0; i < _bridges.Count; i++)
                {
                    var (renderer, at) = _bridges[i];
                    renderer.enabled = strength > 0 && i < _bridge;
                    renderer.color = color;
                    renderer.transform.localPosition = at;
                }
            }
        }

        // 대지 균열: the hall has split through to its bottom. The top of a pillar of rock in a canyon, lava deep down round
        // it and in the cracks across it; when the last heat is past they close.
        sealed class TitanCanyon : TitanPlace
        {
            const float OpensBy = 0.3f, OpenSeconds = 0.8f, CloseSeconds = 0.42f;
            TitanLayer _cracks;
            float _shut = -1;
            int _opening;

            public TitanCanyon(WorldView view) : base(view, "rift") { }

            public override int Song => 1;
            public override Color Edge => new Color(1, 0.62f, 0.3f);
            public override bool Last(BossBeat beat) => beat.Id == "heat_last";
            public override bool Own(BossBeat beat) => TitanBeat(beat, "heat");
            protected override bool Ashen => false;
            protected override Rgba Beyond => TitanCanyonArt.Beyond;

            // Black rock that splits in the shape of the name, the lava inside shining through.
            protected override NameCut Cut => new NameCut
            {
                Key = "titanrift", Style = LetterStyle.Heavy, MarginX = 20, MarginY = 13, Picture = TitanCanyonArt.Name, Comes = new[] { 0, 0.1f, 0.18f, 0.26f, 0.34f },
                Back = new Color(0.075f, 0.05f, 0.055f, 0.95f), Line = new Color(0.86f, 0.36f, 0.12f), Streak = new Color(0.8f, 0.3f, 0.1f, 0.28f), StreakToo = new Color(0.4f, 0.24f, 0.18f, 0.4f),
                Drift = 0.25f, Sounds = Sound.TitanSplit, SoundsAt = 1,
            };

            protected override Sprite Floor(int x, int y, bool third)
            {
                float rim = third && !Corner(x, y) ? 8.5f : 11.5f;
                return Sprites.Centered($"fx/titancanyon/{x}{y}/{(int)rim}", () => TitanCanyonArt.Floor(x, y, rim));
            }

            static Sprite Cracks(int x, int y, int opening, bool third) =>
                Sprites.Centered($"fx/titancracks/{x}{y}/{opening}/{(third ? 1 : 0)}", () => TitanCanyonArt.Cracks(x, y, opening, third ? 8.5f : 11.5f));

            protected override void Plan()
            {
                for (int phase = 0; phase < 2; phase++)
                {
                    bool third = phase == 1;
                    for (int i = 0; i < TitanCanyonArt.Across * TitanCanyonArt.Across; i++)
                    {
                        int x = i % TitanCanyonArt.Across, y = i / TitanCanyonArt.Across;
                        Ready(() => Floor(x, y, third));
                    }
                    for (int k = 1; k <= TitanCanyonArt.Openings; k++)
                        for (int i = 0; i < TitanCanyonArt.CrackAcross * TitanCanyonArt.CrackAcross; i++)
                        {
                            int x = i % TitanCanyonArt.CrackAcross, y = i / TitanCanyonArt.CrackAcross, opening = k;
                            Ready(() => Cracks(x, y, opening, third));
                        }
                }
            }

            protected override void Opens() => (_shut, _opening) = (-1, 0);

            protected override void Closes()
            {
                _shut = Time.time;
                View.Hear(Sound.TitanRoll, Middle);
            }

            protected override void Lays(float strength)
            {
                base.Lays(strength);
                if (_cracks == null)
                {
                    if (strength <= 0) return;
                    _cracks = new TitanLayer(View, "rift cracks", TitanCanyonArt.CrackAcross, Low + 1);
                }
                int most = TitanCanyonArt.Openings, opening = Mathf.Clamp(Mathf.CeilToInt((There - OpensBy) / OpenSeconds * most), 0, most);
                if (_shut >= 0) opening = Mathf.Clamp(Mathf.CeilToInt((1 - (Time.time - _shut) / CloseSeconds) * most), 0, opening);
                if (opening != _opening && strength > 0) Shifts(opening < _opening);
                _opening = opening;
                _cracks.Show(Middle, (x, y) => Cracks(x, y, Mathf.Max(1, opening), Third), new Color(1, 1, 1, opening > 0 ? strength : 0));
                // Sparks up out of the deep.
                if (Feel.Bits && opening == most && strength > 0.9f && Random.value < Time.deltaTime * 9)
                    View.Chips(OnCrack(Random.Range(0, 999)), Vector3.up, FxRamp.Fire, 1, 16, 30);
            }

            Vector3 OnCrack(int pick)
            {
                var (x, y) = TitanCanyonArt.AlongCrack(pick);
                var at = new Vector3(x, -y, 0) / Sprites.PixelsPerUnit;
                return Middle + (at.magnitude > Island - 1 ? at.normalized * (Island - 1) : at);
            }

            // The whole pillar gives a jerk each time they open or close further.
            void Shifts(bool closes)
            {
                if (Settings.ScreenShake) View._shake = Mathf.Max(View._shake, closes ? 0.4f : 0.22f);
                for (int i = 0; i < (closes ? 5 : 3); i++) View.Chips(OnCrack(_opening * 7 + i * 5), Vector3.up, FxRamp.Dust, closes ? 4 : 2, 18, 150);
                if (closes) View.Hear(Sound.Break, Middle, 0.6f);
            }
        }

        // 화산 폭발: inside the crater, ash all over it. The lava comes up over the whole island and only what fell from the
        // sky and has set stands clear of it; at the last all of it sets black.
        sealed class TitanCrater : TitanPlace
        {
            const float SetSeconds = 0.36f;
            const int Flakes = 34;
            TitanLayer _flood, _set;
            readonly SpriteRenderer[] _ash = new SpriteRenderer[Flakes];
            float _setAt = -1;

            public TitanCrater(WorldView view) : base(view, "fire_rain") { }

            public override int Song => 2;
            public override Color Edge => new Color(1, 0.32f, 0.2f);
            public override bool Last(BossBeat beat) => beat.Id == "flood_last";
            public override bool Own(BossBeat beat) => TitanBeat(beat, "flood");
            protected override bool Ashen => true;
            protected override Rgba Beyond => TitanCraterArt.Beyond;

            // Molten iron run into the name on a band of ash; it sets black and stays red only inside.
            protected override NameCut Cut => new NameCut
            {
                Key = "titancrater", Style = LetterStyle.Heavy, MarginX = 14, MarginY = 16, Picture = TitanCraterArt.Name, Comes = new[] { 0, 0.08f, 0.17f, 0.26f, 0.4f, 0.54f },
                Back = new Color(0.56f, 0.54f, 0.55f, 0.96f), Line = new Color(0.13f, 0.1f, 0.13f), Streak = new Color(0.36f, 0.33f, 0.36f, 0.5f), StreakToo = new Color(0.8f, 0.78f, 0.78f, 0.45f),
                Drift = 0, Sounds = Sound.TitanCool, SoundsAt = 4,
            };

            protected override Sprite Floor(int x, int y, bool third) => Sprites.Centered($"fx/titancrater/{x}{y}", () => TitanCraterArt.Floor(x, y));
            static Sprite Flood(int x, int y, int height) => Sprites.Centered($"fx/titanflood/{x}{y}/{height}", () => TitanCraterArt.Flood(x, y, height));
            static Sprite Set(int x, int y, int far) => Sprites.Centered($"fx/titanset/{x}{y}/{far}", () => TitanCraterArt.Set(x, y, far));

            protected override void Plan()
            {
                for (int i = 0; i < TitanCraterArt.Across * TitanCraterArt.Across; i++)
                {
                    int x = i % TitanCraterArt.Across, y = i / TitanCraterArt.Across;
                    Ready(() => Floor(x, y, true));
                }
                for (int k = 1; k <= TitanCraterArt.Floods + TitanCraterArt.Sets; k++)
                    for (int i = 0; i < TitanCraterArt.IslandAcross * TitanCraterArt.IslandAcross; i++)
                    {
                        int x = i % TitanCraterArt.IslandAcross, y = i / TitanCraterArt.IslandAcross, step = k;
                        if (k <= TitanCraterArt.Floods) Ready(() => Flood(x, y, step));
                        else Ready(() => Set(x, y, step - TitanCraterArt.Floods));
                    }
            }

            protected override void Opens()
            {
                _setAt = -1;
                View._titanFloodAt = -99;
            }

            protected override void Closes()
            {
                _setAt = Time.time;
                View.Hear(Sound.TitanCool, Middle);
            }

            protected override void Lays(float strength)
            {
                base.Lays(strength);
                if (_flood == null)
                {
                    if (strength <= 0) return;
                    _flood = new TitanLayer(View, "crater flood", TitanCraterArt.IslandAcross, Low + 2);
                    _set = new TitanLayer(View, "crater set", TitanCraterArt.IslandAcross, Low + 3);
                }
                // Up out of the low places as it comes, over everything, and away again.
                float since = Time.time - View._titanFloodAt;
                int height = since < 0.2f || _setAt >= 0 && since < TitanFloodSeconds ? TitanCraterArt.Floods
                    : since < TitanFloodSeconds ? Mathf.Clamp(Mathf.CeilToInt((1 - (since - 0.2f) / (TitanFloodSeconds - 0.2f)) * (TitanCraterArt.Floods - 1)), 0, TitanCraterArt.Floods - 1)
                    : View._titanFlood > 0.45f ? 1 + Mathf.FloorToInt((View._titanFlood - 0.45f) / 0.56f * 2) : 0;
                _flood.Show(Middle, (x, y) => Flood(x, y, Mathf.Max(1, height)), new Color(1, 1, 1, height > 0 ? strength : 0));
                int set = _setAt < 0 ? 0 : Mathf.Clamp(Mathf.CeilToInt((Time.time - _setAt - 0.06f) / SetSeconds * TitanCraterArt.Sets), 0, TitanCraterArt.Sets);
                _set.Show(Middle, (x, y) => Set(x, y, Mathf.Max(1, set)), new Color(1, 1, 1, set > 0 ? strength : 0));
                AshFalls(strength);
            }

            // Flakes of it, slowly down and a little aside.
            void AshFalls(float strength)
            {
                bool on = strength > 0 && Feel.Bits && !Settings.ReduceMotion;
                for (int i = 0; i < Flakes; i++)
                {
                    if (_ash[i] == null)
                    {
                        if (!on) return;
                        _ash[i] = Renderer(View._root.transform, "crater ash", Shapes.Square, Color.clear);
                        _ash[i].sortingOrder = FxOverOrder;
                        _ash[i].transform.localScale = Vector3.one * ((i % 4 == 0 ? 2 : 1) / Sprites.PixelsPerUnit);
                    }
                    _ash[i].enabled = on;
                    if (!on) continue;
                    float down = 1.6f + 1.5f * PixelNoise.Value(i, 1, 695), t = Time.time * down + 40 * PixelNoise.Value(i, 2, 695);
                    float x = PixelNoise.Value(i, 3, 695) * 36 + 1.1f * Mathf.Sin(t * 0.7f + i) - t * 0.25f;
                    _ash[i].transform.localPosition = Middle + new Vector3(Mathf.Repeat(x, 36) - 18, 13 - Mathf.Repeat(t, 26), 0);
                    float pale = 0.5f + 0.24f * PixelNoise.Value(i, 4, 695);
                    _ash[i].color = i % 9 == 0 ? new Color(1, 0.46f, 0.2f, 0.8f * strength) : new Color(pale, pale, pale * 1.04f, 0.62f * strength);
                }
            }
        }

        // ---- what lands in them ----

        // The flood over the floor: the whole of it up at once, bursting here and there away from what stands clear.
        void TitanFloods(HazardState hazard, Vector3 at)
        {
            _titanFloodAt = Time.time;
            TitanHeats++;
            var dry = new List<Vector3>();
            foreach (var view in _client.Hazards())
                if (view.State.Shape == HazardShape.Rock || view.State.Warning == AttackWarning.Safe) dry.Add(At3(view.State.Position));
            int bursts = 0;
            for (int i = 0; i < 14 && bursts < 6; i++)
            {
                float way = (i * 137.5f + _fxSeed % 90) * Mathf.Deg2Rad, off = 1.5f + 5.6f * PixelNoise.Value(i, _fxSeed & 255, 696);
                var burst = at + new Vector3(Mathf.Cos(way), Mathf.Sin(way), 0) * off;
                bool clear = true;
                foreach (var stand in dry) clear &= (stand - burst).sqrMagnitude > 9;
                if (!clear) continue;
                AddBossFx(BossFx.Magma, burst, new BossContext { Ramp = FxRamp.Fire, Size = 1.3f * Ppu, Count = 2 });
                bursts++;
            }
            Shockwave(at, 9, new Color(1, 0.72f, 0.3f, 0.7f), bold: true);
            Hear(Sound.TitanFlow, at);
            Hear(Sound.Boom, at, 0.7f);
        }

        static Sprite TitanGob(bool big, int frame) => Sprites.Centered($"fx/titangob/{(big ? 1 : 0)}/{frame}", () => TitanCraterArt.Gob(big, frame));

        // A lump of the mountain on its way down, or the floor swelling before it bursts.
        void TitanComes(HazardState hazard, BossBeat beat, float progress)
        {
            var at = At3(hazard.Position);
            if (!_titanFalls.TryGetValue(hazard.Id, out var fall))
                _titanFalls[hazard.Id] = fall = new TitanStone { Renderer = Renderer(_root.transform, "Titan lava", null, Color.white) };
            fall.Seen = true;
            if (TitanBeat(beat, "spurt"))
            {
                int swell = Mathf.Clamp(Mathf.FloorToInt((progress - 0.25f) / 0.75f * TitanCraterArt.SwellFrames), 0, TitanCraterArt.SwellFrames - 1);
                fall.Renderer.sprite = Sprites.Centered($"fx/titanswell/{swell}", () => TitanCraterArt.Swell(swell));
                float shake = Settings.ReduceMotion ? 0 : Mathf.Round(progress * Mathf.Sin(Time.time * 60)) / Sprites.PixelsPerUnit;
                fall.Renderer.transform.localPosition = at + new Vector3(shake, 4 / Sprites.PixelsPerUnit, 0);
                fall.Renderer.sortingOrder = FootOrder(at.y + 0.4f);
                fall.Renderer.color = new Color(1, 1, 1, Mathf.Clamp01((progress - 0.2f) * 8));
                return;
            }
            bool big = TitanBeat(beat, "fall");
            _bossDraws.Add((BossFx.TitanFalling, new BossContext { Size = hazard.Size * Ppu, Progress = progress, Seed = hazard.Id & 0xFFFF, Ramp = FxRamp.Fire }, at));
            fall.Renderer.sprite = TitanGob(big, Mathf.FloorToInt(Time.time * 12 + hazard.Id) % TitanCraterArt.GobFrames);
            fall.Renderer.transform.localPosition = at + new Vector3(0, (BossEffects.TitanHigh(progress) + (big ? 20.5f : 11.5f)) / Ppu, 0);
            fall.Renderer.sortingOrder = FootOrder(at.y - 0.6f);
            fall.Renderer.color = new Color(1, 1, 1, Mathf.Clamp01(progress * 6));
        }
    }
}
