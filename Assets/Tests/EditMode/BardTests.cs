using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The bard (W2b, Docs/ClassW2/bard.md): songs switched on give allies around damage, armor, speed or mending, one at a
    // time (two with 화음); a skill used on the beat adds to the beat and is stronger, one off it empties it.
    public class BardTests
    {
        static readonly ClassDefinition Bard = Classes.Shipped.Find("bard");
        static readonly ClassDefinition Warrior = Classes.Shipped.Find("warrior");
        static readonly MonsterDefinition Dummy = Monsters.Dummy;
        static readonly Vec2 East = new Vec2(1, 0);

        static World Room(int size = 30) =>
            new World(Maps.Room(size), TileMap.Center(size / 2, size / 2), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data);

        static void Run(World world, float seconds)
        {
            for (int i = 0; i < World.Ticks(seconds); i++)
            {
                world.Step();
                world.TakeEvents();
            }
        }

        // Steps to the beat (a whole second) or, off, to the middle between two.
        static void To(World world, bool beat)
        {
            while (World.OnBeat(world.Tick) != beat || (!beat && world.Tick % World.TicksPerSecond != 15) || (beat && world.Tick % World.TicksPerSecond != 0))
            {
                world.Step();
                world.TakeEvents();
            }
        }

        static Player With(World world, params string[] ids)
        {
            var player = world.AddPlayer("a", Gear.Wearing("copper_lute"), Bard);
            player.Experience = Leveling.TotalFor(45);
            World.TeachAll(player, SkillRules.MaxRank);
            var natural = ClassRules.AllSkillsFor(player.Classes);
            var order = ids.Select(id => natural.FindIndex(s => s.Id == id)).ToList();
            order.AddRange(Enumerable.Range(0, natural.Count).Where(i => !order.Contains(i) && !natural[i].IsPassive)
                .Take(ClassRules.SkillSlots - order.Count));
            player.ChangeKit(player.Classes, order);
            foreach (var skill in player.Skills) player.ClearCooldown(skill);
            player.Mana = 1000;
            player.Facing = East;
            // Taught everything, 화음 too; the tests that want one song at most forget it.
            Forget(player, "harmony");
            world.Step();
            return player;
        }

        static void Forget(Player player, string id)
        {
            player.SkillRanks.Remove(Classes.Skill(id));
            player.RefreshStats();
        }

        static int SlotOf(Player player, string id) => player.Skills.ToList().FindIndex(s => s.Id == id);

        static bool Use(World world, Player player, string id, Vec2? aim = null)
        {
            int slot = SlotOf(player, id);
            Assert.That(slot, Is.GreaterThanOrEqualTo(0), id + " in a slot");
            player.ClearCooldown(player.Skills[slot]);
            player.Mana = 1000;
            return world.UseSkill(player.Id, slot, aim ?? East * 3);
        }

        static Enemy Sturdy(World world, Vec2 at)
        {
            var dummy = world.SpawnEnemy(Dummy, at);
            dummy.Health = 1e6f;
            return dummy;
        }

        static bool Ultimate(World world, Player player, string id)
        {
            var skill = Classes.Skill(id);
            foreach (var other in Bard.Skills.Where(s => s.IsUltimate)) player.SkillRanks.Remove(other);
            player.SkillRanks[skill] = SkillRules.MaxRank;
            player.RefreshStats();
            player.UltimateCooldown = 0;
            player.Mana = 1000;
            Assert.AreSame(skill, player.Ultimate);
            return world.UseUltimate(player.Id, East);
        }

        static bool Graced(Player who, string key) => who.Graces.Any(g => g.Key == key);

        [Test]
        public void TheSheetHasTheSkillsAndTwoUltimatesAndTheBeat()
        {
            Assert.IsNotNull(Bard);
            Assert.AreEqual("음유시인", Bard.Name);
            Assert.AreEqual(ClassMechanics.Beat, Bard.Mechanic);
            Assert.AreEqual(13, Bard.Skills.Count);
            Assert.AreEqual(2, Bard.Skills.Count(s => s.IsUltimate));
            Assert.IsTrue(Bard.Skills.Single(s => s.Id == "harmony").IsPassive);
            Assert.IsTrue(SkillRuleNames.IsToggle(SkillRuleNames.WarSong));
            Assert.AreEqual("lute", Gear.Data.FindBase("copper_lute").Kind.Id);
        }

        [Test]
        public void TheBeatIsAWholeSecondAndALittleEitherSide()
        {
            Assert.IsTrue(World.OnBeat(0));
            Assert.IsTrue(World.OnBeat(World.BeatWindowTicks));
            Assert.IsTrue(World.OnBeat(World.TicksPerSecond - World.BeatWindowTicks));
            Assert.IsTrue(World.OnBeat(World.TicksPerSecond * 7));
            Assert.IsFalse(World.OnBeat(World.BeatWindowTicks + 1));
            Assert.IsFalse(World.OnBeat(15));
        }

        [Test]
        public void OnTheBeatCountsUpToFourAndOffItEmpties()
        {
            var world = Room();
            var bard = With(world, "sound_note");
            for (int i = 1; i <= 5; i++)
            {
                To(world, beat: true);
                Assert.IsTrue(Use(world, bard, "sound_note"));
                Assert.AreEqual(System.Math.Min(i, ClassMechanics.BeatMax), bard.MechanicValue);
            }
            To(world, beat: false);
            Assert.IsTrue(Use(world, bard, "sound_note"));
            Assert.AreEqual(0, bard.MechanicValue, "off the beat");
        }

        [Test]
        public void ASongOnTheBeatIsStrongerAndGivesAlliesAroundItsGrace()
        {
            var world = Room();
            var bard = With(world, "war_song");
            var near = world.AddPlayer("b", Gear.Wearing("copper_sword"), Warrior);
            var far = world.AddPlayer("c", Gear.Wearing("copper_sword"), Warrior);
            near.Position = bard.Position + East * 3;
            far.Position = bard.Position + East * 12;
            bard.MechanicValue = 2;
            To(world, beat: true);
            Assert.IsTrue(Use(world, bard, "war_song"));
            Assert.AreEqual(1 + 3 * World.BeatStep, bard.Bard.Songs.Single().Boost, 1e-4, "the third beat");
            Run(world, 1);
            string key = "song" + bard.Id + ":war_song";
            Assert.IsTrue(Graced(bard, key));
            Assert.IsTrue(Graced(near, key));
            Assert.IsFalse(Graced(far, key), "out of the song's reach");
            Assert.AreEqual(20, near.Graces.Single(g => g.Key == key).Modifiers[0].Value, 0.5f, "15% at 1.3");
            bard.Mana = 30;
            Run(world, 1);
            float singing = bard.Mana - 30;
            // Switched off for free: the grace runs out.
            Assert.IsTrue(world.UseSkill(bard.Id, SlotOf(bard, "war_song"), East));
            Run(world, 1);
            Assert.IsFalse(Graced(near, key));
            bard.Mana = 30;
            Run(world, 1);
            Assert.AreEqual(World.SongDrain, bard.Mana - 30 - singing, 0.2f, "a song costs mana a second");
            Assert.IsEmpty(bard.Bard.Songs);
        }

        [Test]
        public void OneSongAtATimeAndHarmonyMakesItTwo()
        {
            var world = Room();
            var bard = With(world, "war_song", "guard_song", "gale_song");
            Use(world, bard, "war_song");
            Use(world, bard, "guard_song");
            Assert.AreEqual(new[] { "guard_song" }, bard.Bard.Songs.Select(s => s.Rule).ToArray());
            Assert.IsFalse(bard.HasBuff(SlotOf(bard, "war_song")), "the older one stops");

            var world2 = Room();
            var other = With(world2, "war_song", "guard_song", "gale_song");
            World.TeachAll(other, SkillRules.MaxRank);
            Use(world2, other, "war_song");
            Use(world2, other, "guard_song");
            Use(world2, other, "gale_song");
            Assert.AreEqual(new[] { "guard_song", "gale_song" }, other.Bard.Songs.Select(s => s.Rule).ToArray(), "two with 화음");
        }

        [Test]
        public void DiscordLowersArmorAWhile()
        {
            var world = Room();
            var bard = With(world, "discord");
            var dummy = Sturdy(world, bard.Position + East * 2);
            Assert.AreEqual(10f, world.DiscordArmor(dummy.Id, 10f));
            Use(world, bard, "discord");
            Assert.AreEqual(10f * (1 - World.DiscordShare), world.DiscordArmor(dummy.Id, 10f), 1e-4);
            Run(world, 20);
            Assert.AreEqual(10f, world.DiscordArmor(dummy.Id, 10f), "worn off");
        }

        [Test]
        public void ALullabySleepsMonstersAndTheFirstBlowWakesThem()
        {
            var world = Room();
            var bard = With(world, "lullaby", "sound_note");
            var dummy = Sturdy(world, bard.Position + East * 2);
            To(world, beat: false);
            Use(world, bard, "lullaby");
            Assert.That(dummy.Afflictions.StunTicks, Is.GreaterThan(World.Ticks(2)));
            Run(world, 0.5f);
            Assert.That(dummy.Afflictions.StunTicks, Is.GreaterThan(0), "still asleep");
            Use(world, bard, "sound_note");
            Run(world, 1);
            Assert.AreEqual(0, dummy.Afflictions.StunTicks, "woken");
        }

        [Test]
        public void AnEchoJumpsFromOneMonsterToTheNext()
        {
            var world = Room();
            var bard = With(world, "echo");
            var dummies = Enumerable.Range(0, 5).Select(i => Sturdy(world, bard.Position + East * (2 + i * 1.5f))).ToList();
            world.TakeEvents();
            Assert.IsTrue(Use(world, bard, "echo", East * 2));
            var events = world.TakeEvents();
            int struck = dummies.Count(d => events.Any(e => e.Type == SimEventType.Hit && e.Target == d.Id));
            Assert.AreEqual(1 + bard.CountOf(bard.Skills[SlotOf(bard, "echo")]), struck, "the first and three jumps");
        }

        [Test]
        public void TheBalladAndTheGrandChorusBlessAllies()
        {
            var world = Room();
            var bard = With(world, "ballad");
            var ally = world.AddPlayer("b", Gear.Wearing("copper_sword"), Warrior);
            ally.Position = bard.Position + East * 3;
            Use(world, bard, "ballad", East * 3);
            Assert.IsTrue(Graced(ally, "ballad" + bard.Id));
            Assert.IsFalse(Graced(bard, "ballad" + bard.Id));

            ally.Position = bard.Position + East * 25;
            Assert.IsTrue(Ultimate(world, bard, "grand_chorus"));
            Assert.IsTrue(Graced(ally, "chorus" + bard.Id), "everyone, however far");
            Assert.IsTrue(Graced(bard, "chorus" + bard.Id));
        }

        [Test]
        public void TheRequiemStrikesOnEveryBeatAndLowersArmor()
        {
            var world = Room();
            var bard = With(world);
            var dummy = Sturdy(world, bard.Position + East * 3);
            float health = dummy.Health;
            Assert.IsTrue(Ultimate(world, bard, "requiem"));
            world.Step();
            Assert.Less(dummy.Health, health, "the first beat");
            Assert.AreEqual(10f * (1 - World.RequiemArmorShare), world.DiscordArmor(dummy.Id, 10f), 1e-4);
            float once = dummy.Health;
            Run(world, 1.1f);
            Assert.Less(dummy.Health, once, "the next beat");
            Run(world, 20);
            Assert.AreEqual(10f, world.DiscordArmor(dummy.Id, 10f), "over");
        }

        [Test]
        public void TheLutesArtStrikesAroundAndHeartensAllies()
        {
            var world = Room();
            var bard = With(world);
            var ally = world.AddPlayer("b", Gear.Wearing("copper_sword"), Warrior);
            ally.Position = bard.Position + East * 2;
            var dummy = Sturdy(world, bard.Position - East * 2);
            float health = dummy.Health;
            Assert.AreEqual(WeaponArtKind.Resound, Gear.Data.FindBase("copper_lute").Kind.Art.Kind);
            Assert.IsTrue(world.UseWeaponArt(bard.Id, East));
            Assert.Less(dummy.Health, health, "behind too");
            Assert.IsTrue(Graced(ally, "resound" + bard.Id));
        }
    }
}
