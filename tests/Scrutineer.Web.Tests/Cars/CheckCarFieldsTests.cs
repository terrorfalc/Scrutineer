using Scrutineer.Web.Features.Cars;

namespace Scrutineer.Web.Tests.Cars;

public class CheckCarFieldsTests
{
    private static readonly DateOnly Today = new(2027, 6, 1);

    [Test]
    public void Valid_fields_are_cleaned_and_have_no_errors()
    {
        var result = CheckCarFields.Execute(new AddCarCommand(" Civic ", " ab12 cde ", " Honda ", "  ", 2004), Today);

        Assert.That(result.Errors, Is.Empty);
        Assert.That((result.Name, result.Registration, result.Make, result.Model), Is.EqualTo(("Civic", "AB12CDE", "Honda", (string?)null)));
    }

    [Test]
    public void Every_problem_is_reported_under_its_own_key()
    {
        var result = CheckCarFields.Execute(
            new AddCarCommand("", "123456789", new string('m', 41), new string('d', 41), 2029), Today);

        Assert.That(result.Errors.Keys, Is.EquivalentTo(new[] { "Name", "Registration", "Make", "Model", "Year" }));
        Assert.That(result.Errors["Name"], Is.EqualTo("Give the car a name."));
        Assert.That(result.Errors["Year"], Is.EqualTo("Enter a year between 1900 and 2028."));
    }

    [Test]
    public void A_long_name_has_its_own_message()
        => Assert.That(CheckCarFields.Execute(new AddCarCommand(new string('n', 61), null, null, null, null), Today).Errors["Name"],
            Is.EqualTo("Keep the name to 60 characters or fewer."));
}
