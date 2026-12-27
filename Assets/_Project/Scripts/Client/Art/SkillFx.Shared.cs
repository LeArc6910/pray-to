using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The names, measures and small shapes more than one class's effects are made of (SkillFx.New.<Class>.cs).
    static partial class SkillFx
    {
        // ---- the classes' own colours by name ----

        const FxRamp Steel = FxRamp.Steel, Gold = FxRamp.Gold, Holy = FxRamp.Holy, Blood = FxRamp.Blood, Pink = FxRamp.Blossom;
        const FxRamp Dusk = FxRamp.Shade, Venom = FxRamp.Leaf, Gore = FxRamp.Blood, Knife = FxRamp.Steel;
        const FxRamp Wraith = FxRamp.Soul, Ivory = FxRamp.Dust, Murk = FxRamp.Leaf, Gloom = FxRamp.Shade;

        // ---- reaches the sheets and the simulation have, in pixels ----

        // A field of three tiles and an aura of three and a half round the body, each with the caster's own body added.
        const float FieldReach = (3f + 0.35f) * 16, AuraReach = (3.5f + 0.35f) * 16;
        // The ice wall: how far ahead it stands and how far apart its blocks are.
        const float WallAhead = 2 * 16, WallStep = 16;
        // How far round it a combustion or a shatter bursts.
        const float Pop = 2 * 16;
        // The berserker's chain and the ground's rift, as the sheet has them.
        const float ChainReach = 96, RiftReach = 160;

        // ---- shapes ----

        // The edge of a reach: the thin ring, or for one too wide to be one picture, strokes laid round it.
        static void Reach(List<FxStamp> o, FxRamp ramp, float t, float from, float R, int thick = 2, float life = 0.34f, bool ground = false, int strokes = 20)
        {
            if (2 * R <= 160)
            {
                Ring(o, ramp, t, from, R, thick, 0.12f, life, ground: ground);
                return;
            }
            if (!In(t, from, from + life)) return;
            float k = (t - from) / life, at = R * (0.3f + 0.7f * Out(U(t, from, from + 0.12f)));
            for (int i = 0; i < strokes; i++)
            {
                float angle = (i + 0.5f) / strokes * 360;
                Put(o, FxShape.Streak, ramp, 12, k < 0.5f ? Math.Min(3, thick) : 1, Cos(angle) * at, Sin(angle) * at, k < 0.5f ? 1 : 1 - (k - 0.5f) / 0.5f, angle + 90, ground);
            }
        }

        // A place inside the reach for the i-th of a skill's marks (where an enemy might stand), the same every frame.
        static void Spot(int seed, int i, int count, float R, out float x, out float y)
        {
            float angle = (i + 0.6f * Rnd(seed, i, 51)) / count * 360 + 20, far = R * (0.35f + 0.5f * Rnd(seed, i, 52));
            x = Cos(angle) * far;
            y = Sin(angle) * far * 0.9f;
        }

        // Drops of blood thrown from a blow, falling short: dots that hop and darken.
        static void Spatter(List<FxStamp> o, int count, float t, float from, float far, int seed, float cx, float cy, float cone = 360, float toward = 0)
        {
            Fly(o, FxShape.Dot, Blood, 2, 1, count, t, from, 0.3f, far * 0.3f, far, seed, 5, -4, cx, cy, false, cone, toward);
            Fly(o, FxShape.Dot, Blood, 1, 0, count, t, from + 0.02f, 0.36f, far * 0.4f, far * 1.25f, seed + 7, 7, -5, cx, cy, false, cone, toward);
        }

        // The body going out, or coming back: smoke shut in on where it stands and a ring on the floor closing.
        static void ShadeVanish(List<FxStamp> o, float t, float from, int seed, float cx = 0, float cy = 0, float life = 0.34f)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            for (int i = 0; i < 5; i++)
            {
                float turn = i * 72 + 40 * Rnd(seed, i, 323), far = 11 * (1 - Out(u));
                Put(o, FxShape.Lump, Dusk, 10 + 2 * (i % 3), (2 + (i & 1) + (u > 0.5f ? 1 : 0)) * 4 + (i & 3), cx + Cos(turn) * far, cy + Body + Sin(turn) * far * 0.8f + (i - 2) * 3 + 6 * u, 0.9f * (1 - u * u));
            }
            Put(o, FxShape.Edge, Dusk, SkillFxArt.Even(30 - 22 * Out(u)), 1, cx, cy, 0.8f * (1 - u), 0, true);
            Put(o, FxShape.Shadow, FxRamp.Smoke, SkillFxArt.Even(12 + 8 * u), 0, cx, cy, 0.6f * (1 - u), 0, true);
        }

        static void Sprig(List<FxStamp> o, FxRamp ramp, int size, int frame, float x, float y, float alpha = 1, float angle = 0, bool ground = false) =>
            Put(o, FxShape.Sprig, ramp, size, frame, x, y, alpha, angle, ground);

        // Roots out of the ground on a ring: each grows fast one after another, stands, and sinks back at the end.
        // lean tips them toward the middle (or away, when negative).
        static void Roots(List<FxStamp> o, float t, float from, float until, int count, float radius, float tall, int seed, float lean = 20, float cx = 0, float cy = 0)
        {
            if (!In(t, from, until)) return;
            for (int i = 0; i < count; i++)
            {
                float start = from + 0.025f * i * (6f / count) + 0.04f * Rnd(seed, i, 24);
                float grown = Out(U(t, start, start + 0.16f)) * (1 - U(t, until - 0.2f, until));
                int length = 2 * (int)Math.Round(tall * (0.75f + 0.5f * Rnd(seed, i, 25)) * grown / 2);
                if (length < 4) continue;
                float around = (i + 0.5f * Rnd(seed, i, 26)) / count * 360;
                float x = cx + Cos(around) * radius, y = cy + Sin(around) * radius * 0.6f;
                float angle = 90 + lean * Cos(around) + 8 * (Rnd(seed, i, 27) - 0.5f);
                Sprig(o, FxRamp.Leaf, length, SkillFxArt.SprigRoot + (i & 3), x + Cos(angle) * length / 2f, y + Sin(angle) * length / 2f, 1, angle);
            }
        }

        // Souls drawn in to a point: each a wisp from somewhere round it on a curling path, slow at first and quick at
        // the end, its head leading and its tail behind.
        static void SoulsIn(List<FxStamp> o, FxRamp ramp, int count, float t, float from, float life, float near, float far, int seed, float cx = 0, float cy = Body, int size = 5,
            float curl = 110)
        {
            for (int i = 0; i < count; i++)
            {
                float start = from + life * 0.45f * Rnd(seed, i, 61);
                float u = (t - start) / (life * 0.55f);
                if (u < 0 || u >= 1) continue;
                float angle = (i + 0.7f * Rnd(seed, i, 62)) / count * 360, reach = near + (far - near) * Rnd(seed, i, 63), side = (i & 1) == 0 ? curl : -curl;
                float e = u * u, next = Math.Min(1, u + 0.05f) * Math.Min(1, u + 0.05f);
                float x = Cos(angle + side * e) * reach * (1 - e), y = Sin(angle + side * e) * reach * (1 - e) * 0.85f;
                float x1 = Cos(angle + side * next) * reach * (1 - next), y1 = Sin(angle + side * next) * reach * (1 - next) * 0.85f;
                Put(o, FxShape.Wisp, ramp, size, ((int)(t * 12) + i) & 3, cx + x, cy + y, Math.Min(1, u * 6), (float)Math.Atan2(y1 - y, x1 - x) * Deg);
            }
        }

        // A cut's length in steps of four pixels (a line may be longer than Step4 allows).
        static int CutLength(float length) => Math.Max(4, 4 * (int)Math.Round(length / 4));

        // The line a cut leaves, centred on a point: full at once, then thinner, then breaking up.
        static void Slash(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float length, int thick, float cx, float cy, float angle, float alpha = 1)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            int now = u < 0.35f ? thick : Math.Max(1, thick - 1), faded = u < 0.45f ? 0 : u < 0.75f ? 1 : 2;
            Put(o, FxShape.Cut, ramp, CutLength(length), now + 4 * faded, cx, cy, alpha * (u < 0.6f ? 1 : 1 - (u - 0.6f) / 0.4f), angle);
        }

        // The same drawn from the sheath: it runs out from where the hand is to its whole length in a twentieth of a second.
        static void SwordDraw(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float length, int thick, float x, float y, float angle, float alpha = 1)
        {
            float gone = length * Out(U(t, from, from + 0.05f));
            Slash(o, ramp, t, from, life, gone, thick, x + Cos(angle) * gone / 2, y + Sin(angle) * gone / 2, angle, alpha);
        }

        // Petals thrown out from a point: out fast, then tumbling and sinking.
        static void PetalsOut(List<FxStamp> o, int count, float t, float from, float life, float near, float far, int seed, float cx = 0, float cy = Body,
            float cone = 360, float toward = 0, float sink = 7)
        {
            if (!In(t, from, from + life)) return;
            for (int i = 0; i < count; i++)
            {
                float u = (t - from) / (life * (0.7f + 0.3f * Rnd(seed, i, 321)));
                if (u >= 1) continue;
                float angle = toward + ((i + Rnd(seed, i, 322)) / count - 0.5f) * cone;
                float distance = near + (far * (0.55f + 0.45f * Rnd(seed, i, 323)) - near) * Out(u);
                float sway = (float)Math.Sin(u * 7 + i * 1.7f) * 2 * u;
                Put(o, FxShape.Petal, Pink, i % 3 == 0 ? 3 : 5, ((int)(t * 9) + i) & 3, cx + Cos(angle) * distance + sway, cy + Sin(angle) * distance - sink * u * u,
                    u < 0.6f ? 1 : 1 - (u - 0.6f) / 0.4f, (i * 3 + (int)(t * 6)) % 8 * 45);
            }
        }

        // Petals shaken loose all along a cut: each drifts aside from the line, lifts a little and sinks.
        static void PetalsAlong(List<FxStamp> o, int count, float t, float from, float life, float x, float y, float dx, float dy, float length, int seed)
        {
            if (!In(t, from, from + life)) return;
            for (int i = 0; i < count; i++)
            {
                float u = (t - from) / (life * (0.7f + 0.3f * Rnd(seed, i, 324)));
                if (u >= 1) continue;
                float along = length * (i + 0.5f + 0.6f * (Rnd(seed, i, 325) - 0.5f)) / count;
                float aside = (Rnd(seed, i, 326) < 0.5f ? -1 : 1) * (3 + (5 + 9 * Rnd(seed, i, 327)) * Out(u));
                Put(o, FxShape.Petal, Pink, i % 3 == 0 ? 3 : 5, ((int)(t * 9) + i) & 3, x + dx * along - dy * aside, y + dy * along + dx * aside + 4 * (float)Math.Sin(u * Math.PI) - 7 * u * u,
                    u < 0.6f ? 1 : 1 - (u - 0.6f) / 0.4f, (i * 3 + (int)(t * 6)) % 8 * 45);
            }
        }
    }
}
