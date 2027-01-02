using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Game.Core
{
    // A character as saved on the player's own device and carried into whichever world they join: worn gear and the
    // bag. Everything is written by sheet id rather than index, so a save still reads after the sheets change;
    // whatever the sheets no longer have is skipped and reported in Warnings. See Docs/Saving.md.
    public sealed partial class CharacterSave
    {
        internal const string Magic = "PTCH";
        // 2: experience (character levels). 3: the guide goals whose rewards it has had. 4: the points taken on the
        // passive tree, by id. 5: friendships (World.Merchant.cs), by person id. 6: life skill experience
        // (World.Life.cs). 7: each friendship's request day and heart gifts had. 8: the skills learned and their ranks
        // (Docs/Classes.md, 스킬 포인트와 단계), by id. 9: how far through each person's story (Docs/Npcs.md, 이야기).
        // 10: the support crystals in each skill (Docs/Classes.md, 스킬 변형), by ids, one pair a crystal (up to three a
        // skill since 2026-11-09, in slot order). 11: the records of the bestiary and the achievements had (Records.cs).
        // 12: the pet that follows it (Pets.cs), by id. 13: each pet's experience (Pets.LevelOf), by pet id. 14: the
        // life skill perks picked (dropped since 2026-12-02; written empty). 15: the names given to pets (Pets.CleanName), by
        // pet id. 16: its classes, by id in the order picked, and its skill order (Player.SkillOrder), so the menu
        // starts it with them (2026-11-09). 17: the main story's step, whether it was taken, and the waypoints open
        // to it by place id (Docs/Story.md, 2026-11-10). 18: the answers given where the story asked, by step index
        // (story.csv choices, 2026-11-10). 19: where each side story stands, by chain id (story.csv chain, 2026-11-11).
        // 20: how it looks (CharacterLook.Packed), the seconds played with it, when it was made and last played (seconds
        // since 1970, from the caller) and the biomes it has stood in (BiomeVisits), last (Docs/TitleRework.md, 2026-11-25).
        // 21: the look's gender in its bit 24 (CharacterLook.Gender, Docs/Gender.md); the same four bytes, so a save of
        // format 20 opens as the man it was drawn as. 22: the class overhaul (Docs/ClassOverhaul.md 5절, Docs/ClassW0.md):
        // nothing new is written, but a save of an older format comes back reshaped (ReshapeForOverhaul). 23: the life
        // classes chosen and each life class's experience, by id (Docs/ClassW0.md W0d; since 2026-12-02 written empty and
        // the experience read into the life skills, Docs/LifeSkills.md). 24: the last boss gate
        // passed, by boss id ("" for none), and the experience sealed at the level cap (World.Gates.cs, Docs/LevelCurve.md
        // XP2), last; a save from before comes back with the gates its level and felled bosses are past. 25: the bag's
        // slots (Inventory.Layout, Docs/UiRework.md 가방 칸): the occupied ones, each its number, kind and the carried item's
        // place or the stack's id, last; a save from before fills the slots in order.
        // 26: the skills on auto and the three kept slot layouts (each its slots and its auto skills), by skill id
        // (Docs/Classes.md 스킬 칸 여덟, 2026-12-03), after the bag's slots; an older save's order of four comes back as the
        // A row, nothing on auto. 27: the endings lived through (Player.EndingsSeen, EB7), last; none for a save from before.
        // 28: what it has found out of how the bosses are woken (Player.Clues, boss_hints.csv), last; a save from before
        // knows it whole for a boss whose step was already given (World.RestoreClues).
        // 29: of those only what was heard and the time in the arena (hint_rules.csv looks at nothing else).
        // 30: what it has asked the people of the story (Player.Asked, asks.csv), by id, last; none for a save from before.
        // 31: where it is in each side quest (Player.Quests, quests.csv), by id, last; none for a save from before.
        // 32: nothing new is written, but a shield is worn in its own slot now (ItemSlot.Shield, 2026-12-29); one held or
        // spare in a save from before goes there, and to the bag when its wearer is no knight (Player.StowShield).
        // 33: a weapon's enchant (Item.Enchant) as a byte after its runes, and the weapons that had an element of their own read
        // as the ones that took their place (OldWeapons, 2027-01-02).
        // 34: the core in a piece of gear (Item.Core) by its id, after the enchant.
        public const int FormatVersion = 34;
        public const int EnchantVersion = 33;
        // The core in a piece of gear, by its id.
        public const int CoreVersion = 34;
        public const int QuestVersion = 31;
        public const int AskedVersion = 30;
        public const int ClueTimeVersion = 29;
        public const int ClueVersion = 28;
        public const int EndingVersion = 27;
        public const int SkillSlotsVersion = 26;
        public const int GateVersion = 24;
        public const int LayoutVersion = 25;
        // The format the class overhaul came in.
        public const int OverhaulVersion = 22;

        // An old life class's experience (format 23, 2026-12-02) added to the life skill it became (Docs/LifeSkills.md,
        // 옛 저장 옮기기); one with no skill of its own is dropped.
        internal static void FoldLifeClass(List<int> life, string id, int amount)
        {
            LifeSkill? skill = id switch
            {
                "alchemist" => LifeSkill.Alchemy,
                "puppeteer" => LifeSkill.Puppetry,
                "engineer" => LifeSkill.Machinery,
                "chef" => LifeSkill.Cooking,
                "blacksmith" => LifeSkill.Smithing,
                "explorer" => LifeSkill.Exploring,
                _ => null,
            };
            if (skill == null || amount <= 0) return;
            while (life.Count <= (int)skill.Value) life.Add(0);
            life[(int)skill.Value] = (int)Math.Min(int.MaxValue, (long)life[(int)skill.Value] + amount);
        }

        CharacterSave(Equipment equipment, Inventory bag, int experience, List<string> warnings, List<string> claimed = null, List<string> passives = null,
            List<(string, int, int, int, int, int)> friendships = null, List<int> life = null, List<(string, int)> skills = null, List<(string, int)> stories = null, List<(string, string)> supports = null,
            List<(string, string, int)> records = null, List<string> achievements = null, string pet = "", List<(string, int)> petExperience = null,
            List<(string, string)> petNames = null, List<string> classes = null, List<int> skillOrder = null,
            int journeyStep = 0, bool journeyTaken = false, List<string> waypoints = null, List<(int, int)> storyChoices = null,
            List<(string, int, bool)> sideStories = null)
        {
            SideStories = sideStories ?? new List<(string, int, bool)>();
            StoryChoices = storyChoices ?? new List<(int, int)>();
            JourneyStep = journeyStep;
            JourneyTaken = journeyTaken;
            Waypoints = waypoints ?? new List<string>();
            Classes = classes ?? new List<string>();
            SkillOrder = skillOrder ?? new List<int>();
            PetNames = petNames ?? new List<(string, string)>();
            Pet = pet ?? "";
            PetExperience = petExperience ?? new List<(string, int)>();
            Records = records ?? new List<(string, string, int)>();
            Achievements = achievements ?? new List<string>();
            Supports = supports ?? new List<(string, string)>();
            Stories = stories ?? new List<(string, int)>();
            SkillRanks = skills ?? new List<(string, int)>();
            LifeExperience = life ?? new List<int>();
            Friendships = friendships ?? new List<(string, int, int, int, int, int)>();
            ClaimedGoals = claimed ?? new List<string>();
            Passives = passives ?? new List<string>();
            Equipment = equipment;
            Bag = bag;
            Experience = experience;
            Warnings = warnings;
        }

        public Equipment Equipment { get; }
        public Inventory Bag { get; }
        // -1 for a save from before levels (Leveling.StartFor decides then).
        public int Experience { get; }
        public IReadOnlyList<string> ClaimedGoals { get; }
        // Ids of the passive tree points it took (World.RestorePassives puts back what still fits).
        public IReadOnlyList<string> Passives { get; }
        // Each person it knows: their id, the friendship points, the days it last talked, gave them a gift and did their
        // request, and the heart gifts it has had from them (a bit per heart).
        public IReadOnlyList<(string Npc, int Points, int TalkedDay, int GiftedDay, int RequestDay, int HeartGifts)> Friendships { get; }
        // Experience in each life skill, in LifeSkill order (empty for a save from before them).
        public IReadOnlyList<int> LifeExperience { get; }
        // The skills it learned and their ranks, by id (World.RestoreSkills puts back what the sheet still has). Each rank
        // carries the fork picked above it (SkillForkPacking; a save from before forks reads as none).
        public IReadOnlyList<(string Id, int Rank)> SkillRanks { get; }
        // The last story step done with each person, by person id.
        public IReadOnlyList<(string Npc, int Step)> Stories { get; }
        // The crystals set in the skills, one pair each: the skill's id and the crystal's (World.RestoreSupports).
        public IReadOnlyList<(string Skill, string Gem)> Supports { get; }
        // The bestiary: what kind of record (RecordKind's name), whose id, how many (World.RestoreRecords).
        public IReadOnlyList<(string Kind, string Id, int Count)> Records { get; }
        // The ids of the achievements had.
        public IReadOnlyList<string> Achievements { get; }
        // The pet's id, or empty.
        public string Pet { get; }
        // Each pet's experience, by pet id.
        public IReadOnlyList<(string Pet, int Experience)> PetExperience { get; }
        // The names the player gave their pets, by pet id.
        public IReadOnlyList<(string Pet, string Name)> PetNames { get; }
        // The classes it plays, by id in the order picked (empty for saves from before format 16), and its skills'
        // order among them.
        public IReadOnlyList<string> Classes { get; }
        public IReadOnlyList<int> SkillOrder { get; }
        // Where it is in the main story (Player.JourneyStep) and the waypoints open to it, by place id.
        public int JourneyStep { get; }
        public bool JourneyTaken { get; }
        public IReadOnlyList<string> Waypoints { get; }
        // The answers given where the story asked (Player.StoryChoices), by step index.
        public IReadOnlyList<(int Step, int Choice)> StoryChoices { get; }
        // The endings lived through, a bit to each (Player.EndingsSeen); none before format 27.
        public int EndingsSeen { get; private set; }
        // What it has found out of each boss's waking (Player.Clues); none before format 28.
        public IReadOnlyList<(string Boss, BossClue Clue)> Clues { get; private set; }
        // What it has asked the people of the story (Player.Asked), by the question's id; none before format 30.
        public IReadOnlyList<string> Asked { get; private set; }
        // Where it is in each side quest begun (Player.Quests), by the quest's id; none before format 31.
        public IReadOnlyList<(string Quest, QuestState State)> Quests { get; private set; }
        // Where each side story stands (Player.SideSteps and SideTaken): its chain id, the step index and whether taken.
        public IReadOnlyList<(string Chain, int Step, bool Taken)> SideStories { get; }
        // How it looks; CharacterLook.Default for a save from before format 20.
        public CharacterLook Look { get; private set; } = CharacterLook.Default;
        // Seconds played with it, as its player's client counted them; 0 before format 20.
        public double PlayedSeconds { get; private set; }
        // When it was made and when last played, in seconds since 1970 as the caller counted them; 0 for unknown.
        public long CreatedAt { get; private set; }
        public long LastPlayedAt { get; private set; }
        // The biomes it has stood in (BiomeVisits); none known before format 20.
        public int Visited { get; private set; }
        // The format it was written in.
        public int Version { get; private set; }
        // The last boss gate passed, by boss id, and the experience sealed (none before format 24).
        public string GatePassed { get; private set; } = "";
        public int SealedExperience { get; private set; }
        // The skills on auto and the kept slot layouts, by skill id (none before format 25).
        public IReadOnlyList<string> AutoSkills { get; private set; } = Array.Empty<string>();
        public IReadOnlyList<(IReadOnlyList<string> Slots, IReadOnlyList<string> Auto)> SkillSets { get; private set; } =
            Array.Empty<(IReadOnlyList<string>, IReadOnlyList<string>)>();

        static void WriteIds(BinaryWriter w, IReadOnlyList<string> ids)
        {
            w.Write((byte)Math.Min(ids.Count, byte.MaxValue));
            foreach (string id in ids.Take(byte.MaxValue)) w.Write(id ?? "");
        }

        static List<string> ReadIds(BinaryReader r)
        {
            var ids = new List<string>();
            for (int count = r.ReadByte(); count > 0; count--) ids.Add(NowCalled(r.ReadString()));
            return ids;
        }

        // The archer's skills another took the place of (Docs/ClassW3/README.md, 0.198.0): what was learned, its crystals and
        // its slot go to the new one. The fork picked does not, as the new one's are others.
        static readonly Dictionary<string, string> Replaced = new Dictionary<string, string> { ["trap"] = "chase_arrows", ["sniper_stance"] = "running_shot" };

        static string NowCalled(string skill) => Replaced.TryGetValue(skill, out string now) ? now : skill;

        static (string, int) NowRanked(string skill, int packed) =>
            Replaced.TryGetValue(skill, out string now) ? (now, SkillForkPacking.Pack(SkillForkPacking.RankOf(packed), 0)) : (skill, packed);

        public IReadOnlyList<string> Warnings { get; }

        public static byte[] Write(Equipment equipment, Inventory bag, int experience = 0, IEnumerable<string> claimedGoals = null,
            IEnumerable<string> passives = null, IEnumerable<(string Npc, int Points, int TalkedDay, int GiftedDay, int RequestDay, int HeartGifts)> friendships = null,
            IEnumerable<int> life = null, IEnumerable<(string Id, int Rank)> skillRanks = null, IEnumerable<(string Npc, int Step)> stories = null,
            IEnumerable<(string Skill, string Gem)> supports = null, IEnumerable<(string Kind, string Id, int Count)> records = null,
            IEnumerable<string> achievements = null, string pet = null, IEnumerable<(string Pet, int Experience)> petExperience = null,
            IEnumerable<(string Pet, string Name)> petNames = null, IEnumerable<string> classes = null,
            IEnumerable<int> skillOrder = null, int journeyStep = 0, bool journeyTaken = false, IEnumerable<string> waypoints = null,
            IEnumerable<(int Step, int Choice)> storyChoices = null, IEnumerable<(string Chain, int Step, bool Taken)> sideStories = null,
            CharacterLook? look = null, double playedSeconds = 0, long createdAt = 0, long lastPlayedAt = 0, int visited = 0,
            string gatePassed = null, int sealedExperience = 0, IEnumerable<string> autoSkills = null,
            IReadOnlyList<(IReadOnlyList<string> Slots, IReadOnlyList<string> Auto)> skillSets = null, int endingsSeen = 0,
            IReadOnlyList<(string Boss, BossClue Clue)> clues = null, IEnumerable<string> asked = null,
            IReadOnlyList<(string Quest, QuestState State)> quests = null)
        {
            using var stream = new MemoryStream();
            using (var w = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
            {
                w.Write(Encoding.ASCII.GetBytes(Magic));
                w.Write(FormatVersion);
                var worn = equipment.Items.ToList();
                w.Write((byte)worn.Count);
                foreach (var item in worn) SavedItems.Write(w, item);
                w.Write((ushort)bag.Items.Count);
                foreach (var item in bag.Items) SavedItems.Write(w, item);
                SavedItems.WriteCounts(w, bag.Runes.Select(p => (p.Key.Id, p.Value)));
                SavedItems.WriteCounts(w, bag.Consumables.Select(p => (p.Key.Id, p.Value)));
                SavedItems.WriteCounts(w, bag.Materials.Select(p => (p.Key.Id, p.Value)));
                w.Write(experience);
                var claimed = (claimedGoals ?? Enumerable.Empty<string>()).ToList();
                w.Write((ushort)claimed.Count);
                foreach (string goal in claimed) w.Write(goal);
                var taken = (passives ?? Enumerable.Empty<string>()).ToList();
                w.Write((ushort)taken.Count);
                foreach (string point in taken) w.Write(point);
                var known = (friendships ?? Enumerable.Empty<(string, int, int, int, int, int)>()).ToList();
                w.Write((ushort)known.Count);
                foreach (var (npc, points, talked, gifted, request, heartGifts) in known)
                {
                    w.Write(npc);
                    w.Write(points);
                    w.Write(talked);
                    w.Write(gifted);
                    w.Write(request);
                    w.Write(heartGifts);
                }
                var skills = (life ?? Enumerable.Empty<int>()).ToList();
                w.Write((byte)skills.Count);
                foreach (int points in skills) w.Write(points);
                var ranks = (skillRanks ?? Enumerable.Empty<(string, int)>()).ToList();
                w.Write((ushort)ranks.Count);
                foreach (var (id, rank) in ranks)
                {
                    w.Write(id);
                    w.Write((byte)rank);
                }
                var told = (stories ?? Enumerable.Empty<(string, int)>()).ToList();
                w.Write((ushort)told.Count);
                foreach (var (npc, step) in told)
                {
                    w.Write(npc);
                    w.Write((byte)step);
                }
                var set = (supports ?? Enumerable.Empty<(string, string)>()).ToList();
                w.Write((ushort)set.Count);
                foreach (var (skill, gem) in set)
                {
                    w.Write(skill);
                    w.Write(gem);
                }
                var seen = (records ?? Enumerable.Empty<(string, string, int)>()).ToList();
                w.Write((ushort)seen.Count);
                foreach (var (kind, id, count) in seen)
                {
                    w.Write(kind);
                    w.Write(id);
                    w.Write(count);
                }
                var had = (achievements ?? Enumerable.Empty<string>()).ToList();
                w.Write((ushort)had.Count);
                foreach (string id in had) w.Write(id);
                w.Write(pet ?? "");
                var grown = (petExperience ?? Enumerable.Empty<(string, int)>()).Where(p => p.Item2 > 0).ToList();
                w.Write((byte)grown.Count);
                foreach (var (id, amount) in grown)
                {
                    w.Write(id);
                    w.Write(amount);
                }
                // The life skill perks of format 14, gone since 2026-12-02 (Docs/LifeSkills.md): none.
                w.Write((byte)0);
                var names = (petNames ?? Enumerable.Empty<(string, string)>()).Where(p => !string.IsNullOrEmpty(p.Item2)).ToList();
                w.Write((byte)names.Count);
                foreach (var (id, name) in names)
                {
                    w.Write(id);
                    w.Write(name);
                }
                var kit = (classes ?? Enumerable.Empty<string>()).ToList();
                w.Write((byte)kit.Count);
                foreach (string id in kit) w.Write(id);
                var order = (skillOrder ?? Enumerable.Empty<int>()).ToList();
                w.Write((byte)order.Count);
                foreach (int index in order) w.Write((byte)index);
                w.Write((ushort)journeyStep);
                w.Write(journeyTaken);
                var open = (waypoints ?? Enumerable.Empty<string>()).ToList();
                w.Write((byte)open.Count);
                foreach (string id in open) w.Write(id);
                var answers = (storyChoices ?? Enumerable.Empty<(int, int)>()).ToList();
                w.Write((ushort)answers.Count);
                foreach (var (at, choice) in answers)
                {
                    w.Write((ushort)at);
                    w.Write((byte)choice);
                }
                var sides = (sideStories ?? Enumerable.Empty<(string, int, bool)>()).ToList();
                w.Write((byte)sides.Count);
                foreach (var (chain, at, begun) in sides)
                {
                    w.Write(chain);
                    w.Write((ushort)at);
                    w.Write(begun);
                }
                w.Write((look ?? CharacterLook.Default).Packed);
                w.Write(Math.Max(0, playedSeconds));
                w.Write(createdAt);
                w.Write(lastPlayedAt);
                w.Write((ushort)visited);
                // The life classes of format 23 and their experience, gone since 2026-12-02 (folded into the life skills,
                // Docs/LifeSkills.md): none.
                w.Write((byte)0);
                w.Write((byte)0);
                w.Write(gatePassed ?? "");
                w.Write(Math.Max(0, sealedExperience));
                WriteLayout(w, bag);
                WriteIds(w, (autoSkills ?? Enumerable.Empty<string>()).ToList());
                var sets = skillSets ?? Array.Empty<(IReadOnlyList<string>, IReadOnlyList<string>)>();
                w.Write((byte)Math.Min(sets.Count, ClassRules.SkillSets));
                foreach (var (slots, auto) in sets.Take(ClassRules.SkillSets))
                {
                    WriteIds(w, slots ?? Array.Empty<string>());
                    WriteIds(w, auto ?? Array.Empty<string>());
                }
                w.Write((byte)endingsSeen);
                BossClue.Write(w, clues ?? Array.Empty<(string, BossClue)>());
                var questions = (asked ?? Enumerable.Empty<string>()).Take(ushort.MaxValue).ToList();
                w.Write((ushort)questions.Count);
                foreach (string id in questions) w.Write(id);
                QuestState.Write(w, quests ?? Array.Empty<(string, QuestState)>());
            }
            return stream.ToArray();
        }

        enum SlotKind : byte { Item = 1, Rune = 2, Consumable = 3, Material = 4 }

        static void WriteLayout(BinaryWriter w, Inventory bag)
        {
            var layout = bag.Layout;
            var filled = Enumerable.Range(0, layout.Count).Where(slot => layout[slot] != null).ToList();
            w.Write((ushort)filled.Count);
            foreach (int slot in filled)
            {
                w.Write((ushort)slot);
                switch (layout[slot])
                {
                    case Item item:
                        w.Write((byte)SlotKind.Item);
                        int index = 0;
                        while (index < bag.Items.Count && !ReferenceEquals(bag.Items[index], item)) index++;
                        w.Write((ushort)index);
                        break;
                    case RuneDefinition rune:
                        w.Write((byte)SlotKind.Rune);
                        w.Write(rune.Id);
                        break;
                    case ConsumableDefinition consumable:
                        w.Write((byte)SlotKind.Consumable);
                        w.Write(consumable.Id);
                        break;
                    case MaterialDefinition material:
                        w.Write((byte)SlotKind.Material);
                        w.Write(material.Id);
                        break;
                }
            }
        }

        // Things gone from the sheets, or a slot past what the grid can grow to, are skipped: the bag puts what the
        // layout leaves out in the first empty slots (Inventory.Arrange).
        static void ReadLayout(BinaryReader r, Inventory bag, List<Item> carried, LootData loot)
        {
            var layout = new List<object>();
            for (int count = r.ReadUInt16(); count > 0; count--)
            {
                int slot = r.ReadUInt16();
                var kind = (SlotKind)r.ReadByte();
                object thing;
                switch (kind)
                {
                    case SlotKind.Item:
                        int index = r.ReadUInt16();
                        thing = index < carried.Count ? carried[index] : null;
                        break;
                    case SlotKind.Rune:
                        string rune = r.ReadString();
                        thing = loot?.Runes.FirstOrDefault(x => x.Id == rune);
                        break;
                    case SlotKind.Consumable:
                        string consumable = r.ReadString();
                        thing = loot?.Consumables.FirstOrDefault(x => x.Id == consumable);
                        break;
                    case SlotKind.Material:
                        string material = r.ReadString();
                        thing = loot?.Materials.FirstOrDefault(x => x.Id == material);
                        break;
                    default:
                        throw new InvalidDataException($"No bag slot kind {(int)kind}.");
                }
                if (thing == null || slot > 4 * Inventory.Slots) continue;
                while (layout.Count <= slot) layout.Add(null);
                layout[slot] = thing;
            }
            bag.Arrange(layout);
        }

        // Throws InvalidDataException when the data is not a character save this game can read.
        public static CharacterSave Read(byte[] data, LootData loot) => Parse(data, loot ?? throw new ArgumentNullException(nameof(loot)));

        // What the character list shows (Docs/TitleRework.md 4-2), read without the sheets: nothing is built and items are
        // only stepped over. Throws InvalidDataException as Read does.
        public static CharacterSummary ReadSummary(byte[] data, string name = "")
        {
            var save = Parse(data, null);
            // The monsters met: the kinds it has felled, the most felled first (the bestiary's records).
            var felled = save.Records.Where(r => r.Kind == nameof(RecordKind.Kill) && r.Count > 0).OrderByDescending(r => r.Count).ThenBy(r => r.Id, StringComparer.Ordinal)
                .Select(r => r.Id).Distinct().Take(CharacterSummary.MaxMonsters).ToList();
            var bosses = save.Records.Where(r => r.Kind == nameof(RecordKind.Boss) && r.Count > 0).Select(r => r.Id).Distinct().ToList();
            return new CharacterSummary(name ?? "", save.Version, save.Look, Math.Max(0, save.Experience), save.Classes, save.PlayedSeconds, save.CreatedAt,
                save.LastPlayedAt, save.Visited, felled, bosses, save.JourneyStep);
        }

        // Without the sheets (loot null) items, runes and stacks are stepped over and the bag comes back empty.
        static CharacterSave Parse(byte[] data, LootData loot)
        {
            var warnings = new List<string>();
            try
            {
                using var r = new BinaryReader(new MemoryStream(data ?? Array.Empty<byte>()), Encoding.UTF8);
                int version = SavedItems.ReadHeader(r, Magic, FormatVersion, "캐릭터");

                var equipment = new Equipment();
                var bag = new Inventory();
                int worn = r.ReadByte();
                for (int i = 0; i < worn; i++)
                {
                    var item = loot == null ? SavedItems.Skip(r, version >= EnchantVersion, version >= CoreVersion) : SavedItems.Read(r, loot, warnings, version >= EnchantVersion, version >= CoreVersion);
                    if (item == null) continue;
                    if (equipment[item.Base.Slot] == null) equipment.Equip(item);
                    // A second weapon is the spare (Docs/Weapons.md); a save from before had one at most.
                    else if (item.Base.Slot == ItemSlot.Weapon && equipment.Spare == null) equipment.EquipSpare(item);
                    else bag.Restore(item);
                }
                int carried = r.ReadUInt16();
                // As written, with a null for one that could not be read, so the layout's places still match.
                var carriedItems = new List<Item>();
                for (int i = 0; i < carried; i++)
                {
                    var item = loot == null ? SavedItems.Skip(r, version >= EnchantVersion, version >= CoreVersion) : SavedItems.Read(r, loot, warnings, version >= EnchantVersion, version >= CoreVersion);
                    bag.Restore(item);
                    carriedItems.Add(item);
                }
                foreach (var (id, count) in SavedItems.ReadCounts(r))
                {
                    if (loot == null) continue;
                    var rune = loot.Runes.FirstOrDefault(x => x.Id == id);
                    if (rune != null) bag.AddRune(rune, count);
                    else warnings.Add($"없어진 룬 '{id}' {count}개를 건너뛰었습니다.");
                }
                foreach (var (id, count) in SavedItems.ReadCounts(r))
                {
                    if (loot == null) continue;
                    var consumable = loot.Consumables.FirstOrDefault(x => x.Id == id);
                    if (consumable != null) bag.AddConsumable(consumable, count);
                    else warnings.Add($"없어진 소모품 '{id}' {count}개를 건너뛰었습니다.");
                }
                foreach (var (id, count) in SavedItems.ReadCounts(r))
                {
                    if (loot == null) continue;
                    var material = loot.Materials.FirstOrDefault(x => x.Id == id);
                    if (material != null) bag.AddMaterial(material, count);
                    else warnings.Add($"없어진 재료 '{id}' {count}개를 건너뛰었습니다.");
                }
                int experience = version >= 2 ? Math.Max(0, r.ReadInt32()) : -1;
                var claimed = new List<string>();
                for (int count = version >= 3 ? r.ReadUInt16() : 0; count > 0; count--) claimed.Add(r.ReadString());
                var passives = new List<string>();
                for (int count = version >= 4 ? r.ReadUInt16() : 0; count > 0; count--) passives.Add(r.ReadString());
                var friendships = new List<(string, int, int, int, int, int)>();
                for (int count = version >= 5 ? r.ReadUInt16() : 0; count > 0; count--)
                {
                    string npc = r.ReadString();
                    int points = r.ReadInt32(), talked = r.ReadInt32(), gifted = r.ReadInt32();
                    int request = version >= 7 ? r.ReadInt32() : 0;
                    int heartGifts = version >= 7 ? r.ReadInt32() : 0;
                    friendships.Add((npc, points, talked, gifted, request, heartGifts));
                }
                var life = new List<int>();
                for (int count = version >= 6 ? r.ReadByte() : 0; count > 0; count--) life.Add(r.ReadInt32());
                var ranks = new List<(string, int)>();
                for (int count = version >= 8 ? r.ReadUInt16() : 0; count > 0; count--) ranks.Add(NowRanked(r.ReadString(), r.ReadByte()));
                var stories = new List<(string, int)>();
                for (int count = version >= 9 ? r.ReadUInt16() : 0; count > 0; count--) stories.Add((r.ReadString(), r.ReadByte()));
                var supports = new List<(string, string)>();
                for (int count = version >= 10 ? r.ReadUInt16() : 0; count > 0; count--) supports.Add((NowCalled(r.ReadString()), r.ReadString()));
                var records = new List<(string, string, int)>();
                for (int count = version >= 11 ? r.ReadUInt16() : 0; count > 0; count--) 
                {
                    string kind = r.ReadString(), id = r.ReadString();
                    records.Add((kind, kind == nameof(RecordKind.Gear) ? OldWeapons.NowCalled(id) : id, r.ReadInt32()));
                }
                var achievements = new List<string>();
                for (int count = version >= 11 ? r.ReadUInt16() : 0; count > 0; count--) achievements.Add(r.ReadString());
                string pet = version >= 12 ? r.ReadString() : "";
                var grown = new List<(string, int)>();
                for (int count = version >= 13 ? r.ReadByte() : 0; count > 0; count--) grown.Add((r.ReadString(), r.ReadInt32()));
                // The life skill perks once picked (format 14) are dropped: the same come back as passives (Docs/LifeSkills.md).
                for (int count = version >= 14 ? r.ReadByte() : 0; count > 0; count--) r.ReadByte();
                var names = new List<(string, string)>();
                for (int count = version >= 15 ? r.ReadByte() : 0; count > 0; count--) names.Add((r.ReadString(), Pets.CleanName(r.ReadString())));
                var kit = new List<string>();
                for (int count = version >= 16 ? r.ReadByte() : 0; count > 0; count--) kit.Add(r.ReadString());
                var order = new List<int>();
                for (int count = version >= 16 ? r.ReadByte() : 0; count > 0; count--) order.Add(r.ReadByte());
                int journeyStep = version >= 17 ? r.ReadUInt16() : 0;
                bool journeyTaken = version >= 17 && r.ReadBoolean();
                var waypoints = new List<string>();
                for (int count = version >= 17 ? r.ReadByte() : 0; count > 0; count--) waypoints.Add(r.ReadString());
                var answers = new List<(int, int)>();
                for (int count = version >= 18 ? r.ReadUInt16() : 0; count > 0; count--) answers.Add((r.ReadUInt16(), r.ReadByte()));
                var sides = new List<(string, int, bool)>();
                for (int count = version >= 19 ? r.ReadByte() : 0; count > 0; count--) sides.Add((r.ReadString(), r.ReadUInt16(), r.ReadBoolean()));
                var look = version >= 20 ? CharacterLook.Unpack(r.ReadUInt32()) : CharacterLook.Default;
                double played = version >= 20 ? r.ReadDouble() : 0;
                long created = version >= 20 ? r.ReadInt64() : 0;
                long lastPlayed = version >= 20 ? r.ReadInt64() : 0;
                int visited = version >= 20 ? r.ReadUInt16() : 0;
                // The life classes once chosen (format 23) mean nothing now; their experience goes to the life skills.
                for (int count = version >= 23 ? r.ReadByte() : 0; count > 0; count--) r.ReadString();
                for (int count = version >= 23 ? r.ReadByte() : 0; count > 0; count--) FoldLifeClass(life, r.ReadString(), r.ReadInt32());
                string gatePassed = version >= GateVersion ? r.ReadString() : "";
                int sealedExperience = version >= GateVersion ? Math.Max(0, r.ReadInt32()) : 0;
                if (version >= LayoutVersion) ReadLayout(r, bag, carriedItems, loot);
                else bag.Arrange(null);
                var autoSkills = version >= SkillSlotsVersion ? ReadIds(r) : new List<string>();
                var skillSets = new List<(IReadOnlyList<string>, IReadOnlyList<string>)>();
                for (int count = version >= SkillSlotsVersion ? r.ReadByte() : 0; count > 0; count--) skillSets.Add((ReadIds(r), ReadIds(r)));
                int endingsSeen = version >= EndingVersion ? r.ReadByte() : 0;
                var clues = version >= ClueVersion ? BossClue.Read(r, counted: version < ClueTimeVersion) : new List<(string, BossClue)>();
                var asked = new List<string>();
                for (int count = version >= AskedVersion ? r.ReadUInt16() : 0; count > 0; count--) asked.Add(r.ReadString());
                var quests = version >= QuestVersion ? QuestState.Read(r) : new List<(string, QuestState)>();
                bool reshaped = version < OverhaulVersion && ReshapeForOverhaul(kit, ranks, order, passives, warnings);
                return new CharacterSave(equipment, bag, experience, warnings, claimed, passives, friendships, life, ranks, stories, supports, records, achievements, pet,
                    grown, names, kit, order, journeyStep, journeyTaken, waypoints, answers, sides)
                {
                    Look = look,
                    PlayedSeconds = double.IsNaN(played) || double.IsInfinity(played) ? 0 : Math.Max(0, played),
                    CreatedAt = created,
                    LastPlayedAt = lastPlayed,
                    Visited = visited,
                    Version = version,
                    Reshaped = reshaped,
                    GatePassed = gatePassed,
                    SealedExperience = sealedExperience,
                    AutoSkills = autoSkills,
                    SkillSets = skillSets,
                    EndingsSeen = endingsSeen,
                    Clues = clues,
                    Asked = asked,
                    Quests = quests,
                };
            }
            catch (Exception e) when (e is EndOfStreamException || e is IOException || e is ArgumentException)
            {
                throw new InvalidDataException("캐릭터 저장 데이터가 깨졌습니다.", e);
            }
        }
    }

    public sealed partial class CharacterSave
    {
        // Whether the save came from before the class overhaul and was reshaped as it was read.
        public bool Reshaped { get; private set; }

        // A character from before the class overhaul (Docs/ClassOverhaul.md 5절): at most two classes, the first two it
        // picked (the third is left; the sheet's old column turns each into its new class when the host takes it);
        // every skill point back (the classes' first skills are known again for nothing, and the crystals in the
        // others go back to the bag when the host puts the supports back); the passive tree taken back once for
        // free, as the tree changed too; and the slot order dropped, as its numbers meant the old lists.
        internal static bool ReshapeForOverhaul(List<string> classes, List<(string, int)> ranks, List<int> order, List<string> passives, List<string> warnings)
        {
            bool any = classes.Count > 0 || ranks.Count > 0 || passives.Count > 0;
            if (classes.Count > ClassRules.DefaultMaxClasses)
            {
                warnings.Add($"클래스는 이제 {ClassRules.DefaultMaxClasses}개까지라 {ClassRules.DefaultMaxClasses + 1}번째 클래스를 뺐습니다.");
                classes.RemoveRange(ClassRules.DefaultMaxClasses, classes.Count - ClassRules.DefaultMaxClasses);
            }
            ranks.Clear();
            order.Clear();
            passives.Clear();
            if (any) warnings.Add("클래스가 바뀌었습니다. 스킬 포인트와 특성 포인트를 모두 돌려받았으니 [스킬] 창에서 다시 배웁니다.");
            return any;
        }
    }

    // Items and stacks in save files, by id.
    static class SavedItems
    {
        // Returns the format version the save was written in.
        public static int ReadHeader(BinaryReader r, string magic, int version, string what)
        {
            if (Encoding.ASCII.GetString(r.ReadBytes(magic.Length)) != magic) throw new InvalidDataException($"{what} 저장 데이터가 아닙니다.");
            int saved = r.ReadInt32();
            if (saved > version) throw new InvalidDataException($"더 새 게임에서 만든 {what} 저장 데이터입니다(형식 {saved}).");
            return saved;
        }

        // Reads past an item without the sheets to build it.
        public static Item Skip(BinaryReader r, bool enchanted, bool cored)
        {
            r.ReadString();
            r.ReadInt16();
            r.ReadByte();
            for (int count = r.ReadByte(); count > 0; count--) r.ReadInt32();
            for (int count = r.ReadByte(); count > 0; count--)
            {
                r.ReadString();
                r.ReadByte();
                r.ReadInt32();
            }
            for (int count = r.ReadByte(); count > 0; count--) r.ReadString();
            if (enchanted) r.ReadByte();
            if (cored) r.ReadString();
            return null;
        }

        public static void Write(BinaryWriter w, Item item)
        {
            w.Write(item.Base.Id);
            w.Write((short)item.Level);
            // The anvil's upgrade in the top half of the rarity byte; saves from before it read as +0.
            w.Write((byte)((int)item.Rarity | item.Upgrade << 4));
            w.Write((byte)item.Implicits.Count);
            foreach (var modifier in item.Implicits) w.Write(modifier.Value);
            w.Write((byte)item.Affixes.Count);
            foreach (var affix in item.Affixes)
            {
                w.Write(affix.Affix.Id);
                w.Write((byte)affix.Tier.Number);
                w.Write(affix.Modifier.Value);
            }
            w.Write((byte)item.Sockets.Count);
            foreach (var rune in item.Sockets) w.Write(rune?.Id ?? "");
            w.Write((byte)World.ElementBits(item.Enchant));
            w.Write(item.Core?.Id ?? "");
        }

        // Null, with a warning, when the item's base is gone.
        public static Item Read(BinaryReader r, LootData loot, List<string> warnings, bool enchanted, bool cored)
        {
            string baseId = r.ReadString();
            int level = r.ReadInt16();
            int rarityByte = r.ReadByte();
            var rarity = (Rarity)(rarityByte & 0x0F);
            var implicitValues = new List<int>();
            for (int count = r.ReadByte(); count > 0; count--) implicitValues.Add(r.ReadInt32());
            var affixes = new List<(string Id, int Tier, int Value)>();
            for (int count = r.ReadByte(); count > 0; count--) affixes.Add((r.ReadString(), r.ReadByte(), r.ReadInt32()));
            var runes = new List<string>();
            for (int count = r.ReadByte(); count > 0; count--) runes.Add(r.ReadString());
            var enchant = enchanted ? World.ElementsFromBits(r.ReadByte()) : OldWeapons.ElementOf(baseId);
            string coreId = cored ? r.ReadString() : "";

            var itemBase = loot.Bases.FirstOrDefault(b => b.Id == OldWeapons.NowCalled(baseId));
            if (itemBase == null)
            {
                warnings.Add($"없어진 아이템 '{baseId}'를 건너뛰었습니다.");
                return null;
            }
            if (itemBase.Id != baseId) implicitValues = OldWeapons.Implicits(baseId, implicitValues, itemBase);
            // Implicits by position: a base that gained one gets its lowest roll for it.
            // A shield of before 2026-12-29 was a weapon with its damage first; what it guards came after it.
            if (itemBase.Slot == ItemSlot.Shield && implicitValues.Count > itemBase.Implicits.Count)
                implicitValues.RemoveRange(0, implicitValues.Count - itemBase.Implicits.Count);
            var implicits = itemBase.Implicits
                .Select((range, i) => new Modifier(range.Stat, range.Kind, i < implicitValues.Count ? implicitValues[i] : range.Min, range.Tags))
                .ToList();
            var rolled = new List<ItemAffix>();
            foreach (var (id, tierNumber, value) in affixes)
            {
                var affix = loot.Affixes.FirstOrDefault(a => a.Id == id);
                if (affix == null || affix.Tiers.Count == 0)
                {
                    warnings.Add($"{itemBase.Name}의 없어진 접사 '{id}'를 건너뛰었습니다.");
                    continue;
                }
                var tier = affix.Tiers[Math.Clamp(tierNumber, 1, affix.Tiers.Count) - 1];
                rolled.Add(new ItemAffix(tier, new Modifier(tier.Modifier.Stat, tier.Modifier.Kind, value, tier.Modifier.Tags)));
            }
            var item = new Item(itemBase, level, rarity, implicits, rolled, Math.Min(runes.Count, itemBase.MaxSockets))
            {
                Upgrade = Math.Min(Item.MaxUpgrade, rarityByte >> 4),
                Enchant = itemBase.Slot == ItemSlot.Weapon && !itemBase.IsPickaxe ? enchant : SkillTag.None,
                Core = coreId.Length == 0 ? null : loot.CoreOf(coreId),
            };
            if (coreId.Length > 0 && item.Core == null) warnings.Add($"{itemBase.Name}에 넣은 없어진 핵심 '{coreId}'를 건너뛰었습니다.");
            for (int socket = 0; socket < item.Sockets.Count; socket++)
            {
                if (runes[socket].Length == 0) continue;
                var rune = loot.Runes.FirstOrDefault(x => x.Id == runes[socket]);
                if (rune != null) item.TryInsertRune(socket, rune, loot.Runewords);
                else warnings.Add($"{itemBase.Name}에 끼워 둔 없어진 룬 '{runes[socket]}'를 건너뛰었습니다.");
            }
            return item;
        }

        public static void WriteCounts(BinaryWriter w, IEnumerable<(string Id, int Count)> stacks)
        {
            var list = stacks.ToList();
            w.Write((ushort)list.Count);
            foreach (var (id, count) in list)
            {
                w.Write(id);
                w.Write(count);
            }
        }

        public static List<(string Id, int Count)> ReadCounts(BinaryReader r)
        {
            var list = new List<(string, int)>();
            for (int count = r.ReadUInt16(); count > 0; count--)
            {
                string id = r.ReadString();
                int amount = r.ReadInt32();
                if (amount > 0) list.Add((id, amount));
            }
            return list;
        }
    }
}
