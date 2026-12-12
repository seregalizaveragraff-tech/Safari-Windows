using System.Windows;

namespace SafariDPI
{
    public partial class App : System.Windows.Application
    {
        protected override void OnExit(ExitEventArgs e)
        {
            Services.ProxyService.DisableProxy();
            base.OnExit(e);
        }
    }
}
