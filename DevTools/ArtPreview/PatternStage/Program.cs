using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Game.Core;
using UnityEngine;

// Films one attack of a boss as a moving GIF, for the 확인 page (Docs/EndgameHandover.md 6): its warning, its blow, and
// where to stand. The world, the boss and its attack are the game's own (Game.Core), and the picture is the game's own
// screen code (WorldView) drawn on the stand-in for Unity in Unity/. A white ring is the player, a green one the spot
// they make for. Any boss: its id is all that changes.
//
//   dotnet run --project DevTools/ArtPreview/PatternStage -- <boss id> [attack ids] [--phase n] [--sheet] [--wide] [--announce] [--portrait] [--list] [--out folder]
//   (attack ids: a,b,c; "a>b" plays a unseen first, for what it leaves standing)
namespace Game.Client
{
    static class PatternStage
    {
        static int Main(string[] args)
        {
            var words = new List<string>();
            var options = new Dictionary<string, string>();
            for (int i = 0; i < args.Length; i++)
            {
                if (!args[i].StartsWith("--")) words.Add(args[i]);
                else if (args[i] == "--sheet" || args[i] == "--dark" || args[i] == "--wide" || args[i] == "--portrait" || args[i] == "--announce" || args[i] == "--still" || args[i] == "--reel" || args[i] == "--fight" || args[i] == "--list" || args[i] == "--eyes" || args[i] == "--game") options[args[i]] = "";
                else options[args[i]] = args[++i];
            }
            var data = GameData.Load();
            if (words.Count == 0 || !data.Bosses.Bosses.Any(b => b.Id == words[0]))
            {
                Console.WriteLine("보스 id를 적는다: " + string.Join(" ", data.Bosses.Fights.Select(b => b.Id)));
                return 1;
            }
            var boss = data.Bosses.Find(words[0]);
            var bodies = boss.Twin == null ? new[] { boss } : new[] { boss, boss.Twin };
            // A joint attack is both bodies': the first's row stands for it.
            var attacks = bodies.SelectMany(b => b.Attacks.Select(a => (Body: b, Attack: a))).GroupBy(p => p.Attack.Id).Select(g => g.First()).ToList();
            if (options.ContainsKey("--list"))
            {
                if (boss.Arena?.Kind == ArenaKind.Clock) foreach (var show in Stage.DialShows) Console.WriteLine($"{show.Id} {show.Name} · 바닥 장치 · {show.Phase}페이즈부터");
                foreach (var (body, attack) in attacks) Console.WriteLine($"{attack.Id} {attack.Name} · {body.Name} · {attack.Shape} · {(attack.Phases.Any() ? string.Join("|", attack.Phases) : "모든 ")}페이즈 · 경고 {attack.Telegraph:0.0}초");
                return 0;
            }
            // "first>second": the first played unseen before the second is filmed (ice_shard>frost_mirror).
            // What a clock's floor does by itself (Stage.DialShows). Its hands are rows of the sheet it never uses as attacks.
            var shows = new List<(string Id, string Name, int Phase)>();
            if (boss.Arena?.Kind == ArenaKind.Clock)
            {
                attacks.RemoveAll(a => a.Attack.Id.EndsWith("_hand"));
                shows.AddRange(Stage.DialShows.Where(d => words.Count < 2 || words[1].Split(',').Contains(d.Id)));
                if (words.Count > 1) words[1] = string.Join(",", words[1].Split(',').Where(w => Stage.DialShows.All(d => d.Id != w)));
            }
            var before = new Dictionary<string, string>();
            if (words.Count > 1)
            {
                var wanted = words[1].Split(',', StringSplitOptions.RemoveEmptyEntries).Select(w => w.Split('>')).ToList().ConvertAll(w =>
                {
                    if (w.Length > 1) before[w[^1]] = w[0];
                    return w[^1];
                });
                foreach (string id in before.Values.Where(id => attacks.All(a => a.Attack.Id != id)).ToList()) wanted.Add(id);
                foreach (string id in wanted.Where(id => id != "fall" && attacks.All(a => a.Attack.Id != id))) Console.WriteLine($"{id}: 그런 공격이 없다");
                attacks = attacks.Where(a => wanted.Contains(a.Attack.Id)).ToList();
            }
            if (options.TryGetValue("--fps", out string fps)) Stage.FramesPerSecond = Math.Clamp(int.Parse(fps), 10, 50);
            Settings.Darkness = options.ContainsKey("--dark");
            Settings.ReduceMotion = options.ContainsKey("--still");
            string folder = options.TryGetValue("--out", out string given) ? given : Path.Combine(Root(), "DevTools", "ArtPreview", "out", "patterns", boss.Id);
            Directory.CreateDirectory(folder);
            var clock = Stopwatch.StartNew();
            var stage = new Stage(data, boss) { Wide = options.ContainsKey("--wide") };
            // The vein eater with one ore in him (--ore iron, crystal or coal), in its own phase if the attack is in it, or else in
            // the first one he can have eaten it in.
            if (options.TryGetValue("--ore", out string ore)) stage.Ore = Enum.Parse<VeinOre>(ore, true);
            // The vein broken first in his raid from below, as a player would (--crack iron, crystal or coal), and one try alone
            // (--take 0 and on), so that several can be filmed beside one another.
            if (options.TryGetValue("--crack", out string crack)) stage.Crack = Enum.Parse<VeinOre>(crack, true);
            if (options.TryGetValue("--take", out string take)) stage.Only = int.Parse(take);
            Console.WriteLine($"{boss.Name}: 월드 {clock.Elapsed.TotalSeconds:0.0}초");
            // Her frames written out, or pictures put in place of them (SamuraiFrames.cs).
            if (options.TryGetValue("--dump", out string dump) && boss.Id == WorldView.SamuraiId)
            {
                SamuraiFrames.Dump(dump);
                return 0;
            }
            if (options.TryGetValue("--frames", out string frames))
            {
                if (boss.Id == WorldView.SamuraiId) SamuraiFrames.Put(frames);
                else if (LiveFrames.Draws(boss.Id)) stage.Live = LiveFrames.Put(frames);
                else Console.WriteLine($"--frames: {boss.Id}의 장을 끼우는 코드가 없다");
            }
            if (dump != null)
            {
                if (!LiveFrames.Draws(boss.Id) || !options.ContainsKey("--clip")) Console.WriteLine($"--dump: {boss.Id}는 --clip과 함께 쓴다(LiveFrames.cs)");
                else stage.Live = LiveFrames.Dump(dump);
            }
            // From its waking to its fall with those pictures on (Fight.cs).
            if (options.ContainsKey("--fight"))
            {
                if (stage.Live == null || !Stage.Fightable(boss.Id) || dump != null)
                {
                    Console.WriteLine("--fight: void_devourer, red_dragon, black_hydra 가운데 하나와 --frames 폴더가 있어야 한다(Fight.cs)");
                    return 1;
                }
                return stage.Fight(folder, options.ContainsKey("--portrait")) ? 0 : 2;
            }
            // One motion at a time, the player stood on one side (Clip.cs).
            if (options.TryGetValue("--clip", out string clips))
            {
                if (options.ContainsKey("--portrait")) stage.ReelTiles = (11, 20);
                if (options.TryGetValue("--feet", out string feet)) stage.BareFeet = int.Parse(feet);
                stage.Eyes = options.ContainsKey("--eyes");
                if (options.ContainsKey("--game")) stage.GameScreen = options.ContainsKey("--portrait") ? (1080, 2340) : (1280, 720);
                int missed = 0;
                foreach (string what in clips.Split(','))
                {
                    var owner = bodies.FirstOrDefault(b => b.Attacks.Any(a => a.Id == what)) ?? (options.TryGetValue("--body", out string of) ? bodies.First(b => b.Id == of) : boss);
                    int phase = options.TryGetValue("--phase", out string on) ? int.Parse(on) : Math.Max(1, owner.Attacks.FirstOrDefault(a => a.Id == what)?.Phases.DefaultIfEmpty(1).Min() ?? 1);
                    if (stage.Clip(owner.Id, what, options.TryGetValue("--face", out string face) ? face : "side", phase, folder)) continue;
                    Console.WriteLine($"{what}: 찍지 못했다");
                    missed++;
                }
                return missed > 0 ? 2 : 0;
            }
            // The boss left to itself and its body measured frame by frame (Reel.cs).
            if (options.TryGetValue("--motion", out string length))
            {
                if (options.ContainsKey("--portrait")) stage.ReelTiles = (11, 20);
                foreach (var body in bodies)
                    stage.Reel(body.Id, float.Parse(length, System.Globalization.CultureInfo.InvariantCulture), options.TryGetValue("--phase", out string on) ? int.Parse(on) : 1, folder, options.ContainsKey("--reel"), bodies.Length > 1 ? body.Id + "_" : "", body == bodies[bodies.Length - 1]);
                return 0;
            }
            int hit = 0;
            stage.Portrait = options.ContainsKey("--portrait");
            stage.Wide |= stage.Portrait;
            stage.Announce = options.ContainsKey("--announce");
            // (The phases only go up, so what a floor shows is taken in its phase's turn.)
            // He is born with iron; from the second phase the two ores he lacks stand as veins, so any of them can be in him.
            int met = stage.Ore == VeinOre.None || stage.Ore == VeinOre.Iron ? 1 : 2;
            int First(BossAttack a) => a.Phases.Count == 0 || a.Phases.Contains((int)stage.Ore) ? Math.Max(1, (int)stage.Ore) : a.Phases.Where(q => q >= met).DefaultIfEmpty(a.Phases.Min()).Min();
            // An attack he no longer has once that ore can be in him is left out.
            attacks = attacks.Where(a => First(a.Attack) >= met).ToList();
            var films = attacks.Select(a => (Phase: First(a.Attack), a.Body, a.Attack, Show: (Id: (string)null, Name: (string)null, Phase: 0)))
                .Concat(shows.Select(d => (d.Phase, Body: boss, Attack: (BossAttack)null, Show: d))).OrderBy(f => f.Phase);
            foreach (var (from, body, attack, show) in films)
            {
                clock.Restart();
                if (attack == null)
                {
                    Save(stage.Show(show.Id, show.Phase), show.Id, show.Name);
                    continue;
                }
                int phase = options.TryGetValue("--phase", out string p) ? int.Parse(p) : First(attack);
                var film = stage.Film(body.Id, attack, phase, before.TryGetValue(attack.Id, out string first) ? first : null);
                if (film == null)
                {
                    Console.WriteLine($"{attack.Id} {attack.Name}: 쓰게 하지 못했다");
                    hit++;
                    continue;
                }
                Save(film, attack.Id, attack.Name);
                if (stage.Unseen) Console.WriteLine("  주의: 벽이나 좁혀 오는 가장자리가 게임 화면에 그려지지 않았다. 게임 코드의 문제다(WorldView.DrawWave, DrawEdge).");
            }
            if (words.Count > 1 && words[1].Split(',').Contains("fall"))
            {
                // How it goes down ("fall"): no attack, the last blow and what follows.
                var film = stage.Fall();
                string path = Path.Combine(folder, "fall.gif");
                Gif.Save(path, film.Width, film.Height, Colours.Fit(film.Frames));
                if (options.ContainsKey("--sheet")) film.SaveSheet(Path.Combine(folder, "fall.png"));
                Console.WriteLine($"fall 쓰러짐: {film.Frames.Count / (float)Stage.FramesPerSecond:0.0}초");
            }
            Console.WriteLine(folder);
            return hit > 0 ? 2 : 0;

            void Save(Film film, string id, string name)
            {
                if (film == null)
                {
                    Console.WriteLine($"{id} {name}: 찍지 못했다");
                    hit++;
                    return;
                }
                string path = Path.Combine(folder, id + ".gif");
                Gif.Save(path, film.Width, film.Height, Colours.Fit(film.Frames));
                if (options.ContainsKey("--sheet")) film.SaveSheet(Path.Combine(folder, id + ".png"));
                if (film.Hits > 0) hit++;
                Console.WriteLine($"{id} {name}: {film.Frames.Count / (float)Stage.FramesPerSecond:0.0}초, {new FileInfo(path).Length / 1024}KB, "
                    + (film.Hits > 0 ? $"{film.Hits}번 맞음(피하지 못했다: {string.Join(", ", film.When)})" : "피함") + $" ({clock.Elapsed.TotalSeconds:0.0}초 걸림)");
            }
        }

        public static string Root()
        {
            string at = AppContext.BaseDirectory;
            while (at != null && !Directory.Exists(Path.Combine(at, "Assets", "_Project"))) at = Path.GetDirectoryName(at);
            return at ?? Directory.GetCurrentDirectory();
        }
    }

    // The game's sheets, each found by its field's name (itemBases: item_bases.csv).
    sealed class GameData
    {
        public LootData Loot;
        public TileData Tiles;
        public MonsterData Monsters;
        public BossData Bosses;
        public ClassData Classes;
        public StoryData Story;
        public NpcData Npcs;

        public static GameData Load()
        {
            var sheets = ScriptableObject.CreateInstance<GameSheets>();
            var files = Directory.GetFiles(Path.Combine(PatternStage.Root(), "Assets", "_Project", "Data"), "*.csv", SearchOption.AllDirectories).ToDictionary(Path.GetFileNameWithoutExtension);
            foreach (var field in typeof(GameSheets).GetFields().Where(f => f.FieldType == typeof(TextAsset)))
            {
                string name = string.Concat(field.Name.Select(c => char.IsUpper(c) ? "_" + char.ToLowerInvariant(c) : c.ToString()));
                if (files.TryGetValue(name, out string path)) field.SetValue(sheets, new TextAsset(File.ReadAllText(path)));
            }
            var data = new GameData { Loot = sheets.LoadLoot(), Monsters = sheets.LoadMonsters(), Classes = sheets.LoadClasses() };
            data.Tiles = sheets.LoadTiles(data.Loot);
            data.Bosses = sheets.LoadBosses(data.Monsters);
            data.Story = sheets.LoadStory(data.Loot, data.Bosses);
            data.Npcs = sheets.LoadNpcs(data.Loot);
            return data;
        }
    }
}
