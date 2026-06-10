using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace TestAutomationShell.Views;

/// <summary>
/// Логика взаимодействия для представления запуска автотестов RunTestsView.xaml.
/// Позволяет находить доступные сценарии Playwright, выбирать их и осуществлять запуск для тестирования URL, кода или локальных файлов.
/// </summary>
public partial class RunTestsView : UserControl
{
    /// <summary>
    /// Корневая директория папки автотестов (содержащая playwright.config.ts).
    /// </summary>
    private string? _testsRoot;

    /// <summary>
    /// Путь к исполняемому файлу/команде Playwright CLI.
    /// </summary>
    private string? _playwrightCli;

    /// <summary>
    /// Коллекция обнаруженных тестов Playwright, привязанная к списку в UI.
    /// </summary>
    public ObservableCollection<DiscoveredPlaywrightTest> DiscoveredTests { get; } = new();

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="RunTestsView"/>.
    /// </summary>
    public RunTestsView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>
    /// Обработчик события выгрузки представления из дерева элементов.
    /// </summary>
    private void OnUnloaded(object sender, RoutedEventArgs e) { }

    /// <summary>
    /// Обработчик события загрузки представления на экран.
    /// Находит путь к автотестам и запускает асинхронный поиск сценариев на диске.
    /// </summary>
    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        TryResolveTestsRoot();
        _ = RefreshTestsListAsync(showErrors: false);
    }

    /// <summary>
    /// Пытается найти рабочую директорию автотестов и сопутствующий CLI-интерфейс Playwright.
    /// </summary>
    private void TryResolveTestsRoot()
    {
        _testsRoot = TestProjectLocator.TryFindTestsDirectory();
        _playwrightCli = _testsRoot != null ? TestProjectLocator.GetPlaywrightCli(_testsRoot) : null;
        TestsRootHint.Text = _testsRoot != null
            ? $"Каталог: {_testsRoot}"
            : "Каталог Tests не найден (ожидается Tests/playwright.config.ts рядом с приложением).";
    }

    /// <summary>
    /// Обработчик кнопки ручного обновления списка доступных тестов на диске.
    /// </summary>
    private async void RefreshTests_OnClick(object sender, RoutedEventArgs e) => await RefreshTestsListAsync(showErrors: true);

    /// <summary>
    /// Асинхронно сканирует каталог автотестов на наличие тестов и обновляет коллекцию в UI.
    /// </summary>
    /// <param name="showErrors">Флаг, указывающий, нужно ли показывать сообщения об ошибках в MessageBox.</param>
    private async Task RefreshTestsListAsync(bool showErrors)
    {
        TryResolveTestsRoot();
        if (_testsRoot is null || _playwrightCli is null)
        {
            if (showErrors)
            {
                MessageBox.Show(
                    "Не найдена папка Tests с playwright.config.ts.",
                    "Тесты",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }

            DiscoveredTests.Clear();
            return;
        }

        RefreshTestsButton.IsEnabled = false;
        StatusText.Text = "Обновление списка тестов…";
        try
        {
            // Запускаем операцию сканирования в фоновом потоке
            await Task.Run(() =>
            {
                var list = PlaywrightTestDiscovery.ListTests(_testsRoot, _playwrightCli);
                // Передаем результаты в поток UI
                Dispatcher.Invoke(() =>
                {
                    DiscoveredTests.Clear();
                    foreach (var t in list)
                    {
                        DiscoveredTests.Add(t);
                    }
                });
            }).ConfigureAwait(true);

            StatusText.Text = $"Найдено сценариев: {DiscoveredTests.Count}.";
        }
        catch (Exception ex)
        {
            DiscoveredTests.Clear();
            StatusText.Text = "Не удалось получить список тестов.";
            if (showErrors)
            {
                MessageBox.Show(ex.Message, "Ошибка списка тестов", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        finally
        {
            RefreshTestsButton.IsEnabled = true;
        }
    }

    /// <summary>
    /// Обработчик клика по кнопке "Включить все". Выбирает все чекбоксы в списке тестов.
    /// </summary>
    private void SelectAll_OnClick(object sender, RoutedEventArgs e)
    {
        foreach (var t in DiscoveredTests)
        {
            t.IsIncluded = true;
        }
    }

    /// <summary>
    /// Обработчик клика по кнопке "Исключить все". Снимает выбор со всех чекбоксов в списке тестов.
    /// </summary>
    private void SelectNone_OnClick(object sender, RoutedEventArgs e)
    {
        foreach (var t in DiscoveredTests)
        {
            t.IsIncluded = false;
        }
    }

    /// <summary>
    /// Обработчик наведения мыши на элемент теста для показа описания.
    /// </summary>
    private void TestItem_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (sender is CheckBox cb && cb.DataContext is DiscoveredPlaywrightTest test)
        {
            TestDescriptionHint.Text = test.Description;
        }
    }

    /// <summary>
    /// Обработчик убирания мыши с элемента теста для скрытия описания.
    /// </summary>
    private void TestItem_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        TestDescriptionHint.Text = string.Empty;
    }

    /// <summary>
    /// Обработчик запуска тестов для конкретного URL-адреса веб-приложения.
    /// </summary>
    private async void RunUrl_OnClick(object sender, RoutedEventArgs e) =>
        await RunPlaywrightAsync(
            targetLabel: "URL",
            buildEnv: _ =>
            {
                var url = WebUrlTextBox.Text.Trim();
                if (string.IsNullOrWhiteSpace(url))
                {
                    throw new InvalidOperationException("Укажите URL веб-приложения.");
                }

                // Передаем URL в качестве переменной окружения BASE_URL
                return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["BASE_URL"] = url,
                };
            });

    /// <summary>
    /// Обработчик запуска тестов по коду инициализации/тестирования.
    /// Разбирает переменные из текстового поля и запускает прогон.
    /// </summary>
    private async void RunCode_OnClick(object sender, RoutedEventArgs e) =>
        await RunPlaywrightAsync(
            targetLabel: "Код",
            buildEnv: _ => PlaywrightTestRunner.ParseEnvironmentFromCode(InitCodeTextBox.Text));

    /// <summary>
    /// Обработчик запуска тестов для импортированного пути приложения.
    /// </summary>
    private async void RunDirectory_OnClick(object sender, RoutedEventArgs e) =>
        await RunPlaywrightAsync(
            targetLabel: "Приложение",
            buildEnv: _ =>
            {
                var path = AppDirectoryTextBox.Text.Trim();
                if (string.IsNullOrWhiteSpace(path) || path == "(не выбрано)")
                {
                    throw new InvalidOperationException("Укажите путь к файлу или каталогу приложения.");
                }

                // Передаем путь к приложению в качестве переменной окружения APP_TARGET
                return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["APP_TARGET"] = path,
                };
            });

    /// <summary>
    /// Обработчик кнопки выбора локального файла приложения с помощью диалогового окна.
    /// </summary>
    private void PickFile_OnClick(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Title = "Выберите файл приложения",
            Filter = "Исполняемые файлы (*.exe;*.app;*.sh;*.bat)|*.exe;*.app;*.sh;*.bat|Все файлы (*.*)|*.*",
            InitialDirectory = string.IsNullOrWhiteSpace(AppDirectoryTextBox.Text) || AppDirectoryTextBox.Text == "(не выбрано)"
                ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
                : Path.GetDirectoryName(AppDirectoryTextBox.Text) ?? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        };

        if (dlg.ShowDialog() == true)
        {
            AppDirectoryTextBox.Text = dlg.FileName;
            AppDirectoryTextBox.IsReadOnly = true;
        }
    }

    /// <summary>
    /// Обработчик кнопки выбора локального каталога приложения с помощью диалогового окна.
    /// </summary>
    private void PickDirectory_OnClick(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog
        {
            Title = "Выберите каталог приложения",
            InitialDirectory = string.IsNullOrWhiteSpace(AppDirectoryTextBox.Text) || AppDirectoryTextBox.Text == "(не выбрано)"
                ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
                : AppDirectoryTextBox.Text,
        };

        if (dlg.ShowDialog() == true)
        {
            AppDirectoryTextBox.Text = dlg.FolderName;
            AppDirectoryTextBox.IsReadOnly = true;
        }
    }

    /// <summary>
    /// Общий асинхронный метод для непосредственного запуска Playwright с переданными переменными окружения.
    /// </summary>
    /// <param name="targetLabel">Отображаемая метка источника запуска (URL, Код, Приложение).</param>
    /// <param name="buildEnv">Делегат конструирования словаря переменных окружения.</param>
    private async Task RunPlaywrightAsync(string targetLabel, Func<string, Dictionary<string, string>> buildEnv)
    {
        TryResolveTestsRoot();
        if (_testsRoot is null || _playwrightCli is null)
        {
            MessageBox.Show("Не найдена папка Tests.", "Запуск", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (DiscoveredTests.Count == 0)
        {
            MessageBox.Show("Список тестов пуст. Нажмите «Обновить список».", "Запуск", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        // Если ни один тест не выбран чекбоксом, выбираем все автоматически перед прогоном
        if (!DiscoveredTests.Any(t => t.IsIncluded))
        {
            foreach (var t in DiscoveredTests)
            {
                t.IsIncluded = true;
            }
        }

        Dictionary<string, string> env;
        try
        {
            env = buildEnv(_testsRoot);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Запуск", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        // Блокируем кнопки на время прогона тестов
        SetRunEnabled(false);
        StatusText.Text = $"Выполняется запуск ({targetLabel})…";
        try
        {
            // Определяем значение цели тестирования для сохранения в отчёте
            string targetValue = "";
            if (targetLabel == "URL")
            {
                targetValue = WebUrlTextBox.Text.Trim();
            }
            else if (targetLabel == "Код")
            {
                var firstLine = InitCodeTextBox.Text.ReplaceLineEndings("\n")
                    .Split('\n', StringSplitOptions.RemoveEmptyEntries)
                    .FirstOrDefault()?.Trim();
                targetValue = firstLine ?? "(пустой код)";
            }
            else
            {
                targetValue = AppDirectoryTextBox.Text.Trim();
            }

            // Запускаем через LiveTestRunManager, который переключит вкладку и отобразит ход выполнения в реальном времени
            await LiveTestRunManager.Instance.StartRunAsync(
                _testsRoot,
                _playwrightCli,
                DiscoveredTests,
                env,
                targetLabel,
                targetValue);

            StatusText.Text = $"Запуск завершён ({targetLabel}). Результаты добавлены во вкладку «Живой прогон» и «Мониторинг».";
        }
        catch (Exception ex)
        {
            StatusText.Text = "Ошибка запуска.";
            MessageBox.Show(ex.Message, "Ошибка запуска", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            // Разблокируем элементы управления
            SetRunEnabled(true);
        }
    }

    /// <summary>
    /// Блокирует или разблокирует интерактивные кнопки во время выполнения прогона.
    /// </summary>
    /// <param name="enabled">True для включения кнопок, false для отключения.</param>
    private void SetRunEnabled(bool enabled)
    {
        RunUrlButton.IsEnabled = enabled;
        RunCodeButton.IsEnabled = enabled;
        RunDirectoryButton.IsEnabled = enabled;
        RefreshTestsButton.IsEnabled = enabled;
        PickDirectoryButton.IsEnabled = enabled;
        PickFileButton.IsEnabled = enabled;
    }
}
