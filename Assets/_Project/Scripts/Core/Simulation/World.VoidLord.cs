using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The void lord between his paired doors (Docs/BossPersonality.md 1). He never walks: he hangs half out of a door, goes
    // into it, and it is the pair of that door that strikes and that he comes out of. The doors stand in pairs, one pair
    // at first and two from his second phase, never one across the middle from the other, and move as each attack begins.
    // Everything of his is cut by a door's frame, straight-edged and starting on its sill, so behind the door it comes
    // from there is always room. What a beat's name says: in is the floor before the door he goes into, and out comes from
    // that door's pair; both and all come out of a pair and of every door at once; road runs between a pair, and fold is
    // the floor on both sides of it, shut on it; hoop is a frame tumbling from one door over whoever he is after into the
    // other; drink is the whole altar gone but a square round the door he is in, and spit the square it is thrown back
    // through; behind is a door come round to their back; trail is the way they walked themselves, taken back into a door
    // from where they stand to where they came from, and retrace the same way out again. A figure at the end of a name
    // (in2, out2) takes the next way through: the other pair, or the same one the other way.
    public sealed partial class World
    {
        internal sealed class VoidDoors : BossDevice
        {
            // Round the middle from the way to whoever he is after, in degrees to one side, and how far out in tiles (in the
            // open between the altar's ring of rock and its outer walls): a pair is the door by that player and the one he
            // throws into.
            static readonly (float Turn, float Reach)[] Stands = { (48, 7.4f), (152, 8.6f), (-58, 8.3f), (-128, 7f) };
            const float Sway = 12;
            // A mark starts this much inside its door, so that the door itself is in it and what is behind is not.
            const float Sill = 0.4f;

            // A door he sends into stays lit this long after it has gone in: until it has come out of the other.
            const float Glows = 0.5f;

            // How fast a door that drinks drags, in tiles a second, and from how far: the whole altar, less than a walk.
            const float Drags = 2.4f, DragsFrom = 40;

            // How far before its door's middle he hangs out of it.
            const float Leans = 0.5f;

            // How far behind them the door that comes round to their back stands, and how far out it may.
            const float Back = 3.4f, BackReach = 9.5f;

            // What he takes back of the way they walked: kept this long, a place every so many seconds, and played in
            // stretches at least this long in tiles, of which there are no more than so many.
            const float Remembers = 8, EveryStep = 0.2f, Stretch = 2.6f;
            const int MostStretches = 4;

            readonly Dictionary<int, List<(long Tick, Vec2 At)>> _walked = new Dictionary<int, List<(long, Vec2)>>();
            readonly List<Vec2> _trail = new List<Vec2>();
            // Where a beat of many runs set out from, so that it goes on straight.
            readonly Dictionary<string, List<DeviceSpot>> _set = new Dictionary<string, List<DeviceSpot>>();

            int _first;
            long _dark;
            bool _moved;
            // Whether he has gone through with the attack he is at.
            bool _through;
            // Whether he has come out to rest after it.
            bool _rests;

            // The boss's doors in their pairs: 0 with 1, 2 with 3.
            List<BossProp> Doors => World.PropsOf(Boss, PropKind.Gate).OrderBy(p => p.Id).ToList();

            public static int Wanted(int phase) => phase >= 2 ? 4 : 2;

            public override void Begins(BossAttack attack)
            {
                _set.Clear();
                _through = false;
                _rests = false;
                var target = World._players.FirstOrDefault(p => p.Id == Boss.TargetId);
                // What follows on another attack comes through the doors that one used.
                if (attack.Weight > 0 || !_moved) Set((target?.Position ?? Boss.Position + Boss.Facing * 4) - Boss.Home);
                Slip(Way(Doors, 0).In, target);
                if (attack.Shape != AttackShape.Rewind) return;
                // It is their own steps that come back, not his blows.
                Boss.Echoes.Clear();
                Trace(target, attack.Spread);
            }

            public override void Work(List<Player> fighters)
            {
                // A phase of the sheet's puts its doors evenly round the middle: they are put right at once.
                if (_moved && World.PropsOf(Boss, PropKind.Gate).Count() != Wanted(Boss.Phase)) Set(Boss.Facing);
                if (Boss.Score == null || World.Tick >= _dark) foreach (var door in World.PropsOf(Boss, PropKind.Gate)) door.Lit = false;
                if (!_rests && Boss.State == BossState.Recover && Boss.Score != null && World.Tick >= Boss.Score.Ends) Rest(fighters);
                if (World.Tick % Ticks(EveryStep) != 0) return;
                foreach (var player in fighters)
                {
                    if (!_walked.TryGetValue(player.Id, out var steps)) _walked[player.Id] = steps = new List<(long, Vec2)>();
                    steps.Add((World.Tick, player.Position));
                    steps.RemoveAll(s => World.Tick - s.Tick > Ticks(Remembers));
                }
            }

            // Done, he comes out to rest at the door nearest whoever he was after: the time to strike him.
            void Rest(List<Player> fighters)
            {
                _rests = true;
                var target = fighters.FirstOrDefault(p => p.Id == Boss.TargetId);
                var doors = Doors;
                if (target == null || doors.Count == 0) return;
                var door = doors.OrderBy(d => (d.Position - target.Position).LengthSquared).ThenBy(d => d.Id).First();
                if ((Boss.Position - door.Position).Length > Leans + 0.1f) Slip(door, target);
            }

            // Out of a door, half of him, turned to whoever he is after.
            void Slip(BossProp door, Player target)
            {
                var to = (target?.Position ?? Boss.Home) - door.Position;
                var way = to.Length > 1.2f ? to.Normalized : (Boss.Home - door.Position).Normalized;
                Boss.Position = door.Position + way * Leans;
                Boss.LastPosition = Boss.Position;
                Boss.Facing = way;
            }

            // Gone in at the one, he is out of its pair as what he did strikes: with the first of every attack, and with each
            // of a blink. For the rest only his hands go in. Where he drinks he stays for it, and so he does for their steps.
            public override void Landed(Hazard hazard, BossBeat beat, int run)
            {
                var (name, step) = Read(beat, run);
                if (hazard.Order > 0) return;
                var target = World._players.FirstOrDefault(p => p.Id == Boss.TargetId);
                var doors = Doors;
                if (doors.Count < 2) return;
                bool first = !_through && name != "drink" && Boss.Attack?.Shape != AttackShape.Rewind;
                _through = true;
                if (name == "behind" || name == "road" && Hops) Slip(Way(doors, step).Out, target);
                else if (first) Slip(Way(doors, 0).Out, target);
                // The altar comes back out with him.
                else if (name == "spit") Slip(Way(doors, step).In, target);
            }

            bool Hops => Boss.Attack?.Id == "blink";

            // The way they came, from where they stand back to where they were, and on into the door he is in.
            void Trace(Player target, float seconds)
            {
                _trail.Clear();
                if (target == null) return;
                _trail.Add(target.Position);
                if (_walked.TryGetValue(target.Id, out var steps))
                    for (int i = steps.Count - 1; i >= 0 && World.Tick - steps[i].Tick <= Ticks(seconds) && _trail.Count < MostStretches; i--)
                        if ((steps[i].At - _trail[_trail.Count - 1]).Length >= Stretch) _trail.Add(steps[i].At);
                _trail.Add(Way(Doors, 0).In.Position);
            }

            // A beat's name without the way through at its end, and which way through that is.
            static (string Name, int Step) Read(BossBeat beat, int run)
            {
                string name = beat.Id;
                // The runs of these are places along one way, not ways through.
                int step = name.StartsWith("hoop") || name.StartsWith("star") || name.StartsWith("trail") || name.StartsWith("retrace") ? 0 : run;
                if (!char.IsDigit(name[name.Length - 1])) return (name, step);
                return (name.Substring(0, name.Length - 1), step + name[name.Length - 1] - '1');
            }

            void Set(Vec2 toward)
            {
                var doors = Doors;
                int wanted = Wanted(Boss.Phase);
                var roll = new GameRandom(World._forageSeed + (ulong)World.Tick, stream: 9800 + (ulong)Boss.Id);
                float way = (toward.LengthSquared > 0.25f ? toward : Boss.Facing).Angle * 180 / MathF.PI;
                int side = roll.NextFloat() < 0.5f ? -1 : 1;
                for (int i = 0; i < wanted; i++)
                {
                    float turn = way + side * Stands[i].Turn + (roll.NextFloat() * 2 - 1) * Sway;
                    var at = Collision.Resolve(World.Map, Boss.Home + Vec2.FromAngle(turn * MathF.PI / 180) * Stands[i].Reach, GateRadius);
                    if (i < doors.Count) doors[i].Position = at;
                    else World._props.Add(new BossProp(World._nextId++, Boss.Id, PropKind.Gate, at, GateRadius, 0));
                }
                foreach (var extra in doors.Skip(wanted)) World._props.Remove(extra);
                _first = wanted > 2 && roll.NextFloat() < 0.5f ? 1 : 0;
                _moved = true;
            }

            // The door a step goes in at and the one it comes out of. The first way out is the one by the player.
            (BossProp In, BossProp Out) Way(List<BossProp> doors, int step)
            {
                int pairs = doors.Count / 2;
                int pair = (_first + step) % pairs;
                bool back = step / pairs % 2 == 1;
                var near = doors[pair * 2];
                var far = doors[pair * 2 + 1];
                return back ? (near, far) : (far, near);
            }

            void Light(BossProp enter, BossBeat beat)
            {
                foreach (var door in Doors) door.Lit = door == enter;
                _dark = World.Tick + Ticks(beat.Tell + Glows);
            }

            public override IReadOnlyList<DeviceSpot> Spots(BossBeat beat, int run, Player target)
            {
                var doors = Doors;
                if (doors.Count < 2) return Array.Empty<DeviceSpot>();
                var (name, step) = Read(beat, run);
                var (enter, leave) = Way(doors, step);
                DeviceSpot From(BossProp door, float sill = Sill)
                {
                    var to = (beat.Aim == BeatAim.Facing ? Boss.Home : target.Position) - door.Position;
                    // On the sill itself there is no way to them: then it looks in over the floor.
                    var way = to.Length > 1.2f ? to.Normalized : (Boss.Home - door.Position).Normalized;
                    return new DeviceSpot(door.Position + way * sill, way);
                }
                switch (name)
                {
                    case "in":
                        Light(enter, beat);
                        return new[] { From(enter) };
                    case "out":
                        return new[] { From(leave) };
                    case "both":
                        return new[] { From(enter), From(leave) };
                    case "all":
                        return doors.Select(d => From(d)).ToList();
                    case "star":
                        // From every door, on along the way each set out.
                        if (run == 0 || !_set.ContainsKey(beat.Id)) _set[beat.Id] = doors.Select(d => From(d)).ToList();
                        return _set[beat.Id];
                    case "road":
                        Light(enter, beat);
                        // He runs it himself: in at the one it starts from.
                        if (Hops) Slip(enter, target);
                        return new[] { new DeviceSpot(enter.Position, (leave.Position - enter.Position).Normalized, Vec2.Distance(leave.Position, enter.Position)) };
                    case "fold":
                    {
                        // Gap is what is left between the two sides of it.
                        var along = (leave.Position - enter.Position).Normalized;
                        var aside = new Vec2(-along.Y, along.X) * ((beat.Size + beat.Width) / 2);
                        float length = Vec2.Distance(leave.Position, enter.Position);
                        return new[] { new DeviceSpot(enter.Position + aside, along, length), new DeviceSpot(enter.Position - aside, along, length) };
                    }
                    case "hoop":
                    {
                        // As far along as its runs: out of the one, past where they stand by now, into the other.
                        float along = run / (float)Math.Max(1, beat.Again - 1);
                        var by = target.Position;
                        var at = along < 0.5f ? enter.Position + (by - enter.Position) * (along * 2) : by + (leave.Position - by) * (along * 2 - 1);
                        var way = along < 0.5f ? by - enter.Position : leave.Position - by;
                        way = way.LengthSquared > 0.01f ? way.Normalized : Boss.Facing;
                        return new[] { new DeviceSpot(at - way * (beat.Size / 2), way) };
                    }
                    case "drink":
                    {
                        Light(enter, beat);
                        World.AddHazard(Boss, World.Cause(Boss, Boss.Attack), HazardShape.Pull, enter.Position, Boss.Facing, DragsFrom, Drags, 0, World.Tick + Ticks(beat.Tell));
                        // Four sides laid round a square, each past the corner of the one before it.
                        var spots = new List<DeviceSpot>();
                        float half = beat.Size / 2, turn = (Boss.Home - enter.Position).Angle;
                        for (int k = 0; k < 4; k++)
                        {
                            var way = Vec2.FromAngle(turn + k * MathF.PI / 2);
                            spots.Add(new DeviceSpot(enter.Position - way * half + new Vec2(-way.Y, way.X) * (half + beat.Width / 2), way, half + half + beat.Width));
                        }
                        return spots;
                    }
                    case "spit":
                    {
                        var way = (Boss.Home - enter.Position).Normalized;
                        return new[] { new DeviceSpot(enter.Position - way * (beat.Size / 2), way) };
                    }
                    case "behind":
                    {
                        var by = target.Position;
                        var past = by - Boss.Position;
                        var at = by + (past.Length > 0.5f ? past.Normalized : Boss.Facing) * Back - Boss.Home;
                        if (at.Length > BackReach) at = at.Normalized * BackReach;
                        leave.Position = Collision.Resolve(World.Map, Boss.Home + at, GateRadius);
                        return new[] { From(leave) };
                    }
                    case "trail":
                    case "retrace":
                    {
                        int stretches = _trail.Count - 1;
                        if (run >= stretches) return Array.Empty<DeviceSpot>();
                        int i = name == "trail" ? run : stretches - 1 - run;
                        var (from, to) = name == "trail" ? (_trail[i], _trail[i + 1]) : (_trail[i + 1], _trail[i]);
                        var way = to - from;
                        if (way.Length < 0.5f) return Array.Empty<DeviceSpot>();
                        // Past both ends by half its width, so that the corners are in it; never past the door.
                        float over = beat.Width / 2, before = name == "retrace" && run == 0 ? 0 : over, after = name == "trail" && run == stretches - 1 ? 0 : over;
                        return new[] { new DeviceSpot(from - way.Normalized * before, way.Normalized, way.Length + before + after) };
                    }
                    default:
                        throw new InvalidOperationException($"공허의 군주의 문은 '{beat.Id}'를 모릅니다.");
                }
            }

            public override void Forget()
            {
                _moved = false;
                _through = false;
                _rests = false;
                _walked.Clear();
                _trail.Clear();
                _set.Clear();
            }
        }
    }
}
