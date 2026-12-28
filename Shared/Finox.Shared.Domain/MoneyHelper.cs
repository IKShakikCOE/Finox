namespace Finox.Shared.Domain;

/// <summary>
/// Single source of truth for currency normalization, monetary rounding,
/// FX conversion snapshots, and safe percentage calculations across modules.
/// </summary>
public static class MoneyHelper
{
    public const string BaseCurrency = "BDT";

    public static string NormalizeCurrency(string? currency)
    {
        var normalized = string.IsNullOrWhiteSpace(currency)
            ? BaseCurrency
            : currency.Trim().ToUpperInvariant();

        if (normalized.Length != 3 || !normalized.All(char.IsLetter))
            throw ValidationException.ForField("currency", "Currency must be a 3-letter ISO-4217 code.");

        return normalized;
    }

    public static decimal RoundMoney(decimal amount) =>
        decimal.Round(amount, 2, MidpointRounding.AwayFromZero);

    public static decimal RoundRate(decimal rate) =>
        decimal.Round(rate, 6, MidpointRounding.AwayFromZero);

    public static (string Currency, decimal ExchangeRate, decimal BdtEquivalent) ComputeBdtSnapshot(
        decimal amount,
        string? currency,
        decimal exchangeRate)
    {
        var normalizedCurrency = NormalizeCurrency(currency);
        if (normalizedCurrency == BaseCurrency)
            return (BaseCurrency, 1m, RoundMoney(amount));

        if (exchangeRate <= 0)
            throw ValidationException.ForField("exchangeRate", "Exchange rate must be greater than zero for non-BDT currencies.");

        var roundedRate = RoundRate(exchangeRate);
        return (normalizedCurrency, roundedRate, RoundMoney(amount * roundedRate));
    }

    public static decimal EffectiveBdt(decimal amount, decimal bdtEquivalent) =>
        bdtEquivalent > 0 ? bdtEquivalent : amount;

    public static int SafePercentageInt(decimal part, decimal total) =>
        total > 0 ? (int)Math.Round(part * 100m / total, MidpointRounding.AwayFromZero) : 0;

    public static double SafePercentageDouble(decimal part, decimal total, int decimals = 1) =>
        total > 0 ? Math.Round((double)(part * 100m / total), decimals, MidpointRounding.AwayFromZero) : 0d;
}
