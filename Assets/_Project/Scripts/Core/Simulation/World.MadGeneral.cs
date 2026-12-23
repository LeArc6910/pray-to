using System;
using System.Collections.Generic;

namespace Game.Core
{
    // The mad general's company of ghosts (Docs/BossRemake.md 4). He still gives orders to an army that is not there, and
    // it still obeys: at each beat of the drum its squads take one step together, each squad a block of floor, and an
    // order in the middle of it turns the whole company about, wheels it, closes it in or sends it apart. What is read is
    // the drum, which is not even, and the way the company faces, which holds until the next order. Each attack is another
    // drill of the same company, never the same figure twice. A figure at the end of a beat's name (march2) is that many
    // steps further on.
    public sealed partial class World
    {
        internal sealed class GhostCompany : BossDevice
        {
            // A step of the march and as deep a squad; how wide a squad's front is and from one squad to the next.
            const float Stride = 4.8f, Front = 6.6f, File = 9f;
            // Shooters stand this far apart along their row, and one row from the next.
            const float Shooter = 5.9f, Row = 6.2f;
            // The wedge at his sides: from one squad out to the next, how far each hangs back, and how deep it is.
            const float WedgeOut = 4.6f, WedgeBack = 3.6f, WedgeDeep = 5.4f;
            // The squares of the field when it marks time.
            const float Square = 7f;

            Vec2 _way = new Vec2(1, 0), _pivot;
            float _shift;
            int _side = 1;
            GameRandom _roll;

            // Where the company faces, for the tests: held from one attack to the next.
            internal Vec2 Way => _way;

            public override void Begins(BossAttack attack)
            {
                _roll = new GameRandom(World._forageSeed + (ulong)World.Tick, stream: 9950 + (ulong)Boss.Id);
                _side = _roll.NextFloat() < 0.5f ? -1 : 1;
                _pivot = Boss.Home;
                _shift = 0;
            }

            static Vec2 Turned(Vec2 way, float degrees) => Vec2.FromAngle(way.Angle + degrees * MathF.PI / 180);
            static Vec2 Across(Vec2 way) => new Vec2(-way.Y, way.X);

            Vec2 Toward(Player target) => (target.Position - Boss.Position).LengthSquared > 0.09f ? (target.Position - Boss.Position).Normalized : Boss.Facing;

            // One squad: a block of floor about its middle, as deep as it steps.
            static DeviceSpot Squad(Vec2 middle, Vec2 way, float deep, float front) => new DeviceSpot(middle - way * (deep / 2), way, deep, front);

            // A squad that would stand wholly in the rock is not called up.
            void Add(List<DeviceSpot> squads, Vec2 middle, Vec2 way, float deep, float front)
            {
                if (Boss.Arena.Holds(middle, 1.2f)) squads.Add(Squad(middle, way, deep, front));
            }

            // Two ranks a rank's room apart, each step one squad's depth on and half a file over: where a gap was a squad
            // comes, and where a squad was it is open.
            List<DeviceSpot> Marching(int step)
            {
                var squads = new List<DeviceSpot>();
                for (int rank = -2; rank <= 2; rank++)
                {
                    float ahead = (step % 2 + rank * 2) * Stride;
                    // The rank standing here now, by how many steps it has taken.
                    float over = (rank - step / 2) % 2 == 0 ? 0 : File / 2;
                    for (int file = -2; file <= 2; file++)
                        Add(squads, _pivot + _way * ahead + Across(_way) * (_shift + over + file * File), _way, Stride, Front);
                }
                return squads;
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
                var squads = new List<DeviceSpot>();
                var prey = target.Position;
                switch (name)
                {
                    // Forward, the way his blade went, over whoever it was swung at.
                    case "march":
                        if (step == 0)
                        {
                            _way = Toward(target);
                            _pivot = prey;
                            _shift = 0;
                        }
                        return Marching(step);

                    // About face: the same company back the other way, from where its prey has got to.
                    case "about":
                        if (step == 0)
                        {
                            _way *= -1;
                            _pivot = prey;
                            _shift = 0;
                        }
                        return Marching(step);

                    // The shooters' rows across the way it faces: the called row looses, and no row's turn follows from
                    // where it stands. Front, rear, middle; then the company turned a quarter, and the other way round.
                    case "volley":
                    {
                        if (step % 3 == 0)
                        {
                            _way = step == 0 ? Toward(target) : Turned(_way, 90 * _side);
                            _pivot = prey;
                        }
                        int row = step % 3 == 0 ? 0 : (step % 3 == 1 ? 1 : -1) * (step < 3 ? 1 : -1);
                        for (int i = -3; i <= 3; i++)
                        {
                            var at = _pivot + _way * (row * Row) + Across(_way) * ((i + (row == 0 ? 0 : 0.5f)) * Shooter);
                            if (Boss.Arena.Holds(at, 1.2f)) squads.Add(new DeviceSpot(at, _way));
                        }
                        return squads;
                    }

                    // The wedge he is the point of: squads hung back at both his sides, a step on at each beat.
                    case "wedge":
                        if (step == 0)
                        {
                            _way = Toward(target);
                            _pivot = prey;
                        }
                        for (int out_ = 1; out_ <= 3; out_++)
                            foreach (int side in new[] { -1, 1 })
                                for (int file = 0; file < 2; file++)
                                    Add(squads, _pivot + _way * (WedgeDeep * (step % 2 - file * 2 + 1) - out_ * WedgeBack) + Across(_way) * (side * out_ * WedgeOut), _way, WedgeDeep, WedgeOut);
                        return squads;

                    // The wedge shuts on the lane he ran down.
                    case "shut":
                        Add(squads, _pivot - _way * 6, _way, 11, 5.6f);
                        Add(squads, _pivot + _way * 5, _way, 11, 5.6f);
                        return squads;

                    // To the standard: four squads close on it from four sides; then, wheeled an eighth, they go out again.
                    case "rally":
                    case "apart":
                    {
                        if (name == "rally" && step == 0)
                        {
                            _pivot = World.BannerSpot(Boss, prey) ?? prey;
                            _way = Toward(target);
                        }
                        float far = name == "rally" ? 10 - step * 4 : 2 + step * 4;
                        for (int i = 0; i < 4; i++)
                        {
                            var out_ = Turned(_way, i * 90 + (name == "apart" ? 45 : 0));
                            var squad = Squad(_pivot + out_ * far, name == "rally" ? out_ * -1 : out_, 4.4f, 7.4f);
                            if (Boss.Arena.Holds(_pivot + out_ * far, 1.2f)) squads.Add(squad);
                        }
                        return squads;
                    }

                    // A square about the one marked, open on one side; it closes in, and the order moves the open side.
                    case "square":
                    {
                        if (step == 0)
                        {
                            _pivot = prey;
                            _way = Toward(target);
                        }
                        float half = step % 2 == 0 ? 8.8f : 4.6f;
                        int open = step / 2 * _side;
                        for (int i = 1; i <= 3; i++)
                        {
                            var out_ = Turned(_way, (i + open) * 90);
                            squads.Add(Squad(_pivot + out_ * half, out_ * -1, 4.4f, half * 2 + 4.4f));
                        }
                        return squads;
                    }

                    // And on the order all of them loose into the middle of it.
                    case "core":
                        return new[] { new DeviceSpot(_pivot, _way) };

                    // Two files wheeling about him, the outer men behind the inner; at the order the other way.
                    case "wheel":
                    case "counter":
                    {
                        if (step == 0)
                        {
                            _side = name == "wheel" ? _side : -_side;
                            _pivot = Boss.Position;
                            // The front man comes round onto whoever it is called on.
                            _way = Turned(Toward(target), -40 * _side);
                        }
                        _way = Turned(_way, 40 * _side);
                        for (int arm = 0; arm < 2; arm++)
                            for (int man = 0; man < 3; man++)
                            {
                                var out_ = Turned(_way, arm * 180 - man * 12 * _side);
                                Add(squads, _pivot + out_ * (4.4f + man * 4.6f), Across(out_) * _side, 5.6f, 4.6f);
                            }
                        return squads;
                    }

                    // Marking time: the field in squares, one colour stamping and then the other, as the drum calls them.
                    case "odd":
                    case "even":
                        if (name == "odd" && step == 0)
                        {
                            _pivot = prey;
                            _way = Toward(target);
                        }
                        for (int x = -3; x <= 3; x++)
                            for (int y = -3; y <= 3; y++)
                                if (((x + y) % 2 == 0) == (name == "odd"))
                                    Add(squads, _pivot + _way * (x * Square) + Across(_way) * (y * Square), _way, Square, Square);
                        return squads;

                    default:
                        throw new InvalidOperationException($"장군의 대열이 모르는 박자입니다: {beat.Id}");
                }
            }
        }
    }
}
