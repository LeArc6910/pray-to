using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // An artillerist's moment (World.Artillery.cs): the host's alone, never saved.
    public sealed class ArtilleryState
    {
        // What the swings and shots since the last blow that landed are worth in ammunition, and what is on the way to a
        // whole round.
        internal float Swung;
        internal float Feed;
        internal long LastShell = -1;
        // 집중 포화: who every turret aims at (0: the next to come near), and 유도 신호탄's mark.
        internal int FocusId;
        internal int FocusTicks;
        internal int FocusSpan;
        internal SkillDefinition Focus;
        internal Vec2 FocusAt;
        internal int SpotId;
        internal int SpotTicks;

        internal void Clear()
        {
            Swung = 0;
            Feed = 0;
            FocusId = 0;
            FocusTicks = 0;
            Focus = null;
            SpotId = 0;
            SpotTicks = 0;
        }
    }

    // The artillerist (Docs/ClassW3/artillery.md): turrets that stand where they are put and fire by themselves, each shot
    // from the weapon in its owner's hand. The basic attack that lands feeds them (탄약): a fed shot has the next one ready
    // sooner. Two stand at most, but for the ultimates'. Only the host's simulation runs it.
    public sealed partial class World
    {
        public const string ArtilleryId = "artillery";
        public const int MaxTurrets = 2;
        // Rounds a landed attack brings for each second it takes to make, so a slow cannon feeds as well as a quick gun.
        public const float AmmoPerSecond = 2.4f;
        public const float AmmoSwungMost = 2.5f;
        public const float FedPace = 0.6f;
        public const int ShellAmmo = 3;
        public const float GunnerySkillAmmo = 1.5f;
        public const float GunneryMore = 0.35f;
        public const float GunnerySeconds = 5;
        public const float TurretReach = 4;
        public const float TurretSpace = 1.1f;
        public const float GunSeconds = 0.8f;
        public const float MortarSeconds = 2.4f;
        public const float ScatterSeconds = 1.1f;
        public const float SiegeSeconds = 1.25f;
        public const float BatterySeconds = 0.4f;
        public const float LongTurretReach = 11;
        public const float TwinShare = 0.65f;
        public const float MortarNear = 2;
        public const float MortarFlight = 0.6f;
        public const float SiegeFlight = 0.7f;
        public const float ScatterArc = 80;
        public const float WideArc = 130;
        public const float ScatterWider = 1;
        public const float ScatterPush = 1.6f;
        public const float ScatterChillSeconds = 1.5f;
        public const float SpotSeconds = 5;
        public const float SpotMore = 0.15f;
        public const int ClusterCount = 4;
        public const float ClusterShare = 0.45f;
        public const float ClusterRadius = 1;
        public const float ClusterAway = 1.4f;
        public const float MoveAirSeconds = 0.45f;
        public const float HeavyMore = 1.6f;
        public const float HeavyStunSeconds = 0.8f;
        public const float QuickSeconds = 4;
        public const float QuickPace = 0.667f;
        public const float FocusReach = 14;
        public const float FocusMore = 0.4f;
        public const float FocusCrack = 0.25f;
        public const float ChainFocusReach = 8;
        public const float ChainFocusSeconds = 2;
        public const float CratePace = 0.8f;
        public const float CrateBlastDamage = 420;
        public const float CrateBlastRadius = 2.5f;
        public const float CrateShare = 12;
        public const float BunkerLess = 0.25f;
        public const float BunkerBeat = 0.5f;
        public const float BunkerShock = 80;
        public const int ScreenStopped = 8;
        public const float FreshMore = 0.6f;
        public const float MissionDelay = 1;
        public const float MissionFlight = 0.6f;
        public const float MissionShell = 1.6f;
        public const float TightRadius = 1.8f;
        public const float BatteryAway = 1.3f;

        internal enum TurretKind : byte
        {
            Gun,
            Mortar,
            Scatter,
            Siege,
            Battery,
        }

        internal sealed class Turret
        {
            internal int Id;
            internal int Owner;
            internal int Slot;
            internal SkillDefinition Skill;
            internal TurretKind Kind;
            internal Vec2 At;
            internal Vec2 AimAt;
            internal float Reach;
            internal int Ticks;
            internal int Span;
            // Ticks to the next shot, of flying where it is moved to, and of 빠른 재배치.
            internal int Next;
            internal int Air;
            internal int Quick;
            internal bool Fed;
            internal bool Supplied;

            internal bool Counts => Kind <= TurretKind.Scatter;
        }

        internal enum ShellKind : byte
        {
            Mortar,
            Siege,
            Mission,
            Cluster,
            Landing,
        }

        // Something coming down on a spot: it strikes there and nowhere on the way, over walls.
        sealed class FallingShell
        {
            internal int Owner;
            internal int Slot;
            internal SkillDefinition Skill;
            internal ShellKind Kind;
            internal Vec2 At;
            internal float Radius;
            internal float Damage;
            internal bool Critical;
            internal int Ticks;
        }

        internal sealed class AmmoCrate
        {
            internal int Owner;
            internal int Slot;
            internal SkillDefinition Skill;
            internal Vec2 At;
            internal float Radius;
            internal int Ticks;
            internal int Span;
        }

        internal sealed class Bunker
        {
            internal int Owner;
            internal int Slot;
            internal SkillDefinition Skill;
            internal Turret Turret;
            internal Vec2 At;
            internal float Radius;
            internal int Ticks;
            internal int Span;
            internal int Beat;
            internal int Stops;
        }

        internal sealed class FireMission
        {
            internal int Owner;
            internal int Slot;
            internal SkillDefinition Skill;
            internal Vec2 At;
            internal float Radius;
            internal int Count;
            internal int Sent;
            internal int Age;
            internal int Span;
        }

        readonly List<Turret> _turrets = new List<Turret>();
        readonly List<FallingShell> _shells = new List<FallingShell>();
        readonly List<AmmoCrate> _crates = new List<AmmoCrate>();
        readonly List<Bunker> _bunkers = new List<Bunker>();
        readonly List<FireMission> _missions = new List<FireMission>();

        // What stands, for the tests, the bots and playtests.
        public int TurretCount => _turrets.Count;
        public int TurretsOf(Player player) => _turrets.Count(t => t.Owner == player.Id && t.Counts);
        public IEnumerable<Vec2> TurretSpots => _turrets.Select(t => t.At);
        internal IReadOnlyList<Turret> Turrets => _turrets;
        internal IReadOnlyList<AmmoCrate> Crates => _crates;
        internal IReadOnlyList<Bunker> Bunkers => _bunkers;
        internal IReadOnlyList<FireMission> Missions => _missions;
        internal int ShellCount => _shells.Count;

        static bool IsArtillery(Player player) => player?.Mechanic?.Id == ClassMechanics.Ammo;

        // The skills that do nothing with no turret standing.
        public static bool NeedsTurret(string rule) => rule == SkillRuleNames.MoveTurrets || rule == SkillRuleNames.Detonate;

        bool CanUseArtillery(Player player, SkillDefinition skill) => !NeedsTurret(skill.Rule) || TurretsOf(player) > 0;

        internal static bool IsTurretRule(string rule) =>
            rule == SkillRuleNames.GunTurret || rule == SkillRuleNames.MortarTurret || rule == SkillRuleNames.ScatterTurret
            || rule == SkillRuleNames.SiegeCannon || rule == SkillRuleNames.Battery;

        // A turret's blow at the one 집중 포화 or 유도 신호탄 marked.
        float ArtilleryDealt(Player player, int id, int cause)
        {
            var state = player.Artillery;
            if (state.FocusTicks <= 0 && state.SpotTicks <= 0) return 1;
            if (state.FocusId != id && state.SpotId != id || !IsTurretRule(CauseSkill(player, cause)?.Rule)) return 1;
            return 1 + (state.FocusTicks > 0 && state.FocusId == id ? FocusMore : 0) + (state.SpotTicks > 0 && state.SpotId == id ? SpotMore : 0);
        }

        // 무너지는 방어: the armor of the one the turrets aim at, for anyone's blows.
        float CrackedArmor(int id, float armor)
        {
            if (armor <= 0) return armor;
            foreach (var player in _players)
                if (player.Artillery.FocusTicks > 0 && player.Artillery.FocusId == id && player.Forked(player.Artillery.Focus, SkillForkRules.CrackFocus)) return armor * (1 - FocusCrack);
            return armor;
        }

        int ArtilleryTaken(Player player, int amount)
        {
            foreach (var bunker in _bunkers)
                if (Vec2.Distance(bunker.At, player.Position) <= bunker.Radius + PlayerRadius) return (int)MathF.Round(amount * (1 - BunkerLess));
            return amount;
        }

        // 막는 장막 stops what a monster shot as it comes in from outside, so many of them.
        bool ScreenStops(Projectile projectile, Vec2 from)
        {
            if (projectile.Friendly || _bunkers.Count == 0) return false;
            foreach (var bunker in _bunkers)
            {
                if (bunker.Stops <= 0 || Vec2.Distance(from, bunker.At) <= bunker.Radius
                    || Combat.DistanceToSegment(bunker.At, from, projectile.Position) > bunker.Radius + projectile.Radius) continue;
                bunker.Stops--;
                var way = projectile.Position - bunker.At;
                _events.Add(new SimEvent(SimEventType.Burst, bunker.Owner, amount: WardStoppedBurst, position: bunker.At + way.Normalized * Math.Min(way.Length, bunker.Radius)));
                return true;
            }
            return false;
        }

        // Each attack made is worth ammunition by how long it takes; a blow that lands brings it in.
        void SwingFeeds(Player player)
        {
            if (!IsArtillery(player)) return;
            player.Artillery.Swung = Math.Min(player.Artillery.Swung + player.AttackRecovery * TickSeconds, AmmoSwungMost);
        }

        void GainAmmo(Player player, float rounds)
        {
            if (!IsArtillery(player) || player.IsDead) return;
            var state = player.Artillery;
            int before = player.MechanicValue;
            state.Feed += rounds;
            int whole = (int)state.Feed;
            state.Feed -= whole;
            player.MechanicValue = Math.Min(ClassMechanics.AmmoMax, player.MechanicValue + whole);
            if (player.MechanicValue < ClassMechanics.AmmoMax) return;
            state.Feed = 0;
            if (before < ClassMechanics.AmmoMax && KnownRule(player, SkillRuleNames.Gunnery) is SkillDefinition gunnery) CuePassive(player, gunnery);
        }

        void ArtilleryStruck(Player player, Enemy enemy, Boss boss, int cause)
        {
            var state = player.Artillery;
            if (cause == 0)
            {
                if (state.Swung <= 0 || !IsArtillery(player)) return;
                float swung = state.Swung;
                state.Swung = 0;
                GainAmmo(player, swung * AmmoPerSecond * (KnowsPassive(player, SkillRuleNames.Gunnery) ? GunnerySkillAmmo : 1));
                return;
            }
            var skill = CauseSkill(player, cause);
            if (skill?.Rule != SkillRuleNames.ShellShot || state.LastShell == Tick) return;
            state.LastShell = Tick;
            GainAmmo(player, ShellAmmo);
            if (!player.Forked(skill, SkillForkRules.SpotterShell) || (enemy?.IsDead ?? boss.IsDead)) return;
            state.SpotId = enemy?.Id ?? boss.Id;
            state.SpotTicks = Ticks(SpotSeconds);
        }

        // 확산탄: four small shells round where the shell burst.
        void ArtilleryShotEnded(Player owner, Projectile projectile, Vec2 at)
        {
            var skill = projectile.Skill;
            if (skill.Rule != SkillRuleNames.ShellShot || !owner.Forked(skill, SkillForkRules.ClusterShell)) return;
            var way = projectile.Velocity.Normalized;
            for (int i = 0; i < ClusterCount; i++)
                Lob(owner, skill, projectile.Cause, ShellKind.Cluster, at, at + Rotate(way, MathF.PI * (0.25f + 0.5f * i)) * ClusterAway,
                    ClusterRadius, projectile.Damage * ClusterShare, projectile.Critical, Ticks(0.3f));
        }

        // What an artillerist's skill does (Perform calls it); false for the one it leaves to the usual (포탄 사격).
        bool PerformArtillery(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            switch (skill.Rule)
            {
                case SkillRuleNames.GunTurret: RaiseTurret(player, skill, slot, TurretKind.Gun, GroundSpot(player, aim, TurretReach)); return true;
                case SkillRuleNames.MortarTurret: RaiseTurret(player, skill, slot, TurretKind.Mortar, GroundSpot(player, aim, TurretReach)); return true;
                case SkillRuleNames.ScatterTurret: RaiseTurret(player, skill, slot, TurretKind.Scatter, GroundSpot(player, aim, TurretReach)); return true;
                case SkillRuleNames.SiegeCannon: RaiseTurret(player, skill, slot, TurretKind.Siege, GroundSpot(player, aim, TurretReach)); return true;
                case SkillRuleNames.Battery:
                {
                    int count = player.CountOf(skill);
                    for (int i = 0; i < count; i++)
                    {
                        var way = Rotate(new Vec2(1, 1).Normalized, 2 * MathF.PI * i / count);
                        RaiseTurret(player, skill, slot, TurretKind.Battery, Collision.Move(Map, player.Position, 0.2f, way * BatteryAway), i);
                    }
                    return true;
                }
                case SkillRuleNames.MoveTurrets: MoveTurrets(player, skill, slot, aim); return true;
                case SkillRuleNames.FocusFire:
                {
                    var state = player.Artillery;
                    state.Focus = skill;
                    state.FocusTicks = state.FocusSpan = player.DurationFor(skill);
                    state.FocusAt = AimedSpot(player, aim, skill.Range);
                    state.FocusId = NearestTo(player, state.FocusAt, player.Position, skill.Range);
                    return true;
                }
                case SkillRuleNames.AmmoCrate:
                {
                    if (IsArtillery(player)) GainAmmo(player, ClassMechanics.AmmoMax);
                    foreach (var old in _crates.Where(c => c.Owner == player.Id).ToList()) CrateGone(player, old);
                    int ticks = player.DurationFor(skill);
                    _crates.Add(new AmmoCrate { Owner = player.Id, Slot = slot, Skill = skill, At = GroundSpot(player, aim, skill.Range), Radius = player.RadiusOf(skill), Ticks = ticks, Span = ticks });
                    return true;
                }
                case SkillRuleNames.BunkerField:
                {
                    _bunkers.RemoveAll(b => b.Owner == player.Id);
                    int stops = player.Forked(skill, SkillForkRules.ScreenBunker) ? ScreenStopped : 0;
                    var mine = _turrets.Where(t => t.Owner == player.Id && t.Counts).ToList();
                    int ticks = player.DurationFor(skill);
                    foreach (var turret in mine.Count > 0 ? mine : new List<Turret> { null })
                        _bunkers.Add(new Bunker
                        {
                            Owner = player.Id, Slot = slot, Skill = skill, Turret = turret, At = turret?.At ?? player.Position, Radius = player.RadiusOf(skill),
                            Ticks = ticks, Span = ticks, Beat = Ticks(BunkerBeat), Stops = stops,
                        });
                    return true;
                }
                case SkillRuleNames.Detonate: Detonate(player, skill, slot); return true;
                case SkillRuleNames.FireMission:
                {
                    bool tight = player.Forked(skill, SkillForkRules.TightMission);
                    _missions.Add(new FireMission
                    {
                        Owner = player.Id, Slot = slot, Skill = skill, At = AimedSpot(player, aim, skill.Range),
                        Radius = tight ? TightRadius : player.RadiusOf(skill), Count = player.CountOf(skill), Span = Ticks(MissionDelay) + player.DurationFor(skill),
                    });
                    return true;
                }
                default:
                    return false;
            }
        }

        void RaiseTurret(Player player, SkillDefinition skill, int slot, TurretKind kind, Vec2 at, int order = 0)
        {
            // Not on top of another, but for the one that makes room for this.
            if (kind != TurretKind.Battery)
            {
                var standing = _turrets.Where(t => t.Owner == player.Id && t.Counts).ToList();
                var leaving = kind != TurretKind.Siege && standing.Count >= MaxTurrets ? standing[0] : null;
                at = BesideTurrets(player, at, _turrets.Where(t => t != leaving).ToList());
            }
            int ticks = player.DurationFor(skill);
            var turret = new Turret
            {
                Id = _nextId++, Owner = player.Id, Slot = slot, Skill = skill, Kind = kind, At = at, AimAt = at + player.Facing,
                Reach = kind == TurretKind.Gun && player.Forked(skill, SkillForkRules.LongTurret) ? LongTurretReach
                    : skill.Range + (player.Forked(skill, SkillForkRules.WideScatter) ? ScatterWider : 0),
                Ticks = ticks, Span = ticks, Next = Ticks(kind == TurretKind.Battery ? BatterySeconds * (1 + order * 0.25f) : 0.4f),
            };
            if (turret.Counts && KnowsPassive(player, SkillRuleNames.Gunnery)) turret.Ticks = turret.Span = ticks + Ticks(GunnerySeconds);
            _turrets.Add(turret);
            if (!turret.Counts) return;
            var mine = _turrets.Where(t => t.Owner == player.Id && t.Counts).ToList();
            for (int i = 0; i < mine.Count - MaxTurrets; i++) TurretGone(mine[i]);
        }

        // A step aside from the turrets already there: to whichever side has room, for one of them is often a wall.
        Vec2 BesideTurrets(Player player, Vec2 at, List<Turret> others)
        {
            float Gap(Vec2 spot) => others.Count == 0 ? float.MaxValue : others.Min(t => Vec2.Distance(t.At, spot));
            var best = at;
            float most = Gap(at);
            if (most >= TurretSpace) return at;
            var side = new Vec2(-player.Facing.Y, player.Facing.X);
            foreach (var way in new[] { side, side * -1, player.Facing, player.Facing * -1 })
            {
                var spot = Collision.Move(Map, at, 0.2f, way * (TurretSpace + 0.1f));
                float gap = Gap(spot);
                if (gap >= TurretSpace) return spot;
                if (gap <= most) continue;
                best = spot;
                most = gap;
            }
            return best;
        }

        void TurretGone(Turret turret)
        {
            if (_turrets.Remove(turret)) Pass(ShownKind.TurretGone, turret.Owner, turret.At, ticks: Ticks(TurretGoneSeconds), value: (byte)turret.Kind);
        }

        // Every turret flies to the aim and comes down side by side; the ground there takes one blow.
        void MoveTurrets(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            var spot = GroundSpot(player, aim, skill.Range);
            var mine = _turrets.Where(t => t.Owner == player.Id && t.Counts).ToList();
            var side = new Vec2(-player.Facing.Y, player.Facing.X);
            int air = Ticks(MoveAirSeconds), more = player.DurationFor(skill);
            for (int i = 0; i < mine.Count; i++)
            {
                var turret = mine[i];
                var to = mine.Count == 1 ? spot : Collision.Move(Map, spot, 0.2f, side * ((i - (mine.Count - 1) * 0.5f) * 1.3f));
                if (i > 0) to = BesideTurrets(player, to, mine.GetRange(0, i));
                Pass(ShownKind.TurretMove, player.Id, turret.At, to, ticks: air, value: (byte)turret.Kind);
                turret.At = to;
                turret.AimAt = to + player.Facing;
                turret.Air = air;
                turret.Next = Math.Min(turret.Next, Ticks(0.15f));
                turret.Ticks = Math.Min(turret.Span, turret.Ticks + more);
                if (player.Forked(skill, SkillForkRules.QuickSetup)) turret.Quick = Ticks(QuickSeconds) + air;
            }
            float damage = RollSkill(player, skill, out bool critical) * (player.Forked(skill, SkillForkRules.HeavyLanding) ? HeavyMore : 1);
            _shells.Add(new FallingShell { Owner = player.Id, Slot = slot, Skill = skill, Kind = ShellKind.Landing, At = spot, Radius = player.RadiusOf(skill), Damage = damage, Critical = critical, Ticks = air });
        }

        void Detonate(Player player, SkillDefinition skill, int slot)
        {
            var tags = player.ContextFor(skill);
            foreach (var turret in _turrets.Where(t => t.Owner == player.Id && t.Counts).ToList())
            {
                float left = turret.Ticks / (float)turret.Span;
                _turrets.Remove(turret);
                float damage = RollSkill(player, skill, out bool critical) * (player.Forked(skill, SkillForkRules.FreshBlast) ? 1 + FreshMore * left : 1);
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: turret.At));
                HitArea(player, turret.At, player.RadiusOf(skill), damage, critical, slot + 1, tags);
                for (int i = 0; i < player.Skills.Count; i++)
                    if (player.Skills[i] == turret.Skill)
                    {
                        int waiting = player.CooldownTicks(i);
                        if (waiting > 0) player.ShortenCooldown(i, player.Forked(skill, SkillForkRules.Salvage) ? waiting : waiting / 2);
                    }
            }
        }

        // Throws a shell from one place onto another.
        void Lob(Player owner, SkillDefinition skill, int slot, ShellKind kind, Vec2 from, Vec2 at, float radius, float damage, bool critical, int ticks)
        {
            Pass(ShownKind.Shell, owner.Id, from, at, radius, ticks, (byte)kind);
            _shells.Add(new FallingShell { Owner = owner.Id, Slot = slot, Skill = skill, Kind = kind, At = at, Radius = radius, Damage = damage, Critical = critical, Ticks = ticks });
        }

        // Whom an owner's turrets may shoot at from there: not a boss still beyond them (HitBoss turns that away).
        List<(int Id, Vec2 At, Enemy Enemy, Boss Boss)> PreyNear(Player owner, Vec2 at, float reach) =>
            BodiesNear(at, reach).Where(b => b.Boss == null || !b.Boss.Invulnerable && b.Boss.CountedFor.Contains(owner.Id)).ToList();

        // The one nearest a spot of those within reach of another; 0 for none.
        int NearestTo(Player owner, Vec2 spot, Vec2 from, float reach) =>
            PreyNear(owner, from, reach).OrderBy(b => Vec2.Distance(b.At, spot)).ThenBy(b => b.Id).Select(b => b.Id).FirstOrDefault();

        // Where a turret shoots: at the one marked, or the nearest it sees; a mortar at the thick of them, over walls; a
        // siege gun at the toughest.
        Vec2? TurretTarget(Player owner, Turret turret)
        {
            var state = owner.Artillery;
            int focus = state.FocusTicks > 0 ? state.FocusId : 0, spot = state.SpotTicks > 0 ? state.SpotId : 0;
            bool lobs = turret.Kind == TurretKind.Mortar || turret.Kind == TurretKind.Siege;
            float reach = focus != 0 && turret.Kind != TurretKind.Scatter ? Math.Max(turret.Reach, FocusReach) : turret.Reach;
            var bodies = PreyNear(owner, turret.At, reach);
            if (turret.Kind == TurretKind.Mortar) bodies.RemoveAll(b => Vec2.Distance(b.At, turret.At) < MortarNear);
            if (!lobs) bodies.RemoveAll(b => !ClearLine(turret.At, b.At, ThinLine));
            if (bodies.Count == 0) return null;
            foreach (int marked in new[] { focus, spot })
                if (marked != 0)
                    foreach (var body in bodies)
                        if (body.Id == marked) return body.At;
            if (reach > turret.Reach) bodies.RemoveAll(b => Vec2.Distance(b.At, turret.At) > turret.Reach + (b.Enemy?.Definition.Radius ?? b.Boss.Definition.Radius));
            if (bodies.Count == 0) return null;
            float Near((int Id, Vec2 At, Enemy Enemy, Boss Boss) b) => Vec2.Distance(b.At, turret.At);
            if (turret.Kind == TurretKind.Mortar)
            {
                float wide = owner.RadiusOf(turret.Skill);
                return bodies.OrderByDescending(b => bodies.Count(o => Vec2.Distance(o.At, b.At) <= wide) + (b.Boss != null ? 2 : 0)).ThenBy(Near).ThenBy(b => b.Id).First().At;
            }
            if (turret.Kind == TurretKind.Siege)
                return bodies.OrderByDescending(b => b.Boss?.MaxHealth ?? b.Enemy.MaxHealth).ThenBy(Near).ThenBy(b => b.Id).First().At;
            return bodies.OrderBy(Near).ThenBy(b => b.Id).First().At;
        }

        static float TurretSeconds(TurretKind kind) => kind switch
        {
            TurretKind.Gun => GunSeconds,
            TurretKind.Mortar => MortarSeconds,
            TurretKind.Scatter => ScatterSeconds,
            TurretKind.Siege => SiegeSeconds,
            _ => BatterySeconds,
        };

        void FireTurret(Player owner, Turret turret, Vec2 target)
        {
            var skill = turret.Skill;
            var way = (target - turret.At).Normalized;
            if (way.LengthSquared < 0.5f) way = (turret.AimAt - turret.At).Normalized;
            float damage = RollSkill(owner, skill, out bool critical) * (KnowsPassive(owner, SkillRuleNames.Gunnery) ? 1 + GunneryMore : 1);
            var tags = owner.ContextFor(skill);
            var barrel = turret.At + way * 0.45f;
            Pass(ShownKind.TurretShot, owner.Id, turret.At, turret.At + way, ticks: Ticks(MuzzleSeconds), value: (byte)((int)turret.Kind | (turret.Fed ? 8 : 0)));
            switch (turret.Kind)
            {
                case TurretKind.Gun:
                case TurretKind.Battery:
                {
                    bool twin = owner.Forked(skill, SkillForkRules.TwinTurret);
                    var side = new Vec2(-way.Y, way.X) * 0.17f;
                    for (int i = 0; i < (twin ? 2 : 1); i++)
                        _projectiles.Add(new Projectile(_nextId++, owner.Id, turret.Slot, twin ? barrel + side * (i * 2 - 1) : barrel, way * skill.Speed, TurretShotRadius,
                            damage * (twin ? TwinShare : 1), Ticks((Math.Max(turret.Reach, Vec2.Distance(turret.At, target)) + 1) / skill.Speed), friendly: true, tags: tags, skill: skill, critical: critical)
                            { PiercesLeft = owner.PiercesOf(skill) });
                    break;
                }
                case TurretKind.Mortar:
                {
                    bool twin = owner.Forked(skill, SkillForkRules.TwinMortar);
                    for (int i = 0; i < (twin ? 2 : 1); i++)
                        Lob(owner, skill, turret.Slot, ShellKind.Mortar, turret.At, target + (i == 0 ? default : way * 0.5f), owner.RadiusOf(skill), damage * (twin ? TwinShare : 1), critical,
                            Ticks(MortarFlight + i * 0.25f));
                    break;
                }
                case TurretKind.Siege:
                    Lob(owner, skill, turret.Slot, ShellKind.Siege, turret.At, target, owner.RadiusOf(skill), damage, critical, Ticks(SiegeFlight));
                    break;
                case TurretKind.Scatter:
                {
                    float arc = owner.Forked(skill, SkillForkRules.WideScatter) ? WideArc : ScatterArc;
                    foreach (var body in PreyNear(owner, turret.At, turret.Reach))
                    {
                        if (!Combat.InArc(turret.At, way, body.At, body.Enemy?.Definition.Radius ?? body.Boss.Definition.Radius, turret.Reach, arc) || !ClearLine(turret.At, body.At, ThinLine)) continue;
                        if (body.Boss != null) HitBoss(owner, body.Boss, damage, critical, tags, turret.Slot + 1);
                        else
                        {
                            HitEnemy(owner, body.Enemy, damage, critical, turret.At, tags, turret.Slot + 1, push: ScatterPush);
                            if (owner.Forked(skill, SkillForkRules.ChillScatter)) Hobble(body.Id, Ticks(ScatterChillSeconds));
                        }
                    }
                    break;
                }
            }
        }

        public const float TurretShotRadius = 0.15f;

        void ClearArtillery(Player player)
        {
            player.Artillery.Clear();
            if (IsArtillery(player)) player.MechanicValue = 0;
        }

        void CrateGone(Player owner, AmmoCrate crate)
        {
            _crates.Remove(crate);
            if (owner == null || !owner.Forked(crate.Skill, SkillForkRules.BlastCrate)) return;
            float damage = RollShare(owner, crate.Skill, CrateBlastDamage, out bool critical);
            _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: crate.Slot, position: crate.At));
            HitArea(owner, crate.At, CrateBlastRadius, damage, critical, crate.Slot + 1, owner.ContextFor(crate.Skill));
        }

        // Once a tick: who is marked, the turrets and what feeds them, the shells in the air and the calls for fire.
        void UpdateArtillery()
        {
            foreach (var player in _players)
            {
                var state = player.Artillery;
                if (state.SpotTicks > 0 && (--state.SpotTicks <= 0 || AfflictionsOf(state.SpotId) == null)) state.SpotTicks = state.SpotId = 0;
                if (state.FocusTicks <= 0) continue;
                if (--state.FocusTicks <= 0 || state.Focus == null)
                {
                    state.FocusTicks = state.FocusId = 0;
                    continue;
                }
                if (state.FocusId == 0) state.FocusId = NearestTo(player, state.FocusAt, player.Position, state.Focus.Range);
                else if (AfflictionsOf(state.FocusId) == null)
                {
                    int next = player.Forked(state.Focus, SkillForkRules.ChainFocus) ? NearestTo(player, state.FocusAt, state.FocusAt, ChainFocusReach) : 0;
                    state.FocusId = next;
                    if (next == 0) state.FocusTicks = 0;
                    else state.FocusTicks = Math.Min(state.FocusSpan, state.FocusTicks + Ticks(ChainFocusSeconds));
                }
                if (state.FocusId != 0) state.FocusAt = FindEnemy(state.FocusId)?.Position ?? FindBoss(state.FocusId)?.Position ?? state.FocusAt;
            }
            foreach (var crate in _crates.ToList())
            {
                var owner = FindPlayer(crate.Owner);
                if (owner == null || --crate.Ticks <= 0) CrateGone(owner, crate);
                else if (owner.Forked(crate.Skill, SkillForkRules.ShareCrate))
                    foreach (var ally in _players)
                        if (!ally.IsDead && Vec2.Distance(ally.Position, crate.At) <= crate.Radius + PlayerRadius)
                            Keep(ally, "crate", 20, () => new[] { new Modifier(StatType.AttackSpeed, ModifierKind.Increased, (int)CrateShare) });
            }
            foreach (var turret in _turrets.ToList())
            {
                var owner = FindPlayer(turret.Owner);
                if (owner == null)
                {
                    _turrets.Remove(turret);
                    continue;
                }
                turret.Supplied = _crates.Any(c => c.Owner == turret.Owner && Vec2.Distance(c.At, turret.At) <= c.Radius);
                if (!(turret.Supplied && turret.Counts) && --turret.Ticks <= 0)
                {
                    TurretGone(turret);
                    continue;
                }
                if (turret.Quick > 0) turret.Quick--;
                if (turret.Air > 0)
                {
                    turret.Air--;
                    continue;
                }
                if (turret.Next > 0 && --turret.Next > 0) continue;
                // With nobody to shoot at it looks again in a moment.
                if (!(TurretTarget(owner, turret) is Vec2 target))
                {
                    turret.Next = 4;
                    turret.Fed = false;
                    continue;
                }
                turret.AimAt = target;
                turret.Fed = turret.Counts && IsArtillery(owner) && owner.MechanicValue > 0;
                if (turret.Fed) owner.MechanicValue--;
                FireTurret(owner, turret, target);
                turret.Next = Math.Max(2, Ticks(TurretSeconds(turret.Kind) * (turret.Fed ? FedPace : 1) * (turret.Supplied ? CratePace : 1) * (turret.Quick > 0 ? QuickPace : 1)));
            }
            foreach (var bunker in _bunkers.ToList())
            {
                var owner = FindPlayer(bunker.Owner);
                if (owner == null || --bunker.Ticks <= 0 || bunker.Turret != null && !_turrets.Contains(bunker.Turret))
                {
                    _bunkers.Remove(bunker);
                    continue;
                }
                if (bunker.Turret != null) bunker.At = bunker.Turret.At;
                if (--bunker.Beat > 0) continue;
                bunker.Beat = Ticks(BunkerBeat);
                if (!owner.Forked(bunker.Skill, SkillForkRules.ShockBunker)) continue;
                float damage = RollShare(owner, bunker.Skill, BunkerShock * BunkerBeat, out bool critical);
                HitArea(owner, bunker.At, bunker.Radius, damage, critical, bunker.Slot + 1, owner.ContextFor(bunker.Skill), knockback: false);
            }
            foreach (var mission in _missions.ToList())
            {
                var owner = FindPlayer(mission.Owner);
                if (owner == null || ++mission.Age >= mission.Span)
                {
                    _missions.Remove(mission);
                    continue;
                }
                int first = Ticks(MissionDelay - MissionFlight), over = mission.Span - Ticks(MissionDelay);
                while (mission.Sent < mission.Count && mission.Age >= first + over * mission.Sent / mission.Count) SendShell(owner, mission);
            }
            foreach (var shell in _shells.ToList())
            {
                if (--shell.Ticks > 0) continue;
                _shells.Remove(shell);
                if (FindPlayer(shell.Owner) is Player owner) ShellLands(owner, shell);
            }
        }

        // Every other shell of a call for fire comes down on somebody there.
        void SendShell(Player owner, FireMission mission)
        {
            var bodies = mission.Sent % 2 == 0 ? PreyNear(owner, mission.At, mission.Radius) : null;
            float angle = _random.NextFloat() * 2 * MathF.PI, away = MathF.Sqrt(_random.NextFloat()) * mission.Radius * 0.8f;
            var at = bodies?.Count > 0 ? bodies[_random.Next(bodies.Count)].At : mission.At + new Vec2(MathF.Cos(angle), MathF.Sin(angle)) * away;
            mission.Sent++;
            float damage = RollSkill(owner, mission.Skill, out bool critical);
            Lob(owner, mission.Skill, mission.Slot, ShellKind.Mission, at + new Vec2(-2.5f, 9), at, MissionShell, damage, critical, Ticks(MissionFlight));
        }

        void ShellLands(Player owner, FallingShell shell)
        {
            var skill = shell.Skill;
            var tags = owner.ContextFor(skill);
            _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: shell.Slot, critical: shell.Kind == ShellKind.Cluster, position: shell.At));
            bool stuns = shell.Kind == ShellKind.Landing && owner.Forked(skill, SkillForkRules.HeavyLanding);
            var struck = stuns ? BodiesNear(shell.At, shell.Radius) : null;
            HitArea(owner, shell.At, shell.Radius, shell.Damage, shell.Critical, shell.Slot + 1, tags);
            if (stuns)
                foreach (var body in struck) Bind(body.Enemy, HeavyStunSeconds);
            if (shell.Kind == ShellKind.Mortar) LeaveZone(owner, skill, shell.Slot + 1, shell.At, shell.Damage, shell.Critical, tags);
        }

        // A blessing kept up while its cause lasts: made once, then only its time renewed.
        void Keep(Player player, string key, int ticks, Func<IEnumerable<Modifier>> modifiers, float boost = 1)
        {
            var grace = player.Graces.FirstOrDefault(g => g.Key == key);
            if (grace != null) grace.TicksLeft = Math.Max(grace.TicksLeft, ticks);
            else Bless(player, key, modifiers(), ticks, boost);
        }
    }
}
