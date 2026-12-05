using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Items;
using Scrutineer.Web.Data;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.Shared;

namespace Scrutineer.Web.Features.Cars;

public sealed record StartingPoint(int ItemId, DateOnly? LastDone);

public sealed class SetStartingPoints(ScrutineerDbContext db, Clock clock)
{
    public async Task<CommandResult> Execute(string userId, int carId, IReadOnlyList<StartingPoint> points, CancellationToken ct = default)
    {
        var items = await db.Cars.OwnedBy(userId)
            .Where(c => c.Id == carId)
            .SelectMany(c => c.Items)
            .Include(i => i.Entries)
            .ToDictionaryAsync(i => i.Id, ct);

        if (points.Any(p => !items.ContainsKey(p.ItemId)))
            return CommandResult.NotFound();

        var today = clock.Today();
        var errors = new Dictionary<string, string>();
        for (var index = 0; index < points.Count; index++)
            if (points[index].LastDone > today)
                errors[$"Items[{index}].LastDone"] = "That date is in the future.";

        if (errors.Count > 0)
            return CommandResult.Invalid(errors);

        var recordedAt = clock.UtcNow();
        foreach (var point in points)
        {
            var item = items[point.ItemId];
            if (point.LastDone is not { } lastDone || item.Entries.Count > 0)
                continue;

            item.Entries.Add(new LogEntryRecord
            {
                Date = lastDone,
                Outcome = item.Kind == ItemKind.Service ? LogOutcome.Done : LogOutcome.Replaced,
                RecordedAtUtc = recordedAt,
            });
        }

        await db.SaveChangesAsync(ct);
        return CommandResult.Ok();
    }
}
