using System;

namespace Game.Client
{
    // The insides of the vein eater's warnings (Docs/EffectReview/vein_eater.md, WorldView.VeinReads.cs): furrows, faces of
    // cut stone, timber and seams of ore, laid down only where the shared front has already been (WarnReadArt.Trio.cs), so
    // that none tells a time of its own.
    internal static partial class WarnReadArt
    {
        // Earth in the light, earth, the dark under it; bright iron and its shade; the vein's orange; crystal; ember.
        static readonly Rgba RockLit = new Rgba(232, 214, 180, 255), RockMid = new Rgba(170, 132, 92, 255), RockDark = new Rgba(30, 20, 16, 255), SteelLit = new Rgba(226, 234, 246, 255), SteelMid = new Rgba(150, 164, 184, 255),
            OreOrange = new Rgba(255, 150, 60, 255), CrysLit = new Rgba(170, 255, 236, 255), CrysMid = new Rgba(84, 196, 186, 255), EmberLit = new Rgba(255, 196, 96, 255), EmberMid = new Rgba(232, 92, 40, 255);

        // The light of the ore a furrow of his claw was cut with: far's second number (0 none, then as VeinOre).
        static Rgba OreEdge(float ore) => ore > 2.5f ? EmberLit : ore > 1.5f ? CrysLit : ore > 0.5f ? SteelLit : RockLit;

        static int MarkRock(HazardField field, WarnFill fill, float p, float wx, float wy, float u, float v, float length, float half, float rim, float hole, float farX, float farY, int plain, out Rgba? own)
        {
            own = null;
            float r = (float)Math.Sqrt(wx * wx + wy * wy), px = field.Scale, a = (float)Math.Atan2(wy, wx), full = Math.Max(1, rim);
            float thin = 0.6f + px * 0.4f;
            switch (fill)
            {
                case WarnFill.VeinClaw:
                {
                    // Three furrows side by side out of the claw, longer and longer, new earth along one side of each.
                    float open = farX > 0 ? farX : 0.4f, way = (float)Math.Atan2(v, u), end = full * (0.24f + 0.68f * p);
                    if (r < 9 || r > end) return plain;
                    float lane = way / open * 1.5f + 1.5f, n = (float)Math.Floor(lane);
                    if (lane < 0 || lane >= 3) return plain;
                    float off = (lane - n - 0.5f) * open / 1.5f * r + 1.6f * (float)Math.Sin(r / 17 + n * 2), thick = (1.4f + 2.6f * Math.Min(1, r / 60)) * Math.Min(1, (end - r) / 22 + 0.2f);
                    if (Math.Abs(off) < thick) { own = RockDark; return Ground; }
                    if (off > 0 && off < thick + 1.4f + px * 0.6f && Cell(r / 11, n, 501) > 46) { own = OreEdge(farY); return Drawn; }
                    // Earth torn off aslant between them.
                    if (off < 0 && off > -thick - 6 && Frac((r + off * 1.6f) / 13 + n * 0.3f) < 0.16f) { own = RockMid; return 6; }
                    return plain;
                }
                case WarnFill.VeinRock:
                {
                    // Where the stone comes down: a small cross open in its middle, and the flat cut faces of what is coming.
                    float ax = Math.Abs(wx), ay = Math.Abs(wy), arm = Math.Min(15, full * 0.4f);
                    if ((ax < 0.8f + px * 0.4f && ay > 4 && ay < arm) || (ay < 0.8f + px * 0.4f && ax > 4 && ax < arm)) { own = SteelLit; return Drawn; }
                    float turn = (a / 6.2832f + 0.5f) * 5, n = (float)Math.Floor(turn), f = turn - n;
                    float face = full * (0.62f + Cell(n, 1, 503) / 1400f) * (0.86f + 0.14f * Math.Abs(f - 0.5f) * 2);
                    if (r < arm + 2 || r > face) return plain;
                    if (face - r < 1 + px * 0.6f) { own = n % 2 == 0 ? SteelMid : RockMid; return 6; }
                    if (f * r < 1 + px * 0.5f) { own = RockDark; return Ground; }
                    if (n % 2 == 0 && Cell((wx + wy) / 6, n, 505) < 58) { own = SteelMid; return 5; }
                    return plain;
                }
                case WarnFill.VeinDig:
                {
                    // A length of his tunnel: earth pushed one way along both its banks, short splits behind.
                    float far = (float)Math.Sqrt(farX * farX + farY * farY), dx = far > 0.001f ? farX / far : 1, dy = far > 0.001f ? farY / far : 0;
                    float along = wx * dx + wy * dy, over = -wx * dy + wy * dx, bank = full * 0.56f, side = Math.Abs(over);
                    // Chevrons laid back along either bank.
                    float slant = Frac((along + side * 0.9f - p * 10) / 15);
                    if (side > bank - 6 && side < bank + 6 && slant < 0.3f) { own = slant < 0.14f ? RockLit : RockMid; return slant < 0.14f ? Drawn : 6; }
                    if (side < bank - 7 && along < -full * 0.25f && Frac(along / 13 + 0.06f * (float)Math.Sin(over / 4)) < 0.14f && Cell(along / 13, over / 7, 507) > 90) { own = RockDark; return Ground; }
                    if (side < 2.6f && along > -full * 0.5f && Cell(along / 6, 3, 509) > 70) { own = RockDark; return Ground; }
                    return plain;
                }
                case WarnFill.VeinMouth:
                {
                    // The hole he comes up out of: flat, dark, wider and wider, its lip in the light, six splits out of it.
                    float wide = full * (0.16f + 0.3f * p), oval = (float)Math.Sqrt(wx * wx + wy * wy * 2.6f), rough = 2.4f * Swells(a * 3, 31);
                    if (oval < wide + rough) { own = RockDark; return Ground; }
                    if (oval < wide + rough + 2 + px) { own = wy > 0 ? RockMid : RockLit; return wy > 0 ? 6 : Drawn; }
                    float lane = a / 6.2832f * 6 + 0.13f * (float)Math.Sin(r / 7), n = (float)Math.Floor(lane + 0.5f), off = Math.Abs(lane - n) * 6.2832f / 6 * r;
                    float end = full * (0.36f + 0.52f * p) * (0.75f + Cell(((int)n % 6 + 6) % 6, 1, 511) / 1000f);
                    if (r < end && off < thin + 2.2f * (1 - r / end)) { own = RockDark; return Ground; }
                    if (r < end && off < thin + 3.4f * (1 - r / end) + px && r < end * 0.8f) { own = RockMid; return 5; }
                    return plain;
                }
                case WarnFill.VeinRoot:
                {
                    // The floor opening along the row, and a wedge of rock split upward in the gap with a vein down one face.
                    float far = (float)Math.Sqrt(farX * farX + farY * farY), dx = far > 0.001f ? farX / far : 1, dy = far > 0.001f ? farY / far : 0;
                    float along = wx * dx + wy * dy, over = -wx * dy + wy * dx + 1.8f * (float)Math.Sin(along / 6), tall = full * (0.3f + 0.45f * p), foot = -full * 0.22f;
                    float high = (wy - foot) / Math.Max(1, tall), wide = full * 0.2f * (1 - high);
                    if (high > 0 && high < 1 && Math.Abs(wx) < wide)
                    {
                        // Split in two from half way up.
                        if (high > 0.45f && Math.Abs(wx) < (high - 0.45f) * 5) { own = RockDark; return Ground; }
                        if (Math.Abs(wx + wide * 0.45f) < 0.7f + px * 0.35f && high < 0.8f) { own = OreOrange; return Drawn; }
                        own = wx < 0 ? RockLit : RockDark;
                        return wx < 0 ? 6 : Ground;
                    }
                    float gap = 1.4f + 3.2f * p * (1 - Math.Abs(along) / full * 0.4f);
                    if (Math.Abs(over) < gap) { own = RockDark; return Ground; }
                    if (over > 0 && over < gap + 1 + px * 0.5f && Cell(along / 7, 5, 513) > 60) { own = RockLit; return Drawn; }
                    return plain;
                }
                case WarnFill.VeinStrata:
                {
                    // The layers of the rock through a band, shifted at every fault, and ticks inside both its sides.
                    float inner = half - Math.Abs(v);
                    if (inner > 2 && inner < 8 && Frac(u / 22) < 0.08f + px * 0.03f) { own = RockLit; return Drawn; }
                    float fault = (float)Math.Floor((u + v * 0.55f) / 58), line = Frac((u + v * 0.55f) / 58) * 58;
                    if (line < 1 + px * 0.6f && inner > 5) { own = RockDark; return Ground; }
                    float layer = v + Cell(fault, 1, 515) / 16f + 1.6f * (float)Math.Sin(u / 15), over = Frac(layer / 13) * 13, n = (float)Math.Floor(layer / 13);
                    if (over < thin && Cell(u / 19 + n * 5, n, 517) > 66) { own = Cell(n, fault, 519) < 70 ? CrysMid : RockMid; return 6; }
                    if (over > 10.5f - px && Cell(u / 19 + n * 5, n, 517) > 66) { own = RockDark; return 5; }
                    return plain;
                }
                case WarnFill.VeinFallen:
                {
                    // A slab of the roof, split aslant into panes that sink one after another.
                    float x = (wx * 0.86f + wy * 0.5f) / Math.Max(8, full * 0.52f), y = (wy * 0.86f - wx * 0.5f) / Math.Max(8, full * 0.44f);
                    x += 0.12f * (float)Math.Sin(y * 5);
                    float cx = (float)Math.Floor(x), cy = (float)Math.Floor(y), fx = (x - cx) * full * 0.52f, fy = (y - cy) * full * 0.44f;
                    if (Math.Min(fx, fy) < 1 + px * 0.6f) { own = RockDark; return Ground; }
                    bool sunk = Cell(cx, cy, 521) / 255f < p;
                    if (sunk && fy < 5 + px) { own = RockDark; return 5; }
                    if (!sunk && fy < 2.4f + px && Cell(wx / 5, cy, 523) > 60) { own = RockMid; return 6; }
                    return plain;
                }
                case WarnFill.VeinTimber:
                {
                    // A prop of the mine: its grain along it, and at both ends an iron strap with two nails.
                    float end = Math.Min(u, length - u);
                    if (end > 6 && end < 15)
                    {
                        if (Math.Abs(Math.Abs(v) - half * 0.5f) < 1.6f && Math.Abs(end - 10.5f) < 1.6f) { own = SteelLit; return Drawn; }
                        own = end < 7.4f + px * 0.4f || end > 13.4f - px * 0.4f ? SteelMid : RockDark;
                        return end < 7.4f + px * 0.4f || end > 13.4f - px * 0.4f ? Drawn : Ground;
                    }
                    if (end <= 6) return plain;
                    float knot = (float)Math.Exp(-Math.Pow((Frac(u / 96) - 0.5f) * 96 / 11, 2)), grain = v + (v > 0 ? 1 : -1) * 4 * knot + 1.1f * (float)Math.Sin(u / 21);
                    float n = (float)Math.Floor(grain / 7), over = Frac(grain / 7) * 7;
                    if (over < thin && Cell(u / 27 + n * 3, n, 525) > 56) { own = RockMid; return 6; }
                    if (over > 5.6f - px * 0.5f && Cell(u / 27 + n * 3, n, 525) > 120) { own = RockDark; return 5; }
                    return plain;
                }
                case WarnFill.VeinStorm:
                {
                    // The whole floor splitting outward from the middle, each split into two and again: no hatching.
                    float ring = r < full * 0.3f ? 7 : r < full * 0.62f ? 14 : 28, lane = a / 6.2832f * ring + 0.24f * Swells(r / 26, 33) + 0.1f * (float)Math.Sin(r / 9), off = Math.Abs(Frac(lane) - 0.5f) / ring * 6.2832f * r;
                    float n = (float)Math.Floor(lane), wide = 0.9f + 1.8f * Swells(r / 34 + n * 3, 35);
                    if (off < wide + px * 0.4f) { own = RockDark; return Ground; }
                    if (off < wide + 1.4f + px && Cell(r / 14, n, 527) < 90) { own = RockMid; return 6; }
                    return plain;
                }
                case WarnFill.VeinScrew:
                {
                    // The bedrock parting away from where he came down, wider the farther on, with twigs off it.
                    float far = (float)Math.Sqrt(farX * farX + farY * farY), dx = far > 0.001f ? farX / far : 1, dy = far > 0.001f ? farY / far : 0;
                    float along = wx * dx + wy * dy, over = -wx * dy + wy * dx + 3 * (Swells(along / 9, 37) - 0.5f), run = (along + full) / (2 * full), reach = 0.18f + 0.8f * p;
                    if (run < reach)
                    {
                        float gap = 0.8f + 3.2f * run;
                        if (Math.Abs(over) < gap) { own = RockDark; return Ground; }
                        // The layer that is lifted on one side.
                        if (over > 0 && over < gap + 1.4f + px * 0.6f) { own = RockLit; return Drawn; }
                        if (over > gap + 7 && over < gap + 7.6f + px * 0.6f && Cell(along / 11, 1, 529) > 80) { own = RockMid; return 6; }
                    }
                    float twig = Frac((along + Math.Abs(over) * -0.8f) / 17);
                    if (Math.Abs(over) < full * 0.5f && twig < 0.05f + px * 0.03f && Cell((along - Math.Abs(over) * 0.8f) / 17, over > 0 ? 1 : 0, 531) > 90) { own = RockDark; return Ground; }
                    return plain;
                }
                case WarnFill.VeinIron:
                {
                    // Flat faces cut off iron, each hatched its own way.
                    float big = Math.Max(13, Math.Min(26, full * 0.34f)), row = (float)Math.Floor(wy / big), x = wx / big + 0.5f * (row % 2) + 0.18f * (float)Math.Sin(wy / 5), cx = (float)Math.Floor(x), fx = (x - cx) * big, fy = Frac(wy / big) * big;
                    if (Math.Min(fx, fy) < 0.9f + px * 0.5f) { own = RockDark; return Ground; }
                    int kind = Cell(cx, row, 533) % 3;
                    if (fy > big - 2 - px && kind < 2) { own = SteelLit; return 6; }
                    if (kind == 0 && Frac((fx + fy) / 6) < 0.18f) { own = SteelMid; return 5; }
                    return plain;
                }
                case WarnFill.VeinCrystal:
                {
                    // Faces of crystal in long diamonds, one side in the light.
                    float x = wx / 17, y = wy / 30, s = x + y, d = x - y, fs = Frac(s), fd = Frac(d), n = (float)Math.Floor(s), m = (float)Math.Floor(d);
                    if (Cell(n, m, 535) < 96) return plain;
                    if (Math.Min(fs, fd) < 0.05f + px * 0.03f) { own = CrysLit; return Cell(n, m, 537) < 110 ? Drawn : 6; }
                    if (Math.Abs(fs - fd) < 0.05f) { own = CrysMid; return 6; }
                    if (fs > fd && fs < 0.7f) { own = CrysMid; return 5; }
                    return plain;
                }
                case WarnFill.VeinCoal:
                {
                    // Black lumps, and the splits between them taking fire as it comes.
                    float near = 9, next = 9, x = wx / 17, y = wy / 17, cx = (float)Math.Floor(x), cy = (float)Math.Floor(y);
                    for (int i = -1; i <= 1; i++)
                        for (int j = -1; j <= 1; j++)
                        {
                            float qx = cx + i + 0.2f + 0.6f * Cell(cx + i, cy + j, 539) / 255f - x, qy = cy + j + 0.2f + 0.6f * Cell(cx + i, cy + j, 541) / 255f - y, d = (float)Math.Sqrt(qx * qx + qy * qy);
                            if (d < near) (near, next) = (d, near);
                            else if (d < next) next = d;
                        }
                    float seam = (next - near) * 17;
                    if (seam < 1.1f + px * 0.6f)
                    {
                        // Out from the middle, so that where it starts is told.
                        bool lit = r / full < p * 1.15f && Cell(wx / 9, wy / 9, 543) > 70;
                        own = lit ? r / full < 0.4f ? EmberLit : EmberMid : RockDark;
                        return lit ? 6 : Ground;
                    }
                    if (seam < 3.4f) { own = RockDark; return 5; }
                    return plain;
                }
                case WarnFill.VeinBite:
                {
                    // Two teeth from either side at the end that takes hold of the ore, and nothing back along the way.
                    float back = length - u;
                    if (back > 30) return plain;
                    float tooth = Math.Abs(back - 14) / 8, tip = half * (0.16f + 0.3f * (1 - p));
                    if (tooth < 1 && Math.Abs(v) > tip + (half - tip) * tooth && Math.Abs(v) < half - 1)
                    {
                        own = v > 0 ? RockLit : RockMid;
                        return v > 0 ? Drawn : 6;
                    }
                    return plain;
                }
            }
            return plain;
        }

        // The same places lit when the blow comes: where it has its weight, the rest of it a breath.
        static void StrikeRock(WarnFill fill, float wx, float wy, float u, float v, float length, float half, float rim, float hole, float farX, float farY, out float arrives, out float weight)
        {
            float r = (float)Math.Sqrt(wx * wx + wy * wy), out_ = Math.Clamp(r / Math.Max(1, rim), 0, 1), in_ = 1 - out_;
            switch (fill)
            {
                case WarnFill.VeinClaw:
                {
                    float open = farX > 0 ? farX : 0.4f, lane = (float)Math.Atan2(v, u) / open * 1.5f + 1.5f, off = Math.Abs(lane - (float)Math.Floor(lane) - 0.5f) * 2;
                    arrives = out_;
                    weight = 0.1f + 0.4f * (1 - off);
                    return;
                }
                case WarnFill.VeinDig:
                case WarnFill.VeinRoot:
                case WarnFill.VeinScrew:
                {
                    float far = Math.Max(0.001f, (float)Math.Sqrt(farX * farX + farY * farY)), along = (wx * farX + wy * farY) / far / Math.Max(1, rim), over = Math.Abs(-wx * farY + wy * farX) / far / Math.Max(1, rim);
                    arrives = fill == WarnFill.VeinRoot ? out_ : Math.Clamp(0.5f + 0.5f * along, 0, 1);
                    weight = 0.1f + 0.4f * Math.Max(0, 1 - 2 * over);
                    return;
                }
                case WarnFill.VeinStrata:
                    arrives = Math.Min(1, Math.Abs(v) / Math.Max(1, half));
                    weight = 0.12f + 0.3f * (1 - arrives);
                    return;
                case WarnFill.VeinTimber:
                    arrives = Math.Min(1, Math.Abs(v) / Math.Max(1, half));
                    weight = 0.14f + 0.25f * (1 - arrives);
                    return;
                case WarnFill.VeinStorm:
                    arrives = out_;
                    weight = 0.1f + 0.14f * in_;
                    return;
                case WarnFill.VeinBite:
                    arrives = Math.Clamp((length - u) / 30, 0, 1);
                    weight = 0.2f * (1 - arrives);
                    return;
                default:
                    arrives = out_;
                    weight = 0.12f + 0.42f * in_ * in_;
                    return;
            }
        }
    }
}
