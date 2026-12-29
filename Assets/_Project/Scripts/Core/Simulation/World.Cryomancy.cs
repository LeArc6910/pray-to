using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The cryomancer's own rules (W1, Docs/ClassW1/cryomancer.md): frost stacks that slow and, at three, freeze; the
    // first blow on a frozen monster shattering it; and the skills that freeze, shatter, chill around or wall the way.
    // Bosses take no frost (their slowing comes with R4).
    public sealed partial class World
    {
        // Stacks last this long, renewed by every cold hit.
        public const float FrostStackSeconds = 3f;
        // Three stacks freeze for this long, then it may not freeze again by stacks for ThawSeconds.
        public const float FreezeSeconds = 1.5f;
        public const float ThawSeconds = 4f;
        // The shattering blow's extra share of its damage (+50%).
        public const float ShatterShare = 0.5f;
        // 서리 폭발 strikes those within this of each it shatters.
        public const float ShatterReach = 2f;
        // 동결 freezes this long for one, two and three stacks; 깊은 동결 a second more, its shattering ShatterShare more.
        static readonly float[] FreezeByStacks = { 0, 1f, 1.5f, 2f };
        const float DeepFreezeSeconds = 1f;
        // 냉기 폭발: each stack strikes for this share of 동결's damage (120% of 250%).
        const float FrostBurstShare = 120f / 250f;
        // 서리 폭발: what bursts around each shattered one (350% of 520%), and 언 적 없이도 around its caster (200%, 2.5 tiles).
        const float ShatterSplash = 350f / 520f;
        const float FallbackShare = 200f / 520f;
        const float FallbackReach = 2.5f;
        // 얼음벽: its length in tiles and how far ahead it stands.
        const int WallLength = 5;
        const float WallAhead = 2f;

        // Ice standing where a wall was raised, until its time is out (then the floor comes back unless it was dug).
        sealed class IceBlock
        {
            public int X, Y, TicksLeft, OwnerId, Cause;
            public SkillDefinition Skill;
        }

        readonly List<IceBlock> _ice = new List<IceBlock>();

        // 빙하 waiting to break: who raised it, where and which way, and what it strikes for when it does.
        sealed class Glacier
        {
            public int OwnerId, Cause, TicksLeft;
            public SkillDefinition Skill;
            public Vec2 Centre, Facing;
            public float Damage;
            public bool Critical;
        }

        readonly List<Glacier> _glaciers = new List<Glacier>();

        // How many glaciers wait to break (the tests and the playtests).
        public int GlacierCount => _glaciers.Count;

        // How many tiles of ice stand now, and how many monsters were shattered (the tests and the playtests).
        public int IceCount => _ice.Count;
        public int Shatters { get; private set; }

        // Whether a cryomancer plays: then cold stacks frost instead of chilling as before (README 고를 것 1).
        bool CryomancerAbout => _players.Any(p => p.Mechanic?.Id == ClassMechanics.FrostStack);

        // What cold leaves on a monster: frost stacks while a cryomancer plays (three freeze it), the old chill without.
        void Frost(Player player, Enemy enemy, int cause)
        {
            var afflictions = enemy.Afflictions;
            if (!CryomancerAbout)
            {
                afflictions.ChillTicks = Math.Max(afflictions.ChillTicks, Ticks(ChillSeconds));
                return;
            }
            var skill = SkillOfCause(player, cause);
            int stacks = skill != null ? player.StacksOf(skill) : 1;
            if (afflictions.Frost(stacks, Ticks(FrostStackSeconds)))
            {
                afflictions.Freeze(Ticks(FreezeSeconds), Ticks(ThawSeconds));
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: cause - 1, position: enemy.Position));
            }
            ShowFrost(player, afflictions.Frozen ? Afflictions.MaxFrost : afflictions.FrostStacks);
        }

        // 영구 동토 (passives.csv int_k5 crit_chill) while a cryomancer plays: a critical hit adds one frost stack.
        bool CritFrosts(Player player, bool critical, int dealt) =>
            critical && dealt > 0 && player.Stats.Effects.CritChill > 0 && CryomancerAbout;

        // The cryomancer's bar shows the stacks of what they last struck.
        static void ShowFrost(Player player, int stacks)
        {
            if (player.Mechanic?.Id != ClassMechanics.FrostStack) return;
            player.MechanicValue = Math.Clamp(stacks, 0, player.Mechanic.Max);
            player.MechanicIdle = 0;
        }

        // A frozen monster broke (World.HitEnemy): seen, counted, and 얼어붙는 심장 heals the cryomancers near it.
        void Shattered(Player player, Enemy enemy)
        {
            Shatters++;
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: -1, position: enemy.Position));
            foreach (var ally in _players)
            {
                if (ally.IsDead) continue;
                for (int slot = 0; slot < ally.Skills.Count; slot++)
                {
                    var skill = ally.Skills[slot];
                    if (!ally.HasBuff(slot) || !ally.Forked(skill, SkillForkRules.Heart)) continue;
                    if (Vec2.Distance(ally.Position, enemy.Position) > ally.RadiusOf(skill) + enemy.Definition.Radius) continue;
                    ally.Health = Math.Min(ally.Stats.MaxHealth, ally.Health + ally.Stats.MaxHealth * SkillForkRules.HeartShare);
                }
            }
        }

        IEnumerable<Enemy> EnemiesNear(Vec2 at, float radius) =>
            _enemies.Where(e => !e.IsDead && !e.Away && Vec2.Distance(e.Position, at) <= radius + e.Definition.Radius).ToList();

        // 동결: every monster within the radius that has frost stacks is struck and frozen at once (one stack a second,
        // two a second and a half, three two). 냉기 폭발 strikes each stack instead.
        void FreezeAround(Player player, SkillDefinition skill, float damage, bool critical, int cause)
        {
            var tags = player.ContextFor(skill);
            bool deep = player.Forked(skill, SkillForkRules.DeepFreeze);
            bool burst = player.Forked(skill, SkillForkRules.FrostBurst);
            foreach (var enemy in EnemiesNear(player.Position, player.RadiusOf(skill)))
            {
                int stacks = enemy.Afflictions.FrostStacks;
                if (stacks == 0) continue;
                if (burst)
                {
                    enemy.Afflictions.FrostStacks = 0;
                    HitEnemy(player, enemy, damage * FrostBurstShare * stacks, critical, player.Position, tags, cause, knockback: false);
                    continue;
                }
                HitEnemy(player, enemy, damage, critical, player.Position, tags, cause, knockback: false);
                if (enemy.IsDead || enemy.Definition.Resist(SkillTag.Cold) >= Immune) continue;
                float seconds = FreezeByStacks[Math.Clamp(stacks, 1, Afflictions.MaxFrost)] + (deep ? DeepFreezeSeconds : 0);
                enemy.Afflictions.Freeze(Ticks(seconds), Ticks(ThawSeconds), deep ? ShatterShare : 0);
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: cause - 1, position: enemy.Position));
            }
            // A boss is not frozen: slowed a while instead (World.BossControl.cs).
            if (!burst) FreezeBosses(player, player.RadiusOf(skill));
            ShowFrost(player, 0);
        }

        // 서리 폭발: every frozen monster within the radius is struck (its shattering adds the half) and bursts on those
        // within ShatterReach of it. 연쇄 파쇄: the frozen ones the burst reaches shatter too. 언 적 없이도: with none
        // frozen it bursts around its caster instead.
        void ShatterAround(Player player, SkillDefinition skill, float damage, bool critical, int cause)
        {
            var tags = player.ContextFor(skill);
            var frozen = new Queue<Enemy>(EnemiesNear(player.Position, player.RadiusOf(skill)).Where(e => e.Afflictions.Frozen));
            if (frozen.Count == 0)
            {
                if (player.Forked(skill, SkillForkRules.Fallback))
                {
                    HitArea(player, player.Position, FallbackReach, damage * FallbackShare, critical, cause, tags);
                    _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: cause - 1, position: player.Position));
                }
                return;
            }
            bool chain = player.Forked(skill, SkillForkRules.ChainShatter);
            var struck = new HashSet<int>();
            while (frozen.Count > 0)
            {
                var enemy = frozen.Dequeue();
                if (!struck.Add(enemy.Id) || enemy.IsDead) continue;
                var at = enemy.Position;
                HitEnemy(player, enemy, damage, critical, player.Position, tags, cause, knockback: false);
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: cause - 1, position: at));
                foreach (var other in EnemiesNear(at, ShatterReach))
                {
                    if (struck.Contains(other.Id)) continue;
                    if (chain && other.Afflictions.Frozen)
                    {
                        frozen.Enqueue(other);
                        continue;
                    }
                    HitEnemy(player, other, damage * ShatterSplash, critical, at, tags, cause);
                }
            }
        }

        // 절대영도 and 빙하기: every monster within the radius is frozen for ticks, whatever its stacks. A boss is slowed by
        // bossShare for bossSeconds instead (sure: past its guard, World.BossControl.cs).
        void FreezeAll(Vec2 at, float radius, int ticks, float bossShare, float bossSeconds, bool sure = false)
        {
            foreach (var enemy in EnemiesNear(at, radius))
            {
                if (enemy.Definition.Resist(SkillTag.Cold) >= Immune) continue;
                enemy.Afflictions.Freeze(Math.Max(1, ticks), Ticks(ThawSeconds));
            }
            foreach (var boss in BossesNear(at, radius)) SlowBoss(boss, bossShare, bossSeconds, sure);
        }

        // A zone's end: 솟는 가시 strikes once more in it, 빙하기 freezes what is in it.
        void EndZone(Player owner, Zone zone)
        {
            if (zone.Lingering) return;
            var fork = owner.ForkOf(zone.Skill);
            if (fork == null) return;
            float radius = owner.RadiusOf(zone.Skill);
            if (fork.Rule == SkillForkRules.EndSpikes)
            {
                int beats = Math.Max(1, (int)Math.Round(zone.Skill.Duration / ZoneBeat));
                HitArea(owner, zone.Centre, radius, zone.Damage * beats * SkillForkRules.EndSpikesShare, zone.Critical, zone.Cause, zone.Tags);
                _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: zone.Cause - 1, position: zone.Centre));
            }
            if (fork.Rule == SkillForkRules.EndFreeze) FreezeAll(zone.Centre, radius, Ticks(FreezeSeconds), BossFrostShare, BossGlacierSeconds);
        }

        // 얼음벽: a line of ice WallLength long across the way, WallAhead in front of the aim's direction, on bare floor
        // nobody stands on. 얼음 감옥: a ring around the monster nearest the aim instead, for PrisonSeconds (not bosses).
        void RaiseWall(Player player, SkillDefinition skill, Vec2 aim, int cause)
        {
            var facing = aim.IsFinite && aim.LengthSquared > 1e-6f ? aim.Normalized : player.Facing;
            var cells = new List<(int X, int Y)>();
            int ticks = player.DurationFor(skill);
            if (player.Forked(skill, SkillForkRules.Prison))
            {
                var target = player.Position + (aim.IsFinite && aim.Length > 1f ? aim : facing * WallAhead * 2);
                var enemy = EnemiesNear(target, skill.Range).OrderBy(e => Vec2.Distance(e.Position, target)).ThenBy(e => e.Id).FirstOrDefault();
                if (enemy == null) return;
                int cx = TileMap.Cell(enemy.Position.X), cy = TileMap.Cell(enemy.Position.Y);
                for (int dx = -2; dx <= 2; dx++)
                    for (int dy = -2; dy <= 2; dy++)
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) == 2) cells.Add((cx + dx, cy + dy));
                ticks = Ticks(SkillForkRules.PrisonSeconds);
            }
            else
            {
                var middle = player.Position + facing * WallAhead;
                var across = new Vec2(-facing.Y, facing.X);
                for (int i = 0; i < WallLength; i++)
                {
                    var at = middle + across * (i - (WallLength - 1) / 2f);
                    var cell = (TileMap.Cell(at.X), TileMap.Cell(at.Y));
                    if (!cells.Contains(cell)) cells.Add(cell);
                }
            }
            foreach (var (x, y) in cells)
            {
                if (!Map.InBounds(x, y) || Map.IsEdge(x, y) || Map[x, y] != TileType.Floor || Occupied(x, y)) continue;
                SetTile(x, y, TileType.Wall);
                _ice.Add(new IceBlock { X = x, Y = y, TicksLeft = ticks, OwnerId = player.Id, Cause = cause, Skill = skill });
            }
        }

        // 빙하: every monster in the half circle in front (the radius, toward the aim) is frozen for the duration and a
        // half ring of ice stands just past the radius; when the duration is out it breaks on what is in the half circle,
        // bosses included (they are only walled meanwhile).
        void RaiseGlacier(Player player, SkillDefinition skill, Vec2 aim, float damage, bool critical, int cause)
        {
            var facing = aim.IsFinite && aim.LengthSquared > 1e-6f ? aim.Normalized : player.Facing;
            float radius = player.RadiusOf(skill);
            int ticks = player.DurationFor(skill);
            foreach (var enemy in EnemiesNear(player.Position, radius))
            {
                if (!InFront(player.Position, facing, enemy.Position)) continue;
                if (enemy.Definition.Resist(SkillTag.Cold) >= Immune) continue;
                enemy.Afflictions.Freeze(Math.Max(1, ticks), Ticks(ThawSeconds));
            }
            var cells = new List<(int X, int Y)>();
            float ring = radius + 0.5f;
            int steps = Math.Max(8, (int)Math.Ceiling(MathF.PI * ring * 2));
            float baseAngle = MathF.Atan2(facing.Y, facing.X);
            for (int i = 0; i <= steps; i++)
            {
                float angle = baseAngle - MathF.PI / 2 + MathF.PI * i / steps;
                var at = player.Position + new Vec2(MathF.Cos(angle), MathF.Sin(angle)) * ring;
                var cell = (TileMap.Cell(at.X), TileMap.Cell(at.Y));
                if (!cells.Contains(cell)) cells.Add(cell);
            }
            foreach (var (x, y) in cells)
            {
                if (!Map.InBounds(x, y) || Map.IsEdge(x, y) || Map[x, y] != TileType.Floor || Occupied(x, y)) continue;
                SetTile(x, y, TileType.Wall);
                _ice.Add(new IceBlock { X = x, Y = y, TicksLeft = ticks + 1, OwnerId = player.Id, Cause = cause, Skill = skill });
            }
            _glaciers.Add(new Glacier
            {
                OwnerId = player.Id, Cause = cause, TicksLeft = ticks, Skill = skill,
                Centre = player.Position, Facing = facing, Damage = damage, Critical = critical,
            });
        }

        static bool InFront(Vec2 from, Vec2 facing, Vec2 at)
        {
            var d = at - from;
            return d.X * facing.X + d.Y * facing.Y >= -0.25f;
        }

        // A glacier breaking: its damage on everything in its half circle (and a little past, where the ice stood).
        void BreakGlacier(Player owner, Glacier glacier)
        {
            float reach = owner.RadiusOf(glacier.Skill) + 1f;
            var tags = owner.ContextFor(glacier.Skill);
            foreach (var enemy in EnemiesNear(glacier.Centre, reach))
                if (InFront(glacier.Centre, glacier.Facing, enemy.Position))
                    HitEnemy(owner, enemy, glacier.Damage, glacier.Critical, glacier.Centre, tags, glacier.Cause);
            foreach (var boss in _bosses.ToList())
            {
                if (boss.IsDead || Vec2.Distance(boss.Meet(glacier.Centre), glacier.Centre) > reach + boss.Definition.Radius) continue;
                if (InFront(glacier.Centre, glacier.Facing, boss.Position)) HitBoss(owner, boss, glacier.Damage, glacier.Critical, tags, glacier.Cause);
            }
            _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: glacier.Cause - 1, position: glacier.Centre + glacier.Facing * owner.RadiusOf(glacier.Skill) * 0.5f));
        }

        // Whether anyone or anything stands on the tile (ice is not raised under them).
        bool Occupied(int x, int y)
        {
            foreach (var p in _players) if (!p.IsDead && Touches(p.Position, PlayerRadius, x, y)) return true;
            foreach (var e in _enemies) if (!e.IsDead && Touches(e.Position, e.Definition.Radius, x, y)) return true;
            foreach (var b in _bosses) if (!b.IsDead && Touches(b.Position, b.Definition.Radius, x, y)) return true;
            return false;
        }

        // Once a tick: ice melts when its time is out, 가시 벽 strikes what touches it every second, and the buffs that
        // chill around their caster (한기, 냉기 오라) do so every second.
        void UpdateCryomancy()
        {
            bool second = Tick % TicksPerSecond == 0;
            for (int i = _glaciers.Count - 1; i >= 0; i--)
            {
                var glacier = _glaciers[i];
                if (--glacier.TicksLeft > 0) continue;
                _glaciers.RemoveAt(i);
                var owner = FindPlayer(glacier.OwnerId);
                if (owner != null) BreakGlacier(owner, glacier);
            }
            for (int i = _ice.Count - 1; i >= 0; i--)
            {
                var ice = _ice[i];
                if (--ice.TicksLeft > 0)
                {
                    var owner = FindPlayer(ice.OwnerId);
                    if (second && owner != null && owner.Forked(ice.Skill, SkillForkRules.Spiked))
                        HitArea(owner, new Vec2(ice.X + 0.5f, ice.Y + 0.5f), 1f, SpikeDamage(owner, ice.Skill), false, ice.Cause, owner.ContextFor(ice.Skill) | SkillTag.Cold);
                    continue;
                }
                if (Map[ice.X, ice.Y] == TileType.Wall) SetTile(ice.X, ice.Y, TileType.Floor);
                _ice.RemoveAt(i);
            }
            if (!second) return;
            foreach (var player in _players)
            {
                if (player.IsDead) continue;
                for (int slot = 0; slot < player.Skills.Count; slot++)
                {
                    if (!player.HasBuff(slot)) continue;
                    var skill = player.Skills[slot];
                    if (skill.Rule == SkillRuleNames.ChillAura) ChillAround(player, skill, slot + 1, player.RadiusOf(skill));
                    else if (player.Forked(skill, SkillForkRules.FrostAura)) ChillAround(player, skill, slot + 1, SkillForkRules.FrostAuraReach, strike: false);
                }
            }
        }

        // One second of a chilling buff: a strike on everything around (its damage, 겨울의 손 none) and a frost stack.
        void ChillAround(Player player, SkillDefinition skill, int cause, float radius, bool strike = true)
        {
            bool critical = false;
            float damage = strike ? RollSkill(player, skill, out critical) : 0;
            if (damage > 0)
            {
                HitArea(player, player.Position, radius, damage, critical, cause, player.ContextFor(skill) | SkillTag.Cold);
                return;
            }
            foreach (var enemy in EnemiesNear(player.Position, radius))
                if (enemy.Definition.Resist(SkillTag.Cold) < Immune) Frost(player, enemy, cause);
        }

        float SpikeDamage(Player player, SkillDefinition skill)
        {
            var context = player.ContextFor(skill) | SkillTag.Cold;
            return player.Stats.SkillDamageFor(context) * SkillForkRules.SpikedShare / 100f * SkillRules.DamageScale(player.PowerOf(skill));
        }
    }
}
