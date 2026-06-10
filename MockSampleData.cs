namespace TestAutomationShell;

/// <summary>
/// Статический класс, содержащий демонстрационные (моковые) данные для наполнения интерфейса.
/// </summary>
internal static class MockSampleData
{
    /// <summary>
    /// Список готовых автотестов в библиотеке тестов.
    /// </summary>
    internal static readonly IReadOnlyList<LibraryTestRow> LibraryTests =
    [
        new() { Name = "ChangeViewOptionForGlobalFilter", Module = "UI.Список", Type = "Регрессия", Author = "И. Петров" },
        new() { Name = "ExportReportToXlsx_ValidatesHeaders", Module = "Отчёты", Type = "Smoke", Author = "М. Сидорова" },
        new() { Name = "LoginWithSso_RedirectsToHome", Module = "Авторизация", Type = "Интеграция", Author = "А. Ким" },
        new() { Name = "ScheduleRecalculation_WhenQueueFull", Module = "Планировщик", Type = "Нагрузка", Author = "И. Петров" },
        new() { Name = "ImportEmployees_DuplicateRowsSkipped", Module = "Импорт", Type = "Регрессия", Author = "Е. Орлов" },
        new() { Name = "PermissionsMatrix_ReadOnlyRole", Module = "Безопасность", Type = "Smoke", Author = "М. Сидорова" },
    ];

    /// <summary>
    /// Список тестов, доступных для запуска.
    /// </summary>
    internal static readonly IReadOnlyList<RunTestItem> RunTests =
    [
        new() { Name = "ChangeViewOptionForGlobalFilter", Module = "UI.Список" },
        new() { Name = "ExportReportToXlsx_ValidatesHeaders", Module = "Отчёты" },
        new() { Name = "LoginWithSso_RedirectsToHome", Module = "Авторизация" },
        new() { Name = "ScheduleRecalculation_WhenQueueFull", Module = "Планировщик" },
    ];

    /// <summary>
    /// Текстовый демонстрационный лог выполнения прогона для страницы истории.
    /// </summary>
    internal static string HistoryRunLog => string.Join(Environment.NewLine,
        "[2026-05-14 10:22:01] INFO  Запуск #1842 инициирован пользователем dn@corp.local",
        "[2026-05-14 10:22:02] INFO  Агент desktop-eu-03 принял задание (очередь: 2)",
        "[2026-05-14 10:22:05] INFO  Сборка приложения: WFM.Client 3.12.408",
        "[2026-05-14 10:22:18] OK    ChangeViewOptionForGlobalFilter — passed (12.4s)",
        "[2026-05-14 10:22:31] OK    ExportReportToXlsx_ValidatesHeaders — passed (8.1s)",
        "[2026-05-14 10:22:44] FAIL  LoginWithSso_RedirectsToHome — timeout waiting for redirect (30.0s)",
        "[2026-05-14 10:22:44] WARN  Прогон помечен как частично успешный (2 passed, 1 failed)",
        "[2026-05-14 10:22:45] INFO  Артефакты: logs\\1842.zip, screenshots\\sso-timeout.png",
        "[2026-05-14 10:22:46] INFO  Запуск #1842 завершён, длительность 00:00:44");

    /// <summary>
    /// Текстовый демонстрационный лог изменений конфигурации (Audit log).
    /// </summary>
    internal static string AuditLog => string.Join(Environment.NewLine,
        "[2026-05-14 09:58:12] AUDIT user=dn@corp.local action=test.update id=tc-8841",
        "[2026-05-14 09:58:12] AUDIT diff=steps: +2 / expected: +1",
        "[2026-05-14 10:01:03] AUDIT user=admin@corp.local action=app.import version=3.12.408",
        "[2026-05-14 10:01:04] AUDIT checksum=sha256:9f3c…e21a path=\\\\share\\builds\\wfm-3.12.408.msi",
        "[2026-05-14 10:05:40] AUDIT user=dn@corp.local action=config.update scope=notifications",
        "[2026-05-14 10:05:40] AUDIT diff=emailAlerts: false -> true",
        "[2026-05-14 10:12:09] AUDIT user=svc-runner action=token.rotate agent=desktop-eu-03");
}
