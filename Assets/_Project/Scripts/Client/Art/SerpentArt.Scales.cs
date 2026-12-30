using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The tide serpent's skin: the colours of SerpentDetail over the same outline and parts, and the same skin (round,
    // large scales along the back and small ones down the side, the belly in plates, webbed fins) on what is drawn in code:
    // its tail, the joints of its back, the loop of it out of the water and its fin.
    static partial class SerpentArt
    {
        // Off: every pixel as it was drawn before.
        public static bool Detailed = true;

        static readonly Dictionary<BossView, PixelImage> Skins = new Dictionary<BossView, PixelImage>();

        static PixelImage SkinOf(BossView view)
        {
            if (Skins.TryGetValue(view, out var image)) return image;
            image = PixelImage.FromRows(SerpentDetail.Palette, view switch
            {
                BossView.Front => SerpentDetail.FrontRows,
                BossView.FrontSide => SerpentDetail.FrontSideRows,
                BossView.Side => SerpentDetail.SideRows,
                BossView.BackSide => SerpentDetail.BackSideRows,
                _ => SerpentDetail.BackRows,
            });
            Skins[view] = image;
            return image;
        }

        // Dark to light.
        static readonly Rgba[] Teal = { new Rgba(10, 29, 47), new Rgba(12, 44, 64), new Rgba(16, 63, 80), new Rgba(21, 85, 95), new Rgba(27, 107, 110), new Rgba(35, 129, 127), new Rgba(44, 151, 142), new Rgba(55, 173, 157), new Rgba(74, 196, 174), new Rgba(122, 220, 196) };
        static readonly Rgba[] Plates = { new Rgba(44, 42, 43), new Rgba(73, 66, 57), new Rgba(102, 90, 74), new Rgba(131, 116, 94), new Rgba(159, 142, 116), new Rgba(186, 168, 139), new Rgba(208, 191, 160), new Rgba(230, 217, 192) };
        static readonly Rgba[] Webs = { new Rgba(10, 26, 43), new Rgba(15, 48, 70), new Rgba(22, 65, 89), new Rgba(33, 89, 110), new Rgba(50, 116, 127), new Rgba(76, 143, 146) };

        static Rgba Shade(Rgba[] shades, float light) => shades[Math.Max(0, Math.Min(shades.Length - 1, (int)Math.Floor(light * shades.Length)))];

        // Its skin at a place: how far along the body (pixels) and round it from the belly's edge (pixels), how brightly lit
        // (0 to 1), and how long a scale is there.
        static Rgba ScaleAt(float along, float round, float light, float size)
        {
            float high = size * 0.72f;
            int row = (int)Math.Floor(round / high);
            float a = Turned(along + (row & 1) * size * 0.5f, size) / size, b = round / high - row;
            // Each lies over the next: bright where it stands up, dark in the notch behind it.
            float up = 0.10f - 0.24f * a * a - 0.12f * Math.Abs(b - 0.5f);
            if (a < 0.45f && b > 0.4f) up += 0.07f;
            return Shade(Teal, light + up * Math.Min(1, size / 5));
        }

        static Rgba PlateAt(float along, float light, float size) =>
            Shade(Plates, light - (Turned(along, size) < 1.1f ? 0.26f : 0) + 0.05f);

        static float Turned(float v, float round) => (v % round + round) % round;

        // A web between two spines: w across it (0 at the spine ahead, 1 at the one behind), u from its foot to its edge.
        static Rgba WebAt(float w, float u, int phase)
        {
            var c = Shade(Webs, 0.22f + 0.42f * u + 0.30f * (1 - w) * (0.4f + 0.6f * u));
            return phase >= 3 ? c.Mix(Storm, 0.25f + 0.2f * u) : c;
        }

        // The tail's skin: across it from the belly (1) to the back (-1), nx and ny the way across points on the screen.
        static Rgba TailAt(float along, float across, float nx, float ny, float r, float left)
        {
            float up = (float)Math.Sqrt(Math.Max(0, 1 - across * across));
            float light = 0.10f + 0.42f * up - across * (0.24f * nx + 0.30f * ny);
            // The fluke at its end is fin, not flesh.
            if (left < 5) return Turned(across * 1.5f + 0.5f, 1) < 0.22f ? Shade(Webs, 0.98f) : Shade(Webs, 0.12f + light * 0.8f);
            if (across > 0.36f) return PlateAt(along, 0.34f + light * 0.8f, 4);
            return ScaleAt(along, (0.36f - across) * r, light + 0.06f, r > 4 ? 5 : 4);
        }

        // A joint of its back: along and across in pixels from the joint's middle, wx which way it runs on the screen.
        static Rgba BackAt(float along, float across, float wx, float r)
        {
            float side = across / r, high = -wx * side, up = (float)Math.Sqrt(Math.Max(0, 1 - side * side));
            float light = 0.10f + 0.40f * up + 0.38f * high;
            // The pale belly shows only low on the side turned to the viewer, going down into the water.
            if (high < -0.50f)
            {
                var plate = PlateAt(along, 0.98f + (high + 0.5f) * 0.9f, 4);
                return high < -0.80f ? plate.Mix(WaterDark, 0.6f) : plate;
            }
            return ScaleAt(along, across + 60, light, high < -0.1f || r < 8 ? 4 : 6);
        }
    }
}
