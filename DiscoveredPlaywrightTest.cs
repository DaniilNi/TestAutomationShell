using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace TestAutomationShell;

/// <summary>
/// Представляет один найденный тест Playwright в каталоге автотестов (в проекте chromium).
/// Реализует интерфейс уведомлений об изменениях свойств (INotifyPropertyChanged) для связывания с UI.
/// </summary>
public sealed class DiscoveredPlaywrightTest : INotifyPropertyChanged
{
    /// <summary>
    /// Флаг включения теста в текущий запуск. По умолчанию равен true.
    /// </summary>
    private bool _isIncluded = true;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="DiscoveredPlaywrightTest"/>.
    /// </summary>
    /// <param name="specPath">Относительный путь к файлу спецификации.</param>
    /// <param name="title">Название/описание сценария.</param>
    public DiscoveredPlaywrightTest(string specPath, string title)
    {
        SpecPath = specPath;
        Title = title;
        Description = BuildUserFriendlyDescription(specPath, title);
    }

    /// <summary>
    /// Генерирует понятное для бизнес-пользователя описание теста на русском языке.
    /// </summary>
    private string BuildUserFriendlyDescription(string specPath, string title)
    {
        var fileName = System.IO.Path.GetFileNameWithoutExtension(specPath).Replace(".spec", "").ToLowerInvariant();

        return fileName switch
        {
            "breadcrumbs" => "Проверяет корректность отображения и работы навигационных цепочек («хлебных крошек»).",
            "brute-force" => "Проверяет механизмы защиты системы от попыток автоматического подбора паролей.",
            "buttons-navigation" => "Проверяет, что все основные кнопки правильно переводят пользователя на нужные страницы.",
            "cart" => "Проверяет процесс добавления товаров в корзину покупок.",
            "checkboxes" => "Проверяет работоспособность флажков (чекбоксов) в различных формах.",
            "console-errors" => "Убеждается, что при загрузке страниц не возникает скрытых программных ошибок в браузере.",
            "deep-linking" => "Проверяет, что прямые ссылки корректно открывают нужные внутренние страницы.",
            "dropdowns" => "Проверяет правильность работы выпадающих списков и выбор их элементов.",
            "email-confirmation" => "Проверяет процесс отправки и проверки кода подтверждения электронной почты.",
            "generic_url" => "Проверяет, что указанный базовый веб-адрес успешно открывается без ошибок.",
            "input-fields" => "Проверяет правильность приема данных в различные поля ввода.",
            "input-masks" => "Проверяет, что поля с масками (например, телефон или дата) правильно форматируют вводимый текст.",
            "invalid-login" => "Проверяет, что система не пускает пользователей при вводе неправильного логина или пароля.",
            "links-navigation" => "Убеждается, что все ссылки на странице рабочие и ведут куда нужно.",
            "login" => "Проверяет успешную авторизацию в системе с правильными данными.",
            "logout" => "Проверяет корректный выход пользователя из своей учетной записи.",
            "menu-navigation" => "Проверяет переходы по разделам с помощью главного меню сайта.",
            "page-load" => "Проверяет, что ключевые страницы приложения загружаются полностью и без сбоев.",
            "password-recovery" => "Проверяет функционал восстановления забытого пароля.",
            "protected-routes" => "Проверяет, что закрытые разделы сайта недоступны для неавторизованных посетителей.",
            "radio-buttons" => "Проверяет переключатели (радиокнопки) — возможность выбрать только один вариант из предложенных.",
            "registration" => "Проверяет процесс создания новой учетной записи пользователя.",
            "responsive" => "Проверяет, что дизайн сайта подстраивается и хорошо выглядит на экранах разного размера (адаптивность).",
            "roles" => "Проверяет соблюдение прав доступа: что пользователи видят только то, что им разрешено их ролью.",
            "session-timeout" => "Проверяет автоматический выход из системы после длительного периода бездействия.",
            "spa-routing" => "Проверяет мгновенные переходы между разделами без полной перезагрузки страницы.",
            "validation" => "Проверяет работу подсказок и запрет отправки форм, если данные заполнены с ошибкой.",
            _ => $"Проверяет бизнес-процесс: {title} (Файл: {fileName})."
        };
    }

    /// <summary>
    /// Относительный путь к файлу спецификации от корня тестов (например, "tests/login.spec.ts").
    /// </summary>
    public string SpecPath { get; }

    /// <summary>
    /// Название (заголовок) сценария теста.
    /// </summary>
    public string Title { get; }

    /// <summary>
    /// Описание теста (что он проверяет).
    /// </summary>
    public string Description { get; }

    /// <summary>
    /// Отображаемая строка, объединяющая название и путь к файлу спецификации.
    /// </summary>
    public string DisplayLabel => $"{Title}  —  {SpecPath}";

    /// <summary>
    /// Получает или задает значение, указывающее, выбран ли тест для запуска.
    /// Возбуждает событие изменения свойства при изменении значения.
    /// </summary>
    public bool IsIncluded
    {
        get => _isIncluded;
        set
        {
            if (_isIncluded == value)
            {
                return;
            }

            _isIncluded = value;
            OnPropertyChanged();
        }
    }

    /// <summary>
    /// Событие, возникающее при изменении свойства объекта.
    /// </summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Вспомогательный метод для возбуждения события <see cref="PropertyChanged"/>.
    /// </summary>
    /// <param name="propertyName">Имя изменившегося свойства.</param>
    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
