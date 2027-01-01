using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Game.Client
{
    // Choices a player makes in the menu that stay on this device (Prefs). Read once, then kept here.
    static class Settings
    {
        static readonly Choice DarknessChoice = new Choice("settings.darkness", true);
        // Before there was a volume, sound was only on or off; that choice decides where the volume starts.
        static readonly Choice SoundChoice = new Choice("settings.sound", true);
        const string VolumeKey = "settings.volume";
        public const int MaxVolume = 4;
        static int? _volume;
        const string MusicKey = "settings.music";
        static int? _music;
        const string DayKey = "settings.daylength";
        const string LanguageKey = "settings.language";
        static string _language;
        static int? _dayMinutes;
        static readonly Choice DevInfoChoice = new Choice("settings.devinfo", false);
        static readonly Choice PixelFontChoice = new Choice("settings.pixelfont", true);
        static readonly Choice GuideChoice = new Choice("settings.guide", true);
        static readonly Choice ScreenShakeChoice = new Choice("settings.shake", true);
        static readonly Choice RecordedChoice = new Choice("settings.recorded", true);
        static readonly Choice BossIntroChoice = new Choice("settings.bossintro", true);
        static readonly Choice RumorsChoice = new Choice("settings.rumors", true);
        static readonly Choice QuickRestChoice = new Choice("settings.quickrest", false);
        static readonly Choice ReduceMotionChoice = new Choice("settings.reducemotion", false);
        static readonly Choice FadeBehindChoice = new Choice("settings.fadebehind", true);
        const string UiSizeKey = "settings.uisize";
        static int? _uiSize;
        const string MyFxKey = "settings.fx.mine", AllyFxKey = "settings.fx.ally";
        static int? _myFx, _allyFx;
        static readonly int[] FxSteps = { 100, 70, 50, 30, 15, 0 };
        static readonly Choice SmoothFramesChoice = new Choice("settings.fps60", true);

        // "UI 크기" in percent, one of Ui.UiSizes: how much bigger or smaller than the screen's own measure the words and
        // windows are drawn (Ui.PointScale). 100 unless chosen.
        public static int UiSize
        {
            get => _uiSize ??= Array.IndexOf(Ui.UiSizes, Prefs.Get(UiSizeKey, 100)) >= 0 ? Prefs.Get(UiSizeKey, 100) : 100;
            set
            {
                if (Array.IndexOf(Ui.UiSizes, value) < 0) value = 100;
                if (_uiSize == value) return;
                _uiSize = value;
                Prefs.Set(UiSizeKey, value);
            }
        }

        // The next of Ui.UiSizes, from the largest back to the smallest.
        public static int NextUiSize() => Ui.UiSizes[(Array.IndexOf(Ui.UiSizes, UiSize) + 1) % Ui.UiSizes.Length];

        // "내 이펙트 투명도" and "동료 이펙트 투명도": how see-through this player's own skills, shots and such are drawn and
        // the other players', so that a boss's telegraphs show through them. Only on this screen, and never the bosses'
        // or monsters' own (WorldView.FxInk). Kept as how strongly they are drawn, in percent (100 as ever, 0 not at
        // all); the menu shows the other way round, the transparency (FxShown).
        public static int MyFx
        {
            get => _myFx ??= Mathf.Clamp(Prefs.Get(MyFxKey, 100), 0, 100);
            set => SetFx(ref _myFx, MyFxKey, value);
        }

        public static int AllyFx
        {
            get => _allyFx ??= Mathf.Clamp(Prefs.Get(AllyFxKey, 100), 0, 100);
            set => SetFx(ref _allyFx, AllyFxKey, value);
        }

        static void SetFx(ref int? kept, string key, int value)
        {
            value = Mathf.Clamp(value, 0, 100);
            if (kept == value) return;
            kept = value;
            Prefs.Set(key, value);
        }

        // What the settings page says of a kept strength: its transparency, 0% as ever and 100% not to be seen.
        public static string FxShown(int strength) => (100 - strength) + "%";

        // The next fainter step, and from none at all back to full.
        public static int NextFx(int value)
        {
            foreach (int step in FxSteps)
                if (step < value) return step;
            return FxSteps[0];
        }

        // "프레임: 60/30" on a phone's own build (FrameRate): 60 frames a second, or 30 to spare the battery. A browser
        // goes by the page's frames and a PC by its display's refresh, so the menu shows it only on a phone.
        public static bool SmoothFrames
        {
            get => SmoothFramesChoice.Value;
            set
            {
                SmoothFramesChoice.Value = value;
                FrameRate.Apply();
            }
        }

        // The dark of the caves and the lights in it. Off, everything is lit as before.
        public static bool Darkness
        {
            get => DarknessChoice.Value;
            set => DarknessChoice.Value = value;
        }

        // How loud the sound effects are, in quarters: 0 is off, MaxVolume full.
        public static int Volume
        {
            get => _volume ??= Mathf.Clamp(Prefs.Get(VolumeKey, SoundChoice.Value ? MaxVolume : 0), 0, MaxVolume);
            set
            {
                value = Mathf.Clamp(value, 0, MaxVolume);
                if (_volume == value) return;
                _volume = value;
                Prefs.Set(VolumeKey, value);
            }
        }

        public static bool Sound => Volume > 0;

        // How loud the background music is, in quarters like Volume. Half to begin with.
        public static int MusicVolume
        {
            get => _music ??= Mathf.Clamp(Prefs.Get(MusicKey, MaxVolume / 2), 0, MaxVolume);
            set
            {
                value = Mathf.Clamp(value, 0, MaxVolume);
                if (_music == value) return;
                _music = value;
                Prefs.Set(MusicKey, value);
            }
        }

        // Minutes of play a day takes in the worlds this player hosts (Calendar.DayLengths, Docs/Time.md 하루 길이).
        public static int DayMinutes
        {
            get => _dayMinutes ??= Game.Core.Calendar.DayMinutesOf(Prefs.Get(DayKey, Game.Core.Calendar.BaseDayMinutes));
            set
            {
                value = Game.Core.Calendar.DayMinutesOf(value);
                if (_dayMinutes == value) return;
                _dayMinutes = value;
                Prefs.Set(DayKey, value);
            }
        }

        // The language of the words on screen (Strings, Docs/Strings.md): "ko" unless chosen.
        public static string Language
        {
            get => _language ??= Prefs.Get(LanguageKey, "ko");
            set
            {
                if (_language == value) return;
                _language = value;
                Prefs.Set(LanguageKey, value);
            }
        }

        // The next of Calendar.DayLengths, and from the longest back to the shortest.
        public static int NextDayMinutes()
        {
            var lengths = Game.Core.Calendar.DayLengths;
            return lengths[(System.Array.IndexOf(lengths, DayMinutes) + 1) % lengths.Length];
        }

        public static string MusicVolumeText => MusicVolume == 0 ? "끔" : $"{MusicVolume * 100 / MaxVolume}%";

        // "끔", "25%" … "100%".
        public static string VolumeText => Volume == 0 ? "끔" : $"{Volume * 100 / MaxVolume}%";

        // The panel of numbers for checking the game on a device (DevInfo).
        public static bool DevInfo
        {
            get => DevInfoChoice.Value;
            set => DevInfoChoice.Value = value;
        }

        // The pixel font (Galmuri11 Bold) for every screen's text; off, the smooth one (Noto Sans KR) as before (Ui).
        public static bool PixelFont
        {
            get => PixelFontChoice.Value;
            set => PixelFontChoice.Value = value;
        }

        // The goals for new players in the HUD (Docs/Guide.md). Off, they are not shown or announced, but goals met
        // still count and still bring their rewards, so turning it back on carries on where the character is.
        public static bool Guide
        {
            get => GuideChoice.Value;
            set => GuideChoice.Value = value;
        }

        // The view jolting when the player is hurt or something heavy lands nearby (WorldView).
        public static bool ScreenShake
        {
            get => ScreenShakeChoice.Value;
            set => ScreenShakeChoice.Value = value;
        }

        // A boss's entrance (WorldView.Entrance.cs, Docs/Bosses.md 입장 연출): the view going to it and its name card. Off,
        // the view stays on the player and the boss is only announced; the boss still takes its moment to come in, as
        // the host decides that for everyone.
        public static bool BossIntro
        {
            get => BossIntroChoice.Value;
            set => BossIntroChoice.Value = value;
        }

        // The way to the story's places and the bosses shown as rumours (묶음 4c, Docs/WorldRework.md 덜 정확한 안내): which
        // way and in which biome, a faint ring on the map, until the player has been near; off, arrows and distances
        // as before. On unless chosen (the person's call, 2026-11-21).
        public static bool Rumors
        {
            get => RumorsChoice.Value;
            set => RumorsChoice.Value = value;
        }

        // "움직임: 줄이기" (Docs/UiRework.md 4-6): windows only fade in and out, without growing; buttons do not sink or
        // shake; counts change colour without growing (UiMotion).
        public static bool ReduceMotion
        {
            get => ReduceMotionChoice.Value;
            set => ReduceMotionChoice.Value = value;
        }

        // "물체 뒤 흐리게" (Docs/BiomeRework.md 4-3 흐려짐, the person's call 2026-11-24): a tall thing's canopy or a
        // house's roof fades while a player's or a monster's feet are behind it. On unless chosen; off, they stay solid.
        public static bool FadeBehind
        {
            get => FadeBehindChoice.Value;
            set => FadeBehindChoice.Value = value;
        }

        // Resting heals as before 묶음 4c (World.QuickRest) in the worlds this player opens or hosts; joiners go by the
        // host's. Off unless chosen: rest is slower, and camps, shrines and potions matter (the person's call, 2026-11-21).
        public static bool QuickRest
        {
            get => QuickRestChoice.Value;
            set => QuickRestChoice.Value = value;
        }

        // Recorded sounds (CC0 recordings in Resources/Sfx, 2026-11-11) where there are some, or the ones made in code
        // (Art/SoundArt.cs) everywhere, to compare.
        public static bool RecordedSounds
        {
            get => RecordedChoice.Value;
            set => RecordedChoice.Value = value;
        }

        // One on-or-off choice, saved under its key when it changes.
        sealed class Choice
        {
            readonly string _key;
            readonly bool _default;
            bool? _value;

            public Choice(string key, bool fallback)
            {
                _key = key;
                _default = fallback;
            }

            public bool Value
            {
                get => _value ??= Prefs.Get(_key, _default ? 1 : 0) == 1;
                set
                {
                    if (_value == value) return;
                    _value = value;
                    Prefs.Set(_key, value ? 1 : 0);
                }
            }
        }
    }

    // What the keys a player may change do. Moving (WASD and the arrows), attacking (space) and Esc keep theirs.
    enum KeyAction
    {
        Skill1,
        Skill2,
        Skill3,
        Skill4,
        Potion,
        Bag,
        Map,
        Hotbar1,
        Hotbar2,
        Hotbar3,
        Hotbar4,
        Hotbar5,
        Hotbar6,
        Machine,
        // The dodge roll (World.Roll.cs). New actions go at the end: saved keys are kept by name.
        Roll,
        // The screens of their own (Docs/UiRework.md U2, the person's keys of 2026-11-22): skills K, passives P, the
        // journal J, the character U. The bag is Tab (and I), the map M.
        Skills,
        Passives,
        Journal,
        Character,
        // The weapon in hand for the spare (Docs/Weapons.md, 무기 두 벌).
        SwapWeapon,
        // The weapon's own art (Docs/Weapons.md 묶음 C): V, or a click on its slot. The right mouse button is the skill row's.
        WeaponArt,
        // The ultimate slot (Docs/ClassW0.md W0b): T, since V is the weapon art.
        Ultimate,
        // Held, the skill keys press row B (slots 5 to 8, 2026-12-03): the right mouse button, since left Shift is the
        // roll's (the person's keys of 2027-01-01).
        SkillRow,
    }

    // Which key does what, changed in the menu and kept on this device (Prefs, by key name). Every action has
    // one key and no key does two things: giving an action a key another one has swaps them. The right mouse button can
    // be given to an action like a key.
    static class KeyBindings
    {
        // The right mouse button among the keys: a number no key of the keyboard has, saved under its own name.
        public const Key MouseRight = (Key)9001;
        const string MouseRightName = "MouseRight";

        public static readonly KeyAction[] Actions = (KeyAction[])Enum.GetValues(typeof(KeyAction));
        static readonly Key[] Defaults =
        {
            Key.Q, Key.E, Key.R, Key.F, Key.C, Key.Tab, Key.M, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.G, Key.LeftShift,
            Key.K, Key.P, Key.J, Key.U, Key.X, Key.V, Key.T, MouseRight,
        };
        static readonly Key[] Fixed =
        {
            Key.W, Key.A, Key.S, Key.D, Key.UpArrow, Key.DownArrow, Key.LeftArrow, Key.RightArrow, Key.Space, Key.Escape,
        };

        static Key[] _keys;

        // The action waiting for its new key, or null.
        public static KeyAction? Capturing { get; private set; }
        // What the last change did, for the menu to show.
        public static string Message { get; private set; } = "";

        static Key[] Keys => _keys ??= Load();

        public static Key KeyFor(KeyAction action) => Keys[(int)action];

        public static string Name(KeyAction action) => KeyFor(action) == Key.None ? "-" : KeyName(KeyFor(action));

        public static bool IsBound(Key key) => Array.IndexOf(Keys, key) >= 0;

        // Whether the action's key is down now (the skill row key is held). Nothing counts while a key is being chosen.
        public static bool Held(KeyAction action)
        {
            return Capturing == null && !Controls.Typing && ButtonOf(KeyFor(action)) is { isPressed: true };
        }

        // Whether the action's key went down this frame. Nothing counts while a key is being chosen.
        public static bool Pressed(KeyAction action)
        {
            var key = KeyFor(action);
            // A right click on a button or a panel is the screen's, not the world's.
            if (key == MouseRight && Controls.MouseOverUi) return false;
            return Capturing == null && !Controls.Typing && ButtonOf(key) is { wasPressedThisFrame: true };
        }

        // What is pressed for the key: a key of the keyboard or the right mouse button; null without it (and for the
        // mouse right after a touch, which comes as the mouse too).
        static ButtonControl ButtonOf(Key key)
        {
            if (key == Key.None) return null;
            if (key == MouseRight) return Controls.MouseNow?.rightButton;
            return Keyboard.current?[key];
        }

        public static string ActionName(KeyAction action) => action switch
        {
            KeyAction.Skill1 => "스킬 1",
            KeyAction.Skill2 => "스킬 2",
            KeyAction.Skill3 => "스킬 3",
            KeyAction.Skill4 => "스킬 4",
            KeyAction.Potion => "물약",
            KeyAction.Bag => "가방",
            KeyAction.Map => "지도",
            KeyAction.Machine => "만나기·기계",
            KeyAction.Roll => "구르기",
            KeyAction.Skills => "스킬 창",
            KeyAction.Passives => "특성 창",
            KeyAction.Journal => "일지",
            KeyAction.Character => "캐릭터",
            KeyAction.SwapWeapon => "무기 바꾸기",
            KeyAction.WeaponArt => "무기 기술",
            KeyAction.Ultimate => "필살기",
            KeyAction.SkillRow => "스킬 B줄(누르는 동안)",
            _ => $"퀵슬롯 {action - KeyAction.Hotbar1 + 1}",
        };

        // Short enough for a skill slot's corner: "1" for Digit1, "Num1", "LShift", "우클릭" for the right mouse button.
        public static string KeyName(Key key)
        {
            if (key == MouseRight) return "우클릭";
            string name = key.ToString();
            if (name.StartsWith("Digit")) return name.Substring(5);
            if (name.StartsWith("Numpad")) return "Num" + name.Substring(6);
            if (name.StartsWith("Left")) return "L" + name.Substring(4);
            if (name.StartsWith("Right")) return "R" + name.Substring(5);
            return name;
        }

        public static void StartCapture(KeyAction action)
        {
            Capturing = action;
            Message = "";
        }

        // Once per Update: while an action waits for a key, the next key pressed (or the right mouse button, wherever it
        // is clicked) becomes its key. Esc stops waiting.
        public static void Poll()
        {
            if (Capturing is not KeyAction action) return;
            if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
            {
                Bind(action, MouseRight);
                Capturing = null;
                return;
            }
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            foreach (var control in keyboard.allKeys)
            {
                if (control == null || !control.wasPressedThisFrame) continue;
                var key = control.keyCode;
                if (key == Key.Escape)
                {
                    Capturing = null;
                    return;
                }
                if (Array.IndexOf(Fixed, key) >= 0)
                {
                    Message = $"{KeyName(key)}는 이동·공격에 써서 바꿀 수 없다";
                    return;
                }
                Bind(action, key);
                Capturing = null;
                return;
            }
        }

        public static void ResetAll()
        {
            Capturing = null;
            _keys = (Key[])Defaults.Clone();
            foreach (var action in Actions) Save(action);
            Prefs.Set(VersionKey, Version);
            Message = "처음 키로 돌렸다";
        }

        static void Bind(KeyAction action, Key key)
        {
            var old = Keys[(int)action];
            int other = Array.IndexOf(Keys, key);
            Message = "";
            if (other >= 0 && other != (int)action)
            {
                Keys[other] = old;
                Save(Actions[other]);
                Message = old == Key.None ? $"{ActionName(Actions[other])}은 키가 없어졌다" : $"{ActionName(Actions[other])}은 {KeyName(old)}{(old == MouseRight ? "으로" : "로")} 바꿨다";
            }
            Keys[(int)action] = key;
            Save(action);
        }

        static void Save(KeyAction action) => Save(action, Keys[(int)action]);

        static void Save(KeyAction action, Key key) => Prefs.Set("keys." + action, key == MouseRight ? MouseRightName : key.ToString());

        // The default keys' version. 2 (2027-01-01): the roll is left Shift, not Z, and the skill row the right mouse
        // button, not left Shift.
        const string VersionKey = "keys.version";
        const int Version = 2;

        // Keys saved before version 2, once: an action still on its old default moves to its new one, and what the player
        // chose stays. Where a chosen key already is the new default, the old one stays instead, so no action is left
        // without its key. Keys never changed are not in the file and simply read as the new defaults.
        static void MoveToNewDefaults(Key[] keys)
        {
            if (Prefs.Get(VersionKey, 1) >= Version) return;
            const int roll = (int)KeyAction.Roll, row = (int)KeyAction.SkillRow;
            if (Saved(KeyAction.SkillRow) is null or Key.LeftShift) keys[row] = MouseRight;
            if (Saved(KeyAction.Roll) is null or Key.Z)
            {
                keys[roll] = Key.Z;
                if (Array.IndexOf(keys, Key.LeftShift) < 0) keys[roll] = Key.LeftShift;
            }
            Save(KeyAction.Roll, keys[roll]);
            Save(KeyAction.SkillRow, keys[row]);
            Prefs.Set(VersionKey, Version);
        }

        // The keys saved by a game before version 2, then read as it starts (Playtest: keys saved).
        internal static void ReadAsSavedBefore(System.Collections.Generic.IReadOnlyDictionary<string, string> saved)
        {
            foreach (var action in Actions) Prefs.Delete("keys." + action);
            Prefs.Delete(VersionKey);
            foreach (var pair in saved) Prefs.Set("keys." + pair.Key, pair.Value);
            _keys = null;
        }

        // The action's key in the file, or null for none, an unknown one or a fixed one.
        static Key? Saved(KeyAction action)
        {
            string saved = Prefs.Get("keys." + action, "");
            if (saved == MouseRightName) return MouseRight;
            return Enum.TryParse(saved, out Key key) && key != Key.None && Enum.IsDefined(typeof(Key), key) && Array.IndexOf(Fixed, key) < 0 ? key : (Key?)null;
        }

        // Saved keys, or the defaults for any missing, unknown or fixed. An action whose key an earlier one already has
        // (a key chosen for a skill before the quick slots took the digits, say) is left without one ("-") until the
        // player gives it one.
        static Key[] Load()
        {
            var keys = new Key[Actions.Length];
            for (int i = 0; i < keys.Length; i++) keys[i] = Saved(Actions[i]) ?? Defaults[i];
            MoveToNewDefaults(keys);
            for (int i = 0; i < keys.Length; i++)
            {
                if (keys[i] != Key.None && Array.IndexOf(keys, keys[i]) != i) keys[i] = Key.None;
            }
            return keys;
        }
    }
}
