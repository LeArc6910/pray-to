using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    [Flags]
    public enum RiftAffix : byte
    {
        None = 0,
        // Monsters move a third faster.
        Swift = 1,
        // They have half again their health.
        Tough = 2,
        // They hit a third harder.
        Fierce = 4,
        // Each wave has half again as many.
        Swarm = 8,
        // The field's own four (Docs/WorldRework.md 들판 정예, World.Elites.cs): fire where it walked, a frost circle under
        // it every few seconds, its minions near it take less, it calls more as it is hurt.
        Fire = 16,
        Frost = 32,
        Guard = 64,
        Summon = 128,
    }

    // Where a rift defense run is (Docs/RiftDefense.md 3절): getting ready (no clock), between waves, in a wave, or over.
    public enum RiftPhase : byte
    {
        Prep,
        Between,
        Wave,
        Won,
        Lost,
    }

    // One run of the rift defense (Docs/RiftDefense.md, D1): a cross of ways in a slot of the pocket, a tower in the
    // middle, ten waves out of the mouths. Opened at a portal (a town's waypoint or a rift gate) by one who pays its
    // shards; anyone at the portal may come in while it stands.
    public sealed class RiftRun
    {
        internal RiftRun(DungeonInstance dungeon, int level, int stage, int opener, RiftAffix affix)
        {
            Dungeon = dungeon;
            Level = level;
            Stage = stage;
            Opener = opener;
            Affix = affix;
        }

        public DungeonInstance Dungeon { get; }
        public DungeonGate Gate => Dungeon.Gate;
        public int Slot => Dungeon.Slot;
        public int Level { get; }
        public int Stage { get; }
        public int Opener { get; }
        // From stage 7, one of the old rift's four (Swift, Tough, Fierce, Swarm) on every monster of the run.
        public RiftAffix Affix { get; }
        public RiftPhase Phase { get; internal set; }
        // The wave under way, or the last one (0 before the first).
        public int Wave { get; internal set; }
        // Waves passed: cleared, or run out of time with monsters still about.
        public int WavesPassed { get; internal set; }
        // Ticks to the next wave (Between), to the wave's end (Wave), to everyone going out (Won, Lost).
        public long TicksLeft { get; internal set; }
        public float TowerHealth { get; internal set; }
        public float TowerMax { get; internal set; }
        // How many players the run was made for at the challenge (health, numbers, tower).
        public int Party { get; internal set; } = 1;
        // Who came in, and how many waves had passed when they did (a late one's share, 7절 보상).
        internal Dictionary<int, int> Joined { get; } = new Dictionary<int, int>();
        internal HashSet<int> Ready { get; } = new HashSet<int>();
        internal List<Enemy> Monsters { get; } = new List<Enemy>();
        internal long DownTicks { get; set; }
        internal FlowField Flow { get; set; }
        internal bool FlowDirty { get; set; }
        // The tiles players put down in it (World.RiftBuild.cs), each tile of a big machine.
        internal HashSet<int> Placed { get; } = new HashSet<int>();
        public int PlacedCount => Placed.Count;
        // What the party may still put down after the challenge (D8: the stage's Rebuilds for each player, from one pool);
        // before it, as much as the bags hold.
        public int PutsLeft { get; internal set; }
        // One of the level's monsters' blows on a placed thing (World.RiftBlowFor).
        public float Blow { get; internal set; } = 1;
        public int MonstersLeft => Monsters.Count(m => !m.IsDead);
        public bool Over => Phase == RiftPhase.Won || Phase == RiftPhase.Lost;
        public bool IsReady(int playerId) => Ready.Contains(playerId);
        public IEnumerable<int> Players => Joined.Keys;
        public Vec2 Tower => Dungeon.Layout.RiftTowerCenter;
    }

    public sealed partial class World
    {
        // An Enemy's Rift: a wave's monster, a guardian of the last wave. The snapshot carries it in the monster's phase.
        public const int RiftMonster = 1;
        public const int RiftGuardian = 2;
        // A Rift event's Amount: failed, opened, beaten, the challenge taken; RiftWaveEvent + n: wave n came.
        public const int RiftFailed = 0;
        public const int RiftOpened = 1;
        public const int RiftCleared = 2;
        public const int RiftStarted = 3;
        public const int RiftWaveEvent = 100;
        // What the rift's legendaries name as the one that drops them (item_bases.csv legendary): at levels 45 and 50
        // the void's, at 55 and 60 the stardust's (Docs/RiftDefense.md 6절), each its chance and 3% a stage.
        public const string RiftLegendaries = "rift";
        public const string RiftStarLegendaries = "rift_star";
        // The rifts below level 45 have weapons of their own, one of each kind for each band from level 5 (Docs/WeaponTable.md).
        static readonly (int Level, string Source)[] RiftSources =
        {
            (55, RiftStarLegendaries), (45, RiftLegendaries), (35, "rift_twisted"), (25, "rift_deep"), (15, "rift_split"), (0, "rift_first"),
        };
        public static string RiftSourceAt(int level) => RiftSources.First(s => level >= s.Level).Source;
        public static bool IsRiftSource(string source) => RiftSources.Any(s => s.Source == source);
        public const int RiftLegendaryPerStage = 3;
        // The shard that pays for a run (bosses drop them, 5절), and the old key a held one turns into five of.
        public const string RiftShard = "rift_shard";
        public const string RiftKey = "rift_key";
        public const int ShardsPerKey = 5;

        public const int RiftWaves = 10;
        public const int MaxRiftStage = 10;
        public const float RiftStartSeconds = 5;
        public const float RiftBetweenSeconds = 15;
        public const float RiftWaveSeconds = 60;
        public const float RiftEndSeconds = 30;
        public const float RiftDownSeconds = 20;
        // A wave's monster turns on a player this near (and leaves them past RiftChaseReach): the tower is what it came for.
        public const float RiftNotice = 3;
        public const float RiftChaseReach = 6;
        // The tower: ten players' health of the rift's level for each player, and a tenth back between waves.
        public const float TowerHealthPlayers = 10;
        public const float TowerHealShare = 0.1f;
        // More of them for each player past the first (8절 인원).
        public const float RiftCountPerPlayer = 0.35f;
        // Each player past the first adds this much to a wave monster's health (D6). Less than a dungeon's
        // (DungeonHealthPerPlayer 1), as the waves grow by RiftCountPerPlayer too: all the health of a wave then grows
        // about as the party does (2 → ×1.69, 4 → ×3.59), where the dungeon's share made four players' waves ×8.2.
        public const float RiftHealthPerPlayer = 0.25f;
        // A failed run gives this share of what its waves earned, without the rarities promised (7절).
        public const float RiftFailShare = 0.4f;
        // Beating it gives each this share of a level's experience for each stage (Docs/LevelCurve.md 11절), and every
        // wave's monster 10% more for each stage past the first.
        public const float RiftClearLevelShare = 0.15f;
        public const int RiftExperiencePerStage = 10;
        // D3: a wave monster gives this percent of the field's experience (RiftSim at level 10: stage 1 comes to about 18% of a
        // level with the 15% clear share; LevelCurve.md 11절 wants five stages to a level, ten to two).
        public const int RiftExperienceShare = 4;
        // A dungeon status's Definition for a rift's slot (DungeonStatus), and the gate number its portal is given: past
        // every gate of the world, one for each slot.
        public const int RiftDefinition = 254;
        public const int RiftGateBase = 60000;

        // The levels a rift is opened at and the bosses that open each (5절 레벨 해금): any one of them felled by the
        // opener. 50 to 60 are open from the start (the owner, 2026-12-01: "50~60레벨도 잠그지 말고 처음부터 연다").
        public static readonly IReadOnlyList<(int Level, string[] Bosses)> RiftLevels = new (int, string[])[]
        {
            (10, new[] { "antlion", "crystal_queen" }),
            (15, new[] { "mad_general" }),
            (20, new[] { "tide_serpent", "crown_wraith" }),
            (25, new[] { "lava_titan" }),
            (30, new[] { "vein_eater", "shrine_samurai" }),
            (35, new[] { "void_lord" }),
            (40, new[] { "black_knight" }),
            (45, new[] { "silk_mother", "morbis" }),
            (50, Array.Empty<string>()),
            (55, Array.Empty<string>()),
            (60, Array.Empty<string>()),
        };

        // The town kinds whose waypoint is a portal (places.csv kind): a rift gate (TileType.RiftAltar) built anywhere is one too.
        public static readonly IReadOnlyList<string> RiftPortalKinds = new[] { "마을", "왕국", "항구", "광산 마을" };

        static readonly RiftAffix[] OldAffixes = { RiftAffix.Swift, RiftAffix.Tough, RiftAffix.Fierce, RiftAffix.Swarm };
        static readonly RiftAffix[] AllAffixes = OldAffixes;

        public static string AffixNames(RiftAffix affixes) => string.Join(", ", AllAffixes.Where(a => (affixes & a) != 0).Select(AffixName));

        readonly List<RiftRun> _riftRuns = new List<RiftRun>();
        public IReadOnlyList<RiftRun> RiftRuns => _riftRuns;

        public static bool RiftLevelOpen(IReadOnlyDictionary<(RecordKind Kind, string Id), int> records, int level)
        {
            var row = RiftLevels.FirstOrDefault(r => r.Level == level);
            if (row.Bosses == null) return false;
            return row.Bosses.Length == 0 || row.Bosses.Any(b => records != null && records.TryGetValue((RecordKind.Boss, b), out int felled) && felled > 0);
        }

        // Shards a stage costs its opener (5절): one at 1-3, two at 4-6, three at 7-9, four at 10.
        public static int RiftCost(int stage) => stage >= 10 ? 4 : 1 + (Math.Clamp(stage, 1, 10) - 1) / 3;

        // How many mouths the waves come out of at a stage: two, three from 4, four from 8.
        public static int RiftMouthsFor(int stage) => stage >= 8 ? 4 : stage >= 4 ? 3 : 2;

        // A boss's shards for each fighter (5절): two under level 20, three in the 20s, four from 30.
        public static int ShardsForFighter(int level) => level < 20 ? 2 : level < 30 ? 3 : 4;

        // Where a portal is near the spot: a portal town's waypoint, or a rift gate within reach; null without one.
        public Vec2? RiftPortalNear(Vec2 position)
        {
            if (InPocket(position)) return null;
            if (WaypointNear(Places.Where(p => RiftPortalKinds.Contains(p.Definition.Kind)).ToList(), position) is PlaceSite place) return place.Center;
            if (NearestTile(position, TileType.RiftAltar, StationReach) is (int x, int y)) return TileMap.Center(x, y);
            return null;
        }

        // The run standing at a portal near the spot that is not over yet, or null.
        public RiftRun RiftAtPortal(Vec2 position) =>
            InPocket(position) ? null : _riftRuns.FirstOrDefault(r => !r.Over && Vec2.Distance(r.Gate.Center, position) <= GateReach + StationReach);

        public RiftRun RiftOf(DungeonInstance dungeon) => dungeon == null ? null : _riftRuns.FirstOrDefault(r => r.Dungeon == dungeon);
        public RiftRun RiftAt(Vec2 position) => RiftOf(DungeonAt(position));
        RiftRun RiftOf(Enemy enemy) => enemy.Rift == RiftMonster || enemy.Rift == RiftGuardian ? RiftAt(enemy.Position) : null;

        // The gate of an index: one of the world's, or a rift's portal standing now; null for neither.
        DungeonGate GateAt(int index)
        {
            if (index >= 0 && index < _gates.Count) return _gates[index];
            if (index >= RiftGateBase) return _riftRuns.FirstOrDefault(r => r.Gate.Index == index)?.Gate;
            return null;
        }

        // Shards held: the old keys first turned into ShardsPerKey each (5절, the key's end).
        int ShardsOf(Player player)
        {
            var shard = Loot?.FindMaterial(RiftShard);
            if (shard == null) return 0;
            if (Loot.FindMaterial(RiftKey) is MaterialDefinition key && player.Inventory.CountOf(key) is int keys && keys > 0)
            {
                player.Inventory.TakeMaterial(key, keys);
                player.Inventory.AddMaterial(shard, keys * ShardsPerKey);
                player.InventoryVersion++;
            }
            return player.Inventory.CountOf(shard);
        }

        // A player at a portal opens a run of the level and stage: they pay its shards and start going in. False when
        // they cannot: no portal, a level not open to them, too few shards, a run standing here already, or no slot.
        public bool OpenRiftDefense(int playerId, int level, int stage)
        {
            var player = FindPlayer(playerId);
            if (player == null || player.IsDead || player.Held || player.DungeonCharging || _dungeons.Length == 0) return false;
            if (stage < 1 || stage > MaxRiftStage || !RiftLevelOpen(player.Records, level)) return false;
            if (!(RiftPortalNear(player.Position) is Vec2 portal) || RiftAtPortal(player.Position) != null) return false;
            int cost = RiftCost(stage);
            if (ShardsOf(player) < cost) return false;
            int slot = Array.IndexOf(_dungeons, null);
            if (slot < 0)
            {
                _events.Add(new SimEvent(SimEventType.Dungeon, player.Id, amount: DungeonFull, position: player.Position));
                return false;
            }
            player.Inventory.TakeMaterial(Loot.FindMaterial(RiftShard), cost);
            player.InventoryVersion++;

            var gate = new DungeonGate(RiftGateBase + slot, TileMap.Cell(portal.X), TileMap.Cell(portal.Y), RiftDefenseGenerator.BiomeFor(level), rift: true);
            var record = RecordOf(RiftRecordKey);
            int serial = record.Entered++;
            ulong seed = DungeonPocket.SeedFor(_forageSeed, RiftRecordKey, serial);
            var layout = RiftDefenseGenerator.Lay(Map, slot, seed, level);
            var dungeon = new DungeonInstance(slot, gate, serial, seed, level, layout, RiftRecordKey) { MapPrint = MapPrint.OfSlot(Map, slot) };
            _dungeons[slot] = dungeon;
            Biomes.SetPocket(slot, layout.Biome);
            DungeonVersion++;

            var row = RiftStageSheet.Current.Of(stage);
            var affix = RiftAffixNext ?? (row.OldAffix ? OldAffixes[_random.Next(OldAffixes.Length)] : RiftAffix.None);
            RiftAffixNext = null;
            var run = new RiftRun(dungeon, level, stage, player.Id, affix);
            // A placed thing lasts its RiftHits of this stage's blows, as the tower follows the stage's damage (D6: at
            // stage 1's blow a turret fell in six hits at stage 10 and the machines, not the numbers, made the cliff).
            run.Blow = RiftBlowFor(level) * row.Damage;
            BuildRiftFlow(run);
            run.TowerMax = run.TowerHealth = TowerHealthFor(level, 1, stage);
            _riftRuns.Add(run);
            _events.Add(new SimEvent(SimEventType.Rift, player.Id, amount: RiftOpened, position: gate.Center));
            ChargeInto(player, gate);
            return true;
        }

        public const string RiftRecordKey = "rift_defense";
        // A player's rift records (RecordKind.Rift): the runs beaten and the highest stage beaten, sent by this order.
        public const string RiftClearsRecord = "clears";
        public const string RiftStageRecord = "stage";
        public static readonly string[] RiftRecordIds = { RiftClearsRecord, RiftStageRecord };

        // The tower's health for the rift's level, party and stage (8절 탑). It grows with the stage's damage (D5): the
        // waves' blows on it are that much heavier, so it takes as many of them at stage 10 as at 1 and the stage's
        // weight comes from the monsters' numbers and health, which the machines answer.
        public static float TowerHealthFor(int level, int party, int stage = 1) =>
            (PlayerStats.BaseHealth + Leveling.HealthAt(level) + DamageBands.HealthOf(DamageBands.BandOfLevel(level))) * TowerHealthPlayers * Math.Max(1, party)
            * RiftStageSheet.Current.Of(stage).Damage;

        // A player at the portal of a standing run goes in (late ones too, 7절): EnterSeconds, as at a gate.
        public bool EnterRiftDefense(int playerId)
        {
            var player = FindPlayer(playerId);
            if (player == null || player.IsDead || player.Held || player.DungeonCharging) return false;
            var run = RiftAtPortal(player.Position);
            if (run == null) return false;
            ChargeInto(player, run.Gate);
            return true;
        }

        void ChargeInto(Player player, DungeonGate gate)
        {
            BreakRecall(player);
            player.DungeonTicks = Ticks(EnterSeconds);
            player.DungeonGoal = gate.Index;
            _events.Add(new SimEvent(SimEventType.Dungeon, player.Id, amount: DungeonEntering, position: gate.Center));
        }

        // Come in: counted in, with the waves passed so far (a late one's share).
        void ArrivedInRift(Player player, DungeonInstance dungeon)
        {
            var run = RiftOf(dungeon);
            if (run != null && !run.Joined.ContainsKey(player.Id)) run.Joined[player.Id] = run.WavesPassed;
        }

        // Ready, or not any more, in the run they stand in before its challenge.
        public bool RiftReady(int playerId, bool ready)
        {
            var player = FindPlayer(playerId);
            var run = player == null ? null : RiftAt(player.Position);
            if (run == null || run.Phase != RiftPhase.Prep) return false;
            if (ready) run.Ready.Add(player.Id);
            else run.Ready.Remove(player.Id);
            return true;
        }

        // The challenge (3절 [도전]): taken by one in the run when everyone else in it is ready. The waves begin after
        // RiftStartSeconds; nobody new is counted for the health after this.
        public bool RiftChallenge(int playerId)
        {
            var player = FindPlayer(playerId);
            var run = player == null || player.IsDead ? null : RiftAt(player.Position);
            if (run == null || run.Phase != RiftPhase.Prep) return false;
            var inside = PlayersIn(run.Dungeon).ToList();
            if (inside.Any(p => p != player && !run.Ready.Contains(p.Id))) return false;
            run.Party = Math.Max(1, inside.Count);
            run.TowerMax = run.TowerHealth = TowerHealthFor(run.Level, run.Party, run.Stage);
            run.PutsLeft = RiftStageSheet.Current.Of(run.Stage).Rebuilds * run.Party;
            run.Phase = RiftPhase.Between;
            run.TicksLeft = Ticks(RiftStartSeconds);
            DungeonVersion++;
            _events.Add(new SimEvent(SimEventType.Rift, player.Id, amount: RiftStarted, position: run.Tower));
            return true;
        }

        void UpdateRiftDefense()
        {
            for (int i = _riftRuns.Count - 1; i >= 0; i--)
            {
                var run = _riftRuns[i];
                // Its slot went back to rock (everyone left for a minute): the run with it.
                if (_dungeons[run.Slot] != run.Dungeon)
                {
                    foreach (var monster in run.Monsters) monster.Health = 0;
                    _riftRuns.RemoveAt(i);
                    continue;
                }
                UpdateRiftRun(run);
            }
        }

        void UpdateRiftRun(RiftRun run)
        {
            run.Monsters.RemoveAll(m => m.IsDead || !_enemies.Contains(m));
            if (!run.Over) UpdateRiftFlow(run);
            switch (run.Phase)
            {
                case RiftPhase.Prep:
                    return;
                case RiftPhase.Won:
                case RiftPhase.Lost:
                    if (--run.TicksLeft > 0) return;
                    foreach (var player in PlayersIn(run.Dungeon).ToList()) LeaveTo(player, run.Gate);
                    CloseDungeon(run.Dungeon);
                    return;
            }
            if (run.TowerHealth <= 0)
            {
                EndRiftRun(run, false);
                return;
            }
            // Everyone in it down for RiftDownSeconds: lost (3절).
            var inside = PlayersIn(run.Dungeon).ToList();
            run.DownTicks = inside.Count > 0 && inside.All(p => p.IsDead) ? run.DownTicks + 1 : 0;
            if (run.DownTicks >= Ticks(RiftDownSeconds))
            {
                EndRiftRun(run, false);
                return;
            }
            if (run.Phase == RiftPhase.Between)
            {
                if (--run.TicksLeft <= 0) NextRiftWave(run);
                return;
            }
            // A wave: done when its monsters are, or after RiftWaveSeconds (but the last one only when it is beaten).
            bool cleared = run.MonstersLeft == 0;
            if (!cleared && (run.Wave >= RiftWaves || --run.TicksLeft > 0)) return;
            run.WavesPassed = run.Wave;
            if (run.Wave >= RiftWaves)
            {
                EndRiftRun(run, true);
                return;
            }
            run.Phase = RiftPhase.Between;
            run.TicksLeft = Ticks(RiftBetweenSeconds);
            run.TowerHealth = Math.Min(run.TowerMax, run.TowerHealth + run.TowerMax * TowerHealShare);
        }

        // The kinds that come at a level (3절 몬스터 구간): the level's band's own (BandOfLevel: 10-15 iron … 50
        // stardust, 55-60 orichalcum), none of the big bodies (they would fill a way); with fewer than three, the band just under it too
        // (D6: 40-45 has one kind of its own and took every older band's down to the slimes), else every band under it.
        public static List<MonsterDefinition> RiftDefenseKinds(IReadOnlyList<MonsterDefinition> monsters, int level)
        {
            int band = DamageBands.BandOfLevel(level);
            var own = monsters.Where(m => !m.Big && m.Band == band).ToList();
            if (own.Count >= 3) return own;
            var next = monsters.Where(m => !m.Big && (m.Band == band || m.Band == band - 1)).ToList();
            if (next.Count >= 3) return next;
            var under = monsters.Where(m => !m.Big && m.Band <= band).ToList();
            return under.Count > 0 ? under : monsters.Where(m => !m.Big).ToList();
        }

        // The zone a rift's monsters are made as strong as (World.ToughenForZone), so stage 1 is that level's field
        // (8절): the band's first level is zone 1, and each 5 levels past it one more (10 → 1, 15 → 2, 55 → 1, 60 → 2).
        public static int RiftZone(int level) => 1 + Math.Max(0, level - DamageBands.FirstLevelOf(DamageBands.BandOfLevel(level))) / 5;

        // The zone of one kind at the level: a kind of an older band (RiftDefenseKinds' fallback) one deeper, as it
        // would stand at the far end of its own band (D6), so the band's first rift hits as its field does.
        public static int RiftZone(int level, MonsterDefinition kind) =>
            RiftZone(level) + (kind != null && kind.Band < DamageBands.BandOfLevel(level) ? 1 : 0);

        // A rift monster's hits against its sheet at a level and stage, before an elite's or the fierce affix's.
        public static float RiftDefensePower(int level, int stage, MonsterDefinition kind = null) =>
            (1 + ZonePowerStep * (RiftZone(level, kind) - 1)) * RiftStageSheet.Current.Of(stage).Damage;

        // How many monsters a wave brings (8절): 8 and one more each wave, by the stage's count and the party; the fifth
        // only elites (twice a field elite group, six); the tenth its guardians and six to go with them.
        // The swarm affix's share more monsters a wave (D7): a field elite's swarm brings half as many again minions
        // (SwarmShare), but on every wave of a rift that was the heaviest of the four by far: bots held 5 of 56 swarm
        // runs of stages 7 to 10 against more than half of the others (Docs/RiftDefense.md 12절 D7).
        public const float RiftSwarmShare = 1.2f;

        // The tests' pick of the next run's affix in place of the roll.
        internal RiftAffix? RiftAffixNext;

        public static int RiftWaveCount(int wave, RiftStage stage, int party, RiftAffix affix)
        {
            float scale = stage.Count * DungeonParty(RiftCountPerPlayer, party) * ((affix & RiftAffix.Swarm) != 0 ? RiftSwarmShare : 1);
            int baseCount = wave == 5 || wave >= RiftWaves ? 6 : 8 + wave;
            return Math.Max(1, (int)MathF.Round(baseCount * scale));
        }

        void NextRiftWave(RiftRun run)
        {
            run.Wave++;
            run.Phase = RiftPhase.Wave;
            run.TicksLeft = Ticks(RiftWaveSeconds);
            var row = RiftStageSheet.Current.Of(run.Stage);
            var kinds = RiftDefenseKinds(_monsters.Monsters, run.Level);
            var mouths = run.Dungeon.Layout.RiftMouths.Take(RiftMouthsFor(run.Stage)).ToList();
            int count = RiftWaveCount(run.Wave, row, run.Party, run.Affix);
            _events.Add(new SimEvent(SimEventType.Rift, 0, amount: RiftWaveEvent + run.Wave, position: run.Tower));
            if (run.Wave >= RiftWaves)
            {
                var strongest = kinds.OrderByDescending(m => m.Health).First();
                int guardians = run.Stage >= 8 ? 2 : 1;
                for (int g = 0; g < guardians; g++)
                {
                    var guardian = SpawnRiftDefenseMonster(run, strongest, mouths[g % mouths.Count], row, RiftGuardian);
                    if (guardian == null) continue;
                    guardian.MaxHealth = guardian.Health = guardian.MaxHealth * (5 + run.Stage);
                    guardian.Charges = true;
                }
            }
            for (int i = 0; i < count; i++)
            {
                var enemy = SpawnRiftDefenseMonster(run, kinds[_random.Next(kinds.Count)], mouths[i % mouths.Count], row, RiftMonster);
                if (enemy == null) continue;
                bool elite = run.Wave == 5 || _random.Next(100) < row.ElitePercent;
                if (!elite) continue;
                MakeElite(enemy, EliteRank.Champion, RollAffixes(ChampionAffixes, 1, _random) | run.Affix);
                // A third of the elites go for the tower and nothing else (8절 몬스터 길).
                enemy.Charges = _random.Next(3) == 0;
            }
            DungeonVersion++;
        }

        // A wave's monster at a mouth, made as strong as the rift's level, then by the stage and the party.
        Enemy SpawnRiftDefenseMonster(RiftRun run, MonsterDefinition kind, (int X, int Y) mouth, RiftStage row, int rank)
        {
            for (int attempt = 0; attempt < 20; attempt++)
            {
                var at = TileMap.Center(mouth.X, mouth.Y) + new Vec2(_random.NextFloat() * 5 - 2.5f, _random.NextFloat() * 5 - 2.5f);
                if (Collision.Overlaps(Map, at, kind.Radius)) continue;
                var enemy = SpawnEnemy(kind, at);
                ToughenForZone(enemy, RiftZone(run.Level, kind));
                // A tough guardian's share comes once, from MakeElite's affix below (D7: it was here as well, ×2.25).
                float health = row.Health * DungeonParty(RiftHealthPerPlayer, run.Party);
                enemy.MaxHealth = enemy.Health = enemy.MaxHealth * health;
                enemy.Power *= row.Damage;
                enemy.Rift = rank;
                if (rank == RiftGuardian && run.Affix != RiftAffix.None) MakeElite(enemy, EliteRank.Leader, run.Affix);
                run.Monsters.Add(enemy);
                return enemy;
            }
            return null;
        }

        // A wave's monster with no player in reach walks the ways to the tower and, there, beats on it.
        bool MarchOnTower(Enemy enemy)
        {
            var run = RiftOf(enemy);
            if (run == null || run.Over) return false;
            var toTower = run.Tower - enemy.Position;
            float gap = toTower.Length - enemy.Definition.Radius - 1.2f;
            if (gap <= Math.Max(enemy.Definition.Reach, 0.4f))
            {
                enemy.Facing = toTower.Normalized;
                if (enemy.StateTicks > 0)
                {
                    enemy.StateTicks--;
                    return true;
                }
                enemy.StateTicks = Ticks(enemy.Definition.Cooldown + enemy.Definition.Windup);
                run.TowerHealth = Math.Max(0, run.TowerHealth - enemy.Damage * StructureShare);
                _events.Add(new SimEvent(SimEventType.Attack, enemy.Id, direction: enemy.Facing));
                return true;
            }
            // A machine beside the way is struck on the way past (6절 길 곁 설치물).
            if (RiftMachineInReach(run, enemy) is (int mx, int my)) return StrikePlaced(enemy, mx, my);
            var direction = gap < 1.5f ? toTower.Normalized : run.Flow.DirectionFrom(enemy.Position);
            if (direction.LengthSquared < 1e-6f) direction = toTower.Normalized;
            enemy.Facing = direction;
            // The way leads through a placed wall: it is broken (the field chose it as the cheapest).
            var probe = enemy.Position + direction * (enemy.Definition.Radius + 0.45f);
            int bx = TileMap.Cell(probe.X), by = TileMap.Cell(probe.Y);
            if (RiftBarrier(run, bx, by)) return StrikePlaced(enemy, bx, by);
            enemy.Position = Collision.Move(Map, enemy.Position, enemy.Definition.Radius, direction * (enemy.Speed * TickSeconds), monster: true);
            return true;
        }

        // How near a wave's monster turns on a player: RiftNotice, or never for one that goes for the tower alone.
        static float? RiftNoticeReach(Enemy enemy) =>
            enemy.Rift == RiftMonster || enemy.Rift == RiftGuardian ? enemy.Charges ? 0 : RiftNotice : (float?)null;

        // A wave's monster that has followed a player too far from its way turns back for the tower.
        bool RiftGivesUp(Enemy enemy, Player target) =>
            (enemy.Rift == RiftMonster || enemy.Rift == RiftGuardian) && (enemy.Charges || Vec2.Distance(target.Position, enemy.Position) > RiftChaseReach);

        // Beaten or lost: the monsters left go, and each player who came in gets their share in the bag (7절 보상).
        void EndRiftRun(RiftRun run, bool won)
        {
            run.Phase = won ? RiftPhase.Won : RiftPhase.Lost;
            run.TicksLeft = Ticks(RiftEndSeconds);
            // What was put down goes, won or lost (6절).
            ClearRiftPlacements(run);
            foreach (var monster in run.Monsters) monster.Health = 0;
            _enemies.RemoveAll(e => run.Monsters.Contains(e));
            run.Monsters.Clear();
            DungeonVersion++;
            _events.Add(new SimEvent(SimEventType.Rift, 0, amount: won ? RiftCleared : RiftFailed, position: run.Tower));
            var record = RecordOf(RiftRecordKey);
            if (won) record.Clears++;
            foreach (var (id, joinedAt) in run.Joined)
            {
                var player = FindPlayer(id);
                if (player == null) continue;
                float share = Math.Max(0, run.WavesPassed - joinedAt) / (float)RiftWaves;
                if (share <= 0) continue;
                if (won)
                {
                    Record(player, RecordKind.Rift, RiftClearsRecord);
                    player.Records.TryGetValue((RecordKind.Rift, RiftStageRecord), out int best);
                    if (run.Stage > best) player.Records[(RecordKind.Rift, RiftStageRecord)] = run.Stage;
                }
                GiveRiftReward(run, player, won, share);
            }
        }

        // What a player's chest holds: the stage's gear (and its rarities, beaten only), runes and crystals, the rift's
        // legendaries (beaten only) and a share of a level's experience (beaten only).
        void GiveRiftReward(RiftRun run, Player player, bool won, float share)
        {
            var row = RiftStageSheet.Current.Of(run.Stage);
            float scale = share * (won ? 1 + row.BonusPercent / 100f : RiftFailShare);
            int gear = (int)MathF.Floor(row.Gear * scale);
            int epic = won ? (int)MathF.Floor(row.Epic * share) : 0;
            int rare = won ? (int)MathF.Floor(row.Rare * share) : 0;
            int runes = (int)MathF.Floor(row.Runes * scale);
            int items = 0;
            void Put(Item item)
            {
                if (item == null) return;
                Register(item);
                items++;
                if (player.Inventory.TryAdd(item)) player.InventoryVersion++;
                else
                {
                    int before = _groundLoot.Count;
                    Place(item, null, run.Gate.Center, Tick);
                    Own(before, player, long.MaxValue);
                }
            }
            if (_lootGenerator != null)
            {
                for (int i = 0; i < gear; i++)
                {
                    var minimum = i < epic ? Rarity.Epic : i < epic + rare ? Rarity.Rare : Rarity.Uncommon;
                    Put(_lootGenerator.RollItem(run.Level, _random, (int)player.Stats.ItemRarity, minimum));
                }
                // Half runes, half support crystals (Docs/Classes.md 스킬 변형).
                var crystals = SkillSupports.Ids.Select(Loot.FindMaterial).Where(m => m != null).ToList();
                for (int i = 0; i < runes; i++)
                {
                    if (i % 2 == 1 && crystals.Count > 0) player.Inventory.AddMaterial(crystals[_random.Next(crystals.Count)]);
                    else if (_lootGenerator.RollRune(run.Level, _random) is RuneDefinition rune) player.Inventory.AddRune(rune);
                    player.InventoryVersion++;
                }
                if (won)
                {
                    string source = RiftSourceAt(run.Level);
                    foreach (var legendary in _lootGenerator.OthersOf(source))
                        if (RollLegendaryChance(legendary.LegendaryChance + RiftLegendaryPerStage * run.Stage))
                            Put(_lootGenerator.RollLegendary(legendary, _random));
                    // One roll for its weapons, then one of them (Docs/WeaponTable.md 3절).
                    var weapons = _lootGenerator.WeaponsOf(source);
                    if (weapons.Count > 0 && RollLegendaryChance(weapons.Max(w => w.LegendaryChance) + RiftLegendaryPerStage * run.Stage))
                        Put(_lootGenerator.RollLegendary(LootGenerator.PickWeapon(weapons, null, _random), _random));
                }
            }
            if (won)
            {
                GiveMarks(player, RiftMarks);
                int level = player.Level;
                int one = Leveling.TotalFor(level + 1) - Leveling.TotalFor(level);
                GainExperience(player, (int)MathF.Round(one * RiftClearLevelShare * run.Stage * share));
                // A calling item of the level's band, two from stage 6 (BE5, World.BossCall).
                if (Loot?.FindMaterial(CallBandFor(run.Level)) is MaterialDefinition call)
                {
                    player.Inventory.AddMaterial(call, run.Stage >= CallTwoFromStage ? 2 : 1);
                    player.InventoryVersion++;
                }
            }
            _events.Add(new SimEvent(SimEventType.Rift, player.Id, amount: RiftRewardEvent + items, position: player.Position));
        }

        // A Rift event's Amount for a player's chest: RiftRewardEvent + the pieces of gear in it.
        public const int RiftRewardEvent = 1000;

        // What a wave's monster gives as it falls (7절): its experience (more by the stage), half the coins and
        // materials, no gear (that is the chest's).
        void DropFromRiftMonster(Enemy enemy, Player killer)
        {
            ExperienceFrom(enemy);
            Record(killer, RecordKind.Kill, enemy.Definition.Id);
            if (_lootGenerator == null) return;
            var definition = enemy.Definition;
            if (definition.MaterialChance > 0 && _random.Chance(definition.MaterialChance / 200f))
            {
                var material = Loot.Materials.FirstOrDefault(m => m.Id == definition.MaterialId);
                if (material != null) DropMaterial(material, Scatter(enemy.Position));
            }
            DropTrophies(enemy, 0.5f);
            int level = Math.Max(definition.Level + enemy.ZoneLevels, 1);
            if (_random.Chance(CoinChance * 0.5f)) DropCoins(1 + level / CoinLevels + _random.Next(level / CoinLevels + 1), Scatter(enemy.Position));
        }

        // A wave monster's experience: RiftExperienceShare percent of the field's, 10% more for each stage past the first.
        int RiftExperience(Enemy enemy, int amount) =>
            RiftOf(enemy) is RiftRun run ? amount * RiftExperienceShare * (100 + RiftExperiencePerStage * (run.Stage - 1)) / 10000 : amount;

        // The tile of the type nearest the position within reach, or null.
        (int X, int Y)? NearestTile(Vec2 position, TileType type, float reach)
        {
            (int X, int Y)? best = null;
            float bestDistance = float.MaxValue;
            int r = (int)MathF.Ceiling(reach) + 1;
            int cx = TileMap.Cell(position.X), cy = TileMap.Cell(position.Y);
            for (int y = cy - r; y <= cy + r; y++)
            {
                for (int x = cx - r; x <= cx + r; x++)
                {
                    if (!Map.InBounds(x, y) || Map[x, y] != type) continue;
                    float d = Vec2.Distance(position, TileMap.Center(x, y));
                    if (d > reach || d >= bestDistance) continue;
                    best = (x, y);
                    bestDistance = d;
                }
            }
            return best;
        }
    }
}
