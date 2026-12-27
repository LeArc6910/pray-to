using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // What a boss's arena is made to look like (arenas.csv arena, Docs/Bosses.md 아레나 컨셉): the generator shapes
    // and dresses the room by it (WorldGenerator.DressArenas), and the view picks its floor by it.
    public enum ArenaKind : byte
    {
        // Bare: the round room of red flagstones every arena was before (2026-11-17), and any arena with no row.
        Plain,
        // A fallen shrine: eight-sided, broken pillars and statues round the rim, an inlaid ring.
        Ruin,
        // A crystal nest: webs across the floor, cocoons and crystal spires in the corners.
        Nest,
        // A lava basin: pools of lava in the rim, glowing cracks running in from them.
        Caldera,
        // A summoning altar: a great circle of runes on the floor, rune stones and braziers at its points.
        Altar,
        // A drowned hall: pools along the walls with planks over them, pillars standing in the water.
        Flooded,
        // A sand pit: rings going down to the middle, bones thrown out round the edge.
        Pit,
        // A war camp: banners, weapon racks, totems and fires round a trodden ground.
        Warcamp,
        // A sunken chapel: water in the corners, an aisle of runes up to a throne, lanterns.
        Chapel,
        // A mine gallery: rails across it, carts and heaps of ore, the floor cracked from below.
        Mine,
        // A duelling ground under cherry trees: a round stone court, a gate at each way in, petals on the floor.
        Dojo,
        // A throne hall of black iron: squared, a red carpet up the middle to the throne, armour and banners.
        Hall,
        // A crypt hung with webs: thick webs, cocoons, bones.
        Web,
        // Before the black castle's gate, deep in the ice caves (EB1): bare ice, spikes and crystals, the shut gate above.
        Gate,
        // Under the royal castle (EB3): a clock's face for a floor, its rim turning, the kingdom's arms on the walls.
        Clock,
        // The far side of the great door (EB6): isles of old stone over the void, stars set in their floor.
        Isles,
        // Behind the hero's hut (EB2): an open clearing at dawn, straw dummies on it, the hut's roof at its back.
        Clearing,
        // Deep in the mushroom forest (EB4): a round hollow the plague marshal's rats have rotted, its caps withering.
        Rot,
        // The old temple's inner court (EB10): open and round, a ring of old runes let into its stone, lamps about it.
        Sanctum,
        // Inside Lou's dream (EB5): the black castle's throne hall, crayon stars, then a mirror under a starless sky.
        Dream,
        // Where the red star fell (EB8): a wide crater deep in the abyss, scorched, broken rock about its rim.
        Crater,
        // Under the lake (EB9): a wide round hollow the black rain drained into, what sank lying about its rim.
        Lakebed,
    }

    // How a boss comes to be there when someone walks in (arenas.csv appear): the sort the fight's opening belongs to.
    public enum BossAppearance : byte
    {
        // There all along, still: a statue, someone sitting, something set hard in the rock.
        Wait,
        // Hidden under the floor, the water or the sand, and up out of it.
        Lurk,
        // Down from the roof.
        Descend,
        // Walks in.
        March,
        // Called up in a circle.
        Summon,
    }

    // The motion a boss comes in with (arenas.csv entrance). Common is the same for every boss that has no motion of
    // its own: the view turns to it, its name is shown, it stirs. The rest are a boss's own (the view's art).
    // What wakes a boss (Docs/BossArenas.md 3절, arenas.csv wake). Near is the old way: anyone a tile inside the room.
    public enum BossWake : byte
    {
        Near,
        // Over the threshold: a line across the way in, not the middle (①).
        Threshold,
        // Going round its grounds until it sees someone (②).
        Roam,
        // An offering at the altar; the first time, lamps lit (③).
        Summon,
        // Something done in the room: eggs broken, a guard felled, veins mined (④).
        Trigger,
        // Passing the room's very middle, and the way behind falls in (⑤).
        Ambush,
        // Only at dawn by the game's clock (Docs/EndgameBosses.md N10).
        Dawn,
        // Its steps done one after another (Docs/BossEncounters.md 3절, arenas.csv trigger "plates:3:order>light:4").
        Gimmick,
    }

    // A kind of step of a gimmick (Docs/BossEncounters.md 3절, World.BossGimmick).
    public enum GimmickKind : byte
    {
        // Things to break (eggs, banners, veins by its arena's idea).
        Props,
        // Plates to step on and light, in their order with :order.
        Plates,
        // Lamps to light by hand ([켜기]), in their order with :order.
        Light,
        // Bells to strike till they ring.
        Strike,
        // Something laid at its middle (the item named).
        Bait,
        // Picked foes beaten one at a time.
        Duel,
        // Wedges to mine with a pickaxe.
        Wedge,
        // Dawn by the game's clock (World.BossEcho.cs), only as the first step: past it, the steps begin again.
        Dawn,
        // Chains to cut by hand ([끊기]); they stand as lamps do (PropKind.Lamp), drawn as chains.
        Chains,
        // Memories to touch by hand ([만지기], EB5): where the child stopped on its way up to the throne. As lamps do.
        Memories,
    }

    // One step of a gimmick: what, how many, whether in order, and for a bait the item.
    public sealed class GimmickStep
    {
        internal GimmickStep(GimmickKind kind, int count, bool ordered = false, string item = "", bool walk = false)
        {
            Kind = kind;
            Count = count;
            Ordered = ordered;
            Item = item ?? "";
            Walk = walk;
        }

        public GimmickKind Kind { get; }
        public int Count { get; }
        public bool Ordered { get; }
        public string Item { get; }
        // Its things stand along the way from the arena's entrance to its far end, and their order is that way's.
        public bool Walk { get; }
    }

    public enum BossEntrance : byte
    {
        Common,
        // Up through the floor as it splits (the vein eater).
        Burrow,
        // Down its own thread from the roof, the legs opening (the silk mother).
        Thread,
        // Up from sitting on its heels, the hand going to the hilt (the shrine samurai).
        Seated,
        // Walking out dragging its hammer, and the hammer brought down (the black knight).
        Stride,
        // A heap of stone that wakes: eyes and core lit, up on its feet, the floor pounded (the cave warden).
        Awaken,
        // Buried at the bottom of its pit with the jaw tips showing: sand flicked out, then up out of the sand, the
        // jaws snapping (the antlion).
        Ambush,
        // Asleep in a cocoon of crystal that cracks with light and bursts; it unfolds and rears with its crown
        // blazing (the crystal spider queen).
        Cocoon,
        // Kneeling before his planted sword: up on his feet, the sword pulled free and raised with a roar (the mad
        // general).
        Kneel,
        // Under the water of its flooded hall with only ripples showing: bubbles rising, the head breaking the
        // surface, then up out of the water with the frills flared and a roar (the tide serpent).
        Surface,
        // A rift opening in the altar's floor: the crown rising out of it, the eyes lit, the whole of him drawn up out
        // of it with the cape spread and a roar (the void lord).
        Rift,
        // Only its rusted crown lying on the floor in a little mist: the crown rises, lightning strikes it, the body
        // gathers out of the mist under it and it spreads its arms with a roar (the crown wraith).
        Manifest,
        // Under the lava of its caldera with only bubbles showing: a crusted fist breaking the surface, heaving itself
        // up and out, its seams lit from its heart outward, and a roar (the lava titan).
        Erupt,
        // Up out of the void beside the isles, over them and round (the void devourer).
        Breach,
        // Head bowed in its chains, up to its waist in the floor: its eye lit, the chains falling away, its arms swung up to
        // the hour and its bell struck (the royal colossus).
        Unchain,
        // Rats running in from every side to one heap, the heap up into armour with a cloak and a spear, and a roar (the
        // plague marshal).
        Gather,
    }

    public sealed class ArenaDefinition
    {
        internal ArenaDefinition(string boss, ArenaKind kind, BossAppearance appearance, BossEntrance entrance, float seconds, float again, string title,
            string say = "", string fall = "", ArenaForm shape = ArenaForm.Round, BossWake wake = BossWake.Near, int trigger = 0, string offer = "", bool lair = false,
            IReadOnlyList<GimmickStep> steps = null, int clue = 0, string locked = "", IReadOnlyList<string> calls = null)
        {
            Calls = calls ?? new string[0];
            Steps = steps ?? new GimmickStep[0];
            Clue = clue;
            Locked = locked ?? "";
            Lair = lair;
            Trigger = trigger;
            Offer = offer ?? "";
            Shape = shape;
            Wake = wake;
            Boss = boss;
            Kind = kind;
            Appearance = appearance;
            Entrance = entrance;
            Seconds = seconds;
            Again = again;
            Title = title;
            Say = say ?? "";
            Fall = fall ?? "";
        }

        public string Boss { get; }
        public ArenaKind Kind { get; }
        public BossAppearance Appearance { get; }
        public BossEntrance Entrance { get; }
        // How long the boss takes to come in the first time it wakes in a world, and every time after (seconds).
        public float Seconds { get; }
        public float Again { get; }
        // What it is called under its name on the card shown as it comes in.
        public string Title { get; }
        // What the boss says as it comes in the whole way, under its card, and as it falls (arenas.csv say and fall,
        // 2026-11-30, Docs/Scenario.md): empty for a boss that does not speak (a beast).
        public string Say { get; }
        public string Fall { get; }
        // The ground's form in worlds made since the arenas took shapes (WorldGenerator.ArenaShapeVersion); Round
        // before them and when the column is empty.
        public ArenaForm Shape { get; }
        public BossWake Wake { get; }
        // With wake Trigger: how many things stand to be broken (empty for three).
        public int Trigger { get; }
        // With wake Summon: the material laid on the altar to call it again (empty: nothing, ever).
        public string Offer { get; }
        // Met in a lair of its own through a door in its field arena (A4), from WorldGenerator.LairVersion.
        public bool Lair { get; }
        // With wake Gimmick: its steps in turn (arenas.csv trigger, joined by >).
        public IReadOnlyList<GimmickStep> Steps { get; }
        // The story step that gives its clue (arenas.csv clue): a player on it or past it sees the order its things go
        // in. 0: everyone does.
        public int Clue { get; }
        // What calls it back once it has been felled in the world (arenas.csv call, BE5, World.BossCall): its level
        // band's item (or a higher band's) and any item only it takes (the warden's sigil). Empty: it cannot be called.
        public IReadOnlyList<string> Calls { get; }
        // What its shut door says to one who has not heard the clue yet (arenas.csv locked, EB0), or "" for the common words.
        public string Locked { get; }
    }

    public sealed class ArenaData
    {
        readonly Dictionary<string, ArenaDefinition> _byBoss = new Dictionary<string, ArenaDefinition>();
        readonly List<ArenaKind> _cave = new List<ArenaKind>();
        readonly Dictionary<string, ArenaKind> _place = new Dictionary<string, ArenaKind>();
        readonly List<ArenaForm> _caveForms = new List<ArenaForm>();
        readonly List<ArenaDefinition> _caveRows = new List<ArenaDefinition>();
        readonly Dictionary<string, ArenaDefinition> _placeRows = new Dictionary<string, ArenaDefinition>();
        readonly Dictionary<string, ArenaForm> _placeForms = new Dictionary<string, ArenaForm>();

        internal ArenaData(IEnumerable<ArenaDefinition> arenas, IReadOnlyList<BossDefinition> bosses, IReadOnlyList<string> errors)
        {
            foreach (var arena in arenas) _byBoss[arena.Boss] = arena;
            Errors = errors;
            // Where each boss stands, as WorldHost places them: those with no place in the caves' arenas in sheet
            // order, the rest in the arena beside their place.
            // One behind a gate of its own (place gate:<biome>) has no arena in the field; the second of a pair comes with the first.
            foreach (var boss in bosses.Where(b => !b.IsSecond && !b.HasGate))
            {
                var kind = Find(boss.Id)?.Kind ?? ArenaKind.Plain;
                var form = Find(boss.Id)?.Shape ?? ArenaForm.Round;
                if (boss.Place == null)
                {
                    _cave.Add(kind);
                    _caveForms.Add(form);
                    _caveRows.Add(Find(boss.Id));
                }
                else
                {
                    _place[boss.Place] = kind;
                    _placeForms[boss.Place] = form;
                    _placeRows[boss.Place] = Find(boss.Id);
                }
            }
        }

        public IReadOnlyList<string> Errors { get; }
        public bool Success => Errors.Count == 0;
        public IEnumerable<ArenaDefinition> Arenas => _byBoss.Values;

        // A boss's row, or null for a boss with none (a plain arena, no entrance).
        public ArenaDefinition Find(string boss) => boss != null && _byBoss.TryGetValue(boss, out var arena) ? arena : null;

        // The kind of the nth of the caves' own arenas (GeneratedWorld.Arenas), and of the arena beside a place
        // (GeneratedWorld.PlaceArenas' key).
        public ArenaKind CaveKind(int index) => index >= 0 && index < _cave.Count ? _cave[index] : ArenaKind.Plain;
        public ArenaKind PlaceKind(string place) => place != null && _place.TryGetValue(place, out var kind) ? kind : ArenaKind.Plain;
        // The row of the boss whose arena it is (null without one).
        public ArenaDefinition CaveRow(int index) => index >= 0 && index < _caveRows.Count ? _caveRows[index] : null;
        public ArenaDefinition PlaceRow(string place) => place != null && _placeRows.TryGetValue(place, out var row) ? row : null;
        public ArenaForm CaveForm(int index) => index >= 0 && index < _caveForms.Count ? _caveForms[index] : ArenaForm.Round;
        public ArenaForm PlaceForm(string place) => place != null && _placeForms.TryGetValue(place, out var form) ? form : ArenaForm.Round;
    }

    // Reads Assets/_Project/Data/Bosses/arenas.csv: for each boss, what its arena is made to look like and how it
    // comes in (Docs/Bosses.md 아레나 컨셉과 입장 연출). A boss with no row has a plain arena and wakes at once, as
    // every boss did before the sheet.
    public static class ArenaSheet
    {
        public const string File = "arenas.csv";
        // The longest a boss may take to come in (seconds): nobody should stand waiting longer.
        public const float LongestEntrance = 6;
        // The longest a boss's words may be (letters): one or two lines on a phone held upright.
        public const int LongestWords = 48;

        public const int MostSteps = 3;

        // "plates:3:order>light:4>props:3": a gimmick's steps.
        internal static List<GimmickStep> StepsOf(string text)
        {
            var steps = new List<GimmickStep>();
            foreach (string part in text.Split('>'))
            {
                var bits = part.Trim().Split(':');
                var kind = SheetValues.ParseEnum<GimmickKind>(bits[0].Trim(), "trigger");
                if (kind == GimmickKind.Bait)
                {
                    if (bits.Length != 2 || bits[1].Trim().Length == 0) throw new FormatException("bait 걸음은 bait:<아이템>입니다.");
                    steps.Add(new GimmickStep(kind, 1, item: bits[1].Trim()));
                    continue;
                }
                if (kind == GimmickKind.Dawn)
                {
                    if (bits.Length != 1 || steps.Count > 0) throw new FormatException("dawn 걸음은 개수 없이 맨 앞에만 씁니다.");
                    steps.Add(new GimmickStep(kind, 1));
                    continue;
                }
                if (bits.Length < 2 || bits.Length > 3) throw new FormatException($"걸음 '{part}'는 종류:개수[:order 또는 :walk]입니다.");
                int count = TriggerOf(bits[1].Trim());
                bool ordered = bits.Length == 3;
                bool walk = ordered && bits[2].Trim() == "walk";
                if (walk && kind != GimmickKind.Light) throw new FormatException("걷는 길(:walk)은 light 걸음에만 씁니다.");
                if (ordered && !walk && (bits[2].Trim() != "order" || kind != GimmickKind.Plates && kind != GimmickKind.Light))
                    throw new FormatException("순서(:order)는 plates와 light 걸음에만 씁니다.");
                steps.Add(new GimmickStep(kind, count, ordered, walk: walk));
            }
            if (steps.Count > MostSteps) throw new FormatException($"걸음은 {MostSteps}개까지입니다.");
            return steps;
        }

        static int TriggerOf(string text)
        {
            if (!int.TryParse(text, out int count) || count < 1 || count > 8) throw new FormatException("trigger는 1~8개입니다.");
            return count;
        }

        public static ArenaData Parse(string csv, BossData bosses)
        {
            var errors = new List<string>();
            var arenas = new List<ArenaDefinition>();
            var known = bosses?.Bosses ?? new List<BossDefinition>();
            if (!string.IsNullOrWhiteSpace(csv))
            {
                var table = CsvTable.Read(csv);
                var missing = table.MissingColumns("boss", "arena", "appear", "entrance", "seconds", "again", "title");
                if (missing.Count > 0) errors.Add($"{File}: 열이 없습니다: {string.Join(", ", missing)}");
                else
                {
                    foreach (var row in table.Rows)
                    {
                        try
                        {
                            string boss = row["boss"];
                            if (known.All(b => b.Id != boss)) throw new FormatException($"보스 '{boss}'가 bosses.csv에 없습니다.");
                            if (arenas.Any(a => a.Boss == boss)) throw new FormatException($"보스 '{boss}'의 줄이 이미 있습니다.");
                            float seconds = row["seconds"].Length == 0 ? 0 : SheetValues.ParseDecimal(row["seconds"], "seconds");
                            float again = row["again"].Length == 0 ? 0 : SheetValues.ParseDecimal(row["again"], "again");
                            if (seconds < 0 || seconds > LongestEntrance) throw new FormatException($"seconds는 0~{LongestEntrance}초입니다.");
                            if (again < 0 || again > seconds) throw new FormatException("again은 0초부터 seconds까지입니다.");
                            string say = row["say"], fall = row["fall"];
                            var wake = row["wake"].Length == 0 ? BossWake.Near : SheetValues.ParseEnum<BossWake>(row["wake"], "wake");
                            if (wake == BossWake.Gimmick && row["trigger"].Length == 0) throw new FormatException("wake Gimmick에는 trigger 걸음이 있어야 합니다.");
                            if (say.Length > LongestWords || fall.Length > LongestWords || row["locked"].Length > LongestWords)
                                throw new FormatException($"say, fall, locked는 {LongestWords}자까지입니다.");
                            arenas.Add(new ArenaDefinition(
                                boss,
                                SheetValues.ParseEnum<ArenaKind>(row["arena"], "arena"),
                                SheetValues.ParseEnum<BossAppearance>(row["appear"], "appear"),
                                row["entrance"].Length == 0 ? BossEntrance.Common : SheetValues.ParseEnum<BossEntrance>(row["entrance"], "entrance"),
                                seconds,
                                again,
                                row["title"],
                                say,
                                fall,
                                row["shape"].Length == 0 ? ArenaForm.Round : SheetValues.ParseEnum<ArenaForm>(row["shape"], "shape"),
                                wake,
                                wake == BossWake.Gimmick || row["trigger"].Length == 0 ? 0 : TriggerOf(row["trigger"]),
                                row["offer"],
                                row["lair"] == "yes",
                                wake == BossWake.Gimmick ? StepsOf(row["trigger"]) : null,
                                row["clue"].Length == 0 ? 0 : SheetValues.ParseNumber(row["clue"], "clue"),
                                row["locked"],
                                row["call"].Length == 0 ? null : row["call"].Split('|').Select(c => c.Trim()).Where(c => c.Length > 0).ToList()));
                        }
                        catch (FormatException e)
                        {
                            errors.Add($"{File} {row.Line}행: {e.Message}");
                        }
                    }
                }
            }
            var data = new ArenaData(arenas, known, errors);
            // Each boss carries its own row, so the simulation and the view find it without the sheet.
            foreach (var boss in known) boss.Arena = data.Find(boss.Id);
            if (bosses != null) bosses.Arenas = data;
            return data;
        }
    }
}
