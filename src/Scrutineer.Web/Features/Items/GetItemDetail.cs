using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Due;
using Scrutineer.Domain.Items;
using Scrutineer.Domain.Limits;
using Scrutineer.Web.Data;
using Scrutineer.Web.Features.Checklist;
using Scrutineer.Web.Features.Shared;

namespace Scrutineer.Web.Features.Items;

public sealed record LimitLine(string Kind, string Description, bool GuideOnly, int? PercentUsed);

public sealed record EntryLine(int EntryId, DateOnly Date, LogOutcome Outcome, int? Odometer, string? Notes, string? PartUsed);

public sealed record ItemDetailView(
    int ItemId,
    int CarId,
    string Name,
    ItemKind Kind,
    DueStatus Status,
    IReadOnlyList<LimitLine> Limits,
    IReadOnlyList<EntryLine> Entries);

public sealed class GetItemDetail(ScrutineerDbContext db, EvaluateCar evaluate, DescribeLimit describe)
{
    public async Task<ItemDetailView?> Execute(string userId, int itemId, CancellationToken ct = default)
    {
        var carId = await db.Items
            .Where(i => i.Id == itemId && db.Cars.Any(c => c.Id == i.CarId && c.OwnerId == userId))
            .Select(i => (int?)i.CarId)
            .FirstOrDefaultAsync(ct);
        if (carId is null)
            return null;

        var car = await db.Cars.OwnedBy(userId).WithMaintenanceData().FirstAsync(c => c.Id == carId, ct);
        var useTypes = await db.UseTypes.VisibleTo(userId).ToListAsync(ct);
        var evaluation = evaluate.Execute(car, useTypes);
        var context = WordingContext.From(evaluation, useTypes);
        var current = evaluation.Items.Single(e => e.Item.Id == itemId);

        var limits = current.Result.Limits
            .OrderBy(r => KindOrder(r.Limit))
            .Select(r => new LimitLine(KindText(r.Limit), describe.Execute(r, context), r.Limit.GuideOnly, PercentUsed(r)))
            .ToList();

        var entries = current.Item.Entries
            .OrderByDescending(e => e.Date).ThenByDescending(e => e.RecordedAtUtc)
            .Select(e => new EntryLine(e.Id, e.Date, e.Outcome, e.Odometer, e.Notes, e.PartUsed))
            .ToList();

        return new ItemDetailView(itemId, car.Id, current.Item.Name, current.Item.Kind, current.Result.Status, limits, entries);
    }

    private static int? PercentUsed(LimitResult result)
        => result.Limit is WearLimit && result.WearUsed is { } used
            ? (int)Math.Round(used * 100, MidpointRounding.AwayFromZero)
            : null;

    private static int KindOrder(Limit limit) => limit switch { WearLimit => 0, OutingsLimit => 1, _ => 2 };

    private static string KindText(Limit limit) => limit switch
    {
        WearLimit => "Wear",
        OutingsLimit => "Outings",
        _ => "Time",
    };
}
