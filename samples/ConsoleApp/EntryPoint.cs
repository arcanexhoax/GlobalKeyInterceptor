using GlobalKeyInterceptor;

namespace ConsoleApp;

internal class EntryPoint
{
    static void Main()
    {
        using var interceptor = new KeyInterceptor();

        // Intercepts specific shortcuts
        interceptor.RegisterShortcut(new Shortcut(Key.R, state: ButtonState.Down), () => Console.WriteLine("R is down"));
        interceptor.RegisterShortcut(new Shortcut(Key.Alt, KeyModifier.Ctrl), () => Console.WriteLine("Modifier + Modifier as a simple key"));
        interceptor.RegisterShortcut(new Shortcut(Key.D, KeyModifier.Ctrl | KeyModifier.Alt | KeyModifier.Shift | KeyModifier.Win), () =>
        {
            Console.WriteLine("Every modifier + D");

            // Return true if you want to "eat" the pressed key
            return true;
        });

        // Intercepts all pressed keys and shortcuts
        interceptor.ShortcutPressed += OnShortcutPressed;

        Thread.Sleep(Timeout.Infinite);
    }

    private static void OnShortcutPressed(object? sender, ShortcutPressedEventArgs e)
    {
        Console.WriteLine($"{e.Shortcut.ToFormattedString()} {e.Shortcut.State}");

        // You can also "eat" the pressed key by setting IsHandled to true
        e.IsHandled = false;
    }
}
