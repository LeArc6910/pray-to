using System.Linq;
using Game.Core;

namespace Game.Client
{
    // Where the stars fell (2026-12-01, Docs/LevelCap60.md LC2, Docs/Playtest.md starfall): the scene "starfall" (the stars
    // fall now, as when the void lord is down) and the "starfall" JSON. "goto starfall [n]" takes the player into a site.
    static partial class Playtest
    {
        // The scenes of LC2; false for a name of another.
        static bool StarfallScene(GameRoot root, string scene)
        {
            switch (scene)
            {
                case "starfall":
                    root.HostWorld.FallStars();
                    return true;
            }
            return false;
        }

        // The sites, the stardust veins and the star monsters about the player (LC2).
        static string StarfallJson(GameRoot root)
        {
            var world = root.HostWorld;
            var player = root.HostPlayer;
            var sites = new Json('[');
            foreach (var room in world.StarfallRooms)
                sites.Item(new RawJson(new Json('{').Field("biome", room.Biome.ToString()).Field("x", room.Center.X).Field("y", room.Center.Y)
                    .Field("radius", room.Radius).Field("distance", Vec2.Distance(room.Center, player.Position)).Close('}')));
            var monsters = new Json('[');
            foreach (var monster in world.Enemies.Where(e => !e.IsDead && Vec2.Distance(e.Position, player.Position) < 24).OrderBy(e => Vec2.Distance(e.Position, player.Position)))
            {
                var drawn = root.MonsterDrawn(monster.Id);
                monsters.Item(new RawJson(new Json('{').Field("kind", monster.Definition.Id).Field("band", monster.Band)
                    .Field("elite", monster.Elite.ToString()).Field("health", monster.Health).Field("maxHealth", monster.MaxHealth)
                    .Field("distance", Vec2.Distance(monster.Position, player.Position)).Field("drawn", drawn != null).Close('}')));
            }
            // The stardust of the site nearest the player, out as far as a star's shards reach (World.StarfallSearch).
            int veins = 0;
            var nearest = world.StarfallRooms.OrderBy(r => Vec2.Distance(r.Center, player.Position)).FirstOrDefault();
            if (nearest != null)
            {
                int reach = nearest.Radius + World.StarfallSearch;
                for (int y = nearest.Y - reach; y <= nearest.Y + reach; y++)
                    for (int x = nearest.X - reach; x <= nearest.X + reach; x++)
                        if (world.Map.InBounds(x, y) && world.Map[x, y] == TileType.StardustOre) veins++;
            }
            var packs = new Json('[');
            foreach (var pack in world.Packs.Where(p => p.Roster.Count > 0 && world.IsStarfallRoom(p.Room) && Vec2.Distance(p.Room.Center, player.Position) < 24))
                packs.Item(new RawJson(new Json('{').Field("id", pack.Definition.Id).Field("place", pack.Definition.Place ?? "")
                    .Field("slot", pack.Slot).Field("elite", pack.Elite.ToString()).Close('}')));
            return new Json('{').Field("fallen", world.StarsFallen).Field("inSite", world.InStarfall(player.Position))
                .Field("progress", world.ProgressLevel).Field("biome", world.Biomes.At(player.Position).ToString())
                .Field("veins", veins).Field("bannersShown", root.StarfallsShown)
                .Field("sites", sites.Raw(']')).Field("packs", packs.Raw(']')).Field("monsters", monsters.Raw(']'))
                .Close('}');
        }
    }
}
