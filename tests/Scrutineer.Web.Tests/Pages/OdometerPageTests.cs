using System.Net;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Tests.Infrastructure;

namespace Scrutineer.Web.Tests.Pages;

public class OdometerPageTests
{
    [Test]
    public async Task Lower_reading_shows_the_message()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        await using (var ctx = factory.NewContext())
        {
            ctx.Readings.Add(new OdometerRecord { CarId = carId, Date = new DateOnly(2027, 5, 1), Miles = 12_000 });
            await ctx.SaveChangesAsync();
        }
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var response = await FormPost.PostAsync(client, $"/cars/{carId}/odometer", "odometer",
            new Dictionary<string, string> { ["Input.Miles"] = "11000", ["Input.Date"] = "2027-06-01" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync()),
            Does.Contain("That's lower than the 12,000 miles"));
    }

    [Test]
    public async Task A_good_reading_is_saved_and_returns_to_the_car()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var response = await FormPost.PostAsync(client, $"/cars/{carId}/odometer", "odometer",
            new Dictionary<string, string> { ["Input.Miles"] = "12000", ["Input.Date"] = "2027-06-01" });

        await using var ctx = factory.NewContext();
        Assert.That(response.Headers.Location!.AbsolutePath, Is.EqualTo($"/cars/{carId}"));
        Assert.That(ctx.Readings.Single().Miles, Is.EqualTo(12_000));
    }

    [Test]
    public async Task Posting_after_the_car_changed_hands_is_404()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        using var client = factory.CreateClientFor(TestDatabase.UserA);
        var prepared = await FormPost.PrepareAsync(client, $"/cars/{carId}/odometer");
        await OwnershipArrangement.TransferCarAsync(factory, carId, TestDatabase.UserB);

        var response = await prepared.PostAsync("odometer",
            new Dictionary<string, string> { ["Input.Miles"] = "12000", ["Input.Date"] = "2027-06-01" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }
}
