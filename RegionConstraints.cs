using Sudoku.Algebra;

namespace Sudoku;

public enum ConstraintStatus { Pending, Satisfied, Violated }

public sealed record Equation(string Name, Expression Left, Expression Right)
{
    public Expression Residual => Left - Right;

    // Równanie zawierające niewiadome pozostaje do rozwiązania.
    public ConstraintStatus Status
    {
        get
        {
            Expression difference = Residual;
            if (!difference.IsConstant)
                return ConstraintStatus.Pending;

            return difference.IsZero ? ConstraintStatus.Satisfied : ConstraintStatus.Violated;
        }
    }

    public override string ToString() => $"{Left} = {Right}";
}

public sealed class RegionConstraints
{
    public string Name { get; }
    public IReadOnlyList<Expression> Values { get; }
    public IReadOnlyList<Equation> Equations { get; }

    public RegionConstraints(string name, Expression a, Expression b, Expression c, Expression d)
    {
        Name = name;
        Values = Array.AsReadOnly<Expression>([a, b, c, d]);

        // Porównujemy współczynniki (t-a)(t-b)(t-c)(t-d) z t⁴ - 10t³ + 35t² - 50t + 24.
        // Zgodność wszystkich czterech oznacza te same pierwiastki z tymi samymi krotnościami.
        Equations = Array.AsReadOnly<Equation>(
        [
            new("Suma", a + b + c + d, 10),
            new("Suma iloczynów par", a*b + a*c + a*d + b*c + b*d + c*d, 35),
            new("Suma iloczynów trójek", a*b*c + a*b*d + a*c*d + b*c*d, 50),
            new("Iloczyn", a*b*c*d, 24)
        ]);
    }

    public ConstraintStatus Status
    {
        get
        {
            if (Equations.Any(equation => equation.Status == ConstraintStatus.Violated))
                return ConstraintStatus.Violated;
            if (Equations.Any(equation => equation.Status == ConstraintStatus.Pending))
                return ConstraintStatus.Pending;
            return ConstraintStatus.Satisfied;
        }
    }

    public static IReadOnlyList<RegionConstraints> FromInterpolation(BoardInterpolation interpolation)
    {
        ArgumentNullException.ThrowIfNull(interpolation);
        List<RegionConstraints> regions = new();

        void AddLines(string name, IReadOnlyList<NewtonPolynomial> lines)
        {
            for (int i = 0; i < lines.Count; i++)
            {
                NewtonPolynomial p = lines[i];
                regions.Add(new RegionConstraints($"{name} {i + 1}",
                    p.Evaluate(1), p.Evaluate(2), p.Evaluate(3), p.Evaluate(4)));
            }
        }

        AddLines("Wiersz", interpolation.Rows);
        AddLines("Kolumna", interpolation.Columns);

        // Kwadrat korzysta z dwóch sąsiednich wielomianów wierszy.
        // Indeksy listy zaczynają się od 0, argumenty wielomianu od 1.
        int box = 1;
        for (int row = 0; row < SudokuBoard.Size; row += SudokuBoard.BoxSize)
        {
            NewtonPolynomial top = interpolation.Rows[row];
            NewtonPolynomial bottom = interpolation.Rows[row + 1];
            for (int x = 1; x <= SudokuBoard.Size; x += SudokuBoard.BoxSize)
            {
                regions.Add(new RegionConstraints($"Kwadrat {box++}",
                    top.Evaluate(x), top.Evaluate(x + 1), bottom.Evaluate(x), bottom.Evaluate(x + 1)));
            }
        }

        return regions.AsReadOnly();
    }
}
