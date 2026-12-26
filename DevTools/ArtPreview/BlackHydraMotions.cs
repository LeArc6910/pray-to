using System;
using System.IO;

namespace Game.Client
{
    // The black hydra (EB9, BlackHydraArt): at rest from eight sides (hydra_look.png) and with its necks cut and grown (hydra_heads.png).
    static partial class Motions
    {
        public static bool BlackHydra(string folder, string only)
        {
            Directory.CreateDirectory(folder);
            if (only == null || only == "look") HydraLooks(folder);
            return true;
        }

        static void HydraLooks(string folder)
        {
            const int w = BlackHydraArt.Width, h = BlackHydraArt.Height;
            var sheet = new PixelImage(w * 4, h * 2);
            sheet.Fill(0, 0, sheet.Width, sheet.Height, new Rgba(216, 218, 220));
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 8; i++) sheet.Draw(BlackHydraArt.Draw(HydraPose.Stand(), DragonSides[i] * MathF.PI / 180, HydraLook.Whole), i % 4 * w, (1 - i / 4) * h);
            Console.WriteLine("hydra: " + watch.ElapsedMilliseconds / 8 + " ms a picture");
            Png.Save(sheet, Path.Combine(folder, "hydra_look.png"));
            sheet.Fill(0, 0, sheet.Width, sheet.Height, new Rgba(92, 96, 104));
            var rope = HydraPose.Stand();
            rope[HydraJoint.Twist] = 1;
            for (int i = 0; i < 3; i++)
            {
                rope[HydraJoint.HeadAhead, i] = 7.4f;
                rope[HydraJoint.HeadSide, i] = (1 - i) * 1.2f;
                rope[HydraJoint.HeadUp, i] = 1.6f;
                rope[HydraJoint.HeadYaw, i] = (1 - i) * 12;
            }
            var sunk = HydraPose.Stand();
            sunk[HydraJoint.Up] = -1.6f;
            HydraLook Look(int gone, float one, float two, float water, bool sinks) => new HydraLook { Gone = gone, Lit = water > 0.5f ? 1 << 1 : 0, Grown0 = one, Grown1 = 1, Grown2 = two, Water0 = water, Water1 = water, Water2 = water, Glow = water, Sunk = sinks };
            var shown = new (HydraPose Pose, HydraLook Look)[]
            {
                (HydraPose.Stand(), Look(2, 1, 1, 0, false)), (HydraPose.Stand(), Look(5, 1, 1, 0, false)), (HydraPose.Stand(), Look(0, 0.4f, 0.75f, 0, false)), (rope, Look(0, 1, 1, 0.6f, false)),
            };
            for (int i = 0; i < 8; i++)
            {
                var (pose, look) = i == 6 ? (sunk, Look(0, 1, 1, 1, true)) : shown[i % 4];
                sheet.Draw(BlackHydraArt.Draw(pose, (i < 4 ? -45 : 0) * MathF.PI / 180, look), i % 4 * w, (1 - i / 4) * h);
            }
            Png.Save(sheet, Path.Combine(folder, "hydra_heads.png"));
        }
    }
}
