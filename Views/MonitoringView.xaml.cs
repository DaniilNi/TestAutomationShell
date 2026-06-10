using System.Collections.Specialized;
using System.Windows.Controls;

namespace TestAutomationShell.Views;

/// <summary>
/// Логика взаимодействия для представления мониторинга запусков MonitoringView.xaml.
/// Отображает историю выполненных автотестов в таблице.
/// </summary>
public partial class MonitoringView : UserControl
{
    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="MonitoringView"/>.
    /// Настраивает привязку данных к истории запусков и подписывается на изменения коллекции.
    /// </summary>
    public MonitoringView()
    {
        InitializeComponent();
        
        // Получаем синглтон истории прогонов
        var history = PlaywrightRunHistory.Instance;
        // Назначаем источник данных для таблицы
        RunsGrid.ItemsSource = history.Rows;
        // Подписываемся на событие изменения коллекции для обновления счетчика на панели
        ((INotifyCollectionChanged)history.Rows).CollectionChanged += OnRowsChanged;
        
        // Отключаем кнопку запуска в этом представлении, так как запуск производится в другой вкладке
        RunAutotestsButton.IsEnabled = false;
        RunAutotestsButton.Content = "Запуск — во вкладке «Тесты и запуск»";
        
        // Обновляем счетчик элементов
        UpdateChrome();
    }

    /// <summary>
    /// Обработчик события изменения коллекции прогонов.
    /// </summary>
    private void OnRowsChanged(object? sender, NotifyCollectionChangedEventArgs e) => UpdateChrome();

    /// <summary>
    /// Обновляет текстовое поле со счетчиком общего количества прогонов.
    /// </summary>
    private void UpdateChrome()
    {
        var n = PlaywrightRunHistory.Instance.Rows.Count;
        TotalCountText.Text = $"Всего: {n}";
    }
}
