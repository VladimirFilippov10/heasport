using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace heapsort;

public partial class App : Application
{
    private IClassicDesktopStyleApplicationLifetime? _desktop;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            _desktop = desktop;

            // При запуске программы открывается окно входа.
            var login = new LoginWindow();
            login.LoggedIn += username =>
            {
                // Смена окна: сначала показать главное, затем закрыть окно входа.
                if (_desktop is not null)
                    WindowNavigator.Switch(_desktop, new MainWindow(username));
            };
            desktop.MainWindow = login;
        }

        base.OnFrameworkInitializationCompleted();
    }
}