using System;
using System.Collections.Generic;

namespace TestAutomationShell;

/// <summary>
/// Представляет детальный структурированный отчёт по итогам прогона автотестов.
/// </summary>
public sealed class TestReport
{
    /// <summary> Уникальный идентификатор отчёта (обычно совпадает с batchId). </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary> Тип цели тестирования ("URL", "Код", "Приложение"). </summary>
    public string TargetType { get; set; } = string.Empty;

    /// <summary> Значение цели (URL-адрес, первая строка кода или путь к файлу/директории). </summary>
    public string TargetValue { get; set; } = string.Empty;

    /// <summary> Количество задействованных тестов. </summary>
    public int TotalTests { get; set; }

    /// <summary> Суммарная длительность тестирования в миллисекундах. </summary>
    public long DurationMs { get; set; }

    /// <summary> Дата и время проведения тестирования. </summary>
    public DateTime Date { get; set; } = DateTime.Now;

    /// <summary> Отформатированная строка длительности для биндинга. </summary>
    public string DurationString => $"{DurationMs / 1000.0:F1} с";

    /// <summary> Отформатированная строка даты для биндинга. </summary>
    public string DateString => Date.ToString("dd.MM.yyyy HH:mm");

    /// <summary> Список результатов выполнения конкретных тест-кейсов. </summary>
    public List<TestDetail> Tests { get; set; } = new();

    /// <summary> Список автоматически сгенерированных рекомендаций по исправлению ошибок и улучшению. </summary>
    public List<RecommendationItem> Recommendations { get; set; } = new();
}

/// <summary>
/// Детальная информация о результате выполнения единичного теста.
/// </summary>
public sealed class TestDetail
{
    /// <summary> Полное название теста. </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary> Имя файла спецификации. </summary>
    public string SpecFile { get; set; } = string.Empty;

    /// <summary> Результат выполнения теста ("passed", "failed", "timedOut", "skipped" и др.). </summary>
    public string Status { get; set; } = string.Empty;

    /// <summary> Время выполнения теста в миллисекундах. </summary>
    public long DurationMs { get; set; }

    /// <summary> Сообщение об ошибке (если тест провален). </summary>
    public string? ErrorMessage { get; set; }

    /// <summary> Стек-трейс ошибки (если тест провален). </summary>
    public string? ErrorStack { get; set; }

    /// <summary> Сообщения из терминала (stdout / stderr) при выполнении теста. </summary>
    public string? TerminalOutput { get; set; }
}

/// <summary>
/// Рекомендация по исправлению найденной ошибки или оптимизации слабого места в приложении.
/// </summary>
public sealed class RecommendationItem
{
    /// <summary> Заголовок ошибки или слабого места. </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary> Описание проблемы и контекст её возникновения. </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary> Конкретные рекомендации по исправлению и улучшению. </summary>
    public string Recommendation { get; set; } = string.Empty;
}
