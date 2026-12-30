using System;

namespace Game.Client
{
    // Where a worked-over picture gives when a pose squashes or stretches it. CreatureArt.Reshaped repeats (or drops) one
    // and the same middle column and low row, which smears a detailed picture there (a slit eye becomes a block, a grate a
    // blot). These take the same number of rows and columns, so the picture comes out as big as before, but one here and
    // one there, each where its neighbours are most alike.
    static partial class MonsterPictureArt
    {
        // The columns and rows to repeat or drop, or null for a picture that keeps to the one place.
        public static (int[] Columns, int[] Rows)? Folds(string id, MonsterView view, int rows, int columns)
        {
            var picture = Of(id);
            if (picture == null || !picture.Detailed) return null;
            bool back = view == MonsterView.Back;
            var folds = back ? picture.BackFolds : picture.SideFolds;
            int count = Math.Abs(columns);
            // Both numbers of a pose are the same (PoseStep), so one list serves for them.
            if (Math.Abs(rows) != count || count == 0) return null;
            while (folds.Count <= count) folds.Add(null);
            return folds[count] ??= Folded(picture, back ? picture.Back : picture.Side, back ? picture.BackParts : picture.SideParts, count);
        }

        static (int[] Columns, int[] Rows)? Folded(MonsterPicture picture, string[] rows, string[] parts, int count)
        {
            int width = rows[0].Length, height = rows.Length;
            // How much a pixel stands out from the one after it. An eye is not to be touched.
            int Apart(int x1, int y1, int x2, int y2)
            {
                if (parts[y1][x1] == 'E' || parts[y1][x1] == 'e') return 20000;
                bool one = rows[y1][x1] != '.', other = rows[y2][x2] != '.';
                if (!one && !other) return 0;
                if (one != other) return 200;
                var a = picture.Palette[rows[y1][x1]];
                var b = picture.Palette[rows[y2][x2]];
                return Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B);
            }
            var columns = new int[width - 1];
            for (int x = 1; x < width - 1; x++)
                for (int y = 0; y < height; y++) columns[x] += Apart(x, y, x - 1, y) + Apart(x, y, x + 1, y);
            var lines = new int[height - 1];
            for (int y = 1; y < height - 1; y++)
                for (int x = 0; x < width; x++) lines[y] += Apart(x, y, x, y - 1) + Apart(x, y, x, y + 1);
            // Rows come and go in the lower half, under the face, as before.
            return (Quietest(columns, width / 6, width * 5 / 6, count, 0), Quietest(lines, height / 2, height * 9 / 10, count, picture.Headroom));
        }

        // The quietest line of each of so many stretches between two lines.
        static int[] Quietest(int[] loud, int from, int to, int count, int shift)
        {
            var found = new int[count];
            for (int i = 0; i < count; i++)
            {
                int first = from + (to - from) * i / count, last = from + (to - from) * (i + 1) / count;
                int best = first;
                for (int at = first + 1; at < last - 1; at++)
                    if (loud[at] < loud[best]) best = at;
                found[i] = best + shift;
            }
            return found;
        }

        // Which line of the old picture each line of the new one shows.
        static int[] Lines(int length, int[] folds, bool added)
        {
            var from = new int[added ? length + folds.Length : length - folds.Length];
            int to = 0;
            for (int at = 0; at < length; at++)
            {
                bool fold = Array.IndexOf(folds, at) >= 0;
                if (fold && !added) continue;
                from[to++] = at;
                if (fold) from[to++] = at;
            }
            return from;
        }

        public static PixelImage Reshaped(PixelImage image, bool taller, int[] columns, int[] rows)
        {
            var fromX = Lines(image.Width, columns, !taller);
            var fromY = Lines(image.Height, rows, taller);
            var result = new PixelImage(fromX.Length, fromY.Length);
            for (int y = 0; y < fromY.Length; y++)
                for (int x = 0; x < fromX.Length; x++) result[x, y] = image[fromX[x], fromY[y]];
            return result;
        }
    }
}
