using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace TestAutomationShell;

public enum LiveTestStatus
{
    Pending,
    Running,
    Passed,
    Failed,
    Skipped
}

public sealed class LiveTestItem : INotifyPropertyChanged
{
    private LiveTestStatus _status = LiveTestStatus.Pending;
    private long _durationMs;
    private string? _errorMessage;
    private string? _errorStack;

    public string Name { get; init; } = "";
    public string SpecFile { get; init; } = "";

    public LiveTestStatus Status
    {
        get => _status;
        set
        {
            if (_status == value) return;
            _status = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(StatusColor));
            OnPropertyChanged(nameof(StatusGlyph));
            OnPropertyChanged(nameof(StatusLabel));
            OnPropertyChanged(nameof(ResultBackground));
            OnPropertyChanged(nameof(ResultForeground));
        }
    }

    public long DurationMs
    {
        get => _durationMs;
        set
        {
            if (_durationMs == value) return;
            _durationMs = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(DurationString));
        }
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        set
        {
            if (_errorMessage == value) return;
            _errorMessage = value;
            OnPropertyChanged();
        }
    }

    public string? ErrorStack
    {
        get => _errorStack;
        set
        {
            if (_errorStack == value) return;
            _errorStack = value;
            OnPropertyChanged();
        }
    }

    public string DurationString => _durationMs > 0 ? $"{_durationMs / 1000.0:F1} с" : "—";

    public string StatusLabel => _status switch
    {
        LiveTestStatus.Pending => "В очереди",
        LiveTestStatus.Running => "Выполняется",
        LiveTestStatus.Passed => "Успешен",
        LiveTestStatus.Failed => "Провален",
        LiveTestStatus.Skipped => "Пропущен",
        _ => "Неизвестно"
    };

    public string StatusGlyph => _status switch
    {
        LiveTestStatus.Pending => "○",
        LiveTestStatus.Running => "⏳",
        LiveTestStatus.Passed => "✓",
        LiveTestStatus.Failed => "✗",
        LiveTestStatus.Skipped => "⊖",
        _ => "?"
    };

    public Brush StatusColor => _status switch
    {
        LiveTestStatus.Pending => Brushes.DarkGray,
        LiveTestStatus.Running => new SolidColorBrush(Color.FromRgb(59, 130, 246)), // Blue
        LiveTestStatus.Passed => new SolidColorBrush(Color.FromRgb(22, 163, 74)), // Green
        LiveTestStatus.Failed => new SolidColorBrush(Color.FromRgb(220, 38, 38)), // Red
        LiveTestStatus.Skipped => Brushes.Gray,
        _ => Brushes.Black
    };

    public Brush ResultBackground => _status switch
    {
        LiveTestStatus.Pending => new SolidColorBrush(Color.FromRgb(243, 244, 246)),
        LiveTestStatus.Running => new SolidColorBrush(Color.FromRgb(239, 246, 255)),
        LiveTestStatus.Passed => new SolidColorBrush(Color.FromRgb(220, 252, 231)),
        LiveTestStatus.Failed => new SolidColorBrush(Color.FromRgb(254, 226, 226)),
        LiveTestStatus.Skipped => new SolidColorBrush(Color.FromRgb(243, 244, 246)),
        _ => Brushes.Transparent
    };

    public Brush ResultForeground => _status switch
    {
        LiveTestStatus.Pending => new SolidColorBrush(Color.FromRgb(107, 114, 128)),
        LiveTestStatus.Running => new SolidColorBrush(Color.FromRgb(30, 64, 175)),
        LiveTestStatus.Passed => new SolidColorBrush(Color.FromRgb(22, 101, 52)),
        LiveTestStatus.Failed => new SolidColorBrush(Color.FromRgb(153, 27, 27)),
        LiveTestStatus.Skipped => new SolidColorBrush(Color.FromRgb(55, 65, 81)),
        _ => Brushes.Black
    };

    private List<RecommendationItem>? _recommendations;
    public List<RecommendationItem> Recommendations
    {
        get
        {
            if (_recommendations == null)
            {
                _recommendations = GenerateRecommendationsForThisTest();
            }
            return _recommendations;
        }
    }

    public void InvalidateRecommendations()
    {
        _recommendations = null;
        OnPropertyChanged(nameof(Recommendations));
    }

    private List<RecommendationItem> GenerateRecommendationsForThisTest()
    {
        var list = new List<RecommendationItem>();
        if (_status == LiveTestStatus.Passed && _durationMs > 8000)
        {
            list.Add(new RecommendationItem
            {
                Title = "Медленное выполнение теста (Слабое место)",
                Description = $"Тест '{Name}' выполнялся слишком долго: {_durationMs / 1000.0:F1} сек. Это может указывать на низкую скорость загрузки элементов страницы или тяжелые бэкенд-операции.",
                Recommendation = "1. Оптимизируйте скорость загрузки страницы и API на стороне приложения.\n2. Проверьте селекторы в автотесте: неоптимальные селекторы (например, длинные XPath без ID) заставляют браузер пересчитывать всё дерево DOM.\n3. Избегайте фиксированных задержек (await page.waitForTimeout())."
            });
        }
        else if (_status == LiveTestStatus.Failed)
        {
            var errText = (ErrorMessage ?? "") + " " + (ErrorStack ?? "");
            if (errText.Contains("timeout", StringComparison.OrdinalIgnoreCase) || 
                errText.Contains("exceeded", StringComparison.OrdinalIgnoreCase) ||
                errText.Contains("waiting for", StringComparison.OrdinalIgnoreCase))
            {
                list.Add(new RecommendationItem
                {
                    Title = $"Таймаут ожидания элемента в '{Name}'",
                    Description = $"Тест ожидал появления элемента на странице и завершился по таймауту. Файл: {SpecFile}.",
                    Recommendation = "1. Убедитесь, что страница успевает загрузить контент. Оптимизируйте скорость бэкенд-запросов приложения.\n2. В автотестах используйте явные ожидания: await locator.waitFor({ state: 'visible' }) перед взаимодействием.\n3. Если элемент загружается заведомо долго, увеличьте локальный таймаут (timeout) в коде теста для этого действия."
                });
            }
            else if (errText.Contains("click", StringComparison.OrdinalIgnoreCase) || 
                     errText.Contains("obscured", StringComparison.OrdinalIgnoreCase) || 
                     errText.Contains("intercepted", StringComparison.OrdinalIgnoreCase) ||
                     errText.Contains("visible", StringComparison.OrdinalIgnoreCase) ||
                     errText.Contains("Target closed", StringComparison.OrdinalIgnoreCase))
            {
                list.Add(new RecommendationItem
                {
                    Title = $"Элемент не кликабелен / скрыт в '{Name}'",
                    Description = $"Playwright не смог совершить клик, так как элемент был скрыт другим элементом, либо исчез из DOM. Файл: {SpecFile}.",
                    Recommendation = "1. Проверьте, не перекрывают ли кнопку всплывающие баннеры, лоадеры (spinners) или другие UI-элементы.\n2. Добавьте в тест шаг ожидания скрытия лоадера перед кликом.\n3. Перед действием вызовите прокрутку: await locator.scrollIntoViewIfNeeded().\n4. Как временное решение можно использовать принудительный клик: await locator.click({ force: true })."
                });
            }
            else if (Name.Contains("console", StringComparison.OrdinalIgnoreCase) || errText.Contains("console", StringComparison.OrdinalIgnoreCase))
            {
                list.Add(new RecommendationItem
                {
                    Title = "Критическая ошибка JS в консоли браузера",
                    Description = $"Во время теста '{Name}' зафиксированы необработанные ошибки (Uncaught Exception) или сетевые ошибки в консоли браузера.",
                    Recommendation = "1. Передайте стек-трейс ошибки фронтенд-разработчикам.\n2. Проверьте, нет ли обращений к свойствам неопределенных объектов (например, TypeError: Cannot read properties of undefined).\n3. Убедитесь, что все статические ресурсы (JS, CSS, изображения) и API-запросы возвращают код 200, а не 404 или 500."
                });
            }
            else if (Name.Contains("responsive", StringComparison.OrdinalIgnoreCase) || SpecFile.Contains("responsive", StringComparison.OrdinalIgnoreCase))
            {
                list.Add(new RecommendationItem
                {
                    Title = "Нарушение адаптивной верстки (Responsive)",
                    Description = $"Тест '{Name}' упал при проверке отображения элементов на мобильном разрешении.",
                    Recommendation = "1. Проверьте CSS стили разметки. Убедитесь, что элементы не перекрывают друг друга при сужении экрана.\n2. Пропишите корректные правила в CSS Media Queries для адаптации сетки сайта под малые viewport'ы.\n3. Убедитесь, что бургер-меню корректно открывается и кликабельно на мобильных разрешениях."
                });
            }
            else if (errText.Contains("expect", StringComparison.OrdinalIgnoreCase) || 
                     errText.Contains("received", StringComparison.OrdinalIgnoreCase) ||
                     errText.Contains("to be", StringComparison.OrdinalIgnoreCase))
            {
                list.Add(new RecommendationItem
                {
                    Title = $"Несовпадение ожиданий (Assertion Failure) в '{Name}'",
                    Description = $"Фактическое состояние приложения не соответствует проверке в тесте. Файл: {SpecFile}.",
                    Recommendation = "1. Если приложение работает корректно, но изменились тексты/дизайн, обновите селекторы или ожидаемые значения (expect) в автотесте.\n2. Если поведение ошибочно, передайте баг-репорт разработчикам с описанием шагов воспроизведения."
                });
            }
            else
            {
                list.Add(new RecommendationItem
                {
                    Title = $"Ошибка выполнения теста '{Name}'",
                    Description = $"Тест завершился с ошибкой: {ErrorMessage ?? "Неизвестная ошибка"}",
                    Recommendation = "1. Проверьте стабильность тестового окружения (сеть, база данных, доступность API).\n2. Убедитесь, что в тесте используются корректные тестовые данные (логины, пароли, ключи)."
                });
            }
        }
        else if (_status == LiveTestStatus.Passed)
        {
            list.Add(new RecommendationItem
            {
                Title = "Тест успешно пройден!",
                Description = "В ходе выполнения проверки явных ошибок в приложении не обнаружено.",
                Recommendation = "1. Рекомендуется расширить тестовое покрытие: добавить негативные тесты и тесты на граничные значения.\n2. Внедрите регулярный запуск тестов по расписанию в вашей системе сборки (CI/CD) для своевременного обнаружения регрессии."
            });
        }
        
        return list;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
