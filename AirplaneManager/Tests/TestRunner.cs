using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using NUnit.Framework;

namespace AirplaneManager.Tests
{
    // Модуль обнаружения и консольного запуска модульных тестов
    public static class TestRunner
    {
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool AttachConsole(int dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool AllocConsole();

        // Подключение к консоли текущего терминала с настройкой UTF-8 кодировки
        public static void InitConsole()
        {
            if (!AttachConsole(-1))
            {
                AllocConsole();
            }

            Console.OutputEncoding = Encoding.UTF8;
            var stdOut = new StreamWriter(Console.OpenStandardOutput(), Encoding.UTF8) { AutoFlush = true };
            Console.SetOut(stdOut);
            var stdErr = new StreamWriter(Console.OpenStandardError(), Encoding.UTF8) { AutoFlush = true };
            Console.SetError(stdErr);
        }

        // Запуск всех тестов сборки и вывод структурированного отчета
        public static int RunAll()
        {
            InitConsole();

            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("==================================================");
            Console.WriteLine("          ЗАПУСК МОДУЛЬНЫХ ТЕСТОВ (LAB 8)         ");
            Console.WriteLine("==================================================");
            Console.ResetColor();

            var assembly = Assembly.GetExecutingAssembly();
            var testClasses = new List<Type>();

            foreach (var type in assembly.GetTypes())
            {
                if (type.GetCustomAttribute<TestFixtureAttribute>() != null ||
                    (type.Name.EndsWith("Tests", StringComparison.OrdinalIgnoreCase) && type.Namespace == typeof(TestRunner).Namespace))
                {
                    testClasses.Add(type);
                }
            }

            int totalTests = 0;
            int passedTests = 0;
            int failedTests = 0;
            var stopwatch = Stopwatch.StartNew();

            foreach (var testClass in testClasses)
            {
                Console.WriteLine();
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"[Набор тестов: {testClass.Name}]");
                Console.ResetColor();

                var testMethods = new List<MethodInfo>();
                MethodInfo? setUpMethod = null;
                MethodInfo? tearDownMethod = null;

                foreach (var method in testClass.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static))
                {
                    if (method.GetCustomAttribute<SetUpAttribute>() != null)
                        setUpMethod = method;

                    if (method.GetCustomAttribute<TearDownAttribute>() != null)
                        tearDownMethod = method;

                    if (method.GetCustomAttribute<TestAttribute>() != null)
                        testMethods.Add(method);
                }

                object? instance = null;
                if (!testClass.IsAbstract && !testClass.IsSealed)
                {
                    try
                    {
                        instance = Activator.CreateInstance(testClass);
                    }
                    catch (Exception ex)
                    {
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.WriteLine($"  Ошибка создания экземпляра класса {testClass.Name}: {ex.Message}");
                        Console.ResetColor();
                        continue;
                    }
                }

                foreach (var method in testMethods)
                {
                    totalTests++;
                    Console.Write($"  • {method.Name} ... ");

                    try
                    {
                        if (setUpMethod != null)
                            setUpMethod.Invoke(instance, null);

                        method.Invoke(instance, null);

                        if (tearDownMethod != null)
                            tearDownMethod.Invoke(instance, null);

                        passedTests++;
                        Console.ForegroundColor = ConsoleColor.Green;
                        Console.WriteLine("PASSED");
                        Console.ResetColor();
                    }
                    catch (TargetInvocationException tie)
                    {
                        failedTests++;
                        var actualEx = tie.InnerException ?? tie;

                        if (tearDownMethod != null)
                        {
                            try { tearDownMethod.Invoke(instance, null); } catch { }
                        }

                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.WriteLine("FAILED");
                        Console.WriteLine($"      Причина: {actualEx.GetType().Name}: {actualEx.Message}");
                        Console.ResetColor();
                    }
                    catch (Exception ex)
                    {
                        failedTests++;
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.WriteLine("FAILED");
                        Console.WriteLine($"      Причина: {ex.GetType().Name}: {ex.Message}");
                        Console.ResetColor();
                    }
                }
            }

            stopwatch.Stop();

            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("--------------------------------------------------");
            Console.WriteLine($"Всего тестов:     {totalTests}");
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"Успешно пройдено: {passedTests}");
            if (failedTests > 0)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"Провалено:        {failedTests}");
            }
            Console.ResetColor();
            Console.WriteLine($"Время выполнения: {stopwatch.ElapsedMilliseconds} мс");
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("==================================================");
            Console.ResetColor();
            Console.WriteLine();

            if (!Console.IsInputRedirected)
            {
                Console.WriteLine("Нажмите любую клавишу для закрытия окна...");
                Console.ReadKey();
            }

            return failedTests == 0 ? 0 : 1;
        }
    }
}
