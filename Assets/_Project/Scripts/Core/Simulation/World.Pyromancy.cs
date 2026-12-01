using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The pyromancer's own rules (W1, Docs/ClassW1/pyromancer.md): burn stacks, burning ground and the rules that set
    // stacks off or pass them on.
    public sealed partial class World
    {
        // A stack burns for this share of its lighter's fire damage a second (five stacks: 40%).
        public const float StackShare = 0.08f;
        // Stacks last this long, renewed by every fire hit.
        public const float StackSeconds = 4f;
        // A zone strikes every half second.
        public const float ZoneBeat = 0.5f;
        // Aim shorter than this (a direction alone, a touch with no stick) sets a zone at this share of its range.
        const float ZoneNearShare = 0.6f;

        // Burning ground (SkillKind.Zone) while it lasts.
        sealed class Zone
        {
            public int OwnerId;
            public int Cause;
            public SkillDefinition Skill;
            public Vec2 Centre;
            public float Damage;
            public bool Critical;
            public SkillTag Tags;
            public int TicksLeft;
            public int BeatIn;
            // Ground a fork left where its skill landed (World.LeaveZone): it stays put and has no rules of its own.
            public bool Lingering;
        }

        readonly List<Zone> _zones = new List<Zone>();

        // How many zones burn now (the tests and the playtests).
        public int ZoneCount => _zones.Count;

        // Whether a pyromancer plays: then fire stacks instead of burning as before (README 고를 것 1).
        bool PyromancerAbout => _players.Any(p => p.Mechanic?.Id == ClassMechanics.BurnStack);

        // The skill a hit's cause names (its slot + 1, the ultimate's ClassRules.UltimateSlot + 1); null for others.
        static SkillDefinition SkillOfCause(Player player, int cause)
        {
            int slot = cause - 1;
            if (slot >= 0 && slot < player.Skills.Count) return player.Skills[slot];
            return slot == ClassRules.UltimateSlot ? player.Ultimate : null;
        }

        // What fire leaves on what it hit: stacks while a pyromancer plays, the old burn (a share of the hit) without.
        void Scorch(Player player, Afflictions afflictions, int dealt, int cause)
        {
            if (!PyromancerAbout)
            {
                afflictions.Burn(dealt * BurnShare, Ticks(BurnSeconds), player.Id);
                return;
            }
            var skill = SkillOfCause(player, cause);
            int stacks = skill != null ? player.StacksOf(skill) : HeavyBrandOn(player) ? 2 : 1;
            afflictions.Stack(stacks, StackBiteOf(player), Ticks(StackSeconds), player.Id);
            ShowStacks(player, afflictions.BurnStacks);
        }

        float StackBiteOf(Player player) => player.Stats.DamageFor(SkillTag.Fire) * StackShare / TicksPerSecond;

        // The pyromancer's bar shows the stacks of what they last struck.
        static void ShowStacks(Player player, int stacks)
        {
            if (player.Mechanic?.Id != ClassMechanics.BurnStack) return;
            player.MechanicValue = Math.Clamp(stacks, 0, player.Mechanic.Max);
            player.MechanicIdle = 0;
        }

        // 점화: every monster within the radius that has stacks is struck for a fifth of the damage a stack, and its
        // stacks go out. Those with none are not struck.
        void Ignite(Player player, SkillDefinition skill, float damage, bool critical, int cause)
        {
            float radius = player.RadiusOf(skill);
            var tags = player.ContextFor(skill);
            foreach (var enemy in _enemies.ToList())
            {
                int stacks = enemy.Afflictions.BurnStacks;
                if (enemy.IsDead || stacks == 0 || Vec2.Distance(enemy.Position, player.Position) > radius + enemy.Definition.Radius) continue;
                HitEnemy(player, enemy, damage * stacks / Afflictions.MaxStacks, critical, player.Position, tags, cause, knockback: false);
                Spend(enemy.Afflictions, stacks);
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: cause - 1, position: enemy.Position));
                // 번지는 점화: those near what went off catch two stacks.
                if (!player.Forked(skill, SkillForkRules.Spread)) continue;
                foreach (var other in _enemies)
                {
                    if (other.IsDead || other == enemy || Vec2.Distance(other.Position, enemy.Position) > SkillForkRules.SpreadReach + other.Definition.Radius) continue;
                    other.Afflictions.Stack(2, StackBiteOf(player), Ticks(StackSeconds), player.Id);
                }
            }
            foreach (var boss in _bosses)
            {
                int stacks = boss.Afflictions.BurnStacks;
                if (boss.IsDead || stacks == 0 || Vec2.Distance(boss.Position, player.Position) > radius + boss.Definition.Radius) continue;
                HitBoss(player, boss, damage * stacks / Afflictions.MaxStacks, critical, tags, cause);
                Spend(boss.Afflictions, stacks);
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: cause - 1, position: boss.Position));
            }
            ShowStacks(player, 0);

            // 남는 불: half the stacks (rounded down) stay.
            void Spend(Afflictions afflictions, int had)
            {
                afflictions.ClearStacks();
                if (player.Forked(skill, SkillForkRules.KeepHalf) && had / 2 > 0)
                    afflictions.Stack(had / 2, StackBiteOf(player), Ticks(StackSeconds), player.Id);
            }
        }

        // 연소: strikes the nearest monster within the range, then gives every other monster within the radius of it as
        // many stacks as it has (its own stay).
        void Combust(Player player, SkillDefinition skill, float damage, bool critical, int cause)
        {
            var tags = player.ContextFor(skill);
            var enemy = _enemies
                .Where(e => !e.IsDead && !e.Away && Vec2.Distance(e.Position, player.Position) <= skill.Range + e.Definition.Radius)
                .OrderBy(e => Vec2.Distance(e.Position, player.Position)).ThenBy(e => e.Id).FirstOrDefault();
            var boss = _bosses
                .Where(b => !b.IsDead && Vec2.Distance(b.Position, player.Position) <= skill.Range + b.Definition.Radius)
                .OrderBy(b => Vec2.Distance(b.Position, player.Position)).FirstOrDefault();
            if (boss != null && (enemy == null || Vec2.Distance(boss.Position, player.Position) < Vec2.Distance(enemy.Position, player.Position)))
                enemy = null;
            else boss = null;
            if (enemy == null && boss == null) return;

            Vec2 at = enemy?.Position ?? boss.Position;
            int id = enemy?.Id ?? boss.Id;
            if (enemy != null) HitEnemy(player, enemy, damage, critical, player.Position, tags, cause);
            else HitBoss(player, boss, damage, critical, tags, cause);
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: cause - 1, position: at));

            int stacks = (enemy?.Afflictions ?? boss.Afflictions).BurnStacks;
            if (stacks == 0) return;
            // 태워 없애기: nothing passed on, each stack strikes once more as hard.
            if (player.Forked(skill, SkillForkRules.Consume))
            {
                float more = damage * stacks;
                if (enemy != null && !enemy.IsDead) HitEnemy(player, enemy, more, critical, player.Position, tags, cause, knockback: false);
                else if (boss != null && !boss.IsDead) HitBoss(player, boss, more, critical, tags, cause);
                return;
            }
            // 큰 불: one more each.
            if (player.Forked(skill, SkillForkRules.MoreStacks)) stacks = Math.Min(Afflictions.MaxStacks, stacks + 1);
            float radius = player.RadiusOf(skill);
            float bite = StackBiteOf(player);
            foreach (var other in _enemies)
            {
                if (other.IsDead || other.Id == id || Vec2.Distance(other.Position, at) > radius + other.Definition.Radius) continue;
                if (other.Definition.Resist(SkillTag.Fire) >= Immune) continue;
                Pass(other.Afflictions);
            }
            foreach (var other in _bosses)
            {
                if (other.IsDead || other.Id == id || Vec2.Distance(other.Position, at) > radius + other.Definition.Radius) continue;
                Pass(other.Afflictions);
            }

            void Pass(Afflictions afflictions)
            {
                if (afflictions.BurnStacks >= stacks) return;
                afflictions.Stack(stacks - afflictions.BurnStacks, bite, Ticks(StackSeconds), player.Id);
            }
        }

        // Burning ground where the player aims, up to its range: its damage shared out over the beats of its duration.
        void PlaceZone(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            Vec2 offset = aim.IsFinite && aim.Length > 1f ? aim : player.Facing * skill.Range * ZoneNearShare;
            if (offset.Length > skill.Range) offset = offset.Normalized * skill.Range;
            int beats = Math.Max(1, (int)Math.Round(skill.Duration / ZoneBeat));
            float damage = RollSkill(player, skill, out bool critical);
            var centre = player.Position + offset;
            // 기둥 셋: three in a line toward the aim, from the first.
            int count = player.Forked(skill, SkillForkRules.Line) ? 3 : 1;
            var along = offset.LengthSquared > 1e-6f ? offset.Normalized : player.Facing;
            float gap = player.RadiusOf(skill) * 2;
            for (int i = 0; i < count; i++)
            {
                _zones.Add(new Zone
                {
                    OwnerId = player.Id,
                    Cause = slot + 1,
                    Skill = skill,
                    Centre = centre + along * gap * (i - (count - 1) / 2f),
                    Damage = damage / beats,
                    Critical = critical,
                    Tags = player.ContextFor(skill),
                    TicksLeft = player.DurationFor(skill),
                    BeatIn = 0,
                });
            }
            if (player.Forked(skill, SkillForkRules.Pull)) Pull(centre, SkillForkRules.PullReach);
        }

        // Once a tick: every zone strikes on its beat, and goes when its time is out (or its owner did).
        void UpdateZones()
        {
            for (int i = _zones.Count - 1; i >= 0; i--)
            {
                var zone = _zones[i];
                var owner = FindPlayer(zone.OwnerId);
                if (owner == null || zone.TicksLeft <= 0)
                {
                    if (owner != null) EndZone(owner, zone);
                    _zones.RemoveAt(i);
                    continue;
                }
                zone.TicksLeft--;
                if (zone.BeatIn-- > 0) continue;
                zone.BeatIn = Ticks(ZoneBeat) - 1;
                var fork = zone.Lingering ? null : owner.ForkOf(zone.Skill);
                // 걸으며 태우기: the ground keeps under its caster's feet.
                if (fork?.Rule == SkillForkRules.Follow) zone.Centre = owner.Position;
                var at = zone.Centre;
                if (zone.Skill.Area > 0)
                {
                    float angle = _random.NextFloat() * MathF.PI * 2;
                    float reach = MathF.Sqrt(_random.NextFloat()) * zone.Skill.Area;
                    at = zone.Centre + new Vec2(MathF.Cos(angle), MathF.Sin(angle)) * reach;
                }
                float radius = owner.RadiusOf(zone.Skill);
                HitArea(owner, at, radius, zone.Damage, zone.Critical, zone.Cause, zone.Tags);
                // 용암 웅덩이: what stands in it is slowed.
                if (fork?.Rule == SkillForkRules.Slow)
                    foreach (var enemy in _enemies)
                        if (!enemy.IsDead && Vec2.Distance(enemy.Position, at) <= radius + enemy.Definition.Radius)
                            enemy.Afflictions.ChillTicks = Math.Max(enemy.Afflictions.ChillTicks, Ticks(ZoneBeat) + 1);
                _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: zone.Cause - 1, position: at));
            }
        }
    }
}
