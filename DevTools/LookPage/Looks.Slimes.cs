using System;
using System.Linq;

namespace Game.Client
{
    // The great slimes: four ways, the poses from the front and from behind, an elite leader's gold ring, and one of
    // the small slimes it lives among beside it.
    static partial class Looks
    {
        static void SlimeMother(Shots shots) => GreatSlime(shots, "slime_mother", "#7FCB45", "slime", "#8CD94D");
        static void SlimeKing(Shots shots) => GreatSlime(shots, "slime_king", "#5DBB3A", "slime", "#8CD94D");
        static void BigSlime(Shots shots) => GreatSlime(shots, "big_slime", "#6FC23E", "slime", "#8CD94D");
        static void VoidSplitter(Shots shots) => GreatSlime(shots, "void_splitter", "#4A3088", "void_shard", "#4A3088");

        static void GreatSlime(Shots shots, string id, string color, string small, string smallColor)
        {
            var body = Rgba.Hex(color);
            PixelImage At(MonsterView view, MonsterPose pose, int frame = 0, bool mirrored = false) => Copy(CreatureArt.Monster(id, body, frame, view, pose), mirrored);
            var front = At(MonsterView.Side, MonsterPose.Idle);
            shots.Side(front);
            foreach (var view in new[] { MonsterView.Side, MonsterView.Back })
                foreach (bool mirrored in new[] { false, true }) shots.Way(At(view, MonsterPose.Idle, 0, mirrored));
            foreach (var view in new[] { MonsterView.Side, MonsterView.Back })
                foreach (var pose in new[] { MonsterPose.Windup, MonsterPose.Strike, MonsterPose.Hurt }) shots.State(At(view, pose));
            shots.State(CreatureArt.Crowned(front, Rgba.Hex("#F2C94C")));
            shots.State(Standing(front, CreatureArt.Monster(small, Rgba.Hex(smallColor), 0, MonsterView.Side, MonsterPose.Idle)));
            void Clip(string name, params (MonsterPose Pose, int Frame, float Seconds)[] steps) =>
                shots.Clip(name, steps.Select(s => (new[] { At(MonsterView.Side, s.Pose, s.Frame), At(MonsterView.Back, s.Pose, s.Frame) }.Select(p => OnGround(p, front.Width + 10, front.Height + 6)).ToArray(), s.Seconds)));
            Clip("walk", (MonsterPose.Idle, 0, 0.24f), (MonsterPose.Idle, 1, 0.24f));
            Clip("attack", (MonsterPose.Idle, 0, 0.48f), (MonsterPose.Windup, 0, 0.32f), (MonsterPose.Windup, 1, 0.32f), (MonsterPose.Strike, 0, 0.24f), (MonsterPose.Idle, 0, 0.4f));
            Clip("hurt", (MonsterPose.Idle, 0, 0.48f), (MonsterPose.Hurt, 0, 0.24f), (MonsterPose.Idle, 0, 0.32f));
        }

        // Two on one ground.
        static PixelImage Standing(PixelImage left, PixelImage right)
        {
            int high = Math.Max(left.Height, right.Height);
            return Beside(new[] { OnGround(left, left.Width + 2, high), OnGround(right, right.Width, high) });
        }

        // A picture in the middle of a wider one, its feet on the lowest row.
        static PixelImage OnGround(PixelImage picture, int width, int height)
        {
            var to = new PixelImage(width, height);
            int left = (width - picture.Width) / 2, top = height - picture.Height;
            for (int y = 0; y < picture.Height; y++)
                for (int x = 0; x < picture.Width; x++) to[left + x, top + y] = picture[x, y];
            return to;
        }
    }
}
