using System;
using System.Collections.Generic;

namespace Game.Core
{
    // The antlion's running sand (Docs/BossRemake.md 4). What it loosens does not strike where it is first seen: the mark
    // itself runs down the funnel into the pit while it is up, and strikes where it has come to. Whoever stands still is
    // run into; the way out is up the slope through what comes, or aside, and down the slope it only catches up. A beat is
    // put where it will strike, and begins further up. Beats are named by what the sand does:
    //   slip    a slab across the slope, onto the player
    //   heap    lumps side by side, onto the player
    //   tongue  a slide that widens downhill, its head coming to a stop over the player
    //   bank    the slope above the player: who has fled up it
    //   round   three slides about the funnel, the first at the player, the next time between those
    //   sluice  three slides about the pit just thrown (or the middle)
    //   drain   the middle itself, and so the one that does not run
    public sealed partial class World
    {
        internal sealed class RunningSand : BossDevice
        {
            // It lies a moment as it was loosened, then runs this many tiles a second: a little slower than a walk.
            public const float Rest = 0.2f, Speed = 3;
            // A slide's head stops this far above the player, and that of one of three this far from the middle.
            const float Over = 3.2f, Rounds = 8;

            sealed class Slide
            {
                public Hazard Mark;
                public Vec2 From, To;
                public long Starts;
            }

            readonly List<Slide> _slides = new List<Slide>();
            Vec2 _sink;
            Vec2 _out = new Vec2(0, 1);
            float _bearing;

            public int Running => _slides.Count;

            public override void Begins(BossAttack attack)
            {
                _sink = Boss.Home;
                var target = World._players.Find(p => p.Id == Boss.TargetId);
                _bearing = Uphill(target?.Position ?? Boss.Position).Angle;
            }

            // Away from the pit. In its very middle: as it last was.
            Vec2 Uphill(Vec2 at)
            {
                var off = at - Boss.Home;
                if (off.LengthSquared > 1) _out = off.Normalized;
                return _out;
            }

            public override IReadOnlyList<DeviceSpot> Spots(BossBeat beat, int run, Player target)
            {
                var up = Uphill(target.Position);
                var along = new Vec2(-up.Y, up.X);
                DeviceSpot Slab(Vec2 middle) => new DeviceSpot(middle - along * (beat.Size / 2), along);
                switch (Named(beat.Id))
                {
                    case "slip":
                        return new[] { Slab(target.Position) };
                    case "bank":
                        return new[] { Slab(target.Position + up * (beat.Width / 2 + 1)) };
                    case "heap":
                        return new[] { new DeviceSpot(target.Position, up * -1) };
                    case "tongue":
                        return new[] { new DeviceSpot(target.Position + up * Over, up * -1) };
                    case "round":
                        return Three(Boss.Home, _bearing + run * MathF.PI / 3, Rounds);
                    case "sluice":
                        _sink = Thrown();
                        return Three(_sink, _bearing + run * MathF.PI / 3, Over);
                    default:
                        return new[] { new DeviceSpot(Boss.Home, up) };
                }
            }

            static DeviceSpot[] Three(Vec2 about, float bearing, float off)
            {
                var spots = new DeviceSpot[3];
                for (int i = 0; i < 3; i++)
                {
                    var way = Vec2.FromAngle(bearing + i * 2 * MathF.PI / 3);
                    spots[i] = new DeviceSpot(about + way * off, way * -1);
                }
                return spots;
            }

            static string Named(string id) => id.TrimEnd('1', '2', '3', '4', '5', '6', '7', '8', '9');

            static bool Runs(BossBeat beat)
            {
                switch (Named(beat.Repeats ? beat.Of : beat.Id))
                {
                    case "slip":
                    case "heap":
                    case "tongue":
                    case "bank":
                    case "round":
                    case "sluice":
                        return true;
                    default:
                        return false;
                }
            }

            // The pit this attack opens, marked or open already.
            Vec2 Thrown()
            {
                int cause = World.Cause(Boss, Boss.Attack);
                var pit = World._hazards.FindLast(h => h.Source == Boss.Id && h.Cause == cause && h.Beat == 0 && (h.Shape == HazardShape.Circle || h.Shape == HazardShape.Pit));
                return pit?.Position ?? Boss.Home;
            }

            // Put where it will strike; taken back up the slope to where it breaks loose, no further than the rim.
            public override void Laid(Hazard hazard, BossBeat beat, int run)
            {
                if (!Runs(beat)) return;
                var middle = hazard.Shape == HazardShape.Line ? hazard.Position + hazard.Direction * (hazard.Size / 2) : hazard.Position;
                var sink = Named(beat.Repeats ? beat.Of : beat.Id) == "sluice" ? _sink : Boss.Home;
                var up = hazard.Shape == HazardShape.Cone ? hazard.Direction * -1 : middle - sink;
                if (up.LengthSquared < 0.25f) return;
                up = up.Normalized;
                float way = Speed * ((hazard.ResolveTick - World.Tick) * TickSeconds - Rest);
                while (way > 0 && Vec2.Distance(middle + up * way, Boss.Home) > Boss.ArenaRadius) way -= 0.25f;
                if (way <= 0) return;
                var slide = new Slide { Mark = hazard, To = hazard.Position, From = hazard.Position + up * way, Starts = World.Tick + Ticks(Rest) };
                hazard.Position = slide.From;
                _slides.Add(slide);
            }

            public override void Work(List<Player> fighters)
            {
                for (int i = _slides.Count - 1; i >= 0; i--)
                {
                    var slide = _slides[i];
                    long end = slide.Mark.ResolveTick;
                    // Gone, or landed: nothing to carry any more.
                    if (World.Tick > end || !World._hazards.Contains(slide.Mark))
                    {
                        _slides.RemoveAt(i);
                        continue;
                    }
                    float done = Math.Clamp((World.Tick - slide.Starts) / (float)Math.Max(1, end - slide.Starts), 0, 1);
                    slide.Mark.Position = slide.From + (slide.To - slide.From) * done;
                }
            }

            public override void Landed(Hazard hazard, BossBeat beat, int run) => _slides.RemoveAll(s => s.Mark == hazard);

            public override void Forget() => _slides.Clear();
        }
    }
}
