using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

using Wpf.Ui.Appearance;
using Wpf.Ui.Markup;

using VR.StreamFlickerFix.Helpers;
using VR.StreamFlickerFix.Services;
using VR.StreamFlickerFix.Views;

namespace VR.StreamFlickerFix
{
    public partial class App : Application
    {
        /// <summary>Used by the install scripts to close the running copy.</summary>
        private const string ExitArgument = "--exit";

        private Mutex? singleInstance;
        private AppController? controller;
        private TrayIcon? tray;
        private SettingsWindow? settingsWindow;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            if (e.Args.Contains(ExitArgument))
            {
                TrayIcon.RequestExit();
                this.Shutdown();

                return;
            }

            this.singleInstance = new Mutex(initiallyOwned: true, @"Local\VR.StreamFlickerFix", out bool isFirstInstance);

            if (!isFirstInstance)
            {
                // The desktop shortcut was used while the app was already in the tray.
                TrayIcon.RequestSettings();
                this.Shutdown();

                return;
            }

            this.DispatcherUnhandledException += this.OnDispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += (_, args) => AppLog.Write($"Fatal error: {args.ExceptionObject}");

            AppLog.Write("Started.");

            AppController appController = new(new SettingsStore(AppPaths.SettingsFile), new StartupRegistration(), new FlickerGuard(), Environment.ProcessPath!);
            TrayIcon trayIcon = new(appController.FixEnabled);
            appController.PropertyChanged += (_, _) => trayIcon.SetActive(appController.FixEnabled);
            trayIcon.ToggleRequested += () => appController.FixEnabled = !appController.FixEnabled;
            trayIcon.SettingsRequested += this.ShowSettings;
            trayIcon.ExitRequested += this.Shutdown;

            this.controller = appController;
            this.tray = trayIcon;
        }

        protected override void OnExit(ExitEventArgs e)
        {
            this.tray?.Dispose();
            this.controller?.Dispose();
            this.singleInstance?.Dispose();

            base.OnExit(e);
        }

        /// <summary>The window and its WPF UI resources exist only while open, so they cost nothing the rest of the time.</summary>
        private void ShowSettings()
        {
            if (this.settingsWindow is not null)
            {
                this.settingsWindow.Activate();

                return;
            }

            // Keeps the GPU drivers out of the process, as they can't be unloaded once the window has closed.
            RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;

            this.Resources.MergedDictionaries.Add(new ThemesDictionary());
            this.Resources.MergedDictionaries.Add(new ControlsDictionary());
            ApplicationThemeManager.ApplySystemTheme();

            this.settingsWindow = new SettingsWindow(this.controller!);
            this.settingsWindow.Closed += this.OnSettingsWindowClosed;
            this.settingsWindow.Show();
            this.settingsWindow.Activate();
        }

        private void OnSettingsWindowClosed(object? sender, EventArgs e)
        {
            this.settingsWindow = null;
            this.Resources.MergedDictionaries.Clear();

            // Waits until the window is fully gone. Aggressive mode returns the freed memory to Windows.
            this.Dispatcher.BeginInvoke(() => GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive), DispatcherPriority.ContextIdle);
        }

        /// <summary>A failure in the UI must not end the process, because that would also end the fix in the middle of a stream.</summary>
        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            AppLog.Write($"Unhandled error: {e.Exception}");
            e.Handled = true;
        }
    }
}
