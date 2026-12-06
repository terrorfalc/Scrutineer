using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Usage;
using Scrutineer.Web.Data;
using Scrutineer.Web.Features.Shared;
using Scrutineer.Web.Features.Usage;

namespace Scrutineer.Web.Features.History;

public sealed record UpdateUseCommand(int Id, int UseTypeId, DateOnly Date, string? Venue, Intensity Intensity, string? Notes);

public sealed class UpdateUse(ScrutineerDbContext db, Clock clock)
{
    /// <summary>Corrects the use and returns its car id. The recorded time and odometer readings are left alone.</summary>
    public async Task<CommandResult<int>> Execute(string userId, UpdateUseCommand command, CancellationToken ct = default)
    {
        var use = await db.Uses
            .FirstOrDefaultAsync(u => u.Id == command.Id && db.Cars.Any(c => c.Id == u.CarId && c.OwnerId == userId), ct);
        if (use is null)
            return CommandResult<int>.NotFound();

        var useTypeVisible = await db.UseTypes.VisibleTo(userId).AnyAsync(t => t.Id == command.UseTypeId, ct);
        var fields = CheckUseFields.Execute(useTypeVisible, command.Intensity, command.Date, clock.Today(), command.Venue, command.Notes);
        if (fields.Errors.Count > 0)
            return new CommandResult<int>(true, fields.Errors, 0);

        use.UseTypeId = command.UseTypeId;
        use.Date = command.Date;
        use.Venue = await db.MatchVenueSpelling(userId, fields.Venue, ignoreUseId: use.Id, ct: ct);
        use.Intensity = command.Intensity;
        use.Notes = fields.Notes;
        await db.SaveChangesAsync(ct);

        return CommandResult<int>.Ok(use.CarId);
    }
}
