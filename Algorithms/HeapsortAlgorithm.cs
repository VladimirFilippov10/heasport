using System;
using System.Collections.Generic;
using System.Linq;

namespace heapsort;

public static class HeapsortAlgorithm
{
    private const int MaxArraySize = 500;

    public static List<HeapsortStep> StepsFor(IReadOnlyList<double> source, bool ascending = true)
    {
        var a = source.ToArray();
        var steps = new List<HeapsortStep>();
        int n = a.Length;

        if (n < 2 || n > MaxArraySize)
        {
            steps.Add(new HeapsortStep(HeapsortStepType.Log,
                $"Для сортировки нужен массив от 2 до {MaxArraySize} элементов"));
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
                    // Для сортировки по убыванию ищем минимум, для возрастания — максимум
                    bool shouldSwap = ascending 
                        ? a[child + 1].CompareTo(a[child]) > 0 
                        : a[child + 1].CompareTo(a[child]) < 0;
                    if (shouldSwap) largest = child + 1;
                }
                Compare(largest, root, $"Сравниваем: {F(largest)} и {F(root)}");
                bool shouldSwapRoot = ascending 
                    ? a[largest].CompareTo(a[root]) > 0 
                    : a[largest].CompareTo(a[root]) < 0;
                if (!shouldSwapRoot) return;
                SwapValue(root, largest,
                    $"Обмен местами: {F(root)} ⇄ {F(largest)}, узел {root} больше не корень кучи");
                root = largest;
            }
        }

        string direction = ascending ? "возрастанию" : "убыванию";
        Log($"Построение бинарной кучи из {n} элементов (сортировка по {direction})");
        int heapSize = n;
        for (int build = n / 2 - 1; build >= 0; build--)
        {
            Log($"Просейка узла {F(build)} для восстановления свойств кучи");
            SiftDown(build, heapSize);
        }
        Log("Куча построена");

        for (int end = n - 1; end > 0; end--)
        {
            SwapValue(0, end, $"Обмен корня {F(0)} с последним элементом {F(end)}");
            Finish(end, $"Элемент {F(end)} занял свою позицию — отсортирован");
            heapSize = end;
            Log("Восстановление свойств кучи после уменьшения размера");
            SiftDown(0, heapSize);
        }
        Finish(0, "Элемент [0] занял свою позицию — отсортирован");
        Log($"Сортировка завершена: массив упорядочен по {direction}");
        steps.Add(new HeapsortStep(HeapsortStepType.Done, "Готово"));
        return steps;
    }
}