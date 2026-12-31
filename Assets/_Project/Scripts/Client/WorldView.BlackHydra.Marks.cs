using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // The black hydra's safe and dangerous ground where they lie on each other (Docs/EffectReview/black_hydra.md). In its
    // finishers a green place keeps off one blow over all the lake and nothing else: it shares that blow's cause and lands
    // with it. Whatever else is on its way strikes inside the green as well. So:
    // - the blow it keeps off is left out of the green, which is then clear floor;
    // - any other mark that lands first cuts its own shape out of the green, but for a dotted edge that tells where to
    //   go back to; one that lands later cuts only its own edge out of it;
    // - over green the one that lands first is alone, with no red of the great blow under it, so it is filled deeper:
    //   the ground there must not look safer than the ground about it;
    // - what comes after another blow over all the lake waits for that one, its green told by a dotted edge alone.
    sealed partial class WorldView
    {
        // Ticks a green place and its blow may lie apart in what a client is told.
        const int HydraWith = 2;

        // What of a mark's own picture is left out, by pixel: 1 all, 2 its filling but not its edge,
        // 4 its filling and every other bit of its edge. 5 is not left out but filled deeper.
        sealed class HydraGround
        {
            public int Key;
            public bool Waits;
            public byte[] Out;
        }

        readonly Dictionary<int, HydraGround> _hydraGround = new Dictionary<int, HydraGround>();
        readonly List<HazardState> _hydraSafe = new List<HazardState>();
        float _hydraSafeAt = -1;

        static bool IsHydraSafe(HazardState hazard) => hazard.Warning == AttackWarning.Safe && (hazard.Shape == HazardShape.Cone || hazard.Shape == HazardShape.Circle);
        static bool HydraSpares(HazardState safe, HazardState blow) => TakesCrater(blow) && safe.Cause == blow.Cause && Mathf.Abs(safe.TicksLeft - blow.TicksLeft) <= HydraWith;

        void SortHydraGround()
        {
            if (_hydraSafeAt == Time.time) return;
            _hydraSafeAt = Time.time;
            _hydraSafe.Clear();
            foreach (var view in _client.Hazards())
                if (IsHydraSafe(view.State) && BlowOf(view.State).Boss == HydraId) _hydraSafe.Add(view.State);
            if (_hydraGround.Count == 0) return;
            _greatGone.Clear();
            foreach (var pair in _hydraGround) if (!_marks.ContainsKey(pair.Key)) _greatGone.Add(pair.Key);
            foreach (int id in _greatGone) _hydraGround.Remove(id);
        }

        // Behind another blow over all of the lake?
        bool HydraWaits(HazardState hazard)
        {
            foreach (var live in _greatLive) if (live.Id != hazard.Id && TakesCrater(live) && live.TicksLeft < hazard.TicksLeft - HydraWith) return true;
            return false;
        }

        // What the mark has to do with the others now. True when its picture must be written again.
        bool ReadyHydraGround(ShapeLayer layer, HazardState hazard)
        {
            if (hazard.FromMonster || BlowOf(hazard).Boss != HydraId) return false;
            bool safe = IsHydraSafe(hazard), whole = !safe && TakesCrater(hazard);
            if (!safe && !IsGreatLive(hazard.Id)) return false;
            SortHydraGround();
            if (!_hydraGround.TryGetValue(hazard.Id, out var ground)) _hydraGround[hazard.Id] = ground = new HydraGround();
            bool waits = (safe || whole) && HydraWaits(hazard);
            if (whole) layer.Renderer.color = waits ? Color.clear : Color.white;
            int key = waits ? 3 : 17;
            if (!waits)
            {
                if (whole || safe) foreach (var other in _hydraSafe) if (other.Id != hazard.Id && (whole ? HydraSpares(other, hazard) : SafeTogether(hazard, other))) key = key * 31 + other.Id;
                if (!whole)
                    foreach (var other in _greatLive)
                    {
                        int order = HydraOrder(hazard, other, safe);
                        if (order != 0) key = (key * 31 + other.Id) * 31 + order;
                    }
                if (!whole && !safe) foreach (var other in _hydraSafe) if (HydraOver(hazard, other)) key = (key * 31 + other.Id) * 31 + 5;
            }
            if (key == ground.Key) return false;
            (ground.Key, ground.Waits) = (key, waits);
            if (waits || key == 17)
            {
                ground.Out = null;
                return true;
            }
            var field = layer.Field;
            if (ground.Out == null) ground.Out = new byte[field.Width * field.Height];
            else System.Array.Clear(ground.Out, 0, ground.Out.Length);
            if (whole || safe)
                foreach (var other in _hydraSafe)
                {
                    if (other.Id == hazard.Id) continue;
                    if (whole)
                    {
                        // Up to the green edge itself, so no floor of neither shows between them.
                        if (HydraSpares(other, hazard)) HydraLeaveOut(ground.Out, field, hazard, other, 3, 255, 1);
                    }
                    else if (SafeTogether(hazard, other)) HydraLeaveOut(ground.Out, field, hazard, other, 3, 255, other.Id < hazard.Id ? (byte)1 : (byte)3);
                }
            if (!whole)
                foreach (var other in _greatLive)
                {
                    int order = HydraOrder(hazard, other, safe);
                    if (order == 1) HydraLeaveOut(ground.Out, field, hazard, other, 1, 255, safe ? (byte)4 : (byte)2);
                    else if (order == 2) HydraLeaveOut(ground.Out, field, hazard, other, 1, 2, 1);
                }
            if (!whole && !safe) foreach (var other in _hydraSafe) if (HydraOver(hazard, other)) HydraLeaveOut(ground.Out, field, hazard, other, 3, 255, 5);
            return true;
        }

        static bool SafeTogether(HazardState one, HazardState other) => one.Cause == other.Cause && Mathf.Abs(one.TicksLeft - other.TicksLeft) <= HydraWith;

        // Lands before the green place's own blow, or with it: what the green has given up to it (HydraOrder 1).
        bool HydraOver(HazardState hazard, HazardState safe) => hazard.TicksLeft <= safe.TicksLeft + GreatTogether && !HydraWaits(safe);

        // 1 the other lands first and has the floor they share, 2 it lands after (green keeps its floor but shows that edge), 0 nothing.
        int HydraOrder(HazardState hazard, HazardState other, bool safe)
        {
            if (other.Id == hazard.Id || TakesCrater(other)) return 0;
            if (safe) return other.TicksLeft <= hazard.TicksLeft + GreatTogether ? 1 : 2;
            return other.TicksLeft < hazard.TicksLeft - GreatTogether ? 1 : 0;
        }

        // Marks every pixel of the one whose middle lies as deep in the other as that (HazardField.Depth). As 3: only where
        // it is the one's own edge.
        static void HydraLeaveOut(byte[] cut, HazardField field, HazardState hazard, HazardState other, int least, int most, byte how)
        {
            var over = FieldOf(other);
            float ratio = field.Scale / (float)over.Scale, there = Sprites.PixelsPerUnit / (float)over.Scale;
            float dx = (hazard.Position.X - other.Position.X) * there + over.OriginX, dy = (other.Position.Y - hazard.Position.Y) * there + over.OriginY;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(field.OriginX - dx / ratio) - 1), x1 = Mathf.Min(field.Width, Mathf.CeilToInt(field.OriginX + (over.Width - dx) / ratio) + 1);
            int y0 = Mathf.Max(0, Mathf.FloorToInt(field.OriginY - dy / ratio) - 1), y1 = Mathf.Min(field.Height, Mathf.CeilToInt(field.OriginY + (over.Height - dy) / ratio) + 1);
            for (int y = y0; y < y1; y++)
            {
                int oy = Mathf.FloorToInt((y + 0.5f - field.OriginY) * ratio + dy);
                if (oy < 0 || oy >= over.Height) continue;
                for (int x = x0; x < x1; x++)
                {
                    int i = y * field.Width + x, ox = Mathf.FloorToInt((x + 0.5f - field.OriginX) * ratio + dx);
                    if (field.Depth[i] == 0 || ox < 0 || ox >= over.Width) continue;
                    int depth = over.Depth[oy * over.Width + ox];
                    if (depth < least || depth > most || how == 3 && field.Depth[i] > 2) continue;
                    if (how == 5 && cut[i] != 0) continue;
                    if (cut[i] != 1) cut[i] = how == 3 ? (byte)1 : how;
                }
            }
        }

        // Over what the shared warning wrote.
        void PaintHydraGround(ShapeLayer layer, HazardState hazard, float progress)
        {
            if (!_hydraGround.TryGetValue(hazard.Id, out var ground)) return;
            if (IsHydraSafe(hazard)) HydraMarkArt.Safe(layer.Field, HazardArt.Tone(WarnTone.Safe), progress, ground.Waits, Settings.ReduceMotion, layer.Buffer);
            if (ground.Out != null) HydraMarkArt.LeaveOut(layer.Field, ground.Out, HazardArt.Tone(ToneOf(hazard)), progress, layer.Buffer);
        }

        // ---- What is left of its last blow, over where the next one is told ----

        // The pieces of one that has landed (from the pool's nth on): thinner, once it has had its moment, over the marks
        // still to land, over the green and at one's own feet. What lies on the floor stays as it is.
        void QuietHydraFx(int first, float age)
        {
            if (_bossInView?.Id != HydraId && !IsQuieted(_bossInView?.Id) || age < 0.14f) return;
            float late = Mathf.Clamp01((age - 0.14f) / 0.16f);
            for (int i = first; i < _fxUsed; i++)
            {
                var part = _fxPool[i];
                if (part.sortingOrder < FxOverOrder || part.sprite == null) continue;
                var at = part.transform.localPosition;
                float left = GreatFade(at.x, at.y, part.sprite);
                if (OverHydraMark(at.x, at.y)) left *= part.sprite.rect.width > 64 ? 0.6f : 0.4f;
                if (left >= 1) continue;
                var color = part.color;
                color.a *= Mathf.Lerp(1, left, late);
                part.color = color;
            }
        }

        bool OverHydraMark(float x, float y)
        {
            foreach (var mark in _greatLive) if (!TakesCrater(mark) && InHydraMark(mark, x, y)) return true;
            foreach (var safe in _hydraSafe) if (_marks.ContainsKey(safe.Id) && !HydraWaits(safe) && InHydraMark(safe, x, y)) return true;
            return false;
        }

        static bool InHydraMark(HazardState mark, float x, float y)
        {
            var field = FieldOf(mark);
            float per = Sprites.PixelsPerUnit / (float)field.Scale;
            int ox = Mathf.FloorToInt((x - mark.Position.X) * per + field.OriginX), oy = Mathf.FloorToInt((mark.Position.Y - y) * per + field.OriginY);
            return ox >= 0 && oy >= 0 && ox < field.Width && oy < field.Height && field.Depth[oy * field.Width + ox] > 0;
        }
    }
}
