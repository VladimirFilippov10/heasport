using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;

namespace heapsort;

public sealed partial class HistoryWindow : Window
{
    private readonly string _user = string.Empty;
    private List<SortRecord> _records = new();

    public HistoryWindow(string user)
    {
        InitializeComponent();
        _user = user;
        DateFromPicker.SelectedDateChanged += (_, _) => ReloadAndShow();
        DateToPicker.SelectedDateChanged += (_, _) => ReloadAndShow();
        BuildGrid();
        ReloadAndShow();
    }

    public HistoryWindow() : this("Designer") { }

    private void BuildGrid()
    {
        var definitions = new[]
        {
            new GridLength(130), new GridLength(90),
            new GridLength(2, GridUnitType.Star), new GridLength(2, GridUnitType.Star),
            new GridLength(55), new GridLength(75)
        };
        foreach (var length in definitions) HeaderRow.ColumnDefinitions.Add(new ColumnDefinition(length));
        AddRow(HeaderRow, new[]
        {
            ("Дата и время", true), ("Пользователь", true),
            ("Исходный массив", true), ("Отсортированный", true),
            ("Скорость", true), ("Время, с", true)
        }, true);
    }

    private List<SortRecord> GetFilteredRecords()
    {
        if (DateFromPicker == null || UserSearchBox == null) return new List<SortRecord>();
        _records = HistoryRepository.LoadAll();

        string userQuery = UserSearchBox.Text?.Trim() ?? string.Empty;
        bool isUserSearchActive = !string.IsNullOrWhiteSpace(userQuery);
        IEnumerable<SortRecord> query = _records;

        if (isUserSearchActive)
        {
            query = query.Where(r => r.User != null && r.User.Contains(userQuery, StringComparison.OrdinalIgnoreCase));
        }
        else if (MyRadio.IsChecked == true)
        {
            query = query.Where(r => string.Equals(r.User, _user, StringComparison.OrdinalIgnoreCase));
        }

        if (DateFromPicker.SelectedDate.HasValue)
        {
            var dateFrom = DateFromPicker.SelectedDate.Value.Date;
            query = query.Where(r => r.Timestamp.Date >= dateFrom);
        }
        if (DateToPicker.SelectedDate.HasValue)
        {
            var dateTo = DateToPicker.SelectedDate.Value.Date.AddDays(1).AddTicks(-1);
            query = query.Where(r => r.Timestamp <= dateTo);
        }
        if (TryParseSeconds(TimeFromBox.Text, out double timeFrom))
        {
            query = query.Where(r => (r.DurationMs / 1000.0) >= timeFrom);
        }
        if (TryParseSeconds(TimeToBox.Text, out double timeTo))
        {
            query = query.Where(r => (r.DurationMs / 1000.0) <= timeTo);
        }

        return query.OrderByDescending(r => r.Timestamp).ToList();
    }

    private void ReloadAndShow()
    {
        var items = GetFilteredRecords();

        var total = _records.Count;
        var filteredSeconds = items.Sum(r => r.DurationMs) / 1000.0;
        SummaryText.Text = $"Всего записей: {total} | Найдено: {items.Count} | Суммарное время: {filteredSeconds:0.###} с";

        RowsPanel.Children.Clear();
        if (items.Count == 0)
        {
            RowsPanel.Children.Add(new TextBlock
            {
                Text = "По заданным фильтрам ничего не найдено.",
                Margin = new Thickness(10, 14, 0, 0),
                Foreground = new SolidColorBrush(Color.Parse("#666"))
            });
            return;
        }

        foreach (var record in items)
        {
            string duration = TimeSpan.FromMilliseconds(record.DurationMs)
                .TotalSeconds.ToString("0.###", CultureInfo.InvariantCulture);

            var row = new Grid();
            foreach (var length in HeaderRow.ColumnDefinitions.Select(d => d.Width))
                row.ColumnDefinitions.Add(new ColumnDefinition(length));

            AddRow(row, new[]
            {
                (record.Timestamp.ToString("dd.MM.yyyy HH:mm"), false),
                (record.User, false),
                (record.Source, false),
                (record.Result, false),
                (record.Speed.ToString("0", CultureInfo.InvariantCulture), false),
                (duration, false)
            }, false);

            RowsPanel.Children.Add(row);
        }
    }

    private bool TryParseSeconds(string? text, out double value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        string normalized = text.Replace(',', '.');
        return double.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out value) && value >= 0;
    }

    private void TimeBox_TextChanged(object? sender, TextChangedEventArgs e)
    {
        if (sender is TextBox box && !string.IsNullOrEmpty(box.Text) && box.Text.Contains('-'))
        {
            box.Text = box.Text.Replace("-", "");
            box.CaretIndex = box.Text.Length;
        }
        ReloadAndShow();
    }

    private void UserSearchBox_TextChanged(object? sender, TextChangedEventArgs e)
    {
        if (AllRadio == null || UserSearchBox == null) return;

        bool isSearching = !string.IsNullOrWhiteSpace(UserSearchBox.Text);
        AllRadio.IsEnabled = !isSearching;
        MyRadio.IsEnabled = !isSearching;

        if (isSearching && AllRadio.IsChecked != true)
        {
            AllRadio.IsChecked = true;
        }

        ReloadAndShow();
    }

    private void Filter_Changed(object? sender, RoutedEventArgs e)
    {
        if (UserSearchBox == null) return;

        if (MyRadio.IsChecked == true)
        {
            UserSearchBox.Text = string.Empty;
            UserSearchBox.IsEnabled = false;
        }
        else if (AllRadio.IsChecked == true)
        {
            UserSearchBox.IsEnabled = true;
        }

        ReloadAndShow();
    }

    private void Reset_Click(object? sender, RoutedEventArgs e)
    {
        UserSearchBox.Text = string.Empty;
        UserSearchBox.IsEnabled = true;
        DateFromPicker.SelectedDate = null;
        DateToPicker.SelectedDate = null;
        TimeFromBox.Text = string.Empty;
        TimeToBox.Text = string.Empty;
        AllRadio.IsChecked = true;
        AllRadio.IsEnabled = true;
        MyRadio.IsEnabled = true;
        ReloadAndShow();
    }

    // ВЫГРУЗКА В EXCEL (HTML-таблица с расширением .xls)
    private void Export_Click(object? sender, RoutedEventArgs e)
    {
        var items = GetFilteredRecords();
        if (items.Count == 0)
        {
            DialogHelper.Show(this, "Экспорт",
                "Нет данных для выгрузки с учётом текущих фильтров.", isError: true);
            return;
        }

        // Папка Документы пользователя
        string documentsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        string exportDir = Path.Combine(documentsPath, "HeapsortHistory");
        try { Directory.CreateDirectory(exportDir); }
        catch (Exception ex)
        {
            DialogHelper.Show(this, "Ошибка",
                $"Не удалось создать папку {exportDir}: {ex.Message}", isError: true);
            return;
        }

        string fileName = $"history_{DateTime.Now:yyyyMMdd_HHmmss}.xls";
        string path = Path.Combine(exportDir, fileName);

        var sb = new StringBuilder();
        sb.AppendLine("<html><head><meta charset=\"utf-8\"></head><body>");
        sb.AppendLine("<table border=\"1\">");
        sb.AppendLine("<tr><th>Логин</th><th>Дата</th><th>Исходный массив</th><th>Результат</th><th>Время (с)</th></tr>");

        var groups = items
            .GroupBy(r => r.User ?? string.Empty)
            .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase);

        bool firstGroup = true;
        foreach (var group in groups)
        {
            if (!firstGroup) sb.AppendLine("<tr><td colspan=\"5\"></td></tr>");
            firstGroup = false;

            foreach (var record in group.OrderBy(r => r.Timestamp))
            {
                double seconds = record.DurationMs / 1000.0;
                sb.AppendLine("<tr>");
                sb.AppendLine($"<td>{EscapeHtml(record.User)}</td>");
                sb.AppendLine($"<td>{record.Timestamp:dd.MM.yyyy HH:mm:ss}</td>");
                sb.AppendLine($"<td>{EscapeHtml(record.Source)}</td>");
                sb.AppendLine($"<td>{EscapeHtml(record.Result)}</td>");
                sb.AppendLine($"<td>{seconds:0.###}</td>");
                sb.AppendLine("</tr>");
            }
        }

        sb.AppendLine("</table></body></html>");

        try
        {
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
        }
        catch (Exception ex)
        {
            DialogHelper.Show(this, "Ошибка",
                $"Не удалось записать файл: {ex.Message}", isError: true);
            return;
        }

        DialogHelper.Show(this, "Экспорт выполнен",
            $"Выгружено записей: {items.Count}\n\nФайл сохранён:\n{path}\n\n" +
            "Файл откроется в Excel автоматически.");

        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = path,
                UseShellExecute = true
            });
        }
        catch { }
    }

    private static string EscapeHtml(string text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        return text
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\"", "&quot;")
            .Replace("'", "&#39;");
    }

    private void Refresh_Click(object? sender, RoutedEventArgs e) => ReloadAndShow();
    private void Close_Click(object? sender, RoutedEventArgs e) => Close();

    private static void AddRow(Grid grid, (string Text, bool IsHeader)[] cells, bool isHeader)
    {
        for (int i = 0; i < cells.Length; i++)
        {
            var block = new TextBlock
            {
                Text = cells[i].Text,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(6, 4),
                FontSize = isHeader ? 12 : 11,
                FontWeight = isHeader ? FontWeight.SemiBold : FontWeight.Normal,
                Foreground = isHeader
                    ? new SolidColorBrush(Color.Parse("#37474F"))
                    : new SolidColorBrush(Color.Parse("#455A64")),
                VerticalAlignment = VerticalAlignment.Top
            };
            Grid.SetColumn(block, i);
            grid.Children.Add(block);
        }
        if (isHeader)
            grid.Background = new SolidColorBrush(Color.Parse("#ECEFF1"));
    }
}