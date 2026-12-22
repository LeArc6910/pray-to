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
//   dotnet run --project DevTools/ArtPreview/PatternStage -- <boss id> [attack ids] [--phase n] [--sheet] [--list] [--out folder]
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
                else if (args[i] == "--sheet" || args[i] == "--dark" || args[i] == "--list") options[args[i]] = "";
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
                foreach (var (body, attack) in attacks) Console.WriteLine($"{attack.Id} {attack.Name} · {body.Name} · {attack.Shape} · {(attack.Phases.Any() ? string.Join("|", attack.Phases) : "모든 ")}페이즈 · 경고 {attack.Telegraph:0.0}초");
                return 0;
            }
            // "first>second": the first played unseen before the second is filmed (ice_shard>frost_mirror).
            var before = new Dictionary<string, string>();
            if (words.Count > 1)
            {
                var wanted = words[1].Split(',').Select(w => w.Split('>')).ToList().ConvertAll(w =>
                {
                    if (w.Length > 1) before[w[^1]] = w[0];
                    return w[^1];
                });
                foreach (string id in before.Values.Where(id => attacks.All(a => a.Attack.Id != id)).ToList()) wanted.Add(id);
                foreach (string id in wanted.Where(id => attacks.All(a => a.Attack.Id != id))) Console.WriteLine($"{id}: 그런 공격이 없다");
                attacks = attacks.Where(a => wanted.Contains(a.Attack.Id)).ToList();
            }
            Settings.Darkness = options.ContainsKey("--dark");
            string folder = options.TryGetValue("--out", out string given) ? given : Path.Combine(Root(), "DevTools", "ArtPreview", "out", "patterns", boss.Id);
            Directory.CreateDirectory(folder);
            var clock = Stopwatch.StartNew();
            var stage = new Stage(data, boss);
            Console.WriteLine($"{boss.Name}: 월드 {clock.Elapsed.TotalSeconds:0.0}초");
            int hit = 0;
            foreach (var (body, attack) in attacks.OrderBy(a => a.Attack.Phases.Count == 0 ? 1 : a.Attack.Phases.Min()))
            {
                clock.Restart();
                int phase = options.TryGetValue("--phase", out string p) ? int.Parse(p) : attack.Phases.Count == 0 ? 1 : attack.Phases.Min();
                var film = stage.Film(body.Id, attack, phase, before.TryGetValue(attack.Id, out string first) ? first : null);
                if (film == null)
                {
                    Console.WriteLine($"{attack.Id} {attack.Name}: 쓰게 하지 못했다");
                    hit++;
                    continue;
                }
                string path = Path.Combine(folder, attack.Id + ".gif");
                Gif.Save(path, film.Width, film.Height, Colours.Fit(film.Frames));
                if (options.ContainsKey("--sheet")) film.SaveSheet(Path.Combine(folder, attack.Id + ".png"));
                if (film.Hits > 0) hit++;
                Console.WriteLine($"{attack.Id} {attack.Name}: {film.Frames.Count / (float)Stage.FramesPerSecond:0.0}초, {new FileInfo(path).Length / 1024}KB, "
                    + (film.Hits > 0 ? $"{film.Hits}번 맞음(피하지 못했다)" : "피함") + $" ({clock.Elapsed.TotalSeconds:0.0}초 걸림)");
                if (stage.WallUnseenInGame) Console.WriteLine($"  주의: 이 벽은 게임 화면에는 안 그려진다(WorldView.DrawWave가 이 보스 방을 모른다). GIF에는 그려 넣었다.");
            }
            Console.WriteLine(folder);
            return hit > 0 ? 2 : 0;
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
