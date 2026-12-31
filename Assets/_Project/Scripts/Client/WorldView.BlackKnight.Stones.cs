using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The flagstones the black knight's hammer moves (KnightArt.Stone): those that jump up out of the floor where a
    // beat lands and sink back, and those that stay standing till they are broken or fall over (PropKind.Slab). ----
    sealed partial class WorldView
    {
        // A block coming up: how tall it gets, how long it stands and how long it takes to sink and to be gone.
        const float StoneUp = 0.07f, StoneStands = 0.38f, StoneSinks = 0.22f, StoneFades = 0.3f;
        const int MostStones = 150, StoneOrder = 37;
        // A standing one, in pixels: thin along the way its faces look, wide across it.
        const int SlabThin = 12, SlabWide = 30, SlabTall = 32;

        sealed class KnightStone
        {
            public SpriteRenderer Renderer;
            public Vector3 At;
            public float Born, Stands;
            public int Wide, Deep, Turn, Tall, Kind, Shown = -1;
            // Come down from the roof: it lies there at once, and does not jump.
            public bool Fell;
            public KnightArt.StoneGap Gap;
        }

        sealed class StandingSlab
        {
            public SpriteRenderer Renderer;
            public Vector3 At;
            public float Born, Struck = -9;
            public byte Health;
            public bool Seen;
            public int Shown = -1;
        }

        readonly List<KnightStone> _knightStones = new List<KnightStone>();
        readonly Dictionary<int, StandingSlab> _standing = new Dictionary<int, StandingSlab>();
        readonly List<(Vector3 At, float When)> _slabsFell = new List<(Vector3 At, float When)>();
        static readonly List<int> _standingGone = new List<int>();

        // For the playtests: flagstones up out of the floor now, and those left standing.
        public int KnightStonesUp => _knightStones.Count;
        public int KnightSlabsStanding => _standing.Count;

        static Sprite StoneSprite(int wide, int deep, int turn, int tall, KnightArt.StoneGap gap, int worn, int kind) =>
            Sprites.Centered($"knight/stone/{wide}/{deep}/{turn}/{tall}/{(int)gap}/{worn}/{kind}", () => KnightArt.Stone(wide, deep, turn, tall, gap, worn, kind));

        // One block, middle and size in tiles, turned to a way; a little smaller than its place, so that its gap shows.
        void RaiseStone(Vec2 middle, Vec2 way, float along, float across, int tall, KnightArt.StoneGap gap, float after, float stands = StoneStands, bool fell = false)
        {
            if (_knightStones.Count >= MostStones || !Feel.Bits) return;
            int x = Mathf.FloorToInt(middle.X), y = Mathf.FloorToInt(middle.Y);
            if (!_client.Map.InBounds(x, y) || _client.Map.IsSolid(x, y)) return;
            var (wide, deep, turn) = StoneLook(way, along, across);
            var renderer = Renderer(_root.transform, "Flagstone", null, Color.white);
            renderer.transform.localPosition = new Vector3(middle.X, middle.Y, 0);
            _knightStones.Add(new KnightStone
            {
                Renderer = renderer, At = new Vector3(middle.X, middle.Y, 0), Born = Time.time + after, Stands = stands, Wide = wide, Deep = deep, Turn = turn, Tall = tall,
                Kind = StoneKind(x, y), Gap = gap, Fell = fell,
            });
        }

        // How a block of this size lies as it is drawn, and which of the broken ones is laid at a tile.
        static (int Wide, int Deep, int Turn) StoneLook(Vec2 way, float along, float across)
        {
            int wide = Mathf.Max(6, Mathf.RoundToInt(along * Ppu / 4) * 4 - 4), deep = Mathf.Max(6, Mathf.RoundToInt(across * Ppu / 4) * 4 - 4);
            int turn = KnightArt.StoneTurnOf(way.Angle * Mathf.Rad2Deg);
            return (wide, deep, wide == deep ? turn % 8 : turn);
        }

        static int StoneKind(int x, int y) => (int)((uint)(x * 73856093 ^ y * 19349663) % 5);

        // The whole of a line's mark as blocks as deep as it is wide, up one after another from its start.
        void RaiseRow(HazardState hazard, int tall, KnightArt.StoneGap gap, float run, float stands = StoneStands, bool fell = false)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt(hazard.Size / Mathf.Max(1, hazard.Width)));
            float one = hazard.Size / count;
            for (int i = 0; i < count; i++) RaiseStone(hazard.Position + hazard.Direction * (one * (i + 0.5f)), hazard.Direction, one, hazard.Width, tall, gap, run * i / count, stands, fell);
        }

        // Small ones thrown up along both lips of a split.
        void RaiseLips(HazardState hazard, KnightArt.StoneGap gap, float run)
        {
            var side = new Vec2(-hazard.Direction.Y, hazard.Direction.X);
            const float apart = 1.5f;
            int count = Mathf.Max(1, Mathf.FloorToInt(hazard.Size / apart));
            for (int i = 0; i < count; i++)
            {
                float turn = (i & 1) == 0 ? 1 : -1, size = Random.Range(0.95f, 1.45f);
                RaiseStone(hazard.Position + hazard.Direction * ((i + 0.5f) * apart) + side * (turn * (hazard.Width / 2 - size / 2)), hazard.Direction, size, size, 8 + 4 * Random.Range(0, 3), gap, run * i / count);
            }
        }

        // Along a split the hammer's push runs down: low slabs of black floor tipped up one after another, red under them.
        void RaiseHeave(HazardState hazard, KnightArt.StoneGap gap, float run)
        {
            const float apart = 1.7f;
            int count = Mathf.Max(1, Mathf.FloorToInt((hazard.Size - 0.8f) / apart));
            for (int i = 0; i < count; i++)
            {
                float size = 1.1f + 0.25f * (i * 7 % 3);
                RaiseStone(hazard.Position + hazard.Direction * (0.8f + (i + 0.5f) * apart), Vec2.FromAngle(hazard.Direction.Angle + ((i & 1) == 0 ? 0.2f : -0.2f)), size, size, 4 + 4 * (i % 2), gap, run * (i + 1) / count, 0.16f);
            }
        }

        // Round the edge of a circle, as the floor jumps when the hammer comes down in the middle of it: none of them the
        // size or the height of the next.
        void RaiseRing(HazardState hazard, KnightArt.StoneGap gap)
        {
            for (int i = 0; i < RingCount(hazard); i++)
            {
                var (middle, way, size, odd) = RingStone(hazard, i);
                RaiseStone(middle, way, size, size, 8 + 4 * (odd % 3), gap, 0.05f + 0.012f * (odd % 3));
            }
        }

        static int RingCount(HazardState hazard) => Mathf.RoundToInt(2 * Mathf.PI * (hazard.Size - 1.1f) / 2.4f);

        static (Vec2 Middle, Vec2 Way, float Size, int Odd) RingStone(HazardState hazard, int i)
        {
            var way = Vec2.FromAngle(2 * Mathf.PI * i / RingCount(hazard));
            int odd = i * 5 % 7;
            float size = 1.55f + 0.13f * (odd % 4);
            return (hazard.Position + way * (hazard.Size - 0.1f - size / 2), Vec2.FromAngle(way.Angle + (odd - 3) * 0.05f), size, odd);
        }

        void DrawKnightStones()
        {
            KnightPlacesGo();
            KnightReads();
            float now = Time.time;
            for (int i = _knightStones.Count - 1; i >= 0; i--)
            {
                var stone = _knightStones[i];
                float age = now - stone.Born;
                if (age < 0)
                {
                    stone.Renderer.enabled = false;
                    continue;
                }
                float gone = StoneUp + stone.Stands + StoneSinks;
                if (age >= gone + StoneFades)
                {
                    Object.Destroy(stone.Renderer.gameObject);
                    _knightStones.RemoveAt(i);
                    continue;
                }
                // Thrown a little higher than it comes to rest, then down into the floor again, faster and faster.
                float high = stone.Fell ? 1 : age < StoneUp ? 1.35f * age / StoneUp : age < StoneUp + 0.09f ? 1.35f - 0.35f * (age - StoneUp) / 0.09f : 1;
                float sink = Mathf.Clamp01((age - StoneUp - stone.Stands) / StoneSinks);
                int tall = Mathf.RoundToInt(stone.Tall * high * (1 - sink * sink) / 4) * 4;
                if (tall != stone.Shown)
                {
                    stone.Shown = tall;
                    stone.Renderer.sprite = StoneSprite(stone.Wide, stone.Deep, stone.Turn, tall, stone.Gap, 0, stone.Kind);
                }
                stone.Renderer.enabled = true;
                // Its blow is over as it lands: the light goes out of its top and out of the gap under it straight away.
                float shade = Mathf.Lerp(1, 0.58f, Mathf.Clamp01((age - StoneUp) / 0.2f));
                stone.Renderer.color = new Color(shade, shade, shade * 1.04f, 1 - Mathf.Clamp01((age - gone) / StoneFades));
                stone.Renderer.sortingOrder = StoneOrder + Mathf.Clamp(Mathf.RoundToInt((_self.Position.y - stone.At.y) / 2) + 10, 0, 20);
            }
            _slabsFell.RemoveAll(f => now - f.When > 1);
            _standingGone.Clear();
            foreach (var pair in _standing)
            {
                var slab = pair.Value;
                if (slab.Seen)
                {
                    slab.Seen = false;
                    continue;
                }
                _standingGone.Add(pair.Key);
                Object.Destroy(slab.Renderer.gameObject);
                // One that fell over is told by its beat (KnightBeatLanded); one broken bursts where it stood.
                bool fell = false;
                foreach (var one in _slabsFell) fell |= (one.At - slab.At).sqrMagnitude < 1;
                if (fell) continue;
                Explode(slab.At + new Vector3(0, 0.6f, 0), 0.9f, FxRamp.Smoke);
                Chips(slab.At + new Vector3(0, 0.8f, 0), Vector3.up, FxRamp.Smoke, 9, 26, 360);
                Hear(Sound.Break, slab.At, 1);
            }
            foreach (int id in _standingGone) _standing.Remove(id);
        }

        // One of the stones left standing: up out of the floor on its edge, cracked as it is hit, rocking as it is about to
        // go over.
        bool DrawKnightSlab(PropState prop)
        {
            if (prop.Kind != PropKind.Slab) return false;
            var at = new Vector3(prop.Position.X, prop.Position.Y, 0);
            if (!_standing.TryGetValue(prop.Id, out var slab))
            {
                slab = new StandingSlab { Renderer = Renderer(_root.transform, "Slab", null, Color.white), At = at, Born = Time.time, Health = prop.Health };
                _standing[prop.Id] = slab;
                Explode(at, 0.7f, FxRamp.Smoke);
            }
            slab.Seen = true;
            slab.At = at;
            if (prop.Health < slab.Health)
            {
                slab.Struck = Time.time;
                Chips(at + new Vector3(0, 0.8f, 0), Vector3.up, FxRamp.Smoke, 3, 14, 160);
            }
            slab.Health = prop.Health;
            bool falls = false;
            var over = Vector3.zero;
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                if (Vec2.Distance(hazard.Position, prop.Position) > 0.5f || !(BeatOf(hazard) is BossBeat beat) || !beat.Id.StartsWith("topple", System.StringComparison.Ordinal) || BlowOf(hazard).Boss != KnightId) continue;
                falls = true;
                over = At3(hazard.Direction) * (0.35f * view.Progress * view.Progress);
            }
            float up = Mathf.Clamp01((Time.time - slab.Born) / 0.12f);
            int worn = prop.Health < 85 ? 2 : prop.Health < 170 ? 1 : 0;
            int turn = (prop.Order - 1) * 2 % KnightArt.StoneTurns, tall = Mathf.RoundToInt(SlabTall * up / 4) * 4;
            int look = ((turn * 64 + tall) * 4 + worn) * 2 + (falls ? 1 : 0);
            if (look != slab.Shown)
            {
                slab.Shown = look;
                slab.Renderer.sprite = StoneSprite(SlabThin, SlabWide, turn, tall, falls ? KnightArt.StoneGap.Red : KnightArt.StoneGap.Dark, worn, prop.Id % 3);
            }
            float shake = Time.time - slab.Struck < 0.12f ? Mathf.Sin(Time.time * 90) * 0.06f : falls ? Mathf.Sin(Time.time * 60) * 0.04f : 0;
            slab.Renderer.transform.localPosition = at + over + new Vector3(shake, 0, 0);
            slab.Renderer.sortingOrder = FootOrder(prop.Position.Y - prop.Radius * 0.5f);
            return true;
        }
    }
}
