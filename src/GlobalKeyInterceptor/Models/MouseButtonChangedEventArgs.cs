using System.Drawing;

namespace GlobalKeyInterceptor;

public class MouseButtonChangedEventArgs(MouseButton button, ButtonState state, MouseButtons pressedButtons, KeyModifier modifier, Point position)
    : MouseEventArgs(pressedButtons, modifier, position)
{
    /// <summary> Button whose state changed. </summary>
    public MouseButton Button { get; } = button;

    /// <summary> Intercepted state of the button. </summary>
    public ButtonState State { get; } = state;
}
