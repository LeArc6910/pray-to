using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Client
{
    // A film's colours brought down to what one GIF holds. Gif.Save only drops bits, which turns the lit, blended picture
    // of a lair purple and green; here the colours are split by median cut, so the many near ones share their average.
    static class Colours
    {
        const int Most = 255;

        public static List<(Rgba[] Pixels, int Centiseconds)> Fit(IReadOnlyList<(Rgba[] Pixels, int Centiseconds)> frames)
        {
            var counts = new Dictionary<int, long>();
            foreach (var frame in frames)
            {
                foreach (var pixel in frame.Pixels)
                {
                    int key = Key(pixel);
                    counts[key] = counts.TryGetValue(key, out long n) ? n + 1 : 1;
                }
            }
            var found = new Dictionary<int, Rgba>();
            if (counts.Count > Most)
            {
                // By the root of how often it is seen, so a spark's few pixels still count against the floor's many.
                var boxes = new List<Box> { new Box(counts.OrderBy(c => c.Key).Select(c => (c.Key, Math.Sqrt(c.Value))).ToList()) };
                while (boxes.Count < Most)
                {
                    var widest = boxes.Where(b => b.Colours.Count > 1).OrderByDescending(b => b.Spread).FirstOrDefault();
                    if (widest == null) break;
                    boxes.Remove(widest);
                    boxes.AddRange(widest.Split());
                }
                foreach (var box in boxes)
                {
                    foreach (var (key, _) in box.Colours) found[key] = box.Mean;
                }
            }
            else
            {
                foreach (int key in counts.Keys) found[key] = new Rgba((byte)(key >> 16), (byte)(key >> 8), (byte)key, 255);
            }
            return frames.Select(f => (f.Pixels.Select(p => found[Key(p)]).ToArray(), f.Centiseconds)).ToList();
        }

        static int Key(Rgba pixel) => pixel.R << 16 | pixel.G << 8 | pixel.B;

        sealed class Box
        {
            public readonly List<(int Key, double Weight)> Colours;
            public readonly Rgba Mean;
            // How far its colours lie from their mean, in all, and the channel (its shift) they lie widest along.
            public readonly double Spread;
            readonly int _shift;

            public Box(List<(int Key, double Weight)> colours)
            {
                Colours = colours;
                double total = colours.Sum(c => c.Weight);
                var mean = new double[3];
                double widest = -1;
                for (int i = 0; i < 3; i++)
                {
                    int shift = 16 - 8 * i;
                    double middle = colours.Sum(c => (c.Key >> shift & 255) * c.Weight) / total;
                    double off = colours.Sum(c => ((c.Key >> shift & 255) - middle) * ((c.Key >> shift & 255) - middle) * c.Weight);
                    mean[i] = middle;
                    Spread += off;
                    if (off <= widest) continue;
                    widest = off;
                    _shift = shift;
                }
                Mean = new Rgba((byte)Math.Round(mean[0]), (byte)Math.Round(mean[1]), (byte)Math.Round(mean[2]), 255);
            }

            public Box[] Split()
            {
                var sorted = Colours.OrderBy(c => c.Key >> _shift & 255).ToList();
                double middle = _shift == 16 ? Mean.R : _shift == 8 ? Mean.G : Mean.B;
                int cut = Math.Clamp(sorted.FindIndex(c => (c.Key >> _shift & 255) > middle), 1, sorted.Count - 1);
                return new[] { new Box(sorted.GetRange(0, cut)), new Box(sorted.GetRange(cut, sorted.Count - cut)) };
            }
        }
    }
}
