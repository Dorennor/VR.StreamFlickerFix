using VR.StreamFlickerFix.Native;
using VR.StreamFlickerFix.Services;

using Xunit;

namespace VR.StreamFlickerFix.Tests
{
    public class FlickerGuardTests
    {
        [Fact]
        public void Activate_PutsAVisibleCoverInTheCornerOfEveryMonitor()
        {
            using FlickerGuard guard = new();
            guard.Activate();

            Assert.True(guard.IsActive);
            Assert.NotEmpty(guard.Covers);

            foreach (nint cover in guard.Covers)
            {
                Assert.True(NativeMethods.IsWindowVisible(cover));
                Assert.True(NativeMethods.GetWindowRect(cover, out RECT bounds));
                Assert.Equal(FlickerGuard.CoverSize, bounds.Right - bounds.Left);
                Assert.Equal(FlickerGuard.CoverSize, bounds.Bottom - bounds.Top);
            }
        }

        [Fact]
        public void Deactivate_RemovesTheCoversAndCanBeFollowedByActivate()
        {
            using FlickerGuard guard = new();
            guard.Activate();
            nint cover = guard.Covers[0];
            guard.Deactivate();

            Assert.False(guard.IsActive);
            Assert.Empty(guard.Covers);
            Assert.False(NativeMethods.IsWindowVisible(cover));

            guard.Activate();
            Assert.NotEmpty(guard.Covers);
        }

        [Fact]
        public void Refresh_WithoutChanges_KeepsTheSameCovers()
        {
            using FlickerGuard guard = new();
            guard.Activate();
            nint[] before = [.. guard.Covers];
            guard.Refresh();

            Assert.Equal(before, guard.Covers);
        }

        [Fact]
        public void Refresh_WhenATopmostFullscreenWindowIsAbove_PutsTheCoverBackOnTop()
        {
            using FlickerGuard guard = new();
            guard.Activate();
            nint cover = guard.Covers[0];

            // Fully transparent and click-through, so the test shows nothing on the screen. Large enough to contain any monitor.
            const int ExStyle = NativeMethods.WS_EX_TOPMOST | NativeMethods.WS_EX_LAYERED | NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOOLWINDOW;
            nint game = NativeMethods.CreateWindowEx(ExStyle, "STATIC", "test", NativeMethods.WS_POPUP, -20000, -20000, 40000, 40000, 0, 0, 0, 0);

            try
            {
                const uint Flags = NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW;
                NativeMethods.SetLayeredWindowAttributes(game, 0, 0, NativeMethods.LWA_ALPHA);
                NativeMethods.SetWindowPos(game, NativeMethods.HWND_TOPMOST, 0, 0, 0, 0, Flags);
                Assert.True(IsAbove(game, cover));

                guard.Refresh();
                Assert.True(IsAbove(cover, game));
            }
            finally
            {
                NativeMethods.DestroyWindow(game);
            }
        }

        private static bool IsAbove(nint upper, nint lower)
        {
            nint window = lower;

            while (window != 0 && window != upper)
                window = NativeMethods.GetWindow(window, NativeMethods.GW_HWNDPREV);

            return window != 0;
        }
    }
}
