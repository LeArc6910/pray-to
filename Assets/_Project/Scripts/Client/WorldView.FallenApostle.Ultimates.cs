using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The black-winged apostle's two finishers (Docs/Bosses.md 하늘에서 지는 날개, 이름 없는 심판; what every finisher's
    // place does alike is WorldView.Ultimate.cs, the rules World.FallenApostle.Ultimates.cs, their beats
    // WorldView.FallenApostle.Beats.cs, their light and shade WorldView.FallenApostle.Light.cs). ----
    sealed partial class WorldView
    {
        partial void FallenApostleUltimates(UltimateBook book)
        {
            book.Add(new ApostleCathedral(this));
            book.Add(new ApostleWhiteout(this));
        }

        // How near the next light of its attack is to falling: 0 with none on its way, 1 as it falls.
        float ApostleLightComing()
        {
            float most = 0;
            foreach (var view in _client.Hazards())
            {
                var mark = view.State;
                if (mark.Warning == AttackWarning.Safe || BlowOf(mark).Boss != ApostleId || !(BeatOf(mark) is BossBeat beat)) continue;
                if (FallenApostleArt.Glares(beat.Id) || beat.Id.StartsWith("judge")) most = Mathf.Max(most, view.Progress);
            }
            return most;
        }

        // When the last light of its finishers fell, for the room to answer it.
        float _apostleShone = -100;

        // The nave with no roof: black feathers come down like snow the whole time and lie where they fell, and the light of
        // the rose window on the floor brightens as the lamp gathers. At the end every one of them goes back up. None of these
        // stands: a feather that stands is one that shades.
        sealed class ApostleCathedral : UltimateScene
        {
            const int Many = 96;
            const float SnowFor = 9.6f, FallsFor = 1.7f, High = 6.5f, LiftsFor = 1.25f;

            readonly List<SpriteRenderer> _snow = new List<SpriteRenderer>();
            SpriteRenderer _rose;
            float _began = -100, _lifted = -100, _glow;

            public ApostleCathedral(WorldView view) : base(view, ApostleId, "fallen_rain") { }

            public override Color Edge => new Color(0.55f, 0.5f, 0.8f);
            public override int Song => 1;
            public override bool Last(BossBeat beat) => beat.Id == "fall2";
            protected override float Half => 11;

            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "apostlefeathers", Style = LetterStyle.Serif, MarginX = 26, MarginY = 22, Picture = FallenApostleArt.FeatherName, Comes = FallenApostleArt.FeatherNameComes,
                Back = new Color(0.78f, 0.80f, 0.90f, 0.94f), Line = new Color(0.17f, 0.12f, 0.3f), Streak = new Color(0.3f, 0.22f, 0.46f, 0.14f), StreakToo = new Color(1, 1, 1, 0.3f),
                Drift = 0.4f, Sounds = Sound.ApostleWing, SoundsAt = 0,
            };

            static Sprite Rose() => Sprites.Centered("fx/apostlenave/rose", FallenApostleArt.Rose);

            protected override void Plan()
            {
                Piece("apostlenave under", () => Shapes.Square, Vector3.zero, GroundOrder, tint: new Color(0.05f, 0.046f, 0.086f), scale: new Vector3(32, 32, 1));
                Ground("apostlenave", (x, y, _) => FallenApostleArt.Nave(x, y));
                Round("apostlenave", new Color(0.035f, 0.03f, 0.063f), 1);
                Ready(Rose);
            }

            protected override void Begins() => (_began, _lifted, _glow) = (Time.time, -100, 0);

            protected override void Ends(bool whole)
            {
                if (!whole) return;
                _lifted = Time.time;
                // What its blows left on the floor goes with them: nothing lies there once they are up.
                foreach (var scar in View._scars) scar.Life = Mathf.Min(scar.Life, scar.Age + LiftsFor);
                View.Hear(Sound.ApostleWing, Middle, 0.9f);
            }

            protected override void Moves(float strength)
            {
                bool lifting = Time.time - _lifted < LiftsFor + 0.4f;
                if (_rose == null)
                {
                    _rose = Renderer(View._root.transform, "The rose window's light", Rose(), Color.clear);
                    _rose.sortingOrder = GroundOrder + 1;
                }
                _glow = Mathf.MoveTowards(_glow, View.ApostleLightComing(), 3 * Time.deltaTime);
                _rose.enabled = strength > 0;
                _rose.transform.localPosition = Middle;
                _rose.color = new Color(1, 1, 1, strength * (0.26f + 0.3f * _glow));

                int many = Settings.ReduceMotion ? Many / 3 : Many;
                bool on = strength > 0 || lifting;
                for (int i = 0; i < _snow.Count || on && i < many; i++)
                {
                    if (!on || i >= many)
                    {
                        _snow[i].enabled = false;
                        continue;
                    }
                    Drift(i, View.Part(_snow, i, 19300), strength, lifting);
                }
            }

            // One of them: swaying down, lying, and drawn back up at the end.
            void Drift(int i, SpriteRenderer one, float strength, bool lifting)
            {
                float a = PixelNoise.Value(i, 1, 841), b = PixelNoise.Value(i, 2, 841), c = PixelNoise.Value(i, 3, 841), d = PixelNoise.Value(i, 4, 841);
                // The first of them are in the air already as the place comes up.
                float since = Time.time - _began - (SnowFor * i / Many - 0.6f), u = since / FallsFor;
                if (u <= 0)
                {
                    one.enabled = false;
                    return;
                }
                float far = 10.4f * Mathf.Sqrt(a), turn = 2 * Mathf.PI * b;
                var rests = Middle + new Vector3(far * Mathf.Cos(turn), far * Mathf.Sin(turn), 0);
                float lies = (c - 0.5f) * 70 + (d < 0.5f ? 0 : 180);
                one.sprite = PlumeSprite((lifting ? 13 : 9) + 2 * (i % 3), false);
                float up = lifting ? Mathf.Clamp01((Time.time - _lifted - 0.35f * d) / LiftsFor) : 0;
                float left = 1 - Mathf.Clamp01(u), sway = Settings.ReduceMotion ? 0 : Mathf.Sin(since * 4.2f + 6 * d) * 0.55f;
                var at = rests + new Vector3(sway * left, High * left, 0);
                one.transform.localRotation = Quaternion.Euler(0, 0, lies + sway * left * 55 + up * 80 * (c - 0.5f));
                if (up > 0) at += new Vector3(Mathf.Sin(up * 5 + 6 * c) * 0.5f, 9 * up * up, 0);
                one.transform.localPosition = at;
                one.sortingOrder = u < 1 || up > 0 ? 19300 : GroundOrder + 2;
                float seen = u < 1 ? Mathf.Clamp01(u * 5) : 0.75f;
                one.color = new Color(1, 1, 1, lifting ? Mathf.Max(seen, up > 0 ? 0.95f : 0) * (1 - Mathf.Clamp01((up - 0.6f) / 0.4f)) : seen * strength);
            }
        }

        // The room of light: nothing in it but shadows. It dims as the lamp draws its light in and is blown out white as it is
        // let go; the lamps that do not burn throw thin grey shadows that shade nobody. At the end the white is drawn in from
        // its edge to the middle, and the colours of the court come back behind it.
        sealed class ApostleWhiteout : UltimateScene
        {
            const float DrawnIn = 0.6f;

            readonly List<SpriteRenderer> _floor = new List<SpriteRenderer>(), _rim = new List<SpriteRenderer>(), _posts = new List<SpriteRenderer>();
            SpriteRenderer _disc;
            float _drawn = -100, _bright = 1;

            public ApostleWhiteout(WorldView view) : base(view, ApostleId, "nameless_judgment") { }

            public override Color Edge => new Color(0.32f, 0.2f, 0.52f);
            public override float Dark => 0;
            public override int Song => 2;
            public override bool Last(BossBeat beat) => beat.Id == "judge5b";
            protected override float Half => 11.4f;

            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "apostleshadow", Style = LetterStyle.Serif, MarginX = 30, MarginY = 20, Picture = FallenApostleArt.ShadowName, Comes = FallenApostleArt.ShadowNameComes,
                Band = false, High = 0.32f, Up = 0.56f, Drift = 0, Sounds = Sound.ApostleShade, SoundsAt = 3,
            };

            static Sprite Room(int x, int y) => Sprites.Centered($"fx/apostleroom/{x}{y}", () => FallenApostleArt.Whiteout(x, y));
            static Sprite Disc() => Sprites.Centered("fx/apostleroom/disc", FallenApostleArt.RoundGlare);

            protected override void Plan()
            {
                for (int i = 0; i < UltimateArt.Chunks * UltimateArt.Chunks; i++)
                {
                    int at = i;
                    Ready(() => Room(at % UltimateArt.Chunks, at / UltimateArt.Chunks));
                }
                Ready(Disc);
            }

            protected override void Begins()
            {
                (_drawn, _bright, View._apostleShone) = (-100, 1, -100);
                foreach (var scar in View._scars) Free(scar.Layer);
                View._scars.Clear();
            }

            protected override void Ends(bool whole)
            {
                if (!whole) return;
                _drawn = Time.time;
                View.Hear(Sound.ApostleSnuff, Middle, 0.8f);
            }

            protected override void Moves(float strength)
            {
                bool drawing = Time.time - _drawn < DrawnIn;
                float seen = _drawn > 0 ? 0 : strength;
                float coming = View.ApostleLightComing(), shone = Mathf.Clamp01(1 - (Time.time - View._apostleShone) / 0.45f);
                float to = Settings.ReduceMotion ? 0.84f : Mathf.Lerp(0.88f, 0.7f, coming);
                _bright = shone > 0 && !Settings.ReduceMotion ? Mathf.Lerp(to, 1, shone) : Mathf.MoveTowards(_bright, to, 2 * Time.deltaTime);
                var light = Color.Lerp(new Color(0.42f, 0.4f, 0.54f), Color.white, _bright);
                light.a = seen;
                for (int i = 0; i < UltimateArt.Chunks * UltimateArt.Chunks; i++)
                {
                    int x = i % UltimateArt.Chunks, y = i / UltimateArt.Chunks;
                    var part = View.Part(_floor, i, GroundOrder);
                    part.enabled = seen > 0;
                    if (seen <= 0) continue;
                    part.sprite = Room(x, y);
                    part.transform.localPosition = Middle + new Vector3((x - 1) * ChunkTiles, (1 - y) * ChunkTiles, 0);
                    part.color = light;
                }
                Rim(light);
                Posts(seen);
                if (_disc == null)
                {
                    _disc = Renderer(View._root.transform, "The light drawn in", Disc(), Color.clear);
                    _disc.sortingOrder = GroundOrder + 1;
                }
                _disc.enabled = drawing;
                if (!drawing) return;
                float u = (Time.time - _drawn) / DrawnIn, wide = 1 - u * u;
                _disc.transform.localPosition = Middle;
                _disc.transform.localScale = Vector3.one * Mathf.Max(0.01f, 26f * Ppu / FallenApostleArt.GlareSize * wide);
                _disc.color = Color.white;
            }

            // White past the floor's edge as well, as bright as the floor is: the frame's own surround keeps one tone.
            void Rim(Color light)
            {
                int n = 0;
                for (int side = 0; side < 4; side++)
                {
                    var outward = side == 0 ? Vector3.up : side == 1 ? Vector3.left : side == 2 ? Vector3.down : Vector3.right;
                    for (int k = 0; k <= UltimateArt.Chunks; k++)
                    {
                        var part = View.Part(_rim, n++, RoundOrder);
                        part.enabled = light.a > 0;
                        if (light.a <= 0) continue;
                        bool shore = k < UltimateArt.Chunks;
                        part.sprite = shore ? Sprites.Centered("fx/ultimate/shore", UltimateArt.Shore) : Shapes.Square;
                        part.transform.localPosition = Middle + (shore ? outward * (Half + ShoreTiles / 2) + new Vector3(outward.y, -outward.x, 0) * ((k - 1) * ChunkTiles) : outward * (Half + ShoreTiles + 20));
                        part.transform.localRotation = Quaternion.Euler(0, 0, shore ? side * 90 : 0);
                        part.transform.localScale = shore ? Vector3.one : outward.x != 0 ? new Vector3(40, 2 * (Half + ShoreTiles), 1) : new Vector3(100, 40, 1);
                        part.color = light;
                    }
                }
            }

            // The dead lamps' shadows, away from the ones that burn.
            void Posts(float seen)
            {
                int n = 0;
                if (seen > 0)
                    foreach (var prop in View._client.Props())
                    {
                        if (prop.Kind != PropKind.Lamp || prop.Lit) continue;
                        foreach (var lamp in View._apostleLit)
                        {
                            var at = At3(prop.Position);
                            var way = (at - lamp).normalized;
                            var part = View.Part(_posts, n++, GroundOrder + 1);
                            part.sprite = Sprites.Centered("fx/apostleroom/post", FallenApostleArt.PostShade);
                            part.transform.localPosition = at + way * (FallenApostleArt.PostShadeLength / 2f / Ppu);
                            part.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
                            part.color = new Color(1, 1, 1, seen);
                        }
                    }
                for (int i = n; i < _posts.Count; i++) _posts[i].enabled = false;
            }
        }
    }
}
