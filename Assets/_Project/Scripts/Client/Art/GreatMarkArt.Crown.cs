using System;

namespace Game.Client
{
    // What the crown wraith's own beats leave behind the front of a warning's filling, each its own: the scratches of its
    // nails, the two faces of a spear, the way a line is run, flakes off the crown's stones, the hems of a dancing court,
    // rings on water parted by fingers. The front, the edge and the way it fills are everyone's.
    static partial class GreatMarkArt
    {
        static bool IsCrown(GreatStuff stuff) => stuff >= GreatStuff.Nails;

        // How far behind the front its stuff stays, in fronts: all of the filled floor but for the flakes.
        static int TrailOf(GreatStuff stuff) => stuff == GreatStuff.Flakes ? 5 : IsCrown(stuff) ? 999 : 3;

        // In pixels of the world, whatever the picture's own scale.
        static bool CrownLit(HazardField field, int x, int y, float far, GreatStuff stuff, out bool bright)
        {
            float scale = field.Scale, wx = (x + 0.5f - field.OriginX) * scale, wy = (field.OriginY - (y + 0.5f)) * scale;
            float along = wx * field.Cos + wy * field.Sin, across = -wx * field.Sin + wy * field.Cos, thin = Math.Max(1, scale * 0.6f);
            bright = false;
            switch (stuff)
            {
                case GreatStuff.Nails:
                {
                    // Three together, no two as long.
                    float d = (float)Math.Sqrt(wx * wx + wy * wy), turn = (float)Math.Atan2(across, along);
                    int row = (int)Math.Floor(d / 34);
                    float middle = (row + 0.5f) * 34, u = turn * middle + (row & 1) * 19;
                    int hand = (int)Math.Floor(u / 38);
                    if (PixelNoise.Value(hand, row, 731) < 0.3f) return false;
                    float side = u - hand * 38 - 10 - 0.18f * (d - middle);
                    int nail = (int)Math.Floor(side / 7);
                    if (nail < 0 || nail > 2 || side - nail * 7 > 1.1f + thin) return false;
                    float length = 9 + 20 * PixelNoise.Value(hand * 3 + nail, row, 733), start = middle - 14 + 4 * nail;
                    bright = far < 2;
                    return d > start && d < start + length;
                }
                case GreatStuff.Blade:
                {
                    // Both faces drawn in to the one line down the middle.
                    float v = Math.Abs(across), face = along + v * 2.4f;
                    face -= (float)Math.Floor(face / 40) * 40;
                    bright = v < 0.5f + thin * 0.5f || face < thin && far < 3;
                    return bright || face < 1 + thin && v < 7 + 22 * PixelNoise.Value((int)Math.Floor((along + v * 2.4f) / 40), 1, 735);
                }
                case GreatStuff.Steps:
                {
                    // Long torn hems streaming back from the way it is run.
                    int strip = (int)Math.Floor(across / 9);
                    float own = PixelNoise.Value(strip, 2, 737), run = along + 60 * own;
                    int part = (int)Math.Floor(run / 62);
                    float u = run - part * 62, long_ = 24 + 30 * PixelNoise.Value(strip, part, 739), middle = (strip + 0.5f) * 9 + 1.8f * (float)Math.Sin(u * 0.16f + own * 6);
                    bright = far < 1.5f;
                    return u < long_ && Math.Abs(across - middle) < 0.4f + 2 * u / long_;
                }
                case GreatStuff.Flakes:
                {
                    // Off the stones of the crown, eight ways, fewer the further.
                    float d = (float)Math.Sqrt(wx * wx + wy * wy), turn = (float)(Math.Atan2(wy, wx) / Math.PI * 4 + 8), off = Math.Abs(turn - (float)Math.Round(turn));
                    int cx = (int)Math.Floor(wx / 5), cy = (int)Math.Floor(wy / 5);
                    float have = PixelNoise.Value(cx, cy, 741);
                    if (off > 0.26f || have < 0.72f || d < 1) return false;
                    float ix = wx - cx * 5 - 2.5f, iy = wy - cy * 5 - 2.5f;
                    bright = have > 0.9f;
                    return Math.Abs(ix) + Math.Abs(iy) < 1 + thin;
                }
                case GreatStuff.Hem:
                {
                    // Skirts seen from over them: rows of scallops that swing the way the court goes round.
                    float d = (float)Math.Sqrt(wx * wx + wy * wy), turn = (float)Math.Atan2(wy, wx);
                    int row = (int)Math.Floor(d / 30);
                    int folds = 6 + 4 * row;
                    float u = turn / (2 * (float)Math.PI) * folds + d * 0.012f + 100, fold = u - (float)Math.Floor(u), hem = row * 30 + 14 + 11 * (float)Math.Sin(fold * Math.PI);
                    // A field drawn in big points shows them as broken stairs: none there.
                    if (scale > 1.5f) return false;
                    bright = far < 2 && Math.Abs(d - hem) < thin;
                    if (Math.Abs(d - hem) < 0.6f + thin) return true;
                    // The fold that falls to each point.
                    float width = 2 * (float)Math.PI * d / folds;
                    return d < hem && d > hem - 9 && Math.Min(fold, 1 - fold) * width < thin;
                }
                default:
                {
                    // Rings kept to the water's own edge, parted where the fingers are.
                    int i = y * field.Width + x;
                    float inward = field.Depth[i] * scale, turn = (float)(Math.Atan2(wy, wx) * 180 / Math.PI);
                    float d = (float)Math.Sqrt(wx * wx + wy * wy), least = 999;
                    foreach (int finger in Fingers)
                    {
                        float off = Math.Abs(turn - finger) % 360;
                        least = Math.Min(least, Math.Min(off, 360 - off));
                    }
                    if (least * Math.PI / 180 * d < 6) return false;
                    float wave = inward + 2.2f * (float)Math.Sin(turn * Math.PI / 30) - 9;
                    int ring = (int)Math.Floor(wave / 11);
                    bright = far < 1.5f;
                    return ring >= 0 && wave - ring * 11 < 0.6f + thin * 0.7f;
                }
            }
        }

        // The hand's own (CrownTellArt.Hand).
        static readonly int[] Fingers = { -170, 128, 99, 72, 44 };
    }
}
