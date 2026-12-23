using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The lava titan's boulders (Docs/Bosses.md, 용암 거인). What it throws or drives up (a beat named boulder) stays
    // standing where it lands, and its heat (a beat named heat, wherever that breaks out) burns all of the hall but the
    // strip behind each: read along the line from where the heat breaks out through the stone, not round the stone. A
    // stone holds off two of them, the second as a smaller one, and each time what flies off it goes down that very strip
    // (shard), so whoever hid must be out of it again. It also bowls them at whoever it is after (roll).
    public sealed partial class World
    {
        // Stones at once, how long one stands, and how wide one is whole and once it has held off a heat.
        public const int MostBoulders = 5;
        public const float BoulderSeconds = 14;
        public const float BoulderWhole = 1.35f, BoulderSplit = 0.95f;
        // How far behind a stone its shade runs, and how much wider than that what flies off it goes.
        public const float RockShade = 6.5f;
        const float ShardWider = 1.7f;
        // How long what wells up (a beat named lava) stays molten.
        const float LavaSeconds = 4;
        // No stone stands nearer its boss, or the wall, than this: there would be no room for the shade.
        const float BoulderFromBoss = 3.4f, BoulderFromWall = 3.6f;

        internal readonly struct RockStrip
        {
            public RockStrip(Vec2 at, Vec2 way, float wide)
            {
                At = at;
                Way = way;
                Wide = wide;
            }

            public readonly Vec2 At, Way;
            // From its middle line to its edge.
            public readonly float Wide;

            public bool Holds(Vec2 at)
            {
                var to = at - At;
                float along = Vec2.Dot(to, Way);
                return along >= 0 && along <= RockShade && MathF.Abs(to.X * Way.Y - to.Y * Way.X) <= Wide;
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

            public IEnumerable<BossProp> Stones => World.PropsOf(Boss, PropKind.Boulder);

            static bool Is(BossBeat beat, string name) => beat.Id.StartsWith(name, StringComparison.Ordinal);

            // How many heats a stone still holds off.
            static int LeftOf(BossProp stone) => stone.Radius > (BoulderWhole + BoulderSplit) / 2 ? 2 : 1;

            static float WideOf(int left) => left > 1 ? BoulderWhole : BoulderSplit;

            // Every repeat of a blow begins its beats over again (boost repeat): the stones wait for the last of them, or
            // each would throw its own.
            public override void Begins(BossAttack attack)
            {
                if (Boss.RepeatsLeft > 0) Boss.Score?.Due.RemoveAll(d => d.Beat.At > 0);
            }

            public override IReadOnlyList<DeviceSpot> Spots(BossBeat beat, int run, Player target)
            {
                if (Is(beat, "shard")) return _struck.Select(s => new DeviceSpot(s.At, s.Way, 0, s.Wide * 2 + ShardWider)).ToList();
                if (Is(beat, "roll"))
                    return Stones.Where(s => Vec2.Distance(s.Position, target.Position) > 0.5f)
                        .Select(s => new DeviceSpot(s.Position, (target.Position - s.Position).Normalized)).ToList();
                if (Is(beat, "fill") || Is(beat, "refill"))
                    return _holes.TryGetValue(Is(beat, "fill") ? "hoop" : "turned", out var holes) ? holes.Select(at => new DeviceSpot(at, Boss.Facing)).ToList() : (IReadOnlyList<DeviceSpot>)Array.Empty<DeviceSpot>();
                // Its vents, each toward whoever it is after.
                return World.PropsOf(Boss, PropKind.Vent).Select(v => new DeviceSpot(v.Position, Vec2.Distance(v.Position, target.Position) > 0.5f ? (target.Position - v.Position).Normalized : Boss.Facing)).ToList();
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
                    foreach (var strip in strips)
                        World.AddHazard(Boss, hazard.Cause, HazardShape.Line, strip.At, strip.Way, RockShade, strip.Wide * 2, 0, hazard.ResolveTick).Safe = true;
                }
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
                    if (left > 0 && way.Length > 0.5f) strips.Add(new RockStrip(at, way.Normalized, WideOf(left)));
                }
                foreach (var stone in Stones)
                    if (stone.Until > heat.ResolveTick) Add(stone.Position, LeftOf(stone), World.Tick - 1);
                foreach (var mark in _falling.Values)
                    if (mark.ResolveTick < heat.ResolveTick) Add(mark.Position, 2, mark.ResolveTick);
                return strips;
            }

            // What a finisher leaves in its own wake (rift) would else lie under every heat, over the whole hall.
            public override bool Pools => false;

            public override bool Spares(Hazard hazard, Vec2 at) => _heats.TryGetValue(hazard.Id, out var heat) && heat.Strips.Any(s => s.Holds(at));

            public override void Landed(Hazard hazard, BossBeat beat, int run)
            {
                if (_falling.Remove(hazard.Id))
                {
                    var stones = Stones.OrderBy(s => s.Until).ToList();
                    if (stones.Count >= MostBoulders) World._props.Remove(stones[0]);
                    Raise(hazard.Position, BoulderWhole, World.Tick + Ticks(BoulderSeconds));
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
                else if (_heats.TryGetValue(hazard.Id, out var heat))
                {
                    _struck.Clear();
                    _struck.AddRange(heat.Strips);
                    foreach (var stone in Stones.ToList())
                    {
                        World._props.Remove(stone);
                        if (LeftOf(stone) > 1) Raise(stone.Position, BoulderSplit, stone.Until);
                    }
                    _spent.Add(hazard.Id);
                }
            }

            // Kept till the tick is over: who it strikes is asked after it has landed.
            readonly List<int> _spent = new List<int>();

            void Raise(Vec2 at, float radius, long until) => World._props.Add(new BossProp(World._nextId++, Boss.Id, PropKind.Boulder, at, radius, 0, until));

            public override void Work(List<Player> fighters)
            {
                foreach (int id in _spent) _heats.Remove(id);
                _spent.Clear();
                foreach (int id in _heats.Keys.Concat(_falling.Keys).Concat(_rolling.Keys).Where(id => World._hazards.All(h => h.Id != id)).ToList())
                {
                    _heats.Remove(id);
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
                _struck.Clear();
                _holes.Clear();
                _rolling.Clear();
                _spent.Clear();
            }
        }
    }
}
