using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Items;
using Scrutineer.Web.Data;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.Shared;

namespace Scrutineer.Web.Features.Checklist;

/// <summary>Ticks off, as fine today, the routine checks the owner was shown; returns how many were ticked.</summary>
public sealed class TickRoutineChecks(ScrutineerDbContext db, Clock clock, EvaluateCar evaluate)
{
    public async Task<CommandResult<int>> Execute(string userId, int carId, IReadOnlyCollection<int> itemIds, CancellationToken ct = default)
    {
        var car = await db.Cars.OwnedBy(userId).WithMaintenanceData().FirstOrDefaultAsync(c => c.Id == carId, ct);
        if (car is null)
            return CommandResult<int>.NotFound();

        var useTypes = await db.UseTypes.VisibleTo(userId).ToListAsync(ct);
        var checks = evaluate.Execute(car, useTypes).Items
            .Where(e => itemIds.Contains(e.Item.Id) && RecogniseRoutineCheck.Execute(e.Item.Kind, e.Result))
            .Select(e => e.Item)
            .ToList();

        var (today, recordedAt) = (clock.Today(), clock.UtcNow());
        foreach (var item in checks)
            item.Entries.Add(new LogEntryRecord
            {
                Date = today,
                Outcome = item.Kind == ItemKind.Service ? LogOutcome.Done : LogOutcome.Checked,
                RecordedAtUtc = recordedAt,
            });

        await db.SaveChangesAsync(ct);
        return CommandResult<int>.Ok(checks.Count);
    }
}
