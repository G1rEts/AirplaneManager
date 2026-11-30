using System;

namespace AirplaneManager.Multithreading
{
    // Двумерная целочисленная матрица и базовые операции над ней
    public class Matrix
    {
        private readonly int[,] _data;

        public int Rows { get; }
        public int Cols { get; }

        public Matrix(int rows, int cols)
        {
            if (rows <= 0 || cols <= 0)
                throw new ArgumentException("Размеры матрицы должны быть положительными.");

            Rows = rows;
            Cols = cols;
            _data = new int[rows, cols];
        }

        public int this[int row, int col]
        {
            get => _data[row, col];
            set => _data[row, col] = value;
        }

        // Создание матрицы заданного размера со случайными целыми числами
        public static Matrix CreateRandom(int rows, int cols, int minValue = 1, int maxValue = 9, int? seed = null)
        {
            var random = seed.HasValue ? new Random(seed.Value) : Random.Shared;
            var matrix = new Matrix(rows, cols);

            for (int i = 0; i < rows; i++)
            {
                for (int j = 0; j < cols; j++)
                {
                    matrix[i, j] = random.Next(minValue, maxValue + 1);
                }
            }

            return matrix;
        }

        // Однопоточное перемножение для проверки корректности многопоточного результата
        public static Matrix MultiplySequential(Matrix a, Matrix b)
        {
            if (a.Cols != b.Rows)
                throw new InvalidOperationException("Число столбцов A должно совпадать с числом строк B.");

            var result = new Matrix(a.Rows, b.Cols);
            for (int i = 0; i < a.Rows; i++)
            {
                for (int j = 0; j < b.Cols; j++)
                {
                    int sum = 0;
                    for (int k = 0; k < a.Cols; k++)
                    {
                        sum += a[i, k] * b[k, j];
                    }
                    result[i, j] = sum;
                }
            }
            return result;
        }

        // Поэлементное сравнение с другой матрицей
        public bool EqualsMatrix(Matrix? other)
        {
            if (other == null || Rows != other.Rows || Cols != other.Cols)
                return false;

            for (int i = 0; i < Rows; i++)
            {
                for (int j = 0; j < Cols; j++)
                {
                    if (_data[i, j] != other[i, j])
                        return false;
                }
            }
            return true;
        }

        // Вывод матрицы в консоль
        public void Print(string title)
        {
            Console.WriteLine($"=== {title} ({Rows}x{Cols}) ===");
            for (int i = 0; i < Rows; i++)
            {
                Console.Write("  [");
                for (int j = 0; j < Cols; j++)
                {
                    Console.Write($"{_data[i, j],4}");
                    if (j < Cols - 1)
                        Console.Write(" ");
                }
                Console.WriteLine(" ]");
            }
            Console.WriteLine();
        }
    }
}
