using Term = System.Collections.Generic.Dictionary<char, int>;

namespace Sudoku;

// Na dziedzinie D = {1,2,3,4} wielomian L_d(x) = ∏_{k∈D, k≠d} (x-k)/(d-k)
// ma wartość 1 dla x = d i 0 w pozostałych punktach. Składnik {a:2, b:3}
// oznacza L_2(a) * L_3(b). Przechowujemy tylko niezerowe składniki iloczynu.
public sealed class LagrangeElimination
{
    public SolverState Source { get; }
    public IReadOnlyList<IReadOnlyDictionary<char, int>> Solutions { get; }
    public IReadOnlyDictionary<char, IReadOnlyList<int>> Candidates { get; }
    public IReadOnlyList<EliminationStep> Steps { get; }

    public LagrangeElimination(SolverState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        Source = state;
        var factors = state.Analysis.Regions
            .Where(region => region.Equations.Count > 0 || region.HasContradiction)
            .Select(region => (region.Name, Terms: RegionIndicator(region)))
            .ToList();

        List<Term> product = [new()]; // pusty iloczyn ma wartość 1
        List<EliminationStep> steps = new();
        while (factors.Count > 0 && product.Count > 0)
        {
            // Mnożymy najpierw przez czynnik wprowadzający najmniej nowych liter.
            // Kolejność wpływa jedynie na rozmiar iloczynów pośrednich.
            var factor = factors.OrderBy(f => f.Terms.Count == 0 ? -1 :
                    f.Terms[0].Keys.Count(symbol => !product[0].ContainsKey(symbol)))
                .ThenBy(f => f.Terms.Count).First();
            factors.Remove(factor);
            product = Multiply(product, factor.Terms);
            steps.Add(new EliminationStep(factor.Name, factor.Terms.Count, product.Count));
        }

        // Po uwzględnieniu wszystkich obszarów każdy składnik zawiera wszystkie
        // niewiadome. Dla każdej pełnej planszy istnieje tylko jeden taki składnik.
        if (product.Any(term => term.Count != state.Board.UnknownCount))
            throw new InvalidOperationException("Iloczyn nie obejmuje wszystkich niewiadomych.");

        Steps = steps.AsReadOnly();
        Solutions = product.Select(term => term.AsReadOnly()).ToList().AsReadOnly();
        Candidates = product.SelectMany(term => term).GroupBy(pair => pair.Key)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<int>)Array.AsReadOnly(
                group.Select(pair => pair.Value).Distinct().Order().ToArray())).AsReadOnly();
    }

    private static List<Term> RegionIndicator(ReducedRegion region)
    {
        if (region.HasContradiction)
            return [];

        char[] symbols = region.Equations[0].Left.Variables.ToArray();
        List<Term> product = [new()];
        int roots = 0;
        for (int digit = 1; digit <= SudokuBoard.Size; digit++)
        {
            if (!region.RootPolynomial.Substitute('t', digit).IsZero)
                continue;

            // Dla każdej brakującej cyfry d tworzymy sumę Σ_x L_d(x).
            // Cyfr jest tyle co pól, więc iloczyn sum jest równy 1 dokładnie
            // dla permutacji wymaganych cyfr, a dla pozostałych danych jest zerem.
            roots++;
            var sum = symbols.Select(symbol => new Term { [symbol] = digit }).ToList();
            product = Multiply(product, sum);
        }

        if (roots != symbols.Length || roots != region.Equations.Count)
            throw new InvalidOperationException($"Niespójny wielomian obszaru: {region.Name}.");
        return product;
    }

    private static List<Term> Multiply(List<Term> left, List<Term> right)
    {
        List<Term> result = new();
        foreach (Term first in left)
        {
            foreach (Term second in right)
            {
                // L_i(x) * L_j(x) = 0 dla i ≠ j, a L_i(x)² = L_i(x) na D.
                if (second.Any(pair => first.TryGetValue(pair.Key, out int digit) && digit != pair.Value))
                    continue;

                Term term = new(first);
                foreach (var (symbol, digit) in second)
                    term[symbol] = digit;
                result.Add(term);
            }
        }
        return result;
    }
}

public sealed record EliminationStep(string Region, int FactorTerms, int ProductTerms);
