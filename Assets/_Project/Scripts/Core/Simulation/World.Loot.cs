using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // Drops and the bag. Monsters roll their drop chances when killed; bosses drop a guaranteed reward for
    // every player in the fight and raise ProgressLevel, so everything afterwards drops the next step of gear.
    // Loot lies on the floor until someone walks over it, and the commands below are how a player's client
    // asks the host to change their gear or use a consumable.
    public sealed partial class World
    {
        const float PickupRadius = 0.6f;
        const float LootSeconds = 300;
        const int MaxGroundLoot = 200;
        const float ScatterRadius = 0.9f;
        // A discarded item lands in front of the player and is left alone this long, so it is not picked
        // straight back up.
        const float DiscardSeconds = 5;
        const float DiscardDistance = 1.2f;

        readonly LootGenerator _lootGenerator;
        readonly List<GroundLoot> _groundLoot = new List<GroundLoot>();

        public LootData Loot { get; }
        public IReadOnlyList<GroundLoot> GroundLoot => _groundLoot;
        // Drops are at least this item level. Starts at the first step; each boss raises it to its DropLevel.
        public int ProgressLevel { get; private set; } = 1;

        public GroundLoot FindLoot(int id) => _groundLoot.FirstOrDefault(l => l.Id == id);

        // Puts an item on the floor, for tests and scripted rewards.
        public GroundLoot DropItem(Item item, Vec2 position) => Place(Register(item), null, position, Tick);

        public GroundLoot DropRune(RuneDefinition rune, Vec2 position) => Place(null, rune, position, Tick);

        public GroundLoot DropConsumable(ConsumableDefinition consumable, Vec2 position) => Place(null, null, position, Tick, consumable);

        public GroundLoot DropMaterial(MaterialDefinition material, Vec2 position) => Place(null, null, position, Tick, material: material);

        // Puts an item in the player's bag, or at their feet when the bag is full.
        public void Give(Player player, Item item)
        {
            Register(item);
            if (player.Inventory.TryAdd(item)) player.InventoryVersion++;
            else Place(item, null, player.Position, Tick);
        }

        Item Register(Item item)
        {
            if (item.Id == 0) item.Id = _nextId++;
            return item;
        }

        // A monster's drops are its killer's alone for this long, then anyone's (2026-11-09).
        const float KillerLootSeconds = 30;
        // The chance a monster drops coins, and how many: one, and one more for every CoinLevels of its level, and up
        // to as many again.
        public const float CoinChance = 0.35f;
        public const int CoinLevels = 4;
        // A boss's coins for each fighter: this many for each level of its drops.
        public const int BossCoinsPerLevel = 5;

        // Marks what dropped since the floor held `before` things as the player's, until the tick given.
        void Own(int before, Player owner, long until)
        {
            if (owner == null) return;
            for (int i = Math.Min(before, _groundLoot.Count); i < _groundLoot.Count; i++)
            {
                _groundLoot[i].Owner = owner.Id;
                _groundLoot[i].OwnedUntil = until;
            }
        }

        // A heap of coins on the floor.
        void DropCoins(int count, Vec2 position)
        {
            var coin = Loot?.Materials.FirstOrDefault(m => m.Id == Coin);
            if (coin == null || count <= 0) return;
            DropMaterial(coin, position).Count = count;
        }

        void DropFrom(Enemy enemy, Player killer)
        {
            // Its traits first (a split, shards, a cloud); a small one a split left drops nothing.
            MonsterDied(enemy);
            Felt(enemy.Definition, ElementTags);
            if (enemy.Small) return;
            // A corpse and souls for the necromancers (World.Necromancer.cs).
            NecromancerDeath(enemy, killer);
            // One a boss, an elite or a summoner called gives nothing but its place in the records: no items, coins or
            // experience, so a caller left alive cannot be farmed for its summons (2026-11-29, the owner: "무한파밍 방지",
            // then "정예 졸개도 보상 없게 해줘").
            if (enemy.FromBoss || enemy.Called)
            {
                Record(killer, RecordKind.Kill, enemy.Definition.Id);
                return;
            }
            int before = _groundLoot.Count;
            // A rift defense's wave gives its own way: the gear is in the chest at the end (World.RiftDefense.cs).
            if (enemy.Rift == RiftMonster || enemy.Rift == RiftGuardian) DropFromRiftMonster(enemy, killer);
            else DropFromMonster(enemy, killer);
            Own(before, killer, Tick + Ticks(KillerLootSeconds));
            if (enemy.Elite != EliteRank.None && enemy.Rift == 0) DropEliteCores(enemy);
        }

        void DropFromMonster(Enemy enemy, Player killer)
        {
            ExperienceFrom(enemy);
            Record(killer, RecordKind.Kill, enemy.Definition.Id);
            if (_lootGenerator == null) return;
            var definition = enemy.Definition;
            int level = Math.Max(definition.Level, ProgressLevel);
            // A leader gives its own (World.DropFromElite) and its coins; a champion its own and its kind's.
            if (enemy.Elite != EliteRank.None) DropFromElite(enemy, killer, level);
            if (enemy.Elite == EliteRank.Leader)
            {
                DropEgg(enemy, killer);
                return;
            }
            // One of a pack gives its share of each chance (monsters.csv reward, World.RewardShare).
            float share = RewardShare(enemy, drops: true);
            if (_random.Chance(definition.DropChance / 100f * share))
            {
                DropItem(_lootGenerator.RollItem(level, _random, (int)(killer?.Stats.ItemRarity ?? 0)), Scatter(enemy.Position));
            }
            if (_random.Chance(definition.RuneChance / 100f * share))
            {
                var rune = _lootGenerator.RollRune(level, _random);
                if (rune != null) DropRune(rune, Scatter(enemy.Position));
            }
            // Only rolled for monsters that can drop one, so older sheets keep their random sequence.
            if (definition.PotionChance > 0 && _random.Chance(definition.PotionChance / 100f * share))
            {
                var consumable = RollConsumable(level);
                if (consumable != null) DropConsumable(consumable, Scatter(enemy.Position));
            }
            if (definition.MaterialChance > 0 && _random.Chance(definition.MaterialChance / 100f * share))
            {
                var material = Loot.Materials.FirstOrDefault(m => m.Id == definition.MaterialId);
                if (material != null) DropMaterial(material, Scatter(enemy.Position));
            }
            DropTrophies(enemy, share);
            DropEgg(enemy, killer);
            if (_random.Chance(CoinChance * share)) DropCoins(1 + level / CoinLevels + _random.Next(level / CoinLevels + 1), Scatter(enemy.Position));
        }

        // "rift" in a material's drops: any monster of a rift.
        public const string RiftTrophy = "rift";

        // Hunting trophies for the crafted sets (materials.csv drops, Docs/Gear.md): each its own chance, shared out
        // like the rest. Only rolled for monsters that have one, so older sheets keep their random sequence.
        void DropTrophies(Enemy enemy, float share)
        {
            foreach (var material in Loot.Materials)
            {
                foreach (var (monster, chance) in material.Drops)
                {
                    if ((monster == enemy.Definition.Id || monster == RiftTrophy && enemy.Rift != 0) && _random.Chance(chance / 100f * share)) DropMaterial(material, Scatter(enemy.Position));
                }
            }
        }

        // What share of its experience and of its chances of dropping things a monster gives: its sheet's reward for one
        // of a room's pack (many come at once, so each gives less, Docs/WorldRework.md 숫자 다시 맞추기), all of them for
        // one that came alone (a wanderer, one a test or a rift put down, the caves of a small map) or in a clump of a
        // world of caves (Pack.Shares).
        // An elite gives all of its (and more, World.DropFromElite).
        // A hunting ground's monsters give less again (World.HuntExperienceShare, HuntDropShare): they keep coming.
        internal float RewardShare(Enemy enemy, bool drops = false)
        {
            var pack = PackOf(enemy);
            float share = enemy.Elite == EliteRank.None && pack?.Shares == true ? enemy.Definition.RewardPercent / 100f : 1;
            if (pack?.Hunt == true) share *= drops ? HuntDropShare : HuntExperienceShare;
            return share;
        }

        // One of the consumables that drop at this level, by weight; null when there are none.
        ConsumableDefinition RollConsumable(int level)
        {
            var choices = Loot.Consumables.Where(c => c.Level <= level && c.Weight > 0).ToList();
            return choices.Count == 0 ? null : _random.PickWeighted(choices, c => c.Weight);
        }

        // Internal for the tests: what the boss leaves, without the fight.
        internal void DropFrom(Boss boss)
        {
            NecromancerDeath(boss);
            var definition = boss.Definition;
            ProgressLevel = Math.Max(ProgressLevel, definition.DropLevel);
            var everyone = Sharers(boss);
            ExperienceFrom(boss, everyone);
            if (_lootGenerator == null) return;

            // Each fighter's share is rolled for them and lies there for them alone (others do not see it).
            var owners = everyone.Count > 0 ? everyone : new List<Player> { null };
            var bossMaterial = Loot.Materials.FirstOrDefault(m => m.Id == definition.MaterialId);
            int runes = definition.RuneCount + AwakenedRunes(boss);
            float luck = AwakenedLuck(boss);
            foreach (var owner in owners)
            {
                int before = _groundLoot.Count;
                for (int i = 0; i < definition.DropCount; i++)
                {
                    DropItem(_lootGenerator.RollBossItem(definition.DropLevel, _random, definition.DropRarity), Scatter(boss.Position, 2));
                }
                for (int i = 0; i < runes; i++)
                {
                    var rune = _lootGenerator.RollRune(definition.DropLevel, _random);
                    if (rune != null) DropRune(rune, Scatter(boss.Position, 2));
                }
                for (int i = 0; i < definition.PotionCount; i++)
                {
                    var consumable = RollConsumable(definition.DropLevel);
                    if (consumable != null) DropConsumable(consumable, Scatter(boss.Position, 2));
                }
                for (int i = 0; bossMaterial != null && i < definition.MaterialCount; i++)
                {
                    DropMaterial(bossMaterial, Scatter(boss.Position, 2));
                }
                // Its legendaries, each with its own chance, and one of its weapons by one chance for them all.
                foreach (var legendary in _lootGenerator.OthersOf(definition.Id))
                {
                    if (RollLegendaryChance(legendary.LegendaryChance + luck)) DropItem(_lootGenerator.RollLegendary(legendary, _random), Scatter(boss.Position, 2));
                }
                var weapons = _lootGenerator.WeaponsOf(definition.Id);
                if (weapons.Count > 0 && RollLegendaryChance(weapons[0].LegendaryChance + luck))
                    DropItem(_lootGenerator.RollLegendary(LootGenerator.PickWeapon(weapons, owner?.Stats.Kind, _random), _random), Scatter(boss.Position, 2));
                // Rift shards for each fighter, the rift defense's way in (Docs/RiftDefense.md 5절).
                if (owner != null && Loot.Materials.FirstOrDefault(m => m.Id == RiftShard) is MaterialDefinition shard)
                    for (int i = 0; i < ShardsForFighter(definition.Level); i++) DropMaterial(shard, Scatter(boss.Position, 2));
                DropCoins(definition.DropLevel * BossCoinsPerLevel, Scatter(boss.Position, 2));
                // What only it leaves, for its gear at a workbench (BossForge); from both of a pair.
                foreach (var one in new[] { definition, definition.Twin })
                    if (one != null && one.HasTrophy && Loot.FindMaterial(one.TrophyId) is MaterialDefinition trophy)
                        for (int i = 0; i < one.TrophyCount; i++) DropMaterial(trophy, Scatter(boss.Position, 2));
                DropBossCore(definition, owner, luck, boss.Position);
                Own(before, owner, long.MaxValue);
            }
        }

        // A legendary's chance in a hundred, rolled in tenths: a sheet's 12.5 is 12.5, not 12 or 13.
        internal bool RollLegendaryChance(float percent) => _random.Next(1000) < MathF.Round(percent * 10);

        Vec2 Scatter(Vec2 origin, float spread = ScatterRadius)
        {
            var offset = Vec2.FromAngle(_random.NextFloat() * 2 * MathF.PI) * (MathF.Sqrt(_random.NextFloat()) * spread);
            return Collision.Resolve(Map, origin + offset, 0.2f);
        }

        GroundLoot Place(Item item, RuneDefinition rune, Vec2 position, long readyTick, ConsumableDefinition consumable = null, MaterialDefinition material = null,
            long expireTick = -1)
        {
            var loot = new GroundLoot(_nextId++, position, item, rune, readyTick, expireTick >= 0 ? expireTick : Tick + Ticks(LootSeconds), consumable, material);
            _groundLoot.Add(loot);
            // The oldest goes first when the floor fills up.
            if (_groundLoot.Count > MaxGroundLoot) _groundLoot.RemoveAt(0);
            return loot;
        }

        void UpdateLoot()
        {
            _groundLoot.RemoveAll(l => Tick >= l.ExpireTick);
            foreach (var player in _players)
            {
                if (player.IsDead) continue;
                // Oldest first, so the bag fills in the order things dropped.
                for (int i = 0; i < _groundLoot.Count; i++)
                {
                    var loot = _groundLoot[i];
                    if (Tick < loot.ReadyTick || !loot.For(player.Id, Tick) || Vec2.Distance(loot.Position, player.Position) > PickupRadius + PlayerRadius) continue;
                    if (loot.Item != null && !player.Inventory.TryAdd(loot.Item)) continue;
                    if (loot.Rune != null) player.Inventory.AddRune(loot.Rune);
                    if (loot.Consumable != null) player.Inventory.AddConsumable(loot.Consumable);
                    if (loot.Material != null) player.Inventory.AddMaterial(loot.Material, loot.Count);
                    _groundLoot.RemoveAt(i--);
                    player.InventoryVersion++;
                    _events.Add(new SimEvent(SimEventType.Pickup, player.Id, loot.Id));
                }
            }
        }

        // Moves an item from the bag into its slot; whatever was there takes its place in the bag. A shield only on a
        // knight.
        public bool EquipItem(int playerId, int itemId)
        {
            var player = FindPlayer(playerId);
            var item = player?.Inventory.Find(itemId);
            if (item == null || player.IsDead || item.Base.RequiredLevel > player.Level) return false;
            if (item.Base.Slot == ItemSlot.Shield && !ClassRules.CarriesShield(player.Classes)) return false;
            player.Inventory.Replace(item, player.Equipment[item.Base.Slot]);
            player.Equip(item);
            return true;
        }

        // Takes the item off into the bag: into slot at when it is empty (dropped there), or the first empty one.
        public bool UnequipItem(int playerId, ItemSlot slot, int at = -1)
        {
            var player = FindPlayer(playerId);
            var item = player?.Equipment[slot];
            if (item == null || player.IsDead || player.Inventory.IsFull) return false;
            player.Unequip(slot);
            player.Inventory.TryAdd(item, at);
            return true;
        }

        // Moves what is in bag slot from to slot to, trading places with what is there (Inventory.Move).
        public bool MoveBagSlot(int playerId, int from, int to)
        {
            var player = FindPlayer(playerId);
            if (player == null || !player.Inventory.Move(from, to)) return false;
            player.InventoryVersion++;
            return true;
        }

        // A weapon from the bag into the spare slot (Docs/Weapons.md, 무기 두 벌); the spare there before goes to the bag.
        public bool EquipSpare(int playerId, int itemId)
        {
            var player = FindPlayer(playerId);
            var item = player?.Inventory.Find(itemId);
            if (item == null || player.IsDead || item.Base.Slot != ItemSlot.Weapon || item.Base.RequiredLevel > player.Level) return false;
            player.Inventory.Replace(item, player.Equipment.Spare);
            player.EquipSpare(item);
            return true;
        }

        public bool UnequipSpare(int playerId, int at = -1)
        {
            var player = FindPlayer(playerId);
            var item = player?.Equipment.Spare;
            if (item == null || player.IsDead || player.Inventory.IsFull) return false;
            player.UnequipSpare();
            player.Inventory.TryAdd(item, at);
            return true;
        }

        // Seconds a weapon swap holds back the next basic attack.
        public const float SwapSeconds = 0.25f;

        // The weapon in hand and the spare change places: the combo starts again, and the next basic attack waits
        // SwapSeconds (or the recovery of the last, if longer). A swap is free and can be made while rolling.
        public bool SwapWeapons(int playerId)
        {
            var player = FindPlayer(playerId);
            if (player == null || player.IsDead) return false;
            if (player.Equipment[ItemSlot.Weapon] == null && player.Equipment.Spare == null) return false;
            // A guard, charge or aim of the weapon put away is cut off; an orb's well goes on (World.WeaponArts.cs).
            CancelArt(player);
            ClearTrait(player);
            // An empty gun's loading holds back the gun alone (Player.ReloadAt), not the weapon taken in its place.
            if (ReloadTicksLeft(player) > 0) player.AttackCooldown = 0;
            player.Equipment.SwapWeapons();
            player.RefreshStats();
            player.InventoryVersion++;
            player.LastAttackTick = -1;
            player.ComboStep = 0;
            player.AttackCooldown = Math.Max(player.AttackCooldown, Ticks(SwapSeconds));
            _events.Add(new SimEvent(SimEventType.Swapped, player.Id));
            return true;
        }

        // Fills the item's first empty socket with one of the player's runes. Works on worn items too.
        public bool InsertRune(int playerId, int itemId, RuneDefinition rune)
        {
            var player = FindPlayer(playerId);
            if (player == null || player.IsDead || rune == null || player.Inventory.CountOf(rune) == 0) return false;
            bool worn = player.Equipment.Items.Any(i => i.Id == itemId);
            var item = worn ? player.Equipment.Items.First(i => i.Id == itemId) : player.Inventory.Find(itemId);
            int socket = item == null ? -1 : Array.IndexOf(item.Sockets.ToArray(), null);
            if (socket < 0) return false;

            player.Inventory.TakeRune(rune);
            item.TryInsertRune(socket, rune, Loot?.Runewords ?? Array.Empty<Runeword>());
            if (worn) player.RefreshStats();
            player.InventoryVersion++;
            return true;
        }

        // Drinks or eats one from the bag: it heals over its seconds (a mana potion fills mana at once instead), and then
        // every consumable waits its cooldown. False when the player cannot: dead, none left, still waiting, or already
        // full.
        public bool UseConsumable(int playerId, ConsumableDefinition consumable)
        {
            var player = FindPlayer(playerId);
            if (player == null || player.IsDead || consumable == null || player.ConsumableCooldown > 0) return false;
            // A potion is no use at full health; a food still gives its buff, a recall scroll still takes them home.
            if (player.Health >= player.Stats.MaxHealth && !consumable.UsableAtFullHealth) return false;
            if (consumable.Recalls && (player.Recalling || player.Held)) return false;
            if (consumable.RestoresMana && player.Mana >= player.Stats.MaxMana) return false;
            if (!player.Inventory.TakeConsumable(consumable)) return false;
            if (consumable.Recalls) StartRecall(player);
            // A map scrap: the reader's own map marks the nearest thing to find they have not seen (MapView).
            if (consumable.ReadsMap) _events.Add(new SimEvent(SimEventType.MapRead, player.Id, position: player.Position));

            // The alchemist's potion_power fills more from what is not food.
            float potion = consumable.IsFood ? 1 : (100 + LifeBonus(player, LifeEffect.PotionPower)) / 100f * (1 + player.Stats.Effects.PotionMore / 100f);
            if (consumable.IsFood)
            {
                player.Eat(consumable, LifeBonus(player, LifeEffect.FoodTime));
                _events.Add(new SimEvent(SimEventType.Ate, player.Id, amount: Loot?.Consumables.ToList().IndexOf(consumable) ?? -1));
            }
            // A resistance potion: beside the food, for its time.
            if (consumable.IsTonic)
            {
                player.Drink(consumable);
                _events.Add(new SimEvent(SimEventType.Ate, player.Id, amount: Loot?.Consumables.ToList().IndexOf(consumable) ?? -1));
            }
            if (consumable.RestoresMana)
            {
                float before = player.Mana;
                player.Mana = Math.Min(player.Stats.MaxMana, player.Mana + player.Stats.MaxMana * consumable.Heal / 100f * potion);
                _events.Add(new SimEvent(SimEventType.ManaRestored, player.Id, target: Loot?.Consumables.ToList().IndexOf(consumable) ?? -1,
                    amount: (int)MathF.Round(player.Mana - before)));
            }
            else if (consumable.Heal > 0)
            {
                int ticks = Ticks(consumable.Seconds);
                float amount = player.Stats.MaxHealth * consumable.Heal / 100f * potion;
                player.HealPerTick = amount / ticks;
                player.HealTicks = ticks;
                _events.Add(new SimEvent(SimEventType.Healed, player.Id, PotionHealed, (int)MathF.Round(amount)));
            }
            player.ConsumableCooldown = consumable.IsFood ? Ticks(consumable.Cooldown)
                : Math.Max(1, (int)(Ticks(consumable.Cooldown) * (1 - LifeSkills.CutOf(LifeBonus(player, LifeEffect.PotionCooldown)))));
            player.InventoryVersion++;
            return true;
        }

        // Drops an item from the bag on the floor in front of the player.
        public bool DiscardItem(int playerId, int itemId)
        {
            var player = FindPlayer(playerId);
            var item = player?.Inventory.Find(itemId);
            if (item == null || player.IsDead) return false;
            player.Inventory.Remove(item);
            player.InventoryVersion++;
            var position = Collision.Resolve(Map, player.Position + player.Facing * DiscardDistance, 0.2f);
            Place(item, null, position, Tick + Ticks(DiscardSeconds));
            return true;
        }
    }
}
