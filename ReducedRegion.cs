using Sudoku.Algebra;

namespace Sudoku;

// Po usunięciu znanych pól zostają równania tylko dla niewiadomych obszaru.
public sealed class ReducedRegion
{
    public string Name { get; }
    public IReadOnlyList<Equation> Equations { get; }
    public Expression RootPolynomial { get; }
    public bool HasContradiction { get; }

    public ReducedRegion(RegionConstraints region)
    {
        Name = region.Name;
        Equation[] equations = region.Equations.ToArray();
        int count = equations.Length;
        foreach (Expression value in region.Values.Where(v => v.IsConstant))
        {
            // Dzielimy obie strony tożsamości wielomianowej przez (t - value).
            // Dla sum symetrycznych po usunięciu v mamy e'[k] = e[k] - v * e'[k-1].
            Expression left = 1;
            Expression right = 1;
            for (int i = 0; i < count; i++)
            {
                left = equations[i].Left - value * left;
                right = equations[i].Right - value * right;
                equations[i] = new Equation(equations[i].Name, left, right);
            }

            // Niezerowa reszta oznacza, że znanej wartości nie można usunąć
            // z obu stron, np. gdy ta sama cyfra występuje po raz drugi.
            if (!left.IsZero || !right.IsZero)
                HasContradiction = true;
            count--;
        }

        Equations = Array.AsReadOnly(equations[..count]);
        // Dla dwóch pól o sumie S i iloczynie P każde jest pierwiastkiem t² - St + P.
        Expression t = Expression.Variable('t');
        Expression polynomial = 1;
        for (int i = 0; i < count; i++)
        {
            Expression coefficient = equations[i].Right;
            polynomial = polynomial * t + (i % 2 == 0 ? -coefficient : coefficient);
        }
        RootPolynomial = polynomial;
    }
}
