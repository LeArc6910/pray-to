using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // Where the view looks during the titan's rift: the strips behind its stones are the only way out of each heat, and
    // drawn back to the middle of the hall they ran off the side of the screen (Docs/EffectReview/lava_titan.md, rift 2).
    sealed partial class WorldView
    {
        const string RiftId = "rift";
        // Kept clear between a strip and the side of the screen.
        const float RiftEdge = 0.7f;
        // How long the view stays by the strips of one heat once it has burnt: the next one's come within this.
        const float RiftStays = 0.9f;
        const float RiftLeans = 5;
        // Of a strip there is no room for, the least of it from the stone on that is worth going to.
        const float RiftLeast = 3;

        struct RiftStrip
        {
            public int Id;
            public Vector2 From, To;
            public float Half, Lands, Away;
        }

        // The nearest to the player first, as they were when they came up.
        readonly List<RiftStrip> _riftStrips = new List<RiftStrip>();
        Vector2 _riftLean;

        bool RiftGoesOn => FinisherStage == FinisherBeat.Gather && FinisherBoss == TitanId && _finisherAttack?.Id == RiftId;

        void SeeRiftStrip(HazardState hazard, float lands)
        {
            int at = _riftStrips.FindIndex(s => s.Id == hazard.Id);
            if (at >= 0) return;
            _riftStrips.RemoveAll(s => s.Lands <= Time.time);
            var from = new Vector2(hazard.Position.X, hazard.Position.Y);
            var way = new Vector2(hazard.Direction.X, hazard.Direction.Y).normalized;
            // As far as there is floor to stand on.
            float far = 0;
            while (far < hazard.Size && RiftFloor(from + way * (far + 0.5f))) far += 0.5f;
            var to = from + way * Mathf.Min(hazard.Size, Mathf.Max(far, RiftLeast));
            var self = new Vector2(_self.Position.x, _self.Position.y);
            float along = Mathf.Clamp(Vector2.Dot(self - from, way), 0, (to - from).magnitude);
            _riftStrips.Add(new RiftStrip { Id = hazard.Id, From = from, To = to, Half = hazard.Width / 2, Lands = lands, Away = (from + way * along - self).magnitude });
            _riftStrips.Sort((a, b) => a.Away != b.Away ? a.Away.CompareTo(b.Away) : a.Id.CompareTo(b.Id));
        }

        bool RiftFloor(Vector2 at)
        {
            int x = Mathf.FloorToInt(at.x), y = Mathf.FloorToInt(at.y);
            return _client.Map.InBounds(x, y) && !_client.Map.IsSolid(x, y);
        }

        // Once a frame: how far from the middle of the hall the view goes to have the strips in it.
        void LeanToRift(float deltaTime)
        {
            _riftStrips.RemoveAll(s => Time.time > s.Lands + RiftStays);
            if (!RiftGoesOn) _riftStrips.Clear();
            var wanted = Vector2.zero;
            if (_riftStrips.Count > 0)
            {
                var self = new Vector2(_self.Position.x, _self.Position.y);
                float tall = _camera.orthographicSize, wide = tall * _camera.aspect;
                // What FinisherFocus makes of the middle, and from there.
                var middle = new Vector2(
                    Mathf.Clamp(_finisherFocus.x, self.x - Mathf.Max(0, wide - FocusRoom), self.x + Mathf.Max(0, wide - FocusRoom)),
                    Mathf.Clamp(_finisherFocus.y, self.y - Mathf.Max(0, tall - FocusRoom), self.y + Mathf.Max(0, tall - FocusRoom)));
                wanted = RiftView(self, middle, new Vector2(wide, tall)) - middle;
            }
            _riftLean = Settings.ReduceMotion ? wanted : Vector2.Lerp(_riftLean, wanted, 1 - Mathf.Exp(-RiftLeans * deltaTime));
        }

        // The middle of a view of this half size, moved no further than it must be to hold the player and the nearest
        // strip, and then of each of the others as much as there is still room for.
        Vector2 RiftView(Vector2 self, Vector2 middle, Vector2 half)
        {
            Vector2 low = self - Vector2.one * FocusRoom, high = self + Vector2.one * FocusRoom;
            foreach (var strip in _riftStrips)
            {
                float length = (strip.To - strip.From).magnitude;
                var way = (strip.To - strip.From) / Mathf.Max(0.01f, length);
                var edge = new Vector2(Mathf.Abs(way.y), Mathf.Abs(way.x)) * strip.Half + Vector2.one * RiftEdge;
                for (float shown = length; shown >= Mathf.Min(RiftLeast, length); shown -= 0.5f)
                {
                    var end = Vector2.Lerp(strip.From, strip.To, shown / Mathf.Max(0.01f, length));
                    var (a, b) = (Vector2.Min(low, Vector2.Min(strip.From, end) - edge), Vector2.Max(high, Vector2.Max(strip.From, end) + edge));
                    if (b.x - a.x > half.x * 2 || b.y - a.y > half.y * 2) continue;
                    (low, high) = (a, b);
                    break;
                }
            }
            return new Vector2(Mathf.Clamp(middle.x, high.x - half.x, low.x + half.x), Mathf.Clamp(middle.y, high.y - half.y, low.y + half.y));
        }
    }
}
