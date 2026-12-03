namespace SecretSanta.Services
{
    public interface IApplicationUrlService
    {
        string? GeneratePageUrl(
            string page,
            object? values = null,
            string? handler = null);

        string? GenerateActionUrl(
            string action,
            string controller,
            object? values = null);

        bool IsTrustedUrl(string? url);
    }
}
