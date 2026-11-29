using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The finishers' own effects of the vein eater, the void lord, the crown wraith (F2, Docs/BossFinishers.md 4; what each is told: BossFx's comment and
    // WorldView.Finisher.cs OwnOf). Each at most FinisherMost pieces and FxLayers.FinisherMostLights lights at once;
    // wide rings and floor marks Low or Ground, so the warnings and the green safe ground read through them.
    static partial class BossEffects
    {
        static bool FinishersC(BossFx fx, in BossContext c, float t, List<FxStamp> o, out float life)
        {
            switch (fx)
            {
                case BossFx.VeinCaveGather: VeinCaveGather(c, t, o); life = float.MaxValue; return true;
                case BossFx.VeinCaveIn: life = VeinCaveIn(c, t, o); return true;
                case BossFx.VeinCaveRubble: life = VeinCaveRubble(c, t, o); return true;
                case BossFx.VeinQuakeGather: VeinQuakeGather(c, t, o); life = float.MaxValue; return true;
                case BossFx.VeinQuake: life = VeinQuake(c, t, o); return true;
                case BossFx.VeinQuakeScar: life = VeinQuakeScar(c, t, o); return true;
                case BossFx.VoidGather: VoidGather(c, t, o); life = float.MaxValue; return true;
                case BossFx.VoidCollapse: life = VoidCollapse(c, t, o); return true;
                case BossFx.VoidStardust: life = VoidStardust(c, t, o); return true;
                case BossFx.WraithGather: WraithGather(c, t, o); life = float.MaxValue; return true;
                case BossFx.WraithBolt: life = WraithBolt(c, t, o); return true;
                case BossFx.WraithScorch: life = WraithScorch(c, t, o); return true;
                default: life = 0; return false;
            }
        }

        // PLACEHOLDER (to be drawn): a glow growing as it gathers.
        static void VeinCaveGather(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(16, c.Size), p = Math.Clamp(c.Progress, 0, 1);
            Put(o, FxShape.Glow, FxRamp.Dust, Even(R * (0.4f + 0.6f * p)), 0, 0, 0, 0.3f + 0.5f * p, 0, true);
        }

        // PLACEHOLDER (to be drawn): its going off.
        static float VeinCaveIn(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.2f;
            float R = Math.Max(16, c.Size);
            Put(o, FxShape.Glow, FxRamp.Dust, Even(R * (0.5f + 0.5f * U(t, 0, 0.3f))), 0, 0, 0, 1 - t / life, 0, true);
            return life;
        }

        // PLACEHOLDER (to be drawn): what it leaves.
        static float VeinCaveRubble(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 4f;
            Put(o, FxShape.Glow, FxRamp.Dust, Even(Math.Max(16, c.Size) * 0.6f), 0, 0, 0, 0.4f * (1 - t / life), 0, true);
            return life;
        }

        // PLACEHOLDER (to be drawn): a glow growing as it gathers.
        static void VeinQuakeGather(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(16, c.Size), p = Math.Clamp(c.Progress, 0, 1);
            Put(o, FxShape.Glow, FxRamp.Dust, Even(R * (0.4f + 0.6f * p)), 0, 0, 0, 0.3f + 0.5f * p, 0, true);
        }

        // PLACEHOLDER (to be drawn): its going off.
        static float VeinQuake(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.2f;
            float R = Math.Max(16, c.Size);
            Put(o, FxShape.Glow, FxRamp.Dust, Even(R * (0.5f + 0.5f * U(t, 0, 0.3f))), 0, 0, 0, 1 - t / life, 0, true);
            return life;
        }

        // PLACEHOLDER (to be drawn): what it leaves.
        static float VeinQuakeScar(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 4f;
            Put(o, FxShape.Glow, FxRamp.Dust, Even(Math.Max(16, c.Size) * 0.6f), 0, 0, 0, 0.4f * (1 - t / life), 0, true);
            return life;
        }

        // PLACEHOLDER (to be drawn): a glow growing as it gathers.
        static void VoidGather(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(16, c.Size), p = Math.Clamp(c.Progress, 0, 1);
            Put(o, FxShape.Glow, FxRamp.Violet, Even(R * (0.4f + 0.6f * p)), 0, 0, 0, 0.3f + 0.5f * p, 0, true);
        }

        // PLACEHOLDER (to be drawn): its going off.
        static float VoidCollapse(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.2f;
            float R = Math.Max(16, c.Size);
            Put(o, FxShape.Glow, FxRamp.Violet, Even(R * (0.5f + 0.5f * U(t, 0, 0.3f))), 0, 0, 0, 1 - t / life, 0, true);
            return life;
        }

        // PLACEHOLDER (to be drawn): what it leaves.
        static float VoidStardust(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 4f;
            Put(o, FxShape.Glow, FxRamp.Violet, Even(Math.Max(16, c.Size) * 0.6f), 0, 0, 0, 0.4f * (1 - t / life), 0, true);
            return life;
        }

        // PLACEHOLDER (to be drawn): a glow growing as it gathers.
        static void WraithGather(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(16, c.Size), p = Math.Clamp(c.Progress, 0, 1);
            Put(o, FxShape.Glow, FxRamp.Bolt, Even(R * (0.4f + 0.6f * p)), 0, 0, 0, 0.3f + 0.5f * p, 0, true);
        }

        // PLACEHOLDER (to be drawn): its going off.
        static float WraithBolt(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.2f;
            float R = Math.Max(16, c.Size);
            Put(o, FxShape.Glow, FxRamp.Bolt, Even(R * (0.5f + 0.5f * U(t, 0, 0.3f))), 0, 0, 0, 1 - t / life, 0, true);
            return life;
        }

        // PLACEHOLDER (to be drawn): what it leaves.
        static float WraithScorch(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 4f;
            Put(o, FxShape.Glow, FxRamp.Bolt, Even(Math.Max(16, c.Size) * 0.6f), 0, 0, 0, 0.4f * (1 - t / life), 0, true);
            return life;
        }
    }
}
