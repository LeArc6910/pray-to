using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // ---- EB4 (2026-12-22; made again 2026-12-23, Docs/BossRework.md 4.5), the plague marshal Morvis:
    //  - the ground rots (BossFloor) where his blows land: walked over slowly, biting a little, creeping outward, up to a
    //    share of his ground. Heaps of rats stand about (PropKind.Nest, and he piles up more): broken, the ground round one
    //    heals and a sound cap comes up there (PropKind.Cap), which the rot keeps off and a wall's gap runs over (N13).
    //  - N3, a body that falls apart into packs (AttackShape.Swarm, BossState.Scatter, PropKind.Rats): they stand in a
    //    triangle round their prey and run through it along the lines their beats show (boss_beats.csv, from heaps), then
    //    run together on a marked spot. What a pack takes comes off the boss too, down to just above its next phase; a pack
    //    broken takes its side of the triangle with it. From the third phase one wears Morg's helm (BossProp.Lit): only a
    //    copy, and broken it stops the others for a moment.
    //  - its plague banners: from under each a stain creeps out, further every time, and broken it takes only its own with
    //    it; the last one broken, it staggers.
    //  - its own marks (PlagueShapes): packs that part and run together again (HazardShape.Herd), and stains that creep
    //    (HazardShape.Blot). A stain stops short of a sound cap, so a cap is a stone to stand on, until it is worn out.
    //  - struck enough, it comes apart into rats where it stands and is itself again somewhere else (Frays). ----
    public sealed partial class World
    {
        // ---- The rot ----

        // The most of his ground that rots, by phase.
        static readonly float[] RotMost = { 0.25f, 0.33f, 0.4f };
        // It creeps on by a tile this often, and bites this often for this share of his first blow.
        public const float RotCreep = 0.7f;
        public const float RotSeconds = 0.5f;
        public const float RotShare = 0.04f;
        // A blow this wide or wider leaves patches; a narrower one rots all it struck, a line a furrow down its middle.
        const float RotWide = 2.5f;
        const float RotPatch = 1.5f;
        // Half as wide as the furrow a line leaves.
        const float RotFurrow = 0.6f;
        // How far round a broken heap the ground heals, and how near a sound cap the rot does not come.
        public const float NestHeals = 5;
        public const float CapKeeps = 1.6f;
        // How many stains a cap keeps off those on it before it is eaten through.
        public const int CapWears = 3;

        // ---- The heaps that stand ----

        public const float NestRadius = 0.8f;
        // A heap takes this share of his health to break.
        public const float NestShare = 0.004f;
        // The most that stand, and the most sound caps.
        public const int MostNests = 5;
        public const int MostCaps = 4;
        // The most of them one beat comes from (BeatFrom.Heaps), nearest its target first.
        const int HeapsAtOnce = 4;

        // ---- The body in packs ----

        // All its packs together take this share of its health to break.
        public const float HeapShare = 0.06f;
        // How long before the end of the scattering the spot they run together on is marked, and how long after the landing
        // the ring round it comes.
        public const float SwarmGather = 1;
        public const float SwarmRing = 0.55f;
        // How long it staggers with a pack lost, and with all of them.
        public const float SwarmStagger = 3;
        public const float SwarmBroken = 5;
        // How long the others stand still once the copy with the helm is broken.
        public const float SwarmHush = 2;
        // The least of the landing left with every pack gone (its size and its hurt both).
        public const float SwarmLeast = 0.6f;
        // How far from their prey they stand, and how long their run through takes once its line has landed.
        const float SwarmReach = 4.6f;
        const float SwarmDart = 0.22f;
        const float SwarmOut = 0.45f;

        public const float RatsRadius = 0.7f;

        // ---- Struck, it is somewhere else ----

        // This much of its health lost since the last time, and before its next blow it runs off as rats for this long, to
        // this far from its target.
        public const float FrayShare = 0.05f;
        public const float FraySeconds = 0.6f;
        const float FrayReach = 4.6f;

        // Each of its banners takes this share of its health to break.
        public const float PlagueBannerShare = 0.006f;

        // ---- The rot at work ----

        // What a blow of his that has landed does to the ground (UpdateHazards).
        void RotUnder(Hazard hazard)
        {
            if (hazard.Damage <= 0 || FindBoss(hazard.Source) is not Boss boss || !boss.Definition.Swarms || boss.IsDead) return;
            var floor = FloorOf(boss);
            bool wide = hazard.Shape != HazardShape.Line && hazard.Shape != HazardShape.Circle || hazard.Shape == HazardShape.Circle && hazard.Size > RotWide;
            // Of a line only the furrow down its middle.
            float off = hazard.Shape == HazardShape.Line ? Math.Max(0.15f, hazard.Width / 2 - RotFurrow) : 0.15f;
            // Of a pack the two tracks it ran, of a stain all but its thin rim.
            if (hazard.Shape == HazardShape.Herd) (wide, off) = (false, PlagueShapes.StreamOf(hazard.Width) * 0.25f);
            if (hazard.Shape == HazardShape.Blot) (wide, off) = (false, 0.8f);
            var struck = floor.Within(at => hazard.Contains(at, -off));
            if (wide && struck.Count > 0)
            {
                // Patches of it, the bigger the blow the more.
                var roll = new GameRandom(_forageSeed + (ulong)Tick, stream: 8100 + (ulong)hazard.Id);
                var middles = Enumerable.Range(0, 2 + struck.Count / 40).Select(_ => struck[roll.Next(struck.Count)]).Select(t => TileMap.Center(t.X, t.Y)).ToList();
                struck.RemoveAll(t => middles.All(m => Vec2.Distance(m, TileMap.Center(t.X, t.Y)) > RotPatch));
            }
            foreach (var (x, y) in struck) Rot(boss, floor, x, y);
        }

        // A stain stops short of a sound cap: whoever is on one is spared, and the cap is a little nearer gone.
        void SpareOnCaps(Hazard stain, List<Player> hit)
        {
            foreach (var cap in _props.Where(p => p.Owner == stain.Source && p.Kind == PropKind.Cap).ToList())
                if (hit.RemoveAll(p => Vec2.Distance(p.Position, cap.Position) <= CapKeeps) > 0 && ++cap.Worn >= CapWears && !cap.Lit) _props.Remove(cap);
        }

        BossFloor FloorOf(Boss boss)
        {
            if (boss.Floor != null) return boss.Floor;
            int reach = (int)MathF.Ceiling(boss.ArenaRadius) + 1;
            int left = (int)MathF.Floor(boss.Home.X) - reach, bottom = (int)MathF.Floor(boss.Home.Y) - reach;
            return boss.Floor = new BossFloor(boss.Id, left, bottom, reach * 2 + 1, reach * 2 + 1,
                (x, y) => boss.Arena.Holds(TileMap.Center(x, y), 0) && !Collision.Overlaps(Map, TileMap.Center(x, y), 0.3f));
        }

        void Rot(Boss boss, BossFloor floor, int x, int y)
        {
            if (floor.Spoilt >= floor.Ground * RotMost[Math.Min(boss.Phase, RotMost.Length) - 1]) return;
            var at = TileMap.Center(x, y);
            if (_props.Any(p => p.Owner == boss.Id && p.Kind == PropKind.Cap && Vec2.Distance(p.Position, at) <= CapKeeps)) return;
            floor.Set(x, y, BossFloor.Rotten);
        }

        // Clean again, all of it: what is sent says so once, then there is none.
        void HealFloor(Boss boss)
        {
            if (boss.Floor == null) return;
            foreach (var (x, y) in boss.Floor.Within(_ => true)) boss.Floor.Set(x, y, BossFloor.Clean);
            boss.Tint = null;
        }

        // Every tick of the fight: it creeps, slows and bites.
        void WorkRot(Boss boss)
        {
            if (!boss.Definition.Swarms) return;
            DimCaps(boss);
            var floor = boss.Floor;
            if (floor == null || floor.Spoilt == 0) return;
            if (Tick % Ticks(RotCreep) == 0)
            {
                var roll = new GameRandom(_forageSeed + (ulong)Tick, stream: 8200 + (ulong)boss.Id);
                var edge = floor.Within(at => floor.At(at) == BossFloor.Clean && Beside(floor, at));
                if (edge.Count > 0)
                {
                    var (x, y) = edge[roll.Next(edge.Count)];
                    Rot(boss, floor, x, y);
                }
            }
            bool bites = Tick % Ticks(RotSeconds) == 0;
            // It is called what his spores are.
            var spores = boss.Definition.Attacks.FirstOrDefault(a => a.Id == "spore_breath") ?? boss.Definition.Attacks[0];
            int cause = Cause(boss, spores);
            int bite = Math.Max(1, (int)MathF.Round(boss.Definition.Attacks[0].Damage * RotShare));
            foreach (var player in _players)
            {
                if (player.IsDead || floor.At(player.Position) != BossFloor.Rotten) continue;
                player.Afflictions.WadeTicks = Math.Max(player.Afflictions.WadeTicks, Ticks(SnareSeconds));
                if (bites) HurtPlayer(player, boss.Id, bite, cause, ground: true);
            }
        }

        static bool Beside(BossFloor floor, Vec2 at) =>
            floor.At(at + new Vec2(1, 0)) == BossFloor.Rotten || floor.At(at + new Vec2(-1, 0)) == BossFloor.Rotten
            || floor.At(at + new Vec2(0, 1)) == BossFloor.Rotten || floor.At(at + new Vec2(0, -1)) == BossFloor.Rotten;

        // ---- The heaps that stand ----

        // He calls the rats (a beaten attack with a count): that many heaps rise, as the marks round them say.
        void PileNests(Boss boss, BossAttack attack)
        {
            if (!boss.Definition.Swarms || attack.Shape != AttackShape.Beats || attack.Count <= 0) return;
            var roll = new GameRandom(_forageSeed + (ulong)Tick, stream: 8300 + (ulong)boss.Id);
            for (int i = 0; i < attack.Count && PropsOf(boss, PropKind.Nest).Count() < MostNests; i++)
            {
                // The best of a few throws: well off the other heaps, the caps, the fighters and him.
                Vec2 best = boss.Home;
                float most = float.MinValue;
                for (int turn = 0; turn < 12; turn++)
                {
                    var at = Collision.Resolve(Map, boss.Home + Vec2.FromAngle(roll.NextFloat() * 2 * MathF.PI) * (FloorRadius(boss) * (0.3f + 0.4f * roll.NextFloat())), NestRadius);
                    float off = _props.Where(p => p.Owner == boss.Id).Select(p => Vec2.Distance(p.Position, at))
                        .Concat(_players.Where(p => !p.IsDead).Select(p => Vec2.Distance(p.Position, at) + 1)).Append(Vec2.Distance(boss.Position, at)).Min();
                    if (off <= most) continue;
                    most = off;
                    best = at;
                }
                _props.Add(new BossProp(_nextId++, boss.Id, PropKind.Nest, best, NestRadius, PropHealthFor(boss, PropKind.Nest)));
            }
        }

        // Where a beat laid at the heaps falls: its packs while it is scattered, else the heaps that stand.
        Vec2[] HeapSpots(Boss boss, Player target) =>
            (boss.Heaps.Count > 0 ? boss.HeapsHushed > 0 ? Enumerable.Empty<Vec2>() : boss.Heaps.Select(h => h.Prop.Position)
                : PropsOf(boss, PropKind.Nest).OrderBy(p => Vec2.Distance(p.Position, target.Position)).ThenBy(p => p.Id).Select(p => p.Position)).Take(HeapsAtOnce).ToArray();

        // A heap broken: the ground round it heals, what it was about to do is off, and a cap comes up.
        void NestBroken(Boss boss, BossProp nest)
        {
            if (boss.Floor != null)
                foreach (var (x, y) in boss.Floor.Within(at => Vec2.Distance(at, nest.Position) <= NestHeals)) boss.Floor.Set(x, y, BossFloor.Clean);
            _hazards.RemoveAll(h => h.Source == boss.Id && h.Beat != 0 && Tick < h.ResolveTick && Vec2.Distance(h.Position, nest.Position) < 0.05f);
            var caps = PropsOf(boss, PropKind.Cap).OrderBy(p => p.Id).ToList();
            if (caps.Count >= MostCaps) _props.Remove(caps.FirstOrDefault(p => !p.Lit) ?? caps[0]);
            _props.Add(new BossProp(_nextId++, boss.Id, PropKind.Cap, nest.Position, PropRadius(PropKind.Cap), 0));
        }

        // ---- N13: the flood, its gaps over the caps ----

        // A wall past its cap has used it up.
        void DimCaps(Boss boss)
        {
            for (int i = _props.Count - 1; i >= 0; i--)
            {
                var cap = _props[i];
                if (cap.Owner == boss.Id && cap.Kind == PropKind.Cap && cap.Lit && !_hazards.Any(h => h.OfProp == cap.Id && h.Shape == HazardShape.Wave && Tick < h.ResolveTick)) _props.RemoveAt(i);
            }
        }

        // How far to the side the way through goes from one wall to the next, and how much narrower a gap is with no cap
        // under it.
        const float FloodStep = 1.9f;
        public const float FloodNarrow = 0.7f;

        // The marshal's walls, each turned angle on from the last: the gap of each over a sound cap, one no wall runs over
        // yet and within a walk; with none, a narrow one a step to the side of the last. False for any other boss's.
        bool LayFlood(Boss boss, BossAttack attack, Player target, long resolve, int cause)
        {
            if (!boss.Definition.Swarms || attack.Warning != AttackWarning.Strong) return false;
            float reach = boss.ArenaRadius + 1;
            var roll = new GameRandom(_forageSeed + (ulong)Tick, stream: 3000 + (ulong)boss.Id);
            var toward = target.Position - boss.Home;
            float first = (toward.Length > 0.5f ? toward : boss.Facing).Angle;
            float turn = roll.NextFloat() < 0.5f ? -1 : 1;
            var at = target.Position;
            var caps = PropsOf(boss, PropKind.Cap).Where(c => !c.Lit).OrderBy(c => c.Id).ToList();
            for (int i = 0; i < attack.Count; i++)
            {
                var way = Vec2.FromAngle(first + turn * i * attack.Angle * MathF.PI / 180);
                var across = new Vec2(-way.Y, way.X);
                float from = Vec2.Dot(at - boss.Home, across);
                float Off(BossProp c) => MathF.Abs(Vec2.Dot(c.Position - boss.Home, across) - from);
                var cap = caps.Where(c => Off(c) <= FloodStep * 1.8f).OrderBy(Off).FirstOrDefault();
                float offset;
                if (cap != null) offset = Vec2.Dot(cap.Position - boss.Home, across);
                else
                {
                    // To the side with the more room.
                    float side = MathF.Abs(from) > 2 ? -MathF.Sign(from) : roll.NextFloat() < 0.5f ? -1 : 1;
                    offset = from + side * FloodStep;
                }
                long starts = resolve + Ticks(attack.Spread * i);
                AddWave(boss, cause, boss.Home - way * reach + across * offset, way, reach * 2, attack.Width * (cap == null ? FloodNarrow : 1), attack.Damage, starts, starts + Ticks(reach * 2 / attack.Speed));
                var wall = _hazards[_hazards.Count - 1];
                wall.Once = true;
                at += across * (offset - from);
                if (cap == null) continue;
                wall.OfProp = cap.Id;
                cap.Order = i + 1;
                cap.Lit = true;
                caps.Remove(cap);
            }
            return true;
        }

        // ---- Falling apart ----

        void Scatter(Boss boss, BossAttack attack)
        {
            SettleSwarm(boss);
            int count = attack.Count;
            // From its third phase one of them is only a copy, in Morg's helm.
            int copy = boss.Phase >= 3 && count > 2 ? new GameRandom(_forageSeed + (ulong)Tick, stream: 8000 + (ulong)boss.Id).Next(count) : -1;
            float health = Math.Max(1, boss.MaxHealth * HeapShare / count);
            boss.HeapsTurn = boss.Facing.Angle + MathF.PI / count;
            for (int i = 0; i < count; i++)
            {
                var way = Vec2.FromAngle(boss.HeapsTurn + i * 2 * MathF.PI / count);
                var at = Collision.Resolve(Map, KeepOnFloor(boss, boss.Position + way * 0.6f, RatsRadius), RatsRadius);
                var prop = new BossProp(_nextId++, boss.Id, PropKind.Rats, at, RatsRadius, health) { Lit = i == copy, Order = i + 1 };
                _props.Add(prop);
                boss.Heaps.Add(new RatHeap(prop) { Place = i });
            }
            boss.FrayTicks = 0;
            boss.HeapsMade = count - (copy >= 0 ? 1 : 0);
            boss.HeapsLost = 0;
            boss.HeapsHushed = 0;
            boss.HeapsGather = false;
            boss.State = BossState.Scatter;
            boss.StateTicks = Ticks(attack.Spread);
        }

        // Every tick of it: the packs take their places round their prey and run through it, then run together, and it
        // stands up where they meet.
        void WorkSwarm(Boss boss, List<Player> fighters)
        {
            if (boss.FrayTicks > 0)
            {
                WorkFray(boss, fighters);
                return;
            }
            var swarm = boss.Attack;
            if (swarm == null || swarm.Shape != AttackShape.Swarm || boss.Heaps.Count == 0)
            {
                Gathered(boss, 0);
                return;
            }
            boss.StateTicks--;
            if (!boss.HeapsGather && boss.StateTicks <= Ticks(SwarmGather)) MarkGather(boss, swarm, fighters);
            if (boss.HeapsHushed > 0) boss.HeapsHushed--;
            var prey = fighters.FirstOrDefault(p => p.Id == boss.TargetId) ?? fighters[0];
            // The marks just laid at each of them are its own: broken, they go with it.
            foreach (var hazard in _hazards)
                if (hazard.Beat != 0 && hazard.Source == boss.Id && hazard.StartTick == Tick)
                    foreach (var heap in boss.Heaps)
                        if (Vec2.Distance(hazard.Position, heap.Prop.Position) < 0.05f)
                        {
                            hazard.OfProp = heap.Prop.Id;
                            if (Tick < heap.Strikes || hazard.Shape != HazardShape.Herd) break;
                            heap.Strikes = hazard.ResolveTick;
                            heap.Way = hazard.Direction;
                            heap.Dart = Ticks(SwarmDart);
                            heap.From = heap.Prop.Position;
                            heap.Width = hazard.Width;
                            break;
                        }
            // They have run through: from the other side next, a triangle the other way up.
            if (boss.Heaps.Any(h => h.Dart == 1)) boss.HeapsTurn += MathF.PI;
            if (boss.HeapsHushed <= 0 || boss.HeapsGather)
                foreach (var heap in boss.Heaps) WorkHeap(boss, swarm, heap, prey);
            var middle = new Vec2(0, 0);
            foreach (var heap in boss.Heaps) middle += heap.Prop.Position;
            boss.Position = middle / boss.Heaps.Count;
            if (boss.StateTicks > 0) return;
            boss.Position = boss.HeapsAt;
            Gathered(boss, boss.HeapsLost > 0 ? SwarmStagger : 0);
        }

        // The spot they run together on, marked: where its target stands, as much of a landing as there are packs left,
        // and the ring that breaks outward from it after.
        void MarkGather(Boss boss, BossAttack swarm, List<Player> fighters)
        {
            boss.HeapsGather = true;
            var target = PickTarget(boss, swarm.Target, fighters);
            boss.TargetId = target.Id;
            boss.HeapsAt = Collision.Resolve(Map, KeepOnFloor(boss, target.Position, boss.Definition.Radius), boss.Definition.Radius);
            float left = SwarmLeast + (1 - SwarmLeast) * (boss.HeapsMade - boss.HeapsLost) / Math.Max(1, boss.HeapsMade);
            long lands = Tick + Math.Max(1, boss.StateTicks);
            int damage = Math.Max(1, (int)MathF.Round(swarm.Damage * left));
            AddHazard(boss, Cause(boss, swarm), HazardShape.Circle, boss.HeapsAt, boss.Facing, swarm.Radius * left, 0, damage, lands);
            AddHazard(boss, Cause(boss, swarm), HazardShape.Ring, boss.HeapsAt, boss.Facing, swarm.Radius * left + swarm.Length, swarm.Radius * left - 0.4f, damage, lands + Ticks(SwarmRing));
        }

        void WorkHeap(Boss boss, BossAttack swarm, RatHeap heap, Player prey)
        {
            float step = swarm.Speed * SlowFactor(boss) * TickSeconds;
            // Its line shown it stands; its line landed, it runs along it.
            if (Tick < heap.Strikes) return;
            if (heap.Dart > 0)
            {
                heap.Dart--;
                // Along one of its two streams, the way the ground showed it.
                float along = SwarmReach * 2 * (1 - (float)heap.Dart / Ticks(SwarmDart));
                float aside = PlagueShapes.Swung(along, heap.Width) * (heap.Place % 2 == 0 ? 1 : -1);
                WalkHeap(boss, heap, heap.From + heap.Way * along + new Vec2(-heap.Way.Y, heap.Way.X) * aside - heap.Prop.Position);
                return;
            }
            if (boss.HeapsGather)
            {
                // Together on the marked spot as it lands, however far they are.
                var way = boss.HeapsAt - heap.Prop.Position;
                float pace = Math.Max(step, way.Length / Math.Max(1, boss.StateTicks));
                if (way.Length > 0.3f) WalkHeap(boss, heap, way.Normalized * Math.Min(pace, way.Length));
                return;
            }
            // To its corner round its prey.
            var goal = prey.Position + Vec2.FromAngle(boss.HeapsTurn + heap.Place * 2 * MathF.PI / Math.Max(1, swarm.Count)) * SwarmReach - heap.Prop.Position;
            if (goal.Length > 0.05f) WalkHeap(boss, heap, goal.Normalized * Math.Min(Math.Max(step, goal.Length / Ticks(SwarmOut)), goal.Length));
        }

        void WalkHeap(Boss boss, RatHeap heap, Vec2 delta) =>
            heap.Prop.Position = KeepOnFloor(boss, Collision.Move(Map, heap.Prop.Position, RatsRadius * 0.7f, delta), RatsRadius * 0.7f);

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
            boss.StateTicks = Ticks(SwarmRing) + Ticks((swarm?.Cooldown ?? 1) * Tempo(boss.Phase));
        }

        // Its packs are gone from the ground (come together, felled, reset, or another blow forced on it).
        void SettleSwarm(Boss boss)
        {
            boss.Heaps.Clear();
            _props.RemoveAll(p => p.Owner == boss.Id && p.Kind == PropKind.Rats);
        }

        // What a pack takes comes off its boss, never past its next phase: that comes once it stands together again. The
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
            if (FindBoss(prop.Owner) is not Boss boss) return;
            if (prop.Kind == PropKind.Nest) NestBroken(boss, prop);
            var heap = boss.Heaps.FirstOrDefault(h => h.Prop == prop);
            if (heap == null) return;
            boss.Heaps.Remove(heap);
            // What it was about to do goes with it: the triangle is open on its side.
            Unmark(boss, heap);
            if (prop.Lit)
            {
                // The copy: the rest stop where they are, and what they were about to do is off.
                boss.HeapsHushed = Ticks(SwarmHush);
                foreach (var other in boss.Heaps)
                {
                    Unmark(boss, other);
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

        void Unmark(Boss boss, RatHeap heap) => _hazards.RemoveAll(h => h.Source == boss.Id && h.OfProp == heap.Prop.Id && Tick < h.ResolveTick);

        // ---- Struck, it is somewhere else ----

        // Struck enough and about to choose its ground for the next blow, it comes apart into rats that run to another side
        // of its target (it is no blow, and no one is hurt by it). True once it has.
        bool Frays(Boss boss, List<Player> fighters)
        {
            if (!boss.Definition.Swarms || boss.Frayed < boss.MaxHealth * FrayShare) return false;
            boss.Frayed = 0;
            var target = fighters.FirstOrDefault(p => p.Id == boss.TargetId) ?? fighters[0];
            var roll = new GameRandom(_forageSeed + (ulong)Tick, stream: 8400 + (ulong)boss.Id);
            var off = boss.Position - target.Position;
            // Past its target rather than back: a third to half a turn round it.
            float turn = (roll.NextFloat() < 0.5f ? -1 : 1) * (2 + 1.1f * roll.NextFloat());
            var spot = target.Position + Vec2.FromAngle((off.Length > 0.1f ? off : boss.Facing).Angle + turn) * FrayReach;
            boss.HeapsAt = Collision.Resolve(Map, KeepOnFloor(boss, spot, boss.Definition.Radius), boss.Definition.Radius);
            boss.State = BossState.Scatter;
            boss.FrayTicks = boss.StateTicks = Ticks(FraySeconds);
            return true;
        }

        void WorkFray(Boss boss, List<Player> fighters)
        {
            boss.StateTicks--;
            boss.Position += (boss.HeapsAt - boss.Position) / Math.Max(1, boss.FrayTicks);
            if (--boss.FrayTicks > 0) return;
            var target = fighters.FirstOrDefault(p => p.Id == boss.TargetId) ?? fighters[0];
            if (Vec2.Distance(target.Position, boss.Position) > 0.1f) boss.Facing = (target.Position - boss.Position).Normalized;
            boss.State = BossState.Recover;
            boss.StateTicks = Ticks(FraySeconds);
        }

        // ---- The plague banners ----

        // Where a banner's stains come from: a finisher's beats off the middle each have one.
        static Vec2 BannerPost(Boss boss, BossBeat beat) =>
            boss.Home + Vec2.FromAngle((boss.Score.Any + boss.Score.Side * beat.Turn) * MathF.PI / 180) * beat.Out;

        static bool HoldsStain(BossBeat beat) => beat.From == BeatFrom.Middle && beat.Aim == BeatAim.Any && beat.Out > 0 && beat.Shape == HazardShape.Blot;

        // Its beats written out, a banner goes up at each middle its stains have.
        void PlantPlague(Boss boss, BossAttack attack)
        {
            if (!boss.Definition.Swarms || attack.Warning != AttackWarning.Strong || boss.Score == null) return;
            _props.RemoveAll(p => p.Owner == boss.Id && p.Kind == PropKind.Banner);
            foreach (var post in attack.Beats.Where(b => b.InPhase(boss.Phase) && HoldsStain(b)).GroupBy(b => BannerPost(boss, b)))
                _props.Add(new BossProp(_nextId++, boss.Id, PropKind.Banner, post.Key, PropRadius(PropKind.Banner), Math.Max(1, boss.MaxHealth * PlagueBannerShare),
                    Tick + Ticks(post.Max(b => b.LastLands) + 0.2f)));
        }

        // One of its banners down: its stains go with it, and the others stand. True unless it was the last.
        bool LowerPlague(Boss boss, BossProp banner)
        {
            if (!boss.Definition.Swarms) return false;
            _hazards.RemoveAll(h => h.Source == boss.Id && h.Beat != 0 && h.Shape == HazardShape.Blot && Tick < h.ResolveTick && Vec2.Distance(h.Position, banner.Position) < 0.05f);
            if (boss.Score != null) boss.Score.Due.RemoveAll(d => HoldsStain(d.Beat) && Vec2.Distance(BannerPost(boss, d.Beat), banner.Position) < 0.05f);
            if (PropsOf(boss, PropKind.Banner).Any()) return true;
            _hazards.RemoveAll(h => h.Source == boss.Id && h.Beat != 0 && Tick < h.ResolveTick);
            boss.Score = null;
            return false;
        }
    }

    // One of a scattered boss's packs (N3): the thing that stands on the ground, and what it is about.
    internal sealed class RatHeap
    {
        public RatHeap(BossProp prop) => Prop = prop;

        public BossProp Prop { get; }
        // Its corner of the triangle.
        public int Place;
        // The way it runs, the tick its line lands, and what is left of the run after it.
        public Vec2 Way;
        public long Strikes;
        public int Dart;
        // Where that run set out, and how wide its pack ran.
        public Vec2 From;
        public float Width;
    }
}
