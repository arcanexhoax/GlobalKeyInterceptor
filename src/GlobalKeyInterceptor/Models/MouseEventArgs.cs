using System;
using System.Drawing;

namespace GlobalKeyInterceptor;

public class MouseEventArgs(MouseButtons pressedButtons, KeyModifier modifier, Point position) : EventArgs
{
    /// <summary> Buttons held at this event, including the intercepted button's new state. </summary>
    public MouseButtons PressedButtons { get; } = pressedButtons;

    /// <summary> Keyboard modifiers held when the mouse input is intercepted. </summary>
    public KeyModifier Modifier { get; } = modifier;

    /// <summary> Cursor position in screen coordinates. </summary>
    public Point Position { get; } = position;

    /// <summary> Prevents other applications from receiving the intercepted mouse input. </summary>
    public bool IsHandled { get; set; }
}
