using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace TestAutomationShell;

/// <summary>
/// Сервис для управления жизненным циклом отчётов тестирования (генерация, анализ ошибок, сохранение и загрузка).
/// </summary>
public static class TestReportManager
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    /// <summary>
    /// Парсит shell-report.json, генерирует рекомендации и сохраняет итоговый отчёт в папку test-results/reports/.
    /// </summary>
    /// <param name="testsRoot">Корневая папка автотестов.</param>
    /// <param name="batchId">Идентификатор пакета запуска.</param>
    /// <param name="targetType">Тип цели ("URL", "Код", "Приложение").</param>
    /// <param name="targetValue">Конкретное значение цели тестирования.</param>
    /// <returns>Созданный объект отчёта или null при ошибке.</returns>
    public static TestReport? SaveReport(string testsRoot, string batchId, string targetType, string targetValue)
    {
        try
        {
            var shellReportPath = Path.Combine(testsRoot, "test-results", "shell-report.json");
            if (!File.Exists(shellReportPath))
            {
                return null;
            }

            var jsonContent = File.ReadAllText(shellReportPath);
            using var doc = JsonDocument.Parse(jsonContent);
            var root = doc.RootElement;

            if (!root.TryGetProperty("suites", out var suites))
            {
                return null;
            }

            var specs = new List<JsonElement>();
            CollectSpecs(suites, specs);

            var testDetails = new List<TestDetail>();
            long totalDurationMs = 0;

            foreach (var spec in specs)
            {
                var specTitle = spec.TryGetProperty("title", out var titleEl) ? titleEl.GetString() ?? "" : "";
                var specFile = spec.TryGetProperty("file", out var fileEl) ? fileEl.GetString() ?? "" : "";

                if (!spec.TryGetProperty("tests", out var tests) || tests.GetArrayLength() == 0)
                {
                    continue;
                }

                foreach (var test in tests.EnumerateArray())
                {
                    if (!test.TryGetProperty("results", out var results) || results.GetArrayLength() == 0)
                    {
                        // Если тесты были пропущены или не запускались
                        var status = test.TryGetProperty("status", out var st) ? st.GetString() ?? "" : "";
                        var testName = specTitle;
                        testDetails.Add(new TestDetail
                        {
                            Name = testName,
                            SpecFile = specFile,
                            Status = status,
                            DurationMs = 0
                        });
                        continue;
                    }

                    foreach (var res in results.EnumerateArray())
                    {
                        var status = res.TryGetProperty("status", out var st) ? st.GetString() ?? "" : "";
                        var durationMs = res.TryGetProperty("duration", out var d) && d.TryGetInt64(out var ms) ? ms : 0L;
                        totalDurationMs += durationMs;

                        string? errorMsg = null;
                        string? errorStack = null;

                        if (res.TryGetProperty("error", out var err))
                        {
                            errorMsg = err.TryGetProperty("message", out var msgEl) ? msgEl.GetString() : null;
                            errorStack = err.TryGetProperty("stack", out var stEl) ? stEl.GetString() : null;
                        }

                        // Если в самом результате нет ошибки, проверим массив errors (иногда Playwright дублирует туда)
                        if (string.IsNullOrEmpty(errorMsg) && res.TryGetProperty("errors", out var errs) && errs.GetArrayLength() > 0)
                        {
                            var firstErr = errs[0];
                            errorMsg = firstErr.TryGetProperty("message", out var msgEl) ? msgEl.GetString() : null;
                            errorStack = firstErr.TryGetProperty("stack", out var stEl) ? stEl.GetString() : null;
                        }

                        // Сбор терминального вывода (stdout / stderr)
                        var terminalLines = new List<string>();
                        
                        if (res.TryGetProperty("stdout", out var stdoutArr) && stdoutArr.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var line in stdoutArr.EnumerateArray())
                            {
                                if (line.TryGetProperty("text", out var textEl))
                                    terminalLines.Add(textEl.GetString() ?? "");
                                else if (line.ValueKind == JsonValueKind.String)
                                    terminalLines.Add(line.GetString() ?? "");
                            }
                        }

                        if (res.TryGetProperty("stderr", out var stderrArr) && stderrArr.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var line in stderrArr.EnumerateArray())
                            {
                                if (line.TryGetProperty("text", out var textEl))
                                    terminalLines.Add("[stderr] " + textEl.GetString());
                                else if (line.ValueKind == JsonValueKind.String)
                                    terminalLines.Add("[stderr] " + line.GetString());
                            }
                        }

                        var terminalOutput = terminalLines.Count > 0 ? string.Join("", terminalLines) : null;

                        testDetails.Add(new TestDetail
                        {
                            Name = specTitle,
                            SpecFile = specFile,
                            Status = status,
                            DurationMs = durationMs,
                            ErrorMessage = errorMsg,
                            ErrorStack = errorStack,
                            TerminalOutput = terminalOutput
                        });
                    }
                }
            }

            var report = new TestReport
            {
                Id = batchId,
                TargetType = targetType,
                TargetValue = targetValue,
                TotalTests = testDetails.Count,
                DurationMs = totalDurationMs,
                Date = DateTime.Now,
                Tests = testDetails
            };

            // Генерация рекомендаций
            report.Recommendations = GenerateRecommendations(testDetails, targetType);

            // Сохранение на диск
            var reportsDir = Path.Combine(testsRoot, "reports");
            if (!Directory.Exists(reportsDir))
            {
                Directory.CreateDirectory(reportsDir);
            }

            var reportFilePath = Path.Combine(reportsDir, $"report_{batchId}.json");
            var serialized = JsonSerializer.Serialize(report, JsonOptions);
            File.WriteAllText(reportFilePath, serialized);

            return report;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Удаляет сохранённый отчёт по его идентификатору.
    /// </summary>
    /// <param name="testsRoot">Корневая папка автотестов.</param>
    /// <param name="batchId">Идентификатор пакета запуска (отчёта).</param>
    /// <returns>True, если отчёт успешно удален.</returns>
    public static bool DeleteReport(string testsRoot, string batchId)
    {
        try
        {
            var reportsDir = Path.Combine(testsRoot, "reports");
            var reportFilePath = Path.Combine(reportsDir, $"report_{batchId}.json");
            if (File.Exists(reportFilePath))
            {
                File.Delete(reportFilePath);
                return true;
            }
        }
        catch
        {
            // Игнорируем ошибки доступа
        }
        return false;
    }

    /// <summary>
    /// Загружает все сохранённые отчёты из директории test-results/reports/.
    /// </summary>
    /// <param name="testsRoot">Корневая папка автотестов.</param>
    /// <returns>Список загруженных отчётов, отсортированных по дате (сначала новые).</returns>
    public static List<TestReport> LoadAllReports(string testsRoot)
    {
        var list = new List<TestReport>();
        try
        {
            var reportsDir = Path.Combine(testsRoot, "reports");
            if (!Directory.Exists(reportsDir))
            {
                return list;
            }

            var files = Directory.GetFiles(reportsDir, "report_*.json");
            foreach (var file in files)
            {
                try
                {
                    var content = File.ReadAllText(file);
                    var report = JsonSerializer.Deserialize<TestReport>(content, JsonOptions);
                    if (report != null)
                    {
                        list.Add(report);
                    }
                }
                catch
                {
                    // Пропускаем битые файлы
                }
            }
        }
        catch
        {
            // Игнорируем ошибки доступа к файловой системе
        }

        // Сортировка по дате тестирования (новые сверху)
        return list.OrderByDescending(r => r.Date).ToList();
    }

    /// <summary>
    /// Рекурсивно собирает все элементы "specs" из сьютов.
    /// </summary>
    private static void CollectSpecs(JsonElement suites, List<JsonElement> specs)
    {
        if (suites.ValueKind != JsonValueKind.Array) return;

        foreach (var suite in suites.EnumerateArray())
        {
            if (suite.TryGetProperty("specs", out var s) && s.ValueKind == JsonValueKind.Array)
            {
                foreach (var spec in s.EnumerateArray())
                {
                    specs.Add(spec);
                }
            }

            if (suite.TryGetProperty("suites", out var nested))
            {
                CollectSpecs(nested, specs);
            }
        }
    }

    /// <summary>
    /// Анализирует тесты и генерирует список замечаний и рекомендаций (без ИИ).
    /// </summary>
    private static List<RecommendationItem> GenerateRecommendations(List<TestDetail> tests, string targetType)
    {
        var recommendations = new List<RecommendationItem>();
        var hasFailures = false;

        // Поиск медленных тестов (слабое место по производительности)
        foreach (var test in tests)
        {
            if (test.Status == "passed" && test.DurationMs > 8000)
            {
                recommendations.Add(new RecommendationItem
                {
                    Title = "Медленное выполнение теста (Слабое место)",
                    Description = $"Тест '{test.Name}' ({test.SpecFile}) выполнялся слишком долго: {test.DurationMs / 1000.0:F1} сек. Это может указывать на низкую скорость загрузки элементов страницы или тяжелые бэкенд-операции.",
                    Recommendation = "1. Оптимизируйте скорость загрузки страницы и API на стороне приложения.\n2. Проверьте селекторы в автотесте: неоптимальные селекторы (например, длинные XPath без ID) заставляют браузер пересчитывать всё дерево DOM.\n3. Избегайте фиксированных задержек (await page.waitForTimeout())."
                });
            }
        }

        // Анализ проваленных тестов
        foreach (var test in tests)
        {
            if (test.Status == "failed" || test.Status == "timedOut")
            {
                hasFailures = true;
                var errText = (test.ErrorMessage ?? string.Empty) + " " + (test.ErrorStack ?? string.Empty);

                // Ошибка 1: Таймауты
                if (errText.Contains("timeout", StringComparison.OrdinalIgnoreCase) || 
                    errText.Contains("exceeded", StringComparison.OrdinalIgnoreCase) ||
                    errText.Contains("waiting for", StringComparison.OrdinalIgnoreCase))
                {
                    recommendations.Add(new RecommendationItem
                    {
                        Title = $"Таймаут ожидания элемента в '{test.Name}'",
                        Description = $"Тест ожидал появления элемента на странице и завершился по таймауту. Файл: {test.SpecFile}.",
                        Recommendation = "1. Убедитесь, что страница успевает загрузить контент. Оптимизируйте скорость бэкенд-запросов приложения.\n2. В автотестах используйте явные ожидания: await locator.waitFor({ state: 'visible' }) перед взаимодействием.\n3. Если элемент загружается заведомо долго, увеличьте локальный таймаут (timeout) в коде теста для этого действия."
                    });
                }
                // Ошибка 2: Перекрытие элементов / некликабельность
                else if (errText.Contains("click", StringComparison.OrdinalIgnoreCase) || 
                         errText.Contains("obscured", StringComparison.OrdinalIgnoreCase) || 
                         errText.Contains("intercepted", StringComparison.OrdinalIgnoreCase) ||
                         errText.Contains("visible", StringComparison.OrdinalIgnoreCase) ||
                         errText.Contains("Target closed", StringComparison.OrdinalIgnoreCase))
                {
                    recommendations.Add(new RecommendationItem
                    {
                        Title = $"Элемент не кликабелен / скрыт в '{test.Name}'",
                        Description = $"Playwright не смог совершить клик, так как элемент был скрыт другим элементом, либо исчез из DOM. Файл: {test.SpecFile}.",
                        Recommendation = "1. Проверьте, не перекрывают ли кнопку всплывающие баннеры, лоадеры (spinners) или другие динамические UI-элементы.\n2. Добавьте в тест шаг ожидания скрытия лоадера перед кликом.\n3. Перед действием вызовите прокрутку: await locator.scrollIntoViewIfNeeded().\n4. Как временное решение можно использовать принудительный клик: await locator.click({ force: true })."
                    });
                }
                // Ошибка 3: Консольные ошибки
                else if (test.Name.Contains("console", StringComparison.OrdinalIgnoreCase) ||
                         errText.Contains("console", StringComparison.OrdinalIgnoreCase))
                {
                    recommendations.Add(new RecommendationItem
                    {
                        Title = "Критическая ошибка JS в консоли браузера",
                        Description = $"Во время теста '{test.Name}' зафиксированы необработанные ошибки (Uncaught Exception) или сетевые ошибки в консоли браузера.",
                        Recommendation = "1. Передайте стек-трейс ошибки фронтенд-разработчикам.\n2. Проверьте, нет ли обращений к свойствам неопределенных объектов (например, TypeError: Cannot read properties of undefined).\n3. Убедитесь, что все статические ресурсы (JS, CSS, изображения) и API-запросы возвращают код 200, а не 404 или 500."
                    });
                }
                // Ошибка 4: Проблемы адаптивности
                else if (test.Name.Contains("responsive", StringComparison.OrdinalIgnoreCase) ||
                         test.SpecFile.Contains("responsive", StringComparison.OrdinalIgnoreCase))
                {
                    recommendations.Add(new RecommendationItem
                    {
                        Title = "Нарушение адаптивной верстки (Responsive)",
                        Description = $"Тест '{test.Name}' упал при проверке отображения элементов на мобильном разрешении.",
                        Recommendation = "1. Проверьте CSS стили разметки. Убедитесь, что элементы не перекрывают друг друга при сужении экрана.\n2. Пропишите корректные правила в CSS Media Queries для адаптации сетки сайта под малые viewport'ы.\n3. Убедитесь, что бургер-меню корректно открывается и кликабельно на мобильных разрешениях."
                    });
                }
                // Ошибка 5: Несовпадение ожидаемого результата (Assert)
                else if (errText.Contains("expect", StringComparison.OrdinalIgnoreCase) || 
                         errText.Contains("received", StringComparison.OrdinalIgnoreCase) ||
                         errText.Contains("to be", StringComparison.OrdinalIgnoreCase))
                {
                    recommendations.Add(new RecommendationItem
                    {
                        Title = $"Несовпадение ожиданий (Assertion Failure) в '{test.Name}'",
                        Description = $"Фактическое состояние приложения не соответствует проверке в тесте. Файл: {test.SpecFile}.",
                        Recommendation = "1. Если приложение работает корректно, но изменились тексты/дизайн, обновите селекторы или ожидаемые значения (expect) в автотесте.\n2. Если поведение ошибочно, передайте баг-репорт разработчикам с описанием шагов воспроизведения."
                    });
                }
                // Другие сбои
                else
                {
                    recommendations.Add(new RecommendationItem
                    {
                        Title = $"Ошибка выполнения теста '{test.Name}'",
                        Description = $"Тест завершился с ошибкой: {test.ErrorMessage ?? "Неизвестная ошибка"}",
                        Recommendation = "1. Проверьте стабильность тестового окружения (сеть, база данных, доступность API).\n2. Убедитесь, что в тесте используются корректные тестовые данные (логины, пароли, ключи)."
                    });
                }
            }
        }

        // Общие рекомендации, если всё успешно пройдено
        if (!hasFailures)
        {
            recommendations.Add(new RecommendationItem
            {
                Title = "Все тесты успешно пройдены!",
                Description = "В ходе выполнения проверок явных ошибок в приложении не обнаружено. Все сценарии завершились со статусом 'Passed'.",
                Recommendation = "1. Рекомендуется расширить тестовое покрытие: добавить негативные тесты и тесты на граничные значения.\n2. Внедрите регулярный запуск тестов по расписанию в вашей системе сборки (CI/CD) для своевременного обнаружения регрессии."
            });
        }

        // Если это запуск кода, добавим специфичную рекомендацию по скриптам
        if (targetType == "Код")
        {
            recommendations.Add(new RecommendationItem
            {
                Title = "Совет по оптимизации скрипта запуска",
                Description = "Запуск тестов производился через произвольный код конфигурации.",
                Recommendation = "Убедитесь, что в коде инициализации используются только актуальные переменные окружения и не содержатся конфиденциальные данные (пароли, API-токены) в открытом виде."
            });
        }

        return recommendations;
    }
}
