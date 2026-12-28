using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Game.Client
{
    // The run test (Docs/Playtest.md, 실행 시험): a built game started by a computer plays itself, every skill, boss and
    // window once, and writes down every error it logs. It exists for what only a built game shows (a static
    // initializer run in another order froze the Windows build on 화염구, never the web one).
    //
    // It is off in the game people play: on a PC it starts only from the command line (-smoketest <folder>), on a phone
    // only in the test's own build (SMOKE_TEST), never on the web. On, it keeps its saves and settings in its own folder
    // (DeviceFiles.Folder), so those of the computer it runs on are neither read nor written.
    //
    // An error does not end it: it is noted with the step it came in, what was drawing is let go, and the next step
    // goes on. What each step does is in SmokeTest.Steps.cs; the report is read by DevTools/SmokeTest/summarize.py.
    sealed partial class SmokeTest : MonoBehaviour
    {
        const string Argument = "-smoketest", MinutesArgument = "-smoketest-minutes";
#if UNITY_ANDROID && SMOKE_TEST
        // An emulator that draws with the processor takes about an hour and a half for everything (Windows 25 minutes).
        const float AndroidMinutes = 110;
#endif
        const int PictureWidth = 960, StackLines = 30, StepsNamed = 40;

        // Read by JsonUtility, so fields, not properties.
        [Serializable]
        sealed class Report
        {
            public bool finished;
            public string version, platform, graphics, graphicsType, started;
            public float seconds;
            public int errorCount;
            public List<ErrorEntry> errors = new List<ErrorEntry>();
            public List<StepEntry> steps = new List<StepEntry>();
            public List<PictureEntry> pictures = new List<PictureEntry>();
        }

        [Serializable]
        sealed class ErrorEntry
        {
            public string message, stack, kind, firstStep;
            public int count;
            public List<string> steps = new List<string>();
        }

        // kind: what sort of step (skill, ultimate, fork, art, boss, attack, window, title, types).
        // outcome: ok, error, skipped. how: 클라이언트 or 호스트 for a skill, or why it was skipped.
        [Serializable]
        sealed class StepEntry
        {
            public string kind, name, outcome, how;
            public int errors, effects;
            public float seconds;
        }

        [Serializable]
        sealed class PictureEntry
        {
            public string file;
            public float light, spread;
        }

        readonly object _lock = new object();
        readonly Dictionary<string, ErrorEntry> _errors = new Dictionary<string, ErrorEntry>();
        readonly Report _report = new Report();
        string _folder;
        float _began, _deadline;
        int _errorCount;
        GameRoot _root;
        StepEntry _step = new StepEntry { kind = "start", name = "켜기" };
        float _stepBegan;
        int _stepErrors;

#if !UNITY_WEBGL && !UNITY_EDITOR && (!UNITY_ANDROID || SMOKE_TEST)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
#endif
        static void StartIfAsked()
        {
#if UNITY_ANDROID && SMOKE_TEST
            Begin(Path.Combine(Application.persistentDataPath, "smoketest"), AndroidMinutes);
#else
            var words = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(words, Argument);
            if (at < 0 || at + 1 >= words.Length) return;
            int minutesAt = Array.IndexOf(words, MinutesArgument);
            float minutes = minutesAt >= 0 && minutesAt + 1 < words.Length && float.TryParse(words[minutesAt + 1], out float m) ? m : 40;
            Begin(Path.GetFullPath(words[at + 1]), minutes);
#endif
        }

        static void Begin(string folder, float minutes)
        {
            Directory.CreateDirectory(folder);
            // Before anything of the game reads a setting (the scene is not loaded yet).
            DeviceFiles.Folder = Path.Combine(folder, "play");
            Prefs.Reload();
            var owner = new GameObject("SmokeTest");
            DontDestroyOnLoad(owner);
            var test = owner.AddComponent<SmokeTest>();
            test._folder = folder;
            test._began = Time.realtimeSinceStartup;
            test._deadline = test._began + minutes * 60;
            test._report.version = Application.version;
            test._report.platform = Application.platform.ToString();
            test._report.graphics = SystemInfo.graphicsDeviceName;
            test._report.graphicsType = SystemInfo.graphicsDeviceType.ToString();
            test._report.started = DateTime.UtcNow.ToString("u");
            Application.logMessageReceivedThreaded += test.Hear;
            test.Note($"켜짐: {test._report.graphics} ({test._report.graphicsType}), 버전 {test._report.version}");
            test.StartCoroutine(test.Drive(test.Everything()));
        }

        // Every error the game logs, those nobody catches among them: the same ones (by message and where) are counted
        // together, with the steps they came in. Called from any thread.
        void Hear(string message, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            lock (_lock)
            {
                _errorCount++;
                string first = FirstLines(message, 1);
                string key = Digitless(first + "\n" + FirstLines(stack, 3));
                if (!_errors.TryGetValue(key, out var entry))
                {
                    _errors[key] = entry = new ErrorEntry { message = first, stack = FirstLines(stack, StackLines), kind = type.ToString(), firstStep = NameOf(_step) };
                    _report.errors.Add(entry);
                }
                entry.count++;
                string step = NameOf(_step);
                if (entry.steps.Count < StepsNamed && !entry.steps.Contains(step)) entry.steps.Add(step);
            }
        }

        static string NameOf(StepEntry step) => $"{step.kind} {step.name}";

        static string FirstLines(string text, int lines) =>
            string.Join("\n", (text ?? "").Split('\n').Select(l => l.TrimEnd()).Where(l => l.Length > 0).Take(lines));

        static string Digitless(string text)
        {
            var kept = new StringBuilder();
            foreach (char c in text) if (!char.IsDigit(c)) kept.Append(c);
            return kept.ToString();
        }

        int ErrorCount
        {
            get { lock (_lock) return _errorCount; }
        }

        bool Over(float share = 1) => Time.realtimeSinceStartup > _began + (_deadline - _began) * share;

        // Runs what a step yields itself rather than handing it to Unity: one that throws is logged and left, and what
        // called it goes on, where Unity would drop the whole coroutine.
        IEnumerator Drive(IEnumerator top)
        {
            var running = new Stack<IEnumerator>();
            running.Push(top);
            while (running.Count > 0)
            {
                object next;
                try
                {
                    if (!running.Peek().MoveNext())
                    {
                        running.Pop();
                        continue;
                    }
                    next = running.Peek().Current;
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    running.Pop();
                    continue;
                }
                if (next is IEnumerator inner) running.Push(inner);
                else yield return next;
            }
            Finish();
        }

        void Finish()
        {
            _report.finished = true;
            Write();
            Note($"끝: 단계 {_report.steps.Count}, 오류 {ErrorCount}");
            Application.logMessageReceivedThreaded -= Hear;
            Application.Quit(ErrorCount > 0 ? 1 : 0);
        }

        // One line a step, as it starts: what was going on when a game stopped dead is the last line.
        void Note(string line)
        {
            string text = $"{Time.realtimeSinceStartup - _began,7:0.0} {line}";
            Debug.Log("[smoketest] " + text);
            File.AppendAllText(Path.Combine(_folder, "progress.txt"), text + "\n");
        }

        void Write()
        {
            string json;
            lock (_lock)
            {
                _report.seconds = Time.realtimeSinceStartup - _began;
                _report.errorCount = _errorCount;
                json = JsonUtility.ToJson(_report, true);
            }
            File.WriteAllText(Path.Combine(_folder, "result.json"), json);
        }

        void StartStep(string kind, string name)
        {
            lock (_lock)
            {
                _step = new StepEntry { kind = kind, name = name, outcome = "ok", how = "" };
                _stepErrors = _errorCount;
            }
            _stepBegan = Time.realtimeSinceStartup;
            Note(NameOf(_step));
        }

        // Errors that did not stop when a step ended run on into the next.
        bool _unsettled;

        // The step's end. After an error, what draws is let go and the errors are waited out, so the next step's are its own.
        // Errors that already outlived one such wait get only a short one: a build that fails every frame would
        // otherwise use up the test's time before the bosses.
        IEnumerator EndStep()
        {
            if (_root != null && _root.View != null) _step.effects = Mathf.Max(_step.effects, _root.SkillFxAlive);
            if (ErrorCount > _stepErrors)
            {
                _step.outcome = "error";
                int quiet = 0, seen = ErrorCount;
                float until = Time.realtimeSinceStartup + (_unsettled ? 0.3f : 3);
                while (quiet < 3 && Time.realtimeSinceStartup < until)
                {
                    if (_root != null && _root.View != null) _root.View.DropSkillFx();
                    yield return null;
                    quiet = ErrorCount == seen ? quiet + 1 : 0;
                    seen = ErrorCount;
                }
                _unsettled = quiet < 3;
                if (_unsettled) _step.how += " (오류가 멎지 않음)";
            }
            else _unsettled = false;
            _step.errors = ErrorCount - _stepErrors;
            _step.seconds = Time.realtimeSinceStartup - _stepBegan;
            _report.steps.Add(_step);
            if (_report.steps.Count % 10 == 0) Write();
        }

        void Skip(string kind, string name, string why) =>
            _report.steps.Add(new StepEntry { kind = kind, name = name, outcome = "skipped", how = why });

        // Game seconds, however slow the computer draws: the clock runs faster than life where it draws fast enough
        // that a frame still holds about a tenth of a second (a frame never runs more than five ticks).
        IEnumerator Wait(float seconds, float fastest = 1.5f)
        {
            for (float waited = 0; waited < seconds; waited += Time.deltaTime)
            {
                Time.timeScale = Mathf.Clamp(0.08f / Mathf.Max(0.001f, Time.unscaledDeltaTime), 1, fastest);
                if (_root != null) _step.effects = Mathf.Max(_step.effects, _root.SkillFxAlive);
                yield return null;
            }
            Time.timeScale = 1;
        }

        IEnumerator Until(Func<bool> done, float most, float fastest = 1.5f)
        {
            for (float waited = 0; waited < most && !done(); waited += Mathf.Max(0.01f, Time.deltaTime)) yield return Wait(0.01f, fastest);
        }

        // The screen as it is, kept small, and how light and how varied it is: one of a single colour means nothing drew.
        IEnumerator Picture(string name)
        {
            yield return new WaitForEndOfFrame();
            Texture2D shot = null, small = null;
            RenderTexture target = null;
            try
            {
                shot = ScreenCapture.CaptureScreenshotAsTexture();
                float scale = Mathf.Min(1, (float)PictureWidth / Mathf.Max(shot.width, shot.height));
                int width = Mathf.Max(1, Mathf.RoundToInt(shot.width * scale)), height = Mathf.Max(1, Mathf.RoundToInt(shot.height * scale));
                target = RenderTexture.GetTemporary(width, height, 0);
                Graphics.Blit(shot, target);
                var previous = RenderTexture.active;
                RenderTexture.active = target;
                small = new Texture2D(width, height, TextureFormat.RGB24, false);
                small.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                small.Apply();
                RenderTexture.active = previous;
                float sum = 0, squares = 0;
                var pixels = small.GetPixels32();
                foreach (var p in pixels)
                {
                    float light = (p.r + p.g + p.b) / 765f;
                    sum += light;
                    squares += light * light;
                }
                float mean = sum / pixels.Length;
                string file = $"{_report.pictures.Count:000}-{name}.jpg";
                Directory.CreateDirectory(Path.Combine(_folder, "pictures"));
                File.WriteAllBytes(Path.Combine(_folder, "pictures", file), small.EncodeToJPG(75));
                _report.pictures.Add(new PictureEntry { file = file, light = mean, spread = Mathf.Sqrt(Mathf.Max(0, squares / pixels.Length - mean * mean)) });
            }
            finally
            {
                if (target != null) RenderTexture.ReleaseTemporary(target);
                if (shot != null) Destroy(shot);
                if (small != null) Destroy(small);
            }
        }
    }
}
