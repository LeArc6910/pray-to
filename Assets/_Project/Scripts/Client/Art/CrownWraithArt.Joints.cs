using System;

namespace Game.Client
{
    // The crown wraith bent at its joints: the waist and the shoulders, the neck, the crown on it, the elbows and the
    // wrists, each on its own (Docs/EffectReview/crown_wraith.md, the motion remarks). A pose carries one of these beside
    // what it carried before; all 0, the picture is as it was.
    static partial class CrownWraithArt
    {
        struct Joint
        {
            // The neck (degrees): the face toward the floor ahead (below 0 thrown back), and the head to the side on the screen.
            public float Nod, Tip;
            // The crown on the head: tipped (degrees) and slid (pixels) on the screen, and how far aside of the body it lies fallen.
            public float Tilt, Slide, Rolls;
            // The hands past the elbows (degrees, the way the arm swings or spreads), both alike and the first against the second;
            // the arms let hang (0 to 1), the first held higher than the second, both left behind on the screen (degrees, to its
            // right above 0), and the first hand brought before the chest (0 to 1).
            public float Wrist, Claw, Limp, Uneven, Trail, Heart;
            // The shoulders: the one at the screen's right down (pixels), the near one ahead of the far one (pixels).
            public float Slump, Twist;
            // How much wider the chest and the hem are than at rest (shares), and how much the hem heaps on the floor (0 to 1).
            public float Girth, Hem, Pool;

            public bool Still => Nod == 0 && Tip == 0 && Tilt == 0 && Slide == 0 && Slump == 0 && Twist == 0 && Girth == 0 && Hem == 0;

            public static Joint Lerp(in Joint a, in Joint b, float u)
            {
                float L(float x, float y) => x + (y - x) * u;
                return new Joint
                {
                    Nod = L(a.Nod, b.Nod), Tip = L(a.Tip, b.Tip), Tilt = L(a.Tilt, b.Tilt), Slide = L(a.Slide, b.Slide), Rolls = L(a.Rolls, b.Rolls), Wrist = L(a.Wrist, b.Wrist),
                    Claw = L(a.Claw, b.Claw), Limp = L(a.Limp, b.Limp), Uneven = L(a.Uneven, b.Uneven), Trail = L(a.Trail, b.Trail), Heart = L(a.Heart, b.Heart),
                    Slump = L(a.Slump, b.Slump), Twist = L(a.Twist, b.Twist),
                    Girth = L(a.Girth, b.Girth), Hem = L(a.Hem, b.Hem), Pool = L(a.Pool, b.Pool),
                };
            }
        }

        static Joint J(float nod = 0, float tip = 0, float tilt = 0, float slide = 0, float rolls = 0, float wrist = 0, float claw = 0, float limp = 0, float uneven = 0, float trail = 0,
            float heart = 0, float slump = 0, float twist = 0, float girth = 0, float hem = 0, float pool = 0) =>
            new Joint
            {
                Nod = nod, Tip = tip, Tilt = tilt, Slide = slide, Rolls = rolls, Wrist = wrist, Claw = claw, Limp = limp, Uneven = uneven, Trail = trail, Heart = heart, Slump = slump, Twist = twist, Girth = girth, Hem = hem,
                Pool = pool,
            };

        // A pose with its joints bent.
        static Pose With(Pose p, in Joint bend, float drag = 0, float side = 0, float drift = 0, float flow = 0)
        {
            (p.Bend, p.Drag, p.Side, p.Drift, p.Flow) = (bend, drag, side, drift, flow);
            return p;
        }

        // The neck: the middle of the lowest rows of the head; and the shoulders' height.
        static void FindNeck(ViewData data)
        {
            int low = 0;
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                    if (data.Parts[x, y] == Part.Head) low = Math.Max(low, y);
            float sum = 0;
            int count = 0;
            for (int y = Math.Max(0, low - 3); y <= low; y++)
                for (int x = 0; x < 64; x++)
                    if (data.Parts[x, y] == Part.Head) (sum, count) = (sum + x, count + 1);
            (data.NeckX, data.NeckY) = (count > 0 ? sum / count : data.HeadX, low);
            data.Shoulder = Math.Min(data.Base - 4, Math.Min(data.PivotY[0], data.PivotY[1]));
        }

        // Where a place of the body's picture goes: the chest wider or drawn in, one shoulder down, turned at the waist, and
        // the hem gathered or spread.
        static float Moved(ViewData data, in Joint b, float x, float y, out float my)
        {
            float chest = Smooth(Clamped((data.Base - y) / (data.Base - data.Shoulder))), hem = Smooth(Clamped((y - data.Base) / Math.Max(1, data.Bottom - data.Base)));
            float off = x - data.MiddleX;
            my = y + b.Slump * chest * Math.Max(-1.3f, Math.Min(1.3f, off / 10));
            return data.MiddleX + off * Math.Max(0.3f, 1 + (b.Girth - 0.02f * Math.Abs(b.Twist)) * chest + b.Hem * hem) + b.Twist * chest * (data.Facing ? 0.6f : 0.35f);
        }

        // And which place of the picture is seen at one.
        static (int X, int Y) From(ViewData data, in Joint b, int x, int y)
        {
            float ux = x, uy = y;
            for (int k = 0; k < 4; k++)
            {
                float mx = Moved(data, b, ux, uy, out float my);
                (ux, uy) = (ux + x - mx, uy + y - my);
            }
            return (R(ux), R(uy));
        }

        // The head turns about the neck, which goes where the body takes it; bowed it also sinks ahead between the shoulders.
        static (float X, float Y, float Cos, float Sin, float Flat) NeckOf(ViewData data, in Joint b)
        {
            float x = Moved(data, b, data.NeckX, data.NeckY, out float y);
            float down = b.Nod > 0 ? b.Nod * (data.Facing ? 0.13f : 0.12f) : b.Nod * 0.03f;
            float a = (b.Nod * data.AheadX + b.Tip) * (float)Math.PI / 180;
            return (x + b.Nod * (b.Nod > 0 ? -0.03f : 0.05f) * data.AheadX + 0.25f * b.Slump, y + down + 0.2f * Math.Abs(b.Slump), (float)Math.Cos(a), (float)Math.Sin(a),
                1 - (b.Nod > 0 ? 0.3f : 0.1f) * Math.Abs(data.AheadY) * Math.Min(1, Math.Abs(b.Nod) / 60));
        }

        static float HeadMoved(ViewData data, in Joint b, float x, float y, bool crown, out float my)
        {
            if (crown && (b.Tilt != 0 || b.Slide != 0))
            {
                float t = b.Tilt * (float)Math.PI / 180, ct = (float)Math.Cos(t), st = (float)Math.Sin(t), cx = x - data.HeadX, cy = y - data.CrownBottom;
                (x, y) = (data.HeadX + cx * ct - cy * st + b.Slide, data.CrownBottom + cx * st + cy * ct);
            }
            var (nx, ny, c, s, flat) = NeckOf(data, b);
            float dx = x - data.NeckX, dy = (y - data.NeckY) * flat;
            my = ny + dx * s + dy * c;
            return nx + dx * c - dy * s;
        }

        static (int X, int Y) HeadFrom(ViewData data, in Joint b, int x, int y, bool crown)
        {
            var (nx, ny, c, s, flat) = NeckOf(data, b);
            float dx = x - nx, dy = y - ny;
            float ux = data.NeckX + dx * c + dy * s, uy = data.NeckY + (dy * c - dx * s) / flat;
            if (crown && (b.Tilt != 0 || b.Slide != 0))
            {
                float t = b.Tilt * (float)Math.PI / 180, ct = (float)Math.Cos(t), st = (float)Math.Sin(t), cx = ux - b.Slide - data.HeadX, cy = uy - data.CrownBottom;
                (ux, uy) = (data.HeadX + cx * ct + cy * st, data.CrownBottom + cy * ct - cx * st);
            }
            return (R(ux), R(uy));
        }

        // An arm's shoulder once the body is turned at the waist: the near one ahead, the far one behind it.
        static (float X, float Y) ShoulderAt(ViewData data, in Joint b, int k, (float X, float Y) at) =>
            data.Facing || b.Twist == 0 ? at : (at.X + Math.Min(2, (k == 0 ? 0.45f : -0.8f) * b.Twist * Math.Max(0.5f, data.AheadX)), at.Y);

        // An arm's turn about its shoulder: one held higher than the other, the first brought before the chest (ahead of it from
        // the side, across it from the front), both left behind on the screen, and let hang straight down.
        static float Hangs(ViewData data, BossView view, in Joint b, int k, float angle)
        {
            if (b.Uneven != 0) angle += (k == 0 ? b.Uneven : -b.Uneven) * (data.Facing ? data.Out[k] : 1);
            if (k == 0 && b.Heart != 0) angle += ((data.Facing ? -14 * data.Out[k] : view == BossView.BackSide ? 14 : 40) - angle) * b.Heart;
            angle += b.Trail;
            return angle + (-data.RestAngle[k] + b.Trail - angle) * b.Limp;
        }

        // How far a place on an arm is turned on past the shoulder: nothing down to the elbow, all of it at the hand.
        static float WristOf(ViewData data, BossView view, in Joint b, int k, float far)
        {
            if (data.Reach[k] <= 0) return 0;
            float bent = Smooth(Clamped((far / data.Reach[k] - 0.38f) / 0.4f)), chest = k == 0 ? b.Heart : 0;
            return bent * ((b.Wrist + (k == 0 ? b.Claw : -b.Claw)) * (data.Facing ? data.Out[k] : 1) + chest * (data.Facing ? -62 * data.Out[k] : view == BossView.BackSide ? 8 : 48));
        }

        static float Clamped(float u) => Math.Max(0, Math.Min(1, u));
    }
}
