using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The silk mother's threads (Docs/BossRemake.md 3): one end of each is a person. A beat named pin drives a peg into the
    // ground where it lands, and from there a thread runs to whoever is nearest it, wherever they go. A beat named pull
    // draws every thread tight: down its line, from the peg through where that one stands now, the silk falls. After a
    // beat named snap, drawn the same way, the thread has given and its peg is gone. A beat named weave falls between one
    // peg and the next, all the way round, and one named lace across it from each to the one over against it, so that the
    // two make a web. One named knot falls on the pegs themselves, which goes with them, and one named swell the same but
    // they stay. One named reel runs down the threads: a drop from every peg, each time nearer to whoever is at the end of
    // it, and there the last time. A beat named sway
    // swings every thread round its peg at the length it has: a band (the sheet's size, how broad) as far from the peg as
    // that one stands, so there it is nearer or farther that saves one, not aside. One named mend pegs down only what is wanting: with threads still about from the blow before
    // she uses those. So where one stood is where the threads come from, and where one stands is where they cross.
    //
    // She lives on it (Docs/Bosses.md). Between one peg and the next a strand lies along the ground, and whoever steps on
    // one sets it humming: on a beat named glide she slides down the web from peg to peg, by the way that passes nearest the
    // one she is at, or straight to where a strand has just hummed. A beat named swing has her hang from the roof and go
    // through that one like a pendulum, each time less far past, and one named dew falls where she turns. A beat named
    // crash she comes down on herself. A beat named cell goes round the web, eight ways and three deep, a third of it at a
    // time: where it has just shaken is the last to shake again. And on one peg of a whole web hangs a cocoon that the
    // threads are tied to: that peg stays till it is broken, and then every thread there is comes loose.
    public sealed partial class World
    {
        // Pegs at once, how long one holds, and how near an old one makes way for the new.
        public const int MostPegs = 6;
        public const float PegSeconds = 14;
        const float PegApart = 1.4f;
        // Threads she mends her web up to, and how near a peg must stand to do for the one she would drive.
        const int Mended = 4;
        const float MendApart = 5f;

        // How near a strand one steps on it, and how long she knows of it.
        public const float StrandReach = 0.5f, HumSeconds = 3;
        // How much of the end of a mark's time she is on her way down it; how near a peg she counts as being at it.
        public const float GlideSeconds = 0.32f, SwingSeconds = 0.45f;
        const float AtPeg = 2.5f;
        // The web's cells: ways round, bands deep, and how many lots they shake in.
        public const int WebWays = 8, WebBands = 3, WebLots = 3;
        // Pegs that make a web to hang a cocoon on, and how long till she spins another.
        public const int CocoonPegs = 4;
        public const float CocoonAgain = 15, CocoonRadius = 0.6f;

        internal sealed class SilkPeg
        {
            public int X, Y;
            public long Since;
            // The mark under which it goes.
            public int Going;
            public Vec2 At => TileMap.Center(X, Y);
        }

        // Whoever a thread from here runs to: the nearest to it (the screen asks the same of what it is shown).
        public static int ThreadEnd(Vec2 peg, IReadOnlyList<Vec2> people)
        {
            int nearest = -1;
            for (int i = 0; i < people.Count; i++)
                if (nearest < 0 || Vec2.Distance(people[i], peg) < Vec2.Distance(people[nearest], peg) - 0.001f) nearest = i;
            return nearest;
        }

        // The strands along the ground: from each peg to the next, all the way round (the screen draws the same).
        public static List<(Vec2 From, Vec2 To)> SilkStrands(IReadOnlyList<Vec2> pegs)
        {
            var strands = new List<(Vec2, Vec2)>();
            if (pegs.Count < 2) return strands;
            var round = RoundTheWeb(pegs);
            for (int i = 0; i < (round.Count == 2 ? 1 : round.Count); i++) strands.Add((round[i], round[(i + 1) % round.Count]));
            return strands;
        }

        static List<Vec2> RoundTheWeb(IReadOnlyList<Vec2> pegs)
        {
            var middle = pegs.Aggregate(Vec2.Zero, (sum, p) => sum + p) / pegs.Count;
            return pegs.OrderBy(p => (p - middle).Angle).ToList();
        }

        // The spot on a strand nearest to someone.
        public static Vec2 OnStrand(Vec2 from, Vec2 to, Vec2 at)
        {
            var way = to - from;
            float share = way.LengthSquared < 1e-4f ? 0 : Math.Clamp(Vec2.Dot(at - from, way) / way.LengthSquared, 0, 1);
            return from + way * share;
        }

        internal sealed class SilkThreads : BossDevice
        {
            // Where a strand was last stepped on, and till when she knows of it.
            Vec2 _hum;
            long _humUntil;
            // Which way the web lies for this attack, by where the one she is at stood when it began to shake.
            float? _lie;
            // Where she turns at the end of the swing she is on.
            Vec2 _turn;
            BossProp _cocoon;
            SilkPeg _held;
            long _spins;

            public BossProp Cocoon => _cocoon;
            public Vec2? Hum => World.Tick < _humUntil ? _hum : (Vec2?)null;

            public readonly List<SilkPeg> Pegs = new List<SilkPeg>();
            bool _stale;
            BeatScore _score;

            static bool Is(BossBeat beat, string kind) => beat.Id.StartsWith(kind, StringComparison.Ordinal);

            // The net laid with a drop is not what she is at: the beats that go on are the drop's.
            public override void Begins(BossAttack attack)
            {
                if (_score != null && Boss.Attack == _score.Attack && attack.Base != _score.Attack.Base) Boss.Score = _score;
                _score = Boss.Score;
                _lie = null;
                _turn = Boss.Position;
            }

            public override IReadOnlyList<DeviceSpot> Spots(BossBeat beat, int run, Player target)
            {
                var spots = new List<DeviceSpot>();
                var pegs = Pegs.Where(p => p.Going == 0).ToList();
                if (Is(beat, "mend"))
                {
                    // Those that stand are lashed down anew: none is to come loose under what follows.
                    foreach (var peg in pegs) peg.Since = World.Tick;
                    // Round the middle of the room, none of them straight behind or before the one she is at.
                    float first = Way(Boss.Home, target.Position).Angle + MathF.PI / Mended;
                    for (int i = 0; i < Mended && pegs.Count + spots.Count < Mended; i++)
                    {
                        var way = Vec2.FromAngle(first + i * 2 * MathF.PI / Mended);
                        if (pegs.All(p => Vec2.Distance(p.At, Boss.Home + way * beat.Out) > MendApart)) spots.Add(new DeviceSpot(Boss.Home, way));
                    }
                    return spots;
                }
                if (Is(beat, "glide")) return Glide(pegs, target);
                if (Is(beat, "swing")) return Swing(beat, run, target);
                if (Is(beat, "dew")) return new[] { new DeviceSpot(_turn, Way(_turn, target.Position)) };
                if (Is(beat, "cell")) return pegs.Count < 3 ? spots : Cells(beat, run, target);
                if (Is(beat, "knot") || Is(beat, "swell")) return pegs.Select(p => new DeviceSpot(p.At, Way(p.At, Boss.Home))).ToList();
                bool lace = Is(beat, "lace");
                if (lace || Is(beat, "weave"))
                {
                    // Of fewer than four none is over against another that is not next to it.
                    if (pegs.Count < (lace ? 4 : 2)) return spots;
                    var middle = pegs.Aggregate(Vec2.Zero, (sum, p) => sum + p.At) / pegs.Count;
                    var round = pegs.OrderBy(p => (p.At - middle).Angle).ToList();
                    // Two over against each other have one line between them, not one each way.
                    int on = lace ? round.Count / 2 : 1;
                    for (int i = 0; i < (on * 2 == round.Count ? on : round.Count); i++)
                    {
                        Vec2 from = round[i].At, to = round[(i + on) % round.Count].At;
                        var way = Way(from, to);
                        float back = ToWall(Boss, from, way * -1, beat.Size);
                        spots.Add(new DeviceSpot(from - way * back, way, back + ToWall(Boss, from, way, beat.Size)));
                    }
                    return spots;
                }
                var people = World.Fighters(Boss).Select(p => p.Position).ToList();
                if (people.Count == 0) return spots;
                foreach (var peg in pegs)
                {
                    var end = people[ThreadEnd(peg.At, people)];
                    var way = Way(peg.At, end);
                    if (Is(beat, "reel"))
                    {
                        spots.Add(new DeviceSpot(peg.At + (end - peg.At) * ((run + 1f) / Math.Max(1, beat.Again)), way));
                        continue;
                    }
                    if (Is(beat, "sway"))
                    {
                        float inner = Math.Max(0.5f, Vec2.Distance(peg.At, end) - beat.Size / 2);
                        spots.Add(new DeviceSpot(peg.At, way, inner + beat.Size, inner));
                        continue;
                    }
                    spots.Add(new DeviceSpot(peg.At, way, ToWall(Boss, peg.At, way, beat.Size)));
                }
                return spots;
            }

            // Where she will be when what she is on is over.
            Vec2 Next => Boss.Rides.Count > 0 ? Boss.Rides[Boss.Rides.Count - 1].To : Boss.Position;

            IReadOnlyList<DeviceSpot> Glide(List<SilkPeg> pegs, Player target)
            {
                var from = Next;
                Vec2 to;
                if (Hum is Vec2 hum && Vec2.Distance(from, hum) > AtPeg)
                {
                    // Once felt, once answered.
                    to = hum + Way(from, hum) * Boss.Definition.Radius;
                    _humUntil = 0;
                }
                else
                {
                    var ends = pegs.Where(p => Vec2.Distance(p.At, from) > AtPeg).Select(p => p.At).ToList();
                    if (ends.Count == 0) return Array.Empty<DeviceSpot>();
                    to = ends.OrderBy(p => Vec2.Distance(OnStrand(from, p, target.Position), target.Position)).ThenByDescending(p => Vec2.Distance(from, p)).First();
                }
                to = Boss.Arena.Keep(to, Boss.Definition.Radius);
                return new[] { new DeviceSpot(from, Way(from, to), Math.Max(2, Vec2.Distance(from, to))) };
            }

            // Through whoever she hangs over and as far past as the sheet's gap has it, less each time.
            IReadOnlyList<DeviceSpot> Swing(BossBeat beat, int run, Player target)
            {
                var from = Next;
                var way = Way(from, target.Position);
                _turn = Boss.Arena.Keep(target.Position + way * beat.Gap * (1 - run / (beat.Again + 1f)), Boss.Definition.Radius);
                return new[] { new DeviceSpot(from, Way(from, _turn), Math.Max(2, Vec2.Distance(from, _turn))) };
            }

            // One lot of the web's cells, each a piece of the thread across between two spokes: the lot she shakes first has
            // the one she is at in it, and the next is one way round and one band in.
            IReadOnlyList<DeviceSpot> Cells(BossBeat beat, int run, Player target)
            {
                var off = target.Position - Boss.Home;
                _lie ??= off.Length > 0.3f ? off.Angle : 0;
                float deep = beat.Width;
                int back = beat.Id.EndsWith("back", StringComparison.Ordinal) ? -1 : 1;
                int stood = Math.Min(WebBands - 1, (int)(off.Length / deep));
                if (run == 0) _stood = stood;
                var spots = new List<DeviceSpot>();
                for (int i = 0; i < WebWays; i++)
                    for (int band = 0; band < WebBands; band++)
                    {
                        // Counted from the way it began, both ways alike, so that it meets on the far side.
                        int round = Math.Min(i, WebWays - i);
                        if (((round + (band - _stood) * back - run) % WebLots + WebLots) % WebLots != 0) continue;
                        var spoke = Vec2.FromAngle(_lie.Value + i * 2 * MathF.PI / WebWays);
                        float middle = (band + 0.5f) * deep, across = 2 * (middle + deep / 4) * MathF.Tan(MathF.PI / WebWays);
                        var at = Boss.Home + spoke * middle;
                        if (!Boss.Arena.Holds(at, 0)) continue;
                        var way = new Vec2(-spoke.Y, spoke.X);
                        spots.Add(new DeviceSpot(at - way * (across / 2), way, across));
                    }
                return spots;
            }

            int _stood;

            Vec2 Way(Vec2 from, Vec2 to)
            {
                var way = to - from;
                return way.Length > 0.3f ? way.Normalized : Boss.Facing;
            }

            public override void Laid(Hazard hazard, BossBeat beat, int run)
            {
                if (Is(beat, "glide") || Is(beat, "swing")) Go(hazard.Position + hazard.Direction * hazard.Size, hazard.ResolveTick, Is(beat, "glide") ? GlideSeconds : SwingSeconds);
                if (beat.Id == "crash") Go(Boss.Arena.Keep(hazard.Position, Boss.Definition.Radius), hazard.ResolveTick, GlideSeconds);
                if (!Is(beat, "snap") && !Is(beat, "knot")) return;
                foreach (var peg in Pegs)
                    if (peg != _held && peg.Going == 0 && OnThread(hazard, beat, peg.At)) { peg.Going = hazard.Id; return; }
            }

            void Go(Vec2 to, long lands, float seconds) =>
                Boss.Rides.Add(new TwinRide { From = Next, To = to, Starts = lands - Ticks(seconds), Lands = lands });

            // Its own thread's, though two are drawn side by side from it.
            static bool OnThread(Hazard hazard, BossBeat beat, Vec2 peg) => Vec2.Distance(hazard.Position, peg) < 0.1f + MathF.Abs(beat.Out) + beat.Gap * (beat.Count - 1) / 2f;

            public override void Landed(Hazard hazard, BossBeat beat, int run)
            {
                if (Is(beat, "snap") || Is(beat, "knot"))
                {
                    _stale |= Pegs.RemoveAll(p => p.Going == hazard.Id) > 0;
                    return;
                }
                if (!Is(beat, "pin") && !Is(beat, "mend")) return;
                var floor = World.FloorOf(Boss);
                // One that comes down past the edge catches the ground nearest it.
                var at = hazard.Position;
                for (int i = 0; i < 24 && !floor.Holds((int)MathF.Floor(at.X), (int)MathF.Floor(at.Y)); i++) at += (Boss.Home - at).ClampLength(0.5f);
                int x = (int)MathF.Floor(at.X), y = (int)MathF.Floor(at.Y);
                if (!floor.Holds(x, y)) return;
                if (_held != null && Vec2.Distance(_held.At, TileMap.Center(x, y)) < PegApart) return;
                Pegs.RemoveAll(p => p.Going == 0 && Vec2.Distance(p.At, TileMap.Center(x, y)) < PegApart);
                while (Pegs.Count >= MostPegs) Pegs.Remove(Pegs.First(p => p != _held));
                Pegs.Add(new SilkPeg { X = x, Y = y, Since = World.Tick });
                _stale = true;
            }

            public override void Work(List<Player> fighters)
            {
                World.Ride(Boss);
                Feel(fighters);
                Spin();
                _stale |= Pegs.RemoveAll(p => p != _held && World.Tick - p.Since > Ticks(PegSeconds)) > 0;
                if (!_stale) return;
                _stale = false;
                var floor = World.FloorOf(Boss);
                foreach (var (x, y) in floor.Within(_ => true)) floor.Set(x, y, Pegs.Any(p => p.X == x && p.Y == y) ? BossFloor.Silk : BossFloor.Clean);
            }

            // Whoever is on a strand sets it humming.
            void Feel(List<Player> fighters)
            {
                foreach (var (from, to) in SilkStrands(Pegs.Select(p => p.At).ToList()))
                    foreach (var player in fighters)
                    {
                        var on = OnStrand(from, to, player.Position);
                        if (Vec2.Distance(on, player.Position) > StrandReach) continue;
                        _hum = on;
                        _humUntil = World.Tick + Ticks(HumSeconds);
                    }
            }

            // The cocoon the web hangs by: spun on the peg farthest from her once there is a web, and broken it lets all go.
            void Spin()
            {
                if (_cocoon != null)
                {
                    if (World._props.Contains(_cocoon)) return;
                    _cocoon = null;
                    _held = null;
                    _spins = World.Tick + Ticks(CocoonAgain);
                    Pegs.Clear();
                    _stale = true;
                    _humUntil = 0;
                    World._hazards.RemoveAll(h => h.Source == Boss.Id && h.ResolveTick > World.Tick && Boss.Attack?.BeatAt(h.Beat) is BossBeat beat && beat.From == BeatFrom.Device && !Is(beat, "swing") && !Is(beat, "dew") && !Is(beat, "glide"));
                    return;
                }
                if (World.Tick < _spins || Pegs.Count(p => p.Going == 0) < CocoonPegs) return;
                _held = Pegs.Where(p => p.Going == 0).OrderByDescending(p => Vec2.Distance(p.At, Boss.Position)).First();
                _cocoon = new BossProp(World._nextId++, Boss.Id, PropKind.Egg, _held.At, CocoonRadius, World.PropHealthFor(Boss, PropKind.Egg));
                World._props.Add(_cocoon);
            }

            public override void Forget()
            {
                if (_cocoon != null) World._props.Remove(_cocoon);
                _cocoon = null;
                _held = null;
                _spins = 0;
                _humUntil = 0;
                _lie = null;
                Pegs.Clear();
                _score = null;
                _stale = false;
            }
        }
    }
}
