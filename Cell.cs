using Sudoku.Algebra;

namespace Sudoku;

public class Cell
{
    public int? Value { get; }
    public char? Symbol { get; }
    public Expression AsExpression { get; }

    // Każde pole przechowuje albo liczbę, albo literę oznaczającą niewiadomą.
    internal Cell(int value)
    {
        Value = value;
        AsExpression = value;
    }

    internal Cell(char symbol)
    {
        Symbol = symbol;
        AsExpression = Expression.Variable(symbol);
    }

    public override string ToString()
    {
        return Value is int number ? number.ToString() : $"{Symbol}";
    }
}
