using System.Net;
using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Items;
using Scrutineer.Domain.Usage;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Tests.Infrastructure;

namespace Scrutineer.Web.Tests.Pages;

public class TickPageTests
{
    private const string FrontPads = "Brake pads (front)";

    [Test]
    public async Task Inspect_item_offers_checked_and_replaced()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await ItemId(factory, carId, FrontPads);
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var html = WebUtility.HtmlDecode(await client.GetStringAsync($"/items/{itemId}/tick"));

        Assert.That(html, Does.Contain("Checked, fine"));
        Assert.That(html, Does.Contain("Replaced"));
        Assert.That(html, Does.Not.Contain(">Done<"));
    }

    [Test]
    public async Task Ticking_returns_to_the_checklist_and_clears_the_item()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await ItemId(factory, carId, FrontPads);
        await Arrange(factory, carId);
        using var client = factory.CreateClientFor(TestDatabase.UserA);
        Assert.That(await client.GetStringAsync($"/cars/{carId}"), Does.Contain("check after"));

        var response = await FormPost.PostAsync(client, $"/items/{itemId}/tick", "tick",
            new Dictionary<string, string> { ["Input.Outcome"] = "Checked", ["Input.Date"] = "2027-06-01" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(response.Headers.Location!.AbsolutePath, Is.EqualTo($"/cars/{carId}"));
        Assert.That(await client.GetStringAsync($"/cars/{carId}"), Does.Not.Contain("check after"));
    }

    [Test]
    public async Task Another_users_item_is_404()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await ItemId(factory, carId, FrontPads);
        using var client = factory.CreateClientFor(TestDatabase.UserB);

        var response = await client.GetAsync($"/items/{itemId}/tick");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    private static async Task<int> ItemId(ScrutineerAppFactory factory, int carId, string name)
    {
        await using var ctx = factory.NewContext();
        return await ctx.Items.Where(i => i.CarId == carId && i.Name == name).Select(i => i.Id).SingleAsync();
    }

    // Front pads checked on 1 May, then a track day at Snetterton on 20 May: "check after Snetterton".
    private static async Task Arrange(ScrutineerAppFactory factory, int carId)
    {
        await using var ctx = factory.NewContext();
        var car = await ctx.Cars.Include(c => c.Items).Include(c => c.Uses).SingleAsync(c => c.Id == carId);
        car.Items.Single(i => i.Name == FrontPads).Entries.Add(new LogEntryRecord
        {
            Date = new DateOnly(2027, 5, 1), Outcome = LogOutcome.Checked,
            RecordedAtUtc = new DateTime(2027, 5, 1, 9, 0, 0, DateTimeKind.Utc),
        });
        car.Uses.Add(new UseRecord
        {
            UseTypeId = UseTypeIds.TrackDay, Date = new DateOnly(2027, 5, 20), Venue = "Snetterton", Intensity = Intensity.Typical,
            RecordedAtUtc = new DateTime(2027, 5, 20, 18, 0, 0, DateTimeKind.Utc),
        });
        await ctx.SaveChangesAsync();
    }
}
