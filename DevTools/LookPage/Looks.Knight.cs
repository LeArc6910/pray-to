using System.Linq;

namespace Game.Client
{
    static partial class Motions
    {
        public static (string Name, (KnightPose Pose, int Frame, float Seconds)[] Steps)[] KnightShots() =>
            KnightRows.Zip(KnightSequences(), (name, steps) => (name, steps.Select(s => (s.Item1, s.Item2, s.Item3)).ToArray())).ToArray();

        // The body turned with the blow, as the game turns it.
        public static BossView KnightTurn(KnightPose pose, int frame) => KnightSideView(pose, frame);
    }

    static partial class Looks
    {
        static void Knight(Shots shots)
        {
            PixelImage At(BossView view, KnightPose pose, int frame = 0, int phase = 1, bool mirrored = false) => Copy(KnightArt.Draw(view, pose, frame, phase), mirrored);
            shots.Side(At(BossView.Side, KnightPose.Idle));
            foreach (var (view, mirrored) in new[] { (BossView.Front, false), (BossView.FrontSide, false), (BossView.Side, false), (BossView.BackSide, false), (BossView.Back, false), (BossView.BackSide, true), (BossView.Side, true), (BossView.FrontSide, true) })
                shots.Way(At(view, KnightPose.Idle, 0, 1, mirrored));
            int Last(KnightPose pose) => KnightArt.FramesOf(pose) - 1;
            foreach (var (view, pose, frame, phase) in new[]
            {
                (BossView.FrontSide, KnightPose.Raise, Last(KnightPose.Raise), 1), (BossView.FrontSide, KnightPose.Smash, KnightArt.FramesOf(KnightPose.Smash) / 2, 1), (BossView.FrontSide, KnightPose.Wind, Last(KnightPose.Wind), 1),
                (BossView.Front, KnightPose.Idle, 0, 2), (BossView.Front, KnightPose.Idle, 0, 3), (BossView.Front, KnightPose.Roar, KnightArt.FramesOf(KnightPose.Roar) / 2, 3),
                (BossView.FrontSide, KnightPose.Broken, Last(KnightPose.Broken), 1), (BossView.FrontSide, KnightPose.Fall, Last(KnightPose.Fall), 1),
            }) shots.State(At(view, pose, frame, phase));
            var haul = Enumerable.Range(0, KnightArt.FramesOf(KnightPose.Haul)).Select(f => (KnightPose.Haul, f, 0.1f)).ToArray();
            var flinch = Enumerable.Range(0, KnightArt.FramesOf(KnightPose.Flinch)).Select(f => (KnightPose.Flinch, f, 0.05f)).Prepend((KnightPose.Idle, 0, 0.3f)).Append((KnightPose.Idle, 0, 0.3f)).ToArray();
            foreach (var (name, steps) in Motions.KnightShots().Append(("haul", haul)).Append(("flinch", flinch)))
                shots.Clip(name, steps.Select(s => (new[] { At(BossView.FrontSide, s.Item1, s.Item2), At(Motions.KnightTurn(s.Item1, s.Item2), s.Item1, s.Item2), At(BossView.Back, s.Item1, s.Item2) }, s.Item3)));
        }
    }
}
