using Sudoku.Algebra;

namespace Sudoku;

public sealed class BoardInterpolation
{
    private readonly SudokuBoard board;
    public IReadOnlyList<NewtonPolynomial> Rows { get; }
    public IReadOnlyList<NewtonPolynomial> Columns { get; }

    public BoardInterpolation(SudokuBoard board)
    {
        ArgumentNullException.ThrowIfNull(board);
        this.board = board;

        NewtonPolynomial[] rows = new NewtonPolynomial[SudokuBoard.Size];
        NewtonPolynomial[] columns = new NewtonPolynomial[SudokuBoard.Size];
        for (int line = 1; line <= SudokuBoard.Size; line++)
        {
            Expression[] row = new Expression[SudokuBoard.Size];
            Expression[] column = new Expression[SudokuBoard.Size];
            for (int position = 1; position <= SudokuBoard.Size; position++)
            {
                row[position - 1] = board.GetCell(line, position).AsExpression;
                column[position - 1] = board.GetCell(position, line).AsExpression;
            }

            rows[line - 1] = new NewtonPolynomial(new FiniteDifferenceTable(row));
            columns[line - 1] = new NewtonPolynomial(new FiniteDifferenceTable(column));
        }

        Rows = Array.AsReadOnly(rows);
        Columns = Array.AsReadOnly(columns);
    }

    public IEnumerable<Intersection> GetIntersections()
    {
        for (int row = 1; row <= SudokuBoard.Size; row++)
        {
            for (int column = 1; column <= SudokuBoard.Size; column++)
            {
                // Dla pola (i, j) porównujemy Pi(j) z Qj(i).
                Expression rowValue = Rows[row - 1].Evaluate(column);
                Expression columnValue = Columns[column - 1].Evaluate(row);
                yield return new Intersection(row, column, board.GetCell(row, column), rowValue, columnValue);
            }
        }
    }
}

public sealed record Intersection(int Row, int Column, Cell Cell, Expression RowValue, Expression ColumnValue)
{
    // Nawet dwa zgodne wyniki mogą odnosić się do niewłaściwego pola.
    public bool IsConsistent => (RowValue - ColumnValue).IsZero && (RowValue - Cell.AsExpression).IsZero;
    public bool IsSymbolicIdentity => Cell.Symbol.HasValue && IsConsistent;
}
