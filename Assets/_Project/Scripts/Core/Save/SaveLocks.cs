using System;
using System.Collections.Generic;
using System.IO;

namespace Game.Core
{
    // Two games open on one computer must not write the same save (2026-12-28, Docs/Saving.md 두 개를 켰을 때): a game
    // holds "<save>.lock" open while it plays that character or world, and another is told instead of starting with it.
    // The system lets go of the file when the game ends in any way, so a crash leaves nothing locked. Different saves
    // may be played side by side.
    public sealed class SaveLocks : IDisposable
    {
        readonly Func<string, string> _pathOf;
        readonly Dictionary<string, FileStream> _held = new Dictionary<string, FileStream>();

        // pathOf is where a save's file is, by its key (SaveKeys).
        public SaveLocks(Func<string, string> pathOf) => _pathOf = pathOf;

        public bool Any => _held.Count > 0;

        // Holds the save for this game until Release; false when another game has it. A folder that cannot be written
        // stops nothing here (saving will say so itself).
        public bool Take(string key)
        {
            key = Owner(key);
            if (_held.ContainsKey(key)) return true;
            bool free = Open(key, out var file);
            if (file != null) _held[key] = file;
            return free;
        }

        // Whether another game is playing with this save (a character's maps go with it).
        public bool HeldElsewhere(string key)
        {
            key = Owner(key);
            if (_held.ContainsKey(key)) return false;
            bool free = Open(key, out var file);
            file?.Dispose();
            return !free;
        }

        public void Release()
        {
            foreach (var file in _held.Values) file.Dispose();
            _held.Clear();
        }

        public void Dispose() => Release();

        // A character's map is written by whoever plays the character.
        static string Owner(string key) =>
            SaveKeys.TryParse(key, out var kind, out string name) && kind == SaveKind.Map ? SaveKeys.Character(name) : key;

        bool Open(string key, out FileStream file)
        {
            file = null;
            string path = _pathOf(key) + ".lock";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                file = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
                return true;
            }
            catch (IOException)
            {
                // Open in another game: the file is there and will not be shared.
                return !File.Exists(path);
            }
            catch (UnauthorizedAccessException)
            {
                return true;
            }
        }
    }
}
