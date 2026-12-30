using System.Linq;

namespace Game.Client
{
    // A motion list ArtPreview keeps to itself is handed over like this.
    static partial class Motions
    {
        public static (string Name, (ApostlePose Pose, int Frame, float Seconds)[] Steps)[] ApostleShots() => ApostleSequences();
    }

    static partial class Looks
    {
        static void Apostle(Shots shots)
        {
            PixelImage At(BossView view, ApostlePose pose, int frame = 0, bool mirrored = false) => Copy(FallenApostleArt.Draw(view, pose, frame), mirrored);
            shots.Side(At(BossView.Side, ApostlePose.Idle));
            foreach (var (view, mirrored) in new[] { (BossView.Front, false), (BossView.FrontSide, false), (BossView.Side, false), (BossView.BackSide, false), (BossView.Back, false), (BossView.BackSide, true), (BossView.Side, true), (BossView.FrontSide, true) })
                shots.Way(At(view, ApostlePose.Idle, 0, mirrored));
            int Last(ApostlePose pose) => FallenApostleArt.FramesOf(pose) - 1;
            foreach (var (view, pose, frame) in new[]
            {
                (BossView.Front, ApostlePose.WhiteAim, Last(ApostlePose.WhiteAim)), (BossView.FrontSide, ApostlePose.GuardStance, Last(ApostlePose.GuardStance)), (BossView.Front, ApostlePose.Roar, FallenApostleArt.RoarFrom),
                (BossView.FrontSide, ApostlePose.Spent, 0), (BossView.FrontSide, ApostlePose.Hurt, 1), (BossView.FrontSide, ApostlePose.Broken, Last(ApostlePose.Broken)), (BossView.Front, ApostlePose.JudgeGather, Last(ApostlePose.JudgeGather)),
                (BossView.FrontSide, ApostlePose.Death, Last(ApostlePose.Death) / 2),
            }) shots.State(At(view, pose, frame));
            foreach (var (name, steps) in Motions.ApostleShots())
                shots.Clip(name, steps.Select(s => (new[] { At(BossView.FrontSide, s.Pose, s.Frame), At(BossView.Side, s.Pose, s.Frame), At(BossView.Back, s.Pose, s.Frame) }, s.Seconds)));
        }
    }
}
