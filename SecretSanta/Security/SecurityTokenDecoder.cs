using System.Text;
using Microsoft.AspNetCore.WebUtilities;

namespace SecretSanta.Security
{
    public static class SecurityTokenDecoder
    {
        private const int MaxEncodedTokenLength = 4096;

        public static bool TryDecode(
            string? encodedToken,
            out string decodedToken)
        {
            decodedToken = string.Empty;

            if (string.IsNullOrWhiteSpace(encodedToken) ||
                encodedToken.Length > MaxEncodedTokenLength)
            {
                return false;
            }

            try
            {
                var bytes = WebEncoders.Base64UrlDecode(
                    encodedToken);

                decodedToken = new UTF8Encoding(
                    false,
                    true).GetString(bytes);

                return !string.IsNullOrWhiteSpace(
                    decodedToken);
            }
            catch (FormatException)
            {
                return false;
            }
            catch (DecoderFallbackException)
            {
                return false;
            }
        }
    }
}
