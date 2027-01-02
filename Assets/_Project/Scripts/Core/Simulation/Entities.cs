using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    public sealed class Player
    {
        int[] _cooldowns;
        int[] _buffTicks;

        // How the player's character looks (CharacterLook.Packed), as their client said on joining; only drawn, never a rule.
        public uint Look { get; set; } = CharacterLook.Default.Packed;

        internal Player(int id, string name, Vec2 position, Equipment equipment, IReadOnlyList<ClassDefinition> classes, Inventory bag = null)
        {
            Id = id;
            Name = name;
            Position = position;
            StoryChoices = new StoryAnswers(Quests);
            Equipment = equipment;
            Inventory = bag ?? new Inventory();
            Classes = classes;
            LearnBasics(classes);
            Skills = ClassRules.SkillsFor(classes, Knows);
            var natural = ClassRules.AllSkillsFor(classes);
            SkillOrder = Skills.Select(s => natural.IndexOf(s)).ToList();
            _cooldowns = new int[Skills.Count];
            _buffTicks = new int[Skills.Count];
            Stats = PlayerStats.From(equipment, classes);
            Health = Stats.MaxHealth;
            Mana = Stats.MaxMana;
        }

        public int Id { get; }
        public string Name { get; }
        public Vec2 Position { get; internal set; }
        public Vec2 Facing { get; internal set; } = new Vec2(0, -1);
        public float Health { get; internal set; }
        public bool IsDead => Health <= 0;
        // What is left for skills (SkillDefinition.Mana), up to Stats.MaxMana.
        public float Mana { get; internal set; }
        public Equipment Equipment { get; }
        public Inventory Inventory { get; }
        // Goes up whenever the bag or the equipment changes, so the host knows when to send them again.
        public int InventoryVersion { get; internal set; }
        public PlayerStats Stats { get; private set; }
        // The guide goals whose rewards the character has had (World.ClaimGoal), by goal id. Kept in its save.
        public HashSet<string> ClaimedGoals { get; } = new HashSet<string>();
        // The line in the water, or null when not fishing (World.Fish).
        public FishingLine Fishing { get; internal set; }
        // Experience gathered over the character's life; the level follows from it (Leveling).
        public int Experience { get; internal set; }
        // Boss gates (World.Gates.cs, Docs/LevelCurve.md XP2): the last gate passed (LevelGates.All index, -1 none) and
        // the experience earned at the cap, held until the next gate is passed.
        public int GatePassed { get; internal set; } = -1;
        public int SealedExperience { get; internal set; }
        public int Level => Leveling.LevelFor(Experience);
        // The points taken on the passive tree (World.Passives.cs), not counting the start.
        public List<PassiveNode> Passives { get; } = new List<PassiveNode>();
        // Experience in each life skill (LifeSkill order), and a count that goes up when any changes.
        public int[] LifeExperience { get; } = new int[LifeSkills.Count];
        // How much faster the exploring skill makes the player walk, percent (World.RefreshLifeBonuses).
        public float LifeSpeedPercent { get; internal set; }
        // What the player is making by hand that takes time (World.StartCrafting), or null.
        public CraftJob Crafting { get; internal set; }
        public int LifeVersion { get; internal set; }

        // The bestiary (Records.cs): how many of each kind of thing felled or held, the achievements had, and a
        // counter that moves whenever either changes. RecordedInventory is the inventory version last looked through.
        public Dictionary<(RecordKind Kind, string Id), int> Records { get; } = new Dictionary<(RecordKind, string), int>();
        public HashSet<string> Achievements { get; } = new HashSet<string>();

        // The pet following the player (Pets.cs), or null.
        public PetDefinition Pet { get; internal set; }

        // Each pet's experience, by pet id, kept when it goes back in its egg (Pets.LevelOf).
        public Dictionary<string, int> PetExperience { get; } = new Dictionary<string, int>();

        public int PetLevel => Pet == null ? 0 : Pets.LevelOf(PetExperience.TryGetValue(Pet.Id, out int had) ? had : 0);
        public int RecordsVersion { get; internal set; }
        internal int RecordedInventory { get; set; } = -1;
        // How well they know each person, by id (World.Merchant.cs).
        public Dictionary<string, Friendship> Friendships { get; } = new Dictionary<string, Friendship>();
        // One point for every level past the first.
        public int PassivePoints => Math.Max(0, Level - 1 - Passives.Count);
        // Goes up whenever the host puts the player somewhere the owning client did not: a refused move or a
        // respawn. The client snaps to the host's position when it sees a new value.
        public int Corrections { get; internal set; }
        public bool Attacking { get; internal set; }
        public IReadOnlyList<ClassDefinition> Classes { get; private set; }
        // One per skill slot, in slot order.
        public IReadOnlyList<SkillDefinition> Skills { get; private set; }
        // Which of the classes' skills (ClassRules.SkillsFor) is in each slot.
        public IReadOnlyList<int> SkillOrder { get; private set; }

        // Skill ranks bought with skill points (Docs/Classes.md, 스킬 포인트와 단계): 1 to SkillRules.MaxRank for a
        // known skill. They stay with the character when its classes change.
        public Dictionary<SkillDefinition, int> SkillRanks { get; } = new Dictionary<SkillDefinition, int>();

        // The fork picked for a skill at rank 5 (1 ㄱ, 2 ㄴ; Docs/ClassW1/README.md 갈림길): kept until a skill reset.
        public Dictionary<SkillDefinition, int> Forks { get; } = new Dictionary<SkillDefinition, int>();

        public int ForkChoiceOf(SkillDefinition skill) => skill != null && Forks.TryGetValue(skill, out int fork) ? fork : 0;

        // What the picked fork makes of the skill, or null.
        public SkillFork ForkOf(SkillDefinition skill) => skill?.ForkOf(ForkChoiceOf(skill));

        // Whether the skill went the way with this rule (SkillForkRules).
        public bool Forked(SkillDefinition skill, string rule) => ForkOf(skill)?.Rule == rule;

        // The skill's reach, projectiles, monsters gone through and stacks after its supports and fork.
        public float RadiusOf(SkillDefinition skill)
        {
            float radius = SkillSupports.Radius(skill, SupportsOf(skill));
            var fork = ForkOf(skill);
            if (fork == null || fork.Radius <= 0) return radius;
            return skill.Radius > 0 ? radius * fork.Radius / skill.Radius : fork.Radius;
        }

        public int CountOf(SkillDefinition skill)
        {
            int count = SkillSupports.Count(skill, SupportsOf(skill));
            var fork = ForkOf(skill);
            return fork == null || fork.Count <= 0 ? count : count + fork.Count - skill.Count;
        }

        public int PiercesOf(SkillDefinition skill) => SkillSupports.Pierces(SupportsOf(skill)) + skill.Pierce + (ForkOf(skill)?.Pierce ?? 0);

        public int StacksOf(SkillDefinition skill)
        {
            var fork = ForkOf(skill);
            return fork != null && fork.Stacks > 0 ? fork.Stacks : skill.Stacks;
        }

        // The fork's share of each hit (1 with none).
        public float ForkDamage(SkillDefinition skill) => ForkOf(skill)?.DamageFactor ?? 1;

        // How far through each person's story the player is: the last step done, by person id (World.CompleteStory).
        public Dictionary<string, int> StorySteps { get; } = new Dictionary<string, int>();

        // The main story (World.Story.cs, Docs/Story.md): the step they are on (story.csv order, from 0; the count of
        // steps once done), whether they have talked to its giver, the waypoints open to them by place id, and a
        // counter that moves when any of these changes.
        public int JourneyStep { get; internal set; }
        public bool JourneyTaken { get; internal set; }
        public HashSet<string> Waypoints { get; } = new HashSet<string>();
        // What the player answered where the story asked (story.csv choices, 2026-11-10): the choice by step index.
        // With the quests beside it, for the conditions that name one (StoryAnswers).
        public StoryAnswers StoryChoices { get; }
        // Where the player is in each side quest begun (quests.csv, World.Quests.cs), by its id, and a counter that moves
        // with them.
        public SortedDictionary<string, QuestState> Quests { get; } = new SortedDictionary<string, QuestState>(StringComparer.Ordinal);
        public int QuestVersion { get; internal set; }
        // The endings lived through (EB7), a bit to each answer of the step that asks (1 for A, 8 for D): told by the
        // rift altar's memory, nothing else.
        public int EndingsSeen { get; internal set; }
        // Where the player is in each side story (story.csv chain, 2026-11-11): the step (index; the step count once
        // done), absent for one not begun, and the side stories whose step they have taken.
        public Dictionary<string, int> SideSteps { get; } = new Dictionary<string, int>();
        public HashSet<string> SideTaken { get; } = new HashSet<string>();
        public int JourneyVersion { get; internal set; }
        // How far the player is in finding out how each boss with hints is woken (boss_hints.csv, World.BossClue.cs), by
        // boss, a counter that moves with it, and the clock when it was last looked at.
        public SortedDictionary<string, BossClue> Clues { get; } = new SortedDictionary<string, BossClue>(StringComparer.Ordinal);
        public int ClueVersion { get; internal set; }
        // What the player has asked people of the story (asks.csv, World.AskInStory), by the question's id, and a counter
        // that moves with it. Each player's own.
        public SortedSet<string> Asked { get; } = new SortedSet<string>(StringComparer.Ordinal);
        public int AskedVersion { get; internal set; }
        // Plays with everything told outright (World.TellAll).
        public bool TellsAll { get; internal set; }

        public int RankOf(SkillDefinition skill) => skill != null && SkillRanks.TryGetValue(skill, out int rank) ? rank : 0;

        // The rank the skill works at: learned and added by the stats (SkillRules.Power).
        public int PowerOf(SkillDefinition skill) => SkillRules.Power(RankOf(skill), Stats, skill);

        internal int CooldownFor(SkillDefinition skill) =>
            Math.Max(1, SkillRules.CooldownTicks(skill, PowerOf(skill), Stats.CooldownRecoveryFor(skill.Tags), SkillSupports.CooldownFactor(SupportsOf(skill)))
                + (int)Math.Round((ForkOf(skill)?.Cooldown ?? 0) * World.TicksPerSecond));

        // From use to ready: a defensive skill's cooldown starts once its effect is over (SkillRules.WaitTicks).
        internal int WaitFor(SkillDefinition skill) => SkillRules.WaitTicks(skill, CooldownFor(skill), DurationFor(skill));

        // The crystals set into each learned skill, in the order they went in (Docs/Classes.md, 스킬 변형), and what
        // they make of the skill.
        public Dictionary<SkillDefinition, List<MaterialDefinition>> Supports { get; } = new Dictionary<SkillDefinition, List<MaterialDefinition>>();

        static readonly SupportKind[] NoSupports = new SupportKind[0];

        public IReadOnlyList<SupportKind> SupportsOf(SkillDefinition skill) =>
            skill != null && Supports.TryGetValue(skill, out var gems) && gems.Count > 0
                ? gems.Select(SkillSupports.KindOf).Where(k => k != null).Select(k => k.Value).ToArray()
                : NoSupports;

        // The tags a skill hits with: its own, what buffs grant and the elements its supports add (and more, a branch's
        // own); with no element among those, the weapon's enchant (PlayerStats.ContextFor).
        public SkillTag ContextFor(SkillDefinition skill, SkillTag more = SkillTag.None) =>
            Stats.ContextFor(skill, SkillSupports.Tags(SupportsOf(skill)) | (SharedTicks > 0 ? SharedTags : SkillTag.None) | more);

        // Tags an ally's buff shares for a while (나누는 불, SkillForkRules.Share).
        internal SkillTag SharedTags { get; set; }
        internal int SharedTicks { get; set; }
        // An ally's 영혼 결속 shared (나누는 결속, SkillForkRules.SharePact): ticks the summons strike harder.
        internal int PactTicks { get; set; }
        // The summoner's branches out (World.Summoning.cs): bit 1 spirits, 2 the beast, 4 the phantom.
        public int SummonBranches { get; internal set; }

        public int ManaCost(SkillDefinition skill) => SkillSupports.ManaCost(skill, SupportsOf(skill));

        internal int DurationFor(SkillDefinition skill) =>
            Math.Max(0, (int)Math.Round(SkillRules.DurationTicks(skill, PowerOf(skill), Stats.SkillDurationFor(skill.Tags)) * SkillSupports.DurationFactor(SupportsOf(skill)))
                + (int)Math.Round((ForkOf(skill)?.Duration ?? 0) * World.TicksPerSecond));

        public bool Knows(SkillDefinition skill) => RankOf(skill) > 0;

        // The ultimate slot (Docs/ClassW0.md W0b): the learned ultimate in it (ClassRules.UltimateOf), ticks until it may
        // be used again (counting down while fallen too), and ticks left of the moment it keeps its user untouchable.
        public SkillDefinition Ultimate => ClassRules.UltimateOf(Classes, Knows);
        public int UltimateCooldown { get; internal set; }
        public int GuardTicks { get; internal set; }
        public bool Guarded => GuardTicks > 0;
        // Ultimates used since joining, for the sims.
        public int Ultimates { get; internal set; }

        // The class's own rule (Docs/ClassW0.md W0c, ClassMechanics): the rule of the first class that has one, its one
        // state byte (0 to the rule's Max), and ticks since it last gained.
        public ClassMechanic Mechanic => ClassMechanics.Of(Classes);
        public int MechanicValue { get; internal set; }
        internal int MechanicIdle { get; set; }

        // The ranger's (World.Ranger): the monsters they mark, ticks they have stood still and where they stood, and
        // 바람 타기's ticks left.
        internal List<int> MarkTargets { get; } = new List<int>();
        internal int StillTicks { get; set; }
        internal Vec2 StillSpot { get; set; }
        internal int WindTicks { get; set; }
        // 바람 화살: basic attacks on the move since the last extra arrow.
        internal int RunShots { get; set; }

        // A priest's care (World.Priest): their faith's part healed toward the next point; the boons on them (축복, the
        // aura), the shield (보호막) and whose, what is taken less (대치유) and how long, the angel over them, the
        // immunity (정화) and the heal spread over seconds (지속 치유).
        internal float FaithHealed { get; set; }
        internal List<Grace> Graces { get; } = new List<Grace>();
        public float HolyShield { get; internal set; }
        internal int HolyShieldTicks { get; set; }
        internal int ShieldFrom { get; set; }
        internal int ShieldSlot { get; set; }
        internal float ShieldBurst { get; set; }
        internal float TakenLess { get; set; }
        internal int TakenLessTicks { get; set; }
        public int AngelTicks { get; internal set; }
        internal bool AngelTouch { get; set; }
        public int ImmuneTicks { get; internal set; }
        internal int RenewTicks { get; set; }
        internal int RenewFrom { get; set; }
        internal float RenewShare { get; set; }
        public bool Blessed => Graces.Count > 0;
        // The berserker's timers and pools (World.Berserker.cs).
        internal BerserkerState Berserk { get; } = new BerserkerState();
        // The knight's timers (World.Knight.cs).
        internal KnightState Knight { get; } = new KnightState();
        // The rogue's timers (World.Rogue.cs), and whether monsters and bosses cannot see them now (sent: PlayerFlags.Hidden).
        internal RogueState Rogue { get; } = new RogueState();
        internal SamuraiState Samurai { get; } = new SamuraiState();
        internal MonkState Monk { get; } = new MonkState();
        internal WardenState Warden { get; } = new WardenState();
        internal BardState Bard { get; } = new BardState();
        internal ChronoState Chrono { get; } = new ChronoState();
        internal GunnerState Gunner { get; } = new GunnerState();
        internal HunterState Hunter { get; } = new HunterState();
        internal ArtilleryState Artillery { get; } = new ArtilleryState();
        internal AlchemistState Alchemist { get; } = new AlchemistState();
        internal NecromancerState Necromancer { get; } = new NecromancerState();
        // The druid's form (DruidForms: 0 a person) and its timers (World.Druid.cs). Sent: PlayerFlags, and the
        // mechanic's value for a druid.
        public byte Form { get; internal set; }
        internal DruidState Druid { get; } = new DruidState();
        // The person's slots while a wolf or a bear has its own (null as a person): what is saved and what the skill
        // window shows (Docs/ClassW2/druid.md).
        IReadOnlyList<int> _homeOrder;
        public IReadOnlyList<int> HomeOrder => _homeOrder ?? SkillOrder;
        // The skills that use themselves when ready in a fight (ClassRules.CanAuto, World.UseAutoSkills, 2026-12-03).
        readonly HashSet<SkillDefinition> _autoSkills = new HashSet<SkillDefinition>();
        public IReadOnlyCollection<SkillDefinition> AutoSkills => _autoSkills;
        public bool IsAuto(SkillDefinition skill) => skill != null && _autoSkills.Contains(skill);
        // The slot layouts kept aside in the skill window (ClassRules.SkillSets; World.SaveSkillSet), null where none is.
        readonly SkillSet[] _skillSets = new SkillSet[ClassRules.SkillSets];
        public IReadOnlyList<SkillSet> SkillSets => _skillSets;

        internal void SetAuto(SkillDefinition skill, bool on)
        {
            if (on ? _autoSkills.Add(skill) : _autoSkills.Remove(skill)) KitVersion++;
        }

        internal void SetSkillSet(int index, SkillSet set)
        {
            _skillSets[index] = set;
            KitVersion++;
        }
        // Cooldowns of skills out of the slots for a form's, still running, so going back and forth skips none.
        readonly Dictionary<SkillDefinition, int> _stashedCooldowns = new Dictionary<SkillDefinition, int>();
        public bool Concealed { get; internal set; }

        // One a level past the first; a class's first skill's first rank is free.
        public int SkillPoints => SkillRules.PointsLeft(Level, SkillRanks);

        // Each chosen class's first skill is known from the start.
        internal void LearnBasics(IEnumerable<ClassDefinition> classes)
        {
            foreach (var basic in classes.Where(c => c.Skills.Count > 0).Select(c => c.Skills[0]))
            {
                if (!Knows(basic)) SkillRanks[basic] = 1;
            }
        }

        // New classes, or the same in a new order (ClassRules.SkillsFor). A skill that stays keeps its cooldown and
        // buff; a new one starts as if just used, so changing back and forth never skips a cooldown. Only known
        // skills go in the slots.
        internal void ChangeKit(IReadOnlyList<ClassDefinition> classes, IReadOnlyList<int> order)
        {
            // A druid's form ends first (Docs/ClassW2/druid.md): its slots go back to the person's.
            if (Form != 0) EndForm();
            LearnBasics(classes);
            var skills = ClassRules.SkillsFor(classes, order, Knows);
            var cooldowns = new int[skills.Count];
            var buffs = new int[skills.Count];
            for (int slot = 0; slot < skills.Count; slot++)
            {
                int old = Skills.ToList().IndexOf(skills[slot]);
                cooldowns[slot] = old >= 0 ? _cooldowns[old] : CooldownFor(skills[slot]);
                buffs[slot] = old >= 0 ? _buffTicks[old] : 0;
            }
            Classes = classes;
            StowShield();
            Skills = skills;
            var natural = ClassRules.AllSkillsFor(classes);
            SkillOrder = skills.Select(s => natural.IndexOf(s)).ToList();
            _cooldowns = cooldowns;
            _buffTicks = buffs;
            // Only skills of the classes kept and known may stay on auto.
            _autoSkills.RemoveWhere(s => !natural.Contains(s) || !Knows(s) || !ClassRules.CanAuto(s));
            KitVersion++;
            RefreshStats();
        }

        // A shield comes off into the bag, full or not, when its wearer is no knight (any more).
        internal bool StowShield()
        {
            var shield = Equipment[ItemSlot.Shield];
            if (shield == null || ClassRules.CarriesShield(Classes)) return false;
            Equipment.Unequip(ItemSlot.Shield);
            Inventory.Restore(shield);
            RefreshStats();
            InventoryVersion++;
            return true;
        }

        // A druid's form's slots (World.Druid.cs): the skills going out keep their cooldowns aside, running; those
        // coming in take theirs, or none. Buffs of the skills going out end. The person's order is kept (HomeOrder).
        internal void SwapKit(IReadOnlyList<SkillDefinition> skills)
        {
            if (_homeOrder == null) _homeOrder = SkillOrder;
            var cooldowns = new int[skills.Count];
            var buffs = new int[skills.Count];
            var old = Skills.ToList();
            for (int slot = 0; slot < old.Count; slot++)
                if (!skills.Contains(old[slot]) && _cooldowns[slot] > 0) _stashedCooldowns[old[slot]] = _cooldowns[slot];
            for (int slot = 0; slot < skills.Count; slot++)
            {
                int at = old.IndexOf(skills[slot]);
                cooldowns[slot] = at >= 0 ? _cooldowns[at] : _stashedCooldowns.TryGetValue(skills[slot], out int left) ? left : 0;
                buffs[slot] = at >= 0 ? _buffTicks[at] : 0;
                _stashedCooldowns.Remove(skills[slot]);
            }
            Skills = skills.ToList();
            var natural = ClassRules.AllSkillsFor(Classes);
            SkillOrder = Skills.Select(s => natural.IndexOf(s)).ToList();
            _cooldowns = cooldowns;
            _buffTicks = buffs;
            KitVersion++;
            RefreshStats();
        }

        // Back to a person: the person's slots again, if a form had its own.
        internal void EndForm()
        {
            if (_homeOrder != null)
            {
                var natural = ClassRules.AllSkillsFor(Classes);
                var home = _homeOrder.Where(i => i >= 0 && i < natural.Count).Select(i => natural[i]).ToList();
                Form = 0;
                SwapKit(home);
                _homeOrder = null;
            }
            Form = 0;
            if (Mechanic?.Id == ClassMechanics.Forms) MechanicValue = 0;
            Druid.Clear();
            RefreshStats();
        }

        // Goes up whenever the classes or the skills in the slots change, so the host can tell the player.
        public int KitVersion { get; private set; }

        // Ticks until any consumable can be used again.
        public int ConsumableCooldown { get; internal set; }
        // Burns and chills from monsters' elements.
        public Afflictions Afflictions { get; } = new Afflictions();
        // A gear ward (Docs/Gear.md, roll_ward): health it takes blows from before the player's own, for WardTicks more.
        public float Ward { get; internal set; }
        internal int WardTicks { get; set; }
        // 지키는 바꾸기's ward (World.Summoning.cs): a skill's, kept apart from gear's, which armor does not help.
        internal float SwapWard { get; set; }
        internal int SwapWardTicks { get; set; }
        internal int WardCooldown { get; set; }
        // What the cores' effects go by (World.GearEffects.cs): since when the player stands still and where, how much
        // longer they are quick from a roll, the hits that steady them, the fight going on, and the monsters near.
        internal long StillSince { get; set; }
        internal Vec2 StillAt { get; set; }
        internal int RollHasteTicks { get; set; }
        internal int SteadyHits { get; set; }
        internal int SteadyTicks { get; set; }
        internal int WardHits { get; set; }
        internal long FightSince { get; set; }
        internal long FightLast { get; set; } = -100000;
        internal int NearCount { get; set; }
        internal long NearTick { get; set; } = -1;
        // The later bosses' cores: the blows in a row, a foe near winding one up, when the next lessened blow is ready, when
        // they were last struck and last lived through an ultimate, the part of a tick their rolls are ahead, the skills used
        // (how many, by which cause each, on whom in a row, the last two and how long three different ones help), a basic
        // attack waiting to hit harder, and the boss fight the last stand was spent in.
        internal int AgainHits { get; set; }
        internal int AgainTicks { get; set; }
        internal bool SignNear { get; set; }
        internal long NextGuardAt { get; set; }
        internal long LastHurt { get; set; } = -100000;
        internal long LastUltimate { get; set; } = -100000;
        internal float RollAhead { get; set; }
        internal int SkillUses { get; set; }
        internal Dictionary<int, int> UseOfCause { get; } = new Dictionary<int, int>();
        internal Dictionary<int, (int Count, int Use, long At)> SkillRow { get; } = new Dictionary<int, (int Count, int Use, long At)>();
        internal int LastSkill { get; set; } = -1;
        internal int SkillBefore { get; set; } = -1;
        internal long ThreeUntil { get; set; }
        internal bool StrikeReady { get; set; }
        internal int LostHealTicks { get; set; }
        internal int StoodFor { get; set; }
        internal int Stands { get; set; }
        // Ticks until a recall scroll takes the player home, or 0.
        public int RecallTicks { get; internal set; }
        public bool Recalling => RecallTicks > 0;
        // Going into a dungeon or out of one (World.Dungeon.cs): ticks left, or 0, and where to: a gate's index going in,
        // World.LeaveByDoor or World.LeaveByMenu going out.
        public int DungeonTicks { get; internal set; }
        public int DungeonGoal { get; internal set; }
        public bool DungeonCharging => DungeonTicks > 0;
        // Lying in their bed, waiting for everyone else to, and where they lay down (World.Sleep).
        public bool Sleeping { get; internal set; }
        internal Vec2 SleptAt { get; set; }
        // How fast the player may move now: slower while chilled.
        public float MoveSpeed => Afflictions.Rooted ? 0
            : Stats.MoveSpeed * (Afflictions.Chilled ? World.PlayerChillSpeed : 1) * (Afflictions.Snared ? World.PlayerSnareSpeed : 1)
                * (Afflictions.Wading ? World.PlayerWadeSpeed : 1) * (ThunderGodTicks > 0 ? 1 + World.ThunderGodSpeed : 1)
                * (1 + LifeSpeedPercent / 100f) * (RollHasteTicks > 0 ? 1 + Stats.Effects.RollHaste / 100f : 1)
                * (SignNear ? 1 + Stats.Effects.SignHaste / 100f : 1);
        // An electromancer's own timers (World.Electromancy.cs): 뇌신 강림 still on, the cause a full charge was spent
        // on and how long its two jumps more hold, 두 번 도약's second leap, and 충전 완드's swings.
        internal int ThunderGodTicks { get; set; }
        internal int ChargedCause { get; set; }
        internal int ChargedTicks { get; set; }
        internal int BlinkAgainTicks { get; set; }
        internal int BlinkSlot { get; set; } = -1;
        internal int WandSwings { get; set; }
        internal int EyeBeat { get; set; }
        // The last food eaten while its buff lasts, and the ticks it has left. Falling does not end it.
        public ConsumableDefinition Food { get; private set; }
        public int FoodTicks { get; private set; }
        // The resistance potion at work, beside the food (ConsumableDefinition.IsTonic).
        public ConsumableDefinition Tonic { get; private set; }
        public int TonicTicks { get; private set; }
        // A shrine's blessing while it lasts (World.Pois.cs): the shrine's row and the ticks left. A new one replaces it.
        public PoiDefinition Blessing { get; private set; }
        public int BlessingTicks { get; private set; }
        // Rested at a camp's fire: more experience for these ticks.
        public int RestedTicks { get; internal set; }
        // Ticks by a camp's fire without leaving it.
        internal int CampTicks { get; set; }
        // Riding a minecart (World.Travel.cs, 3c): the line (RoomGraph.Lines), or -1; whether from its A end, the tick
        // the cart set off and its speed, tiles a second. Blows pass by a rider, who goes where the cart goes.
        public int RideLine { get; internal set; } = -1;
        public bool RideForward { get; internal set; }
        public long RideStart { get; internal set; }
        public float RideSpeed { get; internal set; }
        public bool Riding => RideLine >= 0;
        // Swallowed whole by a boss (EB6 N17, World.VoidDevourer.cs): which, the tick it is too late at, what it then
        // takes, and the beats struck at its walls so far. Nothing outside reaches one inside.
        public int SwallowedBy { get; internal set; }
        internal long SwallowTick { get; set; }
        internal int SwallowDamage { get; set; }
        internal int SwallowCause { get; set; }
        internal long SpatUntil { get; set; }
        internal int SwallowBeats { get; set; }
        // Carried by something else, a cart or a boss: they go where it goes, neither strike nor are struck.
        public bool Held => Riding || SwallowedBy != 0;
        // Rides taken since joining, for the sims.
        public int Rides { get; internal set; }

        // The dodge roll (World.Roll.cs): ticks of the roll left, ticks left in which blows pass through, the rolls
        // ready with the ticks until the next may begin, and the way it goes. Rolls and Dodges count them since joining, for the sims.
        public int RollTicks { get; internal set; }
        public int DodgeTicks { get; internal set; }
        public RollCharges RollCharges { get; internal set; } = RollCharges.Full;
        public int RollCooldown => RollCharges.Wait;
        public Vec2 RollDirection { get; internal set; }
        public bool Rolling => RollTicks > 0;
        public bool Dodging => DodgeTicks > 0;
        public int Rolls { get; internal set; }
        // Where and when the last roll ended (-1 before any), for a blow that reads it (AttackTarget.Rolled).
        internal Vec2 RolledTo { get; set; }
        internal long RolledTick { get; set; } = -1;
        // Where this roll began, and which ways the last few went as a boss that reads them sees it (World.HeroKyle.cs).
        internal Vec2 RolledFrom { get; set; }
        internal List<RollHabit> Habits { get; } = new List<RollHabit>();
        // The tick the newest of them began at.
        internal long ReadTick { get; set; } = -1;
        public int Dodges { get; internal set; }
        // Whether this roll's first dodged blow was told already.
        internal bool Dodged { get; set; }

        internal int AttackCooldown { get; set; }
        // The basic attack combo (World.Attack): the step of the last attack, when it was, and how long it took to
        // recover from.
        public int ComboStep { get; internal set; }
        internal long LastAttackTick { get; set; } = -1;
        internal int AttackRecovery { get; set; }
        // The health darkness may still give back now (World.DarkFeeds).
        internal float DarkRoom { get; set; }
        // A gun's magazine (WeaponKind.Magazine, World.LoadedOf): the shots left, and the tick it is full again if none is
        // fired till then. Kept through a swap, so putting the gun away and back is no way round the loading.
        internal int Rounds { get; set; }
        internal long ReloadAt { get; set; }
        // The weapon arts (World.WeaponArts.cs, Docs/Weapons.md 묶음 C): the tick each kind's is ready again, kept for
        // each kind apart so a swap neither resets nor shares it; and the one going on, if any.
        internal Dictionary<string, long> ArtReady { get; } = new Dictionary<string, long>();
        public ActiveArt Art { get; internal set; }
        // What the boss weapon in hand has gathered for its trait (World.WeaponTraits.cs).
        internal TraitState Trait { get; set; }
        // And what the core in it has (PlayerStats.CoreTrait).
        internal TraitState CoreTrait { get; set; }
        internal int RespawnTicks { get; set; }
        // How many times the player has fallen since joining (the playtest bot's numbers, BotMemory.Deaths).
        public int Falls { get; internal set; }
        // While fallen in co-op: how long an ally has stood beside them (World.Revive).
        internal int ReviveTicks { get; set; }
        // Health still to come from a consumable: so much each tick, for so many ticks.
        internal float HealPerTick { get; set; }
        internal int HealTicks { get; set; }
        // Counts up while the player is not hurt, to when resting starts to heal.
        internal int RestingTicks { get; set; }

        // Ticks until the skill in the slot can be used again, and until the buff it put on runs out.
        public int CooldownTicks(int slot) => _cooldowns[slot];
        public int BuffTicks(int slot) => _buffTicks[slot];
        public bool HasBuff(int slot) => _buffTicks[slot] > 0;

        public Item Equip(Item item)
        {
            var previous = Equipment.Equip(item);
            RefreshStats();
            InventoryVersion++;
            return previous;
        }

        public Item EquipSpare(Item item)
        {
            var previous = Equipment.EquipSpare(item);
            RefreshStats();
            InventoryVersion++;
            return previous;
        }

        public Item UnequipSpare()
        {
            var item = Equipment.UnequipSpare();
            RefreshStats();
            InventoryVersion++;
            return item;
        }

        public Item Unequip(ItemSlot slot)
        {
            var item = Equipment.Unequip(slot);
            RefreshStats();
            InventoryVersion++;
            return item;
        }

        // A skill just learned (World.LearnSkill) is ready at once: it was never used, so nothing is skipped.
        internal void ClearCooldown(SkillDefinition skill)
        {
            int slot = Skills.ToList().IndexOf(skill);
            if (slot >= 0) _cooldowns[slot] = 0;
        }

        internal void StartCooldown(int slot) => _cooldowns[slot] = WaitFor(Skills[slot]);

        // 버서커: a cooldown set outright (최후의 저항 저절로, 연속 도약) and every cooldown cut short (학살).
        internal void SetCooldown(int slot, int ticks) => _cooldowns[slot] = Math.Max(0, ticks);

        internal void ShortenCooldown(int slot, int ticks) => _cooldowns[slot] = Math.Max(0, _cooldowns[slot] - ticks);

        internal void ShortenCooldowns(int ticks)
        {
            for (int slot = 0; slot < _cooldowns.Length; slot++) _cooldowns[slot] = Math.Max(0, _cooldowns[slot] - ticks);
        }

        // Using a buff again starts its time over.
        internal void StartBuff(int slot)
        {
            bool wasOn = HasBuff(slot);
            _buffTicks[slot] = DurationFor(Skills[slot]);
            if (!wasOn) RefreshStats();
        }

        // 기사: a buff whose time is not the sheet's (막기 자세 with 거인 or 버티기).
        internal void SetBuffTicks(int slot, int ticks)
        {
            bool wasOn = HasBuff(slot);
            _buffTicks[slot] = Math.Max(0, ticks);
            if (wasOn != HasBuff(slot)) RefreshStats();
        }

        // A buff turned off before its time (연사 자세 used again).
        internal void EndBuff(int slot)
        {
            if (!HasBuff(slot)) return;
            _buffTicks[slot] = 0;
            RefreshStats();
        }

        // A new food's buff replaces the one before; percent longer with the cook's food_time.
        internal void Eat(ConsumableDefinition food, float longerPercent = 0)
        {
            Food = food;
            FoodTicks = (int)(food.BuffTicks * (100 + Math.Max(0, longerPercent)) / 100f);
            RefreshStats();
        }

        // A new one's buff replaces the one before.
        internal void Drink(ConsumableDefinition tonic)
        {
            Tonic = tonic;
            TonicTicks = tonic.BuffTicks;
            RefreshStats();
        }

        internal void Bless(PoiDefinition shrine, int ticks)
        {
            Blessing = shrine;
            BlessingTicks = ticks;
            RefreshStats();
        }

        // The blessing and the rest running out.
        internal void TickPoiBuffs()
        {
            if (RestedTicks > 0) RestedTicks--;
            if (BlessingTicks <= 0 || --BlessingTicks > 0) return;
            Blessing = null;
            RefreshStats();
        }

        // One tick of cooldowns and buffs; the cooldowns stand still when shock lags them (World.Lags).
        internal void TickSkills(bool lag = false)
        {
            bool expired = false;
            if (FoodTicks > 0 && --FoodTicks == 0)
            {
                Food = null;
                expired = true;
            }
            if (TonicTicks > 0 && --TonicTicks == 0)
            {
                Tonic = null;
                expired = true;
            }
            if (UltimateCooldown > 0 && !lag) UltimateCooldown--;
            if (GuardTicks > 0) GuardTicks--;
            if (SharedTicks > 0 && --SharedTicks == 0) SharedTags = SkillTag.None;
            if (PactTicks > 0) PactTicks--;
            if (_stashedCooldowns.Count > 0)
            {
                foreach (var skill in _stashedCooldowns.Keys.ToList())
                    if (--_stashedCooldowns[skill] <= 0) _stashedCooldowns.Remove(skill);
            }
            for (int slot = 0; slot < Skills.Count; slot++)
            {
                if (_cooldowns[slot] > 0 && !lag) _cooldowns[slot]--;
                if (_buffTicks[slot] > 0 && --_buffTicks[slot] == 0) expired = true;
            }
            if (expired) RefreshStats();
        }

        internal void ClearBuffs()
        {
            if (Array.TrueForAll(_buffTicks, ticks => ticks == 0)) return;
            Array.Clear(_buffTicks, 0, _buffTicks.Length);
            RefreshStats();
        }

        // Works the numbers out again after the gear or buffs changed, keeping the same share of health and mana.
        internal void RefreshStats()
        {
            float healthShare = Health / Stats.MaxHealth;
            float manaShare = Mana / Stats.MaxMana;
            var buffs = new List<SkillDefinition>();
            for (int slot = 0; slot < Skills.Count; slot++)
            {
                if (HasBuff(slot)) buffs.Add(Skills[slot]);
            }
            // A buff's fork adds its modifiers while it is on (skills.csv fork_a, fork_b).
            IEnumerable<Modifier> blessing = Blessing?.Buff;
            var forked = buffs.Select(ForkOf).Where(f => f != null && f.Modifiers.Count > 0).SelectMany(f => f.Modifiers).ToList();
            if (forked.Count > 0) blessing = (blessing ?? Enumerable.Empty<Modifier>()).Concat(forked).ToList();
            if (Graces.Count > 0) blessing = (blessing ?? Enumerable.Empty<Modifier>()).Concat(Graces.SelectMany(g => g.Modifiers)).ToList();
            // A druid's form (World.Druid.cs): its numbers, and its own basic attack.
            if (Form != 0) blessing = (blessing ?? Enumerable.Empty<Modifier>()).Concat(DruidForms.ModifiersFor(this)).ToList();
            Stats = PlayerStats.From(Equipment, Classes, buffs, Food, Level, Passives, Pet == null ? null : Pets.ModifiersAt(Pet, PetLevel), blessing, Tonic);
            if (Form != 0) DruidForms.Strike(this, Stats);
            if (!IsDead) Health = healthShare * Stats.MaxHealth;
            Mana = manaShare * Stats.MaxMana;
        }
    }

    public enum EnemyState : byte
    {
        Idle,
        Chase,
        // Telegraphing an attack. The hit lands when this ends, if the target is still in reach.
        Windup,
        Recover,
        // A charging monster rushing along its marked path.
        Charge,
        // Holding a line to an ally it mends (MonsterAttackShape.Mend); a hit breaks it.
        Channel,
        // Dazed after running into a wall (MonsterTraitKind.Stagger): still, unguarded, taking more.
        Stagger,
    }

    public sealed class Enemy
    {
        internal Enemy(int id, MonsterDefinition definition, Vec2 position)
        {
            Id = id;
            Definition = definition;
            Position = position;
            Health = definition.Health;
            MaxHealth = definition.Health;
            Afflictions.FireTaken = definition.Resists.Factor(SkillTag.Fire);
        }

        public int Id { get; }
        public MonsterDefinition Definition { get; }
        // A rift makes its monsters tougher, harder-hitting or quicker than their sheet (World.Rift.cs).
        public float MaxHealth { get; internal set; }
        public float Power { get; internal set; } = 1;
        // Zones past the first where a field monster came (World.ToughenForZone): its experience is that many levels up.
        public int ZoneLevels { get; internal set; }
        public float SpeedScale { get; internal set; } = 1;
        // 0 for an ordinary monster, RiftMonster or RiftGuardian for one a rift brought.
        public int Rift { get; internal set; }
        // Called by a boss (summon): it may stand on the boss's ground (World.BossGround.cs).
        public bool FromBoss { get; internal set; }
        // Called in a fight by an elite or by a monster's summon (World.Elites.CallMinions, MonsterAttackShape.Summon):
        // like a boss's, it gives nothing when it falls, so a caller left alive is not a farm (2026-11-29).
        public bool Called { get; internal set; }
        public float Damage => Definition.Damage * Power * Fierce * (Empowered ? 1 + EmpowerShare : 1);
        // The world's difficulty on its blows (World.Difficulty.cs), set as it comes; 1 on easy.
        public float Fierce { get; internal set; } = 1;
        // A rift defense's monster that goes for the tower and turns on nobody (World.RiftDefense.cs).
        public bool Charges { get; internal set; }
        // The band of gear its hits are weighed against (Difficulty): its kind's, a ward stone defense's the void one.
        public int Band => Rift == World.DefenseMonster ? DamageBands.RiftBand : Definition.Band;
        public float Speed => Definition.Speed * SpeedScale * RushScale * (Empowered ? 1 + EmpowerShare : 1);
        // A raid's monster running in until it reaches someone (World.Director.cs, B5c): its pace against its own, so
        // the band reaches the player RaidRunSeconds after its howl. 1 otherwise; a split's young do not take it on.
        internal float RushScale { get; set; } = 1;
        public Vec2 Position { get; internal set; }
        public Vec2 Facing { get; internal set; } = new Vec2(0, -1);
        public float Health { get; internal set; }
        public bool IsDead => Health <= 0;
        public EnemyState State { get; internal set; }
        public int StateTicks { get; internal set; }
        public int TargetId { get; internal set; }

        public Afflictions Afflictions { get; } = new Afflictions();

        internal Vec2 Knockback { get; set; }
        internal Vec2 ChargeDirection { get; set; }
        internal HashSet<int> ChargeHits { get; } = new HashSet<int>();

        // ---- Sheet attacks (monster_attacks.csv, World.MonsterAttacks.cs) ----

        // The attack it is winding up, making or resting from; null between attacks and for one that fights the old way.
        public MonsterAttack Attack { get; internal set; }
        // Under the ground before a burrow comes up: out of reach and not drawn.
        public bool Away => Buried || State == EnemyState.Windup && Attack != null
            && (Attack.Shape == MonsterAttackShape.Burrow || Attack.Shape == MonsterAttackShape.Ambush || Attack.Behind);
        // Under the ground between attacks (MonsterTraitKind.Burrowed) or lying in wait (MonsterAttackShape.Ambush):
        // out of reach, and on the screen only a mound or a ripple where it is.
        public bool Buried { get; internal set; }
        // One a split left: smaller, weaker, and it neither splits again nor drops anything.
        public bool Small { get; internal set; }
        // Made stronger by an ally (MonsterAttackShape.Empower) for these ticks, by this share.
        public bool Empowered => EmpowerTicks > 0;
        internal int EmpowerTicks { get; set; }
        internal float EmpowerShare { get; set; }
        // The ally it mends while it channels, and the ticks between its fills.
        public int TetherId { get; internal set; }
        // The tick each attack (by its place in the sheet) can next be picked.
        internal long[] ReadyAt { get; set; }
        internal bool[] Used { get; set; }
        // Where a leap, burrow or blink comes down, and where the leap began.
        internal Vec2 LandAt { get; set; }
        internal Vec2 LeapFrom { get; set; }
        // Charges, lobbed circles or shots still to come after the first, and the ticks to the next.
        internal int RepeatsLeft { get; set; }
        internal int RepeatTicks { get; set; }
        // How fast its rush is and how long (a sheet charge's own, not the definition's).
        internal float RushSpeed { get; set; }
        // Ticks since it last left a pool behind it (MonsterTraitKind.Trail).
        internal int TrailTicks { get; set; }
        internal Vec2 TrailAt { get; set; }
        // Which way round its target it circles (MonsterTraitKind.Orbit): 1 or -1, turned when it runs into rock.
        internal int OrbitSide { get; set; }
        // The elements of the blow that last hurt it (a deathburst that fire quenches).
        internal SkillTag LastTags { get; set; }
        // What spore clouds gave it since it was last told, and when it may next be told (World.TellCloudHeal); how many
        // a slime mother has shed (MonsterTraitKind.Shed).
        internal float CloudGain { get; set; }
        internal long CloudToldAt { get; set; }
        internal long CloudTick { get; set; } = -1;
        internal int Shed { get; set; }
        // It went off as a bomber (MonsterAttackShape.Explode) rather than being felled.
        internal bool BlewUp { get; set; }
        // Its charge has slid on the ice once already (World.SlideOn), and it stood dormant last tick (World.WakeDormant).
        internal bool Slid { get; set; }
        // How long it has gone after someone under the ground, and the tick it stays up until when it came up for that
        // (World.BurrowedMostSeconds).
        internal int UnderTicks { get; set; }
        internal long UpUntil { get; set; }
        internal bool Dormant { get; set; }
        // A tentacle set down away from any water has looked once for the nearest edge (World.KeepToShore, B3b).
        internal bool ShoreSought { get; set; }

        // ---- Packs and wanderers (World.Packs.cs, Docs/WorldRework.md 무리) ----

        // The pack it came with (World.Pack.Id), or 0 for one that came alone.
        public int PackId { get; internal set; }
        // Its place in its pack's roster, or -1 for one more than the roster (for more players, at night) or one a split
        // left: those are not counted when the pack is felled.
        internal int PackSlot { get; set; } = -1;
        // Where it stood when it came, which it goes back to.
        internal Vec2 Home { get; set; }
        // Walking back to Home the way it came after it was drawn too far (World.PackLeash), healing as it goes and
        // heeding no one.
        public bool Returning { get; internal set; }
        // The way it came since it left Home, a point every World.TrailStep tiles, walked back along when it returns.
        internal List<Vec2> Trail { get; } = new List<Vec2>();
        // Ticks until it takes up its pack's alarm, and the player it then goes after.
        internal int AlertTicks { get; set; }
        internal int AlertTarget { get; set; }
        // One that goes about alone between rooms (World.Wander), and where it is on its way: the room it is in or
        // left, the way it walks and which tile of it, which way along, how long it stands, how long it has been stuck.
        public bool Wanders { get; internal set; }
        internal int WanderRoom { get; set; } = -1;
        internal int WanderEdge { get; set; } = -1;
        internal int WanderStep { get; set; }
        internal int WanderWay { get; set; }
        internal int WanderPause { get; set; }
        internal int Stuck { get; set; }
        // Ticks left to be home in before it is put there (World.HomeInTime).
        internal int HomeTicks { get; set; }
        // A big body's room (L, XL, World.Sizes.cs): it steps no further than this from the middle. Endless for every
        // other monster and for a big one put down with no room (a playtest's).
        internal Vec2 BoundCenter { get; set; }
        internal float BoundRadius { get; set; } = float.PositiveInfinity;

        // ---- Field elites (World.Elites.cs, Docs/WorldRework.md 들판 정예) ----

        // A pack's leader or one of a band of champions, and its affixes; None and no affixes for every other monster.
        public EliteRank Elite { get; internal set; }
        public RiftAffix Affixes { get; internal set; }
        // How many times it has called its minions (RiftAffix.Summon), and the ticks to its next frost burst.
        internal int Summons { get; set; }
        internal int FrostTicks { get; set; }
        // Taunted (World.Summoning.cs Taunted): ticks it goes for someone else, and who (a beast's or a player's id).
        internal int TauntTicks { get; set; }
        internal int TauntBy { get; set; }
        // Ticks until a taunted monster strikes the summon it went for, once it reaches it.
        internal int TauntStrikeTicks { get; set; }
    }

    // A spirit a summon skill called. It moves on its own (World.Summoning.cs): it goes after the monsters near it,
    // wanders about its player (or the ally it guards) when there are none, comes back when it strays and is put beside
    // them when it is far. It lasts the skill's duration; nothing can hurt it. Its hits count as the player's. See
    // Docs/Classes.md and Docs/ClassW1/summoner.md.
    public sealed class Minion
    {
        internal Minion(int id, int ownerId, int slot, SkillDefinition skill, int index, Vec2 position)
        {
            Id = id;
            OwnerId = ownerId;
            Slot = slot;
            Skill = skill;
            Index = index;
            Position = position;
            TicksLeft = skill.DurationTicks;
        }

        public int Id { get; }
        public int OwnerId { get; }
        // The skill slot that called it, and the skill.
        public int Slot { get; }
        public SkillDefinition Skill { get; }
        // Which of the skill's spirits it is: where it waits around its player.
        public int Index { get; }
        public Vec2 Position { get; internal set; }
        public Vec2 Facing { get; internal set; } = new Vec2(0, -1);
        public int TicksLeft { get; internal set; }
        // A summon monsters go for (the beast, the ice giant; W1 R4 뒤) has health and goes when it is spent; 0 for
        // one that cannot be struck.
        public float Health { get; internal set; }
        public float MaxHealth { get; internal set; }
        public bool Struck => MaxHealth > 0;
        // The enemy or boss it is after, or 0.
        public int TargetId { get; internal set; }

        internal int AttackCooldown { get; set; }
        // Its own way of moving: how fast and which way it goes, where it is wandering to and for how long more, and
        // whether it is on its way back to its player after straying too far.
        public Vec2 Velocity { get; internal set; }
        internal Vec2 WanderPoint { get; set; }
        internal int WanderTicks { get; set; }
        internal bool Returning { get; set; }
        // The player a guardian (수호 정령) follows and shields: its caster or an ally.
        public int WardId { get; internal set; }
        // 군주의 명령: the monster it rushes, the blow it brings and the ticks left to reach it.
        internal int OrderTarget { get; set; }
        internal float OrderDamage { get; set; }
        internal bool OrderCritical { get; set; }
        internal int OrderTicks { get; set; }
        internal SkillDefinition OrderSkill { get; set; }
        internal int OrderCause { get; set; }
        // 정령 군세: where the sweep began and the way it goes, and the ticks to its next beat (the first spirit's).
        internal Vec2 Anchor { get; set; }
        internal Vec2 AnchorFacing { get; set; }
        internal int PulseTicks { get; set; }
        // 가시 가죽: ticks to the next sting.
        internal int ThornTicks { get; set; }
        // 급강하: ticks to the hawk's next dive.
        internal int DiveTicks { get; set; }
    }

    public enum SimEventType : byte
    {
        // A player attacked or an enemy struck; Direction is where. For a player, Amount is the BasicAttackKind.
        Attack,
        // Source hit Target for Amount.
        Hit,
        Died,
        // Something heavy landed (a boss's area attack); Amount is how hard, for shaking the screen.
        Impact,
        // Source, a boss, woke up because a player walked into its arena.
        BossAwake,
        // Source, a boss, entered phase Amount.
        PhaseChanged,
        BossDefeated,
        // Source, a player, picked up Target, a piece of ground loot.
        Pickup,
        // Source, a player, used the skill in slot Amount; Direction is where they aimed.
        SkillUsed,
        // The skill in slot Amount of Source, a player, burst at Position.
        Burst,
        // Source, a player, drank or ate something that heals Amount over the next moments.
        Healed,
        // Source, a player, struck the wall at Position; Amount is how far it is dug in percent (World.DugThrough when
        // it broke), -1 when it needs a pickaxe, or World.NeedsBetterPickaxe.
        Dug,
        // Source, a player, harvested Amount from the crop at Position.
        Harvested,
        // Source, a player, watered Amount crops around Position.
        Watered,
        // Source, a player, ate the consumable with sheet index Amount, which feeds them a buff.
        Ate,
        // Lightning jumped from Source (a monster or boss) to Target, a monster.
        Chained,
        // Source, a player, began going home (Amount World.RecallStarted), got there (RecallArrived) or was stopped by
        // a hit (RecallBroken), at Position.
        Recall,
        // Source, a player, reached a new level; Amount is the level (World.GainExperience).
        LevelUp,
        // Source, a player, cast (Amount World.FishingCast), had a bite, landed a fish, lost it or reeled in, with the
        // line's spot at Position (World.Fish).
        Fishing,
        // Source, a player, was given a guide goal's reward; Amount is the goal's index (World.ClaimGoal).
        GoalReward,
        // Everyone slept, and it is morning of day Amount (World.Sleep).
        Morning,
        // A void rift opened (Amount World.RiftOpened), was beaten (RiftCleared) or ran out (RiftFailed) at Position.
        Rift,
        // Source, a player, gave a gift (Amount World.Disliked to World.Loved) or talked (World.Talked) to the person
        // at Position (World.Merchant.cs).
        Npc,
        // Source, a player, reached a new level of a life skill: Amount is the skill × 128 + the level (World.Life.cs).
        LifeLevel,
        // A base defense started (Amount World.DefenseStarted), was held (DefenseWon) or lost (DefenseLost) at the ward
        // stone at Position (World.Defense.cs).
        Defense,
        // A turret at Position fired along Direction; Amount is how far in tenths of a tile (World.Turrets).
        TurretShot,
        // A rainy day began and wet Amount crops (World.Weather.cs).
        Rain,
        // Source, a player, put a skill point into the skill Target - 1 (its index in the sheet); Amount is its rank now.
        // Target 0: they forgot every skill for coins (World.ResetSkills).
        SkillLearned,
        // Source, a player, reached the achievement Target - 1 (its index in Records.Achievements) and had its reward.
        Achievement,
        // Source, a player, hatched an egg: Target is the pet's number (Pets.IndexOf).
        Hatched,
        // Source, a player, asked the person Target (their row in npcs.csv) to move in, and they did: Position is
        // their new place (World.Invite).
        MovedIn,
        // Source, a player, whose pet (Target, Pets.IndexOf) grew to level Amount (2026-11-09).
        PetLevelUp,
        // Source, a player, drank something that restores mana: Amount the mana it gave, Target the consumable's row
        // in consumables.csv (2026-11-09, so the screen plays the drink).
        ManaRestored,
        // Source, a player, petted the animals of the house at Position; Amount is the house's affection now
        // (World.PetAnimals, 2026-11-09).
        AnimalsPetted,
        // Source, a player, finished making one of what they make by hand (Amount 1), or stopped with it unfinished
        // (Amount 0): walked off, ran short, the bag full, or asked to (World.StartCrafting, 2026-11-09).
        Crafted,
        // Source, a monster, trampled the crop at Position at night, setting it back (World.Farming.cs, 2026-11-09).
        Trampled,
        // Source, a player, took story step Target (Amount World.StoryTaken) or finished it (Amount the step after,
        // from 1) (World.Story.cs, 2026-11-10).
        Story,
        // Source, a player, opened the waypoint of place Target (Amount World.WaypointOpened) or went to it
        // (World.WaypointUsed).
        Waypoint,
        // Source, a player, got Target, a fallen player, back up where they fell (World.Revive, 2026-11-11).
        Revived,
        // Source, a player, began a dodge roll along Direction (World.Roll.cs).
        Rolled,
        // A blow of Source's passed through Target, a player, who was rolling. Once a roll.
        Dodged,
        // Source, a monster, took a hit on its guard (MonsterTraitKind.Guard, 2026-11-21): most of it was turned.
        Guarded,
        // Source, a monster, began mending Target, an ally, for Amount ticks; Amount 0: the line broke or ran out.
        Tether,
        // Something a monster's attack or trait did at Position, for the screen and the ear only: Amount is which
        // (World.MonsterFx*), Source the monster (which may be gone already).
        MonsterFx,
        // Source, a monster of a pack (or a wanderer that joined it), noticed Target, a player: the pack's alarm, one
        // after another (World.Packs.cs). The screen puts a mark over its head.
        Alerted,
        // A chest or a cart was opened (World.UsePoi): Source the opener, Amount the thing's index (World.Pois), at it.
        PoiOpened,
        // A shrine blessed a player, or a player rested at a camp: Source the player, Amount the thing's index, at it.
        Blessed,
        // A minecart (World.Travel.cs, 3c): Source the player, Amount the station's index (World.Pois), Target which
        // (World.RailMended, RailSet, RailArrived), at the station.
        Rail,
        // Source, a player, opened the waystone Amount (World.Pois) (Target World.StoneOpened) or came to it from a
        // waypoint (World.StoneUsed), at it.
        Waystone,
        // Source, a player, read a map scrap (consumables.csv effect map): their own map marks the nearest thing to
        // find they have not seen.
        MapRead,
        // The pacing director (World.Director.cs): dust falling off a wall before an ambush comes out of it (Amount
        // World.AmbushDust), or a raid's howl far off (World.RaidHowl), at Position; Source the player it is for.
        Ambush,
        // A trap room (World.Traps.cs), at its chest: its doors fell (Amount World.TrapSprung), a band came
        // (World.TrapWave + its number), it was won (TrapWon) or lost (TrapLost).
        Trap,
        // A dungeon (World.Dungeon.cs, 묶음 5a): Source, a player, began going in at the gate at Position (Amount
        // World.DungeonEntering) or out (DungeonLeaving, DungeonLeavingMenu), came in at its entrance (DungeonEntered), out by
        // its gate (DungeonLeft), got up at its entrance after falling (DungeonRose), was stopped (DungeonBroken), or found
        // every slot of the pocket taken (DungeonFull).
        Dungeon,
        // Source, a player, swapped the weapon in hand for the spare (World.SwapWeapons, Docs/Weapons.md).
        Swapped,
        // A weapon art (World.WeaponArts.cs): Amount is the WeaponArtKind plus ArtPhase * 16, Direction the way it goes,
        // Position where it happens (the player, or an orb's well).
        Art,
        // Source, a boss, strikes in World.CueSeconds (2026-11-28, R1b): the tell of a late blow (boost hold), so the
        // screen holds the wind-up until now and swings in time; or its noto counter was struck and it answers (Amount
        // World.CueCounter). Direction is the way it faces.
        Cue,
        // A boss's rage (2026-11-28, R2): Amount 1 as it starts, 0 as it is spent.
        Rage,
        // Source, a player, used the ultimate Target (its sheet index + 1) toward Direction (World.UseUltimate, Docs/ClassW0.md
        // W0b): the user's screen plays its cut-in, everyone else's only shakes. Its effect comes as a SkillUsed beside it.
        UltimateUsed,
        // Source, a boss whose fight is under way, turned Target away at its fog wall (Docs/BossEncounters.md 2절): only
        // those who stood at its arena when it woke fight it. Their screen shows a short banner.
        BossShut,
        // The stars fell (World.Starfall.cs, Docs/LevelCap60.md LC2): one for each site, at its middle; Amount is how many
        // sites, Target World.FirstStar or World.GreatStar (LC7). Everyone's screen shows a banner.
        Starfall,
        // Target, a player, called the felled boss of the empty place Source (World.BossCall, Docs/BossEncounters.md 5절):
        // Amount CallBegun as its gathering starts, CallRefused with nothing in the bag that calls it.
        BossCall,
        // Source, a player, felt a passive of theirs take hold (World.CuePassive: 광폭화 past another tenth of health
        // lost, 학살 on a kill, 직감 as the aim fills, 덫꾼 as the bag does): Target is its sheet index + 1, Direction where they face. Passives have no slot, so this
        // is how a screen shows their look and plays their sound.
        PassiveCue,
        // A side quest's stage taken or done (World.Quests.cs): Source is the player, Target the quest (index), Amount
        // World.QuestTaken or the stage done + 1, with World.QuestOver for the last.
        Quest,
        // A boss weapon's trait (World.WeaponTraits.cs): Source the player, Amount World.TraitAmount (the trait, the
        // TraitPhase and its size), at Position toward Direction.
        Trait,
        // A player's gun is empty and loads (World.Reload): Amount the ticks it takes.
        Reload,
        // A player's shot whose end is seen (an orb's burst, a wand's star, a gun's splinters, a cannon's shell:
        // World.EndSeen) is over: Source the shot's id, Amount World.SpentAmount (its look and size), Direction the way it
        // flew, at Position. A shot let go against a body is over before any snapshot carries it, and this is all a screen
        // hears of it.
        ShotSpent,
    }

    public readonly struct SimEvent
    {
        public SimEvent(SimEventType type, int source, int target = 0, int amount = 0, bool critical = false, Vec2 direction = default, int cause = 0, Vec2 position = default,
            SkillTag tags = SkillTag.None)
        {
            Tags = tags;
            Type = type;
            Source = source;
            Target = target;
            Amount = amount;
            Critical = critical;
            Direction = direction;
            Cause = cause;
            Position = position;
        }

        public SimEventType Type { get; }
        public int Source { get; }
        public int Target { get; }
        public int Amount { get; }
        public bool Critical { get; }
        public Vec2 Direction { get; }
        // What dealt a hit, for balancing tools; not sent to clients. From a boss: its attack's index + 1 (0 for a
        // roar). From a player: the skill slot + 1, or 0 for the basic attack.
        public int Cause { get; }
        // Only for events that happen somewhere rather than to someone (HasPosition).
        public Vec2 Position { get; }
        // A player's hit: the tags it struck with. Its elements (World.ElementsOf) go to clients, so a body struck by a
        // skill's projectile long after the cast still shows that skill's element.
        public SkillTag Tags { get; }

        // A player's hit that tells its elements to clients (a byte more on the wire).
        public static bool HasElements(SimEventType type) => type == SimEventType.Hit || type == SimEventType.ShotSpent;

        public static bool HasPosition(SimEventType type) =>
            type == SimEventType.Burst || type == SimEventType.Dug || type == SimEventType.Harvested || type == SimEventType.Watered
            || type == SimEventType.Recall || type == SimEventType.Fishing || type == SimEventType.Rift || type == SimEventType.Npc
            || type == SimEventType.LifeLevel || type == SimEventType.Defense || type == SimEventType.TurretShot
            || type == SimEventType.AnimalsPetted || type == SimEventType.Trampled || type == SimEventType.MovedIn
            || type == SimEventType.MonsterFx || type == SimEventType.PoiOpened || type == SimEventType.Blessed
            || type == SimEventType.Ambush || type == SimEventType.Trap || type == SimEventType.Dungeon || type == SimEventType.Art
            || type == SimEventType.Trait || type == SimEventType.ShotSpent;
    }

    public enum BossState : byte
    {
        // Asleep in the middle of its arena until a player walks in.
        Dormant,
        // Moving into range for the attack it has picked.
        Approach,
        // Showing where the attack will land.
        Telegraph,
        Charge,
        Recover,
        // Between phases: unhurt, then a blast around itself.
        Roar,
        // Coming in (2026-11-17, arenas.csv): woken, it takes a moment to rise, come down or walk out before the fight
        // starts. It does not attack and cannot be hurt; the view shows its entrance.
        Enter,
        // Its rage spent (2026-11-28, R2, BossRage): it cowers, open, before it chooses again.
        Spent,
        // It ran into a pillar (BossProp) and stands stunned.
        Stun,
        // R4a (2026-11-28, BossInterlude): it stands back out of reach while the arena tests the players (eggs to
        // break, a legion's charges) until they are done or its time is up.
        Interlude,
        // A finisher named (2026-11-29, Docs/BossFinishers.md 결정): it stands still gathering itself for
        // World.AnnounceSeconds with its name on the screen before its telegraph is laid.
        Announce,
        // One of a pair (EB1, bosses.csv twin) with its health gone while the other still stands: it lies unhurt until its
        // time is up and it rises again (World.BossTwin.cs).
        Down,
        // EB4 N3 (AttackShape.Swarm, World.PlagueMarshal.cs): fallen apart into heaps of rats that bite by themselves; out
        // of reach itself until they come together again, but the heaps can be struck.
        Scatter,
        // A finisher of its is over (2027-01-01, Docs/BossPace.md): worn out, it stands where it is for World.GroggySeconds
        // and does nothing. It takes no more harm than at other times; the time is the opening.
        Groggy,
    }

    public sealed class Boss
    {
        internal Boss(int id, BossDefinition definition, ArenaShape arena)
        {
            Id = id;
            Definition = definition;
            Arena = arena;
            Start = arena.Middle;
            Position = arena.Middle;
            Health = definition.Health;
            MaxHealth = definition.Health;
            Afflictions.FireTaken = definition.Resists.Factor(SkillTag.Fire);
        }

        public Afflictions Afflictions { get; } = new Afflictions();

        public int Id { get; }
        public BossDefinition Definition { get; }
        // The ground it fights on (A1, Docs/BossArenas.md 4절): Home is its middle, ArenaRadius how far it reaches.
        public ArenaShape Arena { get; }
        public Vec2 Home => Arena.Middle;
        // Where it waits asleep and goes back to: its arena's middle, or a twin's place beside the other.
        public Vec2 Start { get; internal set; }

        // ---- A pair (EB1, bosses.csv twin, World.BossTwin.cs) ----
        // The other body, or null for a boss alone. The second (the one the sheet's twin column names) follows the first
        // in everything they share: waking, fighters, phases, the fall and the drops.
        public Boss Twin { get; internal set; }
        public bool IsSecond { get; internal set; }
        // How far awakened it was called (EB6 N19, World.BossAwaken.cs), 0 for as it first was; and whether it uses the
        // attack now: one of its phase and of its awakening.
        public int Awakening { get; internal set; }
        internal bool Uses(BossAttack attack) => attack.InPhase(Phase) && attack.InAwakening(Awakening);
        public Boss Lead => IsSecond && Twin != null ? Twin : this;
        // The tick its last telegraph began; the other body does not start one right on top of it (World.TwinBeat).
        internal long WindUpTick { get; set; } = -1000;
        // How long this fall lasts in all (ticks), for the rising's bar.
        public int DownTicks { get; internal set; }

        // Its fighters (Docs/BossEncounters.md 2절): the players at its arena when it woke, its health counted for them
        // and fixed for the fight. One who walks out stops being one; one who falls moves to Fallen and still shares
        // the win. Nobody else gets through its fog wall. Also where along its round a roaming boss is.
        // A pair's are the first's.
        internal HashSet<int> CountedFor => IsSecond && Twin != null ? Twin.CountedFor : _countedFor;
        internal HashSet<int> Fallen => IsSecond && Twin != null ? Twin.Fallen : _fallen;
        readonly HashSet<int> _countedFor = new HashSet<int>();
        readonly HashSet<int> _fallen = new HashSet<int>();
        public int RoamStep { get; internal set; }
        // Its gimmick while it sleeps (World.BossGimmick, Docs/BossEncounters.md 3절): the step it is on, what of it is
        // done, the next in order of an ordered step, and the foe of a duel standing now. Not saved: from the start
        // again on a load.
        public int GimmickStep { get; internal set; }
        public int GimmickDone { get; internal set; }
        internal int GimmickNext { get; set; } = 1;
        internal int DuelFoe { get; set; }
        // What its patterns measure by: the ground's reach, but no more than PatternReach, so a pattern laid in a wide
        // lair or hall is the size it was made for in the round room (A4: the bots fell to a mother whose webs grew
        // with her tiers). Its ground is still all of Arena.
        public float ArenaRadius => ReachOf(Arena);
        public static float ReachOf(ArenaShape ground) => Math.Min(ground.Span, PatternReach);
        public const float PatternReach = 12;
        public Vec2 Position { get; internal set; }
        public Vec2 Facing { get; internal set; } = new Vec2(0, -1);
        public float Health { get; internal set; }
        // Set when the boss wakes, from how many players are in the game.
        public float MaxHealth { get; internal set; }
        public int Phase { get; internal set; } = 1;
        public BossState State { get; internal set; }
        public int StateTicks { get; internal set; }
        public int TargetId { get; internal set; }
        // Taunted by a player (기사 도발, World.Summoning.cs Taunt): ticks its blows go for them, and who.
        internal int TauntTicks { get; set; }
        internal int TauntBy { get; set; }
        public BossAttack Attack { get; internal set; }
        public bool IsDead => Health <= 0;
        // Out of reach asleep (only its waking starts the fight, Docs/BossEncounters.md 2절), while it roars, and while
        // it is underground or in the air before a burrow or a leap comes down.
        public bool Invulnerable => State == BossState.Dormant || State == BossState.Roar || State == BossState.Enter || State == BossState.Interlude || State == BossState.Down || State == BossState.Scatter || Away || Device?.Flown == true;
        public bool Away => State == BossState.Telegraph && Attack != null && (Attack.GoesAway || Attack.Shape == AttackShape.Clone) || Under;
        // Under the ground for longer than an attack's tell: the vein eater's finisher (World.VeinEater.Ultimates.cs).
        internal bool Under { get; set; }
        // Set back by a wipe in a world that had felled it before (BE5): it goes back to its empty place (World.BossCall).
        internal bool Dismissed { get; set; }

        internal Vec2 ChargeDirection { get; set; }
        // Where its charge set off (a charge that leaves ground lays it along the run, World.EndCharge).
        internal Vec2 ChargeFrom { get; set; }
        internal HashSet<int> ChargeHits { get; } = new HashSet<int>();
        // A spiral's volleys still to fire, the ticks to the next and the turn it has reached (radians).
        internal int VolleysLeft { get; set; }
        internal int VolleyTicks { get; set; }
        // A rain of rocks (BossAttack.Rains): drops still to come, and ticks to the next.
        internal int RainLeft { get; set; }
        internal int RainTicks { get; set; }
        internal float VolleyAngle { get; set; }
        // Where a burst or spiral all the way round will start (World.AimSteps to a turn), settled as its wind-up begins
        // so every screen can show the way the shots will go before they fly (World.BossAim).
        internal int AimStep { get; set; }
        // Just past a roar: the next attack is one the new phase brought (World.Boss.cs, phases).
        internal bool OpensPhase { get; set; }
        // Where a burrow or a leap comes down.
        internal Vec2 LandAt { get; set; }
        // Its finisher under way, judged once the last mark of it has fallen (World.Ultimate.cs).
        internal World.UltimateRun Ultimate { get; set; }
        // A run across the whole arena (EB6 N16): where beyond the rim it comes from.
        internal Vec2 PassFrom { get; set; }
        // A long body's way from the head back (a unit vector, BossDefinition.Floats): it swings after the head.
        public Vec2 BodyWay { get; internal set; }
        // The phase its parts were last grown for (0: none yet), and the tick an isle falls at (-1: none shaking).
        internal int PartsPhase { get; set; }
        internal long IsleFalls { get; set; } = -1;
        // The void devourer's holes, oldest first, how many of its belly's lights are out, and its crossings laid but not
        // yet swum (World.VoidDevourer.Holes.cs).
        internal List<World.DevouredGround> Holes { get; } = new List<World.DevouredGround>();
        internal byte LightsOut { get; set; }
        internal bool HasEaten { get; set; }
        internal List<World.Crossing> Crossings { get; } = new List<World.Crossing>();
        // A beaten attack under way: the beats still to be laid, and where the last ones were (World.BossBeats.cs).
        internal World.BeatScore Score { get; set; }
        // What it brings to the fight of its own (World.BossDevice.cs); once looked for and not found, not again.
        internal World.BossDevice Device { get; set; }
        // Where its dash strikes: where it stands, but for one whose body runs ahead of its blow (World.ShrineSamurai.cs).
        public Vec2 Strikes => State == BossState.Charge && Device?.Strikes is Vec2 at ? at : Position;
        // Where a blow from there meets it (EB8 N24): its middle, but one whose body is many (BossDevice.Bodies) is met at the
        // nearest of them, as far off as its own round body would be from there. Every blow asks here.
        internal Vec2 Meet(Vec2 from) => Device?.Meet(from, Vec2.Zero) ?? Position;
        // A swing: what is ahead first, and nothing held up out of its reach.
        internal Vec2 Meet(Vec2 from, Vec2 facing) => Device?.Meet(from, facing) ?? Position;
        internal Vec2 MeetLine(Vec2 from, Vec2 to) => Device?.MeetLine(from, to) ?? Position;
        // Where it is met by what takes everything inside a shape; nothing if none of it is.
        internal Vec2? MeetIn(Func<Vec2, float, bool> inside, Vec2 from)
        {
            if (Device?.Bodies == null) return inside(Position, Definition.Radius) ? Position : (Vec2?)null;
            var at = Device.Bodies.Where(b => inside(b.At, b.Radius)).OrderBy(b => Vec2.Distance(b.At, from) - b.Radius).Select(b => (Vec2?)b.At).FirstOrDefault();
            return at is Vec2 there ? Meet(there) : at;
        }
        // The rounds a shot stops at.
        public IReadOnlyList<(Vec2 At, float Radius)> Bodies => Device?.Bodies ?? new[] { (Position, Definition.Radius) };
        // Too quick for a snapshot every other tick (BossDevice.Rushing).
        public bool Rushing => !IsDead && Device != null && Device.Rushing;
        internal bool Deviceless { get; set; }
        // The pair of the gate's (World.BossTwin.Marks.cs): their colours on the ground, kept by the first; the slides to come;
        // where they stand about the middle with the cord between them, and which way round they go.
        internal World.TwinTint Tint { get; set; }
        internal List<World.TwinRide> Rides { get; } = new List<World.TwinRide>();
        // Where the plague marshal's banners were broken in the finisher under way.
        internal List<Vec2> Cleansed { get; } = new List<Vec2>();
        internal float CircleAngle { get; set; }
        internal int CircleSide { get; set; } = 1;
        // Where one of the gate twins stands for what the two cut face to face (World.BossTwin.Glass.cs).
        internal Vec2 Stand { get; set; }
        // How much of the cord's length is left between the two as it winds up.
        internal float CordLeft { get; set; } = 1;
        // How far round the two have turned back to back in their finisher.
        internal float VowTurn { get; set; }
        // Which way the one it is after mostly rolls, for a boss that reads it (World.HeroKyle.cs): shown at its blade's tip.
        public RollHabit Habit { get; internal set; }
        // The mirror crown's (EB5, World.LayCrown): how many are still to come, when the next, and of what; what striking the
        // child has healed this showing (World.Soothes).
        internal int CrownsLeft { get; set; }
        internal long CrownTick { get; set; }
        internal BossAttack CrownAttack { get; set; }
        internal int LouHealed { get; set; }
        // Where the old king slides to over his own shadow, from when and till when (World.GlideOver).
        internal Vec2 GlideTo { get; set; }
        internal long GlideStarts { get; set; }
        internal long GlideUntil { get; set; }
        // The dawn's nights (World.LayDawn): how many are still to come, when the next is shown, of what, where the last
        // lantern was, and who has been struck by one already.
        internal int NightsLeft { get; set; }
        internal long NightTick { get; set; }
        internal BossAttack NightAttack { get; set; }
        internal Vec2 NightLight { get; set; }
        // The one before that, in the same dawn.
        internal Vec2? NightBefore { get; set; }
        internal HashSet<int> NightStruck { get; } = new HashSet<int>();
        // Charges still to come after this one (an attack with count runs that many in a row).
        internal int ChargesLeft { get; set; }
        // A blow coming again straight after itself (boost repeat): how many more, and whether the next is due when this
        // rest ends (World.UpdateBoss).
        internal int RepeatsLeft { get; set; }
        // Which run of a repeated blow this is, from 0 (BossAttack.Turn).
        internal int RepeatIndex { get; set; }
        internal bool RepeatNext { get; set; }
        // The black-winged apostle's (EB10, World.FallenApostle.cs): the angles its fans fly at, and whether the charge
        // along what has stuck is due when this rest ends; how far it has run since it last shed a feather; the ticks to
        // the ring after a landing; and the walls of its falling sky: how they lie, the lane they leave, how many are
        // still to come and when the next is due.
        internal List<float> Fans { get; } = new List<float>();
        internal bool LungeNext { get; set; }
        internal float ShedRun { get; set; }
        internal int PlumeTicks { get; set; }
        // Its light and its stuck feathers (World.FallenApostle.Quills.cs): whether it has any, the feathers of the attack
        // under way, which way round the light goes, until when a struck lamp keeps it, when one may be struck again, and
        // how many feathers blows on its guard have left.
        internal bool Plumes => _plumes ??= World.Plumes(Definition);
        bool? _plumes;
        internal List<World.Quill> Quills { get; } = new List<World.Quill>();
        internal int LampSide { get; set; } = 1;
        internal long LampHeld { get; set; }
        internal long LampReady { get; set; }
        internal int GuardPins { get; set; }
        internal Vec2 FallWay { get; set; }
        internal float FallLane { get; set; }
        internal int FallsLeft { get; set; }
        internal long FallNext { get; set; }
        // Coming in for the first time in this world (the whole entrance) or again (the short one).
        public bool EntersAgain { get; internal set; }
        // Ticks into its rush-and-stop gait while it closes in (BossDefinition.Bursts).
        internal int GaitTicks { get; set; }
        // Finishers (2026-11-29, Docs/BossFinishers.md 결정): the tick each was last cast (its announce began), by the
        // sheet's attack; the one cast and not yet over (until it chooses again); and the tick the next is due
        // (World.FinisherEvery, FirstFinisher; -1 until the fight's first choice).
        internal Dictionary<BossAttack, long> FinisherCast { get; } = new Dictionary<BossAttack, long>();
        // Where its last prison's ring of crystals stood (World.LayCageRing), those the players broke left out: while any is
        // left its constellation may follow, though the crystals have gone of themselves by then (World.Prepared).
        internal List<Vec2> CageSpots { get; } = new List<Vec2>();
        internal BossAttack FinisherOn { get; set; }
        internal long FinisherNext { get; set; } = -1;
        // How far the blow under way has carried it at a dash, where it stood a tick ago, and the tick until which it
        // stands after the blow (World.NoteRest).
        internal float Dashed { get; set; }
        internal Vec2 WasAt { get; set; }
        internal long RestsUntil { get; set; }
        // A late blow still to give its tell (SimEventType.Cue) as it comes within World.CueSeconds.
        internal bool Cues { get; set; }
        // A catching mound (BossAttack.Catches) has come under its target and stopped.
        internal bool Caught { get; set; }
        // R2b: the tick the first pillar-raising circle of this fight was laid (it harms no one), -1 before.
        internal long PillarTaughtTick { get; set; } = -1;
        // R2b: where round the arena's edge (radians from its middle) its wall run comes out next (AttackShape.Orbit).
        internal float OrbitAngle { get; set; }
        // R2b: the vein it runs to eat (AttackShape.Eat), 0 for none.
        internal int EatVein { get; set; }
        // Its noto counter was struck and it is answering (World.Counter).
        public bool Countered { get; internal set; }

        // ---- R2 (2026-11-28): rage and the ground ----
        // Ticks of rage left (BossRage); its hurt toward the next; whether it cowers once the attack it is on is done.
        public int RageTicks { get; internal set; }
        public bool Raging => RageTicks > 0;
        internal float RageHurt { get; set; }
        internal bool SpendNext { get; set; }
        // The tick its first ground of the fight was laid (harmless, Docs/BossRedesign.md 4.2); -1 before any.
        internal long TaughtTick { get; set; } = -1;
        // The tick its edge came (World.EdgeGraceSeconds), or -1.
        internal long EdgeTick { get; set; } = -1;
        // N8 (World.BossBelt.cs): which way its moving floor runs (1 counterclockwise, -1 clockwise, 0 still), and the
        // tick it moves again after it stood (its turning over).
        internal int BeltWay { get; set; } = 1;
        internal long BeltFrom { get; set; }
        // EB3 (World.RoyalColossus.cs): its bared heart: the hurt it has taken since the tick its window began.
        internal float ClockHeat { get; set; }
        internal long ClockTick { get; set; }
        // The hour its hands last met at (1 to 12; 0 before its clock is set), and the ticks its hands last set off on a beat
        // and next will.
        internal int ClockHour { get; set; }
        internal long ClockStep { get; set; }
        internal long ClockNext { get; set; }
        // The tick time goes on again; the tick from which its hands' next meeting may be marked.
        internal long StillUntil { get; set; }
        internal long MeetTick { get; set; }
        // EB4 (World.PlagueMarshal.cs): its heaps while it is scattered, how many real ones there were and how many are
        // broken, ticks they stand still and to the next blow of any, and whether and where they run together.
        internal List<RatHeap> Heaps { get; } = new List<RatHeap>();
        internal int HeapsMade { get; set; }
        internal int HeapsLost { get; set; }
        internal int HeapsHushed { get; set; }
        internal float HeapsTurn { get; set; }
        internal bool HeapsGather { get; set; }
        internal Vec2 HeapsAt { get; set; }
        // Struck this much since it last ran off as rats, and the ticks left of such a run (to HeapsAt).
        internal float Frayed { get; set; }
        internal int FrayTicks { get; set; }
        // What its fight has done to the ground (World.PlagueMarshal.cs); null while it is as it was.
        public BossFloor Floor { get; internal set; }

        // ---- R4a (2026-11-28): the interlude ----
        // Its interlude comes when this roar ends (BossInterlude); its legion's charges still to come and the ticks to
        // the next.
        internal bool InterludeNext { get; set; }
        internal int ChargesToCome { get; set; }
        internal int ChargeTicks { get; set; }

        // ---- R4b (2026-11-28): images, the rewind ----
        // Where it and its images will form (AttackShape.Clone, laid as it winds up) and which of them is its own.
        internal List<Vec2> CloneSpots { get; } = new List<Vec2>();
        internal int CloneSelf { get; set; }
        // Where it stood last tick (its images take the same step, World.WalkClones).
        internal Vec2 LastPosition { get; set; }
        // Its blasts that have landed lately (World.EchoSeconds), for its rewind.
        internal List<Echo> Echoes { get; } = new List<Echo>();

        // ---- Finisher review B (2026-11-29) ----
        // A charge's runs planned as it winds up (boost recall) and how many of them it has shown.
        internal List<(Vec2 From, Vec2 Way)> RecallRuns { get; } = new List<(Vec2, Vec2)>();
        internal int RecallShown { get; set; }
        // Ticks to its next herald (boost heralds), and its procession: who throws next (0 the boss, then its heralds by
        // id) and at what tick.
        internal int HeraldTicks { get; set; }
        // Ticks to its next puddle seeping up (boost seep, finisher review 3).
        internal int SeepTicks { get; set; }
        // How many times a finisher's telegraph was laid over a plain blow's marks still to land, or the other way
        // round (finisher review 3: none while World.KeepClear).
        internal int MarkOverlaps { get; set; }
        // Finisher review 4: the last tick a finisher of its was still named, being laid, or had anything of it to come; it is
        // groggy from there (World.GroggySeconds). Breathing: a finisher has been on since the last plain telegraph, so the
        // next one's wait is counted (Breaths, seconds, for the sandbox).
        internal long FinisherLanded { get; set; } = -1;
        internal bool Breathing { get; set; }
        internal List<float> Breaths { get; } = new List<float>();
        // The other way round: the last tick a plain blow was being laid or had marks to land, and the seconds from it
        // to each finisher's telegraph (Leads) and name (NameLeads), for the sandbox.
        internal long PlainLanded { get; set; } = -1;
        internal List<float> Leads { get; } = new List<float>();
        internal List<float> NameLeads { get; } = new List<float>();
        internal List<int> Throwers { get; } = new List<int>();
        internal int ThrowsMade { get; set; }
        internal long ThrowFrom { get; set; }
    }

    // A blast of a boss's that landed (R4b, the void lord's rewind lays it again).
    internal readonly struct Echo
    {
        public Echo(HazardShape shape, Vec2 position, Vec2 direction, float size, float width, int damage, long tick)
        {
            Shape = shape;
            Position = position;
            Direction = direction;
            Size = size;
            Width = width;
            Damage = damage;
            Tick = tick;
        }

        public HazardShape Shape { get; }
        public Vec2 Position { get; }
        public Vec2 Direction { get; }
        public float Size { get; }
        public float Width { get; }
        public int Damage { get; }
        public long Tick { get; }
    }

    // Something standing in a boss's arena (2026-11-28, R2, PropKind): a vent, a pillar, a vein. MaxHealth 0 cannot be
    // broken.
    public sealed class BossProp
    {
        internal BossProp(int id, int owner, PropKind kind, Vec2 position, float radius, float health, long until = -1)
        {
            Until = until;
            Id = id;
            Owner = owner;
            Kind = kind;
            Position = position;
            Radius = radius;
            Health = health;
            MaxHealth = health;
        }

        public int Id { get; }
        public int Owner { get; }
        public PropKind Kind { get; }
        // A mirror image walks as its boss walks (R4b); the rest stand.
        public Vec2 Position { get; internal set; }
        public float Radius { get; }
        public float Health { get; internal set; }
        public float MaxHealth { get; }
        public bool Breakable => MaxHealth > 0 && !Hidden;
        // Out of reach with its boss (EB6: the parts of one gone into the void).
        internal bool Hidden { get; set; }
        // A part of a body in parts (PropKind.Limb): broken for good; within a blow's reach or laid open now.
        public bool Broken { get; internal set; }
        public bool Bared { get; internal set; }
        public bool Flying { get; internal set; }
        // The tick it crumbles at (a pillar an attack raised, PoolKind.Pillar); -1 while it stands for the phase.
        public long Until { get; internal set; }
        // Stands while its boss sleeps; all broken, the boss wakes (A3, arenas.csv wake Trigger).
        public bool Wakes { get; internal set; }
        // A gimmick's (World.BossGimmick): lit (a plate stepped on, a lamp kindled, a bell rung), its place in the order
        // of an ordered step (1 up; 0 for none), and who is kindling it by hand since when.
        public bool Lit { get; internal set; }
        public int Order { get; internal set; }
        internal int KindledBy { get; set; }
        internal long KindleTick { get; set; }
        // How many stains this cap has kept off someone (World.PlagueMarshal.cs).
        internal int Worn { get; set; }
        // A plate stood on last tick: it lights only as one steps onto it, not while one stays (out of turn, it would
        // put the step out again every tick).
        internal bool Pressed { get; set; }
        // An interlude's (R4a: an egg to break, the banner that ends it), taken away when the interlude ends.
        public bool Interlude { get; internal set; }
        // A herald of the crown wraith's (finisher review B, World.Heralds): an image that stands until broken and throws
        // a lance in its procession.
        public bool Herald { get; internal set; }
    }

    public enum HazardShape : byte
    {
        Circle,
        Cone,
        Line,
        // From Width (the safe middle) out to Size.
        Ring,
        // A circle whose damage is shared among the players in it.
        Share,
        // What a circle left behind (2026-11-13, PoolKind): a web that snares whoever is in it, a pool of venom that
        // hurts whoever stands in it, each until its ResolveTick, when it is simply gone.
        Web,
        Venom,
        // What a monster's attack leaves (2026-11-21, MonsterPool): fire burns whoever stands in it, ice chills them,
        // spores hurt like venom, sand slows like a web.
        Fire,
        Ice,
        Spore,
        Sand,
        // A cloud that fills the monsters in it and does nothing to players (MonsterTraitKind.Deathcloud).
        Balm,
        // A circle that drags the players in it toward its middle at Width tiles a second until it bursts.
        Pull,
        // A trap: a circle that waits, and goes off early when someone steps into it once it is armed.
        Mine,
        // A boss's ground (2026-11-28, R2, PoolKind): lava, shallow water, a crack, cooled rock. A circle of Size, or
        // with Width a strip Size long and Width across from Position along Direction.
        Lava,
        Water,
        Crack,
        Rock,
        // R3 (2026-11-28, Docs/BossRedesign.md 7.1 T4·T7): a boss's sand pit, ground that drags whoever is in it toward
        // its middle at World.PitPull and bites at its very middle (World.PitCore); a circle that pushes whoever is in
        // it out from its middle at Width tiles a second until it lands (the opposite of Pull); a thread from Position
        // (the boss, or a player) along Direction for Size to the player it holds, Width the cuts it has left
        // (World.Threads); a wall of water that runs Size along Direction from StartTick to ResolveTick across the
        // whole arena, with a gap Width wide where Position's line crosses it (World.Waves).
        Pit,
        Push,
        Tether,
        Wave,
        // R4b (2026-11-28, the void lord's star maze): a ring from Width out to Size, all but a gap of World.MazeGap
        // degrees round Direction.
        Maze,
        // EB1 (a pair's joint attack, AttackShape.Cord): a cord from Position along Direction, Size long and Width across,
        // that goes with the two bodies it runs between; whoever touches it is hurt (World.WorkCord).
        Cord,
        // N4 (AttackShape.Sweep): a line from Position along Direction, Size long and Width wide, that turns about its
        // start; it strikes whoever it touches on its way (World.WorkSweep) and is gone at its ResolveTick.
        Sweep,
        // N8 (Docs/EndgameBosses.md): a moving floor, a ring from Width out to Size that carries whoever stands on it
        // round its middle, counterclockwise with Direction's X above nought, else clockwise (World.BeltStep).
        Belt,
        // A crescent (the shrine samurai's cuts): of a ring from Width out to Size, only the World.ArcSpan degrees round
        // Direction. Position is the middle of the ring it is cut from.
        Arc,
        // The plague marshal's own two (PlagueShapes): a pack that pours Size along Direction, parting in two and running
        // together again, Width across at its widest; and a stain round Position, out to Width in its bays and Size at the
        // tips of its fingers, Direction the seed of its outline.
        Herd,
        Blot,
    }

    // A marked area that hurts every player inside it when ResolveTick comes. Zero damage marks a charge's path.
    public sealed class Hazard
    {
        public Hazard(int id, int source, int cause, HazardShape shape, Vec2 position, Vec2 direction, float size, float width, int damage, long startTick, long resolveTick)
        {
            Id = id;
            Source = source;
            Cause = cause;
            Shape = shape;
            Position = position;
            Direction = direction;
            Size = size;
            Width = width;
            Damage = damage;
            StartTick = startTick;
            ResolveTick = resolveTick;
        }

        public int Id { get; }
        public int Source { get; }
        public int Cause { get; }
        public HazardShape Shape { get; }
        // Centre of a circle, or where a cone or line starts.
        public Vec2 Position { get; internal set; }
        public Vec2 Direction { get; internal set; }
        // Circle radius, a ring's outer radius, or cone and line length.
        public float Size { get; internal set; }
        // Cone angle in degrees, line width, or a ring's inner (safe) radius.
        public float Width { get; internal set; }
        // A thread's (HazardShape.Tether, R3): the player it holds, the player at its other end (0: the boss, Source),
        // and from when it may snap. A wall's (Wave): the players it has struck on its way.
        internal int BoundId { get; set; }
        internal int AnchorId { get; set; }
        internal long SnapsFrom { get; set; }
        internal HashSet<int> Struck { get; } = new HashSet<int>();
        public int Damage { get; internal set; }
        public long StartTick { get; }
        public long ResolveTick { get; internal set; }
        // A monster's own (2026-11-21): drawn from the monster's state on the screen, so it is not sent (Attached); what
        // its hit does besides damage; what it leaves behind and for how long; and for a trap, the tick it is armed.
        public bool Attached { get; internal set; }
        internal HitEffect Effect { get; set; }
        internal float EffectAmount { get; set; }
        internal MonsterPool Leaves { get; set; }
        internal float LeavesSeconds { get; set; }
        internal float LeavesRadius { get; set; }
        public long ArmTick { get; internal set; }
        // A boss's blow that hurts by how near one stands (AttackWarning.Near or Far, World.FalloffShare); Marked for
        // the rest.
        internal AttackWarning Falloff { get; set; }
        // Ground marked as the place to stand, not to leave (AttackWarning.Safe): harmless.
        public bool Safe { get; internal set; }
        // A flood's bolt or puddle flash, grown once for the water (World.Conduct, finisher review 2).
        public bool Flooded { get; internal set; }
        // A crystal of a prison rises where this lands (World.RaiseCage, finisher review 2).
        public bool RaisesCrystal { get; internal set; }
        // A burst of the crystal at this spot in order (AttackShape.Order): gone with it if the crystal is broken first.
        public int OfProp { get; internal set; }
        // EB10 (World.FallenApostle.cs): the lamp this puts out as it lands (0: none), the ticks after it lands that the
        // ground on both its sides bursts (0: it does not), and how near a lit lamp one is spared by it (0: by none).
        internal int Snuffs { get; set; }
        internal int SplitTicks { get; set; }
        internal float LampReach { get; set; }
        // Its feathers (World.FallenApostle.Quills.cs): 1 where it lands leaves them stuck, 2 some of them white, 3 shed
        // beside the way it flew; the one this line calls back, or this shade lies behind; and whether it spares by a
        // feather's shade from LightAt instead of by a lamp.
        internal byte Pins { get; set; }
        internal int Draws { get; set; }
        internal bool InShade { get; set; }
        // Ground of this colour spares whoever stands on it (World.BossTwin.Marks.cs, BossFloor); Clean for none does.
        internal byte SparedOn { get; set; }
        // A shaking of the floor: it spares whoever stands up on a fallen pillar (World.CaveWarden.Lying.cs).
        internal bool SparesLying { get; set; }
        // The plague marshal's finishers (World.PlagueMarshal.Ultimates.cs): it stops short of his sound caps; the bloom,
        // of the ground his broken banners left clean.
        public bool CapsSpare { get; internal set; }
        internal bool Blooms { get; set; }
        // Laid to be stood on once it has landed: it colours only what it strikes for certain, so no one waits it out at
        // its edge.
        internal bool Shelters { get; set; }
        // 0 for a boss's; for a monster's, the attack shape that laid it plus one, or DeathFlash (what the wire
        // carries in place of the cause, HazardState.MonsterShape).
        public byte Mark { get; internal set; }
        public const byte DeathFlash = 100;
        // An icicle falling in the ice cave's halls (World.UpdateIcicles, B2): drawn as a thing coming down, with its
        // shadow on the floor, in the cold's colours.
        public const byte Icicle = 101;
        // A steam vent of the lava fields about to burst (World.UpdateVents, 묶음 B4b): drawn as the vent hissing and
        // glowing under a thin red rim, then a column of steam, in the fire's colours.
        public const byte Steam = 102;
        // The web whose burst this marks (AttackShape.Pluck), taken away when it lands; 0 for none.
        public int Plucks { get; internal set; }
        // Marks of one blow laid together (a rift's arms and its band, finisher review 3): whoever stands in two of
        // them is struck once. 0 for none.
        internal int Group { get; set; }
        // A web or a pool of venom: it does its work while it lies there, and nothing when its time is up.
        public bool Lingers => Shape == HazardShape.Web || Shape == HazardShape.Venom || Shape == HazardShape.Fire || Shape == HazardShape.Ice
            || Shape == HazardShape.Spore || Shape == HazardShape.Sand || Shape == HazardShape.Balm || Shape == HazardShape.Tether || Shape == HazardShape.Cord || IsGround;

        // A boss's lava, water, crack or cooled rock (R2).
        public bool IsGround => Shape == HazardShape.Lava || Shape == HazardShape.Water || Shape == HazardShape.Crack || Shape == HazardShape.Rock || Shape == HazardShape.Pit;

        // A pair's cord (HazardShape.Cord): the tick from which it may bite each player again.
        internal Dictionary<int, long> Bites { get; } = new Dictionary<int, long>();

        // The last blast of a trail that leaves ground: the strip runs from here to where it lands (World.LeavePool).
        internal Vec2? StripFrom { get; set; }
        // A blast that spares whoever stands on cooled rock (AttackShape.Refuge).
        public bool Spares { get; internal set; }
        // How many of those it catches are swallowed whole (AttackShape.Swallow, EB6), 0 for the rest.
        internal int Swallows { get; set; }
        // What it does to the ground as it lands (the void devourer's, World.Eaten, World.Given), 0 for nothing.
        internal byte Ground { get; set; }
        // A blast that spares whoever a pillar of its boss's shields from its middle (AttackShape.Cover, R2b).
        public bool Shades { get; internal set; }
        // A finisher's wall of water (F3, the ghost cavalry's ranks): one it strikes, its sister walls pass by.
        public bool Once { get; internal set; }
        // A stroke that cuts down every pillar of its boss's in its way (AttackShape.Flash).
        public bool Fells { get; internal set; }
        // R4a (T8): its place in a sequence that lands one after another (AttackShape.Order, Bands), from 1; 0 for none.
        public int Order { get; internal set; }
        // Which beat of its attack laid it (BossBeat.Index), 0 for none.
        public byte Beat { get; internal set; }
        // R4a (AttackShape.Mark): the player it follows until LockTick, 0 for none.
        internal int Follows { get; set; }
        internal long LockTick { get; set; }
        // EB5: it follows across the arena's middle from its player; the player a shadow's swing spares (its owner); a
        // lantern's light the whole-arena blast spares whoever stands in.
        public bool Mirrored { get; internal set; }
        public int Sparing { get; internal set; }
        internal Vec2 LightAt { get; set; }
        internal float LightRadius { get; set; }
        // One wave of the dawn's night.
        internal bool Night { get; set; }
        internal bool Lights(Vec2 at) => LightRadius > 0 && Vec2.Distance(at, LightAt) <= LightRadius;
        // R4b: a blast laid again by a rewind (not itself kept to be laid again); a ring of the star maze that has fallen
        // and burns on, landing again every World.MazeBurn until the interlude ends.
        public bool Echo { get; internal set; }
        public bool Burning { get; internal set; }
        // A drag that turns over (BossAttack.PullThen): the speed of the one that comes when this one ends (more than
        // nothing pulls, less pushes), and when that one ends. 0 for none.
        internal float FlipSpeed { get; set; }
        internal long FlipUntil { get; set; }

        // N4 (HazardShape.Sweep): harmless until LiveTick (its wind-up); how fast it turns now (degrees a second); the
        // tick its speed changes to NextRate, -1 for none (the wind-up's end, or the end of the shake before it turns
        // back); held still by whoever stands on its plate (N7), and its number among its boss's, from 1 (the plate's
        // Order); and when each player may be struck by it again.
        public long LiveTick { get; internal set; }
        public float Rate { get; internal set; }
        public long RateTick { get; internal set; } = -1;
        public float NextRate { get; internal set; }
        public bool Held { get; internal set; }
        public int Hand { get; internal set; }
        internal Dictionary<int, long> StruckUntil { get; set; }

        // Whether a circle of the given radius at point touches the area.
        public bool Contains(Vec2 point, float radius)
        {
            var offset = point - Position;
            float distance = offset.Length;
            switch (Shape)
            {
                case HazardShape.Circle:
                case HazardShape.Share:
                case HazardShape.Pull:
                case HazardShape.Push:
                case HazardShape.Mine:
                    return distance <= Size + radius;
                // A thread is in no one's way, and a wall is only where it has got to (World.WaveFront).
                case HazardShape.Tether:
                case HazardShape.Wave:
                case HazardShape.Cord:
                    return false;
                case HazardShape.Web:
                case HazardShape.Venom:
                case HazardShape.Fire:
                case HazardShape.Ice:
                case HazardShape.Spore:
                case HazardShape.Sand:
                case HazardShape.Balm:
                    // A pool takes whoever's feet are in it, not whoever brushes its edge.
                    return distance <= Size;
                case HazardShape.Lava:
                case HazardShape.Water:
                case HazardShape.Crack:
                case HazardShape.Rock:
                case HazardShape.Pit:
                    if (Width <= 0) return distance <= Size;
                    float run = Vec2.Dot(offset, Direction);
                    return run >= 0 && run <= Size && MathF.Abs(offset.X * Direction.Y - offset.Y * Direction.X) <= Width / 2;
                case HazardShape.Belt:
                    // A floor takes whoever's feet are on it.
                    return distance <= Size && distance >= Width;
                case HazardShape.Ring:
                    return distance <= Size + radius && distance >= Width - radius;
                case HazardShape.Maze:
                    if (distance > Size + radius || distance < Width - radius) return false;
                    // In the gap (with the whole of the circle inside it) is safe.
                    if (distance < 1e-4f) return true;
                    float off = MathF.Acos(Math.Clamp(Vec2.Dot(offset / distance, Direction), -1, 1)) * 180 / MathF.PI;
                    return off > World.MazeGap / 2 - MathF.Asin(Math.Min(1, radius / distance)) * 180 / MathF.PI;
                case HazardShape.Arc:
                    if (distance > Size + radius || distance < Width - radius) return false;
                    if (distance < 1e-4f) return true;
                    float from = MathF.Acos(Math.Clamp(Vec2.Dot(offset / distance, Direction), -1, 1)) * 180 / MathF.PI;
                    return from <= World.ArcSpan / 2 + MathF.Asin(Math.Min(1, radius / distance)) * 180 / MathF.PI;
                case HazardShape.Cone:
                    if (distance > Size + radius) return false;
                    return distance < 1e-4f || Vec2.Dot(offset / distance, Direction) >= MathF.Cos(Width * 0.5f * MathF.PI / 180f);
                case HazardShape.Herd:
                    return PlagueShapes.OffHerd(Vec2.Dot(offset, Direction), offset.Y * Direction.X - offset.X * Direction.Y, Size, Width) <= radius;
                case HazardShape.Blot:
                    return PlagueShapes.OffBlot(offset, Direction, Size, Width) <= radius;
                default:
                    float along = Vec2.Dot(offset, Direction);
                    float across = MathF.Abs(offset.X * Direction.Y - offset.Y * Direction.X);
                    return along >= -radius && along <= Size + radius && across <= Width / 2 + radius;
            }
        }
    }

    // An item or a rune lying on the floor. Players pick it up by walking over it once ReadyTick has passed.
    public sealed class GroundLoot
    {
        internal GroundLoot(
            int id,
            Vec2 position,
            Item item,
            RuneDefinition rune,
            long readyTick,
            long expireTick,
            ConsumableDefinition consumable = null,
            MaterialDefinition material = null)
        {
            Id = id;
            Position = position;
            Item = item;
            Rune = rune;
            Consumable = consumable;
            Material = material;
            ReadyTick = readyTick;
            ExpireTick = expireTick;
        }

        public int Id { get; }
        public Vec2 Position { get; }
        // Exactly one of these is set.
        public Item Item { get; }
        public RuneDefinition Rune { get; }
        public ConsumableDefinition Consumable { get; }
        public MaterialDefinition Material { get; }
        public long ReadyTick { get; }
        public long ExpireTick { get; }
        // Whose it is (2026-11-09, 0 for anyone's) and until when: a boss's drops are each fighter's own for good, a
        // monster's are its killer's for a while. Only the owner sees and picks it up till then.
        internal int Owner { get; set; }
        internal long OwnedUntil { get; set; }
        // How many of the material lie there (coins come in heaps).
        internal int Count { get; set; } = 1;

        public bool For(int playerId, long tick) => Owner == 0 || Owner == playerId || tick >= OwnedUntil;
    }

    // A boss's projectile hurts players. A player's (Friendly) flies through players and stops at the first enemy;
    // a skill's bursts there.
    // A thing being made by hand (World.StartCrafting): the recipe, how many more after this one, and the ticks done
    // of this one out of how many it takes.
    public sealed class CraftJob
    {
        internal CraftJob(Recipe recipe, int left, int ticks)
        {
            Recipe = recipe;
            Left = left;
            Ticks = Math.Max(1, ticks);
        }

        public Recipe Recipe { get; }
        public int Left { get; internal set; }
        public int Done { get; internal set; }
        public int Ticks { get; }
        public float Progress => (float)Done / Ticks;
    }

    public sealed class Projectile
    {
        internal Projectile(
            int id,
            int source,
            int cause,
            Vec2 position,
            Vec2 velocity,
            float radius,
            float damage,
            int ticks,
            bool friendly = false,
            SkillTag tags = SkillTag.None,
            SkillDefinition skill = null,
            bool critical = false,
            float more = 1)
        {
            More = more;
            Id = id;
            Source = source;
            Cause = cause;
            Position = position;
            Velocity = velocity;
            Radius = radius;
            Damage = damage;
            RemainingTicks = ticks;
            Friendly = friendly;
            Tags = tags;
            Skill = skill;
            Critical = critical;
        }

        public int Id { get; }
        public int Source { get; }
        // Which of the boss's attacks fired it (its index + 1), or which of the player's skill slots (-1 for a basic
        // attack).
        public int Cause { get; }
        public Vec2 Position { get; internal set; }
        // Tiles per second. A bouncing or returning shot's changes on the way (2026-11-21).
        public Vec2 Velocity { get; internal set; }
        // A monster's: how many more walls it comes off; and for one that comes back, the ticks until it turns (0 for
        // one that does not, -1 once it has turned) and the pause left at the turn.
        internal int BouncesLeft { get; set; }
        internal int TurnTicks { get; set; }
        internal int PauseTicks { get; set; }
        internal float Pace { get; set; }
        // How many times it has come off crystal (World.Glance, B3b), and whether a prism's shot has broken into three.
        internal int Glanced { get; set; }
        internal bool Refracted { get; set; }
        // 갈래 화살: it has split (or is one of the split).
        internal bool Split { get; set; }
        // 추적 화살: the monster it follows. 도탄: monsters it still leaps on to, and how many more times it may come back to one.
        internal int Quarry { get; set; }
        internal int Hops { get; set; }
        internal int Backs { get; set; }
        // One of the apostle's feathers (EB10, N31): the ticks it stays stuck once its flight is over, and whether it is.
        internal int Sticks { get; set; }
        public bool Stuck { get; internal set; }
        // What its hit does besides damage (MonsterAttack.Effect).
        internal HitEffect Effect { get; set; }
        internal float EffectAmount { get; set; }
        public float Radius { get; }
        // Before armor. A player's projectile rolls its damage and crit when it is fired; one that goes through
        // monsters (SkillSupports.Pierces) is softer after each.
        public float Damage { get; internal set; }
        // How many more monsters it goes on through, and those it has gone through.
        internal int PiercesLeft { get; set; }
        internal HashSet<int> Pierced { get; } = new HashSet<int>();
        // A basic attack's: how wide it bursts where it stops (an orb's, Docs/Weapons.md); 0 for only what it touches.
        public float Burst { get; internal set; }
        // A basic attack's: how far what it hits is pushed (1 the usual; a cannon's shell more).
        internal float Push { get; set; } = 1;
        // It struck something already, so a boss weapon's trait that comes once an attack is spent (World.WeaponTraits.cs).
        internal bool Struck { get; set; }
        // A basic attack's look on the screen (BasicAttack.Look).
        public ShotLook Look { get; internal set; }
        public bool Friendly { get; }
        // A player's: the tags it hits with, buffs included.
        public SkillTag Tags { get; }
        // The skill that fired it, or null for a basic attack or a boss's.
        public SkillDefinition Skill { get; }
        public bool Critical { get; }
        // A basic attack's: how much harder than a plain one it hits (a finisher's), for the elements it adds.
        public float More { get; }
        internal int RemainingTicks { get; set; }
        // 번개 구: ticks to its next strike, and to where it stops (멈춘 구; 0 when it does not).
        internal int Beat { get; set; }
        internal int StopIn { get; set; }
        // 방패 던지기's shield: steered by the knight's code instead of flying straight (World.FlyShield).
        internal World.ShieldFlight Shield { get; set; }
    }
}
