namespace SecretSanta.Helpers;

public static class CurrencyHelper
{
    public static IReadOnlyDictionary<string, string> SupportedCurrencies
    { get; } =
        new System.Collections.ObjectModel.ReadOnlyDictionary<string, string>(
            new Dictionary<string, string>
            {
                ["EUR"] = "Euro",
                ["USD"] = "US Dollar",
                ["GBP"] = "British Pound",
                ["TRY"] = "Turkish Lira",
                ["JPY"] = "Japanese Yen",
                ["CHF"] = "Swiss Franc",
                ["CAD"] = "Canadian Dollar",
                ["AUD"] = "Australian Dollar",
                ["NZD"] = "New Zealand Dollar",
                ["RON"] = "Romanian Leu",
                ["PLN"] = "Polish Zloty",
                ["CZK"] = "Czech Koruna",
                ["HUF"] = "Hungarian Forint",
                ["SEK"] = "Swedish Krona",
                ["NOK"] = "Norwegian Krone",
                ["DKK"] = "Danish Krone",
                ["CNY"] = "Chinese Yuan",
                ["INR"] = "Indian Rupee",
                ["KRW"] = "South Korean Won",
                ["BRL"] = "Brazilian Real",
                ["MXN"] = "Mexican Peso",
                ["ZAR"] = "South African Rand",
                ["AED"] = "UAE Dirham",
                ["SAR"] = "Saudi Riyal",
                ["SGD"] = "Singapore Dollar",
                ["HKD"] = "Hong Kong Dollar",
                ["THB"] = "Thai Baht",
                ["RSD"] = "Serbian Dinar",
                ["MKD"] = "Macedonian Denar"
            });

    public static bool IsSupported(string? currency)
    {
        return !string.IsNullOrWhiteSpace(currency)
            && SupportedCurrencies.ContainsKey(currency);
    }

    public static string Format(decimal amount, string currency)
    {
        return currency is "JPY" or "KRW"
            ? $"{amount:0} {currency}"
            : $"{amount:0.00} {currency}";
    }
}
