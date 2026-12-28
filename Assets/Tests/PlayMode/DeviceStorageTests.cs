using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Game.Client.Tests
{
    // Saves and settings are files under persistentDataPath (DeviceFiles), and what an older build left in
    // PlayerPrefs moves into them the first time it is asked for (Docs/Saving.md).
    public class DeviceStorageTests
    {
        const string Save = "world:저장 시험";
        const string Number = "test.prefs.number";
        const string Text = "test.prefs.text";

        [TearDown]
        public void CleanUp()
        {
            SaveStore.Delete(Save);
            Prefs.Delete(Number);
            Prefs.Delete(Text);
        }

        [Test]
        public void SavesAreFilesAndAnOldPlayerPrefsSaveMovesIntoOne()
        {
            SaveStore.Write(Save, new byte[] { 1, 2, 3 });
            Assert.IsTrue(File.Exists(SaveStore.PathOf(Save)));
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, SaveStore.Read(Save));
            SaveStore.Delete(Save);
            Assert.IsFalse(SaveStore.Exists(Save));

            PlayerPrefs.SetString(SaveStore.OldKey(Save), System.Convert.ToBase64String(new byte[] { 4, 5 }));
            Assert.IsTrue(SaveStore.Exists(Save), "the old save is found");
            Assert.IsFalse(PlayerPrefs.HasKey(SaveStore.OldKey(Save)), "and leaves PlayerPrefs");
            CollectionAssert.AreEqual(new byte[] { 4, 5 }, SaveStore.Read(Save));

            // Deleting also forgets a copy still in PlayerPrefs, so it cannot come back.
            PlayerPrefs.SetString(SaveStore.OldKey(Save), System.Convert.ToBase64String(new byte[] { 6 }));
            SaveStore.Delete(Save);
            Assert.IsFalse(SaveStore.Exists(Save));
        }

        [Test]
        public void SettingsAreAFileAndOldPlayerPrefsValuesMoveIntoIt()
        {
            PlayerPrefs.SetInt(Number, 3);
            Assert.AreEqual(3, Prefs.Get(Number, 0));
            Assert.IsFalse(PlayerPrefs.HasKey(Number));

            // Line breaks, tabs and backslashes survive the file.
            const string awkward = "a\tb\nc\\d\\n";
            Prefs.Set(Text, awkward);
            Prefs.Set(Number, 7);
            Prefs.Reload();
            Assert.AreEqual(awkward, Prefs.Get(Text, ""));
            Assert.AreEqual(7, Prefs.Get(Number, 0));

            Prefs.Delete(Text);
            Prefs.Reload();
            Assert.IsFalse(Prefs.Has(Text));
            Assert.AreEqual("none", Prefs.Get(Text, "none"));
        }

        // A write cut short between the old file going and the new one being named (2026-12-28, SafeFiles).
        [Test]
        public void ASaveCutShortIsFoundAndListedAgain()
        {
            SaveStore.Write(Save, new byte[] { 1 });
            string path = SaveStore.PathOf(Save);
            File.Move(path, path + Game.Core.SafeFiles.Fresh);
            CollectionAssert.Contains(SaveStore.List(), Save);
            CollectionAssert.AreEqual(new byte[] { 1 }, SaveStore.Read(Save));
            Assert.IsFalse(File.Exists(path + Game.Core.SafeFiles.Fresh));
        }

        // Another game on the computer has the save: it is said, and this one does not take it.
        [Test]
        public void ASaveAnotherGamePlaysIsNotTaken()
        {
            SaveStore.Write(Save, new byte[] { 1 });
            using (var other = new Game.Core.SaveLocks(SaveStore.PathOf))
            {
                Assert.IsTrue(other.Take(Save));
                Assert.IsNotNull(SaveStore.TakenElsewhere(new[] { Save }));
                Assert.IsFalse(SaveStore.Take(Save));
            }
            Assert.IsNull(SaveStore.TakenElsewhere(new[] { Save }));
            Assert.IsTrue(SaveStore.Take(Save));
            SaveStore.Release();
        }

        // Another game changed a setting since this one read them: setting one here keeps the other's.
        [Test]
        public void SettingOneThingKeepsWhatAnotherGameSet()
        {
            Prefs.Set(Number, 1);
            string path = DeviceFiles.PathOf("settings.txt");
            File.AppendAllText(path, Text + "\tother\n");
            File.SetLastWriteTimeUtc(path, System.DateTime.UtcNow.AddSeconds(5));
            Prefs.Set(Number, 2);
            Prefs.Reload();
            Assert.AreEqual(2, Prefs.Get(Number, 0));
            Assert.AreEqual("other", Prefs.Get(Text, ""));
        }

        // A phone's app gives out no files, so its reminder speaks of the cloud and never of the buttons it lacks.
        [Test]
        public void TheReminderSpeaksOfWhatTheDeviceHas()
        {
            foreach (bool first in new[] { true, false })
            {
                StringAssert.Contains("내보내기", SaveMenu.Reminder(true, first));
                StringAssert.DoesNotContain("내보내기", SaveMenu.Reminder(false, first));
                StringAssert.Contains("올리기", SaveMenu.Reminder(false, first));
            }
        }

        // On a computer set to German a half is "0,5": not in the game.
        [Test]
        public void NumbersAreWrittenTheSameInEveryLand()
        {
            var was = System.Threading.Thread.CurrentThread.CurrentCulture;
            try
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
                NumberStyle.Apply();
                Assert.AreEqual("0.5", 0.5f.ToString());
                Assert.AreEqual("1,234.5", $"{1234.5:#,0.0}");
                Assert.AreEqual(1.5f, float.Parse("1.5"));
            }
            finally
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = was;
                System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            }
        }
    }
}
