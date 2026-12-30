using System;
using System.Collections.Generic;

namespace Game.Client
{
    static partial class Looks
    {
        // Seen only from the front; its two arms are the hands of a clock and go all the way round.
        static void RoyalColossus(Shots shots)
        {
            PixelImage At(ColossusPose pose, int frame = 0, int phase = 1, float hour = 210, float minute = 330, float second = 100) => ColossusArt.Whole(pose, frame, phase, hour, minute, second);
            int Last(ColossusPose pose) => ColossusArt.FramesOf(pose) - 1;
            shots.Side(At(ColossusPose.Idle));
            for (int i = 0; i < 8; i++) shots.Way(At(ColossusPose.Idle, 0, 1, 270 - i * 45, 270 - i * 45 - 120));
            foreach (var (pose, frame, phase) in new[]
            {
                (ColossusPose.Chained, 0, 1), (ColossusPose.Idle, 0, 2), (ColossusPose.Idle, 0, 3), (ColossusPose.Idle, 0, 4),
                (ColossusPose.SlamRaise, Last(ColossusPose.SlamRaise), 1), (ColossusPose.SlamDrop, ColossusArt.StrikeFrame(ColossusPose.SlamDrop), 1),
                (ColossusPose.Broken, Last(ColossusPose.Broken), 3), (ColossusPose.Die, Last(ColossusPose.Die), 4),
            }) shots.State(At(pose, frame, phase));
            void Clip(string name, int phase, params ColossusPose[] poses)
            {
                var steps = new List<(PixelImage[], float)>();
                float at = 0;
                foreach (var pose in poses)
                    for (int f = 0; f < ColossusArt.FramesOf(pose); f++)
                    {
                        // The hands go on with the clock: a tick each half second.
                        float tick = (float)Math.Floor(at * 2) / 2, seconds = Math.Max(0.06f, ColossusArt.FrameSeconds(pose));
                        bool still = pose is ColossusPose.Chained or ColossusPose.Die;
                        steps.Add((new[] { At(pose, f, phase, still ? 270 : 60 - tick * 15, still ? 270 : 300 - tick * 30, 180 - at * 75) }, seconds));
                        at += seconds;
                    }
                shots.Clip(name, steps);
            }
            Clip("idle", 1, ColossusPose.Idle, ColossusPose.Idle);
            Clip("chime", 1, ColossusPose.Chime, ColossusPose.Jam, ColossusPose.Free);
            Clip("bell", 1, ColossusPose.BellGather, ColossusPose.BellRing);
            Clip("slam", 1, ColossusPose.SlamRaise, ColossusPose.SlamDrop);
            Clip("cog", 1, ColossusPose.CogAim, ColossusPose.CogShoot);
            Clip("wind", 2, ColossusPose.WindTremble, ColossusPose.WindTurn);
            Clip("noon", 2, ColossusPose.NoonGather, ColossusPose.NoonToll, ColossusPose.NoonToll);
            Clip("stop", 3, ColossusPose.StopWind, ColossusPose.StopSweep);
            Clip("roar", 3, ColossusPose.Roar);
            Clip("enter", 1, ColossusPose.Chained, ColossusPose.Enter);
            Clip("broken", 3, ColossusPose.Broken, ColossusPose.Wake);
            Clip("hurt", 1, ColossusPose.Idle, ColossusPose.Hurt);
            Clip("die", 4, ColossusPose.Die);
        }
    }
}
