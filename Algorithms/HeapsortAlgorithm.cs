using System;
using System.Collections.Generic;
using System.Linq;

namespace heapsort;

/// <summary>
/// Пирамидальная сортировка, реализованная отдельно от интерфейса.
/// Метод <see cref="StepsFor"/> заранее просчитывает всю последовательность
/// элементарных шагов, которую затем по одному воспроизводит таймер.
/// Дополнительно это позволяет тестировать алгоритм независимо (см. HeapsortSelfTest).
/// </summary>
public static class HeapsortAlgorithm
{
    public static List<HeapsortStep> StepsFor(IReadOnlyList<double> source)
    {
        var a = source.ToArray();
        var steps = new List<HeapsortStep>();
        int n = a.Length;

        if (n < 2 || n > 30)
        {
            steps.Add(new HeapsortStep(HeapsortStepType.Log,
                "Для сортировки нужен массив от 2 до 30 элементов"));
            steps.Add(new HeapsortStep(HeapsortStepType.Done, "Сортировка не выполнялась"));
            return steps;
        }

        void Log(string msg) => steps.Add(new HeapsortStep(HeapsortStepType.Log, msg));

        void Compare(int i, int j, string msg) =>
            steps.Add(new HeapsortStep(HeapsortStepType.Compare, msg, i, j));

        void SwapValue(int i, int j, string msg)
        {
            steps.Add(new HeapsortStep(HeapsortStepType.Swap, msg, i, j));
            (a[i], a[j]) = (a[j], a[i]);
        }

        void Finish(int i, string msg) =>
            steps.Add(new HeapsortStep(HeapsortStepType.Finish, msg, i));

        string F(int idx) => $"[{idx}]={a[idx]:0.##}";

        // Просейка: восстанавливает свойство кучи для узла root при размере size.
        void SiftDown(int root, int size)
        {
            while (true)
            {
                int child = 2 * root + 1;
                if (child >= size) return;

                int largest = child;
                if (child + 1 < size)
                {
                    Compare(child, child + 1, $"Сравниваем потомков: {F(child)} и {F(child + 1)}");
                    if (a[child + 1].CompareTo(a[child]) > 0) largest = child + 1;
                }

                Compare(largest, root, $"Сравниваем: {F(largest)} и {F(root)}");
                if (a[largest].CompareTo(a[root]) <= 0) return;

                SwapValue(root, largest,
                    $"Обмен местами: {F(root)} ⇄ {F(largest)}, узел {root} больше не корень кучи");
                root = largest;
            }
        }

        // Фаза 1: построение бинарной кучи из исходного массива.
        Log($"Построение бинарной кучи из {n} элементов");
        int heapSize = n;
        for (int build = n / 2 - 1; build >= 0; build--)
        {
            Log($"Просейка узла {F(build)} для восстановления свойств кучи");
            SiftDown(build, heapSize);
        }
        Log("Куча построена: в корне наибольший элемент");

        // Фаза 2: поочерёдное извлечение максимума из корня в конец массива.
        for (int end = n - 1; end > 0; end--)
        {
            SwapValue(0, end, $"Обмен корня {F(0)} с последним элементом {F(end)}");
            Finish(end, $"Элемент {F(end)} занял свою позицию — отсортирован");
            heapSize = end;
            Log("Восстановление свойств кучи после уменьшения размера");
            SiftDown(0, heapSize);
        }

        Finish(0, "Элемент [0] занял свою позицию — отсортирован");
        Log("Сортировка завершена: массив упорядочен по возрастанию");
        steps.Add(new HeapsortStep(HeapsortStepType.Done, "Готово"));

        return steps;
    }
}