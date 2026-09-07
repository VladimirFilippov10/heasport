using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;

namespace heapsort;

/// <summary>
/// Окно истории сортировок. Показывает «псевдоСУБД» поверх JSON-файла:
/// выборки и агрегаты выполняются через LINQ (Все / Только мои).
/// </summary>
public sealed partial class HistoryWindow : Window
{
    private readonly string _user;
    private List<SortRecord> _records = new();

    public HistoryWindow(string user)
    {
        InitializeComponent();
        _user = user;
        BuildGrid();
        ReloadAndShow();
    }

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

    private void ReloadAndShow()
    {
        _records = HistoryRepository.LoadAll();
        var (total, mine, totalSeconds) = HistoryRepository.GetStats(_user);
        SummaryText.Text = $"Всего: {total}   Моих: {mine}   Суммарное время: {totalSeconds:0.###} с";

        // LINQ-запросы к «псевдоБД»: фильтрация по пользователю + сортировка по дате.
        IEnumerable<SortRecord> query = AllRadio.IsChecked == true
            ? _records.OrderByDescending(r => r.Timestamp)
            : _records
                .Where(r => string.Equals(r.User, _user, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(r => r.Timestamp);

        RowsPanel.Children.Clear();
        var items = query.ToList();

        if (items.Count == 0)
        {
            RowsPanel.Children.Add(new TextBlock
            {
                Text = "Записей пока нет. Выполните сортировку в главном окне.",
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

    private void Filter_Changed(object? sender, RoutedEventArgs e)
    {
        if (RowsPanel is null || AllRadio is null) return;
        ReloadAndShow();
    }

    private void Refresh_Click(object? sender, RoutedEventArgs e) => ReloadAndShow();

    private void Close_Click(object? sender, RoutedEventArgs e) => Close();
}