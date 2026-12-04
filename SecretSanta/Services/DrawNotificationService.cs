using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using SecretSanta.Data;
using SecretSanta.Models;
using SecretSanta.Models.Enums;

namespace SecretSanta.Services;

public sealed class DrawNotificationService
    : IDrawNotificationService
{
    private readonly ApplicationDbContext _context;
    private readonly IApplicationEmailSender _emailSender;
    private readonly IEmailTemplateService _emailTemplateService;
    private readonly IApplicationUrlService _applicationUrlService;
    private readonly ILogger<DrawNotificationService> _logger;

    public DrawNotificationService(
        ApplicationDbContext context,
        IApplicationEmailSender emailSender,
        IEmailTemplateService emailTemplateService,
        IApplicationUrlService applicationUrlService,
        ILogger<DrawNotificationService> logger)
    {
        _context = context;
        _emailSender = emailSender;
        _emailTemplateService = emailTemplateService;
        _applicationUrlService = applicationUrlService;
        _logger = logger;
    }


    public Task<DrawNotificationResult> SendAsync(
        int eventId,
        int round,
        bool includeRecipientName)
    {
        return ProcessNotificationsAsync(
            eventId,
            round,
            includeRecipientName,
            DrawNotificationStatus.NotRequested);
    }

    public Task<DrawNotificationResult> RetryFailedAsync(
        int eventId,
        int round)
    {
        return ProcessNotificationsAsync(
            eventId,
            round,
            includeRecipientName: false,
            DrawNotificationStatus.Failed);
    }

    private async Task<DrawNotificationResult> ProcessNotificationsAsync(
        int eventId,
        int round,
        bool includeRecipientName,
        DrawNotificationStatus requiredStatus)
    {
        var assignments = await _context.Assignments
            .Include(a => a.Event)
            .Include(a => a.Giver)
            .Include(a => a.Receiver)
            .Where(a =>
                a.EventId == eventId &&
                a.Round == round &&
                a.NotificationStatus == requiredStatus)
            .ToListAsync();

        int sent = 0;
        int failed = 0;

        foreach (var assignment in assignments)
        {
            // Atomically claim this notification for processing.
            int claimed = await _context.Assignments
                .Where(a =>
                    a.Id == assignment.Id &&
                    a.NotificationStatus == requiredStatus &&
                    !_context.Assignments.Any(newer =>
                        newer.EventId == eventId &&
                        newer.Round > round))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(
                        a => a.NotificationStatus,
                        DrawNotificationStatus.Pending)
                    .SetProperty(
                        a => a.NotificationAttempts,
                        a => a.NotificationAttempts + 1));

            if (claimed == 0)
            {
                continue;
            }

            await _context.Entry(assignment).ReloadAsync();

            try
            {
                var invitationUrl =
                    await GenerateInvitationAsync(
                        assignment.GiverId);

                var emailContent =
                    _emailTemplateService.CreateDrawNotification(
                        assignment.Giver.Name,
                        includeRecipientName
                            ? assignment.Receiver.Name
                            : null,
                        assignment.Event.Name,
                        assignment.Event.EventDate,
                        assignment.Event.FormattedBudget,
                        assignment.Event.OrganizerName,
                        invitationUrl);

                await _emailSender.SendEmailAsync(
                    assignment.Giver.Email,
                    emailContent);

                assignment.NotificationStatus =
                    DrawNotificationStatus.Sent;

                assignment.NotificationSentAtUtc =
                    DateTime.UtcNow;

                sent++;
            }
            catch (Exception ex) when (ex is not DbUpdateException)
            {
                assignment.NotificationStatus =
                    DrawNotificationStatus.Failed;

                assignment.NotificationSentAtUtc = null;

                failed++;

                _logger.LogWarning(
                    "Draw notification failed for assignment " +
                    "{AssignmentId}. Error type: {ErrorType}",
                    assignment.Id,
                    ex.GetType().Name);
            }

            await _context.SaveChangesAsync();
        }

        return new DrawNotificationResult(sent, failed);
    }


    private async Task<string> GenerateInvitationAsync(
        int participantId)
    {
        var token = WebEncoders.Base64UrlEncode(
            RandomNumberGenerator.GetBytes(32));

        var invitationUrl =
            _applicationUrlService.GenerateActionUrl(
                "Enter",
                "ParticipantAccess",
                new { token });

        if (string.IsNullOrWhiteSpace(invitationUrl))
        {
            throw new InvalidOperationException(
                "Unable to generate participant invitation URL.");
        }

        var now = DateTime.UtcNow;

        var previousInvitations =
            await _context.ParticipantInvitations
                .Where(i =>
                    i.ParticipantId == participantId &&
                    i.RevokedAtUtc == null)
                .ToListAsync();

        foreach (var previous in previousInvitations)
        {
            previous.RevokedAtUtc = now;
        }

        var invitation = new ParticipantInvitation
        {
            ParticipantId = participantId,
            TokenHash = HashToken(token),
            ExpiresAtUtc = now.AddDays(7)
        };

        _context.ParticipantInvitations.Add(invitation);

        await _context.SaveChangesAsync();

        return invitationUrl;
    }

    private static string HashToken(string token)
    {
        byte[] hash = SHA256.HashData(
            Encoding.UTF8.GetBytes(token));

        return Convert.ToHexString(hash);
    }
}
