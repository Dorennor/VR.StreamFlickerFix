using System.Runtime.InteropServices;

namespace VR.StreamFlickerFix.Native
{
    [StructLayout(LayoutKind.Sequential)]
    internal record struct RECT(int Left, int Top, int Right, int Bottom)
    {
        public readonly bool Contains(RECT other)
        {
            return this.Left <= other.Left && this.Top <= other.Top && this.Right >= other.Right && this.Bottom >= other.Bottom;
        }
    }
}
