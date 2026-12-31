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
            book.Add(new HydraWhirlpool(this));
        }

        // ---- The necks its finishers are made of: those that come up through the lake, and those that lie along it ----

        // One that has come up, or is on its way, and the stump it leaves. Its own heads are on the first of them (Head; it
        // has a picture of its own, HydraNeck); the others are of black water.
        sealed class HydraGrownNeck
        {
            public int Mark, Gen, Head = -1;
            public Vector3 At;
            public Vector3? From;
            public float Lands, Stays;
            public bool Root, Bites, Told, Broke;
        }

        // One that lies there: which way (degrees), whether it is of water.
        struct HydraLainNeck
        {
            public float Way, Lands;
            public bool Water;
        }

        const float HydraNeckComes = 0.22f, HydraNeckSinks = 0.3f;
        readonly List<HydraGrownNeck> _hydraGrown = new List<HydraGrownNeck>();
        readonly List<HydraLainNeck> _hydraLain = new List<HydraLainNeck>();
        // By the mark: which way round the lake goes, and the middles of what the necks keep dry (degrees).
        readonly Dictionary<int, int> _hydraTurns = new Dictionary<int, int>();
        readonly Dictionary<int, List<float>> _hydraLees = new Dictionary<int, List<float>>();
        readonly float[] _hydraHeadLands = new float[World.HydraHeads];
        readonly List<SpriteRenderer> _hydraRisers = new List<SpriteRenderer>(), _hydraStumps = new List<SpriteRenderer>(), _hydraLiers = new List<SpriteRenderer>();
        int _hydraGenBeat;

        static Sprite HydraRiserOf(int head, int step) => Sprites.Get($"fx/hydra/riser{head}{step}", () => HydraWaterArt.Wet(BlackHydraArt.DrawRiser(head, HydraRiserUps[step], -0.75f, 24, 1)), new Vector2(0.5f, BlackHydraArt.RiserFloor / (float)BlackHydraArt.RiserHeight));
        static readonly float[] HydraRiserUps = { 0.32f, 0.62f, 1 };
        static Sprite HydraStumpOf(bool root) => Sprites.Centered($"fx/hydra/stump{(root ? 1 : 0)}", () => HydraWaterArt.Stump(root));
        static Sprite HydraLierOf() => Sprites.Get("fx/hydra/lier", HydraWaterArt.Lier, new Vector2(0, 0.5f));

        // A mark of the black pillar: from which stump it grows, and whose head it carries (as World.BlackHydra.cs LaidPillar has it).
        void HydraSprouts(Hydra hydra, HazardState hazard, string beat, float lands)
        {
            int bites = beat == "fierce" ? 0 : beat == "sly" ? 1 : beat == "drowsy" ? 2 : -1;
            if (beat == "stem")
            {
                _hydraGrown.Clear();
                for (int i = 0; i < World.HydraHeads; i++) _hydraHeadLands[i] = -99;
            }
            else if (bites < 0 && beat != "twin" && beat != "four" && beat != "eight" && beat != "split") return;
            var last = _hydraGrown.Count == 0 ? null : _hydraGrown[_hydraGrown.Count - 1];
            bool same = last != null && (hazard.Beat == _hydraGenBeat || bites >= 0 && last.Bites);
            _hydraGenBeat = hazard.Beat;
            var one = new HydraGrownNeck { Mark = hazard.Id, Gen = last == null ? 0 : same ? last.Gen : last.Gen + 1, At = At3(hazard.Position), Lands = lands, Root = last == null, Bites = bites >= 0, Stays = bites >= 0 ? 0.75f : 0.6f };
            int nth = 0, olds = 0;
            foreach (var other in _hydraGrown) if (other.Gen == one.Gen) nth++;
            float nearest = float.MaxValue;
            foreach (var other in _hydraGrown)
            {
                if (other.Gen != one.Gen - 1) continue;
                float far = Vector3.Distance(other.At, one.At);
                if (one.Bites ? far < nearest : olds == nth / 2) (one.From, nearest) = (other.At, far);
                olds++;
            }
            if (bites >= 0) one.Head = (hydra.Cut >> bites & 1) == 0 ? bites : -1;
            else
                for (int i = 0; i < World.HydraHeads && one.Head < 0; i++)
                    if ((hydra.Cut >> i & 1) == 0 && _hydraHeadLands[i] < Time.time + 0.05f) one.Head = i;
            if (one.Head >= 0) _hydraHeadLands[one.Head] = lands;
            _hydraGrown.Add(one);
        }

        // Which of them came up last: the ones it leaves dry at the first pour.
        int HydraNewest()
        {
            int newest = -1;
            foreach (var one in _hydraGrown) if (one.Lands <= Time.time + 0.05f) newest = Mathf.Max(newest, one.Gen);
            return newest;
        }

        // A mark of the mother's tide: where its necks lie now, which way the lake goes round, and what they keep off.
        void HydraLies(HazardState hazard, string beat, bool first, float lands)
        {
            float way = hazard.Direction.Angle * Mathf.Rad2Deg;
            switch (beat)
            {
                case "neck": case "fork": case "alone":
                    if (first) _hydraLain.Clear();
                    _hydraLain.Add(new HydraLainNeck { Way = way, Lands = lands, Water = beat == "fork" && _hydraLain.Count % 2 == 1 });
                    break;
                case "drag":
                {
                    // Its fan's middle is half the way it goes.
                    int near = -1;
                    for (int i = 0; i < _hydraLain.Count; i++) if (near < 0 || Mathf.Abs(Mathf.DeltaAngle(_hydraLain[i].Way, way)) < Mathf.Abs(Mathf.DeltaAngle(_hydraLain[near].Way, way))) near = i;
                    if (near < 0) break;
                    var neck = _hydraLain[near];
                    float goes = Mathf.DeltaAngle(neck.Way, way);
                    _hydraTurns[hazard.Id] = goes < 0 ? -1 : 1;
                    neck.Way = way + goes;
                    _hydraLain[near] = neck;
                    break;
                }
                case "whirl": case "whirl2": case "whirl3": case "last":
                {
                    var lees = new List<float>();
                    int turn = 1;
                    foreach (var view in _client.Hazards())
                    {
                        var safe = view.State;
                        if (safe.Warning != AttackWarning.Safe || safe.Shape != HazardShape.Cone || safe.Cause != hazard.Cause || Mathf.Abs(safe.TicksLeft - hazard.TicksLeft) > 2) continue;
                        float middle = safe.Direction.Angle * Mathf.Rad2Deg;
                        lees.Add(middle);
                        foreach (var neck in _hydraLain)
                        {
                            float off = Mathf.DeltaAngle(neck.Way, middle);
                            if (Mathf.Abs(Mathf.Abs(off) - safe.Width / 2) < 2) turn = off < 0 ? -1 : 1;
                        }
                    }
                    _hydraTurns[hazard.Id] = turn;
                    _hydraLees[hazard.Id] = lees;
                    break;
                }
            }
        }

        void HydraNecksGone()
        {
            foreach (var part in _hydraRisers) part.enabled = false;
            foreach (var part in _hydraStumps) part.enabled = false;
            foreach (var part in _hydraLiers) part.enabled = false;
        }

        void GrowHydraNecks(Body body, Hydra hydra)
        {
            HydraNecksGone();
            if (_hydraTurns.Count > 60) _hydraTurns.Clear();
            if (_hydraLees.Count > 60) _hydraLees.Clear();
            string attack = body.BossAttack?.Id;
            float now = Time.time;
            // A finisher's first mark is on the floor a moment before its body is told of the attack: what is still to come stays.
            if (attack != "black_pillar" && _hydraGrown.Count > 0 && _hydraGrown[_hydraGrown.Count - 1].Lands < now) _hydraGrown.Clear();
            if (attack != "mother_tide" && _hydraLain.Count > 0 && _hydraLain[_hydraLain.Count - 1].Lands < now) _hydraLain.Clear();
            int newest = HydraNewest();
            for (int i = 0; i < _hydraGrown.Count; i++)
            {
                var one = _hydraGrown[i];
                float since = now - one.Lands;
                if (one.Head >= 0 && !one.Told && since > -0.25f)
                {
                    // The head goes down where it was and comes up here.
                    one.Told = true;
                    var neck = hydra.Necks[one.Head];
                    (neck.Hole, neck.Opens, neck.Yaw) = (one.At, one.Lands, hydra.Yaw);
                    hydra.Motion.Grows(one.Head, Mathf.Max(0, -since), one.Stays);
                }
                float up = since < 0 ? 1 + since / HydraNeckComes : 1 - (since - one.Stays) / HydraNeckSinks;
                if (one.Head < 0 && up > 0)
                {
                    var part = Part(_hydraRisers, i, 0);
                    int step = up > 0.75f ? 2 : up > 0.4f ? 1 : 0;
                    part.sprite = HydraRiserOf(i % 3, step);
                    part.flipX = _client.Position.X < one.At.x;
                    part.transform.localPosition = one.At;
                    part.sortingOrder = FootOrder(one.At.y);
                    part.color = new Color(1, 1, 1, since > one.Stays ? 0.8f : 1);
                }
                if (since > one.Stays && !one.Broke)
                {
                    // What was over the stump goes back to water.
                    one.Broke = true;
                    Chips(one.At + new Vector3(0, 1.6f, 0), Vector3.down, FxRamp.Blackwater, 10, 30, 220);
                    Chips(one.At, Vector3.up, FxRamp.Lake, 5, 24, 120);
                }
                // The stumps that hold the lake off: the newest till others come up, the first of all till the very end.
                if (since < 0 || !one.Root && one.Gen != newest) continue;
                var stump = Part(_hydraStumps, i, 0);
                stump.sprite = HydraStumpOf(one.Root);
                stump.transform.localPosition = one.At;
                stump.sortingOrder = ScarOrder + 2;
                stump.color = new Color(1, 1, 1, Mathf.Clamp01(since * 6));
            }
            for (int i = 0; i < _hydraLain.Count; i++)
            {
                var one = _hydraLain[i];
                float comes = (now - one.Lands) / 0.16f + 1;
                if (!one.Water || comes <= 0) continue;
                var part = Part(_hydraLiers, i, 0);
                part.sprite = HydraLierOf();
                part.transform.localPosition = body.Position;
                part.transform.localRotation = Quaternion.Euler(0, 0, one.Way);
                part.transform.localScale = new Vector3(Mathf.Clamp01(comes), 1, 1);
                part.sortingOrder = ScarOrder + 3;
                part.color = Color.white;
            }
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

        // The black_pillar: the lake lies still, and whatever comes up through it stands in it on its head; and the pillar that
        // is on its way down, longer each second. Then it is there, and the lake goes to rings.
        sealed class HydraMirror : HydraPlace
        {
            const float Lands = 11.4f, Struck = 1.1f;
            readonly List<SpriteRenderer> _rings = new List<SpriteRenderer>(), _swells = new List<SpriteRenderer>(), _pillars = new List<SpriteRenderer>(), _hung = new List<SpriteRenderer>();
            float _gone = -1;

            public HydraMirror(WorldView view) : base(view, "black_pillar") { }

            public override Color Edge => new Color(0.36f, 0.78f, 0.74f);
            public override bool Last(BossBeat beat) => beat.Id == "fall";
            // The downpour is over the whole of it: a surge as wide would hide where the next one leaves off.
            public override bool Own(BossBeat beat) => beat.Id == "pour" || beat.Id == "fall";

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
                for (int i = 0; i < 9; i++)
                {
                    int of = i;
                    Ready(() => HydraRiserOf(of / 3, of % 3));
                }
                Ready(() => HydraStumpOf(true));
                Ready(() => HydraStumpOf(false));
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
                // The necks, each on its head under its own hole.
                int hung = 0;
                void Hang(SpriteRenderer neck, Vector3 floor)
                {
                    var part = View.Part(_hung, hung++, GroundOrder + 2);
                    part.sprite = neck.sprite;
                    (part.flipX, part.flipY) = (neck.flipX, true);
                    // Its foot is on the floor both ways; a sprite turns over about its own pivot.
                    part.transform.position = new Vector3(neck.transform.position.x + (still ? 0 : 0.06f * Mathf.Sin(runs * 2.1f + hung)), 2 * floor.y - neck.transform.position.y, 0);
                    part.color = new Color(0.4f, 0.64f, 0.62f, 0.5f * strength);
                }
                if (strength > 0 && !over)
                {
                    foreach (var part in View._hydraRisers) if (part.enabled) Hang(part, part.transform.position);
                    foreach (var pair in View._hydras)
                        foreach (var neck in pair.Value.Necks)
                            if (neck.Up && neck.Renderer != null) Hang(neck.Renderer, neck.Renderer.transform.position - new Vector3(0, (BlackHydraArt.RiserHeight / 2f - BlackHydraArt.RiserFloor) / Sprites.PixelsPerUnit, 0));
                }
                for (int i = hung; i < _hung.Count; i++) _hung[i].enabled = false;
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

        // The mother_tide: the lake gone round about her, the way the next whirl goes, faster as it comes on. Behind every neck
        // that lies in it (in its lee) the bed is dry. At its end the last of it runs out along the rim and there is no more.
        sealed class HydraWhirlpool : HydraPlace
        {
            const float RunsOut = 0.9f;
            const float Arms = 4;
            readonly List<SpriteRenderer> _arms = new List<SpriteRenderer>(), _lees = new List<SpriteRenderer>();
            float _turn, _gone = -1;
            int _way = 1;

            public HydraWhirlpool(WorldView view) : base(view, "mother_tide") { }

            public override Color Edge => new Color(0.5f, 0.95f, 0.84f);
            public override bool Last(BossBeat beat) => beat.Id == "last";
            // Water that goes round, not out (HydraWhirl).
            public override bool Own(BossBeat beat) => beat.Id == "whirl" || beat.Id == "whirl2" || beat.Id == "whirl3" || beat.Id == "last";

            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "hydrafalls", Style = LetterStyle.Heavy, MarginX = 28, MarginY = 22, Picture = HydraWaterArt.FallsName, Comes = new[] { 0, 0.05f, 0.1f, 0.15f, 0.21f, 0.5f, 0.62f },
                Band = false, High = 0.42f, Up = 0.56f, Drift = 0, Sounds = Sound.HydraWave, SoundsAt = 0,
            };

            static Sprite ArmOf() => Sprites.Get("fx/hydrawhirl/arm", HydraWaterArt.Arm, Vector2.zero);
            static Sprite LeeOf(bool wide) => Sprites.Get($"fx/hydrawhirl/lee{(wide ? 1 : 0)}", () => HydraWaterArt.LeeStone(wide ? World.LeeWide : World.LeeNarrow), new Vector2(0, 0.5f));

            protected override void Plan()
            {
                Floor("hydrawhirl", HydraWaterArt.WhirlDeep, HydraWaterArt.WhirlFloor);
                Ready(ArmOf);
                Ready(() => LeeOf(true));
                Ready(() => LeeOf(false));
                Ready(HydraLierOf);
            }

            protected override void Begins() => (_gone, _turn, _way) = (-1, 0, 1);
            protected override void Ends(bool whole) => _gone = whole ? Time.time : -1;

            protected override void Moves(float strength)
            {
                base.Moves(strength);
                bool still = Settings.ReduceMotion, over = _gone >= 0;
                // The whirl that comes next: how near, and which way round it goes.
                float next = 0, left = float.MaxValue;
                int lees = 0;
                if (strength > 0 && !over)
                    foreach (var view in View._client.Hazards())
                    {
                        var state = view.State;
                        if (view.Progress >= 1 || View.SceneOf(state) != this) continue;
                        if (state.Warning == AttackWarning.Safe && state.Shape == HazardShape.Cone)
                        {
                            var part = View.Part(_lees, lees++, GroundOrder + 3);
                            part.sprite = LeeOf(state.Width > (World.LeeWide + World.LeeNarrow) / 2);
                            part.transform.localPosition = Middle;
                            part.transform.localRotation = Quaternion.Euler(0, 0, state.Direction.Angle * Mathf.Rad2Deg);
                            part.color = new Color(1, 1, 1, strength * Mathf.Clamp01(view.Progress * 4));
                        }
                        else if (View._hydraLees.ContainsKey(state.Id) && state.TicksLeft < left) (next, left, _way) = (view.Progress, state.TicksLeft, View._hydraTurns[state.Id]);
                    }
                for (int i = lees; i < _lees.Count; i++) _lees[i].enabled = false;
                if (!still) _turn += _way * Time.deltaTime * (over ? 60 : 34 + 190 * next * next);
                // In steps, as everything drawn here goes.
                float turned = Mathf.Floor(_turn / 4) * 4, ends = over ? (Time.time - _gone) / RunsOut : 0;
                for (int i = 0; i < Arms; i++)
                {
                    var part = View.Part(_arms, i, GroundOrder + 2);
                    part.enabled = strength > 0 && ends < 1;
                    if (!part.enabled) continue;
                    part.sprite = ArmOf();
                    part.transform.localPosition = Middle;
                    part.transform.localRotation = Quaternion.Euler(0, 0, turned + i * 360 / Arms);
                    // Under the green it is only the way it goes round: thinner, or it is read before the ways out are.
                    // Its hollow side is ahead: the other way round it is turned over.
                    part.transform.localScale = new Vector3(1 + 0.3f * ends, _way * (1 + 0.3f * ends), 1);
                    part.color = new Color(1, 1, 1, strength * (over ? 1 - ends : lees > 0 ? 0.22f + 0.22f * next : 0.5f));
                }
            }
        }
    }
}
