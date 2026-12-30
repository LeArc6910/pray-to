using System;

namespace Game.Client
{
    // The hydra's body as the look trial builds it (Docs/BossLook.md): on the same bones as BlackHydraArt.Rig.cs, moved by the
    // same joints and leaving the same places in Last, but with muscle on them. Its three necks grow out of one breast.
    static partial class BlackHydraArt
    {
        // Which fleshes its limbs belong to. A neck is of the trunk's only at its root, a leg only at its hip: past that,
        // what passes before something else is parted from it.
        const byte TrunkMass = 1;
        static byte NeckMass(int head) => (byte)(2 << head);
        static byte LegMass(int leg) => (byte)(16 << leg);

        static void Embody(Canvas on, HydraPose pose)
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
            Bone3 At(float x, float y, float z) => Trunk(new Bone3(x, y, z));
            float breath = pose[HydraJoint.Breath] * 0.08f;
            var back = Lean(Tip(new Bone3(0, 0, 1), pitch), roll);
            Bone3 breast = At(1.45f, 0, 2.05f), waist = At(-0.4f, 0, 2.0f), haunch = At(-2.1f, 0, 1.85f);
            on.Mass = TrunkMass; on.Far = 0; on.Melt = 14; on.Glint = 0; on.Grain = Scutes;
            on.Muscle(breast, waist, 1.22f + breath, 1.1f + breath * 0.8f, 0.08f, 0.35f, Coat.Trunk, -1, back, 0, 2.1f, -0.4f);
            on.Muscle(waist, haunch, 1.1f + breath * 0.8f, 0.96f, -0.1f, 0.5f, Coat.Trunk, -1, back, 2.1f, 3.9f, -0.46f);
            // Its breast, deep and pale, under where the necks part, running back into its belly.
            on.Muscle(At(1.6f, 0, 1.95f), At(0.6f, 0, 1.72f), 0.9f + breath, 0.9f + breath, 0.05f, 0.35f, Coat.Trunk, -1, Tip(new Bone3(-0.6f, 0, 0.8f), pitch), -0.6f, 1.0f, -0.12f);
            // Its breastbone, which carries the plates of the middle throat down into it without a seam.
            on.Muscle(At(2.02f, 0, 1.9f), At(1.98f, 0, 2.95f), 0.95f + breath, 0.78f, 0.04f, 0.4f, Coat.Hide, -1, Tip(new Bone3(-1, 0, 0), pitch), -1.75f, 0.1f, -0.25f);
            // The shoulders, and what holds up the necks: great muscles from its back into the root of each.
            on.Grain = Scales;
            for (int s = -1; s <= 1; s += 2)
            {
                on.Far = on.AwayOf(s) * 0.7f;
                on.Muscle(At(0.2f, s * 0.5f, 2.62f), At(1.5f, s * 0.7f, 2.5f), 0.55f, 0.62f, 0.06f, 0.6f, Coat.Hide, -1, back, 0.4f, 1.8f);
            }
            on.Far = 0;
            on.Muscle(At(0.1f, 0, 2.7f), At(1.4f, 0, 2.8f), 0.5f, 0.66f, 0.05f, 0.6f, Coat.Hide, -1, back, 0.4f, 1.8f);

            for (int head = 0; head < 3; head++)
            {
                on.Far = head == 1 ? 0 : on.AwayOf(head == 0 ? 1 : -1) * 0.8f;
                Throat(on, pose, head, Trunk(Roots[head]), Tip(Lean(SetOut[head], roll), pitch), root);
            }
            on.Mass = TrunkMass; on.Far = 0;

            // The spines of its back, each a size of its own.
            Bone3 Ridge(float t) => t < 0.5f ? Bone3.Lerp(breast, waist, t * 2) : Bone3.Lerp(waist, haunch, t * 2 - 1);
            for (int i = 0; i < 8; i++) Blade(on, Ridge((i + 0.05f) / 8), Ridge((i + 1.1f) / 8), back, 1.24f - 0.26f * i / 8f, 0.95f - 0.12f * MathF.Abs(i - 2) / 3, i, 1);

            Wake(on, pose, haunch, pitch, bend);
            for (int leg = 0; leg < 4; leg++) Stride(on, pose, leg, root, Trunk);
            Last.Chest = Trunk(new Bone3(2.4f, 0, 1.6f));
            Last.Back = Trunk(new Bone3(-0.4f, 0, 3.1f));
        }

        static readonly float[] BladeSizes = { 0.9f, 0.55f, 1.2f, 0.62f, 1.0f, 0.5f, 1.1f, 0.7f };

        // A spine of its back: a blade swept toward its tail, a great one and then a small one. `toward`: which end its tail is.
        static void Blade(Canvas on, Bone3 a, Bone3 b, Bone3 back, float thick, float high, int number, int toward)
        {
            float size = BladeSizes[number & 7];
            Bone3 fore = toward > 0 ? a : b, rear = toward > 0 ? b : a, along = rear - fore;
            var from = fore + back * (thick * 0.8f);
            var to = Bone3.Lerp(fore, rear, 0.6f + 0.34f * size) + back * (thick * 0.8f);
            on.Plate(from, to, to + back * (size * high) + along * (0.2f + 0.25f * size), Coat.Horn, -1, 2.5f);
        }

        // One neck with its head, from where it leaves the breast (or the water) up and over into the skull.
        static void Throat(Canvas on, HydraPose pose, int head, Bone3 nape, Bone3 out_, Bone3 root)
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
            const int Rings = 13;
            // Cut, only a stump of it is left; growing again, it is as long as it has grown, and thin.
            float shown = gone ? 0.3f : grown;
            float flesh = gone ? 1 : 0.55f + 0.45f * grown;
            byte own = NeckMass(head);
            // Broad where it leaves the breast, drawn in above that, a swell in its middle, and full again behind the skull.
            float Thick(float t) => (0.6f + 0.36f * MathF.Exp(-t * 6.5f) + 0.07f * MathF.Sin(MathF.PI * MathF.Min(1, t * 1.25f)) - 0.03f * t) * flesh;
            var was = Along(0);
            var spine = new Bone3(-0.6f, 0, 0.8f);
            on.Grain = Scutes;
            for (int i = 0; i < Rings; i++)
            {
                float t0 = i / (float)Rings * shown, t1 = (i + 1f) / Rings * shown;
                var next = Along(t1);
                var way = (next - was).Unit;
                // Its back is up where that can be told, and else where it was a ring before: it never flips over.
                Bone3 up = Bone3.Cross(way, Bone3.Cross(new Bone3(-0.6f, 0, 0.8f), way)), as_ = Bone3.Cross(way, Bone3.Cross(spine, way));
                spine = (up + as_ * (1 - MathF.Min(1, up.Length))).Unit;
                float r0 = Thick(t0), r1 = Thick(t1);
                bool rooted = t0 < 0.2f;
                on.Mass = rooted ? (byte)(own | TrunkMass) : own;
                on.Melt = rooted ? 13 : 9;
                on.Limb(was, next, r0, r1, Coat.Neck, head, spine, NeckRun * t0, NeckRun * t1, -0.12f);
                if (i > 1 && (!gone || i < 8) && i % 2 == 0) Blade(on, Bone3.Lerp(was, next, -0.35f), next, spine, (r0 + r1) / 2, 0.66f, i / 2 + head * 3, -1);
                was = next;
            }
            Last.Stump[head] = was;
            if (gone)
            {
                var way = (Along(shown) - Along(shown * 0.8f)).Unit;
                // Torn through: the raw of it, the bone snapped off in the middle, and its hide in rags about the edge.
                Bone3 a = Bone3.Cross(way, new Bone3(0.2f, 0.9f, 0.4f)).Unit, b = Bone3.Cross(way, a).Unit;
                on.Mass = 0; on.Grain = Smooth;
                float wide = Thick(shown);
                on.Limb(was + way * 0.12f, was + way * 0.3f, wide * 0.9f, wide * 0.78f, Coat.Flesh, -1, new Bone3(0, 0, 1), 0, 1, -2, 1);
                for (int i = 0; i < 6; i++)
                {
                    float turn = i * 1.05f + head * 2, far = 0.14f + 0.2f * ((i * 4 + head) % 6) / 5f;
                    var lump = was + way * 0.55f + (a * MathF.Cos(turn) + b * MathF.Sin(turn)) * (wide * 0.5f);
                    on.Limb(lump, lump + way * (0.2f + far), 0.24f, 0.1f + far * 0.3f, Coat.Flesh, -1, new Bone3(0, 0, 1), 0, 1, -2, 1);
                }
                on.Limb(was + way * 0.7f + a * 0.1f, was + way * 1.3f + a * 0.16f, 0.19f, 0.16f, Coat.Tooth, -1, new Bone3(0, 0, 1), 0, 1, -2, 2);
                on.Limb(was + way * 1.3f + a * 0.16f, was + way * 1.36f + a * 0.17f, 0.1f, 0.08f, Coat.Mouth, -1, new Bone3(0, 0, 1), 0, 1, -2, 2);
                for (int i = 0; i < 7; i++)
                {
                    float turn = i * 0.898f + head, far = 0.5f + 0.34f * ((i * 5 + head) % 7) / 6f;
                    var rim = a * MathF.Cos(turn) + b * MathF.Sin(turn);
                    on.Limb(was + way * 0.2f + rim * (wide * 0.86f), was + rim * (wide * 0.9f + 0.3f * far) + way * (0.25f + far), 0.22f, 0.04f, Coat.Hide, -1, rim, 0, 1, -2, 1.5f);
                }
                Last.Head[head] = Last.Mouth[head] = was;
                Last.Look[head] = way;
                return;
            }
            // Growing again, the head comes at the end of what there is of its neck.
            if (grown < 0.999f) skull = was + HeadWay(0.3f, 0, 0);
            Mask(on, head, skull, HeadWay, pose[HydraJoint.Jaw, head], 0.45f + 0.55f * grown, on.Look.Lid(head));
        }

        // The teeth down one side of its upper jaw and of its lower: how far forward each stands, and how long it is. A great
        // fang near its nose, another below it, and small ones apart from each other.
        static readonly float[] Fangs = { 0.5f, 0.15f, 0.68f, 0.11f, 0.86f, 0.23f, 1.03f, 0.12f, 1.24f, 0.36f }, Tusks = { 0.6f, 0.12f, 0.92f, 0.13f, 1.1f, 0.27f };

        // A head: a long wedge with a blunt nose, its bridge between two ridges, brows that overhang its eyes, the muscle of
        // its jaw standing out behind them. The fierce one, the sly one and the drowsy one are told by their brows and lids.
        static void Mask(Canvas on, int head, Bone3 skull, Func<float, float, float, Bone3> way, float jaw, float size, float lids)
        {
            byte own = NeckMass(head);
            on.Mass = own; on.Melt = 5; on.Grain = Smooth; on.Glint = 0.03f;
            Bone3 At(float a, float s, float u) => skull + way(a, s, u) * size;
            Bone3 up = way(0, 0, 1);
            void Bit(Bone3 a, Bone3 b, float ra, float rb, Coat coat, float from = 0, float to = 1, float near = 0) => on.Limb(a, b, ra * Skull * size, rb * Skull * size, coat, head, up, from, to, -2, near);
            float open = jaw * Deg;
            Bone3 Jaw(float a, float s, float u)
            {
                float c = MathF.Cos(-open), n = MathF.Sin(-open), x = a + 0.15f, z = u + 0.1f;
                return At(-0.15f + x * c - z * n, s, -0.1f + x * n + z * c);
            }
            // The skull, and the muzzle out of it, narrower and flat on top.
            Bit(At(-0.26f, 0, 0.08f), At(0.34f, 0, 0.1f), 0.5f, 0.42f, Coat.Skull, 0, 0.9f);
            Bit(At(0.3f, 0, 0.04f), At(1.38f, 0, -0.07f), 0.38f, 0.2f, Coat.Skull, 0.9f, 2.2f);
            for (int s = -1; s <= 1; s += 2)
            {
                on.Melt = 2;
                Bit(At(0.55f, s * 0.24f, 0.2f), At(1.3f, s * 0.15f, 0.02f), 0.13f, 0.09f, Coat.Hide);
                // A nostril in a knob of its own.
                Bit(At(1.32f, s * 0.13f, 0.07f), At(1.46f, s * 0.14f, -0.02f), 0.13f, 0.1f, Coat.Hide);
                on.Mass = 0; on.Glint = -0.5f;
                Bit(At(1.48f, s * 0.2f, 0.05f), At(1.42f, s * 0.23f, 0.07f), 0.05f, 0.04f, Coat.Hide, 0, 1, 1.6f);
                on.Mass = own; on.Glint = 0.03f; on.Melt = 4;
                // The muscle of its jaw, and the corner of the jaw behind it.
                Bit(At(0.1f, s * 0.36f, -0.02f), At(-0.24f, s * 0.42f, -0.28f), 0.2f, 0.25f, Coat.Hide);
            }
            // The jaw: deep at its corner, straight to a blunt chin.
            on.Melt = 3; on.Glint = -0.02f;
            Bit(Jaw(-0.2f, 0, -0.28f), Jaw(0.5f, 0, -0.35f), 0.36f, 0.22f, Coat.Hide);
            Bit(Jaw(0.45f, 0, -0.35f), Jaw(1.2f, 0, -0.33f), 0.22f, 0.16f, Coat.Hide);
            on.Mass = 0; on.Glint = 0;
            if (jaw > 5)
            {
                float gape = MathF.Min(1, jaw / 26);
                // Deep in it is dark; a tongue lies in it, and skin is drawn from jaw to jaw at its corner.
                on.Glint = -0.4f;
                Bit(Bone3.Lerp(At(0.2f, 0, -0.2f), Jaw(0.2f, 0, -0.1f), 0.5f), Bone3.Lerp(At(1.18f, 0, -0.18f), Jaw(1.08f, 0, -0.14f), 0.5f), 0.34f, 0.19f, Coat.Mouth);
                on.Glint = 0.1f;
                Bit(Jaw(0.35f, 0, -0.08f), Jaw(1.0f, 0, -0.1f), 0.17f, 0.11f, Coat.Mouth, 0, 1, 1.5f);
                on.Glint = 0;
                for (int s = -1; s <= 1; s += 2)
                {
                    for (int i = 0; i < Fangs.Length; i += 2)
                    {
                        float a = Fangs[i], long_ = Fangs[i + 1] * (0.65f + 0.35f * gape), w = 0.4f - a * 0.15f;
                        Bit(At(a, s * w, -0.17f), At(a - 0.2f * long_, s * w, -0.19f - long_), long_ > 0.2f ? 0.08f : 0.05f, 0.015f, Coat.Tooth, 0, 1, 1.5f);
                    }
                    for (int i = 0; i < Tusks.Length; i += 2)
                    {
                        float a = Tusks[i], long_ = Tusks[i + 1] * (0.5f + 0.5f * gape), w = 0.33f - a * 0.12f;
                        Bit(Jaw(a, s * w, -0.2f), Jaw(a - 0.2f * long_, s * w, -0.18f + long_), long_ > 0.2f ? 0.075f : 0.05f, 0.015f, Coat.Tooth, 0, 1, 1.2f);
                    }
                }
            }
            // The line of its shut mouth.
            else for (int s = -1; s <= 1; s += 2)
            {
                on.Glint = -0.4f;
                Bit(At(0.2f, s * 0.38f, -0.2f), At(1.4f, s * 0.22f, -0.2f), 0.04f, 0.04f, Coat.Hide, 0, 1, 2);
                on.Glint = 0;
            }
            // The fierce one's horns are the longest, the drowsy one's the shortest; its lids hang over its eyes.
            float horn = head == 0 ? 1.12f : head == 1 ? 1 : 0.86f;
            bool shut = lids > 0.7f;
            for (int s = -1; s <= 1; s += 2)
            {
                // A knob of hide, and the horn out of it: back, out, and up in one bow.
                on.Mass = own; on.Melt = 4;
                Bit(At(-0.1f, s * 0.3f, 0.3f), At(-0.36f, s * 0.44f, 0.46f), 0.2f, 0.17f, Coat.Hide);
                on.Mass = 0;
                Bone3 h0 = At(-0.3f, s * 0.38f, 0.42f), h1 = At(-0.62f, s * 0.62f, 0.42f + 0.38f * horn), h2 = At(-0.86f, s * 0.74f, 0.42f + 0.78f * horn), h3 = At(-0.92f, s * 0.72f, 0.42f + 1.14f * horn), h4 = At(-0.84f, s * 0.62f, 0.42f + 1.46f * horn);
                Bit(h0, h1, 0.2f, 0.16f, Coat.Horn, 0, 0.6f);
                Bit(h1, h2, 0.16f, 0.115f, Coat.Horn, 0.6f, 1.1f);
                Bit(h2, h3, 0.115f, 0.07f, Coat.Horn, 1.1f, 1.5f);
                Bit(h3, h4, 0.07f, 0.025f, Coat.Horn, 1.5f, 1.9f);
                // Spikes behind its jaw, each a size of its own.
                for (int i = 0; i < 2; i++)
                {
                    float long_ = (i == 0 ? 0.42f : 0.26f) * horn;
                    Bit(At(-0.36f, s * 0.46f, -0.04f - i * 0.26f), At(-0.36f - long_, s * (0.5f + long_ * 0.5f), 0.04f - i * 0.32f), 0.1f, 0.02f, Coat.Horn, 0, 0.8f);
                }
                // The eye: a narrow slit in a black hollow, low toward its nose, cut off flat by the brow that hangs over it.
                float tilt = head == 0 ? 0.11f : head == 1 ? 0.085f : 0.04f;
                on.Glint = -0.5f;
                Bit(At(0.26f, s * 0.42f, 0.19f), At(0.62f, s * 0.38f, 0.12f), 0.17f, 0.13f, Coat.Hide, 0, 1, 1.4f);
                on.Glint = 0;
                if (shut)
                {
                    on.Glint = 0.1f;
                    Bit(At(0.36f, s * 0.44f, 0.18f), At(0.54f, s * 0.42f, 0.14f), 0.14f, 0.12f, Coat.Hide, 0, 1, 2.0f);
                    on.Glint = 0;
                    Bit(At(0.28f, s * 0.58f, 0.11f), At(0.64f, s * 0.54f, 0.07f), 0.03f, 0.03f, Coat.Pupil, 0, 1, 3.4f);
                }
                else
                {
                    Bit(At(0.27f, s * 0.49f, 0.18f + tilt * 0.7f), At(0.61f, s * 0.44f, 0.14f - tilt * 0.6f), 0.078f, 0.05f, Coat.Eye, 0, 1, 2.6f);
                    Bit(At(0.47f, s * 0.53f, 0.2f), At(0.47f, s * 0.53f, 0.07f), 0.024f, 0.024f, Coat.Pupil, 0, 1, 3.4f);
                }
                // Its brow; the drowsy one's lid hangs half over the eye.
                float lid = (head == 2 ? 0.27f : 0.3f) - 0.1f * MathF.Min(1, lids);
                on.Mass = own; on.Melt = 2; on.Glint = 0.12f;
                Bit(At(0.1f, s * 0.4f, lid + 0.05f + tilt), At(0.76f, s * 0.3f, lid - tilt), 0.12f, 0.075f, Coat.Hide, 0, 1, 3.0f);
                on.Glint = 0;
            }
            Last.Head[head] = skull;
            Last.Mouth[head] = Bone3.Lerp(At(1.4f, 0, -0.2f), Jaw(1.3f, 0, -0.2f), 0.5f);
            Last.Look[head] = way(1, 0, 0);
        }

        static void Wake(Canvas on, HydraPose pose, Bone3 haunch, float pitch, float bend)
        {
            const int Links = 18;
            const float Long = 0.5f;
            float yaw = MathF.PI + pose[HydraJoint.TailRoot] * Deg - bend * 0.5f, dip = -20 * Deg - pitch * 0.6f + pose[HydraJoint.TailLift] * Deg;
            var at = haunch + new Bone3(-0.4f, 0, -0.02f);
            float Thick(float t) => 0.86f * MathF.Pow(1 - t, 1.2f) + 0.07f;
            on.Mass = TrunkMass; on.Grain = Scutes; on.Glint = 0;
            for (int i = 0; i < Links; i++)
            {
                float t = i / (float)Links, next = (i + 1f) / Links;
                on.Melt = i < 3 ? 14 : 8;
                var way = new Bone3(MathF.Cos(yaw) * MathF.Cos(dip), MathF.Sin(yaw) * MathF.Cos(dip), MathF.Sin(dip));
                var to = at + way * Long;
                float r0 = Thick(t), r1 = Thick(next);
                if (to.Z < r1 * 0.9f && !on.Look.Sunk && pose[HydraJoint.Up] < 0.5f) to = new Bone3(to.X, to.Y, r1 * 0.9f);
                on.Limb(at, to, r0, r1, Coat.Tail, -1, new Bone3(0, 0, 1), i * 0.5f, i * 0.5f + 0.5f, -0.46f);
                if (i < Links - 2) Blade(on, at, to + (to - at) * 0.3f, new Bone3(0, 0, 1), (r0 + r1) / 2, 0.78f - 0.5f * t, i + 1, 1);
                at = to;
                yaw += (pose[HydraJoint.TailOn] / Links + pose[HydraJoint.TailCurl] * MathF.Max(0, t - 0.5f) * 1.8f) * Deg;
                dip += (20 * Deg + pose[HydraJoint.TailLift] * -0.5f * Deg) / 6 * (i < 6 ? 1 : 0.3f);
            }
            Last.TailTip = at;
        }

        static void Stride(Canvas on, HydraPose pose, int leg, Bone3 root, Func<Bone3, Bone3> trunk)
        {
            bool fore = leg < 2;
            float side = leg % 2 == 0 ? 1 : -1;
            var j = HydraJoint.FootA0 + leg * 3;
            var hip = trunk(Shoulders[leg]);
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
            byte own = LegMass(leg);
            on.Mass = (byte)(own | TrunkMass); on.Far = on.AwayOf(side); on.Melt = 14; on.Glint = 0; on.Grain = Scales;
            if (fore)
            {
                var elbow = Knee(1.05f, 1.02f, new Bone3(-0.6f, side * 0.9f, 0.2f));
                on.Muscle(trunk(new Bone3(0.75f, side * 0.62f, 2.35f)), hip, 0.5f, 0.6f, 0.05f, 0.5f, Coat.Hide, -1, out_, 0, 1);
                on.Muscle(hip, elbow, 0.62f, 0.36f, 0.1f, 0.35f, Coat.Thigh, -1, out_, 0, 1);
                on.Mass = own; on.Melt = 6; on.Grain = Smooth;
                on.Muscle(elbow, ankle, 0.38f, 0.22f, 0.09f, 0.28f, Coat.Thigh, -1, out_, 1, 2);
            }
            else
            {
                var knee = Knee(1.08f, 1.05f, new Bone3(0.7f, side * 0.9f, 0.2f));
                on.Muscle(trunk(new Bone3(-2.6f, side * 0.4f, 2.05f)), hip, 0.55f, 0.74f, 0.05f, 0.5f, Coat.Hide, -1, out_, 0, 1);
                on.Muscle(hip, knee, 0.8f, 0.44f, 0.12f, 0.35f, Coat.Thigh, -1, out_, 0, 1);
                on.Mass = own; on.Melt = 6; on.Grain = Smooth;
                on.Muscle(knee, ankle, 0.42f, 0.2f, 0.1f, 0.3f, Coat.Thigh, -1, out_, 1, 2);
            }
            on.Melt = 4;
            on.Limb(ankle, foot + new Bone3(0.08f, 0, 0.2f), 0.24f, 0.27f, Coat.Hide, -1, up, 2, 2.6f);
            for (int toe = -1; toe <= 1; toe++)
            {
                // A toe: flat to its knuckle, then down, and the claw curved out of it.
                on.Mass = own; on.Melt = 3;
                Bone3 from = foot + new Bone3(0.15f, toe * 0.16f, 0.2f), knuckle = foot + new Bone3(0.46f - 0.06f * lifted, toe * 0.33f, 0.24f - 0.12f * lifted), end = foot + new Bone3(0.68f - 0.1f * lifted, toe * 0.45f, 0.12f - 0.25f * lifted);
                on.Limb(from, knuckle, 0.18f, 0.16f, Coat.Hide, -1, up, 2.6f, 3);
                on.Limb(knuckle, end, 0.16f, 0.11f, Coat.Hide, -1, up, 2.6f, 3);
                on.Mass = 0;
                Bone3 bent = end + new Bone3(0.17f, toe * 0.06f, 0.01f - 0.1f * lifted);
                on.Limb(end, bent, 0.11f, 0.08f, Coat.Nail, -1, up, 0, 0.5f, -2, 1);
                on.Limb(bent, bent + new Bone3(0.16f, toe * 0.05f, -0.1f - 0.12f * lifted), 0.08f, 0.025f, Coat.Nail, -1, up, 0.5f, 1, -2, 1);
            }
            on.Mass = TrunkMass; on.Far = 0;
            Last.Feet[leg] = foot;
        }
    }
}
