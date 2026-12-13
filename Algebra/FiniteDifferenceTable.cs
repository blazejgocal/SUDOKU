namespace Sudoku.Algebra;

public sealed class FiniteDifferenceTable
{
    private readonly IReadOnlyList<Expression>[] rows = new IReadOnlyList<Expression>[SudokuBoard.Size];

    public FiniteDifferenceTable(params Expression[] values)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (values.Length != SudokuBoard.Size || values.Any(value => value is null))
            throw new ArgumentException("Tabela wymaga czterech wartości lub wyrażeń.", nameof(values));

        // Rząd 0 to kopia danych wejściowych. Kolejne rzędy mają po 3, 2 i 1 element.
        rows[0] = Array.AsReadOnly(values.ToArray());
        for (int order = 1; order < rows.Length; order++)
        {
            IReadOnlyList<Expression> previous = rows[order - 1];
            Expression[] differences = new Expression[previous.Count - 1];
            for (int i = 0; i < differences.Length; i++)
                differences[i] = previous[i + 1] - previous[i];

            rows[order] = Array.AsReadOnly(differences);
        }
    }

    // Na przykład table[2][0] to pierwsza różnica drugiego rzędu.
    public IReadOnlyList<Expression> this[int order] => rows[order];
}
