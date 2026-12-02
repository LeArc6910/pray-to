using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The rift defense's machines (Docs/RiftDefense.md 6절, D4), made in the world and brought in like the rest: the
    // turret's higher tiers (mithril, void, stardust), the mortar that lobs shells over walls into a crowd, and the repair
    // pillar that mends what stands near it on power. They work outside a rift too (a base's defense), where a tier is
    // simply stronger; in a rift a turret below the level's tier falls short (TierShortfall for each tier).
    public sealed partial class World
    {
        // A tier below the rift level's takes this share for each tier short (6절: iron at 50~60 is 0.6³ ≈ 22%).
        public const float TierShortfall = 0.6f;
        // Outside a rift each tier up is this much more on the world's flat damage.
        public const float WorldTierStep = 0.5f;
        // The tesla tower is made of mithril: the second tier.
        public const int TeslaTier = 1;

        // A shooter's tier: 0 the iron turret, 1 mithril (and the mortar, of obsidian), 2 void, 3 stardust; -1 for anything else.
        public static int TurretTier(TileType kind) => kind switch
        {
            TileType.Turret => 0,
            TileType.MithrilTurret => 1,
            TileType.Mortar => 1,
            TileType.VoidTurret => 2,
            TileType.StardustTurret => 3,
            _ => -1,
        };

        // The tier a rift's level asks for (6절 강화): iron 10~25, mithril 30~35, void 40~45, stardust 50~60.
        public static int RiftTier(int level) => level < 30 ? 0 : level < 40 ? 1 : level < 50 ? 2 : 3;

        // A turret of any tier (shoots ammo along a clear line).
        public static bool IsTurret(TileType kind) => kind != TileType.Mortar && TurretTier(kind) >= 0;

        // Machines that shoot what is put in them: the turrets (ammo) and the mortar (shells).
        public static bool IsLoadedShooter(TileType kind) => TurretTier(kind) >= 0;

        // What a shooter takes: a turret ammo, a mortar shells.
        public static bool ShooterTakes(TileType kind, MaterialDefinition material) =>
            material != null && (kind == TileType.Mortar ? material.Id == Shell : IsTurret(kind) && IsAmmo(material));

        // The mortar's shell, and its reach: not nearer than MortarMin, out to MortarRange, over walls; it bursts where it
        // lands and every monster within MortarBlast takes MortarShare of a mithril turret's shot.
        public const string Shell = "shell";
        public const float MortarMin = 4;
        public const float MortarRange = 12;
        public const float MortarBlast = 2;
        public const float MortarShare = 0.8f;

        // The repair pillar: within this reach, each second, what is placed (and a rift's tower) mends this share of its whole.
        public const float RepairReach = 5;
        public const float RepairShare = 0.01f;

        // Once its time is up a mortar with a shell lobs it at the crowd in its ring (the monster with the most others
        // within MortarBlast, the nearest of those), one shell a shot. Walls do not stop it.
        void RunMortar(Machine mortar)
        {
            if (mortar.Timer < mortar.Definition.Ticks) mortar.Timer++;
            if (mortar.Timer < mortar.Definition.Ticks) return;
            var shell = mortar.Input.Keys.FirstOrDefault(m => m.Id == Shell);
            if (shell == null) return;
            var at = TileMap.Center(mortar.X, mortar.Y);
            var inRing = _enemies.Where(e => !e.IsDead && !e.Away)
                .Where(e =>
                {
                    float d = Vec2.Distance(e.Position, at);
                    return d >= MortarMin && d <= MortarRange + MonsterSizes.Beyond(e.Definition.Radius);
                })
                .ToList();
            if (inRing.Count == 0) return;
            var target = inRing
                .OrderByDescending(e => inRing.Count(o => Vec2.Distance(o.Position, e.Position) <= MortarBlast))
                .ThenBy(e => Vec2.Distance(e.Position, at))
                .ThenBy(e => e.Id)
                .First();
            mortar.Timer = 0;
            Add(mortar.Input, shell, -1);
            var landing = target.Position;
            var toLanding = landing - at;
            _events.Add(new SimEvent(SimEventType.TurretShot, 0, amount: (int)(toLanding.Length * 10) + TurretShotKind * 4, direction: toLanding.Normalized,
                position: at));
            float damage = TurretDamageAt(at, TurretTier(TileType.Mortar)) * MortarShare;
            foreach (var enemy in _enemies.Where(e => !e.IsDead && !e.Away && Vec2.Distance(e.Position, landing) <= MortarBlast + MonsterSizes.Beyond(e.Definition.Radius)).ToList())
            {
                var push = enemy.Position - landing;
                TurretStrike(enemy, push.Length > 0.01f ? push.Normalized : toLanding.Normalized, damage, SkillTag.Fire);
            }
        }

        // A repair pillar runs on power alone: each second it takes RepairShare of its whole off what is broken on every
        // placed thing and machine within RepairReach, and mends a rift's tower in reach by the same share. One beam is shown, to
        // the tower or else to the first thing it mended.
        void RunRepairPillar(Machine pillar)
        {
            if (pillar.Timer < pillar.Definition.Ticks) pillar.Timer++;
            if (pillar.Timer < pillar.Definition.Ticks) return;
            pillar.Timer = 0;
            var at = TileMap.Center(pillar.X, pillar.Y);
            Vec2? beam = null;
            if (RiftAt(at) is RiftRun run && run.TowerHealth > 0 && run.TowerHealth < run.TowerMax && Vec2.Distance(run.Tower, at) <= RepairReach + 1)
            {
                run.TowerHealth = Math.Min(run.TowerMax, run.TowerHealth + run.TowerMax * RepairShare);
                beam = run.Tower;
            }
            int reach = (int)RepairReach;
            List<int> mended = null;
            foreach (var pair in _wallDamage)
            {
                int x = pair.Key % Map.Width, y = pair.Key / Map.Width;
                if (Math.Abs(x - pillar.X) > reach || Math.Abs(y - pillar.Y) > reach) continue;
                if (Vec2.Distance(TileMap.Center(x, y), at) > RepairReach) continue;
                // What was put up (a rift's placed things, a machine, an iron wall), never rock a player is digging.
                if (!RiftPlaced(x, y) && MachineAt(x, y) == null && Map[x, y] != TileType.IronWall) continue;
                (mended ??= new List<int>()).Add(pair.Key);
            }
            if (mended != null)
            {
                mended.Sort();
                foreach (int key in mended)
                {
                    int x = key % Map.Width, y = key / Map.Width;
                    float hardness = Math.Max(1, Tiles?.Find(Map[x, y])?.Hardness ?? 1);
                    float left = _wallDamage[key] - hardness * RepairShare;
                    if (left <= 0) _wallDamage.Remove(key);
                    else _wallDamage[key] = left;
                }
                beam ??= TileMap.Center(mended[0] % Map.Width, mended[0] / Map.Width);
            }
            if (beam is Vec2 to)
            {
                var along = to - at;
                _events.Add(new SimEvent(SimEventType.TurretShot, 0, amount: (int)(along.Length * 10) + TurretShotKind * 5, direction: along.Normalized,
                    position: at));
            }
        }

        // The playtest's pick of the next rift's shape: the run count moves on until the next seed lays that shape (the
        // shape stays the seed's, so every screen lays the same map).
        internal void RiftShapeNext(RiftShape shape)
        {
            var record = RecordOf(RiftRecordKey);
            for (int i = 0; i < 64 && RiftDefenseGenerator.ShapeFor(DungeonPocket.SeedFor(_forageSeed, RiftRecordKey, record.Entered)) != shape; i++)
                record.Entered++;
        }

        // The playtest's machines laid straight down in a run (the pocket is the world's edge, which Build leaves alone):
        // counted as the run's like a player's.
        internal void RiftLayForTest(int x, int y, TileType kind)
        {
            SetTile(x, y, kind);
            RiftPlacedTiles(new[] { (x, y) });
        }
    }
}
