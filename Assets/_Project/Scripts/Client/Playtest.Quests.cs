using System;
using System.Linq;
using Game.Core;

namespace Game.Client
{
    // The side quests for the playtests (Docs/Playtest.md quests, 2026-12-27): a small sheet of the tests' own, so every way
    // a quest can go stands on screen whatever the shipped quests.csv holds.
    static partial class Playtest
    {
        // The sheet read in the place of quests.csv, or null for the shipped one ("quests test", on the title).
        internal static string Quests { get; set; }

        internal const string TestQuests =
            "quest,stage,chapter,slot,name,who,opens,lines,goal,todo,time,found,reward,hint,rumor,choices,next,thanks\n" +
            "test_paper,ask,4장 · 가라앉은 왕관,person,젖은 종이,harbor_master,,[생각] 부두에 종이가 한 장 붙어 있네. 물에 젖어 글씨가 번졌어.|[보통] 자네 눈이 나보다 밝겠지. 한번 봐 주게.,look:mist_harbor:3:1,항구 바닥에 붙은 종이를 살펴본다,,젖은 종이다. 이름이 여럿 적혀 있다.|@harbor_master [슬픔] 그건 배에 탔던 사람들이네.,,항구 가운데에서 반짝이는 곳,항구에 젖은 종이가 붙어 있다,,,\n" +
            "test_paper,tell,,,,harbor_master,,[생각] 이름을 어떻게 하면 좋겠나?,,,,,,,,\"가족에게 전하자>given|덮어 두자>kept|루에게 물어보자{past:60|루가 아직 멀리 있다}>kept\",,\n" +
            "test_paper,given,,,,harbor_master,,[기쁨] 그러지. 내일 배편에 부치겠네.,,,,,xp:200|coin:20,,,,end,\n" +
            "test_paper,kept,,,,harbor_master,,[슬픔] 알겠네. 내 서랍에 넣어 두지.,,,,,xp:200|coin:20,,,,end,\n" +
            "test_bait,bring,4장 · 가라앉은 왕관,life,말랑한 미끼,fisher_ida,,[기쁨] 슬라임 젤로 미끼를 만들면 큰 놈이 물어! 세 개만 갖다줘.,have:slime_gel:3,,,,xp:150,슬라임이 드롭한다,,,,[기쁨] 말랑말랑하다! 오늘은 큰 놈을 잡을 거야.\n" +
            "test_pack,hunt,4장 · 가라앉은 왕관,fight,부두를 넘보는 무리,harbor_master,,[보통] 밤마다 큰 놈이 졸개를 끌고 온다네. 둘만 쫓아 주게.,elite:2,,,,,정예 무리는 이름이 노랗게 뜬다,,,,\n" +
            "test_pack,thank,,,,harbor_master,,[기쁨] 어젯밤은 조용했네. 이걸 받게.,,,,,xp:300,,,,,\n";

        // quests test|off (on the title: the story is read again), quests (JSON of what stands), quest <id> none|done|<stage>
        // [taken] [<count>] [answer n].
        static string QuestCommand(GameRoot root, string[] words)
        {
            if (words[0] == "quests" && words.Length > 1)
            {
                if (root.Playing || root.Loading) return "error quests: only on the title";
                return UseQuests(root, words[1] == "test" ? TestQuests : null);
            }
            var player = root.HostPlayer;
            var world = root.HostWorld;
            if (words[0] == "quests") return "quests " + QuestsOf(world, player);
            var quest = world.Story?.Quests.FirstOrDefault(q => q.Id == words[1]) ?? throw new ArgumentException($"no quest '{words[1]}'");
            player.Quests.Remove(quest.Id);
            if (words[2] != "none")
            {
                var state = new QuestState { Done = words[2] == "done", Taken = words.Contains("taken") };
                foreach (var stage in quest.Stages.TakeWhile(s => s.Id != words[2]))
                    state.Passed.Add((stage.Id, stage.Choices.Count > 0 ? 1 : 0));
                state.Stage = state.Done ? quest.Stages[quest.Stages.Count - 1].Id : quest.Stage(words[2])?.Id ?? throw new ArgumentException($"no stage '{words[2]}'");
                if (words.Skip(3).FirstOrDefault(w => int.TryParse(w, out _)) is string count) state.Count = Int(count);
                world.RestoreQuests(player, new[] { (quest.Id, state) });
            }
            player.InventoryVersion++;
            return null;
        }

        internal static string UseQuests(GameRoot root, string sheet)
        {
            Quests = sheet;
            var errors = root.ReadStoryAgain();
            return errors.Count == 0 ? null : "error quests: " + string.Join(" / ", errors);
        }

        // "test_paper:ask*,test_bait:done,test_pack:hunt*1": each quest begun, * taken, then the count.
        static string QuestsOf(World world, Player player) => string.Join(",", world.Story?.Quests.Where(q => player.Quests.ContainsKey(q.Id)).Select(q =>
        {
            var state = player.Quests[q.Id];
            return state.Done ? q.Id + ":done" : $"{q.Id}:{state.Stage}{(state.Taken ? "*" : "")}{(state.Count > 0 ? state.Count.ToString() : "")}";
        }) ?? Enumerable.Empty<string>());

        // Where a look of the quests taken sends, or null.
        static Vec2? LookSpot(WorldClient client) =>
            client.CurrentQuests.Where(q => q.Taken).Select(q => client.SpotOf(q.Stage)).FirstOrDefault(at => at != null);
    }
}
