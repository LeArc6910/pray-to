using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // What the W1 classes held "until after R4" do to bosses and monsters (Docs/ClassW1/README.md R4 뒤 구현): a boss is
    // slowed or has its wind-up put off, weaker and shorter than other monsters are controlled (고를 것 3 가), and a
    // monster may be made afraid (광기의 함성).
    public partial class World
    {
        // The most one slow on a boss lasts, and how long after it another is kept off.
        public const float BossSlowMostSeconds = 2f;
        public const float BossSlowGuardSeconds = 2f;
        // The most a boss's wind-up is put off at once, and how long after it another is kept off (no endless chain).
        public const float BossHoldMostSeconds = 0.3f;
        public const float BossHoldGuardSeconds = 3f;
        // A cryomancer's three frost stacks on a boss: slowed this much for BossFrostSeconds (cryomancer.md 냉기 누적).
        public const float BossFrostShare = 0.25f;
        public const float BossFrostSeconds = 2f;
        // 절대영도 on a boss: slowed this much, past the guard, for BossDeepColdSeconds.
        public const float BossDeepColdShare = 0.6f;
        public const float BossDeepColdSeconds = 2f;
        // 빙하기's end on a boss.
        public const float BossGlacierSeconds = 1.5f;

        IEnumerable<Boss> BossesNear(Vec2 at, float radius) =>
            _bosses.Where(b => !b.IsDead && !b.Invulnerable && Vec2.Distance(b.Position, at) <= radius + b.Definition.Radius).ToList();

        // Slows the boss by share (0..1) for seconds, at most BossSlowMostSeconds, unless another slow ended within
        // BossSlowGuardSeconds (sure: whatever the guard, 절대영도). Returns whether it took.
        internal bool SlowBoss(Boss boss, float share, float seconds, bool sure = false)
        {
            if (boss == null || boss.IsDead || boss.Invulnerable) return false;
            var afflictions = boss.Afflictions;
            if (afflictions.SlowGuard > 0 && !afflictions.Slowed && !sure) return false;
            if (afflictions.Slowed && !sure) return false;
            int ticks = Ticks(Math.Min(seconds, BossSlowMostSeconds));
            afflictions.SlowShare = Math.Max(afflictions.Slowed ? afflictions.SlowShare : 0, Math.Clamp(share, 0, 0.9f));
            afflictions.SlowTicks = Math.Max(afflictions.SlowTicks, ticks);
            afflictions.SlowGuard = afflictions.SlowTicks + Ticks(BossSlowGuardSeconds);
            return true;
        }

        // Puts off the boss's next wind-up by seconds (at most BossHoldMostSeconds), once in BossHoldGuardSeconds.
        internal bool HoldBoss(Boss boss, float seconds)
        {
            if (boss == null || boss.IsDead || boss.Invulnerable) return false;
            var afflictions = boss.Afflictions;
            if (afflictions.HoldGuard > 0) return false;
            afflictions.HoldTicks = Ticks(Math.Min(seconds, BossHoldMostSeconds));
            afflictions.HoldGuard = Ticks(BossHoldGuardSeconds);
            return true;
        }

        // Before it winds up: a held boss waits out its hold first.
        static bool HeldBack(Boss boss)
        {
            if (boss.Afflictions.HoldTicks <= 0) return false;
            boss.Afflictions.HoldTicks--;
            return true;
        }

        // How fast a slowed boss walks.
        static float SlowFactor(Boss boss) => boss.Afflictions.Slowed ? 1 - boss.Afflictions.SlowShare : 1;

        // A slowed boss rests longer: a tick of its rest is lost every so often (its share of the ticks).
        static bool Lags(Boss boss)
        {
            var afflictions = boss.Afflictions;
            if (!afflictions.Slowed) return false;
            afflictions.SlowDebt += afflictions.SlowShare;
            if (afflictions.SlowDebt < 1) return false;
            afflictions.SlowDebt -= 1;
            return true;
        }

        // Cold on a boss while a cryomancer plays: frost stacks, the third slowing it (not freezing), then a thaw
        // before stacks may slow it again.
        void FrostBoss(Player player, Boss boss, int cause)
        {
            if (!CryomancerAbout || boss.Invulnerable) return;
            var afflictions = boss.Afflictions;
            var skill = SkillOfCause(player, cause);
            int stacks = skill != null ? player.StacksOf(skill) : 1;
            if (afflictions.Frost(stacks, Ticks(FrostStackSeconds)))
            {
                afflictions.FrostStacks = 0;
                afflictions.FrostTicks = 0;
                afflictions.ThawTicks = Ticks(BossFrostSeconds + BossSlowGuardSeconds);
                SlowBoss(boss, BossFrostShare, BossFrostSeconds);
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: cause - 1, position: boss.Position));
            }
            ShowFrost(player, afflictions.FrostStacks);
        }

        // 동결 on a boss with frost stacks: slowed a second a stack (at most two), the stacks gone.
        void FreezeBosses(Player player, float radius)
        {
            foreach (var boss in BossesNear(player.Position, radius))
            {
                int stacks = boss.Afflictions.FrostStacks;
                if (stacks == 0) continue;
                boss.Afflictions.FrostStacks = 0;
                boss.Afflictions.FrostTicks = 0;
                SlowBoss(boss, BossFrostShare, Math.Min(stacks, 2));
            }
        }

        // 광기의 함성: a monster is afraid for ticks, running from `from` and striking no one; what it was winding up is
        // dropped.
        void Scare(Enemy enemy, Vec2 from, int ticks)
        {
            if (enemy.IsDead) return;
            enemy.Afflictions.FearTicks = Math.Max(enemy.Afflictions.FearTicks, ticks);
            enemy.Afflictions.FearFrom = from;
            enemy.TauntTicks = 0;
            if (enemy.State == EnemyState.Idle || enemy.State == EnemyState.Chase || enemy.State == EnemyState.Stagger) return;
            if (enemy.Definition.Attacks.Count > 0)
            {
                enemy.RepeatsLeft = 0;
                EndAttack(enemy, broken: true);
                return;
            }
            // The old way: what it marked for its wind-up or charge goes, and it chases anew once unafraid.
            _hazards.RemoveAll(h => h.Source == enemy.Id && h.Damage <= 0);
            enemy.State = EnemyState.Chase;
            enemy.StateTicks = 0;
        }

        // An afraid monster runs from what scared it at its own pace and does nothing else.
        bool Feared(Enemy enemy)
        {
            var afflictions = enemy.Afflictions;
            if (afflictions.FearTicks <= 0) return false;
            var away = enemy.Position - afflictions.FearFrom;
            if (away.LengthSquared < 1e-6f) away = enemy.Facing.LengthSquared > 1e-6f ? enemy.Facing * -1f : new Vec2(1, 0);
            var step = away.Normalized * (enemy.Definition.Speed * TickSeconds);
            enemy.Position = Collision.Move(Map, enemy.Position, enemy.Definition.Radius, step, monster: true);
            enemy.Facing = away.Normalized;
            return true;
        }

        // How far past its edge a charging boss breaks the ice before it.
        const float IceBreakReach = 1.2f;
        // The Impact amount that says ice broke there (the view cracks it and plays ice breaking, not a boss's boom).
        public const int IceBreakImpact = 6;

        // A boss's charge stopped against a wall: the ice there (얼음벽, 얼음 감옥, 빙하) breaks back to floor. Returns
        // whether any did.
        bool BreakIce(Boss boss)
        {
            bool broke = false;
            float reach = boss.Definition.Radius + IceBreakReach;
            for (int i = _ice.Count - 1; i >= 0; i--)
            {
                var ice = _ice[i];
                var centre = new Vec2(ice.X + 0.5f, ice.Y + 0.5f);
                var to = centre - boss.Position;
                if (to.Length > reach || Vec2.Dot(to, boss.ChargeDirection) < 0) continue;
                if (Map[ice.X, ice.Y] == TileType.Wall) SetTile(ice.X, ice.Y, TileType.Floor);
                _ice.RemoveAt(i);
                broke = true;
                _events.Add(new SimEvent(SimEventType.Impact, boss.Id, amount: IceBreakImpact, position: centre));
            }
            return broke;
        }
    }
}
