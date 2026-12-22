using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // ---- A moving floor (N8, Docs/EndgameBosses.md 4절) ----
    //
    // The clock's face (ArenaForm.Dial): the outermost three tiles of the hall are a ring of teeth that turns while its boss
    // is awake and carries whoever stands on it round the middle, slower than a walk, so it is walked against. It hurts
    // no one. Laid again each second as the funnel's drag is (HazardShape.Belt, no harm), so a client moves its own player
    // by the same step. What the boss does with it (turning it over, stopping it) it does with TurnBelt and StopBelt.
    public sealed partial class World
    {
        // Where the ring lies, from the hall's middle.
        public const float BeltInner = 10.5f, BeltOuter = 13.5f;
        // Tiles a second it carries: under half of a walk.
        public const float BeltSpeed = 2.2f;
        const float BeltSeconds = 1;
        // Its own cause, past any attack row, as the funnel's.
        public const int BeltCause = 251;

        // The clock's number plates, twelve o'clock first and on clockwise, and how far out they lie.
        public const int DialPlates = 12;
        public const float DialPlateReach = 8f;

        public static Vec2 DialSpot(Vec2 middle, int hour) => middle + DialWay(hour) * DialPlateReach;

        public static Vec2 DialWay(int hour) => Vec2.FromAngle(MathF.PI / 2 - hour * 2 * MathF.PI / DialPlates);

        void KeepBelt(Boss boss)
        {
            if (boss.Arena.Form != ArenaForm.Dial || boss.State == BossState.Dormant || boss.State == BossState.Enter) return;
            if (boss.BeltWay == 0 || Tick < boss.BeltFrom) return;
            if (_hazards.Any(h => h.Source == boss.Id && h.Shape == HazardShape.Belt && h.ResolveTick > Tick + 1)) return;
            AddHazard(boss, BeltCause, HazardShape.Belt, boss.Home, new Vec2(boss.BeltWay, 0), BeltOuter, BeltInner, 0, Tick + Ticks(BeltSeconds));
        }

        // It stands for a moment, then runs the other way.
        internal void TurnBelt(Boss boss, float still)
        {
            StopBelt(boss, still);
            boss.BeltWay = -boss.BeltWay;
        }

        // It stands for so many seconds.
        internal void StopBelt(Boss boss, float still)
        {
            _hazards.RemoveAll(h => h.Shape == HazardShape.Belt && h.Source == boss.Id);
            boss.BeltFrom = Tick + Ticks(still);
        }

        // One tick of the ring under someone whose feet are on it: round the middle, never out or in, not through walls. The
        // host moves its players with this and a client its own with the same.
        public static Vec2 BeltStep(TileMap map, Vec2 position, Vec2 centre, float inner, float outer, float way, ISet<int> doors = null)
        {
            var from = position - centre;
            float distance = from.Length;
            if (distance < inner || distance > outer || distance < 0.05f) return position;
            float turn = (way < 0 ? -1 : 1) * BeltSpeed * TickSeconds / distance;
            var to = centre + Vec2.FromAngle(from.Angle + turn) * distance;
            return Collision.Move(map, position, PlayerRadius, to - position, passable: doors);
        }
    }
}
