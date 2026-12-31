using System;
using Game.Core;

namespace Game.Client
{
    // What is written over the black hydra's warnings (WorldView.BlackHydra.Marks.cs). The edges stay those of the judged
    // shape; only what lies inside them is drawn here.
    static class HydraMarkArt
    {
        // A green place: it fills from its middle (a fan from its point) with the front everyone's has, strokes of water behind
        // that. A fan has small white chevrons down its middle, going the way out, and a few ripples lying along it; a round
        // place a broken ring about the stump, once the front has gone over it. While another blow comes first (waits) only
        // its edge is told, dotted, and its front, faint.
        public static void Safe(HazardField field, Rgba[] tone, float progress, bool waits, bool still, byte[] buffer)
        {
            int w = field.Width, h = field.Height, filled = (int)(progress * 255);
            if (!waits) GreatMarkArt.Trail(field, tone, progress, GreatStuff.Water, null, buffer);
            bool fan = field.Form == HazardForm.Cone;
            float runs = still ? 0 : (progress * 5 % 1) * Apart, round = (Math.Min(w, h) - 2) * field.Scale * 0.5f;
            for (int y = 0; y < h; y++)
            {
                int row = (h - 1 - y) * w * 4;
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x, at = row + x * 4, depth = field.Depth[i];
                    if (depth == 0) continue;
                    bool leads = Leads(field, i, progress);
                    if (waits)
                    {
                        if (leads) Put(buffer, at, tone[1], 0.3f);
                        else buffer[at + 3] = 0;
                        if (depth <= 2 && ((x + y) / 4 & 1) == 0) Put(buffer, at, tone[depth == 1 ? 1 : 4], 0.8f);
                        continue;
                    }
                    if (depth <= 3 || leads) continue;
                    float wx = (x + 0.5f - field.OriginX) * field.Scale, wy = (field.OriginY - (y + 0.5f)) * field.Scale;
                    if (fan)
                    {
                        float along = wx * field.Cos + wy * field.Sin, across = Math.Abs(-wx * field.Sin + wy * field.Cos);
                        if (along < 34) continue;
                        // The point of each is ahead.
                        float v = along + across - runs;
                        v -= (float)Math.Floor(v / Apart) * Apart;
                        if (across < 6.5f && v < 4)
                        {
                            Put(buffer, at, v < 2.6f ? Rgba.White : tone[4], v < 2.6f ? 0.95f : 0.7f);
                            continue;
                        }
                        if (across < 9 || field.Fill[i] > filled) continue;
                        float side = -wx * field.Sin + wy * field.Cos;
                        int lane = (int)Math.Floor(side / 7), part = (int)Math.Floor((along - runs) / 26);
                        float own = PixelNoise.Value(part, lane, 83), inside = along - runs - part * 26, off = side - lane * 7 - 3.5f - 1.2f * (float)Math.Sin(inside * 0.35f);
                        if (own > 0.8f && inside < 9 + 8 * own && Math.Abs(off) < 0.9f) Put(buffer, at, tone[0], 0.5f);
                    }
                    else if (field.Fill[i] <= filled)
                    {
                        float r = (float)Math.Sqrt(wx * wx + wy * wy) / round, turn = (float)(Math.Atan2(wy, wx) / (2 * Math.PI)) * 6 + 12.25f;
                        turn -= (float)Math.Floor(turn);
                        if (r > 0.66f && r < 0.74f && turn < 0.62f) Put(buffer, at, r > 0.7f ? tone[0] : tone[3], 0.85f);
                    }
                }
            }
        }

        const int Apart = 40;

        // Whether the front of its filling is on that pixel (HazardArt.Warn).
        static bool Leads(HazardField field, int i, float progress)
        {
            int behind = (int)(progress * 255) - field.Fill[i];
            return progress > 0 && behind >= 0 && behind < field.Front;
        }

        // What a mark gives up to others (WorldView.HydraGround.Out). Its front still goes through what lands first, faint.
        public static void LeaveOut(HazardField field, byte[] cut, Rgba[] tone, float progress, byte[] buffer)
        {
            int w = field.Width, h = field.Height;
            for (int y = 0; y < h; y++)
            {
                int row = (h - 1 - y) * w * 4;
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    if (cut[i] == 5 && field.Depth[i] > 2)
                    {
                        float deep = ((x + y) & 3) == 0 ? 0.55f : 0.36f;
                        if (buffer[row + x * 4 + 3] < 255 * deep) Put(buffer, row + x * 4, tone[2], deep);
                    }
                    else if ((cut[i] == 2 || cut[i] == 4) && field.Depth[i] > 2 && Leads(field, i, progress)) Put(buffer, row + x * 4, tone[1], 0.3f);
                    else if (cut[i] == 1 || (cut[i] == 2 || cut[i] == 4) && field.Depth[i] > 2 || cut[i] == 4 && ((x + y) / 4 & 1) != 0) buffer[row + x * 4 + 3] = 0;
                }
            }
        }

        static void Put(byte[] buffer, int at, Rgba color, float alpha)
        {
            buffer[at] = color.R;
            buffer[at + 1] = color.G;
            buffer[at + 2] = color.B;
            buffer[at + 3] = (byte)(255 * alpha);
        }
    }
}
