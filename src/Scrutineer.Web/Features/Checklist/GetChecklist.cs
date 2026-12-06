using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Due;
using Scrutineer.Domain.Items;
using Scrutineer.Web.Data;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.Cars;
using Scrutineer.Web.Features.Shared;

namespace Scrutineer.Web.Features.Checklist;

public sealed record ChecklistLine(int ItemId, string Name, ItemKind Kind, DueStatus Status, string Headline, string? Note, bool MissingStartingPoint = false, bool IsRoutineCheck = false, bool PastGuideLife = false);

public sealed record ChecklistView(int CarId, string CarName, IReadOnlyList<CarSummary> OtherCars, IReadOnlyList<ChecklistLine> Lines)
{
    public int ToDoCount => Lines.Count(l => l.Status >= DueStatus.Due);
}

public sealed class GetChecklist(ScrutineerDbContext db, EvaluateCar evaluate, DescribeChecklistItem describe)
{
    public async Task<ChecklistView?> Execute(string userId, int carId, CancellationToken ct = default)
    {
        var car = await db.Cars.OwnedBy(userId).WithMaintenanceData().FirstOrDefaultAsync(c => c.Id == carId, ct);
        if (car is null)
            return null;

        var useTypes = await db.UseTypes.VisibleTo(userId).ToListAsync(ct);
        var evaluation = evaluate.Execute(car, useTypes);
        var context = WordingContext.From(evaluation, useTypes);
        var latest = LatestOuting(car.Uses.OrderByDescending(u => u.Date).ThenByDescending(u => u.RecordedAtUtc).FirstOrDefault(), context);

        var lines = evaluation.Items
            .OrderBy(e => Rank(e.Result.Status))
            .ThenBy(e => e.Item.SortOrder)
            .ThenBy(e => e.Item.Name, StringComparer.CurrentCulture)
            .Select(e =>
            {
                var wording = describe.Execute(e.Item.Kind, e.Result, latest, context);
                return new ChecklistLine(e.Item.Id, e.Item.Name, e.Item.Kind, e.Result.Status, wording.Headline, wording.Note, e.Result.MissingStartingPoint,
                    RecogniseRoutineCheck.Execute(e.Item.Kind, e.Result),
                    e.Result.Limits.Any(RecognisePastGuideLife.Execute));
            })
            .ToList();

        var others = await db.Cars.OwnedBy(userId)
            .Where(c => c.Id != carId)
            .OrderBy(c => c.Name)
            .Select(c => new CarSummary(c.Id, c.Name, c.Registration))
            .ToListAsync(ct);

        return new ChecklistView(car.Id, car.Name, others, lines);
    }

    private static LatestOuting? LatestOuting(UseRecord? use, WordingContext context)
        => use is null ? null : new LatestOuting(use.Date, context.Names[use.UseTypeId].Singular, use.Venue);

    private static int Rank(DueStatus status) => status switch
    {
        DueStatus.Overdue => 0,
        DueStatus.Due => 1,
        DueStatus.NeedsStartingPoint => 2,
        _ => 3,
    };
}
