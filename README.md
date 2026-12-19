<p align="center">
  <img src="./docs/logo.png" width="200" alt="GlobalKeyInterceptor logo">
</p>

<h1 align="center">GlobalKeyInterceptor</h1>

<p align="center">Global keyboard and mouse interception for .NET on Windows.</p>

<p align="center">
  <img src="https://img.shields.io/badge/Platform-Windows-0078D4" alt="Windows">
  <img src="https://img.shields.io/badge/.NET-Standard%202.0-512BD4" alt=".NET Standard 2.0">
  <a href="https://www.nuget.org/packages/GlobalKeyInterceptor"><img src="https://img.shields.io/nuget/vpre/GlobalKeyInterceptor.svg?label=NuGet" alt="NuGet version"></a>
  <a href="https://www.nuget.org/packages/GlobalKeyInterceptor"><img src="https://img.shields.io/nuget/dt/GlobalKeyInterceptor.svg?label=Downloads" alt="NuGet downloads"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/License-MIT-00b542" alt="MIT license"></a>
</p>

Listen to input while another application has focus, inspect shortcuts and mouse gestures, or suppress individual events before they reach other applications. Works in any Windows .NET application, including console, WPF and WinForms apps.

- **Keyboard:** key down/up, left/right modifiers, standard and numpad key variants.
- **Mouse:** five buttons, vertical/horizontal wheel, screen position and movement delta.
- **Utilities:** classify keys, obtain base virtual-key values and query Windows keyboard/mouse state.

[Installation](#installation) · [Lifecycle](#lifecycle) · [Keyboard](#keyboard) · [Mouse](#mouse) · [Utilities](#utilities) · [Threading](#threading-and-input-suppression)

## Installation

Install the NuGet package using the .NET CLI:

```sh
dotnet add package GlobalKeyInterceptor
```

## Lifecycle

Subscribe to events, then choose one of these options:

```csharp
// Keyboard and mouse
interceptor.Start();
```

```csharp
// Keyboard only
interceptor.Start(InputDevice.Keyboard);
```

```csharp
// Mouse only
interceptor.Start(InputDevice.Mouse);
```

`Stop()` pauses interception without removing your event handlers. Call `Start()` to resume, or pass a different device selection:

```csharp
interceptor.Stop();
interceptor.Start(InputDevice.Mouse);
```

Use `IsRunning` to check whether interception is active.
Dispose the interceptor when finished.

## Keyboard

### Event data

`KeyChanged` supplies `KeyChangedEventArgs`:

| Property | Meaning |
| --- | --- |
| `Key` | Intercepted key, including a specific standard/numpad or left/right variant when available. |
| `State` | `ButtonState.Down` or `ButtonState.Up`. |
| `Modifier` | Held `KeyModifier` flags: `Ctrl`, `Shift`, `Alt`, `Win`; `None` when absent. |
| `IsHandled` | Set to `true` before returning to suppress this event. |

### Standard keys and numpad variants

For **Enter**, **Delete**, **Insert**, **Home**, **End**, **PageUp**, **PageDown** and **arrow keys**, `KeyChanged` always returns a custom `Standard*` or `Num*` value identifying the key location. For example, **Enter** is reported as `Key.StandardEnter` or `Key.NumEnter`, never `Key.Enter`.

Use `GetBaseKey()` to obtain the original Windows virtual-key value. Both **Enter** variants, for example, map to `Key.Enter`:

```csharp
using GlobalKeyInterceptor.Utils;

interceptor.KeyChanged += (_, e) =>
{
    var baseKey = e.Key.GetBaseKey();

    if (baseKey == Key.Enter && e.State == ButtonState.Down)
        Console.WriteLine($"{e.Key} -> {baseKey}");
};

// Main Enter key:   StandardEnter -> Enter
// Numpad Enter key: NumEnter -> Enter
```

### Modifiers

The modifier family of the key itself is excluded from `Modifier`. Examples:

- **LeftCtrl** on its own produces `Key.LeftCtrl` with `KeyModifier.None`.
- **R** pressed while **LeftCtrl** is held produces `Key.R` with `KeyModifier.Ctrl`.
- **LeftAlt** pressed while **LeftCtrl** is held produces `Key.LeftAlt` with `KeyModifier.Ctrl`, representing **Ctrl + LeftAlt**.

Use equality for an exact shortcut, or a flag check to allow additional modifiers:

```csharp
// Exactly Ctrl + Shift, with no Alt or Win.
var exactCtrlShift = e.Modifier == (KeyModifier.Ctrl | KeyModifier.Shift);
// Ctrl, possibly together with other modifiers.
var includesCtrl = e.Modifier.HasFlag(KeyModifier.Ctrl);
```

### Listen to keyboard input

A complete console example that intercepts **Ctrl + R** and leaves other input alone:

```csharp
using System;
using GlobalKeyInterceptor;

using var interceptor = new InputInterceptor();

interceptor.KeyChanged += (_, e) =>
{
    if (e is { Key: Key.R, Modifier: KeyModifier.Ctrl, State: ButtonState.Down })
    {
        e.IsHandled = true;
        Console.WriteLine("Ctrl + R intercepted");
    }
};

interceptor.Start(InputDevice.Keyboard);

Console.WriteLine("Listening. Press Enter to stop.");
Console.ReadLine();
```

See the [full example](samples/ConsoleApp/EntryPoint.cs).

## Mouse

### Events and shared context

All mouse event arguments inherit from `MouseEventArgs` and expose:

| Property | Meaning |
| --- | --- |
| `Position` | `System.Drawing.Point` in screen coordinates. |
| `PressedButtons` | Held `MouseButtons` flags, including the changed button's new state. |
| `Modifier` | Held keyboard modifier flags. |
| `IsHandled` | Set to `true` before returning to suppress this mouse event. |

| Event | Argument type | Additional properties |
| --- | --- | --- |
| `MouseButtonChanged` | `MouseButtonChangedEventArgs` | `Button`: `Left`, `Right`, `Middle`, `XButton1`, `XButton2`; `State`: `Down` or `Up`. |
| `MouseWheel` | `MouseWheelEventArgs` | Signed `Delta` and `IsHorizontal`. Positive means up or right; 120 units represent one wheel detent. Preserve smaller deltas from fine scrolling. |
| `MouseMoved` | `MouseMovedEventArgs` | `Delta`: displacement since the previous intercepted move. Positive X points right; positive Y points down. The first move after each start has zero delta. |

Enum `MouseButton` identifies one button; `MouseButtons` is a flags enum for combinations. Use `PressedButtons.HasFlag(MouseButtons.Left)` to check whether the left button is held.

### Listen to mouse input

With keyboard interception enabled, modifiers are tracked from intercepted key events, including suppressed ones. In mouse-only mode, modifiers are queried from Windows for each mouse event. 
Mouse buttons are tracked from intercepted button changes, and handled moves still update the position used for the next delta. Event context therefore describes intercepted input, including events that other applications never receive.

```csharp
using System;
using GlobalKeyInterceptor;

using var interceptor = new InputInterceptor();

interceptor.MouseButtonChanged += (_, e) =>
    Console.WriteLine($"{e.Button} {e.State}; held: {e.PressedButtons}");

interceptor.MouseWheel += (_, e) =>
    Console.WriteLine($"Wheel: {e.Delta}; horizontal: {e.IsHorizontal}");

interceptor.MouseMoved += (_, e) =>
{
    if (e.PressedButtons.HasFlag(MouseButtons.Left))
        Console.WriteLine($"Dragging at {e.Position}; delta: {e.Delta}");
};

interceptor.Start(InputDevice.Mouse);

Console.WriteLine("Listening. Press Enter to stop.");
Console.ReadLine();
```

See the [full example](samples/ConsoleApp/EntryPoint.cs).

## Utilities

Import `GlobalKeyInterceptor.Utils` for these helpers.

### Key extensions

| Method | Description |
| --- | --- |
| `IsCtrl()` | Matches `Ctrl`, `LeftCtrl` or `RightCtrl`. |
| `IsShift()` | Matches `Shift`, `LeftShift` or `RightShift`. |
| `IsAlt()` | Matches `Alt`, `LeftAlt` or `RightAlt`. |
| `IsWin()` | Matches `LeftWindows` or `RightWindows`. |
| `IsModifier()` | Checks whether the key is Ctrl, Shift, Alt or Windows. |
| `IsDigit()` | Matches `D0`–`D9`, excluding numpad digits. |
| `IsFunctionKey()` | Matches `F1`–`F24`. |
| `IsNumpadDigit()` | Matches `Num0`–`Num9`. |
| `IsNumpadKey()` | Matches numpad digits, operators, NumLock and custom `Num*` variants. |
| `IsArrowKey()` | Matches arrow keys, including their `Standard*` and `Num*` variants. |
| `IsNavigationKey()` | Matches Home, End, Insert, Delete, PageUp and PageDown, including their `Standard*` and `Num*` variants. |
| `IsLetter()` | Matches `A`–`Z`. |
| `IsCharacterKey()` | Matches letters, digits, space, punctuation and all keys matched by `IsNumpadKey()`. |
| `GetBaseKey()` | Returns the Windows virtual-key value by removing custom standard/numpad offsets; for example, `NumEnter` becomes `Enter`. Left/right modifiers remain unchanged: `RightCtrl` stays `RightCtrl`, not `Ctrl`. |

### Windows state queries

These `KeyUtils` members query Windows directly; no interceptor instance is required.

| Member | Description |
| --- | --- |
| `IsKeyPressed(key)` | Checks whether the specified Windows virtual key is pressed. For custom `Standard*`/`Num*` values, call `GetBaseKey()` first: `KeyUtils.IsKeyPressed(key.GetBaseKey())`. |
| `IsMouseButtonPressed(button)` | Checks whether the specified mouse button is pressed. |
| `PressedModifierKeys` | Returns a `HashSet<Key>` of held left/right modifier keys. |
| `PressedMouseButtons` | Returns held mouse buttons as `MouseButtons` flags. |

Windows state queries are separate from the interceptor's tracked state and can differ when input is suppressed.

## Threading and input suppression

- Handlers run synchronously on the library's background hook thread. Dispatch UI updates to your application's UI thread.
- Set `IsHandled` before the handler returns. Setting it after an `await` or inside `Task.Run` is too late to reliably suppress that event.
- Keep handlers short. Move expensive work to a queue or another task; slow handlers delay input and can prevent suppression from working correctly.
- Suppression is per event. Handling a down event does not automatically handle its corresponding up event or future repeated down events.
