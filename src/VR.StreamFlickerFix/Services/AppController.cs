using System.ComponentModel;
using System.Runtime.CompilerServices;

using VR.StreamFlickerFix.Helpers;
using VR.StreamFlickerFix.Models;

namespace VR.StreamFlickerFix.Services
{
    /// <summary>Single source of truth for the app state, shared by the tray icon and the settings window.</summary>
    internal class AppController : INotifyPropertyChanged, IDisposable
    {
        private readonly SettingsStore store;
        private readonly StartupRegistration startup;
        private readonly FlickerGuard guard;
        private readonly string exePath;
        private bool startWithWindows;

        /// <summary>Takes ownership of <paramref name="guard"/>.</summary>
        public AppController(SettingsStore store, StartupRegistration startup, FlickerGuard guard, string exePath)
        {
            this.store = store;
            this.startup = startup;
            this.guard = guard;
            this.exePath = exePath;

            AppSettings settings = store.Load();
            this.startWithWindows = startup.TryApply(settings.StartWithWindows, exePath) && settings.StartWithWindows;

            if (settings.FixEnabled)
                this.ApplyFix(true);

            this.Save();
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public bool FixEnabled
        {
            get => this.guard.IsActive;
            set
            {
                if (value == this.guard.IsActive)
                    return;

                this.ApplyFix(value);
                this.Save();
                this.OnPropertyChanged();
            }
        }

        public bool StartWithWindows
        {
            get => this.startWithWindows;
            set
            {
                if (value == this.startWithWindows)
                    return;

                if (this.startup.TryApply(value, this.exePath))
                {
                    this.startWithWindows = value;
                    this.Save();
                }

                this.OnPropertyChanged();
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
                this.guard.Dispose();
        }

        private void ApplyFix(bool enabled)
        {
            if (enabled)
            {
                this.guard.Activate();
                AppLog.Write($"Fix on, monitors covered: {this.guard.Covers.Count}.");
            }
            else
            {
                this.guard.Deactivate();
                AppLog.Write("Fix off.");
            }
        }

        private void Save()
        {
            this.store.Save(new AppSettings { FixEnabled = this.FixEnabled, StartWithWindows = this.startWithWindows });
        }

        private void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}
