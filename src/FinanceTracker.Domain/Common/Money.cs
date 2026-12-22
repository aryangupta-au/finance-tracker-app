using System.Globalization;

namespace FinanceTracker.Domain.Common;

/// <summary>
/// Australian dollar formatting helpers. All monetary values in this
/// project are AUD and are stored as <see cref="decimal"/> to the cent.
/// </summary>
public static class Money
{
    public const string CurrencyCode = "AUD";

    private static readonly CultureInfo AustralianCulture = CultureInfo.GetCultureInfo("en-AU");

    public static string FormatAud(decimal amount) =>
        amount.ToString("C", AustralianCulture);

    public static decimal RoundToCents(decimal amount) =>
        decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
}
