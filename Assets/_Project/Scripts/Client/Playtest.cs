using System;
using System.Collections.Generic;
using System.Globalization;
using Calendar = Game.Core.Calendar;
using System.Linq;
using System.Text;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // Remote control for the cloud's playtests of the web demo (Docs/Playtest.md, DevTools/WebPlaytest): the page
    // calls unityInstance.SendMessage("Game", "Playtest", "<commands>") with commands split by ';', and each answers
    // with a "[playtest] ..." line in the browser console, which the harness reads. They set a solo game's world up
    // the way the play mode scenes do (Assets/Tests/PlayMode/FeatureTests.cs), so a picture of any feature can be
    // taken without playing up to it, and they read back what the screen shows (its buttons, the HUD's lines), so
    // the harness can press the real buttons with real clicks and taps. Changing the world only in a solo game:
    // never in one other people are in.
    //
    // Anywhere:
    //   solo [name] [keep]        start a solo game; a fresh world and character unless "keep"
    //   title [page]              open the title's page (main characters make worlds newworld together saves settings keys)
    //   probe on|off              keep the drawn buttons (Ui.LastDrawn) for "buttons"
    //   buttons                   JSON: every button drawn last frame, with its rect in points; the skill and quick slots
    //   texts                     JSON: the HUD's lines, the corner lines, the banner, the menu's status line, the labels laid out with Ui.Wrap
    //   touch on|off              report (JSON: the player, the time, the monsters, the machines, the screen)
    //   test ...                  the test ground's panel (Playtest.TestGround.cs, Docs/TestGround.md), only there
    // In a solo game:
    //   scene combo|machines|defense|rift|riftdef|riftbuild|riftwave|skylight|set|roll   (roll: a lane of floor east of the player, a wall 8 tiles on)
    //   scene ice|quicksand       a lane of that floor east of the player, a wall 12 tiles on (PlayerMotor)
    //   scene pack                five slimes east of the player as one pack (World.Gather), most of them out of its sight
    //   fork <skill> <1|2>        picks the skill's rank-5 fork (ㄱ or ㄴ) on the host, as 갈림 ㄱ/ㄴ in the skill screen
    //   scene pyro                five tough slimes two to three tiles east, for the pyromancer's stacks and zones (W1)
    //   scene cryo                four tough slimes one and a half to two tiles east, for the cryomancer's frost (W1)
    //   scene electro             six tough slimes in a loose line two to seven tiles east, for the electromancer's jumps (W1)
    //   scene ranger              four tough slimes three to six tiles east, for the ranger's marks (W1)
    //   scene gunner              six tough slimes three to seven tiles east, one behind another, for the gunner's shots (W3)
    //   scene hunter              five tough slimes four to six tiles east that walk at the player, over the hunter's traps (W3)
    //   scene artillery           six tough slimes three to seven tiles east in a loose bunch, for turrets set before them (W3)
    //   scene alchemist           four tough slimes three to four tiles east, close enough for one pool to hold them (W3)
    //   scene berserker          four tough slimes, three right ahead and one five tiles east, for the berserker (W1)
    //   scene knight              three tough slimes right ahead and two four tiles east, for the knight (W1): they strike
    //                             back, so blocks, taunts and resolve can be seen (shield copper_shield for the shield's arc)
    //   scene summoner           six tough slimes four to six tiles east, for the summons to go after on their own
    //   scene elite               a mushroom soldiers' leader with fire and guard and three slime minions east of the player,
    //                             and three fierce champion beetles west of it (World.MakeEliteHere), all held still
    //   clock [day] <hour>        weather clear|rain|storm|fog      speed <host ticks a step>
    //   give <material> <count>   potion <consumable> <count>   drink <consumable>   mana <amount>   heal   hurt <amount>
    //   equip <base> ...          clear (the monsters nearby fall)   xp <amount>   learn <skill> (a point, as the button would)   resetskills
    //   core <base> <core>        the base with that gear core in it, worn at once
    //   teach [rank]              every skill of the player's classes at the rank, no points needed
    //   unlearn <skill id>        forgets the skill (an ultimate, to learn the class's other one)
    //   classes <id,id> [order]   other classes at once, no workbench needed; order: which of their skills in each slot
    //   hearts <person> <n>       that many hearts with the person (merchant, blacksmith, fisher)
    //   spawn <monster> <dx> <dy> [health]                         boss <id> hurt <fraction of its health> | use <attack> | strike
    //   bosses hold|wake          (asleep whoever walks in)        boss <id> sleep | enter [again]   (its entrance, arenas.csv)
    //                             boss <id> gimmick <steps> [clue]   (BE2: its wake a gimmick of these steps, asleep at the first)
    //                             boss <id> groggy   (worn out now, as after a finisher, Docs/BossPace.md)
    //                             boss <id> echoes   (EB2: the bosses its echoes come from count as felled, so it uses them)
    //                             boss <id> breakrats [n]   (EB4: n of the heaps the plague marshal scattered into broken)
    //                             boss <id> breaknests [n] | breakbanner   (EB4: n of its rat nests broken; one of its banners)
    //                             boss <id> breaklights [n]   (EB6: n of the lights in the devourer's belly put out, its holes given back)
    //                             boss <id> breakpart <n>   (EB8: the nth part of the red dragon broken, World.DragonPart's order)
    //                                                       (EB9: of the black hydra, its nth head cut off: 0 fierce, 1 sly, 2 drowsy)
    //                             boss <id> fell   goto callspot <id>   (BE5: felled now, to its empty place; by it, for [부르기])
    //   drop item <base> [rarity] [sockets] | rune | potion <id> | material <id>   (at the player's feet)
    //   goto spawn | <dx> <dy> | boss <id> | arena <id> (its middle) | pool | biome <name> | tile <type> | near <type>
    //   goto arena <id> edge      just inside the lower rim of that boss's arena (BE7: where its fog wall stands)
    //   goto gimmick <n>          onto (or beside) the nth thing of the nearest boss's gimmick step, by its order if it has one
    //   goto holdplate <n>, goto ring   onto a plate that stops a hand of the clock, or its turning ring (EB3)
    //   goto room <role> [biome|any] [n]   into the nth room of the role (the generator's version 2), nearest the spawn first
    //   goto townsfolk <kind> <place>   beside someone of a grown town (townsfolk.csv), one saying a word now if there is one
    //   goto road <n> [percent]   onto the nth road of a world of rooms (GeneratedWorld.Roads), that far along it (50)
    //   goto byway <n>            onto the nth by-way (places.csv links), a few steps before its cracked wall
    //   goto station [broken|fixed] [n]   beside the nth nearest minecart station (3c), or the broken end of a line not
    //                             mended, or a station of a mended line;   goto wanderer   below the wandering merchant's stall
    //   travel                    JSON: the minecart lines (length, mended, broken end), the player's ride on host and screen,
    //                             the waystones open, where the wandering merchant stands today and how many rows they sell
    //   mend <line|all>   stones all (every waystone open to the player)   waypoints (the waypoint list, by an open one)
    //   talk                      to the person of the story in reach, as their button would: JSON of the lines and the rumour
    //                             (what may be asked, [건너뛰기], the towns' people's words: talkAsks, talkSkip, townSays in the state)
    //   journey <step> [taken] [9=1,25=3]   at that step of the story, with the answers given before it
    //   quests test|off           on the title: the tests' own side quests in the place of quests.csv (Playtest.Quests.cs)
    //   quest <id> none|done|<stage> [taken] [<count>] [answer <n>]   that side quest there, by the way that answer takes;
    //                             goto questspot [on]   by the spot to look at;   goto questkept   before the first thing one has left
    //   answer <n>, memory, skiptalk   (EB7) an answer of the talk by its number; the rift's memory; the talk or scene over
    //   rumors                    JSON (묶음 4c): the menu's two choices, the rumours heard, how well the way to where the story
    //                             leads and to each arena is known, and the goal list's story line
    //   element <element> <damage> [boss]          the player's blow of that element on the nearest monster or boss (▲, ▼)
    //   clue <boss> [minutes <n>] [forget] [felled]   JSON: what the player has found out of how the boss is woken (boss_hints.csv),
    //                             first with so long spent in its arena, or back to nothing heard; with the line shown over
    //                             it, what the player says to themselves (think), whose heads have a "!" (marked), what
    //                             its lamps last answered and the goal list
    //   guidance rumor|arrow      the menu's [길 안내]     quickrest on|off   the menu's [쉴 때 회복], and the running world's
    //   director [build|peak|relax|rest [tension] | ambush | raid]   JSON: the pacing director for the player (state, tension,
    //                             clocks, what it sent, the dust and howls the screen showed, B5c: a raid's howl to its first
    //                             reaching on the host, its monsters running in, the raid's dot on the screen's edge);
    //                             or that state set, or one now
    //   goto narrow [n]           the middle of the nth nearest narrow way (two tiles or less) where an ambush can come
    //   goto gate [n]             on the nth nearest dungeon gate (묶음 5a);   goto exit [n] | far   in the dungeon: by its nth door
    //                             out (0 the entrance's), or the middle of its last room
    //   dungeon [enter|leave|menu|die|close]   JSON: the gates, the dungeons standing, the player's part on host and screen,
    //                             going in or out, the name card; or the gate's or door's button, [던전 나가기], a fall where
    //                             the player stands, every empty dungeon back to rock now
    //   dungeon use | kill | open <id>   (묶음 5b) the chest's or shrine's button within reach; every monster in the room the
    //                             player stands in (and its doorways) felled; the nearest gate's next dungeon that row of dungeons.csv
    //   goto droom <letter> [n]   in the dungeon: just inside the nth room of that letter (E C K L M R B X T S H), on its way in;
    //   goto chest                by the end chest;   goto stone   by the rest room's shortcut stone
    //   scene dungeon             on the nearest dungeon gate, the monsters held
    //   enchant <element|none>    the weapon in hand given that element at once (4.4 of Docs/ElementRework.md)
    //   scene bossgear            a workbench east, an anvil two tiles north, materials for two pieces of boss gear;
    //   scene bossbeaten          every boss with gear beaten once
    //   scene combine             iron sword and armour worn, a workbench east, every core but the antlion's with what two
    //                             pieces take, what the antlion's trades for, and two cores lying four tiles west
    //   scene enchant             an iron sword in hand, an anvil two tiles north, essence and every element's materials
    //   scene encounter           (U3) a chest west, a workbench east, an anvil two north, stone, ore, essence and bars
    //   traps                     JSON: the nearest trap room: phase, band, wave, the grates down on host and screen, who is
    //                             shut in, the chest (opened, usable on host and screen), the banners shown
    //   rooms                     JSON: the generator's version, how many rooms of each role, chunks, cracked ways, roads
    //   packs                     JSON: the packs about the player (World.Packs.cs): each one's room, kind, size, monsters standing,
    //                             noticing and out of their own sight; the wanderers, the field's monsters and the caps
    //   goto pack                 beside the nearest pack out in the world, on the far side of it from its middle, so most
    //                             of it is out of sight (to see it notice together)
    //   goto elite                five tiles from the nearest elite out in the world, toward the player (goto room elite first)
    //   elites                    JSON: the field elites about the player (World.Elites.cs): rank, name, affixes, health, and
    //                             the name tags, the widest of them against the screen, guard lines and the warning sign drawn
    //   room <role> [biome|any] [n]   JSON: that room (where, its chunk, steps walked from the spawn; -1 for no way)
    //   build <type> <dx> <dy> [direction 0 east 1 north 2 west 3 south]   fill <dx> <dy> <material> <count>
    //   look <dx> <dy>            JSON: the tile, its machine, chest or crop
    //   inventory                 JSON: the bag
    //   attack on|off [x y]       face <x> <y> | face off   skill <slot>   bag on|off|<tab name>
    //   screen <name>|off|hub     a screen by name (가방 스킬 특성 캐릭터 생활 일지 지도, the encounter windows 상점 상자 작업대
    //                             모루, or skills passives shop chest station anvil ...; the journal's sections 목표 이야기 소문
    //                             도감 업적 open the journal on that one, U5), none, or the touch hub; "bag <tab>"
    //                             opens the old tab names on the screen that has them now (U2; 상인 and 상자 the shop and
    //                             chest windows, U3). An encounter window shuts at once with nothing of its kind in reach
    //   codex monsters|bosses|items | codex <kind>:<id>   the codex (도감) on a list or a page: monster:slime, boss:cave_warden,
    //                             gear:copper_sword, material:stone, consumable:..., rune:...; "records" tells where it is
    //   bag filter <chip>         (U6) the bag's kind chip: 전체 장비 재료 먹을것 놓을것; "screen 설정" the settings (U7)
    //   bag move <from> <to>      a bag slot's thing to another slot (0 first), as a drag would; "inventory" bagSlots shows them
    //   shop drop buy|sell <id>   the shop window's drag let go (Docs/UiRework.md 상점 끌어 놓기): one of her row <id> onto the
    //                             bag, or the bag's <id> onto her list, by the drag's own rule; "ok" or "refused <why>"
    //   tracker fold|unfold       (U7) the goal list folded by hand, as [목표 접기]/[목표 펴기] would
    //   talk merchant             (U3) the talk of the stall keeper in reach, as her button or G would
    //   roll                      the dodge roll, as its key or button would (the way walked, or faced)
    //   rollhit <amount> <ticks>  a blow on the player that many host ticks into their next roll (its unhurt ticks)
    //   nav <target>   sense   botreport [name]   botreset      the bot by the Core's state (PlaytestBot.cs), with probe on
    //   mob <id> spawn [dx dy]    (B0b) one of that kind where a body its size fits nearest the spot (three tiles ahead), with
    //                             5000 health; "ok ... none" when no spot within six tiles holds it (an L or XL in a narrow way)
    //   scene sizes               (B0b) a glow bat (S), a slime (M), a big slime (L) and a slime king (XL) east of the player
    //                             where each fits, 5000 health each, the monsters held
    //   sizes                     JSON (B0b): the monsters about the player: kind, size class, radius, where, the room at their
    //                             tile and whether they fit it, whether they overlap rock, health, state, their leash; and how
    //                             the screen draws each (picture pixels, health bar, feet, scale)
    //   scene b1monsters          (B1b) the first two biomes' new kinds in a row east of the player where each fits (rat,
    //                             puffball, armoured beetle, glowing shooter, myconid captain, big beetle, cap giant, slime
    //                             mother, mycelium mother), 5000 health each, the monsters held
    //   scene spores              (B1b) a myconid at a fifth of its health east of the player, a puffball beside it made to
    //                             burst (its cloud covers both and the player)
    //   timescale <x>             the game's clock at that share of real time (a short moment pictured slowly)
    //   motion reduced|normal     the menu's less-motion choice (the finisher frame with no flash, shake or drawing back, F1)
    //   sounds made|recorded      the menu's sound kind (the boss's songs made in code turn with its phases; recorded, one plays on)
    //   scene torch               (B1b) a torch a tile west of the player and five rats eight and a half tiles east, let loose
    //   goto timber [n]           (B1b) the middle of the nth nearest dirt cave way three wide, out of the light, where rats come
    //                             out of the timbers;   director timber   the timber ambush now, where the player stands
    //   b1                        JSON (B1b): the monsters about the player (kind, size, health, state, in a cloud, lit where
    //                             they stand), the spore clouds, the light round the player, the timber ambushes, the screen's
    //                             haze and the green numbers shown
    //   scene b2monsters          (B2b) the ice and sand caves' new kinds in a row east of the player where each fits (bomb
    //                             scarab, frost lord, frost wolf, frost beetle, sandstone beetle, scorpion queen, yeti, great
    //                             worm, frost mammoth, temple guardian), 5000 health each, the monsters held
    //   scene iceslide            (B2b) a lane of ice to a wall four tiles west of the player, a frost wolf three tiles east charging at
    //                             once: its charge slides on over the ice into the wall and it is dazed
    //   scene icicles             (B2b) an icicle over the player now and another a tile and a half east (their shadow first)
    //   scene sandfall            (B2b) a sand scorpion five tiles east and a great worm eight tiles east, let loose: they go
    //                             under and sand pours onto them where the floor is the sand cave's
    //   scene dormant             (B2b) a temple guardian seven tiles east and a frost mammoth seven tiles west, let loose:
    //                             statues until someone comes within three tiles or strikes them
    //   b2                        JSON (B2b): the monsters about the player (kind, size, state, buried, under falling sand,
    //                             dormant, drawn pixels), the icicles falling near, whether the player stands under the ice
    //                             halls' icicles, the icicles fallen, the screen's streams of sand and icicles shown, and the
    //                             dungeons the ice and sand gates lead to
    //   scene b3monsters          (B3b) the crystal cave's and the lake's new kinds in a row east of the player where each
    //                             fits (crystal shooter, prism wisp, tide chief, crystal mimic, tentacle, mud slime, crystal
    //                             tortoise, great crab, geode golem, moss turtle), 5000 health each, awake, the monsters held
    //   scene glance              (B3b) a column of crystal spires four tiles east of the player on open floor (a shot east
    //                             comes back off it)
    //   scene reflect             (B3b) a crystal tortoise five tiles east facing the player, held (a shot east is turned)
    //   scene prism               (B3b) a row of spires three tiles north, a prism wisp six north firing at the player at
    //                             once: its shot breaks into three on the spires
    //   scene mimics              (B3b) a crystal bat four tiles east and two crystal mimics seven east, one pack, let loose:
    //                             the bat comes, the mimics stand as crystals until someone is within two tiles
    //   scene tentacles           (B3b) a channel of water five tiles east with shallows to either side, a tentacle in the near
    //                             shallows, let loose: it goes under the water (ripples) and keeps to the water's edge
    //   scene shallows            (B3b) a strip of shallows from the player eight tiles east (walk it for splashes)
    //   b3                        JSON (B3b): the monsters about the player (kind, size, state, buried, under the water,
    //                             dormant, elite, drawn pixels), shots glanced and turned on the host, the screen's glances,
    //                             turned shots, broken prism shots, ripples and splashes, the tile under the player and its
    //                             walking speed, and the dungeons the crystal and lake gates lead to
    //   scene b4monsters          (B4b) the lava fields' and the abyss's kinds in a row east of the player where each fits
    //                             (void mote, salamander, obsidian beetle, forge slime, abyss stalker, void eye, star slime,
    //                             shadow stalker, magma hurler, void splitter, ember smith, gate warden), 5000 health each,
    //                             awake, the monsters held
    //   scene vents               (B4b) three steam vents in a row three tiles north on open floor, the middle one hissing
    //   scene plates              (B4b) a strip of cracked plates three wide from the player's tile six tiles east
    //   scene splitter            (B4b) a void splitter two tiles east at 20 health, held (a blow splits it)
    //   b4                        JSON (B4b): the monsters about the player (kind, size, state, dormant, elite, drawn
    //                             pixels), the tile under the player and its health, the vents, plates and holes within nine
    //                             tiles, vents burst and burns, plates broken and falls on the host, how long the plate under
    //                             the player has been stood on, the screen's hisses, bursts, crumbles, falls, plates back and
    //                             cracks, the abyss's lights dimmed, the generator and the dungeons the lava and abyss gates
    //                             lead to
    static partial class Playtest
    {
        const string Name = "playtest";

        public static void Run(GameRoot root, string commands)
        {
            foreach (string raw in (commands ?? "").Split(';'))
            {
                string command = raw.Trim();
                if (command.Length == 0) continue;
                try
                {
                    Log(Do(root, command.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) ?? "ok " + command);
                }
                catch (Exception e)
                {
                    Log($"error {command}: {e.Message}");
                }
            }
        }

        // A browser's console cuts a line off at about 8 KB, so a long answer (a long recipe list's buttons) goes in
        // pieces: the first on a "[playtest] " line, the rest each on a "[playtest]+" line that the harness joins on.
        const int Piece = 1500;

        static void Log(string text)
        {
            Debug.Log("[playtest] " + text.Substring(0, Math.Min(Piece, text.Length)));
            for (int at = Piece; at < text.Length; at += Piece) Debug.Log("[playtest]+" + text.Substring(at, Math.Min(Piece, text.Length - at)));
        }

        static bool Ally(string[] words) => words[words.Length - 1] == "ally";

        static int Int(string text) => int.Parse(text, CultureInfo.InvariantCulture);

        static float Float(string text) => float.Parse(text, CultureInfo.InvariantCulture);

        static string Do(GameRoot root, string[] words)
        {
            switch (words[0])
            {
                case "solo":
                    if (root.Playing) return "error solo: already playing";
                    if (root.Loading) return "error solo: still making the world";
                    string name = words.Length > 1 ? words[1] : Name;
                    if (!words.Contains("keep"))
                    {
                        SaveStore.Delete(SaveStore.WorldKey(name));
                        SaveStore.Delete(SaveStore.CharacterKey(name));
                    }
                    root.PlayerName = name;
                    root.WorldNameField = name;
                    root.ForgetCharacterClasses();
                    // A character made here looks as every one did before looks (the title's making page is the "title" one).
                    root.NewLook = CharacterLook.Default;
                    root.StartSolo();
                    return null;
                case "title":
                    // The title's pages by name (T3): main characters make worlds newworld together saves settings keys.
                    return root.OpenTitle(words.Length > 1 ? words[1] : "main") ? null : $"error title: no page {(words.Length > 1 ? words[1] : "")} now";
                case "touch":
                    Controls.ForceTouch(words[1] == "on");
                    return null;
                case "inset":
                    // A phone's safe area stood in (points in from the left, top, right and bottom), or "inset off".
                    if (words.Length >= 5 && float.TryParse(words[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float left)
                        && float.TryParse(words[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float top)
                        && float.TryParse(words[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float right)
                        && float.TryParse(words[4], NumberStyles.Float, CultureInfo.InvariantCulture, out float bottom))
                        Ui.InsetOverride = new Ui.Edges(left, top, right, bottom);
                    else Ui.InsetOverride = null;
                    return $"ok inset {Ui.Inset}";
                case "probe":
                    Ui.Probing = words[1] == "on";
                    return null;
                case "buttons":
                    return "buttons " + Buttons(root);
                case "texts":
                    return "texts " + Texts(root);
                case "report":
                    return "report " + Report(root);
                // keys saved Roll=Z SkillRow=LeftShift: this device's keys as a game before the keys' version 2 left them
                // (the ones named, no others), then read again as at the start; keys default: every key as it comes.
                case "keys":
                    if (words[1] == "default") KeyBindings.ResetAll();
                    else KeyBindings.ReadAsSavedBefore(words.Skip(2).Select(w => w.Split('=')).ToDictionary(w => w[0], w => w[1]));
                    return null;
                case "quests" when words.Length > 1:
                    if (root.Playing || root.Loading) return "error quests: only on the title";
                    return UseQuests(root, words[1] == "test" ? TestQuests : null);
            }
            if (!root.Playing || !root.IsSolo || root.HostWorld == null) return $"error {words[0]}: not in a solo game";

            if (words[0] == "nav" || words[0] == "sense" || words[0] == "botreport" || words[0] == "botreset") return Bot(root, words);
            // The test ground's panel and its checks (Playtest.TestGround.cs); refused in any other game.
            if (words[0] == "test") return Test(root, words);

            var world = root.HostWorld;
            var player = root.HostPlayer;
            var loot = root.LootSheet;
            int px = TileMap.Cell(player.Position.X), py = TileMap.Cell(player.Position.Y);
            switch (words[0])
            {
                case "scene":
                    root.Coasted = 0;
                    Scene(root, words[1]);
                    return null;
                case "clock":
                    // "clock <day> <hour>", or "clock <hour>" for today. A day starts at six in the morning; an hour before
                    // six is that day's night.
                    float hour = Float(words.Length > 2 ? words[2] : words[1]);
                    int clockDay = words.Length > 2 ? Int(words[1]) : world.Today;
                    float into = ((hour - Calendar.MorningHour) % 24 + 24) % 24;
                    world.RestoreClock((long)((clockDay - 1 + into / 24) * Calendar.TicksPerDay));
                    return null;
                case "feel":
                    // feel <piece|all> <on|off>: one piece of a blow's feedback (Feel, Docs/Feel.md).
                    if (!Feel.Set(words[1], words.Length < 3 || words[2] != "off")) return $"no feel '{words[1]}' (all, {string.Join(", ", Feel.Names)})";
                    return $"ok feel off: {Feel.Off}";
                case "warn":
                    // warn <circle|share|ring|arc|cone|line|path> <dx> <dy> <size> <width> <degrees> <filled 0..1>: a boss's
                    // warning laid beside the player and held at that moment of its filling, for a picture
                    // (WorldView.Hazards.cs, E1 of Docs/EffectsRework.md). warn land [n]: the blow of the first n lands. warn clear.
                    if (root.View == null) return "no view";
                    if (words[1] == "land" || words[1] == "clear")
                    {
                        root.View.EndStagedWarnings(words[1] == "land", words.Length > 2 ? Int(words[2]) : int.MaxValue);
                        return null;
                    }
                    var warnShape = words[1] switch
                    {
                        "share" => HazardShape.Share,
                        "ring" => HazardShape.Ring,
                        "arc" => HazardShape.Arc,
                        "cone" => HazardShape.Cone,
                        "line" => HazardShape.Line,
                        "path" => HazardShape.Line,
                        "herd" => HazardShape.Herd,
                        "blot" => HazardShape.Blot,
                        _ => HazardShape.Circle,
                    };
                    float warnTurn = Float(words[6]) * Mathf.Deg2Rad;
                    // ... <boss> <attack> after them: laid as that boss's attack, so it lands with the boss's own effect
                    // (WorldView.BossFx.cs, E6).
                    if (words.Length > 9) root.View.StageWarningAs(words[8], words[9]);
                    root.View.StageWarning(warnShape, player.Position + new Vec2(Float(words[2]), Float(words[3])), new Vec2(Mathf.Cos(warnTurn), Mathf.Sin(warnTurn)),
                        Float(words[4]), Float(words[5]), words[1] != "path", Float(words[7]));
                    return null;
                case "shots":
                    // shots <element 0..8|-1 for a player's> <dx> <dy> <degrees> <count> <spread degrees> [radius]: shots hung
                    // in the air beside the player, flying that way, for a picture (WorldView.Shots.cs, E2 of
                    // Docs/EffectsRework.md). shots aim <dx> <dy> <degrees> <count> <spread degrees> <filled 0..1>: the
                    // dotted lines before an aimed volley. shots clear: they end where they hang, each with its ring.
                    if (root.View == null) return "no view";
                    if (words[1] == "clear")
                    {
                        root.View.EndStagedShots();
                        return null;
                    }
                    if (words[1] == "aim")
                    {
                        float aimTurn = Float(words[4]) * Mathf.Deg2Rad;
                        root.View.StageAim(player.Position + new Vec2(Float(words[2]), Float(words[3])), new Vec2(Mathf.Cos(aimTurn), Mathf.Sin(aimTurn)), 1.2f,
                            Float(words[6]), Int(words[5]), Float(words[7]));
                        return null;
                    }
                    int shotCount = Mathf.Max(1, Int(words[5]));
                    for (int i = 0; i < shotCount; i++)
                    {
                        float turn = (Float(words[4]) + (shotCount == 1 ? 0 : Float(words[6]) * (i / (shotCount - 1f) - 0.5f))) * Mathf.Deg2Rad;
                        var shotWay = new Vec2(Mathf.Cos(turn), Mathf.Sin(turn));
                        root.View.StageShot(player.Position + new Vec2(Float(words[2]), Float(words[3])) + shotWay * (1.2f + 0.9f * (i % 3)), shotWay * 8, words.Length > 7 ? Float(words[7]) : 0.3f, Int(words[1]));
                    }
                    return null;
                case "blast":
                    // blast <skill> <dx> <dy> <radius in tiles>: that skill's landing put beside the player, as its
                    // projectile would leave it (WorldView.StageBlast, E3 of Docs/EffectsRework.md). A last word "ally"
                    // makes it another player's; so for hit and castfx. Hold its age with fxhold.
                    if (root.View == null) return "no view";
                    root.View.StageBlast(words[1], player.Position + new Vec2(Float(words[2]), Float(words[3])), Float(words[4]), !Ally(words));
                    return null;
                case "hit":
                    // hit <plain|fire|cold|bolt|poison|crystal|sand|stone|water|void> <dx> <dy> [degrees] [amount] [strong|added|mine]:
                    // a blow's effect put beside the player as if one landed there travelling that way, with its number
                    // (WorldView.StageHit, E7 of Docs/EffectsRework.md). strong: a crit. added: a weapon's added element
                    // (no star, the number in the element's colour). mine: struck oneself. Hold its age with fxhold.
                    if (root.View == null) return "no view";
                    if (!Enum.TryParse<HitElement>(words[1], true, out var hitElement)) return $"no element '{words[1]}'";
                    string hitHow = words.Length > 6 ? words[6] : "";
                    root.View.StageHit(hitElement, player.Position + new Vec2(Float(words[2]), Float(words[3])), words.Length > 4 ? Float(words[4]) : 0,
                        hitHow == "strong", words.Length > 5 ? Int(words[5]) : 0, hitHow == "added", hitHow == "mine", Ally(words));
                    return null;
                case "castfx":
                    // castfx <skill> <dx> <dy> <radius in tiles> [degrees]: that skill's own effect put beside the
                    // player as if cast there (WorldView.StageCast, E4 of Docs/EffectsRework.md). Hold its age with fxhold.
                    if (root.View == null) return "no view";
                    root.View.StageCast(words[1], player.Position + new Vec2(Float(words[2]), Float(words[3])), Float(words[4]), words.Length > 5 && words[5] != "ally" ? Float(words[5]) * Mathf.Deg2Rad : 0, !Ally(words));
                    return null;
                case "fxalpha":
                    // fxalpha <mine|ally> <0..100>: how strongly this player's or the others' effects are drawn, as the
                    // settings keep it (Settings.MyFx, WorldView.FxInk): the strength, so the settings page's
                    // transparency is 100 less this.
                    if (words[1] == "mine") Settings.MyFx = Int(words[2]);
                    else if (words[1] == "ally") Settings.AllyFx = Int(words[2]);
                    else return $"no effects of '{words[1]}'";
                    return $"ok fxalpha {Settings.MyFx} {Settings.AllyFx}";
                case "fxmeter":
                    // fxmeter on|off: counts from now on what the players' effects cost, or stops (FxMeter, WorldView.SkillFx.cs);
                    // the numbers so far are in the state's fxMeter.
                    if (words[1] == "off") FxMeter.Stop();
                    else FxMeter.Start();
                    return $"ok fxmeter {words[1]}";
                case "fxhold":
                    // fxhold <seconds|off>: skill effects stop at that age, for a picture of one phase (Docs/SkillEffects.md).
                    Feel.SkillFxHold = words[1] == "off" ? -1 : Float(words[1]);
                    return $"ok fxhold {Feel.SkillFxHold}";
                case "daylength":
                    // daylength <minutes>: how long a day of this world takes (Calendar.DayLengths).
                    world.SetDayMinutes(Int(words[1]));
                    return $"ok daylength {world.DayMinutes}";
                case "difficulty":
                    // difficulty <easy|normal|hard>: the world's difficulty as if it had been chosen so (Docs/Difficulty.md
                    // 난이도 고르기); the monsters already out are rescaled. The settings page then shows the client's, which
                    // stays the one the host told it (a solo world's is the same once played again).
                    world.RestoreDifficulty((WorldDifficulty)Enum.Parse(typeof(WorldDifficulty), words[1], ignoreCase: true));
                    return $"ok difficulty {DifficultyText.Key(world.Difficulty)}";
                case "weather":
                    var weather = (Weather)Enum.Parse(typeof(Weather), words[1], ignoreCase: true);
                    int day = Enumerable.Range(2, 400).First(d => World.WeatherOf(d) == weather);
                    world.RestoreClock((long)((day - 1 + 7 / 24f) * Calendar.TicksPerDay));
                    return $"ok weather {weather} on day {day}";
                case "speed":
                    root.HostTicksPerStep = Mathf.Clamp(Int(words[1]), 0, 60);
                    return null;
                case "lifexp":
                    // lifexp <farming|fishing|mining|cooking|smithing|machinery|alchemy|exploring|puppetry> <experience>:
                    // sets a life skill's experience on the host (its bonuses with it, no level-up notice).
                    var lifeSkill = (LifeSkill)Enum.Parse(typeof(LifeSkill), words[1], ignoreCase: true);
                    var lifeAll = player.LifeExperience.ToArray();
                    lifeAll[(int)lifeSkill] = Int(words[2]);
                    world.RestoreLifeExperience(player, lifeAll);
                    return null;
                case "lifegain":
                    // lifegain <skill> <experience>: as doing the skill's work would, so a new level gives its notice
                    // (and a passive's at every 20th).
                    world.GainLifeExperience(player, (LifeSkill)Enum.Parse(typeof(LifeSkill), words[1], ignoreCase: true), Int(words[2]));
                    return null;
                case "experience":
                    // Experience as if from monsters: the player's and, with a pet, the pet's (World.GainExperience). The
                    // boss gates its new level is past are passed first (XP2), so a picture's level is the one asked for.
                    world.PassGatesTo(player, Leveling.LevelFor(player.Experience + Int(words[1])));
                    world.GainExperience(player, Int(words[1]));
                    return null;
                case "give":
                    player.Inventory.AddMaterial(loot.FindMaterial(words[1]) ?? throw new ArgumentException($"no material '{words[1]}'"), Int(words[2]));
                    player.InventoryVersion++;
                    return null;
                case "potion":
                    player.Inventory.AddConsumable(Consumable(loot, words[1]), Int(words[2]));
                    player.InventoryVersion++;
                    return null;
                case "mana":
                    player.Mana = Float(words[1]);
                    return null;
                case "heal":
                    // heal <amount>: that much health, past the most there is (a picture's player who outlives every
                    // blow shown).
                    player.Health = words.Length > 1 ? Float(words[1]) : player.Stats.MaxHealth;
                    player.Mana = player.Stats.MaxMana;
                    return null;
                case "hurt":
                    world.Hurt(player, Float(words[1]));
                    return null;
                case "xp":
                    world.PassGatesTo(player, Leveling.LevelFor(player.Experience + Int(words[1])));
                    world.GainExperience(player, Int(words[1]));
                    return null;
                case "learn":
                    var skill = root.ClassSheet.Skills.FirstOrDefault(k => k.Id == words[1]) ?? throw new ArgumentException($"no skill '{words[1]}'");
                    return world.LearnSkill(player.Id, skill) ? $"ok learn {skill.Id} {player.RankOf(skill)}" : $"ok learn refused {skill.Id}";
                case "resetskills":
                    // resetskills: the skill reset for coin (the screen's 모두 되돌리기), given the coin first.
                    player.Inventory.AddMaterial(loot.FindMaterial("coin"), SkillRules.SpentPoints(player.SkillRanks) * SkillRules.ResetCoinsPerPoint);
                    return world.ResetSkills(player.Id) ? "ok resetskills" : "ok resetskills refused";
                case "fork":
                {
                    // fork <skill> <1|2>: picks a rank-5 fork on the host (W1 갈림길; the screen's own buttons are 갈림 ㄱ/ㄴ).
                    var forked = root.ClassSheet.Skills.FirstOrDefault(k => k.Id == words[1]) ?? throw new ArgumentException($"no skill '{words[1]}'");
                    return world.ChooseFork(player.Id, forked, Int(words[2])) ? $"ok fork {forked.Id} {words[2]}" : $"ok fork refused {forked.Id}";
                }
                // Forgets one skill (an ultimate, so the class's other one can be learned in the same check).
                case "unlearn":
                    var forgotten = root.ClassSheet.Skills.FirstOrDefault(k => k.Id == words[1]) ?? throw new ArgumentException($"no skill '{words[1]}'");
                    player.SkillRanks.Remove(forgotten);
                    player.Forks.Remove(forgotten);
                    player.InventoryVersion++;
                    return $"ok unlearn {forgotten.Id}";
                case "classes":
                    var chosen = ClassRules.Choose(root.ClassSheet, words[1].Split(','), ClassRules.DefaultMaxClasses);
                    if (chosen.Count == 0) throw new ArgumentException($"no classes '{words[1]}'");
                    player.ChangeKit(chosen, words.Length > 2 ? words[2].Split(',').Select(Int).ToList() : null);
                    // Ready at once, as for a character that joined with them (a change in the game starts new skills
                    // cooling down; the checks give classes right after starting and use the skills straight away).
                    foreach (var ready in player.Skills) player.ClearCooldown(ready);
                    player.InventoryVersion++;
                    return null;
                // The people of the story hold still at home (on) or go about their day again (off), PlaceSite.Still.
                case "still":
                    PlaceSite.Still = words.Length < 2 || words[1] != "off";
                    return null;
                // The main story (Docs/Story.md): jump to a step (from 1), its giver not yet talked to.
                case "journey":
                    // journey <step> [taken] [9=1,25=3]: at that step of the main story, taken or not yet; with the answers given
                    // on the way (from 1, in the place of every other) for the lines and choices that follow them.
                    var given = words.Skip(2).FirstOrDefault(w => w.Contains('='))?.Split(',').Select(w => w.Split('=')).Select(w => (Int(w[0]) - 1, Int(w[1]) - 1)).ToList();
                    if (given != null) player.StoryChoices.Clear();
                    // A side story's step leaves the main story where it is.
                    if (world.Story?.Step(Int(words[1]) - 1) is StoryStep side && side.Chain.Length > 0)
                    {
                        player.SideTaken.Remove(side.Chain);
                        world.RestoreJourney(player, player.JourneyStep, player.JourneyTaken, null, given, new[] { (side.Chain, side.Index, words.Contains("taken")) }, player.EndingsSeen);
                        return null;
                    }
                    world.RestoreJourney(player, Int(words[1]) - 1, words.Contains("taken"), null, given, endingsSeen: player.EndingsSeen);
                    return null;
                case "quests":
                case "quest":
                    return QuestCommand(root, words);
                // The endings (EB7): answer <n> gives the answer on screen by its number from 1, memory opens the rift's memory
                // by a portal, skiptalk ends the talk or the ending's scene as Esc does.
                case "answer":
                    return root.AnswerStory(Int(words[1]) - 1) ? null : "error answer: shut, or nothing is asked";
                case "memory":
                    return root.OpenMemory() ? null : "error memory: no ending seen, or no portal within reach";
                case "skiptalk":
                    root.SkipTalk();
                    return null;
                case "guide":
                    // guide <goal id>: every guide goal before it passed (GameRoot.GuideUpTo).
                    root.GuideUpTo(words[1]);
                    return null;
                case "hints":
                    // hints once|all|off|forget: the menu's [안내 문구] and [안내 다시 보기] (Docs/HintText.md 안 B).
                    if (words[1] == "forget") Hints.Forget();
                    else Hints.Current = words[1] == "all" ? Hints.Mode.All : words[1] == "off" ? Hints.Mode.Off : Hints.Mode.Once;
                    return null;
                case "hearts":
                    var person = world.Npcs?.Find(words[1]) ?? throw new ArgumentException($"no person '{words[1]}'");
                    World.FriendshipOf(player, person).Points = Math.Clamp(Int(words[2]), 0, World.MaxHearts) * World.PointsPerHeart;
                    player.InventoryVersion++;
                    return null;
                case "viewlate":
                    root.ForgetViewLate();
                    return null;
                case "teach":
                    World.TeachAll(player, words.Length > 1 ? Int(words[1]) : 1);
                    return null;
                case "clear":
                    foreach (var monster in world.Enemies.Where(e => Vec2.Distance(e.Position, player.Position) < 30)) monster.Health = 0;
                    return null;
                case "equip":
                    // Each base given at its best plain rolls, worn at once whatever its level.
                    foreach (string id in words.Skip(1)) player.Equip(Plain(loot, id, Rarity.Rare, 0));
                    return null;
                case "core":
                    // core <base> <core>: the base with that gear core in it, worn at once (Docs/CraftingCombos.md).
                    var cored = Plain(loot, words[1], Rarity.Rare, 0);
                    cored.Core = loot.CoreOf(words[2]) ?? throw new ArgumentException($"no core '{words[2]}'");
                    player.Equip(cored);
                    return null;
                case "spare":
                    // The second weapon (Docs/Weapons.md, 무기 두 벌): a base into the spare slot, or "none" to take it off.
                    if (words[1] == "none") player.UnequipSpare();
                    else player.EquipSpare(Plain(loot, words[1], Rarity.Rare, 0));
                    return null;
                case "shield":
                    // The knight's slot (Docs/Weapons.md, 방패 칸): a shield worn, or put in the bag for the player to wear
                    // ("bag"), or "none" to take it off. On nobody but a knight, as in the game.
                    bool toBag = words.Length > 2 && words[2] == "bag";
                    if (words[1] == "none")
                    {
                        player.Unequip(ItemSlot.Shield);
                        return null;
                    }
                    if (!toBag && !ClassRules.CarriesShield(player.Classes)) return "error shield: no knight";
                    if (toBag && player.Inventory.IsFull) return "error shield: the bag is full";
                    // Into the bag as [벗기] puts one there (World.UnequipItem; Player.Unequip alone would drop it), and
                    // the shield worn before stays on.
                    var wornShield = player.Equipment[ItemSlot.Shield];
                    world.WearForTest(player, Plain(loot, words[1], Rarity.Rare, 0));
                    if (!toBag) return null;
                    bool bagged = world.UnequipItem(player.Id, ItemSlot.Shield);
                    if (!bagged) player.Unequip(ItemSlot.Shield);
                    if (wornShield != null) player.Equip(wornShield);
                    return bagged ? null : "error shield: not put in the bag";
                case "swap":
                    // As the X key or the swap button does: through the client to the host.
                    return root.SwapWeapons() ? null : "error swap: nothing to swap";
                case "art":
                    // As V, the right button or the art's button does: through the client to the host (Docs/Weapons.md
                    // 묶음 C). "art up" lets a held one go; "art ready" clears every kind's cooldown on the host.
                    if (words.Length > 1 && words[1] == "up") return root.ReleaseWeaponArt() ? null : "error art: nothing held";
                    if (words.Length > 1 && words[1] == "ready")
                    {
                        player.ArtReady.Clear();
                        return null;
                    }
                    return root.UseWeaponArt() ? null : "error art: not now";
                case "hero":
                    // The hero's attack with a weapon (2026-11-19, HeroArt): the weapon in hand (none: bare hands), three
                    // sturdy slimes the way given, and the attack held that way so the three steps go round.
                    if (words[1] == "none") player.Unequip(ItemSlot.Weapon);
                    else player.Equip(Plain(loot, words[1], Rarity.Rare, 0));
                    var way = words.Length > 3 ? new Vec2(Float(words[2]), Float(words[3])) : new Vec2(1, 0);
                    var ahead = way.Normalized;
                    var across = new Vec2(-ahead.Y, ahead.X);
                    foreach (var monster in world.Enemies.Where(e => Vec2.Distance(e.Position, player.Position) < 30)) monster.Health = 0;
                    for (int i = -1; i <= 1; i++)
                    {
                        var dummy = world.SpawnEnemy(root.MonsterSheet.Find("slime"), player.Position + ahead * 1.3f + across * (i * 0.6f));
                        dummy.MaxHealth = dummy.Health = 50000;
                    }
                    root.HoldAttack = true;
                    root.HeldAim = way;
                    return null;
                case "drink":
                    return world.UseConsumable(player.Id, Consumable(loot, words[1])) ? null : $"error drink {words[1]}: refused";
                case "element":
                {
                    // element <fire|cold|lightning|poison|dark|holy> <damage> [boss]: the player's blow of that element lands
                    // on the nearest monster, or on the boss whose ground they stand on (Docs/ElementRework.md, sweep.js
                    // "elements": ▲ and ▼ on the number).
                    if (!Enum.TryParse<SkillTag>(words[1], true, out var struck)) return $"no element '{words[1]}'";
                    if (words.Length > 3)
                    {
                        var near = world.Bosses.OrderBy(b => Vec2.Distance(b.Position, player.Position)).First();
                        world.Hurt(near, player, Float(words[2]), struck);
                        return $"ok element {near.Definition.Id}";
                    }
                    var nearest = world.Enemies.Where(m => !m.IsDead).OrderBy(m => Vec2.Distance(m.Position, player.Position)).FirstOrDefault();
                    if (nearest == null) return "no monster near";
                    world.Hurt(nearest, player, Float(words[2]), struck);
                    return $"ok element {nearest.Definition.Id}";
                }
                case "enchant":
                {
                    // enchant <fire|cold|lightning|poison|dark|holy|none>: the weapon in hand struck with that element at once,
                    // no anvil and nothing paid (Docs/ElementRework.md 4.4, sweep.js "enchant").
                    if (!Enum.TryParse<SkillTag>(words[1], true, out var put)) return $"no element '{words[1]}'";
                    var held = world.EnchantForTest(player, put);
                    return held == null ? "error enchant: no weapon in hand that takes one" : $"ok enchant {held.Base.Id} {held.Enchant}";
                }
                case "afflict":
                {
                    // afflict <lightning|dark|holy|poison> <seconds>: what a blow of that element leaves on the player, for
                    // that long (the buff row's 감전·쇠약·심판·중독).
                    if (!Enum.TryParse<SkillTag>(words[1], true, out var left)) return $"no element '{words[1]}'";
                    int lasting = (int)(Float(words[2]) * World.TicksPerSecond);
                    if (left == SkillTag.Lightning) player.Afflictions.ShockTicks = lasting;
                    if (left == SkillTag.Dark) player.Afflictions.WeakTicks = lasting;
                    if (left == SkillTag.Holy) player.Afflictions.LitTicks = lasting;
                    if (left == SkillTag.Poison) (player.Afflictions.PoisonTicks, player.Afflictions.PoisonBite) = (lasting, 1);
                    return null;
                }
                case "spawn":
                    var enemy = world.SpawnEnemy(root.MonsterSheet.Find(words[1]) ?? throw new ArgumentException($"no monster '{words[1]}'"),
                        player.Position + new Vec2(Float(words[2]), Float(words[3])));
                    if (words.Length > 4) enemy.MaxHealth = enemy.Health = Float(words[4]);
                    // spawn <monster> <dx> <dy> <health> kept: it may stand on a boss's ground, as a boss's own does.
                    if (words.Length > 5 && words[5] == "kept") enemy.FromBoss = true;
                    return null;
                case "boss":
                    var boss = (world.Bosses.FirstOrDefault(b => b.Definition.Id == words[1]) ?? world.OpenLairOf(words[1])) ?? throw new ArgumentException($"no boss '{words[1]}' standing");
                    if (words[2] == "hurt") world.Hurt(boss, Math.Max(1, (int)(boss.MaxHealth * Float(words[3]))));
                    // boss <id> strike [damage]: the player's blow lands on it, as a swing would (its noto counter answers, R1b); with
                    // its damage, as a blade's (EB5: what soothes the king in the child's shape).
                    else if (words[2] == "strike") world.Hurt(boss, player, words.Length > 3 ? Float(words[3]) : 1, words.Length > 3 ? SkillTag.Melee : SkillTag.None);
                    // boss <id> rage: its rage starts now (R2, BossRage), as if hurt enough.
                    else if (words[2] == "rage") world.Enrage(boss);
                    // boss <id> stun: it stands stunned now, its core bare (R2b); breakveins: its veins are broken.
                    else if (words[2] == "stun") world.ForceStun(boss);
                    // boss <id> groggy: worn out now, as after a finisher (2027-01-01, Docs/BossPace.md).
                    else if (words[2] == "groggy" && !world.ForceGroggy(boss)) throw new ArgumentException($"'{words[1]}' is not fighting");
                    else if (words[2] == "breakveins") world.ForceBreakVeins(boss);
                    // boss <id> breakcrystals [n]: n of its crystals (all without n) broken as blows would (finisher review 2).
                    else if (words[2] == "breakcrystals")
                    {
                        var standing = world.Props.Where(p => p.Owner == boss.Id && p.Kind == PropKind.Crystal && p.Breakable).ToList();
                        foreach (var crystal in standing.Take(words.Length > 3 ? (int)Float(words[3]) : standing.Count)) world.ForceBreak(crystal);
                    }
                    // boss <id> breakrats [n]: n of the heaps it scattered into (all without n), the copy left for last (EB4).
                    else if (words[2] == "breakrats")
                    {
                        var heaps = world.Props.Where(p => p.Owner == boss.Id && p.Kind == PropKind.Rats).OrderBy(p => p.Lit).ToList();
                        foreach (var heap in heaps.Take(words.Length > 3 ? (int)Float(words[3]) : heaps.Count)) world.ForceBreak(heap);
                    }
                    // boss <id> breaknests [n]: n of its rat nests (all without n), the ground round them healed (EB4).
                    // boss <id> breakbanner: one of the banners it planted, its ring with it.
                    else if (words[2] == "breaknests" || words[2] == "breakbanner")
                    {
                        var kind = words[2] == "breaknests" ? PropKind.Nest : PropKind.Banner;
                        var standing = world.Props.Where(p => p.Owner == boss.Id && p.Kind == kind).ToList();
                        foreach (var prop in standing.Take(words.Length > 3 ? (int)Float(words[3]) : kind == PropKind.Banner ? 1 : standing.Count)) world.ForceBreak(prop);
                    }
                    // boss <id> breakdrum: the ghost drummer struck down (Morg), the next step of a drill a beat late for it.
                    else if (words[2] == "breakdrum")
                    {
                        var drummer = world.Props.FirstOrDefault(p => p.Owner == boss.Id && p.Kind == PropKind.Drummer) ?? throw new ArgumentException($"'{words[1]}' has no drummer standing");
                        world.ForceBreak(drummer);
                    }
                    // boss <id> breaklights [n]: n of the lights in its belly (all without n), a hole given back for each (EB6).
                    else if (words[2] == "breaklights")
                    {
                        var lights = world.Props.Where(p => p.Owner == boss.Id && p.Kind == PropKind.Belly).ToList();
                        foreach (var light in lights.Take(words.Length > 3 ? (int)Float(words[3]) : lights.Count)) world.ForceBreak(light);
                    }
                    // boss <id> breakpart <n>: the nth part of the red dragon broken (EB8, 0 to 8 in World.DragonPart's order), or the
                    // nth head of the black hydra cut off (EB9, 0 to 2; its last one stays on).
                    else if (words[2] == "breakpart") world.ForcePart(boss, (int)Float(words[3]));
                    // boss <id> far: across its ground from the player, further than a screen is sent anything else (EB6).
                    else if (words[2] == "far")
                    {
                        var opposite = boss.Home - player.Position;
                        boss.Position = boss.Home + (opposite.LengthSquared > 0.01f ? opposite.Normalized : new Vec2(0, 1)) * World.IslesSpan;
                    }
                    // boss <id> interlude: its interlude starts now (R4a, the queen's eggs, Morg's legion).
                    else if (words[2] == "interlude" && !world.ForceInterlude(boss)) throw new ArgumentException($"'{words[1]}' has no interlude or is not fighting");
                    // boss <id> clones [n]: it forms again with n images round the arena now (R4b, the crown wraith).
                    else if (words[2] == "clones" && !world.ForceClones(boss, words.Length > 3 ? (int)Float(words[3]) : 2)) throw new ArgumentException($"'{words[1]}' is not fighting");
                    // boss <id> heralds [n]: n heralds stand now (finisher review B, the crown wraith's procession).
                    else if (words[2] == "heralds" && !world.ForceHeralds(boss, words.Length > 3 ? (int)Float(words[3]) : 3)) throw new ArgumentException($"'{words[1]}' is not fighting");
                    // boss <id> puddles [n]: n more of its puddles spill now, as they seep (finisher review 3, the crown wraith).
                    else if (words[2] == "puddles" && !world.ForcePuddles(boss, words.Length > 3 ? (int)Float(words[3]) : World.MostPuddles)) throw new ArgumentException($"'{words[1]}' is not fighting");
                    // boss <id> webs [n]: n webs lie across its floor now, as its drops leave them (finisher review 2).
                    else if (words[2] == "webs" && !world.ForceWebs(boss, words.Length > 3 ? (int)Float(words[3]) : 5)) throw new ArgumentException($"'{words[1]}' leaves no webs that stay");
                    // boss <id> join: the player counted among its fighters again, as one at its waking (a blow that
                    // knocked them out of the arena takes them off it; 2026-12-03 web check bossplain).
                    else if (words[2] == "join") world.JoinFight(boss, player);
                    // boss <id> use <attack> [named]: laid now, or (a finisher) named a second first as when chosen.
                    else if (words[2] == "use" && !world.ForceAttack(boss, words[3], words.Length > 4 && words[4] == "named")) throw new ArgumentException($"'{words[1]}' cannot use '{words[3]}' now (awake, someone in the arena?)");
                    // Its entrance (arenas.csv, 2026-11-17): asleep again, or coming in now (the whole way, or "again").
                    else if (words[2] == "sleep") world.ForceSleep(boss);
                    // boss <id> fell: felled in this world now, gone to its empty place to be called (BE5, World.BossCall).
                    else if (words[2] == "fell") world.ForceFell(boss);
                    // boss <id> echoes: the bosses its echoes come from count as felled, so it uses them (EB2, World.BossEcho).
                    else if (words[2] == "echoes") world.ForceEchoes(boss.Definition);
                    // boss <id> awaken <n>: as if called that far awakened (EB6 N19, World.BossAwaken); felled so, it counts.
                    else if (words[2] == "awaken") world.ForceAwakening(boss, (int)Float(words[3]));
                    // boss <id> gimmick <steps> [clue]: its arena's wake a gimmick of these steps (BE2, arenas.csv trigger
                    // form, "plates:3:order>light:2"), asleep at its first step; clue, the story step that shows the order.
                    else if (words[2] == "gimmick" && (words.Length < 4 || !world.ForceGimmick(boss, words[3], words.Length > 4 ? (int)Float(words[4]) : 0)))
                        throw new ArgumentException($"'{words[1]}' cannot take gimmick '{(words.Length > 3 ? words[3] : "")}'");
                    else if (words[2] == "enter" && !world.ForceEntrance(boss, words.Length > 3 && words[3] == "again")) throw new ArgumentException($"'{words[1]}' has no entrance (arenas.csv)");
                    return null;
                case "mob" when words.Length > 2 && words[2] == "spawn":
                {
                    // mob <id> spawn [dx dy]: a new one where its size fits (World.SpawnFitting, B0b).
                    var kind = root.MonsterSheet.Find(words[1]);
                    var forward = player.Facing.LengthSquared > 0.01f ? player.Facing.Normalized : new Vec2(1, 0);
                    var near = words.Length > 4 ? player.Position + new Vec2(Float(words[3]), Float(words[4])) : player.Position + forward * 3;
                    var made = world.SpawnFitting(kind, near);
                    // Not an error: a narrow way that holds no big body is what the sweep looks for.
                    if (made == null) return $"ok mob {words[1]} spawn none: no room for a {MonsterSizes.Name(kind.Size)} body within six tiles";
                    made.MaxHealth = made.Health = 5000;
                    // Right on the spot asked when its body fits there (the sweep's swing at a big body's edge).
                    if (world.Clearance.Fits(near, kind.Radius) && !Game.Core.Collision.Overlaps(world.Map, near, kind.Radius, monster: true)) made.Position = near;
                    return FormattableString.Invariant($"ok mob {words[1]} spawn {made.Id} at {made.Position.X:0.00},{made.Position.Y:0.00}");
                }
                case "mob":
                {
                    // mob <id> use <attack>: the nearest monster of that kind (one is put three tiles ahead if none is
                    // near) starts that attack of monster_attacks.csv now. mob <id> kill [zone]: it falls to the
                    // player, as one of that zone would (a split comes past the first). mob <id> hurt <share>,
                    // melt (felled by fire), low <share> (its health set).
                    var kind = root.MonsterSheet.Find(words[1]);
                    var mob = world.Enemies.Where(e => !e.IsDead && e.Definition == kind && Vec2.Distance(e.Position, player.Position) < 12)
                        .OrderBy(e => Vec2.Distance(e.Position, player.Position)).FirstOrDefault();
                    if (mob == null)
                    {
                        mob = world.SpawnEnemy(kind, player.Position + (player.Facing.LengthSquared > 0.01f ? player.Facing.Normalized : new Vec2(1, 0)) * 3);
                        mob.MaxHealth = mob.Health = 5000;
                    }
                    if (words[2] == "use" && !world.ForceAttack(mob, words[3]))
                        throw new ArgumentException($"'{words[1]}' cannot use '{words[3]}' now (its attacks: {string.Join(", ", kind.Attacks.Select(a => a.Id))})");
                    else if (words[2] == "hurt") world.Hurt(mob, player, Math.Max(1, mob.MaxHealth * Float(words[3])));
                    // mob <id> face: it turns to the player (one held by "monsters hold" keeps the way it was made facing).
                    else if (words[2] == "face") mob.Facing = (player.Position - mob.Position).Normalized;
                    // mob <id> melt: it falls to fire (an ice slime then leaves no shards).
                    else if (words[2] == "melt")
                    {
                        mob.Health = 1;
                        world.Hurt(mob, player, 100000, SkillTag.Fire);
                    }
                    // mob <id> low <share>: its health is set to that share (a bomber goes off under 0.3).
                    else if (words[2] == "low") mob.Health = Math.Max(1, mob.MaxHealth * Float(words[3]));
                    // mob <id> boss: as if a boss had called it (Enemy.FromBoss): its attacks' reach is marked as before
                    // (Docs/MonsterWarnings.md), so the pictures of every shape's mark can still be looked at.
                    else if (words[2] == "boss") mob.FromBoss = true;
                    else if (words[2] == "kill")
                    {
                        if (words.Length > 3) mob.ZoneLevels = Math.Max(0, Int(words[3]) - 1);
                        mob.MaxHealth = world.MonsterHealth(kind);
                        mob.Health = 1;
                        world.Hurt(mob, player, 100000);
                    }
                    return null;
                }
                // Monsters neither notice anyone nor start anything by themselves ("hold"), so a picture shows only
                // the attack that was asked for; or go about as they do ("go").
                case "monsters":
                    world.MonstersHold = words[1] == "hold";
                    return null;
                // Bosses stay asleep whoever walks in ("hold"), to look at an arena; or wake as they do ("wake").
                case "bosses":
                    world.BossesHold = words[1] == "hold";
                    return null;
                // motion reduced|normal: the menu's less-motion choice (Settings.ReduceMotion), e.g. for the finisher
                // frame without its flash, shake and drawing back (F1).
                case "motion":
                    Settings.ReduceMotion = words[1] == "reduced";
                    return null;
                // sounds made|recorded: the menu's sound kind (Settings.RecordedSounds), e.g. to follow a boss's made songs.
                case "sounds":
                    Settings.RecordedSounds = words[1] != "made";
                    return null;
                // timescale <x>: the game's clock (and the host's ticks) at that share of real time, so a picture can be
                // taken inside a short moment (the finisher's big card, F1); timescale 1 back.
                case "timescale":
                    Time.timeScale = Mathf.Clamp(Float(words[1]), 0.05f, 4);
                    return null;
                case "drop":
                    Drop(root, words);
                    return null;
                case "goto":
                    return Goto(root, words);
                case "rooms":
                    return "rooms " + Rooms(root);
                case "packs":
                    return "packs " + PacksJson(root);
                case "elites":
                    return "elites " + ElitesJson(root);
                case "sizes":
                    return "sizes " + SizesJson(root);
                case "b1":
                    return "b1 " + BiomeMonstersJson(root);
                case "b2":
                    return "b2 " + IceSandJson(root);
                case "b3":
                    return "b3 " + CrystalLakeJson(root);
                case "b4":
                    return "b4 " + LavaVoidJson(root);
                // Where the stars fell (LC2, Playtest.Starfall.cs).
                case "starfall":
                    return "starfall " + StarfallJson(root);
                // The rest of B1 (묶음 B1c, Docs/BiomeRework.md): "b1c" the camp trapdoor nearest the player (shut or open on
                // the host and the screen, its band, the button), the lairs (their mid-boss, awake or felled), the gates'
                // dungeons and their light colours, and what a charge smashed; "b1c fell" fells the nearest camp's band (its
                // trapdoor opens as when it falls by hand).
                // The grown towns (version 10, Docs/Towns.md; laid out anew by 11, Docs/TownLayout.md): the nearest place's radius, its
                // market's and court's offsets from its middle, its buildings, its people on the screen
                // and how many of them are seen from the side or the back now (2026-11-29, Docs/NpcSprites.md).
                case "town":
                {
                    var here = world.Places.OrderBy(p => Vec2.Distance(p.Center, player.Position)).First();
                    var counts = new Json('{');
                    foreach (var building in new[] { TileType.Inn, TileType.Smithy, TileType.Shop, TileType.Temple, TileType.Barracks, TileType.Stable, TileType.Palace, TileType.MarketStall, TileType.Cottage })
                    {
                        int n = 0;
                        for (int y = here.Y - here.Radius; y <= here.Y + here.Radius; y++)
                            for (int x = here.X - here.Radius; x <= here.X + here.Radius; x++)
                                if (world.Map.InBounds(x, y) && world.Map[x, y] == building) n++;
                        counts.Field(building.ToString(), n);
                    }
                    return "town " + new Json('{').Field("place", here.Definition.Id).Field("radius", here.Radius).Field("sheetRadius", here.Definition.Radius)
                        .Field("generator", root.HostGenerated?.Version ?? 0).Field("people", root.View?.TownsfolkShown ?? 0).Field("turned", root.View?.TownsfolkTurned ?? 0)
                        .Field("marketX", here.Market.X - here.X).Field("marketY", here.Market.Y - here.Y)
                        .Field("courtX", here.Court.X - here.X).Field("courtY", here.Court.Y - here.Y)
                        .Field("buildings", new RawJson(counts.Close('}'))).Close('}');
                }
                // The harvest props (version 9): the one faced, what is spent, the forage on the floor.
                case "harvest":
                    return "harvest " + HarvestJson(root);
                // The hunting grounds (version 8): where, how many in each now, the version.
                case "hunt":
                    return "hunt " + HuntJson(root);
                case "b1c":
                    if (words.Length > 1 && words[1] == "fell")
                    {
                        var camp = NearestCellar(world, player) ?? throw new InvalidOperationException("no camp trapdoor: a world of version 3 has them");
                        int felled = 0;
                        var room = world.Rooms.Nodes[camp.Room];
                        foreach (var foe in world.Enemies.Where(e => !e.IsDead && e.Elite != EliteRank.None && Vec2.Distance(e.Position, room.Center) <= room.Radius + 4).ToList())
                        {
                            foe.Health = 0;
                            felled++;
                        }
                        return $"ok b1c fell {felled}";
                    }
                    return "b1c " + B1cJson(root);
                // The things to find in the rooms (2026-11-22, Docs/WorldRework.md 묶음 3a·3b).
                case "pois":
                    return "pois " + PoisJson(root);
                case "usepoi":
                    return root.UsePoi() ? "ok usepoi" : "error usepoi: nothing to use within reach";
                // An offering at the sleeping boss's altar within reach, as [제단에 바치기] would (A3).
                case "offer":
                    return root.UseAltar() ? "ok offer" : "error offer: no altar within reach";
                // The dungeons (묶음 5a). "dungeon": JSON of the gates, the slots and the player's part; "dungeon enter|leave",
                // as the gate's or the door's button would; "dungeon menu", as [던전 나가기]; "dungeon die": the player falls
                // where they stand; "dungeon close": every dungeon nobody is in goes back to rock now.
                case "dungeon":
                    if (words.Length == 1) return "dungeon " + DungeonJson(root);
                    switch (words[1])
                    {
                        case "enter":
                        case "leave":
                            return root.UseDungeon() ? $"ok dungeon {words[1]}" : $"error dungeon {words[1]}: no gate or door within reach";
                        case "menu":
                            return root.LeaveDungeonFromMenu() ? "ok dungeon menu" : "error dungeon menu: not in a dungeon";
                        case "die":
                            world.Hurt(player, player.Health + 100000);
                            return "ok dungeon die";
                        case "close":
                            int closed = world.CloseEmptyDungeons();
                            return $"ok dungeon close {closed}";
                        // 묶음 5b: the chest's or shrine's button; the room's pack felled at once; the gate's next dungeon.
                        case "use":
                            return root.LocalClient.DungeonThingNear() != null && root.UseDungeon() ? "ok dungeon use" : "error dungeon use: no chest or shrine within reach";
                        case "kill":
                        {
                            var inRun = world.DungeonAt(player.Position) ?? throw new InvalidOperationException("not in a dungeon");
                            var standing = inRun.Layout.RoomAt(player.Position, 3);
                            int felled = 0;
                            foreach (var foe in world.Enemies.Where(e => !e.IsDead && world.DungeonAt(e.Position) == inRun
                                && (standing != null ? standing.Contains(e.Position, 6) : Vec2.Distance(e.Position, player.Position) < 16)).ToList())
                            {
                                foe.Health = 0;
                                felled++;
                            }
                            return $"ok dungeon kill {felled}";
                        }
                        case "open":
                        {
                            var nearestGate = world.Gates.Where(g => !g.Cellar).OrderBy(g => Vec2.Distance(g.Center, player.Position)).FirstOrDefault()
                                ?? throw new InvalidOperationException("no gate");
                            return words.Length > 2 && world.ChooseDungeon(nearestGate.Index, words[2]) ? $"ok dungeon open {words[2]} at gate {nearestGate.Index}"
                                : $"error dungeon open: no row '{(words.Length > 2 ? words[2] : "")}' in dungeons.csv";
                        }
                    }
                    return $"error dungeon {words[1]}: enter|leave|menu|die|close|use|kill|open";
                // The pacing director and the trap rooms (2026-11-22, 묶음 4b). "director": the player's pace; "director
                // <build|peak|relax|rest> [tension]": set as if it had come; "director ambush|raid": one now, where the player
                // stands (an ambush only in a narrow way: "goto narrow" first). "traps": the nearest trap room.
                // The standing layer (묶음 B0, Docs/BiomeRework.md 4-3·4-4): "depth" its state round the "scene depth" pen;
                // "depth at <tree|house|behind|front|inside|gate>" the player to that spot of it; "depth fade on|off" the
                // [설정] 물체 뒤 흐리게.
                case "depth":
                    if (words.Length == 1) return "depth " + DepthJson(root);
                    if (words[1] == "fade")
                    {
                        Settings.FadeBehind = words[2] == "on";
                        return $"ok depth fade {Settings.FadeBehind}";
                    }
                    if (words[1] == "at")
                    {
                        var (sx, sy) = DepthSpot(words[2]);
                        player.Position = TileMap.Center(_depthAnchor.X + sx, _depthAnchor.Y + sy);
                        player.Corrections++;
                        return $"ok depth at {words[2]} {_depthAnchor.X + sx},{_depthAnchor.Y + sy}";
                    }
                    return $"error depth: no '{words[1]}'";
                // The biomes' looks (묶음 B1a, Docs/BiomeRework.md 4-1·4-3): "biomes" the state round the "scene biomes" set
                // (the biome, its light colour and sound bed, the props standing there, decor, motes, critters, lamps);
                // "biomes at lamp" the player just south of the set's unlit lamp, facing it (a swing lights it); "biomes at
                // sac" the same before its spore sac; "biomes at cap" behind the giant cap; "biomes at grass" onto the nearest
                // swaying decor.
                case "biomes":
                    if (words.Length == 1) return "biomes " + BiomesJson(root);
                    if (words[1] == "at")
                    {
                        // 묶음 B2a: "crystal" before the ice cave's crystals, "urn" before the sand cave's urn (a swing breaks
                        // either), "pillar" behind the ice pillar and "ribs" behind the fossil ribs (their tops fade).
                        TileType wanted = words[2] == "sac" ? TileType.SporeSac : words[2] == "cap" ? TileType.GiantCap : words[2] == "crystal" ? TileType.IceCrystals
                            : words[2] == "urn" ? TileType.BrokenUrn : words[2] == "pillar" ? TileType.IcePillar : words[2] == "ribs" ? TileType.RibArch
                            // 묶음 B3a: "cluster" before the crystal cave's cluster and "clam" before the lake's giant clam (a
                            // swing picks either), "leaning" behind the leaning crystal (its top fades).
                            : words[2] == "cluster" ? TileType.CrystalCluster : words[2] == "clam" ? TileType.GiantClam : words[2] == "leaning" ? TileType.LeaningCrystal
                            // 묶음 B4a: "bush" before the lava zone's burning bush (a swing picks it) and "vine" before the
                            // abyss's twisted vine (a swing breaks it), "columns" behind the basalt columns and "shattered"
                            // behind the shattered pillar (their tops fade).
                            : words[2] == "bush" ? TileType.FireBush : words[2] == "vine" ? TileType.TwistedVine : words[2] == "columns" ? TileType.BasaltColumns
                            : words[2] == "shattered" ? TileType.ShatteredPillar
                            : TileType.UnlitLamp;
                        bool behind = wanted == TileType.GiantCap || wanted == TileType.IcePillar || wanted == TileType.RibArch || wanted == TileType.LeaningCrystal
                            || wanted == TileType.BasaltColumns || wanted == TileType.ShatteredPillar;
                        Vec2? spot = null;
                        if (words[2] == "grass")
                        {
                            var seen = root.LocalClient;
                            // With two open tiles east of it, so the step east goes through it rather than into a wall (2026-11-25: a
                            // crystal cave's tuft against a crystal stopped the step and nothing swayed).
                            spot = Nearest(world.Map, _biomesAnchor.X, _biomesAnchor.Y, (x, y) => Decor.Sways(Decor.On(world.Map, seen.Seed, seen.Biomes[x, y], x, y).Kind)
                                && !world.Map.IsSolid(x + 1, y) && !world.Map.IsSolid(x + 2, y));
                        }
                        else
                        {
                            var thing = Nearest(world.Map, _biomesAnchor.X, _biomesAnchor.Y, (x, y) => world.Map[x, y] == wanted && !world.Map.IsSolid(x, y + (behind ? 1 : -1)));
                            // Before it, or for the giant cap behind it (under its cap, which fades).
                            if (thing is Vec2 found) spot = found + new Vec2(0, behind ? 1 : -1);
                        }
                        if (spot == null) return $"error biomes at {words[2]}: none near";
                        player.Position = spot.Value;
                        player.Corrections++;
                        root.AimHeld = true;
                        root.HeldAim = new Vec2(0, 1);
                        return $"ok biomes at {words[2]} {TileMap.Cell(spot.Value.X)},{TileMap.Cell(spot.Value.Y)}";
                    }
                    return $"error biomes: no '{words[1]}'";
                // The places' looks by biome and the landmarks (묶음 B1c, Docs/BiomeRework.md): "places" the state round the
                // "scene places" set (the biome, each redrawn thing's look and its roof's alpha, the landmarks' tiles there,
                // how many landmarks the world has, what is under the player); "places at behind" behind the set's cottage
                // (its roof fades); "places at cap" onto a cap of the set's fairy ring (it is walked through); "places at
                // hut|frame|ring" before the nearest landmark of that kind the generator laid.
                case "places":
                    if (words.Length == 1) return "places " + PlacesJson(root);
                    if (words[1] == "at")
                    {
                        Vec2? spot = null;
                        if (words[2] == "behind") spot = TileMap.Center(_placesAnchor.X - 7, _placesAnchor.Y + 6);
                        else if (words[2] == "cap") spot = Nearest(world.Map, _placesAnchor.X, _placesAnchor.Y, (x, y) => world.Map[x, y] == TileType.RingCap);
                        // 묶음 B3a: onto the tile under the set's crystal arch (it is walked under).
                        else if (words[2] == "under") spot = Nearest(world.Map, _placesAnchor.X, _placesAnchor.Y, (x, y) => world.Map[x, y] == TileType.CrystalArch);
                        else
                        {
                            var kind = words[2] == "hut" ? BiomeLandmarkKind.MinerHut : words[2] == "frame" ? BiomeLandmarkKind.MineFrame
                                // 묶음 B2a: the ice cave's and the sand cave's.
                                : words[2] == "beast" ? BiomeLandmarkKind.FrozenBeast : words[2] == "ruin" ? BiomeLandmarkKind.IceRuin
                                : words[2] == "temple" ? BiomeLandmarkKind.TempleFront : words[2] == "skull" ? BiomeLandmarkKind.GiantSkull
                                // 묶음 B3a: the crystal cave's and the lake's.
                                : words[2] == "geode" ? BiomeLandmarkKind.GiantGeode : words[2] == "arch" ? BiomeLandmarkKind.CrystalArch
                                : words[2] == "boat" ? BiomeLandmarkKind.SunkenBoat : words[2] == "wheel" ? BiomeLandmarkKind.OldWheel
                                // 묶음 B4a: the lava zone's and the abyss's.
                                : words[2] == "chimney" ? BiomeLandmarkKind.FallenChimney : words[2] == "anvil" ? BiomeLandmarkKind.GiantAnvil
                                : words[2] == "gate" ? BiomeLandmarkKind.BrokenGate : words[2] == "altar" ? BiomeLandmarkKind.StarAltar : BiomeLandmarkKind.FairyRing;
                            var marks = root.HostGenerated?.BiomeLandmarks.Where(l => l.Kind == kind).ToList();
                            if (marks != null && marks.Count > 0)
                            {
                                var mark = marks.OrderBy(l => Vec2.Distance(TileMap.Center(l.StandX, l.StandY), player.Position)).First();
                                spot = TileMap.Center(mark.StandX, mark.StandY);
                            }
                        }
                        if (spot == null) return $"error places at {words[2]}: none";
                        player.Position = spot.Value;
                        player.Corrections++;
                        return $"ok places at {words[2]} {TileMap.Cell(spot.Value.X)},{TileMap.Cell(spot.Value.Y)}";
                    }
                    return $"error places: no '{words[1]}'";
                case "director":
                    if (words.Length == 1) return "director " + DirectorJson(root);
                    if (words[1] == "ambush") return world.Ambush(player) ? "ok director ambush" : "error director ambush: not in a narrow way with room before and behind";
                    if (words[1] == "timber") return world.TimberAmbush(player) ? "ok director timber" : "error director timber: not in a dirt cave way with timbers out of the light";
                    if (words[1] == "raid") return world.Raid(player) ? "ok director raid" : "error director raid: no room for a raid out of sight here";
                    var paceState = (PaceState)Enum.Parse(typeof(PaceState), words[1], ignoreCase: true);
                    world.SetPace(player, paceState, words.Length > 2 ? Float(words[2]) : paceState == PaceState.Peak ? World.PeakTension : 0);
                    return null;
                case "traps":
                    return "traps " + TrapsJson(root);
                // The minecarts, waystones and the wandering merchant (2026-11-22, 묶음 3c).
                case "travel":
                    return "travel " + TravelJson(root);
                case "mend":
                    // mend <line|all>: the line's broken end mended, as a player with five iron bars would.
                    foreach (var line in world.Lines.Where(l => words[1] == "all" || l.Index == Int(words[1]))) world.MendRail(line.Index);
                    return $"ok mend {world.FixedRails.Count()}/{world.Lines.Count}";
                case "stones":
                    // stones all: every waystone open to the player, as if they had touched each.
                    foreach (var stone in world.Stones) world.OpenStone(player, stone);
                    return $"ok stones {world.OpenStones(player).Count()}/{world.Stones.Count}";
                // Rumours instead of arrows, and slow rest (2026-11-22, 묶음 4c).
                case "talk":
                    if (words.Length > 1 && words[1] == "merchant")
                        return root.TalkMerchantNear() ? null : "error talk: no stall keeper in reach";
                    if (!root.TalkNear()) return "error talk: nobody of the story in reach";
                    return "talk " + new Json('{').Field("text", root.TalkText ?? "").Field("rumor", root.LastRumor ?? "").Close('}');
                case "clue":
                    return "clue " + ClueJson(root, world, player, words);
                case "rumors":
                    return "rumors " + RumorsJson(root);
                case "guidance":
                    Settings.Rumors = words[1] != "arrow";
                    return $"ok guidance {(Settings.Rumors ? "rumor" : "arrow")}";
                case "quickrest":
                    Settings.QuickRest = world.QuickRest = words[1] == "on";
                    return $"ok quickrest {world.QuickRest}";
                case "waypoints":
                    // The list of waypoints and waystones, as the button over one opens it.
                    return root.OpenWaypoints() ? "ok waypoints" : "error waypoints: no open waypoint or waystone within reach";
                case "room":
                    return "room " + RoomJson(root, RoomOf(root, words, 1));
                case "build":
                    var type = Tile(words[1]);
                    int bx = px + Int(words[2]), by = py + Int(words[3]);
                    world.Build(bx, by, type);
                    if (words.Length > 4)
                    {
                        var machine = world.MachineAt(bx, by);
                        if (machine != null) machine.Direction = Int(words[4]) & 3;
                    }
                    return null;
                case "fill":
                    int fx = px + Int(words[1]), fy = py + Int(words[2]);
                    var material = loot.FindMaterial(words[3]) ?? throw new ArgumentException($"no material '{words[3]}'");
                    int count = Int(words[4]);
                    var chest = world.ChestAt(fx, fy);
                    if (chest != null) chest.AddMaterial(material, count);
                    else
                    {
                        var machine = world.MachineAt(fx, fy) ?? throw new ArgumentException($"nothing to fill at {fx},{fy}");
                        machine.Input[material] = machine.Input.TryGetValue(material, out int had) ? had + count : count;
                    }
                    return null;
                case "look":
                    return "look " + Look(root, px + Int(words[1]), py + Int(words[2]));
                case "inventory":
                    return "inventory " + Inventory(player, root.LocalClient);
                case "attack":
                    root.HoldAttack = words[1] == "on";
                    if (words.Length > 3) root.HeldAim = new Vec2(Float(words[2]), Float(words[3]));
                    return null;
                case "face":
                    root.AimHeld = words[1] != "off";
                    if (root.AimHeld) root.HeldAim = new Vec2(Float(words[1]), Float(words[2]));
                    return null;
                case "skill":
                    return root.UseSkill(Int(words[1])) ? null : $"error skill {words[1]}: not ready";
                // The eight slots (2026-12-03): skillrow a|b shows that row of the bar (as [A→B] or the wheel does);
                // autoskill <id> on|off on the host; skillset save|load <1-3> on the host (load refused in a fight).
                case "skillrow":
                    Controls.SetSkillRow(words[1] == "b");
                    return null;
                case "autoskill":
                    var automatic = root.ClassSheet.Skills.FirstOrDefault(k => k.Id == words[1]) ?? throw new ArgumentException($"no skill '{words[1]}'");
                    return world.SetAutoSkill(player.Id, automatic, words.Length < 3 || words[2] != "off") ? null : $"error autoskill {words[1]}";
                case "skillset":
                    int set = Int(words[2]) - 1;
                    bool done = words[1] == "save" ? world.SaveSkillSet(player.Id, set) : world.LoadSkillSet(player.Id, set);
                    return done ? $"ok skillset {words[1]} {words[2]}" : $"error skillset {words[1]} {words[2]}";
                case "mechanic":
                    // mechanic <value>: the class's own rule's state set on the host (the checks fill it to see the dots).
                    player.MechanicValue = Math.Clamp(Int(words[1]), 0, player.Mechanic?.Max ?? 0);
                    return null;
                case "ultimate":
                    // ultimate: as T or its button does, through the client to the host; ultimate ready: its cooldown
                    // cleared on the host (the checks use it twice in a row).
                    if (words.Length > 1 && words[1] == "ready")
                    {
                        player.UltimateCooldown = 0;
                        return null;
                    }
                    return root.UseUltimate() ? null : "error ultimate: not ready";
                case "roll":
                    root.RollPressed = true;
                    return null;
                case "rollhit":
                    // rollhit <amount> <ticks>: a blow on the player that many host ticks into their next roll.
                    root.ArmRollHit(Float(words[1]), Int(words[2]));
                    return null;
                case "bag":
                    // The old bag tabs by name (Docs/UiRework.md 4-7 입구를 옮긴다): 장비·재료·제작·상자·상인 in the bag,
                    // 스킬·특성·캐릭터·일지 (and 지도) as their own screens. "bag off" shuts whichever of them is up.
                    if (words[1] == "on" || words[1] == "off") root.BagOpen = words[1] == "on";
                    // bag filter <전체|장비|재료|먹을것|놓을것>: the bag's kind chip (U6).
                    else if (words[1] == "filter") return root.SetBagFilter(words[2]) ? null : $"error bag filter: no chip '{words[2]}'";
                    // bag move <from> <to>: a slot's thing to another slot (0 first), as a drag would.
                    else if (words[1] == "move") root.MoveBagSlot(Int(words[2]), Int(words[3]));
                    else root.ShowBag(words[1]);
                    return null;
                case "shop":
                    // shop drop buy|sell <id>: as a drag let go in the shop window, by the same rule and command.
                    if (words.Length < 4 || words[1] != "drop" || (words[2] != "buy" && words[2] != "sell")) return "error shop: shop drop buy|sell <id>";
                    return root.ShopDrop(words[2] == "buy", words[3]) is string refused ? $"refused {refused}" : "ok";
                case "tracker":
                    // tracker fold|unfold: the goal list folded by hand or not ([목표 접기], U7).
                    GameRoot.TrackerFoldedByHand = words[1] == "fold";
                    return null;
                case "codex":
                    // codex monsters|bosses|items | codex <kind>:<id>: the journal on that list or page of the codex.
                    return root.ShowCodex(words[1]) ? null : $"error codex: no page '{words[1]}'";
                case "screen":
                    // screen <가방|스킬|특성|캐릭터|생활|일지|지도|off|hub>: a screen by its name (U2), none, or the touch hub.
                    if (words[1] == "off" || words[1] == "none") root.ShowScreen(GameScreen.None);
                    else if (words[1] == "hub" || words[1] == ScreenStack.HubButton) root.ShowHub(true);
                    // The journal's sections by name (U5: 목표 이야기 소문 도감 업적) open the journal on that one.
                    else if (Array.IndexOf(InventoryWindow.JournalNames, words[1]) is int section && section >= 0) root.ShowJournal((InventoryWindow.JournalSection)section);
                    else if (ScreenStack.FromName(words[1]) is var screen && screen != GameScreen.None) root.ShowScreen(screen);
                    else return $"error screen: no screen '{words[1]}'";
                    return null;
                default:
                    return $"error {words[0]}: no such command";
            }
        }

        static TileType Tile(string name) => (TileType)Enum.Parse(typeof(TileType), name, ignoreCase: true);

        static ConsumableDefinition Consumable(LootData loot, string id) =>
            loot.Consumables.FirstOrDefault(c => c.Id == id) ?? throw new ArgumentException($"no consumable '{id}'");

        static Item Plain(LootData loot, string id, Rarity rarity, int sockets)
        {
            var itemBase = loot.FindBase(id) ?? throw new ArgumentException($"no item base '{id}'");
            var implicits = itemBase.Implicits.Select(r => new Modifier(r.Stat, r.Kind, r.Max, r.Tags)).ToList();
            return new Item(itemBase, itemBase.Level, rarity, implicits, Array.Empty<ItemAffix>(), sockets);
        }

        // Things on the ground a step ahead of the player, to walk onto or be picked up.
        static void Drop(GameRoot root, string[] words)
        {
            var world = root.HostWorld;
            var player = root.HostPlayer;
            var loot = root.LootSheet;
            var at = player.Position + new Vec2(0.6f, 0);
            switch (words[1])
            {
                case "item":
                    var rarity = words.Length > 3 ? (Rarity)Enum.Parse(typeof(Rarity), words[3], ignoreCase: true) : Rarity.Rare;
                    world.DropItem(Plain(loot, words[2], rarity, words.Length > 4 ? Int(words[4]) : 0), at);
                    break;
                case "rune":
                    world.DropRune(new LootGenerator(loot).RollRune(1, new GameRandom(5)), at);
                    break;
                case "potion":
                    world.DropConsumable(Consumable(loot, words[2]), at);
                    break;
                case "material":
                    world.DropMaterial(loot.FindMaterial(words[2]) ?? throw new ArgumentException($"no material '{words[2]}'"), at);
                    break;
                default:
                    throw new ArgumentException($"no drop '{words[1]}'");
            }
        }

        internal static bool Walkable(TileMap map, int x, int y) =>
            map.InBounds(x, y) && !map.IsSolid(x, y) && map[x, y] != TileType.Water && map[x, y] != TileType.Lava;

        // Moves the player, as recalling does. To a boss's arena (beside it, so it wakes), into a biome (the open
        // floor in it nearest the spawn), onto the nearest tile of a type, or beside it facing it ("near").
        static string Goto(GameRoot root, string[] words)
        {
            var world = root.HostWorld;
            var player = root.HostPlayer;
            var map = world.Map;
            int px = TileMap.Cell(player.Position.X), py = TileMap.Cell(player.Position.Y);
            Vec2 to;
            // A boss that sleeps on a gimmick (BE3·BE4) woken once its player stands by it, as if its gimmick were done,
            // so a fight's scene needs no puzzle first ("bosses hold" keeps it asleep; the gimmick scene uses goto arena).
            Boss wakeThere = null;
            switch (words[1])
            {
                case "spawn":
                    to = world.Spawn;
                    break;
                // A room of a role (2026-11-21, Docs/WorldRework.md 방의 역할): the tile the generator keeps walked to
                // (its middle, or outside the door of the chunk on its middle).
                case "room":
                    var room = RoomOf(root, words, 2);
                    to = TileMap.Center(room.AnchorX, room.AnchorY);
                    break;
                // Beside a thing to find (2026-11-22, 묶음 3a): "poi <camp|shrine|chest|cart|treasure|hidden|locked|trap> [n]
                // [tiles]": the nth nearest that still gives (a camp always), on open floor in its reach, or that many
                // tiles off on the spawn's side (to see its signal from afar). A hidden or locked room's chest is reached
                // only once its wall is dug: "crack" and "lock" stand before the wall.
                case "poi":
                    var (thing, room0) = PoiOf(root, words);
                    float off = words.Length > 4 ? float.Parse(words[4], System.Globalization.CultureInfo.InvariantCulture) : 0;
                    if (off > 0)
                    {
                        var away = (world.Spawn - thing.Center).LengthSquared > 1e-4f ? (world.Spawn - thing.Center).Normalized : new Vec2(-1, 0);
                        var far = thing.Center + away * off;
                        to = Nearest(map, TileMap.Cell(far.X), TileMap.Cell(far.Y), (x, y) => Walkable(map, x, y) && !Game.Core.Collision.Overlaps(map, TileMap.Center(x, y), World.PlayerRadius))
                            ?? throw new InvalidOperationException("no floor that far from it");
                    }
                    else
                    {
                        to = Nearest(map, thing.X, thing.Y, (x, y) => Walkable(map, x, y) && !Game.Core.Collision.Overlaps(map, TileMap.Center(x, y), World.PlayerRadius)
                                && Vec2.Distance(TileMap.Center(x, y), thing.Center) <= World.PoiReach - 0.3f)
                            ?? TileMap.Center(room0.AnchorX, room0.AnchorY);
                    }
                    break;
                // In a narrow way where an ambush comes (묶음 4b): "narrow [n]", the middle of the nth nearest way two tiles
                // wide or less and long enough, out of the places the director leaves alone, facing along it.
                // The middle of a dirt cave way three wide where the timber ambush can come (B1b).
                case "timber":
                {
                    int nthTimber = words.Length > 2 ? Int(words[2]) : 0;
                    var graph = root.HostGenerated?.Rooms ?? throw new InvalidOperationException("not a world of rooms");
                    var was = player.Position;
                    var found = graph.Edges.Where(e => e.Kind == RoomEdgeKind.Way && e.Width > World.AmbushWidth && e.Path != null && e.Path.Count >= 20)
                        .Select(e => (Edge: e, Middle: e.Path[e.Path.Count / 2]))
                        .Where(w => Walkable(map, w.Middle.X, w.Middle.Y) && !Game.Core.Collision.Overlaps(map, TileMap.Center(w.Middle.X, w.Middle.Y), World.PlayerRadius))
                        .OrderBy(w => Vec2.Distance(TileMap.Center(w.Middle.X, w.Middle.Y), was))
                        .Where(w =>
                        {
                            player.Position = TileMap.Center(w.Middle.X, w.Middle.Y);
                            bool fits = !world.LeftAlone(player) && world.TimberWayAt(player.Position) != null && !world.FearsLight(player.Position);
                            player.Position = was;
                            return fits;
                        }).Skip(nthTimber).FirstOrDefault();
                    if (found.Edge == null) throw new InvalidOperationException($"no dirt cave way {nthTimber}");
                    to = TileMap.Center(found.Middle.X, found.Middle.Y);
                    var onward = found.Edge.Path[found.Edge.Path.Count / 2 + 1];
                    root.AimHeld = true;
                    root.HeldAim = new Vec2(onward.X - found.Middle.X, onward.Y - found.Middle.Y);
                    break;
                }
                // Beside the nearest grown harvest prop (version 9, Docs/Harvest.md), "harvest [n]", on open floor below or
                // above it, facing it.
                case "harvest":
                {
                    int nthProp = words.Length > 2 ? Int(words[2]) : 0;
                    var here = player.Position;
                    var props = new List<(int X, int Y, int Dy)>();
                    int reachTiles = 60;
                    for (int y = Math.Max(1, TileMap.Cell(here.Y) - reachTiles); y < Math.Min(map.Height - 1, TileMap.Cell(here.Y) + reachTiles); y++)
                        for (int x = Math.Max(1, TileMap.Cell(here.X) - reachTiles); x < Math.Min(map.Width - 1, TileMap.Cell(here.X) + reachTiles); x++)
                        {
                            if (!HarvestProps.IsGrown(map[x, y])) continue;
                            // From above first: the prop is drawn in front of the player, not hidden behind them.
                            if (map[x, y + 1] == TileType.Floor) props.Add((x, y, 1));
                            else if (map[x, y - 1] == TileType.Floor) props.Add((x, y, -1));
                        }
                    var prop = props.OrderBy(p => Vec2.Distance(TileMap.Center(p.X, p.Y), here)).Skip(nthProp).FirstOrDefault();
                    if (prop == default) throw new InvalidOperationException("no harvest prop near: a world of version 9 has them");
                    to = TileMap.Center(prop.X, prop.Y + prop.Dy);
                    root.AimHeld = true;
                    root.HeldAim = new Vec2(0, -prop.Dy);
                    break;
                }
                // In the nth site where the stars fell (LC2, World.Starfall.cs; "scene starfall" makes them fall first), or
                // where the great star did (LC7, "scene greatstar"): on open floor near its middle.
                case "starfall":
                case "greatstar":
                {
                    int nthSite = words.Length > 2 ? Int(words[2]) : 0;
                    var fallenSite = (words[1] == "greatstar" ? world.GreatStarRooms : world.StarfallRooms).Skip(nthSite).FirstOrDefault()
                        ?? throw new InvalidOperationException($"no {words[1]} site {nthSite}: a world of rooms has them");
                    to = Nearest(map, fallenSite.X, fallenSite.Y, (x, y) => Walkable(map, x, y) && !Game.Core.Collision.Overlaps(map, TileMap.Center(x, y), World.PlayerRadius))
                        ?? fallenSite.Center;
                    break;
                }
                // Just outside the nth nearest hunting ground (version 8, Docs/HuntingGrounds.md), on its spawn side.
                case "hunt":
                {
                    int nthHunt = words.Length > 2 ? Int(words[2]) : 0;
                    var ground = world.HuntingGrounds.OrderBy(g => Vec2.Distance(g.Center, player.Position)).Skip(nthHunt).FirstOrDefault()
                        ?? throw new InvalidOperationException("no hunting ground: a world of version 8 has them");
                    var side = (world.Spawn - ground.Center).LengthSquared > 1e-4f ? (world.Spawn - ground.Center).Normalized : new Vec2(0, 1);
                    var rim = ground.Center + side * (ground.Radius / 2f);
                    to = Nearest(map, TileMap.Cell(rim.X), TileMap.Cell(rim.Y), (x, y) => Walkable(map, x, y) && !Game.Core.Collision.Overlaps(map, TileMap.Center(x, y), World.PlayerRadius))
                        ?? ground.Center;
                    break;
                }
                case "narrow":
                    int nthWay = words.Length > 2 ? Int(words[2]) : 0;
                    var ways = root.HostGenerated?.Rooms ?? throw new InvalidOperationException("not a world of rooms");
                    var narrowAt = ways.Edges.Where(e => e.Kind == RoomEdgeKind.Way && e.Width <= World.AmbushWidth && e.Path != null && e.Path.Count >= 24)
                        .Select(e => (Edge: e, Middle: e.Path[e.Path.Count / 2]))
                        .Where(w => Walkable(map, w.Middle.X, w.Middle.Y) && !Game.Core.Collision.Overlaps(map, TileMap.Center(w.Middle.X, w.Middle.Y), World.PlayerRadius))
                        .OrderBy(w => Vec2.Distance(TileMap.Center(w.Middle.X, w.Middle.Y), player.Position))
                        .Where(w =>
                        {
                            var was = player.Position;
                            player.Position = TileMap.Center(w.Middle.X, w.Middle.Y);
                            bool alone = world.LeftAlone(player);
                            player.Position = was;
                            return !alone;
                        }).Skip(nthWay).FirstOrDefault();
                    if (narrowAt.Edge == null) throw new InvalidOperationException($"no narrow way {nthWay}");
                    to = TileMap.Center(narrowAt.Middle.X, narrowAt.Middle.Y);
                    var next = narrowAt.Edge.Path[narrowAt.Edge.Path.Count / 2 + 1];
                    root.AimHeld = true;
                    root.HeldAim = new Vec2(next.X - narrowAt.Middle.X, next.Y - narrowAt.Middle.Y);
                    break;
                // Before the crack of a hidden room in the rock, or the obsidian or void wall of a locked room, facing it
                // (묶음 3b): "crack [n]", "lock [n]".
                // Beside a minecart station (3c): "station [broken|fixed] [n]": the nth nearest, or the nth nearest broken end
                // of a line not mended, or a station of a mended line; on the rails beside its cart.
                case "station":
                    string state = words.Length > 2 && (words[2] == "broken" || words[2] == "fixed") ? words[2] : "any";
                    int nthStation = words.Length > (state == "any" ? 2 : 3) ? Int(words[state == "any" ? 2 : 3]) : 0;
                    var station = world.Lines.SelectMany(l => new[] { (l, world.Pois[l.StationA]), (l, world.Pois[l.StationB]) })
                        .Where(s => state == "any" || state == "broken" && !world.RailFixed(s.l.Index) && s.Item2.Index == s.l.Broken
                            || state == "fixed" && world.RailFixed(s.l.Index))
                        .OrderBy(s => Vec2.Distance(s.Item2.Center, player.Position)).Skip(nthStation).Select(s => s.Item2).FirstOrDefault()
                        ?? throw new InvalidOperationException($"no {state} station {nthStation}");
                    to = Nearest(map, station.X, station.Y, (x, y) => Walkable(map, x, y) && !Game.Core.Collision.Overlaps(map, TileMap.Center(x, y), World.PlayerRadius)
                            && Vec2.Distance(TileMap.Center(x, y), station.Center) is float d && d >= 0.9f && d <= World.PoiReach - 0.4f)
                        ?? station.Center;
                    break;
                // On the nth nearest dungeon gate (묶음 5a): "gate [n]", on the floor between its posts.
                // "gate <dungeon id>" (B1c): the nearest gate leading to that row of dungeons.csv. By number neither a boss's
                // lair nor a gate this player is not shown (DungeonGate.ShownTo): there is no button to press at those.
                case "gate":
                    bool byNumber = words.Length <= 2 || int.TryParse(words[2], out _);
                    int nthGate = byNumber && words.Length > 2 ? Int(words[2]) : 0;
                    var gate = world.Gates.Where(g => !g.Cellar && (byNumber ? g.Lair == null && g.ShownTo(player.StoryChoices) : world.DungeonFor(g)?.Id == words[2]))
                        .OrderBy(g => Vec2.Distance(g.Center, player.Position)).Skip(nthGate).FirstOrDefault()
                        ?? throw new InvalidOperationException($"no gate {(byNumber ? nthGate.ToString() : words[2])}: not a world of rooms, or no gate room");
                    to = Game.Core.Collision.Resolve(map, gate.Center, World.PlayerRadius);
                    break;
                // Beside the nth nearest camp trapdoor (B1c), south of it (it stands, solid), within its button's reach.
                case "trapdoor":
                {
                    int nthDoor = words.Length > 2 ? Int(words[2]) : 0;
                    var trapdoor = world.Gates.Where(g => g.Cellar).OrderBy(g => Vec2.Distance(g.Center, player.Position)).Skip(nthDoor).FirstOrDefault()
                        ?? throw new InvalidOperationException($"no camp trapdoor {nthDoor}: a world of version 3 has them");
                    to = Nearest(map, trapdoor.X, trapdoor.Y - 1, (x, y) => Walkable(map, x, y) && !Game.Core.Collision.Overlaps(map, TileMap.Center(x, y), World.PlayerRadius)
                        && Vec2.Distance(TileMap.Center(x, y), trapdoor.Center) <= World.GateReach - 0.5f) ?? trapdoor.Center;
                    break;
                }
                // At the edge of the nth nearest lair (B1c), on the side nearest the player, outside the mid-boss's reach.
                case "lair":
                {
                    int nthLair = words.Length > 2 ? Int(words[2]) : 0;
                    var lair = world.Rooms?.Lairs.Select(i => world.Rooms.Nodes[i]).OrderBy(r => Vec2.Distance(r.Center, player.Position)).Skip(nthLair).FirstOrDefault()
                        ?? throw new InvalidOperationException($"no lair {nthLair}: a world of version 3 has them");
                    var away = player.Position - lair.Center;
                    var rim = lair.Center + (away.LengthSquared > 1e-4f ? away.Normalized : new Vec2(0, -1)) * (lair.Radius + 2);
                    to = Game.Core.Collision.Resolve(map, rim, World.PlayerRadius);
                    break;
                }
                // In the dungeon the player is in, by a door out (its nth: 0 the entrance's, 1 the end's) or at its far end.
                case "exit":
                    var inside = world.DungeonAt(player.Position) ?? throw new InvalidOperationException("not in a dungeon");
                    int nthExit = words.Length > 2 ? Int(words[2]) : 0;
                    var door = inside.Layout.Exits[Math.Min(nthExit, inside.Layout.Exits.Count - 1)];
                    to = TileMap.Center(door.X, door.Y);
                    break;
                // In the dungeon (묶음 5b): just inside a room of the letter, on the side it is entered from; by the end chest;
                // by the rest room's shortcut stone.
                case "droom":
                {
                    var run = world.DungeonAt(player.Position) ?? throw new InvalidOperationException("not in a dungeon");
                    char letter = words.Length > 2 && words[2].Length == 1 ? char.ToUpperInvariant(words[2][0]) : 'C';
                    int nthRoom = words.Length > 3 ? Int(words[3]) : 0;
                    var droom = run.Layout.Nodes.Where(n => n.Letter == letter).Skip(nthRoom).FirstOrDefault()
                        ?? throw new InvalidOperationException($"no room {letter} {nthRoom}");
                    var from = droom.Parent >= 0 ? run.Layout.Nodes[droom.Parent].Center : droom.Center + new Vec2(0, -1);
                    var side = from - droom.Center;
                    side = Math.Abs(side.X) > Math.Abs(side.Y) ? new Vec2(Math.Sign(side.X), 0) : new Vec2(0, Math.Sign(side.Y));
                    var spot = droom.Center + new Vec2(side.X * (droom.Box.W / 2f - 1.5f), side.Y * (droom.Box.H / 2f - 1.5f));
                    to = Game.Core.Collision.Resolve(map, spot, World.PlayerRadius);
                    break;
                }
                case "chest":
                {
                    var run = world.DungeonAt(player.Position) ?? throw new InvalidOperationException("not in a dungeon");
                    var chest = run.Layout.Things.First(t => t.End);
                    to = Nearest(map, chest.X, chest.Y - 1, (x, y) => Walkable(map, x, y) && !Game.Core.Collision.Overlaps(map, TileMap.Center(x, y), World.PlayerRadius)
                        && Vec2.Distance(TileMap.Center(x, y), chest.Center) <= World.PoiReach - 0.4f) ?? chest.Center;
                    break;
                }
                case "stone":
                {
                    var run = world.DungeonAt(player.Position) ?? throw new InvalidOperationException("not in a dungeon");
                    var (stoneX, stoneY) = run.Layout.ShortcutTo ?? throw new InvalidOperationException("no shortcut in this dungeon");
                    to = Nearest(map, stoneX, stoneY, (x, y) => Walkable(map, x, y) && !Game.Core.Collision.Overlaps(map, TileMap.Center(x, y), World.PlayerRadius)
                        && Vec2.Distance(TileMap.Center(x, y), TileMap.Center(stoneX, stoneY)) <= World.StoneReach - 0.2f) ?? TileMap.Center(stoneX, stoneY);
                    break;
                }
                case "far":
                    var deep = world.DungeonAt(player.Position) ?? throw new InvalidOperationException("not in a dungeon");
                    var last = deep.Layout.Rooms[deep.Layout.Rooms.Count - 1];
                    to = TileMap.Center(last.Left + last.W / 2, last.Bottom + last.H / 2);
                    break;
                // Below the wandering merchant's stall, facing it (3c).
                case "wanderer":
                    var stall = world.WandererAt ?? throw new InvalidOperationException("no wandering merchant (no camps)");
                    to = Nearest(map, stall.X, stall.Y - 1, (x, y) => Walkable(map, x, y) && !Game.Core.Collision.Overlaps(map, TileMap.Center(x, y), World.PlayerRadius))
                        ?? throw new InvalidOperationException("nowhere to stand by the wandering merchant");
                    root.AimHeld = true;
                    root.HeldAim = new Vec2(stall.X + 0.5f - to.X, stall.Y + 0.5f - to.Y);
                    break;
                case "crack":
                case "lock":
                    int which = words.Length > 2 ? int.Parse(words[2]) : 0;
                    var generated = root.HostGenerated?.Rooms ?? throw new InvalidOperationException("not a world of rooms");
                    var walls = words[1] == "crack"
                        ? generated.Nodes.Where(n => n.Buried).Select(n => (n, Wall: Faced(map, n.AnchorX, n.AnchorY, t => t == TileType.CrackedWall)))
                        : generated.Nodes.Where(n => n.Role == RoomRole.Locked && n.Box != null).Select(n => (n, Wall: LockOf(map, n)));
                    var picked = walls.Where(w => w.Wall != null).OrderBy(w => Vec2.Distance(w.n.Center, player.Position)).Skip(which).FirstOrDefault();
                    if (picked.n == null) throw new InvalidOperationException($"no {words[1]} {which}");
                    var ((wx, wy), (sx, sy)) = picked.Wall.Value;
                    to = TileMap.Center(sx, sy);
                    root.AimHeld = true;
                    root.HeldAim = new Vec2(wx - sx, wy - sy);
                    break;
                // Beside the nearest pack out in the world (2026-11-22, Docs/WorldRework.md 묶음 2-1): three tiles
                // past the one of it furthest from the others' middle, so the rest stand further off than they see.
                case "pack":
                    var pack = world.Packs.Where(k => k.Active && world.MembersOf(k).Any()).OrderBy(k => Vec2.Distance(k.Home, player.Position)).FirstOrDefault()
                        ?? throw new InvalidOperationException("no pack out (goto room pack first)");
                    var members = world.MembersOf(pack).ToList();
                    var middle = members.Aggregate(Vec2.Zero, (sum, m) => sum + m.Position) / members.Count;
                    var edge = members.OrderByDescending(m => Vec2.Distance(m.Position, middle)).First();
                    var outward = (edge.Position - middle).LengthSquared > 1e-4f ? (edge.Position - middle).Normalized : new Vec2(1, 0);
                    int ex = TileMap.Cell(edge.Position.X + outward.X * 3), ey = TileMap.Cell(edge.Position.Y + outward.Y * 3);
                    to = Nearest(map, ex, ey, (x, y) => Walkable(map, x, y) && !Game.Core.Collision.Overlaps(map, TileMap.Center(x, y), World.PlayerRadius))
                        ?? throw new InvalidOperationException("no floor beside the pack");
                    break;
                // Five tiles from the nearest elite out in the world, on the player's side of it (2026-11-22, 묶음 2-2).
                case "elite":
                    var elite = world.Enemies.Where(e => e.Elite != EliteRank.None && !e.IsDead).OrderBy(e => Vec2.Distance(e.Position, player.Position)).FirstOrDefault()
                        ?? throw new InvalidOperationException("no elite out (goto room elite first)");
                    var back = (player.Position - elite.Position).LengthSquared > 1e-4f ? (player.Position - elite.Position).Normalized : new Vec2(-1, 0);
                    int lx = TileMap.Cell(elite.Position.X + back.X * 5), ly = TileMap.Cell(elite.Position.Y + back.Y * 5);
                    to = Nearest(map, lx, ly, (x, y) => Walkable(map, x, y) && !Game.Core.Collision.Overlaps(map, TileMap.Center(x, y), World.PlayerRadius))
                        ?? throw new InvalidOperationException("no floor before the elite");
                    break;
                // Along a road of a world of rooms (2026-11-22, Docs/WorldRework.md 묶음 1c), or before a by-way's
                // cracked wall.
                case "road":
                case "byway":
                    var routes = root.HostGenerated?.Roads.Where(r => r.Kind == (words[1] == "road" ? RoadKind.Road : RoadKind.Link)).ToList();
                    int nth = words.Length > 2 ? int.Parse(words[2]) : 0;
                    if (routes == null || nth >= routes.Count) throw new InvalidOperationException($"no {words[1]} {nth}");
                    var route = routes[nth];
                    int at = words[1] == "road"
                        ? Math.Min(route.Tiles.Count - 1, route.Tiles.Count * (words.Length > 3 ? int.Parse(words[3]) : 50) / 100)
                        : route.Cracked is (int cx, int cy) ? Math.Max(0, route.Tiles.ToList().FindIndex(t => t.X == cx && t.Y == cy) - 4) : route.Tiles.Count / 2;
                    var (roadX, roadY) = route.Tiles[Math.Max(0, at)];
                    to = Nearest(map, roadX, roadY, (x, y) => Walkable(map, x, y)) ?? throw new InvalidOperationException("no floor by the road");
                    break;
                // A place of the story (Docs/Story.md), just below its waypoint; or beside one of its people.
                case "place":
                    var site = world.Places.FirstOrDefault(p => p.Definition.Id == words[2]) ?? throw new ArgumentException($"no place '{words[2]}'");
                    to = TileMap.Center(site.X, site.Y - 2);
                    break;
                // A town's market square or royal court (version 11 sets them off the middle, Docs/TownLayout.md): "market|court <place>".
                case "market":
                case "court":
                    var town = world.Places.FirstOrDefault(p => p.Definition.Id == words[2]) ?? throw new ArgumentException($"no place '{words[2]}'");
                    var (townX, townY) = words[1] == "market" ? town.Market : town.Court;
                    to = Nearest(map, townX, townY - 2, (x, y) => Walkable(map, x, y)) ?? TileMap.Center(townX, townY);
                    break;
                // Beside the first signpost of the roads (GeneratedWorld.Signposts), on the road side.
                case "signpost":
                    var signs = root.LocalClient?.Signposts;
                    if (signs == null || signs.Count == 0) throw new InvalidOperationException("no road signposts");
                    var (signX, signY, _) = signs[0];
                    var road = new[] { (0, -1), (1, 0), (-1, 0), (0, 1) }.FirstOrDefault(s => map.InBounds(signX + s.Item1, signY + s.Item2) && Structures.IsWay(map[signX + s.Item1, signY + s.Item2]));
                    to = TileMap.Center(signX + road.Item1, signY + road.Item2);
                    break;
                case "person":
                    var standing = world.Places.SelectMany(p => p.PeopleAt(world.Clock, world.DayMinutes, player.StoryChoices)).FirstOrDefault(p => p.Character.Id == words[2]);
                    if (standing.Character == null) throw new ArgumentException($"no person '{words[2]}' in the story");
                    to = standing.At + new Vec2(0, -1);
                    break;
                // A few steps from the spot a side quest taken sends to look at, or onto it ("goto questspot on").
                case "questspot":
                    to = (LookSpot(root.LocalClient) ?? throw new ArgumentException("no quest taken sends to look at a spot")) + new Vec2(0, words.Length > 2 ? -0.6f : -3);
                    break;
                // Before the first thing that a side quest done has left in its place.
                case "questkept":
                    var kept = Quests.Left(root.LocalClient.Story, player.Quests).FirstOrDefault() ?? throw new ArgumentException("no quest has left anything");
                    var keptAt = root.LocalClient.SpotOf(kept).Value;
                    to = Nearest(map, TileMap.Cell(keptAt.X), TileMap.Cell(keptAt.Y) - 2, (x, y) => Walkable(map, x, y)) ?? keptAt;
                    break;
                // Beside someone of a grown town of that kind (townsfolk.csv id, its place), one saying a word now and for two
                // seconds yet when there is one, to see it over their head.
                case "townsfolk":
                    var home = world.Places.FirstOrDefault(p => p.Definition.Id == words[3]) ?? throw new ArgumentException($"no place '{words[3]}'");
                    var folk = Townsfolk.Of(home, map, root.LocalClient.Story.Townsfolk, root.LocalClient.Seed).Where(p => p.Kind.Id == words[2]).ToList();
                    if (folk.Count == 0) throw new ArgumentException($"no '{words[2]}' in '{words[3]}'");
                    var past = root.LocalClient.Past;
                    var saying = folk.FirstOrDefault(p => p.SaysAt(world.Clock, past).Length > 0 && p.SaysAt(world.Clock + 2 * World.TicksPerSecond, past).Length > 0) ?? folk[0];
                    var folkAt = saying.At(world.Clock, world.DayMinutes);
                    to = Nearest(map, TileMap.Cell(folkAt.X), TileMap.Cell(folkAt.Y) - 2, (x, y) => Walkable(map, x, y)) ?? throw new InvalidOperationException("no floor by them");
                    break;
                case "boss":
                    var boss = (world.Bosses.FirstOrDefault(b => b.Definition.Id == words[2]) ?? world.OpenLairOf(words[2])) ?? throw new ArgumentException($"no boss '{words[2]}' standing");
                    // Out of an ambusher's reach (A3), or it would rise before the scene is set.
                    // The antlion's funnel drags one at its middle in: stood off as far as an ambusher's reach.
                    int before = boss.Definition.Arena?.Wake == BossWake.Ambush || boss.Arena.Form == ArenaForm.Funnel ? (int)MathF.Ceiling(World.AmbushReach + boss.Definition.Radius + 1.5f) : 4;
                    to = Nearest(map, TileMap.Cell(boss.Home.X), TileMap.Cell(boss.Home.Y) - before, (x, y) => Walkable(map, x, y))
                        ?? throw new InvalidOperationException("no floor in the arena");
                    if (boss.Definition.Arena?.Wake == BossWake.Gimmick && !world.BossesHold) wakeThere = boss;
                    break;
                // goto callspot <id>: by a felled boss's empty place, in reach of [부르기] (BE5).
                case "callspot":
                    var callSpot = world.CallSpots.FirstOrDefault(s => s.Definition.Id == words[2]) ?? throw new ArgumentException($"no empty place of '{words[2]}'");
                    to = Nearest(map, TileMap.Cell(callSpot.Home.X), TileMap.Cell(callSpot.Home.Y) - 2, (x, y) => Walkable(map, x, y))
                        ?? throw new InvalidOperationException("no floor in the arena");
                    break;
                // Beside the door to a boss's lair in its field arena (A4).
                case "lairdoor":
                    var lairGate = world.Gates.FirstOrDefault(g => g.Lair?.Id == words[2]) ?? throw new ArgumentException($"no lair of '{words[2]}'");
                    to = Nearest(map, lairGate.X, lairGate.Y - 1, (x, y) => Walkable(map, x, y)) ?? throw new InvalidOperationException("no floor by the door");
                    break;
                // The middle of a boss's arena, to look at how it is dressed (with "bosses hold", or it wakes).
                case "arena":
                    var keeper = (world.Bosses.FirstOrDefault(b => b.Definition.Id == words[2]) ?? world.OpenLairOf(words[2])) ?? throw new ArgumentException($"no boss '{words[2]}' standing");
                    to = Nearest(map, TileMap.Cell(keeper.Home.X), TileMap.Cell(keeper.Home.Y) - 2, (x, y) => Walkable(map, x, y))
                        ?? throw new InvalidOperationException("no floor in the arena");
                    // goto arena <id> edge: just inside its lower rim, where the fog wall of a fight stands (BE7).
                    if (words.Length > 3 && words[3] == "edge")
                    {
                        var rim = keeper.Arena.Beyond(new Vec2(0, -1), -1.5f);
                        to = Nearest(map, TileMap.Cell(rim.X), TileMap.Cell(rim.Y), (x, y) => Walkable(map, x, y) && keeper.Arena.Holds(new Vec2(x + 0.5f, y + 0.5f), 0)) ?? to;
                    }
                    break;
                // goto gimmick <n>: onto the nth thing of the nearest sleeping boss's gimmick step (BE2): the one nth in its
                // order for an ordered step, else the nth standing; beside it for a lamp, a bell or a wedge, on a plate.
                case "gimmick":
                    var gimmickThings = world.Props.Where(p => p.Wakes && p.Owner > 0).OrderBy(p => Vec2.Distance(p.Position, player.Position)).ToList();
                    var gimmickNear = gimmickThings.FirstOrDefault() ?? throw new InvalidOperationException("no gimmick standing");
                    gimmickThings = gimmickThings.Where(p => p.Owner == gimmickNear.Owner).OrderBy(p => p.Id).ToList();
                    int gimmickNth = words.Length > 2 ? (int)Float(words[2]) : 1;
                    var gimmickThing = gimmickThings.FirstOrDefault(p => p.Order == gimmickNth) ?? (gimmickNth >= 1 && gimmickNth <= gimmickThings.Count ? gimmickThings[gimmickNth - 1] : throw new ArgumentException($"no thing {gimmickNth} of {gimmickThings.Count}"));
                    to = gimmickThing.Kind == PropKind.Plate ? gimmickThing.Position : gimmickThing.Position + new Vec2(0, -(gimmickThing.Radius + 0.6f));
                    break;
                // goto holdplate <n>: onto the nth plate that stops a hand of the clock while stood on (EB3, World.BossSweep).
                case "holdplate":
                    var holds = world.Props.Where(p => p.Kind == PropKind.Plate && !p.Wakes).OrderBy(p => p.Id).ToList();
                    int holdNth = words.Length > 2 ? (int)Float(words[2]) : 1;
                    if (holdNth < 1 || holdNth > holds.Count) throw new InvalidOperationException($"no plate {holdNth} that holds a hand ({holds.Count})");
                    to = holds[holdNth - 1].Position;
                    break;
                // goto ring: onto the turning ring round the clock's face (EB3, World.BossBelt), at its lower middle.
                case "ring":
                    var ringBoss = world.Bosses.FirstOrDefault(b => b.Arena.Form == ArenaForm.Dial) ?? throw new InvalidOperationException("no clock's hall");
                    to = ringBoss.Home + new Vec2(0, -(World.BeltInner + World.BeltOuter) / 2);
                    break;
                // goto isle <n>: onto the nth isle still standing over the void (EB6, World.IslesOf): 0 the middle one, then the
                // outer ones from the way in round to the left.
                case "isle":
                    var isleBoss = world.Bosses.FirstOrDefault(World.OnIsles) ?? throw new InvalidOperationException("no isles");
                    var isles = world.IslesOf(isleBoss);
                    to = isles[Math.Min(isles.Count - 1, (int)Float(words[2]))].At;
                    break;
                // goto whale: onto the ground nearest its mouth as it swims now (EB6); goto boss stands by the middle isle.
                case "whale":
                    var whale = world.Bosses.FirstOrDefault(World.OnIsles) ?? throw new InvalidOperationException("no isles");
                    var mouth = whale.Position + whale.BodyWay * (whale.Definition.Radius + 0.5f);
                    to = Nearest(map, TileMap.Cell(mouth.X), TileMap.Cell(mouth.Y), (x, y) => Walkable(map, x, y)) ?? throw new InvalidOperationException("no isle standing");
                    break;
                // The middle of the nearest web or pool of venom a boss's blow left on the floor (2026-11-13).
                case "pool":
                    var pool = world.Hazards.Where(h => h.Lingers).OrderBy(h => Vec2.Distance(h.Position, player.Position)).FirstOrDefault()
                        ?? throw new InvalidOperationException("no web or pool on the floor");
                    to = pool.Position;
                    break;
                case "biome":
                    var biome = (Biome)Enum.Parse(typeof(Biome), words[2], ignoreCase: true);
                    // Open floor with open floor all round, so the player can move and things can be built there.
                    to = Nearest(map, TileMap.Cell(world.Spawn.X), TileMap.Cell(world.Spawn.Y),
                        (x, y) => world.Biomes[x, y] == biome && Enumerable.Range(-1, 3).All(dx => Enumerable.Range(-1, 3).All(dy => Walkable(map, x + dx, y + dy))))
                        ?? throw new InvalidOperationException($"no open floor in {biome}");
                    break;
                // Open floor outside the story's places, where monsters may come (World.InSafePlace keeps them out).
                // Ten tiles clear of every place's safe ring (2026-11-24): a monster put a few tiles off is not set back to
                // the ring's edge (World.KeepOutOfPlaces) before it acts, as one beside the spawn village was.
                case "wild":
                    to = Nearest(map, px, py, (x, y) => !world.InSafePlace(TileMap.Center(x, y))
                            && WildOffsets.All(d => !world.InSafePlace(TileMap.Center(x, y) + d))
                            && Enumerable.Range(-2, 5).All(dx => Enumerable.Range(-2, 5).All(dy => Walkable(map, x + dx, y + dy))))
                        ?? throw new InvalidOperationException("no open floor outside the places");
                    break;
                case "tile":
                    var onto = Tile(words[2]);
                    to = Nearest(map, px, py, (x, y) => map[x, y] == onto) ?? throw new InvalidOperationException($"no {onto} tile");
                    break;
                // The nearest monster (2026-11-10, the first-hour checks' hunts: near the spawn there are few, and the bot
                // cannot see further than the screen): open floor three or four tiles from it.
                case "monster":
                    var foe = world.Enemies.Where(e => e.Health > 0).OrderBy(e => Vec2.Distance(e.Position, player.Position)).FirstOrDefault()
                        ?? throw new InvalidOperationException("no monster");
                    int fx = TileMap.Cell(foe.Position.X), fy = TileMap.Cell(foe.Position.Y);
                    to = Nearest(map, fx, fy, (x, y) => Walkable(map, x, y) && Math.Abs(x - fx) + Math.Abs(y - fy) >= 3) ?? foe.Position;
                    break;
                case "near":
                    var type = Tile(words[2]);
                    // The nearest one there is room to stand beside (an ore vein can be shut in rock).
                    var target = Nearest(map, px, py, (x, y) => map[x, y] == type
                            && new[] { (0, -1), (1, 0), (-1, 0), (0, 1) }.Any(s => Walkable(map, x + s.Item1, y + s.Item2)))
                        ?? throw new InvalidOperationException($"no {type} tile with room beside it");
                    int tx = TileMap.Cell(target.X), ty = TileMap.Cell(target.Y);
                    var beside = new[] { (0, -1), (1, 0), (-1, 0), (0, 1) }.Where(s => Walkable(map, tx + s.Item1, ty + s.Item2)).ToList();
                    if (beside.Count == 0) throw new InvalidOperationException($"nowhere to stand beside {type}");
                    to = TileMap.Center(tx + beside[0].Item1, ty + beside[0].Item2);
                    root.AimHeld = true;
                    root.HeldAim = new Vec2(-beside[0].Item1, -beside[0].Item2);
                    break;
                default:
                    to = TileMap.Center(px + Int(words[1]), py + Int(words[2]));
                    break;
            }
            player.Position = to;
            player.Corrections++;
            if (wakeThere != null) world.WakeNow(wakeThere);
            return $"ok goto {words[1]} at {TileMap.Cell(to.X)},{TileMap.Cell(to.Y)}";
        }

        // The nth nearest thing to find of a kind or of a room role that still gives, and its room: "poi <kind|role> [n]".
        static (Poi Poi, RoomNode Room) PoiOf(GameRoot root, string[] words)
        {
            var world = root.HostWorld;
            var player = root.HostPlayer;
            var rooms = root.HostGenerated?.Rooms ?? throw new InvalidOperationException("not a world of rooms");
            string what = words.Length > 2 ? words[2] : "chest";
            int nth = words.Length > 3 ? int.Parse(words[3]) : 0;
            bool kind = Enum.TryParse(what, true, out PoiKind wanted);
            var role = kind ? RoomRole.Plain : (RoomRole)Enum.Parse(typeof(RoomRole), what, ignoreCase: true);
            var poi = world.Pois.Where(p => (kind ? p.Kind == wanted : rooms.Nodes[p.Room].Role == role) && world.CanUse(p, player))
                .OrderBy(p => Vec2.Distance(p.Center, player.Position)).Skip(nth).FirstOrDefault()
                ?? throw new InvalidOperationException($"no {what} {nth} that still gives");
            return (poi, rooms.Nodes[poi.Room]);
        }

        // A tile of the wanted wall beside the floor tile (x, y), and that floor tile; or null.
        static ((int X, int Y) Wall, (int X, int Y) Stand)? Faced(TileMap map, int x, int y, Func<TileType, bool> wanted)
        {
            foreach (var (dx, dy) in new[] { (0, 1), (1, 0), (-1, 0), (0, -1) })
                if (map.InBounds(x + dx, y + dy) && wanted(map[x + dx, y + dy])) return ((x + dx, y + dy), (x, y));
            return null;
        }

        // An obsidian or void wall tile of a locked room and the floor before it, walked to from the room (RoomGraph.LockOf).
        static ((int X, int Y) Wall, (int X, int Y) Stand)? LockOf(TileMap map, RoomNode room) => RoomGraph.LockOf(map, room);

        // The minecarts, waystones and the wandering merchant (3c): the lines (length, mended, which end is broken), the
        // player's ride as the host and the screen see it, the waystones open, and where the merchant stands today.
        static string TravelJson(GameRoot root)
        {
            var world = root.HostWorld;
            var player = root.HostPlayer;
            var client = root.LocalClient;
            var lines = new Json('[');
            foreach (var line in world.Lines)
                lines.Item(new RawJson(new Json('{').Field("index", line.Index).Field("length", line.Length).Field("fixed", world.RailFixed(line.Index))
                    .Field("a", line.StationA).Field("b", line.StationB).Field("broken", line.Broken)
                    .Field("distance", Math.Min(Vec2.Distance(world.Pois[line.StationA].Center, player.Position), Vec2.Distance(world.Pois[line.StationB].Center, player.Position)))
                    .Close('}')));
            var wanderer = world.WandererAt;
            var npc = world.Npcs?.Npcs.FirstOrDefault(n => n.Wanders);
            return new Json('{').Field("lines", lines.Raw(']'))
                .Field("riding", player.Riding).Field("rideLine", player.RideLine).Field("rides", player.Rides)
                .Field("clientRiding", client?.Riding ?? false)
                .Field("x", player.Position.X).Field("y", player.Position.Y)
                .Field("stones", world.Stones.Count).Field("stonesOpen", world.OpenStones(player).Count())
                .Field("clientStonesOpen", client?.OpenStones.Count() ?? 0)
                .Field("stoneNear", world.StoneNear(player.Position)?.Index ?? -1)
                .Field("wanderer", wanderer != null).Field("wandererX", wanderer?.X ?? -1).Field("wandererY", wanderer?.Y ?? -1)
                .Field("wandererBiome", wanderer is (int wx, int wy) ? world.Biomes[wx, wy].ToString() : "")
                .Field("wandererShop", npc == null || client == null ? 0 : client.ShopTodayOf(npc).Count)
                .Field("inReach", world.PoiNear(player.Position, player)?.Definition.Id ?? "")
                .Close('}');
        }

        // The dungeons (묶음 5a): the gates, the dungeons standing, the player's part of the map on the host and the screen, how
        // far through going in or out, whether the pocket the screen laid is the host's, and the name card.
        static string DungeonJson(GameRoot root)
        {
            var world = root.HostWorld;
            var player = root.HostPlayer;
            var client = root.LocalClient;
            var dungeons = new Json('[');
            foreach (var dungeon in world.Dungeons)
                dungeons.Item(new RawJson(new Json('{').Field("slot", dungeon.Slot).Field("gate", dungeon.Gate.Index).Field("serial", dungeon.Serial)
                    .Field("name", dungeon.Name).Field("level", dungeon.Level).Field("biome", dungeon.Biome.ToString()).Field("rooms", dungeon.Layout.Rooms.Count)
                    .Field("players", world.PlayersIn(dungeon).Count()).Field("clientPlayers", client.PlayersIn(client.DungeonAt(dungeon.Layout.Entrance)))
                    .Close('}')));
            var here = world.DungeonAt(player.Position);
            bool same = true;
            var map = world.Map;
            for (int y = map.Height; y < map.Rows && same; y++)
                for (int x = 0; x < map.Width && same; x++)
                    same = map[x, y] == client.Map[x, y];
            var gate = world.GateNear(player.Position);
            var nearest = world.Gates.Where(g => !g.Cellar).OrderBy(g => Vec2.Distance(g.Center, player.Position)).FirstOrDefault();
            return new Json('{').Field("gates", world.Gates.Count).Field("slots", DungeonPocket.SlotsOf(map)).Field("rows", map.Rows).Field("height", map.Height)
                .Field("dungeons", dungeons.Raw(']'))
                .Field("inPocket", world.InPocket(player.Position)).Field("area", world.AreaOf(player.Position)).Field("slot", here?.Slot ?? -1)
                .Field("clientInPocket", client.InPocket).Field("clientSlot", client.DungeonHere?.Slot ?? -1)
                .Field("x", player.Position.X).Field("y", player.Position.Y).Field("dead", player.IsDead)
                .Field("gateNear", gate?.Index ?? -1).Field("clientGateNear", client.GateNear()?.Index ?? -1)
                .Field("nearestGate", nearest?.Index ?? -1).Field("nearestGateDistance", nearest == null ? -1 : Vec2.Distance(nearest.Center, player.Position))
                .Field("exitNear", client.ExitNear() != null).Field("atEntrance", here != null && Vec2.Distance(player.Position, here.Layout.Entrance) < 1.5f)
                .Field("charging", player.DungeonCharging).Field("clientCharge", client.DungeonCharge).Field("clientChargeKind", client.DungeonChargeKind)
                .Field("pocketSame", same).Field("version", world.DungeonVersion).Field("clientVersion", client.DungeonVersion)
                .Field("cards", root.DungeonCardsShown).Field("cardName", root.DungeonCardName).Field("cardShowing", root.DungeonCardShowing)
                .Field("mapOpen", root.Map?.FullOpen ?? false)
                .Field("run", RunJson(root, here, client))
                .Close('}');
        }

        // The run through the dungeon the player is in (묶음 5b): its row, rooms, what is cleared and open, the master, the
        // room the player stands in and what is in it, the chest or shrine within reach, on the host and on the screen.
        static RawJson RunJson(GameRoot root, DungeonInstance here, WorldClient client)
        {
            if (here == null) return new RawJson("null");
            var world = root.HostWorld;
            var player = root.HostPlayer;
            var mine = client.DungeonHere;
            var room = here.Layout.RoomAt(player.Position, 1);
            var master = world.Enemies.FirstOrDefault(e => e.Id == here.BossId && !e.IsDead);
            int packs = here.Layout.Nodes.Count(n => DungeonSheet.HasPack(n.Letter));
            int cleared = here.Layout.Nodes.Count(n => DungeonSheet.HasPack(n.Letter) && here.RoomCleared(n.Index));
            var thing = World.ThingNear(here, player.Position);
            var chest = here.Layout.Things.FirstOrDefault(t => t.End);
            return new RawJson(new Json('{').Field("id", here.Definition?.Id ?? "").Field("key", here.Key).Field("letters", new string(here.Layout.Nodes.Select(n => n.Letter).ToArray()))
                .Field("packs", packs).Field("cleared", cleared).Field("flags", (int)here.Flags).Field("clientFlags", (int)(mine?.Flags ?? 0))
                .Field("clientCleared", (int)(mine?.ClearedRooms ?? 0)).Field("state", here.State.ToString()).Field("clientState", (mine?.State ?? DungeonState.Closed).ToString())
                .Field("keyTaken", here.Has(DungeonFlags.KeyTaken)).Field("bossDown", here.Has(DungeonFlags.BossDown)).Field("chestOpen", here.Has(DungeonFlags.ChestOpen))
                .Field("master", master == null ? "" : World.EliteName(master.Definition, master.Elite, master.Affixes))
                .Field("masterHealth", master?.Health ?? 0).Field("masterMax", master?.MaxHealth ?? 0)
                .Field("room", room == null ? "" : room.Letter.ToString()).Field("clientRoom", client.DungeonRoomHere?.Letter.ToString() ?? "")
                .Field("enemiesHere", room == null ? 0 : world.Enemies.Count(e => !e.IsDead && room.Contains(e.Position, 2)))
                .Field("clientEnemiesHere", room == null ? 0 : client.Others().Count(o => o.Kind == EntityKind.Monster && o.Health > 0 && room.Contains(o.Position, 2)))
                .Field("thing", thing?.Index ?? -1).Field("clientThing", client.DungeonThingNear()?.Index ?? -1)
                .Field("chestTile", chest == null ? "" : client.Map[chest.X, chest.Y].ToString())
                .Field("clearSeconds", here.ClearSeconds).Field("deaths", here.Deaths).Field("clearsShown", root.DungeonClearsShown)
                .Field("cardLine", root.DungeonCardLine).Field("goalWay", string.Join(" | ", root.HudLines.Where(l => l.Contains("칸") || l.Contains("던전 문에서")).Select(l => l.Replace('\n', ' '))))
                .Field("items", player.Inventory.Items.Count)
                .Close('}'));
        }

        // The rumours (묶음 4c): the choices, what has been heard, how well the ways are known, the story's goal line.
        // clue <boss> ...: how far the player is with a boss's waking, set and told (see the list above).
        static string ClueJson(GameRoot root, World world, Player player, string[] words)
        {
            var hints = world.Story?.Hints.FirstOrDefault(h => h.Boss == words[1]) ?? throw new ArgumentException($"no hints for '{words[1]}' (boss_hints.csv)");
            if (words.Contains("forget")) player.Clues[hints.Boss] = new BossClue { Given = true };
            if (words.Contains("felled")) world.ForceRecord(player, RecordKind.Boss, hints.Boss);
            if (!player.Clues.TryGetValue(hints.Boss, out var clue)) player.Clues[hints.Boss] = clue = new BossClue();
            for (int i = 2; i + 1 < words.Length; i++)
            {
                if (words[i] == "minutes") clue.StuckTicks = (long)(Float(words[i + 1]) * 60 * World.TicksPerSecond);
            }
            if (words.Length > 2) player.ClueVersion++;
            var told = root.LocalClient?.ClueOf(hints.Boss);
            return new Json('{').Field("given", clue.Given).Field("open", clue.Open).Field("stage", hints.StageOf(clue))
                .Field("minutes", clue.StuckTicks / (60f * World.TicksPerSecond)).Field("think", root.ThoughtShown).Field("marked", root.MarkedPeople)
                .Field("heard", string.Join(",", clue.Heard.Select(h => $"{h.Key}:{h.Value}")))
                .Field("told", told == null ? "" : string.Join(" | ", hints.Lines(told))).Field("numbers", root.FloodNumbersShown).Field("signs", root.WakingSigns)
                .Field("goals", string.Join(" | ", root.HudLines.Select(l => l.Replace('\n', ' '))))
                .Close('}');
        }

        static string RumorsJson(GameRoot root)
        {
            var client = root.LocalClient;
            var map = root.Map;
            var heard = new Json('[');
            foreach (var rumor in map?.Heard ?? new List<HeardRumor>())
                heard.Item(new RawJson(new Json('{').Field("kind", rumor.Kind.ToString()).Field("index", rumor.Index).Field("day", rumor.Day).Close('}')));
            var leads = client?.SiteOf(client.CurrentStep, true);
            string arenas = map == null || client == null ? "" : string.Join(",", Enumerable.Range(0, client.Arenas.Count).Select(i => map.KnowledgeOfArena(i).ToString()));
            return new Json('{').Field("rumors", Settings.Rumors).Field("quickRest", root.HostWorld?.QuickRest ?? false).Field("quickRestChoice", Settings.QuickRest)
                .Field("heard", heard.Raw(']')).Field("firstChapter", client != null && Rumors.FirstChapter(client.Story, client.JourneyStep))
                .Field("leads", leads?.Definition.Id ?? "").Field("leadsKnown", leads == null || map == null ? "" : map.KnowledgeOf(leads).ToString())
                .Field("arenas", arenas)
                .Field("story", string.Join(" | ", root.HudLines.Where(l => l.StartsWith("이야기") || l.Contains("장 ·")).Select(l => l.Replace('\n', ' '))))
                .Field("health", root.HostPlayer?.Health ?? 0).Field("maxHealth", root.HostPlayer?.Stats.MaxHealth ?? 0)
                .Close('}');
        }

        // The pacing director for the player (World.Director.cs, 묶음 4b): state, tension, its clocks, what it did, the
        // monsters it has sent after someone, and what the screen showed of the ambush dust and the raids' howls.
        static string DirectorJson(GameRoot root)
        {
            var world = root.HostWorld;
            var player = root.HostPlayer;
            var pace = world.PaceOf(player);
            var shown = root.PaceShown;
            return new Json('{').Field("acts", world.Directs).Field("state", pace.State.ToString()).Field("tension", pace.Tension)
                .Field("seconds", (world.Tick - pace.Since) / (float)World.TicksPerSecond)
                .Field("restLeft", Math.Max(0, pace.RestUntil - world.Tick) / (float)World.TicksPerSecond)
                .Field("nextSend", (pace.NextSend - world.Tick) / (float)World.TicksPerSecond).Field("nextSurge", (pace.NextSurge - world.Tick) / (float)World.TicksPerSecond)
                .Field("leftAlone", world.LeftAlone(player))
                .Field("peaks", pace.Peaks).Field("rests", pace.Rests).Field("sends", pace.Sends).Field("ambushes", pace.Ambushes).Field("raids", pace.Raids)
                .Field("hunters", world.Hunters)
                .Field("chasing", world.Enemies.Count(e => !e.IsDead && e.TargetId == player.Id && e.State != EnemyState.Idle))
                .Field("near", world.Enemies.Count(e => !e.IsDead && Vec2.Distance(e.Position, player.Position) < 12))
                .Field("dustShown", shown.Dust).Field("howlsHeard", shown.Howls)
                // B5c: the raids' howl to their first reaching someone on the host (World.RaidRunSeconds), the raids'
                // monsters still running in, and the screen's dot on its edge (drawn now, raids pointed to, come on).
                .Field("raidReaches", pace.RaidReaches.Count).Field("raidReach", pace.RaidReaches.Count == 0 ? -1 : pace.RaidReaches[pace.RaidReaches.Count - 1])
                .Field("raidMisses", pace.RaidMisses).Field("raiding", world.RaidersRunning)
                .Field("raidDots", root.RaidSigns.Dots).Field("raidDotsShown", root.RaidSigns.Shown).Field("raidsOnScreen", root.RaidSigns.OnScreen)
                .Close('}');
        }

        // The trap room nearest the player (World.Traps.cs, 묶음 4b): its phase and band, the doors the grates fell on
        // (and how many the screen sees), who is shut in, and the chest as the host and the screen have it.
        static string TrapsJson(GameRoot root)
        {
            var world = root.HostWorld;
            var player = root.HostPlayer;
            var client = root.LocalClient;
            var chest = world.Pois.Where(p => p.Kind == PoiKind.Chest && p.Definition.Role == RoomRole.Trap)
                .OrderBy(p => Vec2.Distance(p.Center, player.Position)).FirstOrDefault();
            var json = new Json('{').Field("chests", world.Pois.Count(p => p.Kind == PoiKind.Chest && p.Definition.Role == RoomRole.Trap));
            var shown = root.PaceShown;
            json.Field("bannersShown", shown.Banners).Field("gratesShown", shown.Grates);
            if (chest == null) return json.Close('}');
            var trap = world.TrapAt(chest.Index);
            int band = trap?.Band == null ? 0 : world.MembersOf(trap.Band).Count();
            return json.Field("chest", chest.Index).Field("distance", Vec2.Distance(chest.Center, player.Position))
                .Field("phase", trap?.Phase.ToString() ?? "Ready").Field("wave", trap?.Wave ?? 0).Field("band", band)
                .Field("doors", trap?.Doors.Count ?? 0)
                .Field("grates", trap == null ? 0 : trap.Doors.Count(d => world.Map[d.X, d.Y] == TileType.Grate))
                .Field("clientGrates", trap == null || client?.Map == null ? 0 : trap.Doors.Count(d => client.Map[d.X, d.Y] == TileType.Grate))
                .Field("inside", trap?.Inside.Contains(player.Id) ?? false)
                .Field("opened", world.Opened(chest.Index)).Field("tile", world.Map[chest.X, chest.Y].ToString())
                .Field("canUse", world.CanUse(chest, player)).Field("clientCanUse", client?.CanUse(chest) ?? false)
                .Field("items", player.Inventory.Items.Count)
                .Close('}');
        }

        // The things to find: how many of each kind, opened, near the player, and the player's blessing and rest.
        static string PoisJson(GameRoot root)
        {
            var world = root.HostWorld;
            var player = root.HostPlayer;
            var client = root.LocalClient;
            var near = new Json('[');
            foreach (var poi in world.Pois.OrderBy(p => Vec2.Distance(p.Center, player.Position)).Take(6))
            {
                near.Item(new RawJson(new Json('{').Field("index", poi.Index).Field("id", poi.Definition.Id).Field("kind", poi.Kind.ToString())
                    .Field("x", poi.X).Field("y", poi.Y).Field("distance", Vec2.Distance(poi.Center, player.Position)).Field("gives", world.CanUse(poi, player))
                    .Field("tile", world.Map[poi.X, poi.Y].ToString()).Close('}')));
            }
            var json = new Json('{').Field("count", world.Pois.Count);
            foreach (PoiKind kind in Enum.GetValues(typeof(PoiKind))) json.Field(kind.ToString().ToLowerInvariant(), world.Pois.Count(p => p.Kind == kind));
            return json.Field("opened", world.OpenedPois.Count()).Field("prayedToday", world.PrayedToday(player.Name).Count())
                .Field("inReach", world.PoiNear(player.Position, player)?.Definition.Id ?? "")
                .Field("blessing", player.Blessing?.Id ?? "").Field("blessingSeconds", player.BlessingTicks / (float)World.TicksPerSecond)
                .Field("restedSeconds", player.RestedTicks / (float)World.TicksPerSecond).Field("lastCamp", world.LastCampOf(player.Name) ?? -1)
                .Field("clientOpened", client == null ? 0 : client.Pois.Count(p => client.PoiOpened(p.Index)))
                .Field("clientBlessing", client?.Blessing?.Id ?? "")
                .Field("near", near.Raw(']')).Close('}');
        }

        // The nth room of a role, in a biome or any, the rooms nearest the spawn (by rooms) first: "<role> [biome|any] [n]".
        static RoomNode RoomOf(GameRoot root, string[] words, int at)
        {
            var rooms = root.HostGenerated?.Rooms ?? throw new InvalidOperationException("this world has no rooms (the generator's version 1)");
            var role = (RoomRole)Enum.Parse(typeof(RoomRole), words[at], ignoreCase: true);
            Biome? biome = words.Length > at + 1 && words[at + 1] != "any" ? (Biome)Enum.Parse(typeof(Biome), words[at + 1], ignoreCase: true) : (Biome?)null;
            int nth = words.Length > at + 2 ? Int(words[at + 2]) : 0;
            var found = rooms.Nodes.Where(n => n.Kind == RoomKind.Room && n.Role == role && (biome == null || n.Biome == biome)).OrderBy(n => n.Depth).ThenBy(n => n.Index).ToList();
            if (found.Count == 0) throw new InvalidOperationException($"no {role} room{(biome == null ? "" : " in " + biome)}");
            return found[Math.Min(nth, found.Count - 1)];
        }

        // Steps walked from the spawn to a tile, not through anything solid, water or lava; -1 for no way.
        static int StepsFromSpawn(World world, int tx, int ty)
        {
            var map = world.Map;
            int start = TileMap.Cell(world.Spawn.Y) * map.Width + TileMap.Cell(world.Spawn.X), goal = ty * map.Width + tx;
            var steps = new Dictionary<int, int> { [start] = 0 };
            var open = new Queue<int>();
            open.Enqueue(start);
            while (open.Count > 0)
            {
                int tile = open.Dequeue();
                if (tile == goal) return steps[tile];
                int x = tile % map.Width, y = tile / map.Width;
                foreach (var (nx, ny) in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                {
                    if (!Walkable(map, nx, ny) || steps.ContainsKey(ny * map.Width + nx)) continue;
                    steps[ny * map.Width + nx] = steps[tile] + 1;
                    open.Enqueue(ny * map.Width + nx);
                }
            }
            return -1;
        }

        static string RoomJson(GameRoot root, RoomNode room) => new Json('{')
            .Field("index", room.Index).Field("role", room.Role.ToString()).Field("biome", room.Biome.ToString())
            .Field("x", room.AnchorX).Field("y", room.AnchorY).Field("middleX", room.X).Field("middleY", room.Y).Field("radius", room.Radius)
            .Field("chunk", room.Chunk?.Id ?? "").Field("depth", room.Depth).Field("ways", room.Edges.Count).Field("roadside", room.Roadside)
            .Field("steps", StepsFromSpawn(root.HostWorld, room.AnchorX, room.AnchorY))
            // A room behind a wall that is dug: whether its inside is shut (as it should be until the wall is dug).
            .Field("shut", room.Inside is (int ix, int iy) && StepsFromSpawn(root.HostWorld, ix, iy) < 0)
            .Close('}');

        // The packs within 80 tiles of the player, nearest first (World.Packs.cs): its room and kind, how many it has
        // and how many stand, how many go after someone and how many of those are further from the player than they
        // see (they took up the alarm), and the counts against the caps.
        static string PacksJson(GameRoot root)
        {
            var world = root.HostWorld;
            var player = root.HostPlayer;
            var json = new Json('{').Field("rooms", world.Rooms != null);
            var list = new Json('[');
            foreach (var pack in world.Packs.Where(k => Vec2.Distance(k.Home, player.Position) < World.PackSleepReach).OrderBy(k => Vec2.Distance(k.Home, player.Position)))
            {
                var members = world.MembersOf(pack).ToList();
                var after = members.Where(m => m.State != EnemyState.Idle || m.Returning).ToList();
                list.Item(new RawJson(new Json('{')
                    .Field("id", pack.Id).Field("room", pack.Room?.Index ?? -1).Field("role", pack.Room?.Role.ToString() ?? "")
                    .Field("biome", (pack.Room?.Biome ?? world.Biomes.At(pack.Home)).ToString()).Field("kind", pack.Definition?.Id ?? "")
                    .Field("size", pack.Size).Field("standing", members.Count).Field("active", pack.Active).Field("cleared", pack.Cleared)
                    .Field("alerted", pack.Alerted).Field("chasing", after.Count)
                    .Field("unseen", after.Count(m => Vec2.Distance(m.Position, player.Position) > m.Definition.Aggro))
                    .Field("distance", Vec2.Distance(pack.Home, player.Position))
                    .Field("inRoom", pack.Room == null ? members.Count : members.Count(m => World.InPackRoom(pack.Room, m.Position)))
                    .Field("kinds", string.Join(",", members.Select(m => m.Definition.Id).Distinct()))
                    .Close('}')));
            }
            json.Field("packs", list.Raw(']'));
            json.Field("wanderers", world.Enemies.Count(e => e.Wanders && !e.IsDead));
            json.Field("field", world.Enemies.Count(e => e.Rift == 0 && !e.IsDead));
            json.Field("near", world.Enemies.Count(e => !e.IsDead && Vec2.Distance(e.Position, player.Position) < World.PackWakeReach));
            json.Field("partyCap", World.PartyCap).Field("hostCap", World.HostCap);
            json.Field("alertsShown", root.AlertsShown);
            return json.Close('}');
        }

        // The field elites within 80 tiles of the player, nearest first (World.Elites.cs, 묶음 2-2): rank, name as the
        // screen makes it, affixes, health, state; the camps about; and what the screen drew: name tags, the widest of
        // them against the screen's width (a phone held upright), the guard's lines and the warning sign.
        static string ElitesJson(GameRoot root)
        {
            var world = root.HostWorld;
            var player = root.HostPlayer;
            var list = new Json('[');
            foreach (var elite in world.Enemies.Where(e => e.Elite != EliteRank.None && !e.IsDead && Vec2.Distance(e.Position, player.Position) < World.PackSleepReach)
                .OrderBy(e => Vec2.Distance(e.Position, player.Position)))
            {
                var pack = world.PackOf(elite);
                list.Item(new RawJson(new Json('{')
                    .Field("id", elite.Id).Field("rank", elite.Elite.ToString()).Field("kind", elite.Definition.Id)
                    .Field("name", World.EliteName(elite.Definition, elite.Elite, elite.Affixes)).Field("affixes", World.EliteAffixLine(elite.Affixes))
                    .Field("health", elite.Health).Field("maxHealth", elite.MaxHealth).Field("state", elite.State.ToString())
                    .Field("distance", Vec2.Distance(elite.Position, player.Position))
                    .Field("pack", pack == null ? 0 : world.MembersOf(pack).Count()).Field("room", pack?.Room?.Role.ToString() ?? "")
                    .Close('}')));
            }
            return new Json('{').Field("elites", list.Raw(']'))
                .Field("camps", world.Packs.Count(p => p.Elite != EliteRank.None && p.Active))
                .Field("tagsShown", root.EliteTagsShown).Field("tagWidest", root.EliteTagWidest).Field("screenWidth", Ui.Width)
                .Field("guardLinks", root.EliteGuardLinksShown).Field("warningSign", root.WarningShown)
                .Close('}');
        }

        // The monsters about the player with their size classes (B0b, Docs/Playtest.md sizes): where each stands, the room
        // there (World.Clearance) and whether it fits, whether its body overlaps rock, its health and state, its leash, and
        // how the screen draws it.
        // The first two biomes' monsters and rules about the player (B1b): each monster near, whether a cloud fills it and
        // whether it stands in light; the clouds; the light round the player; the timber ambushes; the screen's haze.
        static DungeonGate NearestCellar(World world, Player player) =>
            world.Gates.Where(g => g.Cellar).OrderBy(g => Vec2.Distance(g.Center, player.Position)).FirstOrDefault();

        // B1c: the nearest camp trapdoor, the lairs, the gates' dungeons and their light, the props smashed near the player.
        // The ice and sand caves' monsters and rules about the player (B2b): each monster near, whether it is buried, under
        // falling sand or dormant; the icicles; the screen's streams and icicles; the gates' dungeons.
        // The crystal cave's and the lake's monsters and rules about the player (B3b).
        static string CrystalLakeJson(GameRoot root)
        {
            var world = root.HostWorld;
            var player = root.HostPlayer;
            var list = new Json('[');
            foreach (var monster in world.Enemies.Where(e => !e.IsDead && Vec2.Distance(e.Position, player.Position) < 24).OrderBy(e => Vec2.Distance(e.Position, player.Position)))
            {
                var kind = monster.Definition;
                var drawn = root.MonsterDrawn(monster.Id);
                list.Item(new RawJson(new Json('{')
                    .Field("id", monster.Id).Field("kind", kind.Id).Field("size", MonsterSizes.Name(kind.Size))
                    .Field("x", monster.Position.X).Field("y", monster.Position.Y)
                    .Field("distance", Vec2.Distance(monster.Position, player.Position))
                    .Field("health", monster.Health).Field("maxHealth", monster.MaxHealth).Field("state", monster.State.ToString())
                    .Field("buried", monster.Buried).Field("underWater", world.UnderWater(monster)).Field("byWater", world.ByWater(monster.Position))
                    .Field("dormant", World.IsDormant(monster)).Field("elite", monster.Elite.ToString())
                    .Field("drawn", drawn != null).Field("pixels", drawn?.Width ?? 0)
                    .Close('}')));
            }
            var gates = new Json('[');
            foreach (var gate in world.Gates.Where(g => !g.Cellar && (g.Biome == Biome.Crystal || g.Biome == Biome.Lake)))
                gates.Item(new RawJson(new Json('{').Field("biome", gate.Biome.ToString()).Field("dungeon", world.DungeonFor(gate)?.Id ?? "")
                    .Field("master", world.DungeonFor(gate)?.Boss ?? "").Field("light", world.DungeonFor(gate)?.Light ?? "").Close('}')));
            int ux = TileMap.Cell(player.Position.X), uy = TileMap.Cell(player.Position.Y);
            return new Json('{').Field("monsters", list.Raw(']'))
                .Field("biome", world.Biomes.At(player.Position).ToString()).Field("under", world.Map[ux, uy].ToString())
                .Field("groundSpeed", PlayerMotor.GroundSpeed(world.Map, player.Position))
                .Field("shotsGlanced", world.ShotsGlanced).Field("shotsReflected", world.ShotsReflected)
                .Field("glancesShown", root.GlancesShown).Field("reflectsShown", root.ReflectsShown).Field("refractsShown", root.RefractsShown)
                .Field("ripplesShown", root.RipplesShown).Field("splashesShown", root.SplashesShown)
                .Field("generator", root.HostGenerated?.Version ?? 0)
                .Field("gates", gates.Raw(']'))
                .Close('}');
        }

        static string IceSandJson(GameRoot root)
        {
            var world = root.HostWorld;
            var player = root.HostPlayer;
            var list = new Json('[');
            foreach (var monster in world.Enemies.Where(e => !e.IsDead && Vec2.Distance(e.Position, player.Position) < 24).OrderBy(e => Vec2.Distance(e.Position, player.Position)))
            {
                var kind = monster.Definition;
                var drawn = root.MonsterDrawn(monster.Id);
                list.Item(new RawJson(new Json('{')
                    .Field("id", monster.Id).Field("kind", kind.Id).Field("size", MonsterSizes.Name(kind.Size))
                    .Field("x", monster.Position.X).Field("y", monster.Position.Y)
                    .Field("distance", Vec2.Distance(monster.Position, player.Position))
                    .Field("health", monster.Health).Field("maxHealth", monster.MaxHealth).Field("state", monster.State.ToString())
                    .Field("buried", monster.Buried).Field("underSand", world.UnderFallingSand(monster))
                    .Field("dormant", World.IsDormant(kind, monster.State))
                    .Field("drawn", drawn != null).Field("pixels", drawn?.Width ?? 0)
                    .Close('}')));
            }
            var icicles = new Json('[');
            foreach (var icicle in world.Hazards.Where(h => h.Mark == Hazard.Icicle && Vec2.Distance(h.Position, player.Position) < 24))
                icicles.Item(new RawJson(new Json('{').Field("x", icicle.Position.X).Field("y", icicle.Position.Y).Field("radius", icicle.Size)
                    .Field("seconds", (icicle.ResolveTick - world.Tick) / (float)World.TicksPerSecond).Close('}')));
            var gates = new Json('[');
            foreach (var gate in world.Gates.Where(g => !g.Cellar && (g.Biome == Biome.Ice || g.Biome == Biome.Sand)))
                gates.Item(new RawJson(new Json('{').Field("biome", gate.Biome.ToString()).Field("dungeon", world.DungeonFor(gate)?.Id ?? "")
                    .Field("master", world.DungeonFor(gate)?.Boss ?? "").Field("light", world.DungeonFor(gate)?.Light ?? "").Close('}')));
            return new Json('{').Field("monsters", list.Raw(']')).Field("icicles", icicles.Raw(']'))
                .Field("biome", world.Biomes.At(player.Position).ToString())
                .Field("underIcicles", world.UnderIcicles(player.Position)).Field("iciclesFallen", world.IciclesFallen)
                .Field("sandFallsShown", root.SandFallsShown).Field("iciclesShown", root.IciclesShown)
                .Field("gates", gates.Raw(']'))
                .Close('}');
        }

        static string HarvestJson(GameRoot root)
        {
            var world = root.HostWorld;
            var player = root.HostPlayer;
            var (x, y) = World.DigAhead(player.Position, player.Facing);
            var ahead = world.Map.InBounds(x, y) ? world.Map[x, y] : TileType.Wall;
            int grown = 0, spent = 0;
            for (int ty = 0; ty < world.Map.Height; ty++)
                for (int tx = 0; tx < world.Map.Width; tx++)
                {
                    if (HarvestProps.IsGrown(world.Map[tx, ty])) grown++;
                    else if (HarvestProps.IsSpent(world.Map[tx, ty])) spent++;
                }
            var bag = new Json('{');
            foreach (string id in World.ForageOf.Values)
                if (world.Loot.Materials.FirstOrDefault(m => m.Id == id) is MaterialDefinition material) bag.Field(id, player.Inventory.CountOfKind(material));
            return new Json('{').Field("generator", root.HostGenerated?.Version ?? 0).Field("ahead", ahead.ToString()).Field("x", x).Field("y", y)
                .Field("solid", world.Map.InBounds(x, y) && world.Map.IsSolid(x, y)).Field("grown", grown).Field("spent", spent)
                .Field("forage", world.ForageIds.Count).Field("day", world.Today).Field("bag", new RawJson(bag.Close('}'))).Close('}');
        }

        static string HuntJson(GameRoot root)
        {
            var world = root.HostWorld;
            var player = root.HostPlayer;
            var grounds = new Json('[');
            foreach (var ground in world.HuntingGrounds.OrderBy(g => Vec2.Distance(g.Center, player.Position)))
            {
                var pack = world.Packs.FirstOrDefault(p => p.Hunt && p.Room == ground);
                grounds.Item(new RawJson(new Json('{').Field("biome", ground.Biome.ToString()).Field("x", ground.X).Field("y", ground.Y).Field("radius", ground.Radius)
                    .Field("distance", Vec2.Distance(ground.Center, player.Position)).Field("living", pack == null ? 0 : world.MembersOf(pack).Count()).Close('}')));
            }
            return new Json('{').Field("generator", root.HostGenerated?.Version ?? 0).Field("cap", World.HuntCap).Field("first", World.HuntFirst)
                .Field("inside", world.HuntingGroundAt(player.Position) != null).Field("grounds", new RawJson(grounds.Close(']'))).Close('}');
        }

        static string B1cJson(GameRoot root)
        {
            var world = root.HostWorld;
            var player = root.HostPlayer;
            var client = root.LocalClient;
            var cellar = NearestCellar(world, player);
            var camp = cellar == null ? null : world.Rooms.Nodes[cellar.Room];
            var lairs = new Json('[');
            foreach (int index in world.Rooms?.Lairs ?? (IReadOnlyList<int>)Array.Empty<int>())
            {
                var room = world.Rooms.Nodes[index];
                var boss = world.LairBoss(room.Biome);
                var standing = world.Enemies.FirstOrDefault(e => !e.IsDead && boss != null && e.Definition == boss && Vec2.Distance(e.Position, room.Center) <= room.Radius + 4);
                lairs.Item(new RawJson(new Json('{').Field("room", index).Field("biome", room.Biome.ToString()).Field("x", room.X).Field("y", room.Y).Field("radius", room.Radius)
                    .Field("boss", boss?.Id ?? "").Field("distance", Vec2.Distance(room.Center, player.Position)).Field("awake", standing != null)
                    .Field("name", standing == null ? "" : World.EliteName(standing.Definition, standing.Elite, standing.Affixes))
                    .Field("health", standing?.Health ?? 0).Field("maxHealth", standing?.MaxHealth ?? 0).Close('}')));
            }
            var gates = new Json('[');
            foreach (var gate in world.Gates)
            {
                var row = world.DungeonFor(gate);
                gates.Item(new RawJson(new Json('{').Field("index", gate.Index).Field("cellar", gate.Cellar).Field("biome", gate.Biome.ToString())
                    .Field("dungeon", row?.Id ?? "").Field("master", row?.Boss ?? "").Field("light", row?.Light ?? "")
                    .Field("distance", Vec2.Distance(gate.Center, player.Position)).Close('}')));
            }
            var smashable = 0;
            for (int dy = -6; dy <= 6; dy++)
                for (int dx = -6; dx <= 10; dx++)
                    if (World.Smashed(world.Map[TileMap.Cell(player.Position.X) + dx, TileMap.Cell(player.Position.Y) + dy])) smashable++;
            return new Json('{')
                .Field("cellar", cellar?.Index ?? -1).Field("cellars", world.Gates.Count(g => g.Cellar))
                .Field("cellarTile", cellar == null ? "" : world.Map[cellar.X, cellar.Y].ToString())
                .Field("clientCellarTile", cellar == null || client?.Map == null ? "" : client.Map[cellar.X, cellar.Y].ToString())
                .Field("cellarOpen", cellar != null && World.GateOpen(world.Map, cellar))
                .Field("cellarName", cellar == null ? "" : client.DungeonNameOf(cellar))
                .Field("campElites", camp == null ? 0 : world.Enemies.Count(e => !e.IsDead && e.Elite != EliteRank.None && Vec2.Distance(e.Position, camp.Center) <= camp.Radius + 4))
                .Field("cellarDistance", cellar == null ? -1 : Vec2.Distance(cellar.Center, player.Position))
                .Field("gateNear", world.GateNear(player.Position)?.Index ?? -1).Field("clientGateNear", client.GateNear()?.Index ?? -1)
                .Field("lairs", lairs.Raw(']')).Field("gates", gates.Raw(']'))
                .Field("smashable", smashable)
                .Close('}');
        }

        static string BiomeMonstersJson(GameRoot root)
        {
            var world = root.HostWorld;
            var player = root.HostPlayer;
            var list = new Json('[');
            foreach (var monster in world.Enemies.Where(e => !e.IsDead && Vec2.Distance(e.Position, player.Position) < 24).OrderBy(e => Vec2.Distance(e.Position, player.Position)))
            {
                var kind = monster.Definition;
                var drawn = root.MonsterDrawn(monster.Id);
                list.Item(new RawJson(new Json('{')
                    .Field("id", monster.Id).Field("kind", kind.Id).Field("size", MonsterSizes.Name(kind.Size))
                    .Field("x", monster.Position.X).Field("y", monster.Position.Y)
                    .Field("distance", Vec2.Distance(monster.Position, player.Position))
                    .Field("health", monster.Health).Field("maxHealth", monster.MaxHealth).Field("state", monster.State.ToString())
                    .Field("inCloud", world.InCloud(monster)).Field("lit", world.FearsLight(monster.Position))
                    .Field("fearsLight", kind.Has(MonsterTraitKind.Fearlight))
                    .Field("drawn", drawn != null).Field("pixels", drawn?.Width ?? 0)
                    .Close('}')));
            }
            var clouds = new Json('[');
            foreach (var cloud in world.Hazards.Where(h => h.Shape == HazardShape.Balm && Vec2.Distance(h.Position, player.Position) < 24))
                clouds.Item(new RawJson(new Json('{').Field("x", cloud.Position.X).Field("y", cloud.Position.Y).Field("radius", cloud.Size)
                    .Field("seconds", (cloud.ResolveTick - world.Tick) / (float)World.TicksPerSecond).Close('}')));
            var light = world.NearestLight(player.Position, Lights.MostReach);
            var pace = world.PaceOf(player);
            return new Json('{').Field("monsters", list.Raw(']')).Field("clouds", clouds.Raw(']'))
                .Field("playerLit", world.FearsLight(player.Position)).Field("lightDistance", light == null ? -1 : Vec2.Distance(light.Value, player.Position))
                .Field("timberWay", world.TimberWayAt(player.Position) != null).Field("timbers", pace.Timbers).Field("ambushes", pace.Ambushes)
                .Field("haze", root.InSporeCloud).Field("greenNumbers", root.CloudNumbersShown)
                .Close('}');
        }

        static string SizesJson(GameRoot root)
        {
            var world = root.HostWorld;
            var player = root.HostPlayer;
            var list = new Json('[');
            foreach (var monster in world.Enemies.Where(e => !e.IsDead && Vec2.Distance(e.Position, player.Position) < 20).OrderBy(e => Vec2.Distance(e.Position, player.Position)))
            {
                var kind = monster.Definition;
                int x = TileMap.Cell(monster.Position.X), y = TileMap.Cell(monster.Position.Y);
                var drawn = root.MonsterDrawn(monster.Id);
                list.Item(new RawJson(new Json('{')
                    .Field("id", monster.Id).Field("kind", kind.Id).Field("size", MonsterSizes.Name(kind.Size)).Field("radius", kind.Radius)
                    .Field("x", monster.Position.X).Field("y", monster.Position.Y)
                    .Field("distance", Vec2.Distance(monster.Position, player.Position))
                    .Field("gap", Vec2.Distance(monster.Position, player.Position) - kind.Radius - World.PlayerRadius)
                    .Field("room", world.Clearance.At(x, y)).Field("need", MonsterSizes.ClearanceFor(kind.Radius))
                    .Field("fits", world.Clearance.Fits(x, y, kind.Radius))
                    .Field("inRock", Game.Core.Collision.Overlaps(world.Map, monster.Position, kind.Radius - 0.02f, monster: true))
                    .Field("health", monster.Health).Field("maxHealth", monster.MaxHealth).Field("state", monster.State.ToString())
                    .Field("leash", float.IsPositiveInfinity(monster.BoundRadius) ? -1 : monster.BoundRadius)
                    .Field("drawn", drawn != null).Field("pixels", drawn?.Width ?? 0).Field("tall", drawn?.Height ?? 0)
                    .Field("bar", drawn?.Bar ?? 0).Field("feet", drawn?.Feet ?? 0).Field("scale", drawn?.Scale ?? 0)
                    .Close('}')));
            }
            int px = TileMap.Cell(player.Position.X), py = TileMap.Cell(player.Position.Y);
            return new Json('{').Field("monsters", list.Raw(']')).Field("here", world.Clearance.At(px, py)).Close('}');
        }

        // The rooms of the world: which generator, how many of each role, how many have a chunk, the ways shut by a
        // cracked wall, and the tiles the rooms brought.
        static string Rooms(GameRoot root)
        {
            var generated = root.HostGenerated;
            var json = new Json('{').Field("generator", generated?.Version ?? 0);
            var rooms = generated?.Rooms;
            if (rooms == null) return json.Field("rooms", 0).Close('}');
            json.Field("rooms", rooms.Nodes.Count(n => n.Kind == RoomKind.Room));
            json.Field("chunks", rooms.Nodes.Count(n => n.Chunk != null));
            json.Field("cracked", rooms.Edges.Count(e => e.Kind == RoomEdgeKind.Cracked));
            json.Field("marks", rooms.Marks.Count);
            json.Field("roads", generated.Roads.Count(r => r.Kind == RoadKind.Road));
            json.Field("byways", generated.Roads.Count(r => r.Kind == RoadKind.Link));
            json.Field("bywayWalls", generated.Roads.Count(r => r.Kind == RoadKind.Link && r.Cracked != null));
            json.Field("roadRooms", generated.Roads.Where(r => r.Kind == RoadKind.Road).Sum(r => r.Rooms.Count));
            var roles = new Json('{');
            foreach (RoomRole role in Enum.GetValues(typeof(RoomRole)))
                roles.Field(role.ToString().ToLowerInvariant(), rooms.Nodes.Count(n => n.Kind == RoomKind.Room && n.Role == role));
            json.Field("roles", new RawJson(roles.Close('}')));
            return json.Close('}');
        }

        // The tile nearest (x, y), by rings outward, that passes the test.
        static readonly Vec2[] WildOffsets = { new Vec2(10, 0), new Vec2(-10, 0), new Vec2(0, 10), new Vec2(0, -10), new Vec2(7, 7), new Vec2(-7, 7), new Vec2(7, -7), new Vec2(-7, -7) };

        internal static Vec2? Nearest(TileMap map, int x, int y, Func<int, int, bool> test)
        {
            int reach = Math.Max(map.Width, map.Height);
            for (int ring = 0; ring < reach; ring++)
            {
                for (int dx = -ring; dx <= ring; dx++)
                {
                    for (int dy = -ring; dy <= ring; dy++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != ring) continue;
                        int cx = x + dx, cy = y + dy;
                        if (map.InBounds(cx, cy) && test(cx, cy)) return TileMap.Center(cx, cy);
                    }
                }
            }
            return null;
        }

        // The play mode scenes (FeatureTests), laid around the player.
        static void Scene(GameRoot root, string scene)
        {
            // The lava fields' and the abyss's (Playtest.LavaVoid.cs, B4b).
            if (LavaVoidScene(root, scene)) return;
            // Where the stars fell (Playtest.Starfall.cs, LC2).
            if (StarfallScene(root, scene)) return;
            var world = root.HostWorld;
            var player = root.HostPlayer;
            var loot = root.LootSheet;
            int px = TileMap.Cell(player.Position.X), py = TileMap.Cell(player.Position.Y);
            (int X, int Y) Near(int dx, int dy) => (px + dx, py + dy);
            void Lay(params (int X, int Y, TileType Type)[] tiles)
            {
                foreach (var (x, y, type) in tiles) world.Build(x, y, type);
            }
            var none = Array.Empty<(MaterialDefinition, int)>();
            Enemy Spawn(string monster, Vec2 at, float health)
            {
                var enemy = world.SpawnEnemy(root.MonsterSheet.Find(monster), at);
                enemy.MaxHealth = enemy.Health = health;
                return enemy;
            }

            switch (scene)
            {
                // The pyromancer (W1, Docs/ClassW1/pyromancer.md): five tough slimes bunched two to three tiles east, to
                // stack, set off and pass burn stacks on, and to set burning ground under (sweep.js pyromancer).
                case "pyro":
                    foreach (var (dx, dy) in new[] { (2f, 0f), (2.5f, 1f), (2.5f, -1f), (3.2f, 0.5f), (3.2f, -0.5f) })
                        Spawn("slime", player.Position + new Vec2(dx, dy), 50000);
                    return;
                // The cryomancer (W1, Docs/ClassW1/cryomancer.md): four tough slimes close east, inside 서리 고리's
                // reach, to stack frost on, freeze, shatter and wall off (sweep.js cryomancer).
                case "cryo":
                    foreach (var (dx, dy) in new[] { (1.5f, 0f), (1.7f, 0.8f), (1.7f, -0.8f), (2f, 0f) })
                        Spawn("slime", player.Position + new Vec2(dx, dy), 50000);
                    return;
                // The electromancer (W1, Docs/ClassW1/electromancer.md): six tough slimes in a loose line east, a jump
                // (4.5 tiles) apart at most, for lightning to jump along, shock, paralyse and charge on (sweep.js electromancer).
                case "electro":
                    foreach (var (dx, dy) in new[] { (2f, 0f), (3f, 0.8f), (4f, -0.6f), (5f, 0.4f), (6f, -0.8f), (7f, 0.6f) })
                        Spawn("slime", player.Position + new Vec2(dx, dy), 50000);
                    return;
                // The ranger (W1, Docs/ClassW1/ranger.md): four tough slimes three to six tiles east, past where a dash
                // lands, to stack marks on, mark with 사냥꾼의 표식 and spring traps under (sweep.js ranger).
                case "ranger":
                    foreach (var (dx, dy) in new[] { (3f, 0f), (4f, 0.8f), (5f, -0.8f), (6f, 0f) })
                        Spawn("slime", player.Position + new Vec2(dx, dy), 50000);
                    return;
                // The priest (Docs/ClassW1/priest.md): three tough slimes four tiles east, for 신성 폭발 and the light of
                // 천상의 은총 to fall on, out of the way of the heals and shields (sweep.js priest).
                case "priest":
                    foreach (var (dx, dy) in new[] { (4f, 0f), (4.5f, 1f), (4.5f, -1f) })
                        Spawn("slime", player.Position + new Vec2(dx, dy), 50000);
                    return;
                // The berserker (Docs/ClassW1/berserker.md): three tough slimes right ahead (1.5 tiles east) for 피의 베기 and
                // 회오리, one five tiles east for 사슬 끌기 to drag in (sweep.js berserker).
                case "berserker":
                    foreach (var (dx, dy) in new[] { (1.5f, 0f), (1.7f, 0.9f), (1.7f, -0.9f), (5f, 0f) })
                        Spawn("slime", player.Position + new Vec2(dx, dy), 50000);
                    return;
                // The knight (Docs/ClassW1/knight.md): three tough slimes right ahead (1.5 tiles east) to bash, block and
                // whirl at, two four tiles east for 도발 and 방패 던지기 to reach (sweep.js knight).
                case "knight":
                    foreach (var (dx, dy) in new[] { (1.5f, 0f), (1.7f, 0.9f), (1.7f, -0.9f), (4f, 0.6f), (4f, -0.6f) })
                        Spawn("slime", player.Position + new Vec2(dx, dy), 50000);
                    return;
                // The rogue (Docs/ClassW2/rogue.md): a tough slime right ahead to stab, and four more three to four
                // tiles east, near enough to notice one who is not hidden (sweep.js rogue).
                case "rogue":
                    foreach (var (dx, dy) in new[] { (1.3f, 0f), (3.5f, 0.8f), (3.5f, -0.8f), (4f, 0f), (4.5f, 0.6f) })
                        Spawn("slime", player.Position + new Vec2(dx, dy), 50000);
                    return;
                // The samurai (Docs/ClassW2/samurai.md): a tough slime two tiles ahead on the line of a draw, and three
                // more round about for 벚꽃 베기 and 천본앵 (sweep.js samuraiclass).
                case "samuraiclass":
                    foreach (var (dx, dy) in new[] { (2f, 0f), (3.5f, 0f), (1.5f, 1.5f), (1.5f, -1.5f) })
                        Spawn("slime", player.Position + new Vec2(dx, dy), 50000);
                    return;
                // The necromancer (Docs/ClassW2/necromancer.md): three weak slimes ahead to fell for corpses and souls,
                // and three tough ones a little further for the curse, the drain, the plague and the skeletons (sweep.js necromancer).
                case "necromancer":
                    foreach (var (dx, dy) in new[] { (2f, 0.5f), (2f, -0.5f), (2.5f, 0f) })
                        Spawn("slime", player.Position + new Vec2(dx, dy), 1);
                    foreach (var (dx, dy) in new[] { (4f, 0f), (4.5f, 1f), (4.5f, -1f) })
                        Spawn("slime", player.Position + new Vec2(dx, dy), 50000);
                    return;
                // The druid (Docs/ClassW2/druid.md): four tough slimes close ahead for the claws, the maul and the roots,
                // and for the bear's and the treant's taunt to draw (sweep.js druid).
                case "druid":
                    foreach (var (dx, dy) in new[] { (1.8f, 0f), (2.4f, 0.8f), (2.4f, -0.8f), (3.5f, 0f) })
                        Spawn("slime", player.Position + new Vec2(dx, dy), 50000);
                    return;
                // The monk (Docs/ClassW2/monk.md): four tough slimes close ahead for the gauntlet's flurry, 연타권, 붕권,
                // 흘려보내기 and 손짓 to draw (sweep.js monk).
                case "monk":
                    foreach (var (dx, dy) in new[] { (1.3f, 0f), (1.8f, 0.7f), (1.8f, -0.7f), (2.6f, 0f) })
                        Spawn("slime", player.Position + new Vec2(dx, dy), 50000);
                    return;
                // The warden (Docs/ClassW2/warden.md): a crystal shooter five and a half east whose straight thorns the barrier raised
                // three ahead stops (a spore shooter's sacs are lobbed over it; slimes would break the wall first: its
                // health is the ward times a share of the most life);
                // then "wardenmobs", four tough slimes about the barrier's place for the seal to bind (sweep.js wardenclass).
                // The floor five wide from the player to past the shooter is cleared first, so the map's rock does not hide it.
                case "warden":
                    for (int dy = -2; dy <= 2; dy++)
                        for (int dx = -1; dx <= 8; dx++) world.Build(px + dx, py + dy, TileType.Floor);
                    Spawn("crystal_shooter", player.Position + new Vec2(5.5f, 0.3f), 50000);
                    return;
                case "wardenmobs":
                    foreach (var (dx, dy) in new[] { (3.2f, 0f), (3.6f, 0.7f), (3.6f, -0.7f), (4.2f, 0f) })
                        Spawn("slime", player.Position + new Vec2(dx, dy), 50000);
                    return;
                // The bard (Docs/ClassW2/bard.md): four tough slimes two to three east, within 불협화음's and 자장가's four
                // and five round the player, for 음표, 메아리 and the songs to be seen on (sweep.js bardclass).
                case "bard":
                    foreach (var (dx, dy) in new[] { (2f, 0f), (2.5f, 0.8f), (2.5f, -0.8f), (3.2f, 0f) })
                        Spawn("slime", player.Position + new Vec2(dx, dy), 50000);
                    return;
                // The chronomancer (Docs/ClassW2/chronomancer.md): four tough slimes two to three east, inside 감속장's three
                // and 정지's four, for 시간 화살, 노화 and the fields to be seen on (sweep.js chronoclass).
                case "chrono":
                    foreach (var (dx, dy) in new[] { (2f, 0f), (2.5f, 0.8f), (2.5f, -0.8f), (3.2f, 0f) })
                        Spawn("slime", player.Position + new Vec2(dx, dy), 50000);
                    return;
                // The gunner (Docs/ClassW3/gunner.md): tough slimes three to seven tiles east, two on one line for the shots
                // that go through, the rest round them for buckshot and the keg (sweep.js gunner).
                case "gunner":
                    foreach (var (dx, dy) in new[] { (3f, 0f), (3.6f, 0.9f), (3.6f, -0.9f), (5f, 0f), (6f, 0.8f), (7f, 0f) })
                        Spawn("slime", player.Position + new Vec2(dx, dy), 50000);
                    return;
                // The hunter (Docs/ClassW3/hunter.md): tough slimes four to six tiles east, far enough that a trap is down
                // before they walk over it (sweep.js hunter).
                case "hunter":
                    foreach (var (dx, dy) in new[] { (4f, 0f), (4.6f, 0.8f), (4.6f, -0.8f), (5.5f, 0.3f), (6f, -0.4f) })
                        Spawn("slime", player.Position + new Vec2(dx, dy), 50000);
                    return;
                // The artillerist (Docs/ClassW3/artillery.md): tough slimes three to seven tiles east, two of them near enough
                // for the scatter turret and three in a bunch for the mortar (sweep.js artillery).
                case "artillery":
                    foreach (var (dx, dy) in new[] { (3.6f, 0.4f), (4.2f, -0.6f), (6f, 0f), (6.5f, 0.7f), (6.5f, -0.7f), (7.2f, 0.1f) })
                        Spawn("slime", player.Position + new Vec2(dx, dy), 50000);
                    return;
                // The alchemist (Docs/ClassW3/alchemist.md): tough slimes three to four tiles east, inside one pool of two
                // tiles thrown between them (sweep.js alchemist).
                case "alchemist":
                    foreach (var (dx, dy) in new[] { (3f, 0.3f), (3.6f, 0.9f), (3.6f, -0.8f), (4.3f, 0f) })
                        Spawn("slime", player.Position + new Vec2(dx, dy), 50000);
                    return;
                // The summoner (Docs/ClassW1/summoner.md): six tough slimes four to six tiles east, past where the
                // summons wander, for them to go after on their own (sweep.js summoner).
                case "summoner":
                    foreach (var (dx, dy) in new[] { (4f, 0f), (4.5f, 1.2f), (4.5f, -1.2f), (5.5f, 0.6f), (5.5f, -0.6f), (6f, 0f) })
                        Spawn("slime", player.Position + new Vec2(dx, dy), 50000);
                    return;
                // Boss control (W1 R4 뒤, Docs/ClassW1/README.md): the cave warden, tough, four tiles east in a small arena of
                // its own, and three tough slimes right ahead for 광기의 함성 to scare (sweep.js bosscontrol).
                case "bosscontrol":
                {
                    var warden = root.BossSheet?.Bosses.FirstOrDefault(b => b.Id == "cave_warden") ?? throw new ArgumentException("no boss 'cave_warden'");
                    var standing = world.PlaceBoss(warden, player.Position + new Vec2(4, 0), 6);
                    // The warden wakes by its plates; here at once, the player its fighter. Its health after the waking,
                    // which counts it anew.
                    world.Wake(standing);
                    standing.MaxHealth = standing.Health = 500000;
                    // As a boss's own: a field monster on a boss's ground is put off it (KeepOutOfBossGrounds).
                    foreach (var (dx, dy) in new[] { (1.5f, 0f), (1.7f, 0.9f), (1.7f, -0.9f) })
                        Spawn("slime", player.Position + new Vec2(dx, dy), 50000).FromBoss = true;
                    return;
                }
                // Boss gates (Docs/LevelCurve.md XP2): "sealed" puts the player back before the first gate, at its cap
                // (the warden's level and three) with three fifths of a level sealed; "unseal" passes the next gate, so
                // the seal comes in.
                case "sealed":
                {
                    world.RestoreGate(player, "", 0, fromBeforeGates: false);
                    int cap = world.LevelCap(player);
                    world.GainExperience(player, Math.Max(0, Leveling.TotalFor(cap) - player.Experience) + LevelGates.SealLimit(cap) * 3 / 5);
                    break;
                }
                case "unseal":
                    if (world.NextGate(player) is int next && next >= 0) world.PassGate(player, LevelGates.All[next].Boss);
                    break;
                // The ultimate slot (Docs/ClassW0.md W0b): a warrior at the stand-in ultimate's level with it learned and
                // ready, three slimes round them to strike.
                case "ultimate":
                {
                    var warrior = root.ClassSheet.Find("warrior");
                    if (!player.Classes.Contains(warrior)) player.ChangeKit(new[] { warrior }, null);
                    var splitter = root.ClassSheet.Skills.First(k => k.Id == "judgement_sword");
                    world.PassGatesTo(player, splitter.Level);
                    if (player.Level < splitter.Level) world.GainExperience(player, Leveling.TotalFor(splitter.Level) - player.Experience);
                    if (!player.Knows(splitter)) world.LearnSkill(player.Id, splitter);
                    player.UltimateCooldown = 0;
                    player.InventoryVersion++;
                    for (int i = 0; i < 3; i++) Spawn("slime", player.Position + Vec2.FromAngle(i * 2.1f) * 3, 400);
                    return;
                }
                // The standing layer's pen (묶음 B0): floor round the player; a pen of fence west of them with its corners,
                // T's, a cross, a gate in its bottom run and one in its east run; a mushroom tree north-east and a cottage
                // south-east to stand behind ("depth at").
                // The biome's own set where the player stands (묶음 B1a): open floor round them, one of each of the
                // biome's props in two rows north of them (the dirt cave's, the mushroom forest's; anywhere else the
                // dirt cave's), a lamp already lit to the west and the places' tree to the south-west.
                case "biomes":
                {
                    _biomesAnchor = (px, py);
                    for (int dx = -8; dx <= 8; dx++)
                        for (int dy = -5; dy <= 6; dy++)
                            if (dx != 0 || dy != 0) Lay((px + dx, py + dy, TileType.Floor));
                    var here = root.HostGenerated.Biomes[px, py];
                    // The ice cave's and the sand cave's too (묶음 B2a); a frozen fall under two tiles of rock, as it is laid.
                    // And the crystal cave's and the lake's (묶음 B3a); the lake's islet stands in a pool laid for it.
                    // And the lava zone's and the abyss's (묶음 B4a); the lava zone's rock stands in a pool of lava laid for it.
                    var kinds = LavaVoidProps.Any(here).Count > 0 ? LavaVoidProps.Any(here) : BiomeProps.Of(Biome.Cave);
                    int col = -7;
                    foreach (var kind in kinds)
                    {
                        if (kind.Type == TileType.GiantCap) continue;
                        if (kind.Type == TileType.MossIsle)
                        {
                            // A pool south-east of the player, four tiles by three, the islet in its middle; its bank
                            // (reeds, lily pads) is the client's cover.
                            for (int dx = 3; dx <= 6; dx++)
                                for (int dy = -5; dy <= -3; dy++)
                                    Lay((px + dx, py + dy, TileType.Water));
                            Lay((px + 4, py - 4, TileType.MossIsle), (px + 5, py - 4, TileType.StructurePart));
                            continue;
                        }
                        if (kind.Type == TileType.LavaRock)
                        {
                            // A pool of lava south-east of the player, four tiles by three, the rock in its middle; its
                            // edge (blisters, rafts of crust) is the client's cover.
                            for (int dx = 3; dx <= 6; dx++)
                                for (int dy = -5; dy <= -3; dy++)
                                    Lay((px + dx, py + dy, TileType.Lava));
                            Lay((px + 4, py - 4, TileType.LavaRock));
                            continue;
                        }
                        int w = Structures.Footprint(kind.Type).W;
                        Lay((px + col, py + 3, kind.Type));
                        if (w > 1) Lay((px + col + 1, py + 3, TileType.StructurePart));
                        if (IceSandProps.Hangs(kind.Type))
                            for (int i = 0; i < w; i++) Lay((px + col + i, py + 4, TileType.Wall));
                        col += w + 1;
                    }
                    if (here == Biome.Mushroom) Lay((px + 5, py - 3, TileType.GiantCap));
                    else if (here != Biome.Ice && here != Biome.Sand && here != Biome.Crystal && here != Biome.Lake && here != Biome.Lava && here != Biome.Abyss) Lay((px - 4, py, TileType.LitLamp));
                    Lay((px - 5, py - 3, TileType.MushroomTree));
                    break;
                }
                // The places' things in the look of the biome the player stands in, and that biome's landmarks (묶음 B1c):
                // open floor; a cottage and a cabin north-west, the well, lamp post, signpost, bench, flowerbed and crates
                // north-east; south of the player the dirt cave's miner's hut with its yard and a drift's frame under
                // three tiles of rock, or in the mushroom forest (and anywhere else) a wide fairy ring and a small one.
                case "places":
                {
                    _placesAnchor = (px, py);
                    for (int dx = -10; dx <= 10; dx++)
                        for (int dy = -9; dy <= 7; dy++)
                            if (dx != 0 || dy != 0) Lay((px + dx, py + dy, TileType.Floor));
                    void Set((int X, int Y, TileType Type)[] things, int left, int bottom)
                    {
                        foreach (var (dx, dy, type) in things)
                        {
                            var (w, h) = Structures.Footprint(type);
                            for (int j = 0; j < h; j++)
                                for (int i = 0; i < w; i++)
                                    Lay((left + dx + i, bottom + dy + j, i == 0 && j == 0 ? type : TileType.StructurePart));
                        }
                    }
                    Set(new[]
                    {
                        (-9, 3, TileType.Cottage), (-4, 3, TileType.Cabin), (1, 3, TileType.Well), (3, 3, TileType.LampPost), (5, 3, TileType.Signpost),
                        (7, 3, TileType.Bench), (1, 5, TileType.Flowerbed), (3, 5, TileType.Crates),
                    }, px, py);
                    if (root.HostGenerated.Biomes[px, py] == Biome.Ice)
                    {
                        // 묶음 B2a: the beast in ice with its crystals, and the keep's two rows of columns.
                        Set(IceSandProps.FrozenBeast, px - 9, py - 8);
                        Set(IceSandProps.IceRuin, px + 2, py - 7);
                    }
                    else if (root.HostGenerated.Biomes[px, py] == Biome.Sand)
                    {
                        // The giant skull with its ribs, and the temple's front under five tiles of rock.
                        Set(IceSandProps.GiantSkull, px - 9, py - 7);
                        for (int dx = 3; dx <= 7; dx++) Lay((px + dx, py - 2, TileType.Wall));
                        Set(IceSandProps.TempleFront, px + 2, py - 6);
                    }
                    else if (root.HostGenerated.Biomes[px, py] == Biome.Crystal)
                    {
                        // 묶음 B3a: the giant geode with its crystals, and the arch (two piers, the span walked under).
                        Set(CrystalLakeProps.GiantGeode, px - 9, py - 8);
                        Set(CrystalLakeProps.CrystalArch, px + 2, py - 7);
                    }
                    else if (root.HostGenerated.Biomes[px, py] == Biome.Lake)
                    {
                        // A pool with the sunken boat in it, and the old wheel on the bank of another.
                        for (int dx = -9; dx <= -4; dx++)
                            for (int dy = -7; dy <= -4; dy++)
                                Lay((px + dx, py + dy, TileType.Water));
                        Set(CrystalLakeProps.SunkenBoat, px - 8, py - 7);
                        for (int dx = 6; dx <= 8; dx++)
                            for (int dy = -7; dy <= -4; dy++)
                                Lay((px + dx, py + dy, TileType.Water));
                        Set(CrystalLakeProps.OldWheel, px + 3, py - 7);
                    }
                    else if (root.HostGenerated.Biomes[px, py] == Biome.Lava)
                    {
                        // 묶음 B4a: the fallen chimney among its slag, and the giant anvil.
                        Set(LavaVoidProps.FallenChimney, px - 9, py - 8);
                        Set(LavaVoidProps.GiantAnvil, px + 2, py - 8);
                    }
                    else if (root.HostGenerated.Biomes[px, py] == Biome.Abyss)
                    {
                        // The broken gate with its chain posts, and the star altar in its ring of shards.
                        Set(LavaVoidProps.BrokenGate, px - 9, py - 8);
                        Set(LavaVoidProps.StarAltar, px + 2, py - 8);
                    }
                    else if (root.HostGenerated.Biomes[px, py] == Biome.Cave)
                    {
                        Set(BiomeLandmarks.MinerHut, px - 9, py - 7);
                        for (int dx = 3; dx <= 5; dx++) Lay((px + dx, py - 2, TileType.Wall));
                        Set(BiomeLandmarks.MineFrame, px + 2, py - 7);
                    }
                    else
                    {
                        Set(BiomeLandmarks.FairyRing, px - 9, py - 8);
                        Set(BiomeLandmarks.SmallRing, px + 3, py - 7);
                    }
                    world.MonstersHold = true;
                    break;
                }
                case "depth":
                    _depthAnchor = (px, py);
                    for (int dx = -8; dx <= 7; dx++)
                        for (int dy = -7; dy <= 5; dy++)
                            if (dx != 0 || dy != 0) Lay((px + dx, py + dy, TileType.Floor));
                    for (int row = 0; row < DepthPen.Length; row++)
                    {
                        for (int col = 0; col < DepthPen[row].Length; col++)
                        {
                            char c = DepthPen[row][col];
                            if (c == '.') continue;
                            Lay((px - 6 + col, py + 2 - row, c == 'G' ? TileType.Door : TileType.Fence));
                        }
                    }
                    Lay((px + 3, py + 2, TileType.MushroomTree), (px + 2, py - 6, TileType.Cottage));
                    for (int dx = 0; dx < 4; dx++)
                        for (int dy = 0; dy < 3; dy++)
                            if (dx != 0 || dy != 0) Lay((px + 2 + dx, py - 6 + dy, TileType.StructurePart));
                    world.MonstersHold = true;
                    break;
                // The encounter windows' things (Docs/UiRework.md U3): floor round the player, a chest west, a workbench
                // east, an anvil two tiles north, each with its [… 열기] over it; stone, copper ore, essence and iron bars
                // in the bag to put away, make and refine with.
                case "encounter":
                    for (int dx = -3; dx <= 3; dx++)
                        for (int dy = -2; dy <= 2; dy++)
                            if (dx != 0 || dy != 0) Lay((px + dx, py + dy, TileType.Floor));
                    Lay((px - 1, py, TileType.Chest), (px + 1, py, TileType.Workbench), (px, py + 2, TileType.Anvil));
                    foreach (var (id, count) in new[] { ("stone", 20), ("copper_ore", 12), ("copper_bar", 6), ("essence", 40), ("iron_bar", 10) })
                    {
                        var material = loot.FindMaterial(id);
                        if (material != null) player.Inventory.AddMaterial(material, count);
                    }
                    player.InventoryVersion++;
                    break;
                // The smith's work (Docs/ElementRework.md 4.4): an iron sword in hand, an anvil two tiles north, and the
                // essence and materials to put each element on it, twice over.
                case "enchant":
                    for (int dx = -3; dx <= 3; dx++)
                        for (int dy = -2; dy <= 2; dy++)
                            if (dx != 0 || dy != 0) Lay((px + dx, py + dy, TileType.Floor));
                    Lay((px, py + 2, TileType.Anvil));
                    // Numbered as the world's own pieces are: 0 reads as nothing picked at the anvil.
                    world.WearForTest(player, Plain(loot, "iron_sword", Rarity.Rare, 0));
                    player.Inventory.AddMaterial(loot.FindMaterial(World.Essence), 40);
                    foreach (var element in World.ElementOrder)
                        if (World.EnchantCost(player.Equipment[ItemSlot.Weapon], element, loot) is var (_, needed, each))
                            player.Inventory.AddMaterial(needed, each * 2);
                    player.InventoryVersion++;
                    break;
                // The bosses' gear (Docs/CraftingCombos.md 4.2): a workbench east and an anvil two tiles north, and what one
                // weapon of the gate's two keepers and one armour piece of the cave's keeper take, no boss beaten yet.
                case "bossgear":
                    for (int dx = -3; dx <= 3; dx++)
                        for (int dy = -2; dy <= 2; dy++)
                            if (dx != 0 || dy != 0) Lay((px + dx, py + dy, TileType.Floor));
                    Lay((px + 1, py, TileType.Workbench), (px, py + 2, TileType.Anvil));
                    foreach (var wanted in new[] { world.Forge.Of("gate_twins").First(g => g.Item.Slot == ItemSlot.Weapon), world.Forge.Of("cave_warden").First(g => g.Item.Slot != ItemSlot.Weapon) })
                        foreach (var (material, count) in wanted.Recipe.Ingredients) player.Inventory.AddMaterial(material, count);
                    player.InventoryVersion++;
                    break;
                // The gear cores (Docs/CraftingCombos.md): every core but the antlion's and the ember keeper's, which are to be traded for; the
                // makings of an iron sword and of two cores put into the armour worn; two cores on the ground.
                case "combine":
                {
                    for (int dx = -5; dx <= 3; dx++)
                        for (int dy = -2; dy <= 2; dy++)
                            if (dx != 0 || dy != 0) Lay((px + dx, py + dy, TileType.Floor));
                    Lay((px + 1, py, TileType.Workbench));
                    world.WearForTest(player, Plain(loot, "iron_sword", Rarity.Rare, 0));
                    world.WearForTest(player, Plain(loot, "iron_armor", Rarity.Rare, 0));
                    void Give(IEnumerable<(MaterialDefinition Material, int Count)> cost, GearCore but)
                    {
                        foreach (var (material, count) in cost) if (material.Id != but.Id) player.Inventory.AddMaterial(material, count);
                    }
                    var first = loot.CoreOf("core_cave_warden");
                    var traded = loot.CoreOf("core_antlion");
                    Give(Combining.CostOf(Combining.Frames(loot).First(r => r.Item.Id == "iron_sword"), first, loot), first);
                    for (int i = 0; i < 2; i++) Give(Combining.CostOf(player.Equipment[ItemSlot.Chest], first, loot), first);
                    // Of the twin keepers each has a core of its own, for shards of its own.
                    var twin = loot.CoreOf("core_gate_twins_ember");
                    foreach (var core in new[] { traded, twin }) Give(Combining.TradeFor(core, world.Forge, loot), core);
                    foreach (var core in loot.Cores) if (core != traded && core != twin) player.Inventory.AddMaterial(loot.FindMaterial(core.Id), 1);
                    world.DropMaterial(loot.FindMaterial("core_lava_titan"), player.Position + new Vec2(-4, 1));
                    world.DropMaterial(loot.FindMaterial("core_frost"), player.Position + new Vec2(-4, -1));
                    player.InventoryVersion++;
                    break;
                }
                // Every boss that leaves gear beaten once: the fullest that window gets.
                case "bossbeaten":
                    foreach (var beaten in world.Forge.Bosses) world.ForceRecord(player, RecordKind.Boss, beaten.Id);
                    break;
                // On the nearest dungeon gate with the monsters held (묶음 5a): its button shows over it.
                case "dungeon":
                    var gate = world.Gates.Where(g => !g.Cellar).OrderBy(g => Vec2.Distance(g.Center, player.Position)).FirstOrDefault()
                        ?? throw new InvalidOperationException("no gate: not a world of rooms, or no gate room");
                    world.MonstersHold = true;
                    player.Position = Game.Core.Collision.Resolve(world.Map, gate.Center, World.PlayerRadius);
                    player.Corrections++;
                    break;
                // A pack of five slimes east of the player, the nearest six tiles off and the furthest eleven (most out
                // of sight), standing still under "monsters hold" until let go (2026-11-22, Docs/WorldRework.md 무리).
                case "pack":
                    var members = new List<Enemy>();
                    for (int i = 0; i < 5; i++)
                    {
                        var at = player.Position + new Vec2(6 + i * 1.3f, (i % 2 == 0 ? 1 : -1) * (i * 0.4f));
                        if (!Game.Core.Collision.Overlaps(world.Map, at, 0.45f, monster: true)) members.Add(Spawn("slime", at, 5000));
                    }
                    world.Gather(members);
                    break;
                // A field elite's camp in small (2026-11-22, Docs/WorldRework.md 들판 정예): a leader of mushroom
                // soldiers with fire and guard, three slimes round it, six tiles east; three fierce champion beetles six
                // tiles west. Under "monsters hold" they stand until let go.
                // The size classes side by side (B0b): each where a body its size fits, east of the player.
                case "sizes":
                    world.MonstersHold = true;
                    foreach (var (id, dx) in new[] { ("glow_bat", 2f), ("slime", 3.5f), ("big_slime", 5.5f), ("slime_king", 9f) })
                    {
                        var made = world.SpawnFitting(root.MonsterSheet.Find(id), player.Position + new Vec2(dx, 0));
                        if (made != null) made.MaxHealth = made.Health = 5000;
                    }
                    break;
                // B1c: by the nearest camp trapdoor with the monsters held (its button says what opens it).
                case "cellar":
                {
                    world.MonstersHold = true;
                    var trapdoor = NearestCellar(world, player) ?? throw new InvalidOperationException("no camp trapdoor: a world of version 3 has them");
                    var map = world.Map;
                    var stand = Nearest(map, trapdoor.X, trapdoor.Y - 1, (x, y) => Walkable(map, x, y) && !Game.Core.Collision.Overlaps(map, TileMap.Center(x, y), World.PlayerRadius)
                        && Vec2.Distance(TileMap.Center(x, y), trapdoor.Center) <= World.GateReach - 0.5f) ?? trapdoor.Center;
                    player.Position = Game.Core.Collision.Resolve(map, stand, World.PlayerRadius);
                    player.Corrections++;
                    break;
                }
                // B1c: a stalagmite three tiles east of the player and a big beetle three past it, ramming at once (its long
                // warning first): its charge at the player runs into the stalagmite, smashes it and leaves it dazed.
                case "smash":
                {
                    for (int dy = -2; dy <= 2; dy++)
                        for (int dx = -1; dx <= 9; dx++) world.Build(px + dx, py + dy, TileType.Floor);
                    world.Build(px + 3, py, TileType.Stalagmite);
                    var beetle = world.SpawnFitting(root.MonsterSheet.Find("big_beetle"), TileMap.Center(px + 6, py), 1.5f);
                    if (beetle == null) break;
                    beetle.MaxHealth = beetle.Health = 5000;
                    // Its ram at once, at the player (the monsters may be held).
                    world.ForceAttack(beetle, "ram");
                    break;
                }
                // The first two biomes' new kinds (B1b), each where a body its size fits, east of the player in a row.
                case "b1monsters":
                    world.MonstersHold = true;
                    float along = 1.5f;
                    foreach (var id in new[] { "cave_rat", "puffball", "armored_beetle", "glow_shooter", "myconid_captain", "big_beetle", "cap_giant", "slime_mother", "mycelium_mother" })
                    {
                        var kind = root.MonsterSheet.Find(id);
                        along += kind.Radius;
                        var made = world.SpawnFitting(kind, player.Position + new Vec2(along, 0));
                        if (made != null) made.MaxHealth = made.Health = 5000;
                        along += kind.Radius + 0.8f;
                    }
                    break;
                // The ice and sand caves' new kinds (B2b), each where a body its size fits, east of the player in a row.
                case "b2monsters":
                    world.MonstersHold = true;
                    float alongB2 = 1.5f;
                    foreach (var id in new[] { "bomb_scarab", "frost_lord", "frost_wolf", "frost_beetle", "sandstone_beetle", "scorpion_queen", "yeti", "great_worm", "frost_mammoth", "temple_guardian" })
                    {
                        var kind = root.MonsterSheet.Find(id);
                        alongB2 += kind.Radius;
                        var made = world.SpawnFitting(kind, player.Position + new Vec2(alongB2, 0));
                        if (made != null)
                        {
                            made.MaxHealth = made.Health = 5000;
                            // Awake, so the mid-bosses are drawn as themselves, not as statues.
                            (made.TargetId, made.State) = (player.Id, EnemyState.Chase);
                        }
                        alongB2 += kind.Radius + 0.8f;
                    }
                    break;
                // A frost wolf's charge sliding over the ice into a wall (B2b): a lane of ice west of the player to a wall,
                // the wolf three tiles east charging at the player at once.
                case "iceslide":
                {
                    foreach (var monster in world.Enemies.Where(e => Vec2.Distance(e.Position, player.Position) < 30)) monster.Health = 0;
                    for (int dy = -2; dy <= 2; dy++)
                    {
                        for (int dx = -3; dx <= 5; dx++) world.Build(px + dx, py + dy, TileType.IceFloor);
                        world.Build(px - 4, py + dy, TileType.Wall);
                    }
                    var wolf = world.SpawnFitting(root.MonsterSheet.Find("frost_wolf"), TileMap.Center(px + 3, py), 1.5f);
                    if (wolf == null) break;
                    wolf.MaxHealth = wolf.Health = 5000;
                    world.ForceAttack(wolf, "lunge");
                    break;
                }
                // Icicles of the ice halls (B2b): one over the player now and another a tile and a half east.
                case "icicles":
                    world.DropIcicle(player, player.Position);
                    world.DropIcicle(player, player.Position + new Vec2(1.5f, 0));
                    break;
                // The sand cave's buried under falling sand (B2b): a scorpion and a great worm let loose east of the player.
                case "sandfall":
                    foreach (var monster in world.Enemies.Where(e => Vec2.Distance(e.Position, player.Position) < 30)) monster.Health = 0;
                    world.SpawnFitting(root.MonsterSheet.Find("sand_scorpion"), player.Position + new Vec2(5, 0));
                    world.SpawnFitting(root.MonsterSheet.Find("great_worm"), player.Position + new Vec2(8, 0), 1.5f);
                    world.MonstersHold = false;
                    break;
                // The dormant mid-bosses (B2b): a temple guardian east and a frost mammoth west, let loose: statues until
                // someone comes within three tiles or strikes them.
                case "dormant":
                    foreach (var monster in world.Enemies.Where(e => Vec2.Distance(e.Position, player.Position) < 30)) monster.Health = 0;
                    foreach (var (id, dx) in new[] { ("temple_guardian", 7f), ("frost_mammoth", -7f) })
                    {
                        var made = world.SpawnFitting(root.MonsterSheet.Find(id), player.Position + new Vec2(dx, 0), 1.5f);
                        if (made != null) made.MaxHealth = made.Health = 5000;
                    }
                    world.MonstersHold = false;
                    break;
                // The crystal cave's and the lake's new kinds (B3b), each where a body its size fits, east of the player in a row.
                case "b3monsters":
                    world.MonstersHold = true;
                    float alongB3 = 1.5f;
                    foreach (var id in new[] { "crystal_shooter", "prism_wisp", "tide_chief", "crystal_mimic", "tentacle", "mud_slime", "crystal_tortoise", "great_crab", "geode_golem", "moss_turtle" })
                    {
                        var kind = root.MonsterSheet.Find(id);
                        alongB3 += kind.Radius;
                        var made = world.SpawnFitting(kind, player.Position + new Vec2(alongB3, 0));
                        if (made != null)
                        {
                            made.MaxHealth = made.Health = 5000;
                            // Awake, so the mid-bosses and the mimic are drawn as themselves, not as statues or crystals.
                            (made.TargetId, made.State) = (player.Id, EnemyState.Chase);
                        }
                        alongB3 += kind.Radius + 0.8f;
                    }
                    break;
                // Crystal that turns shots (B3b): open floor, and a column of spires four tiles east.
                case "glance":
                    foreach (var monster in world.Enemies.Where(e => Vec2.Distance(e.Position, player.Position) < 30)) monster.Health = 0;
                    for (int dy = -3; dy <= 3; dy++)
                        for (int dx = -2; dx <= 6; dx++)
                            if (dx != 0 || dy != 0) world.Build(px + dx, py + dy, dx == 4 && Math.Abs(dy) <= 2 ? TileType.Spire : TileType.Floor);
                    break;
                // A crystal tortoise's shell (B3b): five tiles east on open floor, facing the player, held.
                case "reflect":
                {
                    foreach (var monster in world.Enemies.Where(e => Vec2.Distance(e.Position, player.Position) < 30)) monster.Health = 0;
                    for (int dy = -3; dy <= 3; dy++)
                        for (int dx = -2; dx <= 8; dx++)
                            if (dx != 0 || dy != 0) world.Build(px + dx, py + dy, TileType.Floor);
                    world.MonstersHold = true;
                    var shell = world.SpawnFitting(root.MonsterSheet.Find("crystal_tortoise"), TileMap.Center(px + 5, py), 1.5f);
                    if (shell == null) break;
                    shell.MaxHealth = shell.Health = 5000;
                    shell.Facing = new Vec2(-1, 0);
                    break;
                }
                // A prism's shot breaking on crystal (B3b): spires in a row three tiles north, a prism wisp six north firing.
                case "prism":
                {
                    foreach (var monster in world.Enemies.Where(e => Vec2.Distance(e.Position, player.Position) < 30)) monster.Health = 0;
                    for (int dy = -1; dy <= 8; dy++)
                        for (int dx = -4; dx <= 4; dx++)
                            if (dx != 0 || dy != 0) world.Build(px + dx, py + dy, dy == 3 && Math.Abs(dx) <= 3 ? TileType.Spire : TileType.Floor);
                    world.MonstersHold = true;
                    var prism = world.SpawnFitting(root.MonsterSheet.Find("prism_wisp"), TileMap.Center(px, py + 6), 1);
                    if (prism == null) break;
                    prism.MaxHealth = prism.Health = 5000;
                    world.ForceAttack(prism, "prism");
                    break;
                }
                // Crystal mimics (B3b): a bat four tiles east and two mimics seven east, one pack, let loose.
                case "mimics":
                {
                    foreach (var monster in world.Enemies.Where(e => Vec2.Distance(e.Position, player.Position) < 30)) monster.Health = 0;
                    var pack = new List<Enemy>();
                    foreach (var (id, dx, dy) in new[] { ("crystal_bat", 4f, 0f), ("crystal_mimic", 7f, -1.2f), ("crystal_mimic", 7f, 1.6f) })
                    {
                        var made = world.SpawnFitting(root.MonsterSheet.Find(id), player.Position + new Vec2(dx, dy), 1.5f);
                        if (made == null) continue;
                        made.MaxHealth = made.Health = 5000;
                        pack.Add(made);
                    }
                    if (pack.Count > 0) world.Gather(pack);
                    world.MonstersHold = false;
                    break;
                }
                // The lake's tentacle (B3b): a channel of water five tiles east, shallows three wide to either side, a
                // tentacle in the near shallows, let loose.
                case "tentacles":
                {
                    foreach (var monster in world.Enemies.Where(e => Vec2.Distance(e.Position, player.Position) < 30)) monster.Health = 0;
                    for (int dy = -5; dy <= 5; dy++)
                        for (int dx = -3; dx <= 9; dx++)
                            if (dx != 0 || dy != 0)
                                world.Build(px + dx, py + dy, dx == 5 && Math.Abs(dy) <= 4 ? TileType.Water : dx >= 2 && dx <= 8 && Math.Abs(dy) <= 4 ? TileType.ShallowWater : TileType.Floor);
                    var tentacle = world.SpawnFitting(root.MonsterSheet.Find("tentacle"), TileMap.Center(px + 4, py), 1);
                    if (tentacle != null) tentacle.MaxHealth = tentacle.Health = 5000;
                    world.MonstersHold = false;
                    break;
                }
                // The lake's shallows (B3b): a strip three wide from the player's tile eight tiles east.
                case "shallows":
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 9; dx++) world.Build(px + dx, py + dy, dx >= 0 && dx <= 8 ? TileType.ShallowWater : TileType.Floor);
                    break;
                // A spore cloud filling a hurt monster (B1b): a myconid at a fifth of its health, a puffball beside it
                // made to go off so its cloud covers it and the player.
                case "spores":
                    world.MonstersHold = true;
                    var hurtOne = Spawn("myconid", player.Position + new Vec2(1.6f, 1f), 400);
                    hurtOne.Health = hurtOne.MaxHealth * 0.2f;
                    var puff = Spawn("puffball", player.Position + new Vec2(1.5f, 0), 50);
                    world.ForceAttack(puff, "burst");
                    break;
                // Rats and a torch (B1b): they come to the edge of its light and no nearer.
                case "torch":
                    var torch = Near(-1, 0);
                    Lay((torch.X, torch.Y, TileType.Torch));
                    for (int i = 0; i < 5; i++) Spawn("cave_rat", player.Position + new Vec2(8.5f, (i - 2) * 0.8f), 5000);
                    world.MonstersHold = false;
                    break;
                case "elite":
                    var spot = player.Position + new Vec2(6, 0);
                    world.MakeEliteHere(root.MonsterSheet.Find("myconid"), spot, EliteRank.Leader, RiftAffix.Fire | RiftAffix.Guard, root.MonsterSheet.Find("slime"), 3);
                    world.MakeEliteHere(root.MonsterSheet.Find("cave_beetle"), player.Position + new Vec2(-6, 0), EliteRank.Champion, RiftAffix.Fierce);
                    break;
                case "combo":
                    for (int i = 0; i < 5; i++) Spawn("slime", player.Position + new Vec2(1.2f, (i - 2) * 0.5f), 5000);
                    root.HoldAttack = true;
                    root.HeldAim = new Vec2(1, 0);
                    break;
                case "machines":
                    var water = Near(4, 3);
                    var wheel = Near(3, 3);
                    var solar = Near(-3, 3);
                    var furnace = Near(0, 4);
                    var tesla = Near(-4, -2);
                    var turret = Near(4, -2);
                    var filter = Near(-2, -4);
                    var harvester = Near(2, -4);
                    var soil = Near(2, -5);
                    Lay((water.X, water.Y, TileType.Water), (wheel.X, wheel.Y, TileType.WaterWheel), (solar.X, solar.Y, TileType.SolarPanel),
                        (furnace.X, furnace.Y, TileType.ArcFurnace), (tesla.X, tesla.Y, TileType.TeslaTower), (turret.X, turret.Y, TileType.Turret),
                        (filter.X, filter.Y, TileType.Filter), (harvester.X, harvester.Y, TileType.Harvester), (soil.X, soil.Y, TileType.Soil));
                    world.RestoreMachine(furnace.X, furnace.Y, 0, 0, null, 0, new[] { (loot.FindMaterial("iron_ore"), 8) }, none);
                    world.RestoreMachine(turret.X, turret.Y, 0, 0, null, 0, new[] { (loot.FindMaterial(World.FireAmmo), 10) }, none);
                    world.RestoreMachine(filter.X, filter.Y, 0, 0, null, 0, none, none, new[] { loot.FindMaterial("iron_ore"), loot.FindMaterial("stone") });
                    world.RestoreMachine(harvester.X, harvester.Y, 1, 0, null, 0, new[] { (loot.FindMaterial("mushroom_spore"), 3) }, none);
                    Spawn("slime", TileMap.Center(turret.X + 2, turret.Y), 5000);
                    break;
                case "defense":
                    var stone = Near(0, 1);
                    var wall = Near(0, 3);
                    Lay((stone.X, stone.Y, TileType.WardStone), (wall.X, wall.Y, TileType.Wall));
                    world.RestoreDefense(1, 0);
                    if (!world.StartDefense(player.Id)) throw new InvalidOperationException("the defense did not start");
                    break;
                case "rift":
                    var altar = Near(0, 1);
                    Lay((altar.X, altar.Y, TileType.RiftAltar));
                    player.Inventory.AddMaterial(loot.FindMaterial(World.RiftShard), 10);
                    player.InventoryVersion++;
                    break;
                case "riftdef":
                    // A rift defense of level 50, stage 1, opened at a gate beside the player and gone into
                    // (World.RiftDefense.cs): the player stands by the tower, before the challenge.
                    var gateTile = Near(0, 1);
                    Lay((gateTile.X, gateTile.Y, TileType.RiftAltar));
                    player.Inventory.AddMaterial(loot.FindMaterial(World.RiftShard), 10);
                    player.InventoryVersion++;
                    if (!world.OpenRiftDefense(player.Id, 50, 1)) throw new InvalidOperationException("the rift did not open");
                    for (int i = World.Ticks(World.EnterSeconds + 0.3f); i > 0; i--) world.Step();
                    break;
                case "riftbuild":
                    // The same with stone and a turret in the bag, stood on the run's open floor facing a free tile
                    // (Docs/RiftDefense.md D2: [놓기] in the rift's column).
                    var buildGate = Near(0, 1);
                    Lay((buildGate.X, buildGate.Y, TileType.RiftAltar));
                    player.Inventory.AddMaterial(loot.FindMaterial(World.RiftShard), 10);
                    if (!world.OpenRiftDefense(player.Id, 50, 1)) throw new InvalidOperationException("the rift did not open");
                    for (int i = World.Ticks(World.EnterSeconds + 0.3f); i > 0; i--) world.Step();
                    var buildRun = world.RiftRuns.Single();
                    var buildLayout = buildRun.Dungeon.Layout;
                    var buildSpot = buildLayout.Rooms
                        .SelectMany(r => Enumerable.Range(r.Left, r.W).SelectMany(x => Enumerable.Range(r.Bottom, r.H).Select(y => (X: x, Y: y))))
                        .Where(t => world.Map[t.X, t.Y] == TileType.Floor && world.Map[t.X, t.Y - 1] == TileType.Floor && world.Map[t.X, t.Y + 1] == TileType.Floor
                            && World.RiftPlaceable(buildLayout, t.X, t.Y) && World.RiftPlaceable(buildLayout, t.X, t.Y + 1))
                        .OrderBy(t => Vec2.Distance(TileMap.Center(t.X, t.Y), buildRun.Tower))
                        .First();
                    player.Position = TileMap.Center(buildSpot.X, buildSpot.Y - 1);
                    player.Facing = new Vec2(0, 1);
                    player.Inventory.AddMaterial(loot.FindMaterial("stone"), 10);
                    player.Inventory.AddMaterial(loot.FindMaterial("turret"), 2);
                    player.InventoryVersion++;
                    break;
                case "riftmachines":
                case "riftcross":
                case "riftcanyon":
                case "riftislands":
                case "riftring":
                {
                    // D4 (Docs/RiftDefense.md): a level 50 rift of the named shape (riftmachines: any), and for riftmachines
                    // the new machines laid round the tower, loaded and powered, and challenged so the first wave meets them.
                    var shapeGate = Near(0, 1);
                    Lay((shapeGate.X, shapeGate.Y, TileType.RiftAltar));
                    player.Inventory.AddMaterial(loot.FindMaterial(World.RiftShard), 10);
                    player.InventoryVersion++;
                    if (scene != "riftmachines")
                        world.RiftShapeNext(scene == "riftcross" ? RiftShape.Cross : scene == "riftcanyon" ? RiftShape.Canyon : scene == "riftislands" ? RiftShape.Islands : RiftShape.Ring);
                    if (!world.OpenRiftDefense(player.Id, 50, 1)) throw new InvalidOperationException("the rift did not open");
                    for (int i = World.Ticks(World.EnterSeconds + 0.3f); i > 0; i--) world.Step();
                    if (scene != "riftmachines") break;
                    var machineRun = world.RiftRuns.Single();
                    var (tx, ty) = machineRun.Dungeon.Layout.RiftTower.Value;
                    var kit = new (int Dx, int Dy, TileType Kind)[]
                    {
                        (-4, 0, TileType.Mortar), (5, 1, TileType.Mortar), (-4, 3, TileType.StardustTurret), (5, -2, TileType.VoidTurret),
                        (0, -4, TileType.MithrilTurret), (1, 5, TileType.RepairPillar), (3, 5, TileType.Generator), (-2, 5, TileType.Wall),
                    };
                    foreach (var (dx, dy, kind) in kit)
                    {
                        int x = tx + dx, y = ty + dy;
                        if (world.Map[x, y] != TileType.Floor || !World.RiftPlaceable(machineRun.Dungeon.Layout, x, y)) continue;
                        world.RiftLayForTest(x, y, kind);
                        if (kind == TileType.Mortar) world.RestoreMachine(x, y, 0, 0, null, 0, new[] { (loot.FindMaterial(World.Shell), 20) }, none);
                        else if (World.IsTurret(kind)) world.RestoreMachine(x, y, 0, 0, null, 0, new[] { (loot.FindMaterial(World.Ammo), 40) }, none);
                        else if (kind == TileType.Generator) world.RestoreMachine(x, y, 0, 0, null, 0, new[] { (loot.FindMaterial("slime_gel"), 20) }, none);
                    }
                    if (!world.RiftChallenge(player.Id)) throw new InvalidOperationException("the challenge was refused");
                    // The challenge sets the tower whole; worn after it so the repair pillar has it to mend.
                    machineRun.TowerHealth = machineRun.TowerMax * 0.6f;
                    for (int i = World.Ticks(World.RiftStartSeconds + 0.3f); i > 0; i--) world.Step();
                    break;
                }
                case "riftwave":
                    // The same, challenged and at its first wave.
                    var waveGate = Near(0, 1);
                    Lay((waveGate.X, waveGate.Y, TileType.RiftAltar));
                    player.Inventory.AddMaterial(loot.FindMaterial(World.RiftShard), 10);
                    player.InventoryVersion++;
                    if (!world.OpenRiftDefense(player.Id, 50, 1)) throw new InvalidOperationException("the rift did not open");
                    for (int i = World.Ticks(World.EnterSeconds + 0.3f); i > 0; i--) world.Step();
                    if (!world.RiftChallenge(player.Id)) throw new InvalidOperationException("the challenge was refused");
                    for (int i = World.Ticks(World.RiftStartSeconds + 0.3f); i > 0; i--) world.Step();
                    break;
                case "roll":
                    // Room to roll three times east and then a wall to roll into (World.Roll.cs).
                    foreach (var monster in world.Enemies.Where(e => Vec2.Distance(e.Position, player.Position) < 30)) monster.Health = 0;
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        for (int dx = -2; dx <= 7; dx++) world.Build(px + dx, py + dy, TileType.Floor);
                        world.Build(px + 8, py + dy, TileType.Wall);
                    }
                    break;
                case "ice":
                case "quicksand":
                    // A lane of the floor east of the player with a wall at its end, to slide along or wade through
                    // (PlayerMotor, Docs/Combat.md 바닥).
                    foreach (var monster in world.Enemies.Where(e => Vec2.Distance(e.Position, player.Position) < 30)) monster.Health = 0;
                    for (int dy = -2; dy <= 2; dy++)
                    {
                        for (int dx = -2; dx <= 11; dx++) world.Build(px + dx, py + dy, dx < 0 ? TileType.Floor : scene == "ice" ? TileType.IceFloor : TileType.Quicksand);
                        world.Build(px + 12, py + dy, TileType.Wall);
                    }
                    break;
                case "skylight":
                    var floor = Near(1, 1);
                    Lay((floor.X, floor.Y, TileType.Skylight));
                    break;
                case "set":
                    var generator = new LootGenerator(loot);
                    foreach (var piece in generator.LegendariesOf(World.RiftLegendaries).Where(b => b.Set != null).GroupBy(b => b.Slot).Select(g => g.First()))
                        player.Equip(generator.RollLegendary(piece, new GameRandom(3)));
                    break;
                default:
                    throw new ArgumentException($"no scene '{scene}'");
            }
        }

        // The pen of "scene depth", its first row the north (dy 2) and its first column dx -6: 'F' fence, 'G' a door
        // (a gate: fences either side).
        static readonly string[] DepthPen =
        {
            "FFFFFFF",
            "F..F..F",
            "F..F..G",
            "FFFFFFF",
            "F..F..F",
            "F..F..F",
            "FGFFFFF",
        };

        static (int X, int Y) _depthAnchor;
        static (int X, int Y) _biomesAnchor;
        static (int X, int Y) _placesAnchor;

        // The state "places" reads (묶음 B1c): the biome at the set, each thing there that is redrawn by biome or is a
        // landmark's (its look or drawing, how it is drawn, its roof's alpha), the world's landmarks by kind, and the
        // tile under the player (a fairy ring's cap is walked through).
        static string PlacesJson(GameRoot root)
        {
            var view = root.View;
            var seen = root.LocalClient;
            var (ax, ay) = _placesAnchor;
            var cells = new Json('[');
            int looks = 0, marks = 0;
            for (int dy = 9; dy >= -10; dy--)
            {
                for (int dx = -11; dx <= 11; dx++)
                {
                    int x = ax + dx, y = ay + dy;
                    if (!seen.Map.InBounds(x, y)) continue;
                    var type = seen.Map[x, y];
                    bool look = PropArt.HasBiomeLook(type), mark = BiomeLandmarks.Is(type);
                    if (!look && !mark) continue;
                    if (look) looks++;
                    else marks++;
                    var (kind, shape, order) = view != null ? view.StandAt(x, y) : ("none", 0, 0);
                    cells.Item(new RawJson(new Json('{').Field("dx", dx).Field("dy", dy).Field("type", type.ToString()).Field("kind", kind).Field("shape", shape)
                        .Field("order", order).Field("alpha", view?.FadeOf(x, y) ?? 1).Close('}')));
                }
            }
            var laid = root.HostGenerated?.BiomeLandmarks;
            int Count(BiomeLandmarkKind kind) => laid?.Count(l => l.Kind == kind) ?? 0;
            int ux = TileMap.Cell(seen.Position.X), uy = TileMap.Cell(seen.Position.Y);
            return new Json('{').Field("biome", seen.Biomes[ax, ay].ToString()).Field("generator", root.HostGenerated?.Version ?? 0)
                .Field("looks", looks).Field("marks", marks).Field("huts", Count(BiomeLandmarkKind.MinerHut)).Field("frames", Count(BiomeLandmarkKind.MineFrame))
                .Field("rings", Count(BiomeLandmarkKind.FairyRing))
                .Field("beasts", Count(BiomeLandmarkKind.FrozenBeast)).Field("ruins", Count(BiomeLandmarkKind.IceRuin))
                .Field("temples", Count(BiomeLandmarkKind.TempleFront)).Field("skulls", Count(BiomeLandmarkKind.GiantSkull))
                // 묶음 B3a: the crystal cave's and the lake's.
                .Field("geodes", Count(BiomeLandmarkKind.GiantGeode)).Field("arches", Count(BiomeLandmarkKind.CrystalArch))
                .Field("boats", Count(BiomeLandmarkKind.SunkenBoat)).Field("wheels", Count(BiomeLandmarkKind.OldWheel))
                // 묶음 B4a: the lava zone's and the abyss's.
                .Field("chimneys", Count(BiomeLandmarkKind.FallenChimney)).Field("anvils", Count(BiomeLandmarkKind.GiantAnvil))
                .Field("gates", Count(BiomeLandmarkKind.BrokenGate)).Field("altars", Count(BiomeLandmarkKind.StarAltar)).Field("under", seen.Map[ux, uy].ToString()).Field("solidUnder", seen.Map.IsSolid(ux, uy))
                .Field("skipped", view?.StandsSkipped ?? 0).Field("renderers", view?.StandRenderers ?? 0)
                .Field("selfOrder", view?.SelfOrder ?? 0).Field("ax", ax).Field("ay", ay).Field("cells", cells.Raw(']')).Close('}');
        }

        // The biome's look round the "scene biomes" set: which biome and generator, its light colour and sound bed, the
        // biome props standing within nine tiles (by kind, and how the view draws each: kind, drawing), the lamps lit and
        // out, what the standing layer drew, and the motes and critters alive against their caps.
        static string BiomesJson(GameRoot root)
        {
            var view = root.View;
            var world = root.HostWorld;
            var seen = root.LocalClient;
            var (ax, ay) = _biomesAnchor;
            var biome = seen.Biomes[ax, ay];
            var kinds = new SortedDictionary<string, int>();
            var cells = new Json('[');
            int lit = 0, unlit = 0, trees = 0;
            for (int dy = 9; dy >= -9; dy--)
            {
                for (int dx = -9; dx <= 9; dx++)
                {
                    int x = ax + dx, y = ay + dy;
                    if (!seen.Map.InBounds(x, y)) continue;
                    var type = seen.Map[x, y];
                    if (type == TileType.MushroomTree) trees++;
                    if (!BiomeProps.Is(type)) continue;
                    kinds[type.ToString()] = kinds.TryGetValue(type.ToString(), out int n) ? n + 1 : 1;
                    if (type == TileType.LitLamp) lit++;
                    if (type == TileType.UnlitLamp) unlit++;
                    var (kind, shape, order) = view != null ? view.StandAt(x, y) : ("none", 0, 0);
                    cells.Item(new RawJson(new Json('{').Field("dx", dx).Field("dy", dy).Field("type", type.ToString()).Field("kind", kind).Field("shape", shape)
                        .Field("order", order).Field("alpha", view?.FadeOf(x, y) ?? 1).Close('}')));
                }
            }
            var counts = new Json('{');
            foreach (var pair in kinds) counts.Field(pair.Key, pair.Value);
            // 묶음 B3a: the lake's water's edge within nine tiles (reeds on the bank and in the shallows, lily pads), and
            // the pools' tiles there.
            // 묶음 B4a: the lava zone's lava's edge the same way (blisters of cooled lava on the bank, rafts of crust on
            // the lava), and the lava's tiles there.
            int reeds = 0, pads = 0, pools = 0, bubbles = 0, rafts = 0, lava = 0;
            for (int dy = -9; dy <= 9; dy++)
                for (int dx = -9; dx <= 9; dx++)
                {
                    int x = ax + dx, y = ay + dy;
                    if (!seen.Map.InBounds(x, y)) continue;
                    if (seen.Map[x, y] == TileType.Water) pools++;
                    if (seen.Map[x, y] == TileType.Lava) lava++;
                    var pick = Decor.On(seen.Map, seen.Seed, seen.Biomes[x, y], x, y).Kind;
                    if (pick == DecorKind.Reeds) reeds++;
                    else if (pick == DecorKind.LilyPad) pads++;
                    else if (pick == DecorKind.LavaBubble) bubbles++;
                    else if (pick == DecorKind.CrustRaft) rafts++;
                }
            var tint = WorldLights.BiomeTint(biome);
            int clouds = world.Hazards.Count(h => h.Shape == HazardShape.Balm);
            return new Json('{').Field("biome", biome.ToString()).Field("generator", root.HostGenerated?.Version ?? 0)
                .Field("tint", tint.A == 0 ? "" : "#" + Sprites.Key(tint))
                // The crystal cave's light breathes between its tint and this (WorldLights.CrystalSky); what it is now.
                .Field("tintOther", biome == Biome.Crystal ? "#" + Sprites.Key(WorldLights.CrystalSky) : "")
                .Field("tintNow", tint.A == 0 ? "" : "#" + Sprites.Key(WorldLights.BiomeTint(biome, Settings.ReduceMotion ? 0 : UnityEngine.Time.time, ax, ay)))
                .Field("reeds", reeds).Field("pads", pads).Field("pools", pools).Field("bubbles", bubbles).Field("rafts", rafts).Field("lava", lava)
                // In the abyss every light reaches this much of its radius (1 anywhere else).
                .Field("lightReach", biome == Biome.Abyss ? LavaVoidLight.TorchDim : 1).Field("glow", WorldLights.BiomeGlow(biome)).Field("ambience", Music.AmbienceNow)
                .Field("kinds", new RawJson(counts.Close('}'))).Field("lit", lit).Field("unlit", unlit).Field("trees", trees).Field("clouds", clouds)
                .Field("litHere", TileLight.Lit(seen.Map, seen.Tiles, seen.Position, 6))
                .Field("props", view?.PropsDrawn ?? 0).Field("decor", view?.DecorDrawn ?? 0).Field("skipped", view?.StandsSkipped ?? 0)
                .Field("renderers", view?.StandRenderers ?? 0).Field("rustled", view?.Rustled ?? 0)
                .Field("motes", view?.MotesDrawn ?? 0).Field("moteCap", WorldView.MoteCap).Field("critters", view?.CrittersAlive ?? 0)
                .Field("critterCap", WorldView.CritterCap).Field("critterKinds", view?.CritterKinds ?? "").Field("critterAstray", view?.CrittersAstray ?? 0).Field("lamps", view?.LampsInView ?? 0)
                .Field("selfOrder", view?.SelfOrder ?? 0).Field("ax", ax).Field("ay", ay).Field("cells", cells.Raw(']')).Close('}');
        }

        static (int X, int Y) DepthSpot(string name) => name switch
        {
            "tree" => (3, 3),
            "house" => (3, -3),
            "behind" => (-4, 3),
            "front" => (-4, -5),
            "inside" => (-5, 1),
            "gate" => (0, 0),
            "beside" => (5, 3),
            _ => throw new ArgumentException($"no spot '{name}'"),
        };

        // The standing layer's numbers and every standing thing of the pen's area: where (from the anchor), its kind,
        // shape (joined sides; a gate's 1 across, 2 open) and order, and its canopy's alpha.
        static string DepthJson(GameRoot root)
        {
            var view = root.View;
            var cells = new Json('[');
            if (view != null)
            {
                for (int dy = 5; dy >= -7; dy--)
                {
                    for (int dx = -8; dx <= 7; dx++)
                    {
                        int x = _depthAnchor.X + dx, y = _depthAnchor.Y + dy;
                        var (kind, shape, order) = view.StandAt(x, y);
                        if (kind == "none") continue;
                        cells.Item(new RawJson(new Json('{').Field("dx", dx).Field("dy", dy).Field("kind", kind).Field("shape", shape).Field("order", order)
                            .Field("alpha", view.FadeOf(x, y)).Close('}')));
                    }
                }
            }
            return new Json('{').Field("props", view?.PropsDrawn ?? 0).Field("decor", view?.DecorDrawn ?? 0).Field("faded", view?.CanopiesFaded ?? 0)
                .Field("skipped", view?.StandsSkipped ?? 0).Field("renderers", view?.StandRenderers ?? 0).Field("listed", view?.StandsListed ?? 0)
                .Field("atlasPages", PropAtlas.Pages).Field("atlasSprites", PropAtlas.Count).Field("fade", Settings.FadeBehind)
                .Field("selfOrder", view?.SelfOrder ?? 0).Field("ax", _depthAnchor.X).Field("ay", _depthAnchor.Y)
                .Field("cells", cells.Raw(']')).Close('}');
        }

        // A small JSON writer for the answers.
        sealed class Json
        {
            readonly StringBuilder _text = new StringBuilder();
            bool _first = true;

            public Json(char open)
            {
                _text.Append(open);
            }

            public static string Quote(string s) =>
                "\"" + (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "").Replace("\u00A0", " ") + "\"";

            static string Value(object value) => value switch
            {
                null => "null",
                bool b => b ? "true" : "false",
                string s => Quote(s),
                float f => f.ToString("0.##", CultureInfo.InvariantCulture),
                double d => d.ToString("0.##", CultureInfo.InvariantCulture),
                RawJson raw => raw.Text,
                _ => Convert.ToString(value, CultureInfo.InvariantCulture),
            };

            public Json Field(string name, object value)
            {
                if (!_first) _text.Append(',');
                _first = false;
                _text.Append(Quote(name)).Append(':').Append(Value(value));
                return this;
            }

            public Json Item(object value)
            {
                if (!_first) _text.Append(',');
                _first = false;
                _text.Append(Value(value));
                return this;
            }

            public string Close(char close) => _text.Append(close).ToString();

            public RawJson Raw(char close) => new RawJson(Close(close));
        }

        sealed class RawJson
        {
            public RawJson(string text)
            {
                Text = text;
            }

            public string Text { get; }
        }

        static RawJson Rect(Rect rect) =>
            new Json('[').Item(rect.x).Item(rect.y).Item(rect.width).Item(rect.height).Raw(']');

        static RawJson Rects(IEnumerable<Rect> rects)
        {
            var list = new Json('[');
            foreach (var rect in rects) list.Item(Rect(rect));
            return list.Raw(']');
        }

        static RawJson Strings(IEnumerable<string> lines)
        {
            var list = new Json('[');
            foreach (string line in lines) list.Item(line);
            return list.Raw(']');
        }

        static RawJson Counts<T>(IEnumerable<KeyValuePair<T, int>> pairs, Func<T, string> id)
        {
            var map = new Json('{');
            foreach (var pair in pairs) map.Field(id(pair.Key), pair.Value);
            return map.Raw('}');
        }

        // Every button the last frame drew: its label, its rect in points, whether it could be pressed and whether
        // it showed. The skill and quick slots (drawn as panels, pressed through Controls) come as "skill N",
        // "potion", "roll" and "quick N". The screen's size in points comes along, to turn points into the page's pixels.
        static string Buttons(GameRoot root)
        {
            var list = new Json('[');
            foreach (var drawn in Ui.LastDrawn)
            {
                list.Item(new Json('{').Field("label", drawn.Label).Field("row", drawn.Row.Replace('\n', ' ')).Field("rect", Rect(drawn.Rect)).Field("enabled", drawn.Enabled).Field("shown", drawn.Shown).Field("pane", Rect(drawn.Pane)).Raw('}'));
            }
            if (root.Playing && !root.Fallen && !root.BagOpen && !root.MapOpen && !root.Talking)
            {
                int skills = root.SkillCount;
                // The row shown of the eight slots (2026-12-03): "skill <slot>" for its four, at the bar's four places.
                int start = skills > ClassRules.RowSlots ? Controls.SkillRowStart : 0;
                for (int place = 0; place < SkillBar.Shown(skills) && start + place < skills; place++)
                    list.Item(new Json('{').Field("label", $"skill {start + place}").Field("rect", Rect(OnScreen(SkillBar.Area(place, skills)))).Field("enabled", true).Field("shown", true).Raw('}'));
                list.Item(new Json('{').Field("label", "potion").Field("rect", Rect(OnScreen(SkillBar.Area(skills, skills)))).Field("enabled", true).Field("shown", true).Raw('}'));
                list.Item(new Json('{').Field("label", "roll").Field("rect", Rect(OnScreen(SkillBar.RollArea(skills)))).Field("enabled", true).Field("shown", true).Raw('}'));
                list.Item(new Json('{').Field("label", "swap").Field("rect", Rect(OnScreen(SkillBar.WeaponArea(skills)))).Field("enabled", true).Field("shown", true).Raw('}'));
                list.Item(new Json('{').Field("label", "art").Field("rect", Rect(OnScreen(SkillBar.ArtArea(skills)))).Field("enabled", true).Field("shown", true).Raw('}'));
                if (SkillBar.UltimateShown)
                    list.Item(new Json('{').Field("label", "ultimate").Field("rect", Rect(OnScreen(SkillBar.UltimateArea(skills)))).Field("enabled", true).Field("shown", true).Raw('}'));
                for (int slot = 0; slot < Hotbar.Slots; slot++)
                {
                    list.Item(new Json('{').Field("label", $"quick {slot}").Field("rect", Rect(OnScreen(Hotbar.Area(slot, skills)))).Field("enabled", true).Field("shown", true).Raw('}'));
                }
            }
            // The whole screen in points, and the safe area in it (left, top, width, height; the whole screen unless a
            // test stands an inset in, "inset"): the buttons are where they show on the whole screen. The drawn ones are
            // so already (Ui.ToPoints); the skill and quick slots' areas are in the safe area's points and are moved here.
            var inset = Ui.Inset;
            return new Json('{').Field("width", Ui.FullWidth).Field("height", Ui.FullHeight)
                .Field("safe", Rect(new Rect(inset.Left, inset.Top, Ui.Width, Ui.Height))).Field("buttons", list.Raw(']')).Close('}');
        }

        // A rect in the safe area's points where it shows on the whole screen.
        static Rect OnScreen(Rect rect) => new Rect(rect.x + Ui.Inset.Left, rect.y + Ui.Inset.Top, rect.width, rect.height);

        static string Texts(GameRoot root) =>
            new Json('{')
                .Field("hud", Strings(root.HudLines.Select(l => l.Replace('\n', ' '))))
                .Field("acquired", Strings(root.AcquiredLines))
                .Field("banner", root.Banner)
                // The boss whose entrance is on show (its card: name and title), or null (WorldView.Entrance.cs).
                .Field("entrance", root.EntranceShown)
                .Field("entranceFits", root.EntranceFits)
                // What a boss is saying now (arenas.csv say/fall): "name|words", or null; and whether it fits three lines.
                .Field("bossWords", root.BossWords)
                .Field("bossWordsFit", root.BossWordsFit)
                .Field("floating", Strings(root.FloatingTexts))
                .Field("status", root.Status)
                .Field("written", Strings(Ui.LastWritten))
                .Field("hints", Strings(Hints.OpenNow))
                .Close('}');

        static string Slots(Inventory bag) => string.Join(",", bag.Layout.Select(thing => thing switch
        {
            Item item => item.Base.Id,
            RuneDefinition rune => rune.Id,
            ConsumableDefinition consumable => consumable.Id,
            MaterialDefinition material => material.Id,
            _ => "",
        }));

        static string Inventory(Player player, WorldClient client)
        {
            var items = new Json('[');
            foreach (var item in player.Inventory.Items) items.Item(new Json('{').Field("id", item.Id).Field("base", item.Base.Id).Field("upgrade", item.Upgrade)
                .Field("slot", (int)item.Base.Slot).Field("level", item.Level).Field("enchant", item.Enchant.ToString()).Field("core", item.Core?.Id ?? "").Raw('}'));
            var worn = new Json('{');
            var cores = new Json('{');
            foreach (ItemSlot slot in Enum.GetValues(typeof(ItemSlot)))
            {
                var item = player.Equipment[slot];
                if (item != null) worn.Field(slot.ToString(), item.Base.Id);
                if (item?.Core != null) cores.Field(slot.ToString(), item.Core.Id);
            }
            return new Json('{')
                .Field("items", items.Raw(']'))
                .Field("worn", worn.Raw('}'))
                .Field("cores", cores.Raw('}'))
                // The element on the weapon in hand ("None" for none): the host's, and the client's as it was sent.
                .Field("enchant", (player.Equipment[ItemSlot.Weapon]?.Enchant ?? SkillTag.None).ToString())
                .Field("shownEnchant", (client?.Equipment[ItemSlot.Weapon]?.Enchant ?? SkillTag.None).ToString())
                // The bag's slots in order (Inventory.Layout): the item base or the stack's id, "" for an empty slot; the
                // host's, and the client's as it was sent.
                .Field("bagSlots", Slots(player.Inventory))
                .Field("shownSlots", client != null ? Slots(client.Bag) : "")
                .Field("materials", Counts(player.Inventory.Materials, m => m.Id))
                .Field("consumables", Counts(player.Inventory.Consumables, c => c.Id))
                .Field("runes", player.Inventory.Runes.Values.Sum())
                .Field("classes", string.Join(",", player.Classes.Select(c => c.Id)))
                .Field("skills", string.Join(",", player.Skills.Select(s => s.Id)))
                // The eight slots (2026-12-03): the bar's row, the keys it shows, the skills on auto and the kept sets,
                // the host's and the client's (what the window and the bar draw).
                .Field("skillRowB", Controls.SkillRowB)
                .Field("skillKeys", string.Join(",", Enumerable.Range(0, ClassRules.SkillSlots).Select(Controls.SkillKeyName)))
                .Field("autoSkills", string.Join(",", player.AutoSkills.Select(s => s.Id).OrderBy(id => id)))
                .Field("clientAuto", string.Join(",", (client?.AutoSkills ?? Array.Empty<SkillDefinition>()).Select(s => s.Id).OrderBy(id => id)))
                .Field("skillSets", string.Join(",", player.SkillSets.Select(k => k == null ? "-" : k.Slots.Count.ToString())))
                .Field("clientSkillSets", client == null ? "" : string.Join(",", client.SkillSets.Select(k => k == null ? "-" : k.Slots.Count.ToString())))
                .Field("inCombat", client?.InCombat ?? false)
                .Field("ranks", string.Join(",", player.SkillRanks.OrderBy(p => p.Key.Index).Select(p => $"{p.Key.Id}:{p.Value}")))
                .Field("skillPoints", player.SkillPoints)
                .Field("supports", string.Join(",", player.Supports.SelectMany(p => p.Value.Select(gem => $"{p.Key.Id}:{gem.Id}"))))
                .Field("records", player.Records.Count)
                // Boss gates (Docs/LevelCurve.md XP2): the cap, the sealed experience, the next gate's boss, and what the
                // screen's copy says (its cap and seal).
                .Field("level", player.Level)
                .Field("gatePassed", player.GatePassed >= 0 ? LevelGates.All[player.GatePassed].Boss : "")
                .Field("sealed", player.SealedExperience)
                .Field("levelCap", client?.LevelCap ?? 0)
                .Field("nextGate", client != null && client.NextGate >= 0 ? LevelGates.All[client.NextGate].Boss : "")
                .Field("sealShown", client != null && client.AtLevelCap)
                .Field("clientSealed", client?.SealedExperience ?? 0)
                .Field("pet", player.Pet?.Id ?? "")
                .Field("petLevel", player.PetLevel)
                .Field("petName", client?.PetName(player.Pet) ?? "")
                .Field("achievements", string.Join(",", player.Achievements))
                .Field("passives", player.Passives.Count)
                .Field("friends", Counts(player.Friendships.Select(f => new KeyValuePair<string, int>(f.Key, f.Value.Points)), id => id))
                .Field("stories", Counts(player.StorySteps, id => id))
                .Field("life", string.Join(",", player.LifeExperience))
                .Close('}');
        }

        static string Look(GameRoot root, int x, int y)
        {
            var world = root.HostWorld;
            var json = new Json('{').Field("x", x).Field("y", y).Field("tile", world.Map[x, y].ToString()).Field("biome", world.Biomes[x, y].ToString());
            var machine = world.MachineAt(x, y);
            if (machine != null)
            {
                json.Field("machine", new Json('{')
                    .Field("kind", machine.Kind.ToString())
                    .Field("direction", machine.Direction)
                    .Field("enabled", machine.Enabled)
                    .Field("powered", world.IsPowered(machine))
                    .Field("input", Counts(machine.Inputs, m => m.Id))
                    .Field("output", Counts(machine.Outputs, m => m.Id))
                    .Field("picks", string.Join(",", machine.Settings.Select(m => m.Id)))
                    .Field("recipe", machine.Recipe?.Id)
                    .Field("affection", machine.Affection)
                    .Raw('}'));
            }
            var chest = world.ChestAt(x, y);
            if (chest != null) json.Field("chest", Counts(chest.Materials, m => m.Id));
            var crop = world.CropAt(x, y);
            if (crop != null)
            {
                json.Field("crop", new Json('{')
                    .Field("id", crop.Definition.Id)
                    .Field("growth", crop.Growth(world.Tick))
                    .Field("ripe", crop.IsRipe(world.Tick))
                    .Field("wet", crop.IsWet(world.Tick))
                    .Raw('}'));
            }
            return json.Close('}');
        }

        // What a check needs to know, as one line of JSON.
        static string Report(GameRoot root)
        {
            var json = new Json('{');
            json.Field("playing", root.Playing);
            // The world being made (Docs/TitleRework.md 4-4): whether, the stage's key and how far along.
            json.Field("loading", root.Loading);
            json.Field("loadStage", root.LoadStage);
            json.Field("loadFraction", root.LoadFraction);
            // The loading screen (T3): its tip, the biome of its picture and the monsters in it (ids).
            json.Field("loadTip", root.LoadTip);
            json.Field("loadBiome", root.LoadBiome);
            json.Field("loadMonsters", root.LoadMonsters);
            // The title (Docs/TitleRework.md, T3): the page ("main", "characters", "makecharacter", "worlds", "makeworld",
            // "together", "saves", "settings", "keys"; "" while playing), the flow (solo, together), the character and world
            // picked, those made but not played yet, the question over the page (deletecharacter, deleteworld, discard), the
            // lists' rows as they write them ("name|Lv 3|12분 · 오늘|look hex", "name|day|time · ago"), the look on the making
            // page (hex), the new world's seed as its row shows it (nine digits when random), and the drifting cave behind: the
            // biomes in it (bits) and where its window is (pixels). version: the game's, as its corner shows it.
            json.Field("title", new Json('{').Field("version", Application.version).Field("page", root.TitlePage).Field("flow", root.TitleFlow).Field("character", root.PlayerName)
                .Field("world", root.PickedWorld).Field("newCharacter", root.NewCharacterName).Field("newWorld", root.NewWorldName).Field("newWorldSeed", root.NewWorldSeedLabel)
                .Field("makeDifficulty", DifficultyText.Key(root.MakeDifficulty)).Field("newWorldDifficulty", root.NewWorldDifficulty).Field("ask", root.TitleAsk)
                .Field("characters", Strings(root.CharacterRows)).Field("worlds", Strings(root.WorldRows)).Field("look", root.MakingLook.Packed.ToString("x6")).Field("gender", root.MakingLook.Gender)
                .Field("backdrop", TitleBackdrop.Biomes).Field("pan", TitleBackdrop.Offset).Field("motion", !Settings.ReduceMotion).Field("scroll", root.MenuScroll).Raw('}'));
            // The hub's question after [나가기] ([저장하고 나가기] / [남기], T3).
            json.Field("leaveAsked", root.LeaveAsked);
            // The test ground (Docs/TestGround.md): whether this game is one; "test" answers the rest.
            json.Field("testground", root.InTestGround);
            json.Field("screen", $"{Ui.Width:0}x{Ui.Height:0}");
            // Device pixels a point and the menu's "UI 크기" (Ui.PointScale), and the safe area's edges in points (none
            // in a browser; a test may stand one in, "inset" below).
            json.Field("uiScale", Ui.Scale).Field("uiSize", Settings.UiSize).Field("myFx", Settings.MyFx).Field("allyFx", Settings.AllyFx).Field("inset", Ui.Inset.ToString());
            // How many times leaving the page or app (a hidden tab, the window's focus) saved the game (GameRoot.SaveOnLeaving).
            json.Field("leaveSaves", root.LeaveSaves);
            json.Field("touch", Controls.UsingTouch);
            json.Field("bag", root.BagOpen);
            json.Field("target", root.TargetShown);
            json.Field("music", root.MusicPlaying);
            json.Field("doorsOpen", root.OpenDoors);
            json.Field("typing", Controls.Typing);
            json.Field("map", root.MapOpen);
            // The screen open (Docs/UiRework.md U2: 가방, 스킬, 특성, 캐릭터, 생활, 일지, 지도, or ""; "screen" above is the size), whether
            // the touch hub is up, and
            // what G would meet now (GameRoot.Meeting: Machine, Person, Merchant, Waypoint, Poi, Dungeon, Chest, Anvil,
            // Station or None).
            json.Field("window", root.ScreenName);
            json.Field("hub", root.HubOpen);
            json.Field("meet", root.Playing ? root.NextMeeting().ToString() : "None");
            // The bag's page (장비, 재료·제작, 상자, 상인) and whether a talk is on screen.
            json.Field("bagPage", root.BagPage);
            // The bag's kind chip and the picked thing's card (U6: "철 검", "" for nothing picked).
            json.Field("bagFilter", root.BagFilter);
            json.Field("card", root.BagCard);
            // What each quick slot holds, by name ("철 검,,횃불,..."), for the card's [퀵슬롯 N] (U6).
            json.Field("quick", root.QuickNames);
            // The bag's drag (Docs/UiRework.md 가방 칸과 끌어 놓기): the thing held under the pointer by name, or "".
            json.Field("dragging", root.Dragging);
            // How the last drag began ("moved 0,-30 rested 0.00 fingers 1 touch True"), to tell a swipe from a hold.
            json.Field("dragWhy", root.DragWhy);
            // The price beside a shop drag ("-20" to pay, "+8" to be paid), or "" (Docs/UiRework.md 상점 끌어 놓기).
            json.Field("dragPrice", root.DragPrice);
            // The HUD (U7): the buffs' names, what felled the player (when known).
            json.Field("buffs", GameRoot.BuffNames);
            json.Field("deathCause", root.DeathCause);
            json.Field("deathElement", root.DeathElement);
            json.Field("talking", root.TalkText != null);
            // The talk box (U3): its line still being typed, the portrait ("merchant:Happy", "" without one), which line of
            // how many ("2/5"); the shop's tab, and the stall keeper in reach (her name, "" for none). Where the box was
            // drawn is ui.talk.
            json.Field("talkTyping", root.TalkTyping);
            json.Field("portrait", root.TalkPortrait);
            json.Field("talkLine", root.TalkLine);
            // What may be asked under its last line ("*" before one asked already), whether [건너뛰기] is there, what the
            // towns' people nearby say over their heads, whether the journal reads a step passed over again (2026-12-26).
            json.Field("talkAsks", root.AsksShown);
            // Their side quests above those ("! name" to hand in, "곁이야기: name" new, "name (하는 중)"), and the one spoken of ("look", or its stage).
            json.Field("talkErrands", root.ErrandsShown);
            json.Field("questShown", root.QuestShown);
            json.Field("talkSkip", root.SkipShown);
            json.Field("townSays", root.View?.TownSaysShown ?? "");
            json.Field("rereading", root.Rereading);
            json.Field("shopTab", root.ShopTab);
            json.Field("shopkeeper", root.Shopkeeper);
            // The growth screens (U4): the tree's zoom (points a step), pan and sky (points), the picked point's name, the
            // picked skill's id, whether a phone's skill sheet and the tree's drawer are open, a skill waiting for a slot.
            var growth = root.Growth;
            json.Field("growth", new Json('{').Field("zoom", growth.Zoom).Field("panX", growth.Pan.x).Field("panY", growth.Pan.y)
                .Field("sky", Rect(growth.Sky)).Field("passive", growth.Passive ?? "").Field("skill", growth.Skill ?? "")
                .Field("sheet", growth.Sheet).Field("drawer", growth.Drawer).Field("placing", growth.Placing ?? "").Raw('}'));
            // The elements (sweep.js "elements"): the icon by the monster faced ("slime:fire", "slime:?"), how many numbers came
            // with ▲ and ▼, what the later elements left on the one faced ("venom 3 weak lit") and on the player
            // (ElementMarkBits), and the boss bar's marks: where they are and the card's text while it is up.
            json.Field("elements", new Json('{').Field("weakness", root.View?.WeaknessShown).Field("weak", root.View?.WeakNumbersShown ?? 0).Field("resist", root.View?.ResistNumbersShown ?? 0)
                .Field("left", root.View?.ElementMarksShown).Field("me", (int)(root.LocalClient?.SelfMarks ?? 0))
                .Field("marks", Rect(root.BossShown ? GameRoot.BossMarksShown : default)).Field("card", root.BossShown ? GameRoot.BossMarksText : null).Raw('}'));
            // The records (U5): the journal's section, the codex's list (몬스터, 보스, 아이템), its open page's id, the words looked for and how many the list shows, what the goal list follows
            // (ScreenStack.Tracked); the full map's zoom (points a tile), middle tile and view (points), the legend's hidden
            // toggles, the mark whose card shows, and the spot the journal asked the map to show.
            var map = root.Map;
            json.Field("records", new Json('{').Field("section", root.JournalSection).Field("group", root.BestiaryGroup).Field("entry", root.BestiaryPick)
                .Field("words", root.CodexWords).Field("listed", root.CodexListed)
                .Field("tracked", root.Tracked).Field("zoom", map?.Zoom ?? 0).Field("cx", map?.Middle.x ?? 0).Field("cy", map?.Middle.y ?? 0)
                .Field("view", Rect(map?.ViewShown ?? default)).Field("hidden", map?.HiddenNames ?? "").Field("mark", map?.Picked ?? "")
                .Field("focus", map?.FocusName ?? "").Raw('}'));
            json.Field("speed", root.HostTicksPerStep);
            // Where the UI's parts were drawn (U0·U1, sweep.js "ui"): the bag window, the "획득" lines, the boss bar, the
            // left column's bottom (the HUD and goal list) and whether the goal list is folded, the player on the screen,
            // and the frames' device pixels per art pixel.
            json.Field("ui", new Json('{').Field("bag", Rect(root.BagOpen ? ScreenStack.AreaOf(root.OpenScreen) : default))
                .Field("window", Rect(ScreenStack.AreaOf(root.OpenScreen))).Field("talk", Rect(StoryScreen.TalkShown))
                .Field("acquired", Rect(GameRoot.AcquiredArea)).Field("bossBar", Rect(GameRoot.BossBarShown))
                // The two halves of a pair's bar (EB1): "words|share", as drawn.
                .Field("twinBars", Strings(GameRoot.TwinBarsShown.Where(b => !string.IsNullOrEmpty(b))))
                .Field("leftBottom", Ui.LeftColumnBottom).Field("folded", root.Playing && GameRoot.TrackerFolds(root.BossShown))
                .Field("player", Rect(root.PlayerOnScreen)).Field("scale", Ui.Scale).Field("dots", UiSkin.Dots)
                .Field("motion", Settings.ReduceMotion ? "reduced" : "normal")
                // U7: the HUD box, the buffs' row, the fallen card, the banner's strip, the hub's panel (when open), how
                // strong the low-health red is at the screen's edges, and whether the goal list was folded by hand.
                // The boss bar's name line with its breaks, and a boss's entrance card: its band, its name ("size|line/line")
                // and the band of the words said under it (2026-12-29, sweep.js "bosscard").
                .Field("bossTitle", root.BossShown ? GameRoot.BossTitleShown : null).Field("bossTitleWhole", GameRoot.BossTitleWhole).Field("entranceCard", Rect(root.View?.EntranceCardRect ?? default))
                .Field("entranceName", root.View?.EntranceCardName).Field("words", Rect(root.BossWords != null ? root.View.WordsRect : default))
                // All that is drawn over the view, and the words that keep clear of it (2026-12-29, sweep.js "bosswords"): whether a
                // boss's do and how large, one's own ultimate's name, a boss's ultimate's, the towns' people's, being swallowed.
                .Field("inTheWay", Rects(root.View?.InTheWay ?? Array.Empty<Rect>())).Field("wordsClear", root.View?.WordsClear ?? true).Field("wordsSize", root.View?.WordsSize ?? 0)
                .Field("cutName", Rect(UltimateCutscene.NameAt)).Field("ultimateName", Rect(root.View?.UltimateNameAt ?? default))
                // The small names over the players and bosses now: none while one of those two is up.
                .Field("nameTags", Strings(root.View?.NameTags ?? new List<string>()))
                .Field("townSaysAt", Rects(root.View?.TownSaysAt ?? new List<Rect>())).Field("belly", Rect(root.View?.BellyWords ?? default))
                .Field("thoughtAt", Rect(string.IsNullOrEmpty(root.ThoughtShown) ? default : root.ThoughtAt))
                .Field("minimap", Rect(Ui.MinimapArea)).Field("columnBottom", Ui.RightColumnBottom)
                .Field("hud", Rect(Ui.HudArea)).Field("buffs", Rect(GameRoot.BuffsShown)).Field("death", Rect(GameRoot.DeathShown))
                .Field("banner", Rect(WorldView.BannerShown))// The buttons over the world, and a dungeon's name card: no alert goes under them (2026-12-27).
                .Field("worldButtons", Rects(Ui.WorldShown)).Field("pressable", Rects(Ui.Presses)).Field("dungeonCard", Rect(root.View?.DungeonCardRect ?? default))
                .Field("infoLines", Rect(GameRoot.InfoShown)).Field("hub", Rect(root.HubOpen ? ScreenStack.HubLayout().Panel : default))
                .Field("lowHealth", UiMotion.LowHealthGlow(GameRoot.LowHealthShare)).Field("foldedByHand", GameRoot.TrackerFoldedByHand).Raw('}'));
            var world = root.HostWorld;
            var player = root.HostPlayer;
            if (world != null && player != null)
            {
                json.Field("x", player.Position.X);
                json.Field("y", player.Position.Y);
                // The main story (Docs/Story.md): the step (from 1), whether taken, the open waypoints, where the player is.
                json.Field("journey", player.JourneyStep + 1);
                json.Field("journeyTaken", player.JourneyTaken);
                // The endings (EB7): what is on screen ("55:gate", "55:closing"), those seen (bits), the one the world stands in.
                json.Field("ending", root.EndingShown);
                json.Field("endingsSeen", player.EndingsSeen);
                json.Field("endingNow", world.EndingOf(player));
                json.Field("waypoints", string.Join(",", player.Waypoints.OrderBy(w => w)));
                // The step past the story's last (the end), and each side story begun: "harbor:13*" (step from 1, * taken).
                json.Field("storyEnd", (world.Story?.Steps.Count ?? 0) + 1);
                json.Field("sides", string.Join(",", player.SideSteps.Select(side => $"{side.Key}:{side.Value + 1}{(player.SideTaken.Contains(side.Key) ? "*" : "")}")
                    .Concat(player.SideTaken.Where(chain => !player.SideSteps.ContainsKey(chain)).Select(chain => $"{chain}:{(world.Story?.Chain(chain)?.First.Index ?? 0) + 1}*"))));
                json.Field("quests", QuestsOf(world, player));
                json.Field("questsKept", root.View == null ? 0 : root.View.KeptThings);
                json.Field("place", world.PlaceAt(player.Position)?.Definition.Id ?? "");
                json.Field("places", world.Places.Count);
                // Where the first place's people are now: "chief:12.5,30.5;mina:...".
                json.Field("people", world.Places.Count == 0 ? "" : string.Join(";", world.Places[0].PeopleAt(world.Clock, world.DayMinutes, player.StoryChoices)
                    .Select(p => $"{p.Character.Id}:{p.At.X:0.0},{p.At.Y:0.0}")));
                json.Field("spawnX", world.Spawn.X);
                json.Field("spawnY", world.Spawn.Y);
                var (ax, ay) = World.TileAhead(player.Position, player.Facing);
                json.Field("ahead", world.Map[ax, ay].ToString());
                json.Field("biome", world.Biomes.At(player.Position).ToString());
                // The biome the area banner goes by: in a boss arena its middle's (GameRoot.UpdateBiome).
                json.Field("areaBiome", root.AreaBiome);
                // The floor underfoot (ice slides, quicksand slows: PlayerMotor), the speed the client carries, and the
                // room the player is nearest the middle of with what it is for (the generator's version 2).
                json.Field("underfoot", world.Map[TileMap.Cell(player.Position.X), TileMap.Cell(player.Position.Y)].ToString());
                json.Field("slide", root.LocalClient?.Velocity.Length ?? 0f);
                // How far the player has gone with nothing held since the last scene: the slide on ice, measured where it
                // happens (the screen of a headless browser runs late, so asking for the speed can miss a short slide).
                json.Field("coast", root.Coasted);
                json.Field("generator", root.HostGenerated?.Version ?? 0);
                var roomHere = root.HostGenerated?.Rooms?.Nearest(TileMap.Cell(player.Position.X), TileMap.Cell(player.Position.Y));
                json.Field("room", roomHere?.Role.ToString() ?? "");
                json.Field("roomChunk", roomHere?.Chunk?.Id ?? "");
                json.Field("health", player.Health);
                json.Field("maxHealth", player.Stats.MaxHealth);
                json.Field("dead", player.IsDead);
                json.Field("mana", player.Mana);
                json.Field("maxMana", player.Stats.MaxMana);
                json.Field("level", player.Level);
                json.Field("experience", player.Experience);
                json.Field("attacking", player.Attacking);
                json.Field("combo", player.ComboStep);
                // The dodge roll (World.Roll.cs): how many the host took and how many blows went through them; whether
                // one is going and its unhurt ticks; and what the screen has shown of them.
                json.Field("rolls", player.Rolls);
                json.Field("dodges", player.Dodges);
                json.Field("rolling", player.Rolling);
                json.Field("dodging", player.Dodging);
                json.Field("rollsShown", root.RollsShown);
                // How long the view went on after the hero stood still, in seconds, since "viewlate" last forgot it.
                json.Field("viewLate", root.ViewLate);
                json.Field("dodgesShown", root.DodgesShown);
                // The rolls stored (RollCharges): the host's and the client's, and the ticks until the next one comes.
                json.Field("rollsReady", player.RollCharges.Ready);
                json.Field("rollRecharge", player.RollCharges.Recharge);
                json.Field("rollsReadyClient", root.LocalClient?.RollCharges.Ready ?? -1);
                // The keys of the roll, the second row of skills and the weapon art, as the slots write them.
                json.Field("keys", KeyBindings.Name(KeyAction.Roll) + "," + KeyBindings.Name(KeyAction.SkillRow) + "," + KeyBindings.Name(KeyAction.WeaponArt));
                json.Field("weapon", player.Equipment[ItemSlot.Weapon]?.Base.Id);
                // The second weapon and the kind in hand (Docs/Weapons.md).
                json.Field("spare", player.Equipment.Spare?.Base.Id);
                json.Field("weaponKind", player.Stats.Kind.Id);
                // The weapon arts (Docs/Weapons.md 묶음 C): the art in hand, its cooldown left on the host and as the
                // client counts it, the art going on, and those the view has shown.
                json.Field("art", player.Stats.Kind.Art?.Kind.ToString());
                json.Field("artTicks", world.ArtTicksLeft(player, player.Stats.Kind));
                json.Field("artClientSeconds", root.ArtCooldownLeft);
                json.Field("artGoing", player.Art?.Kind.ToString());
                json.Field("artsShown", root.ArtsShown);
                json.Field("lastArt", root.LastArt);
                // A gun's magazine (Docs/RangedExpansion.md): the rounds left on the host and as the client shows them, how
                // many it holds, and whether it is being loaded.
                json.Field("rounds", world.LoadedOf(player));
                json.Field("roundsShown", root.LocalClient?.LoadedRounds ?? 0);
                json.Field("magazine", root.LocalClient?.Magazine ?? 0);
                json.Field("reloading", root.LocalClient?.Reloading ?? false);
                // The boss weapons' traits (Docs/WeaponTable.md): those the view has shown, the last one and its phase.
                json.Field("weaponTrait", player.Equipment[ItemSlot.Weapon]?.Base.Trait?.Kind.ToString());
                json.Field("traitsShown", root.TraitsShown);
                json.Field("lastTrait", root.LastTrait);
                // The ultimate slot (Docs/ClassW0.md W0b): the learned one, its cooldown on the host and as the client
                // counts it, its guard, those used, and the cut-in on this screen (its beat and times played).
                json.Field("ultimate", player.Ultimate?.Id);
                json.Field("ultimateTicks", player.UltimateCooldown);
                json.Field("ultimateClientSeconds", root.UltimateCooldownLeft);
                json.Field("guarded", player.Guarded);
                json.Field("ultimatesUsed", player.Ultimates);
                json.Field("cutIn", UltimateCutscene.Stage);
                json.Field("cutIns", UltimateCutscene.Played);
                json.Field("cutInName", UltimateCutscene.Name);
                json.Field("zoom", UltimateCutscene.Zoom);
                // The class's own rule (Docs/ClassW0.md W0c): its id, its state on the host and as the client has it, and
                // where its row was drawn (empty for none).
                json.Field("mechanic", player.Mechanic?.Id);
                json.Field("mechanicValue", player.MechanicValue);
                json.Field("mechanicClient", root.MechanicValue);
                json.Field("mechanicShown", GameRoot.MechanicShown.width > 0);
                // The pyromancer's (W1): burning ground now, and the most burn stacks on any monster.
                json.Field("zones", world.ZoneCount);
                json.Field("burnStacks", world.Enemies.Where(e => !e.IsDead).Select(e => e.Afflictions.BurnStacks).DefaultIfEmpty(0).Max());
                // The cryomancer's (W1): the most frost stacks on any monster, how many stand frozen, how many were
                // shattered, and the tiles of ice standing.
                json.Field("frostStacks", world.Enemies.Where(e => !e.IsDead).Select(e => e.Afflictions.FrostStacks).DefaultIfEmpty(0).Max());
                json.Field("frozen", world.Enemies.Count(e => !e.IsDead && e.Afflictions.Frozen));
                json.Field("shatters", world.Shatters);
                // The summons (World.Summoning.cs): how many, how far the farthest is from its owner, how many stand
                // at an enemy, and the summoner's branches out (bits 1 spirits, 2 beasts, 4 phantoms).
                json.Field("minions", world.Minions.Count);
                json.Field("minionFar", world.Minions.Select(m => world.FindPlayer(m.OwnerId) is Player o ? Vec2.Distance(m.Position, o.Position) : 0f).DefaultIfEmpty(0).Max());
                json.Field("minionsAtEnemy", world.Minions.Count(m => world.Enemies.Any(e => !e.IsDead && Vec2.Distance(e.Position, m.Position) < e.Definition.Radius + 1.2f)));
                json.Field("branches", player.SummonBranches);
                json.Field("ice", world.IceCount);
                // The electromancer's (W1): how many monsters are shocked and paralysed now, and its storms (rods, fields,
                // thunderfall, the ultimates) standing.
                json.Field("shocked", world.Enemies.Count(e => !e.IsDead && e.Afflictions.Shocked));
                json.Field("paralyzed", world.Enemies.Count(e => !e.IsDead && e.Afflictions.Paralyzed));
                json.Field("storms", world.StormCount);
                // Rank-5 forks (W1 갈림길): those picked on the host and as the client has them, "skill:1|2" comma between.
                json.Field("forks", string.Join(",", player.Forks.OrderBy(f => f.Key.Index).Select(f => $"{f.Key.Id}:{f.Value}")));
                json.Field("clientForks", string.Join(",", root.ClassSheet.Skills.Where(k => root.LocalClient?.ForkChoiceOf(k) > 0).Select(k => $"{k.Id}:{root.LocalClient.ForkChoiceOf(k)}")));
                // As the screen has them (the flame under a monster grows with them), the firebirds out (불사조 강림), and
                // the player's health share (it heals when the bird is home).
                json.Field("burnStacksClient", root.LocalClient?.Others().Where(v => v.Kind == EntityKind.Monster || v.Kind == EntityKind.Boss).Select(v => v.BurnStacks).DefaultIfEmpty(0).Max() ?? 0);
                // Lightning's marks as the screen has them (the sparks over a monster): how many shocked, how many paralysed.
                // The ranger's (W1): the most mark stacks on any monster, how many the client shows marked.
                json.Field("markStacks", world.Enemies.Where(e => !e.IsDead).Select(e => e.Afflictions.MarkStacks).DefaultIfEmpty(0).Max());
                json.Field("markedClient", root.LocalClient?.Others().Count(v => (v.Kind == EntityKind.Monster || v.Kind == EntityKind.Boss) && v.Marked) ?? 0);
                // Marks on the ground as the client has them (World.GroundMarks): springs, holy or water.
                json.Field("springsClient", root.LocalClient?.Props().Count(p => p.Kind == PropKind.Spring) ?? 0);
                // The priest's (W1): holy ground standing, the shield on the player, and whether an aura or stance is on.
                json.Field("holyFields", world.HolyFieldCount);
                json.Field("holyShield", player.HolyShield);
                // The holy marks the client draws on the player (1 shield, 2 angel, 4 blessing; PlayerFlags).
                var local = root.LocalClient;
                json.Field("holyMarksClient", local == null ? 0 : (local.SelfHolyShielded ? 1 : 0) | (local.SelfAngel ? 2 : 0) | (local.SelfGraced ? 4 : 0));
                json.Field("toggleOn", player.Skills.Select((k, i) => (k, i)).Any(t => t.k != null && SkillRuleNames.IsToggle(t.k.Rule) && player.HasBuff(t.i)));
                // The berserker's (W1): whirling, the harm 고통 무시 put off, and how many slots' buffs are on.
                json.Field("whirling", player.Berserk.WhirlTicks > 0);
                json.Field("berserkPain", player.Berserk.Pain);
                // The knight's (W1): the stance up, a shield in its slot (and which, as the client draws it on the arm), the monsters and bosses drawn to the
                // player by 도발, and the allies an oath links.
                json.Field("blocking", player.Knight.BlockTicks > 0);
                json.Field("shieldHeld", World.HasShield(player));
                json.Field("shield", player.Equipment[ItemSlot.Shield]?.Base.Id);
                json.Field("tauntedByMe", world.Enemies.Count(e => !e.IsDead && e.TauntTicks > 0 && e.TauntBy == player.Id)
                    + world.Bosses.Count(b => !b.IsDead && b.TauntTicks > 0 && b.TauntBy == player.Id));
                json.Field("oathLinks", player.Knight.OathTicks > 0 ? player.Knight.OathAllies.Count : 0);
                // The rogue's (W2): hidden on the host and as the client was told (PlayerFlags.Hidden), and the
                // monsters after the player (noticed and chasing or striking).
                json.Field("concealed", player.Concealed);
                json.Field("hiddenClient", local != null && local.SelfHidden);
                json.Field("chasingMe", world.Enemies.Count(e => !e.IsDead && e.TargetId == player.Id && e.State != EnemyState.Idle));
                // Every monster within five tiles: id, state, whom it marks, how far, health, a split half, blind (the rogue's smoke check).
                json.Field("monstersNear", $"me{player.Id} " + string.Join(" ", world.Enemies.Where(e => !e.IsDead && Vec2.Distance(e.Position, player.Position) <= 5)
                    .Select(e => $"{e.Id}:{e.State}:t{e.TargetId}:{Vec2.Distance(e.Position, player.Position):0.0}:{e.Health:0}{(e.Small ? ":small" : "")}{(world.Blinded(e.Id) ? ":blind" : "")}")));
                // The samurai's (W2): the sheath and 잔심 on the host.
                json.Field("iai", player.Mechanic?.Id == ClassMechanics.Iai ? player.MechanicValue : -1);
                // The necromancer's (W2): souls on the host, the corpses lying about, the cursed, and the player's own summons.
                json.Field("souls", player.Mechanic?.Id == ClassMechanics.Souls ? player.MechanicValue : -1);
                json.Field("corpses", world.Corpses.Count);
                json.Field("cursed", world.Cursed.Count());
                json.Field("myMinions", world.Minions.Count(m => m.OwnerId == player.Id));
                // The warden's (W2b): durability on the host, the wards on the host and in the client's snapshot and drawn
                // (walls, circles, signs), and the monsters' shots a wall has stopped as the view saw them.
                json.Field("ward", player.Mechanic?.Id == ClassMechanics.Ward ? player.MechanicValue : -1);
                json.Field("wards", world.Wards.Count);
                json.Field("wardsSeen", root.LocalClient?.Wards().Count ?? -1);
                json.Field("wardsShown", root.View?.WardsShown ?? 0);
                json.Field("wallsShown", root.View?.WallsShown ?? 0);
                json.Field("circlesShown", root.View?.CirclesShown ?? 0);
                json.Field("signsShown", root.View?.SignsShown ?? 0);
                // The W2b marks the view draws: the owner's ward pips, wards seen breaking, and standing fields (slow, haste, time stop).
                json.Field("wardPipsShown", root.View?.WardPipsShown ?? 0);
                json.Field("wardBreaks", root.View?.WardBreaks ?? 0);
                json.Field("standingShown", root.View?.StandingShown ?? 0);
                json.Field("wardSlotsShown", root.View?.WardSlotsShown ?? 0);
                json.Field("smokeShown", root.View?.SmokeShown ?? 0);
                json.Field("timeSlowShown", root.View?.TimeSlowShown ?? 0);
                json.Field("afterimagesShown", root.View?.AfterimagesShown ?? 0);
                json.Field("foresightShown", root.View?.ForesightShown ?? 0);
                json.Field("notesShown", root.View?.NotesShown ?? 0);
                json.Field("zzShown", root.View?.ZzShown ?? 0);
                json.Field("corpsesShown", root.View?.CorpsesShown ?? 0);
                json.Field("trailsShown", root.View?.TrailsShown ?? 0);
                json.Field("beatsShown", root.View?.BeatsShown ?? 0);
                json.Field("dodgeGhostsShown", root.View?.DodgeGhostsShown ?? 0);
                json.Field("soulsShown", root.View?.SoulsShown ?? 0);
                json.Field("timeVeilShown", root.View?.TimeVeilShown ?? false);
                json.Field("wardStops", root.View?.WardStops ?? 0);
                // The monk's (W2b): ki on the host.
                json.Field("ki", player.Mechanic?.Id == ClassMechanics.Ki ? player.MechanicValue : -1);
                // The bard's (W2b): the beat on the host, the songs on, 앙코르 and 진혼곡 still going, the monsters asleep.
                json.Field("beat", player.Mechanic?.Id == ClassMechanics.Beat ? player.MechanicValue : -1);
                json.Field("songs", string.Join(",", player.Bard.Songs.Select(g => player.Skills.ElementAtOrDefault(g.Slot)?.Id ?? "?")));
                json.Field("encore", player.Bard.EncoreTicks > 0);
                json.Field("requiem", player.Bard.RequiemTicks > 0);
                json.Field("lulled", world.Lulled);
                // The chronomancer's (W2b): sand on the host, the time fields up, the monsters slowed by time, a blow foreseen.
                json.Field("sand", player.Mechanic?.Id == ClassMechanics.Sand ? player.MechanicValue : -1);
                json.Field("timeFields", world.TimeFields);
                json.Field("timeSlowed", world.TimeSlowed);
                json.Field("foreseen", player.Chrono.Foreseen);
                // The gunner's (W3): the aim on the host, what of theirs stands as the view draws it, and the shots of skills seen.
                json.Field("aim", player.Mechanic?.Id == ClassMechanics.Aim ? player.MechanicValue : -1);
                json.Field("coversShown", root.View?.CoversShown ?? 0);
                json.Field("kegsShown", root.View?.KegsShown ?? 0);
                json.Field("aimingShown", root.View?.AimingShown ?? 0);
                json.Field("hotShown", root.View?.HotShown ?? 0);
                json.Field("loosedShown", root.View?.LoosedShown ?? 0);
                json.Field("skillRoundsShown", root.View?.SkillRoundsShown ?? 0);
                // The hunter's (W3): the bag, the traps laid and the monsters caught on the host, and as the view draws them.
                json.Field("trapBag", player.Mechanic?.Id == ClassMechanics.TrapBag ? player.MechanicValue : -1);
                json.Field("snares", world.SnareCount);
                json.Field("caught", world.CaughtCount);
                json.Field("trapsShown", root.View?.TrapsShown ?? 0);
                json.Field("fencesShown", root.View?.FencesShown ?? 0);
                json.Field("decoysShown", root.View?.DecoysShown ?? 0);
                json.Field("caughtShown", root.View?.CaughtShown ?? 0);
                json.Field("huntGroundsShown", root.View?.HuntGroundsShown ?? 0);
                json.Field("sprungShown", root.View?.SprungShown ?? 0);
                // The artillerist's (W3): the rounds and the turrets standing on the host, and as the view draws them.
                json.Field("ammo", player.Mechanic?.Id == ClassMechanics.Ammo ? player.MechanicValue : -1);
                json.Field("turrets", world.TurretsOf(player));
                json.Field("turretsShown", root.View?.TurretsShown ?? 0);
                json.Field("turretShotsShown", root.View?.TurretShotsShown ?? 0);
                json.Field("shellsShown", root.View?.ShellsShown ?? 0);
                json.Field("cratesShown", root.View?.CratesShown ?? 0);
                json.Field("bunkersShown", root.View?.BunkersShown ?? 0);
                json.Field("missionsShown", root.View?.MissionsShown ?? 0);
                json.Field("focusedShown", root.View?.FocusedShown ?? 0);
                // The alchemist's (W3): the kinds joined and the pools on the host, and as the view draws them.
                json.Field("mixing", player.Mechanic?.Id == ClassMechanics.Mixing ? player.MechanicValue : -1);
                json.Field("flaskPools", world.PoolCount);
                json.Field("flaskPoolsShown", root.View?.FlaskPoolsShown ?? 0);
                json.Field("flasksShown", root.View?.FlasksShown ?? 0);
                json.Field("mixesShown", root.View?.MixesShown ?? 0);
                json.Field("soakedShown", root.View?.SoakedShown ?? 0);
                // The druid's (W2): the form on the host and in the client's snapshot, and the skills in the slots now.
                json.Field("form", (int)player.Form);
                json.Field("formSeen", root.LocalClient != null ? root.LocalClient.SelfForm : -1);
                json.Field("slotSkills", string.Join(",", player.Skills.Select(k => k.Id)));
                // The passives' looks the view has shown (광폭화, 학살: WorldView.ShowPassiveCue).
                json.Field("passiveCues", root.View?.PassiveCues ?? 0);
                json.Field("buffsOn", player.Skills.Select((k, i) => (k, i)).Count(t => t.k != null && player.HasBuff(t.i)));
                json.Field("shockedClient", root.LocalClient?.Others().Count(v => (v.Kind == EntityKind.Monster || v.Kind == EntityKind.Boss) && v.Shocked) ?? 0);
                json.Field("paralyzedClient", root.LocalClient?.Others().Count(v => (v.Kind == EntityKind.Monster || v.Kind == EntityKind.Boss) && v.Paralyzed) ?? 0);
                // W1 R4 뒤: monsters afraid (광기의 함성), bosses slowed or held, as the client shows them daunted, and the
                // summons that can be struck (beast, ice giant) with the least health share among them.
                json.Field("feared", world.Enemies.Count(e => !e.IsDead && e.Afflictions.Feared));
                json.Field("bossesSlowed", world.Bosses.Count(b => !b.IsDead && b.Afflictions.Slowed));
                json.Field("bossesHeld", world.Bosses.Count(b => !b.IsDead && b.Afflictions.Held));
                json.Field("dauntedClient", root.LocalClient?.Others().Count(v => (v.Kind == EntityKind.Monster || v.Kind == EntityKind.Boss) && v.Daunted) ?? 0);
                json.Field("struckMinions", world.Minions.Count(m => m.Struck));
                json.Field("minionHealth", world.Minions.Where(m => m.Struck).Select(m => m.Health / m.MaxHealth).DefaultIfEmpty(1).Min());
                // What the view draws as the summon's bar (0.139.0): the lowest share among the summons it sees with health.
                json.Field("minionHealthClient", root.LocalClient?.Others().Where(v => v.MinionHealth > 0).Select(v => v.MinionHealth).DefaultIfEmpty(1).Min() ?? 1);
                // W1 pictures and sounds (0.141.0): marks drawn over afraid monsters and slowed bosses, summons heard struck, ice heard breaking.
                json.Field("dauntMarks", WorldView.DauntMarksShown);
                json.Field("summonHurts", WorldView.SummonHurtsHeard);
                json.Field("iceBreaks", WorldView.IceBreaksHeard);
                json.Field("firebirds", world.FirebirdCount);
                json.Field("healthShare", player.Stats.MaxHealth > 0 ? player.Health / player.Stats.MaxHealth : 0);
                // The life skills (Docs/LifeSkills.md): each one's level on the host, in the enum's order, and the walking
                // speed exploring gives.
                json.Field("lifeLevels", string.Join(",", Enumerable.Range(0, LifeSkills.Count).Select(i => World.LifeLevel(player, (LifeSkill)i))));
                json.Field("lifeSpeed", player.LifeSpeedPercent);
                json.Field("day", world.Today);
                json.Field("clock", Calendar.Text(world.Clock));
                json.Field("clockTicks", world.Clock);
                json.Field("tick", world.Tick);
                json.Field("facing", $"{player.Facing.X:0.00},{player.Facing.Y:0.00}");
                json.Field("steps", Feedback.Summary);
                json.Field("skillAim", $"{root.LastSkillAim.X:0.00},{root.LastSkillAim.Y:0.00}");
                json.Field("corners", root.CornersNear);
                json.Field("dayMinutes", world.DayMinutes);
                // The world's difficulty (the host's) and the one this client was told (Welcome), easy/normal/hard.
                json.Field("difficulty", DifficultyText.Key(world.Difficulty)).Field("clientDifficulty", DifficultyText.Key(root.LocalClient?.Difficulty ?? WorldDifficulty.Easy));
                // The CC0 recordings loaded, and what the ground underfoot sounds like (Recordings, 2026-11-11).
                json.Field("recordedSets", Recordings.SetCount);
                // The recorded music (2026-11-26): the loop playing now, music_<place> when it is a recording.
                json.Field("musicClip", Music.ClipNow);
                // Whether it is left alone (a boss's finisher, 2026-12-27): clips begun so far, how far into its loop of how long, how loud.
                json.Field("musicTurns", Music.Turns).Field("musicPlace", Music.PlaceNow).Field("musicLength", Music.LengthNow).Field("musicVolume", Music.VolumeNow);
                // How loud it is meant to be against the menu's setting, and the effects under a boss's song (2026-11-28).
                json.Field("musicTarget", Music.TargetNow).Field("musicSetting", Settings.MusicVolume / (float)Settings.MaxVolume).Field("effectsDuck", Sounds.Duck);
                // Timber walls round the player (a shop's, 2026-11-11, WorldGenerator.CarveShops).
                int timber = 0, px = TileMap.Cell(player.Position.X), py = TileMap.Cell(player.Position.Y);
                for (int ty = py - 4; ty <= py + 4; ty++)
                    for (int tx = px - 4; tx <= px + 4; tx++)
                        if (world.Map[tx, ty] == TileType.TimberWall) timber++;
                json.Field("timberNear", timber);
                json.Field("ground", Recordings.GroundAt(world.Map, world.Biomes, TileMap.Cell(player.Position.X), TileMap.Cell(player.Position.Y)).ToString());
                // The arena the player stands in: its kind and how much of its dressing is round them (arenas.csv).
                var arenaKind = root.LocalClient == null ? null : WorldView.ArenaAt(root.LocalClient, px, py);
                int dressing = 0;
                for (int ty = py - 12; ty <= py + 12; ty++)
                    for (int tx = px - 12; tx <= px + 12; tx++)
                        if (Structures.IsArenaFloor(world.Map[tx, ty]) || Structures.IsDecor(world.Map[tx, ty]) || world.Map[tx, ty] == TileType.Dock) dressing++;
                json.Field("arena", arenaKind?.ToString());
                // Its form (A2, Docs/BossArenas.md): the nearest boss's ground, if the player is on or by it.
                var nearBoss = world.Bosses.Where(b => b.Arena.Holds(player.Position, 2)).OrderBy(b => Vec2.Distance(b.Home, player.Position)).FirstOrDefault();
                json.Field("arenaForm", nearBoss?.Arena.Form.ToString());
                json.Field("arenaSpan", nearBoss == null ? 0 : (int)nearBoss.Arena.Span);
                // What wakes it and, for one woken by its things, how many still stand (A3).
                json.Field("wakeRule", nearBoss?.Definition.Arena?.Wake.ToString());
                json.Field("triggersLeft", nearBoss == null ? 0 : world.TriggersLeft(nearBoss));
                json.Field("altarNear", root.LocalClient?.AltarNear() != null);
                // BE5: the felled bosses' empty places (id:away|calling) and whether [부르기] is in reach.
                json.Field("callSpots", string.Join(" ", world.CallSpots.Select(s => $"{s.Definition.Id}:{(s.Calling ? "calling" : "away")}")));
                json.Field("callNear", root.LocalClient?.AltarNear() is EntityView calledNear && calledNear.BossAway);
                // Its gimmick (BE2): the step it is on, how much of it is done, its things standing and lit, the
                // numbers drawn over a boss's things on this screen (none over a gimmick's), and whether a lamp's [켜기] is in reach.
                json.Field("gimmickStep", nearBoss == null || World.StepNow(nearBoss) == null ? -1 : nearBoss.GimmickStep);
                json.Field("gimmickDone", nearBoss?.GimmickDone ?? 0);
                json.Field("gimmickThings", nearBoss == null ? 0 : world.Props.Count(p => p.Owner == nearBoss.Id && p.Wakes));
                json.Field("gimmickLit", nearBoss == null ? 0 : world.Props.Count(p => p.Owner == nearBoss.Id && p.Wakes && p.Lit));
                json.Field("floodNumbers", root.FloodNumbersShown);
                json.Field("lampNear", root.LocalClient?.LampNear() != null);
                // The lair the player is in, if a boss's (A4).
                json.Field("lair", root.LocalClient?.DungeonHere?.Gate.Lair?.Id);
                json.Field("arenaDressing", dressing);
                json.Field("feelOff", Feel.Off);
                json.Field("weather", world.WeatherToday.ToString());
                json.Field("event", world.EventToday.ToString());
                var line = player.Fishing;
                if (line != null)
                {
                    float fishing = world.LifeBonus(player, LifeEffect.Fishing);
                    float gauge = World.GaugeAt(line.BiteElapsed, line.Difficulty);
                    json.Field("fishing", line.BiteTicks > 0 ? (World.InCatchZone(gauge, line.Difficulty, fishing) ? "bite in" : "bite out") : "wait");
                }
                var near = world.Enemies.Where(e => !e.IsDead && Vec2.Distance(e.Position, player.Position) < 12).ToList();
                json.Field("monsters", near.Count);
                json.Field("monsterKinds", string.Join(",", near.Select(e => e.Definition.Id).Distinct()));
                json.Field("hurtMonsters", near.Count(e => e.Health < e.MaxHealth));
                // Where the nearest monster and the nearest awake boss are from the player, for a bot to aim at.
                var foe = near.OrderBy(e => Vec2.Distance(e.Position, player.Position)).FirstOrDefault();
                json.Field("foe", foe == null ? null : $"{foe.Position.X - player.Position.X:0.00},{foe.Position.Y - player.Position.Y:0.00}");
                var awake = world.Bosses.Where(b => b.State != BossState.Dormant && !b.IsDead).OrderBy(b => Vec2.Distance(b.Position, player.Position)).FirstOrDefault();
                json.Field("bossAt", awake == null ? null : $"{awake.Position.X - player.Position.X:0.00},{awake.Position.Y - player.Position.Y:0.00}");
                // Standing in a warning on the floor: the nearest way out of every warning (a share marker is to stand
                // in), or 0,0 when there is none; null when safe.
                // A pull or push is walked against, green ground is where to be, and a wall of water is a danger where it
                // will still cross (R3).
                bool Danger(Vec2 at) => world.Hazards.Any(h => h.Shape != HazardShape.Share && h.Shape != HazardShape.Web && h.Shape != HazardShape.Pull
                    && h.Shape != HazardShape.Push && h.Shape != HazardShape.Belt && !h.Safe && (h.Shape == HazardShape.Wave ? world.WaveStrikes(h, at) : h.Shape == HazardShape.Sweep ? world.SweepStrikes(h, at) : h.Contains(at, World.PlayerRadius)));
                if (Danger(player.Position))
                {
                    string way = "0,0";
                    foreach (float reach in new[] { 1.5f, 2.5f, 3.5f, 5f })
                    {
                        for (int k = 0; k < 8 && way == "0,0"; k++)
                        {
                            var step = new Vec2(MathF.Cos(k * MathF.PI / 4), MathF.Sin(k * MathF.PI / 4)) * reach;
                            var to = player.Position + step;
                            // Not over the edge into the void either (EB6's isles).
                            if (!world.Map.IsSolid(TileMap.Cell(to.X), TileMap.Cell(to.Y)) && world.Map[TileMap.Cell(to.X), TileMap.Cell(to.Y)] != TileType.BrokenPlate && !Danger(to)) way = $"{step.X:0.00},{step.Y:0.00}";
                        }
                        if (way != "0,0") break;
                    }
                    json.Field("danger", way);
                }
                json.Field("projectiles", world.Projectiles.Count(p => p.Source == player.Id));
                json.Field("hazards", world.Hazards.Count);
                // For the pattern GIFs (DevTools/WebPlaytest/patterns.js): where the player is on the screen (shares of it), and the nearest
                // green ground from them (a circle's middle, or just behind the thing whose shadow it is).
                var onScreen = root.PlayerOnScreen;
                json.Field("me", $"{onScreen.x / Ui.Width:0.0000},{onScreen.y / Ui.Height:0.0000}");
                var shelters = world.Hazards.Where(h => h.Safe).Select(h => (h.Shape == HazardShape.Cone ? h.Position + h.Direction * 1.2f
                    : h.Shape == HazardShape.Line ? h.Position + h.Direction * MathF.Min(h.Size - 1, MathF.Max(3, Vec2.Dot(player.Position - h.Position, h.Direction))) : h.Position) - player.Position)
                    // The flood of rats is waited out by a sound cap (World.CapSpares).
                    .Concat(world.Props.Where(p => p.Kind == PropKind.Cap && !p.Lit && world.Hazards.Any(h => h.CapsSpare && h.Source == p.Owner)).Select(p => p.Position - player.Position)).OrderBy(d => d.Length).ToList();
                json.Field("safeAt", shelters.Count == 0 ? null : $"{shelters[0].X:0.00},{shelters[0].Y:0.00}");
                // Every mark and shot about them, for a player there who sees what comes (patterns.js "plan"): a mark's shape, middle from
                // the player, way in degrees, size, width, seconds until it lands, and for a turning line its degrees a second; a shot's middle and velocity.
                float Seconds(long tick) => (tick - world.Tick) / (float)World.TicksPerSecond;
                string At(params float[] numbers) => string.Join(":", numbers.Select(n => n.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)));
                json.Field("oncoming", string.Join(" ", world.Hazards.Where(h => h.Shape != HazardShape.Belt && !h.Safe && Vec2.Distance(h.Position, player.Position) < 30).Select(h => h.Shape + ":"
                    + At(h.Position.X - player.Position.X, h.Position.Y - player.Position.Y, h.Direction.Angle * 180 / MathF.PI, h.Size, h.Width, Seconds(h.Shape == HazardShape.Sweep ? h.LiveTick : h.ResolveTick), h.Held ? 0 : h.RateTick >= 0 ? h.NextRate : h.Rate)))
                    + " " + string.Join(" ", world.Projectiles.Where(p => !p.Friendly && Vec2.Distance(p.Position, player.Position) < 20).Select(p => "Shot:" + At(p.Position.X - player.Position.X, p.Position.Y - player.Position.Y, p.Velocity.X, p.Velocity.Y, p.Radius))));
                json.Field("bossShots", world.Projectiles.Count(p => !p.Friendly));
                // A boss coming up lays none of its own blows (sweep.js arenas, 입장 연출): the marks and shots of the
                // bosses now entering, by their attacks only, so another boss's leftovers and the antlion's funnel pull
                // (World.FunnelCause) do not count.
                var entering = world.Bosses.Where(b => !b.IsDead && b.State == BossState.Enter).ToList();
                json.Field("enterMarks", world.Hazards.Count(h => entering.Any(b => b.Id == h.Source && h.Cause >= 1 && h.Cause <= b.Definition.Attacks.Count))
                    + world.Projectiles.Count(p => !p.Friendly && entering.Any(b => b.Id == p.Source)));
                // What a player sees of them: marks drawn on the ground and the warning sign over the boss (an attack
                // the vein eater announces only by its wind-up lays hazards no one sees, 2026-11-12).
                json.Field("marksShown", root.MarksShown);
                // Skill effects running and the pieces they draw (WorldView.SkillFx).
                json.Field("skillFx", root.SkillFxAlive);
                json.Field("skillFxPieces", root.SkillFxPieces);
                // What the effects have cost since fxmeter was turned on: frames and their length, laying the pieces out
                // (milliseconds in all and the worst frame's), the most pieces at once, pieces drawn for the first time.
                json.Field("fxMeter", new RawJson(new Json('{').Field("on", FxMeter.On).Field("frames", FxMeter.Frames).Field("seconds", FxMeter.Seconds)
                    .Field("worstFrame", FxMeter.WorstFrame * 1000).Field("hitches", FxMeter.Hitches).Field("lay", FxMeter.LayMs).Field("worstLay", FxMeter.WorstLayMs)
                    .Field("pieces", FxMeter.MostPieces).Field("alive", FxMeter.MostAlive).Field("drawn", FxMeter.Drawn).Field("draw", FxMeter.DrawMs).Close('}')));
                // Lights the effects' own pieces put on the light map (FxShape.Light: three an effect, twelve in all).
                json.Field("skillFxLights", root.SkillFxLights);
                // Projectiles drawn in their skill's own look (not the plain orb or arrow).
                json.Field("skillShots", root.SkillShotsDrawn);
                json.Field("warningSign", root.WarningShown);
                // The boss in the fight: its phase, the attack it is on with that phase's telegraph and how many runs are
                // left of it (2026-11-28, Docs/BossRedesign.md 4.2), and a finisher's name under the boss bar.
                var fighting = world.Bosses.Where(b => !b.IsDead && b.State != BossState.Dormant).OrderBy(b => Vec2.Distance(b.Position, player.Position)).FirstOrDefault();
                json.Field("bossPhase", fighting?.Phase ?? 0);
                json.Field("bossState", fighting?.State.ToString() ?? "");
                json.Field("bossAttack", fighting?.Attack?.Id ?? "");
                // Every boss attack shows its warning, plain blows too (2026-12-03, Docs/Bosses.md 경고 표시): the boss's
                // plain blows (no warning sign: not a finisher) for the web check to call one by one, and whether the
                // boss glows its tell as it winds up.
                json.Field("bossPlain", fighting == null ? "" : string.Join(",", fighting.Definition.Attacks.Where(a => a.Warning != AttackWarning.Strong && a.Weight > 0).Select(a => a.Id)));
                json.Field("bossTell", root.BossTellShown);
                // How many bosses in view are worn out by their finisher, and the breaths drawn over them (Docs/BossPace.md).
                json.Field("bossTired", root.BossTiredShown);
                json.Field("bossBreaths", root.BossBreathsShown);
                json.Field("bossTelegraph", fighting?.Attack?.Telegraph ?? 0);
                json.Field("bossChargesLeft", fighting?.ChargesLeft ?? 0);
                // R1b (2026-11-28): how much longer than its telegraph the boss's last mark waits (a late blow), whether its
                // noto counter was struck, the cues and the sign over it seen, and a late blow's mark as drawn.
                var lastMark = fighting == null ? null : world.Hazards.Where(h => h.Source == fighting.Id && !h.Lingers).OrderBy(h => h.Id).LastOrDefault();
                json.Field("bossWait", lastMark == null || fighting.Attack == null ? 0 : (lastMark.ResolveTick - lastMark.StartTick) / (float)World.TicksPerSecond - fighting.Attack.Telegraph);
                json.Field("bossCountered", fighting?.Countered ?? false);
                json.Field("cues", root.CuesSeen);
                json.Field("badge", root.BadgeShown);
                json.Field("heldFill", root.HeldFill);
                json.Field("heldBlinked", root.HeldBlinked);
                json.Field("heldWhy", root.HeldWhy);
                json.Field("helmets", root.HelmetsDropped);
                json.Field("finisher", GameRoot.FinisherName ?? "");
                json.Field("finisherShown", GameRoot.FinisherShown.width > 0);
                // The shared finisher frame (F1): the card (big, shrink, band), its width and middle in points, the
                // beat (gather, release, after), the dark, the view drawn back, and the long scars.
                json.Field("finisherCard", GameRoot.FinisherCard);
                json.Field("finisherCardWidth", GameRoot.FinisherShown.width);
                json.Field("finisherCardMiddle", GameRoot.FinisherShown.center.y);
                json.Field("uiWidth", Ui.Width).Field("uiHeight", Ui.Height);
                json.Field("finisherStage", root.FinisherStage);
                json.Field("finisherWeak", root.FinisherWeak);
                json.Field("finisherDim", root.FinisherDim);
                // A finisher's own place (WorldView.Ultimate.cs): whose it is, how much of it is there (0 to 1), and whether its name is written over the picture.
                json.Field("scene", root.View?.SceneName ?? "").Field("sceneShown", root.View?.SceneShown ?? 0).Field("nameWritten", root.View?.NameShown ?? false);
                json.Field("viewScale", root.ViewScale);
                json.Field("finisherReleases", root.FinisherReleases);
                json.Field("finisherScars", root.FinisherScars);
                // A boss's own finisher effects (F2): frames drawn gathering, gone off, laid after, and the most pieces and
                // lights one of them laid (at most WorldView.FinisherMostPieces and FinisherMostLights).
                json.Field("finisherOwnGather", root.FinisherOwnGather).Field("finisherOwnRelease", root.FinisherOwnRelease)
                    .Field("finisherOwnAfter", root.FinisherOwnAfter).Field("finisherOwnPieces", root.FinisherOwnPieces)
                    .Field("finisherOwnLights", root.FinisherOwnLights);
                // What the silk mother's blows left on the floor: webs and pools of venom (in the world, and drawn), and
                // whether the player is caught in a web (2026-11-13).
                json.Field("pools", world.Hazards.Count(h => h.Lingers));
                // A boss's ground (2026-11-28, World.BossGround.cs): the field's monsters standing on it (none should), and
                // whether the player is on it.
                json.Field("bossGroundMobs", world.Enemies.Count(e => !e.IsDead && !e.FromBoss && world.InBossGround(e.Position)));
                json.Field("onBossGround", world.InBossGround(player.Position));
                json.Field("poolsShown", root.PoolsShown);
                // R2 (2026-11-28, Docs/Bosses.md 지형·물체·분노): the boss's ground in the world and drawn, its edge, its vents
                // and its rage, and whether the player wades.
                json.Field("lava", world.Hazards.Count(h => h.Shape == HazardShape.Lava));
                json.Field("lavaHarmful", world.Hazards.Count(h => h.Shape == HazardShape.Lava && h.Damage > 0));
                json.Field("rock", world.Hazards.Count(h => h.Shape == HazardShape.Rock));
                json.Field("cracks", world.Hazards.Count(h => h.Shape == HazardShape.Crack));
                json.Field("lavaShown", root.GroundShown(HazardShape.Lava));
                json.Field("rockShown", root.GroundShown(HazardShape.Rock));
                json.Field("cracksShown", root.GroundShown(HazardShape.Crack));
                json.Field("floor", fighting == null ? 0 : World.FloorRadius(fighting));
                json.Field("edgeShown", root.EdgeShown);
                json.Field("fogWallShown", root.FogWallShown);
                json.Field("gimmickSounds", root.GimmickSounds);
                // Where to stand to see the wisp nearest the player, from the player, for "goto <dx> <dy>": a floor tile a few tiles
                // in from it toward the arena's middle (standing on the wisp hid it under the player, 2026-12-01).
                if (root.LocalClient != null && root.FogWallNear(root.LocalClient.Position) is var (fogAt, fogMiddle))
                {
                    var inward = fogMiddle - fogAt;
                    var look = fogAt + inward * (Math.Min(3f, inward.Length) / Math.Max(0.01f, inward.Length));
                    var lookTile = Nearest(world.Map, TileMap.Cell(look.X), TileMap.Cell(look.Y), (x, y) => Walkable(world.Map, x, y));
                    var stand = lookTile is Vec2 tile ? tile : look;
                    json.Field("fogWallDx", (int)MathF.Round(stand.X - root.LocalClient.Position.X)).Field("fogWallDy", (int)MathF.Round(stand.Y - root.LocalClient.Position.Y));
                }
                json.Field("gimmickLooksShown", root.GimmickLooksShown);
                json.Field("vents", world.Props.Count(p => p.Kind == PropKind.Vent));
                json.Field("propsShown", root.PropsShown);
                json.Field("raging", fighting?.Raging ?? false);
                json.Field("rageShown", root.RageShown);
                // R2b (Docs/Bosses.md 기둥·광맥·벽 돌기): pillars and veins standing and drawn, the shadows lit for the core
                // overload, whether the boss is away in the wall, and the shots flying from it.
                json.Field("pillars", world.Props.Count(p => p.Kind == PropKind.Pillar));
                json.Field("veins", world.Props.Count(p => p.Kind == PropKind.Vein));
                json.Field("pillarsShown", root.PropsShownOf(PropKind.Pillar));
                json.Field("veinsShown", root.PropsShownOf(PropKind.Vein));
                // The vein eater's open tunnels and the ore on his beetles' backs (WorldView.VeinEater.cs).
                json.Field("trenchesShown", root.TrenchTiles);
                json.Field("loadsShown", root.LoadsShown);
                json.Field("shadesShown", root.ShadesShown);
                json.Field("wardenPillarsUp", root.WardenPillarsUp).Field("wardenPillarsDown", root.WardenPillarsDown);
                json.Field("wardenPillarsFell", root.WardenPillarsFell).Field("wardenHeels", root.WardenHeels).Field("wardenRolls", root.WardenRolls).Field("wardenShatters", root.WardenShatters);
                json.Field("bossAway", fighting?.Away ?? false);
                json.Field("bossShots", world.Projectiles.Count(p => !p.Friendly && fighting != null && p.Source == fighting.Id));
                // R3 (Docs/Bosses.md 끌기·숨기·벽): sand pits (standing and on the ground) and drawn, threads, walls of
                // water, pulls and pushes laid and drawn, and whether the boss is a mound chasing.
                json.Field("pits", world.Props.Count(p => p.Kind == PropKind.Pit) + world.Hazards.Count(h => h.Shape == HazardShape.Pit));
                json.Field("pitsShown", root.PropsShownOf(PropKind.Pit) + root.GroundShown(HazardShape.Pit));
                json.Field("threads", world.Hazards.Count(h => h.Shape == HazardShape.Tether));
                json.Field("threadsShown", root.ThreadsShown);
                json.Field("waves", world.Hazards.Count(h => h.Shape == HazardShape.Wave));
                json.Field("wavesShown", root.WavesShown);
                // A pair's (EB1, sweep.js "twins"): cords between them, their gate, and ice walls breaking on the screen.
                json.Field("twins", new Json('{').Field("cords", root.View?.CordsShown ?? 0).Field("gate", root.View?.BlackGateShown ?? false).Field("ice", root.View?.IceBreaksShown ?? 0)
                    // Its brands, what wears one and their bursts, the ground of the two colours, and pieces stood up out of blows.
                    .Field("brands", root.View?.BrandsShown ?? 0).Field("worn", $"{root.View?.BrandWorn ?? BrandKind.None}").Field("bursts", root.View?.BrandBursts ?? 0)
                    .Field("frost", root.View?.FrostTiles ?? 0).Field("embers", root.View?.EmberTiles ?? 0).Field("stood", root.View?.TwinPiecesStood ?? 0)
                    // The storms: tiles lit as safe from one now and the most so far, and how many have landed.
                    .Field("shelters", root.View?.StormSheltersShown ?? 0).Field("sheltersMost", root.View?.StormSheltersMost ?? 0).Field("stormsLanded", root.View?.StormsLanded ?? 0)
                    .Field("halves", root.View?.HallPiecesLaid ?? 0).Field("likenesses", root.View?.LikenessesStood ?? 0).Field("treads", root.View?.TwinTreads ?? 0).Raw('}'));
                // The clock's (EB3, sweep.js "dial"): its hall, ring, grey and chains drawn, plates cracked, its pose, and its
                // hands turning and held; the numbers hung over what it holds, hands swung, wheels rolled, swings of its
                // pendulum, and the times its two hands met.
                json.Field("dial", new Json('{').Field("hall", root.View?.ClockHallShown ?? false).Field("turn", root.View?.ClockRingTurn ?? 0).Field("still", root.View?.TimeStillShown ?? 0)
                    .Field("chains", root.View?.ChainsShown ?? 0).Field("cracked", root.View?.PlatesCracked ?? 0).Field("pose", root.View?.ColossusPoseShown ?? "")
                    .Field("hands", world.Hazards.Count(h => h.Shape == HazardShape.Sweep && h.Hand > 0)).Field("held", world.Hazards.Count(h => h.Shape == HazardShape.Sweep && h.Held))
                    .Field("numbers", root.View?.NumbersHung ?? 0).Field("needles", root.View?.HandsHung ?? 0).Field("wheels", root.View?.WheelsRolled ?? 0)
                    .Field("wound", root.View?.WoundBackSeen ?? 0).Field("met", root.View?.MeetingsSeen ?? 0).Raw('}'));
                // The hero's (EB2, sweep.js "echo"): his hut, noto ring and the last day's red sky drawn; echoes named, black
                // blows struck, strokes landed, dummies cut in two and standing, and the times he has knelt;
                // the way they roll as his sword's point shows it (RollHabit), cuts laid for it, and blows swung; the times he
                // rolled aside himself, cut where they were not, and a cut dummy took the colour of the next echo.
                json.Field("echo", new Json('{').Field("house", root.View?.KyleHouseStands ?? false).Field("noto", root.View?.KyleNotoShown ?? false).Field("dusk", root.View?.KyleDuskShown ?? 0)
                    .Field("named", root.View?.KyleEchoesNamed ?? 0).Field("shades", root.View?.KyleShadesStruck ?? 0).Field("cuts", root.View?.KyleCutsLanded ?? 0)
                    .Field("cut", root.View?.KyleDummiesCut ?? 0).Field("standing", nearBoss == null ? 0 : world.Props.Count(p => p.Owner == nearBoss.Id && p.Kind == PropKind.Pillar))
                    .Field("yielded", root.View?.KyleYielded ?? 0)
                    .Field("habit", root.View?.KyleHabitShown ?? 0).Field("habitCuts", root.View?.KyleHabitCuts ?? 0).Field("swings", root.View?.KyleSwings ?? 0)
                    .Field("rolls", root.View?.KyleRolls ?? 0).Field("misreads", root.View?.KyleMisreads ?? 0).Field("lit", root.View?.KyleDummiesLit ?? 0).Raw('}'));
                // The devourer's (EB6, sweep.js "devourer"): the void between the isles, its motion, how much of it is drawn, its
                // parts on it, the inside of it, isles seen falling; who it holds, its throat's scales, its isles, how awakened.
                // The isle nearest the player, its middle from them and its reach, for the bot that keeps to it (patterns.js).
                var isle = fighting == null ? default : world.IslesOf(fighting).OrderBy(i => Vec2.Distance(i.At, player.Position)).FirstOrDefault();
                json.Field("whale", new Json('{').Field("sea", root.View?.VoidSeaShown ?? false).Field("motion", root.View?.WhaleMotionShown ?? "").Field("drawn", root.View?.WhaleDrawn ?? 0)
                    .Field("parts", root.View?.WhalePartsShown ?? "").Field("belly", root.View?.BellyShown ?? false).Field("fallen", root.View?.IslesFallen ?? 0)
                    .Field("held", player.SwallowedBy != 0).Field("beats", player.SwallowBeats).Field("throat", world.Props.Count(p => p.Kind == PropKind.Throat))
                    .Field("isles", fighting == null ? 0 : world.IslesOf(fighting).Count)
                    .Field("isle", isle.Radius <= 0 ? null : $"{isle.At.X - player.Position.X:0.00},{isle.At.Y - player.Position.Y:0.00},{isle.Radius:0.0}").Field("awakening", fighting?.Awakening ?? 0)
                    .Field("open", fighting == null ? 0 : world.AwakeningsOpen(fighting.Definition))
                    // The ground it has eaten and drawn, its lights, those put out of three, what came back, and its works drawn by name.
                    .Field("holes", root.View?.HolesTold ?? 0).Field("holesShown", root.View?.HolesShown ?? 0).Field("lights", root.View?.BellyLightsShown ?? 0)
                    .Field("lightsOut", root.View?.BellyLightsOut ?? 0).Field("filled", root.View?.HolesFilled ?? 0).Field("spewed", root.View?.WhaleSpewed ?? 0)
                    .Field("works", root.View?.WhaleWorksShown ?? "").Raw('}'));
                // The plague marshal's (EB4, sweep.js "swarm"): the heaps it scattered into standing and drawn, those broken and
                // the times it came together, its banners up, its nests standing and broken, the ground rotted and drawn, caps lit, the air gone foul, its fall.
                json.Field("swarm", new Json('{').Field("heaps", world.Props.Count(p => p.Kind == PropKind.Rats)).Field("drawn", root.View?.MarshalHeapsDrawn ?? 0)
                    .Field("broken", root.View?.MarshalHeapsBroken ?? 0).Field("copy", root.View?.MarshalCopySeen ?? false).Field("gathered", root.View?.MarshalGatherings ?? 0)
                    .Field("banner", root.View?.MarshalBannerUp ?? false).Field("banners", world.Props.Count(p => p.Kind == PropKind.Banner))
                    .Field("nests", world.Props.Count(p => p.Kind == PropKind.Nest)).Field("nestsBroken", root.View?.MarshalNestsBroken ?? 0)
                    .Field("rot", root.View?.MarshalRotTold ?? 0).Field("rotShown", root.View?.MarshalRotShown ?? 0)
                    .Field("caps", root.View?.MarshalCapsLit ?? 0).Field("waves", world.Hazards.Count(h => h.Shape == HazardShape.Wave)).Field("murk", root.View?.MarshalMurkShown ?? 0)
                    .Field("fallen", root.View?.MarshalFallen ?? 0).Raw('}'));
                // EB10 (the black-winged apostle): its court, its lamps still burning, the quills left standing, blows turned
                // back, walls of feathers fallen, strokes swung, feathers thrown and called back, moves of the light, white feathers stilled, the shades of the light, the name written in the air and its fall; the dusk behind each feather, rays a feather stopped, great feathers fallen.
                json.Field("apostle", new Json('{').Field("court", root.View?.ApostleCourtStands ?? false).Field("lamps", root.View?.ApostleLampsLit ?? 0)
                    .Field("quills", root.View?.ApostleQuills ?? 0).Field("pointers", root.View?.ApostlePointers ?? 0).Field("guard", root.View?.ApostleGuardShown ?? false).Field("parries", root.View?.ApostleParries ?? 0)
                    .Field("walls", root.View?.ApostleWalls ?? 0).Field("swings", root.View?.ApostleSwings ?? 0).Field("thrown", root.View?.ApostleThrown ?? 0).Field("recalled", root.View?.ApostleRecalled ?? 0).Field("lightMoves", root.View?.ApostleLightMoves ?? 0)
                    .Field("stills", root.View?.ApostleStills ?? 0).Field("glints", root.View?.ApostleGlints ?? 0).Field("shades", root.View?.ApostleShades ?? 0).Field("judged", root.View?.ApostleJudged ?? 0).Field("name", root.View?.ApostleNameShown ?? false)
                    .Field("softShades", root.View?.ApostleSoftShades ?? 0).Field("raysStopped", root.View?.ApostleRaysStopped ?? 0).Field("greatPlumes", root.View?.ApostleGreatPlumes ?? 0).Field("snuffs", root.View?.ApostleSnuffOrder ?? "")
                    .Field("fell", root.View?.ApostleFell ?? 0).Field("awakening", fighting?.Awakening ?? 0).Raw('}'));
                // EB8 (the red dragon, sweep.js "dragon"): its rows drawn, what it does, its ten parts whole (1) or broken (0) in
                // World.DragonPart's order, how many broke, and the bars over them.
                json.Field("dragon", new Json('{').Field("drawn", root.View?.DragonDrawn ?? 0).Field("does", root.View?.DragonDoes ?? "").Field("parts", root.View?.DragonPartsShown ?? "")
                    .Field("breaks", root.View?.DragonBreaks ?? 0).Field("bars", GameRoot.DragonPartBars).Field("awakening", fighting?.Awakening ?? 0).Raw('}'));
                // EB9 (the black hydra, sweep.js "hydra"): its rows drawn, what it does, its heads on (1) or off (0) in
                // World.HydraHead's order, how many were cut off and how often they grew back, the bars over them, the
                // seconds left to cut the others, whether it is under the water, how clear its lake is, and its last beat.
                json.Field("hydra", new Json('{').Field("drawn", root.View?.HydraDrawn ?? 0).Field("does", root.View?.HydraDoes ?? "").Field("heads", root.View?.HydraHeadsShown ?? "")
                    .Field("cuts", root.View?.HydraCuts ?? 0).Field("regrowths", root.View?.HydraRegrowths ?? 0).Field("bars", GameRoot.HydraHeadBars).Field("window", GameRoot.HydraWindowShown)
                    .Field("under", root.View?.HydraUnder ?? false).Field("lake", root.View?.HydraLake ?? 0).Field("beat", root.View?.HydraBeat ?? "").Field("awakening", fighting?.Awakening ?? 0).Raw('}'));
                // EB5 (the old demon king): his memories lit, the hall's floor changed and the sky seen through it, shadows that
                // walk behind, the child he plays and what striking her gave him, mirrors broken, the night and its lantern.
                json.Field("shadow", new Json('{').Field("memories", root.View?.DemonMemoriesLit ?? 0).Field("blows", root.View?.DemonBlowsShown ?? 0)
                    .Field("lances", root.View?.DemonLancesStood ?? 0).Field("falls", root.View?.DemonHallFalls ?? 0).Field("sky", root.View?.DemonSkyTiles ?? 0)
                    .Field("shades", world.Props.Count(p => p.Kind == PropKind.Shade)).Field("shadesDrawn", root.View?.DemonShadesDrawn ?? 0)
                    .Field("lou", fighting != null && world.LouShown(fighting)).Field("heals", root.View?.DemonLouHeals ?? 0).Field("mirrors", root.View?.DemonMirrorsBroken ?? 0)
                    .Field("night", root.View?.DemonNightShown ?? 0).Field("lantern", root.View?.DemonLanternShown ?? false).Field("fallen", root.View?.DemonFallen ?? 0)
                    .Field("prints", root.View?.DemonPrints ?? 0).Field("hands", root.View?.DemonHandsSlammed ?? 0).Field("curls", root.View?.DemonCurls ?? 0).Raw('}'));
                // Beats landed (boss_beats.csv, any boss's) and how many of them were ones that came again.
                json.Field("surges", root.View?.SurgesShown ?? 0).Field("repeats", root.View?.RepeatsShown ?? 0);
                json.Field("drags", world.Hazards.Count(h => h.Shape == HazardShape.Pull || h.Shape == HazardShape.Push));
                json.Field("dragsShown", root.DragsShown);
                // The tide serpent's (Docs/Bosses.md 물때, sweep.js "serpent"): tiles of its hall under water, times the tide
                // moved, crests of it, lengths and loops of its body seen out of it, knots it drew, and swims with its fin out.
                json.Field("serpent", new Json('{').Field("tiles", root.View?.TideTiles ?? 0).Field("tides", root.View?.SerpentTides ?? 0)
                    .Field("crests", root.View?.SerpentCrests ?? 0).Field("lengths", root.View?.SerpentLengths ?? 0).Field("loops", root.View?.SerpentLoops ?? 0)
                    .Field("knots", root.View?.SerpentKnots ?? 0).Field("fins", root.View?.SerpentFins ?? 0).Raw('}'));
                // The antlion's marks seen running down the slope so far.
                json.Field("slides", root.SandSlides);
                // How wide its pit is drawn (tenths of a tile from its middle), wider each phase; 0 for none.
                json.Field("sandPit", Mathf.RoundToInt((root.View?.SandPit ?? 0) * 10));
                // 2026-11-29 (Docs/FinisherFixesA.md): a drag that turned over is a push the whole arena over.
                json.Field("pushes", world.Hazards.Count(h => h.Shape == HazardShape.Push));
                // R4a (Docs/Bosses.md 순서·막간): crystals, eggs and banners standing and drawn, crystals lit now and the
                // chimes heard, marks following, bands laid, and whether the boss is in its interlude.
                json.Field("crystals", world.Props.Count(p => p.Kind == PropKind.Crystal));
                // The prison's crystals stand wide round the arena (2026-11-29): how many are 4 tiles or more from its middle.
                json.Field("crystalsWide", fighting == null ? 0 : world.Props.Count(p => p.Kind == PropKind.Crystal && Vec2.Distance(p.Position, fighting.Home) >= 4));
                json.Field("eggs", world.Props.Count(p => p.Kind == PropKind.Egg));
                json.Field("banners", world.Props.Count(p => p.Kind == PropKind.Banner));
                json.Field("crystalsShown", root.PropsShownOf(PropKind.Crystal));
                json.Field("eggsShown", root.PropsShownOf(PropKind.Egg));
                json.Field("bannersShown", root.PropsShownOf(PropKind.Banner));
                json.Field("crystalsLit", root.CrystalsLit);
                json.Field("chimes", root.ChimesHeard);
                json.Field("orderMarks", world.Hazards.Count(h => h.Order > 0));
                // The crystal queen's bent light (Docs/Bosses.md 꺾이는 빛): turned at a crystal, crystals sung, lit now.
                json.Field("queenBends", root.View?.QueenBends ?? 0).Field("queenNotes", root.View?.QueenNotesRung ?? 0).Field("queenLit", root.View?.QueenCrystalsLit ?? 0);
                // She never walks: leaps landed, whether she sits on crystal now, and the shards of broken ones lying.
                json.Field("queenLeaps", root.View?.QueenLeaps ?? 0).Field("queenSeated", root.View?.QueenSeated ?? false).Field("queenShards", root.View?.QueenShardsLying ?? 0);
                // Finisher review 2: the prison's bursts marked where crystals will rise, the webs lying on the floor,
                // the flood's bolts and flashes grown in water, and how far from its target the rain's furthest rock fell.
                json.Field("cageMarks", world.Hazards.Count(h => h.RaisesCrystal));
                json.Field("webs", world.Hazards.Count(h => h.Shape == HazardShape.Web && h.Source != 0));
                json.Field("flooded", world.Hazards.Count(h => h.Flooded));
                // A rift's band round its arms (finisher review 3) and the widest circle marked now (the judgement's nine).
                json.Field("riftBands", world.Hazards.Count(h => h.Shape == HazardShape.Ring && h.Group != 0));
                json.Field("widestCircle", world.Hazards.Where(h => h.Shape == HazardShape.Circle && h.Damage > 0).Select(h => h.Size).DefaultIfEmpty(0).Max());
                // Puddles a flood's lightning lands on or runs through now (finisher review 3: five struck at random).
                json.Field("litPuddles", world.Props.Count(p => p.Kind == PropKind.Puddle
                    && world.Hazards.Any(h => h.Flooded && Vec2.Distance(h.Position, p.Position) < 0.01f)));
                json.Field("rainReach", fighting == null ? 0 : world.Hazards.Where(h => h.Source == fighting.Id && h.Shape == HazardShape.Circle && h.Damage > 0)
                    .Select(h => Vec2.Distance(h.Position, player.Position)).DefaultIfEmpty(0).Max());
                // The breaths after a finisher (finisher review 4): how many were counted and the last one's seconds, from
                // its last mark landing to the first plain blow's telegraph after it (-1 before any).
                json.Field("breaths", fighting == null ? 0 : fighting.Breaths.Count);
                json.Field("lastBreath", fighting == null || fighting.Breaths.Count == 0 ? -1 : fighting.Breaths[fighting.Breaths.Count - 1]);
                // The other way round: from the plain blows' last mark to a finisher's telegraph.
                json.Field("leads", fighting == null ? 0 : fighting.Leads.Count);
                json.Field("lastLead", fighting == null || fighting.Leads.Count == 0 ? -1 : fighting.Leads[fighting.Leads.Count - 1]);
                json.Field("interlude", fighting != null && fighting.State == BossState.Interlude);
                json.Field("interludeShown", GameRoot.InterludeShown ?? "");
                json.Field("targetsShown", root.TargetsShown);
                json.Field("ringsShown", root.RingsShown);
                json.Field("volleysHeard", root.VolleysHeard);
                json.Field("ghostsShown", root.GhostsShown);
                json.Field("ghostSquads", root.GhostSquads);
                json.Field("generalOrders", root.GeneralOrders);
                json.Field("drummersShown", root.PropsShownOf(PropKind.Drummer));
                json.Field("bands", world.Hazards.Count(h => h.Order > 0 && h.Shape == HazardShape.Line));
                // R4b (Docs/Bosses.md 분신·되감기·별 미로): images, puddles and gates standing and drawn, hands, echoes and
                // maze rings laid and drawn, the hourglass and the mist, puddle flashes and images broken, gravity turned.
                json.Field("clones", world.Props.Count(p => p.Kind == PropKind.Clone && !p.Herald));
                // Finisher review B: the wraith's heralds (drawn as images too), lines struck and lines only shown (the
                // lotus flashes' lanes before they are run).
                json.Field("heralds", world.Props.Count(p => p.Herald));
                // The crown wraith's ball: its dancers and the steps the crown lays before it, and the lines dancers draw.
                json.Field("dancers", world.Props.Count(p => p.Kind == PropKind.Dancer));
                json.Field("ballSteps", world.Props.Count(p => p.Kind == PropKind.Step));
                json.Field("dancersShown", root.DancersShown);
                json.Field("stepsShown", root.StepsShown);
                json.Field("dancerLines", root.DancerLines);
                json.Field("throws", fighting?.ThrowsMade ?? 0);
                json.Field("lances", world.Hazards.Count(h => h.Shape == HazardShape.Line && h.Damage > 0));
                json.Field("lanesShown", world.Hazards.Count(h => h.Shape == HazardShape.Line && h.Damage == 0 && h.Source != 0));
                json.Field("clonesShown", root.ClonesShown);
                json.Field("clonesBroken", root.ClonesBroken);
                json.Field("puddles", world.Props.Count(p => p.Kind == PropKind.Puddle));
                json.Field("puddlesShown", root.PuddlesShown);
                json.Field("puddleFlashes", root.PuddleFlashes);
                json.Field("gates", world.Props.Count(p => p.Kind == PropKind.Gate));
                json.Field("gatesShown", root.GatesShown);
                // Only an attack's own marks: the antlion's funnel pull (World.FunnelCause 250) and other causes past the
                // attack list name no attack (it threw "Index was out of range" while the antlion came up).
                json.Field("hands", world.Hazards.Count(h => fighting != null && h.Source == fighting.Id && h.Cause > 0
                    && h.Cause <= fighting.Definition.Attacks.Count && fighting.Definition.Attacks[h.Cause - 1].Shape == AttackShape.Hands));
                json.Field("handsShown", root.HandsShown);
                json.Field("echoes", world.Hazards.Count(h => h.Echo));
                json.Field("echoesShown", root.EchoesShown);
                json.Field("mazeRings", world.Hazards.Count(h => h.Shape == HazardShape.Maze));
                json.Field("mazeRingsShown", root.MazeRingsShown);
                json.Field("starsShown", root.StarsShown);
                json.Field("hourglassShown", root.HourglassShown);
                json.Field("mistShown", root.MistShown);
                json.Field("gravityTurned", root.GravityTurned);
                json.Field("gravityRimShown", GameRoot.GravityRimShown);
                json.Field("bossChasing", fighting != null && fighting.State == BossState.Telegraph && fighting.Attack != null && fighting.Attack.Chases);
                json.Field("wading", player.Afflictions.Wading);
                // R3·R4 left over (Docs/BossRedesign.md 8): harmful lines laid (a fan of lances, images' runs, jets across a
                // gap), circles laid, and a boss's shots on their way home to it (the void lord's ring come back).
                json.Field("lineMarks", world.Hazards.Count(h => h.Shape == HazardShape.Line && h.Damage > 0));
                json.Field("circleMarks", world.Hazards.Count(h => h.Shape == HazardShape.Circle && h.Damage > 0));
                json.Field("shotsHome", world.Projectiles.Count(p => !p.Friendly && world.FindBoss(p.Source) is Boss b && Vec2.Dot(p.Velocity, b.Position - p.Position) > 0.5f * p.Velocity.Length * Vec2.Distance(b.Position, p.Position)));
                json.Field("snared", player.Afflictions.Snared);
                // Ordinary monsters' attacks (monster_attacks.csv, 2026-11-21): those near that fight from the sheet with
                // their state and attack, their marks and what they left in the world, and what the screen draws of them
                // (marks on the ground with those made from a monster's state, pools, one-off effects, pieces, shots).
                json.Field("mobs", string.Join(" ", near.Where(e => e.Definition.Attacks.Count > 0).Select(e => $"{e.Definition.Id}:{e.State}:{e.Attack?.Id ?? "-"}")));
                json.Field("mobHazards", world.Hazards.Count(h => h.Mark != 0 && !h.Lingers));
                json.Field("mobPools", world.Hazards.Count(h => h.Mark != 0 && h.Lingers));
                json.Field("mobMarksShown", root.MonsterMarksShown);
                // Marks whose reach is not shown (warn blank in monster_attacks.csv, Docs/MonsterWarnings.md) and bodies
                // drawn drawing back for such a blow, last frame.
                json.Field("mobHiddenMarks", root.MonsterHiddenMarks);
                json.Field("mobWindBacks", root.MonsterWindBacks);
                json.Field("mobPoolsShown", root.MonsterPoolsShown);
                json.Field("mobFx", root.MonsterFxAlive);
                json.Field("mobFxPieces", root.MonsterFxPieces);
                json.Field("warnsShown", root.WarnsShown);
                json.Field("blastPieces", root.BlastPieces);
                json.Field("bossFx", root.BossFxCount);
                json.Field("bossFxPieces", root.BossFxPieces);
                json.Field("playerFxPieces", root.PlayerFxPieces);
                json.Field("playerFxStrongest", root.PlayerFxStrongest);
                json.Field("bossFxStrongest", root.BossFxStrongest);
                json.Field("hitFx", root.HitFxCount);
                json.Field("hitFxPieces", root.HitFxPieces);
                json.Field("hitFxAll", root.HitFxAll);
                json.Field("numbers", root.NumbersShown);
                json.Field("numberSlots", root.NumberSlots);
                json.Field("floorScars", root.FloorScars);
                json.Field("enemyShots", root.EnemyShots);
                json.Field("shotEnds", root.ShotEnds);
                json.Field("aimDots", root.AimDots);
                // What the host says before it happens (0.113.0, Docs/EffectsRework.md 14절). roundAim: the angle
                // (degrees) the lines of a boss's burst or spiral all round start at while they are drawn, -1 when none
                // is; roundAimLast: the last such angle. enemyShotWays: the ways the enemy shots drawn now fly.
                // targetAims: lines drawn to the player a monster's single shot is for, targetAimWay the last one's way.
                // landingMark: where a skill's projectile is said to end (while it is said, else "-"); lastBurst: where
                // the last skill's burst was, skillBursts how many so far. namedHits: blows so far whose element the host
                // named; lastHitElement: what the last of those was drawn as.
                var view = root.View;
                json.Field("roundAim", view != null && view.RoundAimShown ? Mathf.RoundToInt(view.RoundAimDegrees * 10) / 10f : -1);
                json.Field("roundAimLast", view != null ? Mathf.RoundToInt(view.RoundAimDegrees * 10) / 10f : -1);
                // A burrow's or a leap's rocks lined up before it comes down (0.114.0): frames shown, and how far from
                // the boss the lines start (the landing spot, not where it winds up).
                json.Field("landAims", view != null ? view.LandAims : 0);
                json.Field("landAimAway", view != null && awake != null ? Mathf.RoundToInt(Vec2.Distance(view.LandAimAt, awake.Position) * 10) / 10f : -1);
                json.Field("enemyShotWays", view != null ? string.Join(" ", view.EnemyShotWays().Take(40).Select(w => FormattableString.Invariant($"{w:0.0}"))) : "");
                json.Field("targetAims", view?.TargetAimCount ?? 0);
                json.Field("targetAimWay", view != null ? Mathf.RoundToInt(view.TargetAimDegrees * 10) / 10f : -1);
                json.Field("landingMark", view != null && view.LandingMarkShown ? FormattableString.Invariant($"{view.LandingMark.X:0.00},{view.LandingMark.Y:0.00}") : "-");
                json.Field("lastBurst", view != null ? FormattableString.Invariant($"{view.LastSkillBurst.X:0.00},{view.LastSkillBurst.Y:0.00}") : "-");
                json.Field("skillBursts", view?.SkillBursts ?? 0);
                json.Field("lastHitElement", view != null ? view.LastHitElement.ToString() : "-");
                json.Field("namedHits", view?.NamedHits ?? 0);
                // The weapon kinds' own motions and feel (Docs/Weapons.md 묶음 B, WeaponFeel).
                json.Field("heldStyle", view?.HeldStyle ?? "-");
                json.Field("strikeLength", view != null ? Mathf.Round(view.StrikeLengthShown * 1000) / 1000f : 0);
                json.Field("blowShake", view != null ? Mathf.Round(view.LastBlowShake * 1000) / 1000f : 0);
                json.Field("blowStop", view != null ? Mathf.Round(view.LastBlowStop * 1000) / 1000f : 0);
                json.Field("kindShots", view?.KindShotsShown ?? 0);
                json.Field("trembling", view?.TremblingShown ?? 0);
                json.Field("ownAttackSounds", view?.OwnAttackSounds ?? 0);
                json.Field("ownArcs", view?.OwnArcsShown ?? 0);
                json.Field("lastShotLook", view != null ? view.LastShotLook.ToString() : "-");
                json.Field("orbBursts", view?.OrbBurstsShown ?? 0);
                // A gun's and a cannon's own (WorldView.Arts): flashes at the muzzle, rounds and shells that ended in sparks
                // or a blast, and reloads drawn and heard.
                json.Field("muzzles", view?.MuzzlesShown ?? 0);
                json.Field("roundsEnded", view?.RoundsEnded ?? 0);
                json.Field("unseenEnds", view?.UnseenShotEnds ?? 0);
                json.Field("reloads", view?.ReloadsShown ?? 0);
                json.Field("mobShots", root.MonsterShotsDrawn);
                // F2 (Docs/EffectsRework.md 15): monsters' blows landed as their warning's shape and shots drawn in a
                // kind's own colour; bands of pools drawn; flashes where shots were let fly and how many shots the last
                // was for; bits thrown as pieces where square dots were; explosions in place of plain bursts; the
                // general's white blade through blows other than the cleave; a spiral's later volleys lined up.
                json.Field("mobShapeBlows", view?.MobShapeBlows ?? 0);
                json.Field("mobOwnShots", view?.MobOwnShots ?? 0);
                json.Field("poolBands", view?.PoolBands ?? 0);
                json.Field("muzzleFlashes", view?.MuzzleFlashes ?? 0);
                json.Field("muzzleShots", view?.LastMuzzleShots ?? 0);
                json.Field("bitsThrown", view?.BitsThrown ?? 0);
                json.Field("explosions", view?.Explosions ?? 0);
                json.Field("whiteBlades", view?.WhiteBlades ?? 0);
                json.Field("spiralAims", view?.SpiralAims ?? 0);
                // E5: monsters' marks drawn as pictures of their shape, and bodies drawn rushing (dust, lines of speed).
                json.Field("mobWarnsShown", root.MonsterWarnsShown);
                json.Field("mobRushes", root.MonsterRushesShown);
                json.Field("rooted", player.Afflictions.Rooted);
                // The rest of the kinds (2026-11-22): blows shown so far (a count that only grows), those under the
                // ground near and their mounds drawn, lines between soldiers, bombers' blasts, grey numbers for blows a
                // guard turned, and whether the player is poisoned.
                json.Field("mobBlows", root.MonsterBlowsShown);
                // Marks shown over the heads of packs that noticed someone (a count that only grows, World.Packs.cs).
                json.Field("alertsShown", root.AlertsShown);
                json.Field("mobBuried", near.Count(e => e.Buried));
                json.Field("mobMounds", root.MonsterMoundsShown);
                json.Field("mobLinks", root.MonsterLinksShown);
                json.Field("explosions", root.ExplosionsShown);
                json.Field("guardedNumbers", root.GuardedNumbersShown);
                json.Field("poisoned", player.Afflictions.Poisoned);
                json.Field("renderTrace", root.RenderTrace);
                // The bosses' motions (Docs/BossMotion.md): the picture each boss is in now, and the falls of their own under way.
                json.Field("bossMotion", root.BossMotionShown);
                json.Field("bossFalls", root.BossFallsShown);
                json.Field("loot", world.GroundLoot.Count(l => Vec2.Distance(l.Position, player.Position) < 6));
                json.Field("lootAll", world.GroundLoot.Count);
                // The nearest copper vein within 16 tiles, as the minimap marks it (MapView.Sense).
                (int X, int Y)? vein = null;
                int px0 = TileMap.Cell(player.Position.X), py0 = TileMap.Cell(player.Position.Y), veinDistance = int.MaxValue;
                for (int vy = py0 - 16; vy <= py0 + 16; vy++)
                {
                    for (int vx = px0 - 16; vx <= px0 + 16; vx++)
                    {
                        if (!world.Map.InBounds(vx, vy) || world.Map[vx, vy] != TileType.CopperOre) continue;
                        int d = (vx - px0) * (vx - px0) + (vy - py0) * (vy - py0);
                        if (d <= 256 && d < veinDistance)
                        {
                            veinDistance = d;
                            vein = (vx, vy);
                        }
                    }
                }
                json.Field("veinAt", vein is (int ox, int oy) ? $"{ox - px0},{oy - py0}" : null);
                var drop = world.GroundLoot.Where(l => Vec2.Distance(l.Position, player.Position) < 10).OrderBy(l => Vec2.Distance(l.Position, player.Position)).FirstOrDefault();
                json.Field("lootAt", drop == null ? null : $"{drop.Position.X - player.Position.X:0.00},{drop.Position.Y - player.Position.Y:0.00}");
                var machines = world.Machines.Where(m => Vec2.Distance(TileMap.Center(m.X, m.Y), player.Position) < 12).ToList();
                json.Field("machines", string.Join(" ", machines.Select(m => $"{m.Kind}{(world.IsPowered(m) ? "+" : "")}{(m.Enabled ? "" : "-off")}")));
                json.Field("bosses", string.Join(" ", world.Bosses.Select(b => $"{b.Definition.Id}:{b.Health:0}/{b.MaxHealth:0}:p{b.Phase}:{b.State}:{b.Attack?.Id ?? "-"}:{(b.State == BossState.Telegraph && b.Attack != null ? World.TellOf(b.Attack.Shape).ToString() : "-")}")));
                json.Field("defense", world.ActiveDefense == null ? null : $"wave {world.ActiveDefense.Wave} stone {world.ActiveDefense.StoneHealth:0}/{world.ActiveDefense.MaxStoneHealth:0}");
                var riftRun = world.RiftRuns.FirstOrDefault();
                json.Field("rift", riftRun == null ? null : $"level {riftRun.Level} stage {riftRun.Stage} {riftRun.Phase} wave {riftRun.Wave} tower {riftRun.TowerHealth:0}/{riftRun.TowerMax:0} left {riftRun.MonstersLeft}");
                json.Field("riftInside", riftRun != null && world.RiftAt(player.Position) == riftRun);
                json.Field("riftPlaced", riftRun?.PlacedCount ?? 0);
                // D8: what the party may still put down after the challenge.
                json.Field("riftPutsLeft", riftRun?.PutsLeft ?? 0);
                json.Field("riftShape", riftRun?.Dungeon.Layout.RiftShape.ToString());
                json.Field("riftBiome", riftRun?.Dungeon.Layout.Biome.ToString());
                // D4: shells left in the run's mortars, ammo in its turrets of every tier (both fall as they shoot).
                var riftMachines = riftRun == null ? new List<Machine>() : world.Machines.Where(m => riftRun.Placed.Contains(m.Y * world.Map.Width + m.X)).ToList();
                json.Field("riftShells", riftMachines.Where(m => m.Kind == TileType.Mortar).Sum(m => m.Input.Values.Sum()));
                json.Field("riftAmmo", riftMachines.Where(m => World.IsTurret(m.Kind)).Sum(m => m.Input.Values.Sum()));
            }
            return json.Close('}');
        }
    }
}
