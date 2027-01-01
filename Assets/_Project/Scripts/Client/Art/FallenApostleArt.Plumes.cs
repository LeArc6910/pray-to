using System;

namespace Game.Client
{
    // The wings and the head of the new look (FallenApostleArt.Cloth.cs): one arm bent round the wrist under its down,
    // the long feathers parting at their ends, and over them smaller and smaller ones, some of them edged pale and most
    // left in the dark.
    static partial class FallenApostleArt
    {
        static void Pinion(Loom loom, in Rig rig, Wing w, bool right, float stirs, float white)
        {
            var s = loom.Sheet;
            var b = BonesOf(rig, w, right);
            byte part = right ? WingRight : WingLeft, piece = (byte)(right ? 8 : 9);
            bool shape = Is(Trait.Shape), weave = Is(Trait.Weave);
            float side = right ? 1 : -1, front = s.DeepOf(new V3(b.OutHand.R * side, -b.OutHand.F * side, 0));
            bool inner = front > 0.05f;
            // How far it is folded: the feathers of a folded one lie over one another, the last ones crossing behind.
            float fold = shape ? Clamp01((50 - (w.Fan - w.Trail)) / 26) : 0;
            var wrist = b.Wrist;
            // The arm goes round the wrist in a curve that still passes through it.
            var bow = shape ? wrist + (wrist - (b.Root + b.Tip) * 0.5f) * 0.22f : wrist;
            V3 ArmAt(float t)
            {
                if (!shape) return t < 0.5f ? Mix(b.Root, wrist, t * 2) : Mix(wrist, b.Tip, t * 2 - 1);
                float u = 1 - t;
                return b.Root * (u * u) + bow * (2 * u * t) + b.Tip * (t * t);
            }
            float outward = s.XOf(b.Out + b.OutHand) > 0 ? -1 : 1;
            // Which side of a feather shows: the one toward the body when the next one out lies over it.
            float clear = s.DeepOf(b.Out + b.OutHand) > -0.06f ? -outward : outward;
            var flatOut = loom.Facing(Cross(Mix(b.Out, b.OutHand, 0.5f), b.Up) * (inner ? side : -side));
            if (flatOut.Z < 0) flatOut = (-flatOut.X, -flatOut.Y, -flatOut.Z);

            void Row(int count, float from, float to, float shortest, float longest, float half, float near, int row, float power)
            {
                for (int k = 0; k < count; k++)
                {
                    float at = from + (to - from) * k / (count - 1), any = PixelNoise.Value(k * 3 + 1, row * 5 + 2, 41), other = PixelNoise.Value(k * 5 + 2, row * 7 + 1, 57);
                    if (shape && row > 0) at = Clamp01(at + (any - 0.5f) * 0.02f);
                    var across = Mix(b.Out, b.OutHand, Clamp01(at * 2 - 0.5f)).Unit;
                    float grown = at * at * (3 - 2 * at), sway = MathF.Sin(stirs + k * 0.9f) * 1.2f;
                    float turn = w.Trail + (w.Fan - w.Trail) * MathF.Pow(at, power) + sway + w.Sway * (row == 0 ? 0.35f + 0.65f * at : row == 1 ? 0.5f * at : 0.2f * at), length = shortest + (longest - shortest) * grown, bend = 0, wide = half;
                    if (shape)
                    {
                        turn += (other - 0.5f) * (row == 0 ? 2.5f + 2.5f * fold : 3.5f);
                        length *= row == 0 ? 1f + 0.1f * any - 0.13f * (k % 3 == 1 ? 1 : 0) + 0.1f * fold * Rise(0.6f, 0.9f, at) : 0.91f + 0.18f * any;
                        bend = (row == 0 ? 0.035f : 0.06f) * (0.6f + 0.8f * other);
                        // (Where the arm came from: the end of a long one is still on its way after it.)
                        if (row < 2) bend -= w.Sway * (row == 0 ? 0.005f : 0.002f);
                        wide *= 0.92f + 0.18f * other;
                    }
                    else length *= 0.95f + 0.1f * PixelNoise.Value(k, row, 17);
                    length *= w.Long;
                    var root = ArmAt(at);
                    Vane(loom, root, root + InPlane(across, b.Up, turn) * length, wide, bend * outward, clear, near + k * 0.05f, part, piece, row, at, inner, weave, any, other, flatOut, white, fold);
                }
            }
            Row(15, 0.05f, 1, 14, 39, 2.1f, 0, 0, 1.35f);
            Row(9, 0.08f, 0.97f, 11, 22, 2.6f, 1.1f, 1, 1.25f);
            Row(8, 0.13f, 0.93f, 7.5f, 15, 2.6f, 2f, 2, 1.2f);
            Row(7, 0.18f, 0.88f, 4.8f, 9.2f, 2.5f, 2.8f, 3, 1.1f);

            // The arm itself, thick at the wrist and soft with down.
            const int Parts = 9;
            for (int i = 0; i < Parts; i++)
            {
                float t0 = i / (float)Parts, t1 = (i + 1) / (float)Parts;
                loom.Rod(ArmAt(t0), ArmAt(t1), Thick(t0), Thick(t1), Coat.Plume, part, piece, 2.4f, 0.03f);
            }
            float Thick(float t) => shape ? 1.9f + 1.7f * MathF.Exp(-(t - 0.5f) * (t - 0.5f) / 0.05f) - 0.7f * t : t < 0.5f ? 2.2f + t : 2.7f - (t - 0.5f) * 2.2f;
        }

        // One feather, a blade from a to b bent a little to a side: the shaft stands up along it, the side under the next
        // one lies dark, and the end of some of them is edged pale.
        static void Vane(Loom loom, V3 a, V3 b, float half, float bend, float clear, float near, byte part, byte piece, int row, float at, bool inner, bool weave, float any, float other, (float X, float Y, float Z) flat, float white, float fold)
        {
            var (x0, y0, z0) = loom.Sheet.At(a);
            var (x1, y1, z1) = loom.Sheet.At(b);
            float dx = x1 - x0, dy = y1 - y0, len = MathF.Sqrt(dx * dx + dy * dy);
            if (len < 1) return;
            float ux = dx / len, uy = dy / len, belly = bend * len, r = half + 1 + MathF.Abs(belly);
            int top = (int)(MathF.Min(y0, y1) - r), low = (int)(MathF.Max(y0, y1) + r), left = (int)(MathF.Min(x0, x1) - r), right = (int)(MathF.Max(x0, x1) + r);
            float blunt = row == 0 ? 3.4f : 1.9f, layer = row == 0 ? -0.1f : row == 1 ? -0.02f : row == 2 ? 0.05f : 0.08f;
            // How pale its end is edged: strongest among the short feathers inside the wing, none on its dark outer part.
            float pale = !weave ? 0 : row == 0 ? (any > 0.6f ? 0.26f : 0.12f) : (inner ? 0.46f : 0.24f) * (1 - 0.75f * Rise(0.5f, 0.95f, at)) * (0.5f + 0.7f * any) * (row == 3 ? 0.55f : 1) * (1 - 0.3f * fold) + 0.03f;
            for (int y = top; y <= low; y++)
                for (int x = left; x <= right; x++)
                {
                    float px = x + 0.5f - x0, py = y + 0.5f - y0, along = px * ux + py * uy;
                    if (along < -0.5f || along > len) continue;
                    float t = MathF.Max(0, along / len), off = -px * uy + py * ux - belly * 4 * t * (1 - t), rest = len - along;
                    float wide = half * (row == 0 ? 1 - 0.28f * Rise(0.55f, 1, t) : 1);
                    if (rest < half * blunt) wide *= MathF.Sqrt(Clamp01(rest / (half * blunt)));
                    wide += 0.2f;
                    float o = off / wide;
                    if (o < -1 || o > 1) continue;
                    // The side that shows is the one clear of the feather lying over it.
                    float bare = o * clear, tone = layer + (row == 0 ? -0.05f * t : (t - 0.62f) * 0.3f), tilt = 0, gone = t > 0.45f ? white * (t - 0.45f) * 1.3f : 0;
                    if (weave)
                    {
                        tilt = o * 0.55f;
                        if (bare < -0.3f) tone -= 0.14f;
                        tone += (other - 0.5f) * 0.16f;
                        if (row == 0 ? rest < half * 4 && bare > 0.45f : t > 0.4f && bare > (white > 0.05f ? 0.35f : 0.55f) || rest < 1.1f)
                        {
                            tone += pale;
                            // Once the wings begin to pale it is these edges that are white first.
                            if (row > 0 && white > 0.05f) { tone += 0.3f * white; gone = MathF.Max(gone, white * (inner ? 0.9f : 0.5f)); }
                        }
                    }
                    float nx = flat.X - uy * tilt, ny = flat.Y - ux * tilt, nz = MathF.Max(0.15f, flat.Z), n = 1 / MathF.Sqrt(nx * nx + ny * ny + nz * nz);
                    loom.Lay(x, y, z0 + (z1 - z0) * t + near, nx * n, ny * n, nz * n, Coat.Plume, tone, part, piece, gone);
                }
        }

        // The face from the sides that show it, the hair let down over the eyes: g the hair they are behind, which their light
        // comes through when they open, s the skin just under the hair's ends, m a small shut mouth. The rest as in Heads.
        static readonly string[][] Faces =
        {
            new[]
            {
                "....hhh....",
                "..hhhhhhh..",
                ".hhhhhhhhh.",
                "hhhhhhlhhhh",
                "hhhhlhhlhhh",
                "hhhlhhlhhlh",
                "hhlhhlhhlhh",
                "hdlhglhgldl",
                "hdhlhhlsfdl",
                "hhdhsffffhl",
                "hhdffmffdhl",
                "hhldfffdlhl",
                "hhl.qqq.lhl",
                "hhl.....lhl",
                "lhl.....lhl",
                ".l.......l.",
            },
            new[]
            {
                "....hhhh...",
                "..hhhhhhh..",
                ".hhhhhhhhh.",
                ".hhhhhhhlhh",
                "hhhhhhhlhhl",
                "hhhhhhlhhlh",
                "lhhhhlhhlhh",
                "lhhhhlhglhg",
                "lhhhdhlhlsf",
                "lhhhdhsfffd",
                "lhhhldffmf.",
                "lhhhhldfff.",
                "llhhhl.qq..",
                ".lhhhl.....",
                ".llhlh.....",
                "..l.l......",
            },
            new[]
            {
                "...hhhhh...",
                ".hhhhhhhh..",
                "hhhhhhhhhh.",
                "hhhhhhhhhh.",
                "hhhhhhhhlhh",
                "lhhhhhhlhhh",
                "lhhhhhlhhlh",
                "lhhhhhlhlhg",
                "lhhhhhldhls",
                "lhhhhhldhff",
                "lhhhhhhldfm",
                "llhhhhhldff",
                ".lhhhhhlqq.",
                ".lhhhhhl...",
                ".llhlhl....",
                "..l.l.l....",
            },
        };

        // The head: the hair round and lit with the rest of it, the face drawn into it.
        static void Crown(Loom loom, BossView view, V3 at, in Pose p)
        {
            int side = Math.Max(0, Math.Min(4, (int)view - Round(p.Look)));
            var rows = side < Faces.Length ? Faces[side] : Heads[side];
            var s = loom.Sheet;
            var (cx, cy, cz) = s.At(at);
            int left = Round(cx) - 5, top = Round(cy) - 7;
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < 11; x++)
                {
                    char ch = rows[y][x];
                    if (ch == '.') continue;
                    float z = cz + 4.5f - (y > 11 ? 1.5f : 0), nx = (x - 5) / 6.2f, ny = y < 6 ? (6 - y) / 7f : (6 - y) / 16f, nz = MathF.Sqrt(MathF.Max(0.1f, 1 - nx * nx - ny * ny));
                    bool lit = ch == 'g' && p.Eye > 0.3f;
                    if (ch == 'm' || lit) { s.Put(left + x, top + y, z, lit ? new Rgba(196, 120, 255) : new Rgba(170, 128, 164), HeadPart); continue; }
                    bool face = ch == 'f' || ch == 'q' || ch == 's';
                    float tone = ch == 'l' ? -0.24f : ch == 'd' ? -0.5f : ch == 'q' ? -0.36f : ch == 's' ? -0.12f : ch == 'g' ? -0.08f : face ? 0.1f : y > 11 ? -0.08f : 0.04f;
                    loom.Lay(left + x, top + y, z, nx, ny, nz, face ? Coat.Flesh : Coat.Locks, tone, HeadPart, 10);
                }
        }

        static Sheet Woven(BossView view, in Rig rig, in Pose p, float stirs, float shift)
        {
            var s = new Sheet(view) { ShiftX = shift };
            var loom = new Loom(s);
            var (kneeR, kneeL) = KneesUnder(rig, p);
            Foot(loom, kneeR, new V3(p.RightF, p.RightR, p.RightU), true, 0);
            Foot(loom, kneeL, new V3(p.LeftF, p.LeftR, p.LeftU), false, p.Knee);
            Robes(loom, rig, p, stirs);
            Sleeve(loom, rig.Right, rig.Hand, true, ArmRight, stirs);
            Sleeve(loom, rig.Left, rig.Off, false, ArmLeft, stirs);
            Crown(loom, view, rig.Head, p);
            Sword(s, rig, p);
            Pinion(loom, rig, p.Right, true, stirs, p.White);
            Pinion(loom, rig, p.Left, false, stirs, p.White);
            loom.End();
            return s;
        }
    }
}
