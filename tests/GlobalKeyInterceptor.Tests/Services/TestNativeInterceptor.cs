using GlobalKeyInterceptor.Enums;
using GlobalKeyInterceptor.Models;
using GlobalKeyInterceptor.Native;
using System;

namespace GlobalKeyInterceptor.Tests.Services
{
    internal class TestNativeInterceptor : INativeInterceptor
    {
        public bool IsLastKeyHandled { get; private set; }

        public bool IsLastMouseHandled { get; private set; }

        public event EventHandler<NativeKeyHookedEventArgs> KeyPressed;
        public event EventHandler<NativeMouseHookedEventArgs> MouseAction;

        public void RaiseKeyPressed(int vkCode, NativeKeyState keyState) => RaiseKeyPressed(vkCode, keyState, 0);

        public void RaiseKeyPressed(int vkCode, NativeKeyState keyState, int flags)
        {
            var lowLevelKeyboardInputEvent = new LowLevelKeyboardInputEvent
            {
                VirtualCode = vkCode,
                HardwareScanCode = 0,
                Flags = flags,
                TimeStamp = 0,
                AdditionalInformation = IntPtr.Zero
            };

            var e = new NativeKeyHookedEventArgs(lowLevelKeyboardInputEvent, keyState);
            KeyPressed?.Invoke(this, e);

            IsLastKeyHandled = e.Handled;
        }

        public void RaiseMouseAction(NativeMouseMessage message, uint mouseData = 0, int x = 0, int y = 0, bool handled = false)
        {
            var input = new LowLevelMouseInputEvent
            {
                Position = new POINT(x, y),
                MouseData = mouseData
            };

            var e = new NativeMouseHookedEventArgs(input, message) { Handled = handled };
            MouseAction?.Invoke(this, e);

            IsLastMouseHandled = e.Handled;
        }

        public void Dispose() { }
    }
}
