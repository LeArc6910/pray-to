using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // What is in the vein eater's belly (Docs/Bosses.md, 그룸).
    public enum VeinOre : byte
    {
        None,
        Iron,
        Crystal,
        Coal,
    }

    // The vein eater's belly (Docs/BossRemake.md 3): every blow of his ends in the ore he ate last. Iron comes down slow,
    // wide and heavy; crystal runs, one shard close after another; coal lies smouldering from the start of the blow and
    // goes up all at once, late. A beat whose id begins with iron, crys or coal comes only while that ore is in him. Each
    // phase he starts with an ore of his own, and the two he does not have stand as veins: he eats the nearest, so which
    // one is broken first is which one he will not have.
    //
    // He lives under the ground. A beat named dig is one piece of a tunnel after another along a winding way, and he goes
    // along it himself; the tunnel stays open behind him as a furrow, till the mine falls in on it (cave_in) or the earth
    // fills it, and most of what his ore does goes by it: in it, along its banks, or in all that is not dug.
    public sealed partial class World
    {
        // Every vein eaten or broken, how long until two more come up.
        public const float VeinsAgain = 18;

        static readonly VeinOre[] Ores = { VeinOre.Iron, VeinOre.Crystal, VeinOre.Coal };

        // What he has eaten this phase, or what he comes into it with.
        public static VeinOre OreIn(Boss boss) =>
            boss.Definition.Id != "vein_eater" ? VeinOre.None : boss.Device is VeinBelly belly && belly.Eaten != VeinOre.None ? belly.Eaten : Ores[Math.Clamp(boss.Phase, 1, 3) - 1];

        // Which ore a beat waits for by how its id begins; none for one that always comes.
        public static VeinOre OreOf(BossBeat beat) =>
            Is(beat, "iron") ? VeinOre.Iron : Is(beat, "crys") ? VeinOre.Crystal : Is(beat, "coal") ? VeinOre.Coal : VeinOre.None;

        static bool OreAllows(Boss boss, BossBeat beat)
        {
            // Under the ground it is the vein broken first that settles it (World.VeinEater.Ultimates.cs).
            if (InTheEarth(boss)) return OreOf(beat) == VeinOre.None || Cracked(boss) == VeinOre.None || OreOf(beat) == Cracked(boss);
            var ore = OreIn(boss);
            return ore == VeinOre.None || OreOf(beat) == VeinOre.None || OreOf(beat) == ore;
        }

        // For the playtests, the pictures and the tests: he has eaten this one.
        public void ForceOre(Boss boss, VeinOre ore) => (DeviceOf(boss) as VeinBelly)?.Swallow(ore);

        // ---- What he has dug (Docs/Bosses.md 그룸) ----

        // Tunnels that stand open at once and how long one does before the earth fills it by itself; how broad one is.
        public const int MostTunnels = 3;
        public const float TunnelSeconds = 14, TunnelHalf = 1.15f;
        // Pieces of one leg of a frenzy, and how many a tunnel under the falling mine has.
        public const int HopPieces = 5, SeamPieces = 8, RootPieces = 5;
        // How long his beetles bite before they turn and carry their ore to him, how fast, and how near he takes it.
        public const float BeetleBites = 4, BeetleCarries = 2.6f, BeetleReach = 0.9f;
        const string OreBeetle = "cave_beetle";

        // What a beetle of his has on its back: told by which one it is, so the screen knows it too.
        public static VeinOre OreOn(int beetle) => Ores[beetle % Ores.Length];

        internal sealed class VeinTunnel
        {
            public readonly List<Vec2> Points = new List<Vec2>();
            public long Since;

            public float Off(Vec2 at)
            {
                float off = float.MaxValue;
                for (int i = 0; i < Points.Count; i++) off = Math.Min(off, Vec2.Distance(at, OnStretch(Points[Math.Max(0, i - 1)], Points[i], at)));
                return off;
            }
        }

        static Vec2 OnStretch(Vec2 from, Vec2 to, Vec2 at)
        {
            var way = to - from;
            return way.LengthSquared < 1e-4f ? to : from + way * Math.Clamp(Vec2.Dot(at - from, way) / way.LengthSquared, 0, 1);
        }

        internal sealed partial class VeinBelly : BossDevice
        {
            const int MostDust = 6, MostSolid = 7;
            // How far out the lumps of iron lie.
            const float LumpsOut = 5.6f;

            readonly List<Vec2> _dust = new List<Vec2>();
            Vec2 _way, _from;
            readonly List<Vec2> _lumps = new List<Vec2>();
            long _bare = -1;
            // He goes under for the whole of the attack he began last. Kept here: a mark can land after he was cut off.
            bool _under;

            // The way he digs in the attack he is at, piece by piece, and where in it each of its tunnels begins; where he
            // came up out of one; what fell in this attack; the crooked roots he sends out, one list a root.
            readonly List<Vec2> _plan = new List<Vec2>();
            readonly HashSet<int> _starts = new HashSet<int>();
            readonly List<Vec2> _holes = new List<Vec2>();
            readonly List<VeinTunnel> _fell = new List<VeinTunnel>();
            readonly List<List<Vec2>> _roots = new List<List<Vec2>>();
            readonly Dictionary<int, long> _beetles = new Dictionary<int, long>();
            int _side = 1;
            VeinTunnel _digs;
            bool _stale;

            // The oldest first.
            public readonly List<VeinTunnel> Tunnels = new List<VeinTunnel>();

            public VeinOre Eaten { get; private set; }

            public void Swallow(VeinOre ore)
            {
                Eaten = ore;
                Show();
            }

            // A new phase: what he had is spent, and the veins that came up are the ores he does not have.
            public override void Placed()
            {
                Eaten = VeinOre.None;
                _bare = -1;
                LeaveSeams();
                Name();
                Show();
            }

            void Name()
            {
                var others = Ores.Where(o => o != OreIn(Boss)).ToList();
                int i = 0;
                foreach (var vein in World.PropsOf(Boss, PropKind.Vein)) vein.Order = (int)others[i++ % others.Count];
            }

            // The lode glowing in him, for the screen: it goes where he goes and no one can touch it.
            void Show()
            {
                if (Boss.IsDead) return;
                var lode = World.PropsOf(Boss, PropKind.Lode).FirstOrDefault();
                if (lode == null) World._props.Add(lode = new BossProp(World._nextId++, Boss.Id, PropKind.Lode, Boss.Position, PropRadius(PropKind.Lode), 0));
                lode.Position = Boss.Position;
                lode.Order = (int)OreIn(Boss);
            }

            public override void Begins(BossAttack attack)
            {
                // Out of the wall again and again in one run of it: where he came out before is still black with dust.
                if (attack.Shape != AttackShape.Orbit) _dust.Clear();
                else if (_dust.Count >= MostDust) _dust.RemoveAt(0);
                _way = Boss.Facing;
                _side = Boss.Score?.Side ?? 1;
                _plan.Clear();
                _starts.Clear();
                _holes.Clear();
                _fell.Clear();
                _fills = long.MaxValue;
                _roots.Clear();
                _lumps.Clear();
                _digs = null;
                _under = attack.GoesAway;
                var target = World.FindPlayer(Boss.TargetId) is Player it ? it.Position : Boss.Position + Boss.Facing * 4;
                int digs = attack.Beats.Where(b => b.Id == "dig" && b.InPhase(Boss.Phase)).Select(b => b.Again).FirstOrDefault();
                if (digs == 0) return;
                if (attack.Id == Earth) BeginEarth(target, digs);
                else if (attack.Id == Mine) BeginMine(target);
                else if (attack.Id != "frenzy") Wind(Boss.Position, target, digs, 2.8f);
            }

            // From one place through another to the wall beyond it, swinging out to one side and back and then to the
            // other: straight under nobody but the one he is after.
            void Wind(Vec2 from, Vec2 through, int pieces, float swing)
            {
                var way = through - from;
                float to = Math.Max(3, way.Length);
                way = way.Length > 0.3f ? way.Normalized : Boss.Facing;
                var across = new Vec2(-way.Y, way.X) * _side;
                float all = to + ToWall(Boss, from + way * to, way, 12), half = to > 8 ? to / 2 : to;
                _starts.Add(_plan.Count);
                for (int i = 1; i <= pieces; i++)
                {
                    float along = all * i / pieces;
                    _plan.Add(Boss.Arena.Keep(from + way * along + across * (swing * MathF.Sin(MathF.PI * along / half)), 1.2f));
                }
            }

            // Round where someone stood, closer and closer, from the side he goes down on.
            void Coil(Vec2 middle, int pieces)
            {
                var from = Boss.Position - middle;
                float first = from.LengthSquared > 1 ? from.Angle : _way.Angle;
                _starts.Add(_plan.Count);
                for (int i = 0; i < pieces; i++)
                {
                    float done = i / (float)Math.Max(1, pieces - 1);
                    _plan.Add(Boss.Arena.Keep(middle + Vec2.FromAngle(first + _side * done * 2.15f * MathF.PI) * (6.4f - 2.2f * done), 1.2f));
                }
            }

            // One leap of a frenzy: an arc that comes in at someone from the side, the other side each time, and past them.
            void Hop(Vec2 from, Vec2 target)
            {
                var way = target - from;
                float all = Math.Clamp(way.Length + 2.4f, 6, 12);
                way = way.Length > 0.3f ? way.Normalized : Boss.Facing;
                var across = new Vec2(-way.Y, way.X) * _side;
                _side = -_side;
                _starts.Add(_plan.Count);
                for (int i = 1; i <= HopPieces; i++)
                {
                    float done = i / (float)HopPieces;
                    _plan.Add(Boss.Arena.Keep(from + way * (all * done) + across * (2.6f * MathF.Sin(MathF.PI * done)), 1.2f));
                }
            }

            Vec2 Next => Boss.Rides.Count > 0 ? Boss.Rides[Boss.Rides.Count - 1].To : Boss.Position;

            // The last beat of what he was at has landed.
            bool Done => Boss.Score == null || World.Tick > Boss.Score.Ends;

            static bool Digs(BossBeat beat) => beat.Id == "dig";

            public override void Laid(Hazard hazard, BossBeat beat, int run)
            {
                if (beat.Id == Quakes) Quake(hazard);
                if (beat.Id == Rises) Rise(hazard);
                // Away under the ground he is nowhere; else he goes along what he digs.
                if (!Digs(beat) || _under) return;
                if (run == 0) _from = Next;
                Boss.Rides.Add(new TwinRide { From = Next, To = hazard.Position, Starts = hazard.ResolveTick - Ticks(run == 0 ? 0.4f : beat.Every), Lands = hazard.ResolveTick });
            }

            public override void Landed(Hazard hazard, BossBeat beat, int run)
            {
                if (Digs(beat))
                {
                    if (_digs == null || _starts.Contains(run))
                    {
                        while (Tunnels.Count >= MostTunnels) Tunnels.RemoveAt(0);
                        Tunnels.Add(_digs = new VeinTunnel());
                        if (!_under && run <= _plan.Count) _digs.Points.Add(run == 0 ? _from : _plan[run - 1]);
                    }
                    _digs.Points.Add(hazard.Position);
                    _digs.Since = World.Tick;
                    _stale = true;
                    return;
                }
                if (beat.Id == Rises && InTheEarth(Boss)) Up();
                // Coal dust lies wherever a blow of his has landed.
                if (OreOf(beat) != VeinOre.None || hazard.Shape != HazardShape.Circle) return;
                if (_dust.Count < MostDust && _dust.All(d => Vec2.Distance(d, hazard.Position) > 1.6f)) _dust.Add(hazard.Position);
            }

            // Where a beat of from=device goes, by what its id ends in.
            public override IReadOnlyList<DeviceSpot> Spots(BossBeat beat, int run, Player target)
            {
                bool Ends(string with) => beat.Id.EndsWith(with, StringComparison.Ordinal);
                // The next piece of what he digs.
                if (Digs(beat))
                {
                    if (Boss.Attack.Id == "frenzy" && run % HopPieces == 0) Hop(Next, target.Position);
                    if (run >= _plan.Count) return Array.Empty<DeviceSpot>();
                    if (Boss.Attack.Id == "frenzy" && run % HopPieces == HopPieces - 1) _holes.Add(_plan[run]);
                    return new[] { Piece(run) };
                }
                if (OfFinisher(beat, run, target) is IReadOnlyList<DeviceSpot> own) return own;
                if (Ends("mouth")) return _plan.Count > 0 ? new[] { Piece(_plan.Count - 1) } : Array.Empty<DeviceSpot>();
                // All of it at once; every other piece of it; from its mouth back to where it began, a piece at a time.
                if (Ends("tunnel")) return Enumerable.Range(0, _plan.Count).Select(Piece).ToList();
                if (Ends("bank")) return Enumerable.Range(0, _plan.Count).Where(i => i % 2 == 1).Select(Piece).ToList();
                if (Ends("rootback")) return Roots(target).Where(r => run < r.Count).Select(r => At(r, r.Count - 1 - run)).ToList();
                if (Ends("back")) return run < _plan.Count ? new[] { Piece(_plan.Count - 1 - run) } : Array.Empty<DeviceSpot>();
                // Every tunnel that stands goes down, the oldest first, one whole tunnel at a time.
                if (Ends("fall"))
                {
                    if (run == 0)
                    {
                        _fell.Clear();
                        _fell.AddRange(Tunnels);
                    }
                    return run < _fell.Count ? Of(_fell[run]).ToList() : (IReadOnlyList<DeviceSpot>)Array.Empty<DeviceSpot>();
                }
                // A piece of each of them at once, from where each began on.
                if (Ends("seam")) return Standing().Where(t => run < t.Points.Count).Select(t => At(t.Points, run)).ToList();
                // What is not dug: the ground between, as broad as it is.
                if (Ends("solid")) return Solid(beat);
                if (Ends("hole")) return _holes.Select((h, i) => new DeviceSpot(h, _way)).Skip(run).Take(beat.Again > 1 ? 1 : MostSolid).ToList();
                // Three crooked roots toward someone, a piece of each at a time; the ends of them; between them.
                if (Ends("root")) return Roots(target).Where(r => run < r.Count).Select(r => At(r, run)).ToList();
                if (Ends("tip")) return Roots(target).Select(r => At(r, r.Count - 1)).ToList();
                // Three lumps of iron round the middle, none of them where someone is: between two, or the third across.
                if (Ends("lump"))
                {
                    var to = target.Position - Boss.Home;
                    float from = (to.LengthSquared > 1 ? to : _way).Angle + MathF.PI / 3;
                    _lumps.Clear();
                    for (int i = 0; i < 3; i++) _lumps.Add(Boss.Home + Vec2.FromAngle(from + i * 2 * MathF.PI / 3) * LumpsOut);
                    return _lumps.Select(l => new DeviceSpot(l, _way)).ToList();
                }
                // The shock of his weight goes round and breaks on a lump: the gap is behind it, another lump each time.
                if (Ends("break"))
                    return _lumps.Count == 0 ? Array.Empty<DeviceSpot>() : new[] { new DeviceSpot(Boss.Home, (_lumps[run % _lumps.Count] - Boss.Home).Normalized) };
                if (Ends("dust")) return _dust.Select(d => new DeviceSpot(d, _way)).ToList();
                return Array.Empty<DeviceSpot>();
            }

            IEnumerable<VeinTunnel> Standing() => _fell.Count > 0 ? _fell : Tunnels;

            DeviceSpot Piece(int i) => At(_plan, i);

            static DeviceSpot At(List<Vec2> points, int i)
            {
                var way = points[Math.Min(points.Count - 1, i + 1)] - points[Math.Max(0, i - 1)];
                return new DeviceSpot(points[i], way.LengthSquared > 0.01f ? way.Normalized : new Vec2(1, 0));
            }

            static IEnumerable<DeviceSpot> Of(VeinTunnel tunnel) => Enumerable.Range(0, tunnel.Points.Count).Where(i => i > 0 || tunnel.Points.Count < SeamPieces).Select(i => At(tunnel.Points, i));

            IReadOnlyList<DeviceSpot> Solid(BossBeat beat)
            {
                var spots = new List<DeviceSpot>();
                var tunnels = Standing().ToList();
                if (tunnels.Count == 0) return spots;
                var free = new List<(Vec2 At, float Wide)>();
                for (float x = -10; x <= 10; x++)
                    for (float y = -10; y <= 10; y++)
                    {
                        var at = Boss.Home + new Vec2(x, y);
                        if (!Boss.Arena.Holds(at, 0)) continue;
                        float wide = Math.Min(beat.Size, tunnels.Min(t => t.Off(at)) - beat.Gap);
                        if (wide >= 1.6f) free.Add((at, wide));
                    }
                while (free.Count > 0 && spots.Count < MostSolid)
                {
                    var most = free.OrderByDescending(f => f.Wide).ThenBy(f => Vec2.Distance(f.At, Boss.Home)).First();
                    spots.Add(new DeviceSpot(most.At, _way, most.Wide));
                    free.RemoveAll(f => Vec2.Distance(f.At, most.At) < most.Wide * 0.95f);
                }
                return spots;
            }

            List<List<Vec2>> Roots(Player target)
            {
                if (_roots.Count > 0) return _roots;
                var from = Boss.Position;
                var way = target.Position - from;
                float to = Math.Max(4, way.Length), aim = (way.Length > 0.3f ? way : Boss.Facing).Angle;
                for (int root = -1; root <= 1; root++)
                {
                    var points = new List<Vec2>();
                    for (int i = 0; i < RootPieces; i++)
                    {
                        // Out from him apart, and in again on the one he is after, and out behind them, with a crook in it.
                        float along = 2 + i * Math.Max(1.5f, (to + 1) / 5f), spread = root * 2.6f * MathF.Sin(MathF.PI * Math.Min(1.6f, along / to));
                        float crook = (i % 2 == 0 ? 0.5f : -0.5f) * _side;
                        points.Add(from + Vec2.FromAngle(aim) * along + Vec2.FromAngle(aim + MathF.PI / 2) * (spread + crook));
                    }
                    _roots.Add(points);
                }
                return _roots;
            }

            public override void Work(List<Player> fighters)
            {
                World.Ride(Boss);
                Seams();
                Fill();
                Weave();
                Carry(fighters);
                Show();
                _stale |= Tunnels.RemoveAll(t => t != _digs && World.Tick - t.Since > Ticks(TunnelSeconds)) > 0;
                if (Done)
                {
                    _digs = null;
                    // What fell in is level again once it is over: till then it still shows where it is safe.
                    _stale |= Tunnels.RemoveAll(_fell.Contains) > 0;
                    _fell.Clear();
                }
                if (_stale) Dig();
                if (Boss.Phase < 2) return;
                if (World.PropsOf(Boss, PropKind.Vein).Any()) _bare = -1;
                else if (_bare < 0) _bare = World.Tick;
                else if (World.Tick - _bare > Ticks(VeinsAgain))
                {
                    World.RaiseVeins(Boss);
                    Name();
                    _bare = -1;
                }
            }

            // His ground as it is: a furrow wherever a tunnel of his stands open.
            void Dig()
            {
                _stale = false;
                var floor = World.FloorOf(Boss);
                foreach (var (x, y) in floor.Within(_ => true)) floor.Set(x, y, Tunnels.Any(t => t.Off(TileMap.Center(x, y)) <= TunnelHalf) ? BossFloor.Dug : BossFloor.Clean);
            }

            // Closing in he does not walk straight: his mound swings from side to side as it comes.
            void Weave()
            {
                if (Boss.State != BossState.Approach || Boss.Facing.LengthSquared < 0.5f) return;
                var facing = Boss.Facing;
                World.MoveBoss(Boss, new Vec2(-facing.Y, facing.X) * (MathF.Cos(World.Tick * TickSeconds * 4.2f) * WeaveSpeed * TickSeconds));
                Boss.Facing = facing;
            }

            const float WeaveSpeed = 3.2f;

            // His beetles bite a while and then make for him with what they have on their backs: one that gets there is
            // eaten, and its ore is what he has. Felled on the way it feeds nobody.
            void Carry(List<Player> fighters)
            {
                foreach (var beetle in World._enemies.ToList())
                {
                    if (!beetle.FromBoss || beetle.IsDead || beetle.Definition.Id != OreBeetle) continue;
                    if (!_beetles.TryGetValue(beetle.Id, out long since)) _beetles[beetle.Id] = since = World.Tick;
                    if (World.Tick - since < Ticks(BeetleBites)) continue;
                    var way = Boss.Position - beetle.Position;
                    if (way.Length > Boss.Definition.Radius + BeetleReach)
                    {
                        beetle.Position = Collision.Move(World.Map, beetle.Position, beetle.Definition.Radius, way.Normalized * (BeetleCarries * TickSeconds), monster: true);
                        continue;
                    }
                    // Not in the middle of a blow: what he is at ends as it began.
                    if (!Done || Boss.State == BossState.Telegraph) continue;
                    Swallow(OreOn(beetle.Id));
                    Name();
                    World._enemies.Remove(beetle);
                    _beetles.Remove(beetle.Id);
                    World._events.Add(new SimEvent(SimEventType.Impact, Boss.Id, amount: 2, position: beetle.Position));
                }
            }

            public override void Forget()
            {
                Eaten = VeinOre.None;
                LeaveSeams();
                Tunnels.Clear();
                _beetles.Clear();
                if (Boss.Floor != null) Dig();
                World._props.RemoveAll(p => p.Owner == Boss.Id && p.Kind == PropKind.Lode);
            }
        }

        // Two more veins, across the middle from each other.
        void RaiseVeins(Boss boss)
        {
            float turn = new GameRandom(_forageSeed + (ulong)Tick, stream: 2000 + (ulong)boss.Id).NextFloat() * 2 * MathF.PI, radius = PropRadius(PropKind.Vein);
            for (int i = 0; i < 2; i++)
            {
                var at = Collision.Resolve(Map, boss.Arena.Out(Vec2.FromAngle(turn + i * MathF.PI), FloorRadius(boss) * 0.6f), radius);
                _props.Add(new BossProp(_nextId++, boss.Id, PropKind.Vein, at, radius, PropHealthFor(boss, PropKind.Vein)));
                _events.Add(new SimEvent(SimEventType.Impact, boss.Id, amount: 1, position: at));
            }
        }
    }
}
