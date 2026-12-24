using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The void devourer's own (EB6, Docs/EndgameBosses.md 2.6절): a body so big it crosses the arena in one run (N16,
    // AttackShape.Pass), a mouth that swallows a player whole until they are spat out (N17, AttackShape.Swallow), parts
    // of its body that break and take a blow's strength with them, and a floor of isles over the void, struck whole and
    // broken off for good (N18, ArenaForm.Isles, AttackTarget.Island).
    public sealed partial class World
    {
        // ---- N16: a run across the whole arena ----

        // How far behind its head the crossing body still strikes.
        public const float PassBody = 9f;
        // How far beyond the rim it comes from.
        const float PassRim = 3f;

        // Where a run through the target begins (beyond the rim), its way and where its head comes to rest: over the
        // farthest ground along the way, so whoever it passed can reach it. The body hides from the wind-up on.
        void PlanPass(Boss boss, BossAttack attack, Player target)
        {
            var way = target.Position - boss.Position;
            way = way.LengthSquared > 1e-4f ? way.Normalized : boss.Facing;
            float reach = boss.ArenaRadius * 2 + PassRim;
            float back = 0;
            while (back < reach && boss.Arena.Holds(target.Position - way * back, 0)) back += 0.5f;
            boss.PassFrom = target.Position - way * (back + PassRim);
            float ahead = 0, last = 0;
            for (; ahead < reach; ahead += 0.5f)
            {
                var at = target.Position + way * ahead;
                if (!boss.Arena.Holds(at, 0)) break;
                if (Stands(at)) last = ahead;
            }
            boss.LandAt = target.Position + way * last;
            boss.Facing = way;
            boss.ChargeDirection = way;
        }

        bool Stands(Vec2 at) => Map.InBounds(TileMap.Cell(at.X), TileMap.Cell(at.Y)) && !Map.IsSolid(TileMap.Cell(at.X), TileMap.Cell(at.Y));

        // Out of the void at the rim, and across.
        void BeginPass(Boss boss, BossAttack attack)
        {
            boss.Position = boss.PassFrom;
            boss.State = BossState.Charge;
            boss.StateTicks = Ticks(Vec2.Distance(boss.PassFrom, boss.LandAt) / attack.Speed) + 1;
            boss.ChargeHits.Clear();
            boss.ChargeFrom = boss.PassFrom;
        }

        void Pass(Boss boss)
        {
            var attack = boss.Attack;
            var way = boss.ChargeDirection;
            float left = Vec2.Dot(boss.LandAt - boss.Position, way);
            boss.Position = left <= attack.Speed * TickSeconds ? boss.LandAt : boss.Position + way * (attack.Speed * TickSeconds);
            boss.Facing = way;
            float gone = Math.Min(PassBody, Vec2.Distance(boss.ChargeFrom, boss.Position));
            var tail = boss.Position - way * gone;
            foreach (var player in _players)
            {
                if (player.IsDead || player.Held || boss.ChargeHits.Contains(player.Id) || !InLane(player.Position, tail, boss.Position, attack.Width / 2)) continue;
                boss.ChargeHits.Add(player.Id);
                AfflictPlayer(player, boss.Id, HurtPlayer(player, boss.Id, attack.Damage, Cause(boss, attack)));
            }
            if (--boss.StateTicks > 0) return;
            boss.Position = boss.LandAt;
            _events.Add(new SimEvent(SimEventType.Impact, boss.Id, amount: 5));
            var fighters = Fighters(boss);
            if (boss.ChargesLeft > 0 && fighters.Count > 0)
            {
                boss.ChargesLeft--;
                var next = PickTarget(boss, AttackTarget.Nearest, fighters);
                boss.TargetId = next.Id;
                StartTelegraph(boss, next, fighters, again: true);
                return;
            }
            boss.State = BossState.Recover;
            boss.StateTicks = Ticks(attack.Cooldown * Tempo(boss.Phase));
        }

        // ---- N17: swallowed ----

        // How long one stays inside, and the beats struck inside that get them out sooner; how often one beats while the
        // attack is held.
        public const float SwallowSeconds = 6;
        public const int SwallowBeats = 12;
        const float SwallowBeat = 0.25f;
        // Nothing strikes one just spat out for this long: they come down wherever its marks happen to be.
        const float SpatGrace = 0.7f;
        // What being snapped up itself does of the attack's damage; the rest comes if nobody gets them out in time.
        const float SnapShare = 0.35f;
        // The scales over its throat: what a companion must do to them to have it spit out whoever is inside.
        const float ThroatShare = 0.015f;

        // Caught in the snap (UpdateHazards): in, unless it holds as many as it can already.
        void Swallow(Boss boss, Player player, int most, int damage, int cause)
        {
            if (player.IsDead || player.Held || boss.IsDead || _players.Count(p => p.SwallowedBy == boss.Id) >= most) return;
            player.SwallowedBy = boss.Id;
            player.SwallowTick = Tick + Ticks(SwallowSeconds);
            player.SwallowDamage = damage;
            player.SwallowCause = cause;
            player.SwallowBeats = 0;
            player.Position = boss.Position;
            player.Corrections++;
            if (!PropsOf(boss, PropKind.Throat).Any())
                _props.Add(new BossProp(_nextId++, boss.Id, PropKind.Throat, ThroatAt(boss), 0.9f, Math.Max(1, boss.MaxHealth * ThroatShare)));
        }

        static Vec2 ThroatAt(Boss boss) => boss.Position + boss.BodyWay * (boss.Definition.Radius * 0.7f);

        // Every tick inside: carried along, beating at the walls while the attack is held.
        void UpdateSwallowed(Player player)
        {
            if (player.SwallowedBy == 0) return;
            var boss = _bosses.FirstOrDefault(b => b.Id == player.SwallowedBy);
            if (player.IsDead || boss == null || boss.IsDead || boss.State == BossState.Dormant)
            {
                SpitOut(boss, player);
                return;
            }
            player.Position = boss.Position;
            if (player.Attacking && Tick % Ticks(SwallowBeat) == 0)
            {
                player.SwallowBeats++;
                _events.Add(new SimEvent(SimEventType.Attack, player.Id, direction: player.Facing));
            }
            bool late = Tick >= player.SwallowTick;
            if (!late && player.SwallowBeats < SwallowBeats) return;
            SpitOut(boss, player);
            player.SpatUntil = 0;
            if (late) AfflictPlayer(player, boss.Id, HurtPlayer(player, boss.Id, player.SwallowDamage, player.SwallowCause));
            player.SpatUntil = Tick + Ticks(SpatGrace);
        }

        // Out before its mouth, on the nearest ground.
        void SpitOut(Boss boss, Player player)
        {
            player.SwallowedBy = 0;
            player.SpatUntil = Tick + Ticks(SpatGrace);
            if (boss != null)
            {
                player.Position = GroundNear(boss, boss.Position + boss.Facing * (boss.Definition.Radius + 1.5f));
                _events.Add(new SimEvent(SimEventType.Impact, boss.Id, amount: 3, position: player.Position));
                if (!_players.Any(p => p.SwallowedBy == boss.Id)) _props.RemoveAll(p => p.Owner == boss.Id && p.Kind == PropKind.Throat);
            }
            player.Corrections++;
        }

        void SpitOutAll(Boss boss)
        {
            foreach (var player in _players) if (player.SwallowedBy == boss.Id) SpitOut(boss, player);
        }

        // ---- The parts of its body ----

        // What share of its health each takes to break, and what breaking one costs the body itself.
        public const float PartShare = 0.08f;
        public const float PartCost = 0.04f;
        // How fast its long body swings round behind its head (radians a second).
        public const float BodyTurn = 1.4f;
        // Where they are along the body from the head, and out to the side.
        public const float EyeAhead = 1.2f, FinBack = 3.4f, FinSide = 2.5f, TailBack = 8.6f;

        public static bool IsPart(PropKind kind) => kind == PropKind.Eye || kind == PropKind.Fin || kind == PropKind.Tail;

        // Order 1 is its left fin, 2 its right.
        public static Vec2 PartAt(Vec2 head, Vec2 facing, Vec2 body, PropKind kind, int order) => kind switch
        {
            PropKind.Eye => head + facing * EyeAhead,
            PropKind.Fin => head + body * FinBack + new Vec2(-body.Y, body.X) * (order == 1 ? -FinSide : FinSide),
            _ => head + body * TailBack,
        };

        void GrowParts(Boss boss)
        {
            foreach (var (kind, order) in new[] { (PropKind.Eye, 0), (PropKind.Fin, 1), (PropKind.Fin, 2), (PropKind.Tail, 0) })
            {
                if (_props.Any(p => p.Owner == boss.Id && p.Kind == kind && p.Order == order)) continue;
                float radius = kind == PropKind.Eye ? 0.9f : 1.1f;
                _props.Add(new BossProp(_nextId++, boss.Id, kind, PartAt(boss.Position, boss.Facing, boss.BodyWay, kind, order), radius, Math.Max(1, boss.MaxHealth * PartShare)) { Order = order });
            }
        }

        bool PartGone(Boss boss, PropKind kind, int order = 0) => !_props.Any(p => p.Owner == boss.Id && p.Kind == kind && p.Order == order);

        // From the sixth awakening its broken parts grow back as a phase begins; from the third it swallows two.
        public const int RegrowAwakening = 6, TwoMouthsAwakening = 3, TwoIslesAwakening = 9;

        // Every tick of a floating boss's fight: its body swings after its head, its parts with it, and its isles fall.
        void WorkFloater(Boss boss)
        {
            if (!boss.Definition.Floats) return;
            if (boss.PartsPhase == 0 || boss.PartsPhase < boss.Phase && boss.Awakening >= RegrowAwakening)
            {
                if (boss.PartsPhase == 0) boss.BodyWay = boss.Facing * -1;
                GrowParts(boss);
            }
            boss.PartsPhase = boss.Phase;
            Swim(boss);
            // While its breath goes round its head goes with it, and the rest after: what is on it is where it is seen.
            var ahead = boss.Facing;
            if (boss.State == BossState.Recover || boss.State == BossState.Approach)
                foreach (var breath in SweepsOf(boss).Where(Turning)) ahead = breath.Direction;
            boss.BodyWay = SwingBody(boss.BodyWay, ahead, boss.State == BossState.Charge ? 100 : BodyTurn * TickSeconds);
            foreach (var prop in _props)
            {
                if (prop.Owner != boss.Id) continue;
                prop.Hidden = boss.Away;
                if (IsPart(prop.Kind)) prop.Position = PartAt(boss.Position, ahead, boss.BodyWay, prop.Kind, prop.Order);
                else if (prop.Kind == PropKind.Throat) prop.Position = ThroatAt(boss);
            }
            if (!_players.Any(p => p.SwallowedBy == boss.Id)) _props.RemoveAll(p => p.Owner == boss.Id && p.Kind == PropKind.Throat);
            BreakIsles(boss);
            WorkFootings(boss);
            WorkHoles(boss);
        }

        // The body's way (from the head back) turned toward straight behind the head by at most turn radians.
        public static Vec2 SwingBody(Vec2 body, Vec2 facing, float turn)
        {
            float to = (facing * -1).Angle, from = body.LengthSquared > 1e-6f ? body.Angle : to;
            float off = to - from;
            while (off > MathF.PI) off -= 2 * MathF.PI;
            while (off < -MathF.PI) off += 2 * MathF.PI;
            return Vec2.FromAngle(from + Math.Clamp(off, -turn, turn));
        }

        // A part of it, or the scales over its throat, was struck to pieces (StrikeProp).
        void PartBroken(BossProp prop)
        {
            if (!IsPart(prop.Kind) && prop.Kind != PropKind.Throat && prop.Kind != PropKind.Belly || FindBoss(prop.Owner) is not Boss boss || boss.IsDead) return;
            if (prop.Kind == PropKind.Throat) SpitOutAll(boss);
            else if (prop.Kind == PropKind.Belly) LightOut(boss, prop);
            else DamageBoss(boss, 0, (int)MathF.Min(boss.Health - 1, boss.MaxHealth * PartCost), critical: false);
        }

        // ---- N18: the isles over the void ----

        public const float MiddleIsle = 6.2f, OuterIsle = 4.3f, IsleReach = 13f;
        // How far the void between and around them reaches.
        public const float IslesSpan = 18f;
        // The seconds an isle shakes before it falls.
        public const float IsleShake = 2.5f;

        // Where an outer isle lies: 0 below (the way in), then right, above, left.
        public static Vec2 IsleOffset(int isle) => Vec2.FromAngle(-MathF.PI / 2 + isle * MathF.PI / 2) * IsleReach;

        // The isle that falls at the third phase, and the second from the ninth awakening.
        public const int FirstToFall = 3, SecondToFall = 1;

        public static bool OnIsles(Boss boss) => boss.Arena.Form == ArenaForm.Isles;

        // Every isle still standing: its middle and how big it is, the middle one first.
        public List<(Vec2 At, float Radius)> IslesOf(Boss boss)
        {
            var isles = new List<(Vec2, float)>();
            if (!OnIsles(boss)) return isles;
            isles.Add((boss.Home, MiddleIsle));
            for (int i = 0; i < 4; i++)
                if (Stands(boss.Home + IsleOffset(i))) isles.Add((boss.Home + IsleOffset(i), OuterIsle));
            return isles;
        }

        // The isle someone stands on, or the nearest.
        (Vec2 At, float Radius) IsleOf(Boss boss, Vec2 at)
        {
            var isles = IslesOf(boss);
            return isles.Count == 0 ? (at, 0) : isles.OrderBy(i => Vec2.Distance(i.At, at) - i.Radius).First();
        }

        // Whether a spot is on an outer isle still standing: where the one that swallows the middle whole cannot reach.
        bool OnOuterIsle(Boss boss, Vec2 at) => IslesOf(boss).Skip(1).Any(i => Vec2.Distance(i.At, at) <= i.Radius);

        // Open ground nearest a spot, for one thrown or fallen.
        Vec2 GroundNear(Boss boss, Vec2 at)
        {
            if (OnIsles(boss) && !Stands(at))
            {
                var isle = IsleOf(boss, at);
                var off = at - isle.At;
                if (off.Length > isle.Radius - 1) at = isle.At + off.Normalized * (isle.Radius - 1);
            }
            return Collision.Resolve(Map, at, PlayerRadius);
        }

        // At its last phase an isle shakes and falls into the void with whoever is still on it, to stand again only once
        // the fight is over (SettleLair); from the ninth awakening another goes after it.
        void BreakIsles(Boss boss)
        {
            if (!OnIsles(boss) || boss.Phase < 3 || boss.State == BossState.Roar || LairOf(boss) is not DungeonInstance lair) return;
            var flag = lair.Has(DungeonFlags.LairPhase3) ? DungeonFlags.LairPhase4 : DungeonFlags.LairPhase3;
            if (lair.Has(flag) || flag == DungeonFlags.LairPhase4 && boss.Awakening < TwoIslesAwakening) return;
            var isle = boss.Home + IsleOffset(flag == DungeonFlags.LairPhase3 ? FirstToFall : SecondToFall);
            if (boss.IsleFalls < 0)
            {
                boss.IsleFalls = Tick + Ticks(IsleShake);
                AddHazard(boss, 0, HazardShape.Circle, isle, boss.Facing, OuterIsle, 0, 0, boss.IsleFalls);
                return;
            }
            if (Tick < boss.IsleFalls) return;
            boss.IsleFalls = -1;
            Progress(lair, flag);
            // What it had eaten of that isle goes with it.
            foreach (var hole in boss.Holes.Where(h => Vec2.Distance(h.At, isle) <= OuterIsle).ToList()) CloseHole(boss, hole);
            _events.Add(new SimEvent(SimEventType.Impact, boss.Id, amount: 10, position: isle));
            foreach (var player in _players)
            {
                if (player.IsDead || player.Held || !boss.Arena.Holds(player.Position, 0) || Stands(player.Position)) continue;
                var at = player.Position;
                player.Position = GroundNear(boss, at);
                player.Corrections++;
                _events.Add(new SimEvent(SimEventType.MonsterFx, player.Id, TileMap.Cell(at.Y) * Map.Width + TileMap.Cell(at.X), MonsterFxFall, position: player.Position));
                HurtPlayer(player, 0, Math.Max(1, player.Stats.MaxHealth * FallShare), armor: false, dodge: false, kind: "추락");
            }
        }

        // The hole a fallen isle left stays until the fight is over, and shots cross the void between the isles.
        bool OverVoid(Vec2 at) => Map.InPocket(at) && Map.InBounds(TileMap.Cell(at.X), TileMap.Cell(at.Y)) && Map[TileMap.Cell(at.X), TileMap.Cell(at.Y)] == TileType.BrokenPlate;

        // Set back or felled: nothing of this carries to the next fight.
        void SettleFloater(Boss boss)
        {
            SpitOutAll(boss);
            ForgetHoles(boss);
            _props.RemoveAll(p => p.Owner == boss.Id && (IsPart(p.Kind) || p.Kind == PropKind.Throat));
            boss.PartsPhase = 0;
            boss.IsleFalls = -1;
            SettleOldKing(boss);
        }
    }
}
