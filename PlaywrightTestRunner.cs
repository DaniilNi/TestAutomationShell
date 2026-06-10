using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace TestAutomationShell;

/// <summary>
/// Статический класс для подготовки окружения и запуска выбранных тестов Playwright в дочернем процессе.
/// </summary>
internal static class PlaywrightTestRunner
{
    // Регулярное выражение для парсинга переменных окружения из текста
    // Поддерживает формат `KEY=VALUE` или `export KEY=VALUE`
    private static readonly Regex EnvLine = new(
        @"^\s*(?:export\s+)?(?<key>[A-Za-z_][A-Za-z0-9_]*)\s*=\s*(?<val>.+?)\s*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>
    /// Парсит переданный текст кода конфигурации построчно, извлекая переменные окружения.
    /// </summary>
    /// <param name="text">Текст кода.</param>
    /// <returns>Словарь найденных переменных окружения (ключ/значение).</returns>
    internal static Dictionary<string, string> ParseEnvironmentFromCode(string? text)
    {
        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(text))
        {
            return dict;
        }

        // Разбиваем текст по строкам и отсекаем пустые строки или комментарии
        foreach (var raw in text.ReplaceLineEndings("\n").Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#') || line.StartsWith("//"))
            {
                continue;
            }

            var m = EnvLine.Match(line);
            if (!m.Success)
            {
                continue;
            }

            dict[m.Groups["key"].Value] = m.Groups["val"].Value.Trim().Trim('"');
        }

        return dict;
    }

    /// <summary>
    /// Запускает дочерний процесс Playwright для выполнения выбранных тестов,
    /// передавая сгенерированные аргументы фильтрации `-g` (grep) и дополнительные переменные окружения.
    /// </summary>
    /// <param name="testsRoot">Корневой путь автотестов.</param>
    /// <param name="playwrightCli">Команда/путь запуска Playwright CLI.</param>
    /// <param name="catalog">Общий список доступных тестов.</param>
    /// <param name="extraEnv">Дополнительные переменные окружения, внедряемые в процесс.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Код выхода процесса (0 при успехе, иначе код ошибки).</returns>
    internal static async Task<int> RunSelectedAsync(
        string testsRoot,
        string playwrightCli,
        IReadOnlyList<DiscoveredPlaywrightTest> catalog,
        IReadOnlyDictionary<string, string>? extraEnv,
        CancellationToken cancellationToken)
    {
        // Отбираем только отмеченные пользователем тесты
        var selected = catalog.Where(t => t.IsIncluded).ToList();
        if (selected.Count == 0)
        {
            return -1;
        }

        // Составляем списки уникальных путей спецификаций и маскируем специальные регулярные символы в названиях
        var paths = selected.Select(s => s.SpecPath).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var escapedTitles = selected.Select(s => Regex.Replace(s.Title, @"([.*+?^${}()|[\]\\])", @"\$1")).Distinct().ToList();
        var grep = "(?:" + string.Join("|", escapedTitles) + ")";

        // Генерируем аргументы запуска: пути файлов и фильтрация по именам тестов
        var grepArg = string.IsNullOrEmpty(grep) ? "" : $"-g \"{grep}\"";
        var pathsArg = string.Join(" ", paths.Select(p => $"\"{p}\""));
        
        var psi = new ProcessStartInfo
        {
            FileName = playwrightCli,
            Arguments = $"test {pathsArg} --project=chromium {grepArg}",
            WorkingDirectory = testsRoot,
            UseShellExecute = false,
            RedirectStandardOutput = false,
            RedirectStandardError = false,
            CreateNoWindow = true,
        };

        // Внедряем дополнительные переменные окружения в запускаемый процесс
        if (extraEnv != null)
        {
            foreach (var kv in extraEnv)
            {
                psi.Environment[kv.Key] = kv.Value;
            }
        }

        // Запуск дочернего процесса тестирования
        using var proc = new Process { StartInfo = psi, EnableRaisingEvents = true };
        if (!proc.Start())
        {
            throw new InvalidOperationException("Не удалось запустить процесс тестирования.");
        }

        // Асинхронно ожидаем завершения работы процесса
        await proc.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        return proc.ExitCode;
    }
}
