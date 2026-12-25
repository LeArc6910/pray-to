using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // ---- The black-winged apostle's own (EB10, Docs/PostEndingBosses.md 2.2), each a shape or a boost any boss may use:
    //  - feathers (N31, AttackShape.Feathers): black feathers fly out in a fan, stick in the ground, and the sword's
    //    charge (its follow) runs along the stuck one nearest its target;
    //  - guard (N32, AttackShape.Guard): struck from the front behind its sword it takes nothing and answers with a ring
    //    of feathers with openings; from behind it is struck as ever, and left alone it stands open;
    //  - lamps (N33, PropKind.Lamp in the props column): it comes down beside one that is lit, puts them out unless
    //    somebody keeps them, and its last judgment spares one player by each still lit;
    //  - the sky falling (N34, AttackShape.Skyfall): walls of feathers, one after another, each leaving one lane. ----
    public sealed partial class World
    {
        // The guard's first moment, wings folding in: what strikes it then still lands.
        public const float GuardRaise = 0.4f;
        // The least a wall of feathers takes to fall, and how long before it comes down its landing is marked.
        public const float LeastFall = 0.9f;
        public const float FallLanding = 1.2f;
        // The first wall takes this many times as long as the rest: from wherever everyone stood.
        const float FirstFall = 1.4f;
        // How far the lane moves from one wall to the next.
        const float LaneLeast = 1.2f, LaneMost = 2.2f;
        // A wall hits for this share of the finisher; its landing for all of it.
        public const float WallShare = 0.5f;
        const float FallMargin = 2;

        // Two neighbouring feathers are left out for each opening of a ring.
        const int GapShots = 2;
        public const float WhiteSpeed = 1.7f;
        const float ShedSpeed = 5, ShedShare = 0.35f, FeatherRadius = 0.3f;
        const float SideShare = 0.7f, SideWidth = 0.9f;
        public const float PlumeSeconds = 0.6f;
        const float PlumeShare = 0.4f, PlumeSpeed = 5.5f;
        // A stuck feather keeps the way it flew for the screen, all but still.
        const float QuillCreep = 0.01f;

        // Awakened (N19): a fourth cut from here, a ring as it comes down from here.
        public const int FourthCutAwakening = 3;
        public const int PlumeAwakening = 9;

        // Alone, this many of its lamps always stay lit; in company one more than there are players.
        public const int LampsLeftAlone = 4;

        public const int CueHop = 20;
        public const int CueParry = 21;
        public const int CueSnuff = 22;

        // Whether what it throws are feathers (ShotLook.Feather).
        static bool Plumed(Boss boss) => boss.Plumes || boss.Definition.Attacks.Any(a => a.Shape == AttackShape.Feathers);

        // Whether shot i of a ring of count is one of its openings', gaps of them evenly round.
        public static bool InGap(int i, int count, int gaps)
        {
            if (gaps <= 0) return false;
            for (int g = 0; g < gaps; g++)
            {
                int from = g * count / gaps;
                if (i >= from && i < from + GapShots) return true;
            }
            return false;
        }

        void Ring(Boss boss, BossAttack attack, int count, int gaps, float speed, float radius, float damage)
        {
            float start = AimAngle(boss.AimStep);
            for (int i = 0; i < count; i++)
                if (!InGap(i, count, gaps)) Loose(boss, attack, Vec2.FromAngle(start + 2 * MathF.PI * i / count), speed, radius, damage, ProjectileSeconds);
        }

        Projectile Loose(Boss boss, BossAttack attack, Vec2 way, float speed, float radius, float damage, float seconds, ShotLook look = ShotLook.Feather)
        {
            var shot = new Projectile(_nextId++, boss.Id, Cause(boss, attack), boss.Position + way * boss.Definition.Radius, way * speed, radius, damage, Ticks(seconds)) { Look = look };
            _projectiles.Add(shot);
            return shot;
        }

        // Every tick of the fight: the walls of the sky as they fall due, a ring after a landing.
        void WorkApostle(Boss boss, List<Player> fighters)
        {
            WorkPlumes(boss, fighters);
            if (boss.PlumeTicks > 0 && --boss.PlumeTicks == 0 && boss.Attack is BossAttack leap && leap.Plume > 0)
                Ring(boss, leap, leap.Plume, 3, PlumeSpeed, FeatherRadius, leap.Damage * PlumeShare);
            if (boss.State == BossState.Telegraph && boss.Attack?.Shape == AttackShape.Skyfall && Tick >= boss.FallNext) NextFall(boss, fighters);
        }

        void ForgetApostle(Boss boss)
        {
            boss.LungeNext = false;
            boss.PlumeTicks = 0;
            boss.FallsLeft = 0;
            boss.LampHeld = boss.LampReady = 0;
            ForgetQuills(boss);
            if (boss.Plumes) boss.Rides.Clear();
        }

        // ---- N31: stuck feathers and the charge along them ----

        // One fan a player, each at its own; where each goes is marked without harm (the feathers hurt).
        void AimFans(Boss boss, BossAttack attack, Player target, List<Player> fighters, long resolve, int cause)
        {
            boss.Fans.Clear();
            foreach (var fighter in fighters.OrderBy(p => p == target ? 0 : 1).ThenBy(p => p.Id))
            {
                var toward = fighter.Position - boss.Position;
                float angle = toward.LengthSquared > 1e-6f ? toward.Angle : boss.Facing.Angle;
                boss.Fans.Add(angle);
                AddHazard(boss, cause, HazardShape.Cone, boss.Position, Vec2.FromAngle(angle), attack.Length, attack.Angle, 0, resolve);
            }
        }

        void ThrowFans(Boss boss, BossAttack attack)
        {
            // In company fewer each, so a snapshot carries them all.
            int count = boss.Fans.Count > 1 ? Math.Min(attack.Count, 5) : attack.Count;
            float spread = attack.Angle * MathF.PI / 180;
            foreach (float at in boss.Fans)
                for (int i = 0; i < count; i++)
                {
                    var way = Vec2.FromAngle(count == 1 ? at : at - spread / 2 + spread * i / (count - 1));
                    // Never past the floor it fights on: what sticks can be seen and run along.
                    float reach = boss.Definition.Radius;
                    while (reach < attack.Length && boss.Arena.Holds(boss.Position + way * (reach + 0.25f), FloorRadius(boss) - boss.ArenaRadius)) reach += 0.25f;
                    var feather = Loose(boss, attack, way, attack.Speed, attack.Radius, attack.Damage, Math.Max(TickSeconds, (reach - boss.Definition.Radius) / attack.Speed));
                    feather.Sticks = Ticks(attack.Spread + (boss.Fans.Count - 1) * 1.4f);
                }
            boss.LungeNext = attack.FollowUp != null && boss.Uses(attack.FollowUp);
        }

        // A feather at the end of its flight: it sticks there a while, harmless. False when it is not one that sticks.
        static bool Stick(Projectile shot)
        {
            if (shot.Sticks <= 0) return false;
            shot.RemainingTicks = shot.Sticks;
            shot.Sticks = 0;
            shot.Stuck = true;
            shot.Look = ShotLook.Quill;
            shot.Velocity = shot.Velocity.Normalized * QuillCreep;
            return true;
        }

        // The charge that follows its fan, once the feathers have stuck: a run for each player in company.
        void Lunge(Boss boss, List<Player> fighters)
        {
            boss.LungeNext = false;
            int runs = Math.Max(0, boss.Fans.Count - 1);
            boss.Attack = boss.Attack.FollowUp.ForPhase(boss.Phase);
            var target = PickTarget(boss, boss.Attack.Target, fighters);
            boss.TargetId = target.Id;
            StartTelegraph(boss, target, fighters);
            boss.ChargesLeft += Math.Min(runs, 2);
        }

        // Toward the stuck feather nearest the target, for a charge that follows a fan; null for any other.
        Vec2? AlongQuill(Boss boss, BossAttack attack, Player target)
        {
            if (attack.Shape != AttackShape.Charge || !boss.Definition.Attacks.Any(a => a.Shape == AttackShape.Feathers && a.FollowUp == attack.Base)) return null;
            var quill = _projectiles.Where(p => p.Stuck && p.Source == boss.Id && Vec2.Distance(p.Position, boss.Position) > 1).OrderBy(p => OffWay(boss.Position, p.Position, target.Position)).ThenBy(p => p.Id).FirstOrDefault();
            return quill == null ? (Vec2?)null : (quill.Position - boss.Position).Normalized;
        }

        // How far off the straight way through a stuck feather one stands.
        static float OffWay(Vec2 from, Vec2 through, Vec2 at)
        {
            var way = (through - from).Normalized;
            var off = at - from;
            return Vec2.Dot(off, way) < 0 ? 100 + off.Length : Math.Abs(way.X * off.Y - way.Y * off.X);
        }

        // ---- Its cuts in company (boost hop), and its shed feathers (boost shed) ----

        // Each cut after the first is made beside whoever is farthest: it flits there, on the near side of them.
        Player HopToFarthest(Boss boss, List<Player> fighters)
        {
            var target = fighters.OrderByDescending(p => Vec2.Distance(p.Position, boss.Position)).ThenBy(p => p.Id).First();
            boss.TargetId = target.Id;
            var way = target.Position - boss.Position;
            if (way.Length <= boss.Definition.Radius + PlayerRadius + 1.2f) return target;
            var from = boss.Position;
            var spot = LandingFor(boss, target.Position - way.Normalized * (boss.Definition.Radius + PlayerRadius + 0.6f));
            boss.Position = spot;
            boss.LastPosition = spot;
            _events.Add(new SimEvent(SimEventType.Cue, boss.Id, amount: CueHop, direction: way.Normalized, position: from));
            return target;
        }

        void Shed(Boss boss, BossAttack attack, float ran)
        {
            if (attack.Shed <= 0) return;
            boss.ShedRun += ran;
            if (boss.ShedRun < attack.Shed) return;
            boss.ShedRun -= attack.Shed;
            var side = new Vec2(-boss.ChargeDirection.Y, boss.ChargeDirection.X);
            Loose(boss, attack, side, ShedSpeed, FeatherRadius, attack.Damage * ShedShare, ProjectileSeconds);
            Loose(boss, attack, side * -1, ShedSpeed, FeatherRadius, attack.Damage * ShedShare, ProjectileSeconds);
        }

        // ---- A wall of feathers through its target, whose sides burst after it (boost split) ----

        void LaySplitLine(Boss boss, BossAttack attack, Player target, Vec2 facing, long resolve, int cause)
        {
            float length = boss.ArenaRadius * 2 + FallMargin * 2;
            for (int i = 0; i < Math.Max(1, attack.Count); i++)
            {
                var along = Vec2.FromAngle(facing.Angle + i * MathF.PI / Math.Max(1, attack.Count));
                var middle = target.Position + along * Vec2.Dot(boss.Home - target.Position, along);
                AddHazard(boss, cause, HazardShape.Line, middle - along * (length / 2), along, length, attack.Width, attack.Damage, resolve).SplitTicks = Ticks(attack.Split);
            }
        }

        void SplitSides(Hazard line)
        {
            if (line.SplitTicks <= 0 || !(FindBoss(line.Source) is Boss boss)) return;
            var across = new Vec2(-line.Direction.Y, line.Direction.X);
            float width = line.Width * SideWidth;
            for (int side = -1; side <= 1; side += 2)
                AddHazard(boss, line.Cause, HazardShape.Line, line.Position + across * (side * (line.Width + width) / 2), line.Direction, line.Size, width, (int)(line.Damage * SideShare), Tick + line.SplitTicks);
        }

        // ---- N32: the guard ----

        public static bool Guarding(Boss boss) =>
            boss.State == BossState.Telegraph && boss.Attack?.Shape == AttackShape.Guard && boss.StateTicks <= Ticks(boss.Attack.Telegraph - GuardRaise);

        // Whether a blow from there meets its folded wings.
        public static bool GuardMeets(Boss boss, Vec2 from) =>
            Guarding(boss) && Vec2.Dot((from - boss.Position).Normalized, boss.Facing) >= MathF.Cos(boss.Attack.Angle * MathF.PI / 360);

        // A blow turned aside: the first one it will answer when it opens up.
        void Parry(Boss boss, bool blow)
        {
            if (!blow) return;
            if (boss.Countered && Tick % Ticks(0.2f) != 0) return;
            boss.Countered = true;
            if (boss.Attack.Beats.Count > 0) PinParried(boss);
            _events.Add(new SimEvent(SimEventType.Cue, boss.Id, amount: CueParry, direction: boss.Facing));
        }

        void OpenGuard(Boss boss, BossAttack attack)
        {
            if (boss.Countered && attack.Beats.Count == 0) Ring(boss, attack, attack.Count, attack.Gaps, attack.Speed, attack.Radius, attack.Damage);
            boss.State = BossState.Recover;
            boss.StateTicks = boss.Countered ? Ticks(attack.Cooldown * Tempo(boss.Phase)) : Ticks(CounterOpening);
            // With beats of its own it stands open once the last of its feathers is back.
            boss.StateTicks += (int)BeatsLeft(boss);
            boss.RepeatsLeft = 0;
        }

        // ---- N33: the lamps ----

        List<BossProp> LitLamps(Boss boss) => PropsOf(boss, PropKind.Lamp).Where(p => !p.Wakes && p.Lit).ToList();

        // Beside the lit lamp nearest its target, on their side of it; where they stand with none lit.
        Vec2 LampSpot(Boss boss, Player target)
        {
            var lamp = LitLamps(boss).OrderBy(p => Vec2.Distance(p.Position, target.Position)).FirstOrDefault();
            if (lamp == null) return target.Position;
            var way = target.Position - lamp.Position;
            return lamp.Position + (way.LengthSquared > 1e-6f ? way.Normalized : new Vec2(0, 1)) * Math.Min(1, way.Length);
        }

        static int LampsKept(int fighters) => fighters <= 1 ? LampsLeftAlone : fighters + 1;

        // Whether its lamps allow the attack: enough lit for everyone to live through the judgment, one to put out.
        bool LampsAllow(Boss boss, BossAttack attack, List<Player> fighters) =>
            attack.Shape == AttackShape.Judge ? LitLamps(boss).Count >= fighters.Count
            : attack.Shape != AttackShape.Snuff || LitLamps(boss).Count > LampsKept(fighters.Count);

        void LaySnuff(Boss boss, BossAttack attack, List<Player> fighters, long resolve, int cause)
        {
            var lamps = LitLamps(boss);
            var roll = new GameRandom(_forageSeed + (ulong)Tick, stream: 9400 + (ulong)boss.Id);
            int count = Math.Min(attack.Count, lamps.Count - LampsKept(fighters.Count));
            for (int i = 0; i < count; i++)
            {
                int k = roll.Next(lamps.Count);
                AddHazard(boss, cause, HazardShape.Share, lamps[k].Position, boss.Facing, attack.Radius, 0, 0, resolve).Snuffs = lamps[k].Id;
                lamps.RemoveAt(k);
            }
        }

        // Its time is up: out it goes, unless somebody stands by it.
        void PutOut(Hazard mark)
        {
            var lamp = mark.Snuffs == 0 ? null : _props.FirstOrDefault(p => p.Id == mark.Snuffs);
            if (lamp == null || !lamp.Lit || _players.Any(p => !p.IsDead && mark.Contains(p.Position, 0))) return;
            lamp.Lit = false;
            _events.Add(new SimEvent(SimEventType.Cue, mark.Source, amount: CueSnuff, position: lamp.Position));
        }

        void LayJudgment(Boss boss, BossAttack attack, long resolve, int cause)
        {
            AddHazard(boss, cause, HazardShape.Circle, boss.Home, boss.Facing, boss.ArenaRadius + ArenaMargin, 0, attack.Damage, resolve).LampReach = attack.Radius;
            foreach (var lamp in LitLamps(boss))
                AddHazard(boss, cause, HazardShape.Circle, lamp.Position, boss.Facing, attack.Radius, 0, 0, resolve).Safe = true;
        }

        // Each lamp still lit covers whoever is nearest it, one player and no more.
        void SpareByLamps(Hazard judgment, List<Player> hit)
        {
            if (!(FindBoss(judgment.Source) is Boss boss)) return;
            if (judgment.InShade)
            {
                var spared = hit.Where(p => InShade(boss, judgment, p.Position)).ToList();
                hit.RemoveAll(spared.Contains);
                BurnShades(boss, judgment, spared);
                return;
            }
            var pairs = LitLamps(boss).SelectMany(l => hit.Select(p => (Lamp: l, Player: p, Far: Vec2.Distance(l.Position, p.Position))))
                .Where(x => x.Far <= judgment.LampReach).OrderBy(x => x.Far).ThenBy(x => x.Player.Id).ToList();
            var used = new HashSet<int>();
            foreach (var pair in pairs)
                if (hit.Contains(pair.Player) && used.Add(pair.Lamp.Id)) hit.Remove(pair.Player);
        }

        // ---- N34: the sky falling ----

        // The seconds from one wall to the next.
        public static float FallGap(BossAttack attack) => (attack.Telegraph - FallLanding) / (attack.Count - 1 + FirstFall);

        void BeginSkyfall(Boss boss, BossAttack attack, List<Player> fighters)
        {
            var roll = new GameRandom(_forageSeed + (ulong)Tick, stream: 9600 + (ulong)boss.Id);
            boss.FallWay = Vec2.FromAngle(roll.NextFloat() * MathF.PI);
            var across = new Vec2(-boss.FallWay.Y, boss.FallWay.X);
            // The first lane near everyone's middle.
            float middle = fighters.Average(p => Vec2.Dot(p.Position - boss.Home, across));
            boss.FallLane = KeepLane(boss, attack, middle + (roll.NextFloat() - 0.5f) * 2 * LaneLeast);
            boss.FallsLeft = attack.Count;
            boss.LandAt = boss.Home;
            LayWall(boss, attack, Ticks(FallGap(attack) * FirstFall));
        }

        static float KeepLane(Boss boss, BossAttack attack, float lane)
        {
            float most = FloorRadius(boss) - attack.Width;
            return Math.Clamp(lane, -most, most);
        }

        void LayWall(Boss boss, BossAttack attack, int ticks)
        {
            boss.FallsLeft--;
            boss.FallNext = Tick + ticks;
            int cause = Cause(boss, attack);
            var along = boss.FallWay;
            var across = new Vec2(-along.Y, along.X);
            float reach = boss.ArenaRadius + FallMargin, half = attack.Width / 2;
            var start = boss.Home - along * reach;
            void Slab(float from, float to) =>
                AddHazard(boss, cause, HazardShape.Line, start + across * ((from + to) / 2), along, reach * 2, to - from, Math.Max(1, (int)(attack.Damage * WallShare)), Tick + ticks);
            Slab(-reach, boss.FallLane - half);
            Slab(boss.FallLane + half, reach);
            AddHazard(boss, cause, HazardShape.Line, start + across * boss.FallLane, along, reach * 2, attack.Width, 0, Tick + ticks).Safe = true;
        }

        // A wall has just fallen: the next, its lane a step aside; after the last, where it comes down.
        void NextFall(Boss boss, List<Player> fighters)
        {
            var attack = boss.Attack;
            if (boss.FallsLeft > 0)
            {
                var roll = new GameRandom(_forageSeed + (ulong)Tick, stream: 9600 + (ulong)boss.Id);
                float step = LaneLeast + (LaneMost - LaneLeast) * roll.NextFloat();
                if (roll.NextFloat() < 0.5f) step = -step;
                float lane = KeepLane(boss, attack, boss.FallLane + step);
                if (Math.Abs(lane - boss.FallLane) < LaneLeast) lane = KeepLane(boss, attack, boss.FallLane - step);
                boss.FallLane = lane;
                LayWall(boss, attack, Ticks(FallGap(attack)));
                return;
            }
            boss.FallNext = long.MaxValue;
            if (fighters.Count == 0) return;
            var target = PickTarget(boss, attack.Target, fighters);
            boss.LandAt = LandingFor(boss, target.Position);
            AddHazard(boss, Cause(boss, attack), HazardShape.Circle, boss.LandAt, boss.Facing, attack.Radius, 0, attack.Damage, Tick + boss.StateTicks);
        }

        // For the bots: whether a lamp still lit spares whoever stands there under the judgment.
        public bool LampSpares(Hazard judgment, Vec2 at) =>
            judgment.LampReach > 0 && FindBoss(judgment.Source) is Boss boss && (judgment.InShade ? InShade(boss, judgment, at) : LitLamps(boss).Any(l => Vec2.Distance(l.Position, at) <= judgment.LampReach));

        // For the bots: where to go to live through what is coming, or null: the open lane of a falling wall, a lit lamp
        // of one's own under the judgment.
        public Vec2? HavenFor(Player player)
        {
            if (_hazards.Any(h => h.CapsSpare)) return PlagueHaven(player);
            var judgment = _hazards.FirstOrDefault(h => h.LampReach > 0 && h.Contains(player.Position, 0));
            if (judgment != null)
            {
                if (!(FindBoss(judgment.Source) is Boss boss)) return null;
                if (judgment.InShade) return ShadeFor(boss, judgment, player);
                // Everyone their own: the players in order of their ids, each the nearest left.
                var lamps = LitLamps(boss);
                foreach (var other in _players.Where(p => !p.IsDead && judgment.Contains(p.Position, 0)).OrderBy(p => p.Id))
                {
                    var mine = lamps.OrderBy(l => Vec2.Distance(l.Position, other.Position)).FirstOrDefault();
                    if (mine == null) return null;
                    if (other == player)
                    {
                        var off = player.Position - mine.Position;
                        return mine.Position + (off.LengthSquared > 1e-6f ? off.Normalized : new Vec2(0, 1)) * Math.Min(off.Length, judgment.LampReach * 0.6f);
                    }
                    lamps.Remove(mine);
                }
                return null;
            }
            var lane = _hazards.FirstOrDefault(h => h.Safe && h.Shape == HazardShape.Line && FindBoss(h.Source)?.Attack?.Shape == AttackShape.Skyfall);
            if (lane == null) return null;
            var across = new Vec2(-lane.Direction.Y, lane.Direction.X);
            float aside = Vec2.Dot(lane.Position - player.Position, across);
            // Well inside it is there already.
            float spare = Math.Max(0, lane.Width / 2 - PlayerRadius - 0.35f);
            return Math.Abs(aside) <= spare ? player.Position : player.Position + across * (aside - MathF.Sign(aside) * spare * 0.6f);
        }
    }
}
