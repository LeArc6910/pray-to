using System;
using System.Collections.Generic;

namespace Game.Core
{
    // The tide serpent's water (Docs/BossRemake.md 4). It stands in from one side of the room up to a line, the brim, and
    // stays there when an attack is over: the next begins from it. Every step of it strikes the ground it takes or gives
    // back. Beats are named by what the water does:
    //   turn    the whole way from ebb to flood, or back
    //   flow    a step of it; from flood it starts again at the ebb
    //   sea     it leaves, and comes in from another wall
    //   wet dry all that is under water, all that is not
    //   under   whichever of the two the player stands on
    //   brim    along the water's edge, wall to wall
    //   spill   from the edge nearest the player, at them; hose keeps to where the first of it stood
    //   rows    bubbles over the bed from the sea to the land, every other row between those before
    //   eddy    the middle of what is under water
    //   coil    where the serpent's back breaks the water: by the player, and to both sides
    //   front   a wave whose left and right half do not keep step
    //   banks   along both side walls, further in each time; channel is what lies between
    public sealed partial class World
    {
        internal sealed class SerpentTide : BossDevice
        {
            // How far the brim stands past the middle, away from the sea.
            public const float Ebb = -4.5f, Flood = 4.5f;
            const float Step = 3;
            // Past every wall of the room.
            const float Reach = 15;
            // The sea is this far round from the player it first comes for, in degrees, and goes this far round when it
            // comes in from another wall.
            const float Beside = 40, Round = 100;

            // How the water lies and where its brim stands, and how it will once what is marked has landed.
            Vec2 _shownWay = new Vec2(0, 1), _way = new Vec2(0, 1);
            float _level = Ebb, _coming = Ebb;
            int _phase, _side = 1;
            bool _stale;
            (Vec2 At, Vec2 Way) _hose;

            // From the sea to the land, and how far the water has come.
            public Vec2 Way => _shownWay;
            public float Level => _level;
            Vec2 Along => new Vec2(-_way.Y, _way.X);

            public bool Wet(Vec2 at) => Vec2.Dot(at - Boss.Home, _shownWay) < _level;

            public override void Begins(BossAttack attack)
            {
                // What an attack cut short had marked never came.
                (_way, _coming) = (_shownWay, _level);
                var roll = new GameRandom(World._forageSeed + (ulong)World.Tick, stream: 10100 + (ulong)Boss.Id);
                _side = roll.NextFloat() < 0.5f ? -1 : 1;
                if (_phase == Boss.Phase) return;
                // A phase of its own, a sea of its own.
                _phase = Boss.Phase;
                var target = World._players.Find(p => p.Id == Boss.TargetId);
                var to = target == null ? Boss.Facing : target.Position - Boss.Home;
                if (to.LengthSquared < 0.25f) to = Boss.Facing;
                _way = _shownWay = Vec2.FromAngle(to.Angle + MathF.PI + _side * Beside * MathF.PI / 180);
                _level = _coming = Ebb;
                _stale = true;
            }

            // The water put where a test would have it.
            internal void Stand(float level)
            {
                _level = _coming = level;
                Show();
            }

            Vec2 At(float depth, float aside = 0) => Boss.Home + _way * depth + Along * aside;

            // From wall to wall along the water's edge, between two depths.
            DeviceSpot Strip(float from, float to) => new DeviceSpot(At((from + to) / 2, -Reach), Along, Reach * 2, MathF.Abs(to - from));

            DeviceSpot[] Move(float to)
            {
                var strip = Strip(_coming, to);
                _coming = to;
                return new[] { strip };
            }

            public override IReadOnlyList<DeviceSpot> Spots(BossBeat beat, int run, Player target)
            {
                string name = beat.Id.TrimEnd('1', '2', '3', '4', '5', '6', '7', '8', '9');
                var from = target.Position - Boss.Home;
                float aside = Math.Clamp(Vec2.Dot(from, Along), -9, 9);
                switch (name)
                {
                    case "turn":
                        return Move(_coming < 0 ? Flood : Ebb);
                    case "flow":
                        if (_coming >= Flood - 0.1f) _coming = Ebb;
                        return Move(Math.Min(Flood, _coming + Step));
                    case "sea":
                        _way = Vec2.FromAngle(_way.Angle + _side * Round * MathF.PI / 180);
                        _coming = beat.Width - Reach;
                        return new[] { Strip(-Reach, _coming) };
                    case "wet":
                        return new[] { Strip(-Reach, _coming) };
                    case "dry":
                        return new[] { Strip(_coming, Reach) };
                    case "under":
                        return new[] { Vec2.Dot(from, _way) < _coming ? Strip(-Reach, _coming) : Strip(_coming, Reach) };
                    case "brim":
                        return new[] { new DeviceSpot(At(_coming, -Reach), Along, Reach * 2) };
                    case "spill":
                    case "hose":
                    {
                        if (name == "hose" && run > 0) return new[] { new DeviceSpot(_hose.At, _hose.Way) };
                        var at = At(_coming, aside);
                        var to = target.Position - at;
                        var way = to.Length > 1.5f ? to.Normalized : _way;
                        _hose = (at, way);
                        return new[] { new DeviceSpot(at, way) };
                    }
                    case "rows":
                        return new[] { new DeviceSpot(At(0, run % 2 == 0 ? 0 : beat.Gap / 2), _way) };
                    case "eddy":
                        return new[] { new DeviceSpot(At((_coming - 12) / 2), _way) };
                    case "coil":
                    {
                        float depth = Math.Min(Vec2.Dot(from, _way), _coming - 1);
                        return new[] { new DeviceSpot(At(depth, aside), _way), new DeviceSpot(At(depth - 1.5f, aside - 8), _way), new DeviceSpot(At(depth - 1.5f, aside + 8), _way) };
                    }
                    case "front":
                        return new[]
                        {
                            new DeviceSpot(At(-9 + beat.Width * run), Along * _side, Reach),
                            new DeviceSpot(At(-9 + beat.Width * (run + 2)), Along * -_side, Reach),
                        };
                    case "banks":
                    {
                        float off = 12 - beat.Width * (run + 0.5f);
                        return new[] { new DeviceSpot(At(-Reach, -off), _way, Reach * 2), new DeviceSpot(At(-Reach, off), _way, Reach * 2) };
                    }
                    case "channel":
                        return new[] { new DeviceSpot(At(-Reach), _way, Reach * 2) };
                    default:
                        throw new InvalidOperationException($"해류 뱀의 물때는 '{beat.Id}'를 모릅니다.");
                }
            }

            public override void Laid(Hazard hazard, BossBeat beat, int run)
            {
                if (beat.From == BeatFrom.Device && (beat.Id.StartsWith("turn") || beat.Id.StartsWith("flow") || beat.Id.StartsWith("sea"))) _moves[hazard.Id] = (_way, _coming);
            }

            // What the water will have come to, by the mark that brings it.
            readonly Dictionary<int, (Vec2 Way, float Level)> _moves = new Dictionary<int, (Vec2, float)>();

            public override void Landed(Hazard hazard, BossBeat beat, int run)
            {
                if (!_moves.TryGetValue(hazard.Id, out var to)) return;
                _moves.Remove(hazard.Id);
                (_shownWay, _level) = to;
                Show();
            }

            public override void Work(List<Player> fighters)
            {
                if (_stale) Show();
            }

            void Show()
            {
                _stale = false;
                var floor = World.FloorOf(Boss);
                foreach (var (x, y) in floor.Within(_ => true))
                    floor.Set(x, y, Vec2.Dot(TileMap.Center(x, y) - Boss.Home, _shownWay) < _level ? BossFloor.Tide : BossFloor.Clean);
            }

            public override void Forget()
            {
                _phase = 0;
                _moves.Clear();
            }
        }
    }
}
