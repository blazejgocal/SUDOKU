#:project ../Sudoku.csproj

// Uruchomienie z katalogu projektu: dotnet run --file Tests/AlgebraTests.cs
using System.Numerics;
using Sudoku;
using Sudoku.Algebra;

int passed = 0;

void Check(string name, bool condition)
{
    if (!condition)
        throw new Exception($"Nieudany test: {name}");
    passed++;
}

void Expect(string name, Expression actual, string expected)
{
    Check($"{name} (oczekiwano {expected}, uzyskano {actual})", actual.ToString() == expected);
}

void ExpectDivisionByZero(string name, Func<Expression> calculate)
{
    try
    {
        calculate();
    }
    catch (DivideByZeroException)
    {
        passed++;
        return;
    }
    throw new Exception($"Nie wykryto dzielenia przez zero: {name}");
}

SudokuBoard board = new(new int[,]
{
    { 1, 0, 0, 4 },
    { 0, 4, 1, 0 },
    { 0, 1, 4, 0 },
    { 4, 0, 0, 1 }
});
Expression a = board.GetCell(1, 2).AsExpression;
Expression b = board.GetCell(1, 3).AsExpression;
Expression one = board.GetCell(1, 1).AsExpression;
Expression average = (one + a + b + board.GetCell(1, 4).AsExpression) / 4;
Expect("średnia", average, "(a + b + 5)/4");
Expect("częściowe podstawienie", average.Substitute('a', 2), "(b + 7)/4");
Expect("pełne podstawienie", average.Substitute('a', 2).Substitute('b', 3), "5/2");
Expect("niezmienione wyrażenie", average, "(a + b + 5)/4");
Check("niezmieniona plansza", board.UnknownCount == 8 && board.GetCell(1, 2).Symbol == 'a');

Expect("dodawanie ułamków", one / 3 + one / 6, "1/2");
Expect("ujemny mianownik", 8 * one / -6, "-4/3");
Expect("skracanie sumy", (4 * a + 8) / 6, "(2a + 4)/3");
Expect("ułamki symboliczne", a / 3 + a / 6, "a/2");
Expect("wyrazy podobne", a + 2 * a - b - a, "2a - b");
Expect("kwadrat sumy", (a + b) * (a + b), "a^2 + 2ab + b^2");
Expect("różnica kwadratów", (a - b) * (a + b), "a^2 - b^2");
Check("kolejność czynników", (a * b - b * a).IsZero);
Expect("podstawienie ułamka", (a * a).Substitute('a', one / 3), "1/9");
Expect("podstawienie wyrażenia", (a - b).Substitute('a', b + 4), "4");
Expect("dzielenie symboliczne", (a / (b + 1)).Substitute('a', 3).Substitute('b', 1), "3/2");
Expect("dzielenie przez ułamek", (a / (one / b)).Substitute('b', 3), "3a");
Expression large = BigInteger.Pow(10, 80);
Expect("duże liczby", ((large + 1) * (large - 1) - large * large), "-1");
ExpectDivisionByZero("liczba", () => a / 0);
ExpectDivisionByZero("znoszące się symbole", () => one / (a - a));
ExpectDivisionByZero("po podstawieniu", () => (one / (a - 2)).Substitute('a', 2));
ExpectDivisionByZero("wspólny czynnik", () => (a / a).Substitute('a', 0));
ExpectDivisionByZero("odwrotność", () => (one / (one / a)).Substitute('a', 0));

// Dla wszystkich cyfr porównujemy wynik symboliczny z obliczeniem na liczbach.
Expression product = (a + b) * (a - b) / 6;
for (int x = 1; x <= 4; x++)
{
    for (int y = 1; y <= 4; y++)
    {
        Expression result = product.Substitute('a', x).Substitute('b', y);
        Expect($"a = {x}, b = {y}", 6 * result, (x * x - y * y).ToString());
    }
}

void ExpectRow(FiniteDifferenceTable table, int order, params string[] expected)
{
    string[] actual = table[order].Select(value => value.ToString()).ToArray();
    Check($"rząd {order}: {string.Join(", ", actual)} zamiast {string.Join(", ", expected)}",
        actual.SequenceEqual(expected));
}

// Przykład liczbowy z instrukcji projektu.
FiniteDifferenceTable example = new(2, 1, 4, 3);
ExpectRow(example, 0, "2", "1", "4", "3");
ExpectRow(example, 1, "-1", "3", "-1");
ExpectRow(example, 2, "4", "-4");
ExpectRow(example, 3, "-8");

Expression[] inputs = [one, a, b, 4];
FiniteDifferenceTable mixed = new(inputs);
inputs[0] = 4;
ExpectRow(mixed, 0, "1", "a", "b", "4");
ExpectRow(mixed, 1, "a - 1", "-a + b", "-b + 4");
ExpectRow(mixed, 2, "-2a + b + 1", "a - 2b + 4");
ExpectRow(mixed, 3, "3a - 3b + 3");

FiniteDifferenceTable fractions = new(one / 3, 2 * one / 3, 1, 4 * one / 3);
ExpectRow(fractions, 1, "1/3", "1/3", "1/3");
ExpectRow(fractions, 2, "0", "0");
ExpectRow(fractions, 3, "0");

// Podstawienie przed i po obliczeniu różnic musi dać te same wyniki.
FiniteDifferenceTable symbolic = new(a, b, Expression.Variable('c'), Expression.Variable('d'));
for (int order = 1; order <= 3; order++)
{
    for (int i = 0; i < example[order].Count; i++)
    {
        Expression result = symbolic[order][i]
            .Substitute('a', 2).Substitute('b', 1).Substitute('c', 4).Substitute('d', 3);
        Check($"podstawienie, rząd {order}, indeks {i}", (result - example[order][i]).IsZero);
    }
}

foreach (Expression[] invalid in new Expression[][] { [1, 2, 3], [1, 2, 3, 4, 5], [1, null!, 3, 4] })
{
    try
    {
        _ = new FiniteDifferenceTable(invalid);
        throw new Exception("Zaakceptowano błędne dane wejściowe tabeli.");
    }
    catch (ArgumentException)
    {
        passed++;
    }
}

// Współczynniki we wzorze Newtona dla przykładu 2, 1, 4, 3.
NewtonPolynomial numeric = new(example);
Expect("wyraz stały", numeric.Coefficients[0], "2");
Expect("współczynnik rzędu 1", numeric.Coefficients[1], "-1");
Expect("współczynnik rzędu 2", numeric.Coefficients[2], "2");
Expect("współczynnik rzędu 3", numeric.Coefficients[3], "-4/3");
Check("wzór Newtona", numeric.ToString() ==
    "2 - (x - 1) + 2(x - 1)(x - 2) - (4/3)(x - 1)(x - 2)(x - 3)");

void CheckInterpolation(string name, FiniteDifferenceTable table)
{
    NewtonPolynomial polynomial = new(table);
    for (int x = 1; x <= 4; x++)
    {
        Expression expected = table[0][x - 1];
        Check($"{name}, P({x})", (polynomial.Evaluate(x) - expected).IsZero);
    }
}

CheckInterpolation("liczby", example);
CheckInterpolation("ułamki", fractions);
CheckInterpolation("wiersz planszy", mixed);
CheckInterpolation("cztery niewiadome", symbolic);

// Sprawdzamy również punkty spoza tabeli oraz rozwinięcie względem zmiennej x.
Expect("P(0)", numeric.Evaluate(0), "15");
Expect("P(5)", numeric.Evaluate(5), "-10");
Expect("P(3/2)", numeric.Evaluate(3 * one / 2), "1/2");
Expression argument = Expression.Variable('x');
Expression expanded = -4 * argument * argument * argument + 30 * argument * argument - 65 * argument + 45;
Check("rozwinięcie 3P(x)", (3 * numeric.Evaluate(argument) - expanded).IsZero);
NewtonPolynomial row = new(mixed);
Expect("symboliczne P(5)", row.Evaluate(5), "4a - 6b + 15");
Expect("podstawienie po interpolacji", row.Evaluate(5).Substitute('a', 2).Substitute('b', 3), "5");

// Zerowe różnice wyższych rzędów nie powinny wprowadzać zbędnych składników.
NewtonPolynomial constant = new(new FiniteDifferenceTable(a, a, a, a));
Expect("wielomian stały", constant.Evaluate(7), "a");
Check("wzór stały", constant.ToString() == "a");
NewtonPolynomial linear = new(fractions);
Expect("wielomian liniowy", linear.Evaluate(5), "5/3");
NewtonPolynomial quadratic = new(new FiniteDifferenceTable(1, 4, 9, 16));
Expect("wielomian kwadratowy", quadratic.Evaluate(5), "25");
NewtonPolynomial zero = new(new FiniteDifferenceTable(0, 0, 0, 0));
Check("wielomian zerowy", zero.ToString() == "0" && zero.Evaluate(argument).IsZero);
NewtonPolynomial missingTerm = new(new FiniteDifferenceTable(1, 1, 3, 7));
Check("zerowa pierwsza różnica", missingTerm.ToString() == "1 + (x - 1)(x - 2)");

// Porównujemy z niezależnym zapisem planszy, żeby wykryć też zamianę wierszy z kolumnami.
void CheckBoard(string name, SudokuBoard source, string[] expected, int unknowns)
{
    BoardInterpolation interpolation = new(source);
    Check($"{name}: liczba wielomianów", interpolation.Rows.Count == 4 && interpolation.Columns.Count == 4);
    Intersection[] points = interpolation.GetIntersections().ToArray();
    Check($"{name}: liczba przecięć", points.Length == 16);
    Check($"{name}: tożsamości", points.Count(point => point.IsSymbolicIdentity) == unknowns);

    for (int i = 1; i <= 4; i++)
    {
        for (int j = 1; j <= 4; j++)
        {
            Intersection point = points.Single(p => p.Row == i && p.Column == j);
            char value = expected[i - 1][j - 1];
            Check($"{name}: P{i}({j}) i Q{j}({i})",
                point.IsConsistent && point.IsSymbolicIdentity == char.IsLetter(value)
                && point.RowValue.ToString() == value.ToString()
                && point.ColumnValue.ToString() == value.ToString()
                && ReferenceEquals(point.Cell, source.GetCell(i, j)));
        }
    }
}

CheckBoard("przykład", board, ["1ab4", "c41d", "e14f", "4gh1"], 8);
CheckBoard("pusta", new SudokuBoard(new int[4, 4]), ["abcd", "efgh", "ijkl", "mnop"], 16);
SudokuBoard full = new(new int[,]
{
    { 1, 2, 3, 4 },
    { 3, 4, 1, 2 },
    { 2, 1, 4, 3 },
    { 4, 3, 2, 1 }
});
CheckBoard("pełna", full, ["1234", "3412", "2143", "4321"], 0);

Intersection firstUnknown = new BoardInterpolation(board).GetIntersections().Single(p => p.Row == 1 && p.Column == 2);
Intersection wrongColumn = firstUnknown with { ColumnValue = b };
Intersection wrongCell = firstUnknown with { RowValue = b, ColumnValue = b };
Check("różne wyniki wielomianów", !wrongColumn.IsConsistent && !wrongColumn.IsSymbolicIdentity);
Check("zgodne wyniki dla niewłaściwego pola", !wrongCell.IsConsistent && !wrongCell.IsSymbolicIdentity);

// Sprawdzamy każdy z 4⁴ możliwych zestawów cyfr w pojedynczym obszarze.
int accepted = 0;
int rejected = 0;
foreach (int first in Enumerable.Range(1, 4))
foreach (int second in Enumerable.Range(1, 4))
foreach (int third in Enumerable.Range(1, 4))
foreach (int fourth in Enumerable.Range(1, 4))
{
    int[] digits = [first, second, third, fourth];
    bool permutation = digits.Distinct().Count() == 4;
    RegionConstraints region = new("Test", first, second, third, fourth);
    ConstraintStatus status = region.Status;
    Check($"obszar {string.Join(", ", digits)}",
        status == (permutation ? ConstraintStatus.Satisfied : ConstraintStatus.Violated));
    if (status == ConstraintStatus.Satisfied)
        accepted++;
    else
        rejected++;
}
Check("pełny zbiór permutacji", accepted == 24 && rejected == 232);

RegionConstraints repeated = new("Powtórzenia", 1, 1, 4, 4);
Check("sama suma nie wystarcza", repeated.Equations[0].Status == ConstraintStatus.Satisfied
    && repeated.Status == ConstraintStatus.Violated);
RegionConstraints outside = new("Poza zakresem", -1, -2, 3, 4);
Check("sam iloczyn nie wystarcza", outside.Equations[3].Status == ConstraintStatus.Satisfied
    && outside.Status == ConstraintStatus.Violated);
RegionConstraints fractional = new("Ułamki", one / 2, 5 * one / 2, 3, 4);
Check("niecałkowite wartości o sumie 10", fractional.Equations[0].Status == ConstraintStatus.Satisfied
    && fractional.Status == ConstraintStatus.Violated);

var sampleRegions = RegionConstraints.FromInterpolation(new BoardInterpolation(board));
Check("12 obszarów po 4 równania", sampleRegions.Count == 12 && sampleRegions.All(r => r.Equations.Count == 4));
Check("niewiadome pozostają nierozstrzygnięte", sampleRegions.All(r => r.Status == ConstraintStatus.Pending));
string[] firstRowEquations = ["a + b + 5 = 10", "ab + 5a + 5b + 4 = 35", "5ab + 4a + 4b = 50", "4ab = 24"];
Check("równania pierwszego wiersza", sampleRegions[0].Equations.Select(e => e.ToString()).SequenceEqual(firstRowEquations));

// Na pustej planszy iloczyn pozwala odczytać dokładnie, które pola trafiły do obszaru.
var emptyRegions = RegionConstraints.FromInterpolation(new BoardInterpolation(new SudokuBoard(new int[4, 4])));
string[] products = ["abcd", "efgh", "ijkl", "mnop", "aeim", "bfjn", "cgko", "dhlp", "abef", "cdgh", "ijmn", "klop"];
for (int i = 0; i < products.Length; i++)
    Expect(emptyRegions[i].Name, emptyRegions[i].Equations[3].Left, products[i]);

var completeRegions = RegionConstraints.FromInterpolation(new BoardInterpolation(full));
Check("48 spełnionych równań", completeRegions.SelectMany(r => r.Equations)
    .Count(e => e.Status == ConstraintStatus.Satisfied) == 48);
SudokuBoard oneBlank = new(new int[,]
{
    { 1, 2, 3, 4 },
    { 3, 4, 0, 2 },
    { 2, 1, 4, 3 },
    { 4, 3, 2, 1 }
});
var partialRegions = RegionConstraints.FromInterpolation(new BoardInterpolation(oneBlank));
Check("jedno puste pole należy do trzech obszarów", partialRegions
    .Where(r => r.Status == ConstraintStatus.Pending).Select(r => r.Name)
    .SequenceEqual(["Wiersz 2", "Kolumna 3", "Kwadrat 2"]));
Check("dziewięć pełnych obszarów", partialRegions.Count(r => r.Status == ConstraintStatus.Satisfied) == 9);

// Po eliminacji w przykładowym sudoku pozostaje jeden parametr h.
AlgebraicAnalysis sample = new(sampleRegions);
Check("brak sprzeczności w przykładzie", sample.Contradiction is null);
Check("uproszczenie pierwszego wiersza", sample.Regions[0].Equations.Select(e => e.ToString())
    .SequenceEqual(["a + b = 5", "ab = 6"]));
Expect("wielomian dwóch niewiadomych", sample.Regions[0].RootPolynomial, "t^2 - 5t + 6");
Check("osiem par kandydatów", sample.Candidates.Count == 8
    && sample.Candidates.Values.All(values => values.SequenceEqual([2, 3])));
Check("brak nieuprawnionych przypisań", sample.ForcedValues.Count == 0 && board.UnknownCount == 8);
Check("jeden parametr", sample.Relations.Count == 7 && !sample.Relations.ContainsKey('h'));
foreach (char symbol in "ade")
    Expect($"zależność {symbol}", sample.Relations[symbol], "h");
foreach (char symbol in "bcfg")
    Expect($"zależność {symbol}", sample.Relations[symbol], "-h + 5");

// Obie wartości parametru muszą spełniać wszystkie wyjściowe równania.
foreach (int h in new[] { 2, 3 })
{
    foreach (Equation equation in sampleRegions.SelectMany(region => region.Equations))
    {
        Expression residual = equation.Residual;
        foreach (char symbol in residual.Variables)
            if (sample.Relations.TryGetValue(symbol, out Expression? relation))
                residual = residual.Substitute(symbol, relation);
        Check($"h = {h}, {equation}", residual.Substitute('h', h).IsZero);
    }
}

AlgebraicAnalysis single = new(partialRegions);
Check("pojedyncze pole", single.Contradiction is null && single.ForcedValues.Count == 1
    && single.ForcedValues['a'] == 1 && oneBlank.GetCell(2, 3).Symbol == 'a');
AlgebraicAnalysis finished = new(completeRegions);
Check("pełna plansza bez niewiadomych", finished.Contradiction is null && finished.Candidates.Count == 0);
AlgebraicAnalysis empty = new(emptyRegions);
Check("pusta plansza bez wymuszeń", empty.Contradiction is null && empty.Candidates.Count == 16
    && empty.Candidates.Values.All(values => values.SequenceEqual([1, 2, 3, 4])));
Expect("cztery niewiadome", empty.Regions[0].RootPolynomial, "t^4 - 10t^3 + 35t^2 - 50t + 24");

// W każdym obszarze są dwa puste pola. Dopiero połączenie równań ustala kolejność.
SolverState linkedState = new(new SudokuBoard(new int[,]
{
    { 0, 2, 0, 4 },
    { 0, 4, 1, 0 },
    { 2, 0, 0, 3 },
    { 4, 0, 2, 0 }
}));
AlgebraicAnalysis linked = linkedState.Analysis;
Check("połączone równania", linked.Contradiction is null && linked.ForcedValues.Count == 8);
int[] expectedDigits = [1, 3, 3, 2, 1, 4, 3, 1];
for (int i = 0; i < expectedDigits.Length; i++)
    Check($"wartość pola {i + 1}", linked.ForcedValues[(char)('a' + i)] == expectedDigits[i]);

// Poprawny format i brak powtórzeń, ale pierwsze puste pole wymaga czwórki zajętej w kolumnie.
SolverState impossibleState = new(new SudokuBoard(new int[,]
{
    { 1, 2, 3, 0 },
    { 0, 0, 0, 4 },
    { 0, 0, 0, 0 },
    { 0, 0, 0, 0 }
}));
AlgebraicAnalysis impossible = impossibleState.Analysis;
Check("pusta dziedzina", impossible.Contradiction is not null && impossible.ForcedValues.Count == 0);
AlgebraicAnalysis conflictingSums = new([new("A", a, b, 1, 4), new("B", a, b, 2, 4)]);
Check("sprzeczne sumy przy niepustej dziedzinie", conflictingSums.Contradiction is not null
    && conflictingSums.ForcedValues.Count == 0);
Expression c = Expression.Variable('c');
AlgebraicAnalysis conflictingProducts = new([new("A", a, b, 1, 4), new("B", b, c, 1, 4), new("C", c, a, 1, 4)]);
Check("sumy dają po 5/2, lecz iloczyny są sprzeczne", conflictingProducts.Contradiction is not null
    && conflictingProducts.ForcedValues.Count == 0);
AlgebraicAnalysis badDigits = new([repeated]);
Check("niezerowa reszta dzielenia", badDigits.Contradiction is not null);

// Ograniczenie na c zawęża h, a tym samym również rozpatrywane wcześniej a.
Expression parameter = Expression.Variable('h');
RegionConstraints[] sharedParameter =
[
    new("A", a, parameter, 1, 4),
    new("B", c, parameter, 1, 4),
    new("C", c, Expression.Variable('e'), Expression.Variable('f'), 2)
];
foreach (var system in new[] { sharedParameter, sharedParameter.Reverse().ToArray() })
{
    AlgebraicAnalysis shared = new(system);
    Check("wspólny parametr niezależnie od kolejności równań", shared.Contradiction is null
        && shared.ForcedValues['h'] == 2 && shared.ForcedValues['c'] == 3 && shared.ForcedValues['a'] == 3);
}

// Porównujemy ponowne obliczenia z bezpośrednim podstawieniem do starych wzorów.
void CheckUpdate(SolverState before, SolverState after)
{
    Expression SubstituteValues(Expression expression)
    {
        foreach (var (symbol, digit) in before.Analysis.ForcedValues)
            expression = expression.Substitute(symbol, digit);
        return expression;
    }

    Check("liczba pozostałych pól", after.Board.UnknownCount ==
        before.Board.UnknownCount - before.Analysis.ForcedValues.Count);
    Check("spójność przecięć po aktualizacji", after.Intersections.Count == 16 &&
        after.Intersections.All(p => p.IsConsistent && ReferenceEquals(p.Cell, after.Board.GetCell(p.Row, p.Column))));
    foreach (Intersection point in before.Intersections)
    {
        Cell current = after.Board.GetCell(point.Row, point.Column);
        if (point.Cell.Symbol is char symbol && before.Analysis.ForcedValues.TryGetValue(symbol, out int digit))
            Check($"wstawienie {symbol}", current.Value == digit && current.Symbol is null);
        else
            Check($"zachowanie pola ({point.Row}, {point.Column})",
                current.Value == point.Cell.Value && current.Symbol == point.Cell.Symbol);
    }

    var oldPolynomials = before.Interpolation.Rows.Concat(before.Interpolation.Columns);
    var newPolynomials = after.Interpolation.Rows.Concat(after.Interpolation.Columns);
    foreach (var (previous, current) in oldPolynomials.Zip(newPolynomials))
    {
        for (int order = 0; order < 4; order++)
            Check($"współczynnik rzędu {order} po aktualizacji",
                (SubstituteValues(previous.Coefficients[order]) - current.Coefficients[order]).IsZero);
    }
    foreach (var (previous, current) in before.Regions.Zip(after.Regions))
    {
        foreach (var (oldEquation, newEquation) in previous.Equations.Zip(current.Equations))
            Check($"{current.Name}, {newEquation.Name} po aktualizacji",
                (SubstituteValues(oldEquation.Residual) - newEquation.Residual).IsZero);
    }
}

var (solved, solveConflict) = linkedState.ApplyForcedValues();
Check("pełna aktualizacja", solveConflict is null && solved.Board.UnknownCount == 0
    && solved.Regions.All(r => r.Status == ConstraintStatus.Satisfied));
Check("pusta analiza po wypełnieniu", solved.Analysis.Candidates.Count == 0
    && solved.Analysis.Relations.Count == 0 && solved.Analysis.Regions.All(r => r.Equations.Count == 0));
Check("poprzednia wersja niezmieniona", linkedState.Board.UnknownCount == 8
    && linkedState.Board.GetCell(1, 1).Symbol == 'a' && linkedState.Intersections.All(p => p.IsConsistent));
CheckUpdate(linkedState, solved);
Check("pełna plansza bez ponownego wpisywania", solved.ApplyForcedValues() == (solved, null));

// Pierwsza litera znika, pozostałe niewiadome zachowują nazwy b–i.
SolverState partial = new(new SudokuBoard(new int[,]
{
    { 0, 0, 0, 4 },
    { 0, 4, 1, 0 },
    { 0, 1, 4, 0 },
    { 4, 0, 0, 1 }
}));
var (updated, partialConflict) = partial.ApplyForcedValues();
Check("tylko jedno wymuszenie", partialConflict is null && updated.Board.UnknownCount == 8
    && updated.Board.GetCell(1, 1).Value == 1 && updated.Board.GetCell(1, 2).Symbol == 'b');
CheckUpdate(partial, updated);
Check("nowe dziedziny bez rozwiązanej litery", updated.Analysis.Candidates.Keys.Order().SequenceEqual("bcdefghi")
    && updated.Analysis.Candidates.Values.All(values => values.SequenceEqual([2, 3])));
Check("uproszczone równania po wpisaniu jedynki", updated.Analysis.Regions[0].Equations
    .Select(e => e.ToString()).SequenceEqual(["b + c = 5", "bc = 6"]));
Check("bez zgadywania", updated.ApplyForcedValues() == (updated, null));
var (unchanged, conflict) = impossibleState.ApplyForcedValues();
Check("sprzeczność blokuje wpisy", conflict is not null && unchanged == impossibleState);

// Pętla kończy się również wtedy, gdy żadna wartość nie jest wymuszona.
SolverResult initialStop = SudokuSolver.SolveBasic(board);
Check("brak postępu bez zgadywania", initialStop.Status == SolverStatus.Stalled
    && initialStop.Iterations == 0 && initialStop.Contradiction is null && initialStop.FinalState.Board == board);
SolverResult blank = SudokuSolver.SolveBasic(new SudokuBoard(new int[4, 4]));
Check("pusta plansza bez zapętlenia", blank.Status == SolverStatus.Stalled && blank.Iterations == 0
    && blank.FinalState.CandidateCount == 64);
SolverResult alreadySolved = SudokuSolver.Solve(full);
Check("pełna plansza zweryfikowana od razu", alreadySolved.Status == SolverStatus.Solved
    && alreadySolved.Iterations == 0 && alreadySolved.FinalState.Board == full);
SolverResult immediateConflict = SudokuSolver.Solve(impossibleState.Board);
Check("sprzeczność przy pierwszej analizie", immediateConflict.Status == SolverStatus.Contradiction
    && immediateConflict.Iterations == 0 && immediateConflict.Contradiction is not null);
SolverResult noPlace = SudokuSolver.Solve(new SudokuBoard(new int[,]
{
    { 0, 0, 3, 0 },
    { 0, 4, 0, 0 },
    { 3, 0, 0, 0 },
    { 0, 0, 0, 0 }
}));
Check("brak miejsca na trójkę w drugim wierszu", noPlace.Status == SolverStatus.Contradiction
    && noPlace.FinalState.Analysis.Contradiction is null && noPlace.Contradiction is not null);

SolverResult twoSteps = SudokuSolver.Solve(new SudokuBoard(new int[,]
{
    { 0, 2, 3, 0 },
    { 0, 0, 0, 2 },
    { 0, 1, 0, 0 },
    { 4, 0, 0, 0 }
}));
Check("rozwiązanie w dwóch krokach", twoSteps.Status == SolverStatus.Solved
    && twoSteps.History.Select(s => s.Board.UnknownCount).SequenceEqual([11, 9, 0]));
Check("weryfikacja całej planszy", twoSteps.FinalState.Regions.SelectMany(r => r.Equations)
    .Count(e => e.Status == ConstraintStatus.Satisfied) == 48);
foreach (Intersection point in twoSteps.FinalState.Intersections)
    Check($"rozwiązanie pola ({point.Row}, {point.Column})", point.Cell.Value == full.GetCell(point.Row, point.Column).Value);

SolverResult propagation = SudokuSolver.SolveBasic(new SudokuBoard(new int[,]
{
    { 0, 0, 0, 4 },
    { 0, 0, 0, 0 },
    { 0, 1, 0, 0 },
    { 4, 0, 0, 1 }
}));
Check("zawężenie dziedzin bez zmiany planszy", propagation.History[0].Board == propagation.History[1].Board
    && propagation.History[0].CandidateCount > propagation.History[1].CandidateCount);
Check("wpisanie wartości po zawężeniu", propagation.Status == SolverStatus.Stalled
    && propagation.History.Select(s => s.Board.UnknownCount).SequenceEqual([12, 12, 10])
    && propagation.Contradiction is null);

foreach (SolverResult run in new[] { twoSteps, propagation, SudokuSolver.Solve(partial.Board) })
{
    Check("ograniczona liczba kroków", run.Iterations <= run.History[0].CandidateCount);
    for (int step = 1; step <= run.Iterations; step++)
    {
        SolverState previous = run.History[step - 1];
        SolverState current = run.History[step];
        Check("ścisły postęp", current.CandidateCount < previous.CandidateCount);
        Check("wykluczone cyfry nie wracają", current.Analysis.Candidates.All(pair =>
            pair.Value.All(digit => previous.Analysis.Candidates[pair.Key].Contains(digit))));
        Check("wartości wpisane zgodnie z analizą", previous.Analysis.ForcedValues.Count ==
            previous.Board.UnknownCount - current.Board.UnknownCount);
    }
}

// Niezależna kontrola wyników iloczynu: bez korzystania z równań solvera.
void CheckSolutions(LagrangeElimination elimination, int expectedCount)
{
    HashSet<string> unique = new();
    SudokuBoard source = elimination.Source.Board;
    Check($"liczba składników: {expectedCount}", elimination.Solutions.Count == expectedCount);
    foreach (var solution in elimination.Solutions)
    {
        int[] digits = new int[16];
        List<int>[] groups = Enumerable.Range(0, 12).Select(_ => new List<int>()).ToArray();
        for (int i = 0; i < 4; i++)
        {
            for (int j = 0; j < 4; j++)
            {
                Cell cell = source.GetCell(i + 1, j + 1);
                int digit = cell.Value ?? solution[cell.Symbol!.Value];
                digits[4 * i + j] = digit;
                groups[i].Add(digit);
                groups[4 + j].Add(digit);
                groups[8 + 2 * (i / 2) + j / 2].Add(digit);
            }
        }
        Check("poprawna i niepowtarzająca się plansza", unique.Add(string.Concat(digits))
            && groups.All(group => group.Order().SequenceEqual([1, 2, 3, 4])));
    }
}

Check("zatrzymanie pętli nie oznacza zera rozwiązań", initialStop.SolutionCount is null);
SolverResult ambiguous = SudokuSolver.Solve(board);
Check("dwa rozwiązania bez wpisywania wariantu", ambiguous.Status == SolverStatus.MultipleSolutions
    && ambiguous.SolutionCount == 2 && ambiguous.FinalState.Board.UnknownCount == 8);
CheckSolutions(ambiguous.Elimination!, 2);
Check("oba pierwiastki parametru h", ambiguous.Elimination!.Candidates['h'].SequenceEqual([2, 3]));
SolverResult allSolutions = SudokuSolver.Solve(blank.FinalState.Board);
Check("pusta plansza ma 288 rozwiązań", allSolutions.Status == SolverStatus.MultipleSolutions
    && allSolutions.SolutionCount == 288 && allSolutions.FinalState.Board.UnknownCount == 16);
CheckSolutions(allSolutions.Elimination!, 288);
Check("każda cyfra możliwa w każdym polu", allSolutions.Elimination!.Candidates.Count == 16
    && allSolutions.Elimination.Candidates.Values.All(set => set.SequenceEqual([1, 2, 3, 4])));

// Sprawdzamy też samą eliminację dla układów, które pętla rozpoznaje wcześniej.
CheckSolutions(new LagrangeElimination(twoSteps.History[0]), 1);
CheckSolutions(new LagrangeElimination(alreadySolved.FinalState), 1);
CheckSolutions(new LagrangeElimination(noPlace.History[0]), 0);
CheckSolutions(new LagrangeElimination(impossibleState), 0);
Check("rozwiązanie jednoznaczne bez dodatkowej eliminacji", twoSteps.SolutionCount == 1
    && twoSteps.Elimination is null && alreadySolved.SolutionCount == 1);
Check("sprzeczność to zero rozwiązań", immediateConflict.SolutionCount == 0 && noPlace.SolutionCount == 0);
SolverResult afterPropagation = SudokuSolver.Solve(propagation.History[0].Board);
CheckSolutions(afterPropagation.Elimination!, 4);
Check("liczenie po częściowym uzupełnieniu", afterPropagation.SolutionCount == 4
    && afterPropagation.Elimination!.Source.Board.UnknownCount == 10);

SolverResult common = SudokuSolver.Solve(new SudokuBoard(new int[,]
{
    { 0, 0, 0, 0 },
    { 3, 0, 1, 0 },
    { 2, 0, 0, 0 },
    { 0, 3, 2, 0 }
}));
CheckSolutions(common.Elimination!, 3);
Check("wspólne wartości w trzech rozwiązaniach", common.Status == SolverStatus.MultipleSolutions
    && common.SolutionCount == 3 && common.FinalState.Board.UnknownCount == 7);
foreach (Intersection point in common.Elimination!.Source.Intersections)
{
    if (point.Cell.Symbol is not char symbol)
        continue;
    Cell current = common.FinalState.Board.GetCell(point.Row, point.Column);
    int[] support = common.Elimination.Solutions.Select(s => s[symbol]).Distinct().Order().ToArray();
    Check($"dokładna dziedzina {symbol}", support.Length == 1
        ? current.Value == support[0]
        : current.Symbol == symbol && common.FinalState.Analysis.Candidates[symbol].SequenceEqual(support));
}

Console.WriteLine($"Test obszaru: {accepted} poprawne permutacje, odrzucono {rejected} niepoprawne czwórki.");
Console.WriteLine($"Liczba zaliczonych testów: {passed}");
