
using SecretSanta.Models.Emails;
namespace SecretSanta.Services
{
    public interface IEmailTemplateService
    {
        EmailContent CreateEmailConfirmation(
            string confirmationUrl);
        EmailContent CreatePasswordReset(
            string resetUrl);
        EmailContent CreateEmailChange(
            string confirmationUrl);
        EmailContent CreateDrawNotification(
            string participantName,
            string? recipientName,
            string eventName,
            DateTime eventDate,
            string formattedBudget,
            string organizerName,
            string invitationUrl);
    }
}
