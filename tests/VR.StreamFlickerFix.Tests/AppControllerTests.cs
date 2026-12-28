using System.IO;

using Microsoft.Win32;

using VR.StreamFlickerFix.Models;
using VR.StreamFlickerFix.Services;

using Xunit;

namespace VR.StreamFlickerFix.Tests
{
    public class AppControllerTests : IDisposable
    {
        private const string ValueName = "Test";

        private readonly string directory = Directory.CreateTempSubdirectory("VR.StreamFlickerFix.Tests").FullName;
        private readonly string subKey = $@"Software\VR.StreamFlickerFix.Tests.{Guid.NewGuid():N}";
        private readonly SettingsStore store;

        public AppControllerTests()
        {
            this.store = new SettingsStore(Path.Combine(this.directory, "nested", "appsettings.json"));
        }

        public void Dispose()
        {
            Directory.Delete(this.directory, recursive: true);
            Registry.CurrentUser.DeleteSubKeyTree(this.subKey, throwOnMissingSubKey: false);
            GC.SuppressFinalize(this);
        }

        [Fact]
        public void FirstStart_LeavesTheFixOffAndRegistersAutostart()
        {
            using AppController controller = this.CreateController();

            Assert.False(controller.FixEnabled);
            Assert.True(controller.StartWithWindows);
            Assert.Equal("\"C:\\Some Folder\\App.exe\"", this.ReadAutostart());
        }

        [Fact]
        public void FixEnabled_IsRememberedForTheNextStart()
        {
            using (AppController first = this.CreateController())
                first.FixEnabled = true;

            using AppController second = this.CreateController();

            Assert.True(second.FixEnabled);
        }

        [Fact]
        public void FixEnabled_NotifiesOnlyOnChange()
        {
            using AppController controller = this.CreateController();
            List<string?> changes = [];
            controller.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

            controller.FixEnabled = true;
            controller.FixEnabled = true;
            controller.FixEnabled = false;

            Assert.Equal([nameof(AppController.FixEnabled), nameof(AppController.FixEnabled)], changes);
        }

        [Fact]
        public void StartWithWindows_TurnedOff_RemovesAutostartAndStaysOff()
        {
            using (AppController first = this.CreateController())
                first.StartWithWindows = false;

            using AppController second = this.CreateController();

            Assert.False(second.StartWithWindows);
            Assert.Null(this.ReadAutostart());
        }

        [Theory]
        [InlineData("{ not json")]
        [InlineData("")]
        [InlineData("null")]
        [InlineData("{}")]
        public void Load_WithDamagedOrEmptyFile_ReturnsDefaults(string content)
        {
            string path = Path.Combine(this.directory, "damaged.json");
            File.WriteAllText(path, content);

            Assert.Equal(new AppSettings(), new SettingsStore(path).Load());
        }

        private AppController CreateController()
        {
            return new AppController(this.store, new StartupRegistration(this.subKey, ValueName), new FlickerGuard(), @"C:\Some Folder\App.exe");
        }

        private string? ReadAutostart()
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(this.subKey);

            return key?.GetValue(ValueName) as string;
        }
    }
}
