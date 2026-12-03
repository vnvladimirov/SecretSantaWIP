using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;
using SecretSanta.Settings;

namespace SecretSanta.Services
{
    public sealed class ApplicationUrlService
        : IApplicationUrlService
    {
        private readonly LinkGenerator _linkGenerator;
        private readonly Uri _baseUri;
        private readonly HostString _host;

        public ApplicationUrlService(
            LinkGenerator linkGenerator,
            IOptions<ApplicationSettings> options)
        {
            _linkGenerator = linkGenerator;

            _baseUri = new Uri(
                options.Value.BaseUrl,
                UriKind.Absolute);

            _host = new HostString(
                _baseUri.Authority);
        }

        public string? GeneratePageUrl(
            string page,
            object? values = null,
            string? handler = null)
        {
            var url = _linkGenerator.GetUriByPage(
                page: page,
                handler: handler,
                values: values,
                scheme: _baseUri.Scheme,
                host: _host);

            return IsTrustedUrl(url)
                ? url
                : null;
        }

        public string? GenerateActionUrl(
            string action,
            string controller,
            object? values = null)
        {
            var url = _linkGenerator.GetUriByAction(
                action: action,
                controller: controller,
                values: values,
                scheme: _baseUri.Scheme,
                host: _host);

            return IsTrustedUrl(url)
                ? url
                : null;
        }

        public bool IsTrustedUrl(string? url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return false;
            }

            if (!Uri.TryCreate(
                    url,
                    UriKind.Absolute,
                    out var uri))
            {
                return false;
            }

            return uri.Scheme == Uri.UriSchemeHttps
                && string.IsNullOrEmpty(uri.UserInfo)
                && string.Equals(
                    uri.IdnHost,
                    _baseUri.IdnHost,
                    StringComparison.OrdinalIgnoreCase)
                && uri.Port == _baseUri.Port;
        }
    }
}
