using System;

namespace GlobalKeyInterceptor;

public class KeyChangedEventArgs(Key key, KeyModifier modifier, ButtonState state) : EventArgs
{
    /// <summary>
    /// Intercepted key, including its specific variant when available, such as <see cref="Key.StandardEnter"/>
    /// or <see cref="Key.NumEnter"/> instead of <see cref="Key.Enter"/>.
    /// </summary>
    /// <remarks>
    /// Use method <see cref="Utils.KeyExtensions.GetBaseKey(Key)"/> to get the original Windows virtual-key value.
    /// <br/>For example, <c>e.Key.GetBaseKey()</c> returns <see cref="Key.Enter"/> for either Enter variant.
    /// </remarks>
    public Key Key { get; } = key;

    /// <summary> Modifiers held when the key is intercepted. </summary>
    public KeyModifier Modifier { get; } = modifier;

    /// <summary> Intercepted state of the key. </summary>
    public ButtonState State { get; } = state;

    /// <summary> Prevents other applications from receiving the intercepted key input. </summary>
    public bool IsHandled { get; set; }
}
