using System;
using System.Linq;
using System.Windows.Forms;
using AirplaneManager.Tests;

namespace AirplaneManager
{
    // Точка входа в приложение
    internal static class Program
    {
        // Главный метод запуска формы приложения или модульных тестов
        [STAThread]
        static int Main(string[] args)
        {
            // Режим запуска модульных тестов при передаче аргумента "test"
            if (args != null && args.Any(a => a.Equals("test", StringComparison.OrdinalIgnoreCase)))
            {
                return TestRunner.RunAll();
            }

            // Стандартный запуск графического интерфейса пользователя
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
            return 0;
        }
    }
}
