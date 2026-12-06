using Scrutineer.Domain.Due;
using Scrutineer.Domain.Limits;

namespace Scrutineer.Web.Features.Checklist;

/// <summary>A rough-guide wear limit that has reached its usual life: worth a close look, though it never makes the item due.</summary>
public static class RecognisePastGuideLife
{
    public static bool Execute(LimitResult result)
        => result.Limit is WearLimit { GuideOnly: true }
           && (result.Status == DueStatus.Overdue || result.WearUsed >= 1m);
}
