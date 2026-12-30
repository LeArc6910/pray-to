using System.Linq;

namespace Game.Client
{
    static partial class Motions
    {
        public static (string Name, (AntlionPose Pose, int Frame, float Seconds)[] Steps)[] AntlionShots() =>
            AntlionRows.Zip(AntlionSequences(), (name, steps) => (name, steps.Select(s => (s.Item1, s.Item2, s.Item3)).ToArray()))
                .Append(("die", Enumerable.Range(0, AntlionArt.FramesOf(AntlionPose.Die)).Select(f => (AntlionPose.Die, f, f == AntlionArt.FramesOf(AntlionPose.Die) - 1 ? 0.8f : 0.08f)).ToArray())).ToArray();
    }

    static partial class Looks
    {
        static void Antlion(Shots shots)
        {
            PixelImage At(BossView view, AntlionPose pose, int frame = 0, int phase = 1, bool mirrored = false) => Copy(AntlionArt.Draw(view, pose, frame, phase), mirrored);
            int Last(AntlionPose pose) => AntlionArt.FramesOf(pose) - 1;
            shots.Side(At(BossView.Side, AntlionPose.Idle));
            foreach (var (view, mirrored) in new[] { (BossView.Front, false), (BossView.FrontSide, false), (BossView.Side, false), (BossView.BackSide, false), (BossView.Back, false), (BossView.BackSide, true), (BossView.Side, true), (BossView.FrontSide, true) })
                shots.Way(At(view, AntlionPose.Idle, 0, 1, mirrored));
            foreach (var (view, pose, frame, phase) in new[]
            {
                (BossView.Side, AntlionPose.Gape, Last(AntlionPose.Gape), 1), (BossView.Side, AntlionPose.Snap, AntlionArt.StrikeFrame(AntlionPose.Snap), 1),
                (BossView.FrontSide, AntlionPose.Rear, Last(AntlionPose.Rear), 2), (BossView.Side, AntlionPose.Burrow, 0, 1),
                (BossView.Side, AntlionPose.Roar, AntlionArt.RoarRise, 2), (BossView.FrontSide, AntlionPose.Idle, 0, 3),
                (BossView.Side, AntlionPose.Broken, AntlionArt.FramesOf(AntlionPose.Broken) / 2, 3), (BossView.Side, AntlionPose.Die, AntlionArt.FramesOf(AntlionPose.Die) / 2, 3),
            }) shots.State(At(view, pose, frame, phase));
            foreach (var (name, steps) in Motions.AntlionShots())
                shots.Clip(name, steps.Select(s => (new[] { At(BossView.FrontSide, s.Pose, s.Frame), At(BossView.Side, s.Pose, s.Frame), At(BossView.BackSide, s.Pose, s.Frame) }, s.Seconds)));
        }
    }
}
