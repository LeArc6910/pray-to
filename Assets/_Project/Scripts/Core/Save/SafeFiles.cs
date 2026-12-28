using System;
using System.IO;

namespace Game.Core
{
    // A file that is whole or not there, whenever the game dies while writing it (Docs/Saving.md 쓰는 순서). The bytes go
    // into "<path>.part" first and take the file's place in one step. Where a file cannot be replaced in one step (some
    // platforms), the whole new file is named "<path>.new" before the old one goes, so one of the two is always there,
    // and Recover puts a ".new" left alone in its place. Only a whole file is ever called ".new" (2026-12-28).
    public static class SafeFiles
    {
        const string Part = ".part";
        public const string Fresh = ".new";

        public static void Write(string path, byte[] data) => Write(path, data, File.Replace);

        // The step that puts one file in another's place is given so that tests can have it fail.
        internal static void Write(string path, byte[] data, Action<string, string, string> replace)
        {
            string part = path + Part, fresh = path + Fresh;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            Recover(path);
            File.WriteAllBytes(part, data);
            if (!File.Exists(path))
            {
                File.Move(part, path);
                return;
            }
            try
            {
                replace(part, path, null);
            }
            catch (Exception) when (File.Exists(part))
            {
                // Not to be had here: the old way, through a whole ".new".
                if (File.Exists(fresh)) File.Delete(fresh);
                File.Move(part, fresh);
                if (File.Exists(path)) File.Delete(path);
                File.Move(fresh, path);
            }
        }

        // Before a file is looked for: what a write cut short between taking the old one away and putting the new one
        // there left behind goes in its place.
        public static void Recover(string path)
        {
            string fresh = path + Fresh;
            if (!File.Exists(fresh)) return;
            if (File.Exists(path)) File.Delete(fresh);
            else File.Move(fresh, path);
        }

        public static bool Exists(string path)
        {
            Recover(path);
            return File.Exists(path);
        }

        // Null when there is no such file.
        public static byte[] Read(string path) => Exists(path) ? File.ReadAllBytes(path) : null;

        // With whatever a write left of it, or it would come back.
        public static void Delete(string path)
        {
            foreach (string file in new[] { path + Fresh, path + Part, path })
                if (File.Exists(file)) File.Delete(file);
        }
    }
}
