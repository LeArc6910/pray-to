using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // A samurai's timers (World.Samurai.cs): the host's alone; only the sheath is sent (the mechanic).
    public sealed class SamuraiState
    {
        // Ticks without a blow struck: from SheatheSeconds on the sword is put away and the sheath fills.
        internal int Idle;
        // The clock to the next point of the sheath.
        internal int Fill;
        // 납도 자세: ticks left and its slot.
        internal int StanceTicks;
        internal int StanceSlot = -1;
        // 간파: ticks left, its slot, the skill (for the answer's damage); then ticks in which the next draw is sure to crit.
        internal int ParryTicks;
        internal int ParrySlot = -1;
        internal SkillDefinition ParrySkill;
        internal int SureTicks;
        // 잔심: ticks in which basic attacks land harder after a draw.
        internal int ZanshinTicks;
        // 명경지수 and 무념: ticks left.
        internal int StillTicks;
        internal int NoMindTicks;
        // Set while a draw strikes (무념's +30% is for the other blows).
        internal bool Drawing;
        // 천본앵: where, how wide, beats left, the beat clock, a beat's damage, its critical.
        internal Vec2 PetalsAt;
        internal float PetalsRadius;
        internal int PetalBeats;
        internal int PetalClock;
        internal float PetalDamage;
        internal bool PetalCritical;

        internal void Clear()
        {
            Idle = 0;
            Fill = 0;
            StanceTicks = 0;
            StanceSlot = -1;
            ParryTicks = 0;
            ParrySlot = -1;
            ParrySkill = null;
            SureTicks = 0;
            ZanshinTicks = 0;
            StillTicks = 0;
            NoMindTicks = 0;
            Drawing = false;
            PetalBeats = 0;
        }
    }

    // The samurai (Docs/ClassW2/samurai.md): waiting with the sword put away fills the sheath (ClassMechanics.Iai, 0 to 5);
    // a draw (발도, 삼단 발도, 일섬) spends it all, +30% a point and sure to crit at five. Other blows keep it but start the
    // wait again. After a draw, basic attacks land +30% for a moment (잔심).
    public sealed partial class World
    {
        public const float SheatheSeconds = 1f;
        public const float IaiFillSeconds = 0.8f;
        const float StanceFillSeconds = 0.3f;
        const float StillFillSeconds = 0.4f;
        const int StanceGain = 2;
        public const float DrawShare = 0.3f;
        const float MasteryShare = 0.45f;
        const float IssenShare = 0.1f;
        // The width of a draw's line (half each side), and of 일섬's and 질풍참's.
        const float DrawWidth = 0.6f;
        const float IssenWidth = 0.5f;
        const float GaleWidth = 0.8f;
        const float ZanshinSeconds = 2f;
        public const float ZanshinShare = 0.3f;
        const float SureSeconds = 5f;
        const float CounterShare = 1f;
        const float CounterFlashShare = 400f / 150f;
        const float WaningArc = 120f;
        const float RetreatArc = 120f;
        const float FarRetreat = 5f;
        const int RetreatGain = 2;
        const int ReturnGain = 3;
        const int GaleGain = 2;
        const float BlossomBleedShare = 0.6f;
        const float PetalBleedShare = 1.2f;
        public const float NoMindShare = 0.3f;
        const float PetalBeatSeconds = 0.25f;
        static readonly IReadOnlyList<Modifier> StanceSlow = KnightModifiers("MoveSpeed-30%");
        static readonly IReadOnlyList<Modifier> MirrorBladeCrit = KnightModifiers("CritDamage+40");
        static readonly IReadOnlyList<Modifier> FlowingSpeed = KnightModifiers("MoveSpeed+25%");

        static bool IsSamurai(Player player) => player?.Mechanic?.Id == ClassMechanics.Iai;

        // The sheath now (5 under 무념).
        static int SheathOf(Player player) => player.Samurai.NoMindTicks > 0 ? ClassMechanics.IaiMax : PointsOf(player, ClassMechanics.Iai);

        void AddIai(Player player, int points)
        {
            if (!IsSamurai(player) || player.IsDead || points <= 0) return;
            player.MechanicValue = Math.Min(ClassMechanics.IaiMax, player.MechanicValue + points);
        }

        // What a samurai's skill does (Perform calls it); false for one it leaves to the usual.
        bool PerformSamurai(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            if (skill.Class?.Id != "samurai" || skill.Rule.Length == 0) return false;
            var state = player.Samurai;
            switch (skill.Rule)
            {
                case SkillRuleNames.Iaido: Draw(player, skill, slot, 1); return true;
                case SkillRuleNames.TripleDraw: Draw(player, skill, slot, player.CountOf(skill)); return true;
                case SkillRuleNames.Issen: Draw(player, skill, slot, 1); return true;
                case SkillRuleNames.Sheathe:
                    if (slot < player.Skills.Count) player.StartBuff(slot);
                    state.StanceTicks = player.DurationFor(skill);
                    state.StanceSlot = slot;
                    state.Fill = Ticks(StanceFillSeconds);
                    AddIai(player, StanceGain);
                    if (!player.Forked(skill, SkillForkRules.QuietSheath)) Bless(player, SkillRuleNames.Sheathe, StanceSlow, state.StanceTicks, 1);
                    return true;
                case SkillRuleNames.WaningMoon: WaningMoon(player, skill, slot); return true;
                case SkillRuleNames.RetreatSlash: RetreatSlash(player, skill, slot); return true;
                case SkillRuleNames.Foresight:
                    if (slot < player.Skills.Count) player.StartBuff(slot);
                    state.ParryTicks = player.DurationFor(skill);
                    state.ParrySlot = slot;
                    state.ParrySkill = skill;
                    return true;
                case SkillRuleNames.GaleSlash: GaleSlash(player, skill, slot); return true;
                case SkillRuleNames.BlossomCut: BlossomCut(player, skill, slot); return true;
                case SkillRuleNames.StillWater:
                    if (slot < player.Skills.Count) player.StartBuff(slot);
                    state.StillTicks = player.DurationFor(skill);
                    if (player.Forked(skill, SkillForkRules.MirrorBlade)) Bless(player, SkillForkRules.MirrorBlade, MirrorBladeCrit, state.StillTicks, 1);
                    return true;
                case SkillRuleNames.NoMind:
                    if (slot < player.Skills.Count) player.StartBuff(slot);
                    state.NoMindTicks = player.DurationFor(skill);
                    if (player.Forked(skill, SkillForkRules.FlowingBlade)) Bless(player, SkillForkRules.FlowingBlade, FlowingSpeed, state.NoMindTicks, 1);
                    return true;
                case SkillRuleNames.Senbonzakura:
                    state.PetalDamage = RollSkill(player, skill, out state.PetalCritical);
                    state.PetalBeats = Math.Max(1, (int)MathF.Round(skill.Duration / PetalBeatSeconds));
                    state.PetalDamage /= state.PetalBeats;
                    state.PetalsAt = player.Position;
                    state.PetalsRadius = player.RadiusOf(skill);
                    state.PetalClock = 0;
                    _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
                    return true;
            }
            return false;
        }

        // A blow that lands sure to crit when it was not already.
        static float SureCrit(Player player, SkillDefinition skill, float damage, ref bool critical)
        {
            if (critical) return damage;
            critical = true;
            return damage * player.Stats.ForSkill(skill).CritDamageFor(player.ContextFor(skill)) / 100f;
        }

        // 발도, 삼단 발도 (strikes times) and 일섬: a line ahead, the sheath spent at the end.
        void Draw(Player player, SkillDefinition skill, int slot, int strikes)
        {
            var state = player.Samurai;
            bool issen = skill.Rule == SkillRuleNames.Issen;
            int sheath = SheathOf(player);
            float share = issen ? IssenShare : player.Forked(skill, SkillForkRules.IaiMastery) ? MasteryShare : DrawShare;
            float factor = 1 + sheath * share;
            bool sure = issen || sheath >= ClassMechanics.IaiMax || state.SureTicks > 0;
            float length = player.RadiusOf(skill);
            float width = issen ? IssenWidth : DrawWidth;
            state.Drawing = true;
            for (int i = 0; i < strikes; i++)
            {
                float damage = RollSkill(player, skill, out bool critical) * factor;
                if (sure) damage = SureCrit(player, skill, damage, ref critical);
                if (i == strikes - 1 && strikes > 1 && player.Forked(skill, SkillForkRules.FinalDraw)) damage *= 2;
                StrikeLine(player, player.Position, player.Facing, length, width, damage, critical, player.ContextFor(skill), slot + 1);
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position + player.Facing * (length / 2)));
            }
            state.Drawing = false;
            if (state.NoMindTicks <= 0) SpendPoints(player, ClassMechanics.Iai, ClassMechanics.IaiMax);
            state.SureTicks = 0;
            state.Idle = 0;
            state.Fill = 0;
            state.ZanshinTicks = Ticks(ZanshinSeconds);
            EndStance(player);
        }

        // Everything along a line from start toward facing, length long and width wide.
        void StrikeLine(Player player, Vec2 start, Vec2 facing, float length, float width, float damage, bool critical, SkillTag tags, int cause)
        {
            var end = start + facing * length;
            foreach (var enemy in _enemies.ToList())
            {
                if (enemy.IsDead || enemy.Away || !OnLine(start, end, facing, length, enemy.Position, enemy.Definition.Radius + width / 2)) continue;
                HitEnemy(player, enemy, damage, critical, start, tags, cause);
            }
            foreach (var boss in _bosses)
            {
                if (boss.IsDead || !OnLine(start, end, facing, length, boss.MeetLine(start, end), boss.Definition.Radius + width / 2)) continue;
                HitBoss(player, boss, damage, critical, tags, cause);
            }
        }

        static bool OnLine(Vec2 start, Vec2 end, Vec2 facing, float length, Vec2 at, float reach)
        {
            float along = Vec2.Dot(at - start, facing);
            return along >= -reach && along <= length + reach && Combat.DistanceToSegment(at, start, end) <= reach;
        }

        // Everything in an arc ahead; whether anything was struck.
        bool StrikeArc(Player player, SkillDefinition skill, float arc, float damage, bool critical, int cause)
        {
            bool struck = false;
            float reach = player.RadiusOf(skill);
            foreach (var enemy in _enemies.ToList())
            {
                if (enemy.IsDead || enemy.Away || !Combat.InArc(player.Position, player.Facing, enemy.Position, enemy.Definition.Radius, reach, arc)) continue;
                HitEnemy(player, enemy, damage, critical, player.Position, player.ContextFor(skill), cause);
                struck = true;
            }
            foreach (var boss in _bosses)
            {
                if (boss.IsDead || !Combat.InArc(player.Position, player.Facing, boss.Meet(player.Position, player.Facing), boss.Definition.Radius, reach, arc)) continue;
                HitBoss(player, boss, damage, critical, player.ContextFor(skill), cause);
                struck = true;
            }
            return struck;
        }

        void WaningMoon(Player player, SkillDefinition skill, int slot)
        {
            int count = Math.Max(1, player.CountOf(skill));
            bool last = false;
            for (int i = 0; i < count; i++)
            {
                float damage = RollSkill(player, skill, out bool critical);
                last = StrikeArc(player, skill, WaningArc, damage, critical, slot + 1);
            }
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position + player.Facing));
            if (last && player.Forked(skill, SkillForkRules.MoonShadow)) AddIai(player, 1);
        }

        void RetreatSlash(Player player, SkillDefinition skill, int slot)
        {
            float damage = RollSkill(player, skill, out bool critical);
            StrikeArc(player, skill, RetreatArc, damage, critical, slot + 1);
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position + player.Facing));
            float distance = player.Forked(skill, SkillForkRules.FarRetreat) ? FarRetreat : skill.Range;
            var start = player.Position;
            player.Position = Collision.Move(Map, player.Position, PlayerRadius, -player.Facing * distance, passable: DoorsFor(player));
            if (Vec2.Distance(start, player.Position) > 1e-4f) player.Corrections++;
            AddIai(player, player.Forked(skill, SkillForkRules.ReturnCut) ? ReturnGain : RetreatGain);
        }

        void GaleSlash(Player player, SkillDefinition skill, int slot)
        {
            float damage = RollSkill(player, skill, out bool critical);
            float length = player.RadiusOf(skill);
            var tags = player.ContextFor(skill);
            var hit = new HashSet<int>();
            var doors = DoorsFor(player);
            var start = player.Position;
            for (float gone = 0; gone < length; gone += DashStep)
            {
                var next = Collision.Move(Map, player.Position, PlayerRadius, player.Facing * Math.Min(DashStep, length - gone), passable: doors);
                if (Vec2.Distance(next, player.Position) < 1e-4f) break;
                player.Position = next;
                foreach (var enemy in _enemies.ToList())
                {
                    if (enemy.IsDead || enemy.Away || hit.Contains(enemy.Id) || Vec2.Distance(enemy.Position, player.Position) > enemy.Definition.Radius + GaleWidth / 2 + PlayerRadius) continue;
                    hit.Add(enemy.Id);
                    HitEnemy(player, enemy, damage, critical, player.Position, tags, slot + 1, knockback: false);
                }
                foreach (var boss in _bosses)
                {
                    if (boss.IsDead || hit.Contains(boss.Id) || Vec2.Distance(boss.Meet(player.Position), player.Position) > boss.Definition.Radius + GaleWidth / 2 + PlayerRadius) continue;
                    hit.Add(boss.Id);
                    HitBoss(player, boss, damage, critical, tags, slot + 1);
                }
            }
            if (Vec2.Distance(start, player.Position) > 1e-4f) player.Corrections++;
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
            if (player.Forked(skill, SkillForkRules.GaleWake)) AddIai(player, GaleGain);
        }

        void BlossomCut(Player player, SkillDefinition skill, int slot)
        {
            float damage = RollSkill(player, skill, out bool critical);
            float reach = player.RadiusOf(skill);
            float bleed = damage * (player.Forked(skill, SkillForkRules.PetalStorm) ? PetalBleedShare : BlossomBleedShare);
            var tags = player.ContextFor(skill);
            foreach (var enemy in _enemies.ToList())
            {
                if (enemy.IsDead || enemy.Away || Vec2.Distance(enemy.Position, player.Position) > reach + enemy.Definition.Radius) continue;
                HitEnemy(player, enemy, damage, critical, player.Position, tags, slot + 1);
                if (!enemy.IsDead) Poison(player, enemy.Id, bleed, slot + 1, false);
            }
            foreach (var boss in _bosses)
            {
                if (boss.IsDead || Vec2.Distance(boss.Meet(player.Position), player.Position) > reach + boss.Definition.Radius) continue;
                HitBoss(player, boss, damage, critical, tags, slot + 1);
                if (!boss.IsDead) Poison(player, boss.Id, bleed, slot + 1, false);
            }
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
        }

        // 납도 자세 ends: its buff goes and its wait starts now.
        void EndStance(Player player)
        {
            var state = player.Samurai;
            if (state.StanceSlot >= 0 && state.StanceSlot < player.Skills.Count && player.HasBuff(state.StanceSlot))
            {
                player.EndBuff(state.StanceSlot);
                player.SetCooldown(state.StanceSlot, player.CooldownFor(player.Skills[state.StanceSlot]));
            }
            state.StanceTicks = 0;
            state.StanceSlot = -1;
            if (player.Graces.RemoveAll(g => g.Key == SkillRuleNames.Sheathe) > 0) player.RefreshStats();
        }

        // 잔심 for basic attacks, 무념 for the blows that are not draws.
        float SamuraiDealt(Player player, int cause)
        {
            if (!IsSamurai(player)) return 1;
            var state = player.Samurai;
            float factor = 1;
            if (cause == 0 && state.ZanshinTicks > 0) factor *= 1 + ZanshinShare;
            if (state.NoMindTicks > 0 && !state.Drawing) factor *= 1 + NoMindShare;
            return factor;
        }

        // A blow of the samurai's landed: the sword is out, the wait starts again.
        static void SamuraiStruck(Player player)
        {
            if (!IsSamurai(player)) return;
            player.Samurai.Idle = 0;
        }

        // 간파: the blow is turned aside whole and answered; the next draw is sure to crit. 받아 넣기: a blow in 납도 자세
        // fills a point.
        bool SamuraiParries(Player player, int source)
        {
            if (!IsSamurai(player)) return false;
            var state = player.Samurai;
            if (state.StanceTicks > 0 && state.StanceSlot >= 0 && state.StanceSlot < player.Skills.Count
                && player.Forked(player.Skills[state.StanceSlot], SkillForkRules.SheathCounter))
                AddIai(player, 1);
            if (state.ParryTicks <= 0 || state.ParrySkill == null) return false;
            var skill = state.ParrySkill;
            int slot = state.ParrySlot;
            state.ParryTicks = 0;
            if (slot >= 0 && slot < player.Skills.Count && player.HasBuff(slot)) player.EndBuff(slot);
            state.SureTicks = Ticks(SureSeconds);
            float damage = RollSkill(player, skill, out bool critical) * CounterShare;
            if (player.Forked(skill, SkillForkRules.CounterFlash)) damage *= CounterFlashShare;
            var enemy = FindEnemy(source);
            if (enemy != null && !enemy.IsDead) HitEnemy(player, enemy, damage, critical, player.Position, player.ContextFor(skill), slot + 1);
            var boss = FindBoss(source);
            if (boss != null && !boss.IsDead) HitBoss(player, boss, damage, critical, player.ContextFor(skill), slot + 1);
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position + player.Facing * 0.6f, critical: true));
            return true;
        }

        // Once a tick: the sheath filling, the stance, the parry, the moments after, 천본앵.
        void UpdateSamurai()
        {
            foreach (var player in _players)
            {
                if (!IsSamurai(player) || player.IsDead) continue;
                var state = player.Samurai;
                if (state.ZanshinTicks > 0) state.ZanshinTicks--;
                if (state.SureTicks > 0) state.SureTicks--;
                if (state.StillTicks > 0) state.StillTicks--;
                if (state.NoMindTicks > 0) state.NoMindTicks--;
                if (state.ParryTicks > 0 && --state.ParryTicks == 0 && state.ParrySlot >= 0 && state.ParrySlot < player.Skills.Count && player.HasBuff(state.ParrySlot))
                    player.EndBuff(state.ParrySlot);
                if (state.StanceTicks > 0)
                {
                    if (--state.Fill <= 0)
                    {
                        AddIai(player, 1);
                        state.Fill = Ticks(StanceFillSeconds);
                    }
                    if (--state.StanceTicks == 0)
                    {
                        state.StanceSlot = -1;
                        state.Fill = 0;
                    }
                }
                else if (state.Idle < Ticks(SheatheSeconds))
                {
                    state.Idle++;
                    state.Fill = 0;
                }
                else if (++state.Fill >= Ticks(state.StillTicks > 0 ? StillFillSeconds : IaiFillSeconds))
                {
                    AddIai(player, 1);
                    state.Fill = 0;
                }
                if (state.PetalBeats > 0 && --state.PetalClock <= 0)
                {
                    state.PetalClock = Ticks(PetalBeatSeconds);
                    state.PetalBeats--;
                    var tags = SkillTag.Melee;
                    int cause = ClassRules.UltimateSlot + 1;
                    foreach (var enemy in _enemies.ToList())
                        if (!enemy.IsDead && !enemy.Away && Vec2.Distance(enemy.Position, state.PetalsAt) <= state.PetalsRadius + enemy.Definition.Radius)
                            HitEnemy(player, enemy, state.PetalDamage, state.PetalCritical, state.PetalsAt, tags, cause, knockback: false);
                    foreach (var boss in _bosses)
                        if (!boss.IsDead && Vec2.Distance(boss.Meet(state.PetalsAt), state.PetalsAt) <= state.PetalsRadius + boss.Definition.Radius)
                            HitBoss(player, boss, state.PetalDamage, state.PetalCritical, tags, cause);
                }
            }
        }

        static void ClearSamurai(Player player) => player.Samurai.Clear();
    }
}
