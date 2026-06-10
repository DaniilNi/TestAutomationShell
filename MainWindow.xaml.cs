using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace TestAutomationShell;

/// <summary>
/// Логика взаимодействия для главного окна MainWindow.xaml.
/// Управляет боковой панелью разделов, панелью вкладок подстраниц и отображением динамического контента.
/// </summary>
public partial class MainWindow : Window
{
    /// <summary>
    /// Реестр страниц: сопоставляет уникальный строковый идентификатор страницы
    /// с кортежем параметров (хлебные крошки, заголовок, описание, элемент UI тела страницы).
    /// </summary>
    private readonly Dictionary<string, (string Breadcrumb, string Title, string Subtitle, UIElement Body)> _pages = new();

    /// <summary>
    /// Конфигурация основных разделов боковой панели: сопоставляет идентификатор раздела
    /// с кортежем параметров (заголовок раздела, массив доступных подстраниц).
    /// </summary>
    private readonly Dictionary<string, (string Heading, (string PageId, string Label)[]? Subpages)> _sections = new();

    /// <summary>
    /// Идентификатор активной в данный момент подстраницы (вкладки).
    /// </summary>
    private string? _activeSubPageId;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="MainWindow"/>.
    /// Производит начальную настройку конфигураций страниц, разделов и выбирает первый раздел.
    /// </summary>
    public MainWindow()
    {
        InitializeComponent();
        BuildPageRegistry();
        BuildSectionConfig();
        BuildSectionList();
        SelectInitialSection();
    }

    /// <summary>
    /// Настраивает конфигурацию разделов бокового меню и соответствующих им массивов подстраниц.
    /// </summary>
    private void BuildSectionConfig()
    {
        // Раздел "Обзор" — не содержит подстраниц (переходит сразу на дашборд)
        _sections["dashboard"] = ("Обзор", null);

        // Раздел "Тесты" — содержит библиотеку тестов и форму создания
        _sections["tests"] = ("Тесты", new[]
        {
            ("tests-library", "Библиотека тестов"),
            ("tests-creation", "Создание")
        });

        // Раздел "Тестирование" — содержит страницу запуска, мониторинг выполнения и детальный отчёт
        _sections["run"] = ("Тестирование", new[]
        {
            ("run-tests", "Тесты и запуск"),
            ("run-live", "Живой прогон"),
            ("run-monitoring", "Мониторинг"),
            ("run-report", "Отчёт Playwright")
        });

        // Раздел "История" — содержит историю прогонов и журнал изменений
        _sections["history"] = ("История", new[]
        {
            ("history-runs", "История выполнения"),
            ("history-audit", "Журнал изменений (Audit log)")
        });

        // Раздел "Система" — содержит глобальные параметры и администрирование пользователей
        _sections["system"] = ("Система", new[]
        {
            ("params", "Параметры"),
            ("admin", "Администрирование")
        });
    }

    /// <summary>
    /// Регистрирует все страницы приложения в реестре <see cref="_pages"/>,
    /// связывая строковый идентификатор страницы с её метаданными и элементом интерфейса (UIElement).
    /// </summary>
    private void BuildPageRegistry()
    {
        // Страница "Дашборд"
        _pages["dashboard"] = (
            "Обзор › Дашборд",
            "Дашборд",
            "Сводка по проекту: последние запуски, стабильность, очередь агентов.",
            PageContentFactory.Dashboard());

        // Страница "Библиотека тестов"
        _pages["tests-library"] = (
            "Тесты › Библиотека › Библиотека тестов",
            "Библиотека тестов (Test Library)",
            "Каталог готовых тестов с фильтрами по модулю и типу.",
            PageContentFactory.Library());

        // Страница "Создание тестов"
        _pages["tests-creation"] = (
            "Тесты › Создание",
            "Создание тестов",
            "Шаги, ожидаемые результаты, переключение между кодом и визуальным редактором.",
            PageContentFactory.Creation());

        // Страница "Тесты и запуск"
        _pages["run-tests"] = (
            "Тестирование › Тесты",
            "Тесты и запуск",
            "Ручной запуск, подготовка окружения и привязка сборки приложения.",
            PageContentFactory.RunTests());

        // Страница "Живой прогон"
        _pages["run-live"] = (
            "Тестирование › Живой прогон",
            "Визуализация и отчёты в реальном времени",
            "Наблюдение за ходом выполнения тестов и мгновенный анализ результатов с рекомендациями.",
            PageContentFactory.LiveRun());

        // Страница "Мониторинг выполнения"
        _pages["run-monitoring"] = (
            "Тестирование › Мониторинг",
            "Мониторинг выполнения",
            "Таблица активных и завершённых прогонов в стиле Test IT.",
            PageContentFactory.Monitoring());

        // Страница "Детальный HTML-отчёт Playwright"
        _pages["run-report"] = (
            "Тестирование › Отчёт Playwright",
            "Детальный HTML-отчёт",
            "Официальный интерактивный отчёт Playwright со скриншотами и трейсами.",
            PageContentFactory.PlaywrightReport());

        // Страница "История выполнения тестов"
        _pages["history-runs"] = (
            "История › Выполнение",
            "История выполнения тестов",
            "Текстовый журнал прогона: события, результаты, артефакты.",
            PageContentFactory.Log(MockSampleData.HistoryRunLog));

        // Страница "Журнал изменений (Audit log)"
        _pages["history-audit"] = (
            "История › Журнал изменений",
            "Журнал изменений (Audit log)",
            "Непрерывный лог изменений конфигурации, тестов и импортов.",
            PageContentFactory.Log(MockSampleData.AuditLog));

        // Страница "Параметры"
        _pages["params"] = (
            "Система › Параметры",
            "Параметры",
            "Ключи окружения и проектные значения (макет таблицы).",
            PageContentFactory.Parameters());

        // Страница "Администрирование"
        _pages["admin"] = (
            "Система › Администрирование",
            "Администрирование",
            "Пользователи, роли и статусы доступа.",
            PageContentFactory.Administration());
    }

    /// <summary>
    /// Наполняет боковой список разделов элементами <see cref="ListBoxItem"/>,
    /// связывая строковый идентификатор каждого раздела с его свойством Tag.
    /// </summary>
    private void BuildSectionList()
    {
        // Создаем и добавляем элементы списка разделов с привязкой строковых ID к свойству Tag
        SectionList.Items.Add(MkSectionItem("Дашборд", "dashboard"));
        SectionList.Items.Add(MkSectionItem("Тесты", "tests"));
        SectionList.Items.Add(MkSectionItem("Тестирование", "run"));
        SectionList.Items.Add(MkSectionItem("История", "history"));
        SectionList.Items.Add(MkSectionItem("Система", "system"));
    }

    /// <summary>
    /// Вспомогательный статический метод для создания элемента бокового списка <see cref="ListBoxItem"/>.
    /// </summary>
    /// <param name="title">Отображаемый текст (заголовок разделов).</param>
    /// <param name="sectionId">Уникальный строковый идентификатор раздела, записываемый в свойство Tag.</param>
    /// <returns>Экземпляр <see cref="ListBoxItem"/> с настроенным содержимым и свойством Tag.</returns>
    private static ListBoxItem MkSectionItem(string title, string sectionId)
    {
        // Свойство Tag используется как контейнер для хранения строкового ID раздела
        return new ListBoxItem { Content = title, Tag = sectionId };
    }

    /// <summary>
    /// Выбирает самый первый элемент бокового списка разделов при старте приложения.
    /// </summary>
    private void SelectInitialSection()
    {
        // Автоматический выбор первого раздела (Дашборд) в списке при инициализации
        if (SectionList.Items[0] is ListBoxItem first)
        {
            SectionList.SelectedItem = first;
        }
    }

    /// <summary>
    /// Обработчик события смены выбранного раздела в списке боковой панели.
    /// </summary>
    /// <param name="sender">Источник события (<see cref="ListBox"/>).</param>
    /// <param name="e">Аргументы события изменения выбора.</param>
    private void SectionList_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // Извлекаем строковый ID раздела из свойства Tag выбранного элемента
        if (SectionList.SelectedItem is not ListBoxItem { Tag: string sectionId })
        {
            return;
        }

        // Применяем выбранный раздел (перерисовываем вкладки и контент)
        ApplySection(sectionId);
    }

    /// <summary>
    /// Применяет выбранный раздел: строит горизонтальную панель вкладок подстраниц
    /// и отображает активную подстраницу по умолчанию.
    /// </summary>
    /// <param name="sectionId">Строковый идентификатор применяемого раздела.</param>
    private void ApplySection(string sectionId)
    {
        // Получаем настройки раздела
        if (!_sections.TryGetValue(sectionId, out var section))
        {
            return;
        }

        // Очищаем предыдущие кнопки вкладок
        SubpageTabBar.Children.Clear();

        // Если у текущего раздела нет подстраниц, скрываем панель вкладок и показываем главный дашборд
        if (section.Subpages is null || section.Subpages.Length == 0)
        {
            SubpageTabBarHost.Visibility = Visibility.Collapsed;
            _activeSubPageId = "dashboard";
            ShowPage("dashboard");
            return;
        }

        // Отображаем заголовок и панель вкладок подстраниц
        SubpageTabBarHost.Visibility = Visibility.Visible;
        SectionHeadingText.Text = section.Heading;

        // Генерируем кнопки вкладок для каждой подстраницы раздела
        foreach (var (pageId, label) in section.Subpages)
        {
            var tab = CreateSubpageTabButton(pageId, label);
            SubpageTabBar.Children.Add(tab);
        }

        // По умолчанию выбираем первую подстраницу в текущем разделе
        var firstId = section.Subpages[0].PageId;
        SelectSubpage(firstId, updateTabChrome: false);

        // Обновляем визуальное выделение активной вкладки
        foreach (var child in SubpageTabBar.Children.OfType<Button>())
        {
            ApplySubTabVisual(child, child.Tag as string == _activeSubPageId);
        }
    }

    /// <summary>
    /// Создает кнопку-вкладку (<see cref="Button"/>) для подстраницы.
    /// </summary>
    /// <param name="pageId">Строковый ID подстраницы, привязываемый к свойству Tag кнопки.</param>
    /// <param name="label">Отображаемый текст кнопки (название вкладки).</param>
    /// <returns>Готовая кнопка с обработчиком клика.</returns>
    private Button CreateSubpageTabButton(string pageId, string label)
    {
        // Свойство Tag используется для хранения ID страницы, на которую ведет вкладка
        var b = new Button
        {
            Content = label,
            Tag = pageId,
            Margin = new Thickness(0, 0, 8, 0),
            Padding = new Thickness(16, 9, 16, 9),
            Style = (Style)FindResource("SubpageTabButtonStyle")
        };
        // Подключаем обработчик клика на вкладку
        b.Click += SubpageTab_OnClick;
        return b;
    }

    /// <summary>
    /// Обработчик события клика по кнопке-вкладке подстраницы.
    /// </summary>
    /// <param name="sender">Нажатая кнопка.</param>
    /// <param name="e">Аргументы маршрутизируемого события клика.</param>
    private void SubpageTab_OnClick(object sender, RoutedEventArgs e)
    {
        // Извлекаем строковый ID страницы из свойства Tag нажатой кнопки
        if (sender is not Button { Tag: string pageId })
        {
            return;
        }

        // Выделяем вкладку и переключаем страницу
        SelectSubpage(pageId, updateTabChrome: true);
    }

    /// <summary>
    /// Выбирает подстраницу, обновляет её контент на экране и при необходимости визуально обновляет вкладки.
    /// </summary>
    /// <param name="pageId">Строковый идентификатор целевой страницы.</param>
    /// <param name="updateTabChrome">Указывает, нужно ли обновить внешний вид кнопок-вкладок (активная / неактивная).</param>
    internal void SelectSubpage(string pageId, bool updateTabChrome = true)
    {
        _activeSubPageId = pageId;
        ShowPage(pageId);

        if (!updateTabChrome)
        {
            return;
        }

        // Обновляем визуальный стиль всех вкладок в панели
        foreach (var child in SubpageTabBar.Children.OfType<Button>())
        {
            ApplySubTabVisual(child, child.Tag as string == pageId);
        }
    }

    /// <summary>
    /// Применяет визуальный стиль к кнопке-вкладке в зависимости от того, активна ли она.
    /// </summary>
    /// <param name="b">Объект кнопки-вкладки.</param>
    /// <param name="selected">True, если вкладка активна (выбрана).</param>
    private static void ApplySubTabVisual(Button b, bool selected)
    {
        // Изменение цвета текста вкладки
        b.Foreground = selected
            ? Brushes.White
            : (Brush)Application.Current.Resources["TextPrimaryBrush"];

        // Изменение цвета фона вкладки
        b.Background = selected
            ? (Brush)Application.Current.Resources["PrimaryBlueBrush"]
            : new SolidColorBrush(Color.FromRgb(243, 244, 246));

        // Изменение цвета границы вкладки
        b.BorderBrush = selected
            ? (Brush)Application.Current.Resources["PrimaryBlueBrush"]
            : (Brush)Application.Current.Resources["BorderSubtleBrush"];
    }

    /// <summary>
    /// Загружает данные страницы по её идентификатору и отображает её в основной рабочей области.
    /// </summary>
    /// <param name="pageId">Строковый идентификатор отображаемой страницы.</param>
    private void ShowPage(string pageId)
    {
        // Находим страницу в реестре по её ID
        if (!_pages.TryGetValue(pageId, out var p))
        {
            return;
        }

        // Заполняем текстовые блоки метаданными страницы
        BreadcrumbText.Text = p.Breadcrumb;
        PageTitle.Text = p.Title;
        PageSubtitle.Text = p.Subtitle;

        // Помещаем UIElement страницы в контейнер ContentControl
        PageBody.Content = p.Body;
    }
}
