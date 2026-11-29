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

        // ---- the cave warden · 핵 폭주 ----

        // The core running away in its chest. The rock over it splits (short glowing cracks out of the core, cold at
        // first), the core swells from orange to white, and stone dust and chips are drawn into it from Size out;
        // rings close on it under the warnings. At the end it throbs. Drawn round the heart.
        static void WardenGather(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(24, c.Size), p = Math.Clamp(c.Progress, 0, 1);
            float feet = -0.25f * R;
            bool throb = p > 0.8f;
            float beat = throb ? 0.5f + 0.5f * Sin(t * 1400) : 0;
            Put(o, FxShape.Glow, FxRamp.Fire, Even(R * (0.6f + 0.6f * p)), 0, 0, feet, 0.25f + 0.45f * p, 0, true);
            // Rings closing on the core, under the warnings.
            for (int k = 0; k < 2; k++)
            {
                float u = (t * 0.8f + 0.5f * k) % 1f;
                int from = o.Count;
                Put(o, FxShape.Broken, FxRamp.Fire, Even(2 * R * (1 - u) * (1 - u) + 12), SkillFxArt.BrokenFrame(1, 4, (int)(t * 5) + 3 * k), 0, 0,
                    Math.Min(1, 3 * u) * (0.25f + 0.35f * p));
                Lower(o, from);
            }
            // Dust drawn in low over the floor.
            for (int i = 0; i < 6; i++)
            {
                float u = (t * 0.5f + Rnd(c.Seed, i, 110)) % 1f;
                float angle = Rnd(c.Seed, i, 111) * 360, far = R * 0.95f * (1 - u) + 6;
                PutLow(o, FxShape.Smoke, FxRamp.Dust, Even(12 - 6 * u), Math.Min(3, (int)((1 - u) * 4)), Cos(angle) * far, feet * (1 - u) + Sin(angle) * far * 0.6f,
                    Math.Min(1, 4 * u) * (0.35f + 0.35f * p));
            }
            // Chips of stone spiralling in, each with its streak of dust; they glow as they near the core.
            int chips = 9 + (int)(11 * p);
            for (int i = 0; i < chips; i++)
            {
                float speed = 0.5f + 0.35f * Rnd(c.Seed, i, 112);
                float u = (t * speed + Rnd(c.Seed, i, 113)) % 1f;
                float turn = Rnd(c.Seed, i, 114) * 360;
                (float x, float y) = Spiral(R, turn, u);
                (float bx, float by) = Spiral(R, turn, u - 0.06f);
                float alpha = Math.Min(1, 4 * u) * (0.6f + 0.4f * p);
                float heading = (float)(Math.Atan2(y - by, x - bx) * 180 / Math.PI);
                bool hot = u > 0.75f;
                Put(o, FxShape.Streak, hot ? FxRamp.Fire : FxRamp.Dust, Even(6 + 8 * (1 - u)), 1, (x + bx) / 2, (y + by) / 2, 0.6f * alpha, heading);
                if (hot) Put(o, FxShape.Dot, FxRamp.Fire, 2, 2, x, y, alpha);
                else Put(o, FxShape.Chunk, FxRamp.Dust, 3 + (i % 3), 4 + (i & 3), x, y, alpha);
            }
            // Grit straight in between them.
            int grit = 6 + (int)(8 * p);
            for (int i = 0; i < grit; i++)
            {
                float u = (t * (1 + 0.6f * Rnd(c.Seed, i, 115)) + Rnd(c.Seed, i, 116)) % 1f;
                float angle = Rnd(c.Seed, i, 117) * 360, far = R * 0.85f * (1 - u) * (1 - u) + 7;
                Put(o, FxShape.Dot, u > 0.7f ? FxRamp.Fire : FxRamp.Dust, 1 + (i & 1), u > 0.7f ? 2 : 3, Cos(angle) * far, Sin(angle) * far * 0.85f, Math.Min(1, 3 * u) * (0.5f + 0.4f * p));
            }
            // The chest splitting: cracks out of the core, longer and hotter as it fills.
            int heat = p < 0.35f ? 2 : p < 0.7f ? 1 : 0;
            for (int i = 0; i < 5; i++)
            {
                float angle = (i + 0.2f + 0.6f * Rnd(c.Seed, i, 118)) / 5 * 360;
                int length = SkillFxArt.Step4(R * (0.12f + 0.3f * p) * (0.7f + 0.3f * Rnd(c.Seed, i, 119)));
                Put(o, FxShape.Crack, FxRamp.Fire, length, SkillFxArt.SplitFrame(i + c.Seed, heat), Cos(angle) * (length / 2f + 2), Sin(angle) * (length / 2f + 2), 0.6f + 0.4f * p, angle);
            }
            // The core: an orange shell, a core going white, a glint; at the end a ring throbbing off it.
            Put(o, FxShape.Lump, FxRamp.Fire, Even(7 + 11 * p + 2 * beat), 2 * 4 + ((int)(t * 12) & 3), 0, 0, 0.6f + 0.3f * p);
            Put(o, FxShape.Lump, FxRamp.Fire, Even(3 + 9 * p * p + 2 * beat), (p > 0.5f ? 0 : 4) + ((int)(t * 16) & 3), 0, 0, 0.75f + 0.25f * p);
            Put(o, FxShape.Glint, FxRamp.Fire, Odd(6 + 18 * p + 4 * beat), p > 0.6f ? 2 : 1, 0, 0, 0.5f + 0.5f * p);
            if (throb)
            {
                float u = (t * 2.5f) % 1f;
                int from = o.Count;
                Put(o, FxShape.Shock, FxRamp.Fire, Even(R * (0.3f + 0.5f * u)), u < 0.5f ? 0 : 1, 0, 0, 0.8f * (1 - u));
                Lower(o, from);
                FxLayers.Light(o, FxRamp.Fire, R * 0.5f, 0.5f + 0.4f * beat, 0, 0, 3);
            }
            FxLayers.Light(o, FxRamp.Fire, R * (0.5f + 0.5f * p), 0.35f + 0.45f * p, 0, 0, p > 0.7f ? 2 : 1);
        }

        // The core let go, from the feet out over the whole arena (Size). A ball at the heart; three thin rings of
        // light run out one after another (low: the pillars' green shade reads over them) with thin rays between;
        // the chest's rock is thrown; then stones rain down over the arena, each on its shadow, and leave dust.
        static float WardenBurst(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.7f;
            float R = Math.Max(48, c.Size), heart = 0.11f * R;
            if (t < 0.06f) FxLayers.Light(o, FxRamp.Fire, R * 1.2f, 1, 0, heart, 3);
            FxLayers.Light(o, FxRamp.Fire, R * 0.8f, 0.9f * U(1.2f - t, 0, 0.9f), 0, heart);
            Put(o, FxShape.Glow, FxRamp.Fire, Even(R * (0.5f + 0.5f * Out(U(t, 0, 0.2f)))), 0, 0, 0, 0.75f * U(1.2f - t, 0, 0.8f), 0, true);
            FxLayers.Scorch(o, t, 0.12f, life, R * 0.22f, c.Seed);
            // Three rings: a thin bright edge and a broken one just behind it, all the way out.
            for (int ring = 0; ring < 3; ring++)
            {
                float u = (t - 0.18f * ring) / 0.62f;
                if (u < 0 || u >= 1) continue;
                float wide = 2 * R * (0.12f + 0.92f * Out(u)), fade = 1 - u * u;
                int from = o.Count;
                Put(o, FxShape.Edge, FxRamp.Fire, Even(wide), ring == 0 ? 2 : 1, 0, heart * (1 - u), (0.85f - 0.12f * ring) * fade);
                Put(o, FxShape.Broken, FxRamp.Fire, Even(wide * 0.93f), SkillFxArt.BrokenFrame(1, 6 + ring, (int)(t * 10) + ring), 0, heart * (1 - u), 0.5f * fade);
                if (ring == 0) Put(o, FxShape.Shock, FxRamp.Fire, Even(wide * 0.97f), u < 0.3f ? 0 : u < 0.55f ? 1 : u < 0.8f ? 2 : 3, 0, heart * (1 - u), 0.7f * fade);
                Lower(o, from);
            }
            // Thin rays out of the core, running with the first ring.
            if (t < 0.5f)
            {
                float u = t / 0.5f;
                for (int i = 0; i < 16; i++)
                {
                    float angle = (i + 0.6f * Rnd(c.Seed, i, 120)) / 16 * 360, far = R * (0.12f + (0.55f + 0.4f * Rnd(c.Seed, i, 121)) * Out(u));
                    Put(o, FxShape.Streak, FxRamp.Fire, Even(14 + 18 * (1 - u)), (i & 3) == 0 ? 2 : 1, Cos(angle) * far, heart + Sin(angle) * far * 0.9f, 0.85f * (1 - u), angle);
                }
            }
            FxLayers.Ball(o, FxRamp.Fire, t, 0, R * 0.2f, c.Seed & 3, 0, heart);
            if (t < 0.12f) Put(o, FxShape.Glint, FxRamp.Fire, Odd(R * 0.5f * (1 - t / 0.12f) + 9), 2, 0, heart);
            FxLayers.Pall(o, t, 0.28f, R * 0.16f, 0, heart + 3, 0.5f);
            // The chest's rock thrown off it, and sparks.
            FxLayers.Rubble(o, FxRamp.Dust, 8, t, 0.03f, R * 0.3f, c.Seed, 0, heart);
            FxLayers.Embers(o, FxRamp.Fire, 14, t, 0.03f, R * 0.4f, c.Seed, 0, heart, 360, 0, 0.5f);
            // Stones raining over the arena: a shadow that grows where each will land, the stone with dust behind
            // it, then a puff and two chips where it struck.
            for (int i = 0; i < 22; i++)
            {
                float lands = 0.32f + 0.045f * i + 0.1f * Rnd(c.Seed, i, 122), own = t - lands;
                float angle = (i * 137.5f + 40 * Rnd(c.Seed, i, 123)) % 360, far = R * (0.22f + 0.7f * (float)Math.Sqrt((i + 0.5f) / 22));
                bool big = i % 3 == 0;
                float x = Cos(angle) * far, y = Sin(angle) * far * 0.9f;
                if (own < -0.3f || own >= 0.45f) continue;
                if (own < 0)
                {
                    float fall = -own / 0.3f;
                    float high = y + 3 + fall * fall * 100;
                    Put(o, FxShape.Shadow, FxRamp.Smoke, Even((big ? 6 : 3) + 6 * (1 - fall)), 0, x, y - 1, 0.3f + 0.4f * (1 - fall), 0, true);
                    Put(o, FxShape.Streak, FxRamp.Dust, big ? 20 : 14, big ? 2 : 1, x, high + (big ? 14 : 10), 0.55f, -90);
                    if (big) Put(o, FxShape.Chunk, FxRamp.Dust, 6, 4 + ((i + 1) & 3), x + 3, high + 3);
                    Put(o, FxShape.Chunk, FxRamp.Dust, big ? 6 : 4 + (i & 1), 4 + (i & 3), x, high);
                }
                else
                {
                    float u = own / 0.45f;
                    PutLow(o, FxShape.Smoke, FxRamp.Dust, Even((big ? 12 : 8) + 8 * u), Math.Min(3, (int)(u * 4)), x, y + 2 + 4 * u, 0.8f * (1 - u));
                    if (big && u < 0.25f) Put(o, FxShape.Glint, FxRamp.Dust, 9, 0, x, y + 1, 1 - 4 * u);
                    for (int k = -1; k <= 1; k += 2)
                        Put(o, FxShape.Chunk, FxRamp.Dust, big ? 4 : 3, 4 + ((i + k) & 3), x + k * (3 + (big ? 13 : 9) * Out(u)), y + (big ? 30 : 22) * u * (1 - u), 1 - u * u);
                }
            }
            // Dust hanging over the middle at the end.
            int smoke = o.Count;
            FxLayers.Plumes(o, 4, t, 0.8f, R * 0.25f, c.Seed, 0, heart, 0.7f);
            Lower(o, smoke);
            return life;
        }

        // What it leaves round its feet: soot burnt outward in rays (glowing at first, then dull, then cold), the
        // core cooling in its chest from white to dark, stones lying where they fell, dust settling.
        static float WardenScorch(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 5f;
            float R = Math.Max(24, c.Size), heart = 0.17f * R;
            float fade = U(life - t, 0, 1), open = Out(U(t, 0, 0.2f));
            Put(o, FxShape.Scorch, FxRamp.Smoke, SkillFxArt.Step4(R * 0.75f), 4 + (c.Seed & 3), 0, 0, 0.7f * U(t, 0, 0.4f) * fade, 0, true);
            if (t < 2.2f) Put(o, FxShape.Glow, FxRamp.Fire, Even(R * 1.1f), 0, 0, 0, 0.6f * U(2.2f - t, 0, 1.6f) * open, 0, true);
            // The rays: long ones all round, a shorter one between each pair, every one starting a little off the middle.
            for (int i = 0; i < 18; i++)
            {
                bool minor = (i & 1) == 1;
                float angle = (i + 0.4f * Rnd(c.Seed, i, 124)) / 18 * 360;
                float reach = R * (minor ? 0.28f + 0.14f * Rnd(c.Seed, i, 125) : 0.48f + 0.3f * Rnd(c.Seed, i, 125)), root = R * (minor ? 0.34f : 0.2f);
                int length = SkillFxArt.Step4(reach * open);
                float late = minor ? -0.4f : 0.5f * Rnd(c.Seed, i, 126);
                int cooled = t < 0.7f + late ? 0 : t < 2.0f + late ? 1 : 2;
                Put(o, FxShape.Crack, FxRamp.Fire, length, SkillFxArt.SplitFrame(i + c.Seed, cooled), Cos(angle) * (root + length / 2f), Sin(angle) * (root + length / 2f) * 0.92f,
                    (minor ? 0.7f : 0.9f) * fade, angle, true);
                // A cinder winking at its end while it is still warm.
                if (!minor && cooled < 2 && (((int)(t * 5) + i * 3) % 4) != 0)
                    Put(o, FxShape.Dot, FxRamp.Fire, 1 + ((i >> 1) & 1), cooled == 0 ? 3 : 2, Cos(angle) * (root + length), Sin(angle) * (root + length) * 0.92f, 0.9f * fade);
            }
            // Stones lying where they fell.
            for (int i = 0; i < 9; i++)
            {
                float angle = Rnd(c.Seed, i, 127) * 360, far = R * (0.3f + 0.65f * Rnd(c.Seed, i, 128));
                Put(o, FxShape.Shadow, FxRamp.Smoke, 6, 0, Cos(angle) * far, Sin(angle) * far * 0.9f - 2, 0.5f * fade * open, 0, true);
                Put(o, FxShape.Chunk, FxRamp.Dust, 3 + (i % 3), 4 + (i & 3), Cos(angle) * far, Sin(angle) * far * 0.9f, fade * open);
            }
            // The core cooling: white, yellow, orange, dull, dark; a glint while it is white, a last pulse now and then.
            if (t < 3.8f)
            {
                float cool = t / 3.8f;
                int shade = Math.Min(4, (int)(cool * 5));
                float pulse = 0.5f + 0.5f * Sin(t * 360 / (0.6f + cool));
                Put(o, FxShape.Lump, FxRamp.Fire, Even(14 - 4 * cool), Math.Min(4, shade + 1) * 4 + ((int)(t * 6) & 3), 0, heart, 0.7f * U(3.8f - t, 0, 0.6f));
                Put(o, FxShape.Lump, FxRamp.Fire, Even(9 - 4 * cool + pulse * (1 - cool)), shade * 4 + ((int)(t * 8) & 3), 0, heart, U(3.8f - t, 0, 0.6f));
                if (cool < 0.35f) Put(o, FxShape.Glint, FxRamp.Fire, Odd(13 - 20 * cool), 1, 0, heart, 1 - cool / 0.35f);
            }
            // Dust lifting off it (under the warnings) and grit settling all the while.
            for (int i = 0; i < 4; i++)
            {
                float u = (t * 0.4f + Rnd(c.Seed, i, 129)) % 1f, strength = U(t, 0.1f, 0.6f) * U(3.6f - t, 0, 1);
                if (strength <= 0) continue;
                PutLow(o, FxShape.Plume, FxRamp.Dust, Even(8 + 8 * u), Math.Min(5, 1 + (int)(u * 5)), (Rnd(c.Seed, i, 130) - 0.5f) * R * 1.1f + 3 * Sin(t * 50 + i * 90),
                    (Rnd(c.Seed, i, 131) - 0.5f) * R * 0.6f + u * 26, 0.6f * strength * (1 - 0.6f * u));
            }
            for (int i = 0; i < 12; i++)
            {
                float u = (t * 0.3f + Rnd(c.Seed, i, 132)) % 1f;
                float x = (Rnd(c.Seed, i, 133) - 0.5f) * R * 1.6f + 4 * Sin(t * 55 + i * 37);
                float y = (Rnd(c.Seed, i, 134) - 0.5f) * R * 1.1f + 22 * (1 - u);
                Put(o, FxShape.Dot, (i & 3) == 0 && t < 2 ? FxRamp.Fire : FxRamp.Dust, 1 + (i & 1), 2, x, y, fade * Math.Min(1, 4 * u) * Math.Min(1, 3 * (1 - u)));
            }
            FxLayers.Light(o, FxRamp.Fire, R * 0.7f, 0.55f * U(2.6f - t, 0, 2.6f), 0, heart);
            return life;
        }

        // ---- the antlion · 개미지옥의 입 ----

        // Where the jaw's k-th of n lumps is: side -1 or 1, R the pit's radius, open 0 shut to 1 wide, risen 0 under
        // the sand to 1 standing. The two together are a pair of pincers, bowed out and meeting at their tips.
        static (float, float) AntlionJaw(float R, int side, float along, float open, float risen)
        {
            float root = 0.42f * R, tip = R * (0.03f + 0.62f * open);
            float x = root + (tip - root) * along + R * 0.3f * Sin(180 * along) * (0.6f + 0.4f * open);
            return (side * x, R * (-0.1f + 1.15f * along * risen));
        }

        // The pair of jaws: dark lumps tapering to a point, a paler row along their inner edge, teeth turned in.
        static void AntlionJaws(List<FxStamp> o, float R, float open, float risen, float t, float alpha, bool shadow)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                const int lumps = 7;
                for (int k = 0; k < lumps; k++)
                {
                    float along = (k + 0.5f) / lumps;
                    if (!shadow && along > risen + 0.1f) continue;
                    (float x, float y) = AntlionJaw(R, side, along, open, shadow ? 0.6f : risen);
                    float thick = Math.Max(4, R * (0.3f - 0.2f * along));
                    if (shadow)
                    {
                        // Seen through the sand from above: flat, dark, on the floor.
                        Put(o, FxShape.Lump, FxRamp.Smoke, Even(thick), 3 * 4 + (k & 3), x, y - R * 0.25f, alpha, 0, true);
                        continue;
                    }
                    Put(o, FxShape.Lump, FxRamp.Gold, Even(thick), 4 * 4 + ((k + (int)(t * 8)) & 3), x, y, alpha);
                    Put(o, FxShape.Lump, FxRamp.Gold, Even(thick * 0.6f), (k < 5 ? 3 : 2) * 4 + (k & 3), x - side * thick * 0.14f, y + thick * 0.1f, alpha);
                    Put(o, FxShape.Lump, FxRamp.Sand, Math.Max(2, Even(thick * 0.28f)), 1 * 4 + (k & 3), x - side * thick * 0.24f, y + thick * 0.2f, alpha);
                    // A tooth turned in from every lump but the root and the tip.
                    if (k >= 1 && k <= 5)
                        Put(o, FxShape.Shard, FxRamp.Sand, Even(R * (0.2f - 0.02f * k)), 0, x - side * (thick * 0.5f + R * 0.06f), y - 1, alpha, side > 0 ? 190 : -10);
                }
                // The point.
                if (shadow || risen > 0.85f)
                {
                    (float x, float y) = AntlionJaw(R, side, 1, open, shadow ? 0.6f : risen);
                    (float bx, float by) = AntlionJaw(R, side, 0.86f, open, shadow ? 0.6f : risen);
                    float heading = (float)(Math.Atan2(y - by, x - bx) * 180 / Math.PI);
                    if (shadow) Put(o, FxShape.Shard, FxRamp.Smoke, Even(R * 0.26f), 0, x, y - R * 0.25f, alpha, heading, true);
                    else Put(o, FxShape.Shard, FxRamp.Sand, Even(R * 0.3f), 2, x, y, alpha, heading);
                }
            }
        }

        // The whole arena's sand turning into the middle (Size the arena's radius): grains running round and in along
        // arms, faster as it fills, broken rings turning on the floor; in the middle the sand darkens and sinks and
        // the shadow of the jaws opens under it. All of it on the floor or low: the safe ground outside reads over it.
        static void AntlionGather(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(48, c.Size), p = Math.Clamp(c.Progress, 0, 1);
            float pit = R * 0.44f;
            // The floor: sand washed toward the middle, the dark of the pit growing.
            Put(o, FxShape.Glow, FxRamp.Sand, Even(R * (0.8f + 0.5f * p)), 0, 0, 0, 0.25f + 0.3f * p, 0, true);
            Put(o, FxShape.Scorch, FxRamp.Smoke, SkillFxArt.Step4(2 * pit * (0.35f + 0.6f * p)), 4 + (c.Seed & 3), 0, 0, 0.3f + 0.45f * p, 0, true);
            // Rings turning, each the other way from the one outside it, closing a little.
            for (int k = 0; k < 4; k++)
            {
                float u = (t * 0.25f + k / 4f) % 1f;
                int turn = (int)(t * (5 + 6 * p)) * ((k & 1) == 0 ? 1 : -1) + 2 * k;
                Put(o, FxShape.Broken, FxRamp.Sand, Even(2 * R * (1 - 0.72f * u)), SkillFxArt.BrokenFrame(u < 0.5f ? 1 : 2, 4 + (k & 3), turn & 7), 0, 0,
                    Math.Min(1, 4 * u) * Math.Min(1, 4 * (1 - u)) * (0.3f + 0.4f * p), 0, true);
            }
            // The jaws' shadow under the sand, opening.
            if (p > 0.25f) AntlionJaws(o, pit * 0.9f, 0.15f + 0.85f * U(p, 0.25f, 0.95f), 1, t, 0.35f + 0.5f * U(p, 0.25f, 0.9f), true);
            // Grains along five arms that wind into the middle, running down them; thin lines of sand between.
            int from = o.Count;
            int grains = 40 + (int)(40 * p);
            for (int i = 0; i < grains; i++)
            {
                float speed = (0.2f + 0.15f * Rnd(c.Seed, i, 140)) * (1 + 1.2f * p);
                float u = (t * speed + Rnd(c.Seed, i, 141)) % 1f;
                float far = R * (1 - 0.88f * u);
                float angle = (i % 5) * 72 + 14 * (Rnd(c.Seed, i, 143) - 0.5f) + 250 * u + t * 25;
                Put(o, FxShape.Grains, FxRamp.Sand, 12 + 6 * (i & 1) + (int)(8 * u), (int)(t * 14) + i, Cos(angle) * far, Sin(angle) * far * 0.92f,
                    Math.Min(1, 6 * u) * Math.Min(1, 6 * (1 - u)) * (0.55f + 0.45f * p), angle + 125);
            }
            for (int i = 0; i < 20; i++)
            {
                float u = (t * (0.3f + 0.5f * p) + i * 0.05f + 0.3f * Rnd(c.Seed, i, 142)) % 1f;
                float far = R * (1 - 0.88f * u);
                float angle = (i % 5) * 72 + 36 + 250 * u + t * 25;
                Put(o, FxShape.Streak, FxRamp.Sand, Even(26 - 12 * u), 1, Cos(angle) * far, Sin(angle) * far * 0.92f, Math.Min(1, 6 * u) * Math.Min(1, 4 * (1 - u)) * (0.3f + 0.4f * p), angle + 125);
            }
            // Dust creeping in off the edge.
            for (int i = 0; i < 8; i++)
            {
                float u = (t * 0.35f + Rnd(c.Seed, i, 144)) % 1f;
                float angle = (i + Rnd(c.Seed, i, 145)) / 8 * 360 + 40 * u, far = R * (0.98f - 0.5f * u);
                Put(o, FxShape.Smoke, FxRamp.Sand, Even(10 + 6 * u), Math.Min(3, 1 + (int)(u * 3)), Cos(angle) * far, Sin(angle) * far * 0.92f, 0.5f * Math.Min(1, 4 * u) * (1 - u) * (0.5f + 0.5f * p));
            }
            Lower(o, from);
            // The middle sinking at the end: sand pouring over its lip.
            if (p > 0.6f)
            {
                float sink = U(p, 0.6f, 1);
                for (int i = 0; i < 10; i++)
                {
                    float angle = i * 36 + 60 * t, u = (t * 1.6f + i * 0.37f) % 1f, far = pit * (0.75f - 0.45f * u) * (0.5f + 0.5f * sink);
                    Put(o, FxShape.Grains, FxRamp.Sand, 10, (int)(t * 14) + i, Cos(angle) * far, Sin(angle) * far * 0.9f, sink * (1 - u), angle + 180, true);
                }
            }
            FxLayers.Light(o, FxRamp.Sand, R * (0.3f + 0.3f * p), 0.3f + 0.4f * p);
        }

        // The middle falls in and the jaws come up out of it and shut (Size the pit's radius): a dark hole, sand
        // running in over its lip; the pincers rise wide, snap shut over the middle with a glint, a ring and a
        // fountain of sand, stand a moment, and sink back under dust.
        static float AntlionMaw(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.5f, shut = 0.4f, sink = 0.95f;
            float R = Math.Max(24, c.Size);
            float risen = t < sink ? Out(U(t, 0.03f, 0.26f)) : 1 - U(t, sink, 1.3f);
            float open = t < 0.28f ? 1 : t < shut ? 1 - (t - 0.28f) / (shut - 0.28f) * (t - 0.28f) / (shut - 0.28f) : 0;
            float left = U(life - t, 0, 0.35f);
            // The hole and the sand going into it.
            Put(o, FxShape.Scorch, FxRamp.Smoke, SkillFxArt.Step4(2 * R * (0.5f + 0.42f * Out(U(t, 0, 0.15f)))), 4 + (c.Seed & 3), 0, 0, 0.85f * left, 0, true);
            Put(o, FxShape.Broken, FxRamp.Sand, Even(2 * R * (1 - 0.2f * U(t, 0, life))), SkillFxArt.BrokenFrame(2, 5, (int)(t * 12)), 0, 0, 0.8f * left, 0, true);
            for (int i = 0; i < 12; i++)
            {
                float u = SkillFx.Frac(t * 2.2f + i * 0.29f), angle = i * 30 + 90 * t, far = R * (1 - 0.6f * u);
                Put(o, FxShape.Grains, FxRamp.Sand, 12, (int)(t * 14) + i, Cos(angle) * far, Sin(angle) * far * 0.9f, left * Math.Min(1, 5 * u) * (1 - u), angle + 150, true);
            }
            if (t < 0.06f) FxLayers.Light(o, FxRamp.Sand, R * 1.6f, 0.9f, 0, 0, 3);
            // Sand thrown off its back as it breaks the floor, low and wide.
            for (int i = 0; i < 10; i++)
            {
                float own = 0.4f + 0.15f * Rnd(c.Seed, i, 150), u = (t - 0.02f) / own;
                if (u < 0 || u >= 1) continue;
                float dir = i < 5 ? 150 - 12 * i : 30 + 12 * (i - 5);
                Put(o, FxShape.Grains, FxRamp.Sand, 12 + 4 * (i & 1), (int)(t * 14) + i, Cos(dir) * R * 1.05f * Out(u), 2 + Sin(dir) * 30 * Out(u) - 26 * u * u, 1 - u * u, u < 0.55f ? dir : -dir);
            }
            Dust(o, FxRamp.Sand, 8, t, 0.02f, R * 0.7f, R * 0.45f, c.Seed, 0, 360, 0.6f);
            // The jaws.
            if (risen > 0.05f) AntlionJaws(o, R, open, risen, t, 1, false);
            // Shut: a glint where the points meet, a ring over the floor, sand fountaining up between them.
            float snap = t - shut;
            if (snap >= 0)
            {
                float top = R * 1.05f;
                if (snap < 0.14f)
                {
                    Put(o, FxShape.Glint, FxRamp.Sand, Odd(R * 0.9f * (1 - snap / 0.14f) + 9), 2, 0, top);
                    Put(o, FxShape.Lump, FxRamp.Sand, Even(R * 0.3f * (1 - snap / 0.14f) + 4), (int)(t * 30) & 3, 0, top);
                    FxLayers.Light(o, FxRamp.Sand, R * 1.8f, 1 - snap / 0.14f, 0, top * 0.5f, 3);
                }
                int from = o.Count;
                FxLayers.Shock(o, FxRamp.Sand, t, shut, R * 0.95f, 0, 0, 0.36f);
                FxLayers.Shock(o, FxRamp.Sand, t, shut + 0.1f, R * 0.6f, 0, 0, 0.3f);
                Lower(o, from);
                for (int i = 0; i < 14; i++)
                {
                    float own = 0.45f + 0.2f * Rnd(c.Seed, i, 151), u = snap / own;
                    if (u >= 1) continue;
                    float dir = 90 + ((i + 0.5f) / 14 - 0.5f) * 150;
                    Put(o, FxShape.Grains, FxRamp.Sand, 12 + 4 * (i & 1), (int)(t * 14) + i, Cos(dir) * R * 0.95f * Out(u), top * 0.6f + Sin(dir) * (30 + 14 * Rnd(c.Seed, i, 152)) * Out(u) - 34 * u * u,
                        1 - u * u, u < 0.5f ? dir : -dir);
                }
                FxLayers.Rubble(o, FxRamp.Sand, 6, t, shut, R * 0.8f, c.Seed + 2);
                FxLayers.Embers(o, FxRamp.Sand, 10, t, shut, R * 0.7f, c.Seed, 0, top, 360, 0, 0.4f);
            }
            // Dust over it as it goes back under.
            if (t > sink - 0.1f) Dust(o, FxRamp.Sand, 7, t, sink - 0.1f, R * 0.25f, R * 0.5f, c.Seed + 5, 0, 360, 0.6f);
            FxLayers.Light(o, FxRamp.Sand, R * 1.1f, 0.6f * U(1.2f - t, 0, 0.8f));
            return life;
        }

        // What it leaves in the middle: a funnel in the sand (rings one inside another turning slowly opposite ways,
        // darker toward the middle, sand still trickling down them) that fills in; grains of sand hanging in the air.
        static float AntlionFunnel(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 5f;
            float R = Math.Max(24, c.Size);
            float fade = U(life - t, 0, 1.2f), open = Out(U(t, 0, 0.3f)), fill = U(t, 2.5f, life);
            Put(o, FxShape.Wash, FxRamp.Sand, SkillFxArt.Step4(Math.Min(128, 2 * R * 0.8f * open)), c.Seed & 3, 0, 0, 0.7f * fade, 0, true);
            Put(o, FxShape.Scorch, FxRamp.Smoke, SkillFxArt.Step4(R * (0.8f - 0.5f * fill) * open), 4 + (c.Seed & 3), 0, 0, 0.7f * fade, 0, true);
            for (int k = 0; k < 5; k++)
            {
                float wide = 2 * R * (1 - 0.18f * k) * (1 - 0.25f * fill) * open;
                int turn = (int)(t * (1.5f + 0.5f * k)) * ((k & 1) == 0 ? 1 : -1) + 3 * k;
                Put(o, FxShape.Broken, k >= 3 ? FxRamp.Gold : FxRamp.Sand, Even(wide), SkillFxArt.BrokenFrame(k < 2 ? 1 : 2, 5 + (k % 3), turn & 7), 0, 0, (0.5f + 0.1f * k) * fade, 0, true);
            }
            // Sand still trickling down it, slower and slower.
            for (int i = 0; i < 16; i++)
            {
                float u = SkillFx.Frac(t * (0.45f - 0.3f * fill) + Rnd(c.Seed, i, 153)), far = R * (0.95f - 0.8f * u) * open;
                float angle = i * 22.5f + 140 * u * u + 8 * t;
                Put(o, FxShape.Grains, FxRamp.Sand, 8 + 4 * (i & 1), (int)(t * 8) + i, Cos(angle) * far, Sin(angle) * far * 0.9f, fade * (1 - 0.6f * fill) * Math.Min(1, 5 * u) * (1 - u), angle + 120, true);
            }
            // Dust thinning over it (under the warnings), and sand hanging in the air, catching the light.
            for (int i = 0; i < 4; i++)
            {
                float u = (t * 0.4f + Rnd(c.Seed, i, 154)) % 1f, strength = U(2.8f - t, 0, 1.4f);
                if (strength <= 0) continue;
                PutLow(o, FxShape.Smoke, FxRamp.Sand, Even(10 + 8 * u), Math.Min(3, 1 + (int)(u * 3)), (Rnd(c.Seed, i, 155) - 0.5f) * R * 1.2f, (Rnd(c.Seed, i, 156) - 0.5f) * R * 0.7f + 14 * u,
                    0.55f * strength * (1 - u));
            }
            for (int i = 0; i < 16; i++)
            {
                float u = (t * 0.22f + Rnd(c.Seed, i, 157)) % 1f;
                float x = (Rnd(c.Seed, i, 158) - 0.5f) * R * 1.9f + 5 * Sin(t * 45 + i * 50);
                float y = (Rnd(c.Seed, i, 159) - 0.5f) * R * 1.3f + 10 + 14 * Sin(t * 30 + i * 77) * (1 - u) - 8 * u;
                bool twinkle = (((int)(t * 6) + i * 5) % 7) == 0;
                Put(o, twinkle ? FxShape.Plus : FxShape.Dot, FxRamp.Sand, twinkle ? 3 : 1 + (i & 1), twinkle ? 0 : 2 + (i & 1), x, y, fade * Math.Min(1, 4 * u) * Math.Min(1, 3 * (1 - u)));
            }
            FxLayers.Light(o, FxRamp.Sand, R * 0.8f, 0.4f * U(2.5f - t, 0, 2.5f));
            return life;
        }

        // ---- the crystal queen · 왕관의 별자리 ----

        static readonly FxRamp[] QueenRainbow = { FxRamp.Danger, FxRamp.Fire, FxRamp.Bolt, FxRamp.Heal, FxRamp.Cold, FxRamp.Violet, FxRamp.Crystal };

        // Where the i-th of n stars stands over the queen: a row across the sky, every other one higher (a crown's points).
        static (float, float) QueenStar(float R, int i, int n, int seed)
        {
            float across = n > 1 ? i / (float)(n - 1) - 0.5f : 0;
            return (across * R * 1.3f + R * 0.04f * (Rnd(seed, i, 160) - 0.5f), R * ((i & 1) == 1 ? 0.74f : 0.52f) + R * 0.05f * Rnd(seed, i, 161) - R * 0.2f * across * across);
        }

        // A dashed line of light from one point as far as part of the way to another.
        static void QueenLine(List<FxStamp> o, FxRamp ramp, float ax, float ay, float bx, float by, float part, float t, float alpha)
        {
            float dx = (bx - ax) * part, dy = (by - ay) * part;
            int length = (int)Math.Sqrt(dx * dx + dy * dy);
            if (length < 3) return;
            Put(o, FxShape.Tether, ramp, length, (int)(t * 10) % 12, ax + dx / 2, ay + dy / 2, alpha, (float)(Math.Atan2(dy, dx) * 180 / Math.PI));
        }

        // Her crown lifts off her head and the constellation is drawn in the sky over her (Size the arena's radius,
        // Count the stars: one for each crystal to fall): star after star lights, sky-blue and pink by turns, a
        // dashed line running from each to the next as the wind-up fills; at the end the crown answers every star.
        // On the floor a circle turns under her and motes rise to the crown. All thin: nothing lies over the floor.
        static void QueenGather(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(48, c.Size), p = Math.Clamp(c.Progress, 0, 1), s = R / 144;
            int stars = Math.Clamp(c.Count > 0 ? c.Count : 6, 2, 9);
            // The floor under her: a glow, a circle turning, a ring closing (low).
            Put(o, FxShape.Glow, FxRamp.Crystal, Even(R * (0.4f + 0.3f * p)), 0, 0, 0, 0.25f + 0.35f * p, 0, true);
            Put(o, FxShape.Rune, FxRamp.Crystal, Even(56 * s + 8), (int)(t * 6) & 7, 0, 0, 0.25f + 0.3f * p, 0, true);
            for (int k = 0; k < 2; k++)
            {
                float u = (t * 0.7f + 0.5f * k) % 1f;
                int from = o.Count;
                Put(o, FxShape.Broken, k == 0 ? FxRamp.Crystal : FxRamp.Cold, Even(R * 0.9f * (1 - u) * (1 - u) + 16), SkillFxArt.BrokenFrame(1, 6, (int)(t * 6) + 3 * k), 0, 0,
                    Math.Min(1, 3 * u) * (0.3f + 0.4f * p));
                Lower(o, from);
            }
            // The crown: five gems on a band, the middle one tallest, a glint over it; it bobs as it climbs.
            float crown = 20 * s + 30 * s * Out(U(p, 0, 0.7f)) + 1.5f * Sin(t * 220), shown = U(p, 0.02f, 0.2f);
            for (int i = 0; i < 6; i++)
            {
                float u = (t * 0.8f + Rnd(c.Seed, i, 162)) % 1f;
                Put(o, (i & 1) == 0 ? FxShape.Plus : FxShape.Dot, (i & 1) == 0 ? FxRamp.Crystal : FxRamp.Cold, (i & 1) == 0 ? 3 : 2, (i & 1) == 0 ? 0 : 3,
                    (Rnd(c.Seed, i, 163) - 0.5f) * 30 * s * (1 - u), 6 + (crown - 8) * u, (0.4f + 0.5f * p) * Math.Min(1, 4 * u) * (1 - u));
            }
            Put(o, FxShape.Shard, FxRamp.Cold, Even(30 * s + 2), 1, 0, crown, shown);
            for (int i = -2; i <= 2; i++)
            {
                int tall = Even((20 - 4 * Math.Abs(i)) * (0.6f + 0.4f * s));
                Put(o, FxShape.Shard, (i & 1) == 0 ? FxRamp.Crystal : FxRamp.Cold, tall, 2, i * 6f * s, crown + tall / 2f, shown, 90);
            }
            Put(o, FxShape.Glint, FxRamp.Crystal, Odd(5 + 10 * p + 2 * Sin(t * 500)), p > 0.6f ? 2 : 1, 0, crown + 21 * s, shown * (0.6f + 0.4f * p));
            // The constellation.
            float drawn = U(p, 0.08f, 0.86f) * stars;
            int lit = Math.Min(stars, (int)drawn + 1);
            for (int i = 0; i < lit; i++)
            {
                (float x, float y) = QueenStar(R, i, stars, c.Seed);
                var ramp = (i & 1) == 0 ? FxRamp.Cold : FxRamp.Crystal;
                float born = Math.Clamp(drawn - i, 0, 1), fresh = drawn - i < 0.35f ? 1 - (drawn - i) / 0.35f : 0;
                if (i + 1 < stars && drawn > i + 0.15f)
                {
                    (float nx, float ny) = QueenStar(R, i + 1, stars, c.Seed);
                    QueenLine(o, FxRamp.Cold, x, y, nx, ny, Math.Clamp((drawn - i - 0.15f) / 0.85f, 0, 1), t, 0.85f);
                }
                // At the end the crown answers each star with a line of its own.
                if (p > 0.86f) QueenLine(o, FxRamp.Crystal, 0, crown + 12 * s, x, y, U(p, 0.86f, 0.97f), t, 0.5f);
                bool twinkle = (((int)(t * 7) + i * 3) & 3) == 0;
                Put(o, FxShape.Lump, ramp, Even(3 + 4 * born), (int)(t * 12 + i) & 3, x, y, born);
                Put(o, FxShape.Glint, ramp, Odd(9 + 6 * born + (twinkle ? 4 : 0) + 14 * fresh), twinkle || fresh > 0 ? 2 : 1, x, y, Math.Min(1, 0.4f + born));
                if (fresh > 0) Put(o, FxShape.Edge, ramp, Even(8 + 16 * (1 - fresh)), 1, x, y, fresh);
            }
            if (lit > 0)
            {
                (float x, float y) = QueenStar(R, lit - 1, stars, c.Seed);
                FxLayers.Light(o, FxRamp.Cold, 40 * s + 12, 0.5f, x, y, 2);
            }
            // Dust of light hanging in that sky.
            for (int i = 0; i < 12; i++)
            {
                if ((((int)(t * 5) + i * 5) % 6) < 2) continue;
                Put(o, (i % 3) == 0 ? FxShape.Plus : FxShape.Dot, (i & 1) == 0 ? FxRamp.Cold : FxRamp.Crystal, (i % 3) == 0 ? 3 : 1, 3, (Rnd(c.Seed, i, 164) - 0.5f) * R * 1.5f,
                    R * (0.3f + 0.55f * Rnd(c.Seed, i, 165)), 0.3f + 0.5f * p);
            }
            FxLayers.Light(o, FxRamp.Crystal, R * (0.2f + 0.2f * p), 0.35f + 0.4f * p, 0, crown * 0.5f, p > 0.7f ? 2 : 1);
        }

        // The first crystal breaking where it fell (Size its reach): a star of light, thin rings in the colours of
        // the rainbow running out (low), and its splinters thrown up and out, each a different colour, turning as they
        // fall, with glints left twinkling after them.
        static float QueenStars(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.3f;
            float R = Math.Max(16, c.Size);
            if (t < 0.07f) FxLayers.Light(o, FxRamp.Crystal, R * 2.2f, 1, 0, 0, 3);
            FxLayers.Light(o, FxRamp.Cold, R * 1.6f, 0.8f * U(0.9f - t, 0, 0.7f), 0, 0, 2);
            Put(o, FxShape.Glow, FxRamp.Crystal, Even(R * (1 + 0.6f * Out(U(t, 0, 0.2f)))), 0, 0, 0, 0.6f * U(0.8f - t, 0, 0.6f), 0, true);
            FxLayers.Shock(o, FxRamp.Crystal, t, 0, R * 0.8f, 0, 0, 0.3f, true);
            // The rainbow's rings, red outermost, each a moment after the one outside it.
            for (int k = 0; k < 6; k++)
            {
                float u = (t - 0.03f * k) / 0.7f;
                if (u < 0 || u >= 1) continue;
                int from = o.Count;
                Put(o, FxShape.Edge, QueenRainbow[k], Even(2 * R * (0.25f + 0.85f * Out(u)) * (1 - 0.075f * k)), u < 0.4f ? 2 : 1, 0, 0, 0.85f * (1 - u * u));
                Lower(o, from);
            }
            // Six rays and the star at its heart.
            if (t < 0.25f)
            {
                float u = t / 0.25f;
                for (int i = 0; i < 6; i++)
                {
                    float angle = 30 + i * 60, far = R * (0.3f + 0.6f * Out(u));
                    Put(o, FxShape.Streak, (i & 1) == 0 ? FxRamp.Crystal : FxRamp.Cold, Even(R * 0.5f * (1 - 0.5f * u)), 2, Cos(angle) * far, Sin(angle) * far, 1 - u, angle);
                }
            }
            if (t < 0.12f)
            {
                Put(o, FxShape.Lump, FxRamp.Crystal, Even(R * 0.5f * (1 - t / 0.12f) + 4), (int)(t * 40) & 3, 0, 0);
                Put(o, FxShape.Glint, FxRamp.Crystal, Odd(R * 1.8f * (1 - t / 0.12f) + 9), 2, 0, 0);
            }
            // The splinters.
            for (int i = 0; i < 21; i++)
            {
                float own = 0.55f + 0.45f * Rnd(c.Seed, i, 166), u = t / own;
                if (u >= 1) continue;
                float dir = i * 360f / 21 + 12 * Rnd(c.Seed, i, 167), far = R * (0.25f + (0.7f + 0.5f * Rnd(c.Seed, i, 168)) * Out(u));
                Put(o, FxShape.Shard, QueenRainbow[i % 7], Even(10 - 5 * u), i % 3 == 0 ? 2 : 0, Cos(dir) * far, Sin(dir) * far * 0.85f + 4 * (10 + 12 * Rnd(c.Seed, i, 169)) * u * (1 - u),
                    Math.Min(1, 2 - 2 * u), dir + (300 + 300 * Rnd(c.Seed, i, 170)) * u);
            }
            // Glints left hanging where they flew, winking out one by one.
            for (int i = 0; i < 14; i++)
            {
                float born = 0.1f + 0.4f * Rnd(c.Seed, i, 171), own = t - born;
                if (own < 0 || own >= 0.75f || (((int)(t * 12) + i) % 3) == 0) continue;
                float dir = Rnd(c.Seed, i, 172) * 360, far = R * (0.3f + 0.75f * Rnd(c.Seed, i, 173));
                Put(o, i % 3 == 0 ? FxShape.Glint : FxShape.Plus, QueenRainbow[(i * 3) % 7], i % 3 == 0 ? 7 : 3, 0, Cos(dir) * far, Sin(dir) * far * 0.85f + 8 - 10 * own, 1 - own / 0.75f);
            }
            return life;
        }

        // Crystals growing out of the floor where it broke and melting away again (Size the reach): a wash of light
        // on the floor; gems push up one after another, each with a splinter at its side, stand glinting a while,
        // then sink into small pools that dry, with a little mist off them.
        static float QueenBloom(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 4f;
            float R = Math.Max(16, c.Size);
            float fade = U(life - t, 0, 1), open = Out(U(t, 0, 0.3f));
            Put(o, FxShape.Wash, FxRamp.Crystal, SkillFxArt.Step4(Math.Min(128, 1.7f * R * open)), c.Seed & 3, 0, 0, 0.55f * fade * U(t, 0, 0.3f), 0, true);
            for (int i = 0; i < 11; i++)
            {
                float angle = i * 137.5f + 30 * Rnd(c.Seed, i, 174), far = R * 0.85f * (float)Math.Sqrt((i + 0.3f) / 11);
                float x = Cos(angle) * far, y = Sin(angle) * far * 0.85f;
                var ramp = (i & 1) == 0 ? FxRamp.Crystal : FxRamp.Cold;
                float born = 0.04f + 0.07f * i, melts = 1.5f + 0.12f * (i * 5 % 11) + 0.5f * Rnd(c.Seed, i, 175), own = t - born;
                if (own < 0) continue;
                float tall = (i < 3 ? 20 : 10 + 7 * Rnd(c.Seed, i, 176)) * Math.Max(0.6f, R / 48);
                float grown = Out(U(own, 0, 0.3f)) * (1 + 0.15f * Sin(180 * U(own, 0.15f, 0.45f))), melt = U(t, melts, melts + 0.9f);
                // The pool it melts into, and the mist off it.
                if (melt > 0)
                {
                    Put(o, FxShape.Puddle, ramp, Even(tall * (0.4f + 0.5f * melt)), (i + (int)(t * 3)) & 3, x, y - 1, 0.75f * Math.Min(1, 3 * melt) * U(melts + 2f - t, 0, 0.8f) * fade, 0, true);
                    if (melt < 1) PutLow(o, FxShape.Smoke, FxRamp.Mist, Even(6 + 6 * melt), Math.Min(3, 1 + (int)(melt * 3)), x, y + 4 + 12 * melt, 0.5f * (1 - melt));
                }
                if (melt >= 1) continue;
                int size = Even(tall * grown * (1 - 0.75f * melt));
                if (size < 3) continue;
                int side = (i & 2) == 0 ? 1 : -1, lean = Even(size * 0.55f);
                if (lean >= 4) Put(o, FxShape.Shard, ramp, lean, 0, x + side * (size * 0.16f + 1), y + lean * 0.4f - 1, 1 - melt, 90 - side * 28);
                Put(o, FxShape.Shard, ramp, size, 2, x, y + size / 2f - 1, 1 - 0.5f * melt, 90);
                if (own < 0.12f) Put(o, FxShape.Glint, ramp, 7, 0, x, y);
                else if (melt <= 0 && (((int)(t * 4) + i * 3) % 5) == 0) Put(o, FxShape.Glint, ramp, i < 3 ? 9 : 7, 1, x, y + size - 2);
            }
            // Motes off the floor while they stand.
            for (int i = 0; i < 8; i++)
            {
                float u = (t * 0.5f + Rnd(c.Seed, i, 177)) % 1f;
                Put(o, FxShape.Dot, (i & 1) == 0 ? FxRamp.Crystal : FxRamp.Cold, 1 + (i & 1), 3, (Rnd(c.Seed, i, 178) - 0.5f) * R * 1.6f, (Rnd(c.Seed, i, 179) - 0.5f) * R + 20 * u,
                    U(3f - t, 0, 1) * Math.Min(1, 4 * u) * (1 - u));
            }
            FxLayers.Light(o, FxRamp.Crystal, R * 1.1f, 0.5f * U(2.8f - t, 0, 2.2f));
            return life;
        }

        // ---- the mad general · 불화살 일제 사격 ----

        const int GeneralArrows = 9;

        // Where the j-th arrow of band k of n comes down, from the arena's middle: the bands lie across Dir and are
        // counted along it, each as long as the arena is wide there.
        static (float, float) GeneralSpot(float R, float dir, int n, int k, int j, int seed)
        {
            float across = (-1 + (2 * k + 1f) / n) * R, half = (float)Math.Sqrt(Math.Max(0, R * R - across * across)) * 0.9f;
            float along = ((j + 0.5f) / GeneralArrows - 0.5f) * 2 * half + (Rnd(seed, k * 16 + j, 180) - 0.5f) * half / GeneralArrows;
            across += (Rnd(seed, k * 16 + j, 181) - 0.5f) * R / n;
            return (Cos(dir) * across - Sin(dir) * along, Sin(dir) * across + Cos(dir) * along);
        }

        // The way an arrow flies down: along Dir and steeply down the screen (degrees).
        static float GeneralFall(float dir) => (float)(Math.Atan2(Sin(dir) * 26 - 80, Cos(dir) * 26) * 180 / Math.PI);

        // When band k's arrows are the embers' to draw (seconds after the first band landed).
        static float GeneralKept(int k) => Math.Max(0.5f, 0.3f * k + 0.3f);

        // He lifts his sword and the fire runs up it (drawn at his feet): a blade of flame over his head, its point
        // glowing brighter, sparks drawn to it, rings beating off him faster and faster (low). At the arena's edge
        // behind the volley (against Dir, Inner out) a rank of phantom archers fades in from its middle outward,
        // nocks, and at last lights its arrows.
        static void GeneralGather(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(48, c.Size), p = Math.Clamp(c.Progress, 0, 1), s = R / 144;
            float edge = c.Inner > 0 ? c.Inner : R;
            bool throb = p > 0.8f;
            float beat = throb ? 0.5f + 0.5f * Sin(t * 1400) : 0;
            Put(o, FxShape.Glow, FxRamp.Fire, Even(R * (0.35f + 0.3f * p)), 0, 0, 0, 0.3f + 0.4f * p, 0, true);
            // The drum: rings off his feet.
            for (int k = 0; k < 2; k++)
            {
                float u = (t * (1.1f + 1.6f * p) + 0.5f * k) % 1f;
                int from = o.Count;
                Put(o, FxShape.Shock, k == 0 ? FxRamp.Danger : FxRamp.Fire, Even(R * (0.2f + 0.55f * u)), u < 0.4f ? 0 : u < 0.7f ? 1 : 2, 0, 0, (1 - u) * (0.3f + 0.5f * p));
                Lower(o, from);
            }
            // Flames at his feet.
            for (int i = 0; i < 5; i++)
            {
                float angle = 200 + i * 35;
                int size = Even(5 + 7 * p + 2 * Rnd(c.Seed, i, 182));
                Put(o, FxShape.Flame, FxRamp.Fire, size, ((int)(t * 12) + i) & 3, Cos(angle) * 13 * s, Sin(angle) * 6 * s + size / 2f - 2, 0.5f + 0.5f * p);
            }
            // The blade over his head and the fire climbing it.
            int blade = Even(20 * s + 8 * p + 4);
            float hilt = 17 * s + 5 * p, point = hilt + blade;
            Put(o, FxShape.Streak, FxRamp.Danger, Even(blade + 8), 3, 0, hilt + blade / 2f, 0.4f + 0.4f * p, 90);
            Put(o, FxShape.Blade, FxRamp.Fire, blade, 0, 0, hilt + blade / 2f, 0.7f + 0.3f * p, 90);
            for (int i = 0; i < 4; i++)
            {
                float u = (t * 1.6f + i * 0.25f) % 1f;
                Put(o, FxShape.Flame, FxRamp.Fire, Even(4 + 4 * p), ((int)(t * 14) + i) & 3, 2.5f * Sin(t * 600 + i * 90), hilt + blade * u, (0.5f + 0.5f * p) * (1 - 0.5f * u));
            }
            // Sparks drawn to the point.
            int sparks = 8 + (int)(10 * p);
            for (int i = 0; i < sparks; i++)
            {
                float u = (t * (0.8f + 0.6f * Rnd(c.Seed, i, 183)) + Rnd(c.Seed, i, 184)) % 1f;
                float angle = Rnd(c.Seed, i, 185) * 360, far = R * 0.3f * (1 - u) * (1 - u) + 4;
                Put(o, FxShape.Streak, (i & 1) == 0 ? FxRamp.Danger : FxRamp.Fire, Even(4 + 8 * (1 - u)), 1, Cos(angle) * far, point + Sin(angle) * far * 0.8f, Math.Min(1, 3 * u) * (0.4f + 0.5f * p), angle + 180);
            }
            Put(o, FxShape.Lump, FxRamp.Fire, Even(3 + 6 * p + 2 * beat), (int)(t * 16) & 3, 0, point, 0.7f + 0.3f * p);
            Put(o, FxShape.Glint, FxRamp.Danger, Odd(9 + 20 * p + 4 * beat), 2, 0, point, 0.5f + 0.4f * p);
            Put(o, FxShape.Glint, FxRamp.Fire, Odd(5 + 14 * p + 4 * beat), p > 0.6f ? 2 : 1, 0, point, 0.6f + 0.4f * p);
            if (throb)
            {
                float u = (t * 2.5f) % 1f;
                int from = o.Count;
                Put(o, FxShape.Shock, FxRamp.Fire, Even(R * (0.12f + 0.25f * u)), u < 0.5f ? 0 : 1, 0, point, 0.8f * (1 - u));
                Lower(o, from);
            }
            FxLayers.Light(o, FxRamp.Fire, R * (0.2f + 0.2f * p), 0.4f + 0.5f * p + 0.1f * beat, 0, point, p > 0.7f ? 2 : 1);
            FxLayers.Light(o, FxRamp.Danger, R * 0.3f, 0.3f + 0.3f * p);
            // The phantom archers: mist, a body and a head, the bow bent toward the arena, an arrow nocked and then lit.
            const int archers = 9;
            float aim = (float)(Math.Atan2(Sin(c.Dir) + 0.8f, Cos(c.Dir)) * 180 / Math.PI);
            for (int i = 0; i < archers; i++)
            {
                int order = Math.Abs(i - archers / 2);
                float born = 0.1f + 0.09f * order, shown = U(p, born, born + 0.15f);
                if (shown <= 0) continue;
                float angle = c.Dir + 180 + (i - archers / 2) * 11, sway = 1.2f * Sin(t * 160 + i * 70);
                float x = Cos(angle) * edge * 0.92f, y = Sin(angle) * edge * 0.92f - 4 * (1 - shown) + sway * 0.5f;
                float alpha = 0.85f * shown;
                PutLow(o, FxShape.Smoke, FxRamp.Spirit, Even(12 + 2 * Sin(t * 200 + i * 50)), 1 + (((int)(t * 4) + i) & 1), x, y + 1, 0.6f * alpha);
                Put(o, FxShape.Wisp, FxRamp.Spirit, 8, ((int)(t * 8) + i) & 3, x, y + 4, alpha, 90);
                Put(o, FxShape.Lump, FxRamp.Spirit, 4, 4 + (i & 3), x, y + 11, alpha);
                Put(o, FxShape.Crescent, FxRamp.Spirit, 6, 150, x + Cos(aim) * 2, y + 7 + Sin(aim) * 2, alpha, aim);
                float nocked = U(p, born + 0.2f, born + 0.3f);
                if (nocked <= 0) continue;
                float draw = 3 * U(p, 0.7f, 0.95f);
                Put(o, FxShape.Arrow, FxRamp.Fire, 10, 0, x + Cos(aim) * (5 - draw), y + 7 + Sin(aim) * (5 - draw), alpha * nocked, aim);
                if (p > 0.55f)
                {
                    int size = Even(4 + 4 * U(p, 0.55f, 0.9f));
                    Put(o, FxShape.Flame, FxRamp.Fire, size, ((int)(t * 14) + i) & 3, x + Cos(aim) * (10 - draw), y + 7 + Sin(aim) * (10 - draw) + size / 2f - 2, alpha);
                }
            }
            if (p > 0.55f) FxLayers.Light(o, FxRamp.Fire, edge * 0.6f, 0.5f * U(p, 0.55f, 0.9f), -Cos(c.Dir) * edge * 0.9f, -Sin(c.Dir) * edge * 0.9f);
        }

        // The volley (drawn from the arena's middle, Size its radius): Count bands across Dir, one after another 0.3 s
        // apart along it. Into each the burning arrows come down slanting, strike with a flash and stand; fire takes
        // where they stand and spreads between them along the band, sparks going up; then it burns down.
        static float GeneralVolley(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(48, c.Size);
            int bands = Math.Clamp(c.Count > 0 ? c.Count : 5, 1, 6);
            float life = 0.3f * (bands - 1) + 1.1f, fall = GeneralFall(c.Dir), fx = Cos(fall), fy = Sin(fall);
            if (t < 0.06f) FxLayers.Light(o, FxRamp.Fire, R * 0.9f, 0.9f, 0, 0, 3);
            for (int k = 0; k < bands; k++)
            {
                float lands = 0.3f * k, own = t - lands;
                if (own < -0.3f || own >= 1.1f) continue;
                float across = (-1 + (2 * k + 1f) / bands) * R, half = (float)Math.Sqrt(Math.Max(0, R * R - across * across)) * 0.9f;
                float cx = Cos(c.Dir) * across, cy = Sin(c.Dir) * across;
                // The band lit as it is struck (on the floor, soon gone).
                if (own >= 0 && own < 0.35f)
                {
                    Put(o, FxShape.Strip, FxRamp.Fire, Even(R / bands * 1.7f), SkillFxArt.StripFrame(Math.Max(4, 2 * half - R / bands * 1.7f), k + (int)(t * 10)), cx, cy, 0.4f * (1 - own / 0.35f), c.Dir + 90, true);
                    FxLayers.Light(o, FxRamp.Fire, Math.Max(R * 0.4f, half * 0.8f), 0.8f * (1 - own / 0.35f), cx, cy);
                }
                for (int j = 0; j < GeneralArrows; j++)
                {
                    (float x, float y) = GeneralSpot(R, c.Dir, bands, k, j, c.Seed);
                    float mine = own - 0.1f * Rnd(c.Seed, k * 16 + j, 186);
                    if (mine < 0)
                    {
                        // Coming down: its shadow, the fire it trails, the shaft.
                        float q = -mine / 0.24f;
                        if (q > 1) continue;
                        float ax = x - fx * 84 * q, ay = y - fy * 84 * q;
                        Put(o, FxShape.Shadow, FxRamp.Smoke, 6, 0, x, y - 1, 0.5f * (1 - q), 0, true);
                        Put(o, FxShape.Streak, FxRamp.Fire, 18, 2, ax - fx * 13, ay - fy * 13, 0.8f, fall);
                        Put(o, FxShape.Arrow, FxRamp.Dust, 12, 0, ax - fx * 5, ay - fy * 5, 1, fall);
                        continue;
                    }
                    if (mine < 0.08f)
                    {
                        Put(o, FxShape.Lump, FxRamp.Fire, Even(12 - 60 * mine), (int)(t * 40) & 3, x, y + 2);
                        Put(o, FxShape.Glint, FxRamp.Fire, 11, 1, x, y + 2);
                    }
                    if (t < GeneralKept(k)) Put(o, FxShape.Arrow, FxRamp.Dust, 12, 0, x - fx * 5, y - fy * 5, 1, fall);
                    if (mine < 0.9f)
                    {
                        int size = Even((8 + 14 * Out(U(mine, 0, 0.15f))) * (1 - 0.6f * U(mine, 0.35f, 0.9f)));
                        Put(o, FxShape.Flame, FxRamp.Fire, size, ((int)(t * 14) + j + k) & 3, x, y + size / 2f - 2, Math.Min(1, 4 * (0.9f - mine)));
                    }
                    // The fire running on to the next arrow along the band.
                    if (j + 1 < GeneralArrows && In(mine, 0.12f, 0.75f))
                    {
                        (float nx, float ny) = GeneralSpot(R, c.Dir, bands, k, j + 1, c.Seed);
                        float u = (mine - 0.12f) / 0.63f;
                        int size = Even(16 * (u < 0.3f ? u / 0.3f : 1 - (u - 0.3f) / 0.7f) + 2);
                        Put(o, FxShape.Flame, FxRamp.Fire, size, ((int)(t * 14) + j) & 3, (x + nx) / 2, (y + ny) / 2 + size / 2f - 2, 0.9f);
                    }
                }
                // More of the volley than strikes home: shafts streaking down through the band, and sparks going up off it.
                for (int j = 0; j < 6; j++)
                {
                    float q = (0.05f + 0.04f * j - own) / 0.24f;
                    if (q <= 0 || q > 1) continue;
                    float along = (Rnd(c.Seed, k * 8 + j, 194) - 0.5f) * 1.8f * half, off = (Rnd(c.Seed, k * 8 + j, 195) - 0.5f) * R / bands;
                    float x = cx + Cos(c.Dir) * off - Sin(c.Dir) * along - fx * 84 * q, y = cy + Sin(c.Dir) * off + Cos(c.Dir) * along - fy * 84 * q;
                    Put(o, FxShape.Streak, (j & 1) == 0 ? FxRamp.Fire : FxRamp.Danger, 22, 1, x, y, 0.7f * q, fall);
                }
                for (int j = 0; j < 3; j++)
                    FxLayers.Embers(o, FxRamp.Fire, 4, t, lands + 0.03f + 0.03f * j, 24, c.Seed + k * 3 + j, cx - Sin(c.Dir) * half * 0.6f * (j - 1), cy + Cos(c.Dir) * half * 0.6f * (j - 1) + 4, 150, 90, 0.45f);
            }
            return life;
        }

        // What the volley leaves over the arena (drawn from its middle; it starts 0.5 s after the first band landed, so
        // the later bands join it as they are struck): two scorched stripes along every band, the arrows standing in
        // them and burning down to a cinder each, smoke and ash.
        static float GeneralEmbers(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 5.5f;
            float R = Math.Max(48, c.Size);
            int bands = Math.Clamp(c.Count > 0 ? c.Count : 5, 1, 6);
            float fade = U(life - t, 0, 1.2f), fall = GeneralFall(c.Dir), fx = Cos(fall), fy = Sin(fall);
            for (int k = 0; k < bands; k++)
            {
                float own = t + 0.5f - GeneralKept(k);
                if (own < 0) continue;
                float across = (-1 + (2 * k + 1f) / bands) * R;
                for (int side = -1; side <= 1; side += 2)
                {
                    float at = across + side * R / bands * 0.45f, half = (float)Math.Sqrt(Math.Max(0, R * R - at * at)) * 0.88f;
                    Put(o, FxShape.Strip, FxRamp.Smoke, 6, SkillFxArt.StripFrame(Math.Max(4, 2 * half - 6), k + side), Cos(c.Dir) * at, Sin(c.Dir) * at, 0.55f * U(own, 0, 0.3f) * fade, c.Dir + 90, true);
                }
                for (int j = 0; j < GeneralArrows; j++)
                {
                    (float x, float y) = GeneralSpot(R, c.Dir, bands, k, j, c.Seed);
                    float burns = 1.2f + 2.4f * Rnd(c.Seed, k * 16 + j, 187);
                    Put(o, FxShape.Arrow, own < burns ? FxRamp.Dust : FxRamp.Smoke, 12, 0, x - fx * 5, y - fy * 5, fade, fall);
                    if (own < burns)
                    {
                        int size = Even(9 - 6 * own / burns);
                        Put(o, FxShape.Flame, FxRamp.Fire, size, ((int)(t * 12) + j + k) & 3, x - fx * 3, y - fy * 3 + size / 2f - 2, Math.Min(1, 3 * (1 - own / burns)));
                    }
                    else if (own < burns + 1.4f && (((int)(t * 5) + j * 3 + k) % 4) != 0)
                        Put(o, FxShape.Dot, FxRamp.Fire, 1 + (j & 1), own < burns + 0.6f ? 3 : 2, x - fx * 2, y - fy * 2, 0.9f * fade);
                }
            }
            // Smoke lifting off the stripes (under the warnings) and ash all the while.
            for (int i = 0; i < 6; i++)
            {
                float u = (t * 0.4f + Rnd(c.Seed, i, 188)) % 1f, strength = U(t, 0.3f, 1f) * U(4.4f - t, 0, 1);
                if (strength <= 0) continue;
                float angle = Rnd(c.Seed, i, 189) * 360, far = R * 0.75f * (float)Math.Sqrt(Rnd(c.Seed, i, 190));
                PutLow(o, FxShape.Plume, FxRamp.Smoke, Even(8 + 8 * u), Math.Min(5, 1 + (int)(u * 5)), Cos(angle) * far + 3 * Sin(t * 50 + i * 90), Sin(angle) * far + u * 28, 0.6f * strength * (1 - 0.6f * u));
            }
            for (int i = 0; i < 14; i++)
            {
                float u = (t * 0.3f + Rnd(c.Seed, i, 191)) % 1f;
                float angle = Rnd(c.Seed, i, 192) * 360, far = R * 0.85f * (float)Math.Sqrt(Rnd(c.Seed, i, 193));
                Put(o, FxShape.Dot, t < 2.5f && (i & 1) == 0 ? FxRamp.Fire : FxRamp.Smoke, 1 + (i & 1), t < 2.5f ? 2 : 1, Cos(angle) * far + 5 * Sin(t * 60 + i * 37), Sin(angle) * far + u * 30,
                    fade * Math.Min(1, 4 * u) * Math.Min(1, 3 * (1 - u)));
            }
            FxLayers.Light(o, FxRamp.Fire, R * 0.9f, 0.5f * U(3f - t, 0, 3f));
            return life;
        }
    }
}
