using System;
using System.Collections.Generic;

namespace Game.Core
{
    // Step counts from the nearest target over open tiles, so enemies walk around walls toward players instead of
    // pressing into them. Diagonal steps are only allowed when both sides are open, so nothing cuts a corner.
    public sealed class FlowField
    {
        public const int Unreached = int.MaxValue;

        static readonly (int X, int Y)[] Neighbours =
        {
            (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1),
        };

        readonly TileMap _map;
        readonly int[] _distance;
        readonly Queue<(int X, int Y)> _queue = new Queue<(int X, int Y)>();

        // Blocking tiles a monster would rather break through than give up on (a base's built walls during a defense,
        // World.Defense.cs): counted open here. Null for none.
        public Func<int, int, bool> Through { get; set; }

        // What stepping onto a tile costs beyond the one step (a rift's placed wall: the blows it would take to break,
        // World.RiftDefense.cs). With it the field is laid by cost (the cheapest way, through walls or round them)
        // rather than by steps. Null for steps alone.
        public Func<int, int, int> Cost { get; set; }

        bool Blocks(int x, int y) => _map.BlocksMonsters(x, y) && (Through == null || !Through(x, y));

        public FlowField(TileMap map)
        {
            _map = map ?? throw new ArgumentNullException(nameof(map));
            _distance = new int[map.Width * map.Rows];
            Array.Fill(_distance, Unreached);
        }

        public void Build(IEnumerable<Vec2> targets, int maxDistance)
        {
            Array.Fill(_distance, Unreached);
            _queue.Clear();
            foreach (var target in targets)
            {
                int x = TileMap.Cell(target.X);
                int y = TileMap.Cell(target.Y);
                if (Blocks(x, y) || _distance[Index(x, y)] == 0) continue;
                _distance[Index(x, y)] = 0;
                _queue.Enqueue((x, y));
            }

            if (Cost != null)
            {
                BuildByCost(maxDistance);
                return;
            }
            while (_queue.Count > 0)
            {
                var (x, y) = _queue.Dequeue();
                int next = _distance[Index(x, y)] + 1;
                if (next > maxDistance) continue;
                foreach (var (dx, dy) in Neighbours)
                {
                    if (!CanStep(x, y, dx, dy) || _distance[Index(x + dx, y + dy)] <= next) continue;
                    _distance[Index(x + dx, y + dy)] = next;
                    _queue.Enqueue((x + dx, y + dy));
                }
            }
        }

        // Dijkstra from the targets already in the queue, each step 1 plus the tile's Cost.
        void BuildByCost(int maxDistance)
        {
            _heap.Clear();
            while (_queue.Count > 0)
            {
                var (x, y) = _queue.Dequeue();
                Push(0, x, y);
            }
            while (_heap.Count > 0)
            {
                var (distance, x, y) = Pop();
                if (distance > _distance[Index(x, y)]) continue;
                foreach (var (dx, dy) in Neighbours)
                {
                    if (!CanStep(x, y, dx, dy)) continue;
                    int next = distance + 1 + Math.Max(0, Cost(x + dx, y + dy));
                    if (next > maxDistance || _distance[Index(x + dx, y + dy)] <= next) continue;
                    _distance[Index(x + dx, y + dy)] = next;
                    Push(next, x + dx, y + dy);
                }
            }
        }

        readonly List<(int Distance, int X, int Y)> _heap = new List<(int, int, int)>();

        void Push(int distance, int x, int y)
        {
            _heap.Add((distance, x, y));
            int i = _heap.Count - 1;
            while (i > 0)
            {
                int parent = (i - 1) / 2;
                if (_heap[parent].Distance <= _heap[i].Distance) break;
                (_heap[parent], _heap[i]) = (_heap[i], _heap[parent]);
                i = parent;
            }
        }

        (int Distance, int X, int Y) Pop()
        {
            var top = _heap[0];
            _heap[0] = _heap[_heap.Count - 1];
            _heap.RemoveAt(_heap.Count - 1);
            int i = 0;
            while (true)
            {
                int left = 2 * i + 1, right = left + 1, least = i;
                if (left < _heap.Count && _heap[left].Distance < _heap[least].Distance) least = left;
                if (right < _heap.Count && _heap[right].Distance < _heap[least].Distance) least = right;
                if (least == i) break;
                (_heap[least], _heap[i]) = (_heap[i], _heap[least]);
                i = least;
            }
            return top;
        }

        public int DistanceAt(int x, int y) => _map.InBounds(x, y) ? _distance[Index(x, y)] : Unreached;

        // Toward the centre of the neighbouring tile that is closest to a target. Zero when there is no way or the
        // position is already on a target's tile.
        public Vec2 DirectionFrom(Vec2 position) => DirectionFrom(position, null);

        // The same for a body that may step only onto some tiles (a big one onto those with room for it, World.WayFor):
        // the closest of those, and zero when none of them is closer than where it stands (it waits there).
        public Vec2 DirectionFrom(Vec2 position, Func<int, int, bool> enter)
        {
            int x = TileMap.Cell(position.X);
            int y = TileMap.Cell(position.Y);
            int best = DistanceAt(x, y);
            if (best == Unreached || best == 0) return Vec2.Zero;

            int bestX = x;
            int bestY = y;
            foreach (var (dx, dy) in Neighbours)
            {
                if (!CanStep(x, y, dx, dy) || enter != null && !enter(x + dx, y + dy)) continue;
                int distance = DistanceAt(x + dx, y + dy);
                if (distance >= best) continue;
                best = distance;
                bestX = x + dx;
                bestY = y + dy;
            }
            return bestX == x && bestY == y ? Vec2.Zero : (TileMap.Center(bestX, bestY) - position).Normalized;
        }

        bool CanStep(int x, int y, int dx, int dy)
        {
            // Monsters follow it, so doors are walls here.
            if (Blocks(x + dx, y + dy)) return false;
            return dx == 0 || dy == 0 || (!Blocks(x + dx, y) && !Blocks(x, y + dy));
        }

        int Index(int x, int y) => y * _map.Width + x;
    }
}
