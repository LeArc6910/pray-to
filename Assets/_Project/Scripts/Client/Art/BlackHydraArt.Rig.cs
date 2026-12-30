using System;

namespace Game.Client
{
    // What can be moved on the hydra. Places are in tiles from the middle of its body (ahead, to its left, up), turns in
    // degrees. The three heads' own joints follow one another, HydraJoints.Head apart, in World.HydraHead's order (fierce on
    // its left, sly in the middle, drowsy on its right); the feet's in the order fore left, fore right, hind left, hind right.
    enum HydraJoint
    {
        // The trunk: how far from where it stands, how its fore end is raised, how it leans to its left, bends, breathes.
        Ahead, Aside, Up, Pitch, Roll, Bend, Breath,
        // The necks wound about one another like a rope, 0 to 1.
        Twist,
        // A head: where its skull is, which way it looks, how open its jaws are, and how far its neck bows to its left.
        HeadAhead, HeadSide, HeadUp, HeadPitch, HeadYaw, HeadRoll, Jaw, Bow,
        HeadAhead1, HeadSide1, HeadUp1, HeadPitch1, HeadYaw1, HeadRoll1, Jaw1, Bow1,
        HeadAhead2, HeadSide2, HeadUp2, HeadPitch2, HeadYaw2, HeadRoll2, Jaw2, Bow2,
        // The tail: swung to its left at the root and on toward its tip, lifted, and its tip curled.
        TailRoot, TailOn, TailLift, TailCurl,
        FootA0, FootS0, FootU0, FootA1, FootS1, FootU1, FootA2, FootS2, FootU2, FootA3, FootS3, FootU3,
        // How far the middle of each neck hangs behind where its two ends would have it.
        TrailA0, TrailS0, TrailU0, TrailA1, TrailS1, TrailU1, TrailA2, TrailS2, TrailU2,
        Count,
    }

    struct HydraPose
    {
        public const int HeadJoints = 8;
        float[] _at;
        public float this[HydraJoint joint] { get => _at[(int)joint]; set => _at[(int)joint] = value; }
        // A head's own joint, named by the first head's.
        public float this[HydraJoint joint, int head] { get => _at[(int)joint + head * HeadJoints]; set => _at[(int)joint + head * HeadJoints] = value; }

        // The middle of a neck, dragged after its head.
        public Bone3 Trail(int head) => new Bone3(_at[(int)HydraJoint.TrailA0 + head * 3], _at[(int)HydraJoint.TrailS0 + head * 3], _at[(int)HydraJoint.TrailU0 + head * 3]);
        public void Trail(int head, Bone3 by)
        {
            int at = (int)HydraJoint.TrailA0 + head * 3;
            (_at[at], _at[at + 1], _at[at + 2]) = (by.X, by.Y, by.Z);
        }

        public HydraPose Copy() => new HydraPose { _at = (float[])_at.Clone() };

        // Where each head is held at rest (World.BlackHydra.cs, HeadRest) and how: the fierce one forward with its jaws open,
        // the sly one high and looking ahead, the drowsy one hanging a little to its side.
        static readonly float[,] Rest =
        {
            { 5.0f, 3.1f, 5.0f, -4, 26, 0, 30, 0.9f },
            { 3.0f, 0, 8.0f, -7, 0, 0, 22, 0 },
            { 5.1f, -3.1f, 4.3f, -9, -26, -5, 15, -0.9f },
        };

        public static HydraPose Stand()
        {
            var pose = new HydraPose { _at = new float[(int)HydraJoint.Count] };
            for (int head = 0; head < 3; head++)
                for (int i = 0; i < HeadJoints; i++) pose[HydraJoint.HeadAhead + i, head] = Rest[head, i];
            pose[HydraJoint.TailOn] = 34;
            pose[HydraJoint.TailCurl] = 46;
            return pose;
        }

        public static void Mix(HydraPose a, HydraPose b, float t, HydraPose into)
        {
            for (int i = 0; i < (int)HydraJoint.Count; i++) into._at[i] = a._at[i] + (b._at[i] - a._at[i]) * t;
        }

        public void Set(HydraPose from) => Array.Copy(from._at, _at, _at.Length);
    }

    static partial class BlackHydraArt
    {
        const float Deg = MathF.PI / 180;
        const float Skull = 1.42f;
        // How far along itself a neck runs, for its rows of marks and the water that comes up it.
        const float NeckRun = 8.6f;

        // Where its parts have come to in the last body built. The view puts its water and its dust there.
        public sealed class Joints
        {
            public readonly Bone3[] Head = new Bone3[3], Mouth = new Bone3[3], Look = new Bone3[3], Stump = new Bone3[3], Feet = new Bone3[4];
            public Bone3 Chest, TailTip, Back;
        }

        public static readonly Joints Last = new Joints();

        static readonly Bone3[] Stands = { new Bone3(2.35f, 1.75f, 0), new Bone3(2.35f, -1.75f, 0), new Bone3(-2.3f, 1.85f, 0), new Bone3(-2.3f, -1.85f, 0) };
        static readonly Bone3[] Shoulders = { new Bone3(1.35f, 0.95f, 1.75f), new Bone3(1.35f, -0.95f, 1.75f), new Bone3(-2.0f, 0.85f, 1.75f), new Bone3(-2.0f, -0.85f, 1.75f) };
        // Where the necks leave the breast, and the way each sets out.
        static readonly Bone3[] Roots = { new Bone3(1.75f, 0.72f, 2.35f), new Bone3(1.75f, 0, 2.75f), new Bone3(1.75f, -0.72f, 2.35f) };
        static readonly Bone3[] SetOut = { new Bone3(0.55f, 0.62f, 0.55f), new Bone3(0.45f, 0, 0.85f), new Bone3(0.55f, -0.62f, 0.55f) };

        static Bone3 Turn(Bone3 v, float yaw)
        {
            float c = MathF.Cos(yaw), s = MathF.Sin(yaw);
            return new Bone3(v.X * c - v.Y * s, v.X * s + v.Y * c, v.Z);
        }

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

        static void Build(Canvas on, HydraPose pose)
        {
            var root = new Bone3(pose[HydraJoint.Ahead], pose[HydraJoint.Aside], pose[HydraJoint.Up]);
            float pitch = pose[HydraJoint.Pitch] * Deg, roll = pose[HydraJoint.Roll] * Deg, bend = pose[HydraJoint.Bend] * Deg;
            var middle = new Bone3(-0.3f, 0, 1.9f);
            Bone3 Trunk(Bone3 at)
            {
                var from = Lean(at - middle, roll);
                from = Tip(from, pitch);
                from = Turn(from, bend * (from.X > 0 ? 0.5f : -0.5f) * MathF.Min(1, MathF.Abs(from.X) / 2));
                return root + middle + from;
            }
            float breath = pose[HydraJoint.Breath] * 0.08f;
            var back = Lean(Tip(new Bone3(0, 0, 1), pitch), roll);
            Bone3 breast = Trunk(new Bone3(1.45f, 0, 2.05f)), waist = Trunk(new Bone3(-0.4f, 0, 2.0f)), haunch = Trunk(new Bone3(-2.1f, 0, 1.85f));
            on.Limb(breast, waist, 1.28f + breath, 1.12f + breath * 0.6f, Coat.Trunk, -1, back, 0, 2.1f, -0.36f);
            on.Limb(waist, haunch, 1.12f + breath * 0.6f, 1.0f, Coat.Trunk, -1, back, 2.1f, 3.9f, -0.46f);
            // Its breast, broad and pale, under where the necks part.
            on.Limb(Trunk(new Bone3(1.2f, 0, 1.7f)), Trunk(new Bone3(1.95f, 0, 2.15f)), 1.06f + breath, 0.98f, Coat.Trunk, -1, Tip(new Bone3(-0.7f, 0, 0.7f), pitch), 0, 1.0f, -0.05f);

            for (int head = 0; head < 3; head++) Neck(on, pose, head, Trunk(Roots[head]), Tip(Lean(SetOut[head], roll), pitch), root);

            // The spines of its back.
            Bone3 Ridge(float t) => t < 0.5f ? Bone3.Lerp(breast, waist, t * 2) : Bone3.Lerp(waist, haunch, t * 2 - 1);
            for (int i = 0; i < 6; i++) Spine(on, Ridge((i + 0.1f) / 6), Ridge((i + 0.72f) / 6), back, 1.18f - 0.22f * i / 6f, 0.86f - 0.14f * MathF.Abs(i - 2) / 3);

            Tail(on, pose, haunch, pitch, bend);
            for (int leg = 0; leg < 4; leg++) Leg(on, pose, leg, root, Trunk(Shoulders[leg]));
            Last.Chest = Trunk(new Bone3(2.4f, 0, 1.6f));
            Last.Back = Trunk(new Bone3(-0.4f, 0, 3.1f));
        }

        static void Spine(Canvas on, Bone3 a, Bone3 b, Bone3 back, float thick, float high)
        {
            var from = a + back * (thick * 0.86f);
            var to = b + back * (thick * 0.86f);
            on.Plate(from, to, to + back * high + (to - from) * -0.55f, Coat.Horn, -1, 2.2f);
        }

        // One neck with its head, from where it leaves the breast (or the water) up and over into the skull.
        static void Neck(Canvas on, HydraPose pose, int head, Bone3 nape, Bone3 out_, Bone3 root)
        {
            // Seen from the front its heads are held up, so that they are looked in the face.
            float pitch = (pose[HydraJoint.HeadPitch, head] + 34 * on.Front) * Deg, yaw = pose[HydraJoint.HeadYaw, head] * Deg, roll = pose[HydraJoint.HeadRoll, head] * Deg;
            Bone3 HeadWay(float a, float s, float u) => Turn(Tip(Lean(new Bone3(a, s, u) * Skull, roll), pitch), yaw);
            var skull = root + new Bone3(pose[HydraJoint.HeadAhead, head], pose[HydraJoint.HeadSide, head], pose[HydraJoint.HeadUp, head]);
            float grown = Math.Clamp(on.Look.Grown(head), 0, 1);
            bool gone = on.Look.Has(head);
            float reach = MathF.Max(1.5f, (skull - nape).Length), bow = pose[HydraJoint.Bow, head], twist = pose[HydraJoint.Twist];
            Bone3 headBack = HeadWay(-1, 0, 0), trail = pose.Trail(head);
            var c1 = nape + out_.Unit * (reach * 0.55f) + new Bone3(0, bow, 0) + trail * 0.75f;
            var c2 = skull + headBack * (reach * 0.3f) + new Bone3(0, bow, reach * -0.06f) + trail;
            var end = skull + headBack * 0.3f;
            Bone3 Along(float t)
            {
                float k = 1 - t;
                var at = nape * (k * k * k) + c1 * (3 * k * k * t) + c2 * (3 * k * t * t) + end * (t * t * t);
                if (twist > 0.01f)
                {
                    // Wound about the line from the breast to where the three heads are.
                    // It takes them from the root on, and lets go of them from the heads back.
                    float wound = MathF.Max(0, MathF.Min(1, twist * 1.8f - t * 0.8f));
                    wound *= wound * (3 - 2 * wound);
                    float a = t * 11 * twist + head * 2.0944f, ring = 0.74f * wound * MathF.Sin(MathF.PI * MathF.Min(1, t * 1.05f));
                    at = at + new Bone3(0, MathF.Cos(a) * ring, MathF.Sin(a) * ring);
                }
                return at;
            }
            const int Rings = 10;
            // Cut, only a stump of it is left; growing again, it is as long as it has grown, and thin.
            float shown = gone ? 0.3f : grown;
            float flesh = gone ? 1 : 0.55f + 0.45f * grown;
            var was = Along(0);
            var spine = new Bone3(-0.6f, 0, 0.8f);
            for (int i = 0; i < Rings; i++)
            {
                float t0 = i / (float)Rings * shown, t1 = (i + 1f) / Rings * shown;
                var next = Along(t1);
                var way = (next - was).Unit;
                // Its back is up where that can be told, and else where it was a ring before: it never flips over.
                Bone3 up = Bone3.Cross(way, Bone3.Cross(new Bone3(-0.6f, 0, 0.8f), way)), as_ = Bone3.Cross(way, Bone3.Cross(spine, way));
                spine = (up + as_ * (1 - MathF.Min(1, up.Length))).Unit;
                float r0 = (0.84f - 0.27f * MathF.Pow(t0, 0.7f)) * flesh, r1 = (0.84f - 0.27f * MathF.Pow(t1, 0.7f)) * flesh;
                on.Limb(was, next, r0, r1, Coat.Neck, head, spine, NeckRun * t0, NeckRun * t1, -0.12f);
                if (i > 0 && (!gone || i < 6) && i % 2 == 1) Spine(on, Bone3.Lerp(was, next, 0.1f), Bone3.Lerp(was, next, 0.95f), spine, (r0 + r1) / 2, 0.62f);
                was = next;
            }
            Last.Stump[head] = was;
            if (gone)
            {
                var way = (Along(shown) - Along(shown * 0.8f)).Unit;
                // Torn through: the raw of it, the bone snapped off in the middle, and its hide in rags about the edge.
                Bone3 a = Bone3.Cross(way, new Bone3(0.2f, 0.9f, 0.4f)).Unit, b = Bone3.Cross(way, a).Unit;
                on.Limb(was + way * 0.12f, was + way * 0.3f, 0.7f, 0.62f, Coat.Flesh, -1, new Bone3(0, 0, 1), 0, 1, -2, 1);
                on.Limb(was + way * 0.6f + a * 0.1f, was + way * 1.02f + a * 0.14f, 0.22f, 0.15f, Coat.Nail, -1, new Bone3(0, 0, 1), 0, 1, -2, 2);
                on.Limb(was + way * 0.76f - a * 0.26f, was + way * 0.8f - a * 0.3f, 0.17f, 0.12f, Coat.Mouth, -1, new Bone3(0, 0, 1), 0, 1, -2, 2);
                for (int i = 0; i < 7; i++)
                {
                    float turn = i * 0.898f + head, far = 0.5f + 0.34f * ((i * 5 + head) % 7) / 6f;
                    var rim = a * MathF.Cos(turn) + b * MathF.Sin(turn);
                    on.Limb(was + rim * 0.56f, was + rim * (0.62f + 0.3f * far) + way * far, 0.24f, 0.05f, Coat.Hide, -1, rim, 0, 1, -2, 1.5f);
                }
                Last.Head[head] = Last.Mouth[head] = was;
                Last.Look[head] = way;
                return;
            }
            // Growing again, the head comes at the end of what there is of its neck.
            if (grown < 0.999f) skull = was + HeadWay(0.3f, 0, 0);
            Head(on, head, skull, HeadWay, pose[HydraJoint.Jaw, head], 0.45f + 0.55f * grown, on.Look.Lid(head));
        }

        static void Head(Canvas on, int head, Bone3 skull, Func<float, float, float, Bone3> way, float jaw, float size, float lids)
        {
            Bone3 At(float a, float s, float u) => skull + way(a, s, u) * size;
            Bone3 up = way(0, 0, 1);
            void Bit(Bone3 a, Bone3 b, float ra, float rb, Coat coat, float from = 0, float to = 1, float near = 0) => on.Limb(a, b, ra * Skull * size, rb * Skull * size, coat, head, up, from, to, -2, near);
            float open = jaw * Deg;
            Bone3 Jaw(float a, float s, float u)
            {
                float c = MathF.Cos(-open), n = MathF.Sin(-open), x = a + 0.15f, z = u + 0.1f;
                return At(-0.15f + x * c - z * n, s, -0.1f + x * n + z * c);
            }
            // A long flat skull with a blunt nose.
            Bit(At(-0.2f, 0, 0.05f), At(0.5f, 0, 0.06f), 0.58f, 0.5f, Coat.Skull, 0, 0.8f);
            Bit(At(0.45f, 0, 0.05f), At(1.4f, 0, 0), 0.46f, 0.33f, Coat.Skull, 0.8f, 1.6f);
            Bit(At(1.4f, 0.13f, 0.1f), At(1.52f, 0.14f, 0.07f), 0.13f, 0.1f, Coat.Hide);
            Bit(At(1.4f, -0.13f, 0.1f), At(1.52f, -0.14f, 0.07f), 0.13f, 0.1f, Coat.Hide);
            Bit(Jaw(-0.05f, 0, -0.32f), Jaw(1.25f, 0, -0.3f), 0.38f, 0.23f, Coat.Hide);
            if (jaw > 5)
            {
                Bit(Bone3.Lerp(At(0.2f, 0, -0.2f), Jaw(0.2f, 0, -0.1f), 0.5f), Bone3.Lerp(At(1.15f, 0, -0.2f), Jaw(1.1f, 0, -0.12f), 0.6f), 0.4f, 0.24f, Coat.Mouth);
                Bit(Jaw(0.3f, 0, -0.06f), Jaw(1.0f, 0, 0), 0.15f, 0.08f, Coat.Mouth, 0, 1, 1);
                for (int i = 0; i < 4; i++)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float a = 0.55f + i * 0.27f, w = 0.36f - i * 0.04f;
                        Bit(At(a, s * w, -0.22f), At(a + 0.02f, s * w, -0.22f - (i == 3 ? 0.26f : 0.13f)), 0.085f, 0.03f, Coat.Tooth, 0, 1, 1.5f);
                        Bit(Jaw(a - 0.05f, s * w * 0.85f, -0.16f), Jaw(a - 0.05f, s * w * 0.85f, i == 3 ? 0.06f : -0.02f), 0.075f, 0.03f, Coat.Tooth, 0, 1, 1.5f);
                    }
            }
            // The fierce one's horns are the longest, the drowsy one's the shortest; its lids hang over its eyes.
            float horn = head == 0 ? 1.12f : head == 1 ? 1 : 0.86f;
            for (int s = -1; s <= 1; s += 2)
            {
                Bone3 h0 = At(-0.22f, s * 0.34f, 0.4f), h1 = At(-0.5f, s * 0.62f, 0.4f + 0.5f * horn), h2 = At(-0.62f, s * 0.66f, 0.4f + 1.0f * horn), h3 = At(-0.5f, s * 0.56f, 0.4f + 1.45f * horn);
                Bit(h0, h1, 0.22f, 0.17f, Coat.Horn, 0, 0.6f);
                Bit(h1, h2, 0.17f, 0.11f, Coat.Horn, 0.6f, 1.2f);
                Bit(h2, h3, 0.11f, 0.04f, Coat.Horn, 1.2f, 1.7f);
                // The lids come down over it from its brow; shut, there is only the slit between them.
                bool shut = lids > 0.7f;
                Bit(At(0.36f, s * 0.42f, 0.2f), At(0.58f, s * 0.4f, 0.17f), 0.19f, 0.17f, shut ? Coat.Hide : Coat.Eye, 0, 1, 2.0f);
                if (shut) Bit(At(0.3f, s * 0.6f, 0.13f), At(0.68f, s * 0.56f, 0.1f), 0.035f, 0.03f, Coat.Pupil, 0, 1, 3.4f);
                else Bit(At(0.52f, s * 0.55f, 0.21f), At(0.53f, s * 0.55f, 0.13f), 0.07f, 0.065f, Coat.Pupil, 0, 1, 3.4f);
                float lid = (head == 2 ? 0.32f : head == 1 ? 0.4f : 0.42f) - 0.1f * MathF.Min(1, lids);
                Bit(At(0.28f, s * 0.36f, lid + 0.02f), At(0.74f, s * 0.34f, lid - (head == 0 ? 0.08f : 0.02f)), 0.12f, 0.08f, Coat.Hide, 0, 1, 3.6f);
            }
            Last.Head[head] = skull;
            Last.Mouth[head] = Bone3.Lerp(At(1.4f, 0, -0.2f), Jaw(1.3f, 0, -0.2f), 0.5f);
            Last.Look[head] = way(1, 0, 0);
        }

        static void Tail(Canvas on, HydraPose pose, Bone3 haunch, float pitch, float bend)
        {
            const int Links = 18;
            const float Long = 0.5f;
            float yaw = MathF.PI + pose[HydraJoint.TailRoot] * Deg - bend * 0.5f, dip = -20 * Deg - pitch * 0.6f + pose[HydraJoint.TailLift] * Deg;
            var at = haunch + new Bone3(-0.4f, 0, -0.02f);
            for (int i = 0; i < Links; i++)
            {
                float t = i / (float)Links, next = (i + 1f) / Links;
                var way = new Bone3(MathF.Cos(yaw) * MathF.Cos(dip), MathF.Sin(yaw) * MathF.Cos(dip), MathF.Sin(dip));
                var to = at + way * Long;
                float r0 = 0.84f * MathF.Pow(1 - t, 1.2f) + 0.07f, r1 = 0.84f * MathF.Pow(1 - next, 1.2f) + 0.07f;
                if (to.Z < r1 * 0.9f && !on.Look.Sunk && pose[HydraJoint.Up] < 0.5f) to = new Bone3(to.X, to.Y, r1 * 0.9f);
                on.Limb(at, to, r0, r1, Coat.Tail, -1, new Bone3(0, 0, 1), i * 0.5f, i * 0.5f + 0.5f, -0.4f);
                if (i < Links - 2) Spine(on, at, Bone3.Lerp(at, to, 0.85f), new Bone3(0, 0, 1), (r0 + r1) / 2, 0.42f - 0.24f * t);
                at = to;
                yaw += (pose[HydraJoint.TailOn] / Links + pose[HydraJoint.TailCurl] * MathF.Max(0, t - 0.5f) * 1.8f) * Deg;
                dip += (20 * Deg + pose[HydraJoint.TailLift] * -0.5f * Deg) / 6 * (i < 6 ? 1 : 0.3f);
            }
            Last.TailTip = at;
        }

        static void Leg(Canvas on, HydraPose pose, int leg, Bone3 root, Bone3 hip)
        {
            bool fore = leg < 2;
            float side = leg % 2 == 0 ? 1 : -1;
            var j = HydraJoint.FootA0 + leg * 3;
            var foot = new Bone3(Stands[leg].X + pose[j], Stands[leg].Y + side * pose[j + 1], MathF.Max(0, pose[j + 2]));
            if (pose[HydraJoint.Up] > 0.5f || on.Look.Sunk) foot = foot + root;
            float lifted = MathF.Min(1, foot.Z * 1.2f);
            var up = new Bone3(0, 0, 1);
            var ankle = foot + new Bone3(fore ? -0.12f : -0.42f, 0, fore ? 0.36f : 0.5f);
            Bone3 Knee(float la, float lb, Bone3 bent)
            {
                var line = ankle - hip;
                float d = MathF.Min(line.Length, (la + lb) * 0.985f), along = (la * la - lb * lb + d * d) / (2 * d), off = MathF.Sqrt(MathF.Max(0, la * la - along * along));
                var way = line.Unit;
                return hip + way * along + (bent - way * Bone3.Dot(bent, way)).Unit * off;
            }
            // Its elbows and knees stand out to its sides, as a lizard's do.
            var out_ = new Bone3(0.2f, side, 0.35f);
            if (fore)
            {
                var elbow = Knee(1.05f, 1.02f, new Bone3(-0.6f, side * 0.9f, 0.2f));
                on.Limb(hip, elbow, 0.62f, 0.42f, Coat.Thigh, -1, out_, 0, 1);
                on.Limb(elbow, ankle, 0.42f, 0.29f, Coat.Thigh, -1, out_, 1, 2);
            }
            else
            {
                var knee = Knee(1.08f, 1.05f, new Bone3(0.7f, side * 0.9f, 0.2f));
                on.Limb(hip, knee, 0.8f, 0.5f, Coat.Thigh, -1, out_, 0, 1);
                on.Limb(knee, ankle, 0.46f, 0.27f, Coat.Hide, -1, out_, 1, 2);
            }
            on.Limb(ankle, foot + new Bone3(0.1f, 0, 0.2f), 0.32f, 0.3f, Coat.Hide, -1, up, 2, 2.6f);
            for (int toe = -1; toe <= 1; toe++)
            {
                var end = foot + new Bone3(0.66f - 0.1f * lifted, toe * 0.44f, 0.14f - 0.25f * lifted);
                on.Limb(foot + new Bone3(0.25f, toe * 0.2f, 0.18f), end, 0.2f, 0.15f, Coat.Hide, -1, up, 2.6f, 3);
                on.Limb(end, end + new Bone3(0.3f, toe * 0.1f, -0.08f - 0.2f * lifted), 0.14f, 0.05f, Coat.Nail, -1, up, 0, 0.5f, -2, 1);
            }
            Last.Feet[leg] = foot;
        }
    }
}
