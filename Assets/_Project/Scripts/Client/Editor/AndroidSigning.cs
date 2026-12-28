using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Game.Client.Editor
{
    // The key an APK is signed with (Docs/Updates.md, 서명 키). Android installs an update over the game, keeping its
    // saves, only when both were signed with the same key. The key is never in the repository: GitHub's build gives its
    // place and password in the environment (.github/scripts/build-native.sh), and a computer that made it with
    // DevTools/Local/android-key.ps1 (or .sh) has it in the folder pray-to-keys of the user's home.
    public static class AndroidSigning
    {
        const string PathVariable = "ANDROID_KEYSTORE_PATH";
        const string PasswordVariable = "ANDROID_KEYSTORE_PASSWORD";
        // As android-key.ps1 and .sh name them.
        const string Alias = "pray-to";
        const string KeyFile = "pray-to.keystore";
        const string SecretsFile = "github-secrets.env";

        static string KeyFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "pray-to-keys");

        // Signs the builds made until it is disposed with the key, if there is one, then puts the settings back as they
        // were, so neither its place nor its password stays in the project.
        public static IDisposable Use()
        {
            var restore = new Restore();
            var (path, password) = Find();
            if (path == null)
            {
                PlayerSettings.Android.useCustomKeystore = false;
                Debug.LogWarning("Native build: no signing key, so this APK has the editor's debug key. It is for trying out: an APK from elsewhere will not install over it (Docs/Updates.md).");
                return restore;
            }
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = path;
            PlayerSettings.Android.keystorePass = password;
            PlayerSettings.Android.keyaliasName = Alias;
            PlayerSettings.Android.keyaliasPass = password;
            Debug.Log("Native build: signing the APK with the key given (Docs/Updates.md).");
            return restore;
        }

        static (string Path, string Password) Find()
        {
            string path = Environment.GetEnvironmentVariable(PathVariable);
            string password = Environment.GetEnvironmentVariable(PasswordVariable);
            if (string.IsNullOrEmpty(path))
            {
                path = Path.Combine(KeyFolder, KeyFile);
                string secrets = Path.Combine(KeyFolder, SecretsFile);
                if (!File.Exists(path) || !File.Exists(secrets)) return (null, null);
                string start = PasswordVariable + "=";
                password = File.ReadAllLines(secrets).FirstOrDefault(line => line.StartsWith(start, StringComparison.Ordinal))?.Substring(start.Length).Trim();
            }
            // Falling back to the debug key here would hand out an APK that does not install over the last one.
            if (!File.Exists(path)) throw new FileNotFoundException("The signing key is not where " + PathVariable + " says.");
            if (string.IsNullOrEmpty(password)) throw new InvalidOperationException("There is a signing key but no password for it.");
            return (path, password);
        }

        sealed class Restore : IDisposable
        {
            readonly bool _custom = PlayerSettings.Android.useCustomKeystore;
            readonly string _keystore = PlayerSettings.Android.keystoreName;
            readonly string _alias = PlayerSettings.Android.keyaliasName;

            public void Dispose()
            {
                PlayerSettings.Android.useCustomKeystore = _custom;
                PlayerSettings.Android.keystoreName = _keystore;
                PlayerSettings.Android.keyaliasName = _alias;
                PlayerSettings.Android.keystorePass = "";
                PlayerSettings.Android.keyaliasPass = "";
            }
        }
    }
}
