using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // The journal's 도감 (Codex, Core/Codex): what there is to fight and to find, read from the sheets.
    //  - 몬스터 and 보스: every one by where it lives, a dark silhouette with a question mark until it has been felled once.
    //    Its page: the picture, level and numbers, where it is met, the elements (what it hits with, is weak to and
    //    resists; "?" until it has been felled once, Docs/ElementRework.md 4.3절), how to fight it, and what it drops.
    //  - 아이템: every piece of gear, rune, potion and material, looked up by name and narrowed by buttons (a phone need not
    //    type). Its page: what it is, where it comes from, what it is for.
    // A row that names something turns to its page (a drop to the item, the item's source back to the monster), and [뒤로]
    // returns to where the press was, scrolled as it was.
    sealed partial class InventoryWindow
    {
        internal enum CodexTab
        {
            Monsters,
            Bosses,
            Items,
        }

        internal static readonly string[] CodexTabNames = { "몬스터", "보스", "아이템" };

        // Where the reader is, kept to come back to.
        struct CodexSpot
        {
            public CodexTab Tab;
            public CodexRef Page;
            public CodexFilter Filter;
            public int Most;
            public float Scroll;
        }

        internal const string CodexSearchControl = "도감 찾기";
        const int CodexSearchMost = 20;
        const int CodexListStep = 60;
        // A section longer than this is cut to CodexCut lines with a button for the rest.
        const int CodexLong = 9;
        const int CodexCut = 6;

        CodexSpot _codexAt = new CodexSpot { Most = CodexListStep };
        readonly Stack<CodexSpot> _codexBack = new Stack<CodexSpot>();
        // Whether the narrower filters show; null until pressed: open on a PC, folded on a touch screen and a low window.
        bool? _codexNarrow;
        // The sections of the page shown that are opened in full, by title.
        readonly HashSet<string> _codexWhole = new HashSet<string>();
        // What the page shown says, worked out once as it is opened.
        CodexRef _codexRead;
        Codex _codexReadOf;
        IReadOnlyList<CodexSection> _codexSections = Array.Empty<CodexSection>();
        List<CodexItem> _codexFound;
        (Codex Of, CodexFilter Filter) _codexFoundFor;

        internal string CodexTabName => CodexTabNames[(int)_codexAt.Tab];
        internal string CodexPage => _codexAt.Page.Id ?? "";
        internal string CodexWords => _codexAt.Filter.Search ?? "";
        // How many the list shows after the words and the filters.
        internal int CodexListed { get; private set; }

        // ---- Turning the pages ----

        void CodexGo(CodexSpot to, bool back = false)
        {
            if (!back)
            {
                var here = _codexAt;
                here.Scroll = _journalScroll[(int)JournalSection.Bestiary].y;
                _codexBack.Push(here);
            }
            _codexAt = to;
            _codexWhole.Clear();
            _journalScroll[(int)JournalSection.Bestiary].y = back ? to.Scroll : 0;
            GUIUtility.keyboardControl = 0;
        }

        void CodexOpen(CodexRef page)
        {
            var to = _codexAt;
            to.Tab = page.IsItem ? CodexTab.Items : page.Kind == CodexKind.Boss ? CodexTab.Bosses : CodexTab.Monsters;
            to.Page = page;
            CodexGo(to);
        }

        // The journal on one of the codex's lists (Monsters, Bosses, Items) or on a page (Monster:slime, Gear:copper_sword, as
        // CodexRef writes it), for the playtests. False when there is none such.
        internal bool ShowCodex(string what)
        {
            string[] parts = what.Split(':');
            var to = new CodexSpot { Most = CodexListStep };
            if (parts.Length == 1)
            {
                if (!Enum.TryParse(parts[0], true, out CodexTab tab)) return false;
                to.Tab = tab;
            }
            else
            {
                if (!Enum.TryParse(parts[0], true, out CodexKind kind)) return false;
                var page = new CodexRef(kind, parts[1]);
                if (!_client.Codex.Has(page)) return false;
                to.Page = page;
                to.Tab = page.IsItem ? CodexTab.Items : kind == CodexKind.Boss ? CodexTab.Bosses : CodexTab.Monsters;
            }
            CodexGo(to);
            _codexBack.Clear();
            ShowJournal(JournalSection.Bestiary);
            return true;
        }

        void CodexTurn(CodexLine line)
        {
            if (!line.Page.IsNone) CodexOpen(line.Page);
            else if (line.Filter is CodexFilter filter) CodexGo(new CodexSpot { Tab = CodexTab.Items, Filter = filter, Most = CodexListStep });
        }

        // The list again with a changed filter, from its top.
        void CodexFilterBy(CodexFilter filter)
        {
            _codexAt.Filter = filter;
            _codexAt.Most = CodexListStep;
            _journalScroll[(int)JournalSection.Bestiary].y = 0;
        }

        int TimesFelled(CodexRef page) =>
            _client.Records.TryGetValue((page.Kind == CodexKind.Boss ? RecordKind.Boss : RecordKind.Kill, page.Id), out int count) ? count : 0;

        // Whether this hero has held it; null for what is not written down (runes, potions, most materials).
        bool? Held(CodexItem item)
        {
            if (item.Gear != null) return _client.Records.ContainsKey((RecordKind.Gear, item.Gear.Id));
            if (item.Material != null && CodexKept.Contains(item.Material.Id)) return _client.Records.ContainsKey((RecordKind.Found, item.Material.Id));
            return null;
        }

        HashSet<string> _codexKept;
        HashSet<string> CodexKept => _codexKept ??= new HashSet<string>(_client.RecordEntries(RecordGroup.Fish).Concat(_client.RecordEntries(RecordGroup.Crops)).Select(e => e.Id));

        (int Found, int All) CodexCount(CodexTab tab)
        {
            var codex = _client.Codex;
            if (tab == CodexTab.Monsters) return (codex.Monsters.Count(m => TimesFelled(CodexRef.Of(m)) > 0), codex.Monsters.Count);
            if (tab == CodexTab.Bosses) return (codex.Bosses.Count(b => TimesFelled(CodexRef.Of(b)) > 0), codex.Bosses.Count);
            int found = 0, all = 0;
            foreach (var item in codex.Items)
            {
                if (!(Held(item) is bool held)) continue;
                all++;
                if (held) found++;
            }
            return (found, all);
        }

        // ---- The page ----

        void DrawBestiaryPage()
        {
            var codex = _client.Codex;
            CodexTabs();
            if (!_codexAt.Page.IsNone && codex.Has(_codexAt.Page))
            {
                DrawCodexEntry(codex, _codexAt.Page);
                return;
            }
            CodexSearchRow();
            if (_codexAt.Tab == CodexTab.Items) DrawCodexItems(codex);
            else DrawCodexFoes(codex);
        }

        void CodexTabs()
        {
            float height = GrowthButton;
            var strip = Room(height + 6);
            float width = (strip.width - 8) / CodexTabNames.Length;
            Ui.Row("도감 묶음");
            for (int i = 0; i < CodexTabNames.Length; i++)
            {
                var tab = (CodexTab)i;
                var (found, all) = CodexCount(tab);
                bool open = tab == _codexAt.Tab;
                string label = width >= 96 ? $"{CodexTabNames[i]} {found}/{all}" : CodexTabNames[i];
                // The open one again leaves a page for its list.
                if (Ui.Button(new Rect(strip.x + i * (width + 4), strip.y, width, height), label, CodexTabNames[i], open ? Ui.Look.Primary : Ui.Look.Normal) && (!open || !_codexAt.Page.IsNone))
                    _journalAfter = () =>
                    {
                        string words = CodexWords;
                        CodexGo(new CodexSpot { Tab = tab, Filter = new CodexFilter { Search = words }, Most = CodexListStep });
                        _codexBack.Clear();
                    };
            }
        }

        // The words looked for, in any of the three lists. On a PC's browser the page's own text box takes them, on a phone
        // its keyboard (WebText), so Korean can be typed on both.
        void CodexSearchRow()
        {
            float height = GrowthButton;
            var row = Room(height + 6);
            bool any = CodexWords.Length > 0;
            bool returns = _codexBack.Count > 0;
            float x = row.x;
            Ui.Row("도감 찾기 줄");
            if (returns)
            {
                if (Ui.Button(new Rect(x, row.y, 52, height), "뒤로")) _journalAfter = () => CodexGo(_codexBack.Pop(), back: true);
                x += 58;
            }
            Write(new Rect(x, row.y, 30, height), "찾기", InkDark);
            x += 32;
            float end = row.xMax - (any ? 56 : 0);
            // As tall as the buttons for a finger.
            float tall = Controls.UsingTouch ? height : 26;
            var field = new Rect(x, row.y + (height - tall) / 2, Mathf.Min(260, end - x), tall);
            string typed = TitleDraw.Field(field, CodexWords, CodexSearchMost, CodexSearchControl);
            if (GUI.GetNameOfFocusedControl() == CodexSearchControl && Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            {
                GUIUtility.keyboardControl = 0;
                Event.current.Use();
            }
            if (WebText.Submitted(CodexSearchControl)) GUIUtility.keyboardControl = 0;
            // After the pass: the rows under it would no longer be the ones laid out.
            if (typed != CodexWords)
                _journalAfter = () =>
                {
                    var filter = _codexAt.Filter;
                    filter.Search = typed;
                    CodexFilterBy(filter);
                };
            if (any && Ui.Button(new Rect(field.xMax + 4, row.y, 52, height), "지움", "찾기 지움"))
                _journalAfter = () =>
                {
                    var filter = _codexAt.Filter;
                    filter.Search = "";
                    GUIUtility.keyboardControl = 0;
                    CodexFilterBy(filter);
                };
        }

        // ---- The lists ----

        // Cards side by side, as many as fit: a picture, a name and a line under it.
        sealed class CodexCard
        {
            public CodexRef Page;
            public string Name;
            public string Under;
            public Sprite Picture;
            public bool Known = true;
            public Color Ink = InkDark;
            public string Corner = "";
            public Color? Frame;
        }

        const float CodexCardHeight = 52;

        void CodexCards(List<CodexCard> cards)
        {
            int columns = Mathf.Max(1, Mathf.FloorToInt((_textWidth + 6) / (Controls.UsingTouch ? 146 : 166)));
            float width = (_textWidth - 6 * (columns - 1)) / columns;
            var grid = Room((cards.Count + columns - 1) / columns * (CodexCardHeight + 4) + 2);
            var e = Event.current;
            Ui.Row("도감");
            for (int i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                var r = new Rect(grid.x + i % columns * (width + 6), grid.y + i / columns * (CodexCardHeight + 4), width, CodexCardHeight);
                if (e.type == EventType.Repaint)
                {
                    bool hover = r.Contains(e.mousePosition) && (!Controls.UsingTouch || Ui.Held);
                    Fill(r, new Color(0.62f, 0.44f, 0.22f, hover ? 0.24f : 0.1f));
                    var slot = new Rect(r.x + 3, r.y + 3, CodexCardHeight - 6, CodexCardHeight - 6);
                    UiSkin.SlotFrame(slot, card.Frame);
                    CodexPicture(new Rect(slot.x + 5, slot.y + 5, slot.width - 10, slot.height - 10), card.Picture, card.Known);
                    if (!card.Known) Write(slot, "?", new Color(0.95f, 0.85f, 0.6f), 12, TextAnchor.MiddleCenter, shadow: true);
                    if (card.Corner.Length > 0) Write(new Rect(slot.x, slot.yMax - 15, slot.width - 3, 13), card.Corner, Ink, 12, TextAnchor.LowerRight, shadow: true);
                    float left = slot.xMax + 6, across = r.xMax - slot.xMax - 9;
                    float name = Mathf.Min(32, TextHeight(card.Name, across));
                    float under = card.Under.Length > 0 && name < 24 ? Mathf.Min(CodexCardHeight - 6 - name, TextHeight(card.Under, across)) : card.Under.Length > 0 ? 15 : 0;
                    float y = r.y + Mathf.Max(1, (CodexCardHeight - name - under) / 2);
                    Write(new Rect(left, y, across, name), card.Name, card.Ink, align: TextAnchor.UpperLeft, wrap: true);
                    if (under > 0) Write(new Rect(left, y + name, across, under), card.Under, InkFaint, align: TextAnchor.UpperLeft, wrap: name < 24);
                }
                if (Ui.Invisible(r, card.Name))
                {
                    var page = card.Page;
                    _journalAfter = () => CodexOpen(page);
                }
            }
        }

        static void CodexPicture(Rect area, Sprite sprite, bool known) => FitSprite(area, sprite, known ? Color.white : new Color(0.08f, 0.06f, 0.05f, 0.92f));

        void CodexNothing()
        {
            PageLine("찾는 것이 없다. 글자를 줄이거나 거르기를 풀어 본다.", InkFaint);
            if (WrapButton("모두 보기", 100)) _journalAfter = () => CodexFilterBy(default);
        }

        void DrawCodexFoes(Codex codex)
        {
            string words = CodexSearch.Normal(CodexWords);
            bool Wanted(string name) => words.Length == 0 || CodexSearch.Rank(name, words) >= 0;
            if (_codexAt.Tab == CodexTab.Bosses)
            {
                var bosses = codex.Bosses.Where(b => Wanted(b.Name)).ToList();
                CodexListed = bosses.Count;
                if (bosses.Count == 0) CodexNothing();
                else CodexCards(bosses.Select(b => Foe(CodexRef.Of(b), b.Name, $"Lv {b.Level}")).ToList());
                return;
            }
            int felled = Records.Progress(RecordGroup.Felled, _client.Records, Array.Empty<(RecordKind, string, string)>());
            PageLine($"잡은 몬스터 모두 {felled}마리 · 한 번 잡으면 약점과 저항이 적힌다", InkFaint);
            var shown = codex.Monsters.Where(m => Wanted(m.Name)).ToList();
            CodexListed = shown.Count;
            if (shown.Count == 0) CodexNothing();
            foreach (var home in shown.GroupBy(m => codex.HomeOf(m)))
            {
                PageHeading(home.Key);
                CodexCards(home.Select(m => Foe(CodexRef.Of(m), m.Name, $"Lv {m.Level}")).ToList());
            }
        }

        CodexCard Foe(CodexRef page, string name, string under)
        {
            int felled = TimesFelled(page);
            return new CodexCard
            {
                Page = page, Name = name, Under = under, Picture = CodexSprite(page), Known = felled > 0,
                Corner = felled > 999 ? "999+" : felled > 0 ? felled.ToString() : "",
                Frame = felled > 0 ? new Color(0.75f, 0.62f, 0.4f) : (Color?)null,
            };
        }

        // Ink for a grade on the parchment: the grade's colour, darkened to be read there.
        static Color InkOf(CodexGrade grade) => grade switch
        {
            CodexGrade.Legendary => new Color(0.66f, 0.3f, 0.02f),
            CodexGrade.Unique => new Color(0.45f, 0.16f, 0.58f),
            CodexGrade.Set => new Color(0.12f, 0.42f, 0.2f),
            _ => InkDark,
        };

        static string UnderOf(CodexItem item)
        {
            string kind = item.Group.Length > 0 ? item.Group : Codex.CategoryName(item.Category);
            string level = item.Level > 0 ? $" · Lv {item.Level}" : "";
            return kind + level + (item.Grade > CodexGrade.Ordinary ? $" · {Codex.GradeName(item.Grade)}" : "");
        }

        void DrawCodexItems(Codex codex)
        {
            CodexFilters(codex);
            var filter = _codexAt.Filter;
            if (_codexFound == null || _codexFoundFor.Of != codex || !_codexFoundFor.Filter.Equals(filter))
            {
                _codexFound = codex.Find(filter);
                _codexFoundFor = (codex, filter);
            }
            var found = _codexFound;
            CodexListed = found.Count;
            if (found.Count == 0)
            {
                CodexNothing();
                return;
            }
            PageLine($"{found.Count}가지 · 누르면 얻는 곳과 쓰는 곳이 나온다", InkFaint);
            CodexCards(found.Take(_codexAt.Most).Select(item => new CodexCard
            {
                Page = item.Page, Name = item.Name, Under = UnderOf(item), Picture = CodexSprite(item.Page), Ink = InkOf(item.Grade),
                Frame = Held(item) == true ? UiSkin.Gold : (Color?)null,
            }).ToList());
            int left = found.Count - _codexAt.Most;
            if (left > 0 && WrapButton($"더 보기 ({left}가지 더)", Mathf.Min(200, _textWidth))) _journalAfter = () => _codexAt.Most += CodexListStep;
        }

        // The buttons that narrow the list: the kinds always, then the part or weapon kind, the step and the grade.
        void CodexFilters(Codex codex)
        {
            var filter = _codexAt.Filter;
            var kinds = ((CodexCategory[])Enum.GetValues(typeof(CodexCategory))).Where(c => c == CodexCategory.All || codex.Items.Any(i => i.Category == c)).ToList();
            CodexChoices("종류", kinds.Select(c => (Codex.CategoryName(c), c == filter.Category, (Func<CodexFilter, CodexFilter>)(f =>
            {
                f.Category = c;
                f.Group = null;
                // A material has no step and no grade: kept, they would leave nothing.
                if (c >= CodexCategory.Crop) f.Band = 0;
                if (c >= CodexCategory.Tool) f.Grade = CodexGrade.Any;
                return f;
            }))).ToList());

            var groups = codex.Groups(filter.Category);
            bool steps = filter.Category < CodexCategory.Crop, grades = filter.Category < CodexCategory.Tool;
            if (groups.Count < 2 && !steps && !grades) return;
            bool open = _codexNarrow ?? (!Controls.UsingTouch && !Ui.Short);
            string on = string.Join(" · ", new[] { filter.Group, filter.Band > 0 ? DamageBands.BandNames[filter.Band - 1] + " 단계" : null, filter.Grade != CodexGrade.Any ? Codex.GradeName(filter.Grade) : null }.Where(t => t != null));
            var fold = Room(GrowthButton + 4);
            Ui.Row("도감 거르기");
            string label = (open ? "거르기 접기" : "더 거르기") + (on.Length > 0 ? $": {on}" : "");
            if (Ui.Button(new Rect(fold.x, fold.y, Mathf.Min(fold.width, on.Length > 0 ? 240 : 110), GrowthButton), label, open ? "거르기 접기" : "더 거르기")) _journalAfter = () => _codexNarrow = !open;
            if (!open) return;
            if (groups.Count > 1)
                CodexChoices(filter.Category == CodexCategory.Weapon ? "무기 종류" : "부위", new[] { (string)null }.Concat(groups).Select(g => (g ?? "전체", g == filter.Group, (Func<CodexFilter, CodexFilter>)(f =>
                {
                    f.Group = g;
                    return f;
                }))).ToList());
            if (steps)
                CodexChoices("단계", Enumerable.Range(0, DamageBands.BandNames.Length + 1).Where(b => b == 0 || codex.Items.Any(i => i.Band == b)).Select(b => (b == 0 ? "전체" : DamageBands.BandNames[b - 1], b == filter.Band, (Func<CodexFilter, CodexFilter>)(f =>
                {
                    f.Band = b;
                    return f;
                }))).ToList());
            if (grades)
                CodexChoices("등급", ((CodexGrade[])Enum.GetValues(typeof(CodexGrade))).Select(g => (Codex.GradeName(g), g == filter.Grade, (Func<CodexFilter, CodexFilter>)(f =>
                {
                    f.Grade = g;
                    return f;
                }))).ToList());
        }

        // A row of choices under a small name, broken over as many lines as the width needs.
        void CodexChoices(string title, List<(string Label, bool On, Func<CodexFilter, CodexFilter> Change)> choices)
        {
            const float head = 58;
            float height = Controls.UsingTouch ? 36 : 26;
            var style = GUI.skin.button;
            var at = new List<Rect>();
            float x = head, y = 0;
            foreach (var (label, _, _) in choices)
            {
                float width = Mathf.Max(Controls.UsingTouch ? 44 : 36, Mathf.Ceil(Ui.TextWidth(style, label)) + 16);
                if (x > head && x + width > _textWidth)
                {
                    x = head;
                    y += height + 4;
                }
                at.Add(new Rect(x, y, width, height));
                x += width + 4;
            }
            var area = Room(y + height + 6);
            Write(new Rect(area.x + 2, area.y, head - 4, height), title, InkFaint);
            Ui.Row("도감 " + title);
            for (int i = 0; i < choices.Count; i++)
            {
                var (label, on, change) = choices[i];
                var r = at[i];
                r.position += area.position;
                if (Ui.Button(r, label, on ? Ui.Look.Primary : Ui.Look.Normal) && !on) _journalAfter = () => CodexFilterBy(change(_codexAt.Filter));
            }
        }

        // ---- One page ----

        void DrawCodexEntry(Codex codex, CodexRef page)
        {
            if (_codexRead != page || _codexReadOf != codex)
            {
                _codexRead = page;
                _codexReadOf = codex;
                _codexSections = page.IsItem ? codex.Sources(page).Concat(codex.Uses(page)).ToList() : codex.Drops(page).ToList();
            }
            var bar = Room(GrowthButton + 6);
            Ui.Row("도감 쪽");
            if (Ui.Button(new Rect(bar.x, bar.y, 72, GrowthButton), "뒤로"))
                _journalAfter = () =>
                {
                    if (_codexBack.Count > 0) CodexGo(_codexBack.Pop(), back: true);
                    else _codexAt.Page = default;
                };
            if (page.IsItem) CodexItemHead(codex.Item(page), codex.About(page));
            else CodexFoePage(codex, page);
            Ui.Row("도감 줄");
            foreach (var section in _codexSections) CodexSectionRows(section);
            if (page.IsItem && codex.Sources(page).Count == 0) PageLine("지금은 나오는 곳이 없다.", InkRed);
        }

        // The card at the top: the picture large, the name and what is said of it.
        void CodexHead(Sprite picture, bool known, string name, Color ink, List<(string Text, Color Color)> lines)
        {
            float box = _textWidth >= 420 ? 88 : 64;
            float textWidth = _textWidth - box - 32;
            float title = TextHeight(name, textWidth);
            float height = Mathf.Max(20 + title + 2 + lines.Sum(l => TextHeight(l.Text, textWidth) + 2), box + 20);
            var r = Room(height + 8);
            r.height = height;
            if (Event.current.type == EventType.Repaint)
            {
                UiSkin.Card(r);
                var well = new Rect(r.x + 10, r.y + 10, box, box);
                UiSkin.Inset(well);
                CodexPicture(new Rect(well.x + 6, well.y + 6, box - 12, box - 12), picture, known);
            }
            float x = r.x + box + 22, y = r.y + 10;
            Write(new Rect(x, y, textWidth, title), name, ink, align: TextAnchor.UpperLeft, wrap: true);
            y += title + 2;
            foreach (var (text, color) in lines)
            {
                float h = TextHeight(text, textWidth);
                Write(new Rect(x, y, textWidth, h), text, color, align: TextAnchor.UpperLeft, wrap: true);
                y += h + 2;
            }
        }

        void CodexItemHead(CodexItem item, IReadOnlyList<string> about)
        {
            var lines = new List<(string, Color)> { (UnderOf(item), new Color(0.75f, 0.68f, 0.55f)) };
            lines.AddRange(about.Select(a => (a, Ink)));
            if (Held(item) is bool held) lines.Add(held ? ("가져 본 적이 있다", new Color(0.55f, 0.85f, 0.45f)) : ("아직 가져 본 적이 없다", new Color(0.75f, 0.68f, 0.55f)));
            var ink = item.Grade == CodexGrade.Legendary ? Palette.Of(Rarity.Legendary) : item.Grade == CodexGrade.Unique ? Palette.Of(Rarity.Epic) : item.Grade == CodexGrade.Set ? Palette.Of(Rarity.Uncommon) : UiSkin.Gold;
            CodexHead(CodexSprite(item.Page), true, item.Name, ink, lines);
        }

        void CodexFoePage(Codex codex, CodexRef page)
        {
            int felled = TimesFelled(page);
            bool known = felled > 0;
            var faint = new Color(0.75f, 0.68f, 0.55f);
            var lines = new List<(string, Color)>();
            string name;
            var boss = codex.Boss(page.Id);
            var monster = page.Kind == CodexKind.Monster ? codex.Monster(page.Id) : null;
            if (monster != null)
            {
                name = monster.Name;
                string role = Codex.RoleName(monster.Role);
                lines.Add(($"Lv {monster.Level} · 생명력 {monster.Health} · 피해 {monster.Damage}", Ink));
                if (role.Length > 0) lines.Add(($"{role} 몬스터", Ink));
                lines.Add((known ? $"잡은 수 {felled}" : "아직 잡지 못했다", faint));
            }
            else
            {
                name = boss.Name;
                lines.Add(($"권장 Lv {boss.Level} · 생명력 {boss.Health}" + (boss.PhaseCount > 1 ? $" · {boss.PhaseCount}단계" : ""), Ink));
                lines.Add((known ? $"쓰러뜨린 수 {felled}" : "아직 쓰러뜨리지 못했다", faint));
                if (_client.HintsOf(page.Id) is BossHints hints && _client.ClueOf(page.Id) is BossClue clue && clue.Open) lines.Add(($"깨우는 법: {hints.Known}", Ink));
            }
            CodexHead(CodexSprite(page), known, name, UiSkin.Gold, lines);

            PageHeading("속성");
            CodexElements(codex, page);

            Ui.Row("도감 줄");
            var where = codex.Where(page);
            if (where.Count > 0) CodexSectionRows(new CodexSection("나오는 곳", where, ""));
            CodexSectionRows(new CodexSection("공략", codex.Tactics(page), ""));
            if (boss != null && known && codex.CalledBy(boss) is var calls && calls.Count > 0) CodexSectionRows(new CodexSection("다시 부르는 물건", calls, ""));
        }

        static readonly Color ElementPlate = new Color(0.17f, 0.12f, 0.08f, 0.92f);

        // A plate for each element there is (World.ElementOrder, however many), its glyph, its name and whether the foe is weak
        // to it or resists it, and over them what the foe itself hits with. "?" for an element not yet seen to strike it; once
        // it has been felled all are told (Records.ElementsKnown).
        void CodexElements(Codex codex, CodexRef page)
        {
            var element = codex.ElementOf(page);
            var found = codex.ElementsKnown(page, _client.Records);
            PageLine($"공격 속성: {(element == SkillTag.None ? "없음" : StatText.TagNames(element))}", InkDark);
            if (found != World.ElementTags) PageLine("그 속성으로 때려 보거나 한 번 쓰러뜨리면 약점과 저항이 적힌다.", InkFaint);
            var elements = codex.Elements(page);
            const float gap = 4, height = 30;
            int columns = Mathf.Clamp(Mathf.FloorToInt((_textWidth + gap) / 140), 1, elements.Count);
            float width = (_textWidth - gap * (columns - 1)) / columns;
            width = Mathf.Min(width, 160);
            var area = Room((elements.Count + columns - 1) / columns * (height + gap) + 2);
            Ui.Row("도감 속성");
            for (int i = 0; i < elements.Count; i++)
            {
                var (tag, resist) = elements[i];
                var r = new Rect(area.x + i % columns * (width + gap), area.y + i / columns * (height + gap), width, height);
                var color = Palette.Of(tag);
                bool known = (found & tag) != 0;
                string said = !known ? "?" : resist < 0 ? $"{ElementMarks.Weak} 약점 {-resist}%" : resist > 0 ? $"{ElementMarks.Resist} 저항 {resist}%" : "보통";
                var ink = !known || resist == 0 ? new Color(0.72f, 0.66f, 0.56f) : resist < 0 ? new Color(0.6f, 0.95f, 0.45f) : new Color(1f, 0.55f, 0.42f);
                Ui.Probe($"{StatText.TagName(tag)} {said}", r);
                if (Event.current.type != EventType.Repaint) continue;
                Fill(r, ElementPlate);
                if (known && resist != 0) Outline(r, ink, 1);
                UiSkin.Icon(new Rect(r.x + 4, r.y, 22, r.height), ElementMarks.Glyph(tag), color);
                Write(new Rect(r.x + 29, r.y, 32, r.height), StatText.TagName(tag), color);
                Write(new Rect(r.x + 56, r.y, r.width - 61, r.height), said, ink, align: TextAnchor.MiddleRight);
            }
        }

        static readonly string[] CodexChevron = { "#..", "##.", ".##", "##.", "#.." };

        void CodexSectionRows(CodexSection section)
        {
            if (section.Lines.Count == 0) return;
            PageHeading(section.Title);
            bool whole = section.Lines.Count <= CodexLong || _codexWhole.Contains(section.Title);
            foreach (var line in whole ? section.Lines : section.Lines.Take(CodexCut)) CodexRow(line);
            if (!whole && WrapButton($"{section.Title} 더 보기 ({section.Lines.Count - CodexCut}개 더)", Mathf.Min(260, _textWidth)))
            {
                string title = section.Title;
                _journalAfter = () => _codexWhole.Add(title);
            }
            if (!string.IsNullOrEmpty(section.Note)) PageLine(section.Note, InkFaint);
        }

        // One line: the picture of what it names, the name, how likely and how many at the right, what else is said under it.
        // One that turns the page is a row to press, with a chevron at its end.
        void CodexRow(CodexLine line)
        {
            bool turns = line.Turns && (line.Page.IsNone || _client.Codex.Has(line.Page));
            float left = turns ? 34 : 8;
            string right = string.Join("  ", new[] { line.CountText, line.PercentText }.Where(t => t.Length > 0));
            float rightWidth = right.Length > 0 ? Mathf.Ceil(Ui.TextWidth(Style(12, InkDark, TextAnchor.MiddleRight, false), right)) + 6 : 0;
            float tail = turns ? 16 : 4;
            float width = _textWidth - left - rightWidth - tail;
            float name = TextHeight(line.Text, width);
            float note = line.Note.Length > 0 ? TextHeight(line.Note, _textWidth - left - tail) : 0;
            float height = Mathf.Max(turns ? Controls.UsingTouch ? 40 : 30 : 0, name + note + 6);
            var r = Room(height + 2);
            r.height = height;
            var e = Event.current;
            if (e.type == EventType.Repaint)
            {
                bool hover = turns && r.Contains(e.mousePosition) && (!Controls.UsingTouch || Ui.Held);
                if (turns) Fill(r, new Color(0.62f, 0.44f, 0.22f, hover ? 0.26f : 0.1f));
                float top = r.y + (height - name - note) / 2;
                if (turns)
                {
                    var box = new Rect(r.x + 3, r.center.y - 13, 26, 26);
                    if (!line.Page.IsNone) CodexPicture(box, CodexSprite(line.Page), line.Page.IsItem || TimesFelled(line.Page) > 0);
                    else UiSkin.Icon(box, UiIcons.Bag, new Color(0.5f, 0.36f, 0.2f));
                    UiSkin.Icon(new Rect(r.xMax - 14, r.y, 12, r.height), CodexChevron, InkFaint);
                }
                else Fill(new Rect(r.x + 1, top + 6, 3, 3), InkRed);
                var ink = line.Grade is Rarity grade ? InkOf(grade >= Rarity.Legendary ? CodexGrade.Legendary : CodexGrade.Ordinary) : line.Page.IsItem && _client.Codex.Item(line.Page) is CodexItem item ? InkOf(item.Grade) : InkDark;
                Write(new Rect(r.x + left, top, width, name), line.Text, ink, align: TextAnchor.UpperLeft, wrap: true);
                if (rightWidth > 0) Write(new Rect(r.xMax - tail - rightWidth, top, rightWidth - 2, 16), right, InkRed, align: TextAnchor.UpperRight);
                if (note > 0) Write(new Rect(r.x + left, top + name, _textWidth - left - tail, note), line.Note, InkFaint, align: TextAnchor.UpperLeft, wrap: true);
            }
            if (turns && Ui.Invisible(r, line.Text)) _journalAfter = () => CodexTurn(line);
        }

        // ---- The pictures ----

        static readonly Rgba BossColor = new Rgba(158, 143, 128);
        readonly Dictionary<CodexRef, Sprite> _codexSprites = new Dictionary<CodexRef, Sprite>();

        // A monster or boss as it stands, an item as its icon.
        Sprite CodexSprite(CodexRef page)
        {
            if (_codexSprites.TryGetValue(page, out var sprite) && sprite != null) return sprite;
            if (page.Kind == CodexKind.Monster)
            {
                var monster = _client.MonsterKinds.Find(page.Id);
                var color = Rgba.Hex(string.IsNullOrEmpty(monster?.Color) ? "#8CD94D" : monster.Color);
                sprite = Sprites.Centered($"bestiary/{page.Id}/{Sprites.Key(color)}", () => CreatureArt.Monster(page.Id, color, 0));
            }
            else if (page.Kind == CodexKind.Boss) sprite = Sprites.Centered($"bestiary/boss/{page.Id}", () => CreatureArt.Boss(page.Id, BossColor, 0));
            else
            {
                var item = _client.Codex.Item(page);
                sprite = item == null ? null : item.Gear != null ? Sprites.Icon(item.Gear) : item.Rune != null ? Sprites.Icon(item.Rune)
                    : item.Consumable != null ? Sprites.Icon(item.Consumable) : Sprites.Icon(item.Material);
            }
            _codexSprites[page] = sprite;
            return sprite;
        }
    }
}
