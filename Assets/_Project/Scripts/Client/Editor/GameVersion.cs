using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Game.Client.Editor
{
    // The game's version, kept in the file VERSION at the repository's root ("0.190.0"; Docs/Updates.md) and put into
    // the player settings by the project setup and every build, so the web page, the Windows build, the APK and the
    // title screen (Application.version) all say the same and nobody edits ProjectSettings by hand.
    public static class GameVersion
    {
        const string FileName = "VERSION";
        static readonly DateTime CodeStart = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        public static string Read()
        {
            string path = Path.Combine(Path.GetDirectoryName(Application.dataPath), FileName);
            string version = File.ReadAllText(path).Trim();
            if (!Regex.IsMatch(version, @"^\d+\.\d+\.\d+$")) throw new InvalidOperationException($"{FileName} must be three numbers such as 0.190.0, not \"{version}\".");
            return version;
        }

        public static void Apply()
        {
            string version = Read();
            if (PlayerSettings.bundleVersion != version) PlayerSettings.bundleVersion = version;
        }

        // Android installs an APK over another only when this number is not lower, and Google Play wants it higher each
        // time: the minutes since 2026 began, so a later build is higher wherever it was made, with nothing to count.
        // (Play's limit is 2,100,000,000, about four thousand years of them.)
        public static int AndroidCode(DateTime utcNow) => Math.Max(1, (int)(utcNow - CodeStart).TotalMinutes);
    }
}
