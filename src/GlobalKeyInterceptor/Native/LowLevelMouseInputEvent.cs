using System;
using System.Runtime.InteropServices;

namespace GlobalKeyInterceptor.Native;

[StructLayout(LayoutKind.Sequential)]
internal struct LowLevelMouseInputEvent
{
    /// <summary>
    /// The cursor position in screen coordinates.
    /// </summary>
    public POINT Position;

    /// <summary>
    /// The high-order word contains the signed wheel delta or the X button identifier, depending on the mouse message.
    /// </summary>
    public uint MouseData;

    /// <summary>
    /// The event-injected flags.
    /// </summary>
    public uint Flags;

    /// <summary>
    /// The time stamp for this message.
    /// </summary>
    public uint TimeStamp;

    /// <summary>
    /// Additional information associated with the message.
    /// </summary>
    public UIntPtr AdditionalInformation;
}
