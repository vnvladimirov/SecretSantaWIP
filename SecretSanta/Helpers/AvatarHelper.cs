using System.Globalization;

namespace SecretSanta.Helpers;

public static class AvatarHelper
{
    public static string GetInitials(
        string? displayName,
        string? fallbackName)
    {
        if (!string.IsNullOrWhiteSpace(displayName))
        {
            var parts = displayName.Split(
                (char[]?)null,
                StringSplitOptions.RemoveEmptyEntries |
                StringSplitOptions.TrimEntries);

            if (parts.Length >= 2)
            {
                return (
                    StringInfo.GetNextTextElement(parts[0]) +
                    StringInfo.GetNextTextElement(parts[^1])
                ).ToUpperInvariant();
            }

            return StringInfo
                .GetNextTextElement(parts[0])
                .ToUpperInvariant();
        }

        if (!string.IsNullOrWhiteSpace(fallbackName))
        {
            return StringInfo
                .GetNextTextElement(fallbackName.Trim())
                .ToUpperInvariant();
        }

        return "?";
    }
}
