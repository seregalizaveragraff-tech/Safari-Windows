using System.Windows;

namespace SafariDPI
{
    public partial class App : Application
    {
        protected override void OnExit(ExitEventArgs e)
        {
            Services.ProxyService.DisableProxy();
            base.OnExit(e);
        }
    }
}
