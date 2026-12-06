using System.Globalization;

namespace TabuSearchApp;

// Чтение параметров поиска из консоли. Вычисления здесь не выполняются.
internal static class ConsoleInput
{
    public static SearchSettings ReadSettings(int dimension)
    {
        if (dimension <= 0)
            throw new ArgumentOutOfRangeException(nameof(dimension));

        while (true)
        {
            var lowerBounds = new double[dimension];
            var upperBounds = new double[dimension];
            var startPoint = new double[dimension];

            Console.WriteLine("Введите параметры поиска. Дробные числа — через точку или запятую.");
            Console.WriteLine("Границы и начальные координаты должны лежать на общей сетке с шагом h.");
            double step;
            do
            {
                step = ReadDouble("Шаг h (> 0): ");
                if (step <= 0)
                    Console.WriteLine("Шаг должен быть больше нуля.");
            }
            while (step <= 0);

            for (int i = 0; i < dimension; i++)
            {
                Console.WriteLine($"\nПеременная x{i + 1}:");
                lowerBounds[i] = ReadDouble("  Нижняя граница: ");
                do
                {
                    upperBounds[i] = ReadDouble("  Верхняя граница: ");
                    if (upperBounds[i] <= lowerBounds[i])
                        Console.WriteLine("  Верхняя граница должна быть больше нижней.");
                }
                while (upperBounds[i] <= lowerBounds[i]);

                do
                {
                    startPoint[i] = ReadDouble("  Начальная координата: ");
                    if (startPoint[i] < lowerBounds[i] || startPoint[i] > upperBounds[i])
                        Console.WriteLine("  Начальная координата должна находиться внутри границ.");
                }
                while (startPoint[i] < lowerBounds[i] || startPoint[i] > upperBounds[i]);
            }

            Console.WriteLine();
            int maxIterations = ReadInt("Количество итераций (> 0): ", 1);
            int tabuTenure = ReadInt("Срок запрета (>= 0): ", 0);
            var settings = new SearchSettings(lowerBounds, upperBounds,
                startPoint, step, maxIterations, tabuTenure);

            // Используем ту же проверку, что и при запуске алгоритма.
            // Это исключает расхождение требований консоли и самого метода.
            try
            {
                TabuSearch.ValidateSettings(settings, out _, out _);
                return settings;
            }
            catch (ArgumentException ex)
            {
                Console.WriteLine($"\nНекорректные параметры: {ex.Message}");
                Console.WriteLine("Повторите ввод параметров.\n");
            }
        }
    }

    private static double ReadDouble(string prompt)
    {
        while (true)
        {
            string text = ReadLine(prompt).Trim().Replace(',', '.');
            if (double.TryParse(text, NumberStyles.Float,
                    CultureInfo.InvariantCulture, out double value) && double.IsFinite(value))
                return value;
            Console.WriteLine("Введите конечное число, например -4 или 0,5.");
        }
    }

    private static int ReadInt(string prompt, int minimum)
    {
        while (true)
        {
            if (int.TryParse(ReadLine(prompt), NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out int value) && value >= minimum)
                return value;
            Console.WriteLine($"Введите целое число не меньше {minimum}.");
        }
    }

    private static string ReadLine(string prompt)
    {
        Console.Write(prompt);
        // Завершение входного потока (например, Ctrl+Z в Windows) не вызывает вечный цикл.
        return Console.ReadLine() ?? throw new InvalidOperationException("Ввод завершён.");
    }
}
