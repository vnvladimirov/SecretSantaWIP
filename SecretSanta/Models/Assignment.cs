using System.ComponentModel.DataAnnotations;
using SecretSanta.Models.Enums;

namespace SecretSanta.Models;

public class Assignment
{
    [Key]
    public int Id { get; set; }

    public int EventId { get; set; }
    public Event Event { get; set; } = null!;

    public int GiverId { get; set; }
    public Participant Giver { get; set; } = null!;

    public int ReceiverId { get; set; }
    public Participant Receiver { get; set; } = null!;

    public int Round { get; set; }

    public DrawNotificationStatus NotificationStatus { get; set; }
        = DrawNotificationStatus.NotRequested;

    public DateTime? NotificationSentAtUtc { get; set; }

    public int NotificationAttempts { get; set; }
}
