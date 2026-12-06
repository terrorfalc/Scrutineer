using Scrutineer.Domain.Due;

namespace Scrutineer.Web.Components.Garage;

/// <summary>How a status looks on screen: its CSS class, icon and word. Status is never shown by colour alone.</summary>
public static class StatusLook
{
    public static string Class(DueStatus status) => status switch
    {
        DueStatus.Overdue => "status-overdue",
        DueStatus.Due => "status-due",
        DueStatus.NeedsStartingPoint => "status-start",
        _ => "status-ok",
    };

    public static string Icon(DueStatus status) => status switch
    {
        DueStatus.Overdue or DueStatus.Due => "!",
        DueStatus.NeedsStartingPoint => "?",
        _ => "✓",
    };

    public static string Word(DueStatus status) => status switch
    {
        DueStatus.Overdue => "Overdue",
        DueStatus.Due => "Due",
        DueStatus.NeedsStartingPoint => "Needs a starting point",
        _ => "OK",
    };
}
