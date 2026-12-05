using Scrutineer.Domain.Items;
using Scrutineer.Domain.Limits;
using Scrutineer.Domain.Usage;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.Items;

namespace Scrutineer.Web.Tests.Items;

public class BuildItemLimitsTests
{
    private static readonly int[] KnownTypes = [UseTypeIds.TrackDay, UseTypeIds.Sprint, UseTypeIds.Hillclimb, UseTypeIds.TestDay];

    private static ItemLimitsResult Build(ItemForm form) => new BuildItemLimits().Execute(form, KnownTypes);

    private static ItemForm Form() => new() { Name = "Brake fluid" };

    [Test]
    public void Brake_fluid_form_builds_wear_and_time()
    {
        var form = Form();
        form.WearLife[1] = 3;
        form.WearLife[2] = 10;
        form.TimeAmount = 12;
        form.TimeUnit = TimeUnit.Months;

        var result = Build(form);

        Assert.That(result.Errors, Is.Empty);
        Assert.That(result.Limits, Has.Count.EqualTo(2));
        var wear = result.Limits.OfType<WearLimitRecord>().Single();
        Assert.That(wear.Lives, Has.Count.EqualTo(2));
        var time = result.Limits.OfType<TimeLimitRecord>().Single();
        Assert.That(time.Unit, Is.EqualTo(TimeUnit.Months));
        Assert.That(time.Amount, Is.EqualTo(12));
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void Zero_or_negative_life_is_rejected(decimal life)
    {
        var form = Form();
        form.WearLife[1] = life;

        var result = Build(form);

        Assert.That(result.Errors["WearLife[1]"], Is.EqualTo("Enter a number of outings above 0, or leave it blank."));
    }

    [Test]
    public void Zero_road_miles_is_rejected()
    {
        var form = Form();
        form.RoadMilesLife = 0;

        Assert.That(Build(form).Errors["RoadMilesLife"], Is.EqualTo("Enter road miles above 0, or leave it blank."));
    }

    [Test]
    public void Zero_outings_is_rejected()
    {
        var form = Form();
        form.OutingsCount = 0;

        Assert.That(Build(form).Errors["OutingsCount"], Is.EqualTo("Enter how many outings, 1 or more, or leave it blank."));
    }

    [Test]
    public void Everything_blank_is_rejected()
    {
        Assert.That(Build(Form()).Errors[""], Is.EqualTo("Say how long this item lasts: outings, road miles or time."));
    }

    [Test]
    public void Guide_only_wear_alone_is_rejected()
    {
        var form = Form();
        form.WearLife[1] = 4;
        form.WearGuideOnly = true;

        Assert.That(Build(form).Errors[""], Is.EqualTo("Say how long this item lasts: outings, road miles or time."));
    }

    [Test]
    public void Unknown_use_type_is_rejected()
    {
        var form = Form();
        form.WearLife[99] = 3;

        Assert.That(Build(form).Errors, Does.ContainKey("WearLife[99]"));
    }

    [Test]
    public void Blank_name_is_rejected()
    {
        var form = Form();
        form.Name = "   ";
        form.TimeAmount = 6;

        Assert.That(Build(form).Errors["Name"], Is.EqualTo("Give the item a name."));
    }

    [Test]
    public void Unknown_outings_use_type_is_rejected()
    {
        var form = Form();
        form.OutingsCount = 1;
        form.OutingsUseTypeIds = [99];

        Assert.That(Build(form).Errors["OutingsUseTypeIds"], Is.EqualTo("Choose outing types from the list."));
    }

    [Test]
    public void Duplicate_outings_use_types_are_stored_once()
    {
        var form = Form();
        form.OutingsCount = 1;
        form.OutingsUseTypeIds = [2, 2];

        var result = Build(form);

        Assert.That(result.Errors, Is.Empty);
        Assert.That(result.Limits.OfType<OutingsLimitRecord>().Single().UseTypeIds, Is.EqualTo(new[] { 2 }));
    }

    [Test]
    public void Undefined_time_unit_is_rejected()
    {
        var form = Form();
        form.TimeAmount = 12;
        form.TimeUnit = (TimeUnit)7;

        var result = Build(form);

        Assert.That(result.Errors["TimeUnit"], Is.EqualTo("Choose days, months or years."));
    }

    [Test]
    public void Undefined_kind_is_rejected()
    {
        var form = Form();
        form.TimeAmount = 12;
        form.Kind = (ItemKind)5;

        var result = Build(form);

        Assert.That(result.Errors["Kind"], Is.EqualTo("Choose Service or Inspect and replace."));
    }
}
