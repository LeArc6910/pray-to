using System.Linq;

namespace Game.Client
{
    static partial class Motions
    {
        public static (string Name, (VoidLordPose Pose, int Frame, float Seconds)[] Steps)[] LordShots() =>
            VoidLordRows.Zip(VoidLordSequences(), (name, steps) => (name, steps.Select(s => (s.Item1, s.Item2, s.Item3)).ToArray())).ToArray();
    }

    static partial class Looks
    {
        static void Lord(Shots shots)
        {
            PixelImage At(BossView view, VoidLordPose pose, int frame = 0, int phase = 1, bool mirrored = false) => Copy(VoidLordArt.Draw(view, pose, frame, phase), mirrored);
            shots.Side(At(BossView.Side, VoidLordPose.Idle));
            foreach (var (view, mirrored) in new[] { (BossView.Front, false), (BossView.FrontSide, false), (BossView.Side, false), (BossView.BackSide, false), (BossView.Back, false), (BossView.BackSide, true), (BossView.Side, true), (BossView.FrontSide, true) })
                shots.Way(At(view, VoidLordPose.Idle, 0, 1, mirrored));
            int Last(VoidLordPose pose) => VoidLordArt.FramesOf(pose) - 1;
            foreach (var (view, pose, frame, phase) in new[]
            {
                (BossView.FrontSide, VoidLordPose.Grasp, 2, 1), (BossView.Side, VoidLordPose.Grasp, 4, 1), (BossView.Front, VoidLordPose.Burst, VoidLordArt.StrikeFrame(VoidLordPose.Burst), 2),
                (BossView.Front, VoidLordPose.Fade, Last(VoidLordPose.Fade) / 2, 1), (BossView.FrontSide, VoidLordPose.Broken, Last(VoidLordPose.Broken), 1), (BossView.Front, VoidLordPose.Idle, 0, 3),
            }) shots.State(At(view, pose, frame, phase));
            // Half out of a door; folded up by the one that takes him.
            shots.State(Copy(VoidLordArt.Draw(BossView.FrontSide, VoidLordPose.Idle, 0, 1, true)));
            shots.State(Copy(VoidLordArt.DrawFall(BossView.Front, VoidLordArt.FallFolding, 3, 0)));
            foreach (var (name, steps) in Motions.LordShots())
                shots.Clip(name, steps.Select(s => (new[] { At(BossView.FrontSide, s.Pose, s.Frame), At(BossView.Side, s.Pose, s.Frame), At(BossView.Back, s.Pose, s.Frame) }, s.Seconds)));
            // His end, drawn apart from the other motions.
            shots.Clip("fall", Enumerable.Range(0, VoidLordArt.FallFrames).Select(f => (new[] { BossView.FrontSide, BossView.Side, BossView.Back }.Select(view => Copy(VoidLordArt.DrawFall(view, f, 3, 0))).ToArray(), VoidLordArt.FallSeconds(f))));
        }
    }
}
