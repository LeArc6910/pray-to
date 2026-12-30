using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // An alchemist's moment (World.Alchemist.cs): the host's alone, never saved.
    public sealed class AlchemistState
    {
        // The last two flasks thrown (World.FlaskKind + 1, 0 none): what 병 흘리기 spills.
        internal int Last;
        internal int Before;

        internal void Threw(int kind)
        {
            if (Last == kind + 1) return;
            Before = Last;
            Last = kind + 1;
        }
    }

    // The alchemist (Docs/ClassW3/alchemist.md): thrown flasks leave pools on the ground, each with its own good for allies
    // (or acid for foes), which stays on whoever steps out for a while. Two kinds over the same body also mix (조합): each
    // pair does one thing more. Only the host's simulation runs it.
    public sealed partial class World
    {
        public const string AlchemistId = "alchemist";
        public const float FlaskFlight = 0.35f;
        public const float PoolBeat = 0.5f;
        public const float LingerSeconds = 3;
        // An aim this near the player is a spot of its own (FlaskSpot).
        public const float OwnFeet = 0.95f;
        public const float ConcentratedLinger = 5;
        public const float ConcentratedWide = 1.15f;
        public const float ConcentratedMix = 1.5f;
        public const float AcidCut = 0.2f;
        public const float StrongAcidCut = 0.35f;
        public const float LingerHeal = 0.5f;
        public const float FirstSipHeal = 0.06f;
        public const float GuardLess = 0.12f;
        public const float ThickLess = 0.16f;
        public const float ThickShield = 1.6f;
        public const float GuardShieldSeconds = 6;
        // The pools of 병 흘리기 and 산성 시약.
        public const float SmallPool = 1.5f;
        public const float SmallPoolSeconds = 4;
        // One alchemist's pools of a kind at once (the oldest dries up), and how much longer one pool can be made to last in all.
        public const int PoolsOfAKind = 2;
        public const float MostAddedSeconds = 6;
        // Two pools count as laid over each other from this share of their reach.
        public const float MixReach = 0.8f;
        public const float MixBurstRadius = 2;
        public const float MixBurstDamage = 60;
        public const float MixBurstHeal = 0.03f;
        public const int MixDamage = 6;
        public const int MixMana = 4;
        public const float MixShield = 0.05f;
        public const int MixCrit = 8;
        public const int MixArmor = 15;
        public const float MixAcid = 0.4f;
        public const float MixTaken = 0.08f;
        public const float MixSlowBeat = 2;
        public const float VialPerPool = 0.15f;
        public const float VialLonger = 2;
        public const float ReactionShare = 0.45f;
        public const float AidInPool = 1.5f;
        public const float AntidoteSeconds = 3;
        public const float SharedReach = 3;
        public const float CatalystSeconds = 4;
        public const float CatalystBeats = 3;
        public const float BoilWide = 1.3f;
        public const float BounceHeal = 0.08f;
        public const float BounceSeconds = 0.2f;

        public enum FlaskKind : byte
        {
            Acid,
            Heal,
            Power,
            Haste,
            Guard,
            // 대연성 장판: all five at once.
            Grand,
        }

        const int FlaskKinds = 5;
        const int AllKinds = (1 << FlaskKinds) - 1;

        internal sealed class FlaskPool
        {
            internal int Id;
            internal int Owner;
            internal int Slot;
            // The skill whose numbers it goes by, which 병 흘리기 only borrows.
            internal SkillDefinition Skill;
            internal FlaskKind Kind;
            internal Vec2 At;
            internal float Radius;
            internal int Ticks;
            internal int Span;
            internal int Added;
            internal bool Small;
            internal bool Boiled;
            internal bool Mixing;
            // Who has had the first of it, and the pools it has mixed with.
            internal readonly HashSet<int> Met = new HashSet<int>();
            internal readonly HashSet<int> Mixed = new HashSet<int>();

            internal int Bits => Kind == FlaskKind.Grand ? AllKinds : 1 << (int)Kind;
            internal bool Has(FlaskKind kind) => (Bits & 1 << (int)kind) != 0;
        }

        sealed class ThrownFlask
        {
            internal int Owner;
            internal int Ticks;
            internal Action<Player> Lands;
        }

        // 튕기는 약병 on its way: who it has been to, and how many it still goes to.
        sealed class BouncingVial
        {
            internal int Owner;
            internal int Slot;
            internal SkillDefinition Skill;
            internal Vec2 At;
            internal int Next;
            internal int Left;
            internal int Wait;
            internal readonly List<int> Been = new List<int>();
        }

        readonly List<FlaskPool> _pools = new List<FlaskPool>();
        readonly List<ThrownFlask> _flasks = new List<ThrownFlask>();
        readonly List<BouncingVial> _vials = new List<BouncingVial>();
        readonly Dictionary<int, (int Ticks, float Share)> _acids = new Dictionary<int, (int, float)>();
        readonly Dictionary<int, (int Ticks, int From, float Share, long Last)> _soaks = new Dictionary<int, (int, int, float, long)>();

        public int PoolCount => _pools.Count;
        public IEnumerable<(FlaskKind Kind, Vec2 At, float Radius)> PoolSpots => _pools.Select(p => (p.Kind, p.At, p.Radius));
        internal IReadOnlyList<FlaskPool> Pools => _pools;

        static bool IsAlchemist(Player player) => player?.Mechanic?.Id == ClassMechanics.Mixing;

        bool CanUseAlchemist(Player player, SkillDefinition skill) => skill.Rule != SkillRuleNames.Catalyst || _pools.Any(p => p.Owner == player.Id);

        // 산성 병: armor for anyone's blows.
        internal float AcidArmor(int id, float armor) => _acids.Count > 0 && _acids.TryGetValue(id, out var acid) ? armor * (1 - acid.Share) : armor;

        static float Linger(Player player) => KnowsPassive(player, SkillRuleNames.Concentration) ? ConcentratedLinger : LingerSeconds;
        static float MixMore(Player player) => KnowsPassive(player, SkillRuleNames.Concentration) ? ConcentratedMix : 1;

        static FlaskKind? PoolOf(string rule) => rule switch
        {
            SkillRuleNames.AcidFlask => FlaskKind.Acid,
            SkillRuleNames.HealingFlask => FlaskKind.Heal,
            SkillRuleNames.PowerFlask => FlaskKind.Power,
            SkillRuleNames.HasteFlask => FlaskKind.Haste,
            SkillRuleNames.GuardFlask => FlaskKind.Guard,
            SkillRuleNames.GrandTransmutation => FlaskKind.Grand,
            _ => null,
        };

        // The alchemist's flask of a kind, learned or not: whose numbers a borrowed pool goes by.
        static SkillDefinition FlaskSkill(Player player, FlaskKind kind, SkillDefinition instead) =>
            ClassRules.AllSkillsFor(player.Classes).FirstOrDefault(s => PoolOf(s.Rule) == kind) ?? instead;

        // Where a flask lands. Aimed right by the player it stays there, so one can throw at one's own feet; an aim one
        // long is only a way (the phone's stick), and goes ahead as every other skill's does. Not aimed at all (a tap on
        // a phone, or used by itself) a boon goes to the player's own feet and the rest ahead.
        Vec2 FlaskSpot(Player player, Vec2 aim, float reach, bool boon)
        {
            if (!aim.IsFinite || aim.Length > OwnFeet || aim.Length < 0.01f && !boon) return GroundSpot(player, aim, reach);
            var spot = player.Position + aim;
            return Collision.Overlaps(Map, spot, 0.2f) || !ClearLine(player.Position, spot, ThinLine) ? player.Position : spot;
        }

        // What an alchemist's skill does (Perform calls it); false for one of another class.
        bool PerformAlchemist(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            if (PoolOf(skill.Rule) is FlaskKind kind)
            {
                var at = FlaskSpot(player, aim, skill.Range, kind != FlaskKind.Acid && kind != FlaskKind.Grand);
                if (kind != FlaskKind.Grand) player.Alchemist.Threw((int)kind);
                Throw(player, at, (byte)kind, FlaskFlight, owner =>
                {
                    _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: slot, position: at));
                    LayPool(owner, skill, slot, kind, at, owner.RadiusOf(skill), owner.DurationFor(skill), false);
                });
                return true;
            }
            switch (skill.Rule)
            {
                case SkillRuleNames.BlastVial:
                {
                    var at = FlaskSpot(player, aim, skill.Range, false);
                    Throw(player, at, 6, FlaskFlight, owner => BlastVial(owner, skill, slot, at));
                    return true;
                }
                case SkillRuleNames.SpillStep:
                {
                    var start = player.Position;
                    Dash(player, skill, slot);
                    var state = player.Alchemist;
                    Spill(player, skill, slot, state.Last > 0 ? (FlaskKind)(state.Last - 1) : FlaskKind.Acid, start);
                    if (player.Forked(skill, SkillForkRules.DoubleSpill))
                        Spill(player, skill, slot, state.Before > 0 ? (FlaskKind)(state.Before - 1) : state.Last > 0 ? (FlaskKind)(state.Last - 1) : FlaskKind.Acid, player.Position);
                    return true;
                }
                case SkillRuleNames.FirstAid:
                {
                    var target = AllyNear(player, aim, skill.Range);
                    // Nobody needs it more than its thrower.
                    if (target != player && target.Health >= target.Stats.MaxHealth && player.Health < player.Stats.MaxHealth) target = player;
                    int id = target.Id;
                    Throw(player, target.Position, 7, 0.2f, owner => FirstAid(owner, skill, slot, FindPlayer(id)));
                    return true;
                }
                case SkillRuleNames.Catalyst: Catalyst(player, skill, slot, aim); return true;
                case SkillRuleNames.BouncingVial:
                {
                    var spot = AimedSpot(player, aim, skill.Range);
                    var vial = new BouncingVial { Owner = player.Id, Slot = slot, Skill = skill, At = player.Position, Left = player.CountOf(skill) };
                    if (FlyOn(player, vial, spot, player.Position, skill.Range)) _vials.Add(vial);
                    return true;
                }
                case SkillRuleNames.SagesElixir: SagesElixir(player, skill, slot); return true;
                default: return false;
            }
        }

        void Throw(Player player, Vec2 at, byte look, float seconds, Action<Player> lands)
        {
            int ticks = Ticks(seconds);
            Pass(ShownKind.Flask, player.Id, player.Position, at, ticks: ticks, value: look);
            _flasks.Add(new ThrownFlask { Owner = player.Id, Ticks = ticks, Lands = lands });
        }

        FlaskPool LayPool(Player owner, SkillDefinition skill, int slot, FlaskKind kind, Vec2 at, float radius, int ticks, bool small)
        {
            var same = _pools.Where(p => p.Owner == owner.Id && p.Kind == kind).OrderBy(p => p.Id).ToList();
            for (int i = 0; i <= same.Count - PoolsOfAKind; i++) _pools.Remove(same[i]);
            var pool = new FlaskPool
            {
                Id = _nextId++, Owner = owner.Id, Slot = slot, Skill = skill, Kind = kind, At = at, Ticks = ticks, Span = ticks, Small = small,
                Radius = radius * (KnowsPassive(owner, SkillRuleNames.Concentration) ? ConcentratedWide : 1),
            };
            _pools.Add(pool);
            return pool;
        }

        void Spill(Player owner, SkillDefinition skill, int slot, FlaskKind kind, Vec2 at) =>
            LayPool(owner, FlaskSkill(owner, kind, skill), slot, kind, at, owner.RadiusOf(skill) > 0 ? owner.RadiusOf(skill) : SmallPool, owner.DurationFor(skill), true);

        void BlastVial(Player owner, SkillDefinition skill, int slot, Vec2 at)
        {
            float radius = owner.RadiusOf(skill);
            var touched = _pools.Where(p => p.Owner == owner.Id && Vec2.Distance(p.At, at) <= p.Radius + radius).ToList();
            float damage = RollSkill(owner, skill, out bool critical) * (1 + VialPerPool * touched.Select(p => p.Kind).Distinct().Count());
            var tags = owner.ContextFor(skill);
            _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: slot, position: at));
            HitArea(owner, at, radius, damage, critical, slot + 1, tags);
            // One body is caught by the reaction once, however many of the pools it stands in.
            var caught = new HashSet<int>();
            foreach (var pool in touched)
            {
                Lengthen(pool, Ticks(VialLonger));
                if (!owner.Forked(skill, SkillForkRules.ChainReaction)) continue;
                _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: slot, critical: true, position: pool.At));
                HitArea(owner, pool.At, pool.Radius, damage * ReactionShare, critical, slot + 1, tags, caught);
            }
            if (owner.Forked(skill, SkillForkRules.AcidVial))
                LayPool(owner, FlaskSkill(owner, FlaskKind.Acid, skill), slot, FlaskKind.Acid, at, SmallPool, Ticks(SmallPoolSeconds), true);
        }

        // Longer, but only by so much over the pool's whole life.
        static void Lengthen(FlaskPool pool, int ticks)
        {
            ticks = Math.Min(ticks, Ticks(MostAddedSeconds) - pool.Added);
            pool.Added += ticks;
            pool.Ticks += ticks;
        }

        void FirstAid(Player owner, SkillDefinition skill, int slot, Player target)
        {
            if (target == null || target.IsDead) return;
            _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: slot, position: target.Position));
            bool pooled = _pools.Any(p => p.Owner == owner.Id && Vec2.Distance(p.At, target.Position) <= p.Radius + PlayerRadius);
            float share = SupportShare(owner, skill) * (pooled ? AidInPool : 1);
            void Drink(Player ally, float part)
            {
                PriestHeal(owner, ally, share * part);
                Cleanse(ally.Afflictions);
                if (owner.Forked(skill, SkillForkRules.Antidote)) ally.ImmuneTicks = Math.Max(ally.ImmuneTicks, Ticks(AntidoteSeconds));
            }
            Drink(target, 1);
            if (!owner.Forked(skill, SkillForkRules.SharedDose)) return;
            foreach (var ally in _players)
                if (ally != target && !ally.IsDead && Vec2.Distance(ally.Position, target.Position) <= SharedReach + PlayerRadius) Drink(ally, 0.5f);
        }

        void Catalyst(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            var spot = player.Forked(skill, SkillForkRules.GatherPools) ? GroundSpot(player, aim, skill.Range) : default;
            var burnt = new HashSet<int>();
            foreach (var pool in _pools.Where(p => p.Owner == player.Id && Vec2.Distance(p.At, player.Position) <= skill.Range + p.Radius).ToList())
            {
                Lengthen(pool, Ticks(CatalystSeconds));
                if (player.Forked(skill, SkillForkRules.GatherPools))
                {
                    if (Vec2.Distance(pool.At, spot) > 0.1f) Pass(ShownKind.Flask, player.Id, pool.At, spot, ticks: Ticks(0.25f), value: (byte)pool.Kind);
                    pool.At = spot;
                }
                if (player.Forked(skill, SkillForkRules.Boiling) && !pool.Boiled)
                {
                    pool.Boiled = true;
                    pool.Radius *= BoilWide;
                }
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: pool.At));
                if (pool.Has(FlaskKind.Heal))
                    foreach (var ally in In(pool)) PriestHeal(player, ally, PoolHeal(player, pool) * CatalystBeats);
                if (pool.Has(FlaskKind.Acid)) Corrode(player, pool, CatalystBeats, burnt);
            }
        }

        // The bottle goes to the one nearest a spot, friend or foe, that it has not been to; with nobody new left it goes
        // round again, but never to the same one twice running. False when there is nobody.
        bool FlyOn(Player owner, BouncingVial vial, Vec2 spot, Vec2 from, float reach)
        {
            var near = PreyNear(owner, from, reach).Select(b => (b.Id, b.At)).ToList();
            foreach (var ally in _players)
                if (!ally.IsDead && Vec2.Distance(ally.Position, from) <= reach + PlayerRadius) near.Add((ally.Id, ally.Position));
            int last = vial.Been.Count > 0 ? vial.Been[vial.Been.Count - 1] : 0;
            near.RemoveAll(n => n.Id == last);
            if (near.Count == 0) return false;
            if (near.All(n => vial.Been.Contains(n.Id))) vial.Been.Clear();
            var next = near.Where(n => !vial.Been.Contains(n.Id)).OrderBy(n => Vec2.Distance(n.At, spot)).ThenBy(n => n.Id).First();
            vial.Next = next.Id;
            vial.Wait = Ticks(BounceSeconds);
            Pass(ShownKind.Flask, owner.Id, vial.At, next.At, ticks: vial.Wait, value: 8);
            return true;
        }

        void VialStrikes(Player owner, BouncingVial vial)
        {
            var skill = vial.Skill;
            bool mixed = owner.Forked(skill, SkillForkRules.MixedVial);
            vial.Been.Add(vial.Next);
            vial.Left--;
            if (FindPlayer(vial.Next) is Player ally)
            {
                vial.At = ally.Position;
                if (ally.IsDead) return;
                _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: vial.Slot, critical: true, position: vial.At));
                PriestHeal(owner, ally, BounceHeal * SkillRules.DamageScale(owner.PowerOf(skill)));
                if (mixed) Drench(owner, ally, FlaskKind.Power, FlaskSkill(owner, FlaskKind.Power, null), Ticks(LingerSeconds), vial.Slot, false);
                return;
            }
            var enemy = FindEnemy(vial.Next);
            var boss = enemy == null ? FindBoss(vial.Next) : null;
            if (enemy == null && boss == null) return;
            vial.At = enemy?.Position ?? boss.Meet(vial.At);
            _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: vial.Slot, position: vial.At));
            if (mixed) Acid(vial.Next, AcidCut, Ticks(LingerSeconds));
            float damage = RollSkill(owner, skill, out bool critical);
            var tags = owner.ContextFor(skill);
            if (enemy != null) HitEnemy(owner, enemy, damage, critical, vial.At, tags, vial.Slot + 1, knockback: false);
            else HitBoss(owner, boss, damage, critical, tags, vial.Slot + 1);
        }

        void SagesElixir(Player player, SkillDefinition skill, int slot)
        {
            float share = SupportShare(player, skill);
            int ticks = player.DurationFor(skill);
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
            foreach (var ally in AlliesAround(player, player.Position, player.RadiusOf(skill)))
            {
                PriestHeal(player, ally, share);
                Cleanse(ally.Afflictions);
                ally.GuardTicks = Math.Max(ally.GuardTicks, skill.GuardTicks);
                foreach (var kind in new[] { FlaskKind.Power, FlaskKind.Haste, FlaskKind.Guard }) Drench(player, ally, kind, FlaskSkill(player, kind, null), ticks, slot, true);
            }
        }

        static IEnumerable<Modifier> FlaskModifiers(Player owner, SkillDefinition flask) =>
            flask.Modifiers.Concat(owner.ForkOf(flask)?.Modifiers ?? Array.Empty<Modifier>());

        // What a kind of pool puts on an ally for so long. first: its first drop (수호's shield).
        void Drench(Player owner, Player ally, FlaskKind kind, SkillDefinition flask, int ticks, int slot, bool first)
        {
            if (flask == null) return;
            switch (kind)
            {
                case FlaskKind.Power: Keep(ally, "flask_power", ticks, () => FlaskModifiers(owner, flask)); break;
                case FlaskKind.Haste: Keep(ally, "flask_haste", ticks, () => FlaskModifiers(owner, flask)); break;
                case FlaskKind.Guard:
                {
                    bool thick = owner.Forked(flask, SkillForkRules.ThickGuard);
                    Keep(ally, "flask_guard", ticks, () => FlaskModifiers(owner, flask));
                    Lessen(ally, thick ? ThickLess : GuardLess, ticks);
                    if (first) GiveShield(owner, ally, ally.Stats.MaxHealth * SupportShare(owner, flask) * (thick ? ThickShield : 1), Ticks(GuardShieldSeconds), 0, slot);
                    break;
                }
            }
        }

        void Acid(int id, float share, int ticks) =>
            _acids[id] = _acids.TryGetValue(id, out var old) ? (Math.Max(old.Ticks, ticks), Math.Max(old.Share, share)) : (ticks, share);

        List<Player> In(FlaskPool pool) =>
            _players.Where(p => !p.IsDead && Vec2.Distance(p.Position, pool.At) <= pool.Radius + PlayerRadius).ToList();

        // A healing pool's share for one beat.
        float PoolHeal(Player owner, FlaskPool pool)
        {
            var flask = pool.Kind == FlaskKind.Heal ? pool.Skill : FlaskSkill(owner, FlaskKind.Heal, null);
            return flask == null ? 0 : SupportShare(owner, flask) * PoolBeat;
        }

        // An acid pool's blow for so many beats at once, on everything in it. burnt: whom another acid pool has had this
        // beat (two of a kind do no more than one; a 대연성's own stands apart).
        void Corrode(Player owner, FlaskPool pool, float beats, HashSet<int> burnt)
        {
            float damage = RollSkill(owner, pool.Skill, out bool critical) * PoolBeat * beats;
            var acid = pool.Kind == FlaskKind.Acid ? pool.Skill : FlaskSkill(owner, FlaskKind.Acid, null);
            float cut = acid != null && owner.Forked(acid, SkillForkRules.StrongAcid) ? StrongAcidCut : AcidCut;
            bool sticky = acid != null && owner.Forked(acid, SkillForkRules.StickyAcid);
            var tags = owner.ContextFor(pool.Skill);
            foreach (var body in BodiesNear(pool.At, pool.Radius))
            {
                if (pool.Kind == FlaskKind.Acid && !burnt.Add(body.Id)) continue;
                Acid(body.Id, cut, Ticks(Linger(owner)));
                int bits = BitsAt(owner, body.At, body.Enemy?.Definition.Radius ?? body.Boss.Definition.Radius);
                float grown = damage * (Both(bits, FlaskKind.Acid, FlaskKind.Power) ? 1 + MixAcid * MixMore(owner) : 1);
                if (sticky || Both(bits, FlaskKind.Acid, FlaskKind.Heal)) Hobble(body.Id, Ticks(PoolBeat) + 5);
                if (Both(bits, FlaskKind.Acid, FlaskKind.Guard)) TakeMore(body.Id, Ticks(1), MixTaken * MixMore(owner));
                if (body.Enemy != null) HitEnemy(owner, body.Enemy, grown, critical, pool.At, tags, pool.Slot + 1, knockback: false);
                else HitBoss(owner, body.Boss, grown, critical, tags, pool.Slot + 1);
            }
        }

        // Which kinds of the owner's pools lie over a body.
        int BitsAt(Player owner, Vec2 at, float body)
        {
            int bits = 0;
            foreach (var pool in _pools)
                if (pool.Owner == owner.Id && Vec2.Distance(pool.At, at) <= pool.Radius + body) bits |= pool.Bits;
            return bits;
        }

        static bool Both(int bits, FlaskKind a, FlaskKind b) => (bits & 1 << (int)a) != 0 && (bits & 1 << (int)b) != 0;

        // 조합 on an ally standing in two kinds or more.
        void MixOn(Player owner, Player ally, int bits)
        {
            float more = MixMore(owner);
            int ticks = Ticks(PoolBeat) + 5;
            Modifier Up(StatType stat, ModifierKind kind, int value) => new Modifier(stat, kind, value);
            if (Both(bits, FlaskKind.Heal, FlaskKind.Power)) Keep(ally, "mix_damage", ticks, () => new[] { Up(StatType.Damage, ModifierKind.Increased, MixDamage) }, more);
            if (Both(bits, FlaskKind.Heal, FlaskKind.Haste)) Keep(ally, "mix_mana", ticks, () => new[] { Up(StatType.ManaRegen, ModifierKind.Flat, MixMana) }, more);
            if (Both(bits, FlaskKind.Power, FlaskKind.Haste)) Keep(ally, "mix_crit", ticks, () => new[] { Up(StatType.CritChance, ModifierKind.Flat, MixCrit) }, more);
            if (Both(bits, FlaskKind.Power, FlaskKind.Guard)) Keep(ally, "mix_armor", ticks, () => new[] { Up(StatType.Armor, ModifierKind.Increased, MixArmor) }, more);
            if (Both(bits, FlaskKind.Haste, FlaskKind.Guard) && Tick % Ticks(1) < Ticks(PoolBeat)) Cleanse(ally.Afflictions);
            if (Both(bits, FlaskKind.Heal, FlaskKind.Guard) && Tick % Ticks(MixSlowBeat) < Ticks(PoolBeat))
                GiveShield(owner, ally, ally.Stats.MaxHealth * MixShield * more, Ticks(MixSlowBeat + 0.5f), 0, -1);
        }

        // The owner's pools laid over each other: a new pair bursts once where they meet. How many pairs of kinds there are.
        // A flask thrown onto many pools at once bursts at each, but hurts one body and mends one ally only once.
        int Mix(Player owner, List<FlaskPool> mine)
        {
            var pairs = new HashSet<int>();
            HashSet<int> caught = null, mended = null;
            foreach (var pool in mine) pool.Mixing = false;
            bool cued = false;
            for (int i = 0; i < mine.Count; i++)
            {
                if (mine[i].Kind == FlaskKind.Grand) return ClassMechanics.MixingMax;
                for (int j = i + 1; j < mine.Count; j++)
                {
                    FlaskPool a = mine[i], b = mine[j];
                    if (a.Kind == b.Kind || b.Kind == FlaskKind.Grand || Vec2.Distance(a.At, b.At) > (a.Radius + b.Radius) * MixReach) continue;
                    int first = Math.Min((int)a.Kind, (int)b.Kind), second = Math.Max((int)a.Kind, (int)b.Kind);
                    pairs.Add(first * 8 + second);
                    a.Mixing = b.Mixing = true;
                    if (!a.Mixed.Add(b.Id)) continue;
                    if (!cued && KnownRule(owner, SkillRuleNames.Concentration) is SkillDefinition concentration) CuePassive(owner, concentration);
                    cued = true;
                    var at = (a.At + b.At) * 0.5f;
                    Pass(ShownKind.Mixed, owner.Id, at, radius: MixBurstRadius, ticks: Ticks(MixedSeconds), value: (byte)(first * 8 + second));
                    float damage = RollShare(owner, b.Skill, MixBurstDamage, out bool critical) * MixMore(owner);
                    HitArea(owner, at, MixBurstRadius, damage, critical, b.Slot + 1, owner.ContextFor(b.Skill), caught ??= new HashSet<int>(), knockback: false);
                    mended ??= new HashSet<int>();
                    foreach (var ally in _players)
                        if (!ally.IsDead && !mended.Contains(ally.Id) && Vec2.Distance(ally.Position, at) <= MixBurstRadius + PlayerRadius)
                        {
                            mended.Add(ally.Id);
                            PriestHeal(owner, ally, MixBurstHeal * MixMore(owner));
                        }
                }
            }
            return Math.Min(ClassMechanics.MixingMax, pairs.Count);
        }

        void PoolsBeat(Player owner, List<FlaskPool> mine)
        {
            int linger = Ticks(Linger(owner));
            var burnt = new HashSet<int>();
            foreach (var pool in mine)
            {
                if (pool.Has(FlaskKind.Acid)) Corrode(owner, pool, 1, burnt);
                foreach (var ally in In(pool))
                {
                    bool first = pool.Met.Add(ally.Id);
                    if (pool.Has(FlaskKind.Heal) && !(_soaks.TryGetValue(ally.Id, out var soak) && Tick - soak.Last < Ticks(PoolBeat)))
                    {
                        float share = PoolHeal(owner, pool);
                        _soaks[ally.Id] = (linger, owner.Id, share, Tick);
                        var flask = FlaskSkill(owner, FlaskKind.Heal, pool.Skill);
                        PriestHeal(owner, ally, share + (first && owner.Forked(flask, SkillForkRules.FirstSip) ? FirstSipHeal : 0));
                    }
                    foreach (var kind in new[] { FlaskKind.Power, FlaskKind.Haste, FlaskKind.Guard })
                        if (pool.Has(kind)) Drench(owner, ally, kind, pool.Kind == kind ? pool.Skill : FlaskSkill(owner, kind, null), linger, pool.Slot, first);
                }
            }
            foreach (var ally in _players)
                if (!ally.IsDead && BitsAt(owner, ally.Position, PlayerRadius) is int bits && (bits & (bits - 1)) != 0) MixOn(owner, ally, bits);
            // 산성 + 신속 bursts under every foe in both.
            if (Tick % Ticks(MixSlowBeat) >= Ticks(PoolBeat)) return;
            burnt.Clear();
            foreach (var pool in mine.Where(p => p.Has(FlaskKind.Acid)))
            {
                var mixed = BodiesNear(pool.At, pool.Radius).Where(b => !burnt.Contains(b.Id) && Both(BitsAt(owner, b.At, b.Enemy?.Definition.Radius ?? b.Boss.Definition.Radius), FlaskKind.Acid, FlaskKind.Haste)).ToList();
                if (mixed.Count == 0) continue;
                burnt.UnionWith(mixed.Select(b => b.Id));
                float damage = RollShare(owner, pool.Skill, MixBurstDamage, out bool critical) * MixMore(owner);
                var tags = owner.ContextFor(pool.Skill);
                Pass(ShownKind.Mixed, owner.Id, mixed[0].At, radius: 1, ticks: Ticks(MixedSeconds), value: (byte)((int)FlaskKind.Acid * 8 + (int)FlaskKind.Haste));
                foreach (var body in mixed)
                    if (body.Enemy != null) HitEnemy(owner, body.Enemy, damage, critical, pool.At, tags, pool.Slot + 1, knockback: false);
                    else HitBoss(owner, body.Boss, damage, critical, tags, pool.Slot + 1);
            }
        }

        // Once a tick: the flasks in the air, the pools and what lingers of them.
        void UpdateAlchemist()
        {
            foreach (var flask in _flasks.ToList())
            {
                if (--flask.Ticks > 0) continue;
                _flasks.Remove(flask);
                if (FindPlayer(flask.Owner) is Player owner) flask.Lands(owner);
            }
            foreach (var vial in _vials.ToList())
            {
                var owner = FindPlayer(vial.Owner);
                if (owner != null && --vial.Wait > 0) continue;
                if (owner != null) VialStrikes(owner, vial);
                if (owner == null || vial.Left <= 0 || !FlyOn(owner, vial, vial.At, vial.At, vial.Skill.Radius)) _vials.Remove(vial);
            }
            foreach (var pool in _pools.ToList())
                if (--pool.Ticks <= 0 || FindPlayer(pool.Owner) == null) _pools.Remove(pool);
            bool beat = Tick % Ticks(PoolBeat) == 0;
            foreach (var player in _players)
            {
                var mine = _pools.Count > 0 ? _pools.Where(p => p.Owner == player.Id).ToList() : null;
                int mixes = mine?.Count > 0 ? Mix(player, mine) : 0;
                if (IsAlchemist(player)) player.MechanicValue = mixes;
                if (beat && mine?.Count > 0) PoolsBeat(player, mine);
            }
            if (_acids.Count > 0)
                foreach (int id in _acids.Keys.ToList())
                {
                    var acid = _acids[id];
                    if (--acid.Ticks <= 0 || AfflictionsOf(id) == null) _acids.Remove(id);
                    else _acids[id] = acid;
                }
            if (_soaks.Count == 0) return;
            foreach (int id in _soaks.Keys.ToList())
            {
                var soak = _soaks[id];
                var ally = FindPlayer(id);
                if (--soak.Ticks <= 0 || ally == null || ally.IsDead || !(FindPlayer(soak.From) is Player from))
                {
                    _soaks.Remove(id);
                    continue;
                }
                _soaks[id] = soak;
                long since = Tick - soak.Last;
                if (since > 0 && since % Ticks(PoolBeat) == 0) PriestHeal(from, ally, soak.Share * LingerHeal);
            }
        }
    }
}
