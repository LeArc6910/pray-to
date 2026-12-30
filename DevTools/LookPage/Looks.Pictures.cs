using System.Collections.Generic;
using System.Linq;

namespace Game.Client
{
    // The bosses of the dungeons, drawn from a picture (MonsterPictureArt): two views, which the game turns round for the
    // left, and four poses of two frames.
    static partial class Looks
    {
        static void Pictured(Shots shots, string id, float windup)
        {
            PixelImage At(MonsterView view, MonsterPose pose, int frame = 0, bool mirrored = false) => Copy(CreatureArt.Monster(id, Rgba.White, frame, view, pose), mirrored);
            shots.Side(At(MonsterView.Side, MonsterPose.Idle));
            foreach (var (view, mirrored) in new[] { (MonsterView.Side, false), (MonsterView.Side, true), (MonsterView.Back, false), (MonsterView.Back, true) })
                shots.Way(At(view, MonsterPose.Idle, 0, mirrored));
            foreach (var view in new[] { MonsterView.Side, MonsterView.Back })
            {
                shots.State(At(view, MonsterPose.Windup));
                shots.State(At(view, MonsterPose.Strike));
                shots.State(At(view, MonsterPose.Hurt));
            }
            // Asleep it is only seen from the side (WorldView).
            shots.State(CreatureArt.Dormant(id, At(MonsterView.Side, MonsterPose.Idle)));
            shots.State(CreatureArt.Crowned(At(MonsterView.Side, MonsterPose.Idle), Rgba.Hex("#FFD060")));

            PixelImage[] Both(MonsterPose pose, int frame) => new[] { At(MonsterView.Side, pose, frame), At(MonsterView.Back, pose, frame), At(MonsterView.Side, pose, frame, true) };
            IEnumerable<(PixelImage[], float)> Beats(MonsterPose pose, float seconds, float beat)
            {
                int count = (int)System.Math.Round(seconds / beat);
                return Enumerable.Range(0, count).Select(i => (Both(pose, i % 2), beat));
            }
            shots.Clip("walk", Beats(MonsterPose.Idle, 1.92f, 0.24f));
            shots.Clip("attack", Beats(MonsterPose.Idle, 0.48f, 0.24f).Concat(Beats(MonsterPose.Windup, windup, 0.16f)).Concat(Beats(MonsterPose.Strike, 0.24f, 0.24f)).Concat(Beats(MonsterPose.Idle, 0.48f, 0.24f)));
            shots.Clip("hurt", Beats(MonsterPose.Idle, 0.48f, 0.24f).Concat(Beats(MonsterPose.Hurt, 0.24f, 0.24f)).Concat(Beats(MonsterPose.Idle, 0.48f, 0.24f)).Concat(Beats(MonsterPose.Hurt, 0.24f, 0.24f)).Concat(Beats(MonsterPose.Idle, 0.48f, 0.24f)));
            var asleep = CreatureArt.Dormant(id, At(MonsterView.Side, MonsterPose.Idle));
            shots.Clip("wake", new[] { (new[] { asleep, Copy(asleep, true) }, 0.96f) }.Concat(Beats(MonsterPose.Idle, 0.96f, 0.24f).Select(b => (new[] { b.Item1[0], b.Item1[2] }, b.Item2))));
        }
    }
}
