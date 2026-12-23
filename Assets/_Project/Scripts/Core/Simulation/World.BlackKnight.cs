using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The black knight's broken floor (Docs/BossRemake.md 4.1). His hammer does not only strike: a beat named crack leaves
    // the floor split where it lands. The split is no straight line: past the end of the blow it turns aside and runs on
    // to the wall by itself, hurting nobody, and it stays. What later blows make of it, by the beat's name:
    //   lip    the flagstones along either side of the newest splits are heaved up; on the split itself one stands safe
    //   slab   the flagstones lying between two splits of one blow drop, the widest first with every other one, then the rest
    //   fault  every split still there is torn open, wide, and is gone
    // He splits it toward whoever he is after, so where one stands is where a later blow will come up.
    public sealed partial class World
    {
        // Splits at once, how long one stays, and how much of a tile's middle it must cross to show.
        public const int MostCracks = 6;
        public const float CrackSeconds = 16;
        const float CrackShown = 0.42f;
        // One blow's splits start within this of each other.
        const float CrackHead = 0.6f;
        // How far a split gets in all, how sharply it turns where the blow ended, and how fast it runs on from there.
        const float CrackReach = 14, CrackBend = 26, CrackSpeed = 26;

        // How far from the middle of a split the stones beside it start to heave.
        const float LipFrom = 0.9f;

        internal sealed class KnightCrack
        {
            // From where he struck to where it turns, and from there to its end.
            public Vec2 At, Way, Elbow, Bent;
            public float Length, Rest;
            public long Since;
            // The mark under which it is tearing open.
            public int Torn;
            public Vec2 End => Elbow + Bent * Rest;
        }

        internal sealed class KnightFloor : BossDevice
        {
            public readonly List<KnightCrack> Cracks = new List<KnightCrack>();
            readonly List<KnightCrack> _tearing = new List<KnightCrack>();
            bool _stale;

            static bool Named(BossBeat beat, string name) => beat.Id.StartsWith(name, StringComparison.Ordinal);

            public override IReadOnlyList<DeviceSpot> Spots(BossBeat beat, int run, Player target)
            {
                if (Named(beat, "slab")) return Between(run);
                if (Named(beat, "lip")) return Beside(Newest(), beat.Width);
                _tearing.Clear();
                _tearing.AddRange(Cracks.Where(c => c.Torn == 0));
                return Along(_tearing, beat.Width);
            }

            // Those of the last blow.
            List<KnightCrack> Newest()
            {
                var newest = Cracks.LastOrDefault();
                return Cracks.Where(c => Vec2.Distance(c.At, newest.At) < CrackHead).ToList();
            }

            // Both legs drawn out until their outer edges meet, so that the turn has no notch.
            static List<DeviceSpot> Along(List<KnightCrack> cracks, float wide)
            {
                float meet = Meet(wide / 2);
                return cracks.SelectMany(c => new[] { new DeviceSpot(c.At, c.Way, c.Length + meet), new DeviceSpot(c.Elbow - c.Bent * meet, c.Bent, c.Rest + meet) }).ToList();
            }

            // How far past the turn two edges this far from the middle cross.
            static float Meet(float off) => off * MathF.Tan(CrackBend / 2 * MathF.PI / 180);

            // A band along either side of each, wide apart enough to stand on the split; on the outside of its turn the two
            // are drawn out until they meet.
            static List<DeviceSpot> Beside(List<KnightCrack> cracks, float wide)
            {
                var spots = new List<DeviceSpot>();
                foreach (var crack in cracks)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vec2 Off(Vec2 way) => new Vec2(-way.Y, way.X) * side * (LipFrom + wide / 2);
                        bool outside = Vec2.Dot(crack.Bent, new Vec2(-crack.Way.Y, crack.Way.X) * side) < 0;
                        float meet = outside ? Meet(LipFrom + wide) : 0;
                        spots.Add(new DeviceSpot(crack.At + Off(crack.Way), crack.Way, crack.Length + meet));
                        spots.Add(new DeviceSpot(crack.Elbow + Off(crack.Bent) - crack.Bent * meet, crack.Bent, crack.Rest + meet));
                    }
                return spots;
            }

            List<DeviceSpot> Between(int run)
            {
                var spots = new List<DeviceSpot>();
                // As they run in all, from the blow to the wall.
                var star = Newest().Select(c => (c.At, Way: (c.End - c.At).Normalized, Length: c.Length + c.Rest)).OrderBy(c => c.Way.Angle).ToList();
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
                if (!Named(beat, "fault")) return;
                var crack = _tearing.FirstOrDefault(c => c.Torn == 0 && Vec2.Distance(c.At, hazard.Position) < 0.05f && Vec2.Dot(c.Way, hazard.Direction) > 0.999f);
                if (crack != null) crack.Torn = hazard.Id;
            }

            public override void Landed(Hazard hazard, BossBeat beat, int run)
            {
                if (Named(beat, "fault"))
                {
                    _stale |= Cracks.RemoveAll(c => c.Torn == hazard.Id) > 0;
                    return;
                }
                if (!Named(beat, "crack")) return;
                while (Cracks.Count >= MostCracks) Cracks.RemoveAt(0);
                // All of one blow turn the same way, so that none runs into the next.
                var bent = Vec2.FromAngle(hazard.Direction.Angle + (hazard.Cause % 2 == 0 ? 1 : -1) * CrackBend * MathF.PI / 180);
                Cracks.Add(new KnightCrack
                {
                    At = hazard.Position, Way = hazard.Direction, Length = hazard.Size,
                    Elbow = hazard.Position + hazard.Direction * hazard.Size, Bent = bent, Rest = Math.Max(1, Math.Max(CrackReach, beat.Out < 0 ? CrackReach - beat.Out : 0) - hazard.Size),
                    Since = World.Tick,
                });
                _stale = true;
            }

            public override void Work(List<Player> fighters)
            {
                _stale |= Cracks.RemoveAll(c => World.Tick - c.Since > Ticks(CrackSeconds)) > 0;
                // Drawn a little further every other step while it runs.
                _stale |= World.Tick % 2 == 0 && Cracks.Any(c => Run(c) - 2 * CrackSpeed * TickSeconds < c.Rest);
                if (!_stale) return;
                _stale = false;
                var floor = World.FloorOf(Boss);
                foreach (var (x, y) in floor.Within(_ => true).ToList())
                {
                    var at = TileMap.Center(x, y);
                    floor.Set(x, y, Cracks.Any(c => Crosses(c.At, c.Way, 0.6f, c.Length, at) || Crosses(c.Elbow, c.Bent, 0, Math.Min(c.Rest, Run(c)), at)) ? BossFloor.Cracked : BossFloor.Clean);
                }
            }

            // How far past its turn it has got.
            float Run(KnightCrack crack) => (World.Tick - crack.Since) * TickSeconds * CrackSpeed;

            static bool Crosses(Vec2 from, Vec2 way, float least, float most, Vec2 at)
            {
                var to = at - from;
                float along = Vec2.Dot(to, way);
                return along >= least && along <= most && MathF.Abs(to.X * way.Y - to.Y * way.X) <= CrackShown;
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
