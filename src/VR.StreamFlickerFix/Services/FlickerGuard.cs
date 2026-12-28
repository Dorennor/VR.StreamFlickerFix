using System.Windows.Threading;

using VR.StreamFlickerFix.Helpers;
using VR.StreamFlickerFix.Native;

namespace VR.StreamFlickerFix.Services
{
    /// <summary>Keeps a tiny, practically invisible window above everything else on every monitor.</summary>
    /// <remarks>
    /// Without it a fullscreen game is shown by "Hardware: Independent Flip", where screen capture gets an old frame about every third time
    /// (measured with the programs in the repro folder). A window above the game makes Windows compose the picture instead, and capture is clean.
    /// All calls must come from one thread: windows belong to the thread that created them.
    /// </remarks>
    internal class FlickerGuard : IDisposable
    {
        public const int CoverSize = 4;

        // Predefined window class. SS_BLACKRECT paints it black, and it never takes mouse input.
        private const string StaticClass = "STATIC";
        private const int SS_BLACKRECT = 0x0004;

        // 0 would let Windows skip the window altogether.
        private const byte CoverAlpha = 1;

        // The z-order can change while it is being walked, so the walk needs an end.
        private const int MaxWindowsAbove = 500;

        private static readonly TimeSpan RefreshInterval = TimeSpan.FromMilliseconds(250);

        private readonly DispatcherTimer timer;
        private readonly List<nint> covers = [];
        private List<RECT> monitors = [];
        private bool failureLogged;

        public FlickerGuard()
        {
            this.timer = new DispatcherTimer { Interval = RefreshInterval };
            this.timer.Tick += (_, _) => this.Refresh();
        }

        public bool IsActive { get; private set; }

        public IReadOnlyList<nint> Covers => this.covers;

        public void Activate()
        {
            if (this.IsActive)
                return;

            this.IsActive = true;
            this.failureLogged = false;
            this.Refresh();
            this.timer.Start();
        }

        public void Deactivate()
        {
            this.timer.Stop();
            this.DestroyCovers();
            this.IsActive = false;
        }

        /// <summary>Follows monitor changes, and puts the covers back on top when a game has placed itself above them.</summary>
        public void Refresh()
        {
            List<RECT> current = GetMonitors();

            if (!current.SequenceEqual(this.monitors) || this.covers.Count != current.Count)
                this.CreateCovers(current);

            for (int i = 0; i < this.covers.Count; i++)
            {
                if (IsCoveredByFullscreenWindow(this.covers[i], this.monitors[i]))
                    Raise(this.covers[i]);
            }
        }

        public void Dispose()
        {
            this.Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
                this.Deactivate();
        }

        private static List<RECT> GetMonitors()
        {
            List<RECT> result = [];
            MonitorEnumProc callback = (nint monitor, nint context, ref RECT bounds, nint parameter) =>
            {
                result.Add(bounds);

                return true;
            };

            NativeMethods.EnumDisplayMonitors(0, 0, callback, 0);

            return result;
        }

        private static bool IsCoveredByFullscreenWindow(nint cover, RECT monitor)
        {
            nint window = NativeMethods.GetWindow(cover, NativeMethods.GW_HWNDPREV);

            for (int i = 0; window != 0 && i < MaxWindowsAbove; i++)
            {
                if (NativeMethods.IsWindowVisible(window) && NativeMethods.GetWindowRect(window, out RECT bounds) && bounds.Contains(monitor))
                    return true;

                window = NativeMethods.GetWindow(window, NativeMethods.GW_HWNDPREV);
            }

            return false;
        }

        private static void Raise(nint cover)
        {
            const uint Flags = NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW;
            NativeMethods.SetWindowPos(cover, NativeMethods.HWND_TOPMOST, 0, 0, 0, 0, Flags);
        }

        private void CreateCovers(List<RECT> current)
        {
            this.DestroyCovers();
            this.monitors = current;

            foreach (RECT monitor in current)
            {
                nint cover = CreateCover(monitor);

                if (cover != 0)
                {
                    this.covers.Add(cover);
                    continue;
                }

                // All or nothing, because covers and monitors are matched by index. The next refresh tries again.
                this.DestroyCovers();

                if (!this.failureLogged)
                    AppLog.Write("Could not create a cover window.");

                this.failureLogged = true;

                return;
            }
        }

        private static nint CreateCover(RECT monitor)
        {
            const int ExStyle = NativeMethods.WS_EX_TOPMOST | NativeMethods.WS_EX_LAYERED | NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOOLWINDOW;
            const int Style = NativeMethods.WS_POPUP | SS_BLACKRECT;

            nint cover = NativeMethods.CreateWindowEx(ExStyle, StaticClass, "VR.StreamFlickerFix cover", Style, monitor.Right - CoverSize, monitor.Bottom - CoverSize, CoverSize, CoverSize, 0, 0, NativeMethods.GetModuleHandle(null), 0);

            if (cover == 0)
                return 0;

            NativeMethods.SetLayeredWindowAttributes(cover, 0, CoverAlpha, NativeMethods.LWA_ALPHA);
            Raise(cover);

            return cover;
        }

        private void DestroyCovers()
        {
            foreach (nint cover in this.covers)
                NativeMethods.DestroyWindow(cover);

            this.covers.Clear();
        }
    }
}
