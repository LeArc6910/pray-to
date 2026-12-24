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

        readonly List<VeinStroke> _veinStrokes = new List<VeinStroke>();
        readonly HashSet<int> _veinSeen = new HashSet<int>();
        readonly Dictionary<int, float> _veinStruck = new Dictionary<int, float>();
        readonly List<SpriteRenderer> _lode = new List<SpriteRenderer>();
        VeinOre _veinOre;
        float _veinOreSince = -10;

        // For the playtests: the ore shown on him, and beats landed.
        public VeinOre VeinOreShown => _veinOre;
        public int VeinBlows { get; private set; }

        // What he has in him: his belly's lode says it (PropKind.Lode); before he has struck at all, the phase's own.
        VeinOre VeinOreNow(int phase)
        {
            foreach (var prop in _client.Props())
                if (prop.Kind == PropKind.Lode) return OreOfProp(prop);
            return (VeinOre)Mathf.Clamp(phase, 1, 3);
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
                _veinSeen.Add(hazard.Cause * 256 + hazard.Beat);
                float lands = now + (1 - view.Progress) * hazard.Duration / World.TicksPerSecond;
                if (_veinStrokes.Any(s => s.Cause == hazard.Cause && Mathf.Abs(s.Lands - lands) < VeinOneBeat)) continue;
                var blow = VeinEaterArt.BlowOfBeat(attack, beat.Id);
                _veinStrokes.Add(new VeinStroke(hazard.Cause, hazard.Beat, now, lands, blow, blow == VeinPose.Swipe ? hazard.Direction : Vec2.Zero));
            }
            _veinStrokes.RemoveAll(s => now > s.Lands + 1.2f || s.Lands > now + 0.1f && !_veinSeen.Contains(s.Cause * 256 + s.Beat));
            _veinStrokes.Sort((a, b) => a.Lands.CompareTo(b.Lands));
        }

        // His pose for the blows on their way, turned to the one he swings.
        bool VeinStrokePose(ref int sector, ref VeinPose pose, ref int frame)
        {
            if (!VeinEaterArt.StrokeFrame(_veinStrokes, Time.time, out var struck, out int at, out var stroke)) return false;
            (pose, frame) = (struck, at);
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
            var ore = World.OreOf(beat);
            // Near its size: its own shape, thrown over all of it.
            var c = SurgeContext(hazard, beat);
            BlastLanded(hazard, FxRamp.Dust, sparks: false, light: false, wave: false);
            AddBossFx(ore switch
            {
                VeinOre.Iron => BossFx.VeinIron,
                VeinOre.Crystal => BossFx.VeinCrystal,
                VeinOre.Coal => BossFx.VeinCoal,
                _ => BossFx.VeinRoof,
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
            var (stop, shake) = ore switch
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
                _ => Sound.Break,
            }, at, ore == VeinOre.None ? 0.8f : 1);
            return true;
        }
    }
}
