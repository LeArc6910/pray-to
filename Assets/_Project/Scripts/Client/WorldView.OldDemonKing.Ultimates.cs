using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The old demon king's two finishers (Docs/Bosses.md 거울 왕관, 새벽이 오면; what every finisher's place does alike
    // is WorldView.Ultimate.cs, the rules World.OldDemonKing.Ultimates.cs). ----
    sealed partial class WorldView
    {
        partial void OldDemonKingUltimates(UltimateBook book)
        {
            book.Add(new DemonMirrorThrone(this));
            book.Add(new DemonDaybreak(this));
        }

        // When a finisher of his was got through to its end, and he is broken by it; how many of the dawn's nights are over.
        float _demonBroke = -100;
        int _demonNightsFell;
        // Since when his hands came down for the last of a finisher's beats.
        float _demonStruck = -100;

        void DemonStrikesAgain()
        {
            if (Time.time - _demonStruck > 0.7f) _demonStruck = Time.time;
        }

        // What was burnt into the hall before lies under the new floor, not on it.
        void ClearDemonFloor()
        {
            foreach (var scar in _scars) Free(scar.Layer);
            _scars.Clear();
        }

        // Many blows on one floor: each keeps its mark a beat only, or the floor could not be read.
        void HurryDemonScars()
        {
            foreach (var scar in _scars) scar.Life = Mathf.Min(scar.Life, 0.8f);
        }

        bool IsDemonNight(HazardState hazard) =>
            hazard.Shape == HazardShape.Circle && hazard.Warning != AttackWarning.Safe && hazard.Size > World.DreamHalf && BlowOf(hazard) == (DemonKingId, "dawn") && BeatOf(hazard) == null;

        SpriteRenderer _nightfall;
        Texture2D _nightfallPage;
        byte[] _nightfallBytes;
        int _nightfallShown = -1;

        // The warning of a night: the dark draws in from past the walls on the lantern's light and is at its edge when the
        // night falls. Falling, it is black but for that light, for a moment.
        void DrawNightfall(float strength)
        {
            float progress = -1;
            int first = int.MaxValue;
            var middle = Vector3.zero;
            if (strength > 0 && _demonLampAt != null)
                foreach (var view in _client.Hazards())
                {
                    if (view.State.Id >= first || !IsDemonNight(view.State)) continue;
                    (first, progress, middle) = (view.State.Id, HeldProgress(view.State, view.Progress), new Vector3(view.State.Position.X, view.State.Position.Y, 0));
                }
            // Its later waves come right behind the first: by then it is all dark.
            float fell = _demonNightFell < 0 ? 9 : Time.time - _demonNightFell;
            const float Black = 0.5f;
            if (_nightfall != null) _nightfall.enabled = progress >= 0 || strength > 0 && fell < Black;
            if (progress < 0 && !(fell < Black && _nightfall != null)) return;
            const int side = OldDemonKingArt.NightSide;
            if (_nightfall == null)
            {
                _nightfallPage = Sprites.Page(side, side);
                _nightfallBytes = new byte[side * side * 4];
                _nightfall = Renderer(_root.transform, "Nightfall", Sprites.OfPage(_nightfallPage), Color.white);
                _nightfall.sortingOrder = DarkOrder + 10;
                _nightfallShown = -1;
            }
            if (progress >= 0) _nightfall.transform.localPosition = middle;
            if (!(_demonLampAt is Vec2 lamp)) return;
            int step = Mathf.Clamp(Mathf.FloorToInt(progress * 40), 0, 40), black = fell < Black ? 1 + Mathf.FloorToInt(fell / Black * 8) : 0;
            bool blink = progress > HazardArt.BlinkFrom && (Settings.ReduceMotion || (int)(Time.time * 25) % 2 == 0);
            var from = _nightfall.transform.localPosition;
            int x = Mathf.RoundToInt((lamp.X - from.x) * Ppu), y = Mathf.RoundToInt((lamp.Y - from.y) * Ppu);
            int shown = step | black << 6 | (blink ? 1024 : 0) | (_demonNightsFell & 3) << 11 | ((x * 31 + y) & 0xFFFF) << 13;
            if (shown == _nightfallShown) return;
            _nightfallShown = shown;
            OldDemonKingArt.Nightfall(_nightfallBytes, x, y, _demonLampLit * Ppu, step / 40f, blink, _demonNightsFell, black == 0 ? 0 : 1 - (black - 1) / 8f);
            _nightfallPage.LoadRawTextureData(_nightfallBytes);
            _nightfallPage.Apply(false, false);
        }

        // The floors of both: four by four pictures over the whole hall, and over them what of it has gone (his phase's).
        abstract class DemonPlace : UltimateScene
        {
            protected const float Chunk = OldDemonKingArt.PlaceChunk / 16f;
            const int Sides = OldDemonKingArt.PlaceSides;
            readonly List<SpriteRenderer> _holes = new List<SpriteRenderer>();
            readonly bool _hill;

            protected DemonPlace(WorldView view, string attack, bool hill) : base(view, DemonKingId, attack) => _hill = hill;

            protected override float Half => World.DreamHalf;

            protected static Vector3 ChunkAt(int i) => new Vector3((i % Sides - (Sides - 1) / 2f) * Chunk, ((Sides - 1) / 2f - i / Sides) * Chunk, 0);
            protected const int ChunkCount = Sides * Sides;

            static Sprite HoleOf(bool hill, int phase, int i) => Sprites.Centered($"fx/demonplace/{hill}/{phase}/{i}", () => OldDemonKingArt.PlaceHoles(hill, phase, i % Sides, i / Sides));

            protected void ReadyHoles(int phase)
            {
                for (int i = 0; i < ChunkCount; i++)
                {
                    int k = i;
                    Ready(() => HoleOf(_hill, phase, k));
                }
            }

            // As the hall itself is broken (LayDream), so that nobody falls where there is floor to be seen.
            protected void DrawHoles(float strength, Color tint)
            {
                int phase = View._dreamLook;
                for (int i = 0; i < ChunkCount; i++)
                {
                    var part = View.Part(_holes, i, GroundOrder + 2);
                    part.enabled = strength > 0 && phase >= 2;
                    if (!part.enabled) continue;
                    part.sprite = HoleOf(_hill, phase, i);
                    part.transform.localPosition = Middle + ChunkAt(i);
                    part.color = new Color(tint.r, tint.g, tint.b, strength);
                }
            }
        }

        // The throne in the broken mirror: the floor is the glass, the hall hangs upside down in every piece of it another
        // way, and everyone's likeness walks across from them, where the crown falls a second time. At the end the mirrors
        // round it break and come down.
        sealed class DemonMirrorThrone : DemonPlace
        {
            const int Mirrors = 8, Bits = 44;
            const float MirrorsAt = 14.6f;

            readonly List<SpriteRenderer> _mirrors = new List<SpriteRenderer>(), _bits = new List<SpriteRenderer>(), _likeness = new List<SpriteRenderer>();
            float _gone = -100;

            public DemonMirrorThrone(WorldView view) : base(view, "mirror_crown", false) { }

            public override Color Edge => new Color(0.76f, 0.72f, 1);
            public override int Song => 1;
            public override bool Last(BossBeat beat) => beat.Id == "close";

            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "demonmirror", Style = LetterStyle.Serif, MarginX = 30, MarginY = 22, Picture = OldDemonKingArt.CrownName,
                Comes = new[] { 0, 0.09f, 0.17f, 0.24f, 0.30f, 0.36f }, Band = false, High = 0.36f, Up = 0.55f, Drift = 0, Sounds = Sound.DemonMirror, SoundsAt = 4,
            };

            static Sprite Glass(int which, int broken) => Sprites.Get($"fx/demonmirror/stands{which}{broken}", () => OldDemonKingArt.Mirror(which, broken), new Vector2(0.5f, 0));
            static Sprite Bit(int kind) => Sprites.Centered($"fx/demonmirror/bit{kind}", () => OldDemonKingArt.GlassBit(kind));

            protected override void Plan()
            {
                var under = new Color(0.047f, 0.035f, 0.094f);
                Piece("demonmirror under", () => Shapes.Square, Vector3.zero, GroundOrder - 1, tint: under, scale: new Vector3(44, 44, 1));
                for (int i = 0; i < ChunkCount; i++)
                {
                    int k = i;
                    Piece("demonmirror ground", () => Sprites.Centered($"fx/demonmirror/{k}", () => OldDemonKingArt.MirrorFloor(k % OldDemonKingArt.PlaceSides, k / OldDemonKingArt.PlaceSides)), ChunkAt(k), GroundOrder);
                }
                Round("demonmirror", under, 1);
                ReadyHoles(2);
                ReadyHoles(3);
                for (int i = 0; i < 6; i++)
                {
                    int which = i;
                    Ready(() => Glass(which % 3, which < 3 ? 0 : 2));
                }
                for (int i = 0; i < OldDemonKingArt.GlassKinds; i++)
                {
                    int kind = i;
                    Ready(() => Bit(kind));
                }
            }

            protected override void Begins()
            {
                View.ClearDemonFloor();
                _gone = -100;
            }

            protected override void Ends(bool whole)
            {
                if (!whole) return;
                _gone = View._demonBroke = Time.time;
                View.Shockwave(Middle, World.DreamHalf, DemonPale, bold: true);
                View.Hear(Sound.DemonMirror, Middle, 1);
                View.Later(0.12f, () => View.Hear(Sound.DemonMirror, Middle, 0.7f));
                for (int i = 0; i < Mirrors; i++) View.Chips(Middle + WayOf(MirrorWay(i)) * (MirrorsAt - 1.4f) + new Vector3(0, 1.4f, 0), -WayOf(MirrorWay(i)), FxRamp.Violet, 5, 26, 90);
            }

            static float MirrorWay(int i) => 22.5f + i * 45;

            protected override void Moves(float strength)
            {
                float fell = Time.time - _gone;
                if (strength > 0) View.HurryDemonScars();
                DrawHoles(strength, Color.white);
                for (int i = 0; i < Mirrors; i++)
                {
                    var at = Middle + WayOf(MirrorWay(i)) * MirrorsAt;
                    var part = View.Part(_mirrors, i, RoundOrder + 1 + (at.y > Middle.y ? 0 : 1));
                    part.enabled = strength > 0;
                    if (!part.enabled) continue;
                    part.sprite = Glass(i % 3, _gone > 0 ? 2 : 0);
                    part.flipX = i % 2 == 1;
                    part.transform.localPosition = at + new Vector3(0, -1.6f, 0);
                    part.transform.localScale = new Vector3(1.25f, 1.25f, 1);
                    part.color = new Color(0.82f, 0.82f, 0.92f, strength);
                }
                // What the glass has of everyone: across the middle from them and head down, walking the other way.
                int count = 0;
                Likeness(View._self);
                foreach (var body in View._others.Values)
                    if (body.Kind == BodyKind.Player) Likeness(body);
                for (int i = count; i < _likeness.Count; i++) _likeness[i].enabled = false;

                void Likeness(Body body)
                {
                    var part = View.Part(_likeness, count++, GroundOrder + 3);
                    part.enabled = strength > 0 && body.Shape != null && body.Shape.enabled;
                    if (!part.enabled) return;
                    part.sprite = body.Shape.sprite;
                    part.flipX = body.Shape.flipX;
                    part.transform.localRotation = Quaternion.Euler(0, 0, 180);
                    part.transform.localPosition = 2 * Middle - body.Position - body.Shape.transform.localPosition;
                    part.color = new Color(0.72f, 0.58f, 1, 0.62f * strength);
                }

                for (int i = 0; i < Bits; i++)
                {
                    var part = View.Part(_bits, i, FxOverOrder + 30);
                    float a = PixelNoise.Value(i, 1, 811), b = PixelNoise.Value(i, 2, 811), c = PixelNoise.Value(i, 3, 811), wait = 0.22f * c, s = fell - wait;
                    const float Falls = 0.62f;
                    part.enabled = _gone > 0 && s > 0 && s < Falls + 0.25f && strength > 0;
                    if (!part.enabled) continue;
                    float drop = Mathf.Min(1, s / Falls);
                    var foot = Middle + WayOf(a * 360) * (2 + 10.5f * Mathf.Sqrt(b));
                    part.sprite = Bit(i % OldDemonKingArt.GlassKinds);
                    part.transform.localPosition = foot + new Vector3(0, 9 * (1 - drop * drop), 0);
                    // It turns by steps, as the pixels do.
                    part.transform.localRotation = Quaternion.Euler(0, 0, Settings.ReduceMotion ? c * 360 : Mathf.Round((c * 360 + s * (b - 0.5f) * 900) / 15) * 15);
                    part.color = new Color(1, 1, 1, drop < 1 ? 1 : 1 - (s - Falls) / 0.25f);
                }
            }
        }

        // The hill the morning comes down: the same ground lies there twice, by night and by day, and with each night
        // outlived more of the day is let in, from the far side of it first. At the end the sun is up over all of it.
        sealed class DemonDaybreak : DemonPlace
        {
            const float RiseSeconds = 0.55f;
            readonly List<SpriteRenderer> _morning = new List<SpriteRenderer>();
            float _gone = -100, _light;

            public DemonDaybreak(WorldView view) : base(view, "dawn", true) { }

            public override Color Edge => new Color(1, 0.76f, 0.56f);
            public override int Song => 2;

            // The fire on the way of the last leap comes several times over: only the last of it ends it.
            public override bool Last(BossBeat beat)
            {
                if (beat.Id != "embers") return false;
                foreach (var view in View._client.Hazards())
                    if (view.State.TicksLeft > 4 && View.SceneOf(view.State) == this && View.BeatOf(view.State) is BossBeat other && other.Id == beat.Id) return false;
                return true;
            }

            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "demondawn", Style = LetterStyle.Brush, MarginX = 22, MarginY = 20, Picture = OldDemonKingArt.DawnName,
                Comes = new[] { 0, 0.1f, 0.16f, 0.22f, 0.28f, 0.34f, 0.4f }, Back = new Color(0.045f, 0.03f, 0.11f, 0.95f), Line = new Color(0.96f, 0.6f, 0.5f),
                Streak = new Color(0.62f, 0.4f, 0.8f, 0.16f), StreakToo = new Color(1, 0.7f, 0.46f, 0.2f), High = 0.36f, Up = 0.55f, Drift = 0.3f, Sounds = Sound.DemonLou, SoundsAt = 1,
            };

            static Sprite GroundOf(bool morning, int i) => Sprites.Centered($"fx/demondawn/{morning}/{i}", () => OldDemonKingArt.Hill(morning, i % OldDemonKingArt.PlaceSides, i / OldDemonKingArt.PlaceSides));

            protected override void Plan()
            {
                var under = new Color(0.07f, 0.06f, 0.17f);
                Piece("demondawn under", () => Shapes.Square, Vector3.zero, GroundOrder - 1, tint: under, scale: new Vector3(44, 44, 1));
                for (int i = 0; i < ChunkCount; i++)
                {
                    int k = i;
                    Piece("demondawn ground", () => GroundOf(false, k), ChunkAt(k), GroundOrder);
                }
                Round("demondawn", under, 1);
                ReadyHoles(3);
                for (int i = 0; i < ChunkCount; i++)
                {
                    int k = i;
                    Ready(() => GroundOf(true, k));
                }
            }

            protected override void Begins()
            {
                View.ClearDemonFloor();
                (_gone, _light) = (-100, 0);
            }

            protected override void Ends(bool whole)
            {
                // Broken off, the night goes with the place and no morning comes.
                if (View._demonMorning < 0) View._demonMorning = Time.time;
                if (!whole) return;
                _gone = View._demonBroke = Time.time;
                View.ScreenFlash(new Color(1, 0.96f, 0.86f, Settings.ReduceMotion ? 0.12f : 0.32f), 0.3f);
                View.Shockwave(Middle, World.DreamHalf, DemonLamp, bold: true);
                View.Hear(Sound.DemonDawn, View._self.Position, 1);
                View.AddBossFx(BossFx.DemonDawn, Middle, new BossContext { Ramp = FxRamp.Gold, Size = World.DreamHalf * Ppu, Width = World.DreamHalf * Ppu });
            }

            protected override void Moves(float strength)
            {
                if (strength > 0) View.HurryDemonScars();
                _light = Mathf.MoveTowards(_light, View._demonNightsFell, Time.deltaTime * 2.5f);
                float risen = _gone > 0 ? Mathf.Clamp01((Time.time - _gone) / RiseSeconds) : 0;
                DrawHoles(strength, Color.Lerp(Color.white, new Color(1, 0.8f, 0.78f), Mathf.Max(risen, _light * 0.2f)));
                for (int i = 0; i < ChunkCount; i++)
                {
                    var part = View.Part(_morning, i, GroundOrder + 1);
                    part.enabled = strength > 0 && (_light > 0 || risen > 0);
                    if (!part.enabled) continue;
                    // The far side of the hill has it first; what is fought on stays dark enough for the marks.
                    int row = i / OldDemonKingArt.PlaceSides;
                    float day = _light * (0.17f - 0.03f * row);
                    if (_gone > 0) day = Mathf.Max(day, Mathf.Clamp01(risen * 2.4f - row * 0.4f));
                    part.sprite = GroundOf(true, i);
                    part.transform.localPosition = Middle + ChunkAt(i);
                    part.color = new Color(1, 1, 1, day * strength);
                }
            }
        }
    }
}
