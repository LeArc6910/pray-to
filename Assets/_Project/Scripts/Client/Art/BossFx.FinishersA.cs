using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The finishers' own effects of the cave warden, the antlion, the crystal queen, the mad general (F2, Docs/BossFinishers.md 4; what each is told: BossFx's comment and
    // WorldView.Finisher.cs OwnOf). Each at most FinisherMost pieces and FxLayers.FinisherMostLights lights at once;
    // wide rings and floor marks Low or Ground, so the warnings and the green safe ground read through them.
    static partial class BossEffects
    {
        static bool FinishersA(BossFx fx, in BossContext c, float t, List<FxStamp> o, out float life)
        {
            switch (fx)
            {
                case BossFx.WardenGather: WardenGather(c, t, o); life = float.MaxValue; return true;
                case BossFx.WardenBurst: life = WardenBurst(c, t, o); return true;
                case BossFx.WardenScorch: life = WardenScorch(c, t, o); return true;
                case BossFx.AntlionGather: AntlionGather(c, t, o); life = float.MaxValue; return true;
                case BossFx.AntlionMaw: life = AntlionMaw(c, t, o); return true;
                case BossFx.AntlionFunnel: life = AntlionFunnel(c, t, o); return true;
                case BossFx.QueenGather: QueenGather(c, t, o); life = float.MaxValue; return true;
                case BossFx.QueenStars: life = QueenStars(c, t, o); return true;
                case BossFx.QueenBloom: life = QueenBloom(c, t, o); return true;
                case BossFx.GeneralGather: GeneralGather(c, t, o); life = float.MaxValue; return true;
                case BossFx.GeneralVolley: life = GeneralVolley(c, t, o); return true;
                case BossFx.GeneralEmbers: life = GeneralEmbers(c, t, o); return true;
                default: life = 0; return false;
            }
        }

        // PLACEHOLDER (to be drawn): a glow growing as it gathers.
        static void WardenGather(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(16, c.Size), p = Math.Clamp(c.Progress, 0, 1);
            Put(o, FxShape.Glow, FxRamp.Fire, Even(R * (0.4f + 0.6f * p)), 0, 0, 0, 0.3f + 0.5f * p, 0, true);
        }

        // PLACEHOLDER (to be drawn): its going off.
        static float WardenBurst(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.2f;
            float R = Math.Max(16, c.Size);
            Put(o, FxShape.Glow, FxRamp.Fire, Even(R * (0.5f + 0.5f * U(t, 0, 0.3f))), 0, 0, 0, 1 - t / life, 0, true);
            return life;
        }

        // PLACEHOLDER (to be drawn): what it leaves.
        static float WardenScorch(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 4f;
            Put(o, FxShape.Glow, FxRamp.Fire, Even(Math.Max(16, c.Size) * 0.6f), 0, 0, 0, 0.4f * (1 - t / life), 0, true);
            return life;
        }

        // PLACEHOLDER (to be drawn): a glow growing as it gathers.
        static void AntlionGather(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(16, c.Size), p = Math.Clamp(c.Progress, 0, 1);
            Put(o, FxShape.Glow, FxRamp.Sand, Even(R * (0.4f + 0.6f * p)), 0, 0, 0, 0.3f + 0.5f * p, 0, true);
        }

        // PLACEHOLDER (to be drawn): its going off.
        static float AntlionMaw(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.2f;
            float R = Math.Max(16, c.Size);
            Put(o, FxShape.Glow, FxRamp.Sand, Even(R * (0.5f + 0.5f * U(t, 0, 0.3f))), 0, 0, 0, 1 - t / life, 0, true);
            return life;
        }

        // PLACEHOLDER (to be drawn): what it leaves.
        static float AntlionFunnel(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 4f;
            Put(o, FxShape.Glow, FxRamp.Sand, Even(Math.Max(16, c.Size) * 0.6f), 0, 0, 0, 0.4f * (1 - t / life), 0, true);
            return life;
        }

        // PLACEHOLDER (to be drawn): a glow growing as it gathers.
        static void QueenGather(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(16, c.Size), p = Math.Clamp(c.Progress, 0, 1);
            Put(o, FxShape.Glow, FxRamp.Crystal, Even(R * (0.4f + 0.6f * p)), 0, 0, 0, 0.3f + 0.5f * p, 0, true);
        }

        // PLACEHOLDER (to be drawn): its going off.
        static float QueenStars(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.2f;
            float R = Math.Max(16, c.Size);
            Put(o, FxShape.Glow, FxRamp.Crystal, Even(R * (0.5f + 0.5f * U(t, 0, 0.3f))), 0, 0, 0, 1 - t / life, 0, true);
            return life;
        }

        // PLACEHOLDER (to be drawn): what it leaves.
        static float QueenBloom(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 4f;
            Put(o, FxShape.Glow, FxRamp.Crystal, Even(Math.Max(16, c.Size) * 0.6f), 0, 0, 0, 0.4f * (1 - t / life), 0, true);
            return life;
        }

        // PLACEHOLDER (to be drawn): a glow growing as it gathers.
        static void GeneralGather(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(16, c.Size), p = Math.Clamp(c.Progress, 0, 1);
            Put(o, FxShape.Glow, FxRamp.Fire, Even(R * (0.4f + 0.6f * p)), 0, 0, 0, 0.3f + 0.5f * p, 0, true);
        }

        // PLACEHOLDER (to be drawn): its going off.
        static float GeneralVolley(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.2f;
            float R = Math.Max(16, c.Size);
            Put(o, FxShape.Glow, FxRamp.Fire, Even(R * (0.5f + 0.5f * U(t, 0, 0.3f))), 0, 0, 0, 1 - t / life, 0, true);
            return life;
        }

        // PLACEHOLDER (to be drawn): what it leaves.
        static float GeneralEmbers(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 4f;
            Put(o, FxShape.Glow, FxRamp.Fire, Even(Math.Max(16, c.Size) * 0.6f), 0, 0, 0, 0.4f * (1 - t / life), 0, true);
            return life;
        }
    }
}
