using GlobalKeyInterceptor.Enums;
using GlobalKeyInterceptor.Models;
using GlobalKeyInterceptor.Native;
using GlobalKeyInterceptor.Utils;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;

namespace GlobalKeyInterceptor;

public interface IInputInterceptor : IDisposable
{
    /// <summary>
    /// Gets whether interception has been started and has not been stopped.
    /// </summary>
    bool IsRunning { get; }

    /// <summary>
    /// An event that invokes when any key is pressed or released.
    /// Handlers run on the library's background thread. Use the UI dispatcher to update UI controls.
    /// </summary>
    /// <remarks>
    /// <b>Warning:</b> Using long-running operations in the event handler may cause <see cref="KeyChangedEventArgs.IsHandled"/> to not work properly.
    /// Use another thread or task to perform long-running operations inside the event handler.
    /// <code language="csharp">
    /// private void OnKeyChanged(object? sender, KeyChangedEventArgs e)
    /// {
    ///    Task.Run(LongRunningOperation);
    ///    e.IsHandled = true;
    /// }
    /// </code>
    /// </remarks>
    event EventHandler<KeyChangedEventArgs> KeyChanged;

    /// <summary>
    /// Invoked when a mouse button is pressed or released.
    /// Handlers run on the library's background thread and must return promptly for IsHandled to take effect.
    /// </summary>
    event EventHandler<MouseButtonChangedEventArgs> MouseButtonChanged;

    /// <summary>
    /// Invoked when the vertical or horizontal mouse wheel is scrolled.
    /// Handlers run on the library's background thread and must return promptly for IsHandled to take effect.
    /// </summary>
    event EventHandler<MouseWheelEventArgs> MouseWheel;

    /// <summary>
    /// Invoked when the mouse moves, with its position and displacement in screen coordinates.
    /// Handlers run on the library's background thread and must return promptly for IsHandled to take effect.
    /// </summary>
    event EventHandler<MouseMovedEventArgs> MouseMoved;

    /// <summary>
    /// Starts intercepting input from the specified devices. Both devices are intercepted by default.
    /// </summary>
    /// <remarks>Stop interception before starting with a different set of devices.</remarks>
    /// <param name="devices">The devices to intercept. Must contain at least one supported device.</param>
    void Start(InputDevice devices = InputDevice.All);

    /// <summary>
    /// Stops intercepting input while preserving event subscriptions.
    /// </summary>
    void Stop();
}

/// <summary>
/// A class that allows you to intercept input in the system.
/// </summary>
public class InputInterceptor : IInputInterceptor
{
    private readonly Func<InputDevice, INativeInterceptor> _interceptorFactory;
    private readonly IKeyUtilsService _keyUtilsService;

    private INativeInterceptor _interceptor;
    private HashSet<Key> _pressedModifierKeys;
    private InputDevice _devices;
    private MouseButtons? _pressedMouseButtons;
    private Point? _previousMousePosition;
    private bool _disposed;

    /// <inheritdoc/>
    public bool IsRunning => _interceptor != null;

    /// <inheritdoc/>
    public event EventHandler<KeyChangedEventArgs> KeyChanged;

    /// <inheritdoc/>
    public event EventHandler<MouseButtonChangedEventArgs> MouseButtonChanged;

    /// <inheritdoc/>
    public event EventHandler<MouseWheelEventArgs> MouseWheel;

    /// <inheritdoc/>
    public event EventHandler<MouseMovedEventArgs> MouseMoved;

    /// <summary>
    /// Creates an interceptor instance. Subscribe to events and call <see cref="Start"/> to receive input.
    /// </summary>
    public InputInterceptor() : this(devices => new NativeInterceptor(devices), new KeyUtilsService()) { }

    internal InputInterceptor(Func<InputDevice, INativeInterceptor> interceptorFactory, IKeyUtilsService keyUtilsService)
    {
        _interceptorFactory = interceptorFactory;
        _keyUtilsService = keyUtilsService;
    }

    /// <inheritdoc/>
    public void Start(InputDevice devices = InputDevice.All)
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(InputInterceptor));

        if (devices is <= InputDevice.None or > InputDevice.All)
            throw new ArgumentOutOfRangeException(nameof(devices));

        if (IsRunning)
        {
            if (_devices != devices)
                throw new InvalidOperationException("Stop interception before changing devices.");

            return;
        }

        _pressedModifierKeys = null;
        _pressedMouseButtons = null;
        _previousMousePosition = null;

        _interceptor = _interceptorFactory(devices);
        _devices = devices;

        if (devices.HasFlag(InputDevice.Keyboard))
            _interceptor.KeyPressed += OnKeyPressed;
        if (devices.HasFlag(InputDevice.Mouse))
            _interceptor.MouseAction += OnMouseAction;
    }

    /// <inheritdoc/>
    public void Stop()
    {
        if (!IsRunning)
            return;

        _interceptor.KeyPressed -= OnKeyPressed;
        _interceptor.MouseAction -= OnMouseAction;
        _interceptor.Dispose();
        _interceptor = null;
        _devices = InputDevice.None;
    }

    private void OnKeyPressed(object sender, NativeKeyHookedEventArgs e)
    {
        var state = e.KeyState.ToButtonState();
        var baseKey = (Key)e.KeyData.VirtualCode;
        var pressedKey = GetPressedKey(baseKey, e.KeyData.Flags);

        if (baseKey.IsModifier())
        {
            var pressedModifierKeys = GetPressedModifierKeys();

            if (state == ButtonState.Down)
                pressedModifierKeys.Add(baseKey);
            else
                pressedModifierKeys.Remove(baseKey);
        }

        var pressedModifier = GetPressedModifiers(pressedKey);

        Debug.WriteLine($"Key {pressedKey}. State: {state}");

        var keyChangedEventArgs = new KeyChangedEventArgs(pressedKey, pressedModifier, state);

        KeyChanged?.Invoke(this, keyChangedEventArgs);
        e.Handled |= keyChangedEventArgs.IsHandled;
    }

    private void OnMouseAction(object sender, NativeMouseHookedEventArgs e)
    {
        _pressedMouseButtons ??= _keyUtilsService.PressedMouseButtons;

        var pressedButtons = _pressedMouseButtons.Value;
        var modifier = GetPressedModifiers();
        var position = e.MouseData.Position;
        MouseEventArgs eventArgs;

        switch (e.MouseMessage)
        {
            case NativeMouseMessage.Move:
                var moveDelta = _previousMousePosition is { X: var prevX, Y: var prevY }
                    ? new Point(position.X - prevX, position.Y - prevY)
                    : Point.Empty;
                _previousMousePosition = position;

                var moveArgs = new MouseMovedEventArgs(moveDelta, pressedButtons, modifier, position);
                eventArgs = moveArgs;

                MouseMoved?.Invoke(this, moveArgs);
                break;

            case NativeMouseMessage.Wheel:
            case NativeMouseMessage.HorizontalWheel:
                var delta = unchecked((short)(e.MouseData.MouseData >> 16));
                var isHorizontal = e.MouseMessage == NativeMouseMessage.HorizontalWheel;
                var wheelArgs = new MouseWheelEventArgs(delta, isHorizontal, pressedButtons, modifier, position);

                eventArgs = wheelArgs;
                MouseWheel?.Invoke(this, wheelArgs);
                break;

            default:
                var (button, state) = GetMouseButton(e.MouseMessage, e.MouseData.MouseData);

                if (button == MouseButton.None)
                    return;

                var buttonFlag = button.ToMouseButtons();
                pressedButtons = state == ButtonState.Down ? pressedButtons | buttonFlag : pressedButtons & ~buttonFlag;
                _pressedMouseButtons = pressedButtons;

                var buttonArgs = new MouseButtonChangedEventArgs(button, state, pressedButtons, modifier, position);
                eventArgs = buttonArgs;
                MouseButtonChanged?.Invoke(this, buttonArgs);
                break;
        }

        e.Handled |= eventArgs.IsHandled;
    }

    private Key GetPressedKey(Key key, int flags)
    {
        var vkCode = (int)key.GetBaseKey();
        var isExtended = (flags & 0x01) != 0;
        var offset = isExtended ? 0x200 : 0x100;
        var customKey = (Key)(vkCode | offset);

        return Enum.IsDefined(typeof(Key), customKey) ? customKey : key;
    }

    private (MouseButton button, ButtonState state) GetMouseButton(NativeMouseMessage message, uint mouseData)
    {
        var xbutton = (mouseData >> 16) switch
        {
            1 => MouseButton.XButton1,
            2 => MouseButton.XButton2,
            _ => MouseButton.None
        };

        return message switch
        {
            NativeMouseMessage.LeftButtonDown => (MouseButton.Left, ButtonState.Down),
            NativeMouseMessage.LeftButtonUp => (MouseButton.Left, ButtonState.Up),
            NativeMouseMessage.RightButtonDown => (MouseButton.Right, ButtonState.Down),
            NativeMouseMessage.RightButtonUp => (MouseButton.Right, ButtonState.Up),
            NativeMouseMessage.MiddleButtonDown => (MouseButton.Middle, ButtonState.Down),
            NativeMouseMessage.MiddleButtonUp => (MouseButton.Middle, ButtonState.Up),
            NativeMouseMessage.XButtonDown => (xbutton, ButtonState.Down),
            NativeMouseMessage.XButtonUp => (xbutton, ButtonState.Up),
            _ => (MouseButton.None, default)
        };
    }

    private KeyModifier GetPressedModifiers(Key pressedKey = default)
    {
        var pressedModifier = KeyModifier.None;

        // If a modifier specified as a key, then we ignore it as a modifier
        foreach (var key in GetPressedModifierKeys())
        {
            if (!pressedKey.IsCtrl() && key.IsCtrl())
                pressedModifier |= KeyModifier.Ctrl;
            if (!pressedKey.IsShift() && key.IsShift())
                pressedModifier |= KeyModifier.Shift;
            if (!pressedKey.IsAlt() && key.IsAlt())
                pressedModifier |= KeyModifier.Alt;
            if (!pressedKey.IsWin() && key.IsWin())
                pressedModifier |= KeyModifier.Win;
        }

        return pressedModifier;
    }

    private HashSet<Key> GetPressedModifierKeys()
    {
        if (!_devices.HasFlag(InputDevice.Keyboard))
            return _keyUtilsService.PressedModifierKeys;

        return _pressedModifierKeys ??= _keyUtilsService.PressedModifierKeys;
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            Stop();
            _disposed = true;

            KeyChanged = null;
            MouseButtonChanged = null;
            MouseWheel = null;
            MouseMoved = null;
        }
    }
}
