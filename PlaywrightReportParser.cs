using System.IO;
using System.Text.Json;

namespace TestAutomationShell;

/// <summary>
/// Статический класс для парсинга JSON-отчётов Playwright в структуры строк таблицы мониторинга.
/// </summary>
internal static class PlaywrightReportParser
{
    /// <summary>
    /// Парсит указанный JSON-файл отчета Playwright и преобразует его в коллекцию <see cref="MonitoringRow"/>.
    /// </summary>
    /// <param name="jsonPath">Путь к файлу JSON-отчёта.</param>
    /// <param name="runBatchId">Идентификатор пакета запуска.</param>
    /// <param name="targetLabel">Целевой объект (URL, Приложение, Код).</param>
    /// <returns>Список проанализированных строк для таблицы мониторинга.</returns>
    internal static IReadOnlyList<MonitoringRow> ParseToRows(string jsonPath, string runBatchId, string targetLabel)
    {
        // Проверяем существование файла отчета
        if (!File.Exists(jsonPath))
        {
            return Array.Empty<MonitoringRow>();
        }

        // Парсим JSON документ из файла
        using var doc = JsonDocument.Parse(File.ReadAllText(jsonPath));
        var root = doc.RootElement;
        
        // В JSON-отчете корневой элемент должен содержать свойство "suites"
        if (!root.TryGetProperty("suites", out var suites))
        {
            return Array.Empty<MonitoringRow>();
        }

        var specs = new List<JsonElement>();
        // Рекурсивно собираем все элементы "specs"
        CollectSpecs(suites, specs);

        var rows = new List<MonitoringRow>();
        foreach (var spec in specs)
        {
            if (!spec.TryGetProperty("title", out var titleEl))
            {
                continue;
            }

            var title = titleEl.GetString() ?? "";
            var file = spec.TryGetProperty("file", out var fileEl) ? fileEl.GetString() ?? "" : "";

            if (!spec.TryGetProperty("tests", out var tests) || tests.GetArrayLength() == 0)
            {
                continue;
            }

            var test0 = tests[0];
            if (!test0.TryGetProperty("results", out var results) || results.GetArrayLength() == 0)
            {
                continue;
            }

            var r0 = results[0];
            var status = r0.TryGetProperty("status", out var st) ? st.GetString() ?? "" : "";
            var durationMs = r0.TryGetProperty("duration", out var d) && d.TryGetInt64(out var ms) ? ms : 0L;

            // Добавляем преобразованный результат в выходной список
            rows.Add(MonitoringRow.FromPlaywrightResult(
                displayName: string.IsNullOrEmpty(file) ? title : $"{title} ({file})",
                runBatchId,
                status,
                durationMs,
                targetLabel));
        }

        return rows;
    }

    /// <summary>
    /// Рекурсивно обходит структуру тест-сьютов "suites" и собирает все тесты типа "specs".
    /// </summary>
    /// <param name="suites">Элемент JSON, представляющий коллекцию сьютов.</param>
    /// <param name="specs">Выходной список элементов specs.</param>
    private static void CollectSpecs(JsonElement suites, List<JsonElement> specs)
    {
        foreach (var suite in suites.EnumerateArray())
        {
            // Если в текущем сьюте есть спецификации (тесты), добавляем их в список
            if (suite.TryGetProperty("specs", out var s))
            {
                foreach (var spec in s.EnumerateArray())
                {
                    specs.Add(spec);
                }
            }

            // Если есть вложенные сьюты, рекурсивно обходим их
            if (suite.TryGetProperty("suites", out var nested))
            {
                CollectSpecs(nested, specs);
            }
        }
    }
}
