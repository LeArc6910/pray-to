using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The crystal queen's bent light (Docs/Bosses.md, 수정 거미 여왕). She never sets foot on the floor: she leaps from
    // crystal to crystal, and light leaves only the one she sits on. It runs in thin strokes from crystal to crystal and
    // turns at each, so where a stroke goes next is read off the crystal it is about to reach and not off whoever it is
    // after. Her crystals stay standing between her attacks as mirrors: a later one takes those it finds near where it
    // wants them and plants only what is missing, and a free stroke is bent by any that stands in its way. A crystal
    // broken bends nothing, and its shards lie glittering for a while: a stroke that runs over them ends there and
    // scatters in three short ones. The beats that are hers (from=device) are told apart by name.
    public sealed partial class World
    {
        // How long a crystal of hers stands, how long the shards of a broken one scatter light, and the least room a
        // crystal keeps to the wall and to her.
        public const float QueenCrystalSeconds = 26, QueenShardSeconds = 8;
        const float QueenKeepSeconds = 10, QueenCageSeconds = 13;
        const float QueenWallRoom = 1.6f, QueenBodyRoom = 1.1f;

        internal sealed class QueenLight : BossDevice
        {
            sealed class Facet
            {
                public Vec2 At;
                public BossProp Crystal;
                public bool Broken, Marked;
            }

            // The crystals of the attack under way, in the order the light reaches them: first the _own it is written
            // over, then the others that stand about the room.
            readonly List<Facet> _facets = new List<Facet>();
            int _own;
            // The marks that leave a crystal, by that crystal's place.
            readonly Dictionary<int, int> _leaving = new Dictionary<int, int>();
            // For each spot last given, the crystal its marks leave (-1 for hers or none).
            readonly List<(Vec2 At, Vec2 Way, int Facet)> _given = new List<(Vec2, Vec2, int)>();
            // Those she planted herself; the prison's are not hers to clear.
            readonly List<BossProp> _planted = new List<BossProp>();
            readonly List<BossProp> _known = new List<BossProp>();
            // Where a broken one's shards lie, and until when; those a volley has run into already.
            readonly List<(Vec2 At, long Until)> _shards = new List<(Vec2, long)>();
            readonly HashSet<int> _scattered = new HashSet<int>();
            // Where she sits, or is about to; the seats of an attack that leaps more than once; those she has left, where
            // a crystal is to stand again.
            Vec2 _seat, _middle, _way;
            readonly List<Vec2> _seats = new List<Vec2>();
            readonly List<Vec2> _left = new List<Vec2>();
            bool _leaves;
            // Until when the prison's crystals stand at the least: while light runs over them, and until the crown is lit
            // over them after it.
            long _held;
            int _side = 1;

            // How near a spot asked a crystal has to stand to do for it.
            const float NearEnough = 2.4f;
            // How far aside a free stroke leaves a crystal it runs into, how near it has to pass, and how often.
            const float Bend = 55, BendReach = 0.8f;
            const int MostBends = 2;
            // How near shards a stroke has to pass, and the three it scatters in.
            const float ShardReach = 1.1f, ScatterTurn = 38, ScatterLength = 4;
            // The most marks of hers at once (the wire's).
            const int MostMarks = 16;
            const float LeapSeconds = 0.45f;

            static bool Is(BossBeat beat, string name) => beat.Id.StartsWith(name, StringComparison.Ordinal);

            Vec2 Turned(Vec2 way, float degrees) => Vec2.FromAngle(way.Angle + _side * degrees * MathF.PI / 180);

            float Body => Boss.Definition.Radius + PropRadius(PropKind.Crystal) + QueenBodyRoom;

            IEnumerable<BossProp> Standing => World.PropsOf(Boss, PropKind.Crystal);

            // ---- Where she sits ----

            // The seat for a spot asked: a crystal that stands near it, or the spot itself.
            Vec2 Seat(Vec2 at)
            {
                at = KeepOnFloor(Boss, at, QueenWallRoom + 0.4f);
                var near = Standing.Where(p => Vec2.Distance(p.Position, at) < NearEnough && Vec2.Distance(p.Position, Boss.Position) > Body).OrderBy(p => Vec2.Distance(p.Position, at)).FirstOrDefault();
                return near != null ? KeepOnFloor(Boss, near.Position, QueenWallRoom) : at;
            }

            // Round them from where she sits now, so that she is never long at the same side: so far from the middle.
            Vec2 Flank(float degrees, float far) => Seat(_middle + Turned(_way * -1, degrees) * far);

            void Leap(Vec2 to, float tell)
            {
                var from = Boss.Rides.Count > 0 ? Boss.Rides[Boss.Rides.Count - 1].To : Boss.Position;
                _seat = to;
                if (Vec2.Distance(from, to) < 0.3f) return;
                long lands = World.Tick + Ticks(tell);
                Boss.Rides.Add(new TwinRide { From = from, To = to, Starts = lands - Ticks(LeapSeconds), Lands = lands });
                if (_leaves) _left.Add(from);
            }

            // ---- Her crystals ----

            // In from the wall, and clear of her seat and of the others.
            Vec2 Room(Vec2 at)
            {
                for (int tries = 0; tries < 3; tries++)
                {
                    at = KeepOnFloor(Boss, at, QueenWallRoom);
                    at = Clear(at, _seat, Body);
                    foreach (var other in _facets) at = Clear(at, other.At, 2 * PropRadius(PropKind.Crystal) + 1.2f);
                }
                return KeepOnFloor(Boss, at, QueenWallRoom);
            }

            Vec2 Clear(Vec2 at, Vec2 of, float least)
            {
                var off = at - of;
                return off.Length >= least ? at : of + (off.Length > 0.05f ? off.Normalized : _way) * least;
            }

            // The crystals an attack runs over: those that stand near enough, and new ones where none does.
            void Cut(params Vec2[] spots)
            {
                foreach (var spot in spots)
                {
                    var at = KeepOnFloor(Boss, spot, QueenWallRoom);
                    var near = Standing.Where(p => Vec2.Distance(p.Position, at) < NearEnough && Vec2.Distance(p.Position, _seat) > Body && _facets.All(f => f.Crystal != p))
                        .OrderBy(p => Vec2.Distance(p.Position, at)).FirstOrDefault();
                    // One it finds stands through the attack.
                    if (near != null) near.Until = Math.Max(near.Until, World.Tick + Ticks(QueenKeepSeconds));
                    _facets.Add(near != null ? new Facet { At = near.Position, Crystal = near } : new Facet { At = Room(at) });
                }
                _own = _facets.Count;
            }

            void Guests()
            {
                foreach (var crystal in Standing.ToList())
                    if (_facets.All(f => f.Crystal != crystal)) _facets.Add(new Facet { At = crystal.Position, Crystal = crystal });
            }

            // A crystal rises; with too many standing the oldest that this attack does not run over goes first.
            BossProp Plant(Vec2 at, float seconds = QueenCrystalSeconds)
            {
                if (World._props.Count(p => p.Owner == Boss.Id) >= BossTerrainSheet.MaxProps)
                {
                    var spare = Standing.Where(p => !_facets.Take(_own).Any(f => f.Crystal == p)).OrderBy(p => p.Id).FirstOrDefault();
                    if (spare == null) return null;
                    World._props.Remove(spare);
                }
                var crystal = World.RaiseProp(Boss, PropKind.Crystal, at, seconds);
                if (crystal == null) return null;
                _planted.Add(crystal);
                _known.Add(crystal);
                return crystal;
            }

            void Shatter()
            {
                foreach (var crystal in _planted) World._props.Remove(crystal);
                _planted.Clear();
            }

            // The prison's crystals as they stand, or as they are about to, round the middle one after another.
            void Cage()
            {
                if (_facets.Count > 0) return;
                var spots = World._hazards.Where(h => h.Source == Boss.Id && h.RaisesCrystal && h.ResolveTick >= World.Tick).Select(h => h.Position).ToList();
                if (spots.Count == 0) spots = Standing.Where(p => !_planted.Contains(p)).Select(p => p.Position).ToList();
                if (spots.Count == 0 && World._forcing)
                {
                    // The playtests' asked for without the prison before it: it raises its own.
                    float reach = FloorRadius(Boss) * CageShare;
                    for (int i = 0; i < CageCrystals; i++)
                        if (Plant(Boss.Arena.Out(Vec2.FromAngle(_way.Angle + (i + 0.5f) * 2 * MathF.PI / CageCrystals), reach)) is BossProp crystal) spots.Add(crystal.Position);
                }
                foreach (var at in spots.OrderBy(s => (s - Boss.Home).Angle)) _facets.Add(new Facet { At = at });
                _own = _facets.Count;
                _held = World.Tick + Ticks(QueenCageSeconds);
            }

            // ---- An attack begins ----

            public override void Begins(BossAttack attack)
            {
                var target = World.FindPlayer(Boss.TargetId);
                _middle = target?.Position ?? Boss.Home;
                _way = Vec2.Distance(_middle, Boss.Position) > 0.5f ? (_middle - Boss.Position).Normalized : Boss.Facing;
                _side = Boss.Score?.Side ?? 1;
                _facets.Clear();
                _leaving.Clear();
                _seats.Clear();
                _own = 0;
                _held = 0;
                _leaves = true;
                _seat = Boss.Position;
                switch (attack.Id)
                {
                    case "bite":
                        // Close by them, with a crystal at each corner round her.
                        Sit(Flank(75, 4.2f));
                        for (int i = 0; i < 4; i++) Cut(_seat + Turned(_way, 45 + 90 * i) * 6);
                        break;
                    case "pounce":
                        break;
                    case "shard_ring":
                        // The corners of a triangle round them, and she sits on one.
                        Sit(Flank(110, 5.6f));
                        Cut(_middle + Turned(_way, 60) * 5.6f, _middle + Turned(_way, -60) * 5.6f);
                        break;
                    case "web_quake":
                        // A zigzag: to one side of them, across them, across again behind them, on to whatever else stands.
                        Sit(Flank(60, 6));
                        Cut(_middle - Turned(_way, 90) * 3.8f - _way * 0.8f, _middle + Turned(_way, 90) * 3.8f + _way * 0.8f, _middle - Turned(_way, 90) * 3.2f + _way * 4.4f);
                        break;
                    case "resonance":
                        Sit(Flank(90, 8));
                        for (int i = 0; i < 4; i++) Cut(_middle + Turned(_way, 45 + 90 * i) * 4.2f);
                        break;
                    case "crystal_cross":
                        Sit(Flank(100, 6));
                        Cut(_middle - Turned(_way, 90) * 3.4f, _middle + Turned(_way, 90) * 3.4f + _way * 1.5f);
                        break;
                    case "venom_share":
                        Sit(Flank(120, 6));
                        Cut(_middle - Turned(_way, 90) * 5.4f, _middle + Turned(_way, 90) * 5.4f);
                        break;
                    case "shard_hail":
                    case "prison":
                        // In the middle of the prison's own, and nothing left behind to stand in their way.
                        _leaves = false;
                        Shatter();
                        Sit(Boss.Home);
                        if (attack.Id == "shard_hail") Cage();
                        return;
                }
                Guests();
            }

            // From here on everything is measured from there.
            void Sit(Vec2 at)
            {
                _seat = at;
                if (Vec2.Distance(_middle, at) > 0.5f) _way = (_middle - at).Normalized;
                _seats.Add(at);
            }

            // ---- The light ----

            // A stroke from a crystal (-1: hers) as far as it goes. It ends in shards that lie in its way and scatters.
            void Put(List<DeviceSpot> spots, int facet, Vec2 at, Vec2 way, float length)
            {
                int met = -1;
                for (int i = 0; i < _shards.Count; i++)
                {
                    var off = _shards[i].At - at;
                    float along = Vec2.Dot(off, way);
                    if (along < 1.2f || along > length - 0.4f || (off - way * along).Length > ShardReach) continue;
                    met = i;
                    length = along;
                }
                Give(spots, facet, at, way, length);
                if (met < 0 || !_scattered.Add(met)) return;
                for (int i = -1; i <= 1; i++)
                    if (Free(spots)) Give(spots, facet, _shards[met].At, Turned(way, ScatterTurn * i), ScatterLength);
            }

            bool Free(List<DeviceSpot> spots) => spots.Count + World._hazards.Count(h => h.Source == Boss.Id) < MostMarks;

            void Give(List<DeviceSpot> spots, int facet, Vec2 at, Vec2 way, float length = 0)
            {
                _given.Add((at, way, facet));
                spots.Add(new DeviceSpot(at, way, length));
            }

            // From one to another of an attack's crystals (-1: hers); to a broken one it runs on to the wall, and nothing
            // leaves one that is broken.
            void Between(List<DeviceSpot> spots, int from, int to)
            {
                if (Gone(from)) return;
                var at = Spot(from);
                var way = (Spot(to) - at).Normalized;
                Put(spots, from, at, way, Gone(to) ? Wall(at, way) : Vec2.Distance(at, Spot(to)));
            }

            bool Gone(int facet) => facet >= 0 && _facets[facet].Broken;
            Vec2 Spot(int facet) => facet < 0 ? _seat : _facets[facet].At;

            float Wall(Vec2 at, Vec2 way) => ToWall(Boss, at, way, 28);

            // A free stroke: to the wall, and bent by each crystal it runs into, always to the same hand.
            void Shine(List<DeviceSpot> spots, int from, Vec2 at, Vec2 way)
            {
                for (int bends = 0; ; bends++)
                {
                    float far = Wall(at, way);
                    int into = -1;
                    for (int i = 0; i < _facets.Count && bends < MostBends; i++)
                    {
                        if (i == from || _facets[i].Broken || i >= _own && !World._props.Contains(_facets[i].Crystal)) continue;
                        var off = _facets[i].At - at;
                        float along = Vec2.Dot(off, way);
                        if (along < 1 || along > far || (off - way * along).Length > BendReach) continue;
                        into = i;
                        far = along;
                    }
                    var end = into < 0 ? at + way * far : _facets[into].At;
                    if (into >= 0) way = (end - at).Normalized;
                    Put(spots, from, at, way, into < 0 ? far : Vec2.Distance(at, end));
                    if (into < 0 || !Free(spots)) return;
                    at = end;
                    way = Turned(way, Bend);
                    from = into;
                }
            }

            public override IReadOnlyList<DeviceSpot> Spots(BossBeat beat, int run, Player target)
            {
                var spots = new List<DeviceSpot>();
                _given.Clear();
                _scattered.Clear();
                if (Is(beat, "land"))
                {
                    // Where she comes down. A pounce is after them anew every time.
                    if (_seats.Count <= run)
                    {
                        _middle = target.Position;
                        var from = _seats.Count > 0 ? _seat : Boss.Position;
                        _way = Vec2.Distance(_middle, from) > 0.5f ? (_middle - from).Normalized : Boss.Facing;
                        _seats.Add(Seat(_middle));
                    }
                    Leap(_seats[run], beat.Tell);
                    spots.Add(new DeviceSpot(_seat, _way));
                }
                else if (Is(beat, "drop"))
                {
                    // And down on where they have got to.
                    Leap(Seat(target.Position), beat.Tell);
                    spots.Add(new DeviceSpot(_seat, _way));
                }
                else if (Is(beat, "plant"))
                {
                    for (int i = 0; i < _own; i++)
                        if (_facets[i].Crystal == null) spots.Add(new DeviceSpot(_facets[i].At, _way));
                }
                else if (Is(beat, "fang")) spots.Add(new DeviceSpot(_seat, Vec2.Distance(target.Position, _seat) > 0.5f ? (target.Position - _seat).Normalized : _way));
                else if (Is(beat, "gleam"))
                {
                    // Out of the crystal she has just come down on, every way.
                    if (run < _seats.Count)
                        for (int i = 0; i < Gleams; i++) Shine(spots, -1, _seats[run], Turned(_way, 360f / Gleams * (i + (run % 2 == 0 ? 0.5f : 0))));
                }
                else if (Is(beat, "spoke"))
                {
                    // To each of the crystals round her, and on from there, turned aside.
                    for (int i = 0; i < _own; i++)
                    {
                        Between(spots, -1, i);
                        if (!_facets[i].Broken) Beyond(spots, i, Turned((_facets[i].At - _seat).Normalized, Bend));
                    }
                }
                else if (Is(beat, "ring"))
                {
                    for (int i = 0; i < _own; i++) Between(spots, i, (i + 1) % _own);
                }
                else if (Is(beat, "sides"))
                {
                    // All three at once: what they leave is the middle.
                    for (int i = 0; i <= _own; i++) Between(spots, i - 1, i == _own ? -1 : i);
                }
                else if (Is(beat, "median"))
                {
                    // From every corner through the middle.
                    for (int i = -1; i < _own; i++)
                        if (!Gone(i)) Beyond(spots, i, (Centre() - Spot(i)).Normalized);
                }
                else if (Is(beat, "spray"))
                {
                    // And from every corner outward; the second time between the strokes of the first.
                    bool again = Is(beat, "spray_again");
                    for (int i = -1; i < _own; i++)
                        for (float k = again ? -0.5f : -1; k <= 1 && !Gone(i); k++) Beyond(spots, i, Turned((Spot(i) - Centre()).Normalized, 42 * k));
                }
                else if (Is(beat, "ray"))
                {
                    if (run < Steps) Step(spots, run);
                }
                else if (Is(beat, "back"))
                {
                    // The whole of it at once.
                    for (int i = 0; i < Steps; i++) Step(spots, i);
                }
                else if (Is(beat, "cross"))
                {
                    // And out of each of them to either side, square to the way it came in.
                    for (int i = 0; i < _own; i++)
                        for (int hand = -1; hand <= 1 && !_facets[i].Broken; hand += 2) Beyond(spots, i, Turned((Spot(i) - Spot(i - 1)).Normalized, hand * 90));
                }
                else if (Is(beat, "split"))
                {
                    // Four arms out of each in turn, an eighth of a turn on every time, and of all at once when all have
                    // had theirs: then the one she sits on as well.
                    int turn = run % (_own + 1);
                    for (int i = turn == _own ? -1 : 0; i < _own; i++)
                        if (!Gone(i) && (turn == i || turn == _own))
                            for (int k = 0; k < 4; k++) Beyond(spots, i, Turned(_way, 90 * k + 45 * run + 25));
                }
                else if (Is(beat, "white"))
                {
                    for (int i = 0; i < _own; i++) Between(spots, -1, i);
                }
                else if (Is(beat, "prism"))
                {
                    for (int i = 0; i < _own; i++)
                        if (!_facets[i].Broken) Give(spots, i, _facets[i].At, (_middle - _facets[i].At).Normalized);
                }
                else if (Is(beat, "part")) Part(run, spots);
                else if (Is(beat, "meet"))
                {
                    // Where they met, while either is left to come back there.
                    if (_facets.Take(_own).Any(f => !f.Broken)) spots.Add(new DeviceSpot(_middle, _way));
                }
                else if (Is(beat, "call"))
                {
                    if (run < _own) Between(spots, -1, run);
                }
                else if (Is(beat, "tone"))
                {
                    if (run < _own && !_facets[run].Broken) Give(spots, run, _facets[run].At, _way);
                }
                else if (Is(beat, "chord"))
                {
                    // All of them together: what they leave is the spot between them.
                    for (int i = 0; i < _own; i++)
                        if (!_facets[i].Broken) Give(spots, i, _facets[i].At, _way);
                }
                else if (Is(beat, "wall"))
                {
                    Cage();
                    if (_own > 1 && run < _own) Between(spots, run, (run + 1) % _own);
                }
                else if (Is(beat, "flash"))
                {
                    // All of the wall at once.
                    for (int i = 0; i < _own && _own > 1; i++) Between(spots, i, (i + 1) % _own);
                }
                else if (Is(beat, "star"))
                {
                    // Over every other of the six: three strokes, then the other three.
                    int n = _own;
                    if (n > 2 && run < n)
                    {
                        int at = n % 2 == 1 ? run * 2 % n : (run % (n / 2) * 2 + run / (n / 2)) % n;
                        Between(spots, at, (at + 2) % n);
                    }
                }
                else if (Is(beat, "odd") || Is(beat, "even"))
                {
                    for (int i = Is(beat, "odd") ? 1 : 0; i < _own; i += 2)
                        if (!_facets[i].Broken) Give(spots, i, _facets[i].At, _way);
                }
                else if (Is(beat, "crown"))
                {
                    // From her to those that do not burst: first the odd ones, then the even; the last ones on to the wall.
                    bool again = Is(beat, "crown_again");
                    for (int i = 1 - run % 2; i < _own; i += 2)
                        if (again) Beyond(spots, -1, (Spot(i) - _seat).Normalized);
                        else Between(spots, -1, i);
                }
                else if (Is(beat, "bloom"))
                {
                    // Out of the middle of each of the walls that still stand.
                    for (int i = 0; i < _own && _own > 1; i++)
                        if (!_facets[i].Broken)
                        {
                            var half = (_facets[i].At + _facets[(i + 1) % _own].At) * 0.5f;
                            Give(spots, i, half, (half - Boss.Home).Normalized);
                        }
                }
                else if (Is(beat, "flare"))
                {
                    for (int i = 0; i < _own; i++)
                        if (!_facets[i].Broken) Give(spots, i, _facets[i].At, (_facets[i].At - Boss.Home).Normalized);
                }
                return spots;
            }

            // How many strokes leave a crystal she comes down on.
            const int Gleams = 6;

            // From one to the wall, nothing turning it.
            void Beyond(List<DeviceSpot> spots, int facet, Vec2 way) => Put(spots, facet, Spot(facet), way, Wall(Spot(facet), way));

            Vec2 Centre()
            {
                var sum = _seat;
                for (int i = 0; i < _own; i++) sum += _facets[i].At;
                return sum / (_own + 1);
            }

            // The zigzag's strokes: from her to the first, from each to the next, and from the last a free one.
            int Steps => _own + 1;

            void Step(List<DeviceSpot> spots, int number)
            {
                if (Gone(number - 1)) return;
                if (number < _own) Between(spots, number - 1, number);
                else Shine(spots, number - 1, Spot(number - 1), Turned(_way, 100));
            }

            // How far the two lights part from each other at each step once they have met, until they run into the crystals
            // they came from.
            const float PartTurn = 36;

            // The crown's two lights met in the middle: out of there, square to the way they came, one the one way and
            // one the other, and each opens in two that part further every time; at the last those of the one and of the
            // other are one again, over the crystals. A crystal broken takes its half along.
            void Part(int run, List<DeviceSpot> spots)
            {
                for (int i = 0; i < _own; i++)
                {
                    if (_facets[i].Broken) continue;
                    var way = i == 0 ? _way : _way * -1;
                    float apart = Math.Min(run * PartTurn, 90);
                    for (int hand = -1; hand <= (run == 0 || apart >= 90 ? -1 : 1); hand += 2) Give(spots, i, _middle + way * 0.2f, Turned(way, hand * apart));
                }
            }

            public override void Laid(Hazard hazard, BossBeat beat, int run)
            {
                foreach (var (at, way, facet) in _given)
                {
                    if (facet < 0 || Vec2.Distance(at, hazard.Position) > 0.05f || Vec2.Distance(way, hazard.Direction) > 0.05f && beat.Shape != HazardShape.Cone) continue;
                    _leaving[hazard.Id] = facet;
                    hazard.OfProp = _facets[facet].Crystal?.Id ?? 0;
                    if (Is(beat, "tone")) hazard.Order = run + 1;
                    break;
                }
            }

            public override void Landed(Hazard hazard, BossBeat beat, int run)
            {
                _leaving.Remove(hazard.Id);
                if (!Is(beat, "plant")) return;
                var crystal = Plant(hazard.Position);
                if (crystal == null) return;
                foreach (var facet in _facets)
                    if (facet.Crystal == null && Vec2.Distance(facet.At, crystal.Position) < 0.6f) facet.Crystal = crystal;
            }

            // What has risen where it was to, what has been broken since, and the crystal she has left.
            public override void Work(List<Player> fighters)
            {
                World.Ride(Boss);
                _shards.RemoveAll(s => s.Until <= World.Tick);
                foreach (var crystal in _known)
                    if (crystal.Health <= 0) _shards.Add((crystal.Position, World.Tick + Ticks(QueenShardSeconds)));
                _known.Clear();
                _known.AddRange(Standing);
                Seats();
                for (int i = 0; i < _facets.Count; i++)
                {
                    var facet = _facets[i];
                    if (facet.Broken) continue;
                    facet.Crystal ??= _known.FirstOrDefault(p => Vec2.Distance(p.Position, facet.At) < 0.6f);
                    if (facet.Crystal == null) continue;
                    if (_held > 0) facet.Crystal.Until = Math.Max(facet.Crystal.Until, _held);
                    facet.Broken = !World._props.Contains(facet.Crystal);
                    // Marks shown before it had risen go with it as well.
                    if (!facet.Marked)
                        foreach (var hazard in World._hazards)
                            if (_leaving.TryGetValue(hazard.Id, out int of) && of == i) hazard.OfProp = facet.Crystal.Id;
                    facet.Marked = true;
                }
            }

            // The one she comes down on is hers and no thing of its own any more; one stands where she was once she is off.
            void Seats()
            {
                foreach (var crystal in Standing.ToList())
                    if (Vec2.Distance(crystal.Position, Boss.Position) < 1 && Boss.Rides.All(r => r.Starts > World.Tick)) World._props.Remove(crystal);
                for (int i = _left.Count - 1; i >= 0; i--)
                {
                    if (Vec2.Distance(_left[i], Boss.Position) < Body) continue;
                    if (Vec2.Distance(_left[i], _seat) > Body) Plant(_left[i]);
                    _left.RemoveAt(i);
                }
            }

            public override void Forget()
            {
                _facets.Clear();
                _own = 0;
                _leaving.Clear();
                _planted.Clear();
                _known.Clear();
                _shards.Clear();
                _seats.Clear();
                _left.Clear();
            }
        }
    }
}
