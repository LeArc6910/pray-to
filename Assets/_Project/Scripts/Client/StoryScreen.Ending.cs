using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // How it ends (EB7, Docs/Scenario.md 4.8 and 4.12): the scene of the answer given at the temple plays by itself over
    // the whole screen, its picture (EndingArt) behind the talk box, then the closing words in the middle and [계속], which
    // tells the host. Left half way it plays again from the start. By a rift altar the memory of it ([균열의 기억]) asks
    // again and plays the scene of whichever answer is picked.
    sealed partial class StoryScreen
    {
        // The ending on screen, whether it is only remembered (the story does not move), and whether its closing words are up.
        StoryStep _ending;
        bool _endingAgain;
        bool _closing;
        // The sheet's line each line of the talk is (StoryStep.SceneAt counts those).
        List<int> _endingLines;
        // The step whose end the host was told, until it moves on.
        int _endingTold = -1;
        // The picture up, the one before it, and when it changed or the closing words began.
        string _scene = "", _sceneBefore = "";
        float _sceneAt;
        float _closingAt;
        // The talk with the four answers by a rift altar.
        bool _memory;

        const float SceneFade = 0.8f;
        // Each closing line comes this long after the one before it, over this long.
        const float ClosingStep = 1.4f, ClosingFade = 0.9f;

        public bool EndingOpen => _ending != null;

        // What is on screen, for the playtests: "55:gate" while they talk, "55:closing" at the closing words, "" without one.
        public string EndingShown => _ending == null ? "" : $"{_ending.Index + 1}:{(_closing ? "closing" : _scene)}";

        // Which of the four is on screen (0 to 3), or -1: its music (GameRoot.UpdateMusic).
        public int EndingPlaying
        {
            get
            {
                if (_ending == null || !(_client.Story?.EndingAsk is StoryStep ask)) return -1;
                for (int i = 0; i < ask.Choices.Count; i++)
                    if (ask.Choices[i].Step == _ending.Index) return i;
                return -1;
            }
        }

        // Every frame: the story standing at an ending plays it, wherever the player is.
        public void UpdateEnding()
        {
            BeginEnding();
            TurnScene();
        }

        // The picture of the line up now, or the last one at the closing words. Each frame and before it is drawn, so what is
        // on screen is known where nothing is drawn (an editor in batch mode) and a line turned while drawing has its own.
        void TurnScene()
        {
            if (_ending == null) return;
            string scene = _ending.SceneAt(_closing || _lines == null ? _ending.Lines.Count - 1 : _endingLines[_line]);
            if (scene == _scene) return;
            _sceneBefore = _scene;
            _scene = scene;
            _sceneAt = Time.unscaledTime;
        }

        void BeginEnding()
        {
            var step = _client.CurrentStep;
            if (step == null || step.Index != _endingTold) _endingTold = -1;
            if (step == null || !step.IsEnding || _ending != null || _endingTold >= 0 || _client.IsDead) return;
            PlayEnding(step, false);
        }

        void PlayEnding(StoryStep step, bool again)
        {
            _ending = step;
            _endingAgain = again;
            _closing = false;
            _answered = null;
            _choices = null;
            _merchant = null;
            _memory = false;
            _waypoints = false;
            _tellsHost = false;
            _line = 0;
            _lines = new List<(string, string)>();
            _endingLines = new List<int>();
            for (int i = 0; i < step.Lines.Count; i++)
            {
                var (speaker, text, when) = step.Lines[i];
                if (when != null && !when.Holds(_client.StoryChoices)) continue;
                _lines.Add((speaker.Name, text));
                _endingLines.Add(i);
            }
            _scene = _sceneBefore = "";
            _sceneAt = Time.unscaledTime;
            StartLine();
        }

        // From the talk to the closing words (Esc, [건너뛰기], or its last line), and from those back to the game.
        void SkipEnding()
        {
            if (!_closing)
            {
                _closing = true;
                _closingAt = Time.unscaledTime;
                _lines = null;
                Typing = false;
                PortraitShown = "";
                TalkShown = default;
                return;
            }
            // The first press brings the rest of the words, the next goes on.
            if (!ClosingDone)
            {
                _closingAt = -1000;
                return;
            }
            if (!_endingAgain)
            {
                _endingTold = _ending.Index;
                _send(_client.TalkStoryCommand());
            }
            _ending = null;
            _closing = false;
            _lines = null;
        }

        bool ClosingDone => UiMotion.Reduced || Time.unscaledTime - _closingAt >= ClosingStep * _ending.Epilogue.Count;

        // The whole screen: nothing of the game is drawn over or under it (GameRoot).
        public void DrawEnding()
        {
            if (_ending == null) return;
            var full = Ui.FullScreen;
            Controls.Block(full);
            bool repaint = Event.current.type == EventType.Repaint;
            if (repaint)
            {
                var before = GUI.color;
                GUI.color = Color.black;
                GUI.DrawTexture(full, Texture2D.whiteTexture);
                GUI.color = before;
            }
            TurnScene();
            float fade = UiMotion.Reduced ? 1 : Mathf.Clamp01((Time.unscaledTime - _sceneAt) / SceneFade);
            // The picture as large as goes in whole pixels: in the middle of a wide screen, the box over its foot; on a phone
            // held upright in the middle of what the box leaves.
            float room = _closing || TalkShown.height <= 0 ? Ui.Height : Mathf.Max(EndingArt.Height, TalkShown.y);
            float pixel = Mathf.Max(1, Mathf.Floor(Mathf.Min(Ui.Width / EndingArt.Width, Ui.Height / EndingArt.Height) * Ui.Scale)) / Ui.Scale;
            bool tall = EndingArt.Height * pixel < Ui.Height * 0.6f;
            var middle = new Vector2(Ui.Width / 2, (tall ? room : Ui.Height) / 2);
            float light = _closing ? 0.3f : 1;
            if (fade < 1 && _sceneBefore.Length > 0) TitleDraw.PictureCentred(middle, EndingArt.Scene(_sceneBefore), pixel, light * (1 - fade));
            if (_scene.Length > 0) TitleDraw.PictureCentred(middle, EndingArt.Scene(_scene), pixel, light * fade);
            if (_closing)
            {
                DrawClosing();
                return;
            }
            float height = ActionHeight;
            if (Ui.Button(new Rect(Ui.Width - 108, 8, 100, height), "건너뛰기"))
            {
                Sounds.Play(Sound.Click);
                SkipEnding();
                return;
            }
            DrawTalk();
        }

        GUIStyle _closingTitle, _closingWords;

        // The ending's name, its closing words one line after another, and [계속].
        void DrawClosing()
        {
            float width = Mathf.Min(560, Ui.Width - 32);
            // Their own styles: Ui.Text changes the one it is given, and the shared label must stay left-aligned.
            _closingTitle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter };
            _closingWords ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter };
            var title = Ui.Text(_closingTitle, Ui.Short ? 20 : 26, true);
            var words = Ui.Text(_closingWords, Ui.Short ? 14 : 16);
            const float gap = 12;
            string name = Ui.Wrap(_ending.Title, title, width);
            float titleHeight = title.CalcHeight(new GUIContent(name), width);
            var lines = _ending.Epilogue.Select(l => Ui.Wrap(l, words, width)).ToList();
            var heights = lines.Select(l => words.CalcHeight(new GUIContent(l), width)).ToList();
            float total = titleHeight + 2 * gap + heights.Sum() + gap * lines.Count + ActionHeight;
            float x = (Ui.Width - width) / 2, y = Mathf.Max(8, (Ui.Height - total) / 2);
            float elapsed = UiMotion.Reduced ? 1000 : Time.unscaledTime - _closingAt;
            var colour = GUI.color;
            GUI.color = UiSkin.Gold;
            GUI.Label(new Rect(x, y, width, titleHeight), name, title);
            y += titleHeight + 2 * gap;
            for (int i = 0; i < lines.Count; i++)
            {
                GUI.color = new Color(1, 1, 1, Mathf.Clamp01((elapsed - i * ClosingStep) / ClosingFade));
                GUI.Label(new Rect(x, y, width, heights[i]), lines[i], words);
                y += heights[i] + gap;
            }
            GUI.color = colour;
            if (Ui.Button(new Rect((Ui.Width - 140) / 2, y, 140, ActionHeight), "계속", Ui.Look.Primary))
            {
                Sounds.Play(Sound.Click);
                SkipEnding();
            }
        }

        // ---- The memory by a rift altar ----

        // Whether the answer can be given again here: by a portal, once an ending has been seen.
        public bool CanRemember => _client.Rift.AtPortal && _client.Ending >= 0 && !_client.IsDead;

        void DrawMemoryButton(Camera camera)
        {
            if (CanRemember && WorldButton(camera, new Vector3(_client.Position.X, _client.Position.Y + 1.9f, 0), "균열의 기억")) OpenMemory();
        }

        // Opens the memory: its question, with the four answers; where Kyle sleeps by the gate (C), his voice first.
        public bool OpenMemory()
        {
            if (!CanRemember || Open || !(_client.Story?.EndingAsk is StoryStep ask)) return false;
            Sounds.Play(Sound.Click);
            _line = 0;
            _tellsHost = false;
            _merchant = null;
            _lines = new List<(string, string)>();
            foreach (var character in _client.Story.Characters)
            {
                var now = character.As(_client.StoryChoices);
                string voice = now.Hidden ? now.LineFor(_client.Today, _client.Past) : "";
                if (voice.Length > 0) _lines.Add((now.Name, voice));
            }
            _lines.Add(("균열의 기억", "문 앞에서 한 대답이 남아 있다. 다른 대답을 떠올릴 수도 있다."));
            _choices = Replies(ask.Choices);
            _memory = true;
            _quest = null;
            _looking = false;
            StartLine();
            return true;
        }

        // Another answer remembered: the host has it as the player's (World.ChooseEndingAgain), and its scene plays.
        void Remember(int choice)
        {
            var step = _client.Story?.Step(_client.Story.EndingAsk.Choices[choice].Step);
            _send(_client.ChooseEndingCommand(choice));
            if (step != null) PlayEnding(step, true);
        }

        // For the playtests: gives the answer on screen by its number (0 on) as its button would. False when it is shut or
        // nothing is asked.
        public bool Answer(int choice)
        {
            if (_choices == null || choice < 0 || choice >= _choices.Count || !_choices[choice].Open) return false;
            if (_memory) Remember(choice);
            else Give(choice);
            return true;
        }
    }
}
