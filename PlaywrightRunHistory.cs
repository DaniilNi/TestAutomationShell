using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace TestAutomationShell;

/// <summary>
/// Синглтон-хранилище выполненных прогонов Playwright для таблицы мониторинга.
/// </summary>
internal sealed class PlaywrightRunHistory
{
    // Отложенная (ленивая) инициализация синглтона
    private static readonly Lazy<PlaywrightRunHistory> Lazy = new(() => new PlaywrightRunHistory());

    /// <summary>
    /// Возвращает единственный экземпляр класса <see cref="PlaywrightRunHistory"/>.
    /// </summary>
    internal static PlaywrightRunHistory Instance => Lazy.Value;

    /// <summary>
    /// Наблюдаемая коллекция строк для таблицы мониторинга UI.
    /// </summary>
    internal ObservableCollection<MonitoringRow> Rows { get; } = new();

    /// <summary>
    /// Парсит сгенерированный JSON-отчёт Playwright и вставляет строки результатов в начало коллекции мониторинга.
    /// </summary>
    /// <param name="testsRoot">Корневой путь к автотестам.</param>
    /// <param name="runBatchId">Идентификатор пакета запуска.</param>
    /// <param name="targetLabel">Целевой объект (URL, Приложение, Код).</param>
    internal void AppendFromReport(string testsRoot, string runBatchId, string targetLabel)
    {
        // Считываем JSON-отчет, экспортированный кастомным репортером
        var reportPath = global::System.IO.Path.Combine(testsRoot, "test-results", "shell-report.json");
        
        InvokeUi(() =>
        {
            var parsed = PlaywrightReportParser.ParseToRows(reportPath, runBatchId, targetLabel);
            
            // Если отчет пуст, выводим соответствующее сообщение об ошибке
            if (parsed.Count == 0)
            {
                Rows.Insert(0, MonitoringRow.FromMessage(
                    $"Нет данных отчёта ({targetLabel}). Ожидался файл: {reportPath}",
                    runBatchId));
                return;
            }

            // Вставляем все распарсенные строки в начало таблицы мониторинга (более новые прогоны сверху)
            for (var i = parsed.Count - 1; i >= 0; i--)
            {
                Rows.Insert(0, parsed[i]);
            }
        });
    }

    /// <summary>
    /// Добавляет произвольное текстовое сообщение в мониторинг (например, ошибки запуска процесса).
    /// </summary>
    /// <param name="message">Содержимое текстового сообщения.</param>
    /// <param name="runBatchId">Идентификатор пакета запуска.</param>
    internal void AppendMessage(string message, string runBatchId) =>
        InvokeUi(() => Rows.Insert(0, MonitoringRow.FromMessage(message, runBatchId)));

    /// <summary>
    /// Выполняет действие в потоке интерфейса (UI Thread).
    /// </summary>
    /// <param name="action">Выполняемое действие.</param>
    private static void InvokeUi(Action action)
    {
        var dispatcher = Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;
        dispatcher.Invoke(action);
    }
}
