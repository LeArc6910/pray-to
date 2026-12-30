using System.Collections.Generic;
using System.Linq;

namespace Game.Client
{
    static partial class Looks
    {
        static void Silk(Shots shots)
        {
            PixelImage At(BossView view, SpiderPose pose, int frame = 0, int phase = 1, bool mirrored = false) => Copy(SpiderArt.Draw(view, pose, frame, phase), mirrored);
            int Last(SpiderPose pose) => SpiderArt.FramesOf(pose) - 1;
            shots.Side(At(BossView.Side, SpiderPose.Idle));
            foreach (var (view, mirrored) in new[] { (BossView.Front, false), (BossView.FrontSide, false), (BossView.Side, false), (BossView.BackSide, false), (BossView.Back, false), (BossView.BackSide, true), (BossView.Side, true), (BossView.FrontSide, true) })
                shots.Way(At(view, SpiderPose.Idle, 0, 1, mirrored));
            foreach (var (view, pose, frame, phase) in new[]
            {
                (BossView.Side, SpiderPose.Rear, Last(SpiderPose.Rear), 1), (BossView.FrontSide, SpiderPose.Cock, Last(SpiderPose.Cock), 1),
                (BossView.Side, SpiderPose.Spin, Last(SpiderPose.Spin), 1), (BossView.FrontSide, SpiderPose.Splay, Last(SpiderPose.Splay), 3),
                (BossView.Front, SpiderPose.Screech, SpiderArt.ScreechRise, 2), (BossView.FrontSide, SpiderPose.Idle, 0, 3),
                (BossView.Side, SpiderPose.Broken, SpiderArt.FramesOf(SpiderPose.Broken) / 2, 3), (BossView.Side, SpiderPose.Die, Last(SpiderPose.Die), 3),
            }) shots.State(At(view, pose, frame, phase));

            // The motions as ArtPreview's Spider plays them.
            IEnumerable<(SpiderPose Pose, int Frame, float Seconds)> Run(SpiderPose pose, float seconds, int from = 0) =>
                Enumerable.Range(from, SpiderArt.FramesOf(pose) - from).Select(f => (pose, f, seconds));
            IEnumerable<(SpiderPose Pose, int Frame, float Seconds)> Blow(SpiderPose pose, int from = 0) =>
                Enumerable.Range(from, SpiderArt.FramesOf(pose) - from).Select(f => (pose, f, SpiderArt.FrameSeconds(pose, f)));
            var rest = new[] { (SpiderPose.Idle, 0, 0.4f) };
            var sways = new[] { 4, 3, 2, 1, 0, 0, 1, 2, 3, 4, 5, 6, 7, 8, 8, 7, 6, 5, 4 };
            var clips = new (string Name, int Phase, IEnumerable<(SpiderPose Pose, int Frame, float Seconds)> Steps)[]
            {
                ("walk", 1, Run(SpiderPose.Walk, 0.04f).Concat(Run(SpiderPose.Walk, 0.04f)).Concat(Run(SpiderPose.Walk, 0.04f))),
                ("idle", 1, Run(SpiderPose.Idle, 0.175f).Concat(Run(SpiderPose.Idle, 0.175f))),
                ("bite", 1, rest.Concat(Run(SpiderPose.Rear, 0.06f)).Concat(Blow(SpiderPose.Bite)).Concat(rest)),
                ("stab", 1, rest.Concat(Run(SpiderPose.Cock, 0.075f)).Concat(Blow(SpiderPose.Stab)).Concat(rest)),
                ("web", 1, rest.Concat(Run(SpiderPose.Spin, 0.075f)).Concat(Blow(SpiderPose.Shoot)).Concat(rest)),
                ("pounce", 1, rest.Concat(Run(SpiderPose.Crouch, 0.1f)).Concat(Run(SpiderPose.Spring, 0.025f)).Concat(Run(SpiderPose.Rush, 0.04f)).Concat(Run(SpiderPose.Rush, 0.04f)).Concat(Run(SpiderPose.Skid, 0.05f, 1)).Concat(rest)),
                ("glide", 1, rest.Concat(Run(SpiderPose.Crouch, 0.05f)).Concat(Run(SpiderPose.Glide, 0.032f)).Concat(Run(SpiderPose.Skid, 0.045f)).Concat(rest)),
                ("spit", 2, rest.Concat(Run(SpiderPose.Gape, 0.07f)).Concat(Blow(SpiderPose.Spit)).Concat(rest)),
                ("drop", 2, rest.Concat(Run(SpiderPose.Gather, 0.1f)).Concat(Run(SpiderPose.Rise, 0.035f)).Append((SpiderPose.Rise, Last(SpiderPose.Rise), 0.4f)).Concat(Blow(SpiderPose.Land, SpiderArt.StrikeFrame(SpiderPose.Land))).Concat(rest)),
                ("hang", 2, rest.Concat(Run(SpiderPose.Gather, 0.05f)).Concat(Enumerable.Range(0, SpiderArt.HangFrame + 1).Select(f => (SpiderPose.Rise, f, 0.03f))).Concat(sways.Select(s => (SpiderPose.Hang, s * 2, 0.05f))).Concat(Blow(SpiderPose.Land)).Concat(rest)),
                ("eightlegs", 3, rest.Concat(Run(SpiderPose.Splay, 0.12f)).Concat(Blow(SpiderPose.Slam)).Concat(rest)),
                ("pluck", 3, rest.Concat(Run(SpiderPose.Tug, 0.063f)).Concat(Blow(SpiderPose.Snap)).Concat(rest)),
                ("screech", 3, rest.Concat(Enumerable.Range(0, SpiderArt.ScreechRise).Select(f => (SpiderPose.Screech, f, 0.07f))).Concat(Enumerable.Range(0, 8).Select(i => (SpiderPose.Screech, SpiderArt.ScreechRise + i % 4, 0.08f)))),
                ("broken", 3, rest.Concat(Run(SpiderPose.Broken, 0.07f)).Concat(rest)),
                ("flinch", 1, rest.Concat(Run(SpiderPose.Flinch, 0.05f)).Concat(rest)),
                ("die", 3, rest.Concat(Run(SpiderPose.Die, 0.07f)).Append((SpiderPose.Die, Last(SpiderPose.Die), 0.8f))),
                ("enter", 1, Run(SpiderPose.Descend, 0.074f).Concat(rest)),
            };
            foreach (var (name, phase, steps) in clips)
                shots.Clip(name, steps.Select(s => (new[] { At(BossView.FrontSide, s.Pose, s.Frame, phase), At(BossView.Side, s.Pose, s.Frame, phase), At(BossView.BackSide, s.Pose, s.Frame, phase) }, s.Seconds)));
        }
    }
}
