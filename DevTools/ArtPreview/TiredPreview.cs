using System;
using System.Collections.Generic;
using System.IO;

namespace Game.Client
{
    // --only tired [boss ...]: every boss worn out by its finisher (BossState.Groggy, BossTired): beside how it stands, the
    // pictures it goes through over the four seconds, from the front and three-quarters (Docs/BossPace.md).
    static class TiredPreview
    {
        static readonly float[] TiredAt = { -1, 0.15f, 0.35f, 0.9f, 1.3f, 1.7f, 2.1f, 2.5f, 3.2f, 3.6f, 3.9f };

        static Func<BossView, float, PixelImage> TiredBy<T>(Func<BossTired.At, (T, int)> tired, Func<BossView, T, int, PixelImage> draw) where T : struct =>
            (view, at) =>
            {
                if (at < 0) return draw(view, default, 0);
                var (pose, frame) = tired(new BossTired.At(at, Game.Core.World.GroggySeconds));
                return draw(view, pose, frame);
            };

        static (string Id, Func<BossView, float, PixelImage> Draw)[] TiredBosses() => new (string, Func<BossView, float, PixelImage>)[]
        {
            ("cave_warden", TiredBy<WardenPose>(BossTired.Warden, (v, p, f) => WardenArt.Draw(v, p, f, 1))),
            ("crystal_queen", TiredBy<CrystalQueenPose>(BossTired.CrystalQueen, (v, p, f) => CrystalQueenArt.Draw(v, p, f, 1))),
            ("lava_titan", TiredBy<LavaTitanPose>(BossTired.LavaTitan, (v, p, f) => LavaTitanArt.Draw(v, p, f, 1))),
            ("void_lord", TiredBy<VoidLordPose>(BossTired.VoidLord, (v, p, f) => VoidLordArt.Draw(v, p, f, 1))),
            ("tide_serpent", TiredBy<SerpentPose>(BossTired.Serpent, (v, p, f) => SerpentArt.Draw(v, p, f, 1))),
            ("antlion", TiredBy<AntlionPose>(BossTired.Antlion, (v, p, f) => AntlionArt.Draw(v, p, f, 1))),
            ("mad_general", TiredBy<GeneralPose>(BossTired.General, (v, p, f) => GeneralArt.Draw(v, p, f, 1))),
            ("crown_wraith", TiredBy<CrownWraithPose>(BossTired.CrownWraith, (v, p, f) => CrownWraithArt.Draw(v, p, f, 1))),
            ("vein_eater", TiredBy<VeinPose>(BossTired.VeinEater, (v, p, f) => VeinEaterArt.Draw(v, p, f, 1, false))),
            ("shrine_samurai", TiredBy<SamuraiPose>(BossTired.ShrineSamurai, (v, p, f) => SamuraiArt.Draw(v, p, f, 1))),
            ("black_knight", TiredBy<KnightPose>(BossTired.BlackKnight, (v, p, f) => KnightArt.Draw(v, p, f, 1))),
            ("silk_mother", TiredBy<SpiderPose>(BossTired.SilkMother, (v, p, f) => SpiderArt.Draw(v, p, f, 1))),
            ("gate_twins", TiredBy<GateTwinsPose>(BossTired.GateTwins, (v, p, f) => GateTwinsArt.Draw(v, p, f, false))),
            ("gate_twins_ember", TiredBy<GateTwinsPose>(BossTired.GateTwins, (v, p, f) => GateTwinsArt.Draw(v, p, f, true))),
            ("royal_colossus", TiredBy<ColossusPose>(BossTired.RoyalColossus, (v, p, f) => ColossusArt.Draw(p, f, 1))),
            ("hero_kyle", TiredBy<KylePose>(BossTired.HeroKyle, (v, p, f) => HeroKyleArt.Draw(v, p, f))),
            ("plague_marshal", TiredBy<MarshalPose>(BossTired.PlagueMarshal, (v, p, f) => PlagueMarshalArt.Draw(v, p, f))),
            ("fallen_apostle", TiredBy<ApostlePose>(BossTired.FallenApostle, (v, p, f) => FallenApostleArt.Draw(v, p, f))),
            ("old_demon_king", TiredBy<DemonKingPose>(BossTired.OldDemonKing, (v, p, f) => OldDemonKingArt.Draw(v, p, f))),
        };

        public static void Draw(string folder, string[] only)
        {
            Directory.CreateDirectory(folder);
            System.Threading.Tasks.Parallel.ForEach(TiredBosses(), new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 3 }, boss =>
            {
                if (only.Length > 0 && Array.IndexOf(only, boss.Id) < 0) return;
                var rows = new List<List<PixelImage>>();
                foreach (var view in boss.Id == "royal_colossus" ? new[] { BossView.Front } : new[] { BossView.Front, BossView.FrontSide })
                {
                    var row = new List<PixelImage>();
                    foreach (float at in TiredAt) row.Add(boss.Draw(view, at));
                    rows.Add(row);
                }
                // All of a boss cut to the same box, so that how far it goes down is seen.
                int x0 = int.MaxValue, y0 = int.MaxValue, x1 = 0, y1 = 0;
                foreach (var row in rows)
                    foreach (var image in row)
                        for (int y = 0; y < image.Height; y++)
                            for (int x = 0; x < image.Width; x++)
                                if (image[x, y].A > 0) (x0, y0, x1, y1) = (Math.Min(x0, x), Math.Min(y0, y), Math.Max(x1, x), Math.Max(y1, y));
                int w = x1 - x0 + 7, h = y1 - y0 + 7;
                var sheet = new PixelImage(w * TiredAt.Length, h * rows.Count);
                for (int y = 0; y < sheet.Height; y++) for (int x = 0; x < sheet.Width; x++) sheet[x, y] = x % w == 0 || y % h == 0 ? new Rgba(60, 60, 70) : new Rgba(104, 98, 92);
                for (int r = 0; r < rows.Count; r++)
                    for (int c = 0; c < TiredAt.Length; c++)
                        for (int y = y0; y <= y1; y++)
                            for (int x = x0; x <= x1; x++)
                                if (x < rows[r][c].Width && y < rows[r][c].Height && rows[r][c][x, y].A > 0) sheet[c * w + 3 + x - x0, r * h + 3 + y - y0] = rows[r][c][x, y];
                Png.Save(w > 120 ? sheet : Twice(sheet), Path.Combine(folder, boss.Id + ".png"));
            });
            Console.WriteLine($"Wrote the worn-out bosses to {folder}");
        }

        static PixelImage Twice(PixelImage image)
        {
            var twice = new PixelImage(image.Width * 2, image.Height * 2);
            for (int y = 0; y < twice.Height; y++) for (int x = 0; x < twice.Width; x++) twice[x, y] = image[x / 2, y / 2];
            return twice;
        }
    }
}
