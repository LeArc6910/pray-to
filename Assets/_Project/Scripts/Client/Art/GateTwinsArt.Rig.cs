using System;

namespace Game.Client
{
    // The joints of the gate twins (the outside review of their motions, Docs/EffectReview/gate_twins.md 모션): a back
    // that bends at the hips, a helm on a neck, legs with knees and heels, an arm with an elbow, and a sword that can
    // stand in the floor and be let go of. Only the poses between their blows use them: with all of it nothing
    // (Joint.Any false) a pose is drawn just as before, so no blow looks otherwise.
    static partial class GateTwinsArt
    {
        // Angles in degrees, lengths in pixels. Fold is the back bent ahead from the hips, Roll the same to the sword's
        // side, Shove the shoulders pushed ahead (below 0 back), Hips the pelvis ahead of the feet; Nod the chin down
        // and Tilt the helm to the sword's side, over and above the back's. Of each leg: the foot ahead and off the
        // floor, its heel up, its knee ahead, and the knee down on the floor (0 to 1). Elbow is how far the elbow lies
        // from the middle of the way from shoulder to hand. Stood is the sword's point in the floor at Spot (from under
        // the body) instead of in the hand, Topple how far it has fallen over from there (0 upright, 1 flat), Loose the
        // hand gone from the hilt to where the pose has it. Pool is the cape lying in a heap. Look is the view the helm
        // is ahead of the body by: 1 further from the eye, -1 nearer.
        public struct Joint
        {
            public float Fold, Roll, Shove, Hips, Nod, Tilt, StepA, LiftA, HeelA, KneeA, DropA, StepB, LiftB, HeelB, KneeB, DropB, ElbowF, ElbowR, ElbowU, Stood, SpotF, SpotR, Topple,
                Loose, Pool;
            public int Look;

            public bool Any => Look != 0 || Fold != 0 || Roll != 0 || Shove != 0 || Hips != 0 || Nod != 0 || Tilt != 0 || StepA != 0 || LiftA != 0 || HeelA != 0 || KneeA != 0 || DropA != 0
                || StepB != 0 || LiftB != 0 || HeelB != 0 || KneeB != 0 || DropB != 0 || ElbowF != 0 || ElbowR != 0 || ElbowU != 0 || Stood != 0 || Loose != 0 || Pool != 0;

            public static Joint Lerp(in Joint a, in Joint b, float u)
            {
                float L(float x, float y) => x + (y - x) * u;
                // Where the sword stands is no way to go: it stands where it is stood.
                bool from = b.Stood <= 0, to = a.Stood <= 0;
                return new Joint
                {
                    Fold = L(a.Fold, b.Fold), Roll = L(a.Roll, b.Roll), Shove = L(a.Shove, b.Shove), Hips = L(a.Hips, b.Hips), Nod = L(a.Nod, b.Nod), Tilt = L(a.Tilt, b.Tilt),
                    StepA = L(a.StepA, b.StepA), LiftA = L(a.LiftA, b.LiftA), HeelA = L(a.HeelA, b.HeelA), KneeA = L(a.KneeA, b.KneeA), DropA = L(a.DropA, b.DropA),
                    StepB = L(a.StepB, b.StepB), LiftB = L(a.LiftB, b.LiftB), HeelB = L(a.HeelB, b.HeelB), KneeB = L(a.KneeB, b.KneeB), DropB = L(a.DropB, b.DropB),
                    ElbowF = L(a.ElbowF, b.ElbowF), ElbowR = L(a.ElbowR, b.ElbowR), ElbowU = L(a.ElbowU, b.ElbowU), Stood = L(a.Stood, b.Stood),
                    SpotF = from ? a.SpotF : to ? b.SpotF : L(a.SpotF, b.SpotF), SpotR = from ? a.SpotR : to ? b.SpotR : L(a.SpotR, b.SpotR),
                    Topple = from ? a.Topple : to ? b.Topple : L(a.Topple, b.Topple), Loose = L(a.Loose, b.Loose), Pool = L(a.Pool, b.Pool), Look = u < 0.5f ? a.Look : b.Look,
                };
            }
        }

        static Pose With(Pose p, float fold = 0, float roll = 0, float shove = 0, float hips = 0, float nod = 0, float tilt = 0, (float F, float R, float U) elbow = default, float pool = 0, int look = 0)
        {
            p.Bones.Fold = fold;
            p.Bones.Roll = roll;
            p.Bones.Shove = shove;
            p.Bones.Hips = hips;
            p.Bones.Nod = nod;
            p.Bones.Tilt = tilt;
            (p.Bones.ElbowF, p.Bones.ElbowR, p.Bones.ElbowU) = elbow;
            p.Bones.Pool = pool;
            p.Bones.Look = look;
            return p;
        }

        // The legs: each its foot ahead, off the floor, heel up, knee ahead, knee down.
        static Pose Legs(Pose p, (float Step, float Lift, float Heel, float Knee, float Drop) a, (float Step, float Lift, float Heel, float Knee, float Drop) b)
        {
            (p.Bones.StepA, p.Bones.LiftA, p.Bones.HeelA, p.Bones.KneeA, p.Bones.DropA) = a;
            (p.Bones.StepB, p.Bones.LiftB, p.Bones.HeelB, p.Bones.KneeB, p.Bones.DropB) = b;
            return p;
        }

        // The sword's point in the floor, so far over, and the hand on it or gone from it.
        static Pose Planted(Pose p, float ahead, float right, float topple, float loose = 0, float stood = 1)
        {
            (p.Bones.Stood, p.Bones.SpotF, p.Bones.SpotR, p.Bones.Topple, p.Bones.Loose) = (stood, ahead, right, topple, loose);
            return p;
        }

        const float DeepSlant = 0.45f, AwaySlant = 0.15f;

        // Where the helm sits on the body and where the legs hang, in the view's picture.
        sealed class Frame
        {
            public float NeckY, LegA, LegB, ToeA, ToeB, HeelA, HeelB;
        }

        static readonly System.Collections.Generic.Dictionary<ViewData, Frame> Frames = new System.Collections.Generic.Dictionary<ViewData, Frame>();

        static Frame FrameOf(ViewData d)
        {
            if (Frames.TryGetValue(d, out var known)) return known;
            var frame = new Frame { NeckY = d.HeadY };
            (float Middle, float Toe, float Heel) Leg(Part part)
            {
                float sum = 0, count = 0, toe = -99, heel = 99;
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        if (d.Parts[x, y] != part) continue;
                        sum += x;
                        count++;
                        if (y < d.Foot - 5) continue;
                        toe = Math.Max(toe, x);
                        heel = Math.Min(heel, x);
                    }
                return count > 0 ? (sum / count, toe, heel) : (d.Middle, d.Middle + 4, d.Middle - 4);
            }
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                    if (d.Parts[x, y] == Part.Head) frame.NeckY = Math.Max(frame.NeckY, y);
            (frame.LegA, frame.ToeA, frame.HeelA) = Leg(Part.LegA);
            (frame.LegB, frame.ToeB, frame.HeelB) = d.AheadX > 0.99f ? (frame.LegA, frame.ToeA, frame.HeelA) : Leg(Part.LegB);
            return Frames[d] = frame;
        }

        // A point so far along (x on the picture, h up) turned by so much ahead and to the sword's side.
        static void Bend(ViewData d, float ahead, float right, ref float x, ref float h)
        {
            double a = ahead * Math.PI / 180, r = right * Math.PI / 180;
            float sa = (float)Math.Sin(a), sr = (float)Math.Sin(r);
            float sx = sa * d.AheadX + sr * d.RightX, deep = sa * d.AheadY + sr * d.RightY;
            sx = Math.Max(-0.98f, Math.Min(0.98f, sx));
            // Bowed straight at the eye it would be a lid with no helm: it is foreshortened only so far, further the lower it lies.
            float most = 0.62f + 0.14f * Clamp01((Math.Abs(ahead) - 60) / 16);
            deep = Math.Max(-0.85f, Math.Min(most, deep));
            float stands = (float)Math.Sqrt(Math.Max(0.04f, 1 - sx * sx - deep * deep)), wide = (float)Math.Sqrt(1 - sx * sx);
            (x, h) = (x * wide + h * sx, h * stands - x * sx - deep * (deep > 0 ? DeepSlant : AwaySlant) * h);
        }

        // Where a pixel goes in a jointed pose. headX, headY: the helm's own picture's middle, when it is not this view's.
        static void MapJointed(ViewData d, in Pose p, int frame, Part part, float x, float y, float headX, float headY, out float cx, out float cy, out float capeShift)
        {
            ref readonly var b = ref p.Bones;
            var its = FrameOf(d);
            float h = d.Foot - y, full = d.Foot - d.Top, hip = d.Foot - d.Hip;
            float legs = Math.Max(0.1f, 1 - 0.5f * p.Kneel), hipUp = hip * legs * (1 + p.Squash) + p.Rise;
            float lean = p.Lean;
            float LeanAt(float w) => lean * 1.6f * (float)Math.Pow(w, 1.3);
            capeShift = 0;
            float dx, up;
            if (part == Part.LegA || part == Part.LegB)
            {
                bool first = part == Part.LegA;
                float s = first ? p.Stride : -p.Stride;
                float step = (first ? b.StepA : b.StepB) + s * 5, lift = (first ? b.LiftA : b.LiftB) + Math.Max(0, s) * (1.2f + Math.Abs(d.AheadY)) * (1 - p.Plant);
                if (d.AheadY < 0) lift *= 1 + 0.6f * d.AheadY;
                float heel = first ? b.HeelA : b.HeelB, knee = first ? b.KneeA : b.KneeB, drop = first ? b.DropA : b.DropB;
                float middle = first ? its.LegA : its.LegB, toe = first ? its.ToeA : its.ToeB, back = first ? its.HeelA : its.HeelB;
                float off = x - middle, ankle = Math.Min(5, hip * 0.25f);
                float ahead;
                if (h <= ankle)
                {
                    // The foot goes as it is, turned up about its toe.
                    float behind = d.AheadX > 0.1f ? Clamp01((toe - x) / Math.Max(1, toe - back)) : 0.5f;
                    dx = off + step * d.AheadX;
                    up = h + lift + heel * behind;
                    ahead = step;
                }
                else
                {
                    float t = (h - ankle) / Math.Max(1, hip - ankle), hipA = b.Hips + LeanAt(hip / full);
                    float ankleUp = ankle + lift + heel * 0.7f, kneeA = (step + hipA) * 0.5f + knee, kneeUp = (ankleUp + hipUp) * 0.5f;
                    kneeUp += (3 - kneeUp) * drop;
                    bool shin = t < 0.5f;
                    float u = shin ? t * 2 : t * 2 - 1;
                    var (fromA, fromUp, toA, toUp) = shin ? (step, ankleUp, kneeA, kneeUp) : (kneeA, kneeUp, hipA, hipUp);
                    float sx = (toA - fromA) * d.AheadX, su = toUp - fromUp, long_ = Math.Max(0.5f, (float)Math.Sqrt(sx * sx + su * su));
                    ahead = fromA + (toA - fromA) * u;
                    dx = off * su / long_ + ahead * d.AheadX;
                    up = fromUp + su * u - off * sx / long_;
                }
                // Away from the eye the foot ahead is higher on the screen already, under a cape: less, or it hangs in the air.
                up -= ahead * d.AheadY * (d.AheadY < 0 ? 0.18f : 0.35f);
                up += p.Lift;
                cx = Width / 2 + (middle - d.Middle) + dx;
            }
            else
            {
                bool helm = part == Part.Head || part == Part.Eye;
                float from = x - d.Middle, over = (h - hip) * (h > hip ? 1 + p.Squash : legs), neckX = d.HeadX - d.Middle, neck = (d.Foot - its.NeckY - hip) * (1 + p.Squash);
                float turnX = 0, turnUp = 0;
                if (helm)
                {
                    (turnX, turnUp) = (x - headX, (headY - y) + (its.NeckY - d.HeadY));
                    Bend(d, b.Fold + b.Nod, b.Roll + b.Tilt, ref turnX, ref turnUp);
                    (from, over) = (neckX, neck);
                }
                float chest = Clamp01(over / Math.Max(1, neck)), w = Clamp01((over + hip) / full);
                // The cape gives way over the hips little by little, or a deep bow would tear it there.
                float bent = part == Part.Cape ? Clamp01((over + 7) / 14) : over > 0 ? 1 : 0;
                if (bent > 0) Bend(d, b.Fold * bent, b.Roll * bent, ref from, ref over);
                dx = from + turnX + (b.Hips + b.Shove * chest) * d.AheadX + LeanAt(helm ? Clamp01(h / full) : w) * d.AheadX;
                up = hipUp + over + turnUp - (b.Hips * 0.35f + b.Shove * chest * DeepSlant) * d.AheadY - p.Lean * w * d.AheadY * DeepSlant + p.Lift;
                if (helm)
                {
                    dx += p.Bow * 0.6f * d.AheadX;
                    up -= p.Bow * (0.5f + 0.5f * Math.Abs(d.AheadY));
                }
                else if (part == Part.Cape)
                {
                    float low = Clamp01((y - d.CapeTop) / (d.CapeBottom - d.CapeTop)), still = 1 - Clamp01(p.Frozen * 2);
                    capeShift = -p.Cape * (float)Math.Pow(low, 1.5) * d.AheadX + still * (float)Math.Sin(frame * 0.9f + y * 0.45f) * low * (0.5f + Math.Abs(p.Cape) * 0.12f);
                    up += p.Cape * 0.25f * low * d.AheadY;
                    if (b.Pool > 0)
                    {
                        // Lying where it came down, wide and in folds.
                        float heap = b.Pool * low * low;
                        dx += heap * ((x - d.Middle) * 0.45f - 7 * d.AheadX);
                        up = up + (Math.Min(up, 1.5f + 3 * PixelNoise.Value((int)x / 3, (int)y / 4, 67)) - up) * heap;
                    }
                    up = Math.Max(up, -1);
                }
                cx = Width / 2 + dx;
            }
            if (p.Shake > 0.3f) cx += ((int)(PixelNoise.Hash(frame, 3, 91) % 3) - 1) * Math.Min(1, Clamp01(h / full) * 3);
            cy = GroundRow - up;
        }

        static readonly float[] Within = { -0.3f, 0.3f };

        // A pixel laid where its bone takes it: in four, so that no turn leaves holes.
        static void Stamp(PixelImage body, ViewData d, ViewData of, bool mirrored, in Pose p, int frame, Part part, int x, int y, Rgba c)
        {
            foreach (float oy in Within)
                foreach (float ox in Within)
                {
                    float at = mirrored ? 2 * of.HeadX - (x + ox) : x + ox;
                    MapJointed(d, p, frame, part, at, y + oy, of.HeadX, of.HeadY, out float cx, out float cy, out float capeShift);
                    int px = Round(cx + capeShift), py = Round(cy), to = px, from = px;
                    if (part == Part.Cape) (from, to) = (Math.Min(px, Round(cx)), Math.Max(px, Round(cx)));
                    for (int xx = from; xx <= to; xx++)
                        if (body.Inside(xx, py)) body[xx, py] = c;
                }
        }

        // The view the helm is drawn from when it looks a view further than the body, and whether mirrored.
        static (BossView, bool) LooksTo(BossView view, int look)
        {
            int at = (view switch { BossView.Front => 0, BossView.FrontSide => 1, BossView.Side => 2, BossView.BackSide => 3, _ => 4 }) + look;
            return at switch
            {
                -1 => (BossView.FrontSide, true),
                0 => (BossView.Front, false),
                1 => (BossView.FrontSide, false),
                2 => (BossView.Side, false),
                3 => (BossView.BackSide, false),
                4 => (BossView.Back, false),
                _ => (BossView.BackSide, true),
            };
        }

        // The sword standing in the floor, or gone over from there.
        static void Stands(ViewData d, in Pose p, ref float hx, ref float hy, ref float tx, ref float ty, ref bool behind)
        {
            ref readonly var b = ref p.Bones;
            float deep = b.SpotF * d.AheadY + b.SpotR * d.RightY;
            float px = Width / 2 + b.SpotF * d.AheadX + b.SpotR * d.RightX, py = GroundRow - 1 + deep * 0.35f;
            double over = b.Topple * Math.PI / 2;
            // It goes over ahead and to its own side.
            float flat = (float)Math.Sin(over), ahead = 0.72f * flat, right = 0.69f * flat, stands = (float)Math.Cos(over);
            float gx = px + (ahead * d.AheadX + right * d.RightX) * SwordLength, gy = py + ((ahead * d.AheadY + right * d.RightY) * 0.4f - stands) * SwordLength;
            gy = Math.Min(gy, GroundRow + 2);
            py = Math.Min(py, GroundRow + 2);
            float u = b.Stood;
            (hx, hy, tx, ty) = (hx + (gx - hx) * u, hy + (gy - hy) * u, tx + (px - tx) * u, ty + (py - ty) * u);
            if (u > 0.5f) behind = deep < -1;
        }

        // Where the hand is that has let go of it.
        static void Palm(ViewData d, in Pose p, int frame, ref float hx, ref float hy)
        {
            if (p.Bones.Loose <= 0) return;
            InHand(d, p, frame, out _, out _, out float ax, out float ay, out _, out _, out _);
            ay = Math.Min(ay, GroundRow);
            (hx, hy) = (hx + (ax - hx) * p.Bones.Loose, hy + (ay - hy) * p.Bones.Loose);
        }

        // The arm in two: shoulder to elbow, elbow to hand.
        static void BentArm(PixelImage layer, ViewData d, in Pose p, float sx, float sy, float hx, float hy, Rgba arm, Rgba armDark, bool plated, bool ember, bool flip, bool shelled)
        {
            ref readonly var b = ref p.Bones;
            float deep = b.ElbowF * d.AheadY + b.ElbowR * d.RightY;
            float ex = (sx + hx) * 0.5f + b.ElbowF * d.AheadX + b.ElbowR * d.RightX, ey = (sy + hy) * 0.5f + deep * 0.5f - b.ElbowU;
            float upper = Long(ex - sx, ey - sy), fore = Long(hx - ex, hy - ey), whole = upper + fore;
            for (int pass = 0; pass < 2; pass++)
                for (int k = 0; k < 2; k++)
                {
                    var (x0, y0, x1, y1, length, before) = k == 0 ? (sx, sy, ex, ey, upper, 0f) : (ex, ey, hx, hy, fore, upper);
                    float ux = (x1 - x0) / length, uy = (y1 - y0) / length, nx = -uy, ny = ux;
                    if (pass == 1) (x0, y0, x1, y1) = (x0 - nx * 0.5f, y0 - ny * 0.5f - 0.5f, x1 - nx * 0.5f, y1 - ny * 0.5f - 0.5f);
                    int thick = pass == 0 ? 4 : 2;
                    float aside = pass == 0 ? 0 : 0.5f;
                    Line(layer, x0, y0, x1, y1, pass == 0 ? armDark : arm, thick, nx, ny);
                    if (plated)
                        LineBy(layer, x0, y0, x1, y1, thick, nx, ny, (at, across) => ArmAt(before + at, whole, Math.Max(-1, Math.Min(1, (across - aside) / 1.8f)), ux, uy, ember, flip, shelled));
                }
        }

        static float Long(float x, float y) => Math.Max(0.01f, (float)Math.Sqrt(x * x + y * y));
    }
}
