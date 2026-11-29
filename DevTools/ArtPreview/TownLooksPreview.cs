using System.IO;
using System.Linq;
using Game.Core;

namespace Game.Client
{
    // The towns' buildings in each biome's look (out/townlooks/, --only townlooks, Docs/TownLayout.md 묶음 T5): looks.png
    // has a row for each look (plain, frost, desert, ember), a column for each building, on the floor of a biome of that
    // look, by day; a drawing not made yet shows the plain one, marked by a red dot. night.png is the same by night;
    // walls.png each look's tower, castle wall and palisade; floors.png each look's paving, pier and street.
    static class TownLooksPreview
    {
        static readonly Rgba Ground = Rgba.Hex("#0A0A0F"), Missing = Rgba.Hex("#E04040");
        static readonly TileType[] Buildings = { TileType.Inn, TileType.Smithy, TileType.Shop, TileType.Temple, TileType.Barracks, TileType.Stable, TileType.MarketStall, TileType.MinerHut, TileType.Palace };
        static readonly (TownLook Look, Biome Biome)[] Looks = { (TownLook.Plain, Biome.Cave), (TownLook.Frost, Biome.Ice), (TownLook.Desert, Biome.Sand), (TownLook.Ember, Biome.Lava) };

        static PixelImage Plain(TileType type) => type == TileType.MinerHut ? PropArt.Landmark(type) : PropArt.Prop(type);

        public static bool Write(string output)
        {
            string folder = Directory.CreateDirectory(Path.Combine(output, "townlooks")).FullName;
            foreach (bool lit in new[] { false, true })
            {
                int cellW = Buildings.Max(b => Plain(b).Width) + 8, cellH = Buildings.Max(b => Plain(b).Height) + 8;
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
                        // A town's miner's hut takes 1 + its look (the plain row: the lived-in one).
                        int shape = type == TileType.MinerHut ? 1 + (int)look : look == TownLook.Plain ? 0 : (int)look;
                        var picture = StandArt.Picture(type, StandArt.Kind.Prop, shape, lit);
                        sheet.Draw(picture, x + (cellW - picture.Width) / 2, y + cellH - 4 - picture.Height);
                        bool drawn = type == TileType.MinerHut ? PropArt.TownMinerHut(look) != null : look == TownLook.Plain || PropArt.TownBuildingLook(type, look) != null;
                        if (!drawn) sheet.Fill(x + 2, y + 2, 4, 4, Missing);
                    }
                }
                Png.Save(sheet.Times(2), Path.Combine(folder, lit ? "night.png" : "looks.png"));
                // walls.png: each look's tower, castle wall and palisade (a run across with a turn up at its end).
                if (!lit)
                {
                    int tile = StandArt.Pixels, wallW = tile * 18, wallH = 64;
                    var walls = new PixelImage(wallW, wallH * Looks.Length);
                    walls.Fill(0, 0, walls.Width, walls.Height, Ground);
                    for (int row = 0; row < Looks.Length; row++)
                    {
                        var (look, _) = Looks[row];
                        int baseY = row * wallH + wallH - 6, l = look == TownLook.Plain ? 0 : (int)look;
                        var tower = StandArt.Picture(TileType.Tower, StandArt.Kind.Prop, l, false);
                        walls.Draw(tower, 2, baseY - tower.Height);
                        bool missing = false;
                        foreach (var (type, x0) in new[] { (TileType.CastleWall, 3 * tile), (TileType.TimberWall, 10 * tile) })
                        {
                            int[] sides = { 2, 10, 10, 10, 9, };
                            for (int k = 0; k < sides.Length; k++)
                            {
                                var piece = StandArt.Picture(type, StandArt.Kind.Joined, sides[k] | l << 4, false);
                                walls.Draw(piece, x0 + k * tile + (tile - piece.Width) / 2, baseY - piece.Height);
                            }
                            var up = StandArt.Picture(type, StandArt.Kind.Joined, 4 | l << 4, false);
                            walls.Draw(up, x0 + 4 * tile + (tile - up.Width) / 2, baseY - tile - up.Height);
                            if (look != TownLook.Plain && PropArt.TownWallLook(type, 10, look) == null) missing = true;
                        }
                        if (look != TownLook.Plain && (missing || PropArt.TownBuildingLook(TileType.Tower, look) == null)) walls.Fill(1, row * wallH + 1, 4, 4, Missing);
                    }
                    Png.Save(walls.Times(3), Path.Combine(folder, "walls.png"));
                }
            }
            // floors.png: each look's stone paving, brick paving, pier and street (a patch of each, edges and kerbs on).
            {
                int tile = StandArt.Pixels, patchW = 5, patchH = 3, gap = 1;
                var kinds = new[] { TileType.StoneFloor, TileType.BrickFloor, TileType.Dock, TileType.Road };
                var floors = new PixelImage((patchW + gap) * tile * kinds.Length + tile, (patchH + gap) * tile * Looks.Length + tile);
                floors.Fill(0, 0, floors.Width, floors.Height, Ground);
                for (int row = 0; row < Looks.Length; row++)
                {
                    var look = Looks[row].Look;
                    for (int k = 0; k < kinds.Length; k++)
                    {
                        for (int j = 0; j < patchH; j++)
                        {
                            for (int i = 0; i < patchW; i++)
                            {
                                int mask = (j > 0 ? 1 : 0) | (i < patchW - 1 ? 2 : 0) | (j < patchH - 1 ? 4 : 0) | (i > 0 ? 8 : 0);
                                int variant = mask | ((i * 73 + j * 151) >> 2 ^ i ^ j) << 8 & 256;
                                var picture = kinds[k] == TileType.Road
                                    ? (look == TownLook.Plain ? TileArt.Road(variant) : TileArt.TownRoad(variant, look) ?? TileArt.Road(variant))
                                    : FlatArt.TownTile(kinds[k], mask, look);
                                floors.Draw(picture, tile + k * (patchW + gap) * tile + i * tile, tile + row * (patchH + gap) * tile + j * tile);
                            }
                        }
                        bool missing = kinds[k] == TileType.Road ? TileArt.TownRoad(0, look) == null : TileArt.TownFloor(kinds[k], look) == null;
                        if (look != TownLook.Plain && missing) floors.Fill(tile + k * (patchW + gap) * tile, row * (patchH + gap) * tile + tile - 5, 4, 4, Missing);
                    }
                }
                Png.Save(floors.Times(3), Path.Combine(folder, "floors.png"));
            }
            File.WriteAllText(Path.Combine(folder, "order.txt"), "줄: 기본(흙 동굴·버섯 숲·수정·호수), 얼음, 모래, 용암(용암·심연). looks.png 칸: 여관, 대장간, 상점, 신전, 병영, 마구간, 노점, 광부 오두막, 왕궁. walls.png: 탑, 성벽 한 줄(끝에서 위로 꺾임), 목책 한 줄. floors.png: 돌 포장, 벽돌 포장, 부두 널, 길. 빨간 점: 그 모습이 아직 없어 기본 그림\n");
            return true;
        }
    }
}
