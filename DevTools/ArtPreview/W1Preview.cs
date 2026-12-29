using System.IO;
using Game.Core;

namespace Game.Client
{
    // --only w1 (2026-12-02, Docs/ClassW1/README.md "그림·소리"): the W1 growth's small pictures on one sheet over the
    // floor: the thrown shield turning, at the right the knight with the shield of their slot in its metal (three looks and a strike), the
    // afraid mark's and the slowed mark's frames over a slime, the ice giant's two steps beside the frost spirit, the
    // legion's icon at one and three times, and the trap and the two springs. out/w1/sheet.png.
    static class W1Preview
    {
        const int Scale = 5;

        public static bool Write(string folder, PixelImage floor, SkillDefinition legion, LootData loot)
        {
            Directory.CreateDirectory(folder);
            var sheet = new PixelImage(384, 226);
            for (int ty = 0; ty < sheet.Height; ty++)
                for (int tx = 0; tx < sheet.Width; tx++)
                    sheet[tx, ty] = floor[tx % floor.Width, ty % floor.Height];

            void Put(PixelImage image, int x, int top)
            {
                for (int iy = 0; iy < image.Height; iy++)
                    for (int ix = 0; ix < image.Width; ix++)
                        if (image[ix, iy].A > 0 && sheet.Inside(x + ix, top + iy)) sheet.Blend(x + ix, top + iy, image[ix, iy]);
            }

            // The shield in flight at four quarter turns, and the boomerang it used to borrow.
            var disc = ItemArt.ShieldShot;
            for (int turn = 0; turn < 4; turn++)
            {
                Put(disc, 4 + turn * 16, 4);
                disc = Turned(disc);
            }
            Put(ItemArt.BoomerangShot, 76, 4);

            // The knight with each metal's sword and shield (the shield's own slot, Docs/Weapons.md 방패 칸), standing the
            // three ways and striking; under them the class's plain steel, and a bare hand with a shield.
            var tunic = Rgba.Hex("#3F7FD8");
            void Hero(HeroGear gear, Look look, HeroMove move, int frame, int x, int top) => Put(HeroArt.Figure(HeroArt.Draw(look, move, frame, new HeroGear(gear, "warrior"), tunic)), x, top);
            ItemBase Of(string id) => loot.FindBase(id);
            var shown = new[] { ItemArt.Held(Of("copper_sword"), Of("copper_shield")), ItemArt.Held(Of("mithril_sword"), Of("mithril_shield")), ItemArt.Held(Of("orichalcum_sword"), Of("orichalcum_shield")),
                ItemArt.Held(Of("iron_sword")), ItemArt.Held(null, Of("void_shield")) };
            for (int i = 0; i < shown.Length; i++)
            {
                int left = 200 + i * 36;
                Hero(shown[i], Look.Down, HeroMove.Stand, 0, left, 4);
                Hero(shown[i], Look.Side, HeroMove.Stand, 0, left, 40);
                Hero(shown[i], Look.Up, HeroMove.Stand, 0, left, 76);
                Hero(shown[i], Look.Side, HeroMove.Attack1, HeroArt.StrikeFrame(HeroMove.Attack1, shown[i].Kind), left, 112);
                Put(GrowthArt.Hero(shown[i], tunic), left, 152);
            }

            // The afraid mark over a slime and the slowed mark, frame by frame.
            var slime = CreatureArt.Monster("slime", Rgba.Hex("#6CC860"), 0);
            for (int f = 0; f < EffectArt.FearFrames; f++)
            {
                Put(slime, 4 + f * 20, 78);
                Put(EffectArt.FearMark(f), 4 + f * 20 + (slime.Width - 11) / 2, 66);
            }
            for (int f = 0; f < EffectArt.SlowFrames; f++) Put(EffectArt.SlowMark(f), 92 + f * 12, 70);

            // The ice giant's two steps beside the frost spirit it used to borrow.
            var ice = Rgba.Hex("#8CD8FF");
            Put(CreatureArt.Minion(CreatureArt.IceGiantId, ice, 0), 4, 100);
            Put(CreatureArt.Minion(CreatureArt.IceGiantId, ice, 1), 26, 100);
            Put(CreatureArt.Minion("frost_spirit", ice, 0), 50, 109);
            Put(slime, 66, 108);

            // The legion's icon.
            if (legion != null)
            {
                var icon = SkillArt.Icon(legion);
                Put(icon, 100, 100);
                Put(icon.Times(3), 122, 96);
            }

            // The marks laid on the ground: the ranger's trap, a summoner's spring and a priest's, two frames each.
            for (int f = 0; f < 2; f++) Put(GroundArt.Snare(f * 2), 4 + f * 26, 152);
            for (int f = 0; f < 2; f++) Put(GroundArt.Spring(f * 2, false), 60 + f * 36, 150);
            for (int f = 0; f < 2; f++) Put(GroundArt.Spring(f * 2, true), 60 + f * 36, 188);
            Put(slime, 30, 180);

            Png.Save(SkillFxPreview.Scaled(sheet, Scale), Path.Combine(folder, "sheet.png"));
            System.Console.WriteLine($"w1: {Path.Combine(folder, "sheet.png")}");
            return true;
        }

        static PixelImage Turned(PixelImage image)
        {
            var turned = new PixelImage(image.Height, image.Width);
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                    turned[image.Height - 1 - y, x] = image[x, y];
            return turned;
        }
    }
}
