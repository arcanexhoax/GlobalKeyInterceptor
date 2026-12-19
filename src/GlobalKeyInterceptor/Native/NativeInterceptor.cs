using GlobalKeyInterceptor.Enums;
using GlobalKeyInterceptor.Models;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace GlobalKeyInterceptor.Native;

internal delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);

internal interface INativeInterceptor : IDisposable
{
    event EventHandler<NativeKeyHookedEventArgs> KeyPressed;
    event EventHandler<NativeMouseHookedEventArgs> MouseAction;
}

internal class NativeInterceptor : INativeInterceptor, IDisposable
{
    public const int WH_KEYBOARD_LL = 13;
    public const int WH_MOUSE_LL = 14;

    private readonly InputDevice _devices;
    private readonly Thread _thread;

    private IntPtr _keyboardHookHandle;
    private IntPtr _mouseHookHandle;
    private IntPtr _user32LibraryHandle;
    private HookProc _keyboardHookProc;
    private HookProc _mouseHookProc;
    private uint _threadId;

    public event EventHandler<NativeKeyHookedEventArgs> KeyPressed;
    public event EventHandler<NativeMouseHookedEventArgs> MouseAction;

    public NativeInterceptor(InputDevice devices)
    {
        _devices = devices;

        var started = new TaskCompletionSource<bool>();

        _thread = new Thread(() => RunMessageLoop(started)) { IsBackground = true };
        _thread.Start();

        try
        {
            started.Task.GetAwaiter().GetResult();
        }
        catch
        {
            _thread.Join();
            throw;
        }
    }

    private void RunMessageLoop(TaskCompletionSource<bool> started)
    {
        try
        {
            _threadId = NativeMethods.GetCurrentThreadId();
            NativeMethods.PeekMessage(out _, IntPtr.Zero, 0, 0, 0);
            InitializeHook();
            started.SetResult(true);

            while (true)
            {
                int result = NativeMethods.GetMessage(out var msg, IntPtr.Zero, 0, 0);

                if (result == -1)
                    throw new Win32Exception(Marshal.GetLastWin32Error());
                if (result == 0)
                    break;

                NativeMethods.TranslateMessage(ref msg);
                NativeMethods.DispatchMessage(ref msg);
            }
        }
        catch (Exception ex)
        {
            if (!started.TrySetException(ex))
                Debug.WriteLine(ex);
        }
        finally
        {
            ReleaseHook();
            KeyPressed = null;
            MouseAction = null;
        }
    }

    private void InitializeHook()
    {
        _keyboardHookHandle = IntPtr.Zero;
        _mouseHookHandle = IntPtr.Zero;
        _user32LibraryHandle = IntPtr.Zero;
        _keyboardHookProc = LowLevelKeyboardProc; // we must keep alive _hookProc, because GC is not aware about SetWindowsHookEx behavior.
        _mouseHookProc = LowLevelMouseProc;
        _user32LibraryHandle = NativeMethods.LoadLibrary("User32");

        if (_user32LibraryHandle == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to load library 'User32.dll'.");

        if (_devices.HasFlag(InputDevice.Keyboard))
        {
            _keyboardHookHandle = NativeMethods.SetWindowsHookEx(WH_KEYBOARD_LL, _keyboardHookProc, _user32LibraryHandle, 0);

            if (_keyboardHookHandle == IntPtr.Zero)
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to adjust keyboard hooks.");
        }

        if (_devices.HasFlag(InputDevice.Mouse))
        {
            _mouseHookHandle = NativeMethods.SetWindowsHookEx(WH_MOUSE_LL, _mouseHookProc, _user32LibraryHandle, 0);

            if (_mouseHookHandle == IntPtr.Zero)
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to adjust mouse hooks.");
        }
    }

    private void ReleaseHook()
    {
        try
        {
            if (_keyboardHookHandle != IntPtr.Zero)
            {
                if (!NativeMethods.UnhookWindowsHookEx(_keyboardHookHandle))
                    Debug.WriteLine($"Failed to remove keyboard hooks. {new Win32Exception(Marshal.GetLastWin32Error()).Message}.");

                _keyboardHookHandle = IntPtr.Zero;
                _keyboardHookProc -= LowLevelKeyboardProc;
            }

            if (_mouseHookHandle != IntPtr.Zero)
            {
                if (!NativeMethods.UnhookWindowsHookEx(_mouseHookHandle))
                    Debug.WriteLine($"Failed to remove mouse hooks. {new Win32Exception(Marshal.GetLastWin32Error()).Message}.");

                _mouseHookHandle = IntPtr.Zero;
                _mouseHookProc -= LowLevelMouseProc;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
        }
        finally
        {
            if (_user32LibraryHandle != IntPtr.Zero)
            {
                if (!NativeMethods.FreeLibrary(_user32LibraryHandle)) // reduces reference to library by 1.
                    Debug.WriteLine($"Failed to unload library 'User32.dll'. {new Win32Exception(Marshal.GetLastWin32Error()).Message}.");

                _user32LibraryHandle = IntPtr.Zero;
            }
        }
    }

    private IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode < 0)
            return NativeMethods.CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);

        var keyState = wParam.ToInt32();

        if (Enum.IsDefined(typeof(NativeKeyState), keyState))
        {
            var keyData = Marshal.PtrToStructure<LowLevelKeyboardInputEvent>(lParam);
            var eventArguments = new NativeKeyHookedEventArgs(keyData, (NativeKeyState)keyState);

            KeyPressed?.Invoke(this, eventArguments);

            if (eventArguments.Handled)
                return (IntPtr)1;
        }

        return NativeMethods.CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
    }

    private IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode < 0)
            return NativeMethods.CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);

        var mouseMessage = wParam.ToInt32();

        if (Enum.IsDefined(typeof(NativeMouseMessage), mouseMessage))
        {
            var mouseData = Marshal.PtrToStructure<LowLevelMouseInputEvent>(lParam);
            var eventArguments = new NativeMouseHookedEventArgs(mouseData, (NativeMouseMessage)mouseMessage);

            MouseAction?.Invoke(this, eventArguments);

            if (eventArguments.Handled)
                return (IntPtr)1;
        }

        return NativeMethods.CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
    }

    public void Dispose()
    {
        if (_thread.IsAlive && !NativeMethods.PostThreadMessage(_threadId, 0x0012, UIntPtr.Zero, IntPtr.Zero)) // WM_QUIT
        {
            if (_thread.IsAlive)
            {
                Debug.WriteLine($"Failed to stop the keyboard hook thread. {new Win32Exception(Marshal.GetLastWin32Error()).Message}.");
                return;
            }
        }

        if (Thread.CurrentThread != _thread)
            _thread.Join();
    }
}
