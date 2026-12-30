using System.Linq;

namespace Game.Client
{
    static partial class Motions
    {
        public static (string Name, (KylePose Pose, int Frame, float Seconds)[] Steps)[] KyleShots() => KyleSequences();

        public static int KyleTurn(string name) => KylePhase(name);
    }

    static partial class Looks
    {
        static void Kyle(Shots shots)
        {
            PixelImage At(BossView view, KylePose pose, int frame = 0, int phase = 1, bool mirrored = false) => Copy(HeroKyleArt.Draw(view, pose, frame, phase), mirrored);
            int Last(KylePose pose) => HeroKyleArt.FramesOf(pose) - 1;
            shots.Side(At(BossView.Side, KylePose.Idle));
            foreach (var (view, mirrored) in new[] { (BossView.Front, false), (BossView.FrontSide, false), (BossView.Side, false), (BossView.BackSide, false), (BossView.Back, false), (BossView.BackSide, true), (BossView.Side, true), (BossView.FrontSide, true) })
                shots.Way(At(view, KylePose.Idle, 0, 1, mirrored));
            foreach (var (view, pose, frame, phase) in new[]
            {
                (BossView.FrontSide, KylePose.ThrustAim, Last(KylePose.ThrustAim), 1),
                (BossView.Side, KylePose.Cut, HeroKyleArt.StrikeFrame(KylePose.Cut), 1),
                (BossView.FrontSide, KylePose.ReadGaze, Last(KylePose.ReadGaze), 1),
                (BossView.Side, KylePose.KnightRaise, Last(KylePose.KnightRaise), 2),
                (BossView.Front, KylePose.Roar, HeroKyleArt.FramesOf(KylePose.Roar) / 2, 3),
                (BossView.Side, KylePose.LastRaise, Last(KylePose.LastRaise), 3),
                (BossView.BackSide, KylePose.Idle, 0, 3),
                (BossView.Side, KylePose.Broken, Last(KylePose.Broken), 2),
            }) shots.State(At(view, pose, frame, phase));
            foreach (var (name, steps) in Motions.KyleShots())
                shots.Clip(name, steps.Select(s => (new[] { At(BossView.FrontSide, s.Pose, s.Frame, Motions.KyleTurn(name)), At(BossView.Side, s.Pose, s.Frame, Motions.KyleTurn(name)), At(BossView.BackSide, s.Pose, s.Frame, Motions.KyleTurn(name)) }, s.Seconds)));
        }
    }
}
