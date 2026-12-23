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
    // that one stands, so there it is nearer or farther that saves one, not aside. One named rush is a
    // lump of the silk run down the thread, a stretch of it (the sheet's size) farther each time, past whoever is at the end
    // and on to the wall: each time the thread is where that one stands by then, so it is between the threads that one is
    // safe, and not for long. One named mend pegs down only what is wanting: with threads still about from the blow before
    // she uses those. So where one stood is where the threads come from, and where one stands is where they cross.
    public sealed partial class World
    {
        // Pegs at once, how long one holds, and how near an old one makes way for the new.
        public const int MostPegs = 6;
        public const float PegSeconds = 14;
        const float PegApart = 1.4f;
        // Threads she mends her web up to, and how near a peg must stand to do for the one she would drive.
        const int Mended = 4;
        const float MendApart = 5f;
        const float RushBehind = 0.6f;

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

        internal sealed class SilkThreads : BossDevice
        {
            public readonly List<SilkPeg> Pegs = new List<SilkPeg>();
            bool _stale;
            BeatScore _score;

            static bool Is(BossBeat beat, string kind) => beat.Id.StartsWith(kind, StringComparison.Ordinal);

            // The net laid with a drop is not what she is at: the beats that go on are the drop's.
            public override void Begins(BossAttack attack)
            {
                if (_score != null && Boss.Attack == _score.Attack && attack.Base != _score.Attack.Base) Boss.Score = _score;
                _score = Boss.Score;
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
                    if (Is(beat, "rush"))
                    {
                        // A little of the stretch before is in it, so that nothing is left between the two.
                        float gone = Math.Max(0, beat.Size * run - RushBehind), left = OverRock(peg.At, way, beat.Size * (run + 1)) - gone;
                        if (left > 1) spots.Add(new DeviceSpot(peg.At + way * gone, way, left));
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

            // A thread hangs over what rock stands in the room, and what runs on it with it: only the last of the ground ends it.
            float OverRock(Vec2 at, Vec2 way, float most)
            {
                float far = 0;
                for (float along = 0.5f; along <= most; along += 0.5f)
                    if (Boss.Arena.Holds(at + way * along, -Boss.Definition.Radius)) far = along;
                return far;
            }

            Vec2 Way(Vec2 from, Vec2 to)
            {
                var way = to - from;
                return way.Length > 0.3f ? way.Normalized : Boss.Facing;
            }

            public override void Laid(Hazard hazard, BossBeat beat, int run)
            {
                if (!Is(beat, "snap") && !Is(beat, "knot")) return;
                foreach (var peg in Pegs)
                    if (peg.Going == 0 && OnThread(hazard, beat, peg.At)) { peg.Going = hazard.Id; return; }
            }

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
                Pegs.RemoveAll(p => p.Going == 0 && Vec2.Distance(p.At, TileMap.Center(x, y)) < PegApart);
                while (Pegs.Count >= MostPegs) Pegs.RemoveAt(0);
                Pegs.Add(new SilkPeg { X = x, Y = y, Since = World.Tick });
                _stale = true;
            }

            public override void Work(List<Player> fighters)
            {
                _stale |= Pegs.RemoveAll(p => World.Tick - p.Since > Ticks(PegSeconds)) > 0;
                if (!_stale) return;
                _stale = false;
                var floor = World.FloorOf(Boss);
                foreach (var (x, y) in floor.Within(_ => true)) floor.Set(x, y, Pegs.Any(p => p.X == x && p.Y == y) ? BossFloor.Silk : BossFloor.Clean);
            }

            public override void Forget()
            {
                Pegs.Clear();
                _score = null;
                _stale = false;
            }
        }
    }
}
