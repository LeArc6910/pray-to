using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;

namespace CoreSandbox
{
    // dotnet run -- --item [level] [seed]           rolls one item and prints it with its affix tiers
    // dotnet run -- --loot [level] [count] [seed]   rarity, socket, affix, tier and rune spread of many drops
    // dotnet run -- --progression [count] [seed]    rare weapon damage and chest armor by item level (the steps)
    // add --rarity <percent> to --item or --loot for the finder's item rarity bonus
    // dotnet run -- --fight [seconds] [seed]        a bot fights slimes in a generated cave
    // add --gear <base,base> to --fight to change its gear (copper_sword by default), --no-dodge to stand still
    // add --monsters <id,id> to --fight for those kinds alone, four at a time round the bot (a biome's own monsters)
    // add --rooms [biome] to --fight to fight in a world of rooms, from pack room to pack room (in that biome, or any),
    // and --no-packs anywhere for the monsters without packs.csv (one by one, as before packs)
    // dotnet run -- --boss [seconds] [seed]         a bot party against the first boss (--boss-id for another)
    // add --players <n> and --reaction <seconds> to --boss, as well as --gear and --no-dodge
    // add --no-roll to --fight or --boss for bots that do not use the dodge roll (as before it was made), or
    // --roll-miss <0..1> for bots that fumble that share of their rolls
    // --roll-save <0..1> for bots that keep their last stored roll for a blow of that share of their life
    // --tell-delay <seconds> for bots that walk out of a blow with no floor mark (warn none) that much later
    // add --classes <class,class> to --fight or --boss to give the bots classes; they use every skill when it is ready
    // dotnet run -- --farm [minutes] [crop]          a plot of soil kept by a sprinkler and a harvester: harvest an hour
    // dotnet run -- --rift [level] [stages] [seed]     bots hold a rift defense stage after stage (--players, --gear, --classes)
    // dotnet run -- --defense [levels] [seed]        bots hold a ward stone level after level (--turrets <n>, --players, --gear, --classes)
    // add --rank <1-5> for the bots' skill ranks, --level <n> for their level (and only the skills open by then)
    // and --build (with --level) to spend the level's skill and passive points and set crystals as a player would
    // dotnet run -- --skills [seconds]               every class skill alone against a pack of dummies, rank 1 and 5 (--gear)
    // dotnet run -- --supports [seconds]             every skill with each support crystal that fits it, against it bare (--gear, --rank)
    // dotnet run -- --economy                         coins an hour from each way of earning them, against what the shop asks
    // dotnet run -- --factory [minutes]               iron bars an hour from small factories, against digging by hand
    // dotnet run -- --journey [minutes] [seed,seed,...] [--no-gates]   the guide's bot on to Morg: the level at each of the first four bosses
    // dotnet run -- --hour [minutes] [seed,seed,...] [map size, 512]  a new character's first hour by the guide (FirstHourBot), a table of numbers per seed
    // dotnet run -- --hits [band|all]               what one hit of every monster, elite and boss attack takes off a character
    //                                                 of its band: no gear, the band below's gear, the band's (Docs/Difficulty.md)
    // dotnet run -- --supply                          which system supplies which, from the sheets (Docs/Systems.md)
    // dotnet run -- --flow [seeds]                    steps from the spawn to the first veins, arena and places (Docs/WorldFlow.md)
    // dotnet run -- --pace [minutes] [seeds]          the pacing director's rhythm: a bot roaming a world of rooms, its tension
    //                                                 as a curve, the states, what was sent (--gear, --classes, --level; Docs/WorldRework.md)
    // add --no-director anywhere for the director not acting (as before it was made)
    // add --difficulty <easy|normal|hard> to --hour or --hits for a world of that difficulty (Docs/Difficulty.md 난이도 고르기)
    // dotnet run -- --mapstats [seeds] [map size]     the map as numbers: rock, lumps, open floor, each biome, rooms, time (Docs/WorldRework.md)
    // add --gen <1|2|3|4|5|6|7> to --flow, --hour or --mapstats for the generator's version (--mapstats shows both without it;
    // the others play what a new world is made with, WorldGenerator.NewWorldVersion)
    static class Program
    {
        // --no-packs: the monsters without packs.csv, one by one as before packs (Docs/WorldRework.md 묶음 2-1).
        static bool NoPacks;
        // --no-director: the pacing director does not act (World.Director.cs, 묶음 4b), as before it was made.
        public static bool Director = true;
        // --difficulty <easy|normal|hard>: the world's difficulty (Docs/Difficulty.md 난이도 고르기), for --hour and --hits.
        public static WorldDifficulty Difficulty = WorldDifficulty.Easy;

        static void Main(string[] args)
        {
            args = TakeEdits(args);
            NoPacks = args.Contains("--no-packs");
            args = args.Where(a => a != "--no-packs").ToArray();
            Director = !args.Contains("--no-director");
            args = args.Where(a => a != "--no-director").ToArray();
            int difficultyFlag = Array.IndexOf(args, "--difficulty");
            if (difficultyFlag >= 0)
            {
                if (difficultyFlag + 1 >= args.Length || !Enum.TryParse(args[difficultyFlag + 1], true, out Difficulty))
                {
                    Console.WriteLine("--difficulty 뒤에는 easy, normal, hard 가운데 하나를 적는다");
                    return;
                }
                args = args.Where((_, i) => i != difficultyFlag && i != difficultyFlag + 1).ToArray();
            }
            int itemRarity = 0;
            int rarityFlag = Array.IndexOf(args, "--rarity");
            if (rarityFlag >= 0)
            {
                itemRarity = int.Parse(args[rarityFlag + 1]);
                args = args.Where((_, i) => i != rarityFlag && i != rarityFlag + 1).ToArray();
            }

            int Number(int index, int fallback) => args.Length > index ? int.Parse(args[index]) : fallback;
            ulong Seed(int index) => args.Length > index ? ulong.Parse(args[index]) : (ulong)Environment.TickCount64;

            string[] gear = { "copper_sword" };
            int gearFlag = Array.IndexOf(args, "--gear");
            if (gearFlag >= 0)
            {
                gear = args[gearFlag + 1].Split(',');
                args = args.Where((_, i) => i != gearFlag && i != gearFlag + 1).ToArray();
            }
            int players = 1;
            int playersFlag = Array.IndexOf(args, "--players");
            if (playersFlag >= 0)
            {
                players = int.Parse(args[playersFlag + 1]);
                args = args.Where((_, i) => i != playersFlag && i != playersFlag + 1).ToArray();
            }
            float reaction = 0.25f;
            int reactionFlag = Array.IndexOf(args, "--reaction");
            if (reactionFlag >= 0)
            {
                reaction = float.Parse(args[reactionFlag + 1], System.Globalization.CultureInfo.InvariantCulture);
                args = args.Where((_, i) => i != reactionFlag && i != reactionFlag + 1).ToArray();
            }
            string bossId = null;
            int arenaFlag = Array.IndexOf(args, "--arena");
            if (arenaFlag >= 0 && arenaFlag + 1 < args.Length)
            {
                BossSim.Arena = args[arenaFlag + 1];
                args = args.Where((_, i) => i != arenaFlag && i != arenaFlag + 1).ToArray();
            }
            int bossIdFlag = Array.IndexOf(args, "--boss-id");
            if (bossIdFlag >= 0)
            {
                bossId = args[bossIdFlag + 1];
                args = args.Where((_, i) => i != bossIdFlag && i != bossIdFlag + 1).ToArray();
            }
            string[] classIds = Array.Empty<string>();
            int classesFlag = Array.IndexOf(args, "--classes");
            if (classesFlag >= 0)
            {
                classIds = args[classesFlag + 1].Split(',');
                args = args.Where((_, i) => i != classesFlag && i != classesFlag + 1).ToArray();
            }
            int rankFlag = Array.IndexOf(args, "--rank");
            if (rankFlag >= 0)
            {
                SkillBot.Rank = int.Parse(args[rankFlag + 1]);
                args = args.Where((_, i) => i != rankFlag && i != rankFlag + 1).ToArray();
            }
            int levelFlag = Array.IndexOf(args, "--level");
            if (levelFlag >= 0)
            {
                SkillBot.Level = int.Parse(args[levelFlag + 1]);
                args = args.Where((_, i) => i != levelFlag && i != levelFlag + 1).ToArray();
            }
            // --arts: the bots use the weapon in hand's own art too (Docs/Weapons.md 묶음 C).
            if (args.Contains("--arts"))
            {
                SkillBot.Arts = true;
                args = args.Where(a => a != "--arts").ToArray();
            }
            if (args.Contains("--no-clear"))
            {
                BossSim.NoClear = true;
                args = args.Where(a => a != "--no-clear").ToArray();
            }
            if (args.Contains("--no-lead"))
            {
                BossSim.NoLead = true;
                args = args.Where(a => a != "--no-lead").ToArray();
            }
            int awakenFlag = Array.IndexOf(args, "--awaken");
            if (awakenFlag >= 0)
            {
                BossSim.Awaken = int.Parse(args[awakenFlag + 1]);
                args = args.Where((_, i) => i != awakenFlag && i != awakenFlag + 1).ToArray();
            }
            if (args.Contains("--no-breath"))
            {
                BossSim.NoBreath = true;
                args = args.Where(a => a != "--no-breath").ToArray();
            }
            if (args.Contains("--build"))
            {
                SkillBot.Build = LoadClassData();
                args = args.Where(a => a != "--build").ToArray();
            }
            int generator = 0;
            int genFlag = Array.IndexOf(args, "--gen");
            if (genFlag >= 0)
            {
                generator = int.Parse(args[genFlag + 1]);
                args = args.Where((_, i) => i != genFlag && i != genFlag + 1).ToArray();
            }
            string[] onlyMonsters = null;
            int monstersFlag = Array.IndexOf(args, "--monsters");
            if (monstersFlag >= 0)
            {
                onlyMonsters = args[monstersFlag + 1].Split(',');
                args = args.Where((_, i) => i != monstersFlag && i != monstersFlag + 1).ToArray();
            }
            // --rooms [biome]: --fight in a world of rooms, from pack room to pack room (RoomFightSim).
            string roomsBiome = null;
            int roomsFlag = Array.IndexOf(args, "--rooms");
            if (roomsFlag >= 0)
            {
                bool named = roomsFlag + 1 < args.Length && !args[roomsFlag + 1].StartsWith("--") && !char.IsDigit(args[roomsFlag + 1][0]);
                roomsBiome = named ? args[roomsFlag + 1] : "any";
                args = args.Where((_, i) => i != roomsFlag && (!named || i != roomsFlag + 1)).ToArray();
            }
            // --camps: with --rooms, from elite camp to elite camp (묶음 2-2).
            bool camps = args.Contains("--camps");
            args = args.Where(a => a != "--camps").ToArray();
            bool dodge = !args.Contains("--no-dodge");
            args = args.Where(a => a != "--no-dodge").ToArray();
            // The bots roll through blows about to land (RollBot); --no-roll is how they fought before the roll.
            RollBot.Enabled = !args.Contains("--no-roll");
            args = args.Where(a => a != "--no-roll").ToArray();
            int missFlag = Array.IndexOf(args, "--roll-miss");
            if (missFlag >= 0)
            {
                RollBot.Miss = float.Parse(args[missFlag + 1], System.Globalization.CultureInfo.InvariantCulture);
                args = args.Where((_, i) => i != missFlag && i != missFlag + 1).ToArray();
            }
            int saveFlag = Array.IndexOf(args, "--roll-save");
            if (saveFlag >= 0)
            {
                RollBot.Save = float.Parse(args[saveFlag + 1], System.Globalization.CultureInfo.InvariantCulture);
                args = args.Where((_, i) => i != saveFlag && i != saveFlag + 1).ToArray();
            }

            int tellFlag = Array.IndexOf(args, "--tell-delay");
            if (tellFlag >= 0)
            {
                float tell = float.Parse(args[tellFlag + 1], System.Globalization.CultureInfo.InvariantCulture);
                BossSim.TellDelayTicks = tell > 0 ? World.Ticks(tell) : 0;
                args = args.Where((_, i) => i != tellFlag && i != tellFlag + 1).ToArray();
            }

            var data = LoadLoot();
            switch (args.Length > 0 ? args[0] : "")
            {
                case "--item":
                    PrintItem(data, Number(1, 10), Seed(2), itemRarity);
                    break;
                case "--loot":
                    PrintLoot(data, Number(1, 10), Number(2, 10000), Seed(3), itemRarity);
                    break;
                case "--progression":
                    PrintProgression(data, Number(1, 2000), Seed(2));
                    break;
                case "--fight" when roomsBiome != null:
                    RoomFightSim.Run(LoadSheets(data), Number(1, 180), Seed(2), gear, LoadClasses(classIds), dodge, roomsBiome, camps, players, reaction);
                    break;
                case "--fight":
                    FightSim.Run(data, LoadMonsters(), Number(1, 120), Seed(2), gear, LoadClasses(classIds), dodge, onlyMonsters);
                    break;
                case "--farm":
                    FarmSim.Run(data, LoadTiles(data), LoadMonsters(), Number(1, 120), args.Length > 2 ? args[2] : "mushroom");
                    break;
                case "--rift":
                    var riftMonsters = LoadMonsters();
                    int riftTurrets = 0;
                    int riftTurretsFlag = Array.IndexOf(args, "--turrets");
                    if (riftTurretsFlag >= 0)
                    {
                        riftTurrets = int.Parse(args[riftTurretsFlag + 1]);
                        args = args.Where((_, i) => i != riftTurretsFlag && i != riftTurretsFlag + 1).ToArray();
                    }
                    bool riftKit = args.Contains("--kit");
                    RiftSim.Choke = args.Contains("--choke");
                    RiftSim.Rebuild = args.Contains("--rebuild");
                    args = args.Where(a => a != "--kit" && a != "--choke" && a != "--rebuild").ToArray();
                    int riftMaze = 0;
                    int riftMazeFlag = Array.IndexOf(args, "--maze");
                    if (riftMazeFlag >= 0)
                    {
                        riftMaze = int.Parse(args[riftMazeFlag + 1]);
                        args = args.Where((_, i) => i != riftMazeFlag && i != riftMazeFlag + 1).ToArray();
                    }
                    int riftBetter = 0;
                    int riftBetterFlag = Array.IndexOf(args, "--better");
                    if (riftBetterFlag >= 0)
                    {
                        riftBetter = int.Parse(args[riftBetterFlag + 1]);
                        args = args.Where((_, i) => i != riftBetterFlag && i != riftBetterFlag + 1).ToArray();
                    }
                    int riftGuard = 0;
                    int riftGuardFlag = Array.IndexOf(args, "--guard");
                    if (riftGuardFlag >= 0)
                    {
                        riftGuard = int.Parse(args[riftGuardFlag + 1]);
                        args = args.Where((_, i) => i != riftGuardFlag && i != riftGuardFlag + 1).ToArray();
                    }
                    RiftSim.Run(data, riftMonsters, LoadTiles(data), Number(1, 50), Number(2, 3), Seed(3), players, gear, LoadClasses(classIds), dodge, riftTurrets, riftKit, riftMaze, riftBetter, riftGuard);
                    break;
                case "--defense":
                    int turrets = 0;
                    int turretsFlag = Array.IndexOf(args, "--turrets");
                    if (turretsFlag >= 0)
                    {
                        turrets = int.Parse(args[turretsFlag + 1]);
                        args = args.Where((_, i) => i != turretsFlag && i != turretsFlag + 1).ToArray();
                    }
                    DefenseSim.Run(data, LoadMonsters(), LoadTiles(data), Number(1, 5), Seed(2), players, gear, LoadClasses(classIds), dodge, turrets);
                    break;
                case "--skills":
                    SkillSim.Run(data, LoadClassData(), Number(1, 60), gear);
                    break;
                case "--balance-theory":
                    // The same classes on paper, next to a fight of the same plain build: [직업|all] [단계|all] [tries, 0 for paper only] [file].
                    BalanceTheory.Run(data, LoadClassData(), args.Length > 1 ? args[1] : "all", args.Length > 2 ? args[2] : "all", Number(3, 60), args.Length > 4 ? args[4] : null);
                    break;
                case "--balance-table":
                    BalanceTable.Print(data, LoadClassData(), args.Skip(1).ToArray());
                    break;
                case "--balance":
                    BalanceSim.Might = PoiSheet.Parse(File.ReadAllText(Path.Combine(FindFolder(Path.Combine("Assets", "_Project", "Data", "World")), PoiSheet.File)), data).Pois.First(p => p.Id == "shrine_might");
                    BalanceSim.Run(data, LoadClassData(), args.Length > 1 ? args[1] : "all", args.Length > 2 ? args[2] : "all", Number(3, 1), args.Length > 4 ? args[4] : "balance.jsonl", Number(5, 0));
                    break;
                // --balance-sources [직업|all] [단계|all] [file] [tries] --from <--balance의 결과>: each kind of weapon from each place it is got.
                case "--balance-sources":
                    BalanceSim.RunSources(data, LoadClassData(), args.Length > 1 ? args[1] : "all", args.Length > 2 ? args[2] : "all", args.Length > 3 ? args[3] : "sources.jsonl", Number(4, 30));
                    break;
                // --balance-farm [직업|all] [단계|all] [file] [tries] --from <--balance의 결과>: those builds in gear farmed for a shorter or a longer while.
                case "--balance-farm":
                    BalanceSim.RunFarm(data, LoadClassData(), args.Length > 1 ? args[1] : "all", args.Length > 2 ? args[2] : "all", args.Length > 3 ? args[3] : "farm.jsonl", Number(4, 20));
                    break;
                // --balance-kill [직업|all] [단계|all] [none|원소|best] [found|맨장비|막옴|보통|거의끝|끝, 뒤에 +평범] [초] [보스,..|all] --from <--balance의 결과>: how soon those builds fell the game's bosses of the level.
                case "--balance-kill":
                    var preyMonsters = LoadMonsters();
                    BalanceSim.RunKills(data, LoadClassData(), LoadBosses(preyMonsters), preyMonsters, args.Length > 1 ? args[1] : "all", args.Length > 2 ? args[2] : "all", args.Length > 3 ? args[3] : "none",
                        args.Length > 4 ? args[4] : "found", Number(5, 300), args.Length > 6 ? args[6] : "all");
                    break;
                // --balance-again [직업|all] [단계|all] [file] --from <--balance의 결과>: those builds fought again under the rules as they are now.
                case "--balance-again":
                    BalanceSim.RunAgain(data, LoadClassData(), args.Length > 1 ? args[1] : "all", args.Length > 2 ? args[2] : "all", args.Length > 3 ? args[3] : null);
                    break;
                // --balance-cores [직업|all] [단계|all] --from <--balance의 결과>: those builds with each core, and with the best three.
                case "--balance-cores":
                    BalanceSim.RunCores(data, LoadClassData(), args.Length > 1 ? args[1] : "all", args.Length > 2 ? args[2] : "all");
                    break;
                // --balance-enchant [직업|all] [단계] --from <--balance의 결과>: those builds with each element on the weapon, against what resists them or is weak to them.
                case "--balance-enchant":
                    BalanceSim.RunEnchants(data, LoadClassData(), args.Length > 1 ? args[1] : "all", args.Length > 2 ? args[2] : "최종");
                    break;
                case "--supports":
                    SkillSim.RunSupports(data, LoadClassData(), Number(1, 60), gear, rankFlag >= 0 ? SkillBot.Rank : SkillRules.MaxRank);
                    break;
                case "--economy":
                    EconomySim.Run(data, LoadTiles(data), LoadNpcs(data));
                    break;
                case "--flow":
                    string flowFolder = FindFolder(Path.Combine("Assets", "_Project", "Data", "Story"));
                    string FlowFile(string file) => File.ReadAllText(Path.Combine(flowFolder, file));
                    var flowMonsters = LoadMonsters();
                    var flowStory = StorySheet.Parse(FlowFile(StorySheet.PlacesFile), FlowFile(StorySheet.CharactersFile), FlowFile(StorySheet.StoryFile), data, LoadBosses(flowMonsters), questsCsv: FlowFile(QuestSheet.File));
                    var seedList = args.Length > 1 && !args[1].StartsWith("--") ? args[1].Split(',').Select(ulong.Parse) : Enumerable.Range(1, 12).Select(i => (ulong)i);
                    FlowSim.Run(flowStory, seedList, generator > 0 ? generator : WorldGenerator.NewWorldVersion, LoadTiles(data).Terrain);
                    break;
                case "--mapstats":
                    var statSheets = LoadSheets(data);
                    var statSeeds = args.Length > 1 ? args[1].Split(',').Select(ulong.Parse) : new ulong[] { 1, 2, 3 };
                    // With the arenas' sheet, as the game makes a world (the other sims fight without entrances).
                    var statArenas = ArenaSheet.Parse(File.ReadAllText(Path.Combine(FindFolder(Path.Combine("Assets", "_Project", "Data", "Bosses")), ArenaSheet.File)), statSheets.Bosses);
                    MapStats.Run(statSheets.Story, statArenas, statSheets.Tiles.Terrain, statSeeds,
                        generator > 0 ? new[] { generator } : new[] { WorldGenerator.CaveVersion, WorldGenerator.RoomVersion },
                        args.Length > 2 ? int.Parse(args[2]) : WorldGenerator.GameSize);
                    break;
                // --loadtime [seeds] [map size] (Docs/TitleRework.md T1): each stage of making a world, and a solo start
                // as it was (made twice) against now (made once).
                case "--loadtime":
                    var loadSeeds = args.Length > 1 && !args[1].StartsWith("--") ? args[1].Split(',').Select(ulong.Parse) : new ulong[] { 1, 2, 3 };
                    LoadTime.Run(LoadSheets(data), loadSeeds, generator > 0 ? generator : WorldGenerator.NewWorldVersion,
                        args.Length > 2 && !args[2].StartsWith("--") ? int.Parse(args[2]) : WorldGenerator.GameSize);
                    break;
                case "--supply":
                    var supplyMonsters = LoadMonsters();
                    var supplyBosses = LoadBosses(supplyMonsters);
                    string storyFolder = FindFolder(Path.Combine("Assets", "_Project", "Data", "Story"));
                    string StoryFile(string file) => File.ReadAllText(Path.Combine(storyFolder, file));
                    var story = StorySheet.Parse(StoryFile(StorySheet.PlacesFile), StoryFile(StorySheet.CharactersFile), StoryFile(StorySheet.StoryFile), data, supplyBosses, questsCsv: StoryFile(QuestSheet.File));
                    SupplySim.Run(data, LoadTiles(data), LoadNpcs(data), supplyMonsters, supplyBosses, story);
                    break;
                case "--factory":
                    FactorySim.Run(data, LoadMonsters(), LoadTiles(data), LoadNpcs(data), Number(1, 30));
                    break;
                // --journey [minutes] [seeds] (Docs/LevelCurve.md XP1): the level at each of the first four bosses (JourneySim).
                case "--journey":
                    JourneySim.Run(LoadSheets(data), args.Length > 1 && !args[1].StartsWith("--") ? int.Parse(args[1]) : 300,
                        args.Length > 2 && !args[2].StartsWith("--") ? args[2] : "1,2,3", WorldGenerator.GameSize,
                        generator > 0 ? generator : WorldGenerator.NewWorldVersion, gates: !args.Contains("--no-gates"));
                    break;
                // --traits compare: the boss weapons beside those from hunting sets, elites and rifts, band by band.
                // --traits [--write] (Docs/WeaponTable.md 4절): what each boss weapon's trait adds; --write puts it down for make_weapons.py.
                case "--traits":
                    if (args.Contains("compare")) TraitGauge.Compare(LoadSheets(data).Loot);
                    else TraitGauge.Run(LoadSheets(data).Loot, args.Contains("--write"));
                    break;
                case "--hour":
                    HourSim.Run(LoadSheets(data), Number(1, 60), args.Length > 2 ? args[2] : "1,2,3", args.Length > 3 ? int.Parse(args[3]) : WorldGenerator.GameSize,
                        generator > 0 ? generator : WorldGenerator.NewWorldVersion);
                    break;
                // --dungeon <id> [seeds] (묶음 5b): bots run a dungeon of dungeons.csv to its end chest (DungeonSim).
                case "--dungeon":
                    var dungeonSeeds = args.Length > 2 && !args[2].StartsWith("--") ? args[2].Split(',').Select(ulong.Parse) : new ulong[] { 1, 2, 3 };
                    DungeonSim.Run(LoadSheets(data), args.Length > 1 ? args[1] : "abandoned_mine", dungeonSeeds, players, gear, LoadClasses(classIds), dodge, reaction);
                    break;
                // --traps [seeds] (묶음 B1c): the grates each trap room of the game's world falls with (TrapCuts).
                case "--traps":
                    var trapSeeds = args.Length > 1 && !args[1].StartsWith("--") ? args[1].Split(',').Select(ulong.Parse) : new ulong[] { 1, 2, 3 };
                    TrapCuts.Run(LoadSheets(data), trapSeeds);
                    break;
                case "--pace":
                    var paceSeeds = args.Length > 2 && !args[2].StartsWith("--") ? args[2].Split(',').Select(ulong.Parse) : new ulong[] { 1, 2, 3 };
                    PaceSim.Run(LoadSheets(data), Number(1, 30), paceSeeds, gearFlag >= 0 ? gear : new[] { "iron_sword", "iron_armor", "iron_helmet", "iron_boots" },
                        LoadClasses(classIds.Length > 0 ? classIds : new[] { "warrior" }), Director, SkillBot.Level ?? 8);
                    break;
                // --roadwalk [minutes] [seeds] (Docs/HuntingGrounds.md): monsters met keeping to the roads, and the hunting grounds.
                // --town [seed] [version] (Docs/Towns.md, Docs/TownLayout.md): the village and the royal city as text, of a new
                // world or of the generator version given (10: the round towns before the new layout).
                case "--town":
                    TownMap.Run(LoadSheets(data), args.Length > 1 && !args[1].StartsWith("--") ? ulong.Parse(args[1]) : 1,
                        args.Length > 2 && !args[2].StartsWith("--") ? int.Parse(args[2]) : WorldGenerator.NewWorldVersion);
                    break;
                case "--roadwalk":
                    RoadWalk.Run(LoadSheets(data), Number(1, 10), args.Length > 2 && !args[2].StartsWith("--") ? args[2].Split(',').Select(ulong.Parse) : new ulong[] { 1, 2, 3 });
                    break;
                case "--hits":
                    var hitMonsters = LoadMonsters();
                    HitsSim.Run(data, hitMonsters, LoadBosses(hitMonsters), args.Length > 1 ? args[1] : "all");
                    break;
                // --wards (Docs/CraftingCombos.md 3.5): what a boss's blow takes through a gear ward.
                case "--wards":
                    var wardMonsters = LoadMonsters();
                    WardSim.Run(data, wardMonsters, LoadBosses(wardMonsters));
                    break;
                // --patterns <boss,boss|new|all> [seed] [--md] (Docs/BossRework.md): what each attack takes and asks.
                case "--patterns":
                    var patternMonsters = LoadMonsters();
                    PatternSim.Run(data, patternMonsters, LoadBosses(patternMonsters), args.Length > 1 ? args[1] : "new", Seed(2), args.Contains("--md"));
                    break;
                // --openings <boss,boss|all> [seeds] [seconds a phase] (Docs/BossFinishers.md 8): time in reach, rests, finishers.
                case "--openings":
                    var openMonsters = LoadMonsters();
                    OpeningSim.Run(data, openMonsters, LoadBosses(openMonsters), args.Length > 1 ? args[1] : "all", Number(2, 3), Number(3, 120), args.Contains("--paths"));
                    break;
                case "--boss":
                    var monsters = LoadMonsters();
                    BossSim.Run(data, monsters, LoadBosses(monsters), Number(1, 300), Seed(2), players, gear, LoadClasses(classIds), reaction, dodge, bossId);
                    break;
                default:
                    Console.WriteLine("usage: dotnet run -- --item [level] [seed] | --loot [level] [count] [seed] | --progression [count] [seed]");
                    Console.WriteLine("       add --rarity <percent> to --item or --loot");
                    Console.WriteLine("       dotnet run -- --fight [seconds] [seed] [--gear copper_sword,copper_armor] [--classes warrior,fire_mage] [--no-dodge]");
                    Console.WriteLine("       dotnet run -- --boss [seconds] [seed] [--players 2] [--reaction 0.25] [--gear ...] [--classes ...] [--no-dodge] [--no-roll] [--roll-miss 0.3] [--roll-save 0.3] [--boss-id crystal_queen]");
                    Console.WriteLine("       dotnet run -- --farm [minutes] [crop]");
                    Console.WriteLine("       dotnet run -- --rift [level] [stages] [seed] [--players 2] [--gear ...] [--classes ...] [--turrets N] [--kit] [--maze N] [--better 1-3] [--guard R]");
                    Console.WriteLine("       dotnet run -- --economy");
                    Console.WriteLine("       dotnet run -- --factory [minutes]");
                    Console.WriteLine("       dotnet run -- --hour [minutes] [seed,seed,...] [map size] [--gen 1|2|3|4|5|6|7] [--difficulty easy|normal|hard]");
                    Console.WriteLine("       dotnet run -- --flow [seeds] [--gen 1|2|3|4|5|6|7]");
                    Console.WriteLine("       dotnet run -- --loadtime [seeds] [map size] [--gen 1|2|3|4|5|6|7]");
                    Console.WriteLine("       dotnet run -- --mapstats [seeds] [map size] [--gen 1|2|3|4|5|6|7]");
                    Console.WriteLine("       dotnet run -- --patterns <boss,boss|new|all> [seed] [--md]");
                    Console.WriteLine("       dotnet run -- --openings <boss,boss|all> [seeds] [seconds] [--paths]");
                    Console.WriteLine("       dotnet run -- --hits [1-5|copper|iron|mithril|obsidian|void|all] [--difficulty easy|normal|hard]");
                    Console.WriteLine("       dotnet run -- --pace [minutes] [seeds] [--gear ...] [--classes ...] [--level 8] [--no-director]");
                    break;
            }
        }

        static void PrintItem(LootData data, int level, ulong seed, int itemRarity)
        {
            Console.WriteLine($"level = {level}, seed = {seed}, item rarity = {itemRarity}%");
            var item = new LootGenerator(data).RollItem(level, new GameRandom(seed), itemRarity);
            foreach (string line in ItemText.Describe(item, showTiers: true)) Console.WriteLine(line);
        }

        static void PrintLoot(LootData data, int level, int count, ulong seed, int itemRarity)
        {
            Console.WriteLine($"level = {level}, items = {count}, seed = {seed}, item rarity = {itemRarity}%");
            var generator = new LootGenerator(data);
            var random = new GameRandom(seed);
            var items = Enumerable.Range(0, count).Select(_ => generator.RollItem(level, random, itemRarity)).ToList();
            var affixes = items.SelectMany(item => item.Affixes).ToList();
            var runes = Enumerable.Range(0, count).Select(_ => generator.RollRune(level, random)).Where(rune => rune != null).ToList();

            PrintSpread("등급", items.GroupBy(i => i.Rarity).OrderBy(g => g.Key), ItemText.RarityName, count);
            PrintSpread("소켓", items.GroupBy(i => i.Sockets.Count).OrderBy(g => g.Key), sockets => $"{sockets}개", count);
            PrintSpread(
                $"접두사·접미사 (아이템당 평균 {affixes.Count / (double)count:0.00}개)",
                affixes.GroupBy(a => a.Affix).OrderByDescending(g => g.Count()),
                affix => affix.Name,
                affixes.Count);
            PrintSpread("티어", affixes.GroupBy(a => a.Tier.Number).OrderBy(g => g.Key), tier => $"T{tier}", affixes.Count);
            PrintSpread($"룬 ({count}번 굴림)", runes.GroupBy(r => r).OrderByDescending(g => g.Count()), rune => rune.Name, runes.Count);

            Console.WriteLine();
            Console.WriteLine("등급별 예시");
            foreach (Rarity rarity in Enum.GetValues(typeof(Rarity)))
            {
                var sample = items.FirstOrDefault(item => item.Rarity == rarity);
                if (sample == null) continue;
                foreach (string line in ItemText.Describe(sample, showTiers: true)) Console.WriteLine(line);
            }
        }

        static void PrintSpread<TKey, TItem>(string title, IEnumerable<IGrouping<TKey, TItem>> groups, Func<TKey, string> label, int total)
        {
            Console.WriteLine();
            Console.WriteLine(title);
            if (total == 0) return;
            foreach (var group in groups)
            {
                double share = group.Count() / (double)total;
                Console.WriteLine($"  {Pad(label(group.Key), 12)} {share * 100,5:0.0}%  {new string('#', (int)Math.Round(share * 40))}");
            }
        }

        // Rarity is fixed to Rare so the steps between base tiers are not hidden by rarity luck.
        static void PrintProgression(LootData data, int count, ulong seed)
        {
            Console.WriteLine($"희귀 등급 {count}개씩, seed = {seed}. 무기 피해는 무기 태그 기준, 원소 피해 증가는 빠짐");
            var generator = new LootGenerator(data);
            var random = new GameRandom(seed);
            var rows = new[] { 1, 5, 9, 10, 15, 19, 20, 25, 29, 30, 35, 40 }
                .Select(level => (
                    Level: level,
                    Weapon: Spread(generator, random, level, ItemSlot.Weapon, StatType.Damage, count),
                    Armor: Spread(generator, random, level, ItemSlot.Chest, StatType.Armor, count)))
                .ToList();

            double weaponScale = 30 / rows.Max(r => r.Weapon.Top);
            double armorScale = 30 / rows.Max(r => r.Armor.Top);
            Console.WriteLine($"{"level",5}  {Pad("무기 피해 중앙값 / 상위10%", 46)}  갑옷 방어도 중앙값 / 상위10%");
            foreach (var row in rows)
            {
                Console.WriteLine(
                    $"{row.Level,5}  {row.Weapon.Median,6:0.0} / {row.Weapon.Top,6:0.0} {Pad(new string('#', (int)(row.Weapon.Median * weaponScale)), 30)}" +
                    $"  {row.Armor.Median,6:0.0} / {row.Armor.Top,6:0.0} {new string('#', (int)(row.Armor.Median * armorScale))}");
            }
        }

        static (double Median, double Top) Spread(LootGenerator generator, GameRandom random, int level, ItemSlot slot, StatType stat, int count)
        {
            var bases = generator.BasesAt(level).Where(b => b.Slot == slot).ToList();
            var values = Enumerable.Range(0, count)
                .Select(_ =>
                {
                    var item = generator.RollItem(random.PickWeighted(bases, b => b.Weight), level, Rarity.Rare, random);
                    var sheet = new StatSheet();
                    sheet.Add(item.Modifiers());
                    return sheet.Get(stat, context: item.Base.Tags);
                })
                .OrderBy(v => v)
                .ToList();
            return (values[values.Count / 2], values[values.Count * 9 / 10]);
        }

        // Korean characters take two columns in a terminal.
        static string Pad(string text, int width)
        {
            int used = text.Sum(c => c >= 0x1100 ? 2 : 1);
            return text + new string(' ', Math.Max(0, width - used));
        }

        // --edit skills.time_bolt.damage=90: a cell of a class or loot sheet read as something else for this run only.
        // skills.@berserker.damage=*0.8 is every row with that word in a cell of its own, and *0.8 is times what is there.
        static readonly List<(string Sheet, string Id, string Column, string Value)> Edits = new List<(string, string, string, string)>();

        static string[] TakeEdits(string[] args)
        {
            for (int at; (at = Array.IndexOf(args, "--edit")) >= 0;)
            {
                string[] change = args[at + 1].Split('=', 2);
                string[] where = change[0].Split('.');
                Edits.Add((where[0] + ".csv", where[1], where[2], change[1]));
                args = args.Where((_, i) => i != at && i != at + 1).ToArray();
            }
            // --from a.jsonl,b.jsonl: --balance goes on from what those runs found.
            if (Array.IndexOf(args, "--from") is int from && from >= 0)
            {
                BalanceSim.Remember(args[from + 1].Split(','));
                args = args.Where((_, i) => i != from && i != from + 1).ToArray();
            }
            return args;
        }

        static List<string> Cells(string line)
        {
            var cells = new List<string> { "" };
            bool quoted = false;
            foreach (char c in line.TrimEnd('\r'))
            {
                if (c == '"') quoted = !quoted;
                if (c == ',' && !quoted) cells.Add("");
                else cells[^1] += c;
            }
            return cells;
        }

        static string ReadEdited(string path)
        {
            string text = File.ReadAllText(path), file = Path.GetFileName(path);
            var edits = Edits.Where(e => e.Sheet == file).ToList();
            if (edits.Count == 0) return text;
            var lines = text.Split('\n');
            int head = Array.FindIndex(lines, l => l.StartsWith("id,", StringComparison.Ordinal));
            if (head < 0) return text;
            var columns = Cells(lines[head]);
            foreach (var edit in edits)
            {
                int column = columns.IndexOf(edit.Column), changed = 0;
                for (int i = head + 1; column >= 0 && i < lines.Length; i++)
                {
                    if (lines[i].StartsWith("#", StringComparison.Ordinal)) continue;
                    var cells = Cells(lines[i]);
                    if (edit.Id[0] == '@' ? !cells.Skip(1).Contains(edit.Id.Substring(1)) : cells[0] != edit.Id) continue;
                    changed++;
                    while (cells.Count <= column) cells.Add("");
                    if (edit.Value[0] != '*') cells[column] = edit.Value;
                    else if (float.TryParse(cells[column], out float was)) cells[column] = $"{MathF.Round(was * float.Parse(edit.Value.Substring(1)))}";
                    lines[i] = string.Join(",", cells);
                }
                if (changed == 0) throw new ArgumentException($"--edit: {edit.Sheet}에 {edit.Id}.{edit.Column}이 없다");
            }
            return string.Join("\n", lines);
        }

        static LootData LoadLoot()
        {
            string folder = FindFolder(Path.Combine("Assets", "_Project", "Data", "Loot"));
            string Read(string file) => ReadEdited(Path.Combine(folder, file));
            var data = LootSheets.Parse(
                Read(LootSheets.BasesFile),
                Read(LootSheets.AffixesFile),
                Read(LootSheets.RunesFile),
                Read(LootSheets.RunewordsFile),
                Read(LootSheets.ConsumablesFile),
                Read(LootSheets.MaterialsFile),
                Read(LootSheets.RecipesFile),
                Read(LootSheets.SetsFile),
                Read(WeaponKind.File),
                Read(LootSheets.CoresFile));
            if (data.Success) return data;

            foreach (string error in data.Errors) Console.Error.WriteLine(error);
            Environment.Exit(1);
            return null;
        }

        // Every sheet a world of the game is made from, as GameRoot loads them.
        static BotSheets LoadSheets(LootData loot)
        {
            var monsters = LoadMonsters();
            var bosses = LoadBosses(monsters);
            string guideFolder = FindFolder(Path.Combine("Assets", "_Project", "Data", "Guide"));
            string storyFolder = FindFolder(Path.Combine("Assets", "_Project", "Data", "Story"));
            string Story(string file) => File.ReadAllText(Path.Combine(storyFolder, file));
            string bossFolder = FindFolder(Path.Combine("Assets", "_Project", "Data", "Bosses"));
            string Boss(string file) => File.ReadAllText(Path.Combine(bossFolder, file));
            var guide = GuideSheet.Parse(File.ReadAllText(Path.Combine(guideFolder, GuideSheet.File)), loot);
            var story = StorySheet.Parse(Story(StorySheet.PlacesFile), Story(StorySheet.CharactersFile), Story(StorySheet.StoryFile), loot, bosses,
                Boss(BossHintSheet.File), Boss(BossHintSheet.RulesFile), questsCsv: Story(QuestSheet.File));
            foreach (string error in guide.Errors.Concat(story.Errors)) Console.Error.WriteLine(error);
            if (!guide.Success || !story.Success) Environment.Exit(1);
            return new BotSheets
            {
                Monsters = monsters, Loot = loot, Bosses = bosses, Classes = LoadClassData(), Tiles = LoadTiles(loot), Guide = guide,
                Npcs = LoadNpcs(loot), Story = story,
            };
        }

        static TileData LoadTiles(LootData loot)
        {
            string folder = FindFolder(Path.Combine("Assets", "_Project", "Data", "World"));
            string Read(string file) => File.ReadAllText(Path.Combine(folder, file));
            var data = TileSheet.Parse(Read(TileSheet.File), loot, Read(TileSheet.CropsFile), Read(TileSheet.MachinesFile), Read(TerrainSheet.File), Read(RoomSheet.File), Read(RoomSheet.RolesFile), Read(PoiSheet.File),
                Read(DungeonSheet.File), Read(DungeonSheet.GraphsFile));
            if (data.Success) return data;

            foreach (string error in data.Errors) Console.Error.WriteLine(error);
            Environment.Exit(1);
            return null;
        }

        static NpcData LoadNpcs(LootData loot)
        {
            string folder = FindFolder(Path.Combine("Assets", "_Project", "Data", "Npcs"));
            var data = NpcSheet.Parse(File.ReadAllText(Path.Combine(folder, NpcSheet.NpcsFile)), File.ReadAllText(Path.Combine(folder, NpcSheet.ShopFile)), loot,
                File.ReadAllText(Path.Combine(folder, NpcSheet.RequestsFile)));
            if (data.Success) return data;

            foreach (string error in data.Errors) Console.Error.WriteLine(error);
            Environment.Exit(1);
            return null;
        }

        static MonsterData LoadMonsters()
        {
            string folder = FindFolder(Path.Combine("Assets", "_Project", "Data", "Monsters"));
            var data = MonsterSheet.Parse(File.ReadAllText(Path.Combine(folder, MonsterSheet.File)), File.ReadAllText(Path.Combine(folder, MonsterAttackSheet.File)));
            // The packs of the rooms (packs.csv, Docs/WorldRework.md 무리); --no-packs plays without them, as before.
            var packs = NoPacks ? null : PackSheet.Parse(File.ReadAllText(Path.Combine(folder, PackSheet.File)), data);
            foreach (string error in packs?.Errors ?? new List<string>()) Console.Error.WriteLine(error);
            if (packs != null && !packs.Success) Environment.Exit(1);
            if (data.Success) return data;

            foreach (string error in data.Errors) Console.Error.WriteLine(error);
            Environment.Exit(1);
            return null;
        }

        static BossData LoadBosses(MonsterData monsters)
        {
            string folder = FindFolder(Path.Combine("Assets", "_Project", "Data", "Bosses"));
            var data = BossSheet.Parse(
                ReadEdited(Path.Combine(folder, BossSheet.BossesFile)),
                File.ReadAllText(Path.Combine(folder, BossSheet.AttacksFile)),
                monsters,
                File.ReadAllText(Path.Combine(folder, BossBeatSheet.BeatsFile)),
                File.ReadAllText(Path.Combine(folder, BossAwakenSheet.File)));
            if (data.Success) return data;

            foreach (string error in data.Errors) Console.Error.WriteLine(error);
            Environment.Exit(1);
            return null;
        }

        static ClassData LoadClassData()
        {
            string folder = FindFolder(Path.Combine("Assets", "_Project", "Data", "Classes"));
            var data = ClassSheet.Parse(
                ReadEdited(Path.Combine(folder, ClassSheet.ClassesFile)),
                ReadEdited(Path.Combine(folder, ClassSheet.SkillsFile)),
                ReadEdited(Path.Combine(folder, ClassSheet.PassivesFile)),
                ReadEdited(Path.Combine(folder, LifeSkillSheet.SkillsFile)),
                ReadEdited(Path.Combine(folder, LifeSkillSheet.PassivesFile)));
            foreach (string error in data.Errors) Console.Error.WriteLine(error);
            if (!data.Success) Environment.Exit(1);
            return data;
        }

        // The classes named on the command line, checked against the sheets.
        static ClassDefinition[] LoadClasses(string[] ids)
        {
            string folder = FindFolder(Path.Combine("Assets", "_Project", "Data", "Classes"));
            var data = ClassSheet.Parse(
                File.ReadAllText(Path.Combine(folder, ClassSheet.ClassesFile)),
                File.ReadAllText(Path.Combine(folder, ClassSheet.SkillsFile)),
                File.ReadAllText(Path.Combine(folder, ClassSheet.PassivesFile)),
                File.ReadAllText(Path.Combine(folder, LifeSkillSheet.SkillsFile)),
                File.ReadAllText(Path.Combine(folder, LifeSkillSheet.PassivesFile)));
            foreach (string error in data.Errors) Console.Error.WriteLine(error);
            if (!data.Success) Environment.Exit(1);
            var unknown = ids.Where(id => data.Classes.All(c => c.Id != id)).ToList();
            if (unknown.Count > 0)
            {
                Console.Error.WriteLine($"없는 클래스: {string.Join(", ", unknown)} (있는 것: {string.Join(", ", data.Classes.Select(c => c.Id))})");
                Environment.Exit(1);
            }
            return ClassRules.Choose(data, ids, ids.Length).ToArray();
        }

        static string FindFolder(string relativePath)
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
            {
                for (var dir = new DirectoryInfo(start); dir != null; dir = dir.Parent)
                {
                    string candidate = Path.Combine(dir.FullName, relativePath);
                    if (Directory.Exists(candidate)) return candidate;
                }
            }
            throw new DirectoryNotFoundException(relativePath);
        }
    }
}
