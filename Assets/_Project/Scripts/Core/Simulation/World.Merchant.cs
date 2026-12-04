using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // How well a player knows someone: points (World.PointsPerHeart a heart), the days they last talked, gave a gift
    // and did the day's request, once a day each, and which heart gifts they have had (a bit per heart). Kept with
    // the character (CharacterSave).
    public sealed class Friendship
    {
        public int Points { get; internal set; }
        public int TalkedDay { get; internal set; }
        public int GiftedDay { get; internal set; }
        public int RequestDay { get; internal set; }
        public int HeartGifts { get; internal set; }
        public int Hearts => World.HeartsOf(Points);

        public (int Points, int TalkedDay, int GiftedDay, int RequestDay, int HeartGifts) Saved => (Points, TalkedDay, GiftedDay, RequestDay, HeartGifts);
    }

    // The merchant and other people (Docs/Npcs.md): buying and selling for coins, talking and gifts once a day, and
    // friendship that makes the prices kinder and opens more of the shop.
    public sealed partial class World
    {
        public const string Coin = "coin";
        public const int MaxHearts = 5;
        public const int PointsPerHeart = 100;
        public const int TalkPoints = 10;
        // A gift's reaction (an Npc event's Amount) and what it does to friendship; World.Talked for talking.
        public const int Disliked = 0;
        public const int Neutral = 1;
        public const int Liked = 2;
        public const int Loved = 3;
        public const int Talked = 4;
        // A request done; a story step done; and HeartGift + hearts for a heart gift given on talking.
        public const int RequestDone = 5;
        public const int StoryDone = 6;
        public const int HeartGift = 16;
        static readonly int[] GiftPoints = { -20, 20, 45, 80 };
        // Daily shop rows on sale each day, and how much kinder the prices get with each heart (percent).
        public const int DailyShopItems = 2;
        // The wandering merchant's daily rows on sale each day, from those of the camp's biome and the rest (3c).
        public const int WandererDailyItems = 3;
        public const int HeartPercent = 4;
        // The most of one row bought or sold at once.
        public const int MaxTrade = 99;
        // How many of one thing a person buys from everyone in a day; past that they have had enough until tomorrow,
        // so machines that never stop do not make coins without end (Docs/Npcs.md, 하루에 사는 양).
        public const int DailySellLimit = 20;

        readonly Dictionary<ShopEntry, int> _soldToday = new Dictionary<ShopEntry, int>();
        int _soldDay;

        // How many of the row's thing its person has bought today, from anyone.
        public int SoldToday(ShopEntry entry)
        {
            if (_soldDay != Today)
            {
                _soldDay = Today;
                _soldToday.Clear();
            }
            return entry == null ? 0 : _soldToday.GetValueOrDefault(entry);
        }

        public int SellLeft(ShopEntry entry) => Math.Max(0, DailySellLimit - SoldToday(entry));

        public NpcData Npcs { get; private set; }

        MaterialDefinition CoinMaterial => Loot?.Materials.FirstOrDefault(m => m.Id == Coin);

        public static int HeartsOf(int points) => Math.Clamp(points / PointsPerHeart, 0, MaxHearts);

        public static int BuyPrice(ShopEntry entry, int hearts, int day = 0)
        {
            int price = (entry.Buy * (100 - HeartPercent * hearts) + 99) / 100;
            // Market day: cheaper still.
            return EventOf(day) == DayEvent.Market ? Math.Max(1, (price * MarketPercent + 99) / 100) : price;
        }

        // What a person pays for one: the row's price, more for silver or gold (MaterialDefinition.Quality), more with
        // each heart, and for a crop more on the day of the harvest festival.
        // What the life skills add to a sale (World.Life.cs): crops by crop_price, dishes (made at a furnace) by
        // dish_price, percent of the price.
        int LifePricePercent(Player player, ShopEntry entry)
        {
            if (entry.Material != null && Tiles?.Crops.Any(c => c.HarvestMaterial?.Id == entry.Material.Id) == true)
                return 100 + (int)LifeBonus(player, LifeEffect.CropPrice);
            if (entry.Consumable != null && Loot?.Recipes.Any(r => r.Consumable == entry.Consumable && r.Station == TileType.Furnace) == true)
                return 100 + (int)LifeBonus(player, LifeEffect.DishPrice);
            return 100;
        }

        public static int SellPrice(ShopEntry entry, int hearts, int quality = 0, int day = 0)
        {
            int price = entry.Sell * MaterialDefinition.QualityPercent(quality) / 100 * (100 + HeartPercent * hearts) / 100;
            return EventOf(day) == DayEvent.Harvest && entry.Material?.HasQuality == true ? price * HarvestPercent / 100 : price;
        }

        // What the merchant pays for a piece of gear: more for a higher level, a rarer one and an upgraded one.
        public static int ItemValue(Item item, int hearts)
        {
            int[] rarity = { 1, 2, 3, 5, 8 };
            int value = (4 + item.Level) * rarity[Math.Clamp((int)item.Rarity, 0, rarity.Length - 1)] / 2 + item.Upgrade * 5;
            return value * (100 + HeartPercent * hearts) / 100;
        }

        // What a person has on sale the day: every everyday row of theirs and DailyShopItems of their daily rows,
        // picked by the day alone so every client works out the same. Without a person, the merchant. biome: where the
        // person stands, for the wandering merchant's rows of a biome (ShopEntry.Biomes); those are off sale elsewhere.
        public static IReadOnlyList<ShopEntry> ShopFor(NpcData npcs, int day, NpcDefinition npc = null, Biome? biome = null)
        {
            if (npcs == null) return Array.Empty<ShopEntry>();
            npc ??= npcs.Merchant;
            // An event's goods only on its day (the festival, 2026-11-09).
            var today = EventOf(day);
            var own = npcs.Shop.Where(e => e.Npc == npc && (e.OnlyOn == DayEvent.None || e.OnlyOn == today) && e.SoldIn(biome)).ToList();
            var daily = own.Where(e => e.Daily && e.Buy > 0).ToList();
            var random = new GameRandom((ulong)Math.Max(1, day) * 31 + (ulong)Math.Max(0, npcs.IndexOf(npc)), stream: 11);
            var picked = new HashSet<ShopEntry>();
            int count = npc != null && npc.Wanders ? WandererDailyItems : DailyShopItems;
            while (picked.Count < Math.Min(count, daily.Count)) picked.Add(daily[random.Next(daily.Count)]);
            return own.Where(e => e.Buy > 0 && (!e.Daily || picked.Contains(e))).ToList();
        }

        // What a person asks of a player the day: one of their requests that the player is friendly enough for, a
        // different one each day; null when they have none.
        public static RequestDefinition RequestFor(NpcData npcs, NpcDefinition npc, int hearts, int day)
        {
            var open = npcs?.Requests.Where(r => r.Npc == npc && !r.IsStory && r.Hearts <= hearts).ToList();
            if (open == null || open.Count == 0) return null;
            return open[(Math.Max(0, day) * 7 + npcs.IndexOf(npc) * 3) % open.Count];
        }

        public int Today => Calendar.Day(Clock);

        // Gives the world its people, each at their tile: one is put down near the spawn when the map has none.
        internal void SetNpcs(NpcData npcs)
        {
            Npcs = npcs;
            PlaceNpcs();
        }

        // After a world save is restored too: something may have been built where the stall stood.
        internal void PlaceNpcs()
        {
            if (Npcs == null) return;
            foreach (var npc in Npcs.Npcs)
            {
                // The wandering merchant goes from camp to camp (MoveWanderer).
                if (npc.Wanders || HasTile(npc.Tile)) continue;
                // Behind the counter of a free shop of their place (2026-11-11, WorldGenerator.CarveShops): the one
                // of the story's place they keep shop in, or for the others the village round the spawn.
                var home = npc.Place != null ? Places.FirstOrDefault(p => p.Definition.Id == npc.Place) : Places.FirstOrDefault(p => p.Definition.Distance == 0);
                var shop = ShopSpot(home);
                if (shop != null)
                {
                    SetTile(shop.Value.X, shop.Value.Y, npc.Tile);
                    continue;
                }
                // One who keeps shop in a place of the story stands there, or nowhere when the world has no such place.
                var spot = npc.Place != null ? PlaceSpot(Places.FirstOrDefault(p => p.Definition.Id == npc.Place)) : NpcSpot();
                if (spot != null) SetTile(spot.Value.X, spot.Value.Y, npc.Tile);
            }
        }

        // The first of the place's shop counters with nobody's stall on it and still the shop's floor round it.
        (int X, int Y)? ShopSpot(PlaceSite site)
        {
            if (site == null) return null;
            var people = PersonTiles;
            foreach (var (x, y) in site.Shops)
            {
                if (people.Contains(Map[x, y])) continue;
                if (Map[x, y] != Map[x, y - 1] || Map.IsSolid(x, y - 1)) continue;
                return (x, y);
            }
            return null;
        }

        // A tile of the place's own floor with its floor in front (below) of it, a ring or more out from the waypoint,
        // apart from its people of the story and from the other stalls: the nearest such to the waypoint, below it
        // first.
        (int X, int Y)? PlaceSpot(PlaceSite site)
        {
            if (site == null) return null;
            var floor = site.Definition.Floor;
            for (int r = 3; r < site.Radius; r++)
            {
                for (int dy = -r; dy <= r; dy++)
                {
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r || dx * dx + dy * dy > (site.Radius - 1) * (site.Radius - 1)) continue;
                        int x = site.X + dx, y = site.Y + dy;
                        if (!Map.InBounds(x, y - 2) || Map[x, y] != floor || Map[x, y - 1] != floor || Map[x, y + 1] != floor) continue;
                        var at = TileMap.Center(x, y);
                        if (site.People.Any(p => Vec2.Distance(p.At, at) < 2.5f)) continue;
                        // Nor where people walk by day (PlaceSite.Rounds).
                        if (site.Rounds.Values.Any(spots => spots.Any(s => Vec2.Distance(s, at) < 1.5f))) continue;
                        if (Npcs.Npcs.Any(n => NearestTile(at, n.Tile, 4) != null)) continue;
                        return (x, y);
                    }
                }
            }
            return null;
        }

        bool HasTile(TileType type)
        {
            for (int y = 0; y < Map.Height; y++)
            {
                for (int x = 0; x < Map.Width; x++)
                {
                    if (Map[x, y] == type) return true;
                }
            }
            return false;
        }

        // A floor tile a few steps from the spawn with floor in front (below) of it, never right beside the spawn.
        (int X, int Y)? NpcSpot()
        {
            int sx = TileMap.Cell(Spawn.X), sy = TileMap.Cell(Spawn.Y);
            for (int r = 3; r <= 12; r++)
            {
                for (int dy = r; dy >= -r; dy--)
                {
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                        int x = sx + dx, y = sy + dy;
                        if (!Map.InBounds(x, y - 1) || Map.IsEdge(x, y) || Map[x, y] != TileType.Floor || Map[x, y - 1] != TileType.Floor) continue;
                        // Apart from the other people's places, so each has their own.
                        if (Npcs.Npcs.Any(n => NearestTile(TileMap.Center(x, y), n.Tile, 4) != null)) continue;
                        return (x, y);
                    }
                }
            }
            return null;
        }

        // The person whose tile is nearest the position within reach, and where it is, or null.
        public (NpcDefinition Npc, int X, int Y)? NpcNear(Vec2 position)
        {
            if (Npcs == null) return null;
            (NpcDefinition, int, int)? best = null;
            float bestDistance = float.MaxValue;
            foreach (var npc in Npcs.Npcs)
            {
                var at = NearestTile(position, npc.Tile, StationReach);
                if (at == null) continue;
                float distance = Vec2.Distance(position, TileMap.Center(at.Value.X, at.Value.Y));
                if (distance >= bestDistance) continue;
                best = (npc, at.Value.X, at.Value.Y);
                bestDistance = distance;
            }
            return best;
        }

        public static Friendship FriendshipOf(Player player, NpcDefinition npc)
        {
            if (!player.Friendships.TryGetValue(npc.Id, out var friendship))
            {
                friendship = new Friendship();
                player.Friendships[npc.Id] = friendship;
            }
            return friendship;
        }

        // Puts back what a character save remembered, for the people this world has.
        public static void RestoreFriendships(Player player,
            IEnumerable<(string Npc, int Points, int TalkedDay, int GiftedDay, int RequestDay, int HeartGifts)> saved)
        {
            foreach (var (npc, points, talked, gifted, request, heartGifts) in saved)
            {
                player.Friendships[npc] = new Friendship
                {
                    Points = Math.Clamp(points, 0, MaxHearts * PointsPerHeart),
                    TalkedDay = talked,
                    GiftedDay = gifted,
                    RequestDay = request,
                    HeartGifts = heartGifts,
                };
            }
        }

        // The person within reach of a living player, and how well they know them.
        (Player Player, NpcDefinition Npc, Friendship Friendship)? AtMerchant(int playerId)
        {
            var player = FindPlayer(playerId);
            var near = player == null || player.IsDead ? null : NpcNear(player.Position);
            if (near == null) return null;
            return (player, near.Value.Npc, FriendshipOf(player, near.Value.Npc));
        }

        // Gives the material or consumable to the player.
        void Give(Player player, object thing, int count, Vec2 at = default)
        {
            if (thing is MaterialDefinition material) player.Inventory.AddMaterial(material, count);
            else if (thing is ItemBase itemBase)
            {
                // Gear from a story: rare at its level, into the bag, or at the person's feet when it is full.
                for (int i = 0; i < count && _lootGenerator != null; i++)
                {
                    var item = Register(_lootGenerator.RollItem(itemBase, itemBase.Level, Rarity.Rare, _random));
                    if (!player.Inventory.TryAdd(item)) DropItem(item, at);
                }
            }
            else player.Inventory.AddConsumable((ConsumableDefinition)thing, count);
        }

        // The next step of the person's story for this player (how many they have done, plus one), or null when the
        // story is over or they have none.
        public static RequestDefinition StoryStepFor(NpcData npcs, NpcDefinition npc, int done) =>
            npcs?.StoryOf(npc).FirstOrDefault(r => r.Step > done);

        // Brings the person in reach what the next step of their story asks: takes it, gives the rewards (gear
        // among them) and friendship, and moves the story on. False when the step is not open yet (too few hearts) or
        // the bag lacks something.
        public bool CompleteStory(int playerId)
        {
            var at = AtMerchant(playerId);
            if (at == null) return false;
            var (player, npc, friendship) = at.Value;
            player.StorySteps.TryGetValue(npc.Id, out int done);
            var step = StoryStepFor(Npcs, npc, done);
            if (step == null || friendship.Hearts < step.Hearts || step.Need.Any(n => CountOf(player, n.Thing) < n.Count)) return false;
            foreach (var (thing, count) in step.Need)
            {
                if (thing is MaterialDefinition material) player.Inventory.TakeKind(material, count);
                else for (int i = 0; i < count; i++) player.Inventory.TakeConsumable((ConsumableDefinition)thing);
            }
            var tile = NearestTile(player.Position, npc.Tile, StationReach) ?? (0, 0);
            var place = TileMap.Center(tile.X, tile.Y);
            foreach (var (thing, count) in step.Rewards) Give(player, thing, count, player.Position);
            player.StorySteps[npc.Id] = step.Step;
            friendship.Points = Math.Min(MaxHearts * PointsPerHeart, friendship.Points + step.Points);
            player.InventoryVersion++;
            _events.Add(new SimEvent(SimEventType.Npc, player.Id, amount: StoryDone, position: place));
            return true;
        }

        // Puts back the story steps a character save held (Docs/Npcs.md, 이야기).
        public static void RestoreStories(Player player, IEnumerable<(string Npc, int Step)> saved)
        {
            player.StorySteps.Clear();
            foreach (var (npc, step) in saved ?? Enumerable.Empty<(string, int)>()) if (step > 0) player.StorySteps[npc] = step;
        }

        static int CountOf(Player player, object thing) =>
            thing is MaterialDefinition material ? player.Inventory.CountOfKind(material) : player.Inventory.CountOf((ConsumableDefinition)thing);

        // Brings the person within reach what they asked for today: takes it, gives what they promised and friendship.
        // False when there is no request, it was done today, or the player has not got everything.
        public bool CompleteRequest(int playerId)
        {
            var at = AtMerchant(playerId);
            if (at == null) return false;
            var (player, npc, friendship) = at.Value;
            var request = RequestFor(Npcs, npc, friendship.Hearts, Today);
            if (request == null || friendship.RequestDay == Today || request.Need.Any(n => CountOf(player, n.Thing) < n.Count)) return false;
            foreach (var (thing, count) in request.Need)
            {
                if (thing is MaterialDefinition material) player.Inventory.TakeKind(material, count);
                else for (int i = 0; i < count; i++) player.Inventory.TakeConsumable((ConsumableDefinition)thing);
            }
            foreach (var (thing, count) in request.Rewards) Give(player, thing, count);
            friendship.RequestDay = Today;
            friendship.Points = Math.Min(MaxHearts * PointsPerHeart, friendship.Points + request.Points);
            player.InventoryVersion++;
            var tile = NearestTile(player.Position, npc.Tile, StationReach) ?? (0, 0);
            _events.Add(new SimEvent(SimEventType.Npc, player.Id, amount: RequestDone, position: TileMap.Center(tile.X, tile.Y)));
            return true;
        }

        // On talking: the first heart gift the player has reached and not had yet.
        void GiveHeartGift(Player player, NpcDefinition npc, Friendship friendship, Vec2 at)
        {
            foreach (var (hearts, thing, count) in npc.Gifts.OrderBy(g => g.Hearts))
            {
                if (hearts > friendship.Hearts || (friendship.HeartGifts & (1 << hearts)) != 0) continue;
                friendship.HeartGifts |= 1 << hearts;
                Give(player, thing, count);
                _events.Add(new SimEvent(SimEventType.Npc, player.Id, amount: HeartGift + hearts, position: at));
                return;
            }
        }

        // ---- The rules of a trade, in one place (Docs/UiRework.md 상점 끌어 놓기) ----
        // The host's Buy, Sell and SellItem refuse by these, and a client asks them first to say why a drag onto the bag
        // or the shop is refused (the same words), so the two cannot differ. Each gives null when the trade goes.

        // Why count of a row cannot be bought: not on sale today (onSale: in the person's shop today), not open at these
        // hearts, or too few coins for count of them at the day's price. The shop sells only stacks (materials and
        // consumables), which always find a slot (Inventory.Layout grows a row), so a full bag does not refuse.
        public static string WhyNotBuy(ShopEntry entry, bool onSale, int hearts, int coins, int count, int day)
        {
            if (entry == null || entry.Buy <= 0 || !onSale) return "오늘은 팔지 않는다";
            if (hearts < entry.Hearts) return $"호감 {entry.Hearts}에 열린다";
            int price = BuyPrice(entry, hearts, day) * Math.Clamp(count, 1, MaxTrade);
            if (coins < price) return $"금화가 모자란다 (금화 {price})";
            return null;
        }

        // The person's row that buys the thing (a silver or gold material by its kind), or null when they do not buy it.
        public static ShopEntry SellEntryOf(NpcData npcs, NpcDefinition npc, object thing)
        {
            if (npcs == null || npc == null || thing == null || thing is Item) return null;
            var kind = thing is MaterialDefinition m ? m.Kind : thing;
            return npcs.Shop.FirstOrDefault(e => e.Thing == kind && e.Sell > 0 && e.Npc == npc);
        }

        // Why the thing cannot be sold to the person: gear only to one who buys gear and only from the bag (have 1, worn
        // 0); a material or consumable only by its row (entry, SellEntryOf), while the player has some (have) and the
        // person still takes some today (left, World.SellLeft).
        public static string WhyNotSell(NpcDefinition npc, ShopEntry entry, object thing, int have, int left)
        {
            if (npc == null || thing == null) return "팔 것이 없다";
            if (thing is Item)
            {
                if (!npc.BuysGear) return "장비는 사지 않는다";
                return have > 0 ? null : "입은 장비는 벗어야 판다";
            }
            if (entry == null) return "이 사람은 사지 않는다";
            if (have <= 0) return "가방에 없다";
            if (left <= 0) return "오늘은 그만 산다";
            return null;
        }

        // Buys count of a row on sale today, for coins. False when it is not on sale, not open to them yet, or they
        // cannot pay.
        public bool Buy(int playerId, ShopEntry entry, int count)
        {
            var at = AtMerchant(playerId);
            var coin = CoinMaterial;
            if (at == null || coin == null) return false;
            var (player, _, friendship) = at.Value;
            bool onSale = entry != null && entry.Npc == at.Value.Npc && ShopFor(Npcs, Today, at.Value.Npc, ShopBiome(player, at.Value.Npc)).Contains(entry);
            if (WhyNotBuy(entry, onSale, friendship.Hearts, player.Inventory.CountOf(coin), count, Today) != null) return false;
            count = Math.Clamp(count, 1, MaxTrade);
            int price = BuyPrice(entry, friendship.Hearts, Today) * count;
            if (player.Inventory.CountOf(coin) < price) return false;
            player.Inventory.TakeMaterial(coin, price);
            if (entry.Material != null) player.Inventory.AddMaterial(entry.Material, count);
            else player.Inventory.AddConsumable(entry.Consumable, count);
            player.InventoryVersion++;
            return true;
        }

        // Sells up to count of a material or consumable the merchant buys, as many as they still take today. False when
        // they do not buy it, have had enough of it today, or the player has none.
        public bool Sell(int playerId, object thing, int count)
        {
            var at = AtMerchant(playerId);
            var coin = CoinMaterial;
            if (at == null || coin == null || thing is Item) return false;
            var (player, npc, friendship) = at.Value;
            var entry = SellEntryOf(Npcs, npc, thing);
            // A silver or gold one sells as itself, for more.
            var sold = thing as MaterialDefinition ?? entry?.Material;
            int have = entry == null ? 0 : entry.Material != null ? player.Inventory.CountOf(sold) : player.Inventory.CountOf(entry.Consumable);
            if (WhyNotSell(npc, entry, thing, have, SellLeft(entry)) != null) return false;
            count = Math.Min(Math.Min(Math.Clamp(count, 1, MaxTrade), have), SellLeft(entry));
            _soldToday[entry] = SoldToday(entry) + count;
            if (entry.Material != null) player.Inventory.TakeMaterial(sold, count);
            else
            {
                for (int i = 0; i < count; i++) player.Inventory.TakeConsumable(entry.Consumable);
            }
            player.Inventory.AddMaterial(coin, SellPrice(entry, friendship.Hearts, sold?.Quality ?? 0, Today) * LifePricePercent(player, entry) / 100 * count);
            player.InventoryVersion++;
            return true;
        }

        // Sells a piece of gear from the bag (not one being worn).
        public bool SellItem(int playerId, int itemId)
        {
            var at = AtMerchant(playerId);
            var coin = CoinMaterial;
            if (at == null || coin == null) return false;
            var (player, npc, friendship) = at.Value;
            var item = player.Inventory.Items.FirstOrDefault(i => i.Id == itemId);
            // Only gear in the bag sells: worn gear is not in Items (and an id worn or gone is refused alike).
            if (WhyNotSell(npc, null, item ?? (object)player.Equipment.Items.FirstOrDefault(i => i.Id == itemId), item != null ? 1 : 0, 0) != null) return false;
            player.Inventory.Remove(item);
            player.Inventory.AddMaterial(coin, ItemValue(item, friendship.Hearts));
            player.InventoryVersion++;
            return true;
        }

        // Talks to the person within reach, once a day. False when there is no one or they talked today.
        public bool Talk(int playerId)
        {
            var player = FindPlayer(playerId);
            var near = player == null || player.IsDead ? null : NpcNear(player.Position);
            if (near == null) return false;
            var friendship = FriendshipOf(player, near.Value.Npc);
            if (friendship.TalkedDay == Today) return false;
            friendship.TalkedDay = Today;
            friendship.Points = Math.Min(MaxHearts * PointsPerHeart, friendship.Points + Warmed(near.Value.Npc, TalkPoints));
            player.InventoryVersion++;
            _events.Add(new SimEvent(SimEventType.Npc, player.Id, amount: Talked, position: TileMap.Center(near.Value.X, near.Value.Y)));
            GiveHeartGift(player, near.Value.Npc, friendship, TileMap.Center(near.Value.X, near.Value.Y));
            return true;
        }

        // Gives one of a material or consumable to the person within reach, once a day. Returns how they took it
        // (World.Disliked to World.Loved), or -1 when it could not be given.
        public int Gift(int playerId, object thing)
        {
            var player = FindPlayer(playerId);
            var near = player == null || player.IsDead ? null : NpcNear(player.Position);
            if (near == null || thing == null) return -1;
            var npc = near.Value.Npc;
            var friendship = FriendshipOf(player, npc);
            if (friendship.GiftedDay == Today) return -1;
            switch (thing)
            {
                case MaterialDefinition material when player.Inventory.CountOf(material) > 0 && material.Id != Coin:
                    player.Inventory.TakeMaterial(material);
                    break;
                case ConsumableDefinition consumable when player.Inventory.CountOf(consumable) > 0:
                    player.Inventory.TakeConsumable(consumable);
                    break;
                default:
                    return -1;
            }
            // A silver or gold one pleases as its plain kind does, and a little more.
            var kind = thing is MaterialDefinition plain ? plain.Kind : thing;
            int quality = (thing as MaterialDefinition)?.Quality ?? 0;
            int reaction = npc.Loves.Contains(kind) ? Loved : npc.Likes.Contains(kind) ? Liked : npc.Dislikes.Contains(kind) ? Disliked : Neutral;
            friendship.GiftedDay = Today;
            friendship.Points = Math.Clamp(friendship.Points + Warmed(npc, GiftPoints[reaction] + (reaction > Disliked ? 10 * quality : 0)), 0, MaxHearts * PointsPerHeart);
            player.InventoryVersion++;
            _events.Add(new SimEvent(SimEventType.Npc, player.Id, amount: reaction, position: TileMap.Center(near.Value.X, near.Value.Y)));
            return reaction;
        }


        // ---- The wandering merchant (2026-11-22, Docs/WorldRework.md 볼거리 떠돌이 상인, Docs/Npcs.md, 묶음 3c) ----

        // The day the wandering merchant was last put at a camp, and where their stall stands.
        int _wandererDay = int.MinValue;
        (int X, int Y)? _wandererAt;

        // The biome a person's rows of a biome are sold in: where the wandering merchant stands; null for anyone else.
        Biome? ShopBiome(Player player, NpcDefinition npc) =>
            npc != null && npc.Wanders && NpcNear(player.Position) is (_, int x, int y) ? Biomes[x, y] : (Biome?)null;

        // The camp (index into the camps of the rooms) the wandering merchant stands by on a day, by the world's seed
        // and the day: the camps are shuffled once by the seed and halved, and an even day picks one of the first half,
        // an odd day one of the second, so it is never by the same camp two days running.
        public static int WandererCamp(ulong seed, int day, int camps)
        {
            if (camps <= 1) return camps - 1;
            var order = Enumerable.Range(0, camps).ToArray();
            var shuffle = new GameRandom(seed, stream: 54);
            for (int i = camps - 1; i > 0; i--)
            {
                int j = shuffle.Next(i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            int half = camps / 2;
            var pick = new GameRandom(seed + (ulong)Math.Max(0, day) * 7919UL, stream: 53);
            return (day & 1) == 0 ? order[pick.Next(half)] : order[half + pick.Next(camps - half)];
        }

        // Where the wandering merchant's stall stands now, or null (no camps, or no room by today's).
        public (int X, int Y)? WandererAt => _wandererAt;

        // Once a second: on a new day the wandering merchant goes to another camp.
        void UpdateWanderer()
        {
            if (Tick % TicksPerSecond == 0 && _wandererDay != Today) MoveWanderer();
        }

        // Takes the wandering merchant's stall from wherever it stood (by any camp, as a save may have left it) and sets
        // it on open floor by today's camp, below the fire.
        void MoveWanderer()
        {
            var npc = Npcs?.Npcs.FirstOrDefault(n => n.Wanders);
            if (npc == null || _camps.Count == 0) return;
            _wandererDay = Today;
            if (_wandererAt is (int ox, int oy) && Map[ox, oy] == npc.Tile) SetTile(ox, oy, TileType.Floor);
            foreach (var camp in _camps)
            {
                for (int y = camp.Y - 5; y <= camp.Y + 5; y++)
                    for (int x = camp.X - 5; x <= camp.X + 5; x++)
                        if (Map.InBounds(x, y) && Map[x, y] == npc.Tile) SetTile(x, y, TileType.Floor);
            }
            _wandererAt = null;
            int first = WandererCamp(_forageSeed, Today, _camps.Count);
            for (int i = 0; i < _camps.Count; i++)
            {
                var camp = _camps[(first + i) % _camps.Count];
                if (WorldGenerator.OpenSpot(Map, camp.X, camp.Y, 2, 4, up: false) is not (int x, int y)) continue;
                SetTile(x, y, npc.Tile);
                _wandererAt = (x, y);
                return;
            }
        }
    }
}
