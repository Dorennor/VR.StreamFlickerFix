using System.Runtime.InteropServices;

namespace VR.StreamFlickerFix.Native
{
    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    internal delegate nint WndProc(nint window, uint message, nint wParam, nint lParam);
}
