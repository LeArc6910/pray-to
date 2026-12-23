using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The shrine samurai's sheathing (Docs/BossRemake.md 4.4). What the sword has gone through does not come apart until
    // the sword is back in its sheath: a beat named cut leaves its line hanging in the air, a crescent or a straight one,
    // and so does every dash. A beat named noto is the sheathing: the lines still there burst wide, in the order they were
    // drawn, and are gone. Only four of its attacks sheathe the sword; what the others leave waits for the next of those
    // and goes first. So what one reads is not where the next blow falls but which line was drawn first: its ground is the
    // first to be free.
    public sealed partial class World
    {
        // Lines at once, how long one hangs unsheathed, and how near its middle a tile must lie to show it.
        public const int MostCuts = 10;
        public const float CutSeconds = 14;
        const float CutShown = 0.4f;
        // A dash cuts on past where it set off and stopped, this far from its middle, however short a pillar cut it.
        const float DashReach = 13;
        // The one stroke of its finisher (Brush): how far from where it begins the crown of one crescent of it lies, and how
        // far aside of the one it is after every other of them is let go.
        const float LeastStroke = 5, MostStroke = 9, StrokeAside = 5;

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
            int _old, _run, _runs;
            long _begun;
            bool _dashing, _stale;
            Vec2 _from, _way, _last;
            // Where the brush of its finisher has got to.
            Vec2 _tip;

            static bool Is(BossBeat beat, string name) => beat.Id.StartsWith(name, StringComparison.Ordinal);

            public override void Begins(BossAttack attack)
            {
                _begun = World.Tick;
                _run = 0;
                _runs = attack.Beats.Where(b => b.InPhase(Boss.Phase) && Is(b, "noto")).Sum(b => b.Again);
                _tip = Boss.Position;
            }

            // The sheathing's runs, however many beats they are written in, share out what this attack has drawn; what hung
            // there before it goes with the first of them.
            public override IReadOnlyList<DeviceSpot> Spots(BossBeat beat, int run, Player target)
            {
                if (!Is(beat, "noto")) return new[] { Brush(beat, run, target) };
                if (_run == 0)
                {
                    _opening.Clear();
                    _opening.AddRange(Cuts.Where(c => c.Opened == 0));
                    _old = _opening.Count(c => c.Since <= _begun);
                }
                int first = _run == 0 ? 0 : _old + Share(_run), past = _old + Share(_run + 1);
                _run++;
                return _opening.Skip(first).Take(past - first).Where(Cuts.Contains).Select(c => c.Bent
                    ? new DeviceSpot(c.At, c.Way, c.Radius + beat.Width / 2, Math.Max(0.1f, c.Radius - beat.Width / 2), HazardShape.Arc)
                    : new DeviceSpot(c.At, c.Way, c.Length)).ToList();
            }

            // Fewer lines than runs open one a run from the first, more of them by twos and threes.
            int Share(int run)
            {
                int fresh = _opening.Count - _old;
                return fresh <= _runs ? Math.Min(run, fresh) : run * fresh / _runs;
            }

            // One stroke of the brush: every crescent begins where the last ended, bent now one way and now the other, its
            // crown now on the one it is after and now well aside of them.
            DeviceSpot Brush(BossBeat beat, int run, Player target)
            {
                float half = ArcSpan * MathF.PI / 360, side = run / 2 % 2 == 0 ? 1 : -1;
                var goal = target.Position;
                var back = _tip - goal;
                if (run % 2 == 1) goal += Vec2.FromAngle(back.Angle + side * 1.3f) * StrokeAside;
                var to = goal - _tip;
                float far = Math.Clamp(to.Length, LeastStroke, MostStroke);
                var way = to.LengthSquared > 1e-4f ? to.Normalized : new Vec2(1, 0);
                var crown = _tip + way * far;
                float radius = far / (2 * MathF.Sin(half / 2));
                // From the crown back to where it began, and the middle that lies between that and where it will end.
                float home = (way * -1).Angle;
                var middle = crown + Vec2.FromAngle(home + side * (MathF.PI / 2 - half / 2)) * radius;
                _tip = crown + Vec2.FromAngle(home + side * (MathF.PI - half)) * far;
                return new DeviceSpot(middle, (crown - middle).Normalized, radius + beat.Width / 2, radius - beat.Width / 2, HazardShape.Arc);
            }

            public override void Laid(Hazard hazard, BossBeat beat, int run)
            {
                if (!Is(beat, "noto")) return;
                bool bent = hazard.Shape == HazardShape.Arc;
                float reach = bent ? (hazard.Size + hazard.Width) / 2 : hazard.Size;
                var cut = _opening.FirstOrDefault(c => c.Opened == 0 && c.Bent == bent && MathF.Abs((bent ? c.Radius : c.Length) - reach) < 0.1f
                    && Vec2.Distance(c.At, hazard.Position) < 0.05f && Vec2.Dot(c.Way, hazard.Direction) > 0.999f);
                if (cut != null) cut.Opened = hazard.Id;
            }

            public override void Landed(Hazard hazard, BossBeat beat, int run)
            {
                if (Is(beat, "noto")) _stale |= Cuts.RemoveAll(c => c.Opened == hazard.Id) > 0;
                else if (!Is(beat, "cut")) return;
                else if (hazard.Shape == HazardShape.Arc) Draw(hazard.Position, hazard.Direction, 0, (hazard.Size + hazard.Width) / 2);
                else Draw(hazard.Position, hazard.Direction, hazard.Size, 0);
            }

            void Draw(Vec2 at, Vec2 way, float length, float radius)
            {
                while (Cuts.Count >= MostCuts) Cuts.RemoveAt(0);
                Cuts.Add(new SamuraiCut { At = at, Way = way, Length = length, Radius = radius, Since = World.Tick });
                _stale = true;
            }

            public override void Work(List<Player> fighters)
            {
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
                _stale |= Cuts.RemoveAll(c => c.Opened == 0 && World.Tick - c.Since > Ticks(CutSeconds)) > 0;
                // The sheathing was broken off (felled, a new phase): what was opening hangs there no longer.
                _stale |= Cuts.RemoveAll(c => c.Opened != 0 && World.Hazards.All(h => h.Id != c.Opened)) > 0;
                if (_stale) Show();
            }

            void Show()
            {
                _stale = false;
                var floor = World.FloorOf(Boss);
                foreach (var (x, y) in floor.Within(_ => true).ToList())
                {
                    var at = TileMap.Center(x, y);
                    floor.Set(x, y, Cuts.Any(c => Crosses(c, at)) ? BossFloor.Severed : BossFloor.Clean);
                }
            }

            static bool Crosses(SamuraiCut cut, Vec2 at)
            {
                var to = at - cut.At;
                float along = Vec2.Dot(to, cut.Way);
                if (cut.Bent) return MathF.Abs(to.Length - cut.Radius) <= CutShown && along >= to.Length * MathF.Cos(ArcSpan * MathF.PI / 360);
                return along >= 0 && along <= cut.Length && MathF.Abs(to.X * cut.Way.Y - to.Y * cut.Way.X) <= CutShown;
            }

            public override void Forget()
            {
                Cuts.Clear();
                _opening.Clear();
                _run = _runs = _old = 0;
                _dashing = _stale = false;
            }
        }
    }
}
