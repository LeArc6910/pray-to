using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The lava titan on the beats of its attacks (Docs/Bosses.md 용암 거인): its boulders falling, standing, bowled
    // and split, and its heat running out over the hall till a stone stops it. The rules are World.LavaTitan.cs; the
    // stones come as props, the strips behind them as safe marks. ----
    sealed partial class WorldView
    {
        const string TitanId = "lava_titan";
        const float TitanOneBeat = 0.25f, TitanRollSpeed = 46;
        // Tongues of heat drawn round where one breaks out.
        const int TitanTongues = 14;

        readonly List<TitanStroke> _titanStrokes = new List<TitanStroke>();
        readonly HashSet<int> _titanSeen = new HashSet<int>();
        readonly Dictionary<int, float> _titanStruck = new Dictionary<int, float>();

        // The shade behind each stone for a heat to come: the stone it starts at, its way, its half width, when it burns.
        readonly Dictionary<int, (int Cause, Vector3 At, Vector3 Way, float Half, float Lands)> _titanShades = new Dictionary<int, (int, Vector3, Vector3, float, float)>();

        sealed class TitanStone
        {
            public SpriteRenderer Renderer;
            // Where it is drawn, on its way to where it is.
            public Vector3 At, Goal;
            public float Rolled, Hot;
            public int Way;
            // What is left of it (LavaTitanArt.Whole and the rest).
            public int Cut;
            public bool Seen;
        }

        readonly Dictionary<int, TitanStone> _titanStones = new Dictionary<int, TitanStone>();
        // The ones on their way down, by their mark.
        readonly Dictionary<int, TitanStone> _titanFalls = new Dictionary<int, TitanStone>();
        readonly List<int> _titanGone = new List<int>();

        // For the playtests: stones standing now, blows it made on a beat, heats broken out, stones they struck, stones bowled.
        public int TitanStonesUp => _titanStones.Count;
        public int TitanSwings { get; private set; }
        public int TitanHeats { get; private set; }
        public int TitanStonesStruck { get; private set; }
        public int TitanStonesRolled { get; private set; }

        static bool TitanBeat(BossBeat beat, string name) => beat.Id.StartsWith(name, System.StringComparison.Ordinal);

        // The marks on the floor made into blows to come, and the shade there will be. Ones called off are dropped.
        void TrackTitanStrokes()
        {
            float now = Time.time;
            _titanSeen.Clear();
            (_titanHeat, _titanFlood) = (0, 0);
            _titanStokes.Clear();
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                var (boss, attack) = BlowOf(hazard);
                if (boss != TitanId) continue;
                float lands = now + (1 - view.Progress) * hazard.Duration / World.TicksPerSecond;
                if (hazard.Warning == AttackWarning.Safe && hazard.Shape == HazardShape.Line)
                {
                    _titanShades[hazard.Id] = (hazard.Cause, At3(hazard.Position), At3(hazard.Direction), hazard.Width / 2, lands);
                    continue;
                }
                if (!(BeatOf(hazard) is BossBeat beat)) continue;
                TitanWarms(hazard, beat, view.Progress);
                if (!(LavaTitanArt.BlowOfBeat(attack, beat.Id) is LavaTitanPose blow)) continue;
                _titanSeen.Add(hazard.Cause * 256 + hazard.Beat);
                bool ran = LavaTitanArt.RunsOn(attack, beat.Id);
                if (_titanStrokes.Any(s => s.Cause == hazard.Cause && (s.Beat == hazard.Beat && ran || Mathf.Abs(s.Lands - lands) < TitanOneBeat))) continue;
                bool round = hazard.Shape != HazardShape.Cone || blow == LavaTitanPose.Punch;
                _titanStrokes.Add(new TitanStroke(hazard.Cause, hazard.Beat, now, lands, blow, round ? Vec2.Zero : hazard.Direction));
            }
            _titanStrokes.RemoveAll(s => now > s.Lands + 1.4f || s.Lands > now + 0.1f && !_titanSeen.Contains(s.Cause * 256 + s.Beat));
            _titanStrokes.Sort((a, b) => a.Lands.CompareTo(b.Lands));
            foreach (int id in _titanShades.Where(s => now > s.Value.Lands + 0.6f).Select(s => s.Key).ToList()) _titanShades.Remove(id);
        }

        bool TitanStrokePose(ref int sector, ref LavaTitanPose pose, ref int frame)
        {
            if (!LavaTitanArt.StrokePose(_titanStrokes, Time.time, out var struck, out int at, out var stroke)) return false;
            (pose, frame) = (struck, at);
            if (stroke.Way.Length > 0.3f) sector = SectorOf(stroke.Way);
            return true;
        }

        static Sprite TitanStoneSprite(int cut, float rolled, int way, float hot)
        {
            int turn = ((Mathf.FloorToInt(rolled) % LavaTitanArt.BoulderTurns) + LavaTitanArt.BoulderTurns) % LavaTitanArt.BoulderTurns, heat = Mathf.Clamp(Mathf.RoundToInt(hot * 3), 0, 3);
            return Sprites.Get($"fx/titanstone/{cut}/{turn}/{way}/{heat}", () => LavaTitanArt.Boulder(cut, turn, way, heat / 3f), new Vector2(0.5f, LavaTitanArt.BoulderFloor(cut) / LavaTitanArt.BoulderSize(cut)));
        }

        // By how wide a stone is told to be: the nearest of what they come in.
        static int TitanCut(float radius)
        {
            int cut = LavaTitanArt.Whole;
            float off = 9;
            void Try(int one, float wide)
            {
                if (Mathf.Abs(radius - wide) < off) (cut, off) = (one, Mathf.Abs(radius - wide));
            }
            Try(LavaTitanArt.Whole, World.BoulderWhole);
            Try(LavaTitanArt.Halved, World.BoulderSplit);
            Try(LavaTitanArt.Chipped, World.BoulderChipped);
            Try(LavaTitanArt.Stub, World.BoulderStub);
            return cut;
        }

        // What comes down on its warnings; true when that is a boulder's or its heat's own, which nothing else falls on.
        bool TitanWarns(HazardState hazard, float progress)
        {
            if (hazard.Warning == AttackWarning.Safe) return true;
            if (!(BeatOf(hazard) is BossBeat beat)) return false;
            if (TitanBeat(beat, "fall") || TitanBeat(beat, "ember") || TitanBeat(beat, "spurt"))
            {
                TitanComes(hazard, beat, progress);
                return true;
            }
            if (!TitanBeat(beat, "boulder")) return hazard.Shape != HazardShape.Circle || hazard.Size > 3.5f || TitanBeat(beat, "heat");
            var at = At3(hazard.Position);
            _bossDraws.Add((BossFx.TitanFalling, new BossContext { Size = hazard.Size * Ppu, Progress = progress, Seed = hazard.Id & 0xFFFF, Ramp = FxRamp.Fire }, at));
            if (!_titanFalls.TryGetValue(hazard.Id, out var fall))
                _titanFalls[hazard.Id] = fall = new TitanStone { Renderer = Renderer(_root.transform, "Boulder", null, Color.white), Rolled = hazard.Id * 5 % LavaTitanArt.BoulderTurns };
            fall.Seen = true;
            fall.Renderer.sprite = TitanStoneSprite(LavaTitanArt.Whole, fall.Rolled + progress * 9, 2, 1);
            fall.Renderer.transform.localPosition = at + new Vector3(0, BossEffects.TitanHigh(progress) / Ppu - 0.9f, 0);
            fall.Renderer.sortingOrder = FootOrder(at.y - 0.9f);
            fall.Renderer.color = new Color(1, 1, 1, Mathf.Clamp01(progress * 6));
            return true;
        }

        // A stone standing where one of its boulders fell; false for any other prop.
        bool DrawTitanStone(PropState prop)
        {
            if (prop.Kind != PropKind.Boulder) return false;
            var goal = At3(prop.Position);
            int cut = TitanCut(prop.Radius);
            if (!_titanStones.TryGetValue(prop.Id, out var stone))
                _titanStones[prop.Id] = stone = new TitanStone { Renderer = Renderer(_root.transform, "Boulder", null, Color.white), At = goal, Goal = goal, Rolled = prop.Id * 5 % LavaTitanArt.BoulderTurns, Hot = 1, Cut = cut };
            stone.Seen = true;
            if ((goal - stone.Goal).sqrMagnitude > 0.01f)
            {
                // Bowled: it goes over and over on its way there.
                stone.Goal = goal;
                stone.Way = Mathf.RoundToInt(Mathf.Atan2(goal.y - stone.At.y, goal.x - stone.At.x) * Mathf.Rad2Deg / 45) & 7;
            }
            var last = stone.At;
            stone.At = Vector3.MoveTowards(stone.At, goal, TitanRollSpeed * Time.deltaTime);
            float went = (stone.At - last).magnitude;
            stone.Rolled += went / (2 * Mathf.PI * prop.Radius) * LavaTitanArt.BoulderTurns;
            // Its seams flare as it falls, rolls or is struck, then dull; lit from the side while a heat is coming.
            stone.Hot = went > 0 ? 1 : Mathf.Max(stone.Hot - Time.deltaTime * 0.8f, _titanShades.Values.Any(s => (s.At - goal).sqrMagnitude < 0.05f && s.Lands > Time.time) ? 0.7f : 0.15f + 0.12f * Mathf.Sin(Time.time * 3 + prop.Id));
            stone.Renderer.sprite = TitanStoneSprite(cut, stone.Rolled, stone.Way, stone.Hot);
            stone.Renderer.transform.localPosition = stone.At + new Vector3(0, -prop.Radius * 0.6f, 0);
            stone.Renderer.sortingOrder = FootOrder(stone.At.y - prop.Radius * 0.6f);
            if (stone.Hot > 0.6f && Random.value < Time.deltaTime * 6) Chips(stone.At + new Vector3(Random.Range(-0.6f, 0.6f), 0.7f, 0), Vector3.up, FxRamp.Fire, 1, 8, 40);
            return true;
        }

        // Those no longer told of: split into a smaller one, burst, run down, or gone cold and fallen apart.
        void ClearTitanStones()
        {
            foreach (var scene in Ultimates) if (scene is TitanPlace place) place.Rests();
            Clear(_titanFalls, null);
            Clear(_titanStones, stone =>
            {
                var left = _titanStones.Values.FirstOrDefault(s => s != stone && s.Seen && (s.Goal - stone.Goal).sqrMagnitude < 0.05f);
                if (left != null)
                {
                    // Worn down by a heat it stood against: what broke off it flies.
                    if (left.Cut < LavaTitanArt.Chipped) return;
                    left.Rolled = stone.Rolled;
                    Chips(stone.At + new Vector3(0, 0.4f, 0), Vector3.up, FxRamp.Fire, 6, 24, 200);
                    Chips(stone.At + new Vector3(0, 0.4f, 0), Vector3.up, FxRamp.Dust, 5, 18, 200);
                    Hear(Sound.Break, stone.At, 0.55f);
                    return;
                }
                Chips(stone.At, Vector3.up, FxRamp.Dust, 6, 20, 160);
                Explode(stone.At + new Vector3(0, 0.3f, 0), 1, FxRamp.Dust, air: true);
                Hear(Sound.Break, stone.At, 0.7f);
            });

            void Clear(Dictionary<int, TitanStone> stones, System.Action<TitanStone> gone)
            {
                _titanGone.Clear();
                foreach (var pair in stones)
                {
                    if (pair.Value.Seen) continue;
                    _titanGone.Add(pair.Key);
                    Object.Destroy(pair.Value.Renderer.gameObject);
                    gone?.Invoke(pair.Value);
                }
                foreach (int id in _titanGone) stones.Remove(id);
                foreach (var stone in stones.Values) stone.Seen = false;
            }
        }

        // Where one of its beats lands. A beat of many marks is heard and felt once.
        bool TitanBeatLanded(HazardState hazard, BossBeat beat)
        {
            if (hazard.Warning == AttackWarning.Safe) return true;
            var at = At3(hazard.Position);
            var along = At3(hazard.Direction);
            bool once = KyleOnce(_titanStruck, hazard.Cause * 256 + hazard.Beat, 0.2f);
            if (once && LavaTitanArt.BlowOfBeat(BlowOf(hazard).Attack, beat.Id) != null) TitanSwings++;
            var c = new BossContext { Ramp = FxRamp.Fire, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu, Width = hazard.Width * Ppu };
            void Jolt(float stop, float shake)
            {
                if (!once || !Settings.ScreenShake) return;
                if (Feel.HitStop) _hitStop = Mathf.Max(_hitStop, stop);
                _shake = Mathf.Max(_shake, shake);
            }
            if (TitanBeat(beat, "boulder"))
            {
                BlastLanded(hazard, FxRamp.Fire, sparks: false, light: false, wave: false);
                AddBossFx(BossFx.TitanCrater, at, c);
                Jolt(0.06f, 0.36f);
                if (once) Hear(Sound.TitanBoulder, at);
                return true;
            }
            if (TitanBeat(beat, "heat"))
            {
                HeatBreaksOut(hazard, at);
                Jolt(0.1f, 0.5f);
                return true;
            }
            if (TitanBeat(beat, "flood") && hazard.Shape == HazardShape.Circle && SceneOf(hazard) is TitanCrater)
            {
                TitanFloods(hazard, at);
                Jolt(0.1f, 0.55f);
                return true;
            }
            if (TitanBeat(beat, "fall"))
            {
                BlastLanded(hazard, FxRamp.Fire, sparks: false, light: false, wave: false);
                AddBossFx(BossFx.TitanCrater, at, c);
                Jolt(0.05f, 0.34f);
                if (once) Hear(Sound.TitanBoulder, at);
                return true;
            }
            if (TitanBeat(beat, "vein"))
            {
                // The lava running out along a crack from its feet, before the crater has closed over it.
                BlastLanded(hazard, FxRamp.Fire, sparks: false, chunks: false, light: false, wave: false, strength: 0.4f);
                AddBossFx(BossFx.Fissure, at, c);
                c.Size = Mathf.Min(hazard.Size, 16) * Ppu;
                AddBossFx(BossFx.TitanFlow, at, c);
                Jolt(0.04f, 0.28f);
                if (once) Hear(Sound.TitanFlow, at);
                return true;
            }
            if (TitanBeat(beat, "shard"))
            {
                AddBossFx(BossFx.TitanSlag, at, c);
                Jolt(0, 0.2f);
                return true;
            }
            if (TitanBeat(beat, "roll"))
            {
                AddBossFx(BossFx.TitanFurrow, at, c);
                TitanStonesRolled++;
                Jolt(0.05f, 0.34f);
                if (once) Hear(Sound.TitanRoll, at);
                return true;
            }
            if (TitanBeat(beat, "glow"))
            {
                BlastLanded(hazard, FxRamp.Fire, sparks: false, chunks: false, light: false, wave: false, strength: 0.35f, leaves: false);
                AddBossFx(BossFx.TitanStoke, at, c);
                Jolt(0.05f, 0.28f);
                if (once) Hear(Sound.TitanSplit, at + along * hazard.Size / 2, 0.7f);
                return true;
            }
            if (TitanBeat(beat, "flow") || beat.Id == "well" || beat.Id == "bars" || beat.Id == "spill")
            {
                BlastLanded(hazard, FxRamp.Fire, sparks: false, chunks: false, light: false, wave: false, strength: 0.4f, leaves: !TitanBeat(beat, "flow"));
                if (TitanBeat(beat, "flow")) AddBossFx(BossFx.TitanFlow, at, c);
                else TitanPours(hazard);
                Jolt(0.04f, 0.26f);
                if (once) Hear(Sound.TitanFlow, at);
                return true;
            }
            switch (hazard.Shape)
            {
                case HazardShape.Cone:
                    // A vent spewing over a wedge (Width is its degrees).
                    BlastLanded(hazard, FxRamp.Fire, sparks: false, chunks: false, light: false, wave: false, strength: 0.6f);
                    c.Width = hazard.Width;
                    AddBossFx(BossFx.TitanSpew, at, c);
                    Jolt(0, 0.18f);
                    if (once) Hear(Sound.TitanFlow, at);
                    return true;
                case HazardShape.Line:
                    // The floor split from end to end.
                    BlastLanded(hazard, FxRamp.Fire, sparks: false, chunks: false, light: false, wave: false);
                    AddBossFx(BossFx.Fissure, at, c);
                    // The ground between the cracks going up all along (surge): pillars of lava down its middle.
                    if (TitanBeat(beat, "surge"))
                        for (int i = 1; i <= 4; i++) AddBossFx(BossFx.Magma, at + along * hazard.Size * (0.1f + 0.16f * i), new BossContext { Ramp = FxRamp.Fire, Size = hazard.Width / 2 * Ppu, Count = 2 });
                    Jolt(0.05f, 0.3f);
                    if (once) Hear(Sound.Break, at + along * hazard.Size / 2, 0.8f);
                    return true;
                case HazardShape.Ring:
                    BlastLanded(hazard, FxRamp.Fire, sparks: false, chunks: false, light: false, wave: false);
                    c.Inner = hazard.Width * Ppu;
                    c.Dir = 90;
                    AddBossFx(BossFx.FireBand, at, c);
                    Jolt(0.04f, 0.26f);
                    if (once) HearNova(at, 0.8f, SpellElement.Fire);
                    return true;
                default:
                {
                    bool heavy = hazard.Size > 3.5f;
                    BlastLanded(hazard, FxRamp.Fire, sparks: false, light: false, wave: false);
                    c.Big = heavy;
                    c.Count = beat.Id == "gush" || beat.Id == "boil" || beat.Id == "bridge" || TitanBeat(beat, "spurt") || TitanBeat(beat, "lava_") ? 2 : 0;
                    AddBossFx(BossFx.Magma, at, c);
                    Jolt(heavy ? 0.05f : 0, heavy ? 0.3f : 0.16f);
                    if (once) Hear(Sound.Boom, at, heavy ? 0.9f : 0.6f);
                    return true;
                }
            }
        }

        // Tongues of fire out from where it broke out, each to the end of the hall or to the stone in its way; the stones
        // hiss and burst.
        void HeatBreaksOut(HazardState hazard, Vector3 at)
        {
            TitanHeats++;
            var shades = _titanShades.Values.Where(s => s.Cause == hazard.Cause && Mathf.Abs(s.Lands - Time.time) < 0.3f).ToList();
            AddFlash(at, 3.4f, LavaColor, FlashKind.Ring);
            Hear(Sound.TitanHeat, at);
            float reach = Mathf.Min(hazard.Size, hazard.Size > 30 ? 22 : 17), turn = _fxSeed % 7 * 4;
            for (int i = 0; i < TitanTongues; i++)
            {
                // Its part of the ring, cut back to where the shades begin.
                float middle = turn + i * 360f / TitanTongues, low = -180f / TitanTongues, high = -low;
                foreach (var shade in shades)
                {
                    var off = shade.At - at;
                    float to = Mathf.DeltaAngle(middle, Mathf.Atan2(off.y, off.x) * Mathf.Rad2Deg), half = Mathf.Atan2(shade.Half, Mathf.Max(0.5f, off.magnitude)) * Mathf.Rad2Deg;
                    if (to + half <= low || to - half >= high) continue;
                    if (to > 0) high = Mathf.Min(high, to - half);
                    else low = Mathf.Max(low, to + half);
                }
                if (high - low < 3) continue;
                AddBossFx(BossFx.TitanHeat, at, new BossContext { Ramp = FxRamp.Fire, Dir = middle + (low + high) / 2, Width = high - low, Inner = 1.2f * Ppu, Size = reach * Ppu });
            }
            foreach (var shade in shades)
            {
                var off = shade.At - at;
                float far = off.magnitude;
                AddBossFx(BossFx.TitanHeat, at, new BossContext { Ramp = FxRamp.Fire, Dir = Mathf.Atan2(off.y, off.x) * Mathf.Rad2Deg, Inner = 1.2f * Ppu, Size = Mathf.Max(1.5f, far - 0.9f) * Ppu, Count = 1 });
                AddFlash(shade.At + new Vector3(0, 0.5f, 0), 1.5f, LavaColor, FlashKind.Burst);
                Chips(shade.At + new Vector3(0, 0.5f, 0), off, FxRamp.Fire, 5, 22, 60);
                TitanStonesStruck++;
            }
            if (shades.Count > 0) Hear(Sound.TitanSplit, shades[0].At);
        }
    }
}
