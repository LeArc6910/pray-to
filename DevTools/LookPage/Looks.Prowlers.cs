using System.Linq;

namespace Game.Client
{
    // The small prowlers: four ways, the poses from the side and from behind, and an elite leader's gold ring.
    static partial class Looks
    {
        static void FrostWolf(Shots shots) => Prowler(shots, "frost_wolf", "#C4D8EA");
        static void CaveRat(Shots shots) => Prowler(shots, "cave_rat", "#9A8470");
        static void PlagueRat(Shots shots) => Prowler(shots, "plague_rat", "#7FA03A");
        static void AbyssStalker(Shots shots) => Prowler(shots, "abyss_stalker", "#5E3E96");
        static void ShadowStalker(Shots shots) => Prowler(shots, "shadow_stalker", "#2C1C4E");
        static void VoidEye(Shots shots) => Prowler(shots, "void_eye", "#8A5ADA");
        static void TideChief(Shots shots) => Prowler(shots, "tide_chief", "#3AE0D0");

        static void Prowler(Shots shots, string id, string color)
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
            void Clip(string name, params (MonsterPose Pose, int Frame, float Seconds)[] steps) =>
                shots.Clip(name, steps.Select(s => (ways.Select(v => ProwlerGround(At(v, s.Pose, s.Frame), side.Width + 6, side.Height + 4)).ToArray(), s.Seconds)));
            Clip("walk", (MonsterPose.Idle, 0, 0.24f), (MonsterPose.Idle, 1, 0.24f));
            Clip("attack", (MonsterPose.Idle, 0, 0.48f), (MonsterPose.Windup, 0, 0.32f), (MonsterPose.Windup, 1, 0.32f), (MonsterPose.Strike, 0, 0.24f), (MonsterPose.Idle, 0, 0.4f));
            Clip("hurt", (MonsterPose.Idle, 0, 0.48f), (MonsterPose.Hurt, 0, 0.24f), (MonsterPose.Idle, 0, 0.32f));
        }

        // A picture in the middle of a wider one, its feet on the lowest row.
        static PixelImage ProwlerGround(PixelImage picture, int width, int height)
        {
            var to = new PixelImage(width, height);
            int left = (width - picture.Width) / 2, top = height - picture.Height;
            for (int y = 0; y < picture.Height; y++)
                for (int x = 0; x < picture.Width; x++) to[left + x, top + y] = picture[x, y];
            return to;
        }
    }
}
