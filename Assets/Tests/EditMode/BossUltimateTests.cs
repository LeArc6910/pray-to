using System;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // What a finisher with a place of its own tells the shared frame (World.Ultimate.cs, Docs/BossUltimate.md): every line
    // told must name a finisher and beats that are on the sheets, whichever boss it is.
    public class BossUltimateTests
    {
        [Test]
        public void EveryRuleNamesAFinisherAndBeatsOnTheSheet()
        {
            foreach (var pair in World.Ultimates.Rules)
            {
                string name = pair.Key.Boss + ":" + pair.Key.Attack;
                var attack = Bosses.Shipped.Find(pair.Key.Boss).Attacks.SingleOrDefault(a => a.Id == pair.Key.Attack);
                Assert.IsNotNull(attack, name);
                Assert.That(attack.Warning, Is.EqualTo(AttackWarning.Strong), name + ": a finisher");
                var beats = attack.Beats.Select(b => b.Id).ToArray();
                Assert.Contains(pair.Value.Last, beats, name + ": the beat it ends with");
                foreach (string anew in pair.Value.Anew) Assert.Contains(anew, beats, name + ": a blow of its own");
                Assert.GreaterOrEqual(pair.Value.DownSeconds, 0, name);
            }
        }

        // A finisher of the third phase drops the boss for longer than one of the second (Docs/BossUltimate.md).
        [Test]
        public void TheThirdPhaseFinisherDropsTheBossForLonger()
        {
            foreach (var boss in World.Ultimates.Rules.GroupBy(r => r.Key.Boss))
            {
                var downs = boss.Select(r => (Bosses.Shipped.Find(boss.Key).Attacks.Single(a => a.Id == r.Key.Attack).Phases.Min(), r.Value.DownSeconds)).OrderBy(d => d.Item1).ToArray();
                for (int i = 1; i < downs.Length; i++)
                    if (downs[i].Item1 > downs[i - 1].Item1) Assert.GreaterOrEqual(downs[i].DownSeconds, downs[i - 1].DownSeconds, boss.Key);
            }
        }
    }
}
