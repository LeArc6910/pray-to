using System;
using System.Collections.Generic;

namespace Game.Client
{
    // What a stretch of a body is made of, for how light sits on it.
    enum BodyStuff : byte
    {
        Cloth,
        Leather,
        Metal,
        Skin,
        Hair,
        Horn,
        Fur,
    }

    // The last pass over a person drawn in the round (hero Kyle, the old demon king, the plague marshal; Docs/BossLook.md):
    // the rounds are laid as before, each in the few tones of its own ramp, and this pass reads those tones back and
    // lights the whole body at once. A near part throws its shade on what is behind it, a hollow goes dark, an edge
    // turned to the light catches it as its stuff would, and two parts that touch meet in a soft shade: the dark line
    // is left only where one truly hangs in front of the other. Colours that are not of a ramp (a lit blade, an eye,
    // rot, fire) are signs and are left as they are.
    sealed class BodyFinish
    {
        // The tones between and beyond the ones a ramp was given, going cool into the dark and warm into the light.
        public sealed class Grade
        {
            const int Fine = 4;
            readonly Dictionary<int, (byte Ramp, byte Tone)> _of = new Dictionary<int, (byte, byte)>();
            readonly List<Rgba[]> _fine = new List<Rgba[]>();
            readonly List<BodyStuff> _stuff = new List<BodyStuff>();

            static int Key(Rgba c) => c.R << 16 | c.G << 8 | c.B;

            public Grade Add(Rgba[] ramp, BodyStuff stuff)
            {
                byte id = (byte)_fine.Count;
                for (int i = 0; i < ramp.Length; i++) _of[Key(ramp[i])] = (id, (byte)i);
                // One tone below the darkest and one above the lightest.
                var wide = new Rgba[ramp.Length + 2];
                ramp.CopyTo(wide, 1);
                wide[0] = ramp[0].Scale(0.62f).Mix(new Rgba(20, 12, 38), 0.35f);
                float gleam = stuff == BodyStuff.Metal ? 0.5f : stuff == BodyStuff.Cloth ? 0.16f : 0.26f;
                wide[^1] = ramp[^1].Mix(new Rgba(255, 246, 214), gleam);
                var fine = new Rgba[(wide.Length - 1) * Fine + 1];
                for (int k = 0; k < fine.Length; k++)
                {
                    int i = Math.Min(wide.Length - 2, k / Fine);
                    var c = wide[i].Mix(wide[i + 1], (k - i * Fine) / (float)Fine);
                    // Between two tones the colour bows a little: violet on the dark side of the ramp, amber on the light.
                    float off = 1 - Math.Abs((k - i * Fine) / (Fine * 0.5f) - 1), at = k / (fine.Length - 1f);
                    fine[k] = c.Mix(at < 0.5f ? new Rgba(64, 28, 78) : new Rgba(255, 196, 120), off * 0.07f);
                }
                _fine.Add(fine);
                _stuff.Add(stuff);
                return this;
            }

            public bool Read(Rgba c, out byte ramp, out byte tone)
            {
                bool known = _of.TryGetValue(Key(c), out var at);
                (ramp, tone) = at;
                return known;
            }

            public BodyStuff StuffOf(byte ramp) => _stuff[ramp];

            // value: 0 the darkest tone the ramp was given, 1 the next...; in half steps, so it still reads as tones.
            public Rgba At(byte ramp, float value)
            {
                var fine = _fine[ramp];
                int k = (int)Math.Floor((value + 1) * 2 + 0.5f) * (Fine / 2);
                return fine[k < 0 ? 0 : k >= fine.Length ? fine.Length - 1 : k];
            }
        }

        // One pixel as the pass has it, for what a boss draws into its own stuff.
        public struct Spot
        {
            public int X, Y;
            public byte Part, Ramp;
            public BodyStuff Stuff;
            // Where on its part's skin it lies, as the part measures itself.
            public float U, V;
            public float Tone;
        }

        public delegate float Detailer(in Spot spot);

        readonly int _w, _h;
        readonly PixelImage _image;
        readonly float[] _near, _u, _v;
        readonly byte[] _part, _ramp;
        readonly bool[] _read;
        readonly float[] _tone;
        readonly Grade _grade;

        public BodyFinish(PixelImage image, float[] near, byte[] part, float[] u, float[] v, Grade grade)
        {
            _w = image.Width;
            _h = image.Height;
            _image = image;
            _near = near;
            _part = part;
            _u = u;
            _v = v;
            _grade = grade;
            _ramp = new byte[near.Length];
            _tone = new float[near.Length];
            _read = new bool[near.Length];
            for (int i = 0; i < near.Length; i++)
            {
                if (part[i] == 0) continue;
                _read[i] = grade.Read(image[i % _w, i / _w], out _ramp[i], out byte tone);
                _tone[i] = tone;
            }
        }

        bool Open(int j, float near) => _part[j] == 0 || _near[j] < near - 2.4f;

        static readonly (int X, int Y)[] Round = { (3, 0), (2, 2), (0, 3), (-2, 2), (-3, 0), (-2, -2), (0, -3), (2, -2) };

        // detail: what a boss adds to a spot's tone. stays: the parts whose tones are their own (a face, a blade).
        // cut: how far one part must stand before another for a dark line between them.
        public void Light(Detailer detail, Func<byte, bool> stays, float cut, float shade = 1)
        {
            int left = _w, right = 0, top = _h, foot = 0;
            for (int i = 0; i < _part.Length; i++)
            {
                if (_part[i] == 0 || stays(_part[i])) continue;
                int x = i % _w, y = i / _w;
                if (x < left) left = x;
                if (x > right) right = x;
                if (y < top) top = y;
                if (y > foot) foot = y;
            }
            if (right <= left || foot <= top) return;
            float midX = (left + right) * 0.5f, halfX = (right - left) * 0.5f + 1, high = foot - top + 1;
            var made = new float[_part.Length];
            var line = new bool[_part.Length];
            var beside = new[] { -1, 1, -_w, _w };
            for (int y = top; y <= foot; y++)
                for (int x = left; x <= right; x++)
                {
                    int i = y * _w + x;
                    if (_part[i] == 0 || stays(_part[i])) continue;
                    bool inside = x > 0 && y > 0 && x < _w - 1 && y < _h - 1;
                    if (!inside) { made[i] = _tone[i]; continue; }
                    var stuff = _read[i] ? _grade.StuffOf(_ramp[i]) : BodyStuff.Cloth;
                    float near = _near[i], tone = _tone[i];

                    // The step between two tones of one stuff, softened by half.
                    float sum = 0;
                    int count = 0;
                    foreach (int step in beside)
                    {
                        int j = i + step;
                        if (_part[j] != _part[i] || !_read[j] || _ramp[j] != _ramp[i]) continue;
                        sum += _tone[j];
                        count++;
                    }
                    if (count > 1 && stuff != BodyStuff.Metal) tone += (sum / count - tone) * 0.15f;

                    // The whole of the body under one light, up on the left.
                    float lit = 0.2f - 0.36f * (y - top) / high - 0.3f * (x - midX) / halfX;

                    // What stands nearer about it closes it in; what stands nearer toward the light shades it.
                    float shut = 0;
                    foreach (var (ox, oy) in Round)
                    {
                        int nx = x + ox, ny = y + oy;
                        if (nx < 0 || ny < 0 || nx >= _w || ny >= _h || _part[ny * _w + nx] == 0) continue;
                        float over = _near[ny * _w + nx] - near;
                        if (over > 1.6f) shut += Math.Min(1, (over - 1.6f) / 4);
                    }
                    float cast = 0;
                    for (int k = 1; k <= 6; k++)
                    {
                        int nx = x - (k * 2 + 2) / 3, ny = y - k;
                        if (nx < 0 || ny < 0) break;
                        int j = ny * _w + nx;
                        if (_part[j] == 0 || _part[j] == _part[i]) continue;
                        float over = _near[j] - near;
                        if (over > 1.2f + k * 0.55f) { cast = Math.Max(cast, 1.15f - k * 0.13f); break; }
                    }
                    lit -= (Math.Min(0.8f, shut * 0.16f) + cast * 0.6f) * shade;

                    // Its edges: one turned up to the light, one turned down from it.
                    bool up = Open(i - _w, near), back = Open(i - 1, near), under = Open(i + _w, near), far = Open(i + 1, near);
                    if (up || back)
                    {
                        float gleam = stuff == BodyStuff.Metal ? 0.9f : stuff == BodyStuff.Leather || stuff == BodyStuff.Horn ? 0.55f : stuff == BodyStuff.Skin ? 0.3f : 0.35f;
                        lit += up && back ? gleam * 1.2f : up ? gleam : gleam * 0.7f;
                    }
                    else if (under || far)
                    {
                        lit -= stuff == BodyStuff.Metal ? 0.75f : 0.45f;
                    }

                    // Where it goes behind another: a line if that one hangs well clear, else only its shade.
                    float jump = 0;
                    foreach (int step in beside)
                        if (_part[i + step] != 0 && _part[i + step] != _part[i]) jump = Math.Max(jump, _near[i + step] - near);
                    if (jump > cut) line[i] = true;
                    else if (jump > 1.2f) lit -= 0.7f + 0.5f * (jump - 1.2f) / (cut - 1.2f);

                    var spot = new Spot { X = x, Y = y, Part = _part[i], Ramp = _ramp[i], Stuff = stuff, U = _u[i], V = _v[i], Tone = tone };
                    if (_read[i]) lit += detail(spot);
                    made[i] = tone + lit;
                }

            for (int y = top; y <= foot; y++)
                for (int x = left; x <= right; x++)
                {
                    int i = y * _w + x;
                    if (_part[i] == 0 || stays(_part[i])) continue;
                    if (_read[i])
                    {
                        _tone[i] = made[i];
                        _image[x, y] = _grade.At(_ramp[i], line[i] ? Math.Min(made[i] - 1.6f, 0) - 0.6f : made[i]);
                    }
                    else if (line[i]) _image[x, y] = _image[x, y].Scale(0.5f);
                }
        }

        // The rim round a figure, a pixel bigger on every side as PixelImage.Outlined makes it: dark, but each stretch of it a
        // dark of what it goes round, so that cloth, brass and hair end each in its own way.
        public static PixelImage Rimmed(PixelImage image, Rgba ink, float own = 0.42f)
        {
            var made = new PixelImage(image.Width + 2, image.Height + 2);
            made.Draw(image, 1, 1);
            for (int y = -1; y <= image.Height; y++)
                for (int x = -1; x <= image.Width; x++)
                {
                    if (image.IsSet(x, y)) continue;
                    int r = 0, g = 0, b = 0, n = 0;
                    for (int k = 0; k < 4; k++)
                    {
                        int nx = x + (k == 0 ? -1 : k == 1 ? 1 : 0), ny = y + (k == 2 ? -1 : k == 3 ? 1 : 0);
                        if (!image.IsSet(nx, ny)) continue;
                        var c = image[nx, ny];
                        r += c.R;
                        g += c.G;
                        b += c.B;
                        n++;
                    }
                    if (n == 0) continue;
                    var mean = new Rgba(r / n, g / n, b / n);
                    float bright = Math.Max(mean.R, Math.Max(mean.G, mean.B)) / 255f;
                    made[x + 1, y + 1] = ink.Mix(mean.Scale(0.42f - 0.16f * bright), own);
                }
            return made;
        }
    }
}
