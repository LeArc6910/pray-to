using System;

namespace Game.Client
{
    // How the hydra looks apart from how it stands: which of its necks are cut, how much of each has grown again, what
    // rises in its throats, which mouth is shut fast.
    struct HydraLook
    {
        // A bit for each head (World.HydraHead's order): cut off, struck and flashing, or its mouth shut for the next wave.
        public int Gone, Lit;
        // How much of a neck that was cut has grown again, 0 to 1 (1 for one never cut).
        public float Grown0, Grown1, Grown2;
        // How far the water has come up each throat, 0 to 1.
        public float Water0, Water1, Water2;
        // How far the lids are down over each head's eyes, 0 to 1.
        public float Lid0, Lid1, Lid2;
        // How angry it is: its marks burn brighter in the later phases.
        public float Glow;
        // It is in the water: nothing of it under the ground is drawn.
        public bool Sunk;
        public bool Has(int head) => (Gone >> head & 1) != 0;
        public float Grown(int head) => head == 0 ? Grown0 : head == 1 ? Grown1 : Grown2;
        public float Water(int head) => head == 0 ? Water0 : head == 1 ? Water1 : Water2;
        public float Lid(int head) => head == 0 ? Lid0 : head == 1 ? Lid1 : Lid2;
        public static HydraLook Whole => new HydraLook { Grown0 = 1, Grown1 = 1, Grown2 = 1 };
    }

    // The black hydra of the lake's bed (EB9, Docs/BlackHydra.md): a lizard on four feet with three heads on long necks,
    // black, with short marks of a pale green all over it. Drawn anew from its bones for whichever way it faces, as the red
    // dragon is (BoneCanvas). How it stands is BlackHydraArt.Rig.cs, how it moves BlackHydraArt.Motion.cs.
    static partial class BlackHydraArt
    {
        public const int Width = 400, Height = 352, Floor = 140;
        public const int BodyHeight = 78;
        const float Px = BoneCanvas<Coat>.Px;

        static readonly Rgba[] Hide = Palette("06080b", "0c1014", "141a1f", "1c2429", "263136", "35464a", "4d6664");
        static readonly Rgba[] Mark = Palette("173a34", "25594b", "3c8268", "58ab86", "76cd9f", "97e6b9", "c6f8d9");
        static readonly Rgba[] Belly = Palette("18352f", "2b574e", "457f70", "67a892", "88ccb1", "a6e4c9", "cdf6e2");
        static readonly Rgba[] Horn = Palette("050709", "0d1214", "182023", "253234", "364a49", "527069", "7ba394");
        static readonly Rgba[] Nail = Palette("4a5652", "76827c", "a2ada5", "c8d1c9", "e2e8e1", "f4f7f2", "ffffff");
        static readonly Rgba[] Mouth = Palette("20060c", "3f0b14", "6a121e", "951d2a", "bb3038", "d95452", "ef8a7c");
        static readonly Rgba[] Water = Palette("0b2a30", "13505a", "1f7f86", "38b1ac", "6bdcc9", "aef5e0", "f0fffa");
        static readonly Rgba[] Flesh = Palette("1a070b", "34101a", "5a1a26", "7e2a35", "9f454a", "bd6c67", "d99a8d");
        static readonly Rgba Edge = Rgba.Hex("020406"), EyeInk = Rgba.Hex("ffe21a"), EyeRim = Rgba.Hex("c98a00"), EyeLit = Rgba.Hex("fff6a0"), Pupil = Rgba.Hex("0a0a06");

        static Rgba[] Palette(params string[] hexes)
        {
            var colors = new Rgba[hexes.Length];
            for (int i = 0; i < hexes.Length; i++) colors[i] = Rgba.Hex(hexes[i]);
            return colors;
        }

        // Neck, Trunk and Thigh are its hide with the marks each carries; Hide has none.
        enum Coat : byte { Hide, Neck, Trunk, Tail, Thigh, Skull, Horn, Nail, Mouth, Tooth, Eye, Pupil, Flesh, Water }

        sealed partial class Canvas : FleshCanvas<Coat>
        {
            public HydraLook Look;
            public Canvas(int width, int height, int floor) : base(width, height, floor, Edge) { }

            public void Begin(float yaw, HydraLook look)
            {
                Begin(yaw);
                Look = look;
                Sunk = look.Sunk;
            }

            static int Step(float tone)
            {
                int step = (int)((tone * 0.72f + 0.14f) * 7);
                return step < 0 ? 0 : step > 6 ? 6 : step;
            }

            // part: the head a dot belongs to, or -1.
            protected override Rgba Paint(Coat coat, int part, float light, float v, float u, float along, bool belly, int x, int y, float thick)
            {
                switch (coat)
                {
                    case Coat.Eye: return light > 0.1f ? EyeInk : EyeRim;
                    case Coat.Pupil: return Pupil;
                    case Coat.Tooth: return Nail[Math.Max(3, Step(light + 0.45f))];
                    case Coat.Nail: return Nail[Math.Max(1, Step(light * 0.8f + 0.42f))];
                    case Coat.Flesh: return Flesh[Step(light * 0.7f + 0.2f)];
                    case Coat.Water: return Water[Step(light * 0.6f + 0.45f)];
                    case Coat.Mouth:
                        return part >= 0 && Look.Water(part) > 0.5f ? Water[Step(light * 0.5f + 0.55f)] : Mouth[Step(light * 0.7f + 0.3f)];
                    case Coat.Horn:
                        float ring = along * 3 - MathF.Floor(along * 3);
                        return Horn[Step(light * 0.8f + (ring < 0.3f ? -0.2f : 0.04f))];
                }
                if (belly)
                {
                    // Its throat and breast: broad pale plates, each with a dark line under it.
                    float band = along * 1.55f - MathF.Floor(along * 1.55f);
                    float tone = light * 0.5f + 0.5f + (band < 0.17f ? -0.5f : band > 0.8f ? 0.1f : 0) - (MathF.Abs(u) > 0.66f ? 0.2f : 0);
                    // What rises in its throat shines through.
                    if (part >= 0 && coat == Coat.Neck && Look.Water(part) > 0 && along < 8.6f * Look.Water(part) && along > 8.6f * Look.Water(part) - 3.2f) return Water[Math.Min(6, Step(tone) + 1)];
                    return Belly[Step(tone)];
                }
                // Dark all over; along its back and sides short marks in rows, longer on the trunk, dots on its legs.
                float shade = light * 0.86f - (v < -0.2f ? 0.16f : 0.02f);
                bool mark = false;
                float side = MathF.Abs(u);
                int left = u < 0 ? 1 : 0;
                switch (coat)
                {
                    case Coat.Neck:
                    {
                        float cell = along * 2.05f + left * 0.5f, row = MathF.Floor(cell), at = cell - row;
                        float inner = 0.34f + 0.16f * PixelNoise.Value((int)row, left, 5), wide = 0.3f + 0.16f * PixelNoise.Value((int)row, left, 6);
                        mark = at > 0.32f && at < 0.62f && side > inner && side < inner + wide && v > -0.35f;
                        break;
                    }
                    case Coat.Tail:
                    {
                        float cell = along * 1.7f, row = MathF.Floor(cell), at = cell - row;
                        mark = at > 0.3f && at < 0.62f && side > 0.42f && side < 0.86f && v > -0.3f && PixelNoise.Value((int)row, left, 7) > 0.12f;
                        break;
                    }
                    case Coat.Trunk:
                    {
                        float cell = along * 1.7f + 0.15f + 0.08f * MathF.Sin(v * 9), row = MathF.Floor(cell), at = cell - row;
                        float from = -0.12f + 0.3f * PixelNoise.Value((int)row, left, 8), to = 0.66f + 0.24f * PixelNoise.Value((int)row, left, 9);
                        mark = at > 0.22f && at < 0.64f && v > from && v < to && side > 0.2f;
                        break;
                    }
                    case Coat.Thigh:
                    {
                        float a = along * 3.1f, b = u * 2.4f;
                        int row = (int)MathF.Floor(a), column = (int)MathF.Floor(b + (row & 1) * 0.5f);
                        float ia = a - row, ib = b + (row & 1) * 0.5f - column;
                        mark = v > -0.1f && ia > 0.25f && ia < 0.72f && ib > 0.2f && ib < 0.62f && PixelNoise.Value(row, column, 10) > 0.36f;
                        break;
                    }
                    case Coat.Skull:
                        mark = side > 0.3f && side < 0.62f && v > 0.1f && v < 0.75f && PixelNoise.Value((int)MathF.Floor(along * 4), left, 12) > 0.45f;
                        shade += 0.05f;
                        break;
                }
                if (mark)
                {
                    int step = Step(light * 0.5f + 0.5f + 0.3f * Look.Glow);
                    return Mark[step];
                }
                // A hide of small scales: here and there one catches the light.
                if (thick > 5 && PixelNoise.Value(x / 2, y / 2, 21) > 0.86f) shade += 0.12f;
                var ink = Hide[Step(shade)];
                if (part >= 0 && (Look.Lit >> part & 1) != 0) ink = ink.Mix(Water[Math.Min(6, Step(light) + 1)], 0.45f);
                return ink;
            }
        }

        static readonly Canvas Easel = new Canvas(Width, Height, Floor);

        // The hydra standing so, facing so (radians, 0 to the right and a quarter turn up the screen).
        public static PixelImage Draw(HydraPose pose, float yaw, HydraLook look, bool white = false, PixelImage into = null)
        {
            into = into ?? new PixelImage(Width, Height);
            into.Wipe();
            Easel.Begin(yaw, look);
            if (Fresh) Embody(Easel, pose); else Build(Easel, pose);
            Easel.End(into, white);
            return into;
        }

        // One neck that has come up by itself, out of a hole of water (HydraMotion.Riser). Its middle is where it comes out of it.
        public const int RiserWidth = 160, RiserHeight = 192, RiserFloor = 40;
        static readonly Canvas RiserEasel = new Canvas(RiserWidth, RiserHeight, RiserFloor);
        static readonly HydraPose RiserPose = HydraPose.Stand();
        // How each holds itself out there: ahead, up, which way its nose points, how its neck bows.
        static readonly float[,] RiserRest = { { 2.2f, 5.2f, -10, 0.7f }, { 1.4f, 6.3f, -18, -1.4f }, { 1.9f, 4.5f, -14, 0.4f } };

        // The head's neck, up 0 (all of it under water) to 1, looking so (radians), its jaws open so (degrees), its throat full so (0 to 1).
        public static PixelImage DrawRiser(int head, float up, float yaw, float jaw, float water, PixelImage into = null)
        {
            into = into ?? new PixelImage(RiserWidth, RiserHeight);
            into.Wipe();
            if (up <= 0.001f) return into;
            var look = HydraLook.Whole;
            look.Sunk = true;
            if (head == 0) look.Water0 = water;
            else if (head == 1) look.Water1 = water;
            else look.Water2 = water;
            var pose = RiserPose;
            float down = (1 - up) * (RiserRest[head, 1] + 2.2f), drawn = 1 - up;
            // It comes up nose first and bends over once it is out.
            pose[HydraJoint.HeadAhead, head] = RiserRest[head, 0] * (0.25f + 0.75f * up) + 0.006f * jaw;
            pose[HydraJoint.HeadSide, head] = 0;
            pose[HydraJoint.HeadUp, head] = RiserRest[head, 1] - down;
            pose[HydraJoint.HeadPitch, head] = RiserRest[head, 2] + 70 * MathF.Min(1, drawn * 1.6f) + jaw * 0.12f;
            pose[HydraJoint.HeadYaw, head] = 0;
            pose[HydraJoint.HeadRoll, head] = 0;
            pose[HydraJoint.Jaw, head] = jaw;
            pose[HydraJoint.Bow, head] = RiserRest[head, 3] * up;
            RiserEasel.Begin(yaw, look);
            var rises = new Bone3(-0.5f, 0, -1.9f - down * 0.4f);
            if (Fresh) Throat(RiserEasel, pose, head, rises, new Bone3(-0.25f, 0, 1), default); else Neck(RiserEasel, pose, head, rises, new Bone3(-0.25f, 0, 1), default);
            RiserEasel.End(into, false);
            return into;
        }
    }
}
