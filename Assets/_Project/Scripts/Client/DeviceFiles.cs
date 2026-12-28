using System.IO;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // The files this device keeps: saves (SaveStore) and small choices (Prefs), under Application.persistentDataPath
    // on every platform. In a browser that folder lives in IndexedDB; the page's loader has Unity carry each change
    // there (autoSyncPersistentDataPath in Assets/WebGLTemplates/Fit/index.html).
    // Not PlayerPrefs: a web build keeps every PlayerPrefs key in one file, written whole by whatever sets any key
    // (Unity itself sets some as it starts). After the 2026-11-02 deploy that file held only Unity's own keys and the
    // saves in it were gone. As files of their own, saves are written only by the game and only when they change
    // (Docs/Saving.md).
    static class DeviceFiles
    {
        // Another folder in its place, or null: the run test (SmokeTest.cs) plays on a computer whose own saves and
        // settings must not be touched, so it neither reads nor writes there, nor in the old PlayerPrefs (OwnPlace).
        internal static string Folder { get; set; }
        internal static bool OwnPlace => Folder == null;

        public static string PathOf(string name) => Path.Combine(Folder ?? Application.persistentDataPath, name);

        // Whole or as it was, whenever the game dies in the middle, and read back so (SafeFiles).
        public static void Write(string path, byte[] data) => SafeFiles.Write(path, data);

        public static bool Exists(string path) => SafeFiles.Exists(path);

        public static byte[] Read(string path) => SafeFiles.Read(path);

        public static void Delete(string path) => SafeFiles.Delete(path);
    }
}
