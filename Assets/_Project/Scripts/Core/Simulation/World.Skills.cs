using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // Class skills: novas around the player, projectiles that burst where they land, buffs and summoned spirits. A
    // skill rolls its damage and crit once when used; everything it hits takes that, less its own armor (a spirit
    // rolls each of its hits). Its hits carry the slot + 1 as their Cause (0 is the basic attack), for balancing
    // tools. See Docs/Classes.md.
    public sealed partial class World
    {
        const float SkillProjectileRadius = 0.25f;
        // Degrees between the projectiles of a volley.
        const float VolleySpread = 12;

        public Player AddPlayer(string name, Equipment equipment, params ClassDefinition[] classes) => AddPlayer(name, equipment, null, classes);

        // A player who brings a bag along, as a loaded character does. Its items get ids in this world.
        public Player AddPlayer(string name, Equipment equipment, Inventory bag, params ClassDefinition[] classes)
        {
            var player = new Player(_nextId++, name, Spawn, equipment ?? new Equipment(), classes.ToList(), bag);
            // A save from when anyone could hold a shield, or one played as another class now.
            player.StowShield();
            foreach (var item in player.Equipment.Items.Concat(player.Inventory.Items)) Register(item);
            _players.Add(player);
            return player;
        }

        // Takes classes into the slots the level has opened (ClassRules.SlotsAt) and reorders skills, anywhere and free;
        // giving a class up (for another, or for none) is a change, only beside a workbench and for
        // ClassRules.ChangeCoins. False when it cannot: dead, more classes than the slots, a change away from a
        // workbench, the coins short, or a knight no more with a shield on and no room in the bag for it (it comes off
        // into the bag otherwise). A character from before the slots keeps the classes it had. See
        // Docs/Classes.md (클래스 고르기, 게임 중에 바꾸기).
        public bool ChangeClasses(int playerId, IReadOnlyList<ClassDefinition> classes, IReadOnlyList<int> order)
        {
            var player = FindPlayer(playerId);
            if (player == null || player.IsDead || classes == null) return false;
            // Never past two since the class overhaul (Docs/ClassOverhaul.md), however many an old character had.
            if (classes.Count > Math.Min(ClassRules.DefaultMaxClasses, Math.Max(ClassRules.SlotsAt(player.Level), player.Classes.Count))) return false;
            bool givesUp = player.Classes.Any(c => !classes.Contains(c));
            if (player.Equipment[ItemSlot.Shield] != null && !ClassRules.CarriesShield(classes) && player.Inventory.IsFull) return false;
            if (givesUp)
            {
                if (!Map.Near(player.Position, TileType.Workbench, StationReach)) return false;
                // A world without the loot sheets (some tests and sims) has no coins to ask for.
                var coin = CoinMaterial;
                int cost = ClassRules.ChangeCoins(player.Level);
                if (coin != null)
                {
                    if (player.Inventory.CountOf(coin) < cost) return false;
                    player.Inventory.TakeMaterial(coin, cost);
                    player.InventoryVersion++;
                }
            }
            player.ChangeKit(classes, order);
            // A class taken brings its first skill (Player.LearnBasics): the ranks go out with the bag, so it must be
            // sent again even when no coins changed hands (2026-11-09: a second class picked free showed its first
            // skill as not learned).
            player.InventoryVersion++;
            return true;
        }

        // Puts a skill point into the skill: learns it at rank 1 or raises its rank (SkillRules.CanRaise). A newly
        // learned skill goes into a free slot. False when it cannot.
        public bool LearnSkill(int playerId, SkillDefinition skill)
        {
            var player = FindPlayer(playerId);
            if (player == null || !SkillRules.CanRaise(player, skill)) return false;
            bool learned = !player.Knows(skill);
            player.SkillRanks[skill] = player.RankOf(skill) + 1;
            // An ultimate just learned is ready at once, as a skill just learned is.
            if (learned && skill.IsUltimate && player.Ultimate == skill) player.UltimateCooldown = 0;
            // A druid's form skills go into no person's slot (World.Druid.cs); a druid in a form comes back first.
            if (learned && !skill.IsUltimate && !skill.IsPassive && !skill.IsFormSkill && player.HomeOrder.Count < ClassRules.SkillSlots)
            {
                var natural = ClassRules.AllSkillsFor(player.Classes);
                var order = player.HomeOrder.Concat(new[] { natural.IndexOf(skill) }).ToList();
                player.ChangeKit(player.Classes, order);
                player.ClearCooldown(skill);
            }
            player.InventoryVersion++;
            _events.Add(new SimEvent(SimEventType.SkillLearned, player.Id, target: skill.Index + 1, amount: player.RankOf(skill)));
            return true;
        }

        // Forgets every learned skill but the classes' first ones and gives the points back, for coins: so many a
        // point spent (SkillRules.ResetCoinsPerPoint). False when nothing was learned or the coins are short.
        public bool ResetSkills(int playerId)
        {
            var player = FindPlayer(playerId);
            var coin = CoinMaterial;
            if (player == null) return false;
            int spent = SkillRules.SpentPoints(player.SkillRanks);
            int cost = spent * SkillRules.ResetCoinsPerPoint;
            if (spent == 0 || coin == null || player.Inventory.CountOf(coin) < cost) return false;
            player.Inventory.TakeMaterial(coin, cost);
            // The crystals come back to the bag with the points.
            foreach (var gem in player.Supports.Values.SelectMany(g => g)) player.Inventory.AddMaterial(gem, 1);
            player.Supports.Clear();
            player.SkillRanks.Clear();
            player.Forks.Clear();
            player.LearnBasics(player.Classes);
            player.ChangeKit(player.Classes, null);
            player.InventoryVersion++;
            _events.Add(new SimEvent(SimEventType.SkillLearned, player.Id, target: 0, amount: 0));
            return true;
        }

        // Picks one of the skill's two forks (1 ㄱ, 2 ㄴ) once it is at rank 5 (Docs/ClassW1/README.md 갈림길). The pick
        // stays until a skill reset (README 답 4 가). False when the skill has no fork, is not at its top rank or already
        // went one way.
        public bool ChooseFork(int playerId, SkillDefinition skill, int choice)
        {
            var player = FindPlayer(playerId);
            if (player == null || skill == null || !skill.HasFork || (choice != 1 && choice != 2)) return false;
            if (player.RankOf(skill) < SkillRules.MaxRank || player.ForkChoiceOf(skill) != 0) return false;
            player.Forks[skill] = choice;
            player.RefreshStats();
            player.InventoryVersion++;
            _events.Add(new SimEvent(SimEventType.SkillLearned, player.Id, target: skill.Index + 1, amount: player.RankOf(skill)));
            return true;
        }

        // Sets a support crystal into a free slot of a learned skill. False when the skill is not learned, the
        // crystal is not in the bag, does nothing for the skill, the skill holds one of its kind already or has no
        // slot free at its rank (SkillSupports.SlotsFor).
        public bool AddSupport(int playerId, SkillDefinition skill, MaterialDefinition gem)
        {
            var player = FindPlayer(playerId);
            if (player == null || skill == null || !player.Knows(skill) || gem == null || player.Inventory.CountOf(gem) == 0) return false;
            if (SkillSupports.KindOf(gem) is not SupportKind kind || !SkillSupports.CanAdd(skill, player.RankOf(skill), player.SupportsOf(skill).ToList(), kind)) return false;
            player.Inventory.TakeMaterial(gem, 1);
            if (!player.Supports.TryGetValue(skill, out var gems)) player.Supports[skill] = gems = new List<MaterialDefinition>();
            gems.Add(gem);
            player.InventoryVersion++;
            return true;
        }

        // Takes the crystal in that slot (0, 1, 2) out of the skill, back to the bag.
        public bool RemoveSupport(int playerId, SkillDefinition skill, int slot)
        {
            var player = FindPlayer(playerId);
            if (player == null || skill == null || !player.Supports.TryGetValue(skill, out var gems) || slot < 0 || slot >= gems.Count) return false;
            player.Inventory.AddMaterial(gems[slot], 1);
            gems.RemoveAt(slot);
            if (gems.Count == 0) player.Supports.Remove(skill);
            player.InventoryVersion++;
            return true;
        }

        // Puts back the crystals a character save had in its skills, for the skills it still knows. One the skill no
        // longer takes (the rules changed after the save, or its slots are full) goes back to the bag.
        public static void RestoreSupports(Player player, ClassData classes, LootData loot, IEnumerable<(string Skill, string Gem)> saved)
        {
            player.Supports.Clear();
            foreach (var (skillId, gemId) in saved ?? Enumerable.Empty<(string, string)>())
            {
                var skill = classes?.Skills.FirstOrDefault(s => s.Id == skillId);
                var gem = loot?.Materials.FirstOrDefault(m => m.Id == gemId);
                if (skill == null || gem == null || SkillSupports.KindOf(gem) is not SupportKind kind) continue;
                if (player.Knows(skill) && SkillSupports.CanAdd(skill, player.RankOf(skill), player.SupportsOf(skill).ToList(), kind))
                {
                    if (!player.Supports.TryGetValue(skill, out var gems)) player.Supports[skill] = gems = new List<MaterialDefinition>();
                    gems.Add(gem);
                }
                else player.Inventory.AddMaterial(gem, 1);
            }
        }

        // Puts back the ranks a character save held; unknown ids are dropped. A save from before skill points knows
        // only its classes' first skills and has every point of its level to spend.
        // Each rank may carry the fork picked (SkillForkPacking); one picked below the top rank is dropped.
        public static void RestoreSkills(Player player, ClassData classes, IEnumerable<(string Id, int Rank)> ranks)
        {
            player.SkillRanks.Clear();
            player.Forks.Clear();
            foreach (var (id, packed) in ranks)
            {
                var skill = classes?.Skills.FirstOrDefault(s => s.Id == id);
                int rank = SkillForkPacking.RankOf(packed), fork = SkillForkPacking.ForkOf(packed);
                if (skill != null && rank > 0 && !SkillRules.OtherUltimateKnown(skill, player.Knows))
                {
                    player.SkillRanks[skill] = Math.Min(rank, skill.MaxRank);
                    if (skill.HasFork && fork > 0 && player.SkillRanks[skill] >= SkillRules.MaxRank) player.Forks[skill] = fork;
                }
            }
            player.LearnBasics(player.Classes);
            player.ChangeKit(player.Classes, player.HomeOrder);
            player.InventoryVersion++;
        }

        // Every skill of the player's classes at the rank given, for the balance tools (CoreSandbox), the tests and
        // the playtests, whose players have no levels to earn points with.
        internal static void TeachAll(Player player, int rank)
        {
            foreach (var skill in ClassRules.AllSkillsFor(player.Classes)) player.SkillRanks[skill] = Math.Clamp(rank, 1, SkillRules.MaxRank);
            // The slots stay as they are when they are full; otherwise the defaults fill them.
            player.ChangeKit(player.Classes, player.HomeOrder);
            foreach (var skill in player.Skills) player.ClearCooldown(skill);
            player.InventoryVersion++;
        }

        // Uses the skill in the slot, toward aim or the way the player faces when aim is zero. False when the
        // player cannot: dead, no such slot, the skill is still cooling down, or there is not mana enough for it.
        public bool UseSkill(int playerId, int slot, Vec2 aim)
        {
            var player = FindPlayer(playerId);
            if (player == null || player.IsDead || player.Held || slot < 0 || slot >= player.Skills.Count || player.CooldownTicks(slot) > 0) return false;
            var skill = player.Skills[slot];
            // One that is switched on and off (연사 자세, 신앙의 오라) used while on goes off: free, no cooldown, and
            // the event says so (Critical), so screens show it going off rather than going on again.
            if (SkillRuleNames.IsToggle(skill.Rule) && player.HasBuff(slot))
            {
                player.EndBuff(slot);
                _events.Add(new SimEvent(SimEventType.SkillUsed, player.Id, target: skill.Index + 1, amount: slot, critical: true, direction: player.Facing));
                return true;
            }
            // A druid's shift used in its form: back to a person (World.Druid.cs).
            if (ShiftBack(player, skill, slot)) return true;
            // A passive (버서커 광폭화, 학살) works from being known and is never used.
            if (skill.IsPassive) return false;
            // The berserker pays in health and rage (World.Berserker.cs).
            if (!CanPayBerserker(player, skill, slot)) return false;
            // The rogue's 암습 only from hiding (World.Rogue.cs).
            if (!CanUseRogue(player, skill)) return false;
            // The necromancer's skills that spend souls (World.Necromancer.cs).
            if (!CanUseNecromancer(player, skill)) return false;
            // The druid's forms keep some skills from being used (World.Druid.cs).
            if (!CanUseDruid(player, skill)) return false;
            // A warden's skills that raise a ward need some ward (World.Ward.cs).
            if (!CanUseWarden(player, skill)) return false;
            // A chronomancer's skills that spend sand (World.Chrono.cs).
            if (!CanUseChrono(player, skill)) return false;
            // A hunter's traps that are out of the bag (World.Hunter.cs).
            if (!CanUseHunter(player, skill) || !CanUseArtillery(player, skill) || !CanUseAlchemist(player, skill)) return false;
            if (player.Mana < player.ManaCost(skill)) return false;
            if (aim.IsFinite && aim.LengthSquared > 1e-6f) player.Facing = aim.Normalized;

            player.Mana -= player.ManaCost(skill);
            GearSpend(player, player.ManaCost(skill));
            PayBerserker(player, skill, slot);
            player.StartCooldown(slot);
            Perform(player, skill, slot, aim);
            return true;
        }

        // Uses the ultimate in the player's ultimate slot (Docs/ClassW0.md W0b), toward aim or the way they face. Its long
        // cooldown is the sheet's (skills.csv cooldown, about 90 seconds, a little less a rank) and runs while fallen too;
        // for its guard seconds blows pass through its user (World.Dodges). False when it cannot: dead, riding, no
        // ultimate learned, cooling down, or not mana enough.
        public bool UseUltimate(int playerId, Vec2 aim)
        {
            var player = FindPlayer(playerId);
            var skill = player?.Ultimate;
            if (player == null || skill == null || player.IsDead || player.Held || player.UltimateCooldown > 0) return false;
            if (!CanPayBerserker(player, skill, ClassRules.UltimateSlot)) return false;
            if (!CanUseWarden(player, skill)) return false;
            // A chronomancer's skills that spend sand (World.Chrono.cs).
            if (!CanUseChrono(player, skill)) return false;
            // A hunter's traps that are out of the bag (World.Hunter.cs).
            if (!CanUseHunter(player, skill) || !CanUseArtillery(player, skill) || !CanUseAlchemist(player, skill)) return false;
            if (player.Mana < player.ManaCost(skill)) return false;
            if (aim.IsFinite && aim.LengthSquared > 1e-6f) player.Facing = aim.Normalized;

            player.Mana -= player.ManaCost(skill);
            GearSpend(player, player.ManaCost(skill));
            PayBerserker(player, skill, ClassRules.UltimateSlot);
            player.UltimateCooldown = player.CooldownFor(skill);
            player.GuardTicks = Math.Max(player.GuardTicks, skill.GuardTicks);
            player.Ultimates++;
            _events.Add(new SimEvent(SimEventType.UltimateUsed, player.Id, target: skill.Index + 1, direction: player.Facing));
            Perform(player, skill, ClassRules.UltimateSlot, aim);
            return true;
        }

        // What a skill does as it is used, from the slot it is in (the ultimate's is ClassRules.UltimateSlot): its hits
        // carry the slot + 1 as their Cause.
        void Perform(Player player, SkillDefinition skill, int slot, Vec2 aim = default)
        {
            // The skill itself rides as the target (its index + 1), so others draw the right one.
            _events.Add(new SimEvent(SimEventType.SkillUsed, player.Id, target: skill.Index + 1, amount: slot, direction: player.Facing));
            FeedMechanic(player, MechanicHook.Skill);
            GearSkill(player, skill, slot);
            SpendCharge(player, skill, slot);
            player.Bard.Boost = BeatBoost(player);
            if (PerformPriest(player, skill, slot, aim)) return;
            if (PerformBerserker(player, skill, slot, aim)) return;
            if (PerformKnight(player, skill, slot, aim)) return;
            if (PerformRogue(player, skill, slot, aim)) return;
            if (PerformSamurai(player, skill, slot, aim)) return;
            if (PerformNecromancer(player, skill, slot, aim)) return;
            if (PerformDruid(player, skill, slot, aim)) return;
            if (PerformMonk(player, skill, slot, aim)) return;
            if (PerformWarden(player, skill, slot, aim)) return;
            if (PerformBard(player, skill, slot, aim)) return;
            if (PerformChrono(player, skill, slot, aim)) return;
            if (PerformGunner(player, skill, slot, aim)) return;
            if (PerformHunter(player, skill, slot, aim) || PerformArtillery(player, skill, slot, aim) || PerformAlchemist(player, skill, slot, aim)) return;
            switch (skill.Kind)
            {
                case SkillKind.Nova:
                    float damage = RollSkill(player, skill, out bool critical);
                    if (skill.Rule == SkillRuleNames.Ignite)
                    {
                        Ignite(player, skill, damage, critical, slot + 1);
                        break;
                    }
                    if (skill.Rule == SkillRuleNames.Combust)
                    {
                        Combust(player, skill, damage, critical, slot + 1, aim);
                        break;
                    }
                    if (skill.Rule == SkillRuleNames.Freeze)
                    {
                        FreezeAround(player, skill, damage, critical, slot + 1);
                        break;
                    }
                    if (skill.Rule == SkillRuleNames.Shatter)
                    {
                        ShatterAround(player, skill, damage, critical, slot + 1);
                        break;
                    }
                    if (skill.Rule == SkillRuleNames.Glacier)
                    {
                        RaiseGlacier(player, skill, aim, damage, critical, slot + 1);
                        break;
                    }
                    if (skill.Rule == SkillRuleNames.IceWall)
                    {
                        RaiseWall(player, skill, aim, slot + 1);
                        break;
                    }
                    if (ElectroNova(player, skill, damage, critical, slot + 1, aim)) break;
                    // The ranger's (World.Ranger.cs).
                    if (RangerNova(player, skill, slot, aim, damage, critical)) break;
                    // The summoner's (World.Summoning.cs).
                    if (skill.Rule == SkillRuleNames.SpiritBlast)
                    {
                        SpiritBlast(player, skill, slot, damage, critical);
                        break;
                    }
                    if (skill.Rule == SkillRuleNames.Swap)
                    {
                        Swap(player, skill, slot, aim);
                        break;
                    }
                    if (skill.Rule == SkillRuleNames.Command)
                    {
                        Command(player, skill, slot, aim, damage, critical);
                        break;
                    }
                    HitArea(player, player.Position, player.RadiusOf(skill), damage, critical, slot + 1, player.ContextFor(skill));
                    LeaveZone(player, skill, slot + 1, player.Position, damage, critical, player.ContextFor(skill));
                    if (skill.Rule == SkillRuleNames.DeepCold) FreezeAll(player.Position, player.RadiusOf(skill), player.DurationFor(skill), BossDeepColdShare, BossDeepColdSeconds, sure: true);
                    break;
                case SkillKind.Projectile:
                    if (skill.Rule == SkillRuleNames.Orb) LaunchOrbs(player, skill, slot, aim);
                    else Fire(player, skill, slot);
                    break;
                case SkillKind.Buff:
                    // An ultimate is never a buff (ClassData checks it): the slot has no buff timer.
                    if (slot < player.Skills.Count)
                    {
                        player.StartBuff(slot);
                        if (skill.Rule == SkillRuleNames.FlameShield) LightShield(player, skill, slot);
                    }
                    ShareBuff(player, skill);
                    SharePact(player, skill);
                    break;
                case SkillKind.Summon:
                    Summon(player, skill, slot, aim);
                    break;
                case SkillKind.Dash:
                    if (skill.Rule == SkillRuleNames.Blink) Blink(player, skill, slot);
                    else
                    {
                        var start = player.Position;
                        Dash(player, skill, slot);
                        AfterDash(player, skill, slot, start);
                    }
                    break;
                case SkillKind.Zone:
                    PlaceZone(player, skill, slot, aim);
                    break;
                case SkillKind.Heal:
                    HealSkill(player, skill, slot);
                    break;
            }
        }

        const float DashStep = 0.25f;

        // Rushes the player the skill's range the way they face, stopping at walls, and strikes once every enemy
        // within its radius of the way it went. The client is told to put the player where the host has them.
        void Dash(Player player, SkillDefinition skill, int slot)
        {
            var start = player.Position;
            var hit = new HashSet<int>();
            bool critical = false;
            float damage = skill.Damage > 0 ? RollSkill(player, skill, out critical) : 0;
            var tags = player.ContextFor(skill);
            float reach = player.RadiusOf(skill);
            var doors = DoorsFor(player);
            for (float gone = 0; gone < skill.Range; gone += DashStep)
            {
                var next = Collision.Move(Map, player.Position, PlayerRadius, player.Facing * Math.Min(DashStep, skill.Range - gone), passable: doors);
                if (Vec2.Distance(next, player.Position) < 1e-4f) break;
                player.Position = next;
                if (damage <= 0) continue;
                foreach (var enemy in _enemies.ToList())
                {
                    if (enemy.IsDead || hit.Contains(enemy.Id) || Vec2.Distance(enemy.Position, player.Position) > reach + enemy.Definition.Radius) continue;
                    hit.Add(enemy.Id);
                    HitEnemy(player, enemy, damage, critical, player.Position, tags, slot + 1);
                }
                foreach (var boss in _bosses)
                {
                    if (boss.IsDead || hit.Contains(boss.Id) || Vec2.Distance(boss.Meet(player.Position), player.Position) > reach + boss.Definition.Radius) continue;
                    hit.Add(boss.Id);
                    HitBoss(player, boss, damage, critical, tags, slot + 1);
                }
            }
            if (Vec2.Distance(start, player.Position) > 1e-4f) player.Corrections++;
        }

        // Damage before armor for the skill's tags and those buffs grant, from the worn weapon of the skill's class's
        // branch (PlayerStats.ForSkill, Docs/Weapons.md).
        float RollSkill(Player player, SkillDefinition skill, out bool critical)
        {
            var stats = player.Stats.ForSkill(skill);
            var context = player.ContextFor(skill);
            critical = _random.Chance(stats.CritChanceFor(context) / 100f);
            return stats.SkillDamageFor(context) * skill.Damage / 100f * SkillRules.DamageScale(player.PowerOf(skill)) * SkillSupports.DamageFactor(skill, player.SupportsOf(skill))
                * player.ForkDamage(skill) * HolyFactor(player, skill) * player.Bard.Boost * (critical ? stats.CritDamageFor(context) / 100f : 1f);
        }

        // One projectile where the player faces, or a volley fanned out around that.
        void Fire(Player player, SkillDefinition skill, int slot)
        {
            float damage = RollSkill(player, skill, out bool critical) * AimedMore(player, skill);
            int count = player.CountOf(skill);
            // 집중 사격: the volley one behind another down one line instead of fanned out.
            bool focus = player.Forked(skill, SkillForkRules.Focus);
            float radius = skill.Rule == SkillRuleNames.SkyPiercer ? SkyPiercerRadius : SkillProjectileRadius;
            for (int i = 0; i < count; i++)
            {
                float degrees = focus ? 0 : (i - (count - 1) / 2f) * VolleySpread;
                var direction = Rotate(player.Facing, degrees * MathF.PI / 180f);
                float behind = focus ? i * 0.35f : 0;
                _projectiles.Add(new Projectile(
                    _nextId++,
                    player.Id,
                    slot,
                    player.Position + direction * (PlayerRadius - behind),
                    direction * skill.Speed,
                    radius,
                    damage,
                    Ticks(skill.Range / skill.Speed),
                    friendly: true,
                    tags: player.ContextFor(skill),
                    skill: skill,
                    critical: critical)
                {
                    PiercesLeft = player.PiercesOf(skill),
                    Quarry = skill.Rule == SkillRuleNames.ChaseArrows ? QuarryOf(player, skill, i) : 0,
                });
            }
        }

        static Vec2 Rotate(Vec2 v, float radians)
        {
            float cos = MathF.Cos(radians);
            float sin = MathF.Sin(radians);
            return new Vec2(v.X * cos - v.Y * sin, v.X * sin + v.Y * cos);
        }

        // Where a player's projectile will end as things stand: the same steps FlyFriendly and UpdateProjectiles take,
        // run ahead from where it is, to the first wall, the first body it would touch where the bodies are now, or the
        // end of its range. The host and every client call this one function (the client with the snapshot's own
        // numbers), so the mark on the ground is where the host would burst it if nobody moved. A crystal that turns
        // the shot (World.CrystalLake.cs) is not followed: the mark stops at it.
        public static Vec2 Landing(TileMap map, Vec2 position, Vec2 velocity, float radius, int ticksLeft, IReadOnlyList<(Vec2 At, float Radius)> bodies)
        {
            for (int left = ticksLeft; left > 0; left--)
            {
                position += velocity * TickSeconds;
                if (left == 1 || Collision.Overlaps(map, position, radius * 0.5f)) return position;
                if (bodies == null) continue;
                foreach (var body in bodies)
                    if (Vec2.Distance(body.At, position) <= radius + body.Radius) return position;
            }
            return position;
        }

        // The bodies a player's projectile stops at, as they stand now (Landing).
        public List<(Vec2 At, float Radius)> ShotStoppers()
        {
            var bodies = new List<(Vec2, float)>();
            foreach (var enemy in _enemies) if (!enemy.IsDead && !enemy.Away) bodies.Add((enemy.Position, enemy.Definition.Radius));
            foreach (var boss in _bosses) if (!boss.IsDead) bodies.AddRange(boss.Bodies);
            return bodies;
        }

        // A player's projectile stops at the first enemy or boss it touches, at a wall, or at the end of its range,
        // and hits what it touches there; a skill's bursts and hits everything in its radius. Returns whether it is
        // gone.
        // Further than this in a tick (tiles) a weapon's shot is looked at halfway as well (24 and 26 a second).
        const float FastShotStep = 0.7f;

        bool FlyFriendly(Projectile projectile, bool ended)
        {
            if (projectile.Skill?.Rule == SkillRuleNames.Orb) return FlyOrb(projectile, ended);
            var owner = FindPlayer(projectile.Source);
            if (owner == null) return true;
            var pierced = projectile.Pierced;
            bool Touches(Vec2 at) => _enemies.Any(e => !e.IsDead && !e.Away && !pierced.Contains(e.Id) && Vec2.Distance(e.Position, at) <= projectile.Radius + e.Definition.Radius)
                || _bosses.Any(b => !b.IsDead && !pierced.Contains(b.Id) && Vec2.Distance(b.Meet(at), at) <= projectile.Radius + b.Definition.Radius)
                || TouchesBreakable(at, projectile.Radius);
            // A bullet or a crossbow's bolt goes further in a tick than a small monster is wide: halfway counts too, and what
            // it strikes is pushed on the way it flies wherever in the body the tick ended.
            bool fast = projectile.Skill == null && projectile.Velocity.Length * TickSeconds > FastShotStep;
            if (fast)
            {
                var half = projectile.Position - projectile.Velocity * (TickSeconds / 2);
                if (Touches(half)) projectile.Position = half;
            }
            var at = projectile.Position;
            bool touching = Touches(at);
            Vec2? pushedFrom = fast ? at - projectile.Velocity.Normalized : (Vec2?)null;
            if (!touching && !ended) return false;
            // One that goes through hits what it touches and flies on, softer, while it has monsters left to pass; one
            // thrown to come back (TurnTicks) goes through everything, as hard, striking each once each way.
            bool returns = projectile.TurnTicks != 0;
            // What a basic attack's shot strikes, for a boss weapon's trait (World.WeaponTraits.cs).
            bool basic = projectile.Skill == null && projectile.Cause == -1;
            var struck = basic ? new List<(object Target, float Damage, bool Critical)>() : null;
            if (touching && !ended && (projectile.PiercesLeft > 0 || returns))
            {
                HitArea(owner, at, projectile.Radius, projectile.Damage, projectile.Critical, projectile.Cause + 1, projectile.Tags, pierced,
                    projectile.Skill == null ? projectile.More : 0, struck: struck, push: projectile.Push, from: pushedFrom);
                if (basic) TraitHits(owner, at, projectile.Velocity.Normalized, true, projectile.More > 1, struck, projectile.Struck);
                if (struck?.Count > 0) projectile.Struck = true;
                if (returns) return false;
                projectile.PiercesLeft--;
                projectile.Damage *= PierceFalloffOf(owner, projectile);
                SplitArrow(owner, projectile);
                return false;
            }
            // Back in the thrower's hand it is simply caught.
            if (returns && ended && !touching) return true;

            if (projectile.Skill?.Radius > 0) _events.Add(new SimEvent(SimEventType.Burst, owner.Id, amount: projectile.Cause, position: at));
            if (projectile.Skill == null && EndSeen(projectile.Look))
                _events.Add(new SimEvent(SimEventType.ShotSpent, projectile.Id, amount: SpentAmount(projectile.Look, projectile.Radius),
                    direction: projectile.Velocity.Normalized, position: at, tags: projectile.Tags));
            float burst = projectile.Skill == null ? projectile.Burst : owner.RadiusOf(projectile.Skill);
            HitArea(owner, at, Math.Max(burst, projectile.Radius), projectile.Damage, projectile.Critical, projectile.Cause + 1,
                projectile.Tags, pierced.Count > 0 || projectile.Hops > 0 ? pierced : null, projectile.Skill == null ? projectile.More : 0, struck: struck,
                push: projectile.Push, from: projectile.Push > 1 ? at - projectile.Velocity.Normalized * Math.Max(burst, projectile.Radius) : pushedFrom);
            if (basic) TraitHits(owner, at, projectile.Velocity.Normalized, true, projectile.More > 1, struck, projectile.Struck);
            if (projectile.Skill != null)
            {
                ThrowShards(owner, projectile, at);
                LeaveZone(owner, projectile.Skill, projectile.Cause + 1, at, projectile.Damage, projectile.Critical, projectile.Tags);
                HolyBoltEnded(owner, projectile, at);
                WardBoltEnded(owner, projectile, at, touching);
                GunnerShotEnded(owner, projectile, at, touching);
                ArtilleryShotEnded(owner, projectile, at);
            }
            return true;
        }

        // The weapon shots that end in a picture of their own (SimEventType.ShotSpent).
        public static bool EndSeen(ShotLook look) => look == ShotLook.Orb || look == ShotLook.Spark || look == ShotLook.Bullet || look == ShotLook.Shell;

        // What ShotSpent carries in its amount: the look in the low four bits, the radius in hundredths of a tile above.
        public static int SpentAmount(ShotLook look, float radius) => (int)look | Math.Clamp((int)MathF.Round(radius * 100), 0, 2047) << 4;
        public static ShotLook SpentLook(int amount) => (ShotLook)(amount & 15);
        public static float SpentRadius(int amount) => (amount >> 4) / 100f;

        // Every enemy and boss touching the circle takes the hit, but those in skip; hit ones join skip.
        // push and from: how far monsters are pushed, and away from where (the centre when null; a cannon's shell pushes the
        // way it flew).
        // A basic attack's arrow or bolt (elements > 0, its finisher's more) also strikes with the weapon's elements.
        void HitArea(Player player, Vec2 centre, float radius, float damage, bool critical, int cause, SkillTag tags, HashSet<int> skip = null,
            float elements = 0, bool knockback = true, List<(object Target, float Damage, bool Critical)> struck = null, float push = 1, Vec2? from = null)
        {
            foreach (var enemy in _enemies.ToList())
            {
                if (enemy.IsDead || Vec2.Distance(enemy.Position, centre) > radius + enemy.Definition.Radius) continue;
                if (skip != null && !skip.Add(enemy.Id)) continue;
                float grown = struck == null ? damage : damage * TraitMore(player, enemy.Id);
                HitEnemy(player, enemy, grown, critical, from ?? centre, tags, cause, knockback, push: push);
                struck?.Add((enemy, grown, critical));
                if (elements > 0) AddElements(player, enemy, null, critical, elements);
            }
            foreach (var boss in _bosses)
            {
                if (boss.IsDead || Vec2.Distance(boss.Meet(centre), centre) > radius + boss.Definition.Radius) continue;
                if (skip != null && !skip.Add(boss.Id)) continue;
                float grown = struck == null ? damage : damage * TraitMore(player, boss.Id);
                HitBoss(player, boss, grown, critical, tags, cause);
                struck?.Add((boss, grown, critical));
                if (elements > 0) AddElements(player, null, boss, critical, elements);
            }
            HitProps(centre, radius, damage);
        }

        // damage is before the monster's resistance to the hit's elements and its armor. Knocks the enemy away from
        // where the hit came from, unless a spirit struck it (spirits strike often and would keep it from ever
        // reaching anyone) or lightning jumped to it. Then the elements do their part (World.Elements.cs).
        void HitEnemy(Player player, Enemy enemy, float damage, bool critical, Vec2 from, SkillTag tags, int cause = 0, bool knockback = true,
            bool chained = false, float push = 1, bool thorns = false, bool execute = false)
        {
            // One under the ground is out of reach; a guard turns most of a blow from its front (World.MonsterAttacks.cs).
            if (enemy.IsDead || enemy.Away) return;
            float given = damage;
            // Gear's effects (World.GearEffects.cs); a blow given back by thorns is not grown again.
            if (!thorns) damage *= GearDealt(player, enemy, enemy.Health, enemy.MaxHealth, enemy.Afflictions, tags, cause);
            // The ranger's marks (World.Ranger.cs).
            if (!thorns) damage *= MarkDealt(player, enemy.Afflictions, enemy.Position, tags, cause, ref critical);
            // The gunner's aim, and a hunter's shot at what a trap holds (World.Gunner.cs, World.Hunter.cs).
            if (!thorns) damage *= GunnerDealt(player, tags, cause, ref critical) * HunterDealt(player, enemy.Id, cause) * ArtilleryDealt(player, enemy.Id, cause);
            // The berserker's rage, 광폭화, 처형자, 처형 사슬 (World.Berserker.cs).
            if (!thorns) damage *= BerserkerDealt(player, enemy.Id, enemy.Health, enemy.MaxHealth, cause);
            // 죽음의 표식 for anyone; the rogue's hiding and stabs in the back (World.Rogue.cs).
            // 잔심 and 무념 (World.Samurai.cs).
            if (!thorns) damage *= SamuraiDealt(player, cause);
            if (!thorns) damage *= RogueDealt(player, enemy.Id, enemy.Position, enemy.Facing, enemy.Health, enemy.MaxHealth, false, cause, ref critical);
            else if (_deathMarks.TryGetValue(enemy.Id, out var marked)) damage *= 1 + marked.Share;
            // 저주 for anyone (World.Necromancer.cs).
            damage *= CurseFactor(enemy.Id);
            damage *= Wake(enemy);
            // 끈적한 시간 and 시듦 (World.Chrono.cs).
            damage *= TimeTaken(enemy.Id);
            // What a hunter's trap caught, for anyone (World.Hunter.cs).
            damage *= CaughtFactor(enemy.Id) * LitFactor(enemy.Afflictions);
            // 깨기: the first blow on a frozen monster, anyone's, strikes harder and breaks the ice (World.Cryomancy.cs).
            float shattered = enemy.Afflictions.Shatter(ShatterShare);
            if (shattered > 0)
            {
                damage *= 1 + shattered;
                Shattered(player, enemy);
            }
            int amount = Combat.Mitigate(damage * ElementTaken(player, enemy.Definition.Resists, tags, cause, thorns) * TakenShare(enemy, from), DiscordArmor(enemy.Id, RoaredArmor(enemy.Id, SunderedArmor(enemy.Id, CrackedArmor(enemy.Id, AcidArmor(enemy.Id, VenomArmor(enemy.Afflictions, enemy.Definition.Armor)))))));
            // An execution takes just the health that is left, past armor and resistance: what grows with the damage dealt
            // (poison, leeching, burning) goes by that.
            if (execute) damage = amount = (int)MathF.Ceiling(enemy.Health);
            Felt(enemy.Definition, tags);
            enemy.Health -= amount;
            enemy.LastTags = tags;
            if (knockback) enemy.Knockback = Knock(enemy, (enemy.Position - from).Normalized, KnockbackSpeed * push);
            _events.Add(new SimEvent(SimEventType.Hit, player.Id, enemy.Id, amount, critical, cause: cause, tags: tags));
            Leech(player, cause, amount);
            if (!thorns) BerserkerHit(player, amount, false, cause, tags);
            LifeChained(player, enemy.Id, amount);
            if (!thorns && !chained) FeedMechanic(player, MechanicHook.Strike);
            if (!thorns) KnightStruck(player);
            if (!thorns) RogueStruck(player, enemy.Id, amount, cause);
            if (!thorns) SamuraiStruck(player);
            if (!thorns) MonkStruck(player, cause);
            // A pack's monster struck before it noticed anyone wakes its pack (World.Packs.cs).
            Provoked(enemy, player);
            if (enemy.IsDead)
            {
                _events.Add(new SimEvent(SimEventType.Died, enemy.Id));
                DropFrom(enemy, player);
                GearKill(player);
                BerserkerKill(player);
                NecromancerKill(player, cause);
                DruidKill(player);
                FeedMechanic(player, MechanicHook.Kill);
            }
            else if (!thorns)
            {
                GearAfterHit(player, enemy.Afflictions, amount, critical);
                if (CritFrosts(player, critical, amount)) Frost(player, enemy, 0);
                MarkHit(player, enemy.Id, enemy.Afflictions, tags);
            }
            if (!thorns) Electrify(player, enemy, damage, critical, OwnElements(tags), cause, chained);
            Afflict(player, enemy, tags, amount, damage, critical, cause, chained);
            if (!thorns) MarkElements(player, enemy.Afflictions, tags, amount, enemy.IsDead);
            if (enemy.IsDead && (tags & SkillTag.Lightning) != 0 && !chained) Chain(player, enemy.Id, enemy.Position, damage, critical, tags, cause);
            // The chronomancer's sand, 시간 화살's slow and 잔상 (World.Chrono.cs).
            if (!thorns) ChronoStruck(player, enemy, null, given, critical, tags, cause);
            if (!thorns) GunnerStruck(player, enemy, null, cause);
            if (!thorns) HunterStruck(player, enemy, null, amount, cause);
            if (!thorns) ArtilleryStruck(player, enemy, null, cause);
        }

        // A boss takes the hit less its armor, burns, and passes lightning on; an invulnerable one takes nothing.
        void HitBoss(Player player, Boss boss, float damage, bool critical, SkillTag tags, int cause = 0, bool thorns = false)
        {
            // Only its fighters reach it: a blow from beyond its fog wall dies on it (Docs/BossEncounters.md 2절).
            if (boss.IsDead || boss.Invulnerable || !boss.CountedFor.Contains(player.Id)) return;
            // Behind its folded wings it turns aside what comes from its front (EB10, N32).
            if (GuardMeets(boss, player.Position))
            {
                Parry(boss, blow: !thorns);
                return;
            }
            float given = damage;
            if (!thorns) damage *= GearDealt(player, boss, boss.Health, boss.MaxHealth, boss.Afflictions, tags, cause);
            if (!thorns) damage *= MarkDealt(player, boss.Afflictions, boss.Position, tags, cause, ref critical);
            if (!thorns) damage *= GunnerDealt(player, tags, cause, ref critical) * HunterDealt(player, boss.Id, cause) * ArtilleryDealt(player, boss.Id, cause);
            if (!thorns) damage *= BerserkerDealt(player, boss.Id, boss.Health, boss.MaxHealth, cause);
            if (!thorns) damage *= SamuraiDealt(player, cause);
            if (!thorns) damage *= RogueDealt(player, boss.Id, boss.Position, boss.Facing, boss.Health, boss.MaxHealth, true, cause, ref critical);
            else if (_deathMarks.TryGetValue(boss.Id, out var marked)) damage *= 1 + marked.Share;
            damage *= CurseFactor(boss.Id);
            damage *= TimeTaken(boss.Id) * CaughtFactor(boss.Id) * LitFactor(boss.Afflictions);
            int amount = Combat.Mitigate(damage * ElementTaken(player, boss.Definition.Resists, tags, cause, thorns), DiscordArmor(boss.Id, RoaredArmor(boss.Id, SunderedArmor(boss.Id, CrackedArmor(boss.Id, AcidArmor(boss.Id, VenomArmor(boss.Afflictions, boss.Definition.Armor)))))));
            Felt(boss.Definition, tags);
            DamageBoss(boss, player.Id, amount, critical, cause, tags);
            // Struck in its noto stance, it answers (World.Counter); a thorn's sting is not a blow.
            if (!thorns) Counter(boss, player);
            if (!thorns) FeedMechanic(player, MechanicHook.Strike);
            if (!thorns) KnightStruck(player);
            if (!thorns) RogueStruck(player, boss.Id, amount, cause);
            if (!thorns) SamuraiStruck(player);
            if (!thorns) MonkStruck(player, cause);
            if (boss.IsDead)
            {
                GearKill(player);
                BerserkerKill(player);
                NecromancerKill(player, cause);
                DruidKill(player);
                FeedMechanic(player, MechanicHook.Kill);
            }
            else if (!thorns)
            {
                GearAfterHit(player, boss.Afflictions, amount, critical);
                if (CritFrosts(player, critical, amount)) FrostBoss(player, boss, 0);
                MarkHit(player, boss.Id, boss.Afflictions, tags);
            }
            Leech(player, cause, amount);
            if (!thorns) BerserkerHit(player, amount, true, cause, tags);
            LifeChained(player, boss.Id, amount);
            if (!thorns) ElectrifyBoss(player, boss, OwnElements(tags));
            AfflictBoss(player, boss, tags, amount, damage, critical, cause);
            if (!thorns) MarkElements(player, boss.Afflictions, tags, amount, boss.IsDead);
            if (!thorns) ChronoStruck(player, null, boss, given, critical, tags, cause);
            if (!thorns) GunnerStruck(player, null, boss, cause);
            if (!thorns) HunterStruck(player, null, boss, amount, cause);
            if (!thorns) ArtilleryStruck(player, null, boss, cause);
        }

        // A skill with the drinking crystal heals its player a share of what it dealt (cause is its slot + 1).
        static void Leech(Player player, int cause, int amount)
        {
            if (cause < 1 || cause > player.Skills.Count || amount <= 0 || player.IsDead) return;
            float share = SkillSupports.Leech(player.SupportsOf(player.Skills[cause - 1]));
            if (share > 0) player.Health = Math.Min(player.Stats.MaxHealth, player.Health + Healed(player, amount * share));
        }
    }
}
