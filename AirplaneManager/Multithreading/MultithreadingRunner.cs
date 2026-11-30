using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace AirplaneManager.Multithreading
{
    // Модуль запуска многопоточного перемножения матриц 5x5
    public static class MultithreadingRunner
    {
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool AttachConsole(int dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool AllocConsole();

        // Подключение к консоли текущего терминала с настройкой UTF-8 кодировки
        private static void InitConsole()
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

        // Запуск вычислений и вывод результатов в консоль
        public static int Run(int matrixSize = 5, int threadCount = 5)
        {
            InitConsole();

            Console.WriteLine("============================================================");
            Console.WriteLine("  ЛАБОРАТОРНАЯ РАБОТА: МНОГОПОТОЧНОЕ ПЕРЕМНОЖЕНИЕ МАТРИЦ");
            Console.WriteLine("============================================================\n");

            if (threadCount <= 0)
                threadCount = 1;
            if (threadCount > matrixSize)
                threadCount = matrixSize;

            Matrix matrixA = Matrix.CreateRandom(matrixSize, matrixSize, 1, 9);
            Matrix matrixB = Matrix.CreateRandom(matrixSize, matrixSize, 1, 9);
            Matrix matrixC = new Matrix(matrixSize, matrixSize);

            matrixA.Print("Исходная матрица A");
            matrixB.Print("Исходная матрица B");

            object consoleLock = new object();

            var threads = new List<Thread>(threadCount);
            int baseRowsPerThread = matrixSize / threadCount;
            int extraRows = matrixSize % threadCount;
            int currentRow = 0;

            Console.WriteLine($"--- Запуск вычислений в {threadCount} параллельных потоках ---\n");
            var stopwatch = Stopwatch.StartNew();

            for (int t = 0; t < threadCount; t++)
            {
                int rowsForThisThread = baseRowsPerThread + (t < extraRows ? 1 : 0);
                int startRow = currentRow;
                int endRow = startRow + rowsForThisThread;
                currentRow = endRow;

                var worker = new MatrixMultiplierWorker(
                    workerName: $"Worker-{t + 1}",
                    a: matrixA,
                    b: matrixB,
                    c: matrixC,
                    startRow: startRow,
                    endRow: endRow,
                    consoleLock: consoleLock,
                    delayMs: 50);

                var thread = new Thread(worker.Execute)
                {
                    Name = worker.WorkerName,
                    IsBackground = true
                };

                threads.Add(thread);
                thread.Start();
            }

            foreach (Thread thread in threads)
            {
                thread.Join();
            }

            stopwatch.Stop();
            Console.WriteLine($"\n--- Все рабочие потоки завершены за {stopwatch.ElapsedMilliseconds} мс ---\n");

            matrixC.Print("Итоговая матрица C = A * B");

            Matrix expected = Matrix.MultiplySequential(matrixA, matrixB);
            bool isValid = matrixC.EqualsMatrix(expected);
            Console.WriteLine($"Проверка корректности (сравнение с однопоточным расчетом): {(isValid ? "УСПЕШНО" : "ОШИБКА")}");

            if (!Console.IsInputRedirected)
            {
                Console.WriteLine("\nНажмите любую клавишу для закрытия окна...");
                Console.ReadKey();
            }

            return isValid ? 0 : 1;
        }
    }
}
