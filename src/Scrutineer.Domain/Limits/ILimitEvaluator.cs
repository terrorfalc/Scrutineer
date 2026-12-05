using Scrutineer.Domain.Due;
using Scrutineer.Domain.Items;

namespace Scrutineer.Domain.Limits;

public interface ILimitEvaluator
{
    bool Handles(Limit limit);

    LimitResult Evaluate(Limit limit, LogEntry baseline, CarUsage usage, DueContext context);
}
