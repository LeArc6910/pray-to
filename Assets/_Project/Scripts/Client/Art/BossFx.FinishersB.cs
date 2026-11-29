using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The finishers' own effects of the black knight, the shrine samurai, the tide serpent, the silk mother (F2, Docs/BossFinishers.md 4; what each is told: BossFx's comment and
    // WorldView.Finisher.cs OwnOf). Each at most FinisherMost pieces and FxLayers.FinisherMostLights lights at once;
    // wide rings and floor marks Low or Ground, so the warnings and the green safe ground read through them.
    static partial class BossEffects
    {
        static bool FinishersB(BossFx fx, in BossContext c, float t, List<FxStamp> o, out float life)
        {
            switch (fx)
            {
                case BossFx.KnightGather: KnightGather(c, t, o); life = float.MaxValue; return true;
                case BossFx.KnightJudgement: life = KnightJudgement(c, t, o); return true;
                case BossFx.KnightRift: life = KnightRift(c, t, o); return true;
                case BossFx.SamuraiGather: SamuraiGather(c, t, o); life = float.MaxValue; return true;
                case BossFx.SamuraiFlash: life = SamuraiFlash(c, t, o); return true;
                case BossFx.SamuraiPetals: life = SamuraiPetals(c, t, o); return true;
                case BossFx.SerpentGather: SerpentGather(c, t, o); life = float.MaxValue; return true;
                case BossFx.SerpentTsunami: life = SerpentTsunami(c, t, o); return true;
                case BossFx.SerpentFoam: life = SerpentFoam(c, t, o); return true;
                case BossFx.SilkLegsGather: SilkLegsGather(c, t, o); life = float.MaxValue; return true;
                case BossFx.SilkLegs: life = SilkLegs(c, t, o); return true;
                case BossFx.SilkLegsVenom: life = SilkLegsVenom(c, t, o); return true;
                case BossFx.SilkWebGather: SilkWebGather(c, t, o); life = float.MaxValue; return true;
                case BossFx.SilkWebBurst: life = SilkWebBurst(c, t, o); return true;
                case BossFx.SilkWebShreds: life = SilkWebShreds(c, t, o); return true;
                default: life = 0; return false;
            }
        }

        // PLACEHOLDER (to be drawn): a glow growing as it gathers.
        static void KnightGather(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(16, c.Size), p = Math.Clamp(c.Progress, 0, 1);
            Put(o, FxShape.Glow, FxRamp.Steel, Even(R * (0.4f + 0.6f * p)), 0, 0, 0, 0.3f + 0.5f * p, 0, true);
        }

        // PLACEHOLDER (to be drawn): its going off.
        static float KnightJudgement(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.2f;
            float R = Math.Max(16, c.Size);
            Put(o, FxShape.Glow, FxRamp.Steel, Even(R * (0.5f + 0.5f * U(t, 0, 0.3f))), 0, 0, 0, 1 - t / life, 0, true);
            return life;
        }

        // PLACEHOLDER (to be drawn): what it leaves.
        static float KnightRift(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 4f;
            Put(o, FxShape.Glow, FxRamp.Steel, Even(Math.Max(16, c.Size) * 0.6f), 0, 0, 0, 0.4f * (1 - t / life), 0, true);
            return life;
        }

        // PLACEHOLDER (to be drawn): a glow growing as it gathers.
        static void SamuraiGather(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(16, c.Size), p = Math.Clamp(c.Progress, 0, 1);
            Put(o, FxShape.Glow, FxRamp.Spirit, Even(R * (0.4f + 0.6f * p)), 0, 0, 0, 0.3f + 0.5f * p, 0, true);
        }

        // PLACEHOLDER (to be drawn): its going off.
        static float SamuraiFlash(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.2f;
            float R = Math.Max(16, c.Size);
            Put(o, FxShape.Glow, FxRamp.Spirit, Even(R * (0.5f + 0.5f * U(t, 0, 0.3f))), 0, 0, 0, 1 - t / life, 0, true);
            return life;
        }

        // PLACEHOLDER (to be drawn): what it leaves.
        static float SamuraiPetals(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 4f;
            Put(o, FxShape.Glow, FxRamp.Spirit, Even(Math.Max(16, c.Size) * 0.6f), 0, 0, 0, 0.4f * (1 - t / life), 0, true);
            return life;
        }

        // PLACEHOLDER (to be drawn): a glow growing as it gathers.
        static void SerpentGather(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(16, c.Size), p = Math.Clamp(c.Progress, 0, 1);
            Put(o, FxShape.Glow, FxRamp.Cold, Even(R * (0.4f + 0.6f * p)), 0, 0, 0, 0.3f + 0.5f * p, 0, true);
        }

        // PLACEHOLDER (to be drawn): its going off.
        static float SerpentTsunami(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.2f;
            float R = Math.Max(16, c.Size);
            Put(o, FxShape.Glow, FxRamp.Cold, Even(R * (0.5f + 0.5f * U(t, 0, 0.3f))), 0, 0, 0, 1 - t / life, 0, true);
            return life;
        }

        // PLACEHOLDER (to be drawn): what it leaves.
        static float SerpentFoam(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 4f;
            Put(o, FxShape.Glow, FxRamp.Cold, Even(Math.Max(16, c.Size) * 0.6f), 0, 0, 0, 0.4f * (1 - t / life), 0, true);
            return life;
        }

        // PLACEHOLDER (to be drawn): a glow growing as it gathers.
        static void SilkLegsGather(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(16, c.Size), p = Math.Clamp(c.Progress, 0, 1);
            Put(o, FxShape.Glow, FxRamp.Spirit, Even(R * (0.4f + 0.6f * p)), 0, 0, 0, 0.3f + 0.5f * p, 0, true);
        }

        // PLACEHOLDER (to be drawn): its going off.
        static float SilkLegs(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.2f;
            float R = Math.Max(16, c.Size);
            Put(o, FxShape.Glow, FxRamp.Spirit, Even(R * (0.5f + 0.5f * U(t, 0, 0.3f))), 0, 0, 0, 1 - t / life, 0, true);
            return life;
        }

        // PLACEHOLDER (to be drawn): what it leaves.
        static float SilkLegsVenom(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 4f;
            Put(o, FxShape.Glow, FxRamp.Spirit, Even(Math.Max(16, c.Size) * 0.6f), 0, 0, 0, 0.4f * (1 - t / life), 0, true);
            return life;
        }

        // PLACEHOLDER (to be drawn): a glow growing as it gathers.
        static void SilkWebGather(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(16, c.Size), p = Math.Clamp(c.Progress, 0, 1);
            Put(o, FxShape.Glow, FxRamp.Spirit, Even(R * (0.4f + 0.6f * p)), 0, 0, 0, 0.3f + 0.5f * p, 0, true);
        }

        // PLACEHOLDER (to be drawn): its going off.
        static float SilkWebBurst(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.2f;
            float R = Math.Max(16, c.Size);
            Put(o, FxShape.Glow, FxRamp.Spirit, Even(R * (0.5f + 0.5f * U(t, 0, 0.3f))), 0, 0, 0, 1 - t / life, 0, true);
            return life;
        }

        // PLACEHOLDER (to be drawn): what it leaves.
        static float SilkWebShreds(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 4f;
            Put(o, FxShape.Glow, FxRamp.Spirit, Even(Math.Max(16, c.Size) * 0.6f), 0, 0, 0, 0.4f * (1 - t / life), 0, true);
            return life;
        }
    }
}
