using Scrutineer.Domain.Due;
using Scrutineer.Domain.Usage;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.Checklist;
using Scrutineer.Web.Features.Shared;

namespace Scrutineer.Web.Tests.Checklist;

public class WordingContextTests
{
    [Test]
    public void From_takes_today_and_typical_type_and_lowercases_the_names()
    {
        var due = new DueContext(new DateOnly(2027, 6, 1), new Dictionary<int, UseType>(), new IntensityScale(0.5m, 1m, 1.5m), TestUseTypes.Sprint);
        var evaluation = new CarEvaluation(due, []);
        var types = new[] { new UseTypeRecord { Id = 2, Name = "Sprint", PluralName = "Sprints" } };

        var context = WordingContext.From(evaluation, types);

        Assert.That(context.Today, Is.EqualTo(new DateOnly(2027, 6, 1)));
        Assert.That(context.TypicalUseTypeId, Is.EqualTo(TestUseTypes.Sprint));
        Assert.That(context.Names[2], Is.EqualTo(new UseTypeNames("sprint", "sprints")));
    }
}
