using System.Drawing;

namespace GlobalKeyInterceptor;

public class MouseWheelEventArgs(int delta, bool isHorizontal, MouseButtons pressedButtons, KeyModifier modifier, Point position)
    : MouseEventArgs(pressedButtons, modifier, position)
{
    /// <summary>
    /// Signed wheel delta, with 120 units per wheel detent. Positive values indicate scrolling up or right.
    /// </summary>
    public int Delta { get; } = delta;

    /// <summary> Whether this event represents horizontal scrolling. </summary>
    public bool IsHorizontal { get; } = isHorizontal;
}
