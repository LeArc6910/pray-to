using System;

namespace Game.Core
{
    // Sine and cosine of whole degrees from a table of whole numbers. Everyone lays a pocket's map from the seed, and
    // Math.Sin and Math.Cos may differ in the last digit from one device to another, which a rounding can turn into a
    // tile (Docs/CrossPlay.md 지도 일치): what is laid from these is the same everywhere.
    public static class WholeTrig
    {
        // What a sine of 1 is.
        const int One = 1 << 16;

        // sin(0°) to sin(90°), of One.
        static readonly int[] Quarter =
        {
            0, 1144, 2287, 3430, 4572, 5712, 6850, 7987, 9121, 10252, 11380, 12505, 13626,
            14742, 15855, 16962, 18064, 19161, 20252, 21336, 22415, 23486, 24550, 25607, 26656, 27697,
            28729, 29753, 30767, 31772, 32768, 33754, 34729, 35693, 36647, 37590, 38521, 39441, 40348,
            41243, 42126, 42995, 43852, 44695, 45525, 46341, 47143, 47930, 48703, 49461, 50203, 50931,
            51643, 52339, 53020, 53684, 54332, 54963, 55578, 56175, 56756, 57319, 57865, 58393, 58903,
            59396, 59870, 60326, 60764, 61183, 61584, 61966, 62328, 62672, 62997, 63303, 63589, 63856,
            64104, 64332, 64540, 64729, 64898, 65048, 65177, 65287, 65376, 65446, 65496, 65526, 65536,
        };

        // length × percent/100 × sin(degrees), to the nearest whole number, halves away from nought.
        public static int Sin(int degrees, int length, int percent = 100) => Nearest((long)SinOf(degrees) * length * percent, 100L * One);

        public static int Cos(int degrees, int length, int percent = 100) => Sin(degrees + 90, length, percent);

        static int SinOf(int degrees)
        {
            int d = (degrees % 360 + 360) % 360;
            int half = d % 180;
            int value = Quarter[half <= 90 ? half : 180 - half];
            return d < 180 ? value : -value;
        }

        static int Nearest(long value, long per) => (int)((value >= 0 ? value + per / 2 : value - per / 2) / per);
    }
}
