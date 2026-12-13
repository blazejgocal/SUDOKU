namespace Sudoku;

public class SudokuBoard
{
    public const int Size = 4;
    public const int BoxSize = 2;
    private readonly Cell[,] cells = new Cell[Size, Size];

    public int UnknownCount { get; }

    public SudokuBoard(int[,] input)
    {
        ValidateInput(input);

        for (int row = 0; row < Size; row++)
        {
            for (int column = 0; column < Size; column++)
            {
                int value = input[row, column];
                if (value == 0)
                {
                    // Kolejne zera dostają litery a, b, c, ... w kolejności czytania.
                    char symbol = (char)('a' + UnknownCount);
                    cells[row, column] = new Cell(symbol);
                    UnknownCount++;
                }
                else
                {
                    cells[row, column] = new Cell(value);
                }
            }
        }
    }

    // Budujemy nową planszę bez ponownego nadawania liter nierozwiązanym polom.
    internal SudokuBoard(SudokuBoard previous, IReadOnlyDictionary<char, int> forcedValues)
    {
        int[,] digits = new int[Size, Size];
        for (int row = 0; row < Size; row++)
        {
            for (int column = 0; column < Size; column++)
            {
                Cell cell = previous.cells[row, column];
                if (cell.Symbol is char symbol && forcedValues.TryGetValue(symbol, out int digit))
                {
                    if (digit < 1 || digit > Size)
                        throw new ArgumentOutOfRangeException(nameof(forcedValues), $"Niedozwolona wartość {symbol} = {digit}.");
                    cell = new Cell(digit);
                }

                cells[row, column] = cell;
                digits[row, column] = cell.Value ?? 0;
                if (cell.Symbol.HasValue)
                    UnknownCount++;
            }
        }

        ValidateInput(digits);
    }

    public Cell GetCell(int row, int column)
    {
        if (row < 1 || row > Size)
            throw new ArgumentOutOfRangeException(nameof(row), "Numer wiersza musi być od 1 do 4.");
        if (column < 1 || column > Size)
            throw new ArgumentOutOfRangeException(nameof(column), "Numer kolumny musi być od 1 do 4.");

        // Pozycje w sudoku liczymy od 1, a indeksy tablicy w C# od 0.
        return cells[row - 1, column - 1];
    }

    public void Display()
    {
        for (int row = 1; row <= Size; row++)
        {
            if (row == BoxSize + 1)
                Console.WriteLine("-----+-----");

            Console.WriteLine($"{GetCell(row, 1)}  {GetCell(row, 2)} | {GetCell(row, 3)}  {GetCell(row, 4)}");
        }
    }

    private static void ValidateInput(int[,] input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.GetLength(0) != Size || input.GetLength(1) != Size)
            throw new ArgumentException("Plansza musi mieć 4 wiersze i 4 kolumny.");

        // Drugi indeks to cyfra od 1 do 4. Indeks 0 zostawiamy wolny.
        bool[,] seenInRow = new bool[Size, Size + 1];
        bool[,] seenInColumn = new bool[Size, Size + 1];
        bool[,] seenInBox = new bool[Size, Size + 1];

        for (int row = 0; row < Size; row++)
        {
            for (int column = 0; column < Size; column++)
            {
                int value = input[row, column];
                if (value == 0)
                    continue;

                if (value < 1 || value > Size)
                    throw new ArgumentException($"Pole ({row + 1}, {column + 1}) zawiera {value}. Dozwolone są liczby od 0 do 4.");

                // Dzielenie całkowite grupuje pola w kwadraty 2 × 2, kolejno 0, 1, 2, 3.
                int box = (row / BoxSize) * BoxSize + column / BoxSize;
                if (seenInRow[row, value])
                    throw new ArgumentException($"Liczba {value} powtarza się w wierszu {row + 1}.");
                if (seenInColumn[column, value])
                    throw new ArgumentException($"Liczba {value} powtarza się w kolumnie {column + 1}.");
                if (seenInBox[box, value])
                    throw new ArgumentException($"Liczba {value} powtarza się w kwadracie {box + 1}.");

                seenInRow[row, value] = true;
                seenInColumn[column, value] = true;
                seenInBox[box, value] = true;
            }
        }
    }
}
