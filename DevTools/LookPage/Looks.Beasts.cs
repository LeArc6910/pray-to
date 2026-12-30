using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Client
{
    // Dungeon bosses drawn as monsters: two steps, seen from the side or the back, in four poses.
    static partial class Looks
    {
        static void Mammoth(Shots shots) => Beast(shots, "frost_mammoth", new Rgba(0x8C, 0xA4, 0xBC));
        static void Turtle(Shots shots) => Beast(shots, "moss_turtle", new Rgba(0x5E, 0x7E, 0x4A));

        static void Beast(Shots shots, string id, Rgba color)
        {
            PixelImage At(MonsterView view, MonsterPose pose, int frame = 0, bool mirrored = false) => Copy(CreatureArt.Monster(id, color, frame, view, pose), mirrored);
            PixelImage Asleep() => CreatureArt.Dormant(id, CreatureArt.Monster(id, color, 0));
            shots.Side(At(MonsterView.Side, MonsterPose.Idle));
            foreach (var (view, mirrored) in new[] { (MonsterView.Side, false), (MonsterView.Side, true), (MonsterView.Back, false), (MonsterView.Back, true) })
                shots.Way(At(view, MonsterPose.Idle, 0, mirrored));
            foreach (var pose in new[] { MonsterPose.Windup, MonsterPose.Strike, MonsterPose.Hurt }) shots.State(At(MonsterView.Side, pose));
            shots.State(Asleep());
            void Clip(string name, params (Func<MonsterView, PixelImage> Draw, float Seconds)[] steps) =>
                shots.Clip(name, steps.Select(s => (new[] { s.Draw(MonsterView.Side), s.Draw(MonsterView.Back) }, s.Seconds)));
            (Func<MonsterView, PixelImage>, float) Step(MonsterPose pose, int frame, float seconds) => (v => At(v, pose, frame), seconds);
            Clip("walk", Step(MonsterPose.Idle, 0, 0.24f), Step(MonsterPose.Idle, 1, 0.24f));
            Clip("attack", Step(MonsterPose.Idle, 0, 0.48f), Step(MonsterPose.Windup, 0, 0.32f), Step(MonsterPose.Windup, 1, 0.32f), Step(MonsterPose.Strike, 0, 0.24f), Step(MonsterPose.Idle, 0, 0.4f));
            Clip("hurt", Step(MonsterPose.Idle, 0, 0.48f), Step(MonsterPose.Hurt, 0, 0.24f), Step(MonsterPose.Idle, 0, 0.32f));
        }
    }
}
