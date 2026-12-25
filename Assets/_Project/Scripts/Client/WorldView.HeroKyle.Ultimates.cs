using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- Kyle's two finishers (Docs/Bosses.md 용사의 일섬, 마왕성의 마지막 날; what every finisher's place does alike is
    // WorldView.Ultimate.cs, the rules World.HeroKyle.Ultimates.cs). ----
    sealed partial class WorldView
    {
        partial void HeroKyleUltimates(UltimateBook book)
        {
            book.Add(new KyleYard(this));
            book.Add(new KyleEvening(this));
        }

        // When a finisher of his was got through to its end, and he is broken by it.
        float _kyleBroke = -100;

        // What was cut into the clearing before lies under the new floor, not on it.
        void ClearKyleFloor()
        {
            foreach (var scar in _scars) Free(scar.Layer);
            _scars.Clear();
        }

        // Many blows on one floor: each keeps its mark a beat only, or the floor could not be read.
        void HurryKyleScars()
        {
            foreach (var scar in _scars) scar.Life = Mathf.Min(scar.Life, 0.8f);
        }

        // The yard he trained in, before the sun. The straw men round it hold their wooden swords out the way you always
        // roll, and that is where the last cut goes; with it all the grass lies down at once.
        sealed class KyleYard : UltimateScene
        {
            const int Straws = 10, Ways = 16;
            const float StrawsAt = 10.1f, Falls = 0.32f, SkyAt = 8.5f;

            readonly List<SpriteRenderer> _straws = new List<SpriteRenderer>(), _lying = new List<SpriteRenderer>();
            float _fell = -100;
            int _quarter;
            Vector3 _way = Vector3.right, _cut = Vector3.right;
            bool _drawn;

            public KyleYard(WorldView view) : base(view, KyleId, "flash") { }

            public override Color Edge => new Color(0.62f, 0.82f, 0.95f);
            public override int Song => 1;
            public override bool Last(BossBeat beat) => beat.Id == "last";

            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "kyleflash", Style = LetterStyle.Brush, MarginX = 22, MarginY = 14, Picture = HeroKyleArt.FlashName,
                Comes = new[] { 0, 0.05f, 0.08f, 0.11f, 0.14f, 0.17f, 0.64f }, Back = new Color(0.008f, 0.012f, 0.024f, 0.97f), Line = new Color(0.24f, 0.36f, 0.5f),
                Streak = Color.clear, StreakToo = Color.clear, High = 0.34f, Up = 0.55f, Drift = 0, Sounds = Sound.KyleDraw, SoundsAt = 1,
            };

            static Sprite Straw(int way, int variant, bool lit) =>
                Sprites.Get($"fx/kyleyard/straw{way}{variant}{lit}", () => HeroKyleArt.Pointer(way, variant, lit), new Vector2(0.5f, HeroKyleArt.PointerFoot / (float)HeroKyleArt.PointerHeight));
            static Sprite Lying(int i) => Sprites.Centered($"fx/kyleyard/lying{i}", () => HeroKyleArt.YardFloor(i % 3, i / 3, true));

            protected override void Plan()
            {
                Ground("kyleyard", (cx, cy, _) => HeroKyleArt.YardFloor(cx, cy, false));
                Round("kyleyard", new Color(0.043f, 0.08f, 0.106f), 1);
                Piece("kyleyard sky", () => Sprites.Centered("fx/kyleyard/sky", HeroKyleArt.PreDawn), new Vector3(0, SkyAt + HeroKyleArt.PreDawnHeight / 32f, 0), RoundOrder + 1);
                for (int i = 0; i < 9; i++)
                {
                    int k = i;
                    Ready(() => Lying(k));
                }
                for (int i = 0; i < Ways; i++)
                {
                    int way = i;
                    Ready(() => Straw(way, way % 3, false));
                }
            }

            protected override void Begins()
            {
                View.ClearKyleFloor();
                (_fell, _drawn) = (-100, false);
            }

            protected override void Ends(bool whole)
            {
                if (!whole) return;
                _fell = View._kyleBroke = Time.time;
                _quarter = (Mathf.RoundToInt(Mathf.Atan2(_cut.y, _cut.x) * Mathf.Rad2Deg / 90) + 4) % 4;
                var way = WayOf(_quarter * 90);
                View.Hear(Sound.KyleStraw, Middle, 1);
                // The dew goes up out of it, along the front of the fall.
                for (int row = 0; row < 3; row++)
                {
                    float along = (row - 1) * 6;
                    View.Later(0.05f + row * 0.09f, () =>
                    {
                        for (int k = -2; k <= 2; k++) View.Chips(Middle + way * along + new Vector3(-way.y, way.x, 0) * (k * 3.6f), way, FxRamp.Steel, 3, 34, 40);
                    });
                }
            }

            protected override void Moves(float strength)
            {
                if (strength > 0)
                {
                    View.HurryKyleScars();
                    Point();
                }
                for (int i = 0; i < Straws; i++)
                {
                    float at = (i + 0.5f) * 360f / Straws;
                    var foot = Middle + WayOf(at) * StrawsAt + new Vector3(0, -1.2f, 0);
                    var part = View.Part(_straws, i, RoundOrder + (foot.y > Middle.y ? 2 : 3));
                    part.enabled = strength > 0;
                    if (!part.enabled) continue;
                    int way = (Mathf.RoundToInt(Mathf.Atan2(_way.y, _way.x) * Mathf.Rad2Deg / (360f / Ways)) + Ways) % Ways;
                    part.sprite = Straw(way, i % 3, _drawn && (int)(Time.time * 8) % 2 == 0 && !Settings.ReduceMotion || _drawn && Settings.ReduceMotion);
                    // Each a little after the one before, as if they had looked at one another.
                    part.transform.localPosition = foot;
                    part.color = new Color(1, 1, 1, strength);
                }
                float fell = Time.time - _fell;
                bool lies = strength > 0 && _fell > 0 && fell < 3;
                var goes = WayOf(_quarter * 90);
                for (int i = 0; i < 9; i++)
                {
                    var part = View.Part(_lying, i, GroundOrder + 1);
                    part.enabled = lies;
                    if (!lies) continue;
                    var place = new Vector3((i % 3 - 1) * ChunkTiles, (1 - i / 3) * ChunkTiles, 0);
                    part.sprite = Lying(i);
                    part.transform.localRotation = Quaternion.Euler(0, 0, _quarter * 90);
                    place = Quaternion.Euler(0, 0, _quarter * 90) * place;
                    part.transform.localPosition = Middle + place;
                    // From the side the cut came from to the other.
                    float come = Settings.ReduceMotion ? 1 : Mathf.Clamp01((fell - Falls * (Vector3.Dot(place, goes) / ChunkTiles + 1) / 2) / 0.1f);
                    part.color = new Color(1, 1, 1, strength * come);
                }
            }

            // The way you roll as long as the last cut is not drawn, and then the way that goes.
            void Point()
            {
                foreach (var view in View._client.Hazards())
                {
                    if (View.BlowOf(view.State) != (KyleId, "flash") || !(View.BeatOf(view.State) is BossBeat beat) || beat.Id != "last") continue;
                    _way = _cut = new Vector3(view.State.Direction.X, view.State.Direction.Y, 0);
                    _drawn = true;
                    return;
                }
                if (_drawn || !(View.ActiveBoss is EntityView boss) || boss.Habit == RollHabit.None) return;
                _way = View.KyleHabitWay(boss.Habit, new Vector3(boss.Position.X, boss.Position.Y, 0), boss.Facing);
            }
        }

        // The forecourt of the demon king's castle on its last evening: with every stroke the castle cracks and the sun behind
        // it is lower, so its shadow is longer over the floor. At the end the sun has set.
        sealed class KyleEvening : UltimateScene
        {
            const int Strokes = HeroKyleArt.EveningSteps - 1;
            const float WallAt = 8.5f, Dusk = 1.3f;

            SpriteRenderer _sun, _castle, _shadow, _air;
            float _sunk, _set = -100;
            bool _whole;

            public KyleEvening(WorldView view) : base(view, KyleId, "last_day") { }

            public override Color Edge => new Color(1, 0.58f, 0.3f);
            public override int Song => 2;
            public override bool Last(BossBeat beat) => beat.Id == "g";

            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "kylelastday", Style = LetterStyle.Heavy, MarginX = 26, MarginY = 20, Picture = HeroKyleArt.LastDayName,
                Comes = new[] { 0, 0.09f, 0.16f, 0.23f, 0.30f, 0.37f }, Back = new Color(0.2f, 0.035f, 0.06f, 0.95f), Line = new Color(1, 0.6f, 0.3f),
                Streak = new Color(1, 0.4f, 0.2f, 0.16f), StreakToo = new Color(1, 0.7f, 0.3f, 0.1f), High = 0.4f, Up = 0.56f, Drift = 0.3f, Sounds = Sound.KyleDuskCharge, SoundsAt = 1,
            };

            static Sprite Standing(int cracks) => Sprites.Get($"fx/kyleevening/castle{cracks}", () => HeroKyleArt.EveningCastle(cracks), new Vector2(0.5f, 0));
            static Sprite Shadow(int step) => Sprites.Get($"fx/kyleevening/shadow{step}", () => HeroKyleArt.CastleShadow(step), new Vector2(0.5f, 1));

            protected override void Plan()
            {
                Ground("kyleevening", (cx, cy, _) => HeroKyleArt.CourtFloor(cx, cy));
                Round("kyleevening", new Color(0.118f, 0.047f, 0.133f), 1);
                Piece("kyleevening sky", () => Sprites.Centered("fx/kyleevening/sky", HeroKyleArt.EveningSky), new Vector3(0, WallAt + 0.6f + HeroKyleArt.EveningHeight / 32f, 0), RoundOrder + 1);
                Piece("kyleevening wall", () => Sprites.Centered("fx/kyleevening/wall", HeroKyleArt.CourtWall), new Vector3(0, WallAt + HeroKyleArt.CourtWallHeight / 32f, 0), RoundOrder + 4);
                for (int i = 0; i <= Strokes; i++)
                {
                    int step = i;
                    Ready(() => Standing(step));
                    if (step < Strokes) Ready(() => Shadow(step));
                }
            }

            protected override void Begins()
            {
                View.ClearKyleFloor();
                View._kyleCuts = 0;
                (_sunk, _set, _whole) = (0, -100, false);
            }

            protected override void Ends(bool whole)
            {
                _whole = whole;
                if (whole) View._kyleBroke = Time.time;
                // Out of that day, and into the hour before the sun he waits in.
                // He may be gone before the dusk is, and then nothing else puts it out.
                View.Later(Dusk + 0.85f, () => { if (_air != null && _set >= 0 && Shown <= 0) _air.enabled = false; });
                View.Later(whole ? Dusk : 0.1f, () => View.Hear(Sound.KyleDawnBreak, View._self.Position, whole ? 1 : 0.5f));
            }

            protected override void Moves(float strength)
            {
                View.KyleDuskShown = strength;
                if (_sun == null)
                {
                    if (strength <= 0) return;
                    _sun = Renderer(View._root.transform, "The sun of that day", Sprites.Centered("fx/kyleevening/sun", HeroKyleArt.EveningSun), Color.white);
                    _castle = Renderer(View._root.transform, "The castle of that day", Standing(0), Color.white);
                    _shadow = Renderer(View._root.transform, "Its shadow", Shadow(0), Color.white);
                    _air = Renderer(View._root.transform, "Its air", Shapes.Square, Color.white);
                    (_sun.sortingOrder, _castle.sortingOrder, _shadow.sortingOrder, _air.sortingOrder) = (RoundOrder + 2, RoundOrder + 3, GroundOrder + 2, GroundOrder + 1);
                    _air.transform.localScale = new Vector3(48, 44, 1);
                }
                bool on = strength > 0;
                (_sun.enabled, _castle.enabled, _shadow.enabled) = (on, on, on);
                // The low sun on the floor, and then the dusk, which stays a moment longer than the court does.
                float since = _set < 0 ? 0 : Time.time - _set, dusk = _set < 0 ? 0 : Mathf.Clamp01(since / 0.2f);
                float held = _set < 0 ? strength : Mathf.Max(strength, _whole ? 1 - Mathf.Clamp01((since - Dusk) / 0.8f) : 0);
                _air.enabled = held > 0;
                _air.transform.localPosition = Middle;
                var air = Color.Lerp(new Color(1, 0.66f, 0.36f, 0.24f), new Color(0.07f, 0.035f, 0.15f, 0.62f), dusk);
                _air.color = new Color(air.r, air.g, air.b, air.a * held);
                if (!on) return;
                View.HurryKyleScars();
                int cut = Mathf.Clamp(View._kyleCuts, 0, Strokes);
                _sunk = Mathf.MoveTowards(_sunk, cut, Time.deltaTime * (Settings.ReduceMotion ? 99 : 5));
                var foot = Middle + new Vector3(0, WallAt + 0.5f, 0);
                // It stands over the gate towers at first and is behind the wall between them at the last.
                _sun.transform.localPosition = foot + new Vector3(0, 7.2f - 5.2f * _sunk / Strokes, 0);
                _castle.sprite = Standing(cut);
                _castle.transform.localPosition = foot;
                if (cut == Strokes && _set < 0) _set = Time.time;
                _shadow.enabled = cut < Strokes;
                if (_shadow.enabled) _shadow.sprite = Shadow(cut);
                _shadow.transform.localPosition = Middle + new Vector3(0, WallAt, 0);
                _sun.color = new Color(1, 1, 1, strength);
                _castle.color = Color.Lerp(Color.white, new Color(0.5f, 0.42f, 0.62f), _sunk / Strokes) * new Color(1, 1, 1, strength);
                _shadow.color = new Color(0.09f, 0.03f, 0.13f, 0.62f * strength);
            }
        }
    }
}
