using System;

namespace GlobalKeyInterceptor;

/// <summary> Keyboard modifiers that can be held simultaneously. </summary>
[Flags]
public enum KeyModifier
{
    None = 0,
    Ctrl = 1,
    Alt = 2,
    Shift = 4,
    Win = 8
}
