namespace Scrutineer.Web.Features.Shared;

public static class NormaliseText
{
    public static string? Execute(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }
}
