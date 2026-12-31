using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The red dragon's two finishers (Docs/Bosses.md 떨어지는 별비, 붉은 초신성; what every finisher's place does alike
    // is WorldView.Ultimate.cs, the rules World.RedDragon.Ultimates.cs). ----
    sealed partial class WorldView
    {
        partial void RedDragonUltimates(UltimateBook book)
        {
            book.Add(new DragonGlass(this));
            book.Add(new DragonShells(this));
        }

        // Whether such a mark takes all the crater but what is spared.
        static bool TakesCrater(HazardState hazard) => (hazard.Shape == HazardShape.Ring || hazard.Shape == HazardShape.Circle) && hazard.Size > 15;

        // It is so large, and what it lays so wide, that what is laid would hide it: these lie under it, and those that take
        // all the crater but one place stay pale until the last moment, for the place is what is looked for.
        void SinkDragonMark(ShapeLayer layer, HazardState hazard)
        {
            if (hazard.Beat == 0 || !(SceneOf(hazard) is DragonPlace)) return;
            layer.Renderer.sortingOrder = ScarOrder + 2;
            float left = hazard.TicksLeft * World.TickSeconds;
            bool all = TakesCrater(hazard);
            layer.Renderer.color = new Color(1, 1, 1, left < 0.3f ? all ? 0.75f : 1 : all ? 0.42f : 0.8f);
        }

        abstract class DragonPlace : UltimateScene
        {
            protected DragonPlace(WorldView view, string attack) : base(view, DragonId, attack) { }

            // As wide as the crater it is fought in.
            protected override float Half => 18.2f;

            protected void Floor(string key, Rgba deep, System.Func<int, int, PixelImage> floor)
            {
                const int chunks = DragonSkyArt.Chunks;
                for (int y = 0; y < chunks; y++)
                    for (int x = 0; x < chunks; x++)
                    {
                        int cx = x, cy = y;
                        Piece(key + " ground", () => Sprites.Centered($"fx/{key}/{cx}{cy}", () => floor(cx, cy)), new Vector3((cx - chunks / 2) * ChunkTiles, (chunks / 2 - cy) * ChunkTiles, 0), GroundOrder);
                    }
                Round(key, new Color(deep.R / 255f, deep.G / 255f, deep.B / 255f), 0.96f);
            }

            protected SpriteRenderer Lay(ref SpriteRenderer part, string name, int order)
            {
                if (part != null) return part;
                part = Renderer(View._root.transform, name, Shapes.Square, Color.clear);
                part.sortingOrder = order;
                return part;
            }

            // What the fight left on the floor before would lie over the place.
            protected override void Moves(float strength)
            {
                if (strength <= 0) return;
                foreach (var scar in View._scars) Free(scar.Layer);
                View._scars.Clear();
            }
        }

        // The star_rain: black glass, and in it the shower going by overhead and the great one coming, larger each second,
        // until it is there. Then the glass breaks. What the first stars leave in it stays: they lie in it, burst, and are
        // pits; and one of those is on fire before the end.
        sealed class DragonGlass : DragonPlace
        {
            const float Lands = 11.9f, Breaks = 0.75f;
            readonly List<SpriteRenderer> _streaks = new List<SpriteRenderer>();
            SpriteRenderer _star, _broken;
            float _gone = -1;

            // One of its first stars: when it is down, when it bursts and when its pit is full of fire (seconds; none: later than all).
            sealed class Fallen
            {
                public Vector3 At;
                public float Down = float.MaxValue, Bursts = float.MaxValue, Burns = float.MaxValue;
            }
            readonly List<Fallen> _fallen = new List<Fallen>();
            readonly List<SpriteRenderer> _pits = new List<SpriteRenderer>();

            public DragonGlass(WorldView view) : base(view, "star_rain") { }

            public override Color Edge => new Color(1, 0.62f, 0.26f);
            public override bool Last(BossBeat beat) => beat.Id == "last";

            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "dragonrain", Style = LetterStyle.Brush, MarginX = 26, MarginY = 22, Picture = DragonSkyArt.RainName, Comes = new[] { 0, 0.06f, 0.12f, 0.18f, 0.24f, 0.31f, 0.38f },
                Band = false, High = 0.4f, Up = 0.56f, Drift = 0.5f, Sounds = Sound.DragonRainCharge, SoundsAt = 0,
            };

            static Sprite StreakOf(bool near) => Sprites.Centered($"fx/dragonglass/streak{near}", () => DragonSkyArt.Streak(near));
            static Sprite StarOf(int frame) => Sprites.Centered($"fx/dragonglass/star{frame}", () => DragonSkyArt.Coming(frame));
            static Sprite PitOf(bool lit) => Sprites.Centered($"fx/dragonglass/pit{lit}", () => DragonSkyArt.Pit(lit));
            static Sprite BrokenOf() => Sprites.Centered("fx/dragonglass/broken", DragonSkyArt.Broken);

            protected override void Plan()
            {
                Floor("dragonglass", DragonSkyArt.GlassDeep, DragonSkyArt.GlassFloor);
                Ready(() => StreakOf(true));
                Ready(() => StreakOf(false));
                for (int i = 0; i < DragonSkyArt.StarFrames; i++)
                {
                    int frame = i;
                    Ready(() => StarOf(frame));
                }
                Ready(BrokenOf);
                Ready(() => PitOf(true));
                Ready(() => PitOf(false));
            }

            protected override void Begins()
            {
                _gone = -1;
                _fallen.Clear();
            }

            // What the marks tell of its first stars.
            void Follows()
            {
                foreach (var view in View._client.Hazards())
                {
                    if (view.State.Warning == AttackWarning.Safe || View.SceneOf(view.State) != this || !(View.BeatOf(view.State) is BossBeat beat) || !(beat.Id is "seed" or "bloom" or "choke")) continue;
                    var at = At3(view.State.Position);
                    float lands = Time.time + view.State.TicksLeft * World.TickSeconds;
                    var star = _fallen.Find(f => (f.At - at).sqrMagnitude < 1);
                    if (star == null) _fallen.Add(star = new Fallen { At = at });
                    if (beat.Id == "seed") star.Down = lands;
                    else if (beat.Id == "bloom") (star.Down, star.Bursts) = (Mathf.Min(star.Down, Time.time), lands);
                    else (star.Down, star.Bursts, star.Burns) = (Mathf.Min(star.Down, Time.time), Mathf.Min(star.Bursts, Time.time), lands);
                }
            }

            void ShowsPits(float strength)
            {
                for (int i = 0; i < Mathf.Max(_fallen.Count, _pits.Count); i++)
                {
                    var part = View.Part(_pits, i, GroundOrder + 3);
                    var star = i < _fallen.Count ? _fallen[i] : null;
                    float now = Time.time;
                    part.enabled = star != null && strength > 0 && now >= star.Bursts;
                    if (star == null || strength <= 0 || now < star.Down) continue;
                    bool burns = now >= star.Burns;
                    if (part.enabled)
                    {
                        part.sprite = PitOf(burns);
                        part.transform.localPosition = star.At;
                        part.color = new Color(1, 1, 1, strength);
                    }
                    int stage = burns ? 2 : now >= star.Bursts ? 1 : 0;
                    float soon = stage == 0 && star.Bursts < float.MaxValue ? Mathf.Clamp01(1 - (star.Bursts - now) / 1.3f) : 0;
                    View._bossDraws.Add((BossFx.DragonPit, new BossContext { Size = 2.4f * 16, Progress = soon, Count = stage, Seed = 31 * (i + 1) }, star.At));
                }
            }
            protected override void Ends(bool whole) => _gone = whole ? Time.time : -1;

            protected override void Moves(float strength)
            {
                base.Moves(strength);
                bool still = Settings.ReduceMotion, over = _gone >= 0;
                if (strength > 0 && !over) Follows();
                ShowsPits(over ? 0 : strength);
                var falls = new Vector3(DragonSkyArt.FallX, -DragonSkyArt.FallY, 0);
                var side = new Vector3(falls.y, -falls.x, 0);
                const float Long = 40;
                for (int i = 0; i < 16; i++)
                {
                    bool near = i % 3 == 0;
                    var part = View.Part(_streaks, i, GroundOrder + 1);
                    float run = ((still ? 0 : Since) * (near ? 15 : 9) + i * 13.7f) % Long - Long / 2, off = (i * 0.618f % 1 - 0.5f) * 36;
                    // Another lane each time round.
                    var at = falls * run + side * off;
                    float shown = strength * Mathf.Clamp01((18.5f - at.magnitude) / 3);
                    part.enabled = shown > 0.01f && !over;
                    if (!part.enabled) continue;
                    part.sprite = StreakOf(near);
                    part.transform.localPosition = Middle + at;
                    part.color = new Color(1, 1, 1, shown * (near ? 0.8f : 0.6f));
                }
                float comes = Mathf.Clamp01(Since / Lands);
                Lay(ref _star, "Star in the glass", GroundOrder + 2);
                _star.enabled = strength > 0 && !over && comes > 0.02f;
                if (_star.enabled)
                {
                    _star.sprite = StarOf(Mathf.FloorToInt((still ? 0 : Since) * 9) % DragonSkyArt.StarFrames);
                    // Slow while it is far, then all at once.
                    float size = 0.18f + 0.42f * comes + 1.1f * comes * comes * comes * comes;
                    _star.transform.localPosition = Middle - falls * (7 * (1 - comes));
                    _star.transform.localScale = new Vector3(size, size, 1);
                    _star.color = new Color(1, 1, 1, strength * (0.3f + 0.4f * comes));
                }
                float broke = over ? (Time.time - _gone) / Breaks : 2;
                Lay(ref _broken, "Broken glass", GroundOrder + 2);
                _broken.enabled = broke < 1;
                if (!_broken.enabled) return;
                _broken.sprite = BrokenOf();
                _broken.transform.localPosition = Middle;
                float wide = 0.55f + 0.65f * (1 - (1 - broke) * (1 - broke));
                _broken.transform.localScale = new Vector3(wide, wide, 1);
                _broken.color = new Color(1, 1, 1, Mathf.Clamp01((1 - broke) * 2));
            }
        }

        // The red_nova: inside what a star leaves. Its shells go out with it as it swells, are dragged in with it to the
        // hollow it leaves as it caves in, and with the last burst go out past everything.
        sealed class DragonShells : DragonPlace
        {
            const float Out = 0.85f;
            readonly List<SpriteRenderer> _shells = new List<SpriteRenderer>();
            readonly HashSet<int> _heard = new HashSet<int>();
            SpriteRenderer _heart;
            float _burst = -10, _drawn;
            bool _over;
            // The star it has swallowed: where in it that is now, as it goes from one part of it to the next, and when it
            // last let some of itself go.
            Vector3 _starAt;
            float _flared = -10, _grown;
            int _in = -1;

            // Six rays at once: each is a blade of its own (BossFx.DragonRay), and the bursts all beats share would take
            // the room those need in a frame.
            public override bool Own(BossBeat beat) => beat.Id is "ray" or "flip" or "shell";

            public DragonShells(WorldView view) : base(view, "red_nova") { }

            public override Color Edge => new Color(1, 0.36f, 0.2f);
            public override bool Last(BossBeat beat) => beat.Id == "shell";

            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "dragonnova", Style = LetterStyle.Heavy, MarginX = 30, MarginY = 26, Picture = DragonSkyArt.NovaName, Comes = new[] { 0, 0.09f, 0.18f, 0.22f, 0.26f, 0.31f, 0.4f },
                Band = false, High = 0.42f, Up = 0.56f, Drift = 0.35f, Sounds = Sound.DragonNovaRelease, SoundsAt = 2,
            };

            static Sprite WaveOf(bool hot, bool inwards = false) => Sprites.Get($"fx/dragonshells/wave{hot}{inwards}", () => DragonSkyArt.Wave(hot, inwards), Vector2.zero);
            static Sprite HeartOf(int step) => Sprites.Centered($"fx/dragonshells/heart{step}", () => DragonSkyArt.Heart(step));

            protected override void Plan()
            {
                Floor("dragonshells", DragonSkyArt.ShellDeep, DragonSkyArt.ShellFloor);
                Ready(() => WaveOf(true));
                Ready(() => WaveOf(false));
                Ready(() => WaveOf(false, true));
                for (int i = 0; i < 4; i++)
                {
                    int step = i;
                    Ready(() => HeartOf(step));
                }
            }

            protected override void Begins()
            {
                (_burst, _drawn, _over, _in, _grown) = (-10, 0, false, -1, 40);
                _heard.Clear();
            }

            protected override void Ends(bool whole) => (_over, _burst) = (true, whole ? Time.time : _burst);

            protected override void Moves(float strength)
            {
                base.Moves(strength);
                CarriesStar(strength);
                float drawn = 0, furthest = 0;
                // What the shells do now, and about where: out as far as it swells, or in as far as it falls in.
                HazardState? told = null;
                string does = "";
                if (strength > 0 && !_over)
                    foreach (var view in View._client.Hazards())
                    {
                        if (View.SceneOf(view.State) != this || !(View.BeatOf(view.State) is BossBeat beat) || !(beat.Id is "swell" or "cave" or "core")) continue;
                        if (view.Progress >= 1) continue;
                        // It caves in three times on end: heard once.
                        if (_heard.Add(beat.Id == "cave" ? -1 : view.State.Id)) View.Hear(Sound.DragonNovaCharge, Middle, 1);
                        if (beat.Id == "core") drawn = Mathf.Max(drawn, view.Progress);
                        if (view.Progress > furthest) (furthest, told, does) = (view.Progress, view.State, beat.Id);
                    }
                // It was being drawn in for the last time and is not any more: it has burst.
                if (_drawn > 0.6f && drawn < 0.3f && !_over) _burst = Time.time;
                _drawn = drawn;
                float gone = (Time.time - _burst) / Out;
                var about = does == "cave" && told is HazardState into ? At3(into.Position) : Middle;
                for (int k = 0; k < 3; k++)
                {
                    // Size of a shell (1: 9 tiles out) and how much of it is seen: out with a burst, in before one, and
                    // between them adrift.
                    float size, seen;
                    bool hot = false, inwards = false;
                    if (gone < 1)
                    {
                        float late = Mathf.Clamp01(gone * 1.25f - k * 0.12f);
                        (size, seen, hot) = (0.1f + 2.1f * (1 - (1 - late) * (1 - late)), late <= 0 ? 0 : Mathf.Clamp01((1 - late) * 2.4f), k == 0);
                    }
                    else if (told is HazardState one && does == "swell")
                    {
                        float push = Mathf.Clamp01(furthest * 1.2f - k * 0.1f);
                        (size, seen, hot) = (Mathf.Lerp(0.15f, (one.Size - 1.6f * k) / 9, push), Mathf.Clamp01(push * 4) * 0.8f, k == 0 && furthest > 0.8f);
                    }
                    else if (told is HazardState falls)
                    {
                        float pull = Mathf.Clamp01(furthest * 1.3f - k * 0.14f), least = does == "cave" ? (falls.Width + 0.8f * k) / 9 : 0.12f;
                        (size, seen) = (Mathf.Lerp(1.9f - 0.35f * k, least, pull * pull), pull >= 1 && does != "cave" ? 0 : Mathf.Clamp01(pull * 5) * 0.75f);
                        // Closing in, its clean edge is the one towards the middle, and lies where the other's outer edge would.
                        inwards = true;
                        size *= 146 / DragonSkyArt.WaveHollow;
                    }
                    else (size, seen) = (0, 0);
                    for (int q = 0; q < 4; q++)
                    {
                        var part = View.Part(_shells, k * 4 + q, GroundOrder + 1);
                        part.enabled = seen > 0.01f && (strength > 0 || _over);
                        if (!part.enabled) continue;
                        part.sprite = WaveOf(hot, inwards);
                        part.transform.localPosition = about;
                        part.transform.localRotation = Quaternion.Euler(0, 0, q * 90 + k * 37);
                        part.transform.localScale = new Vector3(size, size, 1);
                        part.color = new Color(1, 1, 1, seen * (_over ? 1 : strength));
                    }
                }
                Lay(ref _heart, "Heart of the shells", GroundOrder + 2);
                _heart.enabled = strength > 0 && !_over;
                if (!_heart.enabled) return;
                int beats = Settings.ReduceMotion ? 1 : Mathf.FloorToInt(Since * 5) % 2;
                _heart.sprite = HeartOf(Mathf.Clamp(furthest > 0 ? 1 + Mathf.FloorToInt(furthest * 2.6f) : beats, 0, 3));
                _heart.transform.localPosition = Middle;
                _heart.color = new Color(1, 1, 1, strength * 0.9f);
            }

            // In whichever part it is that the next blow comes out of; from there it runs on through its body to the next.
            void CarriesStar(float strength)
            {
                var (body, dragon) = View.DragonNear();
                if (strength <= 0 || _over || body == null) return;
                float soonest = float.MaxValue, near = 0, big = 40;
                int part = -1;
                foreach (var view in View._client.Hazards())
                {
                    if (View.SceneOf(view.State) != this || !(View.BeatOf(view.State) is BossBeat beat)) continue;
                    float left = view.State.TicksLeft * World.TickSeconds;
                    if (left <= 0 || left >= soonest) continue;
                    var at = beat.Id switch
                    {
                        "tail" => World.DragonPart.Tail,
                        "wing" => TurnFrom(dragon.Yaw, view.State.Direction) > 0 ? World.DragonPart.LeftWing : World.DragonPart.RightWing,
                        "crown" => World.DragonPart.Head,
                        "swell" or "cave" or "ray" or "flip" or "core" or "shell" => World.DragonPart.Chest,
                        _ => (World.DragonPart)255,
                    };
                    if ((int)at == 255) continue;
                    (soonest, near, part) = (left, view.Progress, (int)at);
                    // The larger in its breast the further what is coming of it reaches, but never over its head or who is under it.
                    big = beat.Id == "swell" ? 30 + 2.6f * view.State.Size : beat.Id == "cave" ? 34 + 2.4f * view.State.Width : at == World.DragonPart.Chest ? 50 : 36;
                }
                if (part < 0) part = _in;
                if (part < 0) return;
                var to = dragon.At[part] - body.Position;
                // Where those that move the most are drawn, and not where they are struck.
                if (part == (int)World.DragonPart.Head) to = Vector3.Lerp(to, dragon.Mouth, 0.5f);
                if (part == (int)World.DragonPart.Tail) to = Vector3.Lerp(dragon.Chest, dragon.Tail, 0.8f);
                if (part == (int)World.DragonPart.Chest) to = dragon.Chest;
                if (_in < 0) _starAt = to;
                if (_in >= 0 && _in != part) _flared = Time.time;
                _in = part;
                _starAt = Vector3.Lerp(_starAt, to, 1 - Mathf.Exp(-Time.deltaTime * 7));
                _grown = Mathf.Lerp(_grown, big, 1 - Mathf.Exp(-Time.deltaTime * 6));
                float flare = Mathf.Clamp01(1 - (Time.time - _flared) / 0.4f);
                View._bossDraws.Add((BossFx.DragonCore, new BossContext { Size = _grown + 12 * near + 10 * flare, Progress = near }, body.Position + _starAt));
            }
        }
    }
}
