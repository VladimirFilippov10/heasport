using System;
using System.Collections.Generic;

namespace heapsort;

/// <summary>Один элементарный шаг пирамидальной сортировки для анимации.</summary>
public sealed class HeapsortStep
{
    public HeapsortStepType Type { get; }

    /// <summary>Индексы элементов, участвующих в шаге (для Compare и Swap — два, для Finish — один).</summary>
    public IReadOnlyList<int> Indices { get; }

    /// <summary>Пояснение, которое выводится в лог.</summary>
    public string Message { get; }

    public HeapsortStep(HeapsortStepType type, string message, params int[] indices)
    {
        Type = type;
        Message = message ?? string.Empty;
        Indices = indices ?? Array.Empty<int>();
    }
}