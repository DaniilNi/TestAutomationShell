using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using TestAutomationShell.Views;

namespace TestAutomationShell;

/// <summary>
/// Статическая фабрика для динамического создания и настройки содержимого (UI-элементов) различных страниц приложения.
/// </summary>
internal static class PageContentFactory
{
    /// <summary>
    /// Возвращает приглушенную кисть цвета текста из ресурсов приложения.
    /// </summary>
    private static Brush Muted() => (Brush)Application.Current.Resources["TextMutedBrush"];

    /// <summary>
    /// Возвращает тонкую кисть границы из ресурсов приложения.
    /// </summary>
    private static Brush BorderBrush() => (Brush)Application.Current.Resources["BorderSubtleBrush"];

    /// <summary>
    /// Возвращает основную синюю кисть бренда из ресурсов приложения.
    /// </summary>
    private static Brush Primary() => (Brush)Application.Current.Resources["PrimaryBlueBrush"];

    /// <summary>
    /// Создает и настраивает UI-элемент для страницы "Дашборд" (информационная панель с карточками).
    /// </summary>
    /// <returns>Элемент <see cref="UIElement"/>, представляющий дашборд.</returns>
    internal static UIElement Dashboard()
    {
        // Создаем сетку 2x2 для размещения карточек со статистикой
        var grid = new Grid { Margin = new Thickness(0) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        // Внутренняя функция для быстрого конструирования одной карточки
        UIElement Card(string title, string value, string hint)
        {
            var b = new Border
            {
                CornerRadius = new CornerRadius(12),
                Background = Brushes.White,
                BorderBrush = BorderBrush(),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(16),
                Margin = new Thickness(0, 0, 10, 10)
            };
            var sp = new StackPanel();
            
            // Заголовок карточки
            sp.Children.Add(new TextBlock { Text = title, Foreground = Muted(), FontSize = 12 });
            // Большое значение показателя
            sp.Children.Add(new TextBlock { Text = value, FontSize = 26, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 6, 0, 0) });
            // Подсказка/динамика показателя
            sp.Children.Add(new TextBlock { Text = hint, Foreground = Muted(), FontSize = 12, Margin = new Thickness(0, 8, 0, 0), TextWrapping = TextWrapping.Wrap });
            
            b.Child = sp;
            return b;
        }

        // Вспомогательный метод для позиционирования элемента в ячейке сетки Grid
        static UIElement GridSet(UIElement e, int c, int r)
        {
            Grid.SetColumn(e, c);
            Grid.SetRow(e, r);
            return e;
        }

        // Добавляем карточки с разной статистикой в соответствующие ячейки сетки
        grid.Children.Add(GridSet(Card("Прогоны за 7 дней", "38", "Стабильность среднего прогона 91%"), 0, 0));
        grid.Children.Add(GridSet(Card("Падения за сутки", "3", "По сравнению со вчера −1"), 1, 0));
        grid.Children.Add(GridSet(Card("Активные агенты", "5", "desktop-eu-03, desktop-eu-07…"), 0, 1));
        grid.Children.Add(GridSet(Card("Очередь", "2", "Ожидают старта в ближайшие 15 мин"), 1, 1));

        return grid;
    }

    /// <summary>
    /// Создает и настраивает UI-элемент для страницы "Библиотека тестов" (таблица со списком тестов и фильтрами).
    /// </summary>
    /// <returns>Элемент <see cref="UIElement"/> для библиотеки тестов.</returns>
    internal static UIElement Library()
    {
        var root = new DockPanel();
        
        // Панель фильтров сверху
        var filter = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        // Поле ввода для текстового поиска
        filter.Children.Add(new TextBox { Width = 300, Padding = new Thickness(10, 8, 10, 8), ToolTip = "Поиск", Text = "" });
        
        // Выпадающий список модулей
        var mod = new ComboBox { Width = 170, Margin = new Thickness(10, 0, 0, 0), SelectedIndex = 0 };
        mod.Items.Add("Все модули");
        mod.Items.Add("UI.Список");
        mod.Items.Add("Отчёты");
        filter.Children.Add(mod);
        
        // Выпадающий список типов тестов
        var typ = new ComboBox { Width = 150, Margin = new Thickness(10, 0, 0, 0), SelectedIndex = 0 };
        typ.Items.Add("Все типы");
        typ.Items.Add("Smoke");
        typ.Items.Add("Регрессия");
        filter.Children.Add(typ);
        
        // Прижимаем панель фильтров к верхней части DockPanel
        DockPanel.SetDock(filter, Dock.Top);
        root.Children.Add(filter);

        // Таблица данных (DataGrid) для списка тестов
        var dg = new DataGrid
        {
            ItemsSource = MockSampleData.LibraryTests,
            AutoGenerateColumns = false,
            CanUserAddRows = false,
            HeadersVisibility = DataGridHeadersVisibility.Column,
            GridLinesVisibility = DataGridGridLinesVisibility.Horizontal,
            BorderBrush = BorderBrush(),
            BorderThickness = new Thickness(1),
            RowHeight = 42,
            Background = Brushes.White,
            SelectionMode = DataGridSelectionMode.Single
        };
        
        // Добавление колонок в таблицу и привязка к свойствам LibraryTestRow
        dg.Columns.Add(new DataGridTextColumn { Header = "Название теста", Binding = new Binding(nameof(LibraryTestRow.Name)), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
        dg.Columns.Add(new DataGridTextColumn { Header = "Модуль", Binding = new Binding(nameof(LibraryTestRow.Module)), Width = new DataGridLength(180) });
        dg.Columns.Add(new DataGridTextColumn { Header = "Тип", Binding = new Binding(nameof(LibraryTestRow.Type)), Width = new DataGridLength(130) });
        dg.Columns.Add(new DataGridTextColumn { Header = "Автор", Binding = new Binding(nameof(LibraryTestRow.Author)), Width = new DataGridLength(160) });
        
        root.Children.Add(dg);
        return root;
    }

    /// <summary>
    /// Создает и настраивает UI-элемент для страницы "Создание тестов" (редактор шагов и кода).
    /// </summary>
    /// <returns>Элемент <see cref="UIElement"/> для редактора тестов.</returns>
    internal static UIElement Creation()
    {
        var root = new Grid();
        // Колонка слева для списка шагов, колонка справа для текстового редактора
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        // Левая панель: перечень шагов теста
        var steps = new ListBox { Margin = new Thickness(0, 0, 12, 0) };
        steps.Items.Add("1. Предусловия");
        steps.Items.Add("2. Действия");
        steps.Items.Add("3. Проверки");
        steps.Items.Add("4. Постусловия");
        steps.SelectedIndex = 0;
        Grid.SetColumn(steps, 0);

        var right = new DockPanel();
        
        // Панель инструментов редактора (переключатели режимов)
        var toolbar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        toolbar.Children.Add(new Button { Content = "Визуальный редактор", Padding = new Thickness(12, 6, 12, 6), Margin = new Thickness(0, 0, 8, 0) });
        toolbar.Children.Add(new Button { Content = "Код", Padding = new Thickness(12, 6, 12, 6), Background = Primary(), Foreground = Brushes.White, BorderThickness = new Thickness(0) });
        DockPanel.SetDock(toolbar, Dock.Top);
        right.Children.Add(toolbar);

        // Выпадающий список внизу страницы для выбора шаблона теста
        var combo = new ComboBox
        {
            Margin = new Thickness(0, 10, 0, 0),
            SelectedIndex = 0
        };
        combo.Items.Add("Пустой тест");
        combo.Items.Add("Smoke: авторизация");
        combo.Items.Add("Регрессия: список");
        DockPanel.SetDock(combo, Dock.Bottom);
        right.Children.Add(combo);

        // Основное многострочное текстовое поле редактора кода
        var editor = new TextBox
        {
            AcceptsReturn = true,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            FontFamily = new FontFamily("Consolas"),
            MinHeight = 220,
            Text = "// Шаг: открыть модуль «Смены»\nawait ui.click(\"#shifts-tab\");\nawait ui.assertVisible(\".grid-shifts\");"
        };
        right.Children.Add(editor);

        Grid.SetColumn(right, 1);
        root.Children.Add(steps);
        root.Children.Add(right);
        return root;
    }

    /// <summary>
    /// Создает пользовательский элемент управления для страницы запуска тестов.
    /// </summary>
    /// <returns>Представление <see cref="Views.RunTestsView"/>.</returns>
    internal static UIElement RunTests() => new Views.RunTestsView();

    /// <summary>
    /// Создает пользовательский элемент управления для страницы мониторинга выполнения тестов.
    /// </summary>
    /// <returns>Представление <see cref="MonitoringView"/>.</returns>
    internal static UIElement Monitoring() => new MonitoringView();

    /// <summary>
    /// Создает пользовательский элемент управления для живого отображения процесса тестирования.
    /// </summary>
    /// <returns>Представление <see cref="Views.LiveRunView"/>.</returns>
    internal static UIElement LiveRun() => new Views.LiveRunView();

    /// <summary>
    /// Создает пользовательский элемент управления для отображения отчёта Playwright.
    /// </summary>
    /// <returns>Представление <see cref="ReportView"/>.</returns>
    internal static UIElement PlaywrightReport() => new ReportView();

    /// <summary>
    /// Создает и настраивает текстовый блок для отображения логов/текстового содержимого.
    /// </summary>
    /// <param name="text">Текст лога, который будет выведен.</param>
    /// <returns>Текстовое поле <see cref="TextBox"/>, настроенное для чтения логов.</returns>
    internal static UIElement Log(string text)
    {
        return new TextBox
        {
            Text = text,
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.NoWrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            FontFamily = new FontFamily("Consolas, Courier New"),
            FontSize = 12,
            Padding = new Thickness(10, 10, 10, 10),
            Background = new SolidColorBrush(Color.FromRgb(252, 252, 252)),
            BorderBrush = BorderBrush(),
            BorderThickness = new Thickness(1),
            MinHeight = 360
        };
    }

    /// <summary>
    /// Создает и настраивает UI-элемент таблицы для страницы параметров системы.
    /// </summary>
    /// <returns>Таблица <see cref="DataGrid"/> со списком параметров.</returns>
    internal static UIElement Parameters()
    {
        // Создаем и наполняем таблицу параметров
        var dg = new DataGrid
        {
            AutoGenerateColumns = false,
            CanUserAddRows = false,
            ItemsSource = new[]
            {
                new { Key = "BASE_URL", Value = "https://wfm.corp.local", Scope = "Проект" },
                new { Key = "TIMEOUT_SEC", Value = "30", Scope = "Окружение: staging" },
                new { Key = "SMTP_RELAY", Value = "smtp.internal:25", Scope = "Глобально" }
            },
            HeadersVisibility = DataGridHeadersVisibility.Column,
            BorderBrush = BorderBrush(),
            BorderThickness = new Thickness(1)
        };
        
        // Описание структуры колонок
        dg.Columns.Add(new DataGridTextColumn { Header = "Параметр", Binding = new Binding("Key"), Width = new DataGridLength(180) });
        dg.Columns.Add(new DataGridTextColumn { Header = "Значение", Binding = new Binding("Value"), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
        dg.Columns.Add(new DataGridTextColumn { Header = "Область", Binding = new Binding("Scope"), Width = new DataGridLength(200) });
        return dg;
    }

    /// <summary>
    /// Создает и настраивает UI-элемент таблицы для страницы администрирования (пользователи и их роли).
    /// </summary>
    /// <returns>Таблица <see cref="DataGrid"/> со списком учетных записей.</returns>
    internal static UIElement Administration()
    {
        // Создаем и наполняем таблицу учетных записей пользователей
        var dg = new DataGrid
        {
            AutoGenerateColumns = false,
            CanUserAddRows = false,
            ItemsSource = new[]
            {
                new { User = "dn@corp.local", Role = "Инженер QA", Status = "Активен" },
                new { User = "admin@corp.local", Role = "Администратор", Status = "Активен" },
                new { User = "svc-runner", Role = "Сервисная учётка", Status = "Только API" }
            },
            HeadersVisibility = DataGridHeadersVisibility.Column,
            BorderBrush = BorderBrush(),
            BorderThickness = new Thickness(1)
        };
        
        // Описание структуры колонок
        dg.Columns.Add(new DataGridTextColumn { Header = "Пользователь", Binding = new Binding("User"), Width = new DataGridLength(220) });
        dg.Columns.Add(new DataGridTextColumn { Header = "Роль", Binding = new Binding("Role"), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
        dg.Columns.Add(new DataGridTextColumn { Header = "Статус", Binding = new Binding("Status"), Width = new DataGridLength(140) });
        return dg;
    }
}
