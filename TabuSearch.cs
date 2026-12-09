namespace TabuSearch;

// Общий алгоритм: наследник задаёт решения, соседей и правило сравнения.
public abstract class AbstractTabuSearch<TSolution> where TSolution : notnull
{
    private readonly int maxIterations;
    private readonly int tabuTenure;

    protected virtual IComparer<TSolution> Comparer => Comparer<TSolution>.Default;

    protected AbstractTabuSearch(int maxIterations, int tabuTenure)
    {
        if (maxIterations <= 0 || tabuTenure < 0)
            throw new ArgumentException("Число итераций должно быть > 0, срок запрета — >= 0.");
        this.maxIterations = maxIterations;
        this.tabuTenure = tabuTenure;
    }

    protected abstract IReadOnlyList<TSolution> GetNeighbors(TSolution current);
    protected abstract bool IsBetter(TSolution value, TSolution other);

    protected TabuResult<TSolution> Search(
        TSolution start,
        Action<TabuIteration<TSolution>>? onIteration = null)
    {
        TSolution current = start;
        TSolution best = start;
        var tabuList = new SortedDictionary<TSolution, long>(Comparer);
        int completed = 0;

        for (int step = 0; step < maxIterations; step++)
        {
            int iteration = step + 1;
            foreach (TSolution expired in tabuList
                         .Where(entry => entry.Value < iteration)
                         .Select(entry => entry.Key).ToArray())
                tabuList.Remove(expired);

            IReadOnlyList<TSolution> neighbors = GetNeighbors(current);
            if (neighbors.Count == 0)
                break;

            var candidates = new List<TabuCandidate<TSolution>>(neighbors.Count);
            TabuCandidate<TSolution>? bestAllowed = null;
            TabuCandidate<TSolution>? leastTabu = null;

            foreach (TSolution neighbor in neighbors)
            {
                tabuList.TryGetValue(neighbor, out long tabuUntil);
                bool aspiration = tabuUntil > 0 && IsBetter(neighbor, best);
                var candidate = new TabuCandidate<TSolution>(neighbor, tabuUntil, aspiration);
                candidates.Add(candidate);

                if (candidate.IsAllowed)
                {
                    if (bestAllowed is null || IsBetter(neighbor, bestAllowed.Solution))
                        bestAllowed = candidate;
                }
                else if (leastTabu is null || tabuUntil < leastTabu.TabuUntil ||
                         (tabuUntil == leastTabu.TabuUntil &&
                          IsBetter(neighbor, leastTabu.Solution)))
                {
                    leastTabu = candidate;
                }
            }

            bool usedFallback = bestAllowed is null;
            TabuCandidate<TSolution> selected = bestAllowed ?? leastTabu!;
            TSolution previous = current;
            current = selected.Solution;

            // Запрещаем повторное посещение покинутой точки на следующие T итераций.
            if (tabuTenure > 0)
                tabuList[previous] = (long)iteration + tabuTenure;

            if (IsBetter(current, best))
                best = current;

            completed = iteration;
            onIteration?.Invoke(new TabuIteration<TSolution>(
                iteration, previous, candidates.ToArray(), selected, usedFallback,
                best, tabuList.Select(entry =>
                    new TabuEntry<TSolution>(entry.Key, entry.Value)).ToArray()));
        }

        return new TabuResult<TSolution>(best, current, completed);
    }
}

public sealed record TabuCandidate<TSolution>(
    TSolution Solution,
    long TabuUntil,
    bool Aspiration)
{
    public bool IsTabu => TabuUntil > 0;
    public bool IsAllowed => !IsTabu || Aspiration;
}

public sealed record TabuEntry<TSolution>(TSolution Solution, long UntilIteration);

public sealed record TabuIteration<TSolution>(
    int Number,
    TSolution Previous,
    IReadOnlyList<TabuCandidate<TSolution>> Candidates,
    TabuCandidate<TSolution> Selected,
    bool UsedFallback,
    TSolution Best,
    IReadOnlyList<TabuEntry<TSolution>> TabuList);

public sealed record TabuResult<TSolution>(
    TSolution Best,
    TSolution Final,
    int Iterations);
