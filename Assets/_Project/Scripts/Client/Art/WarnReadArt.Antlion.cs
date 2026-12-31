using System;

namespace Game.Client
{
    // The insides of the antlion's warnings (Docs/EffectReview/antlion.md, WorldView.AntlionReads.cs): what each blow is made
    // of, laid down only where the shared front has already been (WarnReadArt.Trio.cs), so that none tells a time of its own.
    internal static partial class WarnReadArt
    {
        // Sand in the light, sand, its shade, the dark of a hole in it, and the gums its teeth stand in.
        static readonly Rgba SandLit = new Rgba(248, 226, 168, 255), SandMid = new Rgba(214, 170, 104, 255), SandShade = new Rgba(110, 74, 44, 255), SandHole = new Rgba(38, 24, 16, 255), Gum = new Rgba(222, 140, 108, 255);

        static int MarkSand(HazardField field, WarnFill fill, float p, float wx, float wy, float u, float v, float rim, float hole, float farX, float farY, int plain, out Rgba? own)
        {
            own = null;
            float r = (float)Math.Sqrt(wx * wx + wy * wy), px = field.Scale, a = (float)Math.Atan2(wy, wx), full = Math.Max(1, rim);
            switch (fill)
            {
                case WarnFill.Fangs:
                {
                    // Teeth of unlike lengths along both its sides, leaning the way they shut, and the hook each jaw ends in.
                    float open = farX > 0 ? farX : 0.7f, way = (float)Math.Atan2(v, u), d = (open - Math.Abs(way)) * r;
                    int side = way < 0 ? 0 : 1;
                    float tip = (r / full - 0.78f) / 0.2f;
                    if (tip > 0 && tip < 1)
                    {
                        float bent = 34 * tip * tip, thick = 5.5f * (1 - tip) + px * 0.5f, off = Math.Abs(d - bent - 3);
                        if (off < thick) { own = off > thick - px - 0.6f ? SandLit : SandShade; return off > thick - px - 0.6f ? Drawn : Ground; }
                        return plain;
                    }
                    if (tip >= 1 || r < 14) return plain;
                    float n = (float)Math.Floor(r / 24), f = Frac(r / 24), tall = (8 + Cell(n, side, 421) / 22f) * Math.Min(1, r / 70);
                    float high = tall * (f < 0.74f ? f / 0.74f : (1 - f) / 0.26f);
                    if (d > 1 && d < high) { own = d > high - px - 0.8f ? SandLit : SandShade; return d > high - px - 0.8f ? Drawn : Ground; }
                    return plain;
                }
                case WarnFill.Suck:
                {
                    // Furrows that bend in on one another and are one line just short of the middle.
                    float open = farX > 0 ? farX : 0.6f, way = (float)Math.Atan2(v, u), near = r / full;
                    int lanes = Math.Max(5, (int)(open * 6) | 1);
                    if (near < 0.16f)
                    {
                        if (Math.Abs(v) < 1 + px * 0.4f) { own = SandLit; return Drawn; }
                        return plain;
                    }
                    float close = (float)Math.Pow((near - 0.12f) / 0.88f, 0.55f), lane = way / (open * Math.Max(0.06f, close)) * lanes / 2 + lanes / 2f;
                    if (lane < 0 || lane >= lanes) return plain;
                    float n = (float)Math.Floor(lane), off = Math.Abs(lane - n - 0.5f) * 2 * open * close / lanes * r, run = Frac((r + p * 46) / 42 + Cell(n, 1, 423) / 255f);
                    if (off < 0.7f + px * 0.4f + 0.8f * run && run < 0.68f) { own = near < 0.5f || run > 0.5f ? SandLit : SandMid; return near < 0.5f ? Drawn : 6; }
                    if (off < 2.6f + px && run < 0.6f) { own = SandShade; return 5; }
                    return plain;
                }
                case WarnFill.Spurt:
                {
                    // Strands thick and thin, longer and longer out of the middle, that bend off and come apart where they end.
                    float way = (float)Math.Atan2(v, u), near = r / full, end = Math.Clamp((near - 0.66f) / 0.34f, 0, 1);
                    float lane = way * 7 + 0.5f, n = (float)Math.Floor(lane);
                    float bend = (Cell(n, 2, 425) / 255f - 0.5f) * 1.5f * end * end, thick = 0.8f + px * 0.3f + Cell(n, 3, 425) / 90f;
                    float off = Math.Abs(lane - n - 0.5f - bend) * r / 7, run = Frac((r - p * 80) / 62 + n * 0.37f);
                    if (end > 0.45f)
                    {
                        if (Cell(wx / 3, wy / 3, 427) < 26 + 20 * (1 - end)) { own = SandLit; return Drawn; }
                        return plain;
                    }
                    if (off < thick * (0.5f + 0.7f * near) && run > 0.2f) { own = near < 0.25f || run > 0.8f ? SandLit : SandMid; return near < 0.25f || run > 0.8f ? Drawn : 6; }
                    return plain;
                }
                case WarnFill.Strata:
                {
                    // Courses of the slope lying across it, each lit along its top and dark under it, broken here and there.
                    float along = a * r, gap = 25, at = (r + 9 * Swells(along / 36, 21) + 4 * Swells(along / 13, 23)) / gap, n = (float)Math.Floor(at), over = Frac(at) * gap;
                    if (Cell(along / 26 + n * 7, n, 429) < 74) return plain;
                    if (over < 0.9f + px * 0.4f) { own = SandLit; return 6; }
                    if (over > gap - 4 - px) { own = SandShade; return Ground; }
                    return plain;
                }
                case WarnFill.Track:
                {
                    // A length of one path: sand drawn out along it, a dark furrow down its middle and a bank on one side only.
                    float far = (float)Math.Sqrt(farX * farX + farY * farY), dx = far > 0.001f ? farX / far : 1, dy = far > 0.001f ? farY / far : 0;
                    float along = wx * dx + wy * dy, over = -wx * dy + wy * dx + 3 * (float)Math.Sin(along / 13), half = full * 0.17f;
                    if (Math.Abs(over) < half) { own = SandHole; return Math.Abs(over) < half * 0.55f ? Ground : 5; }
                    if (over > half && over < half + 2 + px && Cell(along / 9, 1, 431) > 60) { own = SandLit; return Drawn; }
                    if (over < -half && over > -half - 6 && Cell(along / 5, over / 3, 433) < 60) { own = SandShade; return Ground; }
                    float row = (float)Math.Floor(over / 8);
                    if (Math.Abs(Frac(over / 8) - 0.5f) * 8 < 0.5f + px * 0.35f && Frac(along / 24 + Cell(row, 2, 435) / 255f) < 0.5f) { own = SandMid; return 6; }
                    return plain;
                }
                case WarnFill.Ridge:
                {
                    // A low ridge that stands higher and higher: a lit crest, one side running down in grains, and the dark under it.
                    float foot = -full * 0.3f, wide = full * 0.78f, x = wx / Math.Max(1, wide);
                    if (Math.Abs(x) >= 1) return plain;
                    float top = foot + full * (0.12f + 0.66f * p) * (1 - x * x) * (0.86f + 0.14f * Swells(wx / 7, 27)), dark = foot - full * 0.16f * (float)Math.Sqrt(1 - x * x);
                    if (wy < foot && wy > dark) { own = SandHole; return Ground; }
                    if (wy < foot || wy > top) return plain;
                    if (top - wy < 1.2f + px * 0.5f) { own = SandLit; return Drawn; }
                    if (x > 0.12f + 0.25f * (wy - foot) / full) { own = SandShade; return Cell(wx / 3, wy / 3, 437) < 60 ? Ground : 5; }
                    if (Cell((wx + wy * 0.6f) / 3, wy / 4, 439) < 62) { own = SandMid; return 6; }
                    return plain;
                }
                case WarnFill.Funnel:
                {
                    // One deep funnel: grains drawn out along six arms, the inner end of each gone in its turn, into the dark.
                    float eye = hole > 0 ? hole : full * 0.17f, sense = farX < 0 ? -1 : 1;
                    if (hole <= 0 && r < eye * (0.9f + 0.4f * p)) { own = SandHole; return Ground; }
                    // The edge that closes has ticks to it; the other is only a line.
                    if (hole > 0 && r < hole + 8 && Frac(a * 3.82f) < 0.12f) { own = SandLit; return Drawn; }
                    float turn = a / 6.2832f * sense * 6 + 1.9f * (float)Math.Log(Math.Max(1, r / Math.Max(1, eye))) + p * 1.3f, f = Frac(turn);
                    int arm = ((int)Math.Floor(turn) % 6 + 6) % 6;
                    float from = eye + (full - eye) * 0.36f * Math.Clamp(p * 6 - arm, 0, 1), near = 1 - r / full, thick = 0.09f + 0.06f * near + 0.5f * px / Math.Max(8, r);
                    if (r > from && f < thick && Frac(r / (9 + 9 * (1 - near)) + arm * 0.37f) < 0.62f) { own = near > 0.45f ? SandMid : SandLit; return near > 0.45f ? Drawn : 6; }
                    if (r > from && f > thick && f < thick * 2.2f) { own = SandShade; return near > 0.4f ? Ground : 5; }
                    return plain;
                }
                case WarnFill.Fount:
                {
                    // The floor parting at a slot, and thin stems jumping up out of it; under a big one several that come together.
                    float slot = full * (0.12f + 0.26f * p), tall = 2 + full * 0.09f * p;
                    float bent = wy + 2 * (float)Math.Sin(wx / 4);
                    if (Math.Abs(wx) < slot && Math.Abs(bent) < tall * (1 - wx * wx / (slot * slot))) { own = SandHole; return Ground; }
                    if (Math.Abs(wx) < slot + 3 && Math.Abs(bent) < tall + 2.5f && Cell(wx / 4, wy / 3, 441) < 150) { own = SandLit; return 6; }
                    if (wy < 0) return Cell(wx / 4, wy / 4, 443) < 10 ? SandGrain(out own) : plain;
                    int stems = full > 50 ? 3 : 1;
                    for (int k = 0; k < stems; k++)
                    {
                        float side = stems == 1 ? 0 : k - 1, line = side * full * 0.5f * Math.Max(0, 1 - wy / (full * 0.6f)) + 1.4f * (float)Math.Sin(wy / 5 + k * 2);
                        if (wy < full * 0.74f && Math.Abs(wx - line) < 0.8f + px * 0.35f + (side == 0 ? 0.6f : 0) && Frac((wy - p * 70) / 19 + k * 0.4f) < 0.66f) { own = SandLit; return Drawn; }
                    }
                    if (wy > full * 0.5f && Math.Abs(wx) < full * 0.4f && Cell(wx / 3, wy / 3, 445) < 24) { own = SandLit; return 6; }
                    return plain;
                }
                case WarnFill.Gums:
                {
                    // The roots of the teeth: folds of gum that light one after another, and rows of teeth over a wide one.
                    float d = hole > 0 ? r - hole : full - r, round = hole > 0 ? hole : full;
                    float waves = Math.Max(5, (float)Math.Round(round / 11));
                    if (hole > 0)
                    {
                        float row = (float)Math.Floor((d - 40) / 46), over = Frac((d - 40) / 46) * 46;
                        if (row >= 0 && over < 17)
                        {
                            float each = (float)Math.Round(r / 17), x = Math.Abs(Frac(a / 6.2832f * each + row * 0.5f) - 0.5f) * 2, edge = over / 17;
                            if (x < edge) { own = x > edge - 0.2f || over > 15 ? SandLit : SandShade; return x > edge - 0.2f || over > 15 ? Drawn : Ground; }
                        }
                    }
                    for (int k = 0; k < 3; k++)
                    {
                        float at = (hole > 0 ? 7 + 10 * k : 4 + 6 * k) + 3 * (float)Math.Abs(Math.Sin(a * waves / 2 + k));
                        if (Math.Abs(d - at) > 0.8f + px * 0.45f) continue;
                        own = p > (k + 1) * 0.25f ? Gum : SandShade;
                        return p > (k + 1) * 0.25f ? Drawn : Ground;
                    }
                    // A small one is bitten out by the teeth: splinters of them on the side the wall is.
                    if (hole <= 0 && Math.Abs(farX) + Math.Abs(farY) > 1)
                    {
                        float away = (float)Math.Abs(Math.IEEERemainder(a - Math.Atan2(-farY, -farX), 2 * Math.PI));
                        if (away < 0.9f && r > full * 0.42f && r < full * 0.72f && Math.Abs(Frac(a * 2.4f) - 0.5f) < 0.42f * (r / full - 0.42f) / 0.3f) { own = SandLit; return Drawn; }
                    }
                    return plain;
                }
                case WarnFill.Cliff:
                {
                    // Cliffs of sand curling over and breaking off: a lit lip, its shade under it, and a hook where it breaks.
                    float gap = 33, along = a * Math.Max(r, 20), at = (r + 8 * Swells(along / 40, 31)) / gap, n = (float)Math.Floor(at), over = Frac(at) * gap, piece = along / 30 + n * 0.43f, f = Frac(piece);
                    if (Cell(piece, n, 447) < 70) return plain;
                    float lip = f < 0.24f ? 9 * (1 - f / 0.24f) * (1 - f / 0.24f) : 0;
                    if (Math.Abs(over - 2 - lip) < 0.8f + px * 0.45f) { own = SandLit; return Drawn; }
                    if (over > 3 + lip && over < 9 + lip && f > 0.12f) { own = SandShade; return over < 6 + lip ? Ground : 5; }
                    return plain;
                }
                default:
                {
                    // Cave: the floor going down at one dark point that widens, and the ragged ways it breaks along.
                    float flat = (float)Math.Sqrt(wx * wx + wy * wy * 1.9f), pit = full * (0.1f + 0.24f * p);
                    if (flat < pit) { own = SandHole; return Ground; }
                    if (flat < pit + 1.5f + px * 0.5f) { own = SandLit; return Cell(a * 5, 0, 449) > 80 ? Drawn : 5; }
                    float k = (float)Math.Round(a * 7 / 6.2832f), off = (a - k * 6.2832f / 7) * r - 9 * (Swells(r / 12, 33 + (int)k) - 0.5f), wide = 0.4f + px * 0.4f + 1.6f * (1 - r / full);
                    float to = full * (0.64f + Cell(k, 5, 451) / 900f);
                    if (r < to && Math.Abs(off) < wide) { own = SandHole; return Ground; }
                    if (r < to && off > 0 && off < wide + 1.2f) { own = SandLit; return 5; }
                    return Cell(wx / 3, wy / 3, 453) < 9 ? SandGrain(out own) : plain;
                }
            }
        }

        static int SandGrain(out Rgba? own)
        {
            own = SandMid;
            return 6;
        }

        // Where the blow has its weight, and which of it comes first.
        static void StrikeSand(WarnFill fill, float wx, float wy, float u, float v, float rim, float hole, float farX, float farY, out float arrives, out float weight)
        {
            float r = (float)Math.Sqrt(wx * wx + wy * wy), out_ = Math.Clamp(r / Math.Max(1, rim), 0, 1), in_ = 1 - out_;
            switch (fill)
            {
                case WarnFill.Fangs:
                {
                    // From both its sides to the line they meet on.
                    float side = Math.Min(1, (float)Math.Abs(Math.Atan2(v, u)) / Math.Max(0.1f, farX > 0 ? farX : 0.7f));
                    arrives = 1 - side;
                    weight = 0.12f + 0.55f * (1 - side) * (1 - side);
                    return;
                }
                case WarnFill.Suck:
                    arrives = in_;
                    weight = 0.1f + 0.6f * in_ * in_ * in_;
                    return;
                case WarnFill.Spurt:
                    arrives = out_;
                    weight = 0.14f + 0.45f * in_ * in_;
                    return;
                case WarnFill.Strata:
                case WarnFill.Funnel:
                    arrives = in_;
                    weight = 0.14f + 0.2f * in_;
                    return;
                case WarnFill.Track:
                {
                    float far = Math.Max(0.001f, (float)Math.Sqrt(farX * farX + farY * farY)), along = (wx * farX + wy * farY) / far / Math.Max(1, rim);
                    arrives = Math.Clamp(0.5f + 0.5f * along, 0, 1);
                    weight = 0.12f + 0.35f * arrives * arrives;
                    return;
                }
                case WarnFill.Gums:
                    arrives = hole > 0 ? Math.Clamp((rim - r) / Math.Max(1, rim - hole), 0, 1) : in_;
                    weight = 0.12f + 0.36f * arrives * arrives;
                    return;
                case WarnFill.Cliff:
                    arrives = in_;
                    weight = 0.14f + 0.22f * out_;
                    return;
                default:
                    arrives = out_;
                    weight = 0.12f + 0.42f * in_ * in_;
                    return;
            }
        }
    }
}
