using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- A boss coming in (2026-11-17, Docs/Bosses.md 입장 연출; the person: "the bosses made lately should have an
    // entrance, its motion and its staging"). The host decides it (BossState.Enter, arenas.csv): for a moment the
    // woken boss neither attacks nor can be hurt, the same for everyone in the game. Here it is shown: the view goes
    // over to the boss and back, a card names it (its name, what it is called, the level it is made for when that is
    // over the player's), and the boss makes its entrance: the four made lately each a motion of their own (up
    // through the floor, down a thread, up from sitting, out of a kneel and the hammer brought down), the rest a
    // common stir fitted to how each appears (arenas.csv appear). Seen before, it is short: no card, the view stays.
    // With the menu's "보스 등장 연출" off the view stays and the card gives way to the old banner. ----
    sealed partial class WorldView
    {
        sealed class EntranceShow
        {
            public int BossId;
            public BossDefinition Boss;
            public int Awakening;
            public float Start;
            public float Seconds;
            public Vector3 At;
            // The card as placed, and the screen it was placed for.
            public EntranceCard Card;
            public Vector2 Screen;
        }

        EntranceShow _entrance;
        GUIStyle _cardName;
        GUIStyle _cardTitle;

        // How long the card stays after the boss has come in, and how long the view takes to go over and to come back
        // (shares of the entrance).
        const float CardLingers = 0.7f;
        const float FocusIn = 0.18f;
        const float FocusOut = 0.2f;
        // How far toward the boss the view goes, and how much of the half screen the player may be left from its middle.
        const float FocusShare = 0.8f;
        const float FocusKeeps = 0.62f;

        // A boss with a motion of its own asleep in its first frame, or coming in.
        static bool Entering(Body body) => body.OwnEntrance && (body.BossState == BossState.Dormant || body.BossState == BossState.Enter);

        // The frame of its entrance now: asleep, the first of all; coming in, through the span evenly.
        static int EnterFrame(Body body, (int From, int To) span)
        {
            if (body.BossState == BossState.Dormant)
            {
                body.EnterFrame = -1;
                return 0;
            }
            float progress = Mathf.Clamp01((Time.time - body.BossSince) / body.EnterSeconds);
            body.EnterFrame = Mathf.Min(span.To, span.From + Mathf.FloorToInt(progress * (span.To - span.From + 1)));
            return body.EnterFrame;
        }

        // The whole entrance of a boss just woken starts its show (the card, the view); the short one and one with the
        // show turned off do not, and the caller announces the boss as before.
        bool BeginEntrance(EntityView view)
        {
            var arena = view.Boss.Arena;
            if (view.BossState != BossState.Enter || arena == null || view.EntersAgain || !Settings.BossIntro) return false;
            _entrance = new EntranceShow
            {
                BossId = view.Id, Boss = view.Boss, Awakening = view.Awakening, Start = Time.time, Seconds = Mathf.Max(0.5f, arena.Seconds),
                At = new Vector3(view.Position.X, view.Position.Y, 0),
            };
            // A boss that speaks says its word under the card a moment after the card opens (arenas.csv say).
            if (view.Boss.Arena.Say.Length > 0) ShowBossWords(view.Boss, view.Boss.Arena.Say, WordsAfterCard, arena.Seconds + CardLingers - WordsAfterCard);
            return true;
        }

        // ---- A boss's words (2026-11-30, Docs/Scenario.md; the person: "if a boss needs to talk, add a staging where the
        // talk comes up as you meet it"). What it says as it comes in the whole way, a moment after its card, and as
        // it falls, below the middle of the screen: its name small and its words in a dark band, wrapped to the width
        // so a phone held upright shows them. Only shown: the fight goes on under it and nothing waits for it. ----
        sealed class BossWords
        {
            public string Speaker;
            public string Text;
            public float Start;
            public float Seconds;
            // Where they stand, for which screen, since when, and whether chosen since they began to be said.
            public WordsPlace? Place;
            public Vector2 Screen;
            public float PlacedAt;
            public bool Said;
        }

        BossWords _words;
        GUIStyle _wordsName;
        GUIStyle _wordsText;
        // How long after the card opens the words come, and how long words stay at the least and for each letter.
        const float WordsAfterCard = 0.6f;
        const float WordsLeast = 2.6f;
        const float WordsPerLetter = 0.08f;

        void ShowBossWords(BossDefinition boss, string text, float after = 0, float seconds = 0)
        {
            if (string.IsNullOrEmpty(text)) return;
            _words = new BossWords
            {
                Speaker = boss.Name, Text = text, Start = Time.time + after,
                Seconds = Mathf.Max(seconds, WordsLeast + WordsPerLetter * text.Length),
            };
        }

        // Whether a boss has something to say, from its card's opening on: a low screen's goal list folds meanwhile, for the
        // words' band lies where its lines are (GameRoot.TrackerFoldsAnyway).
        public bool BossSpeaks => _words != null && Time.time < _words.Start + _words.Seconds;

        // What is drawn over the view this pass and would cover words in it, as GameRoot finds it (GameRoot.InTheWay): the HUD
        // and the goals, the minimap, the boss's bar, every button. `MayGiveWay` is what words may lie on where there is no
        // other room (the time and place lines, which wait for them; the test ground's log).
        public IReadOnlyList<Rect> InTheWay { get; set; } = System.Array.Empty<Rect>();
        public IReadOnlyList<Rect> MayGiveWay { get; set; } = System.Array.Empty<Rect>();

        // What covers the other words in the view: all that, and a boss's words, drawn over it.
        public IReadOnlyList<Rect> Covering
        {
            get
            {
                var said = WordsUp;
                return said.width > 0 ? InTheWay.Append(said).ToList() : InTheWay;
            }
        }

        // The words a boss is saying now, for the playtests: "name|words", or null.
        public string BossWordsShown => _words != null && Time.time >= _words.Start && Time.time < _words.Start + _words.Seconds ? $"{_words.Speaker}|{_words.Text}" : null;

        // A fallen boss that speaks says its last word (arenas.csv fall).
        void BossFallWords(BossDefinition boss)
        {
            if (boss?.Arena == null || boss.Arena.Fall.Length == 0) return;
            ShowBossWords(boss, boss.Arena.Fall, 0.4f);
        }

        // Over the HUD and its buttons and under any window (GameRoot.DrawPlay), in a place clear of them all (PlaceWords).
        public void DrawBossWords()
        {
            if (_words == null || Event.current.type != EventType.Repaint) return;
            float age = Time.time - _words.Start;
            if (age >= _words.Seconds)
            {
                _words = null;
                return;
            }
            if (age < 0) return;
            float fade = Mathf.Clamp01(Mathf.Min(age / 0.25f, (_words.Seconds - age) / 0.5f));
            if (!_words.Said) (_words.Said, _words.Place) = (true, null);
            var place = PlacedWords();
            var band = place.Band;
            // The words come out a letter at a time over the first part, as if said.
            int shown = Mathf.Clamp(Mathf.CeilToInt(age / 0.035f), 0, _words.Text.Length);
            WordsRect = band;
            var before = GUI.color;
            GUI.color = new Color(0.05f, 0.03f, 0.08f, 0.72f * fade);
            GUI.DrawTexture(band, Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.82f, 0.4f, 0.6f * fade);
            GUI.DrawTexture(new Rect(band.x, band.y, band.width, 1), Texture2D.whiteTexture);
            GUI.color = before;
            Ui.Text(_wordsName, 13, bold: true);
            Ui.Text(_wordsText, place.Size, bold: false);
            Shadowed(new Rect(band.x, band.y + (place.Tight ? 1 : 4), band.width, 16), _words.Speaker, new Color(1f, 0.82f, 0.45f, fade), _wordsName);
            // The unsaid part is drawn clear so the lines do not move as the words come.
            string said = Ui.Wrap("\u201C" + _words.Text.Substring(0, shown) + (shown >= _words.Text.Length ? "\u201D" : ""), _wordsText, place.Room);
            Shadowed(new Rect(band.center.x - place.Room / 2, band.y + WordsHead(place.Tight), place.Room, place.TextHeight), shown >= _words.Text.Length ? place.Wrapped : said, new Color(0.96f, 0.94f, 0.9f, fade), _wordsText);
            WordsFit = place.Fits;
        }

        // The words' place as it stands: chosen once, and left there unless the screen turned or something came in its way.
        WordsPlace PlacedWords()
        {
            _wordsName ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Overflow };
            _wordsText ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, wordWrap = true, clipping = TextClipping.Overflow };
            var screen = new Vector2(Ui.Width, Ui.Height);
            var hard = new List<Rect>(InTheWay);
            // The card stands above them (its floor is this band), and stays where it is once it is up.
            if (EntranceCardRect.width > 0) hard.Add(EntranceCardRect);
            WordsPlace? kept = _words.Screen == screen ? _words.Place : null;
            bool clear = kept is WordsPlace stands && stands.Clear && !hard.Any(o => o.Overlaps(stands.Band));
            // In small letters, or over something, only for want of room: looked for again soon, for what took it may have gone
            // (the boss's bar, as the one it fought has fallen).
            if (kept is WordsPlace now && (clear && now.Size == WordsLarge || (clear || !now.Clear) && Time.time - _words.PlacedAt < 0.3f)) return now;
            string words = "\u201C" + _words.Text + "\u201D";
            var place = PlaceWords(hard, MayGiveWay, (size, room) =>
            {
                Ui.Text(_wordsText, size, bold: false);
                string wrapped = Ui.Wrap(words, _wordsText, room);
                return (wrapped, _wordsText.CalcHeight(new GUIContent(wrapped), room));
            });
            if (clear && place.Size != WordsLarge) place = kept.Value;
            (_words.Place, _words.Screen, _words.PlacedAt) = (place, screen, Time.time);
            return place;
        }

        // A boss's words as placed: their band, the words over their lines, those lines' width and height, the letters'
        // size, whether the band is drawn close about them, whether nothing covers it, and whether they take three lines at
        // the most (four in small letters).
        internal struct WordsPlace
        {
            public Rect Band;
            public string Wrapped;
            public float Room, TextHeight;
            public int Size;
            public bool Tight, Clear, Fits;
        }

        const int WordsLarge = 18, WordsSmall = 13;
        static float WordsHead(bool tight) => tight ? 17 : 20;

        // Below the middle of the view, clear of the card and of the banners at the top (a place's name, "처치!", an
        // achievement), and above the skill bar and quick slots (the web check, 2026-11-30: at the top the last word lay
        // under the achievement banner on a phone). Where something is in the way there, the nearest place to it that is
        // clear (2026-12-29: on a phone held sideways the goal list covered the words' beginning and the skill buttons their
        // end), narrower if that takes no more lines than it is worth; then with the band close about the words; then over what may give way;
        // then in smaller letters; and at the last over whatever is there, the band being drawn above it all.
        internal static WordsPlace PlaceWords(IReadOnlyList<Rect> hard, IReadOnlyList<Rect> soft, System.Func<int, float, (string Wrapped, float Height)> measure)
        {
            float most = Mathf.Min(Ui.Width - 32, 560);
            WordsPlace At(int size, bool tight, float room, out Rect wanted)
            {
                var (wrapped, textHeight) = measure(size, room);
                float height = WordsHead(tight) + textHeight + (tight ? 3 : 14);
                wanted = new Rect((Ui.Width - room - 24) / 2, Mathf.Min(Ui.Height * 0.58f, Ui.Height * 0.74f - height), room + 24, height);
                return new WordsPlace { Band = wanted, Wrapped = wrapped, Room = room, TextHeight = textHeight, Size = size, Tight = tight, Fits = textHeight <= Ui.TextSize(size) * 1.6f * (size == WordsLarge ? 3 : 4) };
            }
            var all = hard.Concat(soft).ToList();
            foreach (var (size, tight, over) in new[] { (WordsLarge, false, false), (WordsLarge, true, false), (WordsLarge, false, true), (WordsLarge, true, true), (WordsSmall, false, true), (WordsSmall, true, true) })
            {
                WordsPlace? best = null;
                float least = float.MaxValue;
                for (float room = most; room >= 160; room -= 20)
                {
                    var place = At(size, tight, room, out var wanted);
                    if (!place.Fits) break;
                    if (!(Ui.NearestClear(wanted, over ? hard : all, Ui.WordsRoom) is Rect clear)) continue;
                    float cost = Mathf.Abs(clear.x - wanted.x) + Mathf.Abs(clear.y - wanted.y) + wanted.height * 0.5f + (most - room) * 0.05f;
                    if (cost >= least) continue;
                    least = cost;
                    place.Band = clear;
                    place.Clear = true;
                    best = place;
                }
                if (best is WordsPlace found) return found;
            }
            return At(WordsLarge, false, most, out _);
        }

        // The band of the words as last drawn, and whether they took at most three lines (for the layout checks).
        public Rect WordsRect { get; private set; }
        public bool WordsFit { get; private set; } = true;
        // Whether that band stands clear of everything on the screen, and its letters' size.
        public bool WordsClear => _words?.Place == null || _words.Place.Value.Clear;
        public int WordsSize => _words?.Place?.Size ?? 0;
        // The band while its words are up, for what gives way to it (GameRoot's lines and banners).
        public Rect WordsUp => BossWordsShown != null && _words.Place is WordsPlace up ? up.Band : default;

        // The entrance on show now, for the playtests: the boss's id, or null.
        public string EntranceShown => _entrance?.Boss.Id;
        // Whether the card's name and title, as last drawn, fit its band.
        public bool EntranceFits => _entrance?.Card.Name == null || _entrance.Card.Fits;

        // Where the view looks: at the player, and while a boss comes in, most of the way over to it, as far as keeps
        // the player on the screen (a phone held upright shows little to either side).
        Vector3 EntranceFocus(Vector3 self)
        {
            if (_entrance == null) return self;
            float progress = (Time.time - _entrance.Start) / _entrance.Seconds;
            if (progress >= 1 + CardLingers / _entrance.Seconds)
            {
                _entrance = null;
                return self;
            }
            float weight = Mathf.Clamp01(Mathf.Min(progress / FocusIn, (1 - progress) / FocusOut));
            weight = weight * weight * (3 - 2 * weight) * FocusShare;
            var offset = (_entrance.At - new Vector3(self.x, self.y, 0)) * weight;
            float halfHeight = _camera.orthographicSize, halfWidth = halfHeight * _camera.aspect;
            offset.x = Mathf.Clamp(offset.x, -halfWidth * FocusKeeps, halfWidth * FocusKeeps);
            offset.y = Mathf.Clamp(offset.y, -halfHeight * FocusKeeps, halfHeight * FocusKeeps);
            return new Vector3(self.x + offset.x, self.y + offset.y, self.z);
        }

        // The card: a dark band in the upper part of the screen, the boss's name large on it, what it is called under
        // that, and under that the level it is made for when the player is short of it. It stands in the room the HUD
        // leaves (PlaceCard): the boss's bar, the goal list, the time and place lines and a dungeon's button used to lie
        // over the name on every small screen, the band being a fixed fifth down (2026-12-29). GameRoot draws it after
        // its HUD and says what is in the way: `bar`, the boss's bar; `hard`, what the card keeps clear of; `soft`, what
        // may give way to it (the time and place lines wait while it lies there, GameRoot.DrawInfo).
        public void DrawEntranceCard(Rect bar, IReadOnlyList<Rect> hard, IReadOnlyList<Rect> soft)
        {
            if (_entrance == null || Event.current.type != EventType.Repaint) return;
            float age = Time.time - _entrance.Start;
            float total = _entrance.Seconds + CardLingers;
            float fade = Mathf.Clamp01(Mathf.Min(age / 0.25f, (total - age) / 0.4f));
            if (fade <= 0) return;
            _cardName ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Overflow };
            _cardTitle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Overflow };
            // Placed once it opens and left there, unless something comes in its way (the bar a frame later, a turned phone).
            var screen = new Vector2(Ui.Width, Ui.Height);
            var card = _entrance.Card;
            if (age < 0.2f || _entrance.Screen != screen || card.Band.Overlaps(bar) || hard.Any(o => o.Overlaps(card.Band)))
            {
                string called = _entrance.Awakening > 0 ? $"{_entrance.Boss.Name} · 각성 {_entrance.Awakening}" : _entrance.Boss.Name;
                string level = _entrance.Boss.Level > _client.Level ? $"권장 레벨 {_entrance.Boss.Level}" : "";
                // Above the words it says a moment later, where they will be.
                float floor = _words != null ? PlacedWords().Band.y - 4 : Ui.Height * 0.58f;
                card = PlaceCard(called, _entrance.Boss.Arena?.Title ?? "", level, bar, hard, soft, floor, (text, size, bold) =>
                {
                    var style = Ui.Text(bold ? _cardName : _cardTitle, size, bold);
                    return style.CalcSize(new GUIContent(text)).x;
                });
                _entrance.Card = card;
                _entrance.Screen = screen;
            }
            Ui.Text(_cardName, card.NameSize, bold: true);
            Ui.Text(_cardTitle, CardTitleSize, bold: false);
            // The band opens from the middle.
            float open = Mathf.Clamp01(age / 0.3f);
            open = open * open * (3 - 2 * open);
            var band = card.Band;
            var opened = new Rect(band.center.x - band.width * open / 2, band.y, band.width * open, band.height);
            var before = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.62f * fade);
            GUI.DrawTexture(opened, Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.82f, 0.4f, 0.8f * fade);
            GUI.DrawTexture(new Rect(opened.x, opened.y, opened.width, 1), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(opened.x, opened.yMax - 1, opened.width, 1), Texture2D.whiteTexture);
            GUI.color = before;
            float y = band.y + CardPad(card.Tight), nameHeight = CardLine(card.NameSize, card.Tight), titleHeight = CardLine(CardTitleSize, card.Tight);
            foreach (string line in card.Name.Split('\n'))
            {
                Shadowed(new Rect(band.x, y, band.width, nameHeight), line, new Color(1f, 0.9f, 0.62f, fade), _cardName);
                y += nameHeight;
            }
            if (card.Title.Length > 0)
            {
                Shadowed(new Rect(band.x, y, band.width, titleHeight), card.Title, new Color(0.92f, 0.9f, 0.86f, fade), _cardTitle);
                y += titleHeight;
            }
            if (card.Level.Length > 0) Shadowed(new Rect(band.x, y, band.width, titleHeight), card.Level, new Color(1f, 0.55f, 0.45f, fade), _cardTitle);
        }

        // The entrance card as placed: its band, its lines (a name over two lines has a break in it), the letters' size,
        // and whether they all fit in the band.
        internal struct EntranceCard
        {
            public Rect Band;
            public string Name;
            public string Title;
            public string Level;
            public int NameSize;
            // Its lines closer together, and no level: the bar's name line says that too ("권장 Lv 27").
            public bool Tight;
            public bool Fits;
        }

        const int CardTitleSize = 14;
        static float CardPad(bool tight) => tight ? 4 : 8;

        // A line's height on the card for letters asked at that size, by the size they are drawn at (Ui.TextSize).
        static float CardLine(int size, bool tight) => Mathf.Ceil(Ui.TextSize(size) * (tight ? 1.2f : 1.4f));

        // The largest name that fits, at the highest place that takes it: a fifth down the screen, or under what is in the
        // way there, between the columns where they leave a card's width, and above `floor`. First clear of everything;
        // then over what may give way; then in a narrower room with its lines close together (a phone held sideways, or a
        // small one in a dungeon); and only then in the smallest letters, at the last under the bar whatever is there.
        internal static EntranceCard PlaceCard(string name, string title, string level, Rect bar, IReadOnlyList<Rect> hard, IReadOnlyList<Rect> soft, float floor, System.Func<string, int, bool, float> measure)
        {
            float under = bar.width > 0 ? bar.yMax + 6 : 8;
            float start = Mathf.Max(under, 64, Mathf.Round(Ui.Height * 0.2f));
            string halves = Halves(name, text => measure(text, 24, true));
            var large = new[] { (name, 36), (name, 30), (name, 24), (halves, 24) };
            var small = new[] { (name, 16), (halves, 16) };

            EntranceCard Card(string text, int size, bool tight, float left, float top, float width)
            {
                string said = tight ? "" : level;
                float height = CardPad(tight) * 2 + CardLine(size, tight) * text.Split('\n').Length + CardLine(CardTitleSize, tight) * ((title.Length > 0 ? 1 : 0) + (said.Length > 0 ? 1 : 0));
                float widest = Mathf.Max(text.Split('\n').Max(l => measure(l, size, true)), title.Length > 0 ? measure(title, CardTitleSize, false) : 0, said.Length > 0 ? measure(said, CardTitleSize, false) : 0);
                return new EntranceCard { Band = new Rect(left, top, width, height), Name = text, Title = title, Level = said, NameSize = size, Tight = tight, Fits = widest + 16 <= width };
            }

            bool TryPlace((string, int)[] names, bool over, bool tight, float least, out EntranceCard card)
            {
                var obstacles = (over ? hard : hard.Concat(soft)).Where(o => o.width > 0 && o.height > 0).ToList();
                var tops = new List<float> { start };
                tops.AddRange(obstacles.Select(o => o.yMax + 6).Where(t => t > start).OrderBy(t => t));
                if (under < start) tops.Add(under);
                foreach (var (text, size) in names)
                foreach (float top in tops)
                {
                    float tall = Card(text, size, tight, 0, top, 0).Band.height;
                    if (top + tall > floor) continue;
                    float left = 0, right = Ui.Width;
                    foreach (var o in obstacles)
                    {
                        if (top >= o.yMax || top + tall <= o.y) continue;
                        if (o.center.x < Ui.Width / 2) left = Mathf.Max(left, o.xMax + 6);
                        else right = Mathf.Min(right, o.x - 6);
                    }
                    if (right - left < least) continue;
                    card = Card(text, size, tight, left, top, right - left);
                    if (card.Fits) return true;
                }
                card = default;
                return false;
            }

            float wide = Mathf.Min(240, Ui.Width - 24);
            if (TryPlace(large, over: false, tight: false, wide, out var placed)
                || TryPlace(large, over: true, tight: false, wide, out placed)
                || TryPlace(large, over: true, tight: false, 160, out placed)
                || TryPlace(large, over: true, tight: true, 160, out placed)
                || TryPlace(small, over: true, tight: false, 160, out placed)
                || TryPlace(small, over: true, tight: true, 160, out placed)) return placed;
            return Card(halves, 16, true, 0, under, Ui.Width);
        }

        // A name over two lines, broken at the space that leaves the longer line shortest (a "·" there goes with the break).
        static string Halves(string name, System.Func<string, float> measure)
        {
            string best = name;
            float shortest = float.MaxValue;
            for (int i = name.IndexOf(' '); i > 0; i = name.IndexOf(' ', i + 1))
            {
                string first = name.Substring(0, i), second = name.Substring(i + 1);
                if (first.EndsWith(" ·")) continue;
                if (second.StartsWith("· ")) second = second.Substring(2);
                float longer = Mathf.Max(measure(first), measure(second));
                if (longer >= shortest) continue;
                shortest = longer;
                best = first + "\n" + second;
            }
            return best;
        }

        // The card's band on the screen while it shows, as last drawn, and its name's letters ("size|line/line"), for the
        // HUD's other pieces, the layout checks and the playtests (zero and null when none).
        public Rect EntranceCardRect => _entrance?.Card.Band ?? default;
        public string EntranceCardName => _entrance?.Card.Name == null ? null : $"{Ui.TextSize(_entrance.Card.NameSize)}|{_entrance.Card.Name.Replace('\n', '/')}";

        static readonly Color SummonColor = new Color(0.66f, 0.72f, 1f);

        // After a boss is placed this frame: the sounds, dust and shakes of its entrance, each once as its frame comes.
        void EntranceExtras(Body body, EntityView view)
        {
            // Under the floor or up in the roof it casts no shadow: asleep, and under the floor until it breaks through.
            var entrance = ArenaOf(view.Boss)?.Entrance ?? BossEntrance.Common;
            bool hidden = entrance == BossEntrance.Burrow || entrance == BossEntrance.Thread || entrance == BossEntrance.Ambush || entrance == BossEntrance.Surface || entrance == BossEntrance.Rift || entrance == BossEntrance.Manifest
                || entrance == BossEntrance.Erupt || entrance == BossEntrance.Breach || entrance == BossEntrance.Gather;
            if (view.BossState == BossState.Dormant && hidden && !view.IsDead) body.Shadow.enabled = false;
            if (view.BossState != BossState.Enter)
            {
                body.EnterCue = -1;
                return;
            }
            if (entrance == BossEntrance.Burrow && body.EnterFrame < VeinEaterArt.EmergeBreak) body.Shadow.enabled = false;
            if (entrance == BossEntrance.Ambush && body.EnterFrame < AntlionArt.EnterBurst) body.Shadow.enabled = false;
            if (entrance == BossEntrance.Surface && body.EnterFrame < SerpentArt.EnterBurst) body.Shadow.enabled = false;
            if (entrance == BossEntrance.Erupt && body.EnterFrame < LavaTitanArt.EnterBurst) body.Shadow.enabled = false;
            if (entrance == BossEntrance.Rift && body.EnterFrame < VoidLordArt.EnterBurst) body.Shadow.enabled = false;
            if (entrance == BossEntrance.Manifest && body.EnterFrame < (body.Id == ApostleId ? FallenApostleArt.EnterLand : CrownWraithArt.EnterStrike)) body.Shadow.enabled = false;
            var feet = body.Position;
            float since = Time.time - body.BossSince;
            bool puff = Time.time >= body.DustAt;
            if (!body.OwnEntrance)
            {
                CommonEntrance(body, view, since);
                return;
            }
            int frame = body.EnterFrame, last = body.EnterCue;
            body.EnterCue = frame;
            // A frame passed since the last one drawn (a slow device may skip some).
            bool Reached(int at) => last < at && frame >= at;
            if (body.Id == DragonId)
            {
                DragonEntrance(body, frame, last, puff);
                return;
            }
            if (body.Id == HydraId)
            {
                HydraEntrance(body, frame, last, puff);
                return;
            }
            if (body.Id == ApostleId)
            {
                ApostleEntrance(body, frame, last, puff);
                return;
            }
            if (body.Id == KyleId)
            {
                KyleEntrance(body, frame, last, puff);
                return;
            }
            if (body.Id == DemonKingId)
            {
                DemonEntrance(body, frame, last, puff);
                return;
            }
            if (IsGateTwin(body.Id))
            {
                GateTwinEntrance(body, frame, last, puff);
                return;
            }
            if (body.Id == ColossusId)
            {
                ColossusEntrance(body, frame, last, puff);
                return;
            }
            if (body.Id == MarshalId)
            {
                MarshalEntrance(body, frame, last, puff);
                return;
            }
            if (body.Id == WhaleId)
            {
                VoidDevourerEntrance(body, frame, last, puff);
                return;
            }
            switch (view.Boss.Arena.Entrance)
            {
                case BossEntrance.Burrow:
                    // The mound heaving: earth trickling, the floor trembling; then the floor breaks.
                    if (frame < VeinEaterArt.EmergeBreak)
                    {
                        if (puff)
                        {
                            body.DustAt = Time.time + 0.09f;
                            Bits(feet + (Vector3)(Random.insideUnitCircle * 0.7f), Vector3.up * 0.6f, DustColor, 1);
                        }
                        if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.02f + 0.04f * frame / VeinEaterArt.EmergeBreak);
                    }
                    if (Reached(VeinEaterArt.EmergeStirs) || Reached(VeinEaterArt.EmergeStirsAgain)) Hear(Sound.Dig, feet, 0.8f);
                    if (Reached(VeinEaterArt.EmergeBreak))
                    {
                        Impact(feet, 0.8f);
                        Cracks(feet, 2.6f, 7);
                        Hear(Sound.Break, feet, 1);
                        Hear(Sound.Boom, feet, 0.8f);
                    }
                    if (Reached(VeinEaterArt.EmergeRoars)) HearRoar(body.Id, feet, 1);
                    break;

                case BossEntrance.Thread:
                    // Silk drifting down ahead of it; its feet meet the floor; its threat.
                    if (frame < SpiderArt.DescendLands && puff)
                    {
                        body.DustAt = Time.time + 0.12f;
                        Bits(feet + new Vector3(Random.Range(-0.5f, 0.5f), 2.5f, 0), Vector3.down * 0.5f, SilkColor, 1);
                    }
                    if (Reached(SpiderArt.EnterFrames(body.EntersAgain).From + 1)) Hear(Sound.Cast, feet, 0.9f);
                    if (Reached(SpiderArt.DescendLands))
                    {
                        Thud(body, 0.16f, 0.9f);
                        AddFlash(feet, 2.2f, DustColor, FlashKind.Ring);
                    }
                    if (Reached(35))
                    {
                        HearRoar(body.Id, feet, 0.8f);
                        AddFlash(feet + new Vector3(0, 0.4f, 0), 1.6f, VenomColor, FlashKind.Ring);
                    }
                    break;

                case BossEntrance.Seated:
                    // Still; petals come down round it as it rises; the hand comes to the hilt with a click and a glint.
                    if (puff && Random.value < 0.5f)
                    {
                        body.DustAt = Time.time + 0.1f;
                        var from = feet + new Vector3(Random.Range(-2.5f, 2.5f), Random.Range(1.5f, 3f), 0);
                        Petals(from, new Vector3(Random.Range(-0.4f, 0.4f), -1, 0), 1, 0.9f, 1.4f);
                    }
                    if (Reached(SamuraiArt.EnterFrames(body.EntersAgain).From + 2)) Hear(Sound.Step, feet, 1);
                    if (Reached(SamuraiArt.SeizaGrip))
                    {
                        Hear(Sound.SamuraiClick, feet, 0.8f);
                        AddFlash(feet + new Vector3(0, 0.5f, 0), 0.7f, Color.white, FlashKind.Impact);
                        Petals(feet + new Vector3(0, 0.5f, 0), Vector3.up, 10, 2.2f, 0.9f, 2f);
                    }
                    break;

                case BossEntrance.Kneel:
                    // Embers drifting off the sword planted before him; up on his feet with a thud; the sword wrenched
                    // from the floor in a burst of flame, raised, and a roar with the war drums.
                    if (frame < GeneralArt.EnterStood && puff)
                    {
                        body.DustAt = Time.time + 0.15f;
                        Bits(feet + new Vector3(0.4f, 0.4f, 0), Vector3.up * 0.5f, WarFireColor, 1);
                    }
                    if (Reached(GeneralArt.EnterStood)) Thud(body, 0.05f, 0.6f);
                    if (Reached(GeneralArt.EnterDrawn))
                    {
                        Explode(feet + new Vector3(0.5f, 0.3f, 0), 0.8f, FxRamp.Fire, air: true);
                        Bits(feet + new Vector3(0.5f, 0.2f, 0), Vector3.up, WarFireColor, 5);
                        HearSwing(body, 1);
                    }
                    if (!body.EntersAgain && Reached(GeneralArt.EnterRoar))
                    {
                        HearRoar(body.Id, feet, 1);
                        Hear(Sound.Thump, feet, 0.9f);
                        AddFlash(feet + new Vector3(0, 1.2f, 0), 2.4f, WarFireColor, FlashKind.Ring);
                        if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.2f);
                    }
                    break;

                case BossEntrance.Awaken:
                    // Grit trickling off the sleeping stone; its eyes light, then its core; it gets up with a thud,
                    // hauls its fists up and pounds the floor (WardenArt.Enter).
                    if (frame < WardenArt.EnterEyes && puff)
                    {
                        body.DustAt = Time.time + 0.12f;
                        Bits(feet + new Vector3(Random.Range(-0.8f, 0.8f), 1.2f, 0), Vector3.down * 0.4f, DustColor, 1);
                    }
                    if (Reached(2)) Hear(Sound.Break, feet, 0.5f);
                    // The stone cracks from its outside in: grains hop out of it one after another toward the core.
                    if (Reached(1))
                        for (int i = 0; i < 6; i++)
                        {
                            float off = (1 - i / 6f) * (i % 2 == 0 ? 1 : -1);
                            Later(0.1f + i * 0.13f, () => Chips(feet + new Vector3(off * 0.95f, 0.5f + (1 - Mathf.Abs(off)) * 0.7f, 0), new Vector3(-off * 0.8f, 1, 0), FxRamp.MossStone, 1, 7, 30));
                        }
                    if (Reached(WardenArt.EnterEyes)) AddFlash(feet + new Vector3(0, 1.9f, 0), 0.6f, AmberColor, FlashKind.Impact);
                    if (Reached(WardenArt.EnterCore))
                    {
                        AddFlash(feet + new Vector3(0, 1.3f, 0), 1.6f, AmberColor, FlashKind.Ring);
                        Hear(Sound.Nova, feet, 0.6f);
                    }
                    // Both fists set down to push itself up, with grit pressed out of the floor beside each.
                    if (Reached(WardenArt.EnterPlant))
                    {
                        Hear(Sound.Thump, feet, 0.7f);
                        for (int side = -1; side <= 1; side += 2)
                            Chips(feet + new Vector3(side * 1.1f, 0.05f, 0), new Vector3(side, 0.5f, 0), FxRamp.MossStone, 3, 10, 60);
                    }
                    // Its weight comes down on both legs: the dust goes out to the sides, so the knees giving are seen.
                    if (Reached(WardenArt.EnterKnees))
                        for (int side = -1; side <= 1; side += 2)
                        {
                            var foot = feet + new Vector3(side * 0.9f, 0.05f, 0);
                            Bits(foot, new Vector3(side, 0.12f, 0), DustColor, 5);
                            Chips(foot, new Vector3(side, 0.35f, 0), FxRamp.MossStone, 3, 16, 40);
                        }
                    if (Reached(WardenArt.EnterStood)) Thud(body, 0.06f, 0.6f);
                    if (!body.EntersAgain && Reached(WardenArt.EnterStrike - 3)) Hear(Sound.Heavy, feet, 1);
                    if (!body.EntersAgain && Reached(WardenArt.EnterStrike))
                    {
                        WardenImpact(feet, 1);
                        for (int side = -1; side <= 1; side += 2) Bits(feet + new Vector3(side * 0.9f, 0.05f, 0), new Vector3(side, 0.12f, 0), DustColor, 5);
                        Cracks(feet, 2.6f, 7);
                        HearRoar(body.Id, feet, 0.8f);
                    }
                    break;

                case BossEntrance.Cocoon:
                    // Light glinting in the cocoon of crystal; cracks running over it with a ringing; it bursts with a
                    // flash and a shower of shards, the queen unfolds and rears, her crown blazing (CrystalQueenArt.Enter).
                    if (frame < CrystalQueenArt.EnterBurst && puff)
                    {
                        body.DustAt = Time.time + 0.15f;
                        Bits(feet + new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(0.4f, 1.6f), 0), Vector3.up * 0.3f, Random.value < 0.5f ? CrystalPink : PrismWhite, 1);
                    }
                    foreach (int ring in new[] { 6, 11, 15 })
                        if (Reached(ring)) Hear(Sound.Ice, feet, 0.4f + ring * 0.03f);
                    if (Reached(CrystalQueenArt.EnterBurst - 4) && Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.1f);
                    if (Reached(CrystalQueenArt.EnterBurst))
                    {
                        // Open in the middle, so that her front legs are seen coming out of it.
                        QueenFx(BossFx.QueenUndone, feet + new Vector3(0, 0.8f, 0), new BossContext { Size = 34, Big = true });
                        for (int i = 0; i < 12; i++)
                        {
                            var way = Quaternion.Euler(0, 0, i * 30 + Random.Range(-12f, 12f)) * Vector3.right;
                            Bits(feet + way * 0.5f + new Vector3(0, 0.6f, 0), way + Vector3.up * 0.8f, i % 2 == 0 ? CrystalPink : CrystalBlue, 2);
                        }
                        if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.25f);
                        Hear(Sound.Break, feet, 1);
                        Hear(Sound.Ice, feet, 0.9f);
                    }
                    if (!body.EntersAgain && Reached(CrystalQueenArt.EnterCrown))
                    {
                        AddFlash(feet + new Vector3(0, 2.3f, 0), 1.6f, PrismWhite, FlashKind.Impact);
                        Hear(Sound.Hiss, feet, 0.9f);
                        Hear(Sound.Nova, feet, 0.6f);
                    }
                    break;

                case BossEntrance.Ambush:
                    // Sand trickling down into its pit; the jaws flick sand out twice; it bursts up out of the sand,
                    // shakes it off and snaps its jaws (AntlionArt.Enter).
                    if (frame < AntlionArt.EnterBurst && puff)
                    {
                        body.DustAt = Time.time + 0.12f;
                        var from = feet + (Vector3)(Random.insideUnitCircle.normalized * 1.6f);
                        Bits(from, feet - from, SandColor, 1);
                    }
                    foreach (int flick in new[] { AntlionArt.EnterFlick, AntlionArt.EnterFlick + 6 })
                        if (Reached(flick))
                        {
                            Bits(feet + new Vector3(0, 0.4f, 0), Vector3.up + new Vector3(Random.Range(-0.6f, 0.6f), 0, 0), SandColor, 6);
                            Hear(Sound.Dig, feet, 0.8f);
                        }
                    if (Reached(AntlionArt.EnterBurst - 4) && Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.12f);
                    if (Reached(AntlionArt.EnterBurst))
                    {
                        AddFlash(feet, 3f, SandColor, FlashKind.Burst);
                        for (int i = 0; i < 10; i++)
                        {
                            var way = Quaternion.Euler(0, 0, i * 36 + Random.Range(-12f, 12f)) * Vector3.right;
                            Bits(feet + way * 0.5f, way + Vector3.up, SandColor, 2);
                        }
                        Thud(body, 0.08f, 0.7f);
                        Hear(Sound.Break, feet, 0.8f);
                        HearRoar(body.Id, feet, 0.8f);
                    }
                    if (!body.EntersAgain && Reached(AntlionArt.EnterSnap))
                    {
                        AddFlash(feet + new Vector3(0, 0.3f, 0), 1.2f, Color.white, FlashKind.Impact);
                        Hear(Sound.Bite, feet, 1);
                    }
                    break;

                case BossEntrance.Surface:
                    // Bubbles rising through the still water of its hall; the head breaks the surface and looks about;
                    // it bursts up out of the water with its frills flared and roars (SerpentArt.Enter).
                    if (frame < SerpentArt.EnterBurst && puff)
                    {
                        body.DustAt = Time.time + 0.14f;
                        Bits(feet + (Vector3)(Random.insideUnitCircle * 1.2f), Vector3.up * 0.6f, TideColor, 1);
                    }
                    if (Reached(SerpentArt.EnterPeek))
                    {
                        Bits(feet + new Vector3(0, 0.6f, 0), Vector3.up, TideColor, 5);
                        Hear(Sound.Splash, feet, 0.7f);
                    }
                    if (Reached(SerpentArt.EnterBurst - 5) && Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.12f);
                    if (Reached(SerpentArt.EnterBurst))
                    {
                        AddFlash(feet, 3f, TideColor, FlashKind.Burst);
                        AddBossFx(BossFx.Geyser, feet, new BossContext { Ramp = FxRamp.Cold, Size = 1.6f * Ppu, Big = true, Seed = 17 });
                        Thud(body, 0.08f, 0.6f);
                        Hear(Sound.Splash, feet, 1);
                        Hear(Sound.Water, feet, 0.8f);
                    }
                    if (!body.EntersAgain && Reached(SerpentArt.EnterRoar))
                    {
                        AddFlash(feet + new Vector3(0, 2f, 0), 1.6f, TideColor, FlashKind.Ring);
                        HearRoar(body.Id, feet, 1);
                    }
                    break;

                case BossEntrance.Rift:
                    // The altar's floor tearing open: the void seeping up, the floor trembling; the crown rises out of
                    // the rift and the eyes light; he is drawn up out of it with his cape spread and roars
                    // (VoidLordArt.Enter).
                    if (frame < VoidLordArt.EnterBurst && puff)
                    {
                        body.DustAt = Time.time + 0.12f;
                        if (frame < 2 || frame >= VoidLordArt.EnterEyes) Chips(feet + (Vector3)(Random.insideUnitCircle * 1.1f), Vector3.up, FxRamp.Violet, 1, 14, 40);
                        else
                        {
                            // Drawn in from all round it, a ring of them that closes on the rift where he will come up.
                            float closes = Mathf.Clamp01((frame - 2) / (float)(VoidLordArt.EnterCrown - 2)), turn = Random.value * 90;
                            for (int k = 0; k < 4; k++)
                            {
                                float a = (turn + k * 90) * Mathf.Deg2Rad;
                                var out_ = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.7f, 0) * Mathf.Lerp(2.2f, 0.9f, closes);
                                Chips(feet + out_, -out_, (k & 1) == 0 ? FxRamp.Violet : FxRamp.Cold, 1, 12, 12);
                            }
                        }
                        if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.02f + 0.04f * frame / VoidLordArt.EnterBurst);
                    }
                    if (Reached(2)) Hear(Sound.Door, feet, 0.6f);
                    if (Reached(VoidLordArt.EnterCrown)) Hear(Sound.Ice, feet, 0.6f);
                    if (Reached(VoidLordArt.EnterEyes))
                    {
                        AddFlash(feet + new Vector3(0, 1.2f, 0), 1f, VoidLordColor, FlashKind.Ring);
                        Hear(Sound.Wake, feet, 0.8f);
                    }
                    if (Reached(VoidLordArt.EnterBurst))
                    {
                        // Its light behind him, so he is what is seen; before him no more than a thin ring going out.
                        int lit = _flashes.Count;
                        AddFlash(feet, 3f, VoidLordColor, FlashKind.Burst);
                        if (_flashes.Count > lit) _flashes[lit].Renderer.sortingOrder = body.Shape.sortingOrder - 2;
                        AddFlash(feet, 1.8f, VoidLordColor, FlashKind.Ring);
                        AddBossFx(BossFx.Horizon, feet, new BossContext { Ramp = FxRamp.Violet, Size = 2.2f * Ppu, Inner = 0.8f * Ppu, Seed = 23 });
                        Thud(body, 0.08f, 0.6f);
                        Hear(Sound.Nova, feet, 1);
                    }
                    if (!body.EntersAgain && Reached(VoidLordArt.EnterRoar))
                    {
                        AddFlash(feet + new Vector3(0, 2.2f, 0), 1.6f, VoidLordColor, FlashKind.Ring);
                        HearRoar(body.Id, feet, 1);
                    }
                    break;

                case BossEntrance.Manifest:
                    // Mist creeping over the chapel floor round the crown lying there; the crown stirs with a ring of
                    // metal and rises; lightning strikes it out of the dark; the body gathers under it, the eyes light,
                    // and it spreads its arms with a roar (CrownWraithArt.Enter).
                    if (frame < CrownWraithArt.EnterStrike && puff)
                    {
                        body.DustAt = Time.time + 0.14f;
                        Chips(feet + (Vector3)(Random.insideUnitCircle * 1.3f), Vector3.up * 0.3f, FxRamp.Spirit, 1, 10, 80);
                    }
                    if (Reached(2)) Hear(Sound.Hammer, feet, 0.4f);
                    if (Reached(CrownWraithArt.EnterLift))
                    {
                        Hear(Sound.Wake, feet, 0.6f);
                        Bits(feet + new Vector3(0, 0.4f, 0), Vector3.up, WraithBolt, 3);
                    }
                    if (Reached(CrownWraithArt.EnterStrike))
                    {
                        // The bolt out of the dark onto the crown.
                        AddBossFx(BossFx.Thunder, feet + new Vector3(0, 2.4f, 0), new BossContext { Ramp = FxRamp.Bolt, Size = 1.4f * Ppu, Big = true, Seed = 23 });
                        AddFlash(feet + new Vector3(0, 2.4f, 0), 3f, WraithBolt, FlashKind.Burst);
                        ScreenFlash(new Color(1, 0.97f, 0.85f, 0.3f), 0.12f);
                        if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.2f);
                        Hear(Sound.Thunder, feet, 1);
                    }
                    if (frame > CrownWraithArt.EnterStrike && frame < CrownWraithArt.EnterEyes && puff)
                    {
                        // Mist drawn up into the body as it gathers.
                        body.DustAt = Time.time + 0.08f;
                        Chips(feet + (Vector3)(Random.insideUnitCircle * 1.6f), Vector3.up, FxRamp.Spirit, 2, 20, 40);
                    }
                    if (Reached(CrownWraithArt.EnterEyes)) AddFlash(feet + new Vector3(0, 2.3f, 0), 0.8f, WraithBolt, FlashKind.Impact);
                    if (!body.EntersAgain && Reached(CrownWraithArt.EnterRoar))
                    {
                        AddFlash(feet + new Vector3(0, 2f, 0), 1.8f, WraithSoul, FlashKind.Ring);
                        HearRoar("crown_wraith", feet, 1);
                        Hear(Sound.Zap, feet, 0.8f);
                    }
                    break;

                case BossEntrance.Erupt:
                    LavaTitanEntrance(body, frame, Reached, puff);
                    break;

                case BossEntrance.Stride:
                    // Up off its knee with a scrape; each stride a thud; the hammer comes down like a wall.
                    if (Reached(2)) Hear(Sound.Heavy, feet, 0.7f);
                    if (Reached(KnightArt.EnterStood)) Thud(body, 0.06f, 0.6f);
                    for (int f = KnightArt.EnterStood + 1; f <= frame; f++)
                        if (KnightArt.EnterStep(f) && Reached(f)) Thud(body, 0.09f, 0.7f);
                    int strike = KnightArt.StrikeFrame(KnightPose.Enter);
                    if (!body.EntersAgain && Reached(strike - 4)) Hear(Sound.Heavy, feet, 1);
                    if (!body.EntersAgain && Reached(strike))
                    {
                        var at = feet + new Vector3(0, -0.5f, 0);
                        Impact(at, 1);
                        Cracks(at, 3f, 8);
                        Hear(Sound.Boom, feet, 1);
                        Hear(Sound.Thump, feet, 1);
                    }
                    break;
            }
        }

        // The entrance of a boss with no motion of its own: it stirs out of the dim it slept in, with a ring of its
        // sort's colour as it wakes and a burst as the fight starts, and what its sort of appearing brings.
        void CommonEntrance(Body body, EntityView view, float since)
        {
            var feet = body.Position;
            float progress = Mathf.Clamp01(since / body.EnterSeconds);
            int step = progress < 0.05f ? 0 : progress < 0.55f ? 1 : progress < 0.9f ? 2 : 3;
            bool Reached(int at) => body.EnterCue < at && step >= at;
            var appearance = view.Boss.Arena?.Appearance ?? BossAppearance.Wait;
            var color = appearance switch
            {
                BossAppearance.Summon => SummonColor,
                BossAppearance.Descend => SilkColor,
                BossAppearance.March => WindupColor,
                _ => DustColor,
            };
            // It rises a little and settles: a slow swell, then a start as it wakes fully.
            float swell = 1 + 0.06f * Mathf.Sin(progress * Mathf.PI) + (step >= 2 ? 0.04f * Mathf.Sin(Time.time * 26) * (1 - progress) : 0);
            body.Shape.transform.localScale *= swell;
            body.Glow.transform.localScale = body.Shape.transform.localScale;
            if (Reached(1))
            {
                AddFlash(feet, body.Diameter * 1.6f, color, FlashKind.Ring);
                switch (appearance)
                {
                    case BossAppearance.Lurk:
                        // Up out of the floor, the water or the sand: it is thrown off.
                        for (int i = 0; i < 6; i++) Bits(feet + (Vector3)(Random.insideUnitCircle * body.Diameter * 0.5f), Random.insideUnitCircle, DustColor, 1);
                        Hear(Sound.Dig, feet, 0.8f);
                        break;
                    case BossAppearance.Summon:
                        AddFlash(feet, body.Diameter * 1.3f, color, FlashKind.Vortex);
                        HearNova(feet, 0.7f, Recordings.SpellOfBoss(body.Id));
                        break;
                    case BossAppearance.March:
                        Thud(body, 0.08f, 0.7f);
                        break;
                    case BossAppearance.Descend:
                        Thud(body, 0.1f, 0.7f);
                        break;
                    default:
                        // Stone waking: grit falling from it.
                        for (int i = 0; i < 4; i++) Bits(feet + new Vector3(Random.Range(-0.5f, 0.5f), 1, 0), Vector3.down * 0.4f, DustColor, 1);
                        Hear(Sound.Break, feet, 0.5f);
                        break;
                }
            }
            if (Reached(2))
            {
                HearRoar(body.Id, feet, 0.8f);
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.15f);
                AddFlash(feet, body.Diameter * 2f, color, FlashKind.Ring);
            }
            if (Reached(3)) AddFlash(feet, body.Diameter, Color.white, FlashKind.Burst);
            body.EnterCue = step;
        }
    }
}
