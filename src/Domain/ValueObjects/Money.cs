namespace CleanArchitecture.Domain.ValueObjects;

public sealed record Money(decimal Amount, string Currency = "USD")
{
    public static readonly Money Zero = new(0);

    public static Money operator +(Money a, Money b)
    {
        EnsureSameCurrency(a, b);
        return new Money(a.Amount + b.Amount, a.Currency);
    }

    public static Money operator *(Money money, int multiplier) =>
        new(money.Amount * multiplier, money.Currency);

    public static Money operator *(int multiplier, Money money) => money * multiplier;

    public static bool operator >(Money a, Money b)
    {
        EnsureSameCurrency(a, b);
        return a.Amount > b.Amount;
    }

    public static bool operator <(Money a, Money b) => b > a;

    public override string ToString() => $"{Amount:F2} {Currency}";

    private static void EnsureSameCurrency(Money a, Money b)
    {
        if (a.Currency != b.Currency)
            throw new InvalidOperationException($"Cannot operate on different currencies: {a.Currency} vs {b.Currency}");
    }
}
