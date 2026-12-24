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

        // The names are painted from baked letters (Client/Art/FinisherLetters.cs, Resources/Letters): any name the sheet
        // gives a finisher must be spelled whole in each of the three hands' files, or its cut falls back to the plain card.
        [TestCase("Brush")]
        [TestCase("Heavy")]
        [TestCase("Serif")]
        public void EveryFinishersNameHasItsLettersBaked(string hand)
        {
            byte[] file = System.IO.File.ReadAllBytes(RepoFile.Find("Assets/_Project/Resources/Letters/" + hand + ".bytes"));
            Assert.AreEqual("FLT1", System.Text.Encoding.ASCII.GetString(file, 0, 4), hand);
            var letters = new System.Collections.Generic.HashSet<char>();
            int last = -1;
            for (int i = 0, count = file[4] | file[5] << 8; i < count; i++)
            {
                int at = 8 + i * 12, code = file[at] | file[at + 1] << 8;
                Assert.Greater(code, last, hand + ": in the order of their codes, as they are looked up");
                Assert.LessOrEqual(BitConverter.ToInt32(file, at + 8) + (file[at + 4] + 7) / 8 * file[at + 5], file.Length, hand + ": " + (char)code);
                letters.Add((char)(last = code));
            }
            foreach (var boss in Bosses.Shipped.Bosses)
                foreach (var attack in boss.Attacks.Where(a => a.Warning == AttackWarning.Strong))
                {
                    Assert.IsFalse(string.IsNullOrWhiteSpace(attack.Name), boss.Id + ":" + attack.Id);
                    string missing = string.Concat(attack.Name.Where(c => c != ' ' && !letters.Contains(c)));
                    Assert.IsEmpty(missing, $"{boss.Id}:{attack.Id} {attack.Name}, {hand}: a rarer syllable or a Chinese character");
                }
        }
    }
}
