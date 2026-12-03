
using SecretSanta.Models.Emails;

namespace SecretSanta.Services
{
    public interface IApplicationEmailSender
    {
        Task SendEmailAsync(
            string email,
            EmailContent content);
    }
}
