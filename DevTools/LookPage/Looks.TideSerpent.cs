namespace Game.Client
{
    static partial class Looks
    {
        static void TideSerpent(Shots shots)
        {
            PixelImage At(BossView view, SerpentPose pose, int frame = 0, int phase = 1) => SerpentArt.Draw(view, pose, frame, phase);
            int Last(SerpentPose pose) => SerpentArt.FramesOf(pose) - 1;
            shots.Side(At(BossView.Side, SerpentPose.Idle));
            foreach (var (view, mirrored) in EightWays) shots.Way(Copy(At(view, SerpentPose.Idle), mirrored));
            foreach (var (view, pose, frame, phase) in new[]
            {
                (BossView.Side, SerpentPose.Coil, Last(SerpentPose.Coil), 1), (BossView.Side, SerpentPose.Lash, SerpentArt.StrikeFrame(SerpentPose.Lash), 1),
                (BossView.FrontSide, SerpentPose.Puff, Last(SerpentPose.Puff), 1), (BossView.FrontSide, SerpentPose.Roar, Last(SerpentPose.Roar), 2),
                (BossView.FrontSide, SerpentPose.Idle, 0, 2), (BossView.FrontSide, SerpentPose.Idle, 0, 3),
                (BossView.Side, SerpentPose.Broken, SerpentArt.BrokenFall, 3), (BossView.Side, SerpentPose.Fall, 12, 3),
            }) shots.State(At(view, pose, frame, phase));
            // Its body run out along the floor or the water: the loop, the knot and the ridge of its back.
            shots.State(SerpentArt.Loop(SerpentArt.LoopFrames / 2, 1));
            shots.State(SerpentArt.Loop(SerpentArt.LoopFrames / 2, 3));
            shots.State(SerpentArt.Knot(SerpentArt.KnotFrames / 2, 1));
            shots.State(SerpentArt.Back(SerpentArt.BackLayer.Scales, 0, 0, SerpentArt.BackSteps - 1, 0, 1));
            void Clip(string name, params SerpentPose[] poses) => Motion(shots, name, SerpentArt.FramesOf, SerpentArt.FrameSeconds, (v, p, f) => At(v, p, f), poses);
            Clip("idle", SerpentPose.Idle);
            Clip("walk", SerpentPose.Start, SerpentPose.Walk);
            Clip("halt", SerpentPose.Halt);
            Clip("turn", SerpentPose.Turn);
            Clip("lash", SerpentPose.Coil, SerpentPose.Lash);
            Clip("spit", SerpentPose.Draw, SerpentPose.Spit);
            Clip("burst", SerpentPose.Puff, SerpentPose.Burst);
            Clip("surge", SerpentPose.Dive, SerpentPose.Surge);
            Clip("whirl", SerpentPose.Wind, SerpentPose.Whirl);
            Clip("crash", SerpentPose.Loom, SerpentPose.Crash);
            Clip("slam", SerpentPose.Flare, SerpentPose.Slam);
            Clip("spout", SerpentPose.Rise, SerpentPose.Spout);
            Clip("swim", SerpentPose.Plunge, SerpentPose.Fin);
            Clip("roar", SerpentPose.Roar);
            Clip("enter", SerpentPose.Enter);
            Clip("broken", SerpentPose.Broken);
            Clip("flinch", SerpentPose.Idle, SerpentPose.Flinch);
            Clip("fall", SerpentPose.Fall);
        }
    }
}
