using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // Cores (Docs/CraftingCombos.md): what leaves them, and putting them into gear at a workbench. What they do once in
    // a worn piece is with the other gear effects (World.GearEffects.cs, World.WeaponTraits.cs).
    public sealed partial class World
    {
        // A boss's core in a hundred, and as much more as a legendary for each step of its awakening (AwakenedLuck). The first
        // time one fells it, it is sure.
        public const float BossCoreChance = 25;
        // The core of one of an elite's affixes: a leader's, and each champion's.
        public const float LeaderCoreChance = 10;
        public const float ChampionCoreChance = 3;
        // Marks in the chest of a rift defense won.
        public const int RiftMarks = 2;

        // ---- Where they come from ----

        // For one fighter; rolled only for a boss with a core, so older sheets keep their random sequence. The fight is in
        // their records by now, so the first is a count of 1. Each of a pair leaves its own, kept in the first one's record.
        void DropBossCore(BossDefinition boss, Player owner, float luck, Vec2 at)
        {
            bool first = owner != null && owner.Records.TryGetValue((RecordKind.Boss, boss.Id), out int felled) && felled == 1;
            foreach (var one in new[] { boss, boss.Twin })
                if (one != null && Loot.Cores.FirstOrDefault(c => c.FromBoss && c.From == one.Id) is GearCore core && Loot.FindMaterial(core.Id) is MaterialDefinition material)
                    if (RollLegendaryChance(BossCoreChance + luck) || first) DropMaterial(material, Scatter(at, 2));
        }

        // For everyone who shares in its experience, each their own roll: a core of one of its affixes, and a mark from a
        // leader or from the last of a pack of champions. Not a rift's, whose chest has marks.
        void DropEliteCores(Enemy enemy)
        {
            if (_lootGenerator == null || Loot.Cores.Count == 0) return;
            bool leader = enemy.Elite == EliteRank.Leader;
            var cores = Loot.Cores.Where(c => !c.FromBoss && (enemy.Affixes & c.Elite) != 0).ToList();
            var mark = Loot.Materials.FirstOrDefault(m => m.Id == Combining.Mark);
            bool marks = mark != null && (leader || enemy.PackId == 0 || !_enemies.Any(e => e != enemy && !e.IsDead && e.Elite == EliteRank.Champion && e.PackId == enemy.PackId));
            foreach (var player in _players.Where(p => !p.IsDead && Vec2.Distance(p.Position, enemy.Position) <= Leveling.ShareRange).ToList())
            {
                int before = _groundLoot.Count;
                if (cores.Count > 0 && RollLegendaryChance(leader ? LeaderCoreChance : ChampionCoreChance))
                    DropMaterial(Loot.FindMaterial(cores[_random.Next(cores.Count)].Id), Scatter(enemy.Position));
                if (marks) DropMaterial(mark, Scatter(enemy.Position));
                Own(before, player, long.MaxValue);
            }
        }

        void GiveMarks(Player player, int count)
        {
            if (Loot == null || Loot.Cores.Count == 0 || !(Loot.Materials.FirstOrDefault(m => m.Id == Combining.Mark) is MaterialDefinition mark)) return;
            player.Inventory.AddMaterial(mark, count);
            player.InventoryVersion++;
        }

        // ---- At a workbench, with what is in the bag and the chests near, as crafting ----

        // Makes the recipe's piece with the core in it: a rare of its level with Combining.Share of its base stats.
        public bool Combine(int playerId, Recipe frame, GearCore core)
        {
            var player = AtBench(playerId);
            if (player == null || core == null || !Combining.IsFrame(frame) || player.Inventory.IsFull || _lootGenerator == null) return false;
            if (frame.Station != null && !Map.Near(player.Position, frame.Station.Value, StationReach)) return false;
            if (!Pay(player, Combining.CostOf(frame, core, Loot))) return false;
            var rolled = _lootGenerator.RollItem(frame.Item, frame.Item.Level, Combining.Made, _random);
            var item = new Item(rolled.Base, rolled.Level, rolled.Rarity, Combining.Raised(rolled.Implicits), rolled.Affixes, rolled.Sockets.Count) { Core = core };
            player.Inventory.TryAdd(Register(item));
            Combined(player, 4 + frame.Ingredients.Sum(i => i.Count));
            return true;
        }

        // Puts the core into a piece worn or carried; one in it before is gone.
        public bool PutCore(int playerId, int itemId, GearCore core)
        {
            var player = AtBench(playerId);
            if (player == null) return false;
            var worn = player.Equipment.Items.FirstOrDefault(i => i.Id == itemId);
            var item = worn ?? player.Inventory.Find(itemId);
            if (!Combining.Takes(item, core) || !Pay(player, Combining.CostOf(item, core, Loot))) return false;
            item.Core = core;
            if (worn != null)
            {
                player.RefreshStats();
                ClearTrait(player);
            }
            Combined(player, AnvilExperience);
            return true;
        }

        // The sure way to a core: so much of its boss's own material, or so many marks of elites.
        public bool TradeCore(int playerId, GearCore core)
        {
            var player = AtBench(playerId);
            if (player == null || core == null || !(Loot.FindMaterial(core.Id) is MaterialDefinition material)) return false;
            var cost = Combining.TradeFor(core, Forge, Loot);
            if (cost.Count == 0 || !Pay(player, cost)) return false;
            player.Inventory.AddMaterial(material);
            player.InventoryVersion++;
            return true;
        }

        Player AtBench(int playerId)
        {
            var player = FindPlayer(playerId);
            return player == null || player.IsDead || Loot == null || !Map.Near(player.Position, TileType.Workbench, StationReach) ? null : player;
        }

        // All of it or nothing.
        bool Pay(Player player, List<(MaterialDefinition Material, int Count)> cost)
        {
            var chests = ChestsNear(player.Position);
            if (cost.Any(c => player.Inventory.CountOfKind(c.Material) + chests.Sum(s => s.Chest.CountOfKind(c.Material)) < c.Count)) return false;
            TakeFrom(player, chests, cost);
            return true;
        }

        void Combined(Player player, int experience)
        {
            GainLifeExperience(player, LifeSkill.Smithing, experience);
            player.InventoryVersion++;
        }
    }
}
