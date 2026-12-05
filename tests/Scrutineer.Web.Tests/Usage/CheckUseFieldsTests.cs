using Scrutineer.Domain.Usage;
using Scrutineer.Web.Features.Usage;

namespace Scrutineer.Web.Tests.Usage;

public class CheckUseFieldsTests
{
    private static readonly DateOnly Today = new(2027, 6, 1);

    [Test]
    public void Valid_fields_have_no_errors_and_are_trimmed()
    {
        var result = CheckUseFields.Execute(true, Intensity.Typical, Today, Today, "  Snetterton ", "   ");

        Assert.That(result.Errors, Is.Empty);
        Assert.That(result.Venue, Is.EqualTo("Snetterton"));
        Assert.That(result.Notes, Is.Null);
    }

    [Test]
    public void Future_date_and_long_venue_are_both_reported()
    {
        var result = CheckUseFields.Execute(true, Intensity.Typical, Today.AddDays(1), Today, new string('v', 101), null);

        Assert.That(result.Errors.Keys, Is.EquivalentTo(new[] { "Date", "Venue" }));
    }

    [Test]
    public void Unknown_use_type_is_reported()
    {
        var result = CheckUseFields.Execute(false, Intensity.Typical, Today, Today, null, null);

        Assert.That(result.Errors["UseTypeId"], Is.EqualTo("Choose what kind of outing it was."));
    }

    [Test]
    public void Undefined_intensity_is_reported()
    {
        var result = CheckUseFields.Execute(true, (Intensity)7, Today, Today, null, null);

        Assert.That(result.Errors["Intensity"], Is.EqualTo("Choose how hard you drove."));
    }
}
