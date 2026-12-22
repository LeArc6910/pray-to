using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The place of a boss felled in this world, empty until someone calls it back (BE5, Docs/BossEncounters.md 5절):
    // its arena (in the field, or its lair while that stands) and, once called, the ticks left of the gathering.
    public sealed class BossCallSpot
    {
        internal BossCallSpot(int id, BossDefinition definition, ArenaShape arena)
        {
            Id = id;
            Definition = definition;
            Arena = arena;
        }

        public int Id { get; }
        public BossDefinition Definition { get; }
        public ArenaShape Arena { get; }
        public Vec2 Home => Arena.Middle;
        // Ticks left until it comes, 0 while nobody has called it.
        public int CallTicks { get; internal set; }
        public bool Calling => CallTicks > 0;
        // The awakening it was called at (EB6 N19, World.BossAwaken.cs); 0 for as it first was.
        public int Awakening { get; internal set; }
    }

    // ---- Calling a felled boss back (BE5, Docs/BossEncounters.md 5절) ----
    // The first time a boss comes by its gimmick. Once felled in a world (the world's record "boss:<id>", kept in its
    // save) it does not come back of itself, in the field or in its lair: its arena is left empty with a calling place
    // in its middle, where [부르기] spends a calling item and the boss comes after a short gathering, the short way.
    // A wipe sends it back to its empty place (the item spent). The items come from the rift defence's won chest, one of
    // its level band (two from stage 6), and the cave warden's sigil from the workbench.
    public sealed partial class World
    {
        // The calling items by level band, lowest first (materials.csv). One calls a boss whose arena names its band or a
        // lower one (arenas.csv call).
        public static readonly string[] CallBands = { "call_iron", "call_mithril", "call_obsidian", "call_void", "call_stardust" };
        public const float CallSeconds = 3;
        // A won rift defence of this stage or more gives two calling items (5절).
        public const int CallTwoFromStage = 6;
        const string FelledKey = "boss:";

        readonly List<BossCallSpot> _callSpots = new List<BossCallSpot>();
        public IReadOnlyList<BossCallSpot> CallSpots => _callSpots;

        // Whether the boss has been felled in this world (its record in the world's save).
        public bool Felled(string bossId) => DungeonRecordOf(FelledKey + bossId) is DungeonRecord record && record.Clears > 0;

        void NoteFelled(Boss boss)
        {
            RecordOf(FelledKey + boss.Definition.Id).Clears++;
            NoteAwakening(boss);
        }

        public static int BandOf(string item) => Array.IndexOf(CallBands, item);

        // The calling band a rift defence of this level gives (10·15 iron … 50·55·60 stardust).
        public static string CallBandFor(int level) => CallBands[Math.Max(0, Math.Min(CallBands.Length - 1, level / 10 - 1))];

        // Whether this item calls the boss: one its arena names, or a band no lower than the lowest band it names.
        public static bool CallsBoss(BossDefinition boss, string item)
        {
            var calls = boss?.Arena?.Calls;
            if (calls == null || calls.Count == 0 || string.IsNullOrEmpty(item)) return false;
            if (calls.Contains(item)) return true;
            int band = BandOf(item);
            int least = calls.Select(BandOf).Where(b => b >= 0).DefaultIfEmpty(-1).Min();
            return band >= 0 && least >= 0 && band >= least;
        }

        // The item a player would spend on the boss: the ones only it takes first (the warden's sigil), then the lowest
        // band that does; null with none in the bag.
        public MaterialDefinition CallItemOf(Player player, BossDefinition boss) => CallItemIn(player?.Inventory, Loot, boss);

        // The same for any bag (the view asks it of its own to name the item on [부르기]).
        public static MaterialDefinition CallItemIn(Inventory bag, LootData loot, BossDefinition boss)
        {
            if (bag == null || loot == null || boss?.Arena == null) return null;
            var order = boss.Arena.Calls.Where(c => BandOf(c) < 0).Concat(CallBands.Where(b => CallsBoss(boss, b)));
            foreach (var id in order)
                if (loot.FindMaterial(id) is MaterialDefinition material && bag.CountOf(material) > 0) return material;
            return null;
        }

        public BossCallSpot FindCallSpot(int id) => _callSpots.FirstOrDefault(s => s.Id == id);

        // [부르기] at a felled boss's empty place (InventoryCommand.Offer on its id): one calling item spent and the
        // gathering begun. False when it is not in reach, is being called already, or the bag holds nothing that calls it.
        bool CallBoss(Player player, BossCallSpot spot, int awakening)
        {
            if (spot.Calling || Vec2.Distance(player.Position, spot.Home) > AltarReach + spot.Definition.Radius) return false;
            var item = CallItemOf(player, spot.Definition);
            if (item == null || !player.Inventory.TakeMaterial(item))
            {
                _events.Add(new SimEvent(SimEventType.BossCall, spot.Id, player.Id, amount: CallRefused, position: spot.Home));
                return false;
            }
            player.InventoryVersion++;
            spot.Awakening = Math.Clamp(awakening, 0, AwakeningsOpen(spot.Definition));
            spot.CallTicks = Ticks(CallSeconds);
            _events.Add(new SimEvent(SimEventType.BossCall, spot.Id, player.Id, amount: CallBegun, position: spot.Home));
            return true;
        }

        // A call spot's phase field on the wire: the place where the attack index goes, which a sleeping boss leaves 0.
        public const int CallAway = 1;
        public const int CallGathering = 2;
        public static int CallSpotField(BossCallSpot spot) => (spot.Calling ? CallGathering : CallAway) << BossAttackShift;

        // BossCall's Amount: the gathering begun, or nothing in the bag to call it with.
        public const int CallBegun = 0;
        public const int CallRefused = 1;

        // Each tick: a gathering that is done brings its boss, awake at once with the players at its arena.
        void UpdateCallSpots()
        {
            for (int i = _callSpots.Count - 1; i >= 0; i--)
            {
                var spot = _callSpots[i];
                if (!spot.Calling || --spot.CallTicks > 0) continue;
                _callSpots.RemoveAt(i);
                var boss = PlaceBoss(spot.Definition, spot.Arena, spot.Awakening);
                Wake(boss);
            }
        }

        // A boss leaves for its empty place: felled, or set back once it had been felled (a wipe after a calling).
        void LeaveForCallSpot(Boss boss)
        {
            boss = boss.Lead;
            ClearAttacksFrom(boss);
            _bosses.Remove(boss);
            if (boss.Twin != null)
            {
                ClearAttacksFrom(boss.Twin);
                _bosses.Remove(boss.Twin);
            }
            _callSpots.Add(new BossCallSpot(_nextId++, boss.Definition, boss.Arena));
        }

        // A playtest's boss felled now (Client/Playtest "boss <id> fell"): recorded and gone to its empty place.
        internal void ForceFell(Boss boss)
        {
            boss = boss.Lead;
            NoteFelled(boss);
            LeaveForCallSpot(boss);
        }

        // After a save is put back: the bosses felled in it wait at their empty places instead of sleeping in them.
        void SettleFelled()
        {
            foreach (var boss in _bosses.Where(b => !b.IsDead && !b.IsSecond && b.State == BossState.Dormant && Felled(b.Definition.Id) && !ComesAtDawn(b.Definition)).ToList())
                LeaveForCallSpot(boss);
        }

        // A lair opened: its boss asleep in it the first time, its empty place after it has been felled.
        void PlaceLairBoss(BossDefinition definition, ArenaShape shape)
        {
            if (Felled(definition.Id) && !ComesAtDawn(definition)) _callSpots.Add(new BossCallSpot(_nextId++, definition, shape));
            else PlaceBoss(definition, shape);
        }

        // A felled lair boss's door opens only to one who holds what calls it (5절: "굴 문은 부름 아이템이 있을 때만 열림"),
        // unless the lair stands already (a friend went in with one).
        public bool LairUncalled(Player player, DungeonGate gate) =>
            gate?.Lair != null && DungeonOf(gate) == null && Felled(gate.Lair.Id) && !ComesAtDawn(gate.Lair) && CallItemOf(player, gate.Lair) == null;
    }
}
