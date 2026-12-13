using System.Numerics;
using System.Text;

namespace Sudoku.Algebra;

// Klucz to uporządkowane litery jednomianu: "aab" oznacza a²b, a "" liczbę stałą.
internal sealed class Polynomial
{
    private readonly Dictionary<string, BigInteger> terms = new();

    public Polynomial(BigInteger coefficient, string variables = "")
    {
        AddTerm(variables, coefficient);
    }

    public bool IsZero => terms.Count == 0;
    public bool IsConstant => IsZero || terms.ContainsKey("") && terms.Count == 1;
    public bool HasSeveralTerms => terms.Count > 1;

    // Najpierw wyższe stopnie, potem kolejność alfabetyczna. Stała trafia na koniec.
    public IEnumerable<KeyValuePair<string, BigInteger>> Terms =>
        terms.OrderByDescending(term => term.Key.Length)
             .ThenBy(term => term.Key, StringComparer.Ordinal);

    private void AddTerm(string variables, BigInteger coefficient)
    {
        BigInteger sum = terms.GetValueOrDefault(variables) + coefficient;
        if (sum.IsZero)
            terms.Remove(variables);
        else
            terms[variables] = sum;
    }

    public static Polynomial operator +(Polynomial left, Polynomial right)
    {
        Polynomial result = new(0);
        foreach (var (variables, coefficient) in left.terms)
            result.AddTerm(variables, coefficient);
        foreach (var (variables, coefficient) in right.terms)
            result.AddTerm(variables, coefficient);
        return result;
    }

    public static Polynomial operator *(Polynomial left, Polynomial right)
    {
        Polynomial result = new(0);
        foreach (var (first, a) in left.terms)
        {
            foreach (var (second, b) in right.terms)
            {
                // Dzięki sortowaniu ab i ba trafią do tego samego jednomianu.
                string variables = new string((first + second).Order().ToArray());
                result.AddTerm(variables, a * b);
            }
        }
        return result;
    }

    public BigInteger CoefficientGcd() =>
        terms.Values.Aggregate(BigInteger.Zero, BigInteger.GreatestCommonDivisor);

    public Polynomial DivideExactly(BigInteger divisor)
    {
        if (divisor.IsOne)
            return this;

        Polynomial result = new(0);
        foreach (var (variables, coefficient) in terms)
        {
            BigInteger quotient = BigInteger.DivRem(coefficient, divisor, out BigInteger remainder);
            if (!remainder.IsZero)
                throw new ArithmeticException("Współczynnik nie dzieli się bez reszty.");
            result.AddTerm(variables, quotient);
        }
        return result;
    }

    public override string ToString()
    {
        if (IsZero)
            return "0";

        StringBuilder text = new();
        foreach (var (variables, coefficient) in Terms)
        {
            if (text.Length > 0)
                text.Append(coefficient.Sign < 0 ? " - " : " + ");
            else if (coefficient.Sign < 0)
                text.Append('-');

            BigInteger magnitude = BigInteger.Abs(coefficient);
            if (!magnitude.IsOne || variables.Length == 0)
                text.Append(magnitude);

            foreach (var group in variables.GroupBy(letter => letter))
            {
                text.Append(group.Key);
                if (group.Count() > 1)
                    text.Append('^').Append(group.Count());
            }
        }
        return text.ToString();
    }
}
