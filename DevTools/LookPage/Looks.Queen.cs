using System.Linq;

namespace Game.Client
{
    static partial class Motions
    {
        public static (string Name, (CrystalQueenPose Pose, int Frame, float Seconds)[] Steps)[] QueenShots() =>
            QueenRows.Zip(QueenSequences(), (name, steps) => (name, steps.Select(s => (s.Item1, s.Item2, s.Item3)).ToArray())).ToArray();
    }

    static partial class Looks
    {
        static void Queen(Shots shots)
        {
            PixelImage At(BossView view, CrystalQueenPose pose, int frame = 0, int phase = 1, bool mirrored = false) => Copy(CrystalQueenArt.Draw(view, pose, frame, phase), mirrored);
            int Last(CrystalQueenPose pose) => CrystalQueenArt.FramesOf(pose) - 1;
            shots.Side(At(BossView.Side, CrystalQueenPose.Idle));
            foreach (var (view, mirrored) in new[] { (BossView.Front, false), (BossView.FrontSide, false), (BossView.Side, false), (BossView.BackSide, false), (BossView.Back, false), (BossView.BackSide, true), (BossView.Side, true), (BossView.FrontSide, true) })
                shots.Way(At(view, CrystalQueenPose.Idle, 0, 1, mirrored));
            foreach (var (view, pose, frame, phase) in new[]
            {
                (BossView.Side, CrystalQueenPose.Enter, 0, 1), (BossView.Side, CrystalQueenPose.Rear, Last(CrystalQueenPose.Rear), 1),
                (BossView.FrontSide, CrystalQueenPose.Prism, Last(CrystalQueenPose.Prism), 1), (BossView.FrontSide, CrystalQueenPose.Bristle, Last(CrystalQueenPose.Bristle), 2),
                (BossView.Front, CrystalQueenPose.Screech, CrystalQueenArt.ScreechRise, 2), (BossView.FrontSide, CrystalQueenPose.Idle, 0, 3),
                (BossView.Side, CrystalQueenPose.Broken, CrystalQueenArt.FramesOf(CrystalQueenPose.Broken) / 2, 3), (BossView.Side, CrystalQueenPose.Die, Last(CrystalQueenPose.Die), 3),
            }) shots.State(At(view, pose, frame, phase));
            foreach (var (name, steps) in Motions.QueenShots())
                shots.Clip(name, steps.Select(s => (new[] { At(BossView.FrontSide, s.Pose, s.Frame), At(BossView.Side, s.Pose, s.Frame), At(BossView.BackSide, s.Pose, s.Frame) }, s.Seconds)));
        }
    }
}
