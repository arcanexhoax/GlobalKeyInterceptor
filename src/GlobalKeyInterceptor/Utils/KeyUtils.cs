using GlobalKeyInterceptor.Native;
using System.Collections.Generic;

namespace GlobalKeyInterceptor.Utils;

public static class KeyUtils
{
    /// <summary>
    /// Get all currently pressed left and right modifier keys.
    /// </summary>
    public static HashSet<Key> PressedModifierKeys
    {
        get
        {
            var keys = new HashSet<Key>();

            if (IsKeyPressed(Key.LeftCtrl))
                keys.Add(Key.LeftCtrl);
            if (IsKeyPressed(Key.RightCtrl))
                keys.Add(Key.RightCtrl);
            if (IsKeyPressed(Key.LeftShift))
                keys.Add(Key.LeftShift);
            if (IsKeyPressed(Key.RightShift))
                keys.Add(Key.RightShift);
            if (IsKeyPressed(Key.LeftAlt))
                keys.Add(Key.LeftAlt);
            if (IsKeyPressed(Key.RightAlt))
                keys.Add(Key.RightAlt);
            if (IsKeyPressed(Key.LeftWindows))
                keys.Add(Key.LeftWindows);
            if (IsKeyPressed(Key.RightWindows))
                keys.Add(Key.RightWindows);

            return keys;
        }
    }

    /// <summary>
    /// Get all currently pressed mouse buttons
    /// </summary>
    public static MouseButtons PressedMouseButtons
    {
        get
        {
            var buttons = MouseButtons.None;

            if (IsMouseButtonPressed(MouseButton.Left))
                buttons |= MouseButtons.Left;
            if (IsMouseButtonPressed(MouseButton.Right))
                buttons |= MouseButtons.Right;
            if (IsMouseButtonPressed(MouseButton.Middle))
                buttons |= MouseButtons.Middle;
            if (IsMouseButtonPressed(MouseButton.XButton1))
                buttons |= MouseButtons.XButton1;
            if (IsMouseButtonPressed(MouseButton.XButton2))
                buttons |= MouseButtons.XButton2;

            return buttons;
        }
    }

    /// <summary>
    /// Check if the specified key is pressed
    /// </summary>
    public static bool IsKeyPressed(Key key) => (NativeMethods.GetAsyncKeyState((uint)key) & 0x8000) > 0;

    /// <summary>
    /// Check if the specified mouse button is pressed
    /// </summary>
    public static bool IsMouseButtonPressed(MouseButton button) => (NativeMethods.GetAsyncKeyState((uint)button) & 0x8000) > 0;
}

internal interface IKeyUtilsService
{
    HashSet<Key> PressedModifierKeys { get; }
    MouseButtons PressedMouseButtons { get; }
}

internal class KeyUtilsService : IKeyUtilsService
{
    public HashSet<Key> PressedModifierKeys => KeyUtils.PressedModifierKeys;

    public MouseButtons PressedMouseButtons => KeyUtils.PressedMouseButtons;
}
