using System;

namespace heapsort;

/// <summary>Запись в истории сортировок (файл history.json).</summary>
public sealed class SortRecord
{
    public DateTime Timestamp { get; set; }
    public string User { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public string Result { get; set; } = string.Empty;
    public double Speed { get; set; }
    public long DurationMs { get; set; }
}