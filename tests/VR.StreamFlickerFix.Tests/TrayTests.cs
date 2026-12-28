using System.Runtime.InteropServices;

using VR.StreamFlickerFix.Helpers;
using VR.StreamFlickerFix.Native;

using Xunit;

namespace VR.StreamFlickerFix.Tests
{
    public class TrayTests
    {
        [Theory]
        [InlineData("tray-on.ico", 16)]
        [InlineData("tray-on.ico", 32)]
        [InlineData("tray-off.ico", 16)]
        [InlineData("tray-off.ico", 32)]
        public void Load_TrayIcon_ReturnsHandle(string resourceName, int size)
        {
            nint icon = EmbeddedIcon.Load(resourceName, size);

            Assert.NotEqual(0, icon);
            NativeMethods.DestroyIcon(icon);
        }

        [Fact]
        public void Load_UnknownResource_ReturnsZero()
        {
            Assert.Equal(0, EmbeddedIcon.Load("missing.ico", 16));
        }

        [Fact]
        public void NotifyIconData_MatchesTheSizeWindowsExpects()
        {
            // A wrong size makes Shell_NotifyIcon fail, leaving the app with no tray icon.
            Assert.Equal(976, Marshal.SizeOf<NOTIFYICONDATAW>());
        }
    }
}
