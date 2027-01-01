using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // ---- What wakes a boss (A3, Docs/BossArenas.md 3절, arenas.csv wake). The person (2026-11-29): bosses should not all
    // wait in the middle of a round room. The host decides every wake; a client only asks at an altar (InventoryCommand.
    // Offer).
    //  - Near: anyone a tile inside its ground (the old way).
    //  - Threshold: anyone two tiles over the edge of its ground (the statue that rises as one steps in).
    //  - Ambush: anyone passing within AmbushReach of where it lies hidden; the arena looks like any other ground.
    //  - Trigger: its things standing in the arena while it sleeps (eggs, banners, veins: arenas.csv trigger, how
    //    many) all broken; who breaks the last wakes it.
    //  - Summon: an offering at the altar in its middle: nothing the first time it is called in this world, then
    //    arenas.csv offer (one of it from the bag); with no offer named, nothing ever.
    //  - Roam: it walks a round of its ground while it sleeps and wakes when someone on its ground comes within RoamSight.
    //  - Dawn: as Near, but only between DawnFrom and DawnTo by the game's clock (Docs/EndgameBosses.md N10).
    // Asleep it takes no blow: only its rule wakes it. Its fighters are those at its arena as it wakes, fixed for the
    // fight behind its fog wall (Docs/BossEncounters.md 2절). ----
    public sealed partial class World
    {
        public const float AmbushReach = 3;
        public const float RoamSight = 8;
        // A roaming boss's pace asleep: a share of its own.
        const float RoamPace = 0.4f;
        // How far round its ground its round goes: a share of the ground's reach each way.
        const float RoamOut = 0.6f;
        const int RoamStops = 6;
        public const int DawnFrom = 4 * 60, DawnTo = 7 * 60;
        // How near its middle a player must stand to make an offering.
        public const float AltarReach = 2.5f;

        static BossWake WakeOf(Boss boss) => boss.Definition.Arena?.Wake ?? BossWake.Near;

        // Every tick of a sleeping boss: whether its rule is met.
        void Slumber(Boss boss)
        {
            if (BossesHold) return;
            var wake = WakeOf(boss);
            switch (wake)
            {
                case BossWake.Threshold:
                    if (_players.Any(p => Rouses(p, boss) && boss.Arena.Holds(p.Position, -2))) Wake(boss);
                    break;
                case BossWake.Ambush:
                    if (_players.Any(p => Rouses(p, boss) && Vec2.Distance(p.Position, boss.Home) <= AmbushReach + boss.Definition.Radius)) Wake(boss);
                    break;
                case BossWake.Trigger:
                    if (TriggerCount(boss) > 0 && !PropsOf(boss, TriggerKind(boss)).Any(p => p.Wakes)) Wake(boss);
                    break;
                case BossWake.Summon:
                    break;
                case BossWake.Gimmick:
                    Puzzle(boss);
                    break;
                case BossWake.Roam:
                    Roam(boss);
                    if (_players.Any(p => Rouses(p, boss) && boss.Arena.Holds(p.Position, 0) && Vec2.Distance(p.Position, boss.Position) <= RoamSight)) Wake(boss);
                    break;
                case BossWake.Dawn:
                    int minute = Calendar.MinuteOfDay(Clock);
                    if (minute >= DawnFrom && minute < DawnTo && _players.Any(p => Rouses(p, boss) && boss.Arena.Holds(p.Position, -1))) Wake(boss);
                    break;
                default:
                    if (_players.Any(p => Rouses(p, boss) && boss.Arena.Holds(p.Position, -1))) Wake(boss);
                    break;
            }
        }

        // Whether the player's being there can wake it: one the test ground stood before it does once they come nearer
        // (World.TestGround.cs).
        bool Rouses(Player player, Boss boss) => !player.IsDead && !StoodStill(player, boss);

        // ---- Trigger: the things it sleeps among ----

        static int TriggerCount(Boss boss) => WakeOf(boss) == BossWake.Trigger ? Math.Max(1, boss.Definition.Arena?.Trigger ?? 3) : 0;

        // What its things are: by its arena's idea.
        static PropKind TriggerKind(Boss boss) => boss.Definition.Arena?.Kind switch
        {
            ArenaKind.Mine => PropKind.Vein,
            ArenaKind.Warcamp => PropKind.Banner,
            // The straw dummies one practises on (EB2): knocked down before the fight, cut down in it.
            ArenaKind.Clearing => PropKind.Pillar,
            _ => PropKind.Egg,
        };

        // As it is placed or set back to sleep: its things stand again, round its middle at half its ground's reach.
        void SetTriggers(Boss boss)
        {
            if (WakeOf(boss) == BossWake.Gimmick)
            {
                SetGimmick(boss);
                return;
            }
            int count = TriggerCount(boss);
            if (count == 0) return;
            var kind = TriggerKind(boss);
            _props.RemoveAll(p => p.Owner == boss.Id && p.Wakes);
            float radius = PropRadius(kind);
            float turn = (boss.Id % 7) * 0.37f;
            for (int i = 0; i < count; i++)
            {
                var at = Collision.Resolve(Map, boss.Arena.Out(Vec2.FromAngle(turn + i * 2 * MathF.PI / count), boss.ArenaRadius * 0.55f), radius);
                if (!boss.Arena.Holds(at, -radius)) at = boss.Arena.Keep(at, radius + 0.5f);
                var prop = new BossProp(_nextId++, boss.Id, kind, at, radius, Math.Max(1, boss.Definition.Health * TriggerShare)) { Wakes = true };
                _props.Add(prop);
            }
        }

        // What each takes to break: a little of its boss's health (a few blows).
        public const float TriggerShare = 0.02f / HealthGrown;
        // The hero's dummies are straw, and all of them must be down before the dawn is over: a few blows each.
        public const float StrawShare = 0.005f / HealthGrown;

        // How many of its things are left standing, for the screen's "1/3".
        public int TriggersLeft(Boss boss) => _props.Count(p => p.Owner == boss.Id && p.Wakes);

        // ---- Summon: the altar ----

        // An offering at the boss's altar (the [바치기] button, InventoryCommand.Offer): false with no altar near, or no
        // offering in the bag when one is asked.
        // awakening: how far a felled boss is called back awakened (World.BossAwaken.cs), held to what is open.
        public bool Offer(int playerId, int bossId, int awakening = 0)
        {
            var player = FindPlayer(playerId);
            // A felled boss's empty place: [부르기] (BE5, World.BossCall).
            if (FindCallSpot(bossId) is BossCallSpot spot) return player != null && !player.IsDead && CallBoss(player, spot, awakening);
            var boss = _bosses.FirstOrDefault(b => b.Id == bossId && !b.IsDead);
            if (player == null || player.IsDead || boss == null || boss.State != BossState.Dormant) return false;
            if (Vec2.Distance(player.Position, boss.Home) > AltarReach + boss.Definition.Radius) return false;
            // A gimmick's bait, laid where it sleeps (World.BossGimmick); its next step comes on the next tick.
            if (WakeOf(boss) == BossWake.Gimmick) return StepNow(boss) is GimmickStep { Kind: GimmickKind.Bait } bait && LayBait(player, boss, bait);
            if (WakeOf(boss) != BossWake.Summon) return false;
            string offer = boss.Definition.Arena?.Offer ?? "";
            // The first calling in this world asks nothing: it teaches the way (Docs/BossArenas.md 7절 3).
            if (_bossesMet.Contains(boss.Definition.Id) && offer.Length > 0)
            {
                var material = Loot?.FindMaterial(offer);
                if (material == null || !player.Inventory.TakeMaterial(material)) return false;
                player.InventoryVersion++;
            }
            Wake(boss);
            return true;
        }

        // ---- Roam ----

        // A step along its round: stop to stop round its ground, back to its middle's side when it has none.
        void Roam(Boss boss)
        {
            var target = RoamStop(boss, boss.RoamStep);
            var way = target - boss.Position;
            float step = boss.Definition.Speed * RoamPace * TickSeconds;
            if (way.Length <= step + 0.05f)
            {
                boss.RoamStep = (boss.RoamStep + 1) % RoamStops;
                return;
            }
            var before = boss.Position;
            MoveBoss(boss, way.Normalized * step);
            // Stuck on something: on to the next stop.
            if (Vec2.Distance(before, boss.Position) < step * 0.2f) boss.RoamStep = (boss.RoamStep + 1) % RoamStops;
        }

        Vec2 RoamStop(Boss boss, int step) =>
            KeepOnFloor(boss, boss.Arena.Out(Vec2.FromAngle(step * 2 * MathF.PI / RoamStops), boss.ArenaRadius * RoamOut), boss.Definition.Radius);

        // ---- Its fighters and its fog wall (Docs/BossEncounters.md 2절) ----

        // A fighter who falls stays one for the win; one who walks out past its margin is one no more.
        void KeepFighters(Boss boss)
        {
            if (boss.CountedFor.Count == 0) return;
            foreach (var player in _players)
            {
                if (!boss.CountedFor.Contains(player.Id)) continue;
                if (player.IsDead) boss.Fallen.Add(player.Id);
                if (player.IsDead || !AtIt(boss, player)) boss.CountedFor.Remove(player.Id);
            }
        }

        // Rising elsewhere, a fallen fighter stays one of those who share the win, though no longer one of the fight.
        void FallFromFights(Player player)
        {
            foreach (var boss in _bosses)
                if (boss.CountedFor.Remove(player.Id)) boss.Fallen.Add(player.Id);
        }

        // For the sims and tests: a sleeping boss woken as if its gimmick were done (a fight's numbers, not its puzzle).
        internal void WakeNow(Boss boss)
        {
            if (boss.State != BossState.Dormant || boss.IsDead) return;
            // What stands to be done before it wakes goes as its last step would take it (World.BossGimmick.cs): left
            // standing it would count among the things its attacks may raise.
            _props.RemoveAll(p => p.Owner == boss.Id && p.Wakes);
            Wake(boss);
        }

        // For the tests and playtests: a player made one of a fight under way, as if they had stood there as it woke.
        internal void JoinFight(Boss boss, Player player) => boss.CountedFor.Add(player.Id);

        // Anyone else is kept off its ground: put back just outside, the way they came, and told why. A lair needs no
        // wall here, its door is shut (World.EnterDungeon).
        void ShutOut(Boss boss)
        {
            if (Map.InPocket(boss.Home)) return;
            foreach (var player in _players)
            {
                if (player.IsDead || boss.CountedFor.Contains(player.Id) || !boss.Arena.Holds(player.Position, PlayerRadius)) continue;
                var away = player.Position - boss.Home;
                float angle = away.Length > 1e-3f ? away.Angle : -MathF.PI / 2;
                var spot = OutsideWall(boss, angle);
                if (spot == null) continue;
                player.Position = spot.Value;
                // Told once a little while, not each tick they lean on it.
                if (_shutTold.TryGetValue((boss.Id, player.Id), out long told) && Tick < told) continue;
                _events.Add(new SimEvent(SimEventType.BossShut, boss.Id, player.Id));
                _shutTold[(boss.Id, player.Id)] = Tick + Ticks(2);
            }
        }

        readonly Dictionary<(int Boss, int Player), long> _shutTold = new Dictionary<(int Boss, int Player), long>();

        Vec2? OutsideWall(Boss boss, float angle)
        {
            for (float further = 0.5f; further <= 6; further += 1.5f)
                for (int turn = 0; turn <= 12; turn++)
                {
                    float a = angle + (turn % 2 == 0 ? 1 : -1) * (turn + 1) / 2 * MathF.PI / 12;
                    var at = Collision.Resolve(Map, boss.Arena.Beyond(Vec2.FromAngle(a), PlayerRadius + further), PlayerRadius);
                    if (!boss.Arena.Holds(at, PlayerRadius - 0.01f) && !Collision.Overlaps(Map, at, PlayerRadius)) return at;
                }
            return null;
        }
    }
}
