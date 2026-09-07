using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace heapsort;

/// <summary>Простые модальные сообщения (аналог MessageBox, у Avalonia его нет).</summary>
public static class DialogHelper
{
    public static void Show(Window owner, string title, string text, bool isError = false)
    {
        var message = new TextBlock
        {
            Text = text,
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 400,
            FontSize = 13,
            Foreground = isError
                ? new SolidColorBrush(Color.Parse("#C62828"))
                : new SolidColorBrush(Color.Parse("#263238"))
        };

        var ok = new Button
        {
            Content = "OK",
            MinWidth = 90,
            HorizontalAlignment = HorizontalAlignment.Center
        };

        var panel = new StackPanel
        {
            Margin = new Thickness(20),
            Spacing = 16,
            Children = { message, ok }
        };

        var window = new Window
        {
            Title = title,
            Content = panel,
            SizeToContent = SizeToContent.WidthAndHeight,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false,
            Topmost = true
        };

        ok.Click += (_, _) => window.Close();

        Dispatcher.UIThread.Post(() => window.ShowDialog(owner));
    }
}