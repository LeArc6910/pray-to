using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // A player's time (World.Chrono.cs): the host's alone, never saved and never sent. Every player keeps it (rewinds,
    // foresight and haste fall on allies of any class); only a chronomancer's sand is sent (the mechanic).
    public sealed class ChronoState
    {
        // What the player was a moment ago: one every MemoryGapSeconds, the last MemorySeconds of them, oldest first.
        internal readonly Queue<Moment> Memory = new Queue<Moment>();
        // The sand gathering to the next whole point (a chronomancer's).
        internal float Sand;
        // Set to half the sand once alive; cleared on falling so rising sets it again.
        internal bool Primed;
        // Sand from striking this tick so far (SandStrikeMost at most).
        internal int StruckSand;
        // 잔상: ticks left and the share of each blow it strikes again.
        internal int AfterimageTicks;
        internal float AfterimageShare;
        // 예지: ticks left and blows left to pass through.
        internal int ForeseenTicks;
        internal int Foreseen;

        internal struct Moment
        {
            internal long Tick;
            internal float Health;
            internal float Mana;
            internal Vec2 Position;
            internal bool InBossGround;
        }

        internal void Clear()
        {
            Memory.Clear();
            Sand = 0;
            Primed = false;
            StruckSand = 0;
            AfterimageTicks = 0;
            AfterimageShare = 0;
            ForeseenTicks = 0;
            Foreseen = 0;
        }
    }

    // The chronomancer (Docs/ClassW2/chronomancer.md): cooldowns shortened, players put back as they were a few seconds
    // ago, a blow seen coming, and monsters slowed or stopped. Rewinding touches only players' health, mana, place and
    // afflictions; bosses are only slowed and held once. Everything counts host ticks, so the host, its guests and the
    // tests see the same.
    public sealed partial class World
    {
        public const string ChronomancerId = "chronomancer";
        public const float MemoryGapSeconds = 0.5f;
        public const float MemorySeconds = 10f;
        public const float SandPerSecond = 3f;
        public const int SandPerStrike = 2;
        public const int SandStrikeMost = 6;
        public const int SandStart = 50;
        public const float HourglassFill = 1.5f;
        public const float HourglassCost = 0.8f;
        // Monsters slowed by time skip this many of each ChillCycle ticks (2 of 5: 40% slower, 3 of 5: 60%).
        public const int TimeSlowSkip = 2;
        public const int AgingSkip = 3;
        public const float BoltBossShare = 0.2f;
        public const float FieldBossShare = 0.3f;
        public const float StasisBossShare = 0.5f;
        public const float StasisHoldSeconds = 1f;
        public const float TimeStopBossShare = 0.6f;
        public const float TimeStopHoldSeconds = 2f;
        public const float AgingBossSeconds = 4f;
        public const float StickyTimeShare = 0.15f;
        public const float WitherShare = 0.2f;
        public const float HasteSeconds = 3f;
        public const float WideHasteSeconds = 2f;
        public const float DeepHasteSeconds = 5f;
        public const float WideReach = 5f;
        public const float RewindReach = 8f;
        public const float StayRewindShare = 0.1f;
        public const float AfterimageShare = 0.4f;
        public const float TwinImageShare = 0.7f;
        public const float LeapCutSeconds = 4f;
        public const float FarLeapRange = 8f;
        public const float LeapSlowRadius = 3f;
        public const float LeapSlowSeconds = 2f;
        public const float WideAgingRadius = 3f;
        public const float RegressionCutSeconds = 5f;
        const float FieldLingerSeconds = 0.5f;

        // Monsters slowed by time, by id (ticks left, ticks of ChillCycle skipped); and enemies, bosses too, that take
        // more a while (끈적한 시간, 시듦).
        readonly Dictionary<int, (int Ticks, int Skip)> _timeSlows = new Dictionary<int, (int, int)>();
        readonly Dictionary<int, (int Ticks, float Share)> _timeTaken = new Dictionary<int, (int, float)>();
        // 감속장 and 가속장 on the ground.
        readonly List<TimeField> _timeFields = new List<TimeField>();
        // Set while an afterimage strikes, so its blow does not call another.
        bool _imaging;

        sealed class TimeField
        {
            internal int Owner;
            internal bool Haste;
            internal Vec2 Centre;
            internal float Radius;
            internal int Ticks;
            internal bool Follow;
            internal bool Sticky;
            internal readonly HashSet<int> BossesSlowed = new HashSet<int>();
        }

        // The time fields now (the playtest's report and the screen's).
        internal int TimeFields => _timeFields.Count;
        // The monsters slowed or stopped by time now (the playtest's report).
        internal int TimeSlowed => _timeSlows.Count;

        static bool IsChrono(Player player) => player?.Mechanic?.Id == ClassMechanics.Sand;

        static bool HasHourglass(Player player) =>
            player.Classes.Any(c => c.Skills.Any(s => s.Rule == SkillRuleNames.Hourglass && player.Knows(s)));

        // The sand a skill spends (0 for one that spends none).
        static int SandCost(Player player, string rule)
        {
            int cost = rule switch
            {
                SkillRuleNames.Haste => 25,
                SkillRuleNames.Rewind => 35,
                SkillRuleNames.TimeLeap => 15,
                SkillRuleNames.Premonition => 20,
                SkillRuleNames.HasteField => 30,
                _ => 0,
            };
            return cost > 0 && HasHourglass(player) ? (int)MathF.Round(cost * HourglassCost) : cost;
        }

        bool CanUseChrono(Player player, SkillDefinition skill) =>
            skill.Class?.Id != ChronomancerId || !IsChrono(player) || player.MechanicValue >= SandCost(player, skill.Rule);

        // How many ticks of ChillCycle the monster skips from time (0 for none).
        int TimeSkip(int id) => _timeSlows.TryGetValue(id, out var slow) ? slow.Skip : 0;

        // How much more the target takes from 끈적한 시간 and 시듦.
        float TimeTaken(int id) => _timeTaken.TryGetValue(id, out var taken) ? 1 + taken.Share : 1;

        void SlowByTime(int id, int ticks, int skip)
        {
            if (ticks <= 0) return;
            _timeSlows[id] = _timeSlows.TryGetValue(id, out var slow)
                ? (Math.Max(slow.Ticks, ticks), Math.Max(slow.Skip, skip))
                : (ticks, skip);
        }

        void TakeMore(int id, int ticks, float share)
        {
            if (ticks <= 0) return;
            _timeTaken[id] = _timeTaken.TryGetValue(id, out var taken) ? (Math.Max(taken.Ticks, ticks), Math.Max(taken.Share, share)) : (ticks, share);
        }

        // What a chronomancer's skill does (Perform calls it); false for one it leaves to the usual (시간 화살's shot).
        bool PerformChrono(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            if (skill.Class?.Id != ChronomancerId) return false;
            int sand = SandCost(player, skill.Rule);
            switch (skill.Rule)
            {
                case SkillRuleNames.Haste: Haste(player, skill, aim); break;
                case SkillRuleNames.Rewind: Rewind(player, skill, aim); break;
                case SkillRuleNames.SlowField: RaiseTimeField(player, skill, slot, aim, false); break;
                case SkillRuleNames.Afterimage: Afterimage(player, skill, slot); break;
                case SkillRuleNames.Stasis: Stasis(player, skill, slot); break;
                case SkillRuleNames.TimeLeap: TimeLeap(player, skill, slot, aim); break;
                case SkillRuleNames.Premonition: Premonition(player, skill, aim); break;
                case SkillRuleNames.Aging: Aging(player, skill, slot, aim); break;
                case SkillRuleNames.HasteField: RaiseTimeField(player, skill, slot, aim, true); break;
                case SkillRuleNames.TimeStop: TimeStop(player, skill); break;
                case SkillRuleNames.Regression: Regression(player, skill); break;
                default: return false;
            }
            SpendPoints(player, ClassMechanics.Sand, sand);
            return true;
        }

        void Haste(Player player, SkillDefinition skill, Vec2 aim)
        {
            if (player.Forked(skill, SkillForkRules.WideHaste))
            {
                foreach (var ally in AlliesAround(player, player.Position, WideReach)) Hasten(player, ally, WideHasteSeconds);
                return;
            }
            Hasten(player, AllyNear(player, aim, skill.Range), player.Forked(skill, SkillForkRules.DeepHaste) ? DeepHasteSeconds : HasteSeconds);
        }

        void Hasten(Player caster, Player ally, float seconds)
        {
            ally.ShortenCooldowns(Ticks(seconds));
            _events.Add(new SimEvent(SimEventType.Burst, caster.Id, amount: -1, position: ally.Position));
        }

        // The moment the player was in ticks ago (the oldest kept, if not so long), or null with none kept.
        ChronoState.Moment? Recall(Player player, int ticks)
        {
            long at = Tick - ticks;
            ChronoState.Moment? found = null;
            foreach (var moment in player.Chrono.Memory)
            {
                found ??= moment;
                if (moment.Tick <= at) found = moment;
                else break;
            }
            return found;
        }

        // Puts the player's health (and mana) back to the higher of now and then; never lower.
        void Restore(Player target, ChronoState.Moment then, bool mana)
        {
            if (then.Health > target.Health) HealPlayer(target, then.Health - target.Health);
            if (mana && then.Mana > target.Mana) target.Mana = Math.Min(target.Stats.MaxMana, then.Mana);
        }

        static void ClearTimeAfflictions(Player target)
        {
            Cleanse(target.Afflictions);
            target.Afflictions.StunTicks = 0;
        }

        void Rewind(Player player, SkillDefinition skill, Vec2 aim)
        {
            var target = AllyNear(player, aim, skill.Range);
            var then = Recall(target, player.DurationFor(skill));
            bool stay = player.Forked(skill, SkillForkRules.StayRewind);
            if (then != null)
            {
                var moment = then.Value;
                Restore(target, moment, false);
                if (!stay && CanRewindTo(target, moment))
                {
                    Pass(ShownKind.TimeTrail, target.Id, target.Position, moment.Position, ticks: Ticks(TrailSeconds));
                    target.Position = moment.Position;
                    target.Corrections++;
                }
            }
            if (stay) PriestHeal(player, target, StayRewindShare);
            ClearTimeAfflictions(target);
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: -1, position: target.Position));
        }

        // Whether the player may be put back where they were: near, standing room, and the same side of a boss's ground.
        bool CanRewindTo(Player player, ChronoState.Moment then) =>
            Vec2.Distance(then.Position, player.Position) <= RewindReach
            && !Collision.Overlaps(Map, then.Position, PlayerRadius, passable: DoorsFor(player))
            && then.InBossGround == InBossGround(player.Position);

        void RaiseTimeField(Player player, SkillDefinition skill, int slot, Vec2 aim, bool haste)
        {
            var centre = player.Position;
            if (!haste)
            {
                float reach = skill.Range > 0 ? skill.Range : 8;
                var offset = aim.IsFinite && aim.Length > 1e-3f ? aim : player.Facing * Math.Min(4, reach);
                if (offset.Length > reach) offset = offset.Normalized * reach;
                centre = player.Position + offset;
            }
            _timeFields.RemoveAll(f => f.Owner == player.Id && f.Haste == haste);
            _timeFields.Add(new TimeField
            {
                Owner = player.Id,
                Haste = haste,
                Centre = centre,
                Radius = player.RadiusOf(skill),
                Ticks = player.DurationFor(skill),
                Follow = haste && player.Forked(skill, SkillForkRules.FollowField),
                Sticky = !haste && player.Forked(skill, SkillForkRules.StickyTime),
            });
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: centre));
        }

        void Afterimage(Player player, SkillDefinition skill, int slot)
        {
            player.Chrono.AfterimageTicks = player.DurationFor(skill);
            player.Chrono.AfterimageShare = player.Forked(skill, SkillForkRules.TwinImage) ? TwinImageShare : AfterimageShare;
            if (slot >= 0 && slot < player.Skills.Count) player.StartBuff(slot);
        }

        void Stasis(Player player, SkillDefinition skill, int slot)
        {
            int ticks = player.DurationFor(skill);
            float radius = player.RadiusOf(skill);
            StopAround(player.Position, radius, ticks);
            foreach (var boss in _bosses)
                if (!boss.IsDead && Vec2.Distance(boss.Meet(player.Position), player.Position) <= radius + boss.Definition.Radius)
                {
                    SlowBoss(boss, StasisBossShare, ticks / (float)TicksPerSecond);
                    HoldBoss(boss, StasisHoldSeconds);
                }
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
        }

        // Monsters within the radius stand still for so many ticks (a stun: blows do not wake them).
        void StopAround(Vec2 centre, float radius, int ticks)
        {
            foreach (var enemy in _enemies)
            {
                if (enemy.IsDead || enemy.Away || Vec2.Distance(enemy.Position, centre) > radius + enemy.Definition.Radius) continue;
                enemy.Afflictions.StunTicks = Math.Max(enemy.Afflictions.StunTicks, ticks);
                SlowByTime(enemy.Id, ticks, ChillCycle);
            }
        }

        void TimeLeap(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            if (aim.IsFinite && aim.LengthSquared > 1e-6f) player.Facing = aim.Normalized;
            var start = player.Position;
            float range = player.Forked(skill, SkillForkRules.FarLeap) ? FarLeapRange : skill.Range;
            var doors = DoorsFor(player);
            for (float gone = 0; gone < range; gone += DashStep)
            {
                var next = Collision.Move(Map, player.Position, PlayerRadius, player.Facing * Math.Min(DashStep, range - gone), passable: doors);
                if (Vec2.Distance(next, player.Position) < 1e-4f) break;
                player.Position = next;
            }
            if (Vec2.Distance(start, player.Position) > 1e-4f)
            {
                player.Corrections++;
                Pass(ShownKind.TimeTrail, player.Id, start, player.Position, ticks: Ticks(TrailSeconds));
            }
            int longest = -1;
            for (int s = 0; s < player.Skills.Count; s++)
                if (s != slot && player.CooldownTicks(s) > 0 && (longest < 0 || player.CooldownTicks(s) > player.CooldownTicks(longest))) longest = s;
            if (longest >= 0) player.SetCooldown(longest, player.CooldownTicks(longest) - Ticks(LeapCutSeconds));
            if (player.Forked(skill, SkillForkRules.LeapSlow))
                foreach (var enemy in _enemies)
                    if (!enemy.IsDead && !enemy.Away && Vec2.Distance(enemy.Position, start) <= LeapSlowRadius + enemy.Definition.Radius)
                        SlowByTime(enemy.Id, Ticks(LeapSlowSeconds), TimeSlowSkip);
            foreach (var at in new[] { start, player.Position })
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: at));
        }

        void Premonition(Player player, SkillDefinition skill, Vec2 aim)
        {
            int ticks = player.DurationFor(skill);
            int blows = player.Forked(skill, SkillForkRules.TwiceSeen) ? 2 : 1;
            var allies = player.Forked(skill, SkillForkRules.WideForesight)
                ? AlliesAround(player, player.Position, WideReach)
                : new[] { AllyNear(player, aim, skill.Range) };
            foreach (var ally in allies)
            {
                ally.Chrono.ForeseenTicks = ticks;
                ally.Chrono.Foreseen = Math.Max(ally.Chrono.Foreseen, blows);
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: -1, position: ally.Position));
            }
        }

        // 예지: the blow passes through, told as a dodge (World.Dodges calls it).
        bool Foresees(Player player, int source)
        {
            var chrono = player.Chrono;
            if (chrono.ForeseenTicks <= 0 || chrono.Foreseen <= 0) return false;
            if (--chrono.Foreseen == 0) chrono.ForeseenTicks = 0;
            _events.Add(new SimEvent(SimEventType.Dodged, source, player.Id));
            return true;
        }

        void Aging(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            float damage = RollSkill(player, skill, out bool critical);
            float range = skill.Range;
            var spot = player.Position + (aim.IsFinite && aim.Length > 1f ? aim : player.Facing * Math.Min(4, range));
            var first = Targets(player.Position).Where(t => t.Id != 0 && Vec2.Distance(t.Position, player.Position) <= range + t.Radius)
                .OrderBy(t => Vec2.Distance(t.Position, spot)).ThenBy(t => t.Id).FirstOrDefault();
            if (first.Id == 0) return;
            var struck = player.Forked(skill, SkillForkRules.WideAging)
                ? Targets(first.Position).Where(t => t.Id != 0 && Vec2.Distance(t.Position, first.Position) <= WideAgingRadius + t.Radius).ToList()
                : Targets(player.Position).Where(t => t.Id == first.Id).ToList();
            int ticks = player.DurationFor(skill);
            bool wither = player.Forked(skill, SkillForkRules.Wither);
            foreach (var target in struck)
            {
                if (wither) TakeMore(target.Id, ticks, WitherShare);
                var boss = _bosses.FirstOrDefault(b => b.Id == target.Id);
                if (boss != null) SlowBoss(boss, FieldBossShare, AgingBossSeconds);
                else SlowByTime(target.Id, ticks, AgingSkip);
                StrikeTarget(player, target.Id, damage, critical, skill.Tags, slot + 1);
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: target.Position));
            }
        }

        void TimeStop(Player player, SkillDefinition skill)
        {
            int ticks = player.DurationFor(skill);
            float radius = player.RadiusOf(skill);
            StopAround(player.Position, radius, ticks);
            Pass(ShownKind.TimeStop, player.Id, player.Position, radius: radius, ticks: ticks);
            foreach (var boss in _bosses)
                if (!boss.IsDead && Vec2.Distance(boss.Meet(player.Position), player.Position) <= radius + boss.Definition.Radius)
                {
                    SlowBoss(boss, TimeStopBossShare, ticks / (float)TicksPerSecond);
                    HoldBoss(boss, TimeStopHoldSeconds);
                }
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: ClassRules.UltimateSlot, position: player.Position));
        }

        void Regression(Player player, SkillDefinition skill)
        {
            int cut = Ticks(RegressionCutSeconds + Math.Max(0, player.RankOf(skill) - 1));
            foreach (var ally in _players.Where(p => !p.IsDead))
            {
                var then = Recall(ally, Ticks(MemorySeconds));
                if (then != null) Restore(ally, then.Value, true);
                ClearTimeAfflictions(ally);
                ally.ShortenCooldowns(cut);
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: ClassRules.UltimateSlot, position: ally.Position));
            }
        }

        // A chronomancer's blow (HitEnemy and HitBoss call it): sand for skills that strike, 시간 화살's slow, and 잔상's
        // second blow. damage is what the blow was given before anything grew it.
        void ChronoStruck(Player player, Enemy enemy, Boss boss, float damage, bool critical, SkillTag tags, int cause)
        {
            if (player == null || player.IsDead) return;
            if (IsChrono(player) && cause > 0 && player.Chrono.StruckSand < SandStrikeMost)
            {
                int gain = Math.Min(SandPerStrike, SandStrikeMost - player.Chrono.StruckSand);
                player.Chrono.StruckSand += gain;
                player.MechanicValue = Math.Min(ClassMechanics.SandMax, player.MechanicValue + gain);
            }
            var skill = cause > 0 && cause <= player.Skills.Count ? player.Skills[cause - 1] : null;
            if (skill?.Rule == SkillRuleNames.TimeBolt && !_imaging)
            {
                int ticks = player.DurationFor(skill);
                if (enemy != null && !enemy.IsDead) SlowByTime(enemy.Id, ticks, TimeSlowSkip);
                if (boss != null) SlowBoss(boss, BoltBossShare, ticks / (float)TicksPerSecond);
            }
            if (player.Chrono.AfterimageTicks <= 0 || _imaging || damage <= 0) return;
            _imaging = true;
            float echo = damage * player.Chrono.AfterimageShare;
            if (enemy != null && !enemy.IsDead) HitEnemy(player, enemy, echo, critical, enemy.Position, tags, cause, knockback: false, chained: true);
            if (boss != null && !boss.IsDead) HitBoss(player, boss, echo, critical, tags, cause);
            _imaging = false;
        }

        // Once a tick: memories, sand, the fields, the slows and the marks running out.
        void UpdateChrono()
        {
            bool remember = _players.Any(IsChrono) && Tick % Ticks(MemoryGapSeconds) == 0;
            int kept = (int)MathF.Round(MemorySeconds / MemoryGapSeconds);
            foreach (var player in _players)
            {
                var chrono = player.Chrono;
                chrono.StruckSand = 0;
                if (chrono.AfterimageTicks > 0) chrono.AfterimageTicks--;
                if (chrono.ForeseenTicks > 0 && --chrono.ForeseenTicks == 0) chrono.Foreseen = 0;
                if (player.IsDead)
                {
                    chrono.Memory.Clear();
                    chrono.Primed = false;
                    continue;
                }
                if (remember)
                {
                    chrono.Memory.Enqueue(new ChronoState.Moment
                    {
                        Tick = Tick,
                        Health = player.Health,
                        Mana = player.Mana,
                        Position = player.Position,
                        InBossGround = InBossGround(player.Position),
                    });
                    while (chrono.Memory.Count > kept + 1) chrono.Memory.Dequeue();
                }
                if (!IsChrono(player)) continue;
                if (!chrono.Primed)
                {
                    chrono.Primed = true;
                    player.MechanicValue = SandStart;
                    chrono.Sand = 0;
                }
                chrono.Sand += SandPerSecond * (HasHourglass(player) ? HourglassFill : 1) / TicksPerSecond;
                if (chrono.Sand >= 1)
                {
                    int whole = (int)chrono.Sand;
                    chrono.Sand -= whole;
                    player.MechanicValue = Math.Min(ClassMechanics.SandMax, player.MechanicValue + whole);
                }
            }
            if (_timeFields.Count > 0) UpdateTimeFields();
            if (_timeSlows.Count > 0)
                foreach (int id in _timeSlows.Keys.ToList())
                {
                    var slow = _timeSlows[id];
                    var enemy = FindEnemy(id);
                    if (--slow.Ticks <= 0 || enemy == null || enemy.IsDead) _timeSlows.Remove(id);
                    else _timeSlows[id] = slow;
                }
            if (_timeTaken.Count > 0) CountDown(_timeTaken);
        }

        void UpdateTimeFields()
        {
            // 1.5 times as fast: one more tick off every other tick.
            bool extra = Tick % 2 == 0;
            foreach (var field in _timeFields)
            {
                var owner = FindPlayer(field.Owner);
                if (field.Follow && owner != null && !owner.IsDead) field.Centre = owner.Position;
                if (field.Haste)
                {
                    if (!extra || owner == null) continue;
                    foreach (var ally in _players)
                        if (!ally.IsDead && Vec2.Distance(ally.Position, field.Centre) <= field.Radius + PlayerRadius) ally.ShortenCooldowns(1);
                    continue;
                }
                int linger = Ticks(FieldLingerSeconds);
                foreach (var enemy in _enemies)
                {
                    if (enemy.IsDead || enemy.Away || Vec2.Distance(enemy.Position, field.Centre) > field.Radius + enemy.Definition.Radius) continue;
                    SlowByTime(enemy.Id, linger, TimeSlowSkip);
                    if (field.Sticky) TakeMore(enemy.Id, linger, StickyTimeShare);
                }
                foreach (var boss in _bosses)
                {
                    if (boss.IsDead || Vec2.Distance(boss.Meet(field.Centre), field.Centre) > field.Radius + boss.Definition.Radius) continue;
                    if (field.BossesSlowed.Add(boss.Id)) SlowBoss(boss, FieldBossShare, field.Ticks / (float)TicksPerSecond);
                    if (field.Sticky) TakeMore(boss.Id, linger, StickyTimeShare);
                }
            }
            foreach (var field in _timeFields) field.Ticks--;
            _timeFields.RemoveAll(f => f.Ticks <= 0 || FindPlayer(f.Owner) == null);
        }

        void ClearChrono(Player player)
        {
            player.Chrono.Clear();
            _timeFields.RemoveAll(f => f.Owner == player.Id);
        }
    }
}
