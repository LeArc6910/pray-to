using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The black hydra's two finishers (Docs/Bosses.md 검은 물기둥, 어미의 해일; what every finisher's place does alike
    // is WorldView.Ultimate.cs, the rules World.BlackHydra.Ultimates.cs). ----
    sealed partial class WorldView
    {
        partial void BlackHydraUltimates(UltimateBook book)
        {
            book.Add(new HydraMirror(this));
            book.Add(new HydraBehindFalls(this));
        }

        // Which ways the ground lies that a wave of the tide leaves dry, of the three thirds of the round: across from the
        // two that go out with it, or both others where one goes out alone (a head that is off sends none, and its third
        // stays dry like that of the mouth that is shut).
        int HydraDryWays(in HazardState wave, out Vector2 one, out Vector2 two)
        {
            var sum = Vector2.zero;
            int waves = 0;
            foreach (var other in _client.Hazards())
            {
                var state = other.State;
                if (state.Shape != HazardShape.Cone || state.Cause != wave.Cause || Mathf.Abs(state.TicksLeft - wave.TicksLeft) > 2) continue;
                sum += new Vector2(state.Direction.X, state.Direction.Y);
                waves++;
            }
            one = two = -sum.normalized;
            if (waves == 0 || waves > 2 || one == Vector2.zero) return 0;
            if (waves == 2) return 1;
            // Sixty degrees to either side of straight across from it.
            const float cos = 0.5f, sin = 0.8660254f;
            var across = one;
            one = new Vector2(across.x * cos - across.y * sin, across.x * sin + across.y * cos);
            two = new Vector2(across.x * cos + across.y * sin, across.y * cos - across.x * sin);
            return 2;
        }

        // One of the waves two mouths let go at once, not those that go round one after the other.
        bool HydraTwoMouths(in HazardState wave) => wave.Shape == HazardShape.Cone && BlowOf(wave).Boss == HydraId && BeatOf(wave)?.Id == "wave";

        // The head whose mouth stays shut for the wave that comes next: one still on, and no wave goes out its way.
        int HydraShuts(Body body, Hydra hydra)
        {
            if (body.BossAttack?.Id != "mother_tide") return -1;
            int next = int.MaxValue, seen = 0;
            foreach (var other in _client.Hazards())
                if (HydraTwoMouths(other.State)) next = Mathf.Min(next, other.State.TicksLeft);
            if (next == int.MaxValue) return -1;
            foreach (var other in _client.Hazards())
            {
                var state = other.State;
                if (!HydraTwoMouths(state) || state.TicksLeft - next > 2) continue;
                for (int i = 0; i < World.HydraHeads; i++)
                {
                    var way = hydra.OnScreen(HydraThird(i)).normalized;
                    if (way.x * state.Direction.X + way.y * state.Direction.Y > 0.6f) seen |= 1 << i;
                }
            }
            for (int i = 0; i < World.HydraHeads; i++) if (((seen | hydra.Cut) >> i & 1) == 0) return i;
            return -1;
        }

        abstract class HydraPlace : UltimateScene
        {
            protected HydraPlace(WorldView view, string attack) : base(view, HydraId, attack) { }

            // As wide as the bed of the lake.
            protected override float Half => 18.2f;

            protected void Floor(string key, Rgba deep, System.Func<int, int, PixelImage> floor)
            {
                const int chunks = HydraWaterArt.Chunks;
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

        // The black_pillar: the lake lies still, and it lies in it: the beast on its head, and the pillar that is on its way
        // down, longer each second. Then it is there, and the lake goes to rings.
        sealed class HydraMirror : HydraPlace
        {
            const float Lands = 12.5f, Struck = 1.1f, BeastFeet = 1.2f;
            readonly List<SpriteRenderer> _rings = new List<SpriteRenderer>(), _swells = new List<SpriteRenderer>(), _pillars = new List<SpriteRenderer>();
            SpriteRenderer _beast;
            float _gone = -1;

            public HydraMirror(WorldView view) : base(view, "black_pillar") { }

            public override Color Edge => new Color(0.36f, 0.78f, 0.74f);
            public override int Song => 1;
            public override bool Last(BossBeat beat) => beat.Id == "fall";
            // The downpour is over the whole of it: a surge as wide would hide where the next one leaves off.
            public override bool Own(BossBeat beat) => beat.Id == "eye" || beat.Id == "eye2" || beat.Id == "back";

            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "hydramirror", Style = LetterStyle.Serif, MarginX = 24, MarginY = 28, Picture = HydraWaterArt.MirrorName, Comes = new[] { 0, 0.12f, 0.19f, 0.26f, 0.33f, 0.4f, 0.5f },
                Band = false, High = 0.42f, Up = 0.56f, Drift = 0, Sounds = Sound.HydraDrip, SoundsAt = 1,
            };

            static Sprite PillarOf(int frame) => Sprites.Get($"fx/hydramirror/pillar{frame}", () => HydraWaterArt.Pillar(frame), new Vector2(0.5f, 1));
            static Sprite RingOf(int step) => Sprites.Centered($"fx/hydramirror/ring{step}", () => HydraWaterArt.Ring(step));
            static Sprite SwellOf() => Sprites.Get("fx/hydramirror/swell", HydraWaterArt.Swell, Vector2.zero);

            protected override void Plan()
            {
                Floor("hydramirror", HydraWaterArt.MirrorDeep, HydraWaterArt.MirrorFloor);
                for (int i = 0; i < HydraWaterArt.PillarFrames; i++)
                {
                    int frame = i;
                    Ready(() => PillarOf(frame));
                }
                for (int i = 0; i < HydraWaterArt.RingFrames; i++)
                {
                    int step = i;
                    Ready(() => RingOf(step));
                }
                Ready(SwellOf);
            }

            protected override void Begins() => _gone = -1;
            protected override void Ends(bool whole) => _gone = whole ? Time.time : -1;

            protected override void Moves(float strength)
            {
                base.Moves(strength);
                bool still = Settings.ReduceMotion, over = _gone >= 0;
                float runs = still ? 0 : Since;
                // The great one in the middle, and two far off that only turn there.
                float comes = Mathf.Clamp01(Since / Lands);
                for (int i = 0; i < 3; i++)
                {
                    var part = View.Part(_pillars, i, GroundOrder + 1);
                    part.enabled = strength > 0 && !over;
                    if (!part.enabled) continue;
                    bool great = i == 0;
                    part.sprite = PillarOf((Mathf.FloorToInt(runs * 7) + i) % HydraWaterArt.PillarFrames);
                    float size = great ? 0.35f + 0.55f * comes + 0.5f * comes * comes * comes : 0.42f + 0.08f * i;
                    var stands = great ? new Vector3(0, 3.5f * comes, 0) : new Vector3(i == 1 ? -11.5f : 12.5f, i == 1 ? 11 : 9, 0);
                    part.transform.localPosition = Middle + stands + new Vector3(great ? 0 : 0.5f * Mathf.Sin(runs * 0.6f + i), 0, 0);
                    part.transform.localScale = new Vector3(size * (great ? 0.8f + 0.5f * comes : 1), size, 1);
                    part.color = new Color(1, 1, 1, strength * (great ? 0.35f + 0.4f * comes : 0.5f));
                }
                // The beast, on its head under its own feet.
                Lay(ref _beast, "Hydra in the lake", GroundOrder + 2);
                Body seen = null;
                foreach (var pair in View._hydras) if (pair.Value.Met && !pair.Value.Sunk) seen = pair.Key;
                _beast.enabled = strength > 0 && !over && seen != null;
                if (_beast.enabled)
                {
                    var shape = seen.Shape.transform;
                    _beast.sprite = seen.Shape.sprite;
                    _beast.flipY = true;
                    _beast.transform.position = shape.position + new Vector3(still ? 0 : 0.06f * Mathf.Sin(runs * 2.1f), -2 * BeastFeet, 0);
                    _beast.transform.localScale = shape.lossyScale;
                    _beast.color = new Color(0.4f, 0.64f, 0.62f, 0.62f * strength);
                }
                // Drops, one here and one there.
                for (int i = 0; i < 14; i++)
                {
                    var part = View.Part(_rings, i, GroundOrder + 3);
                    float turn = (still ? 0.5f : Since * 0.9f) + i * 0.377f, at = turn % 1 * 1.5f;
                    int round = Mathf.FloorToInt(turn), step = Mathf.FloorToInt(at * HydraWaterArt.RingFrames);
                    part.enabled = strength > 0 && !over && step < HydraWaterArt.RingFrames;
                    if (!part.enabled) continue;
                    part.sprite = RingOf(step);
                    part.transform.localPosition = Middle + new Vector3(((i * 7 + round * 3) * 0.618f % 1 - 0.5f) * 33, ((i * 5 + round * 11) * 0.414f % 1 - 0.5f) * 31, 0);
                    part.color = new Color(1, 1, 1, strength * 0.42f * (1 - at * 0.5f));
                }
                float gone = over ? (Time.time - _gone) / Struck : 2;
                for (int k = 0; k < 2; k++)
                    for (int q = 0; q < 4; q++)
                    {
                        var part = View.Part(_swells, k * 4 + q, GroundOrder + 4);
                        float late = gone * 1.25f - k * 0.25f;
                        part.enabled = late > 0 && late < 1;
                        if (!part.enabled) continue;
                        float size = 0.25f + 1.75f * (1 - (1 - late) * (1 - late));
                        part.sprite = SwellOf();
                        part.transform.localPosition = Middle;
                        part.transform.localRotation = Quaternion.Euler(0, 0, q * 90 + k * 31);
                        part.transform.localScale = new Vector3(size, size, 1);
                        part.color = new Color(1, 1, 1, Mathf.Clamp01((1 - late) * 2.2f) * (k == 0 ? 0.95f : 0.6f));
                    }
            }
        }

        // The mother_tide: behind a waterfall. It comes down before everything but the third of the round that the mouth that
        // is shut keeps, and there the stone is dry. At its end the last of the water goes by and there is no more.
        sealed class HydraBehindFalls : HydraPlace
        {
            const float RunsOut = 0.9f;
            readonly List<SpriteRenderer> _sheets = new List<SpriteRenderer>();
            SpriteRenderer _dry, _dry2;
            Vector2 _dryWay, _dryWay2;
            float _dries, _gone = -1;

            public HydraBehindFalls(WorldView view) : base(view, "mother_tide") { }

            public override Color Edge => new Color(0.5f, 0.95f, 0.84f);
            public override int Song => 2;
            public override bool Last(BossBeat beat) => beat.Id == "last";
            // Walls of water of their own (HydraTide), and the ebb goes the other way.
            public override bool Own(BossBeat beat) => beat.Id == "wave" || beat.Id == "round" || beat.Id == "ebb";

            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "hydrafalls", Style = LetterStyle.Heavy, MarginX = 28, MarginY = 22, Picture = HydraWaterArt.FallsName, Comes = new[] { 0, 0.05f, 0.1f, 0.15f, 0.21f, 0.5f, 0.62f },
                Band = false, High = 0.42f, Up = 0.56f, Drift = 0, Sounds = Sound.HydraWave, SoundsAt = 0,
            };

            static Sprite SheetOf(int kind) => Sprites.Centered($"fx/hydrafalls/sheet{kind}", () => HydraWaterArt.Sheet(kind));
            static Sprite DryOf() => Sprites.Get("fx/hydrafalls/dry", HydraWaterArt.DryStone, new Vector2(0, 0.5f));

            protected override void Plan()
            {
                Floor("hydrafalls", HydraWaterArt.FallsDeep, HydraWaterArt.FallsFloor);
                for (int i = 0; i < HydraWaterArt.SheetKinds; i++)
                {
                    int kind = i;
                    Ready(() => SheetOf(kind));
                }
                Ready(DryOf);
            }

            protected override void Begins() => (_gone, _dries) = (-1, 0);
            protected override void Ends(bool whole) => _gone = whole ? Time.time : -1;

            protected override void Moves(float strength)
            {
                base.Moves(strength);
                bool still = Settings.ReduceMotion, over = _gone >= 0;
                // The wave that comes next says which third is dry.
                float next = -1;
                HazardState wave = default;
                if (strength > 0 && !over)
                    foreach (var view in View._client.Hazards())
                    {
                        if (!View.HydraTwoMouths(view.State) || view.Progress >= 1 || View.SceneOf(view.State) != this) continue;
                        if (view.Progress > next) (next, wave) = (view.Progress, view.State);
                    }
                Vector2 one = default, two = default;
                int keeps = next >= 0 ? View.HydraDryWays(wave, out one, out two) : 0;
                if (keeps > 0) Turns(one, keeps == 2 ? two : one);
                _dries = Mathf.MoveTowards(_dries, keeps > 0 ? 1 : 0, Time.deltaTime * (keeps > 0 ? 5 : 3));
                DryThird(ref _dry, _dryWay, strength, true);
                DryThird(ref _dry2, _dryWay2, strength, _dryWay2 != _dryWay);
                float ends = over ? (Time.time - _gone) / RunsOut : 0;
                for (int i = 0; i < 30; i++)
                {
                    var part = View.Part(_sheets, i, GroundOrder + 2);
                    bool near = i % 3 == 0;
                    float run = (still ? 0 : Since) * (near ? 26 : 17) + i * 7.93f;
                    int round = Mathf.FloorToInt(run / 46);
                    var at = new Vector3(((i * 11 + round * 7) * 0.618f % 1 - 0.5f) * 38, 23 - run % 46, 0);
                    float shown = strength * Mathf.Clamp01((19.5f - Mathf.Abs(at.y)) / 3);
                    // Nothing more comes over the edge once it is done: the last of it passes from the top down.
                    if (over) shown = at.y > 20 - 44 * ends || ends >= 1 ? 0 : Mathf.Clamp01((19.5f - Mathf.Abs(at.y)) / 3);
                    if (_dries > 0)
                    {
                        // The foot of it is what is seen most.
                        var foot = new Vector2(at.x, at.y - 3);
                        if (Mathf.Max(foot.x * _dryWay.x + foot.y * _dryWay.y, foot.x * _dryWay2.x + foot.y * _dryWay2.y) > 0.47f * foot.magnitude) shown *= 1 - _dries;
                    }
                    part.enabled = shown > 0.01f;
                    if (!part.enabled) continue;
                    part.sprite = SheetOf((i + round) % HydraWaterArt.SheetKinds);
                    part.transform.localPosition = Middle + at;
                    part.transform.localScale = near ? new Vector3(1, 1.25f, 1) : Vector3.one;
                    part.color = new Color(1, 1, 1, shown * (near ? 0.62f : 0.4f));
                }
            }

            // Another third than the last one: it dries from nothing.
            void Turns(Vector2 one, Vector2 two)
            {
                if (one.x * _dryWay.x + one.y * _dryWay.y < 0.94f || two.x * _dryWay2.x + two.y * _dryWay2.y < 0.94f) (_dryWay, _dryWay2, _dries) = (one, two, 0);
            }

            void DryThird(ref SpriteRenderer part, Vector2 way, float strength, bool there)
            {
                Lay(ref part, "Dry third", GroundOrder + 1);
                part.enabled = there && strength > 0 && _dries > 0.01f;
                if (!part.enabled) return;
                part.sprite = DryOf();
                part.transform.localPosition = Middle;
                part.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
                part.color = new Color(1, 1, 1, strength * _dries);
            }
        }
    }
}
