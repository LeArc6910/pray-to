using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The bard's great layers (Docs/PlayerMotion.md 4): what stands behind and beneath the staffs and notes of
    // SkillFx.New.Bard.cs and takes the screen. A pipe organ for the chorus, a bell for the requiem, the staff itself grown
    // to a sea or a great ring. Whatever is large lies on the ground layer, under the bodies and the warnings.
    static partial class SkillFx
    {
        static void BardBig(List<FxStamp> o, FxRamp ramp, int kind, int spent, float size, float x, float y, float alpha = 1, float angle = 0, bool ground = true, int sunk = 0, uint tint = 0)
        {
            int count = o.Count;
            Put(o, FxShape.OfBard, ramp, SkillFxArt.Wide(size), SkillFxArt.BardFrame(kind, spent, sunk), x, y, alpha, angle, ground);
            if (tint == 0 || o.Count == count) return;
            var last = o[count];
            last.Tint = tint;
            o[count] = last;
        }

        // How far spent something is, a part of its life gone: whole, then coming apart in three steps.
        static int BardSpent(float u, float whole = 0.5f) => u < whole ? 0 : Math.Min(3, 1 + (int)((u - whole) / (1 - whole) * 3));

        // The great ring of five strings going out, its wave turning as it goes.
        static void BardHoop(List<FxStamp> o, FxRamp ramp, int form, float t, float from, float life, float near, float far, float cx, float cy, bool ground = true, float alpha = 1, float turn = 9)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life, reach = near + (far - near) * Out(u);
            // A great one is drawn at fewer sizes and moves by growing alone: a picture this large is nearly a megabyte.
            float across = 2 * reach;
            int step = (int)(t * turn) & 3;
            if (across > 240)
            {
                across = 64 * (int)Math.Round(across / 64);
                step = 0;
            }
            BardBig(o, ramp, SkillFxArt.BardHoop + form + step, BardSpent(u), across, cx, cy, alpha * (u < 0.7f ? 1 : 1 - 0.7f * (u - 0.7f) / 0.3f), 0, ground);
        }

        // The staff as a sea: it lies across the screen, rippling, or runs out of a hand along a line.
        static void BardSea(List<FxStamp> o, FxRamp ramp, int form, float t, float from, float life, float width, float x, float y, float angle = 0, float alpha = 1, bool ground = true, float turn = 14, float whole = 0.55f)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life, grown = form == SkillFxArt.SeaOpens ? 0.3f + 0.7f * Out(Math.Min(1, u * 3)) : 1;
            int step = (int)(t * turn) & 7;
            if (form == SkillFxArt.SeaOpens)
            {
                x += Cos(angle) * width * grown / 2;
                y += Sin(angle) * width * grown / 2;
            }
            BardBig(o, ramp, SkillFxArt.BardSea + form + step, BardSpent(u, whole), width * grown, x, y, alpha * Math.Min(1, u * 8), angle, ground);
        }

        // A great note thrown up and hanging, then gone to pieces.
        static void BardGreat(List<FxStamp> o, FxRamp ramp, bool pair, float t, float from, float life, float size, float x, float y, float rise, float lean = 0, bool ground = true)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life, pop = u < 0.12f ? 0.6f + 0.55f * u / 0.12f : 1 + 0.12f * (1 - Math.Min(1, (u - 0.12f) * 8));
            BardBig(o, ramp, SkillFxArt.BardGreatNote + (pair ? 1 : 0), BardSpent(u, 0.55f), size * pop, x, y + rise * Out(u), u < 0.8f ? 1 : 1 - 0.6f * (u - 0.8f) / 0.2f, lean * (float)Math.Sin(t * 9), ground);
        }

        // The rose window thrown on the floor: opening, turning a step at a time, going out pane by pane.
        static void BardRoseLight(List<FxStamp> o, FxRamp ramp, float t, float from, float open, float until, float gone, float size, float cx, float cy, float alpha, float turn = 2.5f)
        {
            if (!In(t, from, until + gone)) return;
            float grown = 0.25f + 0.75f * Out(U(t, from, from + open));
            float across = size * grown;
            if (across > 200) across = 64 * (int)Math.Round(across / 64);
            BardBig(o, ramp, SkillFxArt.BardRose + (across > 200 ? 0 : (int)(t * turn) & 1), t < until ? 0 : 1 + (int)Math.Min(2, U(t, until, until + gone) * 3), across, cx, cy, alpha * (1 - 0.6f * U(t, until + gone * 0.4f, until + gone)));
        }

        static void BardGrand(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            const FxRamp Gold = FxRamp.Gold, Violet = FxRamp.Violet, Dawn = FxRamp.Dawn;
            float face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            float ax = c.AwayX, ay = c.AwayY;
            int seed = c.Seed;
            switch (skill)
            {
                case "sound_note":
                    BardSea(o, Gold, SkillFxArt.SeaOpens, t, 0.05f, 0.6f, 112, dx * 5, BardLap + dy * 5, face, 1, true, 20);
                    BardHoop(o, Violet, SkillFxArt.HoopPlain, t, 0.07f, 0.56f, 14, 40, 0, BardLap);
                    Flare(o, Gold, t, 0.06f, 0.24f, 96, dx * 10, BardLap + dy * 10, seed, 0.9f, true);
                    break;
                case "war_song":
                    for (int n = 0; n < 2; n++)
                    {
                        float at = n == 0 ? 0.1f : 0.35f;
                        Quake(o, t, at, 0.18f);
                        Aura(o, Gold, 120 + 24 * n, 0, 0, 0.5f * (1 - U(t, at, at + 0.36f)) * (t >= at ? 1 : 0), true);
                        BardHoop(o, n == 0 ? Violet : Gold, n == 0 ? SkillFxArt.HoopPlain : SkillFxArt.HoopNotes, t, at, 0.5f, 16, 50 + 10 * n, 0, 0);
                    }
                    for (int side = -1; side <= 1; side += 2) BardGreat(o, Gold, side > 0, t, 0.52f, 0.44f, 40, side * 34, 10, 16, 8);
                    break;
                case "guard_song":
                {
                    BardHoop(o, Gold, SkillFxArt.HoopNotes, t, 0.24f, 0.6f, 20, 62, 0, 0);
                    Flare(o, FxRamp.Holy, t, 0.26f, 0.22f, 128, 0, BardLap, seed, 0.8f, true);
                    if (!In(t, 0.24f, 1f)) break;
                    float up = Out(U(t, 0.24f, 0.4f)), u = U(t, 0.24f, 1f);
                    int wide = SkillFxArt.Wide(64 + 80 * up);
                    BardBig(o, FxRamp.Holy, SkillFxArt.BardDome + ((int)(t * 8) & 3), BardSpent(u, 0.62f), wide, 0, -wide * 0.1f - 4 + SkillFxArt.BardTall(SkillFxArt.BardDome, wide) / 2f, 0.85f - 0.4f * U(t, 0.8f, 1f), 0, false);
                    break;
                }
                case "discord":
                    Quake(o, t, 0.1f, 0.25f);
                    BardHoop(o, Violet, SkillFxArt.HoopJagged, t, 0.09f, 0.6f, 20, 72, ax, ay + 2, true, 1, 24);
                    for (int side = -1; side <= 1; side += 2) BardSea(o, side < 0 ? Violet : Gold, SkillFxArt.SeaJagged, t, 0.1f, 0.42f, 160, ax, ay + 2, side * 32, 0.9f, true, 26);
                    Flare(o, Violet, t, 0.09f, 0.22f, 128, ax, ay + BardLap, seed, 1, true);
                    break;
                case "lullaby":
                {
                    float shown = Math.Min(U(t, 0.02f, 0.2f), 1 - U(t, 0.95f, 1.25f)), sway = 5 * (float)Math.Sin(t * 5);
                    Night(o, FxRamp.Night, t, 0, 0.16f, 0.95f, 0.3f, 0.52f);
                    Aura(o, Dawn, 224, ax, ay + 10, 0.55f * shown, true);
                    for (int k = 0; k < 3; k++) BardSea(o, k == 1 ? Violet : Dawn, SkillFxArt.SeaRipples, t, 0.06f + 0.08f * k, 1.12f - 0.08f * k, 288, ax + sway * (k - 1), ay - 46 + 34 * k, 0, 0.8f, true, 8, 0.7f);
                    if (shown > 0) BardBig(o, FxRamp.Holy, SkillFxArt.BardMoon, BardSpent(U(t, 0.1f, 1.25f), 0.74f), 128, ax + 40 + sway, ay + 30 + 8 * Out(U(t, 0, 0.6f)), shown, -8 + sway);
                    Drift(o, Dawn, SkillFxArt.Falling, t, 0.2f, 1.25f, 224, -16, ax, ay + 8, 0.8f);
                    break;
                }
                case "gale_song":
                    Aura(o, FxRamp.Wind, 224, 0, 4, 0.6f * Math.Min(U(t, 0.02f, 0.12f), 1 - U(t, 0.5f, 0.9f)), true);
                    for (int k = 0; k < 4; k++)
                    {
                        float turn = face - 90 * k - 420 * Out(U(t, 0.04f, 0.6f));
                        BardSea(o, (k & 1) == 0 ? FxRamp.Wind : Gold, SkillFxArt.SeaOpens, t, 0.04f + 0.02f * k, 0.8f, 128, Cos(turn) * 12, 2 + Sin(turn) * 10, turn, 1, true, 22, 0.62f);
                    }
                    BardHoop(o, FxRamp.Wind, SkillFxArt.HoopPlain, t, 0.05f, 0.6f, 24, 78, 0, 2, true, 1, 16);
                    BardHoop(o, Gold, SkillFxArt.HoopNotes, t, 0.31f, 0.7f, 30, 98, 0, 0, true, 1, 16);
                    Roller(o, FxRamp.Wind, 7, t, 0.28f, 0.7f, 30, 108, 56, seed, 0, 0, 0.8f);
                    Quake(o, t, 0.31f, 0.2f);
                    break;
                case "encore":
                {
                    // The house goes dark, the curtain is drawn aside and three lamps find the one who bows.
                    float shown = Math.Min(U(t, 0, 0.12f), 1 - U(t, 1f, 1.3f));
                    Night(o, FxRamp.Night, t, 0, 0.12f, 0.98f, 0.3f, 0.5f);
                    int drawn = (int)(3.99f * Out(U(t, 0.04f, 0.42f)));
                    float open = Out(U(t, 0.04f, 0.42f)), found = U(t, 0.1f, 0.2f) * (1 - U(t, 0.98f, 1.2f));
                    for (int side = -1; side <= 1; side += 2)
                        BardBig(o, Violet, SkillFxArt.BardCurtain + (side > 0 ? 1 : 0) + 2 * drawn, BardSpent(U(t, 0, 1.3f), 0.76f), 80, side * (44 + 56 * open), 2, shown);
                    for (int k = 0; k < 3; k++)
                    {
                        float swing = (1 - Out(U(t, 0.1f, 0.5f))) * (k - 1) * 46;
                        BardBig(o, k == 1 ? FxRamp.Holy : Gold, SkillFxArt.BardLamp + k, 0, 112, (k - 1) * -13 + swing, -14 + SkillFxArt.BardTall(SkillFxArt.BardLamp, 112) / 2f, (k == 1 ? 0.7f : 0.8f) * found);
                    }
                    BardHoop(o, Gold, SkillFxArt.HoopNotes, t, 0.5f, 0.7f, 24, 88, 0, 0);
                    Flare(o, Gold, t, 0.48f, 0.26f, 192, 0, 8, seed, 0.9f, true);
                    BardGreat(o, Gold, true, t, 0.5f, 0.66f, 48, -48, 22, 14, 8);
                    BardGreat(o, Gold, false, t, 0.56f, 0.62f, 48, 48, 22, 14, 8);
                    break;
                }
                case "echo":
                {
                    Night(o, FxRamp.Night, t, 0, 0.1f, 0.9f, 0.4f, 0.5f);
                    for (int say = 0; say < 3; say++)
                    {
                        float at = 0.1f + 0.24f * say;
                        FxRamp own = say == 0 ? Gold : say == 1 ? Violet : Dawn;
                        Surge(o, own, t, at, 0.6f, 84 + 26 * say, ax, ay + 2, true, 0.7f);
                        BardHoop(o, own, say == 0 ? SkillFxArt.HoopNotes : SkillFxArt.HoopPlain, t, at, 0.86f, 24, 104 + 34 * say, ax, ay + 2, true, 1 - 0.12f * say);
                        Flare(o, own, t, at, 0.24f, 224 - 32 * say, ax, ay + 6, seed + say, 1 - 0.2f * say, true);
                        Quake(o, t, at, 0.24f - 0.06f * say);
                    }
                    Drift(o, Violet, SkillFxArt.Motes, t, 0.3f, 1.3f, 256, 18, ax, ay + 6, 0.8f);
                    break;
                }
                case "ballad":
                {
                    float shown = Math.Min(U(t, 0.02f, 0.25f), 1 - U(t, 1.1f, 1.5f));
                    Night(o, FxRamp.Night, t, 0, 0.2f, 1.1f, 0.36f, 0.5f);
                    Aura(o, FxRamp.Blossom, 288, 0, 4, 0.5f * shown, true);
                    BardRoseLight(o, FxRamp.Blossom, t, 0.09f, 0.5f, 1.05f, 0.42f, 224, 0, 0, 0.95f);
                    for (int k = 0; k < 2; k++) BardSea(o, k == 0 ? FxRamp.Blossom : Dawn, SkillFxArt.SeaRipples, t, 0.12f + 0.1f * k, 1.3f - 0.1f * k, 320, 0, k == 0 ? 46 : -46, 0, 0.9f, true, 9, 0.7f);
                    Flare(o, FxRamp.Blossom, t, 0.84f, 0.3f, 256, 0, Body, seed, 1, true);
                    BardHoop(o, FxRamp.Blossom, SkillFxArt.HoopNotes, t, 0.85f, 0.62f, 24, 116, 0, 4);
                    Drift(o, FxRamp.Blossom, SkillFxArt.Falling, t, 0.2f, 1.5f, 256, -20, 0, 8, 0.9f);
                    break;
                }
                case "calm_song":
                {
                    // A storm of strings, a hand laid on it, and then a sea as flat as glass with one drop falling in it.
                    Night(o, FxRamp.Night, t, 0, 0.1f, 1.3f, 0.34f, 0.5f);
                    if (t < 0.76f)
                    {
                        for (int k = 0; k < 3; k++) BardSea(o, k == 1 ? FxRamp.Cold : Dawn, t < 0.3f ? SkillFxArt.SeaJagged : SkillFxArt.SeaRipples, t, 0.02f, 1.6f, 320, 0, -48 + 48 * k, 0, 1, true, t < 0.3f ? 26 : 10, 0.7f);
                    }
                    else
                        for (int k = 0; k < 3; k++) BardSea(o, k == 1 ? FxRamp.Cold : Dawn, SkillFxArt.SeaStill, t, 0.68f, 0.96f, 320, 0, -48 + 48 * k, 0, 1, true, 5, 0.62f);
                    Aura(o, FxRamp.Cold, 288, 0, 4, 0.5f * Math.Min(U(t, 0.24f, 0.5f), 1 - U(t, 1.2f, 1.6f)), true);
                    Quake(o, t, 0.1f, 0.22f);
                    Flare(o, FxRamp.Cold, t, 0.1f, 0.22f, 192, 0, 6, seed, 0.8f, true);
                    Column(o, FxRamp.Cold, t, 1.14f, 1.44f, 0, -4, 40, 112, 0.8f, true);
                    Flare(o, FxRamp.Mist, t, 1.15f, 0.26f, 256, 0, 0, seed + 1, 1, true);
                    for (int k = 0; k < 2; k++) BardHoop(o, k == 0 ? FxRamp.Mist : FxRamp.Cold, SkillFxArt.HoopCalm, t, 1.16f + 0.08f * k, 0.5f, 16, 132 - 40 * k, 0, 0, true, 1, 5);
                    break;
                }
                case "grand_chorus": BardOrganLoft(c, t, o); break;
                case "requiem": BardBelfry(c, t, o); break;
            }
        }

        const uint BardDim = 0x1B4BED2;

        // The chorus: a rose window opens on the floor, an organ comes up out of it behind the bard, each chord wakes another
        // rank of its pipes, they all fall silent for one breath, and then every pipe speaks at once.
        static void BardOrganLoft(in FxContext c, float t, List<FxStamp> o)
        {
            const FxRamp Gold = FxRamp.Gold, Violet = FxRamp.Violet, Dawn = FxRamp.Dawn, Holy = FxRamp.Holy;
            const float last = 2.22f, hush = 2.06f, gone = 4.2f;
            int seed = c.Seed, wide = 288;
            float tall = SkillFxArt.BardTall(SkillFxArt.BardOrgan, wide), foot = -84, s = t - last;
            Night(o, FxRamp.Night, t, 0, 0.2f, 3.1f, 1f, 0.62f);
            // The window: larger with every chord, all of the floor at the end.
            float size = 160;
            foreach (float at in BardChords) size += 48 * Out(U(t, at, at + 0.24f));
            size += 144 * Out(U(t, last, last + 0.2f));
            BardRoseLight(o, Gold, t, 0.12f, 0.4f, 3.05f, 1f, size, 0, -4, In(t, hush, last) ? 0.35f : 0.9f, t < last ? 2.5f : 5);
            // The organ.
            float rise = Out(U(t, 0.3f, 0.62f));
            int sounding = 0;
            for (int n = 0; n < BardChords.Length; n++) if (t >= BardChords[n]) sounding = n + 1;
            if (In(t, hush, last)) sounding = 0;
            if (In(t, 0.28f, 3.7f))
            {
                int sunk = 7 - (int)(7.01f * rise);
                float up = tall * (8 - sunk) / 8, shake = t < 0.62f || In(s, 0, 0.3f) ? (float)Math.Sin(t * 90) * 1.2f : 0;
                BardBig(o, Gold, SkillFxArt.BardOrgan + sounding, BardSpent(U(t, last, 3.7f), 0.5f), wide, shake, foot + up / 2, 1 - 0.7f * U(t, 3.3f, 3.7f), 0, true, sunk, s >= 0 && s < 0.7f ? 0 : BardDim);
                if (t < 0.7f) for (int side = -1; side <= 1; side += 2) Bank(o, FxRamp.Dust, 224, side * 74, foot + 22, side > 0 ? 1 : 0, t < 0.5f ? 0 : 1, 0.8f * (1 - U(t, 0.5f, 0.7f)), true);
            }
            Blaze(o, Gold, t, 0.11f, 0.16f, 2);
            Quake(o, t, 0.11f, 0.3f);
            Quake(o, t, 0.5f, 0.35f);
            Surge(o, Gold, t, 0.11f, 0.5f, 120, 0, 0);
            Flare(o, Gold, t, 0.1f, 0.3f, 192, 0, Body, seed, 1, true);
            for (int n = 0; n < BardChords.Length; n++)
            {
                float at = BardChords[n];
                FxRamp own = n == 0 ? Dawn : n == 1 ? Violet : Gold;
                if (!In(t, at - 0.02f, at + 0.8f)) continue;
                Blaze(o, own, t, at, 0.14f + 0.05f * n, 2);
                Quake(o, t, at, 0.35f + 0.1f * n);
                // The pipes that just woke breathe light upwards.
                float off = n == 0 ? 92 : n == 1 ? 54 : 0;
                for (int side = -1; side <= (n == 2 ? -1 : 1); side += 2)
                    Column(o, n == 2 ? Holy : own, t, at, at + 0.44f, side * off, 0, n == 2 ? 88 : 56, 160, 0.85f, true);
                BardHoop(o, own, n == 1 ? SkillFxArt.HoopPlain : SkillFxArt.HoopNotes, t, at, 0.66f, 30, 128 + 34 * n, 0, 4);
                Surge(o, own, t, at, 0.5f, 120 + 32 * n, 0, 0, true, 0.8f);
                Flare(o, own, t, at, 0.26f, 224 + 48 * n, 0, 8, seed + n, 1, true);
                for (int side = -1; side <= 1; side += 2) BardGreat(o, own, (n & 1) == 0, t, at + 0.02f, 0.6f, 56 + 8 * n, side * (70 + 22 * n), 24 - 22 * n, 18, 8);
            }
            // The strings run along the whole screen between the chords.
            for (int k = 0; k < 2; k++) BardSea(o, k == 0 ? Gold : Violet, SkillFxArt.SeaRipples, t, 0.66f + 0.4f * k, 1.62f - 0.4f * k, 448, 0, k == 0 ? -62 : 70, 0, 0.85f, true, 14, 0.86f);
            Drift(o, Gold, SkillFxArt.Motes, t, 0.5f, 2.1f, 256, 30, 0, 0, 0.7f);
            if (In(t, 1.84f, last))
            {
                float u = U(t, 1.84f, last);
                BardBig(o, Gold, SkillFxArt.BardHoop + SkillFxArt.HoopNotes, 0, 2 * (150 - 128 * u * u), 0, 8);
            }
            if (s < 0) return;

            // Every pipe.
            Blaze(o, Gold, t, last, 0.38f, 2);
            Quake(o, t, last, 0.8f);
            Aura(o, Gold, 448, 0, 8, 0.95f * (1 - U(s, 0.35f, 1.1f)), true);
            for (int k = 0; k < 5; k++) Column(o, k == 2 ? Holy : (k & 1) == 0 ? Dawn : Gold, t, last + 0.03f * Math.Abs(k - 2), last + 0.95f - 0.1f * Math.Abs(k - 2), (k - 2) * 62, -8, k == 2 ? 120 : 64, 176, k == 2 ? 1 : 0.9f, true);
            Flare(o, Holy, t, last, 0.5f, 384, 0, 8, seed + 5, 1, true);
            Surge(o, Gold, t, last, 0.7f, 200, 0, 0);
            for (int k = 0; k < 3; k++) BardHoop(o, k == 0 ? Holy : k == 1 ? Gold : Violet, k == 1 ? SkillFxArt.HoopNotes : SkillFxArt.HoopPlain, t, last + 0.12f * k, 1f, 80, 200 - 32 * k, 0, 4);
            Spray(o, Gold, SkillFxArt.Outward, t, last, 0.6f, 320, 0, 8, seed + 6, 1, true);
            for (int k = 0; k < 6; k++) BardGreat(o, k % 3 == 0 ? Gold : k % 3 == 1 ? Holy : Dawn, (k & 1) == 0, t, last + 0.04f + 0.03f * k, 1.1f + 0.05f * k, 64, Cos(60 * k + 30) * 108, 6 + Sin(60 * k + 30) * 54, 16, 8);
            Drift(o, Gold, SkillFxArt.Falling, t, last + 0.3f, gone, 320, -24, 0, 4, 1);
        }

        // The requiem: a bell as tall as the screen comes down out of the dark behind the kneeling bard and swings once a
        // second. The first three tolls each go further; at the fourth the bard stands up into the light of it.
        static void BardBelfry(in FxContext c, float t, List<FxStamp> o)
        {
            const FxRamp Violet = FxRamp.Violet, Shade = FxRamp.Shade, Soul = FxRamp.Soul, Gold = FxRamp.Gold;
            const float last = 3.05f, life = 5f;
            int seed = c.Seed;
            Night(o, FxRamp.Night, t, 0, 0.3f, 4.1f, 0.9f, 0.64f);
            Aura(o, Violet, 256, 0, 10, 0.5f * Math.Min(U(t, 0.05f, 0.4f), 1 - U(t, 4f, 4.8f)), true);
            for (int k = 0; k < 2; k++) BardSea(o, k == 0 ? Violet : Soul, SkillFxArt.SeaRipples, t, 0.2f + 0.3f * k, 4.2f - 0.3f * k, 448, 0, k == 0 ? -60 : 66, 0, 0.7f, true, 7, 0.85f);
            for (int side = -1; side <= 1; side += 2)
                Bank(o, FxRamp.Shade, 256, side * (92 - 4 * t), -70, side > 0 ? 1 : 0, BardSpent(U(t, 0, 4.4f), 0.7f), 0.85f * Math.Min(U(t, 0.1f, 0.5f), 1 - U(t, 3.8f, 4.4f)), true);
            float into = t - (float)Math.Floor(t);
            int toll = (int)Math.Floor(t);
            // It is at one end of its swing on every toll.
            float down = Out(U(t, 0, 0.3f)), swing = (float)Math.Cos(t * Math.PI);
            int lean = 2 + (int)Math.Round(2 * swing);
            if (t < 4.7f)
            {
                bool struck = into < (toll == 3 ? 0.5f : 0.16f);
                float big = 176 + 32 * Out(U(t, last - 0.05f, last + 0.15f));
                if (struck) Aura(o, Gold, big + 96, swing * 10, 4, 0.55f * (1 - into / 0.5f), true);
                BardBig(o, Shade, SkillFxArt.BardGreatBell + lean + (struck ? 8 : 0), BardSpent(U(t, 3.6f, 4.7f), 0.34f), big, swing * 6, 6 + 90 * (1 - down), Math.Min(1, 0.4f + down) * (1 - 0.6f * U(t, 4.3f, 4.7f)), 0, true, 0, struck ? 0 : BardDim);
            }
            for (int n = 0; n < 5; n++)
            {
                float at = n;
                if (!In(t, at, at + 1.1f)) continue;
                bool great = n == 3;
                float more = Math.Min(n, 3);
                Blaze(o, great ? FxRamp.Holy : Violet, t, at + 0.02f, great ? 0.38f : 0.14f + 0.05f * more, great ? 2 : 3);
                Quake(o, t, at + 0.02f, great ? 0.8f : 0.3f + 0.12f * more);
                if (!great) Surge(o, Violet, t, at, 0.8f, 130 + 24 * more, 0, 0);
                BardHoop(o, great ? Gold : Soul, SkillFxArt.HoopNotes, t, at + 0.02f, 0.9f, 84, 130 + 26 * more, 0, 2);
                Flare(o, great ? Gold : Violet, t, at, great ? 0.5f : 0.3f, great ? 384 : 224 + 32 * more, 0, 6, seed + n, 1, true);
                Roller(o, Shade, 6, t, at + 0.04f, 0.8f, 60, 120 + 20 * more, 56, seed + n, 0, -4, 0.7f);
            }
            Drift(o, Soul, SkillFxArt.Motes, t, 0.6f, last, 320, 40, 0, 0, 0.9f);
            if (t < last - 0.05f) return;
            // The light it stands up into.
            Aura(o, Gold, 448, 0, 8, 0.9f * (1 - U(t, 3.35f, 4f)), true);
            for (int k = 0; k < 5; k++) Column(o, k == 2 ? FxRamp.Holy : (k & 1) == 0 ? Soul : Violet, t, 3f + 0.03f * Math.Abs(k - 2), 3.95f - 0.1f * Math.Abs(k - 2), (k - 2) * 62, -8, k == 2 ? 112 : 64, 176, 0.9f, true);
            Spray(o, Gold, SkillFxArt.Outward, t, 3f, 0.6f, 384, 0, 8, seed + 6, 1, true);
            BardHoop(o, FxRamp.Holy, SkillFxArt.HoopPlain, t, 3.1f, 1f, 60, 216, 0, 2);
            Drift(o, Gold, SkillFxArt.Falling, t, 3.4f, life, 320, -24, 0, 4, 0.9f);
        }

        static void BardGrandHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius;
            switch (skill)
            {
                case "sound_note":
                    BardHoop(o, FxRamp.Gold, SkillFxArt.HoopNotes, t, 0, 0.42f, 12, 40, 0, 0);
                    Flare(o, FxRamp.Gold, t, 0, 0.24f, 96, 0, 0, c.Seed, 0.9f, true);
                    break;
                case "echo":
                    BardHoop(o, FxRamp.Violet, SkillFxArt.HoopPlain, t, 0, 0.5f, 10, 34, 0, 0);
                    break;
                // The wave of a toll, whatever the bell is doing by now.
                case "requiem":
                    BardHoop(o, FxRamp.Violet, SkillFxArt.HoopJagged, t, 0.03f, 0.8f, 30, R + 8, 0, 0);
                    break;
            }
        }
    }
}
