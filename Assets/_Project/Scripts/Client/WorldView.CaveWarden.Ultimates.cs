using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The cave warden's two finishers (Docs/Bosses.md 신전 무너뜨리기, 핵 폭주; what every finisher's place does alike
    // is WorldView.Ultimate.cs, the rules World.CaveWarden.Ultimates.cs, the pillars they are fought with
    // WorldView.Warden.Pillars.cs). ----
    sealed partial class WorldView
    {
        partial void CaveWardenUltimates(UltimateBook book)
        {
            book.Add(new WardenTemple(this));
            book.Add(new WardenCore(this));
        }

        // What lies on the floor of them: over the marks, under everyone.
        const int WardenFloorOrder = 38;

        // What the fight before left on the floor goes as they begin.
        void ClearWardenFloor()
        {
            foreach (var scar in _scars) Free(scar.Layer);
            _scars.Clear();
        }

        // The floor of a finisher's place is its own: a shaking of all of it leaves no broken tiles of the hall's lying over it.
        void ShookWardenFloor()
        {
            if (_scars.Count == 0 || _scars[_scars.Count - 1].Age > 0) return;
            Free(_scars[_scars.Count - 1].Layer);
            _scars.RemoveAt(_scars.Count - 1);
        }


        // The temple: daylight in through its roof. At each shaking of the floor the columns round it break further down, and
        // the roof lets in one more patch of light. At the end that light is lost in the dust.
        sealed class WardenTemple : UltimateScene
        {
            const float StubFalls = 0.34f, StubFrom = 9, TipComes = 0.3f, DustSeconds = 1.5f;
            const int TopColumns = 6, SideColumns = 5, Columns = 2 * TopColumns + 2 * SideColumns;

            readonly List<SpriteRenderer> _columns = new List<SpriteRenderer>(), _lights = new List<SpriteRenderer>(), _shafts = new List<SpriteRenderer>(), _falling = new List<SpriteRenderer>(), _dust = new List<SpriteRenderer>();
            readonly Dictionary<int, float> _creaked = new Dictionary<int, float>();
            // How many shakings there have been, when the last was, and since when it is over.
            int _shaken;
            float _shook = -100, _gone = -100;
            // Which of its holes have closed again.
            int _closed;

            public WardenTemple(WorldView view) : base(view, WardenId, "rockfall") { }

            public override Color Edge => new Color(0.86f, 0.9f, 0.62f);
            public override bool Last(BossBeat beat) => beat.Id == "shatter_3";
            public override bool Own(BossBeat beat) => WardenBeat(beat, "stub", "tip");

            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "wardentemple", Style = LetterStyle.Serif, MarginX = 26, MarginY = 17, Picture = WardenTempleArt.Name, Comes = new[] { 0, 0.05f, 0.1f, 0.15f, 0.22f, 0.29f, 0.37f },
                Band = false, High = 0.36f, Up = 0.55f, Drift = 0, Sounds = Sound.WardenTopple, SoundsAt = 2,
            };

            static Sprite ColumnOf(int variant, bool broken) => Sprites.Centered($"fx/wardentemple/column{variant}{(broken ? "b" : "")}", () => WardenTempleArt.Column(variant, broken));

            protected override void Plan()
            {
                Ground("wardentemple", (x, y, _) => WardenTempleArt.Floor(x, y));
                Round("wardentemple", ColorOf(WardenTempleArt.Deep), 0.95f);
                for (int i = 0; i < WardenTempleArt.Columns; i++)
                {
                    int variant = i;
                    Ready(() => ColumnOf(variant, false));
                    Ready(() => ColumnOf(variant, true));
                }
            }

            protected override void Begins()
            {
                View.ClearWardenFloor();
                (_shaken, _shook, _gone, _closed) = (0, -100, -100, 0);
            }

            protected override void Ends(bool whole)
            {
                if (whole) _gone = Time.time;
            }

            public void Shaken()
            {
                (_shaken, _shook) = (_shaken + 1, Time.time);
                for (int i = 0; i < Columns; i++)
                    if (i % 3 == _shaken % 3) View.Bits(Foot(i) + new Vector3(0, 2.2f, 0), Vector3.down, DustColor, 5);
            }

            // Where the columns stand, those of the far wall first: along the far and the near wall, then up both sides.
            Vector3 Foot(int i)
            {
                float side = Half + 1.35f;
                if (i < TopColumns) return Middle + new Vector3((i - (TopColumns - 1) / 2f) * 4.1f, Half + 0.5f, 0);
                if (i < 2 * TopColumns) return Middle + new Vector3((i - TopColumns - (TopColumns - 1) / 2f) * 4.1f, -Half - 0.4f - WardenTempleArt.ColumnHigh / Ppu, 0);
                i -= 2 * TopColumns;
                return Middle + new Vector3(i < SideColumns ? -side : side, 6 - i % SideColumns * 4.2f, 0);
            }

            protected override void Moves(float strength)
            {
                float now = Time.time, shaking = Settings.ReduceMotion ? 0 : Mathf.Clamp01(1 - (now - _shook) / 0.5f);
                for (int i = 0; i < Columns; i++)
                {
                    var part = View.Part(_columns, i, RoundOrder + 1);
                    part.enabled = strength > 0;
                    if (!part.enabled) continue;
                    // A third of them each time, never all of one wall.
                    var foot = Foot(i);
                    bool broken = _shaken > (i * 5 + 1) % 7 % 4;
                    part.sprite = ColumnOf(i % WardenTempleArt.Columns, broken);
                    part.flipX = i % 4 > 1;
                    part.transform.localPosition = foot + new Vector3(Mathf.Sin(now * 60 + i * 2) * 0.08f * shaking, WardenTempleArt.ColumnHigh / Ppu / 2, 0);
                    part.sortingOrder = RoundOrder + 2 + Mathf.RoundToInt(2 * (Middle.y + 20 - foot.y));
                    part.color = new Color(1, 1, 1, strength);
                }
                Daylight(strength, now);
                int fell = 0;
                if (strength > 0)
                    foreach (var view in View._client.Hazards())
                    {
                        if (View.SceneOf(view.State) != this || !(View.BeatOf(view.State) is BossBeat beat)) continue;
                        if (beat.Id.StartsWith("stub", System.StringComparison.Ordinal)) Stub(view.State, view.Progress, ref fell);
                        else if (beat.Id.StartsWith("tip", System.StringComparison.Ordinal)) Tip(view.State, view.Progress, ref fell);
                    }
                for (int i = fell; i < _falling.Count; i++) _falling[i].enabled = false;
            }

            // A patch of it for each hole in the roof, a new one with each shaking, wavering a little. At the end the holes close
            // one after another, the last gravel coming down through each.
            void Daylight(float strength, float now)
            {
                float dust = Mathf.Clamp01((now - _gone) / DustSeconds), over = _gone > 0 && now - _gone < DustSeconds ? 1 : 0;
                for (int i = 0; i < 4; i++)
                {
                    var light = View.Part(_lights, i, GroundOrder + 1);
                    var shaft = View.Part(_shafts, i, GroundOrder + 1);
                    float opens = i == 0 ? 1 : _shaken < i ? 0 : _shaken > i ? 1 : Mathf.Clamp01((now - _shook) / 0.4f);
                    light.enabled = shaft.enabled = strength > 0 && opens > 0;
                    if (!light.enabled) continue;
                    var at = Middle + (i switch { 0 => new Vector3(-3.4f, 1.6f, 0), 1 => new Vector3(4.6f, 4.4f, 0), 2 => new Vector3(3.2f, -4.6f, 0), _ => new Vector3(-5.6f, -5.4f, 0) });
                    light.sprite = Sprites.Centered($"fx/wardentemple/light{i % WardenTempleArt.Lights}", () => WardenTempleArt.Light(i % WardenTempleArt.Lights));
                    shaft.sprite = Sprites.Centered("fx/wardentemple/shaft", WardenTempleArt.Shaft);
                    light.transform.localPosition = at;
                    light.transform.localScale = new Vector3(0.85f, 0.85f, 1) * (0.7f + 0.3f * opens);
                    View._bossDraws.Add((BossFx.WardenMotes, new BossContext { Ramp = FxRamp.Dust, Seed = i + 1, Progress = opens * strength * (1 - over) }, at));
                    // Its foot is a third of the way in from the right of its own picture.
                    shaft.transform.localPosition = at + new Vector3(-1, WardenTempleArt.ShaftHigh / Ppu / 2 - 1, 0);
                    // At the end it is lost in the dust: from gold to grey, and out.
                    float shut = over * Mathf.Clamp01((dust * DustSeconds - 0.1f - 0.28f * i) / 0.22f);
                    if (shut > 0.5f && (_closed & 1 << i) == 0)
                    {
                        _closed |= 1 << i;
                        View.Bits(at + new Vector3(0, 1.6f, 0), Vector3.down, DustColor, 6);
                        View.Hear(Sound.WardenHeel, at, 0.35f);
                    }
                    float level = (1 - shut) * opens * strength * (0.36f + 0.04f * Mathf.Sin(now * 1.7f + i * 2));
                    var sun = Color.Lerp(new Color(1, 0.93f, 0.66f), new Color(0.62f, 0.58f, 0.48f), over * dust * 3);
                    light.color = new Color(sun.r, sun.g, sun.b, level);
                    shaft.color = new Color(sun.r, sun.g, sun.b, level * 0.7f);
                }
                // The dust that takes it, rolling in from the walls and thinning.
                for (int i = 0; i < 10; i++)
                {
                    var cloud = View.Part(_dust, i, WardenFloorOrder);
                    cloud.enabled = over > 0;
                    if (!cloud.enabled) continue;
                    float way = i * 0.63f, far = 10.5f - 5.5f * (1 - (1 - dust) * (1 - dust)), grey = 0.5f + 0.08f * (i % 3);
                    cloud.sprite = Sprites.Centered($"fx/wardentemple/light{i % WardenTempleArt.Lights}", () => WardenTempleArt.Light(i % WardenTempleArt.Lights));
                    cloud.transform.localPosition = Middle + new Vector3(Mathf.Cos(way) * far, Mathf.Sin(way) * far, 0);
                    cloud.transform.localScale = Vector3.one * (0.8f + 0.5f * dust);
                    cloud.color = new Color(grey, grey * 0.95f, grey * 0.8f, 0.3f * Mathf.Min(1, dust * 5) * Mathf.Clamp01(1 - 1.35f * dust));
                }
            }

            // A block of two drums out of the roof, straight down onto its mark in the last of it.
            void Stub(HazardState state, float progress, ref int used)
            {
                float left = (1 - progress) * state.Duration / World.TicksPerSecond;
                var at = At3(state.Position);
                if (KyleOnce(_creaked, state.Id, 0.12f)) View.Bits(at + new Vector3(Random.Range(-1.2f, 1.2f), 2.5f, 0), Vector3.down, DustColor, 1);
                if (left > StubFalls) return;
                float fall = 1 - left / StubFalls;
                var part = View.Part(_falling, used++, 0);
                part.sprite = WardenColumnSprite(0, 0, 0, 0, 4, 2, 1);
                part.transform.localPosition = at + new Vector3(0, StubFrom * (1 - fall * fall) - 0.4f, 0);
                part.sortingOrder = View.FootOrder(at.y - 0.45f);
                part.color = Color.white;
            }

            // A smaller pillar: down out of the roof onto its foot, and over along its mark as that fills.
            void Tip(HazardState state, float progress, ref int used)
            {
                float since = progress * state.Duration / World.TicksPerSecond, comes = Mathf.Clamp01(since / TipComes), t = Mathf.Clamp01((progress - 0.25f) / 0.75f);
                var at = At3(state.Position);
                int over = Mathf.Clamp(Mathf.RoundToInt(WardenArt.ColumnLeans * (0.12f * t + 0.88f * t * t * t * t)), 0, WardenArt.ColumnLeans);
                if (comes >= 1 && KyleOnce(_creaked, -state.Id, 3))
                {
                    View.AddBossFx(BossFx.WardenBurstOut, at, new BossContext { Ramp = FxRamp.Dust, Size = 1.6f * Ppu });
                    View.Hear(Sound.WardenCreak, at, 0.7f);
                }
                var part = View.Part(_falling, used++, 0);
                part.sprite = WardenColumnSprite(WardenWay(At3(state.Direction)), over, 0, t > 0.5f ? 1 : 0, 4, 4);
                part.transform.localPosition = at + new Vector3(comes >= 1 && t < 0.5f ? Mathf.Sin(Time.time * 70) * 0.04f : 0, 8 * (1 - comes * comes) - 0.25f, 0);
                part.sortingOrder = View.FootOrder(at.y - 0.45f);
                part.color = new Color(1, 1, 1, Mathf.Clamp01(comes * 4));
            }
        }

        // The hall of the core: gold cut through all its floor, dark. The light in it runs out from the core toward the walls
        // as the next burst comes, so that how far it has got is how long there is; a pillar broken over onto the core puts
        // it out. At the end it goes back the way it came, into the warden's chest.
        sealed class WardenCore : UltimateScene
        {
            const float CrackStays = 0.55f, HomeSeconds = 1.3f, DeadSeconds = 0.9f;
            const int PanelsAcross = 5;

            sealed class Crack
            {
                public Vec2 From, To;
                public float Landed, Width;
            }

            readonly List<SpriteRenderer> _veins = new List<SpriteRenderer>(), _panels = new List<SpriteRenderer>(), _cracks = new List<SpriteRenderer>();
            readonly List<Crack> _open = new List<Crack>();
            float _burst = -100, _cooled = -100, _gone = -100, _drawn = -100;
            bool _home;

            public WardenCore(WorldView view) : base(view, WardenId, "core_burst") { }

            public override Color Edge => new Color(1, 0.78f, 0.36f);
            public override bool Last(BossBeat beat) => beat.Id == "shatter_c";
            public override bool Own(BossBeat beat) => WardenBeat(beat, "crack", "key", "fall_key");

            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "wardencore", Style = LetterStyle.Serif, MarginX = 36, MarginY = 15, Picture = WardenCoreArt.Name, Comes = new[] { 0, 0.12f, 0.17f, 0.25f, 0.33f, 0.38f, 0.45f },
                Band = false, High = 0.33f, Up = 0.55f, Drift = 0, Sounds = Sound.CoreExposed, SoundsAt = 1,
            };

            static Sprite VeinsOf(int band) => Sprites.Get($"fx/wardencore/veins{band}", () => WardenCoreArt.Veins(band), Vector2.zero);
            static Sprite PanelOf(int variant, bool lit) => Sprites.Centered($"fx/wardencore/panel{variant}{(lit ? "l" : "")}", () => WardenCoreArt.Panel(variant, lit));

            protected override void Plan()
            {
                Ground("wardencore", (x, y, _) => WardenCoreArt.Floor(x, y));
                Round("wardencore", ColorOf(WardenCoreArt.Deep), 0.96f);
                for (int band = 0; band < WardenCoreArt.Bands; band++)
                {
                    int b = band;
                    Ready(() => VeinsOf(b));
                }
                for (int side = 0; side < 4; side++)
                    for (int k = 0; k < PanelsAcross; k++)
                    {
                        int variant = Variant(k);
                        Piece("Warden wall", () => PanelOf(variant, false), PanelAt(side, k), RoundOrder + 1, turn: side * 90);
                    }
            }

            static int Variant(int k) => (k + 1) % WardenCoreArt.Panels;

            Vector3 PanelAt(int side, int k)
            {
                float a = side * 90 * Mathf.Deg2Rad, far = Half + 0.35f + WardenCoreArt.PanelHigh / Ppu / 2, along = (k - (PanelsAcross - 1) / 2f) * WardenCoreArt.PanelWide / Ppu;
                return new Vector3(-Mathf.Sin(a) * far + Mathf.Cos(a) * along, Mathf.Cos(a) * far + Mathf.Sin(a) * along, 0);
            }

            protected override void Begins()
            {
                View.ClearWardenFloor();
                _open.Clear();
                (_burst, _cooled, _gone, _drawn, _home) = (-100, -100, -100, -100, false);
            }

            protected override void Ends(bool whole)
            {
                if (whole) _gone = Time.time;
            }

            public void Burst() => _burst = Time.time;
            public void Struck() => _cooled = Time.time;
            public void Cracked(HazardState state) => _open.Add(new Crack { From = state.Position, To = state.Position + state.Direction * state.Size, Landed = Time.time, Width = state.Width });

            Vector3 Chest
            {
                get
                {
                    if (View.ActiveBoss is EntityView boss && View._others.TryGetValue(boss.Id, out var body)) return body.Position + new Vector3(0, 1.3f, 0);
                    return Middle;
                }
            }

            protected override void Moves(float strength)
            {
                float now = Time.time, comes = -1;
                bool cooled = false;
                int cracks = 0;
                if (strength > 0)
                    foreach (var view in View._client.Hazards())
                    {
                        if (View.SceneOf(view.State) != this || !(View.BeatOf(view.State) is BossBeat beat)) continue;
                        if (beat.Id.StartsWith("shatter", System.StringComparison.Ordinal)) (comes, cooled) = (view.Progress, Cooled(view.State, beat));
                        else if (beat.Id.StartsWith("crack", System.StringComparison.Ordinal)) Closed(view.State, view.Progress, cracks++);
                    }
                for (int i = _open.Count - 1; i >= 0; i--)
                {
                    float age = (now - _open[i].Landed) / CrackStays;
                    if (age >= 1 || strength <= 0) _open.RemoveAt(i);
                    else
                    {
                        var (one, along) = (_open[i], _open[i].To - _open[i].From);
                        Draw(cracks++, one.From, one.To, true, 1 - age * age);
                        View._bossDraws.Add((BossFx.WardenBeam, new BossContext { Ramp = FxRamp.Gold, Dir = along.Angle * Mathf.Rad2Deg, Size = along.Length * Ppu, Width = one.Width * Ppu, Progress = age }, At3(one.From)));
                    }
                }
                for (int i = cracks; i < _cracks.Count; i++) _cracks[i].enabled = false;
                Veins(strength, now, comes, cooled);
            }

            // From the core out as its mark fills.
            void Closed(HazardState state, float progress, int index) =>
                Draw(index, state.Position, state.Position + state.Direction * Mathf.Max(1, state.Size * Mathf.Clamp01(progress * 1.25f)), false, 1);

            void Draw(int index, Vec2 from, Vec2 to, bool open, float alpha)
            {
                var part = View.Part(_cracks, index, WardenFloorOrder);
                Lay(part, from, to, $"fx/wardencore/crack{(open ? "o" : "")}", 16, px => WardenCoreArt.Crack(px, open));
                part.color = new Color(1, 1, 1, alpha);
            }

            void Veins(float strength, float now, float comes, bool cooled)
            {
                float outer = 0, home = _gone > 0 ? (now - _gone) / HomeSeconds : -1;
                for (int band = 0; band < WardenCoreArt.Bands; band++)
                {
                    // Glowing a little between; full as the light gets there; white hot as it goes off, and then spent a while.
                    float glow = 0.13f - 0.03f * band + 0.03f * Mathf.Sin(now * 3 - band * 1.4f), since = now - _burst;
                    if (comes >= 0) glow = Mathf.Max(glow, Mathf.Clamp01((comes - 0.27f * band) / 0.3f) * 0.6f * (1 - 0.8f * Mathf.Clamp01((comes - 0.82f) / 0.18f * WardenCoreArt.Bands - (WardenCoreArt.Bands - 1 - band))));
                    if (since < DeadSeconds) glow = since < 0.12f ? 0.85f : Mathf.Lerp(0.55f, 0.08f, (since - 0.12f) / 0.4f);
                    var color = Color.white;
                    if (cooled || now - _cooled < 0.4f) (glow, color) = (0.3f, new Color(0.62f, 0.55f, 0.5f));
                    // Back into its chest: the outermost goes dark first.
                    if (home >= 0) glow = Mathf.Clamp01(1 - (home - 0.15f - 0.25f * (WardenCoreArt.Bands - 1 - band)) / 0.28f);
                    // It is still on its way when the hall itself is back.
                    float shown = home >= 0 && home < 1 ? 1 : strength;
                    outer = glow;
                    for (int turn = 0; turn < 4; turn++)
                    {
                        var part = View.Part(_veins, band * 4 + turn, GroundOrder + 1);
                        part.enabled = shown > 0;
                        if (!part.enabled) continue;
                        part.sprite = VeinsOf(band);
                        part.transform.localPosition = Middle;
                        part.transform.localRotation = Quaternion.Euler(0, 0, turn * 90);
                        part.color = new Color(color.r, color.g, color.b, glow * shown);
                    }
                }
                for (int i = 0; i < 4 * PanelsAcross; i++)
                {
                    var part = View.Part(_panels, i, RoundOrder + 2);
                    part.enabled = strength > 0;
                    if (!part.enabled) continue;
                    part.sprite = PanelOf(Variant(i % PanelsAcross), true);
                    part.transform.localPosition = Middle + PanelAt(i / PanelsAcross, i % PanelsAcross);
                    part.transform.localRotation = Quaternion.Euler(0, 0, i / PanelsAcross * 90);
                    part.color = new Color(1, 1, 1, outer * strength);
                }
                var chest = Chest;
                // Just before it goes off all of it draws in to the core, the outermost first.
                if (comes > 0.82f && !cooled && strength > 0 && now >= _drawn)
                {
                    _drawn = now + 0.05f;
                    var rim = Middle + (Vector3)(Random.insideUnitCircle.normalized * Mathf.Lerp(8, 2, (comes - 0.82f) / 0.18f));
                    View.Bits(rim, chest - rim, AmberColor, 2);
                }
                if (home < 0) return;
                if (home < 1)
                {
                    var from = Middle + (Vector3)(Random.insideUnitCircle.normalized * Mathf.Lerp(10, 2, home));
                    View.Bits(from, chest - from, AmberColor, 2);
                }
                else if (!_home)
                {
                    _home = true;
                    View.AddFlash(chest, 1.6f, AmberColor, FlashKind.Impact);
                }
            }
        }
    }
}
