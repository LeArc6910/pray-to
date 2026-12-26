using System;
using System.Collections.Generic;

namespace Game.Client
{
    // How the dragon looks apart from how it stands: what is broken, what burns, how full of fire it is.
    struct DragonLook
    {
        // A bit for every part broken, and for every part bared of its scales in the last phase (World.DragonPart's order).
        public int Broken, Bared;
        // The part that glows with what it drinks, -1 for none, and how brightly.
        public int Lit;
        public float Heat;
        // How far its fire has come up its throat, and how bright: 0 to 1.
        public float Fire;
        public bool Has(int part) => (Broken >> part & 1) != 0;
        public bool Bare(int part) => (Bared >> part & 1) != 0;
        public static DragonLook Whole => new DragonLook { Lit = -1 };
    }

    // The dragon of the red star (EB8, Docs/RedDragon.md): a red dragon on four feet. It is not a set of frames but a
    // body of bones, drawn anew for whichever way it faces: tapered bones, plates and skins laid into a depth buffer,
    // shaded in the few reds of its concept, and outlined. So it turns through every way between, and is as big from
    // the front as from the side. How it stands is RedDragonArt.Rig.cs, how it moves RedDragonArt.Motion.cs.
    static partial class RedDragonArt
    {
        public const int Width = 336, Height = 288, Floor = 112;
        public const int BodyHeight = 78;

        static readonly Rgba[] Hide = Palette("12060a", "210a10", "341115", "4e1a1b", "702a26", "a0473c", "d47d66");
        static readonly Rgba[] HideDark = Palette("0d0508", "170810", "250c12", "371416", "4c1f1d", "6a3029", "8c4a3e");
        static readonly Rgba[] Belly = Palette("36100e", "6b2010", "a53c10", "d85f12", "f58a1e", "ffb53c", "ffdc80");
        static readonly Rgba[] BellyDim = Palette("2a0c10", "4a1712", "702a14", "954018", "b55c22", "cf8238", "e2a85c");
        static readonly Rgba[] Skin = Palette("17060c", "28090f", "3d0d12", "541315", "6e1c18", "8c2c1c", "c04a1c");
        static readonly Rgba[] Bony = Palette("1a0a0d", "321418", "512422", "743830", "9a5443", "c07c61", "e4b08b");
        static readonly Rgba[] Nail = Palette("3a120d", "6e2410", "a84312", "dd6a1a", "f59b34", "ffc766", "ffe9ae");
        static readonly Rgba[] Mouth = Palette("23060a", "46090e", "751318", "a02320", "cc3f28", "ef6a30", "ff9a4a");
        static readonly Rgba[] Hot = Palette("7a1c0a", "b8370c", "e85f12", "ff8d22", "ffb845", "ffdf85", "fff6d0");
        static readonly Rgba[] Star = Palette("ff7a1c", "ff9a2e", "ffb948", "ffd670", "ffeaa0", "fff6cf", "ffffff");
        static readonly Rgba Edge = Rgba.Hex("0b0308");

        static Rgba[] Palette(params string[] hexes)
        {
            var colors = new Rgba[hexes.Length];
            for (int i = 0; i < hexes.Length; i++) colors[i] = Rgba.Hex(hexes[i]);
            return colors;
        }

        enum Coat : byte { None, Hide, Dark, Skin, Bony, Nail, Mouth, Star, Tooth }

        // One drawing of it: kept and used again, so that turning it does not make garbage.
        sealed class Canvas : BoneCanvas<Coat>
        {
            public DragonLook Look;
            public Canvas() : base(RedDragonArt.Width, RedDragonArt.Height, Floor, Edge) { }

            public void Begin(float yaw, DragonLook look)
            {
                Begin(yaw);
                Look = look;
            }

            // A skin stretched between two fingers from the wrist, its free edge drawn in between them.
            public void Web(Bone3 root, Bone3 one, Bone3 two, float scallop, int part, bool torn, float seed)
            {
                Bone3 a = On(root), b = On(one), c = On(two);
                int x0 = Math.Max(1, (int)MathF.Min(a.X, MathF.Min(b.X, c.X))), x1 = Math.Min(Width - 2, (int)MathF.Max(a.X, MathF.Max(b.X, c.X)) + 1);
                int y0 = Math.Max(1, (int)MathF.Min(a.Y, MathF.Min(b.Y, c.Y))), y1 = Math.Min(Height - 2, (int)MathF.Max(a.Y, MathF.Max(b.Y, c.Y)) + 1);
                float area = (b.X - a.X) * (c.Y - a.Y) - (c.X - a.X) * (b.Y - a.Y);
                if (MathF.Abs(area) < 0.5f || x1 < x0 || y1 < y0) return;
                Grow(x0, y0, x1, y1);
                var normal = Seen(Bone3.Cross(one - root, two - root).Unit);
                if (normal.Z < 0) normal = normal * -1;
                float light = Bone3.Dot(normal, Light);
                for (int y = y0; y <= y1; y++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        float px = x + 0.5f - a.X, py = y + 0.5f - a.Y;
                        float w1 = (px * (c.Y - a.Y) - (c.X - a.X) * py) / area, w2 = ((b.X - a.X) * py - px * (b.Y - a.Y)) / area;
                        if (w1 < 0 || w2 < 0) continue;
                        float r = w1 + w2;
                        if (r > 1) continue;
                        float u = r < 1e-4f ? 0.5f : w2 / r, bow = 4 * u * (1 - u);
                        float rim = 1 - scallop * bow;
                        if (r > rim) continue;
                        // A broken wing's skin has gone from its edge in.
                        if (torn && r > rim - 0.34f + 0.3f * PixelNoise.Value((int)(u * 9), (int)(seed * 7), 41) + 0.05f * PixelNoise.Value(x, y, 3)) continue;
                        float depth = a.Z + (b.Z - a.Z) * w1 + (c.Z - a.Z) * w2;
                        int i = y * Width + x;
                        if (depth <= Depth[i]) continue;
                        Depth[i] = depth;
                        // It hangs in folds: dark by the fingers, lit where it bellies out, and warm by its rim.
                        float tone = 0.2f + 0.45f * light + 0.26f * bow - 0.2f * r;
                        float vein = MathF.Abs(u - 0.5f - 0.1f * MathF.Sin(r * 9 + seed)) * r;
                        if (vein < 0.018f) tone += Look.Bare(part) ? 0.4f : -0.18f;
                        float warm = (r / rim - 0.72f) * 3.2f * bow - 0.35f + 0.5f * PixelNoise.Value((int)(u * 7), (int)(r * 6), (int)(seed * 13) + 5);
                        int step = Step(tone);
                        var color = Skin[Math.Min(step, 5)];
                        if (warm > 0.42f) color = warm > 0.62f ? Belly[4] : Belly[3];
                        else if (warm > 0.3f) color = Skin[6];
                        Ink[i] = Marked(color, part, step, x, y, u * 5, r * 5);
                    }
                }
            }

            static int Step(float tone)
            {
                int step = (int)((tone * 0.76f + 0.13f) * 7);
                return step < 0 ? 0 : step > 6 ? 6 : step;
            }

            protected override Rgba Paint(Coat coat, int part, float light, float v, float u, float along, bool belly, int x, int y, float thick)
            {
                switch (coat)
                {
                    case Coat.Star: return Star[Step(light * 0.55f + 0.1f)];
                    case Coat.Tooth: return Bony[Math.Max(4, Step(light + 0.5f))];
                    case Coat.Mouth: return (Look.Fire > 0.5f ? Hot : Mouth)[Math.Min(5, Step(light * 0.7f + (Look.Fire > 0.5f ? 0.25f : 0)))];
                    case Coat.Nail: return Marked(Nail[Step(light * 0.8f + 0.1f)], part, Step(light), x, y, u * 3, along);
                    case Coat.Bony:
                        float ring = along * 3.2f - MathF.Floor(along * 3.2f);
                        return Marked(Bony[Step(light * 0.85f + (ring < 0.3f ? -0.28f : 0.02f))], part, Step(light), x, y, u * 3, along);
                }
                if (belly)
                {
                    // The plates of its throat and breast, each lit along its upper edge and dark where the next begins.
                    float band = along * 1.75f - MathF.Floor(along * 1.75f);
                    float tone = light * 0.6f + 0.4f + (band < 0.2f ? -0.55f : band > 0.72f ? 0.14f : 0) - (MathF.Abs(u) > 0.62f ? 0.22f : 0);
                    bool lit = Look.Fire > 0 && along > 7.2f - 7.4f * Look.Fire || Look.Bare(9);
                    var plates = lit ? Hot : Belly;
                    return Marked(plates[Step(tone)], 9, Step(tone), x, y, u * 3, along);
                }
                // Rows of scales, every other one set half over: a dark seam below each, a light lip above it.
                float cell = along * 3.4f, row = MathF.Floor(cell), inRow = cell - row;
                float across = u * MathF.Max(2, thick / 4.2f) + (((int)row & 1) == 0 ? 0 : 0.5f), column = MathF.Floor(across), inColumn = across - column;
                float grain = 0;
                if (thick > 5)
                {
                    if (inRow < 0.26f || inColumn < 0.18f) grain = -0.16f;
                    else if (inRow > 0.62f && inColumn > 0.4f) grain = 0.1f + 0.1f * PixelNoise.Value((int)row, (int)column, 17);
                }
                float shade = light + grain - (v < -0.2f ? 0.14f : 0);
                bool seam = thick > 4 && (inRow < 0.26f || inColumn < 0.18f);
                if (seam && part >= 0 && Look.Lit != part)
                {
                    // Bared, the fire shows in every seam; broken, only in a crack here and there.
                    if (Look.Has(part)) { if (PixelNoise.Value((int)(row / 2), (int)column, 77) > 0.66f) return Belly[Math.Min(3, 1 + Step(light) / 2)]; }
                    else if (Look.Bare(part)) return Belly[Math.Min(5, 2 + Step(light) / 2)];
                }
                return Marked((coat == Coat.Dark ? HideDark : Hide)[Step(shade)], part, Step(shade), x, y, u * 3, along);
            }

            // What a part has been through, over whatever covers it: glowing through and through with what it drinks,
            // its scales open in the last phase, or broken and gone out.
            Rgba Marked(Rgba color, int part, int step, int x, int y, float u, float s)
            {
                if (part < 0) return color;
                if (Look.Lit == part) return color.Mix(Hot[Math.Min(6, step + 1)], 0.35f + 0.6f * Look.Heat);
                if (Look.Has(part))
                {
                    return color.Mix(HideDark[Math.Max(0, Math.Min(6, step - 1))], 0.72f);
                }
                return color;
            }

        }

        static readonly Canvas Easel = new Canvas();

        // The dragon standing so, facing so (radians, 0 to the right and a quarter turn up the screen).
        public static PixelImage Draw(DragonPose pose, float yaw, DragonLook look, bool white = false, PixelImage into = null)
        {
            into = into ?? new PixelImage(Width, Height);
            into.Wipe();
            Easel.Begin(yaw, look);
            Build(Easel, pose);
            Easel.End(into, white);
            return into;
        }

        // ---- A stone of the star ----

        const int StoneWide = 58, StoneHigh = 66;
        static readonly Rgba[] StarStone = Palette("0f090d", "1d1217", "30201f", "4a312b", "6a4a3e", "92705c", "c09a80");

        // One of the stones standing about the crater (kind 0 to 3): cut flat on every side as something that broke is, dark,
        // and split along its joins to the red in it. Its foot is the picture's bottom row.
        public static PixelImage Stone(int kind)
        {
            var image = new PixelImage(StoneWide, StoneHigh);
            var planes = new List<(Bone3 N, float D, int Id)>();
            for (int i = 0; i < 15; i++)
            {
                float turn = i * 2.399963f + kind * 1.3f, up = -0.25f + 1.2f * i / 14f + 0.16f * (PixelNoise.Value(i, kind, 7) - 0.5f), flat = (float)Math.Sqrt(Math.Max(0.02f, 1 - up * up));
                // Taller than it is wide, and leaning.
                planes.Add((new Bone3((float)Math.Cos(turn) * flat, (float)Math.Sin(turn) * flat, up), 0.82f + 0.22f * PixelNoise.Value(i, kind, 11), i));
            }
            const float half = StoneWide / 2f;
            for (int y = 0; y < StoneHigh; y++)
                for (int x = 0; x < StoneWide; x++)
                {
                    float sx = (x + 0.5f - half) / 27f, sy = (y - 24) / 32f - 0.12f * (kind % 2 == 0 ? 1 : -1) * sx;
                    // Looked down on from the south: from (across, up the picture) along the way in.
                    float near = float.MinValue, far = float.MaxValue, second = float.MinValue;
                    int face = -1;
                    bool hit = true;
                    foreach (var (n, d, id) in planes)
                    {
                        // The eye's ray: start (sx, sy up), going north and down.
                        float start = n.X * sx + n.Y * sy * 0.5f + n.Z * sy * 0.86f, go = n.Y * 0.86f - n.Z * 0.5f;
                        float left = d - start;
                        if (Math.Abs(go) < 1e-4f) { if (left < 0) { hit = false; break; } continue; }
                        float at = left / go;
                        if (go < 0) { if (at > near) (second, near, face) = (near, at, id); else if (at > second) second = at; }
                        else far = Math.Min(far, at);
                    }
                    if (!hit || near > far || face < 0) continue;
                    var normal = planes[face].N;
                    float light = 0.5f + 0.42f * (-0.5f * normal.X + 0.74f * normal.Z - 0.35f * normal.Y) + 0.14f * (PixelNoise.Value(x / 2, y / 2, kind) - 0.5f);
                    int step = Math.Clamp((int)(light * 7.2f), 0, 6);
                    // Where two of its faces meet: an edge that catches light, and by some of them the red showing through.
                    float join = near - second;
                    if (join < 0.045f) step = Math.Min(6, step + 1);
                    var ink = StarStone[step];
                    bool split = PixelNoise.Value(face, kind, 23) > 0.62f && join < 0.075f;
                    if (split) ink = Hot[Math.Clamp(2 + (int)(3 * PixelNoise.Value(x / 3, y / 3, 31)), 0, 5)];
                    else if (split || (PixelNoise.Value(face, kind, 23) > 0.62f && join < 0.13f)) ink = Skin[Math.Min(6, step + 1)];
                    // Darker to its foot.
                    if (y < 7 && !split) ink = StarStone[Math.Max(0, step - 2)];
                    image[x, y] = ink;
                }
            for (int y = 0; y < StoneHigh; y++)
                for (int x = 0; x < StoneWide; x++)
                {
                    if (image[x, y].A == 0) continue;
                    if (x == 0 || y == 0 || x == StoneWide - 1 || y == StoneHigh - 1 || image[x - 1, y].A == 0 || image[x + 1, y].A == 0 || image[x, y - 1].A == 0 || image[x, y + 1].A == 0) image[x, y] = Edge;
                }
            return image;
        }
    }
}
