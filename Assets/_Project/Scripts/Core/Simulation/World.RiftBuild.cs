using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // What players bring into a rift and put down (Docs/RiftDefense.md 6절, D2): walls, doors, turrets, generators and
    // poles from the bag go on any floor of the run's slot but near the tower and the mouths. Until the challenge a
    // pickaxe takes them back as they were; after it they stay. The waves walk round them where there is a way, break the
    // cheapest when there is none, and strike the machines beside their way. A placed thing lasts the blows of the level's
    // monsters (RiftHits) rather than its hardness, and when the run ends, won or lost, everything placed goes with what
    // was in it.
    public sealed partial class World
    {
        // Nothing within this many tiles of the tower's square, or of a mouth's middle.
        public const int RiftTowerKeep = 2;
        public const int RiftMouthKeep = 5;
        // A blow on a placed thing in the flow field's reckoning: this many steps of walking round instead. D5's maze bot
        // (CoreSandbox --rift --maze) measured the straight walk from a mouth to the tower at 39~76 steps (about 60), so a
        // stone wall (12 blows) is worth about one straight walk: the waves walk round until the way is twice the straight
        // one, then break through (7절 위험).
        public const int RiftStepsPerHit = 5;
        // How often the waves' way is laid again while a run is on, in ticks (and at once when a thing goes up or down).
        const int RiftFlowInterval = 15;
        // How far the field reaches by cost: across the slot and through a good many walls.
        const int RiftFlowReach = DungeonPocket.Inner * 16;

        // D3: in a rift a turret's shot is this share of a monster's health at the rift's level (before the stage's
        // multiplier, which turrets do not get: 6절), so a built turret keeps its share of the kills at every level.
        public const float RiftTurretShare = 0.5f;

        // What one turret (or tesla, or mortar) shot of the tier hits for at a spot (6절 강화): in the world the flat
        // damage, a half more for each tier up; in a rift's slot the level's share of a monster's health, cut to
        // TierShortfall for each tier the machine is below the level's (RiftTier).
        // The engineer's turret_damage (the best among the players) adds to either.
        internal float TurretDamageAt(Vec2 at, int tier = 0) => BaseTurretDamageAt(at, tier) * (100 + BestLifeEffect(LifeEffect.TurretDamage)) / 100f;

        float BaseTurretDamageAt(Vec2 at, int tier)
        {
            float flat = TurretDamage * (1 + WorldTierStep * Math.Max(0, tier));
            if (RiftAt(at) is not RiftRun run) return flat;
            var kinds = RiftDefenseKinds(_monsters.Monsters, run.Level);
            if (kinds.Count == 0) return flat;
            float health = (float)kinds.Average(m => m.Health * (1 + ZoneHealthStep * (RiftZone(run.Level, m) - 1)));
            return Math.Max(TurretDamage, health * RiftTurretShare * MathF.Pow(TierShortfall, Math.Max(0, RiftTier(run.Level) - tier)));
        }

        // How many of the level's monster blows a placed thing takes (6절 설치물 튼튼함).
        public static int RiftHits(TileType tile) => tile switch
        {
            TileType.Wall => 12,
            TileType.Door => 8,
            TileType.IronWall => 30,
            TileType.Turret => 15,
            TileType.TeslaTower => 15,
            TileType.MithrilTurret or TileType.VoidTurret or TileType.StardustTurret => 15,
            TileType.Mortar => 12,
            TileType.RepairPillar => 10,
            TileType.Generator => 10,
            TileType.PowerPole => 5,
            _ => 10,
        };

        // What may be put down in a rift at all: not a bed, a chest or a floor (they would be lost with the run, or claim
        // a bed in a place that goes away).
        public static bool RiftPlaceableKind(TileType tile) =>
            tile != TileType.Bed && tile != TileType.Chest && tile != TileType.LockedDoor && !TileMap.IsPaving(tile) && !TileMap.IsFarmland(tile);

        // Whether a tile of a run's map may take something (the host and the screen's frame ask the same): clear of the
        // tower's square by RiftTowerKeep, of each mouth by RiftMouthKeep and of the door out.
        public static bool RiftPlaceable(DungeonLayout layout, int x, int y)
        {
            if (layout?.RiftTower is not (int tx, int ty)) return false;
            if (x >= tx - RiftTowerKeep && x <= tx + 1 + RiftTowerKeep && y >= ty - RiftTowerKeep && y <= ty + 1 + RiftTowerKeep) return false;
            foreach (var (mx, my) in layout.RiftMouths)
                if (Math.Abs(x - mx) <= RiftMouthKeep && Math.Abs(y - my) <= RiftMouthKeep) return false;
            foreach (var (ex, ey) in layout.Exits)
                if (Math.Abs(x - ex) <= 1 && Math.Abs(y - ey) <= 1) return false;
            return true;
        }

        // The run whose slot the tile is in, while things may be put down there (D3: getting ready or between waves, not in
        // a wave nor after it ended; D8: between waves only while the party has puts left), or null.
        RiftRun RiftBuildRun(int x, int y)
        {
            if (!Map.InBounds(x, y) || !Map.InPocket(y)) return null;
            var run = RiftAt(TileMap.Center(x, y));
            return run == null || !RiftPutsOpen(run) || !RiftPlaceable(run.Dungeon.Layout, x, y) ? null : run;
        }

        // Whether a run takes another thing now (the host and the screen ask the same): any number while it is being made
        // ready, between waves while the party's puts last.
        public static bool RiftPutsOpen(RiftPhase phase, int putsLeft) =>
            phase == RiftPhase.Prep || phase == RiftPhase.Between && putsLeft > 0;

        static bool RiftPutsOpen(RiftRun run) => RiftPutsOpen(run.Phase, run.PutsLeft);

        // Where a player may build: anywhere off the world's edge, and in the pocket a rift's open floor.
        bool CanBuildAt(int x, int y, TileType kind) =>
            !Map.IsEdge(x, y) || RiftPlaceableKind(kind) && RiftBuildRun(x, y) != null;

        // The run that holds the placed tile, or null.
        RiftRun RiftPlacedRun(int x, int y)
        {
            if (!Map.InBounds(x, y) || !Map.InPocket(y)) return null;
            var run = RiftAt(TileMap.Center(x, y));
            return run != null && run.Placed.Contains(y * Map.Width + x) ? run : null;
        }

        public bool RiftPlaced(int x, int y) => RiftPlacedRun(x, y) != null;

        // Something was put down: counted as the run's, and the waves' way laid again.
        // One thing (a big machine's tiles together) put down after the challenge takes one of the party's puts.
        void RiftPlacedTiles(IEnumerable<(int X, int Y)> tiles)
        {
            RiftRun counted = null;
            foreach (var (x, y) in tiles)
            {
                if (!Map.InPocket(y) || !(RiftAt(TileMap.Center(x, y)) is RiftRun run)) continue;
                run.Placed.Add(y * Map.Width + x);
                run.FlowDirty = true;
                if (run.Phase == RiftPhase.Between && counted != run)
                {
                    counted = run;
                    run.PutsLeft = Math.Max(0, run.PutsLeft - 1);
                }
            }
        }

        // Taken back (before the challenge) or broken: no longer the run's, and nothing of it kept for a new player's
        // map (the slot is laid from its seed).
        void RiftForget(RiftRun run, int x, int y, int size)
        {
            foreach (var (tx, ty) in Footprint(x, y, Math.Max(1, size)))
            {
                int key = ty * Map.Width + tx;
                run.Placed.Remove(key);
                _wallDamage.Remove(key);
                if (Map[tx, ty] == TileType.Floor) _changedTiles.Remove(key);
            }
            run.FlowDirty = true;
        }

        // A pickaxe takes a placed thing back while the run is still being made ready (10절 A: not after the challenge).
        bool RiftTakesBack(int x, int y) => RiftPlacedRun(x, y) is RiftRun run && run.Phase == RiftPhase.Prep;

        // Whether a placed thing can be taken back by the player now (the screen's notice when it cannot).
        public bool RiftLocked(int x, int y) => RiftPlacedRun(x, y) is RiftRun run && run.Phase != RiftPhase.Prep;

        // The run ended (or its slot went): whatever was put down goes, with the ammo and fuel in it.
        void ClearRiftPlacements(RiftRun run)
        {
            foreach (int key in run.Placed.ToList())
            {
                int x = key % Map.Width, y = key / Map.Width;
                if (Map[x, y] != TileType.Floor) SetTile(x, y, TileType.Floor);
                _changedTiles.Remove(key);
                _wallDamage.Remove(key);
            }
            run.Placed.Clear();
            run.FlowDirty = true;
        }

        // The weight of one of the level's monsters' blows on a placed thing (its stage 1 hit, StructureShare of it).
        float RiftBlowFor(int level)
        {
            var kinds = RiftDefenseKinds(_monsters.Monsters, level);
            float hit = kinds.Count > 0 ? (float)kinds.Average(m => m.Damage * (1 + ZonePowerStep * (RiftZone(level, m) - 1))) : 10 * (1 + ZonePowerStep * (RiftZone(level) - 1));
            return Math.Max(1, hit * StructureShare);
        }

        // A placed thing's whole health in a rift.
        public float RiftHealthOf(RiftRun run, TileType tile) => RiftHits(tile) * run.Blow;

        // A placed tile the waves have to break to pass (a wall, a door, a machine).
        bool RiftBarrier(RiftRun run, int x, int y) =>
            run.Placed.Contains(y * Map.Width + x) && Map.BlocksMonsters(x, y);

        // What breaking it would cost a monster in steps: the blows left on it.
        int RiftBreakCost(RiftRun run, int x, int y)
        {
            if (!RiftBarrier(run, x, y)) return 0;
            if (AnchorOf(Map, x, y) is (int ax, int ay)) (x, y) = (ax, ay);
            var tile = Tiles?.Find(Map[x, y]);
            float hardness = Math.Max(1, tile?.Hardness ?? 1);
            float left = 1 - _wallDamage.GetValueOrDefault(y * Map.Width + x) / hardness;
            return RiftStepsPerHit * Math.Max(1, (int)MathF.Ceiling(RiftHits(Map[x, y]) * left));
        }

        // The waves' way to the tower: round what is placed when that is cheaper, else through the cheapest of it.
        void BuildRiftFlow(RiftRun run)
        {
            if (run.Flow == null)
            {
                run.Flow = new FlowField(Map)
                {
                    Through = (x, y) => RiftBarrier(run, x, y),
                    Cost = (x, y) => RiftBreakCost(run, x, y),
                };
            }
            var tower = run.Dungeon.Layout.RiftTower.Value;
            var beside = new List<Vec2>();
            for (int y = tower.Y - 1; y <= tower.Y + 2; y++)
                for (int x = tower.X - 1; x <= tower.X + 2; x++)
                    if (Map.InBounds(x, y) && !Map.IsSolid(x, y)) beside.Add(TileMap.Center(x, y));
            run.Flow.Build(beside, RiftFlowReach);
            run.FlowDirty = false;
        }

        void UpdateRiftFlow(RiftRun run)
        {
            if (run.FlowDirty || run.Phase == RiftPhase.Wave && Tick % RiftFlowInterval == 0) BuildRiftFlow(run);
        }

        // A machine placed beside a wave monster's way (6절 길 곁): within a tile of its body, or for one that shoots,
        // within its reach. The nearest, as its anchor tile, or null.
        (int X, int Y)? RiftMachineInReach(RiftRun run, Enemy enemy)
        {
            if (run.Placed.Count == 0) return null;
            float reach = enemy.Definition.ShotSpeed > 0 ? Math.Max(enemy.Definition.Reach, 1) : enemy.Definition.Radius + 1;
            (int X, int Y)? best = null;
            float bestDistance = float.MaxValue;
            foreach (int key in run.Placed)
            {
                int x = key % Map.Width, y = key / Map.Width;
                if (Tiles?.Machine(Map[x, y]) == null) continue;
                float nx = Math.Clamp(enemy.Position.X, x, x + 1), ny = Math.Clamp(enemy.Position.Y, y, y + 1);
                float distance = Vec2.Distance(enemy.Position, new Vec2(nx, ny));
                if (distance > reach || distance >= bestDistance) continue;
                best = (x, y);
                bestDistance = distance;
            }
            return best;
        }

        // How far a tile is broken (its hardness's worth when it gives way).
        internal float DamageOn(int x, int y) => _wallDamage.GetValueOrDefault(y * Map.Width + x);

        // Breaks a tile partway, in its hardness's worth (the tests' stand-in for a monster's blows).
        internal void Wound(int x, int y, float amount) => _wallDamage[y * Map.Width + x] = DamageOn(x, y) + amount;

        // A blow on a placed thing, at the monster's own pace.
        bool StrikePlaced(Enemy enemy, int x, int y)
        {
            enemy.Facing = (TileMap.Center(x, y) - enemy.Position).Normalized;
            if (enemy.StateTicks > 0)
            {
                enemy.StateTicks--;
                return true;
            }
            enemy.StateTicks = Ticks(enemy.Definition.Cooldown + enemy.Definition.Windup);
            _events.Add(new SimEvent(SimEventType.Attack, enemy.Id, direction: enemy.Facing));
            DamageBarrier(enemy, x, y);
            return true;
        }
    }
}
