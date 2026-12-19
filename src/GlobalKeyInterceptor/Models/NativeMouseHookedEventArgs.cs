using GlobalKeyInterceptor.Enums;
using GlobalKeyInterceptor.Native;
using System.ComponentModel;

namespace GlobalKeyInterceptor.Models;

internal class NativeMouseHookedEventArgs(LowLevelMouseInputEvent mouseData, NativeMouseMessage mouseMessage) : HandledEventArgs
{
    public NativeMouseMessage MouseMessage { get; private set; } = mouseMessage;
    public LowLevelMouseInputEvent MouseData { get; private set; } = mouseData;
}
