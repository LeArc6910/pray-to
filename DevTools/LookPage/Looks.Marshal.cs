using System.Linq;

namespace Game.Client
{
    static partial class Motions
    {
        public static (string Name, (MarshalPose Pose, int Frame, float Seconds)[] Steps)[] MarshalShots() => MarshalSequences();

        public static int MarshalTurn(string name) => MarshalPhase(name);
    }

    static partial class Looks
    {
        static void Marshal(Shots shots)
        {
            PixelImage At(BossView view, MarshalPose pose, int frame = 0, int phase = 1, bool mirrored = false) => Copy(PlagueMarshalArt.Draw(view, pose, frame, phase), mirrored);
            int Last(MarshalPose pose) => PlagueMarshalArt.FramesOf(pose) - 1;
            shots.Side(At(BossView.Side, MarshalPose.Idle));
            foreach (var (view, mirrored) in new[] { (BossView.Front, false), (BossView.FrontSide, false), (BossView.Side, false), (BossView.BackSide, false), (BossView.Back, false), (BossView.BackSide, true), (BossView.Side, true), (BossView.FrontSide, true) })
                shots.Way(At(view, MarshalPose.Idle, 0, 1, mirrored));
            foreach (var (view, pose, frame, phase) in new[]
            {
                (BossView.Side, MarshalPose.ThrustAim, Last(MarshalPose.ThrustAim), 1),
                (BossView.Side, MarshalPose.Thrust, PlagueMarshalArt.StrikeFrame(MarshalPose.Thrust), 1),
                (BossView.FrontSide, MarshalPose.BreathAim, Last(MarshalPose.BreathAim), 1),
                (BossView.FrontSide, MarshalPose.BannerAim, Last(MarshalPose.BannerAim), 2),
                (BossView.Front, MarshalPose.FloodAim, Last(MarshalPose.FloodAim), 3),
                (BossView.FrontSide, MarshalPose.Idle, 0, 3),
                (BossView.Side, MarshalPose.Stun, 0, 2),
                (BossView.Side, MarshalPose.Fall, PlagueMarshalArt.FramesOf(MarshalPose.Fall) / 2, 3),
            }) shots.State(At(view, pose, frame, phase));
            foreach (var (name, steps) in Motions.MarshalShots())
                shots.Clip(name, steps.Select(s => (new[] { At(BossView.FrontSide, s.Pose, s.Frame, Motions.MarshalTurn(name)), At(BossView.Side, s.Pose, s.Frame, Motions.MarshalTurn(name)), At(BossView.BackSide, s.Pose, s.Frame, Motions.MarshalTurn(name)) }, s.Seconds)));
        }
    }
}
