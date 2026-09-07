using System;
using System.IO;
using System.Linq;

namespace heapsort;

/// <summary>
/// Независимый тест алгоритма (без интерфейса).
/// Запуск: dotnet run --project heapsort -- --selftest
/// Воспроизводит шаги алгоритма и проверяет, что итоговый массив отсортирован.
/// </summary>
public static class HeapsortSelfTest
{
    public static int Run()
    {
        var rnd = new Random(12345);
        int fails = 0;
        const int iterations = 200;

        for (int t = 0; t < iterations; t++)
        {
            int n = rnd.Next(2, 31);
            var input = Enumerable.Range(0, n)
                .Select(_ => Math.Round(rnd.NextDouble() * 200 - 100, 2))
                .ToArray();

            var steps = HeapsortAlgorithm.StepsFor(input);
            var played = (double[])input.Clone();

            bool done = false;
            foreach (var step in steps)
            {
                switch (step.Type)
                {
                    case HeapsortStepType.Swap:
                    {
                        var idx = step.Indices;
                        if (idx.Count == 2)
                        {
                            (played[idx[0]], played[idx[1]]) = (played[idx[1]], played[idx[0]]);
                        }
                        break;
                    }
                    case HeapsortStepType.Done:
                        done = true;
                        break;
                }
            }

            var expected = (double[])input.Clone();
            Array.Sort(expected);

            if (!done || !played.SequenceEqual(expected))
            {
                fails++;
                Console.WriteLine($"Провал на прогоне {t}: {string.Join(", ", input)}");
            }
        }

        string verdict = fails == 0 ? "УСПЕХ" : $"СБОЕВ: {fails}";
        Console.WriteLine($"HeapsortSelfTest: выполнено прогонов {iterations}, ошибок {fails} — {verdict}");
        return fails + RunRepositoriesTest();
    }

    private static int RunRepositoriesTest()
    {
        int errors = 0;
        string testUser = "selftest_" + Guid.NewGuid().ToString("N")[..8];

        try
        {
            // 1) Пользователи: регистрация + проверка пароля + шифрование.
            bool registered = UserRepository.Register(testUser, "secret-123");
            if (!registered) errors++;

            bool okPassword = UserRepository.Verify(testUser, "secret-123");
            bool wrongPassword = UserRepository.Verify(testUser, "bad");
            bool duplicateBlocked = UserRepository.Register(testUser, "another");

            // Пароль не должен храниться в файле открытым текстом.
            string json = File.ReadAllText(SavePaths.GetPath("users.json"));
            bool plaintextLeaked = json.Contains("secret-123", StringComparison.Ordinal);

            if (!okPassword || wrongPassword || duplicateBlocked || plaintextLeaked) errors++;

            // 2) История: запись + выборки через LINQ.
            HistoryRepository.Add(new SortRecord
            {
                Timestamp = DateTime.Now,
                User = testUser,
                Source = "[3,1,2]",
                Result = "[1,2,3]",
                Speed = 60,
                DurationMs = 1250
            });
            HistoryRepository.Add(new SortRecord
            {
                Timestamp = DateTime.Now.AddSeconds(-5),
                User = testUser,
                Source = "[9,4]",
                Result = "[4,9]",
                Speed = 30,
                DurationMs = 500
            });

            var mine = HistoryRepository.GetByUser(testUser);
            var stats = HistoryRepository.GetStats(testUser);

            if (mine.Count != 2 || stats.Mine != 2 || stats.TotalSeconds < 1.5) errors++;
            if (HistoryRepository.GetByUser("no_such_user_" + Guid.NewGuid().ToString("N")).Count != 0) errors++;

            Console.WriteLine(errors == 0
                ? "RepositoriesTest: регистрация/пароли/история/LINQ — УСПЕХ"
                : $"RepositoriesTest: найдено ошибок {errors}");
        }
        finally
        {
            // Полная очистка тестовых данных.
            UserRepository.Delete(testUser);
            HistoryRepository.RemoveByUser(testUser);
        }

        return errors;
    }
}