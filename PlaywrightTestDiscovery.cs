using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace TestAutomationShell;

/// <summary>
/// Статический класс для обнаружения тестов Playwright в проекте.
/// </summary>
internal static class PlaywrightTestDiscovery
{
    // Регулярное выражение для парсинга вывода команды `playwright test --list`.
    // Извлекает путь к файлу спецификации (*.spec.*) и название теста.
    private static readonly Regex ListLine = new(
        @"^\s*(?:\[.+?\]\s*.+?\s*)?([^\s]+\.spec\.[a-z]+)[^ ]*\s*.+?\s*(.+)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>
    /// Выполняет команду <c>npx playwright test --list</c> для chromium проекта и считывает найденные тесты.
    /// </summary>
    /// <param name="testsRoot">Корневая папка автотестов.</param>
    /// <param name="playwrightCli">Путь к команде запуска Playwright CLI (например, cmd-скрипту).</param>
    /// <returns>Список обнаруженных тестов, отсортированных по файлу и названию.</returns>
    internal static IReadOnlyList<DiscoveredPlaywrightTest> ListTests(string testsRoot, string playwrightCli)
    {
        // Конструируем ProcessStartInfo для вызова cmd.exe и выполнения npx playwright test --list
        var psi = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            WorkingDirectory = testsRoot,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        psi.ArgumentList.Add("/c");
        // Разделяем переданный playwrightCli на саму команду и аргументы (если это строка с пробелами, cmd /c обработает)
        psi.ArgumentList.Add(playwrightCli);
        psi.ArgumentList.Add("test");
        psi.ArgumentList.Add("--list");

        // Запуск процесса сканирования
        using var p = Process.Start(psi) ?? throw new InvalidOperationException("Не удалось запустить Playwright.");
        var stdout = p.StandardOutput.ReadToEnd();
        var stderr = p.StandardError.ReadToEnd();
        p.WaitForExit();
        
        // В случае неверного кода завершения бросаем ошибку
        if (p.ExitCode != 0)
        {
            throw new InvalidOperationException(
                string.IsNullOrWhiteSpace(stderr)
                    ? $"Playwright --list завершился с кодом {p.ExitCode}."
                    : stderr.Trim());
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var list = new List<DiscoveredPlaywrightTest>();
        
        // Разбираем построчно вывод стандартного потока
        foreach (var raw in stdout.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            var m = ListLine.Match(line);
            if (!m.Success)
            {
                continue;
            }

            var specFile = m.Groups[1].Value.Trim().Replace('\\', '/');
            var title = m.Groups[2].Value.Trim();
            if (string.IsNullOrEmpty(specFile) || string.IsNullOrEmpty(title))
            {
                continue;
            }

            // Корректируем относительный путь, добавляя префикс "tests/" при необходимости
            var rel = specFile.StartsWith("tests/", StringComparison.OrdinalIgnoreCase)
                ? specFile
                : "tests/" + specFile;

            // Предотвращаем дублирование сценариев в списке
            var key = rel + "\u001f" + title;
            if (!seen.Add(key))
            {
                continue;
            }

            list.Add(new DiscoveredPlaywrightTest(rel, title));
        }

        // Сортировка найденных тестов по пути к спецификации, а затем по названию
        list.Sort((a, b) =>
        {
            var c = string.Compare(a.SpecPath, b.SpecPath, StringComparison.OrdinalIgnoreCase);
            return c != 0 ? c : string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase);
        });

        return list;
    }
}
