namespace heapsort;

/// <summary>Тип шага, который выполняет алгоритм за один такт таймера.</summary>
public enum HeapsortStepType
{
    /// <summary>Просто пояснение в лог, без изменения подсветки.</summary>
    Log,
    /// <summary>Сравнение элементов (подсветка жёлтым/оранжевым).</summary>
    Compare,
    /// <summary>Обмен элементов (подсветка красным), при воспроизведении выполняется перестановка.</summary>
    Swap,
    /// <summary>Элемент занял свою окончательную позицию (становится зелёным).</summary>
    Finish,
    /// <summary>Алгоритм полностью завершён.</summary>
    Done
}