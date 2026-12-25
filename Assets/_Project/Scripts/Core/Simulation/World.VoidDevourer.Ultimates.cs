using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The void devourer's two finishers (Docs/BossUltimate.md).
    //
    // star_breath: it swims round the isle and drags the galaxy round with it. What it breathes out ahead of it goes all
    // the way round to its own tail (breath), so the one place left is beside its body, and one goes round with it. Each
    // time the breath is wider and turns the other way; the stars that go out in between show which way (wane), and
    // where the last of them was is a hole that narrows the way round (eat). In the end the middle bursts and all the
    // rest is drawn into it (flare, sink): out to the rim and back in.
    //
    // world_swallow: the jaws shut from both sides and leave the way between them (jaw), and the throat takes that way
    // the moment they have shut (gulp, eat): one rolls to where they have just bitten. Each time they are turned, and
    // the way between is narrower.
    public sealed partial class World
    {
        const string GalaxyBreath = "star_breath", WorldSwallow = "world_swallow";
        public const float GalaxyBrokenSeconds = 3, JawsBrokenSeconds = 5;
        // How far from the isle's middle it swims as it drags the galaxy round: its body over the rim, within a blade's reach.
        public const float GalaxyOrbit = 5.6f;
        // How fast it gets to where the next breath begins (radians a second), once the one before is over.
        const float GalaxyHurry = 4.5f;

        static partial void VoidDevourerUltimates(UltimateBook book)
        {
            book.Add("void_devourer", GalaxyBreath, new UltimateRule { Last = "sink", Anew = new[] { "breath2", "breath3" }, DownSeconds = GalaxyBrokenSeconds });
            book.Add("void_devourer", WorldSwallow, new UltimateRule { Last = "eat", Anew = new[] { "jaw2", "jaw3" }, DownSeconds = JawsBrokenSeconds });
        }

        static bool IsBreath(Boss boss, Hazard mark) => mark.Shape == HazardShape.Cone && boss.Attack?.BeatAt(mark.Beat)?.Id.StartsWith("breath", StringComparison.Ordinal) == true;

        // Every tick of the breath (Swim): beside the ground it leaves empty, from one blow of it to the next, so that whoever
        // keeps with its body is never in it. False when it is at something else.
        bool DragsGalaxy(Boss boss)
        {
            if (boss.Attack?.Id != GalaxyBreath || boss.Score == null || boss.State != BossState.Telegraph && boss.State != BossState.Recover) return false;
            Hazard was = null, next = null;
            if (boss.Ultimate is UltimateRun run)
                foreach (var mark in run.Marks)
                {
                    if (!IsBreath(boss, mark)) continue;
                    if (mark.ResolveTick <= Tick) was = mark;
                    else
                    {
                        next = mark;
                        break;
                    }
                }
            if (next == null) return true;
            float to = (next.Direction * -1).Angle;
            float at = (boss.Position - boss.Home).LengthSquared > 0.01f ? (boss.Position - boss.Home).Angle : to;
            float left = MathF.Max(1, next.ResolveTick - Tick), off = Turned(to - at);
            // On with the turn it is in; to the beginning of the next as fast as it can.
            bool turning = was != null && next.ResolveTick - was.ResolveTick <= Ticks(1);
            float step = turning ? off / left : Math.Clamp(off, -GalaxyHurry * TickSeconds, GalaxyHurry * TickSeconds);
            float reach = (boss.Position - boss.Home).Length;
            reach += Math.Clamp(GalaxyOrbit - reach, -ReturnSpeed * TickSeconds, ReturnSpeed * TickSeconds);
            var out_ = Vec2.FromAngle(at + step);
            boss.Position = boss.Home + out_ * reach;
            if (MathF.Abs(step) > 1e-4f) boss.Facing = new Vec2(-out_.Y, out_.X) * MathF.Sign(step);
            return true;
        }

        static float Turned(float angle) => angle - MathF.Round(angle / (2 * MathF.PI)) * 2 * MathF.PI;
    }
}
