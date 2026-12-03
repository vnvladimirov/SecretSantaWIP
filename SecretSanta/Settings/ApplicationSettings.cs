using System.ComponentModel.DataAnnotations;

namespace SecretSanta.Settings
{
    public sealed class ApplicationSettings
    {
        public const string SectionName =
            "ApplicationSettings";

        [Required]
        public string BaseUrl { get; set; } =
            string.Empty;

        public static bool IsValidBaseUrl(string? baseUrl)
        {
            return Uri.TryCreate(
                       baseUrl,
                       UriKind.Absolute,
                       out var uri)
                   && uri.Scheme == Uri.UriSchemeHttps
                   && !string.IsNullOrWhiteSpace(uri.Host)
                   && string.IsNullOrEmpty(uri.UserInfo)
                   && uri.AbsolutePath == "/"
                   && string.IsNullOrEmpty(uri.Query)
                   && string.IsNullOrEmpty(uri.Fragment);
        }
    }
}
