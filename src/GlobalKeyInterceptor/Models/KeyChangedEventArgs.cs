using System;

namespace GlobalKeyInterceptor;

public class KeyChangedEventArgs(Key key, KeyModifier modifier, ButtonState state) : EventArgs
{
    /// <summary> Intercepted key. </summary>
    public Key Key { get; } = key;

    /// <summary> Modifiers held when the key is intercepted. </summary>
    public KeyModifier Modifier { get; } = modifier;

    /// <summary> Intercepted state of the key. </summary>
    public ButtonState State { get; } = state;

    /// <summary> Prevents other applications from receiving the intercepted key input. </summary>
    public bool IsHandled { get; set; }
}
