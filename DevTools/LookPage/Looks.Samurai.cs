using System.Collections.Generic;
using System.Linq;

namespace Game.Client
{
    static partial class Looks
    {
        static void Samurai(Shots shots)
        {
            PixelImage At(BossView view, SamuraiPose pose, int frame = 0, int phase = 1, bool mirrored = false) => Copy(SamuraiArt.Draw(view, pose, frame, phase), mirrored);
            shots.Side(At(BossView.Side, SamuraiPose.Idle));
            foreach (var (view, mirrored) in new[] { (BossView.Front, false), (BossView.FrontSide, false), (BossView.Side, false), (BossView.BackSide, false), (BossView.Back, false), (BossView.BackSide, true), (BossView.Side, true), (BossView.FrontSide, true) })
                shots.Way(At(view, SamuraiPose.Idle, 0, 1, mirrored));
            int Last(SamuraiPose pose) => SamuraiArt.FramesOf(pose) - 1;
            int Middle(SamuraiPose pose) => SamuraiArt.FramesOf(pose) / 2;
            foreach (var (view, pose, frame, phase) in new[]
            {
                (BossView.FrontSide, SamuraiPose.Stance, Last(SamuraiPose.Stance), 1), (BossView.FrontSide, SamuraiPose.Draw, Middle(SamuraiPose.Draw), 1), (BossView.FrontSide, SamuraiPose.Jodan, Last(SamuraiPose.Jodan), 1),
                (BossView.FrontSide, SamuraiPose.Kiri, Middle(SamuraiPose.Kiri), 2), (BossView.Front, SamuraiPose.Kiai, SamuraiArt.KiaiRise, 3), (BossView.Side, SamuraiPose.Seiza, 0, 1),
                (BossView.FrontSide, SamuraiPose.Broken, Last(SamuraiPose.Broken), 1), (BossView.FrontSide, SamuraiPose.Fall, Last(SamuraiPose.Fall), 1),
            }) shots.State(At(view, pose, frame, phase));

            IEnumerable<(SamuraiPose, int, float)> Run(SamuraiPose pose, float seconds) => Enumerable.Range(0, SamuraiArt.FramesOf(pose)).Select(f => (pose, f, seconds / SamuraiArt.FramesOf(pose)));
            IEnumerable<(SamuraiPose, int, float)> Blow(SamuraiPose pose) => Enumerable.Range(0, SamuraiArt.FramesOf(pose)).Select(f => (pose, f, SamuraiArt.FrameSeconds(pose, f)));
            // A cut with the blood shaken off and the sword put home.
            IEnumerable<(SamuraiPose, int, float)> Cut(SamuraiPose pose) => Blow(pose).Concat(Blow(SamuraiPose.Chiburi)).Concat(Blow(SamuraiPose.Noto));
            var rest = new[] { (SamuraiPose.Idle, 0, 0.3f) };
            var ready = rest.Concat(Run(SamuraiPose.Stance, 0.54f)).Concat(Run(SamuraiPose.Pull, 0.36f)).ToArray();
            foreach (var (name, steps) in new (string, IEnumerable<(SamuraiPose, int, float)>)[]
            {
                ("walk", Run(SamuraiPose.Walk, 0.56f).Concat(Run(SamuraiPose.Walk, 0.56f))),
                ("draw", ready.Concat(Cut(SamuraiPose.Draw))),
                ("dash", ready.Concat(Run(SamuraiPose.Dash, 0.24f)).Concat(Cut(SamuraiPose.Sweep))),
                ("again", ready.Concat(Run(SamuraiPose.Dash, 0.24f)).Concat(Blow(SamuraiPose.Again)).Concat(Run(SamuraiPose.Pull, 0.3f)).Concat(Run(SamuraiPose.Dash, 0.24f))),
                ("kiri", rest.Concat(Run(SamuraiPose.Stance, 0.2f)).Concat(Run(SamuraiPose.Jodan, 0.65f)).Concat(Cut(SamuraiPose.Kiri))),
                ("whirl", ready.Concat(Cut(SamuraiPose.Whirl))),
                ("rush", rest.Concat(Run(SamuraiPose.Rush, 0.24f)).Concat(rest).Concat(Run(SamuraiPose.Rush, 0.24f)).Concat(rest)),
                ("kiai", rest.Concat(Run(SamuraiPose.Kiai, 1f))),
                ("seiza", new[] { (SamuraiPose.Seiza, 0, 0.6f) }.Concat(Run(SamuraiPose.Seiza, 0.12f * SamuraiArt.FramesOf(SamuraiPose.Seiza))).Concat(rest)),
                ("sheathe", Run(SamuraiPose.Sheathe, 0.08f * SamuraiArt.FramesOf(SamuraiPose.Sheathe))),
                ("homing", Run(SamuraiPose.Homing, 0.04f * SamuraiArt.FramesOf(SamuraiPose.Homing))),
                ("habit", rest.Concat(Run(SamuraiPose.Habit, 0.08f * SamuraiArt.FramesOf(SamuraiPose.Habit))).Concat(rest)),
                ("flinch", rest.Concat(Run(SamuraiPose.Flinch, 0.05f * SamuraiArt.FramesOf(SamuraiPose.Flinch))).Concat(rest)),
                ("broken", rest.Concat(Run(SamuraiPose.Broken, 0.1f * SamuraiArt.FramesOf(SamuraiPose.Broken)))),
                ("fall", rest.Concat(Enumerable.Range(0, SamuraiArt.FallFrames).Select(f => (SamuraiPose.Fall, f, SamuraiArt.FallSeconds(f)))).Concat(new[] { (SamuraiPose.Fall, SamuraiArt.FallFrames - 1, 0.5f) })),
            })
                shots.Clip(name, steps.Select(s => (new[] { At(BossView.FrontSide, s.Item1, s.Item2), At(BossView.Side, s.Item1, s.Item2), At(BossView.Back, s.Item1, s.Item2) }, s.Item3)));
        }
    }
}
