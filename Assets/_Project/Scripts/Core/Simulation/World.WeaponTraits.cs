using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // What a trait event says happened (SimEventType.Trait, World.TraitAmount): the first sign, the blow itself, or a
    // mark left on a target.
    public enum TraitPhase : byte
    {
        Start,
        Strike,
        Mark,
    }

    // A player's boss weapon trait as it stands (World.WeaponTraits.cs): only what the weapon in hand asks for is used,
    // and a swap clears it.
    sealed class TraitState
    {
        public GearEffectKind Kind;
        public int Hits, Attacks, Last, Stack;
        public long LastHit = -1000, Ready, RestSince, StillSince;
        public float Gathered, Walked;
        public bool Rolled, Struck;
        public Vec2 At;
        public readonly Dictionary<int, long> Seeds = new Dictionary<int, long>();
        public readonly List<Vec2> Feathers = new List<Vec2>();
    }

    // Something a trait set going that lands over the next ticks, wherever its player goes meanwhile.
    sealed class TraitBlow
    {
        public GearEffectKind Kind;
        public int Player, Target, Cause, Beats;
        public long At, Every = 1;
        public Vec2 Position, Direction;
        public float Radius, Damage, Length, Gone;
        public bool Critical, Back;
        public SkillTag Tags;
        public HashSet<int> Hit = new HashSet<int>();
    }

    // The boss weapons' traits (Docs/WeaponTable.md 4절): each boss's weapons change the basic attack in that boss's own way.
    // A swung weapon's trait comes out ahead of its player, a shot's where the shot lands. Skills and weapon arts neither
    // set them off nor count for them. Their blows carry TraitCause and set nothing off themselves.
    public sealed partial class World
    {
        public const int TraitCause = 51;

        const float WaveSpeed = 13, WaveHalf = 0.8f;
        const float TideSpeed = 9, TideWidth = 1.5f, TideDrag = 3;
        const float SandSeconds = 1.2f;
        const int SandBites = 3;
        const float SeedSeconds = 5;
        const int PlagueHits = 5;
        const float LavaHeat = 4, LavaRest = 1;
        const int LavaBites = 5;
        const float GnawSeconds = 2.5f;
        const float AfterimageSeconds = 0.35f, TwinSeconds = 0.14f, StarSeconds = 0.7f, SoulFlight = 0.3f;
        const float StandSeconds = 0.5f;
        const float RatBite = 0.5f;
        const float BreathFill = 6, BreathWidth = 1, BreathSeconds = 0.12f;
        const int BreathBites = 4;
        const float DawnReach = 1.4f, DawnArc = 200, DawnRadius = 1.8f;
        const float HeadReach = 3.2f, HeadWidth = 0.5f, HeadSpread = 32;
        const float GatherReach = 1.4f;
        const int WorkerHits = 10;
        const float WorkerBeat = 0.5f, WorkerReach = 4;
        const int LoneEvery = 5;
        const float LoneSeconds = 0.35f, LoneRadius = 1.1f;

        readonly List<TraitBlow> _traitBlows = new List<TraitBlow>();

        // The trait of the weapon in hand, or null.
        // Only the weapon in hand's: the spare one's other effects count (PlayerStats.From), its trait does not.
        GearEffect? TraitOf(Player player) => NoTraits ? null : player.Equipment[ItemSlot.Weapon]?.Base.Trait;

        // The weapon's trait, or the one its core adds, with what it has gathered: each keeps its own. False without one.
        bool TraitIn(Player player, bool core, out GearEffect trait, out TraitState state)
        {
            var found = core ? NoTraits ? null : player.Stats.CoreTrait : TraitOf(player);
            state = core ? player.CoreTrait : player.Trait;
            if (found is GearEffect has)
            {
                trait = has;
                if (state == null || state.Kind != has.Kind)
                {
                    state = new TraitState { Kind = has.Kind, At = player.Position, RestSince = Tick, StillSince = Tick };
                    if (core) player.CoreTrait = state;
                    else player.Trait = state;
                }
                return true;
            }
            trait = default;
            if (core) player.CoreTrait = null;
            else player.Trait = null;
            return false;
        }

        // Weapons without their traits, to weigh what a trait is worth (CoreSandbox --traits).
        internal bool NoTraits { get; set; }

        // A trait event's Amount: the trait, the phase, and its size in quarter tiles.
        public static int TraitAmount(GearEffectKind kind, TraitPhase phase, float size) =>
            (int)(kind - GearEffect.FirstTrait) + (int)phase * 32 + Math.Min(255, (int)MathF.Round(size * 4)) * 128;
        public static GearEffectKind TraitKindOf(int amount) => GearEffect.FirstTrait + amount % 32;
        public static TraitPhase TraitPhaseOf(int amount) => (TraitPhase)(amount / 32 % 4);
        public static float TraitSizeOf(int amount) => amount / 128 / 4f;

        // target: whoever a mark sits on, so it can be drawn going with them.
        void TraitEvent(Player player, GearEffectKind kind, TraitPhase phase, Vec2 at, Vec2 direction, float size, int target = 0) =>
            _events.Add(new SimEvent(SimEventType.Trait, player.Id, target, amount: TraitAmount(kind, phase, size), direction: direction, position: at));

        static void ClearTrait(Player player) => player.Trait = player.CoreTrait = null;

        // A blow of the trait's: percent of the weapon's hit. timed: what comes by time rather than by blows, so a slow
        // weapon's heavy hit does not make it worth more than a quick one's.
        float TraitDamage(Player player, float percent, bool timed, out bool critical) =>
            RollDamage(player.Stats, out critical) * percent / 100f * (timed ? Pace(player) : 1);

        static float Pace(Player player) => Math.Max(0.1f, player.Stats.Kind?.Pace ?? 1);

        void Later(Player player, GearEffectKind kind, float seconds, Vec2 at, Vec2 direction, float radius, float damage, bool critical, int beats = 1, float every = 0,
            float length = 0, int target = 0)
        {
            _traitBlows.Add(new TraitBlow
            {
                Kind = kind, Player = player.Id, At = Tick + (seconds > 0 ? Ticks(seconds) : 0), Position = at, Direction = direction, Radius = radius, Damage = damage,
                Critical = critical, Tags = player.Stats.AttackTags, Beats = beats, Every = every > 0 ? Ticks(every) : 1, Length = length, Target = target,
            });
        }

        // How much more this basic hit deals for the trait: the vein eater's gnawing grows on one target.
        float TraitMore(Player player, int target)
        {
            float more = 1;
            for (int i = 0; i < 2; i++)
            {
                if (!TraitIn(player, i == 1, out var trait, out var state) || trait.Kind != GearEffectKind.TraitGnaw) continue;
                if (state.Last == target && Tick - state.LastHit <= Ticks(GnawSeconds)) more += trait.A / 100f * Math.Min(state.Stack, trait.B);
            }
            return more;
        }

        // Every tick, while alive: how far the player walked, and since when they stood still.
        void UpdateTrait(Player player)
        {
            for (int i = 0; i < 2; i++)
                if (TraitIn(player, i == 1, out var trait, out var state)) UpdateTrait(player, trait, state);
        }

        void UpdateTrait(Player player, GearEffect trait, TraitState state)
        {
            float moved = Vec2.Distance(state.At, player.Position);
            state.At = player.Position;
            if (moved > 1e-3f)
            {
                state.StillSince = Tick;
                // A step of more than a tile is no walk (a gate, a recall).
                if (moved < 1) state.Walked += moved;
            }
            if (player.Rolling) state.Rolled = true;
            // A moment's rest fills the heat.
            if (trait.Kind == GearEffectKind.TraitLava && Tick - state.RestSince >= Ticks(LavaRest)) state.Gathered = LavaHeat;
        }

        internal void TraitHurt(Player player)
        {
            for (int i = 0; i < 2; i++)
                if (TraitIn(player, i == 1, out var trait, out var state) && trait.Kind == GearEffectKind.TraitGrudge) state.Struck = true;
        }

        // A basic attack went out. origin and facing are the player's; hits come by TraitHits.
        void TraitAttack(Player player, bool finisher, bool shoot)
        {
            for (int i = 0; i < 2; i++)
                if (TraitIn(player, i == 1, out var trait, out var state)) TraitAttack(player, trait, state, finisher, shoot);
        }

        void TraitAttack(Player player, GearEffect trait, TraitState state, bool finisher, bool shoot)
        {
            state.Attacks++;
            state.RestSince = Tick + player.AttackRecovery;
            var facing = player.Facing;
            switch (trait.Kind)
            {
                case GearEffectKind.TraitLava:
                    state.Gathered = Math.Min(LavaHeat, state.Gathered + player.AttackRecovery * TickSeconds);
                    break;
                case GearEffectKind.TraitWave when finisher && !shoot:
                    Wave(player, trait, player.Position + facing * 0.6f, facing);
                    break;
                case GearEffectKind.TraitTide when finisher && !shoot:
                    Tide(player, trait, player.Position + facing * 0.6f, facing);
                    break;
                case GearEffectKind.TraitHeads when state.Rolled && !player.Rolling:
                    state.Rolled = false;
                    // A shot's heads leave with it: it is the attack that splits, not the place it lands.
                    float reach = shoot ? HeadReach + 2 : HeadReach;
                    var bitten = new HashSet<int>();
                    for (int i = -1; i <= 1; i++)
                    {
                        var way = Rotate(facing, i * HeadSpread * MathF.PI / 180);
                        var end = Reach(player.Position, way, reach);
                        TraitEvent(player, trait.Kind, TraitPhase.Strike, player.Position, way, Vec2.Distance(player.Position, end));
                        var from = player.Position;
                        // Each head bites one of its own; a lone target is bitten by all three.
                        var prey = TraitNearest(from, reach + 1, id => !bitten.Contains(id), at => Combat.DistanceToSegment(at, from, end) <= HeadWidth + 0.8f)
                            ?? TraitNearest(from, reach + 1, _ => true, at => Vec2.Dot((at - from).Normalized, facing) > 0.6f);
                        if (prey == null) continue;
                        bitten.Add(IdOf(prey));
                        TraitStrike(player, prey, TraitDamage(player, trait.A, true, out bool critical), critical, from, player.Stats.AttackTags);
                    }
                    break;
                case GearEffectKind.TraitFeather when finisher && !shoot:
                    RecallFeathers(player, trait, state);
                    break;
            }
        }

        // What one basic attack struck, in one go: where, and the targets with the damage each took before armor. again: a
        // shot that went through or came back strikes more, but what a trait does once an attack is not done again.
        void TraitHits(Player player, Vec2 at, Vec2 direction, bool shoot, bool finisher, List<(object Target, float Damage, bool Critical)> hits, bool again = false)
        {
            if (hits.Count == 0 || player.IsDead) return;
            if (!again) GearStruck(player);
            for (int i = 0; i < 2; i++)
                if (TraitIn(player, i == 1, out var trait, out var state)) TraitHits(player, trait, state, at, direction, shoot, finisher, hits, again);
        }

        void TraitHits(Player player, GearEffect trait, TraitState state, Vec2 at, Vec2 direction, bool shoot, bool finisher,
            List<(object Target, float Damage, bool Critical)> hits, bool again)
        {
            var first = hits[0];
            var place = shoot ? at : PlaceOf(first.Target);
            int id = IdOf(first.Target);
            bool critical;
            switch (trait.Kind)
            {
                case GearEffectKind.TraitWave when finisher && shoot && !again:
                    Wave(player, trait, at, direction);
                    break;
                case GearEffectKind.TraitTide when finisher && shoot && !again:
                    Tide(player, trait, at - direction * 0.5f, direction);
                    break;
                case GearEffectKind.TraitSandpit when finisher && !again:
                    TraitEvent(player, trait.Kind, TraitPhase.Strike, place, direction, trait.B);
                    Later(player, trait.Kind, 0, place, direction, trait.B, TraitDamage(player, trait.A / SandBites, false, out critical), critical, SandBites, SandSeconds / SandBites);
                    break;
                case GearEffectKind.TraitSeed:
                    foreach (var hit in hits)
                    {
                        int target = IdOf(hit.Target);
                        var spot = PlaceOf(hit.Target);
                        if (state.Seeds.TryGetValue(target, out long until) && until >= Tick)
                        {
                            state.Seeds.Remove(target);
                            TraitEvent(player, trait.Kind, TraitPhase.Strike, spot, direction, trait.B, target);
                            TraitArea(player, spot, trait.B, TraitDamage(player, trait.A, false, out critical), critical, player.Stats.AttackTags);
                        }
                        else
                        {
                            state.Seeds[target] = Tick + Ticks(SeedSeconds);
                            TraitEvent(player, trait.Kind, TraitPhase.Mark, spot, direction, 1, target);
                        }
                    }
                    if (state.Seeds.Count > 40) foreach (int old in state.Seeds.Where(s => s.Value < Tick).Select(s => s.Key).ToList()) state.Seeds.Remove(old);
                    break;
                case GearEffectKind.TraitPlague when !again:
                    if (++state.Hits < PlagueHits) break;
                    state.Hits = 0;
                    TraitEvent(player, trait.Kind, TraitPhase.Strike, place, direction, trait.B);
                    TraitArea(player, place, trait.B, TraitDamage(player, trait.A, false, out critical), critical, player.Stats.AttackTags);
                    break;
                case GearEffectKind.TraitSoul when finisher && !again:
                    // Another within reach if there is one, else it turns back on the same.
                    var prey = TraitNearest(place, trait.B, other => other != id, _ => true) ?? first.Target;
                    TraitEvent(player, trait.Kind, TraitPhase.Start, place, (PlaceOf(prey) - place).Normalized, Vec2.Distance(place, PlaceOf(prey)));
                    Later(player, trait.Kind, SoulFlight, place, direction, 0, TraitDamage(player, trait.A, false, out critical), critical, target: IdOf(prey));
                    break;
                case GearEffectKind.TraitLava when state.Gathered >= LavaHeat:
                    state.Gathered = 0;
                    TraitEvent(player, trait.Kind, TraitPhase.Strike, place, direction, trait.B);
                    Later(player, trait.Kind, 0, place, direction, trait.B, TraitDamage(player, trait.A / LavaBites, true, out critical), critical, LavaBites, trait.C / LavaBites);
                    break;
                // What a bolt pierces behind the one it bit does not take the bite over.
                case GearEffectKind.TraitGnaw when !again || state.Last == id:
                    bool same = state.Last == id && Tick - state.LastHit <= Ticks(GnawSeconds);
                    state.Stack = same ? Math.Min((int)trait.B, state.Stack + 1) : 1;
                    state.Last = id;
                    if (same) TraitEvent(player, trait.Kind, TraitPhase.Strike, place, direction, state.Stack / 4f);
                    break;
                case GearEffectKind.TraitIai when Tick >= state.Ready:
                    var ready = hits.FirstOrDefault(h => WindingUp(h.Target));
                    if (ready.Target == null) break;
                    state.Ready = Tick + Ticks(trait.B);
                    var foe = PlaceOf(ready.Target);
                    TraitEvent(player, trait.Kind, TraitPhase.Strike, foe, direction, 2);
                    TraitStrike(player, ready.Target, TraitDamage(player, trait.A, true, out critical), critical, player.Position, player.Stats.AttackTags);
                    break;
                case GearEffectKind.TraitEcho:
                    foreach (var hit in hits.Where(h => h.Critical))
                    {
                        TraitEvent(player, trait.Kind, TraitPhase.Start, PlaceOf(hit.Target), direction, 1, IdOf(hit.Target));
                        Later(player, trait.Kind, AfterimageSeconds, PlaceOf(hit.Target), direction, 0, hit.Damage * trait.A / 100f, true, target: IdOf(hit.Target));
                    }
                    break;
                case GearEffectKind.TraitGrudge when state.Struck:
                    state.Struck = false;
                    var middle = shoot ? at : player.Position;
                    TraitEvent(player, trait.Kind, TraitPhase.Strike, middle, direction, trait.B);
                    TraitArea(player, middle, trait.B, TraitDamage(player, trait.A, true, out critical), critical, player.Stats.AttackTags, knockback: true);
                    break;
                case GearEffectKind.TraitThread when !again:
                    var other2 = TraitNearest(place, trait.B, o => o != id, _ => true);
                    var end = other2 == null ? place : PlaceOf(other2);
                    TraitEvent(player, trait.Kind, other2 == null ? TraitPhase.Mark : TraitPhase.Strike, place, other2 == null ? direction : (end - place).Normalized, Vec2.Distance(place, end));
                    // With nobody to tie it to, the thread tightens on the one.
                    TraitStrike(player, other2 ?? first.Target, first.Damage * trait.A / 100f, first.Critical, place, player.Stats.AttackTags);
                    break;
                case GearEffectKind.TraitStand when !again && Tick - state.StillSince >= Ticks(StandSeconds):
                    TraitEvent(player, trait.Kind, TraitPhase.Strike, place, direction, trait.B);
                    TraitArea(player, place, trait.B, TraitDamage(player, trait.A, false, out critical), critical, player.Stats.AttackTags);
                    break;
                case GearEffectKind.TraitRats:
                    // One rat at a time: a new blow only sends it on, it does not call another.
                    var rat = _traitBlows.FirstOrDefault(b => b.Kind == trait.Kind && b.Player == player.Id);
                    int bites = Math.Max(1, (int)MathF.Round(trait.B / RatBite));
                    if (rat == null)
                    {
                        TraitEvent(player, trait.Kind, TraitPhase.Start, place, direction, 1, id);
                        Later(player, trait.Kind, RatBite, place, direction, 0, 0, false, bites, RatBite, target: id);
                    }
                    else rat.Beats = bites;
                    break;
                case GearEffectKind.TraitTwin when !again && state.Attacks % 2 == 0:
                    // From the far side of the first struck, back toward the player.
                    TraitEvent(player, trait.Kind, TraitPhase.Start, place, direction * -1, 1.2f);
                    Later(player, trait.Kind, TwinSeconds, place, direction * -1, 0.9f, TraitDamage(player, trait.A, false, out critical), critical);
                    break;
                case GearEffectKind.TraitDawn when state.Walked >= trait.B:
                    state.Walked = 0;
                    float damage = TraitDamage(player, trait.A, true, out critical);
                    if (shoot)
                    {
                        TraitEvent(player, trait.Kind, TraitPhase.Strike, at, direction, DawnRadius);
                        TraitArea(player, at, DawnRadius, damage, critical, player.Stats.AttackTags);
                        break;
                    }
                    float wide = player.Stats.Attack.Reach + DawnReach;
                    var from = player.Position;
                    TraitEvent(player, trait.Kind, TraitPhase.Strike, from, direction, wide);
                    TraitWhere(player, (spot, radius) => Combat.InArc(from, direction, spot, radius, wide, DawnArc), damage, critical, from, player.Stats.AttackTags);
                    break;
                case GearEffectKind.TraitSentence:
                    // The first blow passes the sentence; what the basic attacks deal until it falls is counted.
                    var sentence = _traitBlows.FirstOrDefault(b => b.Kind == trait.Kind && b.Player == player.Id);
                    if (sentence == null)
                    {
                        TraitEvent(player, trait.Kind, TraitPhase.Mark, place, direction, trait.B, id);
                        Later(player, trait.Kind, trait.B, place, direction, 0, 0, false, target: id);
                        sentence = _traitBlows[_traitBlows.Count - 1];
                    }
                    foreach (var hit in hits.Where(h => IdOf(h.Target) == sentence.Target)) sentence.Damage += hit.Damage * trait.A / 100f;
                    break;
                case GearEffectKind.TraitBreath when !again:
                    state.Gathered += 1 / Pace(player);
                    if (state.Gathered < BreathFill) break;
                    state.Gathered = 0;
                    var mouth = player.Position;
                    var toward = (place - mouth).LengthSquared > 1e-4f ? (place - mouth).Normalized : direction;
                    // A shot's breath starts where it struck and goes on past it.
                    var begin = shoot ? at - toward * 0.5f : mouth;
                    TraitEvent(player, trait.Kind, TraitPhase.Strike, begin, toward, trait.B);
                    Later(player, trait.Kind, 0, begin, toward, BreathWidth, TraitDamage(player, trait.A, true, out critical), critical, BreathBites, BreathSeconds, trait.B);
                    break;
                case GearEffectKind.TraitFeather when !again:
                    if (!finisher)
                    {
                        if (state.Feathers.Count >= 4) state.Feathers.RemoveAt(0);
                        state.Feathers.Add(place + direction * 0.4f);
                        TraitEvent(player, trait.Kind, TraitPhase.Mark, place + direction * 0.4f, direction, 1);
                    }
                    else if (shoot) RecallFeathers(player, trait, state);
                    break;
                case GearEffectKind.TraitStar when finisher && !again:
                    TraitEvent(player, trait.Kind, TraitPhase.Start, place, direction, trait.B);
                    Later(player, trait.Kind, StarSeconds, place, direction, trait.B, TraitDamage(player, trait.A, false, out critical), critical);
                    break;
                // The elites' (cores.csv).
                case GearEffectKind.TraitSplash when !again:
                    var beside = TraitNearest(place, trait.B, o => o != id, _ => true);
                    if (beside == null) break;
                    TraitEvent(player, trait.Kind, TraitPhase.Strike, place, (PlaceOf(beside) - place).Normalized, Vec2.Distance(place, PlaceOf(beside)));
                    TraitStrike(player, beside, TraitDamage(player, trait.A, false, out critical), critical, place, player.Stats.AttackTags);
                    break;
                case GearEffectKind.TraitScorch when !again:
                    Scorch(player, trait, place, direction);
                    break;
                case GearEffectKind.TraitFrost when !again:
                    if (++state.Hits < trait.A) break;
                    state.Hits = 0;
                    TraitEvent(player, trait.Kind, TraitPhase.Strike, place, direction, 1, id);
                    var cold = first.Target is Enemy one ? one.Afflictions : ((Boss)first.Target).Afflictions;
                    cold.ChillTicks = Math.Max(cold.ChillTicks, Ticks(trait.B));
                    break;
                case GearEffectKind.TraitWorker when !again:
                    if (++state.Hits < WorkerHits) break;
                    state.Hits = 0;
                    TraitEvent(player, trait.Kind, TraitPhase.Start, place, direction, 1);
                    Later(player, trait.Kind, WorkerBeat, place, direction, 0, TraitDamage(player, trait.A, true, out critical), critical,
                        Math.Max(1, (int)MathF.Round(trait.B / WorkerBeat)), WorkerBeat);
                    break;
                case GearEffectKind.TraitLone when !again && state.Attacks % LoneEvery == 0:
                    // The shadow stays where the attack was made from and swings the same way again; a shot's, where it struck.
                    var swing = player.Stats.Attack;
                    var stand = shoot ? place : player.Position;
                    TraitEvent(player, trait.Kind, TraitPhase.Start, stand, direction, shoot ? LoneRadius : swing.Reach);
                    Later(player, trait.Kind, LoneSeconds, stand, direction, shoot ? LoneRadius : swing.Reach, TraitDamage(player, trait.A, false, out critical), critical,
                        length: shoot ? 360 : swing.Arc);
                    break;
            }
            state.LastHit = Tick;
        }

        // Burning ground, from a hit or a roll. Where the player's own still burns it does not burn twice.
        void Scorch(Player player, GearEffect effect, Vec2 at, Vec2 direction)
        {
            if (_traitBlows.Any(b => b.Kind == GearEffectKind.TraitScorch && b.Player == player.Id && Vec2.Distance(b.Position, at) <= b.Radius)) return;
            TraitEvent(player, GearEffectKind.TraitScorch, TraitPhase.Strike, at, direction, effect.B);
            Later(player, GearEffectKind.TraitScorch, 0, at, direction, effect.B, TraitDamage(player, effect.A, true, out bool critical), critical,
                Math.Max(1, (int)MathF.Round(effect.C)), 1);
        }

        void Wave(Player player, GearEffect trait, Vec2 at, Vec2 direction)
        {
            TraitEvent(player, trait.Kind, TraitPhase.Strike, at, direction, trait.B);
            Later(player, trait.Kind, 0, at, direction, WaveHalf, TraitDamage(player, trait.A, false, out bool critical), critical, length: trait.B);
        }

        void Tide(Player player, GearEffect trait, Vec2 at, Vec2 direction)
        {
            TraitEvent(player, trait.Kind, TraitPhase.Strike, at, direction, trait.B);
            Later(player, trait.Kind, 0, at, direction, TideWidth, TraitDamage(player, trait.A, false, out bool critical), critical, length: trait.B);
        }

        // The feathers fly back to their player and cut what lies on the way.
        void RecallFeathers(Player player, GearEffect trait, TraitState state)
        {
            foreach (var feather in state.Feathers)
            {
                var home = player.Position;
                if (Vec2.Distance(feather, home) > 20) continue;
                TraitEvent(player, trait.Kind, TraitPhase.Strike, feather, (home - feather).Normalized, Vec2.Distance(feather, home));
                float damage = TraitDamage(player, trait.A, false, out bool critical);
                TraitWhere(player, (spot, radius) => Combat.DistanceToSegment(spot, feather, home) <= 0.4f + radius, damage, critical, feather, player.Stats.AttackTags);
            }
            state.Feathers.Clear();
        }

        // Every tick, once for the world: the waves run on, the delayed blows land.
        void UpdateTraitBlows()
        {
            for (int i = 0; i < _traitBlows.Count; i++)
            {
                var blow = _traitBlows[i];
                var player = FindPlayer(blow.Player);
                if (player == null || player.IsDead || !RunTraitBlow(player, blow)) _traitBlows.RemoveAt(i--);
            }
        }

        // Returns whether it goes on.
        bool RunTraitBlow(Player player, TraitBlow blow)
        {
            if (Tick < blow.At) return true;
            switch (blow.Kind)
            {
                case GearEffectKind.TraitWave:
                case GearEffectKind.TraitTide:
                {
                    bool tide = blow.Kind == GearEffectKind.TraitTide;
                    float step = Math.Min((tide ? TideSpeed : WaveSpeed) * TickSeconds, blow.Length - blow.Gone);
                    var next = blow.Position + blow.Direction * step;
                    // It does not go through rock.
                    bool stopped = Collision.Overlaps(Map, next, 0.1f);
                    if (!stopped)
                    {
                        blow.Position = next;
                        blow.Gone += step;
                    }
                    TraitArea(player, blow.Position, blow.Radius, blow.Damage, blow.Critical, blow.Tags, blow.Hit);
                    if (tide && blow.Back) Drag(blow, step);
                    if (!stopped && blow.Gone < blow.Length - 1e-3f) return true;
                    if (!tide || blow.Back || blow.Gone < 0.1f) return false;
                    // The tide turns: the same way back, striking each again.
                    blow.Back = true;
                    blow.Direction *= -1;
                    blow.Length = blow.Gone;
                    blow.Gone = 0;
                    blow.Hit.Clear();
                    return true;
                }
                case GearEffectKind.TraitSandpit:
                    return Beat(blow, () => TraitArea(player, blow.Position, blow.Radius, blow.Damage, blow.Critical, blow.Tags), everyTick: () => Draw(blow.Position, blow.Radius));
                case GearEffectKind.TraitWorker:
                {
                    var struck = TraitNearest(blow.Position, WorkerReach, _ => true, _ => true);
                    if (struck != null)
                    {
                        var from = blow.Position;
                        blow.Position = PlaceOf(struck);
                        TraitEvent(player, blow.Kind, TraitPhase.Strike, blow.Position, (blow.Position - from).Normalized, 1, IdOf(struck));
                        TraitStrike(player, struck, blow.Damage, blow.Critical, from, blow.Tags);
                    }
                    blow.At = Tick + blow.Every;
                    return --blow.Beats > 0;
                }
                case GearEffectKind.TraitScorch:
                case GearEffectKind.TraitLava:
                    return Beat(blow, () => TraitArea(player, blow.Position, blow.Radius, blow.Damage, blow.Critical, blow.Tags));
                case GearEffectKind.TraitBreath:
                {
                    var end = blow.Position + blow.Direction * blow.Length;
                    return Beat(blow, () => TraitWhere(player, (spot, radius) => Combat.DistanceToSegment(spot, blow.Position, end) <= blow.Radius + radius, blow.Damage, blow.Critical,
                        blow.Position, blow.Tags));
                }
                case GearEffectKind.TraitLone:
                    TraitEvent(player, blow.Kind, TraitPhase.Strike, blow.Position, blow.Direction, blow.Radius);
                    // blow.Length: the arc of the attack it does over.
                    TraitWhere(player, (spot, size) => Combat.InArc(blow.Position, blow.Direction, spot, size, blow.Radius, blow.Length), blow.Damage, blow.Critical,
                        blow.Position, blow.Tags);
                    return false;
                case GearEffectKind.TraitSilk:
                    return Beat(blow, () => SlowIn(blow));
                case GearEffectKind.TraitTwin:
                    TraitArea(player, blow.Position, blow.Radius, blow.Damage, blow.Critical, blow.Tags);
                    return false;
                case GearEffectKind.TraitStar:
                    TraitEvent(player, blow.Kind, TraitPhase.Strike, blow.Position, blow.Direction, blow.Radius);
                    TraitArea(player, blow.Position, blow.Radius, blow.Damage, blow.Critical, blow.Tags, knockback: true);
                    return false;
                case GearEffectKind.TraitSoul:
                case GearEffectKind.TraitEcho:
                case GearEffectKind.TraitSentence:
                {
                    var target = TargetOf(blow.Target);
                    if (target == null) return false;
                    TraitEvent(player, blow.Kind, TraitPhase.Strike, PlaceOf(target), blow.Direction, 1.2f, blow.Target);
                    TraitStrike(player, target, blow.Damage, blow.Critical, blow.Position, blow.Tags);
                    return false;
                }
                case GearEffectKind.TraitRats:
                {
                    var bitten = TargetOf(blow.Target);
                    if (bitten == null)
                    {
                        // Its prey fell: it jumps to the nearest, or is gone.
                        bitten = TraitNearest(blow.Position, 5, _ => true, _ => true);
                        if (bitten == null) return false;
                        TraitEvent(player, blow.Kind, TraitPhase.Start, PlaceOf(bitten), blow.Direction, 1, IdOf(bitten));
                        blow.Target = IdOf(bitten);
                    }
                    blow.Position = PlaceOf(bitten);
                    if (!(TraitIn(player, false, out var trait, out _) && trait.Kind == blow.Kind) && !(TraitIn(player, true, out trait, out _) && trait.Kind == blow.Kind)) return false;
                    TraitEvent(player, blow.Kind, TraitPhase.Strike, blow.Position, blow.Direction, 1, IdOf(bitten));
                    TraitStrike(player, bitten, TraitDamage(player, trait.A, true, out bool critical), critical, blow.Position, blow.Tags);
                    blow.At = Tick + blow.Every;
                    return --blow.Beats > 0;
                }
            }
            return false;
        }

        // Runs what a lasting blow does on its beats (Gone counts ticks), and between them.
        bool Beat(TraitBlow blow, Action strike, Action everyTick = null)
        {
            everyTick?.Invoke();
            int gone = (int)blow.Gone++;
            if (gone % blow.Every == 0)
            {
                strike();
                blow.Beats--;
            }
            return blow.Beats > 0;
        }

        // The tide going back takes the monsters in it along a little.
        void Drag(TraitBlow blow, float step)
        {
            foreach (var enemy in _enemies)
            {
                if (enemy.IsDead || enemy.Away || Vec2.Distance(enemy.Position, blow.Position) > blow.Radius + enemy.Definition.Radius) continue;
                enemy.Position = Collision.Move(Map, enemy.Position, enemy.Definition.Radius, blow.Direction * Math.Min(step, TideDrag * TickSeconds), monster: true);
            }
        }

        static bool WindingUp(object target) => target is Enemy enemy ? enemy.State == EnemyState.Windup || enemy.State == EnemyState.Charge
            : target is Boss boss && (boss.State == BossState.Telegraph || boss.State == BossState.Charge);

        static int IdOf(object target) => target is Enemy enemy ? enemy.Id : ((Boss)target).Id;
        static Vec2 PlaceOf(object target) => target is Enemy enemy ? enemy.Position : ((Boss)target).Position;

        object TargetOf(int id)
        {
            var enemy = FindEnemy(id);
            if (enemy != null) return enemy.IsDead || enemy.Away ? null : enemy;
            var boss = FindBoss(id);
            return boss == null || boss.IsDead ? null : boss;
        }

        // The nearest monster or boss within range of at that passes both tests, not behind rock.
        object TraitNearest(Vec2 at, float range, Func<int, bool> who, Func<Vec2, bool> where)
        {
            object best = null;
            float nearest = float.MaxValue;
            foreach (var enemy in _enemies)
            {
                if (enemy.IsDead || enemy.Away || !who(enemy.Id) || !where(enemy.Position)) continue;
                float d = Vec2.Distance(enemy.Position, at) - enemy.Definition.Radius;
                if (d <= range && d < nearest && ClearLine(at, enemy.Position, ThinLine)) (best, nearest) = (enemy, d);
            }
            foreach (var boss in _bosses)
            {
                var meet = boss.Meet(at);
                if (boss.IsDead || boss.State == BossState.Dormant || !who(boss.Id) || !where(meet)) continue;
                float d = Vec2.Distance(meet, at) - boss.Definition.Radius;
                if (d <= range && d < nearest) (best, nearest) = (boss, d);
            }
            return best;
        }

        void TraitStrike(Player player, object target, float damage, bool critical, Vec2 from, SkillTag tags, bool knockback = false)
        {
            if (target is Enemy enemy) HitEnemy(player, enemy, damage, critical, from, tags, TraitCause, knockback);
            else if (target is Boss boss && !boss.Invulnerable) HitBoss(player, boss, damage, critical, tags, TraitCause);
        }

        void TraitArea(Player player, Vec2 centre, float radius, float damage, bool critical, SkillTag tags, HashSet<int> skip = null, bool knockback = false) =>
            TraitWhere(player, (spot, size) => Vec2.Distance(spot, centre) <= radius + size, damage, critical, centre, tags, skip, knockback);

        void TraitWhere(Player player, Func<Vec2, float, bool> inside, float damage, bool critical, Vec2 from, SkillTag tags, HashSet<int> skip = null, bool knockback = false)
        {
            foreach (var enemy in _enemies.ToList())
            {
                if (enemy.IsDead || enemy.Away || !inside(enemy.Position, enemy.Definition.Radius) || !ClearLine(from, enemy.Position, ThinLine)) continue;
                if (skip != null && !skip.Add(enemy.Id)) continue;
                TraitStrike(player, enemy, damage, critical, from, tags, knockback);
            }
            foreach (var boss in _bosses.ToList())
            {
                if (boss.IsDead || boss.MeetIn(inside, from) == null) continue;
                if (skip != null && !skip.Add(boss.Id)) continue;
                TraitStrike(player, boss, damage, critical, from, tags);
            }
        }
    }
}
