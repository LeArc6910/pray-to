using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Game.Core;
using UnityEngine;
using Collision = Game.Core.Collision;

namespace Game.Client
{
    // What the run test plays (SmokeTest.cs), in the order of what matters most: when its time runs out the last of it
    // is skipped, and said so. All of it is in the test ground (Docs/TestGround.md), which saves nothing.
    sealed partial class SmokeTest
    {
        World World => _root.HostWorld;
        Player Player => _root.HostPlayer;
        WorldClient Client => _root.LocalClient;
        Vec2 _stand;

        IEnumerator Everything()
        {
            yield return OpenTitles();
            yield return EnterTestGround();
            if (_root != null && _root.InTestGround && _root.Playing)
            {
                yield return Prepare();
                foreach (var kit in _root.ClassSheet.Classes) yield return PlayClass(kit);
                yield return PlayWeaponArts();
                yield return OpenWindows(touch: false);
                yield return OpenWindows(touch: true);
                foreach (var boss in _root.BossSheet.Bosses) if (!boss.IsSecond) yield return FightBoss(boss);
                foreach (var kit in _root.ClassSheet.Classes) yield return PlayForks(kit);
            }
            else Skip("ground", "시험장", "시험장이 시작되지 않아 스킬·보스·창을 하나도 시험하지 못했다");
            yield return StartEveryType();
        }

        // ---- The start menu, and into the test ground.

        IEnumerator OpenTitles()
        {
            StartStep("title", "시작 화면");
            for (float until = Time.realtimeSinceStartup + 60; _root == null && Time.realtimeSinceStartup < until;)
            {
                _root = FindAnyObjectByType<GameRoot>();
                yield return null;
            }
            if (_root == null) throw new InvalidOperationException("60초 안에 GameRoot가 나오지 않았다");
            yield return Wait(2);
            yield return Picture("title");
            yield return EndStep();
            foreach (string page in new[] { "characters", "make", "worlds", "newworld", "together", "saves", "settings", "keys", "main" })
            {
                StartStep("title", page);
                if (!_root.OpenTitle(page)) _step.how = "열리지 않음";
                yield return Wait(0.5f);
                yield return Picture("title-" + page);
                yield return EndStep();
            }
        }

        IEnumerator EnterTestGround()
        {
            StartStep("ground", "시험장 들어가기");
            _root.StartTestGroundNow();
            for (float until = Time.realtimeSinceStartup + 240; !_root.Playing && Time.realtimeSinceStartup < until;) yield return null;
            if (!_root.Playing) throw new InvalidOperationException("240초 안에 시험장이 시작되지 않았다: " + _root.Status);
            yield return Wait(1);
            yield return Picture("ground");
            yield return EndStep();
        }

        string Do(string command)
        {
            string answer = Playtest.Act(_root, command);
            if (answer.StartsWith("할 수 없다", StringComparison.Ordinal)) throw new InvalidOperationException($"'{command}': {answer}");
            return answer;
        }

        IEnumerator Prepare()
        {
            StartStep("ground", "준비");
            Do("test level 60");
            Do("test undying on");
            World.MonstersHold = true;
            Do("test field Cave 1");
            yield return Wait(0.5f);
            _stand = Player.Position;
            yield return EndStep();
        }

        // ---- Skills.

        // As much as anything asks: a skill is tried for what it draws, not for what it costs.
        void Refill()
        {
            var player = Player;
            player.Health = player.Stats.MaxHealth;
            player.Mana = player.Stats.MaxMana;
            player.MechanicValue = player.Mechanic?.Max ?? 0;
            player.UltimateCooldown = 0;
            player.InventoryVersion++;
        }

        // Back where the class began when a dash or a push took them off, with two tough monsters by to be hit. The aim is at the nearer.
        Vec2 Targets()
        {
            if (Vec2.Distance(Player.Position, _stand) > 1.5f) TestGround.Move(Player, _stand);
            var near = World.Enemies.Where(e => Vec2.Distance(e.Position, _stand) < 5).ToList();
            if (near.Count < 2)
            {
                var kind = _root.MonsterSheet.Monsters.FirstOrDefault(m => m.Id == "cave_beetle") ?? _root.MonsterSheet.Monsters[0];
                near.AddRange(World.SpawnForTest(kind, Collision.Resolve(World.Map, _stand + new Vec2(2, 0), World.PlayerRadius), EliteRank.None, 2));
            }
            foreach (var enemy in near)
            {
                enemy.MaxHealth = 5000;
                enemy.Health = 5000;
            }
            return Toward(near);
        }

        Vec2 Toward(IEnumerable<Enemy> near)
        {
            var target = near.OrderBy(e => Vec2.Distance(e.Position, Player.Position)).FirstOrDefault();
            return target == null || Vec2.Distance(target.Position, Player.Position) < 0.05f ? new Vec2(1, 0) : (target.Position - Player.Position).Normalized;
        }

        void Choose(ClassDefinition kit)
        {
            Player.EndForm();
            Player.SkillRanks.Clear();
            Player.Forks.Clear();
            Do("test classes " + kit.Id);
            World.TeachAll(Player, SkillRules.MaxRank);
            Do("test gear 5 " + (kit.Weapon switch { SkillTag.Ranged => "bow", SkillTag.Magic => "staff", _ => "sword" }));
            World.ClearMonstersNear(_stand, 12);
            Refill();
        }

        IEnumerator PlayClass(ClassDefinition kit)
        {
            StartStep("class", kit.Id);
            Choose(kit);
            yield return Wait(0.5f);
            yield return EndStep();
            foreach (var skill in kit.Skills.Where(s => !s.IsUltimate))
            {
                if (skill.IsPassive) Skip("skill", $"{kit.Id}/{skill.Id}", "패시브라 쓰는 순간이 없다");
                else yield return PlaySkill("skill", $"{kit.Id}/{skill.Id}", skill, 0.4f, 2.5f, true);
            }
            foreach (var skill in kit.Ultimates.ToList())
            {
                Player.EndForm();
                foreach (var other in kit.Ultimates) Player.SkillRanks.Remove(other);
                Player.SkillRanks[skill] = SkillRules.MaxRank;
                yield return PlaySkill("ultimate", $"{kit.Id}/{skill.Id}", skill, 1, 5, true);
            }
        }

        // The other two ways a skill can go, quicker and with no pictures.
        IEnumerator PlayForks(ClassDefinition kit)
        {
            var forked = kit.Skills.Where(s => s.HasFork && !s.IsPassive).ToList();
            if (forked.Count == 0) yield break;
            if (Over(0.95f))
            {
                Skip("fork", kit.Id, "시간이 모자랐다");
                yield break;
            }
            StartStep("class", kit.Id + " 갈림");
            // The bosses took the player away.
            TestGround.Move(Player, _stand);
            Choose(kit);
            yield return Wait(0.5f);
            yield return EndStep();
            for (int fork = 1; fork <= 2; fork++)
                foreach (var skill in forked)
                {
                    string name = $"{kit.Id}/{skill.Id} {(fork == 1 ? "ㄱ" : "ㄴ")}";
                    if (Over(0.95f))
                    {
                        Skip("fork", name, "시간이 모자랐다");
                        continue;
                    }
                    if (skill.IsUltimate)
                    {
                        Player.EndForm();
                        foreach (var other in kit.Ultimates) Player.SkillRanks.Remove(other);
                        Player.SkillRanks[skill] = SkillRules.MaxRank;
                    }
                    Player.Forks[skill] = fork;
                    yield return PlaySkill("fork", name, skill, 0.3f, 1, false);
                }
        }

        IEnumerator PlaySkill(string kind, string name, SkillDefinition skill, float least, float most, bool picture)
        {
            StartStep(kind, name);
            yield return UseSkill(skill);
            yield return Wait(0.3f);
            if (picture) yield return Picture($"{kind}-{name.Replace('/', '-')}");
            yield return Wait(Mathf.Max(0, least - 0.3f));
            int before = _stepErrors;
            yield return Until(() => _root.SkillFxAlive == 0 || ErrorCount > before, most - least);
            yield return EndStep();
        }

        // Used as a player's press is, through the client; where the client will not (it guesses at what the host knows),
        // on the host, which draws the same.
        IEnumerator UseSkill(SkillDefinition skill)
        {
            var aim = Targets();
            Refill();
            if (skill.Rule == SkillRuleNames.Assassinate) Player.Rogue.HideTicks = World.TicksPerSecond * 3;
            if (skill.IsUltimate)
            {
                yield return Until(() => Client.Ultimate?.Id == skill.Id && Client.UltimateReady, 1);
                bool sent = _root.UseUltimate(aim);
                yield return Wait(0.15f);
                if (sent && Player.UltimateCooldown > 0) _step.how = "클라이언트";
                else if (World.UseUltimate(Player.Id, aim)) _step.how = "호스트";
                else NotUsed();
                yield break;
            }

            if (skill.IsFormSkill)
            {
                if (Player.Form != skill.Form)
                {
                    Player.EndForm();
                    string rule = skill.Form == DruidForms.Wolf ? SkillRuleNames.WolfForm : SkillRuleNames.BearForm;
                    var shift = Player.Classes.SelectMany(c => c.Skills).First(s => s.Rule == rule);
                    int at = SlotFor(shift);
                    Player.ClearCooldown(shift);
                    if (at < 0 || !World.UseSkill(Player.Id, at, aim)) throw new InvalidOperationException($"{shift.Id}(으)로 변신하지 못했다");
                    yield return Wait(0.2f);
                    Refill();
                }
            }
            else if (Player.Form != 0) Player.EndForm();

            int slot = SlotFor(skill);
            if (slot < 0)
            {
                NotUsed("칸에 넣지 못함");
                yield break;
            }
            Player.ClearCooldown(skill);
            if (Player.HasBuff(slot)) Player.EndBuff(slot);
            Player.InventoryVersion++;
            yield return Until(() => slot < Client.Skills.Count && Client.Skills[slot].Id == skill.Id && Client.CooldownLeft(slot) <= 0 && Client.Mana >= Client.ManaCost(skill), 1);
            if (skill.Rule == SkillRuleNames.Assassinate) Player.Rogue.HideTicks = World.TicksPerSecond * 3;
            bool Used() => Player.Skills.Count <= slot || Player.Skills[slot] != skill || Player.CooldownTicks(slot) > 0 || Player.HasBuff(slot);
            bool asked = slot < Client.Skills.Count && Client.Skills[slot].Id == skill.Id && _root.UseSkill(slot, aim);
            yield return Until(Used, 0.3f);
            if (asked && Used()) _step.how = "클라이언트";
            else if (World.UseSkill(Player.Id, slot, aim)) _step.how = "호스트";
            else NotUsed();
        }

        void NotUsed(string why = "쓰지 못함")
        {
            _step.outcome = "skipped";
            _step.how = why;
        }

        // The skill's slot; one that has none is put in the first, the rest after it (more skills than slots).
        int SlotFor(SkillDefinition skill)
        {
            int slot = Player.Skills.ToList().IndexOf(skill);
            if (slot >= 0 || skill.IsFormSkill) return slot;
            var all = ClassRules.AllSkillsFor(Player.Classes);
            var order = new List<int> { all.IndexOf(skill) };
            order.AddRange(Player.Skills.Select(s => all.IndexOf(s)).Where(i => i >= 0).Take(Math.Max(0, Player.Skills.Count - 1)));
            Player.ChangeKit(Player.Classes, order);
            foreach (var known in Player.Skills) Player.ClearCooldown(known);
            return Player.Skills.ToList().IndexOf(skill);
        }

        IEnumerator PlayWeaponArts()
        {
            StartStep("class", "무기 기술 준비");
            Choose(_root.ClassSheet.Classes[0]);
            yield return EndStep();
            foreach (var kind in _root.LootSheet.WeaponKinds.Where(k => k.Art != null))
            {
                StartStep("art", kind.Id);
                Do("test gear 5 " + kind.Id);
                Targets();
                yield return Wait(0.5f);
                // A dagger's needs somebody right ahead.
                var target = World.Enemies.OrderBy(e => Vec2.Distance(e.Position, Player.Position)).First();
                var aim = Toward(new[] { target });
                TestGround.Move(Player, Collision.Resolve(World.Map, target.Position - aim * (target.Definition.Radius + World.PlayerRadius + 0.3f), World.PlayerRadius));
                Player.ArtReady.Clear();
                Refill();
                yield return Wait(0.2f);
                aim = Toward(new[] { target });
                bool asked = _root.UseWeaponArt(aim);
                yield return Until(() => Player.ArtReady.Count > 0, 0.3f);
                if (asked && Player.ArtReady.Count > 0) _step.how = "클라이언트";
                else if (World.UseWeaponArt(Player.Id, aim)) _step.how = "호스트";
                else NotUsed();
                yield return Wait(0.3f);
                if (kind.Art.Holds)
                {
                    yield return Wait(0.3f);
                    if (!_root.ReleaseWeaponArt(aim)) World.ReleaseWeaponArt(Player.Id, aim);
                    yield return Wait(0.1f);
                }
                yield return Picture("art-" + kind.Id);
                yield return Wait(1.2f);
                yield return EndStep();
            }
        }

        // ---- Windows.

        IEnumerator OpenWindows(bool touch)
        {
            string how = touch ? " (터치)" : "";
            bool upright = touch && !Application.isMobilePlatform;
            Controls.ForceTouch(touch || Application.isMobilePlatform);
            // A phone held upright, in points about as wide as one.
            int width = Screen.width, height = Screen.height;
            if (upright) Screen.SetResolution(405, 720, false);
            yield return Wait(0.5f);
            TestGround.Move(Player, _stand);
            World.ClearMonstersNear(_stand, 12);

            IEnumerator Look(string name, Action open, Func<bool> stands)
            {
                StartStep("window", name + how);
                open();
                yield return Wait(0.5f);
                if (!stands()) _step.how = "열리지 않음";
                yield return Picture($"window{(touch ? "-touch" : "")}-{name}");
                yield return EndStep();
            }

            foreach (var screen in ScreenStack.All.Concat(new[] { GameScreen.Settings }).Distinct())
                yield return Look(screen.ToString(), () => _root.ShowScreen(screen), () => _root.OpenScreen == screen);
            foreach (InventoryWindow.JournalSection section in Enum.GetValues(typeof(InventoryWindow.JournalSection)))
                yield return Look("Journal-" + section, () => _root.ShowJournal(section), () => _root.OpenScreen == GameScreen.Journal);
            foreach (string page in new[] { "레벨", "장비", "이동", "몬스터", "생존", "기록" })
                yield return Look("Test-" + page, () => Do("test panel " + page), () => _root.OpenScreen == GameScreen.Test);
            _root.ShowScreen(GameScreen.None);

            // The encounter windows need their thing in reach: laid round the player, the merchant's stall by itself.
            StartStep("window", "상자·작업대·모루 놓기" + how);
            int x = TileMap.Cell(Player.Position.X), y = TileMap.Cell(Player.Position.Y);
            TestGround.Move(Player, TileMap.Center(x, y));
            World.Build(x, y, TileType.Floor);
            World.Build(x - 1, y, TileType.Chest);
            World.Build(x + 1, y, TileType.Workbench);
            World.Build(x, y + 1, TileType.Furnace);
            World.Build(x, y - 1, TileType.Anvil);
            yield return Wait(1);
            yield return EndStep();
            foreach (var screen in new[] { GameScreen.Chest, GameScreen.Station, GameScreen.Anvil })
                yield return Look(screen.ToString(), () => _root.ShowScreen(screen), () => _root.OpenScreen == screen);
            _root.ShowScreen(GameScreen.None);
            var merchant = World.Npcs.Merchant;
            if (merchant == null) Skip("window", "Shop" + how, "상인이 없다");
            else
            {
                World.Build(x - 1, y, merchant.Tile);
                yield return Wait(0.7f);
                yield return Look("Talk", () => _root.TalkMerchantNear(), () => _root.Talking);
                yield return Look("Shop", () => _root.ShowBag("상인"), () => _root.OpenScreen == GameScreen.Shop);
            }
            _root.ShowScreen(GameScreen.None);
            foreach (var (dx, dy) in new[] { (-1, 0), (1, 0), (0, 1), (0, -1) }) World.Build(x + dx, y + dy, TileType.Floor);

            yield return Look("Hub", () => _root.ShowHub(true), () => _root.HubOpen);
            yield return Look("Hub-ask", () => _root.AskLeave(), () => _root.LeaveAsked);
            _root.ShowHub(false);
            if (upright) Screen.SetResolution(width, height, false);
            Controls.ForceTouch(Application.isMobilePlatform);
            yield return Wait(0.5f);
        }

        // ---- Bosses: each enters, does everything it can, is hurt into its next phases, and falls.

        Vec2 BesideBoss(Boss boss) =>
            Playtest.Nearest(World.Map, TileMap.Cell(boss.Home.X), TileMap.Cell(boss.Home.Y) - 4, (x, y) => Playtest.Walkable(World.Map, x, y)
                && !Collision.Overlaps(World.Map, TileMap.Center(x, y), World.PlayerRadius)) ?? boss.Home;

        IEnumerator FightBoss(BossDefinition definition)
        {
            if (Over(0.8f))
            {
                Skip("boss", definition.Id, "시간이 모자랐다");
                yield break;
            }
            StartStep("boss", definition.Id + " 등장");
            World.ReviveBoss(definition.Id);
            var boss = World.Bosses.FirstOrDefault(b => b.Definition.Id == definition.Id) ?? World.OpenLairOf(definition.Id);
            if (boss == null)
            {
                NotUsed("이 세계에 방이 없다");
                yield return EndStep();
                yield break;
            }
            Refill();
            TestGround.Move(Player, BesideBoss(boss));
            yield return Wait(0.5f);
            Wake(boss, entrance: true);
            yield return Wait(1);
            yield return Picture("boss-" + definition.Id);
            yield return Until(() => boss.State != BossState.Enter && boss.State != BossState.Roar, 10, 3);
            yield return EndStep();

            var pair = boss.Twin == null ? new[] { boss } : new[] { boss, boss.Twin };
            foreach (var one in pair)
                foreach (var attack in one.Definition.Attacks)
                {
                    string name = $"{one.Definition.Id}/{attack.Id}";
                    if (Over(0.85f)) Skip("attack", name, "시간이 모자랐다");
                    else yield return StrikeWith(boss, one, attack, name);
                }

            StartStep("boss", definition.Id + " 국면");
            Ready(boss);
            var last = pair[pair.Length - 1];
            foreach (float share in new[] { 0.6f, 0.3f })
            {
                yield return Until(() => !boss.Invulnerable, 6, 3);
                foreach (var one in pair) if (!one.IsDead && one.Health > one.MaxHealth * share) World.Hurt(one, Player, one.Health - one.MaxHealth * share);
                yield return Wait(2, 2);
            }
            yield return Picture($"boss-{definition.Id}-phase");
            _step.how = $"국면 {boss.Phase}";
            yield return EndStep();

            StartStep("boss", definition.Id + " 쓰러짐");
            bool Fallen() => pair.All(b => b.IsDead);
            for (int blow = 0; blow < 12 && !Fallen(); blow++)
            {
                yield return Until(() => pair.Any(b => !b.IsDead && !b.Invulnerable), 3, 3);
                foreach (var one in pair) if (!one.IsDead) World.Hurt(one, Player, one.MaxHealth * 20);
                yield return Wait(0.5f);
            }
            _step.how = Fallen() ? "" : "쓰러뜨리지 못함";
            yield return Picture($"boss-{definition.Id}-fall");
            yield return Wait(2, 2);
            yield return EndStep();
            if (!Fallen()) foreach (var one in pair) World.ForceSleep(one);
        }

        void Wake(Boss boss, bool entrance)
        {
            if (!entrance || !World.ForceEntrance(boss, false)) World.WakeNow(boss);
            foreach (var one in new[] { boss, boss.Twin }) if (one != null) World.JoinFight(one, Player);
        }

        // Awake and whole, the player on its floor and in its fight.
        void Ready(Boss boss)
        {
            Refill();
            if (Vec2.Distance(Player.Position, boss.Home) > boss.ArenaRadius * 0.8f) TestGround.Move(Player, BesideBoss(boss));
            if (boss.State == BossState.Dormant) Wake(boss, entrance: false);
            else World.JoinFight(boss, Player);
            foreach (var one in new[] { boss, boss.Twin }) if (one != null && !one.IsDead) one.Health = one.MaxHealth;
        }

        IEnumerator StrikeWith(Boss boss, Boss one, BossAttack attack, string name)
        {
            StartStep("attack", name);
            Ready(boss);
            yield return Until(() => boss.State != BossState.Enter && boss.State != BossState.Roar && boss.State != BossState.Dormant, 6, 3);
            if (!World.ForceAttack(one, attack.Id)) NotUsed();
            else
            {
                bool Striking() => new[] { boss, boss.Twin }.Any(b => b != null && (b.State == BossState.Telegraph || b.State == BossState.Charge || b.State == BossState.Announce));
                float half = Mathf.Clamp(attack.Telegraph * 0.7f, 0.3f, 2);
                yield return Wait(half);
                yield return Picture("attack-" + name.Replace('/', '-'));
                yield return Until(() => !Striking() && _root.MarksShown == 0, 8, 3);
                yield return Wait(0.4f, 2);
            }
            yield return EndStep();
        }

        // ---- What nothing above touched: every type's static fields set up once, where an order gone wrong throws.

        IEnumerator StartEveryType()
        {
            int done = 0;
            foreach (var assembly in new[] { typeof(World).Assembly, typeof(GameRoot).Assembly })
            {
                StartStep("types", assembly.GetName().Name);
                foreach (var type in TypesOf(assembly))
                {
                    if (type.ContainsGenericParameters) continue;
                    try
                    {
                        RuntimeHelpers.RunClassConstructor(type.TypeHandle);
                        done++;
                    }
                    catch (Exception e)
                    {
                        Debug.LogException(new InvalidOperationException($"{type.FullName}의 정적 초기화가 실패한다", e));
                    }
                }
                _step.how = $"형식 {done}개";
                yield return EndStep();
            }
        }

        static Type[] TypesOf(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException e)
            {
                return e.Types.Where(t => t != null).ToArray();
            }
        }
    }
}
