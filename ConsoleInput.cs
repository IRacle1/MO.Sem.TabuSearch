using System.Globalization;

namespace TabuSearch;

internal static class ConsoleInput
{
    public static SearchSettings ReadSettings(int dimension)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(dimension);

        while (true)
        {
            var lowerBounds = new double[dimension];
            var upperBounds = new double[dimension];
            var startPoint = new double[dimension];

            Console.WriteLine("Введите параметры поиска. Дробные числа — через точку или запятую.");
            Console.WriteLine("Каждый диапазон делится на одинаковое число частей.");
            Console.WriteLine("Начальная координата округляется до ближайшего узла сетки.");
            int gridDivisions = ReadInt("Количество разбиений сетки (> 0): ", 1);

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
                startPoint, gridDivisions, maxIterations, tabuTenure);
            try
            {
                GridTabuSearch.ValidateSettings(settings, out _);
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
            if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) && double.IsFinite(value))
                return value;
            Console.WriteLine("Введите конечное число, например -4 или 0,5.");
        }
    }

    private static int ReadInt(string prompt, int minimum)
    {
        while (true)
        {
            if (int.TryParse(ReadLine(prompt), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) && value >= minimum)
                return value;
            Console.WriteLine($"Введите целое число не меньше {minimum}.");
        }
    }

    public static int ReadInt(string prompt)
    {
        while (true)
        {
            if (int.TryParse(ReadLine(prompt), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
                return value;
            Console.WriteLine($"Введите целое число.");
        }
    }

    private static string ReadLine(string prompt)
    {
        Console.Write(prompt);
        return Console.ReadLine() ?? throw new InvalidOperationException("Ввод завершён.");
    }
}
