using System;

namespace Game.Client
{
    // The dragon's flesh on its bones (the look trial, Docs/RedDragon.md 9): the same bones, joints and places as in
    // RedDragonArt.Rig.cs, but with muscles that swell and thin along them, a deep breast and a drawn-in waist, brows and
    // a square jaw, spines of every size, and wings whose skin runs down its flanks.
    static partial class RedDragonArt
    {
        static void Embody(Canvas on, DragonPose pose)
        {
            var root = new Bone3(pose[Joint.Ahead], pose[Joint.Aside], pose[Joint.Up]);
            float pitch = pose[Joint.Pitch] * Deg, roll = pose[Joint.Roll] * Deg, bend = pose[Joint.Bend] * Deg;
            var middle = new Bone3(-0.4f, 0, 2.3f);
            Bone3 Trunk(Bone3 at)
            {
                var from = Lean(at - middle, roll);
                from = Tip(from, pitch);
                from = Turn(from, bend * (from.X > 0 ? 0.5f : -0.5f) * MathF.Min(1, MathF.Abs(from.X) / 2));
                return root + middle + from;
            }
            Bone3 At(float x, float y, float z) => Trunk(new Bone3(x, y, z));
            float breath = pose[Joint.Breath] * 0.09f;
            var back = Lean(Tip(new Bone3(0, 0, 1), pitch), roll);
            var haunch = At(-2.3f, 0, 2.2f);

            // Laid down on its breast, its plates are under it.
            float laid = Math.Clamp((At(2.05f, 0, 2.75f).Z - root.Z - pose[Joint.HeadUp]) * 1.1f + 0.1f, 0, 1) * 0.5f;
            // The trunk: deep at the breast, drawn in at the waist, broad again at its haunches.
            on.Before = Math.Clamp(Bone3.Dot((At(1, 0, 0) - At(0, 0, 0)).Unit, on.Eye) * 1.6f - 0.35f, 0, 1);
            on.Mass = 1; on.Far = 0; on.Melt = 14; on.Scales = Scaled.Great;
            on.Muscle(At(1.55f, 0, 2.42f), At(0.2f, 0, 2.38f), 1.2f + breath, 1.0f + breath * 0.8f, 0.04f, 0.4f, Coat.Hide, 6, back, 8.6f, 9.9f, 0.06f - laid);
            on.Muscle(At(0.2f, 0, 2.38f), haunch, 1.0f + breath * 0.8f, 0.9f, -0.1f, 0.55f, Coat.Hide, 7, back, 9.9f, 12.4f, 0.06f - laid);
            on.Muscle(At(2.1f, 0, 2.2f), At(0.7f, 0, 1.95f), 0.86f + breath, 0.72f + breath, 0.05f, 0.4f, Coat.Hide, 6, back, 8.2f, 9.5f, 0.06f - laid);

            // The neck, thick where it leaves the breast and thin only behind its jaw.
            float headPitch = pose[Joint.HeadPitch] * Deg, headYaw = pose[Joint.HeadYaw] * Deg, headRoll = pose[Joint.HeadRoll] * Deg;
            Bone3 HeadWay(float a, float s, float u) => Turn(Tip(Lean(new Bone3(a, s, u) * Skull, headRoll), headPitch), headYaw);
            var skull = root + new Bone3(pose[Joint.HeadAhead], pose[Joint.HeadSide], pose[Joint.HeadUp]);
            var nape = At(2.05f, 0, 2.75f);
            var headBack = HeadWay(-1, 0, 0);
            float reach = (skull - nape).Length;
            var c1 = nape + (Tip(new Bone3(0.86f, 0, 0.5f), pitch) * (reach * 0.5f));
            var c2 = skull + headBack * (reach * 0.36f) + new Bone3(0, 0, reach * -0.16f);
            const int Rings = 8;
            Bone3 Neck(float t)
            {
                float k = 1 - t;
                return nape * (k * k * k) + c1 * (3 * k * k * t) + c2 * (3 * k * t * t) + (skull + headBack * 0.35f) * (t * t * t);
            }
            float Thick(float t) => 0.47f + 0.61f * MathF.Pow(1 - t, 1.35f) + 0.05f * MathF.Max(0, MathF.Sin((t - 0.6f) * 7.8f));
            on.Scales = Scaled.Row;
            var was = nape;
            var ridge = back;
            for (int i = 0; i < Rings; i++)
            {
                float t0 = i / (float)Rings, t1 = (i + 1f) / Rings;
                var next = Neck(t1);
                var way = (next - was).Unit;
                // Each link's back is the last one's, turned only as far as the neck has bent.
                var spine = Bone3.Cross(way, Bone3.Cross(ridge, way)).Unit;
                ridge = spine;
                // Laid down, its throat stays under it and the spines at the bend lie back.
                float r0 = Thick(t0), r1 = Thick(t1), sunk = Math.Clamp(way.Z * -1.6f, 0, 1);
                on.Limb(was, next, r0 + breath * (1 - t0), r1, Coat.Hide, 5, spine, 7.2f - 6.4f * t0, 7.2f - 6.4f * t1, 0.08f - MathF.Max(0.34f * sunk, laid * 1.4f * (1 - t0)) - 0.12f * MathF.Max(0, Bone3.Dot(spine, on.Eye)));
                if (i > 0) Blade(on, Bone3.Lerp(was, next, -0.5f), Bone3.Lerp(was, next, 1.25f), spine, (r0 + r1) / 2, (0.98f - 0.2f * t0) * (1 - 0.6f * sunk), i, 5, -1);
                was = next;
            }
            // The muscles that carry it, from its withers up its sides.
            on.Scales = Scaled.Bare;
            for (int s = -1; s <= 1; s += 2)
            {
                on.Muscle(At(0.7f, s * 0.5f, 3.0f), Neck(0.36f) + back * 0.2f, 0.52f, 0.42f, 0.08f, 0.4f, Coat.Hide, 6, back, 8.2f, 5.6f, -2, -3);
            }
            on.Scales = Scaled.Bare;
            Mask(on, skull, HeadWay, pose[Joint.Jaw]);

            on.Mass = 1; on.Far = 0; on.Melt = 14;
            for (int i = 0; i < 7; i++)
            {
                float t0 = i / 7f, t1 = (i + 1.25f) / 7f;
                Bone3 Ridge(float t) => Bone3.Lerp(At(1.55f, 0, 2.42f), haunch, t);
                Blade(on, Ridge(t0), Ridge(t1), back, 1.2f - 0.34f * t0 - 0.05f * MathF.Sin(t0 * MathF.PI), 0.95f, i, i < 4 ? 6 : 7, 1);
            }

            Trail(on, pose, haunch, pitch, bend);
            for (int leg = 0; leg < 4; leg++) Stride(on, pose, leg, root, Trunk);
            for (int side = 0; side < 2; side++) Pinion(on, pose, side, Trunk, pitch, roll);
            Last.Chest = At(2.7f, 0, 1.5f);
            Last.Back = At(-0.4f, 0, 3.4f);
        }

        static readonly float[] BladeSizes = { 1.0f, 0.62f, 1.18f, 0.55f, 0.86f, 0.7f, 1.1f, 0.5f };

        // A spine of its back: a blade swept toward its tail, a great one and then a small one. `toward`: which end its tail is.
        static void Blade(Canvas on, Bone3 a, Bone3 b, Bone3 back, float thick, float high, int number, int part, int toward)
        {
            bool broken = on.Look.Has(part);
            float size = BladeSizes[number & 7];
            Bone3 fore = toward > 0 ? a : b, rear = toward > 0 ? b : a, along = rear - fore;
            var from = fore + back * (thick * 0.8f);
            var to = Bone3.Lerp(fore, rear, 0.72f + 0.28f * size) + back * (thick * 0.8f);
            var tip = to + back * ((broken ? 0.2f : size) * high) + along * (broken ? 0 : 0.1f + 0.2f * size);
            on.Plate(from, to, tip, Coat.Bony, part, 2.5f);
        }

        // Its head: a wedge with a flat-topped muzzle, heavy brows over its eyes, a square jaw, and cheeks that flare into spikes.
        static void Mask(Canvas on, Bone3 skull, Func<float, float, float, Bone3> way, float jaw)
        {
            bool broken = on.Look.Has(0);
            on.Mass = 2; on.Far = 0; on.Melt = 3f;
            void Bit(Bone3 a, Bone3 b, float ra, float rb, Coat coat, int part, Bone3 back, float from, float to, float belly = -2, float near = 0) => on.Limb(a, b, ra * Skull, rb * Skull, coat, part, back, from, to, belly, near);
            Bone3 At(float a, float s, float u) => skull + way(a, s, u);
            Bone3 up = way(0, 0, 1);
            float open = jaw * Deg;
            // Seen from before, its eyes look out from under its brows and are not lost behind them.
            float ahead = 7 * MathF.Max(0, Bone3.Dot(way(1, 0, 0).Unit, on.Eye));
            Bone3 Jaw(float a, float s, float u)
            {
                float c = MathF.Cos(-open), n = MathF.Sin(-open);
                float x = a + 0.15f, z = u + 0.1f;
                return At(-0.15f + x * c - z * n, s, -0.1f + x * n + z * c);
            }
            // The skull, and the muzzle out of it: narrower, its bridge flat between two ridges, a little hollow before the brows.
            on.Scales = Scaled.Small; on.Glint = 0.03f;
            Bit(At(-0.2f, 0, 0.08f), At(0.4f, 0, 0.1f), 0.58f, 0.44f, Coat.Hide, 0, up, 1.6f, 0.6f);
            on.Scales = Scaled.Bare;
            Bit(At(0.3f, 0, 0.02f), At(1.42f, 0, -0.04f), 0.45f, 0.24f, Coat.Hide, 0, up, 0.3f, 0);
            for (int s = -1; s <= 1; s += 2)
            {
                // The bridge's ridge down to the nostril, sharp enough to throw the side of the muzzle into the dark.
                on.Melt = 1.6f; on.Glint = 0.1f;
                Bit(At(0.62f, s * 0.24f, 0.24f), At(1.36f, s * 0.17f, 0.1f), 0.12f, 0.09f, Coat.Hide, 0, up, 0, 0.5f);
                // The nose stands up over its nostrils.
                Bit(At(1.36f, s * 0.14f, 0.16f), At(1.56f, s * 0.15f, 0.06f), 0.15f, 0.12f, Coat.Hide, 0, up, 0, 0.2f);
                on.Glint = -0.4f; on.Mass = 0;
                Bit(At(1.4f, s * 0.25f, 0.21f), At(1.53f, s * 0.27f, 0.13f), 0.05f, 0.08f, Coat.Dark, -1, up, 0, 0.2f, -2, 2);
                on.Mass = 2;
                // The upper lip, which rolls out over its teeth.
                on.Glint = 0.12f;
                Bit(At(0.5f, s * 0.37f, -0.13f), At(1.5f, s * 0.2f, -0.14f), 0.09f, 0.08f, Coat.Hide, 0, up, 0, 0.5f);
                // The cheekbone under its eye, and the corner of its jaw standing out behind.
                on.Glint = 0.14f;
                Bit(At(0.6f, s * 0.4f, -0.08f), At(-0.12f, s * 0.54f, -0.1f), 0.08f, 0.15f, Coat.Hide, 0, up, 0, 0.5f);
                on.Glint = 0.1f; on.Scales = Scaled.Small;
                Bit(At(0.2f, s * 0.38f, -0.3f), At(-0.3f, s * 0.48f, -0.34f), 0.16f, 0.24f, Coat.Hide, 0, up, 0, 0.9f);
                on.Scales = Scaled.Bare;
                on.Glint = 0; on.Mass = 0;
                Bit(At(-0.3f, s * 0.52f, -0.42f), At(-0.78f, s * 0.68f, -0.66f), 0.13f, 0.03f, Coat.Bony, 0, up, 0, 0.6f);
                on.Mass = 2; on.Melt = 3;
            }
            // The jaw: square at its corner, straight to a blunt chin, its lip catching what light there is under the muzzle.
            on.Glint = 0.17f;
            Bit(Jaw(-0.2f, 0, -0.3f), Jaw(0.4f, 0, -0.38f), 0.42f, 0.33f, Coat.Hide, 0, up, 0.6f, 0.3f);
            Bit(Jaw(0.4f, 0, -0.38f), Jaw(1.2f, 0, -0.38f), 0.3f, 0.18f, Coat.Hide, 0, up, 0.3f, 0);
            Bit(Jaw(1.2f, 0, -0.4f), Jaw(1.34f, 0, -0.42f), 0.2f, 0.15f, Coat.Hide, 0, up, 0.3f, 0);
            for (int s = -1; s <= 1; s += 2)
            {
                on.Melt = 1.6f; on.Glint = 0.3f;
                Bit(Jaw(0.3f, s * 0.33f, -0.36f), Jaw(1.3f, s * 0.17f, -0.36f), 0.07f, 0.06f, Coat.Hide, 0, up, 0, 0.5f);
                on.Glint = 0; on.Mass = 0;
                Bit(Jaw(0.92f, s * 0.12f, -0.54f), Jaw(0.68f, s * 0.16f, -0.78f), 0.08f, 0.025f, Coat.Bony, 0, up, 0, 0.5f);
                on.Mass = 2; on.Melt = 3;
            }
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
            // The line of its shut mouth, which climbs to its cheek, and the fangs that stand over its lip.
            else for (int s = -1; s <= 1; s += 2)
            {
                on.Mass = 0; on.Glint = -0.4f;
                Bit(At(1.52f, s * 0.2f, -0.24f), At(0.6f, s * 0.36f, -0.26f), 0.045f, 0.045f, Coat.Dark, -1, up, 0, 1, -2, 2);
                Bit(At(0.6f, s * 0.36f, -0.26f), At(0.12f, s * 0.5f, -0.17f), 0.045f, 0.035f, Coat.Dark, -1, up, 0, 1, -2, 2.6f);
                on.Glint = 0;
                Bit(At(1.32f, s * 0.24f, -0.22f), At(1.3f, s * 0.25f, -0.43f), 0.06f, 0.02f, Coat.Tooth, -1, up, 0, 0.3f, -2, 3);
                Bit(At(1.0f, s * 0.3f, -0.24f), At(0.98f, s * 0.31f, -0.38f), 0.05f, 0.02f, Coat.Tooth, -1, up, 0, 0.3f, -2, 3);
                on.Mass = 2;
            }
            // A crest of three spines down the middle of its brow.
            on.Mass = 0;
            for (int i = 0; i < 3; i++)
            {
                float size = broken ? 0.4f : i == 1 ? 1.2f : 0.8f;
                Bit(At(0.26f - i * 0.3f, 0, 0.5f + i * 0.05f), At(0.06f - i * 0.3f - 0.14f * size, 0, 0.6f + i * 0.05f + 0.3f * size), 0.11f, 0.03f, Coat.Bony, 0, up, 0, 0.5f);
            }
            on.Mass = 2;
            for (int s = -1; s <= 1; s += 2)
            {
                on.Mass = 0;
                // The horns: back and up in one long bow. Broken, one is a stump and the other is short.
                Bone3 h0 = At(-0.25f, s * 0.32f, 0.44f), h1 = At(-0.85f, s * 0.54f, 0.78f), h2 = At(-1.42f, s * 0.68f, 1.22f), h3 = At(-1.78f, s * 0.68f, 1.78f), h4 = At(-1.88f, s * 0.58f, 2.3f);
                Bit(h0, h1, 0.26f, 0.215f, Coat.Bony, 0, up, 0, 0.8f);
                if (!broken || s > 0) Bit(h1, h2, 0.215f, broken ? 0.17f : 0.155f, Coat.Bony, 0, up, 0.8f, 1.6f);
                if (!broken) { Bit(h2, h3, 0.155f, 0.095f, Coat.Bony, 0, up, 1.6f, 2.3f); Bit(h3, h4, 0.095f, 0.035f, Coat.Bony, 0, up, 2.3f, 2.9f); }
                // The spikes behind its jaw, each a size of its own.
                for (int i = 0; i < 3; i++)
                {
                    float size = i == 0 ? 1.15f : i == 1 ? 0.7f : 0.95f;
                    var root = At(-0.3f + i * 0.02f, s * 0.48f, 0.16f - i * 0.23f);
                    Bit(root, root + way((-0.66f + 0.1f * i) * size, s * 0.32f * size, (0.16f - i * 0.2f) * size), 0.13f, 0.03f, Coat.Bony, 0, up, 0, 0.6f);
                }
                on.Mass = 2;
                // The eye: a slit falling toward its nose in a black hollow, under a brow that comes down over it and runs back to a point.
                on.Mass = 0; on.Glint = -0.4f;
                Bit(At(0.1f, s * 0.44f, 0.24f), At(0.8f, s * 0.36f, -0.03f), 0.16f, 0.07f, Coat.Dark, -1, up, 0, 0.3f, -2, 1.6f + ahead);
                on.Glint = 0;
                Bit(At(0.2f, s * 0.47f, 0.24f), At(0.68f, s * 0.42f, 0), 0.07f, 0.035f, Coat.Star, -1, up, 0, 1, -2, 3 + ahead);
                on.Mass = 2; on.Glint = 0.14f;
                Bit(At(0.94f, s * 0.29f, 0.1f), At(0.14f, s * 0.47f, 0.47f), 0.07f, 0.12f, Coat.Hide, 0, up, 0, 0.3f, -2, 3.2f);
                on.Glint = 0;
                on.Mass = 0;
                Bit(At(0.3f, s * 0.46f, 0.42f), At(-0.2f, s * 0.68f, 0.7f), 0.15f, 0.03f, Coat.Bony, 0, up, 0, 0.5f, -2, 2.4f);
            }
            Last.Head = skull;
            Last.Mouth = Bone3.Lerp(At(1.5f, 0, -0.2f), Jaw(1.4f, 0, -0.2f), 0.5f);
            Last.Look = way(1, 0, 0);
        }

        static void Trail(Canvas on, DragonPose pose, Bone3 haunch, float pitch, float bend)
        {
            const int Links = 17;
            const float Long = 0.52f;
            bool broken = on.Look.Has(8);
            float yaw = MathF.PI + pose[Joint.TailRoot] * Deg - bend * 0.5f, dip = -26 * Deg - pitch * 0.6f + pose[Joint.TailLift] * Deg;
            var at = haunch + new Bone3(-0.4f, 0, -0.02f);
            float Thick(float t) => 0.84f * MathF.Pow(1 - t, 1.2f) + 0.085f;
            for (int i = 0; i < Links; i++)
            {
                float t = i / (float)Links, next = (i + 1f) / Links;
                if (broken && i >= Links - 3) break;
                on.Scales = i < 3 ? Scaled.Great : Scaled.Row;
                var way = new Bone3(MathF.Cos(yaw) * MathF.Cos(dip), MathF.Sin(yaw) * MathF.Cos(dip), MathF.Sin(dip));
                var to = at + way * Long;
                float r0 = Thick(t), r1 = Thick(next);
                if (to.Z < r1 * 0.9f && pose[Joint.Up] < 0.5f) to = new Bone3(to.X, to.Y, r1 * 0.9f);
                on.Limb(at, to, r0, r1, Coat.Hide, i < 4 ? 7 : 8, new Bone3(0, 0, 1), 11.5f + i * 0.6f, 12.1f + i * 0.6f, -0.5f);
                if (i < Links - 2) Blade(on, at, to + (to - at) * 0.35f, new Bone3(0, 0, 1), (r0 + r1) / 2, 0.95f - 0.6f * t, i + 1, i < 4 ? 7 : 8, 1);
                at = to;
                yaw += (pose[Joint.TailOn] / Links + pose[Joint.TailCurl] * MathF.Max(0, t - 0.45f) * 1.6f) * Deg;
                dip += (26 * Deg + pose[Joint.TailLift] * -0.55f * Deg) / 6 * (i < 6 ? 1 : 0.18f);
            }
            if (broken) on.Limb(at, at + new Bone3(-0.05f, 0, 0), 0.24f, 0.2f, Coat.Mouth, -1, new Bone3(0, 0, 1), 0, 1, -2, 2);
            Last.TailTip = at;
        }

        static void Stride(Canvas on, DragonPose pose, int leg, Bone3 root, Func<Bone3, Bone3> trunk)
        {
            bool fore = leg < 2;
            float side = leg % 2 == 0 ? 1 : -1;
            int part = fore ? 1 + leg : -1;
            var j = Joint.FootA0 + leg * 3;
            var stand = Stands[leg];
            var hip = trunk(Shoulders[leg]);
            var foot = new Bone3(stand.X + pose[j], stand.Y + side * pose[j + 1], MathF.Max(0, stand.Z + pose[j + 2]));
            if (pose[Joint.Up] > 0.5f) foot = foot + root;
            float lifted = MathF.Min(1, foot.Z * 1.2f);
            var up = new Bone3(0, 0, 1);
            Bone3 ankle = foot + new Bone3(fore ? -0.18f : -0.5f - 0.1f * lifted, 0, fore ? 0.42f : 0.7f);
            Bone3 Knee(Bone3 a, Bone3 b, float la, float lb, Bone3 bent)
            {
                var line = b - a;
                float d = MathF.Min(line.Length, (la + lb) * 0.985f), along = (la * la - lb * lb + d * d) / (2 * d);
                float off = MathF.Sqrt(MathF.Max(0, la * la - along * along));
                var way = line.Unit;
                var aside = (bent - way * Bone3.Dot(bent, way)).Unit;
                return a + way * along + aside * off;
            }
            on.Mass = 1; on.Far = on.AwayOf(side); on.Melt = 14;
            var outer = new Bone3(0.3f, side, 0.2f);
            if (fore)
            {
                var elbow = Knee(hip, ankle, 1.2f, 1.25f, new Bone3(-1, side * 0.35f, 0.1f));
                // The shoulder blade under its hide, the shoulder's muscle over the upper arm, and the one behind it.
                on.Scales = Scaled.Great;
                var top = trunk(new Bone3(0.95f, side * 0.62f, 3.0f));
                float blade = (hip - top).Length, arm = (elbow - hip).Length;
                on.Muscle(top, hip, 0.42f, 0.66f, 0.06f, 0.5f, Coat.Hide, 6, outer, 0, blade);
                on.Muscle(hip, elbow, 0.72f, 0.36f, 0.06f, 0.3f, Coat.Hide, 6, outer, blade, blade + arm);
                on.Scales = Scaled.Bare;
                on.Muscle(trunk(new Bone3(0.85f, side * 0.86f, 2.2f)), elbow, 0.46f, 0.3f, 0.05f, 0.5f, Coat.Hide, -1, outer, 0, 1);
                on.Melt = 6; on.Scales = Scaled.Small;
                on.Muscle(elbow, ankle, 0.37f, 0.25f, 0.09f, 0.28f, Coat.Hide, part, outer, 1, 2);
            }
            else
            {
                var knee = Knee(hip, ankle, 1.12f, 1.15f, new Bone3(1, side * 0.3f, 0.1f));
                outer = new Bone3(0.2f, side, 0.3f);
                // The haunch, the great muscle of its thigh, and the thin shank under it.
                on.Scales = Scaled.Great;
                on.Muscle(trunk(new Bone3(-2.55f, side * 0.4f, 2.5f)), hip, 0.6f, 0.8f, 0.04f, 0.5f, Coat.Hide, 7, outer, 10.6f, 11.4f);
                on.Muscle(hip, knee, 0.86f, 0.42f, 0.1f, 0.32f, Coat.Hide, 7, outer, 11.4f, 12.4f);
                on.Melt = 6; on.Scales = Scaled.Small;
                on.Muscle(knee, ankle, 0.42f, 0.2f, 0.1f, 0.3f, Coat.Hide, -1, outer, 1, 2);
                on.Limb(ankle + new Bone3(-0.07f, 0, 0.06f), ankle, 0.2f, 0.24f, Coat.Hide, -1, outer, 2, 2.1f);
            }
            bool blunt = part >= 0 && on.Look.Has(part);
            on.Limb(ankle, foot + new Bone3(0.1f, 0, 0.24f), fore ? 0.29f : 0.25f, 0.31f, Coat.Hide, part, up, 2, 2.6f);
            on.Melt = 3;
            for (int toe = -1; toe <= 1; toe++)
            {
                var knuckle = foot + new Bone3(0.3f, toe * 0.25f, 0.23f);
                var end = foot + new Bone3(0.72f - 0.1f * lifted, toe * 0.42f, 0.15f - 0.28f * lifted);
                on.Limb(knuckle, end, 0.2f, 0.15f, Coat.Hide, part, up, 2.6f, 3);
                on.Limb(end, end + new Bone3(blunt ? 0.12f : 0.42f, toe * 0.1f, -0.07f - 0.22f * lifted), 0.14f, blunt ? 0.11f : 0.035f, Coat.Nail, part, up, 0, 0.5f, -2, 1);
            }
            on.Far = 0;
            Last.Feet[leg] = foot;
        }

        static void Pinion(Canvas on, DragonPose pose, int side, Func<Bone3, Bone3> trunk, float pitch, float roll)
        {
            float s = side == 0 ? 1 : -1;
            int part = 3 + side;
            bool broken = on.Look.Has(part);
            float up = pose[Joint.WingUp0 + side * 3], sweep = pose[Joint.WingBack0 + side * 3], open = pose[Joint.WingOpen0 + side * 3];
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
            on.Far = on.AwayOf(s) * 0.8f;
            // The arm grows out of its back by two muscles, one from its withers and one from behind them.
            on.Mass = 1; on.Melt = 14; on.Scales = Scaled.Bare;
            on.Muscle(trunk(new Bone3(1.45f, s * 0.5f, 2.95f)), Bone3.Lerp(shoulder, elbow, 0.4f), 0.5f, 0.27f, 0.02f, 0.4f, Coat.Hide, part, spine, 0, 0.6f, -2, 0.5f);
            on.Muscle(trunk(new Bone3(0.1f, s * 0.55f, 2.95f)), Bone3.Lerp(shoulder, elbow, 0.5f), 0.46f, 0.24f, 0, 0.4f, Coat.Hide, part, spine, 0, 0.6f);
            on.Muscle(shoulder, elbow, 0.38f, 0.2f, 0.06f, 0.3f, Coat.Hide, part, spine, 0, 1.2f, -2, 1);
            on.Mass = (byte)(3 + side); on.Melt = 5;
            on.Muscle(Bone3.Lerp(shoulder, elbow, 0.85f), elbow, 0.2f, 0.23f, 0, 0.4f, Coat.Hide, part, spine, 1.1f, 1.2f, -2, 1);
            on.Muscle(elbow, wrist, 0.22f, 0.15f, 0.06f, 0.25f, Coat.Hide, part, spine, 1.2f, 2.6f, -2, 1);
            on.Limb(wrist, wrist, 0.2f, 0.2f, Coat.Hide, part, spine, 2.6f, 2.6f, -2, 1);
            on.Limb(wrist, wrist + Way(sweep - 80, up + 40) * 0.6f, 0.14f, 0.03f, Coat.Bony, part, spine, 0, 0.6f, -2, 2);
            Bone3 outward = Way(sweep + 14 + 30 * shut, up * 0.6f - 12 - 20 * shut), behind = Way(sweep + 90, -40 - 0.2f * up - fall + 20 * shut);
            var across = Bone3.Cross(outward, on.Eye);
            behind = behind + across * (across.Z * -1.5f * open);
            behind = (behind - outward * Bone3.Dot(behind, outward)).Unit;
            Bone3 last = wrist;
            for (int i = 0; i < 4; i++)
            {
                float a = (FingerShut[i] + (FingerOpen[i] - FingerShut[i]) * open) * Deg, length = FingerLong[i] * (0.86f + 0.14f * open);
                var way = outward * MathF.Cos(a) + behind * MathF.Sin(a);
                var bow = wrist + way * (length * 0.5f) + new Bone3(0, 0, 0.16f * open);
                var tip = wrist + way * length;
                on.Limb(wrist, bow, 0.13f, 0.08f, Coat.Hide, part, spine, 0, 1, -2, 1);
                on.Limb(bow, tip, 0.08f, 0.025f, Coat.Hide, part, spine, 1, 2, -2, 1);
                if (i > 0) on.Web(wrist, last, tip, 0.24f, part, broken, i + side * 5);
                if (i == 0) Last.WingTip[side] = tip;
                last = tip;
            }
            // Its skin runs from the last finger to its hip and up along its flank to the arm: one sail, grown out of its side.
            Bone3 hip = trunk(new Bone3(-1.95f, s * 0.72f, 2.55f)), flank = trunk(new Bone3(-1.0f, s * 0.78f, 2.75f)), rib = trunk(new Bone3(0.1f, s * 0.7f, 3.0f));
            on.Web(wrist, last, elbow, 0, part, broken, 7 + side);
            on.Web(elbow, last, hip, 0.24f, part, false, 9 + side);
            on.Web(elbow, hip, flank, 0, part, false, 11 + side, true);
            on.Web(elbow, flank, rib, 0, part, false, 12 + side, true);
            on.Web(elbow, rib, shoulder, 0, part, false, 13 + side, true);
            on.Mass = 1; on.Far = 0;
            Last.Wrist[side] = wrist;
        }
    }
}
