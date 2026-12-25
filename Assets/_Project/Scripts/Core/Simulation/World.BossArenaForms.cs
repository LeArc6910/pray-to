using System;
using System.Linq;

namespace Game.Core
{
    // What an arena's form does in a fight (Docs/BossArenas.md A2). The forms' walls, pillars and water are tiles, kept
    // to by Collision and ArenaShape; only the funnel acts of itself: while its boss is awake the sand runs to the
    // middle, a slow drag (a pull circle of no harm, HazardShape.Pull, so a client moves its own player the same way)
    // that walking outruns, and its quicksand rim slows the feet (PlayerMotor.GroundSpeed).
    public sealed partial class World
    {
        // Tiles a second the funnel's sand drags toward its middle: a third of a walk.
        public const float FunnelDrag = 1.4f;
        // How long each drag lasts before it is laid again; it ends a little after the boss sleeps or falls.
        const float FunnelSeconds = 1;

        void KeepFunnel(Boss boss)
        {
            if (boss.Arena.Form != ArenaForm.Funnel || boss.State == BossState.Dormant) return;
            // The antlion's finisher quickens it, and turns it over (World.Antlion.Ultimates.cs).
            float drag = (boss.Device as RunningSand)?.Drag ?? FunnelDrag;
            var shape = drag < 0 ? HazardShape.Push : HazardShape.Pull;
            drag = Math.Abs(drag);
            // One of another pace is over at once.
            _hazards.RemoveAll(h => h.Source == boss.Id && h.Cause == FunnelCause && (h.Shape != shape || h.Width != drag));
            if (_hazards.Any(h => h.Source == boss.Id && h.Cause == FunnelCause && h.ResolveTick > Tick + 1)) return;
            AddHazard(boss, FunnelCause, shape, boss.Home, boss.Facing, boss.ArenaRadius, drag, 0, Tick + Ticks(FunnelSeconds));
        }

        // The funnel's drag is no attack of the boss's: its own cause, past any attack row (a byte on the wire).
        public const int FunnelCause = 250;
    }
}
