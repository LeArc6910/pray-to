using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The black knight's broken floor (Docs/BossRemake.md 4.1). His hammer does not only strike: a beat named crack leaves
    // the floor split where it lands, and the split stays. A beat named fault, at a later blow, tears every split still
    // there open, wide, and it is gone. A beat named slab drops the flagstones lying between two splits of one blow: the
    // widest first with every other one, then the rest. He splits it toward whoever he is after, so where one stands is
    // where the next blow will come up.
    public sealed partial class World
    {
        // Splits at once (a star of eight), how long one stays, and how much of a tile's middle it must cross to show.
        public const int MostCracks = 8;
        public const float CrackSeconds = 16;
        const float CrackShown = 0.42f;
        // One blow's splits start within this of each other.
        const float CrackHead = 0.6f;

        internal sealed class KnightCrack
        {
            public Vec2 At, Way;
            public float Length;
            // How far it runs the other way too, when it was drawn through where it was struck.
            public float Back;
            public long Since;
            // The mark under which it is tearing open.
            public int Torn;
            public Vec2 Start => At - Way * Back;
        }

        internal sealed class KnightFloor : BossDevice
        {
            public readonly List<KnightCrack> Cracks = new List<KnightCrack>();
            readonly List<KnightCrack> _tearing = new List<KnightCrack>();
            bool _stale;

            public override IReadOnlyList<DeviceSpot> Spots(BossBeat beat, int run, Player target)
            {
                if (!beat.Id.StartsWith("slab", StringComparison.Ordinal))
                {
                    _tearing.Clear();
                    _tearing.AddRange(Cracks.Where(c => c.Torn == 0));
                    return _tearing.Select(c => new DeviceSpot(c.Start, c.Way, c.Length + c.Back)).ToList();
                }
                var spots = new List<DeviceSpot>();
                var newest = Cracks.LastOrDefault();
                if (newest == null) return spots;
                var star = Cracks.Where(c => Vec2.Distance(c.At, newest.At) < CrackHead)
                    .SelectMany(c => c.Back > 0 ? new[] { (c.At, c.Way, c.Length), (c.At, Way: c.Way * -1, Length: c.Back) } : new[] { (c.At, c.Way, c.Length) })
                    .OrderBy(c => c.Way.Angle).ToList();
                if (star.Count < 2) return spots;
                // Turned so that the widest is the first of them, and of equal ones the one he faces away from.
                float Turn(int i)
                {
                    float turn = (star[(i + 1) % star.Count].Way.Angle - star[i].Way.Angle) * 180 / MathF.PI;
                    return turn <= 0 ? turn + 360 : turn;
                }
                Vec2 Middle(int i) => Vec2.FromAngle(star[i].Way.Angle + Turn(i) / 2 * MathF.PI / 180);
                int first = Enumerable.Range(0, star.Count).OrderByDescending(i => MathF.Round(Turn(i) / 4)).ThenBy(i => Vec2.Dot(Middle(i), Boss.Facing)).First();
                for (int i = 0; i < star.Count; i++)
                {
                    if (i % 2 != run % 2) continue;
                    int k = (first + i) % star.Count;
                    spots.Add(new DeviceSpot(star[k].At, Middle(k), star[k].Length, Turn(k)));
                }
                return spots;
            }

            public override void Laid(Hazard hazard, BossBeat beat, int run)
            {
                if (!beat.Id.StartsWith("fault", StringComparison.Ordinal)) return;
                var crack = _tearing.FirstOrDefault(c => c.Torn == 0 && Vec2.Distance(c.Start, hazard.Position) < 0.05f && Vec2.Dot(c.Way, hazard.Direction) > 0.999f);
                if (crack != null) crack.Torn = hazard.Id;
            }

            public override void Landed(Hazard hazard, BossBeat beat, int run)
            {
                if (beat.Id.StartsWith("fault", StringComparison.Ordinal))
                {
                    _stale |= Cracks.RemoveAll(c => c.Torn == hazard.Id) > 0;
                    return;
                }
                if (!beat.Id.StartsWith("crack", StringComparison.Ordinal)) return;
                float back = beat.Out < 0 ? -beat.Out : 0;
                while (Cracks.Count >= MostCracks) Cracks.RemoveAt(0);
                Cracks.Add(new KnightCrack { At = hazard.Position + hazard.Direction * back, Way = hazard.Direction, Length = hazard.Size - back, Back = back, Since = World.Tick });
                _stale = true;
            }

            public override void Work(List<Player> fighters)
            {
                _stale |= Cracks.RemoveAll(c => World.Tick - c.Since > Ticks(CrackSeconds)) > 0;
                if (!_stale) return;
                _stale = false;
                var floor = World.FloorOf(Boss);
                foreach (var (x, y) in floor.Within(_ => true).ToList())
                {
                    var at = TileMap.Center(x, y);
                    floor.Set(x, y, Cracks.Any(c => Crosses(c, at)) ? BossFloor.Cracked : BossFloor.Clean);
                }
            }

            static bool Crosses(KnightCrack crack, Vec2 at)
            {
                var to = at - crack.At;
                float along = Vec2.Dot(to, crack.Way);
                return along >= (crack.Back > 0 ? -crack.Back : 0.6f) && along <= crack.Length && MathF.Abs(to.X * crack.Way.Y - to.Y * crack.Way.X) <= CrackShown;
            }

            public override void Forget()
            {
                Cracks.Clear();
                _tearing.Clear();
                _stale = false;
            }
        }
    }
}
