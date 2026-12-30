using System.Linq;

namespace Game.Client
{
    static partial class Motions
    {
        public static (string Name, (DemonKingPose Pose, int Frame, float Seconds)[] Steps)[] DemonKingShots() => DemonSequences();
    }

    static partial class Looks
    {
        static void DemonKing(Shots shots)
        {
            PixelImage At(BossView view, DemonKingPose pose, int frame = 0, int phase = 1, bool mirrored = false) => Copy(OldDemonKingArt.Draw(view, pose, frame), mirrored);
            int Last(DemonKingPose pose) => OldDemonKingArt.FramesOf(pose) - 1;
            shots.Side(At(BossView.Side, DemonKingPose.Idle));
            foreach (var (view, mirrored) in new[] { (BossView.Front, false), (BossView.FrontSide, false), (BossView.Side, false), (BossView.BackSide, false), (BossView.Back, false), (BossView.BackSide, true), (BossView.Side, true), (BossView.FrontSide, true) })
                shots.Way(At(view, DemonKingPose.Idle, 0, 1, mirrored));
            foreach (var (view, pose, frame, phase) in new[]
            {
                (BossView.FrontSide, DemonKingPose.FireAim, Last(DemonKingPose.FireAim), 1),
                (BossView.Side, DemonKingPose.Spear, OldDemonKingArt.StrikeFrame(DemonKingPose.Spear), 1),
                (BossView.Front, DemonKingPose.GestureAim, Last(DemonKingPose.GestureAim), 1),
                (BossView.FrontSide, DemonKingPose.CrownRaise, Last(DemonKingPose.CrownRaise), 1),
                (BossView.Front, DemonKingPose.LouAim, Last(DemonKingPose.LouAim), 1),
                (BossView.Side, DemonKingPose.DawnRaise, Last(DemonKingPose.DawnRaise), 1),
                (BossView.FrontSide, DemonKingPose.Broken, OldDemonKingArt.FramesOf(DemonKingPose.Broken) / 2, 1),
                (BossView.FrontSide, DemonKingPose.Dazzled, 0, 1),
            }) shots.State(At(view, pose, frame, phase));
            foreach (var (name, steps) in Motions.DemonKingShots())
                shots.Clip(name, steps.Select(s => (new[] { At(BossView.FrontSide, s.Pose, s.Frame), At(BossView.Side, s.Pose, s.Frame), At(BossView.BackSide, s.Pose, s.Frame) }, s.Seconds)));
        }
    }
}
