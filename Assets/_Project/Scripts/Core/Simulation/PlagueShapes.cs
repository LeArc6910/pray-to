using System;

namespace Game.Core
{
    // The two marks that are the plague marshal's own (Docs/BossPersonality.md): what they cover, told the same to the
    // blow that lands and to the ground that shows it. Both are made of nothing but the mark's own four numbers
    // (Position, Direction, Size, Width), so nothing more is sent.
    public static class PlagueShapes
    {
        // ---- HazardShape.Herd: a pack that pours Size along Direction, Width across at its widest. It parts in two and
        // runs together again all the way: an eye of clean ground in every link, a neck where the two streams cross. ----

        // Of its width: how thick a stream is, how far off the middle it swings, and how long one link is.
        const float Stream = 0.34f;
        const float Swing = 0.33f;
        const float Link = 1.05f;

        // One link of it, neck to neck.
        public static float LinkOf(float width) => width * Link;

        public static float StreamOf(float width) => width * Stream;

        // How far off the middle the two streams run, along tiles from where it sets out.
        public static float Swung(float along, float width) => width * Swing * MathF.Abs(MathF.Sin(MathF.PI * along / LinkOf(width)));

        // How far outside it a place is, along and off its middle: under nought in a stream.
        public static float OffHerd(float along, float off, float size, float width)
        {
            float from = Swung(along, width), half = StreamOf(width) / 2;
            float side = MathF.Abs(off) - from;
            // Its outer edge is ragged: no two rats keep the same line.
            if (side > 0) half += 0.16f * MathF.Sin(2.7f * along + (off > 0 ? 0 : 2)) + 0.1f * MathF.Sin(6.1f * along + (off > 0 ? 1 : 4));
            // The streams run slantwise where they cross: a step to the side is less than that off them.
            return Math.Max(0.8f * (MathF.Abs(side) - half), Math.Max(-along, along - size));
        }

        // ---- HazardShape.Blot: a stain that has crept out of Position, to Width in its bays and Size at the tips of its
        // fingers. Direction is the seed of its outline: the same one bigger is the same stain, crept on. ----

        public static float BlotReach(float angle, float seed, float size, float width)
        {
            float wave = 0.5f + 0.27f * MathF.Sin(3 * angle + 4 * seed) + 0.17f * MathF.Sin(5 * angle - 7 * seed + 1) + 0.12f * MathF.Sin(8 * angle + 9 * seed + 2);
            return width + (size - width) * Math.Clamp(wave, 0, 1);
        }

        // How far outside it a place is, off from its middle: under nought within.
        public static float OffBlot(Vec2 off, Vec2 way, float size, float width)
        {
            float far = off.Length;
            return far < 1e-4f ? -width : far - BlotReach(off.Angle, way.Angle, size, width);
        }
    }
}
