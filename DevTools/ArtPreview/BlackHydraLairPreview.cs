using System;
using System.IO;
using Game.Client;
using Game.Core;

namespace Game.Client
{
    // --only black_hydra lair: the black lake's bed as WorldView.BlackHydra.Lair.cs lays it (out/anim/black_hydra/lair_*.png).
    static partial class Program
    {
        static int HydraLair(WorldLights lights, MonsterData monsters, string folder)
        {
            string bossFolder = FindFolder(Path.Combine("Assets", "_Project", "Data", "Bosses"));
            var bosses = BossSheet.Parse(File.ReadAllText(Path.Combine(bossFolder, BossSheet.BossesFile)), File.ReadAllText(Path.Combine(bossFolder, BossSheet.AttacksFile)), monsters, File.ReadAllText(Path.Combine(bossFolder, BossBeatSheet.BeatsFile)));
            // The arenas' sheet gives each boss its arena: without it the lair is laid as any small room.
            ArenaSheet.Parse(File.ReadAllText(Path.Combine(bossFolder, ArenaSheet.File)), bosses);
            var map = new TileMap(160, 24, TileType.Wall);
            map.AddPocket(DungeonPocket.Rows);
            var (_, shape) = LairGenerator.Lay(map, 0, 7, bosses.Find("black_hydra"));
            int cx = TileMap.Cell(shape.Middle.X), cy = TileMap.Cell(shape.Middle.Y);
            const int half = 21;
            Directory.CreateDirectory(folder);
            PixelImage bed = BlackHydraArt.Lakebed(), water = BlackHydraArt.LakeWater();
            Save(bed, Path.Combine(folder, "lair_bed.png"), 1);
            foreach (var (name, clear, lit) in new[] { ("fight", 0f, true), ("fight_unlit", 0f, false), ("clear", 1f, true), ("clear_unlit", 1f, false) })
            {
                var scene = new Scene(map, cx - half, cy - half, 2 * half + 1, 2 * half + 1, p => shape.Holds(p, 1)) { Arena = ArenaKind.Lakebed };
                scene.Flat(shape.Middle.X, shape.Middle.Y, bed);
                scene.Flat(shape.Middle.X, shape.Middle.Y, clear > 0 ? Stained(water, 0.52f, 0.95f, 0.93f, 0.72f) : Stained(water, 0.13f, 0.25f, 0.28f, 1));
                for (int i = 0; i < BlackHydraArt.Pools.Length * 3; i++)
                {
                    if (i % 3 != 0 && clear == 0) continue;
                    var pool = BlackHydraArt.Pools[i / 3];
                    scene.Flat(shape.Middle.X + pool.X + (i % 3 - 1) * 0.42f * pool.Wide, shape.Middle.Y + pool.Y, Stained(BlackHydraArt.LakeGlint(i % 4), 1, 1, 1, clear > 0 ? 0.95f : 0.34f));
                }
                for (int i = 0; i < 26; i++)
                {
                    float round = 15.9f + 0.85f * PixelNoise.Value(i, 2, 981), way = i * MathF.PI * 2 / 26 + 0.2f * PixelNoise.Value(i, 3, 981);
                    int turn = (int)MathF.Round(way / (MathF.PI * 2) * BlackHydraArt.FoamTurns) % BlackHydraArt.FoamTurns;
                    scene.Flat(shape.Middle.X + MathF.Cos(way) * round, shape.Middle.Y + MathF.Sin(way) * round, Stained(BlackHydraArt.LakeFoam(turn, i % 3), 1, 1, 1, clear > 0 ? 0.75f : 0.3f));
                }
                if (lit) scene.Lit(lights, WorldLights.ArenaAmbient(new[] { shape }));
                scene.Body(shape.Middle.X, shape.Middle.Y, 1.2f, BlackHydraArt.Draw(HydraPose.Stand(), 0, HydraLook.Whole));
                scene.Player(shape.Middle.X, shape.Middle.Y - 7, HeroStanding(Look.Up, HeroMove.Stand, 0, "#3F7FD8"));
                Save(scene.Image, Path.Combine(folder, "lair_" + name + ".png"), 2);
            }
            // Its loot, beside the dragon's (lair_loot.png), on the bag's dark and on a pale ground.
            var loot = LoadLoot();
            var icons = new System.Collections.Generic.List<PixelImage>();
            foreach (string owner in new[] { "black_hydra", "red_dragon" })
            {
                foreach (var item in loot.Bases) if (item.Legendary == owner || owner == "black_hydra" && item.Id == "spring_eye") icons.Add(ItemArt.Gear(item));
                foreach (var material in loot.Materials) if (material.Id == (owner == "black_hydra" ? "hydra_scale" : "dragon_scale")) icons.Add(ItemArt.Material(material));
            }
            var sheet = new PixelImage(icons.Count * 20, 40);
            sheet.Fill(0, 0, sheet.Width, 20, Rgba.Hex("#1C1A22"));
            sheet.Fill(0, 20, sheet.Width, 20, Rgba.Hex("#8A8478"));
            for (int i = 0; i < icons.Count; i++)
                for (int row = 0; row < 2; row++) sheet.Draw(icons[i], i * 20 + 10 - icons[i].Width / 2, row * 20 + 10 - icons[i].Height / 2);
            Save(sheet, Path.Combine(folder, "lair_loot.png"), 6);
            return 0;
        }

        // A picture under a sprite renderer's colour.
        static PixelImage Stained(PixelImage image, float r, float g, float b, float a)
        {
            var made = new PixelImage(image.Width, image.Height);
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    var c = image[x, y];
                    if (c.A > 0) made[x, y] = new Rgba((int)(c.R * r), (int)(c.G * g), (int)(c.B * b), (int)(c.A * a));
                }
            return made;
        }
    }
}
