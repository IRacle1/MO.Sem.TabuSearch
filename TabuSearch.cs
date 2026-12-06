namespace TabuSearchApp;

public static class TabuSearch
{
    // Целевая функция передаётся отдельно. Алгоритм всегда минимизирует её.
    // onIteration используется для вывода результатов, но не влияет на выбор.
    public static SearchResult Optimize(
        Func<double[], double> objective,
        SearchSettings settings,
        Action<IterationInfo>? onIteration = null)
    {
        ArgumentNullException.ThrowIfNull(objective);
        ArgumentNullException.ThrowIfNull(settings);

        // Целочисленные индексы точек сетки нужны для точного сравнения в табу-списке.
        ValidateSettings(settings, out int[] maxIndices, out int[] currentIndices);
        double[] currentPoint = new double[currentIndices.Length];
        for (int i = 0; i < currentPoint.Length; i++)
            currentPoint[i] = GetCoordinate(settings, maxIndices, i, currentIndices[i]);

        double currentValue = Evaluate(objective, currentPoint);
        double[] bestPoint = (double[])currentPoint.Clone();
        double bestValue = currentValue;
        long evaluations = 1;
        var tabuList = new List<TabuEntry>();

        for (int completed = 0; completed < settings.MaxIterations; completed++)
        {
            int iteration = completed + 1;

            // Истёкшие запреты больше не действуют.
            tabuList.RemoveAll(entry => entry.UntilIteration < iteration);

            // 1. Строим окрестность текущей точки и оцениваем все допустимые по границам точки.
            List<Candidate> candidates = GenerateCandidates(
                objective, settings, maxIndices, currentIndices, currentPoint,
                tabuList, bestValue);
            evaluations += candidates.Count;

            // 2. Выбираем лучший разрешённый переход, даже если он ухудшает функцию.
            // Если всё запрещено, допускаем переход с ближайшим окончанием запрета.
            Candidate selected = SelectCandidate(candidates, out bool usedFallback);

            double[] previousPoint = currentPoint;
            double previousValue = currentValue;
            int oldIndex = currentIndices[selected.Variable];
            double oldValue = currentPoint[selected.Variable];

            // 3. Выполняем выбранный переход.
            currentIndices[selected.Variable] = selected.TargetIndex;
            currentPoint = (double[])selected.Point.Clone();
            currentValue = selected.Value;

            // 4. Запрещаем возвращение изменённой координаты к прежнему значению
            // на следующие TabuTenure итераций (не считая текущую).
            if (settings.TabuTenure > 0)
            {
                tabuList.RemoveAll(entry =>
                    entry.Variable == selected.Variable && entry.ValueIndex == oldIndex);
                tabuList.Add(new TabuEntry(
                    selected.Variable, oldIndex, oldValue,
                    (long)iteration + settings.TabuTenure));
            }

            // 5. Лучшее решение храним отдельно от текущего.
            if (currentValue < bestValue)
            {
                bestValue = currentValue;
                bestPoint = (double[])currentPoint.Clone();
            }

            // Снимки передаются только для чтения. Они не нужны самому алгоритму.
            if (onIteration is not null)
            {
                onIteration(new IterationInfo(
                    iteration, previousPoint, previousValue, candidates,
                    selected, usedFallback, (double[])bestPoint.Clone(), bestValue,
                    tabuList.ToArray()));
            }
        }

        return new SearchResult(bestPoint, bestValue,
            (double[])currentPoint.Clone(), currentValue,
            settings.MaxIterations, evaluations);
    }

    private static List<Candidate> GenerateCandidates(
        Func<double[], double> objective,
        SearchSettings settings,
        int[] maxIndices,
        int[] currentIndices,
        double[] currentPoint,
        List<TabuEntry> tabuList,
        double bestValue)
    {
        var candidates = new List<Candidate>();

        // N(x): x +/- h*e_i. Для n переменных не более 2n соседей.
        // Порядок перебора фиксирован: сначала -h, потом +h для каждой переменной.
        for (int variable = 0; variable < currentPoint.Length; variable++)
        {
            for (int direction = -1; direction <= 1; direction += 2)
            {
                // long исключает переполнение при увеличении большого индекса.
                long target = (long)currentIndices[variable] + direction;
                if (target < 0 || target > maxIndices[variable])
                    continue;

                int targetIndex = (int)target;
                double[] point = (double[])currentPoint.Clone();
                point[variable] = GetCoordinate(settings, maxIndices, variable, targetIndex);
                double value = Evaluate(objective, point);

                long tabuUntil = 0;
                foreach (TabuEntry entry in tabuList)
                {
                    if (entry.Variable == variable && entry.ValueIndex == targetIndex)
                        tabuUntil = Math.Max(tabuUntil, entry.UntilIteration);
                }

                // Критерий аспирации: запрет отменяется для этого перехода,
                // если значение лучше глобального рекорда текущего запуска.
                bool aspiration = tabuUntil > 0 && value < bestValue;
                candidates.Add(new Candidate(variable, targetIndex, point,
                    value, tabuUntil, aspiration));
            }
        }
        return candidates;
    }

    private static Candidate SelectCandidate(List<Candidate> candidates, out bool usedFallback)
    {
        Candidate? bestAllowed = null;
        Candidate? leastTabu = null;

        foreach (Candidate candidate in candidates)
        {
            if (candidate.IsAllowed)
            {
                if (bestAllowed is null || candidate.Value < bestAllowed.Value)
                    bestAllowed = candidate;
            }
            else if (leastTabu is null ||
                     candidate.TabuUntil < leastTabu.TabuUntil ||
                     (candidate.TabuUntil == leastTabu.TabuUntil && candidate.Value < leastTabu.Value))
            {
                leastTabu = candidate;
            }
        }

        usedFallback = bestAllowed is null;
        // При равенстве оценок сохраняется первый кандидат в порядке перебора.
        return bestAllowed ?? leastTabu ??
            throw new InvalidOperationException("В окрестности нет точек.");
    }

    private static double Evaluate(Func<double[], double> objective, double[] point)
    {
        double value = objective(point);
        if (!double.IsFinite(value))
            throw new InvalidOperationException("Целевая функция вернула NaN или бесконечность.");
        return value;
    }

    private static double GetCoordinate(SearchSettings settings, int[] maxIndices,
        int variable, int index)
    {
        // На крайних индексах используем точно заданные границы.
        if (index == 0)
            return settings.LowerBounds[variable];
        if (index == maxIndices[variable])
            return settings.UpperBounds[variable];
        return settings.LowerBounds[variable] + index * settings.Step;
    }

    internal static void ValidateSettings(SearchSettings settings,
        out int[] maxIndices, out int[] startIndices)
    {
        ArgumentNullException.ThrowIfNull(settings.StartPoint);
        ArgumentNullException.ThrowIfNull(settings.LowerBounds);
        ArgumentNullException.ThrowIfNull(settings.UpperBounds);
        int n = settings.StartPoint.Length;
        if (n == 0 || settings.LowerBounds.Length != n || settings.UpperBounds.Length != n)
            throw new ArgumentException("Размерности начальной точки и границ должны совпадать.");
        if (!double.IsFinite(settings.Step) || settings.Step <= 0)
            throw new ArgumentException("Шаг должен быть конечным положительным числом.");
        if (settings.MaxIterations <= 0 || settings.TabuTenure < 0)
            throw new ArgumentException("Число итераций должно быть > 0, срок запрета — >= 0.");

        maxIndices = new int[n];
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
            if (lower + settings.Step <= lower || upper - settings.Step >= upper)
                throw new ArgumentException($"Шаг слишком мал для числового диапазона x{i + 1}.");

            maxIndices[i] = GetGridIndex((upper - lower) / settings.Step,
                $"Ширина диапазона x{i + 1}");
            if (maxIndices[i] < 1)
                throw new ArgumentException($"Диапазон x{i + 1} должен содержать минимум два узла.");
            startIndices[i] = GetGridIndex((start - lower) / settings.Step,
                $"Начальная координата x{i + 1}");
            if (startIndices[i] > maxIndices[i])
                throw new ArgumentException($"Начальная координата x{i + 1} вне сетки.");
        }
    }

    private static int GetGridIndex(double ratio, string name)
    {
        double rounded = Math.Round(ratio);
        // Малый допуск нужен, например, для 0.3 / 0.1 в арифметике double.
        if (!double.IsFinite(ratio) || ratio < 0 || rounded > int.MaxValue ||
            Math.Abs(ratio - rounded) > 1e-7)
        {
            throw new ArgumentException($"{name} должна соответствовать целому числу шагов сетки.");
        }
        return (int)rounded;
    }
}
