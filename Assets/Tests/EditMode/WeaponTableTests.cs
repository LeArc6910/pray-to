using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // Every kind of weapon from every source in every band, and the boss weapons' traits (Docs/WeaponTable.md).
    public class WeaponTableTests
    {
        static readonly LootData Data = Gear.Data;
        static readonly string[] Kinds = { "sword", "dagger", "gauntlet", "greatsword", "spear", "hammer", "bow", "crossbow", "gun", "cannon", "staff", "lute", "wand", "orb" };
        static readonly Vec2 Right = new Vec2(1, 0);
        static readonly MonsterDefinition Slime = Monsters.Shipped.Find("slime");

        static List<ItemBase> Table() => Data.Bases.Where(b => b.Slot == ItemSlot.Weapon && !b.IsPickaxe && !b.IsApart && !b.IsHidden).ToList();
        static int BandOf(ItemBase b) => DamageBands.BandOfLevel(b.Level);

        // The wear band a rift's weapon is for: its own level is the level it is worn at.
        static int WearBand(int level) => level >= 55 ? 7 : level >= 45 ? 6 : level >= 35 ? 5 : level >= 25 ? 4 : level >= 15 ? 3 : level >= 5 ? 2 : 1;

        [Test]
        public void EveryKindHasAWeaponFromEverySourceInEveryBand()
        {
            var table = Table();
            var missing = new List<string>();
            for (int band = 1; band <= DamageBands.Bands; band++)
            {
                foreach (string kind in Kinds)
                {
                    var of = table.Where(b => b.Kind.Id == kind).ToList();
                    if (!of.Any(b => BandOf(b) == band && !b.IsLegendary && b.Set != null)) missing.Add($"{band} {kind} hunting");
                    if (!of.Any(b => BandOf(b) == band && b.IsEliteUnique)) missing.Add($"{band} {kind} elite");
                    // No boss and no rift is that low (the user's leave, 2026-12-29).
                    if (band == 1) continue;
                    if (!of.Any(b => World.IsRiftSource(b.Legendary) && WearBand(b.RequiredLevel) == band)) missing.Add($"{band} {kind} rift");
                    if (!of.Any(b => b.Trait != null && BossBand(b) == band)) missing.Add($"{band} {kind} boss");
                }
            }
            CollectionAssert.IsEmpty(missing);
        }

        // Which band's bosses these are: 10 / 20 / 30 / 40 / 50 / 55 and over.
        static int BossBand(ItemBase b) => b.Level >= 55 ? 7 : BandOf(b);

        [Test]
        public void EverySetHasAWeaponOfEveryKindToMakeAndTheSameEffect()
        {
            foreach (var set in Data.Sets.Where(s => Data.Bases.Any(b => b.Set == s && !b.IsLegendary)))
            {
                // The scorpion's own first staff is a weapon apart.
                var weapons = set.WeaponsIn(Data).Where(w => !w.IsApart && !w.IsHidden).ToList();
                CollectionAssert.AreEquivalent(Kinds, weapons.Select(w => w.Kind.Id), set.Id);
                foreach (var weapon in weapons) Assert.IsTrue(Data.Recipes.Any(r => r.Item == weapon), weapon.Id);
                foreach (var weapon in weapons)
                {
                    var pieces = set.PiecesFor(Data, weapon.Kind);
                    Assert.AreEqual(6, pieces.Count, set.Id);
                    Assert.AreEqual(weapon.Kind.Id, pieces.Single(p => p.Slot == ItemSlot.Weapon).Kind.Id, weapon.Id);
                }
            }
        }

        [Test]
        public void EveryBossHasOneTraitOfItsOwn()
        {
            var byBoss = Data.Bases.Where(b => b.Trait != null).GroupBy(b => b.Legendary).ToList();
            CollectionAssert.AreEquivalent(Bosses.Shipped.Fights.Select(b => b.Id), byBoss.Select(g => g.Key));
            foreach (var boss in byBoss) Assert.AreEqual(1, boss.Select(b => b.Trait.Value.Kind).Distinct().Count(), boss.Key);
            Assert.AreEqual(byBoss.Count, byBoss.Select(g => g.First().Trait.Value.Kind).Distinct().Count(), "no two bosses share one");
            foreach (var weapon in Table().Where(b => Bosses.Shipped.Fights.Any(f => f.Id == b.Legendary))) Assert.IsNotNull(weapon.Trait, weapon.Id);
        }

        [Test]
        public void NoTwoWeaponsShareAName()
        {
            CollectionAssert.IsEmpty(Table().GroupBy(b => b.Name).Where(g => g.Count() > 1).Select(g => g.Key));
        }

        [Test]
        public void TheWeaponsApartTookThePlacesOfTheElementalOnes()
        {
            var apart = Data.Bases.Where(b => b.IsApart).ToList();
            CollectionAssert.AreEquivalent(OldWeapons.Ids.Select(OldWeapons.NowCalled), apart.Select(b => b.Id), "nineteen for nineteen");
            Assert.AreEqual(19, apart.Count);
            Assert.IsTrue(apart.All(b => b.Trait == null), "a boss's trait is on its table weapons");
            foreach (string id in OldWeapons.Ids) Assert.IsNull(Data.Bases.FirstOrDefault(b => b.Id == id), id + " is gone");
            foreach (var weapon in apart)
                Assert.IsTrue(weapon.Weight > 0 || weapon.IsLegendary || Data.Recipes.Any(r => r.Item == weapon), weapon.Id + " is still had somewhere");
            Assert.IsTrue(Data.FindBase("iron_spear").IsHidden, "the ore weapon of a hidden kind stays put away");
            Assert.IsFalse(Data.FindBase("beetle_weapon_spear").IsHidden);
        }

        // The user's rule of 2027-01-02: no weapon comes with an element; the smith puts one on (Docs/ElementRework.md 4.4).
        [Test]
        public void NoWeaponHasAnElementOfItsOwn()
        {
            foreach (var weapon in Data.Bases.Where(b => b.Slot == ItemSlot.Weapon))
            {
                Assert.AreEqual(SkillTag.None, World.ElementsOf(weapon.Tags), weapon.Id);
                foreach (var range in weapon.Implicits)
                {
                    Assert.AreEqual(SkillTag.None, World.ElementOfAdded(range.Stat), weapon.Id);
                    Assert.AreEqual(SkillTag.None, World.ElementsOf(range.Tags), weapon.Id);
                }
            }
        }

        [Test]
        public void ALoneBossGivesTheKindInHandMoreOften()
        {
            var generator = new LootGenerator(Data);
            var random = new GameRandom(4);
            var warden = generator.WeaponsOf("cave_warden");
            Assert.AreEqual(14, warden.Count);
            var bow = Data.FindBase("iron_bow").Kind;
            int bows = Enumerable.Range(0, 3600).Count(_ => LootGenerator.PickWeapon(warden, bow, random).Kind.Id == "bow");
            // Six in eighteen.
            Assert.That(bows, Is.InRange(1050, 1350));
            var queen = generator.WeaponsOf("crystal_queen");
            bows = Enumerable.Range(0, 4000).Count(_ => LootGenerator.PickWeapon(queen, bow, random).Kind.Id == "bow");
            Assert.That(bows / 4000f, Is.EqualTo(1f / queen.Count).Within(0.04f), "a boss that shares its band gives each alike");
        }

        [Test]
        public void ATraitEventCarriesItsKindPhaseAndSize()
        {
            foreach (GearEffectKind kind in Enum.GetValues(typeof(GearEffectKind)))
            {
                if (kind < GearEffect.FirstTrait) continue;
                foreach (TraitPhase phase in Enum.GetValues(typeof(TraitPhase)))
                {
                    int amount = World.TraitAmount(kind, phase, 63);
                    Assert.LessOrEqual(amount, short.MaxValue, "it is sent as a short");
                    Assert.AreEqual(kind, World.TraitKindOf(amount));
                    Assert.AreEqual(phase, World.TraitPhaseOf(amount));
                    Assert.AreEqual(63, World.TraitSizeOf(amount), 0.13f);
                }
            }
        }

        // ---- The traits, each in a room of its own ----

        sealed class Bout
        {
            public World World;
            public Player Player;
            public List<SimEvent> Events = new List<SimEvent>();
            readonly Dictionary<int, Vec2> _places = new Dictionary<int, Vec2>();

            public Bout(string weapon) : this(Data, Gear.Wearing(weapon)) { }

            public Bout(LootData data, Equipment wearing)
            {
                World = new World(Maps.Room(40), TileMap.Center(20, 20), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, data);
                Player = World.AddPlayer("a", wearing);
                World.MonstersHold = true;
                World.MovePlayer(Player.Id, Player.Position, Right, 1);
                Player.Facing = Right;
            }

            public Enemy Put(float x, float y = 0)
            {
                var slime = World.SpawnEnemy(Slime, Player.Position + new Vec2(x, y));
                slime.Health = slime.MaxHealth = 1_000_000_000;
                _places[slime.Id] = slime.Position;
                return slime;
            }

            public void Run(float seconds, bool attack = true, Action<int> each = null)
            {
                World.SetAttacking(Player.Id, attack);
                for (int i = 0; i < seconds * World.TicksPerSecond; i++)
                {
                    each?.Invoke(i);
                    Player.Facing = Right;
                    World.Step();
                    Events.AddRange(World.TakeEvents());
                    foreach (var enemy in World.Enemies) if (_places.TryGetValue(enemy.Id, out var at)) enemy.Position = at;
                }
            }

            // Winding up its own blow, or idle, for as long as this is said each tick.
            public static void Wind(Enemy enemy, bool winding)
            {
                enemy.ReadyAt ??= new long[MonsterAttackSheet.MaxAttacks + 1];
                enemy.Used ??= new bool[MonsterAttackSheet.MaxAttacks + 1];
                enemy.Attack = enemy.Definition.Attacks.First(a => a.Shape == MonsterAttackShape.Strike || a.Shape == MonsterAttackShape.Slam || a.Shape == MonsterAttackShape.Sweep || a.Shape == MonsterAttackShape.Thrust);
                (enemy.State, enemy.StateTicks) = (winding ? EnemyState.Windup : EnemyState.Idle, 100);
            }

            public int Count(TraitPhase phase) => Events.Count(e => e.Type == SimEventType.Trait && World.TraitPhaseOf(e.Amount) == phase);
            public List<SimEvent> Blows(Enemy on = null) => Events.Where(e => e.Type == SimEventType.Hit && e.Cause == World.TraitCause && (on == null || e.Target == on.Id)).ToList();
            public List<SimEvent> Basics(Enemy on) => Events.Where(e => e.Type == SimEventType.Hit && e.Cause == 0 && e.Target == on.Id).ToList();
        }

        [Test]
        public void EveryBossWeaponsTraitComesOut()
        {
            foreach (var weapon in Data.Bases.Where(b => b.Trait != null)) ComesOut(new Bout(weapon.Id), weapon, weapon.Id);
        }

        static void ComesOut(Bout bout, ItemBase weapon, string name)
        {
            bout.Put(weapon.Kind.Attack.Shoots ? 4 : 1.1f);
            bout.Put(weapon.Kind.Attack.Shoots ? 5.2f : 2.3f);
            bout.Run(12, each: tick =>
            {
                if (tick % 60 == 30) bout.World.TraitHurt(bout.Player);
                if (tick % 100 == 50) bout.World.Roll(bout.Player.Id, new Vec2(0, tick % 200 == 50 ? 1 : -1));
                foreach (var enemy in bout.World.Enemies) Bout.Wind(enemy, tick % 60 < 20);
                // Steps on the spot, for the walker's.
                if (tick % 100 < 40) bout.Player.Position += new Vec2(0, tick % 2 == 0 ? 0.2f : -0.2f);
            });
            Assert.IsTrue(bout.Events.Any(e => e.Type == SimEventType.Trait), name);
            if (weapon.Trait.Value.Kind != GearEffectKind.TraitGnaw) Assert.IsNotEmpty(bout.Blows(), name);
        }

        // Every trait on a gun, a cannon and a crossbow, those no boss gives one of included (Docs/RangedExpansion.md).
        [TestCase("gun")]
        [TestCase("cannon")]
        [TestCase("crossbow")]
        public void EveryTraitWorksOnEveryNewRangedWeapon(string kind)
        {
            var data = ShippedLoot.Load();
            var weapon = data.FindBase("cave_warden_" + kind);
            var traits = data.Bases.Where(b => b.Trait != null).GroupBy(b => b.Trait.Value.Kind).Select(g => g.First().Effects).ToList();
            Assert.AreEqual(21, traits.Count);
            // Crits often enough for the echo, which only a crit wakes, from the slowest of them.
            foreach (var effects in traits)
            {
                weapon.Effects = effects;
                var wearing = new Equipment();
                wearing.Equip(new Item(weapon, 60, Rarity.Legendary, weapon.Implicits.Select(r => new Modifier(r.Stat, r.Kind, r.Min, r.Tags)).Append(new Modifier(StatType.CritChance, ModifierKind.Flat, 30)).ToList(), new ItemAffix[0], 0));
                ComesOut(new Bout(data, wearing), weapon, $"{kind} {effects[0].Kind}");
            }
        }

        [Test]
        public void WithoutABossWeaponNothingOfTheKindHappens()
        {
            var bout = new Bout("iron_sword");
            bout.Put(1.1f);
            bout.Run(4);
            Assert.IsEmpty(bout.Blows());
            Assert.IsNull(bout.Player.Trait);
        }

        [Test]
        public void TheWardensWaveRunsPastTheReachOfTheSword()
        {
            var bout = new Bout("cave_warden_sword");
            bout.Put(1.1f);
            var far = bout.Put(4.5f);
            var side = bout.Put(3, 3);
            bout.Run(4);
            Assert.IsNotEmpty(bout.Blows(far));
            Assert.IsEmpty(bout.Basics(far));
            Assert.IsEmpty(bout.Blows(side), "it runs straight");
        }

        [Test]
        public void TheQueensSeedBurstsAtTheNextBlow()
        {
            var bout = new Bout("crystal_queen_bow");
            var target = bout.Put(3);
            bout.Run(6);
            int marks = bout.Count(TraitPhase.Mark), bursts = bout.Count(TraitPhase.Strike);
            Assert.Greater(bursts, 1);
            Assert.That(marks - bursts, Is.InRange(0, 1), "a seed, then its burst");
        }

        [Test]
        public void MorguesPlagueBurstsAtTheFifthHit()
        {
            var bout = new Bout("mad_general_sword");
            var target = bout.Put(1.1f);
            bout.Run(6);
            Assert.AreEqual(bout.Basics(target).Count / 5, bout.Count(TraitPhase.Strike));
        }

        [Test]
        public void TheTideStrikesGoingAndComing()
        {
            var bout = new Bout("tide_serpent_spear");
            bout.Put(1.1f);
            var far = bout.Put(3.4f, 0.8f);
            bout.Run(6);
            int tides = bout.Count(TraitPhase.Strike);
            Assert.Greater(tides, 0);
            Assert.That(bout.Blows(far).Count, Is.GreaterThan(tides), "each goes over it twice");
        }

        [Test]
        public void TheVoidLordsAfterimageFollowsACriticalHitOnly()
        {
            var bout = new Bout("void_lord_gauntlet");
            var target = bout.Put(1.1f);
            bout.Run(12);
            int criticals = bout.Basics(target).Count(e => e.Critical);
            Assert.Greater(criticals, 0);
            Assert.That(bout.Blows(target).Count, Is.InRange(criticals - 2, criticals));
        }

        [Test]
        public void ArachnesThreadTiesASecondEnemy()
        {
            var bout = new Bout("silk_mother_dagger");
            var near = bout.Put(1.0f);
            var far = bout.Put(4.5f, 1);
            bout.Run(3);
            Assert.IsNotEmpty(bout.Blows(far));
            Assert.IsEmpty(bout.Basics(far));
            Assert.IsEmpty(bout.Blows(near), "the one struck pays only when alone");
        }

        [Test]
        public void TheHydrasHeadsComeRightAfterARoll()
        {
            var bout = new Bout("black_hydra_gauntlet");
            var target = bout.Put(1.1f);
            bout.Run(3);
            Assert.AreEqual(0, bout.Count(TraitPhase.Strike));
            var home = bout.Player.Position;
            Assert.IsTrue(bout.World.Roll(bout.Player.Id, new Vec2(0, 1)));
            bout.Run(2, each: _ => bout.Player.Position = home);
            Assert.AreEqual(3, bout.Count(TraitPhase.Strike), "three heads, once");
            Assert.AreEqual(3, bout.Blows(target).Count);
        }

        [Test]
        public void TheTitansHeatFillsAtRest()
        {
            var bout = new Bout("lava_titan_hammer");
            bout.Put(1.1f);
            bout.Run(1.5f, attack: false);
            bout.Run(0.6f);
            Assert.AreEqual(1, bout.Count(TraitPhase.Strike), "the first blow after a rest pours it out");
        }

        [Test]
        public void TheKnightsGrudgeWaitsForAWound()
        {
            var bout = new Bout("black_knight_sword");
            bout.Put(1.1f);
            bout.Run(3);
            Assert.AreEqual(0, bout.Count(TraitPhase.Strike));
            bout.World.TraitHurt(bout.Player);
            bout.Run(2);
            Assert.AreEqual(1, bout.Count(TraitPhase.Strike));
        }

        [Test]
        public void TheSamuraiCutsWhatIsAboutToStrike()
        {
            var bout = new Bout("shrine_samurai_dagger");
            var target = bout.Put(1.1f);
            bout.Run(3, each: _ => Bout.Wind(target, false));
            Assert.AreEqual(0, bout.Count(TraitPhase.Strike));
            bout.Run(1.5f, each: _ => Bout.Wind(target, true));
            Assert.AreEqual(1, bout.Count(TraitPhase.Strike));
        }

        [Test]
        public void TheEatersGnawingGrowsOnOneTarget()
        {
            var bout = new Bout("vein_eater_sword");
            var target = bout.Put(1.1f);
            bout.Run(12);
            // Only plain blows of one place in the combo are told apart by it: the average of the first two against the last ten.
            var hits = bout.Basics(target).Where(e => !e.Critical).Select(e => e.Amount).ToList();
            Assert.Greater(hits.Skip(hits.Count - 9).Average(), hits.Take(3).Average() * 1.1);
        }

        [Test]
        public void TheColossusStandsFirm()
        {
            var bout = new Bout("royal_colossus_gauntlet");
            bout.Put(1.1f);
            var home = bout.Player.Position;
            bout.Run(3, each: tick => bout.Player.Position = home + new Vec2(0, tick % 2 * 0.1f));
            Assert.AreEqual(0, bout.Count(TraitPhase.Strike), "not on the move");
            bout.Run(2);
            Assert.Greater(bout.Count(TraitPhase.Strike), 0);
        }

        [Test]
        public void TheKingsSentenceFallsWhenItsTimeIsUp()
        {
            var bout = new Bout("old_demon_king_hammer");
            var target = bout.Put(1.1f);
            bout.Run(2.5f);
            Assert.AreEqual(1, bout.Count(TraitPhase.Mark));
            Assert.IsEmpty(bout.Blows());
            bout.Run(1.5f);
            Assert.AreEqual(1, bout.Blows(target).Count);
        }

        [Test]
        public void TheDragonsStarFallsAWhileAfterTheFinisher()
        {
            var bout = new Bout("red_dragon_wand");
            bout.Put(3);
            bout.Run(4);
            int first = bout.Events.FindIndex(e => e.Type == SimEventType.Trait && World.TraitPhaseOf(e.Amount) == TraitPhase.Start);
            int landed = bout.Events.FindIndex(e => e.Type == SimEventType.Trait && World.TraitPhaseOf(e.Amount) == TraitPhase.Strike);
            Assert.That(first, Is.GreaterThanOrEqualTo(0).And.LessThan(landed));
        }

        [Test]
        public void ATraitsBlowSetsNoOtherOff()
        {
            // The skills' and the traits' own hits leave the count alone: the plague comes of basic hits only.
            var bout = new Bout("mad_general_sword");
            for (int i = 0; i < 3; i++) bout.Put(1.1f, (i - 1) * 0.5f);
            bout.Run(6);
            int swings = bout.Events.Count(e => e.Type == SimEventType.Attack);
            Assert.That(bout.Count(TraitPhase.Strike), Is.LessThanOrEqualTo(swings / 5 + 1));
        }

        [Test]
        public void AnotherWeaponClearsTheTrait()
        {
            var bout = new Bout("mad_general_sword");
            bout.Player.Equipment.EquipSpare(Gear.Plain("iron_sword"));
            bout.Put(1.1f);
            bout.Run(1);
            Assert.IsNotNull(bout.Player.Trait);
            Assert.IsTrue(bout.World.SwapWeapons(bout.Player.Id));
            bout.Run(0.5f);
            // It is the spare one now, and does nothing from there.
            Assert.IsNull(bout.Player.Trait);
            bout.Events.Clear();
            bout.Run(6);
            Assert.IsEmpty(bout.Blows());
        }
    }
}
