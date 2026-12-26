using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // A monk's timers (World.Monk.cs): the host's alone; only the ki is sent (the mechanic).
    public sealed class MonkState
    {
        // 흘려보내기: ticks left, its slot and skill, whether this use has filled ki yet.
        internal int DeflectTicks;
        internal int DeflectSlot = -1;
        internal SkillDefinition DeflectSkill;
        internal bool DeflectFed;
        // 받아넘기기: ticks left, its slot and skill, answers left, whether this use has filled ki yet.
        internal int RedirectTicks;
        internal int RedirectSlot = -1;
        internal SkillDefinition RedirectSkill;
        internal int RedirectLeft;
        internal bool RedirectFed;
        // 연격 자세: ticks left, and the clock to the next ki a basic hit may give.
        internal int FlowTicks;
        internal int FlowClock;
        // 무영보: ticks left, its skill, and for each attacker the ticks until it may be answered again.
        internal int ShadowlessTicks;
        internal SkillDefinition ShadowlessSkill;
        internal readonly Dictionary<int, int> Answered = new Dictionary<int, int>();
        // 백열권: beats left, the beat clock, the skill.
        internal int HundredBeats;
        internal int HundredClock;
        internal SkillDefinition HundredSkill;
        // 잔영 폭발: afterimages waiting to burst (where, ticks left, the damage, its critical, the slot).
        internal readonly List<Afterimage> Afterimages = new List<Afterimage>();

        internal sealed class Afterimage
        {
            internal Vec2 At;
            internal int Ticks;
            internal float Damage;
            internal bool Critical;
            internal int Slot;
        }

        internal void Clear()
        {
            DeflectTicks = 0;
            DeflectSlot = -1;
            DeflectSkill = null;
            DeflectFed = false;
            RedirectTicks = 0;
            RedirectSlot = -1;
            RedirectSkill = null;
            RedirectLeft = 0;
            RedirectFed = false;
            FlowTicks = 0;
            FlowClock = 0;
            ShadowlessTicks = 0;
            ShadowlessSkill = null;
            Answered.Clear();
            HundredBeats = 0;
            HundredClock = 0;
            HundredSkill = null;
            Afterimages.Clear();
        }
    }

    // The monk (Docs/ClassW2/monk.md): evading blows fills ki (ClassMechanics.Ki, 0 to 10). 흘려보내기, 받아넘기기 and
    // 무영보 are evading stances that use the roll's path (World.Dodges): a monster's or boss's blow, shot or wave
    // passes through, a pool, burn or fall does not. 붕권, 기공파 and 기 폭발 spend ki for harder blows; 도발의 손짓 spends
    // it to taunt longer. Every skill goes out with no ki at all.
    public sealed partial class World
    {
        public const int DeflectGain = 2;
        public const int RedirectGain = 2;
        public const int RollGain = 1;
        public const int FlurryGain = 1;
        const int GatherGain = 2;
        const int KiBodyGain = 2;
        const float FlurryArc = 100f;
        const float CollapseArc = 60f;
        const float HundredArc = 100f;
        public const int CollapseKi = 5;
        public const float CollapseShare = 0.4f;
        const float DeepKiShare = 0.6f;
        const float StompReach = 1.5f;
        public const int WaveKi = 5;
        public const float WaveShare = 0.3f;
        const float WaveWidth = 1.2f;
        const float KiWavePush = 2f;
        public const float BurstShare = 0.6f;
        const int ReturningKiMost = 3;
        public const int BeckonKi = 3;
        const float MountainStunSeconds = 1f;
        const float HeavyReturnShare = 350f / 200f;
        const float FlowKiSeconds = 0.4f;
        const float AnswerSeconds = 0.3f;
        const float HundredBeatSeconds = 0.1f;
        const float AfterimageBurstRadius = 2f;
        static readonly IReadOnlyList<Modifier> FirmBodyArmor = KnightModifiers("Armor+40%");
        static readonly IReadOnlyList<Modifier> FlowingBodySpeed = KnightModifiers("MoveSpeed+20%");

        static bool IsMonk(Player player) => player?.Mechanic?.Id == ClassMechanics.Ki;

        void AddKi(Player player, int points)
        {
            if (!IsMonk(player) || player.IsDead || points <= 0) return;
            player.MechanicValue = Math.Min(ClassMechanics.KiMax, player.MechanicValue + points);
            player.MechanicIdle = 0;
        }

        // Takes up to most points of ki; how many were taken.
        static int SpendKi(Player player, int most)
        {
            int spent = Math.Min(most, player.MechanicValue);
            player.MechanicValue -= spent;
            return spent;
        }

        // What a monk's skill does (Perform calls it); false for one it leaves to the usual.
        bool PerformMonk(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            if (skill.Class?.Id != "monk" || skill.Rule.Length == 0) return false;
            var state = player.Monk;
            switch (skill.Rule)
            {
                case SkillRuleNames.FlurryFist: FlurryFist(player, skill, slot); return true;
                case SkillRuleNames.Deflect:
                    if (slot < player.Skills.Count) player.StartBuff(slot);
                    state.DeflectTicks = player.DurationFor(skill);
                    state.DeflectSlot = slot;
                    state.DeflectSkill = skill;
                    state.DeflectFed = false;
                    _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
                    return true;
                case SkillRuleNames.Beckon: Beckon(player, skill, slot); return true;
                case SkillRuleNames.AfterimageStep: AfterimageStep(player, skill, slot); return true;
                case SkillRuleNames.Redirect:
                    if (slot < player.Skills.Count) player.StartBuff(slot);
                    state.RedirectTicks = player.DurationFor(skill);
                    state.RedirectSlot = slot;
                    state.RedirectSkill = skill;
                    state.RedirectLeft = Math.Max(1, player.CountOf(skill));
                    state.RedirectFed = false;
                    _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
                    return true;
                case SkillRuleNames.IronMountain: IronMountain(player, skill, slot); return true;
                case SkillRuleNames.WhirlwindKick:
                    for (int i = 0, count = Math.Max(1, player.CountOf(skill)); i < count; i++)
                    {
                        float damage = RollSkill(player, skill, out bool critical);
                        StrikeArc(player, player.RadiusOf(skill), 360, damage, critical, slot + 1, player.ContextFor(skill));
                    }
                    return true;
                case SkillRuleNames.CollapseFist: CollapseFist(player, skill, slot); return true;
                case SkillRuleNames.KiWave: KiWave(player, skill, slot); return true;
                case SkillRuleNames.FlowStance:
                    if (slot < player.Skills.Count) player.StartBuff(slot);
                    state.FlowTicks = player.DurationFor(skill);
                    state.FlowClock = 0;
                    if (player.Forked(skill, SkillForkRules.FlowingBody)) Bless(player, SkillForkRules.FlowingBody, FlowingBodySpeed, state.FlowTicks, 1);
                    return true;
                case SkillRuleNames.KiBurst: KiBurst(player, skill, slot); return true;
                case SkillRuleNames.HundredFists:
                    state.HundredSkill = skill;
                    state.HundredBeats = Math.Max(1, player.DurationFor(skill) / Ticks(HundredBeatSeconds));
                    state.HundredClock = 0;
                    return true;
                case SkillRuleNames.ShadowlessStep:
                    state.ShadowlessSkill = skill;
                    state.ShadowlessTicks = player.DurationFor(skill);
                    state.Answered.Clear();
                    // Bosses too, the whole while: the monk's ultimate is to take everything on.
                    MonkTaunt(player, player.RadiusOf(skill), state.ShadowlessTicks, 1f);
                    _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
                    return true;
            }
            return false;
        }

        // Taunts the monsters within reach for ticks, bosses for that share of it.
        void MonkTaunt(Player player, float reach, int ticks, float bosses)
        {
            foreach (var enemy in _enemies)
                if (!enemy.IsDead && !enemy.Away && Vec2.Distance(enemy.Position, player.Position) <= reach + enemy.Definition.Radius)
                    Taunt(enemy, player.Id, ticks);
            foreach (var boss in _bosses)
                if (!boss.IsDead && Vec2.Distance(boss.Meet(player.Position), player.Position) <= reach + boss.Definition.Radius)
                    Taunt(boss, player.Id, Math.Max(1, (int)MathF.Round(ticks * bosses)));
        }

        void FlurryFist(Player player, SkillDefinition skill, int slot)
        {
            int count = Math.Max(1, player.CountOf(skill));
            bool landed = false;
            for (int i = 0; i < count; i++)
            {
                float damage = RollSkill(player, skill, out bool critical);
                // Only the last blow pushes, so the others land on the same spot.
                landed |= StrikeArc(player, player.RadiusOf(skill), FlurryArc, damage, critical, slot + 1, player.ContextFor(skill), knockback: i == count - 1).Count > 0;
            }
            if (landed) AddKi(player, player.Forked(skill, SkillForkRules.GatherKi) ? GatherGain : FlurryGain);
        }

        void Beckon(Player player, SkillDefinition skill, int slot)
        {
            int spent = SpendKi(player, BeckonKi);
            int ticks = player.DurationFor(skill) + spent * Ticks(1f);
            MonkTaunt(player, player.RadiusOf(skill), ticks, BossTauntShare);
            if (player.Forked(skill, SkillForkRules.FirmBody)) Bless(player, SkillForkRules.FirmBody, FirmBodyArmor, ticks, 1);
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
        }

        // 잔영 걸음: a blink ahead (as far as the walls let); the monsters near the old spot that were after the monk lose
        // them a while, as the rogue's smoke does.
        void AfterimageStep(Player player, SkillDefinition skill, int slot)
        {
            var start = player.Position;
            player.Position = Collision.Move(Map, player.Position, PlayerRadius, player.Facing * skill.Range, passable: DoorsFor(player));
            if (Vec2.Distance(start, player.Position) > 1e-4f) player.Corrections++;
            int blind = player.DurationFor(skill);
            float reach = player.RadiusOf(skill);
            foreach (var enemy in _enemies)
            {
                if (enemy.IsDead || enemy.TargetId != player.Id || Vec2.Distance(enemy.Position, start) > reach + enemy.Definition.Radius) continue;
                _blinded[enemy.Id] = Math.Max(_blinded.TryGetValue(enemy.Id, out int left) ? left : 0, blind);
                enemy.State = EnemyState.Idle;
                enemy.TargetId = 0;
            }
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: start));
            if (!player.Forked(skill, SkillForkRules.AfterimageBurst)) return;
            float damage = RollSkill(player, skill, out bool critical);
            player.Monk.Afterimages.Add(new MonkState.Afterimage { At = start, Ticks = blind, Damage = damage, Critical = critical, Slot = slot });
        }

        void IronMountain(Player player, SkillDefinition skill, int slot)
        {
            float damage = RollSkill(player, skill, out bool critical);
            var tags = player.ContextFor(skill);
            var hit = new HashSet<int>();
            var doors = DoorsFor(player);
            var start = player.Position;
            bool fall = player.Forked(skill, SkillForkRules.MountainFall);
            for (float gone = 0; gone < skill.Range; gone += DashStep)
            {
                var next = Collision.Move(Map, player.Position, PlayerRadius, player.Facing * Math.Min(DashStep, skill.Range - gone), passable: doors);
                if (Vec2.Distance(next, player.Position) < 1e-4f) break;
                player.Position = next;
                foreach (var enemy in _enemies.ToList())
                {
                    if (enemy.IsDead || enemy.Away || hit.Contains(enemy.Id) || Vec2.Distance(enemy.Position, player.Position) > enemy.Definition.Radius + player.RadiusOf(skill) / 2 + PlayerRadius) continue;
                    hit.Add(enemy.Id);
                    HitEnemy(player, enemy, damage, critical, player.Position - player.Facing, tags, slot + 1);
                    if (fall && !enemy.IsDead) enemy.Afflictions.StunTicks = Math.Max(enemy.Afflictions.StunTicks, Ticks(MountainStunSeconds));
                }
                foreach (var boss in _bosses)
                {
                    if (boss.IsDead || hit.Contains(boss.Id) || Vec2.Distance(boss.Meet(player.Position), player.Position) > boss.Definition.Radius + player.RadiusOf(skill) / 2 + PlayerRadius) continue;
                    hit.Add(boss.Id);
                    HitBoss(player, boss, damage, critical, tags, slot + 1);
                }
            }
            if (Vec2.Distance(start, player.Position) > 1e-4f) player.Corrections++;
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
            if (hit.Count > 0 && player.Forked(skill, SkillForkRules.KiBody)) AddKi(player, KiBodyGain);
        }

        void CollapseFist(Player player, SkillDefinition skill, int slot)
        {
            int spent = SpendKi(player, CollapseKi);
            float share = player.Forked(skill, SkillForkRules.DeepKi) ? DeepKiShare : CollapseShare;
            float damage = RollSkill(player, skill, out bool critical) * (1 + spent * share);
            float reach = player.RadiusOf(skill);
            bool stomp = player.Forked(skill, SkillForkRules.StompStep);
            int stun = player.DurationFor(skill);
            var tags = player.ContextFor(skill);
            foreach (var enemy in _enemies.ToList())
            {
                if (enemy.IsDead || enemy.Away) continue;
                bool ahead = Combat.InArc(player.Position, player.Facing, enemy.Position, enemy.Definition.Radius, reach, CollapseArc);
                bool near = stomp && Vec2.Distance(enemy.Position, player.Position) <= StompReach + enemy.Definition.Radius;
                if (!ahead && !near) continue;
                HitEnemy(player, enemy, damage, critical, player.Position, tags, slot + 1);
                if (!enemy.IsDead) enemy.Afflictions.StunTicks = Math.Max(enemy.Afflictions.StunTicks, stun);
            }
            foreach (var boss in _bosses)
            {
                if (boss.IsDead) continue;
                bool ahead = Combat.InArc(player.Position, player.Facing, boss.Meet(player.Position, player.Facing), boss.Definition.Radius, reach, CollapseArc);
                bool near = stomp && Vec2.Distance(boss.Meet(player.Position), player.Position) <= StompReach + boss.Definition.Radius;
                if (ahead || near) HitBoss(player, boss, damage, critical, tags, slot + 1);
            }
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position + player.Facing * (reach / 2), critical: spent >= CollapseKi));
        }

        // 기공파: a line ahead as far as the walls let it go.
        void KiWave(Player player, SkillDefinition skill, int slot)
        {
            int spent = SpendKi(player, WaveKi);
            float damage = RollSkill(player, skill, out bool critical) * (1 + spent * WaveShare);
            var start = player.Position;
            var end = Collision.Move(Map, start, 0.1f, player.Facing * player.RadiusOf(skill));
            float length = Vec2.Distance(start, end);
            float push = player.Forked(skill, SkillForkRules.PushingWave) ? KiWavePush : 1;
            var tags = player.ContextFor(skill);
            foreach (var enemy in _enemies.ToList())
            {
                if (enemy.IsDead || enemy.Away || !OnLine(start, end, player.Facing, length, enemy.Position, enemy.Definition.Radius + WaveWidth / 2)) continue;
                HitEnemy(player, enemy, damage, critical, start, tags, slot + 1, push: push);
            }
            foreach (var boss in _bosses)
            {
                if (boss.IsDead || !OnLine(start, end, player.Facing, length, boss.MeetLine(start, end), boss.Definition.Radius + WaveWidth / 2)) continue;
                HitBoss(player, boss, damage, critical, tags, slot + 1);
            }
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: start + player.Facing * (length / 2)));
        }

        void KiBurst(Player player, SkillDefinition skill, int slot)
        {
            int spent = SpendKi(player, ClassMechanics.KiMax);
            float damage = RollSkill(player, skill, out bool critical) * (1 + spent * BurstShare);
            var struck = StrikeArc(player, player.RadiusOf(skill), 360, damage, critical, slot + 1, player.ContextFor(skill));
            if (player.Forked(skill, SkillForkRules.ReturningKi)) AddKi(player, Math.Min(ReturningKiMost, struck.Count));
        }

        // A blow of the monk's landed (cause 0 is a basic attack): in 연격 자세 it fills ki, once in a while.
        void MonkStruck(Player player, int cause)
        {
            if (!IsMonk(player) || cause != 0) return;
            var state = player.Monk;
            if (state.FlowTicks <= 0 || state.FlowClock > 0) return;
            state.FlowClock = Ticks(FlowKiSeconds);
            AddKi(player, 1);
        }

        // A blow from source meets the monk (World.Dodges): whether a stance turns it aside. 무영보 answers the striker,
        // 받아넘기기 sends it on to another, 흘려보내기 only fills ki (and with 가벼운 몸 is ready again).
        bool MonkEvades(Player player, int source)
        {
            if (!IsMonk(player)) return false;
            var state = player.Monk;
            bool evaded = false;
            if (state.ShadowlessTicks > 0 && state.ShadowlessSkill != null)
            {
                evaded = true;
                if (source != 0 && !state.Answered.ContainsKey(source))
                {
                    state.Answered[source] = Ticks(AnswerSeconds);
                    if (Answer(player, state.ShadowlessSkill, ClassRules.UltimateSlot, source, 1)) AddKi(player, 1);
                }
            }
            if (state.RedirectTicks > 0 && state.RedirectSkill != null)
            {
                evaded = true;
                if (!state.RedirectFed)
                {
                    state.RedirectFed = true;
                    AddKi(player, RedirectGain);
                }
                if (state.RedirectLeft > 0)
                {
                    state.RedirectLeft--;
                    var skill = state.RedirectSkill;
                    float share = player.Forked(skill, SkillForkRules.HeavyReturn) ? HeavyReturnShare : 1;
                    Answer(player, skill, state.RedirectSlot, OtherNear(player, source, player.RadiusOf(skill)), share);
                }
            }
            if (state.DeflectTicks > 0 && state.DeflectSkill != null)
            {
                evaded = true;
                if (!state.DeflectFed)
                {
                    state.DeflectFed = true;
                    AddKi(player, DeflectGain);
                    if (player.Forked(state.DeflectSkill, SkillForkRules.LightBody) && state.DeflectSlot >= 0 && state.DeflectSlot < player.Skills.Count)
                        player.SetCooldown(state.DeflectSlot, 0);
                }
            }
            if (!evaded) return false;
            Pass(ShownKind.Dodge, player.Id, player.Position, ticks: Ticks(DodgeShownSeconds));
            player.Dodges++;
            _events.Add(new SimEvent(SimEventType.Dodged, source, player.Id));
            return true;
        }

        // A roll's unhurt ticks turned a blow aside (World.Dodges): ki, once a roll.
        void MonkRolled(Player player) => AddKi(player, RollGain);

        // The nearest enemy within reach that is not the striker; else the striker.
        int OtherNear(Player player, int source, float reach)
        {
            var enemy = _enemies.Where(e => !e.IsDead && !e.Away && e.Id != source && Vec2.Distance(e.Position, player.Position) <= reach + e.Definition.Radius)
                .OrderBy(e => Vec2.Distance(e.Position, player.Position)).ThenBy(e => e.Id).FirstOrDefault();
            var boss = _bosses.Where(b => !b.IsDead && b.Id != source && Vec2.Distance(b.Meet(player.Position), player.Position) <= reach + b.Definition.Radius)
                .OrderBy(b => Vec2.Distance(b.Position, player.Position)).ThenBy(b => b.Id).FirstOrDefault();
            if (enemy != null && (boss == null || Vec2.Distance(enemy.Position, player.Position) <= Vec2.Distance(boss.Position, player.Position))) return enemy.Id;
            return boss?.Id ?? source;
        }

        // The skill's blow (times share) at the one with that id; whether there was anyone to strike.
        bool Answer(Player player, SkillDefinition skill, int slot, int id, float share)
        {
            if (id == 0) return false;
            float damage = RollSkill(player, skill, out bool critical) * share;
            var enemy = FindEnemy(id);
            if (enemy != null && !enemy.IsDead && !enemy.Away)
            {
                HitEnemy(player, enemy, damage, critical, player.Position, player.ContextFor(skill), slot + 1);
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: enemy.Position, critical: true));
                return true;
            }
            var boss = FindBoss(id);
            if (boss != null && !boss.IsDead)
            {
                HitBoss(player, boss, damage, critical, player.ContextFor(skill), slot + 1);
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: boss.Position, critical: true));
                return true;
            }
            return false;
        }

        // Once a tick: the stances, 연격 자세's clock, 무영보's answers, 백열권's beats, the afterimages.
        void UpdateMonk()
        {
            foreach (var player in _players)
            {
                if (!IsMonk(player) || player.IsDead) continue;
                var state = player.Monk;
                if (state.DeflectTicks > 0 && --state.DeflectTicks == 0) EndMonkBuff(player, state.DeflectSlot);
                if (state.RedirectTicks > 0 && --state.RedirectTicks == 0) EndMonkBuff(player, state.RedirectSlot);
                if (state.FlowTicks > 0) state.FlowTicks--;
                if (state.FlowClock > 0) state.FlowClock--;
                if (state.ShadowlessTicks > 0 && --state.ShadowlessTicks == 0) state.Answered.Clear();
                foreach (var id in state.Answered.Keys.ToList())
                    if (--state.Answered[id] <= 0) state.Answered.Remove(id);
                if (state.HundredBeats > 0 && state.HundredSkill != null && --state.HundredClock <= 0)
                {
                    state.HundredClock = Ticks(HundredBeatSeconds);
                    state.HundredBeats--;
                    float damage = RollSkill(player, state.HundredSkill, out bool critical);
                    StrikeArc(player, player.RadiusOf(state.HundredSkill), HundredArc, damage, critical, ClassRules.UltimateSlot + 1,
                        player.ContextFor(state.HundredSkill), knockback: state.HundredBeats == 0);
                }
                for (int i = state.Afterimages.Count - 1; i >= 0; i--)
                {
                    var image = state.Afterimages[i];
                    if (--image.Ticks > 0) continue;
                    state.Afterimages.RemoveAt(i);
                    foreach (var enemy in _enemies.ToList())
                        if (!enemy.IsDead && !enemy.Away && Vec2.Distance(enemy.Position, image.At) <= AfterimageBurstRadius + enemy.Definition.Radius)
                            HitEnemy(player, enemy, image.Damage, image.Critical, image.At, SkillTag.Melee, image.Slot + 1);
                    foreach (var boss in _bosses)
                        if (!boss.IsDead && Vec2.Distance(boss.Meet(image.At), image.At) <= AfterimageBurstRadius + boss.Definition.Radius)
                            HitBoss(player, boss, image.Damage, image.Critical, SkillTag.Melee, image.Slot + 1);
                    _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: image.Slot, position: image.At));
                }
            }
        }

        static void EndMonkBuff(Player player, int slot)
        {
            if (slot >= 0 && slot < player.Skills.Count && player.HasBuff(slot)) player.EndBuff(slot);
        }

        static void ClearMonk(Player player)
        {
            player.Monk.Clear();
            if (IsMonk(player)) player.MechanicValue = 0;
        }
    }
}
