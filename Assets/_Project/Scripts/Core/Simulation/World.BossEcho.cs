using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // ---- Hero Kyle's own rules (EB2, Docs/EndgameBosses.md N6·N10·N11), each a word of a sheet any boss may use:
    //  - an echo (boss_attacks.csv echo): another boss's blow relived. Only of bosses felled in this world; in the last
    //    phase two come at once, EchoDelay apart;
    //  - reading a roll (target rolled): the blow falls where a fighter's roll last ended, and is only chosen while one
    //    ended within ReadSeconds;
    //  - a boss of the dawn (arenas.csv trigger "dawn>..."): its steps begin only at dawn, and felled it needs no calling
    //    (the person's decision 4): it is back in its place by itself, once each dawn. ----
    public sealed partial class World
    {
        // Between two echoes laid at once.
        public const float EchoDelay = 0.5f;
        // How long after a roll ended it may still be read.
        public const float ReadSeconds = 2;
        // How long a felled boss of the dawn is away (its last words) before it stands asleep in its place again.
        public const float DawnBackSeconds = 12;

        // ---- Echoes ----

        bool CanEcho(BossAttack attack) => attack.Base.EchoOf == null || Felled(attack.Base.EchoOf.Id);

        static bool EchoesTwice(Boss boss, BossAttack attack) =>
            attack.Base.EchoOf != null && boss.Definition.PhaseCount > 1 && boss.Phase >= boss.Definition.PhaseCount;

        // For the playtests, the sims and the tests: the bosses its echoes come from, felled in this world.
        internal void ForceEchoes(BossDefinition boss)
        {
            foreach (var source in boss.Attacks.Where(a => a.EchoOf != null).Select(a => a.EchoOf.Id).Distinct())
                if (!Felled(source)) RecordOf(FelledKey + source).Clears++;
        }

        // ---- Reading a roll ----

        bool JustRolled(Player player) => player.RolledTick >= 0 && Tick - player.RolledTick <= Ticks(ReadSeconds);

        bool CanRead(BossAttack attack, List<Player> fighters) => attack.Target != AttackTarget.Rolled || fighters.Any(JustRolled);

        // Whose roll ended last (the nearest first among those who never rolled, so the order is always the same).
        static Player LastRolled(List<Player> fighters) => fighters.OrderByDescending(p => p.RolledTick).ThenBy(p => p.Id).First();

        // Where their roll ended, or where they stand when that was long ago.
        Vec2 RollEnd(Player player) =>
            player.RolledTick >= 0 && Tick - player.RolledTick <= Ticks(ReadSeconds + ApproachSeconds) ? player.RolledTo : player.Position;

        // ---- The dawn ----

        readonly List<(BossDefinition Definition, ArenaShape Arena, long Tick)> _dawnBack = new List<(BossDefinition, ArenaShape, long)>();

        public static bool IsDawn(long clock)
        {
            int minute = Calendar.MinuteOfDay(clock);
            return minute >= DawnFrom && minute < DawnTo;
        }

        // Which dawn the clock is on or past, from 1: it turns at DawnFrom, not with the day at six.
        static int DawnOf(long clock) =>
            (int)((Math.Max(0, clock) + (Calendar.MorningHour * 60 - DawnFrom) * Calendar.TicksPerDay / (24 * 60)) / Calendar.TicksPerDay) + 1;

        public static bool ComesAtDawn(BossDefinition boss) => boss?.Arena != null && boss.Arena.Steps.Count > 0 && boss.Arena.Steps[0].Kind == GimmickKind.Dawn;

        // Whether it is a dawn it has not been felled in yet (the day of its record in the world's save).
        bool DawnFor(BossDefinition boss) => IsDawn(Clock) && DungeonRecordOf(FelledKey + boss.Id)?.LastClearDay != DawnOf(Clock);

        void LeaveTillDawn(Boss boss)
        {
            RecordOf(FelledKey + boss.Definition.Id).LastClearDay = DawnOf(Clock);
            ClearAttacksFrom(boss);
            _bosses.Remove(boss);
            _dawnBack.Add((boss.Definition, boss.Arena, Tick + Ticks(DawnBackSeconds)));
        }

        // Back asleep in its place, unless that has gone meanwhile (its lair closed: the next one opened has it).
        void UpdateDawn()
        {
            for (int i = _dawnBack.Count - 1; i >= 0; i--)
            {
                var (definition, arena, tick) = _dawnBack[i];
                if (Tick < tick) continue;
                _dawnBack.RemoveAt(i);
                if (_bosses.Any(b => b.Definition == definition)) continue;
                if (Map.InPocket(arena.Middle) && DungeonAt(arena.Middle)?.Gate.Lair != definition) continue;
                PlaceBoss(definition, arena);
            }
        }
    }
}
