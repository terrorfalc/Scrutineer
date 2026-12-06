using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Items;
using Scrutineer.Web.Data;

namespace Scrutineer.Web.Features.History;

public enum HistoryKind { Use, Odometer, Maintenance }

/// <param name="CheckedItem">For a "checked, fine" entry, the item's name, so a day's checks can be shown together.</param>
public sealed record HistoryRow(HistoryKind Kind, int Id, DateOnly Date, string Summary, string? CheckedItem = null);

public sealed record CarHistoryView(int CarId, string CarName, IReadOnlyList<HistoryRow> Rows);

public sealed class GetCarHistory(ScrutineerDbContext db)
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-GB");

    private sealed record Sortable(HistoryRow Row, int Group, DateTime RecordedAtUtc);

    public async Task<CarHistoryView?> Execute(string userId, int carId, CancellationToken ct = default)
    {
        var car = await db.Cars.OwnedBy(userId)
            .Where(c => c.Id == carId)
            .Select(c => new { c.Id, c.Name })
            .FirstOrDefaultAsync(ct);
        if (car is null)
            return null;

        var useTypeNames = await db.UseTypes.ToDictionaryAsync(t => t.Id, t => t.Name, ct);
        var uses = await db.Uses.Where(u => u.CarId == carId).ToListAsync(ct);
        var readings = await db.Readings.Where(r => r.CarId == carId).ToListAsync(ct);
        var entries = await db.Entries
            .Join(db.Items.Where(i => i.CarId == carId), e => e.ServiceItemId, i => i.Id, (e, i) => new { Entry = e, ItemName = i.Name })
            .ToListAsync(ct);

        var all = new List<Sortable>();
        all.AddRange(uses.Select(u => new Sortable(
            new HistoryRow(HistoryKind.Use, u.Id, u.Date, DescribeHistoryRow.Execute(useTypeNames[u.UseTypeId], u.Venue, u.Intensity)),
            0, u.RecordedAtUtc)));
        all.AddRange(entries.Select(x => new Sortable(
            new HistoryRow(HistoryKind.Maintenance, x.Entry.Id, x.Entry.Date, DescribeHistoryRow.Execute(x.ItemName, x.Entry.Outcome),
                x.Entry.Outcome == LogOutcome.Checked ? x.ItemName : null),
            0, x.Entry.RecordedAtUtc)));
        all.AddRange(readings.Select(r => new Sortable(
            new HistoryRow(HistoryKind.Odometer, r.Id, r.Date, string.Create(Culture, $"Odometer {r.Miles:N0}")),
            1, DateTime.MinValue)));

        var rows = all
            .OrderByDescending(s => s.Row.Date)
            .ThenBy(s => s.Group)
            .ThenByDescending(s => s.RecordedAtUtc)
            .ThenByDescending(s => s.Row.Id)
            .Select(s => s.Row)
            .ToList();

        return new CarHistoryView(car.Id, car.Name, rows);
    }
}
