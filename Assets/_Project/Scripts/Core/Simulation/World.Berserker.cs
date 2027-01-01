using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // A berserker's timers and pools (World.Berserker.cs): the host's alone, nothing of it is sent but the rage.
    public sealed class BerserkerState
    {
        // Ticks since the berserker last struck or was struck: past RageIdleSeconds the rage falls.
        internal int Idle;
        // 고통 무시: the harm put off, and the half-second beats left to take it in.
        internal float Pain;
        internal int PainBeats;
        internal int PainBeatTicks;
        // The ignore window's own ticks, so 되갚기 can answer when it ends.
        internal int IgnoreTicks;
        internal int IgnoreSlot = -1;
        // 회오리: ticks left, the beat clock, its slot and the share of the whole a beat strikes.
        internal int WhirlTicks;
        internal int WhirlBeat;
        internal int WhirlSlot = -1;
        // 피의 광란: ticks left of the ultimate.
        internal int FrenzyTicks;
        // 불사: ticks of threefold leech after standing.
        internal int UndyingTicks;
        // 연속 도약: ticks the free second leap waits, and its slot.
        internal int LeapTicks;
        internal int LeapSlot = -1;
        // 처형 사슬: the one pulled, and the ticks its next skill blow is doubled.
        internal int ExecuteTarget;
        internal int ExecuteTicks;
        // 광폭화: the tenths of health lost last told to the screens (PassiveCue), so each new tenth is told once.
        internal int FrenzyShown;

        internal void Clear()
        {
            Pain = 0;
            PainBeats = 0;
            PainBeatTicks = 0;
            IgnoreTicks = 0;
            IgnoreSlot = -1;
            WhirlTicks = 0;
            WhirlSlot = -1;
            FrenzyTicks = 0;
            UndyingTicks = 0;
            LeapTicks = 0;
            LeapSlot = -1;
            ExecuteTarget = 0;
            ExecuteTicks = 0;
            FrenzyShown = 0;
        }
    }

    // The berserker (Docs/ClassW1/berserker.md): skills cost health, not mana (skills.csv health, a percent of the most);
    // each 1% spent is RagePerHealth rage, each blow taken one more. Rage (ClassMechanics.Rage, 0 to 100) is
    // RageDamage more damage a point and falls RageFallPerSecond once out of a fight RageIdleSeconds. Their melee blows
    // leech (LeechBase, LeechHigh at rage 50), half on a boss, LeechCap at most but for the ultimate's and 불사's.
    public sealed partial class World
    {
        public const float RagePerHealth = 2;
        public const float RageDamage = 0.003f;
        public const float RageIdleSeconds = 4;
        public const float RageFallPerSecond = 5;
        public const float LeechBase = 0.02f;
        public const float LeechHigh = 0.03f;
        public const int LeechHighRage = 50;
        public const float LeechSlash = 0.04f;
        public const float LeechCap = 0.05f;
        public const float LeechCryMore = 0.01f;
        public const float LeechThirstMore = 0.02f;
        public const float LeechFrenzy = 0.08f;
        public const float LeechBossShare = 0.5f;
        // 피의 베기: the arc ahead it cleaves (피의 소용돌이: all around); 깊은 상처's bleed.
        public const float SlashArc = 160;
        public const float BleedShare = 0.6f;
        public const float BleedSeconds = 3;
        public const float BleedBeatSeconds = 0.5f;
        // 광기의 함성: monsters this near are afraid this long (bosses are not, World.BossControl.cs).
        public const float MadCryReach = 3;
        public const float MadCrySeconds = 2;
        // 도약 강타: guarded in the air, 지진 도약's stun, 연속 도약's wait.
        public const float LeapGuardSeconds = 0.4f;
        public const float QuakeStunSeconds = 0.5f;
        public const float DoubleLeapSeconds = 4;
        // 피의 갈증: health a kill; 피의 잔치's shield at most and how long.
        public const float ThirstKillShare = 0.02f;
        public const float FeastShieldMost = 0.15f;
        public const float FeastShieldSeconds = 6;
        // 회오리: a beat every quarter second; 칼날 폭풍's last blow, its reach and its share of the whole.
        public const float WhirlBeatSeconds = 0.25f;
        public const float FinaleReach = 3.2f;
        public const float FinaleShare = 300f / 480f;
        // 고통 무시: the share put off (무시: more), taken over PainSeconds; 되갚기's reach.
        public const float IgnoreShare = 0.4f;
        public const float DeepIgnoreShare = 0.6f;
        public const float PainSeconds = 4;
        public const float PainBeatSeconds = 0.5f;
        public const float RepayReach = 2.5f;
        // 분쇄: the arc ahead, armor off a stack, at most, how many (갑옷 부수기); 뼈 부수기's stun.
        public const float CrushArc = 90;
        public const float SunderShare = 0.3f;
        public const float SunderMost = 0.6f;
        public const int SunderStacks = 3;
        public const float BoneBreakSeconds = 0.8f;
        // 광폭화: more damage for each tenth of health lost, at most, and so much more a rank.
        public const float FrenzyStep = 0.06f;
        public const float FrenzyMost = 0.48f;
        public const float FrenzyRankShare = 0.15f;
        // 광폭화 is shown from this many tenths of health lost.
        public const int FrenzyCueSteps = 3;
        public const float DeathsDoorHealth = 0.3f;
        public const int DeathsDoorSpeed = 20;
        public const float ColdFuryLess = 0.03f;
        // 사슬 끌기: its stun; 처형 사슬's window and how much more.
        public const float PullStunSeconds = 0.5f;
        public const float ExecuteSeconds = 3;
        public const float ChainExecuteFactor = 2;
        // 최후의 저항: its guard, 불사's threefold leech, 저절로's cooldown.
        public const float StandGuardSeconds = 2;
        public const float UndyingSeconds = 3;
        public const float UndyingFactor = 3;
        public const float AutoStandSeconds = 120;
        // 학살: cooldowns a kill, health a kill; 피의 축제's rage; 처형자's line and more.
        public const float SlaughterSeconds = 0.5f;
        public const float SlaughterShare = 0.03f;
        public const int FestivalRage = 10;
        public const float ExecutionerHealth = 0.2f;
        public const float ExecutionerMore = 0.4f;
        // 대지 가르기: the second burst's wait and share.
        public const float RiftDelaySeconds = 1.5f;
        public const float RiftShare = 1200f / 3600f;

        sealed class Bleed
        {
            public int OwnerId;
            public int TargetId;
            public int Cause;
            public float PerBeat;
            public int BeatsLeft;
            public int BeatTicks;
        }

        sealed class Rift
        {
            public int OwnerId;
            public int Cause;
            public Vec2 Start;
            public Vec2 End;
            public float HalfWidth;
            public float Damage;
            public bool Critical;
            public SkillTag Tags;
            public int TicksLeft;
        }

        readonly List<Bleed> _bleeds = new List<Bleed>();
        readonly List<Rift> _rifts = new List<Rift>();
        // 분쇄: a monster's or boss's id to (ticks left, stacks).
        readonly Dictionary<int, (int Ticks, int Stacks)> _sunders = new Dictionary<int, (int, int)>();

        static bool IsBerserker(Player player) => player?.Mechanic?.Id == ClassMechanics.Rage;

        // The skill of that rule among the player's classes, if known (a passive works from being known).
        static SkillDefinition KnownRule(Player player, string rule)
        {
            if (player?.Classes == null) return null;
            foreach (var cls in player.Classes)
                foreach (var skill in cls.Skills)
                    if (skill.Rule == rule && player.Knows(skill)) return skill;
            return null;
        }

        // The slot of a skill of that rule whose buff is on, or -1.
        static int BuffOn(Player player, string rule)
        {
            for (int slot = 0; slot < player.Skills.Count; slot++)
                if (player.Skills[slot].Rule == rule && player.HasBuff(slot)) return slot;
            return -1;
        }

        static float HealthCostOf(Player player, SkillDefinition skill) =>
            player.Berserk.FrenzyTicks > 0 ? 0 : player.Stats.MaxHealth * skill.HealthCost / 100f;

        // Whether the berserker can pay for the skill (UseSkill checks it before the mana): more health than it costs,
        // rage enough. 연속 도약's second leap and 피의 광란 make it free of health.
        static bool CanPayBerserker(Player player, SkillDefinition skill, int slot)
        {
            if (skill.RageCost > PointsOf(player, ClassMechanics.Rage, skill.RageCost)) return false;
            if (skill.HealthCost <= 0) return true;
            if (slot == player.Berserk.LeapSlot && player.Berserk.LeapTicks > 0) return true;
            return player.Health > HealthCostOf(player, skill);
        }

        static void PayBerserker(Player player, SkillDefinition skill, int slot)
        {
            if (skill.RageCost > 0) SpendPoints(player, ClassMechanics.Rage, skill.RageCost);
            if (skill.HealthCost <= 0) return;
            if (slot == player.Berserk.LeapSlot && player.Berserk.LeapTicks > 0) return;
            float cost = HealthCostOf(player, skill);
            if (cost <= 0) return;
            player.Health = Math.Max(1, player.Health - cost);
            player.RestingTicks = 0;
            if (IsBerserker(player))
            {
                player.MechanicValue = Math.Min(ClassMechanics.RageMax, player.MechanicValue + (int)MathF.Round(skill.HealthCost * RagePerHealth));
                player.Berserk.Idle = 0;
            }
        }

        // What a berserker's skill does (Perform calls it); false for one it leaves to the usual.
        bool PerformBerserker(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            if (skill.Class?.Id != "berserker" || skill.Rule.Length == 0) return false;
            var state = player.Berserk;
            switch (skill.Rule)
            {
                case SkillRuleNames.BloodSlash:
                {
                    float damage = RollSkill(player, skill, out bool critical);
                    bool round = player.Forked(skill, SkillForkRules.BloodWhirl);
                    var struck = StrikeArc(player, player.RadiusOf(skill), round ? 360 : SlashArc, damage, critical, slot + 1, player.ContextFor(skill));
                    if (player.Forked(skill, SkillForkRules.DeepWound))
                        foreach (var (id, amount) in struck) StartBleed(player, id, amount, slot + 1);
                    if (slot < player.Skills.Count && BuffOn(player, SkillRuleNames.Bloodthirst) is int thirst && thirst >= 0
                        && player.Forked(player.Skills[thirst], SkillForkRules.ThirstingBlade))
                        player.SetCooldown(slot, player.CooldownTicks(slot) / 2);
                    return true;
                }
                case SkillRuleNames.LeapStrike:
                    Leap(player, skill, slot, aim);
                    return true;
                case SkillRuleNames.BerserkWhirl:
                    if (slot < player.Skills.Count) player.StartBuff(slot);
                    state.WhirlTicks = player.DurationFor(skill);
                    state.WhirlBeat = 0;
                    state.WhirlSlot = slot;
                    return true;
                case SkillRuleNames.IgnorePain:
                    if (slot < player.Skills.Count) player.StartBuff(slot);
                    state.IgnoreTicks = player.DurationFor(skill);
                    state.IgnoreSlot = slot;
                    return true;
                case SkillRuleNames.BerserkCry:
                    if (slot < player.Skills.Count) player.StartBuff(slot);
                    if (player.Forked(skill, SkillForkRules.MadCry))
                        foreach (var enemy in _enemies)
                        {
                            if (enemy.IsDead || enemy.Away || Vec2.Distance(enemy.Position, player.Position) > MadCryReach + enemy.Definition.Radius) continue;
                            Scare(enemy, player.Position, Ticks(MadCrySeconds));
                        }
                    ShareBuff(player, skill);
                    return true;
                case SkillRuleNames.Crush:
                {
                    float damage = RollSkill(player, skill, out bool critical);
                    bool stun = player.Forked(skill, SkillForkRules.BoneBreak);
                    int most = player.Forked(skill, SkillForkRules.ArmorBreak) ? SunderStacks : 1;
                    var struck = StrikeArc(player, player.RadiusOf(skill), CrushArc, damage, critical, slot + 1, player.ContextFor(skill), knockback: !stun);
                    foreach (var (id, _) in struck)
                    {
                        int stacks = _sunders.TryGetValue(id, out var old) ? Math.Min(most, old.Stacks + 1) : 1;
                        _sunders[id] = (player.DurationFor(skill), stacks);
                        if (stun && _enemies.FirstOrDefault(e => e.Id == id) is Enemy enemy && !enemy.IsDead)
                            enemy.Afflictions.StunTicks = Math.Max(enemy.Afflictions.StunTicks, Ticks(BoneBreakSeconds));
                    }
                    return true;
                }
                case SkillRuleNames.ChainPull:
                    ChainPull(player, skill, slot);
                    return true;
                case SkillRuleNames.BloodFrenzy:
                    state.FrenzyTicks = player.DurationFor(skill);
                    Bless(player, "blood_frenzy", skill.Modifiers, state.FrenzyTicks, 1);
                    _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
                    return true;
                case SkillRuleNames.GroundRift:
                    GroundRift(player, skill, slot);
                    return true;
            }
            return false;
        }

        // Strikes every monster and boss in the arc ahead (360: all around); what each took, by id.
        List<(int Id, int Amount)> StrikeArc(Player player, float reach, float arc, float damage, bool critical, int cause, SkillTag tags,
            bool knockback = true)
        {
            var struck = new List<(int, int)>();
            foreach (var enemy in _enemies.ToList())
            {
                if (enemy.IsDead || enemy.Away) continue;
                if (!Combat.InArc(player.Position, player.Facing, enemy.Position, enemy.Definition.Radius, reach, arc)) continue;
                float before = enemy.Health;
                HitEnemy(player, enemy, damage, critical, player.Position, tags, cause, knockback);
                struck.Add((enemy.Id, (int)MathF.Round(before - Math.Max(0, enemy.Health))));
            }
            foreach (var boss in _bosses)
            {
                if (boss.IsDead || !Combat.InArc(player.Position, player.Facing, boss.Meet(player.Position, player.Facing), boss.Definition.Radius, reach, arc)) continue;
                float before = boss.Health;
                HitBoss(player, boss, damage, critical, tags, cause);
                struck.Add((boss.Id, (int)MathF.Round(before - Math.Max(0, boss.Health))));
            }
            HitProps(player.Position + player.Facing * (reach * 0.5f), reach * 0.5f, damage);
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: cause - 1, position: player.Position + player.Facing * (reach * 0.5f)));
            return struck;
        }

        void StartBleed(Player player, int targetId, int amount, int cause)
        {
            if (amount <= 0) return;
            int beats = Math.Max(1, (int)MathF.Round(BleedSeconds / BleedBeatSeconds));
            _bleeds.RemoveAll(b => b.OwnerId == player.Id && b.TargetId == targetId);
            _bleeds.Add(new Bleed
            {
                OwnerId = player.Id, TargetId = targetId, Cause = cause, PerBeat = amount * BleedShare / beats, BeatsLeft = beats,
                BeatTicks = Ticks(BleedBeatSeconds),
            });
        }

        void Leap(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            var state = player.Berserk;
            bool second = slot == state.LeapSlot && state.LeapTicks > 0;
            var start = player.Position;
            float reach = skill.Range;
            var way = aim.IsFinite && aim.LengthSquared > 1e-6f ? aim : player.Facing * reach;
            float distance = Math.Min(reach, way.Length);
            var step = way.Normalized;
            var doors = DoorsFor(player);
            for (float gone = 0; gone < distance; gone += DashStep)
            {
                var next = Collision.Move(Map, player.Position, PlayerRadius, step * Math.Min(DashStep, distance - gone), passable: doors);
                if (Vec2.Distance(next, player.Position) < 1e-4f) break;
                player.Position = next;
            }
            if (Vec2.Distance(start, player.Position) > 1e-4f) player.Corrections++;
            player.GuardTicks = Math.Max(player.GuardTicks, Ticks(LeapGuardSeconds));
            float damage = RollSkill(player, skill, out bool critical);
            float radius = player.RadiusOf(skill);
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
            HitArea(player, player.Position, radius, damage, critical, slot + 1, player.ContextFor(skill));
            if (player.Forked(skill, SkillForkRules.QuakeLeap))
                foreach (var enemy in _enemies)
                    if (!enemy.IsDead && Vec2.Distance(enemy.Position, player.Position) <= radius + enemy.Definition.Radius)
                        enemy.Afflictions.StunTicks = Math.Max(enemy.Afflictions.StunTicks, Ticks(QuakeStunSeconds));
            if (slot >= player.Skills.Count) return;
            if (second)
            {
                state.LeapTicks = 0;
                state.LeapSlot = -1;
            }
            else if (player.Forked(skill, SkillForkRules.DoubleLeap))
            {
                // The second leap waits a while ready; let go, the cooldown starts over from then.
                state.LeapTicks = Ticks(DoubleLeapSeconds);
                state.LeapSlot = slot;
                player.SetCooldown(slot, 0);
            }
        }

        void ChainPull(Player player, SkillDefinition skill, int slot)
        {
            float damage = RollSkill(player, skill, out bool critical);
            var tags = player.ContextFor(skill);
            int cause = slot + 1;
            var front = player.Position + player.Facing * (PlayerRadius + 0.3f);
            var pulled = new List<Enemy>();
            if (player.Forked(skill, SkillForkRules.HookSpin))
            {
                float reach = player.RadiusOf(skill);
                pulled.AddRange(_enemies.Where(e => !e.IsDead && !e.Away && Vec2.Distance(e.Position, player.Position) <= reach + e.Definition.Radius));
            }
            else
            {
                var end = player.Position + player.Facing * skill.Range;
                float width = player.RadiusOf(skill);
                var enemy = _enemies.Where(e => !e.IsDead && !e.Away && Combat.DistanceToSegment(e.Position, player.Position, end) <= width + e.Definition.Radius)
                    .OrderBy(e => Vec2.Distance(e.Position, player.Position)).FirstOrDefault();
                var boss = _bosses.Where(b => !b.IsDead && Combat.DistanceToSegment(b.MeetLine(player.Position, end), player.Position, end) <= width + b.Definition.Radius)
                    .OrderBy(b => Vec2.Distance(b.Position, player.Position)).FirstOrDefault();
                if (boss != null && (enemy == null || Vec2.Distance(boss.Meet(player.Position), player.Position) < Vec2.Distance(enemy.Position, player.Position)))
                {
                    // A boss does not come: the berserker goes to it.
                    var start = player.Position;
                    var doors = DoorsFor(player);
                    float stop = boss.Definition.Radius + PlayerRadius + 0.2f;
                    for (int guard = 0; guard < 200 && Vec2.Distance(player.Position, boss.Meet(player.Position)) > stop; guard++)
                    {
                        var toward = (boss.Meet(player.Position) - player.Position).Normalized;
                        var next = Collision.Move(Map, player.Position, PlayerRadius, toward * Math.Min(DashStep, Vec2.Distance(player.Position, boss.Meet(player.Position)) - stop), passable: doors);
                        if (Vec2.Distance(next, player.Position) < 1e-4f) break;
                        player.Position = next;
                    }
                    if (Vec2.Distance(start, player.Position) > 1e-4f) player.Corrections++;
                    _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: boss.Position));
                    HitBoss(player, boss, damage, critical, tags, cause);
                    MarkExecution(player, skill, boss.Id);
                    return;
                }
                if (enemy != null) pulled.Add(enemy);
            }
            foreach (var enemy in pulled)
            {
                // The burst is where the hook bit (before the haul), so a client draws the chain only that far.
                var caught = enemy.Position;
                var spot = front + player.Facing * enemy.Definition.Radius;
                var offset = spot - enemy.Position;
                if (offset.LengthSquared > 1e-6f) enemy.Position = Collision.Move(Map, enemy.Position, enemy.Definition.Radius, offset, monster: true);
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: caught));
                HitEnemy(player, enemy, damage, critical, player.Position, tags, cause, knockback: false);
                if (!enemy.IsDead) enemy.Afflictions.StunTicks = Math.Max(enemy.Afflictions.StunTicks, Ticks(PullStunSeconds));
                MarkExecution(player, skill, enemy.Id);
            }
        }

        // A passive taking hold, for the screens (SimEventType.PassiveCue).
        void CuePassive(Player player, SkillDefinition skill) =>
            _events.Add(new SimEvent(SimEventType.PassiveCue, player.Id, target: skill.Index + 1, direction: player.Facing));

        void MarkExecution(Player player, SkillDefinition skill, int targetId)
        {
            if (!player.Forked(skill, SkillForkRules.ExecutionChain)) return;
            player.Berserk.ExecuteTarget = targetId;
            player.Berserk.ExecuteTicks = Ticks(ExecuteSeconds);
        }

        void GroundRift(Player player, SkillDefinition skill, int slot)
        {
            float damage = RollSkill(player, skill, out bool critical);
            var tags = player.ContextFor(skill);
            var start = player.Position;
            var end = start + player.Facing * skill.Range;
            float halfWidth = player.RadiusOf(skill);
            StrikeLine(player, start, end, halfWidth, damage, critical, slot + 1, tags, Ticks(skill.Duration));
            for (int i = 1; i <= 4; i++)
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: start + player.Facing * (skill.Range * i / 4f)));
            _rifts.Add(new Rift
            {
                OwnerId = player.Id, Cause = slot + 1, Start = start, End = end, HalfWidth = halfWidth, Damage = damage * RiftShare, Critical = critical,
                Tags = tags, TicksLeft = Ticks(RiftDelaySeconds),
            });
        }

        void StrikeLine(Player player, Vec2 start, Vec2 end, float halfWidth, float damage, bool critical, int cause, SkillTag tags, int stunTicks)
        {
            foreach (var enemy in _enemies.ToList())
            {
                if (enemy.IsDead || enemy.Away || Combat.DistanceToSegment(enemy.Position, start, end) > halfWidth + enemy.Definition.Radius) continue;
                HitEnemy(player, enemy, damage, critical, enemy.Position - player.Facing, tags, cause, knockback: stunTicks == 0);
                if (stunTicks > 0 && !enemy.IsDead) enemy.Afflictions.StunTicks = Math.Max(enemy.Afflictions.StunTicks, stunTicks);
            }
            foreach (var boss in _bosses)
            {
                if (boss.IsDead || Combat.DistanceToSegment(boss.MeetLine(start, end), start, end) > halfWidth + boss.Definition.Radius) continue;
                HitBoss(player, boss, damage, critical, tags, cause);
            }
        }

        // How much harder a berserker's blow on this one lands: rage, 광폭화, 처형자 and 처형 사슬.
        float BerserkerDealt(Player player, int targetId, float health, float maxHealth, int cause)
        {
            if (!IsBerserker(player)) return 1;
            float factor = 1 + RageDamage * player.MechanicValue;
            var frenzy = KnownRule(player, SkillRuleNames.BerserkFrenzy);
            if (frenzy != null)
            {
                float lost = 1 - player.Health / Math.Max(1, player.Stats.MaxHealth);
                int steps = Math.Clamp((int)(lost * 10 + 1e-4f), 0, 10);
                float more = Math.Min(FrenzyMost, FrenzyStep * steps) * (1 + FrenzyRankShare * (player.RankOf(frenzy) - 1));
                // Told from the third tenth on, once per tenth newly lost (healing back lets it be told again).
                var shown = player.Berserk;
                if (steps > shown.FrenzyShown && steps >= FrenzyCueSteps) CuePassive(player, frenzy);
                shown.FrenzyShown = steps;
                if (player.Forked(frenzy, SkillForkRules.ColdFury)) more *= 0.5f;
                factor *= 1 + more;
            }
            var slaughter = KnownRule(player, SkillRuleNames.Slaughter);
            if (slaughter != null && player.Forked(slaughter, SkillForkRules.Executioner) && maxHealth > 0 && health < maxHealth * ExecutionerHealth)
                factor *= 1 + ExecutionerMore;
            var state = player.Berserk;
            if (state.ExecuteTicks > 0 && state.ExecuteTarget == targetId && cause >= 1 && cause <= player.Skills.Count
                && player.Skills[cause - 1].Rule != SkillRuleNames.ChainPull)
            {
                factor *= ChainExecuteFactor;
                state.ExecuteTicks = 0;
            }
            return factor;
        }

        // A monster's or boss's armor after 분쇄.
        float SunderedArmor(int id, float armor)
        {
            if (armor <= 0 || !_sunders.TryGetValue(id, out var sunder)) return armor;
            return armor * (1 - Math.Min(SunderMost, SunderShare * sunder.Stacks));
        }

        // After a berserker's blow lands (thorns and bleeds aside): the fight goes on, and a melee blow leeches.
        void BerserkerHit(Player player, int amount, bool boss, int cause, SkillTag tags)
        {
            if (!IsBerserker(player) || player.IsDead || amount <= 0) return;
            var state = player.Berserk;
            state.Idle = 0;
            if ((tags & SkillTag.Melee) == 0) return;
            float share = player.MechanicValue >= LeechHighRage ? LeechHigh : LeechBase;
            var skill = cause >= 1 && cause <= player.Skills.Count ? player.Skills[cause - 1] : null;
            if (skill?.Rule == SkillRuleNames.BloodSlash) share = LeechSlash;
            int cry = BuffOn(player, SkillRuleNames.BerserkCry);
            if (cry >= 0 && player.Forked(player.Skills[cry], SkillForkRules.BloodCry)) share += LeechCryMore;
            if (BuffOn(player, SkillRuleNames.Bloodthirst) >= 0) share += LeechThirstMore;
            share = Math.Min(LeechCap, share);
            if (state.FrenzyTicks > 0) share = Math.Max(share, LeechFrenzy);
            if (skill?.Rule == SkillRuleNames.BerserkWhirl && player.Forked(skill, SkillForkRules.BloodWind)) share *= 2;
            if (state.UndyingTicks > 0) share *= UndyingFactor;
            if (boss) share *= LeechBossShare;
            LeechHeal(player, amount * share);
        }

        // What a berserker leeches or regains: the harm put off goes first, then health; 피의 잔치 makes the spill a shield.
        void LeechHeal(Player player, float amount)
        {
            var state = player.Berserk;
            if (state.Pain > 0)
            {
                float wiped = Math.Min(state.Pain, amount);
                state.Pain -= wiped;
                amount -= wiped;
            }
            amount = Healed(player, amount);
            if (amount <= 0) return;
            float room = player.Stats.MaxHealth - player.Health;
            player.Health = Math.Min(player.Stats.MaxHealth, player.Health + amount);
            float over = amount - Math.Max(0, room);
            int thirst = BuffOn(player, SkillRuleNames.Bloodthirst);
            if (over > 0 && thirst >= 0 && player.Forked(player.Skills[thirst], SkillForkRules.BloodFeast))
            {
                float most = player.Stats.MaxHealth * FeastShieldMost;
                float shield = Math.Min(most, player.HolyShield + over);
                if (shield > player.HolyShield) GiveShield(player, player, shield, Ticks(FeastShieldSeconds), 0, -1);
            }
        }

        // A berserker's kill: 피의 갈증's and 학살's health, 학살's cooldowns, 피의 축제's rage.
        void BerserkerKill(Player player)
        {
            if (!IsBerserker(player) || player.IsDead) return;
            float max = player.Stats.MaxHealth;
            if (BuffOn(player, SkillRuleNames.Bloodthirst) >= 0) LeechHeal(player, max * ThirstKillShare);
            var slaughter = KnownRule(player, SkillRuleNames.Slaughter);
            if (slaughter == null) return;
            CuePassive(player, slaughter);
            player.ShortenCooldowns(Ticks(SlaughterSeconds));
            LeechHeal(player, max * SlaughterShare * (1 + FrenzyRankShare * (player.RankOf(slaughter) - 1)));
            if (player.Forked(slaughter, SkillForkRules.BloodFestival))
                player.MechanicValue = Math.Min(ClassMechanics.RageMax, player.MechanicValue + FestivalRage);
        }

        // A blow on a berserker (HurtPlayer, after the priest's care): 냉정한 분노 takes less, 고통 무시 puts off a share.
        int BerserkerTaken(Player player, int amount)
        {
            if (!IsBerserker(player) || amount <= 0) return amount;
            var state = player.Berserk;
            state.Idle = 0;
            var frenzy = KnownRule(player, SkillRuleNames.BerserkFrenzy);
            if (frenzy != null && player.Forked(frenzy, SkillForkRules.ColdFury))
            {
                float lost = 1 - player.Health / Math.Max(1, player.Stats.MaxHealth);
                int steps = Math.Clamp((int)(lost * 10 + 1e-4f), 0, 10);
                amount = Math.Max(1, (int)MathF.Round(amount * (1 - ColdFuryLess * steps)));
            }
            int ignore = BuffOn(player, SkillRuleNames.IgnorePain);
            if (ignore < 0) return amount;
            float share = player.Forked(player.Skills[ignore], SkillForkRules.DeepIgnore) ? DeepIgnoreShare : IgnoreShare;
            int put = (int)MathF.Round(amount * share);
            if (put <= 0) return amount;
            state.Pain += put;
            state.PainBeats = Math.Max(1, (int)MathF.Round(PainSeconds / PainBeatSeconds));
            if (state.PainBeatTicks <= 0) state.PainBeatTicks = Ticks(PainBeatSeconds);
            return amount - put;
        }

        // A deadly blow on a berserker (HurtPlayer): 피의 광란 keeps them at 1; 최후의 저항 (on, or 저절로 ready in a
        // slot) stands them once at 1, guarded. True when they stand.
        bool BerserkerHoldOn(Player player)
        {
            if (!player.IsDead || !IsBerserker(player)) return false;
            var state = player.Berserk;
            if (state.FrenzyTicks > 0)
            {
                player.Health = 1;
                return true;
            }
            int slot = BuffOn(player, SkillRuleNames.LastStand);
            bool auto = false;
            if (slot < 0)
            {
                for (int s = 0; s < player.Skills.Count && slot < 0; s++)
                    if (player.Skills[s].Rule == SkillRuleNames.LastStand && player.CooldownTicks(s) == 0 && player.Forked(player.Skills[s], SkillForkRules.AutoStand))
                        slot = s;
                auto = slot >= 0;
            }
            if (slot < 0) return false;
            var skill = player.Skills[slot];
            player.Health = 1;
            player.GuardTicks = Math.Max(player.GuardTicks, Ticks(StandGuardSeconds));
            if (auto)
            {
                player.SetCooldown(slot, Ticks(AutoStandSeconds));
                _events.Add(new SimEvent(SimEventType.SkillUsed, player.Id, target: skill.Index + 1, amount: slot, direction: player.Facing));
            }
            else player.EndBuff(slot);
            if (player.Forked(skill, SkillForkRules.Undying)) state.UndyingTicks = Ticks(UndyingSeconds);
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
            return true;
        }

        // Once a tick: the rage falling out of a fight, 회오리's beats, the harm put off coming in, the bleeds and the rifts.
        void UpdateBerserker()
        {
            foreach (var player in _players)
            {
                if (!IsBerserker(player))
                {
                    if (player.Berserk.FrenzyTicks > 0 || player.Berserk.Pain > 0) player.Berserk.Clear();
                    continue;
                }
                if (player.IsDead) continue;
                var state = player.Berserk;
                if (++state.Idle >= Ticks(RageIdleSeconds) && player.MechanicValue > 0)
                {
                    int every = Math.Max(1, Ticks(1 / RageFallPerSecond));
                    if ((state.Idle - Ticks(RageIdleSeconds)) % every == 0) player.MechanicValue--;
                }
                if (state.FrenzyTicks > 0) state.FrenzyTicks--;
                if (state.UndyingTicks > 0) state.UndyingTicks--;
                if (state.ExecuteTicks > 0) state.ExecuteTicks--;
                if (state.LeapTicks > 0 && --state.LeapTicks == 0 && state.LeapSlot >= 0 && state.LeapSlot < player.Skills.Count)
                {
                    player.StartCooldown(state.LeapSlot);
                    state.LeapSlot = -1;
                }
                DeathsDoor(player);
                Whirl(player);
                TakePain(player);
                if (state.IgnoreTicks > 0 && --state.IgnoreTicks == 0) Repay(player);
            }
            if (_sunders.Count > 0)
                foreach (var id in _sunders.Keys.ToList())
                {
                    var sunder = _sunders[id];
                    if (--sunder.Ticks <= 0) _sunders.Remove(id);
                    else _sunders[id] = sunder;
                }
            UpdateBleeds();
            UpdateRifts();
        }

        // 죽음 앞에서: faster while low.
        void DeathsDoor(Player player)
        {
            var frenzy = KnownRule(player, SkillRuleNames.BerserkFrenzy);
            if (frenzy == null || !player.Forked(frenzy, SkillForkRules.DeathsDoor)) return;
            if (player.Health >= player.Stats.MaxHealth * DeathsDoorHealth) return;
            var grace = player.Graces.FirstOrDefault(g => g.Key == "deaths_door");
            if (grace != null) grace.TicksLeft = Ticks(0.5f);
            else Bless(player, "deaths_door", new[] { new Modifier(StatType.AttackSpeed, ModifierKind.Increased, DeathsDoorSpeed) }, Ticks(0.5f), 1);
        }

        void Whirl(Player player)
        {
            var state = player.Berserk;
            if (state.WhirlTicks <= 0) return;
            int slot = state.WhirlSlot;
            if (slot < 0 || slot >= player.Skills.Count || player.Skills[slot].Rule != SkillRuleNames.BerserkWhirl)
            {
                state.WhirlTicks = 0;
                return;
            }
            var skill = player.Skills[slot];
            state.WhirlTicks--;
            if (++state.WhirlBeat >= Ticks(WhirlBeatSeconds))
            {
                state.WhirlBeat = 0;
                // The sheet's damage is the whole of the base time's beats; a longer whirl (피바람) strikes more of them.
                float beats = Math.Max(1, skill.Duration / WhirlBeatSeconds);
                float damage = RollSkill(player, skill, out bool critical) / beats;
                // Beats do not throw them away, or the second would find no one.
                HitArea(player, player.Position, player.RadiusOf(skill), damage, critical, slot + 1, player.ContextFor(skill), knockback: false);
            }
            if (state.WhirlTicks == 0 && player.Forked(skill, SkillForkRules.BladeFinale))
            {
                float damage = RollSkill(player, skill, out bool critical) * FinaleShare;
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
                HitArea(player, player.Position, FinaleReach, damage, critical, slot + 1, player.ContextFor(skill));
            }
        }

        void TakePain(Player player)
        {
            var state = player.Berserk;
            if (state.Pain <= 0 || state.PainBeats <= 0) return;
            if (--state.PainBeatTicks > 0) return;
            state.PainBeatTicks = Ticks(PainBeatSeconds);
            float beat = state.Pain / state.PainBeats;
            state.Pain -= beat;
            state.PainBeats--;
            if (state.PainBeats == 0) state.Pain = 0;
            if (beat >= 0.5f) HurtPlayer(player, 0, beat, armor: false, dodge: false, kind: "pain");
        }

        // 되갚기: when 고통 무시 ends, what is still put off strikes around instead of coming in.
        void Repay(Player player)
        {
            var state = player.Berserk;
            int slot = state.IgnoreSlot;
            state.IgnoreSlot = -1;
            if (slot < 0 || slot >= player.Skills.Count || state.Pain <= 0) return;
            var skill = player.Skills[slot];
            if (skill.Rule != SkillRuleNames.IgnorePain || !player.Forked(skill, SkillForkRules.Repay)) return;
            float damage = state.Pain;
            state.Pain = 0;
            state.PainBeats = 0;
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
            HitArea(player, player.Position, RepayReach, damage, false, slot + 1, SkillTag.Melee);
        }

        void UpdateBleeds()
        {
            for (int i = _bleeds.Count - 1; i >= 0; i--)
            {
                var bleed = _bleeds[i];
                if (--bleed.BeatTicks > 0) continue;
                bleed.BeatTicks = Ticks(BleedBeatSeconds);
                bleed.BeatsLeft--;
                var owner = FindPlayer(bleed.OwnerId);
                var enemy = _enemies.FirstOrDefault(e => e.Id == bleed.TargetId);
                var boss = enemy == null ? _bosses.FirstOrDefault(b => b.Id == bleed.TargetId) : null;
                if (owner != null && enemy != null && !enemy.IsDead)
                    HitEnemy(owner, enemy, bleed.PerBeat, false, enemy.Position, SkillTag.None, bleed.Cause, knockback: false, thorns: true);
                else if (owner != null && boss != null && !boss.IsDead)
                    HitBoss(owner, boss, bleed.PerBeat, false, SkillTag.None, bleed.Cause, thorns: true);
                else bleed.BeatsLeft = 0;
                if (bleed.BeatsLeft <= 0) _bleeds.RemoveAt(i);
            }
        }

        void UpdateRifts()
        {
            for (int i = _rifts.Count - 1; i >= 0; i--)
            {
                var rift = _rifts[i];
                if (--rift.TicksLeft > 0) continue;
                _rifts.RemoveAt(i);
                var owner = FindPlayer(rift.OwnerId);
                if (owner == null || owner.IsDead) continue;
                for (int k = 1; k <= 4; k++)
                    _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: rift.Cause - 1, position: rift.Start + (rift.End - rift.Start) * (k / 4f)));
                StrikeLine(owner, rift.Start, rift.End, rift.HalfWidth, rift.Damage, rift.Critical, rift.Cause, rift.Tags, 0);
            }
        }

        // A fallen berserker loses what was running.
        static void ClearBerserk(Player player) => player.Berserk.Clear();
    }
}
