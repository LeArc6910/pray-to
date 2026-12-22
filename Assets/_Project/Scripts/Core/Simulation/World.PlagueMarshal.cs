using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // ---- EB4 (2026-12-22, Docs/EndgameBosses.md 2.1), the plague marshal Morvis:
    //  - N3, a body that falls apart into a swarm and comes together again (AttackShape.Swarm, BossState.Scatter). Each
    //    heap of rats is a thing with health of its own (PropKind.Rats): what it takes comes off the boss too, down to
    //    just above its next phase. The heaps bite and dart by themselves (the sheet's rows <swarm>_bite and
    //    <swarm>_run, weight 0), then run together on a marked spot. Each one broken leaves the body smaller as it lands,
    //    and it stands staggering. One heap of a later phase wears Morg's helm (BossProp.Lit): it is only a copy, and
    //    broken it stops the others for a moment.
    //  - N12, spores that raise: a rat it called that falls in its venom lies there (PropKind.Carrion) and gets up again
    //    once, CarrionSeconds later.
    //  - N13, a wave whose gap runs over a thing that stands: each wall of a finisher's wave comes with its gap over
    //    another lit cap (PropKind.Cap).
    //  - its plague banner: the bands go with it, so broken, the bands still to come are gone and it staggers. ----
    public sealed partial class World
    {
        // All its heaps together take this share of its health to break, so a few of them can be, not all.
        public const float HeapShare = 0.06f;
        // How long before the end of the scattering the spot they run together on is marked.
        public const float SwarmGather = 1.7f;
        // How long it staggers with a heap lost, and with all of them.
        public const float SwarmStagger = 3;
        public const float SwarmBroken = 5;
        // How long the others stand still once the copy with the helm is broken.
        public const float SwarmHush = 2;
        // The least of the landing left with every heap gone (its size and its hurt both).
        public const float SwarmLeast = 0.6f;
        // Between two heaps' blows, and between one heap's own.
        const float SwarmBeat = 0.45f;
        const float SwarmRest = 1.1f;
        // The scattering itself: they run out from the body this long, this many times their pace.
        const float SwarmOut = 0.45f;
        const float SwarmOutPace = 2.2f;
        // A dart takes this long once its line has landed.
        const float SwarmDart = 0.22f;
        // How near its target a heap goes for a bite, and how far a dart reaches for.
        const float SwarmNear = 1.9f;

        public const float RatsRadius = 0.7f;
        public const float CarrionSeconds = 3;
        // Its banner takes this share of its health to break.
        public const float PlagueBannerShare = 0.012f;
        // The caps stand this far from the middle at most, so every gap can be walked to from the middle of the ground.
        public const float CapReach = 4.8f;
        // How far apart across the wave two gaps in a row are at most, and at least.
        const float CapWalk = 5;
        const float CapApart = 1.2f;

        static BossAttack SwarmRow(Boss boss, BossAttack swarm, string part)
        {
            string id = $"{swarm.Id}_{part}";
            return boss.Definition.Attacks.FirstOrDefault(a => a.Id == id)?.ForPhase(boss.Phase);
        }

        // ---- Falling apart ----

        void Scatter(Boss boss, BossAttack attack)
        {
            SettleSwarm(boss);
            int count = attack.Count;
            // From its third phase one of them is only a copy, in Morg's helm.
            int copy = boss.Phase >= 3 && count > 2 ? new GameRandom(_forageSeed + (ulong)Tick, stream: 8000 + (ulong)boss.Id).Next(count) : -1;
            float health = Math.Max(1, boss.MaxHealth * HeapShare / count);
            float turn = boss.Facing.Angle;
            for (int i = 0; i < count; i++)
            {
                var way = Vec2.FromAngle(turn + (i + 0.5f) * 2 * MathF.PI / count);
                var at = Collision.Resolve(Map, KeepOnFloor(boss, boss.Position + way * 0.6f, RatsRadius), RatsRadius);
                var prop = new BossProp(_nextId++, boss.Id, PropKind.Rats, at, RatsRadius, health) { Lit = i == copy, Order = i + 1 };
                _props.Add(prop);
                boss.Heaps.Add(new RatHeap(prop) { Way = way, Out = Ticks(SwarmOut), Wait = Ticks(0.9f + i * SwarmBeat) });
            }
            boss.HeapsMade = count - (copy >= 0 ? 1 : 0);
            boss.HeapsLost = 0;
            boss.HeapsHushed = 0;
            boss.HeapsNext = 0;
            boss.HeapsGather = false;
            boss.State = BossState.Scatter;
            boss.StateTicks = Ticks(attack.Spread);
        }

        // Every tick of it: the heaps go about their biting, then run together, and it stands up where they meet.
        void WorkSwarm(Boss boss, List<Player> fighters)
        {
            var swarm = boss.Attack;
            if (swarm == null || swarm.Shape != AttackShape.Swarm || boss.Heaps.Count == 0)
            {
                Gathered(boss, 0);
                return;
            }
            boss.StateTicks--;
            if (!boss.HeapsGather && boss.StateTicks <= Ticks(SwarmGather)) MarkGather(boss, swarm, fighters);
            if (boss.HeapsHushed > 0) boss.HeapsHushed--;
            if (boss.HeapsNext > 0) boss.HeapsNext--;
            if (boss.HeapsHushed <= 0 || boss.HeapsGather)
                for (int i = 0; i < boss.Heaps.Count; i++) WorkHeap(boss, swarm, boss.Heaps[i], i, fighters);
            var middle = new Vec2(0, 0);
            foreach (var heap in boss.Heaps) middle += heap.Prop.Position;
            boss.Position = middle / boss.Heaps.Count;
            if (boss.StateTicks > 0) return;
            boss.Position = boss.HeapsAt;
            Gathered(boss, boss.HeapsLost > 0 ? SwarmStagger : 0);
        }

        // The spot they run together on, marked: where its target stands, as much of a landing as there are heaps left.
        void MarkGather(Boss boss, BossAttack swarm, List<Player> fighters)
        {
            boss.HeapsGather = true;
            var target = PickTarget(boss, swarm.Target, fighters);
            boss.TargetId = target.Id;
            boss.HeapsAt = Collision.Resolve(Map, KeepOnFloor(boss, target.Position, boss.Definition.Radius), boss.Definition.Radius);
            float left = SwarmLeast + (1 - SwarmLeast) * (boss.HeapsMade - boss.HeapsLost) / Math.Max(1, boss.HeapsMade);
            AddHazard(boss, Cause(boss, swarm), HazardShape.Circle, boss.HeapsAt, boss.Facing, swarm.Radius * left, 0,
                Math.Max(1, (int)MathF.Round(swarm.Damage * left)), Tick + Math.Max(1, boss.StateTicks));
        }

        void WorkHeap(Boss boss, BossAttack swarm, RatHeap heap, int index, List<Player> fighters)
        {
            float step = swarm.Speed * SlowFactor(boss) * TickSeconds;
            if (boss.HeapsGather && Tick >= heap.Strikes)
            {
                // Together on the marked spot as it lands, however far they are.
                var way = boss.HeapsAt - heap.Prop.Position;
                float pace = Math.Max(step, way.Length / Math.Max(1, boss.StateTicks));
                if (way.Length > 0.3f) WalkHeap(boss, heap, way.Normalized * Math.Min(pace, way.Length));
                return;
            }
            if (heap.Out > 0)
            {
                heap.Out--;
                WalkHeap(boss, heap, heap.Way * (step * SwarmOutPace));
                return;
            }
            // Winding up its bite or its dart it stands; its line landed, it darts along it.
            if (Tick < heap.Strikes) return;
            if (heap.Dart > 0)
            {
                heap.Dart--;
                WalkHeap(boss, heap, heap.Way * (heap.Reach / Ticks(SwarmDart)));
                return;
            }
            var prey = fighters[index % fighters.Count];
            var to = prey.Position - heap.Prop.Position;
            float far = to.Length;
            if (heap.Wait > 0) heap.Wait--;
            else if (!boss.HeapsGather && boss.HeapsNext <= 0 && boss.StateTicks > Ticks(SwarmGather + 0.3f) && !prey.Held && Strike(boss, swarm, heap, prey, to)) return;
            // Round its prey rather than on top of it, each from its own side.
            var side = Vec2.FromAngle((index + 0.5f) * 2 * MathF.PI / Math.Max(1, boss.Heaps.Count) + Tick * TickSeconds * 0.5f);
            var goal = prey.Position + side * 1.5f - heap.Prop.Position;
            if (far > 1.2f && goal.Length > 0.15f) WalkHeap(boss, heap, goal.Normalized * Math.Min(step, goal.Length));
        }

        // A heap's own blow: near, a bite where its prey stands; farther, a dart through it.
        bool Strike(Boss boss, BossAttack swarm, RatHeap heap, Player prey, Vec2 to)
        {
            bool near = to.Length <= SwarmNear;
            var row = SwarmRow(boss, swarm, near ? "bite" : "run");
            if (row == null || !near && to.Length > row.Length) return false;
            long lands = Tick + Ticks(row.Telegraph);
            var way = to.LengthSquared > 1e-6f ? to.Normalized : boss.Facing;
            var mark = near
                ? AddHazard(boss, Cause(boss, row), HazardShape.Circle, prey.Position, way, row.Radius, 0, row.Damage, lands)
                : AddHazard(boss, Cause(boss, row), HazardShape.Line, heap.Prop.Position, way, row.Length, row.Width, row.Damage, lands);
            heap.Mark = mark.Id;
            heap.Strikes = lands;
            heap.Way = way;
            heap.Dart = Ticks(SwarmDart);
            heap.Reach = near ? Math.Max(0, to.Length - 0.4f) : row.Length - RatsRadius;
            heap.Wait = Ticks(SwarmRest);
            boss.HeapsNext = Ticks(SwarmBeat);
            return true;
        }

        void WalkHeap(Boss boss, RatHeap heap, Vec2 delta)
        {
            var at = Collision.Move(Map, heap.Prop.Position, RatsRadius * 0.7f, delta);
            // Not on top of one another, except as they run together.
            if (!boss.HeapsGather)
                foreach (var other in boss.Heaps)
                {
                    if (other == heap) continue;
                    var off = at - other.Prop.Position;
                    if (off.Length >= RatsRadius * 1.6f || off.LengthSquared < 1e-6f) continue;
                    at = Collision.Move(Map, at, RatsRadius * 0.7f, off.Normalized * (0.5f * (RatsRadius * 1.6f - off.Length)));
                }
            heap.Prop.Position = KeepOnFloor(boss, at, RatsRadius * 0.7f);
        }

        // It is one body again: staggering for stagger seconds, or at rest as after any blow.
        void Gathered(Boss boss, float stagger)
        {
            var swarm = boss.Attack;
            SettleSwarm(boss);
            _events.Add(new SimEvent(SimEventType.Impact, boss.Id, amount: 4));
            if (stagger > 0)
            {
                boss.Attack = null;
                boss.State = BossState.Stun;
                boss.StateTicks = Ticks(stagger);
                return;
            }
            boss.State = BossState.Recover;
            boss.StateTicks = Ticks((swarm?.Cooldown ?? 1) * Tempo(boss.Phase));
        }

        // Its heaps are gone from the ground (come together, felled, reset, or another blow forced on it).
        void SettleSwarm(Boss boss)
        {
            boss.Heaps.Clear();
            _props.RemoveAll(p => p.Owner == boss.Id && p.Kind == PropKind.Rats);
        }

        // What a heap takes comes off its boss, never past its next phase: that comes once it stands together again. The
        // copy's own does not.
        void HeapStruck(BossProp prop, float damage)
        {
            if (prop.Kind != PropKind.Rats || prop.Lit || FindBoss(prop.Owner) is not Boss boss || boss.IsDead) return;
            float least = 1;
            foreach (int threshold in boss.Definition.Thresholds)
            {
                float at = boss.MaxHealth * threshold / 100f;
                if (at < boss.Health) least = Math.Max(least, at + 1);
            }
            boss.Health = Math.Max(Math.Min(least, boss.Health), boss.Health - damage);
        }

        void HeapBroken(BossProp prop)
        {
            if (prop.Kind != PropKind.Rats || FindBoss(prop.Owner) is not Boss boss) return;
            var heap = boss.Heaps.FirstOrDefault(h => h.Prop == prop);
            if (heap == null) return;
            boss.Heaps.Remove(heap);
            // What it was about to do goes with it.
            _hazards.RemoveAll(h => h.Id == heap.Mark && Tick < h.ResolveTick);
            if (prop.Lit)
            {
                // The copy: the rest stop where they are, and what they were about to do is off.
                boss.HeapsHushed = Ticks(SwarmHush);
                foreach (var other in boss.Heaps)
                {
                    _hazards.RemoveAll(h => h.Id == other.Mark && Tick < h.ResolveTick);
                    other.Strikes = Tick;
                    other.Dart = 0;
                }
            }
            else boss.HeapsLost++;
            if (boss.HeapsLost < boss.HeapsMade) return;
            // Every one of them: there is nothing left to land, and it takes longest to find its feet.
            if (boss.Attack != null)
            {
                int cause = Cause(boss, boss.Attack);
                _hazards.RemoveAll(h => h.Source == boss.Id && h.Cause == cause && Tick < h.ResolveTick);
            }
            boss.Position = Collision.Resolve(Map, KeepOnFloor(boss, prop.Position, boss.Definition.Radius), boss.Definition.Radius);
            Gathered(boss, SwarmBroken);
        }

        // ---- N12: what falls in its spores gets up again ----

        void RatFalls(Enemy enemy)
        {
            if (!enemy.FromBoss || enemy.Risen) return;
            foreach (var boss in _bosses)
            {
                if (boss.IsDead || !boss.Definition.Swarms || boss.State == BossState.Dormant) continue;
                if (!_hazards.Any(h => h.Shape == HazardShape.Venom && h.Source == boss.Id && Vec2.Distance(h.Position, enemy.Position) <= h.Size)) continue;
                _props.Add(new BossProp(_nextId++, boss.Id, PropKind.Carrion, enemy.Position, PropRadius(PropKind.Carrion), 0, Tick + Ticks(CarrionSeconds)) { Raises = enemy.Definition });
                return;
            }
        }

        // Before its things whose time is up are taken away (WorkProps).
        void RaiseCarrion(Boss boss)
        {
            if (!boss.Definition.Swarms) return;
            for (int i = 0; i < _props.Count; i++)
            {
                var prop = _props[i];
                if (prop.Owner != boss.Id || prop.Kind != PropKind.Carrion || Tick < prop.Until || prop.Raises == null) continue;
                var enemy = SpawnEnemy(prop.Raises, prop.Position);
                enemy.FromBoss = true;
                enemy.Risen = true;
            }
            // A cap is lit while its wall is still to come or on its way.
            foreach (var cap in PropsOf(boss, PropKind.Cap))
            {
                if (cap.Lit && !_hazards.Any(h => h.OfProp == cap.Id && h.Shape == HazardShape.Wave && Tick < h.ResolveTick))
                {
                    cap.Lit = false;
                    cap.Order = 0;
                }
            }
        }

        // ---- N13: gaps over the caps ----

        // The caps count walls' gaps run over, in order: the first the nearest across the wave to where its target
        // stands, each other a walk from the last, none twice in a row. Empty with no cap standing.
        List<BossProp> CapsFor(Boss boss, Vec2 across, Player target, int count)
        {
            var picked = new List<BossProp>();
            var caps = PropsOf(boss, PropKind.Cap).OrderBy(c => c.Id).ToList();
            if (caps.Count == 0) return picked;
            float Across(Vec2 at) => Vec2.Dot(at - boss.Home, across);
            float from = Across(target.Position);
            for (int i = 0; i < count; i++)
            {
                var last = i > 0 ? picked[i - 1] : null;
                float Cost(BossProp cap)
                {
                    float walk = MathF.Abs(Across(cap.Position) - from);
                    if (last == null) return walk;
                    return walk + (cap == last || walk < CapApart ? 100 : 0) + (walk > CapWalk ? 50 : 0) + (picked.Contains(cap) ? 20 : 0);
                }
                var next = caps.OrderBy(Cost).First();
                picked.Add(next);
                from = Across(next.Position);
            }
            return picked;
        }

        // ---- The plague banner ----

        void PlantPlague(Boss boss, BossAttack attack, long resolve)
        {
            if (!boss.Definition.Swarms || attack.Shape != AttackShape.Bands || attack.Warning != AttackWarning.Strong) return;
            _props.RemoveAll(p => p.Owner == boss.Id && p.Kind == PropKind.Banner);
            float radius = PropRadius(PropKind.Banner);
            // Up until the last band of the last sweep (LayBands).
            float bands = attack.Spread * Math.Max(0, attack.Count - 1);
            if (attack.Angle > 0) bands += bands + BandSweepGap;
            var at = Collision.Resolve(Map, KeepOnFloor(boss, boss.Position + boss.Facing * (boss.Definition.Radius + radius), radius), radius);
            _props.Add(new BossProp(_nextId++, boss.Id, PropKind.Banner, at, radius, Math.Max(1, boss.MaxHealth * PlagueBannerShare),
                resolve + Ticks(bands + 0.3f)));
        }

        // Its banner down, the bands it still held up go with it (BannerBroken).
        void LowerPlague(Boss boss)
        {
            if (!boss.Definition.Swarms) return;
            _hazards.RemoveAll(h => h.Source == boss.Id && h.Order > 0 && Tick < h.ResolveTick && h.Cause > 0 && h.Cause <= boss.Definition.Attacks.Count
                && boss.Definition.Attacks[h.Cause - 1].Shape == AttackShape.Bands);
        }
    }

    // One of a scattered boss's heaps (N3): the thing that stands on the ground, and what it is about.
    internal sealed class RatHeap
    {
        public RatHeap(BossProp prop) => Prop = prop;

        public BossProp Prop { get; }
        // Running out from the body (ticks left), the way it goes or strikes, ticks to its next blow.
        public int Out;
        public Vec2 Way;
        public int Wait;
        // The mark of the blow it winds up and the tick that lands, then the dart after it (ticks left, how far).
        public int Mark;
        public long Strikes;
        public int Dart;
        public float Reach;
    }
}
