using Scrutineer.Domain.Items;
using Scrutineer.Web.Features.Checklist;

namespace Scrutineer.Web.Tests.Checklist;

public class CheckLogEntryFieldsTests
{
    private static readonly DateOnly Today = new(2027, 6, 1);

    [Test]
    public void Checked_is_refused_for_a_service_item()
    {
        var result = CheckLogEntryFields.Execute(ItemKind.Service, LogOutcome.Checked, Today, Today, null, null, null);

        Assert.That(result.Errors["Outcome"], Is.EqualTo("Choose what you did."));
    }

    [Test]
    public void Done_is_refused_for_an_inspect_and_replace_item()
    {
        var result = CheckLogEntryFields.Execute(ItemKind.InspectAndReplace, LogOutcome.Done, Today, Today, null, null, null);

        Assert.That(result.Errors, Contains.Key("Outcome"));
    }

    [Test]
    public void Odometer_range_future_date_and_long_text_are_reported_together()
    {
        var result = CheckLogEntryFields.Execute(
            ItemKind.Service, LogOutcome.Done, Today.AddDays(1), Today, -1, new string('n', 1001), new string('p', 101));

        Assert.That(result.Errors.Keys, Is.EquivalentTo(new[] { "Date", "Odometer", "Notes", "PartUsed" }));
    }

    [Test]
    public void Valid_fields_are_trimmed()
    {
        var result = CheckLogEntryFields.Execute(ItemKind.Service, LogOutcome.Done, Today, Today, 12000, " note ", " ");

        Assert.That(result.Errors, Is.Empty);
        Assert.That(result.Notes, Is.EqualTo("note"));
        Assert.That(result.Part, Is.Null);
    }

    [TestCase(ItemKind.Service)]
    [TestCase(ItemKind.InspectAndReplace)]
    public void Undefined_outcome_is_refused(ItemKind kind)
    {
        var result = CheckLogEntryFields.Execute(kind, (LogOutcome)9, Today, Today, null, null, null);

        Assert.That(result.Errors["Outcome"], Is.EqualTo("Choose what you did."));
    }
}
