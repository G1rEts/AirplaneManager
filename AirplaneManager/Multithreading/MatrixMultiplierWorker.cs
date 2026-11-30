using System;
using System.Text;
using System.Threading;

namespace AirplaneManager.Multithreading
{
    // Исполнитель для отдельного потока: вычисляет диапазон строк [StartRow, EndRow) матрицы C = A * B
    public class MatrixMultiplierWorker
    {
        private readonly Matrix _a;
        private readonly Matrix _b;
        private readonly Matrix _c;
        private readonly object _consoleLock;
        private readonly int _delayMs;

        public string WorkerName { get; }
        public int StartRow { get; }
        public int EndRow { get; }

        public MatrixMultiplierWorker(
            string workerName,
            Matrix a,
            Matrix b,
            Matrix c,
            int startRow,
            int endRow,
            object consoleLock,
            int delayMs = 40)
        {
            WorkerName = workerName;
            _a = a;
            _b = b;
            _c = c;
            StartRow = startRow;
            EndRow = endRow;
            _consoleLock = consoleLock;
            _delayMs = delayMs;
        }

        // Точка входа рабочего потока
        public void Execute()
        {
            int managedId = Thread.CurrentThread.ManagedThreadId;

            LogSynchronized(
                $"[{WorkerName} | Thread #{managedId}] Старт. Диапазон строк: {StartRow}..{EndRow - 1}");

            for (int i = StartRow; i < EndRow; i++)
            {
                var rowPreview = new StringBuilder();

                for (int j = 0; j < _b.Cols; j++)
                {
                    int sum = 0;
                    for (int k = 0; k < _a.Cols; k++)
                    {
                        sum += _a[i, k] * _b[k, j];
                    }

                    _c[i, j] = sum;
                    rowPreview.Append($"{sum,4}");
                }

                if (_delayMs > 0)
                {
                    Thread.Sleep(_delayMs);
                }

                LogSynchronized(
                    $"[{WorkerName} | Thread #{managedId}] Вычислил строку {i}: [{rowPreview} ]");
            }

            LogSynchronized(
                $"[{WorkerName} | Thread #{managedId}] Завершил работу.");
        }

        private void LogSynchronized(string message)
        {
            lock (_consoleLock)
            {
                Console.WriteLine($"{DateTime.Now:HH:mm:ss.fff} | {message}");
            }
        }
    }
}
