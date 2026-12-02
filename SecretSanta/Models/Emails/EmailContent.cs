
namespace SecretSanta.Models.Emails
{
    public sealed record EmailContent(
        string Subject,
        string HtmlBody,
        string PlainTextBody);
}
