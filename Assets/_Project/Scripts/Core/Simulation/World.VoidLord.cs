using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The void lord's paired doors (Docs/BossRemake.md 4). What he sends into one door comes out of its pair. The doors
    // stand in pairs, one pair at first and two from his second phase, never one across the middle from the other, and
    // move as each attack begins. A beat named in runs from him into a door; one named out comes from that door's pair,
    // and nothing ever comes out behind a door. A beat named both comes from the two of a pair at once, road runs between
    // them, and all comes from every door there is. A beat named drink is taken in by the door he sends into: it drags
    // everyone to itself while it burns, and only beside it is there floor to stand on; spit is thrown back out of that
    // same door. A hoop rolls out of one door, by way of whoever he is after, and into its pair. A figure at the end of a
    // name (in2, out2) takes the next way through: the other pair, or the same one the other way.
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

            int _first;
            long _dark;
            bool _moved;

            // The boss's doors in their pairs: 0 with 1, 2 with 3.
            List<BossProp> Doors => World.PropsOf(Boss, PropKind.Gate).OrderBy(p => p.Id).ToList();

            public static int Wanted(int phase) => phase >= 2 ? 4 : 2;

            public override void Begins(BossAttack attack)
            {
                // What follows on another attack comes through the doors that one used.
                if (attack.Weight <= 0 && _moved) return;
                var target = World._players.FirstOrDefault(p => p.Id == Boss.TargetId);
                Set((target?.Position ?? Boss.Position + Boss.Facing * 4) - Boss.Home);
            }

            public override void Work(List<Player> fighters)
            {
                // A phase of the sheet's puts its doors evenly round the middle: they are put right at once.
                if (_moved && World.PropsOf(Boss, PropKind.Gate).Count() != Wanted(Boss.Phase)) Set(Boss.Facing);
                if (Boss.Score == null || World.Tick >= _dark) foreach (var door in World.PropsOf(Boss, PropKind.Gate)) door.Lit = false;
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
                string name = beat.Id;
                // A hoop's runs are the places it rolls by, not ways through.
                int step = name.StartsWith("hoop") ? 0 : run;
                if (char.IsDigit(name[name.Length - 1]))
                {
                    step += name[name.Length - 1] - '1';
                    name = name.Substring(0, name.Length - 1);
                }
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
                    {
                        Light(enter, beat);
                        var to = enter.Position - Boss.Position;
                        return new[] { new DeviceSpot(Boss.Position, to.LengthSquared > 0.01f ? to.Normalized : Boss.Facing, Math.Max(1, to.Length)) };
                    }
                    case "drink":
                        Light(enter, beat);
                        World.AddHazard(Boss, World.Cause(Boss, Boss.Attack), HazardShape.Pull, enter.Position, Boss.Facing, DragsFrom, Drags, 0, World.Tick + Ticks(beat.Tell));
                        return new[] { From(enter, 0) };
                    case "spit":
                        return new[] { From(enter, 0) };
                    case "hoop":
                    {
                        // As far along as its runs: out of the one, past where they stand by now, into the other.
                        float along = run / (float)Math.Max(1, beat.Again - 1);
                        var by = target.Position;
                        var at = along < 0.5f ? enter.Position + (by - enter.Position) * (along * 2) : by + (leave.Position - by) * (along * 2 - 1);
                        var way = (along < 0.5f ? by - enter.Position : leave.Position - by);
                        return new[] { new DeviceSpot(at, way.LengthSquared > 0.01f ? way.Normalized : Boss.Facing) };
                    }
                    case "out":
                        return new[] { From(leave) };
                    case "both":
                        return new[] { From(enter), From(leave) };
                    case "road":
                    {
                        var to = leave.Position - enter.Position;
                        return new[] { new DeviceSpot(enter.Position, to.Normalized, to.Length) };
                    }
                    case "all":
                        return doors.Select(d => From(d)).ToList();
                    default:
                        throw new InvalidOperationException($"공허의 군주의 문은 '{beat.Id}'를 모릅니다.");
                }
            }

            public override void Forget() => _moved = false;
        }
    }
}
