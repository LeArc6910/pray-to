using System;
using System.Collections.Generic;

namespace Game.Client
{
    // What stands over one of the silk mother's marks while it fills (BossFx.SilkCue, by BossContext.Count).
    enum SilkCue
    {
        // Both ends' knots of a thread, lit together before it is drawn tight.
        Knots,
        // Where two threads cross.
        Knot,
        // The way she swings: a bowed thread ahead of her and her shadow going along it.
        Swing,
        // Over where she falls out of the roof: her thread, thick to the last, and a hung cocoon's shadow swaying.
        Hang,
        // Her shadow where she comes down.
        Shade,
        // The sac under her, the eggs round her and the ring's knots, as many as will come.
        Brood,
        // The mark on a young one's back, just out.
        Back,
    }

    // What comes off her once (BossFx.SilkShed, by BossContext.Count).
    enum SilkShed
    {
        // Two threads' knot giving.
        Knot,
        // A small light run along a thread.
        Run,
        // Venom falling from her fangs.
        Drip,
        // An egg's shell and the end of its thread.
        Shell,
        // The sac torn.
        Sac,
        // The thread she fell by, cut and whipped up.
        Whip,
        // Knots of the great net swelling and bursting: Size how far, Width how wide (degrees), Dir which way.
        Knots,
    }

    static partial class BossEffects
    {
        // A knot of silk: dark round it, brighter the more it is drawn.
        static void SilkTie(List<FxStamp> o, float x, float y, float lit, int size, bool ground = false)
        {
            Put(o, FxShape.Dot, FxRamp.Violet, size + 2, 0, x, y, 0.85f, 45, ground);
            Put(o, FxShape.Dot, lit > 0.5f ? FxRamp.Steel : FxRamp.Mist, size, lit > 0.5f ? 4 : 2, x, y, 0.55f + 0.45f * lit, 45, ground);
        }

        static void SilkCued(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1), dx = Cos(c.Dir), dy = Sin(c.Dir), L = c.Size, W = c.Width;
            switch ((SilkCue)c.Count)
            {
                case SilkCue.Knots:
                {
                    float lit = U(p, 0.45f, 0.6f), hum = 1.6f * lit * Sin(t * 2900 + c.Seed * 40);
                    for (int end = 0; end <= 1; end++)
                    {
                        float x = dx * L * end - dy * hum, y = dy * L * end + dx * hum;
                        SilkTie(o, x, y, lit, 6);
                        if (lit > 0) Put(o, FxShape.Glint, FxRamp.Mist, Odd(9 + 8 * lit), 1, x, y, 0.9f * lit);
                    }
                    break;
                }
                case SilkCue.Knot:
                {
                    float shake = 1.5f * p * Sin(t * 3100 + c.Seed * 50), lit = U(p, 0.5f, 0.9f);
                    SilkTie(o, shake, 0, lit, 5);
                    for (int i = 0; i < 4; i++) LineB(o, FxRamp.Mist, Cos(45 + 90 * i) * 4 + shake, Sin(45 + 90 * i) * 4, Cos(45 + 90 * i) * (8 + 4 * lit) + shake, Sin(45 + 90 * i) * (8 + 4 * lit), 1, 0.8f);
                    break;
                }
                case SilkCue.Swing:
                {
                    // Tied high at the start, lowest halfway; it tightens as she comes.
                    const int parts = 9;
                    float hang = 26 * (1 - 0.6f * p), side = (c.Seed & 1) == 0 ? 1 : -1, shown = U(p, 0, 0.35f);
                    float Off(float u) => side * hang * Sin(180 * u);
                    for (int k = 0; k < parts * shown; k++)
                    {
                        float a = k / (float)parts, b = (k + 1f) / parts;
                        LineB(o, FxRamp.Mist, dx * L * a - dy * Off(a), dy * L * a + dx * Off(a), dx * L * b - dy * Off(b), dy * L * b + dx * Off(b), p > 0.6f ? 2 : 1, 0.55f + 0.35f * p);
                    }
                    float at = Out(U(p, 0.35f, 1));
                    if (p > 0.35f) Put(o, FxShape.Shadow, FxRamp.Violet, Even(Math.Min(44, W * 0.6f)), 0, dx * L * at, dy * L * at, 0.55f, 0, true);
                    SilkTie(o, dx * (L - 4), dy * (L - 4), p, 5);
                    break;
                }
                case SilkCue.Hang:
                {
                    // Thick to the very last; the cocoon hung from it throws a shadow that swings less and less.
                    float high = 200 - 40 * p, sway = 20 * (1 - p) * Sin(t * 210 + c.Seed * 30);
                    for (int side = -1; side <= 1; side++) LineB(o, side == 0 ? FxRamp.Steel : FxRamp.Mist, side * 1.4f, high * 0.25f * (1 - p), side * 1.4f, high, 1, side == 0 ? 0.95f : 0.7f);
                    Put(o, FxShape.Shadow, FxRamp.Violet, Even(18 + 22 * p), 0, sway, 0, 0.35f + 0.35f * p, 0, true);
                    Put(o, FxShape.Shadow, FxRamp.Violet, Even(12 + 12 * p), 0, sway * 1.2f, 7 + 6 * p, 0.35f + 0.3f * p, 0, true);
                    break;
                }
                case SilkCue.Shade:
                    Put(o, FxShape.Shadow, FxRamp.Violet, Even(14 + 40 * p * p), 0, 0, 0, 0.3f + 0.35f * p, 0, true);
                    break;
                case SilkCue.Brood:
                    Brood(c, p, t, o);
                    break;
                case SilkCue.Back:
                {
                    float left = 1 - p * p;
                    FxLayers.Light(o, FxRamp.Heal, 15, 0.5f * left, 0, 2, 1);
                    // An hourglass on its back.
                    Put(o, FxShape.Dot, FxRamp.Heal, 3, 4, 0, 5, left, 45);
                    Put(o, FxShape.Dot, FxRamp.Heal, 3, 3, 0, 1, left, 45);
                    break;
                }
            }
        }

        static void Brood(in BossContext c, float p, float t, List<FxStamp> o)
        {
            int n = Math.Clamp((int)c.Inner, 1, 6);
            // Where they will be, a quarter of a step on (the host turns each by up to half of one): a shadow, then the egg in it.
            for (int i = 0; i < n; i++)
            {
                float way = 360f * (i + 0.25f) / n, x = Cos(way) * c.Size, y = Sin(way) * c.Size, shown = U(p, 0.08f * i, 0.08f * i + 0.25f), shake = p > 0.6f ? 1.2f * Sin(t * 2600 + i * 80) : 0;
                Put(o, FxShape.Shadow, FxRamp.Violet, Even(8 + 10 * shown), 0, x, y - 4, 0.5f * shown, 0, true);
                // Its thread back to her.
                if (shown > 0) LineB(o, FxRamp.Mist, x * 0.36f, y * 0.36f, x * (0.36f + 0.5f * shown), y * (0.36f + 0.5f * shown), 1, 0.4f * shown, true);
                if (p > 0.15f) Put(o, FxShape.SilkEgg, FxRamp.Mist, (int)(6 + 7 * shown), p > 0.9f ? 2 : p > 0.55f ? 1 : 0, x + shake, y, 0.95f * shown, 0, true);
            }
            // The ring's knots, one for each of them, stirring one after another.
            float r = c.Width * 0.62f;
            for (int i = 0; i < n; i++) Put(o, FxShape.SilkEgg, FxRamp.Mist, 9, i < p * n ? 1 : 0, Cos(90 + 360f * i / n) * r, Sin(90 + 360f * i / n) * r * 0.8f, 0.9f, 0);
            // The sac under her, swelling, its eggs seen through it; it splits just before.
            float swell = 0.55f + 0.45f * p + 0.04f * Sin(t * 900);
            Put(o, FxShape.SilkEgg, FxRamp.Mist, Even(c.Width * 0.4f * swell), p > 0.78f ? 6 : 5, 0, -c.Width * 0.26f, 1, p > 0.6f ? 4 * Sin(t * 1900) : 0);
        }

        static float SilkSheds(in BossContext c, float t, List<FxStamp> o)
        {
            float dx = Cos(c.Dir), dy = Sin(c.Dir);
            switch ((SilkShed)c.Count)
            {
                case SilkShed.Knot:
                {
                    const float life = 0.42f;
                    float u = U(t, 0, life);
                    if (t < 0.1f) Put(o, FxShape.Glint, FxRamp.Steel, Odd(23 - 90 * t), 1, 0, 0, 1 - 6 * t);
                    for (int i = 0; i < 6; i++)
                    {
                        float way = 60 * i + 40 * Rnd(c.Seed, i, 121), far = 6 + (12 + 16 * Rnd(c.Seed, i, 122)) * Out(u);
                        Put(o, FxShape.Shard, i % 2 == 0 ? FxRamp.Steel : FxRamp.Mist, 6 + i % 3, 0, Cos(way) * far, Sin(way) * far, 1 - u * u, way);
                    }
                    return life;
                }
                case SilkShed.Run:
                {
                    // It bends the thread as it goes and straightens it behind.
                    const float life = 0.3f;
                    float at = U(t, 0, 0.18f), left = 1 - U(t, 0.16f, life);
                    float x = dx * c.Size * at, y = dy * c.Size * at;
                    if (at < 1) FxLayers.Light(o, FxRamp.Mist, 20, 0.7f, x, y, 1);
                    Put(o, FxShape.Glint, FxRamp.Steel, Odd(13), 1, x, y, left);
                    SilkTie(o, x, y, 1, 4);
                    for (int side = -1; side <= 1; side += 2) LineB(o, FxRamp.Mist, x - dx * 16, y - dy * 16, x - dy * side * 5, y + dx * side * 5, 1, 0.8f * left);
                    return life;
                }
                case SilkShed.Drip:
                {
                    const float life = 0.6f;
                    for (int i = 0; i < 9; i++)
                    {
                        float own = (t - 0.03f - 0.025f * i) / 0.36f;
                        if (own <= 0 || own >= 1) continue;
                        float across = (Rnd(c.Seed, i, 131) - 0.5f) * 2 * c.Size, along = (Rnd(c.Seed, i, 132) - 0.5f) * c.Size, x = dx * along - dy * across, y = dy * along + dx * across + 26 * (1 - own * own);
                        LineB(o, FxRamp.Heal, x, y, x, y + 5 * (1 - own) + 1, i % 3 == 0 ? 2 : 1, 1);
                        if (own > 0.85f) Put(o, FxShape.Dot, FxRamp.Heal, 4, 2, x, y, 0.8f, 0, true);
                    }
                    return life;
                }
                case SilkShed.Shell:
                {
                    const float life = 1.1f;
                    float u = U(t, 0, 0.4f), left = 1 - U(t, 0.7f, life);
                    // The cup it sat in stays; the cap goes in two pieces.
                    if (t < 0.08f) Put(o, FxShape.Glint, FxRamp.Steel, Odd(15), 1, 0, 3, 1);
                    Put(o, FxShape.SilkEgg, FxRamp.Mist, 12, 3, 0, 0, left, 0, true);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = side * (3 + 10 * Out(u)), y = 5 - 7 * u + 44 * u * (1 - u);
                        Put(o, FxShape.SilkEgg, FxRamp.Mist, side < 0 ? 10 : 8, 4, x, y, left, side * (30 + 150 * u), u >= 1);
                    }
                    Wisp(o, FxRamp.Mist, -dx * 9, -dy * 9, c.Dir + 180, 15, 120 * U(t, 0, 0.5f), left, 1, true);
                    return life;
                }
                case SilkShed.Sac:
                {
                    const float life = 0.55f;
                    for (int i = 0; i < 9; i++)
                    {
                        float u = t / (0.36f + 0.18f * Rnd(c.Seed, i, 151));
                        if (u >= 1) continue;
                        float way = 40 * i + 20 * Rnd(c.Seed, i, 152), far = 6 + c.Size * Out(u);
                        Wisp(o, u < 0.3f ? FxRamp.Steel : FxRamp.Mist, Cos(way) * far, Sin(way) * far * 0.7f + 20 * u * (1 - u), way, 13, 150 * u, 1 - u * u, u < 0.3f ? 2 : 1);
                    }
                    return life;
                }
                case SilkShed.Whip:
                {
                    // From the floor up, turning over as it goes.
                    const float life = 0.5f;
                    float u = U(t, 0, life), low = 230 * u * u, side = (c.Seed & 1) == 0 ? 1 : -1, last = 0;
                    const int parts = 9;
                    for (int k = 0; k < parts; k++)
                    {
                        float next = side * 26 * u * (1 - (k + 1) / (float)parts) * Sin(t * 1500 + (k + 1) * 60);
                        if (k == 0) last = side * 26 * u * Sin(t * 1500);
                        LineB(o, k % 2 == 0 ? FxRamp.Steel : FxRamp.Mist, last, low + k * 18, next, low + (k + 1) * 18, u < 0.4f ? 3 : 2, 1 - u * u);
                        last = next;
                    }
                    return life;
                }
                case SilkShed.Knots:
                {
                    // One after another from her out; each swells and leaves two scraps of cocoon.
                    const float life = 0.55f;
                    int rows = Math.Clamp((int)(c.Size / 62), 2, 5), across = c.Width > 90 ? 9 : 2;
                    for (int r = 1; r <= rows; r++)
                        for (int i = 0; i < across; i++)
                        {
                            float far = c.Size * r / (rows + 0.4f), own = (t - 0.05f * r) / 0.3f;
                            if (own <= 0 || own >= 1 || across > 2 && (i + r) % 2 == 0) continue;
                            float way = c.Dir + (across == 2 ? (i - 0.5f) * c.Width * 0.84f : (i / (across - 1f) - 0.5f) * c.Width * 0.94f), x = Cos(way) * far, y = Sin(way) * far;
                            if (own < 0.35f) SilkTie(o, x, y, 1, (int)(4 + 9 * own));
                            else
                                for (int side = -1; side <= 1; side += 2)
                                {
                                    float u = (own - 0.35f) / 0.65f, off = side * (3 + 11 * Out(u));
                                    Put(o, FxShape.Shard, side < 0 ? FxRamp.Steel : FxRamp.Mist, 7, 2, x + off, y + 16 * u * (1 - u), 1 - u, 40 + side * 200 * u);
                                }
                        }
                    return life;
                }
            }
            return 0;
        }
    }
}
