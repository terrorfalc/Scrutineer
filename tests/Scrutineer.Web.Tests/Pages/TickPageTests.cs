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

        Assert.That(html, Does.Contain("name=\"Input.Outcome\" value=\"Checked\" class=\"btn btn-primary\">Checked, fine</button>"));
        Assert.That(html, Does.Contain("name=\"Input.Outcome\" value=\"Replaced\" class=\"btn btn-outline-primary\">Replaced</button>"));
        Assert.That(html, Does.Not.Contain(">Done<"));
        Assert.That(html, Does.Not.Contain("type=\"radio\""));
    }

    [Test]
    public async Task Service_item_has_one_done_button_and_no_choice()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await ItemId(factory, carId, "Brake fluid");
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var html = WebUtility.HtmlDecode(await client.GetStringAsync($"/items/{itemId}/tick"));

        Assert.That(html, Does.Contain("value=\"Done\" class=\"btn btn-primary\">Done</button>"));
        Assert.That(html, Does.Not.Contain("type=\"radio\""));
        Assert.That(html, Does.Not.Contain(">Save<"));
    }

    [Test]
    public async Task Offers_the_last_outings_date_and_prefills_it_from_the_link()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await ItemId(factory, carId, FrontPads);
        await Arrange(factory, carId);
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var html = WebUtility.HtmlDecode(await client.GetStringAsync($"/items/{itemId}/tick"));
        Assert.That(html, Does.Contain($"href=\"/items/{itemId}/tick?date=2027-05-20\">Use the last outing's date, 20 May 2027"));

        var prefilled = await client.GetStringAsync($"/items/{itemId}/tick?date=2027-05-20");
        Assert.That(prefilled, Does.Contain("value=\"2027-05-20\""));
        Assert.That(prefilled, Does.Not.Contain("Use the last outing"));
        Assert.That(await client.GetStringAsync($"/items/{itemId}/tick?date=2099-01-01"), Does.Contain("value=\"2027-06-01\""));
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

    [Test]
    public async Task Posting_after_the_car_changed_hands_is_404()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await ItemId(factory, carId, FrontPads);
        using var client = factory.CreateClientFor(TestDatabase.UserA);
        var prepared = await FormPost.PrepareAsync(client, $"/items/{itemId}/tick");
        await OwnershipArrangement.TransferCarAsync(factory, carId, TestDatabase.UserB);

        var response = await prepared.PostAsync("tick",
            new Dictionary<string, string> { ["Input.Outcome"] = "Checked", ["Input.Date"] = "2027-06-01" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        await using var ctx = factory.NewContext();
        Assert.That(await ctx.Entries.AnyAsync(e => e.ServiceItemId == itemId), Is.False);
    }

    [Test]
    public async Task Ticking_on_the_evening_of_the_use_clears_the_item()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await ItemId(factory, carId, FrontPads);
        await using (var ctx = factory.NewContext())
        {
            ctx.Items.Single(i => i.Id == itemId).Entries.Add(new LogEntryRecord
            {
                Date = new DateOnly(2027, 5, 1), Outcome = LogOutcome.Checked,
                RecordedAtUtc = new DateTime(2027, 5, 1, 9, 0, 0, DateTimeKind.Utc),
            });
            await ctx.SaveChangesAsync();
        }
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        // The clock starts at midday on 1 June 2027: log the day, then tick the same date later that day.
        await FormPost.PostAsync(client, $"/cars/{carId}/log", "log-use", new Dictionary<string, string>
        {
            ["Input.UseTypeId"] = "1", ["Input.Date"] = "2027-06-01", ["Input.Venue"] = "Snetterton", ["Input.Intensity"] = "Typical",
        });
        Assert.That(await client.GetStringAsync($"/cars/{carId}"), Does.Contain("check after"));
        factory.Time.Advance(TimeSpan.FromHours(5));
        var response = await FormPost.PostAsync(client, $"/items/{itemId}/tick", "tick",
            new Dictionary<string, string> { ["Input.Outcome"] = "Checked", ["Input.Date"] = "2027-06-01" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(await client.GetStringAsync($"/cars/{carId}"), Does.Not.Contain("check after"));
    }

    [Test]
    public async Task Odometer_below_the_cars_readings_shows_the_message_beside_the_field()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await ItemId(factory, carId, FrontPads);
        await using (var ctx = factory.NewContext())
        {
            var car = await ctx.Cars.Include(c => c.Readings).SingleAsync(c => c.Id == carId);
            car.Readings.Add(new OdometerRecord { Date = new DateOnly(2027, 5, 1), Miles = 12000 });
            await ctx.SaveChangesAsync();
        }
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var response = await FormPost.PostAsync(client, $"/items/{itemId}/tick", "tick",
            new Dictionary<string, string> { ["Input.Outcome"] = "Checked", ["Input.Date"] = "2027-06-01", ["Input.Odometer"] = "1000" });
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(html, Does.Contain("That's lower than the 12,000 miles"));
    }
}
