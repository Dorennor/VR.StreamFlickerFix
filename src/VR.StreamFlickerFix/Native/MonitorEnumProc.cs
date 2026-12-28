using System.Runtime.InteropServices;

namespace VR.StreamFlickerFix.Native
{
    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal delegate bool MonitorEnumProc(nint monitor, nint context, ref RECT bounds, nint parameter);
}
