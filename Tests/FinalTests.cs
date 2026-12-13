#:project ../Sudoku.csproj

// Uruchomienie z katalogu projektu: dotnet run --file Tests/FinalTests.cs
using Sudoku;
using Sudoku.Algebra;

// Dodatkowe pomiary z etapu 12: dotnet run --file Tests/FinalTests.cs -c Release -- --experiment
bool experiment = args.Contains("--experiment");

// Niezależny wzorzec testowy: iloczyn kartezjański 24 możliwych wierszy.
// Numery pól w kolumnach i kwadratach podajemy jawnie, bez kodu solvera.
int[][] groups =
[
    [0,1,2,3], [4,5,6,7], [8,9,10,11], [12,13,14,15],
    [0,4,8,12], [1,5,9,13], [2,6,10,14], [3,7,11,15],
    [0,1,4,5], [2,3,6,7], [8,9,12,13], [10,11,14,15]
];

bool NoDuplicates(string grid, int groupCount = 12)
{
    for (int groupIndex = 0; groupIndex < groupCount; groupIndex++)
    {
        int seen = 0;
        foreach (int index in groups[groupIndex])
        {
            if (grid[index] == '0')
                continue;
            int bit = 1 << (grid[index] - '1');
            if ((seen & bit) != 0)
                return false;
            seen |= bit;
        }
    }
    return true;
}

string[] rows = (from a in "1234" from b in "1234" from c in "1234" from d in "1234"
                 where a != b && a != c && a != d && b != c && b != d && c != d
                 select $"{a}{b}{c}{d}").ToArray();
string[] reference = (from a in rows from b in rows from c in rows from d in rows
                      let grid = a + b + c + d
                      where NoDuplicates(grid)
                      select grid).ToArray();
if (rows.Length != 24 || reference.Length != 288 || reference.Distinct().Count() != 288)
    throw new Exception("Niepoprawny zbiór wzorcowy.");

if (experiment)
{
    // Osiem pierwszych grup to same wiersze i kolumny. Pomijamy cztery kwadraty.
    string[] latin = (from a in rows from b in rows from c in rows from d in rows
                      let grid = a + b + c + d
                      where NoDuplicates(grid, 8)
                      select grid).ToArray();
    const string example = "1004041001404001";
    Console.WriteLine($"Pusta plansza, bez kwadratów i z kwadratami: {latin.Length} → {reference.Length}");
    Console.WriteLine($"Przykład, bez kwadratów i z kwadratami: {latin.Count(g => Matches(example, g))} → {reference.Count(g => Matches(example, g))}");

    int[] degrees = new int[4];
    foreach (string row in rows)
    {
        Expression[] values = row.Select(digit => (Expression)(digit - '0')).ToArray();
        NewtonPolynomial polynomial = new(new FiniteDifferenceTable(values));
        int degree = Enumerable.Range(0, 4).Last(i => !polynomial.Coefficients[i].IsZero);
        degrees[degree]++;
        if (degree != (row is "1234" or "4321" ? 1 : 3))
            throw new Exception($"Nieoczekiwany stopień wielomianu dla {row}.");
    }
    Console.WriteLine($"Liczby permutacji według stopnia 0, 1, 2, 3: {string.Join(", ", degrees)}");

    // Porównanie różnych warunków przy jawnie ograniczonej dziedzinie od 1 do 4.
    int sums = 0;
    int sumsAndProducts = 0;
    for (int i = 0; i < 256; i++)
    {
        int[] digits = Enumerable.Range(0, 4).Select(k => 1 + ((i >> (2 * k)) & 3)).ToArray();
        if (digits.Sum() != 10)
            continue;
        sums++;
        bool matchesProduct = digits.Aggregate(1, (p, digit) => p * digit) == 24;
        if (matchesProduct != (digits.Distinct().Count() == 4))
            throw new Exception("Suma i iloczyn nie rozpoznają permutacji.");
        if (matchesProduct)
            sumsAndProducts++;
    }
    Console.WriteLine($"Czwórki cyfr: 256. Suma 10: {sums}. Także iloczyn 24: {sumsAndProducts}.");
}

static bool Matches(string puzzle, string solution)
{
    for (int i = 0; i < 16; i++)
        if (puzzle[i] != '0' && puzzle[i] != solution[i])
            return false;
    return true;
}

static int[,] ToArray(string puzzle)
{
    int[,] input = new int[4, 4];
    for (int i = 0; i < 16; i++)
        input[i / 4, i % 4] = puzzle[i] - '0';
    return input;
}

// Przypadki z wcześniejszych etapów oraz przykłady dłuższych przebiegów.
string[] examples =
[
    "0000000000000000", "1004041001404001", "0204041020034020", "0230000201004000",
    "0000301020000320", "0030000001400300", "0004000001004001", "0030040030000000", "1230000400000000"
];
HashSet<string> puzzles = new(examples);
Random random = new(1104);
foreach (string solution in reference)
{
    puzzles.Add(solution);
    for (int i = 0; i < 16; i++)
    {
        char[] singleBlank = solution.ToCharArray();
        singleBlank[i] = '0';
        puzzles.Add(new string(singleBlank));
    }

    // Po jednym losowaniu każdej liczby wskazówek dla każdej planszy wzorcowej.
    int[] order = Enumerable.Range(0, 16).ToArray();
    random.Shuffle(order);
    char[] masked = solution.ToCharArray();
    foreach (int position in order)
    {
        masked[position] = '0';
        puzzles.Add(new string(masked));
    }
}

// Plansze bez lokalnych powtórzeń, których nie da się uzupełnić.
int conflicts = 0;
int[] positions = Enumerable.Range(0, 16).ToArray();
for (int attempt = 0; conflicts < 288 && attempt < 100_000; attempt++)
{
    char[] clues = new string('0', 16).ToCharArray();
    int count = random.Next(3, 10);
    foreach (int index in random.GetItems(positions, count))
        clues[index] = (char)('1' + random.Next(4));
    string puzzle = new(clues);
    if (NoDuplicates(puzzle) && !reference.Any(grid => Matches(puzzle, grid)) && puzzles.Add(puzzle))
        conflicts++;
}
if (conflicts != 288)
    throw new Exception("Nie zebrano wymaganej próbki sprzecznych plansz.");

static string ReadBoard(SudokuBoard board, IReadOnlyDictionary<char, int>? assignment = null)
{
    char[] digits = new char[16];
    for (int i = 0; i < 16; i++)
    {
        Cell cell = board.GetCell(i / 4 + 1, i % 4 + 1);
        int digit = cell.Value ?? (assignment is null ? 0 : assignment[cell.Symbol!.Value]);
        digits[i] = (char)('0' + digit);
    }
    return new string(digits);
}

RunSummary Verify(string puzzle)
{
    void Require(bool condition, string message)
    {
        if (!condition)
            throw new Exception($"Plansza {puzzle}: {message}");
    }

    string[] expected = reference.Where(grid => Matches(puzzle, grid)).ToArray();
    SolverStatus status = expected.Length switch
    {
        0 => SolverStatus.Contradiction,
        1 => SolverStatus.Solved,
        _ => SolverStatus.MultipleSolutions
    };

    SudokuBoard board = new(ToArray(puzzle));
    SolverResult result = SudokuSolver.Solve(board);
    Require(result.Status == status && result.SolutionCount == expected.Length,
        $"oczekiwano {expected.Length} rozwiązań, uzyskano {result.SolutionCount} ({result.Status}).");
    Require((result.Contradiction is not null) == (expected.Length == 0), "błędna informacja o sprzeczności.");
    Require(ReadBoard(board) == puzzle, "zmieniono dane początkowe.");

    string[] actual = result.Elimination is { } exact
        ? exact.Solutions.Select(s => ReadBoard(exact.Source.Board, s)).ToArray()
        : result.Status == SolverStatus.Solved ? [ReadBoard(result.FinalState.Board)] : [];
    Require(actual.Length == expected.Length && actual.ToHashSet().SetEquals(expected),
        "różnica w zbiorze rozwiązań lub powtórzony wariant.");

    // Osobno sprawdzamy pełną eliminację na danych sprzed pierwszego wpisu.
    // W zwykłym przebiegu często kończymy obliczenia bez jej uruchamiania.
    SolverState initial = result.History[0];
    if (experiment)
    {
        // Wariant kontrolny pobiera pola wprost z planszy. Porównujemy wyrażenia
        // przez dokładne odejmowanie, bez podstawiania przykładowych cyfr.
        for (int i = 0; i < groups.Length; i++)
        {
            Expression[] cells = groups[i].Select(index =>
                board.GetCell(index / 4 + 1, index % 4 + 1).AsExpression).ToArray();
            RegionConstraints direct = new("Kontrola", cells[0], cells[1], cells[2], cells[3]);
            RegionConstraints interpolated = initial.Regions[i];
            for (int k = 0; k < 4; k++)
            {
                Require((cells[k] - interpolated.Values[k]).IsZero, $"różne pola w obszarze {i + 1}.");
                Require((direct.Equations[k].Residual - interpolated.Equations[k].Residual).IsZero,
                    $"różne równania w obszarze {i + 1}, warunek {k + 1}.");
            }
        }
        if (board.UnknownCount == 0)
        {
            // Argument symboliczny sprawdza tożsamość dla wszystkich x jednocześnie.
            Expression x = Expression.Variable('x');
            foreach (var lines in new[] { initial.Interpolation.Rows, initial.Interpolation.Columns })
            {
                Expression total = 0;
                foreach (NewtonPolynomial line in lines)
                    total += line.Evaluate(x);
                Require((total - 10).IsZero, "suma wielomianów nie jest stałą 10.");
            }
        }
    }
    if (result.Elimination?.Source != initial)
    {
        LagrangeElimination direct = new(initial);
        Require(direct.Solutions.Count == expected.Length &&
            direct.Solutions.Select(s => ReadBoard(board, s)).ToHashSet().SetEquals(expected),
            "pełna eliminacja na wejściu dała inny zbiór rozwiązań niż wzorzec.");
    }

    // Również w trakcie obliczeń nie wolno wykluczyć żadnej poprawnej cyfry.
    int[][] support = Enumerable.Range(0, 16).Select(index =>
        expected.Select(grid => grid[index] - '0').Distinct().Order().ToArray()).ToArray();
    int previousCount = 65;
    foreach (SolverState state in result.History)
    {
        Require(state.CandidateCount < previousCount, "brak ścisłego postępu.");
        previousCount = state.CandidateCount;
        Require(state.Intersections.Count == 16 && state.Intersections.All(p => p.IsConsistent),
            "niespójność interpolacji.");
        Require(state.Regions.Count == 12 && state.Regions.All(r => r.Equations.Count == 4),
            "niekompletny układ równań.");

        for (int i = 0; i < 16; i++)
        {
            Cell cell = state.Board.GetCell(i / 4 + 1, i % 4 + 1);
            if (puzzle[i] != '0')
                Require(cell.Value == puzzle[i] - '0', $"zmieniono wskazówkę w polu {i + 1}.");
            if (expected.Length == 0)
                continue;
            if (cell.Value is int digit)
                Require(support[i].Length == 1 && support[i][0] == digit, $"nieuzasadniony wpis w polu {i + 1}.");
            else
            {
                char symbol = cell.Symbol!.Value;
                var candidates = state.Analysis.Candidates[symbol];
                Require(support[i].All(candidates.Contains), $"wykluczono poprawną wartość {symbol}.");
                if (state == result.FinalState)
                    Require(support[i].Length > 1 && candidates.SequenceEqual(support[i]),
                        $"błędna końcowa dziedzina {symbol} lub pominięty wpis.");
            }
        }
    }
    if (status == SolverStatus.Solved)
        Require(result.FinalState.Regions.All(region => region.Status == ConstraintStatus.Satisfied),
            "niespełnione równanie po rozwiązaniu.");
    return new RunSummary(expected.Length, result.Iterations, result.Elimination is not null,
        string.Join(" → ", result.History.Select(state => state.Board.UnknownCount)));
}

string[] inputs = puzzles.Order(StringComparer.Ordinal).ToArray();
RunSummary[] results = new RunSummary[inputs.Length];
Console.WriteLine($"Wzorzec: {reference.Length} pełnych plansz. Testy solvera: {inputs.Length} różnych plansz.");
Parallel.For(0, inputs.Length, new ParallelOptions { MaxDegreeOfParallelism = 4 },
    i => results[i] = Verify(inputs[i]));

Console.WriteLine($"Bez rozwiązania: {results.Count(r => r.Count == 0)}");
Console.WriteLine($"Jedno rozwiązanie: {results.Count(r => r.Count == 1)}");
Console.WriteLine($"Wiele rozwiązań: {results.Count(r => r.Count > 1)}");
Console.WriteLine($"Pełna eliminacja po zatrzymaniu pętli: {results.Count(r => r.Exact)}");
Console.WriteLine($"Bezpośrednio sprawdzone układy wejściowe: {results.Length}");
if (experiment)
{
    Console.WriteLine($"Zgodne równania z interpolacją i bez: {inputs.Length * 48}.");
    Console.WriteLine($"Pełne plansze z sumą wielomianów wierszy i kolumn równą 10: {inputs.Count(p => !p.Contains('0'))}.");
}
int maxIterations = results.Max(run => run.Iterations);
int longest = Array.FindIndex(results, run => run.Iterations == maxIterations);
Console.WriteLine($"Najwięcej iteracji: {results[longest].Iterations} (plansza {inputs[longest]}, przebieg {results[longest].Trace})");
Console.WriteLine("Plansza | liczba rozwiązań | pełna eliminacja | liczba niewiadomych");
foreach (string example in examples)
{
    RunSummary run = results[Array.IndexOf(inputs, example)];
    Console.WriteLine($"{example} | {run.Count} | {(run.Exact ? "tak" : "nie")} | {run.Trace}");
}

// Błędy wejścia są odrębną kategorią od poprawnie zapisanych sprzecznych plansz.
int rejected = 0;
void ExpectInvalid(int[,] input)
{
    try { _ = new SudokuBoard(input); }
    catch (ArgumentException) { rejected++; return; }
    throw new Exception("Zaakceptowano nieprawidłowe dane wejściowe.");
}
ExpectInvalid(null!);
ExpectInvalid(new int[3, 4]);
ExpectInvalid(new int[4, 5]);
foreach (int index in Enumerable.Range(0, 16))
{
    foreach (int invalid in new[] { -1, 5 })
    {
        int[,] input = new int[4, 4];
        input[index / 4, index % 4] = invalid;
        ExpectInvalid(input);
    }
    for (int other = index + 1; other < 16; other++)
    {
        if (!groups.Any(group => group.Contains(index) && group.Contains(other)))
            continue;
        for (int digit = 1; digit <= 4; digit++)
        {
            int[,] input = new int[4, 4];
            input[index / 4, index % 4] = input[other / 4, other % 4] = digit;
            ExpectInvalid(input);
        }
    }
}
Console.WriteLine($"Poprawnie odrzucone błędne dane: {rejected}. Wszystkie testy zakończone powodzeniem.");

record RunSummary(int Count, int Iterations, bool Exact, string Trace);
