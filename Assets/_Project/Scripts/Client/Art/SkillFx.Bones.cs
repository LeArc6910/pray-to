using System;
using System.Collections.Generic;

namespace Game.Client
{
    // Which frame of FxShape.Bone is which.
    static partial class SkillFx
    {
        const int LongBone = 0, Skull = 1, RibRight = 2, RibLeft = 3, BoneHand = 4, LitSkull = 5;
    }

    // The necromancer's bones (FxShape.Bone), drawn in whatever ramp they are asked in (ivory in the dust ramp, a
    // ghost's in the soul ramp).
    static partial class SkillFxArt
    {
        static readonly Rgba SoulEye = Rgba.Hex("#A8F0C8");

        static readonly string[] SkullSmall =
        {
            ".WWWWW.",
            "WWWWWWW",
            "WDDWDDW",
            "WDDWDDW",
            "MWWDWWM",
            ".MWWWM.",
            ".MSMSM.",
        };

        static readonly string[] SkullLarge =
        {
            "..WWWWW..",
            ".WWWWWWW.",
            "WWWWWWWWW",
            "WDDWWWDDW",
            "WDDWWWDDW",
            "MWWWDWWWM",
            ".MWWWWWM.",
            "..MSMSM..",
            "..M.M.M..",
        };

        static readonly string[] HandRows =
        {
            "W.W.W..",
            "W.W.W.W",
            "M.W.W.W",
            "W.M.M.M",
            "MWWWW.W",
            ".WWWWWM",
            ".MWWWM.",
            "..WWM..",
            "..WM...",
            "..WM...",
        };

        static PixelImage Bone(Rgba[] r, int size, int frame)
        {
            var colors = new Dictionary<char, Rgba> { ['W'] = r[3], ['M'] = r[2], ['S'] = r[1], ['D'] = r[0].Scale(0.4f) };
            switch (frame)
            {
                case 1:
                case 5:
                {
                    // A skull seen from the front: size its width (7, 9 or twice 9). Frame 5 has its eyes lit.
                    if (frame == 5) colors['D'] = SoulEye;
                    var skull = PixelImage.FromRows(colors, size < 9 ? SkullSmall : SkullLarge);
                    return size >= 18 ? Doubled(skull) : skull;
                }
                case 2:
                case 3:
                {
                    // A rib standing out of the floor, size its height, its tip curving over to +x (2) or -x (3).
                    int tall = Math.Clamp(size, 4, 24), lean = Math.Max(1, tall / 4);
                    var rib = new PixelImage(lean + 2, tall);
                    for (int y = 0; y < tall; y++)
                    {
                        float k = 1 - y / (float)Math.Max(1, tall - 1);
                        int over = (int)Math.Round(lean * k * k), x = frame == 2 ? over : lean + 1 - over;
                        rib[x, y] = y % 4 == 3 ? r[2] : r[3];
                        if (y > 0) rib[frame == 2 ? x + 1 : x - 1, y] = r[1];
                    }
                    return rib;
                }
                case 4:
                    // A hand of bone reaching up out of the floor.
                    return PixelImage.FromRows(colors, HandRows);
                default:
                {
                    // A long bone along +x, size its length: a shaft lit above, two knuckles at each end.
                    int length = Math.Clamp(size, 5, 20);
                    if (length < 9)
                    {
                        // Short: a shaft one pixel thick, a knuckle above and below each end.
                        var bit = new PixelImage(length, 3);
                        for (int x = 0; x < length; x++) bit[x, 1] = x == 0 || x == length - 1 ? r[2] : r[3];
                        bit[0, 0] = bit[length - 1, 0] = r[3];
                        bit[0, 2] = bit[length - 1, 2] = r[1];
                        return bit;
                    }
                    var bone = new PixelImage(length, 4);
                    for (int x = 1; x < length - 1; x++)
                    {
                        bone[x, 1] = r[3];
                        bone[x, 2] = r[1];
                    }
                    foreach (int x in new[] { 0, 1, length - 2, length - 1 })
                    {
                        bone[x, 0] = r[3];
                        bone[x, 3] = r[1];
                    }
                    return bone;
                }
            }
        }

        static PixelImage Doubled(PixelImage small)
        {
            var image = new PixelImage(small.Width * 2, small.Height * 2);
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++) image[x, y] = small[x / 2, y / 2];
            return image;
        }
    }
}
