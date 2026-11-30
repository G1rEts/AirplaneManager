using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using AirplaneManager.Multithreading;
using AirplaneManager.Tests;
using log4net;
using log4net.Config;

namespace AirplaneManager
{
    // Точка входа в приложение
    internal static class Program
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(Program));

        // Главный метод запуска формы приложения или модульных тестов
        [STAThread]
        static int Main(string[] args)
        {
            // Загружаем конфигурацию log4net при старте
            string configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "log4net.config");
            var configFile = File.Exists(configPath) ? new FileInfo(configPath) : new FileInfo("log4net.config");
            var repo = LogManager.GetRepository(Assembly.GetEntryAssembly() ?? typeof(Program).Assembly);
            XmlConfigurator.Configure(repo, configFile);

            // Перехват критических необработанных исключений UI и фоновых потоков
            Application.ThreadException += (sender, eventArgs) =>
            {
                log.Fatal("Необработанное исключение в потоке интерфейса", eventArgs.Exception);
            };
            AppDomain.CurrentDomain.UnhandledException += (sender, eventArgs) =>
            {
                log.Fatal("Критическая ошибка домена приложения", eventArgs.ExceptionObject as Exception);
            };

            log.Info("Запуск приложения AirplaneManager");

            // Переключатель режима работы:
            // "threads" — запуск многопоточного перемножения матриц
            // "test"    — запуск модульных тестов в отдельном окне консоли
            // ""        — запуск графического интерфейса
            string mode = "";

            bool isThreadsMode = mode.Equals("threads", StringComparison.OrdinalIgnoreCase) ||
                                 (args != null && args.Any(a => a.Equals("threads", StringComparison.OrdinalIgnoreCase)));

            if (isThreadsMode)
            {
                log.Info("Запуск модуля многопоточного перемножения матриц");
                int threadsResult = MultithreadingRunner.Run(matrixSize: 5, threadCount: 5);
                log.Info($"Завершение модуля многопоточности с кодом: {threadsResult}");
                return threadsResult;
            }

            bool isTestMode = mode.Equals("test", StringComparison.OrdinalIgnoreCase) ||
                              (args != null && args.Any(a => a.Equals("test", StringComparison.OrdinalIgnoreCase)));

            if (isTestMode)
            {
                log.Info("Запуск модульных тестов приложения");
                int testResult = TestRunner.RunAll();
                log.Info($"Завершение выполнения тестов с кодом: {testResult}");
                return testResult;
            }

            // Стандартный запуск графического интерфейса пользователя
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());

            log.Info("Завершение работы приложения AirplaneManager");
            return 0;
        }
    }
}
