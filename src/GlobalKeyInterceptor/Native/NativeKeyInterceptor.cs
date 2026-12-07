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

internal interface INativeKeyInterceptor : IDisposable
{
    event EventHandler<NativeKeyHookedEventArgs> KeyPressed;
}

internal class NativeKeyInterceptor : INativeKeyInterceptor, IDisposable
{
    public const int WH_KEYBOARD_LL = 13;

    private readonly Thread _thread;

    private IntPtr _windowsHookHandle;
    private IntPtr _user32LibraryHandle;
    private HookProc _hookProc;
    private uint _threadId;

    public event EventHandler<NativeKeyHookedEventArgs> KeyPressed;

    public NativeKeyInterceptor()
    {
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
        }
    }

    private void InitializeHook()
    {
        _windowsHookHandle = IntPtr.Zero;
        _user32LibraryHandle = IntPtr.Zero;
        _hookProc = LowLevelKeyboardProc; // we must keep alive _hookProc, because GC is not aware about SetWindowsHookEx behavior.
        _user32LibraryHandle = NativeMethods.LoadLibrary("User32");

        if (_user32LibraryHandle == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to load library 'User32.dll'.");

        _windowsHookHandle = NativeMethods.SetWindowsHookEx(WH_KEYBOARD_LL, _hookProc, _user32LibraryHandle, 0);

        if (_windowsHookHandle == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to adjust keyboard hooks.");
    }

    private void ReleaseHook()
    {
        try
        {
            if (_windowsHookHandle == IntPtr.Zero)
                return;

            if (!NativeMethods.UnhookWindowsHookEx(_windowsHookHandle))
                Debug.WriteLine($"Failed to remove keyboard hooks. {new Win32Exception(Marshal.GetLastWin32Error()).Message}.");

            _windowsHookHandle = IntPtr.Zero;
            _hookProc -= LowLevelKeyboardProc;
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

        bool fEatKeyStroke = false;
        var wparamTyped = wParam.ToInt32();

        if (Enum.IsDefined(typeof(NativeKeyState), wparamTyped))
        {
            object marshaledStruct = Marshal.PtrToStructure(lParam, typeof(LowLevelKeyboardInputEvent));

            if (marshaledStruct != null)
            {
                var p = (LowLevelKeyboardInputEvent)marshaledStruct;
                var eventArguments = new NativeKeyHookedEventArgs(p, (NativeKeyState)wparamTyped);

                KeyPressed?.Invoke(this, eventArguments);
                fEatKeyStroke = eventArguments.Handled;
            }
        }

        return fEatKeyStroke ? (IntPtr)1 : NativeMethods.CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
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
