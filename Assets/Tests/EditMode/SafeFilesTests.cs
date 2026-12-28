using System;
using System.IO;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // Saves that survive the game dying in the middle of a write, and two games on one computer (2026-12-28, Docs/Saving.md).
    public class SafeFilesTests
    {
        string _folder;

        [SetUp]
        public void MakeFolder()
        {
            _folder = Path.Combine(Path.GetTempPath(), "pray-to-files-" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void RemoveFolder()
        {
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        string Save => Path.Combine(_folder, "characters", "a.sav");
        static readonly byte[] Old = { 1 }, New = { 2, 2 };

        void OnlyTheFile(byte[] holds)
        {
            CollectionAssert.AreEqual(holds, SafeFiles.Read(Save));
            Assert.AreEqual(1, Directory.GetFiles(Path.GetDirectoryName(Save)).Length, "nothing is left beside it");
        }

        [Test]
        public void AFileIsWrittenFirstAndAgain()
        {
            Assert.IsNull(SafeFiles.Read(Save), "none yet, nor its folder");
            Assert.IsFalse(SafeFiles.Exists(Save));
            SafeFiles.Write(Save, Old);
            OnlyTheFile(Old);
            SafeFiles.Write(Save, New);
            OnlyTheFile(New);
        }

        [Test]
        public void WhereAFileCannotBeReplacedItIsStillWritten()
        {
            SafeFiles.Write(Save, Old);
            SafeFiles.Write(Save, New, (from, to, backup) => throw new PlatformNotSupportedException());
            OnlyTheFile(New);
        }

        // At every moment of a write one whole save is there: the old before the step, the new after it.
        [Test]
        public void TheOldOneIsThereUntilTheNewTakesItsPlace()
        {
            SafeFiles.Write(Save, Old);
            SafeFiles.Write(Save, New, (from, to, backup) =>
            {
                CollectionAssert.AreEqual(Old, File.ReadAllBytes(to));
                CollectionAssert.AreEqual(New, File.ReadAllBytes(from));
                File.Replace(from, to, backup);
            });
            OnlyTheFile(New);
        }

        [Test]
        public void ANewOneLeftAloneTakesTheOldOnesPlace()
        {
            // Cut short after the old one went and before the new one was named.
            SafeFiles.Write(Save, Old);
            File.WriteAllBytes(Save + SafeFiles.Fresh, New);
            File.Delete(Save);
            Assert.IsTrue(SafeFiles.Exists(Save));
            OnlyTheFile(New);
            // Cut short before the old one went: that one is whole, and is kept.
            File.WriteAllBytes(Save + SafeFiles.Fresh, Old);
            OnlyTheFile(New);
        }

        [Test]
        public void HalfAWriteIsNeverRead()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Save));
            File.WriteAllBytes(Save + ".part", New);
            Assert.IsFalse(SafeFiles.Exists(Save));
            SafeFiles.Write(Save, Old);
            OnlyTheFile(Old);
        }

        [Test]
        public void ADeletedSaveDoesNotComeBack()
        {
            SafeFiles.Write(Save, Old);
            File.WriteAllBytes(Save + SafeFiles.Fresh, New);
            File.WriteAllBytes(Save + ".part", New);
            SafeFiles.Delete(Save);
            Assert.IsFalse(SafeFiles.Exists(Save));
            Assert.AreEqual(0, Directory.GetFiles(Path.GetDirectoryName(Save)).Length);
        }

        [Test]
        public void ASaveIsPlayedByOneGameAtATime()
        {
            string PathOf(string key) => Path.Combine(_folder, key.Replace('/', '_'));
            using var first = new SaveLocks(PathOf);
            using var second = new SaveLocks(PathOf);
            string hero = SaveKeys.Character("해린"), other = SaveKeys.Character("도윤");
            Assert.IsTrue(first.Take(hero));
            Assert.IsTrue(first.Take(hero), "again by the same game");
            Assert.IsFalse(first.HeldElsewhere(hero), "its own is not another's");
            Assert.IsTrue(second.HeldElsewhere(hero));
            Assert.IsFalse(second.Take(hero));
            Assert.IsFalse(second.Take(SaveKeys.Map(5, "해린")), "nor the hero's maps");
            Assert.IsFalse(second.Any);
            // Different saves side by side.
            Assert.IsTrue(second.Take(other));
            Assert.IsTrue(first.HeldElsewhere(other));
            // Free again once the first game is back at its title.
            first.Release();
            Assert.IsFalse(second.HeldElsewhere(hero));
            Assert.IsTrue(second.Take(hero));
            second.Release();
            Assert.AreEqual(0, Directory.GetFiles(_folder).Length, "no lock file is left");
        }
    }
}
