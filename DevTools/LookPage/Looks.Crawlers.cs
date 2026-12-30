using System.Linq;

namespace Game.Client
{
    // The small kinds on many legs: four ways, the poses from the side and from behind, an elite leader's gold ring,
    // and for the mimic the clump of crystals it sleeps as.
    static partial class Looks
    {
        static void SilkSpiderling(Shots shots) => Crawler(shots, "silk_spiderling", "#4A3260");
        static void CrystalHatchling(Shots shots) => Crawler(shots, "crystal_hatchling", "#F0A8D0");
        static void SandScorpion(Shots shots) => Crawler(shots, "sand_scorpion", "#D2A050");
        static void CometStalker(Shots shots) => Crawler(shots, "comet_stalker", "#F0A060");
        static void ScorpionQueen(Shots shots) => Crawler(shots, "scorpion_queen", "#B4542C");
        static void GreatCrab(Shots shots) => Crawler(shots, "great_crab", "#3E8AA0");
        static void CrystalMimic(Shots shots) => Crawler(shots, "crystal_mimic", "#7C86A8", true);

        static void Crawler(Shots shots, string id, string color, bool sleeps = false)
        {
            var body = Rgba.Hex(color);
            var ways = new[] { MonsterView.Side, MonsterView.Back };
            PixelImage At(MonsterView view, MonsterPose pose, int frame = 0, bool mirrored = false) => Copy(CreatureArt.Monster(id, body, frame, view, pose), mirrored);
            var side = At(MonsterView.Side, MonsterPose.Idle);
            shots.Side(side);
            foreach (var view in ways)
                foreach (bool mirrored in new[] { false, true }) shots.Way(At(view, MonsterPose.Idle, 0, mirrored));
            foreach (var view in ways)
                foreach (var pose in new[] { MonsterPose.Windup, MonsterPose.Strike, MonsterPose.Hurt }) shots.State(At(view, pose));
            shots.State(CreatureArt.Crowned(side, Rgba.Hex("#F2C94C")));
            if (sleeps) shots.State(CreatureArt.Dormant(id, CreatureArt.Monster(id, body, 0)));
            void Clip(string name, params (MonsterPose Pose, int Frame, float Seconds)[] steps) =>
                shots.Clip(name, steps.Select(s => (ways.Select(v => CrawlerGround(At(v, s.Pose, s.Frame), side.Width + 6, side.Height + 4)).ToArray(), s.Seconds)));
            Clip("walk", (MonsterPose.Idle, 0, 0.24f), (MonsterPose.Idle, 1, 0.24f));
            Clip("attack", (MonsterPose.Idle, 0, 0.48f), (MonsterPose.Windup, 0, 0.32f), (MonsterPose.Windup, 1, 0.32f), (MonsterPose.Strike, 0, 0.24f), (MonsterPose.Idle, 0, 0.4f));
            Clip("hurt", (MonsterPose.Idle, 0, 0.48f), (MonsterPose.Hurt, 0, 0.24f), (MonsterPose.Idle, 0, 0.32f));
        }

        // A picture in the middle of a wider one, its feet on the lowest row.
        static PixelImage CrawlerGround(PixelImage picture, int width, int height)
        {
            var to = new PixelImage(width, height);
            int left = (width - picture.Width) / 2, top = height - picture.Height;
            for (int y = 0; y < picture.Height; y++)
                for (int x = 0; x < picture.Width; x++) to[left + x, top + y] = picture[x, y];
            return to;
        }
    }
}
