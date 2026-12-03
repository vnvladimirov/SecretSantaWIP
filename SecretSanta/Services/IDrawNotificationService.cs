namespace SecretSanta.Services;

public record DrawNotificationResult(
    int Sent,
    int Failed);

public interface IDrawNotificationService
{
    Task<DrawNotificationResult> SendAsync(
        int eventId,
        int round,
        bool includeRecipientName);

    Task<DrawNotificationResult> RetryFailedAsync(
        int eventId,
        int round);
}
