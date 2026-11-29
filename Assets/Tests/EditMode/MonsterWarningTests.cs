using System;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // Ordinary monsters show the reach of only their very big attacks (2026-11-29, Docs/MonsterWarnings.md): the rest are
    // read from the monster's wind-up. The sheet's warn says which, by the rule written there; one a boss called keeps
    // its marks as before, and the host's game is the same either way.
    public class MonsterWarningTests
    {
        static MonsterDefinition Kind(string id) => Monsters.Shipped.Find(id);
        static MonsterAttack Attack(string kind, string id) => Kind(kind).Attacks.Single(a => a.Id == id);

        // The rule of Docs/MonsterWarnings.md: a leap or a dig onto the player with a real circle, a ring or a slam two
        // tiles across, a line seven long, a blast that does half again a blow, and a trap (the mark is the trap).
        static bool Big(MonsterAttack a) => a.Shape switch
        {
            MonsterAttackShape.Leap or MonsterAttackShape.Burrow or MonsterAttackShape.Ambush => a.Radius >= 0.9f,
            MonsterAttackShape.Slam or MonsterAttackShape.Nova or MonsterAttackShape.Pull => a.Radius >= 2,
            MonsterAttackShape.Beam or MonsterAttackShape.Charge or MonsterAttackShape.Push => a.Length >= 7,
            MonsterAttackShape.Explode => a.Damage >= 150,
            MonsterAttackShape.Mine => true,
            _ => false,
        };

        [Test]
        public void OnlyTheVeryBigAttacksShowTheirReach()
        {
            foreach (var kind in Monsters.Shipped.Monsters)
                foreach (var attack in kind.Attacks)
                    Assert.AreEqual(Big(attack), attack.Warning != AttackWarning.Hidden, $"{kind.Id}.{attack.Id}: {attack.Warning}");
            // The owner's example: a slime's leap from afar onto the player is marked, its bite is not.
            Assert.AreEqual(AttackWarning.Marked, Attack("slime", "pounce").Warning);
            Assert.AreEqual(AttackWarning.Hidden, Attack("slime", "bite").Warning);
            Assert.AreEqual(AttackWarning.Hidden, Attack("spore_shooter", "spore_sac").Warning);
            Assert.AreEqual(AttackWarning.Hidden, Attack("cave_beetle", "ram").Warning);
            Assert.AreEqual(AttackWarning.Strong, Attack("frost_mammoth", "trample").Warning, "strong stays strong");
            Assert.Less(Monsters.Shipped.Monsters.Sum(k => k.Attacks.Count(a => a.Warning != AttackWarning.Hidden)),
                Monsters.Shipped.Monsters.Sum(k => k.Attacks.Count) / 2, "most are read from the body");
        }

        [Test]
        public void TheWarnCellIsBlankMarkOrStrong()
        {
            Assert.AreEqual(AttackWarning.Hidden, MonsterAttackSheet.WarningOf(""));
            Assert.AreEqual(AttackWarning.Marked, MonsterAttackSheet.WarningOf("mark"));
            Assert.AreEqual(AttackWarning.Strong, MonsterAttackSheet.WarningOf("strong"));
            Assert.Throws<FormatException>(() => MonsterAttackSheet.WarningOf("none"));
        }

        [Test]
        public void OneABossCalledAndALeadersBigAttackAreStillMarked()
        {
            var sac = Attack("spore_shooter", "spore_sac");
            Assert.AreEqual(AttackWarning.Hidden, World.WarningOf(EliteRank.None, Kind("spore_shooter"), sac));
            Assert.AreEqual(AttackWarning.Marked, World.WarningOf(EliteRank.None, Kind("spore_shooter"), sac, fromBoss: true));
            Assert.AreEqual(AttackWarning.Strong, World.WarningOf(EliteRank.Leader, Kind("slime"), Attack("slime", "pounce"), fromBoss: true));
        }

        [Test]
        public void TheWireSaysWhichABossCalledAndTheHazardIsWarnedSo()
        {
            var host = new WorldHost(7, Monsters.Shipped, Gear.Data, null, new WorldConfig { EnemyTarget = 0 }, null, Classes.Shipped, Tiles.Shipped);
            var client = new WorldClient("k", "앨리스", Monsters.Shipped, Bosses.Shipped, Gear.Data, Classes.Shipped, null, Tiles.Shipped);
            host.Receive(1, client.JoinMessage());
            foreach (var message in host.TakeOutgoing()) client.Receive(message.Data);
            var world = host.World;
            var player = world.FindPlayer(client.PlayerId);
            var plain = world.SpawnEnemy(Kind("spore_shooter"), OpenNear(world, player.Position, 5, 6));
            var called = world.SpawnEnemy(Kind("spore_shooter"), OpenNear(world, player.Position, 6.5f, 7));
            called.FromBoss = true;
            world.MonstersHold = true;
            Assert.IsTrue(world.ForceAttack(plain, "spore_sac"));
            Assert.IsTrue(world.ForceAttack(called, "spore_sac"));
            SnapshotMessage last = null;
            for (int i = 0; i < 4; i++)
            {
                host.Tick();
                foreach (var message in host.TakeOutgoing())
                {
                    client.Receive(message.Data);
                    if (Protocol.TypeOf(message.Data) == MessageType.Snapshot) last = SnapshotMessage.Decode(message.Data);
                }
                client.AdvanceRenderClock(World.TickSeconds);
            }
            Assert.IsNotNull(last);
            Assert.AreEqual(AttackWarning.Hidden, last.Hazards.Single(h => h.Harmful && world.Hazards.Any(w => w.Id == h.Id && w.Source == plain.Id)).Warning);
            Assert.AreEqual(AttackWarning.Marked, last.Hazards.Single(h => h.Harmful && world.Hazards.Any(w => w.Id == h.Id && w.Source == called.Id)).Warning);
            Assert.IsTrue(client.Others().Single(v => v.Id == called.Id).FromBoss);
            Assert.IsFalse(client.Others().Single(v => v.Id == plain.Id).FromBoss);
            Assert.AreEqual(EliteRank.None, client.Others().Single(v => v.Id == called.Id).Elite, "not taken for an elite");
        }

        static Vec2 OpenNear(World world, Vec2 from, float least, float most)
        {
            for (float reach = least; reach <= most; reach += 0.5f)
            {
                for (int k = 0; k < 64; k++)
                {
                    var at = from + Vec2.FromAngle(2 * MathF.PI * k / 64) * reach;
                    if (!Collision.Overlaps(world.Map, at, 0.5f) && !Collision.Overlaps(world.Map, at, 0.5f, monster: true) && !world.InSafePlace(at)) return at;
                }
            }
            throw new InvalidOperationException("no open floor there");
        }
    }
}
