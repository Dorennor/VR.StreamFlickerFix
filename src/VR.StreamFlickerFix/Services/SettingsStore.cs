using System.IO;
using System.Text.Json;

using VR.StreamFlickerFix.Helpers;
using VR.StreamFlickerFix.Models;

namespace VR.StreamFlickerFix.Services
{
    internal class SettingsStore
    {
        private readonly string filePath;

        public SettingsStore(string filePath)
        {
            this.filePath = filePath;
        }

        /// <summary>Never throws: a missing or damaged file must not stop the app, so it falls back to defaults.</summary>
        public AppSettings Load()
        {
            try
            {
                if (!File.Exists(this.filePath))
                    return new AppSettings();

                return JsonSerializer.Deserialize(File.ReadAllText(this.filePath), AppSettingsJsonContext.Default.AppSettings) ?? new AppSettings();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                AppLog.Write($"Could not read settings, using defaults: {ex.Message}");

                return new AppSettings();
            }
        }

        public void Save(AppSettings settings)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(this.filePath)!);

                // Written to a temp file first so a crash or power loss can't leave a half-written file.
                string tempPath = this.filePath + ".tmp";
                File.WriteAllText(tempPath, JsonSerializer.Serialize(settings, AppSettingsJsonContext.Default.AppSettings));
                File.Move(tempPath, this.filePath, overwrite: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                AppLog.Write($"Could not save settings: {ex.Message}");
            }
        }
    }
}
