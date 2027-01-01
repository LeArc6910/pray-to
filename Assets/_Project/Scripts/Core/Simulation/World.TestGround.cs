using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // One hit a player took in the test ground (Docs/TestGround.md 맞은 기록): who and what, how hard before and after
    // armor, the armor weighed against the band of whatever hit (DamageBands), and the share of the player's health it
    // took. The owner reads these to judge how hard the game hits (Docs/Difficulty.md).
    public sealed class HitRecord
    {
        public long Tick { get; internal set; }
        // The monster's or boss's name ("동굴 수호자", "슬라임 우두머리"), or what the ground did ("땅").
        public string Who { get; internal set; }
        // Its attack's name (monster_attacks.csv, boss_attacks.csv name), "몸통 공격" for a plain blow, "화상", "독",
        // "추락", "포효".
        public string What { get; internal set; }
        // What kind of hit it is (Docs/Difficulty.md): its target is the share of the health of a character of its band
        // in that band's gear it should take. None for burns, poison and falls.
        public HitKind Kind { get; internal set; }
        // Before armor, and what got through.
        public float Raw { get; internal set; }
        public int Amount { get; internal set; }
        public float MaxHealth { get; internal set; }
        public float HealthAfter { get; internal set; }
        // Whether armor weighed it (a burn, a poison's bite and a fall go past armor), the player's armor, the band of
        // whatever hit and that band's armor (DamageBands.ArmorOf), and the share that got through.
        public bool Armored { get; internal set; }
        public float Armor { get; internal set; }
        public int Band { get; internal set; }
        public float BandArmor { get; internal set; }
        // The attack's element and how much of it the player's resistance took off, in percent.
        public SkillTag Element { get; internal set; }
        public int Resist { get; internal set; }
        public float Share { get; internal set; }
        // Zones past the first the monster was made in (World.ToughenForZone: +35% a zone); 0 for a boss.
        public int ZoneLevels { get; internal set; }
        // It would have felled the player, and "죽지 않기" kept them at 1.
        public bool Saved { get; internal set; }

        // The share of the player's maximum health it took.
        public float Fraction => MaxHealth > 0 ? Amount / MaxHealth : 0;

        // The target share for its kind, 0 when it has none.
        public float Aim => Kind == HitKind.None ? 0 : DamageBands.TargetOf(Kind).Aim;
    }

    // The test ground (Docs/TestGround.md): a world that is never saved, where the owner tries the difficulty by playing.
    // The host keeps a log of the hits each player takes, can keep a player from falling, and can let them get up where
    // they choose. Nothing here runs in an ordinary world (TestGround off).
    public sealed partial class World
    {
        // Set by the host that makes the test ground; nothing else turns it on.
        public bool TestGround { get; set; }

        public const int HitLogSize = 12;

        readonly Dictionary<int, List<HitRecord>> _hitLogs = new Dictionary<int, List<HitRecord>>();
        readonly Dictionary<int, int> _hitCounts = new Dictionary<int, int>();
        readonly HashSet<int> _undying = new HashSet<int>();
        readonly Dictionary<int, Vec2> _risings = new Dictionary<int, Vec2>();

        // The last HitLogSize hits on the player, oldest first; empty outside the test ground.
        public IReadOnlyList<HitRecord> HitsOn(int playerId) =>
            _hitLogs.TryGetValue(playerId, out var log) ? log : (IReadOnlyList<HitRecord>)Array.Empty<HitRecord>();

        // How many hits the log has had since it began (it goes up even when the oldest fall off).
        public int HitCount(int playerId) => _hitCounts.TryGetValue(playerId, out int count) ? count : 0;

        public void ClearHits(int playerId)
        {
            _hitLogs.Remove(playerId);
            _hitCounts.Remove(playerId);
        }

        // "죽지 않기": the player's health never goes under 1 (only in the test ground).
        public bool Undying(int playerId) => TestGround && _undying.Contains(playerId);

        public void SetUndying(int playerId, bool on)
        {
            if (on && TestGround) _undying.Add(playerId);
            else _undying.Remove(playerId);
        }

        // "여기서 일어나기": a fallen player gets up here instead of at the last camp or at home (only in the test ground).
        public Vec2? RisingOf(int playerId) => TestGround && _risings.TryGetValue(playerId, out var at) ? at : (Vec2?)null;

        public void SetRising(int playerId, Vec2? at)
        {
            if (at is Vec2 spot && TestGround) _risings[playerId] = spot;
            else _risings.Remove(playerId);
        }

        // HurtPlayer's last say: keeps an undying player at 1 and notes the hit. Returns whether it kept them.
        bool NoteHitOnPlayer(Player player, int source, int cause, float raw, int amount, bool armor, string kind)
        {
            if (!TestGround) return false;
            bool saved = false;
            if (player.Health < 1 && _undying.Contains(player.Id))
            {
                player.Health = 1;
                saved = true;
            }
            int band = BandOf(source, player);
            var (who, what, hitKind, zone) = Describe(source, cause, armor, kind);
            if (!_hitLogs.TryGetValue(player.Id, out var log)) _hitLogs[player.Id] = log = new List<HitRecord>();
            log.Add(new HitRecord
            {
                Tick = Tick,
                Who = who,
                What = what,
                Kind = hitKind,
                Raw = raw,
                Amount = amount,
                MaxHealth = player.Stats.MaxHealth,
                HealthAfter = Math.Max(0, player.Health),
                Armored = armor,
                Armor = player.Stats.Armor,
                Band = band,
                BandArmor = DamageBands.ArmorOf(band),
                Element = armor ? ElementOf(source) : SkillTag.None,
                Resist = armor ? (int)MathF.Round((1 - ResistShare(player, ElementOf(source), HitKindOf(source, cause) is HitKind.Ultimate or HitKind.Doom)) * 100) : 0,
                Share = armor ? DamageBands.Share(player.Stats.Armor, band, HitKindOf(source, cause)) : 1,
                ZoneLevels = zone,
                Saved = saved,
            });
            if (log.Count > HitLogSize) log.RemoveAt(0);
            _hitCounts[player.Id] = HitCount(player.Id) + 1;
            return saved;
        }

        // Who dealt a hit and with what, by the source's id and the hit's cause (a monster's attack's Index, a boss's
        // attack's place from 1, 0 for a plain blow or a roar).
        (string Who, string What, HitKind Kind, int Zone) Describe(int source, int cause, bool armor, string kind)
        {
            if (source != 0 && FindEnemy(source) is Enemy enemy)
            {
                var definition = enemy.Definition;
                string who = definition.Name + (enemy.Elite == EliteRank.Leader ? " 우두머리" : enemy.Elite == EliteRank.Champion ? " 챔피언" : "");
                var hit = enemy.Elite != EliteRank.None && definition.Size != MonsterSize.XL ? HitKind.Elite : DamageBands.KindOf(definition);
                if (kind != null) return (who, kind, HitKind.None, enemy.ZoneLevels);
                var attack = cause > 0 ? definition.Attacks.FirstOrDefault(a => a.Index == cause) : null;
                return (who, attack?.Name ?? "몸통 공격", hit, enemy.ZoneLevels);
            }
            if (source != 0 && FindBoss(source) is Boss boss)
            {
                if (kind != null) return (boss.Definition.Name, kind, HitKind.None, 0);
                var attacks = boss.Definition.Attacks;
                if (cause >= 1 && cause <= attacks.Count) return (boss.Definition.Name, attacks[cause - 1].Name, DamageBands.KindOf(attacks[cause - 1]), 0);
                return (boss.Definition.Name, "포효", HitKind.Roar, 0);
            }
            // A gone monster's shot or pool, a vent, an icicle, a fall.
            return ("땅", kind ?? (armor ? "함정" : "불길"), HitKind.None, 0);
        }

        // ---- What the test panel does, on the host (Client/TestPanel.cs through Playtest.cs's "test" commands) ----

        // Every monster within reach of the player is gone at once (no drops, no experience), as the playtests' "clear".
        // Bosses are left.
        public int ClearMonstersNear(Vec2 at, float reach)
        {
            int cleared = 0;
            foreach (var enemy in _enemies.Where(e => !e.IsDead && Vec2.Distance(e.Position, at) <= reach))
            {
                enemy.Health = 0;
                cleared++;
            }
            return cleared;
        }

        // A monster of the kind near the spot as one of the field there would be (World.ToughenForZone): as it is, as a
        // pack's leader with two of its own kind beside it, as a band of champions, or a pack of five. Returns them.
        public List<Enemy> SpawnForTest(MonsterDefinition kind, Vec2 near, EliteRank rank, int count = 1)
        {
            var made = new List<Enemy>();
            if (kind == null) return made;
            if (rank != EliteRank.None)
            {
                var first = SpawnFitting(kind, near);
                if (first == null) return made;
                var at = first.Position;
                _enemies.Remove(first);
                var elite = MakeEliteHere(kind, at, rank, rank == EliteRank.Leader ? RiftAffix.Guard : RiftAffix.Fierce,
                    rank == EliteRank.Leader && kind.Size != MonsterSize.XL ? kind : null, rank == EliteRank.Leader && kind.Size != MonsterSize.XL ? 2 : 0);
                made.AddRange(_enemies.Where(e => e == elite || PackOf(e) != null && PackOf(e) == PackOf(elite)));
                return made;
            }
            for (int i = 0; i < Math.Max(1, count); i++)
            {
                var spot = near + (i == 0 ? Vec2.Zero : Vec2.FromAngle(2 * MathF.PI * i / count) * 1.6f);
                var enemy = SpawnFitting(kind, spot);
                if (enemy == null) continue;
                ToughenForZone(enemy, ZoneLevelAt(enemy.Position));
                made.Add(enemy);
            }
            if (made.Count > 1) Gather(made);
            return made;
        }

        // Where a boss's arena is, whether it stands now or waits to come back.
        public Vec2? BossHome(string id)
        {
            var boss = _bosses.FirstOrDefault(b => b.Definition.Id == id);
            if (boss != null) return boss.Home;
            foreach (var respawn in _callSpots) if (respawn.Definition.Id == id) return respawn.Arena.Middle;
            return null;
        }

        // Whether the panel can bring this boss and stand one before it: its arena is there now, or (only in the test
        // ground) it has a lair to lay, whatever its door asks of a visitor elsewhere (its clue, its calling item).
        public bool CanBringBoss(string id) => BossHome(id) != null || TestGround && LairGateOf(id) != null;

        // The door of the boss's lair; the second of a pair lies in the first's.
        DungeonGate LairGateOf(string id) => _gates.FirstOrDefault(g => g.Lair != null && (g.Lair.Id == id || g.Lair.Twin?.Id == id));

        // The boss back in its arena now, asleep and whole: one waiting at its empty place (BE5) comes back at once, one
        // awake goes back to sleep. In the test ground also one whose lair is shut (the lair is laid), and one come back
        // awakened is as it first was, and it sleeps on before whoever stands on its ground as the panel is pressed.
        public bool ReviveBoss(string id)
        {
            if (!SetBossBack(id)) return false;
            if (TestGround && _bosses.FirstOrDefault(b => b.Definition.Id == id) is Boss boss)
                foreach (var player in _players)
                    if (boss.Lead.Arena.Holds(player.Position, 0))
                        _stoodBefore[player.Id] = (boss.Lead.Id, Vec2.Distance(player.Position, Bed(boss.Lead)));
            return true;
        }

        bool SetBossBack(string id)
        {
            if (TestGround && BossHome(id) == null) LayLairForTest(id);
            var boss = _bosses.FirstOrDefault(b => b.Definition.Id == id);
            if (boss != null)
            {
                if (boss.IsDead) return true;
                ResetBoss(boss);
                if (!TestGround) return true;
                boss.Lead.Dismissed = false;
                ForgetDawn(boss.Lead.Definition);
                if (boss.Awakening == 0) return true;
                EndDuel(boss.Lead);
                id = boss.Lead.Definition.Id;
                LeaveForCallSpot(boss.Lead);
            }
            for (int i = 0; i < _callSpots.Count; i++)
            {
                var respawn = _callSpots[i];
                if (respawn.Definition.Id != id && !(TestGround && respawn.Definition.Twin?.Id == id)) continue;
                _callSpots.RemoveAt(i);
                SettleLair(DungeonAt(respawn.Home));
                PlaceBoss(respawn.Definition, respawn.Arena);
                return true;
            }
            return false;
        }

        // The boss's lair laid (or the one standing kept), as if someone had been let in by its door. Every slot taken:
        // the dungeons nobody is in go first.
        void LayLairForTest(string id)
        {
            var gate = LairGateOf(id);
            if (gate == null) return;
            if (DungeonOf(gate) == null && Array.IndexOf(_dungeons, null) < 0)
                foreach (var left in _dungeons.Where(d => !_players.Any(p => DungeonAt(p.Position) == d)).ToList()) CloseDungeon(left);
            if (!(OpenDungeon(gate) is DungeonInstance lair) || lair.Arena == null || BossHome(id) != null) return;
            // One of the dawn just felled comes back by itself after a while (World.BossEcho.cs): here at once.
            _dawnBack.RemoveAll(d => d.Item1 == gate.Lair);
            ForgetDawn(gate.Lair);
            PlaceBoss(gate.Lair, lair.Arena);
        }

        // One of the dawn felled this dawn does not wake again until the next: here it may be fought again at once.
        void ForgetDawn(BossDefinition boss)
        {
            if (ComesAtDawn(boss) && DungeonRecordOf(FelledKey + boss.Id) is DungeonRecord record) record.LastClearDay = -1;
        }

        // [이동]: the boss asleep and whole (ReviveBoss) and the player before it, where it sleeps on. Null when it has no
        // arena in this world, or outside the test ground.
        public Boss GoToBossForTest(Player player, string id)
        {
            if (!TestGround || player == null) return null;
            // First off whatever holds them where they are: a fight they leave must not end after the boss is set back.
            LetGoForTest(player);
            if (!ReviveBoss(id)) return null;
            var boss = _bosses.FirstOrDefault(b => b.Definition.Id == id);
            if (boss == null || !(BeforeBoss(boss.Lead) is Vec2 spot)) return null;
            StandForTest(player, spot);
            _stoodBefore[player.Id] = (boss.Lead.Id, Vec2.Distance(spot, Bed(boss.Lead)));
            return boss;
        }

        // Who the panel stood before a sleeping boss (or laid one to sleep before), and how far off. One that wakes as its ground is stepped on (a
        // statue, a roamer) sleeps on until they come nearer or have gone off its ground: else it could only be come to
        // from outside a phone's screen.
        readonly Dictionary<int, (int Boss, float Away)> _stoodBefore = new Dictionary<int, (int, float)>();

        // Where it sleeps: a pair's middle, which is not its ground's.
        static Vec2 Bed(Boss boss) => boss.Twin == null ? boss.Start : (boss.Start + boss.Twin.Start) * 0.5f;

        bool StoodStill(Player player, Boss boss)
        {
            if (!TestGround || !_stoodBefore.TryGetValue(player.Id, out var stood) || stood.Boss != boss.Id) return false;
            if (boss.Arena.Holds(player.Position, 0) && Vec2.Distance(player.Position, Bed(boss)) > stood.Away - 0.5f) return true;
            _stoodBefore.Remove(player.Id);
            return false;
        }

        // Puts the player there at once, on their feet: one fallen gets up whole, and whatever they were in the middle of
        // (going in or out of a dungeon, a ride, a boss's belly, fishing, sleep, the last boss's burn or poison) is over.
        public void StandForTest(Player player, Vec2 at)
        {
            if (!TestGround || player == null) return;
            LetGoForTest(player);
            _stoodBefore.Remove(player.Id);
            player.Position = at;
            player.Corrections++;
            if (!(DungeonAt(at) is DungeonInstance dungeon)) return;
            dungeon.EmptyTicks = 0;
            if (dungeon.Started >= 0) return;
            dungeon.Started = Tick;
            DungeonVersion++;
        }

        void LetGoForTest(Player player)
        {
            if (player.IsDead)
            {
                FallFromFights(player);
                player.RespawnTicks = 0;
                player.Health = player.Stats.MaxHealth;
                player.Mana = player.Stats.MaxMana;
            }
            if (player.SwallowedBy != 0) SpitOut(FindBoss(player.SwallowedBy), player);
            if (player.Riding)
            {
                player.RideLine = -1;
                PoiVersion++;
            }
            BreakDungeonCharge(player);
            BreakRecall(player);
            EndFishing(player, FishingReeled);
            player.Sleeping = false;
            player.Afflictions.Clear();
        }

        // How far before a sleeping boss one is stood, past its body: near enough to have it on a phone's screen.
        const float BeforeReach = 5;

        // Dry floor before the boss on the side of the way in (below it), off its gimmick's things.
        Vec2? BeforeBoss(Boss boss)
        {
            float away = Math.Max(4, Math.Min(boss.ArenaRadius - 2, boss.Definition.Radius + BeforeReach));
            var bed = Bed(boss);
            int x = TileMap.Cell(bed.X), y = TileMap.Cell(bed.Y - away);
            var lair = LairOf(boss);
            bool Fits(Vec2 at) =>
                Map[TileMap.Cell(at.X), TileMap.Cell(at.Y)] != TileType.Water && Map[TileMap.Cell(at.X), TileMap.Cell(at.Y)] != TileType.Lava
                && !Collision.Overlaps(Map, at, PlayerRadius) && (lair == null || DungeonAt(at) == lair) && boss.Arena.Holds(at, 0)
                && Vec2.Distance(at, bed) > boss.Definition.Radius + 2
                && !_props.Any(p => p.Owner == boss.Id && Vec2.Distance(p.Position, at) < p.Radius + 1);
            for (int ring = 0; ring < 40; ring++)
                for (int dx = -ring; dx <= ring; dx++)
                    for (int dy = -ring; dy <= ring; dy++)
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) == ring && Map.InBounds(x + dx, y + dy) && Fits(TileMap.Center(x + dx, y + dy)))
                            return TileMap.Center(x + dx, y + dy);
            return null;
        }

        // Puts the item on the player, as given (whatever its level); what was worn there goes.
        public void WearForTest(Player player, Item item)
        {
            if (player == null || item == null) return;
            Register(item);
            player.Equip(item);
        }

        // A weapon into the spare slot (Docs/Weapons.md, 무기 두 벌), the one there before let go.
        public void WearSpareForTest(Player player, Item item)
        {
            if (player == null || item == null || item.Base.Slot != ItemSlot.Weapon) return;
            Register(item);
            player.EquipSpare(item);
        }

        // The element put on the weapon in hand (None takes it off), nothing paid; the weapon, or null when it takes none.
        public Item EnchantForTest(Player player, SkillTag element)
        {
            var held = player?.Equipment[ItemSlot.Weapon];
            if (!Enchantable(held) || element != SkillTag.None && (element & ElementTags) != element) return null;
            held.Enchant = element;
            player.RefreshStats();
            player.InventoryVersion++;
            return held;
        }

        // Whole again, mana full, a burn or poison washed off, potions back up to the count.
        public void RefillForTest(Player player, ConsumableDefinition potion, int potions)
        {
            if (player == null || player.IsDead) return;
            player.Afflictions.Clear();
            player.Health = player.Stats.MaxHealth;
            player.Mana = player.Stats.MaxMana;
            player.ConsumableCooldown = 0;
            if (potion != null)
            {
                int have = player.Inventory.CountOf(potion);
                if (have < potions) player.Inventory.AddConsumable(potion, potions - have);
                player.InventoryVersion++;
            }
        }
    }
}
