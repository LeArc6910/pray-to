using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- What the black knight's marks need said beside their fill (KnightFill; the external review,
    // Docs/EffectReview/black_knight.md): the piece of a border nearest to one's own feet over every effect, what comes
    // down where the roof falls, his flagstones stirring under a blow still to come, and where the leap lands when that is
    // out of the picture. All of it is laid anew each frame. ----
    sealed partial class WorldView
    {
        const float NearReach = 2.2f, NearHalf = 1.1f, NearStep = 0.125f, NearStays = 0.35f, SlabFalls = 0.16f, SlabFrom = 5;
        const int NearOrder = ReadsBodyOrder - 1;

        readonly List<SpriteRenderer> _knightPieces = new List<SpriteRenderer>();
        readonly List<(HazardState State, float When)> _knightRims = new List<(HazardState State, float When)>();
        readonly List<(Vector3 At, int Number, float Lands, bool Sure)> _knightFalls = new List<(Vector3 At, int Number, float Lands, bool Sure)>();
        readonly List<Vector3> _knightTags = new List<Vector3>();
        int _knightPiece;
        // Him, while the sign of the leap stands over him.
        Body _knightSign;

        SpriteRenderer KnightPiece(Sprite sprite, Vector3 at, int order, Color color, float scale = 1, float turn = 0)
        {
            if (_knightPiece == _knightPieces.Count) _knightPieces.Add(Renderer(_root.transform, "Knight reads", null, Color.white));
            var piece = _knightPieces[_knightPiece++];
            piece.enabled = true;
            piece.sprite = sprite;
            piece.color = color;
            piece.sortingOrder = order;
            piece.transform.localPosition = at;
            piece.transform.localScale = new Vector3(scale, scale, 1);
            piece.transform.localRotation = Quaternion.Euler(0, 0, turn);
            return piece;
        }

        void KnightReads()
        {
            _knightPiece = 0;
            float now = Time.time;
            if (_bossInView?.Id == KnightId && _self != null)
            {
                foreach (var view in _client.Hazards())
                {
                    var hazard = view.State;
                    if (!(BeatOf(hazard) is BossBeat beat) || BlowOf(hazard).Boss != KnightId) continue;
                    if (BlowOf(hazard).Attack == "rubble" && beat.Id.StartsWith("stone", System.StringComparison.Ordinal)) RoofComes(hazard, view.Progress);
                    if (BlowOf(hazard).Attack == "quake" && hazard.Shape == HazardShape.Circle) FloorStirs(hazard, view.Progress);
                }
                foreach (var read in _reads.Values)
                    if (read.Seen && read.Next && !read.Safe && read.GoneAt < 0 && BlowOf(read.State).Boss == KnightId) NearBorder(read.State, 1);
                _knightRims.RemoveAll(r => now - r.When > NearStays);
                foreach (var rim in _knightRims) NearBorder(rim.State, 1 - (now - rim.When) / NearStays);
                LeapTags(now);
                if (_knightSign != null) LeapShadow(now);
            }
            for (int i = _knightPiece; i < _knightPieces.Count; i++) _knightPieces[i].enabled = false;
        }

        // How long the border of a mark is, and where it is so far along it, with the way out of it.
        static float BorderLong(HazardState hazard) => hazard.Shape switch
        {
            HazardShape.Circle => 2 * Mathf.PI * hazard.Size,
            HazardShape.Cone => hazard.Size * (2 + hazard.Width * Mathf.Deg2Rad),
            HazardShape.Line => 2 * (hazard.Size + hazard.Width),
            _ => 0,
        };

        static Vector3 BorderAt(HazardState hazard, float s, out Vector3 outward)
        {
            var at = At3(hazard.Position);
            float way = hazard.Direction.Angle;
            Vector3 Way(float angle) => new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
            if (hazard.Shape == HazardShape.Circle) return at + (outward = Way(s / hazard.Size)) * hazard.Size;
            if (hazard.Shape == HazardShape.Cone)
            {
                float half = hazard.Width * Mathf.Deg2Rad / 2, arc = 2 * half * hazard.Size;
                if (s < hazard.Size)
                {
                    outward = Way(way - half - Mathf.PI / 2);
                    return at + Way(way - half) * s;
                }
                s -= hazard.Size;
                if (s < arc) return at + (outward = Way(way - half + s / hazard.Size)) * hazard.Size;
                outward = Way(way + half + Mathf.PI / 2);
                return at + Way(way + half) * Mathf.Max(0, hazard.Size - (s - arc));
            }
            Vector3 along = Way(way), side = Way(way + Mathf.PI / 2);
            float wide = hazard.Width / 2;
            if (s < hazard.Size) return at + along * s + (outward = -side) * wide;
            s -= hazard.Size;
            if (s < hazard.Width) return at + (outward = along) * hazard.Size + side * (s - wide);
            s -= hazard.Width;
            if (s < hazard.Size) return at + along * (hazard.Size - s) + (outward = side) * wide;
            s -= hazard.Size;
            outward = -along;
            return at + side * (wide - s);
        }

        static bool Within(HazardState hazard, Vector3 at, float inset)
        {
            var off = new Vec2(at.x, at.y) - hazard.Position;
            if (hazard.Shape == HazardShape.Circle) return off.Length < hazard.Size - inset;
            if (hazard.Shape == HazardShape.Line)
            {
                float along = off.X * hazard.Direction.X + off.Y * hazard.Direction.Y, side = off.Y * hazard.Direction.X - off.X * hazard.Direction.Y;
                return along > inset && along < hazard.Size - inset && Mathf.Abs(side) < hazard.Width / 2 - inset;
            }
            if (hazard.Shape != HazardShape.Cone || off.Length > hazard.Size - inset) return false;
            float half = hazard.Width / 2 - Mathf.Rad2Deg * inset / Mathf.Max(inset, off.Length);
            return Mathf.Abs(Mathf.DeltaAngle(off.Angle * Mathf.Rad2Deg, hazard.Direction.Angle * Mathf.Rad2Deg)) < half;
        }

        // The border of the next blow where it passes one's own feet: light, with a dark line outside of it, and none where
        // another mark that lands with it covers it.
        void NearBorder(HazardState hazard, float alpha)
        {
            float whole = BorderLong(hazard), best = NearReach;
            if (whole <= 0) return;
            var feet = _self.Position - new Vector3(0, _self.Feet, 0);
            int near = -1, count = Mathf.FloorToInt(whole / NearStep);
            for (int i = 0; i < count; i += 2)
            {
                float far = (BorderAt(hazard, i * NearStep, out _) - feet).magnitude;
                if (far < best) (best, near) = (far, i);
            }
            if (near < 0) return;
            int half = Mathf.RoundToInt(NearHalf / NearStep);
            float px = 1f / Sprites.PixelsPerUnit;
            alpha *= Mathf.Clamp01((NearReach - best) / 0.5f);
            for (int i = near - half; i <= near + half; i++)
            {
                var at = BorderAt(hazard, (i % count + count) % count * NearStep, out var outward);
                int x = Mathf.FloorToInt(at.x), y = Mathf.FloorToInt(at.y);
                if (!_client.Map.InBounds(x, y) || _client.Map.IsSolid(x, y)) continue;
                bool covered = false;
                foreach (var other in _reads.Values)
                    if (other.Seen && !other.Safe && other.GoneAt < 0 && other.State.Id != hazard.Id && Mathf.Abs(other.State.TicksLeft - hazard.TicksLeft) <= 2) covered |= Within(other.State, at, 0.06f);
                if (covered) continue;
                float ends = alpha * Mathf.Clamp01((half + 1 - Mathf.Abs(i - near)) / 4f);
                KnightPiece(Shapes.Square, Snapped(at - outward * px, px), NearOrder, new Color(1, 0.96f, 0.86f, ends), 2 * px);
                KnightPiece(Shapes.Square, Snapped(at + outward * px, px), NearOrder, new Color(0.05f, 0.04f, 0.06f, 0.85f * ends), 2 * px);
            }
        }

        static Vector3 Snapped(Vector3 at, float px) => new Vector3(Mathf.Round(at.x / px) * px, Mathf.Round(at.y / px) * px, 0);

        static float Hashed(int a, int b, int c)
        {
            uint h = (uint)(a * 73856093 ^ b * 19349663 ^ c * 83492791);
            h = (h ^ h >> 13) * 1274126177;
            return ((h ^ h >> 16) & 0xffff) / 65536f;
        }

        // Under a roof about to come down: grit first, thicker and thicker, then the slab itself for the last moment.
        void RoofComes(HazardState hazard, float progress)
        {
            float px = 1f / Sprites.PixelsPerUnit, now = Time.time, left = (1 - progress) * hazard.Duration / World.TicksPerSecond;
            var at = At3(hazard.Position);
            var along = At3(hazard.Direction);
            var side = new Vector3(-along.y, along.x, 0);
            int grains = Feel.Bits ? 4 + Mathf.RoundToInt(4 * progress) : 0;
            for (int i = 0; i < grains; i++)
            {
                const float falls = 0.34f, lies = 0.16f;
                float t = now / (falls + lies) + 0.37f * i;
                int turn = Mathf.FloorToInt(t);
                t = (t - turn) * (falls + lies);
                var spot = at + along * (hazard.Size * (0.12f + 0.76f * Hashed(hazard.Id, i, turn))) + side * (hazard.Width * (0.76f * Hashed(hazard.Id, i + 40, turn) - 0.38f));
                if (t < falls && !Settings.ReduceMotion)
                {
                    float up = 2.6f * (1 - t / falls * (t / falls));
                    for (int k = 0; k < 2; k++) KnightPiece(Shapes.Square, Snapped(spot + new Vector3(0, up + 3 * k * px, 0), px), FxOverOrder - 1, k == 0 ? new Color(0.86f, 0.82f, 0.78f, 0.95f) : new Color(0.62f, 0.58f, 0.58f, 0.6f), 2 * px);
                }
                else if (t >= falls)
                    for (int k = -1; k <= 1; k += 2)
                        KnightPiece(Shapes.Square, Snapped(spot + new Vector3(k * (2 + 30 * (t - falls)) * px, px, 0), px), FxOverOrder - 1, new Color(0.72f, 0.68f, 0.66f, 0.85f * (1 - (t - falls) / lies)), 2 * px);
            }
            if (left > SlabFalls || Settings.ReduceMotion) return;
            float down = 1 - left / SlabFalls;
            int count = Mathf.Max(1, Mathf.RoundToInt(hazard.Size / Mathf.Max(1, hazard.Width)));
            float one = hazard.Size / count;
            for (int i = 0; i < count; i++)
            {
                var middle = hazard.Position + hazard.Direction * (one * (i + 0.5f));
                int x = Mathf.FloorToInt(middle.X), y = Mathf.FloorToInt(middle.Y);
                if (!_client.Map.InBounds(x, y) || _client.Map.IsSolid(x, y)) continue;
                var (wide, deep, turn) = StoneLook(hazard.Direction, one, hazard.Width);
                KnightPiece(StoneSprite(wide, deep, turn, 0, KnightArt.StoneGap.Dark, 0, StoneKind(x, y)), At3(middle), StoneOrder - 1, new Color(0, 0, 0, 0.7f), 1 - 0.12f * down);
                KnightPiece(StoneSprite(wide, deep, turn, 16, KnightArt.StoneGap.Dark, 0, StoneKind(x, y)), At3(middle) + new Vector3(0, SlabFrom * (1 - down * down), 0), FxOverOrder - 2, Color.white);
            }
        }

        // The stones that will jump round his blow stir in their places before it, and show the dark under them.
        void FloorStirs(HazardState hazard, float progress)
        {
            if (!Feel.Bits || progress < 0.12f) return;
            for (int i = 0; i < RingCount(hazard); i++)
            {
                var (middle, way, size, odd) = RingStone(hazard, i);
                int x = Mathf.FloorToInt(middle.X), y = Mathf.FloorToInt(middle.Y);
                if (!_client.Map.InBounds(x, y) || _client.Map.IsSolid(x, y)) continue;
                var (wide, deep, turn) = StoneLook(way, size, size);
                bool up = Settings.ReduceMotion || Mathf.Repeat(Time.time * (3 + 4 * progress) + odd * 0.31f, 1) < 0.5f;
                KnightPiece(StoneSprite(wide, deep, turn, up ? 4 : 0, KnightArt.StoneGap.Dark, 0, StoneKind(x, y)), At3(middle), StoneOrder - 1, new Color(1, 1, 1, 0.8f * Mathf.Clamp01((progress - 0.12f) / 0.15f)));
            }
        }

        static Sprite TagSprite(int number, int way) => Sprites.Centered($"fx/knightdeep/tag{number}/{way}", () => KnightDeepArt.Tag(number, way));

        // Where he comes down next and in what order: the number at the middle of the mark, and one that is out of the
        // picture held at its edge with an arrow the way it is. Only the first of them is bright.
        void LeapTags(float now)
        {
            _knightFalls.Clear();
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                if (SceneOf(hazard) != _knightDeep || !(BeatOf(hazard) is BossBeat beat)) continue;
                bool falls = _knightDeep.Last(beat);
                if (!falls && !beat.Id.StartsWith("knot", System.StringComparison.Ordinal)) continue;
                int number = falls ? 4 : beat.Id[beat.Id.Length - 1] - '0';
                // One outside of the way in is not of this floor.
                if (number is < 1 or > 4 || !_knightDeep.Inside(At3(hazard.Position))) continue;
                _knightFalls.Add((At3(hazard.Position), number, now + (1 - view.Progress) * hazard.Duration / World.TicksPerSecond, true));
            }
            if (_knightDeep.Nears(out var near, out int its)) _knightFalls.Add((near, its, now + 60, false));
            if (_knightFalls.Count == 0) return;
            float first = float.MaxValue;
            foreach (var fall in _knightFalls) first = Mathf.Min(first, fall.Lands);
            _knightTags.Clear();
            var middle = _camera.transform.position - _root.transform.position;
            float high = _camera.orthographicSize, wide = high * _camera.aspect;
            // Clear of what the screen keeps along its top and bottom.
            float left = Mathf.Max(0.5f, wide - 0.9f), up = Mathf.Max(0.5f, high - Mathf.Max(1.6f, high * 0.24f));
            foreach (var fall in _knightFalls)
            {
                var off = fall.At - middle;
                bool outside = Mathf.Abs(off.x) > left || Mathf.Abs(off.y) > up;
                var at = new Vector3(Mathf.Clamp(off.x, -left, left), Mathf.Clamp(off.y, -up, up), 0);
                int way = outside ? (Mathf.RoundToInt(Mathf.Atan2(off.y - at.y, off.x - at.x) * Mathf.Rad2Deg / 22.5f) % 16 + 16) % 16 : -1;
                // Two the same way stand beside each other.
                for (int tries = 0; outside && tries < 4 && _knightTags.Exists(t => (t - at).sqrMagnitude < 1.6f); tries++)
                    if (Mathf.Abs(off.y) > up) at.x += at.x > 0 ? -1.4f : 1.4f; else at.y += at.y > 0 ? -1.4f : 1.4f;
                _knightTags.Add(at);
                bool bright = fall.Lands < first + 0.05f;
                float beats = Settings.ReduceMotion || !bright || !fall.Sure ? 1 : 1 + 0.08f * Mathf.Sin(now * 11);
                var color = bright && fall.Sure ? Color.white : new Color(0.62f, 0.56f, 0.56f, 0.8f);
                float px = 1f / Sprites.PixelsPerUnit;
                KnightPiece(TagSprite(fall.Number, way), Snapped(middle + at, px), NearOrder, color, beats);
            }
        }

        // Under the sign of the leap, before the floor has changed: a shadow going down from him to where he will come down.
        void LeapShadow(float now)
        {
            var body = _knightSign;
            var from = body.Position + new Vector3(0, body.Top + 0.1f, 0);
            var to = _knightDeep.Nears(out var near, out _) ? near : _self.Position - new Vector3(0, _self.Feet, 0);
            var way = to - from;
            way *= Mathf.Min(1, 3.4f / Mathf.Max(0.1f, way.magnitude));
            float u = Settings.ReduceMotion ? 0.7f : Mathf.Repeat((now - body.BossSince) / 0.55f, 1);
            KnightPiece(Sprites.Centered("fx/knightdeep/falls", KnightDeepArt.Falls), from + way * (u * u), 20999, new Color(1, 1, 1, Mathf.Clamp01(u * 5) * Mathf.Clamp01((1 - u) * 4)), 0.6f + 0.6f * u);
        }
    }
}
