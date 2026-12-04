using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecretSanta.Data;
using SecretSanta.Models;
using SecretSanta.Services;
using SecretSanta.Models.Enums;
using SecretSanta.Helpers;

namespace SecretSanta.Controllers;

[Authorize]
public class EventsController(
    ApplicationDbContext context,
    IDrawService drawService,
    IDrawNotificationService drawNotificationService,
    ILogger<EventsController> logger) : Controller
{
    private readonly ApplicationDbContext _context = context;
    private readonly IDrawService _drawService = drawService;

    private readonly IDrawNotificationService
    _drawNotificationService = drawNotificationService;

    private readonly ILogger<EventsController>
        _logger = logger;

    private string CurrentUserID => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        var events = await _context.Events
        .Where(e=> e.CreatorId == CurrentUserID)
        .ToListAsync();
        return View(events);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new Event{Currency = "EUR"});
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Name,Description,EventDate,Budget,Currency,MinParticipants,OrganizerName,OrganizerEmail")] Event model)
    {
        if (model.EventDate.Date < DateTime.UtcNow.Date)
        {
            ModelState.AddModelError(nameof(model.EventDate), "The event date can't be in the past.");
        }

        ValidateCurrency(model);
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        model.CreatorId = CurrentUserID;

        _context.Events.Add(model);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var item = await _context.Events
        .Where(e => e.Id == id && e.CreatorId == CurrentUserID)
        .Include(e => e.Participants)
        .Include(e => e.Assignments)
        .FirstOrDefaultAsync(e => e.Id == id);

        if (item == null)
        {
            return NotFound();

        }
        var activeInvitations = await _context.ParticipantInvitations
        .Where(i => i.Participant.EventId == item.Id && i.RevokedAtUtc == null && i.ExpiresAtUtc > DateTime.UtcNow)
        .Select(i => new
        
        {
            i.ParticipantId,
            i.Id
        })
        .ToListAsync();

        ViewBag.ActiveInvitations = activeInvitations
        .ToDictionary(i => i.ParticipantId, i => i.Id);
        
        return View(item);
    }
    [HttpGet]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var item = await _context.Events
        .FirstOrDefaultAsync(e => e.Id == id && e.CreatorId == CurrentUserID);

        if (item == null)
        {
            return NotFound();

        }
        return View(item);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,Name,Description,EventDate,Budget,Currency,MinParticipants,OrganizerName,OrganizerEmail")] Event model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        ValidateCurrency(model);
        if (!ModelState.IsValid)
        {
            return View(model);
        }
            
        var item = await _context.Events
            .FirstOrDefaultAsync(e =>
                e.Id == id && e.CreatorId == CurrentUserID);

        if (item == null)
        {
            return NotFound();
        }

        item.Name = model.Name;
        item.Description = model.Description;
        item.EventDate = model.EventDate;
        item.Budget = model.Budget;
        item.Currency = model.Currency;
        item.MinParticipants = model.MinParticipants;
        item.OrganizerName = model.OrganizerName;
        item.OrganizerEmail = model.OrganizerEmail;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            var stillExists = await _context.Events
                .AnyAsync(e => e.Id == id &&
                               e.CreatorId == CurrentUserID);

            if (!stillExists)
                return NotFound();

            throw;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
            return NotFound();

        var item = await _context.Events
        .FirstOrDefaultAsync(e => e.Id == id && e.CreatorId == CurrentUserID);

        if (item == null)
            return NotFound();

        return View(item);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await _context.Events
        .FirstOrDefaultAsync(e => e.Id == id && e.CreatorId == CurrentUserID);

        if (item != null)
        {
            _context.Events.Remove(item);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Draw(
        int id,
        bool sendNotifications = false,
        bool includeRecipientName = false)
    {
        var eventExists = await _context.Events
            .AnyAsync(e =>
                e.Id == id &&
                e.CreatorId == CurrentUserID);

        if (!eventExists)
        {
            return NotFound();
        }

        var result = await _drawService.DrawAsync(id);

        if (!result.Success)
        {
            TempData["Error"] = result.Error;

            return RedirectToAction(
                nameof(Details),
                new { id });
        }

        TempData["Success"] = "The draw is complete!";

        if (sendNotifications && result.Round.HasValue)
        {
            try
            {
                var notificationResult =
                    await _drawNotificationService.SendAsync(
                        id,
                        result.Round.Value,
                        includeRecipientName);

                TempData["Success"] =
                    $"The draw is complete! " +
                    $"{notificationResult.Sent} email(s) sent.";

                if (notificationResult.Failed > 0)
                {
                    TempData["Error"] =
                        $"{notificationResult.Failed} email(s) " +
                        "could not be sent. " +
                        "Your draw has been saved.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    "Notification processing was interrupted " +
                    "for event {EventId}, round {Round}. " +
                    "Error type: {ErrorType}",
                    id,
                    result.Round.Value,
                    ex.GetType().Name);

                TempData["Error"] =
                    "The draw was saved, but email notification " +
                    "processing could not be completed.";
            }
        }

        return RedirectToAction(
            nameof(Details),
            new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RetryNotifications(
        int id,
        int round)
    {
        var eventExists = await _context.Events
            .AnyAsync(e =>
                e.Id == id &&
                e.CreatorId == CurrentUserID);

        if (!eventExists)
        {
            return NotFound();
        }

        var latestRound = await _context.Assignments
            .Where(a => a.EventId == id)
            .MaxAsync(a => (int?)a.Round);

        if (!latestRound.HasValue)
        {
            TempData["Error"] =
                "No completed draw was found.";

            return RedirectToAction(
                nameof(Details),
                new { id });
        }

        if (round != latestRound.Value)
        {
            TempData["Error"] =
                "This draw round is no longer current.";

            return RedirectToAction(
                nameof(Details),
                new { id });
        }

        bool hasFailedNotifications =
            await _context.Assignments.AnyAsync(a =>
                a.EventId == id &&
                a.Round == round &&
                a.NotificationStatus ==
                    DrawNotificationStatus.Failed);

        if (!hasFailedNotifications)
        {
            TempData["Success"] =
                "There are no failed notifications to retry.";

            return RedirectToAction(
                nameof(Details),
                new { id });
        }

        try
        {
            var result =
                await _drawNotificationService.RetryFailedAsync(
                    id,
                    round);

            if (result.Sent > 0)
            {
                TempData["Success"] =
                    $"{result.Sent} notification(s) " +
                    "successfully resent.";
            }

            if (result.Failed > 0)
            {
                TempData["Error"] =
                    $"{result.Failed} notification(s) " +
                    "could not be sent.";
            }

            if (result.Sent == 0 && result.Failed == 0)
            {
                TempData["Success"] =
                    "No eligible notifications remained to retry.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(
                "Notification retry was interrupted " +
                "for event {EventId}, round {Round}. " +
                "Error type: {ErrorType}",
                id,
                round,
                ex.GetType().Name);

            TempData["Error"] =
                "Notification retry could not be completed.";
        }

        return RedirectToAction(
            nameof(Details),
            new { id });
    }
    private void ValidateCurrency(Event model)
    {
        if (!CurrencyHelper.IsSupported(model.Currency))
        {
            ModelState.AddModelError(
                nameof(model.Currency),
                "Please select a supported currency.");
        }

        if ((model.Currency is "JPY" or "KRW") &&
            model.Budget != decimal.Truncate(model.Budget))
        {
            ModelState.AddModelError(
                nameof(model.Budget),
                "The selected currency requires a whole-number budget.");
        }
    }

}
