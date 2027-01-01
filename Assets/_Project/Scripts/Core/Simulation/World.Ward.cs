using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // What a warden's ward is (World.Ward.cs): a sign on an ally's body, a wall, a circle on the ground, the sanctuary,
    // and the net of the ultimate (drawn only, it holds nothing back).
    public enum WardKind : byte
    {
        Sign = 1,
        Wall = 2,
        Circle = 3,
        Sanctuary = 4,
        Net = 5,
    }

    // One ward in the host's list (World.Wards). Its health is the ward put into it times a share of its owner's most
    // health; what is left goes back as ward when it runs out or is taken back, nothing when it is broken.
    public sealed class Ward
    {
        internal Ward(int id, int owner, WardKind kind, string rule, Vec2 at, float radius, float health, int points, int ticks)
        {
            Id = id;
            Owner = owner;
            Kind = kind;
            Rule = rule;
            At = at;
            End = at;
            Radius = radius;
            Health = MaxHealth = health;
            Points = points;
            Ticks = Duration = ticks;
        }

        public int Id { get; }
        public int Owner { get; }
        public WardKind Kind { get; }
        // The skill rule that raised it (SkillRuleNames), which says what a circle does.
        public string Rule { get; }
        // A circle's or the sanctuary's centre, a wall's one end, a sign's bearer's place.
        public Vec2 At { get; internal set; }
        // A wall's other end (At for anything else).
        public Vec2 End { get; internal set; }
        public float Radius { get; }
        public float Health { get; internal set; }
        public float MaxHealth { get; }
        // The ward put into it, which health stands for.
        public int Points { get; }
        public int Ticks { get; internal set; }
        public int Duration { get; }
        // A sign's bearer (and with 두 겹 인 the warden too, sharing the one health).
        public int Bearer { get; internal set; }
        public int SecondBearer { get; internal set; }
        // 성역: ticks left untouchable for those in it.
        public int UnhurtTicks { get; internal set; }
        public float HealthShare => MaxHealth <= 0 ? 0 : Math.Clamp(Health / MaxHealth, 0, 1);
        internal SkillDefinition Skill;
        internal int Slot;
        // 봉인진: ticks until each monster may be held again; a wall: ticks until each monster against it strikes it again.
        internal readonly Dictionary<int, int> Clocks = new Dictionary<int, int>();
        // 천라지망: the ones it holds.
        internal readonly List<int> Held = new List<int>();
        // Counted against the most a warden keeps up, filled and taken back: all but the net.
        internal bool Counts => Kind != WardKind.Net;

        internal bool Holds(Player player) => Kind switch
        {
            WardKind.Sign => player.Id == Bearer || player.Id == SecondBearer,
            WardKind.Sanctuary => Vec2.Distance(player.Position, At) <= Radius + World.PlayerRadius,
            _ => false,
        };

        // Whether a spot is in it, with reach for a wall's or a sign's surroundings.
        internal bool Covers(Vec2 spot, float reach) => Kind == WardKind.Wall
            ? Combat.DistanceToSegment(spot, At, End) <= reach
            : Vec2.Distance(spot, At) <= (Kind == WardKind.Sign ? reach : Radius);
    }

    // A warden's timers (World.Ward.cs); the wards themselves are in World.Wards, the ward in hand is the mechanic.
    public sealed class WardenState
    {
        // Set to the full ward once alive; cleared on falling so rising fills it again.
        internal bool Primed;
        // Ticks to the next point of ward while none stands.
        internal int FillClock;
        // 반사막: ticks left, all round or not.
        internal int VeilTicks;
        internal bool VeilRound;
        // 공명: ticks left, how much less, whether wards mend.
        internal int ResonanceTicks;
        internal float ResonanceShare;
        internal bool ResonanceMends;

        internal void Clear()
        {
            Primed = false;
            FillClock = 0;
            VeilTicks = 0;
            VeilRound = false;
            ResonanceTicks = 0;
            ResonanceShare = 0;
            ResonanceMends = false;
        }
    }

    // The warden (Docs/ClassW2/warden.md): wards raised by putting ward (ClassMechanics.Ward, 0 to 100) into them.
    // They take blows for allies (a sign), keep monsters and their shots back (a wall), hold or slow monsters (a
    // circle). Taken back before they break (결계 거두기) or run out, what is left of them comes back; broken, nothing
    // does. A boss's ground (its pools, burns, pits) is not taken by any ward, only kept off by the sanctuary's moment.
    public sealed partial class World
    {
        public const int SignWard = 30;
        public const int BarrierWard = 40;
        public const int SealWard = 30;
        public const int GuardianWard = 50;
        public const int SanctuaryWard = 60;
        // Each point of ward is this share of the warden's most health.
        public const float WardHealthShare = 0.01f;
        const float WardFillSeconds = 0.25f;
        public const int MostWards = 2;
        // The bursts (SimEventType.Burst amounts) of a ward broken and of a shot a wall stopped, for the screen.
        public const int WardBrokenBurst = -11;
        public const int WardStoppedBurst = -12;
        const float DualWardHealth = 1.2f;
        const float HardSignShare = 1.5f;
        public const float BarrierLength = 3f;
        const float LongBarrierLength = 5f;
        public const float WallThickness = 0.6f;
        const float WallStrikeSeconds = 1f;
        const float ThornWallShare = 0.3f;
        const float BoltShieldShare = 0.3f;
        const float ThickBoltShieldShare = 0.5f;
        const float BoltShieldReach = 2f;
        const float BoltShieldSeconds = 3f;
        const int BoltReturnWard = 5;
        const float RecallPointShare = 2f;
        const float ThriftyRecallShare = 1.2f;
        const float BurstPointShare = 5f;
        const float ChainBurstShare = 200f / 250f;
        const float VeilArc = 120f;
        const float VeilBossShare = 0.5f;
        const float SealHoldSeconds = 1.5f;
        const float TightSealSeconds = 2.5f;
        const float SealAgainSeconds = 3f;
        const float SealBossSlow = 0.3f;
        const float DrawWallReach = 2f;
        const float DrawSignReach = 3f;
        const float DrawPull = 1f;
        const float ResonanceShare = 0.2f;
        const float DeepResonanceShare = 0.3f;
        const float RingingShare = 0.02f;
        const float ResonanceWallReach = 2f;
        const float ResonanceSelfReach = 3f;
        const float GuardianMend = 0.015f;
        const float GuardianBossSlow = 0.15f;
        const float GuardianTake = 0.3f;
        const float FirmGuardTake = 0.5f;
        const float SanctuaryUnhurtSeconds = 1.5f;
        const float SanctuaryStepSeconds = 0.25f;
        const float SanctuaryAfterSeconds = 8f;
        const float NetHoldSeconds = 3f;
        const float NetBossSlow = 0.5f;
        const float NetBossSlowSeconds = 1.5f;
        const float NetGather = 1.2f;
        const float NetBurstRadius = 3f;

        readonly List<Ward> _wards = new List<Ward>();
        int _nextWard = 1;

        public IReadOnlyList<Ward> Wards => _wards;

        static bool IsWarden(Player player) => player?.Mechanic?.Id == ClassMechanics.Ward;

        // The ward each skill puts in (0 for one that raises nothing).
        public static int WardCost(string rule) => rule switch
        {
            SkillRuleNames.ProtectSign => SignWard,
            SkillRuleNames.RaiseBarrier => BarrierWard,
            SkillRuleNames.SealCircle => SealWard,
            SkillRuleNames.GuardianCircle => GuardianWard,
            SkillRuleNames.Sanctuary => SanctuaryWard,
            _ => 0,
        };

        // A ward-raising skill fails with no ward at all, costing nothing (World.UseSkill).
        bool CanUseWarden(Player player, SkillDefinition skill) =>
            skill.Class?.Id != "warden" || WardCost(skill.Rule) == 0 || PointsOf(player, ClassMechanics.Ward, 1) > 0;

        static bool HasDualWard(Player player) =>
            player.Classes.Any(c => c.Skills.Any(s => s.Rule == SkillRuleNames.DualWard && player.Knows(s)));

        public static int MostWardsOf(Player player) => HasDualWard(player) ? MostWards + 1 : MostWards;

        IEnumerable<Ward> WardsOf(Player player) => _wards.Where(w => w.Owner == player.Id && w.Counts);

        // Puts up to cost of the ward in hand into a new ward, taking back the oldest past the most; null with none.
        Ward RaiseWard(Player player, SkillDefinition skill, int slot, WardKind kind, Vec2 at, float radius, int cost, int ticks, float healthShare = 1)
        {
            int points = SpendPoints(player, ClassMechanics.Ward, cost);
            if (points <= 0) return null;
            var mine = WardsOf(player).ToList();
            while (mine.Count >= MostWardsOf(player))
            {
                TakeBack(player, mine[0], 1);
                mine.RemoveAt(0);
            }
            float health = points * player.Stats.MaxHealth * WardHealthShare * healthShare * (HasDualWard(player) ? DualWardHealth : 1);
            var ward = new Ward(_nextWard++, player.Id, kind, skill.Rule, at, radius, health, points, ticks) { Skill = skill, Slot = slot };
            _wards.Add(ward);
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: at));
            return ward;
        }

        // How much ward what is left of it stands for.
        static int WardLeft(Ward ward) => ward.MaxHealth <= 0 ? 0 : (int)MathF.Floor(ward.Points * ward.HealthShare + 1e-4f);

        // Takes a ward back: what is left of it comes back as ward (times share). Returns the points that came back.
        int TakeBack(Player player, Ward ward, float share)
        {
            _wards.Remove(ward);
            if (player == null || player.IsDead || !ward.Counts) return 0;
            int back = (int)MathF.Floor(WardLeft(ward) * share + 1e-4f);
            if (IsWarden(player)) player.MechanicValue = Math.Min(ClassMechanics.WardMax, player.MechanicValue + back);
            return back;
        }

        void BreakWard(Ward ward)
        {
            _wards.Remove(ward);
            _events.Add(new SimEvent(SimEventType.Burst, ward.Owner, amount: WardBrokenBurst, position: ward.At));
        }

        // What a warden's skill does (Perform calls it); false for one it leaves to the usual.
        bool PerformWarden(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            if (skill.Class?.Id != "warden" || skill.Rule.Length == 0) return false;
            switch (skill.Rule)
            {
                case SkillRuleNames.WardBolt: return false;
                case SkillRuleNames.ProtectSign:
                {
                    var bearer = AllyNear(player, aim, skill.Range);
                    var ward = RaiseWard(player, skill, slot, WardKind.Sign, bearer.Position, 0, SignWard, player.DurationFor(skill),
                        player.Forked(skill, SkillForkRules.HardSign) ? HardSignShare : 1);
                    if (ward == null) return true;
                    ward.Bearer = bearer.Id;
                    if (player.Forked(skill, SkillForkRules.TwinSign) && bearer != player) ward.SecondBearer = player.Id;
                    return true;
                }
                case SkillRuleNames.RaiseBarrier:
                {
                    var facing = player.Facing.LengthSquared > 1e-6f ? player.Facing.Normalized : new Vec2(1, 0);
                    var spot = AimedSpot(player, aim, skill.Range);
                    float half = (player.Forked(skill, SkillForkRules.LongBarrier) ? LongBarrierLength : BarrierLength) / 2;
                    var across = new Vec2(-facing.Y, facing.X);
                    var ward = RaiseWard(player, skill, slot, WardKind.Wall, spot - across * half, 0, BarrierWard, player.DurationFor(skill));
                    if (ward != null) ward.End = spot + across * half;
                    return true;
                }
                case SkillRuleNames.SealCircle:
                    RaiseWard(player, skill, slot, WardKind.Circle, AimedSpot(player, aim, skill.Range), player.RadiusOf(skill), SealWard, player.DurationFor(skill));
                    return true;
                case SkillRuleNames.GuardianCircle:
                    RaiseWard(player, skill, slot, WardKind.Circle, player.Position, player.RadiusOf(skill), GuardianWard, player.DurationFor(skill));
                    return true;
                case SkillRuleNames.RecallWards: RecallWards(player, skill, slot); return true;
                case SkillRuleNames.WardBurst: BurstWards(player, skill, slot); return true;
                case SkillRuleNames.ReflectVeil:
                {
                    var state = player.Warden;
                    if (slot < player.Skills.Count) player.StartBuff(slot);
                    state.VeilTicks = player.DurationFor(skill);
                    state.VeilRound = player.Forked(skill, SkillForkRules.RoundVeil);
                    _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
                    return true;
                }
                case SkillRuleNames.DrawingWard: DrawIn(player, skill, slot); return true;
                case SkillRuleNames.Resonance:
                {
                    var state = player.Warden;
                    if (slot < player.Skills.Count) player.StartBuff(slot);
                    state.ResonanceTicks = player.DurationFor(skill);
                    state.ResonanceShare = player.Forked(skill, SkillForkRules.DeepResonance) ? DeepResonanceShare : ResonanceShare;
                    state.ResonanceMends = player.Forked(skill, SkillForkRules.RingingResonance);
                    _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
                    return true;
                }
                case SkillRuleNames.Sanctuary:
                {
                    int rank = Math.Clamp(player.RankOf(skill), 1, 3);
                    int unhurt = Ticks(SanctuaryUnhurtSeconds + SanctuaryStepSeconds * (rank - 1));
                    var ward = RaiseWard(player, skill, slot, WardKind.Sanctuary, player.Position, player.RadiusOf(skill), SanctuaryWard,
                        unhurt + Ticks(SanctuaryAfterSeconds));
                    if (ward != null) ward.UnhurtTicks = unhurt;
                    return true;
                }
                case SkillRuleNames.NetOfHeaven: CastNet(player, skill, slot); return true;
            }
            return false;
        }

        // Where a skill aimed at a spot lands: the aim (an offset from the player) within reach, or ahead of them.
        static Vec2 AimedSpot(Player player, Vec2 aim, float reach)
        {
            var offset = aim.IsFinite && aim.Length > 1f ? aim : player.Facing * Math.Min(3, reach);
            if (offset.Length > reach) offset = offset.Normalized * reach;
            return player.Position + offset;
        }

        void RecallWards(Player player, SkillDefinition skill, int slot)
        {
            var mine = WardsOf(player).ToList();
            float reach = player.RadiusOf(skill);
            float share = player.Forked(skill, SkillForkRules.ThriftyRecall) ? ThriftyRecallShare : 1;
            float baseDamage = RollSkill(player, skill, out bool critical);
            if (mine.Count == 0)
            {
                HitArea(player, player.Position, reach, baseDamage, critical, slot + 1, player.ContextFor(skill));
                return;
            }
            foreach (var ward in mine)
            {
                var at = ward.Kind == WardKind.Wall ? (ward.At + ward.End) * 0.5f : ward.At;
                int back = TakeBack(player, ward, share);
                float damage = baseDamage * (skill.Damage + RecallPointShare * back) / Math.Max(1, skill.Damage);
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: at));
                HitArea(player, at, reach, damage, critical, slot + 1, player.ContextFor(skill));
            }
        }

        void BurstWards(Player player, SkillDefinition skill, int slot)
        {
            var mine = WardsOf(player).ToList();
            float reach = player.RadiusOf(skill);
            float baseDamage = RollSkill(player, skill, out bool critical);
            if (mine.Count == 0)
            {
                if (player.Forked(skill, SkillForkRules.ChainBurst))
                {
                    _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
                    HitArea(player, player.Position, reach, baseDamage * ChainBurstShare, critical, slot + 1, player.ContextFor(skill));
                }
                return;
            }
            // 남는 불씨 keeps the newest.
            if (player.Forked(skill, SkillForkRules.EmberWard)) mine.RemoveAt(mine.Count - 1);
            foreach (var ward in mine)
            {
                var at = ward.Kind == WardKind.Wall ? (ward.At + ward.End) * 0.5f : ward.At;
                float damage = baseDamage * (skill.Damage + BurstPointShare * WardLeft(ward)) / Math.Max(1, skill.Damage);
                _wards.Remove(ward);
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: at));
                HitArea(player, at, reach, damage, critical, slot + 1, player.ContextFor(skill));
            }
        }

        void DrawIn(Player player, SkillDefinition skill, int slot)
        {
            var mine = WardsOf(player).ToList();
            int ticks = player.DurationFor(skill);
            bool pull = player.Forked(skill, SkillForkRules.PullingWard);
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
            foreach (var enemy in _enemies)
            {
                if (enemy.IsDead || enemy.Away) continue;
                var ward = mine.FirstOrDefault(w => InWard(w, enemy.Position, enemy.Definition.Radius));
                bool near = mine.Count == 0 && Vec2.Distance(enemy.Position, player.Position) <= DrawSignReach + enemy.Definition.Radius;
                if (ward == null && !near) continue;
                Taunt(enemy, player.Id, ticks);
                if (!pull || ward == null) continue;
                var centre = ward.Kind == WardKind.Wall ? (ward.At + ward.End) * 0.5f : ward.At;
                var toward = centre - enemy.Position;
                if (toward.Length < 1e-3f) continue;
                var step = enemy.Position + toward.Normalized * Math.Min(DrawPull, toward.Length);
                if (!Collision.Overlaps(Map, step, enemy.Definition.Radius)) enemy.Position = step;
            }
            foreach (var boss in _bosses)
                if (!boss.IsDead && (mine.Any(w => InWard(w, w.Kind == WardKind.Wall ? boss.MeetLine(w.At, w.End) : boss.Meet(w.At), boss.Definition.Radius))
                    || mine.Count == 0 && Vec2.Distance(boss.Meet(player.Position), player.Position) <= DrawSignReach + boss.Definition.Radius))
                    Taunt(boss, player.Id, Math.Max(1, ticks / 2));
        }

        // All allies inside any warden's ward take WardResist percent less of every element (Docs/ElementRework.md 5).
        public const int WardResist = 10;

        bool Sheltered(Player player) => _wards.Any(w => w.Counts && Shelters(w, player));

        static bool Shelters(Ward ward, Player player) => ward.Holds(player)
            || ward.Kind == WardKind.Wall && ward.Covers(player.Position, ResonanceWallReach)
            || ward.Kind == WardKind.Circle && ward.Covers(player.Position, 0);

        // Inside one of a warden's wards for 끌어들이는 결계: around a wall, in a circle, around a sign's bearer.
        bool InWard(Ward ward, Vec2 at, float radius) => ward.Kind switch
        {
            WardKind.Wall => Combat.DistanceToSegment(at, ward.At, ward.End) <= DrawWallReach + radius,
            WardKind.Sign => Vec2.Distance(at, ward.At) <= DrawSignReach + radius,
            _ => Vec2.Distance(at, ward.At) <= ward.Radius + radius,
        };

        void CastNet(Player player, SkillDefinition skill, int slot)
        {
            float reach = player.RadiusOf(skill);
            var centre = player.Position;
            var ward = new Ward(_nextWard++, player.Id, WardKind.Net, skill.Rule, centre, reach, 1, 0, Ticks(NetHoldSeconds)) { Skill = skill, Slot = slot };
            _wards.Add(ward);
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: centre));
            foreach (var enemy in _enemies)
            {
                if (enemy.IsDead || enemy.Away || Vec2.Distance(enemy.Position, centre) > reach + enemy.Definition.Radius) continue;
                var away = enemy.Position - centre;
                var spot = away.Length <= NetGather ? enemy.Position : centre + away.Normalized * NetGather;
                if (!Collision.Overlaps(Map, spot, enemy.Definition.Radius)) enemy.Position = spot;
                enemy.Afflictions.StunTicks = Math.Max(enemy.Afflictions.StunTicks, ward.Duration);
                ward.Held.Add(enemy.Id);
            }
            foreach (var boss in _bosses)
                if (!boss.IsDead && Vec2.Distance(boss.Meet(centre), centre) <= reach + boss.Definition.Radius)
                    SlowBoss(boss, NetBossSlow, NetBossSlowSeconds);
        }

        // 결계탄's end: a short shield on the allies around where it landed; 되돌림 gives ward back for a hit.
        void WardBoltEnded(Player owner, Projectile projectile, Vec2 at, bool touching)
        {
            var skill = projectile.Skill;
            if (skill?.Rule != SkillRuleNames.WardBolt) return;
            float share = owner.Forked(skill, SkillForkRules.ThickBolt) ? ThickBoltShieldShare : BoltShieldShare;
            float amount = owner.Stats.ForSkill(skill).SkillDamageFor(owner.ContextFor(skill)) * share;
            foreach (var ally in _players)
                if (!ally.IsDead && Vec2.Distance(ally.Position, at) <= BoltShieldReach + PlayerRadius)
                    GiveShield(owner, ally, amount, Ticks(BoltShieldSeconds), 0, -1);
            if (touching && owner.Forked(skill, SkillForkRules.BoltReturn) && IsWarden(owner))
                owner.MechanicValue = Math.Min(ClassMechanics.WardMax, owner.MechanicValue + BoltReturnWard);
        }

        // 성역's first moment: nothing at all reaches those in it, a boss's ground neither (HurtPlayer, before anything).
        bool WardUnhurt(Player player)
        {
            foreach (var ward in _wards)
                if (ward.Kind == WardKind.Sanctuary && ward.UnhurtTicks > 0 && ward.Holds(player)) return true;
            return false;
        }

        // What the wards take of a blow on a player (HurtPlayer, after the priest's shield): 공명 lessens it, then the
        // signs and the sanctuary take it, then a guardian circle a share of what is left. A boss's ground (ground)
        // goes past them all.
        int WardTaken(Player player, int amount, bool ground)
        {
            if (ground || amount <= 0 || _wards.Count == 0 && !_players.Any(p => p.Warden.ResonanceTicks > 0)) return amount;
            float left = amount;
            foreach (var warden in _players)
            {
                var state = warden.Warden;
                if (state.ResonanceTicks <= 0 || warden.IsDead) continue;
                if (Vec2.Distance(player.Position, warden.Position) <= ResonanceSelfReach + PlayerRadius
                    || WardsOf(warden).Any(w => Shelters(w, player)))
                {
                    left *= 1 - state.ResonanceShare;
                    break;
                }
            }
            foreach (var ward in _wards.ToList())
            {
                if (left <= 0) break;
                if (ward.Kind != WardKind.Sign && !(ward.Kind == WardKind.Sanctuary && ward.UnhurtTicks <= 0) || !ward.Holds(player)) continue;
                float taken = Math.Min(left, ward.Health);
                ward.Health -= taken;
                left -= taken;
                if (ward.Health <= 0) BreakWard(ward);
            }
            foreach (var ward in _wards.ToList())
            {
                if (left <= 0) break;
                if (ward.Kind != WardKind.Circle || ward.Rule != SkillRuleNames.GuardianCircle || !ward.Covers(player.Position, 0)) continue;
                var owner = FindPlayer(ward.Owner);
                float share = owner != null && ward.Skill != null && owner.Forked(ward.Skill, SkillForkRules.FirmGuard) ? FirmGuardTake : GuardianTake;
                float taken = Math.Min(left * share, ward.Health);
                ward.Health -= taken;
                left -= taken;
                if (ward.Health <= 0) BreakWard(ward);
                break;
            }
            return (int)MathF.Round(left);
        }

        // A monster's or boss's shot that crosses a wall stops there (the wall takes it); one a warden's 반사막 meets
        // goes back at whoever shot it. True when it is gone.
        bool WardStops(Projectile projectile, Vec2 from)
        {
            if (projectile.Friendly || _wards.Count == 0 && !_players.Any(p => p.Warden.VeilTicks > 0)) return false;
            foreach (var player in _players)
            {
                var state = player.Warden;
                if (state.VeilTicks <= 0 || player.IsDead) continue;
                var offset = projectile.Position - player.Position;
                var skill = player.Skills.Concat(player.Ultimate == null ? Enumerable.Empty<SkillDefinition>() : new[] { player.Ultimate })
                    .FirstOrDefault(s => s.Rule == SkillRuleNames.ReflectVeil);
                float reach = skill == null ? 2 : player.RadiusOf(skill);
                if (offset.Length > reach + projectile.Radius) continue;
                if (!state.VeilRound && offset.Length > 1e-3f && Vec2.Dot(offset.Normalized, player.Facing.Normalized) < MathF.Cos(VeilArc / 2 * MathF.PI / 180)) continue;
                Reflect(player, projectile, skill);
                return true;
            }
            foreach (var ward in _wards)
            {
                if (ward.Kind != WardKind.Wall) continue;
                if (!SegmentsCross(from, projectile.Position, ward.At, ward.End)
                    && Combat.DistanceToSegment(projectile.Position, ward.At, ward.End) > WallThickness / 2 + projectile.Radius * 0.5f) continue;
                ward.Health -= BossBlow(projectile.Source, projectile.Damage);
                _events.Add(new SimEvent(SimEventType.Burst, ward.Owner, amount: WardStoppedBurst, position: projectile.Position));
                if (ward.Health <= 0) BreakWard(ward);
                return true;
            }
            return false;
        }

        void Reflect(Player player, Projectile projectile, SkillDefinition skill)
        {
            int slot = skill == null ? 0 : Math.Max(0, player.Skills.ToList().IndexOf(skill));
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: projectile.Position));
            if (FindEnemy(projectile.Source) is Enemy enemy && !enemy.IsDead)
                HitEnemy(player, enemy, projectile.Damage, false, projectile.Position, SkillTag.Magic, slot + 1, thorns: true);
            else if (FindBoss(projectile.Source) is Boss boss && !boss.IsDead)
                HitBoss(player, boss, projectile.Damage * VeilBossShare, false, SkillTag.Magic, slot + 1, thorns: true);
        }

        static bool SegmentsCross(Vec2 a, Vec2 b, Vec2 c, Vec2 d)
        {
            static float Cross(Vec2 o, Vec2 p, Vec2 q) => (p.X - o.X) * (q.Y - o.Y) - (p.Y - o.Y) * (q.X - o.X);
            float d1 = Cross(c, d, a), d2 = Cross(c, d, b), d3 = Cross(a, b, c), d4 = Cross(a, b, d);
            return (d1 > 0) != (d2 > 0) && (d3 > 0) != (d4 > 0);
        }

        // Monsters do not go through a wall: one inside it is put back on the side it is on (after they move,
        // World.Step). One pressed against it strikes it once a second; 가시 벽 strikes back. Bosses go through.
        void KeepOffWards()
        {
            foreach (var ward in _wards.ToList())
            {
                if (ward.Kind != WardKind.Wall) continue;
                var owner = FindPlayer(ward.Owner);
                foreach (var enemy in _enemies)
                {
                    if (enemy.IsDead || enemy.Away) continue;
                    float keep = WallThickness / 2 + enemy.Definition.Radius;
                    var closest = ClosestOnSegment(enemy.Position, ward.At, ward.End);
                    var away = enemy.Position - closest;
                    float gap = away.Length;
                    if (gap > keep + 0.1f) continue;
                    if (gap < keep)
                    {
                        var along = ward.End - ward.At;
                        var normal = gap > 1e-3f ? away / gap : new Vec2(-along.Y, along.X).Normalized;
                        var spot = closest + normal * keep;
                        if (!Collision.Overlaps(Map, spot, enemy.Definition.Radius)) enemy.Position = spot;
                    }
                    if (ward.Clocks.TryGetValue(enemy.Id, out int clock) && clock > 0) continue;
                    ward.Clocks[enemy.Id] = Ticks(WallStrikeSeconds);
                    ward.Health -= enemy.Damage;
                    if (owner != null && ward.Skill != null && owner.Forked(ward.Skill, SkillForkRules.ThornBarrier))
                        HitEnemy(owner, enemy, enemy.Damage * ThornWallShare, false, closest, SkillTag.None, ward.Slot + 1, knockback: false, thorns: true);
                    if (ward.Health <= 0)
                    {
                        BreakWard(ward);
                        break;
                    }
                }
            }
        }

        static Vec2 ClosestOnSegment(Vec2 point, Vec2 a, Vec2 b)
        {
            var ab = b - a;
            float length = ab.LengthSquared;
            if (length < 1e-6f) return a;
            float t = Math.Clamp(Vec2.Dot(point - a, ab) / length, 0, 1);
            return a + ab * t;
        }

        void UpdateWarden()
        {
            foreach (var player in _players)
            {
                if (!IsWarden(player) || player.IsDead) continue;
                var state = player.Warden;
                if (!state.Primed)
                {
                    state.Primed = true;
                    player.MechanicValue = ClassMechanics.WardMax;
                }
                if (state.VeilTicks > 0) state.VeilTicks--;
                if (state.ResonanceTicks > 0) state.ResonanceTicks--;
                bool standing = WardsOf(player).Any();
                if (standing || player.MechanicValue >= ClassMechanics.WardMax) state.FillClock = Ticks(WardFillSeconds);
                else if (--state.FillClock <= 0)
                {
                    state.FillClock = Ticks(WardFillSeconds);
                    player.MechanicValue = Math.Min(ClassMechanics.WardMax, player.MechanicValue + 1);
                }
            }
            if (_wards.Count == 0) return;
            foreach (var ward in _wards.ToList())
            {
                var owner = FindPlayer(ward.Owner);
                // A warden gone from the world or fallen takes theirs with them.
                if (owner == null || owner.IsDead)
                {
                    _wards.Remove(ward);
                    continue;
                }
                foreach (var id in ward.Clocks.Keys.ToList())
                    if (--ward.Clocks[id] <= 0) ward.Clocks.Remove(id);
                if (ward.UnhurtTicks > 0) ward.UnhurtTicks--;
                if (ward.Kind == WardKind.Sign)
                {
                    var bearer = FindPlayer(ward.Bearer);
                    if (bearer == null || bearer.IsDead)
                    {
                        TakeBack(owner, ward, 1);
                        continue;
                    }
                    ward.At = bearer.Position;
                }
                if (owner.Warden.ResonanceTicks > 0 && owner.Warden.ResonanceMends && ward.Counts && Tick % TicksPerSecond == 0)
                    ward.Health = Math.Min(ward.MaxHealth, ward.Health + ward.MaxHealth * RingingShare);
                if (ward.Kind == WardKind.Circle) WorkCircle(owner, ward);
                if (--ward.Ticks > 0) continue;
                if (ward.Kind == WardKind.Net) BurstNet(owner, ward);
                else TakeBack(owner, ward, 1);
                _wards.Remove(ward);
            }
        }

        void WorkCircle(Player owner, Ward ward)
        {
            if (ward.Rule == SkillRuleNames.SealCircle)
            {
                int hold = Ticks(ward.Skill != null && owner.Forked(ward.Skill, SkillForkRules.TightSeal) ? TightSealSeconds : SealHoldSeconds);
                foreach (var enemy in _enemies)
                {
                    if (enemy.IsDead || enemy.Away || Vec2.Distance(enemy.Position, ward.At) > ward.Radius + enemy.Definition.Radius) continue;
                    if (ward.Clocks.TryGetValue(enemy.Id, out int clock) && clock > 0) continue;
                    ward.Clocks[enemy.Id] = Ticks(SealAgainSeconds);
                    enemy.Afflictions.StunTicks = Math.Max(enemy.Afflictions.StunTicks, hold);
                }
                foreach (var boss in _bosses)
                    if (!boss.IsDead && Vec2.Distance(boss.Meet(ward.At), ward.At) <= ward.Radius + boss.Definition.Radius)
                        SlowBoss(boss, SealBossSlow, 1);
            }
            else if (ward.Rule == SkillRuleNames.GuardianCircle)
            {
                bool second = Tick % TicksPerSecond == 0;
                foreach (var ally in _players)
                    if (second && !ally.IsDead && ward.Covers(ally.Position, 0))
                        ally.Health = Math.Min(ally.Stats.MaxHealth, ally.Health + Healed(ally, ally.Stats.MaxHealth * GuardianMend));
                foreach (var enemy in _enemies)
                    if (!enemy.IsDead && !enemy.Away && Vec2.Distance(enemy.Position, ward.At) <= ward.Radius + enemy.Definition.Radius)
                        enemy.Afflictions.ChillTicks = Math.Max(enemy.Afflictions.ChillTicks, Ticks(0.5f));
                foreach (var boss in _bosses)
                    if (second && !boss.IsDead && Vec2.Distance(boss.Meet(ward.At), ward.At) <= ward.Radius + boss.Definition.Radius)
                        SlowBoss(boss, GuardianBossSlow, 1);
            }
        }

        void BurstNet(Player owner, Ward ward)
        {
            var skill = ward.Skill;
            if (skill == null) return;
            float damage = RollSkill(owner, skill, out bool critical);
            _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: ward.Slot, position: ward.At));
            HitArea(owner, ward.At, NetBurstRadius, damage, critical, ward.Slot + 1, owner.ContextFor(skill));
        }

        // Tests' ways in: a monster's shot from source, and a boss's ground under a player.
        internal Projectile ShootFor(int source, Vec2 at, Vec2 velocity, float damage)
        {
            var shot = new Projectile(_nextId++, source, 0, at, velocity, 0.2f, damage, Ticks(3));
            _projectiles.Add(shot);
            return shot;
        }

        internal int HurtByGround(Player player, float damage) => HurtPlayer(player, 0, damage, ground: true);

        void ClearWarden(Player player)
        {
            player.Warden.Clear();
            _wards.RemoveAll(w => w.Owner == player.Id);
            if (IsWarden(player)) player.MechanicValue = 0;
        }
    }
}
