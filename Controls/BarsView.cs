using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace heapsort;

/// <summary>
/// Элемент визуализации: рисует массив в виде столбиков.
/// Сравниваемые элементы подсвечиваются оранжевым, обмениваемые — красным,
/// отсортированные — зелёным.
/// </summary>
public sealed class BarsView : Control
{
    public static readonly StyledProperty<IReadOnlyList<double>> ValuesProperty =
        AvaloniaProperty.Register<BarsView, IReadOnlyList<double>>(nameof(Values));

    public static readonly StyledProperty<IReadOnlyList<int>> CompareProperty =
        AvaloniaProperty.Register<BarsView, IReadOnlyList<int>>(nameof(Compare));

    public static readonly StyledProperty<IReadOnlyList<int>> SwapProperty =
        AvaloniaProperty.Register<BarsView, IReadOnlyList<int>>(nameof(Swap));

    public static readonly StyledProperty<IReadOnlyList<int>> SortedProperty =
        AvaloniaProperty.Register<BarsView, IReadOnlyList<int>>(nameof(Sorted));

    public IReadOnlyList<double> Values
    {
        get => GetValue(ValuesProperty) ?? Array.Empty<double>();
        set => SetValue(ValuesProperty, value);
    }

    public IReadOnlyList<int> Compare
    {
        get => GetValue(CompareProperty) ?? Array.Empty<int>();
        set => SetValue(CompareProperty, value);
    }

    public IReadOnlyList<int> Swap
    {
        get => GetValue(SwapProperty) ?? Array.Empty<int>();
        set => SetValue(SwapProperty, value);
    }

    public IReadOnlyList<int> Sorted
    {
        get => GetValue(SortedProperty) ?? Array.Empty<int>();
        set => SetValue(SortedProperty, value);
    }

    static BarsView()
    {
        AffectsRender<BarsView>(ValuesProperty, CompareProperty, SwapProperty, SortedProperty);
    }

    private static readonly IBrush BaseBrush = new SolidColorBrush(Color.Parse("#42A5F5"));
    private static readonly IBrush CompareBrush = new SolidColorBrush(Color.Parse("#FFB300"));
    private static readonly IBrush SwapBrush = new SolidColorBrush(Color.Parse("#E53935"));
    private static readonly IBrush SortedBrush = new SolidColorBrush(Color.Parse("#43A047"));
    private static readonly IBrush TextBrush = new SolidColorBrush(Color.Parse("#37474F"));

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var values = Values;
        if (values.Count == 0)
        {
            var hint = new FormattedText("Задайте массив (вручную, случайно, из файла или счётчиком)",
                CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Typeface.Default, 13, TextBrush);
            context.DrawText(hint, new Point(12, 12));
            return;
        }

        var compare = new HashSet<int>(Compare);
        var swap = new HashSet<int>(Swap);
        var sorted = new HashSet<int>(Sorted);

        double w = Bounds.Width;
        double h = Bounds.Height;
        double min = values.Min();
        double max = values.Max();
        if (double.IsNaN(min) || double.IsNaN(max)) return;
        if (Math.Abs(max - min) < 1e-9) max = min + 1.0;

        const double padTop = 20;
        const double padBottom = 6;
        double drawH = h - padTop - padBottom;
        if (drawH <= 1) return;

        double slot = w / values.Count;
        double barW = Math.Max(2, slot - 5);

        for (int i = 0; i < values.Count; i++)
        {
            double v = values[i];
            double frac = (v - min) / (max - min);
            if (frac < 0) frac = 0;
            if (frac > 1) frac = 1;

            double barH = Math.Max(3, frac * drawH);
            double x = i * slot + (slot - barW) / 2;
            double y = padTop + (drawH - barH);

            IBrush brush = BaseBrush;
            if (sorted.Contains(i)) brush = SortedBrush;
            if (compare.Contains(i)) brush = CompareBrush;
            if (swap.Contains(i)) brush = SwapBrush;

            context.FillRectangle(brush, new Rect(x, y, barW, barH));

            var label = new FormattedText(v.ToString("0.##"), CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight, Typeface.Default, 10, TextBrush);
            context.DrawText(label, new Point(x + Math.Max(0, (barW - label.Width) / 2), y - 15));
        }
    }
}