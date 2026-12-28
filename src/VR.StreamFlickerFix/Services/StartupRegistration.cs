using System.IO;
using System.Security;

using Microsoft.Win32;

using VR.StreamFlickerFix.Helpers;

namespace VR.StreamFlickerFix.Services
{
    /// <summary>Starts the app at sign-in through the per-user Run key, which needs no admin rights.</summary>
    internal class StartupRegistration
    {
        private readonly string subKeyPath;
        private readonly string valueName;

        public StartupRegistration(string subKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run", string valueName = "VR.StreamFlickerFix")
        {
            this.subKeyPath = subKeyPath;
            this.valueName = valueName;
        }

        /// <summary>Also repairs the entry if the app folder has moved since it was written.</summary>
        /// <returns><see langword="true"/> if the registry now matches <paramref name="enabled"/>.</returns>
        public bool TryApply(bool enabled, string exePath)
        {
            try
            {
                using RegistryKey key = Registry.CurrentUser.CreateSubKey(this.subKeyPath);

                if (enabled)
                    key.SetValue(this.valueName, $"\"{exePath}\"");
                else
                    key.DeleteValue(this.valueName, throwOnMissingValue: false);

                return true;
            }
            catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException)
            {
                AppLog.Write($"Could not update autostart: {ex.Message}");

                return false;
            }
        }
    }
}
