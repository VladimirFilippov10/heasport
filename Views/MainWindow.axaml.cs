using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;

namespace heapsort;

// Главное окно: визуализация пирамидальной сортировки
public partial class MainWindow : Window
{
    private readonly string _user;
    private readonly ObservableCollection<string> _log = new();
    private readonly DispatcherTimer _timer = new();
    private double[] _array = Array.Empty<double>();
    private double[] _original = Array.Empty<double>();
    private double[] _display = Array.Empty<double>();
    private List<HeapsortStep> _steps = new();
    private int _stepIndex;
    private bool _active;
    private bool _paused;
    private bool _updatingSize;
    private bool _closed;
    private readonly Stopwatch _stopwatch = new();
    private readonly HashSet<int> _compare = new();
    private readonly HashSet<int> _swap = new();
    private readonly HashSet<int> _sorted = new();

    // ОБЯЗАТЕЛЬНЫЙ конструктор без параметров — устраняет AVLN3001.
    // Используется загрузчиком XAML; логика пользователя — во втором конструкторе.
    public MainWindow()
    {
        InitializeComponent();
    }

    // Конструктор окна
    public MainWindow(string user) : this()
    {
        _user = user;
        UserLabel.Text = $"Пользователь: {_user}";

        // Проверка роли и показ кнопки админ-панели
        bool isAdmin = UserRepository.IsAdmin(_user);
        if (isAdmin)
        {
            RoleLabel.Text = "Роль: Администратор";
            RoleLabel.Foreground = new SolidColorBrush(Color.Parse("#D32F2F"));
            AdminPanelBtn.IsVisible = true;
        }
        else
        {
            RoleLabel.Text = "Роль: Пользователь";
            RoleLabel.Foreground = new SolidColorBrush(Color.Parse("#388E3C"));
            AdminPanelBtn.IsVisible = false;
        }

        LogList.ItemsSource = _log;

        // Диапазон генерации по умолчанию
        if (string.IsNullOrWhiteSpace(MinBox.Text)) MinBox.Text = "1";
        if (string.IsNullOrWhiteSpace(MaxBox.Text)) MaxBox.Text = "100";

        // Обработчики ввода
        ManualBox.InvalidInput += (_, _) =>
            DialogHelper.Show(this, "Защита ввода",
                "В это поле можно вводить только цифры, пробелы, знак минуса " +
                "и десятичный разделитель (точку/запятую).");
        MinBox.InvalidInput += (_, _) => ShowInputWarning();
        MaxBox.InvalidInput += (_, _) => ShowInputWarning();
        MinBox.TextChanged += (_, _) => UpdateGenButton();
        MaxBox.TextChanged += (_, _) => UpdateGenButton();
        SizeBox.ValueChanged += (_, _) => OnSizeChanged();

        _timer.Tick += OnTick;
        Closed += (_, _) => _closed = true;

        SetArray(MakeRandomArray(10, force: true));
        UpdateGenButton();
    }

    // Показ предупреждения о недопустимом вводе
    private void ShowInputWarning() =>
        DialogHelper.Show(this, "Защита ввода",
            "Допустимы только цифры, пробел, минус и десятичный разделитель.");

    // Установка массива
    private void SetArray(double[] values)
    {
        _array = (double[])values.Clone();
        if (!_active)
        {
            _original = (double[])_array.Clone();
            _display = (double[])_array.Clone();
            _compare.Clear();
            _swap.Clear();
            _sorted.Clear();
            RefreshBars();
        }

        ArrayText.Text = "[" + string.Join(", ", _array.Select(v => v.ToString("0.##"))) + "]";
        ManualBox.Text = string.Join(" ", _array.Select(v => v.ToString("0.##")));

        if (!_updatingSize)
        {
            _updatingSize = true;
            SizeBox.Value = _array.Length;
            _updatingSize = false;
        }

        AddLog($"Задан массив из {_array.Length} элементов: [{string.Join("; ", _array.Select(v => v.ToString("0.##")))}]");
    }

    // Генерация случайного массива
    private double[] MakeRandomArray(int n, bool force = false)
    {
        double min = TryParse(MinBox.Text) ?? (force ? 1 : double.NaN);
        double max = TryParse(MaxBox.Text) ?? (force ? 100 : double.NaN);
        if (double.IsNaN(min) || double.IsNaN(max) || min >= max)
        {
            min = 1;
            max = 100;
        }

        var rnd = new Random();
        var arr = new double[n];
        for (int i = 0; i < n; i++)
            arr[i] = Math.Round(min + rnd.NextDouble() * (max - min), 2);
        return arr;
    }

    // Разбор строки в число
    private static double? TryParse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        return double.TryParse(text.Replace(',', '.'),
            NumberStyles.Float, CultureInfo.InvariantCulture, out double value)
            ? value
            : null;
    }

    // Разбор строки в массив чисел
    private static double[]? ParseNumbers(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var tokens = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length < 2 || tokens.Length > 30) return null;

        var numbers = new List<double>(tokens.Length);
        foreach (var token in tokens)
        {
            var value = TryParse(token);
            if (value is null) return null;
            numbers.Add(value.Value);
        }
        return numbers.ToArray();
    }

    // Изменение количества элементов
    private void OnSizeChanged()
    {
        if (_updatingSize || _active) return;
        int n = (int)(SizeBox.Value ?? 10);
        if (n < 2 || n > 30) return;
        SetArray(MakeRandomArray(n));
    }

    // Обновление состояния кнопки генерации
    private void UpdateGenButton()
    {
        double? min = TryParse(MinBox.Text);
        double? max = TryParse(MaxBox.Text);
        bool valid = min.HasValue && max.HasValue && min.Value < max.Value;
        GenButton.IsEnabled = valid;

        if (!valid)
        {
            if (!min.HasValue)
                ToolTip.SetTip(GenButton, "Укажите минимальное значение (число).");
            else if (!max.HasValue)
                ToolTip.SetTip(GenButton, "Укажите максимальное значение (число).");
            else
                ToolTip.SetTip(GenButton, "Минимум должен быть строго меньше максимума.");
        }
        else
        {
            ToolTip.SetTip(GenButton,
                $"Сгенерировать {SizeBox.Value ?? 10} чисел в диапазоне [{min!.Value:0.##}; {max!.Value:0.##}]");
        }
    }

    // Применение массива из ручного ввода
    private void Apply_Click(object? sender, RoutedEventArgs e)
    {
        var numbers = ParseNumbers(ManualBox.Text);
        if (numbers is null)
        {
            DialogHelper.Show(this, "Ошибка ввода",
                "Введите от 2 до 30 чисел через пробел. Разрешены только числа, " +
                "пробелы, минус и десятичный разделитель.", isError: true);
            return;
        }
        SetArray(numbers);
    }

    // Генерация массива по кнопке
    private void Generate_Click(object? sender, RoutedEventArgs e)
    {
        double? min = TryParse(MinBox.Text);
        double? max = TryParse(MaxBox.Text);
        if (!min.HasValue || !max.HasValue || min.Value >= max.Value)
        {
            DialogHelper.Show(this, "Некорректный диапазон",
                "Укажите числовые границы так, чтобы минимум был строго меньше максимума.",
                isError: true);
            return;
        }

        int n = (int)(SizeBox.Value ?? 10);
        if (n < 2 || n > 30)
        {
            DialogHelper.Show(this, "Некорректное количество",
                "Количество элементов должно быть от 2 до 30.", isError: true);
            return;
        }

        SetArray(MakeRandomArray(n));
    }

    // Загрузка массива из файла
    private async void File_Click(object? sender, RoutedEventArgs e)
    {
        var options = new FilePickerOpenOptions
        {
            Title = "Выберите текстовый файл с числами",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Текстовые файлы") { Patterns = new[] { "*.txt", "*.csv", "*.dat" } },
                new FilePickerFileType("Все файлы") { Patterns = new[] { "*" } }
            }
        };

        try
        {
            if (Directory.Exists(SavePaths.ExamplesDir))
                options.SuggestedStartLocation = await StorageProvider.TryGetFolderFromPathAsync(SavePaths.ExamplesDir);
        }
        catch
        {
            // Игнорируем ошибки пути по умолчанию
        }

        var files = await StorageProvider.OpenFilePickerAsync(options);
        if (files.Count == 0) return;

        var path = files[0].TryGetLocalPath();
        if (string.IsNullOrEmpty(path))
        {
            DialogHelper.Show(this, "Ошибка",
                "Не удалось получить путь к выбранному файлу.", isError: true);
            return;
        }
        if (!File.Exists(path))
        {
            DialogHelper.Show(this, "Ошибка", $"Файл не существует: {path}", isError: true);
            return;
        }

        string content;
        try
        {
            content = File.ReadAllText(path);
        }
        catch (Exception ex)
        {
            DialogHelper.Show(this, "Ошибка", $"Не удалось прочитать файл: {ex.Message}", isError: true);
            return;
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            DialogHelper.Show(this, "Ошибка", "Файл пуст — в нём нет ни одного числа.", isError: true);
            return;
        }

        var tokens = content.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var numbers = new List<double>(tokens.Length);
        foreach (var token in tokens)
        {
            var value = TryParse(token);
            if (value is null)
            {
                DialogHelper.Show(this, "Ошибка формата файла",
                    $"В файле найдены некорректные данные: «{token}». " +
                    "Файл должен содержать только числа, разделённые пробелами или переводами строк.",
                    isError: true);
                return;
            }
            numbers.Add(value.Value);
        }

        if (numbers.Count < 2 || numbers.Count > 30)
        {
            DialogHelper.Show(this, "Ошибка",
                $"В файле {numbers.Count} чисел, а нужно от 2 до 30.", isError: true);
            return;
        }

        SetArray(numbers.ToArray());
        AddLog($"Загружен файл: {path}");
    }

    // Открытие окна истории
    private void History_Click(object? sender, RoutedEventArgs e) =>
        _ = new HistoryWindow(_user).ShowDialog(this);

    // Открытие админ-панели
    private void AdminPanel_Click(object? sender, RoutedEventArgs e)
    {
        var adminWindow = new AdminWindow(_user);
        adminWindow.ShowDialog(this);
    }

    // Запуск сортировки
    private async void Start_Click(object? sender, RoutedEventArgs e)
    {
        if (_active) return;
        if (_array.Length < 2 || _array.Length > 30)
        {
            DialogHelper.Show(this, "Ошибка",
                "Нельзя сортировать: задайте массив из 2..30 элементов.", isError: true);
            return;
        }

        SetInputsEnabled(false);
        StatusText.Text = "Подготовка шагов алгоритма…";

        try
        {
            var steps = await Task.Run(() => HeapsortAlgorithm.StepsFor(_array));
            if (_closed) return;
            _steps = steps;
            _stepIndex = 0;
            _original = (double[])_array.Clone();
            _display = (double[])_array.Clone();
        }
        catch (Exception ex)
        {
            StatusText.Text = "Не удалось подготовить шаги алгоритма.";
            DialogHelper.Show(this, "Ошибка", ex.Message, isError: true);
            SetInputsEnabled(true);
            return;
        }

        _log.Clear();
        _compare.Clear();
        _swap.Clear();
        _sorted.Clear();
        RefreshBars();

        _active = true;
        _paused = false;
        StartBtn.IsEnabled = false;
        PauseBtn.IsEnabled = true;
        StopBtn.IsEnabled = true;
        PauseBtn.Content = "Пауза";
        _timer.Interval = TimeSpan.FromMilliseconds(DelayForSpeed());
        _stopwatch.Restart();
        _timer.Start();
        StatusText.Text = "Идёт сортировка… (скорость: " + ((int)SpeedSlider.Value) + ")";
    }

    // Задержка между шагами в зависимости от скорости
    private double DelayForSpeed()
    {
        int speed = (int)SpeedSlider.Value;
        return Math.Max(10, 1000 - speed * 10);
    }

    // Один шаг анимации
    private void OnTick(object? sender, EventArgs e)
    {
        if (!_active) return;
        if (_closed)
        {
            _timer.Stop();
            return;
        }
        if (_stepIndex >= _steps.Count)
        {
            FinishPlayback();
            return;
        }

        var step = _steps[_stepIndex++];
        switch (step.Type)
        {
            case HeapsortStepType.Compare:
                _compare.Clear();
                _swap.Clear();
                foreach (var index in step.Indices) _compare.Add(index);
                break;

            case HeapsortStepType.Swap:
            {
                var indices = step.Indices;
                if (indices.Count == 2)
                {
                    (_display[indices[0]], _display[indices[1]]) =
                        (_display[indices[1]], _display[indices[0]]);
                    _compare.Clear();
                    _swap.Clear();
                    _swap.Add(indices[0]);
                    _swap.Add(indices[1]);
                }
                break;
            }

            case HeapsortStepType.Finish:
                foreach (var index in step.Indices) _sorted.Add(index);
                break;

            case HeapsortStepType.Done:
                FinishPlayback();
                return;
        }

        if (!string.IsNullOrEmpty(step.Message)) AddLog(step.Message);
        RefreshBars();
        if (_stepIndex >= _steps.Count) FinishPlayback();
    }

    // Завершение сортировки
    private void FinishPlayback()
    {
        if (!_active) return;
        _active = false;
        _timer.Stop();
        _paused = false;
        _stopwatch.Stop();

        var record = new SortRecord
        {
            Timestamp = DateTime.Now,
            User = _user,
            Source = "[" + string.Join(", ", _original.Select(v => v.ToString("0.##"))) + "]",
            Result = "[" + string.Join(", ", _display.Select(v => v.ToString("0.##"))) + "]",
            Speed = SpeedSlider.Value,
            DurationMs = _stopwatch.ElapsedMilliseconds
        };
        HistoryRepository.Add(record);

        double seconds = record.DurationMs / 1000.0;
        StatusText.Text = $"Сортировка завершена за {seconds:0.###} с. Запись добавлена в историю.";
        ResetButtons();
        SetInputsEnabled(true);
        RefreshBars();
        AddLog("Сортировка завершена — запись сохранена в историю.");

        DialogHelper.Show(this, "Сортировка завершена",
            $"Массив отсортирован за {seconds:0.###} с. " +
            "Запись добавлена в историю (см. кнопку «История сортировок»).");
    }

    // Пауза и продолжение
    private void Pause_Click(object? sender, RoutedEventArgs e)
    {
        if (!_active) return;
        if (_paused)
        {
            _paused = false;
            _timer.Start();
            PauseBtn.Content = "Пауза";
            StatusText.Text = "Сортировка продолжается…";
        }
        else
        {
            _paused = true;
            _timer.Stop();
            PauseBtn.Content = "Продолжить";
            StatusText.Text = "Пауза — текущий шаг заморожен.";
        }
    }

    // Остановка сортировки
    private void Stop_Click(object? sender, RoutedEventArgs e)
    {
        if (!_active) return;
        _timer.Stop();
        _active = false;
        _paused = false;
        _display = (double[])_original.Clone();
        _compare.Clear();
        _swap.Clear();
        _sorted.Clear();
        RefreshBars();
        StatusText.Text = "Сортировка остановлена: массив возвращён к исходному виду.";
        ResetButtons();
        SetInputsEnabled(true);
        AddLog("Сортировка остановлена пользователем.");
    }

    // Возврат кнопок в исходное состояние
    private void ResetButtons()
    {
        StartBtn.IsEnabled = true;
        PauseBtn.IsEnabled = false;
        StopBtn.IsEnabled = false;
        PauseBtn.Content = "Пауза";
    }

    // Блокировка/разблокировка полей ввода
    private void SetInputsEnabled(bool enabled)
    {
        ManualBox.IsEnabled = enabled;
        ApplyButton.IsEnabled = enabled;
        MinBox.IsEnabled = enabled;
        MaxBox.IsEnabled = enabled;
        SizeBox.IsEnabled = enabled;
        if (enabled) UpdateGenButton();
        else GenButton.IsEnabled = false;
        FileButton.IsEnabled = enabled;
    }

    // Обновление визуализации
    private void RefreshBars()
    {
        // Клонируем массив, чтобы AffectsRender срабатывал при каждом шаге
        BarsView.Values = (double[])_display.Clone();
        BarsView.Compare = _compare.ToArray();
        BarsView.Swap = _swap.ToArray();
        BarsView.Sorted = _sorted.ToArray();
    }

    // Добавление записи в лог
    private void AddLog(string message)
    {
        _log.Add(message);
        if (_log.Count > 600) _log.RemoveAt(0);
        try
        {
            if (_log.Count > 0 && LogList.IsArrangeValid)
                LogList.ScrollIntoView(_log[^1]);
        }
        catch
        {
            // Окно ещё не показано — прокрутку выполним при следующем шаге
        }
    }
}