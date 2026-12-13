using Sudoku;
using Sudoku.Algebra;

// Zero oznacza puste pole. To tutaj można zmienić planszę przed uruchomieniem.
int[,] input =
{
    { 1, 0, 0, 4 },
    { 0, 4, 0, 0 },
    { 0, 0, 1, 0 },
    { 3, 0, 0, 2 }
};

// Druga plansza pozwala zobaczyć aktualizację bez edytowania danych wejściowych.
if (args.Contains("--demo"))
{
    input = new int[,]
    {
        { 0, 2, 0, 4 },
        { 0, 4, 1, 0 },
        { 2, 0, 0, 3 },
        { 4, 0, 2, 0 }
    };
}

// Jedenaście niewiadomych, które wymagają kolejnych aktualizacji.
if (args.Contains("--steps"))
{
    input = new int[,]
    {
        { 0, 2, 3, 0 },
        { 0, 0, 0, 2 },
        { 0, 1, 0, 0 },
        { 4, 0, 0, 0 }
    };
}

try
{
    SudokuBoard board = new SudokuBoard(input);
    board.Display();
    Console.WriteLine($"Liczba niewiadomych: {board.UnknownCount}");

    SolverResult result = SudokuSolver.Solve(board);
    SolverState state = result.History[0];
    BoardInterpolation interpolation = state.Interpolation;
    bool showDetails = args.Contains("--details");
    if (showDetails)
        DisplayExample(interpolation.Rows[0].Differences[0], board.GetCell(1, 2).Symbol);

    DisplayPolynomials("Wiersze", "P", interpolation.Rows, showDetails);
    DisplayPolynomials("Kolumny", "Q", interpolation.Columns, showDetails);

    Console.WriteLine();
    Console.WriteLine("Porównanie wielomianów na przecięciach");
    foreach (Intersection point in state.Intersections)
    {
        string p = $"P{point.Row}({point.Column})";
        string q = $"Q{point.Column}({point.Row})";
        Console.WriteLine($"{p} = {q}    {point.RowValue} = {point.ColumnValue}");
    }

    Console.WriteLine();
    Console.WriteLine($"Przecięcia zgodne z planszą: {state.Intersections.Count}/{SudokuBoard.Size * SudokuBoard.Size}");
    if (board.UnknownCount > 0)
        Console.WriteLine($"Tożsamości dla niewiadomych: {state.Intersections.Count(p => p.IsSymbolicIdentity)}/{board.UnknownCount}. Nie wyznaczają wartości pól.");

    DisplayConstraints(state.Regions, showDetails);
    if (board.UnknownCount > 0)
        DisplayAnalysis(state.Analysis, showDetails);

    for (int i = 0; i <= result.Iterations; i++)
    {
        if (i > 0)
            DisplayUpdate(i, result.History[i - 1], result.History[i], showDetails);
        if (result.Elimination is { } exact && exact.Source == result.History[i])
            DisplayElimination(exact, showDetails);
    }

    Console.WriteLine();
    Console.WriteLine($"Liczba iteracji z postępem: {result.Iterations}. Pozostałe niewiadome: {result.FinalState.Board.UnknownCount}.");
    Console.WriteLine(result.Status switch
    {
        SolverStatus.Solved => "Sudoku ma dokładnie jedno rozwiązanie. Wszystkie 48 równań jest spełnionych.",
        SolverStatus.MultipleSolutions => $"Sudoku ma wiele rozwiązań. Dokładna liczba rozwiązań: {result.SolutionCount}.",
        SolverStatus.Contradiction => $"Sudoku nie ma rozwiązania. {result.Contradiction}",
        SolverStatus.Stalled => "Brak dalszego postępu. Metoda nie ustaliła liczby rozwiązań.",
        _ => throw new InvalidOperationException("Nieznany wynik obliczeń.")
    });

    if (!showDetails)
        Console.WriteLine("Opcja --details pokazuje tabele różnic i równania wszystkich obszarów.");
}
catch (ArgumentException error)
{
    Console.Error.WriteLine($"Niepoprawna plansza: {error.Message}");
    Environment.ExitCode = 1;
}
catch (InvalidOperationException error)
{
    Console.Error.WriteLine(error.Message);
    Environment.ExitCode = 1;
}

static void DisplayElimination(LagrangeElimination exact, bool showDetails)
{
    Console.WriteLine();
    Console.WriteLine("Podstawowa pętla zatrzymała się. Eliminacja za pomocą wielomianów wskaźnikowych Lagrange’a");
    if (showDetails)
    {
        foreach (EliminationStep step in exact.Steps)
            Console.WriteLine($"  {step.Region,-12} składniki czynnika: {step.FactorTerms,2}   składniki iloczynu: {step.ProductTerms}");
    }

    Console.WriteLine($"Liczba niezerowych składników końcowego iloczynu: {exact.Solutions.Count}");
    if (exact.Solutions.Count <= 1)
        return;

    int displayed = Math.Min(3, exact.Solutions.Count);
    Console.WriteLine($"Warianty uzupełnienia (pokazano {displayed} z {exact.Solutions.Count})");
    for (int i = 0; i < displayed; i++)
    {
        var values = exact.Solutions[i].OrderBy(pair => pair.Key).Select(pair => $"{pair.Key}={pair.Value}");
        Console.WriteLine($"  {i + 1}. {string.Join(", ", values)}");
    }
    Console.WriteLine("Do planszy trafiają tylko wartości wspólne dla wszystkich rozwiązań.");
}

static void DisplayUpdate(int iteration, SolverState previous, SolverState updated, bool showDetails)
{
    Console.WriteLine();
    Console.WriteLine($"Iteracja {iteration}");
    if (previous.Board == updated.Board)
        Console.WriteLine("Zawężono zbiory kandydatów bez zmiany planszy.");
    else
    {
        Console.WriteLine("Plansza po podstawieniu wymuszonych wartości");
        updated.Board.Display();
    }
    Console.WriteLine($"Liczba niewiadomych: {previous.Board.UnknownCount} → {updated.Board.UnknownCount}");
    Console.WriteLine($"Łączna liczba kandydatów: {previous.CandidateCount} → {updated.CandidateCount}");
    Console.WriteLine($"Sprawdzone przecięcia: {updated.Intersections.Count}");

    if (showDetails)
    {
        DisplayPolynomials("Wiersze po aktualizacji", "P", updated.Interpolation.Rows, true);
        DisplayPolynomials("Kolumny po aktualizacji", "Q", updated.Interpolation.Columns, true);
    }
    DisplayConstraints(updated.Regions, showDetails);
    if (updated.Board.UnknownCount > 0)
        DisplayAnalysis(updated.Analysis, showDetails);
}

static void DisplayAnalysis(AlgebraicAnalysis analysis, bool showDetails)
{
    Console.WriteLine();
    if (analysis.Contradiction is not null)
        return;
    Console.WriteLine("Eliminacja algebraiczna");

    foreach (ReducedRegion region in analysis.Regions.Where(r => r.Equations.Count > 0))
    {
        Console.WriteLine($"{region.Name}: {string.Join(", ", region.Equations)}");
        Console.WriteLine($"  Równanie dla każdej niewiadomej: {region.RootPolynomial} = 0");
        if (!showDetails)
            break;
    }

    Console.WriteLine("Zależności wynikające z równań sum");
    foreach (var (symbol, value) in analysis.Relations)
        Console.WriteLine($"  {symbol} = {value}");

    Console.WriteLine("Wartości po eliminacji");
    foreach (var (symbol, candidates) in analysis.Candidates)
    {
        if (analysis.ForcedValues.TryGetValue(symbol, out int digit))
            Console.WriteLine($"  {symbol} = {digit}  (wymuszona)");
        else
            Console.WriteLine($"  {symbol} ∈ {{{string.Join(", ", candidates)}}}");
    }
    Console.WriteLine($"Wymuszone wartości: {analysis.ForcedValues.Count}/{analysis.Candidates.Count}.");
    if (analysis.ForcedValues.Count < analysis.Candidates.Count)
        Console.WriteLine("Pozostałe zbiory kandydatów nie przesądzają o liczbie rozwiązań.");
}

static void DisplayConstraints(IReadOnlyList<RegionConstraints> regions, bool showDetails)
{
    Console.WriteLine();
    Console.WriteLine($"Ograniczenia sudoku: {regions.Count} obszarów, liczba równań: {regions.Sum(r => r.Equations.Count)}");
    int pending = 0;
    int violated = 0;
    foreach (RegionConstraints region in regions)
    {
        ConstraintStatus status = region.Status;
        if (status == ConstraintStatus.Pending)
            pending++;
        if (status == ConstraintStatus.Violated)
            violated++;

        // Domyślnie pokazujemy przykład oraz każdy wykryty błąd.
        if (!showDetails && region != regions[0] && status != ConstraintStatus.Violated)
            continue;

        Console.WriteLine(region.Name);
        foreach (Equation equation in region.Equations)
        {
            string label = equation.Status switch
            {
                ConstraintStatus.Satisfied => "spełnione",
                ConstraintStatus.Violated => "niespełnione",
                _ => "do rozwiązania"
            };
            Console.WriteLine($"  {equation.Name,-23} {equation}  [{label}]");
        }
    }

    if (violated > 0)
    {
        Console.Error.WriteLine($"Liczba obszarów z niespełnionym równaniem: {violated}.");
        Environment.ExitCode = 1;
    }
    else if (pending > 0)
        Console.WriteLine($"Obszary z niewiadomymi: {pending}/{regions.Count}.");
    else
        Console.WriteLine("Wszystkie obszary spełniają warunki sudoku.");
}

static void DisplayPolynomials(string title, string prefix, IReadOnlyList<NewtonPolynomial> polynomials, bool showDetails)
{
    Console.WriteLine();
    Console.WriteLine($"Wielomiany Newtona — {title}");
    for (int i = 0; i < polynomials.Count; i++)
    {
        string name = $"{prefix}{i + 1}";
        if (showDetails)
            DisplayDifferences(name, polynomials[i].Differences);
        Console.WriteLine($"{name}(x) = {polynomials[i]}");
    }
}

static void DisplayExample(IReadOnlyList<Expression> firstRow, char? symbol)
{
    Expression sum = firstRow.Aggregate((left, right) => left + right);
    Expression average = sum / SudokuBoard.Size;
    Console.WriteLine();
    Console.WriteLine($"Suma pierwszego wiersza: {sum}");
    Console.WriteLine($"Średnia pierwszego wiersza: {average}");
    if (symbol.HasValue)
        Console.WriteLine($"Przykładowa średnia dla {symbol} = 2 (bez zmiany planszy): {average.Substitute(symbol.Value, 2)}");
}

static void DisplayDifferences(string name, FiniteDifferenceTable table)
{
    string[] labels = ["Wartości", "Δ", "Δ²", "Δ³"];
    Console.WriteLine();
    Console.WriteLine($"Różnice skończone — {name}");
    for (int order = 0; order < labels.Length; order++)
        Console.WriteLine($"{labels[order],-10}{string.Join("  |  ", table[order])}");
}
