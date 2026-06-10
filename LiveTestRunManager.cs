using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace TestAutomationShell;

/// <summary>
/// Менеджер активного (живого) прогона тестов Playwright.
/// Собирает события от кастомного репортера, обновляет статус прогона в реальном времени,
/// формирует рекомендации и лог консоли.
/// </summary>
public sealed class LiveTestRunManager : INotifyPropertyChanged
{
    private static readonly Lazy<LiveTestRunManager> Lazy = new(() => new LiveTestRunManager());
    public static LiveTestRunManager Instance => Lazy.Value;

    private bool _isRunning;
    private int _totalTests;
    private int _completedTests;
    private int _passedTests;
    private int _failedTests;
    private int _skippedTests;
    private double _progress;
    private string _statusText = "Готов к запуску";
    private string _rawConsoleLog = "";
    private Process? _activeProcess;
    private CancellationTokenSource? _cts;
    private string? _currentBatchId;
    private string? _currentType;
    private string? _currentValue;
    private volatile bool _playwrightFinished;

    public event PropertyChangedEventHandler? PropertyChanged;
    public event Action? LiveRunStarted;
    public event Action? LiveRunCompleted;
    public event Action<LiveTestItem>? LiveTestCompleted;

    public ObservableCollection<LiveTestItem> TestItems { get; } = new();

    private LiveTestRunManager() { }

    public bool IsRunning
    {
        get => _isRunning;
        private set { _isRunning = value; OnPropertyChanged(); }
    }

    public int TotalTests
    {
        get => _totalTests;
        private set { _totalTests = value; OnPropertyChanged(); }
    }

    public int CompletedTests
    {
        get => _completedTests;
        private set { _completedTests = value; OnPropertyChanged(); }
    }

    public int PassedTests
    {
        get => _passedTests;
        private set { _passedTests = value; OnPropertyChanged(); }
    }

    public int FailedTests
    {
        get => _failedTests;
        private set { _failedTests = value; OnPropertyChanged(); }
    }

    public int SkippedTests
    {
        get => _skippedTests;
        private set { _skippedTests = value; OnPropertyChanged(); }
    }

    public double Progress
    {
        get => _progress;
        private set { _progress = value; OnPropertyChanged(); }
    }

    public string StatusText
    {
        get => _statusText;
        private set { _statusText = value; OnPropertyChanged(); }
    }

    public string RawConsoleLog
    {
        get => _rawConsoleLog;
        private set { _rawConsoleLog = value; OnPropertyChanged(); }
    }

    /// <summary>
    /// Запуск выбранных тестов.
    /// </summary>
    public async Task StartRunAsync(
        string testsRoot,
        string playwrightCli,
        IReadOnlyList<DiscoveredPlaywrightTest> catalog,
        IReadOnlyDictionary<string, string>? extraEnv,
        string targetLabel,
        string targetValue)
    {
        if (IsRunning) return;

        var selected = catalog.Where(t => t.IsIncluded).ToList();
        if (selected.Count == 0)
        {
            MessageBox.Show("Нет выбранных тестов для запуска.", "Живой прогон", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        IsRunning = true;
        TotalTests = selected.Count;
        CompletedTests = 0;
        PassedTests = 0;
        FailedTests = 0;
        SkippedTests = 0;
        Progress = 0;
        StatusText = "Подготовка к запуску...";
        RawConsoleLog = "";
        _currentBatchId = $"run_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}";
        _currentType = targetLabel;
        _currentValue = targetValue;
        _playwrightFinished = false;

        InvokeUi(() =>
        {
            TestItems.Clear();
            foreach (var test in selected)
            {
                TestItems.Add(new LiveTestItem
                {
                    Name = test.Title,
                    SpecFile = test.SpecPath,
                    Status = LiveTestStatus.Pending
                });
            }
        });

        _cts = new CancellationTokenSource();
        LiveRunStarted?.Invoke();

        try
        {
            // Переключаем интерфейс на вкладку живого прогона
            InvokeUi(() =>
            {
                if (Application.Current.MainWindow is MainWindow mw)
                {
                    mw.SelectSubpage("run-live");
                }
            });

            await Task.Run(() => RunProcess(testsRoot, playwrightCli, selected, extraEnv, _cts.Token)).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            AppendLogLine($"[ОШИБКА] {ex.Message}");
            StatusText = "Ошибка при запуске.";
        }
        finally
        {
            IsRunning = false;
            if (_cts?.IsCancellationRequested == true)
            {
                StatusText = "Запуск отменён пользователем.";
            }
            else
            {
                StatusText = $"Прогон завершён. Успешно: {PassedTests}, Ошибок: {FailedTests}.";
            }

            // Пытаемся сформировать отчет на диске
            if (_currentBatchId != null && _currentType != null && _currentValue != null)
            {
                try
                {
                    // Сохраняем отчет через менеджер отчетов
                    TestReportManager.SaveReport(testsRoot, _currentBatchId, _currentType, _currentValue);

                    // Добавляем результаты в историю мониторинга
                    PlaywrightRunHistory.Instance.AppendFromReport(testsRoot, _currentBatchId, _currentType);
                }
                catch (Exception ex)
                {
                    AppendLogLine($"[ОШИБКА генерации отчёта] {ex.Message}");
                }
            }

            LiveRunCompleted?.Invoke();
        }
    }

    /// <summary>
    /// Прерывание текущего запуска.
    /// </summary>
    public void CancelRun()
    {
        if (!IsRunning) return;

        _cts?.Cancel();
        try
        {
            if (_activeProcess != null && !_activeProcess.HasExited)
            {
                _activeProcess.Kill(entireProcessTree: true);
                AppendLogLine("\n--- Процесс тестирования принудительно остановлен пользователем ---");
            }
        }
        catch (Exception ex)
        {
            AppendLogLine($"[ОШИБКА при остановке] {ex.Message}");
        }
    }

    private void RunProcess(
        string testsRoot,
        string playwrightCli,
        List<DiscoveredPlaywrightTest> selected,
        IReadOnlyDictionary<string, string>? extraEnv,
        CancellationToken ct)
    {
        if (ct.IsCancellationRequested) return;

        var paths = selected.Select(s => s.SpecPath).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var escapedTitles = selected.Select(s => Regex.Replace(s.Title, @"([.*+?^${}()|[\]\\])", @"\$1")).Distinct().ToList();
        var grep = "(?:" + string.Join("|", escapedTitles) + ")";

        var grepArg = string.IsNullOrEmpty(grep) ? "" : $"-g \"{grep}\"";
        var pathsArg = string.Join(" ", paths.Select(p => $"\"{p}\""));

        var psi = new ProcessStartInfo
        {
            FileName = playwrightCli,
            // Передаем html, json и наш кастомный репортер live-reporter.js
            Arguments = $"test {pathsArg} --project=chromium {grepArg} --reporter=html,json,./live-reporter.js",
            WorkingDirectory = testsRoot,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        // Задаем переменную окружения для пути к JSON отчету, чтобы он создавался
        psi.Environment["PLAYWRIGHT_JSON_OUTPUT_NAME"] = Path.Combine(testsRoot, "test-results", "shell-report.json");
        // Отключаем автоматическое открытие HTML отчета при падении тестов, иначе процесс зависает, ожидая Ctrl+C
        psi.Environment["PLAYWRIGHT_HTML_OPEN"] = "never";

        if (extraEnv != null)
        {
            foreach (var kv in extraEnv)
            {
                psi.Environment[kv.Key] = kv.Value;
            }
        }

        _activeProcess = new Process { StartInfo = psi };
        _activeProcess.OutputDataReceived += (s, e) => { if (e.Data != null) ParseOutputLine(e.Data); };
        _activeProcess.ErrorDataReceived += (s, e) => { if (e.Data != null) AppendLogLine($"[STDERR] {e.Data}"); };

        AppendLogLine($"> Запуск Playwright CLI: {playwrightCli} {psi.Arguments}\n");
        StatusText = "Запуск процесса Playwright...";

        if (!_activeProcess.Start())
        {
            throw new InvalidOperationException("Не удалось запустить процесс Playwright.");
        }

        _activeProcess.BeginOutputReadLine();
        _activeProcess.BeginErrorReadLine();

        // Ожидаем завершения
        while (!_activeProcess.HasExited)
        {
            if (ct.IsCancellationRequested || _playwrightFinished)
            {
                try
                {
                    _activeProcess.Kill(entireProcessTree: true);
                }
                catch { }
                break;
            }
            Thread.Sleep(100);
        }

        _activeProcess.WaitForExit();
    }

    private void ParseOutputLine(string rawLine)
    {
        if (rawLine.StartsWith("[LIVE-EVENT]"))
        {
            var json = rawLine.Substring("[LIVE-EVENT]".Length).Trim();
            try
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                var ev = root.GetProperty("event").GetString();
                string title = root.TryGetProperty("title", out var tProp) ? tProp.GetString() ?? "" : "";
                string file = root.TryGetProperty("file", out var fProp) ? fProp.GetString() ?? "" : "";

                if (ev == "testBegin")
                {
                    InvokeUi(() =>
                    {
                        var item = FindTestItem(title, file);
                        if (item != null)
                        {
                            item.Status = LiveTestStatus.Running;
                            StatusText = $"Выполняется: {title}";
                        }
                    });
                }
                else if (ev == "testEnd")
                {
                    var statusStr = root.GetProperty("status").GetString() ?? "";
                    var duration = root.GetProperty("duration").GetInt64();
                    
                    string? errMsg = null;
                    string? errStack = null;
                    if (root.TryGetProperty("error", out var err) && err.ValueKind != JsonValueKind.Null)
                    {
                        if (err.TryGetProperty("message", out var msgEl))
                        {
                            errMsg = msgEl.GetString();
                        }
                        if (err.TryGetProperty("stack", out var stEl))
                        {
                            errStack = stEl.GetString();
                        }
                    }

                    InvokeUi(() =>
                    {
                        var item = FindTestItem(title, file);
                        if (item != null)
                        {
                            item.DurationMs = duration;
                            item.ErrorMessage = errMsg;
                            item.ErrorStack = errStack;

                            item.Status = statusStr switch
                            {
                                "passed" => LiveTestStatus.Passed,
                                "failed" or "interrupted" => LiveTestStatus.Failed,
                                "timedOut" => LiveTestStatus.Failed, // или отдельный статус таймаута
                                "skipped" => LiveTestStatus.Skipped,
                                _ => LiveTestStatus.Pending
                            };

                            item.InvalidateRecommendations();

                            // Обновляем счетчики
                            CompletedTests++;
                            if (item.Status == LiveTestStatus.Passed) PassedTests++;
                            else if (item.Status == LiveTestStatus.Failed) FailedTests++;
                            else if (item.Status == LiveTestStatus.Skipped) SkippedTests++;

                            Progress = TotalTests > 0 ? (double)CompletedTests / TotalTests * 100 : 0;
                            StatusText = $"Завершён тест ({item.StatusLabel}): {title}";

                            LiveTestCompleted?.Invoke(item);
                        }
                    });
                }
                else if (ev == "runEnd")
                {
                    _playwrightFinished = true;
                }
            }
            catch (Exception ex)
            {
                AppendLogLine($"[ОШИБКА парсинга живого события] {ex.Message} (строка: {rawLine})");
            }
        }
        else
        {
            // Обычный вывод тестов
            AppendLogLine(rawLine);
        }
    }

    private LiveTestItem? FindTestItem(string title, string file)
    {
        // Упрощенный поиск по совпадению названия и имени файла
        return TestItems.FirstOrDefault(i => 
            string.Equals(i.Name, title, StringComparison.OrdinalIgnoreCase) && 
            (string.IsNullOrEmpty(file) || i.SpecFile.Contains(file) || file.Contains(i.SpecFile)));
    }

    private void AppendLogLine(string line)
    {
        InvokeUi(() =>
        {
            RawConsoleLog += line + "\n";
        });
    }

    private void InvokeUi(Action action)
    {
        var dispatcher = Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;
        if (dispatcher.CheckAccess())
        {
            action();
        }
        else
        {
            dispatcher.Invoke(action);
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
