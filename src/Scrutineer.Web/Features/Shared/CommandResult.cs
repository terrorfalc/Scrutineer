namespace Scrutineer.Web.Features.Shared;

public record CommandResult(bool Found, IReadOnlyDictionary<string, string> Errors)
{
    private static readonly IReadOnlyDictionary<string, string> NoErrors = new Dictionary<string, string>();

    public bool Succeeded => Found && Errors.Count == 0;

    public static CommandResult Ok() => new(true, NoErrors);

    public static CommandResult NotFound() => new(false, NoErrors);

    public static CommandResult Invalid(string field, string message)
        => new(true, new Dictionary<string, string> { [field] = message });

    public static CommandResult Invalid(IReadOnlyDictionary<string, string> errors) => new(true, errors);
}

public sealed record CommandResult<T>(bool Found, IReadOnlyDictionary<string, string> Errors, T? Value)
    : CommandResult(Found, Errors)
{
    public static CommandResult<T> Ok(T value) => new(true, new Dictionary<string, string>(), value);

    public static new CommandResult<T> NotFound() => new(false, new Dictionary<string, string>(), default);
}
