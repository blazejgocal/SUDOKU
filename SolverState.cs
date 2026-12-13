namespace Sudoku;

// Plansza i wszystkie obliczenia wykonane dla tej samej wersji danych.
public sealed class SolverState
{
    public SudokuBoard Board { get; }
    public BoardInterpolation Interpolation { get; }
    public IReadOnlyList<Intersection> Intersections { get; }
    public IReadOnlyList<RegionConstraints> Regions { get; }
    public AlgebraicAnalysis Analysis { get; }
    public int CandidateCount => Analysis.Candidates.Values.Sum(values => values.Count);

    public SolverState(SudokuBoard board) : this(board, null) { }

    private SolverState(SudokuBoard board, IReadOnlyDictionary<char, IReadOnlyList<int>>? previousCandidates)
    {
        Board = board;
        Interpolation = new BoardInterpolation(board);
        Intersections = Array.AsReadOnly(Interpolation.GetIntersections().ToArray());
        foreach (Intersection point in Intersections)
        {
            if (!point.IsConsistent)
                throw new InvalidOperationException(
                    $"Błąd interpolacji w polu ({point.Row}, {point.Column}): wiersz = {point.RowValue}, kolumna = {point.ColumnValue}, plansza = {point.Cell}.");
        }

        Regions = RegionConstraints.FromInterpolation(Interpolation);
        Analysis = new AlgebraicAnalysis(Regions, previousCandidates);
    }

    // Przy zawężeniu samych dziedzin plansza i jej wielomiany pozostają aktualne.
    internal SolverState(SolverState previous, IReadOnlyDictionary<char, IReadOnlyList<int>> candidates)
    {
        Board = previous.Board;
        Interpolation = previous.Interpolation;
        Intersections = previous.Intersections;
        Regions = previous.Regions;
        Analysis = new AlgebraicAnalysis(Regions, candidates);
    }

    // Jeden krok: wpisujemy tylko wartości wymuszone w bieżącej analizie.
    // Nowe wnioski będą dostępne w wyniku, ale nie wpisujemy ich w tym samym kroku.
    public (SolverState State, string? Contradiction) ApplyForcedValues()
    {
        if (Analysis.Contradiction is not null || Analysis.ForcedValues.Count == 0)
            return (this, Analysis.Contradiction);

        SudokuBoard updated;
        try
        {
            updated = new SudokuBoard(Board, Analysis.ForcedValues);
        }
        catch (ArgumentException error)
        {
            // W razie konfliktu odrzucamy cały zestaw wpisów.
            return (this, error.Message);
        }

        // Dla planszy 4 × 4 przeliczamy wszystkie 8 wielomianów i 48 równań.
        // Dzięki temu żadne wyrażenie nie zachowa podstawionej niewiadomej.
        SolverState next = new(updated, Analysis.Candidates);
        if (next.Analysis.Contradiction is not null)
            return (this, next.Analysis.Contradiction);

        return (next, null);
    }

    // Każdy pierwiastek musi wystąpić dokładnie raz w swoim obszarze.
    // Gdy pasuje do tylko jednego pola, zawężamy dziedzinę tego pola.
    internal (SolverState State, string? Contradiction) PropagateRoots()
    {
        var candidates = Analysis.Candidates.ToDictionary();
        bool changed = false;
        foreach (ReducedRegion region in Analysis.Regions)
        {
            if (region.Equations.Count == 0)
                continue;

            char[] symbols = region.Equations[0].Left.Variables.ToArray();
            for (int digit = 1; digit <= SudokuBoard.Size; digit++)
            {
                if (!region.RootPolynomial.Substitute('t', digit).IsZero)
                    continue;

                char[] places = symbols.Where(s => candidates[s].Contains(digit)).ToArray();
                if (places.Length == 0)
                    return (this, $"{region.Name}: żadne pole nie może przyjąć wymaganej cyfry {digit}.");
                if (places.Length == 1 && candidates[places[0]].Count > 1)
                {
                    candidates[places[0]] = [digit];
                    changed = true;
                }
            }
        }

        if (!changed)
            return (this, null);

        SolverState next = new(this, candidates);
        if (next.Analysis.Contradiction is not null)
            return (this, next.Analysis.Contradiction);
        return (next, null);
    }
}
