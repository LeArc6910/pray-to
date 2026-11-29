using System.IO;
using System.Linq;
using Game.Core;

namespace Game.Client
{
    // The towns' buildings in each biome's look (out/townlooks/, --only townlooks, Docs/TownLayout.md 묶음 T5): looks.png
    // has a row for each look (plain, frost, desert, ember), a column for each building, on the floor of a biome of that
    // look, by day; a drawing not made yet shows the plain one, marked by a red dot. night.png is the same by night.
    static class TownLooksPreview
    {
        static readonly Rgba Ground = Rgba.Hex("#0A0A0F"), Missing = Rgba.Hex("#E04040");
        static readonly TileType[] Buildings = { TileType.Inn, TileType.Smithy, TileType.Shop, TileType.Temple, TileType.Barracks, TileType.Stable, TileType.MarketStall, TileType.Palace };
        static readonly (TownLook Look, Biome Biome)[] Looks = { (TownLook.Plain, Biome.Cave), (TownLook.Frost, Biome.Ice), (TownLook.Desert, Biome.Sand), (TownLook.Ember, Biome.Lava) };

        public static bool Write(string output)
        {
            string folder = Directory.CreateDirectory(Path.Combine(output, "townlooks")).FullName;
            foreach (bool lit in new[] { false, true })
            {
                int cellW = Buildings.Max(b => PropArt.Prop(b).Width) + 8, cellH = Buildings.Max(b => PropArt.Prop(b).Height) + 8;
                var sheet = new PixelImage(cellW * Buildings.Length, cellH * Looks.Length);
                sheet.Fill(0, 0, sheet.Width, sheet.Height, Ground);
                for (int row = 0; row < Looks.Length; row++)
                {
                    var (look, biome) = Looks[row];
                    var floor = TileArt.Ground(TileArt.Index(GroundKind.Floor, 0, 0));
                    for (int col = 0; col < Buildings.Length; col++)
                    {
                        var type = Buildings[col];
                        int x = col * cellW, y = row * cellH;
                        for (int fy = y + cellH - 24; fy < y + cellH; fy += floor.Height)
                            for (int fx = x; fx < x + cellW; fx += floor.Width) sheet.Draw(floor, fx, fy);
                        var picture = StandArt.Picture(type, StandArt.Kind.Prop, look == TownLook.Plain ? 0 : (int)look, lit);
                        sheet.Draw(picture, x + (cellW - picture.Width) / 2, y + cellH - 4 - picture.Height);
                        if (look != TownLook.Plain && PropArt.TownBuildingLook(type, look) == null) sheet.Fill(x + 2, y + 2, 4, 4, Missing);
                    }
                }
                Png.Save(sheet.Times(2), Path.Combine(folder, lit ? "night.png" : "looks.png"));
            }
            File.WriteAllText(Path.Combine(folder, "order.txt"), "줄: 기본(흙 동굴·버섯 숲·수정·호수), 얼음, 모래, 용암(용암·심연). 칸: 여관, 대장간, 상점, 신전, 병영, 마구간, 노점, 왕궁. 빨간 점: 그 모습이 아직 없어 기본 그림\n");
            return true;
        }
    }
}
