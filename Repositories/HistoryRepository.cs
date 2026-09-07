using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace heapsort;

/// <summary>
/// «ПсевдоСУБД» истории сортировок на основе JSON-файла.
/// Вся работа с данными — через LINQ: фильтрация по пользователю,
/// сортировка по дате, подсчёт статистики.
/// </summary>
public static class HistoryRepository
{
    private static readonly string DataFile = SavePaths.GetPath("history.json");

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static List<SortRecord> LoadAll()
    {
        try
        {
            if (!File.Exists(DataFile)) return new List<SortRecord>();
            string json = File.ReadAllText(DataFile);
            return JsonSerializer.Deserialize<List<SortRecord>>(json) ?? new List<SortRecord>();
        }
        catch
        {
            return new List<SortRecord>();
        }
    }

    public static void Add(SortRecord record)
    {
        var all = LoadAll();
        all.Add(record);
        Directory.CreateDirectory(Path.GetDirectoryName(DataFile)!);
        File.WriteAllText(DataFile, JsonSerializer.Serialize(all, JsonOptions));
    }

    // ---- LINQ-запросы (условный SQL: SELECT ... WHERE ... ORDER BY) ----

    /// <summary>Все записи, новые сверху.</summary>
    public static List<SortRecord> GetAll() =>
        LoadAll()
            .OrderByDescending(r => r.Timestamp)
            .ToList();

    /// <summary>Только записи указанного пользователя.</summary>
    public static List<SortRecord> GetByUser(string user) =>
        LoadAll()
            .Where(r => string.Equals(r.User, user, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(r => r.Timestamp)
            .ToList();

    /// <summary>Сводная статистика (Aggregate-запросы в стиле SQL COUNT/AVG).</summary>
    public static (int Total, int Mine, double TotalSeconds) GetStats(string user)
    {
        var all = LoadAll();
        int mine = all.Count(r => string.Equals(r.User, user, StringComparison.OrdinalIgnoreCase));
        double totalSeconds = all.Sum(r => r.DurationMs) / 1000.0;
        return (all.Count, mine, totalSeconds);
    }

    /// <summary>Удаление записей пользователя (для тестов/администрирования).</summary>
    public static void RemoveByUser(string user)
    {
        var remaining = LoadAll()
            .Where(r => !string.Equals(r.User, user, StringComparison.OrdinalIgnoreCase))
            .ToList();
        Directory.CreateDirectory(Path.GetDirectoryName(DataFile)!);
        File.WriteAllText(DataFile, JsonSerializer.Serialize(remaining, JsonOptions));
    }
}