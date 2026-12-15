using System.Drawing;

namespace GlobalKeyInterceptor;

public class MouseMovedEventArgs(Point delta, MouseButtons pressedButtons, KeyModifier modifier, Point position)
    : MouseEventArgs(pressedButtons, modifier, position)
{
    /// <summary>
    /// Cursor displacement in screen coordinates since the previous intercepted mouse move, including handled moves.
    /// Positive X points right and positive Y points down. The first move has a zero delta.
    /// </summary>
    public Point Delta { get; } = delta;
}
