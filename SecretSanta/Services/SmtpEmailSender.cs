
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.Extensions.Options;
using MimeKit;
using SecretSanta.Exceptions;
using SecretSanta.Models.Emails;
using SecretSanta.Settings;

namespace SecretSanta.Services
{
    public sealed class SmtpEmailSender :
        IEmailSender,
        IApplicationEmailSender
    {
        private readonly EmailSettings _settings;
        private readonly ILogger<SmtpEmailSender> _logger;

        public SmtpEmailSender(
            IOptions<EmailSettings> options,
            ILogger<SmtpEmailSender> logger)
        {
            _settings = options.Value;
            _logger = logger;
        }

        // Compatibility with ASP.NET Core Identity.
        public Task SendEmailAsync(
            string email,
            string subject,
            string htmlMessage)
        {
            return SendInternalAsync(
                email,
                subject,
                htmlMessage,
                null);
        }

        // Application-level email sending.
        public Task SendEmailAsync(
            string email,
            EmailContent content)
        {
            ArgumentNullException.ThrowIfNull(content);

            return SendInternalAsync(
                email,
                content.Subject,
                content.HtmlBody,
                content.PlainTextBody);
        }

        // Shared SMTP delivery implementation.
        private async Task SendInternalAsync(
            string email,
            string subject,
            string htmlMessage,
            string? plainTextMessage)
        {
            var message = new MimeMessage();

            message.From.Add(new MailboxAddress(
                _settings.SenderName,
                _settings.SenderEmail));

            message.To.Add(MailboxAddress.Parse(email));

            message.Subject = subject;

            var bodyBuilder = new BodyBuilder
            {
                HtmlBody = htmlMessage
            };

            if (!string.IsNullOrWhiteSpace(plainTextMessage))
            {
                bodyBuilder.TextBody = plainTextMessage;
            }

            message.Body = bodyBuilder.ToMessageBody();

            using var client = new SmtpClient();

            client.Timeout = 15000;

            try
            {
                await client.ConnectAsync(
                    _settings.Host,
                    _settings.Port,
                    SecureSocketOptions.StartTls);

                var mechanism = new SaslMechanismLogin(
                    _settings.Username,
                    _settings.Password);

                await client.AuthenticateAsync(mechanism);

                await client.SendAsync(
                    new SendRequest(message));
            }
            catch (Exception ex) when (
                ex is IOException ||
                ex is System.Net.Sockets.SocketException ||
                ex is TimeoutException ||
                ex is SmtpCommandException ||
                ex is SmtpProtocolException ||
                ex is MailKit.Security.AuthenticationException ||
                ex is SslHandshakeException)
            {
                _logger.LogError(
                    ex,
                    "SMTP email delivery failed.");

                throw new EmailDeliveryException(
                    "Unable to deliver the email.",
                    ex);
            }

            _logger.LogInformation(
                "Email accepted by the SMTP server.");

            try
            {
                await client.DisconnectAsync(true);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "SMTP disconnection failed after sending.");
            }
        }
    }
}
