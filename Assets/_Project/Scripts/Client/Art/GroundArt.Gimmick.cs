using System;
using Game.Core;

namespace Game.Client
{
    // Whose gimmick a thing belongs to (BE7, Docs/BossEncounters.md 6절): the same step looks its boss's own. The tide
    // serpent's lamp is an old harbour lantern, the samurai's a stone lantern on the shrine path, the wraith's a
    // candlestick in a puddle the sunken crown shows in, the void lord's a black bowl with a violet flame. The queen's
    // bell is a crystal spire, the samurai's a bronze bell under its roof.
    enum GimmickLook : byte
    {
        Plain,
        Queen,
        Serpent,
        Wraith,
        Void,
        Samurai,
        Colossus,
        Apostle,
    }

    // The gimmicks' things (BE2's first pictures redrawn, BE7 2026-12-01) and the fog wall round a fight (BE1).
    static partial class GroundArt
    {
        public const int GimmickWidth = 24, GimmickHeight = 32, GimmickFoot = 27;
        static readonly Rgba GimmickGlow = new Rgba(255, 214, 110, 250);
        static readonly Rgba GimmickGlowDim = new Rgba(226, 148, 58, 250);
        static readonly Rgba GimmickCore = new Rgba(255, 246, 200, 250);

        public static GimmickLook LookOf(string bossId) => bossId switch
        {
            "crystal_queen" => GimmickLook.Queen,
            "tide_serpent" => GimmickLook.Serpent,
            "crown_wraith" => GimmickLook.Wraith,
            "void_lord" or "void_devourer" => GimmickLook.Void,
            "shrine_samurai" => GimmickLook.Samurai,
            "fallen_apostle" => GimmickLook.Apostle,
            "royal_colossus" => GimmickLook.Colossus,
            _ => GimmickLook.Plain,
        };

        // A gimmick's thing, seen from above and the front like the rest: a rune plate set in the floor, a lamp, a bell,
        // a wedge driven into rock. Lit (a plate stepped on, a lamp kindled, a bell rung) it glows and moves over the
        // four frames; unlit it is still.
        public static PixelImage Gimmick(PropKind kind, bool lit, int frame, GimmickLook look = GimmickLook.Plain)
        {
            frame = (frame % Frames + Frames) % Frames;
            if (kind == PropKind.Plate) return Plate(lit, frame);
            var body = new PixelImage(GimmickWidth, GimmickHeight);
            switch (kind)
            {
                case PropKind.Lamp:
                    switch (look)
                    {
                        case GimmickLook.Samurai: StoneLantern(body, lit, frame); break;
                        case GimmickLook.Apostle: CourtLantern(body, lit, frame); break;
                        case GimmickLook.Colossus: ColossusArt.Stake(body, lit, frame); break;
                        case GimmickLook.Wraith: Candlestick(body, lit, frame); break;
                        case GimmickLook.Void: VoidBowl(body, lit, frame); break;
                        default: PostLantern(body, lit, frame, look == GimmickLook.Serpent); break;
                    }
                    break;
                case PropKind.Bell:
                    if (look == GimmickLook.Queen) Spire(body, lit, frame);
                    else BronzeBell(body, lit, frame);
                    break;
                default:
                    Wedge(body);
                    break;
            }
            var image = new PixelImage(GimmickWidth, GimmickHeight);
            const float cx = GimmickWidth / 2f - 0.5f;
            bool puddle = kind == PropKind.Lamp && look == GimmickLook.Wraith;
            for (int y = GimmickFoot - 3; y < GimmickHeight; y++)
                for (int x = 0; x < GimmickWidth; x++)
                {
                    float dx = (x - cx) / (puddle ? 11.5f : 9f), dy = (y - GimmickFoot - 0.5f) / (puddle ? 3.6f : 2.6f);
                    float r = dx * dx + dy * dy;
                    if (r >= 1) continue;
                    image[x, y] = !puddle ? GroundShadow : r > 0.8f ? PuddleRim : dx + dy * 0.5f < -0.35f ? PuddleLight : PuddleDeep;
                }
            if (puddle) Reflection(image, lit, frame);
            Rim(body, RockRim);
            image.Draw(body, 0, 0);
            return image;
        }

        static void Box(PixelImage image, int x0, int y0, int x1, int y1, Rgba light, Rgba main, Rgba shade)
        {
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    if (image.Inside(x, y)) image[x, y] = x == x0 ? light : x == x1 || y == y1 && y1 > y0 ? shade : main;
        }

        // A dark line round what is drawn, on the clear pixels beside it.
        static void Rim(PixelImage image, Rgba color)
        {
            var before = image.Copy();
            bool Set(int x, int y) => before.Inside(x, y) && before[x, y].A > 200;
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                    if (before[x, y].A == 0 && (Set(x - 1, y) || Set(x + 1, y) || Set(x, y - 1) || Set(x, y + 1))) image[x, y] = color;
        }

        // A flame standing on (cx, foot), tall rows high: a teardrop that leans and stretches over the frames, with a
        // soft light round it.
        static void Flame(PixelImage image, float cx, int foot, int tall, float half, int frame, Rgba core, Rgba mid, Rgba outer)
        {
            tall += frame == 1 ? 1 : frame == 3 ? -1 : 0;
            float lean = frame == 1 ? 0.9f : frame == 3 ? -0.9f : 0;
            float my = foot - tall * 0.45f;
            for (int y = foot - tall - 3; y <= foot + 2; y++)
                for (int x = (int)(cx - half - 4); x <= (int)(cx + half + 4); x++)
                {
                    if (!image.Inside(x, y) || image[x, y].A > 0) continue;
                    float gx = (x - cx) / (half + 3.5f), gy = (y - my) / (tall * 0.5f + 3f);
                    float g = gx * gx + gy * gy;
                    if (g < 1) image[x, y] = outer.WithAlpha(g < 0.45f ? 70 : 34);
                }
            for (int y = foot - tall + 1; y <= foot; y++)
            {
                float t = (foot - y) / (float)Math.Max(1, tall - 1);
                float w = half * (t < 0.25f ? 0.55f + 1.8f * t : (1 - t) / 0.75f) + 0.35f;
                for (int x = (int)(cx - half - 2); x <= (int)(cx + half + 2); x++)
                {
                    float dx = Math.Abs(x - cx - lean * t * t * 1.6f);
                    if (dx > w || !image.Inside(x, y)) continue;
                    image[x, y] = dx < w * 0.4f && t < 0.6f ? core : dx < w * 0.75f && t < 0.85f ? mid : outer;
                }
            }
        }

        static readonly Rgba PlateSide = new Rgba(34, 30, 38, 250);
        static readonly Rgba PlateShade = new Rgba(70, 64, 76, 250);
        static readonly Rgba PlateStone = new Rgba(98, 92, 104, 250);
        static readonly Rgba PlateLight = new Rgba(138, 130, 140, 250);
        static readonly Rgba PlateRune = new Rgba(50, 44, 60, 250);
        static readonly Rgba PlateMoss = new Rgba(72, 104, 62, 250);

        // The warden's plate: a round slab sunk in the floor with the gate's sigil cut in it (a ring, a diamond, an eye,
        // four ticks). Stepped on, the sigil burns gold and breathes.
        static PixelImage Plate(bool lit, int frame)
        {
            const int W = 24, H = 26;
            var image = new PixelImage(W, H);
            const float cx = W / 2f - 0.5f, cy = H / 2f - 1.5f;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = (x - cx) / 11.6f, dy = (y - cy) / 8.6f, dys = (y - cy - 2) / 8.6f;
                    float r = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (r > 1)
                    {
                        // Its side, two rows deep, and the dark gap it sits in.
                        float rs = (float)Math.Sqrt(dx * dx + dys * dys);
                        if (rs <= 1) image[x, y] = PlateSide;
                        else if (lit && rs < 1.14f && ((x + y + frame) & 1) == 0) image[x, y] = GimmickGlowDim.WithAlpha(60);
                        continue;
                    }
                    float u = x - cx, v = (y - cy) * 1.35f, d = (float)Math.Sqrt(u * u + v * v);
                    bool rune = Math.Abs(d - 7.4f) < 0.62f
                        || Math.Abs(Math.Abs(u) + Math.Abs(v) - 4.2f) < 0.62f
                        || d < 1.3f
                        || Math.Abs(u) < 0.6f && Math.Abs(v) > 8.6f && Math.Abs(v) < 10.6f
                        || Math.Abs(v) < 0.8f && Math.Abs(u) > 8.6f && Math.Abs(u) < 10.2f;
                    if (rune)
                    {
                        image[x, y] = !lit ? PlateRune : d < 1.3f || frame % 2 == 1 && Math.Abs(d - 7.4f) < 0.62f ? GimmickCore : GimmickGlow;
                        continue;
                    }
                    uint grain = PixelNoise.Hash(x, y, 71);
                    image[x, y] = r > 0.9f ? (dx + dy < 0 ? PlateLight : PlateShade)
                        : lit && (Math.Abs(d - 7.4f) < 1.5f || Math.Abs(Math.Abs(u) + Math.Abs(v) - 4.2f) < 1.4f) ? PlateStone.Mix(GimmickGlowDim, 0.4f)
                        : dx - dy * 0.6f < -0.55f && grain % 5 == 0 ? PlateMoss
                        : grain % 13 == 0 ? PlateShade : grain % 17 == 1 ? PlateLight : PlateStone;
                }
            return image;
        }

        static readonly Rgba IronDark = new Rgba(34, 36, 46, 250);
        static readonly Rgba Iron = new Rgba(66, 70, 84, 250);
        static readonly Rgba IronLight = new Rgba(128, 134, 150, 250);
        static readonly Rgba WoodDark = new Rgba(58, 38, 28, 250);
        static readonly Rgba Wood = new Rgba(98, 66, 42, 250);
        static readonly Rgba WoodLight = new Rgba(142, 100, 62, 250);
        static readonly Rgba GlassDark = new Rgba(50, 64, 84, 250);
        static readonly Rgba GlassGleam = new Rgba(132, 158, 178, 250);
        static readonly Rgba Barnacle = new Rgba(92, 150, 138, 250);

        // A lantern hung on a wooden post: an iron cage with a cap and a ring, dark glass till it is kindled. The
        // serpent's has stood in the damp: weed on the post, barnacles on the cap.
        static void PostLantern(PixelImage image, bool lit, int frame, bool damp)
        {
            // The post and its foot.
            Box(image, 11, 14, 12, GimmickFoot, WoodLight, Wood, WoodDark);
            Box(image, 9, GimmickFoot - 1, 14, GimmickFoot, WoodLight, Wood, WoodDark);
            image[10, GimmickFoot - 2] = Wood;
            image[13, GimmickFoot - 2] = WoodDark;
            // The cage: cap, glass, sill.
            Box(image, 11, 2, 12, 2, IronLight, Iron, IronDark);
            Box(image, 9, 3, 14, 3, IronLight, Iron, IronDark);
            Box(image, 7, 4, 16, 4, IronLight, Iron, IronDark);
            Box(image, 8, 5, 15, 12, IronLight, Iron, IronDark);
            Box(image, 7, 13, 16, 13, IronLight, Iron, IronDark);
            for (int y = 6; y <= 11; y++)
                for (int x = 9; x <= 14; x++)
                {
                    if (x == 11 && !lit) { image[x, y] = Iron; continue; }
                    if (!lit) { image[x, y] = x == 9 && y < 9 ? GlassGleam : GlassDark; continue; }
                    float d = Math.Abs(x - 11.5f) + Math.Abs(y - 9f + (frame == 1 ? 1 : frame == 3 ? -1 : 0)) * 0.8f;
                    image[x, y] = d < 1.6f ? GimmickCore : d < 3.2f ? GimmickGlow : GimmickGlowDim;
                }
            if (damp)
            {
                image[11, 18] = Barnacle; image[12, 21] = Barnacle; image[11, 22] = Barnacle.Scale(0.7f); image[12, 16] = Barnacle.Scale(0.7f);
                image[8, 4] = Barnacle; image[15, 3] = Barnacle.Scale(0.8f); image[10, GimmickFoot] = Barnacle.Scale(0.7f);
            }
            if (lit) Halo(image, 11.5f, 9, 8.5f, GimmickGlow);
        }

        // A soft light on the clear pixels round a lit thing.
        static void Halo(PixelImage image, float cx, float cy, float reach, Rgba color)
        {
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    if (image[x, y].A > 0) continue;
                    float dx = x - cx, dy = y - cy, d = (float)Math.Sqrt(dx * dx + dy * dy) / reach;
                    if (d < 1) image[x, y] = color.WithAlpha(d < 0.6f ? 64 : 30);
                }
        }

        static readonly Rgba LanternDark = new Rgba(62, 60, 64, 250);
        static readonly Rgba LanternStone = new Rgba(118, 114, 112, 250);
        static readonly Rgba LanternLight = new Rgba(168, 164, 156, 250);
        static readonly Rgba LanternMoss = new Rgba(88, 122, 70, 250);
        static readonly Rgba FallenPetal = new Rgba(244, 176, 196, 250);

        // The samurai's stone lantern: a finial, a wide cap with turned-up eaves, the fire box with its window, a post
        // on a stepped foot. Moss on the cap, a petal fallen on it. Kindled, the window glows.
        static void StoneLantern(PixelImage image, bool lit, int frame)
        {
            Box(image, 11, 2, 12, 3, LanternLight, LanternStone, LanternDark);
            Box(image, 9, 4, 14, 4, LanternLight, LanternStone, LanternDark);
            Box(image, 7, 5, 16, 5, LanternLight, LanternStone, LanternDark);
            Box(image, 5, 6, 18, 6, LanternLight, LanternStone, LanternDark);
            Box(image, 4, 7, 19, 7, LanternLight, LanternDark, LanternDark);
            image[4, 6] = LanternLight; image[19, 6] = LanternStone;
            Box(image, 8, 8, 15, 14, LanternLight, LanternStone, LanternDark);
            Box(image, 6, 15, 17, 15, LanternLight, LanternStone, LanternDark);
            Box(image, 10, 16, 13, 22, LanternLight, LanternStone, LanternDark);
            Box(image, 8, 23, 15, 24, LanternLight, LanternStone, LanternDark);
            Box(image, 6, 25, 17, GimmickFoot, LanternLight, LanternStone, LanternDark);
            for (int y = 9; y <= 13; y++)
                for (int x = 10; x <= 13; x++)
                    image[x, y] = !lit ? (y == 9 ? RockRim : RockShade) : y >= 12 - (frame & 1) && x > 10 && x < 13 ? GimmickCore : y >= 10 ? GimmickGlow : GimmickGlowDim;
            image[7, 5] = LanternMoss; image[8, 5] = LanternMoss; image[6, 6] = LanternMoss; image[9, 4] = LanternMoss.Scale(0.8f);
            image[7, 25] = LanternMoss.Scale(0.8f); image[11, 19] = LanternMoss.Scale(0.8f);
            image[15, 5] = FallenPetal; image[14, GimmickFoot] = FallenPetal;
            if (lit) Halo(image, 11.5f, 11, 9.5f, GimmickGlow);
        }

        static readonly Rgba BrassDark = new Rgba(84, 66, 34, 250);
        static readonly Rgba Brass = new Rgba(150, 124, 58, 250);
        static readonly Rgba BrassLight = new Rgba(212, 190, 108, 250);
        static readonly Rgba Verdigris = new Rgba(84, 140, 122, 250);
        static readonly Rgba Wax = new Rgba(226, 220, 200, 250);
        static readonly Rgba WaxShade = new Rgba(170, 164, 152, 250);
        static readonly Rgba GhostCore = new Rgba(236, 250, 255, 250);
        static readonly Rgba GhostFlame = new Rgba(150, 214, 248, 250);
        static readonly Rgba GhostDim = new Rgba(84, 140, 210, 250);
        static readonly Rgba PuddleRim = new Rgba(20, 34, 46, 235);
        static readonly Rgba PuddleDeep = new Rgba(30, 54, 72, 235);
        static readonly Rgba PuddleLight = new Rgba(52, 88, 108, 235);
        static readonly Rgba CrownGhost = new Rgba(196, 190, 130, 250);
        static readonly Rgba CrownGhostDim = new Rgba(120, 132, 110, 250);

        // The wraith's candlestick, tall tarnished brass with a stub of candle, standing in a puddle of lake water.
        // Kindled it burns pale blue.
        static void Candlestick(PixelImage image, bool lit, int frame)
        {
            Box(image, 11, 7, 12, 11, Wax, Wax, WaxShade);
            image[11, 7] = WaxShade; image[10, 9] = Wax; image[10, 10] = WaxShade;
            image[11, 6] = RockRim;
            Box(image, 8, 12, 15, 12, BrassLight, Brass, BrassDark);
            Box(image, 9, 13, 14, 13, BrassLight, BrassDark, BrassDark);
            Box(image, 11, 14, 12, 23, BrassLight, Brass, BrassDark);
            Box(image, 10, 16, 13, 17, BrassLight, Brass, BrassDark);
            Box(image, 10, 21, 13, 21, BrassLight, Brass, BrassDark);
            Box(image, 9, 24, 14, 24, BrassLight, Brass, BrassDark);
            Box(image, 8, 25, 15, 25, BrassLight, Brass, BrassDark);
            Box(image, 7, 26, 16, GimmickFoot, BrassLight, Brass, BrassDark);
            image[12, 15] = Verdigris; image[13, 17] = Verdigris; image[14, 25] = Verdigris; image[9, 26] = Verdigris; image[11, 19] = Verdigris.Scale(0.8f);
            if (lit) Flame(image, 11.5f, 5, 5, 2.2f, frame, GhostCore, GhostFlame, GhostDim);
        }

        // What the puddle shows: the sunken crown upside down (three points, a band, a jewel) wavering over the frames;
        // once the candle burns, only its light on the water.
        static void Reflection(PixelImage image, bool lit, int frame)
        {
            if (lit)
            {
                for (int x = 9; x <= 14; x++)
                    if (((x + frame) & 1) == 0) image[x, GimmickFoot + 3] = GhostFlame.WithAlpha(200);
                image[11 + (frame & 1), GimmickFoot + 2] = GhostCore.WithAlpha(220);
                return;
            }
            // Under the foot, where the water is open: the band, then the three points hanging down.
            int wave = frame == 1 ? 1 : frame == 3 ? -1 : 0;
            int top = GimmickFoot + 1;
            for (int x = 8; x <= 15; x++)
            {
                image[x, top] = x == 11 || x == 12 ? GhostFlame : CrownGhost;
                image[x + wave, top + 1] = CrownGhostDim;
            }
            for (int k = 0; k < 3; k++)
            {
                image[8 + k * 3 + (k == 2 ? 1 : 0) + wave, top + 2] = CrownGhost;
                image[8 + k * 3 + (k == 2 ? 1 : 0), top + 3] = CrownGhostDim;
            }
        }

        static readonly Rgba VoidDark = new Rgba(22, 16, 34, 250);
        static readonly Rgba VoidStone = new Rgba(48, 36, 70, 250);
        static readonly Rgba VoidLight = new Rgba(104, 84, 146, 250);
        static readonly Rgba VoidRune = new Rgba(150, 96, 220, 250);
        static readonly Rgba VoidCore = new Rgba(250, 226, 255, 250);
        static readonly Rgba VoidFlame = new Rgba(196, 124, 255, 250);
        static readonly Rgba VoidDim = new Rgba(112, 60, 190, 250);

        // The void lord's lamp: a bowl of black glass on three legs, a rune on its side. Kindled, a violet flame stands
        // in it and the rune wakes.
        static void VoidBowl(PixelImage image, bool lit, int frame)
        {
            // Three legs splayed from under the bowl.
            for (int y = 17; y <= GimmickFoot; y++)
            {
                int out_ = (y - 17) * 5 / (GimmickFoot - 17);
                image[10 - out_, y] = VoidLight;
                image[13 + out_, y] = VoidStone;
                if (y >= 19) { image[11, y] = VoidStone; image[12, y] = VoidDark; }
            }
            Box(image, 9, 21, 14, 21, VoidLight, VoidStone, VoidDark);
            // The bowl.
            Box(image, 5, 11, 18, 11, VoidLight, VoidLight, VoidStone);
            Box(image, 5, 12, 18, 12, VoidLight, VoidStone, VoidDark);
            Box(image, 6, 13, 17, 13, VoidLight, VoidStone, VoidDark);
            Box(image, 7, 14, 16, 14, VoidLight, VoidStone, VoidDark);
            Box(image, 8, 15, 15, 15, VoidStone, VoidDark, VoidDark);
            Box(image, 10, 16, 13, 16, VoidStone, VoidDark, VoidDark);
            var rune = lit ? (frame % 2 == 0 ? VoidFlame : VoidCore) : VoidDim.Scale(0.7f);
            image[11, 12] = rune; image[12, 12] = rune; image[10, 13] = rune; image[13, 13] = rune; image[11, 14] = rune; image[12, 14] = rune;
            if (lit) Flame(image, 11.5f, 10, 8, 3.4f, frame, VoidCore, VoidFlame, VoidDim);
            else
            {
                // Cold cinders heaped in it.
                Box(image, 8, 10, 15, 10, VoidStone, VoidDark, VoidDark);
                image[10, 9] = VoidDark; image[11, 9] = VoidStone; image[13, 9] = VoidDark;
            }
        }

        static readonly Rgba BellDark = new Rgba(96, 62, 30, 250);
        static readonly Rgba BellBronze = new Rgba(168, 120, 56, 250);
        static readonly Rgba BellBronzeLight = new Rgba(222, 180, 98, 250);
        static readonly Rgba RoofDark = new Rgba(40, 44, 58, 250);
        static readonly Rgba Roof = new Rgba(70, 78, 98, 250);
        static readonly Rgba RoofLight = new Rgba(124, 136, 156, 250);
        static readonly Rgba PostRed = new Rgba(150, 52, 40, 250);
        static readonly Rgba PostRedLight = new Rgba(198, 86, 60, 250);
        static readonly Rgba PostRedDark = new Rgba(92, 30, 28, 250);

        // A bronze bell hung under a small tiled roof on two red posts. Struck, it swings and shines, and its sound
        // goes out in arcs on either side.
        static void BronzeBell(PixelImage image, bool rung, int frame)
        {
            // The roof and the beam under it.
            Box(image, 9, 2, 14, 2, RoofLight, RoofLight, Roof);
            Box(image, 5, 3, 18, 3, RoofLight, Roof, RoofDark);
            Box(image, 2, 4, 21, 4, RoofLight, Roof, RoofDark);
            Box(image, 0, 5, 23, 5, RoofLight, RoofDark, RoofDark);
            for (int x = 4; x <= 20; x += 4) image[x, 4] = RoofDark;
            Box(image, 2, 7, 21, 7, PostRedLight, PostRed, PostRedDark);
            // Two posts on stone feet.
            Box(image, 3, 6, 4, GimmickFoot - 1, PostRedLight, PostRed, PostRedDark);
            Box(image, 19, 6, 20, GimmickFoot - 1, PostRedLight, PostRed, PostRedDark);
            Box(image, 2, GimmickFoot, 5, GimmickFoot, LanternLight, LanternStone, LanternDark);
            Box(image, 18, GimmickFoot, 21, GimmickFoot, LanternLight, LanternStone, LanternDark);
            // The bell, swinging once rung.
            int swing = !rung ? 0 : frame == 1 ? 1 : frame == 3 ? -1 : 0;
            var light = rung ? GimmickCore : BellBronzeLight;
            var main = rung ? GimmickGlow : BellBronze;
            var dark = rung ? BellBronze : BellDark;
            image[11, 8] = Iron; image[12, 8] = IronDark;
            for (int y = 9; y <= 21; y++)
            {
                int half = y == 9 ? 2 : y == 10 ? 3 : y <= 12 ? 4 : y <= 19 ? 5 : 6;
                int lean = swing * (y - 9) / 6;
                for (int x = 12 - half + lean; x <= 11 + half + lean; x++)
                {
                    int dx = x - lean - 12 + half;
                    bool band = y == 12 || y == 19;
                    image[x, y] = dx == 0 || dx == 1 && y > 10 && y < 19 ? (band ? main : light) : dx >= half * 2 - 2 || y == 21 || band ? dark : main;
                }
            }
            // The clapper.
            image[11 + swing * 3, 22] = IronLight; image[12 + swing * 3, 22] = Iron; image[11 + swing * 3, 23] = Iron; image[12 + swing * 3, 23] = IronDark;
            if (!rung) return;
            // Its sound: an arc either side, further out each frame.
            int far = 7 + frame % 2;
            for (int y = 12; y <= 19; y++)
            {
                int bow = y == 12 || y == 19 ? 0 : y == 13 || y == 18 ? 1 : 2;
                int lx = 12 - far - bow, rx = 11 + far + bow;
                if (lx > 4 && image[lx, y].A == 0) image[lx, y] = GimmickGlow.WithAlpha(150);
                if (rx < 19 && image[rx, y].A == 0) image[rx, y] = GimmickGlow.WithAlpha(150);
            }
        }

        static readonly Rgba SpireDark = new Rgba(34, 40, 86, 250);
        static readonly Rgba SpireShade = new Rgba(58, 80, 150, 250);
        static readonly Rgba SpireMain = new Rgba(96, 138, 206, 250);
        static readonly Rgba SpireLight = new Rgba(170, 212, 242, 250);
        static readonly Rgba SpireRungShade = new Rgba(92, 170, 226, 250);
        static readonly Rgba SpireRungMain = new Rgba(160, 232, 250, 250);
        static readonly Rgba SpireRungLight = new Rgba(240, 255, 255, 250);

        // The queen's spire: one tall crystal with two shards at its foot on a lump of nest rock. Struck, it sings:
        // bright through, a gleam running up it, rings of sound round its tip.
        static void Spire(PixelImage image, bool rung, int frame)
        {
            // The rock it grows from.
            for (int y = GimmickFoot - 4; y <= GimmickFoot; y++)
                for (int x = 0; x < GimmickWidth; x++)
                {
                    float dx = (x - 11.5f) / 9.5f, dy = (y - GimmickFoot + 0.5f) / 4.2f;
                    if (dx * dx + dy * dy < 1) image[x, y] = dx + dy < -0.5f ? RockLight : PixelNoise.Hash(x, y, 5) % 4 == 0 ? RockMain : RockMid;
                }
            void Shard(float tipX, int tipY, float footX, int footY, float half)
            {
                for (int y = tipY; y <= footY; y++)
                {
                    float t = (y - tipY) / (float)(footY - tipY);
                    float mid = tipX + (footX - tipX) * t;
                    float w = t < 0.3f ? 0.5f + half * t / 0.3f : half;
                    for (int x = (int)Math.Ceiling(mid - w); x <= (int)Math.Floor(mid + w); x++)
                    {
                        if (!image.Inside(x, y)) continue;
                        float side = (x - mid) / Math.Max(0.5f, w);
                        bool gleam = rung && ((y + frame * 5) % 20) < 3 && side > -0.5f && side < 0.5f;
                        image[x, y] = gleam ? SpireRungLight
                            : side < -0.45f ? (rung ? SpireRungLight : SpireLight)
                            : side > 0.45f ? (rung ? SpireRungShade : SpireDark)
                            : side > 0 ? (rung ? SpireRungMain : SpireShade) : rung ? SpireRungMain : SpireMain;
                    }
                }
            }
            Shard(5.5f, 15, 6.5f, GimmickFoot - 2, 1.6f);
            Shard(18f, 12, 16.5f, GimmickFoot - 2, 2f);
            Shard(11.5f, 1, 11.5f, GimmickFoot - 1, 3.6f);
            if (!rung) return;
            // Rings of sound round the tip, wider each frame.
            float ring = 5 + frame * 1.3f;
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < GimmickWidth; x++)
                {
                    if (image[x, y].A > 0) continue;
                    float dx = x - 11.5f, dy = (y - 6) * 1.5f, d = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (Math.Abs(d - ring) < 0.6f) image[x, y] = SpireRungMain.WithAlpha(190 - frame * 36);
                    else if (d < 9) image[x, y] = SpireRungMain.WithAlpha(26);
                }
        }

        static readonly Rgba Basalt = new Rgba(38, 32, 36, 250);
        static readonly Rgba BasaltLight = new Rgba(78, 66, 66, 250);

        // The titan's wedge: a black iron spike with a beaten head, driven into cooled lava that still glows in its
        // cracks, a chain from its eye lying off to either side.
        static void Wedge(PixelImage image)
        {
            for (int y = GimmickFoot - 8; y <= GimmickFoot; y++)
                for (int x = 0; x < GimmickWidth; x++)
                {
                    float dx = (x - 11.5f) / 10.5f, dy = (y - GimmickFoot + 3) / 5.4f;
                    float r = dx * dx + dy * dy;
                    if (r >= 1) continue;
                    uint grain = PixelNoise.Hash(x, y, 23);
                    bool crack = Math.Abs(x - 11.5f - (y - GimmickFoot + 8) * 0.9f) < 0.6f && y > GimmickFoot - 7
                        || Math.Abs(x - 11.5f + (y - GimmickFoot + 8) * 1.1f) < 0.6f && y > GimmickFoot - 7;
                    image[x, y] = crack ? (grain % 3 == 0 ? RockEmberDim : RockEmber) : dx + dy < -0.55f ? BasaltLight : grain % 5 == 0 ? RockMain : Basalt;
                }
            // The glow where it went in.
            for (int x = 9; x <= 14; x++) image[x, GimmickFoot - 8] = x == 9 || x == 14 ? RockEmberDim : RockEmber;
            // The shaft, narrowing down, and its head.
            for (int y = 7; y <= GimmickFoot - 8; y++)
            {
                int half = y < 13 ? 3 : 2;
                for (int x = 12 - half; x <= 11 + half; x++)
                    image[x, y] = x == 12 - half ? IronLight : x == 11 + half ? IronDark : y % 5 == 0 ? IronDark : Iron;
            }
            Box(image, 7, 3, 16, 3, IronLight, IronLight, Iron);
            Box(image, 6, 4, 17, 5, IronLight, Iron, IronDark);
            Box(image, 7, 6, 16, 6, Iron, IronDark, IronDark);
            // The eye and the chain: links down to the rock on each side.
            image[11, 9] = RockRim; image[12, 9] = RockRim; image[11, 10] = RockRim; image[12, 10] = RockRim;
            int[] chainX = { 14, 15, 15, 16, 16, 17, 18, 19, 20 };
            int[] chainY = { 10, 11, 13, 14, 16, 17, 19, 20, 20 };
            for (int k = 0; k < chainX.Length; k++)
            {
                image[chainX[k], chainY[k]] = k % 2 == 0 ? IronLight : Iron;
                image[23 - chainX[k], chainY[k] + (k > 5 ? 1 : 0)] = k % 2 == 0 ? Iron : IronLight;
            }
        }

        public const int FogWidth = 20, FogHeight = 36, FogFoot = 31;
        public static float FogPivot => (FogHeight - FogFoot - 0.5f) / FogHeight;

        // One wisp of the fog wall that stands round a fight (BE1, Docs/BossEncounters.md 2절): thick at the floor,
        // thinning as it climbs, drifting up over the four frames. Drawn pale so the game tints it its boss's colour;
        // three variants so a row of them does not repeat.
        public static PixelImage FogWall(int frame, int variant)
        {
            frame = (frame % Frames + Frames) % Frames;
            var image = new PixelImage(FogWidth, FogHeight);
            const float cx = FogWidth / 2f - 0.5f;
            const int Cell = 4, Loop = 16;
            float Lattice(int gx, int gy) => PixelNoise.Value(gx, ((gy % (Loop / Cell)) + Loop / Cell) % (Loop / Cell), 301 + variant * 17);
            float Noise(float x, float y)
            {
                int gx = (int)Math.Floor(x / Cell), gy = (int)Math.Floor(y / Cell);
                float fx = x / Cell - gx, fy = y / Cell - gy;
                fx = fx * fx * (3 - 2 * fx);
                fy = fy * fy * (3 - 2 * fy);
                float a = Lattice(gx, gy) + (Lattice(gx + 1, gy) - Lattice(gx, gy)) * fx;
                float b = Lattice(gx, gy + 1) + (Lattice(gx + 1, gy + 1) - Lattice(gx, gy + 1)) * fx;
                return a + (b - a) * fy;
            }
            for (int y = 0; y < FogHeight; y++)
                for (int x = 0; x < FogWidth; x++)
                {
                    float up = Math.Max(0, (FogFoot - y) / (float)FogFoot);
                    float side = (x - cx) / (FogWidth / 2f);
                    float below = y > FogFoot ? 1 - (y - FogFoot) / (float)(FogHeight - FogFoot) : 1;
                    float body = (1 - up * up) * (1 - side * side) * below;
                    float d = body * (0.45f + 1.05f * Noise(x + up * 3, y + frame * (Loop / Frames)));
                    int alpha = d > 0.78f ? 205 : d > 0.56f ? 150 : d > 0.36f ? 92 : d > 0.2f ? 44 : 0;
                    if (alpha == 0) continue;
                    image[x, y] = (d > 0.78f ? new Rgba(255, 255, 255) : d > 0.36f ? new Rgba(226, 228, 238) : new Rgba(190, 194, 214)).WithAlpha(alpha);
                }
            return image;
        }
    }
}
