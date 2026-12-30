using System.Linq;

namespace Game.Client
{
    static partial class Motions
    {
        public static (string Name, (CrownWraithPose Pose, int Frame, float Seconds)[] Steps)[] WraithShots() =>
            WraithRows.Zip(WraithSequences(), (name, steps) => (name, steps.Select(s => (s.Item1, s.Item2, s.Item3)).ToArray())).ToArray();
    }

    static partial class Looks
    {
        static void Wraith(Shots shots)
        {
            PixelImage At(BossView view, CrownWraithPose pose, int frame = 0, int phase = 1, bool mirrored = false) => Copy(CrownWraithArt.Draw(view, pose, frame, phase), mirrored);
            shots.Side(At(BossView.Side, CrownWraithPose.Idle));
            foreach (var (view, mirrored) in new[] { (BossView.Front, false), (BossView.FrontSide, false), (BossView.Side, false), (BossView.BackSide, false), (BossView.Back, false), (BossView.BackSide, true), (BossView.Side, true), (BossView.FrontSide, true) })
                shots.Way(At(view, CrownWraithPose.Idle, 0, 1, mirrored));
            int Last(CrownWraithPose pose) => CrownWraithArt.FramesOf(pose) - 1;
            foreach (var (view, pose, frame, phase) in new[]
            {
                (BossView.FrontSide, CrownWraithPose.Clutch, Last(CrownWraithPose.Clutch), 1), (BossView.FrontSide, CrownWraithPose.Rake, CrownWraithArt.StrikeFrame(CrownWraithPose.Rake), 1), (BossView.Front, CrownWraithPose.Storm, Last(CrownWraithPose.Storm), 1),
                (BossView.Front, CrownWraithPose.Roar, CrownWraithArt.RoarRise, 2), (BossView.FrontSide, CrownWraithPose.Stun, 0, 1), (BossView.Front, CrownWraithPose.Idle, 0, 3),
            }) shots.State(At(view, pose, frame, phase));
            // Its crown knocked off; one of its false ones.
            shots.State(Copy(CrownWraithArt.Draw(BossView.FrontSide, CrownWraithPose.Stun, 0, 1, true)));
            shots.State(Copy(CrownWraithArt.DrawFalse(BossView.FrontSide, CrownWraithPose.Idle, 0)));
            foreach (var (name, steps) in Motions.WraithShots())
                shots.Clip(name, steps.Select(s => (new[] { At(BossView.FrontSide, s.Pose, s.Frame), At(BossView.Side, s.Pose, s.Frame), At(BossView.Back, s.Pose, s.Frame) }, s.Seconds)));
        }
    }
}
