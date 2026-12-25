using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The cave warden's pillars (Docs/Bosses.md, 동굴 수호자). It breaks nothing: it sets pillars of the old temple up and
    // pushes them over. One rises where its fists come down (a beat named rise) and stands until something topples it; it
    // falls no farther than it is tall, and there it stays (World.CaveWarden.Lying.cs), to be stood on when the floor
    // shakes and to be got off when the warden takes hold of it again. So the one rule of the fight: behind the pillar as
    // it falls, up on it when it has.
    //
    // What follows an underscore in a name keeps the pillars of a blow apart: fall_b topples those of rise_b.
    //   Standing ones:
    //   fall   all at once, each the way it was raised, and with no underscore whatever else stands, away from the boss
    //   one    the same, one by one in the order they rose
    //   next   one by one, each onto the next, the last on as the line was turning
    //   pair   the two that rose together onto each other, a pair at a time as the beat comes again
    //   you    one by one, each at whoever it is after
    //   onto   all at once, each across the middle of the one lying nearest
    //   butt   the foot of every one that has fallen since the last of these, the other way
    //   Lying ones (with no underscore every one that lies there, whichever blow it is from):
    //   roll   the warden puts its shoulder to them and they roll on, at whoever it is after; rollback: they come back;
    //          rollin: in on the middle
    //   drag   it hauls them in to its feet
    //   flip   over once more, head over foot
    //   swing  round about its foot, a quarter turn, one after another and round again
    //   The floor shaking, from wherever the sheet says:
    //   stomp  not felt up on a fallen pillar; shatter: nor this, but it breaks them all
    public sealed partial class World
    {
        // How long one stands if nothing topples it, and how near its boss and the wall one may be.
        public const float WardenPillarSeconds = 12;
        const float PillarFromBoss = 2.3f, PillarFromWall = 1.1f;

        internal sealed partial class WardenPillars : BossDevice
        {
            sealed class Column
            {
                public Vec2 At, Way;
                public string Set = "";
                // The pillar itself, once it stands.
                public int Pillar;
                public bool Stands, Fell;
            }

            // Those of this blow in the order they rose; under which mark each is still to rise, and to fall.
            readonly List<Column> _columns = new List<Column>();
            readonly Dictionary<int, Column> _rising = new Dictionary<int, Column>();
            readonly Dictionary<int, Column> _leaning = new Dictionary<int, Column>();
            // What has fallen, for its foot: where from, which way, of which set.
            readonly List<(Vec2 At, Vec2 Way, string Set)> _feet = new List<(Vec2, Vec2, string)>();
            // What the marks now being laid are of, in their order.
            readonly Queue<Action<Hazard>> _asked = new Queue<Action<Hazard>>();

            // This blow takes the whole of the hall, about its middle.
            bool _hall;

            static bool Is(BossBeat beat, string name) => beat.Id.StartsWith(name, StringComparison.Ordinal);

            static string SetOf(BossBeat beat)
            {
                int at = beat.Id.IndexOf('_');
                return at < 0 ? "" : beat.Id.Substring(at + 1);
            }

            BossProp Prop(int id) => World._props.FirstOrDefault(p => p.Id == id);

            public override void Begins(BossAttack attack)
            {
                _columns.Clear();
                _feet.Clear();
                _hugs.Clear();
                _rooted = 0;
                foreach (var log in _logs) log.Hand = 0;
                // One raised about the middle of the hall takes the whole of it, and what lay there from before breaks: only
                // its own may be stood on.
                _hall = attack.Id == WardenTemple || attack.Beats.Any(b => b.From == BeatFrom.Middle && Is(b, "rise"));
                if (_hall) _breaks = true;
                BeginsUltimate();
            }

            // Still up, or about to be: one its boss has run through is gone.
            List<Column> Up(string set) => _columns.Where(c => !c.Fell && (set == "" || c.Set == set) && (!c.Stands || Prop(c.Pillar) != null)).ToList();

            public override IReadOnlyList<DeviceSpot> Spots(BossBeat beat, int run, Player target)
            {
                var spots = new List<DeviceSpot>();
                _asked.Clear();
                if (UltimateSpots(beat, run, target) is List<DeviceSpot> own) return own;
                string set = SetOf(beat);
                if (Is(beat, "butt"))
                {
                    foreach (var foot in _feet.Where(f => set == "" || f.Set == set)) spots.Add(new DeviceSpot(foot.At, foot.Way * -1));
                    _feet.RemoveAll(f => set == "" || f.Set == set);
                    return spots;
                }
                if (Lies(beat, run, set, target, spots)) return spots;
                var up = Up(set);
                void Add(Column column, Vec2 way)
                {
                    spots.Add(new DeviceSpot(column.At, way.LengthSquared > 0.01f ? way.Normalized : Boss.Facing));
                    bool first = spots.Count == 1;
                    _asked.Enqueue(hazard => Topple(column, hazard, first && (!Is(beat, "next") || run == 0 && !_hall)));
                }
                if (Is(beat, "fall"))
                {
                    foreach (var column in up) Add(column, column.Way);
                    if (set == "")
                        foreach (var prop in World.PropsOf(Boss, PropKind.Pillar).Where(p => _columns.All(c => c.Pillar != p.Id)).ToList())
                            Add(new Column { At = prop.Position, Way = prop.Position - Boss.Position, Pillar = prop.Id, Stands = true }, prop.Position - Boss.Position);
                    return spots;
                }
                if (Is(beat, "onto"))
                {
                    foreach (var column in up)
                    {
                        var under = _logs.Where(l => l.Set != column.Set).OrderBy(l => Vec2.Distance(l.At, column.At)).FirstOrDefault();
                        Add(column, under == null ? column.Way : under.At - column.At);
                    }
                    return spots;
                }
                var line = _columns.Where(c => set == "" || c.Set == set).ToList();
                if (Is(beat, "pair"))
                {
                    for (int i = 0; i < line.Count; i++)
                        if ((beat.Again == 1 || i / 2 == run) && up.Contains(line[i]) && (i ^ 1) < line.Count) Add(line[i], line[i ^ 1].At - line[i].At);
                    return spots;
                }
                if (Is(beat, "next") && Boss.Score != null && Boss.Score.Side < 0) line.Reverse();
                if (run >= line.Count || !up.Contains(line[run])) return spots;
                var it = line[run];
                if (Is(beat, "you")) Add(it, target.Position - it.At);
                else if (!Is(beat, "next") || line.Count < 2) Add(it, it.Way);
                else if (run + 1 < line.Count) Add(it, line[run + 1].At - it.At);
                else
                {
                    var last = it.At - line[run - 1].At;
                    float turn = run > 1 ? last.Angle - (line[run - 1].At - line[run - 2].At).Angle : 0;
                    Add(it, Vec2.FromAngle(last.Angle + turn));
                }
                return spots;
            }

            void Topple(Column column, Hazard hazard, bool hugged)
            {
                column.Fell = true;
                _leaning[hazard.Id] = column;
                _feet.Add((column.At, hazard.Direction, column.Set));
                float length = Room(column.At, hazard.Direction);
                var middle = column.At + hazard.Direction * (length / 2);
                _logs.Add(new Log { At = middle, Way = hazard.Direction, FromAt = middle, FromWay = hazard.Direction, Length = length, Set = column.Set, Falls = hazard.Id });
                if (hugged) Hug(() => column.At, hazard.Direction, hazard.ResolveTick);
            }

            public override void Laid(Hazard hazard, BossBeat beat, int run)
            {
                if (Is(beat, "stomp") || Is(beat, "shatter"))
                {
                    hazard.SparesLying = true;
                    if (Is(beat, "shatter")) _shatters.Add(hazard.Id);
                    // Back in the middle of its hall to bring its fists down there.
                    if (beat.From == BeatFrom.Middle || Temple || Core) _hugs.Add((() => Boss.Home, Vec2.Zero, hazard.ResolveTick));
                }
                if (Is(beat, "rise"))
                {
                    hazard.Position = Stand(hazard.Position);
                    var column = new Column { At = hazard.Position, Way = hazard.Direction, Set = SetOf(beat) };
                    _columns.Add(column);
                    _rising[hazard.Id] = column;
                }
                else if (beat.From == BeatFrom.Boss) _rooted = Math.Max(_rooted, hazard.ResolveTick);
                if (beat.From == BeatFrom.Device && !Is(beat, "rise") && _asked.Count > 0) _asked.Dequeue()(hazard);
            }

            // On the floor, and clear of its boss.
            Vec2 Stand(Vec2 at)
            {
                var off = at - Boss.Position;
                if (off.Length < PillarFromBoss) at = Boss.Position + (off.Length > 0.05f ? off.Normalized : Boss.Facing) * PillarFromBoss;
                var from = at - Boss.Home;
                float most = Boss.ArenaRadius - PillarFromWall;
                return from.Length > most ? Boss.Home + from.Normalized * most : at;
            }

            public override void Landed(Hazard hazard, BossBeat beat, int run)
            {
                Crush(hazard);
                if (UltimateLanded(hazard, beat)) return;
                if (Is(beat, "shatter")) _breaks = true;
                if (_rising.TryGetValue(hazard.Id, out var column))
                {
                    _rising.Remove(hazard.Id);
                    var mine = World.PropsOf(Boss, PropKind.Pillar).ToList();
                    // No two in one place, and never more than may stand: the oldest goes.
                    foreach (var old in mine.Where(p => Vec2.Distance(p.Position, column.At) < p.Radius * 2)) World._props.Remove(old);
                    if (mine.Count >= BossTerrainSheet.MaxProps) World._props.Remove(mine.FirstOrDefault(p => _columns.All(c => c.Pillar != p.Id)) ?? mine[0]);
                    column.Pillar = World._nextId++;
                    column.Stands = true;
                    World._props.Add(new BossProp(column.Pillar, Boss.Id, PropKind.Pillar, column.At, PropRadius(PropKind.Pillar), 0, World.Tick + Ticks(WardenPillarSeconds)));
                }
                else if (_leaning.TryGetValue(hazard.Id, out var falls))
                {
                    _leaning.Remove(hazard.Id);
                    World._props.RemoveAll(p => p.Id == falls.Pillar);
                    LieDown(hazard.Id);
                }
                else Arrive(hazard.Id);
            }

            public override void Work(List<Player> fighters)
            {
                if (_rising.Count + _leaning.Count > 0)
                    foreach (int id in _rising.Keys.Concat(_leaning.Keys).Where(id => World._hazards.All(h => h.Id != id)).ToList())
                    {
                        _rising.Remove(id);
                        _leaning.Remove(id);
                    }
                WorkLying();
                WorkUltimate(fighters);
                Push();
            }

            public override void Forget()
            {
                _columns.Clear();
                _rising.Clear();
                _leaning.Clear();
                _feet.Clear();
                _asked.Clear();
                DropKey();
                _under = null;
                ForgetLying();
            }
        }
    }
}
