using System;
using System.Collections.Generic;

namespace Game.Core
{
    // The antlion's running sand. It never leaves its pit: the floor does the moving. What it loosens does not strike
    // where it is first seen; the mark turns down the funnel about the pit while it is up, all of it one way round, and
    // strikes where it has come to. So a place is read not by where a mark lies but by which way it turns, and the way
    // out is up the slope against it, through where it has been. A beat is put where it will strike, and begins further
    // up and further back round. Beats are named by what the sand does:
    //   heap    a lump, onto the player
    //   spill   six lumps come down as a fan of loose sand does: one ahead, two after it, then three
    //   arm     two trains of lumps from the pit's lip to the rim, smallest at the lip, swept round broadside on
    //   coil    three such trains, closer: the whole room is a whirl
    //   ripple  a wave all the way about the pit, closing on where the player stands
    //   chute   a slide from the rim to the pit, narrowing into it, swept round like a hand of a clock
    //   sluice  three slides about the pit just thrown, turned into it like the blades of a whirl
    //   tongue  a slide that widens downhill, its head coming to a stop over the player
    // and these stay where they are marked:
    //   hump    one after another about the pit, over the antlion going round under the sand, up to the player and past
    //   rain    lumps thrown up out of the pit, come down scattered over the slope, one of them on the player
    //   drain   the pit itself giving way, as wide as it has grown
    // Its two finishers have more of their own: World.Antlion.Ultimates.cs.
    // Between its blows it goes under and comes up at another side of the pit, the player's. Its pit is wider each phase.
    public sealed partial class World
    {
        internal sealed partial class RunningSand : BossDevice
        {
            // A mark lies a moment as it was loosened, then goes this many tiles a second: a little slower than a walk.
            public const float Rest = 0.2f, Speed = 3;
            // Half of it round the pit and half of it down.
            static readonly float Slant = MathF.Sqrt(0.5f);
            // How far a chute's top is swept in that time, as if its end were so far from the pit.
            const float Sweep = 13;
            // A slide's head stops this far above the player, and that of one of three this far from the pit they run into.
            const float Over = 3.2f;
            // The lumps of a train: each so much further from the pit than the last and so far round from it (radians).
            const float Lip = 4.2f, Further = 1.42f, Round = 0.42f;
            const int Train = 4;
            const float Golden = 137.5f * MathF.PI / 180;
            // The humps: so far round the pit from one to the next, and how many of them come before the player.
            public const float HumpStep = 48 * MathF.PI / 180;
            const int HumpsBefore = 2;
            // Under the sand it is quick; it goes under for the last moment of its rest, and not for a step or two.
            const float Under = 20, Shift = 0.6f, WorthIt = 1.5f;
            // What it calls stands so far inside the rim, and slides so many tiles a second.
            const float BroodIn = 2, BroodSpeed = 1.6f;

            // How far from its middle the pit reaches: what the drain takes, and as far as the antlion ever comes.
            public static float Mouth(int phase) => phase <= 1 ? 4.5f : phase == 2 ? 6 : 7.5f;
            static float Lurks(int phase) => phase <= 1 ? 3 : phase == 2 ? 4.3f : Mouth(phase) - 2;

            // Shuts: a wave whose outer rim is past the room's; only its inner one goes.
            enum Way { Turns, Closes, Swept, Shuts }

            sealed class Slide
            {
                public Hazard Mark;
                public Way Way;
                public Vec2 Sink;
                // Where it strikes, from there: how far, which way round, which way it points, how big.
                public float Far, Bearing, Angle, Size, Width;
                public float Longest;
                // Tiles a second downhill; less than nothing once the flow has turned over: up the slope and back round.
                public float Speed = RunningSand.Speed;
                // Seconds it lies still where it has come to before it strikes.
                public float Settles;
            }

            readonly List<Slide> _slides = new List<Slide>();
            readonly HashSet<int> _brood = new HashSet<int>();
            Vec2 _sink;
            Vec2 _out = new Vec2(0, -1);
            Vec2? _goal;
            float _bearing;
            bool _settled;

            public int Running => _slides.Count;

            // Which way round everything of this attack goes: 1 against the clock.
            int Side => Boss.Score?.Side ?? 1;

            public override void Begins(BossAttack attack)
            {
                _sink = Boss.Home;
                var target = World._players.Find(p => p.Id == Boss.TargetId);
                _bearing = Uphill(target?.Position ?? Boss.Position).Angle;
                _settled = false;
                if (_goal is Vec2 goal) Boss.Position = goal;
                // All of the floor is its own for these: it goes down into the very middle.
                // What it strikes at somebody with its own jaws it does from where it lies; for the rest it is off under the sand.
                _goal = attack.Id is "quicksand" or "maw" or "swallow" ? Boss.Home : target != null && !(attack.Id is "bite" or "sand_jet") ? Across(target.Position) : (Vec2?)null;
                BeginsUltimate();
            }

            // Away from the pit. In its very middle: as it last was.
            Vec2 Uphill(Vec2 at)
            {
                var off = at - Boss.Home;
                if (off.LengthSquared > 1) _out = off.Normalized;
                return _out;
            }

            float FarOut(Vec2 at, float least = Lip) => Math.Clamp(Vec2.Distance(at, Boss.Home), least, Boss.ArenaRadius - 2.5f);

            Vec2 Spot(float bearing, float far) => Boss.Home + Vec2.FromAngle(bearing) * far;

            public override IReadOnlyList<DeviceSpot> Spots(BossBeat beat, int run, Player target)
            {
                var up = Uphill(target.Position);
                float bearing = up.Angle, far = FarOut(target.Position);
                if (UltimateSpots(beat, target, up, far) is DeviceSpot[] own) return own;
                switch (Named(beat.Id))
                {
                    case "heap":
                        return new[] { new DeviceSpot(target.Position, up * -1) };
                    case "spill":
                        return Spill(bearing, far, beat.Size);
                    case "arm":
                        return Trains(2, bearing + (run + Again(beat.Id)) * MathF.PI / 2, far, beat.Size);
                    case "coil":
                        return Trains(3, bearing + (run + Again(beat.Id)) * MathF.PI / 3, far, beat.Size);
                    case "ripple":
                    {
                        float band = (beat.Size - beat.Width) / 2;
                        return new[] { new DeviceSpot(Boss.Home, up, far + band, Math.Max(0.5f, far - band)) };
                    }
                    case "chute":
                        return new[] { new DeviceSpot(Boss.Home, up) };
                    case "sluice":
                        _sink = Thrown();
                        var blades = new DeviceSpot[3];
                        for (int i = 0; i < 3; i++)
                        {
                            var way = Vec2.FromAngle(_bearing + run * MathF.PI / 3 + i * 2 * MathF.PI / 3);
                            blades[i] = new DeviceSpot(_sink + way * Over, way * -1);
                        }
                        return blades;
                    case "hump":
                    {
                        float at = HumpAt(run);
                        return new[] { new DeviceSpot(Spot(at, Math.Max(far, Mouth(Boss.Phase))), Vec2.FromAngle(at)), new DeviceSpot(Spot(at, Math.Max(far, Mouth(Boss.Phase)) + beat.Size * 1.7f), Vec2.FromAngle(at)) };
                    }
                    case "rain":
                        return Rain(bearing + run * MathF.PI / 5, far);
                    default:
                        return new[] { new DeviceSpot(Boss.Home, up, Math.Max(beat.Size, Mouth(Boss.Phase))) };
                }
            }

            float HumpAt(float run) => _bearing + Side * (run - HumpsBefore) * HumpStep;

            // One ahead where the player stands, two behind it, then three, as loose sand fans out going down.
            DeviceSpot[] Spill(float bearing, float far, float size)
            {
                far = Math.Min(far, Boss.ArenaRadius - 1 - 3 * size);
                var spots = new List<DeviceSpot>(6);
                for (int row = 0; row < 3; row++)
                    for (int i = 0; i <= row; i++)
                    {
                        float off = far + row * size * 1.45f, at = bearing + (i - row / 2f) * size * 2.05f / off;
                        spots.Add(new DeviceSpot(Spot(at, off), Vec2.FromAngle(at) * -1));
                    }
                return spots.ToArray();
            }

            // So many trains about the pit, one of them with a lump on where the player stands. The outer lumps lead, so
            // that the turning sweeps them over the slope broadside on. A lump is as big as it is far out: the sheet's
            // size for one of them ten tiles from the pit.
            DeviceSpot[] Trains(int trains, float bearing, float far, float size)
            {
                int near = 0;
                float first = far;
                while (first / Further >= Lip * 0.85f && near < Train - 1)
                {
                    first /= Further;
                    near++;
                }
                var spots = new List<DeviceSpot>(trains * Train);
                for (int t = 0; t < trains; t++)
                    for (int i = 0; i < Train; i++)
                    {
                        float off = first * MathF.Pow(Further, i), at = bearing + t * 2 * MathF.PI / trains + Side * (i - near) * Round;
                        if (off > Boss.ArenaRadius) break;
                        spots.Add(new DeviceSpot(Spot(at, off), Vec2.FromAngle(at) * -1, size * off / 10));
                    }
                return spots.ToArray();
            }

            // Scattered as seeds sit in a flower's head: no two in line, one of them on the player.
            DeviceSpot[] Rain(float bearing, float far)
            {
                var offs = new[] { 4f, 6.3f, 8.2f, 9.9f, 11.5f, 13f };
                int near = 0;
                for (int i = 1; i < offs.Length; i++)
                    if (Math.Abs(offs[i] - far) < Math.Abs(offs[near] - far)) near = i;
                offs[near] = far;
                var spots = new DeviceSpot[offs.Length];
                for (int i = 0; i < offs.Length; i++)
                {
                    float at = bearing + Side * (i - near) * Golden;
                    spots[i] = new DeviceSpot(Spot(at, offs[i]), Vec2.FromAngle(at));
                }
                return spots;
            }

            // The second of a kind falls between the first, the third where that was.
            static int Again(string id) => id[id.Length - 1] is char last && last >= '2' && last <= '9' ? last - '1' : 0;

            static string Named(string id) => id.TrimEnd('1', '2', '3', '4', '5', '6', '7', '8', '9');

            // Which of its beats run, and how.
            static Way? RunsAs(BossBeat beat)
            {
                switch (Named(beat.Repeats ? beat.Of : beat.Id))
                {
                    case "heap":
                    case "spill":
                    case "arm":
                    case "coil":
                    case "sluice":
                    case "tongue":
                    case "slough":
                        return Way.Turns;
                    case "ripple":
                        return Way.Closes;
                    case "chute":
                    case "spout":
                        return Way.Swept;
                    case "jaw":
                    case "gush":
                        return Way.Shuts;
                    default:
                        return null;
                }
            }

            // The pit this attack opens, marked or open already: of two, the one thrown at the player.
            Vec2 Thrown()
            {
                int cause = World.Cause(Boss, Boss.Attack);
                Hazard pit = null;
                foreach (var h in World._hazards)
                    if (h.Source == Boss.Id && h.Cause == cause && h.Beat == 0 && (h.Shape == HazardShape.Circle || h.Shape == HazardShape.Pit) && (pit == null || h.StartTick > pit.StartTick)) pit = h;
                return pit?.Position ?? Boss.Home;
            }

            // Put where it will strike; taken back up the slope to where it breaks loose, no further than the rim.
            public override void Laid(Hazard hazard, BossBeat beat, int run)
            {
                if (!(RunsAs(beat) is Way way)) return;
                var sink = Named(beat.Repeats ? beat.Of : beat.Id) == "sluice" ? _sink : Boss.Home;
                var off = hazard.Position - sink;
                var slide = new Slide
                {
                    Mark = hazard, Way = way, Sink = sink, Size = hazard.Size, Width = hazard.Width, Angle = hazard.Direction.Angle,
                    Far = way == Way.Closes ? (hazard.Size + hazard.Width) / 2 : way == Way.Shuts ? hazard.Width : off.Length, Bearing = off.LengthSquared > 0.01f ? off.Angle : hazard.Direction.Angle,
                    Longest = (hazard.ResolveTick - World.Tick) * TickSeconds - Rest - SettlesFor, Speed = Speed * PaceOf(beat), Settles = SettlesFor,
                };
                while (slide.Longest > 0 && (Vec2.Distance(Put(slide, slide.Longest), Boss.Home) > Boss.ArenaRadius || slide.Way != Way.Swept && OutAt(slide, slide.Longest) < Least)) slide.Longest -= 0.05f;
                if (slide.Longest <= 0) return;
                Carry(slide, slide.Longest);
                _slides.Add(slide);
            }

            // How far out it is that long before it strikes. A wave does nothing but close.
            static float OutAt(Slide slide, float left) => slide.Far + slide.Speed * (slide.Way == Way.Closes || slide.Way == Way.Shuts ? 1 : Slant) * left;

            // How far round it has yet to go.
            static float TurnLeft(Slide slide, float left) => slide.Way == Way.Swept ? slide.Speed / Sweep * left : MathF.Log(Math.Max(2, OutAt(slide, left)) / Math.Max(2, slide.Far));

            Vec2 Put(Slide slide, float left) => slide.Way == Way.Swept ? slide.Mark.Position
                : slide.Way == Way.Closes || slide.Way == Way.Shuts ? slide.Sink + new Vec2(OutAt(slide, left), 0)
                : slide.Sink + Vec2.FromAngle(slide.Bearing - Side * TurnLeft(slide, left)) * OutAt(slide, left);

            void Carry(Slide slide, float left)
            {
                left = Math.Clamp(left, 0, slide.Longest);
                if (slide.Way == Way.Shuts)
                {
                    slide.Mark.Width = OutAt(slide, left);
                    return;
                }
                if (slide.Way == Way.Closes)
                {
                    float grown = OutAt(slide, left) / slide.Far;
                    slide.Mark.Size = slide.Size * grown;
                    slide.Mark.Width = slide.Width * grown;
                    return;
                }
                slide.Mark.Direction = Vec2.FromAngle(slide.Angle - Side * TurnLeft(slide, left));
                if (slide.Way == Way.Turns) slide.Mark.Position = Put(slide, left);
            }

            public override void Work(List<Player> fighters)
            {
                for (int i = _slides.Count - 1; i >= 0; i--)
                {
                    var slide = _slides[i];
                    // Gone, or landed: nothing to carry any more.
                    if (World.Tick > slide.Mark.ResolveTick || !World._hazards.Contains(slide.Mark)) _slides.RemoveAt(i);
                    else Carry(slide, (slide.Mark.ResolveTick - World.Tick) * TickSeconds - slide.Settles);
                }
                if (Boss.State == BossState.Dormant) return;
                Tread(fighters);
                Lurk(fighters);
                SlideBrood();
            }

            // No further than it is still seen to be fought from the other side.
            const float AcrossMost = 4.3f;

            // The side of its pit away from there: it goes under as it strikes, and has to be gone round to.
            Vec2 Across(Vec2 from) => Boss.Home + Uphill(from) * -Math.Min(AcrossMost, Lurks(Boss.Phase));

            // It never climbs out: under the sand from one side of its pit to another.
            void Lurk(List<Player> fighters)
            {
                float lurks = Lurks(Boss.Phase);
                bool striking = Boss.Score != null && World.BeatsLeft(Boss) > 0;
                if (striking && Boss.Attack?.Id == "mound") _goal = Spot(HumpAt(HumpNow()), lurks);
                else if (!striking && Boss.State == BossState.Recover && !_settled && Boss.StateTicks <= Ticks(Shift) && fighters.Count > 0)
                {
                    _settled = true;
                    var target = fighters.Find(p => p.Id == Boss.TargetId) ?? fighters[0];
                    // Somebody in the pit with it is met from across it.
                    bool inside = Vec2.Distance(target.Position, Boss.Home) < lurks + 1;
                    var goal = Boss.Home + Uphill(target.Position) * (inside ? -lurks : lurks);
                    if (Vec2.Distance(goal, Boss.Position) > WorthIt) _goal = goal;
                }
                if (Vec2.Distance(Boss.Position, Boss.Home) > lurks + 0.5f && _goal == null) _goal = Spot((Boss.Position - Boss.Home).Angle, lurks);
                if (!(_goal is Vec2 to)) return;
                var step = to - Boss.Position;
                Boss.Position += step.ClampLength(Under * TickSeconds);
                if (Vec2.Distance(Boss.Position, to) < 0.01f) _goal = null;
            }

            // Which of the humps it is under, by the marks that are up: the next to rise.
            float HumpNow()
            {
                float now = -1;
                long first = long.MaxValue;
                foreach (var mark in World._hazards)
                    if (mark.Source == Boss.Id && mark.Beat != 0 && mark.ResolveTick >= World.Tick && mark.ResolveTick < first && Named(Boss.Attack.BeatAt(mark.Beat).Id) == "hump")
                    {
                        first = mark.ResolveTick;
                        now = MathF.Round(Side * Wrapped((mark.Position - Boss.Home).Angle - _bearing) / HumpStep) + HumpsBefore;
                    }
                return now < 0 ? HumpsBefore : now;
            }

            static float Wrapped(float angle) => MathF.IEEERemainder(angle, 2 * MathF.PI);

            // What it called: at the rim round it, and down with everything else that runs.
            void SlideBrood()
            {
                foreach (var one in World._enemies)
                {
                    if (!one.FromBoss || one.Definition.Id != "sand_scorpion" || one.Health <= 0) continue;
                    var off = one.Position - Boss.Home;
                    float far = off.Length;
                    if (far < 0.1f || far > Boss.ArenaRadius + 1) continue;
                    if (_brood.Add(one.Id))
                    {
                        one.Position = Collision.Resolve(World.Map, Spot(off.Angle, Boss.ArenaRadius - BroodIn), one.Definition.Radius);
                        continue;
                    }
                    if (_slides.Count == 0 || far < Mouth(Boss.Phase)) continue;
                    var down = off * (-1 / far);
                    var round = new Vec2(-off.Y, off.X) * (Side / far);
                    one.Position = Collision.Move(World.Map, one.Position, one.Definition.Radius, (down + round) * (Slant * BroodSpeed * TickSeconds), monster: true);
                }
            }

            public override void Landed(Hazard hazard, BossBeat beat, int run) => _slides.RemoveAll(s => s.Mark == hazard);

            public override void Forget()
            {
                _slides.Clear();
                _brood.Clear();
                _trodden.Clear();
                _goal = null;
                _settled = false;
            }
        }
    }
}
