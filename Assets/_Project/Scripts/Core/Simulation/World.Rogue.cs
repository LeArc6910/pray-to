using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // A rogue's timers (World.Rogue.cs): the host's alone; only the hiding is sent (PlayerFlags.Hidden, the mechanic).
    public sealed class RogueState
    {
        // Ticks left hidden by the rogue's own ways (은신, 기습, 어둠 속으로, 그림자 귀환, 회피 숙련) and the slot of 은신 when it hid them.
        internal int HideTicks;
        internal int HideSlot = -1;
        // Struck while hidden this tick: the hiding goes when the tick is over (RevealRogues).
        internal bool Revealing;
        // 그림자 귀환: hidden again once the reveal is through.
        internal int RehideTicks;
        // 두 번 걸음: ticks left for the second step, and its slot.
        internal int StepTicks;
        internal int StepSlot = -1;
        // 반격 본능: ticks left in which the first blow is critical.
        internal int CounterTicks;
        // 연막 폭풍: where, how wide, ticks left, the beat clock, a beat's damage, its slot.
        internal Vec2 StormAt;
        internal float StormRadius;
        internal int StormTicks;
        internal int StormBeat;
        internal float StormDamage;
        internal bool StormCritical;
        internal int StormSlot = -1;
        // 그림자 처형: the ones it strikes in turn, the strikes left, the next in turn, the clock to the next, a strike's damage.
        internal readonly List<int> Executions = new List<int>();
        internal int ExecLeft;
        internal int ExecNext;
        internal int ExecBeat;
        internal float ExecDamage;
        internal bool ExecCritical;

        internal void Clear()
        {
            HideTicks = 0;
            HideSlot = -1;
            Revealing = false;
            RehideTicks = 0;
            StepTicks = 0;
            StepSlot = -1;
            CounterTicks = 0;
            StormTicks = 0;
            StormSlot = -1;
            Executions.Clear();
            ExecLeft = 0;
        }
    }

    // The rogue (Docs/ClassW2/rogue.md): hidden (ClassMechanics.Stealth, tenths of a second left), monsters do not notice
    // them and the ones chasing lose them; bosses pass them over unless all their fighters hide. A blow struck hidden is
    // +50% and critical and ends the hiding once the tick is over; one struck from behind is +30%.
    public sealed partial class World
    {
        const float HiddenBonus = 0.5f;
        const float DeepShadowBonus = 0.8f;
        const float BackstabBonus = 0.3f;
        // Behind: the striker within 60° either side of where the target turns its back (120° in all).
        const float BehindDot = -0.5f;
        const float VitalArc = 70;
        const float VitalBack = 2f;
        const float WeakSpotBack = 2.6f;
        const float AmbushSeconds = 1f;
        const float DoubleStepSeconds = 3f;
        const float StepCone = 120;
        const float SmokeBlindSeconds = 3f;
        const float ThickSmokeSeconds = 3f;
        const float CoatShare = 0.4f;
        const float VirulentShare = 0.7f;
        const float ToxicSmokeShare = 3f;
        const float CoatSeconds = 3f;
        const float VenomBeatSeconds = 0.5f;
        const float SpreadReach = 2.5f;
        const float RendArc = 120;
        const float WoundShare = 0.8f;
        const int WoundStacks = 3;
        const int LacerateStacks = 5;
        const float HemorrhageShare = 1.5f;
        const float CloneDrawReach = 6f;
        const float CloneVanishSeconds = 2f;
        const float AssassinateArc = 90;
        const float AssassinateLine = 0.35f;
        const float ReaperLine = 0.5f;
        const float AssassinateBossBonus = 0.5f;
        const float VanishAgainSeconds = 2f;
        const float EvasionAfterSeconds = 0.5f;
        const float LongShadowSeconds = 1.5f;
        const float CounterInstinctSeconds = 2f;
        const float DeathMarkShare = 0.25f;
        const float SentenceShare = 0.4f;
        const float MarkJumpReach = 6f;
        const float ExecuteLine = 0.35f;
        const float ExecuteBeatSeconds = 0.15f;
        const float StormBeatSeconds = 0.5f;
        const int StormBeats = 12;

        static readonly IReadOnlyList<Modifier> ShadowSprintSpeed = KnightModifiers("MoveSpeed+30%");

        // 짙은 연기: clouds that hide whoever stands in them.
        readonly List<(int Owner, Vec2 Centre, float Radius, int Ticks)> _smokes = new List<(int, Vec2, float, int)>();
        // 연막탄: monsters that notice no one for a while.
        readonly Dictionary<int, int> _blinded = new Dictionary<int, int>();
        // 죽음의 표식: the marked, by id.
        readonly Dictionary<int, DeathMark> _deathMarks = new Dictionary<int, DeathMark>();
        // 독 바르기, 독 칼날, 독 연기 (poison) and 출혈 (wounds), ticking on monsters and bosses.
        readonly List<Venom> _venoms = new List<Venom>();

        sealed class DeathMark
        {
            internal int Owner;
            internal int Ticks;
            internal float Share;
            internal bool Jumps;
            internal Vec2 LastAt;
        }

        sealed class Venom
        {
            internal int Owner;
            internal int Target;
            internal int Cause;
            internal float PerBeat;
            internal int BeatsLeft;
            internal int Beat;
            internal int Stacks;
            internal bool Wound;
            internal bool Spreads;
            internal Vec2 LastAt;
        }

        static bool IsRogue(Player player) => player?.Mechanic?.Id == ClassMechanics.Stealth;

        // Hidden from monsters and bosses: the rogue's own hiding, a thick cloud, a storm (Player.Concealed, kept each tick).
        static bool Hidden(Player player) => player != null && player.Concealed;

        // A monster does not notice this player: they hide, or a smoke bomb blinded it.
        // For the playtests: a smoke bomb has this one blind now.
        internal bool Blinded(int enemyId) => _blinded.ContainsKey(enemyId);

        bool HiddenFrom(Enemy enemy, Player player) => Hidden(player) || _blinded.ContainsKey(enemy.Id);

        // How much harder a blow lands for the marks and the rogue's ways (HitEnemy, HitBoss; not for what ticks on).
        float RogueDealt(Player player, int targetId, Vec2 targetAt, Vec2 targetFacing, float health, float maxHealth, bool boss, int cause, ref bool critical)
        {
            float factor = 1;
            if (_deathMarks.TryGetValue(targetId, out var mark)) factor *= 1 + mark.Share;
            if (!IsRogue(player)) return factor;
            var state = player.Rogue;
            var skill = SkillOfCause(player, cause);
            // A summon's blow is the clone's, not the rogue's own.
            if (skill != null && skill.Kind == SkillKind.Summon) return factor;
            if (state.HideTicks > 0)
            {
                var stealth = player.Skills.FirstOrDefault(s => s.Rule == SkillRuleNames.Stealth);
                bool deep = stealth != null && state.HideSlot >= 0 && player.Forked(stealth, SkillForkRules.DeepShadow);
                factor *= 1 + (deep ? DeepShadowBonus : HiddenBonus);
                if (!critical)
                {
                    critical = true;
                    factor *= player.Stats.CritDamage / 100f;
                }
                if (!InStorm(player)) state.Revealing = true;
            }
            else if (state.CounterTicks > 0 && !critical)
            {
                critical = true;
                factor *= player.Stats.CritDamage / 100f;
            }
            if (cause > 0) state.CounterTicks = 0;
            var away = player.Position - targetAt;
            bool behind = away.LengthSquared > 1e-6f && targetFacing.LengthSquared > 1e-6f
                && Vec2.Dot(targetFacing.Normalized, away.Normalized) < BehindDot;
            if (behind)
            {
                if (skill != null && skill.Rule == SkillRuleNames.VitalStab)
                    factor *= player.Forked(skill, SkillForkRules.WeakSpot) ? WeakSpotBack : VitalBack;
                else factor *= 1 + BackstabBonus;
            }
            if (boss && skill != null && skill.Rule == SkillRuleNames.Assassinate) factor *= 1 + AssassinateBossBonus;
            return factor;
        }

        // After a blow of the rogue's lands (not one ticking on): 독 바르기 and 독 칼날 poison what it struck.
        void RogueStruck(Player player, int targetId, int dealt, int cause)
        {
            if (!IsRogue(player) || dealt <= 0) return;
            var skill = SkillOfCause(player, cause);
            if (skill != null && skill.Kind == SkillKind.Summon) return;
            int coat = BuffOn(player, SkillRuleNames.PoisonCoat);
            if (coat >= 0)
            {
                var coating = player.Skills[coat];
                float share = player.Forked(coating, SkillForkRules.Virulent) ? VirulentShare : CoatShare;
                Poison(player, targetId, dealt * share, cause, player.Forked(coating, SkillForkRules.SpreadingVenom));
            }
            else if (skill != null && player.Forked(skill, SkillForkRules.PoisonBlades))
                Poison(player, targetId, dealt * CoatShare, cause, false);
        }

        // Poison: total over CoatSeconds, started anew.
        void Poison(Player player, int targetId, float total, int cause, bool spreads)
        {
            if (total <= 0) return;
            _venoms.RemoveAll(v => !v.Wound && v.Owner == player.Id && v.Target == targetId);
            // The stacks every poison shares; the coat's damage is its own, below (Docs/ElementRework.md 2.2).
            AfflictionsOf(targetId)?.Envenom(0, Ticks(VenomStackSeconds), player.Id);
            int beats = Math.Max(1, (int)MathF.Round(CoatSeconds / VenomBeatSeconds));
            _venoms.Add(new Venom
            {
                Owner = player.Id, Target = targetId, Cause = cause, PerBeat = total / beats, BeatsLeft = beats,
                Beat = Ticks(VenomBeatSeconds), Stacks = 1, Spreads = spreads,
                // The blow that poisons may also have felled it: it still spreads from where it fell.
                LastAt = FindEnemy(targetId)?.Position ?? FindBoss(targetId)?.Position ?? player.Position,
            });
        }

        Vec2? TargetAt(int id)
        {
            var enemy = FindEnemy(id);
            if (enemy != null && !enemy.IsDead) return enemy.Position;
            var boss = FindBoss(id);
            if (boss != null && !boss.IsDead) return boss.Position;
            return null;
        }

        bool InStorm(Player player)
        {
            var state = player.Rogue;
            return state.StormTicks > 0 && Vec2.Distance(player.Position, state.StormAt) <= state.StormRadius;
        }

        // What a rogue's skill does (Perform calls it); false for one it leaves to the usual.
        bool PerformRogue(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            if (skill.Class?.Id != "rogue" || skill.Rule.Length == 0) return false;
            switch (skill.Rule)
            {
                case SkillRuleNames.VitalStab: VitalStab(player, skill, slot); return true;
                case SkillRuleNames.Stealth:
                    if (slot < player.Skills.Count) player.StartBuff(slot);
                    Hide(player, player.DurationFor(skill), slot);
                    if (player.Forked(skill, SkillForkRules.ShadowSprint)) Bless(player, SkillForkRules.ShadowSprint, ShadowSprintSpeed, player.DurationFor(skill), 1);
                    return true;
                case SkillRuleNames.PoisonCoat:
                    if (slot < player.Skills.Count) player.StartBuff(slot);
                    return true;
                case SkillRuleNames.ShadowStep: ShadowStep(player, skill, slot, aim); return true;
                case SkillRuleNames.SmokeBomb: SmokeBomb(player, skill, slot); return true;
                case SkillRuleNames.Rend: Rend(player, skill, slot); return true;
                case SkillRuleNames.ShadowClone: ShadowClone(player, skill, slot, aim); return true;
                case SkillRuleNames.Assassinate: Assassinate(player, skill, slot); return true;
                case SkillRuleNames.DeathMark: MarkForDeath(player, skill, slot, aim); return true;
                case SkillRuleNames.ShadowExecution: ShadowExecution(player, skill, slot); return true;
                case SkillRuleNames.SmokeStorm: SmokeStorm(player, skill, slot); return true;
            }
            return false;
        }

        // 암습 is used only while hidden: pressed otherwise, nothing comes out and nothing is spent.
        bool CanUseRogue(Player player, SkillDefinition skill) =>
            skill.Rule != SkillRuleNames.Assassinate || player.Rogue.HideTicks > 0 || Hidden(player);

        // Hidden by the rogue's own ways for ticks (the longer of what is left and this).
        void Hide(Player player, int ticks, int slot = -1)
        {
            var state = player.Rogue;
            if (ticks <= 0) return;
            if (ticks >= state.HideTicks) state.HideSlot = slot;
            state.HideTicks = Math.Max(state.HideTicks, ticks);
            state.Revealing = false;
            player.Concealed = true;
        }

        // The hiding ends: 은신's buff goes and its wait starts now (a defensive skill waits from its end).
        void Reveal(Player player)
        {
            var state = player.Rogue;
            state.HideTicks = 0;
            state.Revealing = false;
            if (state.HideSlot >= 0 && state.HideSlot < player.Skills.Count && player.HasBuff(state.HideSlot))
            {
                player.EndBuff(state.HideSlot);
                player.SetCooldown(state.HideSlot, player.CooldownFor(player.Skills[state.HideSlot]));
            }
            state.HideSlot = -1;
            if (player.Graces.RemoveAll(g => g.Key == SkillForkRules.ShadowSprint) > 0) player.RefreshStats();
            player.Concealed = Concealment(player);
        }

        // Hidden by a thick cloud or a storm, or by the rogue's own hiding.
        bool Concealment(Player player)
        {
            if (player.IsDead) return false;
            if (player.Rogue.HideTicks > 0) return true;
            foreach (var smoke in _smokes)
                if (Vec2.Distance(player.Position, smoke.Centre) <= smoke.Radius) return true;
            return InStorm(player);
        }

        void VitalStab(Player player, SkillDefinition skill, int slot)
        {
            int strikes = player.Forked(skill, SkillForkRules.TwinStab) ? 2 : 1;
            for (int i = 0; i < strikes; i++)
            {
                float damage = RollSkill(player, skill, out bool critical);
                StrikeArc(player, player.RadiusOf(skill), VitalArc, damage, critical, slot + 1, player.ContextFor(skill), knockback: false);
            }
        }

        // The nearest monster or boss toward aim within reach (a cone of StepCone), or the nearest at all when none lies that way.
        (Enemy Enemy, Boss Boss) NearestToward(Player player, Vec2 aim, float reach)
        {
            var toward = aim.IsFinite && aim.LengthSquared > 1e-6f ? aim.Normalized : player.Facing;
            Enemy bestEnemy = null;
            Boss bestBoss = null;
            float best = float.MaxValue;
            foreach (var enemy in _enemies)
            {
                if (enemy.IsDead || enemy.Away) continue;
                float distance = Vec2.Distance(enemy.Position, player.Position);
                if (distance > reach + enemy.Definition.Radius || distance >= best) continue;
                if (!Combat.InArc(player.Position, toward, enemy.Position, enemy.Definition.Radius, reach, StepCone)) continue;
                best = distance;
                bestEnemy = enemy;
            }
            foreach (var boss in _bosses)
            {
                if (boss.IsDead || !boss.CountedFor.Contains(player.Id)) continue;
                float distance = Vec2.Distance(boss.Meet(player.Position), player.Position);
                if (distance > reach + boss.Definition.Radius || distance >= best) continue;
                if (!Combat.InArc(player.Position, toward, boss.Meet(player.Position, toward), boss.Definition.Radius, reach, StepCone)) continue;
                best = distance;
                bestBoss = boss;
                bestEnemy = null;
            }
            return (bestEnemy, bestBoss);
        }

        // To the back of a monster or boss, facing it.
        void StepBehind(Player player, Vec2 at, Vec2 facing, float radius)
        {
            var back = facing.LengthSquared > 1e-6f ? -facing.Normalized : (player.Position - at).Normalized;
            if (!back.IsFinite || back.LengthSquared < 1e-6f) back = -player.Facing;
            var start = player.Position;
            player.Position = Collision.Move(Map, at, PlayerRadius, back * (radius + PlayerRadius + 0.2f), passable: DoorsFor(player));
            var look = at - player.Position;
            if (look.LengthSquared > 1e-6f) player.Facing = look.Normalized;
            if (Vec2.Distance(start, player.Position) > 1e-4f) player.Corrections++;
        }

        void ShadowStep(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            var state = player.Rogue;
            var (enemy, boss) = NearestToward(player, aim, skill.Range);
            if (enemy == null && boss == null)
            {
                // Nothing to step to: nothing happens and nothing is spent.
                player.Mana += player.ManaCost(skill);
                player.SetCooldown(slot, 0);
                return;
            }
            if (enemy != null) StepBehind(player, enemy.Position, enemy.Facing, enemy.Definition.Radius);
            else StepBehind(player, boss.Position, boss.Facing, boss.Definition.Radius);
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
            if (player.Forked(skill, SkillForkRules.Ambush)) Hide(player, Ticks(AmbushSeconds));
            if (player.Forked(skill, SkillForkRules.DoubleStep))
            {
                if (state.StepTicks > 0)
                {
                    // The second step: the wait starts now.
                    state.StepTicks = 0;
                    state.StepSlot = -1;
                }
                else
                {
                    state.StepTicks = Ticks(DoubleStepSeconds);
                    state.StepSlot = slot;
                    player.SetCooldown(slot, 0);
                }
            }
        }

        void SmokeBomb(Player player, SkillDefinition skill, int slot)
        {
            float damage = RollSkill(player, skill, out bool critical);
            float radius = player.RadiusOf(skill);
            int blind = Ticks(SmokeBlindSeconds);
            // Blinded before the blow, so one it wakes is not provoked and a slime it splits leaves blind halves. As far as
            // the blow reaches (StrikeArc counts the rogue's body too: the web check saw an edge slime struck but not blind).
            foreach (var enemy in _enemies)
                if (!enemy.IsDead && Vec2.Distance(enemy.Position, player.Position) <= radius + enemy.Definition.Radius + PlayerRadius)
                    _blinded[enemy.Id] = Math.Max(_blinded.TryGetValue(enemy.Id, out int left) ? left : 0, blind);
            var struck = StrikeArc(player, radius, 360, damage, critical, slot + 1, player.ContextFor(skill), knockback: false);
            foreach (var enemy in _enemies)
            {
                if (enemy.IsDead || !_blinded.ContainsKey(enemy.Id)) continue;
                // Whatever it was at (chasing, winding up, mid-leap, resting after a blow), it loses its mark and a blow
                // begun is not landed (the web check: slimes mid-pounce kept theirs).
                if (enemy.State != EnemyState.Idle || enemy.TargetId != 0)
                {
                    enemy.State = EnemyState.Idle;
                    enemy.TargetId = 0;
                }
            }
            // A boss only picks again, from those not hidden.
            foreach (var boss in _bosses)
                if (!boss.IsDead && Vec2.Distance(boss.Meet(player.Position), player.Position) <= radius + boss.Definition.Radius) boss.TargetId = 0;
            if (player.Forked(skill, SkillForkRules.ToxicSmoke))
                foreach (var (id, amount) in struck) Poison(player, id, amount * ToxicSmokeShare, slot + 1, false);
            if (player.Forked(skill, SkillForkRules.ThickSmoke))
                _smokes.Add((player.Id, player.Position, radius, Ticks(ThickSmokeSeconds) + player.DurationFor(skill) - Ticks(skill.Duration)));
            else Pass(ShownKind.Smoke, player.Id, player.Position, radius: radius, ticks: blind);
        }

        void Rend(Player player, SkillDefinition skill, int slot)
        {
            float damage = RollSkill(player, skill, out bool critical);
            var struck = StrikeArc(player, player.RadiusOf(skill), RendArc, damage, critical, slot + 1, player.ContextFor(skill), knockback: false);
            int most = player.Forked(skill, SkillForkRules.Lacerate) ? LacerateStacks : WoundStacks;
            bool burst = player.Forked(skill, SkillForkRules.Hemorrhage);
            int beats = Math.Max(1, (int)MathF.Round(player.DurationFor(skill) / (float)Ticks(VenomBeatSeconds)));
            foreach (var (id, amount) in struck)
            {
                var wound = _venoms.FirstOrDefault(v => v.Wound && v.Owner == player.Id && v.Target == id);
                if (wound != null && burst)
                {
                    float rest = wound.PerBeat * wound.BeatsLeft * HemorrhageShare;
                    _venoms.Remove(wound);
                    TickOn(player, id, rest, slot + 1);
                    wound = null;
                }
                if (TargetAt(id) == null) continue;
                int stacks = wound == null ? 1 : Math.Min(most, wound.Stacks + 1);
                if (wound != null) _venoms.Remove(wound);
                _venoms.Add(new Venom
                {
                    Owner = player.Id, Target = id, Cause = slot + 1, PerBeat = amount * WoundShare / beats * stacks, BeatsLeft = beats,
                    Beat = Ticks(VenomBeatSeconds), Stacks = stacks, Wound = true, LastAt = TargetAt(id).Value,
                });
            }
        }

        void ShadowClone(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            Summon(player, skill, slot, aim);
            int ticks = player.DurationFor(skill);
            var clones = _minions.Where(m => m.OwnerId == player.Id && m.Slot == slot).ToList();
            if (clones.Count > 0)
                foreach (var enemy in _enemies)
                {
                    if (enemy.IsDead || enemy.Away || Vec2.Distance(enemy.Position, player.Position) > CloneDrawReach + enemy.Definition.Radius) continue;
                    var clone = clones.OrderBy(c => Vec2.Distance(c.Position, enemy.Position)).ThenBy(c => c.Id).First();
                    Taunt(enemy, clone.Id, ticks);
                }
            if (player.Forked(skill, SkillForkRules.CloneVanish)) Hide(player, Ticks(CloneVanishSeconds));
        }

        void Assassinate(Player player, SkillDefinition skill, int slot)
        {
            float damage = RollSkill(player, skill, out bool critical);
            float line = player.Forked(skill, SkillForkRules.Reaper) ? ReaperLine : AssassinateLine;
            bool killed = false;
            foreach (var enemy in _enemies.ToList())
            {
                if (enemy.IsDead || enemy.Away) continue;
                if (!Combat.InArc(player.Position, player.Facing, enemy.Position, enemy.Definition.Radius, player.RadiusOf(skill), AssassinateArc)) continue;
                // Under the line, a monster dies outright.
                HitEnemy(player, enemy, damage, critical, player.Position, player.ContextFor(skill), slot + 1, knockback: false,
                    execute: enemy.Health <= enemy.MaxHealth * line);
                if (enemy.IsDead) killed = true;
            }
            foreach (var boss in _bosses)
            {
                if (boss.IsDead || !Combat.InArc(player.Position, player.Facing, boss.Meet(player.Position, player.Facing), boss.Definition.Radius, player.RadiusOf(skill), AssassinateArc)) continue;
                HitBoss(player, boss, damage, critical, player.ContextFor(skill), slot + 1);
                if (boss.IsDead) killed = true;
            }
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position + player.Facing));
            if (killed && player.Forked(skill, SkillForkRules.VanishAgain)) player.Rogue.RehideTicks = Ticks(VanishAgainSeconds);
        }

        void MarkForDeath(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            var (enemy, boss) = NearestToward(player, aim, skill.Range);
            int id = enemy?.Id ?? boss?.Id ?? 0;
            if (id == 0)
            {
                player.Mana += player.ManaCost(skill);
                player.SetCooldown(slot, 0);
                return;
            }
            bool sentence = player.Forked(skill, SkillForkRules.DeathSentence);
            _deathMarks[id] = new DeathMark
            {
                Owner = player.Id, Ticks = player.DurationFor(skill), Share = sentence ? SentenceShare : DeathMarkShare,
                Jumps = player.Forked(skill, SkillForkRules.MarkJump), LastAt = TargetAt(id).Value,
            };
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: TargetAt(id).Value));
        }

        // 그림자 처형: the marked first, then the lowest in health, up to the count; few, and the rest goes again round them.
        void ShadowExecution(Player player, SkillDefinition skill, int slot)
        {
            var state = player.Rogue;
            float reach = player.RadiusOf(skill);
            var targets = new List<(int Id, bool Marked, float Share)>();
            foreach (var enemy in _enemies)
                if (!enemy.IsDead && !enemy.Away && Vec2.Distance(enemy.Position, player.Position) <= reach + enemy.Definition.Radius)
                    targets.Add((enemy.Id, _deathMarks.ContainsKey(enemy.Id), enemy.Health / Math.Max(1, enemy.MaxHealth)));
            foreach (var boss in _bosses)
                if (!boss.IsDead && boss.CountedFor.Contains(player.Id) && Vec2.Distance(boss.Meet(player.Position), player.Position) <= reach + boss.Definition.Radius)
                    targets.Add((boss.Id, _deathMarks.ContainsKey(boss.Id), boss.Health / Math.Max(1, boss.MaxHealth)));
            state.Executions.Clear();
            if (targets.Count == 0) return;
            int count = Math.Max(1, player.CountOf(skill));
            state.Executions.AddRange(targets.OrderByDescending(t => t.Marked).ThenBy(t => t.Share).ThenBy(t => t.Id).Take(count).Select(t => t.Id));
            state.ExecLeft = count;
            state.ExecNext = 0;
            float damage = RollSkill(player, skill, out bool critical);
            state.ExecDamage = damage / count;
            state.ExecCritical = critical;
            state.ExecBeat = 0;
            ExecuteNext(player, slot);
        }

        void ExecuteNext(Player player, int slot)
        {
            var state = player.Rogue;
            while (state.ExecLeft > 0 && state.Executions.Count > 0)
            {
                if (state.ExecNext >= state.Executions.Count) state.ExecNext = 0;
                int id = state.Executions[state.ExecNext];
                var tags = player.Ultimate != null ? player.ContextFor(player.Ultimate) : SkillTag.Melee;
                var enemy = FindEnemy(id);
                if (enemy != null && !enemy.IsDead && !enemy.Away)
                {
                    StepBehind(player, enemy.Position, enemy.Facing, enemy.Definition.Radius);
                    HitEnemy(player, enemy, state.ExecDamage, state.ExecCritical, player.Position, tags, slot + 1, knockback: false,
                        execute: enemy.Health <= enemy.MaxHealth * ExecuteLine);
                    _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: enemy.Position));
                    Struck(state);
                    return;
                }
                var boss = FindBoss(id);
                if (boss != null && !boss.IsDead)
                {
                    StepBehind(player, boss.Position, boss.Facing, boss.Definition.Radius);
                    HitBoss(player, boss, state.ExecDamage, state.ExecCritical, tags, slot + 1);
                    _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: boss.Position));
                    Struck(state);
                    return;
                }
                // Gone: its strikes go to the others.
                state.Executions.RemoveAt(state.ExecNext);
            }
            state.Executions.Clear();
            state.ExecLeft = 0;
        }

        void Struck(RogueState state)
        {
            state.ExecLeft--;
            state.ExecNext++;
            state.ExecBeat = Ticks(ExecuteBeatSeconds);
            if (state.ExecLeft <= 0) state.Executions.Clear();
        }

        void SmokeStorm(Player player, SkillDefinition skill, int slot)
        {
            var state = player.Rogue;
            state.StormAt = player.Position;
            state.StormRadius = player.RadiusOf(skill);
            state.StormTicks = player.DurationFor(skill);
            state.StormBeat = 0;
            state.StormDamage = RollSkill(player, skill, out bool critical) / StormBeats;
            state.StormCritical = critical;
            state.StormSlot = slot;
            player.Concealed = true;
        }

        // A roll with 회피 숙련: hidden through it and a while after; 반격 본능 makes the first blow after it critical.
        void RogueRolled(Player player)
        {
            if (!IsRogue(player)) return;
            var mastery = KnownRule(player, SkillRuleNames.EvasionMastery);
            if (mastery == null) return;
            float after = player.Forked(mastery, SkillForkRules.LongShadow) ? LongShadowSeconds : EvasionAfterSeconds;
            Hide(player, player.RollTicks + Ticks(after));
            if (player.Forked(mastery, SkillForkRules.CounterInstinct))
                player.Rogue.CounterTicks = player.RollTicks + Ticks(CounterInstinctSeconds);
            CuePassive(player, mastery);
        }

        // At the end of a tick: those who struck from hiding come out.
        void RevealRogues()
        {
            foreach (var player in _players)
            {
                var state = player.Rogue;
                if (!state.Revealing) continue;
                Reveal(player);
                if (state.RehideTicks > 0)
                {
                    Hide(player, state.RehideTicks);
                    state.RehideTicks = 0;
                }
            }
        }

        // Once a tick: the hiding running out, the poisons and wounds, the blinded, the clouds, the marks, the storm, 그림자 처형.
        void UpdateRogue()
        {
            UpdateVenoms();
            foreach (var player in _players)
            {
                var state = player.Rogue;
                if (!IsRogue(player))
                {
                    if (state.HideTicks > 0 || state.StormTicks > 0 || state.Executions.Count > 0) state.Clear();
                    player.Concealed = Concealment(player);
                    continue;
                }
                if (player.IsDead)
                {
                    if (state.HideTicks > 0) Reveal(player);
                    state.StormTicks = 0;
                    state.Executions.Clear();
                    player.Concealed = false;
                    continue;
                }
                if (state.HideTicks > 0 && --state.HideTicks == 0) Reveal(player);
                if (state.RehideTicks > 0 && !state.Revealing)
                {
                    Hide(player, state.RehideTicks);
                    state.RehideTicks = 0;
                }
                if (state.CounterTicks > 0) state.CounterTicks--;
                if (state.StepTicks > 0 && --state.StepTicks == 0 && state.StepSlot >= 0 && state.StepSlot < player.Skills.Count)
                {
                    // The second step went unused: the wait starts now.
                    player.StartCooldown(state.StepSlot);
                    state.StepSlot = -1;
                }
                StormBeat(player);
                if (state.Executions.Count > 0 && --state.ExecBeat <= 0) ExecuteNext(player, ClassRules.UltimateSlot);
                int left = state.StormTicks > 0 ? Math.Max(state.HideTicks, state.StormTicks) : state.HideTicks;
                player.MechanicValue = Math.Min(ClassMechanics.StealthMax, (left + Ticks(0.1f) - 1) / Math.Max(1, Ticks(0.1f)));
                player.Concealed = Concealment(player);
            }
            for (int i = _smokes.Count - 1; i >= 0; i--)
            {
                var smoke = _smokes[i];
                if (--smoke.Ticks <= 0) _smokes.RemoveAt(i);
                else _smokes[i] = smoke;
            }
            if (_blinded.Count > 0)
                foreach (var id in _blinded.Keys.ToList())
                    if (--_blinded[id] <= 0 || FindEnemy(id) == null) _blinded.Remove(id);
            UpdateMarks();
        }

        // 연막 폭풍: a beat every StormBeatSeconds on everyone in it; the monsters in it notice no one.
        void StormBeat(Player player)
        {
            var state = player.Rogue;
            if (state.StormTicks <= 0) return;
            foreach (var enemy in _enemies)
                if (!enemy.IsDead && Vec2.Distance(enemy.Position, state.StormAt) <= state.StormRadius + enemy.Definition.Radius)
                    _blinded[enemy.Id] = Math.Max(_blinded.TryGetValue(enemy.Id, out int blind) ? blind : 0, 2);
            if (state.StormBeat <= 0)
            {
                state.StormBeat = Ticks(StormBeatSeconds);
                var tags = player.Ultimate != null ? player.ContextFor(player.Ultimate) : SkillTag.Melee;
                HitArea(player, state.StormAt, state.StormRadius, state.StormDamage, state.StormCritical, ClassRules.UltimateSlot + 1, tags, knockback: false);
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: ClassRules.UltimateSlot, position: state.StormAt));
            }
            state.StormBeat--;
            state.StormTicks--;
        }

        void UpdateVenoms()
        {
            for (int i = _venoms.Count - 1; i >= 0; i--)
            {
                if (i >= _venoms.Count) continue;
                var venom = _venoms[i];
                var at = TargetAt(venom.Target);
                var owner = FindPlayer(venom.Owner);
                if (at == null || owner == null)
                {
                    _venoms.RemoveAt(i);
                    // 번지는 독: a poisoned monster that falls passes what was left of it on.
                    if (at == null && owner != null && venom.Spreads && !venom.Wound && venom.BeatsLeft > 0) Spread(owner, venom);
                    continue;
                }
                venom.LastAt = at.Value;
                if (--venom.Beat > 0) continue;
                venom.Beat = Ticks(VenomBeatSeconds);
                venom.BeatsLeft--;
                TickOn(owner, venom.Target, venom.PerBeat, venom.Cause, venom.Wound ? SkillTag.None : SkillTag.Poison);
                if (venom.BeatsLeft <= 0) _venoms.Remove(venom);
            }
        }

        void Spread(Player owner, Venom venom)
        {
            foreach (var enemy in _enemies.ToList())
            {
                if (enemy.IsDead || enemy.Id == venom.Target || Vec2.Distance(enemy.Position, venom.LastAt) > SpreadReach + enemy.Definition.Radius) continue;
                if (_venoms.Any(v => !v.Wound && v.Owner == owner.Id && v.Target == enemy.Id)) continue;
                _venoms.Add(new Venom
                {
                    Owner = venom.Owner, Target = enemy.Id, Cause = venom.Cause, PerBeat = venom.PerBeat, BeatsLeft = venom.BeatsLeft,
                    Beat = Ticks(VenomBeatSeconds), Stacks = 1, Spreads = true, LastAt = enemy.Position,
                });
            }
        }

        // Damage that ticks on: neither grown again nor ending the hiding.
        void TickOn(Player owner, int targetId, float amount, int cause, SkillTag tags = SkillTag.None)
        {
            if (amount <= 0) return;
            var enemy = FindEnemy(targetId);
            if (enemy != null && !enemy.IsDead)
            {
                HitEnemy(owner, enemy, amount, false, enemy.Position, tags, cause, knockback: false, thorns: true);
                return;
            }
            var boss = FindBoss(targetId);
            if (boss != null && !boss.IsDead) HitBoss(owner, boss, amount, false, tags, cause, thorns: true);
        }

        void UpdateMarks()
        {
            if (_deathMarks.Count == 0) return;
            foreach (var id in _deathMarks.Keys.ToList())
            {
                var mark = _deathMarks[id];
                var at = TargetAt(id);
                if (at == null)
                {
                    _deathMarks.Remove(id);
                    var owner = FindPlayer(mark.Owner);
                    if (owner == null) continue;
                    // The marked fell: the rogue's 은신 is ready at once.
                    for (int slot = 0; slot < owner.Skills.Count; slot++)
                        if (owner.Skills[slot].Rule == SkillRuleNames.Stealth && !owner.HasBuff(slot)) owner.SetCooldown(slot, 0);
                    if (mark.Jumps)
                    {
                        var next = _enemies.Where(e => !e.IsDead && !e.Away && !_deathMarks.ContainsKey(e.Id)
                                && Vec2.Distance(e.Position, mark.LastAt) <= MarkJumpReach + e.Definition.Radius)
                            .OrderBy(e => Vec2.Distance(e.Position, mark.LastAt)).ThenBy(e => e.Id).FirstOrDefault();
                        var markSkill = owner.Skills.FirstOrDefault(s => s.Rule == SkillRuleNames.DeathMark);
                        if (next != null && markSkill != null)
                            _deathMarks[next.Id] = new DeathMark
                            {
                                Owner = mark.Owner, Ticks = owner.DurationFor(markSkill), Share = mark.Share, Jumps = true, LastAt = next.Position,
                            };
                    }
                    continue;
                }
                mark.LastAt = at.Value;
                if (--mark.Ticks <= 0) _deathMarks.Remove(id);
            }
        }

        // Marked ones, for screens (the ids).
        public IEnumerable<int> DeathMarked => _deathMarks.Keys;

        static void ClearRogue(Player player)
        {
            player.Rogue.Clear();
            player.Concealed = false;
        }
    }
}
