namespace Sudoku;

public enum SolverStatus { Solved, MultipleSolutions, Contradiction, Stalled }

public sealed record SolverResult(SolverStatus Status, IReadOnlyList<SolverState> History,
    string? Contradiction, LagrangeElimination? Elimination = null)
{
    public SolverState FinalState => History[^1];
    public int Iterations => History.Count - 1;
    public int? SolutionCount => Status switch
    {
        SolverStatus.Solved => 1,
        SolverStatus.Contradiction => 0,
        SolverStatus.MultipleSolutions => Elimination!.Solutions.Count,
        _ => null
    };
}

public static class SudokuSolver
{
    public static SolverResult Solve(SudokuBoard board)
    {
        SolverResult basic = SolveBasic(board);
        if (basic.Status != SolverStatus.Stalled)
            return basic;

        SolverState current = basic.FinalState;
        LagrangeElimination exact = new(current);
        if (exact.Solutions.Count == 0)
            return new SolverResult(SolverStatus.Contradiction, basic.History,
                "Iloczyn wielomianów wskaźnikowych jest zerowy.", exact);

        // Iloczyn korzysta z równań, niezależnie od wcześniejszych zawężeń.
        // Rozbieżność wskazywałaby błąd programu, a nie sprzeczność sudoku.
        foreach (var (symbol, digits) in exact.Candidates)
            if (digits.Except(current.Analysis.Candidates[symbol]).Any())
                throw new InvalidOperationException($"Wcześniejsza analiza wykluczyła poprawną wartość {symbol}.");

        List<SolverState> history = basic.History.ToList();
        if (exact.Candidates.Values.Sum(digits => digits.Count) < current.CandidateCount)
        {
            current = new SolverState(current, exact.Candidates);
            if (current.Analysis.Contradiction is not null)
                throw new InvalidOperationException("Analiza odrzuciła rozwiązania pełnego układu.");
            history.Add(current);

            // Wpisujemy wyłącznie cyfry wspólne dla wszystkich rozwiązań.
            if (current.Analysis.ForcedValues.Count > 0)
            {
                var (updated, conflict) = current.ApplyForcedValues();
                if (conflict is not null)
                    throw new InvalidOperationException($"Błąd weryfikacji pełnego układu: {conflict}");
                current = updated;
                history.Add(current);
            }
        }

        if (exact.Solutions.Count > 1)
            return new SolverResult(SolverStatus.MultipleSolutions, history.AsReadOnly(), null, exact);

        VerifySolution(current);
        return new SolverResult(SolverStatus.Solved, history.AsReadOnly(), null, exact);
    }

    // Osobny wynik pętli pozwala zmierzyć, kiedy potrzebna była pełna eliminacja.
    public static SolverResult SolveBasic(SudokuBoard board)
    {
        SolverState current = new(board);
        List<SolverState> history = [current];

        SolverResult Finish(SolverStatus status, string? reason = null) =>
            new(status, history.AsReadOnly(), reason);

        while (true)
        {
            if (current.Analysis.Contradiction is not null)
                return Finish(SolverStatus.Contradiction, current.Analysis.Contradiction);

            if (current.Board.UnknownCount == 0)
            {
                VerifySolution(current);
                return Finish(SolverStatus.Solved);
            }

            var (next, conflict) = current.Analysis.ForcedValues.Count > 0
                ? current.ApplyForcedValues()
                : current.PropagateRoots();

            if (conflict is not null)
                return Finish(SolverStatus.Contradiction, conflict);
            if (next == current)
                return Finish(SolverStatus.Stalled);

            // Wpisanie cyfry usuwa całe pole z listy kandydatów. Zawężenie
            // usuwa co najmniej jedną możliwość. Łącznie jest ich najwyżej 64.
            if (next.CandidateCount >= current.CandidateCount)
                throw new InvalidOperationException("Aktualizacja nie zmniejszyła liczby kandydatów.");

            history.Add(next);
            current = next;
        }
    }

    private static void VerifySolution(SolverState state)
    {
        if (state.Board.UnknownCount != 0 || state.Regions.Any(region => region.Status != ConstraintStatus.Satisfied))
            throw new InvalidOperationException("Plansza nie przeszła weryfikacji końcowej.");
    }
}
