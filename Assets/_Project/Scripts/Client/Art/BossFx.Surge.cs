using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Client
{
    // What a boss's beats are made of (Docs/BossRework.md 3): which pieces stand up where one lands.
    enum SurgeMotif : byte
    {
        // Tongues of fire that stand up and lick out.
        Flame,
        // Crystals that shoot up out of the floor, hang and break.
        Shard,
        // Cuts of light laid across the shape one after another.
        Blade,
        // The floor split in glowing lines, ticks of light standing over them.
        Gear,
        // Lumps that swell, burst and drift.
        Spore,
        // Pebbles and tufts of moss that hop where the floor was struck, low, and lie down again (the cave warden's).
        Moss,
        // Stars that come down as streaks and flare where they touch.
        Star,
        // Feathers shaken loose over it that lie down and are swept off: none stands.
        Feather,
        // Flagstones and rubble, drawn by the black knight's own code (BossFx.BlackKnight.cs).
        Stone,
        // Loose strands of silk, drawn by the silk mother's own code (BossFx.SilkMother.cs).
        Strand,
        // Pieces of a broken door's frame, drawn by the void lord's own code (BossFx.VoidLord.cs).
        Frame,
        // Molten iron that blisters up out of the floor, bursts in drops and sets in black clots (the lava titan's).
        Slag,
        // The points of a drowned crown, drawn by the crown wraith's own code (BossFx.CrownWraith.cs).
        Tine,
        // Pikes of a marching company that rise leaning the way it goes (BossFx.MadGeneral.cs).
        Pike,
        // Light let through crystal: nothing stands in the floor, it only glitters where the light went.
        Light,
        // Blades of grass thrown up along the way a sword went, and nothing else: few, for a clean cut.
        Grass,
        // Blossom let go of along the way a blade went, low, and lying where it falls: no cut of it stands across the blow
        // (the cherry sword wraith's; his own cuts are BossFx.ShrineSamurai.cs).
        Petal,
        // Specks of light that hang in a beam and climb out of it.
        Mote,
        // Scales thrown up off the floor turning over, dark on one side and red-hot on the other, fire where they were (the
        // red dragon's).
        Scale,
        // Still water struck: ripples, crowns of it thrown up, wet floor. Drawn by the black hydra's own code (BossFx.BlackHydra.cs).
        Ripple,
        // Thin water and small drops: the tide serpent's, whose blows bring water of their own (BossFx.TideSerpent.Waters.cs).
        Tide,
        // The antlion's sand: grains and little else, for each of its blows has its own (BossFx.Antlion.Sands.cs).
        Grit,
        // The vein eater's: a few bits of the ore in him and of rock, for each of his blows breaks the floor in its own way
        // (BossFx.VeinEater.Rocks.cs).
        Ore,
    }

    // A boss's look for its beats. Glow is the light's and the sparks' ramp, Echo what a beat that comes again
    // (BossBeat.Repeats) is made of.
    readonly struct SurgeTheme
    {
        public readonly SurgeMotif Motif;
        public readonly FxRamp Ramp, Glow, Echo;

        public SurgeTheme(SurgeMotif motif, FxRamp ramp, FxRamp glow, FxRamp echo)
        {
            Motif = motif;
            Ramp = ramp;
            Glow = glow;
            Echo = echo;
        }

        // One boss a paragraph, so that work on two of them does not touch the same lines.
        public static SurgeTheme Of(string boss, string attack)
        {
            switch (boss)
            {
                case "gate_twins":
                    return new SurgeTheme(SurgeMotif.Shard, FxRamp.Cold, FxRamp.Cold, FxRamp.Mist);

                case "gate_twins_ember":
                    return new SurgeTheme(SurgeMotif.Flame, FxRamp.Fire, FxRamp.Fire, FxRamp.Danger);

                // His sword leaves only cut grass; an echo's own matter comes with the blow (KyleWake).
                case "hero_kyle":
                    return new SurgeTheme(SurgeMotif.Grass, FxRamp.Leaf, attack switch
                    {
                        "echo_general" or "echo_titan" => FxRamp.Fire, "echo_samurai" => FxRamp.Blossom, "echo_knight" => FxRamp.Steel, "echo_void" => FxRamp.Violet, _ => FxRamp.Dawn,
                    }, FxRamp.Smoke);

                case "royal_colossus" when attack == "wind_back":
                    return new SurgeTheme(SurgeMotif.Gear, FxRamp.Dust, FxRamp.Gold, FxRamp.Mist);

                case "royal_colossus":
                    return new SurgeTheme(SurgeMotif.Gear, FxRamp.Gold, FxRamp.Gold, FxRamp.Cold);

                case "plague_marshal":
                    return new SurgeTheme(SurgeMotif.Spore, FxRamp.Leaf, FxRamp.Heal, FxRamp.Soul);

                case "old_demon_king":
                    return new SurgeTheme(SurgeMotif.Flame, FxRamp.Blackflame, FxRamp.Blackfire, FxRamp.Violet);

                case "void_devourer":
                    // What it sheds is starlight, what its own body strikes with is the night's; what comes again is its fins'.
                    return attack is "tail_lash" or "swallow" or "isle_crash" or "world_swallow"
                        ? new SurgeTheme(SurgeMotif.Star, FxRamp.Night, FxRamp.Cold, FxRamp.Night)
                        : new SurgeTheme(SurgeMotif.Star, FxRamp.Cold, FxRamp.Night, FxRamp.Spirit);

                case "red_dragon":
                    // Coals where its fire goes; stars only out of what has none of its own (the figure's are its corners); where its own weight or stone comes down, scales.
                    return attack is "dragon_breath" or "dragon_heart" or "red_nova"
                        ? new SurgeTheme(SurgeMotif.Mote, FxRamp.Fire, FxRamp.Danger, FxRamp.Danger)
                        : attack is "star_chain"
                        ? new SurgeTheme(SurgeMotif.Mote, FxRamp.Gold, FxRamp.Fire, FxRamp.Danger)
                        : attack is "star_draw" or "star_rain"
                        ? new SurgeTheme(SurgeMotif.Star, FxRamp.Danger, FxRamp.Gold, FxRamp.Danger)
                        : new SurgeTheme(SurgeMotif.Scale, FxRamp.Blood, FxRamp.Fire, FxRamp.Danger);

                case "black_hydra":
                    // Its lake; the rain it spits up is blacker.
                    return attack is "black_rain" or "black_pillar"
                        ? new SurgeTheme(SurgeMotif.Ripple, FxRamp.Blackwater, FxRamp.Lake, FxRamp.Lake)
                        : new SurgeTheme(SurgeMotif.Ripple, FxRamp.Lake, FxRamp.Lake, FxRamp.Blackwater);

                case "fallen_apostle":
                    return new SurgeTheme(SurgeMotif.Feather, FxRamp.Shade, FxRamp.Holy, FxRamp.Holy);

                // The twelve before them (Docs/BossRemake.md): each its own once it is remade.
                case "silk_mother":
                    return new SurgeTheme(SurgeMotif.Strand, FxRamp.Mist, FxRamp.Mist, FxRamp.Leaf);

                case "black_knight":
                    return new SurgeTheme(SurgeMotif.Stone, FxRamp.Blood, FxRamp.Steel, FxRamp.Danger);

                case "void_lord":
                    return new SurgeTheme(SurgeMotif.Frame, FxRamp.Violet, FxRamp.Cold, FxRamp.Cold);

                case "shrine_samurai":
                    // Moonlight and blossom; never the red of a mark on the floor.
                    return attack is "getsuei" ? new SurgeTheme(SurgeMotif.Petal, FxRamp.Cold, FxRamp.Cold, FxRamp.Cold)
                        : new SurgeTheme(SurgeMotif.Petal, FxRamp.Blossom, FxRamp.Blossom, FxRamp.Blossom);

                case "vein_eater":
                    // By the ore in him (VeinEaterArt.Beats.cs).
                    return VeinEaterArt.Theme;

                case "lava_titan":
                    // Basalt split off in slabs, its heat showing in the breaks.
                    return new SurgeTheme(SurgeMotif.Slag, FxRamp.Fire, FxRamp.Fire, FxRamp.Danger);

                case "crown_wraith":
                    return new SurgeTheme(SurgeMotif.Tine, FxRamp.Gold, FxRamp.Gold, FxRamp.Spirit);

                case "tide_serpent":
                    return new SurgeTheme(SurgeMotif.Tide, FxRamp.Cold, FxRamp.Mist, FxRamp.Mist);

                case "mad_general":
                    return new SurgeTheme(SurgeMotif.Pike, FxRamp.Soul, FxRamp.Mist, FxRamp.Soul);

                case "crystal_queen":
                    return new SurgeTheme(SurgeMotif.Shard, FxRamp.Cold, FxRamp.Crystal, FxRamp.Gold);

                case "antlion":
                    return new SurgeTheme(SurgeMotif.Grit, FxRamp.Sand, FxRamp.Gold, FxRamp.Dust);

                case "cave_warden":
                    return new SurgeTheme(SurgeMotif.Moss, FxRamp.Dust, FxRamp.Gold, FxRamp.Gold);

                default:
                    return new SurgeTheme(SurgeMotif.Flame, FxRamp.Fire, FxRamp.Fire, FxRamp.Violet);
            }
        }
    }

    // The layers every beat gets for nothing, whatever its shape and whoever's it is (Docs/BossRework.md 3): what
    // gathers over its mark, what stands up as it lands, and what smoulders there after. A boss lays its own pictures
    // over these. The shape is told by Form with Size, Width and Inner as BossFx.Element's are.
    static partial class BossEffects
    {
        // How long the pieces of a landing last, and how long the floor goes on smouldering after it.
        public const float SurgeSeconds = 0.75f, SurgeAshSeconds = 3.2f;
        const int SurgeMostPieces = 44, SurgeAshPieces = 14;

        // A place in the shape: along is 0 where the blow starts and 1 where it ends, across is 0 to 1 over it.
        static (float X, float Y, float Way) SurgeAt(in BossContext c, float along, float across)
        {
            switch (c.Form)
            {
                case HazardForm.Band:
                {
                    float off = (across - 0.5f) * c.Width * 0.86f, far = along * c.Size;
                    return (Cos(c.Dir) * far - Sin(c.Dir) * off, Sin(c.Dir) * far + Cos(c.Dir) * off, c.Dir);
                }
                case HazardForm.Cone:
                {
                    float a = c.Dir + (across - 0.5f) * c.Width * 0.94f, far = c.Size * (0.08f + 0.9f * along);
                    return (Cos(a) * far, Sin(a) * far, a);
                }
                case HazardForm.Arc:
                {
                    // Along the crescent from one end to the other, over the breadth of it.
                    float a = c.Dir + (along - 0.5f) * World.ArcSpan * 0.96f, far = c.Inner + (c.Size - c.Inner) * (0.08f + 0.84f * across);
                    return (Cos(a) * far, Sin(a) * far, a + 90);
                }
                case HazardForm.Donut:
                case HazardForm.Gapped:
                {
                    // From its inner edge out, all round at once; none in the way through.
                    float gap = c.Form == HazardForm.Gapped ? World.MazeGap + 6 : 0;
                    float a = c.Dir + gap / 2 + across * (360 - gap), far = c.Inner + (c.Size - c.Inner) * (0.08f + 0.86f * along);
                    return (Cos(a) * far, Sin(a) * far, a);
                }
                case HazardForm.Herd:
                case HazardForm.Blot:
                    return PlagueAt(c, along, across);
                default:
                {
                    float a = across * 360, far = c.Size * 0.95f * (float)Math.Sqrt(along);
                    return (Cos(a) * far, Sin(a) * far, a);
                }
            }
        }

        // How many pieces the shape needs, one to about every 260 square pixels, fewer where many land at once
        // (Count: how many do).
        static int SurgeCount(in BossContext c, float per = 260)
        {
            double area = c.Form == HazardForm.Band ? c.Size * c.Width : c.Form == HazardForm.Herd ? c.Size * c.Width * 0.25f : c.Form == HazardForm.Cone ? Math.PI * c.Size * c.Size * Math.Min(360, c.Width) / 360
                : Math.PI * (c.Size * c.Size - c.Inner * c.Inner) * (c.Form == HazardForm.Arc ? World.ArcSpan / 360 : 1);
            // The plague marshal's heaps of rats, a ring of them at once: a puff or two each, for the rats are to be seen.
            if (c.Form == HazardForm.Blot && c.Count > 3) return 3;
            // And its clouds few, for what they come out of is to be seen.
            if (c.Motif == SurgeMotif.Spore) return Math.Max(3, Math.Min(7, (int)(area / 900)));
            int most = Math.Max(10, SurgeMostPieces - 5 * Math.Max(0, c.Count - 1));
            return Math.Max(8, Math.Min(most, (int)(area / per)));
        }

        // Even places over a shape: a grid of the golden ratio, shaken a little.
        static (float Along, float Across) SurgeSpot(int seed, int i, int n, int salt) =>
            ((i + 0.2f + 0.6f * Rnd(seed, i, salt)) / n, (i * 0.618034f + 0.07f * Rnd(seed, i, salt + 1) + (seed & 7) / 8f) % 1);

        // The mark filling: what the blow is made of drawn in from the shape's rim, quicker and thicker as the moment
        // comes, and one pale line where it will start just before it lands. A loop.
        static void SurgeGather(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1);
            int n = Math.Min(16, 6 + SurgeCount(c, 900) / 2);
            var motif = c.Motif;
            for (int i = 0; i < n; i++)
            {
                float own = 0.75f - 0.35f * p, u = (t + own * Rnd(c.Seed, i, 801)) / own;
                int round = (int)u;
                u -= round;
                if (Rnd(c.Seed, i + 17 * round, 802) > 0.35f + 0.65f * p) continue;
                (float along, float across) = SurgeSpot(c.Seed + round, i, n, 803);
                var (x, y, way) = SurgeAt(c, along, across);
                float size = 5 + 7 * p, alpha = Math.Min(1, 3 * u) * (1 - u) * (0.5f + 0.7f * p);
                // Fire, spores and dust lift off the mark; everything else is drawn in towards it from above.
                if (motif == SurgeMotif.Flame) Tongue(o, x, y, size, u, i, c.Ramp);
                else if (motif == SurgeMotif.Spore) Put(o, FxShape.Lump, c.Ramp, Even(3 + 4 * u * p), 4 + (i & 3), x, y + 14 * u, alpha);
                else if (motif == SurgeMotif.Moss) Put(o, FxShape.Chunk, i % 3 == 1 ? FxRamp.Moss : FxRamp.MossStone, 3, 4 + (i & 3), x, y + 4 * (3 + 5 * p) * u * (1 - u), Math.Min(1, 2 * alpha + 0.2f));
                // Blisters rising in the floor itself, not off it.
                else if (motif == SurgeMotif.Slag) Put(o, FxShape.Lump, c.Ramp, Even(3 + 5 * u * p), (u < 0.6f ? 12 : 8) + ((int)(t * 12) + i & 3), x, y, Math.Min(1, 3 * u) * (0.35f + 0.6f * p));
                else if (motif == SurgeMotif.Feather)
                {
                    // Shaken loose and swept off, turning over: never on its point, since a feather standing in the floor
                    // is one that keeps the light off (WorldView.FallenApostle.Light).
                    float off = Rnd(c.Seed, i, 805) * 360, far = 26 * u * (0.5f + Rnd(c.Seed, i, 806));
                    Put(o, FxShape.Quill, c.Ramp, Even(5 + 4 * Rnd(c.Seed, i, 807)), 0, x + Cos(off) * far, y + Sin(off) * far * 0.6f + 9 * (float)System.Math.Sin(System.Math.PI * u), alpha, off + 70 * u);
                }
                else if (motif == SurgeMotif.Star)
                {
                    // Down out of the dark, fewer than the rest and each brighter as it nears the floor.
                    if (i % 2 == 0) Put(o, FxShape.Glint, i % 4 == 0 ? c.Glow : c.Ramp, Odd(3 + 6 * u), 0, x, y + 22 * (1 - u), Math.Min(1, 3 * u) * (0.4f + 0.6f * p));
                }
                else if (motif == SurgeMotif.Scale)
                {
                    // Grit jumping where the weight is about to come down, a coal among it here and there.
                    float hop = 9 * p * Sin(180 * u);
                    if (i % 3 == 0) Put(o, FxShape.Ember, c.Glow, 5, 0, x, y + 1.6f * hop, alpha, 90);
                    else Put(o, FxShape.Chunk, FxRamp.Dust, Even(3 + 3 * p), i & 3, x, y + hop, Math.Min(1, 3 * u) * (0.4f + 0.6f * p), 40 * i);
                }
                else if (motif == SurgeMotif.Petal)
                {
                    if (i % 2 == 0) Put(o, FxShape.Petal, c.Ramp, 3, (int)(u * 6 + i) & 3, x + 4 * Sin(300 * u + 70 * i), y + 12 * (1 - u), alpha);
                }
                else if (motif == SurgeMotif.Mote) Put(o, FxShape.Ember, c.Ramp, 5, u < 0.5f ? 0 : 1, x, y + 12 * u, alpha, 90);
                else if (motif == SurgeMotif.Blade || motif == SurgeMotif.Grass) Put(o, FxShape.Streak, c.Glow, Even(8 + 8 * p), 1, x, y + 8 * (1 - u), alpha, way + 90);
                else if (motif == SurgeMotif.Gear) Put(o, FxShape.Glint, c.Ramp, Odd(5 + 4 * p), 0, x, y, alpha);
                else Put(o, FxShape.Shard, c.Ramp, Even(size * u), 0, x, y + 3 * u, alpha, 90 + 30 * (Rnd(c.Seed, i, 805) - 0.5f));
            }
            if (p < 0.8f) return;
            float last = (p - 0.8f) / 0.2f;
            var middle = SurgeAt(c, c.Form == HazardForm.Circle || c.Form == HazardForm.Blot ? 0 : 0.5f, 0.5f);
            FxLayers.Light(o, c.Glow, Math.Min(150, SurgeReach(c)) * (0.5f + 0.7f * last), 0.7f * last, middle.X, middle.Y, 2);
        }

        static float SurgeReach(in BossContext c) => c.Form == HazardForm.Band || c.Form == HazardForm.Herd ? Math.Max(40, c.Width * 1.6f) : c.Form == HazardForm.Arc ? Math.Max(40, (c.Size - c.Inner) * 1.6f) : c.Size;

        // It lands: the motif stands up over all of the shape, first where the blow starts and running to where it ends,
        // tallest at its front, with sparks thrown along the way it runs.
        static float SurgeBurst(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = SurgeSeconds, run = 0.2f;
            int n = SurgeCount(c);
            // Lights along the front as it runs.
            float at = Out(U(t, 0, run)), glow = 1 - U(t, 0.1f, 0.6f);
            int lights = c.Count > 2 ? 1 : c.Form == HazardForm.Band || c.Form == HazardForm.Herd ? 3 : 1;
            for (int i = 0; i < lights; i++)
            {
                var (x, y, _) = c.Form == HazardForm.Circle || c.Form == HazardForm.Donut || c.Form == HazardForm.Gapped || c.Form == HazardForm.Blot ? (0f, 0f, 0f) : SurgeAt(c, lights == 1 ? at * 0.6f : at * (i + 0.5f) / lights, 0.5f);
                FxLayers.Light(o, c.Glow, Math.Min(190, SurgeReach(c) * 1.3f), glow, x, y, t < 0.07f ? 3 : 1);
            }
            for (int i = 0; i < n; i++)
            {
                (float along, float across) = SurgeSpot(c.Seed, i, n, 811);
                var (x, y, way) = SurgeAt(c, along, across);
                float u = (t - run * along) / (0.42f + 0.12f * Rnd(c.Seed, i, 813));
                if (u < 0 || u >= 1) continue;
                float tall = (c.Big ? 22 : 16) + 9 * Rnd(c.Seed, i, 814);
                SurgePiece(o, c, x, y, way, tall, u, i);
            }
            int sparks = Math.Max(4, 12 - 2 * c.Count);
            for (int i = 0; i < sparks; i++)
            {
                (float along, float across) = SurgeSpot(c.Seed, i, sparks, 821);
                var (x, y, way) = SurgeAt(c, along, across);
                float u = (t - run * along) / (0.35f + 0.25f * Rnd(c.Seed, i, 823));
                if (u < 0 || u >= 1) continue;
                float far = 26 * Out(u), up = 4 * 13 * u * (1 - u);
                Put(o, FxShape.Ember, c.Glow, 5, u < 0.5f ? 0 : 1, x + Cos(way) * far, y + Sin(way) * far + up, 1 - u, way);
            }
            return life;
        }

        // One piece of a landing, u its age from 0 to 1.
        static void SurgePiece(List<FxStamp> o, in BossContext c, float x, float y, float way, float tall, float u, int i)
        {
            float grown = Out(Math.Min(1, u / 0.16f)), fade = Math.Min(1, 2.4f * (1 - u));
            switch (c.Motif)
            {
                case SurgeMotif.Flame:
                    Tongue(o, x, y, tall, u, i, c.Ramp);
                    break;
                case SurgeMotif.Shard:
                    // Up out of the floor and standing, then dropped in pieces.
                    if (u < 0.6f) Put(o, FxShape.Shard, c.Ramp, Even(tall * grown), i % 3 == 0 ? 1 : 0, x, y + tall * grown * 0.4f, 1, 90 + 36 * (Rnd(c.Seed, i, 815) - 0.5f));
                    else Put(o, FxShape.Shard, c.Ramp, Even(tall * 0.4f), 2, x + 5 * (Rnd(c.Seed, i, 816) - 0.5f), y + tall * 0.4f * (1 - (u - 0.6f) / 0.4f), fade, 300 * u);
                    break;
                case SurgeMotif.Blade:
                    // Cuts lying across the way the blow runs, each a little turned from the last.
                    Put(o, FxShape.Cut, c.Ramp, Even(tall * 1.7f * grown), u < 0.3f ? 2 : u < 0.6f ? 5 : 9, x, y + 4, fade, way + 90 + 50 * (Rnd(c.Seed, i, 815) - 0.5f));
                    break;
                case SurgeMotif.Petal:
                    if (i % 2 == 0) Put(o, FxShape.Petal, c.Ramp, 3 + i % 4 / 2, (int)(u * 7 + i) & 3, x + Cos(way) * 18 * Out(u), y + Sin(way) * 18 * Out(u) + 4 * 7 * u * (1 - u), fade);
                    break;
                case SurgeMotif.Gear:
                    if (i % 2 == 0) Put(o, FxShape.Crack, c.Ramp, SkillFxArt.Step4(tall * 1.3f * grown), SkillFxArt.SplitFrame(i, u < 0.35f ? 0 : u < 0.7f ? 1 : 2), x, y, fade, way + 40 * (Rnd(c.Seed, i, 815) - 0.5f), true);
                    else Put(o, FxShape.Streak, c.Ramp, Even(tall * grown), 2, x, y + tall * 0.6f * Out(u), fade, 90);
                    break;
                case SurgeMotif.Slag:
                {
                    // A blister, then its drops thrown to either side and dulling as they fall.
                    int waver = (int)(u * 14) + i & 3;
                    if (i % 3 == 2) break;
                    if (u < 0.3f) Put(o, FxShape.Lump, c.Ramp, Even(tall * 0.55f * grown), (u < 0.1f ? 4 : 8) + waver, x, y + 2, 1);
                    else
                    {
                        float q = (u - 0.3f) / 0.7f, hop = 4 * tall * 0.8f * q * (1 - q);
                        int shade = Math.Min(4, 2 + (int)(q * 3)) * 4;
                        Put(o, FxShape.Lump, c.Ramp, Even(tall * 0.34f * (1 - 0.4f * q)), shade + waver, x - tall * 0.55f * q, y + hop, fade);
                        Put(o, FxShape.Lump, c.Ramp, Even(tall * 0.28f * (1 - 0.4f * q)), shade + (waver + 1 & 3), x + tall * 0.7f * q, y + hop * 0.75f, fade);
                        if (i % 3 == 0) Put(o, FxShape.Smoke, FxRamp.Danger, Even(8 + 10 * q), Math.Min(3, (int)(q * 4)), x, y + 5 + 14 * q, 0.55f * (1 - q));
                    }
                    break;
                }
                case SurgeMotif.Spore:
                    if (u < 0.35f) Put(o, FxShape.Lump, c.Ramp, Even(tall * 0.75f * grown), 4 + (i & 3), x, y + 3, 1);
                    else Put(o, FxShape.Smoke, c.Ramp, Even(tall * (0.6f + 0.5f * u)), Math.Min(3, (int)((u - 0.35f) / 0.65f * 4)), x + 6 * (Rnd(c.Seed, i, 815) - 0.5f), y + 14 * u, 0.85f * fade);
                    break;
                case SurgeMotif.Moss:
                    // Every other one, small, thrown along the way the blow runs.
                    if ((i & 1) == 0) Put(o, FxShape.Chunk, i % 6 == 2 ? FxRamp.Moss : FxRamp.MossStone, 3 + (i & 2) / 2, 4 + (i & 3), x + Cos(way) * 9 * Out(u), y + Sin(way) * 9 * Out(u) + 4 * (0.3f * tall + 3) * u * (1 - u), fade, 200 * u);
                    break;
                case SurgeMotif.Light:
                    if (i % 2 == 0) Put(o, FxShape.Glint, i % 4 == 0 ? c.Glow : c.Ramp, Odd(3 + tall * 0.42f * Sin(180 * u)), 1, x, y + 3, fade);
                    break;
                case SurgeMotif.Mote:
                    Put(o, FxShape.Ember, c.Ramp, 5, u < 0.6f ? 0 : 1, x + 5 * Sin(300 * u + 90 * i), y + tall * 1.3f * u, fade, 90);
                    break;
                case SurgeMotif.Star:
                    // A star comes down as a streak and flares where it touches the floor.
                    if (u < 0.22f) Put(o, FxShape.Streak, c.Glow, Even(tall * 1.1f), 1, x, y + tall * (1.6f - 6 * u), 1, 90);
                    else if (i % 3 != 2) Put(o, FxShape.Glint, i % 2 == 0 ? c.Glow : c.Ramp, Odd(tall * 0.95f * (1.1f - 0.7f * u)), 0, x, y + 3 * u, fade);
                    break;
                case SurgeMotif.Scale:
                {
                    // Up, over and down again: dark, then its hot side, then dark.
                    float hop = 4 * tall * 1.15f * u * (1 - u), turn = 540 * u + 70 * i;
                    bool hot = ((int)(turn / 180) & 1) == 0;
                    if (i % 4 == 3) Tongue(o, x, y, tall * 0.8f, u, i, c.Glow);
                    else Put(o, FxShape.Shard, hot ? c.Glow : c.Ramp, Even(tall * 0.62f * grown * (0.55f + 0.45f * Math.Abs(Cos(turn)))), i % 3 == 0 ? 1 : 0, x + Cos(way) * 9 * u, y + 3 + hop, fade, way + turn);
                    break;
                }
                case SurgeMotif.Grass:
                    // Cut off where the edge went by, up and over, and down the way the blow ran.
                    if (i % 2 == 0) Put(o, FxShape.Streak, c.Ramp, Even(5 + tall * 0.25f), 1, x + Cos(way) * 16 * Out(u), y + Sin(way) * 16 * Out(u) + 4 * 15 * u * (1 - u), fade, way + 60 + 260 * u * (i % 4 == 0 ? 1 : -1));
                    break;
                default:
                    // Down onto the floor from above, then torn along it the way the blow runs. Dark, and never left
                    // standing: a feather upright in the floor, and a white one, are what the fight is read by.
                    if (u < 0.24f) Put(o, FxShape.Quill, c.Ramp, Even(tall * 1.1f), 0, x, y + 24 * (1 - u / 0.24f), 1, way + 60 * (Rnd(c.Seed, i, 815) - 0.5f));
                    else if (i % 3 == 0) Put(o, FxShape.Cut, c.Ramp, Even(tall * 1.5f), u < 0.45f ? 2 : u < 0.7f ? 5 : 9, x, y + 2, fade, way + 36 * (Rnd(c.Seed, i, 815) - 0.5f));
                    else Put(o, FxShape.Quill, c.Ramp, Even(tall * 0.8f), 0, x + Cos(way) * 18 * Out(u), y + Sin(way) * 18 * Out(u) + 5 * Sin(180 * u), 0.75f * fade, way + 50 * (Rnd(c.Seed, i, 815) - 0.5f));
                    break;
            }
        }

        // What is left where it landed, fewer and fewer: small fires, stubs of crystal, cuts and splits that glow, spores,
        // slits where feathers went in, and stars that twinkle. Where the same beat
        // will fall again (Big, in the colour of what comes again) they do not die down until it has: Progress is then
        // how many seconds that is, so that the floor itself says it is not done.
        static float SurgeAsh(in BossContext c, float t, List<FxStamp> o)
        {
            float life = c.Big ? c.Progress : SurgeAshSeconds;
            float left = c.Big ? 1 : 1 - U(t, 0.4f, life);
            int n = Math.Min(SurgeAshPieces, 5 + SurgeCount(c, 700) / 3);
            for (int i = 0; i < n; i++)
            {
                if (c.Motif != SurgeMotif.Flame && c.Motif != SurgeMotif.Spore)
                {
                    SurgeStub(o, c, t, left, i, n);
                    continue;
                }
                float own = 0.9f + 0.5f * Rnd(c.Seed, i, 831), u = (t + own * Rnd(c.Seed, i, 832)) / own;
                int round = (int)u;
                u -= round;
                if (Rnd(c.Seed, i + 23 * round, 833) > left) continue;
                (float along, float across) = SurgeSpot(c.Seed + 3 * round, i, n, 834);
                var (x, y, _) = SurgeAt(c, along, across);
                float alpha = Math.Min(1, 4 * u) * (1 - u) * 0.9f;
                if (c.Motif == SurgeMotif.Flame) Tongue(o, x, y, 7 + 4 * left, u, i, c.Ramp);
                else Put(o, FxShape.Smoke, c.Ramp, 12, Math.Min(3, (int)(u * 4)), x, y + 10 * u, alpha);
            }
            var middle = c.Form == HazardForm.Band || c.Form == HazardForm.Herd || c.Form == HazardForm.Cone || c.Form == HazardForm.Arc ? SurgeAt(c, 0.5f, 0.5f) : default;
            if (left > 0.2f) FxLayers.Light(o, c.Glow, Math.Min(110, SurgeReach(c)), 0.22f * left, middle.X, middle.Y, 0);
            return life;
        }

        // A piece left standing in the floor, or a mark in it that glows: each keeps its place, and they go one by one.
        static void SurgeStub(List<FxStamp> o, in BossContext c, float t, float left, int i, int n)
        {
            float stays = (i + 0.5f) / n, fade = c.Big ? 1 : U(left, stays * 0.8f, stays * 0.8f + 0.2f);
            if (fade <= 0) return;
            (float along, float across) = SurgeSpot(c.Seed, i, n, 834);
            var (x, y, way) = SurgeAt(c, along, across);
            float lean = Rnd(c.Seed, i, 835) - 0.5f, tall = 8 + 5 * Rnd(c.Seed, i, 836), beat = 0.6f + 0.4f * Sin(t * 260 + i * 70);
            switch (c.Motif)
            {
                case SurgeMotif.Shard:
                    Put(o, FxShape.Shard, c.Ramp, Even(tall), i % 3 == 0 ? 1 : 0, x, y + tall * 0.35f, fade, 90 + 50 * lean);
                    break;
                case SurgeMotif.Blade:
                    Put(o, FxShape.Cut, c.Ramp, Even(tall * 2), 9, x, y, fade * beat, way + 90 + 60 * lean, true);
                    break;
                case SurgeMotif.Petal:
                    if (i % 2 == 0) Put(o, FxShape.Petal, c.Ramp, 3, i / 2 & 3, x, y, 0.7f * fade, 0, true);
                    break;
                case SurgeMotif.Gear:
                    Put(o, FxShape.Crack, c.Ramp, SkillFxArt.Step4(tall * 1.4f), SkillFxArt.SplitFrame(i, 1), x, y, fade * beat, way + 70 * lean, true);
                    break;
                case SurgeMotif.Slag:
                    // Clots going dark where they fell, a thread of ash off some.
                    Put(o, FxShape.Lump, c.Ramp, Even(tall * 0.6f), (c.Big ? 8 : left > stays * 0.8f + 0.35f ? 12 : 16) + (i & 3), x, y, fade);
                    if (i % 3 == 0)
                    {
                        float rise = SkillFx.Frac(t * 0.9f + stays);
                        Put(o, FxShape.Smoke, FxRamp.Smoke, Even(6 + 6 * rise), Math.Min(3, (int)(rise * 4)), x, y + 4 + 14 * rise, 0.45f * fade * (1 - rise));
                    }
                    break;
                case SurgeMotif.Moss:
                    Put(o, FxShape.Chunk, i % 4 == 1 ? FxRamp.Moss : FxRamp.MossStone, 3, 4 + (i & 3), x, y, 0.8f * fade, 0, true);
                    break;
                case SurgeMotif.Light:
                    Put(o, FxShape.Glint, i % 3 == 0 ? c.Glow : c.Ramp, Odd(tall * (0.25f + 0.4f * beat)), 1, x, y, fade * beat);
                    break;
                case SurgeMotif.Mote:
                    if (i % 2 == 0) Put(o, FxShape.Ember, c.Ramp, 5, 1, x, y + 5 * beat, fade * beat, 90);
                    break;
                case SurgeMotif.Star:
                    // Few, and they twinkle.
                    if (i % 2 == 0) Put(o, FxShape.Glint, i % 4 == 0 ? c.Glow : c.Ramp, Odd(tall * (0.45f + 0.35f * beat)), 0, x, y, fade * beat);
                    break;
                case SurgeMotif.Scale:
                    // Splits in the floor still red inside, a scale stuck in it by some.
                    Put(o, FxShape.Crack, i % 2 == 0 ? c.Glow : FxRamp.Danger, SkillFxArt.Step4(tall * 1.5f), SkillFxArt.SplitFrame(i, 1), x, y, fade * beat, way + 80 * lean, true);
                    if (i % 3 == 0) Put(o, FxShape.Shard, c.Ramp, Even(tall * 0.7f), 0, x + 3, y + 3, fade, 90 + 60 * lean);
                    break;
                case SurgeMotif.Grass:
                    // Where the blades came down.
                    if (i % 2 == 0) Put(o, FxShape.Streak, c.Ramp, 6, 2, x, y, 0.8f * fade, way + 140 * lean, true);
                    break;
                default:
                    // The slits its feathers left, glowing in the floor.
                    Put(o, FxShape.Cut, c.Ramp, Even(tall * 1.8f), 9, x, y, fade * beat, way + 60 * lean, true);
                    break;
            }
        }

        // A blow that will come again across the arena: a light that leaves where it fell and runs over the floor to
        // where it will (the origin is where it fell, Dir and Size the way there), and beats there until its mark shows.
        // Progress is how many seconds it has for the way.
        static float SurgeThread(in BossContext c, float t, List<FxStamp> o)
        {
            float life = Math.Max(0.3f, c.Progress), head = c.Size * Out(U(t, 0, life * 0.85f)), dx = Cos(c.Dir), dy = Sin(c.Dir);
            for (int i = 0; i < 9; i++)
            {
                float far = head - i * 11;
                if (far < 0) break;
                float sway = 5 * Sin(t * 700 + i * 50) * (i / 9f);
                Put(o, i == 0 ? FxShape.Wisp : FxShape.Lump, c.Ramp, i == 0 ? 9 : Even(7 - i * 0.6f), i == 0 ? 0 : 4 * Math.Min(4, 1 + i / 2) + (i & 3), dx * far - dy * sway, dy * far + dx * sway, 1 - i / 10f, i == 0 ? c.Dir : 0);
            }
            FxLayers.Light(o, c.Ramp, 42, 0.7f, dx * head, dy * head, 2);
            return life;
        }

        static bool Surges(BossFx fx, in BossContext c, float t, List<FxStamp> o, out float life)
        {
            switch (fx)
            {
                case BossFx.SurgeGather: SurgeGather(c, t, o); life = float.MaxValue; return true;
                case BossFx.SurgeBurst: life = SurgeBurst(c, t, o); return true;
                case BossFx.SurgeAsh: life = SurgeAsh(c, t, o); return true;
                case BossFx.SurgeThread: life = SurgeThread(c, t, o); return true;
                default: life = 0; return false;
            }
        }
    }
}
