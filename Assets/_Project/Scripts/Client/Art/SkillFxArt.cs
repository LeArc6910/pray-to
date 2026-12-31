using System;

namespace Game.Client
{
    // The pieces a skill's effect is put together from (SkillFx, Docs/SkillEffects.md): flames, shards of ice, bolts,
    // crescents of steel, cracks, wisps and so on. Each is drawn as shades 0 to 3 (dark, mid, light, core) and coloured
    // by an element's short ramp, so one drawing serves every element and each element keeps a mid-range body with its
    // brightest value only at a core or a tip. Hard-edged, a world pixel a pixel, like everything else.
    enum FxShape : byte
    {
        // A thin crisp ring: size its diameter, frame its thickness (1 to 3).
        Edge,
        // The same ring broken into arcs (BrokenFrame).
        Broken,
        // A tongue of flame, size its height, four frames of flicker.
        Flame,
        // A square of size pixels in shade frame.
        Dot,
        // A puff of smoke, dust or mist: frames 0 to 3 thinning out.
        Smoke,
        // An explosion's ball: frames 0 to 5 from a bright core to dark scraps.
        Blob,
        // A sharp crystal pointing +x, size its length; frame 1 is a lance with a bright spine, frame 2 a stout gem
        // with a dark rim.
        Shard,
        // A jagged bolt along +x, size its length; frames 0 to 5 are different bolts, +8 a thick one,
        // +16 one with a halo in the element's turned colour.
        Bolt,
        // An arc of steel round +x, size its radius, frame how many degrees wide.
        Crescent,
        // A crack in the ground along +x, size its length, four kinds. Kinds 4 and up are a split that glows and
        // cools (SkillFxArt.SplitFrame): thick at its root, bent once, in one colour.
        Crack,
        // A bit of rubble, size 2 to 5. Kinds 4 to 7 are a dark rock thrown up, lit on top (size 3 to 6).
        Chunk,
        // A streak pointing +x with its bright head at the right, size its length, frame its thickness (1 to 3).
        Streak,
        // An arrow pointing +x.
        Arrow,
        // A plus sign, size 3 or 5.
        Plus,
        // A wisp with its round head at the right and a wavering tail, size the head's diameter.
        Wisp,
        // A rune circle on the ground, size its diameter, frame its turn.
        Rune,
        // A four-pointed glint, size its span; frame 0 thin, 1 with a bright heart, 2 with diagonal ticks.
        Glint,
        // Four arcs with ticks pointing in, size its diameter.
        Reticle,
        // A ball of fire with its head at the right and a tail of flame, size the head's diameter, three frames.
        Fireball,
        // A burn left on the ground, size its diameter. Kinds 4 to 7 are soot with a ragged, thinning rim.
        Scorch,
        // A shadow on the ground, size its width.
        Shadow,
        // A dashed line along +x, size its length, four frames walking along it.
        Tether,
        // A sword's blade pointing +x, size its length. Frame 1 is a great sword of light: a broad blade with a pale
        // core, a cross guard and a grip.
        Blade,
        // A leaf, two frames.
        Leaf,
        // The caster's own picture, tinted (the view fills it in; nothing is drawn here).
        Ghost,

        // ---- the shared layers of the effects rework (E3, Docs/EffectsRework.md 8; drawn in SkillFxArt.Layers) ----

        // A blast's ball in one picture: a white flash, then lumps of red, orange, yellow and a pale core with edges
        // that waver, swelling fast and hollowing into smoke from the middle. Size the blast's reach across (the
        // picture is a little larger), frames 0 to 8 its life (BurstFrame), +16 for each of four different balls.
        Burst,
        // The smoke a ball leaves: a lump that empties from the middle, frames 0 to 5.
        Pall,
        // A puff of smoke on its way up, frames 0 to 5 from dark and solid to pale scraps.
        Plume,
        // A spark pointing +x with the streak it leaves, size its length (2 to 8), frame how far it has cooled (0 to 2).
        Ember,
        // A shock wave's ring, size its diameter, frames 0 to 3 from a bright band to scattered dots.
        Shock,
        // A soft light on the floor in three bands, size its diameter: only under the largest blasts.
        Glow,
        // No picture: a light for the light map, for this moment. Size its radius in pixels, Alpha how strong,
        // Frame which of the ramp's colours (0 to 3). At most three an effect, twelve on screen (FxLayers.Light).
        Light,

        // ---- ordinary monsters' pieces (E5, Docs/EffectsRework.md 9; drawn in SkillFxArt.Layers) ----

        // What a blow left lying on the floor: a lumpy pool with a dark edge, lighter within and a pale patch off
        // its middle. Size its diameter, frames 0 to 3 its edge slowly heaving.
        Puddle,
        // A dotted ring at the true reach, for what still hurts where it lies: size its diameter, frames 0 and 1 the
        // dots stepping round.
        Dashes,

        // A pool lying along a line (F2): Puddle drawn out into a band with round ends, along +x. Size how wide it is
        // (its ends' diameter), frame its length between the ends' middles and one of four heaves (StripFrame).
        Strip,
        // Dashes round such a band, at its true reach: the same size and frame (two steps of the dots).
        StripDashes,

        // ---- the players' skills (E4, Docs/EffectsRework.md 10; drawn in SkillFxArt.Layers) ----

        // A lump with a wavering edge in one of the element's five colours: a comet's tail, a mote of frost. Size its
        // diameter, frame the shade (0 core to 4 darkest) times four plus one of four wavers.
        Lump,
        // The element lying over the floor (frost, a charged or blessed floor): a thin patch, lighter within, its
        // ragged rim thinned in a pattern, a few pale flecks. Size its diameter, frames 0 to 3 four patches.
        Wash,
        // A blade's smear round +x: thick and pale at its head, thinning behind to dots. Size its radius, frame how
        // many degrees wide.
        Smear,

        // ---- the bosses' own effects (E6, Docs/EffectsRework.md 11; drawn in SkillFxArt.Layers) ----

        // A stretch of a beam of light along +x, 32 pixels long so stretches laid end to end join: a pale core inside
        // two shells, its edges rippling. Size how thick it is, frames 0 to 3 the ripple running along it.
        Beam,
        // A spear pointing +x, size its length: a thin shaft and a leaf of a head. Frame 1 is its afterimage.
        Spear,
        // Sand pouring: a streak of grains along +x, thick at its head and scattering behind. Size its length,
        // frames 0 to 3 the grains running.
        Grains,

        // ---- the knight's (Docs/ClassW1/knight.md) ----

        // A shield. Frame 0 a kite shield seen from the front, size its height: a rim, a face lit from the upper left
        // and a gold cross. Frame 1 the same in light alone (a ward: its rim and cross, the face thin). Frames 2 and 3
        // a round shield seen flat as it spins through the air, size its diameter, its gleam on one side then the other.
        Shield,
        // A small sign (SkillFxArt.Signs.cs): frame which one (SignNote and on), size 1 as drawn or 2 doubled.
        Sign,

        // ---- the samurai's (Docs/ClassW2/samurai.md) ----

        // A cherry petal in the element's colours, size 3 to 5; frames 0 to 3 are it tumbling (broad, turned, edge
        // on, turned the other way).
        Petal,
        // The line a cut leaves along +x, size its length: a blade of light with a point at each end and full in the
        // middle. Frame its thickness (1 to 3), +4 fading (no white core), +8 nearly gone (thinned to a pattern).
        Cut,
        // A crescent moon round +x, size its radius, frame how many degrees wide: full in the middle and drawn out
        // to a point at each end, its bright edge the outer one.
        Moon,

        // ---- the necromancer's (Docs/ClassW2/necromancer.md; drawn in SkillFx.Necromancer.cs) ----

        // A bone. Frame 0 a long bone along +x, size its length. Frames 1 and 5 a skull from the front (5 with its eyes
        // lit), size its width. Frames 2 and 3 a rib standing out of the floor, its tip curving to +x or -x, size its
        // height. Frame 4 a hand of bone reaching up.
        Bone,
        // The druid's growing things (SkillFxArt.Druid, the Sprig kinds): a leaf blade pointing +x, a thorned vine
        // along +x, a root tapering to +x, a paw print with its toes up, and a claw's curved cut along +x. Size its
        // length (a paw's width).
        Sprig,
        // The black-winged apostle's feather along +x, its point to the right (FallenApostleArt.Lair). Size its length,
        // frame 1 a white one.
        Quill,

        // ---- the large pieces of the reworked class effects, for every class (SkillFxArt.Big.cs) ----

        // A blade's whole broad sweep round +x, size its radius, frame from ArcFrame (degrees, how worn, which way).
        Arc,
        // The light gone from the floor, size its diameter. For the Ground layer, under a boss's marks.
        Dusk,
        // A five petalled flower from above, size its diameter: frames 0 to 3 opening, half, open, coming apart.
        Bloom,
        // A swallow flying along +x, size its length: frames 0 to 2 wings wide, drawn in, folded back.
        Bird,
        // The moon, size its diameter: frame 0 full, 1 to 5 waning to a thin crescent (its bright side toward -x), 8 only its rim.
        Luna,
        // Space cut open along +x, size its length, frame from RentFrame (how wide, which).
        Rent,
        // A drift of petals (leaves, flakes, embers by its colours) round +x, a sixth of a turn each way, size its radius:
        // frames 0 to 3 four scatters. One piece for some two dozen of them, for a storm.
        Swarm,

        // ---- the black hydra's alone (EB9, SkillFxArt.Lake.cs) ----

        // A hooked tooth, a ripple on still water, the print of a wet neck's scales, what a drop throws up, a length of
        // standing water, wet floor, a wave's front, a length of a jet, the groove one leaves, a shape under the water,
        // a drop on its way.
        Fang, Ripple, Scales, Crown, Column, Slick, Crest, Gush, Furrow, Murk, Bead,

        // ---- the widest pieces and the staging, for every class (SkillFxArt.Grand.cs, SkillFx.Grand.cs) ----

        // One colour over the whole screen (VeilColour). On the ground, the floor sunk in dark under every mark; over
        // everything, a flash. Only for the one whose skill it is: another player's screen never shows it.
        Veil,
        // No picture: the view shakes by Alpha, for the one whose skill it is.
        Shake,
        // Soft light round a point, size its diameter: 0 round, 1 lying flat, 2 with an empty heart.
        Halo,
        // Spikes of light from a point, size their span: 0 to 3 four throws, +4 thinning.
        Rays,
        // A great wave with a broad comb behind its rim, size its diameter, frames 0 to 3 as it spends itself.
        Wave,
        // A column of light on its foot, size its width, frame from PillarFrame.
        Pillar,
        // A bank of cloud or dust, size its width, frame from BillowFrame.
        Billow,
        // Dozens of bits in one picture, size its diameter: Motes, Falling, Shards, Outward, +0 to 3 four scatters.
        Field,
        // The red dragon's (RedDragonArt.Fx.cs): a broken rock, size how far across, frame 0 to 3 four of them and +4
        // gone cold; a tongue of fire lying along the way it was blown, size its length, frame from RedDragonArt.JetFrame.
        Boulder,
        Jet,
        // The silk mother's egg and sac (SkillFxArt.SilkEgg.cs), size its height.
        SilkEgg,

        // ---- each class's own great shapes, a file for each (SkillFxArt.New.<Class>.cs) ----
        OfWarrior,
        OfFireMage,
        OfArcher,
        OfPriest,
        OfSummoner,
        OfStormCaller,
        OfCryomancer,
        OfBerserker,
        OfRogue,
        OfSamurai,
        OfNecromancer,
        OfDruid,
        OfMonk,
        OfWarden,
        OfBard,
        OfChronomancer,
        OfGunner,
        OfHunter,
        OfAlchemist,
        // The artillerist's great pieces (SkillFxArt.New.Artillery.cs).
        OfArtillery,
    }

    // An element's colours, dark to core.
    enum FxRamp : byte
    {
        Fire,
        Cold,
        Bolt,
        Steel,
        Dust,
        Spirit,
        Heal,
        Wind,
        Smoke,
        Gold,
        // Pale mist, for what cold leaves behind.
        Mist,
        // Monsters' effects (2026-11-21, MonsterFx): the red of an enemy's mark on the ground, the violet of a call
        // and of the void, and greys that the view tints with a monster's own colour.
        Danger,
        Violet,
        Plain,
        // The bosses' own elements (E6, Docs/EffectsRework.md 11): the pink of the crystal queen's light and the
        // warm yellow of the antlion's sand.
        Crystal,
        Sand,
        // The priest's light: white with a warm cream edge, paler and less yellow than the gold beside it.
        Holy,
        // The berserker's blood: a dark crimson with iron in it, deeper than the red of an enemy's mark.
        Blood,
        // The W2 classes' (Docs/ClassW2): the rogue's shadow violet, smokier and darker than the void's; the samurai's
        // cherry pink; the necromancer's pale soul green; the druid's leaf green, yellower than healing's.
        Shade,
        Blossom,
        Soul,
        Leaf,
        // The old demon king's black fire: violet black at its heart, crimson, then a hot red edge.
        Blackfire,
        // Its flames alone, turned inside out: a hot edge round a heart that is nearly black.
        Blackflame,
        // The cave warden's temple: grey-green stone long under moss, and the moss itself.
        MossStone,
        Moss,
        // The void devourer's: the deep blue of the night in it with white star dust at its heart.
        Night,
        // Hero Kyle's own sword: the navy of the hour before the sun is up, with a pale edge.
        Dawn,
        // The black hydra's lake: deep green water with a pale lip, and the black water its three throats bring up.
        Lake,
        Blackwater,
        // The W3 classes' (Docs/ClassW3): the gunner's burning powder, soot to a white-hot heart, browner and hotter than a
        // mage's fire; the hunter's hide, rope and bone.
        Powder,
        Hide,
        // The alchemist's glass-bright teal, and the five bottles' liquids: acid, balm, strength, haste and guard.
        Elixir,
        Vitriol,
        Balm,
        Vigor,
        Gale,
        Bulwark,
        // Polished brass, lit by lamps: the artillerist's ironwork.
        Brass,
        // Turned earth in its own shade: grooves and splits in a floor, which no lit colour can show.
        Soil,
    }

    static partial class SkillFxArt
    {
        // Dark, mid, light, core. The cores are pale, never pure white over a large area; the darks stay off black
        // (Docs/SkillEffects.md, rule 4). Fire leans to amber and yellow, away from the red of a boss's telegraph.
        static readonly Rgba[][] Ramps =
        {
            new[] { Rgba.Hex("#8A3414"), Rgba.Hex("#E8701E"), Rgba.Hex("#FFB42E"), Rgba.Hex("#FFF0B0") },
            new[] { Rgba.Hex("#3A6EA8"), Rgba.Hex("#6FB8E8"), Rgba.Hex("#B4E6FA"), Rgba.Hex("#F0FBFF") },
            new[] { Rgba.Hex("#B08A28"), Rgba.Hex("#F0D048"), Rgba.Hex("#FFF4A0"), Rgba.Hex("#FFFFF0") },
            new[] { Rgba.Hex("#5A6478"), Rgba.Hex("#A8B4C8"), Rgba.Hex("#DCE4F0"), Rgba.Hex("#FFFFFF") },
            new[] { Rgba.Hex("#6E5E4A"), Rgba.Hex("#A8947A"), Rgba.Hex("#CDBBA0"), Rgba.Hex("#E6DAC4") },
            new[] { Rgba.Hex("#1E7A78"), Rgba.Hex("#3CC8B4"), Rgba.Hex("#8CF0DC"), Rgba.Hex("#E0FFF6") },
            new[] { Rgba.Hex("#2E8A3A"), Rgba.Hex("#5CD860"), Rgba.Hex("#C8F07A"), Rgba.Hex("#FFF6B0") },
            new[] { Rgba.Hex("#6E9A8A"), Rgba.Hex("#A8D4C0"), Rgba.Hex("#D8F0E4"), Rgba.Hex("#FFFFFF") },
            new[] { Rgba.Hex("#3A3440"), Rgba.Hex("#5A525E"), Rgba.Hex("#7C7280"), Rgba.Hex("#9A909C") },
            new[] { Rgba.Hex("#9A5A1E"), Rgba.Hex("#E0A030"), Rgba.Hex("#FFD860"), Rgba.Hex("#FFF6C0") },
            new[] { Rgba.Hex("#8AA8C0"), Rgba.Hex("#B4CCDC"), Rgba.Hex("#DCEAF2"), Rgba.Hex("#F4FAFF") },
            new[] { Rgba.Hex("#8A1E1A"), Rgba.Hex("#E03A30"), Rgba.Hex("#FF5A48"), Rgba.Hex("#FFC8B8") },
            new[] { Rgba.Hex("#4A2A8A"), Rgba.Hex("#9058E0"), Rgba.Hex("#C49CFF"), Rgba.Hex("#F0E4FF") },
            new[] { Rgba.Hex("#5E5E5E"), Rgba.Hex("#A8A8A8"), Rgba.Hex("#E0E0E0"), Rgba.Hex("#FFFFFF") },
            new[] { Rgba.Hex("#A84AC0"), Rgba.Hex("#F07CD0"), Rgba.Hex("#FFC0E8"), Rgba.Hex("#FFF4FF") },
            new[] { Rgba.Hex("#8A6A32"), Rgba.Hex("#C8A050"), Rgba.Hex("#E8CC84"), Rgba.Hex("#FFF0C0") },
            new[] { Rgba.Hex("#C09A58"), Rgba.Hex("#F4DFA0"), Rgba.Hex("#FFF7DC"), Rgba.Hex("#FFFFFF") },
            new[] { Rgba.Hex("#5E1018"), Rgba.Hex("#A01C26"), Rgba.Hex("#D23A3A"), Rgba.Hex("#F2A898") },
            new[] { Rgba.Hex("#3A2A5E"), Rgba.Hex("#6A4CB0"), Rgba.Hex("#A488E0"), Rgba.Hex("#E0D2FA") },
            new[] { Rgba.Hex("#B04A72"), Rgba.Hex("#E87A9E"), Rgba.Hex("#FFB8CC"), Rgba.Hex("#FFF0F4") },
            new[] { Rgba.Hex("#2E7A5A"), Rgba.Hex("#5CC890"), Rgba.Hex("#A8F0C8"), Rgba.Hex("#F0FFF6") },
            new[] { Rgba.Hex("#3A6A20"), Rgba.Hex("#6FB848"), Rgba.Hex("#B4E070"), Rgba.Hex("#F4FFC8") },
            new[] { Rgba.Hex("#2C0E42"), Rgba.Hex("#841A4E"), Rgba.Hex("#E63A2E"), Rgba.Hex("#FFC890") },
            new[] { Rgba.Hex("#F0502E"), Rgba.Hex("#9A1C50"), Rgba.Hex("#4A1468"), Rgba.Hex("#1C0A2C") },
            new[] { Rgba.Hex("#3E4636"), Rgba.Hex("#747A66"), Rgba.Hex("#A9AA92"), Rgba.Hex("#DAD6C0") },
            new[] { Rgba.Hex("#264E1F"), Rgba.Hex("#3F6E33"), Rgba.Hex("#65864C"), Rgba.Hex("#A2B87C") },
            new[] { Rgba.Hex("#16245E"), Rgba.Hex("#2F55A8"), Rgba.Hex("#8FB4EC"), Rgba.Hex("#F4F8FF") },
            new[] { Rgba.Hex("#1E2C5E"), Rgba.Hex("#4468CC"), Rgba.Hex("#9CBCF6"), Rgba.Hex("#F0F6FF") },
            new[] { Rgba.Hex("#13505A"), Rgba.Hex("#1F8F8E"), Rgba.Hex("#6BDCC9"), Rgba.Hex("#F0FFFA") },
            new[] { Rgba.Hex("#0C2630"), Rgba.Hex("#1B4A54"), Rgba.Hex("#4FA79F"), Rgba.Hex("#C8F6E6") },
            new[] { Rgba.Hex("#5A3A2C"), Rgba.Hex("#D8762E"), Rgba.Hex("#FFCF6A"), Rgba.Hex("#FFFBE6") },
            new[] { Rgba.Hex("#4E3420"), Rgba.Hex("#96683A"), Rgba.Hex("#CFA66C"), Rgba.Hex("#F4E8CC") },
            new[] { Rgba.Hex("#0C5E70"), Rgba.Hex("#16B4B8"), Rgba.Hex("#6EF0E0"), Rgba.Hex("#F0FFFC") },
            new[] { Rgba.Hex("#66700E"), Rgba.Hex("#B8CC1E"), Rgba.Hex("#E6F25C"), Rgba.Hex("#FCFFD6") },
            new[] { Rgba.Hex("#1E7A56"), Rgba.Hex("#3CD88E"), Rgba.Hex("#9CF8C4"), Rgba.Hex("#F2FFF2") },
            new[] { Rgba.Hex("#9A4A14"), Rgba.Hex("#F0902A"), Rgba.Hex("#FFC466"), Rgba.Hex("#FFF4D4") },
            new[] { Rgba.Hex("#1E5A9A"), Rgba.Hex("#46AEEE"), Rgba.Hex("#A2DEFF"), Rgba.Hex("#F4FCFF") },
            new[] { Rgba.Hex("#45389A"), Rgba.Hex("#8674EA"), Rgba.Hex("#BEB2FF"), Rgba.Hex("#F4F0FF") },
            new[] { Rgba.Hex("#4A3418"), Rgba.Hex("#A87428"), Rgba.Hex("#EBC04E"), Rgba.Hex("#FFF6CE") },
            new[] { Rgba.Hex("#2E2019"), Rgba.Hex("#261A15"), Rgba.Hex("#34241B"), Rgba.Hex("#4A3526") },
        };

        public static Rgba[] Ramp(FxRamp ramp) => Ramps[(int)ramp];

        // Which arcs a broken ring has: its thickness (1 to 3), how many arcs (3 to 8) and a turn of some steps.
        public static int BrokenFrame(int thick, int arcs, int turn = 0) => (Math.Clamp(thick, 1, 3) - 1) + 3 * (Math.Clamp(arcs, 3, 8) - 3) + 18 * (turn & 7);

        // Ring sizes in steps (two pixels while small, four when large), so a growing ring makes few pictures.
        public static int Even(float diameter) => diameter <= 48 ? Math.Max(4, 2 * (int)Math.Round(diameter / 2)) : Math.Min(160, 4 * (int)Math.Round(diameter / 4));

        // A band's frame: its length between its ends' middles in pixels (kept to steps of four, up to 508) and which
        // of four heaves (two steps, of its dashes).
        public static int StripFrame(float length, int heave) => Math.Clamp((int)Math.Round(length / 4), 0, 127) * 4 + (heave & 3);

        public static int Step4(float length) => Math.Clamp(4 * (int)Math.Round(length / 4), 4, 128);

        public static PixelImage Draw(FxShape shape, FxRamp ramp, int size, int frame)
        {
            var r = Ramp(ramp);
            size = Math.Max(1, size);
            switch (shape)
            {
                case FxShape.Edge: return Ring(r, size, Math.Clamp(frame, 1, 3), 0, 0);
                case FxShape.Broken: return Ring(r, size, 1 + frame % 3, 3 + frame / 3 % 6, frame / 18);
                case FxShape.Flame: return Flame(r, size, frame & 3);
                case FxShape.Dot: return Dot(r, size, frame);
                case FxShape.Smoke: return Smoke(r, size, frame);
                case FxShape.Blob: return Blob(r, size, frame);
                case FxShape.Shard: return Shard(r, size, frame);
                case FxShape.Bolt: return Bolt(r, size, frame, Ramp5(ramp)[3]);
                case FxShape.Crescent: return Crescent(r, size, frame);
                case FxShape.Crack: return Crack(r, size, frame);
                case FxShape.Chunk: return Chunk(r, size, frame);
                case FxShape.Streak: return Streak(r, size, Math.Clamp(frame, 1, 3));
                case FxShape.Arrow: return Arrow(r, size);
                case FxShape.Plus: return Plus(r, size);
                case FxShape.Wisp: return Wisp(r, size, frame);
                case FxShape.Rune: return Rune(r, size, frame);
                case FxShape.Glint: return Glint(r, size, frame);
                case FxShape.Reticle: return Reticle(r, size);
                case FxShape.Fireball: return Fireball(r, size, frame);
                case FxShape.Scorch: return Scorch(r, size, frame);
                case FxShape.Shadow: return Shadow(size);
                case FxShape.Tether: return Tether(r, size, frame);
                case FxShape.Blade: return frame == 1 ? GreatBlade(r, size) : Blade(r, size);
                case FxShape.Leaf: return Leaf(r, frame);
                case FxShape.Burst: return Burst(Ramp5(ramp), size, frame);
                case FxShape.Pall: return Pall(size, frame);
                case FxShape.Plume: return Plume(size, frame);
                case FxShape.Ember: return Ember(Ramp5(ramp), size, frame);
                case FxShape.Shock: return Shock(Ramp5(ramp), size, frame);
                case FxShape.Glow: return Glow(r, size);
                case FxShape.Puddle: return Puddle(Ramp5(ramp), size, frame);
                case FxShape.Dashes: return Dashes(r, size, frame);
                case FxShape.Strip: return Strip(Ramp5(ramp), size, frame);
                case FxShape.StripDashes: return StripDashes(r, size, frame);
                case FxShape.Lump: return Lump(Ramp5(ramp), size, frame);
                case FxShape.Wash: return Wash(Ramp5(ramp), size, frame);
                case FxShape.Smear: return Smear(Ramp5(ramp), size, frame);
                case FxShape.Beam: return Beam(Ramp5(ramp), size, frame);
                case FxShape.Spear: return Spear(Ramp5(ramp), size, frame);
                case FxShape.Grains: return Grains(Ramp5(ramp), size, frame);
                case FxShape.Shield: return Shield(r, size, frame);
                case FxShape.Sign: return Sign(r, size, frame);
                case FxShape.Petal: return Petal(r, size, frame);
                case FxShape.Cut: return Cut(r, size, frame);
                case FxShape.Moon: return Moon(r, size, frame);
                case FxShape.Bone: return Bone(r, size, frame);
                case FxShape.Sprig: return Sprig(r, size, frame);
                case FxShape.Arc: return Arc(Ramp5(ramp), size, frame);
                case FxShape.Dusk: return Dusk(Ramp5(ramp), size);
                case FxShape.Bloom: return Bloom(Ramp5(ramp), size, frame);
                case FxShape.Bird: return Bird(Ramp5(ramp), size, frame);
                case FxShape.Luna: return Luna(Ramp5(ramp), size, frame);
                case FxShape.Swarm: return Swarm(Ramp5(ramp), size, frame);
                case FxShape.Rent: return Rent(Ramp5(ramp), size, frame);
                case FxShape.Fang: return Fang(Ramp5(ramp), size, frame);
                case FxShape.Ripple: return Ripple(Ramp5(ramp), size, frame);
                case FxShape.Scales: return Scales(Ramp5(ramp), size, frame);
                case FxShape.Crown: return Crown(Ramp5(ramp), size, frame);
                case FxShape.Column: return Column(Ramp5(ramp), size, frame);
                case FxShape.Slick: return Slick(Ramp5(ramp), size, frame);
                case FxShape.Crest: return Crest(Ramp5(ramp), size, frame);
                case FxShape.Gush: return Gush(Ramp5(ramp), size, frame);
                case FxShape.Furrow: return Furrow(Ramp5(ramp), size, frame);
                case FxShape.Murk: return Murk(Ramp5(ramp), size, frame);
                case FxShape.Bead: return Bead(Ramp5(ramp), size, frame);
                case FxShape.Quill: return FallenApostleArt.Plume(size, (frame & 1) == 1);
                case FxShape.Halo: return Halo(Ramp5(ramp), size, frame);
                case FxShape.Rays: return Rays(Ramp5(ramp), size, frame);
                case FxShape.Wave: return Wave(Ramp5(ramp), size, frame);
                case FxShape.Pillar: return Pillar(Ramp5(ramp), size, frame);
                case FxShape.Billow: return Billow(Ramp5(ramp), size, frame);
                case FxShape.Field: return Field(Ramp5(ramp), size, frame);
                case FxShape.Boulder: return RedDragonArt.Boulder(size, frame);
                case FxShape.Jet: return RedDragonArt.Jet(ramp != FxRamp.Fire, size, frame);
                case FxShape.SilkEgg: return SilkEgg(size, frame);
                default: return shape >= FxShape.OfWarrior ? Own(shape, Ramp5(ramp), size, frame) : null;
            }
        }

        static Rgba A(Rgba c, int alpha) => c.WithAlpha(alpha);

        static float Noise(int a, int b, int c) => PixelNoise.Value(a, b, c);

        // A hard bright edge at the true radius and a thin band fading inward, the floor showing through the middle:
        // the area reads by its rim, not as a filled hoop (rule 5).
        static PixelImage Ring(Rgba[] r, int diameter, int thick, int arcs, int turn)
        {
            var image = new PixelImage(diameter, diameter);
            float centre = diameter / 2f, outer = centre - 0.5f;
            for (int y = 0; y < diameter; y++)
            {
                for (int x = 0; x < diameter; x++)
                {
                    float u = x + 0.5f - centre, v = y + 0.5f - centre;
                    float depth = outer - (float)Math.Sqrt(u * u + v * v);
                    if (depth < 0 || depth >= thick + 1) continue;
                    if (arcs > 0)
                    {
                        double along = (Math.Atan2(v, u) / (2 * Math.PI) + 1 + turn / 24.0) * arcs;
                        if (along - Math.Floor(along) > 0.62) continue;
                    }
                    image[x, y] = depth < 1 ? (thick >= 3 ? r[3] : r[2]) : depth < thick ? A(r[1], 200) : A(r[0], 120);
                }
            }
            return image;
        }

        // Wide near its foot, drawn up to a tip that leans a different way each frame; hot at the foot's middle.
        static PixelImage Flame(Rgba[] r, int height, int frame)
        {
            int width = Math.Max(3, height * 2 / 3) | 1;
            var image = new PixelImage(width, height);
            for (int y = 0; y < height; y++)
            {
                float v = 1 - (y + 0.5f) / height;
                float profile = v < 0.3f ? 0.55f + 0.45f * (v / 0.3f) : (float)Math.Pow(1 - (v - 0.3f) / 0.7f, 1.2);
                float half = Math.Max(0.5f, profile * width / 2f);
                float middle = width / 2f + (float)Math.Sin(v * 3.5 + frame * 1.9) * v * width * 0.22f;
                for (int x = 0; x < width; x++)
                {
                    float across = Math.Abs(x + 0.5f - middle) / half;
                    if (across > 1) continue;
                    if (across > 0.7f && height > 5 && PixelNoise.Hash(x, y, frame + 11) % 4 == 0) continue;
                    float heat = (1 - across) * (1 - v * 0.9f);
                    image[x, y] = heat > 0.62f ? r[3] : heat > 0.32f ? r[2] : heat > 0.1f ? r[1] : r[0];
                }
            }
            return image;
        }

        static PixelImage Dot(Rgba[] r, int size, int shade)
        {
            var image = new PixelImage(size, size);
            image.Fill(0, 0, size, size, r[Math.Clamp(shade, 0, 3)]);
            return image;
        }

        // Three lobes run together, lit from the upper left; later frames are eaten away.
        static PixelImage Smoke(Rgba[] r, int size, int frame)
        {
            var image = new PixelImage(size, size);
            float centre = size / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool inside = false, lit = false, low = false;
                    for (int lobe = 0; lobe < 3; lobe++)
                    {
                        float lx = centre + (Noise(lobe, size, 3) - 0.5f) * size * 0.4f, ly = centre + (Noise(lobe, size, 5) - 0.5f) * size * 0.4f;
                        float radius = size * (0.26f + 0.1f * Noise(lobe, size, 7));
                        float u = x + 0.5f - lx, v = y + 0.5f - ly;
                        if (u * u + v * v > radius * radius) continue;
                        inside = true;
                        lit |= u + v < -radius * 0.45f;
                        low |= u + v > radius * 0.6f;
                    }
                    if (!inside) continue;
                    if (frame >= 2 && ((x + y) & 1) == 0 && (frame >= 3 || !lit)) continue;
                    if (frame >= 3 && PixelNoise.Hash(x, y, size) % 3 == 0) continue;
                    image[x, y] = lit ? r[2] : low ? r[0] : r[1];
                }
            }
            return image;
        }

        // A bright core, then a ball that fills out with a ragged edge, hollows from the middle and breaks to scraps.
        static PixelImage Blob(Rgba[] r, int size, int frame)
        {
            frame = Math.Clamp(frame, 0, 5);
            var image = new PixelImage(size, size);
            float centre = size / 2f, full = centre - 0.5f;
            float outer = full * (frame == 0 ? 0.45f : frame == 1 ? 0.75f : 0.85f + 0.03f * frame);
            float hollow = frame < 3 ? 0 : outer * (0.3f + 0.2f * (frame - 3));
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x + 0.5f - centre, v = y + 0.5f - centre;
                    float distance = (float)Math.Sqrt(u * u + v * v);
                    int sector = (int)((Math.Atan2(v, u) / (2 * Math.PI) + 1) * 12) % 12;
                    float edge = outer * (frame < 2 ? 1 : 0.82f + 0.18f * Noise(sector, frame, size));
                    if (distance > edge || distance < hollow) continue;
                    float band = distance / Math.Max(1, edge);
                    Rgba color;
                    switch (frame)
                    {
                        case 0: color = band < 0.7f ? r[3] : r[2]; break;
                        case 1: color = band < 0.4f ? r[3] : band < 0.8f ? r[2] : r[1]; break;
                        case 2: color = band < 0.2f ? r[3] : band < 0.6f ? r[2] : r[1]; break;
                        case 3: color = band < 0.75f ? r[1] : r[0]; break;
                        case 4:
                            if (((x + y) & 1) == 0) continue;
                            color = band < 0.8f ? r[1] : r[0];
                            break;
                        default:
                            if (PixelNoise.Hash(x, y, size) % 3 != 0) continue;
                            color = r[0];
                            break;
                    }
                    image[x, y] = color;
                }
            }
            return image;
        }

        // Kind 3: cut crystal, one face of it dark sea and its tip edged white.
        // A kite: widest a third along, light above its spine and mid below, its tip the brightest pixels.
        static PixelImage Shard(Rgba[] r, int length, int kind)
        {
            int half = Math.Max(1, length / (kind == 1 ? 8 : kind == 2 ? 4 : kind == 3 ? 7 : 6));
            var image = new PixelImage(length, 2 * half + 1);
            float widest = length * 0.35f;
            for (int x = 0; x < length; x++)
            {
                float reach = x < widest ? half * (0.4f + 0.6f * x / widest) : half * (1 - (x - widest) / (length - widest));
                int rows = (int)Math.Round(reach);
                for (int dy = -rows; dy <= rows; dy++)
                {
                    bool tip = x >= length - Math.Max(2, length / 4);
                    if (kind == 3 && length > 8)
                    {
                        image[x, half + dy] = x < 2 ? r[0] : tip ? dy <= 0 ? new Rgba(250, 253, 255) : r[2] : dy > 0 ? new Rgba(38, 58, 112) : dy == 0 ? r[3] : dy == -rows ? r[2] : r[1];
                        continue;
                    }
                    image[x, half + dy] = kind == 2 && rows > 1 && Math.Abs(dy) == rows ? r[0] : x < 1 && length > 4 ? r[0] : dy == 0 ? (tip || kind == 1 && x > length / 2 ? r[3] : r[2]) : dy < 0 ? r[2] : r[1];
                }
            }
            return image;
        }

        // Lightning by midpoint displacement (Docs/SkillEffects.md, source 4): the line from end to end is halved again
        // and again, each midpoint pushed aside by less; a branch or two fork off dimmer.
        static PixelImage Bolt(Rgba[] r, int length, int frame, Rgba glow)
        {
            bool thick = (frame & 8) != 0, halo = (frame & 16) != 0;
            int kind = frame & 7;
            int sway = Math.Clamp((int)(length * 0.16f), 2, 9);
            int branch = length >= 12 ? Math.Min(14, (int)(length * 0.3f)) : 0;
            int half = sway + branch + 2;
            var image = new PixelImage(length, 2 * half + 1);
            var offsets = new float[length + 1];
            Displace(offsets, 0, length, sway, kind * 131 + length);
            int last = half;
            for (int x = 0; x < length; x++)
            {
                int y = half + (int)Math.Round(offsets[x]);
                for (int step = Math.Min(last, y); step <= Math.Max(last, y); step++)
                {
                    image[x, step] = r[3];
                    if (thick && image.Inside(x, step + 1)) image[x, step + 1] = r[2];
                }
                last = y;
            }
            int forks = length >= 20 ? 2 : length >= 12 ? 1 : 0;
            for (int fork = 0; fork < forks; fork++)
            {
                int from = (int)(length * (0.25f + 0.45f * Noise(fork, kind, length)));
                float slope = (0.5f + 0.4f * Noise(fork, kind, length + 1)) * ((PixelNoise.Hash(fork, kind, length) & 1) == 0 ? 1 : -1);
                int run = Math.Max(3, (int)(length * (0.2f + 0.15f * Noise(fork, kind, length + 2))));
                float y = half + offsets[from];
                for (int step = 1; step <= run && from + step < length; step++)
                {
                    y += slope + (Noise(fork * 7 + step, kind, length) - 0.5f) * 1.6f;
                    int row = (int)Math.Round(y);
                    if (image.Inside(from + step, row) && !image.IsSet(from + step, row)) image[from + step, row] = step > run * 0.6f ? r[1] : r[2];
                }
            }
            if (halo)
            {
                // A halo in the element's turned colour (violet round lightning) on every empty pixel beside the bolt.
                var lit = new bool[image.Width, image.Height];
                for (int y = 0; y < image.Height; y++)
                    for (int x = 0; x < image.Width; x++)
                        lit[x, y] = image.IsSet(x, y);
                for (int y = 0; y < image.Height; y++)
                {
                    for (int x = 0; x < image.Width; x++)
                    {
                        if (lit[x, y]) continue;
                        bool near = false, far = false;
                        for (int dy = -2; dy <= 2 && !near; dy++)
                        {
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int nx = x + dx, ny = y + dy;
                                if (nx < 0 || ny < 0 || nx >= image.Width || ny >= image.Height || !lit[nx, ny]) continue;
                                if (Math.Abs(dy) <= 1) near = true;
                                else far = true;
                            }
                        }
                        if (near) image[x, y] = A(glow, 200);
                        else if (far && ((x + y) & 1) == 0) image[x, y] = A(glow, 120);
                    }
                }
            }
            return image;
        }

        static void Displace(float[] offsets, int from, int to, float sway, int seed)
        {
            if (to - from < 2) return;
            int middle = (from + to) / 2;
            offsets[middle] = (offsets[from] + offsets[to]) / 2 + (Noise(from, to, seed) - 0.5f) * 2 * sway;
            Displace(offsets, from, middle, sway * 0.55f, seed);
            Displace(offsets, middle, to, sway * 0.55f, seed);
        }

        // A blade's sweep, turning counterclockwise: thickest and brightest at its leading end, drawn out to nothing
        // behind, so it reads as a smear of motion and not as a hoop.
        static PixelImage Crescent(Rgba[] r, int radius, int degrees)
        {
            int half = Math.Clamp(radius / 6, 3, 7);
            int size = 2 * (radius + 1) + 2;
            var image = new PixelImage(size, size);
            float centre = size / 2f, span = degrees / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x + 0.5f - centre, v = centre - (y + 0.5f);
                    float angle = (float)(Math.Atan2(v, u) * 180 / Math.PI);
                    if (Math.Abs(angle) > span) continue;
                    float along = (angle + span) / (2 * span);
                    float wide = half * (float)Math.Pow(along, 0.8) * (along > 0.94f ? (1 - along) / 0.06f * 0.6f + 0.4f : 1);
                    float off = (float)Math.Sqrt(u * u + v * v) - radius;
                    // The bright edge is the outer one; the band trails inward.
                    if (off > 0.5f || off < -wide - 0.35f) continue;
                    float across = -off / Math.Max(1, wide);
                    if (along < 0.3f && ((x + y) & 1) == 0) continue;
                    if (across < 0.3f) image[x, y] = along > 0.6f ? r[3] : r[2];
                    else if (across < 0.62f) image[x, y] = along > 0.45f ? r[2] : r[1];
                    else if (across < 0.9f) image[x, y] = A(r[1], 220);
                    else if (((x + y) & 1) == 0) image[x, y] = A(r[0], 160);
                }
            }
            return image;
        }

        // A dark split wandering along +x, two pixels wide near its start, with a pale lip so it shows on dark floors.
        static PixelImage Crack(Rgba[] r, int length, int kind)
        {
            if (kind >= 4) return Split(r, length, kind);
            const int half = 6;
            var image = new PixelImage(length, 2 * half + 1);
            var dark = new Rgba(34, 26, 24);
            int y = half;
            for (int x = 0; x < length; x++)
            {
                uint roll = PixelNoise.Hash(x, kind, length) % 5;
                if (roll == 0 && y > 2) y--;
                else if (roll == 1 && y < 2 * half - 2) y++;
                image[x, y] = dark;
                if (x < length * 0.45f) image[x, y + 1] = dark;
                if (!image.IsSet(x, y - 1)) image[x, y - 1] = A(r[2], x < length * 0.7f ? 200 : 120);
                // A short side split.
                if (x == length / 3 || x == length * 2 / 3)
                {
                    int side = (PixelNoise.Hash(x, kind, 9) & 1) == 0 ? 1 : -1;
                    for (int step = 1; step <= 3 && x + step < length; step++)
                    {
                        int row = y + side * (step + 1);
                        if (image.Inside(x + step, row)) image[x + step, row] = dark;
                    }
                }
            }
            return image;
        }

        static PixelImage Chunk(Rgba[] r, int size, int kind)
        {
            if (kind >= 4) return Rock(r, size, kind);
            size = Math.Clamp(size, 2, 5);
            var image = new PixelImage(size, size);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool corner = (x == 0 || x == size - 1) && (y == 0 || y == size - 1);
                    if (corner && size > 2 && PixelNoise.Hash(x, y, kind) % 3 != 0) continue;
                    image[x, y] = y == 0 ? r[2] : y == size - 1 ? r[0] : r[1];
                }
            }
            return image;
        }

        // The brightest pixels at the leading end, the tail darker and broken (rule 3).
        static PixelImage Streak(Rgba[] r, int length, int thick)
        {
            int half = thick >= 2 ? 1 : 0;
            var image = new PixelImage(length, 2 * half + 1);
            for (int x = 0; x < length; x++)
            {
                float u = (x + 1f) / length;
                if (u < 0.25f && (x & 1) == 1) continue;
                image[x, half] = u > 0.85f ? r[3] : u > 0.55f ? r[2] : u > 0.25f ? r[1] : r[0];
                if (half == 0 || u <= (thick >= 3 ? 0.3f : 0.55f)) continue;
                image[x, 0] = u > 0.8f ? r[2] : r[1];
                image[x, 2] = u > 0.8f ? r[1] : r[0];
            }
            return image;
        }

        static PixelImage Arrow(Rgba[] r, int length)
        {
            length = Math.Max(7, length);
            var image = new PixelImage(length, 3);
            var shaft = new Rgba(150, 112, 70);
            for (int x = 1; x < length - 3; x++) image[x, 1] = shaft;
            image[0, 0] = image[0, 2] = image[1, 0] = image[1, 2] = r[2];
            image[0, 1] = r[1];
            image[length - 3, 0] = image[length - 3, 2] = r[1];
            image[length - 3, 1] = r[1];
            image[length - 2, 1] = r[2];
            image[length - 1, 1] = r[3];
            return image;
        }

        static PixelImage Plus(Rgba[] r, int size)
        {
            size = size >= 5 ? 5 : 3;
            var image = new PixelImage(size, size);
            int middle = size / 2;
            for (int i = 0; i < size; i++)
            {
                var color = i == 0 || i == size - 1 ? (size == 5 ? r[1] : r[2]) : r[2];
                image[i, middle] = color;
                image[middle, i] = color;
            }
            image[middle, middle] = r[3];
            return image;
        }

        static PixelImage Wisp(Rgba[] r, int head, int frame)
        {
            int tail = head * 3 / 2;
            int width = head + tail, height = head + 4;
            var image = new PixelImage(width, height);
            float cx = width - head / 2f, cy = height / 2f, radius = head / 2f;
            for (int x = 0; x < tail + head / 2; x++)
            {
                float u = (float)x / (tail + head / 2f);
                float reach = radius * u * 0.9f;
                float middle = cy + (float)Math.Sin(x * 0.7 + frame * 1.5) * 1.3f * (1 - u);
                for (int y = 0; y < height; y++)
                {
                    if (Math.Abs(y + 0.5f - middle) > Math.Max(0.5f, reach)) continue;
                    if (u < 0.3f && ((x + y) & 1) == 0) continue;
                    image[x, y] = u < 0.4f ? r[0] : u < 0.75f ? r[1] : r[2];
                }
            }
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float u = x + 0.5f - cx, v = y + 0.5f - cy;
                    float distance = (float)Math.Sqrt(u * u + v * v) / radius;
                    if (distance > 1) continue;
                    image[x, y] = distance < 0.4f ? r[3] : distance < 0.8f ? r[2] : r[1];
                }
            }
            return image;
        }

        // A circle, a dashed circle inside it and a triangle inside that, turned a step each frame.
        static PixelImage Rune(Rgba[] r, int diameter, int frame)
        {
            var image = new PixelImage(diameter, diameter);
            float centre = diameter / 2f, outer = centre - 0.5f, inner = outer * 0.72f;
            for (int y = 0; y < diameter; y++)
            {
                for (int x = 0; x < diameter; x++)
                {
                    float u = x + 0.5f - centre, v = y + 0.5f - centre;
                    float distance = (float)Math.Sqrt(u * u + v * v);
                    if (Math.Abs(distance - (outer - 0.5f)) <= 0.5f) image[x, y] = r[2];
                    else if (Math.Abs(distance - inner) <= 0.5f)
                    {
                        double along = (Math.Atan2(v, u) / (2 * Math.PI) + 1 + frame / 48.0) * 12;
                        if (along - Math.Floor(along) < 0.6) image[x, y] = r[1];
                    }
                }
            }
            double turn = frame * Math.PI / 24;
            for (int corner = 0; corner < 3; corner++)
            {
                double a = turn + corner * 2 * Math.PI / 3, b = turn + (corner + 1) * 2 * Math.PI / 3;
                int x0 = (int)(centre + Math.Cos(a) * (inner - 1)), y0 = (int)(centre + Math.Sin(a) * (inner - 1));
                Line(image, x0, y0, (int)(centre + Math.Cos(b) * (inner - 1)), (int)(centre + Math.Sin(b) * (inner - 1)), A(r[1], 220));
                image[x0, y0] = r[3];
            }
            return image;
        }

        static void Line(PixelImage image, int x0, int y0, int x1, int y1, Rgba color)
        {
            int steps = Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0));
            for (int i = 0; i <= steps; i++)
            {
                int x = x0 + (int)Math.Round((x1 - x0) * (float)i / Math.Max(1, steps)), y = y0 + (int)Math.Round((y1 - y0) * (float)i / Math.Max(1, steps));
                if (image.Inside(x, y)) image[x, y] = color;
            }
        }

        static PixelImage Glint(Rgba[] r, int span, int frame)
        {
            span |= 1;
            var image = new PixelImage(span, span);
            int middle = span / 2;
            for (int i = 0; i < span; i++)
            {
                var color = Math.Abs(i - middle) > middle / 2 ? r[1] : r[2];
                image[i, middle] = color;
                image[middle, i] = color;
            }
            image[middle, middle] = r[3];
            if (frame >= 1 && span >= 5)
            {
                image[middle - 1, middle] = image[middle + 1, middle] = image[middle, middle - 1] = image[middle, middle + 1] = r[3];
            }
            if (frame >= 2 && span >= 7)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    image[middle + side, middle + side] = r[2];
                    image[middle + side, middle - side] = r[2];
                }
            }
            return image;
        }

        // Unlike the white corner brackets of the build target (EffectArt.TargetFrame): round, gold, ticks pointing in.
        static PixelImage Reticle(Rgba[] r, int diameter)
        {
            var image = new PixelImage(diameter, diameter);
            float centre = diameter / 2f, outer = centre - 0.5f;
            for (int y = 0; y < diameter; y++)
            {
                for (int x = 0; x < diameter; x++)
                {
                    float u = x + 0.5f - centre, v = y + 0.5f - centre;
                    float distance = (float)Math.Sqrt(u * u + v * v);
                    double quarter = (Math.Atan2(v, u) / (Math.PI / 2) + 4) % 1;
                    if (Math.Abs(distance - (outer - 0.5f)) <= 0.5f && quarter > 0.22 && quarter < 0.78) image[x, y] = r[2];
                    else if (distance < outer - 1 && distance > outer - 4 && Math.Abs(quarter - 0.5) < 0.5 / Math.Max(4, distance)) image[x, y] = r[3];
                }
            }
            return image;
        }

        static PixelImage Fireball(Rgba[] r, int head, int frame)
        {
            int width = head * 2, height = head + 2;
            var image = new PixelImage(width, height);
            float cx = width - head / 2f, cy = height / 2f, radius = head / 2f;
            for (int x = 0; x < width - head / 2; x++)
            {
                float u = 1 - (float)x / (width - head / 2f);
                float reach = radius * (float)Math.Pow(1 - u, 1.3);
                float middle = cy + (float)Math.Sin(u * 5 + frame * 2.1) * 1.2f * u;
                for (int y = 0; y < height; y++)
                {
                    if (Math.Abs(y + 0.5f - middle) > Math.Max(0.5f, reach)) continue;
                    if (u > 0.6f && PixelNoise.Hash(x, y, frame) % 3 == 0) continue;
                    image[x, y] = u < 0.35f ? r[2] : u < 0.7f ? r[1] : r[0];
                }
            }
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float u = x + 0.5f - cx, v = y + 0.5f - cy;
                    float distance = (float)Math.Sqrt(u * u + v * v) / radius;
                    if (distance > 1 || distance > 0.8f && PixelNoise.Hash(x, y, frame + 3) % 5 == 0) continue;
                    image[x, y] = distance < 0.45f ? r[3] : distance < 0.8f ? r[2] : r[1];
                }
            }
            return image;
        }

        static PixelImage Scorch(Rgba[] r, int diameter, int kind)
        {
            if (kind >= 4) return Soot(diameter, kind);
            var image = new PixelImage(diameter, diameter);
            float centre = diameter / 2f, full = centre - 0.5f;
            var burnt = new Rgba(30, 22, 20);
            for (int y = 0; y < diameter; y++)
            {
                for (int x = 0; x < diameter; x++)
                {
                    float u = x + 0.5f - centre, v = y + 0.5f - centre;
                    float distance = (float)Math.Sqrt(u * u + v * v);
                    int sector = (int)((Math.Atan2(v, u) / (2 * Math.PI) + 1) * 16) % 16;
                    float edge = full * (0.78f + 0.22f * Noise(sector, kind, diameter));
                    if (distance > edge) continue;
                    if (distance > edge * 0.6f && ((x + y) & 1) == 0) continue;
                    image[x, y] = A(burnt, distance < edge * 0.6f ? 170 : 120);
                    if (PixelNoise.Hash(x, y, kind + 5) % 37 == 0 && distance < edge * 0.8f) image[x, y] = r[0];
                }
            }
            return image;
        }

        static PixelImage Shadow(int width)
        {
            int height = Math.Max(2, width / 2);
            var image = new PixelImage(width, height);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f - width / 2f) / (width / 2f), v = (y + 0.5f - height / 2f) / (height / 2f);
                    if (u * u + v * v <= 1) image[x, y] = new Rgba(12, 10, 18, 110);
                }
            }
            return image;
        }

        static PixelImage Tether(Rgba[] r, int length, int frame)
        {
            var image = new PixelImage(length, 1);
            for (int x = 0; x < length; x++)
            {
                int along = ((x - frame) % 12 + 12) % 12;
                if (along % 4 < 2) image[x, 0] = along == 0 ? r[3] : r[2];
            }
            return image;
        }

        static PixelImage Blade(Rgba[] r, int length)
        {
            length = Math.Max(7, length);
            var image = new PixelImage(length, 5);
            var hilt = new Rgba(168, 128, 60);
            image[0, 2] = image[1, 2] = hilt;
            for (int y = 0; y < 5; y++) image[2, y] = y == 2 ? hilt : hilt.Scale(0.75f);
            for (int x = 3; x < length; x++)
            {
                image[x, 2] = x >= length - 2 ? r[3] : r[2];
                if (x < length - 2) image[x, 1] = r[1];
                if (x < length - 3) image[x, 3] = r[0];
            }
            return image;
        }

        static PixelImage GreatBlade(Rgba[] r, int length)
        {
            length = Math.Max(16, length);
            int grip = Math.Max(4, length / 7), guard = grip + 1;
            var image = new PixelImage(length, 11);
            for (int x = 0; x < grip; x++) image[x, 5] = x == 0 ? r[3] : r[1];
            image[0, 4] = image[0, 6] = r[2];
            for (int y = 0; y < 11; y++)
            {
                image[guard - 1, y] = y == 0 || y == 10 ? r[3] : r[2];
                if (y >= 2 && y <= 8) image[guard, y] = r[1];
            }
            for (int x = guard + 1; x < length; x++)
            {
                // Three wide a side, drawn in to the point over the last sixth.
                int left = length - 1 - x, half = Math.Min(3, (left + 1) / 2);
                for (int y = 5 - half; y <= 5 + half; y++)
                    image[x, y] = y == 5 ? Rgba.White : Math.Abs(y - 5) == half && half > 0 ? r[1] : y < 5 ? r[3] : r[2];
            }
            return image;
        }

        static readonly Rgba ShieldGold = Rgba.Hex("#F2CC5C"), ShieldGoldDark = Rgba.Hex("#B88A2A");

        static PixelImage Shield(Rgba[] r, int size, int frame)
        {
            if (frame >= 2)
            {
                // Thrown: a disc, a darker rim, a gold boss, a gleam across one half.
                int d = Math.Clamp(size, 5, 24) | 1;
                var disc = new PixelImage(d, d);
                float half = d / 2f;
                for (int y = 0; y < d; y++)
                {
                    for (int x = 0; x < d; x++)
                    {
                        float dx = x + 0.5f - half, dy = y + 0.5f - half, far = (float)Math.Sqrt(dx * dx + dy * dy);
                        if (far > half) continue;
                        bool lit = frame == 2 ? dx + dy < -1 : dx - dy > 1;
                        disc[x, y] = far > half - 1.2f ? r[0] : far < 1.6f ? ShieldGold : far < 2.6f && d >= 11 ? ShieldGoldDark : lit ? r[3] : r[2];
                    }
                }
                return disc;
            }
            int tall = Math.Clamp(size, 7, 32), wide = Math.Max(5, tall * 3 / 4) | 1, cx = wide / 2;
            var image = new PixelImage(wide, tall);
            bool ward = frame == 1;
            // Straight sides down to three fifths of its height, then drawn in to a point.
            int straight = tall * 3 / 5, bar = Math.Max(1, tall / 3);
            int HalfAt(int y) => y < straight ? cx : (int)Math.Round(cx * (1 - (y - straight + 1) / (float)(tall - straight)));
            for (int y = 0; y < tall; y++)
            {
                int half = HalfAt(y);
                for (int x = cx - half; x <= cx + half; x++)
                {
                    bool rim = y == 0 || x == cx - half || x == cx + half || y == tall - 1 || HalfAt(y + 1) < Math.Abs(x - cx);
                    bool cross = x == cx || y == bar;
                    if (ward)
                    {
                        image[x, y] = rim ? r[3] : cross ? r[2] : ((x + y) & 1) == 0 ? A(r[2], 90) : Rgba.Clear;
                        continue;
                    }
                    image[x, y] = rim ? (x < cx && y < straight ? r[2] : r[0]) : cross ? (x <= cx && y <= bar ? ShieldGold : ShieldGoldDark)
                        : x < cx && y < bar ? r[3] : x < cx || y < bar ? r[2] : r[1];
                }
            }
            return image;
        }

        static PixelImage Leaf(Rgba[] r, int frame)
        {
            var image = new PixelImage(3, 2);
            var dark = new Rgba(74, 132, 62);
            var light = new Rgba(142, 196, 96);
            if ((frame & 1) == 0)
            {
                image[0, 0] = dark;
                image[1, 0] = light;
                image[1, 1] = dark;
                image[2, 1] = light;
            }
            else
            {
                image[2, 0] = dark;
                image[1, 0] = light;
                image[1, 1] = dark;
                image[0, 1] = light;
            }
            return image;
        }

        static readonly string[][] SmallPetals =
        {
            new[] { " LC", "MLL", "DM " },
            new[] { " L ", "MLC", " M " },
            new[] { "   ", "MLC", "   " },
            new[] { "ML ", "LLC", " MD" },
        };

        static readonly string[][] Petals =
        {
            new[] { " MLC ", "MLLLC", "DMLL ", " DM  " },
            new[] { "  L  ", " MLC ", "MLLC ", " DM  " },
            new[] { "     ", "DMLLC", " DM  ", "     " },
            new[] { " LC  ", "MLLC ", "DMLL ", " DML " },
        };

        static PixelImage Petal(Rgba[] r, int size, int frame)
        {
            var rows = (size <= 3 ? SmallPetals : Petals)[frame & 3];
            var image = new PixelImage(rows[0].Length, rows.Length);
            for (int y = 0; y < rows.Length; y++)
            {
                for (int x = 0; x < rows[y].Length; x++)
                {
                    char c = rows[y][x];
                    if (c != ' ') image[x, y] = c == 'C' ? r[3] : c == 'L' ? r[2] : c == 'M' ? r[1] : r[0];
                }
            }
            return image;
        }

        static PixelImage Cut(Rgba[] r, int length, int frame)
        {
            int half = Math.Clamp(frame & 3, 1, 3), faded = Math.Clamp(frame >> 2, 0, 2);
            length = Math.Max(4, length);
            var image = new PixelImage(length, 2 * half + 1);
            for (int x = 0; x < length; x++)
            {
                float u = (x + 0.5f) / length;
                // Full through the middle, a long point at each end.
                float wide = (half + 0.4f) * Math.Min(1, (float)Math.Sin(u * Math.PI) * 1.6f);
                for (int y = -half; y <= half; y++)
                {
                    float off = Math.Abs(y);
                    if (off > wide) continue;
                    if (faded == 2 && ((x + y) & 1) == 0) continue;
                    int shade = off == 0 ? 3 : off <= wide * 0.55f ? 2 : off <= wide - 0.8f ? 1 : 0;
                    // The lower side a shade darker, as a blade lit from above.
                    if (y > 0 && shade > 0 && shade < 3) shade--;
                    if (faded > 0) shade = Math.Max(0, shade - 1);
                    image[x, half + y] = r[shade];
                }
            }
            return image;
        }

        static PixelImage Moon(Rgba[] r, int radius, int degrees)
        {
            int size = 2 * (radius + 1) + 2;
            var image = new PixelImage(size, size);
            float centre = size / 2f, span = degrees / 2f, thick = Math.Clamp(radius / 4f, 3, 9);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x + 0.5f - centre, v = centre - (y + 0.5f);
                    float angle = (float)(Math.Atan2(v, u) * 180 / Math.PI);
                    if (Math.Abs(angle) > span) continue;
                    float along = (angle + span) / (2 * span);
                    float wide = thick * (float)Math.Pow(Math.Sin(along * Math.PI), 0.7);
                    float off = (float)Math.Sqrt(u * u + v * v) - radius;
                    if (off > 0.5f || off < -wide - 0.35f) continue;
                    float across = -off / Math.Max(1, wide);
                    if (across < 0.3f) image[x, y] = r[3];
                    else if (across < 0.6f) image[x, y] = r[2];
                    else if (across < 0.88f) image[x, y] = r[1];
                    else if (((x + y) & 1) == 0) image[x, y] = A(r[0], 180);
                }
            }
            return image;
        }
    }
}
