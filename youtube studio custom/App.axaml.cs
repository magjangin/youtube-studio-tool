using System.Linq;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace youtube_studio_custom
{
    public partial class App : Application
    {
        public override void Initialize()
        {
            AvaloniaXamlLoader.Load(this);
        }

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                // Default ShutdownMode is OnLastWindowClose, so closing 본계 while 부계 is still
                // open keeps the app (and the 부계 window) running.
                // Reopen whatever was open when the app last quit (본계 only on first run).
                var accounts = StudioWindows.LoadLastSession();
                desktop.MainWindow = StudioWindows.Create(accounts[0]);
                desktop.Startup += (_, _) =>
                {
                    foreach (var account in accounts.Skip(1))
                        StudioWindows.Show(account);
                };
            }

            base.OnFrameworkInitializationCompleted();
        }
    }
}