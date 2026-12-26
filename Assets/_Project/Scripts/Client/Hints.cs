using System.Collections.Generic;
using System.Linq;

namespace Game.Client
{
    // How-to text shown once (Docs/HintText.md 안 B, 2026-12-14): a window's how-to and a goal's hint are written out the
    // first time they come up, then fold to a [?] that shows them again. Which ones were seen stays on this device
    // (Prefs "hints.seen"), not in the save, like how far the guide has come. The menu's [안내 문구] picks 처음만 (the
    // default), 모두 (always written out, as before) or 끄기 (only the [?]); [안내 다시 보기] forgets what was seen.
    // Why something cannot be done, an empty list's one line and warnings are not how-to text and stay as they are.
    static class Hints
    {
        public enum Mode { Once, All, Off }

        const string ModeKey = "settings.hints";
        const string SeenKey = "hints.seen";
        static Mode? _mode;
        static HashSet<string> _seen;
        // Written out in this opening of a screen because it was new: kept open until the screen changes, so it does
        // not fold away the moment it is marked seen.
        static readonly HashSet<string> Showing = new HashSet<string>();
        // Opened or folded by hand with [?] in this opening.
        static readonly HashSet<string> Opened = new HashSet<string>();
        static readonly HashSet<string> Folded = new HashSet<string>();

        public static Mode Current
        {
            get => _mode ??= (Mode)UnityEngine.Mathf.Clamp(Prefs.Get(ModeKey, 0), 0, 2);
            set
            {
                _mode = value;
                Prefs.Set(ModeKey, (int)value);
            }
        }

        public static Mode Next(Mode mode) => mode switch { Mode.Once => Mode.All, Mode.All => Mode.Off, _ => Mode.Once };

        public static string Name(Mode mode) => mode switch
        {
            Mode.All => Strings.T("hints.all", "모두"),
            Mode.Off => Strings.T("hints.off", "끄기"),
            _ => Strings.T("hints.once", "처음만"),
        };

        static HashSet<string> Seen => _seen ??= new HashSet<string>(Prefs.Get(SeenKey, "").Split(',').Where(s => s.Length > 0));

        public static bool WasSeen(string id) => Seen.Contains(id);

        public static void MarkSeen(string id)
        {
            if (!Seen.Add(id)) return;
            Prefs.Set(SeenKey, string.Join(",", Seen.OrderBy(s => s, System.StringComparer.Ordinal)));
        }

        // Whether it comes up written out by itself now: always with 모두, never with 끄기, once with 처음만. Marks it seen.
        public static bool FirstTime(string id)
        {
            bool show = Current == Mode.All || Current == Mode.Once && !WasSeen(id);
            MarkSeen(id);
            return show;
        }

        // The how-to after an alert's fact ("열쇠를 얻었다" + ": 잠긴 방의 창살 앞에 서면 열린다"): there the first time only,
        // by the same setting. Call it only as the alert is shown, since it marks it seen. A warning to act on in a fight
        // and why something cannot be done are said whole every time, without this.
        public static string Tail(string id, string text) => FirstTime(id) ? text : "";

        // A window's how-to this frame: written out, or folded to [?].
        public static bool Open(string id)
        {
            if (Folded.Contains(id)) return false;
            if (Opened.Contains(id) || Showing.Contains(id)) return true;
            if (!FirstTime(id)) return false;
            Showing.Add(id);
            return true;
        }

        // What is written out on this screen now, for the playtests (Playtest texts "hints").
        public static IEnumerable<string> OpenNow => Showing.Union(Opened).Where(id => !Folded.Contains(id)).OrderBy(id => id, System.StringComparer.Ordinal);

        // [?] or [접기] beside it.
        public static void Toggle(string id)
        {
            if (Open(id))
            {
                Opened.Remove(id);
                Showing.Remove(id);
                Folded.Add(id);
            }
            else
            {
                Folded.Remove(id);
                Opened.Add(id);
            }
        }

        // The screen changed (ScreenStack.Version): what was new there has been seen, and [?] starts folded again.
        public static void EndShowing()
        {
            Showing.Clear();
            Opened.Clear();
            Folded.Clear();
        }

        // [안내 다시 보기]: every how-to comes up again once.
        public static void Forget()
        {
            Seen.Clear();
            Prefs.Delete(SeenKey);
            EndShowing();
        }
    }
}
