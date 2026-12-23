using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The crown wraith's wandering crown (Docs/BossRemake.md 4). At his first blow it leaves his head for good, and his
    // blows come from it, not from him: whoever watches only the body looks the wrong way. Each attack has the crown do
    // another thing: stand across its prey from him, take a lightning stroke and fork it on, throw his lance back, run
    // ahead for him to follow, waltz over the floor as the one safe place, sink and hunt under it, ride on heads, or go
    // from herald to herald. A figure at the end of a beat's name (claw2) is that many runs further on.
    public sealed partial class World
    {
        public const float CrownRadius = 0.8f;

        internal sealed class WanderingCrown : BossDevice
        {
            // How fast it goes where it is sent (a share of the way left each tick, and the least in tiles), and how it
            // drifts round him between attacks.
            const float Glide = 0.22f, LeastStep = 0.12f, DriftReach = 2.4f, DriftTurn = 0.03f;
            // Across its prey, how far the claws' crown stands; the fork's from its prey; the lance's crown round its
            // prey and past it; the corners of the rush; how far the seat is from its prey.
            const float ClawReach = 4.6f, RodReach = 1.4f, CatchReach = 7f, CornerReach = 8.5f, SeatReach = 4.5f;
            // How far each step of its waltz is, and how far it turns at one.
            const float Stride = 3.8f, StrideTurn = 50;
            // How far under the floor it follows for each hand, and the most it turns for one.
            const float HuntStep = 2.2f, HuntTurn = 50;

            readonly List<Vec2> _marks = new List<Vec2>();
            Vec2? _goal;
            Vec2 _center, _way;
            float _base, _drift;
            int _side = 1;
            bool _loose;
            GameRandom _roll;
            List<Player> _fighters = new List<Player>();

            BossProp Crown => World.PropsOf(Boss, PropKind.Crown).FirstOrDefault();
            Vec2 At => _goal ?? Crown?.Position ?? Boss.Position;

            public override void Begins(BossAttack attack)
            {
                _loose = true;
                if (Crown == null) Raise(Boss.Position);
                _roll = new GameRandom(World._forageSeed + (ulong)World.Tick, stream: 9900 + (ulong)Boss.Id);
                _side = _roll.NextFloat() < 0.5f ? -1 : 1;
                _marks.Clear();
                _goal = null;
            }

            void Raise(Vec2 at) => World._props.Add(new BossProp(World._nextId++, Boss.Id, PropKind.Crown, at, CrownRadius, 0));

            public override void Work(List<Player> fighters)
            {
                _fighters = fighters;
                if (!_loose) return;
                // A phase of the sheet's clears what stood before; the crown comes back to him.
                if (Crown == null) Raise(Boss.Position);
                if (Boss.Score == null || World.Tick > Boss.Score.Ends) _goal = null;
                _drift += DriftTurn;
                var to = _goal ?? Keep(Boss.Position + Vec2.FromAngle(_drift) * DriftReach);
                var left = to - Crown.Position;
                float step = Math.Max(LeastStep, left.Length * Glide);
                Crown.Position = left.Length <= step ? to : Crown.Position + left.Normalized * step;
                // Lit while it is about something: the screen has it burn.
                Crown.Lit = _goal != null;
            }

            public override void Forget()
            {
                _loose = false;
                _goal = null;
                _marks.Clear();
            }

            Vec2 Keep(Vec2 at) => Collision.Resolve(World.Map, KeepOnFloor(Boss, at, CrownRadius), CrownRadius);

            static Vec2 Way(Vec2 from, Vec2 to, Vec2 or) => (to - from).LengthSquared > 0.09f ? (to - from).Normalized : or;

            static Vec2 Turned(Vec2 way, float degrees) => Vec2.FromAngle(way.Angle + degrees * MathF.PI / 180);

            // Those struck in turn, whoever he is after first: with more than one the crown goes from head to head.
            Player Next(Player target, int run)
            {
                var all = _fighters.OrderBy(p => p.Id == target.Id ? 0 : 1).ThenBy(p => p.Id).ToList();
                return all.Count == 0 ? target : all[run % all.Count];
            }

            public override IReadOnlyList<DeviceSpot> Spots(BossBeat beat, int run, Player target)
            {
                string name = beat.Id;
                int step = run;
                if (char.IsDigit(name[name.Length - 1]))
                {
                    step += name[name.Length - 1] - '1';
                    name = name.Substring(0, name.Length - 1);
                }
                var prey = target.Position;
                var facing = Way(Boss.Position, prey, Boss.Facing);
                switch (name)
                {
                    // The claws' two hands: his own, and the crown's from the far side of its prey, then from beside it.
                    case "claw":
                        _goal = Keep(prey + Turned(facing, step % 3 == 0 ? 0 : step % 3 == 1 ? 90 * _side : -90 * _side) * ClawReach);
                        return new[] { new DeviceSpot(Boss.Position, facing), new DeviceSpot(At, Way(At, prey, facing * -1)) };

                    // His images, while any stands, lend a hand or a lance of their own.
                    case "image":
                        return World.PropsOf(Boss, PropKind.Clone).OrderBy(p => p.Id).Select(p => new DeviceSpot(p.Position, Way(p.Position, prey, facing))).ToList();

                    // The rod: the crown comes down close by its prey and calls the stroke on itself; what forks from it
                    // runs on toward them.
                    case "rod":
                        _goal = Keep(prey + Turned(facing, 180 + _side * (step % 2 == 0 ? 50 : -70)) * RodReach);
                        _way = Way(At, prey, facing);
                        return new[] { new DeviceSpot(At, _way) };
                    case "fork":
                    case "twig":
                        return new[] { new DeviceSpot(At, _way) };

                    // The lance never flies straight at them: it is thrown at the crown, which turns it aside through
                    // them. Where that ends the crown is no longer, and the next bends about where it has gone.
                    case "bend":
                    {
                        var from = step == 0 ? Boss.Position : _center;
                        var back = Way(prey, from, facing * -1);
                        var at = Keep(prey + Turned(back, BendTurn * _side) * CatchReach);
                        var way = Way(at, prey, facing);
                        var end = Keep(prey + way * CatchReach);
                        _goal = at;
                        _center = end;
                        return new[] { new DeviceSpot(from, Way(from, at, facing), Math.Max(2, Vec2.Distance(from, at))), new DeviceSpot(at, way, Vec2.Distance(at, end) + LancePast) };
                    }

                    // The rush: the crown marks the corners round its prey, and he runs from one to the next.
                    case "edge":
                    {
                        if (step == 0)
                        {
                            _center = prey;
                            _base = (facing * -1).Angle * 180 / MathF.PI;
                            _marks.Clear();
                            _marks.Add(Boss.Position);
                        }
                        var from = _marks[_marks.Count - 1];
                        var to = World.LandingFor(Boss, _center + Vec2.FromAngle((_base + _side * 120 * (step + 1)) * MathF.PI / 180) * CornerReach);
                        _marks.Add(to);
                        _goal = to;
                        return new[] { new DeviceSpot(from, Way(from, to, facing), Math.Max(2, Vec2.Distance(from, to))) };
                    }
                    // The last corner he leaves by running straight through them.
                    case "pierce":
                    {
                        var from = _marks.Count > 0 ? _marks[_marks.Count - 1] : Boss.Position;
                        var to = World.LandingFor(Boss, prey + Way(from, prey, facing) * CornerReach);
                        _goal = to;
                        return new[] { new DeviceSpot(from, Way(from, to, facing), Math.Max(4, Vec2.Distance(from, to))) };
                    }
                    // Run round, what lies between the corners goes up, and the corners with it.
                    case "heart":
                        return new[] { new DeviceSpot(_center, facing) };
                    case "tip":
                        return _marks.Skip(1).Select(m => new DeviceSpot(m, facing)).ToList();

                    // The seat: grown wide, it comes down on the floor, and only inside it is safe. It does not stay: it
                    // waltzes round the hall, three steps one way and three the other, and they keep step inside it.
                    case "seat":
                    {
                        if (step == 0)
                        {
                            // Toward the open middle side of them.
                            _way = Turned(Way(prey, Boss.Home, facing), 60 * _side);
                            _goal = Keep(prey + _way * SeatReach);
                        }
                        else
                        {
                            var was = At;
                            _way = Turned(_way, step / 3 % 2 == 0 ? StrideTurn * _side : -StrideTurn * _side);
                            var at = Keep(was + _way * Stride);
                            // Against the wall it turns in rather than mark time.
                            if (Vec2.Distance(at, was) < Stride * 0.8f)
                            {
                                _way = Turned(Way(was, Boss.Home, _way), StrideTurn * 0.5f * _side);
                                at = Keep(was + _way * Stride);
                            }
                            _goal = at;
                        }
                        return new[] { new DeviceSpot(At, _way) };
                    }
                    case "close":
                        return new[] { new DeviceSpot(At, facing) };

                    // The hunt: sunk under the floor, it follows them and a hand comes up wherever it has got to.
                    case "hunt":
                    {
                        if (step == 0)
                        {
                            _goal = At;
                            _way = Way(At, prey, facing);
                        }
                        else
                        {
                            var want = Way(At, prey, _way);
                            float off = MathF.IEEERemainder((want.Angle - _way.Angle) * 180 / MathF.PI, 360);
                            _way = Turned(_way, Math.Clamp(off, -HuntTurn, HuntTurn));
                            _goal = Keep(At + _way * HuntStep);
                        }
                        return new[] { new DeviceSpot(At, _way) };
                    }
                    case "grab":
                        return new[] { new DeviceSpot(At, _way) };

                    // The brand: on a head, then the next; after the last the storm runs back along them in the order they fell.
                    case "brand":
                    {
                        _goal = Next(target, step).Position;
                        _marks.Add(At);
                        return new[] { new DeviceSpot(At, facing) };
                    }
                    case "link":
                    {
                        if (_marks.Count < 2) return Array.Empty<DeviceSpot>();
                        int k = _marks.Count - 1 - step % (_marks.Count - 1);
                        var (from, to) = (_marks[k], _marks[k - 1]);
                        var way = Way(from, to, Turned(facing, 90));
                        _goal = to;
                        return new[] { new DeviceSpot(from - way * LinkPast, way, Vec2.Distance(from, to) + LinkPast * 2) };
                    }
                    case "all":
                        return _marks.Select(m => new DeviceSpot(m, facing)).ToList();

                    // The procession: whoever wears it strikes; it goes from herald to herald and back to him.
                    case "bow":
                    {
                        var by = Wearer(step);
                        _goal = by;
                        return new[] { new DeviceSpot(by, Way(by, prey, facing)) };
                    }
                    case "court":
                        _goal = Boss.Position;
                        return new[] { Boss.Position }.Concat(World.HeraldsOf(Boss).OrderBy(p => p.Id).Select(p => p.Position)).Select(at => new DeviceSpot(at, Way(at, prey, facing))).ToList();

                    default:
                        throw new InvalidOperationException($"왕관의 망령의 왕관은 '{beat.Id}'를 모릅니다.");
                }
            }

            // How far past where it comes down a lance turned aside runs, and how far round its prey the crown stands
            // from where it is thrown.
            const float LancePast = 10, BendTurn = 100;

            // How far past two brands the storm between them runs.
            const float LinkPast = 12;

            // The boss himself first, then his heralds that still stand, by id, and round again.
            Vec2 Wearer(int step)
            {
                var stands = World.HeraldsOf(Boss).OrderBy(p => p.Id).Select(p => p.Position).ToList();
                stands.Insert(0, Boss.Position);
                return stands[step % stands.Count];
            }

            public override void Landed(Hazard hazard, BossBeat beat, int run)
            {
                switch (beat.Id.TrimEnd('1', '2', '3', '4', '5', '6', '7', '8', '9'))
                {
                    // He has run to it.
                    case "edge":
                    case "pierce":
                        Boss.Position = World.LandingFor(Boss, hazard.Position + hazard.Direction * hazard.Size);
                        Boss.Facing = hazard.Direction;
                        break;
                }
            }
        }
    }
}
