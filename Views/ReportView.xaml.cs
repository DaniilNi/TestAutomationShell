using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Core;

namespace TestAutomationShell.Views;

/// <summary>
/// Логика взаимодействия для представления отчёта ReportView.xaml.
/// Отображает списки отчётов по 3 категориям и красивый интерактивный отчёт во встроенном WebView2.
/// </summary>
public partial class ReportView : UserControl
{
    private TestReport? _activeReport;
    private bool _isUpdatingSelection;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="ReportView"/>.
    /// </summary>
    public ReportView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    /// <summary>
    /// Обработчик события загрузки элемента управления.
    /// Выполняет асинхронную инициализацию среды WebView2.
    /// </summary>
    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        try
        {
            var options = new CoreWebView2EnvironmentOptions("--allow-file-access-from-files");
            var env = await CoreWebView2Environment.CreateAsync(null, null, options);
            
            await ReportWebView.EnsureCoreWebView2Async(env);
            LoadReports();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось инициализировать браузер (WebView2 не установлен?): {ex.Message}");
        }
    }

    /// <summary>
    /// Загружает все отчёты с диска и распределяет их по трем таблицам в зависимости от типа цели.
    /// </summary>
    private void LoadReports()
    {
        var testsRoot = TestProjectLocator.TryFindTestsDirectory();
        if (testsRoot == null)
        {
            ViewerTitleText.Text = "Каталог автотестов Tests не найден";
            ViewerStatsText.Text = "Проверьте пути.";
            return;
        }

        var allReports = TestReportManager.LoadAllReports(testsRoot);

        // Распределяем отчёты по 3 спискам
        WebReportsGrid.ItemsSource = allReports.Where(r => r.TargetType == "URL").ToList();
        CodeReportsGrid.ItemsSource = allReports.Where(r => r.TargetType == "Код").ToList();
        AppReportsGrid.ItemsSource = allReports.Where(r => r.TargetType == "Приложение").ToList();

        // Сбрасываем выбранные элементы в таблицах во избежание конфликтов
        _isUpdatingSelection = true;
        try
        {
            WebReportsGrid.SelectedItem = null;
            CodeReportsGrid.SelectedItem = null;
            AppReportsGrid.SelectedItem = null;
        }
        finally
        {
            _isUpdatingSelection = false;
        }

        _activeReport = null;
        OpenBrowserButton.IsEnabled = false;
        SaveReportButton.IsEnabled = false;
        DeleteReportButton.IsEnabled = false;

        ShowPlaceholder();
    }

    /// <summary>
    /// Показывает начальную заглушку во встроенном WebView2, когда отчёт не выбран.
    /// </summary>
    private void ShowPlaceholder()
    {
        if (ReportWebView.CoreWebView2 == null) return;

        var html = @"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <style>
        body { font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif; background-color: #F9FAFB; padding: 40px; text-align: center; color: #6B7280; margin: 0; }
        .box { margin-top: 60px; }
        .icon { font-size: 48px; }
        h2 { color: #374151; margin-top: 16px; font-size: 18px; }
        p { font-size: 13px; max-width: 440px; margin: 8px auto; line-height: 1.4; }
    </style>
</head>
<body>
    <div class='box'>
        <div class='icon'>📋</div>
        <h2>Отчёт не выбран</h2>
        <p>Выберите любой проведённый тест из списков ниже, чтобы просмотреть сводные результаты, обнаруженные ошибки и рекомендации по улучшению тестируемого приложения.</p>
    </div>
</body>
</html>";

        ReportWebView.CoreWebView2.NavigateToString(html);
        ViewerTitleText.Text = "Выберите отчёт для просмотра деталей и рекомендаций";
        ViewerStatsText.Text = "Нет выбранных отчётов.";
    }

    /// <summary>
    /// Обрабатывает клик по кнопке "Обновить списки". Перечитывает отчёты с диска.
    /// </summary>
    private void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        LoadReports();
    }

    /// <summary>
    /// Обрабатывает изменение выделения в любой из трех таблиц отчётов.
    /// Снимает выделение в других списках и отображает выбранный отчёт.
    /// </summary>
    private void ReportsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isUpdatingSelection) return;
        
        _isUpdatingSelection = true;
        try
        {
            var activeGrid = (DataGrid)sender;
            var report = activeGrid.SelectedItem as TestReport;

            if (report != null)
            {
                // Снимаем выделение со всех остальных сеток
                if (activeGrid != WebReportsGrid) WebReportsGrid.SelectedItem = null;
                if (activeGrid != CodeReportsGrid) CodeReportsGrid.SelectedItem = null;
                if (activeGrid != AppReportsGrid) AppReportsGrid.SelectedItem = null;

                DisplayReport(report);
            }
            else
            {
                // Если сбросили выделение во всех таблицах
                if (WebReportsGrid.SelectedItem == null && 
                    CodeReportsGrid.SelectedItem == null && 
                    AppReportsGrid.SelectedItem == null)
                {
                    _activeReport = null;
                    OpenBrowserButton.IsEnabled = false;
                    SaveReportButton.IsEnabled = false;
                    DeleteReportButton.IsEnabled = false;
                    ShowPlaceholder();
                }
            }
        }
        finally
        {
            _isUpdatingSelection = false;
        }
    }

    /// <summary>
    /// Отображает выбранный отчёт в верхней панели и рендерит HTML в WebView2.
    /// </summary>
    private void DisplayReport(TestReport report)
    {
        _activeReport = report;
        OpenBrowserButton.IsEnabled = true;
        SaveReportButton.IsEnabled = true;
        DeleteReportButton.IsEnabled = true;

        ViewerTitleText.Text = $"{report.TargetType}: {report.TargetValue}";
        ViewerStatsText.Text = $"Всего тестов: {report.TotalTests} | Общая длительность: {report.DurationString} | Дата: {report.DateString}";

        if (ReportWebView.CoreWebView2 != null)
        {
            var html = GenerateReportHtml(report);
            ReportWebView.CoreWebView2.NavigateToString(html);
        }
    }

    /// <summary>
    /// Генерирует стильный адаптивный HTML отчёта для отображения во встроенном браузере.
    /// </summary>
    private string GenerateReportHtml(TestReport report)
    {
        var sb = new System.Text.StringBuilder();
        sb.Append(@"<!DOCTYPE html>
<html lang=""ru"">
<head>
    <meta charset=""UTF-8"">
    <style>
        body { font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif; background-color: #F3F4F6; color: #1F2937; margin: 0; padding: 20px; }
        .container { max-width: 960px; margin: 0 auto; }
        .header { background: linear-gradient(135deg, #2563EB 0%, #1D4ED8 100%); color: white; padding: 20px; border-radius: 12px; margin-bottom: 20px; box-shadow: 0 4px 6px -1px rgba(0,0,0,0.1); }
        .header h1 { margin: 0; font-size: 20px; font-weight: 700; }
        .header .target { font-size: 13px; opacity: 0.95; margin-top: 8px; word-break: break-all; font-family: Consolas, monospace; background: rgba(0,0,0,0.2); padding: 4px 8px; border-radius: 4px; display: inline-block; }
        .stats-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(150px, 1fr)); gap: 12px; margin-top: 16px; }
        .stat-card { background: rgba(255, 255, 255, 0.12); padding: 10px; border-radius: 8px; text-align: center; }
        .stat-val { font-size: 18px; font-weight: 700; }
        .stat-lbl { font-size: 11px; opacity: 0.85; margin-top: 2px; }
        .section-title { font-size: 15px; font-weight: 600; margin: 24px 0 12px 0; color: #374151; display: flex; align-items: center; gap: 6px; border-bottom: 1px solid #E5E7EB; padding-bottom: 6px; }
        .rec-card { background: white; border-radius: 10px; padding: 16px; margin-bottom: 12px; box-shadow: 0 1px 3px rgba(0,0,0,0.05); border-left: 5px solid #EF4444; }
        .rec-card.warning { border-left-color: #F59E0B; }
        .rec-card.info { border-left-color: #10B981; }
        .rec-title { font-size: 14px; font-weight: 600; color: #111827; }
        .rec-desc { font-size: 13px; color: #4B5563; margin-top: 6px; line-height: 1.4; }
        .rec-box { background-color: #F9FAFB; border: 1px dashed #E5E7EB; border-radius: 6px; padding: 10px; margin-top: 10px; font-size: 12px; color: #374151; }
        .rec-box strong { color: #111827; display: block; margin-bottom: 4px; }
        .rec-box ul { margin: 0; padding-left: 16px; }
        .rec-box li { margin-bottom: 3px; }
        .test-table { width: 100%; border-collapse: collapse; background: white; border-radius: 10px; overflow: hidden; box-shadow: 0 1px 3px rgba(0,0,0,0.05); }
        .test-table th, .test-table td { padding: 10px 14px; text-align: left; font-size: 13px; }
        .test-table th { background-color: #F9FAFB; font-weight: 600; color: #4B5563; border-bottom: 1px solid #E5E7EB; }
        .test-table tr { border-bottom: 1px solid #F3F4F6; }
        .test-table tr:last-child { border-bottom: none; }
        .badge { display: inline-block; padding: 2px 6px; border-radius: 9999px; font-size: 10px; font-weight: 600; text-transform: uppercase; }
        .badge.passed { background-color: #D1FAE5; color: #065F46; }
        .badge.failed, .badge.timedOut { background-color: #FEE2E2; color: #991B1B; }
        .badge.skipped { background-color: #F3F4F6; color: #374151; }
        .error-pre { background: #FFF5F5; color: #C53030; padding: 10px; border-radius: 6px; font-family: Consolas, monospace; font-size: 11px; overflow-x: auto; margin-top: 6px; border: 1px solid #FEB2B2; white-space: pre-wrap; word-break: break-all; }
        details.terminal-logs { margin-top: 8px; background: #1F2937; color: #E5E7EB; padding: 10px; border-radius: 6px; font-family: Consolas, monospace; font-size: 11px; }
        details.terminal-logs summary { cursor: pointer; font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif; font-size: 12px; color: #9CA3AF; font-weight: 500; outline: none; user-select: none; }
        details.terminal-logs summary:hover { color: #F3F4F6; }
        details.terminal-logs .log-content { white-space: pre-wrap; word-break: break-all; border-top: 1px solid #374151; padding-top: 8px; margin-top: 6px; }
    </style>
</head>
<body>
    <div class=""container"">");

        // Хэдер и показатели
        int passedCount = report.Tests.Count(t => t.Status == "passed");
        int failedCount = report.Tests.Count(t => t.Status == "failed" || t.Status == "timedOut");

        sb.Append($@"
        <div class=""header"">
            <h1>Отчёт о тестировании ({report.TargetType})</h1>
            <div class=""target"">{System.Net.WebUtility.HtmlEncode(report.TargetValue)}</div>
            <div class=""stats-grid"">
                <div class=""stat-card"">
                    <div class=""stat-val"">{report.TotalTests}</div>
                    <div class=""stat-lbl"">Всего тестов</div>
                </div>
                <div class=""stat-card"">
                    <div class=""stat-val"" style=""color:#A7F3D0"">{passedCount}</div>
                    <div class=""stat-lbl"">Успешно</div>
                </div>
                <div class=""stat-card"">
                    <div class=""stat-val"" style=""color:#FCA5A5"">{failedCount}</div>
                    <div class=""stat-lbl"">Ошибки</div>
                </div>
                <div class=""stat-card"">
                    <div class=""stat-val"">{report.DurationString}</div>
                    <div class=""stat-lbl"">Длительность</div>
                </div>
                <div class=""stat-card"">
                    <div class=""stat-val"">{report.DateString}</div>
                    <div class=""stat-lbl"">Дата запуска</div>
                </div>
            </div>
        </div>");

        // Секция 1: Ошибки, слабые места и рекомендации
        sb.Append(@"
        <div class=""section-title"">⚠️ Обнаруженные ошибки, слабые места и рекомендации</div>");

        if (report.Recommendations == null || report.Recommendations.Count == 0)
        {
            sb.Append(@"
            <div class=""rec-card info"">
                <div class=""rec-title"">Замечаний и слабых мест не найдено</div>
                <div class=""rec-desc"">Все тесты были пройдены успешно. Приложение показало отличную стабильность во время прогона.</div>
            </div>");
        }
        else
        {
            foreach (var rec in report.Recommendations)
            {
                var isWarning = rec.Title.Contains("Слабое место") || rec.Title.Contains("Совет") || rec.Title.Contains("успешно");
                var cardClass = isWarning ? "warning" : "error";
                if (rec.Title.Contains("успешно")) cardClass = "info";

                sb.Append($@"
            <div class=""rec-card {cardClass}"">
                <div class=""rec-title"">{System.Net.WebUtility.HtmlEncode(rec.Title)}</div>
                <div class=""rec-desc"">{System.Net.WebUtility.HtmlEncode(rec.Description)}</div>
                <div class=""rec-box"">
                    <strong>Рекомендации по улучшению и исправлению:</strong>
                    <ul>");

                foreach (var line in rec.Recommendation.Split('\n'))
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    // Убираем маркеры списков "1. ", "2. " при рендере в HTML li
                    var cleanLine = System.Text.RegularExpressions.Regex.Replace(line, @"^\d+\.\s*", "");
                    sb.Append($"<li>{System.Net.WebUtility.HtmlEncode(cleanLine)}</li>");
                }

                sb.Append(@"
                    </ul>
                </div>
            </div>");
            }
        }

        // Секция 2: Детализация тестов
        sb.Append(@"
        <div class=""section-title"">📋 Результаты по тест-кейсам</div>
        <table class=""test-table"">
            <thead>
                <tr>
                    <th>Название тест-кейса</th>
                    <th>Файл спецификации</th>
                    <th style=""text-align:center"">Статус</th>
                    <th style=""text-align:center"">Время</th>
                </tr>
            </thead>
            <tbody>");

        foreach (var test in report.Tests)
        {
            var badgeClass = test.Status;
            var statusLabel = test.Status switch
            {
                "passed" => "Passed",
                "failed" => "Failed",
                "timedOut" => "Timeout",
                "skipped" => "Skipped",
                _ => test.Status
            };

            var testDurationSec = test.DurationMs / 1000.0;
            var durationText = testDurationSec > 0 ? $"{testDurationSec:F1} с" : "—";

            sb.Append($@"
                <tr>
                    <td style=""font-weight:500;"">
                        {System.Net.WebUtility.HtmlEncode(test.Name)}");

            if (!string.IsNullOrEmpty(test.ErrorMessage))
            {
                sb.Append($@"
                        <div class=""error-pre"">{System.Net.WebUtility.HtmlEncode(test.ErrorMessage)}</div>");
            }

            if (!string.IsNullOrEmpty(test.TerminalOutput))
            {
                sb.Append($@"
                        <details class=""terminal-logs"">
                            <summary>Терминал: сообщения и логи</summary>
                            <div class=""log-content"">{System.Net.WebUtility.HtmlEncode(test.TerminalOutput)}</div>
                        </details>");
            }

            sb.Append($@"
                    </td>
                    <td style=""color:#4B5563; font-family:monospace;"">{System.Net.WebUtility.HtmlEncode(test.SpecFile)}</td>
                    <td style=""text-align:center""><span class=""badge {badgeClass}"">{statusLabel}</span></td>
                    <td style=""text-align:center; color:#6B7280;"">{durationText}</td>
                </tr>");
        }

        sb.Append(@"
            </tbody>
        </table>");

        sb.Append(@"
    </div>
</body>
</html>");

        return sb.ToString();
    }

    /// <summary>
    /// Создает файл отчета в формате HTML на диске во временной папке и запускает его в системном браузере.
    /// </summary>
    private void OpenBrowserButton_Click(object sender, RoutedEventArgs e)
    {
        if (_activeReport == null) return;

        try
        {
            var testsRoot = TestProjectLocator.TryFindTestsDirectory();
            if (testsRoot == null) return;

            var reportsDir = Path.Combine(testsRoot, "reports");
            if (!Directory.Exists(reportsDir))
            {
                Directory.CreateDirectory(reportsDir);
            }

            // Создаем файл веб-версии отчёта
            var htmlPath = Path.Combine(reportsDir, $"web_report_{_activeReport.Id}.html");
            var htmlContent = GenerateReportHtml(_activeReport);
            File.WriteAllText(htmlPath, htmlContent);

            // Открываем сгенерированный HTML во внешнем браузере по умолчанию
            Process.Start(new ProcessStartInfo
            {
                FileName = htmlPath,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось открыть отчёт в браузере: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// Обрабатывает клик по кнопке "Сохранить отчёт".
    /// Позволяет пользователю выбрать место на диске для сохранения HTML-отчёта.
    /// </summary>
    private void SaveReportButton_Click(object sender, RoutedEventArgs e)
    {
        if (_activeReport == null) return;

        try
        {
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                FileName = $"report_{_activeReport.Id}.html",
                DefaultExt = ".html",
                Filter = "HTML документы (.html)|*.html",
                Title = "Сохранить отчёт Playwright"
            };

            if (dialog.ShowDialog() == true)
            {
                var htmlContent = GenerateReportHtml(_activeReport);
                File.WriteAllText(dialog.FileName, htmlContent);
                MessageBox.Show($"Отчёт успешно сохранен:\n{dialog.FileName}", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось сохранить отчёт: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// Обрабатывает клик по кнопке "Удалить".
    /// Спрашивает подтверждение и удаляет выбранный отчёт с диска.
    /// </summary>
    private void DeleteReportButton_Click(object sender, RoutedEventArgs e)
    {
        if (_activeReport == null) return;
        
        var result = MessageBox.Show($"Вы действительно хотите удалить отчёт ({_activeReport.TargetType}: {_activeReport.TargetValue}) от {_activeReport.DateString}?", 
                                     "Удаление отчёта", 
                                     MessageBoxButton.YesNo, 
                                     MessageBoxImage.Warning);
                                     
        if (result == MessageBoxResult.Yes)
        {
            var testsRoot = TestProjectLocator.TryFindTestsDirectory();
            if (testsRoot != null)
            {
                TestReportManager.DeleteReport(testsRoot, _activeReport.Id);
                LoadReports(); // Обновляем списки
            }
        }
    }
}
