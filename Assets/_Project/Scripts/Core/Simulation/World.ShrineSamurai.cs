using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The shrine samurai's straight cuts in the blossom wind (Docs/BossPersonality.md). It does not swing from where it
    // stands: a beat named cut is a line it runs itself, from end to end in a blink, and it is where the line ends that it
    // then stands. The line hangs in the air behind it, as every dash's does, and what hangs there is carried off sideways
    // by the wind, which blows another way each phase. A beat named noto is the sheathing: the lines still there burst
    // wide where the wind has brought them, in the order they were drawn. A beat named gust is the blossom of the last
    // of them (gustp: the blossom circles named petal) blown on, downwind a stride at a time, and with a b after the name the
    // wind has turned and blows it back upwind. So what one reads is which line was drawn first and which way the wind
    // blows: upwind of a line the ground is free, until the wind turns.
    public sealed partial class World
    {
        // Lines at once, how long one hangs unsheathed, and how near its middle a tile must lie to show it.
        public const int MostCuts = 10;
        public const float CutSeconds = 7;
        // The blossom shaken out of a line that has opened lies there so long, this far to either side of it.
        public const float BlossomSeconds = 5;
        const float BlossomShown = 0.7f;
        // A dash cuts on past where it set off and stopped, this far from its middle, however short a pillar cut it.
        const float DashReach = 13;
        // Its own run along a cut; how far on past whom it is after a chained one goes, and how short one may be; how much
        // further round each flash step comes from, and how far the blossom is blown at a time.
        const float StrokeSeconds = 0.12f, StrokePast = 5, LeastStroke = 7, StepTurn = 110, GustStride = 3;

        // Which way the blossom blows, in tiles a second: what it carries off, and what the screen shows of it.
        public static Vec2 BlossomWind(int phase) => new Vec2(phase == 2 ? 1 : -1, -0.45f).Normalized * (0.6f + 0.2f * phase);

        internal sealed class SamuraiCut
        {
            public Vec2 At, Way;
            // How long a straight one is; the radius of a crescent, nothing for a straight one (At is then where it starts,
            // else the middle of its circle, and Way the crown of it).
            public float Length, Radius;
            public long Since;
            // The mark under which it is bursting.
            public int Opened;
            public bool Bent => Radius > 0;
        }

        internal sealed class SamuraiSheath : BossDevice
        {
            // In the order they were drawn.
            public readonly List<SamuraiCut> Cuts = new List<SamuraiCut>();
            // What the sheathing under way opens, first to last, and how many of them were there before this attack.
            readonly List<SamuraiCut> _opening = new List<SamuraiCut>();
            // The lines the last of its runs opened, the blossom circles of this attack, and what lies on the floor.
            readonly List<SamuraiCut> _blown = new List<SamuraiCut>();
            readonly List<(Vec2 At, float Size)> _petals = new List<(Vec2, float)>();
            readonly List<SamuraiCut> _fallen = new List<SamuraiCut>();
            int _old, _run, _runs;
            long _begun;
            bool _dashing, _stale;
            Vec2 _from, _way, _last;
            // Where the last of the strokes on their way ends, and the middle and first corner of the star it is drawing.
            Vec2? _tip;
            Vec2 _heart;
            float _corner;

            Vec2 Wind => BlossomWind(Boss.Phase);

            static bool Is(BossBeat beat, string name) => beat.Id.StartsWith(name, StringComparison.Ordinal);

            public override void Begins(BossAttack attack)
            {
                _begun = World.Tick;
                _run = 0;
                _runs = attack.Beats.Where(b => b.InPhase(Boss.Phase) && Is(b, "noto")).Sum(b => b.Again);
                _tip = null;
                _blown.Clear();
                _petals.Clear();
            }

            // The sheathing's runs, however many beats they are written in, share out what this attack has drawn; what hung
            // there before it goes with the first of them.
            public override IReadOnlyList<DeviceSpot> Spots(BossBeat beat, int run, Player target)
            {
                if (Is(beat, "gustp")) return _petals.Select(p => new DeviceSpot(p.At + Wind.Normalized * Blown(beat, run), Wind.Normalized, p.Size)).ToList();
                if (Is(beat, "gust")) return _blown.Select(c => new DeviceSpot(c.At + Downwind(c) * Blown(beat, run), c.Way, c.Length)).ToList();
                if (!Is(beat, "noto")) return new[] { Stroke(beat, run, target) };
                if (_run == 0)
                {
                    _opening.Clear();
                    _opening.AddRange(Cuts.Where(c => c.Opened == 0));
                    _old = _opening.Count(c => c.Since <= _begun);
                }
                int first = _run == 0 ? 0 : _old + Share(_run), past = _old + Share(_run + 1);
                _run++;
                var opens = _opening.Skip(first).Take(past - first).Where(Cuts.Contains).ToList();
                if (opens.Any(c => !c.Bent))
                {
                    _blown.Clear();
                    _blown.AddRange(opens.Where(c => !c.Bent));
                }
                return opens.Select(c => c.Bent
                    ? new DeviceSpot(c.At, c.Way, c.Radius + beat.Width / 2, Math.Max(0.1f, c.Radius - beat.Width / 2), HazardShape.Arc)
                    : new DeviceSpot(c.At, c.Way, c.Length)).ToList();
            }

            // Fewer lines than runs open one a run from the first, more of them by twos and threes.
            int Share(int run)
            {
                int fresh = _opening.Count - _old;
                return fresh <= _runs ? Math.Min(run, fresh) : run * fresh / _runs;
            }

            // How far it is blown by then: a stride at a time, and the wind that turns (gustb, gustpb) brings it back over.
            static float Blown(BossBeat beat, int run) => GustStride * (run + 1) * (beat.Id.EndsWith("b", StringComparison.Ordinal) ? -1 : 1);

            // Off to the side of a line the wind blows to.
            Vec2 Downwind(SamuraiCut cut)
            {
                var side = new Vec2(-cut.Way.Y, cut.Way.X);
                return Vec2.Dot(side, Wind) < 0 ? side * -1 : side;
            }

            // Where it runs next. A star: from corner to corner of one about whom it is after, or about the room where it is
            // as wide as that. A step: gone, and out of another side of them, straight through. Else on from where the last
            // one ended, through them and past.
            DeviceSpot Stroke(BossBeat beat, int run, Player target)
            {
                Vec2 from, to;
                if (Is(beat, "cutstar"))
                {
                    int corners = beat.Again, skip = corners > 4 ? corners / 2 : 1;
                    if (run == 0)
                    {
                        _heart = beat.Gap >= 9 ? Boss.Home : target.Position;
                        var back = (_tip ?? Boss.Position) - _heart;
                        _corner = back.LengthSquared > 0.01f ? back.Angle : 0;
                    }
                    Vec2 Corner(int i) => _heart + Vec2.FromAngle(_corner + 2 * MathF.PI * skip * i / corners) * beat.Gap;
                    (from, to) = (Corner(run), Corner(run + 1));
                }
                else if (Is(beat, "cutstep"))
                {
                    var back = (_tip ?? Boss.Position) - target.Position;
                    var way = Vec2.FromAngle((back.LengthSquared > 0.01f ? back.Angle : 0) + StepTurn * MathF.PI / 180);
                    (from, to) = (target.Position + way * (beat.Size / 2), target.Position - way * (beat.Size / 2));
                }
                else
                {
                    from = _tip ?? Boss.Position;
                    var way = target.Position - from;
                    float far = Math.Clamp(way.Length + StrokePast, LeastStroke, beat.Size);
                    to = from + (way.LengthSquared > 0.01f ? way.Normalized : Boss.Facing) * far;
                }
                from = Boss.Arena.Keep(from, Boss.Definition.Radius);
                to = Boss.Arena.Keep(to, Boss.Definition.Radius);
                _tip = to;
                return new DeviceSpot(from, (to - from).Normalized, Math.Max(2, Vec2.Distance(from, to)));
            }

            public override void Laid(Hazard hazard, BossBeat beat, int run)
            {
                if (Is(beat, "petal")) _petals.Add((hazard.Position, hazard.Size));
                if (Is(beat, "cut") && hazard.Shape == HazardShape.Line)
                    Boss.Rides.Add(new TwinRide { From = hazard.Position, To = hazard.Position + hazard.Direction * hazard.Size, Starts = hazard.ResolveTick - Ticks(StrokeSeconds), Lands = hazard.ResolveTick });
                if (!Is(beat, "noto")) return;
                bool bent = hazard.Shape == HazardShape.Arc;
                float reach = bent ? (hazard.Size + hazard.Width) / 2 : hazard.Size;
                var cut = _opening.FirstOrDefault(c => c.Opened == 0 && c.Bent == bent && MathF.Abs((bent ? c.Radius : c.Length) - reach) < 0.1f
                    && Vec2.Distance(c.At, hazard.Position) < 0.05f && Vec2.Dot(c.Way, hazard.Direction) > 0.999f);
                if (cut != null) cut.Opened = hazard.Id;
            }

            public override void Landed(Hazard hazard, BossBeat beat, int run)
            {
                if (Is(beat, "noto"))
                {
                    foreach (var cut in Cuts.Where(c => c.Opened == hazard.Id)) _fallen.Add(new SamuraiCut { At = cut.At, Way = cut.Way, Length = cut.Length, Radius = cut.Radius, Since = World.Tick });
                    _stale |= Cuts.RemoveAll(c => c.Opened == hazard.Id) > 0;
                }
                else if (!Is(beat, "cut")) return;
                else if (hazard.Shape == HazardShape.Arc) Draw(hazard.Position, hazard.Direction, 0, (hazard.Size + hazard.Width) / 2);
                else Draw(hazard.Position, hazard.Direction, hazard.Size, 0);
            }

            void Draw(Vec2 at, Vec2 way, float length, float radius)
            {
                while (Cuts.Count >= MostCuts) Cuts.RemoveAt(0);
                Cuts.Add(new SamuraiCut { At = at, Way = way, Length = length, Radius = radius, Since = World.Tick });
            }

            public override void Work(List<Player> fighters)
            {
                World.Ride(Boss);
                foreach (var cut in Cuts.Where(c => c.Opened == 0)) cut.At += Wind * TickSeconds;
                bool dashing = Boss.State == BossState.Charge;
                if (_dashing && (!dashing || Vec2.Distance(Boss.ChargeFrom, _from) > 0.01f))
                {
                    // Where it stopped, unless the next run has already taken it elsewhere.
                    if (Vec2.Distance(Boss.ChargeFrom, _from) <= 0.01f && Boss.State != BossState.Telegraph) _last = Boss.Position;
                    Draw(Vec2.Lerp(_from, _last, 0.5f) - _way * DashReach, _way, DashReach * 2, 0);
                    _dashing = false;
                }
                if (dashing)
                {
                    _from = Boss.ChargeFrom;
                    _way = Boss.ChargeDirection;
                    _last = Boss.Position;
                    _dashing = true;
                }
                Cuts.RemoveAll(c => c.Opened == 0 && World.Tick - c.Since > Ticks(CutSeconds));
                // The sheathing was broken off (felled, a new phase): what was opening hangs there no longer.
                Cuts.RemoveAll(c => c.Opened != 0 && World.Hazards.All(h => h.Id != c.Opened));
                _stale |= _fallen.RemoveAll(c => World.Tick - c.Since > Ticks(BlossomSeconds)) > 0;
                if (_stale) Show();
            }

            void Show()
            {
                _stale = false;
                var floor = World.FloorOf(Boss);
                foreach (var (x, y) in floor.Within(_ => true).ToList())
                {
                    var at = TileMap.Center(x, y);
                    floor.Set(x, y, _fallen.Any(c => Crosses(c, at)) ? BossFloor.Severed : BossFloor.Clean);
                }
            }

            static bool Crosses(SamuraiCut cut, Vec2 at)
            {
                var to = at - cut.At;
                float along = Vec2.Dot(to, cut.Way);
                if (cut.Bent) return MathF.Abs(to.Length - cut.Radius) <= BlossomShown && along >= to.Length * MathF.Cos(ArcSpan * MathF.PI / 360);
                return along >= 0 && along <= cut.Length && MathF.Abs(to.X * cut.Way.Y - to.Y * cut.Way.X) <= BlossomShown;
            }

            public override void Forget()
            {
                Cuts.Clear();
                _opening.Clear();
                _blown.Clear();
                _petals.Clear();
                _stale = _fallen.Count > 0;
                _fallen.Clear();
                if (_stale) Show();
                _run = _runs = _old = 0;
                _dashing = _stale = false;
            }
        }
    }
}
