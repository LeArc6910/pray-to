using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The crown wraith's ball (Docs/BossRemake.md 4, Docs/BossPersonality.md): a king who never ended his last dance. At his
    // first blow the crown leaves his head for good and waltzes over the hall, one long step and two short, and its next
    // steps shine on the floor before it takes them. His court dances there in pairs, each round its partner; a pair the
    // crown comes near is lit. He himself only glides round in the same time: every blow is the crown's or a dancer's, and
    // every line runs from one of them to another. A figure at the end of a beat's name (claw2) is that many runs further on.
    public sealed partial class World
    {
        public const float CrownRadius = 0.8f, DancerRadius = 0.5f, StepRadius = 0.5f;

        // A step's Order tells the way it points, one of these many (1 up), and past them all that it is a short one.
        public const int StepWays = 16;

        internal sealed class WanderingCrown : BossDevice
        {
            // How fast it goes where it is sent (a share of the way left each tick, and the least in tiles), and a dancer.
            const float Glide = 0.22f, LeastStep = 0.12f, DanceGlide = 0.2f, DashGlide = 0.45f, DanceStep = 0.2f;
            // One measure in seconds: a long step and two short.
            const float LongBeat = 0.95f, ShortBeat = 0.5f;
            // How far the long and the short steps of its waltz are, and how far it turns at one.
            const float Stride = 3.9f, ShortStride = 2.4f, StrideTurn = 50;
            // Between attacks: round the hall this far out (of the floor), the steps shown ahead, and how long one trodden stays.
            const float RoamReach = 0.5f, TroddenSeconds = 2.6f;
            const int StepsAhead = 3, MostSteps = 9;
            // The pairs: how far apart the two are, how fast they turn round each other and round the hall, how far out, and
            // how near the crown lights them.
            const float Apart = 1.25f, PairTurn = 2.4f, HallTurn = 0.16f, HallReach = 0.58f, LitReach = 3.6f;
            // The body: how far it glides at a long and at a short step, and how far it turns over a measure.
            const float BodyLong = 1.3f, BodyShort = 0.75f, BodyTurn = 120;
            // How far from its prey the crown stands for its teeth, and how far they turn at a short step.
            const float ClawReach = 3.4f, ToothTurn = 26;
            const float RodReach = 1.4f, CatchReach = 7f, ThrowReach = 9f, LanceReach = 14f, BendTurn = 100, SeatReach = 4.5f;
            // The dancers the lightning goes on to: how far from its prey and how far aside, the first pair and the next.
            const float ForkReach = 6.2f, ForkTurn = 64, TwigReach = 6.4f, TwigTurn = 128;
            // Partners changing places: how far each way, how far each is off the line between, how far the next pair is turned.
            const float SwapReach = 14f, SwapApart = 3.4f, SwapTurn = 60;
            // How far off the very spot it means a foot of the dance is set down, another way each time: the way out turns too.
            const float SetDown = 0.9f;
            // How far ahead of them its print is (a share of the way they would go), and the two on either side of it.
            const float LeadShare = 0.6f, ToeReach = 6f, ToeAhead = 1.2f;
            // How far past its prey the crown comes up again for the hands to be dragged to, and past two brands the storm runs.
            const float DragReach = 9f, LinkPast = 12;
            // From one lane of the procession to the next, and how far round the crown the court bows at its end.
            const float Lane = 7f, CourtReach = 5f;

            sealed class Dancer
            {
                public BossProp Prop;
                public Vec2? Goal;
                public bool Dashes;
            }

            readonly List<Vec2> _marks = new List<Vec2>();
            readonly List<BossProp> _steps = new List<BossProp>();
            readonly List<Dancer> _dancers = new List<Dancer>();
            readonly List<Vec2> _pairs = new List<Vec2>();
            Vec2? _goal;
            Vec2 _center, _way, _tread, _roam, _lanes;
            float _heading, _clock;
            int _side = 1, _beat, _thrower;
            bool _loose;
            GameRandom _roll;
            List<Player> _fighters = new List<Player>();

            BossProp Crown => World.PropsOf(Boss, PropKind.Crown).FirstOrDefault();
            Vec2 At => _goal ?? Crown?.Position ?? Boss.Position;
            int Pairs => Boss.Phase == 1 ? 2 : 3;
            float Floor => FloorRadius(Boss);

            public override void Begins(BossAttack attack)
            {
                if (!_loose)
                {
                    _loose = true;
                    _roam = Vec2.FromAngle(Boss.Id * 2.1f);
                }
                Stands();
                _roll = new GameRandom(World._forageSeed + (ulong)World.Tick, stream: 9900 + (ulong)Boss.Id);
                _side = _roll.NextFloat() < 0.5f ? -1 : 1;
                _marks.Clear();
                Unshow();
                _goal = null;
            }

            // The crown and its court. A phase of the sheet's clears what stood before; they come back.
            void Stands()
            {
                if (Crown == null)
                {
                    World._props.Add(new BossProp(World._nextId++, Boss.Id, PropKind.Crown, Boss.Position, CrownRadius, 0));
                    _tread = Boss.Position;
                }
                if (_dancers.Count > 0 && !World._props.Contains(_dancers[0].Prop))
                {
                    _dancers.Clear();
                    _pairs.Clear();
                    _steps.Clear();
                }
                while (_pairs.Count < Pairs)
                {
                    int k = _pairs.Count;
                    var middle = Around(k);
                    _pairs.Add(middle);
                    for (int i = 0; i < 2; i++)
                    {
                        var prop = new BossProp(World._nextId++, Boss.Id, PropKind.Dancer, Beside(k, i), DancerRadius, 0) { Order = k + 1 };
                        World._props.Add(prop);
                        _dancers.Add(new Dancer { Prop = prop });
                    }
                }
            }

            public override void Work(List<Player> fighters)
            {
                _fighters = fighters;
                if (!_loose) return;
                Stands();
                if (_goal != null && (Boss.Score == null || World.Tick > Boss.Score.Ends))
                {
                    // Back to its dance from where it is.
                    _tread = _goal.Value;
                    _goal = null;
                    foreach (var one in _dancers) (one.Goal, one.Dashes) = (null, false);
                    for (int k = 0; k < _pairs.Count; k++) _pairs[k] = (_dancers[k * 2].Prop.Position + _dancers[k * 2 + 1].Prop.Position) * 0.5f;
                    Unshow();
                }
                KeepTime();
                if (_goal == null) Roam();
                var to = _goal ?? _tread;
                var left = to - Crown.Position;
                float step = Math.Max(LeastStep, left.Length * Glide);
                Crown.Position = left.Length <= step ? to : Crown.Position + left.Normalized * step;
                // Lit while it is about something: the screen has it burn.
                Crown.Lit = _goal != null;
                Dance();
                _steps.RemoveAll(s => s.Until >= 0 && World.Tick >= s.Until);
            }

            public override void Forget()
            {
                _loose = false;
                _goal = null;
                _marks.Clear();
                _steps.Clear();
                _dancers.Clear();
                _pairs.Clear();
            }

            // ---- The time all of it is danced in ----

            // On with the measure; the body glides its step of it, fast as it sets off, slowing into the next.
            void KeepTime()
            {
                float beat = _beat == 0 ? LongBeat : ShortBeat;
                _clock += TickSeconds;
                if (_clock >= beat)
                {
                    _clock -= beat;
                    _beat = (_beat + 1) % 3;
                    if (_goal == null) Tread();
                    beat = _beat == 0 ? LongBeat : ShortBeat;
                }
                _heading += (_beat == 0 ? 0.5f : 0.25f) * BodyTurn * MathF.PI / 180 * TickSeconds / beat;
                if (Boss.State != BossState.Approach && Boss.State != BossState.Telegraph && Boss.State != BossState.Recover) return;
                float speed = 2 * (1 - _clock / beat) * (_beat == 0 ? BodyLong : BodyShort) / beat;
                Boss.Position = World.LandingFor(Boss, Boss.Position + Vec2.FromAngle(_heading) * (speed * TickSeconds));
            }

            // Between attacks the crown treads the next of the steps shown.
            void Tread()
            {
                var next = _steps.FirstOrDefault(s => s.Lit);
                if (next == null) return;
                _tread = next.Position;
                Trodden(next);
            }

            // And shows the next few round the hall.
            void Roam()
            {
                var ahead = _steps.Where(s => s.Lit).ToList();
                var from = ahead.Count > 0 ? ahead[ahead.Count - 1].Position : _tread;
                for (int n = ahead.Count; n < StepsAhead; n++)
                {
                    bool isLong = (_beat + 1 + n) % 3 == 0;
                    // Round the middle of the hall, drawn to the ring it keeps to.
                    var off = from - Boss.Home;
                    var ring = Boss.Home + (off.Length > 0.5f ? off.Normalized : _roam) * (Floor * RoamReach);
                    var round = Turned(off.Length > 0.5f ? off.Normalized : _roam, 90);
                    var way = (round * 4 + (ring - from)).Normalized;
                    var at = Keep(from + Turned(way, isLong ? 0 : n % 2 == 0 ? 25 : -25) * (isLong ? Stride : ShortStride));
                    Show(at, Way(from, at, way), isLong);
                    from = at;
                }
            }

            // ---- Steps on the floor ----

            void Show(Vec2 at, Vec2 way, bool isLong, bool lit = true)
            {
                int turn = (int)MathF.Round(way.Angle / (2 * MathF.PI) * StepWays);
                turn = (turn % StepWays + StepWays) % StepWays;
                var step = new BossProp(World._nextId++, Boss.Id, PropKind.Step, at, StepRadius, 0) { Lit = lit, Order = 1 + turn + (isLong ? 0 : StepWays) };
                World._props.Add(step);
                _steps.Add(step);
                if (!lit) Trodden(step);
                while (_steps.Count > MostSteps && _steps.FirstOrDefault(s => !s.Lit) is BossProp old)
                {
                    World._props.Remove(old);
                    _steps.Remove(old);
                }
            }

            void Trodden(BossProp step)
            {
                step.Lit = false;
                step.Until = World.Tick + Ticks(TroddenSeconds);
            }

            // Those it had not come to yet go.
            void Unshow()
            {
                foreach (var step in _steps.Where(s => s.Lit)) World._props.Remove(step);
                _steps.RemoveAll(s => s.Lit);
            }

            // The crown is sent there for a blow, and leaves its print; a step shown for it is trodden.
            void Send(Vec2 at, bool isLong)
            {
                var from = At;
                _goal = at;
                var shown = _steps.FirstOrDefault(s => s.Lit && Vec2.Distance(s.Position, at) < 0.1f);
                if (shown != null) Trodden(shown);
                else Show(at, Way(from, at, Boss.Facing), isLong, lit: false);
            }

            // ---- The dancers ----

            Vec2 Around(int pair) => Keep(Boss.Home + Vec2.FromAngle(World.Tick * TickSeconds * HallTurn + pair * 2 * MathF.PI / Pairs) * (Floor * HallReach));

            Vec2 Beside(int pair, int which) => _pairs[pair] + Vec2.FromAngle(World.Tick * TickSeconds * PairTurn * (pair % 2 == 0 ? 1 : -1) + which * MathF.PI) * Apart;

            void Dance()
            {
                for (int k = 0; k < _pairs.Count; k++)
                {
                    var left = Around(k) - _pairs[k];
                    _pairs[k] = left.Length <= DanceStep ? Around(k) : _pairs[k] + left.Normalized * DanceStep;
                }
                for (int i = 0; i < _dancers.Count; i++)
                {
                    var one = _dancers[i];
                    var to = one.Goal ?? Beside(i / 2, i % 2);
                    var left = to - one.Prop.Position;
                    float step = Math.Max(DanceStep, left.Length * (one.Dashes ? DashGlide : DanceGlide));
                    one.Prop.Position = left.Length <= step ? to : one.Prop.Position + left.Normalized * step;
                    one.Prop.Lit = one.Goal != null || Vec2.Distance(_pairs[i / 2], Crown.Position) <= LitReach;
                }
            }

            void SendDancer(int which, Vec2 at, bool dashes = false)
            {
                var one = _dancers[which % _dancers.Count];
                // A line may start past the hall; whoever runs it stays in.
                (one.Goal, one.Dashes) = (KeepOnFloor(Boss, at, DancerRadius), dashes);
            }

            // ---- Where things go ----

            Vec2 Keep(Vec2 at) => Collision.Resolve(World.Map, KeepOnFloor(Boss, at, CrownRadius), CrownRadius);

            static Vec2 Way(Vec2 from, Vec2 to, Vec2 or) => (to - from).LengthSquared > 0.09f ? (to - from).Normalized : or;

            static Vec2 Turned(Vec2 way, float degrees) => Vec2.FromAngle(way.Angle + degrees * MathF.PI / 180);

            static Vec2 Aside(Vec2 way) => new Vec2(-way.Y, way.X);

            // From a spot along a way to the edge of the floor, no further than most.
            float ToEdge(Vec2 at, Vec2 way, float most)
            {
                float reach = Floor - 1;
                var off = at - Boss.Home;
                float along = Vec2.Dot(off, way), rest = along * along - off.LengthSquared + reach * reach;
                return rest <= 0 ? 0 : Math.Clamp(-along + MathF.Sqrt(rest), 0, most);
            }

            // Those struck in turn, whoever he is after first: with more than one the crown goes from head to head.
            Player Next(Player target, int run)
            {
                var all = _fighters.OrderBy(p => p.Id == target.Id ? 0 : 1).ThenBy(p => p.Id).ToList();
                return all.Count == 0 ? target : all[run % all.Count];
            }

            // How many more of a beat are to come.
            int Left(string name) => Boss.Score == null ? 0 : Boss.Score.Due.Count(d => d.Beat.Id.StartsWith(name, StringComparison.Ordinal));

            static readonly char[] Figures = "123456789".ToCharArray();

            public override IReadOnlyList<DeviceSpot> Spots(BossBeat beat, int run, Player target)
            {
                string name = beat.Id;
                int step = run;
                if (char.IsDigit(name[name.Length - 1]))
                {
                    step += name[name.Length - 1] - '1';
                    name = name.TrimEnd(Figures);
                }
                var prey = target.Position;
                var facing = Way(Boss.Position, prey, Boss.Facing);
                bool isLong = step % 3 == 0;
                switch (name)
                {
                    // The crown's teeth, all round it: it comes down by its prey on the long step, one of them at them, and
                    // on the short ones turns where it stands, the gaps turning with it. They walk round it in step.
                    case "claw":
                        if (isLong)
                        {
                            Send(Keep(prey + Turned(facing, 180 + (step % 2 == 0 ? 60 : -60) * _side) * ClawReach), true);
                            _way = Way(At, prey, facing);
                        }
                        else _way = Turned(_way, ToothTurn * _side);
                        return new[] { new DeviceSpot(At, _way) };

                    // His images, while any stands, lend a hand or a lance of their own.
                    case "image":
                        return World.PropsOf(Boss, PropKind.Clone).OrderBy(p => p.Id).Select(p => new DeviceSpot(p.Position, Way(p.Position, prey, facing))).ToList();

                    // The rod: the crown comes down close by its prey and calls the stroke on itself; two pairs have come to
                    // stand round them, and it leaps on to the first of them, then the next.
                    case "rod":
                        Send(Keep(prey + Turned(facing, 180 + _side * (step % 2 == 0 ? 50 : -70)) * RodReach), true);
                        _way = Way(At, prey, facing);
                        for (int i = 0; i < 4; i++)
                        {
                            bool first = i < 2;
                            SendDancer((step + i / 2) % _pairs.Count * 2 + i % 2, Keep(prey + Turned(_way, (i % 2 == 0 ? 1 : -1) * (first ? ForkTurn : TwigTurn)) * (first ? ForkReach : TwigReach)));
                        }
                        return new[] { new DeviceSpot(At, _way) };
                    case "fork":
                    case "twig":
                    {
                        int pair = (step + (name == "twig" ? 1 : 0)) % _pairs.Count;
                        return Enumerable.Range(pair * 2, 2).Select(i => new DeviceSpot(_dancers[i].Goal ?? _dancers[i].Prop.Position, _way)).ToList();
                    }

                    // The lance: partners throw it to each other by way of the crown, which turns it aside through its prey.
                    // Who caught the last throws the next.
                    case "bend":
                    {
                        if (step == 0)
                        {
                            _thrower = Enumerable.Range(0, _dancers.Count).OrderBy(i => Math.Abs(Vec2.Distance(_dancers[i].Prop.Position, prey) - ThrowReach)).First();
                            _center = _dancers[_thrower].Prop.Position;
                            SendDancer(_thrower, _center);
                        }
                        else _thrower ^= 1;
                        var from = _center;
                        var back = Way(prey, from, facing * -1);
                        var at = Keep(prey + Turned(back, BendTurn * _side) * CatchReach);
                        var way = Way(at, prey, facing);
                        _center = prey + way * ToEdge(prey, way, LanceReach);
                        Send(at, isLong);
                        SendDancer(_thrower ^ 1, _center);
                        return new[] { new DeviceSpot(from, Way(from, at, facing), Math.Max(2, Vec2.Distance(from, at))), new DeviceSpot(at, way, Math.Max(2, Vec2.Distance(at, _center) + 1)) };
                    }

                    // Partners change places, each past the other's shoulder: two lines side by side, and only where the
                    // shoulders brush is there room. Then the next pair across them.
                    case "swap":
                    {
                        _way = step == 0 ? Turned(facing, 90 - SwapTurn * 0.5f * _side) : Turned(_way, SwapTurn * _side);
                        // One of them runs over its prey, now the one, now the other.
                        var aside = Aside(_way) * (step % 2 == 0 ? _side : -_side);
                        var middle = prey + aside * SwapApart;
                        var spots = new DeviceSpot[2];
                        for (int i = 0; i < 2; i++)
                        {
                            var way = i == 0 ? _way : _way * -1;
                            var lane = middle + aside * (i == 0 ? -SwapApart : SwapApart);
                            var from = lane - way * ToEdge(lane, way * -1, SwapReach);
                            var to = lane + way * ToEdge(lane, way, SwapReach);
                            SendDancer(step % _pairs.Count * 2 + i, from);
                            spots[i] = new DeviceSpot(from, way, Math.Max(2, Vec2.Distance(from, to)));
                        }
                        // The crown hangs where they brush.
                        _center = Keep(middle);
                        Send(_center, isLong);
                        return spots;
                    }
                    // And there it comes down after a long one.
                    case "meet":
                        return new[] { new DeviceSpot(At, _way) };

                    // The seat: grown wide, it comes down on the floor, and only inside it is safe. It does not stay: it
                    // waltzes round the hall, a long step and two short, a bar one way and a bar the other. Every step of
                    // it shines on the floor from the first.
                    case "seat":
                        if (step == 0) Waltz(prey, facing, Left("seat") + 1);
                        if (step < _marks.Count) Send(_marks[step], isLong);
                        for (int i = 0; i < _dancers.Count; i++)
                            SendDancer(i, KeepOnFloor(Boss, At + Vec2.FromAngle((i / 2 + i % 2 * 0.3f) * 2 * MathF.PI / _pairs.Count + step * 0.7f * _side) * CourtReach, DancerRadius));
                        return new[] { new DeviceSpot(At, _way) };
                    case "close":
                        return new[] { new DeviceSpot(At, facing) };

                    // Sunk under the floor it is ahead of them: its print where they are going, and a hand comes up in it; then
                    // two wider ones to either side, so that the way on is over the print, not round it.
                    case "hunt":
                    {
                        var ahead = World.Ahead(target, beat.Tell * LeadShare);
                        _way = Turned(ahead.Length > 0.6f ? ahead.Normalized : facing, step * 60 * _side);
                        Send(Keep(prey + ahead + _way * SetDown), true);
                        _marks.Add(At);
                        return new[] { new DeviceSpot(At, _way) };
                    }
                    case "toe":
                    {
                        var spots = new DeviceSpot[2];
                        for (int i = 0; i < 2; i++)
                        {
                            var at = Keep(At + Aside(_way) * (i == 0 ? ToeReach : -ToeReach) + _way * ToeAhead);
                            Show(at, _way, false, lit: false);
                            spots[i] = new DeviceSpot(at, _way);
                        }
                        return spots;
                    }
                    // The hands stay standing where they came up, in the way, and clench all at once, reaching wider.
                    case "hold":
                        return _marks.Select(m => new DeviceSpot(m, _way)).ToList();
                    // Then the crown breaks the floor on the far side of its prey and drags
                    // the whole throng of them to it, over all that lies between; then back again, past where they are.
                    case "drag":
                    {
                        if (_marks.Count == 0) _marks.Add(At);
                        var from = step == 0 ? _marks.Aggregate(Vec2.Zero, (sum, m) => sum + m) * (1f / _marks.Count) : At;
                        var way = Way(from, prey, _way);
                        // From the outermost of them on.
                        if (step == 0) from += way * Math.Min(0, _marks.Min(m => Vec2.Dot(m - from, way)));
                        Send(Keep(prey + way * DragReach), isLong);
                        return new[] { new DeviceSpot(from, Way(from, At, way), Vec2.Distance(from, At) + CrownRadius) };
                    }

                    // The brand: on a head, then the next, a dancer coming to stand in each; after the last the storm runs
                    // back from dancer to dancer in the order they were made, and all of them go at once.
                    case "brand":
                        Send(Keep(Next(target, step).Position + Turned(facing, step * 144 * _side) * SetDown), isLong);
                        SendDancer(_marks.Count, At);
                        _marks.Add(At);
                        return new[] { new DeviceSpot(At, facing) };
                    case "link":
                    {
                        if (_marks.Count < 2) return Array.Empty<DeviceSpot>();
                        int k = _marks.Count - 1 - step % (_marks.Count - 1);
                        var (from, to) = (_marks[k], _marks[k - 1]);
                        var way = Way(from, to, Turned(facing, 90));
                        Send(to, isLong);
                        return new[] { new DeviceSpot(from - way * LinkPast, way, Vec2.Distance(from, to) + LinkPast * 2) };
                    }
                    case "all":
                        return _marks.Select(m => new DeviceSpot(m, facing)).ToList();

                    // The procession: the court in two rows that face each other over the whole hall. One row goes through
                    // the other, then the other back through it, each down the lanes between; then the same across.
                    case "pass":
                    {
                        if (step % 3 == 0) _way = step == 0 ? Turned(facing, 90 * _side) : Turned(_way, 90);
                        int row = step % 2, rows = _pairs.Count;
                        // The first row's middle lane is over its prey.
                        var aside = Aside(_way);
                        if (step % 3 == 0) _lanes = aside * MathF.IEEERemainder(Vec2.Dot(prey - Boss.Home, aside) - row * Lane, Lane * 2);
                        var spots = new List<DeviceSpot>();
                        for (int i = 0; i < _dancers.Count; i++)
                        {
                            int side = i % 2;
                            float place = (i / 2 - (rows - 1) / 2f) * Lane * 2 + side * Lane;
                            // The outermost of the second row goes to whichever side has room.
                            if (place + Vec2.Dot(_lanes, aside) > Floor) place -= Lane * 2 * rows;
                            var lane = Boss.Home + _lanes + aside * place;
                            // A row starts from its own end, and next time from where it has got to.
                            var way = (side + step % 3 / 2) % 2 == 0 ? _way : _way * -1;
                            var from = lane - way * ToEdge(lane, way * -1, 100);
                            float size = ToEdge(from, way, 100);
                            if (side == row || step % 3 == 0) SendDancer(i, from);
                            if (side == row && size > 3) spots.Add(new DeviceSpot(from, way, size));
                        }
                        Send(Keep(Boss.Home), isLong);
                        return spots;
                    }
                    // Its end: the court stands round the crown and bows, and its teeth go out over them all.
                    case "court":
                        if (step == 0)
                        {
                            _way = Way(At, prey, facing);
                            for (int i = 0; i < _dancers.Count; i++) SendDancer(i, At + Vec2.FromAngle(i * 2 * MathF.PI / _dancers.Count) * CourtReach);
                        }
                        else _way = Turned(_way, ToothTurn * _side);
                        return new[] { new DeviceSpot(At, _way) };

                    default:
                        throw new InvalidOperationException($"왕관의 망령의 왕관은 '{beat.Id}'를 모릅니다.");
                }
            }

            // All the seats of a waltz from the first, a bar turning one way and a bar the other, each shown on the floor.
            void Waltz(Vec2 prey, Vec2 facing, int seats)
            {
                // Toward the open middle side of them.
                var way = _way = Turned(Way(prey, Boss.Home, facing), 60 * _side);
                var at = Keep(prey + way * SeatReach);
                _marks.Add(at);
                for (int step = 1; step < seats; step++)
                {
                    var was = at;
                    float stride = step % 3 == 1 ? Stride : ShortStride;
                    way = Turned(way, (step - 1) / 3 % 2 == 0 ? StrideTurn * _side : -StrideTurn * _side);
                    at = Keep(was + way * stride);
                    // Against the wall it turns in rather than mark time.
                    if (Vec2.Distance(at, was) < stride * 0.8f)
                    {
                        way = Turned(Way(was, Boss.Home, way), StrideTurn * 0.5f * _side);
                        at = Keep(was + way * stride);
                    }
                    _marks.Add(at);
                    Show(at, Way(was, at, way), step % 3 == 1);
                }
            }

            public override void Landed(Hazard hazard, BossBeat beat, int run)
            {
                switch (beat.Id.TrimEnd(Figures))
                {
                    // Whoever draws the line has run down it.
                    case "swap":
                    case "pass":
                        var runner = _dancers.Where(d => d.Goal is Vec2 at && Vec2.Distance(at, hazard.Position) < 0.3f).FirstOrDefault();
                        if (runner != null) (runner.Goal, runner.Dashes) = (hazard.Position + hazard.Direction * hazard.Size, true);
                        break;
                }
            }
        }
    }
}
