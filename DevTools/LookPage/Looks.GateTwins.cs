using System.Linq;

namespace Game.Client
{
    static partial class Motions
    {
        // A row's name as a file's: "asleep, enter" is asleep_enter, "downed (0 to 1)" is downed.
        public static (string Name, (GateTwinsPose Pose, int Frame, float Seconds)[] Steps)[] TwinShots(bool ember) =>
            TwinSequences(ember).Select(r => (r.Name.Split('(')[0].Trim().Replace(", ", "_"), r.Steps)).ToArray();
    }

    static partial class Looks
    {
        static void Frost(Shots shots) => GateTwin(shots, false);
        static void Ember(Shots shots) => GateTwin(shots, true);

        static void GateTwin(Shots shots, bool ember)
        {
            PixelImage At(BossView view, GateTwinsPose pose, int frame = 0, int phase = 1, bool mirrored = false) => Copy(GateTwinsArt.Draw(view, pose, frame, ember, phase), mirrored);
            shots.Side(At(BossView.Side, GateTwinsPose.Idle));
            foreach (var (view, mirrored) in new[] { (BossView.Front, false), (BossView.FrontSide, false), (BossView.Side, false), (BossView.BackSide, false), (BossView.Back, false), (BossView.BackSide, true), (BossView.Side, true), (BossView.FrontSide, true) })
                shots.Way(At(view, GateTwinsPose.Idle, 0, 1, mirrored));
            int Last(GateTwinsPose pose) => GateTwinsArt.FramesOf(pose) - 1;
            GateTwinsArt.PosesOf(ember ? "ember_sweep" : "ice_lance", out var wind, out var blow);
            foreach (var (view, pose, frame, phase) in new[]
            {
                (BossView.FrontSide, wind, Last(wind), 1), (BossView.FrontSide, blow, GateTwinsArt.StrikeFrame(blow), 1), (BossView.Front, GateTwinsPose.VowCross, Last(GateTwinsPose.VowCross), 1),
                (BossView.Front, GateTwinsPose.Roar, GateTwinsArt.RoarRise, 2), (BossView.Front, GateTwinsPose.Asleep, 0, 1), (BossView.Front, GateTwinsPose.Downed, 0, 1),
                (BossView.FrontSide, GateTwinsPose.Broken, Last(GateTwinsPose.Broken), 1), (BossView.FrontSide, GateTwinsPose.Die, GateTwinsArt.FramesOf(GateTwinsPose.Die) / 2, 1),
            }) shots.State(At(view, pose, frame, phase));
            foreach (var (name, steps) in Motions.TwinShots(ember))
                shots.Clip(name, steps.Select(s => (new[] { At(BossView.FrontSide, s.Pose, s.Frame), At(BossView.Side, s.Pose, s.Frame), At(BossView.Back, s.Pose, s.Frame) }, s.Seconds)));
        }
    }
}
