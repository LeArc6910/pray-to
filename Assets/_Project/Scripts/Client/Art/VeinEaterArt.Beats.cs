using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Client
{
    // One blow of the vein eater's on its way, as its mark tells it (WorldView.VeinEater.cs).
    sealed class VeinStroke
    {
        public readonly int Cause, Beat;
        // When its mark showed, and when it lands (seconds, the view's clock).
        public readonly float Shown, Lands;
        public readonly VeinPose Blow;
        // The way he turns for it; none for a blow at his own feet.
        public readonly Vec2 Way;

        public VeinStroke(int cause, int beat, float shown, float lands, VeinPose blow, Vec2 way) =>
            (Cause, Beat, Shown, Lands, Blow, Way) = (cause, beat, shown, lands, blow, way);
    }

    // The vein eater on the beats of his attacks (Docs/Bosses.md, 그룸): the drills up and down again for each, by the ore
    // in him. Iron he brings down with both fists, crystal he stabs out of the floor with the drills, coal he only
    // waits for and stamps as it goes off. And the ore itself: on his back, going round him, and in the veins.
    static partial class VeinEaterArt
    {
        // Longest the drills stay where they struck before they are pulled out for the next.
        const float StaysDown = 0.28f;
        // And how long they stay in the floor when nothing comes after.
        const float PlungeStays = 0.2f;

        public static VeinPose BlowOfBeat(string attack, string beat)
        {
            if (beat == "dig") return VeinPose.Dig;
            if (beat.EndsWith("paw", StringComparison.Ordinal)) return VeinPose.Swipe;
            if (attack == "rock_throw") return VeinPose.Throw;
            // Up out of the ground where his tunnel ends.
            if (beat == "mouth" || beat == "bursthole" || beat == "spray" || beat == "rise") return VeinPose.Rise;
            // Under the ground all the while but for that (땅속 습격).
            if (attack == "burrow") return VeinPose.Dig;
            return beat.StartsWith("crys", StringComparison.Ordinal) || beat == "root" || beat == "heave" ? VeinPose.Plunge : VeinPose.Pound;
        }

        static VeinPose WindOf(VeinPose blow) => blow switch
        {
            VeinPose.Swipe => VeinPose.Rear,
            VeinPose.Throw => VeinPose.Lift,
            VeinPose.Plunge => VeinPose.Plunge,
            // What breaks where he passes under it.
            VeinPose.Rise => VeinPose.Dig,
            VeinPose.Dig => VeinPose.Dig,
            _ => VeinPose.Slam,
        };

        // His pose for the strokes (in the order they land), or false when none has him; and how long until the next lands.
        public static bool StrokeFrame(IReadOnlyList<VeinStroke> strokes, float now, out VeinPose pose, out int frame, out VeinStroke stroke, out float lands)
        {
            VeinStroke last = null, next = null;
            foreach (var one in strokes)
            {
                if (one.Lands <= now) last = one;
                else
                {
                    next = one;
                    break;
                }
            }
            lands = next == null ? 99 : next.Lands - now;
            if (next != null)
            {
                float from = last == null ? next.Shown : Math.Max(next.Shown, last.Lands + Math.Min(StaysDown, 0.4f * (next.Lands - last.Lands)));
                // Wound up, then swung: down with the drills in two frames, the others in as many as the blow has.
                bool plunge = next.Blow == VeinPose.Plunge;
                int swung = plunge ? PlungeDeep - PlungeDrawn : StrikeFrame(next.Blow);
                float swing = Math.Min(swung * (plunge ? 0.04f : FrameSeconds(next.Blow, 0)), 0.5f * (next.Lands - from));
                if (now >= next.Lands - swing)
                {
                    (pose, stroke) = (next.Blow, next);
                    frame = (plunge ? PlungeDrawn : 0) + Math.Clamp((int)((now - next.Lands + swing) / swing * swung), 0, swung - 1);
                    return true;
                }
                if (now >= from)
                {
                    (pose, stroke) = (WindOf(next.Blow), next);
                    // Round and round under the ground for as long as it takes: the view turns the drills (VeinDug).
                    frame = pose == VeinPose.Dig ? 0 : WindFrame(pose, (now - from) / Math.Max(0.01f, next.Lands - swing - from), now);
                    return true;
                }
            }
            if (last != null)
            {
                float left = now - last.Lands;
                // The drills stay in the floor a moment before they are pulled out of it.
                if (last.Blow == VeinPose.Plunge && left < PlungeStays)
                {
                    (pose, frame, stroke) = (VeinPose.Plunge, left < 0.1f ? PlungeDeep : PlungeDeep - 1, last);
                    return true;
                }
                for (int f = Math.Max(0, StrikeFrame(last.Blow)); f < FramesOf(last.Blow) && StrikeFrame(last.Blow) > 0; f++)
                {
                    left -= FrameSeconds(last.Blow, f);
                    if (left >= 0) continue;
                    (pose, frame, stroke) = (last.Blow, f, last);
                    return true;
                }
            }
            (pose, frame, stroke) = (VeinPose.Idle, 0, null);
            return false;
        }

        // ---- the ore ----

        // The ore in him now, set by the view (WorldView.VeinEater.cs): all he does is lit and scarred by it. Iron splits
        // the floor in seams of heat, crystal shoots up and leaves it glazed, coal burns and leaves it smouldering.
        public static VeinOre Eaten = VeinOre.Iron;

        public static SurgeTheme Theme => Eaten == VeinOre.Crystal ? new SurgeTheme(SurgeMotif.Ore, FxRamp.Spirit, FxRamp.Spirit, FxRamp.Mist)
            : Eaten == VeinOre.Coal ? new SurgeTheme(SurgeMotif.Ore, FxRamp.Fire, FxRamp.Gold, FxRamp.Smoke)
            : new SurgeTheme(SurgeMotif.Ore, FxRamp.Steel, FxRamp.Fire, FxRamp.Smoke);

        // Each ore's colours, dark to core.
        static readonly Rgba[] IronShades = { Rgba.Hex("#7A3A22"), Rgba.Hex("#7E8AA2"), Rgba.Hex("#BAC6DA"), Rgba.Hex("#F4F8FF") };
        static readonly Rgba[] CrystalShades = { Rgba.Hex("#125464"), Rgba.Hex("#28A8AC"), Rgba.Hex("#78E8D8"), Rgba.Hex("#E2FFF6") };
        static readonly Rgba[] CoalShades = { Rgba.Hex("#0E0A12"), Rgba.Hex("#2A2430"), Rgba.Hex("#4A4250"), Rgba.Hex("#FF6A2A") };

        static Rgba[] ShadesOf(VeinOre ore) => ore == VeinOre.Crystal ? CrystalShades : ore == VeinOre.Coal ? CoalShades : IronShades;

        // The light of an ore on the shell it lies on: a flat crescent, bright in its middle.
        public static PixelImage OreUnder(VeinOre ore)
        {
            const int w = 14, h = 5;
            var image = new PixelImage(w, h);
            var shades = ShadesOf(ore);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - w / 2f) / (w / 2f), dy = (y + 0.5f - 1) / 4f, d = dx * dx + dy * dy;
                    if (d < 1) image[x, y] = shades[d < 0.3f ? 3 : 2].WithAlpha(d < 0.3f ? 230 : 130);
                }
            return image;
        }

        // The ore growing from his back in the colours of what he has eaten: x and y so that coal glows in its cracks.
        static Rgba OreShade(Rgba c, VeinOre ore, int x, int y, int frame)
        {
            var shades = ShadesOf(ore);
            int light = c.R > 230 ? c.G > 145 ? 3 : 2 : c.R > 180 ? 1 : 0;
            if (ore != VeinOre.Coal) return shades[light];
            // Coal is black, and burns where it is split: one pixel in three, walking slowly.
            return (x + 2 * y + frame / 2) % 3 == 0 ? light >= 2 ? Rgba.Hex("#FFC05A") : shades[3] : shades[Math.Min(2, light)];
        }

        // A piece of the ore that goes round him: a bar of iron, a crystal with two points, a lump of burning coal. Told
        // apart by shape as well as by colour.
        const string IronBar =
            "...........\n...........\n...ooooooo.\n..o3332222o\n.o3332222oo\n.ooooooooo1\n.o2222111o1\n.o2221111oo\n.o1111100o.\n.ooooooooo.\n...........";
        const string CrystalPoint =
            ".....o.....\n....o3o....\n....o32o...\n...o3321o..\n...o3221o..\n...o3221o..\n...o3211o..\n...o2210o..\n....o21o...\n....o10o...\n.....o.....";
        const string CoalLump =
            "...........\n...ooooo...\n..o22112o..\n.o21131112o\n.o1133111o.\no21111311oo\no1131111310\no0113110311\n.o0011300o.\n..oo000oo..\n....ooo....";

        public static PixelImage OrePiece(VeinOre ore, int frame)
        {
            var rows = (ore == VeinOre.Crystal ? CrystalPoint : ore == VeinOre.Coal ? CoalLump : IronBar).Split('\n');
            var shades = ShadesOf(ore);
            var image = new PixelImage(rows[0].Length, rows.Length);
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    char at = rows[y][x];
                    if (at == '.') continue;
                    var c = at == 'o' ? Outline : shades[at - '0'];
                    // Coal's cracks breathe; iron and crystal catch the light by turns.
                    if (ore == VeinOre.Coal && at == '3') c = c.Mix(Hot, frame % 4 * 0.2f);
                    else if (ore != VeinOre.Coal && at == '2' && (x + y) % 8 == frame % 4 * 2) c = shades[3];
                    image[x, y] = c;
                }
            return image;
        }

        // A vein of one ore: the crystal's is GroundArt's own; in the others lumps of iron or coal stand out of the rock
        // where its crystals would.
        static readonly (int X, int Y, int R, int Until)[] Lumps = { (6, 14, 4, 2), (20, 13, 5, 1), (13, 9, 6, 2), (17, 20, 3, 3), (7, 21, 3, 1) };

        public static PixelImage Vein(VeinOre ore, int frame, int cracks)
        {
            var image = GroundArt.VeinCracked(frame, cracks);
            if (ore == VeinOre.None || ore == VeinOre.Crystal) return image;
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    var c = image[x, y];
                    // The teal of the crystals, their glow and their crumbs.
                    if (c.A == 0 || c.G < c.R + 24) continue;
                    float dx = (x - 13.5f) / 12, dy = (y - 19) / 8.5f;
                    image[x, y] = c.A == 255 && dx * dx + dy * dy < 0.9f ? (x + y) % 3 == 0 ? RockDark : Rock : default;
                }
            var shades = ShadesOf(ore);
            foreach (var lump in Lumps)
            {
                if (cracks >= lump.Until) continue;
                int r = lump.R - (cracks > 0 && lump.R > 3 ? 1 : 0);
                for (int y = -r; y <= r; y++)
                    for (int x = -r; x <= r; x++)
                    {
                        float d = (float)Math.Sqrt(x * x + y * y) / (r + 0.3f);
                        if (d > 1 || !image.Inside(lump.X + x, lump.Y + y)) continue;
                        // Iron is squared off, with flat faces; coal round, split and burning inside.
                        float lit = (-x - y) / (float)r;
                        var c = d > 0.8f ? Outline : lit > 0.7f ? shades[2] : lit > -0.4f ? shades[1] : shades[0];
                        if (ore == VeinOre.Iron && d <= 0.8f && x == -r / 2 && y <= 0) c = shades[3];
                        if (ore == VeinOre.Coal && d <= 0.8f && ((x + 2 * y + 9) % 5 == 0 || x == y && r > 3)) c = shades[3].Mix(Hot, (frame & 3) * 0.2f);
                        image[lump.X + x, lump.Y + y] = c;
                    }
            }
            return image;
        }
    }
}
