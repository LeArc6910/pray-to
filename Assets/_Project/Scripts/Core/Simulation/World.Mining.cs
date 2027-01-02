using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // Digging walls for materials, building with them, and crafting. A wall takes its hardness in hits, less with
    // mining speed; partly dug walls keep their damage. Every tile that changes is recorded, so the host can tell
    // clients that joined later. See Docs/Crafting.md.
    public sealed partial class World
    {
        // How far ahead of the player's centre the tile to dig or build on is.
        const float DigReach = 0.9f;
        public const float BuildReach = 1;
        // A Dug event's Amount when the tile broke, and when the pickaxe in hand is not good enough.
        public const int DugThrough = 100;
        public const int NeedsBetterPickaxe = -2;
        // A Dug event's Amount when the blow lit a lamp (nothing broke).
        public const int LampLit = -3;

        readonly Dictionary<int, float> _wallDamage = new Dictionary<int, float>();
        readonly Dictionary<int, TileType> _changedTiles = new Dictionary<int, TileType>();
        readonly List<TileChange> _newTileChanges = new List<TileChange>();

        public TileData Tiles { get; }

        // Every tile that differs from what the seed made, for players who join later.
        // The tile a player at this position facing this way builds, plants and waters on, and switches machines on.
        public static (int X, int Y) TileAhead(Vec2 position, Vec2 facing)
        {
            var ahead = position + facing * BuildReach;
            return (TileMap.Cell(ahead.X), TileMap.Cell(ahead.Y));
        }

        // Where a placed thing goes (2026-11-09, found by the first-ten-minutes playtest): the tile ahead, or the one
        // after it when the player stands so far into that tile that their own body would be in the way, which
        // otherwise refused [놓기] silently at a third of the places a player can stand.
        public static (int X, int Y) PlaceAhead(Vec2 position, Vec2 facing)
        {
            var (x, y) = TileAhead(position, facing);
            if (!Touches(position, PlayerRadius, x, y)) return (x, y);
            var further = position + facing * (BuildReach + 1);
            return (TileMap.Cell(further.X), TileMap.Cell(further.Y));
        }

        // The tile a swing digs (2026-11-09, found by the guide bot on the web: from the far side of their own tile, a
        // player's reach ended inside it, so a swing at the wall right beside them did nothing, and a bot stood
        // swinging at a vein for minutes): the tile DigReach ahead, or the next one that way while that is still
        // the player's own.
        public static (int X, int Y) DigAhead(Vec2 position, Vec2 facing)
        {
            var ahead = position + facing * DigReach;
            int x = TileMap.Cell(ahead.X), y = TileMap.Cell(ahead.Y);
            if (x != TileMap.Cell(position.X) || y != TileMap.Cell(position.Y)) return (x, y);
            var further = position + facing * (DigReach + 0.5f);
            return (TileMap.Cell(further.X), TileMap.Cell(further.Y));
        }

        public List<TileChange> ChangedTiles() =>
            _changedTiles.Select(pair => new TileChange(pair.Key % Map.Width, pair.Key / Map.Width, pair.Value)).ToList();

        // Whether a tile of the type stands where the map was changed since it was made: something built, not laid by
        // the world (the guide's "place:" goals, Docs/Guide.md).
        public bool Built(TileType type) => _changedTiles.ContainsValue(type);

        // Tiles changed since the last call.
        public List<TileChange> TakeTileChanges()
        {
            var changes = new List<TileChange>(_newTileChanges);
            _newTileChanges.Clear();
            return changes;
        }

        // The cell ahead of the player, if it is a wall they can dig.
        (int X, int Y, TileDefinition Tile)? DigTarget(Player player)
        {
            if (Tiles == null) return null;
            var (x, y) = DigAhead(player.Position, player.Facing);
            // In the pocket nothing is dug but a dungeon's hidden room's cracked wall (World.Dungeon.cs).
            // And a rift's placed things before its challenge (World.RiftBuild.cs).
            if (Map.IsEdge(x, y) && !IsDungeonCrack(x, y) && !RiftTakesBack(x, y) || Map[x, y] == TileType.Lava) return null;
            // A laid floor or a door only comes up to a pickaxe, so swinging at monsters in a base never takes it up.
            if ((TileMap.IsPaving(Map[x, y]) || TileMap.IsDoor(Map[x, y])) && !HoldsPickaxe(player)) return null;
            // A locked door comes up only to whoever locked it (World.LockDoor).
            if (Map[x, y] == TileType.LockedDoor && LockOwner(x, y) is string owner && owner != player.Name) return null;
            // Striking a big machine's part strikes the machine.
            if (AnchorOf(Map, x, y) is (int ax, int ay)) (x, y) = (ax, ay);
            // And the right half of a wide prop, the prop (a boulder, a fallen trunk: BiomeProps).
            if (BiomeProps.AnchorOf(Map, x, y) is (int px, int py)) (x, y) = (px, py);
            var tile = Tiles.Find(Map[x, y]);
            if (tile == null) return null;
            return (x, y, tile);
        }

        void Dig(Player player)
        {
            var target = DigTarget(player);
            if (target == null) return;
            var (x, y, tile) = target.Value;
            // A lamp that is out is lit by the blow and stays lit (Docs/BiomeRework.md 흙 동굴: a tile like any built
            // one, so it is saved and sent); a lit one stands. Neither is ever dug.
            if (BiomeProps.IsLamp(tile.Tile))
            {
                if (tile.Tile == TileType.UnlitLamp)
                {
                    SetTile(x, y, TileType.LitLamp);
                    _events.Add(new SimEvent(SimEventType.Dug, player.Id, amount: LampLit, position: TileMap.Center(x, y)));
                }
                return;
            }
            // Obsidian and the like need a better pickaxe: a Dug event with Amount -2 says so.
            int held = HoldsPickaxe(player) ? player.Equipment[ItemSlot.Weapon].Base.Level : 0;
            if (tile.Pickaxe > 0 && held < tile.Pickaxe)
            {
                _events.Add(new SimEvent(SimEventType.Dug, player.Id, amount: NeedsBetterPickaxe, position: TileMap.Center(x, y)));
                return;
            }
            // A chest with something in it stays put, so nothing is lost.
            var chest = ChestAt(x, y);
            if (chest != null && !IsEmpty(chest)) return;
            int key = y * Map.Width + x;
            float damage = _wallDamage.GetValueOrDefault(key) + DigPowerOf(player);
            bool broken = damage >= tile.Hardness - 1e-4f;
            // How far it is dug now, so clients can crack it that much: 1 to 99, or 100 when it gives way.
            int dug = broken ? DugThrough : Math.Clamp((int)MathF.Round(damage / tile.Hardness * 100), 1, DugThrough - 1);
            _events.Add(new SimEvent(SimEventType.Dug, player.Id, amount: dug, position: TileMap.Center(x, y)));
            if (!broken)
            {
                _wallDamage[key] = damage;
                return;
            }

            _wallDamage.Remove(key);
            if (StrikeDungeonCrack(x, y, broken)) return;
            var machine = MachineAt(x, y);
            if (machine != null) Empty(machine, player);
            var placedIn = RiftPlacedRun(x, y);
            int placedSize = SizeOf(Map[x, y]);
            // A harvest prop leaves its spent form, to grow back at dawn (World.Harvest.cs).
            if (HarvestProps.IsGrown(tile.Tile)) Spend(x, y, tile.Tile);
            else ClearTile(x, y);
            if (placedIn != null) RiftForget(placedIn, x, y, placedSize);
            // A wide prop goes with both its tiles; a spore sac bursts into the cloud a spore monster leaves (it fills
            // the monsters in it and does nothing to players: World.MonsterAttacks' Deathcloud).
            if (BiomeProps.Wide(tile.Tile) && Map[x + 1, y] == TileType.StructurePart) ClearTile(x + 1, y);
            if (tile.Tile == TileType.SporeSac)
            {
                _hazards.Add(new Hazard(_nextId++, 0, 0, HazardShape.Balm, TileMap.Center(x, y), new Vec2(0, -1), DeathcloudRadius, DeathcloudFill, 0, Tick,
                    Tick + Ticks(DeathcloudSeconds)));
            }
            // A third of its hardness, at least one: plain rock 1, ore and harder rock more.
            GainLifeExperience(player, LifeSkill.Mining, Math.Max(1, (tile.Hardness + 2) / 3));
            player.Inventory.AddMaterial(tile.Material, tile.Count);
            // The mining passives (World.Life.cs): more from a vein, now and then a rune in it.
            if (tile.Tile.ToString().EndsWith("Ore"))
            {
                int extra = LifeMore(player, LifeEffect.OreExtra, 1) - 1;
                if (extra > 0) player.Inventory.AddMaterial(tile.Material, extra);
                if (LifeChance(player, LifeEffect.OreRune) && _lootGenerator?.RollRune(Math.Max(1, player.Level), _random) is RuneDefinition rune)
                    player.Inventory.AddRune(rune);
            }
            if (tile.Extra != null && tile.ExtraChance > 0 && _random.Chance(tile.ExtraChance / 100f)) player.Inventory.AddMaterial(tile.Extra);
            player.InventoryVersion++;
        }

        // Puts the material's tile on the floor ahead of the player. False when it cannot be placed there: not a
        // floor (bare or laid), someone or a crop in the way, inside a boss arena, or no such material in the bag.
        // Building over a laid floor gives the floor back. A floor can be laid where a player stands.
        public bool PlaceTile(int playerId, MaterialDefinition material)
        {
            var player = FindPlayer(playerId);
            if (player == null || player.IsDead || material?.Places == null || player.Inventory.CountOf(material) == 0) return false;
            // A floor is laid even under its player; anything else goes on the first tile ahead clear of them.
            bool paving = TileMap.IsPaving(material.Places.Value);
            var (x, y) = paving ? TileAhead(player.Position, player.Facing) : PlaceAhead(player.Position, player.Facing);
            if (SizeOf(material.Places.Value) > 1) return PlaceBig(player, material, x, y);
            var under = Map[x, y];
            if (!CanBuildAt(x, y, material.Places.Value) || !TileMap.IsGround(under) || under == material.Places || CropAt(x, y) != null) return false;
            if ((!paving && _players.Any(p => !p.IsDead && Touches(p.Position, PlayerRadius, x, y)))
                || _enemies.Any(e => !e.IsDead && Touches(e.Position, e.Definition.Radius, x, y))
                || _bosses.Any(b => Touches(b.Position, b.Definition.Radius, x, y) || b.Arena.Holds(TileMap.Center(x, y), 1)))
            {
                return false;
            }

            player.Inventory.TakeMaterial(material);
            if (TileMap.IsPaving(under) && Tiles?.Find(under) is TileDefinition laid) player.Inventory.AddMaterial(laid.Material, laid.Count);
            player.InventoryVersion++;
            SetTile(x, y, material.Places.Value);
            RiftPlacedTiles(new[] { (x, y) });
            var machine = MachineAt(x, y);
            if (machine != null) machine.Direction = Machine.DirectionOf(player.Facing);
            if (material.Places == TileType.Bed) ClaimBed(player, x, y);
            if (IsMachineMaterial(material)) GainLifeExperience(player, LifeSkill.Machinery, 2);
            return true;
        }

        // Where a big machine of the size goes (its lower left tile) for a player facing that way with the tile ahead at
        // (x, y): the square from it, on away from the player and upward. The screen's frame shows the same square.
        public static (int X, int Y) BigOrigin(int x, int y, Vec2 facing, int size)
        {
            int direction = Machine.DirectionOf(facing);
            return (Machine.Steps[direction].X < 0 ? x - (size - 1) : x, Machine.Steps[direction].Y < 0 ? y - (size - 1) : y);
        }

        // A big machine (SizeOf > 1) goes on the square ahead (BigOrigin). Every tile of it must be bare or laid floor,
        // clear of bodies and crops and outside an arena.
        bool PlaceBig(Player player, MaterialDefinition material, int x, int y)
        {
            var kind = material.Places.Value;
            int size = SizeOf(kind);
            int direction = Machine.DirectionOf(player.Facing);
            var (ox, oy) = BigOrigin(x, y, player.Facing, size);
            var tiles = Footprint(ox, oy, size).ToList();
            foreach (var (tx, ty) in tiles)
            {
                if (!Map.InBounds(tx, ty) || !CanBuildAt(tx, ty, kind) || !TileMap.IsGround(Map[tx, ty]) || CropAt(tx, ty) != null) return false;
                if (_players.Any(p => !p.IsDead && Touches(p.Position, PlayerRadius, tx, ty))
                    || _enemies.Any(e => !e.IsDead && Touches(e.Position, e.Definition.Radius, tx, ty))
                    || _bosses.Any(b => Touches(b.Position, b.Definition.Radius, tx, ty) || b.Arena.Holds(TileMap.Center(tx, ty), 1)))
                    return false;
            }
            player.Inventory.TakeMaterial(material);
            foreach (var (tx, ty) in tiles)
            {
                if (TileMap.IsPaving(Map[tx, ty]) && Tiles?.Find(Map[tx, ty]) is TileDefinition laid) player.Inventory.AddMaterial(laid.Material, laid.Count);
                SetTile(tx, ty, tx == ox && ty == oy ? kind : TileType.MachinePart);
            }
            RiftPlacedTiles(tiles);
            player.InventoryVersion++;
            var machine = MachineAt(ox, oy);
            if (machine != null) machine.Direction = direction;
            if (IsMachineMaterial(material)) GainLifeExperience(player, LifeSkill.Machinery, 2);
            return true;
        }

        // Whether the material is placed as a machine (tiles.csv machines) or a turret: what machinery is about.
        bool IsMachineMaterial(MaterialDefinition material) =>
            material?.Places is TileType kind && (Tiles?.Machine(kind) != null || IsTurret(kind) || kind == TileType.Mortar);

        // Clears a broken tile to floor; a big machine's every tile goes with it.
        void ClearTile(int x, int y)
        {
            int size = SizeOf(Map[x, y]);
            if (size > 1)
                foreach (var (tx, ty) in Footprint(x, y, size).ToList()) SetTile(tx, ty, TileType.Floor);
            else SetTile(x, y, TileType.Floor);
        }

        // Makes the recipe from the player's materials. False when something is missing, its crafting station is not
        // within StationReach, or the bag has no room for an item.
        // Ingredients come from the bag first, then from chests within CraftChestReach, nearest first. times makes it
        // that many times over, or as many as the materials and the bag allow; returns how many were made.
        public bool Craft(int playerId, Recipe recipe) => CraftMany(playerId, recipe, 1) > 0;

        // How a player makes something (InventoryCommand.Craft): at once when it takes no time (CraftRules.Seconds),
        // else one after another while they stay by the station, each taking its seconds; nothing is used until each is
        // done. Returns how many were made at once, or for a timed one how many it set about making.
        public int StartCrafting(int playerId, Recipe recipe, int times)
        {
            float seconds = CraftRules.Seconds(recipe, Tiles);
            if (seconds <= 0) return CraftMany(playerId, recipe, times);
            var player = FindPlayer(playerId);
            if (player == null || player.IsDead || recipe == null || MadeByMachine(recipe) || !CanMake(player, recipe)) return 0;
            player.Crafting = new CraftJob(recipe, Math.Max(1, times), Ticks(seconds));
            return player.Crafting.Left;
        }

        public bool StopCrafting(int playerId)
        {
            var player = FindPlayer(playerId);
            if (player?.Crafting == null) return false;
            player.Crafting = null;
            _events.Add(new SimEvent(SimEventType.Crafted, player.Id, amount: 0));
            return true;
        }

        // The gear made from what the bosses leave (the host gives it with its sheets), or null.
        public BossForge Forge { get; set; }

        // A boss's gear is made only by who has beaten that boss.
        static bool MayMake(Player player, Recipe recipe) =>
            recipe.Boss == null || player.Records.TryGetValue((RecordKind.Boss, recipe.Boss), out int beaten) && beaten > 0;

        // The recipe's number for messages: the sheet's recipes, then the boss gear after them; -1 for neither.
        internal int CraftIndex(Recipe recipe)
        {
            int index = Loot?.Recipes.ToList().IndexOf(recipe) ?? -1;
            return index >= 0 || Forge == null || Forge.IndexOf(recipe) < 0 ? index : Loot.Recipes.Count + Forge.IndexOf(recipe);
        }

        // Whether the player could make one now: by the station, the ingredients in the bag and the chests near, room
        // for an item.
        bool CanMake(Player player, Recipe recipe)
        {
            if (recipe.Hidden || !MayMake(player, recipe)) return false;
            if (recipe.Station != null && !Map.Near(player.Position, recipe.Station.Value, StationReach)) return false;
            if (recipe.Item != null && (player.Inventory.IsFull || _lootGenerator == null)) return false;
            var chests = ChestsNear(player.Position);
            return recipe.Ingredients.All(i => player.Inventory.CountOfKind(i.Material) + chests.Sum(c => c.Chest.CountOfKind(i.Material)) >= i.Count);
        }

        // A tick of the hand work: done, it is made and the next begins; walked off, dead or short, it stops.
        void RunCrafting(Player player)
        {
            var job = player.Crafting;
            if (job == null) return;
            if (player.IsDead || !CanMake(player, job.Recipe))
            {
                player.Crafting = null;
                _events.Add(new SimEvent(SimEventType.Crafted, player.Id, amount: 0));
                return;
            }
            if (++job.Done < job.Ticks) return;
            int made = CraftMany(player.Id, job.Recipe, 1);
            _events.Add(new SimEvent(SimEventType.Crafted, player.Id, amount: made, target: CraftIndex(job.Recipe) + 1));
            job.Left--;
            job.Done = 0;
            if (made == 0 || job.Left <= 0) player.Crafting = null;
        }

        public int CraftMany(int playerId, Recipe recipe, int times)
        {
            var player = FindPlayer(playerId);
            if (player == null || player.IsDead || recipe == null || recipe.Hidden || MadeByMachine(recipe) || !MayMake(player, recipe)) return 0;
            if (recipe.Station != null && !Map.Near(player.Position, recipe.Station.Value, StationReach)) return 0;
            var chests = ChestsNear(player.Position);
            int made = 0;
            for (; made < times; made++)
            {
                // Any quality of a crop will do (MaterialDefinition.Kind), the plainest first.
                if (recipe.Ingredients.Any(i => player.Inventory.CountOfKind(i.Material) + chests.Sum(c => c.Chest.CountOfKind(i.Material)) < i.Count)) break;
                if (recipe.Item != null && (player.Inventory.IsFull || _lootGenerator == null)) break;
                TakeFrom(player, chests, recipe.Ingredients);
                int ingredients = recipe.Ingredients.Sum(i => i.Count);
                if (recipe.Boss != null)
                {
                    // Just as the boss would have dropped it. It teaches as the metal in it does, not the pile of what the boss left.
                    player.Inventory.TryAdd(Register(_lootGenerator.RollLegendary(recipe.Item, _random)));
                    GainLifeExperience(player, LifeSkill.Smithing, 4 + BossForge.Bars(recipe.Item));
                }
                else if (recipe.Item != null)
                {
                    // Gear teaches smithing, and the smith's hand now and then makes it magic.
                    var rarity = LifeChance(player, LifeEffect.CraftRarity) ? Rarity.Uncommon : Rarity.Common;
                    player.Inventory.TryAdd(Register(_lootGenerator.RollItem(recipe.Item, recipe.Item.Level, rarity, _random)));
                    GainLifeExperience(player, LifeSkill.Smithing, 4 + ingredients);
                }
                if (recipe.Consumable != null)
                {
                    // Cooking at a furnace teaches cooking, anything else made to drink or use alchemy; the skill may
                    // make more (Docs/LifeSkills.md).
                    bool cooking = recipe.Station == TileType.Furnace;
                    player.Inventory.AddConsumable(recipe.Consumable, LifeMore(player, cooking ? LifeEffect.ExtraDish : LifeEffect.BrewExtra, recipe.Count));
                    GainLifeExperience(player, cooking ? LifeSkill.Cooking : LifeSkill.Alchemy, (cooking ? 2 : 4) + ingredients);
                }
                if (recipe.Material != null)
                {
                    // A machine (what is placed and works as one) teaches machinery, and the skill may make more.
                    bool machine = IsMachineMaterial(recipe.Material);
                    player.Inventory.AddMaterial(recipe.Material, machine ? LifeMore(player, LifeEffect.MachineExtra, recipe.Count) : recipe.Count);
                    if (machine) GainLifeExperience(player, LifeSkill.Machinery, 4 + ingredients);
                }
            }
            if (made > 0) player.InventoryVersion++;
            return made;
        }

        // Takes the materials out of the bag first and then the chests near, in any quality, the plainest first.
        void TakeFrom(Player player, List<(int Key, Inventory Chest)> chests, IEnumerable<(MaterialDefinition Material, int Count)> cost)
        {
            foreach (var (material, count) in cost)
            {
                int fromBag = Math.Min(count, player.Inventory.CountOfKind(material));
                if (fromBag > 0) player.Inventory.TakeKind(material, fromBag);
                int left = count - fromBag;
                foreach (var (key, chest) in chests)
                {
                    int take = Math.Min(left, chest.CountOfKind(material));
                    if (take == 0) continue;
                    chest.TakeKind(material, take);
                    _chestVersions[key] = _chestVersions.GetValueOrDefault(key) + 1;
                    left -= take;
                }
            }
        }

        // Puts back what a world save holds: changed tiles, crops with how far they had grown and the water they had
        // left, and the drop level bosses had raised. Nothing is announced; players who join get it all as usual.
        public void Restore(
            IEnumerable<TileChange> tiles,
            IEnumerable<(CropDefinition Crop, int X, int Y, long Grown, long WetLeft)> crops,
            int progressLevel,
            IEnumerable<(int X, int Y, Inventory Contents)> chests = null,
            IEnumerable<(int X, int Y, string Owner)> beds = null,
            IEnumerable<(int X, int Y, string Owner)> locks = null)
        {
            foreach (var tile in tiles)
            {
                if (Map.InBounds(tile.X, tile.Y) && !Map.IsEdge(tile.X, tile.Y)) SetTile(tile.X, tile.Y, tile.Type);
            }
            foreach (var (x, y, contents) in chests ?? Enumerable.Empty<(int, int, Inventory)>()) FillChest(x, y, contents);
            foreach (var (crop, x, y, grown, wetLeft) in crops)
            {
                if (!Map.InBounds(x, y) || !TileMap.IsFarmland(Map[x, y])) continue;
                _crops[y * Map.Width + x] = new Crop(crop, x, y, grown, Tick, Tick + Math.Clamp(wetLeft, 0, WaterTicks));
            }
            foreach (var (x, y, owner) in beds ?? Enumerable.Empty<(int, int, string)>()) RestoreBed(x, y, owner);
            foreach (var (x, y, owner) in locks ?? Enumerable.Empty<(int, int, string)>()) RestoreLock(x, y, owner);
            // A locked door whose owner the save lost would be a wall to everyone: it opens again.
            foreach (var tile in ChangedTiles().Where(t => t.Type == TileType.LockedDoor && LockOwner(t.X, t.Y) == null)) SetTile(tile.X, tile.Y, TileType.Door);
            ProgressLevel = Math.Max(ProgressLevel, progressLevel);
            _newTileChanges.Clear();
            _newCropChanges.Clear();
        }

        // Puts a tile straight on the map as if it were built: a scene for the play mode tests or the cloud's playtests
        // (Client/Playtest.cs). The change goes out to the clients like any other, unlike Restore's.
        internal void Build(int x, int y, TileType type)
        {
            if (Map.InBounds(x, y) && !Map.IsEdge(x, y)) SetTile(x, y, type);
        }

        void SetTile(int x, int y, TileType type)
        {
            if (Map[x, y] == TileType.Chest || type == TileType.Chest) ChestTileChanged(x, y, type);
            if (Map[x, y] == TileType.Bed) BedTileChanged(x, y, type);
            if (Map[x, y] == TileType.LockedDoor) LockTileChanged(x, y, type);
            if (Tiles?.Machine(Map[x, y]) != null || Tiles?.Machine(type) != null) MachineTileChanged(x, y, type);
            Map[x, y] = type;
            _changedTiles[y * Map.Width + x] = type;
            _newTileChanges.Add(new TileChange(x, y, type));
        }

        // Whether a circle overlaps the tile's square.
        static bool Touches(Vec2 centre, float radius, int x, int y)
        {
            float nearestX = Math.Clamp(centre.X, x, x + 1);
            float nearestY = Math.Clamp(centre.Y, y, y + 1);
            float dx = centre.X - nearestX;
            float dy = centre.Y - nearestY;
            return dx * dx + dy * dy < radius * radius;
        }
    }
}
