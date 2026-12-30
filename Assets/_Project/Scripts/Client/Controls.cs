using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Client
{
    // Keyboard and mouse: WASD or arrow keys to move, the mouse to aim, left button or space to attack (held to keep
    // swinging), Q E R F for the skill slots, C to drink a potion, left Shift for the second row of skills, Z to roll, G to meet what is in reach, and the
    // screens' keys: Tab (or I) the bag, K skills, P passives, U the character, J the journal, M the map (those keys can
    // be changed in the menu, KeyBindings). Touch: two sticks that appear where a finger lands. The
    // left half moves; the right half attacks for as long as it is held and aims where it is pulled. Pressed without
    // pulling, the attack goes where the player walks, or where they already face when standing still. Touches that
    // start on a UI button or window, which OnGUI marks with Block, are left to the UI; ones on a skill button, which
    // OnGUI marks with SkillButton, use that skill; the potion and roll buttons likewise. Skill buttons read touches directly rather than through IMGUI so
    // they work while another finger holds a stick.
    static class Controls
    {
        // A touch stick: where the finger landed and where it is now, in UI points.
        sealed class Stick
        {
            public int Finger = -1;
            public Vector2 Origin;
            public Vector2 Now;

            public bool Held => Finger >= 0;

            // Pull as a share of the full radius, at most 1. GUI points grow downwards; the world grows upwards.
            public Vec2 Direction
            {
                get
                {
                    Vector2 pull = Vector2.ClampMagnitude((Now - Origin) / StickRadius, 1);
                    return pull.magnitude > DeadZone ? new Vec2(pull.x, -pull.y) : Vec2.Zero;
                }
            }

            public void Draw(Color color)
            {
                if (!Held) return;
                Vector2 pull = Vector2.ClampMagnitude(Now - Origin, StickRadius);
                Disc(Shapes.Ring, Origin, StickRadius, new Color(color.r, color.g, color.b, 0.3f));
                Disc(Shapes.Circle, Origin + pull, StickRadius * 0.45f, new Color(color.r, color.g, color.b, 0.45f));
            }
        }

        // How far the stick can be pulled, in UI points, and the share of that which still counts as standing still.
        const float StickRadius = 60;
        const float DeadZone = 0.15f;
        // Browsers also report taps as mouse clicks, so the mouse is ignored for a moment after any touch.
        const float MouseQuietSeconds = 1;

        static readonly List<(int Id, Vector2 Pixels)> _touches = new List<(int, Vector2)>();
        static readonly HashSet<int> _ignored = new HashSet<int>();
        static readonly List<Rect> _blocked = new List<Rect>();
        static readonly List<(Rect Area, int Slot)> _skillButtons = new List<(Rect, int)>();
        static readonly List<int> _skillTaps = new List<int>();
        static readonly List<(Rect Area, int Slot)> _hotbarButtons = new List<(Rect, int)>();
        static readonly List<int> _hotbarTaps = new List<int>();
        // The mouse is over the UI (a quick slot, the minimap…), so its button is not an attack.
        static bool _mouseOverUi;
        static readonly List<Rect> _potionButtons = new List<Rect>();
        static bool _potionTapped;
        static readonly List<Rect> _rollButtons = new List<Rect>();
        static bool _rollTapped;
        // The weapon swap's button (SkillBar.DrawWeapons, Docs/Weapons.md).
        static readonly List<Rect> _swapButtons = new List<Rect>();
        static bool _swapTapped;
        // The weapon art's button (SkillBar.DrawArt, Docs/Weapons.md 묶음 C): pressed this frame, and the finger or
        // the click on it that holds it (a greatsword gathers while it is held).
        static readonly List<Rect> _artButtons = new List<Rect>();
        static bool _artTapped;
        // The ultimate's button (SkillBar.DrawUltimate, Docs/ClassW0.md W0b): pressed this frame.
        static readonly List<Rect> _ultimateButtons = new List<Rect>();
        static bool _ultimateTapped;
        static int _artFinger = -1;
        static bool _artClicked;
        static readonly Predicate<int> Released = id => !Held(id);
        static readonly Stick _move = new Stick();
        static readonly Stick _aim = new Stick();
        static readonly Color AimColor = new Color(1f, 0.6f, 0.55f);
        static float _lastTouch = float.NegativeInfinity;

        // A touch has been seen this run, or the game runs on a phone or tablet (a mobile browser, 2026-11-09: until the
        // first touch a phone showed the PC screen, with no [가방] button to open the bag the first goal points to), or
        // the browser says its main pointer is a finger (an iPad's says it is a Mac; 2026-11-25: a phone sideways had its
        // title laid out for a mouse until the first tap, which then moved the words under the finger and was lost):
        // the HUD shows touch buttons and hints.
        public static bool UsingTouch { get; private set; } = Application.isMobilePlatform || CoarsePointer();

        static bool CoarsePointer()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return GetCoarsePointer() != 0;
#else
            return false;
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        // Plugins/WebGL/Display.jslib
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern int GetCoarsePointer();
#endif

        // For the play mode tests: lay the screen out as for a touch screen, or not, without a finger.
        internal static void ForceTouch(bool touch) => UsingTouch = touch;

        // The fingers on the screen this frame, in UI points (two of them pinch the passive tree, Docs/UiRework.md U4).
        public static int FingerCount => _touches.Count;

        public static Vector2 FingerAt(int index) => Ui.FromScreen(_touches[index].Pixels);

        // Once per frame, before Read: follows the fingers. Then drops last frame's UI areas; OnGUI marks them again.
        public static void UpdateTouches()
        {
            // A tap not taken in the frame it landed (the session ended, say) is dropped, not saved for later.
            _skillTaps.Clear();
            _hotbarTaps.Clear();
            _potionTapped = false;
            _rollTapped = false;
            _swapTapped = false;
            _artTapped = false;
            _ultimateTapped = false;
            _touches.Clear();
            var screen = Touchscreen.current;
            if (screen != null)
            {
                foreach (var touch in screen.touches)
                {
                    if (touch.press.isPressed) _touches.Add((touch.touchId.ReadValue(), touch.position.ReadValue()));
                }
            }
            if (_touches.Count > 0)
            {
                _lastTouch = Time.unscaledTime;
                UsingTouch = true;
            }

            if (!Held(_move.Finger)) _move.Finger = -1;
            if (!Held(_aim.Finger)) _aim.Finger = -1;
            if (!Held(_artFinger)) _artFinger = -1;
            _ignored.RemoveWhere(Released);
            foreach (var (id, pixels) in _touches)
            {
                Vector2 point = Ui.FromScreen(pixels);
                if (id == _move.Finger) _move.Now = point;
                else if (id == _aim.Finger) _aim.Now = point;
                else if (!_ignored.Contains(id)) Begin(id, point);
            }
            // The mouse, as the last frame's UI left things: a click on a quick slot uses it and is no attack.
            var mouse = Time.unscaledTime - _lastTouch < MouseQuietSeconds ? null : Mouse.current;
            _mouseOverUi = false;
            if (mouse != null)
            {
                Vector2 point = Ui.FromScreen(mouse.position.ReadValue());
                _mouseOverUi = Blocked(point);
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    // The roll's slot on the PC bar can be clicked too.
                    foreach (var area in _rollButtons) _rollTapped |= area.Contains(point);
                    // Not on a touch screen: a tap there also comes as a click a moment later, and a swap, which has no
                    // wait, would undo itself (the roll's wait hid the same double).
                    if (!UsingTouch) foreach (var area in _swapButtons) _swapTapped |= area.Contains(point);
                    if (!UsingTouch)
                    {
                        foreach (var area in _artButtons)
                        {
                            if (!area.Contains(point)) continue;
                            _artTapped = true;
                            _artClicked = true;
                        }
                    }
                    foreach (var (area, slot) in _hotbarButtons)
                    {
                        if (area.Contains(point)) _hotbarTaps.Add(slot);
                    }
                    // A tap comes as a click a moment later too; on touch the finger already used it (Begin).
                    if (!UsingTouch) foreach (var area in _ultimateButtons) _ultimateTapped |= area.Contains(point);
                }
            }
            // The wheel flips the skill rows (2026-12-03), anywhere but over the UI.
            if (mouse != null && !Typing && !_mouseOverUi && Mathf.Abs(mouse.scroll.ReadValue().y) > 0.01f) _rowWheel = true;
            // The right button is the weapon art (Docs/Weapons.md 묶음 C), anywhere but over the UI.
            if (mouse != null && !Typing && mouse.rightButton.wasPressedThisFrame && !_mouseOverUi) _artTapped = true;
            if (mouse == null || !mouse.leftButton.isPressed) _artClicked = false;
            _blocked.Clear();
            _skillButtons.Clear();
            _artButtons.Clear();
            _ultimateButtons.Clear();
            _potionButtons.Clear();
            _rollButtons.Clear();
            _swapButtons.Clear();
            _hotbarButtons.Clear();
        }

        // Marks a quick slot, in points: a finger landing on it or a click uses it. Call from OnGUI.
        public static void HotbarButton(Rect area, int slot)
        {
            if (Event.current.type == EventType.Repaint) _hotbarButtons.Add((area, slot));
        }

        // Every quick slot asked for this frame, by key, click or tap.
        public static List<int> TakeHotbarPresses()
        {
            var slots = new List<int>(_hotbarTaps);
            _hotbarTaps.Clear();
            for (int slot = 0; slot < Hotbar.Slots; slot++)
            {
                if (KeyBindings.Pressed(KeyAction.Hotbar1 + slot) && !slots.Contains(slot)) slots.Add(slot);
            }
            return slots;
        }

        // What Block was told this pass.
        internal static IReadOnlyList<Rect> BlockedAreas => _blocked;

        // Marks a UI area, in points, where new touches belong to the UI. Call from OnGUI.
        public static void Block(Rect area)
        {
            if (Event.current.type == EventType.Repaint) _blocked.Add(area);
        }

        // Marks a skill button, in points: a finger landing on it uses the skill in the slot. Call from OnGUI.
        public static void SkillButton(Rect area, int slot)
        {
            if (Event.current.type == EventType.Repaint) _skillButtons.Add((area, slot));
        }

        // Marks the potion button, in points. Call from OnGUI.
        public static void PotionButton(Rect area)
        {
            if (Event.current.type == EventType.Repaint) _potionButtons.Add(area);
        }

        public static string PotionKeyName => KeyBindings.Name(KeyAction.Potion);

        // Marks the roll button, in points: a finger landing on it (or a click) rolls. Call from OnGUI.
        public static void RollButton(Rect area)
        {
            if (Event.current.type == EventType.Repaint) _rollButtons.Add(area);
        }

        public static string RollKeyName => KeyBindings.Name(KeyAction.Roll);

        // Marks the weapon swap's button, in points: a tap or a click swaps. Call from OnGUI.
        public static void SwapButton(Rect area)
        {
            if (Event.current.type == EventType.Repaint) _swapButtons.Add(area);
        }

        public static string SwapKeyName => KeyBindings.Name(KeyAction.SwapWeapon);

        // Marks the weapon art's button, in points: a finger landing on it (or a click) uses the art, and holding it
        // holds a greatsword's charge. Call from OnGUI.
        public static void ArtButton(Rect area)
        {
            if (Event.current.type == EventType.Repaint) _artButtons.Add(area);
        }

        public static string ArtKeyName => KeyBindings.Name(KeyAction.WeaponArt);

        // Marks the ultimate's button, in points: a finger landing on it or a click uses the ultimate. Call from OnGUI.
        public static void UltimateButton(Rect area)
        {
            if (Event.current.type == EventType.Repaint) _ultimateButtons.Add(area);
        }

        public static string UltimateKeyName => KeyBindings.Name(KeyAction.Ultimate);

        // Whether the ultimate was asked for this frame: its key (T), a click or a tap on its button.
        public static bool TakeUltimatePress()
        {
            bool pressed = _ultimateTapped || KeyBindings.Pressed(KeyAction.Ultimate);
            _ultimateTapped = false;
            return pressed;
        }

        // Whether the art was asked for this frame: its key (V), the right mouse button, or its button.
        public static bool TakeArtPress()
        {
            bool pressed = _artTapped || KeyBindings.Pressed(KeyAction.WeaponArt);
            _artTapped = false;
            return pressed;
        }

        // Whether whatever asked for the art is still held down (a greatsword lets go when it is not).
        public static bool ArtHeld
        {
            get
            {
                if (_artFinger >= 0 && Held(_artFinger)) return true;
                var mouse = Time.unscaledTime - _lastTouch < MouseQuietSeconds ? null : Mouse.current;
                if (mouse != null && (mouse.rightButton.isPressed || _artClicked && mouse.leftButton.isPressed)) return true;
                var keyboard = Typing ? null : Keyboard.current;
                var key = KeyBindings.KeyFor(KeyAction.WeaponArt);
                return keyboard != null && key != Key.None && keyboard[key].isPressed;
            }
        }

        // Whether the swap key was pressed or its button tapped this frame.
        public static bool TakeSwapPress()
        {
            bool pressed = _swapTapped || KeyBindings.Pressed(KeyAction.SwapWeapon);
            _swapTapped = false;
            return pressed;
        }

        // Whether the roll key was pressed or the roll button tapped this frame.
        public static bool TakeRollPress()
        {
            bool pressed = _rollTapped || KeyBindings.Pressed(KeyAction.Roll);
            _rollTapped = false;
            return pressed;
        }

        // Whether the potion key was pressed or the potion button tapped this frame.
        public static bool TakePotionPress()
        {
            bool pressed = _potionTapped || KeyBindings.Pressed(KeyAction.Potion);
            _potionTapped = false;
            return pressed;
        }

        // The key letter for a skill slot, for the skill bar: Q E R F for row A, and with the row key's mark for row B
        // (↑Q while the row key is left Shift, 2026-12-03).
        public static string SkillKeyName(int slot)
        {
            if (slot < 0 || slot >= ClassRules.SkillSlots) return "";
            string key = KeyBindings.Name(KeyAction.Skill1 + slot % ClassRules.RowSlots);
            return slot < ClassRules.RowSlots ? key : RowKeyMark + key;
        }

        // What row B's slots carry before their letter: ↑ for a Shift key, else the key's own name and a plus.
        public static string RowKeyMark
        {
            get
            {
                var key = KeyBindings.KeyFor(KeyAction.SkillRow);
                if (key == UnityEngine.InputSystem.Key.None) return "B";
                return key == UnityEngine.InputSystem.Key.LeftShift || key == UnityEngine.InputSystem.Key.RightShift ? "↑" : KeyBindings.Name(KeyAction.SkillRow) + "+";
            }
        }

        // ---- The two rows of four skill slots (ClassRules.RowSlots, Docs/Classes.md 스킬 칸, 2026-12-03) ----
        // Row B shows while the row key is held (left Shift) and flips over with the mouse wheel or the [A→B] button,
        // which on touch screens sits over the skill buttons. The host keeps all eight; this only picks which four the
        // bar shows and the keys press.
        static bool _rowFlipped;
        static bool _rowWheel;

        public static bool SkillRowB => _rowFlipped ^ KeyBindings.Held(KeyAction.SkillRow);

        // The first slot of the row shown.
        public static int SkillRowStart => SkillRowB ? ClassRules.RowSlots : 0;

        public static void FlipSkillRow() => _rowFlipped = !_rowFlipped;

        // For the playtests: row A or B, the row key let go.
        internal static void SetSkillRow(bool b) => _rowFlipped = b;

        // Whether the mouse wheel turned over the world this frame (the screens have their own scrolling, so the
        // caller drops it while one is open).
        public static bool TakeRowWheel()
        {
            bool turned = _rowWheel;
            _rowWheel = false;
            return turned;
        }

        // Every skill slot asked for this frame, by key or by a tapped button, in the order pressed as far as one
        // frame can tell. Keys pressed together all count. The keys press the row shown (Q is slot 5 while row B is);
        // a tapped button knows its own slot.
        public static List<int> TakeSkillPresses()
        {
            var slots = new List<int>(_skillTaps);
            _skillTaps.Clear();
            int start = SkillRowStart;
            for (int key = 0; key < ClassRules.RowSlots; key++)
            {
                int slot = start + key;
                if (KeyBindings.Pressed(KeyAction.Skill1 + key) && !slots.Contains(slot)) slots.Add(slot);
            }
            return slots;
        }

        // The attack stick is held and pulled some way (not just touched), so it says where to aim.
        public static bool AimPulled => _aim.Held && _aim.Direction.LengthSquared > 0.01f;

        // Where a skill goes: where the attack stick is pulled, else at the mouse. Zero leaves it to the way the
        // player faces.
        public static Vec2 SkillAim(Camera camera, Vec2 player)
        {
            // The stick only says which way: always one long, so that a half pull is not taken for a spot by the player's feet.
            if (_aim.Held) return AimPulled ? _aim.Direction.Normalized : Vec2.Zero;
            var mouse = Time.unscaledTime - _lastTouch < MouseQuietSeconds ? null : Mouse.current;
            return mouse != null ? Toward(camera, mouse.position.ReadValue(), player) : Vec2.Zero;
        }

        // While a text field in the game has the keyboard (a pet's name), keys write letters: no walking, attacking or
        // hotkeys. The screen sets it every frame.
        public static bool Typing { get; set; }

        public static (Vec2 Move, Vec2 Aim, bool Attack) Read(Camera camera, Vec2 player)
        {
            var keyboard = Typing ? null : Keyboard.current;
            var mouse = Time.unscaledTime - _lastTouch < MouseQuietSeconds ? null : Mouse.current;

            float x = 0;
            float y = 0;
            if (keyboard != null)
            {
                if (keyboard[Key.A].isPressed || keyboard[Key.LeftArrow].isPressed) x -= 1;
                if (keyboard[Key.D].isPressed || keyboard[Key.RightArrow].isPressed) x += 1;
                if (keyboard[Key.S].isPressed || keyboard[Key.DownArrow].isPressed) y -= 1;
                if (keyboard[Key.W].isPressed || keyboard[Key.UpArrow].isPressed) y += 1;
            }
            var move = new Vec2(x, y).Normalized;
            // A half-pulled stick walks at half speed.
            if (_move.Held && _move.Direction.LengthSquared > 0) move = _move.Direction;

            var aim = Vec2.Zero;
            bool attack = keyboard != null && keyboard[Key.Space].isPressed;
            if (_aim.Held)
            {
                aim = _aim.Direction;
                attack = true;
            }
            else if (mouse != null)
            {
                aim = Toward(camera, mouse.position.ReadValue(), player);
                attack |= mouse.leftButton.isPressed && !_mouseOverUi;
            }
            // Keyboard-only players, and an attack stick pressed without pulling, face where they walk. Standing still,
            // a zero aim leaves the facing as it was.
            if (aim.LengthSquared < 0.01f) aim = move;
            return (move, aim, attack);
        }

        // A browser gives keys only to the page that has its focus, but Unity counts the page unfocused whenever its
        // window is not the system's active one, and the Input System then drops keys until a click brings focus back
        // (the first keys after starting went unheard in the 2026-11-02 check). In a web build keys that arrive count,
        // and the keyboard lets go of any held key when the page loses focus, so a key released elsewhere does not
        // stay down. Call once at start.
        public static void HearKeysWithoutFocus()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (_hearingWithoutFocus) return;
            _hearingWithoutFocus = true;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            Application.focusChanged += focused =>
            {
                if (!focused && Keyboard.current != null) InputSystem.ResetDevice(Keyboard.current);
            };
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        static bool _hearingWithoutFocus;
#endif

        public static bool LeavePressed() => !Typing && Keyboard.current != null && Keyboard.current[Key.Escape].wasPressedThisFrame;

        // The bag's key, or I as well while no other action has it.
        public static bool BagPressed() =>
            KeyBindings.Pressed(KeyAction.Bag)
            || (KeyBindings.Capturing == null && !Typing && !KeyBindings.IsBound(Key.I) && Keyboard.current != null && Keyboard.current[Key.I].wasPressedThisFrame);

        public static bool MapPressed() => KeyBindings.Pressed(KeyAction.Map);

        // A screen's key (K skills, P passives, U the character, J the journal; Docs/UiRework.md U2).
        public static bool ScreenPressed(GameScreen screen) => ScreenStack.KeyOf(screen) is KeyAction action && KeyBindings.Pressed(action);

        public static bool MachinePressed() => KeyBindings.Pressed(KeyAction.Machine);

        // Space or Enter this frame: a talk on screen goes on (Docs/UiRework.md 4-2). Space is also the attack, which a
        // talk holds back while it is down (SpaceHeld).
        public static bool AdvancePressed()
        {
            var keyboard = Typing ? null : Keyboard.current;
            return keyboard != null && KeyBindings.Capturing == null
                && (keyboard[Key.Space].wasPressedThisFrame || keyboard[Key.Enter].wasPressedThisFrame || keyboard[Key.NumpadEnter].wasPressedThisFrame);
        }

        public static bool SpaceHeld => !Typing && Keyboard.current != null && Keyboard.current[Key.Space].isPressed;

        // Both sticks over the game. Call from OnGUI.
        public static void DrawTouch()
        {
            _move.Draw(Color.white);
            _aim.Draw(AimColor);
        }

        // A new finger, in UI points: a skill button's skill, or the move stick on the left half and the attack
        // stick on the right, unless that stick is taken or the UI owns the spot.
        static void Begin(int id, Vector2 point)
        {
            foreach (var (area, slot) in _skillButtons)
            {
                if (!area.Contains(point)) continue;
                _skillTaps.Add(slot);
                _ignored.Add(id);
                return;
            }
            foreach (var area in _potionButtons)
            {
                if (!area.Contains(point)) continue;
                _potionTapped = true;
                _ignored.Add(id);
                return;
            }
            foreach (var area in _rollButtons)
            {
                if (!area.Contains(point)) continue;
                _rollTapped = true;
                _ignored.Add(id);
                return;
            }
            foreach (var area in _swapButtons)
            {
                if (!area.Contains(point)) continue;
                _swapTapped = true;
                _ignored.Add(id);
                return;
            }
            foreach (var area in _artButtons)
            {
                if (!area.Contains(point)) continue;
                _artTapped = true;
                _artFinger = id;
                _ignored.Add(id);
                return;
            }
            foreach (var area in _ultimateButtons)
            {
                if (!area.Contains(point)) continue;
                _ultimateTapped = true;
                _ignored.Add(id);
                return;
            }
            foreach (var (area, slot) in _hotbarButtons)
            {
                if (!area.Contains(point)) continue;
                _hotbarTaps.Add(slot);
                _ignored.Add(id);
                return;
            }
            var stick = point.x < Ui.Width / 2 ? _move : _aim;
            if (Blocked(point) || stick.Held)
            {
                _ignored.Add(id);
                return;
            }
            stick.Finger = id;
            stick.Origin = stick.Now = point;
        }

        static Vec2 Toward(Camera camera, Vector2 screen, Vec2 player)
        {
            if (camera == null) return Vec2.Zero;
            Vector3 world = camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -camera.transform.position.z));
            return new Vec2(world.x - player.X, world.y - player.Y);
        }

        static void Disc(Sprite sprite, Vector2 center, float radius, Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(center.x - radius, center.y - radius, radius * 2, radius * 2), sprite.texture);
            GUI.color = previous;
        }

        static bool Held(int id)
        {
            foreach (var touch in _touches)
            {
                if (touch.Id == id) return true;
            }
            return false;
        }

        static bool Blocked(Vector2 point)
        {
            foreach (var area in _blocked)
            {
                if (area.Contains(point)) return true;
            }
            return false;
        }
    }
}
