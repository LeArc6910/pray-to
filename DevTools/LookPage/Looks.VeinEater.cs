using Game.Core;

namespace Game.Client
{
    static partial class Looks
    {
        static void VeinEater(Shots shots)
        {
            PixelImage At(BossView view, VeinPose pose, int frame = 0, int phase = 1, bool rage = false, VeinOre ore = VeinOre.None) => VeinEaterArt.Draw(view, pose, frame, phase, rage, ore);
            int Last(VeinPose pose) => VeinEaterArt.FramesOf(pose) - 1;
            shots.Side(At(BossView.Side, VeinPose.Idle));
            foreach (var (view, mirrored) in EightWays) shots.Way(Copy(At(view, VeinPose.Idle), mirrored));
            shots.State(At(BossView.FrontSide, VeinPose.Rear, Last(VeinPose.Rear)));
            shots.State(At(BossView.FrontSide, VeinPose.Swipe, VeinEaterArt.StrikeFrame(VeinPose.Swipe)));
            shots.State(At(BossView.FrontSide, VeinPose.Lift, Last(VeinPose.Lift)));
            shots.State(At(BossView.Side, VeinPose.Dig, 4));
            shots.State(At(BossView.FrontSide, VeinPose.Idle, 0, 3));
            shots.State(At(BossView.FrontSide, VeinPose.Idle, 0, 3, true));
            shots.State(At(BossView.FrontSide, VeinPose.Broken, VeinEaterArt.BrokenFall, 3));
            shots.State(At(BossView.FrontSide, VeinPose.Fall, 17, 3));
            foreach (var ore in new[] { VeinOre.Iron, VeinOre.Crystal, VeinOre.Coal }) shots.State(At(BossView.BackSide, VeinPose.Idle, 0, 1, false, ore));
            shots.State(At(BossView.BackSide, VeinPose.Slam, Last(VeinPose.Slam)));
            void Clip(string name, params VeinPose[] poses) => Motion(shots, name, VeinEaterArt.FramesOf, VeinEaterArt.FrameSeconds, (v, p, f) => At(v, p, f), poses);
            Clip("idle", VeinPose.Idle);
            Clip("walk", VeinPose.Walk, VeinPose.Walk);
            Clip("halt", VeinPose.Halt);
            Clip("turn", VeinPose.Turn);
            Clip("claw", VeinPose.Rear, VeinPose.Swipe);
            Clip("throw", VeinPose.Lift, VeinPose.Throw);
            Clip("rush", VeinPose.Crouch, VeinPose.Rush, VeinPose.Rush);
            Clip("burrow", VeinPose.Sink, VeinPose.Dig, VeinPose.Rise, VeinPose.Pant);
            Clip("pound", VeinPose.Slam, VeinPose.Pound);
            Clip("plunge", VeinPose.Plunge);
            Clip("spin", VeinPose.Curl);
            Clip("leap", VeinPose.Leap);
            Clip("gnaw", VeinPose.Gnaw, VeinPose.Gnaw);
            Clip("roar", VeinPose.Roar);
            Clip("enter", VeinPose.Emerge);
            Clip("broken", VeinPose.Broken);
            Clip("flinch", VeinPose.Idle, VeinPose.Flinch);
            Clip("fall", VeinPose.Fall);
        }
    }
}
