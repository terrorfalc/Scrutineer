using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Usage;
using Scrutineer.Web.Data;
using Scrutineer.Web.Features.Usage;

namespace Scrutineer.Web.Features.History;

public sealed record UseEditView(
    int Id,
    int CarId,
    int UseTypeId,
    DateOnly Date,
    string? Venue,
    Intensity Intensity,
    string? Notes,
    IReadOnlyList<UseTypeOption> UseTypes);

public sealed class GetUseForEdit(ScrutineerDbContext db)
{
    public async Task<UseEditView?> Execute(string userId, int useId, CancellationToken ct = default)
    {
        var use = await db.Uses
            .Where(u => u.Id == useId && db.Cars.Any(c => c.Id == u.CarId && c.OwnerId == userId))
            .FirstOrDefaultAsync(ct);
        if (use is null)
            return null;

        var useTypes = await db.UseTypes.VisibleTo(userId)
            .OrderBy(t => t.SortOrder)
            .Select(t => new UseTypeOption(t.Id, t.Name))
            .ToListAsync(ct);

        return new UseEditView(use.Id, use.CarId, use.UseTypeId, use.Date, use.Venue, use.Intensity, use.Notes, useTypes);
    }
}
