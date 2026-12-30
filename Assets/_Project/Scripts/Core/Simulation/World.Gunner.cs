using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // A gunner's moment (World.Gunner.cs): the host's alone, never saved. Every player keeps one, for a second class's skills.
    public sealed class GunnerState
    {
        // Ticks toward the next step of 조준 (below nothing: toward losing one), and ticks a step back does not cost any.
        internal int AimTicks;
        internal int HoldTicks;
        // 즉시 장전: charged basic attacks left, and what its fork made of them.
        internal int Hot;
        internal string HotFork;
        // 예열: ticks of firing in the stance.
        internal int WarmTicks;
        // 저격 and 결정적 한 발: the one being aimed and the ticks until it fires (of AimSpan).
        internal SkillDefinition Aimed;
        internal int AimedSlot;
        internal int AimLeft;
        internal int AimSpan;
        // 일제 사격: shots left, ticks until the next, and ticks since it began.
        internal SkillDefinition Barrage;
        internal int BarrageSlot;
        internal int ShotsLeft;
        internal int NextShot;
        internal int BarrageTicks;

        // Whether a skill holds the gun, so no basic attack comes out.
        internal bool Busy => Aimed != null || Barrage != null;

        internal void Clear()
        {
            AimTicks = HoldTicks = Hot = WarmTicks = AimLeft = AimSpan = ShotsLeft = NextShot = BarrageTicks = 0;
            HotFork = null;
            Aimed = null;
            Barrage = null;
        }
    }

    // The gunner (Docs/ClassW3/gunner.md): stronger the longer they hold their ground. 조준 grows a step each half second of
    // standing still and goes quickly on the move; each step makes every ranged blow of theirs harder and surer to be
    // critical. Their skills hold the ground (cover, 연사 자세), aim (저격, 결정적 한 발) or take a step back without losing
    // it (반동 사격). Only the host's simulation runs it.
    public sealed partial class World
    {
        public const string GunnerId = "gunner";
        public const float AimSeconds = 0.5f;
        public const float AimFallSeconds = 0.25f;
        public const float AimMore = 0.07f;
        public const float AimCrit = 2.5f;
        // The step a second class's 총사 skill counts on.
        public const int AimGiven = 3;
        public const float SnipePerAim = 0.08f;
        public const float SnipeSeconds = 0.6f;
        public const float FastSnipeSeconds = 0.25f;
        public const float VitalCrit = 30;
        public const float DecisiveSeconds = 1.5f;
        public const float DecisiveRadius = 0.75f;
        public const float InstinctCrit = 8;
        public const float InstinctMore = 0.15f;
        public const float QuickShotGap = 0.1f;
        public const float LastRoundMore = 2;
        public const float RecoilStep = 3.5f;
        public const float RecoilSlowSeconds = 2;
        public const float BuckArc = 60;
        public const float WideBuckArc = 90;
        public const float BuckPush = 2.2f;
        public const int BuckSunder = 2;
        public const float BuckSunderSeconds = 6;
        public const int HotRounds = 6;
        public const float HotMore = 0.5f;
        public const int HotPierces = 2;
        public const int ReloadAim = 2;
        public const float CoverAhead = 1.3f;
        public const float CoverLength = 2.4f;
        public const float CoverHealth = 0.6f;
        public const float CoverReach = 2;
        public const float CoverTaken = 0.15f;
        public const float PowderCoverDamage = 280;
        public const float PowderCoverRadius = 2.5f;
        public const float FlashSeconds = 4;
        public const float FlashShare = 0.1f;
        public const float BareFlashShare = 0.15f;
        public const float KegShotMore = 1.3f;
        public const float KegReach = 0.45f;
        public const float SmallKegShare = 0.35f;
        public const float SmallKegRadius = 1.6f;
        public const float SmallKegSeconds = 0.4f;
        public const float SmallKegThrow = 2.2f;
        public const float StanceDrain = 1.5f;
        public const float StancePerAim = 0.05f;
        public const float WarmPerSecond = 0.04f;
        public const float WarmMost = 0.2f;
        public const float TurretTaken = 0.2f;
        public const int RicochetHops = 3;
        public const float RicochetReach = 5;
        public const float GrowMore = 1.2f;
        public const int RicochetBacks = 2;
        public const float BackShare = 0.6f;
        public const int BarrageShots = 24;
        public const int BarrageGapTicks = 5;
        public const float BarrageSpread = 15;
        public const float BarrageGraceSeconds = 0.3f;

        // Shots of a skill still to come (속사).
        sealed class GunShot
        {
            internal int Owner;
            internal SkillDefinition Skill;
            internal int Slot;
            internal int Ticks;
            internal float More;
        }

        internal sealed class Keg
        {
            internal int Id;
            internal int Owner;
            internal SkillDefinition Skill;
            internal int Slot;
            internal Vec2 At;
            internal int Ticks;
            internal int Span;
            internal float Radius;
            internal float Damage;
            internal bool Critical;
            internal bool Small;
        }

        readonly List<GunShot> _gunShots = new List<GunShot>();
        readonly List<Keg> _kegs = new List<Keg>();
        // Monsters slowed by a blow (큰 반동) or a net (World.Hunter.cs): ticks left.
        readonly Dictionary<int, int> _hobbled = new Dictionary<int, int>();

        internal IReadOnlyList<Keg> Kegs => _kegs;

        static bool IsGunner(Player player) => player?.Mechanic?.Id == ClassMechanics.Aim;

        static bool KnowsPassive(Player player, string rule) => player.Classes.Any(c => c.Skills.Any(s => s.Rule == rule && player.Knows(s)));

        static float AimShare(Player player) => 1 + PointsOf(player, ClassMechanics.Aim, AimGiven) * SnipePerAim;

        void Hobble(int id, int ticks) => _hobbled[id] = Math.Max(ticks, _hobbled.TryGetValue(id, out int left) ? left : 0);

        internal int HobbleSkip(int id) => _hobbled.ContainsKey(id) ? TimeSlowSkip : 0;

        // What a gunner's skill does (Perform calls it); false for one it leaves to the usual (섬광탄, 직감).
        bool PerformGunner(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            var state = player.Gunner;
            switch (skill.Rule)
            {
                case SkillRuleNames.QuickShot:
                {
                    int count = player.CountOf(skill);
                    bool last = player.Forked(skill, SkillForkRules.LastRound);
                    for (int i = 0; i < count; i++)
                        _gunShots.Add(new GunShot { Owner = player.Id, Skill = skill, Slot = slot, Ticks = i * Ticks(QuickShotGap), More = last && i == count - 1 ? LastRoundMore : 1 });
                    FireGunShots();
                    return true;
                }
                case SkillRuleNames.RecoilLeap:
                {
                    FireGun(player, skill, slot, player.Facing, 1);
                    var doors = DoorsFor(player);
                    var start = player.Position;
                    for (float gone = 0; gone < RecoilStep; gone += DashStep)
                    {
                        var next = Collision.Move(Map, player.Position, PlayerRadius, player.Facing * -Math.Min(DashStep, RecoilStep - gone), passable: doors);
                        if (Vec2.Distance(next, player.Position) < 1e-4f) break;
                        player.Position = next;
                    }
                    if (Vec2.Distance(start, player.Position) > 1e-4f) player.Corrections++;
                    state.HoldTicks = Ticks(0.3f);
                    if (player.Forked(skill, SkillForkRules.LeapReload)) FillMagazine(player);
                    return true;
                }
                case SkillRuleNames.Buckshot:
                {
                    float damage = RollSkill(player, skill, out bool critical);
                    float arc = player.Forked(skill, SkillForkRules.WideBuck) ? WideBuckArc : BuckArc;
                    float reach = player.RadiusOf(skill);
                    StrikeArc(player, reach, arc, damage, critical, slot + 1, player.ContextFor(skill), knockback: false);
                    foreach (var keg in _kegs.ToList())
                        if (keg.Owner == player.Id && Combat.InArc(player.Position, player.Facing, keg.At, KegReach, reach, arc)) BlowKeg(keg, true);
                    return true;
                }
                case SkillRuleNames.InstantReload:
                    FillMagazine(player);
                    state.Hot = HotRounds;
                    state.HotFork = player.Forked(skill, SkillForkRules.FireRounds) ? SkillForkRules.FireRounds
                        : player.Forked(skill, SkillForkRules.PierceRounds) ? SkillForkRules.PierceRounds : null;
                    if (IsGunner(player)) GainAim(player, ReloadAim);
                    return true;
                case SkillRuleNames.Cover:
                    RaiseBarrier(player, skill, slot, false, player.Position + player.Facing * CoverAhead, CoverLength,
                        player.Stats.MaxHealth * CoverHealth * (player.Forked(skill, SkillForkRules.IronCover) ? 2 : 1));
                    return true;
                case SkillRuleNames.Snipe:
                    StartAim(player, skill, slot, player.Forked(skill, SkillForkRules.FastSnipe) ? FastSnipeSeconds : SnipeSeconds);
                    return true;
                case SkillRuleNames.DecisiveShot:
                    StartAim(player, skill, slot, DecisiveSeconds);
                    return true;
                case SkillRuleNames.PowderKeg:
                {
                    float damage = RollSkill(player, skill, out bool critical);
                    _kegs.Add(new Keg
                    {
                        Id = _nextId++, Owner = player.Id, Skill = skill, Slot = slot, At = GroundSpot(player, aim, skill.Range),
                        // The fuse is the sheet's whatever the rank.
                        Ticks = Ticks(skill.Duration), Span = Ticks(skill.Duration), Radius = player.RadiusOf(skill), Damage = damage, Critical = critical,
                    });
                    return true;
                }
                case SkillRuleNames.Ricochet:
                {
                    var shot = FireGun(player, skill, slot, player.Facing, 1);
                    shot.Hops = RicochetHops;
                    shot.Backs = player.Forked(skill, SkillForkRules.BackRicochet) ? RicochetBacks : 0;
                    return true;
                }
                case SkillRuleNames.Barrage:
                    state.Aimed = null;
                    state.Barrage = skill;
                    state.BarrageSlot = slot;
                    state.ShotsLeft = BarrageShots;
                    state.NextShot = state.BarrageTicks = 0;
                    return true;
                default:
                    return false;
            }
        }

        void StartAim(Player player, SkillDefinition skill, int slot, float seconds)
        {
            var state = player.Gunner;
            state.Barrage = null;
            state.Aimed = skill;
            state.AimedSlot = slot;
            state.AimSpan = state.AimLeft = Ticks(seconds);
        }

        void FillMagazine(Player player)
        {
            player.Rounds = player.Stats.Kind.Magazine;
            player.ReloadAt = Tick;
            player.AttackCooldown = 0;
        }

        // One shot of a skill, its damage rolled as it leaves the barrel.
        Projectile FireGun(Player player, SkillDefinition skill, int slot, Vec2 direction, float more, float radius = SkillProjectileRadius)
        {
            float damage = RollSkill(player, skill, out bool critical) * more;
            var shot = new Projectile(_nextId++, player.Id, slot, player.Position + direction * PlayerRadius, direction * skill.Speed, radius, damage,
                Ticks(skill.Range / skill.Speed), friendly: true, tags: player.ContextFor(skill), skill: skill, critical: critical) { PiercesLeft = player.PiercesOf(skill) };
            _projectiles.Add(shot);
            Pass(ShownKind.Muzzle, player.Id, shot.Position, player.Position + direction * skill.Range, ticks: Ticks(MuzzleSeconds),
                value: (byte)(skill.Rule == SkillRuleNames.DecisiveShot ? 2 : skill.Rule == SkillRuleNames.Snipe ? 1 : 0));
            return shot;
        }

        void FireGunShots()
        {
            for (int i = 0; i < _gunShots.Count; i++)
            {
                var shot = _gunShots[i];
                if (shot.Ticks-- > 0) continue;
                _gunShots.RemoveAt(i--);
                var player = FindPlayer(shot.Owner);
                if (player == null || player.IsDead || player.Held) continue;
                FireGun(player, shot.Skill, shot.Slot, player.Facing, shot.More);
            }
        }

        // The charged round a basic attack spends (즉시 장전): how much harder, its tags and how many more it goes through.
        static (float More, SkillTag Tags, int Pierces) TakeHotRound(Player player)
        {
            var state = player.Gunner;
            if (state.Hot <= 0) return (1, SkillTag.None, 0);
            state.Hot--;
            return (1 + HotMore, state.HotFork == SkillForkRules.FireRounds ? SkillTag.Fire : SkillTag.None, state.HotFork == SkillForkRules.PierceRounds ? HotPierces : 0);
        }

        // How much quicker 연사 자세 makes the basic attack for the steps of 조준 and 예열 (its own share is the buff's).
        static float ShotPace(Player player)
        {
            var stance = RuleOn(player, SkillRuleNames.RapidStance);
            if (stance == null) return 1;
            float warm = player.Forked(stance, SkillForkRules.WarmBarrel) ? Math.Min(WarmMost, player.Gunner.WarmTicks / TicksPerSecond * WarmPerSecond) : 0;
            return 1 + PointsOf(player, ClassMechanics.Aim, AimGiven) * StancePerAim + warm;
        }

        // How much more a ranged blow of theirs deals for 조준 and 직감, which may turn it critical (another roll).
        float GunnerDealt(Player player, SkillTag tags, int cause, ref bool critical)
        {
            if ((tags & SkillTag.Ranged) == 0) return 1;
            float factor = 1, chance = 0;
            if (IsGunner(player))
            {
                factor += player.MechanicValue * AimMore;
                chance += player.MechanicValue * AimCrit;
            }
            bool instinct = KnowsPassive(player, SkillRuleNames.GunInstinct);
            if (instinct) chance += InstinctCrit;
            if (CauseSkill(player, cause) is SkillDefinition skill && player.Forked(skill, SkillForkRules.VitalSnipe)) chance += VitalCrit;
            if (!critical && chance > 0 && _random.Chance(chance / 100f))
            {
                critical = true;
                factor *= player.Stats.CritDamage / 100f;
            }
            return critical && instinct ? factor * (1 + InstinctMore) : factor;
        }

        // What a gunner's skill does to what it struck besides its damage.
        void GunnerStruck(Player player, Enemy enemy, Boss boss, int cause)
        {
            var skill = CauseSkill(player, cause);
            if (skill == null) return;
            int id = enemy?.Id ?? boss.Id;
            bool standing = enemy != null ? !enemy.IsDead : !boss.IsDead;
            if (!standing) return;
            switch (skill.Rule)
            {
                case SkillRuleNames.RecoilLeap:
                    if (enemy == null || !player.Forked(skill, SkillForkRules.BigRecoil)) return;
                    enemy.Knockback = Knock(enemy, (enemy.Position - player.Position).Normalized, KnockbackSpeed * BuckPush);
                    Hobble(id, Ticks(RecoilSlowSeconds));
                    return;
                case SkillRuleNames.Buckshot:
                    if (enemy != null) enemy.Knockback = Knock(enemy, (enemy.Position - player.Position).Normalized, KnockbackSpeed * BuckPush);
                    if (player.Forked(skill, SkillForkRules.ArmorBuck))
                        _sunders[id] = (Ticks(BuckSunderSeconds), Math.Max(BuckSunder, _sunders.TryGetValue(id, out var old) ? old.Stacks : 0));
                    return;
                case SkillRuleNames.FlashRound:
                {
                    bool bare = player.Forked(skill, SkillForkRules.BareFlash);
                    if (enemy != null) enemy.Afflictions.StunTicks = Math.Max(enemy.Afflictions.StunTicks, player.DurationFor(skill));
                    if (boss != null || bare) TakeMore(id, Ticks(FlashSeconds), bare ? BareFlashShare : FlashShare);
                    return;
                }
            }
        }

        // 도탄: where a leaping bullet stopped at something, it goes on to the next near that it has not struck; with none
        // left, 되돌아오는 탄 flies past and comes back at the same one.
        void GunnerShotEnded(Player owner, Projectile projectile, Vec2 at, bool touching)
        {
            var skill = projectile.Skill;
            if (skill.Rule != SkillRuleNames.Ricochet || !touching || projectile.Hops <= 0) return;
            float damage = projectile.Damage * (owner.Forked(skill, SkillForkRules.GrowRicochet) ? GrowMore : 1);
            var next = BodiesNear(at, RicochetReach).Where(b => !projectile.Pierced.Contains(b.Id)).OrderBy(b => Vec2.Distance(b.At, at)).ThenBy(b => b.Id).FirstOrDefault();
            if (next.Id != 0)
            {
                Leap(at, (next.At - at).Normalized, damage, projectile.Hops - 1, projectile.Backs, projectile.Pierced);
                return;
            }
            if (projectile.Backs <= 0) return;
            var way = projectile.Velocity.Normalized;
            var past = Collision.Move(Map, at, 0.1f, way * 1.6f);
            Leap(past, way * -1, projectile.Damage * BackShare, projectile.Hops, projectile.Backs - 1, new HashSet<int>());

            void Leap(Vec2 from, Vec2 direction, float hard, int hops, int backs, HashSet<int> struck)
            {
                var shot = new Projectile(_nextId++, owner.Id, projectile.Cause, from, direction * skill.Speed, projectile.Radius, hard,
                    Ticks((RicochetReach + 1.5f) / skill.Speed), friendly: true, tags: projectile.Tags, skill: skill, critical: projectile.Critical) { Hops = hops, Backs = backs };
                foreach (int id in struck) shot.Pierced.Add(id);
                _projectiles.Add(shot);
            }
        }

        // Everything alive whose body the circle touches.
        List<(int Id, Vec2 At, Enemy Enemy, Boss Boss)> BodiesNear(Vec2 centre, float reach)
        {
            var near = new List<(int, Vec2, Enemy, Boss)>();
            foreach (var enemy in _enemies)
                if (!enemy.IsDead && !enemy.Away && Vec2.Distance(enemy.Position, centre) <= reach + enemy.Definition.Radius) near.Add((enemy.Id, enemy.Position, enemy, null));
            foreach (var boss in _bosses)
                if (!boss.IsDead && boss.State != BossState.Dormant && Vec2.Distance(boss.Meet(centre), centre) <= reach + boss.Definition.Radius) near.Add((boss.Id, boss.Meet(centre), null, boss));
            return near;
        }

        // The owner's own shot through a keg sets it off, harder, and flies on.
        void SetOffKegs(Projectile projectile, Vec2 from)
        {
            if (!projectile.Friendly || _kegs.Count == 0) return;
            foreach (var keg in _kegs.ToList())
                if (keg.Owner == projectile.Source && !keg.Small && Combat.DistanceToSegment(keg.At, from, projectile.Position) <= KegReach + projectile.Radius) BlowKeg(keg, true);
        }

        void BlowKeg(Keg keg, bool shot)
        {
            if (!_kegs.Remove(keg)) return;
            var owner = FindPlayer(keg.Owner);
            if (owner == null) return;
            var tags = owner.ContextFor(keg.Skill);
            float damage = keg.Damage * (shot ? KegShotMore : 1);
            _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: keg.Slot, critical: keg.Small, position: keg.At));
            HitArea(owner, keg.At, keg.Radius, damage, keg.Critical, keg.Slot + 1, tags);
            if (keg.Small) return;
            LeaveZone(owner, keg.Skill, keg.Slot + 1, keg.At, keg.Damage, keg.Critical, tags);
            if (!owner.Forked(keg.Skill, SkillForkRules.ChainKeg)) return;
            for (int i = 0; i < 3; i++)
            {
                var way = Rotate(new Vec2(0, 1), i * 2 * MathF.PI / 3);
                _kegs.Add(new Keg
                {
                    Id = _nextId++, Owner = keg.Owner, Skill = keg.Skill, Slot = keg.Slot, At = Collision.Move(Map, keg.At, 0.2f, way * SmallKegThrow), Small = true,
                    Ticks = Ticks(SmallKegSeconds), Span = Ticks(SmallKegSeconds), Radius = SmallKegRadius, Damage = damage * SmallKegShare, Critical = keg.Critical,
                });
            }
        }

        // A cover gone (broken or over): 화약 엄폐물 bursts.
        void CoverGone(Barrier cover)
        {
            var owner = FindPlayer(cover.Owner);
            var at = (cover.At + cover.End) * 0.5f;
            if (owner == null || !owner.Forked(cover.Skill, SkillForkRules.PowderCover)) return;
            float damage = RollShare(owner, cover.Skill, PowderCoverDamage, out bool critical);
            _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: cover.Slot, position: at));
            HitArea(owner, at, PowderCoverRadius, damage, critical, cover.Slot + 1, owner.ContextFor(cover.Skill) | SkillTag.Fire);
        }

        bool ByCover(Player player) => _barriers.Any(b => !b.Fence && b.Gap(player.Position) <= CoverReach);

        // What a blow leaves to take: beside anyone's cover, and in 포탑 standing still.
        int GunnerTaken(Player player, int amount)
        {
            if (amount <= 0) return amount;
            float left = amount;
            if (ByCover(player)) left *= 1 - CoverTaken;
            if (player.StillTicks > 0 && RuleOn(player, SkillRuleNames.RapidStance) is SkillDefinition stance && player.Forked(stance, SkillForkRules.TurretStance)) left *= 1 - TurretTaken;
            return left == amount ? amount : Math.Max(1, (int)MathF.Round(left));
        }

        void ClearGunner(Player player)
        {
            player.Gunner.Clear();
            _gunShots.RemoveAll(s => s.Owner == player.Id);
            if (IsGunner(player)) player.MechanicValue = 0;
        }

        // Once a tick, after how long each has stood still is known (UpdateRanger): 조준, the stance, what is being aimed,
        // the barrage, shots to come, kegs and the slowed.
        void UpdateGunner()
        {
            foreach (var player in _players)
            {
                if (player.IsDead) continue;
                var state = player.Gunner;
                bool still = player.StillTicks > 0;
                if (IsGunner(player)) UpdateAim(player, state, still);
                if (state.HoldTicks > 0) state.HoldTicks--;
                int stanceSlot = -1;
                for (int slot = 0; slot < player.Skills.Count; slot++)
                    if (player.HasBuff(slot) && player.Skills[slot].Rule == SkillRuleNames.RapidStance) stanceSlot = slot;
                if (stanceSlot >= 0)
                {
                    state.WarmTicks = player.Attacking ? Math.Min(state.WarmTicks + 1, 10 * TicksPerSecond) : Math.Max(0, state.WarmTicks - 3);
                    player.Mana -= StanceDrain / TicksPerSecond;
                    if (player.Mana <= 0)
                    {
                        player.Mana = 0;
                        player.EndBuff(stanceSlot);
                    }
                }
                else state.WarmTicks = 0;
                if (player.Held)
                {
                    state.Aimed = null;
                    state.Barrage = null;
                    continue;
                }
                if (state.Aimed != null && --state.AimLeft <= 0)
                {
                    var skill = state.Aimed;
                    state.Aimed = null;
                    FireGun(player, skill, state.AimedSlot, player.Facing, AimShare(player), skill.Rule == SkillRuleNames.DecisiveShot ? DecisiveRadius : SkillProjectileRadius);
                }
                if (state.Barrage != null)
                {
                    if (++state.BarrageTicks > Ticks(BarrageGraceSeconds) && !still) state.Barrage = null;
                    else if (--state.NextShot <= 0)
                    {
                        float degrees = (_random.NextFloat() * 2 - 1) * BarrageSpread;
                        FireGun(player, state.Barrage, state.BarrageSlot, Rotate(player.Facing, degrees * MathF.PI / 180f), 1);
                        state.NextShot = BarrageGapTicks;
                        if (--state.ShotsLeft <= 0) state.Barrage = null;
                    }
                }
            }
            FireGunShots();
            foreach (var keg in _kegs.ToList())
                if (--keg.Ticks <= 0) BlowKeg(keg, false);
            if (_hobbled.Count > 0)
                foreach (int id in _hobbled.Keys.ToList())
                    if (--_hobbled[id] <= 0 || FindEnemy(id)?.IsDead != false) _hobbled.Remove(id);
        }

        // Steps of 조준 gained; the last one is where 직감, known, shows.
        void GainAim(Player player, int steps)
        {
            if (player.MechanicValue >= ClassMechanics.AimMax) return;
            player.MechanicValue = Math.Min(ClassMechanics.AimMax, player.MechanicValue + steps);
            if (player.MechanicValue == ClassMechanics.AimMax && KnownRule(player, SkillRuleNames.GunInstinct) is SkillDefinition instinct)
                CuePassive(player, instinct);
        }

        void UpdateAim(Player player, GunnerState state, bool still)
        {
            if (still)
            {
                state.AimTicks = Math.Max(0, state.AimTicks) + (ByCover(player) ? 2 : 1);
                if (state.AimTicks < Ticks(AimSeconds)) return;
                state.AimTicks = 0;
                GainAim(player, 1);
                return;
            }
            if (state.HoldTicks > 0) return;
            state.AimTicks = Math.Min(0, state.AimTicks) - 1;
            if (state.AimTicks > -Ticks(AimFallSeconds)) return;
            state.AimTicks = 0;
            player.MechanicValue = Math.Max(0, player.MechanicValue - 1);
        }
    }
}
