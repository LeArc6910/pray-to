using System;

namespace Game.Client
{
    // What can be moved on the dragon. Places are in tiles from the middle of its body (ahead, to its left, up), turns
    // in degrees. A side's own numbers are the left's first; Wing and Foot ones are added in their order.
    enum Joint
    {
        // The trunk: how far from where it stands, how its fore end is raised, how it leans to its left, and its breath.
        Ahead, Aside, Up, Pitch, Roll, Bend, Breath,
        // The head: where its skull is, and which way it looks; how open its jaws are.
        HeadAhead, HeadSide, HeadUp, HeadPitch, HeadYaw, HeadRoll, Jaw,
        // The tail: swung to its left at the root and on toward its tip, lifted, and its tip curled.
        TailRoot, TailOn, TailLift, TailCurl,
        // The four feet, from where each stands: ahead, aside (outward), up. Fore left, fore right, hind left, hind right.
        FootA0, FootS0, FootU0, FootA1, FootS1, FootU1, FootA2, FootS2, FootU2, FootA3, FootS3, FootU3,
        // The wings: raised, swept back, and how far spread. Left, right.
        WingUp0, WingBack0, WingOpen0, WingUp1, WingBack1, WingOpen1,
        Count,
    }

    struct DragonPose
    {
        float[] _at;
        public float this[Joint joint] { get => _at[(int)joint]; set => _at[(int)joint] = value; }

        public DragonPose Copy() => new DragonPose { _at = (float[])_at.Clone() };

        // On its four feet, its neck in its curve, its wings half folded and high: as in its concept.
        public static DragonPose Stand()
        {
            var pose = new DragonPose { _at = new float[(int)Joint.Count] };
            pose[Joint.HeadAhead] = 4.5f;
            pose[Joint.HeadUp] = 5.7f;
            pose[Joint.HeadPitch] = -14;
            pose[Joint.Jaw] = 4;
            pose[Joint.TailOn] = 46;
            pose[Joint.TailCurl] = 40;
            for (int side = 0; side < 2; side++)
            {
                pose[Joint.WingUp0 + side * 3] = 46;
                pose[Joint.WingBack0 + side * 3] = 22;
                pose[Joint.WingOpen0 + side * 3] = 0.9f;
            }
            return pose;
        }

        // Set on someone: its neck up as in its concept, its throat's plates showing and its head out of a sword's reach until
        // a blow brings it down, a little further forward than at rest, its tail out behind.
        static readonly DragonPose Ready = MakeGuard();
        public static DragonPose Guard() => Ready.Copy();

        static DragonPose MakeGuard()
        {
            var pose = Stand();
            pose[Joint.HeadAhead] = 4.4f;
            pose[Joint.HeadUp] = 5.95f;
            pose[Joint.HeadPitch] = -9;
            pose[Joint.Jaw] = 6;
            pose[Joint.TailOn] = 24;
            pose[Joint.TailCurl] = 46;
            for (int side = 0; side < 2; side++)
            {
                pose[Joint.WingUp0 + side * 3] = 40;
                pose[Joint.WingBack0 + side * 3] = 30;
                pose[Joint.WingOpen0 + side * 3] = 0.72f;
            }
            return pose;
        }

        public static void Mix(DragonPose a, DragonPose b, float t, DragonPose into)
        {
            for (int i = 0; i < (int)Joint.Count; i++) into._at[i] = a._at[i] + (b._at[i] - a._at[i]) * t;
        }

        public void Set(DragonPose from) => Array.Copy(from._at, _at, _at.Length);
    }

    static partial class RedDragonArt
    {
        const float Deg = MathF.PI / 180;
        // How much bigger its head is than the rest of it would have it.
        const float Skull = 1.2f;

        // Where its parts have come to in the last body built: the middle of its skull, its open mouth, the tips of its
        // tail and wings, its feet, its breast. The view puts its fire and its dust there.
        public sealed class Joints
        {
            public Bone3 Head, Mouth, Look, Chest, TailTip, Back;
            public readonly Bone3[] Feet = new Bone3[4], WingTip = new Bone3[2], Wrist = new Bone3[2];
        }

        public static readonly Joints Last = new Joints();

        static readonly Bone3[] Stands = { new Bone3(2.75f, 1.55f, 0), new Bone3(2.75f, -1.55f, 0), new Bone3(-2.55f, 1.6f, 0), new Bone3(-2.55f, -1.6f, 0) };
        static readonly Bone3[] Shoulders = { new Bone3(1.7f, 0.95f, 2.45f), new Bone3(1.7f, -0.95f, 2.45f), new Bone3(-2.15f, 0.8f, 2.2f), new Bone3(-2.15f, -0.8f, 2.2f) };

        static Bone3 Turn(Bone3 v, float yaw)
        {
            float c = MathF.Cos(yaw), s = MathF.Sin(yaw);
            return new Bone3(v.X * c - v.Y * s, v.X * s + v.Y * c, v.Z);
        }

        // Its fore end up.
        static Bone3 Tip(Bone3 v, float pitch)
        {
            float c = MathF.Cos(pitch), s = MathF.Sin(pitch);
            return new Bone3(v.X * c - v.Z * s, v.Y, v.X * s + v.Z * c);
        }

        static Bone3 Lean(Bone3 v, float roll)
        {
            float c = MathF.Cos(roll), s = MathF.Sin(roll);
            return new Bone3(v.X, v.Y * c - v.Z * s, v.Y * s + v.Z * c);
        }

        static void Build(Canvas on, DragonPose pose)
        {
            var root = new Bone3(pose[Joint.Ahead], pose[Joint.Aside], pose[Joint.Up]);
            float pitch = pose[Joint.Pitch] * Deg, roll = pose[Joint.Roll] * Deg, bend = pose[Joint.Bend] * Deg;
            var middle = new Bone3(-0.4f, 0, 2.3f);
            // The trunk about its middle: raised at the fore end, leaning, and bent where its breast turns before its haunches do.
            Bone3 Trunk(Bone3 at)
            {
                var from = Lean(at - middle, roll);
                from = Tip(from, pitch);
                from = Turn(from, bend * (from.X > 0 ? 0.5f : -0.5f) * MathF.Min(1, MathF.Abs(from.X) / 2));
                return root + middle + from;
            }
            float breath = pose[Joint.Breath] * 0.09f;
            var back = Lean(Tip(new Bone3(0, 0, 1), pitch), roll);
            Bone3 breast = Trunk(new Bone3(1.6f, 0, 2.45f)), waist = Trunk(new Bone3(-0.5f, 0, 2.35f)), haunch = Trunk(new Bone3(-2.3f, 0, 2.2f));

            // The trunk.
            on.Limb(breast, waist, 1.18f + breath, 0.86f + breath * 0.6f, Coat.Hide, 6, back, 7.4f, 9.6f, -0.45f);
            on.Limb(waist, haunch, 0.86f + breath * 0.6f, 0.9f, Coat.Hide, 7, back, 9.6f, 11.5f, -0.7f);

            // The neck: out of the breast, up, and over into the skull.
            float headPitch = pose[Joint.HeadPitch] * Deg, headYaw = pose[Joint.HeadYaw] * Deg, headRoll = pose[Joint.HeadRoll] * Deg;
            Bone3 HeadWay(float a, float s, float u) => Turn(Tip(Lean(new Bone3(a, s, u) * Skull, headRoll), headPitch), headYaw);
            var skull = root + new Bone3(pose[Joint.HeadAhead], pose[Joint.HeadSide], pose[Joint.HeadUp]);
            var nape = Trunk(new Bone3(2.05f, 0, 2.75f));
            var headBack = HeadWay(-1, 0, 0);
            float reach = (skull - nape).Length;
            var c1 = nape + (Tip(new Bone3(0.86f, 0, 0.5f), pitch) * (reach * 0.5f));
            var c2 = skull + headBack * (reach * 0.36f) + new Bone3(0, 0, reach * -0.16f);
            const int Rings = 7;
            var was = nape;
            Bone3 Neck(float t)
            {
                float k = 1 - t;
                return nape * (k * k * k) + c1 * (3 * k * k * t) + c2 * (3 * k * t * t) + (skull + headBack * 0.35f) * (t * t * t);
            }
            for (int i = 0; i < Rings; i++)
            {
                float t0 = i / (float)Rings, t1 = (i + 1f) / Rings;
                var next = Neck(t1);
                var way = (next - was).Unit;
                // The neck's own back: up, or behind it where it rises.
                var spine = Bone3.Cross(way, Bone3.Cross(new Bone3(-0.45f, 0, 0.9f), way)).Unit;
                float r0 = 1.0f - 0.54f * MathF.Pow(t0, 0.75f), r1 = 1.0f - 0.54f * MathF.Pow(t1, 0.75f);
                on.Limb(was, next, r0 + breath * (1 - t0), r1, Coat.Hide, 5, spine, 7.2f - 6.4f * t0, 7.2f - 6.4f * t1, -0.02f);
                Spine(on, Bone3.Lerp(was, next, 0.15f), Bone3.Lerp(was, next, 0.95f), spine, (r0 + r1) / 2, 0.6f - 0.16f * t0, 5);
                was = next;
            }
            Head(on, skull, HeadWay, pose[Joint.Jaw]);

            // The spines of its back, tall over the shoulders.
            for (int i = 0; i < 7; i++)
            {
                float t0 = i / 7f, t1 = (i + 0.9f) / 7f;
                Bone3 Ridge(float t) => t < 0.5f ? Bone3.Lerp(breast, waist, t * 2) : Bone3.Lerp(waist, haunch, t * 2 - 1);
                Spine(on, Ridge(t0), Ridge(t1), back, 1.06f - 0.2f * MathF.Sin(t0 * MathF.PI), 0.68f, i < 4 ? 6 : 7);
            }

            Tail(on, pose, haunch, pitch, bend);
            for (int leg = 0; leg < 4; leg++) Leg(on, pose, leg, root, Trunk(Shoulders[leg]));
            for (int side = 0; side < 2; side++) Wing(on, pose, side, Trunk, pitch, roll);
            Last.Chest = Trunk(new Bone3(2.7f, 0, 1.5f));
            Last.Back = Trunk(new Bone3(-0.4f, 0, 3.4f));
        }

        static void Spine(Canvas on, Bone3 a, Bone3 b, Bone3 back, float thick, float high, int part)
        {
            bool broken = on.Look.Has(part);
            // Broken off: only the stumps are left.
            var from = a + back * (thick * 0.9f);
            var to = b + back * (thick * 0.9f);
            var tip = to + back * (broken ? high * 0.18f : high) + (to - from) * (broken ? 0 : 0.35f);
            on.Plate(from, to, tip, Coat.Bony, part, 2.5f);
        }

        static void Head(Canvas on, Bone3 skull, Func<float, float, float, Bone3> way, float jaw)
        {
            bool broken = on.Look.Has(0);
            void Bit(Bone3 a, Bone3 b, float ra, float rb, Coat coat, int part, Bone3 back, float from, float to, float belly = -2, float near = 0) => on.Limb(a, b, ra * Skull, rb * Skull, coat, part, back, from, to, belly, near);
            Bone3 At(float a, float s, float u) => skull + way(a, s, u);
            Bone3 up = way(0, 0, 1);
            float open = jaw * Deg;
            // The jaw hangs from behind the eye.
            Bone3 Jaw(float a, float s, float u)
            {
                float c = MathF.Cos(-open), n = MathF.Sin(-open);
                float x = a + 0.15f, z = u + 0.1f;
                return At(-0.15f + x * c - z * n, s, -0.1f + x * n + z * c);
            }
            Bit(At(-0.15f, 0, 0.06f), At(0.55f, 0, 0.02f), 0.66f, 0.52f, Coat.Hide, 0, up, 0.8f, 0.3f);
            Bit(At(0.5f, 0, 0.06f), At(1.55f, 0, -0.06f), 0.46f, 0.27f, Coat.Hide, 0, up, 0.3f, 0);
            // The nose's two ridges.
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(At(0.35f, s * 0.36f, 0.42f), At(1.0f, s * 0.2f, 0.27f), 0.17f, 0.1f, Coat.Hide, 0, up, 0, 0.5f);
                Bit(At(1.5f, s * 0.14f, 0.13f), At(1.62f, s * 0.15f, 0.08f), 0.12f, 0.09f, Coat.Dark, 0, up, 0, 0.2f);
            }
            Bit(Jaw(-0.05f, 0, -0.34f), Jaw(1.35f, 0, -0.32f), 0.36f, 0.19f, Coat.Hide, 0, up, 0.6f, 0, -0.35f);
            if (jaw > 9)
            {
                Bit(Bone3.Lerp(At(0.2f, 0, -0.2f), Jaw(0.2f, 0, -0.1f), 0.5f), Bone3.Lerp(At(1.2f, 0, -0.2f), Jaw(1.1f, 0, -0.14f), 0.55f), 0.3f, 0.13f, Coat.Mouth, -1, up, 0, 1);
                for (int i = 0; i < 4; i++)
                {
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float a = 0.6f + i * 0.28f, w = 0.34f - i * 0.045f;
                        Bit(At(a, s * w, -0.24f), At(a + 0.03f, s * w, -0.24f - (i == 3 ? 0.36f : 0.24f)), 0.1f, 0.03f, Coat.Tooth, -1, up, 0, 0.3f, -2, 1.5f);
                        Bit(Jaw(a, s * w * 0.8f, -0.18f), Jaw(a, s * w * 0.8f, 0.06f), 0.08f, 0.03f, Coat.Tooth, -1, up, 0, 0.3f, -2, 1.5f);
                    }
                }
            }
            for (int s = -1; s <= 1; s += 2)
            {
                // The horns: up and back, their tips turned up again. Broken, one is a stump and the other is short.
                Bone3 h0 = At(-0.3f, s * 0.36f, 0.48f), h1 = At(-0.95f, s * 0.56f, 0.95f), h2 = At(-1.55f, s * 0.66f, 1.55f), h3 = At(-1.8f, s * 0.58f, 2.2f);
                Bit(h0, h1, 0.27f, 0.21f, Coat.Bony, 0, up, 0, 0.8f);
                if (!broken || s > 0) Bit(h1, h2, 0.21f, broken ? 0.17f : 0.13f, Coat.Bony, 0, up, 0.8f, 1.6f);
                if (!broken) Bit(h2, h3, 0.13f, 0.045f, Coat.Bony, 0, up, 1.6f, 2.3f);
                // The frill behind its jaw.
                for (int i = 0; i < 3; i++)
                {
                    var root = At(-0.25f + i * 0.05f, s * 0.52f, 0.14f - i * 0.24f);
                    Bit(root, root + way(-0.62f + 0.12f * i, s * 0.34f, 0.12f - i * 0.2f), 0.14f, 0.035f, Coat.Bony, 0, up, 0, 0.6f);
                }
                // The eye under its brow.
                Bit(At(0.42f, s * 0.41f, 0.2f), At(0.58f, s * 0.385f, 0.17f), 0.105f, 0.085f, Coat.Star, -1, up, 0, 0, -2, 2.2f);
            }
            Last.Head = skull;
            Last.Mouth = Bone3.Lerp(At(1.5f, 0, -0.2f), Jaw(1.4f, 0, -0.2f), 0.5f);
            Last.Look = way(1, 0, 0);
        }

        static void Tail(Canvas on, DragonPose pose, Bone3 haunch, float pitch, float bend)
        {
            const int Links = 17;
            const float Long = 0.52f;
            bool broken = on.Look.Has(8);
            float yaw = MathF.PI + pose[Joint.TailRoot] * Deg - bend * 0.5f, dip = -26 * Deg - pitch * 0.6f + pose[Joint.TailLift] * Deg;
            var at = haunch + new Bone3(-0.55f, 0, -0.05f);
            for (int i = 0; i < Links; i++)
            {
                float t = i / (float)Links, next = (i + 1f) / Links;
                if (broken && i >= Links - 3) break;
                var way = new Bone3(MathF.Cos(yaw) * MathF.Cos(dip), MathF.Sin(yaw) * MathF.Cos(dip), MathF.Sin(dip));
                var to = at + way * Long;
                float r0 = 0.8f * MathF.Pow(1 - t, 1.15f) + 0.1f, r1 = 0.8f * MathF.Pow(1 - next, 1.15f) + 0.1f;
                // It lies on the ground, never in it.
                if (to.Z < r1 * 0.9f && pose[Joint.Up] < 0.5f) to = new Bone3(to.X, to.Y, r1 * 0.9f);
                on.Limb(at, to, r0, r1, Coat.Hide, i < 4 ? 7 : 8, new Bone3(0, 0, 1), 11.5f + i * 0.6f, 12.1f + i * 0.6f, -0.72f);
                if (i < Links - 1) Spine(on, at, to, new Bone3(0, 0, 1), (r0 + r1) / 2, 0.52f - 0.24f * t, i < 4 ? 7 : 8);
                at = to;
                yaw += (pose[Joint.TailOn] / Links + pose[Joint.TailCurl] * MathF.Max(0, t - 0.45f) * 1.6f) * Deg;
                dip += (26 * Deg + pose[Joint.TailLift] * -0.55f * Deg) / 6 * (i < 6 ? 1 : 0.18f);
            }
            if (broken) on.Limb(at, at + new Bone3(-0.05f, 0, 0), 0.24f, 0.2f, Coat.Mouth, -1, new Bone3(0, 0, 1), 0, 1, -2, 2);
            Last.TailTip = at;
        }

        static void Leg(Canvas on, DragonPose pose, int leg, Bone3 root, Bone3 hip)
        {
            bool fore = leg < 2;
            float side = leg % 2 == 0 ? 1 : -1;
            int part = fore ? 1 + leg : -1;
            var j = Joint.FootA0 + leg * 3;
            var stand = Stands[leg];
            var foot = new Bone3(stand.X + pose[j], stand.Y + side * pose[j + 1], MathF.Max(0, stand.Z + pose[j + 2]));
            if (pose[Joint.Up] > 0.5f) foot = foot + root;
            float lifted = MathF.Min(1, foot.Z * 1.2f);
            var up = new Bone3(0, 0, 1);
            Bone3 ankle = foot + new Bone3(fore ? -0.18f : -0.5f - 0.1f * lifted, 0, fore ? 0.42f : 0.7f);
            // The knee: two bones as long as they are, bent the way the leg bends.
            Bone3 Knee(Bone3 a, Bone3 b, float la, float lb, Bone3 bent)
            {
                var line = b - a;
                float d = MathF.Min(line.Length, (la + lb) * 0.985f), along = (la * la - lb * lb + d * d) / (2 * d);
                float off = MathF.Sqrt(MathF.Max(0, la * la - along * along));
                var way = line.Unit;
                var aside = (bent - way * Bone3.Dot(bent, way)).Unit;
                return a + way * along + aside * off;
            }
            if (fore)
            {
                var elbow = Knee(hip, ankle, 1.2f, 1.25f, new Bone3(-1, side * 0.35f, 0.1f));
                on.Limb(hip, elbow, 0.68f, 0.42f, Coat.Hide, -1, new Bone3(0.3f, side, 0.2f), 0, 1);
                on.Limb(elbow, ankle, 0.42f, 0.29f, Coat.Hide, part, new Bone3(0.3f, side, 0.2f), 1, 2);
            }
            else
            {
                var knee = Knee(hip, ankle, 1.12f, 1.15f, new Bone3(1, side * 0.3f, 0.1f));
                on.Limb(hip, knee, 0.88f, 0.48f, Coat.Hide, 7, new Bone3(0.2f, side, 0.3f), 0, 1);
                on.Limb(knee, ankle, 0.46f, 0.26f, Coat.Hide, -1, new Bone3(0.2f, side, 0.3f), 1, 2);
            }
            bool blunt = part >= 0 && on.Look.Has(part);
            // The paw, and its toes spread flat; in the air they hang.
            on.Limb(ankle, foot + new Bone3(0.1f, 0, 0.24f), fore ? 0.36f : 0.3f, 0.32f, Coat.Hide, part, up, 2, 2.6f);
            for (int toe = -1; toe <= 1; toe++)
            {
                var knuckle = foot + new Bone3(0.34f, toe * 0.27f, 0.2f);
                var end = foot + new Bone3(0.72f - 0.1f * lifted, toe * 0.42f, 0.15f - 0.28f * lifted);
                on.Limb(knuckle, end, 0.2f, 0.17f, Coat.Hide, part, up, 2.6f, 3);
                on.Limb(end, end + new Bone3(blunt ? 0.12f : 0.4f, toe * 0.1f, -0.07f - 0.22f * lifted), 0.16f, blunt ? 0.12f : 0.045f, Coat.Nail, part, up, 0, 0.5f, -2, 1);
            }
            Last.Feet[leg] = foot;
        }

        static readonly float[] FingerLong = { 5.1f, 5.0f, 4.5f, 3.9f }, FingerOpen = { 4, 40, 74, 106 }, FingerShut = { 86, 94, 102, 112 };

        static void Wing(Canvas on, DragonPose pose, int side, Func<Bone3, Bone3> trunk, float pitch, float roll)
        {
            float s = side == 0 ? 1 : -1;
            int part = 3 + side;
            bool broken = on.Look.Has(part);
            float up = pose[Joint.WingUp0 + side * 3], sweep = pose[Joint.WingBack0 + side * 3], open = pose[Joint.WingOpen0 + side * 3];
            // Broken, it hangs: it neither rises nor opens as it did.
            if (broken) { up = up * 0.45f - 6; open *= 0.62f; sweep += 14; }
            Bone3 Way(float back, float high)
            {
                float b = back * Deg, h = high * Deg;
                var way = new Bone3(-MathF.Sin(b) * MathF.Cos(h), s * MathF.Cos(b) * MathF.Cos(h), MathF.Sin(h));
                return Tip(Lean(way, roll), pitch);
            }
            up += 16 * on.Side * open;
            sweep -= 26 * on.Front * open;
            float shut = 1 - open, fall = 46 * on.Front * open;
            var shoulder = trunk(new Bone3(1.0f, s * 0.7f, 3.3f));
            var elbow = shoulder + Way(sweep + 34 + 34 * shut, up * 0.75f + 10 + 24 * shut) * 2.4f;
            var wrist = elbow + Way(sweep - 26 - 64 * shut, up + 16 - 12 * shut) * (2.8f - 0.6f * shut);
            var spine = new Bone3(0.4f, 0, 1);
            on.Limb(shoulder, elbow, 0.44f, 0.26f, Coat.Hide, part, spine, 0, 1.2f, -2, 1);
            on.Limb(elbow, wrist, 0.26f, 0.2f, Coat.Hide, part, spine, 1.2f, 2.6f, -2, 1);
            on.Limb(wrist, wrist + Way(sweep - 80, up + 40) * 0.6f, 0.16f, 0.04f, Coat.Bony, part, spine, 0, 0.6f, -2, 2);
            // The fingers fan in the wing's own plane, from out along the arm round to back along the body.
            Bone3 outward = Way(sweep + 14 + 30 * shut, up * 0.6f - 12 - 20 * shut), behind = Way(sweep + 90, -40 - 0.2f * up - fall + 20 * shut);
            // Turned a little to the eye, so that it is never seen on its edge alone.
            var across = Bone3.Cross(outward, on.Eye);
            behind = behind + across * (across.Z * -1.5f * open);
            behind = (behind - outward * Bone3.Dot(behind, outward)).Unit;
            Bone3 last = wrist;
            for (int i = 0; i < 4; i++)
            {
                float a = (FingerShut[i] + (FingerOpen[i] - FingerShut[i]) * open) * Deg, length = FingerLong[i] * (0.86f + 0.14f * open);
                var way = outward * MathF.Cos(a) + behind * MathF.Sin(a);
                // Each finger bows a little on its way.
                var bow = wrist + way * (length * 0.5f) + new Bone3(0, 0, 0.16f * open);
                var tip = wrist + way * length;
                on.Limb(wrist, bow, 0.15f, 0.105f, Coat.Hide, part, spine, 0, 1, -2, 1);
                on.Limb(bow, tip, 0.105f, 0.04f, Coat.Hide, part, spine, 1, 2, -2, 1);
                if (i > 0) on.Web(wrist, last, tip, 0.2f, part, broken, i + side * 5);
                if (i == 0) Last.WingTip[side] = tip;
                last = tip;
            }
            var flank = trunk(new Bone3(-1.7f, s * 0.78f, 2.7f));
            on.Web(wrist, last, elbow, 0, part, broken, 7 + side);
            on.Web(elbow, last, flank, 0.16f, part, false, 9 + side);
            on.Web(elbow, flank, shoulder, 0, part, false, 11 + side);
            Last.Wrist[side] = wrist;
        }
    }
}
