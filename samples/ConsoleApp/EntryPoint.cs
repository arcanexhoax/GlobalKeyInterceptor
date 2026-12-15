using GlobalKeyInterceptor;

using var interceptor = new InputInterceptor();

interceptor.KeyChanged += OnKeyChanged;
interceptor.MouseButtonChanged += (_, e) => Console.WriteLine($"Mouse {e.Button} {e.State}; held: {e.PressedButtons}; {e.Modifier}; {e.Position}");
interceptor.MouseWheel += (_, e) => Console.WriteLine($"Wheel {e.Delta}; horizontal: {e.IsHorizontal}; {e.Position}");
interceptor.MouseMoved += (_, e) => Console.WriteLine($"Mouse {e.Position}; delta: {e.Delta}");

Thread.Sleep(Timeout.Infinite);

void OnKeyChanged(object? sender, KeyChangedEventArgs e)
{
    Console.WriteLine($"{e.Modifier} + {e.Key} {e.State}");

    if (e is { Key: Key.R, Modifier: KeyModifier.Ctrl, State: ButtonState.Down })
    {
        Console.WriteLine("Ctrl + R is down");

        // Prevent other applications from receiving this key input.
        e.IsHandled = true;
    }
}
