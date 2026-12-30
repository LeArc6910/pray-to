using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // A hunter's moment (World.Hunter.cs): the host's alone, never saved.
    public sealed class HunterState
    {
        // Toward the next trap in the bag (1 a whole one), and whether the bag was filled since they last rose.
        internal float Bag;
        internal bool Packed;
        // 거두는 사격 gives one trap back a use.
        internal bool Hooked;

        internal void Clear()
        {
            Bag = 0;
            Packed = false;
            Hooked = false;
        }
    }

    // The hunter (Docs/ClassW3/hunter.md): traps that bind what steps on them and keep monsters off. The bag fills by itself;
    // each trap takes one from it. What a trap or a net caught takes more from everyone's blows for a while. Bosses are
    // caught but never bound, drawn or fooled. Only the host's simulation runs it.
    public sealed partial class World
    {
        public const string HunterId = "hunter";
        public const float BagSeconds = 3.5f;
        public const float TrapperPace = 1.3f;
        public const float TrapperMore = 0.2f;
        public const float InstinctPace = 2;
        public const float CaughtSeconds = 6;
        public const float CaughtBossSeconds = 4;
        public const float CaughtShare = 0.12f;
        public const float TrapperCaughtShare = 0.18f;
        public const float HuntedMore = 0.4f;
        public const int MaxTraps = 5;
        public const float TrapArmSeconds = 0.3f;
        public const float StepReach = 0.7f;
        public const float BigStepReach = 1.3f;
        public const float SnareBindSeconds = 2.5f;
        public const float ToughBindSeconds = 1.5f;
        public const float BearBindSeconds = 1.5f;
        public const float DragReach = 3;
        public const float RustyMore = 2;
        public const float ChainReach = 3;
        // 덫 놓고 구르기 and 덫 미끼 leave snares of this damage; 곰덫 섞기's middle one is so much harder than the rest.
        public const float LeftSnareDamage = 200;
        public const float MixedBearMore = 1.8f;
        public const float VolleyArc = 70;
        public const float NetBindSeconds = 1.5f;
        public const float HeavyNetSeconds = 1;
        public const float FenceAhead = 2;
        public const float FenceLength = 4;
        public const float LongFenceLength = 6.5f;
        public const float PoisonFenceShare = 0.8f;
        public const float DecoyHealth = 0.8f;
        public const float DecoyBlastRadius = 2.5f;
        public const float DecoySide = 1.4f;
        public const float FieldBeatSeconds = 0.5f;
        public const float FieldBindSeconds = 1.5f;
        public const float DriveSeconds = 1.5f;
        public const float DriveSpeed = 6;
        public const float DriveJaws = 3;

        internal enum TrapKind : byte
        {
            Snare,
            Bear,
            Blast,
        }

        internal sealed class LaidTrap
        {
            internal int Id;
            internal int Owner;
            internal int Slot;
            internal SkillDefinition Skill;
            internal TrapKind Kind;
            internal Vec2 At;
            internal int Arm;
            internal int Ticks;
            internal int Span;
            internal float Reach;
            internal float Radius;
            internal float Damage;
            internal bool Critical;
        }

        internal sealed class Decoy
        {
            internal int Id;
            internal int Owner;
            internal int Slot;
            internal SkillDefinition Skill;
            internal Vec2 At;
            internal float Radius;
            internal float Health;
            internal float Full;
            internal int Ticks;
            internal int Span;
        }

        // 사냥터, and 몰이 until its jaws close.
        internal sealed class HuntGround
        {
            internal int Owner;
            internal int Slot;
            internal SkillDefinition Skill;
            internal bool Drive;
            internal Vec2 At;
            internal float Radius;
            internal int Ticks;
            internal int Span;
            internal int Beat;
            internal readonly HashSet<int> Bitten = new HashSet<int>();
        }

        readonly List<LaidTrap> _laid = new List<LaidTrap>();
        readonly List<Decoy> _decoys = new List<Decoy>();
        readonly List<HuntGround> _huntGrounds = new List<HuntGround>();
        readonly Dictionary<int, (int Ticks, float Share)> _caught = new Dictionary<int, (int, float)>();

        // The traps laid, for the tests and playtests.
        public int SnareCount => _laid.Count;
        public IEnumerable<Vec2> SnareSpots => _laid.Select(t => t.At);
        internal IReadOnlyList<LaidTrap> LaidTraps => _laid;
        internal IReadOnlyList<Decoy> Decoys => _decoys;
        internal IReadOnlyList<HuntGround> HuntGrounds => _huntGrounds;
        public int CaughtCount => _caught.Count;

        static bool IsHunter(Player player) => player?.Mechanic?.Id == ClassMechanics.TrapBag;

        // The traps a skill takes from the bag.
        public static int TrapCost(string rule) => rule switch
        {
            SkillRuleNames.Snare => 1,
            SkillRuleNames.BearTrap => 1,
            SkillRuleNames.BlastTrap => 1,
            SkillRuleNames.TrapVolley => 2,
            _ => 0,
        };

        static bool CanUseHunter(Player player, SkillDefinition skill) => !IsHunter(player) || player.MechanicValue >= TrapCost(skill.Rule);

        void Catch(Player player, int id)
        {
            float share = KnowsPassive(player, SkillRuleNames.Trapper) ? TrapperCaughtShare : CaughtShare;
            int ticks = Ticks(FindBoss(id) != null ? CaughtBossSeconds : CaughtSeconds);
            _caught[id] = _caught.TryGetValue(id, out var old) ? (Math.Max(old.Ticks, ticks), Math.Max(old.Share, share)) : (ticks, share);
        }

        float CaughtFactor(int id) => _caught.Count > 0 && _caught.TryGetValue(id, out var caught) ? 1 + caught.Share : 1;

        // 사냥꾼의 사격 at what is caught.
        float HunterDealt(Player player, int id, int cause) =>
            _caught.Count > 0 && CauseSkill(player, cause)?.Rule == SkillRuleNames.HuntersShot && _caught.ContainsKey(id) ? 1 + HuntedMore : 1;

        static void Bind(Enemy enemy, float seconds)
        {
            if (enemy != null && !enemy.IsDead) enemy.Afflictions.StunTicks = Math.Max(enemy.Afflictions.StunTicks, Ticks(seconds));
        }

        // What a hunter's skill does (Perform calls it); false for one it leaves to the usual (사냥꾼의 사격, 그물 던지기, 사냥 본능).
        bool PerformHunter(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            SpendPoints(player, ClassMechanics.TrapBag, TrapCost(skill.Rule));
            switch (skill.Rule)
            {
                case SkillRuleNames.Snare:
                case SkillRuleNames.BearTrap:
                case SkillRuleNames.BlastTrap:
                {
                    var kind = skill.Rule == SkillRuleNames.Snare ? TrapKind.Snare : skill.Rule == SkillRuleNames.BearTrap ? TrapKind.Bear : TrapKind.Blast;
                    float damage = RollSkill(player, skill, out bool critical);
                    LayTrap(player, skill, slot, kind, GroundSpot(player, aim, skill.Range), damage, critical);
                    return true;
                }
                case SkillRuleNames.TrapVolley:
                {
                    int count = player.CountOf(skill);
                    bool mixed = player.Forked(skill, SkillForkRules.MixedTraps);
                    for (int i = 0; i < count; i++)
                    {
                        float degrees = count == 1 ? 0 : (i / (count - 1f) - 0.5f) * VolleyArc * (count > 3 ? 1.5f : 1);
                        bool bear = mixed && i == count / 2;
                        float damage = RollSkill(player, skill, out bool critical) * (bear ? MixedBearMore : 1);
                        LayTrap(player, skill, slot, bear ? TrapKind.Bear : TrapKind.Snare,
                            GroundSpot(player, Rotate(player.Facing, degrees * MathF.PI / 180f) * skill.Range, skill.Range), damage, critical);
                    }
                    return true;
                }
                case SkillRuleNames.HuntersShot:
                    player.Hunter.Hooked = false;
                    return false;
                case SkillRuleNames.ThornFence:
                {
                    var fence = RaiseBarrier(player, skill, slot, true, player.Position + player.Facing * FenceAhead,
                        player.Forked(skill, SkillForkRules.LongFence) ? LongFenceLength : FenceLength, 1);
                    fence.Damage = RollSkill(player, skill, out bool critical);
                    fence.Critical = critical;
                    return true;
                }
                case SkillRuleNames.Decoy:
                {
                    var at = GroundSpot(player, aim, skill.Range);
                    float health = player.Stats.MaxHealth * DecoyHealth;
                    _decoys.Add(new Decoy
                    {
                        Id = _nextId++, Owner = player.Id, Slot = slot, Skill = skill, At = at, Radius = player.RadiusOf(skill), Health = health, Full = health,
                        Ticks = player.DurationFor(skill), Span = player.DurationFor(skill),
                    });
                    if (player.Forked(skill, SkillForkRules.TrapDecoy))
                        foreach (int side in new[] { -1, 1 })
                            LeaveSnare(player, skill, slot, Collision.Move(Map, at, 0.2f, new Vec2(-player.Facing.Y, player.Facing.X) * (side * DecoySide)));
                    return true;
                }
                case SkillRuleNames.HunterRoll:
                {
                    var start = player.Position;
                    Dash(player, skill, slot);
                    if (SpendPoints(player, ClassMechanics.TrapBag, 1) < 1) return true;
                    LeaveSnare(player, skill, slot, start);
                    if (player.Forked(skill, SkillForkRules.DoubleSnare)) LeaveSnare(player, skill, slot, (start + player.Position) * 0.5f);
                    return true;
                }
                case SkillRuleNames.HuntingField:
                case SkillRuleNames.DriveHunt:
                {
                    bool drive = skill.Rule == SkillRuleNames.DriveHunt;
                    int ticks = drive ? Ticks(DriveSeconds) : player.DurationFor(skill);
                    _huntGrounds.Add(new HuntGround
                    {
                        Owner = player.Id, Slot = slot, Skill = skill, Drive = drive, At = GroundSpot(player, aim, skill.Range), Radius = player.RadiusOf(skill),
                        Ticks = ticks, Span = ticks, Beat = Ticks(FieldBeatSeconds) / 2,
                    });
                    return true;
                }
                default:
                    return false;
            }
        }

        void LeaveSnare(Player player, SkillDefinition skill, int slot, Vec2 at)
        {
            float damage = RollShare(player, skill, LeftSnareDamage, out bool critical);
            LayTrap(player, skill, slot, TrapKind.Snare, at, damage, critical);
        }

        void LayTrap(Player player, SkillDefinition skill, int slot, TrapKind kind, Vec2 at, float damage, bool critical)
        {
            bool big = player.Forked(skill, SkillForkRules.BigTrap);
            _laid.Add(new LaidTrap
            {
                Id = _nextId++, Owner = player.Id, Slot = slot, Skill = skill, Kind = kind, At = at, Arm = Ticks(TrapArmSeconds),
                Ticks = Ticks(TrapSeconds), Span = Ticks(TrapSeconds), Reach = big ? BigStepReach : StepReach,
                Radius = kind == TrapKind.Blast || big ? player.RadiusOf(skill) : 1,
                Damage = damage * (KnowsPassive(player, SkillRuleNames.Trapper) ? 1 + TrapperMore : 1), Critical = critical,
            });
            var mine = _laid.Where(t => t.Owner == player.Id).ToList();
            for (int i = 0; i < mine.Count - MaxTraps; i++) _laid.Remove(mine[i]);
        }

        public const float TrapSeconds = 30;

        // A trap something stepped on: 끌어당기는 올가미 draws first, then it strikes, catches and binds what it holds.
        void SpringTrap(Player owner, LaidTrap trap)
        {
            var skill = trap.Skill;
            bool binds = trap.Kind != TrapKind.Blast;
            if (owner.Forked(skill, SkillForkRules.DragSnare)) Pull(trap.At, DragReach);
            Pass(ShownKind.TrapSprung, owner.Id, trap.At, radius: trap.Radius, ticks: Ticks(SprungSeconds), value: (byte)trap.Kind);
            float bind = trap.Kind == TrapKind.Bear ? BearBindSeconds : SnareBindSeconds + (owner.Forked(skill, SkillForkRules.ToughSnare) ? ToughBindSeconds : 0);
            var tags = owner.ContextFor(skill);
            foreach (var body in BodiesNear(trap.At, trap.Radius))
            {
                // Caught first: the trap's own blow is the first it makes harder.
                Catch(owner, body.Id);
                if (body.Enemy != null) HitEnemy(owner, body.Enemy, trap.Damage, trap.Critical, trap.At, tags, trap.Slot + 1, knockback: !binds);
                else HitBoss(owner, body.Boss, trap.Damage, trap.Critical, tags, trap.Slot + 1);
                if (binds) Bind(body.Enemy, bind);
                if (trap.Kind == TrapKind.Bear)
                    StartBleed(owner, body.Id, (int)(trap.Damage * (owner.Forked(skill, SkillForkRules.RustyTeeth) ? RustyMore : 1)), trap.Slot + 1);
            }
            if (trap.Kind != TrapKind.Blast) return;
            LeaveZone(owner, skill, trap.Slot + 1, trap.At, trap.Damage, trap.Critical, tags);
            if (!owner.Forked(skill, SkillForkRules.ChainBlast)) return;
            foreach (var other in _laid.Where(t => t.Owner == trap.Owner && Vec2.Distance(t.At, trap.At) <= ChainReach).ToList())
                if (_laid.Remove(other)) SpringTrap(owner, other);
        }

        // One more in the 덫 주머니; the last of them is where 덫꾼, known, shows.
        void GainTrap(Player player)
        {
            if (player.MechanicValue >= ClassMechanics.TrapBagMax) return;
            player.MechanicValue++;
            if (player.MechanicValue == ClassMechanics.TrapBagMax && KnownRule(player, SkillRuleNames.Trapper) is SkillDefinition trapper)
                CuePassive(player, trapper);
        }

        // What a net does to what it falls on, and the traps a caught monster gives back (거두는 사격).
        void HunterStruck(Player player, Enemy enemy, Boss boss, int amount, int cause)
        {
            var skill = CauseSkill(player, cause);
            if (skill == null) return;
            int id = enemy?.Id ?? boss.Id;
            if (skill.Rule == SkillRuleNames.HuntersShot)
            {
                if (player.Hunter.Hooked || !IsHunter(player) || !_caught.ContainsKey(id) || !player.Forked(skill, SkillForkRules.HookShot)) return;
                player.Hunter.Hooked = true;
                GainTrap(player);
                return;
            }
            if (skill.Rule != SkillRuleNames.NetThrow || (enemy?.IsDead ?? boss.IsDead)) return;
            Catch(player, id);
            if (player.Forked(skill, SkillForkRules.ThornNet)) StartBleed(player, id, amount, cause);
            if (enemy == null) return;
            float bind = NetBindSeconds + (player.Forked(skill, SkillForkRules.HeavyNet) ? HeavyNetSeconds : 0);
            Bind(enemy, bind);
            Hobble(id, Ticks(bind) + player.DurationFor(skill));
        }

        void FencePricks(Player owner, Barrier fence, int id, Vec2 at)
        {
            if (owner == null) return;
            var tags = owner.ContextFor(fence.Skill);
            int cause = fence.Slot + 1;
            if (FindEnemy(id) is Enemy enemy) HitEnemy(owner, enemy, fence.Damage, fence.Critical, at, tags, cause, knockback: false);
            else if (FindBoss(id) is Boss boss) HitBoss(owner, boss, fence.Damage, fence.Critical, tags, cause);
            if (owner.Forked(fence.Skill, SkillForkRules.PoisonFence)) Poison(owner, id, fence.Damage * PoisonFenceShare, cause, false);
        }

        Decoy DecoyOf(int id) => _decoys.FirstOrDefault(d => d.Id == id);

        void HurtDecoy(Decoy decoy, Enemy enemy)
        {
            decoy.Health -= enemy.Damage;
            _events.Add(new SimEvent(SimEventType.Hit, enemy.Id, decoy.Id, (int)enemy.Damage));
        }

        void DecoyGone(Decoy decoy)
        {
            _decoys.Remove(decoy);
            var owner = FindPlayer(decoy.Owner);
            if (owner == null || !owner.Forked(decoy.Skill, SkillForkRules.BlastDecoy)) return;
            float damage = RollSkill(owner, decoy.Skill, out bool critical);
            _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: decoy.Slot, position: decoy.At));
            HitArea(owner, decoy.At, DecoyBlastRadius, damage, critical, decoy.Slot + 1, owner.ContextFor(decoy.Skill) | SkillTag.Fire);
        }

        void ClearHunter(Player player)
        {
            player.Hunter.Clear();
            if (IsHunter(player)) player.MechanicValue = 0;
        }

        // Once a tick: the bags, the traps, the decoys, the hunting grounds and what is caught.
        void UpdateHunter()
        {
            foreach (var player in _players)
            {
                if (player.IsDead || !IsHunter(player)) continue;
                var state = player.Hunter;
                if (!state.Packed)
                {
                    state.Packed = true;
                    player.MechanicValue = ClassMechanics.TrapBagMax;
                }
                if (player.MechanicValue >= ClassMechanics.TrapBagMax)
                {
                    state.Bag = 0;
                    continue;
                }
                float pace = KnowsPassive(player, SkillRuleNames.Trapper) ? TrapperPace : 1;
                if (RuleOn(player, SkillRuleNames.HuntingInstinct) is SkillDefinition instinct && player.Forked(instinct, SkillForkRules.TrapInstinct)) pace *= InstinctPace;
                state.Bag += pace / Ticks(BagSeconds);
                if (state.Bag < 1) continue;
                state.Bag -= 1;
                GainTrap(player);
            }
            foreach (var trap in _laid.ToList())
            {
                if (!_laid.Contains(trap)) continue;
                var owner = FindPlayer(trap.Owner);
                if (owner == null || --trap.Ticks <= 0)
                {
                    _laid.Remove(trap);
                    continue;
                }
                if (trap.Arm > 0) trap.Arm--;
                else if (BodiesNear(trap.At, trap.Reach).Count > 0)
                {
                    _laid.Remove(trap);
                    SpringTrap(owner, trap);
                }
            }
            foreach (var decoy in _decoys.ToList())
            {
                if (--decoy.Ticks <= 0 || decoy.Health <= 0 || FindPlayer(decoy.Owner) == null)
                {
                    DecoyGone(decoy);
                    continue;
                }
                // Whatever comes near while it stands is fooled as well.
                if (decoy.Ticks % 5 != 0 && decoy.Ticks != decoy.Span - 1) continue;
                foreach (var enemy in _enemies)
                    if (!enemy.IsDead && !enemy.Away && enemy.TauntBy != decoy.Id && Vec2.Distance(enemy.Position, decoy.At) <= decoy.Radius + enemy.Definition.Radius)
                        Taunt(enemy, decoy.Id, decoy.Ticks);
            }
            foreach (var ground in _huntGrounds.ToList())
            {
                var owner = FindPlayer(ground.Owner);
                if (owner == null) _huntGrounds.Remove(ground);
                else if (ground.Drive) UpdateDrive(owner, ground);
                else UpdateField(owner, ground);
            }
            if (_caught.Count > 0)
                foreach (int id in _caught.Keys.ToList())
                {
                    var caught = _caught[id];
                    if (--caught.Ticks <= 0 || AfflictionsOf(id) == null) _caught.Remove(id);
                    else _caught[id] = caught;
                }
        }

        void UpdateField(Player owner, HuntGround ground)
        {
            if (--ground.Beat <= 0)
            {
                ground.Beat = Ticks(FieldBeatSeconds);
                float beats = ground.Span / (float)Ticks(FieldBeatSeconds);
                float damage = RollSkill(owner, ground.Skill, out bool critical) / beats * (KnowsPassive(owner, SkillRuleNames.Trapper) ? 1 + TrapperMore : 1);
                Strike(owner, ground, ground.Radius, damage, critical, FieldBindSeconds, once: true);
            }
            if (--ground.Ticks <= 0) _huntGrounds.Remove(ground);
        }

        // 몰이: monsters are driven to the middle until its jaws close.
        void UpdateDrive(Player owner, HuntGround ground)
        {
            foreach (var enemy in _enemies)
            {
                if (enemy.IsDead || enemy.Away) continue;
                var way = ground.At - enemy.Position;
                float distance = way.Length;
                if (distance > ground.Radius + enemy.Definition.Radius || distance < 0.8f) continue;
                enemy.Position = Collision.Move(Map, enemy.Position, enemy.Definition.Radius, way.Normalized * Math.Min(DriveSpeed * TickSeconds, distance - 0.7f), monster: true);
                Hobble(enemy.Id, 3);
            }
            if (--ground.Ticks > 0) return;
            _huntGrounds.Remove(ground);
            float damage = RollSkill(owner, ground.Skill, out bool critical) * (KnowsPassive(owner, SkillRuleNames.Trapper) ? 1 + TrapperMore : 1);
            Pass(ShownKind.TrapSprung, owner.Id, ground.At, radius: DriveJaws, ticks: Ticks(JawsSeconds), value: 3);
            Strike(owner, ground, DriveJaws, damage, critical, owner.DurationFor(ground.Skill) / (float)TicksPerSecond, once: false);
        }

        void Strike(Player owner, HuntGround ground, float radius, float damage, bool critical, float bind, bool once)
        {
            var tags = owner.ContextFor(ground.Skill);
            foreach (var body in BodiesNear(ground.At, radius))
            {
                Catch(owner, body.Id);
                if (body.Enemy != null) HitEnemy(owner, body.Enemy, damage, critical, ground.At, tags, ground.Slot + 1, knockback: false);
                else HitBoss(owner, body.Boss, damage, critical, tags, ground.Slot + 1);
                if (ground.Bitten.Add(body.Id) || !once) Bind(body.Enemy, bind);
            }
        }
    }
}
