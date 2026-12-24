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

        // ---- the vein eater · 갱도 붕괴 ----

        // A boulder: a dark lump lit from above.
        static void Boulder(List<FxStamp> o, float size, int i, float x, float y, float alpha = 1, bool low = false)
        {
            int from = o.Count;
            Put(o, FxShape.Lump, FxRamp.Dust, Even(size), 4 * 4 + (i & 3), x, y, alpha);
            Put(o, FxShape.Lump, FxRamp.Dust, Even(size * 0.7f), 4 * 2 + ((i + 1) & 3), x - size * 0.08f, y + size * 0.12f, alpha);
            if (size >= 8) Put(o, FxShape.Dot, FxRamp.Dust, 2, 3, x - size * 0.15f, y + size * 0.22f, alpha);
            if (low) Lower(o, from);
        }

        // The roof giving way. High over the arena splits run out from the middle and widen as the wind-up fills;
        // ore in them winks teal; grit pours from them and pebbles drop, more and faster toward the end. Under the
        // warnings: only the pebbles and the winks of ore are over them.
        static void VeinCaveGather(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(48, c.Size > 0 ? c.Size : c.Inner), p = Math.Clamp(c.Progress, 0, 1);
            float roof = R * 0.62f;
            int low = o.Count;
            Put(o, FxShape.Glow, FxRamp.Spirit, Even(R * (0.5f + 0.4f * p)), 0, 0, 0, 0.2f + 0.3f * p, 0, true);
            // The splits: long ones out of the middle of the roof, short ones off them.
            for (int i = 0; i < 12; i++)
            {
                bool minor = i >= 7;
                float side = (i & 1) == 0 ? 1 : -1;
                float angle = side > 0 ? -28 + 56 * Rnd(c.Seed, i, 110) : 152 + 56 * Rnd(c.Seed, i, 110);
                float rootX = minor ? side * R * (0.25f + 0.5f * Rnd(c.Seed, i, 111)) : side * R * 0.08f * (i >> 1);
                float rootY = roof + (Rnd(c.Seed, i, 112) - 0.5f) * R * (minor ? 0.3f : 0.12f);
                float grown = U(p, minor ? 0.3f + 0.05f * (i - 7) : 0.04f * i, minor ? 0.9f : 0.75f);
                if (grown <= 0) continue;
                if (minor) angle += 70 * (Rnd(c.Seed, i, 113) - 0.5f);
                int length = SkillFxArt.Step4(R * (minor ? 0.22f : 0.5f + 0.3f * Rnd(c.Seed, i, 114)) * grown);
                bool ore = !minor && (i % 3) == 0;
                Put(o, FxShape.Crack, ore ? FxRamp.Spirit : FxRamp.Smoke, length, ore ? SkillFxArt.SplitFrame(i + c.Seed, p > 0.6f ? 0 : 1) : (i + c.Seed) & 3,
                    rootX + Cos(angle) * length / 2, rootY + Sin(angle) * length / 2, 0.5f + 0.45f * p, angle);
            }
            // Grit pouring from the roof.
            int grit = 8 + (int)(12 * p);
            for (int i = 0; i < grit; i++)
            {
                float u = (t * (0.9f + 0.6f * Rnd(c.Seed, i, 115)) + Rnd(c.Seed, i, 116)) % 1f;
                float x = (Rnd(c.Seed, i, 117) - 0.5f) * R * 1.5f, y = roof - u * R * (0.5f + 0.5f * Rnd(c.Seed, i, 118));
                Put(o, FxShape.Grains, FxRamp.Dust, 12 + 4 * (i & 1), (int)(t * 12 + i) & 3, x, y, (0.6f + 0.4f * p) * (1 - 0.7f * u), -90);
            }
            Lower(o, low);
            // Ore winking in the roof.
            for (int i = 0; i < 8; i++)
            {
                float wink = Sin(t * 420 + i * 131);
                if (wink < 0.2f || Rnd(c.Seed, i, 119) > 0.35f + 0.65f * p) continue;
                float x = (Rnd(c.Seed, i, 120) - 0.5f) * R * 1.4f, y = roof + (Rnd(c.Seed, i, 121) - 0.5f) * R * 0.3f;
                Put(o, FxShape.Glint, FxRamp.Spirit, wink > 0.8f ? 7 : 5, wink > 0.8f ? 1 : 0, x, y, 0.5f + 0.5f * wink);
            }
            // Pebbles dropping, each onto its shadow.
            int pebbles = 2 + (int)(8 * p);
            for (int i = 0; i < pebbles; i++)
            {
                float u = (t * (0.8f + 0.5f * Rnd(c.Seed, i, 122)) + Rnd(c.Seed, i, 123)) % 1f;
                float x = (Rnd(c.Seed, i, 124) - 0.5f) * R * 1.3f, floor = (Rnd(c.Seed, i, 125) - 0.6f) * R * 0.7f;
                Put(o, FxShape.Shadow, FxRamp.Smoke, 4, 0, x, floor - 1, 0.5f * u, 0, true);
                if (u < 0.85f) Put(o, FxShape.Chunk, (i % 4) == 0 ? FxRamp.Spirit : FxRamp.Dust, 3 + (i & 1), 4 + (i & 3), x, floor + (roof - floor) * (1 - u / 0.85f) * (1 - u / 0.85f) + 0, 0.9f);
                else PutLow(o, FxShape.Smoke, FxRamp.Dust, 8, (int)((u - 0.85f) / 0.05f), x, floor + 2, 0.7f);
            }
            FxLayers.Light(o, FxRamp.Spirit, R * 0.45f, 0.25f + 0.35f * p, 0, roof * 0.9f, 1);
        }

        // The rock rain. A great boulder comes down in the middle: a ring of dirt, splits, a cloud; more rocks fall
        // round it one after another, each onto its shadow, each bursting into dust and ore shards.
        static float VeinCaveIn(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.3f;
            float R = Math.Max(24, c.Size);
            if (t < 0.07f) FxLayers.Light(o, FxRamp.Spirit, R * 1.5f, 1, 0, 0, 3);
            FxLayers.Light(o, FxRamp.Dust, R, 0.6f * U(0.8f - t, 0, 0.6f), 0, 0, 2);
            Put(o, FxShape.Glow, FxRamp.Dust, Even(R * (1 + 0.8f * Out(U(t, 0, 0.2f)))), 0, 0, 0, 0.6f * U(1f - t, 0, 0.6f), 0, true);
            FxLayers.Splits(o, FxRamp.Smoke, 8, t, 0, life, R * 0.9f, c.Seed);
            for (int ring = 0; ring < 2; ring++)
            {
                int from = o.Count;
                FxLayers.Shock(o, ring == 0 ? FxRamp.Dust : FxRamp.Spirit, t, 0.1f * ring, R * (0.6f + 0.35f * ring), 0, 0, 0.36f);
                Lower(o, from);
            }
            Dust(o, FxRamp.Dust, 10, t, 0.02f, R * 0.45f, R * 0.5f, c.Seed);
            // The great one: broken where it lands, its halves settling.
            float settle = Out(U(t, 0, 0.25f));
            Boulder(o, R * 0.34f, 0, -R * 0.12f * settle, 3 + 10 * (1 - settle) * 0, U(life - t, 0, 0.3f));
            Boulder(o, R * 0.26f, 1, R * 0.16f * settle, 1, U(life - t, 0, 0.3f));
            if (t < 0.06f) Put(o, FxShape.Lump, FxRamp.Spirit, Even(R * 0.5f), (int)(t * 50) & 3, 0, 2);
            // The rest of the roof, one rock after another.
            int rocks = 8 + (c.Count > 0 ? c.Count : 3);
            for (int i = 0; i < rocks; i++)
            {
                float land = 0.1f + 0.065f * i, fall = 0.26f;
                float angle = (i * 137.5f + 40 * Rnd(c.Seed, i, 126)), far = R * (0.4f + 0.55f * Rnd(c.Seed, i, 127));
                float x = Cos(angle) * far, y = Sin(angle) * far * 0.8f, size = 7 + 6 * Rnd(c.Seed, i, 128);
                float u = (t - land + fall) / fall;
                if (u < 0) continue;
                if (u < 1)
                {
                    Put(o, FxShape.Shadow, FxRamp.Smoke, Even(4 + size * u), 0, x, y - 1, 0.3f + 0.4f * u, 0, true);
                    float drop = (1 - u * u) * R * 1.6f;
                    Put(o, FxShape.Streak, FxRamp.Dust, Even(10 + size), 1, x, y + drop + size, 0.5f, -90);
                    Boulder(o, size, i, x, y + drop + size * 0.4f);
                    continue;
                }
                float after = (t - land) / 0.5f;
                if (after >= 1) continue;
                PutLow(o, FxShape.Smoke, FxRamp.Dust, Even(size + 6 + 8 * after), Math.Min(3, (int)(after * 4)), x, y + 2 + 4 * after, 0.85f * (1 - after));
                if (after < 0.5f) Boulder(o, size * (1 - 0.5f * after), i, x, y + size * 0.3f, 1 - 2 * after);
                // Ore thrown from the broken rock.
                for (int k = 0; k < 2; k++)
                {
                    float dir = 40 + 100 * k + 60 * Rnd(c.Seed, i * 2 + k, 129), go = 5 + 14 * Out(after);
                    Put(o, FxShape.Shard, FxRamp.Spirit, 4 + (k & 1), 2, x + Cos(dir) * go, y + Sin(dir) * go * 0.6f + 22 * after * (1 - after), 1 - after * after, dir);
                }
                if (after < 0.12f) Put(o, FxShape.Glint, FxRamp.Spirit, 7, 1, x, y + 3, 1 - after / 0.12f);
            }
            FxLayers.Rubble(o, FxRamp.Dust, 6, t, 0.02f, R * 0.7f, c.Seed + 1);
            FxLayers.Embers(o, FxRamp.Spirit, 10, t, 0.02f, R * 0.8f, c.Seed, 0, 0, 360, 0, 0.5f);
            return life;
        }

        // What the roof left: a heap of rock in a ring of soot, ore dust over the floor that glitters and dims,
        // dust settling.
        static float VeinCaveRubble(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 5f;
            float R = Math.Max(20, c.Size), fade = U(life - t, 0, 1.2f), open = Out(U(t, 0, 0.2f));
            Put(o, FxShape.Scorch, FxRamp.Smoke, SkillFxArt.Step4(R * 1.5f), 4 + (c.Seed & 3), 0, 0, 0.6f * open * fade, 0, true);
            Put(o, FxShape.Wash, FxRamp.Spirit, Even(R * 1.3f), c.Seed & 3, 0, 0, 0.5f * open * U(3.6f - t, 0, 2f), 0, true);
            for (int i = 0; i < 9; i++)
            {
                float angle = i * 137.5f + 30 * Rnd(c.Seed, i, 130), far = i == 0 ? 0 : R * (0.2f + 0.6f * Rnd(c.Seed, i, 131));
                float size = i == 0 ? R * 0.42f : 6 + 7 * Rnd(c.Seed, i, 132);
                Boulder(o, size * (0.8f + 0.2f * open), i, Cos(angle) * far, Sin(angle) * far * 0.75f + size * 0.2f, fade, true);
            }
            for (int i = 0; i < 10; i++)
            {
                float angle = i * 97 + 50 * Rnd(c.Seed, i, 133), far = R * (0.3f + 0.7f * Rnd(c.Seed, i, 134));
                Put(o, FxShape.Chunk, (i % 3) == 0 ? FxRamp.Spirit : FxRamp.Dust, 2 + (i % 3), i & 3, Cos(angle) * far, Sin(angle) * far * 0.8f, fade, 0, true);
            }
            // Ore glittering in the heap, fewer as it dims.
            for (int i = 0; i < 12; i++)
            {
                float wink = Sin(t * 300 + i * 113);
                if (wink < 0.3f || t > 1.5f + 3.2f * Rnd(c.Seed, i, 135)) continue;
                float angle = i * 151 + 40 * Rnd(c.Seed, i, 136), far = R * 0.85f * Rnd(c.Seed, i, 137);
                bool bright = wink > 0.85f && (i & 1) == 0;
                if (bright) Put(o, FxShape.Glint, FxRamp.Spirit, 5, 0, Cos(angle) * far, Sin(angle) * far * 0.8f + 2, fade);
                else Put(o, FxShape.Dot, FxRamp.Spirit, 1, wink > 0.7f ? 3 : 2, Cos(angle) * far, Sin(angle) * far * 0.8f + 1, fade * (0.6f + 0.4f * wink));
            }
            // Dust settling off it.
            for (int i = 0; i < 4; i++)
            {
                float strength = U(2.4f - t, 0, 1.2f);
                if (strength <= 0) break;
                float u = (t * 0.5f + Rnd(c.Seed, i, 138)) % 1f;
                PutLow(o, FxShape.Smoke, FxRamp.Dust, Even(10 + 8 * u), Math.Min(3, 1 + (int)(u * 3)), (Rnd(c.Seed, i, 139) - 0.5f) * R * 1.3f, (Rnd(c.Seed, i, 140) - 0.5f) * R * 0.6f + 14 * u,
                    0.6f * strength * (1 - u));
            }
            FxLayers.Light(o, FxRamp.Spirit, R * 0.8f, 0.4f * U(2.5f - t, 0, 2.5f));
            return life;
        }

        // ---- the vein eater · 대지 분쇄 ----

        // Crouched to leap. The floor under it heaves: dirt puffs round its feet in beats, splits creep out, stones
        // lift off the floor and hang higher as the wind-up fills, a ring of dirt closes on it; ore winks in the splits.
        static void VeinQuakeGather(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(24, c.Size), p = Math.Clamp(c.Progress, 0, 1);
            Put(o, FxShape.Glow, FxRamp.Dust, Even(R * (0.9f + 0.6f * p)), 0, 0, 0, 0.3f + 0.4f * p, 0, true);
            for (int i = 0; i < 7; i++)
            {
                float angle = (i + 0.5f * Rnd(c.Seed, i, 141)) / 7 * 360;
                int length = SkillFxArt.Step4(R * (0.25f + 0.6f * p) * (0.7f + 0.3f * Rnd(c.Seed, i, 142)));
                bool ore = (i % 3) == 0;
                Put(o, FxShape.Crack, ore ? FxRamp.Spirit : FxRamp.Smoke, length, ore ? SkillFxArt.SplitFrame(i + c.Seed, p > 0.7f ? 0 : 1) : (i + c.Seed) & 3,
                    Cos(angle) * length / 2, Sin(angle) * length / 2 * 0.9f, 0.5f + 0.45f * p, angle, true);
            }
            // Dirt closing on it, and the floor's heave in beats that quicken.
            for (int k = 0; k < 2; k++)
            {
                float u = (t * (0.8f + 0.6f * p) + 0.5f * k) % 1f;
                PutLow(o, FxShape.Broken, FxRamp.Dust, Even(2 * R * (1 - u) * (1 - u) + 12), SkillFxArt.BrokenFrame(1, 5, (int)(t * 5) + 3 * k), 0, 0, Math.Min(1, 3 * u) * (0.35f + 0.4f * p));
            }
            float beat = (t * (1.6f + 1.6f * p)) % 1f;
            for (int i = 0; i < 6; i++)
            {
                float angle = i * 60 + 30 * ((int)(t * (1.6f + 1.6f * p)) & 1), far = R * (0.3f + 0.25f * beat);
                PutLow(o, FxShape.Smoke, FxRamp.Dust, Even(8 + 6 * beat), Math.Min(3, (int)(beat * 4)), Cos(angle) * far, Sin(angle) * far * 0.8f + 4 * beat, (0.4f + 0.4f * p) * (1 - beat));
            }
            // Stones lifted off the floor, shaking, each over its shadow.
            int stones = 5 + (int)(7 * p);
            for (int i = 0; i < stones; i++)
            {
                float angle = i * 137.5f + 20 * Rnd(c.Seed, i, 143), far = R * (0.25f + 0.65f * Rnd(c.Seed, i, 144));
                float x = Cos(angle) * far, y = Sin(angle) * far * 0.8f;
                float high = (4 + 22 * Rnd(c.Seed, i, 145)) * p * p + 1.5f * Sin(t * 500 + i * 80) * p;
                Put(o, FxShape.Shadow, FxRamp.Smoke, 4, 0, x, y - 1, 0.6f - 0.3f * p, 0, true);
                Put(o, FxShape.Chunk, (i % 4) == 1 ? FxRamp.Spirit : FxRamp.Dust, 3 + (i % 3), 4 + (i & 3), x, y + 1 + high, 0.7f + 0.3f * p);
            }
            // Grit drawn up after them.
            for (int i = 0; i < 6; i++)
            {
                float u = (t * 0.9f + Rnd(c.Seed, i, 146)) % 1f;
                Put(o, FxShape.Dot, (i & 1) == 0 ? FxRamp.Dust : FxRamp.Spirit, 1, 2, (Rnd(c.Seed, i, 147) - 0.5f) * R * 1.2f, (Rnd(c.Seed, i, 148) - 0.5f) * R * 0.6f + u * 20 * (0.4f + p),
                    (0.4f + 0.6f * p) * (1 - u));
            }
            if (p > 0.5f) FxLayers.Light(o, FxRamp.Spirit, R * 0.7f, 0.5f * (p - 0.5f) * 2, 0, 0, 1);
        }

        // One column of earth thrown up at u of its life: dark at the root, paler up it, clods at its head.
        static void EarthSpout(List<FxStamp> o, float t, float u, int i, float x, float y, float wide, float high)
        {
            float rise = Out(U(u, 0, 0.25f)) * (1 - U(u, 0.55f, 1) * U(u, 0.55f, 1)), fade = 1 - U(u, 0.7f, 1);
            PutLow(o, FxShape.Smoke, FxRamp.Dust, Even(wide * 1.3f), Math.Min(3, (int)(u * 4)), x, y + 1, 0.8f * fade);
            for (int k = 0; k < 4; k++)
            {
                float at = high * rise * (k + 0.5f) / 4;
                Put(o, FxShape.Lump, FxRamp.Dust, Even(Math.Max(4, wide * (0.9f - 0.15f * k))), 4 * (4 - k) + (((int)(t * 14) + i + k) & 3), x + 1.5f * Sin(t * 800 + (i + k) * 70), y + 2 + at, fade);
            }
            Put(o, FxShape.Chunk, (i & 1) == 0 ? FxRamp.Dust : FxRamp.Spirit, 4, 4 + (i & 3), x + wide * 0.3f * (u - 0.3f), y + 4 + high * rise * 1.05f, fade);
        }

        // It lands. The floor breaks: long splits all round, three rings of dirt one after another over the floor,
        // a ring of earth thrown up in columns and a second ring further out, rocks and ore sparks flung, dust
        // rolling away.
        static float VeinQuake(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.4f;
            float R = Math.Max(32, c.Size);
            if (t < 0.07f) FxLayers.Light(o, FxRamp.Dust, R * 1.5f, 1, 0, 0, 3);
            FxLayers.Light(o, FxRamp.Spirit, R * 0.9f, 0.7f * U(0.9f - t, 0, 0.7f), 0, 0, 1);
            Put(o, FxShape.Glow, FxRamp.Dust, Even(R * (0.9f + 1.0f * Out(U(t, 0, 0.2f)))), 0, 0, 0, 0.7f * U(1.1f - t, 0, 0.7f), 0, true);
            FxLayers.Scorch(o, t, 0.1f, life, R * 0.35f, c.Seed);
            // The splits: long, with ore lit in every third, short ones between.
            float age = U(t, 0, 0.14f), left = U(life - t, 0, 0.4f);
            for (int i = 0; i < 16; i++)
            {
                bool minor = i >= 10;
                float angle = minor ? (i - 10 + 0.5f + 0.3f * Rnd(c.Seed, i, 149)) / 6 * 360 : (i + 0.5f * Rnd(c.Seed, i, 149)) / 10 * 360;
                int length = SkillFxArt.Step4(R * (minor ? 0.3f + 0.2f * Rnd(c.Seed, i, 150) : 0.6f + 0.4f * Rnd(c.Seed, i, 150)) * Out(age));
                bool ore = !minor && (i % 3) == 0;
                Put(o, FxShape.Crack, ore ? FxRamp.Spirit : FxRamp.Smoke, length, ore ? SkillFxArt.SplitFrame(i + c.Seed, t < 0.5f ? 0 : 1) : SkillFxArt.SplitFrame(i + c.Seed, 2),
                    Cos(angle) * length / 2, Sin(angle) * length / 2 * 0.9f, 0.9f * left, angle, true);
            }
            for (int ring = 0; ring < 3; ring++)
                FxLayers.Shock(o, ring == 1 ? FxRamp.Spirit : FxRamp.Dust, t, 0.12f * ring, Math.Min(60, R * (0.4f + 0.2f * ring)), 0, 0, 0.36f + 0.06f * ring, true);
            // The middle: a ball of dirt, a cloud.
            if (t < 0.06f) Put(o, FxShape.Lump, FxRamp.Dust, Even(Math.Min(48, R * 0.7f)), (int)(t * 50) & 3, 0, 2);
            if (In(t, 0.03f, 0.5f))
            {
                float u = U(t, 0.03f, 0.5f);
                PutLow(o, FxShape.Lump, FxRamp.Dust, Even(Math.Min(48, R * (0.4f + 0.3f * Out(u)))), 4 * (u < 0.4f ? 1 : 2) + ((int)(t * 12) & 3), 0, 2 + 8 * u, 0.8f * (1 - u));
            }
            // Earth thrown up: six columns near, then six further out.
            for (int i = 0; i < 6; i++)
            {
                float u = (t - 0.04f - 0.03f * i) / 0.7f;
                if (u >= 0 && u < 1)
                {
                    float angle = (i + 0.3f * Rnd(c.Seed, i, 151)) / 6 * 360;
                    EarthSpout(o, t, u, i, Cos(angle) * R * 0.42f, Sin(angle) * R * 0.34f, 12, 30 + 10 * Rnd(c.Seed, i, 152));
                }
                u = (t - 0.3f - 0.03f * i) / 0.6f;
                if (u >= 0 && u < 1)
                {
                    float angle = (i + 0.5f + 0.3f * Rnd(c.Seed, i, 153)) / 6 * 360;
                    EarthSpout(o, t, u, i + 3, Cos(angle) * R * 0.8f, Sin(angle) * R * 0.66f, 8, 16 + 6 * Rnd(c.Seed, i, 154));
                }
            }
            Dust(o, FxRamp.Dust, 12, t, 0.05f, R * 0.5f, R * 0.5f, c.Seed, 0, 360, 0.8f);
            FxLayers.Rubble(o, FxRamp.Dust, 8, t, 0.03f, R * 0.75f, c.Seed);
            FxLayers.Rubble(o, FxRamp.Spirit, 4, t, 0.1f, R * 0.5f, c.Seed + 5);
            FxLayers.Embers(o, FxRamp.Spirit, 12, t, 0.03f, R * 0.85f, c.Seed, 0, 0, 360, 0, 0.5f);
            return life;
        }

        // The broken floor: splits lying open, the ore in them glowing teal and going dull then dark; clods along
        // them; dust lifting off and settling.
        static float VeinQuakeScar(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 5f;
            float R = Math.Max(24, c.Size), fade = U(life - t, 0, 1.2f), open = Out(U(t, 0, 0.2f));
            Put(o, FxShape.Scorch, FxRamp.Smoke, SkillFxArt.Step4(R * 1.2f), 4 + (c.Seed & 3), 0, 0, 0.6f * open * fade, 0, true);
            if (t < 2f) Put(o, FxShape.Glow, FxRamp.Spirit, Even(R * 1.3f), 0, 0, 0, 0.4f * U(2f - t, 0, 1.5f) * open, 0, true);
            for (int i = 0; i < 16; i++)
            {
                bool minor = i >= 10;
                float angle = minor ? (i - 10 + 0.5f + 0.3f * Rnd(c.Seed, i, 149)) / 6 * 360 : (i + 0.5f * Rnd(c.Seed, i, 149)) / 10 * 360;
                float reach = R * (minor ? 0.3f + 0.2f * Rnd(c.Seed, i, 150) : 0.6f + 0.4f * Rnd(c.Seed, i, 150));
                int length = SkillFxArt.Step4(reach * (0.8f + 0.2f * open));
                bool ore = !minor && (i % 3) != 2;
                float late = 1.6f * Rnd(c.Seed, i, 155);
                int cooled = !ore ? 2 : t < 0.8f + late ? 0 : t < 2.4f + late ? 1 : 2;
                float cx = Cos(angle) * length / 2, cy = Sin(angle) * length / 2 * 0.9f;
                Put(o, FxShape.Crack, ore ? FxRamp.Spirit : FxRamp.Smoke, length, SkillFxArt.SplitFrame(i + c.Seed, cooled), cx, cy, 0.9f * fade, angle, true);
                if (minor) continue;
                float at = 1.2f + 0.6f * Rnd(c.Seed, i, 156);
                Put(o, FxShape.Chunk, FxRamp.Dust, 3 + (i % 3), i & 3, cx * at, cy * at, fade, 0, true);
                if (ore && cooled < 2 && Sin(t * 360 + i * 97) > 0.4f) Put(o, FxShape.Glint, FxRamp.Spirit, 5, cooled == 0 ? 1 : 0, cx * 1.5f, cy * 1.5f + 1, 0.9f * fade);
            }
            for (int i = 0; i < 5; i++)
            {
                float strength = U(t, 0.2f, 0.8f) * U(3.6f - t, 0, 1.5f);
                if (strength <= 0) continue;
                float u = (t * 0.4f + Rnd(c.Seed, i, 157)) % 1f;
                PutLow(o, FxShape.Smoke, FxRamp.Dust, Even(10 + 8 * u), Math.Min(3, 1 + (int)(u * 3)), (Rnd(c.Seed, i, 158) - 0.5f) * R * 1.4f + 3 * Sin(t * 40 + i * 90),
                    (Rnd(c.Seed, i, 159) - 0.5f) * R * 0.7f + 18 * u, 0.6f * strength * (1 - u));
            }
            for (int i = 0; i < 10; i++)
            {
                float u = (t * 0.3f + Rnd(c.Seed, i, 160)) % 1f;
                Put(o, FxShape.Dot, (i % 3) == 0 && t < 3 ? FxRamp.Spirit : FxRamp.Dust, 1, 2, (Rnd(c.Seed, i, 161) - 0.5f) * R * 1.5f + 4 * Sin(t * 50 + i * 37),
                    (Rnd(c.Seed, i, 162) - 0.5f) * R * 0.9f + u * 24, fade * Math.Min(1, 3 * (1 - u)));
            }
            FxLayers.Light(o, FxRamp.Spirit, R * 0.8f, 0.45f * U(2.4f - t, 0, 2.4f));
            return life;
        }

        // ---- the void lord · 검은 구멍 ----

        // The void's violet is the lord's; the devourer's void is the blue of a deep night.
        static FxRamp VoidOwn(in BossContext c) => c.Ramp == FxRamp.Night ? FxRamp.Night : FxRamp.Violet;

        // Stars wheeling round the lord and drawn in. At the reach a ring of broken arcs turns one way and a thinner
        // one the other, both wavering in and out so the edge seems to bend (under the warnings); stars circle in
        // from there, each with the streak it leaves, quicker and more of them as the wind-up fills; Count dark seeds
        // (the holes to come) orbit close in and swell; the middle goes dark.
        static void VoidGather(in BossContext c, float t, List<FxStamp> o)
        {
            var own = VoidOwn(c);
            float R = Math.Max(32, c.Size), p = Math.Clamp(c.Progress, 0, 1);
            int holes = c.Count > 0 ? c.Count : 3;
            Put(o, FxShape.Glow, own, Even(R * (0.9f + 0.6f * p)), 0, 0, 0, 0.3f + 0.4f * p, 0, true);
            Put(o, FxShape.Scorch, FxRamp.Smoke, SkillFxArt.Step4(R * (0.4f + 0.5f * p)), 4 + (c.Seed & 3), 0, 0, 0.4f + 0.4f * p, 0, true);
            // The bent edge.
            int turn = (int)(t * 8);
            float bend = 0.04f * Sin(t * 260);
            PutLow(o, FxShape.Broken, own, SkillFxArt.Even(Math.Min(152, 2 * R * 0.94f) * (1 + bend)), SkillFxArt.BrokenFrame(2, 6, turn), 0, 0, 0.5f + 0.4f * p);
            PutLow(o, FxShape.Broken, FxRamp.Cold, SkillFxArt.Even(Math.Min(136, 2 * R * 0.84f) * (1 - bend)), SkillFxArt.BrokenFrame(1, 5, 7 - turn), 0, 0, 0.3f + 0.35f * p);
            PutLow(o, FxShape.Edge, own, SkillFxArt.Even(Math.Min(160, 2 * R)), 1, 0, 0, 0.3f + 0.3f * p);
            // Rings falling in.
            for (int k = 0; k < 2; k++)
            {
                float u = (t * (0.7f + 0.5f * p) + 0.5f * k) % 1f;
                PutLow(o, FxShape.Edge, k == 0 ? own : FxRamp.Cold, SkillFxArt.Even(2 * R * 0.8f * (1 - u) * (1 - u) + 10), 1, 0, 0, Math.Min(1, 3 * u) * (0.3f + 0.4f * p));
            }
            // Stars wheeling in.
            int stars = 16 + (int)(16 * p);
            for (int i = 0; i < stars; i++)
            {
                float speed = (0.3f + 0.25f * Rnd(c.Seed, i, 163)) * (1 + 0.8f * p);
                float u = (t * speed + Rnd(c.Seed, i, 164)) % 1f;
                float turned = Rnd(c.Seed, i, 165) * 360 + 420 * u * u + 40 * t;
                float far = R * 0.95f * (1 - u) * (1 - 0.3f * u) + 5;
                float x = Cos(turned) * far, y = Sin(turned) * far * 0.85f;
                float alpha = Math.Min(1, 8 * u) * (0.75f + 0.25f * p);
                Put(o, FxShape.Streak, (i & 1) == 0 ? own : FxRamp.Cold, Even(8 + 10 * u), 1 + (i & 1), x + Sin(turned) * 3, y - Cos(turned) * 3 * 0.85f, 0.6f * alpha, turned + 90 + 25 * u);
                if ((i & 1) == 0) Put(o, FxShape.Glint, (i & 2) == 0 ? FxRamp.Cold : own, u < 0.6f ? 5 : 7, u < 0.6f ? 0 : 1, x, y, alpha);
                else Put(o, FxShape.Dot, (i & 2) == 0 ? own : FxRamp.Cold, 2, 3, x, y, alpha);
            }
            // The seeds of the holes, orbiting close and swelling.
            for (int i = 0; i < holes; i++)
            {
                float angle = i * 360f / holes - 130 * t, far = R * (0.3f - 0.08f * p);
                float x = Cos(angle) * far, y = Sin(angle) * far * 0.85f;
                Mote(o, own, 6 + 8 * p, 4, t, i, x, y, 0.9f);
                Put(o, FxShape.Edge, own, SkillFxArt.Even(8 + 9 * p), 1, x, y, 0.5f + 0.4f * p);
                if (p > 0.5f && ((int)(t * 10) + i) % 3 != 0) Put(o, FxShape.Dot, FxRamp.Cold, 1, 3, x + 1, y + 1, 0.9f);
            }
            // The heart of it.
            float beat = p > 0.8f ? 0.5f + 0.5f * Sin(t * 1300) : 0;
            Mote(o, own, 8 + 8 * p + 2 * beat, 4, t, 9, 0, 0, 0.9f);
            Mote(o, own, 4 + 4 * p, 1, t, 10, 0, 0, 0.5f + 0.4f * p);
            Put(o, FxShape.Glint, FxRamp.Cold, Odd(6 + 10 * p + 4 * beat), p > 0.6f ? 2 : 0, 0, 0, 0.4f + 0.5f * p);
            FxLayers.Light(o, own, R * (0.4f + 0.4f * p), 0.3f + 0.4f * p, 0, 0, p > 0.7f ? 2 : 1);
        }

        // A hole closing on itself and going off. For an instant it folds: rings drop into a black middle and
        // streaks are dragged after them; then a white star bursts out of it, rings of frost and violet over the
        // floor, stars and shards thrown out, and the dark hangs a moment where it was.
        static float VoidCollapse(in BossContext c, float t, List<FxStamp> o)
        {
            var own = VoidOwn(c);
            const float life = 1.2f, fold = 0.14f;
            float R = Math.Max(16, c.Size);
            Put(o, FxShape.Scorch, FxRamp.Smoke, SkillFxArt.Step4(R * (t < fold ? 1.2f - 0.7f * t / fold : 0.9f)), 4 + (c.Seed & 3), 0, 0, 0.75f * U(life - t, 0, 0.5f), 0, true);
            if (t < fold)
            {
                float p = t / fold;
                for (int ring = 0; ring < 3; ring++)
                {
                    float q = SkillFx.Frac(p + ring / 3f);
                    PutLow(o, FxShape.Edge, ring == 1 ? FxRamp.Cold : own, SkillFxArt.Even(2 * R * (1.1f - q)), 1 + (ring & 1), 0, 0, 0.4f + 0.6f * q);
                }
                for (int i = 0; i < 14; i++)
                {
                    float q = SkillFx.Frac(p * 1.2f + Rnd(c.Seed, i, 166)), dir = i * 360f / 14 + 100 * q, far = R * 1.2f * (1 - q * q);
                    Put(o, FxShape.Streak, (i & 1) == 0 ? own : FxRamp.Cold, Even(6 + 8 * (1 - q)), 1, Cos(dir) * far, Sin(dir) * far * 0.85f, 0.5f + 0.5f * q, dir + 180);
                }
                Mote(o, own, R * (1.0f - 0.7f * p), 4, t, 0, 0, 1);
                Put(o, FxShape.Edge, FxRamp.Cold, SkillFxArt.Even(R * (1.1f - 0.75f * p)), 1, 0, 1, 0.9f);
                FxLayers.Light(o, own, R * 1.2f, 0.6f, 0, 0, 1);
                return life;
            }
            float a = t - fold, u = a / (life - fold);
            // The white star: a core that swells and thins, a glint through it, rays.
            if (a < 0.3f)
            {
                float f = a / 0.3f;
                Put(o, FxShape.Lump, own, Even(R * (0.7f + 0.6f * Out(f))), 4 * 2 + ((int)(t * 16) & 3), 0, 2, 0.8f * (1 - f));
                Put(o, FxShape.Lump, FxRamp.Cold, Even(R * (0.4f + 0.5f * Out(f))), 4 * (f < 0.5f ? 0 : 1) + ((int)(t * 16) & 3), 0, 2, 1 - f * f);
                Put(o, FxShape.Glint, FxRamp.Cold, Odd(Math.Min(41, R * (1.0f + 0.8f * Out(f)))), 2, 0, 2, 1 - f);
                for (int i = 0; i < 8; i++)
                {
                    float dir = i * 45 + 22 * (c.Seed & 1), far = R * (0.3f + 0.9f * Out(f));
                    Put(o, FxShape.Streak, (i & 1) == 0 ? FxRamp.Cold : own, Even(R * (0.5f - 0.3f * f)), 2 - (i & 1), Cos(dir) * far, Sin(dir) * far * 0.85f + 2, 1 - f, dir);
                }
            }
            if (a < 0.06f) FxLayers.Light(o, FxRamp.Cold, R * 2.2f, 1, 0, 0, 3);
            FxLayers.Light(o, own, R * 1.6f, 0.8f * U(0.6f - a, 0, 0.6f), 0, 0, 2);
            for (int ring = 0; ring < 3; ring++)
                FxLayers.Shock(o, ring == 1 ? own : FxRamp.Cold, t, fold + 0.08f * ring, R * (0.7f + 0.25f * ring), 0, 0, 0.36f, true);
            // Stars and shards thrown out, arcing down.
            for (int i = 0; i < 12; i++)
            {
                float p = a / (0.4f + 0.3f * Rnd(c.Seed, i, 167));
                if (p >= 1) continue;
                float dir = i * 30 + 15 * Rnd(c.Seed, i, 168), go = R * (0.2f + 1.1f * Out(p));
                float x = Cos(dir) * go, y = Sin(dir) * go * 0.85f + 14 * p * (1 - p);
                if ((i & 1) == 0) Put(o, FxShape.Shard, (i & 2) == 0 ? FxRamp.Cold : own, 5 + (i & 3), 2, x, y, 1 - p * p, dir);
                else Put(o, FxShape.Glint, FxRamp.Cold, p < 0.5f ? 7 : 5, p < 0.5f ? 1 : 0, x, y, 1 - p * p);
            }
            FxLayers.Embers(o, own, 10, t, fold, R * 0.9f, c.Seed, 0, 0, 360, 0, 0.5f);
            // The dark left hanging where the hole was, a ring round it.
            Put(o, FxShape.Scorch, own, SkillFxArt.Step4(R * 0.8f), 4 + ((c.Seed + 1) & 3), 0, 0, 0.6f * (1 - u), 0, true);
            PutLow(o, FxShape.Broken, own, SkillFxArt.Even(R * 1.2f), SkillFxArt.BrokenFrame(2, 6, (int)(t * 8)), 0, 0, 0.7f * U(a, 0.2f, 0.4f) * (1 - u));
            return life;
        }

        // Where a hole was: a dark ring lying on the floor that slowly turns and thins, the floor inside it dimmed,
        // star dust scattered over it that twinkles and goes out a grain at a time, a few motes still drifting up.
        static float VoidStardust(in BossContext c, float t, List<FxStamp> o)
        {
            var own = VoidOwn(c);
            const float life = 4.5f;
            float R = Math.Max(16, c.Size), fade = U(life - t, 0, 1.2f), open = Out(U(t, 0, 0.2f));
            Put(o, FxShape.Scorch, FxRamp.Smoke, SkillFxArt.Step4(R * 1.1f), 4 + (c.Seed & 3), 0, 0, 0.7f * open * fade, 0, true);
            Put(o, FxShape.Wash, own, Even(R * 1.5f), c.Seed & 3, 0, 0, 0.45f * open * U(3.5f - t, 0, 2f), 0, true);
            Put(o, FxShape.Edge, own, SkillFxArt.Even(R * 1.1f * (0.9f + 0.1f * open)), 3, 0, 0, 0.8f * fade, 0, true);
            Put(o, FxShape.Broken, own, SkillFxArt.Even(R * 1.35f), SkillFxArt.BrokenFrame(1, 6, (int)(t * 2.5f)), 0, 0, 0.6f * fade * U(3.5f - t, 0, 1.5f), 0, true);
            Put(o, FxShape.Edge, FxRamp.Smoke, SkillFxArt.Even(R * 0.9f), 2, 0, 0, 0.7f * fade, 0, true);
            // Star dust over the floor.
            for (int i = 0; i < 28; i++)
            {
                float gone = 1.2f + 3.2f * Rnd(c.Seed, i, 169);
                if (t > gone) continue;
                float angle = i * 137.5f, far = R * (0.15f + 0.85f * (float)Math.Sqrt((i + 0.5f) / 28)) * (0.7f + 0.3f * open);
                float x = Cos(angle) * far, y = Sin(angle) * far * 0.85f;
                float wink = Sin(t * (200 + 90 * Rnd(c.Seed, i, 170)) + i * 71), a = Math.Min(1, (gone - t) * 2);
                var ramp = (i % 3) == 0 ? own : FxRamp.Cold;
                if (wink > 0.9f && (i % 4) == 0) Put(o, FxShape.Glint, ramp, 5, 0, x, y, a);
                else Put(o, FxShape.Dot, ramp, 1, wink > 0.3f ? 3 : wink > -0.4f ? 2 : 1, x, y, a * (0.55f + 0.45f * Math.Max(0, wink)), 0, true);
            }
            // Motes still lifting off it.
            for (int i = 0; i < 5; i++)
            {
                float strength = U(3.4f - t, 0, 1.5f);
                if (strength <= 0) break;
                float u = (t * 0.4f + Rnd(c.Seed, i, 171)) % 1f;
                Mote(o, own, 4 - 2 * u, 2 + (i & 1), t, i, (Rnd(c.Seed, i, 172) - 0.5f) * R * 1.1f + 2 * Sin(t * 70 + i * 90), (Rnd(c.Seed, i, 173) - 0.5f) * R * 0.5f + 22 * u,
                    0.7f * strength * (1 - u));
            }
            FxLayers.Light(o, own, R * 0.9f, 0.4f * U(2.5f - t, 0, 2.5f));
            return life;
        }

        // ---- the crown wraith · 번개 낙인 ----

        // The sky going dark over the arena. Storm cloud gathers high over the middle, a few heaps at first and a
        // bank of them by the end, dark bellies and violet tops, drifting (all under the warnings); lightning jumps
        // between the heaps, oftener as the wind-up fills, and a thread or two reaches down and stops short; the
        // floor under it takes a faint violet cast; sparks drizzle.
        static void WraithGather(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(48, c.Size > 0 ? c.Size : c.Inner), p = Math.Clamp(c.Progress, 0, 1);
            float sky = R * 0.66f;
            int low = o.Count;
            Put(o, FxShape.Glow, FxRamp.Violet, Even(R * (0.6f + 0.5f * p)), 0, 0, 0, 0.2f + 0.3f * p, 0, true);
            // The bank: dark bellies below, paler heads above, lit violet along the top.
            int heaps = 7 + (int)(9 * p);
            for (int i = 0; i < heaps; i++)
            {
                float born = U(p, i < 7 ? 0 : (i - 7) / 9f * 0.85f, i < 7 ? 0.15f : (i - 7) / 9f * 0.85f + 0.15f);
                int slot = (i * 7) % 16;
                float x = ((slot + Rnd(c.Seed, i, 174)) / 16 - 0.5f) * R * 1.8f + 5 * Sin(t * 22 + i * 60), y = sky + ((i & 1) - 0.5f) * R * 0.16f + (Rnd(c.Seed, i, 175) - 0.5f) * R * 0.1f;
                float size = 26 + 20 * Rnd(c.Seed, i, 176);
                Put(o, FxShape.Lump, FxRamp.Smoke, Even(size), 4 * 4 + (((int)(t * 3) + i) & 3), x, y - 3, 0.75f * born);
                Put(o, FxShape.Lump, FxRamp.Smoke, Even(size * 0.8f), 4 * 3 + (((int)(t * 3) + i + 1) & 3), x + 2, y + 2, 0.75f * born);
                if ((i & 1) == 0) Put(o, FxShape.Lump, FxRamp.Violet, Even(size * 0.4f), 4 * 4 + (((int)(t * 3) + i) & 3), x - size * 0.15f, y + size * 0.22f, 0.6f * born);
            }
            // Rain of sparks under it.
            for (int i = 0; i < 8; i++)
            {
                float u = (t * (0.7f + 0.5f * Rnd(c.Seed, i, 177)) + Rnd(c.Seed, i, 178)) % 1f;
                Put(o, FxShape.Dot, (i & 1) == 0 ? FxRamp.Bolt : FxRamp.Violet, 1, 3, (Rnd(c.Seed, i, 179) - 0.5f) * R * 1.4f, sky - 10 - u * R * 0.5f, (0.3f + 0.5f * p) * (1 - u));
            }
            Lower(o, low);
            // Lightning between the heaps: a strike every so often, each lit for a blink; threads reaching down.
            float pace = 1.6f + 2.4f * p;
            int strike = (int)(t * pace);
            float into = (t * pace - strike) / pace;
            int strikes = p > 0.6f ? 2 : 1;
            for (int k = 0; k < strikes; k++)
            {
                float on = Flick(into - 0.09f * k);
                if (on <= 0) continue;
                int s = c.Seed + strike * 7 + k * 3;
                float x0 = (Rnd(s, 0, 180) - 0.5f) * R * 1.4f, y0 = sky + (Rnd(s, 1, 181) - 0.5f) * R * 0.2f;
                float x1 = x0 + (Rnd(s, 2, 182) - 0.5f) * R * 0.9f, y1 = sky + (Rnd(s, 3, 183) - 0.5f) * R * 0.2f;
                LongArc(o, t, x0, y0, x1, y1, s, p > 0.7f, 0.9f * on, true, 5);
                Put(o, FxShape.Glint, FxRamp.Bolt, 7, 1, x0, y0, on);
                if (p > 0.35f)
                {
                    float reach = R * (0.12f + 0.3f * p);
                    Arc(o, t, x1, y1, x1 + (Rnd(s, 4, 184) - 0.5f) * 16, y1 - reach, s + 1, false, 0.8f * on);
                }
                FxLayers.Light(o, k == 0 ? FxRamp.Bolt : FxRamp.Violet, R * 0.5f, (0.4f + 0.3f * p) * on, (x0 + x1) / 2, sky - R * 0.2f, 2);
            }
        }

        // The great bolt. Down out of the dark onto the brand, struck twice and a third time dimmer, forking on the
        // way; a star and a ball of light where it lands; rings over the floor; the charge running out over the
        // floor in crawling arcs, once to the reach and again past it; the floor left charged a moment; sparks.
        static float WraithBolt(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.2f;
            float R = Math.Max(20, c.Size), high = 150;
            float on = Math.Max(Flick(t), Math.Max(Flick(t - 0.2f), 0.7f * Flick(t - 0.42f)));
            Put(o, FxShape.Glow, FxRamp.Violet, Even(R * (1.1f + 0.9f * Out(U(t, 0, 0.2f)))), 0, 0, 0, 0.7f * U(1f - t, 0, 0.7f), 0, true);
            Put(o, FxShape.Wash, FxRamp.Bolt, Even(Math.Min(48, R * 1.0f)), (int)(t * 8) & 3, 0, 0, 0.6f * U(1.1f - t, 0, 0.6f), 0, true);
            FxLayers.Scorch(o, t, 0.04f, life, R * 0.45f, c.Seed);
            if (on > 0)
            {
                int flick = (int)(t * 25);
                float mx = (Rnd(c.Seed + flick, 0, 185) - 0.5f) * 18, my = high * 0.5f;
                // A violet sheath behind, the bolt itself thick over it.
                LongArc(o, t, mx * 0.4f + 2, high, mx + 2, my, c.Seed + 11, false, 0.6f * on, true, 7);
                LongArc(o, t, mx + 2, my, 2, 0, c.Seed + 13, false, 0.6f * on, true, 7);
                LongArc(o, t, mx * 0.4f, high, mx, my, c.Seed, true, on, true, 4);
                LongArc(o, t, mx, my, 0, 0, c.Seed + 3, true, on, true, 4);
                for (int b = 0; b < 4; b++)
                {
                    float at = 0.2f + 0.6f * Rnd(c.Seed + flick, b, 186), side = (b & 1) == 0 ? 1 : -1;
                    float bx = at < 0.5f ? mx * at * 2 : mx + (mx * 0.4f - mx) * (at - 0.5f) * 2, by = high * at;
                    float ex = bx + side * (12 + 14 * Rnd(c.Seed, b, 187)), ey = by - 14 - 10 * Rnd(c.Seed, b, 188);
                    Arc(o, t, bx, by, ex, ey, c.Seed + b + 9, false, on * 0.85f);
                    if ((b & 1) == 0) Arc(o, t, ex, ey, ex + side * 8, ey - 12, c.Seed + b + 19, false, on * 0.6f);
                }
                Put(o, FxShape.Lump, FxRamp.Violet, Even(R * 0.55f), 4 * 2 + (flick & 3), 0, 4, 0.7f * on);
                Put(o, FxShape.Lump, FxRamp.Bolt, Even(R * 0.36f), flick & 3, 0, 4, on);
                Put(o, FxShape.Glint, FxRamp.Bolt, Odd(Math.Min(33, R * 0.8f)), 2, 0, 4, on);
                FxLayers.Light(o, FxRamp.Bolt, R * 2.4f, on, 0, 0, 3);
                FxLayers.Light(o, FxRamp.Violet, R * 1.2f, 0.7f * on, 0, high * 0.5f, 2);
            }
            FxLayers.Light(o, FxRamp.Violet, R * 1.3f, 0.6f * U(0.9f - t, 0, 0.7f), 0, 0, 1);
            FxLayers.Shock(o, FxRamp.Bolt, t, 0.02f, R * 0.8f, 0, 0, 0.3f, true);
            FxLayers.Shock(o, FxRamp.Violet, t, 0.12f, R, 0, 0, 0.36f, true);
            FxLayers.Shock(o, FxRamp.Bolt, t, 0.22f, R * 0.7f, 0, 0, 0.3f, true);
            // The charge running out over the floor.
            Crawl(o, t, 0.03f, 0.5f, R * 0.8f, 7, c.Seed);
            Crawl(o, t, 0.3f, 0.85f, R * 1.1f, 6, c.Seed + 31);
            for (int i = 0; i < 6; i++)
            {
                float p = (t - 0.08f - 0.03f * i) / 0.5f;
                if (p < 0 || p >= 1) continue;
                float dir = i * 60 + 25 * Rnd(c.Seed, i, 189), far = R * (0.5f + 0.6f * Out(p));
                Put(o, FxShape.Glint, (i & 1) == 0 ? FxRamp.Bolt : FxRamp.Violet, 5, p < 0.4f ? 1 : 0, Cos(dir) * far, Sin(dir) * far * 0.9f, 1 - p);
            }
            FxLayers.Embers(o, FxRamp.Bolt, 12, t, 0.02f, R, c.Seed, 0, 0, 360, 0, 0.45f);
            FxLayers.Embers(o, FxRamp.Violet, 6, t, 0.22f, R * 0.8f, c.Seed + 7, 0, 0, 360, 0, 0.45f);
            FxLayers.Plumes(o, 3, t, 0.6f, R * 0.5f, c.Seed, 0, 4, 0.55f);
            return life;
        }

        // The brand burnt into the floor: soot with short splits off it, the charge still lying on it at first; a
        // spark snaps across it now and then, rarer as it dies; cinders of light wink out; a little smoke.
        static float WraithScorch(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 4.5f;
            float R = Math.Max(16, c.Size), fade = U(life - t, 0, 1.2f), open = Out(U(t, 0, 0.2f));
            Put(o, FxShape.Scorch, FxRamp.Smoke, SkillFxArt.Step4(R * 1.5f), 4 + (c.Seed & 3), 0, 0, 0.8f * open * fade, 0, true);
            Put(o, FxShape.Scorch, FxRamp.Smoke, SkillFxArt.Step4(R * 0.8f), 4 + ((c.Seed + 2) & 3), 0, 0, 0.7f * open * fade, 0, true);
            Put(o, FxShape.Wash, FxRamp.Bolt, Even(Math.Min(48, R * 1.1f)), (int)(t * 4) & 3, 0, 0, 0.5f * U(1.8f - t, 0, 1.4f), 0, true);
            Put(o, FxShape.Glow, FxRamp.Violet, Even(R * 1.5f), 0, 0, 0, 0.4f * U(2f - t, 0, 1.6f) * open, 0, true);
            for (int i = 0; i < 9; i++)
            {
                float angle = (i + 0.5f * Rnd(c.Seed, i, 190)) / 9 * 360;
                int length = SkillFxArt.Step4(R * (0.4f + 0.4f * Rnd(c.Seed, i, 191)) * (0.7f + 0.3f * open));
                float late = 1.2f * Rnd(c.Seed, i, 192);
                bool lit = (i % 3) == 0;
                int cooled = !lit ? 2 : t < 0.5f + late ? 0 : t < 1.6f + late ? 1 : 2;
                Put(o, FxShape.Crack, lit ? FxRamp.Bolt : FxRamp.Smoke, length, SkillFxArt.SplitFrame(i + c.Seed, cooled), Cos(angle) * (R * 0.2f + length / 2f),
                    Sin(angle) * (R * 0.2f + length / 2f) * 0.9f, 0.9f * fade, angle, true);
            }
            // Sparks snapping across it: every so often, for a blink, rarer and shorter as it dies.
            float pace = 4.5f - 0.8f * t;
            if (t < 3.6f && pace > 0.5f)
            {
                int snap = (int)(t * pace);
                float into = (t * pace - snap) / pace;
                if (into < 0.09f && ((snap + c.Seed) % 4) != 3)
                {
                    int s = c.Seed + snap * 5;
                    float a0 = Rnd(s, 0, 193) * 360, a1 = a0 + 90 + 120 * Rnd(s, 1, 194);
                    float r0 = R * (0.15f + 0.5f * Rnd(s, 2, 195)), r1 = R * (0.3f + 0.5f * Rnd(s, 3, 196)) * U(4f - t, 0, 3f);
                    float x0 = Cos(a0) * r0, y0 = Sin(a0) * r0 * 0.85f, x1 = Cos(a1) * r1, y1 = Sin(a1) * r1 * 0.85f + 3;
                    Arc(o, t, x0, y0, x1, y1, s, false, 0.9f);
                    Put(o, FxShape.Glint, FxRamp.Bolt, 5, 1, x1, y1, 0.9f);
                    FxLayers.Light(o, FxRamp.Bolt, R * 0.7f, 0.5f, x1, y1, 2);
                }
            }
            // Cinders of light winking out.
            for (int i = 0; i < 12; i++)
            {
                float gone = 0.8f + 2.6f * Rnd(c.Seed, i, 197);
                if (t > gone || (((int)(t * 6) + i * 3) % 4) == 0) continue;
                float angle = i * 137.5f, far = R * (0.15f + 0.75f * Rnd(c.Seed, i, 198));
                Put(o, FxShape.Dot, (i % 3) == 0 ? FxRamp.Violet : FxRamp.Bolt, 1, t < gone * 0.5f ? 3 : 2, Cos(angle) * far, Sin(angle) * far * 0.85f + 1, Math.Min(1, (gone - t) * 2));
            }
            for (int i = 0; i < 3; i++)
            {
                float strength = U(t, 0.1f, 0.5f) * U(2.6f - t, 0, 1.2f);
                if (strength <= 0) continue;
                float u = (t * 0.5f + Rnd(c.Seed, i, 199)) % 1f;
                int from = o.Count;
                Put(o, FxShape.Plume, FxRamp.Smoke, Even(8 + 6 * u), Math.Min(5, 1 + (int)(u * 5)), (Rnd(c.Seed, i, 200) - 0.5f) * R * 0.9f, (Rnd(c.Seed, i, 201) - 0.5f) * R * 0.4f + 24 * u,
                    0.65f * strength * (1 - 0.6f * u));
                Lower(o, from);
            }
            FxLayers.Light(o, FxRamp.Violet, R * 0.8f, 0.4f * U(2f - t, 0, 2f));
            return life;
        }
    }
}
