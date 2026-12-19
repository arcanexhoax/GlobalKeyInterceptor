using System;

namespace GlobalKeyInterceptor;

/// <summary> Mouse buttons that can be held simultaneously. </summary>
[Flags]
public enum MouseButtons
{
    None = 0,
    Left = 1,
    Right = 2,
    Middle = 4,
    XButton1 = 8,
    XButton2 = 16
}
