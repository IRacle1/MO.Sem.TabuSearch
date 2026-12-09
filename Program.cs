using System.Globalization;
using System.Text;

namespace TabuSearch;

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
            var search = new GridTabuSearch(objective, settings);
            TabuResult<GridPoint> result = search.Optimize(info => PrintIteration(info, search));
            PrintResult(result, search);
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
        Console.WriteLine($"Заданная начальная точка: {FormatPoint(settings.StartPoint)}");
        Console.WriteLine($"Разбиений сетки: {settings.GridDivisions}; итераций: {settings.MaxIterations}; " +
                          $"срок табу: {settings.TabuTenure}");
        Console.WriteLine();
    }

    private static void PrintIteration(TabuIteration<GridPoint> info, GridTabuSearch search)
    {
        double Value(GridPoint point) => search.Evaluate(point);
        Console.WriteLine($"{info.Number,3}. {FormatPoint(info.Previous.Coordinates)} -> " +
                          $"{FormatPoint(info.Selected.Solution.Coordinates)}; " +
                          $"f = {Format(Value(info.Selected.Solution))}; лучший f = {Format(Value(info.Best))}" +
                          (Value(info.Selected.Solution) > Value(info.Previous) ? " [ухудшение]" : "") +
                          (info.Selected.Aspiration ? " [аспирация]" : "") +
                          (info.UsedFallback ? " [ослабление табу]" : ""));

        // Соседи и запреты для разбора итерации.
        Console.WriteLine($"     Предыдущее значение: {Format(Value(info.Previous))}");
        foreach (TabuCandidate<GridPoint> candidate in info.Candidates)
        {
            string status = candidate.Aspiration ? "аспирация" :
                candidate.IsTabu ? $"табу до итерации {candidate.TabuUntil}" : "разрешён";
            string selected = ReferenceEquals(candidate, info.Selected) ? "  <-- выбран" : "";
            Console.WriteLine($"     {FormatPoint(candidate.Solution.Coordinates)}, " +
                              $"f = {Format(Value(candidate.Solution))}, {status}{selected}");
        }
        Console.WriteLine("     Запреты после перехода (включая указанные итерации):");
        if (info.TabuList.Count == 0)
            Console.WriteLine("       нет");
        foreach (TabuEntry<GridPoint> entry in info.TabuList)
            Console.WriteLine($"       {FormatPoint(entry.Solution.Coordinates)} " +
                              $"до итерации {entry.UntilIteration}");
        Console.WriteLine($"     Лучшая точка: {FormatPoint(info.Best.Coordinates)}");
        Console.WriteLine();
    }

    private static void PrintResult(TabuResult<GridPoint> result, GridTabuSearch tabuSearch)
    {
        Console.WriteLine();
        Console.WriteLine("РЕЗУЛЬТАТ");
        Console.WriteLine($"Лучшая найденная точка: {FormatPoint(result.Best.Coordinates)}");
        Console.WriteLine($"Значение функции: {Format(tabuSearch.Evaluate(result.Best))}");
        Console.WriteLine($"Последняя точка: {FormatPoint(result.Final.Coordinates)}");
        Console.WriteLine($"Значение в последней точке: {Format(tabuSearch.Evaluate(result.Final))}");
        Console.WriteLine($"Выполнено итераций: {result.Iterations}");
        Console.WriteLine("Глобальная оптимальность не гарантируется.");
    }

    private static string FormatPoint(double[] point) =>
        "(" + string.Join("; ", point.Select(Format)) + ")";

    private static string Format(double value) => value.ToString("G10", CultureInfo.InvariantCulture);
}
