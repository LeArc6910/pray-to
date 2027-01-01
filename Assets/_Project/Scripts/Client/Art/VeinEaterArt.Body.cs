using System;
using System.Collections.Generic;

namespace Game.Client
{
    // ---- His body when it moves by itself (rest, walk, turn, a blow felt, stunned, his end, his entrance): heavy, so no part of
    // it goes at the same time as the next. Where the blows lean and squash the whole picture, here the hips go down over feet
    // that stay where they are, the chest goes with them or against them, and the head hangs from the chest with a jaw of its
    // own. The picture is bent, not cut: each pixel is carried by how much of it is hip, chest and head. The blows are drawn
    // as they were (Compose). ----
    static partial class VeinEaterArt
    {
        // What is moved how far (pixels of the picture). Forward is the way he looks; his own right arm and foot are A, the
        // ones nearer the viewer from the side.
        struct Bend
        {
            // The hips down over the feet and back or forward; the chest forward and down; the head forward and down, from
            // the chest; the jaw open.
            public float Squat, Hips, ChestX, ChestY, HeadX, HeadY, Jaw;
            // Across the picture, whichever way he looks: the head, the chest with all above the hips, and the drills hanging.
            public float HeadAside, Aside, DrillsAside;
            // One side down: the right of the picture when over nothing (from the side, his front).
            public float Tip;
            // How much of each drill is held by the floor and not by his shoulder (0 to 1).
            public float PlantA, PlantB;
            // The feet slid out from under him, and how wide his walk is (from the front and behind a step goes up and down
            // the picture).
            public float SlideA, SlideB, Tread;
            // Crumbs of ore falling from his mouth, how far down (0: none).
            public float Crumbs;
        }

        static Bend Lerp(Bend a, Bend b, float u)
        {
            float L(float x, float y) => x + (y - x) * u;
            return new Bend
            {
                Squat = L(a.Squat, b.Squat), Hips = L(a.Hips, b.Hips), ChestX = L(a.ChestX, b.ChestX), ChestY = L(a.ChestY, b.ChestY), HeadX = L(a.HeadX, b.HeadX),
                HeadY = L(a.HeadY, b.HeadY), Jaw = L(a.Jaw, b.Jaw), HeadAside = L(a.HeadAside, b.HeadAside), Aside = L(a.Aside, b.Aside),
                DrillsAside = L(a.DrillsAside, b.DrillsAside), Tip = L(a.Tip, b.Tip), PlantA = L(a.PlantA, b.PlantA), PlantB = L(a.PlantB, b.PlantB),
                SlideA = L(a.SlideA, b.SlideA), SlideB = L(a.SlideB, b.SlideB), Tread = L(a.Tread, b.Tread),
            };
        }

        // A pose of the body's own: the drills as for a blow (V), the rest by its bend.
        static VPose B(float raise = 0, float reach = 0, float spread = 0, float? raiseB = null, float? reachB = null, float squat = 0, float hips = 0,
            float chest = 0, float bow = 0, float head = 0, float nod = 0, float jaw = 0, float headAside = 0, float aside = 0, float drillsAside = 0, float tip = 0,
            float plant = 0, float? plantB = null, float slideA = 0, float slideB = 0, float stepA = 0, float stepB = 0, float liftA = 0, float liftB = 0,
            float tread = 0, float stretch = 0, float sink = 0, float mound = 0, float moundHeight = 0, bool ahead = false)
        {
            var p = V(raise, reach, spread, 0, stretch, stepA, stepB, liftA, liftB, 0, sink, raiseB, reachB, 0, mound, moundHeight, ahead);
            p.Own = true;
            p.Bend = new Bend
            {
                Squat = squat, Hips = hips, ChestX = chest, ChestY = bow, HeadX = head, HeadY = nod, Jaw = jaw, HeadAside = headAside, Aside = aside,
                DrillsAside = drillsAside, Tip = tip, PlantA = plant, PlantB = plantB ?? plant, SlideA = slideA, SlideB = slideB, Tread = tread,
            };
            return p;
        }

        // Where his parts are in each view (pixels of the picture, left, top, right, bottom, inclusive).
        sealed class Build
        {
            public (int X0, int Y0, int X1, int Y1) Head, Jaw, NearFoot, FarFoot, NearArm, FarArm;
            // Each arm: from the shoulder to where the drill begins.
            public (float X, float Y, float WristX, float WristY) Near, Far;
            // What is not in the picture is drawn from its pair, in shade, behind him: seen only when it comes out from there.
            public bool FarFootHidden, FarArmHidden;
            // Forward in the picture, and whether what he spreads goes out to both sides of it.
            public float AheadX, AheadY;
            public bool Flat;
            // The near ones are on the left of the picture (from the front) or on its right.
            public int NearSide;
        }

        static readonly Dictionary<BossView, Build> Builds = new Dictionary<BossView, Build>
        {
            [BossView.Front] = new Build
            {
                Head = (20, 4, 31, 14), Jaw = (23, 15, 31, 17), NearFoot = (4, 32, 15, 38), FarFoot = (21, 32, 31, 38), NearArm = (2, 20, 12, 31), FarArm = (28, 17, 36, 31),
                Near = (11, 17, 7, 22), Far = (28, 16, 31, 21), AheadX = 0.15f, AheadY = 0.45f, Flat = true, NearSide = -1,
            },
            [BossView.FrontSide] = new Build
            {
                Head = (23, 3, 39, 13), Jaw = (29, 14, 39, 16), NearFoot = (9, 34, 18, 38), FarFoot = (21, 31, 28, 34), NearArm = (10, 21, 21, 34), FarArm = (26, 18, 33, 31),
                Near = (16, 15, 16, 23), Far = (26, 16, 28, 21), AheadX = 1, AheadY = 0.15f, NearSide = -1,
            },
            [BossView.Side] = new Build
            {
                Head = (23, 2, 39, 12), Jaw = (29, 13, 38, 15), NearFoot = (11, 34, 21, 38), FarFoot = (11, 34, 21, 38), NearArm = (17, 20, 29, 34), FarArm = (17, 20, 29, 34),
                Near = (21, 19, 24, 23), Far = (21, 17, 24, 22), FarFootHidden = true, FarArmHidden = true, AheadX = 1, NearSide = -1,
            },
            [BossView.BackSide] = new Build
            {
                Head = (17, 1, 29, 9), NearFoot = (18, 34, 27, 38), FarFoot = (18, 34, 27, 38), NearArm = (27, 21, 35, 32), FarArm = (27, 21, 35, 32),
                Near = (26, 17, 31, 23), Far = (26, 17, 31, 23), FarFootHidden = true, FarArmHidden = true, AheadX = 0.9f, AheadY = -0.2f, NearSide = 1,
            },
            [BossView.Back] = new Build
            {
                Head = (10, 1, 22, 8), NearFoot = (24, 33, 32, 38), FarFoot = (6, 32, 14, 38), NearArm = (29, 22, 34, 31), FarArm = (3, 22, 7, 31),
                Near = (31, 17, 32, 22), Far = (7, 17, 5, 22), AheadX = 0, AheadY = -0.35f, Flat = true, NearSide = 1,
            },
        };

        enum Limbs : byte
        {
            Body,
            NearArm,
            FarArm,
            NearFoot,
            FarFoot,
        }

        static readonly Dictionary<BossView, Limbs[,]> LimbMaps = new Dictionary<BossView, Limbs[,]>();

        // The drills as they were found (PartsOf) with the whole of the arm round them, and the feet.
        static Limbs[,] LimbsOf(BossView view)
        {
            if (LimbMaps.TryGetValue(view, out var known)) return known;
            var image = ViewOf(view);
            var found = PartsOf(view);
            var b = Builds[view];
            var limbs = new Limbs[image.Width, image.Height];
            bool In((int X0, int Y0, int X1, int Y1) r, int x, int y) => x >= r.X0 && x <= r.X1 && y >= r.Y0 && y <= r.Y1;
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    if (image[x, y].A == 0) continue;
                    bool drill = found[x, y] == Part.ArmA || found[x, y] == Part.ArmB;
                    if (view == BossView.Side)
                    {
                        // The tips of the drill hang before the foot.
                        if (x >= 17 && drill || In((20, 31, 29, 34), x, y)) limbs[x, y] = Limbs.NearArm;
                    }
                    else if (view == BossView.BackSide)
                    {
                        if (drill || In(b.NearArm, x, y)) limbs[x, y] = Limbs.NearArm;
                    }
                    else if (view == BossView.FrontSide)
                    {
                        if (found[x, y] == Part.ArmA) limbs[x, y] = Limbs.NearArm;
                        else if (drill || In(b.FarArm, x, y) && x >= 25 + (y - 18) / 4) limbs[x, y] = Limbs.FarArm;
                    }
                    else if (In(b.NearArm, x, y) && (drill || x < 4 || x > 30 || b.NearSide < 0 && y > 20 && x < 10)) limbs[x, y] = Limbs.NearArm;
                    else if (In(b.FarArm, x, y) && (drill || x > 28 || x < 6) || view == BossView.Front && x > 34 && y > 30) limbs[x, y] = Limbs.FarArm;
                    if (limbs[x, y] != Limbs.Body) continue;
                    if (In(b.NearFoot, x, y)) limbs[x, y] = Limbs.NearFoot;
                    else if (!b.FarFootHidden && In(b.FarFoot, x, y)) limbs[x, y] = Limbs.FarFoot;
                }
            LimbMaps[view] = limbs;
            return limbs;
        }

        // The picture with the arms and feet taken off: where they were inside him, his own fur from the nearer side.
        static readonly Dictionary<(BossView View, bool Detailed), PixelImage> Trunks = new Dictionary<(BossView View, bool Detailed), PixelImage>();

        static PixelImage TrunkOf(BossView view)
        {
            if (Trunks.TryGetValue((view, Detailed), out var known)) return known;
            var image = ViewOf(view);
            var look = Detailed ? HideOf(view) : image;
            var limbs = LimbsOf(view);
            int w = image.Width, h = image.Height;
            var trunk = new PixelImage(w, h);
            for (int y = 0; y < h; y++)
            {
                bool Body(int x) => image[x, y].A > 0 && limbs[x, y] == Limbs.Body;
                for (int x = 0; x < w; x++)
                {
                    if (image[x, y].A == 0) continue;
                    if (limbs[x, y] == Limbs.Body)
                    {
                        trunk[x, y] = look[x, y];
                        continue;
                    }
                    int left = -1, right = -1;
                    for (int k = x - 1; k >= 0 && left < 0; k--) if (Body(k)) left = k;
                    for (int k = x + 1; k < w && right < 0; k++) if (Body(k)) right = k;
                    if (left >= 0 && right >= 0) trunk[x, y] = look.MirrorInto(x, y, x - left <= right - x ? left : right, Body);
                }
            }
            return Trunks[(view, Detailed)] = trunk;
        }

        static float Eased(float u) => u <= 0 ? 0 : u >= 1 ? 1 : u * u * (3 - 2 * u);

        // How far what is at a place of the picture is carried; head: how much of it is his head.
        static (float X, float Y) Carried(Build b, Bend p, float x, float y, out float head)
        {
            // Over so much of his height that what gives is pressed together and never folded over itself.
            float knees = Math.Max(9, 1.5f * p.Squat + 0.5f), waist = Math.Max(12, 1.5f * p.ChestY + 1);
            float hip = Eased((35 + (knees - 9) / 2 - y) / knees), chest = Eased((28 - y) / waist);
            float ax = Math.Max(0, Math.Max(b.Head.X0 - x, x - b.Head.X1)), ay = Math.Max(0, Math.Max(b.Head.Y0 - y, y - b.Head.Y1));
            // The neck gives more the further the head goes.
            float neck = 5 + 0.5f * (Math.Abs(p.HeadX) + Math.Abs(p.HeadY) + Math.Abs(p.HeadAside));
            head = Eased(1 - (float)Math.Sqrt(ax * ax + ay * ay) / neck);
            float ahead = p.Hips * hip + p.ChestX * chest + p.HeadX * head;
            return (ahead * b.AheadX + p.Aside * hip + p.HeadAside * head, ahead * b.AheadY + p.Squat * hip + p.ChestY * chest + p.HeadY * head + p.Tip * hip * (x - 20) / 16f);
        }

        // His jaw dropped by so much: the lower row of the snout down, further at its tip, and the dark of his mouth between.
        static PixelImage Gaping(PixelImage trunk, Build b, float jaw)
        {
            int open = (int)Math.Round(jaw);
            if (open <= 0 || b.Jaw.X1 == 0) return trunk;
            var image = new PixelImage(trunk.Width, trunk.Height);
            for (int y = 0; y < trunk.Height; y++)
                for (int x = 0; x < trunk.Width; x++) image[x, y] = trunk[x, y];
            for (int x = b.Jaw.X0; x <= b.Jaw.X1; x++)
            {
                int by = Math.Min(open, 1 + (x - b.Jaw.X0) * open / 4);
                for (int y = b.Jaw.Y1; y >= b.Jaw.Y0; y--)
                    if (trunk[x, y].A > 0) image[x, y + by] = trunk[x, y];
                for (int y = b.Jaw.Y0; y < b.Jaw.Y0 + by; y++)
                    if (trunk[x, b.Jaw.Y0].A > 0) image[x, y] = y == b.Jaw.Y0 && (x & 1) == 0 && x > b.Jaw.X0 + 2 ? Tooth : Mouth;
            }
            return image;
        }

        static readonly Rgba Mouth = new Rgba(70, 20, 20);
        static readonly Rgba Tooth = new Rgba(208, 200, 184);

        // How far each arm is from where it hangs, apart from what carries it.
        static ((int X, int Y) Near, (int X, int Y) Far) ArmsOf(Build b, VPose p)
        {
            (int X, int Y) Arm(float raise, float reach, int side)
            {
                float x = reach * b.AheadX + p.Bend.DrillsAside + (b.Flat ? p.Spread * side : 0), y = -raise + reach * b.AheadY;
                return ((int)Math.Round(x), (int)Math.Round(y));
            }
            return (Arm(p.RaiseA, p.ReachA, b.NearSide), Arm(p.RaiseB, p.ReachB, -b.NearSide));
        }

        // What his shoulder carries an arm by.
        static (int X, int Y) Hung(Build b, VPose p, (float X, float Y, float WristX, float WristY) arm, float plant)
        {
            var (x, y) = Carried(b, p.Bend, arm.X, arm.Y, out _);
            return ((int)Math.Round(x * (1 - plant)), (int)Math.Round(y * (1 - plant)));
        }

        static PixelImage Bent(BossView view, VPose p)
        {
            var b = Builds[view];
            var bend = p.Bend;
            var picture = ViewOf(view);
            var look = Detailed ? HideOf(view) : picture;
            var limbs = LimbsOf(view);
            int w = picture.Width, h = picture.Height;
            var canvas = new PixelImage(w + 2 * Margin, h + Headroom);
            var trunk = Gaping(TrunkOf(view), b, bend.Jaw);

            // A foot on the floor, and the shin from it up to the hip he carries over it.
            void Foot(Limbs which, (int X0, int Y0, int X1, int Y1) box, float step, float lift, float slide, int side, float shade)
            {
                const int shin = 5;
                int top = box.Y0 - shin;
                var (hipX, hipY) = Carried(b, bend, (box.X0 + box.X1) / 2f, top, out _);
                float toX = b.Flat ? slide * side : step * b.AheadX + (side == b.NearSide ? -slide : slide);
                float toY = -lift + (!b.Flat ? step * b.AheadY : view == BossView.Front ? (step - bend.Tread) * 0.4f : -(step + bend.Tread) * 0.4f);
                for (int y = top - 8; y <= box.Y1 + 2; y++)
                {
                    float down = Math.Max(0, Math.Min(1, (y - top - hipY) / Math.Max(1, shin + toY - hipY)));
                    int from = y >= box.Y0 + toY ? y - (int)Math.Round(toY) : top + (int)(down * shin), dx = (int)Math.Round(hipX + (toX - hipX) * down);
                    if (y < top + hipY || from < top || from > box.Y1) continue;
                    for (int x = box.X0; x <= box.X1; x++)
                    {
                        // The sole and the claws as they are; over them the fur of his own leg.
                        var c = from >= box.Y0 ? limbs[x, from] == which ? look[x, from] : Rgba.Clear : x > box.X0 && x < box.X1 ? trunk[x, from] : Rgba.Clear;
                        if (c.A > 0) canvas[x + Margin + dx, y + Headroom] = shade < 1 ? c.Scale(shade) : c;
                    }
                }
            }

            void Arm(Limbs which, (float X, float Y, float WristX, float WristY) arm, (int X, int Y) own, float plant, float shade)
            {
                var (hungX, hungY) = Hung(b, p, arm, plant);
                int dx = own.X + hungX, dy = own.Y + hungY;
                var (shoulderX, shoulderY) = Carried(b, bend, arm.X, arm.Y, out _);
                float stretched = Math.Abs(dx - shoulderX) + Math.Abs(dy - shoulderY);
                if (stretched > 0.9f)
                    Forearm(canvas, arm.X + shoulderX + Margin, arm.Y + shoulderY + Headroom, arm.WristX + dx + Margin, arm.WristY + dy + Headroom, shade < 1 ? 2.2f : 2.8f);
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        if (limbs[x, y] == which) canvas[x + Margin + dx, y + Headroom + dy] = shade < 1 ? look[x, y].Scale(shade) : look[x, y];
            }

            var (near, far) = ArmsOf(b, p);
            const float behind = 0.62f;
            bool farStep = Math.Abs(p.StepA - p.StepB) > 0.5f || p.LiftB > 0.5f || bend.SlideB > 0.5f || bend.Squat > 2;
            if (b.FarFootHidden && farStep) Foot(Limbs.NearFoot, b.FarFoot, p.StepB, p.LiftB, bend.SlideB, -b.NearSide, behind);
            if (b.FarArmHidden && (Math.Abs(near.X - far.X) > 1 || Math.Abs(near.Y - far.Y) > 1)) Arm(Limbs.NearArm, b.Far, far, bend.PlantB, behind);

            // The trunk, each place of the canvas asked what has been carried to it: his head before anything it comes over.
            var (headX, headY) = Carried(b, bend, (b.Head.X0 + b.Head.X1) / 2f, (b.Head.Y0 + b.Head.Y1) / 2f, out _);
            bool Comes(int x, int y, bool asHead, bool over)
            {
                float sx = asHead ? x - headX : x, sy = asHead ? y - headY : y, head = 0;
                for (int i = 0; i < 8; i++)
                {
                    var (cx, cy) = Carried(b, bend, sx, sy, out head);
                    (sx, sy) = (x - cx, y - cy);
                }
                var (atX, atY) = Carried(b, bend, sx, sy, out head);
                // Where he is drawn out further than that, the nearest of him rather than a hole.
                if (Math.Abs(sx + atX - x) + Math.Abs(sy + atY - y) > (asHead ? 1 : 5) || asHead && head < 0.5f) return false;
                int fromX = (int)Math.Floor(sx + 0.5f), fromY = (int)Math.Floor(sy + 0.5f);
                var c = trunk[fromX, fromY];
                if (c.A == 0 || over && fromX < w && fromY < h && limbs[fromX, fromY] != Limbs.Body) return false;
                canvas[x + Margin, y + Headroom] = c;
                return true;
            }
            for (int y = -Headroom; y < h; y++)
                for (int x = -Margin; x < w + Margin; x++)
                    if (!Comes(x, y, true, false)) Comes(x, y, false, false);

            if (!b.FarFootHidden) Foot(Limbs.FarFoot, b.FarFoot, p.StepB, p.LiftB, bend.SlideB, -b.NearSide, 1);
            Foot(Limbs.NearFoot, b.NearFoot, p.StepA, p.LiftA, bend.SlideA, b.NearSide, 1);
            if (!b.FarArmHidden) Arm(Limbs.FarArm, b.Far, far, bend.PlantB, 1);
            Arm(Limbs.NearArm, b.Near, near, bend.PlantA, 1);
            // His face before his own arms, from where it is seen.
            if (b.Jaw.X1 > 0)
                for (int y = -Headroom; y < h; y++)
                    for (int x = -Margin; x < w + Margin; x++) Comes(x, y, true, true);
            if (bend.Crumbs > 0 && b.Jaw.X1 > 0)
            {
                int x = (int)Math.Round(headX) + b.Jaw.X1 - 4 + Margin, y = (int)Math.Round(headY + bend.Jaw) + b.Jaw.Y1 + 2 + Headroom, fell = (int)(bend.Crumbs * 14);
                canvas[x, y + fell] = canvas[x + 1, y + fell] = CrumbLight;
                canvas[x + 3, y + fell / 2] = CrumbDark;
            }
            return canvas;
        }

        static readonly Rgba CrumbLight = new Rgba(238, 157, 69);
        static readonly Rgba CrumbDark = new Rgba(207, 100, 41);
    }
}
