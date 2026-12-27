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

        // The words a boss is saying now, for the playtests: "name|words", or null.
        public string BossWordsShown => _words != null && Time.time >= _words.Start && Time.time < _words.Start + _words.Seconds ? $"{_words.Speaker}|{_words.Text}" : null;

        // A fallen boss that speaks says its last word (arenas.csv fall).
        void BossFallWords(BossDefinition boss)
        {
            if (boss?.Arena == null || boss.Arena.Fall.Length == 0) return;
            ShowBossWords(boss, boss.Arena.Fall, 0.4f);
        }

        void DrawBossWords()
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
            _wordsName ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Overflow };
            _wordsText ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, wordWrap = true, clipping = TextClipping.Overflow };
            Ui.Text(_wordsName, 13, bold: true);
            Ui.Text(_wordsText, 18, bold: false);
            float room = Mathf.Min(Ui.Width - 32, 560);
            // The words come out a letter at a time over the first part, as if said.
            int shown = Mathf.Clamp(Mathf.CeilToInt(age / 0.035f), 0, _words.Text.Length);
            string quote = "\u201C" + _words.Text + "\u201D";
            string wrapped = Ui.Wrap(quote, _wordsText, room);
            float textHeight = _wordsText.CalcHeight(new GUIContent(wrapped), room);
            float height = 20 + textHeight + 14;
            // Below the middle of the view, clear of the card and of the banners at the top (a place's name, "처치!",
            // an achievement), and above the skill bar and quick slots (the web check, 2026-11-30: at the top the
            // last word lay under the achievement banner on a phone).
            float top = Mathf.Min(Ui.Height * 0.58f, Ui.Height * 0.74f - height);
            WordsRect = new Rect((Ui.Width - room - 24) / 2, top, room + 24, height);
            var before = GUI.color;
            GUI.color = new Color(0.05f, 0.03f, 0.08f, 0.72f * fade);
            GUI.DrawTexture(WordsRect, Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.82f, 0.4f, 0.6f * fade);
            GUI.DrawTexture(new Rect(WordsRect.x, WordsRect.y, WordsRect.width, 1), Texture2D.whiteTexture);
            GUI.color = before;
            Shadowed(new Rect(0, top + 4, Ui.Width, 16), _words.Speaker, new Color(1f, 0.82f, 0.45f, fade), _wordsName);
            // The unsaid part is drawn clear so the lines do not move as the words come.
            string said = Ui.Wrap("\u201C" + _words.Text.Substring(0, shown) + (shown >= _words.Text.Length ? "\u201D" : ""), _wordsText, room);
            Shadowed(new Rect((Ui.Width - room) / 2, top + 20, room, textHeight), shown >= _words.Text.Length ? wrapped : said, new Color(0.96f, 0.94f, 0.9f, fade), _wordsText);
            WordsFit = textHeight <= _wordsText.fontSize * 1.6f * 3;
        }

        // The band of the words as last drawn, and whether they took at most three lines (for the layout checks).
        public Rect WordsRect { get; private set; }
        public bool WordsFit { get; private set; } = true;

        // The entrance on show now, for the playtests: the boss's id, or null.
        public string EntranceShown => _entrance?.Boss.Id;
        // Whether the card's name and title, as last drawn, fit the screen's width.
        public bool EntranceFits { get; private set; } = true;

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

        // The card: a dark band across the upper part of the screen, the boss's name large on it, what it is called
        // under that, and under that the level it is made for when the player is short of it. The name is drawn as
        // large as fits the screen's width, so a long name fits a phone held upright.
        void DrawEntranceCard()
        {
            if (_entrance == null || Event.current.type != EventType.Repaint) return;
            float age = Time.time - _entrance.Start;
            float total = _entrance.Seconds + CardLingers;
            float fade = Mathf.Clamp01(Mathf.Min(age / 0.25f, (total - age) / 0.4f));
            if (fade <= 0) return;
            _cardName ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Overflow };
            _cardTitle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Overflow };
            string name = _entrance.Awakening > 0 ? $"{_entrance.Boss.Name} · 각성 {_entrance.Awakening}" : _entrance.Boss.Name;
            string title = _entrance.Boss.Arena?.Title ?? "";
            string level = _entrance.Boss.Level > _client.Level ? $"권장 레벨 {_entrance.Boss.Level}" : "";
            float room = Ui.Width - 24;
            int nameSize = 36;
            foreach (int size in new[] { 36, 30, 24, 20, 16 })
            {
                nameSize = size;
                Ui.Text(_cardName, size, bold: true);
                if (_cardName.CalcSize(new GUIContent(name)).x <= room) break;
            }
            int titleSize = 16;
            foreach (int size in new[] { 16, 14, 12 })
            {
                titleSize = size;
                Ui.Text(_cardTitle, size, bold: false);
                if (_cardTitle.CalcSize(new GUIContent(title)).x <= room) break;
            }
            EntranceFits = _cardName.CalcSize(new GUIContent(name)).x <= room && _cardTitle.CalcSize(new GUIContent(title)).x <= room;
            float nameHeight = nameSize * 1.35f, titleHeight = title.Length > 0 ? titleSize * 1.5f : 0, levelHeight = level.Length > 0 ? titleSize * 1.5f : 0;
            float height = nameHeight + titleHeight + levelHeight + 18;
            // Under the boss's health bar and the top of the HUD, over the middle of the view.
            float top = Mathf.Max(64, Ui.Height * 0.2f);
            // The band opens from the middle.
            float open = Mathf.Clamp01(age / 0.3f);
            open = open * open * (3 - 2 * open);
            var before = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.62f * fade);
            GUI.DrawTexture(new Rect(Ui.Width * (1 - open) / 2, top, Ui.Width * open, height), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.82f, 0.4f, 0.8f * fade);
            GUI.DrawTexture(new Rect(Ui.Width * (1 - open) / 2, top, Ui.Width * open, 1), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(Ui.Width * (1 - open) / 2, top + height - 1, Ui.Width * open, 1), Texture2D.whiteTexture);
            GUI.color = before;
            float y = top + 9;
            Shadowed(new Rect(0, y, Ui.Width, nameHeight), name, new Color(1f, 0.9f, 0.62f, fade), _cardName);
            y += nameHeight;
            if (title.Length > 0)
            {
                Shadowed(new Rect(0, y, Ui.Width, titleHeight), title, new Color(0.92f, 0.9f, 0.86f, fade), _cardTitle);
                y += titleHeight;
            }
            if (level.Length > 0) Shadowed(new Rect(0, y, Ui.Width, levelHeight), level, new Color(1f, 0.55f, 0.45f, fade), _cardTitle);
        }

        // The card's box on the screen while it shows, for the layout checks and the playtests (zero when none).
        public Rect EntranceCardRect => _entrance == null ? default : new Rect(0, Mathf.Max(64, Ui.Height * 0.2f), Ui.Width, 110);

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
                    if (Reached(2) || Reached(8)) Hear(Sound.Dig, feet, 0.8f);
                    if (Reached(VeinEaterArt.EmergeBreak))
                    {
                        Impact(feet, 0.8f);
                        Cracks(feet, 2.6f, 7);
                        Hear(Sound.Break, feet, 1);
                        Hear(Sound.Boom, feet, 0.8f);
                    }
                    if (Reached(26)) HearRoar(body.Id, feet, 1);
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
                    if (Reached(WardenArt.EnterEyes)) AddFlash(feet + new Vector3(0, 1.9f, 0), 0.6f, AmberColor, FlashKind.Impact);
                    if (Reached(WardenArt.EnterCore))
                    {
                        AddFlash(feet + new Vector3(0, 1.3f, 0), 1.6f, AmberColor, FlashKind.Ring);
                        Hear(Sound.Nova, feet, 0.6f);
                    }
                    if (Reached(WardenArt.EnterStood)) Thud(body, 0.06f, 0.6f);
                    if (!body.EntersAgain && Reached(WardenArt.EnterStrike - 3)) Hear(Sound.Heavy, feet, 1);
                    if (!body.EntersAgain && Reached(WardenArt.EnterStrike))
                    {
                        Impact(feet, 1);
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
                        AddFlash(feet + new Vector3(0, 0.8f, 0), 3f, PrismWhite, FlashKind.Burst);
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
                        Chips(feet + (Vector3)(Random.insideUnitCircle * 1.1f), Vector3.up, FxRamp.Violet, 1, 14, 40);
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
                        AddFlash(feet, 3f, VoidLordColor, FlashKind.Burst);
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
