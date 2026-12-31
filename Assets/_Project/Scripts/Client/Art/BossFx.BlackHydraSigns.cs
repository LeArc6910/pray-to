using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The small signs between the black hydra's blows (BossFx.HydraSign; Docs/EffectReview/black_hydra.md): which jet goes
    // next, which side is swept first, where the last blow's water runs to for the next. Few and small pieces each, so what
    // is marked on the floor stays the thing one reads.
    static partial class BossEffects
    {
        // BossContext.Count of a HydraSign. Up to the whirl they are loops drawn with a warning, after it things left behind.
        public const int
            // A drop where a road of water starts; Big: this one goes next, and Size is how far its way is shown.
            SignStart = 0,
            // A thin run of water from Size away along Dir to where it is.
            SignThread = 1,
            // A dark ridge standing along the side of a fan the sweep starts from (Width the fan's, Inner's sign the way).
            SignRidge = 2,
            // White water parted to both sides at a pillar's foot.
            SignParts = 3,
            // Thin black rings going out, on the one beat all of them have.
            SignBeat = 4,
            // The middle of a mark, and the water round it drawn in to it.
            SignAim = 5,
            // Water torn sideways, along a band and only inside it.
            SignTorn = 6,
            // The dark root of a flow at the middle.
            SignRoot = 7,
            // The one small whirl where the green ways meet.
            SignWhirl = 8,
            // A narrow run left along Dir.
            SignRun = 20,
            // Two black currents met head on, thrown out along the line between them; forks run on from there along Inner.
            SignMeet = 21,
            // A small wedge at the end of a sweep, pointing on.
            SignWedge = 22;

        static float HydraSign(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1), toX = Cos(c.Dir), toY = Sin(c.Dir);
            // Warnings stand still for who asked for less motion. None of them changes its rate as it nears: t is the whole session's.
            if (c.Plain) t = 0;
            int beat = (int)(t * 12) & 3;
            switch (c.Count)
            {
                case SignStart:
                    if (c.Big)
                    {
                        // Its way out, told in short bright strokes before there is any water in it.
                        for (int i = 0; i < 3; i++)
                        {
                            float u = (t * 1.8f + i / 3f) % 1, d = 14 + (c.Size - 14) * u;
                            Put(o, FxShape.Streak, FxRamp.Lake, 26, 2, toX * d, toY * d, 0.95f * Math.Min(1, 5 * u) * Math.Min(1, 3 * (1 - u)), c.Dir);
                        }
                        Put(o, FxShape.Ripple, FxRamp.Lake, 18 + 2 * beat, 0, 0, 0, 0.9f, 0, true);
                    }
                    Put(o, FxShape.Bead, FxRamp.Lake, c.Big ? 14 : 9, 0, 0, 0, c.Big ? 1 : 0.65f, c.Dir);
                    if (c.Big) Put(o, FxShape.Glint, FxRamp.Holy, 7, beat & 1, 1, 3, 0.9f);
                    break;
                case SignThread:
                {
                    int n = Math.Clamp((int)(c.Size / 22), 2, 12);
                    for (int i = 0; i < n; i++)
                    {
                        // From far off to here: the near ones only once it has come so far.
                        float u = (i + (t * 2.2f) % 1) / n, d = c.Size * (1 - u);
                        if (u > 0.25f + 1.2f * p) continue;
                        float off = 3 * Sin(d * 5 + c.Seed * 60);
                        Put(o, FxShape.Gush, i % 3 == 2 ? FxRamp.Lake : FxRamp.Blackwater, 24, (beat + i) & 3, toX * d - toY * off, toY * d + toX * off, (0.5f + 0.4f * p) * Math.Min(1, 4 * (1 - u)), c.Dir + 180, true);
                        if (i % 3 == 0) Put(o, FxShape.Bead, FxRamp.Lake, 8, i & 1, toX * d - toY * off, toY * d + toX * off + 2, 0.7f * Math.Min(1, 4 * (1 - u)), c.Dir + 180, true);
                    }
                    break;
                }
                case SignRidge:
                {
                    int way = c.Inner < 0 ? -1 : 1, n = Math.Max(3, (int)(c.Size / 40));
                    float at = c.Dir - way * (c.Width / 2 - 5), rise = Out(p);
                    for (int i = 0; i < n; i++)
                    {
                        float r = c.Size * (i + 0.7f) / n - 6, sway = 2 * Sin(t * 260 + i * 70);
                        Put(o, FxShape.Crest, FxRamp.Blackwater, Even(24 + 22 * rise), (i + beat) & 3, Cos(at) * r, Sin(at) * r + sway, 0.45f + 0.5f * p, at + 90 * way);
                    }
                    break;
                }
                case SignParts:
                    foreach (int side in Sides)
                        for (int i = 0; i < 4; i++)
                        {
                            float u = (t * 1.9f + i * 0.25f) % 1, x = side * (10 + c.Size * u);
                            Put(o, FxShape.Gush, FxRamp.Lake, 24, (beat + i) & 3, x, -3 - 5 * u, p * Math.Min(1, 4 * u) * (1 - u), side > 0 ? -9 : 189);
                            if (i % 2 == 0) HydraCrown(o, FxRamp.Lake, x, -4, Even(12 + 8 * p), u);
                        }
                    break;
                case SignBeat:
                    for (int k = 0; k < 2; k++)
                    {
                        float u = (t * 0.9f + 0.5f * k) % 1;
                        Put(o, FxShape.Ripple, FxRamp.Blackwater, Even(c.Size * (0.7f + 1.3f * u)), u < 0.45f ? 1 : 2, 0, 0, 0.9f * (1 - u), 0, true);
                        Put(o, FxShape.Ripple, FxRamp.Lake, Even(c.Size * (0.7f + 1.3f * u) + 4), 2, 0, 0, 0.35f * (1 - u), 0, true);
                    }
                    break;
                case SignAim:
                {
                    // The lake about it goes in under before it comes up.
                    // Torn rings that close on her, not strokes: strokes lying about the mark read as litter.
                    for (int k = 0; k < 3; k++)
                    {
                        float u = (t * 0.9f + (k + 0.5f) / 3f) % 1, seen = Math.Min(1, 5 * u) * Math.Min(1, 3 * (1 - u));
                        int ring = Even(c.Size * (2.3f - 1.7f * u * u));
                        Put(o, FxShape.Ripple, FxRamp.Blackwater, ring, u < 0.5f ? 2 : 1, 0, 0, (0.45f + 0.5f * p) * seen, 40 * k, true);
                        Put(o, FxShape.Ripple, FxRamp.Lake, ring - 4, 2, 0, 0, (0.2f + 0.35f * p) * seen, 40 * k + 15, true);
                    }
                    int wide = Even(26 - 8 * p);
                    Put(o, FxShape.Broken, FxRamp.Lake, wide, 1 + 3, 0, 0, 0.95f);
                    Put(o, FxShape.Bead, FxRamp.Lake, 8, 0, 0, 0, 1, 90);
                    break;
                }
                case SignTorn:
                {
                    int n = Math.Clamp((int)(c.Size / 13), 6, 24);
                    for (int i = 0; i < n; i++)
                    {
                        float v = t * 1.4f + Rnd(c.Seed, i, 1501);
                        int round = (int)v;
                        v -= round;
                        if (Rnd(c.Seed, i + 31 * round, 1502) > 0.35f + 0.6f * p) continue;
                        // Each opens from its middle to both sides, along the band.
                        float d = c.Size * (i + 0.5f) / n, off = c.Width * 0.76f * (Rnd(c.Seed, i + 31 * round, 1503) - 0.5f), apart = 3 + 13 * Out(v);
                        foreach (int side in Sides)
                        {
                            float at = Math.Clamp(d + side * apart, 12, c.Size - 12);
                            Put(o, FxShape.Streak, FxRamp.Lake, 18, 1, toX * at - toY * off, toY * at + toX * off, 0.75f * (1 - v), c.Dir + (side > 0 ? 0 : 180), true);
                        }
                    }
                    break;
                }
                case SignRoot:
                    for (int i = 0; i < 4; i++)
                    {
                        float d = 16 + 20 * i;
                        Put(o, FxShape.Gush, FxRamp.Blackwater, 32, ((beat + i) & 3) + 4 * Math.Max(0, 3 - i), toX * d, toY * d, 0.95f - 0.14f * i, c.Dir, true);
                    }
                    break;
                case SignWhirl:
                    for (int arm = 0; arm < 3; arm++)
                        for (int i = 0; i < 4; i++)
                        {
                            float r = 5 + 5.5f * i, a = 120 * arm + c.Dir * (t * 230 - 26 * i);
                            Put(o, FxShape.Bead, i == 0 ? FxRamp.Blackwater : FxRamp.Lake, 10 - i, 0, Cos(a) * r, Sin(a) * r * 0.8f, 0.85f - 0.12f * i, a + 90 * c.Dir + 180, true);
                        }
                    Put(o, FxShape.Ripple, FxRamp.Lake, 44, 1, 0, 0, 0.6f, 0, true);
                    break;
                case SignRun:
                {
                    float gone = t / HydraStays, fade = Math.Min(1, 3 * (1 - gone)), far = c.Size * Out(U(t, 0, 0.35f));
                    int n = Math.Clamp((int)(c.Size / 24), 3, 15);
                    for (int i = 0; i < n; i++)
                    {
                        float d = c.Size * (i + 0.5f) / n, off = 3 * Sin(d * 4 + c.Seed * 50);
                        if (d > far) break;
                        Put(o, FxShape.Gush, FxRamp.Blackwater, 32, ((int)(t * 8) + i) & 3, toX * d - toY * off, toY * d + toX * off, fade, c.Dir, true);
                        if ((i + (int)(t * 7)) % 4 == 0) Put(o, FxShape.Gush, FxRamp.Lake, 24, i & 3, toX * d - toY * off, toY * d + toX * off, 0.9f * fade, c.Dir, true);
                    }
                    return HydraStays;
                }
                case SignMeet:
                {
                    // In from both sides, then up and aside along where they met.
                    float gone = t / HydraStays, fade = Math.Min(1, 3 * (1 - gone)), come = U(t, 0, 0.12f), apart = U(t, 0.08f, 0.5f);
                    if (t < 0.34f)
                        foreach (int side in Sides)
                            for (int i = 0; i < 4; i++)
                            {
                                float d = side * Math.Min(c.Size - 14, c.Size * 1.15f * (1 - come) + 9 + 15 * i);
                                Put(o, FxShape.Gush, FxRamp.Blackwater, 32, ((beat + i) & 3) + (i < 2 ? 8 : 4), toX * d, toY * d, 1 - U(t, 0.2f, 0.34f), c.Dir + (side > 0 ? 180 : 0));
                            }
                    if (apart > 0 && apart < 1)
                        foreach (int side in Sides)
                            for (int i = 0; i < 4; i++)
                            {
                                float d = side * c.Size * (0.12f + 0.24f * i) * (0.5f + 0.5f * Out(apart));
                                HydraCrown(o, FxRamp.Lake, -toY * d, toX * d, Even(26 - 4 * i), Math.Min(0.99f, apart * (0.8f + 0.15f * i)));
                                HydraDrop(o, i % 2 == 0 ? FxRamp.Lake : FxRamp.Blackwater, -toY * d * 0.4f, toX * d * 0.4f, c.Dir + 90 * side + 14 * (i - 1.5f), c.Size * 0.9f, 12, 9, apart, i);
                            }
                    // The forked marks of water that go on to where they pull from next.
                    int dry = HydraDried(gone);
                    foreach (int side in Sides)
                        for (int i = 0; i < 2; i++)
                        {
                            float a = c.Inner + side * 20, d = 18 + 27 * i;
                            Put(o, FxShape.Furrow, FxRamp.Lake, 32, (i & 1) + 2 * dry, Cos(a) * d, Sin(a) * d, fade, a + side * 6, true);
                        }
                    return HydraStays;
                }
                case SignWedge:
                {
                    const float life = 0.8f;
                    int way = c.Inner < 0 ? -1 : 1;
                    float at = c.Dir + way * (c.Width / 2 - 4), u = U(t, 0, life), r = c.Size * 0.62f, on = at + 90 * way, x = Cos(at) * r + Cos(on) * 10 * Out(u), y = Sin(at) * r + Sin(on) * 10 * Out(u);
                    foreach (int side in Sides) Put(o, FxShape.Streak, FxRamp.Lake, 22, 3, x - Cos(on + side * 38) * 8, y - Sin(on + side * 38) * 8, Math.Min(1, 2.5f * (1 - u)), on + side * -38 + 0);
                    return life;
                }
            }
            return float.MaxValue;
        }
    }
}
