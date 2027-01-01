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
        // 불기둥 rises this long after it is set, and its first strike carries this share of its whole (450 of 690).
        public const float PillarDelay = 0.6f;
        public const float PillarBurst = 450f / 690f;
        // 화염 방패: blows taken are lessened by this share, and whoever strikes gets this many stacks.
        public const float ShieldLess = 0.1f;
        public const int ShieldStacks = 2;
        // 불사조 강림: the bird is out and back in this long, and gives its caster this share of their health at the end.
        public const float PhoenixFlight = 1.2f;
        public const float PhoenixHeal = 0.2f;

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
            // The first strike's damage when it differs (불기둥's burst), spent once.
            public float First;
            // Moves with its owner (화염 방패), or is a line from Centre to End (불사조 강림's path).
            public bool Follow;
            public Vec2? End;
            // Lays one stack on what is in it instead of striking (the path after the firebird).
            public bool StacksOnly;
        }

        // 불사조 강림 while the bird is out: along Way from Start for Reach and back, striking each thing once a way.
        sealed class Firebird
        {
            public int OwnerId;
            public int Cause;
            public SkillDefinition Skill;
            public Vec2 Start;
            public Vec2 Way;
            public float Reach;
            public float Damage;
            public bool Critical;
            public SkillTag Tags;
            public int Tick;
            public int Flight;
            public readonly HashSet<int> Struck = new HashSet<int>();
        }

        readonly List<Zone> _zones = new List<Zone>();
        readonly List<Firebird> _birds = new List<Firebird>();

        // How many firebirds are out (the tests and the playtests).
        public int FirebirdCount => _birds.Count;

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
        // A weapon's enchant only ever lights a small old burn, and none where stacks burn.
        void Scorch(Player player, Afflictions afflictions, int dealt, int cause, SkillTag tags)
        {
            if ((tags & SkillTag.Enchanted) != 0)
            {
                if (afflictions.BurnStacks == 0) afflictions.Burn(dealt * BurnShare * EnchantShare, Ticks(BurnSeconds), player.Id);
                return;
            }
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

        float StackBiteOf(Player player) => player.Stats.SkillDamageFor(SkillTag.Fire) * StackShare / TicksPerSecond;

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
                if (boss.IsDead || stacks == 0 || Vec2.Distance(boss.Meet(player.Position), player.Position) > radius + boss.Definition.Radius) continue;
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

        // 연소: strikes the monster within the range nearest where the player aims (nearest the player when the aim is a
        // direction alone), then gives every other monster within the radius of it as many stacks as it has (its own stay).
        void Combust(Player player, SkillDefinition skill, float damage, bool critical, int cause, Vec2 aim)
        {
            var tags = player.ContextFor(skill);
            Vec2 mark = aim.IsFinite && aim.Length > 1f ? player.Position + aim : player.Position;
            var enemy = _enemies
                .Where(e => !e.IsDead && !e.Away && Vec2.Distance(e.Position, player.Position) <= skill.Range + e.Definition.Radius)
                .OrderBy(e => Vec2.Distance(e.Position, mark)).ThenBy(e => e.Id).FirstOrDefault();
            var boss = _bosses
                .Where(b => !b.IsDead && Vec2.Distance(b.Meet(player.Position), player.Position) <= skill.Range + b.Definition.Radius)
                .OrderBy(b => Vec2.Distance(b.Position, mark)).FirstOrDefault();
            if (boss != null && (enemy == null || Vec2.Distance(boss.Meet(mark), mark) < Vec2.Distance(enemy.Position, mark)))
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
        // 불기둥 rises a moment later with most of it in the first strike; 불사조 강림 is a firebird instead.
        void PlaceZone(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            if (skill.Rule == SkillRuleNames.Phoenix)
            {
                LaunchFirebird(player, skill, slot, aim);
                return;
            }
            if (PlaceStorm(player, skill, slot, aim)) return;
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
                var zone = new Zone
                {
                    OwnerId = player.Id,
                    Cause = slot + 1,
                    Skill = skill,
                    Centre = centre + along * gap * (i - (count - 1) / 2f),
                    Damage = damage / beats,
                    Critical = critical,
                    // 불화살 비: the rain burns as fire does.
                    Tags = player.ContextFor(skill, player.Forked(skill, SkillForkRules.FireRain) ? SkillTag.Fire : SkillTag.None),
                    TicksLeft = player.DurationFor(skill),
                    BeatIn = 0,
                };
                if (skill.Rule == SkillRuleNames.Pillar)
                {
                    int delay = Ticks(PillarDelay);
                    zone.First = damage * PillarBurst;
                    zone.Damage = damage * (1 - PillarBurst) / beats;
                    zone.BeatIn = delay;
                    // One strike more than the beats: the burst, then the beats over its duration.
                    zone.TicksLeft += delay + 1;
                }
                _zones.Add(zone);
            }
            if (player.Forked(skill, SkillForkRules.Pull)) Pull(centre, SkillForkRules.PullReach);
        }

        // 화염 방패 as it is put on: a ring of fire about its owner for its time, the damage (a second) on each beat.
        void LightShield(Player player, SkillDefinition skill, int slot)
        {
            if (skill.Damage <= 0 || player.Forked(skill, SkillForkRules.Harden)) return;
            float damage = RollSkill(player, skill, out bool critical);
            _zones.Add(new Zone
            {
                OwnerId = player.Id,
                Cause = slot + 1,
                Skill = skill,
                Centre = player.Position,
                Damage = damage * ZoneBeat,
                Critical = critical,
                Tags = player.ContextFor(skill),
                TicksLeft = player.DurationFor(skill),
                BeatIn = Ticks(ZoneBeat) - 1,
                Follow = true,
            });
        }

        // Whether the player wears 화염 방패 now.
        static SkillDefinition Shielded(Player player)
        {
            for (int slot = 0; slot < player.Skills.Count; slot++)
            {
                if (player.HasBuff(slot) && player.Skills[slot].Rule == SkillRuleNames.FlameShield) return player.Skills[slot];
            }
            return null;
        }

        // A blow on a player under 화염 방패: lessened, and the monster or boss that struck gets stacks.
        int ShieldTaken(Player player, int source, int amount)
        {
            var shield = Shielded(player);
            if (amount <= 0 || shield == null) return amount;
            if (source != 0)
            {
                float bite = StackBiteOf(player);
                var enemy = FindEnemy(source);
                if (enemy != null && !enemy.IsDead)
                    enemy.Afflictions.Stack(ShieldStacks, bite, Ticks(StackSeconds), player.Id);
                var boss = enemy == null ? FindBoss(source) : null;
                if (boss != null && !boss.IsDead) boss.Afflictions.Stack(ShieldStacks, bite, Ticks(StackSeconds), player.Id);
            }
            // 불꽃 갑옷: lessens more, with no fire about.
            float less = player.Forked(shield, SkillForkRules.Harden) ? SkillForkRules.HardenLess : ShieldLess;
            return Math.Max(1, (int)MathF.Round(amount * (1 - less)));
        }

        // 불사조 강림: the bird sets off the way the player aims (or faces), its path burning for the skill's duration.
        void LaunchFirebird(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            Vec2 way = aim.IsFinite && aim.LengthSquared > 1e-6f ? aim.Normalized : player.Facing;
            float damage = RollSkill(player, skill, out bool critical);
            int flight = Ticks(PhoenixFlight);
            var bird = new Firebird
            {
                OwnerId = player.Id,
                Cause = slot + 1,
                Skill = skill,
                Start = player.Position,
                Way = way,
                Reach = skill.Range,
                Damage = damage,
                Critical = critical,
                Tags = player.ContextFor(skill),
                Flight = flight,
            };
            _birds.Add(bird);
            _zones.Add(new Zone
            {
                OwnerId = player.Id,
                Cause = slot + 1,
                Skill = skill,
                Centre = bird.Start,
                End = bird.Start + way * bird.Reach,
                Tags = bird.Tags,
                TicksLeft = flight + player.DurationFor(skill),
                BeatIn = Ticks(ZoneBeat) - 1,
                StacksOnly = true,
            });
        }

        // Once a tick: each firebird a step further, out for the first half of its flight and back for the second,
        // striking each monster once a way; back home it heals its caster.
        void UpdateFirebirds()
        {
            for (int i = _birds.Count - 1; i >= 0; i--)
            {
                var bird = _birds[i];
                var owner = FindPlayer(bird.OwnerId);
                if (owner == null)
                {
                    _birds.RemoveAt(i);
                    continue;
                }
                int half = Math.Max(1, bird.Flight / 2);
                if (bird.Tick == half) bird.Struck.Clear();
                float gone = bird.Tick < half ? (float)bird.Tick / half : Math.Max(0, 2 - (float)bird.Tick / half);
                var at = bird.Start + bird.Way * (bird.Reach * gone);
                float radius = owner.RadiusOf(bird.Skill);
                foreach (var enemy in _enemies.ToList())
                {
                    if (enemy.IsDead || enemy.Away || bird.Struck.Contains(enemy.Id) || Vec2.Distance(enemy.Position, at) > radius + enemy.Definition.Radius) continue;
                    bird.Struck.Add(enemy.Id);
                    HitEnemy(owner, enemy, bird.Damage, bird.Critical, at, bird.Tags, bird.Cause, knockback: false);
                }
                foreach (var boss in _bosses)
                {
                    if (boss.IsDead || bird.Struck.Contains(boss.Id) || Vec2.Distance(boss.Meet(at), at) > radius + boss.Definition.Radius) continue;
                    bird.Struck.Add(boss.Id);
                    HitBoss(owner, boss, bird.Damage, bird.Critical, bird.Tags, bird.Cause);
                }
                if (bird.Tick % 3 == 0) _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: bird.Cause - 1, position: at));
                if (++bird.Tick <= bird.Flight) continue;
                _birds.RemoveAt(i);
                if (owner.IsDead) continue;
                float healed = Math.Min(owner.Stats.MaxHealth - owner.Health, owner.Stats.MaxHealth * PhoenixHeal);
                owner.Health += Math.Max(0, healed);
                _events.Add(new SimEvent(SimEventType.Healed, owner.Id, amount: (int)Math.Round(Math.Max(0, healed))));
            }
        }

        static float DistanceToLine(Vec2 point, Vec2 a, Vec2 b)
        {
            var ab = b - a;
            float length = ab.LengthSquared;
            float t = length <= 1e-6f ? 0 : Math.Clamp(Vec2.Dot(point - a, ab) / length, 0, 1);
            return Vec2.Distance(point, a + ab * t);
        }

        // Once a tick: every zone strikes on its beat, and goes when its time is out (or its owner did).
        void UpdateZones()
        {
            for (int i = _zones.Count - 1; i >= 0; i--)
            {
                var zone = _zones[i];
                var owner = FindPlayer(zone.OwnerId);
                if (owner == null || zone.TicksLeft <= 0 || (zone.Follow && owner.IsDead))
                {
                    if (owner != null) EndZone(owner, zone);
                    _zones.RemoveAt(i);
                    continue;
                }
                if (zone.Follow) zone.Centre = owner.Position;
                zone.TicksLeft--;
                if (zone.BeatIn-- > 0) continue;
                zone.BeatIn = Ticks(ZoneBeat) - 1;
                var fork = zone.Lingering ? null : owner.ForkOf(zone.Skill);
                // 걸으며 태우기: the ground keeps under its caster's feet.
                if (fork?.Rule == SkillForkRules.Follow) zone.Centre = owner.Position;
                float radius = owner.RadiusOf(zone.Skill);
                if (zone.End is Vec2 end)
                {
                    BurnLine(owner, zone, end, radius);
                    continue;
                }
                var at = zone.Centre;
                if (zone.Skill.Area > 0)
                {
                    float angle = _random.NextFloat() * MathF.PI * 2;
                    float reach = MathF.Sqrt(_random.NextFloat()) * zone.Skill.Area;
                    at = zone.Centre + new Vec2(MathF.Cos(angle), MathF.Sin(angle)) * reach;
                }
                float damage = zone.Damage;
                if (zone.First > 0)
                {
                    damage = zone.First;
                    zone.First = 0;
                }
                if (zone.Follow) ShieldBeat(owner, zone, radius);
                else HitArea(owner, at, radius, damage, zone.Critical, zone.Cause, zone.Tags);
                // 용암 웅덩이: what stands in it is slowed.
                if (fork?.Rule == SkillForkRules.Slow)
                    foreach (var enemy in _enemies)
                        if (!enemy.IsDead && Vec2.Distance(enemy.Position, at) <= radius + enemy.Definition.Radius)
                            enemy.Afflictions.ChillTicks = Math.Max(enemy.Afflictions.ChillTicks, Ticks(ZoneBeat) + 1);
                _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: zone.Cause - 1, position: at));
            }
        }

        // 화염 방패's beat: what stands close is burned without being pushed off (it would be out of reach at once).
        void ShieldBeat(Player owner, Zone zone, float radius)
        {
            foreach (var enemy in _enemies.ToList())
            {
                if (enemy.IsDead || enemy.Away || Vec2.Distance(enemy.Position, zone.Centre) > radius + enemy.Definition.Radius) continue;
                HitEnemy(owner, enemy, zone.Damage, zone.Critical, zone.Centre, zone.Tags, zone.Cause, knockback: false);
            }
            foreach (var boss in _bosses)
            {
                if (boss.IsDead || Vec2.Distance(boss.Meet(zone.Centre), zone.Centre) > radius + boss.Definition.Radius) continue;
                HitBoss(owner, boss, zone.Damage, zone.Critical, zone.Tags, zone.Cause);
            }
        }

        // A burning line's beat: a stack on every monster near it, and its flames shown along it.
        void BurnLine(Player owner, Zone zone, Vec2 end, float radius)
        {
            float bite = StackBiteOf(owner);
            foreach (var enemy in _enemies)
            {
                if (enemy.IsDead || enemy.Away || DistanceToLine(enemy.Position, zone.Centre, end) > radius + enemy.Definition.Radius) continue;
                enemy.Afflictions.Stack(1, bite, Ticks(StackSeconds), owner.Id);
            }
            foreach (var boss in _bosses)
            {
                if (boss.IsDead || DistanceToLine(boss.MeetLine(zone.Centre, end), zone.Centre, end) > radius + boss.Definition.Radius) continue;
                boss.Afflictions.Stack(1, bite, Ticks(StackSeconds), owner.Id);
            }
            for (int k = 0; k <= 3; k++)
                _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: zone.Cause - 1, position: zone.Centre + (end - zone.Centre) * (k / 3f)));
        }
    }
}
