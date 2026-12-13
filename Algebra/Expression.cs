using System.Numerics;

namespace Sudoku.Algebra;

// Ułamek dwóch wielomianów o całkowitych współczynnikach.
public sealed class Expression
{
    private readonly Polynomial numerator;
    private readonly Polynomial denominator;
    private static readonly Polynomial One = new(1);

    private Expression(Polynomial numerator, Polynomial denominator)
    {
        if (denominator.IsZero)
            throw new DivideByZeroException("Mianownik wyrażenia jest równy zero.");

        // Skracamy tylko przez wspólny dzielnik liczbowy. Usunięcie litery
        // z mianownika mogłoby dopuścić niedozwolone podstawienie, np. a = 0 w a/a.
        BigInteger gcd = BigInteger.GreatestCommonDivisor(
            numerator.CoefficientGcd(), denominator.CoefficientGcd());
        if (denominator.Terms.First().Value.Sign < 0)
            gcd = -gcd;

        this.numerator = numerator.DivideExactly(gcd);
        this.denominator = denominator.DivideExactly(gcd);
    }

    public static Expression Variable(char symbol)
    {
        if (symbol < 'a' || symbol > 'z')
            throw new ArgumentException("Niewiadoma musi być literą od a do z.", nameof(symbol));
        return new Expression(new Polynomial(1, symbol.ToString()), One);
    }

    public static implicit operator Expression(int value) => new(new Polynomial(value), One);
    public static implicit operator Expression(BigInteger value) => new(new Polynomial(value), One);

    public static Expression operator +(Expression left, Expression right) =>
        new(left.numerator * right.denominator + right.numerator * left.denominator,
            left.denominator * right.denominator);

    public static Expression operator -(Expression value) =>
        new(new Polynomial(-1) * value.numerator, value.denominator);

    public static Expression operator -(Expression left, Expression right) => left + (-right);

    public static Expression operator *(Expression left, Expression right) =>
        new(left.numerator * right.numerator, left.denominator * right.denominator);

    public static Expression operator /(Expression left, Expression right)
    {
        Polynomial top = left.numerator * right.denominator;
        Polynomial bottom = left.denominator * right.numerator;

        // Przy odwracaniu ułamka zachowujemy warunek, że jego pierwotny
        // mianownik nie może być zerem, również po późniejszym podstawieniu.
        if (!right.denominator.IsConstant)
            return new Expression(top * right.denominator, bottom * right.denominator);
        return new Expression(top, bottom);
    }

    public Expression Substitute(char symbol, Expression replacement)
    {
        Expression Evaluate(Polynomial polynomial)
        {
            Expression sum = 0;
            foreach (var (variables, coefficient) in polynomial.Terms)
            {
                Expression term = coefficient;
                foreach (char letter in variables)
                    term *= letter == symbol ? replacement : Variable(letter);
                sum += term;
            }
            return sum;
        }

        return Evaluate(numerator) / Evaluate(denominator);
    }

    public bool IsZero => numerator.IsZero;
    public bool IsConstant => numerator.IsConstant && denominator.IsConstant;
    public IEnumerable<char> Variables => numerator.Terms.Concat(denominator.Terms)
        .SelectMany(term => term.Key).Distinct().Order();

    internal bool HasLeadingMinus => !numerator.HasSeveralTerms && denominator.IsConstant
        && !IsZero && numerator.Terms.First().Value.Sign < 0;

    public override string ToString()
    {
        if (denominator.IsConstant && denominator.Terms.First().Value.IsOne)
            return numerator.ToString();

        string top = numerator.HasSeveralTerms ? $"({numerator})" : numerator.ToString();
        string bottom = denominator.IsConstant ? denominator.ToString() : $"({denominator})";
        return $"{top}/{bottom}";
    }
}
