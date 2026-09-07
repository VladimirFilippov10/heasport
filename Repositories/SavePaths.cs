using System;
using System.IO;

namespace heapsort;

/// <summary>
/// Пути к важным папкам проекта:
/// data/ — файлы сохранений (users.json, history.json);
/// Examples/ — примеры текстовых файлов для загрузки массива.
/// Папки ищутся рядом с исходниками (heapsort.csproj), а не в bin —
/// чтобы данные не терялись при пересборке.
/// </summary>
public static class SavePaths
{
    /// <summary>Корень проекта (папка, где лежит heapsort.csproj).</summary>
    public static string ProjectDir { get; } = ResolveProjectDir();

    /// <summary>Папка, в которой лежат файлы сохранений.</summary>
    public static string DataDir { get; } = Path.Combine(ProjectDir, "data");

    /// <summary>Папка с примерами текстовых файлов для загрузки массива.</summary>
    public static string ExamplesDir { get; } = Path.Combine(ProjectDir, "Examples");

    /// <summary>Полный путь к файлу сохранения по имени файла (например, users.json).</summary>
    public static string GetPath(string fileName) => Path.Combine(DataDir, fileName);

    private static string ResolveProjectDir()
    {
        // Поднимаемся от каталога приложения вверх, пока не найдём файл проекта.
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "heapsort.csproj")))
                return dir.FullName;
        }

        // Резервный вариант для опубликованного приложения.
        return AppContext.BaseDirectory;
    }
}