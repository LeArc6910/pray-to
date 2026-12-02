using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The ranger (W1, Docs/ClassW1/ranger.md): marks. A ranger's ranged blow on what they marked adds a stack (up to
    // Afflictions.MaxMark, MarkSeconds from the last), and with nothing marked the first ranged blow marks; the mark
    // never jumps to another monster but by 사냥꾼의 표식. Every stack makes every blow on it, anyone's, MarkShare
    // harder. Their own ranged blows strike harder from afar (FarShare a tile past FarFrom), and their skills lean on
    // the mark: the stance, the eye's sight, the hawk, the storm and the sky-piercer. Only the host's simulation runs it.
    public sealed partial class World
    {
        public const float MarkSeconds = 8;
        public const float MarkShare = 0.04f;
        public const float FarFrom = 4;
        public const float FarShare = 0.03f;
        // 저격 자세: standing still this long gives StanceMore; arrows fly StanceReach further; mana a second it costs.
        public const float StillSeconds = 1;
        public const float StanceMore = 0.4f;
        public const float StanceReach = 0.4f;
        public const float StanceDrain = 1;
        // 사냥터: allies this near a ranger in the stance have ranged blows this much harder.
        public const float HuntingReach = 4;
        public const float HuntingMore = 0.2f;
        // 바람 타기: the next basic attack within WindSeconds of the dash.
        public const float WindMore = 0.4f;
        public const float WindSeconds = 2;
        // 약점 노출: critical chance more on the exposed mark (points).
        public const float ExposeCrit = 15;
        // 여러 표식: monsters marked at once and stacks each.
        public const int MultiMarks = 3;
        public const int MultiMarkCap = 3;
        // 매의 시야: the eye's +30% ranged damage again on the mark.
        public const float HawkSightMore = 0.3f;
        // 화살 폭풍 on the mark; 천공의 일시 a mark stack.
        public const float StormMarkedMore = 2;
        public const float SkyPerStack = 0.1f;
        public const float SkyPiercerRadius = 0.75f;
        // 물러나며 쏘기: arrows, each this share of the basic attack's damage, how fast and far.
        public const int RetreatArrows = 3;
        public const float RetreatShare = 0.8f;
        const float RetreatSpeed = 16;
        const float RetreatRange = 7;
        // 꿰뚫는 화살 and 관통: what is left after each monster gone through; 모이는 힘: more instead.
        public const float PierceSoften = 0.8f;
        public const float GatherMore = 1.1f;
        // 갈래 화살: three at the first monster, each this share, the two new ones this far round.
        public const float SplitShare = 0.6f;
        const float SplitDegrees = 25;
        // 덫: how many a ranger keeps, how near steps set one off, how long it binds.
        public const int MaxTraps = 3;
        public const float SnareReach = 1;
        public const float TrapBindSeconds = 2;
        // 사냥 매: a strike this often; 급강하 this often, this many times as hard, stunning this long.
        public const float HawkSeconds = 0.7f;
        public const float DiveSeconds = 5;
        public const float DiveMore = 4;
        public const float DiveStunSeconds = 0.5f;

        // A trap on the ground: whose, from which slot, its blow rolled when it was laid.
        sealed class Snare
        {
            public int OwnerId;
            public int Slot;
            public SkillDefinition Skill;
            public Vec2 Position;
            public int TicksLeft;
            public float Damage;
            public bool Critical;
        }

        readonly List<Snare> _snares = new List<Snare>();

        // The traps laid, for the tests and playtests.
        public int SnareCount => _snares.Count;
        public IEnumerable<Vec2> SnareSpots => _snares.Select(t => t.Position);

        static bool IsRanger(Player player) => player?.Mechanic?.Id == ClassMechanics.Mark;

        // The afflictions of a live monster or boss of this id, or null.
        Afflictions AfflictionsOf(int id)
        {
            var enemy = FindEnemy(id);
            if (enemy != null) return enemy.IsDead ? null : enemy.Afflictions;
            var boss = FindBoss(id);
            return boss == null || boss.IsDead ? null : boss.Afflictions;
        }

        // The stance the player has on, or null.
        static SkillDefinition StanceOf(Player player)
        {
            for (int slot = 0; slot < player.Skills.Count; slot++)
                if (player.HasBuff(slot) && player.Skills[slot].Rule == SkillRuleNames.SniperStance) return player.Skills[slot];
            return null;
        }

        // How much further the player's arrows fly (저격 자세).
        static float RangeFactor(Player player) => StanceOf(player) != null ? 1 + StanceReach : 1;

        static bool MultiMarking(Player player) =>
            player.Skills.Any(s => s.Rule == SkillRuleNames.HuntersMark && player.Forked(s, SkillForkRules.MultiMark));

        // How much more a blow on this target deals for the marks: its stacks for everyone, an ally's 사냥터, and for a
        // ranger their distance, stance, eye and ultimates. 약점 노출 may turn it critical (another roll).
        float MarkDealt(Player player, Afflictions afflictions, Vec2 at, SkillTag tags, int cause, ref bool critical)
        {
            float factor = 1 + afflictions.MarkStacks * MarkShare;
            if (afflictions.MarkExposed && !critical && _random.Chance(ExposeCrit / 100f))
            {
                critical = true;
                factor *= player.Stats.CritDamage / 100f;
            }
            bool ranged = (tags & SkillTag.Ranged) != 0;
            if (ranged) factor *= 1 + HuntingGroundFor(player);
            if (!IsRanger(player)) return factor;
            if (ranged)
            {
                float far = Vec2.Distance(player.Position, at) - FarFrom;
                if (far > 0) factor *= 1 + far * FarShare;
                var stance = StanceOf(player);
                if (stance != null)
                {
                    if (player.StillTicks >= Ticks(StillSeconds)) factor *= 1 + StanceMore;
                    else if (player.Forked(stance, SkillForkRules.WalkingAim)) factor *= 1 + StanceMore / 2;
                }
                if (afflictions.Marked && HasSight(player)) factor *= 1 + HawkSightMore;
            }
            if (cause == ClassRules.UltimateSlot + 1)
            {
                var rule = player.Ultimate?.Rule;
                if (rule == SkillRuleNames.ArrowStorm && afflictions.Marked) factor *= StormMarkedMore;
                if (rule == SkillRuleNames.SkyPiercer) factor *= 1 + afflictions.MarkStacks * SkyPerStack;
            }
            return factor;
        }

        static bool HasSight(Player player)
        {
            for (int slot = 0; slot < player.Skills.Count; slot++)
                if (player.HasBuff(slot) && player.Forked(player.Skills[slot], SkillForkRules.HawkSight)) return true;
            return false;
        }

        // 사냥터: another ranger in the stance so forked near the player.
        float HuntingGroundFor(Player player)
        {
            foreach (var other in _players)
            {
                if (other == player || other.IsDead || !IsRanger(other)) continue;
                var stance = StanceOf(other);
                if (stance != null && other.Forked(stance, SkillForkRules.HuntingGround) && Vec2.Distance(other.Position, player.Position) <= HuntingReach)
                    return HuntingMore;
            }
            return 0;
        }

        // After a ranger's ranged blow landed on something still standing: a stack on it if it is theirs to mark.
        void MarkHit(Player player, int id, Afflictions afflictions, SkillTag tags)
        {
            if ((tags & SkillTag.Ranged) == 0 || !IsRanger(player)) return;
            AddMark(player, id, afflictions, 1, Ticks(MarkSeconds));
        }

        // Adds stacks to the player's mark on this id: false when they have all the marks they may and this is not one.
        bool AddMark(Player player, int id, Afflictions afflictions, int add, int ticks)
        {
            bool multi = MultiMarking(player);
            int allowed = multi ? MultiMarks : 1;
            int cap = multi ? MultiMarkCap : Afflictions.MaxMark;
            if (!player.MarkTargets.Contains(id))
            {
                if (player.MarkTargets.Count >= allowed) return false;
                player.MarkTargets.Add(id);
            }
            // Two rangers on one monster share the one mark: the higher stacks stay.
            afflictions.MarkStacks = Math.Max(afflictions.MarkStacks, Math.Min(cap, afflictions.MarkStacks + add));
            afflictions.MarkTicks = Math.Max(afflictions.MarkTicks, ticks);
            return true;
        }

        // The ranger's nova skills: 사냥꾼의 표식 and 덫. False for any other.
        bool RangerNova(Player player, SkillDefinition skill, int slot, Vec2 aim, float damage, bool critical)
        {
            if (skill.Rule == SkillRuleNames.HuntersMark)
            {
                HuntersMark(player, skill, slot, aim);
                return true;
            }
            if (skill.Rule == SkillRuleNames.Trap)
            {
                LayTrap(player, skill, slot, damage, critical);
                return true;
            }
            return false;
        }

        // 사냥꾼의 표식: the monster nearest the aim within range takes every stack at once (여러 표식: the three nearest,
        // to MultiMarkCap) for the skill's duration; the old marks are let go.
        void HuntersMark(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            Vec2 spot = aim.IsFinite && aim.Length > 1f ? player.Position + aim : player.Position + player.Facing * Math.Min(4, skill.Range);
            var near = new List<(int Id, Vec2 At, Afflictions Afflictions, float Distance)>();
            foreach (var enemy in _enemies)
                if (!enemy.IsDead && !enemy.Away && Vec2.Distance(enemy.Position, player.Position) <= skill.Range + enemy.Definition.Radius)
                    near.Add((enemy.Id, enemy.Position, enemy.Afflictions, Vec2.Distance(enemy.Position, spot)));
            foreach (var boss in _bosses)
                if (!boss.IsDead && boss.State != BossState.Dormant && Vec2.Distance(boss.Position, player.Position) <= skill.Range + boss.Definition.Radius)
                    near.Add((boss.Id, boss.Position, boss.Afflictions, Vec2.Distance(boss.Position, spot)));
            if (near.Count == 0) return;
            int count = MultiMarking(player) ? MultiMarks : 1;
            player.MarkTargets.Clear();
            int ticks = Math.Max(Ticks(MarkSeconds), player.DurationFor(skill));
            bool expose = player.Forked(skill, SkillForkRules.Expose);
            foreach (var target in near.OrderBy(t => t.Distance).ThenBy(t => t.Id).Take(count))
            {
                AddMark(player, target.Id, target.Afflictions, Afflictions.MaxMark, ticks);
                if (expose) target.Afflictions.MarkExposed = true;
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: target.At));
            }
        }

        // 덫: at the feet, MaxTraps at most (the oldest goes), for the skill's duration.
        void LayTrap(Player player, SkillDefinition skill, int slot, float damage, bool critical)
        {
            _snares.Add(new Snare
            {
                OwnerId = player.Id,
                Slot = slot,
                Skill = skill,
                Position = player.Position,
                TicksLeft = Math.Max(1, player.DurationFor(skill)),
                Damage = damage,
                Critical = critical,
            });
            var mine = _snares.Where(t => t.OwnerId == player.Id).ToList();
            for (int i = 0; i < mine.Count - MaxTraps; i++) _snares.Remove(mine[i]);
        }

        // A trap something stepped on goes off: strikes its radius, binds the monsters (not bosses) unless it is a
        // blast, and a mark trap marks them full.
        void SpringTrap(Player owner, Snare trap)
        {
            var skill = trap.Skill;
            float radius = owner.RadiusOf(skill);
            var tags = owner.ContextFor(skill);
            int cause = trap.Slot + 1;
            bool bind = !owner.Forked(skill, SkillForkRules.BlastTrap);
            bool mark = owner.Forked(skill, SkillForkRules.MarkTrap);
            _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: trap.Slot, position: trap.Position));
            foreach (var enemy in _enemies.ToList())
            {
                if (enemy.IsDead || enemy.Away || Vec2.Distance(enemy.Position, trap.Position) > radius + enemy.Definition.Radius) continue;
                if (mark) AddMark(owner, enemy.Id, enemy.Afflictions, Afflictions.MaxMark, Ticks(MarkSeconds));
                HitEnemy(owner, enemy, trap.Damage, trap.Critical, trap.Position, tags, cause, knockback: !bind);
                if (bind && !enemy.IsDead) enemy.Afflictions.StunTicks = Math.Max(enemy.Afflictions.StunTicks, Ticks(TrapBindSeconds));
            }
            foreach (var boss in _bosses)
            {
                if (boss.IsDead || Vec2.Distance(boss.Position, trap.Position) > radius + boss.Definition.Radius) continue;
                if (mark) AddMark(owner, boss.Id, boss.Afflictions, Afflictions.MaxMark, Ticks(MarkSeconds));
                HitBoss(owner, boss, trap.Damage, trap.Critical, tags, cause);
            }
        }

        void UpdateSnares()
        {
            for (int i = _snares.Count - 1; i >= 0; i--)
            {
                var trap = _snares[i];
                var owner = FindPlayer(trap.OwnerId);
                if (owner == null || --trap.TicksLeft <= 0)
                {
                    _snares.RemoveAt(i);
                    continue;
                }
                bool stepped = _enemies.Any(e => !e.IsDead && !e.Away && Vec2.Distance(e.Position, trap.Position) <= SnareReach + e.Definition.Radius)
                    || _bosses.Any(b => !b.IsDead && b.State != BossState.Dormant && Vec2.Distance(b.Position, trap.Position) <= SnareReach + b.Definition.Radius);
                if (!stepped) continue;
                _snares.RemoveAt(i);
                SpringTrap(owner, trap);
            }
        }

        // After 질풍 걸음: 물러나며 쏘기's arrows back toward where it began, 바람 타기's next attack.
        void AfterDash(Player player, SkillDefinition skill, int slot, Vec2 start)
        {
            if (player.Forked(skill, SkillForkRules.RideWind)) player.WindTicks = Ticks(WindSeconds);
            if (!player.Forked(skill, SkillForkRules.RetreatShot)) return;
            var back = start - player.Position;
            var way = back.LengthSquared > 1e-6f ? back.Normalized : player.Facing * -1;
            var stats = player.Stats;
            bool critical = _random.Chance(stats.CritChance / 100f);
            float damage = stats.Damage * RetreatShare * (critical ? stats.CritDamage / 100f : 1f);
            for (int i = 0; i < RetreatArrows; i++)
            {
                float degrees = (i - (RetreatArrows - 1) / 2f) * VolleySpread;
                var direction = Rotate(way, degrees * MathF.PI / 180f);
                _projectiles.Add(new Projectile(_nextId++, player.Id, slot, player.Position + direction * PlayerRadius, direction * RetreatSpeed,
                    SkillProjectileRadius, damage, Ticks(RetreatRange * RangeFactor(player) / RetreatSpeed), friendly: true,
                    tags: player.ContextFor(skill) | SkillTag.Ranged, skill: skill, critical: critical));
            }
        }

        // A basic attack's arrow as the ranger's skills change it: 바람 타기 spent on it.
        static float ShotMore(Player player)
        {
            if (player.WindTicks <= 0) return 1;
            player.WindTicks = 0;
            return 1 + WindMore;
        }

        // 조준: up to twice as hard for standing still a second before the shot.
        static float AimedMore(Player player, SkillDefinition skill) =>
            player.Forked(skill, SkillForkRules.Aimed) ? 1 + Math.Min(1f, player.StillTicks / (float)Ticks(StillSeconds)) : 1;

        // What a player's projectile keeps of its damage for each monster it goes through.
        static float PierceFalloffOf(Player owner, Projectile projectile)
        {
            var skill = projectile.Skill;
            if (skill == null) return SkillSupports.PierceFalloff;
            if (skill.Rule == SkillRuleNames.SkyPiercer) return 1;
            if (owner.Forked(skill, SkillForkRules.Gathering)) return GatherMore;
            if (skill.Rule == SkillRuleNames.Piercing || owner.Forked(skill, SkillForkRules.PierceShot)) return PierceSoften;
            return SkillSupports.PierceFalloff;
        }

        // 갈래 화살: at the first monster it goes through the arrow becomes three, each SplitShare of it.
        void SplitArrow(Player owner, Projectile projectile)
        {
            if (projectile.Skill == null || projectile.Split || !owner.Forked(projectile.Skill, SkillForkRules.Split)) return;
            projectile.Split = true;
            projectile.Damage *= SplitShare;
            foreach (int side in new[] { -1, 1 })
            {
                var velocity = Rotate(projectile.Velocity, side * SplitDegrees * MathF.PI / 180f);
                var arrow = new Projectile(_nextId++, projectile.Source, projectile.Cause, projectile.Position, velocity, projectile.Radius, projectile.Damage,
                    projectile.RemainingTicks, friendly: true, tags: projectile.Tags, skill: projectile.Skill, critical: projectile.Critical)
                {
                    PiercesLeft = projectile.PiercesLeft,
                    Split = true,
                };
                foreach (int id in projectile.Pierced) arrow.Pierced.Add(id);
                _projectiles.Add(arrow);
            }
        }

        // The hawk's blow (사냥 매): 급강하 on a mark every DiveSeconds, harder and stunning a monster.
        float HawkDive(Minion minion, Player owner, int targetId, Vec2 at)
        {
            if (minion.DiveTicks > 0 || !owner.Forked(minion.Skill, SkillForkRules.Dive)) return 1;
            var afflictions = AfflictionsOf(targetId);
            if (afflictions == null || !afflictions.Marked) return 1;
            minion.DiveTicks = Ticks(DiveSeconds);
            var enemy = FindEnemy(targetId);
            if (enemy != null) afflictions.StunTicks = Math.Max(afflictions.StunTicks, Ticks(DiveStunSeconds));
            _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: minion.Slot, position: at));
            return DiveMore;
        }

        // The hawk goes for its owner's marks first, while one is in reach.
        (int id, Vec2 position, float radius)? HawkTarget(Minion minion, Player owner, Func<Vec2, float, bool> near)
        {
            if (minion.Skill.Rule != SkillRuleNames.Hawk || owner == null) return null;
            foreach (int id in owner.MarkTargets)
            {
                var (found, position, radius) = Body(id);
                if (found && near(position, radius)) return (id, position, radius);
            }
            return null;
        }

        // Turns 저격 자세 on or off: used while on, it goes off (the mana given back).
        bool ToggleStance(Player player, SkillDefinition skill, int slot)
        {
            if (skill.Rule != SkillRuleNames.SniperStance || slot >= player.Skills.Count || !player.HasBuff(slot)) return false;
            player.EndBuff(slot);
            player.Mana = Math.Min(player.Stats.MaxMana, player.Mana + player.ManaCost(skill));
            return true;
        }

        // Once a tick: how long each ranger has stood still, the stance's mana, the wind, the marks let go, the dots
        // under the bars, the hawks' dives and the traps.
        void UpdateRanger()
        {
            foreach (var player in _players)
            {
                bool still = Vec2.Distance(player.Position, player.StillSpot) < 0.01f;
                player.StillSpot = player.Position;
                player.StillTicks = still ? Math.Min(player.StillTicks + 1, 10 * TicksPerSecond) : 0;
                if (player.WindTicks > 0) player.WindTicks--;
                if (player.MarkTargets.Count > 0) player.MarkTargets.RemoveAll(id => AfflictionsOf(id)?.Marked != true);
                for (int slot = 0; slot < player.Skills.Count; slot++)
                {
                    if (!player.HasBuff(slot) || player.Skills[slot].Rule != SkillRuleNames.SniperStance) continue;
                    player.Mana -= StanceDrain / TicksPerSecond;
                    if (player.Mana > 0 && !player.IsDead) continue;
                    player.Mana = Math.Max(0, player.Mana);
                    player.EndBuff(slot);
                }
                if (player.Mechanic?.Id == ClassMechanics.Mark)
                    player.MechanicValue = player.MarkTargets.Count == 0 ? 0 : player.MarkTargets.Max(id => AfflictionsOf(id)?.MarkStacks ?? 0);
            }
            foreach (var minion in _minions)
                if (minion.DiveTicks > 0) minion.DiveTicks--;
            UpdateSnares();
        }
    }
}
