using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // ---- Hero Kyle's two finishers (EB2, Docs/EndgameBosses.md 2.4), each a shape any boss may use:
    //  - flash (AttackShape.Flash, "용사의 일섬"): from the rim across from its target one broad stroke over the whole
    //    arena; behind a dummy (PropKind.Pillar) one is safe, and every dummy it crosses is cut down with it;
    //  - cuts (AttackShape.Cuts, "마왕성의 마지막 날"): count strokes over the whole arena, all marked at once and landing
    //    one after another (speed a second); one spot no stroke crosses, marked green. Struck by one of them, no other
    //    of the same casting hurts. ----
    public sealed partial class World
    {
        // How far past the arena's edge its strokes run each way.
        const float StrokeMargin = 3;
        // The spot the cuts leave: its radius, and how far from its target it may be (within the floor's inner part).
        public const float CutsEye = 1.3f;
        const float EyeLeast = 2.5f, EyeMost = 5;
        const float EyeReach = 0.75f;
        // Between the offsets the cuts are chosen from, and the grid their cover is counted on.
        const float CutStep = 0.7f, CutGrid = 1;
        public const int MostCuts = 9;

        void LayFlash(Boss boss, BossAttack attack, Vec2 facing, long resolve, int cause)
        {
            var stroke = AddHazard(boss, cause, HazardShape.Line, boss.Position - facing * StrokeMargin, facing, boss.ArenaRadius * 2 + StrokeMargin * 2, attack.Width, attack.Damage, resolve);
            stroke.Shades = true;
            stroke.Fells = true;
            foreach (var dummy in PropsOf(boss, PropKind.Pillar).ToList())
            {
                if (!stroke.Contains(dummy.Position, 0) || !(ShadeOf(dummy.Position, stroke.Position) is Vec2 away)) continue;
                AddHazard(boss, cause, HazardShape.Cone, dummy.Position, away, ShadeLength, ShadeAngle, 0, resolve).Safe = true;
            }
        }

        // Nothing standing in the stroke's way: two dummies rise in it, either side of where its target stands.
        void ShelterFromFlash(Boss boss, BossAttack attack, Player target, long resolve)
        {
            float half = attack.Width / 2;
            var across = new Vec2(-boss.Facing.Y, boss.Facing.X);
            foreach (var dummy in PropsOf(boss, PropKind.Pillar))
                if (dummy.Until >= 0 && dummy.Until < resolve + ShelterLinger) dummy.Until = resolve + ShelterLinger;
            bool InWay(Vec2 at)
            {
                var off = at - boss.Position;
                return Vec2.Dot(off, boss.Facing) > 1.5f && Math.Abs(Vec2.Dot(off, across)) < half;
            }
            if (PropsOf(boss, PropKind.Pillar).Any(p => InWay(p.Position))) return;
            for (int side = -1; side <= 1; side += 2)
            {
                var at = KeepOnFloor(boss, target.Position + across * (side * Math.Min(half - 0.5f, 3)), PropRadius(PropKind.Pillar) + 0.3f);
                RaisePillar(boss, at, attack.Telegraph + 6);
            }
        }

        // The stroke has landed: every dummy in its way is cut in two.
        void FellDummies(Hazard stroke)
        {
            foreach (var dummy in _props.Where(p => p.Owner == stroke.Source && p.Kind == PropKind.Pillar && stroke.Contains(p.Position, 0)).ToList())
            {
                _props.Remove(dummy);
                _events.Add(new SimEvent(SimEventType.Impact, stroke.Source, amount: 3, position: dummy.Position));
            }
        }

        // Its strokes: turned evenly round (in a mixed order, so no two after each other lie close), each moved aside to
        // miss the eye and to cover the most ground none has covered yet.
        void LayCuts(Boss boss, BossAttack attack, Player target, long resolve, int cause)
        {
            var roll = new GameRandom(_forageSeed + (ulong)Tick, stream: 6000 + (ulong)boss.Id);
            var eye = EyeFor(boss, target.Position, roll);
            float reach = boss.ArenaRadius, half = attack.Width / 2;
            var open = new List<Vec2>();
            for (float y = -reach; y <= reach; y += CutGrid)
                for (float x = -reach; x <= reach; x += CutGrid)
                {
                    var at = boss.Home + new Vec2(x, y);
                    if (x * x + y * y <= reach * reach && Vec2.Distance(at, eye) > CutsEye) open.Add(at);
                }
            float turn = roll.NextFloat() * MathF.PI;
            int stride = attack.Count % 3 == 0 ? 2 : 3;
            int group = 0;
            float length = reach * 2 + StrokeMargin * 2;
            for (int i = 0; i < attack.Count; i++)
            {
                var along = Vec2.FromAngle(turn + (i * stride % attack.Count) * MathF.PI / attack.Count + (i % 2) * MathF.PI);
                var across = new Vec2(-along.Y, along.X);
                float eyeAt = Vec2.Dot(eye - boss.Home, across);
                float best = float.NaN;
                int most = -1;
                for (float off = -reach + half * 0.6f; off <= reach - half * 0.6f; off += CutStep)
                {
                    if (Math.Abs(off - eyeAt) < half + CutsEye) continue;
                    int covered = open.Count(p => Math.Abs(Vec2.Dot(p - boss.Home, across) - off) <= half);
                    if (covered <= most) continue;
                    most = covered;
                    best = off;
                }
                if (float.IsNaN(best)) continue;
                open.RemoveAll(p => Math.Abs(Vec2.Dot(p - boss.Home, across) - best) <= half);
                var cut = AddHazard(boss, cause, HazardShape.Line, boss.Home + across * best - along * (length / 2), along, length, attack.Width, attack.Damage, resolve + Ticks(i / attack.Speed));
                cut.Order = i + 1;
                cut.Once = true;
                cut.Group = group = group == 0 ? cut.Id : group;
            }
            var safe = AddHazard(boss, cause, HazardShape.Circle, eye, boss.Facing, CutsEye, 0, 0, resolve + Ticks((attack.Count - 1) / attack.Speed));
            safe.Safe = true;
            safe.Group = group;
        }

        // A few steps from where the target stands, inside the floor and clear of what stands on it.
        Vec2 EyeFor(Boss boss, Vec2 from, GameRandom roll)
        {
            float inner = FloorRadius(boss) * EyeReach;
            float turn = roll.NextFloat() * 2 * MathF.PI;
            float far = EyeLeast + (EyeMost - EyeLeast) * roll.NextFloat();
            for (int i = 0; i < 12; i++)
            {
                var at = from + Vec2.FromAngle(turn + i * 5 * MathF.PI / 6) * far;
                if (Vec2.Distance(at, boss.Home) > inner || Collision.Overlaps(Map, at, PlayerRadius + 0.2f)) continue;
                if (PropsOf(boss, PropKind.Pillar).Any(p => Vec2.Distance(p.Position, at) < p.Radius + PlayerRadius + 0.3f)) continue;
                if (Vec2.Distance(at, boss.Position) < boss.Definition.Radius + PlayerRadius + 0.3f) continue;
                return at;
            }
            var toward = from - boss.Home;
            return boss.Home + (toward.LengthSquared > 1e-4f ? toward.Normalized : boss.Facing) * (inner * 0.5f);
        }

        // Struck by one cut, its player is spared the rest of the same casting.
        void SpareTheRest(Hazard cut, Player player)
        {
            foreach (var other in _hazards)
                if (other.Group == cut.Group && other.Once) other.Struck.Add(player.Id);
            // Nor by the beats of it still to be shown (World.BossBeats.cs).
            if (cut.Beat != 0) FindBoss(cut.Source)?.Score?.Struck.Add(player.Id);
            if (cut.Night) FindBoss(cut.Source)?.NightStruck.Add(player.Id);
        }

        // Where a coming casting leaves one safe, for the bots: null with none on its way.
        public Vec2? EyeOfCuts() => _hazards.FirstOrDefault(h => h.Safe && h.Group != 0)?.Position;
    }
}
