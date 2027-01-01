using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The vein eater's two finishers (Docs/BossUltimate.md 5, Docs/Bosses.md 그룸).
    //
    // 땅속 습격: the ground is cut open and he goes round in it. Three veins come up one after another while he digs, one
    // of each ore, and the one broken first is all that is left for the last of it; leave them and all three come. Then
    // the layers of the earth slip past each other, twice, and only the thin seams between them keep still.
    //
    // 갱도 붕괴: he digs three tunnels and they fall in in the order he dug them, one at a time and then two together. At
    // the last it is the other way round: all that was never dug heaves up, and what has fallen in is where to stand.
    public sealed partial class World
    {
        const string Earth = "burrow", Mine = "cave_in", Rises = "rise", Quakes = "stormquake";
        // The three veins of the cut earth: when the first is bare and how long after each other, till when they can still be
        // broken, how far from the middle they lie, and what each takes to break (of what he has).
        public const float SeamFirst = 0.9f, SeamEvery = 0.6f, SeamsShut = 5, SeamsOut = 2.7f, SeamShare = 0.02f / HealthGrown;
        // How long the layers are that slip, and how long he takes to come up.
        const float LayerLong = 60, UpSeconds = 0.45f, RockSize = 0.4f;

        static partial void VeinEaterUltimates(UltimateBook book)
        {
            book.Add("vein_eater", Earth, new UltimateRule
            {
                Last = Rises, DownSeconds = 3,
                Broken = (world, boss, struck, party) => Cracked(boss) != VeinOre.None && struck <= party / 2,
            });
            book.Add("vein_eater", Mine, new UltimateRule { Last = Quakes, DownSeconds = 5 });
        }

        // At the finisher in the earth, whichever way it is going.
        static bool InTheEarth(Boss boss) => boss.Device is VeinBelly && boss.Attack?.Id == Earth;

        // Which of its three veins was broken first; none while they all stand, or if none was.
        public static VeinOre Cracked(Boss boss) => boss.Device is VeinBelly belly ? belly.Cracked : VeinOre.None;

        // For the playtests, the pictures and the tests: the vein of this ore breaks the moment it is bare.
        public void ForceCrack(Boss boss, VeinOre ore)
        {
            if (!(DeviceOf(boss) is VeinBelly belly)) return;
            belly.Cracks = ore;
            // One already bare breaks now.
            if (PropsOf(boss, PropKind.Vein).FirstOrDefault(p => belly.IsSeam(p.Id) && p.Order == (int)ore) is BossProp vein) ForceBreak(vein);
        }

        internal sealed partial class VeinBelly
        {
            internal VeinOre Cracks;
            internal bool IsSeam(int prop) => _seams.Any(s => s.Id == prop);
            readonly List<(int Id, VeinOre Ore)> _seams = new List<(int, VeinOre)>();
            Vec2 _heart;
            long _began, _rises, _fills = long.MaxValue;
            int _bared;
            bool _open, _stood;

            public VeinOre Cracked { get; private set; }

            void BeginEarth(Vec2 target, int digs)
            {
                _heart = World.LandingFor(Boss, target);
                Coil(_heart, digs);
                // What stood in the hall is under the cut for as long as it lasts.
                if (!_open) _stood = World.PropsOf(Boss, PropKind.Vein).Any();
                World.ForceBreakVeins(Boss);
                _seams.Clear();
                Cracked = VeinOre.None;
                _bared = 0;
                _began = World.Tick;
                _rises = long.MaxValue;
                _open = Boss.Under = true;
            }

            // Three ways through the hall: under the one he is after, back across it, and across both.
            void BeginMine(Vec2 target)
            {
                var way = target - Boss.Position;
                way = way.Length > 0.3f ? way.Normalized : Boss.Facing;
                Wind(Boss.Position, target, SeamPieces, 2.4f);
                Wind(_plan[_plan.Count - 1], Boss.Home + (Boss.Home - target) * 0.35f, SeamPieces, -2.4f);
                Wind(_plan[_plan.Count - 1], Boss.Home + new Vec2(-way.Y, way.X) * (_side * 3.4f), SeamPieces, 2.4f);
            }

            // The veins come bare one after another; the first to break is the ore he is left with, and the rest sink.
            void Seams()
            {
                if (!_open) return;
                if (!InTheEarth(Boss) || Done)
                {
                    LeaveSeams();
                    if (_stood && !Boss.IsDead && Boss.Phase >= 2)
                    {
                        World.RaiseVeins(Boss);
                        Name();
                    }
                    return;
                }
                foreach (var (id, ore) in _seams)
                    if (World._props.All(p => p.Id != id))
                    {
                        Cracked = ore;
                        Swallow(ore);
                        Sink();
                        return;
                    }
                float since = (World.Tick - _began) * TickSeconds;
                // Out of the ground for the last of it: till then only his veins can be struck.
                if (World.Tick >= _rises) Boss.Under = false;
                if (since > SeamsShut) Sink();
                else if (Cracked == VeinOre.None && _bared < Ores.Length && since >= SeamFirst + SeamEvery * _bared) Bare();
            }

            void Bare()
            {
                // The first of them away from the one he is after, the others round the middle from it.
                var from = World.FindPlayer(Boss.TargetId) is Player it ? _heart - it.Position : _way;
                float turn = (from.LengthSquared > 0.2f ? from : _way).Angle + _side * _bared * 2 * MathF.PI / 3, radius = PropRadius(PropKind.Vein);
                var at = Collision.Resolve(World.Map, Boss.Arena.Keep(_heart + Vec2.FromAngle(turn) * SeamsOut, radius), radius);
                var vein = new BossProp(World._nextId++, Boss.Id, PropKind.Vein, at, radius, Math.Max(1, Boss.MaxHealth * SeamShare)) { Order = (int)Ores[_bared++] };
                World._props.Add(vein);
                _seams.Add((vein.Id, (VeinOre)vein.Order));
                if (Cracks == (VeinOre)vein.Order) World.ForceBreak(vein);
                World._events.Add(new SimEvent(SimEventType.Impact, Boss.Id, amount: 1, position: at));
            }

            void Sink()
            {
                foreach (var (id, _) in _seams) World._props.RemoveAll(p => p.Id == id);
                _seams.Clear();
                _bared = Ores.Length;
            }

            void LeaveSeams()
            {
                Sink();
                _open = Boss.Under = false;
            }

            // Up out of the earth, back to its middle.
            void Rise(Hazard hazard)
            {
                _rises = hazard.ResolveTick - Ticks(UpSeconds);
                Boss.Rides.Add(new TwinRide { From = Next, To = hazard.Position, Starts = _rises, Lands = hazard.ResolveTick });
            }

            // Rocks fly from where he came up, always the same eight ways: his plates show them (WorldView.VeinEater.Ultimates.cs).
            void Up()
            {
                Boss.AimStep = 0;
                World.Burst(Boss, Boss.Attack, RockSize);
            }

            // The ground heaves up everywhere but where it has fallen in. What he dug first has been filled by then, and the
            // next time what he dug after it: at the last only the last of them is left. A tick late, for the second is laid
            // in the very tick the first lands and must not take from under someone what the first showed them as safe.
            void Quake(Hazard hazard)
            {
                hazard.SparedOn = BossFloor.Dug;
                _fills = World.Tick + 1;
            }

            void Fill()
            {
                if (World.Tick < _fills) return;
                _fills = long.MaxValue;
                if (_fell.Count < 2) return;
                Tunnels.Remove(_fell[0]);
                _fell.RemoveAt(0);
                Dig();
            }

            // Where the beats of the two go that no other blow of his has; null for one that is not theirs.
            IReadOnlyList<DeviceSpot> OfFinisher(BossBeat beat, int run, Player target)
            {
                if (beat.Id.EndsWith("strata", StringComparison.Ordinal)) return Layers(beat, run, target);
                if (beat.Id == Rises || beat.Id.EndsWith("heart", StringComparison.Ordinal)) return new[] { new DeviceSpot(_heart, _way) };
                if (beat.Id == Quakes) return new[] { new DeviceSpot(Boss.Home, _way) };
                // Two at once: the first and the second, the second and the third, and round again. Every other piece, for
                // two whole ones are more marks than can be sent.
                if (beat.Id == "pair")
                    return _fell.Count == 0 ? Array.Empty<DeviceSpot>() : Enumerable.Range(run, 2).Select(i => _fell[i % _fell.Count]).Distinct().SelectMany(t => Of(t).Where((_, k) => k % 2 == 1)).ToList();
                return null;
            }

            // The layers of the cut earth, one over the other, each as thick as the beat is wide with a seam of its gap
            // between. The first time one lies over the one he is after; then they slip by half.
            float _ground;

            IReadOnlyList<DeviceSpot> Layers(BossBeat beat, int run, Player target)
            {
                if (run == 0) _ground = target.Position.Y;
                float step = beat.Width + beat.Gap, from = _ground + run % 2 * step / 2, reach = Boss.ArenaRadius + 7;
                var spots = new List<DeviceSpot>();
                for (int i = -MostLayers; i <= MostLayers; i++)
                {
                    float y = from + i * step;
                    if (Math.Abs(y - Boss.Home.Y) < reach + beat.Width / 2) spots.Add(new DeviceSpot(new Vec2(Boss.Home.X - LayerLong / 2, y), new Vec2(1, 0)));
                }
                return spots;
            }

            const int MostLayers = 6;
        }
    }
}
