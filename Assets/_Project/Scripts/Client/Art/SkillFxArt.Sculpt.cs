using System;
using System.Collections.Generic;

namespace Game.Client
{
    // How a class draws a giant of its own (Docs/PlayerMotion.md 4): it is built of rounded limbs and flat plates in a
    // space of its own, and comes out lit from above, dark where one part passes behind another, its outline burning as
    // if the light were at its back, and going to nothing below. For a figure as tall as the screen, in one sprite.
    sealed class FxSculpture
    {
        struct Part
        {
            public float X0, Y0, R0, X1, Y1, R1, Z, Light;
            public (float X, float Y)[] Points;
            public Rgba[] Ramp;
        }

        readonly List<Part> _parts = new List<Part>();
        readonly float _scale;
        Rgba[] _ramp;
        float _left, _top;

        // Everything after is given in units of this many pixels.
        public FxSculpture(float scale) => _scale = scale;

        // Everything after is moved by this much: room over a head for a raised arm, or beside it.
        public FxSculpture At(float x, float y)
        {
            _left = x;
            _top = y;
            return this;
        }

        // Everything after is of these colours (gold on a knight of steel); null for those given to Draw.
        public FxSculpture Of(Rgba[] ramp)
        {
            _ramp = ramp;
            return this;
        }

        // A limb from one round end to the other. Z is how near it is; light makes it paler or (below nought) darker.
        public FxSculpture Limb(float x0, float y0, float r0, float x1, float y1, float r1, float z = 0, float light = 0)
        {
            float s = _scale;
            _parts.Add(new Part { X0 = (x0 + _left) * s, Y0 = (y0 + _top) * s, R0 = r0 * s, X1 = (x1 + _left) * s, Y1 = (y1 + _top) * s, R1 = r1 * s, Z = z * s, Light = light, Ramp = _ramp });
            return this;
        }

        public FxSculpture Ball(float x, float y, float r, float z = 0, float light = 0) => Limb(x, y, r, x, y, r, z, light);

        // A flat plate with straight sides (steel, cloth, a horn), lit as given: 0 dark to 1 pale.
        public FxSculpture Plate(float z, float light, params float[] xy)
        {
            var points = new (float, float)[xy.Length / 2];
            for (int i = 0; i < points.Length; i++) points[i] = ((xy[2 * i] + _left) * _scale, (xy[2 * i + 1] + _top) * _scale);
            _parts.Add(new Part { Points = points, Z = z * _scale, Light = light, Ramp = _ramp });
            return this;
        }

        // The same limb on both sides of the line x = middle.
        public FxSculpture Pair(float middle, float x0, float y0, float r0, float x1, float y1, float r1, float z = 0, float light = 0) =>
            Limb(x0, y0, r0, x1, y1, r1, z, light).Limb(2 * middle - x0, y0, r0, 2 * middle - x1, y1, r1, z, light);

        public FxSculpture PlatePair(float middle, float z, float light, params float[] xy)
        {
            Plate(z, light, xy);
            var other = (float[])xy.Clone();
            for (int i = 0; i < other.Length; i += 2) other[i] = 2 * middle - other[i];
            return Plate(z, light, other);
        }

        static bool Inside((float X, float Y)[] points, float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
                if (points[i].Y > y != points[j].Y > y && x < (points[j].X - points[i].X) * (y - points[i].Y) / (points[j].Y - points[i].Y) + points[i].X) inside = !inside;
            return inside;
        }

        // The picture. From fade (a share of the height) down it goes to nothing; rim is how strongly its outline burns; worn
        // (0 to 1) how far it has come apart; glow, the colours its outline burns in if not its own.
        public PixelImage Draw(Rgba[] r, int width, int height, float fade = 0.7f, float rim = 1, float worn = 0, float solid = 0.95f, Rgba[] glow = null)
        {
            var image = new PixelImage(width, height);
            var owner = new int[width * height];
            var depth = new float[width * height];
            var light = new float[width * height];
            for (int n = 0; n < _parts.Count; n++)
            {
                var part = _parts[n];
                float left, right, top, bottom;
                if (part.Points != null)
                {
                    left = top = float.MaxValue;
                    right = bottom = float.MinValue;
                    foreach (var (px, py) in part.Points) { left = Math.Min(left, px); right = Math.Max(right, px); top = Math.Min(top, py); bottom = Math.Max(bottom, py); }
                }
                else
                {
                    left = Math.Min(part.X0 - part.R0, part.X1 - part.R1);
                    right = Math.Max(part.X0 + part.R0, part.X1 + part.R1);
                    top = Math.Min(part.Y0 - part.R0, part.Y1 - part.R1);
                    bottom = Math.Max(part.Y0 + part.R0, part.Y1 + part.R1);
                }
                float ax = part.X1 - part.X0, ay = part.Y1 - part.Y0, length = ax * ax + ay * ay;
                for (int y = Math.Max(0, (int)top); y < Math.Min(height, bottom + 1); y++)
                {
                    for (int x = Math.Max(0, (int)left); x < Math.Min(width, right + 1); x++)
                    {
                        float px = x + 0.5f, py = y + 0.5f, z, lit;
                        if (part.Points != null)
                        {
                            if (!Inside(part.Points, px, py)) continue;
                            z = part.Z;
                            lit = part.Light - 0.12f * (py - top) / Math.Max(1, bottom - top);
                        }
                        else
                        {
                            float k = length <= 0 ? 0 : Math.Clamp(((px - part.X0) * ax + (py - part.Y0) * ay) / length, 0, 1);
                            float radius = part.R0 + (part.R1 - part.R0) * k, u = (px - part.X0 - ax * k) / radius, v = (py - part.Y0 - ay * k) / radius, far = u * u + v * v;
                            if (far >= 1) continue;
                            float up = (float)Math.Sqrt(1 - far);
                            z = part.Z + up * radius * 0.6f;
                            lit = 0.30f + 0.28f * up - 0.42f * v - 0.16f * u + part.Light;
                        }
                        int at = y * width + x;
                        if (owner[at] != 0 && depth[at] >= z) continue;
                        owner[at] = n + 1;
                        depth[at] = z;
                        light[at] = lit;
                    }
                }
            }
            int Of(int x, int y) => x < 0 || y < 0 || x >= width || y >= height ? 0 : owner[y * width + x];
            for (int y = 0; y < height; y++)
            {
                float left = y / (float)height < fade ? 1 : 1 - (y / (float)height - fade) / (1 - fade);
                for (int x = 0; x < width; x++)
                {
                    int at = y * width + x, one = owner[at];
                    if (one == 0) continue;
                    if (worn > 0 && PixelNoise.Value(x / 4, y / 4, 241) * 0.75f + PixelNoise.Value(x, y, 242) * 0.25f < worn) continue;
                    var own = _parts[one - 1].Ramp ?? r;
                    bool edge = false, seam = false;
                    float up = 0;
                    for (int k = 0; k < 4; k++)
                    {
                        int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), ny = y + (k == 2 ? 1 : k == 3 ? -1 : 0), other = Of(nx, ny);
                        if (other == 0) { edge = true; if (k == 3 || k == 1) up = 1; }
                        else if (other != one && depth[ny * width + nx] > depth[at] + 1.5f) seam = true;
                    }
                    if (!edge && rim > 0 && (Of(x, y - 2) == 0 || Of(x - 2, y) == 0)) light[at] += 0.35f * rim;
                    if (edge && rim > 0) SkillFxArt.Soft(image, x, y, (glow ?? own)[up > 0 ? 0 : 1], left * rim);
                    else if (seam) SkillFxArt.Soft(image, x, y, own[4], left * solid);
                    else SkillFxArt.Soft(image, x, y, SkillFxArt.Shade5(own, 0.98f - light[at], x, y), left * solid);
                }
            }
            return image;
        }
    }
}
