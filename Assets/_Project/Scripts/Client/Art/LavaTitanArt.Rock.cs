using System;

namespace Game.Client
{
    // The titan's rock as one mass: the colours of LavaTitanDetail over the same outline, parts and joints, the seams' light
    // on the stone beside them, cracks that glow in its hands, rock with a grain where an arm has left the body.
    static partial class LavaTitanArt
    {
        // Off: every pixel as it was drawn before.
        public static bool Detailed = true;

        sealed class Skin
        {
            public PixelImage Image;
            public float[,] Hot;
            // How much of the seams' light falls on a pixel of rock, and how far a hollow or a crack it is (0..1).
            float[,] near, crack;
            ViewData data;

            public static Skin Of(BossView view, ViewData data)
            {
                var rows = view switch
                {
                    BossView.Front => LavaTitanDetail.FrontRows,
                    BossView.FrontSide => LavaTitanDetail.FrontSideRows,
                    BossView.Side => LavaTitanDetail.SideRows,
                    BossView.BackSide => LavaTitanDetail.BackSideRows,
                    _ => LavaTitanDetail.BackRows,
                };
                var skin = new Skin { Image = PixelImage.FromRows(LavaTitanDetail.Palette, rows), Hot = new float[64, 64], near = new float[64, 64], crack = new float[64, 64], data = data };
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                        // Its lava is where it always was; a rim cooled to dark red still belongs to it.
                        if (data.Hot[x, y] > 0) skin.Hot[x, y] = Math.Max(0.12f, HotOf(skin.Image[x, y]));
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        if (data.Parts[x, y] == Part.None || data.Hot[x, y] > 0) continue;
                        float sum = 0, round = 0;
                        int count = 0;
                        bool edge = false;
                        for (int oy = -4; oy <= 4; oy++)
                            for (int ox = -4; ox <= 4; ox++)
                            {
                                int sx = x + ox, sy = y + oy, far = ox * ox + oy * oy;
                                if (sx < 0 || sy < 0 || sx >= 64 || sy >= 64 || far > 18) continue;
                                if (far <= 1 && data.Parts[sx, sy] == Part.None) edge = true;
                                if (far <= 5 && data.Parts[sx, sy] != Part.None)
                                {
                                    round += LightOf(skin.Image[sx, sy]);
                                    count++;
                                }
                                float h = skin.Hot[sx, sy];
                                // Rock facing the seam takes more of it: what is lighter than its own surroundings does.
                                if (h > 0) sum += h * h / (1 + far);
                            }
                        float light = LightOf(skin.Image[x, y]);
                        skin.near[x, y] = Math.Min(1, sum * 0.62f) * (0.45f + Math.Min(0.55f, light / 110));
                        // A crack is darker than the rock round it.
                        if (!edge) skin.crack[x, y] = Math.Max(0, Math.Min(1, (round / count - light) / 22 + (light < 30 ? 0.2f : 0)));
                    }
                return skin;
            }

            static float LightOf(Rgba c) => 0.3f * c.R + 0.59f * c.G + 0.11f * c.B;

            static readonly Rgba Glow = new Rgba(214, 70, 22);
            static readonly Rgba Red = new Rgba(120, 34, 18);

            // Rock beside a burning seam; in steps, so that it stays drawn and not blurred.
            public Rgba Lit(Rgba c, int x, int y, float heat, float kindle, float fromCore, float coreReach)
            {
                float k = near[x, y];
                if (k <= 0.05f) return c;
                if (kindle < 1 && fromCore > kindle * coreReach * 1.1f) return c;
                k *= Math.Min(1.3f, 0.25f + heat);
                k = (int)(k * 5 + 0.5f) / 5f;
                return k <= 0 ? c : c.Mix(k > 0.5f ? Glow : Red, Math.Min(0.5f, 0.12f + k * 0.42f));
            }

            // The hands molten: the rock dull red, its cracks open on the fire within, hotter toward the knuckles.
            public Rgba Molten(Rgba c, int x, int y, float hot, float reach, float fist, int frame)
            {
                float m = Math.Min(1, fist * (reach - 0.6f) / 0.32f);
                if (m <= 0) return c;
                float flick = 0.85f + 0.3f * PixelNoise.Value(x / 2, y / 2 + frame / 2, 53);
                if (hot > 0) return c.Mix(FlameTip, Math.Min(0.85f, m * flick));
                float k = crack[x, y] * m * flick;
                if (k > 0.62f) return c.Mix(FlameMid, Math.Min(0.92f, k + 0.1f));
                if (k > 0.3f) return c.Mix(LavaTitanArt.Molten, Math.Min(0.8f, k + 0.12f));
                return c.Mix(Ember, m * 0.42f);
            }

            // The side an arm hid: the rock beside it goes on under it, mirrored about where it ends, deeper in the shade.
            public Rgba Under(int near, int x, int y)
            {
                int from = near + (near - x);
                while (from != near && (from < 0 || from >= 64 || data.Parts[from, y] == Part.None || data.Parts[from, y] == Part.ArmA || data.Parts[from, y] == Part.ArmB || data.Hot[from, y] > 0))
                    from += Math.Sign(near - from);
                float shade = 0.82f - 0.05f * Math.Abs(near - x);
                return data.Hot[from, y] > 0 ? RockShade.Mix(Red, 0.3f / Math.Abs(near - x)) : Image[from, y].Scale(Math.Max(0.5f, shade));
            }

            static readonly Rgba RockShade = new Rgba(34, 27, 29);
        }
    }
}
