using System.Runtime.InteropServices;

namespace VR.StreamFlickerFix.Native
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct POINT
    {
        public int X;
        public int Y;
    }
}
