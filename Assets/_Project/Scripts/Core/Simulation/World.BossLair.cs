using System;
using System.Linq;

namespace Game.Core
{
    // ---- A boss's lair (A4, LairGenerator, Docs/BossArenas.md 6절): its door in the field arena is a dungeon's gate
    // (DungeonGate.Lair). Going in lays the lair in a free slot of the pocket and puts its boss there, asleep, in its
    // form; it wakes by its own rule (World.BossWake). Anyone may come in by the door while the fight goes on and gets
    // up at the lair's way in (a late friend adds to its health, World.CountNewcomers). Left empty, the lair goes back
    // to rock with its boss (CloseDungeon); a boss felled there does not come back to the field. ----
    public sealed partial class World
    {
        DungeonInstance OpenLair(DungeonGate gate, int slot)
        {
            string key = "lair:" + gate.Lair.Id;
            var record = RecordOf(key);
            int serial = record.Entered++;
            ulong seed = DungeonPocket.SeedFor(_forageSeed, key, serial);
            var (layout, shape) = LairGenerator.Lay(Map, slot, seed, gate.Lair);
            var dungeon = new DungeonInstance(slot, gate, serial, seed, ZoneLevelAt(gate.Center), layout, key);
            _dungeons[slot] = dungeon;
            Biomes.SetPocket(slot, gate.Biome);
            DungeonVersion++;
            PlaceBoss(gate.Lair, shape);
            return dungeon;
        }

        // A boss of a lair called up without going in by its door (playtests, tests): its lair laid if it is not, and
        // the boss in it; null for a boss with no lair here.
        public Boss OpenLairOf(string bossId)
        {
            var gate = _gates.FirstOrDefault(g => g.Lair?.Id == bossId);
            if (gate == null) return null;
            // Every slot taken: the lairs no one is in go first (a playtest walks from lair to lair).
            if (DungeonOf(gate) == null && Array.IndexOf(_dungeons, null) < 0)
                foreach (var empty in _dungeons.Where(d => d != null && d.Gate.Lair != null && !_players.Any(p => !p.IsDead && DungeonAt(p.Position) == d)).ToList())
                    CloseDungeon(empty);
            if (OpenDungeon(gate) == null) return null;
            return _bosses.FirstOrDefault(b => b.Definition.Id == bossId && Map.InPocket(b.Home));
        }

        // Each tick of a fight in a lair: its ground changes as the boss's phase does (A5, DungeonLayout.Shifts). What
        // changed stays until the lair is gone (a boss set back to sleep fights on the narrowed ground).
        void ShiftLair(Boss boss)
        {
            if (boss.Phase < 2 || !Map.InPocket(boss.Home) || DungeonAt(boss.Home) is not DungeonInstance lair || lair.Gate.Lair == null) return;
            Progress(lair, DungeonFlags.LairPhase2);
            if (boss.Phase >= 3) Progress(lair, DungeonFlags.LairPhase3);
        }

        // The lair a boss stands in, or null for one in the field.
        public DungeonInstance LairOf(Boss boss) => Map.InPocket(boss.Home) ? DungeonAt(boss.Home) : null;
    }
}
