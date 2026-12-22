using Microsoft.EntityFrameworkCore;
using SecretSanta.Data;
using SecretSanta.Models;

namespace SecretSanta.Services;

public class DrawService : IDrawService
{
    private readonly ApplicationDbContext _context;

    public DrawService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<DrawResult> DrawAsync(int eventId)
    {
        var drawEvent = await _context.Events
        .Include(e => e.Participants)
        .FirstOrDefaultAsync(e => e.Id == eventId);

        if (drawEvent == null)
        {
            return new DrawResult(false, "Event not found :(");
        }

        var previous = await _context.Assignments
        .Where(a => a.EventId == eventId)
        .ToListAsync();

        if (drawEvent.Participants.Count < drawEvent.MinParticipants)
        {
            return new DrawResult(false, $"The event needs at least {drawEvent.MinParticipants} participants!");
        }

        var round = previous.Count == 0 ? 1 : previous.Max(a => a.Round) + 1;

        var exclusions = await _context.ParticipantExclusions
        .Where(x => x.EventId == eventId)
        .ToListAsync();

        var forbidden = ForbiddenPairs(exclusions, previous);
        var givers = drawEvent.Participants.Select(p => p.Id).ToArray();

        var receivers = FindValidPairing(givers, forbidden);
        if (receivers == null)
        {
            return new DrawResult(false, "No valid draw is possible with the current gift restrictions and previous rounds!");
        }

        for (int i = 0; i < givers.Length; i++)
        {
            _context.Assignments.Add(new Assignment
            {
                EventId = eventId,
                Round = round,
                GiverId = givers[i],
                ReceiverId = receivers[i]
            });
        }

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Most likely two draws for the same round were submitted at the same time.
            return new DrawResult(false, "The draw could not be saved. Please try again.");
        }

        return new DrawResult(true, Round: round);
    }


    private static HashSet<(int, int)> ForbiddenPairs(IEnumerable<ParticipantExclusion> exclusions, IEnumerable<Assignment> previous)
    {
        var forbidden = new HashSet<(int, int)>();

        foreach (var x in exclusions)
        {
            forbidden.Add((x.FirstParticipantId, x.SecondParticipantId));
            forbidden.Add((x.SecondParticipantId, x.FirstParticipantId));
        }

        foreach (var a in previous)
        {
            forbidden.Add((a.GiverId, a.ReceiverId));
        }

        return forbidden;
    }

    private static int[]? FindValidPairing(int[] givers, HashSet<(int, int)> forbidden)
    {
        var receivers = givers.ToArray();

        for (var attempt = 0; attempt < 1000; attempt++)
        {
            Random.Shared.Shuffle(receivers);

            bool isValid = true;
            for (int i = 0; i < givers.Length; i++)
            {
                if (givers[i] == receivers[i] || forbidden.Contains((givers[i], receivers[i])))
                {
                    isValid = false;
                    break;
                }
            }

            if (isValid)
            {
                return receivers;
            }
        }

        // With many restrictions, random shuffles can miss a valid draw,
        // so search for one systematically before giving up.
        return FindPairingBySearch(givers, forbidden);
    }

    // Finds a complete pairing whenever one exists (bipartite matching with
    // augmenting paths). The order is shuffled so the result stays random.
    private static int[]? FindPairingBySearch(int[] givers, HashSet<(int, int)> forbidden)
    {
        var count = givers.Length;
        var giverOrder = Enumerable.Range(0, count).ToArray();
        var receiverOrder = Enumerable.Range(0, count).ToArray();
        Random.Shared.Shuffle(giverOrder);
        Random.Shared.Shuffle(receiverOrder);

        // giverOf[r] is the index of the giver currently matched to receiver r.
        var giverOf = new int[count];
        Array.Fill(giverOf, -1);

        bool TryAssign(int giver, bool[] visited)
        {
            foreach (var receiver in receiverOrder)
            {
                if (visited[receiver]
                    || giver == receiver
                    || forbidden.Contains((givers[giver], givers[receiver])))
                {
                    continue;
                }

                visited[receiver] = true;

                if (giverOf[receiver] == -1 || TryAssign(giverOf[receiver], visited))
                {
                    giverOf[receiver] = giver;
                    return true;
                }
            }

            return false;
        }

        foreach (var giver in giverOrder)
        {
            if (!TryAssign(giver, new bool[count]))
            {
                return null;
            }
        }

        var receivers = new int[count];
        for (int receiver = 0; receiver < count; receiver++)
        {
            receivers[giverOf[receiver]] = givers[receiver];
        }

        return receivers;
    }
}
