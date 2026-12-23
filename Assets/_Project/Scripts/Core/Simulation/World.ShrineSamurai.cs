using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The shrine samurai's sheathing (Docs/BossRemake.md 4.4). What the sword has gone through does not come apart until
    // the sword is back in its sheath: a beat named cut leaves its line hanging in the air, and so does every dash. A
    // beat named noto is the sheathing: every line still there bursts wide, in the order it was drawn, and is gone. So
    // what one reads is not where the next blow falls but which line was drawn first: its ground is the first to be free.
    public sealed partial class World
    {
        // Lines at once, how long one hangs unsheathed, and how near its middle a tile must lie to show it.
        public const int MostCuts = 10;
        public const float CutSeconds = 14;
        const float CutShown = 0.4f;
        // A dash cuts on past where it set off and stopped, this far from its middle, however short a pillar cut it.
        const float DashReach = 13;

        internal sealed class SamuraiCut
        {
            public Vec2 At, Way;
            public float Length;
            public long Since;
            // The mark under which it is bursting.
            public int Opened;
        }

        internal sealed class SamuraiSheath : BossDevice
        {
            // In the order they were drawn.
            public readonly List<SamuraiCut> Cuts = new List<SamuraiCut>();
            // What the sheathing under way opens, first to last.
            readonly List<SamuraiCut> _opening = new List<SamuraiCut>();
            bool _dashing, _stale;
            Vec2 _from, _way, _last;
            long _begun;

            static bool Is(BossBeat beat, string name) => beat.Id.StartsWith(name, StringComparison.Ordinal);

            // Its runs share out what hangs there, so that however many there are the last run opens the last of them.
            public override IReadOnlyList<DeviceSpot> Spots(BossBeat beat, int run, Player target)
            {
                if (run == 0)
                {
                    _opening.Clear();
                    _opening.AddRange(Cuts.Where(c => c.Opened == 0));
                }
                int first = Share(run, beat.Again), past = Share(run + 1, beat.Again);
                return _opening.Skip(first).Take(past - first).Where(Cuts.Contains).Select(c => new DeviceSpot(c.At, c.Way, c.Length)).ToList();
            }

            // Fewer lines than runs open one a run from the first, more of them by twos and threes.
            int Share(int run, int runs) => _opening.Count <= runs ? Math.Min(run, _opening.Count) : run * _opening.Count / runs;

            public override void Laid(Hazard hazard, BossBeat beat, int run)
            {
                if (!Is(beat, "noto")) return;
                var cut = _opening.FirstOrDefault(c => c.Opened == 0 && Vec2.Distance(c.At, hazard.Position) < 0.05f && Vec2.Dot(c.Way, hazard.Direction) > 0.999f);
                if (cut != null) cut.Opened = hazard.Id;
            }

            public override void Landed(Hazard hazard, BossBeat beat, int run)
            {
                if (Is(beat, "noto")) _stale |= Cuts.RemoveAll(c => c.Opened == hazard.Id) > 0;
                else if (Is(beat, "cut")) Draw(hazard.Position, hazard.Direction, hazard.Size);
            }

            void Draw(Vec2 at, Vec2 way, float length)
            {
                while (Cuts.Count >= MostCuts) Cuts.RemoveAt(0);
                Cuts.Add(new SamuraiCut { At = at, Way = way, Length = length, Since = World.Tick });
                _stale = true;
            }

            public override void Work(List<Player> fighters)
            {
                // Its finisher's runs are shown and then run unmarked (boost recall): nothing is laid for them, so its beats
                // are begun from here.
                if (Boss.State == BossState.Telegraph && Boss.Attack.Recall && Boss.Attack.Beats.Count > 0 && Boss.WindUpTick != _begun)
                {
                    _begun = Boss.WindUpTick;
                    World.BeginBeats(Boss, Boss.Attack);
                }
                bool dashing = Boss.State == BossState.Charge;
                if (_dashing && (!dashing || Vec2.Distance(Boss.ChargeFrom, _from) > 0.01f))
                {
                    // Where it stopped, unless the next run has already taken it elsewhere.
                    if (Vec2.Distance(Boss.ChargeFrom, _from) <= 0.01f && Boss.State != BossState.Telegraph) _last = Boss.Position;
                    Draw(Vec2.Lerp(_from, _last, 0.5f) - _way * DashReach, _way, DashReach * 2);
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
                return along >= 0 && along <= cut.Length && MathF.Abs(to.X * cut.Way.Y - to.Y * cut.Way.X) <= CutShown;
            }

            public override void Forget()
            {
                Cuts.Clear();
                _opening.Clear();
                _dashing = _stale = false;
            }
        }
    }
}
