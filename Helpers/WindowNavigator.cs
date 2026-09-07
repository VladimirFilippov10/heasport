using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;

namespace heapsort;

/// <summary>
/// Переключение главного окна приложения (вход → главное окно).
/// </summary>
public static class WindowNavigator
{
    /// <summary>
    /// Заменяет текущее главное окно новым. Сначала новое окно показывается,
    /// затем старое закрывается. Порядок важен: если закрыть последнее открытое
    /// окно первым, приложение завершится (ShutdownMode.OnLastWindowClose).
    /// </summary>
    public static void Switch(IClassicDesktopStyleApplicationLifetime desktop, Window newWindow)
    {
        Window? old = desktop.MainWindow;
        if (ReferenceEquals(old, newWindow)) return;

        desktop.MainWindow = newWindow;
        newWindow.Show();
        old?.Close();
    }
}