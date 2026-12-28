using System.Runtime.InteropServices;
using System.Windows.Threading;

using VR.StreamFlickerFix.Helpers;
using VR.StreamFlickerFix.Native;

namespace VR.StreamFlickerFix.Services
{
    /// <summary>
    /// Tray icon on plain Win32 calls with a native menu. Any WPF window, even a hidden one, starts the render
    /// engine, which loads the GPU drivers into the process, so that waits until the settings window opens.
    /// </summary>
    internal class TrayIcon : IDisposable
    {
        private const string WindowClassName = "VR.StreamFlickerFix.Tray";
        private const int CallbackMessage = NativeMethods.WM_APP + 1;
        private const int ShowSettingsMessage = NativeMethods.WM_APP + 2;
        private const uint IconId = 1;

        private const int MenuToggle = 1;
        private const int MenuSettings = 2;
        private const int MenuExit = 3;

        private const int MaxAddAttempts = 30;
        private static readonly TimeSpan AddRetryInterval = TimeSpan.FromSeconds(2);

        private readonly Dispatcher dispatcher = Dispatcher.CurrentDispatcher;
        private readonly nint instance = NativeMethods.GetModuleHandle(null);
        private readonly uint taskbarCreatedMessage = NativeMethods.RegisterWindowMessage("TaskbarCreated");
        private readonly WndProc wndProc;
        private readonly nint window;
        private readonly nint iconOn;
        private readonly nint iconOff;
        private readonly DispatcherTimer addRetryTimer;
        private bool isActive;
        private bool isAdded;
        private int addAttempts;

        public TrayIcon(bool isActive)
        {
            this.isActive = isActive;

            // Kept in a field because Windows calls it for as long as the window exists.
            this.wndProc = this.OnWindowMessage;
            this.window = this.CreateHiddenWindow();

            int size = NativeMethods.GetSystemMetricsForDpi(NativeMethods.SM_CXSMICON, NativeMethods.GetDpiForWindow(this.window));
            this.iconOn = LoadTrayIcon("tray-on.ico", size);
            this.iconOff = LoadTrayIcon("tray-off.ico", size);

            this.addRetryTimer = new DispatcherTimer { Interval = AddRetryInterval };
            this.addRetryTimer.Tick += (_, _) => this.AddIcon();

            this.AddIcon();
        }

        public event Action? ToggleRequested;

        public event Action? SettingsRequested;

        public event Action? ExitRequested;

        /// <summary>Asks the running copy to exit, so that it removes its icon. Does nothing if there isn't one.</summary>
        public static void RequestExit()
        {
            nint window = NativeMethods.FindWindow(WindowClassName, null);

            if (window != 0)
                NativeMethods.PostMessage(window, NativeMethods.WM_CLOSE, 0, 0);
        }

        /// <summary>Asks the running copy to open its settings window.</summary>
        public static void RequestSettings()
        {
            nint window = NativeMethods.FindWindow(WindowClassName, null);

            if (window == 0)
                return;

            // Only the process the user has just started may bring a window to the front, so it passes that right on.
            NativeMethods.AllowSetForegroundWindow(NativeMethods.ASFW_ANY);
            NativeMethods.PostMessage(window, ShowSettingsMessage, 0, 0);
        }

        public void SetActive(bool isActive)
        {
            this.isActive = isActive;

            if (!this.isAdded)
                return;

            NOTIFYICONDATAW data = this.CreateData();

            if (!NativeMethods.Shell_NotifyIcon(NativeMethods.NIM_MODIFY, ref data))
                AppLog.Write("Could not update the tray icon.");
        }

        public void Dispose()
        {
            this.Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!disposing)
                return;

            this.addRetryTimer.Stop();

            if (this.isAdded)
            {
                NOTIFYICONDATAW data = this.CreateData();
                NativeMethods.Shell_NotifyIcon(NativeMethods.NIM_DELETE, ref data);
            }

            NativeMethods.DestroyIcon(this.iconOn);
            NativeMethods.DestroyIcon(this.iconOff);
            NativeMethods.DestroyWindow(this.window);
            NativeMethods.UnregisterClass(WindowClassName, this.instance);
        }

        private static nint LoadTrayIcon(string fileName, int size)
        {
            nint icon = EmbeddedIcon.Load(fileName, size);

            if (icon != 0)
                return icon;

            // Without any icon there would be nothing to click to turn the app off or exit it.
            AppLog.Write($"Could not load {fileName}, using the default icon.");

            return NativeMethods.LoadIcon(0, NativeMethods.IDI_APPLICATION);
        }

        /// <summary>A hidden top-level window: message-only windows don't receive the TaskbarCreated broadcast.</summary>
        private unsafe nint CreateHiddenWindow()
        {
            fixed (char* className = WindowClassName)
            {
                WNDCLASSEXW windowClass = new()
                {
                    cbSize = (uint)sizeof(WNDCLASSEXW),
                    lpfnWndProc = Marshal.GetFunctionPointerForDelegate(this.wndProc),
                    hInstance = this.instance,
                    lpszClassName = className,
                };

                NativeMethods.RegisterClassEx(windowClass);
            }

            nint created = NativeMethods.CreateWindowEx(NativeMethods.WS_EX_TOOLWINDOW, WindowClassName, WindowClassName, NativeMethods.WS_POPUP, 0, 0, 0, 0, 0, 0, this.instance, 0);

            if (created == 0)
                throw new InvalidOperationException("Could not create the tray window.");

            return created;
        }

        /// <summary>The shell may not be ready during sign-in, when autostart runs, so failures are retried.</summary>
        private void AddIcon()
        {
            NOTIFYICONDATAW data = this.CreateData();

            // The icon can already exist: TaskbarCreated also fires on display scaling changes, and a timed-out add may have worked.
            NativeMethods.Shell_NotifyIcon(NativeMethods.NIM_DELETE, ref data);
            this.isAdded = NativeMethods.Shell_NotifyIcon(NativeMethods.NIM_ADD, ref data);

            if (this.isAdded)
            {
                this.addAttempts = 0;
                this.addRetryTimer.Stop();

                return;
            }

            this.addAttempts++;

            if (this.addAttempts < MaxAddAttempts)
            {
                this.addRetryTimer.Start();

                return;
            }

            // Explorer sends TaskbarCreated when it next starts, which tries again.
            AppLog.Write("Could not add the tray icon.");
            this.addAttempts = 0;
            this.addRetryTimer.Stop();
        }

        private unsafe NOTIFYICONDATAW CreateData()
        {
            nint icon = this.iconOff;
            string tip = "Stream flicker fix: off";

            if (this.isActive)
            {
                icon = this.iconOn;
                tip = "Stream flicker fix: on";
            }

            NOTIFYICONDATAW data = new()
            {
                cbSize = (uint)sizeof(NOTIFYICONDATAW),
                hWnd = this.window,
                uID = IconId,
                uFlags = NativeMethods.NIF_MESSAGE | NativeMethods.NIF_ICON | NativeMethods.NIF_TIP,
                uCallbackMessage = CallbackMessage,
                hIcon = icon,
            };

            tip.AsSpan().CopyTo(new Span<char>(data.szTip, 127));

            return data;
        }

        private nint OnWindowMessage(nint window, uint message, nint wParam, nint lParam)
        {
            // An exception must not escape into native code, as that would kill the process.
            try
            {
                if (message == CallbackMessage)
                {
                    this.OnIconMessage((int)(lParam & 0xFFFF));

                    return 0;
                }

                if (message == ShowSettingsMessage)
                {
                    this.Post(this.SettingsRequested);

                    return 0;
                }

                if (message == this.taskbarCreatedMessage)
                {
                    this.addAttempts = 0;
                    this.AddIcon();

                    return 0;
                }

                // By default this would destroy the window and leave the process running without an icon.
                if (message == NativeMethods.WM_CLOSE)
                {
                    this.Post(this.ExitRequested);

                    return 0;
                }
            }
            catch (Exception ex)
            {
                AppLog.Write($"Tray error: {ex}");

                return 0;
            }

            return NativeMethods.DefWindowProc(window, message, wParam, lParam);
        }

        private void OnIconMessage(int mouseMessage)
        {
            if (mouseMessage == NativeMethods.WM_LBUTTONUP)
                this.Post(this.ToggleRequested);
            else if (mouseMessage == NativeMethods.WM_RBUTTONUP)
                this.ShowMenu();
        }

        /// <summary>Runs outside the native callback, where the normal error handling of the app applies.</summary>
        private void Post(Action? action)
        {
            if (action is not null)
                this.dispatcher.BeginInvoke(action);
        }

        private void ShowMenu()
        {
            uint toggleFlags = NativeMethods.MF_STRING;

            if (this.isActive)
                toggleFlags |= NativeMethods.MF_CHECKED;

            nint menu = NativeMethods.CreatePopupMenu();
            NativeMethods.AppendMenu(menu, toggleFlags, MenuToggle, "Fix stream flicker");
            NativeMethods.AppendMenu(menu, NativeMethods.MF_STRING, MenuSettings, "Settings...");
            NativeMethods.AppendMenu(menu, NativeMethods.MF_SEPARATOR, 0, null);
            NativeMethods.AppendMenu(menu, NativeMethods.MF_STRING, MenuExit, "Exit");

            NativeMethods.GetCursorPos(out POINT cursor);

            // Both calls around the menu are required for it to close when clicking elsewhere.
            NativeMethods.SetForegroundWindow(this.window);
            const uint Flags = NativeMethods.TPM_RETURNCMD | NativeMethods.TPM_NONOTIFY | NativeMethods.TPM_RIGHTBUTTON;
            int command = NativeMethods.TrackPopupMenuEx(menu, Flags, cursor.X, cursor.Y, this.window, 0);
            NativeMethods.PostMessage(this.window, NativeMethods.WM_NULL, 0, 0);
            NativeMethods.DestroyMenu(menu);

            switch (command)
            {
                case MenuToggle:
                    this.Post(this.ToggleRequested);
                    break;

                case MenuSettings:
                    this.Post(this.SettingsRequested);
                    break;

                case MenuExit:
                    this.Post(this.ExitRequested);
                    break;
            }
        }
    }
}
