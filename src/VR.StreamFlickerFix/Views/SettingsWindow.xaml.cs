using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

using VR.StreamFlickerFix.Services;

namespace VR.StreamFlickerFix.Views
{
    internal partial class SettingsWindow : FluentWindow
    {
        public SettingsWindow(AppController controller)
        {
            this.DataContext = controller;
            this.InitializeComponent();

            this.Loaded += (_, _) => SystemThemeWatcher.Watch(this);
            this.Closing += (_, _) => SystemThemeWatcher.UnWatch(this);
        }
    }
}
