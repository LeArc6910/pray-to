using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The cave warden's pillars (Docs/Bosses.md, 동굴 수호자). Where its fists land a pillar of the old temple is driven up
    // (a beat named rise) and stands until something topples it: it falls its whole length one way, and a moment later its
    // foot kicks up the other way (butt), so that round behind it is only where to go first. Which way they go is the blow's
    // to say. What stands when a blow topples everything goes too, and one it charges into breaks and stuns it: a pillar
    // left up is the person's to use or to be caught by.
    //
    // What follows an underscore in a name keeps the pillars of a blow apart: fall_b topples those of rise_b.
    //   fall   all at once, each the way it was raised, and with no underscore whatever else stands, away from the boss
    //   one    the same, one by one in the order they rose
    //   next   one by one, each onto the next, the last on as the line was turning
    //   pair   all at once, the two that rose together onto each other
    //   you    one by one, each at whoever it is after
    //   butt   the foot of every one that has fallen since the last of these, the other way
    //   roll   the one that fell last, lying, rolls on side first
    public sealed partial class World
    {
        // How long one stands if nothing topples it, and how near its boss and the wall one may be.
        public const float WardenPillarSeconds = 12;
        const float PillarFromBoss = 2.3f, PillarFromWall = 1.1f;
        // How far a lying one rolls at a time.
        public const float PillarRoll = 3f;

        internal sealed class WardenPillars : BossDevice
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
            // The one lying: its middle, which way it lies and which way it rolls.
            Vec2 _lies, _along, _rolls;
            // The columns the marks now being laid are of.
            readonly List<Column> _asked = new List<Column>();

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
            }

            // Still up, or about to be: one its boss has run through is gone.
            List<Column> Up(string set) => _columns.Where(c => !c.Fell && (set == "" || c.Set == set) && (!c.Stands || Prop(c.Pillar) != null)).ToList();

            public override IReadOnlyList<DeviceSpot> Spots(BossBeat beat, int run, Player target)
            {
                var spots = new List<DeviceSpot>();
                _asked.Clear();
                string set = SetOf(beat);
                if (Is(beat, "butt"))
                {
                    foreach (var foot in _feet.Where(f => set == "" || f.Set == set)) spots.Add(new DeviceSpot(foot.At, foot.Way * -1));
                    _feet.RemoveAll(f => set == "" || f.Set == set);
                    return spots;
                }
                if (Is(beat, "roll"))
                {
                    if (_along.LengthSquared < 0.5f) return spots;
                    // Turned about, it comes back.
                    int back = beat.Turn >= 180 ? -1 : 1;
                    _lies += _rolls * (PillarRoll * back);
                    spots.Add(new DeviceSpot(_lies - _along * (beat.Size / 2 * back), _along));
                    return spots;
                }
                var up = Up(set);
                void Add(Column column, Vec2 way)
                {
                    spots.Add(new DeviceSpot(column.At, way.LengthSquared > 0.01f ? way.Normalized : Boss.Facing));
                    _asked.Add(column);
                }
                if (Is(beat, "fall"))
                {
                    foreach (var column in up) Add(column, column.Way);
                    if (set == "")
                        foreach (var prop in World.PropsOf(Boss, PropKind.Pillar).Where(p => _columns.All(c => c.Pillar != p.Id)).ToList())
                            Add(new Column { At = prop.Position, Way = prop.Position - Boss.Position, Pillar = prop.Id, Stands = true }, prop.Position - Boss.Position);
                    return spots;
                }
                if (Is(beat, "pair"))
                {
                    var all = _columns.Where(c => set == "" || c.Set == set).ToList();
                    for (int i = 0; i < all.Count; i++)
                        if (up.Contains(all[i]) && (i ^ 1) < all.Count) Add(all[i], all[i ^ 1].At - all[i].At);
                    return spots;
                }
                var line = _columns.Where(c => set == "" || c.Set == set).ToList();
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

            public override void Laid(Hazard hazard, BossBeat beat, int run)
            {
                if (Is(beat, "rise"))
                {
                    hazard.Position = Stand(hazard.Position);
                    var column = new Column { At = hazard.Position, Way = hazard.Direction, Set = SetOf(beat) };
                    _columns.Add(column);
                    _rising[hazard.Id] = column;
                    return;
                }
                if (_asked.Count == 0 || beat.From != BeatFrom.Device) return;
                var falls = _asked[0];
                _asked.RemoveAt(0);
                falls.Fell = true;
                _leaning[hazard.Id] = falls;
                _feet.Add((falls.At, hazard.Direction, falls.Set));
                // One that stood there before this blow falls, but it is this blow's own that rolls.
                if (!_columns.Contains(falls)) return;
                _along = hazard.Direction;
                _lies = hazard.Position + hazard.Direction * (hazard.Size / 2);
                // Away from its boss, square to how it lies.
                _rolls = new Vec2(-_along.Y, _along.X);
                if (Vec2.Dot(_rolls, _lies - Boss.Position) < 0) _rolls *= -1;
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
                }
            }

            public override void Work(List<Player> fighters)
            {
                if (_rising.Count + _leaning.Count == 0) return;
                foreach (int id in _rising.Keys.Concat(_leaning.Keys).Where(id => World._hazards.All(h => h.Id != id)).ToList())
                {
                    _rising.Remove(id);
                    _leaning.Remove(id);
                }
            }

            public override void Forget()
            {
                _columns.Clear();
                _rising.Clear();
                _leaning.Clear();
                _feet.Clear();
                _asked.Clear();
                _along = Vec2.Zero;
            }
        }
    }
}
