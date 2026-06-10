using System;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace TestAutomationShell;

/// <summary>
/// Представляет строку данных в таблице библиотеки тестов.
/// </summary>
public sealed class LibraryTestRow
{
    /// <summary> Название теста. </summary>
    public string Name { get; init; } = "";
    /// <summary> Модуль, к которому относится тест. </summary>
    public string Module { get; init; } = "";
    /// <summary> Тип теста (Smoke, Регрессия и т.д.). </summary>
    public string Type { get; init; } = "";
    /// <summary> Автор сценария. </summary>
    public string Author { get; init; } = "";
}

/// <summary>
/// Представляет элемент в списке доступных для запуска сценариев.
/// </summary>
public sealed class RunTestItem
{
    /// <summary> Название теста. </summary>
    public string Name { get; init; } = "";
    /// <summary> Модуль теста. </summary>
    public string Module { get; init; } = "";
}

/// <summary>
/// Представляет строку в таблице мониторинга выполнения тестов.
/// Поддерживает изменение свойств для динамического обновления UI (INotifyPropertyChanged).
/// </summary>
public sealed class MonitoringRow : INotifyPropertyChanged
{
    private bool _isChecked;

    /// <summary> Символ-иконка статуса (например, "✓" или "✗"). </summary>
    public string StatusGlyph { get; init; } = "✓";
    
    /// <summary> Цвет иконки статуса. </summary>
    public Brush StatusColor { get; init; } = Brushes.ForestGreen;
    
    /// <summary> Название сценария/файла. </summary>
    public string Name { get; init; } = "";
    
    /// <summary> Информация о пакете запуска (Batch ID и целевой объект). </summary>
    public string TestRun { get; init; } = "";
    
    /// <summary> Текстовая метка результата (например, "Успешен", "Провален"). </summary>
    public string ResultLabel { get; init; } = "Успешен";
    
    /// <summary> Цвет фона плашки результата. </summary>
    public Brush ResultBackground { get; init; } = Brushes.Transparent;
    
    /// <summary> Цвет текста плашки результата. </summary>
    public Brush ResultForeground { get; init; } = Brushes.Black;
    
    /// <summary> Метрика стабильности или длительность прогона. </summary>
    public string Stability { get; init; } = "—";
    
    /// <summary> Инициалы запустившего пользователя. </summary>
    public string AuthorInitials { get; init; } = "DN";
    
    /// <summary> Цвет кружка аватара пользователя. </summary>
    public Brush AuthorBrush { get; init; } = Brushes.LightGray;

    /// <summary>
    /// Флаг выбора строки в таблице.
    /// </summary>
    public bool IsChecked
    {
        get => _isChecked;
        set
        {
            if (_isChecked == value)
            {
                return;
            }

            _isChecked = value;
            OnPropertyChanged();
        }
    }

    /// <summary> Событие изменения свойств. </summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Создает экземпляр <see cref="MonitoringRow"/> на основе результатов прогона теста Playwright.
    /// </summary>
    /// <param name="displayName">Отображаемое имя сценария.</param>
    /// <param name="runBatchId">Идентификатор пакета запуска.</param>
    /// <param name="resultStatus">Статус прогона ("passed", "failed", "skipped" и др.).</param>
    /// <param name="durationMs">Длительность выполнения в миллисекундах.</param>
    /// <param name="targetLabel">Целевой объект тестирования (URL, Приложение, Код).</param>
    /// <returns>Заполненная строка для Grid-а мониторинга.</returns>
    public static MonitoringRow FromPlaywrightResult(
        string displayName,
        string runBatchId,
        string resultStatus,
        long durationMs,
        string targetLabel)
    {
        // Создание ресурсов кистей для цветового кодирования результатов
        var okBg = new SolidColorBrush(Color.FromRgb(220, 252, 231)); okBg.Freeze();
        var okFg = new SolidColorBrush(Color.FromRgb(22, 101, 52)); okFg.Freeze();
        var failBg = new SolidColorBrush(Color.FromRgb(254, 226, 226)); failBg.Freeze();
        var failFg = new SolidColorBrush(Color.FromRgb(153, 27, 27)); failFg.Freeze();
        var skipBg = new SolidColorBrush(Color.FromRgb(243, 244, 246)); skipBg.Freeze();
        var skipFg = new SolidColorBrush(Color.FromRgb(55, 65, 81)); skipFg.Freeze();

        // Определение визуальных параметров строки на основе переданного статуса
        var (glyph, color, label, bg, fg) = resultStatus switch
        {
            "passed" => ("✓", CreateFrozenBrush(22, 163, 74), "Успешен", okBg, okFg),
            "failed" or "interrupted" => ("✗", CreateFrozenBrush(220, 38, 38), "Провален", failBg, failFg),
            "timedOut" => ("⏱", CreateFrozenBrush(217, 119, 6), "Таймаут", failBg, failFg),
            "skipped" => ("○", CreateFrozenBrush(107, 114, 128), "Пропущен", skipBg, skipFg),
            _ => ("?", CreateFrozenBrush(107, 114, 128), string.IsNullOrEmpty(resultStatus) ? "Неизвестно" : resultStatus, skipBg, skipFg),
        };

        // Расчет длительности в секундах
        var seconds = durationMs / 1000.0;
        var stability = seconds > 0 ? $"{seconds:0.#} с" : "—";

        // Формирование инициалов текущего пользователя Windows
        var user = Environment.UserName;
        var initials = string.Concat(
            user.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => char.ToUpperInvariant(s[0]))
                .Take(2));
        if (initials.Length == 0)
        {
            initials = "DN";
        }

        var authorBrush = new SolidColorBrush(Color.FromRgb(191, 219, 254)); authorBrush.Freeze();

        return new MonitoringRow
        {
            StatusGlyph = glyph,
            StatusColor = color,
            Name = displayName,
            TestRun = $"{runBatchId} · {targetLabel}",
            ResultLabel = label,
            ResultBackground = bg,
            ResultForeground = fg,
            Stability = stability,
            AuthorInitials = initials.Length > 2 ? initials[..2] : initials,
            AuthorBrush = authorBrush,
        };
    }

    private static Brush CreateFrozenBrush(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }

    /// <summary>
    /// Создает экземпляр <see cref="MonitoringRow"/> для вывода текстового сообщения/ошибки.
    /// </summary>
    /// <param name="message">Содержимое текстового сообщения.</param>
    /// <param name="runBatchId">Идентификатор пакета запуска.</param>
    /// <returns>Заполненная строка с информацией об ошибке/логировании.</returns>
    public static MonitoringRow FromMessage(string message, string runBatchId)
    {
        var statusColor = new SolidColorBrush(Color.FromRgb(59, 130, 246)); statusColor.Freeze();
        var bg = new SolidColorBrush(Color.FromRgb(239, 246, 255)); bg.Freeze();
        var fg = new SolidColorBrush(Color.FromRgb(30, 64, 175)); fg.Freeze();
        var authorBrush = new SolidColorBrush(Color.FromRgb(229, 231, 235)); authorBrush.Freeze();

        return new MonitoringRow
        {
            StatusGlyph = "i",
            StatusColor = statusColor,
            Name = message,
            TestRun = runBatchId,
            ResultLabel = "Сообщение",
            ResultBackground = bg,
            ResultForeground = fg,
            Stability = "—",
            AuthorInitials = "—",
            AuthorBrush = authorBrush,
        };
    }

    /// <summary>
    /// Вспомогательный метод вызова события PropertyChanged.
    /// </summary>
    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
