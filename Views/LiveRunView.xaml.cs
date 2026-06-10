using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

namespace TestAutomationShell.Views;

/// <summary>
/// Логика взаимодействия для LiveRunView.xaml.
/// Отображает прогресс тестирования в реальном времени, результаты по завершенным тестам и рекомендации.
/// </summary>
public partial class LiveRunView : UserControl
{
    private readonly LiveTestRunManager _manager;
    private LiveTestItem? _currentSubscribedItem;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="LiveRunView"/>.
    /// </summary>
    public LiveRunView()
    {
        InitializeComponent();
        _manager = LiveTestRunManager.Instance;
        
        // Источник данных для таблицы тестов
        LiveTestsGrid.ItemsSource = _manager.TestItems;

        // Подписываемся на события изменений
        _manager.PropertyChanged += OnManagerPropertyChanged;
        _manager.LiveRunStarted += OnLiveRunStarted;
        _manager.LiveRunCompleted += OnLiveRunCompleted;

        // Первоначальное состояние
        UpdateStatusUI();
    }

    private void OnLiveRunStarted()
    {
        Dispatcher.Invoke(() =>
        {
            LiveTestsGrid.SelectedItem = null;
            UpdateStatusUI();
        });
    }

    private void OnLiveRunCompleted()
    {
        Dispatcher.Invoke(() =>
        {
            UpdateStatusUI();
            
            // Если после окончания теста ничего не выбрано, выберем первый элемент с ошибкой или просто первый
            if (LiveTestsGrid.SelectedItem == null && _manager.TestItems.Count > 0)
            {
                var firstFailed = _manager.TestItems.FirstOrDefault(t => t.Status == LiveTestStatus.Failed);
                LiveTestsGrid.SelectedItem = firstFailed ?? _manager.TestItems[0];
            }
        });
    }

    private void OnManagerPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        Dispatcher.Invoke(() =>
        {
            switch (e.PropertyName)
            {
                case nameof(LiveTestRunManager.StatusText):
                case nameof(LiveTestRunManager.Progress):
                case nameof(LiveTestRunManager.TotalTests):
                case nameof(LiveTestRunManager.CompletedTests):
                case nameof(LiveTestRunManager.PassedTests):
                case nameof(LiveTestRunManager.FailedTests):
                case nameof(LiveTestRunManager.SkippedTests):
                case nameof(LiveTestRunManager.IsRunning):
                    UpdateStatusUI();
                    break;
                case nameof(LiveTestRunManager.RawConsoleLog):
                    LogTextBox.Text = _manager.RawConsoleLog;
                    break;
            }
        });
    }

    private void UpdateStatusUI()
    {
        RunStatusText.Text = _manager.StatusText;
        RunProgressBar.Value = _manager.Progress;
        TotalCounterText.Text = $"Всего: {_manager.TotalTests}";
        PassedCounterText.Text = $"Успешно: {_manager.PassedTests}";
        FailedCounterText.Text = $"Ошибок: {_manager.FailedTests}";
        SkippedCounterText.Text = $"Пропущено: {_manager.SkippedTests}";
        CancelRunButton.IsEnabled = _manager.IsRunning;
    }

    private void LiveTestsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_currentSubscribedItem != null)
        {
            _currentSubscribedItem.PropertyChanged -= OnSelectedItemPropertyChanged;
        }

        if (LiveTestsGrid.SelectedItem is LiveTestItem selectedTest)
        {
            _currentSubscribedItem = selectedTest;
            _currentSubscribedItem.PropertyChanged += OnSelectedItemPropertyChanged;
            DisplayTestDetails(selectedTest);
        }
        else
        {
            _currentSubscribedItem = null;
            ClearTestDetails();
        }
    }

    private void OnSelectedItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is LiveTestItem test)
        {
            Dispatcher.Invoke(() => DisplayTestDetails(test));
        }
    }

    private void DisplayTestDetails(LiveTestItem test)
    {
        DetailsPlaceholder.Visibility = Visibility.Collapsed;
        DetailsScroll.Visibility = Visibility.Visible;

        TestTitleText.Text = test.Name;
        TestSpecText.Text = test.SpecFile;
        TestStatusText.Text = test.StatusLabel;
        TestStatusBadge.Background = test.ResultBackground;
        TestStatusText.Foreground = test.ResultForeground;
        TestDurationText.Text = test.Status != LiveTestStatus.Pending && test.Status != LiveTestStatus.Running
            ? $"Время выполнения: {test.DurationString}"
            : "Выполняется...";

        if (test.Status == LiveTestStatus.Failed && !string.IsNullOrEmpty(test.ErrorMessage))
        {
            ErrorPanel.Visibility = Visibility.Visible;
            ErrorTextBox.Text = test.ErrorMessage + (string.IsNullOrEmpty(test.ErrorStack) ? "" : "\n\nСтек вызовов:\n" + test.ErrorStack);
        }
        else
        {
            ErrorPanel.Visibility = Visibility.Collapsed;
        }

        RecommendationsItemsControl.ItemsSource = null;
        if (test.Status != LiveTestStatus.Pending && test.Status != LiveTestStatus.Running)
        {
            RecommendationsItemsControl.ItemsSource = test.Recommendations;
        }
    }

    private void ClearTestDetails()
    {
        DetailsPlaceholder.Visibility = Visibility.Visible;
        DetailsScroll.Visibility = Visibility.Collapsed;
    }

    private void CancelRunButton_Click(object sender, RoutedEventArgs e)
    {
        _manager.CancelRun();
    }

    private void LogTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        LogTextBox.ScrollToEnd();
    }
}
