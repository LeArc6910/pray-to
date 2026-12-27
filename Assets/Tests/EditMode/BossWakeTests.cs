using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // What wakes a boss (A3, Docs/BossArenas.md 3절, World.BossWake): its arenas.csv wake rule, decided on the host;
    // and who fights it (Docs/BossEncounters.md 2절): those at its arena as it wakes, behind its fog wall.
    public class BossWakeTests
    {
        static readonly Vec2 Home = TileMap.Center(30, 30);
        const float Radius = 10;

        // The rows these bosses had before their gimmicks (BE3, Docs/BossEncounters.md): the old wakes stay in the
        // code for bosses to come, so they are tried on these.
        const string OldRows = "boss,arena,appear,entrance,seconds,again,title,say,fall,shape,wake,trigger,offer,lair\n"
            + "cave_warden,Ruin,Wait,Awaken,4.2,1.4,무너진 신전의 파수꾼,,,Pillars,Threshold,,,\n"
            + "crystal_queen,Nest,Descend,Cocoon,3.6,1.4,수정 둥지의 여왕,,,Pillars,Trigger,3,,\n"
            + "void_lord,Altar,Summon,Rift,3.8,1.2,제단이 부른 것,,,Ring,Summon,,void_essence,yes\n"
            + "tide_serpent,Flooded,Lurk,Surface,3.6,1.2,잠긴 홀의 주인,,,Islands,Roam,,,\n"
            + "antlion,Pit,Lurk,Ambush,3.8,1.3,모래 구덩이의 턱,,,Funnel,Ambush,,,\n"
            + "mad_general,Warcamp,March,Kneel,3.8,1.1,끝나지 않은 전쟁,,,Gorge,Trigger,3,,\n";

        static BossData _old;

        // The staged bosses with their old wakes.
        internal static BossData Old
        {
            get
            {
                if (_old != null) return _old;
                string Read(string file) => System.IO.File.ReadAllText(RepoFile.Find("Assets/_Project/Data/Bosses/" + file));
                var data = Bosses.Parse(Read(BossSheet.BossesFile), Read(BossSheet.AttacksFile));
                var arenas = ArenaSheet.Parse(OldRows, data);
                Assert.IsTrue(arenas.Success, string.Join("\n", arenas.Errors));
                return _old = data;
            }
        }

        static (World World, Boss Boss, Player Player) Arena(string bossId, WorldConfig config = null)
        {
            var world = new World(Maps.Room(60), TileMap.Center(30, 3), Monsters.Shipped, 1, config ?? new WorldConfig { EnemyTarget = 0 }, Gear.Data);
            var boss = world.PlaceBoss(Old.Find(bossId), Home, Radius);
            var player = world.AddPlayer("a", null);
            player.Position = TileMap.Center(30, 3);
            return (world, boss, player);
        }

        static void Run(World world, float seconds)
        {
            for (int i = 0; i < World.Ticks(seconds); i++) world.Step();
        }

        [Test]
        public void TheSheetGivesEachBossItsWake()
        {
            // The field six wake to their gimmicks (BE3, Docs/BossEncounters.md 3절), each with the story step that
            // tells of it.
            void Is(string boss, string steps, int clue)
            {
                var arena = Bosses.Staged.Find(boss).Arena;
                Assert.AreEqual(BossWake.Gimmick, arena.Wake, boss);
                Assert.AreEqual(steps, string.Join(">", arena.Steps.Select(s => s.Kind.ToString().ToLowerInvariant() + ":" + (s.Item.Length > 0 ? s.Item : s.Count.ToString()) + (s.Ordered ? ":order" : ""))), boss);
                Assert.AreEqual(clue, arena.Clue, boss);
            }
            Is("cave_warden", "plates:4", 2);
            Is("crystal_queen", "strike:4>props:3", 6);
            Is("tide_serpent", "light:3", 34);
            Is("antlion", "bait:miner_bait", 16);
            Is("mad_general", "duel:3>props:3", 20);
            Is("shrine_samurai", "light:5:order>strike:1", 36);
            // And the lair six (BE4); the black knight's and the silk mother's story steps are not yet written.
            Is("crown_wraith", "light:4:order", 23);
            Is("lava_titan", "wedge:4", 29);
            Is("vein_eater", "props:3", 35);
            Is("void_lord", "light:3", 32);
            Is("black_knight", "duel:3", 0);
            Is("silk_mother", "props:4", 0);
            // The pair at the black gate stand frozen till someone steps over their door (EB1).
            Assert.AreEqual(BossWake.Threshold, Bosses.Staged.Find("gate_twins").Arena.Wake);
            Assert.AreEqual(0, Bosses.Staged.Fights.Count(b => b.Arena.Wake == BossWake.Near), "none waits to be walked up to as before");
        }

        [Test]
        public void EachCluesStepTellsItsGimmick()
        {
            // BE6 (Docs/BossEncounters.md 4절): the step that gives a boss's clue sends one at that boss, and its hint
            // says what the first step of the gimmick asks.
            string Verb(GimmickKind kind) => kind switch
            {
                GimmickKind.Plates => "밟",
                GimmickKind.Light => "켜",
                GimmickKind.Strike => "울리",
                GimmickKind.Bait => "미끼",
                GimmickKind.Duel => "이기",
                GimmickKind.Wedge => "캐",
                GimmickKind.Dawn => "새벽",
                GimmickKind.Memories => "만지",
                _ => "",
            };
            int told = 0;
            // The apostle's own step waits for the one fight before it (steps 63 and 64): the story is not written that far yet.
            Assert.IsNull(Tales.Shipped.Step(Bosses.Staged.Find("fallen_apostle").Arena.Clue - 1), "written now: drop the exception");
            foreach (var boss in Bosses.Staged.Fights.Where(b => b.Arena?.Clue > 0 && b.Id != "fallen_apostle"))
            {
                var step = Tales.Shipped.Step(boss.Arena.Clue - 1); // the sheet numbers its steps from 1
                Assert.IsNotNull(step, boss.Id);
                Assert.AreEqual(StoryGoal.Boss, step.Goal, boss.Id);
                Assert.AreEqual(boss.Id, step.Boss, boss.Id);
                Assert.Greater(step.Lines.Count, 2, boss.Id);
                told++;
                if (boss.Arena.Wake == BossWake.Threshold) continue; // it wakes as you step in: nothing to be told of
                var first = boss.Arena.Steps[0].Kind;
                string verb = first == GimmickKind.Props ? "캐" : Verb(first);
                StringAssert.Contains(verb, step.Hint, boss.Id);
                if (step.Rumor.Length > 0) StringAssert.Contains(verb, step.Rumor, boss.Id + " (hearsay)");
            }
            Assert.AreEqual(14, told, "the field six and the eight lairs whose steps are written");
        }

        [Test]
        public void AClueIsHeardOnTheWayTheStoryWent()
        {
            // The sheet's step 34 (the serpent) sits between 22 and 23 by next: one on 23 has passed it though its row
            // comes later. Step 16 (the antlion) is a side story's: heard once that story is open and the step taken.
            var story = Tales.Shipped;
            var none = new Dictionary<string, int>();
            var noneTaken = new HashSet<string>();
            var noChoices = new Dictionary<int, int>();
            Assert.AreEqual(33, story.Step(21).Next, "22 leads to 34");
            Assert.IsFalse(story.Heard(33, 21, true, none, noneTaken, noChoices), "on 22");
            Assert.IsFalse(story.Heard(33, 33, false, none, noneTaken, noChoices), "given 34, not taken");
            Assert.IsTrue(story.Heard(33, 33, true, none, noneTaken, noChoices), "taken");
            Assert.IsTrue(story.Heard(33, 22, false, none, noneTaken, noChoices), "past it, on 23");
            Assert.IsFalse(story.Heard(1, 0, true, none, noneTaken, noChoices), "the warden's step 2, on 1");
            Assert.IsTrue(story.Heard(1, 1, true, none, noneTaken, noChoices));

            var side = story.Step(15);
            Assert.AreEqual("antlion", side.Boss, "16 sends one at the antlion");
            var chain = story.Chain(side.Chain);
            int open = 32; // the main story near its end, every side story open
            Assert.IsFalse(story.Heard(15, chain.After - 1, false, none, noneTaken, noChoices), "the side story not yet open");
            var on = new Dictionary<string, int> { [chain.Id] = 15 };
            Assert.IsFalse(story.Heard(15, open, false, on, noneTaken, noChoices));
            Assert.IsTrue(story.Heard(15, open, false, on, new HashSet<string> { chain.Id }, noChoices));
            Assert.IsTrue(story.Heard(15, open, false, new Dictionary<string, int> { [chain.Id] = 16 }, noneTaken, noChoices), "past it");

            // In a world: the order marks and lair doors go by it.
            var world = new World(Maps.Room(20), TileMap.Center(10, 3), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data);
            world.SetStory(story, System.Array.Empty<PlaceSite>());
            var player = world.AddPlayer("a", null);
            var serpent = Bosses.Staged.Find("tide_serpent");
            player.JourneyStep = 21;
            player.JourneyTaken = true;
            Assert.IsFalse(world.KnowsClue(player, serpent));
            player.JourneyStep = 22;
            player.JourneyTaken = false;
            Assert.IsTrue(world.KnowsClue(player, serpent), "on 23, past 34");
        }

        [Test]
        public void TheAntlionsBaitIsGivenAndMade()
        {
            Assert.IsNotNull(Gear.Data.FindMaterial("miner_bait"));
            Assert.IsTrue(Gear.Data.Recipes.Any(r => r.Id == "miner_bait"), "a workbench recipe, should the bait run out");
        }

        [Test]
        public void TheWardenRisesAsOneStepsOverTheThreshold()
        {
            var (world, boss, player) = Arena("cave_warden");
            player.Position = Home + new Vec2(0, -(Radius - 1));
            Run(world, 0.3f);
            Assert.AreEqual(BossState.Dormant, boss.State, "on the edge, not over it");
            player.Position = Home + new Vec2(0, -(Radius - 3));
            Run(world, 0.2f);
            Assert.AreNotEqual(BossState.Dormant, boss.State);
        }

        [Test]
        public void TheAntlionLiesHiddenUntilSomeonePassesItsMiddle()
        {
            var (world, boss, player) = Arena("antlion");
            player.Position = Home + new Vec2(6, 0);
            Run(world, 0.5f);
            Assert.AreEqual(BossState.Dormant, boss.State, "well inside, but not by it");
            player.Position = Home + new Vec2(0, -(World.AmbushReach + 0.5f));
            Run(world, 0.2f);
            Assert.AreNotEqual(BossState.Dormant, boss.State);
        }

        [Test]
        public void TheQueenComesWhenHerEggsAreBroken()
        {
            var (world, boss, player) = Arena("crystal_queen");
            var eggs = world.Props.Where(p => p.Owner == boss.Id && p.Wakes).ToList();
            Assert.AreEqual(3, eggs.Count);
            Assert.IsTrue(eggs.All(e => e.Kind == PropKind.Egg && e.Breakable && boss.Arena.Holds(e.Position, 0)));
            player.Position = Home + new Vec2(0, -4);
            Run(world, 0.5f);
            Assert.AreEqual(BossState.Dormant, boss.State, "walking in is not enough");
            world.ForceBreak(eggs[0]);
            world.ForceBreak(eggs[1]);
            Run(world, 0.2f);
            Assert.AreEqual(BossState.Dormant, boss.State);
            Assert.AreEqual(1, world.TriggersLeft(boss));
            world.ForceBreak(eggs[2]);
            Run(world, 0.2f);
            Assert.AreNotEqual(BossState.Dormant, boss.State);
            Assert.AreEqual(0, world.TriggersLeft(boss), "the eggs are gone once it fights");
        }

        [Test]
        public void SetBackToSleepItsThingsStandAgain()
        {
            var (world, boss, player) = Arena("mad_general");
            player.Position = Home + new Vec2(0, -4);
            foreach (var banner in world.Props.Where(p => p.Owner == boss.Id && p.Wakes).ToList()) world.ForceBreak(banner);
            Run(world, 0.2f);
            Assert.AreNotEqual(BossState.Dormant, boss.State, "the banners down, Morg marches");
            player.Position = TileMap.Center(30, 3);
            Run(world, 0.1f);
            Assert.AreEqual(BossState.Dormant, boss.State, "its one fighter gone, it goes back at once");
            Assert.AreEqual(3, world.TriggersLeft(boss));
            Assert.IsTrue(world.Props.Where(p => p.Owner == boss.Id && p.Wakes).All(p => p.Kind == PropKind.Banner));
        }

        [Test]
        public void TheVoidLordIsCalledAtItsAltarFreeTheFirstTimeThenForAnOffering()
        {
            var (world, boss, player) = Arena("void_lord");
            player.Position = Home + new Vec2(0, -1.5f);
            Run(world, 1);
            Assert.AreEqual(BossState.Dormant, boss.State, "standing at the altar calls nothing");
            player.Position = Home + new Vec2(0, -8);
            Assert.IsFalse(world.Offer(player.Id, boss.Id), "too far");
            player.Position = Home + new Vec2(0, -(World.AltarReach - 0.2f));
            Assert.IsTrue(world.Offer(player.Id, boss.Id), "the first calling asks nothing");
            Assert.AreNotEqual(BossState.Dormant, boss.State);

            // Gone back to sleep, it now asks its essence.
            player.Position = TileMap.Center(30, 3);
            Run(world, 7);
            Assert.AreEqual(BossState.Dormant, boss.State);
            player.Position = Home + new Vec2(0, -2);
            Assert.IsFalse(world.Offer(player.Id, boss.Id), "nothing to lay on it");
            var essence = Gear.Data.FindMaterial("void_essence");
            player.Inventory.AddMaterial(essence, 2);
            Assert.IsTrue(world.Offer(player.Id, boss.Id));
            Assert.AreEqual(1, player.Inventory.CountOf(essence));
            Assert.IsFalse(world.Offer(player.Id, boss.Id), "awake already");
        }

        [Test]
        public void TheSerpentGoesRoundItsGroundAndWakesWhenItSeesSomeone()
        {
            var (world, boss, player) = Arena("tide_serpent");
            var start = boss.Position;
            Run(world, 3);
            Assert.AreEqual(BossState.Dormant, boss.State);
            Assert.Greater(Vec2.Distance(boss.Position, start), 1, "it roams asleep");
            Assert.IsTrue(boss.Arena.Holds(boss.Position, 0));
            player.Position = boss.Position + new Vec2(0, -(World.RoamSight - 1));
            if (!boss.Arena.Holds(player.Position, 0)) player.Position = boss.Arena.Keep(player.Position, 1);
            Run(world, 0.2f);
            Assert.AreNotEqual(BossState.Dormant, boss.State);
        }

        [Test]
        public void AsleepABlowNeitherWakesNorHurtsIt()
        {
            var (world, boss, player) = Arena("crystal_queen");
            player.Position = boss.Position + new Vec2(0, -(boss.Definition.Radius + 0.6f));
            player.Facing = new Vec2(0, 1);
            world.SetAttacking(player.Id, true);
            Run(world, 1);
            Assert.AreEqual(BossState.Dormant, boss.State);
            Assert.IsTrue(boss.Invulnerable);
            world.Hurt(boss, player, 100);
            Assert.AreEqual(boss.MaxHealth, boss.Health);
        }

        [Test]
        public void ItsFightersAreThoseAtItsArenaAsItWakesAndOthersMeetItsWall()
        {
            var (world, boss, player) = Arena("cave_warden");
            var far = world.AddPlayer("b", null);
            far.Position = TileMap.Center(30, 3);
            player.Position = Home + new Vec2(0, -4);
            Run(world, 0.2f);
            Assert.AreNotEqual(BossState.Dormant, boss.State);
            Assert.AreEqual(boss.Definition.Health, boss.MaxHealth, 0.5f, "counted for the one at its arena only");
            float health = boss.Health;

            // The other comes late: put back outside its wall, told so, its blow lost; the health stays.
            far.Position = Home + new Vec2(2, -4);
            var events = new System.Collections.Generic.List<SimEvent>();
            for (int i = 0; i < World.Ticks(0.2f); i++)
            {
                world.Step();
                events.AddRange(world.TakeEvents());
            }
            Assert.IsFalse(boss.Arena.Holds(far.Position, 0), "kept off its ground");
            Assert.IsTrue(events.Any(e => e.Type == SimEventType.BossShut && e.Target == far.Id));
            Assert.AreEqual(boss.Definition.Health, boss.MaxHealth, 0.5f);
            boss.State = BossState.Recover;
            world.Hurt(boss, far, 100);
            Assert.AreEqual(health, boss.Health, "a blow from beyond the wall dies on it");

            // Its one fighter walks off: that is the end of it, set back at once, whole.
            player.Position = TileMap.Center(30, 3);
            Run(world, 0.1f);
            Assert.AreEqual(BossState.Dormant, boss.State);
            Assert.AreEqual(boss.MaxHealth, boss.Health);
            Assert.AreEqual(0, boss.CountedFor.Count);
        }

        [Test]
        public void TwoFightTogetherOneFallsBothShareTheWin()
        {
            var (world, boss, player) = Arena("cave_warden");
            var friend = world.AddPlayer("b", null);
            player.Position = Home + new Vec2(0, -4);
            friend.Position = Home + new Vec2(2, -4);
            Run(world, 0.2f);
            float more = boss.Definition.Health * boss.Definition.HealthPerPlayer / 100f;
            Assert.AreEqual(boss.Definition.Health + more, boss.MaxHealth, 0.5f, "counted for both");
            friend.Health = 0;
            world.Step();
            Assert.AreNotEqual(BossState.Dormant, boss.State, "one still stands");
            world.Hurt(boss, (int)boss.Health + 1);
            Assert.IsTrue(boss.IsDead);
            Assert.IsTrue(friend.Records.ContainsKey((RecordKind.Boss, boss.Definition.Id)), "the fallen one shares it");
            Assert.IsTrue(player.Records.ContainsKey((RecordKind.Boss, boss.Definition.Id)));
        }

        [Test]
        public void AllItsFightersFallenItGoesBackAtOnce()
        {
            var (world, boss, player) = Arena("cave_warden");
            player.Position = Home + new Vec2(0, -4);
            Run(world, 0.2f);
            boss.Health = boss.MaxHealth / 2;
            player.Health = 0;
            world.Step();
            Assert.AreEqual(BossState.Dormant, boss.State);
            Assert.AreEqual(boss.MaxHealth, boss.Health);
            Assert.AreEqual(boss.Home, boss.Position);
        }
    }
}
