using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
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

        // Мгновенное обновление при выборе дат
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

    // Основной метод фильтрации
    private void ReloadAndShow()
    {
        if (DateFromPicker == null || UserSearchBox == null) return;

        _records = HistoryRepository.LoadAll();
        
        // 1. Текстовый поиск по пользователю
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

        // 2. Фильтр по дате (от)
        if (DateFromPicker.SelectedDate.HasValue)
        {
            var dateFrom = DateFromPicker.SelectedDate.Value.Date;
            query = query.Where(r => r.Timestamp.Date >= dateFrom);
        }

        // 3. Фильтр по дате (до)
        if (DateToPicker.SelectedDate.HasValue)
        {
            var dateTo = DateToPicker.SelectedDate.Value.Date.AddDays(1).AddTicks(-1);
            query = query.Where(r => r.Timestamp <= dateTo);
        }

        // 4. Фильтр по времени (от)
        if (TryParseSeconds(TimeFromBox.Text, out double timeFrom))
        {
            query = query.Where(r => (r.DurationMs / 1000.0) >= timeFrom);
        }

        // 5. Фильтр по времени (до)
        if (TryParseSeconds(TimeToBox.Text, out double timeTo))
        {
            query = query.Where(r => (r.DurationMs / 1000.0) <= timeTo);
        }

        var items = query.OrderByDescending(r => r.Timestamp).ToList();

        // Подсчет статистики
        var total = _records.Count;
        var filteredSeconds = items.Sum(r => r.DurationMs) / 1000.0;
        
        SummaryText.Text = $"Всего записей: {total} | Найдено: {items.Count} | Суммарное время: {filteredSeconds:0.###} с";

        // Отрисовка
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
            string duration = TimeSpan.FromMilliseconds(record.DurationMs).TotalSeconds.ToString("0.###", CultureInfo.InvariantCulture);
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

    // Парсер времени с поддержкой точки и запятой
    private bool TryParseSeconds(string? text, out double value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        
        // Заменяем запятую на точку для InvariantCulture
        string normalized = text.Replace(',', '.');
        return double.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out value) && value >= 0;
    }

    // Защита от минуса и мгновенное обновление при вводе времени
    private void TimeBox_TextChanged(object? sender, TextChangedEventArgs e)
    {
        if (sender is TextBox box && !string.IsNullOrEmpty(box.Text) && box.Text.Contains('-'))
        {
            box.Text = box.Text.Replace("-", ""); // Удаляем минус, если ввели
            box.CaretIndex = box.Text.Length;
        }
        ReloadAndShow();
    }

    private void UserSearchBox_TextChanged(object? sender, TextChangedEventArgs e)
    {
        if (AllRadio == null) return;
        
        bool isSearching = !string.IsNullOrWhiteSpace(UserSearchBox.Text);
        
        AllRadio.IsEnabled = !isSearching;
        MyRadio.IsEnabled = !isSearching;

        ReloadAndShow();
    }

    private void Filter_Changed(object? sender, RoutedEventArgs e) => ReloadAndShow();

    private void Reset_Click(object? sender, RoutedEventArgs e)
    {
        UserSearchBox.Text = string.Empty; 
        DateFromPicker.SelectedDate = null;
        DateToPicker.SelectedDate = null;
        TimeFromBox.Text = string.Empty;
        TimeToBox.Text = string.Empty;

        AllRadio.IsChecked = true;
        AllRadio.IsEnabled = true;
        MyRadio.IsEnabled = true;

        ReloadAndShow();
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
        {
            grid.Background = new SolidColorBrush(Color.Parse("#ECEFF1"));
        }
    }
}