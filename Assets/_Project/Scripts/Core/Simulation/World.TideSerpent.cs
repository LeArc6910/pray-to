using System;
using System.Collections.Generic;

namespace Game.Core
{
    // The tide serpent and its water (Docs/BossRemake.md 4, Docs/BossPersonality.md). The water stands in from one side of
    // the room up to a line, the brim, and stays there when an attack is over: the next begins from it. Every step of it
    // strikes the ground it takes or gives back. The serpent itself is never far from its own blows: it swims in bends, a
    // length of its back after another, fast where it is wet and slow where it is dry. Beats are named by what they are:
    //   turn    the whole way from ebb to flood, or back
    //   push    the same by its tail, a third of the brim after another from the side the tail comes from
    //   flow    a step of it; from flood it starts again at the ebb
    //   sea     it leaves, and comes in from another wall
    //   wet dry all that is under water, all that is not
    //   under   whichever of the two the player stands on
    //   brim    along the water's edge, wall to wall
    //   spill   from the edge nearest the player, at them; hose keeps to where the first of it stood
    //   rows    bubbles over the bed from the sea to the land, every other row between those before
    //   front   a wave that comes in aslant
    //   swim    its body in bends through the player, from the sea on to the land; wind along the brim. A 2 crosses the first
    //   clench  the bends of the last of those drawn tight
    //   loop    its body once round, out of the water and back into it, a 2 round the player; eddy is what it went round
    //   coil    where its back breaks the water: by the player, and to both sides
    public sealed partial class World
    {
        internal sealed partial class SerpentTide : BossDevice
        {
            // How far the brim stands past the middle, away from the sea.
            public const float Ebb = -4.5f, Flood = 4.5f;
            const float Step = 3;
            // Past every wall of the room.
            const float Reach = 15;
            // The sea is this far round from the player it first comes for, in degrees, and goes this far round when it
            // comes in from another wall; a wave comes in this far aslant.
            const float Beside = 40, Round = 100, Aslant = 24;
            // The brim is pushed in as many parts, parted this far to both sides of its middle.
            const int Parts = 3;
            const float Parting = 4.5f;
            // A bend of its body: how far out, how long there and back, and how much of the room it swims through to both
            // sides of the middle; the lengths of its back that show at once.
            public const float Bend = 3.2f;
            const float Wave = 14, Swims = 13;
            public const int Lengths = 2, Arcs = 3;
            // How much further each length runs than the bend needs, so that no gap is left where two meet.
            const float Overlap = 0.8f;
            // How long it takes to where a blow is to come from: out of the water in a dash, over land dragging itself.
            public const float Swift = 0.35f, Slow = 1.0f;

            // How the water lies and where its brim stands, part by part, and how it will once what is marked has landed.
            Vec2 _shownWay = new Vec2(0, 1), _way = new Vec2(0, 1);
            readonly float[] _levels = { Ebb, Ebb, Ebb }, _coming = { Ebb, Ebb, Ebb };
            float _pushed;
            int _phase, _side = 1;
            bool _stale;
            (Vec2 At, Vec2 Way) _hose;
            // Through where its body bends, which way on, how much of that lies behind and to which side it bends first.
            (Vec2 At, Vec2 Way, float From, int Sense) _bends;
            Vec2 _round;
            // Where it swims next, and by when.
            readonly List<(long Tick, Vec2 At)> _track = new List<(long, Vec2)>();
            readonly Dictionary<int, float> _crabs = new Dictionary<int, float>();

            // From the sea to the land, and how far the water has come.
            public Vec2 Way => _shownWay;
            public float Level => _levels[1];
            Vec2 Along => new Vec2(-_way.Y, _way.X);

            static int PartOf(float aside) => aside < -Parting ? 0 : aside > Parting ? 2 : 1;
            float LevelAt(Vec2 at) => _levels[PartOf(Vec2.Dot(at - Boss.Home, new Vec2(-_shownWay.Y, _shownWay.X)))];

            public bool Wet(Vec2 at) => Vec2.Dot(at - Boss.Home, _shownWay) < LevelAt(at) || Piled(at);

            public override void Begins(BossAttack attack)
            {
                // What an attack cut short had marked never came.
                _way = _shownWay;
                Array.Copy(_levels, _coming, Parts);
                _track.Clear();
                var roll = new GameRandom(World._forageSeed + (ulong)World.Tick, stream: 10100 + (ulong)Boss.Id);
                _side = roll.NextFloat() < 0.5f ? -1 : 1;
                if (_phase != Boss.Phase) Rise();
                BeginsUltimate(attack.Id);
            }

            void Rise()
            {
                // A phase of its own, a sea of its own.
                _phase = Boss.Phase;
                var target = World._players.Find(p => p.Id == Boss.TargetId);
                var to = target == null ? Boss.Facing : target.Position - Boss.Home;
                if (to.LengthSquared < 0.25f) to = Boss.Facing;
                _way = _shownWay = Vec2.FromAngle(to.Angle + MathF.PI + _side * Beside * MathF.PI / 180);
                Array.Fill(_levels, Ebb);
                Array.Fill(_coming, Ebb);
                _stale = true;
            }

            // The water put where a test would have it.
            internal void Stand(float level)
            {
                Array.Fill(_levels, level);
                Array.Fill(_coming, level);
                Show();
            }

            Vec2 At(float depth, float aside = 0) => Boss.Home + _way * depth + Along * aside;

            // From wall to wall along the water's edge, between two depths; as many as the brim is uneven.
            List<DeviceSpot> Strips(Func<int, float> from, Func<int, float> to)
            {
                var strips = new List<DeviceSpot>();
                for (int first = 0, next; first < Parts; first = next)
                {
                    float near = from(first), far = to(first);
                    for (next = first + 1; next < Parts && from(next) == near && to(next) == far; next++) { }
                    if (MathF.Abs(far - near) < 0.1f) continue;
                    float left = first == 0 ? -Reach : Parting * (first * 2 - Parts), right = next == Parts ? Reach : Parting * (next * 2 - Parts);
                    strips.Add(new DeviceSpot(At((near + far) / 2, left), Along, right - left, MathF.Abs(far - near)));
                }
                return strips;
            }

            List<DeviceSpot> Move(float to, int part = -1)
            {
                var was = (float[])_coming.Clone();
                for (int i = 0; i < Parts; i++) if (part < 0 || part == i) _coming[i] = to;
                return Strips(i => was[i], i => _coming[i]);
            }

            // On the last of its bends, this far on from the player.
            Vec2 BendAt(float on) => _bends.At + _bends.Way * on + new Vec2(-_bends.Way.Y, _bends.Way.X) * (_bends.Sense * Bend * MathF.Sin(on * 2 * MathF.PI / Wave));

            static DeviceSpot Length(Vec2 from, Vec2 to)
            {
                var way = (to - from).Normalized;
                return new DeviceSpot(from - way * (Overlap / 2), way, Vec2.Distance(from, to) + Overlap);
            }

            public override IReadOnlyList<DeviceSpot> Spots(BossBeat beat, int run, Player target)
            {
                if (UltimateSpots(beat, run, target) is List<DeviceSpot> theirs) return theirs;
                string name = NameOf(beat);
                var from = target.Position - Boss.Home;
                float aside = Math.Clamp(Vec2.Dot(from, Along), -9, 9), depth = Vec2.Dot(from, _way), brim = _coming[PartOf(aside)];
                switch (name)
                {
                    case "turn":
                        return Move(_coming[1] < 0 ? Flood : Ebb);
                    case "push":
                        if (run == 0) _pushed = _coming[1] < 0 ? Flood : Ebb;
                        return Move(_pushed, _side > 0 ? run : Parts - 1 - run);
                    case "flow":
                        if (_coming[1] >= Flood - 0.1f) Array.Fill(_coming, Ebb);
                        return Move(Math.Min(Flood, _coming[1] + Step));
                    case "sea":
                        _way = Vec2.FromAngle(_way.Angle + _side * Round * MathF.PI / 180);
                        Array.Fill(_coming, beat.Width - Reach);
                        return Strips(_ => -Reach, i => _coming[i]);
                    case "wet":
                        return Strips(_ => -Reach, i => _coming[i]);
                    case "dry":
                        return Strips(i => _coming[i], _ => Reach);
                    case "under":
                        return depth < brim ? Strips(_ => -Reach, i => _coming[i]) : Strips(i => _coming[i], _ => Reach);
                    case "brim":
                        return Strips(i => _coming[i] - beat.Width / 2, i => _coming[i] + beat.Width / 2);
                    case "spill":
                    case "hose":
                    {
                        if (name == "hose" && run > 0) return new[] { new DeviceSpot(_hose.At, _hose.Way) };
                        var at = At(brim, aside);
                        var to = target.Position - at;
                        var way = to.Length > 1.5f ? to.Normalized : _way;
                        _hose = (at, way);
                        return new[] { new DeviceSpot(at, way) };
                    }
                    case "rows":
                        return new[] { new DeviceSpot(At(0, run % 2 == 0 ? 0 : beat.Gap / 2), _way) };
                    case "front":
                    {
                        var way = Vec2.FromAngle(Along.Angle + _side * Aslant * MathF.PI / 180);
                        return new[] { new DeviceSpot(At(-Swims + beat.Width * (run + 0.5f)) - way * (Reach * 1.2f), way, Reach * 2.4f) };
                    }
                    case "swim":
                    case "wind":
                    {
                        if (run == 0)
                        {
                            bool across = name == "swim" != beat.Id.EndsWith("2");
                            var way = across ? _way : Along;
                            // Out of the sea, or from whichever end is nearer to it.
                            if (!across && Vec2.Dot(Boss.Position - target.Position, way) > 0) way = way * -1;
                            _bends = (target.Position, way, -Swims - Vec2.Dot(from, way), beat.Id.EndsWith("2") ? -_side : _side);
                        }
                        var lengths = new DeviceSpot[Lengths];
                        float each = Swims * 2 / (beat.Again * Lengths);
                        for (int i = 0; i < Lengths; i++)
                        {
                            float on = _bends.From + (run * Lengths + i) * each;
                            lengths[i] = Length(BendAt(on), BendAt(on + each));
                        }
                        return lengths;
                    }
                    case "clench":
                    {
                        var bends = new List<DeviceSpot>();
                        for (float on = Wave / 4 - Wave * 2; on < Wave * 2; on += Wave / 2)
                        {
                            var at = _bends.At + _bends.Way * on;
                            if (Vec2.Distance(at, Boss.Home) < Swims) bends.Add(new DeviceSpot(at, _bends.Way));
                        }
                        return bends;
                    }
                    case "loop":
                    {
                        // Across the brim, and the second time round the player.
                        if (run == 0) _round = At(beat.Id.EndsWith("2") ? depth : Math.Clamp(brim, depth - beat.Size, depth + beat.Size), aside);
                        var arcs = new DeviceSpot[Arcs];
                        float each = _side * 2 * MathF.PI / (beat.Again * Arcs), sea = _way.Angle + MathF.PI;
                        for (int i = 0; i < Arcs; i++)
                        {
                            float on = sea + (run * Arcs + i) * each;
                            arcs[i] = Length(_round + Vec2.FromAngle(on) * beat.Size, _round + Vec2.FromAngle(on + each) * beat.Size);
                        }
                        return arcs;
                    }
                    case "eddy":
                        return new[] { new DeviceSpot(_round, _way) };
                    case "coil":
                    {
                        float by = Math.Min(depth, brim - 1);
                        return new[] { new DeviceSpot(At(by, aside), _way), new DeviceSpot(At(by - 1.5f, aside - 8), _way), new DeviceSpot(At(by - 1.5f, aside + 8), _way) };
                    }
                    default:
                        throw new InvalidOperationException($"해류 뱀의 물때는 '{beat.Id}'를 모릅니다.");
                }
            }

            static string NameOf(BossBeat beat) => beat.Id.TrimEnd('1', '2', '3', '4', '5', '6', '7', '8', '9');

            // What the water will have come to, by the mark that brings it.
            readonly Dictionary<int, (Vec2 Way, float[] Levels)> _moves = new Dictionary<int, (Vec2, float[])>();
            // How many marks of the beat that is being laid there have been.
            (BossBeat Beat, int Run, int Marks) _laying;

            public override void Laid(Hazard hazard, BossBeat beat, int run)
            {
                if (beat.From != BeatFrom.Device) return;
                _laying = _laying.Beat == beat && _laying.Run == run ? (beat, run, _laying.Marks + 1) : (beat, run, 1);
                if (LaidUltimate(hazard, beat, run)) return;
                switch (NameOf(beat))
                {
                    case "turn":
                    case "push":
                    case "flow":
                    case "sea":
                        _moves[hazard.Id] = (_way, (float[])_coming.Clone());
                        // Its coils drawn shut, it comes back from the wall to what it meant to hold in them.
                        if (Boss.Attack?.Id == "squeeze" && _laying.Marks == 1) Swim(hazard.ResolveTick, _bends.At);
                        break;
                    case "swim":
                    case "wind":
                    case "loop":
                    {
                        // Its head goes over each length as that breaks the water.
                        int parts = NameOf(beat) == "loop" ? Arcs : Lengths;
                        float each = beat.Every / parts;
                        long there = hazard.ResolveTick - Ticks(each * (parts - _laying.Marks));
                        if (run == 0 && _laying.Marks == 1) Swim(there - Ticks(each), hazard.Position);
                        Swim(there, hazard.Position + hazard.Direction * hazard.Size);
                        break;
                    }
                    case "hose":
                    case "spill":
                    case "coil":
                        if (run == 0 && _laying.Marks == 1) Swim(hazard.ResolveTick - Ticks(0.15f), NameOf(beat) == "hose" ? _hose.At - _hose.Way : hazard.Position);
                        break;
                }
            }

            // To be there by then, setting out no sooner than it must.
            void Swim(long tick, Vec2 at)
            {
                var last = _track.Count == 0 ? (Tick: World.Tick, At: Boss.Position) : _track[_track.Count - 1];
                long sets = tick - Ticks(Wet(last.At) ? Swift : Slow);
                if (sets > last.Tick) _track.Add((sets, last.At));
                _track.Add((Math.Max(tick, last.Tick + 1), Boss.Arena.Keep(at, Boss.Definition.Radius)));
            }

            public override void Landed(Hazard hazard, BossBeat beat, int run)
            {
                if (LandedUltimate(hazard)) return;
                if (!_moves.TryGetValue(hazard.Id, out var to)) return;
                _moves.Remove(hazard.Id);
                _shownWay = to.Way;
                Array.Copy(to.Levels, _levels, Parts);
                Show();
            }

            public override void Work(List<Player> fighters)
            {
                if (_stale) Show();
                if (Boss.State == BossState.Dormant) return;
                FollowTrack();
                // Between waves from every side there is no edge to walk along.
                if (_piled.Count == 0) WalkCrabs();
                HoldCrabs();
            }

            void FollowTrack()
            {
                if (_track.Count == 0) return;
                if (Boss.State != BossState.Telegraph && Boss.State != BossState.Recover)
                {
                    _track.Clear();
                    return;
                }
                // Under the floor until it bursts up.
                bool under = Boss.State == BossState.Telegraph && Boss.Attack.Shape == AttackShape.Burrow;
                while (_track.Count > 1 && _track[0].Tick < World.Tick) _track.RemoveAt(0);
                if (under) return;
                var (tick, to) = _track[0];
                long left = tick - World.Tick;
                var step = left <= 0 ? to - Boss.Position : (to - Boss.Position) * (1f / (left + 1));
                if (left <= 0) _track.RemoveAt(0);
                if (step.LengthSquared < 1e-5f) return;
                Boss.Position += step;
                if (step.Length > 0.05f) Boss.Facing = step.Normalized;
            }

            const float CrabDrift = 3;

            // Its crabs walk sideways and no other way, along the brim: where they stand between sea and land only the water
            // changes, which carries those it covers to its edge and leaves them there when it goes.
            void WalkCrabs()
            {
                foreach (var one in World._enemies)
                {
                    if (!one.FromBoss || one.Definition.Id != "lake_crab" || one.Health <= 0) continue;
                    var off = one.Position - Boss.Home;
                    if (off.Length > Boss.ArenaRadius + 1) continue;
                    float depth = Vec2.Dot(off, _shownWay), brim = LevelAt(one.Position) - 0.5f;
                    if (!_crabs.TryGetValue(one.Id, out float stands)) stands = depth;
                    // Thrown out of the ground somewhere else, or put there: that is where it is now.
                    if (MathF.Abs(stands - depth) > 1) stands = depth;
                    if (stands < brim) stands = Math.Min(brim, stands + CrabDrift * TickSeconds);
                    _crabs[one.Id] = stands;
                    one.Position = Collision.Resolve(World.Map, one.Position + _shownWay * (stands - depth), one.Definition.Radius, monster: true);
                }
            }

            void Show()
            {
                _stale = false;
                var floor = World.FloorOf(Boss);
                foreach (var (x, y) in floor.Within(_ => true))
                    floor.Set(x, y, Wet(TileMap.Center(x, y)) ? BossFloor.Tide : BossFloor.Clean);
            }

            public override void Forget()
            {
                _phase = 0;
                _piled.Clear();
                _piling.Clear();
                _piles.Clear();
                _moves.Clear();
                _track.Clear();
                _crabs.Clear();
            }
        }
    }
}
