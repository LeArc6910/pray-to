using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The antlion's two finishers (Docs/BossUltimate.md 5; what every finisher's place does alike is
    // WorldView.Ultimate.cs, the rules World.Antlion.Ultimates.cs, the pictures AntlionDuskArt.cs and AntlionWellArt.cs).
    // Its room is a disc, so both are made of pictures of their own, five by five of them. ----
    sealed partial class WorldView
    {
        partial void AntlionUltimates(UltimateBook book)
        {
            book.Add(new SandSea(this));
            book.Add(new WellBottom(this));
        }

        // A sheet of pictures side by side that can turn from one state to the next.
        sealed class SandLayer
        {
            readonly SpriteRenderer[] _parts;
            readonly Vector3[] _at;
            readonly int _across;

            public SandLayer(WorldView view, string name, int across, int order)
            {
                _across = across;
                _parts = new SpriteRenderer[across * across];
                _at = new Vector3[across * across];
                float half = (across - 1) / 2f, wide = UltimateArt.ChunkSize / Sprites.PixelsPerUnit;
                for (int i = 0; i < _parts.Length; i++)
                {
                    _parts[i] = Renderer(view._root.transform, name, null, Color.clear);
                    _parts[i].sortingOrder = order;
                    _at[i] = new Vector3((i % across - half) * wide, (half - i / across) * wide, 0);
                }
            }

            public void Show(Vector3 middle, System.Func<int, int, Sprite> picture, float alpha)
            {
                for (int i = 0; i < _parts.Length; i++)
                {
                    _parts[i].enabled = alpha > 0;
                    if (alpha <= 0) continue;
                    _parts[i].sprite = picture(i % _across, i / _across);
                    _parts[i].color = new Color(1, 1, 1, alpha);
                    _parts[i].transform.localPosition = middle + _at[i];
                }
            }
        }

        // What both places have: the ground, nothing beyond it, and sand running round and down over it.
        abstract class SandPlace : UltimateScene
        {
            // Everything of the ground lies under the light of the arena's edge and the marks.
            protected const int Low = GroundOrder - 1;
            // Up to here it is painted, beyond it only its darkest colour.
            const float Painted = 19.6f;
            const float Rim = 13.5f, Mouth = 1.2f;

            struct Grain
            {
                public SpriteRenderer Renderer;
                public float Far, Angle, Pace;
            }

            SandLayer _ground;
            readonly SpriteRenderer[] _beyond = new SpriteRenderer[4];
            readonly Grain[] _grains;
            float _over = -1;

            protected SandPlace(WorldView view, string attack, int grains) : base(view, AntlionId, attack) => _grains = new Grain[grains];

            // Which act it is in (0 to 2), told by the marks seen.
            protected int Act { get; private set; }
            // Of its closing, 0 to 1; less than nothing until it is over.
            protected float Closing => _over < 0 ? -1 : Mathf.Clamp01((Time.time - _over) / CloseSeconds);

            protected abstract float CloseSeconds { get; }
            protected abstract Rgba Beyond { get; }
            protected abstract Color Dust { get; }
            // Tiles a second the sand runs towards the middle; less than nothing out of it.
            protected abstract float Flow { get; }
            protected abstract Sprite Floor(int x, int y, int act);
            // The act a mark of this beat belongs to, or -1 when it tells nothing.
            protected abstract int ActOf(string beat);
            protected abstract void Closes();
            protected virtual void Sees(string beat) { }
            protected virtual void Lays(float strength) { }
            protected virtual void Turns(int act) { }

            protected override void Begins() => (_over, Act) = (-1, 0);

            // The place closes on its last blow: no wave of the usual kind over that.
            public override bool Own(BossBeat beat) => Last(beat);

            protected sealed override void Ends(bool whole)
            {
                if (!whole) return;
                _over = Time.time;
                Closes();
            }

            protected sealed override void Moves(float strength)
            {
                if (_ground == null)
                {
                    if (strength <= 0) return;
                    Builds();
                }
                if (strength > 0 && _over < 0) Watches();
                for (int i = 0; i < _beyond.Length; i++)
                {
                    var far = Beyond;
                    var way = i == 0 ? Vector3.up : i == 1 ? Vector3.down : i == 2 ? Vector3.left : Vector3.right;
                    _beyond[i].enabled = strength > 0;
                    _beyond[i].transform.localPosition = Middle + way * (Painted + 20);
                    _beyond[i].color = new Color(far.R / 255f, far.G / 255f, far.B / 255f, strength);
                }
                // Its closing is seen whole before the place goes.
                if (_over >= 0) strength = Mathf.Clamp01(strength * 2.6f);
                _ground.Show(Middle, (x, y) => Floor(x, y, Act), strength);
                Lays(strength);
                Slides(strength);
            }

            void Builds()
            {
                _ground = new SandLayer(View, Attack + " ground", 5, Low);
                for (int i = 0; i < _beyond.Length; i++)
                {
                    _beyond[i] = Renderer(View._root.transform, Attack + " beyond", Shapes.Square, Color.clear);
                    _beyond[i].sortingOrder = RoundOrder;
                    _beyond[i].transform.localScale = i < 2 ? new Vector3(100, 40, 1) : new Vector3(40, 2 * Painted, 1);
                }
                for (int i = 0; i < _grains.Length; i++)
                {
                    int kind = i & 1;
                    var renderer = Renderer(View._root.transform, Attack + " grain", Sprites.Centered($"fx/grain/False/{kind}", () => ForceArt.Grain(false, kind)), Color.clear);
                    renderer.sortingOrder = Low + 3;
                    _grains[i] = new Grain { Renderer = renderer, Far = Mathf.Lerp(Mouth, Rim, (i + 0.5f) / _grains.Length), Angle = i * 2.39996f, Pace = 0.75f + 0.5f * ((i * 7) % 10) / 9f };
                }
            }

            void Watches()
            {
                foreach (var view in View._client.Hazards())
                {
                    var hazard = view.State;
                    if (hazard.Beat == 0 || View.SceneOf(hazard) != this || !(View.BeatOf(hazard) is BossBeat beat)) continue;
                    Sees(beat.Id);
                    int act = ActOf(beat.Id);
                    if (act <= Act) continue;
                    Act = act;
                    Turns(act);
                    // The floor gives another jerk.
                    if (Settings.ScreenShake) View._shake = Mathf.Max(View._shake, 0.24f);
                    View.Hear(Sound.AntlionSlump, Middle, 0.8f);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * Mathf.PI / 3 + act;
                        View.Chips(Middle + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 7, Vector3.up, FxRamp.Dust, 3, 18, 150);
                    }
                }
            }

            // Round and down the slope, quicker the nearer they come; or up and out of it.
            void Slides(float strength)
            {
                bool on = strength > 0 && Feel.Bits && !Settings.ReduceMotion && _over < 0;
                float flow = Flow;
                for (int i = 0; i < _grains.Length; i++)
                {
                    ref var grain = ref _grains[i];
                    grain.Renderer.enabled = on;
                    if (!on) continue;
                    float go = flow * grain.Pace * (0.7f + 3 / Mathf.Max(2, grain.Far)), round = Mathf.Abs(go) * 0.9f * View._sandSide / Mathf.Max(1.5f, grain.Far);
                    grain.Far -= go * Time.deltaTime;
                    grain.Angle += round * Time.deltaTime;
                    if (grain.Far < Mouth) grain.Far += Rim - Mouth;
                    else if (grain.Far > Rim) grain.Far -= Rim - Mouth;
                    var out_ = new Vector3(Mathf.Cos(grain.Angle), Mathf.Sin(grain.Angle), 0);
                    var way = new Vector3(-out_.y, out_.x, 0) * (round * grain.Far) - out_ * go;
                    var at = Middle + out_ * grain.Far;
                    grain.Renderer.transform.localPosition = new Vector3(Mathf.Round(at.x * Ppu) / Ppu, Mathf.Round(at.y * Ppu) / Ppu, 0);
                    grain.Renderer.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
                    var color = Dust;
                    // Let in at the rim and gone in the deep.
                    color.a *= strength * Mathf.Clamp01((Rim - grain.Far) * 0.8f) * Mathf.Clamp01((grain.Far - Mouth) * 0.8f);
                    grain.Renderer.color = color;
                }
            }
        }

        // 삼키기: a sea of sand at dusk that tips into a funnel, further act by act; at the last its flow turns over, and
        // when that is done the pit lies filled.
        sealed class SandSea : SandPlace
        {
            SandLayer _filled;
            bool _spat;

            public SandSea(WorldView view) : base(view, "swallow", 44) { }

            public override Color Edge => new Color(1, 0.7f, 0.36f);
            public override bool Last(BossBeat beat) => beat.Id == "gush2";
            protected override float CloseSeconds => 0.42f;
            protected override Rgba Beyond => AntlionDuskArt.Beyond;
            protected override Color Dust => new Color(1, 0.8f, 0.5f, 0.85f);
            protected override float Flow => _spat ? -5.2f : 2.6f + 1.1f * Act;

            // Sand over the whole picture that runs down off it, the name left standing.
            protected override NameCut Cut => new NameCut
            {
                Key = "antlionswallow", Style = LetterStyle.Brush, MarginX = 26, MarginY = 16, Picture = AntlionDuskArt.Name, Comes = new[] { 0, 0.12f, 0.22f, 0.32f, 0.44f },
                Back = new Color(0.14f, 0.08f, 0.2f, 0.95f), Line = new Color(0.95f, 0.62f, 0.3f), Streak = new Color(0.86f, 0.52f, 0.28f, 0.34f), StreakToo = new Color(0.5f, 0.28f, 0.36f, 0.4f),
                Drift = 0, Sounds = Sound.AntlionSlide, SoundsAt = 1,
            };

            protected override Sprite Floor(int x, int y, int act) => Sprites.Centered($"fx/antliondusk/{x}{y}/{act}", () => AntlionDuskArt.Floor(x, y, act));
            static Sprite Filled(int x, int y, int step) => Sprites.Centered($"fx/antlionfill/{x}{y}/{step}", () => AntlionDuskArt.Filled(x, y, step));

            protected override void Plan()
            {
                for (int act = 0; act < AntlionDuskArt.Tilts; act++)
                    for (int i = 0; i < AntlionDuskArt.Across * AntlionDuskArt.Across; i++)
                    {
                        int x = i % AntlionDuskArt.Across, y = i / AntlionDuskArt.Across, tilt = act;
                        Ready(() => Floor(x, y, tilt));
                    }
                for (int k = 1; k <= AntlionDuskArt.Fills; k++)
                    for (int i = 0; i < AntlionDuskArt.FillAcross * AntlionDuskArt.FillAcross; i++)
                    {
                        int x = i % AntlionDuskArt.FillAcross, y = i / AntlionDuskArt.FillAcross, step = k;
                        Ready(() => Filled(x, y, step));
                    }
            }

            protected override void Begins()
            {
                base.Begins();
                _spat = false;
            }

            protected override int ActOf(string beat) => beat == "tongue2" ? 1 : beat == "tongue3" ? 2 : -1;

            protected override void Sees(string beat)
            {
                if (beat != "gush" || _spat) return;
                // It turns over: everything runs the other way from here.
                _spat = true;
                View._sandSide = -View._sandSide;
                View.Hear(Sound.AntlionSlide, Middle);
                if (Settings.ScreenShake) View._shake = Mathf.Max(View._shake, 0.3f);
            }

            // The one strong stroke of it: all from the edge of the screen in to the middle.
            protected override void Closes()
            {
                View.Hear(Sound.AntlionSlump, Middle);
                View.AddBossFx(BossFx.AntlionImplode, Middle, new BossContext { Ramp = FxRamp.Sand, Size = 230 });
            }

            protected override void Lays(float strength)
            {
                // Its courses round what is seen, one more in each act.
                if (strength > 0 && Closing < 0) View._bossDraws.Add((BossFx.AntlionBrink, new BossContext { Ramp = FxRamp.Sand, Size = 206, Count = Act, Progress = strength, Seed = 5 }, Middle));
                bool on = strength > 0 && Closing >= 0;
                if (_filled == null)
                {
                    if (!on) return;
                    _filled = new SandLayer(View, "swallow filled", AntlionDuskArt.FillAcross, Low + 1);
                }
                int step = Mathf.Clamp(Mathf.CeilToInt(Closing * AntlionDuskArt.Fills), 1, AntlionDuskArt.Fills);
                _filled.Show(Middle, (x, y) => Filled(x, y, step), on ? strength : 0);
            }
        }

        // 개미지옥의 입: the bottom of the pit, a round sky with teeth about it far up; smaller act by act, and the teeth
        // open wide at the end. Where the sand gave way it stays a hole a while.
        sealed class WellBottom : SandPlace
        {
            const float HoleSeconds = 2.2f;
            SandLayer _sky;
            readonly SpriteRenderer[] _holes = new SpriteRenderer[14];
            readonly float[] _fell = new float[14];
            int _nextHole;

            public WellBottom(WorldView view) : base(view, "maw", 30) { }

            public override Color Edge => new Color(0.55f, 0.72f, 0.82f);
            public override bool Last(BossBeat beat) => beat.Id == "gulp";
            // The teeth and the mouth land together.
            public override bool Own(BossBeat beat) => beat.Id == "jaw" || Last(beat);
            protected override float CloseSeconds => 0.46f;
            protected override Rgba Beyond => AntlionWellArt.Beyond;
            protected override Color Dust => new Color(0.72f, 0.56f, 0.42f, 0.7f);
            protected override float Flow => 2 + 0.9f * Act;

            // The letters turning in with the sand and standing up out of it.
            protected override NameCut Cut => new NameCut
            {
                Key = "antlionmaw", Style = LetterStyle.Heavy, MarginX = 18, MarginY = 16, Picture = AntlionWellArt.Name, Comes = new[] { 0, 0.09f, 0.18f, 0.27f, 0.36f, 0.46f },
                Back = new Color(0.17f, 0.11f, 0.12f, 0.96f), Line = new Color(0.52f, 0.72f, 0.82f), Streak = new Color(0.66f, 0.47f, 0.3f, 0.32f), StreakToo = new Color(0.4f, 0.55f, 0.64f, 0.26f),
                Drift = 0, Sounds = Sound.AntlionShears, SoundsAt = 5,
            };

            protected override Sprite Floor(int x, int y, int act) => Sprites.Centered($"fx/antlionwell/{x}{y}", () => AntlionWellArt.Floor(x, y));
            static Sprite Sky(int x, int y, int step) => Sprites.Centered($"fx/antlionsky/{x}{y}/{step}", () => AntlionWellArt.Sky(x, y, step));
            static Sprite Hole(int kind) => Sprites.Centered($"fx/antlionhole/{kind}", () => AntlionWellArt.Hole(kind));

            protected override void Plan()
            {
                for (int i = 0; i < AntlionWellArt.Across * AntlionWellArt.Across; i++)
                {
                    int x = i % AntlionWellArt.Across, y = i / AntlionWellArt.Across;
                    Ready(() => Floor(x, y, 0));
                }
                for (int k = 0; k < AntlionWellArt.Skies + AntlionWellArt.Opens; k++)
                    for (int i = 0; i < AntlionWellArt.SkyAcross * AntlionWellArt.SkyAcross; i++)
                    {
                        int x = i % AntlionWellArt.SkyAcross, y = i / AntlionWellArt.SkyAcross, step = k;
                        Ready(() => Sky(x, y, step));
                    }
                for (int k = 0; k < 3; k++)
                {
                    int kind = k;
                    Ready(() => Hole(kind));
                }
            }

            protected override void Begins()
            {
                base.Begins();
                for (int i = 0; i < _fell.Length; i++) _fell[i] = -100;
            }

            protected override int ActOf(string beat) => beat == "coil2" ? 1 : beat == "ripple" ? 2 : -1;

            protected override void Closes()
            {
                View.Hear(Sound.AntlionShears, Middle);
                View.AddBossFx(BossFx.AntlionTeeth, Middle, new BossContext { Ramp = FxRamp.Sand, Size = SkyFar(2) });
            }

            // How far out the teeth stand in an act (AntlionWellArt's sky), in pixels.
            static float SkyFar(int act) => act == 0 ? 92 : act == 1 ? 78 : 64;

            // The teeth come in a row: light round the mouth, and only then.
            protected override void Turns(int act) => View.AddBossFx(BossFx.AntlionGleam, Middle, new BossContext { Ramp = FxRamp.Sand, Size = SkyFar(act) });

            // Where someone had stood, there is nothing now.
            public void GivesWay(Vector3 at)
            {
                if (_holes[_nextHole] == null)
                {
                    _holes[_nextHole] = Renderer(View._root.transform, "maw hole", null, Color.clear);
                    _holes[_nextHole].sortingOrder = Low + 2;
                }
                _holes[_nextHole].sprite = Hole(_nextHole % 3);
                _holes[_nextHole].transform.localPosition = at;
                _fell[_nextHole] = Time.time;
                _nextHole = (_nextHole + 1) % _holes.Length;
            }

            protected override void Lays(float strength)
            {
                _sky ??= new SandLayer(View, "maw sky", AntlionWellArt.SkyAcross, Low + 1);
                int step = Closing < 0 ? Act : AntlionWellArt.Skies - 1 + Mathf.Clamp(Mathf.CeilToInt(Closing * AntlionWellArt.Opens), 1, AntlionWellArt.Opens);
                _sky.Show(Middle, (x, y) => Sky(x, y, step), strength);
                for (int i = 0; i < _holes.Length; i++)
                {
                    if (_holes[i] == null) continue;
                    float left = Mathf.Clamp01((HoleSeconds - (Time.time - _fell[i])) * 1.6f) * strength * (Closing < 0 ? 1 : 1 - Closing);
                    _holes[i].enabled = left > 0;
                    _holes[i].color = new Color(1, 1, 1, left);
                }
            }
        }
    }
}
