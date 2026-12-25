using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // ---- R4a (2026-11-28, Docs/BossRedesign.md 7.1 T8·T9 and 5.3·5.5, Docs/Bosses.md "순서·막간"): the crystal queen's
    // crystals that light and burst in order, her crown's light that turns at them, her egg interlude; Morg's banner
    // (broken, he staggers), his marked volley, his volley of fire arrows band after band, his legion interlude. The
    // sequence (Order, Bands) and the interlude are for every boss: the wraith and the void lord (R4b) use them too. ----
    public sealed partial class World
    {
        // Seconds between one crystal's burst and the next (the lights between are the attack's spread), and between
        // the last light and the first burst.
        public const float OrderBurstGap = 0.5f;
        public const float OrderPause = 0.4f;
        // How far round from its target crystals rise for an order with none standing.
        const float OrderRaiseReach = 2.6f;
        // A beam turns this many degrees where it meets a crystal, at most this many times.
        public const float BeamTurn = 90;
        public const int BeamBends = 2;
        // A marked circle stops following its player this long before it lands: the moment to walk out.
        public const float MarkLock = 0.8f;
        // A broken banner leaves its boss staggering this long (as stunned: World.StunTakenShare).
        public const float BannerStunSeconds = 1.5f;
        // What share of its boss's health a crystal, an egg and a banner take to break.
        public const float CrystalShare = 0.015f;
        public const float EggShare = 0.02f;
        public const float BannerShare = 0.04f;
        // How long the legion waits before its first charge.
        const float LegionFirst = 1.5f;

        // ---- Things an attack raises (pool pillar, crystal, banner) ----

        // A thing rises at a spot for seconds, unless the boss or another of its kind is in the way. Too many of the
        // boss's things standing and its oldest raised one of that kind goes first.
        internal BossProp RaiseProp(Boss boss, PropKind kind, Vec2 at, float seconds, float health = 0)
        {
            float radius = PropRadius(kind);
            if (PropSpot(boss, kind, at) is not Vec2 spot) return null;
            at = spot;
            var mine = _props.Where(p => p.Owner == boss.Id).ToList();
            if (mine.Count >= BossTerrainSheet.MaxProps)
            {
                var oldest = mine.Where(p => p.Kind == kind).OrderBy(p => p.Until < 0 ? 0 : 1).ThenBy(p => p.Id).FirstOrDefault();
                if (oldest == null) return null;
                _props.Remove(oldest);
            }
            var prop = new BossProp(_nextId++, boss.Id, kind, at, radius, health > 0 ? health : PropHealthFor(boss, kind), Tick + Ticks(seconds));
            _props.Add(prop);
            return prop;
        }

        // Where a thing of kind would rise for a spot asked: on the floor, off the walls; null with the boss or another
        // of its kind in the way.
        Vec2? PropSpot(Boss boss, PropKind kind, Vec2 at)
        {
            float radius = PropRadius(kind);
            at = OnFloor(boss, kind, at);
            if (Vec2.Distance(at, boss.Position) < radius + boss.Definition.Radius + 0.2f) return null;
            if (PropsOf(boss, kind).Any(p => Vec2.Distance(p.Position, at) < p.Radius + radius)) return null;
            return at;
        }

        Vec2 OnFloor(Boss boss, PropKind kind, Vec2 at) => Collision.Resolve(Map, KeepOnFloor(boss, at, PropRadius(kind)), PropRadius(kind));

        // ---- Crystals in order (AttackShape.Order) ----

        // The crystals light one by one through the wind-up and burst in that order after it: its telegraph is long
        // enough for every light and a breath (World.StartTelegraph).
        public static float OrderTelegraph(BossAttack attack) => Math.Max(attack.Telegraph, attack.Count * attack.Spread + OrderPause);

        void LayOrder(Boss boss, BossAttack attack, Player target, long resolve, int cause)
        {
            var roll = new GameRandom(_forageSeed + (ulong)Tick, stream: 4000 + (ulong)boss.Id);
            // One that comes after a prison bursts over its ring, whatever else of its crystals stands.
            bool ring = attack.After?.Cage == true;
            if (ring) RaiseRing(boss, resolve + Ticks(OrderBurstGap * attack.Count));
            var standing = PropsOf(boss, PropKind.Crystal).ToList();
            var spots = ring ? boss.CageSpots.ToList() : standing.Select(p => p.Position).ToList();
            // Broken first, every one, and it is all for nothing (finisher review 2).
            if (spots.Count == 0 && attack.After != null) return;
            if (spots.Count == 0)
            {
                // None standing: count rise round the target for the wind-up (and a little after).
                float turn = roll.NextFloat() * 2 * MathF.PI;
                float seconds = OrderTelegraph(attack) + attack.Count * OrderBurstGap + 2;
                for (int i = 0; i < attack.Count; i++)
                {
                    // Round the target; where the boss's body or another crystal is in the way, a little further round.
                    for (int tries = 0; tries < 4; tries++)
                    {
                        float angle = turn + (i + tries * 0.25f) * 2 * MathF.PI / attack.Count;
                        var crystal = RaiseProp(boss, PropKind.Crystal, target.Position + Vec2.FromAngle(angle) * (OrderRaiseReach + tries * 0.6f), seconds);
                        if (crystal == null) continue;
                        spots.Add(crystal.Position);
                        break;
                    }
                }
                if (spots.Count == 0) spots.Add(target.Position);
            }
            // The order is rolled from a stream of its own, so nothing else rolls differently for it.
            for (int i = spots.Count - 1; i > 0; i--)
            {
                int j = (int)(roll.NextUInt() % (uint)(i + 1));
                (spots[i], spots[j]) = (spots[j], spots[i]);
            }
            int n = Math.Min(attack.Count, spots.Count);
            for (int i = 0; i < n; i++)
            {
                var burst = AddHazard(boss, cause, HazardShape.Circle, spots[i], boss.Facing, attack.Radius, 0, attack.Damage, resolve + Ticks(OrderBurstGap * i));
                burst.Order = i + 1;
                burst.OfProp = standing.FirstOrDefault(p => StandsAt(p, spots[i]))?.Id ?? 0;
                if (!ring) continue;
                // Its light runs on into the ends of the hall nearest it (World.LayCageCorners): one blow with it.
                foreach (var corner in boss.CageCorners)
                {
                    if (Vec2.Distance(corner.Of, spots[i]) > 1e-3f) continue;
                    var end = AddHazard(boss, cause, HazardShape.Circle, corner.At, boss.Facing, corner.Size, 0, attack.Damage, burst.ResolveTick);
                    end.OfProp = burst.OfProp;
                    end.Group = burst.Group = burst.Id;
                }
            }
        }

        // Whether a thing stands at a spot and not merely by it (one of 수정 꽂기 may lie within a step of the ring).
        static bool StandsAt(BossProp prop, Vec2 spot) => Vec2.Distance(prop.Position, spot) < 0.25f;

        // A prison's ring stands whole for the constellation after it (2026-12-25): in a fight most of it had gone by then
        // (pushed out by the crystals of 수정 꽂기 past MaxProps, swept away by the interlude, its seconds over), and the
        // constellation burst over a few or none. What went of itself rises again as it winds up; where the players broke
        // one it stays empty (Boss.CageSpots). Those not of the ring sink, so every crystal seen is one that bursts. Under
        // the boss's own body only the burst comes. The playtests' order laid at once without a prison has a ring of its own.
        void RaiseRing(Boss boss, long until)
        {
            if (boss.CageSpots.Count == 0 && _forcing) LayCageRing(boss);
            // A queen called back wakes with what she sleeps among still standing, which would take the ring's places (MaxProps).
            _props.RemoveAll(p => p.Owner == boss.Id && (p.Wakes || p.Kind == PropKind.Crystal && !boss.CageSpots.Any(s => StandsAt(p, s))));
            foreach (var spot in boss.CageSpots)
            {
                var crystal = PropsOf(boss, PropKind.Crystal).FirstOrDefault(p => StandsAt(p, spot))
                    ?? RaiseProp(boss, PropKind.Crystal, spot, 0, Math.Max(1, boss.MaxHealth * CageCrystalShare));
                if (crystal != null) crystal.Until = Math.Max(crystal.Until, until + TicksPerSecond);
            }
        }

        // ---- The crown's light (AttackShape.Beam) ----

        void LayBeam(Boss boss, BossAttack attack, Vec2 facing, long resolve, int cause)
        {
            int beams = Math.Max(1, attack.Count);
            for (int b = 0; b < beams; b++)
            {
                var way = Vec2.FromAngle(facing.Angle + (b - (beams - 1) / 2f) * attack.Angle * MathF.PI / 180f);
                var from = boss.Position;
                float left = attack.Length;
                BossProp skip = null;
                bool warped = false;
                for (int bends = 0; left > 0.1f; bends++)
                {
                    // A gate of its own (R4b, the void lord): in at one, out of the other, once.
                    var gate = warped ? default : PropsOf(boss, PropKind.Gate)
                        .Where(p => p != skip)
                        .Select(p => (Prop: p, Along: Vec2.Dot(p.Position - from, way)))
                        .Where(c => c.Along > 0.3f && c.Along < left && MathF.Abs(Vec2.Dot(c.Prop.Position - from, new Vec2(-way.Y, way.X))) <= c.Prop.Radius)
                        .OrderBy(c => c.Along).FirstOrDefault();
                    var exit = gate.Prop == null ? null : OtherGate(boss, gate.Prop);
                    if (exit != null)
                    {
                        AddHazard(boss, cause, HazardShape.Line, from, way, gate.Along, attack.Width, attack.Damage, resolve);
                        left -= gate.Along;
                        from = exit.Position;
                        skip = exit;
                        warped = true;
                        bends--;
                        continue;
                    }
                    var hit = bends >= BeamBends ? default : PropsOf(boss, PropKind.Crystal)
                        .Where(p => p != skip)
                        .Select(p => (Prop: p, Along: Vec2.Dot(p.Position - from, way)))
                        .Where(c => c.Along > 0.3f && c.Along < left && MathF.Abs(Vec2.Dot(c.Prop.Position - from, new Vec2(-way.Y, way.X))) <= c.Prop.Radius)
                        .OrderBy(c => c.Along).FirstOrDefault();
                    if (hit.Prop == null)
                    {
                        AddHazard(boss, cause, HazardShape.Line, from, way, left, attack.Width, attack.Damage, resolve);
                        break;
                    }
                    AddHazard(boss, cause, HazardShape.Line, from, way, hit.Along, attack.Width, attack.Damage, resolve);
                    from = from + way * hit.Along;
                    left -= hit.Along;
                    skip = hit.Prop;
                    // It turns toward the arena's middle.
                    var toMiddle = boss.Home - from;
                    float turn = BeamTurn * MathF.PI / 180f;
                    var left90 = Vec2.FromAngle(way.Angle + turn);
                    var right90 = Vec2.FromAngle(way.Angle - turn);
                    way = Vec2.Dot(left90, toMiddle) >= Vec2.Dot(right90, toMiddle) ? left90 : right90;
                }
            }
        }

        // ---- The marked volley (AttackShape.Mark) ----

        void LayMarks(Boss boss, BossAttack attack, Player target, List<Player> fighters, long resolve, int cause)
        {
            var marked = new List<Player> { target };
            var rest = fighters.Where(p => p != target).ToList();
            while (marked.Count < attack.Count && rest.Count > 0)
            {
                var next = rest[_random.Next(rest.Count)];
                rest.Remove(next);
                marked.Add(next);
            }
            foreach (var player in marked)
            {
                var mark = AddHazard(boss, cause, HazardShape.Circle, player.Position, boss.Facing, attack.Radius, 0, attack.Damage, resolve);
                mark.Follows = player.Id;
                mark.LockTick = resolve - Ticks(MarkLock);
            }
        }

        // A marked circle keeps over its player until it locks.
        void FollowMark(Hazard hazard)
        {
            if (hazard.Follows == 0 || Tick >= hazard.LockTick) return;
            var player = FindPlayer(hazard.Follows);
            if (player != null && !player.IsDead) hazard.Position = hazard.Mirrored && FindBoss(hazard.Source) is Boss boss ? Across(boss, player.Position) : player.Position;
        }

        // ---- The volley of bands (AttackShape.Bands) ----

        // The arena cut across into count bands, the first on the boss's side, landing spread seconds one after another.
        void LayBands(Boss boss, BossAttack attack, long resolve, int cause)
        {
            var off = boss.Home - boss.Position;
            var way = off.LengthSquared > 1 ? off.Normalized : boss.Facing;
            var side = new Vec2(-way.Y, way.X);
            float reach = boss.ArenaRadius + 1;
            float band = reach * 2 / attack.Count;
            // With an angle (2026-11-29, Morg's volley): a second sweep that far round comes after the first, so one
            // band to step into is not enough (across, then along).
            int sweeps = attack.Angle > 0 ? 2 : 1;
            for (int sweep = 0; sweep < sweeps; sweep++)
            {
                if (sweep == 1)
                {
                    way = Vec2.FromAngle(way.Angle + attack.Angle * MathF.PI / 180f);
                    side = new Vec2(-way.Y, way.X);
                }
                long from = resolve + (sweep == 0 ? 0 : Ticks(attack.Spread * (attack.Count - 1) + BandSweepGap));
                for (int i = 0; i < attack.Count; i++)
                {
                    var middle = boss.Home + way * (-reach + band * (i + 0.5f));
                    AddHazard(boss, cause, HazardShape.Line, middle - side * reach, side, reach * 2, band, attack.Damage, from + Ticks(attack.Spread * i)).Order = sweep * attack.Count + i + 1;
                }
            }
        }

        // Seconds between the last band of a volley's first sweep and the first of its second.
        public const float BandSweepGap = 0.7f;

        // Ticks until the last of an attack's sequence lands (its rest covers them, so no other comes on top).
        long SequenceLeft(Boss boss, int cause) =>
            _hazards.Where(h => h.Source == boss.Id && h.Cause == cause && h.Order > 0).Select(h => h.ResolveTick - Tick).DefaultIfEmpty(0).Max();

        // ---- Banners ----

        // Where hellfire falls with a banner standing (AttackTarget.Banner): its nearest banner.
        Vec2? BannerSpot(Boss boss, Vec2 near) => PropsOf(boss, PropKind.Banner).OrderBy(p => Vec2.Distance(p.Position, near)).Select(p => (Vec2?)p.Position).FirstOrDefault();

        // A banner broken: in the interlude, the interlude ends (WorkInterlude); else the boss staggers.
        void BannerBroken(BossProp banner)
        {
            var boss = FindBoss(banner.Owner);
            if (boss == null || boss.IsDead || boss.Invulnerable || boss.State == BossState.Dormant) return;
            if (LowerPlague(boss, banner)) return;
            boss.Attack = null;
            boss.RepeatsLeft = 0;
            boss.RepeatNext = false;
            boss.ChargesLeft = 0;
            boss.Cues = false;
            boss.State = BossState.Stun;
            boss.StateTicks = Ticks(BannerStunSeconds);
            _events.Add(new SimEvent(SimEventType.Impact, boss.Id, amount: 5));
        }

        // A charge that runs into a crystal of its own: the crystal shatters and the charge stops there (no stun).
        BossProp CrystalHit(Boss boss) => PropsOf(boss, PropKind.Crystal)
            .FirstOrDefault(p => Vec2.Distance(p.Position, boss.Position) <= p.Radius + boss.Definition.Radius);

        // ---- The interlude (BossInterlude, T9) ----

        public static bool InInterlude(Boss boss) => boss.State == BossState.Interlude;

        void StartInterlude(Boss boss, List<Player> fighters)
        {
            var interlude = boss.Definition.Interlude;
            boss.InterludeNext = false;
            boss.Attack = null;
            boss.RepeatsLeft = 0;
            boss.RepeatNext = false;
            boss.State = BossState.Interlude;
            boss.StateTicks = Ticks(interlude.Seconds);
            // What attacks raised goes, so the interlude's own fit beside what stands for the phase.
            _props.RemoveAll(p => p.Owner == boss.Id && p.Until >= 0);
            float floor = FloorRadius(boss);
            var crowd = fighters.Count > 0 ? fighters.Aggregate(Vec2.Zero, (sum, p) => sum + p.Position) / fighters.Count : boss.Home;
            var back = (boss.Home - crowd).LengthSquared > 0.25f ? (boss.Home - crowd).Normalized : boss.Facing * -1;
            if (interlude.Kind == InterludeKind.Mist) StartMist(boss, interlude);
            else if (interlude.Kind == InterludeKind.Maze) StartMaze(boss, interlude);
            else if (interlude.Kind == InterludeKind.Eggs)
            {
                // The queen hangs over the middle; her eggs lie evenly round it.
                boss.Position = boss.Home;
                float turn = new GameRandom(_forageSeed + (ulong)Tick, stream: 5000 + (ulong)boss.Id).NextFloat() * 2 * MathF.PI;
                for (int i = 0; i < interlude.Count; i++)
                {
                    var at = Collision.Resolve(Map, boss.Arena.Out(Vec2.FromAngle(turn + i * 2 * MathF.PI / interlude.Count), floor * 0.6f), PropRadius(PropKind.Egg));
                    AddInterludeProp(boss, PropKind.Egg, at);
                }
            }
            else
            {
                // Morg stands back behind his banner; his legion charges.
                boss.Position = boss.Arena.Out(back, Math.Max(0, floor * 0.75f - boss.Definition.Radius));
                boss.Facing = back * -1;
                AddInterludeProp(boss, PropKind.Banner, Collision.Resolve(Map, boss.Arena.Out(back, floor * 0.4f), PropRadius(PropKind.Banner)));
                boss.ChargesToCome = interlude.Count;
                boss.ChargeTicks = Ticks(LegionFirst);
            }
            _events.Add(new SimEvent(SimEventType.Cue, boss.Id, amount: CueInterlude, direction: boss.Facing));
        }

        // How long the images the wraith forms out of its mist last (R4b).
        const float CloneMistSeconds = 12;

        // The Cue's Amount as an interlude starts and as it ends.
        public const int CueInterlude = 2;
        public const int CueInterludeOver = 3;

        void AddInterludeProp(Boss boss, PropKind kind, Vec2 at)
        {
            var mine = _props.Where(p => p.Owner == boss.Id).ToList();
            if (mine.Count >= BossTerrainSheet.MaxProps) _props.Remove(mine.OrderBy(p => p.Id).First());
            // It stands as long as the interlude (Until -1 is "for the phase"; the interlude takes it away at its end).
            _props.Add(new BossProp(_nextId++, boss.Id, kind, at, PropRadius(kind), PropHealthFor(boss, kind)) { Interlude = true });
        }

        void WorkInterlude(Boss boss, List<Player> fighters)
        {
            var interlude = boss.Definition.Interlude;
            if (interlude.Kind == InterludeKind.Legion && boss.ChargesToCome > 0 && --boss.ChargeTicks <= 0 && fighters.Count > 0)
            {
                // The ranks as the phase before had them: the interlude is its own test, not the last phase's hardest.
                var charge = interlude.Charge.ForPhase(Math.Max(1, interlude.Phase - 1));
                var target = fighters[_random.Next(fighters.Count)];
                LayWaves(boss, charge, target, Tick + Ticks(charge.Telegraph), Cause(boss, charge));
                boss.ChargesToCome--;
                boss.ChargeTicks = Ticks(Math.Max(1, (interlude.Seconds - LegionFirst - 2) / Math.Max(1, interlude.Count - 1)));
            }
            if (interlude.Kind == InterludeKind.Mist) WorkMist(boss, interlude, fighters);
            var task = interlude.Kind == InterludeKind.Eggs ? PropKind.Egg : PropKind.Banner;
            // The mist and the maze (R4b) last their time.
            bool done = (interlude.Kind == InterludeKind.Eggs || interlude.Kind == InterludeKind.Legion) && !_props.Any(p => p.Owner == boss.Id && p.Interlude && p.Kind == task);
            if (done || --boss.StateTicks <= 0) EndInterlude(boss, fighters);
        }

        void EndInterlude(Boss boss, List<Player> fighters)
        {
            var interlude = boss.Definition.Interlude;
            foreach (var egg in _props.Where(p => p.Owner == boss.Id && p.Interlude && p.Kind == PropKind.Egg).ToList())
            {
                // An egg left whole hatches.
                if (interlude.Hatch != null)
                {
                    var at = Collision.Resolve(Map, egg.Position, interlude.Hatch.Radius);
                    if (!Collision.Overlaps(Map, at, interlude.Hatch.Radius)) SpawnEnemy(interlude.Hatch, at).FromBoss = true;
                }
                _events.Add(new SimEvent(SimEventType.Impact, boss.Id, amount: 2, position: egg.Position));
            }
            _props.RemoveAll(p => p.Owner == boss.Id && p.Interlude);
            // The legion's charges not yet come do not come.
            _hazards.RemoveAll(h => h.Source == boss.Id && (h.Shape == HazardShape.Wave && Tick < h.StartTick || h.Safe || h.Shape == HazardShape.Maze));
            boss.ChargesToCome = 0;
            // Out of the mist with its images (R4b).
            if (interlude.Kind == InterludeKind.Mist)
            {
                if (boss.CloneSpots.Count == 0) LayCloneSpots(boss, interlude.Count, Tick, 0);
                _hazards.RemoveAll(h => h.Source == boss.Id && h.Damage == 0 && boss.CloneSpots.Any(s => Vec2.Distance(s, h.Position) < 1e-3f));
                FormClones(boss, CloneMistSeconds);
            }
            _events.Add(new SimEvent(SimEventType.Cue, boss.Id, amount: CueInterludeOver, direction: boss.Facing));
            if (fighters.Count > 0) ChooseAttack(boss, fighters);
            else
            {
                boss.State = BossState.Recover;
                boss.StateTicks = 1;
            }
        }

        // For the playtests: the interlude starts now (the boss put in its phase first).
        internal bool ForceInterlude(Boss boss)
        {
            var interlude = boss.Definition.Interlude;
            var fighters = Fighters(boss);
            if (interlude == null || boss.IsDead || boss.State == BossState.Dormant || fighters.Count == 0) return false;
            boss.Phase = Math.Max(boss.Phase, interlude.Phase);
            ClearAttacksFrom(boss);
            PlaceProps(boss);
            StartInterlude(boss, fighters);
            return true;
        }
    }
}
