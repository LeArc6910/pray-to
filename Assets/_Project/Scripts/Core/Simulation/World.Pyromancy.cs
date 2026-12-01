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
            int stacks = SkillOfCause(player, cause)?.Stacks ?? 1;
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
            float radius = SkillSupports.Radius(skill, player.SupportsOf(skill));
            var tags = player.ContextFor(skill);
            foreach (var enemy in _enemies.ToList())
            {
                int stacks = enemy.Afflictions.BurnStacks;
                if (enemy.IsDead || stacks == 0 || Vec2.Distance(enemy.Position, player.Position) > radius + enemy.Definition.Radius) continue;
                HitEnemy(player, enemy, damage * stacks / Afflictions.MaxStacks, critical, player.Position, tags, cause, knockback: false);
                enemy.Afflictions.ClearStacks();
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: cause - 1, position: enemy.Position));
            }
            foreach (var boss in _bosses)
            {
                int stacks = boss.Afflictions.BurnStacks;
                if (boss.IsDead || stacks == 0 || Vec2.Distance(boss.Position, player.Position) > radius + boss.Definition.Radius) continue;
                HitBoss(player, boss, damage * stacks / Afflictions.MaxStacks, critical, tags, cause);
                boss.Afflictions.ClearStacks();
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: cause - 1, position: boss.Position));
            }
            ShowStacks(player, 0);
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
            float radius = SkillSupports.Radius(skill, player.SupportsOf(skill));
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
            _zones.Add(new Zone
            {
                OwnerId = player.Id,
                Cause = slot + 1,
                Skill = skill,
                Centre = player.Position + offset,
                Damage = damage / beats,
                Critical = critical,
                Tags = player.ContextFor(skill),
                TicksLeft = player.DurationFor(skill),
                BeatIn = 0,
            });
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
                    _zones.RemoveAt(i);
                    continue;
                }
                zone.TicksLeft--;
                if (zone.BeatIn-- > 0) continue;
                zone.BeatIn = Ticks(ZoneBeat) - 1;
                var at = zone.Centre;
                if (zone.Skill.Area > 0)
                {
                    float angle = _random.NextFloat() * MathF.PI * 2;
                    float reach = MathF.Sqrt(_random.NextFloat()) * zone.Skill.Area;
                    at = zone.Centre + new Vec2(MathF.Cos(angle), MathF.Sin(angle)) * reach;
                }
                float radius = SkillSupports.Radius(zone.Skill, owner.SupportsOf(zone.Skill));
                HitArea(owner, at, radius, zone.Damage, zone.Critical, zone.Cause, zone.Tags);
                _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: zone.Cause - 1, position: at));
            }
        }
    }
}
