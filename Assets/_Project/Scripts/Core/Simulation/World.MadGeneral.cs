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
    // He himself never strikes: he falls back behind his men, raises a hand, points and shouts, and every blow is theirs
    // (Docs/BossPersonality.md). The drill over, he walks up again.
    // Where his standard is planted is their camp: they set out from there, not from him. A drummer beats their steps;
    // struck down, whatever of the drill is not yet called comes a beat late, and another takes up the drum by and by.
    public sealed partial class World
    {
        // What share of his health the drummer takes to fell, how long until another takes up the drum, and how much later
        // the next step comes without him.
        public const float DrummerShare = 0.012f / HealthGrown;
        public const float DrummerBack = 18, DrumLate = 0.7f;

        // How long he is down when nobody more than half the party fell to it (Docs/BossUltimate.md 3).
        public const float CavalryBrokenSeconds = 3, VolleyBrokenSeconds = 5;

        static partial void MadGeneralUltimates(UltimateBook book)
        {
            book.Add("mad_general", "ghost_cavalry", new UltimateRule { Last = "rank4", Anew = new[] { "rank", "rank3", "wheel" }, DownSeconds = CavalryBrokenSeconds });
            book.Add("mad_general", "meteors", new UltimateRule { Last = "aimc", Anew = new[] { "aim", "aimb", "aimc" }, DownSeconds = VolleyBrokenSeconds });
        }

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
            // The crossing files: how wide each is, a beat's way, how long a body of men in it (two steps: as much again is
            // open behind it), how many files to a side, and the steps to an order.
            const float CrossFile = 5.6f, CrossStep = 4.8f, CrossBody = 9.6f;
            const int CrossFiles = 2, CrossOrder = 4;
            // The lancers' lane over their prey.
            const float LanceLong = 22, LanceFront = 4.6f, LancePast = 3;
            // The drummer stands this far behind his general, or this far beside the standard.
            const float DrumBehind = 4.8f, DrumBeside = 1.7f;
            // The pikes: planted this far from their prey, reaching past it by so much short and long; two files of so wide
            // a front, up to this far past the prey; the ranks in the corner, how far out and how wide.
            const float PikeBack = 5, PikeShort = 1.2f, PikeLong = 7, PikeFront = 4.6f, PikeEdge = 2.8f, TrapFar = 11, TrapFront = 8;
            // The horse: a beat's way down the field, how far it swings to a side, the beats from one bend to the next of the
            // same side, and how many beats before its prey it sets out.
            const float RideStride = 4.6f, RideSwing = 4.6f, RideBends = 6, RideHalf = 3, RideFront = 4.8f;

            // The finisher's ranks: a file's width, the files that ride side by side, and the one beside them whose horse has
            // lost its master and carries no lance.
            const float RankFile = 3.4f;
            const int RankFiles = 3;
            // The four squads of archers about their prey: how far off they stand, and how much ground at their feet their
            // arrows fly over.
            const float BowsOff = 6.4f, BowsNear = 4.6f;
            // From his place to past the last corner of the gorge, whichever way they face: it is longer than his reach.
            const float GorgeEnd = 19;

            // How far from whom he is fighting he gives his orders, and how quick he is back there.
            const float PostOff = 8, PostPace = 7;

            Vec2 _way = new Vec2(1, 0), _pivot;
            Vec2? _post;
            float _shift;
            int _side = 1;
            GameRandom _roll;
            // When another takes up the drum, and what the next drill is owed for the one struck down.
            long _drumBack;
            bool _owed;

            // Where the company faces, for the tests: held from one attack to the next.
            internal Vec2 Way => _way;

            public override void Begins(BossAttack attack)
            {
                _roll = new GameRandom(World._forageSeed + (ulong)World.Tick, stream: 9950 + (ulong)Boss.Id);
                _side = _roll.NextFloat() < 0.5f ? -1 : 1;
                _pivot = Boss.Home;
                _shift = 0;
                if (_owed) Late();
                _owed = false;
                _post = Post();
            }

            // Behind his men he gives his orders: as each drill begins he falls back from whom it is called on, and walks up
            // to them again when it is over (the sheet's close). By his standard he stands his ground.
            Vec2? Post()
            {
                var target = World._players.Find(p => p.Id == Boss.TargetId);
                if (target == null || Boss.Attack?.Id is "meteors" or "ghost_cavalry" || World.BannerSpot(Boss, Boss.Position) != null) return null;
                return BackOff(Boss, target.Position, PostOff);
            }

            void FallBack()
            {
                if (Boss.State == BossState.Recover && World.BeatsLeft(Boss) == 0) _post = null;
                if (!(_post is Vec2 post)) return;
                var step = (post - Boss.Position).ClampLength(PostPace * TickSeconds);
                Boss.Position = Collision.Move(World.Map, Boss.Position, Boss.Definition.Radius, step, monster: true);
                if (Vec2.Distance(Boss.Position, post) < 0.05f) _post = null;
            }

            public override void Forget()
            {
                _post = null;
                _drumBack = 0;
                _owed = false;
            }

            // Every tick of the fight: where no drummer stands, the next takes up the drum when it is time.
            public override void Work(List<Player> fighters)
            {
                FallBack();
                if (World.Tick < _drumBack || fighters.Count == 0) return;
                foreach (var prop in World._props)
                    if (prop.Owner == Boss.Id && prop.Kind == PropKind.Drummer) return;
                // Not at once again, should there be no room for him now.
                _drumBack = World.Tick + TicksPerSecond;
                var away = (Boss.Position - fighters[0].Position).LengthSquared > 0.09f ? (Boss.Position - fighters[0].Position).Normalized : Boss.Facing * -1;
                var post = World.BannerSpot(Boss, Boss.Position) is Vec2 standard ? standard + Across(away) * DrumBeside : Boss.Position + away * DrumBehind;
                var drummer = World.RaiseProp(Boss, PropKind.Drummer, post, 1);
                // He stays until he is struck down.
                if (drummer != null) drummer.Until = -1;
            }

            // The drum falls silent: the drill under way misses its beat, or the next one does.
            internal void DrumBroken()
            {
                _drumBack = World.Tick + Ticks(DrummerBack);
                if (Boss.Score != null && Boss.Score.Due.Count > 0) Late();
                else _owed = true;
            }

            // What is on the ground lands when it was to; all that is not yet called comes a beat later.
            void Late()
            {
                var score = Boss.Score;
                if (score == null || score.Due.Count == 0) return;
                int late = Ticks(DrumLate);
                for (int i = 0; i < score.Due.Count; i++)
                {
                    var (tick, beat, run) = score.Due[i];
                    if (tick > World.Tick) score.Due[i] = (tick + late, beat, run);
                }
                score.Ends += late;
                if (Boss.State == BossState.Recover) Boss.StateTicks += late;
            }

            static Vec2 Turned(Vec2 way, float degrees) => Vec2.FromAngle(way.Angle + degrees * MathF.PI / 180);
            static Vec2 Across(Vec2 way) => new Vec2(-way.Y, way.X);

            // Where the company sets out from: the standard if one is planted, or its general.
            Vec2 Camp(Vec2 near) => World.BannerSpot(Boss, near) ?? Boss.Position;

            Vec2 Toward(Player target) => Toward(target, Camp(target.Position));

            Vec2 Toward(Player target, Vec2 from)
            {
                var way = target.Position - from;
                if (way.LengthSquared < 1) way = target.Position - Boss.Position;
                return way.LengthSquared > 0.09f ? way.Normalized : Boss.Facing;
            }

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

            // That way, or back if that is where the rock is nearer.
            Vec2 Inward(Vec2 from, Vec2 way) => Vec2.Dot(Boss.Home - from, way) < -2 ? way * -1 : way;

            // What a squad of archers standing off that way takes: all beyond the ground at its feet, and the camp behind it.
            void Loosed(List<DeviceSpot> squads, Vec2 off)
            {
                const float reach = GorgeEnd * 2;
                var over = Across(off);
                var middle = _pivot + over * Vec2.Dot(Boss.Home - _pivot, over);
                squads.Add(new DeviceSpot(middle + off * (BowsOff - BowsNear), off * -1, reach, reach));
                squads.Add(new DeviceSpot(middle + off * BowsOff, off, reach, reach));
            }

            // Where the horse's head is at a beat, counted from the one it goes over its prey.
            Vec2 Bend(float beat) => _pivot + _way * (beat * RideStride) + Across(_way) * (_side * RideSwing * MathF.Sin(beat / RideBends * 2 * MathF.PI));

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
                    // Forward, the way he points, over whoever he points at.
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

                    // The lancers ride down one long lane from the camp over their prey; called again they come across it.
                    case "lance":
                        _way = step == 0 ? Toward(target) : Turned(_way, 90 * _side);
                        _pivot = prey;
                        squads.Add(Squad(_pivot + _way * LancePast, _way, LanceLong, LanceFront));
                        return squads;

                    // The wedge that follows the lancers: squads hung back at both sides of their lane, a step on at each beat.
                    case "wedge":
                        if (step == 0) _pivot = prey;
                        for (int out_ = 1; out_ <= 3; out_++)
                            foreach (int side in new[] { -1, 1 })
                                for (int file = 0; file < 2; file++)
                                    Add(squads, _pivot + _way * (WedgeDeep * (step % 2 - file * 2 + 1) - out_ * WedgeBack) + Across(_way) * (side * out_ * WedgeOut), _way, WedgeDeep, WedgeOut);
                        return squads;

                    // The wedge shuts on the lane between.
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

                    // Files side by side that march against each other: a body of men two steps long and as much open floor
                    // behind it, the next file's the other way about. The file one stands in is run over for two beats, and
                    // then the one beside it: over to the next as its men have gone by, and back. After four steps the
                    // order turns them a quarter.
                    case "counter":
                    {
                        if (step % CrossOrder == 0)
                        {
                            _way = step == 0 ? Toward(target) : Turned(_way, 90 * _side);
                            _pivot = prey;
                        }
                        for (int file = -CrossFiles; file <= CrossFiles; file++)
                        {
                            bool other = file % 2 != 0;
                            var way = other ? _way * -1 : _way;
                            for (int body = -2; body <= 1; body++)
                                Add(squads, _pivot + Across(_way) * (file * CrossFile)
                                    + way * (-CrossStep / 2 + (other ? CrossBody : 0) + step % CrossOrder * CrossStep + body * CrossBody * 2), way, CrossBody, CrossFile);
                        }
                        return squads;
                    }

                    // Pikes that stay where they are planted and only reach further: a rank before the one it is called on
                    // and a rank at their side, short in turn and then long in turn, which leaves the corner between their
                    // points; and there two more ranks were waiting, so the way out is back over the ground just struck.
                    case "pike":
                    {
                        if (step == 0)
                        {
                            _way = Toward(target);
                            _pivot = prey;
                            // Toward the side with room to be driven to.
                            if (!Boss.Arena.Holds(prey + Across(_way) * (_side * 5), 0)) _side = -_side;
                        }
                        var aside = Across(_way) * _side;
                        float reach = PikeBack + (step < 2 ? PikeShort : PikeLong);
                        var (along, over) = step % 2 == 0 ? (_way, aside) : (aside, _way);
                        for (int i = 0; i < 2; i++)
                            squads.Add(new DeviceSpot(_pivot - along * PikeBack + over * (PikeEdge - (i + 0.5f) * PikeFront), along, reach, PikeFront));
                        return squads;
                    }
                    case "trap":
                    {
                        var aside = Across(_way) * _side;
                        foreach (var (along, over) in new[] { (_way, aside), (aside, _way) })
                            squads.Add(new DeviceSpot(_pivot + along * TrapFar + over * (PikeEdge - 1 + TrapFront / 2), along * -1, TrapFar - PikeShort, TrapFront));
                        return squads;
                    }

                    // The horse: one column that never halts, its head bending from wall to wall down the field over whoever it
                    // is called on, and at the far end about and back the way it came.
                    case "ride":
                    case "back":
                    {
                        if (step == 0)
                        {
                            _way = name == "ride" ? Toward(target, Boss.Position) : _way * -1;
                            _pivot = prey;
                        }
                        var from = Bend(step - RideHalf);
                        var to = Bend(step + 1 - RideHalf);
                        var along = to - from;
                        if (Boss.Arena.Holds((from + to) * 0.5f, 1.2f)) squads.Add(new DeviceSpot(from - along.Normalized * 0.5f, along.Normalized, along.Length + 1, RideFront));
                        return squads;
                    }

                    // The whole field ridden down, rank after rank, there and back: three files of lances and a horse without a
                    // rider, over and over from rock to rock. Where that horse runs nobody is struck, and with each rank it
                    // is one file further over, and the other way about once the rock is near.
                    case "rank":
                    case "wheel":
                    {
                        if (step == 0)
                        {
                            _way = name == "rank" ? Toward(target, Boss.Position) : Turned(_way, 90 * _side);
                            _pivot = prey;
                            float room = Vec2.Dot(Boss.Home - prey, Across(_way));
                            if (MathF.Abs(room) > RankFile) _side = room < 0 ? -1 : 1;
                        }
                        const float squad = RankFile * RankFiles, period = squad + RankFile;
                        const float reach = GorgeEnd;
                        var over = Across(_way);
                        var way = step % 2 == 0 ? _way : _way * -1;
                        // Where the riderless file is, from the middle of the field.
                        float free = Vec2.Dot(_pivot - Boss.Home, over);
                        for (int i = 0, side = _side; i <= step; i++)
                        {
                            if (MathF.Abs(free + side * RankFile) > Boss.ArenaRadius - RankFile) side = -side;
                            free += side * RankFile;
                        }
                        free -= MathF.Floor((free + reach) / period) * period;
                        for (float middle = free - period / 2; middle - squad / 2 < reach; middle += period)
                            squads.Add(new DeviceSpot(Boss.Home + over * middle - way * reach, way, reach * 2, squad));
                        return squads;
                    }

                    // One of them cuts across the ranks, over whoever was hiding by that horse.
                    case "flank":
                    {
                        var way = Across(_way) * (step % 2 == 0 ? _side : -_side);
                        squads.Add(new DeviceSpot(prey - way * (LanceLong / 2), way));
                        return squads;
                    }

                    // The squads he points at loose, and theirs is the whole field but the ground at their own feet: the camp
                    // is on fire behind them, and what they shoot comes down far off. One; two at once, and only the corner
                    // between them is left; then two again, and at once the third with one of those, the next corner over.
                    case "aim":
                    case "aimb":
                    case "aimc":
                    {
                        _pivot = prey;
                        if (name == "aimc")
                        {
                            // The far side of the first, or where that is rock the far side of the other.
                            if (Boss.Arena.Holds(prey - _way * BowsOff, 0)) (_way, _side) = (_way * -1, -_side);
                            else _side = -_side;
                        }
                        else
                        {
                            if (name == "aim") _way = Toward(target, Boss.Position);
                            _way = Inward(prey, _way);
                            _side = Vec2.Dot(Inward(prey, Across(_way) * _side), Across(_way)) < 0 ? -1 : 1;
                        }
                        Loosed(squads, _way);
                        if (name != "aim") Loosed(squads, Across(_way) * _side);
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
