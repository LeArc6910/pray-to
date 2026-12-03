using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Client
{
    // 16px icons for the class skills (skills.csv), for the skill keys, the touch buttons and the bag's skill page.
    // Each is a dark tile in the skill's colour (its tags, as Palette.Of colours its effects) with a picture made of a
    // few shapes: rings, bursts, flames, arrows, bolts, snowflakes, spirits. A skill without a picture of its own is
    // drawn by its kind, so a new row in the sheet still gets an icon.
    static class SkillArt
    {
        public const int Size = 16;

        static readonly Rgba Outline = Rgba.Hex("#15100E");
        static readonly Rgba White = Rgba.Hex("#FFFFFF");
        static readonly Rgba Steel = Rgba.Hex("#E6E8F0");
        static readonly Rgba SteelDark = Rgba.Hex("#8A90A0");
        static readonly Rgba Wood = Rgba.Hex("#9A6A3C");
        static readonly Rgba Gold = Rgba.Hex("#F2CC5C");
        static readonly Rgba Leaf = Rgba.Hex("#8CD94D");
        static readonly Rgba Rock = Rgba.Hex("#6E5248");
        static readonly Rgba Heal = Rgba.Hex("#74F07E");
        // The summoner's branches (CreatureArt.MinionColor): the beasts' brown, the phantoms' violet; and the heat of 야성.
        static readonly Ramp BeastRamp = Ramp.Of("#C08A58"), PhantomRamp = Ramp.Of("#A67CEB"), WildRamp = Ramp.Of("#F0703C"), HawkRamp = Ramp.Of("#C09A5C");
        // The berserker's icons: a dark blood red beside bare iron, apart from the warrior's pale steel and gold.
        static readonly Ramp BloodRamp = Ramp.Of("#B8242C");
        // The knight's gold.
        static readonly Ramp OathRamp = Ramp.Of("#E8B84A");
        // The rogue's shadow violet.
        static readonly Ramp ShadeRamp = Ramp.Of("#8A5CC8");
        // The samurai's cherry pink.
        static readonly Ramp BlossomRamp = Ramp.Of("#E87A9E");
        // The necromancer's pale soul green.
        static readonly Ramp SoulRamp = Ramp.Of("#7EDCA8");
        // The druid's leaf green.
        static readonly Ramp LeafRamp = Ramp.Of("#6FB848");
        // The monk's ki amber.
        static readonly Ramp KiRamp = Ramp.Of("#E8963C");
        // The bard's song lilac.
        static readonly Ramp SongRamp = Ramp.Of("#C89CF0");
        // The chronomancer's hourglass sand.
        static readonly Ramp SandRamp = Ramp.Of("#E8C878");
        // The warden's ward sky blue.
        static readonly Ramp WardRamp = Ramp.Of("#7CC8F0");

        // The skill's colour, the same choice as Palette.Of(SkillTag) makes for its effects.
        public static Rgba ColorOf(SkillTag tags)
        {
            if ((tags & SkillTag.Fire) != 0) return Rgba.Hex("#FF8026");
            if ((tags & SkillTag.Cold) != 0) return Rgba.Hex("#8CD9FF");
            if ((tags & SkillTag.Lightning) != 0) return Rgba.Hex("#FFF266");
            if ((tags & SkillTag.Summon) != 0) return Rgba.Hex("#73E6CC");
            if ((tags & SkillTag.Holy) != 0) return Rgba.Hex("#FFF0B4");
            if ((tags & SkillTag.Magic) != 0) return Rgba.Hex("#BF8CFF");
            if ((tags & SkillTag.Melee) != 0) return Rgba.Hex("#E6E6F2");
            return Rgba.Hex("#FFCC59");
        }

        public static PixelImage Icon(SkillDefinition skill)
        {
            var ramp = Ramp.Of(ColorOf(skill.Tags | skill.Grants));
            var image = Tile(ramp);
            var c = new Canvas(image, ramp);
            if (!Pictures.TryGetValue(skill.Id, out var draw)) draw = ByKind(skill.Kind);
            draw(c);
            return image;
        }

        // The dodge roll (World.Roll.cs), which is no class's skill: a turn of the body and the ground it goes over.
        public static PixelImage Roll()
        {
            var ramp = Ramp.Of(Rgba.Hex("#D9C7A0"));
            var image = Tile(ramp);
            var c = new Canvas(image, ramp);
            c.Arc(9, 7, 4, -60, 200, ramp.Light);
            // The arrowhead where the turn comes down.
            c.Line(11, 11, 13, 11, ramp.Light);
            c.Line(13, 11, 13, 9, ramp.Light);
            c.Line(2, 13, 6, 13, ramp.Shade);
            c.Dot(8, 13, ramp.Shade);
            c.Dot(3, 10, ramp.Main);
            c.Dot(2, 7, ramp.Shade);
            return image;
        }

        // A weapon art's icon (Docs/Weapons.md 묶음 C, SkillBar.DrawArt): steel for a blade's, wood-gold for a shooter's,
        // violet for a caster's, each with the shape of what it does.
        public static PixelImage WeaponArt(WeaponArtKind kind)
        {
            string tint = kind switch
            {
                WeaponArtKind.Backstep or WeaponArtKind.Pierce or WeaponArtKind.Whirl or WeaponArtKind.Flurry => "#D9B860",
                WeaponArtKind.Wave or WeaponArtKind.Barrage or WeaponArtKind.Gravity or WeaponArtKind.Resound => "#B07CF0",
                _ => "#B8C8DC",
            };
            var ramp = Ramp.Of(Rgba.Hex(tint));
            var image = Tile(ramp);
            var c = new Canvas(image, ramp);
            switch (kind)
            {
                case WeaponArtKind.Parry:
                    c.Shield(6, 8);
                    c.Arc(8, 8, 6, -50, 50, ramp.Light);
                    break;
                case WeaponArtKind.Vital:
                    c.Sword(3, 12, 10, 5);
                    c.Cross(12, 4, Rgba.Hex("#FF5A4A"), small: true);
                    break;
                case WeaponArtKind.Charge:
                    c.Sword(4, 13, 12, 3);
                    c.Arc(8, 8, 6, 120, 330, ramp.Light);
                    c.Dot(3, 4, Rgba.Hex("#FFE080"));
                    c.Dot(13, 12, Rgba.Hex("#FFE080"));
                    break;
                case WeaponArtKind.Dash:
                    c.Line(2, 8, 13, 8, c.Ramp.Main);
                    c.Line(11, 6, 13, 8, ramp.Light);
                    c.Line(11, 10, 13, 8, ramp.Light);
                    c.Chevrons(2, 8);
                    break;
                case WeaponArtKind.Slam:
                    c.Hammer(8, 2);
                    c.Line(2, 13, 13, 13, ramp.Shade);
                    c.Dot(3, 11, ramp.Light);
                    c.Dot(12, 11, ramp.Light);
                    break;
                case WeaponArtKind.Backstep:
                    c.Arrow(4, 5, 13, 5);
                    c.Arrow(4, 8, 13, 8);
                    c.Arrow(4, 11, 13, 11);
                    c.Line(2, 13, 4, 13, ramp.Shade);
                    break;
                case WeaponArtKind.Pierce:
                    c.Arrow(2, 8, 14, 8, thick: true);
                    c.Ring(6, 8, 2, Rgba.Hex("#FF8A6A"));
                    c.Ring(10, 8, 2, Rgba.Hex("#FF8A6A"));
                    break;
                case WeaponArtKind.Whirl:
                    c.Ring(8, 8, 5, ramp.Shade);
                    c.Arc(8, 8, 5, 0, 120, ramp.Light);
                    c.Dot(8, 8, ramp.Main);
                    break;
                case WeaponArtKind.Wave:
                    c.Arc(3, 8, 4, -45, 45, ramp.Light);
                    c.Arc(3, 8, 7, -45, 45, ramp.Main);
                    c.Arc(3, 8, 10, -40, 40, ramp.Shade);
                    break;
                case WeaponArtKind.Barrage:
                    for (int i = 0; i < 5; i++) c.Dot(4 + i * 2, 4 + (i * 5) % 9, i % 2 == 0 ? ramp.Light : Rgba.Hex("#FFD45A"));
                    c.Dot(3, 12, ramp.Main);
                    c.Dot(12, 12, ramp.Main);
                    break;
                case WeaponArtKind.Flurry:
                    // Stand-in: three fists in a row with blow lines.
                    for (int i = 0; i < 3; i++) { c.Disc(5 + i * 3, 5 + i * 3, 2, i == 2 ? ramp.Light : ramp.Main); c.Line(2 + i * 3, 4 + i * 3, 3 + i * 3, 5 + i * 3, ramp.Shade); }
                    c.Dot(13, 13, Rgba.Hex("#FFE080"));
                    break;
                case WeaponArtKind.Resound:
                    // Stand-in: a note in the middle of two rings of sound.
                    c.Ring(8, 8, 6, ramp.Shade);
                    c.Ring(8, 8, 4, ramp.Main);
                    c.Disc(7, 10, 1, ramp.Light);
                    c.Line(8, 5, 8, 10, ramp.Light);
                    c.Dot(9, 5, ramp.Light);
                    break;
                case WeaponArtKind.Gravity:
                    c.Disc(8, 8, 3, Rgba.Hex("#2A1650"));
                    c.Ring(8, 8, 4, ramp.Light);
                    c.Dot(2, 3, ramp.Main);
                    c.Dot(13, 4, ramp.Main);
                    c.Dot(3, 13, ramp.Main);
                    c.Dot(13, 12, ramp.Main);
                    break;
            }
            return image;
        }

        // Whether the skill has a picture of its own rather than its kind's (ArtPreview checks the shipped ones do).
        public static bool HasOwnPicture(SkillDefinition skill) => Pictures.ContainsKey(skill.Id);

        // The tile: rounded corners, a dark fill of the colour lighter toward the top, and a bright top edge.
        static PixelImage Tile(Ramp ramp)
        {
            var image = new PixelImage(Size, Size);
            var deep = ramp.Dark.Scale(0.55f);
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    bool corner = (x == 0 || x == Size - 1) && (y == 0 || y == Size - 1);
                    if (corner) continue;
                    bool edge = x == 0 || y == 0 || x == Size - 1 || y == Size - 1;
                    image[x, y] = edge ? Outline : deep.Mix(ramp.Dark, 1 - y / (float)Size * 0.8f);
                }
            }
            for (int x = 2; x < Size - 2; x++) image[x, 1] = ramp.Shade;
            return image;
        }

        static Action<Canvas> ByKind(SkillKind kind) => kind switch
        {
            SkillKind.Nova => c => c.Burst(8, 8, 6),
            SkillKind.Projectile => c => c.Orb(9, 7, 3, trail: true),
            SkillKind.Buff => c => c.UpArrow(8, 3),
            SkillKind.Summon => c => c.Wisp(8, 8),
            SkillKind.Dash => c => c.Chevrons(4, 8),
            SkillKind.Heal => c => c.Cross(8, 8, Heal),
            _ => c => c.Disc(8, 8, 4, c.Ramp.Main),
        };

        static readonly Dictionary<string, Action<Canvas>> Pictures = new Dictionary<string, Action<Canvas>>
        {
            // Warrior
            ["whirlwind"] = c =>
            {
                c.Arc(8, 8, 6, 100, 240, c.Ramp.Light);
                c.Arc(8, 8, 6, 280, 420, c.Ramp.Light);
                c.Arc(8, 8, 4, 120, 210, c.Ramp.Shade);
                c.Arc(8, 8, 4, 300, 390, c.Ramp.Shade);
                c.Sword(8, 13, 8, 2);
            },
            ["war_cry"] = c =>
            {
                c.Horn(3, 8);
                c.Line(11, 4, 13, 2, c.Ramp.Light);
                c.Line(12, 8, 14, 8, c.Ramp.Light);
                c.Line(11, 12, 13, 14, c.Ramp.Light);
            },
            ["charge"] = c =>
            {
                c.Line(2, 5, 6, 5, c.Ramp.Shade);
                c.Line(1, 8, 6, 8, c.Ramp.Main);
                c.Line(2, 11, 6, 11, c.Ramp.Shade);
                c.Shield(10, 8);
            },
            ["ground_slam"] = c =>
            {
                c.Hammer(8, 2);
                c.Line(2, 13, 14, 13, Rock);
                c.Line(4, 12, 6, 10, c.Ramp.Light);
                c.Line(12, 12, 10, 10, c.Ramp.Light);
                c.Dot(8, 14, c.Ramp.Light);
            },
            ["iron_skin"] = c =>
            {
                c.Shield(8, 8);
                c.UpArrow(13, 5, small: true);
            },
            ["blade_storm"] = c =>
            {
                c.Sword(3, 13, 9, 7);
                c.Sword(13, 13, 7, 7);
                c.Sword(8, 14, 8, 6);
                c.Arc(8, 7, 6, 200, 340, c.Ramp.Light);
            },
            // Knight (Docs/ClassW1/knight.md): pale steel and gold
            // The shield driven forward, the blow going out of its face.
            ["shield_bash"] = c => c.Rows(1, 1, OathRamp,
                "..............",
                ".ttttttt......",
                ".twsMsst...L..",
                ".twsMsst..L...",
                ".tMMMMMt....LL",
                ".tssMsst.LLL..",
                ".tssMsst....LL",
                ".tssMsSt..L...",
                "..tsMSt....L..",
                "..tsMSt.......",
                "...tMt........",
                "....t........."),
            // A shield rimmed in gold held square, a blow glancing off it.
            ["block_stance"] = c => c.Rows(1, 1, OathRamp,
                "..............",
                "..LLLLLLLLL...",
                "..LwssMsssL...",
                "..LwssMsssL.y.",
                "..LMMMMMMML..y",
                "..LsssMsstLyy.",
                "..LsssMsstL..y",
                "..LsssMsttL.y.",
                "...LssMstL....",
                "...LssMttL....",
                "....LsMtL.....",
                ".....LML......",
                "......L......."),
            // A challenge: every line drawn in to it.
            ["taunt"] = c => c.Rows(1, 1, OathRamp,
                "s.....LL.....s",
                ".s....LL....s.",
                "..s...LL...s..",
                "......LL......",
                "......MM......",
                "......MM......",
                "......MM......",
                "......SS......",
                "..............",
                "......LL......",
                "..s...MM...s..",
                ".s..........s.",
                "s............s"),
            // The knight's shield and a smaller one it is sworn to, a gold line between them.
            ["guardian_oath"] = c => c.Rows(1, 1, OathRamp,
                "..............",
                "ttttttt.......",
                "twsMsst.......",
                "twsMsst.......",
                "tMMMMMt.......",
                "tssMsst.L.....",
                "tssMsst..L....",
                ".tsMst....L...",
                ".tsMst..LLLLL.",
                "..tMt...LwMSL.",
                "...t....LMMML.",
                ".........LML..",
                "..........L..."),
            // From behind the shield the blade comes back across.
            ["counter_strike"] = c => c.Rows(1, 1, OathRamp,
                ".........LLLL.",
                ".......LLM...s",
                "......LM....sw",
                ".....LM....sws",
                ".....L....sws.",
                ".........sws..",
                "tttttt..sws...",
                "twsMst.tws....",
                "twsMsttyt.....",
                "tMMMMt.y......",
                "tssMst........",
                ".tsMt.........",
                "..tt.........."),
            // A round shield turning through the air.
            ["shield_throw"] = c => c.Rows(1, 1, OathRamp,
                "..............",
                "......tttt....",
                "....ttwwsstt..",
                "...twwsssssst.",
                "LL.twssMMssst.",
                "..tswsMLLMsstt",
                "L.tsssMLLMsstt",
                "...tsssMMsstt.",
                "LL.tssssssttt.",
                "....ttsstttt..",
                "......tttt...."),
            // A wall with its battlements, the gold shield set in it.
            ["bulwark"] = c => c.Rows(1, 1, OathRamp,
                "..............",
                "ss.ss.ss.ss.ss",
                "st.st.st.st.st",
                "ssssssssssssss",
                "tttLLLLLLLLttt",
                "sstLwMMMMSLsts",
                "sstLwMMMMSLsts",
                "tttLMMMMMSLttt",
                "stsLMMMMSSLsst",
                "sts.LMMSSL.sst",
                "tttt.LMSL.tttt",
                "ssts..LL..stss",
                "tttttttttttttt"),
            // A sword of light come down point first, the floor lit round it.
            ["judgement_sword"] = c => c.Rows(1, 1, OathRamp,
                "......y.......",
                "......y.......",
                "...LLLLLLL....",
                ".....MwM......",
                ".L...MwM...L..",
                "..L..MwM..L...",
                ".....MwM......",
                ".....MwM......",
                ".....MwM......",
                "..S..MwM..S...",
                ".SSLLLwLLLSS..",
                "..SSLLLLLSS...",
                "....SSSSS....."),
            // Samurai (Docs/ClassW2/samurai.md): cherry pink (drawn 2026-12-03).
            ["iaido"] = c => c.Rows(1, 1, BlossomRamp,
                "..............",
                "...........w..",
                "..........ws..",
                ".........wsw..",
                "........ws..w.",
                ".......ws.....",
                "......ws......",
                "....yyy.......",
                "....SMy.......",
                "...SMS........",
                "..SMS.........",
                ".SMS..........",
                ".SS..........."),
            ["sheathe"] = c => c.Rows(1, 1, BlossomRamp,
                "..............",
                "..............",
                "..L.L.L.L.L...",
                "..............",
                "..............",
                ".nnyySSSSSSSS.",
                ".nnyyMMMMMMMMS",
                ".nnyySSSSSSSS.",
                "..............",
                "....L.........",
                "...LML........",
                "....L.........",
                ".............."),
            ["waning_moon"] = c => c.Rows(1, 1, BlossomRamp,
                "......wwww....",
                "....wwLLLLw...",
                "...wLLM.......",
                "..wLLM........",
                "..wLM.........",
                ".wLLM.........",
                ".wLLM.........",
                "..wLM.......w.",
                "..wLLM.....wL.",
                "...wLLMM.MwL..",
                "....wwLLLLw...",
                "......wwww....",
                ".............."),
            ["retreat_slash"] = c => c.Rows(1, 1, BlossomRamp,
                "..............",
                ".........w....",
                "..........w...",
                "...........w..",
                "...L.......Lw.",
                "..LL.......Lw.",
                ".LLLLLLLL..Lw.",
                "LLLLLLLLL..Lw.",
                ".LLLLLLLL..Lw.",
                "..LL.......Lw.",
                "...L.......w..",
                "..........w...",
                ".........w...."),
            ["foresight"] = c => c.Rows(1, 1, BlossomRamp,
                "..............",
                "..............",
                "....wwwwww....",
                "..wwLLLLLLww..",
                ".wLLLkkkkLLLw.",
                "wLLLkMwMkkLLLw",
                "wLLLkMMMkkLLLw",
                ".wLLLkkkkLLLw.",
                "..wwLLLLLLww..",
                "....wwwwww....",
                "..............",
                "ttsssssssssssw",
                ".............."),
            ["gale_slash"] = c => c.Rows(1, 1, BlossomRamp,
                "..............",
                "..............",
                "..LLLLLL......",
                ".........ww...",
                "LLLLLLLLLLsww.",
                "..ssssssssssww",
                "LLLLLLLLLLsww.",
                ".........ww...",
                "...LLLLL......",
                "..............",
                ".LLL..........",
                "..............",
                ".............."),
            ["blossom_cut"] = c => c.Rows(1, 1, BlossomRamp,
                ".....LL.....w.",
                "....LMML...w..",
                ".LL.LMML.LL...",
                "LMML.LL.wMML..",
                "LMMML..wLMML..",
                ".LLL.yw.LLL...",
                ".....wy.......",
                "..LLw.LLLL....",
                ".LMw.L.LMML...",
                ".Lw.ML.LMML...",
                ".w.LL...LL....",
                "w.............",
                ".............."),
            ["still_water"] = c => c.Rows(1, 1, BlossomRamp,
                "......w.......",
                ".....wLw......",
                ".....LLL......",
                "......L.......",
                "..............",
                "....wwwwww....",
                "..ww......ww..",
                ".w..LLLLLL..w.",
                ".w.L......L.w.",
                "..ww.LLLL.ww..",
                "....wwwwww....",
                "..............",
                ".............."),
            ["flying_swallow"] = c => c.Rows(1, 1, BlossomRamp,
                "..............",
                "..L...........",
                "..LL..........",
                "...LLL........",
                "...LLLLL..ww..",
                "....LLLLLwwww.",
                ".....MMMwwwwyw",
                "....LLLLLwwww.",
                "...LLLLL..ww..",
                "...LLL........",
                "..LL..........",
                "..L...........",
                ".............."),
            ["triple_draw"] = c => c.Rows(1, 1, BlossomRamp,
                "....w....w...w",
                "...wL...wL..wL",
                "..wL...wL..wL.",
                ".wL...wL..wL..",
                "wL...wL..wL...",
                "L...wL..wL....",
                "...wL..wL.....",
                "..wL..wL......",
                ".wL..wL.......",
                "wL..wL........",
                "L..wL.........",
                "..wL..........",
                ".............."),
            ["no_mind"] = c => c.Rows(1, 1, BlossomRamp,
                "....wwwww.....",
                "..wwLLLLLww...",
                ".wLL.....LLw..",
                ".wL.......LL..",
                "wL.........Lw.",
                "wL.........Lw.",
                "wL.........Lw.",
                ".wL.......Lw..",
                ".wLL.....Lw...",
                "..wwLL..LL....",
                "....wwww......",
                "..............",
                ".............."),
            ["issen"] = c => c.Rows(1, 1, BlossomRamp,
                "..............",
                "..L.......L...",
                ".............w",
                ".........wwww.",
                ".....wwwwwww..",
                ".wwwwwwwLL....",
                "wwwwLLLL......",
                "LLLL..........",
                "..............",
                "...L.......L..",
                "........L.....",
                "..............",
                ".............."),
            ["senbonzakura"] = c => c.Rows(1, 1, BlossomRamp,
                ".L...LL....L..",
                "LM..LM...L.LM.",
                "...L....LM....",
                ".LL...w....LL.",
                ".LM..LwL..LM..",
                "....LLwLL.....",
                "L.....w.....L.",
                "LM..L.w.L..LM.",
                "...LM.w.LM....",
                ".L..yyyyy..L..",
                "LM....n...LM..",
                "......n.......",
                ".............."),
            // Necromancer (Docs/ClassW2/necromancer.md): soul green (drawn 2026-12-03).
            ["soul_bolt"] = c => c.Rows(1, 1, SoulRamp,
                "..............",
                "..............",
                "..............",
                ".........LLL..",
                "..S....LLwwwL.",
                ".S.SMMLLwkwkwL",
                "S.SMMLLLwwwwwL",
                ".S.SMMLLwkwkL.",
                "..S....LLwwL..",
                ".........LL...",
                "..............",
                "..............",
                ".............."),
            ["soul_drink"] = c => c.Rows(1, 1, SoulRamp,
                ".L..........L.",
                ".ML........LM.",
                "..ML......LM..",
                "...ML....LM...",
                "....ML..LM....",
                ".....LwwL.....",
                "....LwwwwL....",
                ".....LwwL.....",
                "......ML......",
                "......ML......",
                ".....ML.......",
                "....ML........",
                ".............."),
            ["raise_skeleton"] = c => c.Rows(1, 1, SoulRamp,
                "....b.b.b.....",
                "....b.b.b.b...",
                "..b.b.b.b.b...",
                "..b.b.b.b.b...",
                "..b.bbbbbbb...",
                "..bbbbbbbbb...",
                "...bbbbbbb....",
                "....bbbbb.....",
                "....bbbbb.....",
                ".SSSbbbbbSSS..",
                "SMMMMMMMMMMMS.",
                ".SSSSSSSSSSS..",
                ".............."),
            ["bone_prison"] = c => c.Rows(1, 1, SoulRamp,
                "..............",
                ".bb.bb.bb.bb..",
                ".bb.bb.bb.bb..",
                "..b..b..b..b..",
                "..b..b..b..b..",
                "..b.Lb.Lb..b..",
                "..b.Lb.Lb..b..",
                "..b..b..b..b..",
                "..b..b..b..b..",
                ".bb.bb.bb.bb..",
                ".bb.bb.bb.bb..",
                "bbbbbbbbbbbbb.",
                ".............."),
            ["curse"] = c => c.Rows(1, 1, SoulRamp,
                "..............",
                "..............",
                "....SSSSSS....",
                "..SSMMMMMMSS..",
                ".SMMLLkkLLMMS.",
                "SMMLLLkkLLLMMS",
                ".SMMLLkkLLMMS.",
                "..SSMMMMMMSS..",
                "....SSSSSS....",
                "...M..M...M...",
                "...M..M...M...",
                "......M.......",
                ".............."),
            ["corpse_explosion"] = c => c.Rows(1, 1, SoulRamp,
                ".b....w.....b.",
                "..b...w....b..",
                "...b.....bb...",
                "....LwwwL.....",
                ".b..wwLww...b.",
                "ww.wwLMLww.ww.",
                ".b..wwLww...b.",
                "....LwwwL.....",
                "...b.....b....",
                "..bb..w...b...",
                ".b....w....b..",
                "..............",
                ".............."),
            ["bone_armor"] = c => c.Rows(1, 1, SoulRamp,
                "..............",
                "......bb......",
                "..bbb.bb.bbb..",
                ".b...bbbb...b.",
                "..bbb.bb.bbb..",
                ".b...bbbb...b.",
                "..bbb.bb.bbb..",
                ".b...bbbb...b.",
                "..bbb.bb.bbb..",
                "......bb......",
                ".....bbbb.....",
                "......bb......",
                ".............."),
            ["life_drain"] = c => c.Rows(1, 1, SoulRamp,
                "..............",
                "..rr.rr.......",
                ".rrrrrrr......",
                ".rrwrrrr......",
                ".rrrrrrr.L....",
                "..rrrrr.LML...",
                "...rrr.LM.LM..",
                "....r.LM...ML.",
                ".....LM.....L.",
                "....LM........",
                "...LML........",
                "..LMML........",
                "...LL........."),
            ["skeleton_mage"] = c => c.Rows(1, 1, SoulRamp,
                ".....S......L.",
                "....SMS....LwL",
                "...SMMMS....L.",
                "..SMMMMMS...n.",
                ".SSSSSSSSS..n.",
                "...bbbbb....n.",
                "..bbbbbbb...n.",
                "..bLkbLkb...n.",
                "..bbbkbbb...n.",
                "...bbbbb....n.",
                "...b.b.b....n.",
                "..............",
                ".............."),
            ["plague"] = c => c.Rows(1, 1, SoulRamp,
                "..............",
                "....MM....L...",
                "...MLLM.......",
                "...MLLM..MM...",
                ".L..MM..MLLM..",
                "........MLLM..",
                "..MMM....MM...",
                ".MLLLM........",
                ".MLwLM...L....",
                ".MLLLM..LML...",
                "..MMM....L....",
                "......L.......",
                ".............."),
            ["lord_of_dead"] = c => c.Rows(1, 1, SoulRamp,
                "..y...y...y...",
                "..yy.yyy.yy...",
                "..yyyyyyyyy...",
                "..yryyLyyry...",
                "...bbbbbbb....",
                "..bbbbbbbbb...",
                "..bkkbbbkkb...",
                "..bkLbbbkLb...",
                "..bbbbkbbbb...",
                "...bbbbbbb....",
                "...bkbkbkb....",
                "....b.b.b.....",
                ".............."),
            ["army_of_dead"] = c => c.Rows(1, 1, SoulRamp,
                ".s...s...s....",
                ".s...s...s..S.",
                ".s...s...s.SMS",
                ".s.bbb...s..S.",
                ".sbbbbb.bbb...",
                ".sbkbkbbbbbb..",
                "bbbbbbbbkbkb..",
                "bkbkbbbbbbbb..",
                "bbbbb.bbb.b...",
                ".b.b...b.b....",
                "SSSSSSSSSSSSS.",
                "..............",
                ".............."),
            ["soul_harvest"] = c => c.Rows(1, 1, SoulRamp,
                "..sssssss.....",
                ".sswwwwwsss...",
                ".s.......ssn..",
                "..........sn..",
                "...L.......n..",
                "..LwL.....n...",
                "...L......n...",
                ".........n....",
                ".L.......n....",
                "LwL.....n..L..",
                ".L......n.LwL.",
                ".......n...L..",
                ".............."),
            // Druid (Docs/ClassW2/druid.md): leaf green (drawn 2026-12-03).
            ["thorn_vine"] = c => c.Rows(1, 1, LeafRamp,
                ".........g....",
                "....w...gMg...",
                "...MM....M.w..",
                "..M..M...MM...",
                ".wM...M...M...",
                "..M...MM..Mw..",
                "..MM...M..M...",
                "...M...MMMM...",
                ".w.MM....w....",
                "....MM........",
                ".....MMw......",
                "SSSSSSSSSSSS..",
                ".............."),
            ["wolf_form"] = c => c.Rows(1, 1, LeafRamp,
                "..............",
                "..s......s....",
                "..ss....ss....",
                "..sts..sts....",
                "..sssssssss...",
                ".ssssssssss...",
                ".swkssskwss...",
                ".sssssssssss..",
                "..ssstttsssss.",
                "...sstkkttss..",
                "....sswwss....",
                ".....ssss.....",
                ".............."),
            ["bear_form"] = c => c.Rows(1, 1, LeafRamp,
                "..............",
                "..nn......nn..",
                ".nnnn....nnnn.",
                ".nnnnnnnnnnnn.",
                "..nnnnnnnnnn..",
                ".nnnnnnnnnnnn.",
                ".nnknnnnnnknn.",
                ".nnnnnnnnnnnn.",
                ".nnnnooooonnn.",
                "..nnookkoonn..",
                "..nnnooooonn..",
                "...nnnnnnnn...",
                ".............."),
            ["regrowth_rain"] = c => c.Rows(1, 1, LeafRamp,
                "....www.......",
                "..wwwwwww.....",
                ".wwwwwwwwww...",
                ".wwwwwwwwwww..",
                "..sssssssss...",
                "..............",
                "..g...g...g...",
                "....g...g.....",
                "..g...g...g...",
                "......g.......",
                "....g.M.g.....",
                ".....gMg......",
                "......M......."),
            ["claw"] = c => c.Rows(1, 1, LeafRamp,
                "..............",
                "..w...w...w...",
                "..w...w...w...",
                "..ww..ww..ww..",
                "...w...w...w..",
                "...ww..ww..ww.",
                "....w...w...w.",
                "....ww..ww..ww",
                ".....w...w...w",
                ".....L...L...L",
                "......L...L...",
                "..............",
                ".............."),
            ["maul"] = c => c.Rows(1, 1, LeafRamp,
                "...nn..nn.....",
                ".n.nn..nn.n...",
                "nn........nn..",
                "nn..nnnn..nn..",
                "...nnnnnn.....",
                "..nnnnnnnn....",
                "..nnnnnnnn....",
                "...nnnnnn.....",
                "....nnnn......",
                ".w..........w.",
                "..w.w....w.w..",
                "SSSSSSSSSSSSS.",
                ".............."),
            ["entangling_roots"] = c => c.Rows(1, 1, LeafRamp,
                "..n........n..",
                "..nn......nn..",
                "...n..gg..n...",
                "...nn.gg.nn...",
                "....nn..nn....",
                ".....nnnn.....",
                "....nn..nn....",
                "...nn....nn...",
                "..nn..nn..nn..",
                ".nn..nnnn..nn.",
                "nn..nn..nn..nn",
                "SSSSSSSSSSSSSS",
                ".............."),
            ["pack_howl"] = c => c.Rows(1, 1, LeafRamp,
                ".....s....www.",
                "....ss...wwwww",
                "...sss...wwwww",
                "..ssss....www.",
                ".sssss........",
                "ssksss..L.....",
                ".sssss...L....",
                "..wssss...L...",
                "...ssss...L...",
                "...sssss.L....",
                "...ssssss.....",
                "...sssssss....",
                ".............."),
            ["pack_hunt"] = c => c.Rows(1, 1, LeafRamp,
                "..............",
                ".s.s..........",
                "s.s.s.........",
                ".sss...s.s....",
                ".sss..s.s.s...",
                ".......sss....",
                ".......sss....",
                "..s.s.........",
                ".s.s.s...s.s..",
                "..sss...s.s.s.",
                "..sss....sss..",
                ".........sss..",
                ".............."),
            ["thick_hide"] = c => c.Rows(1, 1, LeafRamp,
                "..nnnnnnnnnn..",
                ".nnonnnnnonnn.",
                ".nnnnonnnnnnn.",
                ".nonnnnnonnon.",
                ".nnnnnnnnnnnn.",
                ".nnnonnnnnonn.",
                "..nnnnnonnnn..",
                "..nonnnnnnon..",
                "...nnnnonnn...",
                "....nnnnnn....",
                ".....nnnn.....",
                "......nn......",
                ".............."),
            ["nature_wrath"] = c => c.Rows(1, 1, LeafRamp,
                "...gMMMMMg....",
                "..gMMgMMgMg...",
                "..MMgMMMMMM...",
                "...MMMMMgM....",
                "......ww......",
                ".....ww.......",
                "....wwww......",
                "......ww......",
                ".....ww..M....",
                ".M..ww..MM..M.",
                ".MM.w..MMM.MM.",
                "MMMMMMMMMMMMMM",
                ".............."),
            ["ancient_treant"] = c => c.Rows(1, 1, LeafRamp,
                "...gMMgMMg....",
                "..MMgMMMMMMg..",
                ".gMMMMgMMgMM..",
                ".MMgMMMMMMMM..",
                "..MMMnnnMMM...",
                "....nnnnn.....",
                "....nknkn.....",
                "....nnnnn.....",
                "....nkkkn.....",
                "...nnnnnnn....",
                "..nn.nnn.nn...",
                ".nn..n.n..nn..",
                ".............."),
            ["dragon_awakening"] = c => c.Rows(1, 1, LeafRamp,
                ".r..........r.",
                ".rr........rr.",
                "..rr.rrrr.rr..",
                "..rrrrrrrrrr..",
                ".rrrrrrrrrrrr.",
                ".rryrrrrrryrr.",
                ".rrrrrrrrrrrr.",
                "..rrrrrrrrrr..",
                "...rrkrrkrr...",
                "...rrrrrrrr...",
                "....rwrrwr....",
                ".....oooo.....",
                "......oy......"),
            // Monk (Docs/ClassW2/monk.md): stand-in pictures in ki amber, plain shapes, until the art pass (W2b README 남은 것).
            ["flurry_fist"] = c => { c.Disc(5, 6, 2, KiRamp.Main); c.Disc(9, 8, 2, KiRamp.Light); c.Line(1, 6, 3, 6, KiRamp.Shade); c.Line(5, 9, 7, 9, KiRamp.Shade); c.Dot(12, 8, Gold); },
            ["deflect"] = c => { c.Arc(8, 8, 5, -60, 60, KiRamp.Light); c.Arrow(2, 4, 7, 7); c.Arrow(9, 9, 13, 13); },
            ["beckon"] = c => { c.Disc(8, 8, 2, KiRamp.Main); c.Ring(8, 8, 5, KiRamp.Shade); c.Chevrons(2, 8); c.Dot(13, 8, Gold); },
            ["afterimage_step"] = c => { c.Disc(4, 9, 2, KiRamp.Shade); c.Disc(8, 8, 2, KiRamp.Main); c.Disc(12, 7, 2, KiRamp.Light); },
            ["redirect"] = c => { c.Arc(7, 8, 5, 90, 270, KiRamp.Light); c.Arrow(7, 3, 13, 3); c.Arrow(2, 13, 7, 13); },
            ["iron_mountain"] = c => { c.Line(3, 13, 8, 3, KiRamp.Main); c.Line(8, 3, 13, 13, KiRamp.Main); c.Line(3, 13, 13, 13, KiRamp.Shade); c.Arrow(1, 8, 6, 8, thick: true); },
            ["whirlwind_kick"] = c => { c.Ring(8, 8, 5, KiRamp.Shade); c.Arc(8, 8, 5, 200, 340, KiRamp.Light); c.Arc(8, 8, 3, 20, 160, KiRamp.Main); c.Dot(8, 8, Gold); },
            ["collapse_fist"] = c => { c.Disc(7, 8, 3, KiRamp.Main); c.Burst(11, 8, 3); c.Line(1, 8, 3, 8, KiRamp.Shade); },
            ["ki_wave"] = c => { c.Line(2, 8, 13, 8, KiRamp.Light); c.Line(2, 7, 13, 7, KiRamp.Main); c.Line(2, 9, 13, 9, KiRamp.Main); c.Disc(3, 8, 2, Gold); },
            ["flow_stance"] = c => { c.Arc(8, 8, 5, 0, 180, KiRamp.Main); c.Arc(8, 8, 5, 180, 360, KiRamp.Shade); c.UpArrow(8, 3, small: true); },
            ["ki_burst"] = c => { c.Burst(8, 8, 5); c.Disc(8, 8, 2, Gold); },
            ["hundred_fists"] = c => { for (int i = 0; i < 4; i++) c.Disc(4 + i * 2, 4 + (i % 2) * 6, 1, i % 2 == 0 ? KiRamp.Light : KiRamp.Main); c.Disc(11, 8, 2, Gold); c.Ring(11, 8, 3, KiRamp.Shade); },
            ["shadowless_step"] = c => { c.Disc(8, 8, 2, KiRamp.Light); c.Ring(8, 8, 4, KiRamp.Shade); c.Dot(2, 3, KiRamp.Main); c.Dot(13, 3, KiRamp.Main); c.Dot(2, 13, KiRamp.Main); c.Dot(13, 13, KiRamp.Main); c.Crown(8, 1); },
            // Bard (Docs/ClassW2/bard.md): stand-in pictures in song lilac, plain shapes, until the art pass (W2b README 남은 것).
            ["sound_note"] = c => { c.Disc(6, 11, 2, SongRamp.Light); c.Line(8, 3, 8, 11, SongRamp.Main); c.Line(8, 3, 12, 5, SongRamp.Main); },
            ["war_song"] = c => { c.Disc(5, 11, 2, SongRamp.Main); c.Line(7, 4, 7, 11, SongRamp.Light); c.Line(10, 3, 14, 13, Rgba.Hex("#E06048")); c.Line(14, 3, 10, 13, Rgba.Hex("#E06048")); },
            ["guard_song"] = c => { c.Shield(9, 8); c.Disc(3, 12, 1, SongRamp.Light); c.Line(4, 6, 4, 12, SongRamp.Light); },
            ["discord"] = c => { c.Burst(8, 8, 4); c.Line(2, 4, 14, 12, SongRamp.Shade); c.Line(2, 12, 14, 4, SongRamp.Main); },
            ["lullaby"] = c => { c.Arc(8, 8, 5, 60, 300, SongRamp.Light); c.Dot(12, 4, Gold); c.Dot(13, 7, Gold); c.Dot(11, 11, SongRamp.Main); },
            ["gale_song"] = c => { c.Chevrons(2, 8); c.Disc(11, 11, 2, SongRamp.Light); c.Line(13, 4, 13, 11, SongRamp.Main); },
            ["encore"] = c => { c.Disc(5, 11, 2, SongRamp.Main); c.Disc(11, 11, 2, SongRamp.Light); c.Line(7, 4, 7, 11, SongRamp.Main); c.Line(13, 4, 13, 11, SongRamp.Light); c.Line(7, 4, 13, 4, Gold); },
            ["echo"] = c => { c.Disc(3, 8, 2, SongRamp.Light); c.Arc(3, 8, 5, -45, 45, SongRamp.Main); c.Arc(3, 8, 8, -40, 40, SongRamp.Main); c.Arc(3, 8, 11, -35, 35, SongRamp.Shade); },
            ["ballad"] = c => { c.UpArrow(8, 3, small: false); c.Disc(4, 12, 1, SongRamp.Light); c.Disc(12, 12, 1, SongRamp.Light); },
            ["harmony"] = c => { c.Disc(5, 11, 2, SongRamp.Main); c.Disc(10, 9, 2, SongRamp.Light); c.Line(7, 3, 7, 11, SongRamp.Main); c.Line(12, 1, 12, 9, SongRamp.Light); c.Line(7, 3, 12, 1, SongRamp.Shade); },
            ["calm_song"] = c => { c.Disc(8, 8, 4, SongRamp.Shade); c.Ring(8, 8, 6, SongRamp.Light); c.Line(8, 5, 8, 11, Rgba.Hex("#7CE08C")); c.Line(5, 8, 11, 8, Rgba.Hex("#7CE08C")); },
            ["grand_chorus"] = c => { for (int i = 0; i < 3; i++) { c.Disc(3 + i * 5, 12 - i, 1, SongRamp.Light); c.Line(4 + i * 5, 5 - i, 4 + i * 5, 12 - i, SongRamp.Main); } c.Crown(8, 0); },
            ["requiem"] = c => { c.Disc(8, 9, 5, SongRamp.Shade); c.Ring(8, 9, 6, SongRamp.Main); c.Disc(7, 11, 1, Gold); c.Line(8, 5, 8, 11, Gold); c.Crown(8, 0); },
            // Chronomancer (Docs/ClassW2/chronomancer.md): stand-in pictures in hourglass sand, plain shapes, until the art pass (W2b README 남은 것).
            ["time_bolt"] = c => { c.Line(2, 8, 9, 8, SandRamp.Shade); c.Disc(11, 8, 2, SandRamp.Light); c.Line(11, 6, 11, 8, SandRamp.Shade); },
            ["haste"] = c => { c.Chevrons(2, 8); c.Ring(11, 8, 3, SandRamp.Light); c.Line(11, 8, 11, 6, SandRamp.Main); },
            ["rewind"] = c => { c.Arc(8, 8, 5, 40, 320, SandRamp.Light); c.Line(3, 4, 3, 8, SandRamp.Main); c.Line(3, 8, 7, 8, SandRamp.Main); c.Dot(8, 8, Gold); },
            ["slow_field"] = c => { c.Disc(8, 8, 5, SandRamp.Shade); c.Ring(8, 8, 6, SandRamp.Main); c.Line(8, 8, 8, 4, SandRamp.Light); c.Line(8, 8, 11, 8, SandRamp.Light); },
            ["afterimage"] = c => { c.Disc(5, 8, 3, SandRamp.Shade); c.Disc(10, 8, 3, SandRamp.Light); c.Dot(10, 7, Gold); },
            ["stasis"] = c => { c.Ring(8, 8, 6, SandRamp.Light); c.Line(4, 4, 12, 12, SandRamp.Main); c.Line(12, 4, 4, 12, SandRamp.Main); c.Disc(8, 8, 1, Gold); },
            ["time_leap"] = c => { c.Disc(3, 12, 2, SandRamp.Shade); c.Arc(8, 12, 5, 180, 360, SandRamp.Main); c.Disc(13, 12, 2, SandRamp.Light); },
            ["premonition"] = c => { c.Disc(8, 8, 3, SandRamp.Main); c.Ring(8, 8, 5, SandRamp.Light); c.Disc(8, 8, 1, Gold); c.Line(2, 8, 4, 8, SandRamp.Light); c.Line(12, 8, 14, 8, SandRamp.Light); },
            ["aging"] = c => { c.Disc(8, 8, 4, SandRamp.Shade); c.Line(5, 5, 11, 11, SandRamp.Main); c.Line(5, 11, 8, 8, SandRamp.Light); c.Dot(12, 4, SandRamp.Light); },
            ["hourglass"] = c => { c.Line(4, 2, 12, 2, SandRamp.Shade); c.Line(4, 14, 12, 14, SandRamp.Shade); c.Line(5, 3, 11, 13, SandRamp.Main); c.Line(11, 3, 5, 13, SandRamp.Main); c.Disc(8, 12, 1, SandRamp.Light); c.Dot(8, 5, SandRamp.Light); },
            ["haste_field"] = c => { c.Ring(8, 8, 6, SandRamp.Main); c.Chevrons(4, 8); c.Dot(8, 2, Gold); },
            ["time_stop"] = c => { c.Disc(8, 9, 5, SandRamp.Shade); c.Ring(8, 9, 6, SandRamp.Light); c.Line(6, 6, 6, 12, Gold); c.Line(10, 6, 10, 12, Gold); c.Crown(8, 0); },
            ["regression"] = c => { c.Arc(8, 9, 5, 20, 340, SandRamp.Light); c.Line(3, 5, 3, 9, Gold); c.Line(3, 9, 7, 9, Gold); c.Disc(8, 9, 1, SandRamp.Main); c.Crown(8, 0); },
            // Warden (Docs/ClassW2/warden.md): stand-in pictures in ward sky blue, plain shapes, until the art pass (W2b README 남은 것).
            ["ward_bolt"] = c => { c.Line(2, 8, 10, 8, WardRamp.Shade); c.Disc(11, 8, 2, WardRamp.Light); c.Ring(11, 8, 3, WardRamp.Main); },
            ["protect_sign"] = c => { c.Shield(8, 8); c.Ring(8, 8, 6, WardRamp.Light); },
            ["raise_barrier"] = c => { for (int y = 3; y <= 12; y++) { c.Dot(7, y, WardRamp.Main); c.Dot(8, y, WardRamp.Light); c.Dot(9, y, WardRamp.Shade); } c.Chevrons(2, 8); },
            ["recall_wards"] = c => { c.Ring(8, 8, 6, WardRamp.Shade); c.Arrow(13, 3, 9, 7); c.Arrow(3, 13, 7, 9); c.Disc(8, 8, 1, Gold); },
            ["reflect_veil"] = c => { c.Arc(6, 8, 6, -60, 60, WardRamp.Light); c.Arrow(13, 5, 9, 7); c.Arrow(9, 9, 13, 12); },
            ["seal_circle"] = c => { c.Ring(8, 8, 6, WardRamp.Main); c.Ring(8, 8, 3, WardRamp.Light); c.Line(5, 5, 11, 11, WardRamp.Shade); c.Line(11, 5, 5, 11, WardRamp.Shade); },
            ["drawing_ward"] = c => { c.Ring(8, 8, 5, WardRamp.Main); c.Arrow(1, 8, 5, 8); c.Arrow(15, 8, 11, 8); c.Dot(8, 8, Gold); },
            ["resonance"] = c => { c.Disc(8, 8, 2, WardRamp.Light); c.Arc(8, 8, 4, 0, 360, WardRamp.Main); c.Arc(8, 8, 6, 30, 150, WardRamp.Shade); c.Arc(8, 8, 6, 210, 330, WardRamp.Shade); },
            ["ward_burst"] = c => { c.Ring(8, 8, 6, WardRamp.Shade); c.Burst(8, 8, 4); c.Disc(8, 8, 1, WardRamp.Light); },
            ["dual_ward"] = c => { c.Ring(6, 8, 4, WardRamp.Main); c.Ring(10, 8, 4, WardRamp.Light); },
            ["guardian_circle"] = c => { c.Disc(8, 8, 6, WardRamp.Shade); c.Ring(8, 8, 6, WardRamp.Light); c.UpArrow(8, 4, small: true); },
            ["sanctuary"] = c => { c.Disc(8, 9, 5, WardRamp.Main); c.Ring(8, 9, 6, Gold); c.Crown(8, 1); },
            ["net_of_heaven"] = c => { for (int i = 2; i <= 14; i += 3) { c.Line(i, 2, i, 14, WardRamp.Main); c.Line(2, i, 14, i, WardRamp.Shade); } c.Disc(8, 8, 2, WardRamp.Light); c.Crown(8, 0); },
            // Rogue (Docs/ClassW2/rogue.md): shadow violet (drawn 2026-12-03).
            ["vital_stab"] = c => c.Rows(1, 1, ShadeRamp,
                "..............",
                "..........nn..",
                ".........ynn..",
                "........syy...",
                ".......sws.y..",
                "......sws.....",
                ".....sws......",
                "....sws.......",
                ".r.sws........",
                "..rws.........",
                ".rrr..r.......",
                "r.r.r.........",
                "..r..........."),
            ["stealth"] = c => c.Rows(1, 1, ShadeRamp,
                "..............",
                ".....SSSS.....",
                "....SMMMMS....",
                "...SMMLLMMS...",
                "...SMkkkkMS...",
                "..SMkwkkwkMS..",
                "..SMkkkkkkMS..",
                "..SMMkkkkMMS..",
                "..SMMMMMMMMS..",
                "..S.M.MM.M.S..",
                "...M.M..M.M...",
                "..S...M....S..",
                ".....S..S....."),
            ["poison_coat"] = c => c.Rows(1, 1, ShadeRamp,
                ".......s......",
                "......sws.....",
                "......swsg....",
                ".....gsws.....",
                ".....gswsg....",
                "......swsg....",
                ".....gsws.....",
                "......sws..g..",
                "....yyyyyy....",
                "......nn...g..",
                "......nn......",
                "......yy..ggg.",
                ".............."),
            ["shadow_step"] = c => c.Rows(1, 1, ShadeRamp,
                "..............",
                "..............",
                ".D...S...ML...",
                "DDD.SSS.MLLM..",
                ".D...S...ML...",
                "DDD.SSS.MMMM.w",
                "D.D.S.S.M.MMww",
                ".D...S...MM.w.",
                "D.D.S.S.M..M..",
                "D.D.S.S.M..M..",
                "..............",
                ".DDDSSSSMMMM..",
                ".............."),
            ["smoke_bomb"] = c => c.Rows(1, 1, ShadeRamp,
                ".........y....",
                "........n.o...",
                ".......n......",
                ".....tttt.....",
                "....tsssst....",
                "...tsswssst...",
                "...tswsssst...",
                "...tsssssst...",
                ".S..tsssst.S..",
                "SMS..tttt.SMS.",
                "MLMS.SS..SMLM.",
                "SMMMSMMSSMMMS.",
                ".............."),
            ["fan_of_knives"] = c => c.Rows(1, 1, ShadeRamp,
                "..............",
                "......w.......",
                "..w...s...w...",
                "..sw..s..ws...",
                "...s..s..s....",
                "w...s.s.s...w.",
                ".sw.s.s.s.ws..",
                "..ss.sss.ss...",
                "....sssss.....",
                ".....yyy......",
                ".....nnn......",
                "......n.......",
                ".............."),
            ["rend"] = c => c.Rows(1, 1, ShadeRamp,
                "..............",
                ".........ww...",
                ".......wwss...",
                ".....wwss.....",
                "...wwss.......",
                "..wss...r.....",
                ".ws....rr.....",
                ".s.r...rr..r..",
                "..rr....r.rr..",
                "..rr......rr..",
                "...r...r...r..",
                "......rrr.....",
                ".......r......"),
            ["shadow_clone"] = c => c.Rows(1, 1, ShadeRamp,
                "..............",
                "...SS...LL....",
                "..SSSS.LLLL...",
                "..SSSS.LwLw...",
                "...SS...LL....",
                "..SSSS.MMMM...",
                ".SSSSSMMMMMM..",
                ".S.SS.M.MM.M..",
                ".S.SS.M.MM.M..",
                "...SS...MM....",
                "..S..S.M..M...",
                "..S..S.M..M...",
                ".DDDDDDDDDDDD."),
            ["assassinate"] = c => c.Rows(1, 1, ShadeRamp,
                "......nn......",
                "......nn......",
                "....yyyyyy....",
                "......ws......",
                "......ws......",
                "......ws......",
                ".r....ws....r.",
                "..r...ws...r..",
                "...r..ws..r...",
                "....r.ws.r....",
                ".....rwsr.....",
                "....rr.w.rr...",
                ".............."),
            ["evasion_mastery"] = c => c.Rows(1, 1, ShadeRamp,
                "..............",
                ".....LL.......",
                "...LLML..MMM..",
                "..LLMML..MMM..",
                ".LLMMM...MMM..",
                "..LMM....MMM..",
                "...LLM...MMM..",
                ".....L..MMMMM.",
                "........MMMMMM",
                "........SSSSSS",
                "..............",
                ".w..w..w......",
                ".............."),
            ["death_mark"] = c => c.Rows(1, 1, ShadeRamp,
                "......rr......",
                "...rr.rr.rr...",
                "..r........r..",
                "..r..wwww..r..",
                "....wwwwww....",
                ".rr.wkwwkw.rr.",
                ".rr.wkwwkw.rr.",
                "....wwwkww....",
                "..r..wwww..r..",
                "..r..w.w.w.r..",
                "...rr.rr.rr...",
                "......rr......",
                ".............."),
            ["shadow_execution"] = c => c.Rows(1, 1, ShadeRamp,
                ".w....LL....w.",
                ".sw.LLMMLL.ws.",
                "..swLMMMMLws..",
                "..LswMMMMwsL..",
                "..LMswMMwsML..",
                "..LMMswwsMML..",
                "..LMMMwwMMML..",
                "...LMswwsML...",
                "...ysw..wsy...",
                "..nysLLLLsyn..",
                ".nn.y....y.nn.",
                ".n..........n.",
                ".............."),
            ["smoke_storm"] = c => c.Rows(1, 1, ShadeRamp,
                "....SMMMS.....",
                "..SMMLLLMMS...",
                ".SMLL.w..LMS..",
                ".ML..SMMS..LM.",
                "SML.SMLLMS..M.",
                "SM..ML.wLM..MS",
                "SM..ML..MS.LMS",
                ".MS..MMMS..LM.",
                ".SMS......LMS.",
                "..SMMLLLLMMS..",
                "....SMMMMS..w.",
                ".w............",
                ".............."),
            // Fire mage
            ["fireball"] = c => c.Orb(9, 7, 3, trail: true),
            ["flame_brand"] = c =>
            {
                c.Sword(4, 13, 12, 5);
                c.Flame(10, 9, 5, small: true);
            },
            ["fire_ring"] = c =>
            {
                c.Ring(8, 9, 5, c.Ramp.Main);
                c.Flame(3, 11, 4, small: true);
                c.Flame(13, 11, 4, small: true);
                c.Flame(8, 6, 4, small: true);
            },
            ["meteor"] = c =>
            {
                c.Line(2, 2, 7, 7, c.Ramp.Light);
                c.Line(4, 1, 8, 5, c.Ramp.Main);
                c.Line(1, 4, 5, 8, c.Ramp.Main);
                c.Disc(10, 10, 3, Rock);
                c.Dot(9, 9, c.Ramp.Light);
                c.Dot(11, 11, Rock.Scale(0.6f));
            },
            ["flame_burst"] = c =>
            {
                c.Orb(4, 4, 2, trail: false);
                c.Orb(11, 4, 2, trail: false);
                c.Orb(8, 10, 2, trail: false);
                c.Dot(2, 13, c.Ramp.Shade);
                c.Dot(13, 13, c.Ramp.Shade);
            },
            ["inferno"] = c =>
            {
                c.Flame(8, 14, 12, small: false);
                c.Flame(4, 14, 6, small: true);
                c.Flame(12, 14, 6, small: true);
            },
            // A patch of ground alight: low flames on a glowing pool.
            ["burning_ground"] = c =>
            {
                c.Line(4, 11, 11, 11, c.Ramp.Main);
                c.Line(2, 12, 13, 12, c.Ramp.Shade);
                c.Line(4, 13, 11, 13, Rock);
                c.Flame(4, 11, 4, small: true);
                c.Flame(8, 11, 6, small: true);
                c.Flame(12, 11, 3, small: true);
                c.Dot(6, 4, c.Ramp.Shade);
                c.Dot(11, 6, c.Ramp.Shade);
            },
            // The burn stacks (three pips) going off.
            ["ignite"] = c =>
            {
                c.Burst(8, 6, 5);
                c.Disc(4, 13, 1, c.Ramp.Main);
                c.Disc(8, 13, 1, c.Ramp.Light);
                c.Disc(12, 13, 1, c.Ramp.Main);
            },
            ["flame_shield"] = c =>
            {
                c.Flame(3, 13, 9, small: true);
                c.Flame(13, 13, 9, small: true);
                c.Shield(8, 8);
                c.Flame(8, 14, 3, small: true);
            },
            // A column of fire out of a ring on the ground.
            ["fire_pillar"] = c =>
            {
                c.Line(3, 13, 13, 13, c.Ramp.Shade);
                c.Line(4, 12, 12, 12, c.Ramp.Main);
                c.Line(6, 3, 6, 12, c.Ramp.Shade);
                c.Line(10, 4, 10, 12, c.Ramp.Shade);
                c.Line(7, 2, 7, 12, c.Ramp.Main);
                c.Line(9, 3, 9, 12, c.Ramp.Main);
                c.Line(8, 2, 8, 13, c.Ramp.Light);
                c.Line(8, 6, 8, 11, White);
                c.Dot(5, 5, c.Ramp.Main);
                c.Dot(11, 7, c.Ramp.Main);
                c.Dot(8, 1, c.Ramp.Shade);
            },
            // One enemy's fire carried over to two more.
            ["combustion"] = c =>
            {
                c.Flame(4, 13, 10, small: true);
                c.Line(7, 5, 10, 3, c.Ramp.Light);
                c.Line(7, 10, 10, 12, c.Ramp.Light);
                c.Flame(12, 6, 4, small: true);
                c.Flame(12, 14, 4, small: true);
            },
            // Many small rocks coming down at once.
            ["meteor_shower"] = c =>
            {
                int[,] rocks = { { 5, 5 }, { 12, 4 }, { 8, 9 }, { 4, 12 }, { 12, 12 } };
                for (int i = 0; i < 5; i++)
                {
                    int x = rocks[i, 0], y = rocks[i, 1];
                    c.Line(x - 3, y - 3, x - 1, y - 1, i % 2 == 0 ? c.Ramp.Light : c.Ramp.Main);
                    c.Disc(x, y, 1, c.Ramp.Main);
                    c.Dot(x, y, White);
                    c.Dot(x + 1, y + 1, Rock);
                }
            },
            ["phoenix_descent"] = c => c.Phoenix(8, 2),
            // Cryomancer
            // A short shard with a few crumbs of ice behind it.
            ["ice_bolt"] = c =>
            {
                c.Dot(2, 13, c.Ramp.Shade);
                c.Dot(4, 12, c.Ramp.Shade);
                c.Dot(4, 10, c.Ramp.Shade);
                c.Line(5, 11, 12, 4, c.Ramp.Light);
                c.Line(5, 10, 11, 4, c.Ramp.Main);
                c.Line(6, 11, 12, 5, c.Ramp.Main);
                c.Line(7, 9, 10, 6, White);
                c.Dot(13, 3, White);
                c.Dot(12, 3, c.Ramp.Light);
                c.Dot(13, 4, c.Ramp.Light);
            },
            // A ring of frost with icicles pointing out of it.
            ["rime_ring"] = c =>
            {
                c.Ring(8, 8, 4, c.Ramp.Light);
                c.Line(8, 1, 8, 3, c.Ramp.Main);
                c.Line(8, 13, 8, 14, c.Ramp.Main);
                c.Line(1, 8, 3, 8, c.Ramp.Main);
                c.Line(13, 8, 14, 8, c.Ramp.Main);
                c.Dot(4, 4, White);
                c.Dot(12, 4, White);
                c.Dot(4, 12, White);
                c.Dot(12, 12, White);
                c.Dot(8, 8, c.Ramp.Shade);
            },
            ["ice_armor"] = c =>
            {
                c.Breastplate(8, 3);
                c.Snowflake(12, 12, 1);
            },
            // A sheet of ice on the floor under a snowflake.
            ["ice_field"] = c =>
            {
                c.Snowflake(8, 5, 2);
                c.Line(4, 10, 11, 10, c.Ramp.Light);
                c.Line(2, 11, 13, 11, c.Ramp.Main);
                c.Line(2, 12, 13, 12, c.Ramp.Main);
                c.Line(4, 13, 11, 13, c.Ramp.Shade);
                c.Line(4, 11, 6, 11, White);
                c.Dot(10, 12, White);
            },
            // Someone shut inside a block of ice.
            ["deep_freeze"] = c =>
            {
                for (int y = 3; y <= 13; y++) c.Line(4, y, 12, y, y == 3 ? White : y == 13 ? c.Ramp.Shade : c.Ramp.Main);
                c.Line(4, 3, 4, 13, c.Ramp.Light);
                c.Line(12, 4, 12, 13, c.Ramp.Shade);
                c.Disc(8, 6, 1, Outline);
                c.Line(7, 8, 9, 8, Outline);
                c.Line(8, 8, 8, 11, Outline);
                c.Line(7, 9, 7, 11, Outline);
                c.Line(9, 9, 9, 11, Outline);
                c.Dot(6, 5, White);
                c.Dot(10, 11, c.Ramp.Light);
            },
            // A long spear through two targets.
            ["frost_spear"] = c =>
            {
                c.Ring(5, 11, 2, c.Ramp.Shade);
                c.Ring(9, 7, 2, c.Ramp.Shade);
                c.Line(1, 14, 12, 3, c.Ramp.Light);
                c.Line(2, 14, 13, 3, c.Ramp.Main);
                c.Line(10, 2, 13, 2, White);
                c.Line(13, 2, 13, 5, White);
                c.Dot(12, 3, White);
            },
            // A frozen thing breaking: pieces thrown out to the corners from a cracked middle.
            ["shatter"] = c =>
            {
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    for (int sy = -1; sy <= 1; sy += 2)
                    {
                        c.Line(8 + sx * 3, 8 + sy * 3, 8 + sx * 5, 8 + sy * 5, c.Ramp.Light);
                        c.Line(8 + sx * 3, 8 + sy * 4, 8 + sx * 4, 8 + sy * 5, c.Ramp.Main);
                        c.Dot(8 + sx * 6, 8 + sy * 6, White);
                    }
                }
                c.Disc(8, 8, 1, c.Ramp.Main);
                c.Line(7, 6, 8, 8, Outline);
                c.Line(8, 8, 9, 10, Outline);
                c.Dot(8, 2, c.Ramp.Shade);
                c.Dot(8, 14, c.Ramp.Shade);
                c.Dot(2, 8, c.Ramp.Shade);
                c.Dot(14, 8, c.Ramp.Shade);
            },
            // Five pillars of ice side by side.
            ["ice_wall"] = c =>
            {
                for (int i = 0; i < 5; i++)
                {
                    int x = 1 + i * 3, top = i % 2 == 0 ? 5 : 3;
                    c.Line(x, top, x, 12, c.Ramp.Light);
                    c.Line(x + 1, top + 1, x + 1, 12, c.Ramp.Main);
                    c.Dot(x, top, White);
                }
                c.Line(1, 13, 14, 13, c.Ramp.Shade);
            },
            ["frost_spirit"] = c =>
            {
                c.Wisp(7, 6);
                c.Snowflake(12, 12, 2);
            },
            // Cold coming off the caster in the middle.
            ["chill_aura"] = c =>
            {
                c.Arc(8, 8, 6, 20, 70, c.Ramp.Shade);
                c.Arc(8, 8, 6, 110, 160, c.Ramp.Shade);
                c.Arc(8, 8, 6, 200, 250, c.Ramp.Shade);
                c.Arc(8, 8, 6, 290, 340, c.Ramp.Shade);
                c.Ring(8, 8, 3, c.Ramp.Main);
                c.Disc(8, 8, 1, c.Ramp.Light);
                c.Dot(8, 8, White);
                c.Snowflake(8, 2, 1);
                c.Snowflake(8, 14, 1);
                c.Snowflake(2, 8, 1);
                c.Snowflake(14, 8, 1);
            },
            // Wind turning round with snow in it.
            ["snowstorm"] = c =>
            {
                c.Arc(8, 8, 6, 30, 190, c.Ramp.Light);
                c.Arc(8, 8, 6, 230, 350, c.Ramp.Shade);
                c.Arc(8, 8, 3, 200, 400, c.Ramp.Main);
                c.Snowflake(8, 8, 1);
                c.Dot(12, 12, White);
                c.Dot(4, 12, White);
                c.Dot(12, 5, White);
                c.Dot(5, 5, White);
            },
            // One great snowflake filling the tile.
            ["absolute_zero"] = c =>
            {
                c.Snowflake(8, 8, 6);
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    c.Line(8 + sx * 2, 2, 8, 4, c.Ramp.Light);
                    c.Line(8 + sx * 2, 14, 8, 12, c.Ramp.Light);
                    c.Line(2, 8 + sx * 2, 4, 8, c.Ramp.Light);
                    c.Line(14, 8 + sx * 2, 12, 8, c.Ramp.Light);
                }
                c.Disc(8, 8, 1, White);
            },
            ["glacier"] = c => c.Iceberg(8, 3),
            // Archer
            ["volley"] = c =>
            {
                c.Arrow(1, 8, 9, 2);
                c.Arrow(3, 11, 12, 5);
                c.Arrow(5, 14, 14, 8);
            },
            ["eagle_eye"] = c => c.Eye(8, 8),
            ["gale_step"] = c =>
            {
                c.Feather(9, 3);
                c.Line(1, 10, 5, 10, c.Ramp.Shade);
                c.Line(2, 13, 7, 13, c.Ramp.Shade);
            },
            ["power_shot"] = c =>
            {
                c.Arrow(2, 13, 13, 2, thick: true);
                c.Line(9, 2, 13, 6, c.Ramp.Light);
            },
            ["explosive_arrow"] = c =>
            {
                c.Arrow(2, 13, 9, 6);
                c.Burst(11, 5, 3);
            },
            ["arrow_rain"] = c =>
            {
                c.Arrow(3, 1, 3, 9);
                c.Arrow(8, 3, 8, 12);
                c.Arrow(13, 1, 13, 9);
                c.Arrow(5, 6, 5, 14);
                c.Arrow(11, 6, 11, 14);
            },
            // Berserker (Docs/ClassW1/berserker.md): dark blood and bare iron
            // A red sweep, iron at its edge, blood flying off it.
            ["blood_slash"] = c => c.Rows(1, 1, BloodRamp,
                ".........LLL..",
                ".......LLMMML.",
                ".....sLMMSSML.",
                "....sLMS...ML.",
                "...sLMS....M..",
                "..sLMS........",
                "..sLM.....r...",
                "..sLM.........",
                "..sLMS....r...",
                "...sLMS.......",
                "....sLMS..D...",
                ".....sLMM.....",
                "......ssLL....",
                "........LL...."),
            // A horned helm with its mouth wide open, the roar going out of it.
            ["berserk_cry"] = c => c.Rows(1, 2, BloodRamp,
                "s..........s..",
                "ss........ss..",
                ".st.ssss.ts...",
                ".ssssssssss...",
                "..sttsstts..L.",
                "..sDDssDDs...L",
                "..ssssssss.L.L",
                "..sMMMMMMs...L",
                "..sMkkkkMs.L.L",
                "..sMkkkkMs...L",
                "...MMMMMM...L.",
                "....SSSS......"),
            // The arc of a jump and the blade coming down at its end, the floor breaking.
            ["leap_strike"] = c => c.Rows(1, 1, BloodRamp,
                ".........yy...",
                ".....MML.DD...",
                "...MML...DD...",
                "..ML...yyyyyy.",
                ".ML.....tsw...",
                ".ML.....tsw...",
                "ML......tsw...",
                "ML......tsw...",
                "M.......tsw...",
                "M.....r..tw.r.",
                "M...r..r.tw..r",
                "SSSSSSDDkDDSSS",
                "...k..k.k.k..k"),
            // A drop of blood under two fangs.
            ["bloodthirst"] = c => c.Rows(1, 1, BloodRamp,
                "..w.......w...",
                "..ww.....ww...",
                "..ww..L..ww...",
                "...w..L..w....",
                ".....LML......",
                ".....LMM......",
                "....LMMMS.....",
                "...LwMMMMS....",
                "...LwMMMMS....",
                "...LMMMMMS....",
                "...MMMMMSS....",
                "....MMMSS.....",
                ".....SSS......"),
            // An axe in the middle of two red arcs going round.
            ["berserk_whirl"] = c => c.Rows(1, 1, BloodRamp,
                "....LLLLLL....",
                "..LL......L...",
                ".L....s.......",
                ".L...sss....M.",
                "L...tsssst..M.",
                "L...tssyst...M",
                "....tssyst...M",
                "M....ssys....M",
                "M.....y.....L.",
                ".M....y.....L.",
                ".M....y....L..",
                "..M...y.......",
                "...MMMMMMM...."),
            // A heart bound in iron bands.
            ["ignore_pain"] = c => c.Rows(1, 2, BloodRamp,
                "..LLL...LLL...",
                ".LMMML.LMMMM..",
                ".LMMMMMMMMMS..",
                "ssssssssssss..",
                "tttttttttttt..",
                ".MMMMMMMMMMS..",
                "..MMMMMMMMS...",
                "..sssssssss...",
                "...ttttttt....",
                "....MMMSS.....",
                ".....MSS......",
                "......S......."),
            // An axe head chopping down into the floor, pieces flying.
            ["crush"] = c => c.Rows(1, 2, BloodRamp,
                "....ssss......",
                "...ssssssyy...",
                "..sssssstyy...",
                "..ssssstyy....",
                "..wsssst.yy...",
                "...wsst...yy..",
                "....tt.....yy.",
                "....M.M.......",
                "..M..M...M....",
                "yyyyt.yyyyyyt.",
                "..t..M.t..t...",
                ".....t........"),
            // Two red eyes narrowed, and faster, faster.
            ["frenzy"] = c => c.Rows(1, 2, BloodRamp,
                "LL.........LL.",
                ".LLL.....LLL..",
                "..MMLL.LLMM...",
                "..MwMM.MMwM...",
                "...MMS.SMM....",
                "..............",
                "......LL......",
                ".....LMML.....",
                "....LM..ML....",
                "......LL......",
                ".....LMML.....",
                "....LM..ML...."),
            // Iron links running to a hook with blood on it.
            ["chain_pull"] = c => c.Rows(1, 1, BloodRamp,
                "..........sss.",
                ".........s...s",
                ".........s...s",
                "........tsss..",
                ".......tt.....",
                ".....sss......",
                "....s...s.....",
                "....s...s.....",
                "...tsss.......",
                "..tt..........",
                ".ss....r......",
                "s.....r.......",
                "s...sr........",
                ".sss.........."),
            // A shield split by a red crack and still held up, a line drawn on the floor.
            ["last_stand"] = c => c.Rows(1, 1, BloodRamp,
                "..sssssssss...",
                "..sttttMtts...",
                "..sttttMMts...",
                "..stttMMtts...",
                "..sttMMttts...",
                "..stttMMtts...",
                "...sttttMs....",
                "...stttMts....",
                "....sttts.....",
                ".....sts......",
                "......s.......",
                ".LL.......LL..",
                "...LLLLLLL...."),
            // A skull, blood under it.
            ["slaughter"] = c => c.Rows(1, 1, BloodRamp,
                "...wwwwww.....",
                "..wwwwwwww....",
                ".wwwwwwwwww...",
                ".wwkkwwkkww...",
                ".wwkMwwMkww...",
                ".wwwwkkwwww...",
                "..wwwwwwww....",
                "...wkwkwkw....",
                "...w.w.w.w....",
                "..............",
                ".M...M...M....",
                ".M.......S....",
                ".S............"),
            // The ultimate: a flame of blood with eyes in it.
            ["blood_frenzy"] = c => c.Rows(1, 1, BloodRamp,
                "......L.......",
                ".....LL...L...",
                "..L..LML..L...",
                "..L.LMML.LL...",
                ".LL.LMMLLML...",
                ".LMLMMMMMML...",
                ".LMMMSSMMMML..",
                "LMwwSSSSwwML..",
                "LMMkwSSwkMML..",
                "LMMSSSSSSMML..",
                ".LMMSDDSMML...",
                ".LMMMSSMMML...",
                "..LMMMMMML....",
                "...LLLLLL....."),
            // The ultimate: the floor torn open in a jagged line, red below.
            ["ground_rift"] = c => c.Rows(1, 1, BloodRamp,
                "tttt.....ttttt",
                "ttttt...tttttt",
                "tttttk.Lkttttt",
                "ttttk.LMkktttt",
                "tttk.LMM..kttt",
                "tttkkLMML.kttt",
                "ttttk.LMMLkttt",
                "tttttk.LMMkttt",
                "ttttk..LMM.ktt",
                "tttk..LMML.ktt",
                "tttk.LMMLkkttt",
                "ttttkLMLkktttt",
                "tttttkLkkttttt",
                "tttttk.ktttttt"),
            // Priest (Docs/ClassW1/priest.md): white and gold
            ["holy_bolt"] = c => c.Rows(1, 3, c.Ramp,
                "..........w...",
                ".........wLw..",
                "..y.......wLw.",
                "....yyyyyLLLLw",
                ".yyyyLLLLLwwww",
                "....yyyyyLLLLw",
                "..y.......wLw.",
                ".........wLw..",
                "..........w..."),
            ["heal"] = c =>
            {
                // The green cross of mending, in a soft halo of light.
                c.Arc(8, 8, 6, 200, 340, c.Ramp.Light);
                c.Arc(8, 8, 6, 20, 160, c.Ramp.Light);
                c.Cross(8, 8, Heal);
                c.Dot(8, 8, White);
                c.Dot(13, 3, White);
                c.Dot(3, 12, White);
            },
            ["blessing"] = c =>
            {
                // A hand of light is not readable at this size: an arrow up between two stars says "stronger".
                c.UpArrow(8, 2);
                foreach (var (x, y) in new[] { (3, 5), (13, 9) })
                {
                    c.Line(x - 1, y, x + 1, y, Gold);
                    c.Line(x, y - 1, x, y + 1, Gold);
                    c.Dot(x, y, White);
                }
                c.Line(4, 13, 12, 13, Gold);
            },
            ["holy_shield"] = c =>
            {
                c.Shield(8, 8);
                c.Line(8, 5, 8, 10, White);
                c.Line(6, 7, 10, 7, White);
                c.Dot(13, 3, Gold);
                c.Dot(2, 4, Gold);
            },
            ["purify"] = c =>
            {
                // A clear drop and what it washed away going up as sparks.
                c.Drop(7, 3);
                foreach (var (x, y) in new[] { (12, 4), (3, 6) })
                {
                    c.Line(x - 1, y, x + 1, y, c.Ramp.Light);
                    c.Line(x, y - 1, x, y + 1, c.Ramp.Light);
                    c.Dot(x, y, White);
                }
                c.Dot(12, 10, Gold);
                c.Line(4, 13, 11, 13, c.Ramp.Shade);
            },
            ["holy_spring"] = c => c.Rows(2, 2, c.Ramp,
                ".....w......",
                "....wLw.....",
                ".....w..y...",
                "..y....yLy..",
                ".yLy....y...",
                "..y.........",
                ".yyyyyyyyyy.",
                "yLLLwwLLLLLy",
                "yLwwLLLLwwLy",
                ".yLLLLLLLLy.",
                "..yyyyyyyy.."),
            ["holy_nova"] = c =>
            {
                c.Burst(8, 8, 6);
                c.Ring(8, 8, 4, Gold);
                c.Disc(8, 8, 2, c.Ramp.Light);
                c.Dot(8, 8, White);
                c.Dot(7, 7, White);
            },
            ["guardian_angel"] = c => c.Rows(1, 2, c.Ramp,
                ".....yyyy.....",
                "....y....y....",
                ".....yyyy.....",
                "L............L",
                "LL....ww....LL",
                "MLL..wLLw..LLM",
                "MMLL.wLLw.LLMM",
                ".MMLLLwwLLLMM.",
                "..MMLLLLLLMM..",
                "...SM.LL.MS...",
                ".....S..S....."),
            ["faith_aura"] = c =>
            {
                // A circle on the ground with the cross of the faith standing in it.
                c.Arc(8, 10, 6, 0, 360, Gold);
                c.Arc(8, 10, 4, 200, 340, c.Ramp.Shade);
                c.Line(8, 2, 8, 11, c.Ramp.Light);
                c.Line(5, 5, 11, 5, c.Ramp.Light);
                c.Dot(8, 5, White);
                c.Dot(8, 3, White);
            },
            ["light_chain"] = c =>
            {
                // Three links of light running up to a spark.
                c.Ring(3, 12, 2, Gold);
                c.Ring(7, 8, 2, c.Ramp.Light);
                c.Ring(11, 4, 2, Gold);
                c.Dot(5, 10, White);
                c.Dot(9, 6, White);
                c.Dot(13, 2, White);
                c.Dot(13, 6, c.Ramp.Light);
                c.Dot(9, 2, c.Ramp.Light);
            },
            ["great_heal"] = c =>
            {
                // The cross of mending grown large, a ring carrying it out, two small ones beside it.
                c.Ring(8, 8, 6, c.Ramp.Light);
                c.Cross(8, 8, Heal);
                c.Line(8, 5, 8, 11, White);
                c.Line(5, 8, 11, 8, White);
                c.Cross(2, 3, Heal, small: true);
                c.Cross(13, 12, Heal, small: true);
            },
            ["resurrection"] = c => c.Rows(2, 1, c.Ramp,
                "....yyyy....",
                "...y....y...",
                "....yyyy....",
                ".....ww.....",
                "L...wLLw...L",
                ".L..wLLw..L.",
                "..LwwLLwwL..",
                "....wLLw....",
                "....wLLw....",
                "...MwLLwM...",
                "..MM.ww.MM..",
                ".yyyyyyyyyy.",
                "..yyyyyyyy.."),
            ["heavens_grace"] = c => c.Rows(1, 1, c.Ramp,
                "...www..www...",
                "..wLLLwwLLLw..",
                ".wLLLLLLLLLLw.",
                "..wwLLLLLLww..",
                "....y.yy.y....",
                "...y..yy..y...",
                "...y..yy..y...",
                "..y...yy...y..",
                "..y...yy...y..",
                ".y....yy....y.",
                ".y...wyyw...y.",
                "....wLLLLw....",
                ".....wwww....."),
            // Ranger (Docs/ClassW1/ranger.md)
            ["hunters_mark"] = c =>
            {
                // A red sight in four pieces, closed on a point.
                var red = Rgba.Hex("#D8483A");
                c.Ring(8, 8, 5, red);
                foreach (var (x, y) in new[] { (8, 3), (8, 13), (3, 8), (13, 8) }) c.Dot(x, y, Outline);
                c.Line(8, 1, 8, 4, c.Ramp.Light);
                c.Line(8, 12, 8, 14, c.Ramp.Light);
                c.Line(1, 8, 4, 8, c.Ramp.Light);
                c.Line(12, 8, 14, 8, c.Ramp.Light);
                c.Disc(8, 8, 1, red);
                c.Dot(8, 8, White);
            },
            ["trap"] = c => c.Rows(2, 4, c.Ramp,
                ".s..s..s..s.",
                ".ss.ss.ss.ss",
                "tsssssssssst",
                "t..........t",
                "t....yy....t",
                ".t..yLLy..t.",
                "..tt.yy.tt..",
                "....tttt...."),
            ["piercing_arrow"] = c =>
            {
                // One arrow gone through two things standing in a row.
                c.Line(5, 3, 5, 6, c.Ramp.Shade);
                c.Line(5, 10, 5, 13, c.Ramp.Shade);
                c.Line(10, 3, 10, 6, c.Ramp.Shade);
                c.Line(10, 10, 10, 13, c.Ramp.Shade);
                c.Arrow(1, 8, 14, 8, thick: true);
                c.Dot(5, 7, White);
                c.Dot(10, 7, White);
            },
            ["hunting_hawk"] = c => c.Rows(2, 3, HawkRamp,
                "..SM........",
                ".SMML.......",
                ".SMMML......",
                "..MMMLL.LL..",
                "S.SMMMMLLwky",
                ".SMMMMMMLLL.",
                "..SSMMLLL...",
                "....SSM.....",
                ".....y.y...."),
            ["sniper_stance"] = c =>
            {
                // A sight with its lines right across, and a steady point.
                c.Ring(8, 8, 4, c.Ramp.Main);
                c.Line(8, 1, 8, 14, c.Ramp.Shade);
                c.Line(1, 8, 14, 8, c.Ramp.Shade);
                c.Ring(8, 8, 4, c.Ramp.Light);
                c.Disc(8, 8, 1, White);
            },
            ["arrow_storm"] = c =>
            {
                // Arrows driven down on the wind.
                c.Line(1, 3, 5, 1, c.Ramp.Shade);
                c.Line(9, 1, 13, 2, c.Ramp.Shade);
                c.Line(1, 9, 3, 13, c.Ramp.Shade);
                c.Arrow(2, 3, 7, 10);
                c.Arrow(6, 1, 11, 8);
                c.Arrow(9, 6, 14, 13);
                c.Arrow(4, 8, 8, 14);
            },
            ["sky_piercer"] = c =>
            {
                // One arrow straight up through a ring of sky, in light.
                c.Ring(8, 9, 5, c.Ramp.Shade);
                c.Line(7, 14, 7, 5, White);
                c.Line(9, 14, 9, 5, White);
                c.Arrow(8, 14, 8, 1, thick: true);
                c.Line(4, 4, 2, 2, c.Ramp.Light);
                c.Line(12, 4, 14, 2, c.Ramp.Light);
                c.Dot(8, 1, White);
            },
            // Summoner
            ["spirits"] = c =>
            {
                c.Wisp(5, 6);
                c.Wisp(11, 10);
            },
            ["spirit_pact"] = c =>
            {
                c.Ring(6, 8, 3, c.Ramp.Main);
                c.Ring(10, 8, 3, c.Ramp.Light);
                c.UpArrow(13, 3, small: true);
            },
            ["life_spring"] = c =>
            {
                c.Drop(8, 2);
                c.Cross(8, 11, Heal, small: true);
            },
            ["spirit_horde"] = c =>
            {
                // A host: one large spirit leading, smaller ones crowding behind it.
                c.Wisp(3, 4, small: true);
                c.Wisp(12, 4, small: true);
                c.Wisp(3, 10, small: true);
                c.Wisp(12, 10, small: true);
                c.Wisp(8, 7);
            },
            ["spirit_blast"] = c =>
            {
                c.Burst(8, 8, 6);
                c.Wisp(8, 8, small: true);
            },
            ["guardian"] = c =>
            {
                c.Wisp(8, 9, big: true);
                c.Crown(8, 2);
            },
            // A wolf's head side on, jaws open in a howl, in the beasts' brown, the phantoms' violet; and the heat of 야성.
            ["beast_call"] = c => c.Rows(2, 2, BeastRamp,
                "......L..L..",
                ".....LMLLM..",
                "....LMMMMM..",
                "...LMMkMMMLL",
                "..LMMMMMMMMk",
                "..MMMMMSwSw.",
                ".LMMMMS.....",
                ".MMMMMSwSw..",
                ".MMMMMMMMS..",
                "..SMMMSSS...",
                "...SSS......"),
            // The horned phantom, in the phantoms' violet, with the tear it comes through over it.
            ["phantom_call"] = c =>
            {
                c.Rows(3, 4, PhantomRamp,
                    "L........L",
                    ".L.LLLL.L.",
                    "..LMMMMML.",
                    ".LMkMMkMS.",
                    ".MMkMMkMS.",
                    ".MMMMMMMS.",
                    "..SMMMMS..",
                    "...SMMS..",
                    "....SS....");
                c.Line(6, 2, 9, 2, White);
                c.Dot(5, 2, c.Ramp.Light);
                c.Dot(10, 2, c.Ramp.Light);
            },
            // Two changing places: a spirit and the caster, an arrow over and an arrow under.
            ["swap"] = c => c.Rows(1, 1, c.Ramp,
                "..............",
                "....LLLLL.L...",
                "...L.....LL...",
                "........LLL...",
                ".MM...........",
                "MMMM.......ww.",
                "MkMk.......ww.",
                "MMMM......wwww",
                ".M.M.......ww.",
                "..........w..w",
                "...LLL........",
                "...LL.....L...",
                "...L.LLLLL....",
                ".............."),
            // Three claws raked across, hot.
            ["wild"] = c =>
            {
                for (int i = 0; i < 3; i++)
                {
                    c.Line(6 + i * 4, 2, 2 + i * 4, 12, WildRamp.Main);
                    c.Line(5 + i * 4, 2, 2 + i * 4, 10, WildRamp.Light);
                    c.Dot(2 + i * 4, 13, WildRamp.Shade);
                }
                c.Dot(13, 3, White);
                c.Dot(3, 3, White);
            },
            // A lord's banner and the mark it points the summons at.
            ["command"] = c => c.Rows(1, 1, c.Ramp,
                "..............",
                ".sy...........",
                ".syyy.........",
                ".syyyyy.......",
                ".syyy....LLL..",
                ".sy.....L...L.",
                ".s.....L..r..L",
                ".s.....L.rrr.L",
                ".s.....L..r..L",
                ".s......L...L.",
                ".s...M...LLL..",
                ".s..MMM.......",
                ".s...M........",
                ".............."),
            // The phantom king: the crown, the horns, gold eyes, the mantle.
            ["phantom_king"] = c => c.Rows(1, 2, PhantomRamp,
                "...y..yy..y...",
                "L..yyryyryy..L",
                ".L.yyyyyyyy.L.",
                "..LLMMMMMMLL..",
                "..LMMMMMMMMS..",
                "..MMkyMMkyMS..",
                "..MMMMMMMMMS..",
                ".DDSMMMMMMSDD.",
                "DDDDSMMMMSDDDD",
                ".DD..SMMS..DD.",
                "......SS......"),
            // A host of spirits in three ranks: two small and dim at the back, two behind the leader's shoulders,
            // the leader large and bright in front.
            ["spirit_legion"] = c => c.Rows(1, 1, c.Ramp,
                "..SS..SS......",
                ".SSSSSSSS.....",
                ".SkSSSkSS.....",
                ".S.S.S.S.MMM..",
                "...MMM..MMMMM.",
                "..MMMMM.MkMkM.",
                "..MkMkM.MMMMM.",
                "..MMMMM.M.M.M.",
                "..M.MLLLLL....",
                "....LLwLLLL...",
                "....LkLLkLL...",
                "....LLLLLLL...",
                "....LLLLLLL...",
                "....L.LL.LL..."),
            // Storm caller
            ["chain_lightning"] = c =>
            {
                c.Bolt(4, 1, 9, 14);
                c.Line(9, 8, 13, 6, c.Ramp.Light);
                c.Dot(14, 5, c.Ramp.Light);
            },
            ["static_charge"] = c =>
            {
                c.Ring(8, 8, 6, c.Ramp.Shade);
                c.Bolt(5, 3, 9, 13, small: true);
                c.Dot(3, 3, c.Ramp.Light);
                c.Dot(13, 3, c.Ramp.Light);
                c.Dot(3, 13, c.Ramp.Light);
                c.Dot(13, 13, c.Ramp.Light);
            },
            ["lightning_leap"] = c =>
            {
                c.Chevrons(2, 8);
                c.Bolt(9, 2, 12, 14, small: true);
            },
            ["overload"] = c =>
            {
                c.Ring(8, 8, 7, c.Ramp.Shade);
                c.Burst(8, 8, 5);
            },
            ["ball_lightning"] = c =>
            {
                c.Disc(8, 8, 4, c.Ramp.Main);
                c.Disc(7, 7, 2, c.Ramp.Light);
                c.Dot(7, 7, White);
                c.Line(13, 3, 11, 5, c.Ramp.Light);
                c.Line(3, 3, 5, 5, c.Ramp.Light);
                c.Line(2, 13, 4, 11, c.Ramp.Light);
                c.Line(14, 12, 12, 11, c.Ramp.Light);
            },
            ["current_chain"] = c =>
            {
                c.Ring(4, 8, 2, c.Ramp.Main);
                c.Ring(8, 8, 2, c.Ramp.Light);
                c.Ring(12, 8, 2, c.Ramp.Main);
                c.Line(2, 12, 6, 14, c.Ramp.Shade);
                c.Line(10, 14, 14, 12, c.Ramp.Shade);
                c.Dot(8, 3, White);
            },
            ["lightning_rod"] = c =>
            {
                c.Line(8, 4, 8, 14, SteelDark);
                c.Line(9, 5, 9, 13, Steel);
                c.Line(6, 14, 10, 14, SteelDark);
                c.Dot(8, 3, White);
                c.Arc(8, 4, 3, 0, 180, c.Ramp.Light);
                c.Arc(8, 4, 5, 20, 160, c.Ramp.Shade);
            },
            ["static_field"] = c =>
            {
                c.Ring(8, 8, 6, c.Ramp.Main);
                c.Ring(8, 8, 3, c.Ramp.Shade);
                c.Dot(8, 8, White);
                c.Dot(5, 4, c.Ramp.Light);
                c.Dot(11, 6, c.Ramp.Light);
                c.Dot(4, 10, c.Ramp.Light);
                c.Dot(11, 11, c.Ramp.Light);
            },
            ["thunderfall"] = c =>
            {
                c.Cloud(8, 4);
                c.Bolt(6, 6, 9, 13, small: true);
                c.Line(3, 14, 13, 14, c.Ramp.Shade);
                c.Dot(5, 13, c.Ramp.Light);
                c.Dot(12, 13, c.Ramp.Light);
            },
            ["thunder_god"] = c =>
            {
                c.Ring(8, 9, 6, c.Ramp.Shade);
                c.Bolt(5, 4, 9, 14);
                c.Crown(8, 1);
            },
            ["thunder_storm"] = c =>
            {
                c.Cloud(5, 4);
                c.Cloud(11, 6);
                c.Line(4, 8, 3, 13, c.Ramp.Light);
                c.Line(10, 10, 9, 14, c.Ramp.Light);
                c.Line(14, 10, 13, 13, c.Ramp.Main);
                c.Dot(3, 14, White);
            },
            ["frost_ring"] = c =>
            {
                c.Ring(8, 8, 6, c.Ramp.Main);
                c.Snowflake(8, 8, 3);
            },
            ["ice_lance"] = c =>
            {
                c.Line(2, 13, 11, 4, c.Ramp.Main);
                c.Line(3, 13, 12, 4, c.Ramp.Shade);
                c.Line(11, 2, 14, 2, c.Ramp.Light);
                c.Line(14, 2, 14, 5, c.Ramp.Light);
                c.Line(11, 4, 13, 2, White);
            },
            ["storm_mantle"] = c =>
            {
                c.Cloud(8, 5);
                c.Bolt(7, 7, 9, 14, small: true);
                c.Snowflake(13, 12, 1);
            },
            ["thunderclap"] = c =>
            {
                c.Bolt(6, 1, 9, 10, small: true);
                c.Line(2, 13, 14, 13, c.Ramp.Shade);
                c.Line(3, 11, 1, 9, c.Ramp.Light);
                c.Line(13, 11, 15, 9, c.Ramp.Light);
            },
            ["blizzard"] = c =>
            {
                c.Snowflake(5, 5, 2);
                c.Snowflake(11, 9, 2);
                c.Snowflake(5, 12, 1);
                c.Line(9, 2, 14, 2, c.Ramp.Shade);
                c.Line(1, 9, 6, 9, c.Ramp.Shade);
            },
        };

        // ---- The life skills (Docs/LifeSkills.md, drawn 2026-12-03) ----

        // Each life skill's own colour, far from the other eight's: its icon's tile and its five passives' tiles.
        public static Rgba LifeColor(LifeSkill skill) => skill switch
        {
            LifeSkill.Smithing => Rgba.Hex("#E8782C"),
            LifeSkill.Farming => Rgba.Hex("#78C84C"),
            LifeSkill.Fishing => Rgba.Hex("#4A9CE8"),
            LifeSkill.Cooking => Rgba.Hex("#D8484C"),
            LifeSkill.Machinery => Rgba.Hex("#9AA8B8"),
            LifeSkill.Alchemy => Rgba.Hex("#A868E0"),
            LifeSkill.Mining => Rgba.Hex("#4CBCA8"),
            LifeSkill.Exploring => Rgba.Hex("#E8C84C"),
            _ => Rgba.Hex("#E87CB0"),
        };

        // A life skill's icon or one of its passives' (id: life_skills.csv or life_passives.csv), on the skill's tile.
        // One without a picture yet (a new row in the sheet) gets a plain disc.
        public static PixelImage Life(LifeSkill skill, string id)
        {
            var ramp = Ramp.Of(LifeColor(skill));
            var image = Tile(ramp);
            var c = new Canvas(image, ramp);
            if (LifePictures.TryGetValue(id, out var rows)) c.Rows(1, 1, ramp, rows);
            else c.Disc(8, 8, 4, ramp.Main);
            return image;
        }

        // Whether the life skill or passive has a picture of its own (ArtPreview checks the sheet's all do).
        public static bool HasLifePicture(string id) => LifePictures.ContainsKey(id);

        static readonly Dictionary<string, string[]> LifePictures = new Dictionary<string, string[]>
        {
            // Smithing: forge orange
            ["smithing"] = new[]
            {
                "..............",
                "..sss.........",
                ".sssss.....y..",
                ".ssstnn..L....",
                "..st..nn...L..",
                ".......nn.....",
                ".tsssssssssss.",
                "..tsssssssss..",
                "....tssss.....",
                ".....tss......",
                "....tssss.....",
                "..tssssssss...",
                "..............",
            },
            ["hone"] = new[]
            {
                "..............",
                "...LLLL.......",
                "..LLwMMM...w..",
                ".LLwMMMMS..w..",
                ".LLMMMMMS..w..",
                ".LMMMMMSS..w..",
                ".LMMMMMSSwwwww",
                "..MMMMSS..www.",
                "..MMMSSS...w..",
                "...MMSS.......",
                "....MS........",
                "....S.........",
                "..............",
            },
            ["salvage"] = new[]
            {
                "..............",
                ".........s....",
                "........sws...",
                ".......sws....",
                "......sws..L..",
                "......ss..LwM.",
                "...........M..",
                "....ss........",
                "...sws...L....",
                ".nsws...LwM...",
                ".yn......M....",
                "y.n...........",
                "..............",
            },
            ["deft_hands"] = new[]
            {
                "..............",
                "..........y...",
                "..ssss...yyy..",
                ".sssssst..y...",
                ".sssssst......",
                "..sttt.....y..",
                "....nn........",
                ".....nn...L...",
                "......nn.LwL..",
                ".......nn.L...",
                "........nn....",
                ".........nn...",
                "..............",
            },
            ["craftsmanship"] = new[]
            {
                "..............",
                "..............",
                "...LLLLLLL....",
                "..LwwLLLLMM...",
                "..LLLLLLMMM...",
                "..MMMMMMMMS...",
                "...t.....t....",
                "....t...t.....",
                ".....t.t......",
                "......k.......",
                ".....t.t......",
                "....t...t.....",
                "...t.....t....",
            },
            ["master_smith"] = new[]
            {
                "..............",
                "..y...yy...y..",
                "..yy.yyyy.yy..",
                "..yyyyyyyyyy..",
                "..yryywwyyry..",
                "..yyyyyyyyyy..",
                "..............",
                ".tsssssssssss.",
                "..tssssssssss.",
                "....tssss.....",
                ".....tss......",
                "...tssssss....",
                "..............",
            },
            // Farming: field green
            ["farming"] = new[]
            {
                "..............",
                "..............",
                "..LL......LL..",
                ".LLMM....LLMM.",
                ".LMMMM..LMMMM.",
                "..MMMMS.MMMS..",
                "...SSMMMMSS...",
                "......MM......",
                "......MM......",
                "......MM......",
                ".nnnnnMMnnnnn.",
                "nnnknnnnnknnnn",
                ".nnnnnnnnnnnn.",
            },
            ["bumper_crop"] = new[]
            {
                "..............",
                ".......y......",
                "......yyy.....",
                ".....yyyyy....",
                "......yyy.....",
                ".....yyyyy....",
                "......yyy.....",
                ".....yyyyy....",
                "......yMy.....",
                ".......M..L...",
                ".......M.LM...",
                ".......MLM....",
                ".......MM.....",
            },
            ["good_price"] = new[]
            {
                "..............",
                "..gg.g........",
                "...ggg........",
                "..ooog........",
                ".ooooo...yyy..",
                ".oooooo.yyyyy.",
                "..ooooo.yywyy.",
                "...oooo.yywyy.",
                "....ooo.yyyyy.",
                ".....oo..yyy..",
                "......o.......",
                "..............",
                "..............",
            },
            ["seed_saver"] = new[]
            {
                "..............",
                ".....n..n.....",
                "......nn......",
                ".....nyyn.....",
                "....nnnnnn....",
                "...nnnnnnnn...",
                "...nnnLLnnn...",
                "...nnLLMLnn...",
                "...nnnLMnnn...",
                "...nnnnnnnn.L.",
                "....nnnnnn.LM.",
                "..L........M..",
                ".LM...........",
            },
            ["big_harvest"] = new[]
            {
                "..............",
                "....r..o......",
                "...rrrooo.L...",
                "..rrrroooLLM..",
                "..rrrrooLLMM..",
                ".nnnnnnnnnnnn.",
                ".nynynynynynn.",
                "..nnnnnnnnnn..",
                "..nynynynynn..",
                "..nnnnnnnnnn..",
                "...nynynynn...",
                "...nnnnnnnn...",
                "..............",
            },
            ["earth_hands"] = new[]
            {
                "..............",
                "......w.......",
                "...LL.L.LL....",
                "..LLMMLMMLL...",
                "...MMMLMMM....",
                ".....MLM......",
                "......L.......",
                ".b....L.....b.",
                ".bb.nnnnnn.bb.",
                ".bbbnnnnnnbbb.",
                "..bbbbbbbbbb..",
                "...bbbbbbbb...",
                "..............",
            },
            // Fishing: water blue
            ["fishing"] = new[]
            {
                "..............",
                "..........nn..",
                "........nn..w.",
                "......nn....w.",
                "....nn......w.",
                "..nn........w.",
                ".n..........w.",
                "............w.",
                "..LLL..L..s.s.",
                ".LMkMMLL..sss.",
                ".LMMMMML......",
                "..SSS..S......",
                "..............",
            },
            ["patient_hands"] = new[]
            {
                "..............",
                "....wwwwww....",
                "...wLLLLLLw...",
                "..wLLLkLLLLw..",
                "..wLLLkLLLLw..",
                "..wLLLkLLLLw..",
                "..wLLLkkkLLw..",
                "..wLLLLLLLLw..",
                "..wLLLLLLLLw..",
                "...wLLLLLLw...",
                "....wwwwww....",
                "..............",
                "..............",
            },
            ["treasure_hunter"] = new[]
            {
                "..............",
                ".......w......",
                ".......w......",
                ".....s.w......",
                ".....sss......",
                "..nnnnnnnnnn..",
                ".nyyyyyyyyyyn.",
                ".nnnnnyynnnnn.",
                ".nnnnnyynnnnn.",
                ".nyyyyyyyyyyn.",
                ".nnnnnnnnnnnn.",
                ".nnnnnnnnnnnn.",
                "..............",
            },
            ["bait_master"] = new[]
            {
                "..............",
                "..........w...",
                "..........w...",
                "..........s...",
                "...r......s...",
                "...rr.....s...",
                "....rs....s...",
                "...rrs....s...",
                "...r.ss..ss...",
                "...rr.ssss....",
                "....r.........",
                "..............",
                "..............",
            },
            ["big_fish"] = new[]
            {
                "..............",
                "..............",
                ".....LLLL.....",
                "...LLLLLLLL..M",
                "..LLwLLLLLLMMM",
                ".LLwkLLLMMMMM.",
                ".LLLLLLMMMMMM.",
                ".MMMMMMMMMSMMM",
                "..MMMMMMSS...M",
                "...SSSSSS.....",
                ".....SS.......",
                "..............",
                "..............",
            },
            ["sea_eye"] = new[]
            {
                "..............",
                "..............",
                "....wwwwww....",
                "..wwLLLLLLww..",
                ".wwLLMkkMLLww.",
                "wwLLMkwkkMLLww",
                ".wwLLMkkMLLww.",
                "..wwLLLLLLww..",
                "....wwwwww....",
                "..............",
                ".L..LL..LL..L.",
                "L.LL..LL..LL.L",
                "..............",
            },
            // Cooking: kitchen red
            ["cooking"] = new[]
            {
                "..............",
                "....w...w.....",
                ".....w...w....",
                "....w...w.....",
                "..............",
                ".ssssssssssss.",
                "..tsssssssst..",
                "s.tsssssssst.s",
                "s.tsssssssst.s",
                "..tsssssssst..",
                "..tsssssssst..",
                "...tttttttt...",
                "..............",
            },
            ["generous_cook"] = new[]
            {
                "..............",
                "..........y...",
                "....LLL..yyy..",
                "...LLLLL..y...",
                "..LLMLLML.....",
                ".wwwwwwwwwww..",
                ".wsssssssssw..",
                "..wssssssst...",
                "..wssssssst...",
                "...wsssstt....",
                "....ttttt.....",
                "..............",
                "..............",
            },
            ["dish_merchant"] = new[]
            {
                "..............",
                "......ss......",
                "....ssssss....",
                "...swwssssss..",
                "..swssssssss..",
                "..ssssssssst..",
                ".tttttttttttt.",
                "..............",
                ".....yyy......",
                "....yywyy.....",
                "....ywyyy.....",
                "....yyyyy.....",
                ".....yyy......",
            },
            ["lasting_meal"] = new[]
            {
                "..............",
                ".....LLLL.....",
                "...LLLLLLL....",
                "..LLwLLMMMM...",
                "..LwLLMMMMM...",
                "..LLLMMMMMS...",
                "..LMMMMMMSS...",
                "...MMMMSSS....",
                "....SSSSbb....",
                ".........bb...",
                "..........bbb.",
                "..........b.b.",
                "..............",
            },
            ["feast"] = new[]
            {
                "..............",
                "......o.......",
                "......y.......",
                "....wwwwww....",
                "....LLLLLL....",
                "....MMMMMM....",
                "..wwwwwwwwww..",
                "..LLLLLLLLLL..",
                "..MMwMMwMMwM..",
                "..MMMMMMMMMM..",
                ".ssssssssssss.",
                "..tttttttttt..",
                "..............",
            },
            ["delicacy"] = new[]
            {
                "..............",
                "......y.......",
                "......y.......",
                ".....yyy......",
                ".yyyyywyyyyy..",
                "..yyywwwyyy...",
                "...yyyyyyy....",
                "...yyy.yyy....",
                "..yy.....yy...",
                "..............",
                ".ssssssssssss.",
                "..tttttttttt..",
                "..............",
            },
            // Machinery: steel blue-grey
            ["machinery"] = new[]
            {
                "..............",
                ".....LLLL.....",
                "..L..LLLL..L..",
                ".LLLLLLLLLLLL.",
                "..LLLMMMMLLL..",
                ".LLLMM..MMLLL.",
                ".LLLM....MLLL.",
                ".LLLMM..MMLLL.",
                "..LLLMMMMLLL..",
                ".LLLLLLLLLLLL.",
                "..L..LLLL..L..",
                ".....LLLL.....",
                "..............",
            },
            ["spare_parts"] = new[]
            {
                "..............",
                "..sssss.......",
                "..sssss.......",
                "...ttt........",
                "...sss...LLL..",
                "...ttt..LL.LL.",
                "...sss..L...L.",
                "...ttt..LL.LL.",
                "...sss...LLL..",
                "...ttt........",
                "...sss........",
                "....s.........",
                "..............",
            },
            ["turret_care"] = new[]
            {
                "..............",
                "..............",
                "....MMMM......",
                "...MLLLLMsssss",
                "...MLLLLMsssss",
                "...MMMMMM.....",
                "....tttt......",
                "....tttt...y..",
                "...tttttt.yyy.",
                "..tttttttt.y..",
                "..tttttttt....",
                "..............",
                "..............",
            },
            ["ample_assembly"] = new[]
            {
                "..............",
                "..............",
                "..nnnn..nnnn..",
                "..nyyn..nyyn..",
                "..nnnn..nnnn..",
                "..nnnn..nnnn..",
                ".tttttttttttt.",
                "tsktsktsktskts",
                ".tttttttttttt.",
                "..t........t..",
                "..t........t..",
                "..............",
                "..............",
            },
            ["base_turrets"] = new[]
            {
                "..............",
                "...y......y...",
                "..yoy....yoy..",
                "...s......s...",
                "...s......s...",
                "...s......s...",
                "..MLLLLLLLLM..",
                "..MLLwwLLLLM..",
                "..MLLLLLLLLM..",
                "..MMMMMMMMMM..",
                "...tttttttt...",
                "..tttttttttt..",
                "..............",
            },
            ["machine_master"] = new[]
            {
                "..............",
                "......y.......",
                "......s.......",
                "..ssssssssss..",
                "..sLLLLLLLLs..",
                "..sLkkLLkkLs..",
                "..sLkwLLkwLs..",
                "t.sLLLLLLLLs.t",
                "t.sLLkkkkLLs.t",
                "..sLLLLLLLLs..",
                "..ssssssssss..",
                "....tt..tt....",
                "..............",
            },
            // Alchemy: potion violet
            ["alchemy"] = new[]
            {
                "..............",
                ".....wwww.....",
                "......ww......",
                "......ww......",
                "......ww......",
                ".....w..w.....",
                "....w....w....",
                "...wLLLLLLw...",
                "..wLLwLLLLLw..",
                "..wLwLLMMMMw..",
                "..wLLMMMMMMw..",
                "...wwwwwwww...",
                "..............",
            },
            ["ample_brew"] = new[]
            {
                "..............",
                "..nn......nn..",
                "..ww......ww..",
                "..ww......ww..",
                ".w..w....w..w.",
                ".wLLw....wLLw.",
                ".wLMw....wLMw.",
                ".wMMw.nn.wMMw.",
                "..ww..ww..ww..",
                ".....w..w.....",
                ".....wLLw.....",
                ".....wMMw.....",
                "......ww......",
            },
            ["quick_draught"] = new[]
            {
                "..............",
                "....wwwww..w..",
                "..ww.....www..",
                ".w.....wwwww..",
                ".w...nn.......",
                "w....ww......w",
                "w...wLLw.....w",
                "w..wLLMMw....w",
                "w..wLMMMw...w.",
                ".w..wwww....w.",
                "..w.......ww..",
                "...wwwwwww....",
                "..............",
            },
            ["strong_potion"] = new[]
            {
                "..............",
                ".....nnnn.....",
                ".....wwww.....",
                "......ww......",
                "....wwwwww....",
                "...wLLLLLLw...",
                "...wLLwwLLw...",
                "...wLwwwwLw...",
                "...wLLwwLLw...",
                "...wMMMMMMw...",
                "...wMMMMMMw...",
                "....wwwwww....",
                "..............",
            },
            ["big_cauldron"] = new[]
            {
                "..............",
                "....L....L....",
                "..L...LL......",
                ".....LLLL..L..",
                ".kkkkkkkkkkkk.",
                ".tLLLMLLLMLLt.",
                "tttttttttttttt",
                ".tttttttttttt.",
                ".ttsttttttttt.",
                "..tsttttttttt.",
                "..tttttttttt..",
                "..tt......tt..",
                "..............",
            },
            ["elixir"] = new[]
            {
                "..............",
                "..w...yy......",
                ".www..yy...w..",
                "..w..yyyy.....",
                "......yy......",
                ".....y..y.....",
                "....yLLLLy....",
                "...yLLwLLLy...",
                "...yLwwwLMy...",
                "...yLLwLMMy...",
                "....yMMMMy....",
                ".w...yyyy...w.",
                "..............",
            },
            // Mining: mineral teal
            ["mining"] = new[]
            {
                "..............",
                "...sssssss....",
                "..ss.....sss..",
                ".s.......nnss.",
                "........nn..s.",
                ".......nn...s.",
                "......nn......",
                ".....nn.......",
                "....nn........",
                "...nn.........",
                "..nn..........",
                ".nn...........",
                "..............",
            },
            ["quick_pick"] = new[]
            {
                "..............",
                "..............",
                "..sssss.......",
                ".ss...nss..y..",
                ".s...nn.s.yy..",
                "....nn...yy...",
                "...nn...yyyyy.",
                "..nn......yy..",
                ".nn......yy...",
                ".n.......y....",
                "..............",
                "..............",
                "..............",
            },
            ["miner"] = new[]
            {
                "..............",
                "..w...ww...w..",
                "...w.wwww.w...",
                ".....wwww.....",
                "....yywwyy....",
                "...yyyyyyyy...",
                "..yywyyyyyyy..",
                "..ywyyyyyyyy..",
                "..yyyyyyyyyy..",
                ".oooooooooooo.",
                ".oooooooooooo.",
                "..............",
                "..............",
            },
            ["gem_eye"] = new[]
            {
                "..............",
                "..w...........",
                ".www..........",
                "..woooooooo...",
                "..rrwwrrrrrr..",
                ".rrwrrrrrrrrr.",
                "..rrrrrrrrrr..",
                "...rrrrrrrr...",
                "....rrrrrr....",
                ".....rrrr..w..",
                "......rr..www.",
                "...........w..",
                "..............",
            },
            ["rich_vein"] = new[]
            {
                "..............",
                "..............",
                "....sssss.....",
                "...stttttss...",
                "..sttyytttts..",
                ".stttyyttyttk.",
                ".sttttttyyytk.",
                ".styyttttyttk.",
                ".styyyttttttk.",
                ".kttytttyyttk.",
                "..kkkkkkkkkk..",
                "..............",
                "..............",
            },
            ["mountain_mover"] = new[]
            {
                "..............",
                "......ww......",
                ".....wwwk.....",
                "....wwLLkM....",
                "....LLLk.MM...",
                "...LLLLk.MMM..",
                "..LLLLk..MMMM.",
                "..LLLLLk.MMMM.",
                ".LLLLLLk..MMMM",
                ".LLLLLk...MMMM",
                "LLLLLLLk.MMMMM",
                "..t..t....t...",
                "..............",
            },
            // Exploring: map yellow
            ["exploring"] = new[]
            {
                "..............",
                "....nnnnnn....",
                "...nLLLLLLn...",
                "..nLLLLLLrLn..",
                ".nLLLLLLrrLLn.",
                ".nLLLLLrrLLLn.",
                ".nLLLLkkLLLLn.",
                ".nLLLttLLLLLn.",
                ".nLLttLLLLLLn.",
                "..nLtLLLLLLn..",
                "...nLLLLLLn...",
                "....nnnnnn....",
                "..............",
            },
            ["quick_recall"] = new[]
            {
                "..............",
                "......LL......",
                ".....LLLL.....",
                "....LLLLLL....",
                "...LLLLLLLL...",
                "..LLLLLLLLLL..",
                "...MMMMMMMM...",
                "...MMMkkMMM...",
                "...MMMkkMMM...",
                "...MMMkkMMM...",
                "..w...........",
                ".wwwwwwwwwww..",
                "..w...........",
            },
            ["treasure_sense"] = new[]
            {
                "..............",
                "...w...w...w..",
                "....w..w..w...",
                "..............",
                "..nnnnnnnnnn..",
                ".nyyyyyyyyyyn.",
                ".nwwwwwwwwwwn.",
                ".nnnnnnnnnnnn.",
                ".nnnnnyynnnnn.",
                ".nyyyyyyyyyyn.",
                ".nnnnnnnnnnnn.",
                "..............",
                "..............",
            },
            ["wind_step"] = new[]
            {
                "..............",
                "..............",
                "......nnnn....",
                "......nnnn....",
                ".ww...nnnn....",
                "......nnnn....",
                "www...nnnnn...",
                "......nnnnnnn.",
                ".ww...nnnnnnnn",
                "......nnnnnnnn",
                "......kkkkkkkk",
                "..............",
                "..............",
            },
            ["long_road"] = new[]
            {
                "..............",
                "......n.......",
                ".nnnnnnnnnn...",
                ".nLLLLLLLLnn..",
                ".nnnnnnnnnn...",
                "......n.......",
                "...nnnnnnnnnn.",
                "..nnLLLLLLLLn.",
                "...nnnnnnnnnn.",
                "......n.......",
                "......n.......",
                "....ggnggg....",
                "..............",
            },
            ["treasure_seeker"] = new[]
            {
                "..............",
                "......w.......",
                "......w.......",
                "..w..wLw..w...",
                ".....wLw......",
                "....wLLLw.....",
                "wwwwLLwLLwwww.",
                "....wLLLw.....",
                ".....wLw......",
                "..w..wLw..w...",
                "......w.......",
                "......w.......",
                "..............",
            },
            // Puppetry: doll pink
            ["puppetry"] = new[]
            {
                "..............",
                ".nnnnnnnnnnnn.",
                "..w...nn...w..",
                "..w...w....w..",
                "..w..LLLL..w..",
                "..w.LkLLkL.w..",
                "..w.LLLLLL.w..",
                "..w..LrrL..w..",
                "..LL.MMMM.LL..",
                "...MMMMMMMM...",
                ".....MMMM.....",
                ".....M..M.....",
                "....LL..LL....",
            },
            ["nimble_strings"] = new[]
            {
                "..............",
                "...........ss.",
                "..........s.s.",
                ".........sss..",
                "..LLL...ss....",
                ".L...L.ss.....",
                ".L....Ls......",
                "..L..sLL......",
                "....ss..L.....",
                "...ss....L....",
                "..ss.....L....",
                ".s......L.....",
                "..............",
            },
            ["pet_care"] = new[]
            {
                "..............",
                "....LL..LL....",
                "....LL..LL....",
                ".LL........LL.",
                ".LL..LLLL..LL.",
                "....LLLLLL....",
                "...LLLLLLLL...",
                "...LLLLLLLL...",
                "....LL..LL....",
                ".........rr.rr",
                ".........rrrrr",
                "..........rrr.",
                "...........r..",
            },
            ["sturdy_doll"] = new[]
            {
                "..............",
                "..ssssssssss..",
                "..sLLLLLLLLs..",
                "..sLkLLLLkLs..",
                "..sLLLLLLLLs..",
                "..sLLkkkkLLs..",
                "..sLLLLLLLLs..",
                "...sLLLLLLs...",
                "...sLLLLLLs...",
                "....sLLLLs....",
                ".....sLLs.....",
                "......ss......",
                "..............",
            },
            ["giant_doll"] = new[]
            {
                "..............",
                "...LLLLLLL....",
                "..LLLLLLLLL...",
                "..LkkLLLkkL...",
                "..LkkLLLkkL.w.",
                "..LLLLLLLLLwww",
                "..LLrrrrrLL.w.",
                "...LLLLLLL..w.",
                "..MMMMMMMMM...",
                ".MMMMMMMMMMM..",
                ".MMwMMMMMwMM..",
                ".MMMMMMMMMMM..",
                "..MMM...MMM...",
            },
            ["doll_legion"] = new[]
            {
                "..............",
                "....LLLLLL....",
                "....LkLLkL....",
                "....LLLLLL....",
                ".LLL.MMMM.LLL.",
                ".LkL.MMMM.LkL.",
                ".LLL.MMMM.LLL.",
                ".MMM.M..M.MMM.",
                ".MMM.M..M.MMM.",
                ".M.M......M.M.",
                ".M.M......M.M.",
                "..............",
                "..............",
            },
        };

        // The shapes, drawn into the tile's inside (the outline pixels stay).
        sealed class Canvas
        {
            readonly PixelImage _image;

            public Canvas(PixelImage image, Ramp ramp)
            {
                _image = image;
                Ramp = ramp;
            }

            public Ramp Ramp { get; private set; }

            public void Dot(int x, int y, Rgba color)
            {
                if (x >= 1 && y >= 1 && x < Size - 1 && y < Size - 1) _image[x, y] = color;
            }

            public void Line(int x0, int y0, int x1, int y1, Rgba color)
            {
                int dx = Math.Abs(x1 - x0), dy = -Math.Abs(y1 - y0);
                int sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1;
                int error = dx + dy;
                for (;;)
                {
                    Dot(x0, y0, color);
                    if (x0 == x1 && y0 == y1) return;
                    int e2 = 2 * error;
                    if (e2 >= dy)
                    {
                        error += dy;
                        x0 += sx;
                    }
                    if (e2 <= dx)
                    {
                        error += dx;
                        y0 += sy;
                    }
                }
            }

            public void Disc(int cx, int cy, int r, Rgba color)
            {
                for (int y = -r; y <= r; y++)
                {
                    for (int x = -r; x <= r; x++)
                    {
                        if (x * x + y * y <= r * r + r) Dot(cx + x, cy + y, color);
                    }
                }
            }

            public void Ring(int cx, int cy, int r, Rgba color) => Arc(cx, cy, r, 0, 360, color);

            // Degrees counted from east toward north (up on screen), from one angle round to the other.
            public void Arc(int cx, int cy, int r, float from, float to, Rgba color)
            {
                for (float a = from; a <= to; a += 4)
                {
                    double t = a * Math.PI / 180;
                    Dot(cx + (int)Math.Round(Math.Cos(t) * r), cy - (int)Math.Round(Math.Sin(t) * r), color);
                }
            }

            // Rays every 45 degrees around a bright middle.
            public void Burst(int cx, int cy, int r)
            {
                for (int i = 0; i < 8; i++)
                {
                    double t = i * Math.PI / 4;
                    int length = i % 2 == 0 ? r : r - 1;
                    Line(cx + (int)Math.Round(Math.Cos(t) * 2), cy - (int)Math.Round(Math.Sin(t) * 2),
                        cx + (int)Math.Round(Math.Cos(t) * length), cy - (int)Math.Round(Math.Sin(t) * length), i % 2 == 0 ? Ramp.Light : Ramp.Main);
                }
                Disc(cx, cy, 1, White);
            }

            // A ball with a light core, flying up and right with a trail behind it.
            public void Orb(int cx, int cy, int r, bool trail)
            {
                if (trail)
                {
                    Line(cx - r - 4, cy + r + 4, cx - 1, cy + 1, Ramp.Shade);
                    Line(cx - r - 2, cy + r + 4, cx, cy + 2, Ramp.Main);
                    Line(cx - r - 4, cy + r + 2, cx - 2, cy, Ramp.Main);
                }
                Disc(cx, cy, r, Ramp.Main);
                Disc(cx - 1, cy - 1, Math.Max(0, r - 2), Ramp.Light);
                Dot(cx - 1, cy - 1, White);
            }

            public void UpArrow(int cx, int top, bool small = false)
            {
                int height = small ? 4 : 10;
                Line(cx, top, cx, top + height, Ramp.Light);
                Line(cx - (small ? 1 : 3), top + (small ? 1 : 3), cx, top, Ramp.Light);
                Line(cx + (small ? 1 : 3), top + (small ? 1 : 3), cx, top, Ramp.Light);
                if (!small) Line(cx + 1, top + 1, cx + 1, top + height, Ramp.Main);
            }

            public void Chevrons(int x, int cy)
            {
                for (int i = 0; i < 3; i++)
                {
                    int left = x + i * 3;
                    Line(left, cy - 3, left + 3, cy, i == 2 ? Ramp.Light : Ramp.Main);
                    Line(left + 3, cy, left, cy + 3, i == 2 ? Ramp.Light : Ramp.Main);
                }
            }

            public void Cross(int cx, int cy, Rgba color, bool small = false)
            {
                int arm = small ? 2 : 4;
                for (int t = -1; t <= 0; t++)
                {
                    Line(cx - arm, cy + t, cx + arm - 1, cy + t, color);
                    Line(cx + t, cy - arm, cx + t, cy + arm - 1, color);
                }
            }

            // A blade from the hilt end (x0, y0) to the point (x1, y1), with a crossguard near the hilt.
            public void Sword(int x0, int y0, int x1, int y1)
            {
                int dx = Math.Sign(x1 - x0), dy = Math.Sign(y1 - y0);
                int gx = x0 + dx * 2, gy = y0 + dy * 2;
                Line(gx, gy, x1, y1, Steel);
                Line(gx + (dy != 0 ? 1 : 0), gy + (dx != 0 ? 1 : 0), x1, y1, SteelDark);
                Line(gx, gy, x1, y1, Steel);
                // The guard across the blade.
                Line(gx - dy * 2 + (dx == 0 ? -2 : 0), gy + dx * 2, gx + dy * 2 + (dx == 0 ? 2 : 0), gy - dx * 2, Gold);
                Line(x0, y0, gx - dx, gy - dy, Wood);
            }

            public void Shield(int cx, int cy)
            {
                string[] rows =
                {
                    "sssssss",
                    "sMMLMMs",
                    "sMMLMMs",
                    "sLLLLLs",
                    "sMMLMMs",
                    ".sMLMs.",
                    "..sMs..",
                    "...s...",
                };
                Pattern(cx - 3, cy - 4, rows);
            }

            public void Hammer(int cx, int top)
            {
                Line(cx, top + 4, cx, top + 10, Wood);
                for (int y = top; y < top + 4; y++) Line(cx - 3, y, cx + 3, y, y == top ? Steel : SteelDark);
            }

            public void Horn(int x, int cy)
            {
                string[] rows =
                {
                    "......LL",
                    "....LLML",
                    "..yLMMML",
                    "yyyMMMSL",
                    "yyyMMMSL",
                    "..ySSSSL",
                    "....SSSL",
                    "......LL",
                };
                Pattern(x, cy - 4, rows);
            }

            // Tall tongues of fire standing on (cx, bottom).
            public void Flame(int cx, int bottom, int height, bool small)
            {
                int half = small ? 1 : 3;
                for (int i = 0; i < height; i++)
                {
                    int y = bottom - i;
                    float share = 1 - i / (float)height;
                    int width = Math.Max(0, (int)Math.Round(half * Math.Sqrt(share) + (i < height / 3 ? 0.5 : 0)));
                    for (int x = -width; x <= width; x++)
                    {
                        var color = Math.Abs(x) == width && width > 0 ? Ramp.Shade : i < height / 2 ? Ramp.Main : Ramp.Light;
                        Dot(cx + x, y, color);
                    }
                }
                Dot(cx, bottom - 1, White.Mix(Ramp.Light, 0.4f));
            }

            // An arrow from its nock (x0, y0) to its point (x1, y1).
            public void Arrow(int x0, int y0, int x1, int y1, bool thick = false)
            {
                Line(x0, y0, x1, y1, Wood);
                if (thick) Line(x0 + 1, y0, x1 + 1, y1, Wood.Scale(0.75f));
                int dx = Math.Sign(x1 - x0), dy = Math.Sign(y1 - y0);
                // The head: the point and two barbs back from it.
                Dot(x1, y1, Steel);
                Dot(x1 - dx, y1 - dy, Steel);
                Dot(x1 - dx - (dy != 0 ? 1 : 0), y1 - dy + (dx != 0 && dy == 0 ? 1 : 0), Steel);
                Dot(x1 - dx + (dy != 0 && dx == 0 ? 1 : 0) - (dx != 0 && dy != 0 ? dx * 2 : 0), y1 - dy + (dx != 0 && dy == 0 ? -1 : 0), Steel);
                // Feathers at the nock.
                Dot(x0, y0, Leaf);
                Dot(x0 + dx, y0 + dy, Leaf);
                Dot(x0 - (dy != 0 ? 1 : 0), y0 + (dx != 0 ? 1 : 0), Leaf.Scale(0.75f));
            }

            public void Eye(int cx, int cy)
            {
                string[] rows =
                {
                    "...LLLLLL...",
                    ".LL......LL.",
                    "L....MM....L",
                    "L...MkkM...L",
                    "L...MkwM...L",
                    "L....MM....L",
                    ".LL......LL.",
                    "...LLLLLL...",
                };
                Pattern(cx - 6, cy - 4, rows);
            }

            public void Feather(int cx, int top)
            {
                string[] rows =
                {
                    "....L",
                    "...LM",
                    "..LMM",
                    ".LMMS",
                    ".LMS.",
                    "LMSs.",
                    "LMs..",
                    "Ls...",
                    "s....",
                };
                Pattern(cx - 2, top, rows);
            }

            // A spirit: a round head with a tail curling down to the left, and two dark eyes.
            public void Wisp(int cx, int cy, bool small = false, bool big = false)
            {
                int r = small ? 2 : big ? 4 : 3;
                Line(cx - 1, cy + r, cx - r - 1, cy + r + (small ? 1 : 3), Ramp.Shade);
                Line(cx, cy + r, cx - r, cy + r + (small ? 1 : 2), Ramp.Main);
                Disc(cx, cy, r, Ramp.Main);
                Disc(cx - 1, cy - 1, Math.Max(0, r - 2), Ramp.Light);
                Dot(cx - 1, cy, Outline);
                Dot(cx + 1, cy, Outline);
                if (big)
                {
                    Dot(cx - 2, cy, Outline);
                    Dot(cx + 2, cy, Outline);
                }
            }

            public void Crown(int cx, int top)
            {
                string[] rows =
                {
                    "y.y.y",
                    "yyyyy",
                    "yryry",
                };
                Pattern(cx - 2, top, rows);
            }

            public void Drop(int cx, int top)
            {
                string[] rows =
                {
                    "..L..",
                    "..L..",
                    ".LML.",
                    ".MMM.",
                    "LMwMS",
                    "LMMMS",
                    ".SSS.",
                };
                Pattern(cx - 2, top, rows);
            }

            // A zigzag of lightning from (x0, top) down to (x1, bottom).
            public void Bolt(int x0, int top, int x1, int bottom, bool small = false)
            {
                int middle = (top + bottom) / 2;
                int step = small ? 2 : 3;
                Line(x0 + step, top, x0 - 1 + step / 2, middle, Ramp.Light);
                Line(x0 - 1 + step / 2, middle, x1 + 1, middle, Ramp.Light);
                Line(x1 + 1, middle, x1 - 1, bottom, Ramp.Light);
                Line(x0 + step + 1, top, x0 + step / 2, middle - 1, Ramp.Main);
                Line(x1 + 2, middle, x1, bottom, Ramp.Main);
                Dot(x1 - 1, bottom, White);
            }

            public void Snowflake(int cx, int cy, int r)
            {
                Line(cx - r, cy, cx + r, cy, Ramp.Light);
                Line(cx, cy - r, cx, cy + r, Ramp.Light);
                Line(cx - r, cy - r, cx + r, cy + r, Ramp.Main);
                Line(cx - r, cy + r, cx + r, cy - r, Ramp.Main);
                Dot(cx, cy, White);
            }

            public void Cloud(int cx, int cy)
            {
                Disc(cx - 3, cy + 1, 2, Ramp.Shade);
                Disc(cx + 3, cy + 1, 2, Ramp.Shade);
                Disc(cx, cy - 1, 3, Ramp.Main);
                Disc(cx - 1, cy - 2, 1, Ramp.Light);
            }

            // A bird of fire seen from the front, wings up and tail down.
            public void Phoenix(int cx, int top)
            {
                string[] rows =
                {
                    "L..........L",
                    "LL...ww...LL",
                    "MLL..ww..LLM",
                    "SMLL.LL.LLMS",
                    ".SMLLLLLLMS.",
                    "..SMLLLLMS..",
                    "...SMLLMS...",
                    "....MLLM....",
                    "....SLLS....",
                    "...S.MM.S...",
                    "..S..MM..S..",
                    ".....SS.....",
                };
                Pattern(cx - 6, top, rows);
            }

            public void Breastplate(int cx, int top)
            {
                string[] rows =
                {
                    "LLL....LLL",
                    "LMML..LMMS",
                    "LMMMLLMMMS",
                    ".LMMMMMMS.",
                    ".LMMwMMMS.",
                    ".LMwwwMMS.",
                    "..LMwMMS..",
                    "..LMMMMS..",
                    "..LMMMMS..",
                    "..SSSSSS..",
                };
                Pattern(cx - 5, top, rows);
            }

            // A mass of ice with two peaks and a crack down it.
            public void Iceberg(int cx, int top)
            {
                string[] rows =
                {
                    "....w.......",
                    "...LLM......",
                    "...LMMS..w..",
                    "..LLMkMSLLM.",
                    "..LMMkMSLMMS",
                    ".LLMkMMSMMMS",
                    ".LMMkMMMMMSS",
                    "LLMMMkMMMMSS",
                    "LMMMMkMMMMMS",
                    "LMMMMMMMMMMS",
                    "SSSSSSSSSSSS",
                };
                Pattern(cx - 6, top, rows);
            }

            // Rows of characters: L M S D the skill's shades, s and t steel, w white, k dark, y gold, r red, g leaf green,
            // n wood brown, b bone, o orange.
            // A picture in another colour's shades than the skill's (a summon's branch): L, M, S, D of that ramp.
            public void Rows(int left, int top, Ramp ramp, params string[] rows)
            {
                var own = Ramp;
                Ramp = ramp;
                Pattern(left, top, rows);
                Ramp = own;
            }

            void Pattern(int left, int top, string[] rows)
            {
                for (int y = 0; y < rows.Length; y++)
                {
                    for (int x = 0; x < rows[y].Length; x++)
                    {
                        Rgba? color = rows[y][x] switch
                        {
                            'L' => Ramp.Light,
                            'M' => Ramp.Main,
                            'S' => Ramp.Shade,
                            'D' => Ramp.Dark,
                            's' => Steel,
                            't' => SteelDark,
                            'w' => White,
                            'k' => Outline,
                            'y' => Gold,
                            'r' => Rgba.Hex("#D8483A"),
                            'g' => Leaf,
                            'n' => Wood,
                            'b' => Rgba.Hex("#E8E0C8"),
                            'o' => Rgba.Hex("#F08A3C"),
                            _ => null,
                        };
                        if (color is Rgba set) Dot(left + x, top + y, set);
                    }
                }
            }
        }
    }
}
