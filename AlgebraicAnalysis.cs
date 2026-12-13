using Sudoku.Algebra;

namespace Sudoku;

// Jedna analiza układu. Wyniki nie zmieniają planszy ani wielomianów Newtona.
public sealed class AlgebraicAnalysis
{
    public IReadOnlyList<ReducedRegion> Regions { get; }
    public IReadOnlyDictionary<char, Expression> Relations { get; }
    public IReadOnlyDictionary<char, IReadOnlyList<int>> Candidates { get; }
    public IReadOnlyDictionary<char, int> ForcedValues { get; }
    public string? Contradiction { get; }

    public AlgebraicAnalysis(IEnumerable<RegionConstraints> constraints) : this(constraints, null) { }

    internal AlgebraicAnalysis(IEnumerable<RegionConstraints> constraints,
        IReadOnlyDictionary<char, IReadOnlyList<int>>? previousCandidates)
    {
        Regions = Array.AsReadOnly(constraints.Select(r => new ReducedRegion(r)).ToArray());
        var domains = new SortedDictionary<char, SortedSet<int>>();
        var relations = new SortedDictionary<char, Expression>();
        Contradiction = Analyze(domains, relations, previousCandidates);
        Relations = relations.AsReadOnly();
        Candidates = domains.ToDictionary(pair => pair.Key,
            pair => (IReadOnlyList<int>)Array.AsReadOnly(pair.Value.ToArray())).AsReadOnly();

        // W sprzecznym układzie nie proponujemy żadnych wpisów do planszy.
        ForcedValues = domains.Where(pair => Contradiction is null && pair.Value.Count == 1)
            .ToDictionary(pair => pair.Key, pair => pair.Value.Single()).AsReadOnly();
    }

    private string? Analyze(SortedDictionary<char, SortedSet<int>> domains,
        SortedDictionary<char, Expression> relations,
        IReadOnlyDictionary<char, IReadOnlyList<int>>? previousCandidates)
    {
        foreach (ReducedRegion region in Regions)
        {
            if (region.HasContradiction)
                return $"{region.Name}: znane liczby nie spełniają warunków obszaru.";
            if (region.Equations.Count == 0)
                continue;

            // Sprawdzamy pierwiastki pojedynczego wielomianu w dziedzinie sudoku.
            int[] roots = Enumerable.Range(1, SudokuBoard.Size)
                .Where(digit => region.RootPolynomial.Substitute('t', digit).IsZero).ToArray();
            Equation sum = region.Equations[0];
            foreach (char symbol in sum.Left.Variables)
            {
                if (!domains.TryGetValue(symbol, out var domain))
                {
                    domains[symbol] = domain = new SortedSet<int>(roots);
                    // Nowy układ nie może przywrócić wykluczonej wcześniej cyfry.
                    if (previousCandidates is not null)
                        domain.IntersectWith(previousCandidates[symbol]);
                }
                else
                    domain.IntersectWith(roots);

                if (domains[symbol].Count == 0)
                    return $"{region.Name}: brak wspólnego pierwiastka dla {symbol}.";
            }

            if (!EliminateLinear(sum.Residual, relations))
                return $"{region.Name}: równanie sumy jest sprzeczne z wcześniejszymi sumami.";
        }

        // Wstawiamy zależności liniowe do równań wyższych stopni.
        foreach (ReducedRegion region in Regions)
        {
            foreach (Equation equation in region.Equations.Skip(1))
            {
                Expression residual = SubstituteRelations(equation.Residual, relations);
                char[] variables = residual.Variables.ToArray();
                if (variables.Length == 0 && !residual.IsZero)
                    return $"{region.Name}: po eliminacji otrzymano {residual} = 0.";
                if (variables.Length != 1)
                    continue;

                char symbol = variables[0];
                domains[symbol].RemoveWhere(digit => !residual.Substitute(symbol, digit).IsZero);
                if (domains[symbol].Count == 0)
                    return $"{region.Name}: równanie {residual} = 0 nie dopuszcza żadnej wartości {symbol}.";
            }
        }

        string? conflict = RestrictByRelations(domains, relations);
        if (conflict is not null)
            return conflict;

        // Weryfikujemy także równania, które stały się liczbowe po zawężeniu dziedzin.
        foreach (ReducedRegion region in Regions)
        {
            foreach (Equation equation in region.Equations)
            {
                Expression residual = SubstituteForced(equation.Residual, domains);
                if (residual.IsConstant && !residual.IsZero)
                    return $"{region.Name}: wymuszone wartości naruszają równanie {equation}.";
            }
        }
        return null;
    }

    private static string? RestrictByRelations(SortedDictionary<char, SortedSet<int>> domains,
        IReadOnlyDictionary<char, Expression> relations)
    {
        // Po eliminacji prawa strona zawiera tylko zmienne wolne. Najpierw zbieramy
        // ograniczenia na wspólny parametr, potem obliczamy wartości zależnych pól.
        foreach (var (symbol, value) in relations)
        {
            char[] free = value.Variables.ToArray();
            if (free.Length != 1)
                continue;

            var parameter = domains[free[0]];
            parameter.RemoveWhere(digit =>
            {
                Expression result = value.Substitute(free[0], digit);
                return !domains[symbol].Any(candidate => (result - candidate).IsZero);
            });
            if (parameter.Count == 0)
                return $"Brak wartości {free[0]} zgodnej z zależnością {symbol} = {value}.";
        }

        foreach (var (symbol, value) in relations)
        {
            Expression reduced = SubstituteForced(value, domains);
            char[] free = reduced.Variables.ToArray();
            if (free.Length > 1)
                continue;

            Expression[] possible = free.Length == 0 ? [reduced] : domains[free[0]]
                .Select(digit => reduced.Substitute(free[0], digit)).ToArray();
            domains[symbol].RemoveWhere(digit => !possible.Any(result => (result - digit).IsZero));
            if (domains[symbol].Count == 0)
                return $"Żadna dozwolona wartość nie spełnia zależności {symbol} = {value}.";
        }
        return null;
    }

    private static Expression SubstituteForced(Expression expression, IReadOnlyDictionary<char, SortedSet<int>> domains)
    {
        foreach (char symbol in expression.Variables)
            if (domains[symbol].Count == 1)
                expression = expression.Substitute(symbol, domains[symbol].Single());
        return expression;
    }

    // Eliminacja Gaussa na równaniach sum zapisanych jako wyrażenia równe zeru.
    private static bool EliminateLinear(Expression sum, SortedDictionary<char, Expression> relations)
    {
        Expression reduced = SubstituteRelations(sum, relations);
        if (reduced.IsConstant)
            return reduced.IsZero;

        char pivot = reduced.Variables.First();
        // Dla L(x) = kx + b: b = L(0), k = L(1) - L(0), zatem x = -b/k.
        Expression rest = reduced.Substitute(pivot, 0);
        Expression coefficient = reduced.Substitute(pivot, 1) - rest;
        Expression value = -rest / coefficient;
        foreach (char previous in relations.Keys.ToArray())
            relations[previous] = relations[previous].Substitute(pivot, value);

        relations.Add(pivot, value);
        return true;
    }

    private static Expression SubstituteRelations(Expression expression, IReadOnlyDictionary<char, Expression> relations)
    {
        foreach (char symbol in expression.Variables)
            if (relations.TryGetValue(symbol, out Expression? value))
                expression = expression.Substitute(symbol, value);
        return expression;
    }
}
