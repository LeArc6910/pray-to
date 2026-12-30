using System.Linq;

namespace Game.Client
{
    static partial class Motions
    {
        public static (string Name, (GeneralPose Pose, int Frame, float Seconds)[] Steps)[] GeneralShots() =>
            GeneralRows.Zip(GeneralSequences(), (name, steps) => (name, steps.Select(s => (s.Item1, s.Item2, s.Item3)).ToArray())).ToArray();

        // The body turned with the blow, as the game turns it.
        public static BossView GeneralTurn(GeneralPose pose, int frame) => GeneralSideView(pose, frame);
    }

    static partial class Looks
    {
        static void General(Shots shots)
        {
            PixelImage At(BossView view, GeneralPose pose, int frame = 0, int phase = 1, bool mirrored = false) => Copy(GeneralArt.Draw(view, pose, frame, phase), mirrored);
            shots.Side(At(BossView.Side, GeneralPose.Idle));
            foreach (var (view, mirrored) in new[] { (BossView.Front, false), (BossView.FrontSide, false), (BossView.Side, false), (BossView.BackSide, false), (BossView.Back, false), (BossView.BackSide, true), (BossView.Side, true), (BossView.FrontSide, true) })
                shots.Way(At(view, GeneralPose.Idle, 0, 1, mirrored));
            int Last(GeneralPose pose) => GeneralArt.FramesOf(pose) - 1;
            foreach (var (view, pose, frame, phase) in new[]
            {
                (BossView.FrontSide, GeneralPose.Wind, Last(GeneralPose.Wind), 1), (BossView.FrontSide, GeneralPose.Cleave, GeneralArt.FramesOf(GeneralPose.Cleave) / 2, 1), (BossView.FrontSide, GeneralPose.Order, Last(GeneralPose.Order), 1),
                (BossView.Front, GeneralPose.Idle, 0, 2), (BossView.Front, GeneralPose.Idle, 0, 3), (BossView.Front, GeneralPose.Roar, GeneralArt.RoarRise, 3),
                (BossView.FrontSide, GeneralPose.Broken, Last(GeneralPose.Broken), 1), (BossView.FrontSide, GeneralPose.Fall, Last(GeneralPose.Fall), 1),
            }) shots.State(At(view, pose, frame, phase));
            var broken = Enumerable.Range(0, GeneralArt.FramesOf(GeneralPose.Broken)).Select(f => (GeneralPose.Broken, f, 0.1f)).ToArray();
            foreach (var (name, steps) in Motions.GeneralShots().Append(("broken", broken)))
                shots.Clip(name, steps.Select(s => (new[] { At(BossView.FrontSide, s.Item1, s.Item2), At(Motions.GeneralTurn(s.Item1, s.Item2), s.Item1, s.Item2), At(BossView.Back, s.Item1, s.Item2) }, s.Item3)));
        }
    }
}
