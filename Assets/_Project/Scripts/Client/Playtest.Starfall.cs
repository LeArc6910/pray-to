using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Client
{
    // Where the stars fell (2026-12-01, Docs/LevelCap60.md LC2, Docs/Playtest.md starfall): the scene "starfall" (the stars
    // fall now, as when the void lord is down) and the "starfall" JSON. "goto starfall [n]" takes the player into a site.
    // The great star (LC7) likewise: the scene "greatstar" (as when Kyle is down), "goto greatstar [n]", and the JSON's
    // great* fields; its monsters and packs come in the same lists.
    static partial class Playtest
    {
        // The scenes of LC2 and LC7; false for a name of another.
        static bool StarfallScene(GameRoot root, string scene)
        {
            switch (scene)
            {
                case "starfall":
                    root.HostWorld.FallStars();
                    return true;
                case "greatstar":
                    root.HostWorld.FallGreatStar();
                    return true;
            }
            return false;
        }

        static RawJson StarSites(IEnumerable<RoomNode> rooms, Player player)
        {
            var sites = new Json('[');
            foreach (var room in rooms)
                sites.Item(new RawJson(new Json('{').Field("biome", room.Biome.ToString()).Field("x", room.Center.X).Field("y", room.Center.Y)
                    .Field("radius", room.Radius).Field("distance", Vec2.Distance(room.Center, player.Position)).Close('}')));
            return sites.Raw(']');
        }

        // A star's ore at the site nearest the player, out as far as its shards reach (World.StarfallSearch).
        static int StarVeins(World world, IEnumerable<RoomNode> rooms, Player player, TileType ore)
        {
            int veins = 0;
            var nearest = rooms.OrderBy(r => Vec2.Distance(r.Center, player.Position)).FirstOrDefault();
            if (nearest == null) return 0;
            int reach = nearest.Radius + World.StarfallSearch;
            for (int y = nearest.Y - reach; y <= nearest.Y + reach; y++)
                for (int x = nearest.X - reach; x <= nearest.X + reach; x++)
                    if (world.Map.InBounds(x, y) && world.Map[x, y] == ore) veins++;
            return veins;
        }

        // The sites, the veins and the star monsters about the player (LC2, LC7).
        static string StarfallJson(GameRoot root)
        {
            var world = root.HostWorld;
            var player = root.HostPlayer;
            var monsters = new Json('[');
            foreach (var monster in world.Enemies.Where(e => !e.IsDead && Vec2.Distance(e.Position, player.Position) < 24).OrderBy(e => Vec2.Distance(e.Position, player.Position)))
            {
                var drawn = root.MonsterDrawn(monster.Id);
                monsters.Item(new RawJson(new Json('{').Field("kind", monster.Definition.Id).Field("band", monster.Band)
                    .Field("elite", monster.Elite.ToString()).Field("health", monster.Health).Field("maxHealth", monster.MaxHealth)
                    .Field("distance", Vec2.Distance(monster.Position, player.Position)).Field("drawn", drawn != null).Close('}')));
            }
            var packs = new Json('[');
            foreach (var pack in world.Packs.Where(p => p.Roster.Count > 0 && (world.IsStarfallRoom(p.Room) || world.GreatStarRooms.Contains(p.Room)) && Vec2.Distance(p.Room.Center, player.Position) < 24))
                packs.Item(new RawJson(new Json('{').Field("id", pack.Definition.Id).Field("place", pack.Definition.Place ?? "")
                    .Field("slot", pack.Slot).Field("elite", pack.Elite.ToString()).Close('}')));
            return new Json('{').Field("fallen", world.StarsFallen).Field("inSite", world.InStarfall(player.Position))
                .Field("progress", world.ProgressLevel).Field("biome", world.Biomes.At(player.Position).ToString())
                .Field("veins", StarVeins(world, world.StarfallRooms, player, TileType.StardustOre)).Field("bannersShown", root.StarfallsShown)
                .Field("greatFallen", world.GreatStarFallen).Field("inGreat", world.InGreatStar(player.Position))
                .Field("greatVeins", StarVeins(world, world.GreatStarRooms, player, TileType.OrichalcumOre)).Field("greatBanners", root.GreatStarsShown)
                .Field("sites", StarSites(world.StarfallRooms, player)).Field("greatSites", StarSites(world.GreatStarRooms, player)).Field("packs", packs.Raw(']')).Field("monsters", monsters.Raw(']'))
                .Close('}');
        }
    }
}
