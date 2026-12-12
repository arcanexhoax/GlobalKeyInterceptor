using System;

namespace GlobalKeyInterceptor.Utils;

public static class MouseButtonExtensions
{
    extension(MouseButton button)
    {
        /// <summary> Converts a mouse button identifier to its corresponding flag. </summary>
        public MouseButtons ToMouseButtons()
        {
            return button switch
            {
                MouseButton.None => MouseButtons.None,
                MouseButton.Left => MouseButtons.Left,
                MouseButton.Right => MouseButtons.Right,
                MouseButton.Middle => MouseButtons.Middle,
                MouseButton.XButton1 => MouseButtons.XButton1,
                MouseButton.XButton2 => MouseButtons.XButton2,
                _ => throw new ArgumentOutOfRangeException(nameof(button), button, "Unknown mouse button.")
            };
        }
    }
}
