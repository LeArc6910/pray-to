// Stand-ins for the parts of Input System 1.20 (com.unity.inputsystem, InputSystem/Unity.InputSystem.asmdef).
// Signatures are copied from the package source; nothing here runs.
using UnityEngine;

namespace UnityEngine.InputSystem.Controls
{
    public class InputControl<TValue> where TValue : struct
    {
        public TValue ReadValue() => default;
    }

    public class ButtonControl : InputControl<float>
    {
        public bool isPressed => false;
        public bool wasPressedThisFrame => false;
        public bool wasReleasedThisFrame => false;
    }

    public class KeyControl : ButtonControl
    {
        public UnityEngine.InputSystem.Key keyCode { get; set; }
    }

    public class Vector2Control : InputControl<Vector2>
    {
    }

    public class DeltaControl : Vector2Control
    {
    }

    public class IntegerControl : InputControl<int>
    {
    }

    public class TouchPressControl : ButtonControl
    {
    }

    // The real class is an InputControl<TouchState>; only the child controls are used.
    public class TouchControl
    {
        public TouchPressControl press { get; set; }
        public IntegerControl touchId { get; set; }
        public Vector2Control position { get; set; }
    }
}

namespace UnityEngine.InputSystem.Utilities
{
    using System.Collections;
    using System.Collections.Generic;

    public struct ReadOnlyArray<TValue> : IReadOnlyList<TValue>
    {
        public int Count => 0;
        public TValue this[int index] => default;
        public IEnumerator<TValue> GetEnumerator() => null;
        IEnumerator IEnumerable.GetEnumerator() => null;
    }
}

namespace UnityEngine.InputSystem
{
    using UnityEngine.InputSystem.Controls;

    public enum Key
    {
        None,
        Space,
        Enter,
        Tab,
        I,
        X,
        V,
        M,
        Q,
        E,
        R,
        F,
        G,
        C,
        A,
        D,
        S,
        W,
        Escape,
        LeftArrow,
        RightArrow,
        UpArrow,
        DownArrow,
        Digit1,
        Digit2,
        Digit3,
        Digit4,
        Digit5,
        Digit6,
        LeftShift,
        K,
        P,
        J,
        U,
        NumpadEnter,
        T,
        F1,
        Z,
        RightShift,
    }

    public class InputDevice
    {
    }

    public class InputSettings : ScriptableObject
    {
        public enum BackgroundBehavior
        {
            ResetAndDisableNonBackgroundDevices = 0,
            ResetAndDisableAllDevices = 1,
            IgnoreFocus = 2,
        }

        public BackgroundBehavior backgroundBehavior { get; set; }
    }

    public static partial class InputSystem
    {
        public static InputSettings settings { get; set; }

        public static void ResetDevice(InputDevice device, bool alsoResetDontResetControls = false)
        {
        }
    }

    public class Keyboard : InputDevice
    {
        public static Keyboard current { get; private set; }
        public KeyControl this[Key key] => null;
        public UnityEngine.InputSystem.Utilities.ReadOnlyArray<KeyControl> allKeys => default;
    }

    public class Touchscreen
    {
        public static Touchscreen current { get; internal set; }
        public UnityEngine.InputSystem.Utilities.ReadOnlyArray<TouchControl> touches { get; protected set; }
    }

    public class Mouse
    {
        public static Mouse current { get; private set; }
        public ButtonControl leftButton { get; protected set; }
        public ButtonControl rightButton { get; protected set; }
        public Vector2Control position { get; protected set; }
        public DeltaControl scroll { get; protected set; }
    }
}
