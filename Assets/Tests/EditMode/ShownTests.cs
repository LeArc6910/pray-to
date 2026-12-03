using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The classes' marks (World.Shown.cs): display only, carried in the snapshot so the client draws what the host knows.
    public class ShownTests
    {
        [Test]
        public void TheSnapshotCarriesTheMarks()
        {
            var self = new SelfState(0, new Vec2(10, 10), 50, 100, 5);
            var message = new SnapshotMessage(1, self, new EntityState[0], new ProjectileState[0], new HazardState[0], new SimEvent[0])
            {
                Shown = new[]
                {
                    new ShownState(ShownKind.TimeSlowed, 0, 42, default, default, 0, 30, 30, 0),
                    new ShownState(ShownKind.TimeTrail, 7, 3, new Vec2(11, 12), new Vec2(15.5f, 12.25f), 0, 10, 12, 0),
                    new ShownState(ShownKind.SlowField, 0, 3, new Vec2(9, 8), default, 4.5f, 200, 200, 0),
                    new ShownState(ShownKind.WardSlots, 0, 5, default, default, 0, 1, 1, 3),
                    new ShownState(ShownKind.Corpse, 0, 0, new Vec2(12, 9), default, 0, 150, 150, 77),
                },
            };
            var back = SnapshotMessage.Decode(message.Encode()).Shown;
            Assert.AreEqual(5, back.Count);
            Assert.AreEqual(ShownKind.TimeSlowed, back[0].Kind);
            Assert.AreEqual(42, back[0].Subject);
            Assert.AreEqual(30, back[0].Left);
            Assert.AreEqual(7, back[1].Serial);
            Assert.AreEqual(0, Vec2.Distance(new Vec2(11, 12), back[1].At), 0.02f);
            Assert.AreEqual(0, Vec2.Distance(new Vec2(15.5f, 12.25f), back[1].To), 0.02f);
            Assert.AreEqual(12, back[1].Span);
            Assert.AreEqual(4.5f, back[2].Radius, 0.07f);
            Assert.AreEqual(200, back[2].Left);
            Assert.AreEqual(3, back[3].Value);
            Assert.AreEqual(77, back[4].Value);
            Assert.AreEqual(0, Vec2.Distance(new Vec2(12, 9), back[4].At), 0.02f);
        }

        [Test]
        public void ASnapshotWithoutMarksDecodesEmpty()
        {
            var self = new SelfState(0, new Vec2(1, 1), 50, 100, 5);
            var message = new SnapshotMessage(1, self, new EntityState[0], new ProjectileState[0], new HazardState[0], new SimEvent[0]);
            Assert.AreEqual(0, SnapshotMessage.Decode(message.Encode()).Shown.Count);
        }
    }
}
