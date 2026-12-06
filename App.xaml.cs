using System.Windows;
using Wpf.Ui.Appearance;

namespace SafariDPI
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            ApplicationThemeManager.Apply(ApplicationTheme.Dark);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            Services.ProxyService.DisableProxy();
            base.OnExit(e);
        }
    }
}
