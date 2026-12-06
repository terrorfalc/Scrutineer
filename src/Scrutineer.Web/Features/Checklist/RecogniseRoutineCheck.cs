using Scrutineer.Domain.Due;
using Scrutineer.Domain.Items;
using Scrutineer.Domain.Limits;

namespace Scrutineer.Web.Features.Checklist;

/// <summary>
/// A routine check is a to-do item that only an outings count has made due, so ticking it off as fine is honest:
/// an inspect item's "Checked" resets exactly that count, and a service item made only of outings counts loses nothing by "Done".
/// </summary>
public static class RecogniseRoutineCheck
{
    public static bool Execute(ItemKind kind, ServiceItemResult result)
    {
        if (result.Status < DueStatus.Due)
            return false;

        var counted = result.Limits.Where(l => !l.Limit.GuideOnly).ToList();
        if (!counted.Where(l => l.Status >= DueStatus.Due).All(l => l.Limit is OutingsLimit))
            return false;

        return kind == ItemKind.InspectAndReplace || counted.All(l => l.Limit is OutingsLimit);
    }
}
