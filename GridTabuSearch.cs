namespace TabuSearch;

// Конкретная задача: минимизация функции на прямоугольной числовой сетке.
public sealed class GridTabuSearch : AbstractTabuSearch<GridPoint>
{
    private readonly Func<double[], double> objective;
    private readonly SearchSettings settings;
    private readonly int[] startIndices;

    public GridTabuSearch(Func<double[], double> objective, SearchSettings settings)
        : base((settings ?? throw new ArgumentNullException(nameof(settings))).MaxIterations,
            settings.TabuTenure)
    {
        this.objective = objective ?? throw new ArgumentNullException(nameof(objective));
        this.settings = settings;
        ValidateSettings(settings, out startIndices);
    }

    public TabuResult<GridPoint> Optimize(
        Action<TabuIteration<GridPoint>>? onIteration = null)
    {
        double[] coordinates = new double[startIndices.Length];

        for (int i = 0; i < coordinates.Length; i++)
            coordinates[i] = GetCoordinate(i, startIndices[i]);

        return Search(new GridPoint((int[])startIndices.Clone(), coordinates), onIteration);
    }

    protected override IReadOnlyList<GridPoint> GetNeighbors(GridPoint current)
    {
        List<GridPoint> grid = new(current.Indices.Length * 2);
        for (int variable = 0; variable < current.Indices.Length; variable++)
        {
            for (int direction = -1; direction <= 1; direction += 2)
            {
                int target = current.Indices[variable] + direction;
                if (target < 0 || target > settings.GridDivisions)
                    continue;

                int[] indices = (int[])current.Indices.Clone();
                double[] coordinates = (double[])current.Coordinates.Clone();
                indices[variable] = target;
                coordinates[variable] = GetCoordinate(variable, target);
                grid.Add(new GridPoint(indices, coordinates));
            }
        }

        return grid;
    }

    private double GetCoordinate(int dimension, int index)
    {
        if (index == 0)
            return settings.LowerBounds[dimension];
        if (index == settings.GridDivisions)
            return settings.UpperBounds[dimension];
        double step = (settings.UpperBounds[dimension] - settings.LowerBounds[dimension]) /
            settings.GridDivisions;

        return settings.LowerBounds[dimension] + index * step;
    }

    internal static void ValidateSettings(SearchSettings settings, out int[] startIndices)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(settings.StartPoint);
        ArgumentNullException.ThrowIfNull(settings.LowerBounds);
        ArgumentNullException.ThrowIfNull(settings.UpperBounds);
        int n = settings.StartPoint.Length;
        if (n == 0 || settings.LowerBounds.Length != n || settings.UpperBounds.Length != n)
            throw new ArgumentException("Размерности начальной точки и границ должны совпадать.");
        if (settings.GridDivisions <= 0)
            throw new ArgumentException("Количество разбиений сетки должно быть положительным.");
        if (settings.MaxIterations <= 0 || settings.TabuTenure < 0)
            throw new ArgumentException("Число итераций должно быть > 0, срок запрета — >= 0.");

        startIndices = new int[n];
        for (int i = 0; i < n; i++)
        {
            double lower = settings.LowerBounds[i];
            double upper = settings.UpperBounds[i];
            double start = settings.StartPoint[i];
            if (!double.IsFinite(lower) || !double.IsFinite(upper) || lower >= upper)
                throw new ArgumentException($"Некорректные границы x{i + 1}.");
            if (!double.IsFinite(start) || start < lower || start > upper)
                throw new ArgumentException($"Начальная координата x{i + 1} вне границ.");
            double width = upper - lower;
            double step = width / settings.GridDivisions;
            if (!double.IsFinite(width) || step == 0 ||
                lower + step <= lower || upper - step >= upper)
                throw new ArgumentException($"Слишком много разбиений для диапазона x{i + 1}.");

            double position = (start - lower) / width * settings.GridDivisions;
            startIndices[i] = (int)Math.Clamp(Math.Round(position), 0, settings.GridDivisions);
        }
    }

    protected override bool IsBetter(GridPoint value, GridPoint other)
    {
        return Evaluate(value) < Evaluate(other);
    }

    public double Evaluate(GridPoint point)
    {
        double value = objective(point.Coordinates);
        if (!double.IsFinite(value))
            throw new InvalidOperationException("Целевая функция вернула NaN или бесконечность.");
        return value;
    }
}

public class GridPoint : IComparable<GridPoint>
{
    public readonly int[] Indices;
    public readonly double[] Coordinates;

    public GridPoint(int[] Indices, double[] Coordinates)
    {
        this.Indices = Indices;
        this.Coordinates = Coordinates;
    }

    public int CompareTo(GridPoint? other)
    {
        if (other is null)
            return 1;

        if (Indices.Length != other.Indices.Length)
            return Indices.Length.CompareTo(other.Indices.Length);

        for (int i = 0; i < Indices.Length; i++)
        {
            int comparison = Indices[i].CompareTo(other.Indices[i]);
            if (comparison != 0)
                return comparison;
        }

        return 0;
    }
}

public sealed record SearchSettings(
    double[] LowerBounds,
    double[] UpperBounds,
    double[] StartPoint,
    int GridDivisions,
    int MaxIterations,
    int TabuTenure);
