using NUnit.Framework;

namespace Game.Core.Tests
{
    // The view on the player's own body (2026-12-28): it stops when a walk or a roll does, and a skill's jump of place is
    // shown as a short glide.
    public class SelfGlideTests
    {
        const float Frame = 1 / 60f;

        [Test]
        public void WalkingAndRollingAreDrawnWhereTheyAre()
        {
            foreach (float frame in new[] { 1 / 144f, Frame, 1 / 20f })
            {
                foreach (float pace in new[] { 5f, 14f, 22f })
                {
                    var glide = new SelfGlide();
                    var at = new Vec2(100, 100);
                    glide.Step(at, 0, frame);
                    for (float t = 0; t < 0.4f; t += frame)
                    {
                        at += new Vec2(pace * frame, 0);
                        glide.Step(at, 0, frame);
                        Assert.AreEqual(0f, glide.Offset.Length, $"{pace} tiles a second at {1 / frame:0} frames");
                    }
                    glide.Step(at, 0, frame);
                    Assert.AreEqual(0f, glide.Offset.Length, "and the view has stopped with it");
                }
            }
        }

        [Test]
        public void ASkillsJumpGlidesAndIsOverSoon()
        {
            var glide = new SelfGlide();
            var from = new Vec2(100, 100);
            var to = new Vec2(106, 100);
            glide.Step(from, 0, Frame);
            glide.Step(to, 1, Frame);
            float seen = to.X + glide.Offset.X;
            Assert.Greater(seen, from.X, "on its way at once");
            Assert.Less(seen, to.X, "but not there in one step");
            for (float t = Frame; t < SelfGlide.Seconds; t += Frame)
            {
                glide.Step(to, 1, Frame);
                float now = to.X + glide.Offset.X;
                Assert.GreaterOrEqual(now, seen, "never back");
                seen = now;
            }
            glide.Step(to, 1, Frame);
            Assert.AreEqual(0f, glide.Offset.Length, "there, and still");
        }

        [Test]
        public void AJumpOnAJumpGoesOnFromWhereItWasSeen()
        {
            var glide = new SelfGlide();
            glide.Step(new Vec2(0, 0), 0, Frame);
            glide.Step(new Vec2(4, 0), 1, Frame);
            float seen = 4 + glide.Offset.X;
            glide.Step(new Vec2(8, 0), 2, 0);
            Assert.AreEqual(seen, 8 + glide.Offset.X, 0.001f);
        }

        [Test]
        public void AWaystoneIsNotGlided()
        {
            var glide = new SelfGlide();
            glide.Step(new Vec2(0, 0), 0, Frame);
            glide.Step(new Vec2(SelfGlide.Farthest + 1, 0), 1, Frame);
            Assert.AreEqual(0f, glide.Offset.Length);
        }
    }
}
