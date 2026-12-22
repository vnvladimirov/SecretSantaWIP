namespace SecretSanta.Models;

/// <summary>
/// Two participants who must not give gifts to each other, in either direction.
/// Each pair is stored once, with the lower participant id first.
/// </summary>
public class ParticipantExclusion
{
    public int EventId { get; set; }
    public Event Event { get; set; } = null!;

    public int FirstParticipantId { get; set; }
    public Participant FirstParticipant { get; set; } = null!;

    public int SecondParticipantId { get; set; }
    public Participant SecondParticipant { get; set; } = null!;

    public static ParticipantExclusion Create(
        int eventId,
        int participantId,
        int otherParticipantId)
    {
        return new ParticipantExclusion
        {
            EventId = eventId,
            FirstParticipantId = Math.Min(participantId, otherParticipantId),
            SecondParticipantId = Math.Max(participantId, otherParticipantId)
        };
    }

    public int OtherParticipantId(int participantId)
    {
        return FirstParticipantId == participantId
            ? SecondParticipantId
            : FirstParticipantId;
    }
}
