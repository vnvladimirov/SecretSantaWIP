
using System.Globalization;
using System.Text.Encodings.Web;
using SecretSanta.Models.Emails;

namespace SecretSanta.Services
{
    public sealed class EmailTemplateService : IEmailTemplateService
    {
        private readonly string _layout;
        private readonly string _confirmEmailTemplate;
        private readonly string _resetPasswordTemplate;
        private readonly string _changeEmailTemplate;
        private readonly IApplicationUrlService _applicationUrlService;
        private readonly string _drawNotificationTemplate;


        public EmailTemplateService(
            IWebHostEnvironment environment,
            IApplicationUrlService applicationUrlService)
        {
            _applicationUrlService = applicationUrlService;

            var templateDirectory = Path.Combine(
                environment.ContentRootPath,
                "EmailTemplates");

            _layout = LoadTemplate(
                templateDirectory,
                "Layout.html");

            _confirmEmailTemplate = LoadTemplate(
                templateDirectory,
                "ConfirmEmail.html");

            _resetPasswordTemplate = LoadTemplate(
                templateDirectory,
                "ResetPassword.html");

            _changeEmailTemplate = LoadTemplate(
                templateDirectory,
                "ChangeEmail.html");
            _drawNotificationTemplate = LoadTemplate(
                templateDirectory,
            "DrawNotification.html");
        }


        public EmailContent CreateEmailConfirmation(
            string confirmationUrl)
        {
            const string subject =
                "SecretSanta — Confirm your email";

            const string preheader =
                "You're one step away from making giving magical.";

            var plainText = $"""
                Hello,

                Welcome to SecretSanta!

                Please confirm your email address using
                the following link:

                {confirmationUrl}

                If you didn't request this email,
                you can safely ignore it.

                SecretSanta
                Make giving magical.
                """;

            return BuildEmail(
                subject,
                preheader,
                _confirmEmailTemplate,
                confirmationUrl,
                plainText);
        }

        public EmailContent CreatePasswordReset(
            string resetUrl)
        {
            const string subject =
                "SecretSanta — Reset your password";

            const string preheader =
                "Use your secure link to choose a new password.";

            var plainText = $"""
                Hello,

                We received a request to reset the password
                associated with your SecretSanta account.

                Use the following link to choose a new password:

                {resetUrl}

                If you didn't request a password reset,
                you can safely ignore this email.

                Never share this password reset link with anyone.

                SecretSanta
                Make giving magical.
                """;

            return BuildEmail(
                subject,
                preheader,
                _resetPasswordTemplate,
                resetUrl,
                plainText);
        }

        public EmailContent CreateEmailChange(
            string confirmationUrl)
        {
            const string subject =
                "SecretSanta — Confirm your new email";

            const string preheader =
                "Verify your new email address to complete the change.";

            var plainText = $"""
                Hello,

                A request was made to change the email address
                associated with your SecretSanta account.

                Confirm your new email address using this link:

                {confirmationUrl}

                Your current email address will remain unchanged
                until the new address is successfully confirmed.

                If you didn't request this change,
                do not click the confirmation link.

                SecretSanta
                Make giving magical.
                """;

            return BuildEmail(
                subject,
                preheader,
                _changeEmailTemplate,
                confirmationUrl,
                plainText);
        }

        public EmailContent CreateDrawNotification(
            string participantName,
            string? recipientName,
            string eventName,
            DateTime eventDate,
            decimal budget,
            string organizerName,
            string invitationUrl)
        {
            const string subject =
                "SecretSanta — The draw is complete!";

            const string preheader =
                "Your Secret Santa assignment is ready.";

            var formattedDate = eventDate.ToString(
                "dd MMMM yyyy",
                CultureInfo.InvariantCulture);

            var formattedBudget = budget.ToString(
                "0.00",
                CultureInfo.InvariantCulture);

            var recipientSection = string.IsNullOrWhiteSpace(recipientName)
                ? """
            <p style="margin: 0 0 24px;">
                Your recipient is waiting to be revealed.
                Open your personal page to discover who it is!
            </p>
            """
                : $"""
            <table role="presentation" width="100%"
                   cellspacing="0" cellpadding="0" border="0">
                <tr>
                    <td align="center" bgcolor="#e3f2e8"
                        style="padding: 24px;
                               border-radius: 12px;
                               color: #176b50;">

                        <p style="margin: 0 0 8px;
                                  font-size: 14px;">
                            You're buying a gift for
                        </p>

                        <p style="margin: 0 0 8px;
                                  font-size: 26px;
                                  font-weight: 700;">
                            {HtmlEncoder.Default.Encode(recipientName)}
                        </p>

                        <p style="margin: 0; font-size: 13px;">
                            Remember, it's a secret!
                        </p>

                    </td>
                </tr>
            </table>
            """;

            var replacements = new Dictionary<string, string>
            {
                ["{{ParticipantName}}"] =
                    HtmlEncoder.Default.Encode(participantName),

                ["{{RecipientSection}}"] = recipientSection,

                ["{{EventName}}"] =
                    HtmlEncoder.Default.Encode(eventName),

                ["{{EventDate}}"] =
                    HtmlEncoder.Default.Encode(formattedDate),

                ["{{Budget}}"] =
                    HtmlEncoder.Default.Encode(formattedBudget),

                ["{{OrganizerName}}"] =
                    HtmlEncoder.Default.Encode(organizerName)
            };

            var template = System.Text.RegularExpressions.Regex.Replace(
                _drawNotificationTemplate,
                @"\{\{(?:ParticipantName|RecipientSection|EventName|EventDate|Budget|OrganizerName)\}\}",
                match => replacements[match.Value]);

            var recipientText = string.IsNullOrWhiteSpace(recipientName)
                ? "Open your personal page to discover your recipient."
                : $"You're buying a gift for: {recipientName}";

            var plainText = $"""
        Hello, {participantName}!

        The Secret Santa draw is complete!

        {recipientText}

        Event: {eventName}
        Date: {formattedDate}
        Gift budget: {formattedBudget}
        Organizer: {organizerName}

        Open your personal Secret Santa page:

        {invitationUrl}

        Your access link is private and valid for seven days.
        Do not share it with other participants.

        SecretSanta
        Make giving magical.
        """;

            return BuildEmail(
                subject,
                preheader,
                template,
                invitationUrl,
                plainText);
        }


        private EmailContent BuildEmail(
            string subject,
            string preheader,
            string template,
            string actionUrl,
            string plainText)
        {
            ValidateActionUrl(actionUrl);

            var encodedUrl =
                HtmlEncoder.Default.Encode(actionUrl);

            var content = template.Replace(
                "{{ActionUrl}}",
                encodedUrl,
                StringComparison.Ordinal);

            var htmlBody = _layout
                .Replace(
                    "{{Subject}}",
                    HtmlEncoder.Default.Encode(subject),
                    StringComparison.Ordinal)
                .Replace(
                    "{{Preheader}}",
                    HtmlEncoder.Default.Encode(preheader),
                    StringComparison.Ordinal)
                .Replace(
                    "{{Year}}",
                    DateTime.UtcNow.Year.ToString(
                        CultureInfo.InvariantCulture),
                    StringComparison.Ordinal)
                .Replace(
                    "{{Content}}",
                    content,
                    StringComparison.Ordinal);

            return new EmailContent(
                subject,
                htmlBody,
                plainText);
        }

        private static string LoadTemplate(
            string directory,
            string fileName)
        {
            var filePath = Path.Combine(directory, fileName);

            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException(
                    $"Required email template '{fileName}' was not found.",
                    filePath);
            }

            return File.ReadAllText(filePath);
        }


        private void ValidateActionUrl(string actionUrl)
        {
            if (!_applicationUrlService.IsTrustedUrl(actionUrl))
            {
                throw new ArgumentException(
                    "The email action URL must belong to the trusted application origin.",
                    nameof(actionUrl));
            }
        }

    }
}
