using System;
using System.IO;
using System.Reflection;

namespace TestAutomationShell;

/// <summary>
/// Класс для поиска папки с автотестами (Tests) в структуре каталогов проекта.
/// </summary>
internal static class TestProjectLocator
{
    /// <summary>
    /// Пытается найти путь к каталогу "Tests", содержащему "playwright.config.ts", поднимаясь вверх по дереву каталогов.
    /// </summary>
    /// <returns>Абсолютный путь к каталогу "Tests" или null, если папка не найдена.</returns>
    internal static string? TryFindTestsDirectory()
    {
        // 1. Поиск вверх от базовой папки текущего домена (BaseDirectory)
        var start = new DirectoryInfo(AppContext.BaseDirectory);
        for (var dir = start; dir != null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "Tests", "playwright.config.ts");
            if (File.Exists(candidate))
            {
                return Path.Combine(dir.FullName, "Tests");
            }
        }

        // 2. Альтернативный поиск вверх от директории запущенного процесса (обход ограничения Single-File App)
        var processPath = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName;
        if (!string.IsNullOrEmpty(processPath))
        {
            var asmDir = new DirectoryInfo(Path.GetDirectoryName(processPath)!);
            for (var dir = asmDir; dir != null; dir = dir.Parent)
            {
                var candidate = Path.Combine(dir.FullName, "Tests", "playwright.config.ts");
                if (File.Exists(candidate))
                {
                    return Path.Combine(dir.FullName, "Tests");
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Возвращает путь к исполняемому файлу локального Playwright CLI.
    /// Если локальный файл не найден в node_modules, возвращает глобальную команду "playwright".
    /// </summary>
    /// <param name="testsRoot">Абсолютный путь к каталогу тестов.</param>
    /// <returns>Путь к playwright.cmd или строка "playwright".</returns>
    internal static string GetPlaywrightCli(string testsRoot)
    {
        var local = Path.Combine(testsRoot, "node_modules", ".bin", "playwright.cmd");
        return File.Exists(local) ? local : "playwright";
    }
}
