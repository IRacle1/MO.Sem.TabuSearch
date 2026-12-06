using System.Globalization;
using System.Text;

namespace TabuSearchApp;

internal static class Program
{
    private static int Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

        try
        {
            // При выборе другой функции измените ссылку, название и число переменных.
            // Demo — временный демонстрационный пример.
            Func<double[], double> objective = ObjectiveFunctions.Demo;
            string functionName = "f(x) = (x^2 - 4)^2 + x";
            const int dimension = 1;

            Console.WriteLine("ТАБУ-ПОИСК. МИНИМИЗАЦИЯ ФУНКЦИИ");
            Console.WriteLine($"Функция: {functionName}");
            Console.WriteLine($"Количество переменных: {dimension}\n");
            SearchSettings settings = ConsoleInput.ReadSettings(dimension);

            PrintSettings(settings, functionName);
            SearchResult result = TabuSearch.Optimize(objective, settings,
                PrintIteration);
            PrintResult(result);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Ошибка: {ex.Message}");
            return 1;
        }
    }

    private static void PrintSettings(SearchSettings settings, string functionName)
    {
        Console.WriteLine("\nПАРАМЕТРЫ ПОИСКА");
        Console.WriteLine($"Функция: {functionName}");
        Console.WriteLine($"Нижние границы: {FormatPoint(settings.LowerBounds)}");
        Console.WriteLine($"Верхние границы: {FormatPoint(settings.UpperBounds)}");
        Console.WriteLine($"Начальная точка: {FormatPoint(settings.StartPoint)}");
        Console.WriteLine($"Шаг: {Format(settings.Step)}; итераций: {settings.MaxIterations}; " +
                          $"срок табу: {settings.TabuTenure}");
        Console.WriteLine();
    }

    private static void PrintIteration(IterationInfo info)
    {
        Console.WriteLine($"{info.Number,3}. {FormatPoint(info.PreviousPoint)} -> " +
                          $"{FormatPoint(info.Selected.Point)}; " +
                          $"f = {Format(info.Selected.Value)}; лучший f = {Format(info.BestValue)}" +
                          (info.Selected.Value > info.PreviousValue ? " [ухудшение]" : "") +
                          (info.Selected.Aspiration ? " [аспирация]" : "") +
                          (info.UsedFallback ? " [ослабление табу]" : ""));

        // Соседи и запреты для разбора итерации.
        Console.WriteLine($"     Предыдущее значение: {Format(info.PreviousValue)}");
        foreach (Candidate candidate in info.Candidates)
        {
            string status = candidate.Aspiration ? "аспирация" :
                candidate.IsTabu ? $"табу до итерации {candidate.TabuUntil}" : "разрешён";
            string selected = object.ReferenceEquals(candidate, info.Selected) ? "  <-- выбран" : "";
            Console.WriteLine($"     x{candidate.Variable + 1}: {FormatPoint(candidate.Point)}, " +
                              $"f = {Format(candidate.Value)}, {status}{selected}");
        }
        Console.WriteLine("     Запреты после перехода (включая указанные итерации):");
        if (info.TabuList.Count == 0)
            Console.WriteLine("       нет");
        foreach (TabuEntry entry in info.TabuList)
            Console.WriteLine($"       x{entry.Variable + 1} = {Format(entry.Value)} " +
                              $"до итерации {entry.UntilIteration}");
        Console.WriteLine($"     Лучшая точка: {FormatPoint(info.BestPoint)}");
        Console.WriteLine();
    }

    private static void PrintResult(SearchResult result)
    {
        Console.WriteLine();
        Console.WriteLine("РЕЗУЛЬТАТ");
        Console.WriteLine($"Лучшая найденная точка: {FormatPoint(result.BestPoint)}");
        Console.WriteLine($"Значение функции: {Format(result.BestValue)}");
        Console.WriteLine($"Последняя точка: {FormatPoint(result.FinalPoint)}");
        Console.WriteLine($"Значение в последней точке: {Format(result.FinalValue)}");
        Console.WriteLine($"Выполнено итераций: {result.Iterations}");
        Console.WriteLine($"Вычислений функции: {result.Evaluations}");
        Console.WriteLine("Глобальная оптимальность не гарантируется.");
    }

    private static string FormatPoint(double[] point) =>
        "(" + string.Join("; ", point.Select(Format)) + ")";

    private static string Format(double value) => value.ToString("G10", CultureInfo.InvariantCulture);
}
