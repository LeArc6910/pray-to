using System.Linq;

namespace Game.Client
{
    static partial class Motions
    {
        public static (string Name, (WardenPose Pose, int Frame, float Seconds)[] Steps)[] WardenShots() =>
            WardenRows.Zip(WardenSequences(), (name, steps) => (name, steps.Select(s => (s.Item1, s.Item2, s.Item3)).ToArray())).ToArray();

        // The body turned with the blow, as the game turns it.
        public static BossView WardenTurn(WardenPose pose, int frame) => WardenSideView(pose, frame);
    }

    static partial class Looks
    {
        static void Warden(Shots shots)
        {
            PixelImage At(BossView view, WardenPose pose, int frame = 0, int phase = 1, bool mirrored = false) => Copy(WardenArt.Draw(view, pose, frame, phase), mirrored);
            shots.Side(At(BossView.Side, WardenPose.Idle));
            foreach (var (view, mirrored) in new[] { (BossView.Front, false), (BossView.FrontSide, false), (BossView.Side, false), (BossView.BackSide, false), (BossView.Back, false), (BossView.BackSide, true), (BossView.Side, true), (BossView.FrontSide, true) })
                shots.Way(At(view, WardenPose.Idle, 0, 1, mirrored));
            int Last(WardenPose pose) => WardenArt.FramesOf(pose) - 1;
            foreach (var (view, pose, frame, phase) in new[]
            {
                (BossView.FrontSide, WardenPose.Raise, Last(WardenPose.Raise), 1), (BossView.FrontSide, WardenPose.Slam, WardenArt.StrikeFrame(WardenPose.Slam), 1), (BossView.FrontSide, WardenPose.Lift, Last(WardenPose.Lift), 1),
                (BossView.Front, WardenPose.Roar, WardenArt.RoarRise, 1), (BossView.FrontSide, WardenPose.Stun, WardenArt.StunHit, 1), (BossView.Front, WardenPose.Idle, 0, 2), (BossView.Front, WardenPose.Idle, 0, 3),
                (BossView.FrontSide, WardenPose.Die, Last(WardenPose.Die), 1),
            }) shots.State(At(view, pose, frame, phase));
            foreach (var (name, steps) in Motions.WardenShots())
                shots.Clip(name, steps.Select(s => (new[] { At(BossView.FrontSide, s.Pose, s.Frame), At(Motions.WardenTurn(s.Pose, s.Frame), s.Pose, s.Frame), At(BossView.Back, s.Pose, s.Frame) }, s.Seconds)));
        }
    }
}
