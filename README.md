## GlobalKeyInterceptor
![NET](https://img.shields.io/badge/.NET-Standard%202.0-%23512BD4)
[![Version](https://img.shields.io/nuget/vpre/GlobalKeyInterceptor.svg?label=NuGet)](https://www.nuget.org/packages/GlobalKeyInterceptor)
[![Downloads](https://img.shields.io/nuget/dt/GlobalKeyInterceptor.svg?label=Downloads)](https://www.nuget.org/packages/GlobalKeyInterceptor/)
[![License](https://img.shields.io/github/license/arcanexhoax/GlobalKeyInterceptor.svg?color=00b542&label=License)](https://raw.githubusercontent.com/arcanexhoax/GlobalKeyInterceptor/master/LICENSE)

It's a simple to use library that allows you to intercept keyboard and mouse input in the system.

## Features 
- Intercept key presses and releases, mouse button changes, wheel scrolling and mouse movement
- Inspect keyboard modifiers, pressed mouse buttons and cursor coordinates on mouse events
- Prevent intercepted input from reaching other applications with `IsHandled`
- Works on any Windows application platforms (WPF/WinForms/Console)

## Installation
Add the following string to the *.csproj* file:
```xml
<PackageReference Include="GlobalKeyInterceptor" Version="1.3.2" />
```

## Example
Add namespace
```cs
using GlobalKeyInterceptor;
```

### Intercept everything
```cs
using var interceptor = new InputInterceptor();

interceptor.KeyChanged += (_, e) =>
{
    Console.WriteLine($"{e.Modifier} + {e.Key} {e.State}");
};

interceptor.MouseButtonChanged += (_, e) => Console.WriteLine($"{e.Button} {e.State}; held: {e.PressedButtons}; {e.Modifier}; {e.Position}");
interceptor.MouseWheel += (_, e) => Console.WriteLine($"Wheel {e.Delta}; horizontal: {e.IsHorizontal}; {e.Position}");
interceptor.MouseMoved += (_, e) => Console.WriteLine($"Mouse {e.Position}; delta: {e.Delta}");

interceptor.Start();
```

### Filter and handle keyboard input
```cs
interceptor.KeyChanged += (_, e) =>
{
    if (e.Key != Key.R || e.Modifier != KeyModifier.Ctrl || e.State != ButtonState.Down)
        return;

    Console.WriteLine("Ctrl + R is down");

    // Prevent other applications from receiving this key input.
    e.IsHandled = true;
};
```

Handlers run synchronously on the library's background thread. Keep them short so `IsHandled` can take effect; use the UI dispatcher to update UI controls.

Full example you can find [here](https://github.com/arcanexhoax/GlobalKeyInterceptor/blob/main/samples/ConsoleApp/EntryPoint.cs) 
