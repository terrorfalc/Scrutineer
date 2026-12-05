namespace Scrutineer.Domain.Items;

public sealed record LogEntry(DateOnly Date, LogOutcome Outcome, int? Odometer = null);
