using System.Text;

namespace Sudoku.Algebra;

// Interpolacja w czterech równoodległych punktach x = 1, 2, 3, 4.
public sealed class NewtonPolynomial
{
    public FiniteDifferenceTable Differences { get; }
    public IReadOnlyList<Expression> Coefficients { get; }

    public NewtonPolynomial(FiniteDifferenceTable table)
    {
        ArgumentNullException.ThrowIfNull(table);
        Differences = table;

        // Pierwszy element każdego rzędu dzielimy przez silnię numeru rzędu.
        Coefficients = Array.AsReadOnly<Expression>(
            [table[0][0], table[1][0], table[2][0] / 2, table[3][0] / 6]);
    }

    public Expression Evaluate(Expression x)
    {
        ArgumentNullException.ThrowIfNull(x);

        Expression result = Coefficients[0];
        Expression product = 1;
        for (int order = 1; order < Coefficients.Count; order++)
        {
            // Zachowujemy poprzednie czynniki, np. (x - 1)(x - 2) dla rzędu 2.
            product *= x - order;
            result += Coefficients[order] * product;
        }
        return result;
    }

    public override string ToString()
    {
        StringBuilder formula = new();
        string factors = "";
        for (int order = 0; order < Coefficients.Count; order++)
        {
            if (order > 0)
                factors += $"(x - {order})";

            Expression coefficient = Coefficients[order];
            if (coefficient.IsZero)
                continue;

            bool negative = coefficient.HasLeadingMinus;
            if (formula.Length > 0)
                formula.Append(negative ? " - " : " + ");
            else if (negative)
                formula.Append('-');

            string value = (negative ? -coefficient : coefficient).ToString();
            if (order == 0)
                formula.Append(value);
            else if (value != "1")
                formula.Append(value.Contains(' ') || value.Contains('/') ? $"({value})" : value);

            formula.Append(factors);
        }
        return formula.Length == 0 ? "0" : formula.ToString();
    }
}
