using Game.Core;

namespace Game.Client
{
    // ---- What the black hydra does with all of itself for the state it is in, and what becomes of its necks: asleep, coming
    // out of the lake, roaring, stunned, bent over a neck that grows. The game and the previews both go through this, so what
    // is looked at there is what is seen in the game (Docs/BossMotion.md). Its blows are told to the motion as they are laid. ----
    sealed class HydraGait
    {
        public const float Roars = 1.8f, Falls = 5, Grows = 1.1f;

        public readonly HydraMotion Motion = new HydraMotion();
        // The necks its motion knows to be cut, as bits.
        public int Cut { get; private set; }
        float _growsTill = -1;

        // The state it is in. again: met before, it is out of the water by the time it is looked at. enter: how long it has to
        // come. cutLately: it is stunned for a neck cut through. tired: how long it
        // is worn out by its finisher.
        public void Takes(BossState state, bool again, float enter, bool cutLately, float tired = World.GroggySeconds)
        {
            switch (state)
            {
                case BossState.Dormant: Motion.Begin(HydraMotion.Whole.Asleep, 1); break;
                case BossState.Enter: Motion.Begin(again ? HydraMotion.Whole.Roar : HydraMotion.Whole.Enter, enter); break;
                case BossState.Roar: Motion.Begin(HydraMotion.Whole.Roar, Roars); break;
                case BossState.Stun: Motion.Begin(HydraMotion.Whole.Stun, cutLately ? World.HydraReel : World.StunSeconds); break;
                case BossState.Groggy: Motion.Begin(HydraMotion.Whole.Tired, tired); break;
                // It bends over what grows out of it, if it has nothing else to do.
                case BossState.Approach when Motion.Clock < _growsTill: Motion.Begin(HydraMotion.Whole.Regrow, Grows); break;
                default: Motion.Begin(HydraMotion.Whole.None, 1); break;
            }
        }

        // The necks that are off it now, as bits; met: that is known (as it dies nothing is told of them).
        public void Necks(int cut, bool met)
        {
            for (int i = 0; i < World.HydraHeads; i++)
            {
                if ((cut >> i & 1) == 0 || (Cut >> i & 1) != 0) continue;
                Motion.Cut(i);
                Cut |= 1 << i;
            }
            if ((Cut & ~cut) == 0 || !met) return;
            Motion.Grow(Grows);
            Cut = cut;
            _growsTill = Motion.Clock + Grows;
        }
    }
}
