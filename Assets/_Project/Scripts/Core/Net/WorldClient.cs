using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Game.Core
{
    public enum ClientStatus
    {
        Joining,
        Playing,
        Refused,
    }

    // What the screen draws for one entity, already interpolated.
    public readonly struct EntityView
    {
        public EntityView(
            int id,
            EntityKind kind,
            MonsterDefinition monster,
            BossDefinition boss,
            string name,
            Vec2 position,
            Vec2 facing,
            float health,
            float maxHealth,
            byte state,
            int phase,
            ItemBase dropBase = null,
            RuneDefinition dropRune = null,
            ConsumableDefinition dropConsumable = null,
            MaterialDefinition dropMaterial = null,
            ItemBase weapon = null,
            SkillDefinition skill = null,
            int elite = 0,
            uint look = 0,
            int aim = 0,
            ushort flags = 0,
            ItemBase shield = null)
        {
            Raging = kind == EntityKind.Boss && (flags & BossFlags.Raging) != 0;
            BurnStacks = kind == EntityKind.Monster || kind == EntityKind.Boss ? BossFlags.StacksOf(flags) : 0;
            Shocked = (kind == EntityKind.Monster || kind == EntityKind.Boss) && (flags & BossFlags.Shocked) != 0;
            Paralyzed = (kind == EntityKind.Monster || kind == EntityKind.Boss) && (flags & BossFlags.Paralyzed) != 0;
            Marked = (kind == EntityKind.Monster || kind == EntityKind.Boss) && (flags & BossFlags.Marked) != 0;
            Daunted = (kind == EntityKind.Monster || kind == EntityKind.Boss) && (flags & BossFlags.Daunted) != 0;
            bool foe = kind == EntityKind.Monster || kind == EntityKind.Boss;
            Weakened = foe && (flags & BossFlags.Weakened) != 0;
            Lit = foe && (flags & BossFlags.Lit) != 0;
            VenomStacks = foe ? BossFlags.VenomOf(flags) : 0;
            HolyShielded = kind == EntityKind.Player && (flags & PlayerFlags.HolyShield) != 0;
            Angel = kind == EntityKind.Player && (flags & PlayerFlags.Angel) != 0;
            Graced = kind == EntityKind.Player && (flags & PlayerFlags.Blessed) != 0;
            Hidden = kind == EntityKind.Player && (flags & PlayerFlags.Hidden) != 0;
            Swallowed = kind == EntityKind.Player && (flags & PlayerFlags.Swallowed) != 0;
            Form = kind == EntityKind.Player ? PlayerFlags.FormOf((byte)flags) : (byte)0;
            Enchant = kind == EntityKind.Player ? PlayerFlags.EnchantOf(flags) : SkillTag.None;
            Aim = aim;
            Look = kind == EntityKind.Player ? CharacterLook.Unpack(look) : default;
            Elite = kind == EntityKind.Monster ? (EliteRank)((elite >> 8) & World.EliteRankMask) : EliteRank.None;
            Awakening = kind == EntityKind.Boss ? elite & 0xFF : 0;
            AwakeningsOpen = kind == EntityKind.Boss ? elite >> 8 : 0;
            FromBoss = kind == EntityKind.Monster && (elite & World.EliteFromBossBit) != 0;
            Affixes = kind == EntityKind.Monster ? (RiftAffix)(elite & 0xFF) : RiftAffix.None;
            Weapon = weapon;
            Shield = shield;
            Skill = skill;
            Id = id;
            Kind = kind;
            Monster = monster;
            Boss = boss;
            Name = name;
            Position = position;
            Facing = facing;
            Health = health;
            MaxHealth = maxHealth;
            State = state;
            // A boss's phase carries the attack it is on above it (World.BossPhaseField).
            // A monster's carries its rift mark, and above it the attack it is on (World.EnemyPhaseField).
            Phase = kind == EntityKind.Boss ? phase & World.BossPhaseMask : kind == EntityKind.Monster ? phase & World.EnemyRiftMask : phase & Protocol.PhaseMask;
            int attack = kind == EntityKind.Monster && monster != null ? (phase & Protocol.PhaseMask) >> World.EnemyAttackShift : 0;
            MonsterAttack = attack >= 1 && attack <= monster.Attacks.Count ? monster.Attacks[attack - 1] : null;
            bool entering = kind == EntityKind.Boss && (BossState)(state & 0x0F) == BossState.Enter;
            // A sleeping boss carries no attack: the field says instead whether it is a felled boss's empty place (BE5).
            bool sleeping = kind == EntityKind.Boss && (BossState)(state & 0x0F) == BossState.Dormant;
            int away = sleeping ? (phase & Protocol.PhaseMask) >> World.BossAttackShift : 0;
            BossAway = away == World.CallAway || away == World.CallGathering;
            BossCalling = away == World.CallGathering;
            BossAttack = kind == EntityKind.Boss && boss != null && !entering && !sleeping ? AttackAt(boss, (phase & Protocol.PhaseMask) >> World.BossAttackShift)?.ForPhase(Phase) : null;
            EntersAgain = entering && (phase & Protocol.PhaseMask) >> World.BossAttackShift == World.EntranceAgain;
            Status = (byte)(phase >> 6);
            DropBase = dropBase;
            DropRune = dropRune;
            DropConsumable = dropConsumable;
            DropMaterial = dropMaterial;
        }

        public int Id { get; }
        public EntityKind Kind { get; }
        // Where its shots will go, as the host says before they fly (EntityState.Aim).
        public int Aim { get; }
        // A boss winding up a burst or a spiral all the way round: the angle its first shot leaves at (radians).
        public bool AimsRound => Kind == EntityKind.Boss && Aim > 0 && BossState != BossState.Down && Boss?.ReadsHabits != true;
        // A boss that reads the way you roll: which way it has seen most (EB2, World.BossAim).
        public RollHabit Habit => Kind == EntityKind.Boss && Boss != null && Boss.ReadsHabits && BossState != BossState.Down && Aim >= (int)RollHabit.Toward && Aim <= (int)RollHabit.Right ? (RollHabit)Aim : RollHabit.None;
        public float AimAngle => World.AimAngle(Aim - 1);
        // One of a pair that is down (EB1): the seconds until it rises.
        public float DownSeconds => Kind == EntityKind.Boss && BossState == BossState.Down ? Aim * World.TickSeconds : 0;
        // A monster about to loose single shots: the player they are aimed at (0 for none).
        public int AimTarget => Kind == EntityKind.Monster ? Aim : 0;
        public bool IsPlayer => Kind == EntityKind.Player;
        // A player's look as the host's roster has it (CharacterLook, 0.108.0); default for everything else.
        public CharacterLook Look { get; }
        // Set for monsters and bosses respectively.
        public MonsterDefinition Monster { get; }
        public BossDefinition Boss { get; }
        public string Name { get; }
        public Vec2 Position { get; }
        public Vec2 Facing { get; }
        public float Health { get; }
        public float MaxHealth { get; }
        public byte State { get; }
        // A summon's share of its health (0.139.0, World.MinionHealthByte), or -1 for one that has none (lasts its time).
        public float MinionHealth => Kind == EntityKind.Minion && State > 0 ? State / 255f : -1;
        // A monster's state byte (World.EnemyStateByte): its state, the warning of the attack it winds up, and marks.
        public EnemyState EnemyState => (EnemyState)(State & World.EnemyStateMask);
        public Tell EnemyTell => (Tell)((State >> World.EnemyTellShift) & 7);
        public bool Empowered => Kind == EntityKind.Monster && (State & World.EnemyEmpoweredBit) != 0;
        public bool Small => Kind == EntityKind.Monster && (State & World.EnemySmallBit) != 0;
        // Under the ground between attacks or lying in wait (Enemy.Buried): drawn as a mound, not as itself.
        public bool Buried => Kind == EntityKind.Monster && World.EnemyBuried(State);
        // The sheet attack a monster is winding up, making or resting from; null for one that fights the old way.
        public MonsterAttack MonsterAttack { get; }
        // A field elite's rank and affixes (World.Elites.cs), its name made from them, and how its attack is warned.
        public EliteRank Elite { get; }
        public RiftAffix Affixes { get; }
        public string EliteName => World.EliteName(Monster, Elite, Affixes);
        public float AttackTelegraph => MonsterAttack == null ? 0 : World.TelegraphOf(Elite, Monster, MonsterAttack);
        // A monster a boss called (Enemy.FromBoss, World.EliteField): its attacks are marked as before.
        public bool FromBoss { get; }
        public AttackWarning AttackWarning => MonsterAttack == null ? AttackWarning.Marked : World.WarningOf(Elite, Monster, MonsterAttack, FromBoss);
        public BossState BossState => (BossState)(State & 0x0F);
        // While a boss winds up, the kind of warning its attack gives (World.BossStateByte).
        public Tell Tell => (Tell)(State >> 4);
        public int Phase { get; }
        // The attack a boss is winding up, making or resting from (null between attacks, asleep or roaring).
        public BossAttack BossAttack { get; }
        // A boss coming in (BossState.Enter) the short way: it has come in before in this world.
        public bool EntersAgain { get; }
        // A felled boss's empty place (BE5, World.BossCall): no body, [부르기]; and whether someone has called it.
        public bool BossAway { get; }
        public bool BossCalling { get; }
        // How far awakened a boss is (EB6 N19, World.BossAwaken.cs; for an empty place, the one it is being called at), and
        // at an empty place the highest it may be called at.
        public int Awakening { get; }
        public int AwakeningsOpen { get; }
        // Its name with its awakening, for the bar and the banner.
        public string BossTitle => Boss == null ? "" : Awakening > 0 ? $"{Boss.Name} · 각성 {Awakening}" : Boss.Name;
        // A monster's or boss's burn stacks (the flame under it grows with them).
        public int BurnStacks { get; }
        // A monster or boss lightning left 감전 (others' blows jump from it) or 마비 (it stands still): sparks over it.
        public bool Shocked { get; }
        public bool Paralyzed { get; }
        // A monster or boss a ranger marked: a sight over it.
        public bool Marked { get; }
        // A monster afraid (광기의 함성) or a boss slowed or held (W1 R4 뒤 보스 제어): a dark haze over it.
        public bool Daunted { get; }
        // What poison (0 to 5 stacks), darkness and light left on a monster or boss: their marks over its head.
        public int VenomStacks { get; }
        public bool Weakened { get; }
        public bool Lit { get; }
        // A player under the priest's shield, guarded by the angel, or carrying a blessing (W1 사제): marks over them.
        public bool HolyShielded { get; }
        public bool Angel { get; }
        public bool Graced { get; }
        public bool Hidden { get; }
        /// <summary>A player inside the void devourer (N17).</summary>
        public bool Swallowed { get; }
        // A druid's form (DruidForms), drawn as the beast.
        public byte Form { get; }
        // A boss in its rage (R2, BossRage).
        public bool Raging { get; }

        static BossAttack AttackAt(BossDefinition boss, int index) => index >= 1 && index <= boss.Attacks.Count ? boss.Attacks[index - 1] : null;
        // Burning, chilled (StatusBits).
        public byte Status { get; }
        public bool Burning => (Status & StatusBits.Burning) != 0;
        public bool Chilled => (Status & StatusBits.Chilled) != 0;
        // For ground loot: the item's base and rarity, the rune, the consumable or the material.
        public ItemBase DropBase { get; }
        public RuneDefinition DropRune { get; }
        public ConsumableDefinition DropConsumable { get; }
        public MaterialDefinition DropMaterial { get; }
        public Rarity DropRarity => (Rarity)State;
        // For a player: the weapon in their hands, or null.
        public ItemBase Weapon { get; }
        // For a player: the element a smith put on it (Item.Enchant), or None.
        public SkillTag Enchant { get; }
        // For a player: the shield on their arm, or null.
        public ItemBase Shield { get; }
        // For a summoned spirit: the skill that called it. Its Health share is how much of its time is left.
        public SkillDefinition Skill { get; }
        public bool IsDead => Health <= 0;
        public float Radius => Kind switch
        {
            EntityKind.Boss => Boss.Radius,
            EntityKind.Monster => Monster.Radius,
            EntityKind.Drop => 0.2f,
            EntityKind.Minion => World.MinionRadius,
            _ => World.PlayerRadius,
        };
    }

    public readonly struct ProjectileView
    {
        public ProjectileView(int id, Vec2 position, Vec2 velocity, float radius, bool friendly, SkillTag tags, Vec2 origin = default, int ticksLeft = 0,
            ShotLook look = ShotLook.Plain)
        {
            Look = look;
            Origin = origin;
            TicksLeft = ticksLeft;
            Id = id;
            Position = position;
            Velocity = velocity;
            Radius = radius;
            Friendly = friendly;
            Tags = tags;
        }

        public int Id { get; }
        public Vec2 Position { get; }
        // For pointing arrows the way they fly.
        public Vec2 Velocity { get; }
        public float Radius { get; }
        // A player's, and the tags it hits with; a boss's has none.
        public bool Friendly { get; }
        public SkillTag Tags { get; }
        // A player's: where the host had it at the newest snapshot and the ticks of flight it had left then, which is
        // what WorldClient.LandingOf runs ahead from.
        public Vec2 Origin { get; }
        public int TicksLeft { get; }
        public ShotLook Look { get; }
    }

    public readonly struct MachineView
    {
        public MachineView(int x, int y, TileType kind, int direction, MaterialDefinition carried, float progress, bool on = true,
            MaterialDefinition setting = null, bool powered = false, Recipe recipe = null, int supply = -1, int demand = -1, int holding = 0, int held = 0,
            int animals = 0, IReadOnlyList<MaterialDefinition> settings = null, int affection = 0, bool petted = false)
        {
            Affection = affection;
            Petted = petted;
            Settings = settings ?? Array.Empty<MaterialDefinition>();
            Animals = animals;
            Holding = holding;
            Held = held;
            Supply = supply;
            Demand = demand;
            Setting = setting;
            Recipe = recipe;
            Powered = powered;
            X = x;
            Y = y;
            Kind = kind;
            Direction = direction;
            Carried = carried;
            Progress = progress;
            On = on;
        }

        public int X { get; }
        public int Y { get; }
        public TileType Kind { get; }
        // 0 right, 1 up, 2 left, 3 down.
        public int Direction { get; }
        public MaterialDefinition Carried { get; }
        public float Progress { get; }
        public bool On { get; }
        // A filter's first chosen material, or null, and all of them.
        public MaterialDefinition Setting { get; }
        public IReadOnlyList<MaterialDefinition> Settings { get; }
        // An assembler's recipe, or null.
        public Recipe Recipe { get; }
        public bool Powered { get; }
        // For a generator or power pole: what its grid gives and draws (World.PowerGrid), or -1.
        public int Supply { get; }
        public int Demand { get; }
        // How much it holds to work on, and how much it made that waits to go out.
        public int Holding { get; }
        public int Held { get; }
        // A coop's chickens, a barn's cows or a fold's sheep; how fond they are (0 to World.AffectionMost), and whether
        // someone petted them today.
        public int Animals { get; }
        public int Affection { get; }
        public bool Petted { get; }
    }

    public readonly struct HazardView
    {
        public HazardView(HazardState state, float progress)
        {
            State = state;
            Progress = progress;
        }

        public HazardState State { get; }
        // 0 when it appears, 1 when it lands.
        public float Progress { get; }
    }

    // One player's side of the game. It moves its own player at once with the same PlayerMotor the host uses and
    // reports the result, and shows everyone else a little in the past, smoothly between the host's snapshots.
    // Telegraphs and projectiles are shown at the host's present instead, because the player dodges them now.
    public sealed class WorldClient
    {
        // How far behind the newest snapshot other entities are drawn. Two snapshot intervals and a bit, so one
        // late or lost snapshot does not make them stop.
        const double InterpolationDelayTicks = 5;
        // A boss whose body runs the very line its warning lies on is shown so much nearer the host's present, where the
        // warnings are: five ticks late it set off only once the red had filled and gone. Its snapshots come every tick
        // as it runs (Boss.Rushing), so there is still one to spare.
        const double RunnerSoonerTicks = InterpolationDelayTicks - World.SeenLate;
        const string Runner = "shrine_samurai";
        const int KeptSnapshots = 12;
        // Without new snapshots, guessing the host's clock further ahead than this does more harm than good.
        const float MaxGuessSeconds = 0.25f;

        readonly MonsterData _monsters;
        readonly BossData _bosses;
        readonly LootData _loot;
        readonly ClassData _classes;
        readonly TileData _tiles;
        readonly Dictionary<int, Crop> _crops = new Dictionary<int, Crop>();
        readonly List<string> _acquired = new List<string>();
        readonly List<SnapshotMessage> _snapshots = new List<SnapshotMessage>();
        readonly List<SimEvent> _events = new List<SimEvent>();
        readonly Dictionary<int, string> _names = new Dictionary<int, string>();
        readonly List<TileChange> _changedTiles = new List<TileChange>();
        // Every cell changed since the map was made, with what stands there now (World.Built).
        readonly Dictionary<int, TileType> _builtTiles = new Dictionary<int, TileType>();
        readonly Dictionary<int, List<ClassDefinition>> _rosterClasses = new Dictionary<int, List<ClassDefinition>>();
        int[] _cooldowns = Array.Empty<int>();
        int[] _buffs = Array.Empty<int>();
        int _consumableCooldown;
        // The host tick the cooldowns and buffs above were true at.
        double _skillsTick;
        long _clock;
        long _clockTick;
        int _sequence;
        int _seenCorrections;
        double _renderTick = -1, _runnerAsked;
        float _sinceLatest;

        // chosenClasses are class ids in the order the player picked them; the host has the final say.
        public WorldClient(
            string playerKey,
            string name,
            MonsterData monsters,
            BossData bosses = null,
            LootData loot = null,
            ClassData classes = null,
            IEnumerable<string> chosenClasses = null,
            TileData tiles = null)
        {
            StoryChoices = new StoryAnswers(Quests);
            PlayerKey = playerKey ?? "";
            Name = name ?? "";
            _monsters = monsters ?? throw new ArgumentNullException(nameof(monsters));
            _bosses = bosses;
            _loot = loot;
            Forge = new BossForge(loot, bosses);
            _classes = classes;
            _tiles = tiles;
            ChosenClasses = (chosenClasses ?? Enumerable.Empty<string>()).ToList();
        }

        public string PlayerKey { get; }
        public string Name { get; }
        public IReadOnlyList<string> ChosenClasses { get; }
        // What the host accepted, and the skills that gives, one per slot.
        public IReadOnlyList<ClassDefinition> Classes { get; private set; } = Array.Empty<ClassDefinition>();
        public IReadOnlyList<SkillDefinition> Skills { get; private set; } = Array.Empty<SkillDefinition>();
        public ClientStatus Status { get; private set; } = ClientStatus.Joining;
        public string RefusedReason { get; private set; }
        public int PlayerId { get; private set; }
        public TileMap Map { get; private set; }
        // The world's seed, from the host: what this client's own records of the world (its explored map) are kept under.
        public ulong Seed { get; private set; }
        // Which generator made the map (WorldGenerator.CaveVersion, RoomVersion), from the host: the explored map is kept
        // under it too, so a world of rooms and the caves of the same seed have their own (SaveKeys.Map).
        public int Generator { get; private set; } = WorldGenerator.CaveVersion;
        // What the tiles do (tiles.csv); null when the client was made without the sheet.
        public TileData Tiles => _tiles;
        public MonsterData MonsterKinds => _monsters;
        // Where this player came into the world.
        public Vec2 Spawn { get; private set; }
        // Where the boss's arena is, known from the seed like the rest of the map.
        public Vec2 Arena { get; private set; }
        // Every boss arena, the first one's first (GeneratedWorld.Arenas).
        public IReadOnlyList<Vec2> Arenas { get; private set; } = new Vec2[0];
        // What each is made to look like, alongside Arenas (GeneratedWorld.ArenaKinds).
        public IReadOnlyList<ArenaKind> ArenaKinds { get; private set; } = new ArenaKind[0];
        // Each arena's ground, alongside Arenas (A2): made from the same seed and sheet as the host's.
        public IReadOnlyList<ArenaShape> ArenaShapes { get; private set; } = new ArenaShape[0];
        public ArenaShape ShapeOf(int index) => index < ArenaShapes.Count ? ArenaShapes[index] : ArenaShape.Round(Arenas[index], ArenaRadius);
        // The boss's ground a spot is on or by: in a lair the lair's own (it is laid in the pocket and is not among
        // Arenas), else the nearest arena of the field. Null where there is none.
        public ArenaShape GroundAt(Vec2 at)
        {
            if (Map != null && Map.InPocket(at)) return DungeonAt(at)?.Arena;
            int best = -1;
            for (int i = 0; i < Arenas.Count; i++)
                if (best < 0 || Vec2.Distance(Arenas[i], at) < Vec2.Distance(Arenas[best], at)) best = i;
            return best < 0 ? null : ShapeOf(best);
        }
        // Which kind of cave each tile is in, worked out from the seed like the map.
        public BiomeMap Biomes { get; private set; } = BiomeMap.Plain(1, 1);
        public float ArenaRadius { get; private set; }
        // The rooms of a world of rooms and the things to find in them, laid from the seed like the map (null and none
        // for a world of caves).
        public RoomGraph Rooms { get; private set; }
        public IReadOnlyList<Poi> Pois => Rooms?.Pois ?? (IReadOnlyList<Poi>)Array.Empty<Poi>();

        // ---- What became of the things to find, as the host last told (PoisMessage, World.Pois.cs) ----

        bool[] _poiOpened = Array.Empty<bool>();
        readonly HashSet<int> _prayed = new HashSet<int>();
        double _poiTick;
        int _blessingTicks, _restedTicks;

        public bool PoiOpened(int index) => index >= 0 && index < _poiOpened.Length && _poiOpened[index];
        public bool PrayedToday(int index) => _prayed.Contains(index);
        // The camp this player gets up at when they fall, or null.
        public int? LastCamp { get; private set; }
        // The shrine's blessing on this player while it lasts, and the seconds it and their rest have left.
        public PoiDefinition Blessing => BlessingSeconds > 0 ? _blessing : null;
        PoiDefinition _blessing;
        public float BlessingSeconds => _blessing == null ? 0 : (float)Math.Max(0, (_blessingTicks - (HostTick - _poiTick)) / World.TicksPerSecond);
        public float RestedSeconds => (float)Math.Max(0, (_restedTicks - (HostTick - _poiTick)) / World.TicksPerSecond);

        // ---- The minecarts and waystones as the host last told (World.Travel.cs, 3c) ----

        readonly HashSet<int> _stones = new HashSet<int>();
        readonly HashSet<int> _fixedRails = new HashSet<int>();
        readonly List<(int Player, int Line, bool Forward, long Start, float Speed)> _riders = new List<(int, int, bool, long, float)>();

        public IReadOnlyList<RailLine> Lines => Rooms?.Lines ?? (IReadOnlyList<RailLine>)Array.Empty<RailLine>();
        public bool RailFixed(int line) => _fixedRails.Contains(line);
        public bool StoneOpen(int index) => _stones.Contains(index);
        public IEnumerable<Poi> Stones => Pois.Where(p => p.Kind == PoiKind.Waystone);
        public IEnumerable<Poi> OpenStones => Stones.Where(p => _stones.Contains(p.Index));

        // The line a station is an end of, or null.
        public RailLine LineOf(Poi station) => station == null ? null : Lines.FirstOrDefault(l => l.StationA == station.Index || l.StationB == station.Index);

        // The waystone within reach, or null; whether it is open to this player is StoneOpen.
        public Poi StoneNear() => World.StoneNear(Stones, Position);

        public byte[] TravelToStoneCommand(Poi stone) => new InventoryCommandMessage(InventoryCommand.Teleport, 0, index: World.StoneTarget + stone.Index).Encode();

        // A player riding a cart now, and where along its line (the host's own reckoning, World.Travelled), or null.
        public (RailLine Line, Vec2 At, Vec2 Way)? RideOf(int player)
        {
            foreach (var (id, index, forward, start, speed) in _riders)
            {
                if (id != player || index < 0 || index >= Lines.Count) continue;
                var line = Lines[index];
                float travelled = World.Travelled(start, speed, HostTick);
                if (travelled >= line.Length) return null;
                var at = line.RidePoint(forward, travelled);
                var ahead = line.RidePoint(forward, Math.Min(line.Length, travelled + 0.6f));
                var way = ahead - at;
                return (line, at, way.LengthSquared > 1e-6f ? way.Normalized : new Vec2(1, 0));
            }
            return null;
        }

        public bool Riding => RideOf(PlayerId) != null;
        // Inside the void devourer (N17): carried with it, only the attack does anything.
        public bool Swallowed => (SelfStatus & StatusBits.Swallowed) != 0;
        // Moved by something other than their own feet, their hands not free.
        public bool Held => Riding || Swallowed;

        // Where the wandering merchant's stall stands (by a camp, World.MoveWanderer), as the tiles show it, or null.
        public (int X, int Y)? WandererAt()
        {
            var npc = Npcs?.Npcs.FirstOrDefault(n => n.Wanders);
            if (npc == null || Map == null) return null;
            foreach (var camp in Pois)
            {
                if (camp.Kind != PoiKind.Camp) continue;
                for (int y = camp.Y - 5; y <= camp.Y + 5; y++)
                    for (int x = camp.X - 5; x <= camp.X + 5; x++)
                        if (Map.InBounds(x, y) && Map[x, y] == npc.Tile) return (x, y);
            }
            return null;
        }

        // The trap rooms' chests that cannot be opened now (World.HeldTraps).
        readonly HashSet<int> _heldTraps = new HashSet<int>();

        public bool TrapHeld(int poi) => _heldTraps.Contains(poi);

        // Whether the thing would give to this player now (World.CanUse).
        public bool CanUse(Poi poi) => poi.Definition.Again switch
        {
            PoiAgain.Once => !PoiOpened(poi.Index) && !_heldTraps.Contains(poi.Index),
            PoiAgain.Daily => !PrayedToday(poi.Index),
            _ => true,
        };

        // The chest, cart or shrine within reach that would give now, nearest first, or null (World.PoiNear).
        public Poi PoiNear()
        {
            Poi best = null;
            float bestDistance = World.PoiReach;
            foreach (var poi in Pois)
            {
                if (poi.Kind == PoiKind.Camp || poi.Kind == PoiKind.Waystone || !CanUse(poi)) continue;
                float distance = Vec2.Distance(Position, poi.Center);
                if (distance > bestDistance) continue;
                (best, bestDistance) = (poi, distance);
            }
            return best;
        }

        public byte[] UsePoiCommand(Poi poi) => new InventoryCommandMessage(InventoryCommand.UsePoi, poi.Index).Encode();

        void ApplyPois(PoisMessage message)
        {
            _poiOpened = message.Opened.ToArray();
            _prayed.Clear();
            foreach (int index in message.Prayed) _prayed.Add(index);
            LastCamp = message.LastCamp >= 0 ? message.LastCamp : (int?)null;
            var rows = _tiles?.Terrain?.Pois?.Pois;
            _blessing = message.Blessing >= 0 && rows != null && message.Blessing < rows.Count ? rows[message.Blessing] : null;
            _blessingTicks = message.BlessingTicks;
            _restedTicks = message.RestedTicks;
            _poiTick = HostTick;
            _stones.Clear();
            foreach (int index in message.Stones) _stones.Add(index);
            _fixedRails.Clear();
            foreach (int line in message.FixedRails) _fixedRails.Add(line);
            _riders.Clear();
            _riders.AddRange(message.Riders);
            _heldTraps.Clear();
            foreach (int index in message.HeldTraps) _heldTraps.Add(index);
            PoiVersion++;
        }

        // Goes up with every PoisMessage, for the screen.
        public int PoiVersion { get; private set; }

        // ---- Dungeons (World.Dungeon.cs, 묶음 5a): the gates are found from the seed as the host finds them; the dungeons
        // standing come in DungeonsMessage and are laid here from their seeds. ----

        public IReadOnlyList<DungeonGate> Gates { get; private set; } = Array.Empty<DungeonGate>();
        // Those there for this player (DungeonGate.ShownTo): what the maps mark and the lights colour.
        public IEnumerable<DungeonGate> GatesShown => Gates.Where(g => g.ShownTo(StoryChoices));
        DungeonInstance[] _dungeons = Array.Empty<DungeonInstance>();
        readonly List<int> _rebuiltSlots = new List<int>();
        public IEnumerable<DungeonInstance> Dungeons => _dungeons.Where(d => d != null);
        // Goes up whenever a slot of the pocket is laid or goes back to rock.
        public int DungeonVersion { get; private set; }

        public DungeonInstance DungeonAt(Vec2 position)
        {
            int slot = DungeonPocket.SlotAt(Map, position);
            return slot >= 0 && slot < _dungeons.Length ? _dungeons[slot] : null;
        }

        // The dungeon the player is in, or null.
        public DungeonInstance DungeonHere => DungeonAt(Position);

        // Where the player is in the world: in a dungeon its gate's spot (the pocket's own rows mean nothing to the ways
        // and distances of the story, the goals and the rumours), else where they stand.
        public Vec2 WorldPosition => DungeonHere?.Gate.Center ?? Position;
        public bool InPocket => Map != null && Map.InPocket(Position);

        public DungeonInstance DungeonOf(DungeonGate gate) => gate == null ? null : _dungeons.FirstOrDefault(d => d != null && d.Gate == gate);

        // The gate within reach (out in the world), or null; and a door out of the dungeon the player is in.
        public DungeonGate GateNear() => Map == null || InPocket ? null : World.GateNear(Gates, Position, StoryChoices, all: false);
        public (int X, int Y)? ExitNear() => World.ExitNear(DungeonHere?.Layout, Position);

        // How many players are in the dungeon now, this one among them ("안에 2명").
        public int PlayersIn(DungeonInstance dungeon)
        {
            if (dungeon == null) return 0;
            int count = DungeonAt(Position) == dungeon ? 1 : 0;
            foreach (var other in Others())
                if (other.IsPlayer && DungeonAt(other.Position) == dungeon) count++;
            return count;
        }

        // An offering at the altar of the sleeping boss within reach (A3).
        public byte[] OfferCommand(EntityView boss, int awakening = 0) => new InventoryCommandMessage(InventoryCommand.Offer, boss.Id, index: awakening).Encode();

        // The sleeping boss called at an altar whose middle the player stands by, if any (arenas.csv wake Summon).
        public EntityView? AltarNear()
        {
            foreach (var e in Others())
                if (e.Kind == EntityKind.Boss && e.BossState == BossState.Dormant
                    && (e.Boss?.Arena?.Wake == BossWake.Summon || GimmickStepOf(e)?.Kind == GimmickKind.Bait || e.BossAway && !e.BossCalling)
                    && Vec2.Distance(e.Position, Position) <= World.AltarReach + e.Boss.Radius) return e;
            return null;
        }

        // A sleeping boss's gimmick as of the last snapshot (BE2, World.BossGimmick): the step it is on and how much of it
        // is done; null with none in view.
        public GimmickState? GimmickOf(int bossId)
        {
            if (_snapshots.Count == 0) return null;
            foreach (var gimmick in _snapshots[_snapshots.Count - 1].Gimmicks)
                if (gimmick.Boss == bossId) return gimmick;
            return null;
        }

        // The step of its sheet a sleeping boss is on, or null.
        public GimmickStep GimmickStepOf(EntityView boss)
        {
            var steps = boss.Boss?.Arena?.Steps;
            return steps != null && GimmickOf(boss.Id) is GimmickState g && g.Step < steps.Count ? steps[g.Step] : null;
        }

        // An unlit lamp of a gimmick this player stands by ([켜기]), or null. One its boss put out in the fight (EB10) is
        // not to be lit again.
        public PropState? LampNear()
        {
            foreach (var prop in Props())
                if (prop.Kind == PropKind.Lamp && !prop.Lit && !FoughtOver(prop) && Vec2.Distance(prop.Position, Position) <= World.LampReach + prop.Radius) return prop;
            return null;
        }

        bool FoughtOver(PropState lamp) => Others().Any(e => e.Kind == EntityKind.Boss && e.BossState != BossState.Dormant && Vec2.Distance(e.Position, lamp.Position) < 24);

        public byte[] KindleCommand(PropState lamp) => new InventoryCommandMessage(InventoryCommand.Kindle, lamp.Id).Encode();

        public byte[] EnterDungeonCommand(DungeonGate gate) => new InventoryCommandMessage(InventoryCommand.EnterDungeon, gate.Index).Encode();
        public byte[] UseDungeonThingCommand(DungeonThing thing) => new InventoryCommandMessage(InventoryCommand.UseDungeonThing, thing.Index).Encode();

        // The dungeons of this client's sheets (dungeons.csv): what a gate leads to and its name, before it stands.
        public DungeonData DungeonSheet => _tiles?.Terrain?.Dungeons ?? DungeonData.None;
        public string DungeonNameOf(DungeonGate gate) => DungeonOf(gate)?.Name ?? World.DungeonNameOf(DungeonSheet, gate);

        // The chest or shrine within reach in the dungeon the player is in, that can be used now; or null.
        public DungeonThing DungeonThingNear() => World.ThingNear(DungeonHere, Position);

        // The room of the dungeon the player is in that they stand in (its box, a tile round it), or null.
        public DungeonRoom DungeonRoomHere => DungeonHere?.Layout.RoomAt(Position, 1);
        public byte[] LeaveDungeonCommand(bool byMenu) => new InventoryCommandMessage(InventoryCommand.LeaveDungeon, byMenu ? 1 : 0).Encode();

        // The slots laid or cleared since the last call, for the screen to draw again.
        public List<int> TakeRebuiltSlots()
        {
            var slots = new List<int>(_rebuiltSlots);
            _rebuiltSlots.Clear();
            return slots;
        }

        DungeonLayout LayLair(int slot, ulong seed, BossDefinition boss, out ArenaShape arena)
        {
            var (layout, shape) = LairGenerator.Lay(Map, slot, seed, boss);
            arena = shape;
            return layout;
        }

        void ApplyDungeons(DungeonsMessage message)
        {
            if (Map == null) return;
            var seen = new bool[_dungeons.Length];
            foreach (var status in message.Dungeons)
            {
                int slot = status.Slot;
                // A rift defense's slot (World.RiftDefense.cs): its portal is no gate of the world, so it is made here.
                bool rift = status.Definition == World.RiftDefinition;
                if (slot < 0 || slot >= _dungeons.Length || !rift && status.Gate >= Gates.Count) continue;
                seen[slot] = true;
                var have = _dungeons[slot];
                var gate = !rift ? Gates[status.Gate]
                    : have != null && have.Gate.Rift && have.Gate.Index == status.Gate ? have.Gate : new DungeonGate(status.Gate, 0, 0, Biome.Abyss, rift: true);
                var definition = !rift && status.Definition < DungeonSheet.Dungeons.Count ? DungeonSheet.Dungeons[status.Definition] : null;
                if (have == null || have.Gate != gate || have.Serial != status.Serial || have.Seed != status.Seed || have.Definition != definition)
                {
                    ArenaShape arena = null;
                    var layout = rift ? RiftDefenseGenerator.Lay(Map, slot, status.Seed, status.Level)
                        : gate.Lair != null ? LayLair(slot, status.Seed, gate.Lair, out arena)
                        : definition != null
                        ? DungeonGenerator.Lay(Map, slot, status.Seed, definition, gate.Biome, _tiles.Terrain)
                        : DungeonPocket.Carve(Map, slot, status.Seed);
                    _dungeons[slot] = have = new DungeonInstance(slot, gate, status.Serial, status.Seed, status.Level, layout,
                        rift ? World.RiftRecordKey : definition?.KeyFor(gate.Biome)) { Arena = arena };
                    // The clearing behind the hero's hut is open, green ground, whatever ground its gate stands on. Only how
                    // it looks: the host keeps the gate's. The old king's hall, dreamt behind the same hut (EB5), is as dark as the abyss.
                    Biomes.SetPocket(slot, rift ? layout.Biome : gate.Lair?.Arena?.Kind == ArenaKind.Clearing ? Biome.Mushroom : gate.Lair?.Arena?.Kind == ArenaKind.Dream ? Biome.Abyss : gate.Biome);
                    _rebuiltSlots.Add(slot);
                    // Laid otherwise than the host's: ask for theirs (Docs/CrossPlay.md 지도 일치).
                    have.MapPrint = MapPrint.OfSlot(Map, slot);
                    if (status.Print != 0 && status.Print != have.MapPrint && !_askSlots.Contains(slot)) _askSlots.Add(slot);
                    if (rift) LayBuiltTiles(slot);
                }
                // The run's progress: the doors it opened and the chests opened, laid over the seed's tiles.
                bool moved = have.Flags != status.Flags || have.UsedThings != status.Used;
                have.State = status.State;
                have.Flags = status.Flags;
                have.ClearedRooms = status.Cleared;
                have.UsedThings = status.Used;
                have.Started = status.Started;
                have.ClearSeconds = status.ClearSeconds;
                have.Deaths = status.Deaths;
                if (moved)
                {
                    // The doors and chests that changed, as changed tiles for the screen and the map (a slot laid again
                    // would forget what the map had seen of it).
                    var layout = have.Layout;
                    var spots = layout.KeyDoor.Concat(layout.BossDoor).Concat(layout.Crack).Concat(layout.Things.Select(t => (t.X, t.Y)))
                        .Concat(layout.Shifts.Select(t => (t.X, t.Y))).ToList();
                    var before = spots.Select(t => Map[t.Item1, t.Item2]).ToList();
                    have.ApplyTiles(Map);
                    if (!_rebuiltSlots.Contains(slot))
                        for (int i = 0; i < spots.Count; i++)
                            if (Map[spots[i].Item1, spots[i].Item2] != before[i]) _changedTiles.Add(new TileChange(spots[i].Item1, spots[i].Item2, Map[spots[i].Item1, spots[i].Item2]));
                }
            }
            for (int slot = 0; slot < _dungeons.Length; slot++)
            {
                if (seen[slot] || _dungeons[slot] == null) continue;
                _dungeons[slot] = null;
                DungeonPocket.Clear(Map, slot);
                _rebuiltSlots.Add(slot);
            }
            DungeonVersion++;
        }

        // Going in or out (World.EnterDungeon, LeaveDungeon), as the host's events tell: which (a Dungeon event's Amount,
        // 0 for none) and how far through (0 to 1). The events come with the snapshots, which may be lost: a second past
        // its time it counts as over whatever came of it.
        public int DungeonChargeKind => _chargeKind != 0 && HostTick - _chargeFrom <= _chargeTicks + World.TicksPerSecond ? _chargeKind : 0;
        int _chargeKind;
        double _chargeFrom;
        int _chargeTicks;
        public float DungeonCharge => DungeonChargeKind == 0 || _chargeTicks <= 0 ? 0 : (float)Math.Clamp((HostTick - _chargeFrom) / _chargeTicks, 0, 1);

        void NoteDungeon(SimEvent e)
        {
            if (e.Type != SimEventType.Dungeon || e.Source != PlayerId) return;
            float seconds = e.Amount switch
            {
                World.DungeonEntering => World.EnterSeconds,
                World.DungeonLeaving => World.LeaveSeconds,
                World.DungeonLeavingMenu => World.MenuLeaveSeconds,
                _ => 0,
            };
            _chargeKind = seconds > 0 ? e.Amount : 0;
            _chargeFrom = HostTick;
            _chargeTicks = World.Ticks(seconds);
        }

        // The local player, moved here first; PreviousPosition is where it was one tick earlier, for smoothing.
        public Vec2 Position { get; private set; }
        public Vec2 PreviousPosition { get; private set; }
        public Vec2 Facing { get; private set; } = new Vec2(0, -1);
        public float Health { get; private set; }
        public float MaxHealth { get; private set; } = 1;
        // Full until the first snapshot says otherwise, as a player joins with.
        public float Mana { get; private set; } = PlayerStats.BaseMana;
        public float MaxMana { get; private set; } = PlayerStats.BaseMana;
        public float MoveSpeed { get; private set; } = PlayerStats.BaseMoveSpeed;
        // The player's own burning and chilled marks (StatusBits).
        public byte SelfStatus { get; private set; }
        // ElementMarkBits: shocked, weakened, judged.
        public byte SelfMarks { get; private set; }
        public bool Sleeping => (SelfStatus & StatusBits.Sleeping) != 0;
        // The priest's marks on oneself (W1 사제), from one's own entity in the snapshot.
        public bool SelfHolyShielded { get; private set; }
        public bool SelfAngel { get; private set; }
        public bool SelfGraced { get; private set; }
        public bool SelfHidden { get; private set; }
        // This player's druid form (DruidForms), from the snapshot.
        public byte SelfForm { get; private set; }
        // How many players are lying in their beds, and this player's bed (null without one).
        public int Sleepers { get; private set; }
        // The rift defense as the host last told this player (World.RiftDefense.cs).
        public RiftState Rift { get; private set; }

        // At a portal (a town's waypoint, a rift gate) with no run standing there: the [균열] button opens the choosing window.
        public bool CanOpenRift => !IsDead && Rift.AtPortal && !Rift.RunAtPortal && !Rift.IsInside;
        // A run stands at the portal: the button goes in.
        public bool CanEnterRift => !IsDead && Rift.RunAtPortal && !Rift.IsInside;
        // Inside before the challenge.
        public bool RiftPreparing => Rift.IsInside && Rift.Phase == RiftPhase.Prep;

        // The levels this player may open (a boss of each felled, or 50 to 60), and the shards held (old keys as five).
        public IEnumerable<int> RiftLevelsOpen => World.RiftLevels.Select(r => r.Level).Where(level => World.RiftLevelOpen(Records, level));
        public int RiftShards =>
            (_loot?.FindMaterial(World.RiftShard) is MaterialDefinition shard ? Bag.CountOf(shard) : 0)
            + (_loot?.FindMaterial(World.RiftKey) is MaterialDefinition key ? Bag.CountOf(key) * World.ShardsPerKey : 0);

        public byte[] OpenRiftCommand(int level, int stage) => new InventoryCommandMessage(InventoryCommand.RiftOpen, level, index: stage).Encode();
        public byte[] EnterRiftCommand() => new InventoryCommandMessage(InventoryCommand.RiftEnter, 0).Encode();
        public byte[] RiftReadyCommand(bool ready) => new InventoryCommandMessage(InventoryCommand.RiftReady, ready ? 1 : 0).Encode();
        public byte[] RiftChallengeCommand() => new InventoryCommandMessage(InventoryCommand.RiftChallenge, 0).Encode();

        // The world's base defense as of the last snapshot (World.Defense.cs).
        public DefenseState Defense { get; private set; }

        // Whether the button over a ward stone would start a defense: beside one, none (nor a rift) under way, not
        // done today.
        public bool CanStartDefense =>
            !IsDead && !Defense.Active && !Rift.Open && !Defense.DoneToday && Map != null && Map.Near(Position, TileType.WardStone, World.StationReach);

        public byte[] StartDefenseCommand() => new InventoryCommandMessage(InventoryCommand.StartDefense, 0).Encode();
        public (int X, int Y)? Bed { get; private set; }

        // What this player is making by hand, how far through the one now (0 to 1) and how many more after it.
        public Recipe Crafting { get; private set; }
        public float CraftProgress { get; private set; }
        public int CraftLeft { get; private set; }

        // Seconds a recipe takes by hand (CraftRules.Seconds).
        public float CraftSeconds(Recipe recipe) => CraftRules.Seconds(recipe, _tiles);

        // The world's clock (Calendar) now, as the host's last word plus the time since.
        // The host's days may be longer than the base, so the clock runs on at its pace (Calendar.ClockFor).
        public long Clock => _clock + Calendar.ClockFor((long)Math.Max(0, HostTick - _clockTick), DayMinutes);

        // Minutes of play a day takes in this world (the host's choice).
        public int DayMinutes { get; private set; } = Calendar.BaseDayMinutes;
        // How hard the host's world is (World.Difficulty.cs), as its Welcome said; for the menu and the journal to show.
        public WorldDifficulty Difficulty { get; private set; }
        public DifficultyLevel DifficultyLevel => DifficultySheet.Current.Of(Difficulty);

        // Beside their own bed in the evening or at night, so they may lie down (World.Sleep says the same).
        public bool CanSleep =>
            !IsDead && Bed is (int x, int y) && Vec2.Distance(Position, TileMap.Center(x, y)) <= World.BedReach
            && (Calendar.Phase(Clock) == DayPhase.Evening || Calendar.Phase(Clock) == DayPhase.Night);

        public byte[] GetUpCommand() => new InventoryCommandMessage(InventoryCommand.GetUp, 0).Encode();

        public byte[] SleepCommand() => new InventoryCommandMessage(InventoryCommand.Sleep, 0).Encode();

        // Sets the assembler ahead to the recipe, or stops it with null (World.SetRecipe).
        public byte[] SetRecipeCommand(Recipe recipe) =>
            new InventoryCommandMessage(InventoryCommand.SetRecipe, recipe == null ? 0 : 1, index: recipe == null ? 0 : ItemCodec.Index(_loot.Recipes, recipe)).Encode();

        // The sheets this client reads items by.
        public LootData Loot => _loot;

        // Standing by an anvil, so gear can be worked (World.Refining.cs).
        public bool NearAnvil => Map != null && Map.Near(Position, TileType.Anvil, World.StationReach);

        // Standing where a weapon can be enchanted: an anvil or the smith's stall (World.Enchanting.cs).
        public bool NearSmith => World.NearSmith(Map, Position);

        public byte[] EnchantCommand(int itemId, SkillTag element) =>
            new InventoryCommandMessage(InventoryCommand.Enchant, itemId, index: World.ElementBits(element)).Encode();

        public byte[] RefineCommand(InventoryCommand how, int itemId) => new InventoryCommandMessage(how, itemId).Encode();

        public byte[] WakeCommand() => new InventoryCommandMessage(InventoryCommand.Wake, 0).Encode();
        public bool IsDead => Status == ClientStatus.Playing && _snapshots.Count > 0 && Health <= 0;
        public IReadOnlyDictionary<int, string> Names => _names;

        // The saved character (CharacterSave) to bring along when joining, or null for a new one. Setting it takes its look,
        // time played, when it was made and the biomes it has been to (format 20; the defaults for an older or new one).
        public byte[] Character
        {
            get => _character;
            set
            {
                _character = value;
                if (value == null || value.Length == 0) return;
                try
                {
                    var saved = CharacterSave.ReadSummary(value);
                    Look = saved.Look;
                    PlayedSeconds = saved.PlayedSeconds;
                    CreatedAt = saved.CreatedAt;
                    _lastPlayedAt = saved.LastPlayedAt;
                    Visited |= saved.Visited;
                }
                catch (InvalidDataException)
                {
                }
            }
        }

        byte[] _character;

        // How this player's character looks (CharacterLook): from the save, or set for a new one before joining. It goes
        // to the host on joining and from there to everyone (RosterMessage).
        public CharacterLook Look { get; set; } = CharacterLook.Default;
        // Seconds played with this character, counting those of its save (the caller adds them, NotePlayed: Core reads no
        // clock), and when it was made (seconds since 1970 from the caller; 0 until its first save, SaveCharacter).
        public double PlayedSeconds { get; private set; }
        public long CreatedAt { get; private set; }
        // The biomes this character has stood in (BiomeVisits), its save's and those stood in since: each step of the
        // player's own outside the dungeons' pocket (Step).
        public int Visited { get; private set; }

        public void NotePlayed(double seconds)
        {
            if (seconds > 0 && !double.IsInfinity(seconds) && Status == ClientStatus.Playing) PlayedSeconds += seconds;
        }

        public byte[] JoinMessage() => new JoinMessage(PlayerKey, Name, ChosenClasses, character: Character, skillOrder: JoinSkillOrder, look: Look.Packed).Encode();

        // Every class in the sheet, for choosing others in the game.
        public IReadOnlyList<ClassDefinition> AllClasses => _classes?.Classes ?? (IReadOnlyList<ClassDefinition>)Array.Empty<ClassDefinition>();

        // The order to put the skills in when joining (ClassRules.SkillsFor), or null.
        public IReadOnlyList<int> JoinSkillOrder { get; set; }

        // Which of the classes' skills is in each slot, as the host has them.
        public IReadOnlyList<int> SkillOrder { get; private set; } = Array.Empty<int>();

        // The person's slots and their order (a druid in a wolf's or a bear's slots keeps them aside, Player.HomeOrder):
        // what the skill window shows and changes, and what is saved and remembered.
        public IReadOnlyList<SkillDefinition> HomeSkills { get; private set; } = Array.Empty<SkillDefinition>();
        public IReadOnlyList<int> HomeSkillOrder { get; private set; } = Array.Empty<int>();

        // Goes up whenever the classes or the order change, so the screen can keep them.
        public int KitVersion { get; private set; }

        // Asks for other classes, or the same in another order (World.ChangeClasses).
        public byte[] ClassCommand(IReadOnlyList<ClassDefinition> classes, IReadOnlyList<int> order) =>
            new KitMessage(MessageType.ClassCommand, classes.Select(c => _classes.Classes.ToList().IndexOf(c)).Where(i => i >= 0).ToList(), order).Encode();

        void ApplyKit(IReadOnlyList<int> classes, IReadOnlyList<int> order, IReadOnlyList<int> home = null)
        {
            Classes = ClassesAt(classes);
            Skills = ClassRules.Slotted(Classes, order);
            var natural = ClassRules.AllSkillsFor(Classes);
            SkillOrder = Skills.Select(s => natural.IndexOf(s)).ToList();
            HomeSkills = home == null ? Skills : ClassRules.Slotted(Classes, home);
            HomeSkillOrder = HomeSkills.Select(s => natural.IndexOf(s)).ToList();
            _cooldowns = new int[Skills.Count];
            _buffs = new int[Skills.Count];
            RefreshStats();
            KitVersion++;
        }

        // The skills on auto and the kept layouts (Player.AutoSkills, Player.SkillSets), as the host last said.
        readonly HashSet<SkillDefinition> _autoSkills = new HashSet<SkillDefinition>();
        readonly SkillSet[] _skillSets = new SkillSet[ClassRules.SkillSets];
        public IReadOnlyCollection<SkillDefinition> AutoSkills => _autoSkills;
        public IReadOnlyList<SkillSet> SkillSets => _skillSets;
        public bool IsAuto(SkillDefinition skill) => skill != null && _autoSkills.Contains(skill);

        void ApplyLayout(IReadOnlyList<int> auto, IReadOnlyList<(IReadOnlyList<int> Slots, IReadOnlyList<int> Auto)> sets)
        {
            var natural = ClassRules.AllSkillsFor(Classes);
            List<SkillDefinition> Skills(IReadOnlyList<int> indexes) => (indexes ?? Array.Empty<int>()).Where(i => i >= 0 && i < natural.Count).Select(i => natural[i]).ToList();
            _autoSkills.Clear();
            foreach (var skill in Skills(auto)) _autoSkills.Add(skill);
            for (int i = 0; i < _skillSets.Length; i++)
                _skillSets[i] = sets != null && i < sets.Count && sets[i].Slots.Count > 0 ? new SkillSet(Skills(sets[i].Slots), Skills(sets[i].Auto)) : null;
            KitVersion++;
        }

        public byte[] AutoSkillCommand(SkillDefinition skill, bool on) =>
            new InventoryCommandMessage(InventoryCommand.AutoSkill, on ? 1 : 0, index: ItemCodec.Index(_classes.Skills, skill)).Encode();

        public byte[] SaveSkillSetCommand(int index) => new InventoryCommandMessage(InventoryCommand.SaveSkillSet, index).Encode();

        public byte[] LoadSkillSetCommand(int index) => new InventoryCommandMessage(InventoryCommand.LoadSkillSet, index).Encode();

        // In a fight as the last snapshot shows it (World.InCombat): a living monster or boss within ClassRules.CombatRange.
        // The host decides; this only greys the skill window's [불러오기] out.
        public bool InCombat
        {
            get
            {
                if (_snapshots.Count == 0) return false;
                float reach = ClassRules.CombatRange * ClassRules.CombatRange;
                return _snapshots[_snapshots.Count - 1].Entities.Any(e => (e.Kind == EntityKind.Monster || e.Kind == EntityKind.Boss) && e.Health > 0
                    && (e.Position - Position).LengthSquared <= reach);
            }
        }

        // What to save as this player's character: gear and bag as of the host's last inventory message, or null
        // before the first one. now: the caller's clock in seconds since 1970, kept as when it was last played (and made,
        // the first time); 0 leaves those as they were.
        public byte[] SaveCharacter(long now = 0)
        {
            if (InventoryVersion == 0) return null;
            if (CreatedAt == 0) CreatedAt = now;
            if (now > 0) _lastPlayedAt = now;
            return CharacterBytes();
        }

        long _lastPlayedAt;

        byte[] CharacterBytes() => CharacterSave.Write(Equipment, Bag, Experience, ClaimedGoals, Passives.Select(p => p.Id),
            Friendships.Select(pair => (pair.Key, pair.Value.Points, pair.Value.TalkedDay, pair.Value.GiftedDay, pair.Value.RequestDay, pair.Value.HeartGifts)),
            LifeExperience, SkillRanks.Select(pair => (pair.Key.Id, SkillForkPacking.Pack(pair.Value, ForkChoiceOf(pair.Key)))), StorySteps.Select(pair => (pair.Key, pair.Value)),
            Supports.SelectMany(pair => pair.Value.Select(gem => (pair.Key.Id, gem.Id))),
            Records.Select(pair => (pair.Key.Kind.ToString(), pair.Key.Id, pair.Value)), Achievements, Pet?.Id,
            PetExperience.Select(pair => (pair.Key, pair.Value)), PetNames.Select(pair => (pair.Key, pair.Value)),
            Classes.Select(c => c.Id), HomeSkillOrder, JourneyStep, JourneyTaken,
            Waypoints.Select(i => Story?.Places[i].Id).Where(id => id != null).Concat(OpenStones.Select(s => World.StoneId(s.Biome))),
            StoryChoices.Select(pair => (pair.Key, pair.Value)), SideStories(), Look, PlayedSeconds, CreatedAt, LastPlayedAt, Visited,
            GatePassed >= 0 && GatePassed < LevelGates.All.Count ? LevelGates.All[GatePassed].Boss : "", SealedExperience,
            _autoSkills.Select(s => s.Id), _skillSets.Select(set => set == null
                ? ((IReadOnlyList<string>)Array.Empty<string>(), (IReadOnlyList<string>)Array.Empty<string>())
                : ((IReadOnlyList<string>)set.Slots.Select(s => s.Id).ToList(), (IReadOnlyList<string>)set.Auto.Select(s => s.Id).ToList())).ToList(), EndingsSeen,
            Clues.Select(pair => (pair.Key, pair.Value)).ToList(), Asked, Quests.Select(pair => (pair.Key, pair.Value)).ToList());

        // When this character was last played as of its last save: the save's, until SaveCharacter is given a clock.
        public long LastPlayedAt => _lastPlayedAt;

        // Where each begun side story stands, as the save and the host keep it.
        IEnumerable<(string, int, bool)> SideStories() =>
            SideSteps.Select(pair => (pair.Key, pair.Value, SideTaken.Contains(pair.Key)))
                .Concat(SideTaken.Where(chain => !SideSteps.ContainsKey(chain)).Select(chain => (chain, Story?.Chain(chain)?.First.Index ?? 0, true)));

        // The names this player gave their pets (Pets.CleanName), by pet id: kept in the character save only, so other
        // players see the kind's name.
        public IReadOnlyDictionary<string, string> PetNames
        {
            get
            {
                if (_petNames != null) return _petNames;
                _petNames = new Dictionary<string, string>();
                if (Character == null || Character.Length == 0 || _loot == null) return _petNames;
                try
                {
                    foreach (var (pet, name) in CharacterSave.Read(Character, _loot).PetNames) _petNames[pet] = name;
                }
                catch (System.IO.InvalidDataException)
                {
                }
                return _petNames;
            }
        }

        Dictionary<string, string> _petNames;

        // Bumped whenever a name changes, so the screen knows to save the character.
        public int PetNamesVersion { get; private set; }

        public void NamePet(PetDefinition pet, string name)
        {
            if (pet == null) return;
            _ = PetNames;
            string clean = Pets.CleanName(name);
            if (clean.Length == 0 || clean == pet.Name) _petNames.Remove(pet.Id);
            else _petNames[pet.Id] = clean;
            PetNamesVersion++;
        }

        // What the pet is called: the name given, or its kind's.
        public string PetName(PetDefinition pet) => pet == null ? "" : PetNames.TryGetValue(pet.Id, out var name) ? name : pet.Name;

        // The pet following this player, as the snapshots say (PlayerPhase.PetOf).
        public PetDefinition Pet { get; private set; }

        // Each pet's experience by id (Pets.LevelOf): from the save until the host first tells, then as it tells.
        public IReadOnlyDictionary<string, int> PetExperience
        {
            get
            {
                if (_petExperience != null) return _petExperience;
                _petExperience = new Dictionary<string, int>();
                if (Character == null || Character.Length == 0 || _loot == null) return _petExperience;
                try
                {
                    foreach (var (pet, amount) in CharacterSave.Read(Character, _loot).PetExperience) _petExperience[pet] = amount;
                }
                catch (System.IO.InvalidDataException)
                {
                }
                return _petExperience;
            }
        }

        Dictionary<string, int> _petExperience;

        public int PetLevel => Pet == null ? 0 : Pets.LevelOf(PetExperience.TryGetValue(Pet.Id, out int had) ? had : 0);

        public byte[] InviteCommand() => new InventoryCommandMessage(InventoryCommand.Invite, 0).Encode();

        // Moving in (World.Housing.cs), from this client's map: whether the person at (x, y) lives in a fit room, and
        // why they could not move in now (null when they could).
        public bool LivesHere(NpcDefinition npc, int x, int y) => Npcs != null && Map != null && Housing.HomeAt(Map, x, y, PersonTiles) != null;

        public string InviteFault(NpcDefinition npc, int x, int y)
        {
            if (Npcs == null || Map == null) return "곁에 아무도 없다";
            if (HeartsWith(npc) < Housing.InviteHearts) return $"호감 {Housing.InviteHearts}부터 이사를 권할 수 있다";
            if (LivesHere(npc, x, y)) return "이미 방에 산다";
            var near = Bed is (int bx, int by) ? TileMap.Center(bx, by) : Spawn;
            return Housing.FreeRoom(Map, PersonTiles, near) == null ? Housing.NoRoom(Map, PersonTiles, near) : null;
        }

        ICollection<TileType> PersonTiles => Npcs.Npcs.Select(n => n.Tile).ToList();

        public byte[] HatchCommand(MaterialDefinition egg) => new InventoryCommandMessage(InventoryCommand.Hatch, ItemCodec.Index(_loot.Materials, egg)).Encode();

        // The bestiary (Records.cs) and the achievements had: from the save until the host first tells, then as it
        // tells.
        public IReadOnlyDictionary<(RecordKind Kind, string Id), int> Records => RecordsHeld().Records;
        public IReadOnlyCollection<string> Achievements => RecordsHeld().Achievements;

        (Dictionary<(RecordKind Kind, string Id), int> Records, HashSet<string> Achievements) _records;

        (Dictionary<(RecordKind Kind, string Id), int> Records, HashSet<string> Achievements) RecordsHeld()
        {
            if (_records.Records != null) return _records;
            _records = (new Dictionary<(RecordKind, string), int>(), new HashSet<string>());
            if (Character == null || Character.Length == 0 || _loot == null) return _records;
            try
            {
                var saved = CharacterSave.Read(Character, _loot);
                foreach (var (kind, id, count) in saved.Records)
                {
                    if (Enum.TryParse<RecordKind>(kind, out var parsed)) _records.Records[(parsed, id)] = count;
                }
                foreach (string id in saved.Achievements) _records.Achievements.Add(id);
            }
            catch (System.IO.InvalidDataException)
            {
            }
            return _records;
        }

        // What there is to find in a group, as the sheets have it here.
        public IReadOnlyList<(RecordKind Kind, string Id, string Name)> RecordEntries(RecordGroup group) =>
            Game.Core.Records.Entries(group, _monsters, _bosses?.Fights.ToList(), _loot, Tiles);

        // The codex (Core/Codex): the monsters, bosses and items as the sheets here have them. Made when first asked for, and
        // again if the people, the story or the guide were handed over since.
        public Codex Codex
        {
            get
            {
                if (_codex == null || _codexOf != (Npcs, Story, Guide))
                {
                    _codex = new Codex(_monsters, _bosses?.Bosses, _loot, Tiles, Npcs, Story, Guide);
                    _codexOf = (Npcs, Story, Guide);
                }
                return _codex;
            }
        }

        Codex _codex;
        (NpcData, StoryData, GuideData) _codexOf;

        // Experience in each life skill (LifeSkill order): from the save, and as the host tells.
        public int[] LifeExperience => _life ??= ReadLife();

        int[] _life;

        int[] ReadLife()
        {
            var life = new int[LifeSkills.Count];
            if (Character == null || Character.Length == 0 || _loot == null) return life;
            try
            {
                var saved = CharacterSave.Read(Character, _loot).LifeExperience;
                for (int i = 0; i < life.Length && i < saved.Count; i++) life[i] = saved[i];
            }
            catch (System.IO.InvalidDataException)
            {
            }
            return life;
        }

        public int LifeLevel(LifeSkill skill) => LifeSkills.LevelOf(LifeExperience[(int)skill]);

        // The life skills' sheet (Docs/LifeSkills.md): names, bonuses and passives for the view.
        public LifeSkillData LifeSheet => _classes?.Life ?? LifeSkillData.Empty;

        public byte[] RepairCommand() => new InventoryCommandMessage(InventoryCommand.Repair, 0).Encode();

        public byte[] PetAnimalsCommand() => new InventoryCommandMessage(InventoryCommand.PetAnimals, 0).Encode();
        // The story (World.Story.cs, 2026-11-10): its sheets, set before joining, as the host's (the places are carved
        // from them); where the places are; and this player's step, whether it is taken, and the open waypoints.
        public StoryData Story { get; set; }
        public IReadOnlyList<PlaceSite> Places { get; private set; } = Array.Empty<PlaceSite>();
        // The road signposts and the place each points to (GeneratedWorld.Signposts).
        public IReadOnlyList<(int X, int Y, PlaceDefinition Toward)> Signposts { get; private set; } = Array.Empty<(int, int, PlaceDefinition)>();
        public int JourneyStep { get; private set; }
        public bool JourneyTaken { get; private set; }
        public HashSet<int> Waypoints { get; } = new HashSet<int>();
        // The answers this player gave where the story asked, by step index (JourneyMessage).
        public StoryAnswers StoryChoices { get; }
        // Where this player is in each side quest begun (QuestsMessage), by its id, and a counter that moves with them.
        public SortedDictionary<string, QuestState> Quests { get; } = new SortedDictionary<string, QuestState>(StringComparer.Ordinal);
        public int QuestVersion { get; private set; }
        // The endings this player has lived through (Player.EndingsSeen, EB7), and the one it stands in now (0 to 3 for A
        // to D) or -1.
        public int EndingsSeen { get; private set; }
        public int Ending => Story?.EndingOf(JourneyStep, StoryChoices) ?? -1;
        // Where this player is in each begun side story, and the side stories whose step is taken (JourneyMessage).
        public Dictionary<string, int> SideSteps { get; } = new Dictionary<string, int>();
        public HashSet<string> SideTaken { get; } = new HashSet<string>();
        // Goes up whenever the host tells the player's place in the story, for the screen to notice.
        public int JourneyVersion { get; private set; }
        // What this player has found out of how each boss with hints is woken (CluesMessage), by boss.
        public SortedDictionary<string, BossClue> Clues { get; } = new SortedDictionary<string, BossClue>(StringComparer.Ordinal);
        // What this player has asked the people of the story (AskedMessage), by the question's id.
        public SortedSet<string> Asked { get; } = new SortedSet<string>(StringComparer.Ordinal);
        // How far this player has come, for what is said to them (StoryPast).
        public StoryPast Past => new StoryPast(Story, JourneyStep, JourneyTaken, SideSteps, SideTaken, StoryChoices, Records);
        // The questions to show on talking with who, hearing being the step they are giving just now (StoryData.AsksOf).
        public List<StoryAsk> AsksOf(CharacterDefinition who, StoryStep hearing = null) => Story?.AsksOf(who, Past, Asked, hearing) ?? new List<StoryAsk>();

        // The side quests this player has or could have now (Quests.Current), in sheet order. Asked for many times a frame
        // (over heads, on the map, in the goal list), so worked out again only when the story or the quests moved, and now
        // and then for what else opens one (a boss felled).
        public IReadOnlyList<QuestNow> CurrentQuests
        {
            get
            {
                if (Story == null || Story.Quests.Count == 0) return Array.Empty<QuestNow>();
                var seen = (JourneyVersion, QuestVersion, (long)HostTick / World.TicksPerSecond);
                if (_currentQuests == null || seen != _questsSeen)
                {
                    _questsSeen = seen;
                    _currentQuests = Game.Core.Quests.Current(Story, Quests, Past);
                }
                return _currentQuests;
            }
        }
        List<QuestNow> _currentQuests;
        (int, int, long) _questsSeen;
        // The favours the person speaks of now: those to hand in or done but for the telling first, then the new, then those
        // being done.
        public List<QuestNow> QuestsFrom(CharacterDefinition who) => who == null ? new List<QuestNow>()
            : CurrentQuests.Where(q => q.Stage.Who.Id == who.Id && !q.Stage.Silent && q.Stage.OfferedAt(Clock)).OrderBy(q => Reports(q) ? 0 : q.Taken ? 2 : 1).ToList();
        // Whether talking now is what finishes it: a stage that only tells after the first (a report), or one with what it
        // asks in the bag.
        public bool Reports(QuestNow quest) => quest.Stage.Goal == QuestGoal.None || !quest.Taken ? quest.Stage.Index > 0 : quest.Stage.Goal == QuestGoal.Have && HeldFor(quest.Stage) >= quest.Stage.Count;
        // Whether they have a quest to give or to hear of, for the mark over their head.
        public bool HasQuestFor(CharacterDefinition who) => CurrentQuests.Count > 0 && QuestsFrom(who).Any(q => !q.Taken || Reports(q));
        public int HeldFor(QuestStage stage) => stage.Material != null ? Bag.CountOf(stage.Material) : stage.Consumable != null ? Bag.CountOf(stage.Consumable) : 0;
        // The spot in reach that one of them sends to look at, or null (World.LookInQuest).
        public (QuestNow Quest, Vec2 At)? SpotNear()
        {
            foreach (var quest in CurrentQuests)
                if (quest.Taken && quest.Stage.InTime(Clock) && SpotOf(quest.Stage) is Vec2 at && Vec2.Distance(Position, at) <= Game.Core.Quests.LookReach) return (quest, at);
            return null;
        }
        // Where what a quest left stands.
        public Vec2? SpotOf(QuestKeepsake left) => SiteOf(left.Place) is PlaceSite site ? Game.Core.Quests.SpotOf(Map, site, left) : (Vec2?)null;
        // Where the stage's spot to look at is, or null for a stage without one.
        public Vec2? SpotOf(QuestStage stage) => stage.Goal == QuestGoal.Look && SiteOf(stage.Place) is PlaceSite site ? Game.Core.Quests.SpotOf(Map, site, stage) : (Vec2?)null;

        public byte[] TalkQuestCommand(QuestDefinition quest) => new InventoryCommandMessage(InventoryCommand.TalkQuest, 0, index: quest.Index).Encode();
        public byte[] ChooseQuestCommand(QuestDefinition quest, int choice) => new InventoryCommandMessage(InventoryCommand.ChooseQuest, 0, index: quest.Index * QuestSheet.ChoiceStep + choice).Encode();
        public byte[] LookQuestCommand(QuestDefinition quest) => new InventoryCommandMessage(InventoryCommand.LookQuest, 0, index: quest.Index).Encode();
        bool _cluesTold;
        // What the player last said to themselves on being stuck (boss_hints.csv think), and how many times they have, for
        // the screen to notice. Nobody else is told.
        public string Thought { get; private set; } = "";
        public int ThoughtVersion { get; private set; }
        public BossClue ClueOf(string boss) => Clues.TryGetValue(boss, out var clue) ? clue : null;
        // The hints of the boss, or null with none in the sheet.
        public BossHints HintsOf(string boss) => Story?.Hints.FirstOrDefault(h => h.Boss == boss);
        // Whether the person has something new to tell of a boss (StoryData.HintFrom), and what they told last.
        public BossHint HintFrom(CharacterDefinition who) => who == null ? null : Story?.HintFrom(who, Clues);
        public BossHint HeardFrom(CharacterDefinition who) => who == null ? null : Story?.HeardFrom(who, Clues);

        public StoryStep CurrentStep => Story?.Step(JourneyStep) is StoryStep step && step.Chain.Length == 0 ? step : null;
        // The steps this player has now, main then side, and whether each is taken (StoryData.Current).
        public List<(StoryStep Step, bool Taken)> CurrentSteps => Story?.Current(JourneyStep, JourneyTaken, SideSteps, SideTaken) ?? new List<(StoryStep, bool)>();
        // The step the person gives this player now, if any.
        public (StoryStep Step, bool Taken)? StepGivenBy(CharacterDefinition who) =>
            who == null ? null : Story?.GivenBy(who, JourneyStep, JourneyTaken, SideSteps, SideTaken);
        // A boss's attack by their ids in the sheet, or null.
        public BossAttack BossAttackOf(string boss, string attack) =>
            _bosses?.Bosses.FirstOrDefault(b => b.Id == boss)?.Attacks.FirstOrDefault(a => a.Id == attack);

        public BossDefinition BossKind(string id) => _bosses?.Bosses.FirstOrDefault(b => b.Id == id);

        public string BossName(string id) => _bosses?.Bosses.FirstOrDefault(b => b.Id == id)?.Name ?? id;
        public PlaceSite SiteOf(PlaceDefinition place) => place == null ? null : Places.FirstOrDefault(p => p.Definition == place);
        // The person as they are for this player now: their name, look and place after the ending they chose. What the screens
        // say of a step's or a quest's person comes from here, as what stands in the world does (PlaceSite.PeopleAt).
        public CharacterDefinition Now(CharacterDefinition who) => who?.As(StoryChoices);
        // Where a step or a quest leads now, or null for none (LeadsTo).
        public PlaceSite SiteOf(StoryStep step, bool taken) => step == null ? null : SiteOf(step.LeadsTo(taken, StoryChoices));
        public PlaceSite SiteOf(QuestNow quest) => SiteOf(quest.Stage.LeadsTo(quest.Taken, StoryChoices));
        public (CharacterDefinition Character, Vec2 At)? CharacterNear() => World.CharacterNear(Places, Position, Clock, dayMinutes: DayMinutes, choices: StoryChoices);
        public PlaceSite WaypointNear() => World.WaypointNear(Places, Position);
        public PlaceSite PlaceHere() => Places.FirstOrDefault(p => p.Contains(Position));
        public byte[] TellAllCommand(bool all) => new InventoryCommandMessage(InventoryCommand.TellAll, 0, index: all ? 1 : 0).Encode();
        public byte[] TalkStoryCommand() => new InventoryCommandMessage(InventoryCommand.TalkStory, 0).Encode();

        // Answers what the person of the story asked (World.ChooseInStory, 2026-11-10).
        public byte[] ChooseStoryCommand(int choice) => new InventoryCommandMessage(InventoryCommand.ChooseStory, 0, index: choice).Encode();
        // Asks the person of the story in reach (World.AskInStory).
        public byte[] AskStoryCommand(StoryAsk ask) => new InventoryCommandMessage(InventoryCommand.AskStory, 0, index: ask.Index).Encode();
        // Answers how it ends again at a rift altar (World.ChooseEndingAgain, EB7).
        public byte[] ChooseEndingCommand(int choice) => new InventoryCommandMessage(InventoryCommand.ChooseEnding, 0, index: choice).Encode();
        public byte[] TeleportCommand(PlaceDefinition place) => new InventoryCommandMessage(InventoryCommand.Teleport, 0, index: place.Index).Encode();

        public byte[] LockDoorCommand() => new InventoryCommandMessage(InventoryCommand.LockDoor, 0).Encode();
        public byte[] UnlockDoorCommand() => new InventoryCommandMessage(InventoryCommand.UnlockDoor, 0).Encode();

        // Locked doors as the host last told (World.Locks): who locked each, by its key (y × width + x), and the ones
        // this player locked, which they walk through.
        readonly Dictionary<int, string> _locks = new Dictionary<int, string>();
        readonly HashSet<int> _myDoors = new HashSet<int>();

        // Who locked the door at the tile, or null.
        public string LockOwner(int x, int y) => Map != null && Map.InBounds(x, y) && _locks.TryGetValue(y * Map.Width + x, out var owner) ? owner : null;
        public bool IsMyDoor(int x, int y) => Map != null && Map.InBounds(x, y) && _myDoors.Contains(y * Map.Width + x);

        // The door ahead to lock or unlock (World.DoorAhead), or null.
        public (int X, int Y)? DoorAhead() => Map == null ? null : World.DoorAhead(Map, Position, Facing);

        public byte[] StopCraftCommand() => new InventoryCommandMessage(InventoryCommand.StopCraft, 0).Encode();

        // The people, to name and trade with them (World.Merchant.cs).
        public NpcData Npcs { get; set; }

        // How well this character knows each person, by id: from its save, and as the host tells.
        public Dictionary<string, (int Points, int TalkedDay, int GiftedDay, int RequestDay, int HeartGifts)> Friendships => _friendships ??= ReadFriendships();

        readonly Dictionary<ShopEntry, int> _sold = new Dictionary<ShopEntry, int>();

        // How many more of the row's thing its person takes today, as the host last said (World.SellLeft).
        public int SellLeft(ShopEntry entry) => Math.Max(0, World.DailySellLimit - _sold.GetValueOrDefault(entry));

        Dictionary<string, (int Points, int TalkedDay, int GiftedDay, int RequestDay, int HeartGifts)> _friendships;

        Dictionary<string, (int, int, int, int, int)> ReadFriendships()
        {
            var known = new Dictionary<string, (int, int, int, int, int)>();
            if (Character == null || Character.Length == 0 || _loot == null) return known;
            try
            {
                foreach (var (npc, points, talked, gifted, request, heartGifts) in CharacterSave.Read(Character, _loot).Friendships)
                    known[npc] = (points, talked, gifted, request, heartGifts);
            }
            catch (System.IO.InvalidDataException)
            {
            }
            return known;
        }

        public int Today => Calendar.Day(Clock);

        public int HeartsWith(NpcDefinition npc) => Friendships.TryGetValue(npc.Id, out var f) ? World.HeartsOf(f.Points) : 0;

        public int PointsWith(NpcDefinition npc) => Friendships.TryGetValue(npc.Id, out var f) ? f.Points : 0;

        public bool TalkedToday(NpcDefinition npc) => Friendships.TryGetValue(npc.Id, out var f) && f.TalkedDay == Today;

        public bool GiftedToday(NpcDefinition npc) => Friendships.TryGetValue(npc.Id, out var f) && f.GiftedDay == Today;

        public bool RequestDoneToday(NpcDefinition npc) => Friendships.TryGetValue(npc.Id, out var f) && f.RequestDay == Today;

        // Whether the person has given the heart gift for this many hearts (and so told that story).
        public bool HadHeartGift(NpcDefinition npc, int hearts) => Friendships.TryGetValue(npc.Id, out var f) && (f.HeartGifts & (1 << hearts)) != 0;

        // What the merchant has on sale today (World.ShopFor), or another person.
        public IReadOnlyList<ShopEntry> ShopToday => World.ShopFor(Npcs, Today);

        // The wandering merchant's rows of a biome are those of where their stall stands.
        public IReadOnlyList<ShopEntry> ShopTodayOf(NpcDefinition npc) =>
            World.ShopFor(Npcs, Today, npc, npc != null && npc.Wanders && NpcNear() is (_, int x, int y) ? Biomes[x, y] : (Biome?)null);

        // What the person asks of this player today (World.RequestFor).
        public RequestDefinition RequestOf(NpcDefinition npc) => World.RequestFor(Npcs, npc, HeartsWith(npc), Today);

        public byte[] RequestCommand() => new InventoryCommandMessage(InventoryCommand.Request, 0).Encode();

        // How far through each person's story this player is, by person id, as the host last said; the next step
        // with the person (null when the story is over), and the command that hands it in (World.CompleteStory).
        public IReadOnlyDictionary<string, int> StorySteps => _storySteps;
        readonly Dictionary<string, int> _storySteps = new Dictionary<string, int>();

        public RequestDefinition StoryStepOf(NpcDefinition npc) => World.StoryStepFor(Npcs, npc, _storySteps.TryGetValue(npc.Id, out int done) ? done : 0);

        // The materials something the player is doing still asks for (Docs/Crafting.md 아직 필요, 2026-11-11): the story's
        // step taken that asks to bring something, the next step of each person met whose hearts allow it, and today's
        // requests not yet done; each kind (MaterialDefinition.Kind) with who asks for it (the first) and how many in
        // all. The bag marks these, and putting things into chests nearby leaves them in the bag.
        public Dictionary<MaterialDefinition, (string For, int Count)> NeededMaterials()
        {
            var needed = new Dictionary<MaterialDefinition, (string For, int Count)>();
            void Add(object thing, int count, string asker)
            {
                if (thing is not MaterialDefinition material || count <= 0) return;
                var kind = material.Kind;
                needed[kind] = needed.TryGetValue(kind, out var was) ? (was.For, was.Count + count) : (asker, count);
            }
            foreach (var (step, taken) in CurrentSteps)
            {
                if (taken && step.Goal == StoryGoal.Have) Add(step.Material, step.Count, Now(step.Who).Name);
            }
            foreach (var quest in CurrentQuests)
                if (quest.Taken && quest.Stage.Goal == QuestGoal.Have) Add(quest.Stage.Material, quest.Stage.Count, Now(quest.Stage.Who).Name);
            foreach (var npc in Npcs?.Npcs ?? Enumerable.Empty<NpcDefinition>())
            {
                if (!Friendships.ContainsKey(npc.Id)) continue;
                var story = StoryStepOf(npc);
                if (story != null && HeartsWith(npc) >= story.Hearts)
                {
                    foreach (var (thing, count) in story.Need) Add(thing, count, npc.Name);
                }
                if (RequestDoneToday(npc)) continue;
                var request = RequestOf(npc);
                if (request == null) continue;
                foreach (var (thing, count) in request.Need) Add(thing, count, npc.Name);
            }
            return needed;
        }

        public byte[] StoryCommand() => new InventoryCommandMessage(InventoryCommand.Story, 0).Encode();

        // The crystals in each learned skill, in their slots, as the host last said (Docs/Classes.md, 스킬 변형),
        // and the commands that set one into a free slot or take the one in a slot out.
        public IReadOnlyDictionary<SkillDefinition, List<MaterialDefinition>> Supports => _supports;
        readonly Dictionary<SkillDefinition, List<MaterialDefinition>> _supports = new Dictionary<SkillDefinition, List<MaterialDefinition>>();

        static readonly SupportKind[] NoSupports = new SupportKind[0];

        public IReadOnlyList<SupportKind> SupportsOf(SkillDefinition skill) =>
            skill != null && _supports.TryGetValue(skill, out var gems) && gems.Count > 0
                ? gems.Select(SkillSupports.KindOf).Where(k => k != null).Select(k => k.Value).ToArray()
                : NoSupports;

        public IReadOnlyList<MaterialDefinition> GemsIn(SkillDefinition skill) =>
            skill != null && _supports.TryGetValue(skill, out var gems) ? gems : (IReadOnlyList<MaterialDefinition>)Array.Empty<MaterialDefinition>();

        public int ManaCost(SkillDefinition skill) => SkillSupports.ManaCost(skill, SupportsOf(skill));

        public byte[] SupportCommand(SkillDefinition skill, MaterialDefinition gem) =>
            new InventoryCommandMessage(InventoryCommand.Support, ItemCodec.Index(_loot.Materials, gem) + 1, index: ItemCodec.Index(_classes.Skills, skill)).Encode();

        public byte[] RemoveSupportCommand(SkillDefinition skill, int slot) =>
            new InventoryCommandMessage(InventoryCommand.Support, -slot, index: ItemCodec.Index(_classes.Skills, skill)).Encode();

        public byte[] SortBagCommand() => new InventoryCommandMessage(InventoryCommand.SortBag, 0).Encode();

        // The person whose tile is nearest within reach, and where it is, as World.NpcNear sees it.
        public (NpcDefinition Npc, int X, int Y)? NpcNear()
        {
            if (Npcs == null || Map == null) return null;
            int r = (int)MathF.Ceiling(World.StationReach) + 1;
            int cx = TileMap.Cell(Position.X), cy = TileMap.Cell(Position.Y);
            (NpcDefinition, int, int)? best = null;
            float bestDistance = float.MaxValue;
            foreach (var npc in Npcs.Npcs)
            {
                for (int y = cy - r; y <= cy + r; y++)
                {
                    for (int x = cx - r; x <= cx + r; x++)
                    {
                        if (!Map.InBounds(x, y) || Map[x, y] != npc.Tile) continue;
                        float distance = Vec2.Distance(Position, TileMap.Center(x, y));
                        if (distance > World.StationReach || distance >= bestDistance) continue;
                        best = (npc, x, y);
                        bestDistance = distance;
                    }
                }
            }
            return best;
        }

        public byte[] BuyCommand(ShopEntry entry, int count) =>
            new InventoryCommandMessage(InventoryCommand.Buy, count, index: Npcs.Shop.ToList().IndexOf(entry)).Encode();

        public byte[] SellCommand(object thing, int count) => thing is ConsumableDefinition consumable
            ? new InventoryCommandMessage(InventoryCommand.Sell, (int)StackKind.Consumable + 4 * count, index: ItemCodec.Index(_loot.Consumables, consumable)).Encode()
            : new InventoryCommandMessage(InventoryCommand.Sell, (int)StackKind.Material + 4 * count, index: ItemCodec.Index(_loot.Materials, (MaterialDefinition)thing)).Encode();

        public byte[] SellItemCommand(Item item) => new InventoryCommandMessage(InventoryCommand.SellItem, item.Id).Encode();

        public byte[] GiftCommand(object thing) => thing is ConsumableDefinition consumable
            ? new InventoryCommandMessage(InventoryCommand.Gift, (int)StackKind.Consumable, index: ItemCodec.Index(_loot.Consumables, consumable)).Encode()
            : new InventoryCommandMessage(InventoryCommand.Gift, (int)StackKind.Material, index: ItemCodec.Index(_loot.Materials, (MaterialDefinition)thing)).Encode();

        public byte[] LoadCommand(MaterialDefinition material, int count) =>
            new InventoryCommandMessage(InventoryCommand.Load, count, index: ItemCodec.Index(_loot.Materials, material)).Encode();

        // A tile's name from the tile sheet (tiles.csv), or its type.
        public string TileName(TileType type) => _tiles?.Find(type)?.Name ?? type.ToString();

        public byte[] UnloadCommand() => new InventoryCommandMessage(InventoryCommand.Unload, 0).Encode();

        // Recipes a machine of the kind works through by itself (World.ProcessesOf), as the client knows them.
        public IEnumerable<Recipe> ProcessesOf(TileType kind) => Recipes.Where(r => r.Material != null
            && (kind == TileType.Smelter || kind == TileType.ArcFurnace ? r.Station == TileType.Furnace : (kind == TileType.Keg || kind == TileType.PreservesJar) && r.Station == kind));

        // Whether the recipe is made only by a machine, never by hand (World.MadeByMachine).
        public bool MadeByMachine(Recipe recipe) => recipe.Station is TileType station && _tiles?.Machine(station) != null;

        public byte[] TalkCommand() => new InventoryCommandMessage(InventoryCommand.Talk, 0).Encode();

        // The guide, to name the goals whose rewards come back (GoalReward events carry their index).
        public GuideData Guide { get; set; }

        // The guide goals this character has had rewards for: from its save, and as the host gives them.
        public HashSet<string> ClaimedGoals => _claimed ??= Character != null && Character.Length > 0 && _loot != null
            ? new HashSet<string>(ReadClaims())
            : new HashSet<string>();

        HashSet<string> _claimed;

        IEnumerable<string> ReadClaims()
        {
            try
            {
                return CharacterSave.Read(Character, _loot).ClaimedGoals;
            }
            catch (System.IO.InvalidDataException)
            {
                return Array.Empty<string>();
            }
        }

        public byte[] ClaimGoalCommand(int index) => new InventoryCommandMessage(InventoryCommand.ClaimGoal, 0, index: index).Encode();

        // As of the host's last word (SelfState). The level follows from it.
        public int Experience { get; private set; }
        public int Level => Leveling.LevelFor(Experience);

        // Boss gates (World.Gates.cs, Docs/LevelCurve.md XP2), as of the host's last word: the last passed and the next
        // (LevelGates.All index, -1 none), the experience sealed at the cap, the cap, and the next gate's boss's name.
        public int GatePassed { get; private set; } = -1;
        public int NextGate { get; private set; } = -1;
        public int SealedExperience { get; private set; }
        public int LevelCap => LevelGates.CapAt(NextGate);
        public bool AtLevelCap => NextGate >= 0 && Level >= LevelCap;
        public string NextGateName => NextGate < 0 ? "" : _bosses?.Bosses.FirstOrDefault(b => b.Id == LevelGates.All[NextGate].Boss)?.Name ?? LevelGates.All[NextGate].Boss;
        // How full the seal is, 0 to 1.
        public float SealedProgress => LevelGates.SealLimit(LevelCap) is int limit && limit > 0 ? Math.Min(1f, SealedExperience / (float)limit) : 0;

        public void Receive(byte[] data)
        {
            // While the map is being made (DeferMap) the rest waits, in order, for it.
            if (_welcome != null)
            {
                if (data != null) _held.Add(data);
                return;
            }
            try
            {
                switch (Protocol.TypeOf(data))
                {
                    case MessageType.Welcome:
                        Welcome(WelcomeMessage.Decode(data));
                        break;
                    case MessageType.MapData:
                        TakeMapPart(MapDataMessage.Decode(data));
                        break;
                    case MessageType.Refused:
                        Status = ClientStatus.Refused;
                        RefusedReason = RefusedMessage.Decode(data).Reason;
                        break;
                    case MessageType.Kit:
                        var kit = KitMessage.Decode(data, MessageType.Kit);
                        ApplyKit(kit.Classes, kit.SkillOrder, kit.HomeOrder);
                        ApplyLayout(kit.Auto, kit.Sets);
                        break;
                    case MessageType.Roster:
                        var roster = RosterMessage.Decode(data);
                        _names.Clear();
                        _rosterClasses.Clear();
                        _looks.Clear();
                        foreach (var pair in roster.Looks) _looks[pair.Key] = CharacterLook.Unpack(pair.Value);
                        foreach (var pair in roster.Names) _names[pair.Key] = pair.Value;
                        foreach (var pair in roster.Classes) _rosterClasses[pair.Key] = ClassesAt(pair.Value);
                        break;
                    case MessageType.Inventory:
                        if (_loot != null) ApplyInventory(InventoryMessage.Decode(data, _loot));
                        break;
                    case MessageType.TileChanges:
                        if (Map != null) ApplyTileChanges(TileChangesMessage.Decode(data));
                        break;
                    case MessageType.BossFloor:
                        ApplyFloor(BossFloorMessage.Decode(data));
                        break;
                    case MessageType.CropChanges:
                        if (Map != null) ApplyCropChanges(CropChangesMessage.Decode(data));
                        break;
                    case MessageType.Chest:
                        if (_loot != null) Chest = ChestMessage.Decode(data, _loot);
                        break;
                    case MessageType.Stock:
                        _stock.Clear();
                        foreach (var (material, count) in StockMessage.Decode(data).Stock)
                        {
                            if (_loot != null && material < _loot.Materials.Count) _stock[_loot.Materials[material]] = count;
                        }
                        break;
                    case MessageType.Records:
                        var told = RecordsMessage.Decode(data);
                        var held = (new Dictionary<(RecordKind, string), int>(), new HashSet<string>());
                        foreach (var (kind, index, count) in told.Records)
                        {
                            string id = kind switch
                            {
                                RecordKind.Kill or RecordKind.Felt => index < _monsters.Monsters.Count ? _monsters.Monsters[index].Id : null,
                                RecordKind.Boss or RecordKind.FeltBoss => _bosses != null && index < _bosses.Bosses.Count ? _bosses.Bosses[index].Id : null,
                                RecordKind.Found => _loot != null && index < _loot.Materials.Count ? _loot.Materials[index].Id : null,
                                RecordKind.Dungeon => DungeonSheet.KeyOfIndex(index),
                                RecordKind.Rift => index < World.RiftRecordIds.Length ? World.RiftRecordIds[index] : null,
                                _ => _loot != null && index < _loot.Bases.Count ? _loot.Bases[index].Id : null,
                            };
                            if (id != null) held.Item1[(kind, id)] = count;
                        }
                        foreach (int index in told.Achievements)
                        {
                            if (index < Game.Core.Records.Achievements.Count) held.Item2.Add(Game.Core.Records.Achievements[index].Id);
                        }
                        _records = held;
                        var grown = new Dictionary<string, int>();
                        foreach (var (pet, amount) in told.Pets)
                        {
                            var known = Pets.ByIndex(pet);
                            if (known != null) grown[known.Id] = amount;
                        }
                        _petExperience = grown;
                        break;
                    case MessageType.Life:
                        var lifeMessage = LifeMessage.Decode(data);
                        var experience = lifeMessage.Experience;
                        for (int i = 0; i < LifeExperience.Length && i < experience.Count; i++) LifeExperience[i] = experience[i];
                        break;
                    case MessageType.Friendships:
                        var friendships = FriendshipsMessage.Decode(data);
                        foreach (var (npc, points, talked, gifted, request, heartGifts) in friendships.Friendships)
                        {
                            if (Npcs != null && npc < Npcs.Npcs.Count) Friendships[Npcs.Npcs[npc].Id] = (points, talked, gifted, request, heartGifts);
                        }
                        _sold.Clear();
                        foreach (var (entry, count) in friendships.Sold)
                        {
                            if (Npcs != null && entry < Npcs.Shop.Count) _sold[Npcs.Shop[entry]] = count;
                        }
                        break;
                    case MessageType.Production:
                        var production = ProductionMessage.Decode(data);
                        ProductionMinutes = production.Minutes;
                        Production = production.Made
                            .Select(p => (p.Kind == 1
                                ? (object)(_loot != null && p.Index < _loot.Consumables.Count ? _loot.Consumables[p.Index] : null)
                                : _loot != null && p.Index < _loot.Materials.Count ? _loot.Materials[p.Index] : null, p.Count))
                            .Where(p => p.Item1 != null)
                            .ToList();
                        break;
                    case MessageType.Machines:
                        // The host sends what changed (2026-11-09): each one replaces what was heard of it before.
                        foreach (var machine in MachinesMessage.Decode(data).Machines) _machineStates[machine.Y * 65536 + machine.X] = (machine, HostTick);
                        break;
                    case MessageType.Journey:
                        var journey = JourneyMessage.Decode(data);
                        JourneyStep = journey.Step;
                        JourneyTaken = journey.Taken;
                        Waypoints.Clear();
                        foreach (int index in journey.Waypoints) Waypoints.Add(index);
                        StoryChoices.Clear();
                        foreach (var (at, choice) in journey.Choices) StoryChoices[at] = choice;
                        EndingsSeen = journey.EndingsSeen;
                        SideSteps.Clear();
                        SideTaken.Clear();
                        foreach (var (chain, at, taken) in journey.Sides)
                        {
                            SideSteps[chain] = at;
                            if (taken) SideTaken.Add(chain);
                        }
                        JourneyVersion++;
                        break;
                    case MessageType.Asked:
                        Asked.Clear();
                        Asked.UnionWith(AskedMessage.Decode(data).Asked);
                        break;
                    case MessageType.Quests:
                        foreach (var (id, state) in QuestsMessage.Decode(data).Quests) Quests[id] = state;
                        QuestVersion++;
                        break;
                    case MessageType.Clues:
                        // The first tells what is already so (a save come back to); after it, a new stage is news.
                        var before = new Dictionary<string, BossClue>(Clues);
                        Clues.Clear();
                        foreach (var (boss, clue) in CluesMessage.Decode(data).Clues)
                        {
                            Clues[boss] = clue;
                            string thought = _cluesTold ? HintsOf(boss)?.ThoughtOn(before.TryGetValue(boss, out var had) ? had : null, clue) ?? "" : "";
                            if (thought.Length == 0) continue;
                            Thought = thought;
                            ThoughtVersion++;
                        }
                        _cluesTold = true;
                        break;
                    case MessageType.Pois:
                        ApplyPois(PoisMessage.Decode(data));
                        break;
                    case MessageType.Dungeons:
                        ApplyDungeons(DungeonsMessage.Decode(data));
                        break;
                    case MessageType.Locks:
                        _locks.Clear();
                        _myDoors.Clear();
                        if (Map == null) break;
                        foreach (var (x, y, owner, mine) in LocksMessage.Decode(data).Locks)
                        {
                            if (!Map.InBounds(x, y)) continue;
                            _locks[y * Map.Width + x] = owner;
                            if (mine) _myDoors.Add(y * Map.Width + x);
                        }
                        break;
                    case MessageType.Snapshot:
                        if (Status == ClientStatus.Playing) Apply(SnapshotMessage.Decode(data));
                        break;
                }
            }
            catch (Exception e) when (e is IOException || e is InvalidDataException || e is ArgumentException)
            {
                // A garbled message is dropped; the next snapshot replaces it.
            }
        }

        // How many times the host has put the local player somewhere else itself (a skill that moves its user, a shove, a
        // door): the screen carries the eye over each (SelfGlide).
        public int Corrections => _seenCorrections;

        // The player's own dodge roll (World.Roll.cs), begun here first like their walking: ticks of it left, the
        // rolls ready and the ticks until the next may begin, the way it goes, and how many have begun (for the screen to play each once).
        public int RollTicks { get; private set; }
        public RollCharges RollCharges => _rollCharges;
        RollCharges _rollCharges = RollCharges.Full;
        public int RollCooldown => _rollCharges.Wait;
        // The input the last roll began with. The host hears of a roll late, so its count of them is taken only this long
        // after one, and only when it is off by half a charge: a roll it never took, or one it took that is not known here.
        int _rolledAt = -RollSettleTicks;
        const int RollSettleTicks = World.TicksPerSecond;
        public Vec2 RollDirection { get; private set; }
        public int Rolls { get; private set; }
        public bool Rolling => RollTicks > 0;
        // The speed the local player carries from tick to tick, tiles a second: what keeps them sliding on ice
        // (PlayerMotor.Step).
        public Vec2 Velocity { get; private set; }
        public bool CanRoll => Status == ClientStatus.Playing && !IsDead && RollCooldown == 0;

        // One fixed tick of the local player. Returns the input message to send to the host, or null before joining.
        // roll: the roll key or button was pressed this tick; it goes the way of move, or the way the player faces.
        public byte[] Step(Vec2 move, Vec2 aim, bool attack, bool roll = false)
        {
            if (Status != ClientStatus.Playing) return null;
            PreviousPosition = Position;
            _rollCharges.Tick();
            if (IsDead)
            {
                RollTicks = 0;
                Velocity = Vec2.Zero;
            }
            else if (RideOf(PlayerId) is var (_, rideAt, rideWay))
            {
                // On a minecart (World.Travel.cs): carried along the rails as the host reckons it, no walking or rolling.
                Position = rideAt;
                Facing = rideWay;
                Velocity = Vec2.Zero;
                RollTicks = 0;
            }
            else if (Swallowed)
            {
                // Where the host has them: inside it, wherever it swims.
                Position = _snapshots[_snapshots.Count - 1].Self.Position;
                if (aim.LengthSquared > 1e-6f) Facing = aim.Normalized;
                Velocity = Vec2.Zero;
                RollTicks = 0;
            }
            else
            {
                if (aim.LengthSquared > 1e-6f) Facing = aim.Normalized;
                if (roll && CanRoll && _rollCharges.Spend())
                {
                    RollDirection = move.LengthSquared > 1e-6f ? move.Normalized : Facing;
                    RollTicks = World.RollTicks;
                    _rolledAt = _sequence;
                    Rolls++;
                }
                if (Rolling)
                {
                    Position = PlayerMotor.Roll(Map, Position, RollDirection,
                        World.RollSlow((SelfStatus & StatusBits.Chilled) != 0, (SelfStatus & StatusBits.Snared) != 0), _myDoors);
                    // A roll that ends on ice slides on at a walk.
                    Velocity = RollDirection * MoveSpeed;
                }
                else
                {
                    var velocity = Velocity;
                    Position = PlayerMotor.Step(Map, Position, ref velocity, move, MoveSpeed, _myDoors);
                    Velocity = velocity;
                }
                // A circle that drags (HazardShape.Pull) moves this player here as it does on the host.
                if (_snapshots.Count > 0)
                {
                    var latest = _snapshots[_snapshots.Count - 1];
                    foreach (var hazard in latest.Hazards)
                    {
                        if (hazard.Shape == HazardShape.Pull && HostTick <= latest.Tick + hazard.TicksLeft)
                        {
                            if (!World.RollsThrough(hazard.Width, Rolling)) Position = World.PullStep(Map, Position, hazard.Position, hazard.Size, hazard.Width, _myDoors);
                        }
                        // R3: a push out of a middle, a sand pit's drag, a thread stretched too far (whichever end is
                        // this player's: told by where the host last had them).
                        else if (hazard.Shape == HazardShape.Push && HostTick <= latest.Tick + hazard.TicksLeft)
                            Position = World.PushStep(Map, Position, hazard.Position, hazard.Size, hazard.Width, _myDoors);
                        // N8: a floor that carries it round.
                        else if (hazard.Shape == HazardShape.Belt && HostTick <= latest.Tick + hazard.TicksLeft)
                            Position = World.BeltStep(Map, Position, hazard.Position, hazard.Width, hazard.Size, hazard.Direction.X, _myDoors);
                        else if (hazard.Shape == HazardShape.Pit && HostTick <= latest.Tick + hazard.TicksLeft)
                            Position = World.PitStep(Map, Position, hazard.Position, hazard.Size, _myDoors);
                        else if (hazard.Shape == HazardShape.Tether && HostTick <= latest.Tick + hazard.TicksLeft)
                        {
                            var end = hazard.Position + hazard.Direction * hazard.Size;
                            var me = latest.Self.Position;
                            if (Vec2.Distance(end, me) < 1) Position = World.ThreadStep(Map, Position, hazard.Position, _myDoors);
                            else if (Vec2.Distance(hazard.Position, me) < 1) Position = World.ThreadStep(Map, Position, end, _myDoors);
                        }
                    }
                    if (latest.Props != null)
                        foreach (var prop in latest.Props)
                            if (prop.Kind == PropKind.Pit) Position = World.PitStep(Map, Position, prop.Position, prop.Radius, _myDoors);
                    // A dragon's trunk is not walked through.
                    if (latest.Props != null && !Rolling)
                    {
                        var out_ = World.OutOfHydra(latest.Props, World.OutOfDragon(latest.Props, Position, World.PlayerRadius, World.TrunkGive), World.PlayerRadius, World.TrunkGive);
                        if (Vec2.Distance(out_, Position) > 1e-3f) Position = Collision.Resolve(Map, out_, World.PlayerRadius);
                    }
                }
            }
            if (!Map.InPocket(Position)) Visited = BiomeVisits.Mark(Visited, Biomes.At(Position));
            _sequence++;
            int age = Rolling ? World.RollTicks - RollTicks + 1 : 0;
            if (Rolling) RollTicks--;
            return new InputMessage(_sequence, Position, Facing, attack && !IsDead, age, RollDirection).Encode();
        }

        // Moves the clock that other entities are drawn at. Call once per rendered frame.
        public void AdvanceRenderClock(float seconds)
        {
            if (_snapshots.Count == 0) return;
            _sinceLatest += seconds;
            double target = _snapshots[_snapshots.Count - 1].Tick - InterpolationDelayTicks;
            _renderTick += seconds * World.TicksPerSecond;
            // Far off (first snapshot, a stall, a burst) jumps; a small drift is eased out so motion stays smooth.
            if (Math.Abs(_renderTick - target) > World.TicksPerSecond / 2.0) _renderTick = target;
            else _renderTick += (target - _renderTick) * 0.05;
        }

        // The snapshots on either side of that tick, and how far it is from the one to the other.
        (SnapshotMessage Older, SnapshotMessage Newer, float T) Around(double tick)
        {
            int after = _snapshots.FindIndex(s => s.Tick > tick);
            var newer = after < 0 ? _snapshots[_snapshots.Count - 1] : _snapshots[after];
            var older = after <= 0 ? newer : _snapshots[after - 1];
            return (older, newer, newer.Tick == older.Tick ? 1 : (float)Math.Clamp((tick - older.Tick) / (newer.Tick - older.Tick), 0, 1));
        }

        // Where that boss was between the last time this was asked and what Others shows now, in order: a frame may take it
        // to the end of one line and over to the next, and what it leaves behind it must not cut the corner.
        public void RunnerWay(int id, List<Vec2> way)
        {
            double until = _renderTick + RunnerSoonerTicks;
            foreach (var snapshot in _snapshots)
            {
                if (snapshot.Tick <= _runnerAsked || snapshot.Tick >= until) continue;
                foreach (var entity in snapshot.Entities)
                    if (entity.Id == id) way.Add(entity.Position);
            }
            _runnerAsked = until;
        }

        // Everyone but the local player, interpolated at the render clock.
        public List<EntityView> Others()
        {
            var views = new List<EntityView>();
            if (_snapshots.Count == 0) return views;

            var (older, newer, t) = Around(_renderTick);
            var before = older.Entities.ToDictionary(e => e.Id);
            float usual = t;

            foreach (var listed in newer.Entities)
            {
                if (listed.Id == PlayerId) continue;
                var entity = listed;
                t = usual;
                if (listed.Kind == EntityKind.Boss && _bosses.Bosses[listed.Type].Id == Runner)
                {
                    var (soonOlder, soonNewer, soon) = Around(_renderTick + RunnerSoonerTicks);
                    foreach (var past in soonOlder.Entities)
                        if (past.Id == listed.Id) before[listed.Id] = past;
                    foreach (var next in soonNewer.Entities)
                        if (next.Id == listed.Id) (entity, t) = (next, soon);
                }
                var position = before.TryGetValue(entity.Id, out var then) ? Vec2.Lerp(then.Position, entity.Position, t) : entity.Position;
                var shown = t < 0.5f && before.ContainsKey(entity.Id) ? then : entity;
                views.Add(new EntityView(
                    entity.Id,
                    entity.Kind,
                    entity.Kind == EntityKind.Monster ? _monsters.Monsters[entity.Type] : null,
                    entity.Kind == EntityKind.Boss ? _bosses.Bosses[entity.Type] : null,
                    entity.IsPlayer && _names.TryGetValue(entity.Id, out string name) ? name : "",
                    position,
                    shown.Facing,
                    shown.Health,
                    shown.MaxHealth,
                    shown.State,
                    shown.Phase,
                    entity.Kind == EntityKind.Drop && entity.State < DropState.Material ? _loot.Bases[entity.Type] : null,
                    entity.Kind == EntityKind.Drop && entity.State == DropState.Rune ? _loot.Runes[entity.Type] : null,
                    entity.Kind == EntityKind.Drop && entity.State == DropState.Consumable ? _loot.Consumables[entity.Type] : null,
                    entity.Kind == EntityKind.Drop && entity.State == DropState.Material ? _loot.Materials[entity.Type] : null,
                    entity.IsPlayer && entity.Type > 0 ? _loot.Bases[entity.Type - 1] : null,
                    entity.Kind == EntityKind.Minion ? _classes.Skills[entity.Type] : null,
                    entity.Elite,
                    entity.IsPlayer ? LookOf(entity.Id).Packed : 0,
                    shown.Aim,
                    entity.Flags,
                    entity.IsPlayer && entity.Elite > 0 ? _loot.Bases[entity.Elite - 1] : null));
            }
            return views;
        }

        // Seconds until the skill in the slot is ready, and until its buff runs out, counting down between snapshots.
        public float CooldownLeft(int slot) => SkillTimeLeft(_cooldowns, slot);

        // Whether the mana the host last said is enough for the skill in the slot.
        // Mana enough, and for a berserker's skill health above its cost and rage enough (World.Berserker.cs; 피의 광란's
        // free skills are the host's to know, so they look short of health a while).
        public bool HasManaFor(int slot) => slot >= 0 && slot < Skills.Count && Mana >= ManaCost(Skills[slot])
            && (Skills[slot].HealthCost <= 0 || Health > MaxHealth * Skills[slot].HealthCost / 100f) && (Mechanic?.Id != ClassMechanics.Rage || MechanicValue >= Skills[slot].RageCost);

        public float BuffLeft(int slot) => SkillTimeLeft(_buffs, slot);

        float SkillTimeLeft(int[] ticks, int slot)
        {
            if (slot < 0 || slot >= ticks.Length) return 0;
            return (float)Math.Max(0, (ticks[slot] - (HostTick - _skillsTick)) / World.TicksPerSecond);
        }

        // The message that uses the skill in the slot, or null when it plainly cannot be used yet. The cooldown
        // starts on screen at once; the host decides and the next snapshot says what really happened.
        public byte[] SkillCommand(int slot, Vec2 aim)
        {
            if (Status != ClientStatus.Playing || IsDead || slot < 0 || slot >= Skills.Count || CooldownLeft(slot) > 0 || !HasManaFor(slot)) return null;
            var skill = Skills[slot];
            var fork = ForkOf(skill);
            int cooldown = Math.Max(1, SkillRules.CooldownTicks(skill, PowerOf(skill), Stats.CooldownRecoveryFor(skill.Tags), SkillSupports.CooldownFactor(SupportsOf(skill)))
                + (int)Math.Round((fork?.Cooldown ?? 0) * World.TicksPerSecond));
            int duration = Math.Max(0, (int)Math.Round(SkillRules.DurationTicks(skill, PowerOf(skill), Stats.SkillDurationFor(skill.Tags)) * SkillSupports.DurationFactor(SupportsOf(skill)))
                + (int)Math.Round((fork?.Duration ?? 0) * World.TicksPerSecond));
            _cooldowns[slot] = SkillRules.WaitTicks(skill, cooldown, duration) + (int)Math.Ceiling(HostTick - _skillsTick);
            Mana -= ManaCost(Skills[slot]);
            return new SkillCommandMessage(slot, aim).Encode();
        }

        // The weapon arts (Docs/Weapons.md 묶음 C): the art of the weapon in hand (null for none), seconds until it and
        // the spare's are ready, counting down between snapshots, and how far a held charge has gathered (0 to 1).
        public WeaponArt Art => Stats?.Kind?.Art;
        public WeaponArt SpareArt => Equipment.Spare?.Base.Kind?.Art;
        public float ArtCooldownLeft => (float)Math.Max(0, (_artCooldown - (HostTick - _skillsTick)) / World.TicksPerSecond);
        public float SpareArtCooldownLeft => (float)Math.Max(0, (_spareArtCooldown - (HostTick - _skillsTick)) / World.TicksPerSecond);
        public float ArtCooldownShare => Art == null ? 0 : Math.Min(1, ArtCooldownLeft / Math.Max(0.01f, Art.Cooldown));
        public bool ArtBusy => _artAge >= 0 || _artHeld;
        public float ArtCharge => Art == null || !Art.Holds || _artAge < 0 ? 0
            : Math.Min(1, (float)((_artAge + (HostTick - _skillsTick)) / World.TicksPerSecond / Math.Max(0.01f, Art.Time)));
        int _artCooldown, _spareArtCooldown, _artAge = -1;
        // The magazine of the gun in hand (0 for a weapon without one): how many shots it holds and has left, and how far its
        // loading has come (0 to 1; 1 when it is not loading).
        public int Magazine => Stats?.Kind?.Magazine ?? 0;
        public int Rounds { get; private set; }
        // The rounds in it now, as the host last said (it fills a magazine left alone for the loading time, World.LoadedOf):
        // an emptied one is full the moment its loading is over here, without waiting for the host to say so.
        public int LoadedRounds => Rounds <= 0 && !Reloading ? Magazine : Math.Min(Rounds, Magazine);
        public bool Reloading => Magazine > 0 && ReloadLeft > 0;
        public float ReloadLeft => (float)Math.Max(0, (_reloadTicks - (HostTick - _skillsTick)) / World.TicksPerSecond);
        public float ReloadShare => !Reloading ? 1 : 1 - Math.Min(1, ReloadLeft / Math.Max(0.05f, Stats.ReloadSeconds));
        int _reloadTicks;
        // Pressed and not yet let go (a held art), on this side.
        bool _artHeld;

        // The message that uses the art of the weapon in hand, or null when it plainly cannot (no art, cooling down,
        // dead). Its cooldown starts on screen at once, as a skill's does.
        public byte[] ArtCommand(Vec2 aim)
        {
            var art = Art;
            if (Status != ClientStatus.Playing || IsDead || art == null || ArtCooldownLeft > 0 || ArtBusy) return null;
            _artCooldown = World.Ticks(art.Cooldown) + (int)Math.Ceiling(HostTick - _skillsTick);
            _artHeld = art.Holds;
            return new SkillCommandMessage(SkillCommandMessage.ArtPress, aim).Encode();
        }

        // The ultimate slot (Docs/ClassW0.md W0b): the learned ultimate in it (null for none), seconds until it is ready
        // and that as a share of its whole cooldown, counting down between snapshots, and whether its guard is on.
        public SkillDefinition Ultimate => ClassRules.UltimateOf(Classes, s => RankOf(s) > 0);
        public float UltimateCooldownLeft => (float)Math.Max(0, (_ultimateCooldown - (HostTick - _skillsTick)) / World.TicksPerSecond);
        public float UltimateCooldownShare => Ultimate is SkillDefinition u ? Math.Min(1, UltimateCooldownLeft / Math.Max(0.01f, u.Cooldown)) : 0;
        public bool UltimateReady => Ultimate != null && UltimateCooldownLeft <= 0 && Mana >= ManaCost(Ultimate);
        public bool Guarded => _guardTicks - (HostTick - _skillsTick) > 0;
        int _ultimateCooldown, _guardTicks;

        // The class's own rule (Docs/ClassW0.md W0c): the first class's that has one (null for none), and its state as
        // the host last said.
        public ClassMechanic Mechanic => ClassMechanics.Of(Classes);
        public int MechanicValue { get; private set; }

        // The message that uses the ultimate, or null when it plainly cannot (none learned, cooling down, dead, short of
        // mana). Its cooldown starts on screen at once; the host decides.
        public byte[] UltimateCommand(Vec2 aim)
        {
            var ultimate = Ultimate;
            if (Status != ClientStatus.Playing || IsDead || ultimate == null || !UltimateReady) return null;
            _ultimateCooldown = SkillRules.CooldownTicks(ultimate, PowerOf(ultimate), Stats.CooldownRecoveryFor(ultimate.Tags)) + (int)Math.Ceiling(HostTick - _skillsTick);
            Mana -= ManaCost(ultimate);
            return new SkillCommandMessage(SkillCommandMessage.Ultimate, aim).Encode();
        }

        // Letting go of a held art (a greatsword's charge); null when nothing is held.
        public byte[] ArtReleaseCommand(Vec2 aim)
        {
            if (!_artHeld) return null;
            _artHeld = false;
            return new SkillCommandMessage(SkillCommandMessage.ArtRelease, aim).Encode();
        }

        // A player's look: this player's own, or another's as the host's roster has it (the default until it comes).
        public CharacterLook LookOf(int playerId) =>
            playerId == PlayerId ? Look : _looks.TryGetValue(playerId, out var look) ? look : CharacterLook.Default;

        readonly Dictionary<int, CharacterLook> _looks = new Dictionary<int, CharacterLook>();

        // Whether the player's look is known: this player's own always, another's once the host's roster has carried it.
        // Until then the screen tells the others apart by a tunic colour, as before looks (0.108.0).
        public bool KnowsLookOf(int playerId) => playerId == PlayerId || _looks.ContainsKey(playerId);

        // Another player's classes as the host's roster has them, and the skill in one of their slots.
        public IReadOnlyList<ClassDefinition> ClassesOf(int playerId) =>
            playerId == PlayerId ? Classes
            : _rosterClasses.TryGetValue(playerId, out var classes) ? classes
            : (IReadOnlyList<ClassDefinition>)Array.Empty<ClassDefinition>();

        // Another player's slots are learned from the skills they are seen using (SkillUsed names the skill); until
        // then, their classes' first skills stand in.
        public SkillDefinition SkillOf(int playerId, int slot)
        {
            if (playerId != PlayerId && _seenSlots.TryGetValue(playerId, out var seen) && seen.TryGetValue(slot, out var used)) return used;
            if (playerId == PlayerId && slot == ClassRules.UltimateSlot) return Ultimate;
            var skills = playerId == PlayerId ? Skills : ClassRules.SkillsFor(ClassesOf(playerId));
            return slot >= 0 && slot < skills.Count ? skills[slot] : null;
        }

        readonly Dictionary<int, Dictionary<int, SkillDefinition>> _seenSlots = new Dictionary<int, Dictionary<int, SkillDefinition>>();

        // The skill a SkillUsed or SkillLearned event names (its Target), or null.
        public SkillDefinition SkillNamed(int target) =>
            _classes != null && target > 0 && target <= _classes.Skills.Count ? _classes.Skills[target - 1] : null;

        // The skill with this id in the sheet, or null.
        public SkillDefinition SkillNamed(string id)
        {
            for (int i = 0; _classes != null && i < _classes.Skills.Count; i++)
                if (_classes.Skills[i].Id == id) return _classes.Skills[i];
            return null;
        }

        // Every skill of the chosen classes, in the order ClassRules.AllSkillsFor gives (the order SkillOrder counts in).
        public IReadOnlyList<SkillDefinition> ClassSkills => ClassRules.AllSkillsFor(Classes);

        // The ranks of the skills this player has learned, as the host last said (Docs/Classes.md, 스킬 포인트와 단계).
        public IReadOnlyDictionary<SkillDefinition, int> SkillRanks => _skillRanks;
        readonly Dictionary<SkillDefinition, int> _skillRanks = new Dictionary<SkillDefinition, int>();

        public int RankOf(SkillDefinition skill) => skill != null && _skillRanks.TryGetValue(skill, out int rank) ? rank : 0;

        // The fork picked for each skill at rank 5 (1 ㄱ, 2 ㄴ; World.ChooseFork), as the host last said.
        readonly Dictionary<SkillDefinition, int> _skillForks = new Dictionary<SkillDefinition, int>();

        public int ForkChoiceOf(SkillDefinition skill) => skill != null && _skillForks.TryGetValue(skill, out int fork) ? fork : 0;

        public SkillFork ForkOf(SkillDefinition skill) => skill?.ForkOf(ForkChoiceOf(skill));

        // Whether a fork may be picked for the skill now: it has two, is at its top rank and none is picked.
        public bool CanFork(SkillDefinition skill) => skill != null && skill.HasFork && RankOf(skill) >= SkillRules.MaxRank && ForkChoiceOf(skill) == 0;

        public byte[] ChooseForkCommand(SkillDefinition skill, int choice) =>
            new InventoryCommandMessage(InventoryCommand.Fork, choice, index: ItemCodec.Index(_classes.Skills, skill)).Encode();

        public int SkillPoints => SkillRules.PointsLeft(Level, _skillRanks);

        // The rank the skill works at, the learned one and what the passive tree and gear add (SkillRules.Power).
        public int PowerOf(SkillDefinition skill) => SkillRules.Power(RankOf(skill), Stats, skill);

        // What forgetting every skill costs now (World.ResetSkills), and the command.
        public int SkillResetCost => SkillRules.SpentPoints(_skillRanks) * SkillRules.ResetCoinsPerPoint;

        public byte[] ResetSkillsCommand() => new InventoryCommandMessage(InventoryCommand.ResetSkills, 0).Encode();

        public bool CanRaise(SkillDefinition skill) => SkillRules.CanRaise(skill, Classes, Level, SkillPoints, RankOf(skill));

        public byte[] LearnSkillCommand(SkillDefinition skill) =>
            new InventoryCommandMessage(InventoryCommand.LearnSkill, 0, index: ItemCodec.Index(_classes.Skills, skill)).Encode();

        // The host's current tick as best this client can tell: the newest snapshot plus the time since it came.
        public double HostTick =>
            _snapshots.Count == 0 ? 0 : _snapshots[_snapshots.Count - 1].Tick + Math.Min(_sinceLatest, MaxGuessSeconds) * World.TicksPerSecond;

        // Projectiles moved on to where they are now.
        public List<ProjectileView> Projectiles()
        {
            var views = new List<ProjectileView>();
            if (_snapshots.Count == 0) return views;
            var latest = _snapshots[_snapshots.Count - 1];
            float seconds = (float)((HostTick - latest.Tick) / World.TicksPerSecond);
            foreach (var projectile in latest.Projectiles)
            {
                views.Add(new ProjectileView(
                    projectile.Id, projectile.Position + projectile.Velocity * seconds, projectile.Velocity, projectile.Radius, projectile.Friendly, projectile.Tags,
                    projectile.Position, projectile.TicksLeft, projectile.Look));
            }
            return views;
        }

        // Where a player's projectile will end as things stand (World.Landing): at the first wall, at the first monster
        // or boss it would touch where the newest snapshot has them, or at the end of its range. The same function and
        // the same numbers as the host's, so the mark is where the host bursts it if nothing moves.
        public Vec2 LandingOf(ProjectileView projectile)
        {
            if (!projectile.Friendly || projectile.TicksLeft <= 0 || _snapshots.Count == 0) return projectile.Position;
            var bodies = new List<(Vec2 At, float Radius)>();
            foreach (var entity in _snapshots[_snapshots.Count - 1].Entities)
            {
                if (entity.IsDead) continue;
                if (entity.Kind == EntityKind.Boss) bodies.Add((entity.Position, _bosses.Bosses[entity.Type].Radius));
                // One under the ground cannot be struck (EntityView.Buried).
                else if (entity.Kind == EntityKind.Monster && !World.EnemyBuried(entity.State)) bodies.Add((entity.Position, _monsters.Monsters[entity.Type].Radius));
            }
            return World.Landing(Map, projectile.Origin, projectile.Velocity, projectile.Radius, projectile.TicksLeft, bodies);
        }

        // Where a boss winding up a burrow or a leap will come down, which is where its rocks fly out from: the middle
        // of the circle it marked as the wind-up began (World.LayHazards lays it at the spot the boss lands on). The
        // circle of the attack's size that lands soonest; null when the boss is not winding one up or none is seen.
        public Vec2? ComesDownAt(EntityView boss)
        {
            var attack = boss.BossAttack;
            if (boss.BossState != BossState.Telegraph || attack == null || attack.Shape != AttackShape.Burrow && attack.Shape != AttackShape.Leap) return null;
            HazardView? best = null;
            foreach (var hazard in Hazards())
            {
                var state = hazard.State;
                // The wire rounds a size to an eighth of a tile.
                if (state.Shape != HazardShape.Circle || Math.Abs(state.Size - attack.Radius) > 0.07f) continue;
                if (best == null || state.TicksLeft < best.Value.State.TicksLeft) best = hazard;
            }
            return best?.State.Position;
        }

        // What stands in the bosses' arenas in view, as of the last snapshot (R2).
        public IReadOnlyList<PropState> Props() => _snapshots.Count == 0 ? SnapshotMessage.NoProps : _snapshots[_snapshots.Count - 1].Props;
        // What the boss is doing in the newest snapshot, the one Props() is from, or null when it is not in view. Others()
        // runs a little behind them, so a thing that goes as its boss wakes is gone while that boss still looks asleep.
        public BossState? NewestBossState(string id)
        {
            if (_snapshots.Count == 0) return null;
            foreach (var entity in _snapshots[_snapshots.Count - 1].Entities)
                if (entity.Kind == EntityKind.Boss && _bosses.Bosses[entity.Type].Id == id) return (BossState)(entity.State & 0x0F);
            return null;
        }

        // Whom the twins of the gate have branded, and with what, as of the last snapshot: you too (World.BossTwin.Marks).
        public IEnumerable<(int Player, BrandKind Kind)> Brands()
        {
            if (_snapshots.Count == 0) yield break;
            foreach (var entity in _snapshots[_snapshots.Count - 1].Entities)
                if (entity.Kind == EntityKind.Player && entity.Aim > 0 && entity.Health > 0) yield return (entity.Id, (BrandKind)entity.Aim);
        }

        // The wardens' wards in view (Docs/ClassW2/warden.md).
        public IReadOnlyList<WardState> Wards() => _snapshots.Count == 0 ? SnapshotMessage.NoWards : _snapshots[_snapshots.Count - 1].Wards;

        // The classes' marks in the newest snapshot (World.Shown.cs).
        public IReadOnlyList<ShownState> Shown() => _snapshots.Count == 0 ? SnapshotMessage.NoShown : _snapshots[_snapshots.Count - 1].Shown;

        // A boss's edge as the screen draws it (R2, BossEdge): its ground's middle (a lair's too), how far its patterns
        // reach there and where the open floor ends, as the host has them; null when it has none yet.
        public (Vec2 Home, float Arena, float Floor, BossEdge Edge)? EdgeOf(EntityView boss)
        {
            var edge = boss.Boss?.Edge;
            if (edge == null || boss.Phase < edge.Phase || boss.BossState == BossState.Dormant) return null;
            var ground = GroundAt(boss.Position);
            if (ground == null || !ground.Holds(boss.Position, 2)) return null;
            float reach = Boss.ReachOf(ground);
            return (ground.Middle, reach, reach - edge.Width, edge);
        }

        // Telegraphs with how far along they are right now; ones that have already landed are left out.
        public List<HazardView> Hazards()
        {
            var views = new List<HazardView>();
            if (_snapshots.Count == 0) return views;
            var latest = _snapshots[_snapshots.Count - 1];
            double now = HostTick;
            foreach (var hazard in latest.Hazards)
            {
                double lands = latest.Tick + hazard.TicksLeft;
                if (now > lands) continue;
                double starts = lands - Math.Max(1, hazard.Duration);
                if (hazard.Shape == HazardShape.Sweep)
                {
                    AddSweep(views, hazard, now - latest.Tick);
                    continue;
                }
                views.Add(new HazardView(hazard, (float)Math.Clamp((now - starts) / Math.Max(1, hazard.Duration), 0, 1)));
            }
            return views;
        }

        // A line that turns (N4), where it has turned to right now. While its boss winds up it is also marked as any line
        // is, filling until it starts to turn; the turning line itself is not Live yet and only shows which way it goes.
        static void AddSweep(List<HazardView> views, HazardState hazard, double ahead)
        {
            var sweep = hazard.Sweep;
            float angle = sweep.AngleAfter(ahead);
            bool changed = sweep.RateTicks >= 0 && ahead >= sweep.RateTicks && !sweep.Held;
            bool live = sweep.Live || changed;
            var now = new SweepState(angle, changed ? sweep.NextRate : sweep.Rate, changed || sweep.RateTicks < 0 ? -1 : (int)Math.Max(0, sweep.RateTicks - ahead), sweep.NextRate, live, sweep.Held);
            var way = Vec2.FromAngle(angle * MathF.PI / 180);
            if (!live)
            {
                int wound = Math.Max(0, hazard.Duration - hazard.TicksLeft);
                int all = Math.Max(1, wound + sweep.RateTicks);
                views.Add(new HazardView(new HazardState(hazard.Id, HazardShape.Line, hazard.Position, way, hazard.Size, hazard.Width, sweep.RateTicks, all,
                    hazard.Harmful, hazard.Warning, hazard.Cause), (float)Math.Clamp((wound + ahead) / all, 0, 1)));
            }
            views.Add(new HazardView(new HazardState(hazard.Id, HazardShape.Sweep, hazard.Position, way, hazard.Size, hazard.Width, hazard.TicksLeft, hazard.Duration,
                hazard.Harmful, hazard.Warning, hazard.Cause, now), live ? 1 : 0));
        }

        // What this player wears and carries, as of the host's last inventory message.
        public Equipment Equipment { get; private set; } = new Equipment();
        public Inventory Bag { get; private set; } = new Inventory();
        // Worked out here the same way the host does, from the gear, classes and buffs it reported.
        public PlayerStats Stats { get; private set; } = PlayerStats.From(new Equipment());
        // Goes up with every inventory message, so a screen knows to redraw.
        public int InventoryVersion { get; private set; }

        public byte[] EquipCommand(int itemId) => new InventoryCommandMessage(InventoryCommand.Equip, itemId).Encode();
        // The second weapon (Docs/Weapons.md, 무기 두 벌).
        public byte[] EquipSpareCommand(int itemId) => new InventoryCommandMessage(InventoryCommand.EquipSpare, itemId).Encode();
        // at: the bag slot to drop it into (a drag), or -1 for the first empty one.
        public byte[] UnequipSpareCommand(int at = -1) => new InventoryCommandMessage(InventoryCommand.UnequipSpare, 0, index: at + 1).Encode();
        public byte[] SwapWeaponsCommand() => new InventoryCommandMessage(InventoryCommand.SwapWeapons, 0).Encode();

        public byte[] UnequipCommand(ItemSlot slot, int at = -1) => new InventoryCommandMessage(InventoryCommand.Unequip, 0, slot, at + 1).Encode();

        // What is in bag slot from to slot to, trading places with what is there (Inventory.Move).
        public byte[] MoveSlotCommand(int from, int to) => new InventoryCommandMessage(InventoryCommand.MoveSlot, from, index: to).Encode();

        public byte[] InsertRuneCommand(int itemId, RuneDefinition rune) =>
            new InventoryCommandMessage(InventoryCommand.InsertRune, itemId, index: ItemCodec.Index(_loot.Runes, rune)).Encode();

        // The message that drinks or eats one, or null when it plainly cannot be used: none in the bag, still waiting,
        // or health already full. The wait starts on screen at once, like a skill's cooldown.
        public byte[] UseConsumableCommand(ConsumableDefinition consumable)
        {
            if (Status != ClientStatus.Playing || _snapshots.Count == 0 || IsDead || consumable == null || Bag.CountOf(consumable) == 0) return null;
            if (ConsumableCooldownLeft > 0 || (Health >= MaxHealth && !consumable.UsableAtFullHealth)) return null;
            if (consumable.RestoresMana && Mana >= MaxMana) return null;
            _consumableCooldown = World.Ticks(consumable.Cooldown) + (int)Math.Ceiling(HostTick - _skillsTick);
            return new InventoryCommandMessage(InventoryCommand.UseConsumable, 0, index: ItemCodec.Index(_loot.Consumables, consumable)).Encode();
        }

        // In the order the crafting list shows them.
        // Every recipe the sheets have; the crafting lists leave out the hidden ones (Recipe.Hidden).
        public IReadOnlyList<Recipe> Recipes => _loot?.Recipes ?? (IReadOnlyList<Recipe>)Array.Empty<Recipe>();

        // Each machine as last heard of and when. One the host has not mentioned for MachineStaleSeconds is out of view
        // or gone; one whose tile is no longer that machine went with it.
        readonly Dictionary<int, (MachineState State, double Tick)> _machineStates = new Dictionary<int, (MachineState State, double Tick)>();
        const double MachineStaleSeconds = 2.5;

        // What machines made lately (World.Production): a MaterialDefinition or ConsumableDefinition each, most first,
        // over ProductionMinutes.
        public IReadOnlyList<(object Made, int Count)> Production { get; private set; } = Array.Empty<(object, int)>();
        public float ProductionMinutes { get; private set; }

        // The machines in view, with conveyor loads moved on to where they are now.
        public List<MachineView> Machines()
        {
            var views = new List<MachineView>(_machineStates.Count);
            foreach (var key in _machineStates.Keys.ToList())
            {
                var (m, heard) = _machineStates[key];
                if (HostTick - heard > MachineStaleSeconds * World.TicksPerSecond || Map != null && Map.InBounds(m.X, m.Y) && Map[m.X, m.Y] != m.Kind)
                {
                    _machineStates.Remove(key);
                    continue;
                }
                var carried = m.Carried >= 0 && _loot != null && m.Carried < _loot.Materials.Count ? _loot.Materials[m.Carried] : null;
                float progress = m.Progress;
                var definition = _tiles?.Machine(m.Kind);
                // Loads move on between messages (twice as fast with power); a generator's fuel does not.
                if (carried != null && definition != null && m.On && !World.IsGenerator(m.Kind))
                {
                    progress = Math.Min(1, progress + (float)((HostTick - heard) / definition.Ticks * (m.Powered ? 2 : 1)));
                }
                bool assembler = World.IsAssembler(m.Kind);
                bool node = World.IsPowerNode(m.Kind);
                bool coop = World.HouseOf(m.Kind) != null;
                int supply = node && m.Setting >= 0 ? m.Setting / 256 : -1;
                int demand = node && m.Setting >= 0 ? m.Setting % 256 : -1;
                var setting = !assembler && !node && !coop && m.Setting >= 0 && _loot != null && m.Setting < _loot.Materials.Count ? _loot.Materials[m.Setting] : null;
                var recipe = assembler && m.Setting >= 0 && _loot != null && m.Setting < _loot.Recipes.Count ? _loot.Recipes[m.Setting] : null;
                var picks = _loot == null ? new List<MaterialDefinition>() : m.Picks.Where(i => i >= 0 && i < _loot.Materials.Count).Select(i => _loot.Materials[i]).ToList();
                views.Add(new MachineView(m.X, m.Y, m.Kind, m.Direction, carried, progress, m.On, setting, m.Powered, recipe, supply, demand, m.Holding, m.Held,
                    coop ? World.AnimalsOf(m.Setting) : 0, picks, coop ? World.AffectionOf(m.Setting) : 0, coop && World.PettedOf(m.Setting)));
            }
            return views;
        }

        // The machine a switch press would turn off or on (World.MachineFacing), as of the host's last word, or null.
        public MachineView? MachineAhead()
        {
            if (Map == null) return null;
            var (x, y) = World.TileAhead(Position, Facing);
            // A big machine's part stands for the machine.
            if (World.AnchorOf(Map, x, y) is (int ax, int ay)) (x, y) = (ax, ay);
            int ux = TileMap.Cell(Position.X);
            int uy = TileMap.Cell(Position.Y);
            MachineView? under = null;
            foreach (var m in Machines())
            {
                if (m.X == x && m.Y == y) return m;
                if (m.X == ux && m.Y == uy) under = m;
            }
            return under;
        }

        // Sets the filter ahead to pass this material straight on, or nothing.
        public byte[] SetFilterCommand(MaterialDefinition material) =>
            new InventoryCommandMessage(InventoryCommand.SetFilter, material == null ? 0 : 1, index: material == null ? 0 : ItemCodec.Index(_loot.Materials, material)).Encode();

        public byte[] RefuelCommand(MaterialDefinition fuel) =>
            new InventoryCommandMessage(InventoryCommand.Refuel, 0, index: ItemCodec.Index(_loot.Materials, fuel)).Encode();

        // Puts all of that material into a chest nearby that holds its kind already (World.StashMaterial).
        public byte[] StashCommand(MaterialDefinition material) =>
            new InventoryCommandMessage(InventoryCommand.Stash, 0, index: ItemCodec.Index(_loot.Materials, material)).Encode();

        public byte[] TillCommand() => new InventoryCommandMessage(InventoryCommand.Till, 0).Encode();

        public byte[] FertilizeCommand() => new InventoryCommandMessage(InventoryCommand.Fertilize, 0).Encode();

        // Casts, lands a biting fish or reels in (World.Fish).
        // While a fish bites, it says how far the bite had gone on this screen when the player pressed.
        public byte[] FishCommand() => new InventoryCommandMessage(InventoryCommand.Fish, Fishing == World.FishingBite ? BiteTicksSeen + 1 : 0).Encode();

        // Where this player's line is at: World.FishingCast while waiting, World.FishingBite while a fish bites, or -1.
        public int Fishing { get; private set; } = -1;

        // While a fish bites: how hard it is, and when (in host ticks) this client heard of the bite.
        public int FishingDifficulty { get; private set; } = 1;
        public double BiteTick { get; private set; }

        // Where the reel gauge's marker is now, as this client shows it (World.GaugeAt).
        public int BiteTicksSeen => (int)Math.Max(0, HostTick - BiteTick);

        public byte[] ToggleMachineCommand() => new InventoryCommandMessage(InventoryCommand.ToggleMachine, 0).Encode();

        // The chest this player stands by and what it holds, or a closed one.
        public ChestMessage Chest { get; private set; } = ChestMessage.Closed;

        public byte[] StoreItemCommand(int itemId) => new InventoryCommandMessage(InventoryCommand.StoreItem, itemId).Encode();

        public byte[] TakeItemCommand(int itemId) => new InventoryCommandMessage(InventoryCommand.TakeItem, itemId).Encode();

        public byte[] StoreStackCommand(StackKind kind, object definition) => StackCommand(InventoryCommand.StoreStack, kind, definition);

        public byte[] TakeStackCommand(StackKind kind, object definition) => StackCommand(InventoryCommand.TakeStack, kind, definition);

        byte[] StackCommand(InventoryCommand command, StackKind kind, object definition)
        {
            int index = kind switch
            {
                StackKind.Rune => ItemCodec.Index(_loot.Runes, (RuneDefinition)definition),
                StackKind.Consumable => ItemCodec.Index(_loot.Consumables, (ConsumableDefinition)definition),
                _ => ItemCodec.Index(_loot.Materials, (MaterialDefinition)definition),
            };
            return new InventoryCommandMessage(command, (int)kind, index: index).Encode();
        }

        // The station the recipe needs and does not have in reach, or null when it can be made here.
        public TileType? MissingStation(Recipe recipe) =>
            recipe.Station != null && (Map == null || !Map.Near(Position, recipe.Station.Value, World.StationReach)) ? recipe.Station : null;

        // What is growing, as of the host's last word. How ripe each is comes from HostTick.
        public IReadOnlyCollection<Crop> Crops => _crops.Values;

        // The crop this material grows, or null when it is not a seed.
        public CropDefinition CropFrom(MaterialDefinition material) => _tiles?.CropFrom(material);

        public byte[] WaterCommand() => new InventoryCommandMessage(InventoryCommand.Water, 0).Encode();

        // Null, with a notice saying where it grows, when the tile ahead is not one of the crop's biomes (the host would
        // refuse it the same way, World.Plant).
        public byte[] PlantCommand(CropDefinition crop)
        {
            if (!GrowsAhead(crop))
            {
                _notices.Add($"{crop.Name}: {crop.BiomeNames}에서만 자란다. 그곳의 흙을 가져와 깔아도 된다");
                return null;
            }
            return new InventoryCommandMessage(InventoryCommand.Plant, 0, index: ItemCodec.Index(_tiles.Crops, crop)).Encode();
        }

        // Whether the crop grows on the tile ahead: its biome, or the biome of a soil laid there (World.FarmBiomeAt).
        public bool GrowsAhead(CropDefinition crop)
        {
            if (Map == null || crop == null) return false;
            var (x, y) = World.TileAhead(Position, Facing);
            if (!Map.InBounds(x, y)) return false;
            return crop.GrowsIn(TileMap.SoilBiome(Map[x, y]) ?? Biomes[x, y]);
        }

        // Things to tell the player that came from this side, not the host: why a seed was not planted.
        public List<string> TakeNotices()
        {
            var lines = new List<string>(_notices);
            _notices.Clear();
            return lines;
        }

        // times over makes it that many times, as far as the materials go (WorldHost.MaxCraftAtOnce at most).
        public byte[] CraftCommand(Recipe recipe, int times = 1) =>
            new InventoryCommandMessage(InventoryCommand.Craft, times, index: ItemCodec.Index(_loot.Recipes, recipe)).Encode();

        // Whether a thing may go on the tile as the screen knows it: anywhere off the world's edge, and in the pocket the
        // open floor of the rift run the player is in while it is made ready or between waves while the party has puts left
        // (World.RiftPlaceable, World.RiftPutsOpen, Docs/RiftDefense.md 6절).
        public bool CanBuildAt(int x, int y) => Map != null && Map.InBounds(x, y) && (!Map.IsEdge(x, y) || RiftBuildable(x, y));

        public bool RiftBuildable(int x, int y) =>
            Rift.IsInside && World.RiftPutsOpen(Rift.Phase, Rift.PutsLeft) && Map.InPocket(y)
            && DungeonAt(TileMap.Center(x, y)) is DungeonInstance dungeon && dungeon == DungeonHere
            && World.RiftPlaceable(dungeon.Layout, x, y);

        // With a notice when the tile it would go on is not open floor, so a refused [놓기] is not silent (the host
        // decides, World.PlaceTile).
        public byte[] PlaceCommand(MaterialDefinition material)
        {
            if (Map != null && material?.Places != null)
            {
                var (fx, fy) = World.TileAhead(Position, Facing);
                var (x, y) = TileMap.IsPaving(material.Places.Value) ? (fx, fy) : World.PlaceAhead(Position, Facing);
                if (Map.InBounds(x, y) && Map.IsEdge(x, y) && Rift.IsInside && Rift.Phase == RiftPhase.Between && Rift.PutsLeft <= 0)
                    _notices.Add($"{material.Name}: 이 판에 다시 놓을 몫을 다 썼다");
                else if (Map.InBounds(x, y) && Map.IsEdge(x, y) && RiftBuildable(x, y) && !World.RiftPlaceableKind(material.Places.Value))
                    _notices.Add($"{material.Name}: 균열에는 놓지 못한다");
                else if (!CanBuildAt(x, y) || !TileMap.IsGround(Map[x, y]) || Map[x, y] == material.Places)
                {
                    // The tile right ahead is open but the body is in it, and the one after is not: step back.
                    bool tooClose = (x, y) != (fx, fy) && Map.InBounds(fx, fy) && TileMap.IsGround(Map[fx, fy]);
                    _notices.Add(tooClose ? $"{material.Name}: 너무 붙어 섰다. 한 걸음 물러서서 놓는다" : $"{material.Name}: 앞이 막혀 있다. 빈 바닥을 바라보고 놓는다");
                }
            }
            return new InventoryCommandMessage(InventoryCommand.Place, 0, index: ItemCodec.Index(_loot.Materials, material)).Encode();
        }

        // ---- Boss gear (BossForge, Docs/CraftingCombos.md 4.2) ----

        // What can be made from what the bosses leave, the host's own list worked out from the same sheets.
        public BossForge Forge { get; }

        // The bosses this player has beaten that have gear to make, in the order of the sheet.
        public IEnumerable<BossDefinition> ForgeBosses => Forge.Bosses.Where(b => Beaten(b.Id));

        public bool Beaten(string bossId) => Records.TryGetValue((RecordKind.Boss, bossId), out int count) && count > 0;

        public byte[] CraftCommand(BossGear gear) =>
            new InventoryCommandMessage(InventoryCommand.CraftBossGear, 0, index: Forge.IndexOf(gear.Recipe)).Encode();

        // ---- Combining (Docs/CraftingCombos.md 3절) ----

        public byte[] CombineCommand(Recipe frame, GearCore core) =>
            new InventoryCommandMessage(InventoryCommand.Combine, ItemCodec.Index(_loot.Recipes, frame), index: ItemCodec.Index(_loot.Cores, core)).Encode();

        public byte[] PutCoreCommand(Item item, GearCore core) =>
            new InventoryCommandMessage(InventoryCommand.PutCore, item.Id, index: ItemCodec.Index(_loot.Cores, core)).Encode();

        public byte[] TradeCoreCommand(GearCore core) =>
            new InventoryCommandMessage(InventoryCommand.TradeCore, 0, index: ItemCodec.Index(_loot.Cores, core)).Encode();

        // World.CraftIndex back: the sheet's recipes, then the boss gear.
        Recipe RecipeAt(int index)
        {
            if (index < 0 || _loot == null) return null;
            if (index < _loot.Recipes.Count) return _loot.Recipes[index];
            index -= _loot.Recipes.Count;
            return index < Forge.All.Count ? Forge.All[index].Recipe : null;
        }

        // Whether the bag holds everything the recipe takes, and room for an item it makes.
        public bool CanCraft(Recipe recipe) => CraftableTimes(recipe) > 0;

        // How many times over the recipe can be made here, from the bag and the chests nearby (StockNear), up to
        // WorldHost.MaxCraftAtOnce: 0 when something is missing, the station is out of reach or an item has no room.
        public int CraftableTimes(Recipe recipe)
        {
            if (MissingStation(recipe) != null || recipe.Boss != null && !Beaten(recipe.Boss)) return 0;
            int times = WorldHost.MaxCraftAtOnce;
            foreach (var (material, count) in recipe.Ingredients) times = Math.Min(times, Available(material) / count);
            if (recipe.Item != null) times = Math.Min(times, Inventory.Capacity - Bag.Items.Count);
            return Math.Max(0, times);
        }

        // In the bag and in the chests nearby.
        // Any quality of a crop counts (MaterialDefinition.Kind).
        public int Available(MaterialDefinition material) => Bag.CountOfKind(material) + material.AllQualities.Sum(StockOf);

        // In the chests nearby, as of the host's last word.
        public int StockOf(MaterialDefinition material) => _stock.TryGetValue(material, out int count) ? count : 0;

        readonly Dictionary<MaterialDefinition, int> _stock = new Dictionary<MaterialDefinition, int>();

        // Cells whose tile changed since the last call, for redrawing them.
        // Whether a tile of the type stands where the map was changed since it was made (World.Built).
        public bool Built(TileType type) => _builtTiles.ContainsValue(type);

        public List<TileChange> TakeChangedTiles()
        {
            var changes = new List<TileChange>(_changedTiles);
            _changedTiles.Clear();
            return changes;
        }

        // What the quick key and button use: the first consumable in the sheet that the bag has, or null.
        public ConsumableDefinition QuickConsumable => _loot?.Consumables.FirstOrDefault(c => Bag.CountOf(c) > 0);

        // Seconds until any consumable can be used again.
        // The consumable at a sheet index (as an Ate event names it), or null.
        public ConsumableDefinition ConsumableAt(int index) =>
            _loot != null && index >= 0 && index < _loot.Consumables.Count ? _loot.Consumables[index] : null;

        // The food whose buff is on, or null, and the seconds it has left, counting down between snapshots.
        public ConsumableDefinition Food { get; private set; }
        int _foodTicks;
        // The resistance potion at work, beside the food.
        public ConsumableDefinition Tonic { get; private set; }
        int _tonicTicks;
        public float TonicLeft => Tonic == null ? 0 : (float)Math.Max(0, (_tonicTicks - (HostTick - _skillsTick)) / World.TicksPerSecond);
        public float FoodLeft => Food == null ? 0 : (float)Math.Max(0, (_foodTicks - (HostTick - _skillsTick)) / World.TicksPerSecond);

        public float ConsumableCooldownLeft => (float)Math.Max(0, (_consumableCooldown - (HostTick - _skillsTick)) / World.TicksPerSecond);

        public byte[] DiscardCommand(int itemId) => new InventoryCommandMessage(InventoryCommand.Discard, itemId).Encode();

        readonly List<string> _notices = new List<string>();

        // Lines like "획득: [희귀] 철 검" for whatever arrived in the bag since the last call.
        public List<string> TakeAcquired()
        {
            var lines = new List<string>(_acquired);
            _acquired.Clear();
            return lines;
        }

        void ApplyInventory(InventoryMessage message)
        {
            if (InventoryVersion > 0)
            {
                var known = new HashSet<int>(Bag.Items.Concat(Equipment.Items).Select(item => item.Id));
                foreach (var item in message.Bag.Items.Where(item => !known.Contains(item.Id)))
                {
                    _acquired.Add($"획득: [{ItemText.RarityName(item.Rarity)}] {ItemText.Name(item)}");
                }
                foreach (var pair in message.Bag.Runes.Where(pair => pair.Value > Bag.CountOf(pair.Key)))
                {
                    _acquired.Add($"획득: {pair.Key.Name}");
                }
                foreach (var pair in message.Bag.Consumables.Where(pair => pair.Value > Bag.CountOf(pair.Key)))
                {
                    _acquired.Add($"획득: {pair.Key.Name}");
                }
                foreach (var pair in message.Bag.Materials.Where(pair => pair.Value > Bag.CountOf(pair.Key)))
                {
                    _acquired.Add($"획득: {pair.Key.Name} ×{pair.Value - Bag.CountOf(pair.Key)}");
                }
            }
            Equipment = message.Equipment;
            Bag = message.Bag;
            var passives = _classes?.Passives;
            Passives = message.Passives.Where(i => passives != null && i < passives.Count).Select(i => passives[i]).ToList();
            _skillRanks.Clear();
            _skillForks.Clear();
            foreach (var (skill, packed) in message.Skills)
            {
                if (_classes == null || skill >= _classes.Skills.Count) continue;
                _skillRanks[_classes.Skills[skill]] = SkillForkPacking.RankOf(packed);
                if (SkillForkPacking.ForkOf(packed) > 0) _skillForks[_classes.Skills[skill]] = SkillForkPacking.ForkOf(packed);
            }
            _supports.Clear();
            foreach (var (skill, gem) in message.Supports)
            {
                if (_classes == null || skill >= _classes.Skills.Count || gem >= _loot.Materials.Count) continue;
                var key = _classes.Skills[skill];
                if (!_supports.TryGetValue(key, out var gems)) _supports[key] = gems = new List<MaterialDefinition>();
                gems.Add(_loot.Materials[gem]);
            }
            _storySteps.Clear();
            foreach (var (npc, step) in message.Stories)
            {
                if (Npcs != null && npc < Npcs.Npcs.Count) _storySteps[Npcs.Npcs[npc].Id] = step;
            }
            RefreshStats();
            InventoryVersion++;
        }

        public List<SimEvent> TakeEvents()
        {
            var events = new List<SimEvent>(_events);
            _events.Clear();
            return events;
        }

        void RefreshStats()
        {
            var buffs = Enumerable.Range(0, Math.Min(Skills.Count, _buffs.Length)).Where(slot => _buffs[slot] > 0).Select(slot => Skills[slot]);
            Stats = PlayerStats.From(Equipment, Classes, buffs, Food, Level, Passives, Pet?.Modifiers, tonic: Tonic);
        }

        // The passive tree points taken, as the host last said (World.Passives.cs), and the tree itself.
        public IReadOnlyList<PassiveNode> Passives { get; private set; } = new List<PassiveNode>();
        public IReadOnlyList<PassiveNode> PassiveTree => _classes?.Passives ?? (IReadOnlyList<PassiveNode>)Array.Empty<PassiveNode>();
        public int PassivePoints => Math.Max(0, Level - 1 - Passives.Count);

        // Whether the point could be taken now: next to the start or a point taken, and a point to spend.
        public bool CanAllocate(PassiveNode node) =>
            node != null && !node.IsStart && PassivePoints > 0 && !Passives.Contains(node) && node.Links.Any(n => n.IsStart || Passives.Contains(n));

        public byte[] AllocatePassiveCommand(PassiveNode node) =>
            new InventoryCommandMessage(InventoryCommand.AllocatePassive, 0, index: ItemCodec.Index(_classes.Passives, node)).Encode();

        public byte[] ResetPassivesCommand() => new InventoryCommandMessage(InventoryCommand.ResetPassives, 0).Encode();

        List<ClassDefinition> ClassesAt(IReadOnlyList<int> indexes)
        {
            if (indexes.Count == 0) return new List<ClassDefinition>();
            if (_classes == null || indexes.Any(i => i >= _classes.Classes.Count)) throw new InvalidDataException("The host names a class this client does not know.");
            return indexes.Select(i => _classes.Classes[i]).ToList();
        }

        // A rift slot laid from its seed forgets what was put down in it before this client came (the host's tile changes
        // arrive first): lay those again over the fresh slot.
        void LayBuiltTiles(int slot)
        {
            var (left, bottom, w, h) = DungeonPocket.Box(Map, slot);
            foreach (var pair in _builtTiles)
            {
                int x = pair.Key % Map.Width, y = pair.Key / Map.Width;
                if (x >= left && x < left + w && y >= bottom && y < bottom + h) Map[x, y] = pair.Value;
            }
        }

        void ApplyTileChanges(TileChangesMessage message)
        {
            foreach (var change in message.Changes)
            {
                if (!Map.InBounds(change.X, change.Y)) throw new InvalidDataException("Tile change outside the map.");
                Map[change.X, change.Y] = change.Type;
                _changedTiles.Add(change);
                _builtTiles[change.Y * Map.Width + change.X] = change.Type;
            }
        }

        readonly Dictionary<int, BossFloor> _floors = new Dictionary<int, BossFloor>();

        // The ground of each boss's arena that its fight has spoilt (BossFloor), as the host last told it.
        public IReadOnlyCollection<BossFloor> BossFloors => _floors.Values;

        void ApplyFloor(BossFloorMessage message)
        {
            if (message.Floor == null) _floors.Remove(message.Boss);
            else _floors[message.Boss] = message.Floor;
        }

        void ApplyCropChanges(CropChangesMessage message)
        {
            foreach (var (x, y, crop, grown, wetFrom, wetUntil) in message.Changes)
            {
                if (!Map.InBounds(x, y)) throw new InvalidDataException("Crop outside the map.");
                int key = y * Map.Width + x;
                if (crop < 0)
                {
                    _crops.Remove(key);
                    continue;
                }
                if (_tiles == null || crop >= _tiles.Crops.Count) throw new InvalidDataException("The host names a crop this client does not know.");
                _crops[key] = new Crop(_tiles.Crops[crop], x, y, grown, wetFrom, wetUntil);
            }
        }

        // ---- The map (Docs/TitleRework.md 4-4: made once in a solo game, a stage at a time when joining) ----

        // The world made from the host's seed before joining, as made (GeneratedWorld.Copy, taken before the host's world
        // changed it): the player's own client in a solo or hosted game starts from it instead of making the map again.
        // Used when Welcome names its seed, size and generator; otherwise the map is made as before.
        public GeneratedWorld Made { get; set; }
        // Whether the map came from Made.
        public bool MapReused { get; private set; }
        // Make the map Welcome asks for a stage at a time (StepMap), so a loading screen can draw between stages; the
        // messages that come meanwhile wait for it. Off, Welcome makes it at once, as the tests and sims expect.
        public bool DeferMap { get; set; }
        // While the map is being made (DeferMap): its stage and how far along; null otherwise.
        public WorldGeneration MapGeneration { get; private set; }

        WelcomeMessage _welcome;
        readonly List<byte[]> _held = new List<byte[]>();

        // Runs one stage of the map being made; at the last, starts playing and takes the messages held meanwhile. True
        // while there is more to do.
        public bool StepMap()
        {
            if (MapGeneration == null || _welcome == null) return false;
            if (MapGeneration.Step()) return true;
            var welcome = _welcome;
            var generated = MapGeneration.World;
            _welcome = null;
            MapGeneration = null;
            Settle(welcome, generated);
            var held = _held.ToList();
            _held.Clear();
            foreach (byte[] data in held) Receive(data);
            return false;
        }

        void Welcome(WelcomeMessage welcome)
        {
            ApplyKit(welcome.Classes, welcome.SkillOrder);
            PlayerId = welcome.PlayerId;
            Seed = welcome.Seed;
            Generator = welcome.Generator;
            Difficulty = welcome.Difficulty;
            var made = Made;
            Made = null;
            if (made != null && made.Seed == welcome.Seed && made.Map.Width == welcome.Width && made.Map.Height == welcome.Height && made.Version == welcome.Generator)
            {
                MapReused = true;
                Settle(welcome, made);
            }
            else if (DeferMap)
            {
                _welcome = welcome;
                MapGeneration = new WorldGeneration(welcome.Seed, welcome.Width, welcome.Height, Story, _bosses?.Arenas, welcome.Generator, _tiles?.Terrain);
            }
            else Settle(welcome, WorldGenerator.Generate(welcome.Seed, welcome.Width, welcome.Height, Story, _bosses?.Arenas, welcome.Generator, _tiles?.Terrain));
        }

        void Settle(WelcomeMessage welcome, GeneratedWorld generated)
        {
            Map = generated.Map;
            _builtTiles.Clear();
            Signposts = generated.Signposts;
            Places = generated.Places;
            Arena = generated.Arena;
            Arenas = generated.Arenas;
            ArenaKinds = generated.ArenaKinds;
            ArenaShapes = generated.Arenas.Select(generated.ShapeOf).ToList();
            Biomes = generated.Biomes;
            ArenaRadius = generated.ArenaRadius;
            Rooms = generated.Rooms;
            var gates = DungeonPocket.Gates(generated.Rooms, Map);
            // The lairs' doors after them, as the host lists them (A4).
            if (_bosses != null) gates.AddRange(DungeonPocket.LairGates(generated, _bosses, gates.Count));
            Gates = gates;
            _dungeons = new DungeonInstance[DungeonPocket.SlotsOf(Map)];
            Position = welcome.Spawn;
            PreviousPosition = welcome.Spawn;
            Spawn = welcome.Spawn;
            Status = ClientStatus.Playing;
            // Our map as made against the host's (Docs/CrossPlay.md 지도 일치): otherwise, ask for theirs.
            if (welcome.MapPrint != 0 && MapPrint.Of(Map, Biomes) != welcome.MapPrint)
            {
                MapDiffers = true;
                _askMap = true;
            }
        }

        // The map came out other than the host's (its print in Welcome), and the host's has been taken in since.
        public bool MapDiffers { get; private set; }
        public bool MapFromHost { get; private set; }
        bool _askMap;
        readonly Dictionary<int, byte[][]> _mapParts = new Dictionary<int, byte[][]>();

        // The slots of the dungeons' pocket whose tiles came out other than the host's, still to be asked for, and how
        // many the host's were taken in for.
        readonly List<int> _askSlots = new List<int>();
        public int SlotsFromHost { get; private set; }

        // The next message asking the host for its map or a slot of the pocket, each once, or null.
        public byte[] TakeMapRequest()
        {
            if (!_askMap)
            {
                if (_askSlots.Count == 0) return null;
                int slot = _askSlots[0];
                _askSlots.RemoveAt(0);
                return new MapRequestMessage(slot).Encode();
            }
            _askMap = false;
            return new MapRequestMessage().Encode();
        }

        void TakeMapPart(MapDataMessage part)
        {
            if (Map == null || Biomes == null) return;
            // The world's and each slot's parts are gathered apart: one may be asked for while another is on its way.
            if (!_mapParts.TryGetValue(part.Slot, out var parts) || parts.Length != part.Parts) _mapParts[part.Slot] = parts = new byte[part.Parts][];
            parts[part.Part] = part.Bytes;
            if (parts.Any(p => p == null)) return;
            var packed = parts.SelectMany(p => p).ToArray();
            _mapParts.Remove(part.Slot);
            if (part.Slot != MapRequestMessage.World)
            {
                if (!MapPrint.UnpackSlot(packed, Map, part.Slot)) return;
                SlotsFromHost++;
                if (!_rebuiltSlots.Contains(part.Slot)) _rebuiltSlots.Add(part.Slot);
                DungeonVersion++;
                return;
            }
            if (MapPrint.Unpack(packed, Map, Biomes)) MapFromHost = true;
        }

        void Apply(SnapshotMessage snapshot)
        {
            if (_snapshots.Count > 0 && snapshot.Tick <= _snapshots[_snapshots.Count - 1].Tick) return;
            if (snapshot.Entities.Any(e => e.Kind == EntityKind.Monster && e.Type >= _monsters.Monsters.Count))
                throw new InvalidDataException("Snapshot names a monster this client does not know.");
            if (snapshot.Entities.Any(e => e.Kind == EntityKind.Drop
                && (_loot == null || e.Type >= (e.State == DropState.Rune ? _loot.Runes.Count
                    : e.State == DropState.Consumable ? _loot.Consumables.Count
                    : e.State == DropState.Material ? _loot.Materials.Count
                    : _loot.Bases.Count))))
                throw new InvalidDataException("Snapshot names loot this client does not know.");
            if (snapshot.Entities.Any(e => e.IsPlayer && e.Type > 0 && (_loot == null || e.Type > _loot.Bases.Count)))
                throw new InvalidDataException("Snapshot names a weapon this client does not know.");
            if (snapshot.Entities.Any(e => e.Kind == EntityKind.Minion && (_classes == null || e.Type >= _classes.Skills.Count)))
                throw new InvalidDataException("Snapshot names a skill this client does not know.");
            if (snapshot.Entities.Any(e => e.Kind == EntityKind.Boss && (_bosses == null || e.Type >= _bosses.Bosses.Count)))
                throw new InvalidDataException("Snapshot names a boss this client does not know.");
            // A snapshot sent before a change of classes reached here: the next one will match.
            if (snapshot.Self.Cooldowns.Count != Skills.Count) return;

            _snapshots.Add(snapshot);
            _sinceLatest = 0;
            if (_snapshots.Count > KeptSnapshots) _snapshots.RemoveAt(0);
            _events.AddRange(snapshot.Events);
            foreach (var e in snapshot.Events)
            {
                if (e.Type == SimEventType.SkillUsed && e.Source != PlayerId && SkillNamed(e.Target) is SkillDefinition used)
                {
                    if (!_seenSlots.TryGetValue(e.Source, out var slots)) _seenSlots[e.Source] = slots = new Dictionary<int, SkillDefinition>();
                    slots[e.Amount] = used;
                }
                if (e.Type == SimEventType.Fishing && e.Source == PlayerId)
                {
                    int kind = World.FishingKind(e.Amount);
                    Fishing = kind == World.FishingCast || kind == World.FishingBite ? kind : -1;
                    if (kind == World.FishingBite)
                    {
                        FishingDifficulty = World.FishingDifficultyOf(e.Amount);
                        BiteTick = HostTick;
                    }
                }
                NoteDungeon(e);
                if (e.Type == SimEventType.GoalReward && e.Source == PlayerId && Guide != null && e.Amount >= 0 && e.Amount < Guide.Goals.Count)
                {
                    ClaimedGoals.Add(Guide.Goals[e.Amount].Id);
                    InventoryVersion++;
                }
            }

            var self = snapshot.Self;
            bool buffsChanged = false;
            for (int slot = 0; slot < Skills.Count; slot++)
            {
                buffsChanged |= _buffs[slot] > 0 != self.Buffs[slot] > 0;
                _cooldowns[slot] = self.Cooldowns[slot];
                _buffs[slot] = self.Buffs[slot];
            }
            _consumableCooldown = self.ConsumableCooldown;
            _artCooldown = self.ArtCooldown;
            _spareArtCooldown = self.SpareArtCooldown;
            _artAge = self.ArtAge;
            Rounds = self.Rounds;
            _reloadTicks = self.ReloadTicks;
            _ultimateCooldown = self.UltimateCooldown;
            _guardTicks = self.GuardTicks;
            MechanicValue = self.Mechanic;
            var food = self.Food >= 0 && _loot != null && self.Food < _loot.Consumables.Count ? _loot.Consumables[self.Food] : null;
            buffsChanged |= food != Food;
            Food = food;
            _foodTicks = self.FoodTicks;
            var tonic = self.Tonic >= 0 && _loot != null && self.Tonic < _loot.Consumables.Count ? _loot.Consumables[self.Tonic] : null;
            buffsChanged |= tonic != Tonic;
            Tonic = tonic;
            _tonicTicks = self.TonicTicks;
            _skillsTick = snapshot.Tick;
            buffsChanged |= Leveling.LevelFor(self.Experience) != Level;
            var me = snapshot.Entities.FirstOrDefault(e => e.Id == PlayerId);
            var pet = me.Id == PlayerId ? PlayerPhase.PetOf(me.Phase) : Pet;
            byte holy = me.Id == PlayerId ? (byte)me.Flags : (byte)0;
            SelfHolyShielded = (holy & PlayerFlags.HolyShield) != 0;
            SelfAngel = (holy & PlayerFlags.Angel) != 0;
            SelfGraced = (holy & PlayerFlags.Blessed) != 0;
            SelfHidden = (holy & PlayerFlags.Hidden) != 0;
            SelfForm = PlayerFlags.FormOf(holy);
            buffsChanged |= pet != Pet;
            Pet = pet;
            Experience = self.Experience;
            GatePassed = self.GatePassed;
            NextGate = self.NextGate;
            SealedExperience = self.SealedExperience;
            if (buffsChanged) RefreshStats();
            bool rose = Health <= 0 && self.Health > 0;
            if (rose || _sequence - _rolledAt >= RollSettleTicks && Math.Abs(self.Rolls.Charged - _rollCharges.Charged) >= World.RollChargeTicks / 2)
                _rollCharges = new RollCharges(self.Rolls.Ready, self.Rolls.Recharge, rose ? 0 : _rollCharges.Gap);
            Health = self.Health;
            MaxHealth = self.MaxHealth;
            Mana = self.Mana;
            MaxMana = self.MaxMana;
            MoveSpeed = self.MoveSpeed;
            SelfStatus = self.Status;
            SelfMarks = self.Marks;
            Bed = self.BedX >= 0 && self.BedY >= 0 ? (self.BedX, self.BedY) : ((int, int)?)null;
            Crafting = RecipeAt(self.CraftRecipe);
            CraftProgress = self.CraftProgress;
            CraftLeft = self.CraftLeft;
            _clock = snapshot.Clock;
            _clockTick = snapshot.Tick;
            DayMinutes = snapshot.DayMinutes;
            Sleepers = snapshot.Sleepers;
            Rift = snapshot.Rift;
            Defense = snapshot.Defense;
            if (self.Corrections != _seenCorrections)
            {
                _seenCorrections = self.Corrections;
                Position = self.Position;
                PreviousPosition = self.Position;
                Velocity = Vec2.Zero;
            }
        }
    }
}
