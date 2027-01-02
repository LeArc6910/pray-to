using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // What an element left on someone: a burn still to deal its damage, a chill still slowing them. See
    // Docs/Combat.md (원소).
    public sealed class Afflictions
    {
        public bool Burning => BurnTicks > 0;
        // Slowed by cold: the old chill, a cryomancer's frost stacks, or frozen outright (the wire's one mark for all three).
        public bool Chilled => ChillTicks > 0 || FrostStacks > 0 || FrozenTicks > 0;

        internal float BurnPerTick { get; set; }
        internal int BurnTicks { get; set; }
        // Whoever lit the burn, who gets its damage and its kill.
        internal int BurnSource { get; set; }
        // Burn damage dealt but not yet reported.
        internal float BurnOwed { get; set; }
        internal int ChillTicks { get; set; }
        // Caught in a web (2026-11-13, HazardShape.Web): slowed while in it and a moment after.
        public bool Snared => SnareTicks > 0;
        internal int SnareTicks { get; set; }
        // Wading through a boss's lava or water (2026-11-28, R2): slower (World.PlayerWadeSpeed).
        public bool Wading => WadeTicks > 0;
        internal int WadeTicks { get; set; }
        // The colour the pair of the gate last struck them with (World.BossTwin.Marks.cs).
        public BrandKind Brand => BrandTicks > 0 ? _brand : BrandKind.None;
        internal int BrandTicks { get; private set; }
        BrandKind _brand;
        internal void SetBrand(BrandKind brand, int ticks) => (_brand, BrandTicks) = (brand, ticks);
        internal void Unbrand() => BrandTicks = 0;
        // Held where they stand by a monster's blow (2026-11-21, HitEffect.Root).
        public bool Rooted => RootTicks > 0;
        internal int RootTicks { get; set; }
        // Poisoned by a monster's sting (HitEffect.Venom): a bite every half second until it runs out.
        public bool Poisoned => PoisonTicks > 0;
        internal int PoisonTicks { get; set; }
        internal float PoisonBite { get; set; }
        internal int PoisonSource { get; set; }
        // Bites too small to hurt by themselves, kept until they make a whole point.
        internal float PoisonOwed { get; set; }
        // Poison's mark on a monster or boss (Docs/ElementRework.md 2.2): 0 to MaxVenom stacks for World.VenomStackSeconds
        // after the last poison, each taking World.VenomArmorShare off its armor, and the damage it still has to deal. Every
        // poison shares the stacks, the rogue's coat too, which keeps its own damage (World.Poison).
        public const int MaxVenom = 5;
        public int VenomStacks { get; internal set; }
        internal int VenomTicks { get; set; }
        internal float VenomPerTick { get; set; }
        internal float VenomOwed { get; set; }
        internal int VenomSource { get; set; }
        // How much of each mark's strength it has (1, or World.EnchantShare or EnchantHoldShare from a weapon's enchant): the strongest put on it
        // while it lasts.
        internal float VenomPower { get; set; } = 1;
        internal float WeakPower { get; set; } = 1;
        internal float LitPower { get; set; } = 1;
        // Darkness's mark, 쇠약: a monster or boss deals World.WeakShare less; a player heals World.WeakHealing less.
        public bool Weakened => WeakTicks > 0;
        internal int WeakTicks { get; set; }
        // Light's mark, 빛 표식: a monster or boss takes World.LitShare more from everyone; on a player 심판, new shields
        // World.JudgedShield less.
        public bool Lit => LitTicks > 0;
        internal int LitTicks { get; set; }
        // A pyromancer's burn stacks (W1, Docs/ClassW1/pyromancer.md 화상 누적): 0 to MaxStacks, each burning for a share of
        // its lighter's fire damage a second; they go when the burn does.
        public const int MaxStacks = 5;
        public int BurnStacks { get; internal set; }
        internal float StackBite { get; set; }
        // The share of fire's damage its bearer takes (ElementResists): the stacks bite by their lighter's fire damage,
        // not by a hit already cut, so they are cut here.
        internal float FireTaken { get; set; } = 1;
        // A cryomancer's frost stacks (W1, Docs/ClassW1/cryomancer.md 냉기 누적): 0 to MaxFrost, gone FrostStackSeconds after
        // the last cold hit. The third freezes (FrozenTicks), after which ThawTicks keep it from freezing again by stacks.
        public const int MaxFrost = 3;
        public int FrostStacks { get; internal set; }
        internal int FrostTicks { get; set; }
        public bool Frozen => FrozenTicks > 0;
        internal int FrozenTicks { get; set; }
        internal int ThawTicks { get; set; }
        // Stunned (환수왕, World.Summoning.cs): it does nothing, as frozen, with no ice.
        public bool Stunned => StunTicks > 0;
        internal int StunTicks { get; set; }
        // Damage share the hit that shatters it adds past World.ShatterShare (깊은 동결).
        internal float ShatterExtra { get; set; }
        // An electromancer's marks (W1, Docs/ClassW1/electromancer.md): shocked a while after their lightning, and
        // paralysed (standing still, its wind-up held) for a moment, no more than once in ParalyzeGuard by chance.
        // Neither is on the wire (no bits left), so only the host knows them.
        public bool Shocked => ShockTicks > 0;
        internal int ShockTicks { get; set; }
        public bool Paralyzed => ParalyzedTicks > 0;
        internal int ParalyzedTicks { get; set; }
        internal int ParalyzeGuard { get; set; }
        // A ranger's mark (W1, Docs/ClassW1/ranger.md 표식): 0 to MaxMark stacks, each making every blow on it
        // World.MarkShare harder, gone World.MarkSeconds after the last that renewed it. Exposed (약점 노출): blows on it
        // are critical more often.
        public const int MaxMark = 5;
        public int MarkStacks { get; internal set; }
        public bool Marked => MarkStacks > 0;
        internal int MarkTicks { get; set; }
        internal bool MarkExposed { get; set; }
        // Afraid (광기의 함성, W1 R4 뒤, Docs/ClassW1/berserker.md): a monster runs from FearFrom and strikes no one.
        public bool Feared => FearTicks > 0;
        internal int FearTicks { get; set; }
        internal Vec2 FearFrom { get; set; }
        // A boss's control (W1 README 고를 것 3 가: weaker and shorter than on other monsters, World.BossControl.cs):
        // slowed by SlowShare a while, then SlowGuard keeps another off; HoldTicks put off its next wind-up a moment,
        // then HoldGuard keeps another off.
        public bool Slowed => SlowTicks > 0;
        internal int SlowTicks { get; set; }
        internal float SlowShare { get; set; }
        internal int SlowGuard { get; set; }
        internal float SlowDebt { get; set; }
        public bool Held => HoldTicks > 0;
        internal int HoldTicks { get; set; }
        internal int HoldGuard { get; set; }
        // What the wire's one daunted mark shows (BossFlags.Daunted): afraid, or a boss slowed or held.
        public bool Daunted => Feared || Slowed || Held;

        // As the network carries it (EntityState.Status). Snared is only in a player's own state (the entities' phase
        // byte has room for two marks).
        public byte Bits => (byte)((Burning ? StatusBits.Burning : 0) | (Chilled ? StatusBits.Chilled : 0) | (Snared ? StatusBits.Snared : 0)
            | (Rooted ? StatusBits.Rooted : 0) | (Poisoned ? StatusBits.Poisoned : 0));

        // A player's own marks of the later elements (SelfState.Marks).
        public byte MarkBits => (byte)((Shocked ? ElementMarkBits.Shocked : 0) | (Weakened ? ElementMarkBits.Weakened : 0) | (Lit ? ElementMarkBits.Judged : 0));

        internal void Clear()
        {
            BurnTicks = 0;
            BurnStacks = 0;
            BurnOwed = 0;
            ChillTicks = 0;
            FrostStacks = 0;
            FrostTicks = 0;
            FrozenTicks = 0;
            ThawTicks = 0;
            StunTicks = 0;
            SnareTicks = 0;
            WadeTicks = 0;
            BrandTicks = 0;
            RootTicks = 0;
            PoisonTicks = 0;
            PoisonOwed = 0;
            VenomStacks = 0;
            VenomTicks = 0;
            VenomPerTick = 0;
            VenomOwed = 0;
            WeakTicks = 0;
            LitTicks = 0;
            VenomPower = WeakPower = LitPower = 1;
            ShockTicks = 0;
            ParalyzedTicks = 0;
            ParalyzeGuard = 0;
            MarkStacks = 0;
            MarkTicks = 0;
            MarkExposed = false;
            FearTicks = 0;
            SlowTicks = 0;
            SlowShare = 0;
            SlowGuard = 0;
            SlowDebt = 0;
            HoldTicks = 0;
            HoldGuard = 0;
        }

        // A new burn replaces the old one when it has more damage still to deal.
        internal void Burn(float total, int ticks, int source)
        {
            if (total <= BurnPerTick * BurnTicks) return;
            BurnPerTick = total / ticks;
            BurnTicks = ticks;
            BurnSource = source;
        }

        // One more poison stack, all of them renewed for ticks. total is what this poison would deal over that time: it takes
        // the place of what the old one has left when that is less.
        internal void Envenom(float total, int ticks, int source, float power = 1)
        {
            VenomPower = VenomStacks > 0 ? Math.Max(VenomPower, power) : power;
            VenomStacks = Math.Min(MaxVenom, VenomStacks + 1);
            float left = VenomPerTick * VenomTicks;
            if (total > left)
            {
                left = total;
                VenomSource = source;
            }
            VenomPerTick = left / ticks;
            VenomTicks = ticks;
        }

        // Darkness's and light's marks: a weaker one neither weakens nor lengthens a stronger one still there.
        internal void Weaken(int ticks, float power)
        {
            if (Weakened && power < WeakPower) return;
            WeakPower = power;
            WeakTicks = Math.Max(WeakTicks, ticks);
        }

        internal void Light(int ticks, float power)
        {
            if (Lit && power < LitPower) return;
            LitPower = power;
            LitTicks = Math.Max(LitTicks, ticks);
        }

        // One tick of venom: the damage it deals now.
        internal float TickVenom()
        {
            if (VenomTicks <= 0) return 0;
            float bite = VenomPerTick;
            VenomOwed += bite;
            if (--VenomTicks == 0)
            {
                VenomStacks = 0;
                VenomPower = 1;
                VenomPerTick = 0;
            }
            return bite;
        }

        // Adds stacks (up to MaxStacks) and burns anew for ticks: every stack bites perStack a tick, the last lighter's.
        internal void Stack(int add, float perStack, int ticks, int source)
        {
            BurnStacks = Math.Clamp(BurnStacks + Math.Max(0, add), 0, MaxStacks);
            StackBite = perStack * FireTaken;
            BurnPerTick = BurnStacks * StackBite;
            BurnTicks = ticks;
            BurnSource = source;
        }

        // Puts out the stacks (점화 sets them off), and the burn they kept.
        internal void ClearStacks()
        {
            if (BurnStacks == 0) return;
            BurnStacks = 0;
            BurnTicks = 0;
            BurnPerTick = 0;
        }

        // Adds frost stacks and renews them for ticks. Returns whether they reached MaxFrost while it may freeze (not
        // thawing): then the stacks go and the caller freezes it.
        internal bool Frost(int add, int ticks)
        {
            if (Frozen) return false;
            int cap = ThawTicks > 0 ? MaxFrost - 1 : MaxFrost;
            FrostStacks = Math.Clamp(FrostStacks + Math.Max(0, add), 0, cap);
            FrostTicks = ticks;
            return FrostStacks >= MaxFrost;
        }

        // Frozen for ticks (stacks gone), then thawTicks more before stacks may freeze it again.
        internal void Freeze(int ticks, int thawTicks, float extra = 0)
        {
            FrostStacks = 0;
            FrostTicks = 0;
            FrozenTicks = Math.Max(FrozenTicks, ticks);
            ThawTicks = FrozenTicks + thawTicks;
            ShatterExtra = extra;
        }

        // The first blow on something frozen breaks the ice: returns the damage share it adds, 0 if not frozen.
        internal float Shatter(float share)
        {
            if (!Frozen) return 0;
            FrozenTicks = 0;
            float more = share + ShatterExtra;
            ShatterExtra = 0;
            return more;
        }

        // One tick of burn: the damage it deals now, reported every ReportTicks (World.TickBurn).
        internal float TickBurn()
        {
            if (ChillTicks > 0) ChillTicks--;
            if (FrozenTicks > 0) FrozenTicks--;
            if (StunTicks > 0) StunTicks--;
            if (ThawTicks > 0) ThawTicks--;
            if (FrostTicks > 0 && --FrostTicks == 0) FrostStacks = 0;
            if (SnareTicks > 0) SnareTicks--;
            if (WadeTicks > 0) WadeTicks--;
            if (BrandTicks > 0) BrandTicks--;
            if (RootTicks > 0) RootTicks--;
            if (ShockTicks > 0) ShockTicks--;
            if (WeakTicks > 0 && --WeakTicks == 0) WeakPower = 1;
            if (LitTicks > 0 && --LitTicks == 0) LitPower = 1;
            if (ParalyzedTicks > 0) ParalyzedTicks--;
            if (ParalyzeGuard > 0) ParalyzeGuard--;
            if (FearTicks > 0) FearTicks--;
            if (SlowTicks > 0 && --SlowTicks == 0) SlowShare = 0;
            if (SlowGuard > 0) SlowGuard--;
            if (HoldGuard > 0) HoldGuard--;
            if (MarkTicks > 0 && --MarkTicks == 0)
            {
                MarkStacks = 0;
                MarkExposed = false;
            }
            if (BurnTicks <= 0) return 0;
            BurnTicks--;
            if (BurnTicks == 0) BurnStacks = 0;
            BurnOwed += BurnPerTick;
            return BurnPerTick;
        }
    }

    public static class StatusBits
    {
        public const byte Burning = 1;
        public const byte Chilled = 2;
        // Only in the player's own state: on the way home, and lying in bed (World.Sleep).
        public const byte Recalling = 4;
        public const byte Sleeping = 8;
        // Only in the player's own state: caught in a web.
        public const byte Snared = 16;
        // Only in the player's own state: held in place (HitEffect.Root).
        public const byte Rooted = 32;
        // Only in the player's own state: poisoned (HitEffect.Venom).
        public const byte Poisoned = 64;
        // Only in the player's own state: swallowed by a boss (EB6 N17).
        public const byte Swallowed = 128;
    }

    // The marks the later elements leave on a player, in their own state beside StatusBits (which has no bit left).
    public static class ElementMarkBits
    {
        public const byte Shocked = 1;
        public const byte Weakened = 2;
        public const byte Judged = 4;
    }

    // Fire burns for a share of the hit over a few seconds, cold slows, lightning jumps to enemies nearby. A monster
    // or boss resists or is weak to each (monsters.csv and bosses.csv resist, ElementResists): that scales the damage,
    // what burning deals included, and never keeps the effect off (Docs/ElementRework.md 3.1). Bosses burn and pass lightning on but are never slowed. Poison, darkness
    // and light leave marks of their own (MarkElements). Monsters whose attacks carry an element (monsters.csv element)
    // leave that element's mark on the players they hit (AfflictPlayer).
    public sealed partial class World
    {
        public const float BurnShare = 0.3f;
        public const float BurnSeconds = 3;
        public const float ChillSeconds = 2;
        public const float PlayerChillSeconds = 1.5f;
        // A chilled monster only acts on this share of ticks; a chilled player moves this much slower.
        const int ChillSkip = 2;
        const int ChillCycle = 5;
        public const float PlayerChillSpeed = 0.7f;
        // Caught in a web a player moves at this share of their pace, while in it and for SnareSeconds after.
        public const float PlayerSnareSpeed = 0.55f;
        // Through a boss's lava or shallow water (R2, Docs/BossRedesign.md 5.7: 80% of the walk).
        public const float PlayerWadeSpeed = 0.8f;
        public const float SnareSeconds = 0.4f;
        // A pool of venom hurts whoever stands in it this often, for this share of the blow that left it.
        public const float VenomSeconds = 0.5f;
        public const float VenomShare = 0.12f;
        public const float ChainShare = 0.5f;
        public const float ChainRange = 3.5f;
        public const int ChainTargets = 2;
        // Burn damage is reported as one hit this often.
        const int ReportTicks = World.TicksPerSecond / 2;

        // What poison, darkness and light leave behind (Docs/ElementRework.md 2.2). Venom deals VenomHitShare of the hit over
        // VenomStackSeconds, VenomStackMore more for each stack past the first, and softens armor; darkness makes what it
        // strikes deal less and feeds the striker a share of the blow; light makes it take more from everyone. Neither of
        // the last two stacks, whoever put them on.
        public const float VenomHitShare = 0.3f;
        public const float VenomStackMore = 0.25f;
        public const float VenomStackSeconds = 6;
        public const float VenomArmorShare = 0.02f;
        public const float WeakSeconds = 4;
        public const float WeakShare = 0.08f;
        public const float DarkLeech = 0.015f;
        // The most darkness gives back in a second, as a share of the striker's whole health.
        public const float DarkLeechMost = 0.03f;
        public const float LitSeconds = 4;
        public const float LitShare = 0.05f;
        // And on a player: lightning slows their swings and waits, darkness their healing, light their new shields.
        public const float PlayerShockSeconds = 3;
        // LagTicks of every LagCycle ticks a shocked player's swings and waits stand still.
        const int LagTicks = 3, LagCycle = 20;
        public const float PlayerShockShare = (float)LagTicks / LagCycle;
        public const float PlayerWeakSeconds = 3;
        public const float WeakHealing = 0.3f;
        public const float PlayerLitSeconds = 3;
        public const float JudgedShield = 0.3f;

        // What a weapon's enchant (Item.Enchant) leaves behind is this share of what the element does elsewhere: an enchant
        // is for picking the element, not for more damage (Docs/ElementRework.md 4.4).
        // What deals damage (burn, poison, light's mark, lightning's jump) is the lesser share: with it the slowest weapons stay
        // within three hundredths of the same weapon plain (EnchantTests). Cold's chill and darkness's mark deal none.
        public const float EnchantShare = 0.2f;
        public const float EnchantHoldShare = 1f / 3;
        public const int EnchantChainTargets = 1;

        // A hit's tags less an element that came from the weapon's enchant: what the classes' own gauges look at.
        internal static SkillTag OwnElements(SkillTag tags) => (tags & SkillTag.Enchanted) != 0 ? tags & ~(ElementTags | SkillTag.Enchanted) : tags;

        // How much of a player's hit gets through a monster's or boss's resistances. A hit with an element of its own goes
        // half by the enchant of the weapon in hand, when that is the better for it (Docs/ElementRework.md 4.4): how a class
        // of one element gets at what resists it. Not for summons, turrets, thorns or the damage a weapon adds.
        static float ElementTaken(Player player, ElementResists resists, SkillTag tags, int cause, bool thorns)
        {
            float own = resists.Factor(tags);
            var enchant = player.Stats.Enchant;
            if (enchant == SkillTag.None || thorns || (tags & (SkillTag.Enchanted | SkillTag.Summon)) != 0 || ElementsOf(tags) == SkillTag.None
                || ElementOfCause(cause) != SkillTag.None || IsTurretRule(SkillOfCause(player, cause)?.Rule)) return own;
            return Math.Max(own, (own + resists.Factor(enchant)) / 2);
        }

        // How much of a hit with these tags the monster takes: its weakest resistance among the hit's elements.
        public static float ElementFactor(MonsterDefinition monster, SkillTag tags) => monster.Resists.Factor(tags);
        public static float ElementFactor(BossDefinition boss, SkillTag tags) => boss.Resists.Factor(tags);

        // A weapon's added elemental damage (PlayerStats.FireAdded and the others, 2026-11-09): after a basic attack's
        // own hit, each element it adds strikes the same target again as that element alone, so the target's
        // resistance, burning, slowing and chaining follow that element's rules. It does not knock back. Its hit carries
        // ElementalCause + the element's place in Elements, so the screen shows its number in the element's colour.
        public const int ElementalCause = 100;
        // The six elements (Docs/ElementRework.md 2), in the order the screens list them.
        public static readonly SkillTag[] ElementOrder = { SkillTag.Fire, SkillTag.Cold, SkillTag.Lightning, SkillTag.Poison, SkillTag.Dark, SkillTag.Holy };

        // The elements among a hit's tags, which is what the wire carries of them (six bits, ElementBits).
        public const SkillTag ElementTags = SkillTag.Fire | SkillTag.Cold | SkillTag.Lightning | SkillTag.Holy | SkillTag.Poison | SkillTag.Dark;
        public static SkillTag ElementsOf(SkillTag tags) => tags & ElementTags;
        public static int ElementBits(SkillTag tags) => (int)ElementsOf(tags) >> 4;
        public static SkillTag ElementsFromBits(int bits) => (SkillTag)((bits & 63) << 4);

        // The element a stat of added damage adds, or none.
        public static SkillTag ElementOfAdded(StatType stat) => stat switch
        {
            StatType.FireDamage => SkillTag.Fire,
            StatType.ColdDamage => SkillTag.Cold,
            StatType.LightningDamage => SkillTag.Lightning,
            StatType.PoisonDamage => SkillTag.Poison,
            StatType.DarkDamage => SkillTag.Dark,
            StatType.HolyDamage => SkillTag.Holy,
            _ => SkillTag.None,
        };

        public static SkillTag ElementOfCause(int cause) =>
            cause >= ElementalCause && cause < ElementalCause + ElementOrder.Length ? ElementOrder[cause - ElementalCause] : SkillTag.None;

        void AddElements(Player player, Enemy enemy, Boss boss, bool critical, float more = 1)
        {
            var stats = player.Stats;
            for (int i = 0; i < ElementOrder.Length; i++)
            {
                float added = stats.AddedFor(ElementOrder[i]) * more * (critical ? stats.CritDamage / 100f : 1f);
                if (added <= 0) continue;
                if (enemy != null && !enemy.IsDead)
                    HitEnemy(player, enemy, added, critical, enemy.Position, ElementOrder[i], ElementalCause + i, knockback: false);
                else if (boss != null && !boss.IsDead && !boss.Invulnerable)
                    HitBoss(player, boss, added, critical, ElementOrder[i], ElementalCause + i);
            }
        }

        // What the hit leaves behind on a monster, and lightning's jump to others. dealt is the damage it took.
        void Afflict(Player player, Enemy enemy, SkillTag tags, int dealt, float damage, bool critical, int cause, bool chained)
        {
            if (enemy.IsDead) return;
            if ((tags & SkillTag.Fire) != 0) Scorch(player, enemy.Afflictions, dealt, cause, tags);
            if ((tags & SkillTag.Cold) != 0)
            {
                // A weapon's enchant only chills as of old and for less long: it gathers no frost.
                if ((tags & SkillTag.Enchanted) != 0) enemy.Afflictions.ChillTicks = Math.Max(enemy.Afflictions.ChillTicks, Ticks(ChillSeconds * EnchantHoldShare));
                else Frost(player, enemy, cause);
            }
            if ((tags & SkillTag.Lightning) != 0 && !chained) Chain(player, enemy.Id, enemy.Position, damage, critical, tags, cause);
        }

        void AfflictBoss(Player player, Boss boss, SkillTag tags, int dealt, float damage, bool critical, int cause)
        {
            if (boss.IsDead) return;
            if ((tags & SkillTag.Fire) != 0) Scorch(player, boss.Afflictions, dealt, cause, tags);
            if ((tags & SkillTag.Cold) != 0 && (tags & SkillTag.Enchanted) == 0) FrostBoss(player, boss, cause);
            if ((tags & SkillTag.Lightning) != 0) Chain(player, boss.Id, boss.Position, damage, critical, tags, cause);
        }

        // Poison, darkness and light on what a blow struck (not one ticking on or given back): dealt is what it took.
        void MarkElements(Player player, Afflictions afflictions, SkillTag tags, int dealt, bool dead)
        {
            if (dealt <= 0) return;
            bool enchanted = (tags & SkillTag.Enchanted) != 0;
            float part = enchanted ? EnchantShare : 1, hold = enchanted ? EnchantHoldShare : 1;
            if ((tags & SkillTag.Dark) != 0) DarkFeeds(player, dealt * hold);
            if (dead) return;
            if ((tags & SkillTag.Poison) != 0)
                afflictions.Envenom(dealt * part * VenomHitShare * (1 + VenomStackMore * Math.Min(afflictions.VenomStacks, Afflictions.MaxVenom - 1)), Ticks(VenomStackSeconds), player.Id, part);
            if ((tags & SkillTag.Dark) != 0) afflictions.Weaken(Ticks(WeakSeconds), hold);
            if ((tags & SkillTag.Holy) != 0) afflictions.Light(Ticks(LitSeconds), part);
        }

        // Darkness gives its striker a share of the blow as health, up to DarkLeechMost of their whole health a second.
        static void DarkFeeds(Player player, float dealt)
        {
            if (player.IsDead) return;
            float health = Math.Min(dealt * DarkLeech, player.DarkRoom);
            if (health <= 0) return;
            player.DarkRoom -= health;
            player.Health = Math.Min(player.Stats.MaxHealth, player.Health + Healed(player, health));
        }

        // Healing as it reaches a player: less while darkness weakens them, more with a core for it (heal_more).
        static float Healed(Player player, float amount) =>
            amount * (player.Afflictions.Weakened ? 1 - WeakHealing : 1) * (1 + player.Stats.Effects.HealMore / 100f);

        // Armor as poison leaves it, and how much more a blow does to what light marked.
        static float VenomArmor(Afflictions afflictions, float armor) => armor * (1 - VenomArmorShare * afflictions.VenomStacks * afflictions.VenomPower);
        static float LitFactor(Afflictions afflictions) => afflictions.Lit ? 1 + LitShare * afflictions.LitPower : 1;

        // What a weakened monster's or boss's blow comes to.
        float WeakDealt(int source)
        {
            var afflictions = FindEnemy(source)?.Afflictions ?? FindBoss(source)?.Afflictions;
            return afflictions?.Weakened == true ? 1 - WeakShare * afflictions.WeakPower : 1;
        }

        // A shocked player's swings and waits stand still this tick.
        bool Lags(Player player) => player.Afflictions.Shocked && Tick * LagTicks % LagCycle >= LagCycle - LagTicks;

        // Lightning jumps from what it hit to the nearest few other monsters in reach, for a share of the damage.
        // Those hits do not jump again.
        void Chain(Player player, int fromId, Vec2 from, float damage, bool critical, SkillTag tags, int cause)
        {
            // A weapon's enchant jumps weakly to one, whoever holds it, and never again.
            bool enchanted = (tags & SkillTag.Enchanted) != 0;
            if (player.Mechanic?.Id == ClassMechanics.Charge && !enchanted)
            {
                ElectroChain(player, fromId, from, damage, critical, tags, cause);
                return;
            }
            var targets = _enemies
                .Where(e => !e.IsDead && e.Id != fromId && Vec2.Distance(e.Position, from) <= ChainRange + e.Definition.Radius)
                .OrderBy(e => Vec2.Distance(e.Position, from))
                .Take(enchanted ? EnchantChainTargets : ChainTargets)
                .ToList();
            foreach (var target in targets)
            {
                _events.Add(new SimEvent(SimEventType.Chained, fromId, target.Id));
                HitEnemy(player, target, damage * ChainShare * (enchanted ? EnchantShare : 1), critical, from, tags, cause, knockback: false, chained: true);
            }
        }

        // Burns deal their damage and chills wear off, every tick. A burn's damage counts as its lighter's, kill and
        // all; it is reported as one hit every half second.
        void UpdateAfflictions()
        {
            foreach (var enemy in _enemies)
            {
                if (enemy.IsDead) continue;
                var afflictions = enemy.Afflictions;
                enemy.Health -= afflictions.TickBurn();
                bool burned = enemy.IsDead;
                if (!burned) enemy.Health -= afflictions.TickVenom();
                int bitten = TakeVenom(afflictions, enemy.IsDead);
                if (bitten > 0) _events.Add(new SimEvent(SimEventType.Hit, afflictions.VenomSource, enemy.Id, bitten));
                if (!ReportBurn(afflictions, enemy.Id, enemy.IsDead)) continue;
                enemy.LastTags = burned ? SkillTag.Fire : SkillTag.Poison;
                _events.Add(new SimEvent(SimEventType.Died, enemy.Id));
                DropFrom(enemy, FindPlayer(burned ? afflictions.BurnSource : afflictions.VenomSource));
            }
            foreach (var boss in _bosses)
            {
                if (boss.IsDead) continue;
                var afflictions = boss.Afflictions;
                afflictions.ChillTicks = 0;
                afflictions.TickBurn();
                int amount = TakeOwed(afflictions, false);
                if (amount > 0 && !boss.Invulnerable) DamageBoss(boss, afflictions.BurnSource, amount, false);
                if (boss.IsDead) continue;
                afflictions.TickVenom();
                int bitten = TakeVenom(afflictions, false);
                if (bitten > 0 && !boss.Invulnerable) DamageBoss(boss, afflictions.VenomSource, bitten, false);
            }
            foreach (var player in _players)
            {
                if (player.IsDead) continue;
                var afflictions = player.Afflictions;
                afflictions.TickBurn();
                int amount = TakeOwed(afflictions, false);
                if (amount > 0) HurtPlayer(player, afflictions.BurnSource, amount, armor: false, dodge: false, kind: "화상");
                if (afflictions.PoisonTicks > 0 && --afflictions.PoisonTicks % Ticks(VenomSeconds) == 0 && !player.IsDead)
                {
                    afflictions.PoisonOwed += afflictions.PoisonBite;
                    int bite = (int)(afflictions.PoisonOwed + 0.001f);
                    afflictions.PoisonOwed -= bite;
                    if (bite > 0) HurtPlayer(player, afflictions.PoisonSource, bite, armor: false, dodge: false, kind: "독");
                }
                player.DarkRoom = Math.Min(player.Stats.MaxHealth * DarkLeechMost, player.DarkRoom + player.Stats.MaxHealth * DarkLeechMost * TickSeconds);
            }
        }

        // Reports the burn's damage when it is due (or the burn is over, or killed); returns whether it killed.
        bool ReportBurn(Afflictions afflictions, int targetId, bool dead)
        {
            int amount = TakeOwed(afflictions, dead);
            if (amount > 0) _events.Add(new SimEvent(SimEventType.Hit, afflictions.BurnSource, targetId, amount));
            return dead;
        }

        // The whole points of burn damage due now: every ReportTicks while it burns, keeping the fraction for the
        // next, and what is left, rounded, once it is over (or the target fell).
        int TakeOwed(Afflictions afflictions, bool now)
        {
            if (afflictions.BurnOwed <= 0) return 0;
            bool over = now || afflictions.BurnTicks <= 0;
            if (!over && Tick % ReportTicks != 0) return 0;
            int amount = over ? (int)MathF.Round(afflictions.BurnOwed) : (int)afflictions.BurnOwed;
            afflictions.BurnOwed = over ? 0 : afflictions.BurnOwed - amount;
            return amount;
        }

        // The same for venom.
        int TakeVenom(Afflictions afflictions, bool now)
        {
            if (afflictions.VenomOwed <= 0) return 0;
            bool over = now || afflictions.VenomTicks <= 0;
            if (!over && Tick % ReportTicks != 0) return 0;
            int amount = over ? (int)MathF.Round(afflictions.VenomOwed) : (int)afflictions.VenomOwed;
            afflictions.VenomOwed = over ? 0 : afflictions.VenomOwed - amount;
            return amount;
        }

        // A chilled monster skips some ticks altogether, moving and winding up more slowly.
        // Frost stacks skip one tick in five a stack; frozen, every tick (W1, 빙결술사).
        bool SkipsTick(Enemy enemy)
        {
            var afflictions = enemy.Afflictions;
            if (afflictions.Frozen || afflictions.Paralyzed || afflictions.Stunned) return true;
            int skip = Math.Max(afflictions.ChillTicks > 0 ? ChillSkip : 0, Math.Min(afflictions.FrostStacks, ChillSkip));
            // Slowed by time (World.Chrono.cs): the stronger of it and the cold.
            skip = Math.Max(skip, Math.Max(TimeSkip(enemy.Id), HobbleSkip(enemy.Id)));
            return Tick % ChillCycle < skip;
        }

        // A monster or boss whose attacks carry an element burns or chills the player it hits.
        void AfflictPlayer(Player player, int sourceId, int dealt)
        {
            var element = ElementOf(sourceId);
            if (element == SkillTag.None || player.IsDead || dealt <= 0) return;
            if (element == SkillTag.Fire) player.Afflictions.Burn(dealt * BurnShare, Ticks(BurnSeconds), sourceId);
            if (element == SkillTag.Cold) player.Afflictions.ChillTicks = Math.Max(player.Afflictions.ChillTicks, Ticks(PlayerChillSeconds));
            if (element == SkillTag.Lightning) player.Afflictions.ShockTicks = Math.Max(player.Afflictions.ShockTicks, Ticks(PlayerShockSeconds));
            if (element == SkillTag.Dark) player.Afflictions.WeakTicks = Math.Max(player.Afflictions.WeakTicks, Ticks(PlayerWeakSeconds));
            if (element == SkillTag.Holy) player.Afflictions.LitTicks = Math.Max(player.Afflictions.LitTicks, Ticks(PlayerLitSeconds));
            if (element == SkillTag.Poison) Venomed(player, dealt * BurnShare, sourceId);
        }

        // Poisoned by a poisonous blow: total over VenomStackSeconds, unless what poisons them already has more left.
        void Venomed(Player player, float total, int sourceId)
        {
            var afflictions = player.Afflictions;
            int every = Ticks(VenomSeconds), bites = Ticks(VenomStackSeconds) / every;
            if (total <= afflictions.PoisonBite * (afflictions.PoisonTicks / every)) return;
            afflictions.PoisonTicks = bites * every;
            afflictions.PoisonBite = total / bites;
            afflictions.PoisonSource = sourceId;
        }

        SkillTag ElementOf(int sourceId) =>
            FindEnemy(sourceId)?.Definition.Element ?? _bosses.FirstOrDefault(b => b.Id == sourceId)?.Definition.Element ?? SkillTag.None;

        // Standing in lava keeps a burn going: about LavaBurn a second while in it, and a little after.
        const float LavaBurn = 8;

        void BurnInLava(Player player)
        {
            if (player.IsDead || Map[TileMap.Cell(player.Position.X), TileMap.Cell(player.Position.Y)] != TileType.Lava) return;
            player.Afflictions.Burn(LavaBurn * ResistShare(player, SkillTag.Fire), TicksPerSecond, 0);
        }

        // The share of an element that comes through to the player: their own resistance and, inside a ward, the ward's.
        float ResistShare(Player player, SkillTag element, bool ultimate = false) =>
            player.Stats.ResistShare(element, ultimate, _wards.Count > 0 && Sheltered(player) ? WardResist : 0);

        // A blow less the player's resistance to its element, at least 1. A boss's ultimate counts half the resistance
        // (Docs/ElementRework.md 4.1).
        int Resisted(Player player, int amount, SkillTag element, HitKind kind)
        {
            if (element == SkillTag.None || amount <= 1) return amount;
            return Math.Max(1, (int)MathF.Round(amount * ResistShare(player, element, kind == HitKind.Ultimate || kind == HitKind.Doom)));
        }
    }
}
