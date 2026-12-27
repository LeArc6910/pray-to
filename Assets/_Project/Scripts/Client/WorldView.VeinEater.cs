using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The vein eater on the beats of his attacks (Docs/Bosses.md, 그룸): the ore in his belly shown on him and going
    // round him, his drills up and down again for each beat, and what each ore does where it lands. The rules are
    // World.VeinEater.cs. ----
    sealed partial class WorldView
    {
        const string VeinId = "vein_eater";
        const float VeinOneBeat = 0.22f;
        const int LodePieces = 4;
        // How long before a blow he is up out of the ground for it.
        const float VeinComesUp = 0.3f;
        // How long before a piece of his tunnel breaks he is under it, and how long going down takes him.
        const float VeinDigsBefore = 0.35f, VeinGoesDown = 0.45f;

        readonly List<VeinStroke> _veinStrokes = new List<VeinStroke>();
        readonly List<(int Id, float Lands, Vector3 At)> _veinDigs = new List<(int, float, Vector3)>();
        readonly HashSet<int> _veinSeen = new HashSet<int>();
        readonly Dictionary<int, float> _veinStruck = new Dictionary<int, float>();
        readonly List<SpriteRenderer> _lode = new List<SpriteRenderer>();
        VeinOre _veinOre;
        float _veinOreSince = -10;

        // For the playtests: the ore shown on him, and beats landed.
        public VeinOre VeinOreShown => _veinOre;
        public int VeinBlows { get; private set; }

        // What he has in him: his belly's lode says it (PropKind.Lode); before he has struck at all, the phase's own.
        VeinOre VeinOreNow(int phase) => VeinLode(out var ore) ? ore : (VeinOre)Mathf.Clamp(phase, 1, 3);

        bool VeinLode(out VeinOre ore)
        {
            ore = default;
            foreach (var prop in _client.Props())
                if (prop.Kind == PropKind.Lode)
                {
                    ore = OreOfProp(prop);
                    return true;
                }
            return false;
        }

        // Which ore a vein or the lode is (World.BossGimmick.cs, PropMark).
        static VeinOre OreOfProp(PropState prop) => (VeinOre)Mathf.Clamp(prop.Mark >> 1, 0, 3);

        // The marks on the floor made into blows to come. Ones called off are dropped.
        void TrackVeinStrokes()
        {
            float now = Time.time;
            _veinSeen.Clear();
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                var (boss, attack) = BlowOf(hazard);
                if (boss != VeinId || !(BeatOf(hazard) is BossBeat beat)) continue;
                float lands = now + (1 - view.Progress) * hazard.Duration / World.TicksPerSecond;
                if (beat.Id == "dig")
                {
                    // His tunnel, piece by piece (TunnelHead); not a blow for each.
                    if (!_veinDigs.Any(d => d.Id == hazard.Id)) _veinDigs.Add((hazard.Id, lands, new Vector3(hazard.Position.X, hazard.Position.Y, 0)));
                    continue;
                }
                _veinSeen.Add(hazard.Cause * 256 + hazard.Beat);
                if (_veinStrokes.Any(s => s.Cause == hazard.Cause && Mathf.Abs(s.Lands - lands) < VeinOneBeat)) continue;
                var blow = VeinEaterArt.BlowOfBeat(attack, beat.Id);
                _veinStrokes.Add(new VeinStroke(hazard.Cause, hazard.Beat, now, lands, blow, blow == VeinPose.Swipe ? hazard.Direction : Vec2.Zero));
            }
            _veinStrokes.RemoveAll(s => now > s.Lands + 1.2f || s.Lands > now + 0.1f && !_veinSeen.Contains(s.Cause * 256 + s.Beat));
            _veinStrokes.Sort((a, b) => a.Lands.CompareTo(b.Lands));
            _veinDigs.RemoveAll(d => now > d.Lands + 0.8f);
            _veinDigs.Sort((a, b) => a.Lands.CompareTo(b.Lands));
        }

        // He is digging along now, and is not just about to strike or striking.
        bool VeinDigging()
        {
            float now = Time.time;
            foreach (var stroke in _veinStrokes)
                if (stroke.Lands > now - 0.1f && stroke.Lands < now + VeinComesUp) return false;
            foreach (var (_, lands, _) in _veinDigs)
                if (lands > now - 0.18f && lands < now + VeinDigsBefore) return true;
            return false;
        }

        // Where he is under the ground: on his way from the piece of the tunnel last broken through to the next.
        Vector3 TunnelHead(Vector3 from)
        {
            float now = Time.time, left = now - 0.5f;
            foreach (var (_, lands, at) in _veinDigs)
            {
                if (lands > now) return Vector3.Lerp(from, at, Mathf.Clamp01((now - left) / Mathf.Max(0.05f, lands - left)));
                (from, left) = (at, lands);
            }
            return from;
        }

        // ---- his furrows (World.VeinEater.cs lays them on the floor, BossFloor.Dug; Art/VeinEaterArt.Earth.cs) ----

        sealed class Trench
        {
            public SpriteRenderer Renderer;
            public int Around;
            public float Since, GoneAt = -1;
        }

        readonly Dictionary<(int X, int Y), Trench> _trenches = new Dictionary<(int X, int Y), Trench>();
        readonly List<(int X, int Y)> _trenchesGone = new List<(int X, int Y)>();
        readonly List<BossFloor> _trenchRead = new List<BossFloor>();
        // Under the scars, so that a furrow is seen to have been struck again.
        const int TrenchOrder = ScarOrder - 3;
        const float TrenchCloses = 0.6f;

        // For the playtests: tiles of open furrow shown.
        public int TrenchTiles => _trenches.Values.Count(t => t.GoneAt < 0);

        void DrawTrenches()
        {
            var floors = _client.BossFloors;
            bool changed = floors.Count != _trenchRead.Count;
            foreach (var floor in floors) changed |= !_trenchRead.Contains(floor);
            if (changed)
            {
                _trenchRead.Clear();
                foreach (var floor in floors) _trenchRead.Add(floor);
                ReadTrenches();
            }
            DrawHavens();
            if (_trenches.Count == 0) return;
            _trenchesGone.Clear();
            foreach (var pair in _trenches)
            {
                var one = pair.Value;
                if (one.GoneAt >= 0)
                {
                    // Trodden level again.
                    float closing = (Time.time - one.GoneAt) / TrenchCloses;
                    if (closing < 1)
                    {
                        one.Renderer.color = new Color(1, 1, 1, 1 - closing);
                        continue;
                    }
                    Object.Destroy(one.Renderer.gameObject);
                    _trenchesGone.Add(pair.Key);
                }
                else one.Renderer.color = new Color(1, 1, 1, Mathf.Clamp01((Time.time - one.Since) / 0.12f));
            }
            foreach (var key in _trenchesGone) _trenches.Remove(key);
        }

        void ReadTrenches()
        {
            var open = new HashSet<(int X, int Y)>();
            foreach (var floor in _trenchRead)
                for (int y = floor.Bottom; y < floor.Bottom + floor.Height; y++)
                    for (int x = floor.Left; x < floor.Left + floor.Width; x++)
                        if (floor.At(x, y) == BossFloor.Dug) open.Add((x, y));
            foreach (var pair in _trenches)
                if (pair.Value.GoneAt < 0 && !open.Contains(pair.Key)) pair.Value.GoneAt = Time.time;
            foreach (var (x, y) in open)
            {
                int around = 0;
                for (int i = 0; i < Around.Length; i++)
                    if (open.Contains((x + Around[i].X, y + Around[i].Y))) around |= 1 << i;
                if (!_trenches.TryGetValue((x, y), out var one))
                {
                    _trenches[(x, y)] = one = new Trench { Renderer = Renderer(_root.transform, "Trench", null, Color.clear), Since = Time.time, Around = -1 };
                    one.Renderer.sortingOrder = TrenchOrder;
                    one.Renderer.transform.localPosition = new Vector3(x + 0.5f, y + 0.5f, 0);
                }
                one.GoneAt = -1;
                if (one.Around == around) continue;
                one.Around = around;
                int variant = (int)((uint)(x * 73856093 ^ y * 19349663) % VeinEaterArt.TrenchVariants);
                one.Renderer.sprite = Sprites.Centered($"vein/trench/{around}/{variant}", () => VeinEaterArt.Trench(around, variant));
            }
        }

        static readonly (int X, int Y)[] Around = { (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1), (0, -1), (1, -1) };

        // His pose for the blows on their way, turned to the one he swings; how long until the next lands.
        bool VeinStrokePose(ref int sector, ref VeinLook look, ref float lands)
        {
            bool struck = VeinEaterArt.StrokeFrame(_veinStrokes, Time.time, out var pose, out int at, out var stroke, out float left);
            lands = left;
            if (VeinDigging())
            {
                look = new VeinLook(VeinPose.Dig, 0);
                return true;
            }
            if (!struck) return false;
            // Down into the ground first when he digs before he strikes: in it by the time the first of his tunnel breaks.
            float now = Time.time;
            if (stroke.Lands > now)
                foreach (var (_, breaks, _) in _veinDigs)
                {
                    if (breaks <= now) continue;
                    if (breaks > stroke.Lands) break;
                    float down = 1 - (breaks - VeinDigsBefore - now) / VeinGoesDown;
                    if (down < 0) return false;
                    int count = VeinEaterArt.FramesOf(VeinPose.Sink);
                    look = new VeinLook(VeinPose.Sink, Mathf.Clamp(Mathf.FloorToInt(down * count), 0, count - 1));
                    return true;
                }
            look = new VeinLook(pose, at);
            if (stroke.Way.Length > 0.3f) sector = SectorOf(stroke.Way);
            return true;
        }

        // Four pieces of the ore going round him, those behind him hidden by him. A new one eaten flies in to him.
        void DrawLode(Body body, EntityView view, bool under)
        {
            var ore = VeinOreNow(view.Phase);
            if (ore != _veinOre)
            {
                bool ate = _veinOre != VeinOre.None && Time.time - _veinOreSince > 0.5f;
                _veinOre = VeinEaterArt.Eaten = ore;
                _veinOreSince = Time.time;
                if (ate)
                {
                    var belly = body.Position + new Vector3(0, 0.9f, 0);
                    Hear(Sound.VeinSwallow, body.Position);
                    AddFlash(belly, 2.4f, OreLight(ore), FlashKind.Ring);
                    Chips(belly, Vector3.up, OreRamp(ore), 9, 60);
                }
            }
            // They go with his body when it goes.
            _lode.RemoveAll(one => one == null);
            while (_lode.Count < LodePieces) _lode.Add(Renderer(body.Root.transform, "Lode", OreSprite(ore, 0), Color.white));
            float fresh = Mathf.Clamp01((Time.time - _veinOreSince) / 0.5f);
            // Coal hardly moves, iron goes round heavily, crystal fast: the same as its beats.
            float speed = ore == VeinOre.Crystal ? 3.4f : ore == VeinOre.Iron ? 1.6f : 0.8f, reach = 1.45f + 2.2f * (1 - fresh) * (1 - fresh);
            bool shown = !under && !view.IsDead && body.BossState != BossState.Dormant && !Entering(body);
            for (int i = 0; i < _lode.Count; i++)
            {
                var piece = _lode[i];
                piece.enabled = shown;
                if (!shown) continue;
                float turn = Time.time * speed + i * Mathf.PI * 2 / LodePieces, depth = Mathf.Sin(turn);
                piece.sprite = OreSprite(ore, Mathf.FloorToInt(Time.time * 7 + i) & 3);
                piece.transform.position = body.Position + new Vector3(Mathf.Cos(turn) * reach, 0.75f + depth * reach * 0.36f + Mathf.Sin(Time.time * 3 + i) * 0.05f, 0);
                piece.sortingOrder = body.Shape.sortingOrder + (depth > 0 ? -1 : 1);
            }
        }

        static Sprite OreSprite(VeinOre ore, int frame) => Sprites.Centered($"fx/lode/{ore}/{frame}", () => VeinEaterArt.OrePiece(ore, frame));

        static Sprite OreVeinSprite(VeinOre ore, int frame, int cracks) => Sprites.Get($"fx/prop/Vein/{ore}/{frame}/{cracks}",
            () => VeinEaterArt.Vein(ore, frame, cracks), new Vector2(0.5f, GroundArt.PropPivot(PropKind.Vein)));

        static FxRamp OreRamp(VeinOre ore) => ore == VeinOre.Crystal ? FxRamp.Spirit : ore == VeinOre.Coal ? FxRamp.Fire : FxRamp.Steel;

        static Color OreLight(VeinOre ore) => ore == VeinOre.Crystal ? new Color(0.5f, 0.95f, 0.86f) : ore == VeinOre.Coal ? new Color(1, 0.45f, 0.18f) : new Color(0.86f, 0.91f, 1);

        // Where one of his beats lands. A beat of many marks is heard and felt once.
        bool VeinBeatLanded(HazardState hazard, BossBeat beat)
        {
            var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
            bool once = KyleOnce(_veinStruck, hazard.Cause * 256 + hazard.Beat, 0.2f);
            if (once) VeinBlows++;
            // What only a finisher does has a picture of its own (WorldView.VeinEater.Ultimates.cs).
            bool place = SceneOf(hazard) is VeinPlace;
            if (place && ((VeinPlace)SceneOf(hazard)).Landed(hazard, beat, once)) return true;
            var ore = World.OreOf(beat);
            // Near its size: its own shape, thrown over all of it.
            var c = SurgeContext(hazard, beat);
            // In a finisher's place the floor is its own: his scars go off it soon.
            BlastLanded(hazard, FxRamp.Dust, sparks: false, light: false, wave: false, scars: place ? 0.8f : 0);
            bool claw = VeinEaterArt.IsClaw(beat.Id);
            // What the furrow of his claw glitters with.
            if (claw) c.Ramp = ore == VeinOre.None ? FxRamp.Dust : OreRamp(ore);
            AddBossFx(claw ? BossFx.VeinClaw : ore switch
            {
                VeinOre.Iron => BossFx.VeinIron,
                VeinOre.Crystal => BossFx.VeinCrystal,
                VeinOre.Coal => BossFx.VeinCoal,
                _ => EarthOf(beat.Id),
            }, at, c);
            if (beat.Id == "ironlump" && AttackOf(hazard)?.Beats.FirstOrDefault(b => b.Of == beat.Id) is BossBeat burst)
            {
                // It lies there until the beat that bursts it.
                c.Progress = burst.At + burst.Tell - beat.At - beat.Tell;
                AddBossFx(BossFx.VeinLump, at, c);
            }
            if (beat.Id == "paw")
                // The drills across the wedge: sparks where they bite.
                Chips(at + new Vector3(hazard.Direction.X, hazard.Direction.Y, 0) * hazard.Size * 0.4f, Vector3.up, FxRamp.Gold, 6, 34);
            if (!once) return true;
            var (stop, shake) = beat.Id == "dig" ? (0f, 0.12f) : ore switch
            {
                VeinOre.Iron => (0.09f, 0.5f),
                VeinOre.Crystal => (0f, 0.14f),
                VeinOre.Coal => (0.06f, 0.55f),
                _ => (0.03f, 0.24f),
            };
            if (Settings.ScreenShake)
            {
                if (Feel.HitStop) _hitStop = Mathf.Max(_hitStop, stop);
                _shake = Mathf.Max(_shake, shake);
            }
            Hear(ore switch
            {
                VeinOre.Iron => Sound.VeinIron,
                VeinOre.Crystal => Sound.VeinCrystal,
                VeinOre.Coal => Sound.VeinCoal,
                _ => beat.Id == "dig" ? Sound.VeinDig : beat.Id == "fall" || beat.Id == "pair" ? Sound.VeinFall : beat.Id == "rise" ? Sound.Boom : Sound.Break,
            }, at, ore == VeinOre.None ? 0.8f : 1);
            return true;
        }

        // What the ground itself does under a beat with none of the ore in it.
        static BossFx EarthOf(string beat) => beat switch
        {
            "dig" => BossFx.VeinDig,
            "fall" => BossFx.VeinFall,
            "pair" => BossFx.VeinFall,
            "spray" => BossFx.VeinSpray,
            "mouth" => BossFx.VeinBurst,
            "bursthole" => BossFx.VeinBurst,
            "root" => BossFx.VeinBurst,
            "heave" => BossFx.VeinBurst,
            "screw" => BossFx.VeinBurst,
            "heart" => BossFx.VeinBurst,
            "grab" => BossFx.VeinBurst,
            "snatch" => BossFx.VeinBurst,
            "rise" => BossFx.VeinBurst,
            "risebank" => BossFx.VeinBurst,
            _ => BossFx.VeinRoof,
        };

        // ---- his beetles, each with the ore it is bringing him on its back ----

        sealed class Load
        {
            public SpriteRenderer Renderer;
            public int Seen;
        }

        readonly Dictionary<int, Load> _loads = new Dictionary<int, Load>();
        readonly List<int> _loadsGone = new List<int>();

        // For the playtests: beetles seen carrying.
        public int LoadsShown => _loads.Count;

        void DrawLoads()
        {
            if (_bossInView?.Id == VeinId)
                foreach (var body in _others.Values)
                {
                    int id = body.EntityId;
                    if (body.Kind != BodyKind.Monster || body.Id != "cave_beetle" || body.Shape == null || !body.Shape.enabled) continue;
                    if (!_loads.TryGetValue(id, out var load)) _loads[id] = load = new Load { Renderer = Renderer(_root.transform, "Load", null, Color.white) };
                    load.Seen = Time.frameCount;
                    load.Renderer.sprite = OreSprite(World.OreOn(id), Mathf.FloorToInt(Time.time * 5 + id) & 3);
                    load.Renderer.sortingOrder = body.Shape.sortingOrder + 1;
                    load.Renderer.transform.position = body.Position + new Vector3(0, 0.62f + 0.05f * Mathf.Sin(Time.time * 9 + id), 0);
                }
            if (_loads.Count == 0) return;
            _loadsGone.Clear();
            foreach (var pair in _loads)
                if (pair.Value.Seen != Time.frameCount)
                {
                    Object.Destroy(pair.Value.Renderer.gameObject);
                    _loadsGone.Add(pair.Key);
                }
            foreach (int id in _loadsGone) _loads.Remove(id);
        }
    }
}
