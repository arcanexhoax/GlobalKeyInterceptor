using GlobalKeyInterceptor;
using GlobalKeyInterceptor.Utils;

using var interceptor = new InputInterceptor();

interceptor.KeyChanged += OnKeyChanged;
interceptor.MouseButtonChanged += OnMouseButtonChanged;
interceptor.MouseWheel += OnMouseWheel;
interceptor.MouseMoved += OnMouseMoved;

interceptor.Start(InputDevice.Mouse);

Thread.Sleep(Timeout.Infinite);

void OnKeyChanged(object? sender, KeyChangedEventArgs e)
{
    Console.WriteLine($"{ShortcutUtils.ToFormattedString(e.Key, e.Modifier)} {e.State}");

    if (e is { Key: Key.R, Modifier: KeyModifier.Ctrl, State: ButtonState.Down })
    {
        Console.WriteLine("Handle Ctrl + R");

        // Prevent other applications from receiving this key input.
        e.IsHandled = true;
    }
}

void OnMouseButtonChanged(object? sender, MouseButtonChangedEventArgs e)
{
    var shortcut = $"{(e.Modifier is KeyModifier.None ? "" : $"{e.Modifier} + ")}{e.Button}";
    Console.WriteLine($"Mouse {e.Button} {e.State}. Shortcut: {shortcut}; {e.Position}");

    if (e is { Button: MouseButton.Left, Modifier: KeyModifier.Ctrl, State: ButtonState.Down })
    {
        Console.WriteLine("Handle Ctrl + LMB");

        // Prevent other applications from receiving this mouse input.
        e.IsHandled = true;
    }
}

void OnMouseWheel(object? sender, MouseWheelEventArgs e)
{
    var wheel = e.IsHorizontal ? "Horizontal Wheel" : "Wheel";
    var shortcut = $"{(e.Modifier is KeyModifier.None ? "" : $"{e.Modifier} + ")}{wheel}";
    Console.WriteLine($"Mouse \"{shortcut}\" {e.Delta}; {e.Position}");

    if (e is { IsHorizontal: false, Modifier: KeyModifier.Ctrl, Delta: > 0 })
    {
        Console.WriteLine("Handle Ctrl + Wheel Up");

        // Prevent other applications from receiving this mouse input.
        //e.IsHandled = true;
    }
}

void OnMouseMoved(object? sender, MouseMovedEventArgs e)
{
    var shortcut = $"{(e.Modifier is KeyModifier.None ? "" : $"{e.Modifier} + ")}Move";
    Console.WriteLine($"Mouse \"{shortcut}\" {e.Delta}; {e.Position}");

    if (e is { Modifier: KeyModifier.Ctrl, Delta.X: > 0 })
    {
        Console.WriteLine("Handle Ctrl + Mouse Move Right");

        // Prevent other applications from receiving this mouse input.
        e.IsHandled = true;
    }
}
