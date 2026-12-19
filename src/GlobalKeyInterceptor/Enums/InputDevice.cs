using System;

namespace GlobalKeyInterceptor;

/// <summary> Input devices that can be intercepted simultaneously. </summary>
[Flags]
public enum InputDevice
{
    None = 0,
    Keyboard = 1,
    Mouse = 2,
    All = Keyboard | Mouse
}
