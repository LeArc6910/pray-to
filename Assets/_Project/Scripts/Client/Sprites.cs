using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Game.Client
{
    // Turns the pixel art in Art/ into Unity sprites and tiles: 16 pixels to a world unit (one tile), point
    // filtered so pixels stay square. Sprites are made once and kept for the rest of the run. The cave tiles share
    // one atlas texture so the tilemap draws in few batches; each tile in it has a one-pixel border copied from its
    // edge so neighbouring tiles never bleed in.
    static class Sprites
    {
        public const int PixelsPerUnit = TileArt.Size;
        const int Cell = TileArt.Size + 2;

        static readonly Dictionary<string, Sprite> Made = new Dictionary<string, Sprite>();
        static Texture2D _atlas;
        static Tile[] _ground;
        static readonly Dictionary<TileType, Tile> Objects = new Dictionary<TileType, Tile>();
        static readonly TileType[] ObjectTypes =
        {
            TileType.Workbench, TileType.Furnace, TileType.Chest, TileType.Drill, TileType.Smelter, TileType.Conveyor, TileType.Torch,
            TileType.Splitter, TileType.Arm, TileType.Lamp, TileType.Bed, TileType.Sprinkler, TileType.Harvester,
            TileType.StoneFloor, TileType.BrickFloor, TileType.GlowFloor, TileType.Door, TileType.Table, TileType.Banner, TileType.Pot, TileType.Soil, TileType.FertileSoil,
            TileType.Filter, TileType.Generator, TileType.Lever, TileType.MushroomSoil, TileType.FrostSoil, TileType.AshSoil, TileType.VoidSoil,
            TileType.Anvil, TileType.RiftAltar, TileType.Assembler, TileType.PowerPole, TileType.FastConveyor, TileType.UndergroundBelt, TileType.MerchantStall, TileType.SmithStall, TileType.FisherHut, TileType.AlchemyTable, TileType.Keg, TileType.PreservesJar, TileType.Coop, TileType.CrabPot, TileType.WardStone, TileType.Turret, TileType.Barn,
            TileType.ArcFurnace, TileType.WaterWheel, TileType.SolarPanel, TileType.TeslaTower, TileType.Skylight, TileType.IronWall, TileType.Fold,
            TileType.Mortar, TileType.RepairPillar, TileType.MithrilTurret, TileType.VoidTurret, TileType.StardustTurret,
            TileType.RedCarpet, TileType.BlueCarpet, TileType.YellowCarpet, TileType.TapestryWall, TileType.ShieldWall, TileType.Scarecrow, TileType.Fence,
            TileType.LockedDoor, TileType.Road, TileType.Waypoint, TileType.Dock, TileType.Rail, TileType.Water, TileType.RoyalStall, TileType.DemonStall, TileType.OreStall, TileType.WandererStall,
            TileType.ArenaInlay, TileType.RuneFloor, TileType.Cobweb, TileType.Petals, TileType.Fissure, TileType.ArenaCarpet,
            TileType.CrackedWall, TileType.Grate, TileType.ObsidianWall, TileType.VoidWall, TileType.IceFloor, TileType.Quicksand,
            TileType.Trapdoor, TileType.OpenTrapdoor,
        };

        // A patch of ice or quicksand whose edges follow its neighbours (RoomTileArt.Patch), made the first time each
        // is seen: two floors, sixteen sets of sides, two layings.
        static readonly Dictionary<int, Tile> PatchTiles = new Dictionary<int, Tile>();

        public static TileBase Patch(TileType type, int mask, int laying)
        {
            int key = ((int)type << 5) | (laying & 1) << 4 | (mask & 15);
            if (PatchTiles.TryGetValue(key, out var tile) && tile != null) return tile;
            var texture = Texture(TileArt.Size, TileArt.Size);
            texture.SetPixels32(Pixels(RoomTileArt.Patch(type, mask, laying)));
            texture.Apply(false, true);
            tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = Sprite.Create(texture, new Rect(0, 0, TileArt.Size, TileArt.Size), new Vector2(0.5f, 0.5f), PixelsPerUnit, 0, SpriteMeshType.FullRect);
            tile.colliderType = Tile.ColliderType.None;
            PatchTiles[key] = tile;
            return tile;
        }

        // A sprite made from the drawing the first time its key is asked for. The pivot is in the sprite's own
        // terms, (0.5, 0) for the middle of its bottom edge.
        public static Sprite Get(string key, Func<PixelImage> draw, Vector2 pivot)
        {
            // Unity's null check: a sprite whose texture was destroyed is made again.
            if (Made.TryGetValue(key, out var sprite) && sprite != null) return sprite;
            var image = draw();
            var texture = Texture(image.Width, image.Height);
            texture.SetPixels32(Pixels(image));
            texture.Apply(false, true);
            sprite = Sprite.Create(texture, new Rect(0, 0, image.Width, image.Height), pivot, PixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = key;
            Made[key] = sprite;
            return sprite;
        }

        // A sprite cut down to what is drawn on a larger canvas, pivoted on a point of that canvas (the hero's feet on
        // HeroArt's, which leaves room all round for the weapon): the texture holds only the figure and what it holds.
        public static Sprite Anchored(string key, Func<PixelImage> draw, int anchorX, int anchorY)
        {
            if (Made.TryGetValue(key, out var sprite) && sprite != null) return sprite;
            var image = draw();
            int left = image.Width, right = -1, top = image.Height, bottom = -1;
            for (int y = 0; y < image.Height; y++)
            {
                for (int x = 0; x < image.Width; x++)
                {
                    if (!image.IsSet(x, y)) continue;
                    if (x < left) left = x;
                    if (x > right) right = x;
                    if (y < top) top = y;
                    if (y > bottom) bottom = y;
                }
            }
            if (right < 0) (left, right, top, bottom) = (anchorX, anchorX, anchorY - 1, anchorY - 1);
            int width = right - left + 1, height = bottom - top + 1;
            var cut = new PixelImage(width, height);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    cut[x, y] = image[left + x, top + y];
            var texture = Texture(width, height);
            texture.SetPixels32(Pixels(cut));
            texture.Apply(false, true);
            var pivot = new Vector2((anchorX - left) / (float)width, (top + height - anchorY) / (float)height);
            sprite = Sprite.Create(texture, new Rect(0, 0, width, height), pivot, PixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = key;
            Made[key] = sprite;
            return sprite;
        }

        public static Sprite Centered(string key, Func<PixelImage> draw) => Get(key, draw, new Vector2(0.5f, 0.5f));

        public static Sprite Standing(string key, Func<PixelImage> draw) => Get(key, draw, new Vector2(0.5f, 0));

        // Icons for loot, loads and the bag window, by what they are. These run every frame, so a known icon is
        // found without building its key.
        static readonly Dictionary<object, Sprite> Icons = new Dictionary<object, Sprite>();

        public static Sprite Icon(ItemBase item) => Known(item) ?? MakeIcon(item);

        // A piece of gear itself: an enchanted weapon in its element's faint light (Docs/ElementRework.md 4.4).
        public static Sprite Icon(Item item) => item.Enchant == SkillTag.None ? Icon(item.Base)
            : Enchanted.TryGetValue((item.Base, item.Enchant), out var sprite) && sprite != null ? sprite : MakeIcon(item.Base, item.Enchant);

        static readonly Dictionary<(ItemBase, SkillTag), Sprite> Enchanted = new Dictionary<(ItemBase, SkillTag), Sprite>();

        static Sprite MakeIcon(ItemBase item, SkillTag enchant) =>
            Enchanted[(item, enchant)] = Centered($"gear/{item.Id}/{enchant}", () => ItemArt.Enchanted(ItemArt.Gear(item), enchant));

        public static Sprite Icon(RuneDefinition rune) => Known(rune) ?? MakeIcon(rune);

        public static Sprite Icon(ConsumableDefinition consumable) => Known(consumable) ?? MakeIcon(consumable);

        public static Sprite Icon(MaterialDefinition material) => Known(material) ?? MakeIcon(material);

        public static Sprite Icon(SkillDefinition skill) => skill == null ? null : Known(skill) ?? MakeIcon(skill);

        // Kept apart from Icon, whose fast path would otherwise allocate the closures these need.
        static Sprite MakeIcon(ItemBase item) => Remember(item, Centered("gear/" + item.Id, () => ItemArt.Gear(item)));

        static Sprite MakeIcon(RuneDefinition rune) => Remember(rune, Centered("rune/" + rune.Id, () => ItemArt.Rune(rune)));

        static Sprite MakeIcon(ConsumableDefinition consumable) =>
            Remember(consumable, Centered("consumable/" + consumable.Id, () => ItemArt.Consumable(consumable)));

        static Sprite MakeIcon(MaterialDefinition material) =>
            Remember(material, Centered("material/" + material.Id, () => ItemArt.Material(material)));

        // The dodge roll's slot (SkillBar).
        public static Sprite RollIcon => Centered("skill/roll", SkillArt.Roll);

        // A weapon art's slot (SkillBar.DrawArt).
        public static Sprite ArtIcon(WeaponArtKind kind) => Centered("art/" + kind, () => SkillArt.WeaponArt(kind));

        static Sprite MakeIcon(SkillDefinition skill) => Remember(skill, Centered("skill/" + skill.Id, () => SkillArt.Icon(skill)));

        // A life skill's icon and a life passive's, on the skill's colour (the [생활] screen, SkillArt.Life).
        public static Sprite Icon(LifeSkillDefinition skill) => skill == null ? null : Known(skill) ?? MakeIcon(skill);

        public static Sprite Icon(LifePassiveDefinition passive) => passive == null ? null : Known(passive) ?? MakeIcon(passive);

        static Sprite MakeIcon(LifeSkillDefinition skill) => Remember(skill, Centered("life/" + skill.Id, () => SkillArt.Life(skill.Skill, skill.Id)));

        static Sprite MakeIcon(LifePassiveDefinition passive) =>
            Remember(passive, Centered("life/passive/" + passive.Id, () => SkillArt.Life(passive.Skill, passive.Id)));

        static Sprite Known(object definition) => Icons.TryGetValue(definition, out var sprite) && sprite != null ? sprite : null;

        static Sprite Remember(object definition, Sprite sprite) => Icons[definition] = sprite;

        // Draws a sprite as large as fits in a GUI area, centred, in white whatever GUI.color is.
        public static void DrawInGui(Rect area, Sprite sprite)
        {
            if (sprite == null) return;
            var texture = sprite.texture;
            var rect = sprite.textureRect;
            float scale = Mathf.Min(area.width / rect.width, area.height / rect.height);
            var size = new Vector2(rect.width * scale, rect.height * scale);
            var target = new Rect(area.center - size / 2, size);
            var uv = new Rect(rect.x / texture.width, rect.y / texture.height, rect.width / texture.width, rect.height / texture.height);
            var previous = GUI.color;
            GUI.color = new Color(1, 1, 1, previous.a);
            GUI.DrawTextureWithTexCoords(target, texture, uv);
            GUI.color = previous;
        }

        // The ground tile for an index from TileArt.GroundAt.
        // The rounded-corner layer over a ground tile (TileArt.CornerOverlay), made the first time each mix of corners
        // is seen. Sources are ground indexes per corner, -1 for none; null when no corner rounds.
        static readonly Dictionary<long, Tile> CornerTiles = new Dictionary<long, Tile>();

        public static TileBase Corners(int[] sources)
        {
            long key = 0;
            bool any = false;
            foreach (int source in sources)
            {
                key = key * (TileArt.GroundCount + 1) + source + 1;
                any |= source >= 0;
            }
            if (!any) return null;
            if (CornerTiles.TryGetValue(key, out var tile)) return tile;
            var texture = Texture(TileArt.Size, TileArt.Size);
            texture.SetPixels32(Pixels(TileArt.CornerOverlay(sources)));
            texture.Apply(false, true);
            tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = Sprite.Create(texture, new Rect(0, 0, TileArt.Size, TileArt.Size), new Vector2(0.5f, 0.5f), PixelsPerUnit, 0, SpriteMeshType.FullRect);
            tile.colliderType = Tile.ColliderType.None;
            CornerTiles[key] = tile;
            return tile;
        }

        // The waypoint's magic circle (WaypointArt), two tiles across, centred on its tile: WorldView's circles layer.
        static Tile _waypoint;

        public static TileBase Waypoint
        {
            get
            {
                if (_waypoint != null) return _waypoint;
                var image = WaypointArt.Circle;
                var texture = Texture(image.Width, image.Height);
                texture.SetPixels32(Pixels(image));
                texture.Apply(false, true);
                _waypoint = ScriptableObject.CreateInstance<Tile>();
                _waypoint.sprite = Sprite.Create(texture, new Rect(0, 0, image.Width, image.Height), new Vector2(0.5f, 0.5f), PixelsPerUnit, 0, SpriteMeshType.FullRect);
                _waypoint.colliderType = Tile.ColliderType.None;
                return _waypoint;
            }
        }

        public static TileBase Ground(int index)
        {
            BuildAtlas();
            return _ground[index];
        }

        // A door standing open (WorldView.SwingDoors): not a tile of its own in the world, only how a door looks.
        public static TileBase OpenDoor
        {
            get
            {
                BuildAtlas();
                return _openDoor;
            }
        }

        static Tile _openDoor;
        static Tile[] _roads;

        // The road tile for a variant from TileArt.RoadVariant (2026-11-11: its kerbs follow its neighbours).
        public static TileBase Road(int variant)
        {
            BuildAtlas();
            return _roads[System.Math.Clamp(variant, 0, TileArt.RoadVariants - 1)];
        }

        static Tile[] _rails;

        // The rail tile for its joined sides from RailArt.Mask (2026-11-25: the track follows its neighbours).
        public static TileBase Rail(int mask)
        {
            BuildAtlas();
            return _rails[mask & (RailArt.Variants - 1)];
        }

        static Tile[] _laid;
        static Tile[] _blocks;
        static Tile[] _townRoads, _townLaid;

        // A town's street and laid floor in its look (묶음 T5): the plain ones for the plain look.
        public static TileBase TownRoad(int variant, TownLook look)
        {
            if (look == TownLook.Plain) return Road(variant);
            BuildAtlas();
            return _townRoads[((int)look - 1) * TileArt.RoadVariants + System.Math.Clamp(variant, 0, TileArt.RoadVariants - 1)];
        }

        public static TileBase TownLaid(TileType type, int mask, TownLook look)
        {
            int index = FlatArt.TownLaidIndex(type);
            if (look == TownLook.Plain || index < 0) return Laid(type, mask);
            BuildAtlas();
            return _townLaid[(((int)look - 1) * FlatArt.TownLaid.Length + index) * FlatArt.Variants + (mask & (FlatArt.Variants - 1))];
        }

        // A laid floor, carpet, soil bed or dock plank for its joined sides (FlatArt.Mask, 2026-11-25: what lies on the
        // ground ends in an edge, not a square).
        public static TileBase Laid(TileType type, int mask)
        {
            BuildAtlas();
            return _laid[FlatArt.LaidIndex(type) * FlatArt.Variants + (mask & (FlatArt.Variants - 1))];
        }

        // A room's wall of obsidian or void stone for the sides that are rock (FlatArt.BlockMask).
        public static TileBase Block(TileType type, int mask)
        {
            BuildAtlas();
            return _blocks[FlatArt.BlockIndex(type) * FlatArt.Variants + (mask & (FlatArt.Variants - 1))];
        }

        static Tile[] _extras;

        // The faint bed under a belt (BeltArt.Bed), and a splitter's and a filter's housing with its shadow.
        public static TileBase BeltBed => Extra(0);

        public static TileBase Housing(TileType kind) => Extra(kind == TileType.Filter ? 2 : 1);

        static TileBase Extra(int index)
        {
            BuildAtlas();
            return _extras[index];
        }

        // The tile for a placed thing, or null for tiles that are only ground.
        public static TileBase Object(TileType type)
        {
            BuildAtlas();
            return Objects.TryGetValue(type, out var tile) ? tile : null;
        }

        static void BuildAtlas()
        {
            if (_atlas != null) return;
            // The ground, the placed things, the open door, the roads, the rails, and what is laid and the rooms' blocks last.
            int roads = TileArt.GroundCount + ObjectTypes.Length + 1;
            int rails = roads + TileArt.RoadVariants;
            int laid = rails + RailArt.Variants;
            int blocks = laid + FlatArt.Laid.Length * FlatArt.Variants;
            int extras = blocks + FlatArt.Blocks.Length * FlatArt.Variants;
            var extraImages = new[] { BeltArt.Bed, BeltArt.Housing(TileType.Splitter), BeltArt.Housing(TileType.Filter) };
            // The towns' streets and laid floors in the three looks besides the plain (묶음 T5).
            int townRoads = extras + extraImages.Length, townLooks = 3;
            int townLaid = townRoads + townLooks * TileArt.RoadVariants;
            int count = townLaid + townLooks * FlatArt.TownLaid.Length * FlatArt.Variants;
            int columns = Mathf.CeilToInt(Mathf.Sqrt(count));
            int size = Mathf.NextPowerOfTwo(columns * Cell);
            var atlas = new PixelImage(size, size);
            var images = new PixelImage[count];
            for (int i = 0; i < TileArt.GroundCount; i++) images[i] = TileArt.Ground(i);
            for (int i = 0; i < ObjectTypes.Length; i++) images[TileArt.GroundCount + i] = TileArt.Object(ObjectTypes[i]);
            images[roads - 1] = TileArt.OpenDoor;
            for (int i = 0; i < TileArt.RoadVariants; i++) images[roads + i] = TileArt.Road(i);
            for (int i = 0; i < RailArt.Variants; i++) images[rails + i] = RailArt.Rail(i);
            for (int i = 0; i < FlatArt.Laid.Length * FlatArt.Variants; i++) images[laid + i] = FlatArt.Tile(FlatArt.Laid[i / FlatArt.Variants], i % FlatArt.Variants);
            for (int i = 0; i < FlatArt.Blocks.Length * FlatArt.Variants; i++) images[blocks + i] = FlatArt.Block(FlatArt.Blocks[i / FlatArt.Variants], i % FlatArt.Variants);
            for (int i = 0; i < extraImages.Length; i++) images[extras + i] = extraImages[i];
            for (int i = 0; i < townLooks * TileArt.RoadVariants; i++)
                images[townRoads + i] = TileArt.TownRoad(i % TileArt.RoadVariants, (TownLook)(1 + i / TileArt.RoadVariants)) ?? TileArt.Road(i % TileArt.RoadVariants);
            for (int i = 0; i < townLooks * FlatArt.TownLaid.Length * FlatArt.Variants; i++)
            {
                int perLook = FlatArt.TownLaid.Length * FlatArt.Variants;
                images[townLaid + i] = FlatArt.TownTile(FlatArt.TownLaid[i % perLook / FlatArt.Variants], i % FlatArt.Variants, (TownLook)(1 + i / perLook));
            }
            for (int i = 0; i < count; i++) Extruded(atlas, images[i], i % columns * Cell, i / columns * Cell);

            _atlas = Texture(size, size);
            _atlas.SetPixels32(Pixels(atlas));
            _atlas.Apply(false, true);

            Tile MakeTile(int i)
            {
                // The atlas image has row 0 at the top and Unity counts from the bottom.
                int x = i % columns * Cell + 1;
                int y = size - (i / columns * Cell + 1) - TileArt.Size;
                var tile = ScriptableObject.CreateInstance<Tile>();
                tile.sprite = Sprite.Create(_atlas, new Rect(x, y, TileArt.Size, TileArt.Size), new Vector2(0.5f, 0.5f), PixelsPerUnit, 0, SpriteMeshType.FullRect);
                tile.colliderType = Tile.ColliderType.None;
                return tile;
            }

            _ground = new Tile[TileArt.GroundCount];
            for (int i = 0; i < TileArt.GroundCount; i++) _ground[i] = MakeTile(i);
            for (int i = 0; i < ObjectTypes.Length; i++) Objects[ObjectTypes[i]] = MakeTile(TileArt.GroundCount + i);
            _openDoor = MakeTile(roads - 1);
            _roads = new Tile[TileArt.RoadVariants];
            for (int i = 0; i < TileArt.RoadVariants; i++) _roads[i] = MakeTile(roads + i);
            _rails = new Tile[RailArt.Variants];
            for (int i = 0; i < RailArt.Variants; i++) _rails[i] = MakeTile(rails + i);
            _laid = new Tile[FlatArt.Laid.Length * FlatArt.Variants];
            for (int i = 0; i < _laid.Length; i++) _laid[i] = MakeTile(laid + i);
            _extras = new Tile[extraImages.Length];
            for (int i = 0; i < _extras.Length; i++) _extras[i] = MakeTile(extras + i);
            _blocks = new Tile[FlatArt.Blocks.Length * FlatArt.Variants];
            for (int i = 0; i < _blocks.Length; i++) _blocks[i] = MakeTile(blocks + i);
            _townRoads = new Tile[townLooks * TileArt.RoadVariants];
            for (int i = 0; i < _townRoads.Length; i++) _townRoads[i] = MakeTile(townRoads + i);
            _townLaid = new Tile[townLooks * FlatArt.TownLaid.Length * FlatArt.Variants];
            for (int i = 0; i < _townLaid.Length; i++) _townLaid[i] = MakeTile(townLaid + i);
        }

        // Draws the image into the atlas with its edge pixels repeated one pixel outward.
        static void Extruded(PixelImage atlas, PixelImage image, int left, int top)
        {
            for (int y = -1; y <= image.Height; y++)
            {
                for (int x = -1; x <= image.Width; x++)
                {
                    atlas[left + 1 + x, top + 1 + y] = image[Mathf.Clamp(x, 0, image.Width - 1), Mathf.Clamp(y, 0, image.Height - 1)];
                }
            }
        }

        // A texture of the drawing alone, for the GUI.
        public static Texture2D TextureOf(PixelImage image)
        {
            var texture = Texture(image.Width, image.Height);
            texture.SetPixels32(Pixels(image));
            texture.Apply(false, true);
            return texture;
        }

        // A picture drawn over and over into one texture (a boss too big to keep in frames): the texture, and the sprite
        // of the whole of it about its middle. Whoever asks for them destroys them.
        internal static Texture2D Page(int width, int height) => Texture(width, height);

        internal static Sprite OfPage(Texture2D page) =>
            Sprite.Create(page, new Rect(0, 0, page.width, page.height), new Vector2(0.5f, 0.5f), PixelsPerUnit, 0, SpriteMeshType.FullRect);

        static Texture2D Texture(int width, int height) => new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
        };

        // Unity's rows run bottom to top.
        internal static Color32[] Pixels(PixelImage image)
        {
            var pixels = new Color32[image.Width * image.Height];
            for (int y = 0; y < image.Height; y++)
            {
                int row = (image.Height - 1 - y) * image.Width;
                for (int x = 0; x < image.Width; x++)
                {
                    var p = image[x, y];
                    pixels[row + x] = new Color32(p.R, p.G, p.B, p.A);
                }
            }
            return pixels;
        }

        // The hex form of a colour, for sprite keys.
        public static string Key(Rgba color) => $"{color.R:X2}{color.G:X2}{color.B:X2}";

        public static Rgba ToRgba(Color color) => new Rgba(
            Mathf.RoundToInt(color.r * 255), Mathf.RoundToInt(color.g * 255), Mathf.RoundToInt(color.b * 255), Mathf.RoundToInt(color.a * 255));
    }
}
