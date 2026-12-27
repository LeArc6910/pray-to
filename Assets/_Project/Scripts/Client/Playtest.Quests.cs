using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Client
{
    // The side quests for the playtests (Docs/Playtest.md quests, 2026-12-27): a small sheet of the tests' own, so every way
    // a quest can go stands on screen whatever the shipped quests.csv holds.
    static partial class Playtest
    {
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
        // [taken] [<count>] [answer n] (the answer taken wherever one was asked, 1).
        static string QuestCommand(GameRoot root, string[] words)
        {
            var player = root.HostPlayer;
            var world = root.HostWorld;
            if (words[0] == "quests") return "quests " + QuestsOf(world, player);
            var quest = world.Story?.Quests.FirstOrDefault(q => q.Id == words[1]) ?? throw new ArgumentException($"no quest '{words[1]}'");
            player.Quests.Remove(quest.Id);
            // Nothing in the game forgets a quest, so no message says so: the screen's own copy is told here.
            if (words[2] == "none") root.LocalClient?.Quests.Remove(quest.Id);
            if (words[2] != "none")
            {
                var state = new QuestState { Done = words[2] == "done", Taken = words.Contains("taken") };
                // From the fourth word: a stage may be named answer too (spare_spear).
                int answer = Array.IndexOf(words, "answer", 3) is int at && at > 0 ? Int(words[at + 1]) : 1;
                if (!state.Done && quest.Stage(words[2]) == null) throw new ArgumentException($"no stage '{words[2]}'");
                // Along the way that answer takes, to the stage named or the end; to a stage off that way, past all before it.
                var way = new List<QuestStage>();
                for (var stage = quest.Stages[0]; stage != null; stage = quest.Stage(stage.Choices.Count > 0 ? stage.Choices[Math.Min(answer, stage.Choices.Count) - 1].Next : stage.Next))
                {
                    way.Add(stage);
                    if (stage.Id == words[2]) break;
                }
                if (!state.Done && way[way.Count - 1].Id != words[2]) way = quest.Stages.TakeWhile(s => s.Id != words[2]).Append(quest.Stage(words[2])).ToList();
                foreach (var stage in state.Done ? way : way.Take(way.Count - 1)) state.Passed.Add((stage.Id, stage.Choices.Count > 0 ? Math.Min(answer, stage.Choices.Count) : 0));
                state.Stage = way[way.Count - 1].Id;
                if (words.Skip(3).TakeWhile(w => w != "answer").FirstOrDefault(w => int.TryParse(w, out _)) is string count) state.Count = Int(count);
                world.RestoreQuests(player, new[] { (quest.Id, state) });
            }
            player.InventoryVersion++;
            return null;
        }

        internal static string UseQuests(GameRoot root, string sheet)
        {
            GameSheets.QuestsInstead = sheet;
            // The shipped people speak of the shipped quests, which the tests' sheet stands in for.
            var errors = root.ReadStoryAgain().Where(e => sheet == null || !e.Contains("quests.csv에 없습니다")).ToList();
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
