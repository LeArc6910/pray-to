namespace Game.Client
{
    static partial class Looks
    {
        static void LavaTitan(Shots shots)
        {
            PixelImage At(BossView view, LavaTitanPose pose, int frame = 0, int phase = 1) => LavaTitanArt.Draw(view, pose, frame, phase);
            int Last(LavaTitanPose pose) => LavaTitanArt.FramesOf(pose) - 1;
            shots.Side(At(BossView.Side, LavaTitanPose.Idle));
            foreach (var (view, mirrored) in EightWays) shots.Way(Copy(At(view, LavaTitanPose.Idle), mirrored));
            foreach (var (view, pose, frame, phase) in new[]
            {
                (BossView.FrontSide, LavaTitanPose.Heave, Last(LavaTitanPose.Heave), 1), (BossView.FrontSide, LavaTitanPose.Smash, LavaTitanArt.StrikeFrame(LavaTitanPose.Smash), 1),
                (BossView.Front, LavaTitanPose.Swell, Last(LavaTitanPose.Swell), 2), (BossView.Front, LavaTitanPose.Roar, Last(LavaTitanPose.Roar), 2),
                (BossView.FrontSide, LavaTitanPose.Idle, 0, 2), (BossView.FrontSide, LavaTitanPose.Idle, 0, 3),
                (BossView.FrontSide, LavaTitanPose.Broken, Last(LavaTitanPose.Broken), 3), (BossView.FrontSide, LavaTitanPose.Fall, Last(LavaTitanPose.Fall), 3),
            }) shots.State(At(view, pose, frame, phase));
            void Clip(string name, params LavaTitanPose[] poses) => Motion(shots, name, LavaTitanArt.FramesOf, LavaTitanArt.FrameSeconds, (v, p, f) => At(v, p, f), poses);
            Clip("idle", LavaTitanPose.Idle);
            Clip("walk", LavaTitanPose.Walk, LavaTitanPose.Walk);
            Clip("rush", LavaTitanPose.Crouch, LavaTitanPose.Rush, LavaTitanPose.Rush, LavaTitanPose.Skid);
            Clip("smash", LavaTitanPose.Heave, LavaTitanPose.Smash);
            Clip("sweep", LavaTitanPose.Wind, LavaTitanPose.Sweep);
            Clip("hurl", LavaTitanPose.Call, LavaTitanPose.Hurl);
            Clip("vent", LavaTitanPose.Swell, LavaTitanPose.Vent);
            Clip("punch", LavaTitanPose.Kneel, LavaTitanPose.Punch);
            Clip("gouge", LavaTitanPose.Stoop, LavaTitanPose.Gouge);
            Clip("flare", LavaTitanPose.Brace, LavaTitanPose.Flare);
            Clip("stomp", LavaTitanPose.Lift, LavaTitanPose.Stomp);
            Clip("blaze", LavaTitanPose.Ignite, LavaTitanPose.Blaze);
            Clip("roar", LavaTitanPose.Roar);
            Clip("enter", LavaTitanPose.Enter);
            Clip("broken", LavaTitanPose.Broken);
            Clip("flinch", LavaTitanPose.Idle, LavaTitanPose.Flinch);
            Clip("fall", LavaTitanPose.Fall);
        }
    }
}
