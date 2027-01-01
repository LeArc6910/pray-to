using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The lava titan's boulders and its lava (Docs/Bosses.md, 용암 거인). What it throws or drives up (a beat named boulder)
    // stays standing where it lands, and its heat (a beat named heat, wherever that breaks out) burns all of the hall but
    // the strip behind each: read along the line from where the heat breaks out through the stone, not round the stone. A
    // stone holds off two of them, the second as a smaller one, and what flies off it may go down that very strip (shard),
    // so whoever hid must be out of it again. It also bowls them at whoever it is after (roll), and where one comes to rest
    // is a new shade.
    // What it pours out (flow) runs on away from where it came, wider as it goes, and cools in a breath into a black crust:
    // the one way to stand on while the next pours between. A crust melts again under the next heat, unless a stone keeps
    // that off it, or when the titan stokes it (glow). Its cross runs down from four stones at the wall (well, bars): the
    // long ones stay molten but where others cross them, the way out from between the two is over those, before the ground
    // between bursts (surge) and they do too (bridge).
    // Its finishers (Docs/BossUltimate.md 5) turn both about. In the rift the heat comes three times, out of the ground
    // under whoever it is after from the second on, and every one it holds off chips a stone narrower and its shade shorter,
    // till there is room for one. Under the eruption no stone stands: the lava comes up over the hall (flood) and only where
    // fallen fire (fall) has just cooled is there ground, fewer of them each time, and each sinks once the lava has been.
    // Between, it runs out along a crack from the titan's feet at whoever it is after (vein). All three reach past the hall
    // as far as the fight does (ArenaMargin): neither the doorway nor any one spot is a way to sit them out.
    public sealed partial class World
    {
        // Stones at once, how long one stands, and how wide one is whole and once it has held off a heat.
        public const int MostBoulders = 5;
        public const float BoulderSeconds = 14;
        public const float BoulderWhole = 1.35f, BoulderSplit = 0.95f, BoulderChipped = 1.02f, BoulderStub = 0.7f;
        // How far behind a stone its shade runs, and how much wider than that what flies off it goes.
        public const float RockShade = 6.5f;
        const float ShardWider = 1.7f;
        // How long what wells up (a beat named lava) stays molten.
        const float LavaSeconds = 4;
        // How long what it pours out runs before it cools (Cool: a crust, for CooledSeconds), and a crust melted again.
        public const float FlowSeconds = 0.6f, MeltedSeconds = 1.6f;
        // How wide a crust of its pouring lies (narrower than what burnt: its edge is no place to stand), and how far.
        public const float CrustWide = 4.4f;
        const float CrustLong = 14;
        // Three streams from its feet, each piece of one wider than the last.
        const int Streams = 3;
        static readonly float[] StreamWide = { 4.4f, 7.4f, 10.4f };
        // How far from whoever it is after the two of a pair of its cross's stones stand apart.
        const float CrossGap = 5.4f;
        // How wide the molten banks of its long cracks are.
        public const float BankWide = 2.2f;
        // The rift's stones, by how many heats each still holds off (one more than elsewhere): how wide, and how far its shade runs.
        public const int RiftHeats = 3;
        static readonly float[] ChippedWide = { BoulderStub, BoulderChipped, BoulderWhole }, ChippedShade = { 3f, 4.6f, RockShade };
        // How much narrower the crust of what fell is than what it burnt, and how long that floats once the lava has been.
        const float FallenIn = 0.45f, SinkSeconds = 0.9f;
        const string TitanRift = "rift", TitanEruption = "fire_rain";
        // How long it is down when nobody was struck.
        public const float RiftBrokenSeconds = 3, EruptionBrokenSeconds = 5;

        static partial void LavaTitanUltimates(UltimateBook book)
        {
            book.Add("lava_titan", TitanRift, new UltimateRule { Last = "heat_last", Anew = new[] { "heat_under", "heat_last" }, DownSeconds = RiftBrokenSeconds });
            book.Add("lava_titan", TitanEruption, new UltimateRule { Last = "flood_last", Anew = new[] { "fall_two", "fall_last" }, DownSeconds = EruptionBrokenSeconds });
        }

        // No stone stands nearer its boss, or the wall, than this: there would be no room for the shade.
        const float BoulderFromBoss = 3.4f, BoulderFromWall = 3.6f;

        internal readonly struct RockStrip
        {
            public RockStrip(Vec2 at, Vec2 way, float wide, float shade = RockShade)
            {
                At = at;
                Way = way;
                Wide = wide;
                Shade = shade;
            }

            // How far it runs.
            public readonly float Shade;
            public readonly Vec2 At, Way;
            // From its middle line to its edge.
            public readonly float Wide;

            public bool Holds(Vec2 at)
            {
                var to = at - At;
                float along = Vec2.Dot(to, Way);
                return along >= 0 && along <= Shade && MathF.Abs(to.X * Way.Y - to.Y * Way.X) <= Wide;
            }
        }

        internal sealed class TitanRocks : BossDevice
        {
            // The stones to come, by the mark they will fall under, and the heats to come with what each will spare.
            readonly Dictionary<int, Hazard> _falling = new Dictionary<int, Hazard>();
            readonly Dictionary<int, (Hazard Mark, List<RockStrip> Strips)> _heats = new Dictionary<int, (Hazard, List<RockStrip>)>();
            // What the last heat struck: where its splinters fly.
            readonly List<RockStrip> _struck = new List<RockStrip>();
            // The marks stones are rolling under, and which.
            readonly Dictionary<int, int> _rolling = new Dictionary<int, int>();

            // The holes left in its rings (hoop, turned), for what fills them after.
            readonly Dictionary<string, List<Vec2>> _holes = new Dictionary<string, List<Vec2>>();

            // Where its lava comes from this attack: the streams it poured, by the beat that did, the stones that fell in turn,
            // and those its cross runs down from (the first two for the wells, the others for the bars).
            readonly Dictionary<string, List<RockStrip>> _streams = new Dictionary<string, List<RockStrip>>();
            readonly List<Vec2> _fell = new List<Vec2>();
            readonly List<DeviceSpot> _springs = new List<DeviceSpot>();
            Vec2 _front;
            // The long cracks of its cross, and those over them.
            readonly List<Hazard> _wells = new List<Hazard>(), _bars = new List<Hazard>();

            public IEnumerable<BossProp> Stones => World.PropsOf(Boss, PropKind.Boulder);

            static bool Is(BossBeat beat, string name) => beat.Id.StartsWith(name, StringComparison.Ordinal);

            // Where fire fell last and has cooled, or will have: the ground there is when the lava comes up, by the beat it
            // fell in; and what each such flood will spare.
            readonly List<(Vec2 At, float Radius)> _ashore = new List<(Vec2, float)>();
            string _fellIn;
            readonly Dictionary<int, List<(Vec2 At, float Radius)>> _floods = new Dictionary<int, List<(Vec2, float)>>();

            bool Chips => Boss.Attack?.Id == TitanRift;

            // How many heats a stone still holds off.
            int LeftOf(BossProp stone)
            {
                if (!Chips) return stone.Radius > (BoulderWhole + BoulderSplit) / 2 ? 2 : 1;
                int left = RiftHeats;
                while (left > 1 && stone.Radius < ChippedWide[left - 1] - 0.05f) left--;
                return left;
            }

            float WideOf(int left) => Chips ? ChippedWide[left - 1] : left > 1 ? BoulderWhole : BoulderSplit;

            float ShadeOf(int left) => Chips ? ChippedShade[left - 1] : RockShade;

            // Every repeat of a blow begins its beats over again (boost repeat): the stones wait for the last of them, or
            // each would throw its own.
            public override void Begins(BossAttack attack)
            {
                _wells.Clear();
                _bars.Clear();
                _streams.Clear();
                _fell.Clear();
                _springs.Clear();
                _front = Boss.Facing;
                if (attack.Id == TitanEruption) Swallow();
                if (Boss.RepeatsLeft > 0) Boss.Score?.Due.RemoveAll(d => d.Beat.At > 0);
            }

            public override IReadOnlyList<DeviceSpot> Spots(BossBeat beat, int run, Player target)
            {
                if (Is(beat, "flow")) return Poured(beat, run, target);
                if (Is(beat, "glow")) return _streams.TryGetValue(beat.Id.Replace("glow", "flow"), out var streams) ? streams.Select(s => new DeviceSpot(s.At, s.Way, CrustLong, s.Wide * 2)).ToList() : new List<DeviceSpot>();
                if (Is(beat, "boulder")) return Springs(target);
                if (beat.Id == "well") return _springs.Take(2).ToList();
                if (beat.Id == "bars") return _springs.Skip(2).ToList();
                if (Is(beat, "shard")) return _struck.Select(s => new DeviceSpot(s.At, s.Way, 0, s.Wide * 2 + ShardWider)).ToList();
                if (Is(beat, "roll"))
                    return Stones.Where(s => Vec2.Distance(s.Position, target.Position) > 0.5f)
                        .Select(s => new DeviceSpot(s.Position, (target.Position - s.Position).Normalized)).ToList();
                if (Is(beat, "fill") || Is(beat, "refill"))
                    return _holes.TryGetValue(Is(beat, "fill") ? "hoop" : "turned", out var holes) ? holes.Select(at => new DeviceSpot(at, Boss.Facing)).ToList() : (IReadOnlyList<DeviceSpot>)Array.Empty<DeviceSpot>();
                if (Is(beat, "surge")) return Between().ToList();
                if (Is(beat, "spill")) return Beyond(beat.Width).ToList();
                if (Is(beat, "bridge")) return _wells.SelectMany(w => Crossings(w).Select(along => new DeviceSpot(w.Position + w.Direction * along, w.Direction))).ToList();
                // Its vents, each toward whoever it is after.
                return World.PropsOf(Boss, PropKind.Vent).Select(v => new DeviceSpot(v.Position, Vec2.Distance(v.Position, target.Position) > 0.5f ? (target.Position - v.Position).Normalized : Boss.Facing)).ToList();
            }

            // Its crater swallows what stood or had cooled in it: there is no ground but what falls from now on.
            void Swallow()
            {
                _ashore.Clear();
                _fellIn = null;
                World._props.RemoveAll(p => p.Kind == PropKind.Boulder && p.Owner == Boss.Id);
                World._hazards.RemoveAll(h => h.Shape == HazardShape.Rock && h.Source == Boss.Id);
            }

            // Once the lava has been over the hall, what stood out of it goes under too.
            void Sink()
            {
                foreach (var crust in World._hazards.Where(h => h.Shape == HazardShape.Rock && h.Source == Boss.Id).ToList())
                {
                    World._hazards.Remove(crust);
                    World.LayGround(Boss, crust.Cause, PoolKind.Rock, crust.Position, crust.Direction, crust.Size, crust.Width, SinkSeconds, 0);
                }
            }

            // Out of its own feet three ways at once, those of a second pouring (flow_between) between the first; or down from
            // the stones it threw, one after the other, at whoever it is after.
            List<DeviceSpot> Poured(BossBeat beat, int run, Player target)
            {
                if (Boss.Attack?.Id == "meteor")
                {
                    if (run >= _fell.Count) return new List<DeviceSpot>();
                    var to = target.Position - _fell[run];
                    return new List<DeviceSpot> { new DeviceSpot(_fell[run], to.Length > 0.5f ? to.Normalized : Boss.Facing) };
                }
                float first = MathF.Atan2(_front.Y, _front.X) + (beat.Id == "flow" ? 0 : MathF.PI / Streams);
                return Enumerable.Range(0, Streams).Select(i => new DeviceSpot(Boss.Position, Vec2.FromAngle(first + i * 2 * MathF.PI / Streams), 0, StreamWide[Math.Min(run, StreamWide.Length - 1)])).ToList();
            }

            // Four stones by the wall, two on one side and two a quarter turn on, so that what runs straight across the hall from
            // them shuts whoever it is after in.
            List<DeviceSpot> Springs(Player target)
            {
                _springs.Clear();
                float most = Boss.ArenaRadius - BoulderFromWall;
                var off = target.Position - Boss.Home;
                float near = most - CrossGap / 2 - 0.3f;
                if (off.Length > near) off = off.Normalized * near;
                float turn = (Boss.Score?.Any ?? 0) * MathF.PI / 180;
                for (int i = 0; i < 4; i++)
                {
                    var way = Vec2.FromAngle(turn + (i < 2 ? 0 : MathF.PI / 2));
                    var middle = off + new Vec2(-way.Y, way.X) * ((i % 2 == 0 ? -0.5f : 0.5f) * CrossGap);
                    float along = Vec2.Dot(middle, way);
                    float back = along + MathF.Sqrt(MathF.Max(0, along * along - middle.LengthSquared + most * most));
                    _springs.Add(new DeviceSpot(Stand(Boss.Home + middle - way * back), way));
                }
                return _springs.ToList();
            }

            // What stays molten a while of what ran along here, as far as the hall goes, before it cools.
            void Pour(int cause, Vec2 from, Vec2 way, float length, float wide, float seconds)
            {
                float start = 0;
                while (start < length && !Boss.Arena.Holds(from + way * start, 0)) start += 0.25f;
                float end = start;
                while (end < length && Boss.Arena.Holds(from + way * end, 0)) end += 0.25f;
                if (end - start > 1) World.LayGround(Boss, cause, PoolKind.Lava, from + way * start, way, end - start, wide, seconds, Boss.Attack?.Damage ?? 0);
            }

            // A round crust as one of its pools leaves it, for the tests.
            internal void Crust(Vec2 at, float radius, float seconds) => World.LayGround(Boss, 1, PoolKind.Rock, at, Boss.Facing, radius, 0, seconds, 0);

            // Its crusts glow and run again, those it is asked of.
            void Melt(int cause, Func<Hazard, bool> which)
            {
                foreach (var crust in World._hazards.Where(h => h.Shape == HazardShape.Rock && h.Source == Boss.Id && which(h)).ToList())
                {
                    World._hazards.Remove(crust);
                    World.LayGround(Boss, cause, PoolKind.Lava, crust.Position, crust.Direction, crust.Size, crust.Width, MeltedSeconds, Boss.Attack?.Damage ?? 0);
                }
            }

            static Vec2 MiddleOf(Hazard crust) => crust.Width > 0 ? crust.Position + crust.Direction * (crust.Size / 2) : crust.Position;

            // How far along a long crack each of the others crosses it.
            IEnumerable<float> Crossings(Hazard well) => _bars.Select(b => Vec2.Dot(b.Position - well.Position, well.Direction)).OrderBy(along => along);

            // The ground between its two long cracks, and that from the middle of either outward: no one waits it out on a bank.
            IEnumerable<DeviceSpot> Between()
            {
                if (_wells.Count < 2) yield break;
                var (a, b) = (_wells[0], _wells[1]);
                yield return new DeviceSpot(AbreastOf((a.Position + b.Position) / 2, a.Direction), a.Direction);
            }

            IEnumerable<DeviceSpot> Beyond(float wide)
            {
                if (_wells.Count < 2) yield break;
                var middle = (_wells[0].Position + _wells[1].Position) / 2;
                var way = _wells[0].Direction;
                var side = new Vec2(-way.Y, way.X);
                foreach (var well in _wells)
                    yield return new DeviceSpot(AbreastOf(well.Position + side * (MathF.Sign(Vec2.Dot(well.Position - middle, side)) * (wide / 2 - 0.1f)), way), way);
            }

            // As far back along a way as the hall goes: the ground behind the stones bursts too.
            Vec2 AbreastOf(Vec2 at, Vec2 way) => at - way * (Vec2.Dot(at - Boss.Home, way) + Boss.ArenaRadius + 2);

            // What stays molten of a long crack: all of it inside the hall but where another crosses.
            void Bank(Hazard well)
            {
                float from = -1, along = 0;
                var crossings = Crossings(well).ToList();
                for (; along <= well.Size; along += 0.1f)
                {
                    bool melts = Boss.Arena.Holds(well.Position + well.Direction * along, 0) && !crossings.Any(c => MathF.Abs(c - along) < _bars[0].Width / 2);
                    if (melts && from < 0) from = along;
                    else if (!melts && from >= 0) Close();
                }
                if (from >= 0) Close();

                void Close()
                {
                    if (along - from > 0.5f) World.LayGround(Boss, well.Cause, PoolKind.Lava, well.Position + well.Direction * from, well.Direction, along - from, BankWide, LavaSeconds, Boss.Attack?.Damage ?? 0);
                    from = -1;
                }
            }

            void Shade(Hazard hazard, RockStrip strip)
            {
                hazard.SparedOn = BossFloor.Shaded;
                World.AddHazard(Boss, hazard.Cause, HazardShape.Line, strip.At, strip.Way, strip.Shade, strip.Wide * 2, 0, hazard.ResolveTick).Safe = true;
            }

            // Every stone that held off a heat splits or bursts, and its splinters are to come.
            void Break(List<RockStrip> strips)
            {
                _struck.Clear();
                _struck.AddRange(strips);
                foreach (var stone in Stones.ToList())
                {
                    World._props.Remove(stone);
                    int left = LeftOf(stone);
                    if (left > 1) Raise(stone.Position, WideOf(left - 1), stone.Until);
                }
            }

            public override void Laid(Hazard hazard, BossBeat beat, int run)
            {
                if (Is(beat, "boulder"))
                {
                    hazard.Position = Stand(hazard.Position);
                    _falling[hazard.Id] = hazard;
                }
                else if (Is(beat, "heat"))
                {
                    var strips = Shades(hazard);
                    _heats[hazard.Id] = (hazard, strips);
                    hazard.SparedOn = BossFloor.Shaded;
                    foreach (var strip in strips) Shade(hazard, strip);
                }
                else if (Is(beat, "flood"))
                {
                    _floods[hazard.Id] = _ashore.ToList();
                    hazard.SparedOn = BossFloor.Shaded;
                    foreach (var (at, radius) in _ashore) World.AddHazard(Boss, hazard.Cause, HazardShape.Circle, at, Boss.Facing, radius, 0, 0, hazard.ResolveTick).Safe = true;
                }
                else if (Is(beat, "flow") && Boss.Attack?.Id != "meteor" && run == 0)
                {
                    if (!_streams.TryGetValue(beat.Id, out var streams)) _streams[beat.Id] = streams = new List<RockStrip>();
                    streams.Add(new RockStrip(hazard.Position, hazard.Direction, CrustWide / 2));
                }
                else if (beat.Id == "well") _wells.Add(hazard);
                else if (beat.Id == "bars") _bars.Add(hazard);
                else if (beat.Id == "hoop" || beat.Id == "turned")
                {
                    // Four to a turn: the first of a new one puts the last one's out of mind.
                    if (!_holes.TryGetValue(beat.Id, out var holes) || holes.Count >= beat.Count) _holes[beat.Id] = holes = new List<Vec2>();
                    holes.Add(hazard.Position);
                }
                else if (Is(beat, "roll"))
                {
                    var stone = Stones.FirstOrDefault(s => Vec2.Distance(s.Position, hazard.Position) < 0.05f && !_rolling.ContainsValue(s.Id));
                    if (stone != null) _rolling[hazard.Id] = stone.Id;
                }
            }

            // Where there is room for it and for a shade behind it.
            Vec2 Stand(Vec2 at)
            {
                var from = at - Boss.Home;
                float most = Boss.ArenaRadius - BoulderFromWall;
                if (from.Length > most) at = Boss.Home + from.Normalized * most;
                var off = at - Boss.Position;
                if (off.Length < BoulderFromBoss) at = Boss.Position + (off.Length > 0.05f ? off.Normalized : Boss.Facing) * BoulderFromBoss;
                return at;
            }

            // What will stand when this heat breaks out, with what the heats before it will have taken off.
            List<RockStrip> Shades(Hazard heat)
            {
                var strips = new List<RockStrip>();
                void Add(Vec2 at, int left, long since)
                {
                    left -= _heats.Values.Count(h => h.Mark.ResolveTick > since && h.Mark.ResolveTick < heat.ResolveTick);
                    var way = at - heat.Position;
                    if (left > 0 && way.Length > 0.5f) strips.Add(new RockStrip(at, way.Normalized, WideOf(left), ShadeOf(left)));
                }
                foreach (var stone in Stones)
                    if (stone.Until > heat.ResolveTick) Add(stone.Position, LeftOf(stone), World.Tick - 1);
                foreach (var mark in _falling.Values)
                    if (mark.ResolveTick < heat.ResolveTick) Add(mark.Position, Chips ? RiftHeats : 2, mark.ResolveTick);
                return strips;
            }

            // What a finisher leaves in its own wake (rift) would else lie under every heat, over the whole hall.
            public override bool Pools => false;

            public override bool Spares(Hazard hazard, Vec2 at) => _heats.TryGetValue(hazard.Id, out var heat) && heat.Strips.Any(s => s.Holds(at))
                || _floods.TryGetValue(hazard.Id, out var ashore) && ashore.Any(a => Vec2.Distance(a.At, at) <= a.Radius);

            public override void Landed(Hazard hazard, BossBeat beat, int run)
            {
                if (_falling.Remove(hazard.Id))
                {
                    var stones = Stones.OrderBy(s => s.Until).ToList();
                    if (stones.Count >= MostBoulders) World._props.Remove(stones[0]);
                    Raise(hazard.Position, BoulderWhole, World.Tick + Ticks(BoulderSeconds));
                    _fell.Add(hazard.Position);
                }
                else if (_rolling.TryGetValue(hazard.Id, out int id))
                {
                    _rolling.Remove(hazard.Id);
                    var stone = Stones.FirstOrDefault(s => s.Id == id);
                    if (stone != null) stone.Position = Stand(hazard.Position + hazard.Direction * hazard.Size);
                }
                else if (Is(beat, "lava"))
                {
                    // It stays molten a while where it welled up.
                    World.LayGround(Boss, hazard.Cause, PoolKind.Lava, hazard.Position, hazard.Direction, hazard.Size - 0.4f, 0, LavaSeconds, Boss.Attack?.Damage ?? 0);
                }
                else if (beat.Id == "well") Bank(hazard);
                else if (Is(beat, "flow"))
                {
                    // From a stone all at once; from its own feet, once the last piece is down.
                    if (Boss.Attack?.Id == "meteor") Pour(hazard.Cause, hazard.Position, hazard.Direction, hazard.Size, hazard.Width - 0.8f, FlowSeconds);
                    else if (run == beat.Again - 1 && _streams.TryGetValue(beat.Id, out var streams))
                        foreach (var stream in streams.Where(s => Vec2.Dot(s.Way, hazard.Direction) > 0.99f)) Pour(hazard.Cause, stream.At, stream.Way, CrustLong, CrustWide, FlowSeconds);
                }
                else if (Is(beat, "glow")) Melt(hazard.Cause, h => h.Width > 0 && Vec2.Dot(h.Direction, hazard.Direction) > 0.99f && hazard.Contains(MiddleOf(h), 0));
                else if (Is(beat, "fall"))
                {
                    if (_fellIn != beat.Id)
                    {
                        _fellIn = beat.Id;
                        _ashore.Clear();
                    }
                    _ashore.Add((hazard.Position, hazard.Size - FallenIn));
                    World.LayGround(Boss, hazard.Cause, PoolKind.Lava, hazard.Position, hazard.Direction, hazard.Size - FallenIn, 0, FlowSeconds, Boss.Attack?.Damage ?? 0);
                }
                else if (_floods.ContainsKey(hazard.Id))
                {
                    Sink();
                    _spent.Add(hazard.Id);
                }
                else if (Is(beat, "rain") || Is(beat, "fill") || Is(beat, "refill"))
                    World.LayGround(Boss, hazard.Cause, PoolKind.Lava, hazard.Position, hazard.Direction, hazard.Size - 0.5f, 0, FlowSeconds, Boss.Attack?.Damage ?? 0);
                else if (_heats.TryGetValue(hazard.Id, out var heat))
                {
                    Break(heat.Strips);
                    Melt(hazard.Cause, h => !heat.Strips.Any(s => s.Holds(MiddleOf(h))));
                    _spent.Add(hazard.Id);
                }
            }

            // Kept till the tick is over: who it strikes is asked after it has landed.
            readonly List<int> _spent = new List<int>();

            void Raise(Vec2 at, float radius, long until) => World._props.Add(new BossProp(World._nextId++, Boss.Id, PropKind.Boulder, at, radius, 0, until));

            // Its last phase has no charge and no step in it: wherever the charges before had left it, over the lava as often
            // as not, no one could reach it from then on. So it comes back to the middle of its isle to begin that.
            public override Vec2? RoarsAt => Boss.Phase == 3 ? Boss.Home : (Vec2?)null;

            // There as the roar breaks out, and turned to where it goes.
            void GoHome()
            {
                var way = Boss.Home - Boss.Position;
                if (way.LengthSquared < 1e-4f) return;
                Boss.Position += way * (1f / Math.Max(1, Boss.StateTicks));
                if (way.Length > 0.5f) Boss.Facing = way.Normalized;
            }

            public override void Work(List<Player> fighters)
            {
                if (Boss.State == BossState.Roar && RoarsAt != null) GoHome();
                foreach (int id in _spent)
                {
                    _heats.Remove(id);
                    _floods.Remove(id);
                }
                _spent.Clear();
                foreach (int id in _heats.Keys.Concat(_floods.Keys).Concat(_falling.Keys).Concat(_rolling.Keys).Where(id => World._hazards.All(h => h.Id != id)).ToList())
                {
                    _heats.Remove(id);
                    _floods.Remove(id);
                    _falling.Remove(id);
                    _rolling.Remove(id);
                }
                // It runs straight through its own.
                if (Boss.State != BossState.Charge) return;
                foreach (var stone in Stones.Where(s => Vec2.Distance(s.Position, Boss.Position) < s.Radius + Boss.Definition.Radius).ToList()) World._props.Remove(stone);
            }

            public override void Forget()
            {
                _falling.Clear();
                _heats.Clear();
                _floods.Clear();
                _ashore.Clear();
                _fellIn = null;
                _streams.Clear();
                _fell.Clear();
                _springs.Clear();
                _wells.Clear();
                _bars.Clear();
                _struck.Clear();
                _holes.Clear();
                _rolling.Clear();
                _spent.Clear();
            }
        }
    }
}
