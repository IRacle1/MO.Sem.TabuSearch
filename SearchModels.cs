namespace TabuSearchApp;

// Настройки области поиска. Каждая координата имеет собственные границы.
public sealed record SearchSettings(
    double[] LowerBounds,
    double[] UpperBounds,
    double[] StartPoint,
    double Step,
    int MaxIterations,
    int TabuTenure);

// Один возможный переход: меняется ровно одна координата.
public sealed record Candidate(
    int Variable,
    int TargetIndex,
    double[] Point,
    double Value,
    long TabuUntil,
    bool Aspiration)
{
    public bool IsTabu => TabuUntil > 0;
    public bool IsAllowed => !IsTabu || Aspiration;
}

// Запрет на возвращение конкретной координаты к прежнему значению.
// Value хранится для печати, ValueIndex — для точного сравнения без ошибок double.
public sealed record TabuEntry(
    int Variable,
    int ValueIndex,
    double Value,
    long UntilIteration);

// Снимок одной итерации, необходимый для консольного вывода.
public sealed record IterationInfo(
    int Number,
    double[] PreviousPoint,
    double PreviousValue,
    IReadOnlyList<Candidate> Candidates,
    Candidate Selected,
    bool UsedFallback,
    double[] BestPoint,
    double BestValue,
    IReadOnlyList<TabuEntry> TabuList);

public sealed record SearchResult(
    double[] BestPoint,
    double BestValue,
    double[] FinalPoint,
    double FinalValue,
    int Iterations,
    long Evaluations);
