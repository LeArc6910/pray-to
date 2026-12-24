using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The hands a finisher's name can be painted in: a wet brush, a broad block, an engraved court letter.
    enum LetterStyle { Brush, Heavy, Serif }

    // A finisher's name as pixels (Docs/BossUltimate.md 3). The name is only ever the word in the boss's sheet
    // (boss_attacks.csv, the name column); its letters come from the baked files (Resources/Letters, made by
    // DevTools/Fonts/make-finisher-letters.py), not from a font, so any name comes out the same in the game, on the web
    // and in the tools. What a boss paints them with is its own (NameCut.Picture).
    static class FinisherLetters
    {
        // How the file of a style is read, by its name; the game and the tools each set their own.
        public static Func<string, byte[]> Read { get; set; }

        // Between two lines, and what is left for a space, in pixels.
        const int Leading = 6;

        static readonly Dictionary<LetterStyle, byte[]> Files = new Dictionary<LetterStyle, byte[]>();

        static byte[] File(LetterStyle style)
        {
            if (Files.TryGetValue(style, out var file)) return file;
            file = Read?.Invoke(style.ToString());
            if (file == null || file.Length < 8 || file[0] != 'F' || file[1] != 'L' || file[2] != 'T' || file[3] != '1') file = Array.Empty<byte>();
            return Files[style] = file;
        }

        // One letter in a file: where its line of the table is; 0 when the file has none.
        static int Find(byte[] file, char letter)
        {
            if (file.Length == 0) return 0;
            int low = 0, high = (file[4] | file[5] << 8) - 1;
            while (low <= high)
            {
                int middle = (low + high) / 2, at = 8 + middle * 12, code = file[at] | file[at + 1] << 8;
                if (code == letter) return at;
                if (code < letter) low = middle + 1; else high = middle - 1;
            }
            return 0;
        }

        // In its own hand, or in another's when that one lacks it; none at all for what nobody has.
        static (byte[] File, int At) Glyph(LetterStyle style, char letter)
        {
            var own = File(style);
            int at = Find(own, letter);
            if (at > 0) return (own, at);
            foreach (LetterStyle other in Enum.GetValues(typeof(LetterStyle)))
                if (Find(File(other), letter) is int found && found > 0) return (File(other), found);
            return (own, 0);
        }

        public static bool Has(LetterStyle style, char letter) => letter == ' ' || Find(File(style), letter) > 0;
        // Whether every letter of a name is in one of the files; a name with one that is not (a Chinese character) is
        // left to the plain card (GameRoot.DrawFinisherName), whose font knows more.
        public static bool Knows(string name)
        {
            foreach (char letter in name ?? "")
                if (letter != ' ' && Glyph(LetterStyle.Brush, letter).At == 0) return false;
            return !string.IsNullOrWhiteSpace(name);
        }

        // The name in one line, or in two parted at the space that leaves them most alike (the same one line when it has none).
        public static string[] Lines(string name, int rows)
        {
            name = (name ?? "").Trim();
            int best = -1;
            if (rows > 1)
                for (int i = 1; i < name.Length - 1; i++)
                    if (name[i] == ' ' && (best < 0 || Math.Abs(2 * i + 1 - name.Length) < Math.Abs(2 * best + 1 - name.Length))) best = i;
            return best < 0 ? new[] { name } : new[] { name.Substring(0, best).TrimEnd(), name.Substring(best + 1).TrimStart() };
        }

        // Laid out in the middle of a picture with so much left free round them.
        public static NameWords Lay(string name, LetterStyle style, int rows, int marginX, int marginY)
        {
            var lines = Lines(name, rows);
            var put = new List<(byte[] File, int At, int X, int Y, int Line)>();
            int widest = 1, pitch = 0;
            var wide = new int[lines.Length];
            var file = File(style);
            pitch = (file.Length == 0 ? 48 : file[6] | file[7] << 8) + Leading;
            for (int line = 0; line < lines.Length; line++)
            {
                int x = 0, right = 0;
                foreach (char letter in lines[line])
                {
                    var (from, at) = Glyph(style, letter);
                    if (at == 0) { x += 16; continue; }
                    put.Add((from, at, x + (sbyte)from[at + 2], line * pitch + (sbyte)from[at + 3], line));
                    right = Math.Max(right, x + (sbyte)from[at + 2] + from[at + 4]);
                    x += letter == ' ' ? Math.Max(12, from[at + 6] * 3 / 4) : from[at + 6];
                }
                wide[line] = right;
                widest = Math.Max(widest, right);
            }
            put.RemoveAll(p => p.File[p.At + 4] == 0);
            int top = int.MaxValue, bottom = 1;
            foreach (var p in put) (top, bottom) = (Math.Min(top, p.Y), Math.Max(bottom, p.Y + p.File[p.At + 5]));
            if (top == int.MaxValue) top = 0;
            var words = new NameWords(widest + 2 * marginX, bottom - top + 2 * marginY, lines.Length, put.Count);
            for (int i = 0; i < put.Count; i++)
            {
                var (from, at, px, py, line) = put[i];
                int rowsAt = from[at + 8] | from[at + 9] << 8 | from[at + 10] << 16 | from[at + 11] << 24, across = (from[at + 4] + 7) / 8;
                int left = marginX + (widest - wide[line]) / 2 + px, up = marginY + py - top;
                for (int y = 0; y < from[at + 5]; y++)
                    for (int x = 0; x < from[at + 4]; x++)
                        if ((from[rowsAt + y * across + x / 8] >> (7 - x % 8) & 1) != 0) words.Set(left + x, up + y, i, (i + (x + 0.5f) / from[at + 4]) / put.Count);
            }
            words.Measure();
            return words;
        }

        // The plain way to paint them: lit from above, a rim round them and a shadow under. A boss that wants no more
        // than its own colours can do with this.
        public static PixelImage Plain(NameWords words, Ramp fill, Rgba rim, int thick = 2)
        {
            var image = new PixelImage(words.Width, words.Height);
            for (int y = 0; y < words.Height; y++)
                for (int x = 0; x < words.Width; x++)
                    if (words[x, y])
                    {
                        float down = words.Down(y);
                        image[x, y] = !words[x, y - 1] ? fill.Light : !words[x, y + 1] ? fill.Dark : down < 0.55f ? fill.Main : fill.Shade;
                    }
                    else if (words.Out(x, y) <= thick || words.Out(x - 1, y - 2) <= thick) image[x, y] = rim;
            return image;
        }
    }

    // A name laid out: which pixels are letters, how far any other is from them, and how far along the writing each is.
    sealed class NameWords
    {
        const float Far = 1000;
        readonly bool[] _set;
        readonly float[] _out, _in, _along;

        public NameWords(int width, int height, int rows, int letters)
        {
            (Width, Height, Rows, Letters) = (width, height, rows, letters);
            (_set, _out, _in, _along) = (new bool[width * height], new float[width * height], new float[width * height], new float[width * height]);
        }

        // The picture's size, the margins in it.
        public int Width { get; }
        public int Height { get; }
        public int Rows { get; }
        public int Letters { get; }
        // Where the letters themselves begin and end.
        public int Top { get; private set; }
        public int Bottom { get; private set; }

        public bool this[int x, int y] => x >= 0 && y >= 0 && x < Width && y < Height && _set[y * Width + x];
        // Pixels from the nearest letter (0 in one), and in a letter pixels from its edge.
        public float Out(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height ? _out[y * Width + x] : Far;
        public float In(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height ? _in[y * Width + x] : 0;
        // How far along the writing a letter's pixel is: 0 where the brush was put down, 1 where it was lifted.
        public float Along(int x, int y) => _along[y * Width + x];
        // How far down its line, 0 to 1.
        public float Down(int y) => Bottom <= Top ? 0 : Math.Clamp((y - Top) % ((Bottom - Top) / (float)Rows) / ((Bottom - Top) / (float)Rows), 0, 1);

        internal void Set(int x, int y, int letter, float along)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height) return;
            _set[y * Width + x] = true;
            _along[y * Width + x] = along;
        }

        internal void Measure()
        {
            (Top, Bottom) = (Height, 0);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    if (_set[y * Width + x]) (Top, Bottom) = (Math.Min(Top, y), Math.Max(Bottom, y + 1));
            Spread(_out, true);
            Spread(_in, false);
        }

        // The distance to the nearest pixel that is a letter's (or is not), across two passes.
        void Spread(float[] to, bool letters)
        {
            const float Slant = 1.414f;
            for (int i = 0; i < to.Length; i++) to[i] = _set[i] == letters ? 0 : Far;
            float At(int x, int y) => x < 0 || y < 0 || x >= Width || y >= Height ? letters ? Far : 0 : to[y * Width + x];
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    to[y * Width + x] = Math.Min(to[y * Width + x], Math.Min(Math.Min(At(x - 1, y), At(x, y - 1)) + 1, Math.Min(At(x - 1, y - 1), At(x + 1, y - 1)) + Slant));
            for (int y = Height - 1; y >= 0; y--)
                for (int x = Width - 1; x >= 0; x--)
                    to[y * Width + x] = Math.Min(to[y * Width + x], Math.Min(Math.Min(At(x + 1, y), At(x, y + 1)) + 1, Math.Min(At(x + 1, y + 1), At(x - 1, y + 1)) + Slant));
        }
    }
}
