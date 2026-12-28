using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The game's version (the file VERSION, Docs/Updates.md) against the protocol's (Protocol.Version).
    public class VersionTests
    {
        static string Release() => File.ReadAllText(RepoFile.Find("VERSION")).Trim();

        [Test]
        public void TheReleaseIsThreeNumbers() => Assert.IsTrue(Regex.IsMatch(Release(), @"^\d+\.\d+\.\d+$"), Release());

        // Two games whose versions share the first two numbers play together, so the two are raised together; the last
        // number of VERSION is for a release that changes neither the rules, the sheets nor a message.
        [Test]
        public void TheReleaseSharesTheProtocolsFirstTwoNumbers()
        {
            string release = Release(), protocol = Protocol.Version;
            Assert.IsTrue(protocol.EndsWith(".0"), $"Protocol.Version {protocol}: raise the middle number, the last one is VERSION's alone.");
            string FirstTwo(string version) => version.Substring(0, version.LastIndexOf('.'));
            Assert.AreEqual(FirstTwo(protocol), FirstTwo(release),
                $"Protocol.Version is {protocol} but VERSION is {release}: raise both together (Docs/Updates.md).");
            Assert.GreaterOrEqual(Protocol.CompareVersions(release, protocol), 0, $"VERSION {release} is below Protocol.Version {protocol}.");
        }
    }
}
