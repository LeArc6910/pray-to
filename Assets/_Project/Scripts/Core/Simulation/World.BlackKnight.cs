using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The black knight's broken floor (Docs/BossRemake.md 4.1). His hammer does not only strike: a beat named crack leaves
    // the floor split where it lands. The split is no straight line: past the end of the blow it turns aside and runs on
    // to the wall by itself, hurting nobody, and it stays for the whole fight. It glows till a later attack has run along
    // it, and lies dark from then on. What a beat makes of the splits, by its name:
    //   ride    the hammer runs along those earlier attacks left, to their turn and then on from it, and they go dark
    //   wave    squares of stone heaved up on every new split, one after another from the hammer to the wall
    //   red     the glow drawn in along every new split, from its far end to the hammer
    //   lip     the flagstones beside the newest splits come up square by square, left and right by turns
    //   slab    the flagstones between them come up as on a chessboard, and then those that had not
    //   blue    the same stones, the near ones first and the far ones after
    //   fault   every split of this attack is torn open, wide
    //   plate   the floor round him as a chessboard, one colour and then the other
    //   stand   stones heaved up beside a split that stay standing (PropKind.Slab), and stone likewise where it falls
    //   topple  every stone still standing falls over toward whoever he is after; where one was broken there is a gap
    // His leap comes down where the splits near his target meet.
    public sealed partial class World
    {
        // Splits an attack may leave and find, how many dark ones the floor keeps, and how much of a tile's middle one
        // must cross to show.
        public const int MostCracks = 6;
        public const int MostRiven = 14;
        // Of those left over his next attack runs along the newest so many, and of a blow's own the squares come up beside
        // the two nearest to whoever he is after: more marks at once than a snapshot takes would be seen late.
        public const int MostRidden = 4;
        public const int MostSlabs = 8;
        const float CrackShown = 0.42f;
        // One blow's splits start within this of each other.
        const float CrackHead = 0.6f;
        // How far a split gets in all, how sharply it turns where the blow ended, and how fast it runs on from there.
        const float CrackReach = 14, CrackBend = 26, CrackSpeed = 26;
        // How far from the middle of a split the stones beside it start, and how large the squares are.
        const float LipFrom = 0.9f, LipSide = 4.7f;
        const float NearStone = 4.2f, NearSide = 3.8f, FarStone = 9.4f, FarSide = 5.6f;
        const float PlateSide = 4.2f;
        // Standing stones: how far apart, how wide the lane one falls along, how long one stands, and its share of his health.
        const float SlabApart = 3.1f;
        public const float SlabSeconds = 12;
        const float SlabShare = 0.003f;
        public const float SlabRadius = 0.9f;
        // How far from his target the splits may meet for his leap to come down there.
        const float MeetReach = 4.5f;

        internal sealed class KnightCrack
        {
            // From where he struck to where it turns, and from there to its end.
            public Vec2 At, Way, Elbow, Bent;
            public float Length, Rest;
            public long Since;
            // Run along already: it only lies there.
            public bool Dark;
            public float Whole => Length + Rest;
            public Vec2 End => Elbow + Bent * Rest;
        }

        internal sealed class KnightFloor : BossDevice
        {
            public readonly List<KnightCrack> Cracks = new List<KnightCrack>();
            // Those this attack found glowing.
            readonly List<KnightCrack> _found = new List<KnightCrack>();
            // The marks of stones about to fall over.
            readonly Dictionary<int, BossProp> _falling = new Dictionary<int, BossProp>();
            // Which way the faces of the standing ones look, by their ids.
            readonly Dictionary<int, Vec2> _faces = new Dictionary<int, Vec2>();
            bool _stale, _aimed;

            static bool Named(BossBeat beat, string name) => beat.Id.StartsWith(name, StringComparison.Ordinal);

            IEnumerable<KnightCrack> Glowing => Cracks.Where(c => !c.Dark);
            List<KnightCrack> Fresh => Glowing.Where(c => !_found.Contains(c)).ToList();

            // He never lifts the hammer over whole ground: with nothing left to run along, it splits under its own weight.
            public override void Begins(BossAttack attack)
            {
                _aimed = false;
                _found.Clear();
                var glowing = Glowing.ToList();
                foreach (var old in glowing.Take(glowing.Count - MostRidden)) Darken(old);
                if (glowing.Count == 0)
                {
                    int side = World.Tick % 2 == 0 ? 1 : -1;
                    var way = new Vec2(-Boss.Facing.Y, Boss.Facing.X);
                    Split(Boss.Position, way, 5.5f, side);
                    Split(Boss.Position, way * -1, 5.5f, side);
                }
                _found.AddRange(Glowing);
            }

            public override IReadOnlyList<DeviceSpot> Spots(BossBeat beat, int run, Player target)
            {
                if (Named(beat, "ride")) return _found.Select(c => Leg(c, run % 2 == 1, beat.Width)).ToList();
                if (Named(beat, "wave")) return Stretches(Fresh, run, beat.Again, beat.Width);
                if (Named(beat, "red")) return Stretches(Fresh, beat.Again - 1 - run, beat.Again, beat.Width);
                if (Named(beat, "lip")) return Beside(Nearest(target), run);
                if (Named(beat, "slab")) return Between(Fresh, (far, i) => (far + i + run) % 2 == 0);
                if (Named(beat, "blue")) return Between(Fresh, (far, i) => far == run % 2);
                if (Named(beat, "plate")) return Board(run);
                if (Named(beat, "stand")) return Row(target);
                if (Named(beat, "topple")) return Standing().Select(p => new DeviceSpot(p.Position, Over(p, target))).ToList();
                return Fresh.SelectMany(c => new[] { Leg(c, false, beat.Width), Leg(c, true, beat.Width) }).ToList();
            }

            // One leg of a split, drawn out until its outer edge meets the other's, so that the turn has no notch.
            static DeviceSpot Leg(KnightCrack c, bool past, float wide)
            {
                float meet = wide / 2 * MathF.Tan(CrackBend / 2 * MathF.PI / 180);
                return past ? new DeviceSpot(c.Elbow - c.Bent * meet, c.Bent, c.Rest + meet) : new DeviceSpot(c.At, c.Way, c.Length + meet);
            }

            // A place so far along a split, and which way it runs there.
            static (Vec2 At, Vec2 Way) Along(KnightCrack c, float far) => far < c.Length ? (c.At + c.Way * far, c.Way) : (c.Elbow + c.Bent * (far - c.Length), c.Bent);

            // The same part of each of them, squared to the way it runs in its middle.
            static List<DeviceSpot> Stretches(IEnumerable<KnightCrack> cracks, int part, int parts, float wide) => cracks.Select(c =>
            {
                float one = c.Whole / parts;
                var (at, way) = Along(c, one * (part + 0.5f));
                return new DeviceSpot(at - way * one / 2, way, one, wide);
            }).ToList();

            static DeviceSpot Square(Vec2 middle, Vec2 way, float side) => new DeviceSpot(middle - way * side / 2, way, side, side);

            // The two of this attack's splits that run nearest to his target.
            List<KnightCrack> Nearest(Player target)
            {
                var to = target == null ? Boss.Facing : (target.Position - Boss.Position).Normalized;
                return Fresh.OrderByDescending(c => Vec2.Dot((c.End - c.At).Normalized, to)).Take(2).ToList();
            }

            // Squares down either side of each, every other one.
            static List<DeviceSpot> Beside(List<KnightCrack> cracks, int run)
            {
                var spots = new List<DeviceSpot>();
                foreach (var crack in cracks)
                    for (int side = -1; side <= 1; side += 2)
                        for (int i = 0; (i + 0.5f) * LipSide < crack.Whole; i++)
                        {
                            if ((i + (side + 1) / 2 + run) % 2 != 0) continue;
                            var (at, way) = Along(crack, (i + 0.5f) * LipSide);
                            spots.Add(Square(at + new Vec2(-way.Y, way.X) * side * (LipFrom + LipSide / 2), way, LipSide));
                        }
                return spots;
            }

            // The stones lying between two splits of one blow, a near row and a far one.
            static List<DeviceSpot> Between(List<KnightCrack> cracks, Func<int, int, bool> comes)
            {
                var spots = new List<DeviceSpot>();
                if (cracks.Count < 2) return spots;
                var head = cracks[cracks.Count - 1].At;
                // As they run in all, from the blow to the wall.
                var star = cracks.Where(c => Vec2.Distance(c.At, head) < CrackHead).Select(c => (c.End - c.At).Normalized.Angle).OrderBy(a => a).ToList();
                for (int far = 0; far < 2; far++)
                {
                    int count = 0;
                    for (int i = 0; i < star.Count; i++)
                    {
                        float turn = star[(i + 1) % star.Count] - star[i];
                        if (turn <= 0) turn += 2 * MathF.PI;
                        int stones = Math.Max(1, (int)MathF.Round(turn * 180 / MathF.PI / 60));
                        for (int s = 0; s < stones; s++, count++)
                            if (comes(far, count))
                            {
                                var way = Vec2.FromAngle(star[i] + turn * (s + 0.5f) / stones);
                                spots.Add(Square(head + way * (far == 0 ? NearStone : FarStone), way, far == 0 ? NearSide : FarSide));
                            }
                    }
                }
                return spots;
            }

            // Four by four round him, squared to the way he faces.
            List<DeviceSpot> Board(int run)
            {
                var spots = new List<DeviceSpot>();
                var way = Boss.Facing;
                var side = new Vec2(-way.Y, way.X);
                for (int x = 0; x < 4; x++)
                    for (int y = 0; y < 4; y++)
                        if ((x + y + run) % 2 == 0) spots.Add(Square(Boss.Position + way * ((x - 1.5f) * PlateSide) + side * ((y - 1.5f) * PlateSide), way, PlateSide));
                return spots;
            }

            // Three each beside the two splits that run nearest to his target, on the target's side of them.
            List<DeviceSpot> Row(Player target)
            {
                var spots = new List<DeviceSpot>();
                foreach (var crack in Nearest(target))
                    for (int i = 0; i < 3; i++)
                    {
                        var (at, way) = Along(crack, 3 + i * SlabApart);
                        var side = new Vec2(-way.Y, way.X);
                        if (Vec2.Dot(target.Position - at, side) < 0) side *= -1;
                        spots.Add(Square(at + side * (LipFrom + SlabApart / 2), way, SlabApart));
                    }
                return spots;
            }

            List<BossProp> Standing() => World._props.Where(p => p.Owner == Boss.Id && p.Kind == PropKind.Slab).ToList();

            // Which way its faces look, told with it so that it is drawn so: 1 to 8, an eighth of half a turn each, from 0
            // degrees round; its two faces are the same.
            static int FacingOf(Vec2 face) => 1 + (((int)MathF.Round(face.Angle * 8 / MathF.PI) % 8) + 8) % 8;

            // Squared to the way it stands: over its one face or the other, whichever is toward his target.
            Vec2 Over(BossProp slab, Player target)
            {
                if (!_faces.TryGetValue(slab.Id, out var way)) way = new Vec2(1, 0);
                return Vec2.Dot(target.Position - slab.Position, way) < 0 ? way * -1 : way;
            }

            public override void Laid(Hazard hazard, BossBeat beat, int run)
            {
                if (!Named(beat, "topple")) return;
                var slab = Standing().OrderBy(p => Vec2.Distance(p.Position, hazard.Position)).FirstOrDefault();
                if (slab != null) _falling[hazard.Id] = slab;
            }

            public override void Landed(Hazard hazard, BossBeat beat, int run)
            {
                if (Named(beat, "crack"))
                {
                    // All of one blow turn the same way, so that none runs into the next.
                    float reach = beat.Out < 0 ? CrackReach - beat.Out : CrackReach;
                    var fresh = Fresh;
                    if (fresh.Count >= MostCracks) Darken(fresh[0]);
                    Split(hazard.Position, hazard.Direction, hazard.Size, hazard.Cause % 2 == 0 ? 1 : -1, reach);
                }
                else if (Named(beat, "ride") || Named(beat, "red"))
                {
                    if (run < beat.Again - 1) return;
                    foreach (var crack in _found) Darken(crack);
                    _found.Clear();
                }
                else if (Named(beat, "stand") || Named(beat, "stone"))
                {
                    var standing = Standing();
                    if (standing.Count >= MostSlabs) World._props.Remove(standing[0]);
                    var middle = hazard.Position + hazard.Direction * hazard.Size / 2;
                    var slab = World.RaiseProp(Boss, PropKind.Slab, middle, SlabSeconds, Math.Max(1, Boss.MaxHealth * SlabShare));
                    if (slab == null) return;
                    var face = new Vec2(-hazard.Direction.Y, hazard.Direction.X);
                    _faces[slab.Id] = face;
                    slab.Order = FacingOf(face);
                }
                else if (_falling.TryGetValue(hazard.Id, out var fallen))
                {
                    _falling.Remove(hazard.Id);
                    _faces.Remove(fallen.Id);
                    World._props.Remove(fallen);
                }
            }

            void Split(Vec2 at, Vec2 way, float length, int side, float reach = CrackReach)
            {
                Cracks.Add(new KnightCrack
                {
                    At = at, Way = way, Length = length, Elbow = at + way * length, Bent = Vec2.FromAngle(way.Angle + side * CrackBend * MathF.PI / 180),
                    Rest = Math.Max(1, reach - length), Since = World.Tick,
                });
                _stale = true;
            }

            void Darken(KnightCrack crack)
            {
                crack.Dark = true;
                _stale = true;
                while (Cracks.Count(c => c.Dark) > MostRiven) Cracks.Remove(Cracks.First(c => c.Dark));
            }

            // Where two glowing splits meet or cross, nearest to a spot and not too far from it.
            internal Vec2? Meeting(Vec2 near)
            {
                Vec2? best = null;
                void Try(Vec2 at)
                {
                    if (Vec2.Distance(at, near) < (best is Vec2 was ? Vec2.Distance(was, near) : MeetReach)) best = at;
                }
                var legs = Glowing.SelectMany(c => new[] { (c.At, To: c.Elbow), (At: c.Elbow, To: c.End) }).ToList();
                for (int i = 0; i < legs.Count; i++)
                    for (int k = i + 1; k < legs.Count; k++)
                    {
                        Vec2 a = legs[i].To - legs[i].At, b = legs[k].To - legs[k].At, off = legs[k].At - legs[i].At;
                        float cross = a.X * b.Y - a.Y * b.X;
                        if (Vec2.Distance(legs[i].At, legs[k].At) < CrackHead) Try(legs[i].At);
                        if (MathF.Abs(cross) < 0.01f) continue;
                        float s = (off.X * b.Y - off.Y * b.X) / cross, t = (off.X * a.Y - off.Y * a.X) / cross;
                        if (s >= 0 && s <= 1 && t >= 0 && t <= 1) Try(legs[i].At + a * s);
                    }
                return best;
            }

            // Once at the start of each leap: the mark and the landing both go where the splits meet.
            void AimLeap(List<Player> fighters)
            {
                if (_aimed || Boss.State != BossState.Telegraph || Boss.Attack?.Shape != AttackShape.Leap) return;
                var mark = World._hazards.LastOrDefault(h => h.Source == Boss.Id && h.Beat == 0 && h.Shape == HazardShape.Circle);
                if (mark == null) return;
                _aimed = true;
                if (!(Meeting(mark.Position) is Vec2 at)) return;
                at = World.LandingFor(Boss, at);
                mark.Position = at;
                Boss.LandAt = at;
            }

            public override void Work(List<Player> fighters)
            {
                AimLeap(fighters);
                // Broken before it came down: nothing falls there.
                foreach (var (id, slab) in _falling.Select(f => (f.Key, f.Value)).ToList())
                    if (!World._props.Contains(slab) || World._hazards.All(h => h.Id != id))
                    {
                        _falling.Remove(id);
                        World._hazards.RemoveAll(h => h.Id == id);
                    }
                // Drawn a little further every other step while it runs.
                _stale |= World.Tick % 2 == 0 && Cracks.Any(c => Run(c) - 2 * CrackSpeed * TickSeconds < c.Rest);
                if (!_stale) return;
                _stale = false;
                var floor = World.FloorOf(Boss);
                foreach (var (x, y) in floor.Within(_ => true).ToList())
                {
                    var at = TileMap.Center(x, y);
                    bool dark = false, glows = false;
                    foreach (var c in Cracks)
                        if (!(c.Dark ? dark : glows) && (Crosses(c.At, c.Way, 0.6f, c.Length, at) || Crosses(c.Elbow, c.Bent, 0, Math.Min(c.Rest, Run(c)), at)))
                            if (c.Dark) dark = true;
                            else glows = true;
                    floor.Set(x, y, glows ? BossFloor.Cracked : dark ? BossFloor.Riven : BossFloor.Clean);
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
                _found.Clear();
                _falling.Clear();
                _faces.Clear();
                _stale = false;
            }
        }
    }
}
