using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The black knight's two finishers (Docs/Bosses.md, Docs/BossUltimate.md). Their marks are the sheet's
    // (boss_beats.csv); here is where on the floor they lie, and where he himself comes down.
    //   leap       five knots zigzag down his long hall. He leaps at the knot nearest to whoever he is after, never twice
    //              running at the same one: whoever is after him leads him. The splits run from each knot he struck, then
    //              all the knots' own at once, and at the end the ground under every knot he was led to falls away. Led to
    //              three different ones and hitting no more than half of them, his hammer sticks and he is down.
    //   judgement  the hall as six plates of iron, two by three, turned over by pairs across its middle. Two are left at
    //              each of the first two turns and one at the third; over that one the great hammer comes, and what lies
    //              across from it, only just turned, is the one place it spares: the half of it by the wall.
    // Who steps out by the hall's way in is still in the fight for a few tiles (World.ArenaMargin), so both go on through it.
    public sealed partial class World
    {
        const string KnightLeap = "leap", KnightDoom = "judgement";
        public const float KnightLeapDown = 3, KnightDoomDown = 5;
        // How long he is off the ground before each knot, and how soon into the judgement he stands in the middle.
        public const float KnightAloft = 0.55f, KnightTakesPlace = 0.9f;
        public const int KnightKnots = 5;
        // The knots, as shares of the hall's half length and half width.
        const float KnotApart = 0.36f, KnotAside = 0.4f;
        // The ground that falls away outside a way in, as a circle just touching the hall's end.
        const float DoorFalls = 5.6f;

        static partial void BlackKnightUltimates(UltimateBook book)
        {
            // Each leap is a blow of its own, and so is the ground falling away.
            book.Add("black_knight", KnightLeap, new UltimateRule
            {
                Last = "fall", Anew = new[] { "knot2", "knot3", "fall" }, DownSeconds = KnightLeapDown,
                Broken = (world, boss, struck, party) => struck <= party / 2 && (boss.Device as KnightFloor)?.LedApart == true,
            });
            // And each turn of the plates, and the hammer.
            book.Add("black_knight", KnightDoom, new UltimateRule { Last = "hammer", Anew = new[] { "turn1", "turn2", "turn3", "hammer" }, DownSeconds = KnightDoomDown });
        }

        // The long way of a hall, and how far it goes along it and across: to its farthest tiles, not to the first pillar.
        internal static (Vec2 Along, float Long, float Wide) KnightHall(Boss boss)
        {
            var (x0, y0, x1, y1) = boss.Arena.Box;
            float right = MathF.Max(x1 + 1 - boss.Home.X, boss.Home.X - x0), up = MathF.Max(y1 + 1 - boss.Home.Y, boss.Home.Y - y0);
            return up >= right ? (new Vec2(0, 1), up, right) : (new Vec2(1, 0), right, up);
        }

        internal sealed partial class KnightFloor
        {
            // The knots he was led to, in order, by their numbers.
            readonly List<int> _led = new List<int>();
            Vec2 _from, _to;
            long _leaves = -1, _lands = -1;
            // Which side the plate the great hammer comes over is on, and which pair of corners is spared first.
            int _hammer = 1, _first = 1;

            internal bool LedApart => _led.Count == 3 && _led.Distinct().Count() == 3;
            internal IReadOnlyList<int> Led => _led;

            internal Vec2 Knot(int number)
            {
                var (along, far, wide) = KnightHall(Boss);
                var aside = new Vec2(-along.Y, along.X);
                int row = number - KnightKnots / 2;
                return Boss.Home + along * (row * far * KnotApart) + aside * ((number % 2 == 0 ? 1 : -1) * wide * KnotAside);
            }

            // How far a mark goes on past an end of the hall: as far as the fight does where there is a way out of it, and
            // no further than the wall where there is not.
            float Beyond(Vec2 way)
            {
                var (_, far, _) = KnightHall(Boss);
                var past = Boss.Home + way * (far + 0.5f);
                return World.Map.IsSolid(TileMap.Cell(past.X), TileMap.Cell(past.Y)) ? 0 : ArenaMargin + 1;
            }

            // The ways out: where each leaves the hall, and which way it goes.
            IEnumerable<(Vec2 At, Vec2 Way, float Goes)> WaysOut()
            {
                var (along, far, _) = KnightHall(Boss);
                for (int end = -1; end <= 1; end += 2)
                    if (Beyond(along * end) is float goes && goes > 0) yield return (Boss.Home + along * (end * far), along * end, goes);
            }

            static bool OwnGround(BossAttack attack) => attack.Id == KnightLeap || attack.Id == KnightDoom;

            // The floor is the finisher's: what glowed goes out, and what it leaves behind is struck at its end.
            void Takes(BossAttack attack)
            {
                foreach (var old in Glowing.ToList()) Darken(old);
                _led.Clear();
                _leaves = _lands = -1;
                _hammer = Boss.Score.Side;
                _first = Boss.Score.Any < 180 ? 1 : -1;
                if (attack.Id == KnightDoom) Leaps(Boss.Home, World.Tick + Ticks(KnightTakesPlace));
            }

            void Leaps(Vec2 to, long lands)
            {
                _to = World.LandingFor(Boss, to);
                _lands = lands;
                _leaves = lands - Ticks(KnightAloft);
            }

            // Off to the next knot, or to the middle.
            void Aloft()
            {
                if (_lands < 0 || World.Tick < _leaves) return;
                if (Boss.Score == null || World.Tick > _lands)
                {
                    _lands = -1;
                    return;
                }
                if (World.Tick == _leaves)
                {
                    _from = Boss.Position;
                    if (Vec2.Distance(_from, _to) > 0.5f) Boss.Facing = (_to - _from).Normalized;
                }
                Boss.Position = Vec2.Lerp(_from, _to, (World.Tick - _leaves) / (float)(_lands - _leaves));
            }

            IReadOnlyList<DeviceSpot> Grounds(BossBeat beat, Player target)
            {
                var (along, far, wide) = KnightHall(Boss);
                var aside = new Vec2(-along.Y, along.X);
                if (Named(beat, "knot"))
                {
                    int last = _led.Count == 0 ? -1 : _led[_led.Count - 1];
                    int next = Enumerable.Range(0, KnightKnots).Where(k => k != last).OrderBy(k => Vec2.Distance(Knot(k), target.Position)).First();
                    _led.Add(next);
                    Leaps(Knot(next), World.Tick + Ticks(beat.Tell));
                    return new[] { new DeviceSpot(Knot(next), along) };
                }
                if (beat.Id == "seam3") return Net();
                if (Named(beat, "seam")) return _led.Count == 0 ? Array.Empty<DeviceSpot>() : new[] { new DeviceSpot(Knot(_led[_led.Count - 1]), along) };
                if (Named(beat, "fall")) return _led.Distinct().Select(k => new DeviceSpot(Knot(k), along)).Concat(WaysOut().Select(o => new DeviceSpot(o.At + o.Way * DoorFalls, o.Way, DoorFalls))).ToArray();
                if (Named(beat, "leg"))
                {
                    // Down the middle both ways, and across it twice: six splits, and six plates between them.
                    var legs = new List<DeviceSpot> { new DeviceSpot(Boss.Home, along, far), new DeviceSpot(Boss.Home, along * -1, far) };
                    foreach (int row in new[] { 1, -1 })
                        foreach (int side in new[] { 1, -1 }) legs.Add(new DeviceSpot(Boss.Home + along * (row * far / 3), aside * side, wide));
                    return legs;
                }
                if (Named(beat, "turn"))
                {
                    // Of the plates by row and side: what stays as it was.
                    bool Stays(int row, int side) => beat.Id == "turn1" ? row * side == _first : beat.Id == "turn2" ? row * side == -_first : row == 0 && side == _hammer;
                    return Plates().Where(p => !Stays(p.Row, p.Side)).Select(p => p.Spot).ToArray();
                }
                if (Named(beat, "hammer"))
                {
                    // All but the half by the wall of the plate across from it.
                    var spots = Plates().Where(p => p.Row != 0 || p.Side == _hammer).Select(p => p.Spot).ToList();
                    float third = far / 3;
                    spots.Add(new DeviceSpot(Boss.Home + aside * (-_hammer * wide / 4) - along * third, along, 2 * third, wide / 2));
                    return spots;
                }
                return Array.Empty<DeviceSpot>();
            }

            // Every knot tied to the next, on to both ends of the hall, and to the wall on its far side.
            List<DeviceSpot> Net()
            {
                var (along, far, wide) = KnightHall(Boss);
                var spots = new List<DeviceSpot>();
                void Tie(Vec2 from, Vec2 to) => spots.Add(new DeviceSpot(from, (to - from).Normalized, Vec2.Distance(from, to)));
                for (int k = 0; k < KnightKnots; k++)
                {
                    var at = Knot(k);
                    var aside = new Vec2(-along.Y, along.X) * (k % 2 == 0 ? -1 : 1);
                    if (k + 1 < KnightKnots) Tie(at, Knot(k + 1));
                    spots.Add(new DeviceSpot(at, aside, wide * (1 + KnotAside)));
                }
                Tie(Knot(0), Boss.Home - along * far);
                Tie(Knot(KnightKnots - 1), Boss.Home + along * far);
                foreach (var (at, way, goes) in WaysOut()) spots.Add(new DeviceSpot(at, way, goes, 2 * wide));
                return spots;
            }

            // Two by three: row -1, 0, 1 down the hall, side -1 and 1 across it. A plate is a line as wide as it, and the end
            // ones go on through the way in.
            IEnumerable<(int Row, int Side, DeviceSpot Spot)> Plates()
            {
                var (along, far, wide) = KnightHall(Boss);
                var aside = new Vec2(-along.Y, along.X);
                float third = far / 3;
                for (int row = -1; row <= 1; row++)
                {
                    float before = row < 0 ? Beyond(along * -1) : 0, after = row > 0 ? Beyond(along) : 0;
                    for (int side = -1; side <= 1; side += 2)
                        yield return (row, side, new DeviceSpot(Boss.Home + aside * (side * wide / 2) + along * (row * 2 * third - third - before), along, before + 2 * third + after, wide));
                }
            }

            // What the finisher leaves split, for the blows after it: as many as he left before.
            void Leaves(BossBeat beat)
            {
                if (Fresh.Count > 0) return;
                int side = World.Tick % 2 == 0 ? 1 : -1;
                if (beat.Id == "fall")
                    foreach (int k in _led.Distinct())
                        for (int i = -1; i <= 1; i += 2) Split(Knot(k), Vec2.FromAngle(KnightHall(Boss).Along.Angle + i * MathF.PI / 4), 5.5f, side);
                else if (beat.Id == "hammer")
                    for (int i = 0; i < 6; i++) Split(Boss.Home, Vec2.FromAngle(i * MathF.PI / 3), 5.5f, side);
            }
        }
    }
}
