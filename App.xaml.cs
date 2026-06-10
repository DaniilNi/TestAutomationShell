using System.Configuration;
using System.Data;
using System.Windows;

namespace TestAutomationShell;

/// <summary>
/// Логика взаимодействия для класса приложения App.xaml.
/// Управляет жизненным циклом всего приложения.
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Если в папке с программой есть портативная версия Node.js, добавляем её в PATH
        var nodePath = System.IO.Path.Combine(System.AppContext.BaseDirectory, "Node");
        if (System.IO.Directory.Exists(nodePath))
        {
            var currentPath = System.Environment.GetEnvironmentVariable("PATH") ?? "";
            System.Environment.SetEnvironmentVariable("PATH", nodePath + ";" + currentPath);
        }

        // Заставляем Playwright искать скачанные браузеры локально (в node_modules/playwright-core/.local-browsers),
        // чтобы они могли поставляться в архиве с приложением без установки
        System.Environment.SetEnvironmentVariable("PLAYWRIGHT_BROWSERS_PATH", "0");
    }
}

