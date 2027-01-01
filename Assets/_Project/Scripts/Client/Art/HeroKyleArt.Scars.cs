using System;

namespace Game.Client
{
    // What a stroke of the hero Kyle's leaves on the floor (the external review, Docs/EffectReview/hero_kyle.md): never a line of
    // one width from end to end, but a cut that thins to where it ended and is broken there. Each echo leaves its own boss's ground.
    static partial class HeroKyleArt
    {
        // Plain: his own. Long: the flash's, over the whole field. Cross: deepest where the cuts met. Arrows, Petals, Hammer, Groove,
        // Sand: the echoes'. Evening: the castle's slabs. Shade: the black Kyle's, whose ends go first.
        public enum Scar { Plain, Long, Cross, Arrows, Petals, Hammer, Groove, Sand, Evening, Shade }

        static readonly Rgba ScarSlit = new Rgba(18, 24, 26, 255), ScarBank = new Rgba(44, 66, 44, 255), ScarGrass = new Rgba(142, 184, 102, 255), ScarTip = new Rgba(214, 232, 168, 255),
            ScarPetal = new Rgba(244, 166, 196, 255), ScarPetalDark = new Rgba(186, 96, 136, 255), ScarEmber = new Rgba(255, 150, 58, 255), ScarCoal = new Rgba(196, 66, 34, 255),
            ScarRock = new Rgba(128, 116, 108, 255), ScarRockLit = new Rgba(182, 168, 152, 255), ScarSand = new Rgba(176, 128, 236, 255), ScarSandLit = new Rgba(226, 200, 255, 255),
            ScarGold = new Rgba(255, 222, 140, 255), ScarShaft = new Rgba(120, 84, 52, 255);

        public static void DrawScar(HazardField field, Scar kind, int seed, byte[] buffer, bool flip)
        {
            int w = field.Width, h = field.Height;
            Array.Clear(buffer, 0, w * h * 4);
            float cos = field.Cos, sin = field.Sin, reach = 0;
            for (int y = 0; y < h; y += 2)
                for (int x = 0; x < w; x += 2)
                    if (field.Depth[y * w + x] > 0) reach = Math.Max(reach, (x - field.OriginX) * (x - field.OriginX) + (y - field.OriginY) * (y - field.OriginY));
            reach = (float)Math.Sqrt(reach);
            float facing = (float)Math.Atan2(sin, cos);
            bool stone = kind is Scar.Evening or Scar.Hammer or Scar.Groove;

            switch (field.Form)
            {
                case HazardForm.Band: Band(); break;
                case HazardForm.Cone: Cone(); break;
                case HazardForm.Donut:
                case HazardForm.Gapped: Ring(); break;
                default: Disc(); break;
            }

            void Band()
            {
                switch (kind)
                {
                    case Scar.Arrows:
                        // Shafts left standing where the rank came down, a small fire at some.
                        for (int i = 0; i < 9; i++)
                        {
                            var (x, y) = Along((0.3f + 0.68f * N(i, 1)) * reach, (N(i, 2) - 0.5f) * 30);
                            Shaft(x, y, 5 + (int)(N(i, 3) * 6), i % 3 == 0);
                        }
                        Cut(t => Along(reach * (0.62f + 0.36f * t), 0), reach * 0.36f, t => 1.6f * (1 - t), t => 0.8f, 0.5f, 1);
                        return;
                    case Scar.Hammer:
                        // Widest under the hammer and narrowing outward; the slabs by it broken up.
                        Cut(t => Along(reach * t, Crook(t, 1, 5)), reach, t => 4.5f * (1 - t) + 0.4f, t => t < 0.75f ? 0.9f : 0.6f, 0.9f, 1);
                        for (int i = 0; i < 4; i++) { var (x, y) = Along(8 + 11 * i, (i % 2 == 0 ? 1 : -1) * (7 - i)); Slab(x, y, 6 - i, 3, i); }
                        return;
                    case Scar.Groove:
                    {
                        // Two sides of a groove with embers in it, splitting in three at its end.
                        for (int side = -1; side <= 1; side += 2)
                            Cut(t => Along(reach * 0.76f * t, side * (2.5f + 1.5f * (float)Math.Sin(t * 9)) + Crook(t, 2, 3)), reach * 0.76f, t => 2.2f * (1 - 0.4f * t), t => 0.9f, 1.2f, side + 3);
                        for (int arm = -1; arm <= 1; arm++)
                            Cut(t => Along(reach * (0.74f + 0.25f * t), arm * 17 * t), reach * 0.26f, t => 2.2f * (1 - t), t => 0.85f, 0.7f, arm + 6);
                        for (int i = 0; i < 16; i++) { var (x, y) = Along(reach * 0.95f * N(i, 7), (N(i, 8) - 0.5f) * 4 + Crook(N(i, 7), 2, 3)); Spot(x, y, i % 3 == 0 ? ScarEmber : ScarCoal, 0.95f, 2); }
                        return;
                    }
                    case Scar.Sand:
                        Grains(i => Along(reach * N(i, 11), (N(i, 12) - 0.5f) * (4 + 12 * N(i, 13))), (int)(reach / 2.2f));
                        return;
                    case Scar.Petals:
                        Cut(t => Along(reach * t, 0), reach, t => 1.1f * Ends(t, 0.2f), t => 0.9f, 0.6f, 1);
                        for (int i = 0; i < 12; i++) { var (x, y) = Along(reach * N(i, 14), (N(i, 15) - 0.5f) * 22); CutPetal(x, y, i); }
                        return;
                    case Scar.Cross:
                        // Deepest about the middle, where the others crossed it; its ends scattered.
                        Cut(t => Along(reach * t, 0), reach, t => 3.2f * Ends(t, 0.5f), t => 0.95f, 0.45f, 1, Grassy);
                        return;
                    case Scar.Long:
                        Cut(t => Along(reach * t, 0), reach, t => 2.6f * (1 - 0.7f * t), t => 0.95f, 0.95f, 1, Grassy);
                        // A hair of gold left in it.
                        for (int i = 0; i < reach; i++) if (N(i / 9, 16) > 0.35f) { var (x, y) = Along(i, 0); Spot(x, y, ScarGold, 0.9f, 1); }
                        return;
                    case Scar.Evening:
                        Cut(t => Along(reach * t, 0), reach, t => 2.8f * (1 - 0.8f * t), t => 0.95f, 0.8f, 1);
                        for (int i = 0; i < 7; i++) { var (x, y) = Along(reach * (0.06f + 0.12f * i), (i % 2 == 0 ? 1 : -1) * 6); Slab(x, y, 7 - i * 0.6f, 4, i); }
                        return;
                    case Scar.Shade:
                        // Laid thick near its start and faint at its end, so that it draws in as it goes.
                        Cut(t => Along(reach * t, 0), reach, t => 3 * (1 - t) + 0.4f, t => 1 - 0.7f * t, 0.7f, 1, t => t > 0.86f ? 1 : 0);
                        return;
                    default:
                        Cut(t => Along(reach * t, 0), reach, t => 3 * (1 - t) + 0.5f, t => 0.95f, 0.6f, 1, Grassy);
                        return;
                }
            }

            void Cone()
            {
                float half = field.Turn / 2, far = reach * 0.86f;
                (float, float) Bow(float t, float at) => (field.OriginX + (float)Math.Cos(facing + half * (2 * t - 1)) * at, field.OriginY - (float)Math.Sin(facing + half * (2 * t - 1)) * at);
                float sweep = far * field.Turn;
                switch (kind)
                {
                    case Scar.Hammer:
                    {
                        var (px, py) = Along(reach * 0.55f, 0);
                        Print(px, py, 13);
                        for (int i = 0; i < 5; i++)
                        {
                            float turn = facing + half * 0.85f * (i - 2) / 2;
                            Cut(t => (px + (float)Math.Cos(turn) * (14 + reach * 0.4f * t), py - (float)Math.Sin(turn) * (14 + reach * 0.4f * t)), reach * 0.4f, t => 3.5f * (1 - t) + 0.3f, t => 0.9f, 0.8f, i + 1);
                        }
                        return;
                    }
                    case Scar.Groove:
                        for (int i = 0; i < 3; i++)
                        {
                            float from = 0.05f + 0.32f * i;
                            Cut(t => Bow(from + 0.26f * t, far + 4 * (i % 2)), sweep * 0.26f, t => 3.5f * Ends(t, 0.4f), t => 0.9f, 1.2f, i + 1);
                        }
                        for (int i = 0; i < 14; i++) { var (x, y) = Bow(N(i, 21), far + 6 * (N(i, 22) - 0.5f)); Spot(x, y, i % 3 == 0 ? ScarEmber : ScarCoal, 0.9f, 2); }
                        return;
                    case Scar.Sand:
                        Grains(i => Bow(N(i, 23), far * (0.97f + 0.14f * (N(i, 24) - 0.5f))), (int)(sweep / 2.5f));
                        return;
                    case Scar.Arrows:
                        Cut(t => Bow(0.12f + 0.6f * t, far), sweep * 0.6f, t => 2.4f * Ends(t, 0.35f), t => 0.9f, 0.7f, 1);
                        for (int i = 0; i < 10; i++) { var (x, y) = Bow(0.05f + 0.9f * N(i, 25), far * (0.45f + 0.5f * N(i, 26))); if (i % 2 == 0) Shaft(x, y, 5 + i % 4, i % 4 == 0); else Spot(x, y, i % 3 == 0 ? ScarEmber : ScarCoal, 0.9f, 2); }
                        return;
                    case Scar.Petals:
                        Cut(t => Bow(0.06f + 0.84f * t, far), sweep * 0.84f, t => 1.2f * Ends(t, 0.4f), t => 0.9f, 0.7f, 1);
                        for (int i = 0; i < 14; i++) { var (x, y) = Bow(N(i, 27), far * (0.5f + 0.55f * N(i, 28))); CutPetal(x, y, i); }
                        return;
                    default:
                        // One deep line for a little over half the sweep; of the rest only the grass shows, bent the way he cut.
                        Cut(t => Bow(0.08f + 0.58f * t, far), sweep * 0.58f, t => (kind == Scar.Evening || kind == Scar.Long ? 3.4f : 2.8f) * Ends(t, 0.3f), t => kind == Scar.Shade ? 1 - 0.6f * t : 0.95f, kind == Scar.Shade ? 0.5f : 0.75f, 1, kind == Scar.Shade ? t => t > 0.85f || t < 0.1f ? 1 : 0 : (Func<float, float>)Grassy);
                        if (kind == Scar.Evening) { for (int i = 0; i < 4; i++) { var (x, y) = Bow(0.12f + 0.18f * i, far * (i % 2 == 0 ? 0.95f : 1.03f)); Slab(x, y, 7, 4, i); } return; }
                        for (int i = 0; i < sweep / 9; i++)
                        {
                            float t = N(i, 29), at = far * (t > 0.66f ? 0.93f + 0.1f * N(i, 30) : 0.3f + 0.5f * N(i, 30));
                            var (x, y) = Bow(t, at);
                            float turn = facing + half * (2 * t - 1) + (float)Math.PI / 2;
                            Bent(x, y, (float)Math.Cos(turn), -(float)Math.Sin(turn), 3 + (int)(3 * N(i, 31)));
                        }
                        return;
                }
            }

            void Ring()
            {
                float inner = reach;
                for (int y = 0; y < h; y += 2)
                    for (int x = 0; x < w; x += 2)
                        if (field.Depth[y * w + x] > 0) inner = Math.Min(inner, (float)Math.Sqrt((x - field.OriginX) * (x - field.OriginX) + (y - field.OriginY) * (y - field.OriginY)));
                float middle = (inner + reach) / 2, wide = reach - inner;
                (float, float) At(float turn, float r) => (field.OriginX + (float)Math.Cos(turn) * r, field.OriginY - (float)Math.Sin(turn) * r);
                if (kind is Scar.Hammer or Scar.Evening)
                {
                    // The slabs between its two bounds are up; what was in between has dropped.
                    int pieces = Math.Min(30, (int)(middle * 6.28f / 30));
                    for (int i = 0; i < pieces; i++)
                    {
                        float turn = i * 6.283f / pieces + 0.2f * N(i, 32);
                        var (x, y) = At(turn, middle + (N(i, 33) - 0.5f) * wide * 0.7f);
                        Slab(x, y, 7 + 4 * N(i, 34), 4, i);
                        if (i % 2 == 0) Cut(t => At(turn + 0.1f, inner + wide * (0.1f + 0.8f * t)), wide * 0.8f, t => 2.6f * (1 - t), t => 0.85f, 0.8f, i + 1);
                    }
                    return;
                }
                for (int i = 0; i < 3; i++)
                {
                    float from = i * 2.1f + 2 * N(i, 35);
                    Cut(t => At(from + 1.3f * t, middle + wide * 0.15f * (i - 1)), 1.3f * middle, t => 2.6f * Ends(t, 0.3f), t => 0.9f, 0.7f, i + 1, stone ? null : (Func<float, float>)Grassy);
                }
            }

            void Disc()
            {
                float far = reach * 0.86f;
                switch (kind)
                {
                    case Scar.Hammer:
                        Print(field.OriginX, field.OriginY, 15);
                        for (int i = 0; i < 6; i++)
                        {
                            float turn = i * 1.047f + 0.5f * N(i, 41);
                            Cut(t => (field.OriginX + (float)Math.Cos(turn) * (17 + (far - 17) * t), field.OriginY - (float)Math.Sin(turn) * (17 + (far - 17) * t)), far - 17, t => 3 * (1 - t) + 0.2f, t => 0.9f, 0.8f, i + 1);
                        }
                        return;
                    case Scar.Sand:
                        Grains(i => (field.OriginX + (float)Math.Cos(i * 2.4f) * far * (float)Math.Sqrt(N(i, 42)), field.OriginY - (float)Math.Sin(i * 2.4f) * far * (float)Math.Sqrt(N(i, 42))), (int)(far * 1.1f));
                        return;
                }
                // Two that cross, the second of them shorter and lighter.
                float a = 0.55f + 0.5f * (N(1, 43) - 0.5f);
                for (int i = 0; i < 2; i++)
                {
                    float ca = (float)Math.Cos(i == 0 ? a : Math.PI - a), sa = (float)Math.Sin(i == 0 ? a : Math.PI - a), long_ = far * (i == 0 ? 1 : 0.72f), thick = kind == Scar.Petals ? 1.2f : i == 0 ? 3.4f : 2.2f;
                    Cut(t => (field.OriginX + ca * long_ * (2 * t - 1), field.OriginY - sa * long_ * (2 * t - 1)), 2 * long_, t => thick * Ends(t, 0.45f), t => 0.95f, 0.5f, i + 1, stone ? null : (Func<float, float>)Grassy);
                }
                if (kind == Scar.Petals) for (int i = 0; i < 12; i++) CutPetal(field.OriginX + (N(i, 44) - 0.5f) * 1.5f * far, field.OriginY + (N(i, 45) - 0.5f) * 1.3f * far, i);
                if (kind == Scar.Evening) for (int i = 0; i < 5; i++) Slab(field.OriginX + (float)Math.Cos(i * 1.26f) * far * (0.55f + 0.4f * N(i, 46)), field.OriginY - (float)Math.Sin(i * 1.26f) * far * (0.55f + 0.4f * N(i, 46)), 8, 4, i);
                if (kind == Scar.Arrows) for (int i = 0; i < 6; i++) Shaft(field.OriginX + (N(i, 47) - 0.5f) * far, field.OriginY + (N(i, 48) - 0.5f) * far, 6, i % 2 == 0);
            }

            float N(int i, int salt) => PixelNoise.Value(i, salt, seed + 211);
            float Grassy(float t) => 0.6f;
            float Crook(float t, int salt, float most) => most * 2 * (PixelNoise.Value((int)(t * reach / 13), salt, seed + 59) - 0.5f) * Math.Min(1, t * 5);
            // 1 at the place where it is deepest, nothing at either end.
            float Ends(float t, float deepest) => t < deepest ? (float)Math.Sqrt(t / deepest) : (float)Math.Sqrt((1 - t) / (1 - deepest));
            (float X, float Y) Along(float u, float v) => (field.OriginX + cos * u + sin * v, field.OriginY - sin * u + cos * v);

            // One cut: how wide and how strong at each part of its way, whole for a share of it and broken after, grass laid by it.
            void Cut(Func<float, (float X, float Y)> way, float length, Func<float, float> wide, Func<float, float> strong, float whole, int salt, Func<float, float> grass = null)
            {
                int steps = Math.Max(2, (int)length);
                for (int pass = 0; pass < 2; pass++)
                    for (int i = 0; i <= steps; i++)
                    {
                        float t = i / (float)steps, thick = wide(t), alpha = strong(t);
                        if (thick < 0.35f) continue;
                        if (t > whole && PixelNoise.Value(i / 6, salt, seed + 61) < 0.25f + 0.6f * (t - whole) / Math.Max(0.05f, 1 - whole)) continue;
                        var (x, y) = way(t);
                        var (nx, ny) = way(Math.Min(1, (i + 2) / (float)steps));
                        var (bx, by) = way(Math.Max(0, (i - 2) / (float)steps));
                        float dx = nx - bx, dy = ny - by, long_ = Math.Max(0.01f, (float)Math.Sqrt(dx * dx + dy * dy));
                        float ox = -dy / long_, oy = dx / long_;
                        if (pass == 1)
                        {
                            for (float k = -thick / 2; k <= thick / 2; k += 0.7f) Dot(x + ox * k, y + oy * k, ScarSlit, 0.88f * alpha);
                            if (stone && thick > 1.6f) Dot(x - ox * (thick / 2 + 1), y - oy * (thick / 2 + 1), ScarRockLit, 0.6f * alpha);
                            continue;
                        }
                        if (thick > 1.4f) Dot(x + ox * (thick / 2 + 1), y + oy * (thick / 2 + 1), ScarBank, 0.45f * alpha);
                        if (grass == null || i % 4 != 0 || PixelNoise.Value(i, salt, seed + 67) > grass(t)) continue;
                        int side = PixelNoise.Hash(i, salt, seed + 71) % 2 == 0 ? 1 : -1;
                        Bent(x + side * ox * (thick / 2 + 1), y + side * oy * (thick / 2 + 1), dx / long_ * 0.7f + side * ox * 0.7f, dy / long_ * 0.7f + side * oy * 0.7f, 3 + (int)(PixelNoise.Hash(i, salt, seed + 73) % 3));
                    }
            }

            void Bent(float x, float y, float dx, float dy, int tall)
            {
                for (int k = 0; k < tall; k++) Dot(x + dx * k, y + dy * k, k == tall - 1 ? ScarTip : ScarGrass, 0.85f);
            }

            void Spot(float x, float y, Rgba c, float alpha, int size)
            {
                for (int j = 0; j < size; j++) for (int i = 0; i < size; i++) Dot(x + i, y + j, c, alpha);
            }

            void Shaft(float x, float y, int tall, bool lit)
            {
                for (int k = 0; k < tall; k++) Dot(x + k * 0.45f, y - k, ScarShaft, 0.95f);
                for (int k = 0; k < 3; k++) { Dot(x + (tall - k) * 0.45f - 1, y - tall + k, ScarTip, 0.8f); Dot(x + (tall - k) * 0.45f + 1, y - tall + k, ScarTip, 0.8f); }
                Dot(x - 1, y + 1, ScarSlit, 0.8f);
                Dot(x + 1, y + 1, ScarSlit, 0.8f);
                if (lit) { Spot(x - 1, y - 1, ScarEmber, 1, 2); Dot(x, y - 2, ScarGold, 1); Dot(x + 2, y, ScarCoal, 1); }
            }

            void CutPetal(float x, float y, int i)
            {
                // In two halves, a pixel apart.
                int gap = i % 3 == 0 ? 2 : 1;
                for (int k = 0; k < 3; k++) { Dot(x - 2 + k, y - gap - (k == 1 ? 1 : 0), ScarPetal, 0.95f); Dot(x - 1 + k, y + gap, ScarPetalDark, 0.95f); }
                Dot(x - 1, y - gap, ScarPetal, 0.95f);
            }

            void Grains(Func<int, (float X, float Y)> where, int count)
            {
                for (int i = 0; i < count; i++) { var (x, y) = where(i); Spot(x, y, i % 4 == 0 ? ScarSandLit : ScarSand, 0.5f + 0.4f * N(i, 51), i % 3 == 0 ? 2 : 1); }
            }

            void Slab(float x, float y, float wide, float deep, int i)
            {
                float lean = (N(i, 52) - 0.5f) * 0.8f;
                for (int b = (int)-deep; b <= deep; b++)
                    for (int a = (int)-wide; a <= wide; a++)
                    {
                        if (Math.Abs(a) + 0.8f * Math.Abs(b) > wide) continue;
                        float py = y + b + a * lean;
                        Dot(x + a, py, b >= deep - 1 ? ScarSlit : b <= -deep + 1 ? ScarRockLit : ScarRock, 0.92f);
                    }
            }

            // The hammer's square head, pressed in: dark at its upper side and lit at its lower, deeper within.
            void Print(float x, float y, int half)
            {
                for (int b = -half; b <= half; b++)
                    for (int a = -half; a <= half; a++)
                    {
                        int edge = half - Math.Max(Math.Abs(a), Math.Abs(b));
                        var c = edge < 2 ? (b < 0 ? ScarSlit : ScarRockLit) : edge is 5 or 6 ? ScarSlit : ScarRock;
                        Dot(x + a, y + b * 0.8f, c, edge < 2 || edge is 5 or 6 ? 0.9f : 0.45f);
                    }
            }

            void Dot(float fx, float fy, Rgba c, float alpha)
            {
                int x = (int)Math.Floor(fx), y = (int)Math.Floor(fy);
                if (x >= 0 && y >= 0 && x < w && y < h && field.Depth[y * w + x] > 1) HazardArt.Put(buffer, ((flip ? h - 1 - y : y) * w + x) * 4, c, alpha);
            }
        }
    }
}
