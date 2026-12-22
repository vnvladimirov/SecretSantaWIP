using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SecretSanta.Data;
using SecretSanta.Models;
using SecretSanta.Models.ViewModels;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;


namespace SecretSanta.Controllers;

[Authorize]
public class ParticipantsController : Controller
{
    private readonly ApplicationDbContext _context;
    private string? CurrentUserId =>
    User.FindFirstValue(ClaimTypes.NameIdentifier);

    private Task<bool> OwnsEventAsync(int eventId)
    {
        return _context.Events.AnyAsync(e =>
            e.Id == eventId &&
            e.CreatorId == CurrentUserId);
    }

    private Task<bool> OwnsParticipantAsync(int participantId)
    {
        return _context.Participants.AnyAsync(p =>
            p.Id == participantId &&
            p.Event.CreatorId == CurrentUserId);
    }

    private Task<List<ParticipantExclusion>> GetExclusionsAsync(int participantId)
    {
        return _context.ParticipantExclusions
            .Where(x =>
                x.FirstParticipantId == participantId ||
                x.SecondParticipantId == participantId)
            .ToListAsync();
    }

    private async Task LoadExclusionOptionsAsync(
        int eventId,
        int participantId,
        IEnumerable<int> selectedIds)
    {
        var others = await _context.Participants
            .AsNoTracking()
            .Where(p => p.EventId == eventId && p.Id != participantId)
            .OrderBy(p => p.Name)
            .ToListAsync();

        ViewBag.ExclusionOptions = new MultiSelectList(
            others, "Id", "Name", selectedIds);
    }

    public ParticipantsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Create(int eventId)
    {
        if (!await OwnsEventAsync(eventId))
        {
            return NotFound();
        }

        return View(new Participant { EventId = eventId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Email,EventId")] Participant model)
    {
        if (!await OwnsEventAsync(model.EventId))
        {
            return NotFound();
        }

        ModelState.Remove(nameof(Participant.Event));

        var duplicate = await _context.Participants
        .AnyAsync(p => p.EventId == model.EventId && p.Email == model.Email);

        if (duplicate)
        {
            ModelState.AddModelError(nameof(model.Email), "This email is already registered for this event!");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        _context.Participants.Add(model);
        await _context.SaveChangesAsync();

        return RedirectToAction("Details", "Events", new { id = model.EventId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }
        var participant = await _context.Participants.FindAsync(id);

        if (participant == null)
        {
            return NotFound();
        }

        if (!await OwnsParticipantAsync(participant.Id))
        {
            return NotFound();
        }

        var exclusions = await GetExclusionsAsync(participant.Id);

        await LoadExclusionOptionsAsync(
            participant.EventId,
            participant.Id,
            exclusions.Select(x => x.OtherParticipantId(participant.Id)));

        return View(participant);

    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,Name,Email,EventId")] Participant model,
        int[] excludedIds)
    {
        var participant = await _context.Participants.FindAsync(id);

        if (participant == null)
        {
            return NotFound();
        }

        if (!await OwnsParticipantAsync(participant.Id))
        {
            return NotFound();
        }

        ModelState.Remove(nameof(Participant.Event));

        var duplicate = await _context.Participants.AnyAsync(p =>
            p.EventId == participant.EventId &&
            p.Email == model.Email &&
            p.Id != id);

        if (duplicate)
        {
            ModelState.AddModelError(
                nameof(model.Email),
                "This email is already registered for this event!");
        }

        var selectedIds = excludedIds.ToHashSet();

        var validCount = await _context.Participants.CountAsync(p =>
            selectedIds.Contains(p.Id) &&
            p.EventId == participant.EventId &&
            p.Id != id);

        if (validCount != selectedIds.Count)
        {
            ModelState.AddModelError(
                nameof(excludedIds),
                "Please choose only other participants from this event.");
        }

        if (!ModelState.IsValid)
        {
            model.EventId = participant.EventId;

            await LoadExclusionOptionsAsync(
                participant.EventId, id, selectedIds);

            return View(model);
        }

        participant.Name = model.Name;
        participant.Email = model.Email;

        var existing = await GetExclusionsAsync(id);

        _context.ParticipantExclusions.RemoveRange(
            existing.Where(x => !selectedIds.Contains(x.OtherParticipantId(id))));

        var existingIds = existing.Select(x => x.OtherParticipantId(id));

        _context.ParticipantExclusions.AddRange(
            selectedIds.Except(existingIds).Select(otherId =>
                ParticipantExclusion.Create(participant.EventId, id, otherId)));

        await _context.SaveChangesAsync();

        return RedirectToAction(
            "Details", "Events", new { id = participant.EventId });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var participant = await _context.Participants.FirstOrDefaultAsync(p => p.Id == id);

        if (participant == null)
        {
            return NotFound();
        }

        if (!await OwnsParticipantAsync(participant.Id))
        {
            return NotFound();
        }

        return View(participant);
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var participant = await _context.Participants.FindAsync(id);

        if (participant == null)
        {
            return RedirectToAction("Index", "Events");
        }

        if (!await OwnsParticipantAsync(participant.Id))
        {
            return NotFound();
        }

        var eventId = participant.EventId;

        var exclusions = await GetExclusionsAsync(id);

        var assignments = await _context.Assignments
        .Where(a => a.GiverId == id || a.ReceiverId == id)
        .ToListAsync();

        _context.ParticipantExclusions.RemoveRange(exclusions);
        _context.Assignments.RemoveRange(assignments);
        _context.Participants.Remove(participant);
        await _context.SaveChangesAsync();

        return RedirectToAction("Details", "Events", new { id = eventId });
    }
    [HttpGet]
    public async Task<IActionResult> Reveal(int? id)
    {

        if (id == null)
        {
            return NotFound();
        }

        var participant = await _context.Participants
            .Include(p => p.Event)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (participant == null)
        {
            return NotFound();
        }

        if (!await OwnsParticipantAsync(participant.Id))
        {
            return NotFound();
        }

        var latestRound = await _context.Assignments
            .Where(a => a.EventId == participant.EventId)
            .MaxAsync(a => (int?)a.Round);

        string? receiverName = null;

        if (latestRound != null)
        {
            var assignment = await _context.Assignments
                .Include(a => a.Receiver)
                .FirstOrDefaultAsync(a =>
                    a.EventId == participant.EventId &&
                    a.Round == latestRound &&
                    a.GiverId == participant.Id);

            receiverName = assignment?.Receiver.Name;
        }

        return View(new RevealViewModel
        {
            EventId = participant.EventId,
            EventName = participant.Event.Name,
            ParticipantName = participant.Name,
            ReceiverName = receiverName
        });
    }
}