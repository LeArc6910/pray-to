using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Game.Client
{
    // LookPage <creature> <folder>: its side, its ways round, its states and its motions, each picture on its own and
    // see-through, so that pack.py can cut both versions at the same place. A creature is a method here with its name
    // (one file for each, Looks.<Name>.cs), which may use only what both checkouts have.
    static partial class Looks
    {
        // A motion's pictures a second.
        public const float Rate = 12.5f;

        public sealed class Shots
        {
            readonly string _folder;
            readonly Dictionary<string, int> _count = new Dictionary<string, int>();
            public Shots(string folder) => _folder = folder;

            void Put(string set, PixelImage picture)
            {
                int n = _count.TryGetValue(set, out int had) ? had : 0;
                _count[set] = n + 1;
                string to = Path.Combine(_folder, set);
                Directory.CreateDirectory(to);
                Png.Save(picture, Path.Combine(to, n.ToString("000", CultureInfo.InvariantCulture) + ".png"));
            }

            public void Side(PixelImage picture) => Put("side", picture);
            public void Way(PixelImage picture) => Put("eight", picture);
            public void State(PixelImage picture) => Put("states", picture);

            // A motion as steps, each held for its seconds; every step may be seen from more than one side at once.
            public void Clip(string name, IEnumerable<(PixelImage[] Seen, float Seconds)> steps)
            {
                float due = 0, at = 0;
                foreach (var (seen, seconds) in steps)
                {
                    at += seconds;
                    if (at <= due + 0.0001f) continue;
                    var row = Beside(seen);
                    for (; due < at - 0.0001f; due += 1 / Rate) Put("clips/" + name, row);
                }
            }
        }

        public static PixelImage Copy(PixelImage from, bool mirrored = false)
        {
            var to = new PixelImage(from.Width, from.Height);
            for (int y = 0; y < from.Height; y++)
                for (int x = 0; x < from.Width; x++) to[mirrored ? from.Width - 1 - x : x, y] = from[x, y];
            return to;
        }

        static PixelImage Beside(PixelImage[] seen)
        {
            var row = new PixelImage(seen.Sum(p => p.Width), seen.Max(p => p.Height));
            int left = 0;
            foreach (var p in seen)
            {
                for (int y = 0; y < p.Height; y++)
                    for (int x = 0; x < p.Width; x++) row[left + x, y] = p[x, y];
                left += p.Width;
            }
            return row;
        }

        static int Main(string[] args)
        {
            var draw = args.Length < 2 ? null : typeof(Looks).GetMethod(args[0], BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.IgnoreCase, null, new[] { typeof(Shots) }, null);
            if (draw == null)
            {
                Console.Error.WriteLine("LookPage <creature> <folder>: " + string.Join(", ", typeof(Looks).GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
                    .Where(m => m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType == typeof(Shots)).Select(m => m.Name.ToLowerInvariant())));
                return 1;
            }
            draw.Invoke(null, new object[] { new Shots(args[1]) });
            return 0;
        }
    }
}
